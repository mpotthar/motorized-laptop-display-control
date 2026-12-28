// Holds everything together: controller, windows, tray icon, menu and hotkeys. Windows are created only when needed.
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

class AppHost
{
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);

    readonly Application wpf;
    readonly HwndSource hidden;
    ContextMenu menu;
    EventWaitHandle showSignal, end;
    RegisteredWaitHandle waitShow, waitQuit;

    public readonly Controller Controller;
    public readonly Hotkeys Hotkeys;
    public TrayIcon Tray;
    public MainWindow MainView;
    public QuickPanel Quick;
    public bool Quitting;

    public AppHost(Application wpf)
    {
        this.wpf = wpf;
        Settings.Reload();
        // Invisible window that receives messages from the keyboard and the taskbar
        hidden = new HwndSource(new HwndSourceParameters("Display") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0 });
        Controller = new Controller(wpf.Dispatcher);
        Hotkeys = new Hotkeys(hidden);
        Hotkeys.Pressed += OnHotkey;
        Controller.Notice += t =>
        {
            if (Tray != null)
                Tray.Notice(t);
        };
        Theme.ThemeChanged += delegate
        {
            if (MainView != null)
                MainView.ApplyColors();
            if (Quick != null)
                Quick.ApplyColors();
            menu = null;
        };
    }

    // Returns false if the app is already running. The existing window then comes to the front.
    public bool Launch(string window)
    {
        bool fresh;
        showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, Settings.Demo ? "Local\\DisplayAppDemo" : "Local\\DisplayAppShow", out fresh);
        if (!fresh)
        {
            if (window != null)
                showSignal.Set();
            return false;
        }

        waitShow = WaitFor(showSignal, () => Open(null));
        if (!Settings.Demo)
        {
            end = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.QuitSignal);
            waitQuit = WaitFor(end, Quit);
        }

        wpf.SessionEnding += delegate { Quitting = true; };
        wpf.DispatcherUnhandledException += (s, e) =>
        {
            e.Handled = true;
            Controller.Report(Language.T("Unexpected error: {0}", e.Exception.Message), Tone.Error);
        };
        Hotkeys.RegisterAll();
        ShowTrayIcon();
        Controller.Launch();
        if (window == "panel")
            ToggleQuickPanel();
        else if (window != null)
            Open(null);
        return true;
    }

    RegisteredWaitHandle WaitFor(WaitHandle h, Action callback)
    {
        return ThreadPool.RegisterWaitForSingleObject(h, (s, t) => wpf.Dispatcher.BeginInvoke(callback), null, -1, false);
    }

    public void Quit()
    {
        if (Quitting)
            return;
        Quitting = true;
        Hotkeys.UnregisterAll();
        if (Tray != null)
            Tray.Dispose();
        foreach (var w in new[] { waitShow, waitQuit })
            if (w != null)
                w.Unregister(null);
        wpf.Shutdown();
    }

    // --- Windows

    public void Open(string page)
    {
        if (MainView == null)
            MainView = new MainWindow(this);
        if (page != null)
            MainView.ShowPage(page);
        MainView.BringToFront();
    }

    public void ToggleQuickPanel()
    {
        if (Quick == null)
            Quick = new QuickPanel(this);
        Quick.Toggle();
    }

    // Texts are set while a window is built, so the main window reopens in the same place.
    public void ChangeLanguage(string language)
    {
        Settings.Set("language", language);
        wpf.Dispatcher.BeginInvoke(new Action(() =>
        {
            menu = null;
            if (Quick != null)
                Quick.Discard();
            Quick = null;
            var old = MainView;
            if (old != null)
            {
                MainView = new MainWindow(this);
                MainView.TakeOver(old);
            }

            Controller.Idle();
        }));
    }

    public void UpdateVisible()
    {
        Controller.Visible = MainView != null && MainView.W.IsVisible && MainView.W.WindowState != WindowState.Minimized || Quick != null && Quick.W.IsVisible;
    }

    void OnHotkey(string action)
    {
        if (action == "lock")
            Controller.ToggleLock();
        else if (action == "window")
            Open(null);
        else if (action == "panel")
            ToggleQuickPanel();
        else
            Controller.Run(action);
    }

    // --- Favorites

    // Saves the current position, as a new favorite or into an existing one.
    public void SaveFavorite(Favorite f = null)
    {
        var st = Controller;
        int min = Settings.GetInt("minLid");
        if (!st.Known || st.Busy)
        {
            st.Report(Language.T("Display not ready"), Tone.Warning);
            return;
        }

        if (st.Y < min || st.Y > Favorite.MaxLid)
        {
            st.Report(Language.T("Saving requires a lid angle of {0}° to {1}°", min, Favorite.MaxLid), Tone.Warning);
            return;
        }

        if (f == null)
        {
            int number = Enumerable.Range(1, Favorite.Max).FirstOrDefault(n => Favorite.Read(n.ToString()) == null);
            if (number == 0)
                return;
            f = new Favorite { Number = number, Name = Language.T("Favorite {0}", number) };
        }

        f.X = st.X;
        f.Y = st.Y;
        f.Write();
        FavoritesChanged();
        st.Report(Language.T("“{0}” saved", f.Name), Tone.Info);
    }

    public void FavoritesChanged(bool rebuildPage = true)
    {
        if (MainView != null)
        {
            MainView.ShowFavorites();
            if (rebuildPage && MainView.CurrentPage == "favorites")
                MainView.BuildPage();
        }

        if (Quick != null)
            Quick.FavoritesChanged();
    }

    // --- Tray icon and menu

    public void ShowTrayIcon()
    {
        if (Tray == null)
        {
            Tray = new TrayIcon(hidden);
            Tray.Clicked += ToggleQuickPanel;
            Tray.MenuRequested += ShowMenu;
            Tray.NoticeClicked += () => Open(null);
        }

        Tray.Visible = Settings.On("icon");
    }

    MenuItem AddItem(ItemsControl m, string text, string glyph, string hotkey, Action callback)
    {
        var i = new MenuItem { Header = text, InputGestureText = hotkey == null ? null : Hotkeys.Name(Settings.Get("hotkey." + hotkey)) };
        if (glyph != null)
            i.Icon = new TextBlock { Text = glyph, Style = (Style)wpf.FindResource("Glyph") };
        i.Click += delegate { callback(); };
        m.Items.Add(i);
        return i;
    }

    void ShowMenu()
    {
        Settings.Reload();
        menu = new ContextMenu { Placement = PlacementMode.MousePoint };
        Theme.ApplyColors(menu.Resources, Theme.SystemDark);
        AddItem(menu, Language.T("Open app"), "\uE8A7", "window", () => Open(null)).FontWeight = FontWeights.SemiBold;
        menu.Items.Add(new Separator());
        bool ready = Controller.Ready || !Controller.Known;
        AddItem(menu, Language.T("To center"), "\uE81D", "center", () => Controller.Run("center")).IsEnabled = ready;
        foreach (var f in Favorite.All())
        {
            string a = "fav:" + f.Number;
            AddItem(menu, f.Name, "\uE734", a, () => Controller.Run(a)).IsEnabled = ready;
        }

        menu.Items.Add(new Separator());
        AddItem(menu, Language.T("Lock motor"), null, "lock", Controller.ToggleLock).IsChecked = Controller.Locked;
        AddItem(menu, Language.T("Settings"), "\uE713", null, () => Open("settings"));
        AddItem(menu, Language.T("Quit"), "\uE7E8", null, Quit);
        // Without being in the foreground the menu would not close on a click next to it.
        SetForegroundWindow(hidden.Handle);
        menu.IsOpen = true;
        var source = PresentationSource.FromVisual(menu) as HwndSource;
        if (source != null)
            SetForegroundWindow(source.Handle);
    }
}
