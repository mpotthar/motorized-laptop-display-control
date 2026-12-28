// Colors and window background matching Windows: light/dark, accent color, high contrast, Mica and acrylic.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

static class Theme
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);
    [DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Margins r);

    [StructLayout(LayoutKind.Sequential)]
    struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    public const int Mica = 2, Acrylic = 3;
    const int DarkMode = 20, Corners = 33, Backdrop = 38, CloakAttribute = 13;
    const string KeyPath = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static string Forced; // "light" or "dark" for preview images, otherwise like Windows
    public static event Action ThemeChanged;

    public static bool AppDark
    {
        get { return Dark("AppsUseLightTheme"); }
    }

    // Taskbar, quick panel and menu follow the Windows mode, not the app mode.
    public static bool SystemDark
    {
        get { return Dark("SystemUsesLightTheme"); }
    }

    static bool Dark(string value)
    {
        if (Forced != null)
            return Forced == "dark";
        object v = Registry.GetValue(KeyPath, value, 1);
        return v is int && (int)v == 0;
    }

    public static bool Motion
    {
        get { return Forced == null && SystemParameters.ClientAreaAnimation; }
    }

    // --- Load

    static Stream Resource(string name)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    }

    public static object Xaml(string name)
    {
        return XamlReader.Parse(Language.Xaml(ResourceText(name)));
    }

    public static string ResourceText(string name)
    {
        using (var r = new StreamReader(Resource(name)))
            return r.ReadToEnd();
    }

    // Once at startup. After that Windows reports every change of appearance.
    public static void Initialize(Application app)
    {
        app.Resources = (ResourceDictionary)Xaml("Styles.xaml");
        ApplyColors(app.Resources, AppDark);
        if (Forced != null)
            return;
        UserPreferenceChangedEventHandler fresh = delegate
        {
            app.Dispatcher.BeginInvoke(new Action(() =>
            {
                ApplyColors(app.Resources, AppDark);
                if (ThemeChanged != null)
                    ThemeChanged();
            }));
        };
        SystemEvents.UserPreferenceChanged += fresh;
        app.Exit += delegate { SystemEvents.UserPreferenceChanged -= fresh; };
    }

    // --- Colors

    static Color F(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    // Windows stores seven shades of the accent color, four bytes each: 0 to 2 lighter, 3 the color itself, 4 to 6 darker.
    static Color Accent(bool dark)
    {
        var p = Forced != null ? null : Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette", null) as byte[];
        int i = dark ? 4 : 16;
        return p != null && p.Length >= 28 ? Color.FromRgb(p[i], p[i + 1], p[i + 2]) : F(dark ? "#60CDFF" : "#005FB8");
    }

    static void Set(ResourceDictionary r, string name, Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        r[name] = b;
    }

    static Color WithAlpha(Color c, double opacity)
    {
        return Color.FromArgb((byte)(opacity * 255), c.R, c.G, c.B);
    }

    static readonly string[] ColorNames =
    {
        "Base", "PanelBase", "Layer", "Text", "Muted", "Disabled", "Surface", "SurfaceHover", "SurfacePressed", "Edge", "Card", "CardEdge",
        "Subtle", "SubtlePressed", "Divider", "Strong", "Track", "SwitchOff", "Knob", "Panel", "Device", "DeviceInner", "Menu", "MenuEdge", "Footer",
        "Overlay", "Error", "ErrorBase", "Warning", "WarningBase", "Notice", "Tint", "FooterEdge"
    };
    static readonly string[] DarkColors =
    {
        "#202020", "#282A2D", "#4C3A3A3A", "#FFFFFF", "#C5FFFFFF", "#5DFFFFFF", "#0FFFFFFF", "#17FFFFFF", "#08FFFFFF", "#15FFFFFF", "#0DFFFFFF", "#22000000",
        "#0FFFFFFF", "#0AFFFFFF", "#15FFFFFF", "#8BFFFFFF", "#33FFFFFF", "#19000000", "#454545", "#F3F3F3", "#26FFFFFF", "#40000000", "#2C2C2C", "#33FFFFFF", "#2D000000",
        "#80000000", "#FF99A4", "#442726", "#FCE100", "#433519", "#14FFFFFF", "#E6242629", "#40000000"
    };
    static readonly string[] LightColors =
    {
        "#F3F3F3", "#EEF1F5", "#80FFFFFF", "#E4000000", "#9E000000", "#5C000000", "#B3FFFFFF", "#80F9F9F9", "#4DF9F9F9", "#1A000000", "#B3FFFFFF", "#12000000",
        "#0A000000", "#06000000", "#14000000", "#72000000", "#2B000000", "#06000000", "#FFFFFF", "#3A3A3A", "#22000000", "#B3FFFFFF", "#F9F9F9", "#22000000", "#0A000000",
        "#4D000000", "#C42B1C", "#FDE7E9", "#9D5D00", "#FFF4CE", "#B3FFFFFF", "#D9EEF1F5", "#14000000"
    };

    public static void ApplyColors(ResourceDictionary r, bool dark)
    {
        if (SystemParameters.HighContrast && Forced == null)
        {
            HighContrastColors(r);
            return;
        }

        var f = dark ? DarkColors : LightColors;
        for (int i = 0; i < ColorNames.Length; i++)
            Set(r, ColorNames[i], F(f[i]));
        var a = Accent(dark);
        Set(r, "Accent", a);
        Set(r, "AccentHover", WithAlpha(a, 0.9));
        Set(r, "AccentPressed", WithAlpha(a, 0.8));
        Set(r, "OnAccent", dark ? Colors.Black : Colors.White);
        var glow = new LinearGradientBrush(WithAlpha(a, 0.42), WithAlpha(a, 0), 90);
        glow.Freeze();
        r["Glow"] = glow;
    }

    static void HighContrastColors(ResourceDictionary r)
    {
        Color window = SystemColors.WindowColor, text = SystemColors.WindowTextColor, highlight = SystemColors.HighlightColor;
        foreach (var n in ColorNames)
            Set(r, n, window);
        foreach (var n in new[] { "Text", "Muted", "Edge", "CardEdge", "Divider", "Strong", "Track", "Panel", "Device", "MenuEdge", "Error", "Warning", "FooterEdge" })
            Set(r, n, text);
        Set(r, "Disabled", SystemColors.GrayTextColor);
        foreach (var n in new[] { "Accent", "AccentHover", "AccentPressed" })
            Set(r, n, highlight);
        Set(r, "OnAccent", SystemColors.HighlightTextColor);
        Set(r, "Subtle", WithAlpha(highlight, 0.35));
        Set(r, "SubtlePressed", WithAlpha(highlight, 0.5));
        Set(r, "SurfaceHover", WithAlpha(highlight, 0.35));
        Set(r, "Glow", WithAlpha(highlight, 0.35));
    }

    // --- Window

    static void SetAttribute(Window w, int attribute, int value)
    {
        DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, attribute, ref value, 4);
    }

    // Mica and acrylic exist since Windows 11 22H2. Otherwise and with high contrast a solid color is used.
    public static void ApplyFrame(Window w, bool dark, int backdrop, string fallback)
    {
        new WindowInteropHelper(w).EnsureHandle();
        SetAttribute(w, DarkMode, dark ? 1 : 0);
        SetAttribute(w, Corners, 2);
        bool useBackdrop = Forced == null && !SystemParameters.HighContrast && Environment.OSVersion.Version.Build >= 22621;
        SetAttribute(w, Backdrop, useBackdrop ? backdrop : 1);
        var source = HwndSource.FromHwnd(new WindowInteropHelper(w).Handle);
        var r = new Margins();
        if (useBackdrop)
            r.Left = r.Right = r.Top = r.Bottom = -1;
        DwmExtendFrameIntoClientArea(source.Handle, ref r);
        source.CompositionTarget.BackgroundColor = useBackdrop ? Colors.Transparent : ((SolidColorBrush)w.FindResource(fallback)).Color;
        if (useBackdrop)
            w.Background = Brushes.Transparent;
        else
            w.SetResourceReference(Control.BackgroundProperty, fallback);
    }

    // Cloaks a window while it is still moving into place, so nothing flashes.
    public static void Cloak(Window w, bool on)
    {
        SetAttribute(w, CloakAttribute, on ? 1 : 0);
    }
}
