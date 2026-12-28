// Installs the app for the current user without administrator rights and removes it again.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

static class Installer
{
    public const string QuitSignal = "Local\\DisplayAppQuit";
    const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MotorizedDisplayControl";
    public static string Test; // set: everything goes into this folder, no registry, no start

    static string Location(Environment.SpecialFolder o, string test)
    {
        return Test != null ? Path.Combine(Test, test) : Environment.GetFolderPath(o);
    }

    static string Target
    {
        get { return Path.Combine(Location(Environment.SpecialFolder.LocalApplicationData, "Local"), "Programs", "MotorizedDisplayControl"); }
    }

    static string TargetExe
    {
        get { return Path.Combine(Target, "Display.exe"); }
    }

    static string StartMenuFolder
    {
        get { return Path.Combine(Location(Environment.SpecialFolder.Programs, "Start"), "Display"); }
    }

    static string[] Shortcuts
    {
        get { return new[] { Path.Combine(StartMenuFolder, "Display.lnk"), Path.Combine(Location(Environment.SpecialFolder.DesktopDirectory, "Desktop"), "Display.lnk") }; }
    }

    // The app runs without installation only from the source folder. A single file next to it must not be enough, it could be planted.
    public static bool Needed()
    {
        string d = Path.GetDirectoryName(Settings.Exe);
        return !string.Equals(d, Target, StringComparison.OrdinalIgnoreCase) && !File.Exists(Path.Combine(d, "src", "Program.cs"));
    }

    static bool DevicePresent()
    {
        try
        {
            using (new Motor())
                return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // --- Window

    static TextBlock Text(Panel p, string t, string color, double size, double top)
    {
        var b = new TextBlock { Text = t, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0) };
        b.SetResourceReference(TextBlock.ForegroundProperty, color);
        p.Children.Add(b);
        return b;
    }

    static Button ActionButton(Panel p, string style, string text, string id, Action callback)
    {
        var b = new Button { Style = (Style)Application.Current.FindResource(style), Content = text, Margin = new Thickness(4, 0, 4, 0) };
        MainWindow.SetId(b, id, null);
        b.Click += delegate { callback(); };
        p.Children.Add(b);
        return b;
    }

    // installed: version that is already installed, otherwise null
    public static Window CreateWindow(bool device, string installed, Action<bool> install, Action demo)
    {
        var f = new Window
        {
            Title = Language.T("Install Display"),
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontSize = 14,
            UseLayoutRounding = true
        };
        var outer = new StackPanel { Width = 440 };
        f.Content = outer;
        var p = new StackPanel { Margin = new Thickness(28, 20, 28, 24) };
        outer.Children.Add(p);
        Text(p, installed != null ? Language.T("Update Display") : Language.T("Install Display"), "Text", 24, 0).FontWeight = FontWeights.SemiBold;
        Text(p, installed != null ? "Version " + installed + " → " + Program.Version : "Version " + Program.Version, "Muted", 14, 8);

        var z = new DockPanel();
        var glyph = new TextBlock { Text = "\uE7BA", Style = (Style)Application.Current.FindResource("Glyph"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 12, 0) };
        glyph.SetResourceReference(TextBlock.ForegroundProperty, "Warning");
        z.Children.Add(glyph);
        z.Children.Add(Text(new StackPanel(), "", "Text", 14, 0).Detach(Language.T("Motor controller not found. Only the ThinkBook Plus G7 Auto Twist is supported.")));
        if (!device)
            p.Children.Add(new Border { Style = (Style)Application.Current.FindResource("CardBorder"), Padding = new Thickness(16, 13, 16, 14), Margin = new Thickness(0, 18, 0, 0), Child = z });

        var auto = new CheckBox { Style = (Style)Application.Current.FindResource("ToggleSwitch"), VerticalAlignment = VerticalAlignment.Center, IsChecked = installed != null && Settings.HasAutostart(TargetExe) };
        MainWindow.SetId(auto, "i_auto", Language.T("Start with Windows"));
        var a = new DockPanel();
        DockPanel.SetDock(auto, Dock.Right);
        a.Children.Add(auto);
        a.Children.Add(Text(new StackPanel(), "", "Text", 14, 0).Detach(Language.T("Start with Windows")));
        p.Children.Add(new Border { Style = (Style)Application.Current.FindResource("CardBorder"), Padding = new Thickness(16, 13, 16, 14), Margin = new Thickness(0, device ? 18 : 4, 0, 0), Child = a });

        var k = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        var footer = new Border { Padding = new Thickness(24, 20, 24, 20), BorderThickness = new Thickness(0, 1, 0, 0), Child = k };
        footer.SetResourceReference(Border.BackgroundProperty, "Footer");
        footer.SetResourceReference(Border.BorderBrushProperty, "Divider");
        outer.Children.Add(footer);
        var installButton = ActionButton(k, "AccentButton", installed != null ? Language.T("Update") : Language.T("Install"), "i_install", () =>
        {
            f.Close();
            install(auto.IsChecked == true);
        });
        installButton.IsEnabled = device;
        installButton.IsDefault = true;
        ActionButton(k, "StandardButton", "Demo", "i_demo", () =>
        {
            f.Close();
            demo();
        });
        f.SourceInitialized += delegate { Theme.ApplyFrame(f, Theme.AppDark, Theme.Mica, "Base"); };
        return f;
    }

    static TextBlock Detach(this TextBlock b, string text)
    {
        ((Panel)b.Parent).Children.Remove(b);
        b.Text = text;
        b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    public static void Prompt()
    {
        string installed = File.Exists(TargetExe) ? FileVersionInfo.GetVersionInfo(TargetExe).FileVersion : null;
        Version v;
        if (installed != null)
            installed = Version.TryParse(installed, out v) ? v.ToString(3) : Language.T("unknown");
        CreateWindow(DevicePresent(), installed, auto =>
        {
            Install(auto);
            Process.Start(new ProcessStartInfo(TargetExe) { UseShellExecute = false, WorkingDirectory = Target });
        }, () => Process.Start(new ProcessStartInfo(Settings.Exe, "--demo") { UseShellExecute = false })).ShowDialog();
    }

    // --- Install and remove

    static void StopRunningApp()
    {
        if (Test != null)
            return;
        foreach (var s in new[] { QuitSignal, Legacy.QuitSignal })
        {
            EventWaitHandle e;
            if (!EventWaitHandle.TryOpenExisting(s, out e))
                continue;
            e.Set();
            e.Dispose();
            Thread.Sleep(800);
        }
    }

    public static void Install(bool autostart)
    {
        StopRunningApp();
        Directory.CreateDirectory(Target);
        var data = File.ReadAllBytes(Settings.Exe);
        for (int i = 0;; i++)
            try
            {
                File.WriteAllBytes(TargetExe, data);
                break;
            }
            catch (IOException)
            {
                if (i >= 8)
                    throw new Exception(Language.T("Display is still running. Please quit it and try again."));
                Thread.Sleep(500);
            }

        foreach (var v in Shortcuts)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(v));
            Shortcut.Write(v, TargetExe, Target, Language.T("Control the motorized display"));
        }

        if (Test != null)
            return;
        using (var r = Registry.CurrentUser.CreateSubKey(KeyPath))
        {
            r.SetValue("DisplayName", "Display (Motorized Display Control)");
            r.SetValue("DisplayVersion", Program.Version);
            r.SetValue("DisplayIcon", TargetExe);
            r.SetValue("InstallLocation", Target);
            r.SetValue("Publisher", "mpotthar");
            r.SetValue("UninstallString", "\"" + TargetExe + "\" --uninstall");
            r.SetValue("NoModify", 1);
            r.SetValue("NoRepair", 1);
            r.SetValue("EstimatedSize", data.Length / 1024);
        }

        Settings.SetAutostart(TargetExe, autostart);
    }

    public static void Uninstall()
    {
        if (MessageBox.Show(Language.T("Uninstall Display?\n\nSettings and favorites will be deleted."), "Display", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
            return;
        TearDown();
        MessageBox.Show(Language.T("Display has been removed."), "Display", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // Deletes only what the installation created. Other files in the folder stay.
    public static void TearDown()
    {
        StopRunningApp();
        foreach (var v in Shortcuts)
            if (File.Exists(v) && string.Equals(Shortcut.Target(v), TargetExe, StringComparison.OrdinalIgnoreCase))
                File.Delete(v);
        if (Directory.Exists(StartMenuFolder) && Directory.GetFileSystemEntries(StartMenuFolder).Length == 0)
            Directory.Delete(StartMenuFolder);
        if (Test == null)
        {
            Settings.SetAutostart(TargetExe, false);
            Registry.CurrentUser.DeleteSubKeyTree(KeyPath, false);
        }

        foreach (var n in new[] { "settings.ini", "settings.ini.new", "log.txt" })
            if (Directory.Exists(Target))
                File.Delete(Path.Combine(Target, n));
        foreach (var n in Legacy.Files)
            if (Directory.Exists(Target))
                File.Delete(Path.Combine(Target, n));

        // A running program file cannot delete itself. cmd does it as soon as the program has ended.
        // The paths are passed as environment variables so that special characters in them have no effect. rmdir without /s deletes only an empty folder.
        var s = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /v:on /c for /l %i in (1,1,15) do @if exist \"!MDC_EXE!\" (\"%SystemRoot%\\System32\\ping.exe\" -n 2 127.0.0.1 >nul & del /f /q \"!MDC_EXE!\") & rmdir \"!MDC_DIR!\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Environment.SystemDirectory
        };
        s.EnvironmentVariables["MDC_EXE"] = TargetExe;
        s.EnvironmentVariables["MDC_DIR"] = Target;
        Process.Start(s);
    }
}

// Shortcuts (.lnk) through the Windows interface
static class Shortcut
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLink
    {
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder file, int length, IntPtr data, uint kind);
        void GetIDList(out IntPtr p);
        void SetIDList(IntPtr p);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int length);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int length);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int length);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
        void GetHotkey(out short k);
        void SetHotkey(short k);
        void GetShowCmd(out int s);
        void SetShowCmd(int s);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int length, out int number);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int number);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint ready);
        void Resolve(IntPtr window, uint kind);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
    }

    public static void Write(string file, string target, string folder, string text)
    {
        var l = (IShellLinkW)new ShellLink();
        l.SetPath(target);
        l.SetWorkingDirectory(folder);
        l.SetIconLocation(target, 0);
        l.SetDescription(text);
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(file, true);
    }

    public static string Target(string file)
    {
        var l = (IShellLinkW)new ShellLink();
        ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(file, 0);
        var s = new System.Text.StringBuilder(1024);
        l.GetPath(s, s.Capacity, IntPtr.Zero, 4);
        return s.ToString();
    }
}
