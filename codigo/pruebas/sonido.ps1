# Mide retraso y cortes del sonido por el altavoz de la tablet, a volumen cero. La PC toca un tono casi inaudible (-60 dB).
param([int]$Segundos = 30)
$adb = (Resolve-Path "$PSScriptRoot\..\..\programa\adb.exe").Path; $s = @('-s', (Get-Content "$PSScriptRoot\..\..\programa\tablet.txt"), 'shell')
$m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m; $n = 48000 * $Segundos
$w.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $w.Write([int](36 + $n * 2)); $w.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $w.Write([int]16); $w.Write([int16]1); $w.Write([int16]1); $w.Write([int]48000); $w.Write([int]96000); $w.Write([int16]2); $w.Write([int16]16); $w.Write([Text.Encoding]::ASCII.GetBytes('data')); $w.Write([int]($n * 2))
$c = New-Object byte[] 960; for ($i = 0; $i -lt 480; $i++) { [BitConverter]::GetBytes([int16](33 * [Math]::Sin(2 * [Math]::PI * $i / 48))).CopyTo($c, $i * 2) }
for ($i = 0; $i -lt $n / 480; $i++) { $w.Write($c) }
$m.Position = 0; $p = New-Object Media.SoundPlayer $m
& $adb @s 'logcat -c; cmd media_session volume --stream 3 --set 0 >/dev/null; am start -n local.monitortablet/.MainActivity --es orden probar --ei valor 1 >/dev/null'
Start-Sleep 2; $p.Play(); Start-Sleep ($Segundos + 1)
& $adb @s 'am start -n local.monitortablet/.MainActivity --es orden probar --ei valor 0 >/dev/null; logcat -d -s CroacSonido:I AndroidRuntime:E MonitorTablet:E' | ForEach-Object { $_ -replace '^.{31}', '' }
