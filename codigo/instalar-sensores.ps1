# Se ejecuta como administrador. Instala el lector de FPS y temperatura en Archivos de programa
# (carpeta que solo un administrador puede modificar) y lo inicia al entrar a Windows.
# Para quitarlo: Unregister-ScheduledTask MonitorTabletSensores, y desinstala PawnIO.
param([string]$User)
$ErrorActionPreference = 'Stop'
$log = "$PSScriptRoot\build\instalar-sensores.txt"
try {
    $ok = @{ 'PawnIO_setup.exe' = 'namazso|PawnIO'; 'PresentMon.exe' = 'Intel' }
    foreach ($f in $ok.Keys) { if ((Get-AuthenticodeSignature "$PSScriptRoot\tools\dl\$f").Status -ne 'Valid') { throw "firma no valida: $f" } }
    $dest = "$env:ProgramFiles\MonitorTablet"
    Get-ScheduledTask MonitorTabletSensores -ErrorAction SilentlyContinue | Stop-ScheduledTask
    Get-Process MonitorSensores -ErrorAction SilentlyContinue | Stop-Process -Force -Confirm:$false
    Start-Sleep 1
    New-Item -ItemType Directory -Force $dest | Out-Null
    Copy-Item "$PSScriptRoot\build\sensores\MonitorSensores.exe", "$PSScriptRoot\tools\dl\PresentMon.exe" $dest -Force
    Get-ChildItem "$PSScriptRoot\tools\lhm" -Filter *.dll | Where-Object { $_.Name -notmatch '^(Aga|OxyPlot|Microsoft\.Win32\.TaskScheduler)' } | Copy-Item -Destination $dest -Force
    $p = Start-Process "$PSScriptRoot\tools\dl\PawnIO_setup.exe" -ArgumentList '-install', '-silent' -Wait -PassThru
    $a = New-ScheduledTaskAction -Execute "$dest\MonitorSensores.exe" -WorkingDirectory $dest
    $t = New-ScheduledTaskTrigger -AtLogOn -User $User
    $pr = New-ScheduledTaskPrincipal -UserId $User -LogonType Interactive -RunLevel Highest
    $s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
    Register-ScheduledTask MonitorTabletSensores -Action $a -Trigger $t -Principal $pr -Settings $s -Force | Out-Null
    Start-ScheduledTask MonitorTabletSensores
    "OK PawnIO=$($p.ExitCode)" | Set-Content $log
} catch { "ERROR $_" | Set-Content $log }
