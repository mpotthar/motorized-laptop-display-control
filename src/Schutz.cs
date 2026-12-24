// Schutzregeln. Jede Bewegung läuft durch Schutz.Befehl.
using System;

// Gilt fuer App, Tastenkuerzel und Verknuepfungen. Sprachbefehle und Plus Center von Lenovo laufen daran vorbei.
static class Schutz
{
    // Weiter offen liegt das Display flach auf dem Gerät, etwa im Tablet-Modus, und stößt beim Drehen an. Nur "laptop" richtet es vorher auf.
    const int FlachAb = 145;

    // Gerätewinkel, der für den Nutzer die Mitte ist
    public static int Mitte
    {
        get { return Einst.Zahl("mittelage"); }
    }

    // Grenzen als Gerätewinkel. Weder der Gerätewinkel noch der Winkel ab der eigenen Mitte darf den Höchstwert überschreiten.
    public static int Links
    {
        get { return Einst.Zahl("maxlinks") + Math.Min(0, Mitte); }
    }

    public static int Rechts
    {
        get { return -Einst.Zahl("maxrechts") + Math.Max(0, Mitte); }
    }

    // Mit Deckelwinkel: haelt den Deckel ausdruecklich auf y. Ohne (y < 0) ist es Lenovos Format "Deckel so lassen"; das lehnt die Steuerung zeitweise mit Fehler 2/2 ab.
    public static byte[] Drehbefehl(int ziel, int y)
    {
        var p = BitConverter.GetBytes(0x80008002u | ((uint)(ziel & 0x3FF) << 4) | (y < 0 ? 3u << 16 : 2u << 16 | (uint)(y & 0x3FF) << 20));
        return new byte[]
        {
            0x56,
            0x02,
            p[0],
            p[1],
            p[2],
            p[3]
        };
    }

    public static byte[] Befehl(string aktion, int x, int y, out int ziel, out int zielY, out string info)
    {
        Einst.Laden();
        if (Einst.An("gesperrt"))
            throw new Exception(Steuerung.SperrText);
        int links = Links, rechts = Rechts, schritt = Einst.Zahl("schritt"), wert;
        bool drehen = false, deckel = false;
        byte c = 0;
        ziel = x;
        zielY = y;
        switch (aktion)
        {
            case "links":
                if (x >= links)
                    throw new Exception("Grenze links erreicht");
                ziel = Math.Min(links, x + schritt);
                drehen = true;
                break;
            case "rechts":
                if (x <= rechts)
                    throw new Exception("Grenze rechts erreicht");
                ziel = Math.Max(rechts, x - schritt);
                drehen = true;
                break;
            case "mitte":
                ziel = Math.Max(rechts, Math.Min(links, Mitte));
                drehen = true;
                break;
            case "hinten": // genau 180 Grad, nur für Tablet und Share
                if (Einst.Zahl("maxlinks") < Motor.MaxLinks)
                    throw new Exception("Grenze links steht unter 180°");
                ziel = Motor.MaxLinks;
                drehen = true;
                break;
            case "auf":
                c = 0x52;
                break;
            case "zu":
                c = 0x53;
                break;
            case "laptop":
                c = 0x54;
                break;
            case "share":
                c = 0x55;
                break;
            case "tablet":
                c = 0x60;
                break;
            default:
                if (aktion.StartsWith("deckel:") && int.TryParse(aktion.Substring(7), out wert))
                {
                    if (y < 70)
                        throw new Exception("Deckel nur " + y + "° offen");
                    zielY = Math.Max(90, Math.Min(Favorit.MaxDeckel, wert));
                    drehen = deckel = true;
                    break;
                }

                if (aktion.StartsWith("fav:"))
                {
                    var f = Favorit.Lies(aktion.Substring(4));
                    if (f == null)
                        throw new Exception("Favorit nicht gefunden");
                    if (f.X > links || f.X < rechts || f.Y < Einst.Zahl("mindeckel") || f.Y > Favorit.MaxDeckel)
                        throw new Exception("„" + f.Name + "“ liegt außerhalb der Grenzen");
                    ziel = f.X;
                    zielY = f.Y;
                    drehen = true;
                    break;
                }

                if (!aktion.StartsWith("winkel:") || !int.TryParse(aktion.Substring(7), out wert))
                    throw new Exception("Unbekannte Aktion: " + aktion);
                ziel = Math.Max(rechts, Math.Min(links, wert));
                drehen = true;
                break;
        }

        if (drehen && !deckel && y < Einst.Zahl("mindeckel"))
            throw new Exception("Deckel nur " + y + "° offen, Drehen ab " + Einst.Zahl("mindeckel") + "°");
        if (drehen && !deckel && y >= FlachAb && Math.Abs(ziel - x) > 1)
            throw new Exception("Deckel zu weit offen (" + y + "°). Erst „Laptop“ wählen");
        if ((aktion == "share" || aktion == "tablet") && Einst.Zahl("maxlinks") < 180)
            throw new Exception("Grenze links steht unter 180°");
        if (aktion == "zu" && Einst.An("zumitte") && Math.Abs(x) > 5)
            throw new Exception("Zuklappen nur aus der Mitte");
        byte[] cmd;
        if (drehen)
            cmd = Drehbefehl(ziel, zielY);
        else
            cmd = new byte[]
            {
                0x56,
                0x04,
                c,
                0
            };
        info = aktion + ": Drehwinkel " + x + ", Deckel " + y + (drehen ? ", Ziel " + ziel + (zielY != y ? "/Deckel " + zielY : "") : "") + ", Befehl " + BitConverter.ToString(cmd);
        // 1 Grad ist Messrauschen, dafür läuft der Motor nicht an.
        return drehen && Math.Abs(ziel - x) <= 1 && Math.Abs(zielY - y) <= 1 ? null : cmd;
    }

    // Ablauf eines Befehls. einzel fuehrt ihn aus und liefert den Antwortcode, 5 = nicht ausgefuehrt. Der Ersatzweg laeuft nur, wenn er eingeschaltet ist.
    public static void Ablauf(string aktion, Func<string, int> einzel, Func<int> winkel, Func<int> deckel)
    {
        int auf = Einst.Zahl("aufwinkel"); // Lenovos Aufklappen endet bei etwa 110 Grad
        if (aktion == "auf" && auf != 110 && deckel() >= 70)
        {
            einzel("deckel:" + auf);
            return;
        }

        int code = einzel(aktion);
        bool ersatz = Einst.An("ersatzweg");
        if (aktion == "laptop" && (ersatz || code != 5))
        {
            // Der Laptop-Modus endet bei 0 Grad am Gerät. Bei eigener Mitte fehlt noch das letzte Stück.
            if (Math.Abs(winkel() - Mitte) > (Mitte != 0 ? 1 : 4))
                einzel("mitte");
            return;
        }

        if (code != 5)
        {
            if (aktion == "auf" && auf != 110)
                einzel("deckel:" + auf);
            return;
        }

        bool modus = aktion == "share" || aktion == "tablet";
        if (!ersatz || !modus)
            throw new Exception(char.ToUpper(aktion[0]) + aktion.Substring(1) + " gerade nicht möglich (Code 5)" + (modus ? ". Ersatzweg in den Einstellungen einschalten" : ""));
        einzel("hinten");
        if (aktion == "tablet" && einzel("tablet") == 5)
            throw new Exception("Gedreht. Jetzt von Hand herunterklappen");
    }

    // Das Gerät meldet je Achse einen Fehler: 1 heißt unterwegs stehen geblieben, 2 gar nicht erst angenommen.
    // Hat sich das Display vor dem Fehler bewegt, war in jedem Fall etwas im Weg.
    public static bool IstBlockade(int fx, int fy, int x0, int y0, int x, int y)
    {
        return fx == 1 || fy == 1 || Math.Abs(x - x0) > 2 || Math.Abs(y - y0) > 2;
    }

    public static Exception Geraetefehler(int fx, int fy, int x0, int y0, int x, int y, int ziel, int zielY)
    {
        if (IstBlockade(fx, fy, x0, y0, x, y))
            return Blockade(x, ziel, y, zielY);
        return new Exception("Bewegung vom Gerät abgelehnt (Fehler " + fx + "/" + fy + ")");
    }

    public static Exception Blockade(int x, int ziel, int y, int zielY)
    {
        string t = "Blockiert bei " + Steuerung.WinkelText(x) + ", Deckel " + y + "° (Ziel " + Steuerung.WinkelText(ziel) + (zielY < 0 ? "" : ", Deckel " + zielY + "°") + ")";
        if (Einst.An("blockadesperre"))
        {
            Einst.SperreErzwingen();
            t += ". Motor gesperrt";
        }

        return new Exception(t);
    }
}
