// Takes over settings from versions before 2.1, which used German file and key names.
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class Legacy
{
    const string OldIni = "Einstellungen.ini", OldLog = "Protokoll.txt";
    public const string QuitSignal = "Local\\DisplayAppEnde";
    public static readonly string[] Files = { OldIni, OldIni + ".neu", OldLog };

    static readonly Dictionary<string, string> names = new Dictionary<string, string>
    {
        // Settings
        { "symbol", "icon" },
        { "weiterlaufen", "keepRunning" },
        { "gesperrt", "locked" },
        { "blockadesperre", "lockOnBlockage" },
        { "zubestaetigen", "confirmClose" },
        { "zumitte", "closeFromCenter" },
        { "ersatzweg", "alternativeWay" },
        { "schritt", "step" },
        { "maxlinks", "maxLeft" },
        { "maxrechts", "maxRight" },
        { "mindeckel", "minLid" },
        { "aufwinkel", "openAngle" },
        { "mittelage", "centerOffset" },
        // Actions, also used on the command line
        { "links", "left" },
        { "rechts", "right" },
        { "mitte", "center" },
        { "auf", "open" },
        { "zu", "close" },
        { "sperre", "lock" },
        { "schnell", "panel" },
        { "fenster", "window" }
    };

    // Returns the current name of an old one, any other text unchanged.
    public static string Name(string name)
    {
        string current;
        if (name.StartsWith("taste."))
            return "hotkey." + Name(name.Substring(6));
        if (name.StartsWith("winkel:"))
            return "angle:" + name.Substring(7);
        if (name.StartsWith("deckel:"))
            return "lid:" + name.Substring(7);
        return names.TryGetValue(name, out current) ? current : name;
    }

    // Writes the new file completely before deleting the old one, so the motor lock cannot get lost.
    public static void Convert(string iniFile)
    {
        string folder = Path.GetDirectoryName(iniFile), old = Path.Combine(folder, OldIni), oldLog = Path.Combine(folder, OldLog), log = Path.Combine(folder, "log.txt");
        if (!File.Exists(old))
            return;
        var lines = File.ReadAllLines(old).Select(l =>
        {
            int n = l.IndexOf('=');
            return n > 0 ? Name(l.Substring(0, n).Trim()) + l.Substring(n) : l;
        }).ToArray();
        File.WriteAllLines(iniFile + ".new", lines);
        File.Move(iniFile + ".new", iniFile);
        try
        {
            File.Delete(old);
            if (File.Exists(oldLog) && !File.Exists(log))
                File.Move(oldLog, log);
        }
        catch (IOException)
        {
            // The new file already counts. Leftovers are removed when the app is uninstalled.
        }
    }
}
