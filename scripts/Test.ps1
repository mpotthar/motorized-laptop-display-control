# Checks safety rules, sequences, settings, user interface and installation. The device is never contacted.
param([string]$Exe = "$(Split-Path $PSScriptRoot)\Display.exe")

$folder = Join-Path ([IO.Path]::GetTempPath()) "display-test-$PID"
New-Item -ItemType Directory $folder -Force | Out-Null
$script:passed = 0
$script:failed = 0

function Test-Case($name, $ok) {
    if ($ok) { $script:passed++ } else { $script:failed++; "ERROR: $name" }
}

function Start-App([string[]]$arguments) {
    Start-Process $Exe -ArgumentList $arguments -PassThru
}

function Wait-App($process, [int]$seconds = 15) {
    if (-not $process.WaitForExit($seconds * 1000)) {
        $process.Kill()
        $script:failed++
        'ERROR: The app hangs'
    }
}

# Case: "rotation lid action", "sequence action angle codes" or "setting …", followed by the expected part of the output
function Test-Rules([string[]]$ini, $cases, [string]$file) {
    $base = "$folder\$([guid]::NewGuid().ToString('N'))"
    if (-not $file) {
        $file = "$base.ini"
        [IO.File]::WriteAllLines($file, $ini)
    }
    [IO.File]::WriteAllLines("$base.txt", [string[]]@($cases | ForEach-Object { $_[0] }))
    Wait-App (Start-App '--check', "`"$file`"", "`"$base.txt`"", "`"$base.out`"")
    $output = @([IO.File]::ReadAllLines("$base.out"))
    for ($i = 0; $i -lt $cases.Count; $i++) {
        Test-Case "$($cases[$i][0]) -> $($output[$i])" ("$($output[$i])" -like "*$($cases[$i][1])*")
    }
}

# Slow parts run alongside
$preview = Start-App '--preview', "`"$folder\images`""
$previewDe = Start-App '--preview', "`"$folder\images-de`"", 'de'
$panel = Start-App '--check-ui', "`"$folder\panel.txt`""
$installation = Start-App '--install-test', "`"$folder\inst`""

# --- Safety rules and sequences
Test-Rules @('') @(
    ('0 111 left', '56-02-F2-80-F2-86'),
    ('175 111 left', 'target 180'),
    ('180 111 left', 'BLOCKED'),
    ('-90 111 right', 'BLOCKED'),
    ('0 111 center', 'nothing to do'),
    ('1 111 center', 'nothing to do'),
    ('0 111 behind', 'target 180'),
    ('0 80 left', 'BLOCKED'),
    ('30 111 close', 'BLOCKED'),
    ('0 111 close', '56-04-53-00'),
    ('0 111 tablet', '56-04-60-00'),
    ('0 111 fav:1', 'BLOCKED'),
    ('0 111 nonsense', 'BLOCKED'),
    ('sequence tablet 0 5', 'MESSAGE'),
    ('sequence share 0 0', 'share; done'),
    ('sequence open 0 0', 'open; done')
)
Test-Rules @('locked=1') @(
    ('0 111 left', 'BLOCKED'),
    ('0 111 laptop', 'BLOCKED')
)
Test-Rules @('maxLeft=45', 'maxRight=30', 'minLid=999', 'step=abc') @(
    ('40 125 left', 'target 45'),
    ('0 125 angle:-90', 'target -30'),
    ('0 125 share', 'BLOCKED'),
    ('0 125 behind', 'BLOCKED'),
    ('0 111 left', 'BLOCKED')
)
Test-Rules @('alternativeWay=1', 'openAngle=125', 'fav.1=45;120;Test') @(
    ('sequence tablet 0 5 5', 'tablet; behind; tablet; MESSAGE'),
    ('sequence share 0 5', 'share; behind; done'),
    ('sequence laptop 180 4', 'laptop; center; done'),
    ('sequence open 111 0', 'lid:125; done'),
    ('0 111 fav:1', 'target 45/lid 120'),
    ('0 111 lid:170', 'lid 135'),
    ('0 60 lid:120', 'BLOCKED')
)

# Custom center: the maximum angle applies to the device and from the custom center, the tighter one always counts.
Test-Rules @('centerOffset=-2') @(
    ('10 111 center', 'target -2'),
    ('-1 111 center', 'nothing to do'),
    ('170 111 left', 'target 178'),
    ('178 111 left', 'BLOCKED'),
    ('-80 111 right', 'target -90'),
    ('-90 111 right', 'BLOCKED'),
    ('0 111 angle:999', 'target 178'),
    ('0 111 angle:-999', 'target -90'),
    ('0 111 behind', 'target 180'),
    ('sequence laptop 0 0', 'laptop; center; done')
)
Test-Rules @('centerOffset=3', 'fav.1=-90;110;Edge') @(
    ('170 111 left', 'target 180'),
    ('-80 111 right', 'target -87'),
    ('0 111 angle:999', 'target 180'),
    ('0 111 angle:-999', 'target -87'),
    ('0 111 fav:1', 'BLOCKED')
)
Test-Rules @('centerOffset=-2', 'maxLeft=0', 'maxRight=0') @(, ('10 111 center', 'target 0'))
Test-Rules @('centerOffset=90') @(, ('50 111 angle:-999', 'target -8'))

# Device errors: a blockage locks the motor, a mere refusal does not. The first case is a real blockage while rotating to 180°.
foreach ($case in @(
        @('error 1 0 -1 90 28 90 180', 'Blocked at 28° left, lid 90° (target 180° left). Motor locked | locked=1'),
        @('error 1 0 0 110 0 110 45', 'Motor locked | locked=1'),
        @('error 0 1 0 110 0 100 0', 'Motor locked | locked=1'),
        @('error 2 2 0 110 12 110 45', 'Motor locked | locked=1'),
        @('error 2 2 0 130 1 130 15', 'refused by the device (error 2/2) | locked=0')
    )) { Test-Rules @('') @(, $case) }
Test-Rules @('lockOnBlockage=0') @(, ('error 1 0 -1 90 28 90 180', '(target 180° left) | locked=0'))

# Tablet mode: lying flat, the display hits the device when rotating. Only laptop mode and raising the lid in place are allowed.
Test-Rules @('fav.1=-2;133;Test') @(
    ('178 184 fav:1', 'BLOCKED Lid too far open'),
    ('178 184 center', 'BLOCKED Lid too far open'),
    ('178 184 right', 'BLOCKED Lid too far open'),
    ('178 184 angle:45', 'BLOCKED Lid too far open'),
    ('0 184 behind', 'BLOCKED Lid too far open'),
    ('0 145 left', 'BLOCKED Lid too far open'),
    ('0 144 left', 'target 15'),
    ('178 184 laptop', '56-04-54-00'),
    ('178 184 lid:120', 'target 178/lid 120'),
    ('178 184 share', 'BLOCKED Lid too far open'),
    ('0 145 share', 'BLOCKED Lid too far open'),
    ('0 144 share', '56-04-55-00'),
    ('0 184 tablet', 'BLOCKED Lid too far open'),
    ('178 184 tablet', '56-04-60-00')
)

# Target check after a rotation. One case at a time, because a blockage locks the motor.
foreach ($case in @(
        @('target 0 0 44 45 111 -1', 'at target'),
        @('target 11 0 20 45 111 -1', 'keep polling'),
        @('target 12 0 20 45 111 -1', 'Motor locked | locked=1'),
        @('target 99 1 20 45 111 -1', 'keep polling'),
        @('target 100 1 20 45 111 -1', 'Target not reached after 25 seconds | locked=0'),
        @('target 100 1 45 45 100 120', 'Target not reached after 25 seconds')
    )) { Test-Rules @('') @(, $case) }

# --- Language
Test-Rules @('language=de') @(
    ('178 184 share', 'BLOCKED Deckel zu weit offen (184°)'),
    ('hotkey 3:36', 'Strg + Alt + Pos1'),
    ('anonymize „Mein “Büro“ gemerkt: Mitte.', '“…” gemerkt: Mitte.'),
    ('error 1 0 -1 90 28 90 180', 'Blockiert bei 28° links, Deckel 90° (Ziel 180° links). Motor gesperrt')
)
Test-Rules @('language=xy') @(, ('hotkey 3:36', 'Ctrl + Alt + Home'))
# Every text of the user interface needs a German version with the same placeholders.
$sources = Join-Path (Split-Path $PSScriptRoot) 'src'
$german = @{}
foreach ($line in [IO.File]::ReadAllLines("$sources\ui\German.txt")) {
    $n = $line.IndexOf(' = ')
    if ($n -gt 0 -and $line[0] -ne '#') { $german[$line.Substring(0, $n)] = $line.Substring($n + 3) }
}
$texts = foreach ($file in Get-ChildItem $sources -Recurse -Include *.cs, *.xaml) {
    $pattern = if ($file.Extension -eq '.cs') { 'Language\.T\("((?:[^"\\]|\\.)*)"' } else { '\s(?:Text|Content|Tag|ToolTip|Title|AutomationProperties\.Name)="([^"{&]+)"|<ListBoxItem [^>]*>([^<]+)<' }
    foreach ($m in [regex]::Matches([IO.File]::ReadAllText($file.FullName), $pattern)) { $m.Groups[1].Value + $m.Groups[2].Value }
}
$texts += [regex]::Matches([IO.File]::ReadAllText("$sources\Hotkeys.cs"), '\{ "[^"]+", "([^"]+)" \}') | ForEach-Object { $_.Groups[1].Value }
$texts = $texts | Where-Object { $_.Trim() -and $_ -notin '–', 'Display' } | Sort-Object -Unique
foreach ($t in $texts) {
    $placeholders = { param($s) ([regex]::Matches("$s", '\{\d\}') | ForEach-Object Value | Sort-Object) -join '' }
    Test-Case "German for: $t" ($german.ContainsKey($t) -and (& $placeholders $t) -eq (& $placeholders $german[$t]))
}
foreach ($t in $german.Keys) { Test-Case "German.txt, no longer needed: $t" ($texts -contains $t) }

# --- Settings
Test-Rules @('step=30', 'fav.1=45;120;Test', 'fav.3=999;5;broken', 'fav.4=;;', '=', 'no equals sign') @(
    ('setting lock', 'locked=1 step=30 favorites=1, after restart locked=1 step=30 favorites=1'),
    ('setting reset', 'locked=1 step=15 favorites=1, after restart locked=1 step=15 favorites=1'),
    ('setting name locked=0 step=45', 'locked=1 step=15 favorites=2, after restart locked=1 step=15 favorites=2')
)
# "Copy diagnostics" must reveal neither names of favorites nor paths of the user.
Test-Rules @('') @(
    ('anonymize “My “desk” 2” saved', '“…” saved'),
    ("anonymize Error in $env:USERPROFILE\file.txt", 'Error in <profile>\file.txt')
)
# Hotkeys without Ctrl, Alt or Win would trigger while typing.
Test-Rules @('') @(
    ('hotkey 0:69', 'invalid'),
    ('hotkey 4:69', 'invalid'),
    ('hotkey 3:69', 'Ctrl + Alt + E'),
    ('hotkey 0:112', 'F1')
)
# The lock applies even if the file cannot be written.
Test-Rules @() @(, ('setting lock', 'locked=1 step=15')) "$folder\does\not\exist.ini"

# Another program holds the file: locked when in doubt, and nothing is overwritten.
$busy = "$folder\busy.ini"
[IO.File]::WriteAllLines($busy, [string[]]@('locked=1', 'step=30'))
$handle = [IO.File]::Open($busy, 'Open', 'Read', 'None')
Test-Rules @() @(('0 111 left', 'BLOCKED Motor locked'), ('0 111 laptop', 'BLOCKED Motor locked')) $busy
$handle.Close()
Test-Case 'busy file unchanged' ((Get-Content $busy) -contains 'step=30')

# Settings of versions before 2.1 are taken over once.
$old = "$folder\old"
New-Item -ItemType Directory $old | Out-Null
[IO.File]::WriteAllLines("$old\Einstellungen.ini", [string[]]@('gesperrt=1', 'schritt=30', 'mittelage=-2', 'taste.links=3:37', 'fav.1=45;120;Test'))
[IO.File]::WriteAllText("$old\Protokoll.txt", 'old log')
Test-Rules @() @(, ('0 111 left', 'BLOCKED Motor locked')) "$old\settings.ini"
Test-Case 'old settings taken over' (((Get-Content "$old\settings.ini" -ErrorAction SilentlyContinue) -join '|') -eq 'locked=1|step=30|centerOffset=-2|hotkey.left=3:37|fav.1=45;120;Test')
Test-Case 'old files renamed' (((Get-ChildItem $old).Name -join '|') -eq 'log.txt|settings.ini')
# If the old file cannot be read, the motor stays locked and the file stays as it is.
$oldBusy = "$folder\old-busy"
New-Item -ItemType Directory $oldBusy | Out-Null
[IO.File]::WriteAllText("$oldBusy\Einstellungen.ini", 'gesperrt=1')
$handle = [IO.File]::Open("$oldBusy\Einstellungen.ini", 'Open', 'Read', 'None')
Test-Rules @() @(, ('0 111 left', 'BLOCKED Motor locked')) "$oldBusy\settings.ini"
$handle.Close()
Test-Case 'unreadable old settings kept' (((Get-ChildItem $oldBusy).Name -join '|') -eq 'Einstellungen.ini')

# --- Documentation: links to files and images, same version number everywhere
$repo = Split-Path $PSScriptRoot
foreach ($page in @(Get-ChildItem $repo -Filter *.md) + @(Get-ChildItem "$repo\docs" -Recurse -Include *.md, *.html)) {
    $text = [IO.File]::ReadAllText($page.FullName)
    foreach ($m in [regex]::Matches($text, '(?:\]\(|(?:src|srcset|href)=")([^)"#\s]+)')) {
        $target = $m.Groups[1].Value
        # Web addresses and GitHub pages (../../releases) are not in the folder
        if ($target -match '^(https?:|mailto:)|(releases|issues)(/|$)') { continue }
        Test-Case "$($page.Name) links to $target" (Test-Path (Join-Path $page.DirectoryName $target))
    }
    # Preview images and links with a full address point to files of this repository too
    foreach ($m in [regex]::Matches($text, 'https://mpotthar\.github\.io/motorized-laptop-display-control/([^"\s)<#]+)')) {
        Test-Case "$($page.Name) links to $($m.Value)" (Test-Path "$repo\docs\$($m.Groups[1].Value)")
    }
}
$map = [IO.File]::ReadAllText("$repo\docs\sitemap.xml")
foreach ($page in Get-ChildItem "$repo\docs" -Recurse -Filter *.html) {
    $address = $page.FullName.Substring("$repo\docs\".Length).Replace('\', '/') -replace 'index\.html$', ''
    Test-Case "$address in sitemap.xml" $map.Contains("motorized-laptop-display-control/$address<")
}
$version = [regex]::Match([IO.File]::ReadAllText("$repo\src\Version.cs"), 'AssemblyFileVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
Test-Case "Version $version in CHANGELOG.md" ([IO.File]::ReadAllText("$repo\CHANGELOG.md") -match "(?m)^## $([regex]::Escape($version))\s*$")
Test-Case "Version $version in bug.yml" ([IO.File]::ReadAllText("$repo\.github\ISSUE_TEMPLATE\bug.yml") -match "placeholder: $([regex]::Escape($version))\s")

# --- Installation into a test folder
Wait-App $installation
$app = "$folder\inst\Local\Programs\MotorizedDisplayControl"
Test-Case 'app copied' (Test-Path "$app\Display.exe")
Test-Case 'start menu' (Test-Path "$folder\inst\Start\Display\Display.lnk")
Test-Case 'desktop' (Test-Path "$folder\inst\Desktop\Display.lnk")
if (Test-Path "$app\Display.exe") {
    Set-Content "$app\Other.txt" 'stays'
    foreach ($name in 'settings.ini', 'Einstellungen.ini') { Set-Content "$app\$name" '' }
    Wait-App (Start-App '--uninstall-test', "`"$folder\inst`"")
    for ($i = 0; $i -lt 40 -and (Test-Path "$app\Display.exe"); $i++) { Start-Sleep -Milliseconds 250 }
    Test-Case 'app removed' (-not (Test-Path "$app\Display.exe"))
    Test-Case 'shortcuts removed' (-not (Test-Path "$folder\inst\Desktop\Display.lnk"))
    Test-Case 'settings removed' (-not (Test-Path "$app\*.ini"))
    Test-Case 'other file stays' (Test-Path "$app\Other.txt")
}

# --- Use the quick panel: fast clicks, dragging, fixed position
Wait-App $panel 40
$lines = @(Get-Content "$folder\panel.txt" -Encoding UTF8 -ErrorAction SilentlyContinue)
foreach ($line in $lines) { Test-Case $line ($line -like 'ok *') }
Test-Case "quick panel fully checked ($($lines.Count))" ($lines.Count -eq 10)

# --- User interface: draw all pages in both themes
Wait-App $preview 40
Wait-App $previewDe 40
Test-Case 'draw user interface in German' (@(Get-ChildItem "$folder\images-de\*.png" -ErrorAction SilentlyContinue).Count -eq 20)
Test-Case "draw user interface $(if (Test-Path "$folder\images\error.txt") { Get-Content "$folder\images\error.txt" -TotalCount 2 })" (@(Get-ChildItem "$folder\images\*.png" -ErrorAction SilentlyContinue).Count -eq 20)

Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
"$script:passed passed, $script:failed failed"
exit ([int]($script:failed -gt 0))
