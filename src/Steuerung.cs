// Bindeglied zwischen Oberfläche und Motor: nimmt Befehle an, führt sie im Hintergrund aus und meldet den Zustand.
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Windows.Threading;

enum Ton
{
    Still,
    Info,
    Achtung,
    Fehler
}

class Steuerung
{
    const string Wecken = "";
    readonly BlockingCollection<string> auftrag = new BlockingCollection<string>();
    readonly Dispatcher ui;
    readonly DispatcherTimer ausblenden = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
    DateTime letzte = DateTime.MinValue, zuFrage = DateTime.MinValue;
    volatile bool sichtbar;
    string stoerung;

    // Nur im Oberflächen-Thread lesen und ändern.
    public int X, Y;
    public bool Bekannt, Arbeitet;
    public string Meldung;
    public Ton Art;

    public event Action Geaendert; // Stellung, Sperre oder Meldung
    public event Action<string> Hinweis; // wichtige Meldung, während kein Fenster offen ist

    public Steuerung(Dispatcher ui)
    {
        this.ui = ui;
        ausblenden.Tick += delegate { Ruhe(); };
    }

    public static string SperrText
    {
        get { return Sprache.T("Motor gesperrt"); }
    }

    public void Starten()
    {
        new Thread(Einst.Demo ? (ThreadStart)Demo : Arbeit) { IsBackground = true, Name = "Motor" }.Start();
    }

    public bool Gesperrt
    {
        get { return Einst.An("gesperrt"); }
    }

    public bool Frei
    {
        get { return Bekannt && !Arbeitet && !Gesperrt; }
    }

    // Abgefragt wird das Gerät nur, solange ein Fenster zu sehen ist. Sonst schläft der Hintergrund-Thread ganz.
    public bool Sichtbar
    {
        get { return sichtbar; }
        set
        {
            if (value == sichtbar)
                return;
            sichtbar = value;
            if (value)
                auftrag.Add(Wecken);
        }
    }

    // x ist der Gerätewinkel, angezeigt wird der Winkel ab der eigenen Mitte. 1 Grad ist Messrauschen.
    public static string WinkelText(int x)
    {
        x -= Schutz.Mitte;
        return Math.Abs(x) <= 1 ? Sprache.T("Mitte") : Grad(x);
    }

    // Positive Winkel zeigen nach links.
    public static string Grad(int x)
    {
        return x > 0 ? Sprache.T("{0}° links", x) : Sprache.T("{0}° rechts", -x);
    }

    // --- Meldungen

    void Sage()
    {
        if (Geaendert != null)
            Geaendert();
    }

    public void Melde(string text, Ton art)
    {
        ausblenden.Stop();
        Meldung = text;
        Art = art;
        if (art == Ton.Achtung || art == Ton.Info && Bekannt)
            ausblenden.Start();
        Sage();
    }

    void Wichtig(string text, Ton art)
    {
        Melde(text, art);
        if (!sichtbar && Hinweis != null)
            Hinweis(text);
    }

    // Grundzustand: nur zeigen, was jemand wissen muss.
    public void Ruhe()
    {
        ausblenden.Stop();
        if (stoerung != null)
        {
            Meldung = stoerung;
            Art = Ton.Fehler;
        }
        else if (Gesperrt)
        {
            Meldung = SperrText;
            Art = Ton.Achtung;
        }
        else
        {
            Meldung = null;
            Art = Ton.Still;
        }

        Sage();
    }

    // --- Befehle

    public void SperreUmschalten()
    {
        Einst.Laden();
        if (Gesperrt)
            Einst.Setze("gesperrt", false);
        else
            Einst.SperreErzwingen();
        if (!sichtbar && Hinweis != null)
            Hinweis(Gesperrt ? SperrText : Sprache.T("Motor entsperrt"));
        if (!Arbeitet)
            Ruhe();
        else
            Sage();
    }

    public void Los(string aktion)
    {
        if (Arbeitet)
            return;
        if (!Bekannt)
        {
            // Nicht vormerken: Das Display soll sich nie überraschend später bewegen.
            auftrag.Add(Wecken);
            Wichtig(stoerung ?? Sprache.T("Motorsteuerung noch nicht bereit"), Ton.Fehler);
            return;
        }

        Einst.Laden();
        if (Gesperrt)
        {
            Wichtig(SperrText, Ton.Achtung);
            ausblenden.Stop();
            return;
        }

        if (aktion == "zu" && Einst.An("zubestaetigen") && (DateTime.UtcNow - zuFrage).TotalSeconds > 5)
        {
            zuFrage = DateTime.UtcNow;
            Wichtig(Sprache.T("Zum Zuklappen noch einmal auslösen"), Ton.Achtung);
            return;
        }

        zuFrage = DateTime.MinValue;
        Arbeitet = true;
        ausblenden.Stop();
        Meldung = null;
        Art = Ton.Still;
        Sage();
        // Während der Schonpause wartet der Befehl, statt verloren zu gehen. Sperre und Grenzen prüft Schutz danach noch einmal.
        double rest = Einst.Zahl("pause") - (DateTime.UtcNow - letzte).TotalSeconds;
        if (rest <= 0)
        {
            auftrag.Add(aktion);
            return;
        }

        var warte = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Min(rest, Einst.Zahl("pause"))) };
        warte.Tick += delegate
        {
            warte.Stop();
            auftrag.Add(aktion);
        };
        warte.Start();
    }

    void Fertig(string fehler)
    {
        Arbeitet = false;
        letzte = DateTime.UtcNow;
        if (fehler != null)
            Wichtig(fehler, Ton.Fehler);
        else
            Ruhe();
    }

    void Stand(int x, int y)
    {
        bool neu = !Bekannt;
        if (!neu && x == X && y == Y)
            return;
        X = x;
        Y = y;
        Bekannt = true;
        if (neu)
        {
            stoerung = null;
            Ruhe();
        }
        else
            Sage();
    }

    void Getrennt(string grund)
    {
        stoerung = grund;
        Bekannt = false;
        if (!Arbeitet)
            Ruhe();
    }

    void InUi(Action tu)
    {
        ui.BeginInvoke(tu);
    }

    // --- Hintergrund-Thread

    Motor Verbinde()
    {
        var m = new Motor();
        try
        {
            m.Neu = () =>
            {
                int x = m.X, y = m.Y;
                InUi(() => Stand(x, y));
            };
            m.Status();
            return m;
        }
        catch
        {
            m.Dispose();
            throw;
        }
    }

    void Arbeit()
    {
        Motor m = null;
        while (true)
        {
            string a = null;
            bool angenommen = false;
            try
            {
                if (m == null)
                    m = Verbinde();
                angenommen = auftrag.TryTake(out a, sichtbar ? 800 : Timeout.Infinite) && a != Wecken;
                try
                {
                    m.Status();
                }
                catch (Exception)
                {
                    // Nach dem Ruhezustand ist die alte Verbindung ungültig. Hier wurde noch nichts gesendet, das sich bewegt.
                    m.Dispose();
                    m = null;
                    m = Verbinde();
                }

                if (!angenommen)
                    continue;
                m.Ausfuehren(a);
                InUi(() => Fertig(null));
            }
            catch (Exception e)
            {
                string grund = e.Message;
                if (angenommen)
                    InUi(() => Fertig(grund));
                if (m != null)
                    continue;
                InUi(() => Getrennt(grund));
                // Ohne Gerät nicht dauernd suchen. Ein Fenster oder ein Befehl weckt sofort.
                string wartend;
                if (!auftrag.TryTake(out wartend, sichtbar ? 3000 : 60000))
                    continue;
                if (wartend != Wecken)
                    InUi(() => Fertig(grund));
                Thread.Sleep(200);
            }
        }
    }

    // Tut so, als wäre ein Gerät da. Spricht den Motor nie an.
    void Demo()
    {
        int x = 15, y = 111;
        Action zeige = () =>
        {
            int a = x, b = y;
            InUi(() => Stand(a, b));
        };
        zeige();
        while (true)
        {
            string aktion = auftrag.Take(), fehler = null;
            if (aktion == Wecken)
                continue;
            try
            {
                Schutz.Ablauf(aktion, q =>
                {
                    int zx, zy;
                    string info;
                    Schutz.Befehl(q, x, y, out zx, out zy, out info);
                    zx = q == "share" ? 180 : q == "laptop" || q == "tablet" ? 0 : zx;
                    zy = q == "auf" ? 110 : q == "zu" ? 0 : zy;
                    while (x != zx || y != zy)
                    {
                        x += Math.Max(-4, Math.Min(4, zx - x));
                        y += Math.Max(-4, Math.Min(4, zy - y));
                        zeige();
                        Thread.Sleep(30);
                    }

                    return 0;
                }, () => x, () => y);
            }
            catch (Exception e)
            {
                fehler = e.Message;
            }

            InUi(() => Fertig(fehler));
        }
    }
}
