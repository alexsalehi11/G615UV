#Requires -Version 7
$ErrorActionPreference = 'Stop'
if ([Threading.Thread]::CurrentThread.ApartmentState -ne 'STA') { throw 'Run using pwsh -STA' }
. "$PSScriptRoot\G615UV-Manager.ps1" -LocalOnly -LoadFunctions
Initialize-BootDesigner
$sample = Get-ManagerProfile (Join-Path $PSScriptRoot 'uv.cfg.example')
if ($sample.Values.Count -ne 14 -or @($sample.Values | Where-Object { $_ -ne 0 }).Count) { throw 'Expected 14 zero offsets' }
$files = @(Get-ChildItem "$PSScriptRoot\Themes\Presets" -Filter '*.g615theme' -File)
if (!$files.Count) { throw 'No theme presets' }
foreach ($f in $files) {
    $d = [G615Studio.Design]::Read($f.FullName)
    $artist = [G615Studio.Artist]::new($d,$sample.Values,1280)
    $bmp = $artist.Frame(21)
    if ($bmp.PixelWidth -ne 1280 -or $bmp.PixelHeight -ne 800) { throw "Invalid frame in $($f.Name)" }
}
"PASS: $($files.Count) presets rendered at 1280 x 800."
