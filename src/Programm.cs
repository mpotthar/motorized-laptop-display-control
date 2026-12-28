// Programmstart und Befehlszeile. Die Aufrufe stehen in CONTRIBUTING.md.
using System;
using System.IO;
using System.Reflection;
using System.Windows;

static class Programm
{
    public static string Version
    {
        get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
    }

    [STAThread]
    static int Main(string[] a)
    {
        string aktion = a.Length > 0 ? a[0].ToLowerInvariant() : null;
        string test = a.Length > 2 && a[1] == "--test" ? a[2] : null;
        try
        {
            switch (aktion)
            {
                case null:
                    return Einrichtung.Noetig() ? Oberflaeche(app => Einrichtung.Fragen()) : Starten("haupt");
                case "--tray":
                    return Starten(null);
                case "--demo": // [ini] [klein]
                    Probe(a.Length > 1 ? a[1] : null);
                    return Starten(a.Length > 2 ? "schnell" : "haupt");
                case "--vorschau": // <Ordner> [en]
                    Probe(null);
                    Sprache.Windows = a.Length > 2 ? a[2] : "de";
                    return Oberflaeche(app => Vorschau.Bilder(app, a[1]));
                case "--pruefe": // <ini> <Fälle> <Ausgabe>
                    Probe(a[1]);
                    Sprache.Windows = "de";
                    Pruefung.Rechne(a[2], a[3]);
                    return 0;
                case "--pruefe-fenster": // <Ausgabe>
                    Probe(null);
                    Sprache.Windows = "de";
                    return Oberflaeche(app => Pruefung.Fenster(app, a[1]));
                case "--deinstallieren":
                    Einst.Laden();
                    return Oberflaeche(app => Einrichtung.Deinstallieren());
                case "--einrichten-test": // <Ordner>
                    Einrichtung.Test = a[1];
                    Einrichtung.Installieren(false);
                    return 0;
                case "--deinstallieren-test": // <Ordner>
                    Einrichtung.Test = a[1];
                    Einrichtung.Entfernen();
                    return 0;
                default:
                    return Befehl(aktion, test);
            }
        }
        catch (Exception e)
        {
            if (aktion == "--vorschau" && a.Length > 1)
                File.WriteAllText(Path.Combine(a[1], "Fehler.txt"), e.ToString());
            else if (test != null)
                File.AppendAllText(test, aktion + ": FEHLER " + e.Message + Environment.NewLine);
            else
                MessageBox.Show(e.Message, "Display", MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }
    }

    // Ohne Gerät: eigene Einstellungen, kein Autostart, kein Protokoll.
    static void Probe(string ini)
    {
        Einst.Demo = true;
        Einst.Datei = ini;
    }

    static Application Rahmen()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Stil.Einrichten(app);
        return app;
    }

    static int Starten(string fenster)
    {
        var app = Rahmen();
        if (new Anwendung(app).Starten(fenster))
            app.Run();
        return 0;
    }

    static int Oberflaeche(Action<Application> tu)
    {
        var app = Rahmen();
        tu(app);
        return 0;
    }

    // Einzelner Befehl, zum Beispiel aus einer eigenen Verknüpfung. Mit --test wird nur gerechnet und nichts bewegt.
    static int Befehl(string aktion, string test)
    {
        Einst.Laden();
        using (var m = new Motor())
        {
            if (aktion != "status" && test == null)
            {
                m.Ausfuehren(aktion);
                return 0;
            }

            m.Status();
            string info = m.Laeuft ? Sprache.T("Drehwinkel {0}°, Deckel {1}°, Motor läuft", m.X, m.Y) : Sprache.T("Drehwinkel {0}°, Deckel {1}°, Motor steht", m.X, m.Y);
            if (aktion != "status")
            {
                int z, zy;
                Schutz.Befehl(aktion, m.X, m.Y, out z, out zy, out info);
            }

            if (test != null)
                File.AppendAllText(test, info + Environment.NewLine);
            else
                MessageBox.Show(info, "Display");
            return 0;
        }
    }
}
