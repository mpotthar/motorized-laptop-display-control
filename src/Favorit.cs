// Gespeicherte Stellung aus Drehwinkel und Deckelwinkel.
using System;
using System.Collections.Generic;
using System.Linq;

class Favorit
{
    public const int Max = 6, MaxDeckel = 135;
    public int Nr, X, Y;
    public string Name;

    // null, wenn es den Favoriten nicht gibt oder sein Eintrag unbrauchbar ist
    public static Favorit Lies(string nr)
    {
        int n, x, y;
        var p = Einst.Wert("fav." + nr).Split(new[] { ';' }, 3);
        if (!int.TryParse(nr, out n) || p.Length != 3 || !int.TryParse(p[0], out x) || !int.TryParse(p[1], out y) || n < 1 || n > Max || x > Motor.MaxLinks || x < Motor.MaxRechts || y < 0 || y > MaxDeckel)
            return null;
        return new Favorit
        {
            Nr = n,
            X = x,
            Y = y,
            Name = Sauber(p[2]).Length == 0 ? "Favorit " + n : Sauber(p[2])
        };
    }

    public static List<Favorit> Alle()
    {
        return Enumerable.Range(1, Max).Select(n => Lies(n.ToString())).Where(f => f != null).ToList();
    }

    // Ohne Steuerzeichen: Ein Zeilenumbruch im Namen könnte sonst eine eigene Einstellungszeile werden.
    public static string Sauber(string name)
    {
        var s = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return s.Length > 24 ? s.Substring(0, 24).Trim() : s;
    }

    public void Schreibe()
    {
        Einst.Setze("fav." + Nr, X + ";" + Y + ";" + Sauber(Name));
    }

    public void Loesche()
    {
        Einst.Setze("fav." + Nr, "");
        Einst.Setze("taste.fav:" + Nr, "");
    }

    public string Lage
    {
        get
        {
            return (X == 0 ? "Mitte" : Math.Abs(X) + "° " + (X > 0 ? "links" : "rechts")) + ", Deckel " + Y + "°";
        }
    }
}
