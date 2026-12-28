# Creates all images in docs\images: windows of the app (invented sample data) on a colored background, icon and hero image.
# social-preview.png is the preview image for links, to be uploaded in the repository settings under "Social preview".
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot
$images = $target = "$root\docs\images"
$temp = Join-Path ([IO.Path]::GetTempPath()) "display-images-$PID"

$processes = foreach ($s in 'de', 'en') { Start-Process "$root\Display.exe" -ArgumentList '--preview', "`"$temp\$s`"", $s -PassThru }
foreach ($p in $processes) { if (-not $p.WaitForExit(45000)) { Stop-Process -Id $p.Id -Force; throw 'The preview does not respond.' } }

# The largest image comes last in the icon.
$ico = [IO.File]::ReadAllBytes("$root\src\Display.ico")
$e = 6 + 16 * ([BitConverter]::ToUInt16($ico, 4) - 1)
$png = [byte[]]::new([BitConverter]::ToInt32($ico, $e + 8))
[Array]::Copy($ico, [BitConverter]::ToInt32($ico, $e + 12), $png, 0, $png.Length)
[IO.File]::WriteAllBytes("$target\app-icon.png", $png)

function Get-Color($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }

function New-Canvas($width, $height) {
    $script:b = [Drawing.Bitmap]::new($width, $height)
    $script:g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.TextRenderingHint = 'AntiAliasGridFit'
}

# Gradient with a bright glow at the top right, optionally with round corners. Everything stays inside this shape.
function Draw-Background($colors, $radius) {
    $w = $b.Width; $h = $b.Height
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    if ($radius) {
        $r = $w - $radius - 1; $u = $h - $radius - 1
        $shape.AddArc(0, 0, $radius, $radius, 180, 90); $shape.AddArc($r, 0, $radius, $radius, 270, 90)
        $shape.AddArc($r, $u, $radius, $radius, 0, 90); $shape.AddArc(0, $u, $radius, $radius, 90, 90)
        $shape.CloseFigure()
    } else { $shape.AddRectangle([Drawing.Rectangle]::new(0, 0, $w, $h)) }
    $g.FillPath([Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0, 0, $w, $h), (Get-Color $colors[0]), (Get-Color $colors[1]), 30), $shape)
    $circle = [Drawing.Drawing2D.GraphicsPath]::new()
    $circle.AddEllipse([Drawing.RectangleF]::new($w * 0.45, -$h * 0.7, $w * 0.8, $h * 1.5))
    $glow = [Drawing.Drawing2D.PathGradientBrush]::new($circle)
    $c = Get-Color $colors[2]
    $glow.CenterColor = [Drawing.Color]::FromArgb(150, $c)
    $glow.SurroundColors = [Drawing.Color[]]@([Drawing.Color]::FromArgb(0, $c))
    $region = [Drawing.Region]::new($shape); $region.Intersect($circle)
    $g.FillRegion($glow, $region)
}

function Save-Image($file) {
    $g.Dispose()
    $b.Save("$target\$file", [Drawing.Imaging.ImageFormat]::Png)
    $b.Dispose()
}

$dark = '#0B1430', '#2348B5', '#5B8CFF'
$light = '#EAF0FF', '#A9C2FF', '#FFFFFF'

# One window in both themes, split at 45° through the center of the image: light at the top left, dark at the bottom right
function Join-Themes($page, $file) {
    $top = [Drawing.Image]::FromFile("$raw\$page-light.png")
    $bottom = [Drawing.Image]::FromFile("$raw\$page-dark.png")
    $w = $top.Width; $h = $top.Height; $m = $w + $h
    # Draw at twice the size without overlap, scaling down smooths the cut
    $big = [Drawing.Bitmap]::new(2 * $w, 2 * $h)
    $gg = [Drawing.Graphics]::FromImage($big)
    $gg.CompositingMode = 'SourceCopy'; $gg.InterpolationMode = 'NearestNeighbor'; $gg.PixelOffsetMode = 'Half'
    $area = [Drawing.Rectangle]::new(0, 0, 2 * $w, 2 * $h)
    $gg.DrawImage($top, $area)
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddPolygon([Drawing.PointF[]]@([Drawing.PointF]::new($m, 0), [Drawing.PointF]::new(2 * $m, 0), [Drawing.PointF]::new(2 * $m, 2 * $m), [Drawing.PointF]::new(0, 2 * $m), [Drawing.PointF]::new(0, $m)))
    $gg.SetClip($shape)
    $gg.DrawImage($bottom, $area)
    $gg.Dispose(); $top.Dispose(); $bottom.Dispose()
    New-Canvas $w $h
    $g.InterpolationMode = 'HighQualityBilinear'
    $g.DrawImage($big, 0, 0, $w, $h)
    $big.Dispose()
    Save-Image $file
}

# Pages on a colored background, the window runs out of the image at the bottom
function Draw-Pages {
  Join-Themes 'control' 'window.png'
  Join-Themes 'quickpanel' 'quick-panel.png'
  foreach ($theme in 'dark', 'light') {
    $colors = if ($theme -eq 'dark') { $dark } else { $light }
    foreach ($page in 'favorites', 'hotkeys', 'protection') {
        $image = [Drawing.Image]::FromFile("$raw\$page-$theme.png")
        New-Canvas 1400 900
        Draw-Background $colors 56
        $view = [Drawing.Rectangle]::new(0, 0, $image.Width, 938)
        $g.DrawImage($image, [Drawing.Rectangle]::new(70, 58, 1260, 842), $view, [Drawing.GraphicsUnit]::Pixel)
        $image.Dispose()
        Save-Image "$page-$theme.png"
    }
    New-Canvas 1400 900
    Draw-Background $colors 56
    $image = [Drawing.Image]::FromFile("$target\quick-panel.png")
    $tall = 860; $wide = [int]($tall * $image.Width / $image.Height)
    $g.DrawImage($image, [int]((1400 - $wide) / 2), 20, $wide, $tall)
    $image.Dispose()
    Save-Image "quick-panel-$theme.png"
  }
}

# $margin: free space at the edge of the image. GitHub crops the preview image in some places and recommends 80 pixels.
function Draw-Hero($file, $width, $height, $radius, $margin) {
    New-Canvas $width $height
    Draw-Background $dark $radius
    $s = $height / 640
    $main = [Drawing.Image]::FromFile("$target\window.png")
    $quick = [Drawing.Image]::FromFile("$target\quick-panel.png")
    $hb = $(if ($margin) { 600 } else { 700 }) * $s; $hh = $hb * $main.Height / $main.Width
    $sb = $(if ($margin) { 230 } else { 264 }) * $s; $sh = $sb * $quick.Height / $quick.Width
    $x = $width - $hb - $(if ($margin) { $margin + 12 } else { 40 }) * $s
    $g.DrawImage($main, [Drawing.RectangleF]::new($x, ($height - $hh) / 2 - 14 * $s, $hb, $hh))
    $g.DrawImage($quick, [Drawing.RectangleF]::new($width - $sb - $(if ($margin) { $margin } else { 14 }) * $s, $height - $sh - $(if ($margin) { $margin } else { 16 }) * $s, $sb, $sh))

    $icon = [Drawing.Image]::FromFile("$images\app-icon.png")
    $l = $(if ($margin) { $margin } else { 64 }) * $s
    $g.DrawImage($icon, [Drawing.RectangleF]::new($l, 112 * $s, 104 * $s, 104 * $s))
    $big = [Drawing.Font]::new('Segoe UI Semibold', 58 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $small = [Drawing.Font]::new('Segoe UI', 25 * $s, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
    $format = [Drawing.StringFormat]::GenericTypographic
    $y = 244 * $s
    foreach ($z in 'Motorized', 'Laptop Display', 'Control') { $g.DrawString($z, $big, [Drawing.Brushes]::White, $l, $y, $format); $y += 66 * $s }
    $y += 22 * $s
    foreach ($z in 'ThinkBook Plus Gen 7 Auto Twist', 'Windows 11') { $g.DrawString($z, $small, [Drawing.SolidBrush]::new((Get-Color '#C5D4FA')), $l, $y, $format); $y += 35 * $s }
    $main.Dispose(); $quick.Dispose(); $icon.Dispose()
    Save-Image $file
}

# Features for the start pages. Single images instead of a table, because GitHub always draws tables with borders.
$features = @{
    de = @(
        @('rotate', 'Drehen und Klappen', 'mit Live-Anzeige', 'der Winkel'), @('quick-panel', 'Schnellfenster', 'direkt an', 'der Taskleiste'),
        @('favorites', 'Favoriten', 'für bis zu', 'sechs Stellungen'), @('hotkeys', 'Tastenkürzel', 'frei belegbar,', 'überall in Windows'),
        @('modes', 'Modi', 'Laptop, Tablet', 'und Share'), @('protection', 'Schutz', 'Winkelgrenzen', 'und Motorsperre'),
        @('adjust', 'Anpassbar', 'Mitte, Drehschritt,', 'Aufklappwinkel'), @('design', 'Design', 'hell, dunkel oder', 'hoher Kontrast'))
    en = @(
        @('rotate', 'Rotate and tilt', 'with live', 'angles'), @('quick-panel', 'Quick panel', 'right at', 'the taskbar'),
        @('favorites', 'Favorites', 'for up to', 'six positions'), @('hotkeys', 'Global hotkeys', 'freely', 'assignable'),
        @('modes', 'Modes', 'laptop, tablet', 'and share'), @('protection', 'Protection', 'angle limits', 'and motor lock'),
        @('adjust', 'Adjustable', 'center, rotation step,', 'opening angle'), @('design', 'Themes', 'light, dark or', 'high contrast'))
}
foreach ($language in $features.Keys) {
    $folder = "$target\$language\features"
    New-Item -ItemType Directory $folder -Force | Out-Null
    foreach ($f in $features[$language]) {
        $icon = [IO.File]::ReadAllText("$target\icons\$($f[0]).svg").Trim().Replace('<svg ', '<svg x="78" y="10" width="48" height="48" ')
        foreach ($t in @('light', '#1f2328', '#59636e'), @('dark', '#f0f6fc', '#9198a1')) {
            $svg = "<svg xmlns=`"http://www.w3.org/2000/svg`" viewBox=`"0 0 204 142`" font-family=`"Segoe UI, -apple-system, system-ui, sans-serif`" text-anchor=`"middle`">$icon<text x=`"102`" y=`"84`" font-size=`"16`" font-weight=`"600`" fill=`"$($t[1])`">$($f[1])</text><g font-size=`"14`" fill=`"$($t[2])`"><text x=`"102`" y=`"106`">$($f[2])</text><text x=`"102`" y=`"125`">$($f[3])</text></g></svg>`n"
            [IO.File]::WriteAllText("$folder\$($f[0])-$($t[0]).svg", $svg, [Text.UTF8Encoding]::new($false))
        }
    }
}

# Windows in each language
foreach ($s in 'de', 'en') {
    $raw = "$temp\$s"
    $target = "$images\$s"
    Draw-Pages
    Draw-Hero 'hero.png' 1920 960 72 0
    if ($s -eq 'en') { Draw-Hero '..\social-preview.png' 1280 640 0 80 }
    Remove-Item "$target\quick-panel.png"
}
Remove-Item $temp -Recurse -Force
'Images updated'
