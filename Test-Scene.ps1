#Requires -Version 7
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Image, [string]$Python='python')
$ErrorActionPreference='Stop'
. "$PSScriptRoot\G615UV-Manager.ps1" -LocalOnly -LoadFunctions
Initialize-BootDesigner
$folder=[IO.Directory]::CreateTempSubdirectory('G615UV-Offlinetest-').FullName
$fixture=Join-Path $folder 'emulated.cfg'
$skin=Join-Path $folder 'test.skin'
try {
    $values=[int[]](10..23 | ForEach-Object { -$_ })
    [IO.File]::WriteAllBytes($fixture,(ConvertTo-ManagerBytes $values 'Standard'))
    $design=[G615Studio.Design]::Read("$PSScriptRoot\Themes\Presets\Eclipse.g615theme")
    $design.Width=1280
    [IO.File]::WriteAllBytes($skin,[G615Studio.Package]::Create($design,$values,'Standard',$null))
    & $Python -B "$PSScriptRoot\src\tests\scene-tests.py" $Image $skin $fixture
    if ($LASTEXITCODE) { throw 'Scene tests failed' }
} finally {
    foreach ($path in $fixture,$skin) {
        if ([IO.File]::Exists($path)) { [IO.File]::Delete($path) }
    }
    [IO.Directory]::Delete($folder)
}
