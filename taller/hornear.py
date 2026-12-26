"""Pasa las fotos de Blender a src/arte: python taller/hornear.py <velas> src/arte"""
import sys, os, glob
from PIL import Image
velas, sale = sys.argv[1:3]
os.makedirs(sale, exist_ok=True)
for f in glob.glob(velas + '/*_??.png'):
    Image.open(f).convert('RGBA').save(os.path.join(sale, os.path.basename(f)), optimize=True)
