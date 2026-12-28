# Baut Display.exe mit dem Compiler, den Windows mitbringt.
$wurzel = Split-Path $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$neu = "$wurzel\Display.neu.exe"
$ziel = "$wurzel\Display.exe"

$optionen = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+'
    '/warn:4', '/warnaserror+'
    "/lib:$net\WPF"
    '/r:PresentationFramework.dll', '/r:PresentationCore.dll', '/r:WindowsBase.dll', "/r:$net\System.Xaml.dll"
    "/win32icon:$wurzel\src\Display.ico", "/win32manifest:$wurzel\src\app.manifest"
    "/resource:$wurzel\src\ui\Stil.xaml,Stil.xaml", "/resource:$wurzel\src\ui\Hauptfenster.xaml,Hauptfenster.xaml", "/resource:$wurzel\src\ui\Schnellfenster.xaml,Schnellfenster.xaml"
    "/resource:$wurzel\src\ui\Rechtliches.txt,Rechtliches.txt", "/resource:$wurzel\src\ui\Rechtliches.en.txt,Rechtliches.en.txt"
    "/resource:$wurzel\src\ui\Englisch.txt,Englisch.txt", "/resource:$wurzel\LICENSE,LICENSE"
    "/out:$neu"
)
& "$net\csc.exe" $optionen (Get-ChildItem "$wurzel\src" -Filter *.cs).FullName
if ($LASTEXITCODE -ne 0) { 'Bauen fehlgeschlagen, die alte Display.exe bleibt.'; exit 1 }

# Eine laufende Display.exe lässt sich nicht überschreiben, aber umbenennen.
Get-ChildItem $wurzel -Filter 'Display.alt*.exe' | ForEach-Object { try { Remove-Item $_.FullName -Force -ErrorAction Stop } catch { } }
try {
    if (Test-Path $ziel) { Move-Item $ziel "$wurzel\Display.alt$(Get-Date -Format HHmmss).exe" -ErrorAction Stop }
    Move-Item $neu $ziel -ErrorAction Stop
} catch { "Austausch fehlgeschlagen: $_"; exit 1 }
'Display.exe gebaut'
exit 0
