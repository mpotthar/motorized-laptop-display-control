// Saved position made of rotation and lid angle.
using System;
using System.Collections.Generic;
using System.Linq;

class Favorite
{
    public const int Max = 6, MaxLid = 135;
    public int Number, X, Y;
    public string Name;

    // null if the favorite does not exist or its entry is unusable
    public static Favorite Read(string number)
    {
        int n, x, y;
        var p = Settings.Get("fav." + number).Split(new[] { ';' }, 3);
        if (!int.TryParse(number, out n) || p.Length != 3 || !int.TryParse(p[0], out x) || !int.TryParse(p[1], out y) || n < 1 || n > Max || x > Motor.MaxLeft || x < Motor.MaxRight || y < 0 || y > MaxLid)
            return null;
        return new Favorite
        {
            Number = n,
            X = x,
            Y = y,
            Name = Sanitize(p[2]).Length == 0 ? Language.T("Favorite {0}", n) : Sanitize(p[2])
        };
    }

    public static List<Favorite> All()
    {
        return Enumerable.Range(1, Max).Select(n => Read(n.ToString())).Where(f => f != null).ToList();
    }

    // Without control characters: a line break in the name could otherwise become a settings line of its own.
    public static string Sanitize(string name)
    {
        var s = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return s.Length > 24 ? s.Substring(0, 24).Trim() : s;
    }

    public void Write()
    {
        Settings.Set("fav." + Number, X + ";" + Y + ";" + Sanitize(Name));
    }

    public void Delete()
    {
        Settings.Set("fav." + Number, "");
        Settings.Set("hotkey.fav:" + Number, "");
    }

    public string Position
    {
        get
        {
            return Language.T("{0}, lid {1}°", Controller.AngleText(X), Y);
        }
    }
}
