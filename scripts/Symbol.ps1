# Zeichnet das App-Symbol src\Display.ico neu. Eigene Zeichnung, keine Vorlage. Nur nötig, wenn sich das Symbol ändern soll.
Add-Type -AssemblyName System.Drawing
$bilder = foreach ($n in 16, 20, 24, 32, 40, 48, 64, 128, 256) {
    $b = [Drawing.Bitmap]::new($n, $n)
    $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.ScaleTransform($n / 32, $n / 32)
    $p = [Drawing.Drawing2D.GraphicsPath]::new()
    $p.AddArc(0, 0, 14, 14, 180, 90); $p.AddArc(18, 0, 14, 14, 270, 90); $p.AddArc(18, 18, 14, 14, 0, 90); $p.AddArc(0, 18, 14, 14, 90, 90)
    $p.CloseFigure()
    $g.FillPath([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(37, 99, 235)), $p)
    $s = [Drawing.Pen]::new([Drawing.Color]::White, 2.6)
    $s.StartCap = $s.EndCap = 'Round'
    $s.LineJoin = 'Round'
    $g.DrawRectangle($s, 7, 7, 18, 11)
    $g.DrawArc($s, 7, 14, 18, 11, 25, 130)
    $m = [IO.MemoryStream]::new()
    $b.Save($m, [Drawing.Imaging.ImageFormat]::Png)
    [pscustomobject]@{ Kante = $n; Daten = $m.ToArray() }
}

$aus = [IO.MemoryStream]::new()
$w = [IO.BinaryWriter]::new($aus)
foreach ($x in 0, 1, $bilder.Count) { $w.Write([uint16]$x) }
$ort = 6 + 16 * $bilder.Count
foreach ($x in $bilder) {
    $k = [byte]($x.Kante % 256)
    $w.Write($k); $w.Write($k); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$x.Daten.Length); $w.Write([uint32]$ort)
    $ort += $x.Daten.Length
}
foreach ($x in $bilder) { $w.Write([byte[]]$x.Daten) }
[IO.File]::WriteAllBytes("$(Split-Path $PSScriptRoot)\src\Display.ico", $aus.ToArray())
'src\Display.ico gezeichnet'
