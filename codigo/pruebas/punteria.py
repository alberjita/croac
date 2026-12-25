"""Mide si el cursor de la tablet apunta donde debe en cada resolucion. Uso: python pruebas/punteria.py [75 90 100 ...]. Al acabar deja la que habia."""
import subprocess, sys, time, re, os, io
from PIL import Image
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); P = os.path.join(os.path.dirname(R), 'programa'); S = open(P + '/tablet.txt').read().strip(); CFG = P + '/config.ini'
adb = lambda *a: subprocess.run([P + '/adb.exe', '-s', S, *a], capture_output=True, stdin=subprocess.DEVNULL).stdout
original = open(CFG, encoding='utf-8').read(); fotos = []
def medir(z):
    if z: open(CFG, 'w', encoding='utf-8').write(re.sub(r'(?m)^resolucion=.*$', 'resolucion=%s' % z, original)); time.sleep(6)
    o = subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', R + '/pruebas/sitio.ps1'], capture_output=True, text=True).stdout
    w, h, x, y = map(int, re.search(r'(\d+)x(\d+) en (-?\d+),(-?\d+)', o).groups())
    for fx, fy in ((.25, .7), (.75, .25)):
        p = subprocess.Popen([R + '/build/pruebas/Punteria.exe', str(x), str(y), str(w), str(h), str(fx), str(fy), '5']); im = m = None
        for _ in range(9):          # hasta que la ventana de prueba se vea en la tablet
            time.sleep(.5); im = Image.open(io.BytesIO(adb('exec-out', 'screencap', '-p'))).convert('RGB'); q = im.load()
            m = [(i, j) for j in range(im.height) for i in range(im.width) if q[i, j][0] > 150 and q[i, j][2] > 150 and q[i, j][1] < 125 and abs(q[i, j][0] - q[i, j][2]) < 45]
            m = [t for t in m if any(max(abs(v - 90) for v in im.getpixel((min(im.width - 1, max(0, t[0] + a)), min(im.height - 1, max(0, t[1] + b))))) < 12 for a, b in ((0, 6), (6, 0), (0, -6), (-6, 0)))]
            if len(m) > 60: break
        p.wait()          # al terminar devuelve el raton a su sitio
        if len(m) < 60: print(z, w, h, 'no veo la cruz'); continue
        cx = (min(i for i, _ in m) + max(i for i, _ in m)) / 2; cy = (min(j for _, j in m) + max(j for _, j in m)) / 2
        fotos.append(im.crop((int(cx) - 110, int(cy) - 90, int(cx) + 130, int(cy) + 130)))
        print('%s %%  monitor %dx%d  cruz en %d,%d de la tablet' % (z, w, h, cx, cy))
try:
    for z in (sys.argv[1:] or [None]): medir(z)
finally: open(CFG, 'w', encoding='utf-8').write(original)
if fotos:
    o = Image.new('RGB', (len(fotos) * 250, 220))
    for k, f in enumerate(fotos): o.paste(f, (k * 250, 0))
    o = o.resize((o.width, o.height)); o.save(os.path.join(os.environ['TEMP'], 'punteria.png'))
