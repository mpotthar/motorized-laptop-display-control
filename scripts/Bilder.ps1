# Erzeugt alle Bilder in docs\bilder neu: Fenster aus der App (erfundene Beispieldaten), Symbol und Titelbilder.
# vorschau.png ist das Vorschaubild für Links, hochzuladen in den Repository-Einstellungen unter „Social preview“.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$wurzel = Split-Path $PSScriptRoot
$ziel = "$wurzel\docs\bilder"
$roh = Join-Path ([IO.Path]::GetTempPath()) "display-bilder-$PID"

$p = Start-Process "$wurzel\Display.exe" -ArgumentList '--vorschau', "`"$roh`"" -PassThru
if (-not $p.WaitForExit(45000)) { Stop-Process -Id $p.Id -Force; throw 'Die Vorschau antwortet nicht.' }
foreach ($seite in 'steuerung', 'favoriten', 'tasten', 'schutz', 'schnellfenster') {
    foreach ($thema in 'dunkel', 'hell') { Copy-Item "$roh\$seite-$thema.png" $ziel -Force }
}

# Das größte Bild steht im Symbol als Letztes.
$ico = [IO.File]::ReadAllBytes("$wurzel\src\Display.ico")
$e = 6 + 16 * ([BitConverter]::ToUInt16($ico, 4) - 1)
$png = [byte[]]::new([BitConverter]::ToInt32($ico, $e + 8))
[Array]::Copy($ico, [BitConverter]::ToInt32($ico, $e + 12), $png, 0, $png.Length)
[IO.File]::WriteAllBytes("$ziel\symbol.png", $png)

function Farbe($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }

# $rand: So viel bleibt am Bildrand frei. GitHub schneidet das Vorschaubild je nach Ort zu und empfiehlt 80 Pixel.
function Titelbild($datei, $breite, $hoehe, $thema, $rund, $rand) {
    $f = if ($thema -eq 'dunkel') { @('#0B1220', '#1D3B8F', '#FFFFFF', '#B9C8EA') } else { @('#F4F7FF', '#BFD2FF', '#0F1B33', '#44557A') }
    $b = [Drawing.Bitmap]::new($breite, $hoehe)
    $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $flaeche = [Drawing.Rectangle]::new(0, 0, $breite, $hoehe)
    $verlauf = [Drawing.Drawing2D.LinearGradientBrush]::new($flaeche, (Farbe $f[0]), (Farbe $f[1]), 25)
    $form = [Drawing.Drawing2D.GraphicsPath]::new()
    if ($rund) {
        $d = 48; $r = $breite - $d - 1; $u = $hoehe - $d - 1
        $form.AddArc(0, 0, $d, $d, 180, 90); $form.AddArc($r, 0, $d, $d, 270, 90); $form.AddArc($r, $u, $d, $d, 0, 90); $form.AddArc(0, $u, $d, $d, 90, 90)
        $form.CloseFigure()
    } else { $form.AddRectangle($flaeche) }
    $g.FillPath($verlauf, $form)

    $s = $hoehe / 640
    $haupt = [Drawing.Image]::FromFile("$roh\steuerung-$thema.png")
    $schnell = [Drawing.Image]::FromFile("$roh\schnellfenster-$thema.png")
    $hb = $(if ($rand) { 600 } else { 690 }) * $s; $hh = $hb * $haupt.Height / $haupt.Width
    $sb = $(if ($rand) { 230 } else { 268 }) * $s; $sh = $sb * $schnell.Height / $schnell.Width
    $x = $breite - $hb - $(if ($rand) { $rand + 12 } else { 34 }) * $s
    $g.DrawImage($haupt, [Drawing.RectangleF]::new($x, ($hoehe - $hh) / 2 - 14 * $s, $hb, $hh))
    $g.DrawImage($schnell, [Drawing.RectangleF]::new($breite - $sb - $(if ($rand) { $rand } else { 16 }) * $s, $hoehe - $sh - $(if ($rand) { $rand } else { 18 }) * $s, $sb, $sh))

    $symbol = [Drawing.Image]::FromFile("$ziel\symbol.png")
    $l = $(if ($rand) { $rand } else { 64 }) * $s
    $g.DrawImage($symbol, [Drawing.RectangleF]::new($l, 118 * $s, 104 * $s, 104 * $s))
    $gross = [Drawing.Font]::new('Segoe UI Semibold', 58 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $klein = [Drawing.Font]::new('Segoe UI', 25 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $art = [Drawing.StringFormat]::GenericTypographic
    $y = 250 * $s
    foreach ($z in 'Motorized', 'Laptop Display', 'Control') { $g.DrawString($z, $gross, [Drawing.SolidBrush]::new((Farbe $f[2])), $l, $y, $art); $y += 66 * $s }
    $y += 22 * $s
    foreach ($z in 'ThinkBook Plus G7 Auto Twist', 'Windows 11') { $g.DrawString($z, $klein, [Drawing.SolidBrush]::new((Farbe $f[3])), $l, $y, $art); $y += 35 * $s }
    $haupt.Dispose(); $schnell.Dispose(); $symbol.Dispose(); $g.Dispose()
    $b.Save("$ziel\$datei", [Drawing.Imaging.ImageFormat]::Png)
    $b.Dispose()
}

Titelbild 'titel-dunkel.png' 1280 640 'dunkel' $true 0
Titelbild 'titel-hell.png' 1280 640 'hell' $true 0
Titelbild 'vorschau.png' 1280 640 'dunkel' $false 80
Remove-Item $roh -Recurse -Force
'Bilder erneuert'
