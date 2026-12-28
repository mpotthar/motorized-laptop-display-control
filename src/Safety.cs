// Safety rules. Every movement goes through Safety.Command.
using System;

// Applies to the app, hotkeys and shortcuts. Lenovo's voice commands and Plus Center bypass it.
static class Safety
{
    // Opened further, the display lies flat on the device, as in tablet mode, and hits it when rotating. Only "laptop" raises it first.
    const int FlatFrom = 145;

    // Polling after a movement: interval in milliseconds, number of polls until "stopped" and until giving up after 25 seconds
    public const int PollMs = 250;
    const int StoppedAfter = 12, GiveUpAfter = 100;

    // Device angle that is the center for the user
    public static int Center
    {
        get { return Settings.GetInt("centerOffset"); }
    }

    // Limits as device angles. Neither the device angle nor the angle from the user's center may exceed the maximum.
    public static int Left
    {
        get { return Settings.GetInt("maxLeft") + Math.Min(0, Center); }
    }

    public static int Right
    {
        get { return -Settings.GetInt("maxRight") + Math.Max(0, Center); }
    }

    // With a lid angle: explicitly holds the lid at y. Without it (y < 0) this is Lenovo's format "leave the lid as it is", which the controller sometimes refuses with error 2/2.
    public static byte[] RotateCommand(int target, int y)
    {
        var p = BitConverter.GetBytes(0x80008002u | ((uint)(target & 0x3FF) << 4) | (y < 0 ? 3u << 16 : 2u << 16 | (uint)(y & 0x3FF) << 20));
        return new byte[]
        {
            0x56,
            0x02,
            p[0],
            p[1],
            p[2],
            p[3]
        };
    }

    public static byte[] Command(string action, int x, int y, out int target, out int targetLid, out string info)
    {
        Settings.Reload();
        if (Settings.On("locked"))
            throw new Exception(Controller.LockedText);
        int left = Left, right = Right, step = Settings.GetInt("step"), value;
        bool rotate = false, lid = false;
        byte c = 0;
        target = x;
        targetLid = y;
        switch (action)
        {
            case "left":
                if (x >= left)
                    throw new Exception(Language.T("Left limit reached"));
                target = Math.Min(left, x + step);
                rotate = true;
                break;
            case "right":
                if (x <= right)
                    throw new Exception(Language.T("Right limit reached"));
                target = Math.Max(right, x - step);
                rotate = true;
                break;
            case "center":
                target = Math.Max(right, Math.Min(left, Center));
                rotate = true;
                break;
            case "behind": // exactly 180 degrees, only for tablet and share
                if (Settings.GetInt("maxLeft") < Motor.MaxLeft)
                    throw new Exception(Language.T("Left limit is below 180°"));
                target = Motor.MaxLeft;
                rotate = true;
                break;
            case "open":
                c = 0x52;
                break;
            case "close":
                c = 0x53;
                break;
            case "laptop":
                c = 0x54;
                break;
            case "share":
                c = 0x55;
                break;
            case "tablet":
                c = 0x60;
                break;
            default:
                if (action.StartsWith("lid:") && int.TryParse(action.Substring(4), out value))
                {
                    if (y < 70)
                        throw new Exception(Language.T("Lid only open {0}°", y));
                    targetLid = Math.Max(90, Math.Min(Favorite.MaxLid, value));
                    rotate = lid = true;
                    break;
                }

                if (action.StartsWith("fav:"))
                {
                    var f = Favorite.Read(action.Substring(4));
                    if (f == null)
                        throw new Exception(Language.T("Favorite not found"));
                    if (f.X > left || f.X < right || f.Y < Settings.GetInt("minLid") || f.Y > Favorite.MaxLid)
                        throw new Exception(Language.T("“{0}” is outside the limits", f.Name));
                    target = f.X;
                    targetLid = f.Y;
                    rotate = true;
                    break;
                }

                if (!action.StartsWith("angle:") || !int.TryParse(action.Substring(6), out value))
                    throw new Exception(Language.T("Unknown action: {0}", action));
                target = Math.Max(right, Math.Min(left, value));
                rotate = true;
                break;
        }

        if (rotate && !lid && y < Settings.GetInt("minLid"))
            throw new Exception(Language.T("Lid only open {0}°, rotation starts at {1}°", y, Settings.GetInt("minLid")));
        // Share and tablet rotate the display as well. Only someone already in tablet mode may choose it again.
        bool turns = rotate && !lid && Math.Abs(target - x) > 1 || action == "share" || action == "tablet" && Math.Abs(x - Motor.MaxLeft) > 5;
        if (turns && y >= FlatFrom)
            throw new Exception(Language.T("Lid too far open ({0}°). Choose “Laptop” first", y));
        if ((action == "share" || action == "tablet") && Settings.GetInt("maxLeft") < 180)
            throw new Exception(Language.T("Left limit is below 180°"));
        if (action == "close" && Settings.On("closeFromCenter") && Math.Abs(x) > 5)
            throw new Exception(Language.T("Closing only from the center"));
        byte[] cmd;
        if (rotate)
            cmd = RotateCommand(target, targetLid);
        else
            cmd = new byte[]
            {
                0x56,
                0x04,
                c,
                0
            };
        info = action + ": rotation " + x + ", lid " + y + (rotate ? ", target " + target + (targetLid != y ? "/lid " + targetLid : "") : "") + ", command " + BitConverter.ToString(cmd);
        // 1 degree is measurement noise, the motor does not start for that.
        return rotate && Math.Abs(target - x) <= 1 && Math.Abs(targetLid - y) <= 1 ? null : cmd;
    }

    // Sequence of a command. runSingle runs one step and returns the response code, 5 = not executed. The alternative way runs only if it is turned on.
    public static void Sequence(string action, Func<string, int> runSingle, Func<int> angle, Func<int> lid)
    {
        int openAngle = Settings.GetInt("openAngle"); // Lenovo's opening movement ends at about 110 degrees
        if (action == "open" && openAngle != 110 && lid() >= 70)
        {
            runSingle("lid:" + openAngle);
            return;
        }

        int code = runSingle(action);
        bool fallback = Settings.On("alternativeWay");
        if (action == "laptop" && (fallback || code != 5))
        {
            // Laptop mode ends at 0 degrees on the device. With a custom center the last bit is still missing.
            if (Math.Abs(angle() - Center) > (Center != 0 ? 1 : 4))
                runSingle("center");
            return;
        }

        if (code != 5)
        {
            if (action == "open" && openAngle != 110)
                runSingle("lid:" + openAngle);
            return;
        }

        bool isMode = action == "share" || action == "tablet";
        if (!fallback || !isMode)
            throw new Exception(isMode ? Language.T("{0} not possible right now (code 5). Turn on the alternative way in the settings", Hotkeys.Title(action)) : Language.T("{0} not possible right now (code 5)", Hotkeys.Title(action)));
        runSingle("behind");
        if (action == "tablet" && runSingle("tablet") == 5)
            throw new Exception(Language.T("Rotated. Now fold it down by hand"));
    }

    // The device reports an error per axis: 1 means stopped on the way, 2 means not accepted at all.
    // If the display moved before the error, something was definitely in the way.
    public static bool IsBlockage(int fx, int fy, int x0, int y0, int x, int y)
    {
        return fx == 1 || fy == 1 || Math.Abs(x - x0) > 2 || Math.Abs(y - y0) > 2;
    }

    public static Exception DeviceError(int fx, int fy, int x0, int y0, int x, int y, int target, int targetLid)
    {
        if (IsBlockage(fx, fy, x0, y0, x, y))
            return Blockage(x, target, y, targetLid);
        return new Exception(Language.T("Movement refused by the device (error {0}/{1})", fx, fy));
    }

    // Checks the reported position after a rotation. false means: poll again.
    public static bool AtTarget(int poll, bool moving, int x, int target, int y, int targetLid)
    {
        if (Math.Abs(x - target) <= 4 && (targetLid < 0 || Math.Abs(y - targetLid) <= 4))
            return true;
        if (poll >= StoppedAfter && !moving)
            throw Blockage(x, target, y, targetLid);
        if (poll >= GiveUpAfter)
            throw new Exception(Language.T("Target not reached after 25 seconds"));
        return false;
    }

    public static Exception Blockage(int x, int target, int y, int targetLid)
    {
        string targetText = Controller.AngleText(target);
        if (targetLid >= 0)
            targetText = Language.T("{0}, lid {1}°", targetText, targetLid);
        string t = Language.T("Blocked at {0}, lid {1}° (target {2})", Controller.AngleText(x), y, targetText);
        if (Settings.On("lockOnBlockage"))
        {
            Settings.ForceLock();
            t = Language.T("{0}. Motor locked", t);
        }

        return new Exception(t);
    }
}
