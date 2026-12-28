// Einstellungen laden, prüfen und speichern, dazu der Autostart.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

static class Einst
{
    public static readonly string Exe = Assembly.GetExecutingAssembly().Location;
    public static string Datei = Path.Combine(Path.GetDirectoryName(Exe), "Einstellungen.ini"); // null = nur im Speicher
    public static bool Demo;
    static bool demoAutostart, gelesen, unlesbar;
    static readonly object schloss = new object(); // Oberfläche und Motor-Thread greifen beide zu
    static Dictionary<string, string> werte = new Dictionary<string, string>();

    static readonly Dictionary<string, string> Standard = new Dictionary<string, string>
    {
        { "sprache", "auto" },
        { "symbol", "1" },
        { "weiterlaufen", "1" },
        { "gesperrt", "0" },
        { "blockadesperre", "1" },
        { "zubestaetigen", "1" },
        { "zumitte", "1" },
        { "ersatzweg", "0" },
        { "schritt", "15" },
        { "maxlinks", "180" },
        { "maxrechts", "90" },
        { "mindeckel", "90" },
        { "pause", "1" },
        { "aufwinkel", "110" },
        { "mittelage", "0" },
        // Tasten: Zusatztasten (1 Alt, 2 Strg, 4 Umschalt, 8 Win) : virtueller Tastencode
        { "taste.links", "3:37" },
        { "taste.rechts", "3:39" },
        { "taste.mitte", "3:36" },
        { "taste.laptop", "3:76" },
        { "taste.tablet", "3:84" },
        { "taste.share", "3:83" }
    };

    // Kleinster Wert, größter Wert, Schritt. Was in der Datei außerhalb liegt, wird begrenzt.
    static readonly Dictionary<string, int[]> Bereich = new Dictionary<string, int[]>
    {
        { "schritt", new[] { 5, 45, 5 } },
        { "maxlinks", new[] { 0, 180, 15 } },
        { "maxrechts", new[] { 0, 90, 15 } },
        { "mindeckel", new[] { 70, 120, 5 } },
        { "pause", new[] { 0, 10, 1 } },
        { "aufwinkel", new[] { 90, 135, 5 } },
        { "mittelage", new[] { -4, 4, 1 } }
    };

    public static void Laden()
    {
        lock (schloss)
        {
            if (Datei == null || !File.Exists(Datei))
            {
                unlesbar = false;
                return;
            }

            for (int i = 0; i < 5; i++)
                try
                {
                    var neu = new Dictionary<string, string>();
                    foreach (var z in File.ReadAllLines(Datei))
                    {
                        int n = z.IndexOf('=');
                        if (n > 0)
                            neu[z.Substring(0, n).Trim()] = z.Substring(n + 1).Trim();
                    }

                    werte = neu;
                    gelesen = true;
                    unlesbar = false;
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(40); // Virenscanner halten Dateien manchmal kurz fest
                }
                catch (UnauthorizedAccessException)
                {
                    break;
                }

            // Sonst gelten die zuletzt gelesenen Werte. Gibt es keine, ist der Zustand der Sperre unbekannt: Dann bleibt der Motor stehen.
            unlesbar = !gelesen;
        }
    }
    // Erst vollständig daneben schreiben, dann austauschen. So geht die Motorsperre auch bei einem Absturz nicht verloren.
    static void Speichern()
    {
        if (Datei == null)
            return;
        if (unlesbar) // nicht mit Standardwerten überschreiben
            throw new IOException(Sprache.T("Einstellungen gerade nicht lesbar"));
        string neu = Datei + ".neu";
        var zeilen = werte.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value);
        for (int i = 0;; i++)
            try
            {
                File.WriteAllLines(neu, zeilen);
                if (File.Exists(Datei))
                    File.Replace(neu, Datei, null);
                else
                    File.Move(neu, Datei);
                return;
            }
            catch (IOException)
            {
                if (i >= 4)
                    throw;
                Thread.Sleep(40); // Virenscanner halten Dateien manchmal kurz fest
            }
    }

    public static string Wert(string k)
    {
        lock (schloss)
        {
            string v;
            if (unlesbar && k == "gesperrt")
                return "1";
            return werte.TryGetValue(k, out v) || Standard.TryGetValue(k, out v) ? v : "";
        }
    }

    public static bool An(string k)
    {
        return Wert(k) == "1";
    }

    public static int Zahl(string k)
    {
        int z;
        if (!int.TryParse(Wert(k), out z))
            z = int.Parse(Standard[k]);
        return Math.Max(Kleinster(k), Math.Min(Groesster(k), z));
    }

    public static int Kleinster(string k)
    {
        return Bereich[k][0];
    }

    public static int Groesster(string k)
    {
        return Bereich[k][1];
    }

    public static int Stufe(string k)
    {
        return Bereich[k][2];
    }

    public static void Setze(string k, string v)
    {
        lock (schloss)
        {
            Laden();
            werte[k] = v;
            Speichern();
        }
    }

    public static void Setze(string k, bool an)
    {
        Setze(k, an ? "1" : "0");
    }

    // Die Motorsperre muss auch dann gelten, wenn sich die Datei nicht schreiben lässt.
    public static void SperreErzwingen()
    {
        lock (schloss)
        {
            try
            {
                Setze("gesperrt", true);
            }
            catch (Exception)
            {
                werte["gesperrt"] = "1";
                Datei = null;
            }
        }
    }

    // Favoriten, Sprache und eine eingeschaltete Motorsperre bleiben.
    public static void Zuruecksetzen()
    {
        lock (schloss)
        {
            Laden();
            werte = werte.Where(p => p.Key == "gesperrt" || p.Key == "sprache" || p.Key.StartsWith("fav.") || p.Key.StartsWith("taste.fav:")).ToDictionary(p => p.Key, p => p.Value);
            Speichern();
        }
    }

    // --- Autostart

    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "MotorizedDisplayControl", RunAlt = "Display";

    public static bool Autostart
    {
        get
        {
            if (Demo)
                return demoAutostart;
            using (var r = Registry.CurrentUser.OpenSubKey(Run))
                return r != null && (Meiner(r, RunName, Exe) || Meiner(r, RunAlt, Exe));
        }

        set
        {
            if (Demo)
                demoAutostart = value;
            else
                AutostartSetzen(Exe, value);
        }
    }

    static bool Meiner(RegistryKey r, string name, string exe)
    {
        return ("" + r.GetValue(name)).StartsWith("\"" + exe + "\"", StringComparison.OrdinalIgnoreCase);
    }

    // Fasst nur Einträge an, die auf genau diese Programmdatei zeigen. "Display" hieß der Eintrag bis Version 1.1.
    public static void AutostartSetzen(string exe, bool an)
    {
        using (var r = Registry.CurrentUser.CreateSubKey(Run))
        {
            foreach (var n in new[] { RunName, RunAlt })
                if (Meiner(r, n, exe))
                    r.DeleteValue(n, false);
            if (an)
                r.SetValue(RunName, "\"" + exe + "\" --tray");
        }
    }

    public static bool AutostartVon(string exe)
    {
        using (var r = Registry.CurrentUser.OpenSubKey(Run))
            return r != null && (Meiner(r, RunName, exe) || Meiner(r, RunAlt, exe));
    }
}
