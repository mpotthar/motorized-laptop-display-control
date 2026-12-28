// Runs safety rules and sequences without a device. Used by scripts/Test.ps1.
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

static class SelfTest
{
    static bool WaitFor(Func<bool> done, int ms)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (!done())
        {
            if (DateTime.UtcNow > end)
                return false;
            Application.Current.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ApplicationIdle);
            Thread.Sleep(10);
        }

        return true;
    }

    static void RaiseMouse(UIElement e, RoutedEvent kind)
    {
        e.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = kind });
    }

    // Uses the quick panel in demo mode the way impatient people do: one action right after the other.
    public static void CheckPanel(Application wpf, string outputFile)
    {
        Theme.Forced = "dark";
        Theme.ApplyColors(wpf.Resources, true);
        Settings.Set("centerOffset", "-2");
        var app = new AppHost(wpf);
        var st = app.Controller;
        st.Launch();
        var f = app.Quick = new QuickPanel(app);
        f.ShowNow();
        var slider = (Slider)f.W.FindName("AngleSlider");
        var center = (Button)f.W.FindName("center");
        Func<bool> isIdle = () => st.Known && !st.Busy;
        using (var output = new StreamWriter(outputFile))
        {
            Action<string, bool> check = (name, ok) => output.WriteLine((ok ? "ok " : "ERROR ") + name);
            WaitFor(isIdle, 3000);
            WaitFor(() => false, 300);

            var previous = f.Bounds();
            st.Report("A long message that takes several lines and makes the window clearly taller than it was before", Tone.Error);
            WaitFor(() => false, 300);
            var tall = f.Bounds();
            st.Idle();
            WaitFor(() => false, 300);
            var afterwards = f.Bounds();
            check("window grows upwards", tall.Top < previous.Top && tall.Bottom == previous.Bottom);
            check("window returns to its size", afterwards.Top == previous.Top && afterwards.Bottom == previous.Bottom);

            st.Run("angle:28");
            WaitFor(isIdle, 4000);
            st.Run("left");
            check("command accepted during the pause", st.Busy);
            check("command executed after the pause (" + (WaitFor(isIdle, 5000) ? "" + st.X : "stuck") + ")", st.X == 43);

            RaiseMouse(slider, UIElement.PreviewMouseLeftButtonDownEvent);
            slider.Value = 0.5;
            RaiseMouse(slider, UIElement.PreviewMouseLeftButtonUpEvent);
            WaitFor(() => st.Busy, 1000);
            bool stays = Math.Abs(slider.Value - 0.5) < 0.03;
            WaitFor(isIdle, 6000);
            check("slider rotates (" + st.X + ")", st.X == -47);
            check("slider stays at the target", stays && Math.Abs(slider.Value - 0.5) < 0.03);

            Settings.Set("locked", true);
            st.Idle();
            check("lock without a message bar", ((Border)f.W.FindName("MessageBar")).Visibility == Visibility.Collapsed && !slider.IsEnabled);
            Settings.Set("locked", false);
            st.Idle();

            st.Run("center");
            WaitFor(isIdle, 6000);
            check("custom center (" + st.X + ")", st.X == -2 && slider.Value == 0 && !center.IsEnabled && ((TextBlock)f.W.FindName("Angle")).Text == "Center");
            var end = f.Bounds();
            check("window has not moved", end.Top == previous.Top && end.Left == previous.Left);

            var old = app.MainView = new MainWindow(app);
            old.ShowPage("settings");
            app.ChangeLanguage("de");
            WaitFor(() => app.MainView != old, 2000);
            var title = (TextBlock)app.MainView.W.FindName("Heading");
            var stateText = (TextBlock)app.MainView.W.FindName("Angle");
            check("language changes while running (" + title.Text + ", " + stateText.Text + ")", title.Text == "Einstellungen" && stateText.Text == "Mitte" && app.Quick == null);
        }

        app.Quitting = true;
        app.MainView.W.Close();
    }

    // Lines: "rotation lid action", "sequence action angle codes…", "target …", "hotkey modifiers:code" or "anonymize text…"
    public static void Evaluate(string casesFile, string outputFile)
    {
        using (var output = new StreamWriter(outputFile))
            foreach (var z in File.ReadAllLines(casesFile))
            {
                var p = z.Split(' ');
                output.WriteLine(z + " => " + (p[0] == "anonymize" ? MainWindow.Anonymize(z.Substring(10)) : p[0] == "hotkey" ? "" + (Hotkeys.Name(p[1]) ?? "invalid") : p[0] == "sequence" ? Sequence(p) : p[0] == "setting" ? SettingCase(p) : p[0] == "error" ? Error(p) : p[0] == "target" ? Target(p) : RuleCase(p)));
            }
    }

    // "setting lock", "setting reset" or "setting name text…". Answers with what applies now and what a restart would read.
    static string SettingCase(string[] p)
    {
        string file = Settings.IniFile;
        Settings.Reload();
        if (p[1] == "lock")
            Settings.ForceLock();
        else if (p[1] == "reset")
            Settings.Reset();
        else
            new Favorite { Number = 2, X = 10, Y = 110, Name = string.Join("\n", p, 2, p.Length - 2) }.Write();
        string now = StateText();
        Settings.IniFile = file;
        Settings.Reload();
        return now + ", after restart " + StateText();
    }

    // "error fx fy x0 y0 x y target": error codes of the device, position before and after
    static string Error(string[] p)
    {
        Settings.Reload();
        var z = Array.ConvertAll(p.Skip(1).ToArray(), int.Parse);
        return Safety.DeviceError(z[0], z[1], z[2], z[3], z[4], z[5], z[6], -1).Message + " | " + StateText();
    }

    // "target poll moving x target y targetLid": position after a rotation
    static string Target(string[] p)
    {
        Settings.Reload();
        var z = Array.ConvertAll(p.Skip(1).ToArray(), int.Parse);
        try
        {
            return Safety.AtTarget(z[0], z[1] == 1, z[2], z[3], z[4], z[5]) ? "at target" : "keep polling";
        }
        catch (Exception e)
        {
            return e.Message + " | " + StateText();
        }
    }

    static string StateText()
    {
        return "locked=" + Settings.Get("locked") + " step=" + Settings.GetInt("step") + " favorites=" + Favorite.All().Count;
    }

    static string RuleCase(string[] p)
    {
        try
        {
            int x, y;
            string info;
            return Safety.Command(p[2], int.Parse(p[0]), int.Parse(p[1]), out x, out y, out info) == null ? "nothing to do" : info;
        }
        catch (Exception e)
        {
            return "BLOCKED " + e.Message;
        }
    }

    static string Sequence(string[] p)
    {
        Settings.Reload();
        int nextCode = 3, angle = int.Parse(p[2]);
        string steps = "";
        try
        {
            Safety.Sequence(p[1], q =>
            {
                steps += q + "; ";
                if (q.StartsWith("lid:"))
                    return 0;
                if (q == "behind" || q == "center")
                {
                    angle = q == "center" ? Safety.Center : 180;
                    return 0;
                }

                if (!q.StartsWith("angle:"))
                    return int.Parse(p[nextCode++]);
                angle = int.Parse(q.Substring(6));
                return 0;
            }, () => angle, () => p[1] == "open" ? angle : 111);
            return steps + "done";
        }
        catch (Exception e)
        {
            return steps + "MESSAGE " + e.Message;
        }
    }
}
