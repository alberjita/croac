import math, struct, sys
from PIL import Image
# En la animacion el cursor va siempre 45 px a la derecha del borde izquierdo del cuadro: x = 355 (1 + sen 3t).
out = []
for i in range(10):
    d = open(f'{sys.argv[1]}/m{i}.raw', 'rb').read(); w, h = struct.unpack('<II', d[:8])
    im = Image.frombytes('RGBA', (w, h), d[len(d) - w * h * 4:]).convert('RGB')
    r = [x for x in range(800) if im.getpixel((x, 100))[0] > 220 and im.getpixel((x, 100))[1] < 130]
    c = [x for x in range(800) if min(sum(im.getpixel((x, y))) for y in range(298, 318)) < 200]
    if not r or not c: out.append('?'); continue
    s, k = r[-1] - 89, c[0] - 45
    a = [max(-1, min(1, v / 355 - 1)) for v in (s, k)]
    v = 355 * 3 * math.sqrt(max(0.02, 1 - a[1] ** 2))      # px por segundo en ese punto
    out.append(f'{abs(k - s)}px~{abs(k - s) / v * 1000:.0f}ms')
print('imagen por detras del cursor:', '  '.join(out))
