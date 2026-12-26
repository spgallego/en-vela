"""Pasa las fotos de Blender a src/arte: python taller/hornear.py <velas> <manos> src/arte"""
import sys, os, glob, math
import numpy as np
from PIL import Image, ImageFilter
velas, manos, sale = sys.argv[1:4]
os.makedirs(sale, exist_ok=True)
for f in glob.glob(velas + '/*_??.png'):
    Image.open(f).convert('RGBA').save(os.path.join(sale, os.path.basename(f)), optimize=True)

ESCALA, AIRE = 0.72, 6                         # tamaño respecto al modelo, y margen para la sombra (unidades)
def prepara(f, ox, oy, manga):
    i = np.asarray(Image.open(f).convert('RGBA')).astype(float) / 255
    h, w = i.shape[:2]; y, x = np.mgrid[0:h, 0:w]; x = x / 2 - ox; y = y / 2 - oy
    if manga:                                  # la manga se desvanece
        d = x * math.cos(math.radians(24)) + y * math.sin(math.radians(24)); t = np.clip((134 - d) / 30, 0, 1); i[..., 3] *= t * t * (3 - 2 * t)
    i[..., :3] *= i[..., 3:]                   # premultiplicado para reducir sin halos
    t = (round(w * ESCALA), round(h * ESCALA)); c = [Image.fromarray(i[..., k].astype(np.float32)).resize(t, Image.LANCZOS) for k in range(4)]
    p = AIRE * 2; g = np.zeros((t[1] + 2 * p, t[0] + 2 * p, 4)); g[p:-p, p:-p] = np.clip(np.stack([np.asarray(q) for q in c], -1), 0, 1)
    s = np.asarray(Image.fromarray((g[..., 3] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4.5))).astype(float) / 255 * 0.42
    s = np.roll(s, (5, 1), (0, 1)); a = g[..., 3] + s * (1 - g[..., 3])
    rgb = g[..., :3] / np.maximum(a, 1e-4)[..., None]
    return Image.fromarray((np.clip(np.concatenate([rgb, a[..., None]], -1), 0, 1) * 255 + .5).astype(np.uint8))
for k in range(4): prepara(f'{manos}/mano{k}.png', 15, 45, True).save(f'{sale}/mano{k}.png', optimize=True)
prepara(f'{manos}/mechero.png', 28, 22, False).save(f'{sale}/mechero.png', optimize=True)
print('mano', (15 * ESCALA + AIRE, 45 * ESCALA + AIRE), 'mechero', (28 * ESCALA + AIRE, 22 * ESCALA + AIRE), sum(os.path.getsize(f) for f in glob.glob(sale + '/*')) // 1024, 'KB')
