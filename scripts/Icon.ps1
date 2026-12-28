# Draws the app icon src\Display.ico. Own drawing, no template. Only needed when the icon should change.
Add-Type -AssemblyName System.Drawing
$images = foreach ($n in 16, 20, 24, 32, 40, 48, 64, 128, 256) {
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
    [pscustomobject]@{ Size = $n; Data = $m.ToArray() }
}

$output = [IO.MemoryStream]::new()
$w = [IO.BinaryWriter]::new($output)
foreach ($x in 0, 1, $images.Count) { $w.Write([uint16]$x) }
$offset = 6 + 16 * $images.Count
foreach ($x in $images) {
    $k = [byte]($x.Size % 256)
    $w.Write($k); $w.Write($k); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$x.Data.Length); $w.Write([uint32]$offset)
    $offset += $x.Data.Length
}
foreach ($x in $images) { $w.Write([byte[]]$x.Data) }
[IO.File]::WriteAllBytes("$(Split-Path $PSScriptRoot)\src\Display.ico", $output.ToArray())
'src\Display.ico drawn'
