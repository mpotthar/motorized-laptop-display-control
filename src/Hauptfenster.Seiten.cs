// Die Seiten Favoriten, Tastenkürzel, Schutz, Einstellungen und Info.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

partial class Hauptfenster
{
    readonly Dictionary<string, Button> tastenKnopf = new Dictionary<string, Button>();
    CheckBox sperrschalter;
    TextBlock tastenHinweis;
    string aufnahme;

    public void BaueSeite()
    {
        F<StackPanel>("Liste").Children.Clear();
        tastenKnopf.Clear();
        sperrschalter = null;
        tastenHinweis = null;
        switch (seite)
        {
            case "favoriten": SeiteFavoriten(); break;
            case "tasten": SeiteTasten(); break;
            case "schutz": SeiteSchutz(); break;
            case "einstellungen": SeiteEinstellungen(); break;
            case "info": SeiteInfo(); break;
        }

        TastenZeigen();
    }

    // --- Bausteine

    static TextBlock Text(string t, string farbe, double groesse)
    {
        var b = new TextBlock { Text = t, FontSize = groesse, TextWrapping = TextWrapping.Wrap };
        b.SetResourceReference(TextBlock.ForegroundProperty, farbe);
        return b;
    }

    static Button Knopf(string text, string id, Action tu)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("Knopf"), Content = text };
        Benennen(b, id, null);
        b.Click += delegate { tu(); };
        return b;
    }

    static Button Symbolknopf(string zeichen, string id, string name, Action tu)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("Symbolknopf"), Content = zeichen, ToolTip = name, Margin = new Thickness(4, 0, 0, 0) };
        Benennen(b, id, name);
        b.Click += delegate { tu(); };
        return b;
    }

    void Abschnitt(string titel)
    {
        var l = F<StackPanel>("Liste");
        l.Children.Add(new TextBlock { Text = titel, Style = (Style)W.FindResource("Abschnitt"), Margin = new Thickness(1, l.Children.Count == 0 ? 0 : 20, 0, 8) });
    }

    void Absatz(string t)
    {
        var b = Text(t, "Leise", 13);
        b.Margin = new Thickness(1, 0, 0, 14);
        F<StackPanel>("Liste").Children.Add(b);
    }

    // Eine Zeile wie in den Windows-Einstellungen: Symbol, Titel, Erklärung, rechts die Bedienung.
    void Karte(string zeichen, FrameworkElement links, FrameworkElement rechts)
    {
        var d = new DockPanel { MinHeight = 36 };
        if (rechts != null)
        {
            rechts.VerticalAlignment = VerticalAlignment.Center;
            rechts.Margin = new Thickness(16, 0, 0, 0);
            DockPanel.SetDock(rechts, Dock.Right);
            d.Children.Add(rechts);
        }

        if (zeichen != null)
            d.Children.Add(new TextBlock { Text = zeichen, Style = (Style)W.FindResource("Zeichen"), FontSize = 18, Width = 20, Margin = new Thickness(2, 0, 18, 0) });
        links.VerticalAlignment = VerticalAlignment.Center;
        d.Children.Add(links);
        F<StackPanel>("Liste").Children.Add(new Border { Style = (Style)W.FindResource("Kartenrahmen"), Padding = new Thickness(16, 13, 16, 13), Margin = new Thickness(0, 0, 0, 4), Child = d });
    }

    void Karte(string zeichen, string titel, string erklaerung, FrameworkElement rechts)
    {
        var t = new StackPanel();
        t.Children.Add(Text(titel, "Text", 14));
        if (erklaerung != null)
            t.Children.Add(Text(erklaerung, "Leise", 12));
        Karte(zeichen, t, rechts);
    }

    CheckBox Schalter(string id, string zeichen, string titel, string erklaerung, Func<bool> ist, Action<bool> tu)
    {
        var c = new CheckBox { Style = (Style)W.FindResource("Schalter"), IsChecked = ist() };
        Benennen(c, "e_" + id, titel);
        Umschalter(c, ist, an =>
        {
            try
            {
                tu(an);
            }
            catch (Exception e)
            {
                c.IsChecked = ist();
                st.Melde("Das konnte nicht gespeichert werden: " + e.Message, Ton.Fehler);
            }
        });
        Karte(zeichen, titel, erklaerung, c);
        return c;
    }

    void Option(string k, string zeichen, string titel, string erklaerung, Action danach)
    {
        Schalter(k, zeichen, titel, erklaerung, () => Einst.An(k), an =>
        {
            Einst.Setze(k, an);
            if (danach != null)
                danach();
        });
    }

    void Zahl(string k, string zeichen, string titel, string erklaerung, string einheit)
    {
        var wert = Text(Einst.Zahl(k) + einheit, "Text", 14);
        wert.Width = 52;
        wert.TextAlignment = TextAlignment.Center;
        wert.VerticalAlignment = VerticalAlignment.Center;
        Benennen(wert, "e_" + k, null);
        Button minus = null, plus = null;
        Action grenzen = () =>
        {
            minus.IsEnabled = Einst.Zahl(k) > Einst.Kleinster(k);
            plus.IsEnabled = Einst.Zahl(k) < Einst.Groesster(k);
        };
        Func<string, int, Button> stufe = (z, r) =>
        {
            var b = Symbolknopf(z, "e_" + k + (r > 0 ? "_plus" : "_minus"), titel + (r > 0 ? " erhöhen" : " verringern"), () =>
            {
                Einst.Setze(k, Math.Max(Einst.Kleinster(k), Math.Min(Einst.Groesster(k), Einst.Zahl(k) + r * Einst.Stufe(k))).ToString());
                wert.Text = Einst.Zahl(k) + einheit;
                grenzen();
            });
            b.FontSize = 12;
            b.Width = b.Height = 32;
            b.Margin = new Thickness(0);
            b.ToolTip = null;
            return b;
        };
        minus = stufe("\uE738", -1);
        plus = stufe("\uE710", 1);
        grenzen();
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(minus);
        p.Children.Add(wert);
        p.Children.Add(plus);
        Karte(zeichen, titel, erklaerung, p);
    }

    // --- Seiten

    void SeiteFavoriten()
    {
        Absatz("Eine Stellung besteht aus Drehwinkel und Deckelwinkel. Du kannst bis zu " + Favorit.Max + " speichern.");
        var alle = Favorit.Alle();
        foreach (var f in alle)
        {
            var fav = f;
            string k = "fav:" + f.Nr;
            var name = new TextBox { Style = (Style)W.FindResource("Eingabe"), Text = f.Name, MaxLength = 24 };
            Benennen(name, "n_" + k, "Name des Favoriten");
            var lage = Text(f.Lage, "Leise", 12);
            lage.Margin = new Thickness(1, 5, 0, 0);
            name.LostKeyboardFocus += delegate { NameSpeichern(fav, name); };
            name.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                    NameSpeichern(fav, name);
            };
            var links = new StackPanel();
            links.Children.Add(name);
            links.Children.Add(lage);

            var rechts = new StackPanel { Orientation = Orientation.Horizontal };
            rechts.Children.Add(TastenKnopf(k));
            rechts.Children.Add(Symbolknopf("\uE72C", "u_" + k, "Mit der aktuellen Stellung überschreiben", () => Frage("„" + fav.Name + "“ überschreiben?", "Der Favorit bekommt die aktuelle Stellung des Displays.", "Überschreiben", () =>
            {
                app.FavoritMerken(fav);
            })));
            rechts.Children.Add(Symbolknopf("\uE74D", "l_" + k, "Löschen", () => Frage("„" + fav.Name + "“ löschen?", "Auch das Tastenkürzel dieses Favoriten wird entfernt.", "Löschen", () =>
            {
                fav.Loesche();
                app.Tasten.Anmelden();
                app.FavoritenGeaendert();
            })));
            Karte("\uE734", links, rechts);
        }

        if (alle.Count < Favorit.Max)
        {
            var neu = Knopf("Merken", "f_neu", () => app.FavoritMerken());
            neu.Style = (Style)W.FindResource("Akzentknopf");
            Karte("\uE710", "Aktuelle Stellung merken", "Stell das Display erst so ein, wie du es brauchst.", neu);
        }
    }

    void NameSpeichern(Favorit f, TextBox t)
    {
        string n = Favorit.Sauber(t.Text);
        if (n == f.Name || Favorit.Lies(f.Nr.ToString()) == null)
            return;
        f.Name = n.Length > 0 ? n : "Favorit " + f.Nr;
        t.Text = f.Name;
        f.Schreibe();
        app.FavoritenGeaendert(false);
    }

    void SeiteTasten()
    {
        tastenHinweis = Text("", "Leise", 13);
        tastenHinweis.Margin = new Thickness(1, 0, 0, 14);
        Benennen(tastenHinweis, "TastenHinweis", null);
        F<StackPanel>("Liste").Children.Add(tastenHinweis);
        TastenHinweis(null, false);
        for (int i = 0; i < Tasten.OhneFavoriten; i++)
            Karte(null, Tasten.Alle[i, 1], null, TastenKnopf(Tasten.Alle[i, 0]));
    }

    void SeiteSchutz()
    {
        Absatz("Diese Regeln gelten für alles, was über diese App läuft. Sprachbefehle und Plus Center von Lenovo laufen daran vorbei.");
        sperrschalter = Schalter("gesperrt", "\uE72E", "Motor sperren", "Die App bewegt dann nichts mehr, auch nicht per Tastenkürzel", () => st.Gesperrt, an => st.SperreUmschalten());
        Option("blockadesperre", "\uE7BA", "Nach einer Blockade sperren", "Wenn das Display vor dem Ziel stehen bleibt", null);
        Zahl("pause", "\uE916", "Pause zwischen Bewegungen", "Schont den Motor", " s");
        Abschnitt("Zuklappen");
        Option("zubestaetigen", "\uE73E", "Zweimal bestätigen", "Verhindert Zuklappen aus Versehen", null);
        Option("zumitte", "\uE8A0", "Nur aus der Mitte", "Verdreht zuklappen kann das Display beschädigen", null);
        Abschnitt("Grenzen");
        Zahl("maxlinks", "\uE76B", "Drehen nach links", "Share und Tablet brauchen 180°", "°");
        Zahl("maxrechts", "\uE76C", "Drehen nach rechts", null, "°");
        Zahl("mindeckel", "\uE7F8", "Drehen erst ab Deckelwinkel", "Hält Abstand zur Tastatur", "°");
    }

    void SeiteEinstellungen()
    {
        Abschnitt("App");
        Schalter("autostart", "\uE7E8", "Mit Windows starten", "Startet unauffällig im Hintergrund", () => Einst.Autostart, an => Einst.Autostart = an);
        Option("symbol", "\uE8BC", "Symbol neben der Uhr", "Ein Klick darauf öffnet das Schnellfenster", app.SymbolZeigen);
        Option("weiterlaufen", "\uE73F", "Beim Schließen weiterlaufen", "Sonst wirken die Tastenkürzel nicht mehr", null);
        Abschnitt("Bewegung");
        Zahl("schritt", "\uE7AD", "Drehschritt", "Pro Klick oder Tastendruck", "°");
        Zahl("aufwinkel", "\uE7F8", "Aufklappwinkel", "110° ist Lenovos Standard", "°");
        Option("ersatzweg", "\uE8CB", "Ersatzweg für Tablet und Share", "Dreht selbst auf 180°, wenn das Gerät den Befehl ablehnt. Nicht von Lenovo.", null);
        Abschnitt("Zurücksetzen und beenden");
        Karte("\uE777", "Auf Standard zurücksetzen", "Schutz, Tastenkürzel und Anzeige. Favoriten bleiben.", Knopf("Zurücksetzen", "e_reset", () =>
            Frage("Alles auf Standard?", "Schutz, Tastenkürzel und Anzeige werden zurückgesetzt. Deine Favoriten und eine eingeschaltete Motorsperre bleiben.", "Zurücksetzen", () =>
            {
                Einst.Zuruecksetzen();
                app.Tasten.Anmelden();
                app.SymbolZeigen();
                BaueSeite();
                st.Ruhe();
            })));
        Karte("\uE7E8", "App beenden", "Tastenkürzel und Symbol sind dann aus.", Knopf("Beenden", "e_ende", app.Beenden));
    }

    void SeiteInfo()
    {
        var name = new StackPanel();
        name.Children.Add(Text("Display", "Text", 18));
        name.Children.Add(Text("Motorized Display Control, Version " + Programm.Version, "Leise", 12));
        Karte("\uE7F4", name, Knopf("Diagnose kopieren", "i_diagnose", Diagnose));
        Karte("\uE8B7", "Protokoll und Einstellungen", "Beides liegt nur auf diesem Notebook", Knopf("Ordner öffnen", "i_ordner", () =>
            Process.Start(new ProcessStartInfo(System.IO.Path.GetDirectoryName(Einst.Exe)) { UseShellExecute = true, Verb = "open" })));

        Abschnitt("Datenschutz");
        Langtext("Datenschutz", "Die App baut keine Internetverbindung auf. Es gibt kein Konto, keine Werbung und keine Statistik. Kamera und Mikrofon benutzt sie nicht.");
        Abschnitt("Rechtliches");
        Langtext("Rechtliches", Stil.Datei("Rechtliches.txt"));
        Abschnitt("Lizenz");
        Langtext("Lizenz", Stil.Datei("LICENSE"));
    }

    void Langtext(string titel, string t)
    {
        var b = new TextBox
        {
            Text = t.Trim(),
            IsReadOnly = true,
            BorderThickness = new Thickness(0),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13,
            Padding = new Thickness(0),
            Background = null
        };
        b.SetResourceReference(Control.ForegroundProperty, "Text");
        b.SetResourceReference(TextBox.SelectionBrushProperty, "Akzent");
        Benennen(b, "i_text", titel);
        Karte(null, b, null);
    }

    // Meldungen können Pfade mit dem Benutzernamen und in „…“ den Namen eines Favoriten enthalten.
    public static string Anonym(string t)
    {
        t = t.Replace(System.IO.Path.GetDirectoryName(Einst.Exe), "<App-Ordner>").Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<Profil>");
        return System.Text.RegularExpressions.Regex.Replace(t, "„.*“", "„…“");
    }

    // Für Fehlermeldungen: bewusst ohne Namen, Pfade und Seriennummern.
    void Diagnose()
    {
        string t = "Display " + Programm.Version + "\r\nWindows " + Environment.OSVersion.Version + "\r\nMotor: " +
            (st.Bekannt ? "Drehwinkel " + st.X + ", Deckel " + st.Y : "nicht verbunden") + (st.Gesperrt ? ", gesperrt" : "") + "\r\nMeldung: " + (st.Meldung ?? "keine");
        t = Anonym(t);
        try
        {
            Clipboard.SetText(t);
            st.Melde("Kopiert. Der Text enthält keine persönlichen Angaben.", Ton.Info);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            st.Melde("Die Zwischenablage ist gerade belegt. Versuch es noch einmal.", Ton.Achtung);
        }
    }

    // --- Tastenkürzel aufnehmen

    Button TastenKnopf(string k)
    {
        var b = Knopf("", "t_" + k, () =>
        {
            aufnahme = k;
            app.Tasten.Abmelden();
            TastenHinweis("Drück jetzt die neue Kombination. Entf entfernt das Kürzel, Esc bricht ab.", false);
            TastenZeigen();
        });
        b.MinWidth = 168;
        tastenKnopf[k] = b;
        return b;
    }

    void TastenHinweis(string t, bool fehler)
    {
        if (tastenHinweis == null)
        {
            if (fehler)
                st.Melde(t, Ton.Achtung);
            return;
        }

        tastenHinweis.Text = t ?? "Klick auf ein Kürzel und drück dann die neue Kombination. Die Kürzel wirken überall in Windows, solange die App läuft.";
        tastenHinweis.SetResourceReference(TextBlock.ForegroundProperty, fehler ? "Fehler" : "Leise");
    }

    void TastenZeigen()
    {
        foreach (var p in tastenKnopf)
        {
            bool belegt = app.Tasten.Belegt(p.Key);
            string n = Tasten.Name(Einst.Wert("taste." + p.Key));
            p.Value.Content = aufnahme == p.Key ? "Tasten drücken …" : (n ?? "Nicht belegt") + (belegt ? " (belegt)" : "");
            p.Value.SetResourceReference(Control.ForegroundProperty, belegt ? "Fehler" : n == null ? "Leise" : "Text");
            p.Value.ToolTip = belegt ? "Ein anderes Programm nutzt diese Kombination schon." : null;
        }
    }

    void AufnahmeEnde(string wert)
    {
        if (aufnahme == null)
            return;
        string k = aufnahme;
        aufnahme = null;
        if (wert != null)
            Einst.Setze("taste." + k, wert);
        app.Tasten.Anmelden();
        TastenHinweis(null, false);
        TastenZeigen();
    }

    bool Aufnahme(KeyEventArgs e)
    {
        if (aufnahme == null)
            return false;
        e.Handled = true;
        var t = e.Key == Key.System ? e.SystemKey : e.Key;
        var m = Keyboard.Modifiers;
        if (Tasten.NurZusatztaste(t))
            return true;
        if (m == ModifierKeys.None && t == Key.Escape)
            AufnahmeEnde(null);
        else if (m == ModifierKeys.None && (t == Key.Delete || t == Key.Back))
            AufnahmeEnde("");
        else
        {
            string wert, einwand = Tasten.Einwand(aufnahme, m, t, out wert);
            if (einwand != null)
                TastenHinweis(einwand, true);
            else
                AufnahmeEnde(wert);
        }

        return true;
    }
}
