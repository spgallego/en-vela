"""
Lo que sustituye al cursor: un mechero para encender y unos dedos que pellizcan la mecha para apagar.
El origen es la punta del cursor: la boca del mechero, o donde se juntan las yemas.

  blender -b --factory-startup -P extra/punteros/3d/manos3d.py -- <carpeta> <muestras> [mechero | mano]
"""
import sys, os, math, numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'taller'))
from comun3d import *
import openvdb

POSES = (0.0, 0.4, 0.75, 1.0)            # de abierta a cerrada


# ---- La mano: una función de distancia, como arcilla, convertida en malla -----------------

def une(a, b, k):                         # unión blanda
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def hueso(P, a, b, ra, rb):
    a = np.array(a, float); b = np.array(b, float); ab = b - a
    t = np.clip(((P - a) @ ab) / ab.dot(ab), 0, 1)
    return np.linalg.norm(P - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)


def dedo(P, puntos, radios, k=1.6):
    d = None
    for a, b, ra, rb in zip(puntos, puntos[1:], radios, radios[1:]):
        h = hueso(P, a, b, ra, rb); d = h if d is None else une(d, h, k)
    return d


def esqueleto(t):
    m = lambda a, b: tuple(np.array(a, float) * (1 - t) + np.array(b, float) * t)
    return dict(
        indice=[(52, 3, 15), m((28, 0, 28), (27, 0, 23)), m((10.5, -1, 23), (10.5, -1, 15.5)), m((1.5, -1.5, 13.5), (0.8, -1.5, 5.5))],
        pulgar=[(62, -5, -13), m((38, -11, -19), (37, -11, -17.5)), m((17, -8, -17.5), (17, -7, -13.5)), m((3.5, -4, -11.5), (1.6, -2.5, -5.6))],
        corazon=[(53, 11, 14), (31, 11, 15), (27.5, 9, 1.5), (38, 6, -4)],
        anular=[(56, 19, 11), (36, 20, 9), (34, 17, -4), (43, 13, -8)],
        menique=[(60, 26, 7), (44, 27, 2), (42.5, 23, -8), (50, 19, -10)])


def arcilla(t, paso=0.62):
    x = np.arange(-9, 112, paso); y = np.arange(-24, 40, paso); z = np.arange(-34, 42, paso)
    P = np.stack(np.meshgrid(x, y, z, indexing='ij'), -1)
    h = esqueleto(t)
    munieca = (86, 8, -1)
    palma = None
    for n, r in (('indice', 8.6), ('corazon', 9.0), ('anular', 8.6), ('menique', 7.8)):
        c = hueso(P, h[n][0], munieca, r, 11.5); palma = c if palma is None else une(palma, c, 5)
    palma = une(palma, hueso(P, (62, -5, -13), munieca, 9.5, 11.5), 7)
    palma = une(palma, hueso(P, munieca, (114, 9, -4), 11.2, 11.8), 5)
    palma = une(palma, hueso(P, (56, 10, 3), (74, 9, -2), 12.5, 13.0), 6)
    curvados = None
    for n, r in (('corazon', (8.0, 7.5, 6.9, 6.2)), ('anular', (7.5, 7.0, 6.4, 5.8)), ('menique', (6.6, 6.1, 5.6, 5.1))):
        c = dedo(P, h[n], r); curvados = c if curvados is None else une(curvados, c, 1.0)
    d = une(palma, curvados, 3.0)
    d = une(d, dedo(P, h['indice'], (8.6, 7.5, 6.6, 5.7)), 2.2)
    d = une(d, dedo(P, h['pulgar'], (10.6, 9.0, 7.9, 6.6)), 3.4)
    g = openvdb.FloatGrid(); g.copyFromArray(d.astype(np.float32))
    v, tri, cuad = g.convertToPolygons(0.0, 0.0)
    v = v * paso + np.array([x[0], y[0], z[0]])
    return v, cuad[:, ::-1]


def mano(e, t):
    v, c = arcilla(t)
    m = cera('guante', lineal('#FBF9F5'), hondo=1.6, brillo=0.75, Sheen_Weight=0.35)
    o = desde(e, 'mano', v, c, m)
    s = o.modifiers.new('liso', 'SMOOTH'); s.factor = 0.5; s.iterations = 4
    piezas = [o]
    # Puño de camisa y manga
    eje = np.array([1, 0.02, -0.10]); eje /= np.linalg.norm(eje); c0 = np.array([90, 8.2, -1.6])
    u = np.cross(eje, [0, 1, 0]); u /= np.linalg.norm(u); w = np.cross(eje, u)
    def funda(nombre, pr, mat):
        a = np.linspace(0, 2 * math.pi, 120, endpoint=False)
        q = np.array([[c0 + eje * L + r * (np.cos(t_) * u + np.sin(t_) * w) for t_ in a] for L, r in pr]); piezas.append(malla(e, nombre, q, mat))
    camisa = cera('camisa', lineal('#E9EDF3'), hondo=1.0, brillo=0.7)
    pano = material('pano', lineal('#2B3350'), Roughness=0.85, Sheen_Weight=0.5)
    funda('camisa', [(1, 11.2), (0, 13.6), (0.6, 14.6), (1.6, 14.9), (30, 15.2)], camisa)
    funda('manga', [(9, 14.6), (8, 16.4), (8.6, 17.4), (10, 17.8), (40, 19.4)], pano)
    piezas.append(esfera(e, 'gemelo', *(c0 + eje * 4.6 - w * 14.6 * np.sign(w[1]) * 1.0 + u * 2.5), 1.7, material('oro', lineal('#E3AE57'), Metallic=1.0, Roughness=0.2), n=24))
    return piezas


# ---- El mechero -------------------------------------------------------------------------

def mechero(e):
    acero = material('acero', lineal('#D5D7DB'), Metallic=1.0, Roughness=0.24)
    dentro = material('dentro', lineal('#B9BCC2'), Metallic=1.0, Roughness=0.36)
    oscuro = material('oscuro', lineal('#1B1C20'), Roughness=0.7)
    P = [caja(e, 'cuerpo', -13, 13, -6.5, 6.5, -52, -15.5, acero, 2.4),
         caja(e, 'vaso', -11.6, 11.6, -5.4, 5.4, -17, -11.5, dentro, 1.0),
         caja(e, 'chimenea', -7.0, 7.0, -4.2, 4.2, -13, -0.8, dentro, 1.3),
         caja(e, 'boca', -5.4, 5.4, -3.0, 3.0, -2, -0.6, oscuro, 0.4)]
    for i in range(3):
        for j in range(3 if i != 1 else 3):
            x = -4.2 + 4.2 * j; z = -3.6 - 3.3 * i
            a = np.linspace(0, 2 * math.pi, 28, endpoint=False)
            P.append(malla(e, 'ojal', np.array([[(x + q * math.cos(t), -4.32, z + q * math.sin(t)) for t in a] for q in (1.15, 0.01)]), oscuro))
    # Ruedecilla
    a = np.linspace(0, 2 * math.pi, 96, endpoint=False); r = 3.1 + 0.22 * np.sign(np.sin(a * 24))
    P.append(malla(e, 'rueda', np.array([[(9.4 + q * math.cos(t), y, -9.2 + q * math.sin(t)) for t, q in zip(a, r * k)] for y, k in ((-2.4, .01), (-2.4, 1), (2.4, 1), (2.4, .01))]), dentro, suave=False))
    # Tapa abierta hacia la derecha
    tapa = [caja(e, 'tapa', 0, 26, -6.5, 6.5, 0.4, 15.5, acero, 2.4)]
    for o in tapa:
        g = math.radians(118); o.rotation_euler = (0, g, 0)
        # bisagra en la esquina superior derecha del cuerpo
        c = np.array([13 - 13, 0, 7.95]);                               # centro de la tapa cerrada respecto a la bisagra (-13)
        x, z = -13.0, 7.95
        o.location = ((12.4 + x * math.cos(g) + z * math.sin(g)) * E, 0, (-15.4 - x * math.sin(g) + z * math.cos(g)) * E)
    a = np.linspace(0, 2 * math.pi, 24, endpoint=False)
    P.append(malla(e, 'bisagra', np.array([[(13.2 + q * math.cos(t), y, -15.6 + q * math.sin(t)) for t in a] for y, q in ((-5.6, .01), (-5.6, 1.5), (5.6, 1.5), (5.6, .01))]), dentro))
    return P + tapa


def girar(e, piezas, grados, escala=1.0):
    v = bpy.data.objects.new('giro', None); e.collection.objects.link(v)
    for p in piezas: p.parent = v
    v.rotation_euler = (0, math.radians(grados), 0); v.scale = (escala,) * 3


if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    destino, muestras, cuales = a[0], int(a[1]), a[2:] or ['mechero', 'mano']
    os.makedirs(destino, exist_ok=True)
    for q in cuales:
        if q == 'mechero':
            e = escena(muestras); girar(e, mechero(e), -20); camara(e, 80, 22, 58, 12); fotografiar(e, destino + '/mechero.png'); continue
        for k, t in enumerate(POSES):
            e = escena(muestras); girar(e, mano(e, t), 24); camara(e, 160, 45, 75, 65)
            fotografiar(e, '%s/%s%d.png' % (destino, q, k))
