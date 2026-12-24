// Installiert die App für den aktuellen Benutzer, ohne Administratorrechte, und entfernt sie wieder.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

static class Einrichtung
{
    public const string EndeSignal = "Local\\DisplayAppEnde";
    const string Schluessel = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MotorizedDisplayControl";
    public static string Test; // gesetzt: alles in diesen Ordner, keine Registrierung, kein Start

    static string Ort(Environment.SpecialFolder o, string test)
    {
        return Test != null ? Path.Combine(Test, test) : Environment.GetFolderPath(o);
    }

    static string Ziel
    {
        get { return Path.Combine(Ort(Environment.SpecialFolder.LocalApplicationData, "Lokal"), "Programs", "MotorizedDisplayControl"); }
    }

    static string ZielExe
    {
        get { return Path.Combine(Ziel, "Display.exe"); }
    }

    static string StartOrdner
    {
        get { return Path.Combine(Ort(Environment.SpecialFolder.Programs, "Start"), "Display"); }
    }

    static string[] Verknuepfungen
    {
        get { return new[] { Path.Combine(StartOrdner, "Display.lnk"), Path.Combine(Ort(Environment.SpecialFolder.DesktopDirectory, "Desktop"), "Display.lnk") }; }
    }

    // Nur aus dem Quellordner läuft die App ohne Installation. Eine einzelne Datei daneben darf das nicht auslösen, sie könnte untergeschoben sein.
    public static bool Noetig()
    {
        string d = Path.GetDirectoryName(Einst.Exe);
        return !string.Equals(d, Ziel, StringComparison.OrdinalIgnoreCase) && !File.Exists(Path.Combine(d, "src", "Programm.cs"));
    }

    static bool GeraetDa()
    {
        try
        {
            using (new Motor())
                return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // --- Fenster

    static TextBlock Text(Panel p, string t, string farbe, double groesse, double oben)
    {
        var b = new TextBlock { Text = t, FontSize = groesse, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, oben, 0, 0) };
        b.SetResourceReference(TextBlock.ForegroundProperty, farbe);
        p.Children.Add(b);
        return b;
    }

    static Button Knopf(Panel p, string stil, string text, string id, Action tu)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource(stil), Content = text, Margin = new Thickness(4, 0, 4, 0) };
        Hauptfenster.Benennen(b, id, null);
        b.Click += delegate { tu(); };
        p.Children.Add(b);
        return b;
    }

    // vorhanden: Version, die schon installiert ist, sonst null
    public static Window Fenster(bool geraet, string vorhanden, Action<bool> installieren, Action demo)
    {
        var f = new Window
        {
            Title = "Display installieren",
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontSize = 14,
            UseLayoutRounding = true
        };
        var alles = new StackPanel { Width = 440 };
        f.Content = alles;
        var p = new StackPanel { Margin = new Thickness(28, 20, 28, 24) };
        alles.Children.Add(p);
        Text(p, vorhanden != null ? "Display aktualisieren" : "Display installieren", "Text", 24, 0).FontWeight = FontWeights.SemiBold;
        Text(p, vorhanden != null ? "Installiert ist Version " + vorhanden + ", neu ist " + Programm.Version + ". Deine Einstellungen und Favoriten bleiben." : "Dreht und klappt das motorisierte Display per Klick, Tastenkürzel oder über das Symbol neben der Uhr.", "Leise", 14, 8);

        var z = new DockPanel();
        var zeichen = new TextBlock { Text = geraet ? "\uE73E" : "\uE7BA", Style = (Style)Application.Current.FindResource("Zeichen"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 12, 0) };
        zeichen.SetResourceReference(TextBlock.ForegroundProperty, geraet ? "Akzent" : "Achtung");
        z.Children.Add(zeichen);
        z.Children.Add(Text(new StackPanel(), "", "Text", 14, 0).Loslassen(geraet ? "Dein Notebook wird unterstützt." : "Die Motorsteuerung wurde nicht gefunden. Die App bewegt nur das Display des ThinkBook Plus G7 Auto Twist. Ausprobieren kannst du sie trotzdem."));
        p.Children.Add(new Border { Style = (Style)Application.Current.FindResource("Kartenrahmen"), Padding = new Thickness(16, 13, 16, 14), Margin = new Thickness(0, 18, 0, 4), Child = z });

        var auto = new CheckBox { Style = (Style)Application.Current.FindResource("Schalter"), VerticalAlignment = VerticalAlignment.Center, IsChecked = vorhanden != null && Einst.AutostartVon(ZielExe) };
        Hauptfenster.Benennen(auto, "i_auto", "Mit Windows starten");
        var a = new DockPanel();
        DockPanel.SetDock(auto, Dock.Right);
        a.Children.Add(auto);
        a.Children.Add(Text(new StackPanel(), "", "Text", 14, 0).Loslassen("Mit Windows starten"));
        p.Children.Add(new Border { Style = (Style)Application.Current.FindResource("Kartenrahmen"), Padding = new Thickness(16, 13, 16, 14), Child = a });

        Text(p, "Halte rund ums Display Platz frei, wenn du es bewegst. Beim Installieren bewegt sich nichts, und Administratorrechte sind nicht nötig.", "Leise", 12, 16);
        Text(p, "Freie Software unter der MIT-Lizenz, ohne Gewähr und nicht von Lenovo. Die Texte stehen in der App unter „Info und Lizenz“.", "Leise", 12, 8);

        var k = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        var fuss = new Border { Padding = new Thickness(24, 20, 24, 20), BorderThickness = new Thickness(0, 1, 0, 0), Child = k };
        fuss.SetResourceReference(Border.BackgroundProperty, "Fuss");
        fuss.SetResourceReference(Border.BorderBrushProperty, "Trenner");
        alles.Children.Add(fuss);
        var los = Knopf(k, "Akzentknopf", vorhanden != null ? "Aktualisieren" : "Installieren", "i_installieren", () =>
        {
            f.Close();
            installieren(auto.IsChecked == true);
        });
        los.IsEnabled = geraet;
        los.IsDefault = true;
        Knopf(k, "Knopf", "Ohne Motor testen", "i_demo", () =>
        {
            f.Close();
            demo();
        });
        f.SourceInitialized += delegate { Stil.Rahmen(f, Stil.AppDunkel, Stil.Mica, "Grund"); };
        return f;
    }

    static TextBlock Loslassen(this TextBlock b, string text)
    {
        ((Panel)b.Parent).Children.Remove(b);
        b.Text = text;
        b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    public static void Fragen()
    {
        string vorhanden = File.Exists(ZielExe) ? FileVersionInfo.GetVersionInfo(ZielExe).FileVersion : null;
        Version v;
        if (vorhanden != null)
            vorhanden = Version.TryParse(vorhanden, out v) ? v.ToString(3) : "unbekannt";
        Fenster(GeraetDa(), vorhanden, auto =>
        {
            Installieren(auto);
            Process.Start(new ProcessStartInfo(ZielExe) { UseShellExecute = false, WorkingDirectory = Ziel });
        }, () => Process.Start(new ProcessStartInfo(Einst.Exe, "--demo") { UseShellExecute = false })).ShowDialog();
    }

    // --- Installieren und entfernen

    static void LaufendeAppBeenden()
    {
        EventWaitHandle e;
        if (Test != null || !EventWaitHandle.TryOpenExisting(EndeSignal, out e))
            return;
        e.Set();
        e.Dispose();
        Thread.Sleep(800);
    }

    public static void Installieren(bool autostart)
    {
        LaufendeAppBeenden();
        Directory.CreateDirectory(Ziel);
        var daten = File.ReadAllBytes(Einst.Exe);
        for (int i = 0;; i++)
            try
            {
                File.WriteAllBytes(ZielExe, daten);
                break;
            }
            catch (IOException)
            {
                if (i >= 8)
                    throw new Exception("Die alte Version läuft noch. Beende sie über das Symbol neben der Uhr und versuch es noch einmal.");
                Thread.Sleep(500);
            }

        foreach (var v in Verknuepfungen)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(v));
            Verknuepfung.Schreibe(v, ZielExe, Ziel, "Motorisiertes Display steuern");
        }

        if (Test != null)
            return;
        using (var r = Registry.CurrentUser.CreateSubKey(Schluessel))
        {
            r.SetValue("DisplayName", "Display (Motorized Display Control)");
            r.SetValue("DisplayVersion", Programm.Version);
            r.SetValue("DisplayIcon", ZielExe);
            r.SetValue("InstallLocation", Ziel);
            r.SetValue("Publisher", "mpotthar");
            r.SetValue("UninstallString", "\"" + ZielExe + "\" --deinstallieren");
            r.SetValue("NoModify", 1);
            r.SetValue("NoRepair", 1);
            r.SetValue("EstimatedSize", daten.Length / 1024);
        }

        Einst.AutostartSetzen(ZielExe, autostart);
    }

    public static void Deinstallieren()
    {
        if (MessageBox.Show("Display von diesem Notebook entfernen?\n\nEinstellungen und Favoriten werden mit gelöscht.", "Display", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        Entfernen();
        MessageBox.Show("Display wurde entfernt.", "Display", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // Löscht nur, was die Installation angelegt hat. Fremde Dateien im Ordner bleiben.
    public static void Entfernen()
    {
        LaufendeAppBeenden();
        foreach (var v in Verknuepfungen)
            if (File.Exists(v) && string.Equals(Verknuepfung.Ziel(v), ZielExe, StringComparison.OrdinalIgnoreCase))
                File.Delete(v);
        if (Directory.Exists(StartOrdner) && Directory.GetFileSystemEntries(StartOrdner).Length == 0)
            Directory.Delete(StartOrdner);
        if (Test == null)
        {
            Einst.AutostartSetzen(ZielExe, false);
            Registry.CurrentUser.DeleteSubKeyTree(Schluessel, false);
        }

        foreach (var n in new[] { "Einstellungen.ini", "Einstellungen.ini.neu", "Protokoll.txt" })
            if (Directory.Exists(Ziel))
                File.Delete(Path.Combine(Ziel, n));

        // Eine laufende Programmdatei kann sich nicht selbst löschen. Das übernimmt cmd, sobald sie beendet ist.
        // Die Pfade gehen als Umgebungsvariablen hinüber, damit Sonderzeichen darin nichts auslösen. rmdir ohne /s löscht nur einen leeren Ordner.
        var s = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /v:on /c for /l %i in (1,1,15) do @if exist \"!MDC_EXE!\" (\"%SystemRoot%\\System32\\ping.exe\" -n 2 127.0.0.1 >nul & del /f /q \"!MDC_EXE!\") & rmdir \"!MDC_DIR!\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Environment.SystemDirectory
        };
        s.EnvironmentVariables["MDC_EXE"] = ZielExe;
        s.EnvironmentVariables["MDC_DIR"] = Ziel;
        Process.Start(s);
    }
}

// Verknüpfungen (.lnk) über die Windows-Schnittstelle
static class Verknuepfung
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink
    {
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder datei, int laenge, IntPtr daten, uint art);
        void GetIDList(out IntPtr p);
        void SetIDList(IntPtr p);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int laenge);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int laenge);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int laenge);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k);
        void SetHotkey(short k);
        void GetShowCmd(out int s);
        void SetShowCmd(int s);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int laenge, out int nr);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int nr);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint frei);
        void Resolve(IntPtr fenster, uint art);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }

    public static void Schreibe(string datei, string ziel, string ordner, string text)
    {
        var l = (IShellLinkW)new ShellLink();
        l.SetPath(ziel);
        l.SetWorkingDirectory(ordner);
        l.SetIconLocation(ziel, 0);
        l.SetDescription(text);
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(datei, true);
    }

    public static string Ziel(string datei)
    {
        var l = (IShellLinkW)new ShellLink();
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(datei, 0);
        var s = new System.Text.StringBuilder(1024);
        l.GetPath(s, s.Capacity, IntPtr.Zero, 4);
        return s.ToString();
    }
}
