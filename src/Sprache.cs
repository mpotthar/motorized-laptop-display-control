// Sprache der Oberfläche. Die deutschen Texte stehen im Code, die englischen in ui/Englisch.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;

static class Sprache
{
    // Kennung und Anzeigename der Auswahl. Die Namen der Sprachen bleiben in jeder Sprache gleich.
    public static readonly string[,] Auswahl = { { "auto", null }, { "de", "Deutsch" }, { "en", "English" } };

    // Gilt bei "auto". Tests und Bilder setzen es fest, damit sie auf jedem PC gleich ausfallen.
    public static string Windows = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    static readonly Lazy<Dictionary<string, string>> englisch = new Lazy<Dictionary<string, string>>(Lies);

    public static bool Englisch
    {
        get
        {
            string s = Einst.Wert("sprache");
            return (s == "de" || s == "en" ? s : Windows) != "de";
        }
    }

    // Übersetzt einen Text. Mit Werten füllt er danach die Stellen {0}, {1} und so weiter.
    public static string T(string deutsch, params object[] werte)
    {
        string t;
        if (!Englisch || !englisch.Value.TryGetValue(deutsch, out t))
            t = deutsch;
        return werte.Length == 0 ? t : string.Format(t, werte);
    }

    // Eine Zeile je Text: Deutsch = Englisch
    static Dictionary<string, string> Lies()
    {
        var d = new Dictionary<string, string>();
        foreach (var z in Stil.Datei("Englisch.txt").Split('\n'))
        {
            int n = z.IndexOf(" = ", StringComparison.Ordinal);
            if (n > 0)
                d[z.Substring(0, n).Replace("\\n", "\n")] = z.Substring(n + 3).Trim().Replace("\\n", "\n");
        }

        return d;
    }

    // Übersetzt die sichtbaren Texte einer Fensterbeschreibung, bevor WPF sie liest.
    public static string Xaml(string x)
    {
        if (!Englisch)
            return x;
        MatchEvaluator tausch = m => m.Groups[1].Value + SecurityElement.Escape(T(m.Groups[2].Value)) + m.Groups[3].Value;
        x = Regex.Replace(x, "(\\s(?:Text|Content|Tag|ToolTip|Title|AutomationProperties\\.Name)=\")([^\"{&]+)(\")", tausch);
        return Regex.Replace(x, "(<ListBoxItem [^>]*>)([^<]+)(</ListBoxItem>)", tausch);
    }
}
