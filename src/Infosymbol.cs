// Symbol neben der Uhr, direkt über die Windows-Schnittstelle: scharf in jeder Skalierung und ohne zusätzliche Bibliothek.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

class Infosymbol : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Daten
    {
        public int Groesse;
        public IntPtr Fenster;
        public int Nr, Teile, Nachricht;
        public IntPtr Bild;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tipp;
        public int Zustand, ZustandMaske;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Text;
        public int Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Titel;
        public int Art;
        public Guid Kennung;
        public IntPtr GrossesBild;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Ort
    {
        public int Groesse;
        public IntPtr Fenster;
        public int Nr;
        public Guid Kennung;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern bool Shell_NotifyIconW(int was, ref Daten d);
    [DllImport("shell32.dll")]
    static extern int Shell_NotifyIconGetRect(ref Ort o, out Rechteck r);
    [DllImport("comctl32.dll", CharSet = CharSet.Unicode)]
    static extern int LoadIconMetric(IntPtr modul, IntPtr name, int groesse, out IntPtr bild);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int RegisterWindowMessageW(string name);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandleW(string name);

    const int Neu = 0, Aendern = 1, Weg = 2, SetzeVersion = 4;
    const int MitNachricht = 1, MitBild = 2, MitTipp = 4, MitInfo = 0x10, TippZeigen = 0x80;
    const int Ruf = 0x8001, WM_CONTEXTMENU = 0x7B, WM_DPICHANGED = 0x02E0, Gewaehlt = 0x400, MitTaste = 0x401, InfoGeklickt = 0x405;

    readonly HwndSource fenster;
    readonly int taskleisteNeu = RegisterWindowMessageW("TaskbarCreated");
    IntPtr klein, gross;
    bool da;

    public event Action Klick, Menue, HinweisKlick;

    public Infosymbol(HwndSource fenster)
    {
        this.fenster = fenster;
        fenster.AddHook(Nachricht);
    }

    Daten Leer(int teile)
    {
        return new Daten { Groesse = Marshal.SizeOf(typeof(Daten)), Fenster = fenster.Handle, Nr = 1, Teile = teile, Tipp = "", Text = "", Titel = "" };
    }

    public bool Sichtbar
    {
        get { return da; }
        set
        {
            if (value == da)
                return;
            if (value)
                Anlegen();
            else
                Entfernen();
        }
    }

    void Anlegen()
    {
        BilderFrei();
        var app = (IntPtr)32512; // Kennung des App-Symbols in der Programmdatei
        LoadIconMetric(GetModuleHandleW(null), app, 0, out klein);
        LoadIconMetric(GetModuleHandleW(null), app, 1, out gross);
        var d = Leer(MitNachricht | MitBild | MitTipp | TippZeigen);
        d.Nachricht = Ruf;
        d.Bild = klein;
        d.Tipp = "Display";
        da = Shell_NotifyIconW(Neu, ref d);
        d.Version = 4;
        Shell_NotifyIconW(SetzeVersion, ref d);
    }

    void Entfernen()
    {
        var d = Leer(0);
        Shell_NotifyIconW(Weg, ref d);
        da = false;
    }

    public void Hinweis(string text)
    {
        if (!da)
            return;
        var d = Leer(MitInfo);
        d.Titel = "Display";
        d.Text = text.Length > 250 ? text.Substring(0, 249) + "…" : text;
        d.Art = 4 | 0x20 | 0x80; // eigenes großes Bild, Ruhezeiten beachten
        d.GrossesBild = gross;
        Shell_NotifyIconW(Aendern, ref d);
    }

    // Lage auf dem Bildschirm in echten Pixeln, oder null (zum Beispiel im Überlauf versteckt).
    public Rechteck? Lage()
    {
        var o = new Ort { Groesse = Marshal.SizeOf(typeof(Ort)), Fenster = fenster.Handle, Nr = 1 };
        Rechteck r;
        return da && Shell_NotifyIconGetRect(ref o, out r) == 0 ? r : (Rechteck?)null;
    }

    IntPtr Nachricht(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool erledigt)
    {
        if ((msg == taskleisteNeu || msg == WM_DPICHANGED) && da)
        {
            // Explorer neu gestartet oder Skalierung geändert
            Entfernen();
            Anlegen();
        }

        if (msg != Ruf)
            return IntPtr.Zero;
        erledigt = true;
        int was = (int)(lp.ToInt64() & 0xFFFF);
        var tu = was == Gewaehlt || was == MitTaste ? Klick : was == WM_CONTEXTMENU ? Menue : was == InfoGeklickt ? HinweisKlick : null;
        if (tu != null)
            tu();
        return IntPtr.Zero;
    }

    void BilderFrei()
    {
        if (klein != IntPtr.Zero)
            DestroyIcon(klein);
        if (gross != IntPtr.Zero)
            DestroyIcon(gross);
        klein = gross = IntPtr.Zero;
    }

    public void Dispose()
    {
        Sichtbar = false;
        BilderFrei();
    }
}

[StructLayout(LayoutKind.Sequential)]
struct Rechteck
{
    public int Links, Oben, Rechts, Unten;
}
