// The pages favorites, hotkeys, protection, settings and about.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

partial class MainWindow
{
    readonly Dictionary<string, Button> hotkeyButtons = new Dictionary<string, Button>();
    CheckBox lockToggle;
    TextBlock hotkeyHint;
    string recording;

    public void BuildPage()
    {
        F<StackPanel>("Cards").Children.Clear();
        hotkeyButtons.Clear();
        lockToggle = null;
        hotkeyHint = null;
        switch (page)
        {
            case "favorites": PageFavorites(); break;
            case "hotkeys": PageHotkeys(); break;
            case "protection": PageProtection(); break;
            case "settings": PageSettings(); break;
            case "about": PageAbout(); break;
        }

        ShowHotkeys();
    }

    // --- Building blocks

    static TextBlock Text(string t, string color, double size)
    {
        var b = new TextBlock { Text = t, FontSize = size, TextWrapping = TextWrapping.Wrap };
        b.SetResourceReference(TextBlock.ForegroundProperty, color);
        return b;
    }

    static Button ActionButton(string text, string id, Action callback)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("StandardButton"), Content = text };
        SetId(b, id, null);
        b.Click += delegate { callback(); };
        return b;
    }

    static Button IconButton(string glyph, string id, string name, Action callback)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource("IconButton"), Content = glyph, ToolTip = name, Margin = new Thickness(4, 0, 0, 0) };
        SetId(b, id, name);
        b.Click += delegate { callback(); };
        return b;
    }

    void Section(string title)
    {
        var l = F<StackPanel>("Cards");
        l.Children.Add(new TextBlock { Text = title, Style = (Style)W.FindResource("SectionHeading"), Margin = new Thickness(1, l.Children.Count == 0 ? 0 : 20, 0, 8) });
    }

    void Paragraph(string t)
    {
        var b = Text(t, "Muted", 13);
        b.Margin = new Thickness(1, 0, 0, 14);
        F<StackPanel>("Cards").Children.Add(b);
    }

    // One row as in Windows settings: icon, title, description, control on the right.
    void Card(string glyph, FrameworkElement left, FrameworkElement right)
    {
        var d = new DockPanel { MinHeight = 36 };
        if (right != null)
        {
            right.VerticalAlignment = VerticalAlignment.Center;
            right.Margin = new Thickness(16, 0, 0, 0);
            DockPanel.SetDock(right, Dock.Right);
            d.Children.Add(right);
        }

        if (glyph != null)
            d.Children.Add(new TextBlock { Text = glyph, Style = (Style)W.FindResource("Glyph"), FontSize = 18, Width = 20, Margin = new Thickness(2, 0, 18, 0) });
        left.VerticalAlignment = VerticalAlignment.Center;
        d.Children.Add(left);
        F<StackPanel>("Cards").Children.Add(new Border { Style = (Style)W.FindResource("CardBorder"), Padding = new Thickness(16, 13, 16, 13), Margin = new Thickness(0, 0, 0, 4), Child = d });
    }

    void Card(string glyph, string title, string description, FrameworkElement right)
    {
        var t = new StackPanel();
        t.Children.Add(Text(title, "Text", 14));
        if (description != null)
            t.Children.Add(Text(description, "Muted", 12));
        Card(glyph, t, right);
    }

    CheckBox ToggleCard(string id, string glyph, string title, string description, Func<bool> isOn, Action<bool> callback)
    {
        var c = new CheckBox { Style = (Style)W.FindResource("ToggleSwitch"), IsChecked = isOn() };
        SetId(c, "e_" + id, title);
        BindToggle(c, isOn, on =>
        {
            try
            {
                callback(on);
            }
            catch (Exception e)
            {
                c.IsChecked = isOn();
                st.Report(Language.T("Not saved: {0}", e.Message), Tone.Error);
            }
        });
        Card(glyph, title, description, c);
        return c;
    }

    void Option(string k, string glyph, string title, string description, Action after)
    {
        ToggleCard(k, glyph, title, description, () => Settings.On(k), on =>
        {
            Settings.Set(k, on);
            if (after != null)
                after();
        });
    }

    void NumberCard(string k, string glyph, string title, string description, string unit, Func<int, string> text = null, Action after = null)
    {
        text = text ?? (z => z + unit);
        var value = Text(text(Settings.GetInt(k)), "Text", 14);
        value.Width = 64;
        value.TextAlignment = TextAlignment.Center;
        value.VerticalAlignment = VerticalAlignment.Center;
        SetId(value, "e_" + k, null);
        Button minus = null, plus = null;
        Action updateButtons = () =>
        {
            minus.IsEnabled = Settings.GetInt(k) > Settings.Minimum(k);
            plus.IsEnabled = Settings.GetInt(k) < Settings.Maximum(k);
        };
        Func<string, int, Button> stepButton = (z, r) =>
        {
            var b = IconButton(z, "e_" + k + (r > 0 ? "_plus" : "_minus"), r > 0 ? Language.T("Increase: {0}", title) : Language.T("Decrease: {0}", title), () =>
            {
                Settings.Set(k, Math.Max(Settings.Minimum(k), Math.Min(Settings.Maximum(k), Settings.GetInt(k) + r * Settings.StepOf(k))).ToString());
                value.Text = text(Settings.GetInt(k));
                updateButtons();
                if (after != null)
                    after();
            });
            b.FontSize = 12;
            b.Width = b.Height = 32;
            b.Margin = new Thickness(0);
            b.ToolTip = null;
            return b;
        };
        minus = stepButton("\uE738", -1);
        plus = stepButton("\uE710", 1);
        updateButtons();
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(minus);
        p.Children.Add(value);
        p.Children.Add(plus);
        Card(glyph, title, description, p);
    }

    // --- Pages

    void PageFavorites()
    {
        var all = Favorite.All();
        foreach (var f in all)
        {
            var fav = f;
            string k = "fav:" + f.Number;
            var name = new TextBox { Style = (Style)W.FindResource("TextInput"), Text = f.Name, MaxLength = 24 };
            SetId(name, "n_" + k, Language.T("Name of the favorite"));
            var position = Text(f.Position, "Muted", 12);
            position.Margin = new Thickness(1, 5, 0, 0);
            name.LostKeyboardFocus += delegate { SaveName(fav, name); };
            name.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Return)
                    SaveName(fav, name);
            };
            var left = new StackPanel();
            left.Children.Add(name);
            left.Children.Add(position);

            var right = new StackPanel { Orientation = Orientation.Horizontal };
            right.Children.Add(HotkeyButton(k));
            right.Children.Add(IconButton("\uE72C", "u_" + k, Language.T("Replace with the current position"), () => Ask(Language.T("Replace “{0}”?", fav.Name), Language.T("The current position will be saved."), Language.T("Replace"), () =>
            {
                app.SaveFavorite(fav);
            })));
            right.Children.Add(IconButton("\uE74D", "l_" + k, Language.T("Delete"), () => Ask(Language.T("Delete “{0}”?", fav.Name), Language.T("Its hotkey will be deleted as well."), Language.T("Delete"), () =>
            {
                fav.Delete();
                app.Hotkeys.RegisterAll();
                app.FavoritesChanged();
            })));
            Card("\uE734", left, right);
        }

        if (all.Count < Favorite.Max)
        {
            var fresh = ActionButton(Language.T("Save"), "f_add", () => app.SaveFavorite());
            fresh.Style = (Style)W.FindResource("AccentButton");
            Card("\uE710", Language.T("Save current position"), null, fresh);
        }
    }

    void SaveName(Favorite f, TextBox t)
    {
        string n = Favorite.Sanitize(t.Text);
        if (n == f.Name || Favorite.Read(f.Number.ToString()) == null)
            return;
        f.Name = n.Length > 0 ? n : Language.T("Favorite {0}", f.Number);
        t.Text = f.Name;
        f.Write();
        app.FavoritesChanged(false);
    }

    void PageHotkeys()
    {
        hotkeyHint = Text("", "Muted", 13);
        hotkeyHint.Margin = new Thickness(1, 0, 0, 14);
        SetId(hotkeyHint, "HotkeyHint", null);
        F<StackPanel>("Cards").Children.Add(hotkeyHint);
        ShowHotkeyHint(null, false);
        for (int i = 0; i < Hotkeys.NonFavoriteCount; i++)
            Card(null, Hotkeys.Title(Hotkeys.All[i, 0]), null, HotkeyButton(Hotkeys.All[i, 0]));
    }

    void PageProtection()
    {
        lockToggle = ToggleCard("locked", "\uE72E", Language.T("Lock motor"), Language.T("Applies to hotkeys as well"), () => st.Locked, on => st.ToggleLock());
        Option("lockOnBlockage", "\uE7BA", Language.T("Lock after a blockage"), null, null);
        NumberCard("pause", "\uE916", Language.T("Pause between movements"), null, " s");
        Section(Language.T("Close"));
        Option("confirmClose", "\uE73E", Language.T("Confirm twice"), null, null);
        Option("closeFromCenter", "\uE8A0", Language.T("Only from the center"), null, null);
        Section(Language.T("Limits"));
        NumberCard("maxLeft", "\uE76B", Language.T("Rotate to the left"), Language.T("Share and tablet need 180°"), "°");
        NumberCard("maxRight", "\uE76C", Language.T("Rotate to the right"), null, "°");
        NumberCard("minLid", "\uE7F8", Language.T("Rotate only from lid angle"), null, "°");
    }

    void PageSettings()
    {
        Section("App");
        Card("\uE774", Language.T("Language"), Language.German ? "Language" : "Sprache", LanguageButton());
        ToggleCard("autostart", "\uE7E8", Language.T("Start with Windows"), null, () => Settings.Autostart, on => Settings.Autostart = on);
        Option("icon", "\uE8BC", Language.T("Icon next to the clock"), null, app.ShowTrayIcon);
        Option("keepRunning", "\uE73F", Language.T("Keep running after closing"), Language.T("Required for hotkeys"), null);
        Section(Language.T("Movement"));
        NumberCard("step", "\uE7AD", Language.T("Rotation step"), null, "°");
        NumberCard("centerOffset", "\uE81D", Language.T("Align center"), Language.T("If the display is not straight in the center"), "°", v => v == 0 ? "0°" : Controller.Degrees(v), st.Idle);
        NumberCard("openAngle", "\uE7F8", Language.T("Opening angle"), Language.T("Default: 110°"), "°");
        Option("alternativeWay", "\uE8CB", Language.T("Alternative way for tablet and share"), Language.T("Rotates to 180° if the device refuses the mode"), null);
        Section(Language.T("More"));
        Card("\uE777", Language.T("Reset to defaults"), Language.T("Favorites are kept"), ActionButton(Language.T("Reset"), "e_reset", () =>
            Ask(Language.T("Reset to defaults?"), Language.T("Favorites and the motor lock are kept."), Language.T("Reset"), () =>
            {
                Settings.Reset();
                app.Hotkeys.RegisterAll();
                app.ShowTrayIcon();
                BuildPage();
                st.Idle();
            })));
        Card("\uE7E8", Language.T("Quit app"), null, ActionButton(Language.T("Quit"), "e_quit", app.Quit));
    }

    // Button with a menu, because the app has no drop-down list anywhere else.
    Button LanguageButton()
    {
        Button b = null;
        string selected = Settings.Get("language"), name = null;
        var menu = new ContextMenu { Placement = PlacementMode.Bottom };
        for (int i = 0; i < Language.Choices.GetLength(0); i++)
        {
            string k = Language.Choices[i, 0], text = Language.Choices[i, 1] ?? Language.T("Same as Windows");
            var entry = new MenuItem { Header = text, IsChecked = k == selected };
            entry.Click += delegate
            {
                if (k != selected)
                    app.ChangeLanguage(k);
            };
            SetId(entry, "e_language_" + k, text);
            menu.Items.Add(entry);
            if (k == selected || name == null)
                name = text;
        }

        b = ActionButton(name, "e_language", () =>
        {
            menu.PlacementTarget = b;
            menu.IsOpen = true;
        });
        var content = new StackPanel { Orientation = Orientation.Horizontal };
        content.Children.Add(new TextBlock { Text = name });
        content.Children.Add(new TextBlock { Text = "\uE70D", Style = (Style)W.FindResource("Glyph"), FontSize = 10, Margin = new Thickness(10, 2, 0, 0) });
        b.Content = content;
        SetId(b, "e_language", Language.T("Language") + ": " + name);
        return b;
    }

    void PageAbout()
    {
        var name = new StackPanel();
        name.Children.Add(Text("Display", "Text", 18));
        name.Children.Add(Text("Version " + Program.Version, "Muted", 12));
        Card("\uE7F4", name, ActionButton(Language.T("Copy diagnostics"), "i_diagnostics", CopyDiagnostics));
        Card("\uE8B7", Language.T("Log and settings"), Language.T("All data stays on this device"), ActionButton(Language.T("Open folder"), "i_folder", () =>
            Process.Start(new ProcessStartInfo(System.IO.Path.GetDirectoryName(Settings.Exe)) { UseShellExecute = true, Verb = "open" })));

        Section(Language.T("Legal"));
        LongText(Language.T("Legal"), Theme.ResourceText(Language.German ? "Legal.de.txt" : "Legal.en.txt"));
        Section(Language.T("License"));
        LongText(Language.T("License"), Theme.ResourceText("LICENSE"));
    }

    void LongText(string title, string t)
    {
        var b = new TextBox
        {
            Text = t.Trim(),
            IsReadOnly = true,
            BorderThickness = new Thickness(0),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13,
            Padding = new Thickness(0),
            Background = null
        };
        b.SetResourceReference(Control.ForegroundProperty, "Text");
        b.SetResourceReference(TextBox.SelectionBrushProperty, "Accent");
        SetId(b, "i_text", title);
        Card(null, b, null);
    }

    // Messages can contain paths with the user name and, in „…“ or “…”, the name of a favorite.
    public static string Anonymize(string t)
    {
        t = t.Replace(System.IO.Path.GetDirectoryName(Settings.Exe), "<app folder>").Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "<profile>");
        return System.Text.RegularExpressions.Regex.Replace(t, "[„“].*[“”]", "“…”");
    }

    // For bug reports: deliberately without names, paths and serial numbers.
    void CopyDiagnostics()
    {
        string t = "Display " + Program.Version + "\r\nWindows " + Environment.OSVersion.Version + "\r\nMotor: " +
            (st.Known ? Language.T("Rotation {0}, lid {1}", st.X, st.Y) : Language.T("not connected")) + (st.Locked ? Language.T(", locked") : "") + "\r\n" + Language.T("Message") + ": " + (st.Message ?? Language.T("none"));
        t = Anonymize(t);
        try
        {
            Clipboard.SetText(t);
            st.Report(Language.T("Diagnostics copied"), Tone.Info);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            st.Report(Language.T("Clipboard is busy"), Tone.Warning);
        }
    }

    // --- Record a hotkey

    Button HotkeyButton(string k)
    {
        var b = ActionButton("", "t_" + k, () =>
        {
            recording = k;
            app.Hotkeys.UnregisterAll();
            ShowHotkeyHint(Language.T("Press the new combination. Del clears it, Esc cancels."), false);
            ShowHotkeys();
        });
        b.MinWidth = 168;
        hotkeyButtons[k] = b;
        return b;
    }

    void ShowHotkeyHint(string t, bool error)
    {
        if (hotkeyHint == null)
        {
            if (error)
                st.Report(t, Tone.Warning);
            return;
        }

        hotkeyHint.Text = t ?? Language.T("Click to change");
        hotkeyHint.SetResourceReference(TextBlock.ForegroundProperty, error ? "Error" : "Muted");
    }

    void ShowHotkeys()
    {
        foreach (var p in hotkeyButtons)
        {
            bool taken = app.Hotkeys.Taken(p.Key);
            string n = Hotkeys.Name(Settings.Get("hotkey." + p.Key));
            p.Value.Content = recording == p.Key ? Language.T("Press keys …") : n == null ? Language.T("Not set") : taken ? Language.T("{0} (in use)", n) : n;
            p.Value.SetResourceReference(Control.ForegroundProperty, taken ? "Error" : n == null ? "Muted" : "Text");
            p.Value.ToolTip = taken ? Language.T("Used by another program") : null;
        }
    }

    void EndRecording(string value)
    {
        if (recording == null)
            return;
        string k = recording;
        recording = null;
        if (value != null)
            Settings.Set("hotkey." + k, value);
        app.Hotkeys.RegisterAll();
        ShowHotkeyHint(null, false);
        ShowHotkeys();
    }

    bool Recording(KeyEventArgs e)
    {
        if (recording == null)
            return false;
        e.Handled = true;
        var t = e.Key == Key.System ? e.SystemKey : e.Key;
        var m = Keyboard.Modifiers;
        if (Hotkeys.IsModifierKey(t))
            return true;
        if (m == ModifierKeys.None && t == Key.Escape)
            EndRecording(null);
        else if (m == ModifierKeys.None && (t == Key.Delete || t == Key.Back))
            EndRecording("");
        else
        {
            string value, objection = Hotkeys.Objection(recording, m, t, out value);
            if (objection != null)
                ShowHotkeyHint(objection, true);
            else
                EndRecording(value);
        }

        return true;
    }
}
