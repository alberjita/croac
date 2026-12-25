# Copia lo compilado a la carpeta instalada y espera a que vuelva la imagen.
$d = (Resolve-Path "$PSScriptRoot\..\..\programa").Path; $R = Split-Path $PSScriptRoot
$p = Start-Process "$d\adb.exe" -ArgumentList "-s $(Get-Content "$d\tablet.txt") install -r `"$R\build\MonitorTablet.apk`"" -WindowStyle Hidden -PassThru; [void]$p.WaitForExit(20000)
Get-Process Croac -ErrorAction SilentlyContinue | Stop-Process -Confirm:$false; Start-Sleep 1
Copy-Item "$R\build\pc\Croac.exe" $d -Force; Copy-Item "$R\build\MonitorTablet.apk" "$d\Croac.apk" -Force
Remove-Item "$d\registro.txt" -ErrorAction SilentlyContinue
Start-Process explorer.exe "`"$d\Croac.exe`""   # desde el Explorador, como lo abriria el usuario
for ($i = 0; $i -lt 30; $i++) { Start-Sleep 1; if ((Get-Content "$d\registro.txt" -Encoding UTF8 -Tail 1 -ErrorAction SilentlyContinue) -match 'video de') { break } }
Start-Sleep 2; Get-Content "$d\registro.txt" -Encoding UTF8 | ForEach-Object { $_.Substring(0, [Math]::Min(120, $_.Length)) }
