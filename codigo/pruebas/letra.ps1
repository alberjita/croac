# Mide hasta donde puede crecer la letra en cada estilo y junta los dibujos (100 % arriba, maximo abajo) en una imagen por postura.
# No cambia el estilo ni la posicion que se esten usando.
param([Parameter(Mandatory)][string]$Salida, [int]$Caso = 0)
$d = (Resolve-Path "$PSScriptRoot\..\..\programa").Path; $s = (Get-Content "$d\tablet.txt").Trim(); $r = '/sdcard/Android/data/local.monitortablet/files'
& "$d\adb.exe" -s $s shell "logcat -c; am start -n local.monitortablet/.MainActivity --es orden medir --ei valor 2 >/dev/null 2>&1; for i in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do [ -f $r/10a2max.png ] && break; sleep 1; done; sleep 1; logcat -d -s MonitorTablet AndroidRuntime | grep -E 'letra |FATAL|Exception' | cut -c49-240"
$t = Join-Path $env:TEMP "croac-letra"; New-Item -ItemType Directory -Force $t, $Salida | Out-Null
& "$d\adb.exe" -s $s pull "$r/." $t | Out-Null; & "$d\adb.exe" -s $s shell "rm $r/*.png"
python -I -c "import sys
from PIL import Image
t,o,n=sys.argv[1:]
for k,(w,h) in {'v':(400,640),'a':(640,400)}.items():
    m=Image.new('RGB',(5*(w+8),4*(h+8)),(90,90,90))
    for i in range(10):
        for j,q in enumerate(('100','max')): m.paste(Image.open(f'{t}/{i+1}{k}{n}{q}.png').convert('RGB'),((i%5)*(w+8),(i//5*2+j)*(h+8)))
    m.save(f'{o}/letra-{k}{n}.png')" $t $Salida $Caso
Remove-Item $t -Recurse -Force
