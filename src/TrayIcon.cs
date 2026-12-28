// Icon next to the clock, directly through the Windows interface: sharp at every scaling and without an extra library.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

class TrayIcon : IDisposable
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct IconData
    {
        public int StructSize;
        public IntPtr Owner;
        public int Number, Fields, CallbackMessage;
        public IntPtr IconHandle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public int State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Text;
        public int Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Title;
        public int Kind;
        public Guid ItemId;
        public IntPtr LargeIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IconIdentifier
    {
        public int StructSize;
        public IntPtr Owner;
        public int Number;
        public Guid ItemId;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern bool Shell_NotifyIconW(int what, ref IconData d);
    [DllImport("shell32.dll")]
    static extern int Shell_NotifyIconGetRect(ref IconIdentifier o, out ScreenRect r);
    [DllImport("comctl32.dll", CharSet = CharSet.Unicode)]
    static extern int LoadIconMetric(IntPtr module, IntPtr name, int size, out IntPtr bitmap);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int RegisterWindowMessageW(string name);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandleW(string name);

    const int NotifyAdd = 0, NotifyModify = 1, NotifyDelete = 2, NotifySetVersion = 4;
    const int HasMessage = 1, HasIcon = 2, HasTip = 4, HasInfo = 0x10, ShowTip = 0x80;
    const int CallbackId = 0x8001, WM_CONTEXTMENU = 0x7B, WM_DPICHANGED = 0x02E0, Selected = 0x400, KeySelect = 0x401, BalloonClicked = 0x405;

    readonly HwndSource owner;
    readonly int taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
    IntPtr small, large;
    bool shown;

    public event Action Clicked, MenuRequested, NoticeClicked;

    public TrayIcon(HwndSource owner)
    {
        this.owner = owner;
        owner.AddHook(WndProc);
    }

    IconData NewData(int fields)
    {
        return new IconData { StructSize = Marshal.SizeOf(typeof(IconData)), Owner = owner.Handle, Number = 1, Fields = fields, Tip = "", Text = "", Title = "" };
    }

    public bool Visible
    {
        get { return shown; }
        set
        {
            if (value == shown)
                return;
            if (value)
                Create();
            else
                TearDown();
        }
    }

    void Create()
    {
        FreeIcons();
        var app = (IntPtr)32512; // id of the app icon in the program file
        LoadIconMetric(GetModuleHandleW(null), app, 0, out small);
        LoadIconMetric(GetModuleHandleW(null), app, 1, out large);
        var d = NewData(HasMessage | HasIcon | HasTip | ShowTip);
        d.CallbackMessage = CallbackId;
        d.IconHandle = small;
        d.Tip = "Display";
        shown = Shell_NotifyIconW(NotifyAdd, ref d);
        d.Version = 4;
        Shell_NotifyIconW(NotifySetVersion, ref d);
    }

    void TearDown()
    {
        var d = NewData(0);
        Shell_NotifyIconW(NotifyDelete, ref d);
        shown = false;
    }

    public void Notice(string text)
    {
        if (!shown)
            return;
        var d = NewData(HasInfo);
        d.Title = "Display";
        d.Text = text.Length > 250 ? text.Substring(0, 249) + "…" : text;
        d.Kind = 4 | 0x20 | 0x80; // own large icon, respect quiet hours
        d.LargeIcon = large;
        Shell_NotifyIconW(NotifyModify, ref d);
    }

    // Position on the screen in physical pixels, or null (for example hidden in the overflow).
    public ScreenRect? Position()
    {
        var o = new IconIdentifier { StructSize = Marshal.SizeOf(typeof(IconIdentifier)), Owner = owner.Handle, Number = 1 };
        ScreenRect r;
        return shown && Shell_NotifyIconGetRect(ref o, out r) == 0 ? r : (ScreenRect?)null;
    }

    IntPtr WndProc(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
    {
        if ((msg == taskbarCreated || msg == WM_DPICHANGED) && shown)
        {
            // Explorer restarted or scaling changed
            TearDown();
            Create();
        }

        if (msg != CallbackId)
            return IntPtr.Zero;
        handled = true;
        int what = (int)(lp.ToInt64() & 0xFFFF);
        var callback = what == Selected || what == KeySelect ? Clicked : what == WM_CONTEXTMENU ? MenuRequested : what == BalloonClicked ? NoticeClicked : null;
        if (callback != null)
            callback();
        return IntPtr.Zero;
    }

    void FreeIcons()
    {
        if (small != IntPtr.Zero)
            DestroyIcon(small);
        if (large != IntPtr.Zero)
            DestroyIcon(large);
        small = large = IntPtr.Zero;
    }

    public void Dispose()
    {
        Visible = false;
        FreeIcons();
    }
}

[StructLayout(LayoutKind.Sequential)]
struct ScreenRect
{
    public int Left, Top, Right, Bottom;
}
