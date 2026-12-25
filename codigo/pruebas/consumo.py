"""Mide cuanto gasta la tablet con cada ajuste de video. Uso: python pruebas/consumo.py [segundos]  (tapa el monitor de la tablet con una animacion)"""
import subprocess, sys, time, re, os, statistics as st
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); P = os.path.join(os.path.dirname(R), 'programa'); S = open(P + '/tablet.txt').read().strip()
SEG = int(sys.argv[1]) if len(sys.argv) > 1 else 11
CFG = P + '/config.ini'; original = open(CFG, encoding='utf-8').read()
def pon(**k):
    t = original
    for a, b in k.items(): t = re.sub(r'(?m)^%s=.*$' % a, '%s=%s' % (a, b), t) if re.search(r'(?m)^%s=' % a, t) else t.rstrip() + '\n%s=%s\n' % (a, b)
    open(CFG, 'w', encoding='utf-8').write(t)
def medir():
    n = SEG * 3
    o = subprocess.run([P + '/adb.exe', '-s', S, 'shell', 'head -1 /proc/stat; for i in $(seq %d); do cat /sys/class/power_supply/battery/current_now; sleep 0.3; done; head -1 /proc/stat' % n], capture_output=True, text=True, stdin=subprocess.DEVNULL).stdout.split('\n')
    c = [list(map(int, l.split()[1:9])) for l in o if l.startswith('cpu')]; d = [b - a for a, b in zip(*c)]; ma = [int(l) / 1000 for l in o if re.fullmatch(r'-?\d+', l.strip())]
    return st.mean(ma), 100 * (1 - (d[3] + d[4]) / sum(d))
def carga(fps, seg):
    m = re.findall(r'video de \S+ en (-?\d+),(-?\d+)', open(P + '/registro.txt', encoding='utf-8').read())[-1]
    return subprocess.Popen([R + '/build/pruebas/Carga.exe', m[0], m[1], '1000', '1200', str(seg), str(fps)])
base = dict(cuadros=120, calidad=24, resolucion=100, pulso=1, brillo=40, sonido=1)
casos = [('120 fps, 24 Mb/s', {}, 120), ('Rapido: 60 fps, 16 Mb/s', dict(cuadros=60, calidad=16), 120), ('Ahorro: 30 fps, 8 Mb/s, 75 %', dict(cuadros=30, calidad=8, resolucion=75), 120),
         ('imagen quieta', dict(cuadros=60, calidad=16), 0), ('quieta y sin sonido', dict(cuadros=60, calidad=16, sonido=0), 0), ('quieta, sin sonido, brillo 20 %', dict(cuadros=60, calidad=16, sonido=0, brillo=20), 0)]
r = {n: [] for n, _, _ in casos}
try:
    for vuelta in (casos, casos[::-1]):
        for n, k, f in vuelta:
            pon(**{**base, **k}); time.sleep(3); q = carga(f, SEG + 6); time.sleep(3); r[n].append(medir()); q.kill(); q.wait()
finally: open(CFG, 'w', encoding='utf-8').write(original)
b = st.mean(x[0] for x in r[casos[0][0]])
for n, _, _ in casos: print('%-28s bateria %5.0f mA (%s)  ahorro %4.0f mA   procesador %4.1f %%' % (n, st.mean(x[0] for x in r[n]), ' / '.join('%.0f' % x[0] for x in r[n]), st.mean(x[0] for x in r[n]) - b, st.mean(x[1] for x in r[n])))
