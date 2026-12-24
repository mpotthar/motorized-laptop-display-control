// Rechnet Schutzregeln und Abläufe ohne Gerät durch. Genutzt von scripts/Testen.ps1.
using System;
using System.IO;

static class Pruefung
{
    // Zeilen: "Drehwinkel Deckelwinkel Aktion" "ablauf Aktion Winkel Antwortcodes…", "taste Zusatz:Code" oder "anonym Text…"
    public static void Rechne(string faelle, string ausgabe)
    {
        using (var aus = new StreamWriter(ausgabe))
            foreach (var z in File.ReadAllLines(faelle))
            {
                var p = z.Split(' ');
                aus.WriteLine(z + " => " + (p[0] == "anonym" ? Hauptfenster.Anonym(z.Substring(7)) : p[0] == "taste" ? "" + (Tasten.Name(p[1]) ?? "ungültig") : p[0] == "ablauf" ? Ablauf(p) : p[0] == "einst" ? Einstellung(p) : Regel(p)));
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
