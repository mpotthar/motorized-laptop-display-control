// Link between user interface and motor: accepts commands, runs them in the background and reports the state.
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Windows.Threading;

enum Tone
{
    Quiet,
    Info,
    Warning,
    Error
}

class Controller
{
    const string Wake = "";
    readonly BlockingCollection<string> queue = new BlockingCollection<string>();
    readonly Dispatcher ui;
    readonly DispatcherTimer hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
    DateTime lastEnd = DateTime.MinValue, closeAsked = DateTime.MinValue;
    volatile bool visible;
    string fault;

    // Read and change only on the UI thread.
    public int X, Y;
    public bool Known, Busy;
    public string Message;
    public Tone Kind;

    public event Action Changed; // position, lock or message
    public event Action<string> Notice; // important message while no window is open

    public Controller(Dispatcher ui)
    {
        this.ui = ui;
        hideTimer.Tick += delegate { Idle(); };
    }

    public static string LockedText
    {
        get { return Language.T("Motor locked"); }
    }

    public void Launch()
    {
        new Thread(Settings.Demo ? (ThreadStart)Demo : Work) { IsBackground = true, Name = "Motor" }.Start();
    }

    public bool Locked
    {
        get { return Settings.On("locked"); }
    }

    public bool Ready
    {
        get { return Known && !Busy && !Locked; }
    }

    // The device is polled only while a window is visible. Otherwise the background thread sleeps completely.
    public bool Visible
    {
        get { return visible; }
        set
        {
            if (value == visible)
                return;
            visible = value;
            if (value)
                queue.Add(Wake);
        }
    }

    // x is the device angle, shown is the angle from the user's center. 1 degree is measurement noise.
    public static string AngleText(int x)
    {
        x -= Safety.Center;
        return Math.Abs(x) <= 1 ? Language.T("Center") : Degrees(x);
    }

    // Positive angles point to the left.
    public static string Degrees(int x)
    {
        return x > 0 ? Language.T("{0}° left", x) : Language.T("{0}° right", -x);
    }

    // --- Messages

    void RaiseChanged()
    {
        if (Changed != null)
            Changed();
    }

    public void Report(string text, Tone kind)
    {
        hideTimer.Stop();
        Message = text;
        Kind = kind;
        if (kind == Tone.Warning || kind == Tone.Info && Known)
            hideTimer.Start();
        RaiseChanged();
    }

    void ReportImportant(string text, Tone kind)
    {
        Report(text, kind);
        if (!visible && Notice != null)
            Notice(text);
    }

    // Idle state: show only what someone needs to know.
    public void Idle()
    {
        hideTimer.Stop();
        if (fault != null)
        {
            Message = fault;
            Kind = Tone.Error;
        }
        else if (Locked)
        {
            Message = LockedText;
            Kind = Tone.Warning;
        }
        else
        {
            Message = null;
            Kind = Tone.Quiet;
        }

        RaiseChanged();
    }

    // --- Commands

    public void ToggleLock()
    {
        Settings.Reload();
        if (Locked)
            Settings.Set("locked", false);
        else
            Settings.ForceLock();
        if (!visible && Notice != null)
            Notice(Locked ? LockedText : Language.T("Motor unlocked"));
        if (!Busy)
            Idle();
        else
            RaiseChanged();
    }

    public void Run(string action)
    {
        if (Busy)
            return;
        if (!Known)
        {
            // Do not queue: the display must never move later by surprise.
            queue.Add(Wake);
            ReportImportant(fault ?? Language.T("Motor controller not ready yet"), Tone.Error);
            return;
        }

        Settings.Reload();
        if (Locked)
        {
            ReportImportant(LockedText, Tone.Warning);
            hideTimer.Stop();
            return;
        }

        if (action == "close" && Settings.On("confirmClose") && (DateTime.UtcNow - closeAsked).TotalSeconds > 5)
        {
            closeAsked = DateTime.UtcNow;
            ReportImportant(Language.T("Trigger again to close"), Tone.Warning);
            return;
        }

        closeAsked = DateTime.MinValue;
        Busy = true;
        hideTimer.Stop();
        Message = null;
        Kind = Tone.Quiet;
        RaiseChanged();
        // During the pause the command waits instead of getting lost. Safety checks lock and limits again afterwards.
        double remaining = Settings.GetInt("pause") - (DateTime.UtcNow - lastEnd).TotalSeconds;
        if (remaining <= 0)
        {
            queue.Add(action);
            return;
        }

        var delay = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Min(remaining, Settings.GetInt("pause"))) };
        delay.Tick += delegate
        {
            delay.Stop();
            queue.Add(action);
        };
        delay.Start();
    }

    void Done(string error)
    {
        Busy = false;
        lastEnd = DateTime.UtcNow;
        if (error != null)
            ReportImportant(error, Tone.Error);
        else
            Idle();
    }

    void SetState(int x, int y)
    {
        bool fresh = !Known;
        if (!fresh && x == X && y == Y)
            return;
        X = x;
        Y = y;
        Known = true;
        if (fresh)
        {
            fault = null;
            Idle();
        }
        else
            RaiseChanged();
    }

    void Getrennt(string reason)
    {
        fault = reason;
        Known = false;
        if (!Busy)
            Idle();
    }

    void OnUi(Action callback)
    {
        ui.BeginInvoke(callback);
    }

    // --- Background thread

    Motor Connect()
    {
        var m = new Motor();
        try
        {
            m.StatusReceived = () =>
            {
                int x = m.X, y = m.Y;
                OnUi(() => SetState(x, y));
            };
            m.Status();
            return m;
        }
        catch
        {
            m.Dispose();
            throw;
        }
    }

    void Work()
    {
        Motor m = null;
        while (true)
        {
            string a = null;
            bool accepted = false;
            try
            {
                if (m == null)
                    m = Connect();
                accepted = queue.TryTake(out a, visible ? 800 : Timeout.Infinite) && a != Wake;
                try
                {
                    m.Status();
                }
                catch (Exception)
                {
                    // After sleep mode the old connection is invalid. Nothing that moves has been sent at this point.
                    m.Dispose();
                    m = null;
                    m = Connect();
                }

                if (!accepted)
                    continue;
                m.Execute(a);
                OnUi(() => Done(null));
            }
            catch (Exception e)
            {
                string reason = e.Message;
                if (accepted)
                    OnUi(() => Done(reason));
                if (m != null)
                    continue;
                OnUi(() => Getrennt(reason));
                // Do not search all the time without a device. A window or a command wakes the thread at once.
                string waiting;
                if (!queue.TryTake(out waiting, visible ? 3000 : 60000))
                    continue;
                if (waiting != Wake)
                    OnUi(() => Done(reason));
                Thread.Sleep(200);
            }
        }
    }

    // Pretends that a device is present. Never talks to the motor.
    void Demo()
    {
        int x = 15, y = 111;
        Action publish = () =>
        {
            int a = x, b = y;
            OnUi(() => SetState(a, b));
        };
        publish();
        while (true)
        {
            string action = queue.Take(), error = null;
            if (action == Wake)
                continue;
            try
            {
                Safety.Sequence(action, q =>
                {
                    int zx, zy;
                    string info;
                    Safety.Command(q, x, y, out zx, out zy, out info);
                    zx = q == "share" ? 180 : q == "laptop" || q == "tablet" ? 0 : zx;
                    zy = q == "open" ? 110 : q == "close" ? 0 : zy;
                    while (x != zx || y != zy)
                    {
                        x += Math.Max(-4, Math.Min(4, zx - x));
                        y += Math.Max(-4, Math.Min(4, zy - y));
                        publish();
                        Thread.Sleep(30);
                    }

                    return 0;
                }, () => x, () => y);
            }
            catch (Exception e)
            {
                error = e.Message;
            }

            OnUi(() => Done(error));
        }
    }
}
