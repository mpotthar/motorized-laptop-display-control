// Program start and command line. The calls are listed in CONTRIBUTING.md.
using System;
using System.IO;
using System.Reflection;
using System.Windows;

static class Program
{
    public static string Version
    {
        get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
    }

    [STAThread]
    static int Main(string[] a)
    {
        string action = a.Length > 0 ? a[0].ToLowerInvariant() : null;
        string test = a.Length > 2 && a[1] == "--test" ? a[2] : null;
        try
        {
            switch (action)
            {
                case null:
                    return Installer.Needed() ? RunUi(app => Installer.Prompt()) : Launch("main");
                case "--tray":
                    return Launch(null);
                case "--demo": // [ini] [small]
                    UseDemo(a.Length > 1 ? a[1] : null);
                    return Launch(a.Length > 2 ? "panel" : "main");
                case "--preview": // <folder> [de]
                    UseDemo(null);
                    Language.System = a.Length > 2 ? a[2] : "en";
                    return RunUi(app => Preview.RenderAll(app, a[1]));
                case "--check": // <ini> <cases> <output>
                    UseDemo(a[1]);
                    Language.System = "en";
                    SelfTest.Evaluate(a[2], a[3]);
                    return 0;
                case "--check-ui": // <output>
                    UseDemo(null);
                    Language.System = "en";
                    return RunUi(app => SelfTest.CheckPanel(app, a[1]));
                case "--uninstall":
                    Settings.Reload();
                    return RunUi(app => Installer.Uninstall());
                case "--install-test": // <folder>
                    Installer.Test = a[1];
                    Installer.Install(false);
                    return 0;
                case "--uninstall-test": // <folder>
                    Installer.Test = a[1];
                    Installer.TearDown();
                    return 0;
                default:
                    return Command(action, test);
            }
        }
        catch (Exception e)
        {
            if (action == "--preview" && a.Length > 1)
                File.WriteAllText(Path.Combine(a[1], "error.txt"), e.ToString());
            else if (test != null)
                File.AppendAllText(test, action + ": ERROR " + e.Message + Environment.NewLine);
            else
                MessageBox.Show(e.Message, "Display", MessageBoxButton.OK, MessageBoxImage.Warning);
            return 1;
        }
    }

    // Without a device: separate settings, no autostart, no log.
    static void UseDemo(string ini)
    {
        Settings.Demo = true;
        Settings.IniFile = ini;
    }

    static Application CreateApplication()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Theme.Initialize(app);
        return app;
    }

    static int Launch(string window)
    {
        var app = CreateApplication();
        if (new AppHost(app).Launch(window))
            app.Run();
        return 0;
    }

    static int RunUi(Action<Application> callback)
    {
        var app = CreateApplication();
        callback(app);
        return 0;
    }

    // Single command, for example from a custom shortcut. With --test it only calculates and moves nothing.
    static int Command(string action, string test)
    {
        Settings.Reload();
        action = Legacy.Name(action);
        using (var m = new Motor())
        {
            if (action != "status" && test == null)
            {
                m.Execute(action);
                return 0;
            }

            m.Status();
            string info = m.Moving ? Language.T("Rotation {0}°, lid {1}°, motor running", m.X, m.Y) : Language.T("Rotation {0}°, lid {1}°, motor idle", m.X, m.Y);
            if (action != "status")
            {
                int z, zy;
                Safety.Command(action, m.X, m.Y, out z, out zy, out info);
            }

            if (test != null)
                File.AppendAllText(test, info + Environment.NewLine);
            else
                MessageBox.Show(info, "Display");
            return 0;
        }
    }
}
