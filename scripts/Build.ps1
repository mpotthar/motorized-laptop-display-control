# Builds Display.exe with the compiler that comes with Windows.
$root = Split-Path $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$new = "$root\Display.new.exe"
$target = "$root\Display.exe"

$options = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+'
    '/warn:4', '/warnaserror+'
    "/lib:$net\WPF"
    '/r:PresentationFramework.dll', '/r:PresentationCore.dll', '/r:WindowsBase.dll', "/r:$net\System.Xaml.dll"
    "/win32icon:$root\src\Display.ico", "/win32manifest:$root\src\app.manifest"
    "/resource:$root\LICENSE,LICENSE"
    foreach ($file in 'Styles.xaml', 'MainWindow.xaml', 'QuickPanel.xaml', 'German.txt', 'Legal.de.txt', 'Legal.en.txt') { "/resource:$root\src\ui\$file,$file" }
    "/out:$new"
)
& "$net\csc.exe" $options (Get-ChildItem "$root\src" -Filter *.cs).FullName
if ($LASTEXITCODE -ne 0) { 'Build failed, the old Display.exe stays.'; exit 1 }

# A running Display.exe cannot be overwritten, but it can be renamed.
Get-ChildItem $root -Filter 'Display.old*.exe' | ForEach-Object { try { Remove-Item $_.FullName -Force -ErrorAction Stop } catch { } }
try {
    if (Test-Path $target) { Move-Item $target "$root\Display.old$(Get-Date -Format HHmmss).exe" -ErrorAction Stop }
    Move-Item $new $target -ErrorAction Stop
} catch { "Replacing the file failed: $_"; exit 1 }
'Display.exe built'
exit 0
