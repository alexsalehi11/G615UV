# Machine-specific information stays in memory. Never select a disk by drive letter.
function Test-G615Target($Model,$Bios,$Processor,$Cores,$Threads) {
    return ($Model -ceq 'ROG Strix G16 G615JPR_G615JPR' -and $Bios -ceq 'G615JPR.321' -and
        $Processor -match '\bi9-14900HX\b' -and $Cores -eq 24 -and $Threads -eq 32)
}
function Assert-G615Target {
    $pc=Get-CimInstance Win32_ComputerSystem -ErrorAction Stop
    $bios=Get-CimInstance Win32_BIOS -ErrorAction Stop
    $cpus=@(Get-CimInstance Win32_Processor -ErrorAction Stop)
    if($cpus.Count -ne 1 -or !(Test-G615Target $pc.Model $bios.SMBIOSBIOSVersion $cpus[0].Name $cpus[0].NumberOfCores $cpus[0].NumberOfLogicalProcessors)){
        throw 'Live mode requires G615JPR.321 and i9-14900HX with all 24 cores and 32 logical processors. Preview remains available.'
    }
}
function Select-SystemVolume([object[]]$Partitions,[string]$Pin) {
    $system=@($Partitions | Where-Object IsSystem)
    if($system.Count -ne 1 -or $system[0].GptType -ne '{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}'){
        throw 'No unique Windows EFI system partition.'
    }
    $paths=@($system[0].AccessPaths | Where-Object { $_ -match '^\\\\\?\\Volume\{[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}\}\\$' })
    if($paths.Count -ne 1 -or ($Pin -and $Pin -ne $paths[0])){throw 'Missing or mismatched EFI volume identity.'}
    return $paths[0]
}
function Get-InstalledG615Path {
    Assert-G615Target
    $vol=Select-SystemVolume @(Get-Partition -ErrorAction Stop) $env:G615UV_ESP
    if($script:SessionVolume -and $script:SessionVolume -ne $vol){throw 'System volume changed during this session.'}
    foreach($file in 'EFI\Microsoft\Boot\bootmgfw.efi','EFI\G615UV\uv.efi','EFI\G615UV\uv.cfg'){
        $path=$vol+$file
        if(![IO.File]::Exists($path) -or ([IO.File]::GetAttributes($path) -band [IO.FileAttributes]::ReparsePoint)){
            throw "Installation incomplete or redirected: $file"
        }
    }
    $script:SessionVolume=$vol
    return $vol+'EFI\G615UV'
}
function Initialize-LocalStudio([string]$Root) {
    foreach($name in 'Themes','Recovery','Profiles'){
        $path=Join-Path $Root $name
        [void][IO.Directory]::CreateDirectory($path)
        if([IO.File]::GetAttributes($path) -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected directory redirection.'}
    }
    $profile=Join-Path $Root 'uv.cfg'
    if(![IO.File]::Exists($profile)){
        $data=[Text.Encoding]::ASCII.GetBytes((($script:TargetKeys | ForEach-Object { $_+'=0' }) -join "`r`n")+"`r`n")
        $null=Read-ManagerValues $data
        Save-ManagerFile $profile $data ''
    }
    $theme=Join-Path $Root 'Themes\Current.json'
    if(![IO.File]::Exists($theme)){
        Initialize-BootDesigner
        $preset=Join-Path $Root 'Themes\Presets\Eclipse.g615theme'
        if([IO.File]::Exists($preset)){
            $null=[G615Studio.Design]::Read($preset)
            $bytes=[IO.File]::ReadAllBytes($preset)
        }else{
            $bytes=[Text.Encoding]::UTF8.GetBytes([G615Studio.Design]::new().Json())
        }
        Save-ManagerFile $theme $bytes ''
    }
}
