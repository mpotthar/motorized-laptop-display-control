// Talks to the motor controller (USB HID 17EF:F010): reads the status, sends commands, checks the result.
using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

class Motor : IDisposable
{
    public const int MaxLeft = 180, MaxRight = -90;
    [DllImport("hid.dll")]
    static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr p, ushort[] c);
    [DllImport("hid.dll", SetLastError = true)]
    static extern bool HidD_SetOutputReport(SafeFileHandle h, byte[] b, int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr z, uint c, uint f, IntPtr t);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_List_SizeW(out int n, ref Guid g, string d, int f);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid g, string d, char[] b, int n, int f);
    public int X, Y;
    public bool Moving;
    public Action StatusReceived;
    SafeFileHandle dev;
    int outLen, inLen;
    FileStream fs;
    IAsyncResult rd;
    byte[] buf;
    public Motor()
    {
        Guid g;
        HidD_GetHidGuid(out g);
        int n;
        CM_Get_Device_Interface_List_SizeW(out n, ref g, null, 0);
        var c = new char[n];
        CM_Get_Device_Interface_ListW(ref g, null, c, n, 0);
        foreach (var p in new string (c).Split('\0'))
        {
            if (p.IndexOf("vid_17ef&pid_f010", StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            var h = CreateFileW(p, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (h.IsInvalid)
                continue;
            IntPtr pp;
            var k = new ushort[32];
            if (!HidD_GetPreparsedData(h, out pp))
            {
                h.Close();
                continue;
            }

            HidP_GetCaps(pp, k);
            HidD_FreePreparsedData(pp);
            if (k[1] == 0x00FF && k[0] == 0 && k[3] >= 8 && k[2] >= 10)
            {
                dev = h;
                inLen = k[2];
                outLen = k[3];
                fs = new FileStream(dev, FileAccess.ReadWrite, 1, true);
                Start();
                return;
            }

            h.Close();
        }

        throw new Exception(Language.T("Motor controller not found"));
    }

    public void Dispose()
    {
        try
        {
            fs.Dispose();
        }
        catch
        {
        }
    }

    void Start()
    {
        buf = new byte[inLen];
        rd = fs.BeginRead(buf, 0, buf.Length, null, null);
    }

    byte[] Read(int ms)
    {
        if (!rd.AsyncWaitHandle.WaitOne(ms))
            return null;
        fs.EndRead(rd);
        var b = buf;
        Start();
        return b;
    }

    // log.txt: commands and responses (without status polls), 200 KB at most.
    static void Log(string t)
    {
        if (Settings.Demo)
            return;
        try
        {
            string p = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Settings.Exe), "log.txt");
            if (File.Exists(p) && new FileInfo(p).Length > 200000)
                File.Delete(p);
            File.AppendAllText(p, DateTime.Now.ToString("dd.MM. HH:mm:ss.fff ") + t + Environment.NewLine);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    bool Send(byte[] cmd)
    {
        if (cmd[1] != 0x01)
            Log("-> " + BitConverter.ToString(cmd) + "  at rotation " + X + ", lid " + Y);
        var o = new byte[outLen];
        Array.Copy(cmd, o, cmd.Length);
        return HidD_SetOutputReport(dev, o, o.Length);
    }

    bool ParseStatus(byte[] b)
    {
        if (b[0] != 0x56 || b[1] != 0x01)
            return false;
        uint lo = BitConverter.ToUInt32(b, 2), hi = BitConverter.ToUInt32(b, 6);
        X = (int)(lo << 18) >> 22;
        Y = (int)(hi << 22) >> 22;
        Moving = (lo & 15) == 2 || (lo >> 28) == 2;
        if (StatusReceived != null)
            StatusReceived();
        return true;
    }

    public void Status()
    {
        // Drop old messages, but not forever: a faulty device could send without a pause.
        var end = DateTime.UtcNow.AddSeconds(1);
        while (DateTime.UtcNow < end && Read(5) != null)
        {
        }

        if (!Send(new byte[] { 0x56, 0x01 }))
            throw new Exception(Language.T("Motor controller not reachable"));
        end = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < end)
        {
            var b = Read(100);
            if (b != null && ParseStatus(b))
                return;
        }

        throw new Exception(Language.T("Motor controller does not respond"));
    }

    // Checks after a rotation whether the target was reached. If the display stops earlier, something was in the way.
    void WaitForArrival(bool rotate, int target, int targetLid)
    {
        for (int i = 0;; i++)
        {
            Status();
            try
            {
                if (!rotate || Safety.AtTarget(i, Moving, X, target, Y, targetLid))
                    return;
            }
            catch (Exception)
            {
                Log("target " + target + "/" + targetLid + " not reached, stopped at " + X + "/" + Y);
                throw;
            }

            Thread.Sleep(Safety.PollMs);
        }
    }

    public void Execute(string action)
    {
        bool fresh;
        using (var mx = new Mutex(true, "Local\\DisplayControl", out fresh))
        {
            if (!fresh)
                throw new Exception(Language.T("Another command is still running"));
            if (action == "open")
                Status();
            Safety.Sequence(action, RunSingle, () => X, () => Y);
        }
    }

    // Runs one command. Returns the response code of the device for mode commands (0 done, 4 already there, 5 not executed).
    int RunSingle(string action)
    {
        Status();
        for (int i = 0; Moving && i < 20; i++)
        {
            Thread.Sleep(250);
            Status();
        }

        if (Moving)
            throw new Exception(Language.T("The display is still moving"));
        string info;
        int target, targetLid;
        var cmd = Safety.Command(action, X, Y, out target, out targetLid, out info);
        if (cmd == null)
            return 0;
        bool lidMoves = cmd[1] == 0x02 && targetLid != Y;
        int x0 = X, y0 = Y, xv = X, yv = Y;
        bool moved = false, retried = false;
        if (!Send(cmd))
            throw new Exception(Language.T("Command not sent"));
        // The device confirms some commands late or not at all. What counts then is whether it has moved and stopped again.
        DateTime start = DateTime.UtcNow, lastMotion = start, nextPoll = start.AddMilliseconds(250);
        while (true)
        {
            var now = DateTime.UtcNow;
            if (now >= nextPoll)
            {
                Send(new byte[] { 0x56, 0x01 });
                nextPoll = DateTime.UtcNow.AddMilliseconds(250);
            }

            var b = Read(50);
            now = DateTime.UtcNow;
            if (b != null && b[0] == 0x56 && b[1] == cmd[1])
            {
                Log("<- " + BitConverter.ToString(b, 0, 10));
                int fx = (int)(BitConverter.ToUInt32(b, 2) >> 26) & 3, fy = (int)(BitConverter.ToUInt32(b, 6) >> 22) & 3;
                bool error = fx != 0 || fy != 0;
                if (error)
                    try
                    {
                        Status(); // where is the display now?
                    }
                    catch (Exception)
                    {
                        // Without a response the last reported angle counts. The lock must not fail because of that.
                    }

                // Only a command that the device did not accept at all is repeated. The motor never tries again against an obstacle.
                if (error && cmd[1] == 0x02 && !retried && !lidMoves && !moved && !Safety.IsBlockage(fx, fy, x0, y0, X, Y))
                {
                    retried = true;
                    cmd = Safety.RotateCommand(target, -1);
                    start = lastMotion = DateTime.UtcNow;
                    if (!Send(cmd))
                        throw new Exception(Language.T("Command not sent"));
                    continue;
                }

                if (error && moved)
                    throw Safety.Blockage(X, target, Y, lidMoves ? targetLid : -1);
                if (error)
                    throw Safety.DeviceError(fx, fy, x0, y0, X, Y, target, lidMoves ? targetLid : -1);
                WaitForArrival(cmd[1] == 0x02, target, lidMoves ? targetLid : -1);
                return cmd[1] == 0x04 ? b[2] & 15 : 0;
            }

            if (b != null && ParseStatus(b))
            {
                if (Math.Abs(X - xv) > 1 || Math.Abs(Y - yv) > 1 || Moving)
                {
                    lastMotion = now;
                    xv = X;
                    yv = Y;
                }

                if (Math.Abs(X - x0) > 2 || Math.Abs(Y - y0) > 2)
                    moved = true;
                if (moved && (now - lastMotion).TotalSeconds > 2.5)
                {
                    WaitForArrival(cmd[1] == 0x02, target, lidMoves ? targetLid : -1);
                    return 0;
                }
            }

            double t = (now - start).TotalSeconds;
            if (!moved && t > 8 || t > 30)
                throw new Exception(Language.T("Device does not respond to the command"));
        }
    }
}
