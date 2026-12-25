"""Dibuja el icono de Croac y lo guarda como croac.ico y croac.png."""
from PIL import Image, ImageDraw
import os
S = 1024
def frog(small):
    im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    dark, body, light, belly = (24, 92, 48), (88, 196, 84), (128, 222, 108), (214, 245, 178)
    e = lambda x, y, rx, ry, c: d.ellipse((x - rx, y - ry, x + rx, y + ry), fill=c)
    o = 34 if small else 24
    for x in (286, 738): e(x, 300, 178 + o, 178 + o, dark)           # contorno
    e(512, 590, 440 + o, 338 + o, dark)
    for x in (286, 738): e(x, 300, 178, 178, body)
    e(512, 590, 440, 338, body)
    e(512, 470, 330, 170, light); e(512, 540, 400, 190, body)          # brillo de la frente
    e(512, 790, 270, 118, belly)
    m = Image.new('L', (S, S), 0); ImageDraw.Draw(m).ellipse((72, 252, 952, 928), fill=255)
    im2 = im.copy(); ImageDraw.Draw(im2).rectangle((0, 0, S, 640), fill=0)
    for x in (286, 738):                                                # ojos
        e(x, 292, 128, 128, (255, 255, 255)); e(x + (10 if x < 512 else -10), 300, 78, 88, (18, 28, 22)); e(x + (-18 if x < 512 else -38), 262, 28, 28, (255, 255, 255))
    w = 40 if small else 28
    d.arc((262, 420, 762, 740), 22, 158, fill=dark, width=w)            # sonrisa
    if not small:
        for x in (466, 558): e(x, 520, 13, 10, dark)
        for x in (196, 828): e(x, 628, 56, 36, (255, 158, 140))
    return im
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
imgs = [frog(s <= 32).resize((s, s), Image.LANCZOS) for s in sizes]
here = os.path.dirname(os.path.abspath(__file__))
imgs[-1].save(os.path.join(here, 'croac.ico'), sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
imgs[-1].save(os.path.join(here, 'croac.png'))
sheet = Image.new('RGB', (900, 280), (32, 32, 32)); x = 10
for i in reversed(imgs): sheet.paste(i, (x, 12), i); x += i.width + 14
sheet.save(os.path.join(os.environ['TEMP'], 'rana_hoja.png'))
