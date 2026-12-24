// Farben und Fensterhintergrund passend zu Windows: hell/dunkel, Akzentfarbe, Hochkontrast, Mica und Acryl.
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

static class Stil
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attribut, ref int wert, int groesse);
    [DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Raender r);

    [StructLayout(LayoutKind.Sequential)]
    struct Raender
    {
        public int Links, Rechts, Oben, Unten;
    }

    public const int Mica = 2, Acryl = 3;
    const int Dunkelmodus = 20, Ecken = 33, Hintergrund = 38, Verhuellt = 13;
    const string Schluessel = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static string Fest; // "hell" oder "dunkel" für Vorschaubilder, sonst wie Windows
    public static event Action Gewechselt;

    public static bool AppDunkel
    {
        get { return Dunkel("AppsUseLightTheme"); }
    }

    // Taskleiste, Schnellfenster und Menü folgen dem Windows-Modus, nicht dem App-Modus.
    public static bool SystemDunkel
    {
        get { return Dunkel("SystemUsesLightTheme"); }
    }

    static bool Dunkel(string wert)
    {
        if (Fest != null)
            return Fest == "dunkel";
        object v = Registry.GetValue(Schluessel, wert, 1);
        return v is int && (int)v == 0;
    }

    public static bool Bewegung
    {
        get { return Fest == null && SystemParameters.ClientAreaAnimation; }
    }

    // --- Laden

    static Stream Ressource(string name)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    }

    public static object Xaml(string name)
    {
        using (var s = Ressource(name))
            return XamlReader.Load(s);
    }

    public static string Datei(string name)
    {
        using (var r = new StreamReader(Ressource(name)))
            return r.ReadToEnd();
    }

    // Einmal beim Start. Danach meldet Windows jede Änderung der Darstellung.
    public static void Einrichten(Application app)
    {
        app.Resources = (ResourceDictionary)Xaml("Stil.xaml");
        Farben(app.Resources, AppDunkel);
        if (Fest != null)
            return;
        UserPreferenceChangedEventHandler neu = delegate
        {
            app.Dispatcher.BeginInvoke(new Action(() =>
            {
                Farben(app.Resources, AppDunkel);
                if (Gewechselt != null)
                    Gewechselt();
            }));
        };
        SystemEvents.UserPreferenceChanged += neu;
        app.Exit += delegate { SystemEvents.UserPreferenceChanged -= neu; };
    }

    // --- Farben

    static Color F(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }

    // Windows legt zur Akzentfarbe sieben Abstufungen ab, je vier Byte: 0 bis 2 heller, 3 die Farbe selbst, 4 bis 6 dunkler.
    static Color Akzent(bool dunkel)
    {
        var p = Fest != null ? null : Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette", null) as byte[];
        int i = dunkel ? 4 : 16;
        return p != null && p.Length >= 28 ? Color.FromRgb(p[i], p[i + 1], p[i + 2]) : F(dunkel ? "#60CDFF" : "#005FB8");
    }

    static void Setze(ResourceDictionary r, string name, Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        r[name] = b;
    }

    static Color Durchsichtig(Color c, double deckung)
    {
        return Color.FromArgb((byte)(deckung * 255), c.R, c.G, c.B);
    }

    static readonly string[] Namen =
    {
        "Grund", "Fluegrund", "Ebene", "Text", "Leise", "Aus", "Flaeche", "FlaecheHover", "FlaecheDruck", "Kante", "Karte", "KartenKante",
        "Hauch", "HauchDruck", "Trenner", "Stark", "Spur", "SchalterAus", "Griff", "Panel", "Geraet", "GeraetInnen", "Menue", "MenueKante", "Fuss",
        "Schleier", "Fehler", "FehlerGrund", "Achtung", "AchtungGrund", "Hinweis", "Toenung", "FussKante"
    };
    static readonly string[] Dunkle =
    {
        "#202020", "#282A2D", "#4C3A3A3A", "#FFFFFF", "#C5FFFFFF", "#5DFFFFFF", "#0FFFFFFF", "#17FFFFFF", "#08FFFFFF", "#15FFFFFF", "#0DFFFFFF", "#22000000",
        "#0FFFFFFF", "#0AFFFFFF", "#15FFFFFF", "#8BFFFFFF", "#33FFFFFF", "#19000000", "#454545", "#F3F3F3", "#26FFFFFF", "#40000000", "#2C2C2C", "#33FFFFFF", "#2D000000",
        "#80000000", "#FF99A4", "#442726", "#FCE100", "#433519", "#14FFFFFF", "#E6242629", "#40000000"
    };
    static readonly string[] Helle =
    {
        "#F3F3F3", "#EEF1F5", "#80FFFFFF", "#E4000000", "#9E000000", "#5C000000", "#B3FFFFFF", "#80F9F9F9", "#4DF9F9F9", "#1A000000", "#B3FFFFFF", "#12000000",
        "#0A000000", "#06000000", "#14000000", "#72000000", "#2B000000", "#06000000", "#FFFFFF", "#3A3A3A", "#22000000", "#B3FFFFFF", "#F9F9F9", "#22000000", "#0A000000",
        "#4D000000", "#C42B1C", "#FDE7E9", "#9D5D00", "#FFF4CE", "#B3FFFFFF", "#D9EEF1F5", "#14000000"
    };

    public static void Farben(ResourceDictionary r, bool dunkel)
    {
        if (SystemParameters.HighContrast && Fest == null)
        {
            Kontrastfarben(r);
            return;
        }

        var f = dunkel ? Dunkle : Helle;
        for (int i = 0; i < Namen.Length; i++)
            Setze(r, Namen[i], F(f[i]));
        var a = Akzent(dunkel);
        Setze(r, "Akzent", a);
        Setze(r, "AkzentHover", Durchsichtig(a, 0.9));
        Setze(r, "AkzentDruck", Durchsichtig(a, 0.8));
        Setze(r, "AufAkzent", dunkel ? Colors.Black : Colors.White);
        var schein = new LinearGradientBrush(Durchsichtig(a, 0.42), Durchsichtig(a, 0), 90);
        schein.Freeze();
        r["Schein"] = schein;
    }

    static void Kontrastfarben(ResourceDictionary r)
    {
        Color fenster = SystemColors.WindowColor, text = SystemColors.WindowTextColor, wahl = SystemColors.HighlightColor;
        foreach (var n in Namen)
            Setze(r, n, fenster);
        foreach (var n in new[] { "Text", "Leise", "Kante", "KartenKante", "Trenner", "Stark", "Spur", "Panel", "Geraet", "MenueKante", "Fehler", "Achtung", "FussKante" })
            Setze(r, n, text);
        Setze(r, "Aus", SystemColors.GrayTextColor);
        foreach (var n in new[] { "Akzent", "AkzentHover", "AkzentDruck" })
            Setze(r, n, wahl);
        Setze(r, "AufAkzent", SystemColors.HighlightTextColor);
        Setze(r, "Hauch", Durchsichtig(wahl, 0.35));
        Setze(r, "HauchDruck", Durchsichtig(wahl, 0.5));
        Setze(r, "FlaecheHover", Durchsichtig(wahl, 0.35));
        Setze(r, "Schein", Durchsichtig(wahl, 0.35));
    }

    // --- Fenster

    static void Attribut(Window w, int attribut, int wert)
    {
        DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, attribut, ref wert, 4);
    }

    // Mica und Acryl gibt es ab Windows 11 22H2. Sonst und bei Hochkontrast bleibt eine feste Farbe.
    public static void Rahmen(Window w, bool dunkel, int hintergrund, string ersatz)
    {
        new WindowInteropHelper(w).EnsureHandle();
        Attribut(w, Dunkelmodus, dunkel ? 1 : 0);
        Attribut(w, Ecken, 2);
        bool echt = Fest == null && !SystemParameters.HighContrast && Environment.OSVersion.Version.Build >= 22621;
        Attribut(w, Hintergrund, echt ? hintergrund : 1);
        var quelle = HwndSource.FromHwnd(new WindowInteropHelper(w).Handle);
        var r = new Raender();
        if (echt)
            r.Links = r.Rechts = r.Oben = r.Unten = -1;
        DwmExtendFrameIntoClientArea(quelle.Handle, ref r);
        quelle.CompositionTarget.BackgroundColor = echt ? Colors.Transparent : ((SolidColorBrush)w.FindResource(ersatz)).Color;
        if (echt)
            w.Background = Brushes.Transparent;
        else
            w.SetResourceReference(Control.BackgroundProperty, ersatz);
    }

    // Verhüllt ein Fenster, solange es noch an seinen Platz rückt. So blitzt nichts auf.
    public static void Verhuellen(Window w, bool an)
    {
        Attribut(w, Verhuellt, an ? 1 : 0);
    }
}
