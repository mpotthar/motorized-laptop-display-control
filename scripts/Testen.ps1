# Prüft Schutzregeln, Abläufe, Einstellungen, Oberfläche und Installation. Das Gerät wird dabei nicht angesprochen.
param([string]$Exe = "$(Split-Path $PSScriptRoot)\Display.exe")

$ordner = Join-Path ([IO.Path]::GetTempPath()) "display-test-$PID"
New-Item -ItemType Directory $ordner -Force | Out-Null
$script:gut = 0
$script:schlecht = 0

function Test-Fall($name, $ok) {
    if ($ok) { $script:gut++ } else { $script:schlecht++; "FEHLER: $name" }
}

function Start-App([string[]]$argumente) {
    Start-Process $Exe -ArgumentList $argumente -PassThru
}

function Wait-App($prozess, [int]$sekunden = 15) {
    if (-not $prozess.WaitForExit($sekunden * 1000)) {
        $prozess.Kill()
        $script:schlecht++
        'FEHLER: Die App hängt'
    }
}

# Fall: "Drehwinkel Deckelwinkel Aktion", "ablauf Aktion Winkel Antwortcodes" oder "einst …", danach der erwartete Textteil
function Test-Regeln([string[]]$ini, $faelle, [string]$datei) {
    $basis = "$ordner\$([guid]::NewGuid().ToString('N'))"
    if (-not $datei) {
        $datei = "$basis.ini"
        [IO.File]::WriteAllLines($datei, $ini)
    }
    [IO.File]::WriteAllLines("$basis.txt", [string[]]@($faelle | ForEach-Object { $_[0] }))
    Wait-App (Start-App '--pruefe', "`"$datei`"", "`"$basis.txt`"", "`"$basis.out`"")
    $aus = @([IO.File]::ReadAllLines("$basis.out"))
    for ($i = 0; $i -lt $faelle.Count; $i++) {
        Test-Fall "$($faelle[$i][0]) -> $($aus[$i])" ("$($aus[$i])" -like "*$($faelle[$i][1])*")
    }
}

# Langsame Teile laufen nebenher
$vorschau = Start-App '--vorschau', "`"$ordner\bilder`""
$vorschauEn = Start-App '--vorschau', "`"$ordner\bilder-en`"", 'en'
$bedienung = Start-App '--pruefe-fenster', "`"$ordner\bedienung.txt`""
$installation = Start-App '--einrichten-test', "`"$ordner\inst`""

# --- Schutzregeln und Abläufe
Test-Regeln @('') @(
    ('0 111 links', '56-02-F2-80-F2-86'),
    ('175 111 links', 'Ziel 180'),
    ('180 111 links', 'BLOCKIERT'),
    ('-90 111 rechts', 'BLOCKIERT'),
    ('0 111 mitte', 'nichts zu tun'),
    ('1 111 mitte', 'nichts zu tun'),
    ('0 111 hinten', 'Ziel 180'),
    ('0 80 links', 'BLOCKIERT'),
    ('30 111 zu', 'BLOCKIERT'),
    ('0 111 zu', '56-04-53-00'),
    ('0 111 tablet', '56-04-60-00'),
    ('0 111 fav:1', 'BLOCKIERT'),
    ('0 111 unsinn', 'BLOCKIERT'),
    ('ablauf tablet 0 5', 'MELDUNG'),
    ('ablauf share 0 0', 'share; fertig'),
    ('ablauf auf 0 0', 'auf; fertig')
)
Test-Regeln @('gesperrt=1') @(
    ('0 111 links', 'BLOCKIERT'),
    ('0 111 laptop', 'BLOCKIERT')
)
Test-Regeln @('maxlinks=45', 'maxrechts=30', 'mindeckel=999', 'schritt=abc') @(
    ('40 125 links', 'Ziel 45'),
    ('0 125 winkel:-90', 'Ziel -30'),
    ('0 125 share', 'BLOCKIERT'),
    ('0 125 hinten', 'BLOCKIERT'),
    ('0 111 links', 'BLOCKIERT')
)
Test-Regeln @('ersatzweg=1', 'aufwinkel=125', 'fav.1=45;120;Test') @(
    ('ablauf tablet 0 5 5', 'tablet; hinten; tablet; MELDUNG'),
    ('ablauf share 0 5', 'share; hinten; fertig'),
    ('ablauf laptop 180 4', 'laptop; mitte; fertig'),
    ('ablauf auf 111 0', 'deckel:125; fertig'),
    ('0 111 fav:1', 'Ziel 45/Deckel 120'),
    ('0 111 deckel:170', 'Deckel 135'),
    ('0 60 deckel:120', 'BLOCKIERT')
)

# Eigene Mitte: Der Höchstwinkel gilt am Gerät und ab der eigenen Mitte, es zählt immer der engere.
Test-Regeln @('mittelage=-2') @(
    ('10 111 mitte', 'Ziel -2'),
    ('-1 111 mitte', 'nichts zu tun'),
    ('170 111 links', 'Ziel 178'),
    ('178 111 links', 'BLOCKIERT'),
    ('-80 111 rechts', 'Ziel -90'),
    ('-90 111 rechts', 'BLOCKIERT'),
    ('0 111 winkel:999', 'Ziel 178'),
    ('0 111 winkel:-999', 'Ziel -90'),
    ('0 111 hinten', 'Ziel 180'),
    ('ablauf laptop 0 0', 'laptop; mitte; fertig')
)
Test-Regeln @('mittelage=3', 'fav.1=-90;110;Rand') @(
    ('170 111 links', 'Ziel 180'),
    ('-80 111 rechts', 'Ziel -87'),
    ('0 111 winkel:999', 'Ziel 180'),
    ('0 111 winkel:-999', 'Ziel -87'),
    ('0 111 fav:1', 'BLOCKIERT')
)
Test-Regeln @('mittelage=-2', 'maxlinks=0', 'maxrechts=0') @(, ('10 111 mitte', 'Ziel 0'))
Test-Regeln @('mittelage=90') @(, ('50 111 winkel:-999', 'Ziel -8'))

# Fehler vom Gerät: Blockade sperrt den Motor, eine reine Ablehnung nicht. Der erste Fall ist eine echte Blockade beim Drehen auf 180°.
foreach ($fall in @(
        @('fehler 1 0 -1 90 28 90 180', 'Blockiert bei 28° links, Deckel 90° (Ziel 180° links). Motor gesperrt | gesperrt=1'),
        @('fehler 1 0 0 110 0 110 45', 'Motor gesperrt | gesperrt=1'),
        @('fehler 0 1 0 110 0 100 0', 'Motor gesperrt | gesperrt=1'),
        @('fehler 2 2 0 110 12 110 45', 'Motor gesperrt | gesperrt=1'),
        @('fehler 2 2 0 130 1 130 15', 'abgelehnt (Fehler 2/2) | gesperrt=0')
    )) { Test-Regeln @('') @(, $fall) }
Test-Regeln @('blockadesperre=0') @(, ('fehler 1 0 -1 90 28 90 180', '(Ziel 180° links) | gesperrt=0'))

# Tablet-Modus: Flach aufliegend stößt das Display beim Drehen an. Erlaubt sind nur Laptop und das Aufrichten auf der Stelle.
Test-Regeln @('fav.1=-2;133;Test') @(
    ('178 184 fav:1', 'BLOCKIERT Deckel zu weit offen'),
    ('178 184 mitte', 'BLOCKIERT Deckel zu weit offen'),
    ('178 184 rechts', 'BLOCKIERT Deckel zu weit offen'),
    ('178 184 winkel:45', 'BLOCKIERT Deckel zu weit offen'),
    ('0 184 hinten', 'BLOCKIERT Deckel zu weit offen'),
    ('0 145 links', 'BLOCKIERT Deckel zu weit offen'),
    ('0 144 links', 'Ziel 15'),
    ('178 184 laptop', '56-04-54-00'),
    ('178 184 deckel:120', 'Ziel 178/Deckel 120'),
    ('178 184 share', 'BLOCKIERT Deckel zu weit offen'),
    ('0 145 share', 'BLOCKIERT Deckel zu weit offen'),
    ('0 144 share', '56-04-55-00'),
    ('0 184 tablet', 'BLOCKIERT Deckel zu weit offen'),
    ('178 184 tablet', '56-04-60-00')
)

# Zielprüfung nach einer Drehung. Jeder Fall einzeln, weil eine Blockade sperrt.
foreach ($fall in @(
        @('ziel 0 0 44 45 111 -1', 'am Ziel'),
        @('ziel 11 0 20 45 111 -1', 'weiter abfragen'),
        @('ziel 12 0 20 45 111 -1', 'Motor gesperrt | gesperrt=1'),
        @('ziel 99 1 20 45 111 -1', 'weiter abfragen'),
        @('ziel 100 1 20 45 111 -1', 'Ziel nach 25 Sekunden nicht erreicht | gesperrt=0'),
        @('ziel 100 1 45 45 100 120', 'Ziel nach 25 Sekunden nicht erreicht')
    )) { Test-Regeln @('') @(, $fall) }

# --- Sprache
Test-Regeln @('sprache=en') @(
    ('178 184 share', 'BLOCKIERT Lid too far open (184°). Choose “Laptop” first'),
    ('ablauf tablet 0 5', 'MELDUNG Tablet not possible right now (code 5)'),
    ('taste 3:36', 'Ctrl + Alt + Home'),
    ('anonym “My “desk” 2” saved', '„…“ saved'),
    ('fehler 1 0 -1 90 28 90 180', 'Blocked at 28° left, lid 90° (target 180° left). Motor locked')
)
Test-Regeln @('sprache=xy') @(, ('taste 3:36', 'Strg + Alt + Pos1'))
# Jeder Text der Oberfläche braucht eine englische Fassung mit denselben Platzhaltern.
$quellen = Join-Path (Split-Path $PSScriptRoot) 'src'
$englisch = @{}
foreach ($z in [IO.File]::ReadAllLines("$quellen\ui\Englisch.txt")) {
    $n = $z.IndexOf(' = ')
    if ($n -gt 0 -and $z[0] -ne '#') { $englisch[$z.Substring(0, $n)] = $z.Substring($n + 3) }
}
$texte = foreach ($datei in Get-ChildItem $quellen -Recurse -Include *.cs, *.xaml) {
    $muster = if ($datei.Extension -eq '.cs') { 'Sprache\.T\("((?:[^"\\]|\\.)*)"' } else { '\s(?:Text|Content|Tag|ToolTip|Title|AutomationProperties\.Name)="([^"{&]+)"|<ListBoxItem [^>]*>([^<]+)<' }
    foreach ($m in [regex]::Matches([IO.File]::ReadAllText($datei.FullName), $muster)) { $m.Groups[1].Value + $m.Groups[2].Value }
}
$texte += [regex]::Matches([IO.File]::ReadAllText("$quellen\Tasten.cs"), '\{ "[^"]+", "([^"]+)" \}') | ForEach-Object { $_.Groups[1].Value }
$texte = $texte | Where-Object { $_.Trim() -and $_ -notin '–', 'Display' } | Sort-Object -Unique
foreach ($t in $texte) {
    $stellen = { param($s) ([regex]::Matches("$s", '\{\d\}') | ForEach-Object Value | Sort-Object) -join '' }
    Test-Fall "Englisch für: $t" ($englisch.ContainsKey($t) -and (& $stellen $t) -eq (& $stellen $englisch[$t]))
}
foreach ($t in $englisch.Keys) { Test-Fall "Englisch.txt, nicht mehr gebraucht: $t" ($texte -contains $t) }

# --- Einstellungen
Test-Regeln @('schritt=30', 'fav.1=45;120;Test', 'fav.3=999;5;kaputt', 'fav.4=;;', '=', 'ohne Gleichheitszeichen') @(
    ('einst sperre', 'gesperrt=1 schritt=30 favoriten=1, nach Neustart gesperrt=1 schritt=30 favoriten=1'),
    ('einst zurueck', 'gesperrt=1 schritt=15 favoriten=1, nach Neustart gesperrt=1 schritt=15 favoriten=1'),
    ('einst name gesperrt=0 schritt=45', 'gesperrt=1 schritt=15 favoriten=2, nach Neustart gesperrt=1 schritt=15 favoriten=2')
)
# „Diagnose kopieren“ darf weder Favoritennamen noch Pfade des Benutzers verraten.
Test-Regeln @('') @(
    ('anonym „Mein “Büro“ gemerkt: Mitte.', '„…“ gemerkt: Mitte.'),
    ("anonym Fehler in $env:USERPROFILE\Datei.txt", 'Fehler in <Profil>\Datei.txt')
)
# Kürzel ohne Strg, Alt oder Win würden beim Schreiben auslösen.
Test-Regeln @('') @(
    ('taste 0:69', 'ungültig'),
    ('taste 4:69', 'ungültig'),
    ('taste 3:69', 'Strg + Alt + E'),
    ('taste 0:112', 'F1')
)
# Lässt sich die Datei nicht schreiben, gilt die Sperre trotzdem.
Test-Regeln @() @(, ('einst sperre', 'gesperrt=1 schritt=15')) "$ordner\gibt\es\nicht.ini"

# Ein anderes Programm hält die Datei fest: im Zweifel gesperrt, und nichts wird überschrieben.
$belegt = "$ordner\belegt.ini"
[IO.File]::WriteAllLines($belegt, [string[]]@('gesperrt=1', 'schritt=30'))
$griff = [IO.File]::Open($belegt, 'Open', 'Read', 'None')
Test-Regeln @() @(('0 111 links', 'BLOCKIERT Motor gesperrt'), ('0 111 laptop', 'BLOCKIERT Motor gesperrt')) $belegt
$griff.Close()
Test-Fall 'belegte Datei unverändert' ((Get-Content $belegt) -contains 'schritt=30')

# --- Doku: Verweise auf Dateien und Bilder, gleiche Versionsnummer an allen Stellen
$repo = Split-Path $PSScriptRoot
foreach ($md in @(Get-ChildItem $repo -Filter *.md) + @(Get-ChildItem "$repo\docs\*" -Include *.md, *.html)) {
    $text = [IO.File]::ReadAllText($md.FullName)
    foreach ($m in [regex]::Matches($text, '(?:\]\(|(?:src|srcset|href)=")([^)"#\s]+)')) {
        $ziel = $m.Groups[1].Value
        # Adressen im Netz und Seiten von GitHub (../../releases) liegen nicht im Ordner
        if ($ziel -match '^(https?:|mailto:)|(releases|issues)(/|$)') { continue }
        Test-Fall "$($md.Name) verweist auf $ziel" (Test-Path (Join-Path $md.DirectoryName $ziel))
    }
}
$karte = [IO.File]::ReadAllText("$repo\docs\sitemap.xml")
foreach ($seite in Get-ChildItem "$repo\docs\*.html") {
    Test-Fall "$($seite.Name) in sitemap.xml" ($seite.Name -eq 'index.html' -or $karte.Contains("/$($seite.Name)<"))
}
$version = [regex]::Match([IO.File]::ReadAllText("$repo\src\Version.cs"), 'AssemblyFileVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
Test-Fall "Version $version im CHANGELOG" ([IO.File]::ReadAllText("$repo\CHANGELOG.md") -match "(?m)^## $([regex]::Escape($version))\s*$")
Test-Fall "Version $version in fehler.yml" ([IO.File]::ReadAllText("$repo\.github\ISSUE_TEMPLATE\fehler.yml") -match "placeholder: $([regex]::Escape($version))\s")

# --- Installation in einen Testordner
Wait-App $installation
$app = "$ordner\inst\Lokal\Programs\MotorizedDisplayControl"
Test-Fall 'App kopiert' (Test-Path "$app\Display.exe")
Test-Fall 'Startmenü' (Test-Path "$ordner\inst\Start\Display\Display.lnk")
Test-Fall 'Desktop' (Test-Path "$ordner\inst\Desktop\Display.lnk")
if (Test-Path "$app\Display.exe") {
    Set-Content "$app\Fremd.txt" 'bleibt'
    Set-Content "$app\Einstellungen.ini" ''
    Wait-App (Start-App '--deinstallieren-test', "`"$ordner\inst`"")
    for ($i = 0; $i -lt 40 -and (Test-Path "$app\Display.exe"); $i++) { Start-Sleep -Milliseconds 250 }
    Test-Fall 'App entfernt' (-not (Test-Path "$app\Display.exe"))
    Test-Fall 'Verknüpfungen entfernt' (-not (Test-Path "$ordner\inst\Desktop\Display.lnk"))
    Test-Fall 'Einstellungen entfernt' (-not (Test-Path "$app\Einstellungen.ini"))
    Test-Fall 'fremde Datei bleibt' (Test-Path "$app\Fremd.txt")
}

# --- Schnellfenster bedienen: schnelle Klicks, Ziehen, feste Position
Wait-App $bedienung 40
$zeilen = @(Get-Content "$ordner\bedienung.txt" -Encoding UTF8 -ErrorAction SilentlyContinue)
foreach ($z in $zeilen) { Test-Fall $z ($z -like 'ok *') }
Test-Fall "Schnellfenster vollständig geprüft ($($zeilen.Count))" ($zeilen.Count -eq 10)

# --- Oberfläche: alle Seiten in beiden Designs zeichnen
Wait-App $vorschau 40
Wait-App $vorschauEn 40
Test-Fall 'Oberfläche auf Englisch zeichnen' (@(Get-ChildItem "$ordner\bilder-en\*.png" -ErrorAction SilentlyContinue).Count -eq 20)
Test-Fall "Oberfläche zeichnen $(if (Test-Path "$ordner\bilder\Fehler.txt") { Get-Content "$ordner\bilder\Fehler.txt" -TotalCount 2 })" (@(Get-ChildItem "$ordner\bilder\*.png" -ErrorAction SilentlyContinue).Count -eq 20)

Remove-Item $ordner -Recurse -Force -ErrorAction SilentlyContinue
"$script:gut bestanden, $script:schlecht fehlgeschlagen"
exit ([int]($script:schlecht -gt 0))
