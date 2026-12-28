// Systemweite Tastenkürzel: anmelden, prüfen und lesbar benennen.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;
using System.Windows.Interop;

class Tasten
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);

    const int WM_HOTKEY = 0x0312;
    const uint OhneWiederholung = 0x4000;

    // Kennung und Anzeigename. Favoriten stehen auf ihrer eigenen Seite.
    public static readonly string[,] Alle =
    {
        { "links", "Links drehen" }, { "rechts", "Rechts drehen" }, { "mitte", "Mitte" },
        { "laptop", "Laptop" }, { "tablet", "Tablet" }, { "share", "Share" },
        { "auf", "Aufklappen" }, { "zu", "Zuklappen" },
        { "sperre", "Motor sperren und entsperren" }, { "schnell", "Schnellfenster öffnen" }, { "fenster", "App öffnen" },
        { "fav:1", "Favorit 1" }, { "fav:2", "Favorit 2" }, { "fav:3", "Favorit 3" }, { "fav:4", "Favorit 4" }, { "fav:5", "Favorit 5" }, { "fav:6", "Favorit 6" }
    };
    public const int OhneFavoriten = 11;

    // Anzeigename einer Aktion in der gewählten Sprache
    public static string Titel(string aktion)
    {
        for (int i = 0; i < Alle.GetLength(0); i++)
            if (Alle[i, 0] == aktion)
                return Sprache.T(Alle[i, 1]);
        return aktion;
    }

    // Strg + Alt ist auf deutschen Tastaturen AltGr. Mit diesen Tasten entsteht dort ein Zeichen.
    static readonly Key[] AltGr = { Key.Q, Key.E, Key.M, Key.D2, Key.D3, Key.D7, Key.D8, Key.D9, Key.D0, Key.OemPlus, Key.OemOpenBrackets, Key.OemBackslash };

    readonly HwndSource fenster;
    readonly HashSet<string> belegt = new HashSet<string>();
    public event Action<string> Gedrueckt;

    public Tasten(HwndSource fenster)
    {
        this.fenster = fenster;
        fenster.AddHook(Nachricht);
    }

    public void Abmelden()
    {
        for (int i = 0; i < Alle.GetLength(0); i++)
            UnregisterHotKey(fenster.Handle, i + 1);
    }

    public void Anmelden()
    {
        Abmelden();
        belegt.Clear();
        for (int i = 0; i < Alle.GetLength(0); i++)
        {
            uint m, k;
            if (Zerlege(Einst.Wert("taste." + Alle[i, 0]), out m, out k) && !RegisterHotKey(fenster.Handle, i + 1, m | OhneWiederholung, k))
                belegt.Add(Alle[i, 0]);
        }
    }

    // Ein anderes Programm nutzt die Kombination schon.
    public bool Belegt(string aktion)
    {
        return belegt.Contains(aktion);
    }

    IntPtr Nachricht(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool erledigt)
    {
        long i = wp.ToInt64() - 1;
        if (msg == WM_HOTKEY && i >= 0 && i < Alle.GetLength(0))
        {
            erledigt = true;
            if (Gedrueckt != null)
                Gedrueckt(Alle[i, 0]);
        }

        return IntPtr.Zero;
    }

    // Ohne Strg, Alt oder Win gelten nur F-Tasten. Das prüft auch Einträge, die jemand von Hand in die Datei geschrieben hat.
    public static bool Zerlege(string v, out uint mod, out uint vk)
    {
        mod = vk = 0;
        var p = (v ?? "").Split(':');
        return p.Length == 2 && uint.TryParse(p[0], out mod) && uint.TryParse(p[1], out vk) && mod < 16 && vk > 0 && vk < 255 && ((mod & 11) != 0 || vk >= 0x70 && vk <= 0x87);
    }

    public static string Name(string v)
    {
        uint m, k;
        if (!Zerlege(v, out m, out k))
            return null;
        var s = new StringBuilder();
        if ((m & 8) != 0)
            s.Append("Win + ");
        if ((m & 2) != 0)
            s.Append(Sprache.T("Strg") + " + ");
        if ((m & 1) != 0)
            s.Append("Alt + ");
        if ((m & 4) != 0)
            s.Append(Sprache.T("Umschalt") + " + ");
        return s + Taste(KeyInterop.KeyFromVirtualKey((int)k));
    }

    static string Taste(Key t)
    {
        switch (t)
        {
            case Key.Left: return "←";
            case Key.Right: return "→";
            case Key.Up: return "↑";
            case Key.Down: return "↓";
            case Key.Home: return Sprache.T("Pos1");
            case Key.End: return Sprache.T("Ende");
            case Key.PageUp: return Sprache.T("Bild ↑");
            case Key.PageDown: return Sprache.T("Bild ↓");
            case Key.Insert: return Sprache.T("Einfg");
            case Key.Delete: return Sprache.T("Entf");
            case Key.Space: return Sprache.T("Leertaste");
            case Key.Return: return Sprache.T("Eingabe");
            case Key.Tab: return "Tab";
        }

        if (t >= Key.D0 && t <= Key.D9)
            return t.ToString().Substring(1);
        return t >= Key.NumPad0 && t <= Key.NumPad9 ? "Num " + t.ToString().Substring(6) : t.ToString();
    }

    public static bool NurZusatztaste(Key t)
    {
        return new[] { Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt, Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin, Key.ImeProcessed, Key.DeadCharProcessed }.Contains(t);
    }

    // Liefert den Grund, warum die Kombination nicht geht, oder null.
    public static string Einwand(string aktion, ModifierKeys m, Key t, out string wert)
    {
        wert = (int)m + ":" + KeyInterop.VirtualKeyFromKey(t);
        if ((m & ~ModifierKeys.Shift) == ModifierKeys.None && !(t >= Key.F1 && t <= Key.F24))
            return Sprache.T("Nur mit Strg, Alt oder Win möglich");
        if (m == (ModifierKeys.Control | ModifierKeys.Alt) && AltGr.Contains(t))
            return Sprache.T("Durch AltGr belegt, bitte andere Tasten wählen");
        for (int i = 0; i < Alle.GetLength(0); i++)
            if (Alle[i, 0] != aktion && Einst.Wert("taste." + Alle[i, 0]) == wert)
                return Sprache.T("Schon vergeben: {0}", Titel(Alle[i, 0]));
        return null;
    }
}
