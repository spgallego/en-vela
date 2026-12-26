"""
Las velas modeladas. Cada una son dos piezas:
  cuerpo  la cera, fotografiada entera (400 unidades) desde la mecha hacia abajo; la app enseña el trozo que toca
  base    el candelero, la botella... con un hueco donde va la vela
y dos fotos de cada pieza: apagada (0) y con la luz de la llama (1).

  blender -b --factory-startup -P taller/velas3d.py -- <carpeta> <muestras> [vela ...]
"""
import sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun3d import *

LARGO = 412
rng = np.random.default_rng(5)
paso = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))


def boca(R, hondo=1.6, labio=1.3):
    """Perfil de una vela usada: charco hundido, labio redondo y costado."""
    p = [(0, -hondo), (R * 0.45, -hondo), (R * 0.72, -hondo * 0.8), (R - labio * 1.3, -0.1), (R - labio * 0.7, 0.25), (R - labio * 0.2, -0.2), (R, -labio * 1.2)]
    c = curva(p, 60)
    r, z = perfil([(R, -labio * 1.2), (R, -LARGO)], 0.7)
    return np.concatenate([np.maximum(c[:, 0], 0), r[1:]]), np.concatenate([c[:, 1], z[1:]])


def goterones(lista):
    """Regueros de cera: (giro, largo, media anchura, grosor)."""
    def f(G, R, Z):
        s = -Z; extra = np.zeros_like(R)
        for g0, largo, an, gr in lista:
            d = (G - g0 + math.pi) % (2 * math.pi) - math.pi
            gota = np.exp(-((s - largo + an * 11 * 0.7) / (an * 11 * 0.75)) ** 2)      # la punta, más gorda
            a = an * (0.72 + 0.10 * np.sin(s * 0.09 + g0 * 5) + 0.42 * gota)
            corte = np.sqrt(np.clip(1 - np.clip((s - (largo - an * 9)) / (an * 9), 0, 1) ** 2, 0, 1))
            alto = gr * (0.62 + 0.55 * gota) * corte * paso(-0.6, 2.5, s) * np.clip(1 - (d / np.maximum(a * np.maximum(corte, 0.05), 1e-3)) ** 2, 0, 1) ** 0.62
            extra = np.maximum(extra, alto) + 0.12 * np.minimum(extra, alto)
        return R + extra * (R > 0.5 * R.max())
    return f


# ---- Cuerpos: el origen es el centro de la cara de arriba -------------------------------

def cuerpo_palmatoria(e):
    r, z = boca(10.5)
    m = cera('miel', lineal('#F3D9A0'), hondo=7)
    torno(e, 'cuerpo', r, z, m, radio=goterones([(-0.55, 74, .30, 2.9), (0.10, 128, .26, 3.1), (0.72, 46, .30, 2.6), (1.25, 104, .28, 2.9), (-1.15, 150, .27, 2.7),
                                                 (0.42, 22, .30, 2.0), (-0.22, 34, .28, 2.2), (2.2, 90, .3, 2.7), (-2.3, 60, .3, 2.7), (3.0, 120, .3, 2.7), (-1.62, 40, .3, 2.5)]))


def cuerpo_botella(e):
    r, z = boca(9.8)
    m = cera('marfil', lineal('#F6EFE0'), hondo=7)
    torno(e, 'cuerpo', r, z, m, radio=goterones([(-0.95, 118, .34, 3.2), (-0.30, 40, .34, 2.8), (0.25, 170, .30, 3.4), (0.85, 78, .32, 3.0), (1.45, 200, .32, 3.0), (-1.5, 60, .34, 2.9), (2.6, 90, .3, 3), (-2.5, 90, .3, 3)]))


COLORES = ['#FF9DB0', '#FFC08A', '#FFE07A', '#9BE0B4', '#93C6F7', '#BCA4F2']


def cuerpo_burbujas(e):
    z = 0.0; radios = []
    k = 0
    while z > -LARGO - 30:
        R = [19, 22.5, 17, 21, 23.5, 18, 20][k % 7]
        m = cera('b%d' % k, lineal(COLORES[k % 6]), hondo=8, brillo=0.22, Coat_Weight=0.35, Coat_Roughness=0.08)
        if k == 0:
            # La de arriba tiene su hoyito, ya gastado por la llama
            a = np.linspace(0.42, math.pi, 90)
            c = curva([(0, -2.2), (3.6, -2.0), (6.2, -0.6), (R * math.sin(0.40), 0.0), (R * math.sin(0.46), -0.5)], 40)
            zc = -R * math.cos(0.42)
            r_ = np.concatenate([np.maximum(c[:, 0], 0), R * np.sin(a[3:])]); z_ = np.concatenate([c[:, 1], zc + R * np.cos(a[3:])])
            torno(e, 'b0', r_, z_, m, n=160)
        else:
            zc = z - R * 0.80 
            esfera(e, 'b%d' % k, 0, 0, zc, R, m, n=80)
        z = zc - R * 0.80
        k += 1


def marmol(nombre):
    return cera(nombre, lineal('#F5F0E8'), hondo=1.5, brillo=0.36)


def cuerpo_columna(e):
    m = marmol('alabastro')
    # Hoyo de la mecha en el ábaco
    c = curva([(0, -1.8), (5, -1.7), (8.5, -0.5), (10, 0.15), (11.5, -0.1)], 40)
    torno(e, 'hoyo', np.maximum(c[:, 0], 0), c[:, 1], m, n=96)
    caja(e, 'abaco', -25, 25, -15, 15, -4.6, -0.12, m, 1.1)
    caja(e, 'banda', -19, 19, -13.2, 13.2, -11, -4.4, m, 0.8)
    for lado in (-1, 1):
        a = np.linspace(0, 2 * math.pi, 72)
        x0, z0 = lado * 18.5, -13.6
        # El rollo, y su espiral por delante
        cil = np.array([[(x0 + 8.0 * math.cos(t), y, z0 + 8.0 * math.sin(t)) for t in a[:-1]] for y in (-13.4, 13.4)])
        malla(e, 'rollo', cil, m)
        tapa = np.array([[(x0 + q * math.cos(t), -13.4 - 0.0 * q, z0 + q * math.sin(t)) for t in a[:-1]] for q in (0.01, 8.0)])
        malla(e, 'tapa', tapa, m)
        g = np.linspace(0, 2.6 * 2 * math.pi, 180); q = 7.7 * np.exp(-g * 0.115)
        tubo(e, 'voluta', np.stack([x0 - lado * q * np.sin(g) * 1.0, np.full_like(g, -13.6), z0 + q * np.cos(g)], 1), np.linspace(1.35, 0.8, 180), m)
        esfera(e, 'ojo', x0, -13.8, z0, 1.7, m, n=24)
    r, z = perfil([(15.2, -10), (16.8, -14), (17.4, -16), (16.4, -18.2)], 0.5)
    torno(e, 'equino', r, z, m, radio=lambda G, R, Z: R + 0.5 * np.abs(np.sin(G * 9)))
    tubo(e, 'aro', [(16.2 * math.sin(t), -16.2 * math.cos(t), -20.4) for t in np.linspace(0, 2 * math.pi, 120)], 1.4, m)
    r, z = perfil([(15.0, -20), (15.0, -LARGO)], 1.0)
    def estrias(G, R, Z):
        f = (G * 16 / (2 * math.pi) + 0.5) % 1 * 2 - 1
        ent = paso(-21.5, -26, Z)
        return R - 2.9 * np.sqrt(np.clip(1 - (f / 0.86) ** 2, 0, 1)) * ent
    torno(e, 'fuste', r, z, m, n=432, radio=estrias)


def cuerpo_cumple(e):
    r, z = boca(8.6, 1.3, 1.1)
    m = cera('rayas', vertices=True, hondo=4.5, brillo=0.25, Coat_Weight=0.3, Coat_Roughness=0.1)
    A, B = np.array(lineal('#FFFDF8')), np.array(lineal('#F0567A'))
    fase = lambda G, Z: (G / (2 * math.pi) * 2 + Z / 26) % 1
    def tinte(G, R, Z):
        k = paso(0.0, 0.035, fase(G, Z)) * paso(0.46, 0.425, fase(G, Z)) * paso(6.4, 7.6, R)
        return A + (B - A) * k[..., None]
    torno(e, 'cuerpo', r, z, m, n=320, tinte=tinte, radio=lambda G, R, Z: R + (R > 8) * 0.55 * np.abs(np.sin(fase(G, Z) * 2 * math.pi)))


def cuerpo_dinamita(e, prendida=False):
    m = material('mecha', vertices=True, Roughness=0.85, Sheen_Weight=0.4)
    A, B, C = np.array(lineal('#D9C197')), np.array(lineal('#8E7147')), np.array(lineal('#2A2320'))
    r, z = perfil([(0, 0.6), (1.6, 0.5), (2.5, -0.6), (2.6, -2), (2.6, -LARGO)], 0.35)
    hebra = lambda G, Z: np.abs(np.sin(G * 1.5 + Z * 0.62))
    def tinte(G, R, Z):
        c = B + (A - B) * paso(0.05, 0.75, hebra(G, Z))[..., None]
        return c + (C - c) * (paso(-9, -1.5, Z) * 0.92)[..., None]                # la punta, chamuscada
    torno(e, 'cuerpo', r, z, m, n=64, tinte=tinte, radio=lambda G, R, Z: R * (0.86 + 0.30 * hebra(G, Z)))


# ---- Bases: el origen es donde entra la vela --------------------------------------------

LATON = dict(color=lineal('#E3AE57'), Metallic=1.0, Roughness=0.20)


def base_palmatoria(e):
    m = material('laton', **LATON)
    r, z = perfil([tuple(p) for p in curva([(11.6, -14), (11.8, -2), (12.2, 0.4), (13.4, 1.0), (14.2, 0.0), (13.4, -1.6), (12.9, -6), (13.4, -10), (15.5, -13), (22, -15.6), (30, -15.8), (36, -13.4), (38.6, -11.4), (39.6, -11.8), (39.2, -13.2), (35, -17), (28, -19.6), (25, -20.4), (25, -21.5), (0, -21.5)], 260)], 0.5)
    torno(e, 'plato', np.maximum(r, 0), z, m, n=256)
    t = np.linspace(0, 2 * math.pi, 90)
    tubo(e, 'asa', np.stack([46.5 + 8.4 * np.cos(t), np.zeros_like(t), -10.5 + 8.4 * np.sin(t)], 1), 1.75, m)
    tubo(e, 'dedo', curva([(36, 0, -12), (42, 0, -2.4), (48, 0, -0.6), (54, 0, -2.6)], 40), np.linspace(2.0, 1.5, 41)[:len(curva([(36, 0, -12), (42, 0, -2.4), (48, 0, -0.6), (54, 0, -2.6)], 40))], m)
    # Un poco de cera caída en el plato
    esfera(e, 'gota', -20, -14, -15.2, 7.5, cera('caida', lineal('#F0DDB0')), n=40, plano=0.22)


def base_botella(e):
    v = material('vidrio', lineal('#1F4A2C'), Roughness=0.06, Transmission_Weight=0.35, IOR=1.5, Coat_Weight=0.6, Coat_Roughness=0.03)
    p = curva([(0, 0.2), (8.5, 0.2), (11.4, 0.0), (12.6, -1.4), (12.8, -4.6), (12.0, -6.8), (11.2, -8.5), (11.1, -20), (12.4, -30), (18, -39), (26.5, -47), (31.2, -56), (32.4, -66), (32.4, -96), (32.4, -112), (30.8, -115.4), (26, -116.6), (0, -116.6)], 420)
    torno(e, 'botella', np.maximum(p[:, 0], 0), p[:, 1], v, n=256)
    # Etiqueta
    g = np.linspace(-1.05, 1.05, 80); zz = np.linspace(-68, -98, 30)
    G, Z = np.meshgrid(g, zz)
    papel = material('papel', lineal('#F1E6CE'), Roughness=0.8)
    malla(e, 'etiqueta', np.stack([32.75 * np.sin(G), -32.75 * np.cos(G), Z], -1)[:, ::-1], papel, cerrada=False)
    tinta = material('tinta', lineal('#7A2B22'), Roughness=0.7)
    # Una luna menguante: la noche en vela
    a = np.linspace(-0.62 * math.pi, 0.62 * math.pi, 40)
    fuera = np.stack([8 * np.cos(a + math.pi), 8 * np.sin(a + math.pi)], 1); x1 = fuera[0][0]; b = np.linspace(-0.44 * math.pi, 0.44 * math.pi, 40)
    dentro = np.stack([x1 - 6.0 * np.cos(b) + 6.0 * math.cos(0.44 * math.pi), 8 * math.sin(0.62 * math.pi) * -np.sin(b) / math.sin(0.44 * math.pi)], 1)
    gr = np.stack([fuera, dentro], 0) + np.array([1.5, -83])
    malla(e, 'luna', np.stack([gr[..., 0], -np.sqrt(np.maximum(33.05 ** 2 - gr[..., 0] ** 2, 0)), gr[..., 1]], -1), tinta, cerrada=False)
    # La cera que ha ido cayendo por el cuello
    w = cera('marfil', lineal('#F6EFE0'), hondo=6)
    def sobre(rz):                                         # radio del vidrio a esa altura
        i = np.argsort(p[14:, 1]); return np.interp(rz, p[14:, 1][i], p[14:, 0][i])
    z = np.linspace(2.4, -78, 230)
    def chorreo(G, R, Z):
        s = -Z; ex = np.full_like(R, -1.2)
        for g0, largo, an, gr_ in [(-1.25, 44, .30, 3.4), (-0.62, 70, .27, 3.8), (-0.12, 33, .32, 3.4), (0.42, 58, .29, 3.9), (0.95, 26, .30, 3.2), (1.42, 62, .28, 3.6), (2.3, 40, .4, 3), (-2.3, 40, .4, 3), (3.1, 50, .4, 3)]:
            d = (G - g0 + math.pi) % (2 * math.pi) - math.pi
            rl = np.maximum(sobre(-np.clip(s, 5, 112)), 11); a = an * 14 / rl * (0.9 + 0.5 * np.exp(-((s - largo + 5) / 5) ** 2))
            corte = np.sqrt(np.clip(1 - np.clip((s - (largo - 6)) / 6, 0, 1) ** 2, 0, 1))
            h = (gr_ + 1.2) * corte * np.clip(1 - (d / np.maximum(a * np.maximum(corte, .05), 1e-3)) ** 2, 0, 1) ** 0.6 - 1.2
            ex = np.maximum(ex, h)
        cuello = (3.0 + 1.2) * paso(11, 5, s + 2.0 * np.sin(G * 3 + 1)) - 1.2
        return np.maximum(sobre(-np.clip(s, 1.2, 112)), 11.0) + np.maximum(ex, cuello)
    r0 = np.full_like(z, 12.0)
    torno(e, 'chorreo', r0, z, w, n=320, radio=chorreo)
    r, zt = perfil([tuple(q) for q in curva([(9.0, -2), (9.6, 2.2), (11.5, 3.2), (14.0, 2.8), (15.4, 1.2), (15.2, -2)], 40)], 0.4)
    torno(e, 'corona', r, zt, w, n=160, radio=lambda G, R, Z: R + 0.35 * np.sin(G * 5) * (R > 12))


def base_columna(e):
    m = marmol('marmol')
    c = curva([(14.6, 1), (15.2, -0.6), (18.2, -1.0), (19.6, -3.0), (18.4, -5.2), (16.8, -6.0), (16.6, -8.0), (18.6, -9.2), (22.4, -9.4), (24.0, -12), (22.6, -14.8), (20, -15.2)], 140)
    torno(e, 'toros', c[:, 0], c[:, 1], m)
    caja(e, 'plinto', -26, 26, -21, 21, -21.5, -15, m, 0.9)


def base_cumple(e):
    # Papel plisado
    pap = material('papel', lineal('#58C4BE'), Roughness=0.6)
    r, z = perfil([(0, -58), (21.5, -58), (22.5, -57), (30.5, -28), (30.9, -27.4), (29.8, -27)], 0.6)
    torno(e, 'papel', r, z, pap, n=480, radio=lambda G, R, Z: R - 1.5 * np.abs(((G * 26 / (2 * math.pi)) % 1) * 2 - 1) * paso(18, 22, R))
    biz = material('bizcocho', lineal('#C98A4B'), Roughness=0.9)
    esfera(e, 'bizcocho', 0, 0, -29, 28.2, biz, n=50, plano=0.28)
    # Crema en espiral
    crema = cera('crema', lineal('#FFF1DE'), hondo=4, brillo=0.42)
    zz = np.linspace(2.2, -29, 260)
    def rizo(G, R, Z):
        t = np.clip(-Z / 29, 0, 1)
        env = 9.6 + 21.5 * t ** 0.62
        f = (Z / 9.6 - G / (2 * math.pi)) % 1
        return env - 3.6 + 4.4 * np.sqrt(np.clip(1 - (2 * f - 1) ** 2, 0, 1)) + 0.45 * np.cos(G * 14 + Z * 1.2)
    torno(e, 'crema', np.full_like(zz, 20.), zz, crema, n=420, radio=rizo)
    # Virutas de colores
    k = 0
    for i in range(170):
        g = rng.uniform(-1.5, 1.5); h = -rng.uniform(4, 27); R = rizo(np.array(g), 0, np.array(h)) + 0.35
        c = np.array([R * math.sin(g), -R * math.cos(g), h]); d = rng.normal(size=3); nrm = np.array([math.sin(g), -math.cos(g), 0.35]); nrm /= np.linalg.norm(nrm)
        d -= nrm * d.dot(nrm); d /= np.linalg.norm(d)
        if i % 5: continue
        mm = material('v%d' % i, lineal(['#F0567A', '#FFC53D', '#4DB6E8', '#7BC96F', '#A77BE0'][k % 5]), Roughness=0.35); k += 1
        q = np.linspace(-1.9, 1.9, 9)
        tubo(e, 'viruta', c + q[:, None] * d, 0.85 * np.sqrt(np.clip(1 - (q / 2.05) ** 4, 0, 1)), mm, n=12)


def base_dinamita(e):
    rojo = cera('rojo', lineal('#D22B22'), hondo=1.2, brillo=0.42)
    tapa = material('tapa', lineal('#E9D3A8'), Roughness=0.8)
    negro = material('cinta', lineal('#2B2B2E'), Roughness=0.45)
    S = 10.6
    for x, y, sube in ((-S - 1.2, 5, -7), (S + 1.2, 5, -7), (0, -8, 0)):
        c = curva([(S * .8, sube), (S * .93, sube - .3), (S, sube - 1.6), (S, sube - 3)], 20)
        r, z = perfil([(S, sube - 3), (S, -70)], 1.2)
        torno(e, 'cartucho', np.concatenate([c[:, 0], r]), np.concatenate([c[:, 1], z]), rojo, x=x, y=y, n=128)
        r, z = perfil([(0, sube - 1.1), (S * .82, sube - 1.1), (S * .82, sube)], 0.5)
        torno(e, 'tapa', r, z, tapa, x=x, y=y, n=96)
    # Cinta que abraza los tres
    def lazo(z0, z1):
        a = np.linspace(0, 2 * math.pi, 361)[:-1]; ancho = S + 0.5
        pts = [max((np.dot((math.cos(t), math.sin(t)), (x, y)) for x, y in ((-S - 1.2, 5), (S + 1.2, 5), (0, -8)))) + ancho for t in a]
        d = np.array(pts); dd = np.gradient(d, a)
        xy = np.stack([d * np.cos(a) - dd * np.sin(a), d * np.sin(a) + dd * np.cos(a)], 1)
        malla(e, 'cinta', np.stack([np.concatenate([xy, np.full((360, 1), h)], 1) for h in np.linspace(z0, z1, 6)]), negro)
    lazo(-14, -20); lazo(-56, -62)
    # Etiqueta con sus letras
    blanco = material('etiqueta', lineal('#F7EEDC'), Roughness=0.7)
    G, Z = np.meshgrid(np.linspace(-1.25, 1.25, 60), np.linspace(-26, -50, 12))
    malla(e, 'etiqueta', np.stack([(S + .25) * np.sin(G), -8 - (S + .25) * np.cos(G), Z], -1)[:, ::-1], blanco, cerrada=False)
    t = bpy.data.curves.new('tnt', 'FONT'); t.body = 'TNT'; t.size = 1.12; t.extrude = 0.02; t.offset = 0.022; t.align_x = 'CENTER'; t.align_y = 'CENTER'
    o = bpy.data.objects.new('tnt', t); e.collection.objects.link(o); o.data.materials.append(negro)
    o.location = (0, (-8 - S - 0.6) * E, -38 * E); o.rotation_euler = (math.pi / 2, 0, 0); o.scale = (0.80, 1.25, 1)


# nombre: (media anchura del cuerpo, radio de la cera, media anchura de la base, hasta dónde baja la base, altura por encima de la entrada)
VELAS = {
    'palmatoria': (16, 10.5, 60, 21.5, 6),
    'botella': (15, 9.8, 36, 116.6, 7),
    'burbujas': (27, 20, 0, 0, 0),
    'columna': (32, 15, 32, 21.5, 4),
    'cumple': (12, 8.6, 35, 58, 6),
    'dinamita': (5, 2.6, 27, 70, 3),
}

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]
    destino, muestras, cuales = a[0], int(a[1]), a[2:] or list(VELAS)
    os.makedirs(destino, exist_ok=True)
    for v in cuales:
        medio, R, mbase, fondo, sobra = VELAS[v]
        for luz in (0, 1):
            e = escena(muestras); globals()['cuerpo_' + v](e); camara(e, medio * 2, 12, 400)
            if luz and v != 'dinamita': llama(e, 27)
            if luz and v == 'dinamita': llama(e, 5, 0.08)
            fotografiar(e, '%s/%s_c%d.png' % (destino, v, luz))
            if not mbase: continue
            # Lo que asoma por abajo es el borde de delante de la base
            e = escena(muestras); globals()['base_' + v](e)
            borde = {'palmatoria': 25, 'botella': 27, 'columna': 21, 'cumple': 22, 'dinamita': 19}[v]
            abajo = fondo * math.cos(INCL) + borde * math.sin(INCL)
            camara(e, mbase * 2, sobra + 6, round(abajo))
            r, z = perfil([(0, 200), (R, 200), (R, -30 if v != 'dinamita' else 0)], 8)
            torno(e, 'hueco', r, z, material('hueco')).is_holdout = True
            if luz: llama(e, 58, 0.45 if v != 'dinamita' else 0.25)
            fotografiar(e, '%s/%s_b%d.png' % (destino, v, luz))
            print('BASE', v, 'alto', sobra + 6 + round(abajo), 'entrada a', round(abajo), 'del suelo')
