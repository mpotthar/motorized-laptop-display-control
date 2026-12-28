// Global hotkeys: register, check and name them.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;
using System.Windows.Interop;

class Hotkeys
{
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);

    const int WM_HOTKEY = 0x0312;
    const uint NoRepeat = 0x4000;

    // Key and display name. Favorites are on their own page.
    public static readonly string[,] All =
    {
        { "left", "Rotate left" }, { "right", "Rotate right" }, { "center", "Center" },
        { "laptop", "Laptop" }, { "tablet", "Tablet" }, { "share", "Share" },
        { "open", "Open" }, { "close", "Close" },
        { "lock", "Lock and unlock motor" }, { "panel", "Open quick panel" }, { "window", "Open app" },
        { "fav:1", "Favorite 1" }, { "fav:2", "Favorite 2" }, { "fav:3", "Favorite 3" }, { "fav:4", "Favorite 4" }, { "fav:5", "Favorite 5" }, { "fav:6", "Favorite 6" }
    };
    public const int NonFavoriteCount = 11;

    // Display name of an action in the selected language
    public static string Title(string action)
    {
        for (int i = 0; i < All.GetLength(0); i++)
            if (All[i, 0] == action)
                return Language.T(All[i, 1]);
        return action;
    }

    // Ctrl + Alt is AltGr on German keyboards. With these keys it types a character there.
    static readonly Key[] AltGr = { Key.Q, Key.E, Key.M, Key.D2, Key.D3, Key.D7, Key.D8, Key.D9, Key.D0, Key.OemPlus, Key.OemOpenBrackets, Key.OemBackslash };

    readonly HwndSource window;
    readonly HashSet<string> taken = new HashSet<string>();
    public event Action<string> Pressed;

    public Hotkeys(HwndSource window)
    {
        this.window = window;
        window.AddHook(WndProc);
    }

    public void UnregisterAll()
    {
        for (int i = 0; i < All.GetLength(0); i++)
            UnregisterHotKey(window.Handle, i + 1);
    }

    public void RegisterAll()
    {
        UnregisterAll();
        taken.Clear();
        for (int i = 0; i < All.GetLength(0); i++)
        {
            uint m, k;
            if (TryParseKey(Settings.Get("hotkey." + All[i, 0]), out m, out k) && !RegisterHotKey(window.Handle, i + 1, m | NoRepeat, k))
                taken.Add(All[i, 0]);
        }
    }

    // Another program already uses the combination.
    public bool Taken(string action)
    {
        return taken.Contains(action);
    }

    IntPtr WndProc(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
    {
        long i = wp.ToInt64() - 1;
        if (msg == WM_HOTKEY && i >= 0 && i < All.GetLength(0))
        {
            handled = true;
            if (Pressed != null)
                Pressed(All[i, 0]);
        }

        return IntPtr.Zero;
    }

    // Without Ctrl, Alt or Win only function keys count. This also checks entries that someone wrote into the file by hand.
    public static bool TryParseKey(string v, out uint mod, out uint vk)
    {
        mod = vk = 0;
        var p = (v ?? "").Split(':');
        return p.Length == 2 && uint.TryParse(p[0], out mod) && uint.TryParse(p[1], out vk) && mod < 16 && vk > 0 && vk < 255 && ((mod & 11) != 0 || vk >= 0x70 && vk <= 0x87);
    }

    public static string Name(string v)
    {
        uint m, k;
        if (!TryParseKey(v, out m, out k))
            return null;
        var s = new StringBuilder();
        if ((m & 8) != 0)
            s.Append("Win + ");
        if ((m & 2) != 0)
            s.Append(Language.T("Ctrl") + " + ");
        if ((m & 1) != 0)
            s.Append("Alt + ");
        if ((m & 4) != 0)
            s.Append(Language.T("Shift") + " + ");
        return s + KeyName(KeyInterop.KeyFromVirtualKey((int)k));
    }

    static string KeyName(Key t)
    {
        switch (t)
        {
            case Key.Left: return "←";
            case Key.Right: return "→";
            case Key.Up: return "↑";
            case Key.Down: return "↓";
            case Key.Home: return Language.T("Home");
            case Key.End: return Language.T("End");
            case Key.PageUp: return Language.T("Page Up");
            case Key.PageDown: return Language.T("Page Down");
            case Key.Insert: return Language.T("Insert");
            case Key.Delete: return Language.T("Del");
            case Key.Space: return Language.T("Space");
            case Key.Return: return Language.T("Enter");
            case Key.Tab: return "Tab";
        }

        if (t >= Key.D0 && t <= Key.D9)
            return t.ToString().Substring(1);
        return t >= Key.NumPad0 && t <= Key.NumPad9 ? "Num " + t.ToString().Substring(6) : t.ToString();
    }

    public static bool IsModifierKey(Key t)
    {
        return new[] { Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt, Key.LeftShift, Key.RightShift, Key.LWin, Key.RWin, Key.ImeProcessed, Key.DeadCharProcessed }.Contains(t);
    }

    // Returns the reason why the combination is not possible, or null.
    public static string Objection(string action, ModifierKeys m, Key t, out string value)
    {
        value = (int)m + ":" + KeyInterop.VirtualKeyFromKey(t);
        if ((m & ~ModifierKeys.Shift) == ModifierKeys.None && !(t >= Key.F1 && t <= Key.F24))
            return Language.T("Requires Ctrl, Alt or Win");
        if (m == (ModifierKeys.Control | ModifierKeys.Alt) && AltGr.Contains(t))
            return Language.T("Used by AltGr, please choose other keys");
        for (int i = 0; i < All.GetLength(0); i++)
            if (All[i, 0] != action && Settings.Get("hotkey." + All[i, 0]) == value)
                return Language.T("Already used: {0}", Title(All[i, 0]));
        return null;
    }
}
