#Requires -Version 7.0
# Reads Windows runtime state. No writes to Windows settings, disk or CPU.
# When elevated, also checks the current EFI receipt. No drivers required.
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
function Show-StatusLine([string]$name,[string]$value,[string]$style='Gray') {
    Write-Host ('  {0,-31} {1}' -f $name,$value) -ForegroundColor $style
}
function Show-Flag([string]$label,[bool]$active) {
    if ($active) {Show-StatusLine $label 'Running' Yellow}
    else {Show-StatusLine $label 'Inactive'}
}
function Read-Receipt([string]$body,[string]$conf,[datetime]$modified,[datetime]$boot){
    $gap=($boot-$modified).TotalSeconds
    if($gap -lt -5 -or $gap -gt 90){throw 'The saved EFI receipt is from a different time. No current match claimed.'}
    $header=($body -split '\r?\n')[0]
    if($header -notmatch '^G615UV [234] \| Verified 14/14 - starting Windows$' -or $body -notmatch 'Matched at verify stage 14/14, 32/32 logical CPUs'){
        $reason=[regex]::Match($body,'(?m)^Reason [^\r\n]+').Value
        throw "Missing full verification. $header $reason"
    }
    $requested=@{}
    foreach($line in $conf -split '\r?\n'){
        if($line -match '^\s*(P[0-7]|E[0-3]|PCACHE|ECACHE)\s*=\s*(\d{1,3})\s*$'){
            $k=$Matches[1]
            if($requested.ContainsKey($k)){throw 'Duplicate target in configuration'}
            $requested[$k]=-[int]$Matches[2]
        }
    }
    $got=@{}
    foreach($line in $body -split '\r?\n'){
        if($line -match '^([A-Z0-9]+)\s+\d+\s+(-?\d+)\s+[0-9A-F]{8}\s+([0-9A-F]{8})\s+([0-9A-F]{8})\s+(-?\d+\.\d+)\s+match\s*$'){
            $k=$Matches[1];$target=$Matches[3];$reply=$Matches[4];$mv=[int]$Matches[2]
            $raw=[convert]::ToInt32($reply,16)
            $value=($raw -shr 21)*1000/1024
            if(!$requested.ContainsKey($k) -or $got.ContainsKey($k) -or $target -ne $reply -or $requested[$k] -ne $mv -or [math]::Abs($value-$mv) -gt 0.5){throw "Inconsistent CPU reply at $k"}
            $got[$k]=$value
        }
    }
    if($requested.Count -ne 14 -or $got.Count -ne 14){throw 'Incomplete receipt'}
    return $got
}
function Show-FirmwareResult([datetime]$boot){
    try{
        $disk=(Get-Partition -DriveLetter C).DiskNumber
        $sys=@(Get-Partition -DiskNumber $disk | Where-Object IsSystem)
        $esp=$env:G615UV_ESP
        if(!$env:G615UV_ESP){throw 'No explicitly pinned system volume. Use offline mode.'}
        if($sys.Count -ne 1 -or $esp -notin $sys[0].AccessPaths){throw 'Cannot identify the original system partition'}
        $dir=$esp+'EFI\G615UV\'
        $receipt=Get-Item -LiteralPath ($dir+'uv-last.txt')
        if ($receipt.Length -ne 2048){throw 'Unexpected receipt size'}
        $conf=Get-Item -LiteralPath ($dir+'uv.cfg')
        if($conf.Length -gt 4096){throw 'Unexpected profile size'}
        $record=[IO.File]::ReadAllText($receipt.FullName)
        $vals=Read-Receipt $record ([IO.File]::ReadAllText($conf.FullName)) $receipt.LastWriteTime $boot
        if($record -match '(?m)^Boot display ([^\r\n]+)'){Show-StatusLine 'Boot screen' $Matches[1]}
        Show-StatusLine 'Boot-time CPU readback' '14/14 verified before Windows' Green
        Show-StatusLine 'Receipt timestamp' ($receipt.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss'))
        foreach($key in 'P0','P1','P2','P3','P4','P5','P6','P7','E0','E1','E2','E3','PCACHE','ECACHE'){
            Show-StatusLine $key ('{0:F3} mV' -f $vals[$key])
        }
    }catch{Write-Host ('  '+$_.Exception.Message) -ForegroundColor Yellow}
}
function Show-SessionStatus {
    $boot=(Get-CimInstance Win32_OperatingSystem).LastBootUpTime
    $hw=Get-CimInstance Win32_ComputerSystem
    $dg=Get-CimInstance -Namespace root\Microsoft\Windows\DeviceGuard -ClassName Win32_DeviceGuard
    $services=@($dg.SecurityServicesRunning)
    $hypervisor=$hw.HypervisorPresent
    $status=$dg.VirtualizationBasedSecurityStatus
    $vbs=@{0='Inactive';1='Configured, not running';2='Running'}
    if($null -eq $hypervisor -or $null -eq $status -or $status -notin @(0,1,2)){throw 'Windows did not report runtime status'}
    Write-Host '  G615UV 4  /  Windows runtime' -ForegroundColor Cyan
    Show-StatusLine 'Windows started' ($boot.ToString('yyyy-MM-dd HH:mm:ss'))
    Show-Flag 'Windows hypervisor' $hypervisor
    Show-StatusLine 'Virtualization-based security' $vbs[[int]$status] $(if($status -eq 2){'Yellow'}else{'Gray'})
    Show-Flag 'Memory Integrity' ($services -contains 2)
    Show-Flag 'Kernel stack protection' ($services -contains 5)
    $events=@(Get-WinEvent -FilterHashtable @{LogName='System';StartTime=$boot.AddSeconds(-2)} -ErrorAction Stop | Where-Object ProviderName -eq 'Microsoft-Windows-WHEA-Logger')
    $count=@($events|Where-Object {$_.Level -in @(1,2,3)}).Count
    Show-StatusLine 'WHEA warnings/errors' "$count since startup" $(if($count -gt 0){'Yellow'}else{'Gray'})
    Write-Host ''
    if($hypervisor -or $status -eq 2 -or $services -contains 2 -or $services -contains 5){
        Write-Host '  Windows security virtualization is active. Repeated offset readings may be stale.' -ForegroundColor Cyan
    }else{
        Write-Host '  Windows reports no active hypervisor or VBS.' -ForegroundColor Yellow
    }
    Write-Host '  Identical offsets on unrelated domains do not verify this profile.'
    Write-Host '  ThrottleStop does not show all individual core and cluster offsets in that table.'
    Write-Host ''
    if(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
        Show-FirmwareResult $boot
    }else{
        Write-Host '  For the separate EFI receipt, run the same checker as administrator.' -ForegroundColor DarkGray
    }
}
Show-SessionStatus
