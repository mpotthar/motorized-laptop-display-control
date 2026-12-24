// Schnellfenster am Infosymbol: Aufbau und Verhalten wie die Schnelleinstellungen von Windows 11.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

class Schnellfenster
{
    [StructLayout(LayoutKind.Sequential)]
    struct Schirm
    {
        public int Groesse;
        public Rechteck Ganz, Arbeit;
        public int Merkmale;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Stelle
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(Stelle p, int sonst);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfoW(IntPtr h, ref Schirm s);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr nach, int x, int y, int b, int t, int wie);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out Rechteck r);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern int GetWindowLongW(IntPtr h, int was);
    [DllImport("user32.dll")]
    static extern int SetWindowLongW(IntPtr h, int was, int wert);

    const int NurOrt = 0x1 | 0x4 | 0x10; // Größe, Reihenfolge und Aktivierung bleiben
    const double Dauer = 200; // Millisekunden zum Hereingleiten

    public readonly Window W;
    readonly Anwendung app;
    readonly Steuerung st;
    readonly List<ButtonBase> knoepfe = new List<ButtonBase>(), favoriten = new List<ButtonBase>();
    readonly Slider regler;
    readonly TextBlock winkel, deckel;
    readonly ToggleButton schloss;
    readonly Leiste leiste;
    readonly Border fuellung = new Border { Height = 4, CornerRadius = new CornerRadius(2) };
    readonly Stopwatch gleiten = new Stopwatch();
    DateTime zuSeit = DateTime.MinValue;
    bool zieht, setzt, gleitet;
    int endX, endY, wegY;

    T F<T>(string n) where T : class
    {
        return W.FindName(n) as T;
    }

    public Schnellfenster(Anwendung app)
    {
        this.app = app;
        st = app.Steuerung;
        W = (Window)Stil.Xaml("Schnellfenster.xaml");
        regler = F<Slider>("Regler");
        winkel = F<TextBlock>("Winkel");
        deckel = F<TextBlock>("Deckel");
        schloss = F<ToggleButton>("Schloss");
        leiste = new Leiste(W);
        foreach (var n in Hauptfenster.Bewegungen)
        {
            string a = n;
            var b = F<ButtonBase>(n);
            b.Click += delegate { st.Los(a); };
            Hauptfenster.Benennen(b, "k_" + n, b.Tag as string);
            knoepfe.Add(b);
        }

        Hauptfenster.Umschalter(schloss, () => st.Gesperrt, an => st.SperreUmschalten());
        F<Button>("App").Click += delegate { Oeffne(null); };
        F<Button>("Einstellungen").Click += delegate { Oeffne("einstellungen"); };
        ReglerEinrichten();

        W.Deactivated += delegate
        {
            if (Stil.Fest == null)
                Verbergen();
        };
        W.IsVisibleChanged += delegate { app.SichtbarPruefen(); };
        W.PreviewKeyDown += (s, e) =>
        {
            if (e.Key != Key.Escape)
                return;
            e.Handled = true;
            Verbergen();
        };
        W.Closing += (s, e) =>
        {
            if (app.Beendet)
                return;
            e.Cancel = true;
            W.Dispatcher.BeginInvoke(new Action(Verbergen));
        };
        W.SizeChanged += delegate
        {
            if (W.IsVisible && !gleitet)
                Platzieren(0);
        };
        Farben();
        var h = new WindowInteropHelper(W).Handle;
        SetWindowLongW(h, -20, GetWindowLongW(h, -20) | 0x80); // nicht in Alt+Tab
        st.Geaendert += Zeigen;
    }

    public void Farben()
    {
        Stil.Farben(W.Resources, Stil.SystemDunkel);
        Stil.Rahmen(W, Stil.SystemDunkel, Stil.Acryl, "Fluegrund");
    }

    void Oeffne(string seite)
    {
        Verbergen();
        app.Oeffnen(seite);
    }

    // --- Regler. Links am Regler heißt links am Gerät, deshalb ist der Wert gespiegelt.

    void ReglerEinrichten()
    {
        fuellung.SetResourceReference(Border.BackgroundProperty, "Akzent");
        regler.Loaded += delegate
        {
            var c = (Canvas)regler.Template.FindName("Fuellung", regler);
            if (fuellung.Parent == null)
                c.Children.Add(fuellung);
            Fuellen();
        };
        regler.SizeChanged += delegate { Fuellen(); };
        regler.ValueChanged += delegate
        {
            Fuellen();
            if (zieht && !setzt)
                winkel.Text = Steuerung.WinkelText(-(int)regler.Value);
        };
        regler.PreviewMouseLeftButtonDown += delegate { zieht = true; };
        regler.PreviewMouseLeftButtonUp += delegate
        {
            if (!zieht)
                return;
            zieht = false;
            int ziel = -(int)regler.Value;
            if (ziel != st.X)
                st.Los("winkel:" + ziel);
            Zeigen();
        };
        regler.PreviewKeyDown += (s, e) =>
        {
            // Pfeiltasten drehen in Schritten, statt den Regler nur optisch zu verschieben.
            string a = e.Key == Key.Left ? "links" : e.Key == Key.Right ? "rechts" : e.Key == Key.Home ? "mitte" : null;
            if (a == null && e.Key != Key.Up && e.Key != Key.Down && e.Key != Key.End && e.Key != Key.PageUp && e.Key != Key.PageDown)
                return;
            e.Handled = true;
            if (a != null && !e.IsRepeat)
                st.Los(a);
        };
    }

    // Gefüllt ist die Strecke zwischen Mitte und Knopf, denn die Mitte ist hier null.
    void Fuellen()
    {
        double spanne = regler.Maximum - regler.Minimum, breite = regler.ActualWidth - 20;
        if (spanne <= 0 || breite <= 0)
            return;
        double mitte = 10 + breite * -regler.Minimum / spanne, ort = 10 + breite * (regler.Value - regler.Minimum) / spanne;
        Canvas.SetLeft(fuellung, Math.Min(mitte, ort));
        fuellung.Width = Math.Abs(ort - mitte);
    }

    // --- Anzeige

    void Zeigen()
    {
        if (!W.IsVisible && !gleitet)
            return;
        bool frei = st.Frei;
        foreach (var b in knoepfe)
            b.IsEnabled = frei;
        foreach (var b in favoriten)
            b.IsEnabled = frei;
        regler.IsEnabled = frei || zieht;
        schloss.IsChecked = st.Gesperrt;
        F<TextBlock>("SchlossZeichen").Text = st.Gesperrt ? "\uE72E" : "\uE785";
        F<ProgressBar>("Lauf").Visibility = st.Arbeitet ? Visibility.Visible : Visibility.Collapsed;
        leiste.Zeige(st.Meldung, st.Art);
        deckel.Text = st.Bekannt ? "Deckel " + st.Y + "° offen" : "Nicht verbunden";
        if (zieht || !st.Bekannt)
            return;
        setzt = true;
        regler.Value = -st.X;
        setzt = false;
        winkel.Text = Steuerung.WinkelText(st.X);
    }

    void Auffrischen()
    {
        int links = Einst.Zahl("maxlinks"), rechts = Einst.Zahl("maxrechts"), schritt = Einst.Zahl("schritt");
        regler.Minimum = -links;
        regler.Maximum = rechts;
        foreach (var n in new[] { "links", "rechts" })
        {
            var b = F<Button>(n);
            b.ToolTip = schritt + "° nach " + n;
            Hauptfenster.Benennen(b, "k_" + n, schritt + "° nach " + n);
        }

        var u = F<UniformGrid>("Favoriten");
        u.Children.Clear();
        favoriten.Clear();
        foreach (var f in Favorit.Alle())
            favoriten.Add(Hauptfenster.FavoritKnopf(f, "k_", st, u));
        F<StackPanel>("FavBereich").Visibility = favoriten.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void FavoritenGeaendert()
    {
        if (!W.IsVisible)
            return;
        Auffrischen();
        Zeigen();
    }

    // --- Öffnen und Schließen

    public void Umschalten()
    {
        // Der Klick aufs Symbol nimmt dem offenen Fenster zuerst den Fokus. Dann soll es zubleiben.
        if (W.IsVisible)
            Verbergen();
        else if ((DateTime.UtcNow - zuSeit).TotalMilliseconds > 350)
            Zeige();
    }

    void Verbergen()
    {
        if (!W.IsVisible)
            return;
        GleitenEnde();
        zieht = false;
        zuSeit = DateTime.UtcNow;
        W.Hide();
    }

    public void Zeige()
    {
        Einst.Laden();
        Auffrischen();
        var h = new WindowInteropHelper(W).Handle;
        var s = Bildschirm();
        // Erst auf den richtigen Bildschirm, damit Windows die passende Skalierung wählt.
        SetWindowPos(h, IntPtr.Zero, s.Arbeit.Links + 50, s.Arbeit.Oben + 50, 0, 0, NurOrt);
        Stil.Verhuellen(W, true);
        W.Show();
        st.Ruhe();
        Zeigen();
        W.UpdateLayout();
        bool weich = Stil.Bewegung;
        Platzieren(weich ? 1 : 0);
        Stil.Verhuellen(W, false);
        SetForegroundWindow(h);
        W.Activate();
        if (!weich)
            return;
        gleitet = true;
        gleiten.Restart();
        CompositionTarget.Rendering += Gleite;
    }

    void Gleite(object s, EventArgs e)
    {
        double t = Math.Min(1, gleiten.ElapsedMilliseconds / Dauer);
        Setze(Math.Pow(1 - t, 3)); // schnell los, sanft an
        if (t >= 1)
            GleitenEnde();
    }

    void GleitenEnde()
    {
        if (!gleitet)
            return;
        gleitet = false;
        CompositionTarget.Rendering -= Gleite;
        if (W.IsVisible)
            Platzieren(0);
    }

    void Setze(double rest)
    {
        SetWindowPos(new WindowInteropHelper(W).Handle, IntPtr.Zero, endX, endY + (int)(wegY * rest), 0, 0, NurOrt);
    }

    Schirm Bildschirm()
    {
        var lage = app.Symbol != null ? app.Symbol.Lage() : null;
        var p = new Stelle();
        if (lage.HasValue)
        {
            p.X = (lage.Value.Links + lage.Value.Rechts) / 2;
            p.Y = (lage.Value.Oben + lage.Value.Unten) / 2;
        }

        var s = new Schirm { Groesse = Marshal.SizeOf(typeof(Schirm)) };
        GetMonitorInfoW(MonitorFromPoint(p, 1), ref s);
        return s;
    }

    // In die Ecke bei der Taskleiste, egal an welcher Bildschirmseite sie liegt.
    void Platzieren(double rest)
    {
        Rechteck r;
        GetWindowRect(new WindowInteropHelper(W).Handle, out r);
        var s = Bildschirm();
        double skala = VisualTreeHelper.GetDpi(W).DpiScaleX;
        int rand = (int)(12 * skala), breite = r.Rechts - r.Links, hoehe = r.Unten - r.Oben;
        bool oben = s.Arbeit.Oben > s.Ganz.Oben, links = s.Arbeit.Links > s.Ganz.Links;
        endX = links ? s.Arbeit.Links + rand : s.Arbeit.Rechts - breite - rand;
        endY = oben ? s.Arbeit.Oben + rand : Math.Max(s.Arbeit.Oben, s.Arbeit.Unten - hoehe - rand);
        wegY = (int)((oben ? -40 : 40) * skala);
        Setze(rest);
    }
}
