# Records docs\images\en\demo.png, with "de" docs\images\de\demo.png: the app in demo mode, with invented sample data and without the motor.
# The images come directly from the window of the demo, not from the screen. The result is an animated PNG.
# It is recorded pixel by pixel so that the text stays sharp. Works best at 175 % scaling.
param([ValidateSet('de', 'en')][string]$Language = 'en')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public struct Edges { public int L, T, R, B; }

public static class Recorder
{
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Edges r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int kind);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out Edges r, int n);

    static readonly List<Bitmap> frames = new List<Bitmap>();
    static readonly List<int> times = new List<int>();

    // Frame of the visible window in pixels
    public static Edges Frame(IntPtr h)
    {
        SetThreadDpiAwarenessContext((IntPtr)(-4));
        Edges r;
        DwmGetWindowAttribute(h, 9, out r, 16);
        return r;
    }

    // px, py: position of the click (share of width and height), age: 0 to 1, above that without a ring
    public static void Capture(IntPtr h, int time, double px, double py, double age)
    {
        Edges inner = Frame(h), outer;
        GetWindowRect(h, out outer);
        int w = inner.R - inner.L, height = inner.B - inner.T;
        using (var full = new Bitmap(outer.R - outer.L, outer.B - outer.T, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(full))
            {
                IntPtr dc = g.GetHdc();
                PrintWindow(h, dc, 2);
                g.ReleaseHdc(dc);
            }

            int zb = w, zh = height;
            var target = new Bitmap(zb, zh, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(target))
            using (var shape = new GraphicsPath())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int d = 32;
                shape.AddArc(0, 0, d, d, 180, 90);
                shape.AddArc(zb - d - 1, 0, d, d, 270, 90);
                shape.AddArc(zb - d - 1, zh - d - 1, d, d, 0, 90);
                shape.AddArc(0, zh - d - 1, d, d, 90, 90);
                shape.CloseFigure();
                g.SetClip(shape);
                g.Clear(Color.FromArgb(32, 32, 32));
                g.DrawImage(full, new Rectangle(0, 0, zb, zh), inner.L - outer.L, inner.T - outer.T, w, height, GraphicsUnit.Pixel);
                if (age <= 1)
                {
                    float r = (float)(16 + 30 * age);
                    int a = (int)(230 * (1 - age * 0.8));
                    using (var f = new SolidBrush(Color.FromArgb(a / 3, 96, 165, 250)))
                        g.FillEllipse(f, (float)(px * zb) - r, (float)(py * zh) - r, 2 * r, 2 * r);
                    using (var s = new Pen(Color.FromArgb(a, 147, 197, 253), 4f))
                        g.DrawEllipse(s, (float)(px * zb) - r, (float)(py * zh) - r, 2 * r, 2 * r);
                }
            }

            frames.Add(target);
            times.Add(time);
        }
    }

    static int[] Pixels(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var p = new int[b.Width * b.Height];
        Marshal.Copy(d.Scan0, p, 0, p.Length);
        // The fine noise in the window background is not visible but makes the file very large.
        for (int i = 0; i < p.Length; i++)
            p[i] &= unchecked((int)0xfffcfcfc);
        Marshal.Copy(p, 0, d.Scan0, p.Length);
        b.UnlockBits(d);
        return p;
    }

    static uint Checksum(byte[] a)
    {
        uint c = 0xffffffff;
        foreach (byte x in a)
        {
            c ^= x;
            for (int i = 0; i < 8; i++)
                c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1;
        }

        return ~c;
    }

    static byte[] Number(int n) { return new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n }; }

    static void Chunk(Stream s, string kind, params byte[][] parts)
    {
        var m = new MemoryStream();
        foreach (char c in kind)
            m.WriteByte((byte)c);
        foreach (var t in parts)
            m.Write(t, 0, t.Length);
        var a = m.ToArray();
        s.Write(Number(a.Length - 4), 0, 4);
        s.Write(a, 0, a.Length);
        s.Write(Number((int)Checksum(a)), 0, 4);
    }

    // Each frame contains only the part that has changed. Identical frames extend the previous one.
    public static string Save(string file, int end)
    {
        var parts = new List<Bitmap>();
        var places = new List<Point>();
        var durations = new List<int>();
        int[] old = null;
        int w = frames[0].Width, h = frames[0].Height;
        for (int i = 0; i < frames.Count; i++)
        {
            int ms = i + 1 < frames.Count ? times[i + 1] - times[i] : end;
            var current = Pixels(frames[i]);
            int l = w, t = h, r = -1, b = -1;
            if (old == null) { l = 0; t = 0; r = w - 1; b = h - 1; }
            else
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (current[y * w + x] != old[y * w + x])
                        {
                            l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
                        }
            if (r < 0) { durations[durations.Count - 1] += ms; continue; }
            parts.Add(frames[i].Clone(new Rectangle(l, t, r - l + 1, b - t + 1), PixelFormat.Format32bppArgb));
            places.Add(new Point(l, t));
            durations.Add(ms);
            old = current;
        }

        int sequence = 0;
        using (var s = File.Create(file))
        {
            s.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            Chunk(s, "IHDR", Number(w), Number(h), new byte[] { 8, 6, 0, 0, 0 });
            Chunk(s, "acTL", Number(parts.Count), Number(0));
            for (int i = 0; i < parts.Count; i++)
            {
                int ms = Math.Min(60000, durations[i]);
                Chunk(s, "fcTL", Number(sequence++), Number(parts[i].Width), Number(parts[i].Height), Number(places[i].X), Number(places[i].Y),
                    new[] { (byte)(ms >> 8), (byte)ms, (byte)3, (byte)232, (byte)0, (byte)0 });
                var m = new MemoryStream();
                parts[i].Save(m, ImageFormat.Png);
                var p = m.ToArray();
                for (int o = 8; o < p.Length;)
                {
                    int n = p[o] << 24 | p[o + 1] << 16 | p[o + 2] << 8 | p[o + 3];
                    if (p[o + 4] == 'I' && p[o + 5] == 'D')
                    {
                        var content = new byte[n];
                        Array.Copy(p, o + 8, content, 0, n);
                        if (i == 0) Chunk(s, "IDAT", content);
                        else Chunk(s, "fdAT", Number(sequence++), content);
                    }

                    o += n + 12;
                }
            }

            Chunk(s, "IEND");
        }

        return parts.Count + " frames, " + w + "x" + h + ", " + new FileInfo(file).Length / 1024 + " KB";
    }
}
'@

$ini = Join-Path ([IO.Path]::GetTempPath()) "display-film-$PID.ini"
[IO.File]::WriteAllLines($ini, [string[]]@("language=$Language", "fav.1=0;110;$(if ($Language -eq 'en') { 'Desk' } else { 'Schreibtisch' })", "fav.2=45;120;$(if ($Language -eq 'en') { 'Meeting' } else { 'Besprechung' })", 'fav.3=-30;115;Sofa', 'pause=0'))
$app = Start-Process "$root\Display.exe" -ArgumentList '--demo', "`"$ini`"" -PassThru
try {
    $auto = [Windows.Automation.AutomationElement]
    $window = $null
    for ($i = 0; $i -lt 50 -and -not $window; $i++) {
        Start-Sleep -Milliseconds 50
        $window = $auto::RootElement.FindFirst('Children', [Windows.Automation.PropertyCondition]::new($auto::ProcessIdProperty, $app.Id))
    }
    if (-not $window) { throw 'The demo window does not appear.' }
    Start-Sleep -Milliseconds 1200
    $h = [IntPtr]$window.Current.NativeWindowHandle
    $clock = [Diagnostics.Stopwatch]::StartNew()
    # Button and time in milliseconds to record afterwards
    foreach ($step in @('', 900), @('h_fav:2', 1900), @('h_fav:3', 2100), @('h_share', 3000), @('h_laptop', 3000), @('h_left', 1300)) {
        $x = 0; $y = 0; $start = $clock.ElapsedMilliseconds
        if ($step[0]) {
            $button = $window.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new($auto::AutomationIdProperty, $step[0]))
            if (-not $button) { throw "Button $($step[0]) not found" }
            # The buttons are disabled while the display rotates
            for ($i = 0; $i -lt 60 -and -not $button.Current.IsEnabled; $i++) { [Recorder]::Capture($h, [int]$clock.ElapsedMilliseconds, 0, 0, 2) }
            $start = $clock.ElapsedMilliseconds
            $r = [Recorder]::Frame($h); $k = $button.Current.BoundingRectangle
            $x = ($k.X + $k.Width / 2 - $r.L) / ($r.R - $r.L); $y = ($k.Y + $k.Height / 2 - $r.T) / ($r.B - $r.T)
            $button.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        }
        while (($t = $clock.ElapsedMilliseconds - $start) -lt $step[1]) {
            [Recorder]::Capture($h, [int]$clock.ElapsedMilliseconds, $x, $y, $(if ($step[0]) { $t / 500 } else { 2 }))
            Start-Sleep -Milliseconds 5
        }
    }
    [Recorder]::Save("$root\docs\images\$Language\demo.png", 1500)
} finally {
    if (-not $app.HasExited) { Stop-Process -Id $app.Id -Force }
    Remove-Item $ini -ErrorAction Ignore
}
