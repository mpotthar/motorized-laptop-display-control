// Loads, checks and saves the settings, and handles autostart.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

static class Settings
{
    public static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    public static string IniFile = Path.Combine(Path.GetDirectoryName(Exe), "settings.ini"); // null = in memory only
    public static bool Demo;
    static bool demoAutostart, loaded, unreadable;
    static readonly object gate = new object(); // used by both the user interface and the motor thread
    static Dictionary<string, string> values = new Dictionary<string, string>();

    static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>
    {
        { "language", "auto" },
        { "icon", "1" },
        { "keepRunning", "1" },
        { "locked", "0" },
        { "lockOnBlockage", "1" },
        { "confirmClose", "1" },
        { "closeFromCenter", "1" },
        { "alternativeWay", "0" },
        { "step", "15" },
        { "maxLeft", "180" },
        { "maxRight", "90" },
        { "minLid", "90" },
        { "pause", "1" },
        { "openAngle", "110" },
        { "centerOffset", "0" },
        // Hotkeys: modifiers (1 Alt, 2 Ctrl, 4 Shift, 8 Win) : virtual key code
        { "hotkey.left", "3:37" },
        { "hotkey.right", "3:39" },
        { "hotkey.center", "3:36" },
        { "hotkey.laptop", "3:76" },
        { "hotkey.tablet", "3:84" },
        { "hotkey.share", "3:83" }
    };

    // Lowest value, highest value, step. Values outside the range are limited.
    static readonly Dictionary<string, int[]> Ranges = new Dictionary<string, int[]>
    {
        { "step", new[] { 5, 45, 5 } },
        { "maxLeft", new[] { 0, 180, 15 } },
        { "maxRight", new[] { 0, 90, 15 } },
        { "minLid", new[] { 70, 120, 5 } },
        { "pause", new[] { 0, 10, 1 } },
        { "openAngle", new[] { 90, 135, 5 } },
        { "centerOffset", new[] { -4, 4, 1 } }
    };

    public static void Reload()
    {
        lock (gate)
        {
            try
            {
                if (IniFile != null && !File.Exists(IniFile))
                    Legacy.Convert(IniFile);
            }
            catch (Exception)
            {
                unreadable = !loaded;
                return;
            }

            if (IniFile == null || !File.Exists(IniFile))
            {
                unreadable = false;
                return;
            }

            for (int i = 0; i < 5; i++)
                try
                {
                    var fresh = new Dictionary<string, string>();
                    foreach (var z in File.ReadAllLines(IniFile))
                    {
                        int n = z.IndexOf('=');
                        if (n > 0)
                            fresh[z.Substring(0, n).Trim()] = z.Substring(n + 1).Trim();
                    }

                    values = fresh;
                    loaded = true;
                    unreadable = false;
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(40); // virus scanners sometimes hold files for a moment
                }
                catch (UnauthorizedAccessException)
                {
                    break;
                }

            // Otherwise the values read last still apply. If there are none, the state of the lock is unknown and the motor stays locked.
            unreadable = !loaded;
        }
    }
    // Write a complete new file first, then swap. The motor lock survives even a crash this way.
    static void Save()
    {
        if (IniFile == null)
            return;
        if (unreadable) // do not overwrite with defaults
            throw new IOException(Language.T("Settings cannot be read right now"));
        string fresh = IniFile + ".new";
        var lines = values.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value);
        for (int i = 0;; i++)
            try
            {
                File.WriteAllLines(fresh, lines);
                if (File.Exists(IniFile))
                    File.Replace(fresh, IniFile, null);
                else
                    File.Move(fresh, IniFile);
                return;
            }
            catch (IOException)
            {
                if (i >= 4)
                    throw;
                Thread.Sleep(40); // virus scanners sometimes hold files for a moment
            }
    }

    public static string Get(string k)
    {
        lock (gate)
        {
            string v;
            if (unreadable && k == "locked")
                return "1";
            return values.TryGetValue(k, out v) || Defaults.TryGetValue(k, out v) ? v : "";
        }
    }

    public static bool On(string k)
    {
        return Get(k) == "1";
    }

    public static int GetInt(string k)
    {
        int z;
        if (!int.TryParse(Get(k), out z))
            z = int.Parse(Defaults[k]);
        return Math.Max(Minimum(k), Math.Min(Maximum(k), z));
    }

    public static int Minimum(string k)
    {
        return Ranges[k][0];
    }

    public static int Maximum(string k)
    {
        return Ranges[k][1];
    }

    public static int StepOf(string k)
    {
        return Ranges[k][2];
    }

    public static void Set(string k, string v)
    {
        lock (gate)
        {
            Reload();
            values[k] = v;
            Save();
        }
    }

    public static void Set(string k, bool on)
    {
        Set(k, on ? "1" : "0");
    }

    // The motor lock has to apply even if the file cannot be written.
    public static void ForceLock()
    {
        lock (gate)
        {
            try
            {
                Set("locked", true);
            }
            catch (Exception)
            {
                values["locked"] = "1";
                IniFile = null;
            }
        }
    }

    // Favorites, the language and an active motor lock are kept.
    public static void Reset()
    {
        lock (gate)
        {
            Reload();
            values = values.Where(p => p.Key == "locked" || p.Key == "language" || p.Key.StartsWith("fav.") || p.Key.StartsWith("hotkey.fav:")).ToDictionary(p => p.Key, p => p.Value);
            Save();
        }
    }

    // --- Autostart

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "MotorizedDisplayControl", OldRunName = "Display";

    public static bool Autostart
    {
        get
        {
            if (Demo)
                return demoAutostart;
            using (var r = Registry.CurrentUser.OpenSubKey(Run))
                return r != null && (PointsTo(r, RunName, Exe) || PointsTo(r, OldRunName, Exe));
        }

        set
        {
            if (Demo)
                demoAutostart = value;
            else
                SetAutostart(Exe, value);
        }
    }

    static bool PointsTo(RegistryKey r, string name, string exe)
    {
        return ("" + r.GetValue(name)).StartsWith("\"" + exe + "\"", StringComparison.OrdinalIgnoreCase);
    }

    // Touches only entries that point to exactly this program file. The entry was called "Display" up to version 1.1.
    public static void SetAutostart(string exe, bool on)
    {
        using (var r = Registry.CurrentUser.CreateSubKey(Run))
        {
            foreach (var n in new[] { RunName, OldRunName })
                if (PointsTo(r, n, exe))
                    r.DeleteValue(n, false);
            if (on)
                r.SetValue(RunName, "\"" + exe + "\" --tray");
        }
    }

    public static bool HasAutostart(string exe)
    {
        using (var r = Registry.CurrentUser.OpenSubKey(Run))
            return r != null && (PointsTo(r, RunName, exe) || PointsTo(r, OldRunName, exe));
    }
}
