# Nimmt docs\bilder\demo.png auf, mit "en" docs\bilder\en\demo.png: die App im Demo-Modus, mit erfundenen Beispieldaten und ohne Motor.
# Die Bilder kommen direkt aus dem Fenster der Demo, nicht vom Bildschirm. Das Ergebnis ist ein animiertes PNG.
# Aufgenommen wird Bildpunkt für Bildpunkt, damit die Schrift scharf bleibt. Am besten bei 175 % Skalierung.
param([ValidateSet('de', 'en')][string]$Sprache = 'de')
$ErrorActionPreference = 'Stop'
$wurzel = Split-Path $PSScriptRoot
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public struct Rand { public int L, T, R, B; }

public static class Film
{
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rand r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int art);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out Rand r, int n);

    static readonly List<Bitmap> bilder = new List<Bitmap>();
    static readonly List<int> zeiten = new List<int>();

    // Rahmen des sichtbaren Fensters in Bildpunkten
    public static Rand Rahmen(IntPtr h)
    {
        SetThreadDpiAwarenessContext((IntPtr)(-4));
        Rand r;
        DwmGetWindowAttribute(h, 9, out r, 16);
        return r;
    }

    // px, py: Stelle des Klicks (Anteil an Breite und Höhe), alter: 0 bis 1, darüber ohne Ring
    public static void Aufnehmen(IntPtr h, int zeit, double px, double py, double alter)
    {
        Rand innen = Rahmen(h), aussen;
        GetWindowRect(h, out aussen);
        int w = innen.R - innen.L, hoch = innen.B - innen.T;
        using (var voll = new Bitmap(aussen.R - aussen.L, aussen.B - aussen.T, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(voll))
            {
                IntPtr dc = g.GetHdc();
                PrintWindow(h, dc, 2);
                g.ReleaseHdc(dc);
            }

            int zb = w, zh = hoch;
            var ziel = new Bitmap(zb, zh, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(ziel))
            using (var form = new GraphicsPath())
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                int d = 32;
                form.AddArc(0, 0, d, d, 180, 90);
                form.AddArc(zb - d - 1, 0, d, d, 270, 90);
                form.AddArc(zb - d - 1, zh - d - 1, d, d, 0, 90);
                form.AddArc(0, zh - d - 1, d, d, 90, 90);
                form.CloseFigure();
                g.SetClip(form);
                g.Clear(Color.FromArgb(32, 32, 32));
                g.DrawImage(voll, new Rectangle(0, 0, zb, zh), innen.L - aussen.L, innen.T - aussen.T, w, hoch, GraphicsUnit.Pixel);
                if (alter <= 1)
                {
                    float r = (float)(16 + 30 * alter);
                    int a = (int)(230 * (1 - alter * 0.8));
                    using (var f = new SolidBrush(Color.FromArgb(a / 3, 96, 165, 250)))
                        g.FillEllipse(f, (float)(px * zb) - r, (float)(py * zh) - r, 2 * r, 2 * r);
                    using (var s = new Pen(Color.FromArgb(a, 147, 197, 253), 4f))
                        g.DrawEllipse(s, (float)(px * zb) - r, (float)(py * zh) - r, 2 * r, 2 * r);
                }
            }

            bilder.Add(ziel);
            zeiten.Add(zeit);
        }
    }

    static int[] Punkte(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var p = new int[b.Width * b.Height];
        Marshal.Copy(d.Scan0, p, 0, p.Length);
        // Das feine Rauschen im Fenstergrund ist nicht zu sehen, macht die Datei aber sehr groß.
        for (int i = 0; i < p.Length; i++)
            p[i] &= unchecked((int)0xfffcfcfc);
        Marshal.Copy(p, 0, d.Scan0, p.Length);
        b.UnlockBits(d);
        return p;
    }

    static uint Pruefsumme(byte[] a)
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

    static byte[] Zahl(int n) { return new[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n }; }

    static void Block(Stream s, string art, params byte[][] teile)
    {
        var m = new MemoryStream();
        foreach (char c in art)
            m.WriteByte((byte)c);
        foreach (var t in teile)
            m.Write(t, 0, t.Length);
        var a = m.ToArray();
        s.Write(Zahl(a.Length - 4), 0, 4);
        s.Write(a, 0, a.Length);
        s.Write(Zahl((int)Pruefsumme(a)), 0, 4);
    }

    // Jedes Bild enthält nur den Ausschnitt, der sich geändert hat. Gleiche Bilder verlängern das vorige.
    public static string Speichern(string datei, int ende)
    {
        var teile = new List<Bitmap>();
        var orte = new List<Point>();
        var dauer = new List<int>();
        int[] alt = null;
        int w = bilder[0].Width, h = bilder[0].Height;
        for (int i = 0; i < bilder.Count; i++)
        {
            int ms = i + 1 < bilder.Count ? zeiten[i + 1] - zeiten[i] : ende;
            var neu = Punkte(bilder[i]);
            int l = w, t = h, r = -1, b = -1;
            if (alt == null) { l = 0; t = 0; r = w - 1; b = h - 1; }
            else
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (neu[y * w + x] != alt[y * w + x])
                        {
                            l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
                        }
            if (r < 0) { dauer[dauer.Count - 1] += ms; continue; }
            teile.Add(bilder[i].Clone(new Rectangle(l, t, r - l + 1, b - t + 1), PixelFormat.Format32bppArgb));
            orte.Add(new Point(l, t));
            dauer.Add(ms);
            alt = neu;
        }

        int nr = 0;
        using (var s = File.Create(datei))
        {
            s.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            Block(s, "IHDR", Zahl(w), Zahl(h), new byte[] { 8, 6, 0, 0, 0 });
            Block(s, "acTL", Zahl(teile.Count), Zahl(0));
            for (int i = 0; i < teile.Count; i++)
            {
                int ms = Math.Min(60000, dauer[i]);
                Block(s, "fcTL", Zahl(nr++), Zahl(teile[i].Width), Zahl(teile[i].Height), Zahl(orte[i].X), Zahl(orte[i].Y),
                    new[] { (byte)(ms >> 8), (byte)ms, (byte)3, (byte)232, (byte)0, (byte)0 });
                var m = new MemoryStream();
                teile[i].Save(m, ImageFormat.Png);
                var p = m.ToArray();
                for (int o = 8; o < p.Length;)
                {
                    int n = p[o] << 24 | p[o + 1] << 16 | p[o + 2] << 8 | p[o + 3];
                    if (p[o + 4] == 'I' && p[o + 5] == 'D')
                    {
                        var inhalt = new byte[n];
                        Array.Copy(p, o + 8, inhalt, 0, n);
                        if (i == 0) Block(s, "IDAT", inhalt);
                        else Block(s, "fdAT", Zahl(nr++), inhalt);
                    }

                    o += n + 12;
                }
            }

            Block(s, "IEND");
        }

        return teile.Count + " Bilder, " + w + "x" + h + ", " + new FileInfo(datei).Length / 1024 + " KB";
    }
}
'@

$ini = Join-Path ([IO.Path]::GetTempPath()) "display-film-$PID.ini"
[IO.File]::WriteAllLines($ini, [string[]]@("sprache=$Sprache", "fav.1=0;110;$(if ($Sprache -eq 'en') { 'Desk' } else { 'Schreibtisch' })", "fav.2=45;120;$(if ($Sprache -eq 'en') { 'Meeting' } else { 'Besprechung' })", 'fav.3=-30;115;Sofa', 'pause=0'))
$app = Start-Process "$wurzel\Display.exe" -ArgumentList '--demo', "`"$ini`"" -PassThru
try {
    $auto = [Windows.Automation.AutomationElement]
    $fenster = $null
    for ($i = 0; $i -lt 50 -and -not $fenster; $i++) {
        Start-Sleep -Milliseconds 50
        $fenster = $auto::RootElement.FindFirst('Children', [Windows.Automation.PropertyCondition]::new($auto::ProcessIdProperty, $app.Id))
    }
    if (-not $fenster) { throw 'Das Demo-Fenster erscheint nicht.' }
    Start-Sleep -Milliseconds 1200
    $h = [IntPtr]$fenster.Current.NativeWindowHandle
    $uhr = [Diagnostics.Stopwatch]::StartNew()
    # Knopf und Zeit in Millisekunden, die danach aufgenommen wird
    foreach ($schritt in @('', 900), @('h_fav:2', 1900), @('h_fav:3', 2100), @('h_share', 3000), @('h_laptop', 3000), @('h_links', 1300)) {
        $x = 0; $y = 0; $los = $uhr.ElapsedMilliseconds
        if ($schritt[0]) {
            $knopf = $fenster.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new($auto::AutomationIdProperty, $schritt[0]))
            if (-not $knopf) { throw "Knopf $($schritt[0]) fehlt" }
            # Während sich das Display dreht, sind die Knöpfe gesperrt
            for ($i = 0; $i -lt 60 -and -not $knopf.Current.IsEnabled; $i++) { [Film]::Aufnehmen($h, [int]$uhr.ElapsedMilliseconds, 0, 0, 2) }
            $los = $uhr.ElapsedMilliseconds
            $r = [Film]::Rahmen($h); $k = $knopf.Current.BoundingRectangle
            $x = ($k.X + $k.Width / 2 - $r.L) / ($r.R - $r.L); $y = ($k.Y + $k.Height / 2 - $r.T) / ($r.B - $r.T)
            $knopf.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        }
        while (($t = $uhr.ElapsedMilliseconds - $los) -lt $schritt[1]) {
            [Film]::Aufnehmen($h, [int]$uhr.ElapsedMilliseconds, $x, $y, $(if ($schritt[0]) { $t / 500 } else { 2 }))
            Start-Sleep -Milliseconds 5
        }
    }
    [Film]::Speichern("$wurzel\docs\bilder\$(if ($Sprache -eq 'en') { 'en\' })demo.png", 1500)
} finally {
    if (-not $app.HasExited) { Stop-Process -Id $app.Id -Force }
    Remove-Item $ini -ErrorAction Ignore
}
