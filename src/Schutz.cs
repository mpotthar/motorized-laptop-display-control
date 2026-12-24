// Schutzregeln. Jede Bewegung läuft durch Schutz.Befehl.
using System;

// Gilt fuer App, Tastenkuerzel und Verknuepfungen. Sprachbefehle und Plus Center von Lenovo laufen daran vorbei.
static class Schutz
{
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
            throw new Exception("Der Motor ist gesperrt. Entsperren kannst du ihn in der App.");
        int links = Einst.Zahl("maxlinks"), rechts = -Einst.Zahl("maxrechts"), schritt = Einst.Zahl("schritt"), wert;
        bool drehen = false, deckel = false;
        byte c = 0;
        ziel = x;
        zielY = y;
        switch (aktion)
        {
            case "links":
                if (x >= links)
                    throw new Exception("Die Grenze nach links (" + links + "°) ist erreicht.");
                ziel = Math.Min(links, x + schritt);
                drehen = true;
                break;
            case "rechts":
                if (x <= rechts)
                    throw new Exception("Die Grenze nach rechts (" + -rechts + "°) ist erreicht.");
                ziel = Math.Max(rechts, x - schritt);
                drehen = true;
                break;
            case "mitte":
                ziel = 0;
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
                        throw new Exception("Der Deckel ist erst " + y + "° offen. Klapp ihn zuerst auf.");
                    zielY = Math.Max(90, Math.Min(Favorit.MaxDeckel, wert));
                    drehen = deckel = true;
                    break;
                }

                if (aktion.StartsWith("fav:"))
                {
                    var f = Favorit.Lies(aktion.Substring(4));
                    if (f == null)
                        throw new Exception("Diesen Favoriten gibt es nicht mehr.");
                    if (f.X > links || f.X < rechts || f.Y < Einst.Zahl("mindeckel") || f.Y > Favorit.MaxDeckel)
                        throw new Exception("„" + f.Name + "“ liegt außerhalb deiner Schutzgrenzen.");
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
            throw new Exception("Der Deckel ist nur " + y + "° offen. Gedreht wird erst ab " + Einst.Zahl("mindeckel") + "°.");
        if ((aktion == "share" || aktion == "tablet") && links < 180)
            throw new Exception("Dieser Modus dreht bis 180°, deine Grenze nach links steht auf " + links + "°.");
        if (aktion == "zu" && Einst.An("zumitte") && Math.Abs(x) > 5)
            throw new Exception("Das Display ist verdreht. Stell es vor dem Zuklappen erst auf Mitte.");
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
        return drehen && ziel == x && Math.Abs(zielY - y) <= 1 ? null : cmd;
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
        if (ersatz && aktion == "laptop")
        {
            if (Math.Abs(winkel()) > 4)
                einzel("winkel:0");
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
            throw new Exception("Die Motorsteuerung führt \"" + aktion + "\" gerade nicht aus (Code 5)." + (modus ? " In den Einstellungen gibt es dafür einen Ersatzweg." : ""));
        einzel("winkel:180");
        if (aktion == "tablet" && einzel("tablet") == 5)
            throw new Exception("Das Display ist gedreht. Den letzten Schritt macht der Motor nicht: Klapp es bitte von Hand herunter.");
    }

    public static Exception Blockade(int x, int ziel, int y, int zielY)
    {
        string t = "Das Display ist bei " + x + "° (Deckel " + y + "°) stehen geblieben, Ziel war " + ziel + "°" + (zielY < 0 ? "" : " (Deckel " + zielY + "°)") + ". Prüfe, ob etwas im Weg ist.";
        if (Einst.An("blockadesperre"))
        {
            Einst.SperreErzwingen();
            t += " Der Motor ist jetzt gesperrt.";
        }

        return new Exception(t);
    }
}
