// Quick panel at the tray icon: looks and behaves like the quick settings of Windows 11.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

class QuickPanel
{
    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo
    {
        public int StructSize;
        public ScreenRect Full, Work;
        public int Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ScreenPoint
    {
        public int X, Y;
    }

    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(ScreenPoint p, int otherwise);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfoW(IntPtr h, ref MonitorInfo s);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr insertAfter, int x, int y, int b, int t, int how);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out ScreenRect r);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern int GetWindowLongW(IntPtr h, int what);
    [DllImport("user32.dll")]
    static extern int SetWindowLongW(IntPtr h, int what, int value);

    const int MoveOnly = 0x1 | 0x4 | 0x10; // size, order and activation stay
    const double SlideDuration = 200; // milliseconds to slide in

    public readonly Window W;
    readonly AppHost app;
    readonly Controller st;
    readonly List<ButtonBase> buttons = new List<ButtonBase>(), favorites = new List<ButtonBase>();
    readonly Slider slider;
    readonly TextBlock angle, lid;
    readonly ToggleButton lockButton;
    readonly MessageBar messageBar;
    readonly Border fill = new Border { Height = 4, CornerRadius = new CornerRadius(2) };
    readonly Stopwatch slideClock = new Stopwatch();
    DateTime closedAt = DateTime.MinValue;
    bool dragging, settingValue, sliding, discarded;
    double? heldValue; // slider value that stays until the movement has ended
    int endX, endY, offsetY;

    T F<T>(string n) where T : class
    {
        return W.FindName(n) as T;
    }

    public QuickPanel(AppHost app)
    {
        this.app = app;
        st = app.Controller;
        W = (Window)Theme.Xaml("QuickPanel.xaml");
        slider = F<Slider>("AngleSlider");
        angle = F<TextBlock>("Angle");
        lid = F<TextBlock>("Lid");
        lockButton = F<ToggleButton>("LockButton");
        messageBar = new MessageBar(W);
        foreach (var n in MainWindow.MoveActions)
        {
            string a = n;
            var b = F<ButtonBase>(n);
            b.Click += delegate { st.Run(a); };
            MainWindow.SetId(b, "k_" + n, b.Tag as string);
            buttons.Add(b);
        }

        MainWindow.BindToggle(lockButton, () => st.Locked, on => st.ToggleLock());
        F<Button>("OpenApp").Click += delegate { OpenMain(null); };
        F<Button>("OpenSettings").Click += delegate { OpenMain("settings"); };
        SetUpSlider();

        W.Deactivated += delegate
        {
            if (Theme.Forced == null)
                HidePanel();
        };
        W.IsVisibleChanged += delegate { app.UpdateVisible(); };
        W.PreviewKeyDown += (s, e) =>
        {
            if (e.Key != Key.Escape)
                return;
            e.Handled = true;
            HidePanel();
        };
        W.Closing += (s, e) =>
        {
            if (app.Quitting || discarded)
                return;
            e.Cancel = true;
            W.Dispatcher.BeginInvoke(new Action(HidePanel));
        };
        W.SizeChanged += delegate
        {
            if (!W.IsVisible)
                return;
            // The new height already applies here, but the window itself grows only afterwards.
            Place(sliding ? (double?)null : 0);
            W.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (W.IsVisible && !sliding)
                    Place(0);
            }));
        };
        ApplyColors();
        var h = new WindowInteropHelper(W).Handle;
        SetWindowLongW(h, -20, GetWindowLongW(h, -20) | 0x80); // not in Alt+Tab
        st.Changed += UpdateView;
    }

    public void Discard()
    {
        EndSlide();
        discarded = true;
        st.Changed -= UpdateView;
        W.Close();
    }

    public void ApplyColors()
    {
        Theme.ApplyColors(W.Resources, Theme.SystemDark);
        Theme.ApplyFrame(W, Theme.SystemDark, Theme.Acrylic, "PanelBase");
        // The acrylic of Windows is much brighter for normal windows than in the quick settings.
        var root = F<Border>("Root");
        if (W.Background == Brushes.Transparent)
            root.SetResourceReference(Border.BackgroundProperty, "Tint");
        else
            root.Background = null;
    }

    void OpenMain(string page)
    {
        HidePanel();
        app.Open(page);
    }

    // --- Slider from -1 (far left) to 1 (far right). Both halves have the same width so that the center is in the middle.

    static double SliderValue(int x)
    {
        double ab = x - Safety.Center, left = Safety.Left - Safety.Center, right = Safety.Center - Safety.Right;
        if (Math.Abs(ab) <= 1)
            return 0;
        return ab > 0 ? -Math.Min(1, ab / Math.Max(1, left)) : Math.Min(1, -ab / Math.Max(1, right));
    }

    static int AngleAt(double r)
    {
        double ab = r < 0 ? -r * (Safety.Left - Safety.Center) : -r * (Safety.Center - Safety.Right);
        return Math.Max(Safety.Right, Math.Min(Safety.Left, (int)Math.Round(ab / 5) * 5 + Safety.Center));
    }

    void Release()
    {
        if (!dragging)
            return;
        dragging = false;
        int target = AngleAt(slider.Value);
        if (Math.Abs(target - st.X) > 1)
        {
            heldValue = SliderValue(target);
            st.Run("angle:" + target);
        }

        UpdateView();
    }

    void SetUpSlider()
    {
        fill.SetResourceReference(Border.BackgroundProperty, "Accent");
        slider.Loaded += delegate
        {
            var c = (Canvas)slider.Template.FindName("FillCanvas", slider);
            if (fill.Parent == null)
                c.Children.Add(fill);
            UpdateFill();
        };
        slider.SizeChanged += delegate { UpdateFill(); };
        slider.ValueChanged += delegate
        {
            UpdateFill();
            if (dragging && !settingValue)
                angle.Text = Controller.AngleText(AngleAt(slider.Value));
        };
        // On a click on the bar WPF reports the event as already handled, so listen for handled events too.
        slider.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler((s, e) => dragging = slider.IsEnabled), true);
        slider.MouseLeave += delegate
        {
            if (Mouse.Captured == null)
                Release();
        };
        // Evaluate only after the slider itself has finished releasing. Otherwise it moves the thumb once more.
        slider.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler((s, e) => W.Dispatcher.BeginInvoke(new Action(Release))), true);
        slider.AddHandler(Mouse.LostMouseCaptureEvent, new MouseEventHandler((s, e) => W.Dispatcher.BeginInvoke(new Action(Release))), true);
        slider.PreviewKeyDown += (s, e) =>
        {
            // Arrow keys rotate in steps instead of only moving the slider.
            string a = e.Key == Key.Left ? "left" : e.Key == Key.Right ? "right" : e.Key == Key.Home ? "center" : null;
            if (a == null && e.Key != Key.Up && e.Key != Key.Down && e.Key != Key.End && e.Key != Key.PageUp && e.Key != Key.PageDown)
                return;
            e.Handled = true;
            if (a != null && !e.IsRepeat)
                st.Run(a);
        };
    }

    // The part between center and thumb is filled, because the center is zero here.
    void UpdateFill()
    {
        double width = slider.ActualWidth - 20;
        if (width <= 0)
            return;
        double center = 10 + width / 2, place = center + width / 2 * slider.Value;
        Canvas.SetLeft(fill, Math.Min(center, place));
        fill.Width = Math.Abs(place - center);
    }

    // --- Display

    void UpdateView()
    {
        if (!W.IsVisible && !sliding)
            return;
        bool ready = st.Ready;
        foreach (var b in buttons)
            b.IsEnabled = ready;
        foreach (var b in favorites)
            b.IsEnabled = ready;
        slider.IsEnabled = ready || dragging;
        lockButton.IsChecked = st.Locked;
        F<TextBlock>("LockIcon").Text = st.Locked ? "\uE72E" : "\uE785";
        F<ProgressBar>("Progress").Visibility = st.Busy ? Visibility.Visible : Visibility.Collapsed;
        // Show only what is not visible anywhere else: the lock is already shown on its tile.
        messageBar.ShowNow(st.Kind == Tone.Info || st.Message == Controller.LockedText ? null : st.Message, st.Kind);
        lid.Text = st.Known ? Language.T("Lid open {0}°", st.Y) : st.Message == null ? Language.T("Connecting …") : Language.T("Not connected");
        angle.Visibility = st.Known ? Visibility.Visible : Visibility.Collapsed;
        if (!st.Busy)
            heldValue = null;
        if (!st.Known)
            return;
        F<Button>("center").IsEnabled = ready && Math.Abs(st.X - Safety.Center) > 1;
        if (dragging)
            return;
        settingValue = true;
        slider.Value = heldValue ?? SliderValue(st.X);
        settingValue = false;
        angle.Text = Controller.AngleText(st.X);
    }

    void Refresh()
    {
        int step = Settings.GetInt("step");
        foreach (var n in new[] { "left", "right" })
        {
            var b = F<Button>(n);
            string text = n == "left" ? Language.T("{0}° to the left", step) : Language.T("{0}° to the right", step);
            b.ToolTip = text;
            MainWindow.SetId(b, "k_" + n, text);
        }

        var u = F<UniformGrid>("FavoriteGrid");
        u.Children.RemoveRange(1, u.Children.Count - 1); // the first button is "To center"
        favorites.Clear();
        foreach (var f in Favorite.All())
            favorites.Add(MainWindow.FavoriteButton(f, "k_", st, u));
    }

    public void FavoritesChanged()
    {
        if (!W.IsVisible)
            return;
        Refresh();
        UpdateView();
    }

    // --- Open and close

    public void Toggle()
    {
        // A click on the icon first takes the focus from the open panel. It should then stay closed.
        if (W.IsVisible)
            HidePanel();
        else if ((DateTime.UtcNow - closedAt).TotalMilliseconds > 350)
            ShowNow();
    }

    void HidePanel()
    {
        if (!W.IsVisible)
            return;
        EndSlide();
        dragging = false;
        closedAt = DateTime.UtcNow;
        W.Hide();
    }

    public void ShowNow()
    {
        Settings.Reload();
        Refresh();
        var h = new WindowInteropHelper(W).Handle;
        var s = CurrentScreen();
        // Move to the right screen first so that Windows picks the matching scaling.
        SetWindowPos(h, IntPtr.Zero, s.Work.Left + 50, s.Work.Top + 50, 0, 0, MoveOnly);
        Theme.Cloak(W, true);
        W.Show();
        st.Idle();
        UpdateView();
        W.UpdateLayout();
        bool smooth = Theme.Motion;
        Place(smooth ? 1 : 0);
        Theme.Cloak(W, false);
        if (Theme.Forced == null)
        {
            SetForegroundWindow(h);
            W.Activate();
        }

        if (!smooth)
            return;
        sliding = true;
        slideClock.Restart();
        CompositionTarget.Rendering += SlideStep;
    }

    void SlideStep(object s, EventArgs e)
    {
        double t = Math.Min(1, slideClock.ElapsedMilliseconds / SlideDuration);
        Set(Math.Pow(1 - t, 3)); // fast start, soft end
        if (t >= 1)
            EndSlide();
    }

    void EndSlide()
    {
        if (!sliding)
            return;
        sliding = false;
        CompositionTarget.Rendering -= SlideStep;
        if (W.IsVisible)
            Place(0);
    }

    void Set(double remaining)
    {
        SetWindowPos(new WindowInteropHelper(W).Handle, IntPtr.Zero, endX, endY + (int)(offsetY * remaining), 0, 0, MoveOnly);
    }

    MonitorInfo CurrentScreen()
    {
        var position = app.Tray != null ? app.Tray.Position() : null;
        var p = new ScreenPoint();
        if (position.HasValue)
        {
            p.X = (position.Value.Left + position.Value.Right) / 2;
            p.Y = (position.Value.Top + position.Value.Bottom) / 2;
        }

        var s = new MonitorInfo { StructSize = Marshal.SizeOf(typeof(MonitorInfo)) };
        GetMonitorInfoW(MonitorFromPoint(p, 1), ref s);
        return s;
    }

    // Into the corner at the taskbar, no matter on which side of the screen it is.
    // Without a value only the target changes, the running animation catches up.
    void Place(double? remaining)
    {
        var s = CurrentScreen();
        double scale = VisualTreeHelper.GetDpi(W).DpiScaleX;
        int margin = (int)(12 * scale), width = (int)Math.Round(W.ActualWidth * scale), height = (int)Math.Round(W.ActualHeight * scale);
        bool top = s.Work.Top > s.Full.Top, left = s.Work.Left > s.Full.Left;
        endX = left ? s.Work.Left + margin : s.Work.Right - width - margin;
        endY = top ? s.Work.Top + margin : Math.Max(s.Work.Top, s.Work.Bottom - height - margin);
        offsetY = (int)((top ? -40 : 40) * scale);
        if (remaining.HasValue)
            Set(remaining.Value);
    }

    public ScreenRect Bounds()
    {
        ScreenRect r;
        GetWindowRect(new WindowInteropHelper(W).Handle, out r);
        return r;
    }
}
