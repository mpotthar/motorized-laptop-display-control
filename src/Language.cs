// Language of the user interface. The code contains the English texts, ui/German.txt the German ones.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Text.RegularExpressions;

static class Language
{
    // Key and display name of each choice. Languages keep their own name everywhere.
    public static readonly string[,] Choices = { { "auto", null }, { "en", "English" }, { "de", "Deutsch" } };

    // Used for "auto". Tests and images set it so that they give the same result on every PC.
    public static string System = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    static readonly Lazy<Dictionary<string, string>> german = new Lazy<Dictionary<string, string>>(Read);

    public static bool German
    {
        get
        {
            string s = Settings.Get("language");
            return (s == "de" || s == "en" ? s : System) == "de";
        }
    }

    // Translates a text and then fills in the values for {0}, {1} and so on.
    public static string T(string english, params object[] values)
    {
        string t;
        if (!German || !german.Value.TryGetValue(english, out t))
            t = english;
        return values.Length == 0 ? t : string.Format(t, values);
    }

    // One line per text: English = German
    static Dictionary<string, string> Read()
    {
        var d = new Dictionary<string, string>();
        foreach (var line in Theme.ResourceText("German.txt").Split('\n'))
        {
            int n = line.IndexOf(" = ", StringComparison.Ordinal);
            if (n > 0)
                d[line.Substring(0, n).Replace("\\n", "\n")] = line.Substring(n + 3).Trim().Replace("\\n", "\n");
        }

        return d;
    }

    // Translates the visible texts of a window description before WPF reads it.
    public static string Xaml(string x)
    {
        if (!German)
            return x;
        MatchEvaluator translate = m => m.Groups[1].Value + SecurityElement.Escape(T(m.Groups[2].Value)) + m.Groups[3].Value;
        x = Regex.Replace(x, "(\\s(?:Text|Content|Tag|ToolTip|Title|AutomationProperties\\.Name)=\")([^\"{&]+)(\")", translate);
        return Regex.Replace(x, "(<ListBoxItem [^>]*>)([^<]+)(</ListBoxItem>)", translate);
    }
}
