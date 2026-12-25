# Instala la version compilada, anima el monitor de la tablet y mide cuanto va la imagen por detras del cursor.
param([switch]$Instalar)
$sp = "$env:TEMP\monitor-prueba"; New-Item -ItemType Directory -Force $sp | Out-Null
$d = (Resolve-Path "$PSScriptRoot\..\..\programa").Path; $adb = "$d\adb.exe"; $R = Split-Path $PSScriptRoot
if ($Instalar) {
    $p = Start-Process $adb -ArgumentList "-s $(Get-Content "$d\tablet.txt") install -r `"$R\build\MonitorTablet.apk`"" -WindowStyle Hidden -PassThru; [void]$p.WaitForExit(20000)
    Get-Process Croac -ErrorAction SilentlyContinue | Stop-Process -Confirm:$false; Start-Sleep 1
    Copy-Item "$R\build\pc\Croac.exe", "$R\build\MonitorTablet.apk" $d -Force
    Remove-Item "$d\registro.txt" -ErrorAction SilentlyContinue
    Start-Process "$d\Croac.exe" -WorkingDirectory $d; Start-Sleep 6
}
$m = [regex]::Match((Get-Content "$d\registro.txt" -Encoding UTF8 | Select-String 'video de' | Select-Object -Last 1).Line, 'en (-?\d+),(-?\d+)')
$j = Start-Process "$R\build\Mover.exe" -ArgumentList "$($m.Groups[1].Value) $($m.Groups[2].Value) 800 640 24 1" -WindowStyle Hidden -PassThru
Start-Sleep 2
$l = 'SurfaceView - local.monitortablet/local.monitortablet.MainActivity#0'
$v = @(& $adb -s (Get-Content "$d\tablet.txt") shell "dumpsys SurfaceFlinger --latency '$l'" | Select-Object -Skip 1 | Where-Object { $_ -match '^\d+\s+\d+\s+\d+' } | ForEach-Object { , ([double[]]($_ -split '\s+')) } | Where-Object { $_[1] -gt 0 -and $_[1] -lt 9e18 })
if ($v.Count -gt 3) { $lat = $v | ForEach-Object { ($_[1] - $_[0]) / 1e6 } | Sort-Object; "en pantalla: $([math]::Round($v.Count / (($v[-1][1] - $v[0][1]) / 1e9))) fps, espera $([math]::Round($lat[[int]($lat.Count / 2)], 1)) ms" }
& $adb -s (Get-Content "$d\tablet.txt") shell 'for i in 0 1 2 3 4 5 6 7 8 9; do screencap /data/local/tmp/m$i.raw; sleep 0.9; done'
$j.WaitForExit(20000) | Out-Null
0..9 | ForEach-Object { & $adb -s (Get-Content "$d\tablet.txt") pull "/data/local/tmp/m$_.raw" "$sp\m$_.raw" 2>$null | Out-Null }
& $adb -s (Get-Content "$d\tablet.txt") shell 'rm /data/local/tmp/m*.raw'
python -I "$PSScriptRoot\comparar.py" $sp
Remove-Item $sp -Recurse -Force
Get-Content "$d\registro.txt" -Encoding UTF8 | Select-Object -Last 5
