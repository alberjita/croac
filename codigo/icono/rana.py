"""Dibuja el icono de Croac y lo guarda como croac.ico y croac.png: una silueta blanda, dos ojos y una sonrisa.
Con un argumento guarda ademas una hoja de muestra en esa ruta."""
from PIL import Image, ImageDraw, ImageFilter
import math, os, sys
S = 1024
VERDE, TINTA = (142, 214, 127), (22, 48, 34)
def rana(px):
    fino = px <= 32
    m = Image.new('L', (S, S), 0); d = ImageDraw.Draw(m)
    for x in (290, 734): d.ellipse((x - 178, 132, x + 178, 488), fill=255)
    d.rounded_rectangle((44, 344, 980, 916), 286, fill=255)
    m = m.filter(ImageFilter.GaussianBlur(34)).point(lambda v: max(0, min(255, (v - 118) * 13)))      # funde las curvas entre si
    im = Image.new('RGBA', (S, S), VERDE + (0,)); im.putalpha(m); d = ImageDraw.Draw(im)
    r = 76 if fino else 60
    for x in (282, 742): d.ellipse((x - r, 352 - r, x + r, 352 + r), fill=TINTA)
    w = 66 if fino else 40; a, b, cx, cy = 92, 58, 512, 560                                          # sonrisa de puntas redondas
    if fino: a, b = 112, 70
    for i in range(121):
        t = math.pi * i / 120; x, y = cx + a * math.cos(t), cy + b * math.sin(t); d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=TINTA)
    return im
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
imgs = [rana(s).resize((s, s), Image.LANCZOS) for s in sizes]
if __name__ == '__main__':
    aqui = os.path.dirname(os.path.abspath(__file__))
    imgs[-1].save(os.path.join(aqui, 'croac.ico'), sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
    rana(512).resize((512, 512), Image.LANCZOS).save(os.path.join(aqui, 'croac.png'), optimize=True)
    if len(sys.argv) > 1:
        o = Image.new('RGB', (1250, 560), (32, 32, 32)); ImageDraw.Draw(o).rectangle((0, 280, 1250, 560), fill=(243, 243, 243))
        for y in (12, 292):
            x = 14
            for i in reversed(imgs): o.paste(i, (x, y + 128 - i.height // 2), i); x += i.width + 22
            z = imgs[0].resize((160, 160), Image.NEAREST); o.paste(z, (x + 60, y + 48), z); z = imgs[3].resize((192, 192), Image.NEAREST); o.paste(z, (x + 250, y + 32), z)
        o.save(sys.argv[1])
