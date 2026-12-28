// Die Seiten Favoriten, Tastenkürzel, Schutz, Einstellungen und Info.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
                st.Melde(Sprache.T("Nicht gespeichert: {0}", e.Message), Ton.Fehler);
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

    void Zahl(string k, string zeichen, string titel, string erklaerung, string einheit, Func<int, string> text = null, Action danach = null)
    {
        text = text ?? (z => z + einheit);
        var wert = Text(text(Einst.Zahl(k)), "Text", 14);
        wert.Width = 64;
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
            var b = Symbolknopf(z, "e_" + k + (r > 0 ? "_plus" : "_minus"), r > 0 ? Sprache.T("{0} erhöhen", titel) : Sprache.T("{0} verringern", titel), () =>
            {
                Einst.Setze(k, Math.Max(Einst.Kleinster(k), Math.Min(Einst.Groesster(k), Einst.Zahl(k) + r * Einst.Stufe(k))).ToString());
                wert.Text = text(Einst.Zahl(k));
                grenzen();
                if (danach != null)
                    danach();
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
        var alle = Favorit.Alle();
        foreach (var f in alle)
        {
            var fav = f;
            string k = "fav:" + f.Nr;
            var name = new TextBox { Style = (Style)W.FindResource("Eingabe"), Text = f.Name, MaxLength = 24 };
            Benennen(name, "n_" + k, Sprache.T("Name des Favoriten"));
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
            rechts.Children.Add(Symbolknopf("\uE72C", "u_" + k, Sprache.T("Mit der aktuellen Stellung überschreiben"), () => Frage(Sprache.T("„{0}“ überschreiben?", fav.Name), Sprache.T("Gespeichert wird die aktuelle Stellung."), Sprache.T("Überschreiben"), () =>
            {
                app.FavoritMerken(fav);
            })));
            rechts.Children.Add(Symbolknopf("\uE74D", "l_" + k, Sprache.T("Löschen"), () => Frage(Sprache.T("„{0}“ löschen?", fav.Name), Sprache.T("Sein Tastenkürzel wird mit gelöscht."), Sprache.T("Löschen"), () =>
            {
                fav.Loesche();
                app.Tasten.Anmelden();
                app.FavoritenGeaendert();
            })));
            Karte("\uE734", links, rechts);
        }

        if (alle.Count < Favorit.Max)
        {
            var neu = Knopf(Sprache.T("Merken"), "f_neu", () => app.FavoritMerken());
            neu.Style = (Style)W.FindResource("Akzentknopf");
            Karte("\uE710", Sprache.T("Aktuelle Stellung merken"), null, neu);
        }
    }

    void NameSpeichern(Favorit f, TextBox t)
    {
        string n = Favorit.Sauber(t.Text);
        if (n == f.Name || Favorit.Lies(f.Nr.ToString()) == null)
            return;
        f.Name = n.Length > 0 ? n : Sprache.T("Favorit {0}", f.Nr);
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
            Karte(null, Tasten.Titel(Tasten.Alle[i, 0]), null, TastenKnopf(Tasten.Alle[i, 0]));
    }

    void SeiteSchutz()
    {
        sperrschalter = Schalter("gesperrt", "\uE72E", Sprache.T("Motor sperren"), Sprache.T("Gilt auch für Tastenkürzel"), () => st.Gesperrt, an => st.SperreUmschalten());
        Option("blockadesperre", "\uE7BA", Sprache.T("Nach einer Blockade sperren"), null, null);
        Zahl("pause", "\uE916", Sprache.T("Pause zwischen Bewegungen"), null, " s");
        Abschnitt(Sprache.T("Zuklappen"));
        Option("zubestaetigen", "\uE73E", Sprache.T("Zweimal bestätigen"), null, null);
        Option("zumitte", "\uE8A0", Sprache.T("Nur aus der Mitte"), null, null);
        Abschnitt(Sprache.T("Grenzen"));
        Zahl("maxlinks", "\uE76B", Sprache.T("Drehen nach links"), Sprache.T("Für Share und Tablet nötig: 180°"), "°");
        Zahl("maxrechts", "\uE76C", Sprache.T("Drehen nach rechts"), null, "°");
        Zahl("mindeckel", "\uE7F8", Sprache.T("Drehen erst ab Deckelwinkel"), null, "°");
    }

    void SeiteEinstellungen()
    {
        Abschnitt("App");
        Karte("\uE774", Sprache.T("Sprache"), Sprache.Englisch ? "Sprache" : "Language", Sprachknopf());
        Schalter("autostart", "\uE7E8", Sprache.T("Mit Windows starten"), null, () => Einst.Autostart, an => Einst.Autostart = an);
        Option("symbol", "\uE8BC", Sprache.T("Symbol neben der Uhr"), null, app.SymbolZeigen);
        Option("weiterlaufen", "\uE73F", Sprache.T("Nach dem Schließen weiterlaufen"), Sprache.T("Für Tastenkürzel nötig"), null);
        Abschnitt(Sprache.T("Bewegung"));
        Zahl("schritt", "\uE7AD", Sprache.T("Drehschritt"), null, "°");
        Zahl("mittelage", "\uE81D", Sprache.T("Mitte anpassen"), Sprache.T("Falls das Display in der Mitte nicht gerade steht"), "°", v => v == 0 ? "0°" : Steuerung.Grad(v), st.Ruhe);
        Zahl("aufwinkel", "\uE7F8", Sprache.T("Aufklappwinkel"), Sprache.T("Standard: 110°"), "°");
        Option("ersatzweg", "\uE8CB", Sprache.T("Ersatzweg für Tablet und Share"), Sprache.T("Dreht auf 180°, wenn das Gerät den Modus ablehnt"), null);
        Abschnitt(Sprache.T("Weiteres"));
        Karte("\uE777", Sprache.T("Auf Standard zurücksetzen"), Sprache.T("Favoriten bleiben erhalten"), Knopf(Sprache.T("Zurücksetzen"), "e_reset", () =>
            Frage(Sprache.T("Auf Standard zurücksetzen?"), Sprache.T("Favoriten und Motorsperre bleiben erhalten."), Sprache.T("Zurücksetzen"), () =>
            {
                Einst.Zuruecksetzen();
                app.Tasten.Anmelden();
                app.SymbolZeigen();
                BaueSeite();
                st.Ruhe();
            })));
        Karte("\uE7E8", Sprache.T("App beenden"), null, Knopf(Sprache.T("Beenden"), "e_ende", app.Beenden));
    }

    // Knopf mit Auswahlmenü, denn eine Auswahlliste gibt es sonst nirgends in der App.
    Button Sprachknopf()
    {
        Button b = null;
        string gewaehlt = Einst.Wert("sprache"), name = null;
        var menue = new ContextMenu { Placement = PlacementMode.Bottom };
        for (int i = 0; i < Sprache.Auswahl.GetLength(0); i++)
        {
            string k = Sprache.Auswahl[i, 0], text = Sprache.Auswahl[i, 1] ?? Sprache.T("Wie Windows");
            var punkt = new MenuItem { Header = text, IsChecked = k == gewaehlt };
            punkt.Click += delegate
            {
                if (k != gewaehlt)
                    app.SpracheWechseln(k);
            };
            Benennen(punkt, "e_sprache_" + k, text);
            menue.Items.Add(punkt);
            if (k == gewaehlt || name == null)
                name = text;
        }

        b = Knopf(name, "e_sprache", () =>
        {
            menue.PlacementTarget = b;
            menue.IsOpen = true;
        });
        var inhalt = new StackPanel { Orientation = Orientation.Horizontal };
        inhalt.Children.Add(new TextBlock { Text = name });
        inhalt.Children.Add(new TextBlock { Text = "\uE70D", Style = (Style)W.FindResource("Zeichen"), FontSize = 10, Margin = new Thickness(10, 2, 0, 0) });
        b.Content = inhalt;
        Benennen(b, "e_sprache", Sprache.T("Sprache") + ": " + name);
        return b;
    }

    void SeiteInfo()
    {
        var name = new StackPanel();
        name.Children.Add(Text("Display", "Text", 18));
        name.Children.Add(Text("Version " + Programm.Version, "Leise", 12));
        Karte("\uE7F4", name, Knopf(Sprache.T("Diagnose kopieren"), "i_diagnose", Diagnose));
        Karte("\uE8B7", Sprache.T("Protokoll und Einstellungen"), Sprache.T("Alle Daten bleiben auf diesem Gerät"), Knopf(Sprache.T("Ordner öffnen"), "i_ordner", () =>
            Process.Start(new ProcessStartInfo(System.IO.Path.GetDirectoryName(Einst.Exe)) { UseShellExecute = true, Verb = "open" })));

        Abschnitt(Sprache.T("Rechtliches"));
        Langtext(Sprache.T("Rechtliches"), Stil.Datei(Sprache.Englisch ? "Rechtliches.en.txt" : "Rechtliches.txt"));
        Abschnitt(Sprache.T("Lizenz"));
        Langtext(Sprache.T("Lizenz"), Stil.Datei("LICENSE"));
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

    // Meldungen können Pfade mit dem Benutzernamen und in „…“ oder “…” den Namen eines Favoriten enthalten.
    public static string Anonym(string t)
    {
        t = t.Replace(System.IO.Path.GetDirectoryName(Einst.Exe), "<App-Ordner>").Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<Profil>");
        return System.Text.RegularExpressions.Regex.Replace(t, "[„“].*[“”]", "„…“");
    }

    // Für Fehlermeldungen: bewusst ohne Namen, Pfade und Seriennummern.
    void Diagnose()
    {
        string t = "Display " + Programm.Version + "\r\nWindows " + Environment.OSVersion.Version + "\r\nMotor: " +
            (st.Bekannt ? Sprache.T("Drehwinkel {0}, Deckel {1}", st.X, st.Y) : Sprache.T("nicht verbunden")) + (st.Gesperrt ? Sprache.T(", gesperrt") : "") + "\r\n" + Sprache.T("Meldung") + ": " + (st.Meldung ?? Sprache.T("keine"));
        t = Anonym(t);
        try
        {
            Clipboard.SetText(t);
            st.Melde(Sprache.T("Diagnose kopiert"), Ton.Info);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            st.Melde(Sprache.T("Zwischenablage gerade belegt"), Ton.Achtung);
        }
    }

    // --- Tastenkürzel aufnehmen

    Button TastenKnopf(string k)
    {
        var b = Knopf("", "t_" + k, () =>
        {
            aufnahme = k;
            app.Tasten.Abmelden();
            TastenHinweis(Sprache.T("Neue Kombination drücken. Entf löscht, Esc bricht ab."), false);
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

        tastenHinweis.Text = t ?? Sprache.T("Zum Ändern anklicken");
        tastenHinweis.SetResourceReference(TextBlock.ForegroundProperty, fehler ? "Fehler" : "Leise");
    }

    void TastenZeigen()
    {
        foreach (var p in tastenKnopf)
        {
            bool belegt = app.Tasten.Belegt(p.Key);
            string n = Tasten.Name(Einst.Wert("taste." + p.Key));
            p.Value.Content = aufnahme == p.Key ? Sprache.T("Tasten drücken …") : n == null ? Sprache.T("Nicht belegt") : belegt ? Sprache.T("{0} (belegt)", n) : n;
            p.Value.SetResourceReference(Control.ForegroundProperty, belegt ? "Fehler" : n == null ? "Leise" : "Text");
            p.Value.ToolTip = belegt ? Sprache.T("Von einem anderen Programm belegt") : null;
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
