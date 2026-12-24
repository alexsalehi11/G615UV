function Invoke-G615Admin([string]$ScriptName,[string[]]$Values){
    $exe=Join-Path $PSHOME 'pwsh.exe'
    $file=Join-Path $PSScriptRoot $ScriptName
    $proc=Start-Process -FilePath $exe -ArgumentList (@('-NoProfile','-File',('"'+$file+'"'))+$Values) -Verb RunAs -Wait -PassThru
    if($proc.ExitCode -ne 0){throw 'Administrative step stopped. Check the target before retrying.'}
}
