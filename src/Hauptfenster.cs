// Hauptfenster: Navigation, Seite „Steuerung“ mit Ring und Live-Anzeige, Rückfragen im Fenster.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

partial class Hauptfenster
{
    public static readonly string[] Bewegungen = { "links", "mitte", "rechts", "laptop", "tablet", "share", "auf", "zu" };
    const double MX = 170, MY = 136, R = 112; // Mitte und Radius des Rings

    public readonly Window W;
    readonly Anwendung app;
    readonly Steuerung st;
    readonly DispatcherTimer uhr = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
    readonly List<ButtonBase> knoepfe = new List<ButtonBase>(), favoriten = new List<ButtonBase>();
    readonly RotateTransform dreh;
    readonly Path ringFrei, weg;
    readonly Canvas rad;
    readonly FrameworkElement griff;
    readonly TextBlock winkel, deckel;
    readonly ToggleButton schloss;
    readonly Leiste leiste;
    double gezeigt;
    int wunsch;
    bool zieht, wechselt, verworfen;
    string seite;
    Action frageJa;
    IInputElement vorher;

    T F<T>(string n) where T : class
    {
        return W.FindName(n) as T;
    }

    public Hauptfenster(Anwendung app)
    {
        this.app = app;
        st = app.Steuerung;
        W = (Window)Stil.Xaml("Hauptfenster.xaml");
        dreh = F<RotateTransform>("Dreh");
        ringFrei = F<Path>("RingFrei");
        weg = F<Path>("Weg");
        rad = F<Canvas>("Rad");
        griff = F<FrameworkElement>("Griff");
        winkel = F<TextBlock>("Winkel");
        deckel = F<TextBlock>("Deckel");
        schloss = F<ToggleButton>("Schloss");
        leiste = new Leiste(W);

        foreach (var n in Bewegungen)
        {
            string a = n;
            var b = F<ButtonBase>(n);
            b.Click += delegate { st.Los(a); };
            Benennen(b, "h_" + n, b.Tag as string);
            knoepfe.Add(b);
        }

        AutomationProperties.SetAutomationId(schloss, "h_schloss");
        Umschalter(schloss, () => st.Gesperrt, an => st.SperreUmschalten());
        F<Path>("Ring").Data = Bogen(Motor.MaxRechts, Motor.MaxLinks);
        Zeichne(0);
        RingEinrichten();
        NavigationEinrichten();
        FrageEinrichten();

        leiste.Knopf.Content = Sprache.T("Entsperren");
        leiste.Knopf.Click += delegate { st.SperreUmschalten(); };
        F<ScrollViewer>("Roll").SizeChanged += delegate { Anordnen(); };
        W.PreviewKeyDown += Taste;
        W.SourceInitialized += delegate { Farben(); };
        W.Deactivated += delegate { AufnahmeEnde(null); };
        W.StateChanged += delegate { app.SichtbarPruefen(); };
        W.IsVisibleChanged += delegate { app.SichtbarPruefen(); };
        W.Closing += (s, e) =>
        {
            if (app.Beendet || verworfen)
                return;
            e.Cancel = true;
            bool weiter = Einst.An("weiterlaufen");
            W.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (weiter)
                    W.Hide();
                else
                    app.Beenden();
            }));
        };
        W.MaxHeight = double.PositiveInfinity;
        W.Height = Math.Min(W.Height, SystemParameters.WorkArea.Height - 24);
        W.Width = Math.Min(W.Width, SystemParameters.WorkArea.Width - 24);
        st.Geaendert += Zeigen;
        Seite("steuerung");
        FavoritenZeigen();
        Zeigen();
    }

    // Nicht über Click: Bedienungshilfen schalten um, ohne zu klicken.
    public static void Umschalter(ToggleButton b, Func<bool> ist, Action<bool> tu)
    {
        RoutedEventHandler h = delegate
        {
            bool an = b.IsChecked == true;
            if (an != ist())
                tu(an);
        };
        b.Checked += h;
        b.Unchecked += h;
    }

    public static void Benennen(DependencyObject d, string id, string name)
    {
        AutomationProperties.SetAutomationId(d, id);
        if (name != null)
            AutomationProperties.SetName(d, name);
    }

    // Nimmt Platz, Größe und Seite eines anderen Hauptfensters ein und schließt es.
    public void Ersetze(Hauptfenster alt)
    {
        var ort = alt.W.RestoreBounds;
        if (!ort.IsEmpty)
        {
            W.WindowStartupLocation = WindowStartupLocation.Manual;
            W.Left = ort.Left;
            W.Top = ort.Top;
            W.Width = ort.Width;
            W.Height = ort.Height;
        }

        W.WindowState = alt.W.WindowState;
        Seite(alt.seite);
        if (alt.W.IsVisible)
            W.Show();
        alt.verworfen = true;
        alt.uhr.Stop();
        st.Geaendert -= alt.Zeigen;
        alt.W.Close();
    }

    public void Farben()
    {
        Stil.Rahmen(W, Stil.AppDunkel, Stil.Mica, "Grund");
    }

    public void Hervor()
    {
        W.Show();
        if (W.WindowState == WindowState.Minimized)
            W.WindowState = WindowState.Normal;
        W.Activate();
    }

    // --- Navigation

    void NavigationEinrichten()
    {
        ListBox oben = F<ListBox>("NavOben"), unten = F<ListBox>("NavUnten");
        foreach (var l in new[] { oben, unten })
        {
            foreach (ListBoxItem i in l.Items)
                Benennen(i, i.Name, (string)i.Content);
            var andere = l == oben ? unten : oben;
            l.SelectionChanged += (s, e) =>
            {
                var i = l.SelectedItem as ListBoxItem;
                if (i == null || wechselt)
                    return;
                wechselt = true;
                andere.SelectedItem = null;
                wechselt = false;
                Seite(i.Name.Substring(2));
            };
        }

        W.SizeChanged += delegate
        {
            // Schmales Fenster: nur noch Symbole, der Name kommt als Hinweis.
            bool schmal = W.ActualWidth < 720;
            F<ColumnDefinition>("NavBreite").Width = new GridLength(schmal ? 54 : 216);
            foreach (var l in new[] { oben, unten })
                foreach (ListBoxItem i in l.Items)
                    i.ToolTip = schmal ? i.Content : null;
        };
    }

    public string AktuelleSeite
    {
        get { return seite; }
    }

    public void Seite(string neu)
    {
        AufnahmeEnde(null);
        seite = neu;
        var eintrag = F<ListBoxItem>("n_" + neu);
        eintrag.IsSelected = true;
        F<TextBlock>("Titel").Text = (string)eintrag.Content;
        bool haupt = neu == "steuerung";
        F<Grid>("Steuerung").Visibility = haupt ? Visibility.Visible : Visibility.Collapsed;
        F<StackPanel>("Liste").Visibility = haupt ? Visibility.Collapsed : Visibility.Visible;
        if (haupt)
            Grenzen();
        else
            BaueSeite();
        F<ScrollViewer>("Roll").ScrollToTop();
    }

    // Zwei Spalten, solange Platz ist, sonst untereinander.
    void Anordnen()
    {
        bool schmal = F<ScrollViewer>("Roll").ActualWidth < 610;
        var rechte = F<StackPanel>("Rechte");
        Grid.SetColumn(rechte, schmal ? 0 : 1);
        Grid.SetRow(rechte, schmal ? 1 : 0);
        rechte.Margin = schmal ? new Thickness(0, 20, 0, 0) : new Thickness(20, 0, 0, 0);
        F<ColumnDefinition>("Spalte2").Width = new GridLength(schmal ? 0 : 276);
    }

    void Taste(object s, KeyEventArgs e)
    {
        if (Aufnahme(e))
            return;
        if (F<Grid>("Schleier").Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                FrageZu(false);
            }

            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None || seite != "steuerung")
            return;
        string a = e.Key == Key.Left ? "links" : e.Key == Key.Right ? "rechts" : e.Key == Key.Home ? "mitte" : null;
        if (a == null)
            return;
        e.Handled = true;
        if (!e.IsRepeat)
            st.Los(a);
    }

    // --- Rückfrage

    void FrageEinrichten()
    {
        F<Button>("FrageJa").Click += delegate { FrageZu(true); };
        F<Button>("FrageNein").Click += delegate { FrageZu(false); };
        Benennen(F<Button>("FrageJa"), "frage_ja", null);
        Benennen(F<Button>("FrageNein"), "frage_nein", null);
    }

    void Frage(string titel, string text, string ja, Action tu)
    {
        frageJa = tu;
        vorher = Keyboard.FocusedElement;
        F<TextBlock>("FrageTitel").Text = titel;
        F<TextBlock>("FrageText").Text = text;
        F<Button>("FrageJa").Content = ja;
        F<Button>("FrageNein").Visibility = tu != null ? Visibility.Visible : Visibility.Collapsed;
        F<Grid>("Schleier").Visibility = Visibility.Visible;
        F<Button>(tu != null ? "FrageNein" : "FrageJa").Focus(); // Eingabe löst nie aus Versehen etwas aus
    }

    void FrageZu(bool ja)
    {
        F<Grid>("Schleier").Visibility = Visibility.Collapsed;
        if (vorher != null)
            vorher.Focus();
        var tu = frageJa;
        frageJa = null;
        if (ja && tu != null)
            tu();
    }

    // --- Live-Anzeige

    void Zeigen()
    {
        bool frei = st.Frei;
        foreach (var b in knoepfe)
            b.IsEnabled = frei;
        foreach (var b in favoriten)
            b.IsEnabled = b.Tag == null ? st.Bekannt && !st.Arbeitet : frei;
        schloss.IsChecked = st.Gesperrt;
        F<TextBlock>("SchlossZeichen").Text = st.Gesperrt ? "\uE72E" : "\uE785";
        F<ProgressBar>("Lauf").Visibility = st.Arbeitet ? Visibility.Visible : Visibility.Collapsed;
        rad.Cursor = frei ? Cursors.Hand : Cursors.Arrow;
        leiste.Zeige(st.Meldung, st.Art);
        leiste.Knopf.Visibility = st.Gesperrt && st.Art != Ton.Still ? Visibility.Visible : Visibility.Collapsed;
        if (sperrschalter != null)
            sperrschalter.IsChecked = st.Gesperrt;
        if (!st.Bekannt)
        {
            deckel.Text = st.Meldung == null ? Sprache.T("Verbinde …") : Sprache.T("Nicht verbunden");
            return;
        }

        F<Button>("mitte").IsEnabled = frei && Math.Abs(st.X - Schutz.Mitte) > 1;
        deckel.Text = Sprache.T("Deckel {0}° offen", st.Y);
        if (zieht)
            return;
        winkel.Text = Steuerung.WinkelText(st.X);
        // Nach dem Ziehen bleibt der Punkt am Ziel, bis das Display dort ist.
        haelt &= st.Arbeitet;
        if (!haelt && Math.Abs(gezeigt - Lage) > 0.1)
        {
            if (Stil.Bewegung && W.IsVisible)
                uhr.Start();
            else
                Zeichne(gezeigt = Lage);
        }
    }

    // --- Ring

    bool haelt;

    double Lage
    {
        get { return st.X - Schutz.Mitte; }
    }

    void RingEinrichten()
    {
        rad.MouseLeftButtonDown += (s, e) =>
        {
            if (!st.Frei)
                return;
            var p = e.GetPosition(rad);
            double d = (p - new Point(MX, MY)).Length;
            if (d < R - 26 || d > R + 26)
                return;
            zieht = true;
            rad.CaptureMouse();
            Ziehe(p);
        };
        rad.MouseMove += (s, e) =>
        {
            if (zieht)
                Ziehe(e.GetPosition(rad));
        };
        rad.MouseLeftButtonUp += (s, e) =>
        {
            if (!zieht)
                return;
            zieht = false;
            haelt = true;
            rad.ReleaseMouseCapture();
            st.Los("winkel:" + (wunsch + Schutz.Mitte));
        };
        rad.LostMouseCapture += (s, e) =>
        {
            if (!zieht)
                return;
            zieht = false; // abgebrochen, zum Beispiel durch einen Fensterwechsel: nichts bewegen
            Zeigen();
        };
        uhr.Tick += delegate
        {
            if (zieht || haelt)
                return;
            double d = Lage - gezeigt;
            if (Math.Abs(d) < 0.3)
            {
                gezeigt = Lage;
                uhr.Stop();
            }
            else
                gezeigt += d * 0.18;
            Zeichne(gezeigt);
        };
    }

    // Der hellere Teil des Rings zeigt, wie weit die eigenen Schutzgrenzen reichen.
    void Grenzen()
    {
        ringFrei.Data = Bogen(Schutz.Rechts - Schutz.Mitte, Schutz.Links - Schutz.Mitte);
    }

    void Ziehe(Point p)
    {
        double a = Math.Atan2(-(p.X - MX), p.Y - MY) * 180 / Math.PI;
        if (a < Motor.MaxRechts)
            a = a < -135 ? Motor.MaxLinks : Motor.MaxRechts;
        int kleinster = Schutz.Rechts - Schutz.Mitte, groesster = Schutz.Links - Schutz.Mitte;
        wunsch = Math.Max(kleinster, Math.Min(groesster, (int)Math.Round(a / 5) * 5));
        gezeigt = wunsch;
        Zeichne(wunsch);
        winkel.Text = Steuerung.WinkelText(wunsch + Schutz.Mitte);
    }

    // Draufsicht: 0 Grad = zum Benutzer (unten), positiv = links
    static Point Punkt(double a)
    {
        double b = a * Math.PI / 180;
        return new Point(MX - R * Math.Sin(b), MY + R * Math.Cos(b));
    }

    static Geometry Bogen(double von, double bis)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(Punkt(von), false, false);
            c.ArcTo(Punkt(bis), new Size(R, R), 0, Math.Abs(bis - von) > 180, bis > von ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
        }

        g.Freeze();
        return g;
    }

    void Zeichne(double a)
    {
        dreh.Angle = a;
        weg.Data = Math.Abs(a) < 0.5 ? null : Bogen(0, a);
        var p = Punkt(a);
        Canvas.SetLeft(griff, p.X - 12);
        Canvas.SetTop(griff, p.Y - 12);
    }

    // --- Favoriten auf der Startseite

    public void FavoritenZeigen()
    {
        var u = F<UniformGrid>("Favoriten");
        u.Children.Clear();
        favoriten.Clear();
        var alle = Favorit.Alle();
        foreach (var f in alle)
            favoriten.Add(FavoritKnopf(f, "h_", st, u));
        if (alle.Count < Favorit.Max)
        {
            var neu = new Button { Style = (Style)W.FindResource("Knopf"), Margin = new Thickness(3), ToolTip = Sprache.T("Aktuelle Stellung als Favorit speichern") };
            neu.Content = MitZeichen("\uE710", Sprache.T("Merken"));
            Benennen(neu, "h_favneu", Sprache.T("Aktuelle Stellung merken"));
            neu.Click += delegate { app.FavoritMerken(); };
            u.Children.Add(neu);
            favoriten.Add(neu);
        }

        Zeigen();
    }

    public static ButtonBase FavoritKnopf(Favorit f, string vor, Steuerung st, Panel ziel)
    {
        string a = "fav:" + f.Nr;
        var b = new Button
        {
            Style = (Style)ziel.FindResource("Knopf"),
            Margin = vor == "k_" ? new Thickness(6, 4, 6, 4) : new Thickness(3),
            FontSize = vor == "k_" ? 12 : 14,
            Tag = a,
            ToolTip = f.Name + ": " + f.Lage,
            Content = new TextBlock { Text = f.Name, TextTrimming = TextTrimming.CharacterEllipsis }
        };
        Benennen(b, vor + a, f.Name);
        b.Click += delegate { st.Los(a); };
        ziel.Children.Add(b);
        return b;
    }

    static StackPanel MitZeichen(string zeichen, string text)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(new TextBlock { Text = zeichen, Style = (Style)Application.Current.FindResource("Zeichen"), FontSize = 12, Margin = new Thickness(0, 1, 8, 0) });
        p.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        return p;
    }
}

// Meldungsleiste, in beiden Fenstern gleich aufgebaut. Ohne Meldung ist sie nicht da.
class Leiste
{
    readonly Border rahmen;
    readonly TextBlock text, zeichen;
    public readonly Button Knopf;

    public Leiste(Window w)
    {
        rahmen = (Border)w.FindName("Leiste");
        text = (TextBlock)w.FindName("Meldung");
        zeichen = (TextBlock)w.FindName("LeisteZeichen");
        Knopf = (Button)w.FindName("LeisteKnopf");
    }

    public void Zeige(string t, Ton art)
    {
        rahmen.Visibility = t != null ? Visibility.Visible : Visibility.Collapsed;
        if (t == null)
            return;
        text.Text = t;
        zeichen.Text = art == Ton.Fehler ? "\uEA39" : art == Ton.Achtung ? "\uE7BA" : "\uE946";
        zeichen.SetResourceReference(TextBlock.ForegroundProperty, art == Ton.Fehler ? "Fehler" : art == Ton.Achtung ? "Achtung" : "Akzent");
        rahmen.SetResourceReference(Border.BackgroundProperty, art == Ton.Fehler ? "FehlerGrund" : art == Ton.Achtung ? "AchtungGrund" : "Hinweis");
    }
}
