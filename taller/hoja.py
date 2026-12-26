"""Hoja de muestras: monta cada vela sobre fondo claro y oscuro."""
import sys, os
from PIL import Image
d, salida = sys.argv[1], sys.argv[2]; alto = int(sys.argv[3]) if len(sys.argv) > 3 else 190
v = [x for x in ('palmatoria', 'botella', 'burbujas', 'columna', 'cumple', 'dinamita') if os.path.exists(f'{d}/{x}_c1.png')]
A, H = 290, 700; t = Image.new('RGB', (A * len(v), H * 2), 'white')
for f, (luz, fondo) in enumerate(((0, (222, 228, 236)), (1, (38, 44, 58)))):
    t.paste(fondo, (0, H * f, A * len(v), H * f + H))
    for i, x in enumerate(v):
        c = Image.open(f'{d}/{x}_c{luz}.png').convert('RGBA'); cx = A * i + A // 2; suelo = H * f + H - 20; ent = suelo - 8
        b = None
        if os.path.exists(f'{d}/{x}_b{luz}.png'):
            b = Image.open(f'{d}/{x}_b{luz}.png').convert('RGBA'); sobra = {'palmatoria': 12, 'botella': 13, 'columna': 10, 'cumple': 12, 'dinamita': 9}[x] * 2; ent = suelo - b.height + sobra
        corte = c.crop((0, 0, c.width, 24 + alto * 2 + 6))
        t.paste(corte, (cx - c.width // 2, ent - alto * 2 - 24), corte)
        if b: t.paste(b, (cx - b.width // 2, suelo - b.height), b)
t.save(salida)
