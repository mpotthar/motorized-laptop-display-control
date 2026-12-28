// Rechnet Schutzregeln und Abläufe ohne Gerät durch. Genutzt von scripts/Testen.ps1.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

static class Pruefung
{
    static bool Warte(Func<bool> fertig, int ms)
    {
        var ende = DateTime.UtcNow.AddMilliseconds(ms);
        while (!fertig())
        {
            if (DateTime.UtcNow > ende)
                return false;
            Application.Current.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle);
            Thread.Sleep(10);
        }

        return true;
    }

    static void Maus(UIElement e, RoutedEvent art)
    {
        e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = art });
    }

    // Bedient das Schnellfenster im Demo-Modus so, wie es ungeduldige Nutzer tun: schnell hintereinander.
    public static void Fenster(Application wpf, string ausgabe)
    {
        Stil.Fest = "dunkel";
        Stil.Farben(wpf.Resources, true);
        Einst.Setze("mittelage", "-2");
        var app = new Anwendung(wpf);
        var st = app.Steuerung;
        st.Starten();
        var f = app.Schnell = new Schnellfenster(app);
        f.Zeige();
        var regler = (Slider)f.W.FindName("Regler");
        var mitte = (Button)f.W.FindName("mitte");
        Func<bool> steht = () => st.Bekannt && !st.Arbeitet;
        using (var aus = new StreamWriter(ausgabe))
        {
            Action<string, bool> sage = (name, ok) => aus.WriteLine((ok ? "ok " : "FEHLER ") + name);
            Warte(steht, 3000);
            Warte(() => false, 300);

            var vorher = f.Ort();
            st.Melde("Eine lange Meldung, die über mehrere Zeilen läuft und das Fenster deutlich höher macht als vorher", Ton.Fehler);
            Warte(() => false, 300);
            var hoch = f.Ort();
            st.Ruhe();
            Warte(() => false, 300);
            var nachher = f.Ort();
            sage("Fenster wächst nach oben", hoch.Oben < vorher.Oben && hoch.Unten == vorher.Unten);
            sage("Fenster kommt zurück", nachher.Oben == vorher.Oben && nachher.Unten == vorher.Unten);

            st.Los("winkel:28");
            Warte(steht, 4000);
            st.Los("links");
            sage("Befehl in der Pause angenommen", st.Arbeitet);
            sage("Befehl in der Pause ausgeführt (" + (Warte(steht, 5000) ? "" + st.X : "hängt") + ")", st.X == 43);

            Maus(regler, UIElement.PreviewMouseLeftButtonDownEvent);
            regler.Value = 0.5;
            Maus(regler, UIElement.PreviewMouseLeftButtonUpEvent);
            Warte(() => st.Arbeitet, 1000);
            bool bleibt = Math.Abs(regler.Value - 0.5) < 0.03;
            Warte(steht, 6000);
            sage("Regler dreht (" + st.X + ")", st.X == -47);
            sage("Regler bleibt am Ziel", bleibt && Math.Abs(regler.Value - 0.5) < 0.03);

            Einst.Setze("gesperrt", true);
            st.Ruhe();
            sage("Sperre ohne Meldungskasten", ((Border)f.W.FindName("Leiste")).Visibility == Visibility.Collapsed && !regler.IsEnabled);
            Einst.Setze("gesperrt", false);
            st.Ruhe();

            st.Los("mitte");
            Warte(steht, 6000);
            sage("Eigene Mitte (" + st.X + ")", st.X == -2 && regler.Value == 0 && !mitte.IsEnabled && ((TextBlock)f.W.FindName("Winkel")).Text == "Mitte");
            var ende = f.Ort();
            sage("Fenster ist nicht gewandert", ende.Oben == vorher.Oben && ende.Links == vorher.Links);

            var alt = app.Haupt = new Hauptfenster(app);
            alt.Seite("einstellungen");
            app.SpracheWechseln("en");
            Warte(() => app.Haupt != alt, 2000);
            var titel = (TextBlock)app.Haupt.W.FindName("Titel");
            var stand = (TextBlock)app.Haupt.W.FindName("Winkel");
            sage("Sprache wechselt im Betrieb (" + titel.Text + ", " + stand.Text + ")", titel.Text == "Settings" && stand.Text == "Center" && app.Schnell == null);
        }

        app.Beendet = true;
        app.Haupt.W.Close();
    }

    // Zeilen: "Drehwinkel Deckelwinkel Aktion", "ablauf Aktion Winkel Antwortcodes…", "ziel …", "taste Zusatz:Code" oder "anonym Text…"
    public static void Rechne(string faelle, string ausgabe)
    {
        using (var aus = new StreamWriter(ausgabe))
            foreach (var z in File.ReadAllLines(faelle))
            {
                var p = z.Split(' ');
                aus.WriteLine(z + " => " + (p[0] == "anonym" ? Hauptfenster.Anonym(z.Substring(7)) : p[0] == "taste" ? "" + (Tasten.Name(p[1]) ?? "ungültig") : p[0] == "ablauf" ? Ablauf(p) : p[0] == "einst" ? Einstellung(p) : p[0] == "fehler" ? Fehler(p) : p[0] == "ziel" ? Ziel(p) : Regel(p)));
            }
    }

    // "einst sperre", "einst zurueck" oder "einst name Text…". Antwortet mit dem, was danach gilt und was ein Neustart lesen würde.
    static string Einstellung(string[] p)
    {
        string datei = Einst.Datei;
        Einst.Laden();
        if (p[1] == "sperre")
            Einst.SperreErzwingen();
        else if (p[1] == "zurueck")
            Einst.Zuruecksetzen();
        else
            new Favorit { Nr = 2, X = 10, Y = 110, Name = string.Join("\n", p, 2, p.Length - 2) }.Schreibe();
        string jetzt = Stand();
        Einst.Datei = datei;
        Einst.Laden();
        return jetzt + ", nach Neustart " + Stand();
    }

    // "fehler fx fy x0 y0 x y Ziel": Fehlercodes des Geräts, Stellung vorher und nachher
    static string Fehler(string[] p)
    {
        Einst.Laden();
        var z = Array.ConvertAll(p.Skip(1).ToArray(), int.Parse);
        return Schutz.Geraetefehler(z[0], z[1], z[2], z[3], z[4], z[5], z[6], -1).Message + " | " + Stand();
    }

    // "ziel Abfrage läuft x Ziel y zielY": Stellung nach einer Drehung
    static string Ziel(string[] p)
    {
        Einst.Laden();
        var z = Array.ConvertAll(p.Skip(1).ToArray(), int.Parse);
        try
        {
            return Schutz.AmZiel(z[0], z[1] == 1, z[2], z[3], z[4], z[5]) ? "am Ziel" : "weiter abfragen";
        }
        catch (Exception e)
        {
            return e.Message + " | " + Stand();
        }
    }

    static string Stand()
    {
        return "gesperrt=" + Einst.Wert("gesperrt") + " schritt=" + Einst.Zahl("schritt") + " favoriten=" + Favorit.Alle().Count;
    }

    static string Regel(string[] p)
    {
        try
        {
            int x, y;
            string info;
            return Schutz.Befehl(p[2], int.Parse(p[0]), int.Parse(p[1]), out x, out y, out info) == null ? "nichts zu tun" : info;
        }
        catch (Exception e)
        {
            return "BLOCKIERT " + e.Message;
        }
    }

    static string Ablauf(string[] p)
    {
        Einst.Laden();
        int naechster = 3, winkel = int.Parse(p[2]);
        string schritte = "";
        try
        {
            Schutz.Ablauf(p[1], q =>
            {
                schritte += q + "; ";
                if (q.StartsWith("deckel:"))
                    return 0;
                if (q == "hinten" || q == "mitte")
                {
                    winkel = q == "mitte" ? Schutz.Mitte : 180;
                    return 0;
                }

                if (!q.StartsWith("winkel:"))
                    return int.Parse(p[naechster++]);
                winkel = int.Parse(q.Substring(7));
                return 0;
            }, () => winkel, () => p[1] == "auf" ? winkel : 111);
            return schritte + "fertig";
        }
        catch (Exception e)
        {
            return schritte + "MELDUNG " + e.Message;
        }
    }
}
