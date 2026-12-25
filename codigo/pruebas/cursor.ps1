# Gira por las cuatro posiciones y comprueba en cada una que se vea el cursor y donde.
$sp = "$env:TEMP\monitor-prueba"; New-Item -ItemType Directory -Force $sp | Out-Null
$d = (Resolve-Path "$PSScriptRoot\..\..\programa").Path; $adb = "$d\adb.exe"; $R = Split-Path $PSScriptRoot
$btn = @('360 40', '1240 40', '760 680', '600 440'); $size = @(@(800, 640), @(640, 800), @(800, 640), @(640, 800))
$pos = [int][regex]::Match((Get-Content "$d\registro.txt" -Encoding UTF8 | Select-String 'posicion' | Select-Object -Last 1).Line, 'posicion (\d)').Groups[1].Value
for ($k = 0; $k -lt 4; $k++) {
    $n = (Get-Content "$d\registro.txt").Count; $t = Get-Date
    & $adb -s (Get-Content "$d\tablet.txt") shell "input tap $($btn[$pos])"; $pos = ($pos + 1) % 4
    for ($i = 0; $i -lt 150; $i++) { if (@(Get-Content "$d\registro.txt" -Encoding UTF8 | Select-Object -Skip $n) -match 'video de') { break }; Start-Sleep -Milliseconds 100 }
    "giro a posicion ${pos}: $([math]::Round(((Get-Date) - $t).TotalSeconds, 1)) s"; Start-Sleep 1
    $m = [regex]::Match((Get-Content "$d\registro.txt" -Encoding UTF8 | Select-String 'video de' | Select-Object -Last 1).Line, 'en (-?\d+),(-?\d+)')
    $j = Start-Process "$R\build\Mover.exe" -ArgumentList "$($m.Groups[1].Value) $($m.Groups[2].Value) $($size[$pos][0]) $($size[$pos][1]) 3 1" -WindowStyle Hidden -PassThru
    Start-Sleep 2; & $adb -s (Get-Content "$d\tablet.txt") shell "screencap -p /data/local/tmp/k$pos.png"; [void]$j.WaitForExit(8000)
    & $adb -s (Get-Content "$d\tablet.txt") pull "/data/local/tmp/k$pos.png" "$sp\k$pos.png" 2>$null | Out-Null
}
& $adb -s (Get-Content "$d\tablet.txt") shell 'rm /data/local/tmp/k*.png'
python -I -c "import sys
from PIL import Image
for p in (0,1,2,3):
  im=Image.open(sys.argv[1]+'/k%d.png'%p).convert('RGB'); y0=640 if p==0 else 0; x0=640 if p==3 else 0; w=640 if p in (1,3) else 800
  if p==2 and sum(im.getpixel((700,30)))<700: im=im.rotate(180)
  r=[x for x in range(w) if im.getpixel((x0+x,y0+100))[0]>220 and im.getpixel((x0+x,y0+100))[1]<130]
  c=[x for x in range(w) if min(sum(im.getpixel((x0+x,y0+y))) for y in range(298,318))<200]
  print('posicion',p,'cuadro en',r[0] if r else None,'cursor en',c[0] if c else 'NO SE VE',im.size)" $sp
if ($env:GUARDAR) { Copy-Item "$sp\k3.png" $env:GUARDAR }; Remove-Item $sp -Recurse -Force
