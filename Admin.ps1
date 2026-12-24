function Invoke-G615Admin([string]$ScriptName,[string[]]$Values){
    $exe=Join-Path $PSHOME 'pwsh.exe'
    $file=Join-Path $PSScriptRoot $ScriptName
    $isAdmin=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if($isAdmin){
        & $exe -NoProfile -File $file @Values
        if($LASTEXITCODE){throw 'Administrative step stopped.'}
        return
    }
    $proc=Start-Process -FilePath $exe -ArgumentList (@('-NoProfile','-File',('"'+$file+'"'))+$Values) -Verb RunAs -Wait -PassThru
    if($proc.ExitCode -ne 0){throw 'Administrative step stopped. Check the target before retrying.'}
}
