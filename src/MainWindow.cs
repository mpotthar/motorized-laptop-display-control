// Main window: navigation, control page with ring and live display, questions inside the window.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

partial class MainWindow
{
    public static readonly string[] MoveActions = { "left", "center", "right", "laptop", "tablet", "share", "open", "close" };
    const double MX = 170, MY = 136, R = 112; // center and radius of the ring

    public readonly Window W;
    readonly AppHost app;
    readonly Controller st;
    readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
    readonly List<ButtonBase> buttons = new List<ButtonBase>(), favorites = new List<ButtonBase>();
    readonly RotateTransform rotation;
    readonly Path ringAllowed, travel;
    readonly Canvas dial;
    readonly FrameworkElement knob;
    readonly TextBlock angle, lid;
    readonly ToggleButton lockButton;
    readonly MessageBar messageBar;
    double shownAngle;
    int wanted;
    bool dragging, switching, discarded;
    string page;
    Action onConfirm;
    IInputElement previous;

    T F<T>(string n) where T : class
    {
        return W.FindName(n) as T;
    }

    public MainWindow(AppHost app)
    {
        this.app = app;
        st = app.Controller;
        W = (Window)Theme.Xaml("MainWindow.xaml");
        rotation = F<RotateTransform>("Rotation");
        ringAllowed = F<Path>("RingAllowed");
        travel = F<Path>("Travel");
        dial = F<Canvas>("Dial");
        knob = F<FrameworkElement>("Knob");
        angle = F<TextBlock>("Angle");
        lid = F<TextBlock>("Lid");
        lockButton = F<ToggleButton>("LockButton");
        messageBar = new MessageBar(W);

        foreach (var n in MoveActions)
        {
            string a = n;
            var b = F<ButtonBase>(n);
            b.Click += delegate { st.Run(a); };
            SetId(b, "h_" + n, b.Tag as string);
            buttons.Add(b);
        }

        AutomationProperties.SetAutomationId(lockButton, "h_lock");
        BindToggle(lockButton, () => st.Locked, on => st.ToggleLock());
        F<Path>("Ring").Data = Arc(Motor.MaxRight, Motor.MaxLeft);
        Draw(0);
        SetUpRing();
        SetUpNavigation();
        SetUpQuestion();

        messageBar.ActionButton.Content = Language.T("Unlock");
        messageBar.ActionButton.Click += delegate { st.ToggleLock(); };
        F<ScrollViewer>("Scroller").SizeChanged += delegate { ArrangeColumns(); };
        W.PreviewKeyDown += OnKeyDown;
        W.SourceInitialized += delegate { ApplyColors(); };
        W.Deactivated += delegate { EndRecording(null); };
        W.StateChanged += delegate { app.UpdateVisible(); };
        W.IsVisibleChanged += delegate { app.UpdateVisible(); };
        W.Closing += (s, e) =>
        {
            if (app.Quitting || discarded)
                return;
            e.Cancel = true;
            bool keepRunning = Settings.On("keepRunning");
            W.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (keepRunning)
                    W.Hide();
                else
                    app.Quit();
            }));
        };
        W.MaxHeight = double.PositiveInfinity;
        W.Height = Math.Min(W.Height, SystemParameters.WorkArea.Height - 24);
        W.Width = Math.Min(W.Width, SystemParameters.WorkArea.Width - 24);
        st.Changed += UpdateView;
        ShowPage("control");
        ShowFavorites();
        UpdateView();
    }

    // Not via Click: accessibility tools toggle without clicking.
    public static void BindToggle(ToggleButton b, Func<bool> isOn, Action<bool> callback)
    {
        RoutedEventHandler h = delegate
        {
            bool on = b.IsChecked == true;
            if (on != isOn())
                callback(on);
        };
        b.Checked += h;
        b.Unchecked += h;
    }

    public static void SetId(DependencyObject d, string id, string name)
    {
        AutomationProperties.SetAutomationId(d, id);
        if (name != null)
            AutomationProperties.SetName(d, name);
    }

    // Takes the place, size and page of another main window and closes it.
    public void TakeOver(MainWindow old)
    {
        var place = old.W.RestoreBounds;
        if (!place.IsEmpty)
        {
            W.WindowStartupLocation = WindowStartupLocation.Manual;
            W.Left = place.Left;
            W.Top = place.Top;
            W.Width = place.Width;
            W.Height = place.Height;
        }

        W.WindowState = old.W.WindowState;
        ShowPage(old.page);
        if (old.W.IsVisible)
            W.Show();
        old.discarded = true;
        old.timer.Stop();
        st.Changed -= old.UpdateView;
        old.W.Close();
    }

    public void ApplyColors()
    {
        Theme.ApplyFrame(W, Theme.AppDark, Theme.Mica, "Base");
    }

    public void BringToFront()
    {
        W.Show();
        if (W.WindowState == WindowState.Minimized)
            W.WindowState = WindowState.Normal;
        W.Activate();
    }

    // --- Navigation

    void SetUpNavigation()
    {
        ListBox top = F<ListBox>("NavTop"), bottom = F<ListBox>("NavBottom");
        foreach (var l in new[] { top, bottom })
        {
            foreach (ListBoxItem i in l.Items)
                SetId(i, i.Name, (string)i.Content);
            var other = l == top ? bottom : top;
            l.SelectionChanged += (s, e) =>
            {
                var i = l.SelectedItem as ListBoxItem;
                if (i == null || switching)
                    return;
                switching = true;
                other.SelectedItem = null;
                switching = false;
                ShowPage(i.Name.Substring(2));
            };
        }

        W.SizeChanged += delegate
        {
            // Narrow window: icons only, the name appears as a tooltip.
            bool narrow = W.ActualWidth < 720;
            F<ColumnDefinition>("NavWidth").Width = new GridLength(narrow ? 54 : 216);
            foreach (var l in new[] { top, bottom })
                foreach (ListBoxItem i in l.Items)
                    i.ToolTip = narrow ? i.Content : null;
        };
    }

    public string CurrentPage
    {
        get { return page; }
    }

    public void ShowPage(string fresh)
    {
        EndRecording(null);
        page = fresh;
        var navItem = F<ListBoxItem>("n_" + fresh);
        navItem.IsSelected = true;
        F<TextBlock>("Heading").Text = (string)navItem.Content;
        bool main = fresh == "control";
        F<Grid>("ControlPage").Visibility = main ? Visibility.Visible : Visibility.Collapsed;
        F<StackPanel>("Cards").Visibility = main ? Visibility.Collapsed : Visibility.Visible;
        if (main)
            ShowLimits();
        else
            BuildPage();
        F<ScrollViewer>("Scroller").ScrollToTop();
    }

    // Two columns while there is room, otherwise one below the other.
    void ArrangeColumns()
    {
        bool narrow = F<ScrollViewer>("Scroller").ActualWidth < 610;
        var rightColumn = F<StackPanel>("RightColumn");
        Grid.SetColumn(rightColumn, narrow ? 0 : 1);
        Grid.SetRow(rightColumn, narrow ? 1 : 0);
        rightColumn.Margin = narrow ? new Thickness(0, 20, 0, 0) : new Thickness(20, 0, 0, 0);
        F<ColumnDefinition>("Column2").Width = new GridLength(narrow ? 0 : 276);
    }

    void OnKeyDown(object s, KeyEventArgs e)
    {
        if (Recording(e))
            return;
        if (F<Grid>("Overlay").Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                CloseQuestion(false);
            }

            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.None || page != "control")
            return;
        string a = e.Key == Key.Left ? "left" : e.Key == Key.Right ? "right" : e.Key == Key.Home ? "center" : null;
        if (a == null)
            return;
        e.Handled = true;
        if (!e.IsRepeat)
            st.Run(a);
    }

    // --- Question

    void SetUpQuestion()
    {
        F<Button>("QuestionYes").Click += delegate { CloseQuestion(true); };
        F<Button>("QuestionNo").Click += delegate { CloseQuestion(false); };
        SetId(F<Button>("QuestionYes"), "question_yes", null);
        SetId(F<Button>("QuestionNo"), "question_no", null);
    }

    void Ask(string title, string text, string yes, Action callback)
    {
        onConfirm = callback;
        previous = Keyboard.FocusedElement;
        F<TextBlock>("QuestionTitle").Text = title;
        F<TextBlock>("QuestionText").Text = text;
        F<Button>("QuestionYes").Content = yes;
        F<Button>("QuestionNo").Visibility = callback != null ? Visibility.Visible : Visibility.Collapsed;
        F<Grid>("Overlay").Visibility = Visibility.Visible;
        F<Button>(callback != null ? "QuestionNo" : "QuestionYes").Focus(); // Enter never triggers anything by accident
    }

    void CloseQuestion(bool yes)
    {
        F<Grid>("Overlay").Visibility = Visibility.Collapsed;
        if (previous != null)
            previous.Focus();
        var callback = onConfirm;
        onConfirm = null;
        if (yes && callback != null)
            callback();
    }

    // --- Live display

    void UpdateView()
    {
        bool ready = st.Ready;
        foreach (var b in buttons)
            b.IsEnabled = ready;
        foreach (var b in favorites)
            b.IsEnabled = b.Tag == null ? st.Known && !st.Busy : ready;
        lockButton.IsChecked = st.Locked;
        F<TextBlock>("LockIcon").Text = st.Locked ? "\uE72E" : "\uE785";
        F<ProgressBar>("Progress").Visibility = st.Busy ? Visibility.Visible : Visibility.Collapsed;
        dial.Cursor = ready ? Cursors.Hand : Cursors.Arrow;
        messageBar.ShowNow(st.Message, st.Kind);
        messageBar.ActionButton.Visibility = st.Locked && st.Kind != Tone.Quiet ? Visibility.Visible : Visibility.Collapsed;
        if (lockToggle != null)
            lockToggle.IsChecked = st.Locked;
        if (!st.Known)
        {
            lid.Text = st.Message == null ? Language.T("Connecting …") : Language.T("Not connected");
            return;
        }

        F<Button>("center").IsEnabled = ready && Math.Abs(st.X - Safety.Center) > 1;
        lid.Text = Language.T("Lid open {0}°", st.Y);
        if (dragging)
            return;
        angle.Text = Controller.AngleText(st.X);
        // After dragging, the knob stays at the target until the display gets there.
        holding &= st.Busy;
        if (!holding && Math.Abs(shownAngle - Position) > 0.1)
        {
            if (Theme.Motion && W.IsVisible)
                timer.Start();
            else
                Draw(shownAngle = Position);
        }
    }

    // --- Ring

    bool holding;

    double Position
    {
        get { return st.X - Safety.Center; }
    }

    void SetUpRing()
    {
        dial.MouseLeftButtonDown += (s, e) =>
        {
            if (!st.Ready)
                return;
            var p = e.GetPosition(dial);
            double d = (p - new Point(MX, MY)).Length;
            if (d < R - 26 || d > R + 26)
                return;
            dragging = true;
            dial.CaptureMouse();
            DragTo(p);
        };
        dial.MouseMove += (s, e) =>
        {
            if (dragging)
                DragTo(e.GetPosition(dial));
        };
        dial.MouseLeftButtonUp += (s, e) =>
        {
            if (!dragging)
                return;
            dragging = false;
            holding = true;
            dial.ReleaseMouseCapture();
            st.Run("angle:" + (wanted + Safety.Center));
        };
        dial.LostMouseCapture += (s, e) =>
        {
            if (!dragging)
                return;
            dragging = false; // cancelled, for example by switching windows: do not move anything
            UpdateView();
        };
        timer.Tick += delegate
        {
            if (dragging || holding)
                return;
            double d = Position - shownAngle;
            if (Math.Abs(d) < 0.3)
            {
                shownAngle = Position;
                timer.Stop();
            }
            else
                shownAngle += d * 0.18;
            Draw(shownAngle);
        };
    }

    // The brighter part of the ring shows how far the user's own limits reach.
    void ShowLimits()
    {
        ringAllowed.Data = Arc(Safety.Right - Safety.Center, Safety.Left - Safety.Center);
    }

    void DragTo(Point p)
    {
        double a = Math.Atan2(-(p.X - MX), p.Y - MY) * 180 / Math.PI;
        if (a < Motor.MaxRight)
            a = a < -135 ? Motor.MaxLeft : Motor.MaxRight;
        int lowest = Safety.Right - Safety.Center, highest = Safety.Left - Safety.Center;
        wanted = Math.Max(lowest, Math.Min(highest, (int)Math.Round(a / 5) * 5));
        shownAngle = wanted;
        Draw(wanted);
        angle.Text = Controller.AngleText(wanted + Safety.Center);
    }

    // Seen from above: 0 degrees = towards the user (bottom), positive = left
    static Point PointAt(double a)
    {
        double b = a * Math.PI / 180;
        return new Point(MX - R * Math.Sin(b), MY + R * Math.Cos(b));
    }

    static Geometry Arc(double fromAngle, double toAngle)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(PointAt(fromAngle), false, false);
            c.ArcTo(PointAt(toAngle), new Size(R, R), 0, Math.Abs(toAngle - fromAngle) > 180, toAngle > fromAngle ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false);
        }

        g.Freeze();
        return g;
    }

    void Draw(double a)
    {
        rotation.Angle = a;
        travel.Data = Math.Abs(a) < 0.5 ? null : Arc(0, a);
        var p = PointAt(a);
        Canvas.SetLeft(knob, p.X - 12);
        Canvas.SetTop(knob, p.Y - 12);
    }

    // --- Favorites on the control page

    public void ShowFavorites()
    {
        var u = F<UniformGrid>("FavoriteGrid");
        u.Children.Clear();
        favorites.Clear();
        var all = Favorite.All();
        foreach (var f in all)
            favorites.Add(FavoriteButton(f, "h_", st, u));
        if (all.Count < Favorite.Max)
        {
            var fresh = new Button { Style = (Style)W.FindResource("StandardButton"), Margin = new Thickness(3), ToolTip = Language.T("Save the current position as a favorite") };
            fresh.Content = WithGlyph("\uE710", Language.T("Save"));
            SetId(fresh, "h_favadd", Language.T("Save current position"));
            fresh.Click += delegate { app.SaveFavorite(); };
            u.Children.Add(fresh);
            favorites.Add(fresh);
        }

        UpdateView();
    }

    public static ButtonBase FavoriteButton(Favorite f, string prefix, Controller st, Panel target)
    {
        string a = "fav:" + f.Number;
        var b = new Button
        {
            Style = (Style)target.FindResource("StandardButton"),
            Margin = prefix == "k_" ? new Thickness(6, 4, 6, 4) : new Thickness(3),
            FontSize = prefix == "k_" ? 12 : 14,
            Tag = a,
            ToolTip = f.Name + ": " + f.Position,
            Content = new TextBlock { Text = f.Name, TextTrimming = TextTrimming.CharacterEllipsis }
        };
        SetId(b, prefix + a, f.Name);
        b.Click += delegate { st.Run(a); };
        target.Children.Add(b);
        return b;
    }

    static StackPanel WithGlyph(string glyph, string text)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(new TextBlock { Text = glyph, Style = (Style)Application.Current.FindResource("Glyph"), FontSize = 12, Margin = new Thickness(0, 1, 8, 0) });
        p.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
        return p;
    }
}

// Message bar, built the same way in both windows. It is hidden without a message.
class MessageBar
{
    readonly Border frame;
    readonly TextBlock text, glyph;
    public readonly Button ActionButton;

    public MessageBar(Window w)
    {
        frame = (Border)w.FindName("MessageBar");
        text = (TextBlock)w.FindName("Message");
        glyph = (TextBlock)w.FindName("MessageIcon");
        ActionButton = (Button)w.FindName("MessageButton");
    }

    public void ShowNow(string t, Tone kind)
    {
        frame.Visibility = t != null ? Visibility.Visible : Visibility.Collapsed;
        if (t == null)
            return;
        text.Text = t;
        glyph.Text = kind == Tone.Error ? "\uEA39" : kind == Tone.Warning ? "\uE7BA" : "\uE946";
        glyph.SetResourceReference(TextBlock.ForegroundProperty, kind == Tone.Error ? "Error" : kind == Tone.Warning ? "Warning" : "Accent");
        frame.SetResourceReference(Border.BackgroundProperty, kind == Tone.Error ? "ErrorBase" : kind == Tone.Warning ? "WarningBase" : "Notice");
    }
}
