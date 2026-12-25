# Recorre los diez estilos en la posicion indicada y junta las capturas en una imagen.
param([int]$Posicion = 0, [string]$Salida)
$d = (Resolve-Path "$PSScriptRoot\..\..\programa").Path; $adb = "$d\adb.exe"; $sp = "$env:TEMP\monitor-estilos"; New-Item -ItemType Directory -Force $sp | Out-Null
$rot = @('360 40', '1240 40', '760 680', '600 440'); $sty = @('304 40', '1184 40', '704 680', '544 440')
$pos = [int][regex]::Match((Get-Content "$d\registro.txt" -Encoding UTF8 | Select-String 'posicion' | Select-Object -Last 1).Line, 'posicion (\d)').Groups[1].Value
while ($pos -ne $Posicion) { & $adb -s (Get-Content "$d\tablet.txt") shell "input tap $($rot[$pos])"; $pos = ($pos + 1) % 4; Start-Sleep 2 }
& $adb -s (Get-Content "$d\tablet.txt") shell ('for i in 1 2 3 4 5 6 7 8 9 0; do input tap ' + $sty[$pos] + '; sleep 2; screencap -p /data/local/tmp/e$i.png; done')
0..9 | ForEach-Object { & $adb -s (Get-Content "$d\tablet.txt") pull "/data/local/tmp/e$_.png" "$sp\e$_.png" 2>$null | Out-Null }
& $adb -s (Get-Content "$d\tablet.txt") shell 'rm /data/local/tmp/e*.png'
python -I -c "import sys
from PIL import Image
p=int(sys.argv[3]); box=[(0,0,400,640),(640,0,1280,400),None,(0,400,640,800)][p]; w,h=box[2]-box[0],box[3]-box[1]; n=5 if h>w else 3
o=Image.new('RGB',(n*(w+12),((10+n-1)//n)*(h+12)),(90,90,90))
for i in range(10): o.paste(Image.open(sys.argv[1]+'/e%d.png'%i).convert('RGB').crop(box),((i%n)*(w+12),(i//n)*(h+12)))
o.save(sys.argv[2])" $sp $Salida $Posicion
Remove-Item $sp -Recurse -Force
