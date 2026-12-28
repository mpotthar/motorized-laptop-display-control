// Hält alles zusammen: Steuerung, Fenster, Infosymbol, Menü und Tastenkürzel. Fenster entstehen erst, wenn sie gebraucht werden.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

class Anwendung
{
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);

    readonly Application wpf;
    readonly HwndSource verborgen;
    ContextMenu menue;
    EventWaitHandle ruf, ende;
    RegisteredWaitHandle warteRuf, warteEnde;

    public readonly Steuerung Steuerung;
    public readonly Tasten Tasten;
    public Infosymbol Symbol;
    public Hauptfenster Haupt;
    public Schnellfenster Schnell;
    public bool Beendet;

    public Anwendung(Application wpf)
    {
        this.wpf = wpf;
        Einst.Laden();
        // Unsichtbares Fenster für Nachrichten von Tastatur und Taskleiste
        verborgen = new HwndSource(new HwndSourceParameters("Display") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0 });
        Steuerung = new Steuerung(wpf.Dispatcher);
        Tasten = new Tasten(verborgen);
        Tasten.Gedrueckt += TasteGedrueckt;
        Steuerung.Hinweis += t =>
        {
            if (Symbol != null)
                Symbol.Hinweis(t);
        };
        Stil.Gewechselt += delegate
        {
            if (Haupt != null)
                Haupt.Farben();
            if (Schnell != null)
                Schnell.Farben();
            menue = null;
        };
    }

    // Liefert false, wenn die App schon läuft. Dann kommt das vorhandene Fenster nach vorn.
    public bool Starten(string fenster)
    {
        bool neu;
        ruf = new EventWaitHandle(false, EventResetMode.AutoReset, Einst.Demo ? "Local\\DisplayAppDemo" : "Local\\DisplayAppFenster", out neu);
        if (!neu)
        {
            if (fenster != null)
                ruf.Set();
            return false;
        }

        warteRuf = Warte(ruf, () => Oeffnen(null));
        if (!Einst.Demo)
        {
            ende = new EventWaitHandle(false, EventResetMode.AutoReset, Einrichtung.EndeSignal);
            warteEnde = Warte(ende, Beenden);
        }

        wpf.SessionEnding += delegate { Beendet = true; };
        wpf.DispatcherUnhandledException += (s, e) =>
        {
            e.Handled = true;
            Steuerung.Melde(Sprache.T("Unerwarteter Fehler: {0}", e.Exception.Message), Ton.Fehler);
        };
        Tasten.Anmelden();
        SymbolZeigen();
        Steuerung.Starten();
        if (fenster == "schnell")
            SchnellUmschalten();
        else if (fenster != null)
            Oeffnen(null);
        return true;
    }

    RegisteredWaitHandle Warte(WaitHandle h, Action tu)
    {
        return ThreadPool.RegisterWaitForSingleObject(h, (s, t) => wpf.Dispatcher.BeginInvoke(tu), null, -1, false);
    }

    public void Beenden()
    {
        if (Beendet)
            return;
        Beendet = true;
        Tasten.Abmelden();
        if (Symbol != null)
            Symbol.Dispose();
        foreach (var w in new[] { warteRuf, warteEnde })
            if (w != null)
                w.Unregister(null);
        wpf.Shutdown();
    }

    // --- Fenster

    public void Oeffnen(string seite)
    {
        if (Haupt == null)
            Haupt = new Hauptfenster(this);
        if (seite != null)
            Haupt.Seite(seite);
        Haupt.Hervor();
    }

    public void SchnellUmschalten()
    {
        if (Schnell == null)
            Schnell = new Schnellfenster(this);
        Schnell.Umschalten();
    }

    // Die Texte entstehen beim Aufbau der Fenster. Deshalb öffnet sich das Hauptfenster an gleicher Stelle neu.
    public void SpracheWechseln(string sprache)
    {
        Einst.Setze("sprache", sprache);
        wpf.Dispatcher.BeginInvoke(new Action(() =>
        {
            menue = null;
            if (Schnell != null)
                Schnell.Verwerfen();
            Schnell = null;
            var alt = Haupt;
            if (alt != null)
            {
                Haupt = new Hauptfenster(this);
                Haupt.Ersetze(alt);
            }

            Steuerung.Ruhe();
        }));
    }

    public void SichtbarPruefen()
    {
        Steuerung.Sichtbar = Haupt != null && Haupt.W.IsVisible && Haupt.W.WindowState != WindowState.Minimized || Schnell != null && Schnell.W.IsVisible;
    }

    void TasteGedrueckt(string aktion)
    {
        if (aktion == "sperre")
            Steuerung.SperreUmschalten();
        else if (aktion == "fenster")
            Oeffnen(null);
        else if (aktion == "schnell")
            SchnellUmschalten();
        else
            Steuerung.Los(aktion);
    }

    // --- Favoriten

    // Speichert die aktuelle Stellung, neu oder in einen vorhandenen Favoriten.
    public void FavoritMerken(Favorit f = null)
    {
        var st = Steuerung;
        int min = Einst.Zahl("mindeckel");
        if (!st.Bekannt || st.Arbeitet)
        {
            st.Melde(Sprache.T("Display nicht bereit"), Ton.Achtung);
            return;
        }

        if (st.Y < min || st.Y > Favorit.MaxDeckel)
        {
            st.Melde(Sprache.T("Merken nur bei Deckelwinkel {0}° bis {1}°", min, Favorit.MaxDeckel), Ton.Achtung);
            return;
        }

        if (f == null)
        {
            int nr = Enumerable.Range(1, Favorit.Max).FirstOrDefault(n => Favorit.Lies(n.ToString()) == null);
            if (nr == 0)
                return;
            f = new Favorit { Nr = nr, Name = Sprache.T("Favorit {0}", nr) };
        }

        f.X = st.X;
        f.Y = st.Y;
        f.Schreibe();
        FavoritenGeaendert();
        st.Melde(Sprache.T("„{0}“ gemerkt", f.Name), Ton.Info);
    }

    public void FavoritenGeaendert(bool seiteNeu = true)
    {
        if (Haupt != null)
        {
            Haupt.FavoritenZeigen();
            if (seiteNeu && Haupt.AktuelleSeite == "favoriten")
                Haupt.BaueSeite();
        }

        if (Schnell != null)
            Schnell.FavoritenGeaendert();
    }

    // --- Infosymbol und Menü

    public void SymbolZeigen()
    {
        if (Symbol == null)
        {
            Symbol = new Infosymbol(verborgen);
            Symbol.Klick += SchnellUmschalten;
            Symbol.Menue += MenueZeigen;
            Symbol.HinweisKlick += () => Oeffnen(null);
        }

        Symbol.Sichtbar = Einst.An("symbol");
    }

    MenuItem Eintrag(ItemsControl m, string text, string zeichen, string taste, Action tu)
    {
        var i = new MenuItem { Header = text, InputGestureText = taste == null ? null : Tasten.Name(Einst.Wert("taste." + taste)) };
        if (zeichen != null)
            i.Icon = new TextBlock { Text = zeichen, Style = (Style)wpf.FindResource("Zeichen") };
        i.Click += delegate { tu(); };
        m.Items.Add(i);
        return i;
    }

    void MenueZeigen()
    {
        Einst.Laden();
        menue = new ContextMenu { Placement = PlacementMode.MousePoint };
        Stil.Farben(menue.Resources, Stil.SystemDunkel);
        Eintrag(menue, Sprache.T("App öffnen"), "\uE8A7", "fenster", () => Oeffnen(null)).FontWeight = FontWeights.SemiBold;
        menue.Items.Add(new Separator());
        bool frei = Steuerung.Frei || !Steuerung.Bekannt;
        Eintrag(menue, Sprache.T("Zur Mitte"), "\uE81D", "mitte", () => Steuerung.Los("mitte")).IsEnabled = frei;
        foreach (var f in Favorit.Alle())
        {
            string a = "fav:" + f.Nr;
            Eintrag(menue, f.Name, "\uE734", a, () => Steuerung.Los(a)).IsEnabled = frei;
        }

        menue.Items.Add(new Separator());
        Eintrag(menue, Sprache.T("Motor sperren"), null, "sperre", Steuerung.SperreUmschalten).IsChecked = Steuerung.Gesperrt;
        Eintrag(menue, Sprache.T("Einstellungen"), "\uE713", null, () => Oeffnen("einstellungen"));
        Eintrag(menue, Sprache.T("Beenden"), "\uE7E8", null, Beenden);
        // Ohne Vordergrund würde ein Klick daneben das Menü nicht schließen.
        SetForegroundWindow(verborgen.Handle);
        menue.IsOpen = true;
        var quelle = PresentationSource.FromVisual(menue) as HwndSource;
        if (quelle != null)
            SetForegroundWindow(quelle.Handle);
    }
}
