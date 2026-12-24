#Requires -Version 7
$ErrorActionPreference='Stop'
. "$PSScriptRoot/G615UV-Manager.ps1" -LocalOnly -LoadFunctions
function Expect-Failure([scriptblock]$Case) {
    try { & $Case } catch { return }
    throw 'A rejected case was accepted'
}
$m='ROG Strix G16 G615JPR_G615JPR'
if(!(Test-G615Target $m 'G615JPR.321' 'Intel(R) Core(TM) i9-14900HX' 24 32)){throw 'model check'}
foreach($bad in @(@('Other','G615JPR.321','i9-14900HX',24,32),@($m,'G615JPR.320','i9-14900HX',24,32),@($m,'G615JPR.321','i7-14700HX',24,32),@($m,'G615JPR.321','i9-14900HX',24,24))){
    if(Test-G615Target @bad){throw 'bad hardware accepted'}
}
$vol='\\?\Volume{'+[guid]::NewGuid().ToString()+'}\'
$esp=[pscustomobject]@{IsSystem=$true;GptType='{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}';AccessPaths=@('Z:\',$vol)}
if((Select-SystemVolume @($esp) '') -ne $vol){throw 'volume discovery'}
Expect-Failure {Select-SystemVolume @($esp,$esp) $vol}
Expect-Failure {Select-SystemVolume @($esp) 'Z:\'}
Expect-Failure {Select-SystemVolume @() ''}
Expect-Failure {Get-ManagerEsp}
$test=[IO.Directory]::CreateTempSubdirectory('Studio-').FullName
try {
    Initialize-LocalStudio $test
    $path=Join-Path $test 'uv.cfg'
    $theme=Join-Path $test 'Themes/Current.json'
    $null=[G615Studio.Design]::Read($theme)
    $p=Get-ManagerProfile $path
    if($p.Values.Count -ne 14 -or @($p.Values|Where-Object {$_ -ne 0}).Count){throw 'Unexpected defaults'}
    [IO.File]::AppendAllText($path,"# preserve")
    $before=Get-FileDigest $path
    Initialize-LocalStudio $test
    if((Get-FileDigest $path) -ne $before){throw 'existing settings overwritten'}
} finally {
    foreach($file in $path,$theme){if($file){[IO.File]::Delete($file)}}
    foreach($n in 'Themes','Profiles','Recovery'){if(Test-Path "$test/$n"){[IO.Directory]::Delete("$test/$n")}}
    [IO.Directory]::Delete($test)
}
'PASS: hardware matrix, volume selection, offline isolation, first run and repeat run.'
