# Erzeugt alle Bilder in docs\bilder neu: Fenster aus der App (erfundene Beispieldaten) auf farbigem Grund, Symbol und Titelbild.
# vorschau.png ist das Vorschaubild für Links, hochzuladen in den Repository-Einstellungen unter „Social preview“.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$wurzel = Split-Path $PSScriptRoot
$bilder = $ziel = "$wurzel\docs\bilder"
$temp = Join-Path ([IO.Path]::GetTempPath()) "display-bilder-$PID"

$prozesse = foreach ($s in 'de', 'en') { Start-Process "$wurzel\Display.exe" -ArgumentList '--vorschau', "`"$temp\$s`"", $s -PassThru }
foreach ($p in $prozesse) { if (-not $p.WaitForExit(45000)) { Stop-Process -Id $p.Id -Force; throw 'Die Vorschau antwortet nicht.' } }

# Das größte Bild steht im Symbol als Letztes.
$ico = [IO.File]::ReadAllBytes("$wurzel\src\Display.ico")
$e = 6 + 16 * ([BitConverter]::ToUInt16($ico, 4) - 1)
$png = [byte[]]::new([BitConverter]::ToInt32($ico, $e + 8))
[Array]::Copy($ico, [BitConverter]::ToInt32($ico, $e + 12), $png, 0, $png.Length)
[IO.File]::WriteAllBytes("$ziel\symbol.png", $png)

function Farbe($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }

function Neue-Flaeche($breite, $hoehe) {
    $script:b = [Drawing.Bitmap]::new($breite, $hoehe)
    $script:g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.TextRenderingHint = 'AntiAliasGridFit'
}

# Verlauf mit hellem Schein oben rechts, auf Wunsch mit runden Ecken. Alles Weitere bleibt innerhalb dieser Form.
function Male-Grund($farben, $rundung) {
    $w = $b.Width; $h = $b.Height
    $form = [Drawing.Drawing2D.GraphicsPath]::new()
    if ($rundung) {
        $r = $w - $rundung - 1; $u = $h - $rundung - 1
        $form.AddArc(0, 0, $rundung, $rundung, 180, 90); $form.AddArc($r, 0, $rundung, $rundung, 270, 90)
        $form.AddArc($r, $u, $rundung, $rundung, 0, 90); $form.AddArc(0, $u, $rundung, $rundung, 90, 90)
        $form.CloseFigure()
    } else { $form.AddRectangle([Drawing.Rectangle]::new(0, 0, $w, $h)) }
    $g.FillPath([Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0, 0, $w, $h), (Farbe $farben[0]), (Farbe $farben[1]), 30), $form)
    $kreis = [Drawing.Drawing2D.GraphicsPath]::new()
    $kreis.AddEllipse([Drawing.RectangleF]::new($w * 0.45, -$h * 0.7, $w * 0.8, $h * 1.5))
    $schein = [Drawing.Drawing2D.PathGradientBrush]::new($kreis)
    $c = Farbe $farben[2]
    $schein.CenterColor = [Drawing.Color]::FromArgb(150, $c)
    $schein.SurroundColors = [Drawing.Color[]]@([Drawing.Color]::FromArgb(0, $c))
    $bereich = [Drawing.Region]::new($form); $bereich.Intersect($kreis)
    $g.FillRegion($schein, $bereich)
}

function Speichere-Bild($datei) {
    $g.Dispose()
    $b.Save("$ziel\$datei", [Drawing.Imaging.ImageFormat]::Png)
    $b.Dispose()
}

$dunkel = '#0B1430', '#2348B5', '#5B8CFF'
$hell = '#EAF0FF', '#A9C2FF', '#FFFFFF'

# Ein Fenster in beiden Designs, im Winkel von 45° durch die Bildmitte geteilt: oben links hell, unten rechts dunkel
function Teile-Fenster($seite, $datei) {
    $oben = [Drawing.Image]::FromFile("$roh\$seite-hell.png")
    $unten = [Drawing.Image]::FromFile("$roh\$seite-dunkel.png")
    $w = $oben.Width; $h = $oben.Height; $m = $w + $h
    # Doppelt so groß und ohne Überlappung zeichnen, das Verkleinern glättet die Schnittkante
    $gross = [Drawing.Bitmap]::new(2 * $w, 2 * $h)
    $gg = [Drawing.Graphics]::FromImage($gross)
    $gg.CompositingMode = 'SourceCopy'; $gg.InterpolationMode = 'NearestNeighbor'; $gg.PixelOffsetMode = 'Half'
    $flaeche = [Drawing.Rectangle]::new(0, 0, 2 * $w, 2 * $h)
    $gg.DrawImage($oben, $flaeche)
    $form = [Drawing.Drawing2D.GraphicsPath]::new()
    $form.AddPolygon([Drawing.PointF[]]@([Drawing.PointF]::new($m, 0), [Drawing.PointF]::new(2 * $m, 0), [Drawing.PointF]::new(2 * $m, 2 * $m), [Drawing.PointF]::new(0, 2 * $m), [Drawing.PointF]::new(0, $m)))
    $gg.SetClip($form)
    $gg.DrawImage($unten, $flaeche)
    $gg.Dispose(); $oben.Dispose(); $unten.Dispose()
    Neue-Flaeche $w $h
    $g.InterpolationMode = 'HighQualityBilinear'
    $g.DrawImage($gross, 0, 0, $w, $h)
    $gross.Dispose()
    Speichere-Bild $datei
}

# Seiten auf farbigem Grund, das Fenster läuft unten aus dem Bild
function Male-Seiten {
  Teile-Fenster 'steuerung' 'fenster.png'
  Teile-Fenster 'schnellfenster' 'schnellfenster.png'
  foreach ($thema in 'dunkel', 'hell') {
    $farben = if ($thema -eq 'dunkel') { $dunkel } else { $hell }
    foreach ($seite in 'favoriten', 'tasten', 'schutz') {
        $bild = [Drawing.Image]::FromFile("$roh\$seite-$thema.png")
        Neue-Flaeche 1400 900
        Male-Grund $farben 56
        $sicht = [Drawing.Rectangle]::new(0, 0, $bild.Width, 938)
        $g.DrawImage($bild, [Drawing.Rectangle]::new(70, 58, 1260, 842), $sicht, [Drawing.GraphicsUnit]::Pixel)
        $bild.Dispose()
        Speichere-Bild "$seite-$thema.png"
    }
    Neue-Flaeche 1400 900
    Male-Grund $farben 56
    $bild = [Drawing.Image]::FromFile("$ziel\schnellfenster.png")
    $hoch = 860; $breit = [int]($hoch * $bild.Width / $bild.Height)
    $g.DrawImage($bild, [int]((1400 - $breit) / 2), 20, $breit, $hoch)
    $bild.Dispose()
    Speichere-Bild "schnellfenster-$thema.png"
  }
}

# $rand: So viel bleibt am Bildrand frei. GitHub schneidet das Vorschaubild je nach Ort zu und empfiehlt 80 Pixel.
function Titelbild($datei, $breite, $hoehe, $rundung, $rand) {
    Neue-Flaeche $breite $hoehe
    Male-Grund $dunkel $rundung
    $s = $hoehe / 640
    $haupt = [Drawing.Image]::FromFile("$ziel\fenster.png")
    $schnell = [Drawing.Image]::FromFile("$ziel\schnellfenster.png")
    $hb = $(if ($rand) { 600 } else { 700 }) * $s; $hh = $hb * $haupt.Height / $haupt.Width
    $sb = $(if ($rand) { 230 } else { 264 }) * $s; $sh = $sb * $schnell.Height / $schnell.Width
    $x = $breite - $hb - $(if ($rand) { $rand + 12 } else { 40 }) * $s
    $g.DrawImage($haupt, [Drawing.RectangleF]::new($x, ($hoehe - $hh) / 2 - 14 * $s, $hb, $hh))
    $g.DrawImage($schnell, [Drawing.RectangleF]::new($breite - $sb - $(if ($rand) { $rand } else { 14 }) * $s, $hoehe - $sh - $(if ($rand) { $rand } else { 16 }) * $s, $sb, $sh))

    $symbol = [Drawing.Image]::FromFile("$bilder\symbol.png")
    $l = $(if ($rand) { $rand } else { 64 }) * $s
    $g.DrawImage($symbol, [Drawing.RectangleF]::new($l, 112 * $s, 104 * $s, 104 * $s))
    $gross = [Drawing.Font]::new('Segoe UI Semibold', 58 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $klein = [Drawing.Font]::new('Segoe UI', 25 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $art = [Drawing.StringFormat]::GenericTypographic
    $y = 244 * $s
    foreach ($z in 'Motorized', 'Laptop Display', 'Control') { $g.DrawString($z, $gross, [Drawing.Brushes]::White, $l, $y, $art); $y += 66 * $s }
    $y += 22 * $s
    foreach ($z in 'ThinkBook Plus Gen 7 Auto Twist', 'Windows 11') { $g.DrawString($z, $klein, [Drawing.SolidBrush]::new((Farbe '#C5D4FA')), $l, $y, $art); $y += 35 * $s }
    $haupt.Dispose(); $schnell.Dispose(); $symbol.Dispose()
    Speichere-Bild $datei
}

# Funktionen für die Startseiten. Einzelne Bilder statt einer Tabelle, weil GitHub Tabellen immer mit Rändern zeichnet.
$funktionen = @{
    de = @(
        @('drehen', 'Drehen und Klappen', 'mit Live-Anzeige', 'der Winkel'), @('schnellfenster', 'Schnellfenster', 'direkt an', 'der Taskleiste'),
        @('favoriten', 'Favoriten', 'für bis zu', 'sechs Stellungen'), @('tasten', 'Tastenkürzel', 'frei belegbar,', 'überall in Windows'),
        @('modi', 'Modi', 'Laptop, Tablet', 'und Share'), @('schutz', 'Schutz', 'Winkelgrenzen', 'und Motorsperre'),
        @('anpassen', 'Anpassbar', 'Mitte, Drehschritt,', 'Aufklappwinkel'), @('design', 'Design', 'hell, dunkel oder', 'hoher Kontrast'))
    en = @(
        @('drehen', 'Rotate and tilt', 'with live', 'angles'), @('schnellfenster', 'Quick panel', 'right at', 'the taskbar'),
        @('favoriten', 'Favorites', 'for up to', 'six positions'), @('tasten', 'Global hotkeys', 'freely', 'assignable'),
        @('modi', 'Modes', 'laptop, tablet', 'and share'), @('schutz', 'Protection', 'angle limits', 'and motor lock'),
        @('anpassen', 'Adjustable', 'center, rotation step,', 'opening angle'), @('design', 'Themes', 'light, dark or', 'high contrast'))
}
foreach ($sprache in $funktionen.Keys) {
    $ordner = "$ziel\funktionen\$sprache"
    New-Item -ItemType Directory $ordner -Force | Out-Null
    foreach ($f in $funktionen[$sprache]) {
        $icon = [IO.File]::ReadAllText("$ziel\icons\$($f[0]).svg").Trim().Replace('<svg ', '<svg x="78" y="10" width="48" height="48" ')
        foreach ($t in @('hell', '#1f2328', '#59636e'), @('dunkel', '#f0f6fc', '#9198a1')) {
            $svg = "<svg xmlns=`"http://www.w3.org/2000/svg`" viewBox=`"0 0 204 142`" font-family=`"Segoe UI, -apple-system, system-ui, sans-serif`" text-anchor=`"middle`">$icon<text x=`"102`" y=`"84`" font-size=`"16`" font-weight=`"600`" fill=`"$($t[1])`">$($f[1])</text><g font-size=`"14`" fill=`"$($t[2])`"><text x=`"102`" y=`"106`">$($f[2])</text><text x=`"102`" y=`"125`">$($f[3])</text></g></svg>`n"
            [IO.File]::WriteAllText("$ordner\$($f[0])-$($t[0]).svg", $svg, [Text.UTF8Encoding]::new($false))
        }
    }
}
# Deutsche Bilder liegen direkt in docs\bilder, englische in docs\bilder\en
foreach ($s in 'de', 'en') {
    $roh = "$temp\$s"
    $ziel = if ($s -eq 'de') { $bilder } else { "$bilder\$s" }
    New-Item -ItemType Directory $ziel -Force | Out-Null
    Male-Seiten
    Titelbild 'titel.png' 1920 960 72 0
    if ($s -eq 'de') { Titelbild 'vorschau.png' 1280 640 0 80 }
    Remove-Item "$ziel\schnellfenster.png"
}
Remove-Item $temp -Recurse -Force
'Bilder erneuert'
