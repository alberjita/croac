# Toca en la PC un tono casi inaudible (-60 dB) durante unos segundos.
param([int]$Segundos = 10)
$m = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $m; $n = 48000 * $Segundos
$w.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $w.Write([int](36 + $n * 2)); $w.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $w.Write([int]16); $w.Write([int16]1); $w.Write([int16]1); $w.Write([int]48000); $w.Write([int]96000); $w.Write([int16]2); $w.Write([int16]16); $w.Write([Text.Encoding]::ASCII.GetBytes('data')); $w.Write([int]($n * 2))
$c = New-Object byte[] 960; for ($i = 0; $i -lt 480; $i++) { [BitConverter]::GetBytes([int16](33 * [Math]::Sin(2 * [Math]::PI * $i / 48))).CopyTo($c, $i * 2) }
for ($i = 0; $i -lt $n / 480; $i++) { $w.Write($c) }
$m.Position = 0; (New-Object Media.SoundPlayer $m).PlaySync()
