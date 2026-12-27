"""La música y los ruidos del vídeo, sintetizados aquí: sin grabaciones ni licencias de nadie.

    python sonido.py golpes.json mezcla.wav

golpes.json sale de exportar.mjs --golpes: dice en qué fotograma pasa cada cosa, y aquí se le pone nota.
Re mayor, 112,5 pulsos por minuto: un pulso son 32 fotogramas. Necesita numpy y scipy.
"""
import json
import sys
from functools import cache

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, fftconvolve, sosfilt

R = 48000
datos = json.load(open(sys.argv[1], encoding="utf8"))
FPS, N = datos["fps"], round(datos["frames"] / datos["fps"] * R)
G = datos["golpes"]
F = {g["que"]: g["f"] for g in G if g["que"] not in ("muesca", "salto", "prende", "tecla")}
azar = np.random.default_rng(7)
COMPAS, PULSO = 128, 32

NOTAS = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
hz = lambda n: 440 * 2 ** ((NOTAS[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)
db = lambda v: 10 ** (v / 20)
tiempo = lambda s: np.arange(int(s * R)) / R


def filtro(x, tipo, corte, orden=2):
    return sosfilt(butter(orden, corte, tipo, fs=R, output="sos"), x, axis=0)


def ruido(s):
    return azar.standard_normal(int(s * R))


# ---- Instrumentos: cada uno devuelve una nota en mono ----
def modos(f0, lista, s, golpe=0.0, corte=3000):
    t = tiempo(s)
    y = sum(a * np.sin(2 * np.pi * f0 * r * t) * np.exp(-t / d) for r, a, d in lista if f0 * r < 18000)
    if golpe:
        g = ruido(s) * np.exp(-t / .004)
        y = y + golpe * filtro(g, "lowpass", corte)
    return y * np.minimum(1, t / .0012)


@cache
def marimba(n, s=1.6):
    f = hz(n)
    d = .55 * (262 / f) ** .55
    return modos(f, [(1, 1, d), (3.98, .22, d * .28), (10.1, .06, d * .1)], s, .16, 2400)


@cache
def campanita(n, s=2.6):
    f = hz(n)
    return modos(f, [(1, 1, .75), (2.0, .10, .5), (3.01, .16, .3), (5.42, .07, .12)], s, .05, 6000)


@cache
def piano(n, s=4.0, fuerza=.6):
    f, t = hz(n), tiempo(s)
    y = np.zeros_like(t)
    for desafina in (-.5, .6):
        g = f * 2 ** (desafina / 1200)
        for k in range(1, 15):
            fk = g * k * np.sqrt(1 + .00035 * k * k)
            if fk > 9000:
                break
            a = abs(np.sin(np.pi * k / 7.3)) / k ** (1.75 - .5 * fuerza)
            d = 1.7 * (220 / f) ** .45 / (1 + .32 * (k - 1))
            y += a * np.sin(2 * np.pi * fk * t + k * desafina) * (.72 * np.exp(-t / (d * .45)) + .28 * np.exp(-t / (d * 1.8)))
    fieltro = filtro(ruido(s) * np.exp(-t / .012), "bandpass", (140, 900)) * .22
    return (y * .5 + fieltro) * np.minimum(1, t / .004)


@cache
def bajo(n, s=.9):
    f, t = hz(n), tiempo(s)
    return (np.sin(2 * np.pi * f * t) + .32 * np.sin(4 * np.pi * f * t) * np.exp(-t / .25) + .1 * np.sin(6 * np.pi * f * t) * np.exp(-t / .1)) * np.minimum(1, t / .009) * np.exp(-t / (s * .42)) * np.minimum(1, (s - t) / .05)


def colchon(notas, s, sube=.5, baja=.8):
    """Acorde sostenido, en estéreo."""
    t = tiempo(s)
    y = np.zeros((len(t), 2))
    for n in notas:
        f = hz(n)
        for j, cents in enumerate((-7, -2.5, 3, 7.5)):
            g, lado = f * 2 ** (cents / 1200), (.15, .85, .3, .7)[j]
            fase = azar.random() * 6.28
            v = 1 + .0016 * np.sin(2 * np.pi * (.21 + .07 * j) * t + fase)
            w = 2 * np.pi * np.cumsum(g * v) / R
            onda = sum(np.sin(k * w + fase * k) / k ** 1.9 for k in range(1, 7) if g * k < 6000)
            y += onda[:, None] * np.array([np.cos(lado * np.pi / 2), np.sin(lado * np.pi / 2)])
    e = np.minimum(1, t / sube) ** 1.5 * np.clip((s - t) / baja, 0, 1) ** 1.3
    return y * e[:, None] / (len(notas) * 2)


# ---- Mesa: pistas en estéreo, con envío a la sala ----
class Pista:
    def __init__(self):
        self.x, self.sala = np.zeros((N, 2)), np.zeros((N, 2))

    def pon(self, y, f, nivel, lado=0.0, sala=.25):
        """f: fotograma; nivel: dB de pico; lado: de -1 a 1."""
        i = round(f / FPS * R)
        y = y / max(1e-9, np.abs(y).max()) * db(nivel)
        if y.ndim == 1:
            a = (lado + 1) * np.pi / 4
            y = y[:, None] * np.array([np.cos(a), np.sin(a)]) * 1.2
        if i < 0:
            y, i = y[-i:], 0
        y = y[:max(0, N - i)]
        self.x[i:i + len(y)] += y
        self.sala[i:i + len(y)] += y * sala


musica, fondo, ritmo, efectos = Pista(), Pista(), Pista(), Pista()
b = lambda compas, pulso=0.0: compas * COMPAS + pulso * PULSO

# ---- 1. Cuatro cosas en marcha, y cada una trae su nota. Se apaga la luz; se apaga el PC ----
corte = F["negro"] - 40
MELODIA = "D4 A4 F#5 A4 E5 A4 F#5 A4 D4 A4 F#5 A4 E5 A4 G5 F#5 B3 F#4 D5 F#4 C#5 F#4".split()
for i, n in enumerate(MELODIA):
    if i % 2 == 0 or i >= 2:
        musica.pon(marimba(n), i * 16, -13 + (2 if i % 4 == 0 else 0) - (3 if i >= 12 else 0), (-.35, .3)[i % 2], .3)
for i, n in enumerate(("D3", "D3", "D3", "D3", "G2", "G2", "B2", "B2", "G2", "G2", "G2")):
    ritmo.pon(bajo(n), i * 32, -15, 0, .05)
for i in range(11):
    ritmo.pon(modos((2350, 1900)[i % 2], [(1, 1, .012), (1.52, .5, .008)], .08, .4, 7000), i * 32, -27, .15, .3)
for f, n, lado in ((0, "D5", -.3), (48, "F#5", .3), (96, "A5", -.2), (144, "D6", .2)):       # cada cosa que se deja en marcha
    musica.pon(campanita(n), f, -17, lado, .5)
    efectos.pon(modos(520, [(1, 1, .018), (2.4, .4, .01)], .1, .6, 2600), f, -23, lado, .2)
fondo.pon(colchon(("D4", "F#4", "A4"), 3.4, .1, .5), 0, -22, 0, .4)
fondo.pon(colchon(("B3", "D4", "F#4"), 2.9, .3, .4), F["duerme"], -20, 0, .5)

# ---- 2. A oscuras; el mechero; la vela ----
g3 = F["vela"]
fondo.pon(colchon(("G2", "D3", "B3", "F#4", "A4"), 3.0, .45, .8), g3, -12.5, 0, .5)
ritmo.pon(bajo("G1", 2.2), b(4), -13, 0, .05)
for f, n, v in ((g3, "G3", -14), (g3 + 4, "D4", -15), (b(4), "B4", -10), (b(4, .75), "A4", -13), (b(4, 1.5), "F#5", -9), (b(4, 2.5), "E5", -12), (b(4, 3.25), "D5", -12)):
    musica.pon(piano(n, 4.2), f, v, (-.2, .1)[f % 3 == 0], .42)

# ---- 3. El clic, sale la vela, y se estira: dieciséis muescas, dieciséis notas hacia arriba ----
ESCALA = "D4 E4 F#4 A4 B4 D5 E5 F#5 A5 B5 D6 E6 F#6 A6 B6 D7".split()
fondo.pon(colchon(("D3", "A3", "E4"), 2.4, .2, .5), F["flujo"], -18, 0, .45)
for i, n in enumerate("D4 A4 D5 A4 E4 A4 D5 A4".split()):
    musica.pon(marimba(n), F["flujo"] + i * 16, -16, (-.35, .35)[i % 2], .3)
for i in range(8):
    ritmo.pon(modos((2350, 1900)[i % 2], [(1, 1, .012), (1.52, .5, .008)], .08, .4, 7000), F["flujo"] + i * 32, -28, .15, .3)
for i, n in enumerate("A3 D4 F#4 A4".split()):                                              # asoma por detrás de la barra
    musica.pon(marimba(n), F["clic"] + 3 + i * 4, -12.5, .3, .35)
fondo.pon(colchon(("G3", "B3", "D4", "A4"), 1.3, .3, .4), F["coge"], -15.5, 0, .45)
fondo.pon(colchon(("A3", "D4", "E4", "A4"), 1.3, .3, .1), F["coge"] + 64, -13.5, 0, .5)
for f, n in ((F["flujo"], "D2"), (F["clic"], "D2"), (F["coge"], "G2"), (F["coge"] + 64, "A2"), (F["coge"] + 96, "A2")):
    ritmo.pon(bajo(n, 1.0), f, -13, 0, .05)
for g in G:
    if g["que"] == "muesca":
        k = min(15, g["v"] - 1)
        musica.pon(marimba(ESCALA[k]), g["f"], -11 + .12 * k, -.2 + .04 * k, .35)
        musica.pon(campanita(ESCALA[k]), g["f"], -21 + .3 * k, .4 - .03 * k, .5)
        efectos.pon(modos(1500 + 60 * k, [(1, 1, .006), (2.3, .5, .004)], .05, .6, 8000), g["f"], -29, .3, .2)
# se suelta y prende: el golpe del vídeo
fondo.pon(colchon(("D2", "A2", "D3", "A3", "F#4", "E5"), 2.6, .05, .9), F["suelta"], -10.5, 0, .6)
ritmo.pon(bajo("D1", 1.8), F["suelta"], -9.5, 0, .05)
for i, n in enumerate(("D5", "F#5", "A5", "D6")):
    musica.pon(campanita(n), F["suelta"] + i * 3, -15, -.4 + i * .3, .7)
for f, n, v in ((F["suelta"], "D4", -10), (F["suelta"] + 48, "A4", -12), (F["suelta"] + 80, "F#5", -11)):
    musica.pon(piano(n, 3.4), f, v, .1, .45)

# ---- 4. La noche entera, y 5. veinticuatro velas: con ritmo ----
bombo = lambda: (lambda t: np.sin(2 * np.pi * (46 * t + 70 * .035 * (1 - np.exp(-t / .035)))) * np.exp(-t / .13) * np.minimum(1, t / .002))(tiempo(.5))
palma = lambda: (lambda t: filtro(ruido(.22), "bandpass", (1100, 3600)) * (np.exp(-t / .03) + .4 * np.exp(-t / .09)))(tiempo(.22))
roce = lambda: (lambda t: filtro(ruido(.09), "highpass", 6500) * np.exp(-t / .018) * np.minimum(1, t / .004))(tiempo(.09))
golpes_bombo = []


def base(desde, hasta, nivel=0.0, palmas=True):
    f = desde
    while f < hasta:
        k = round((f - desde) / 16)
        if k % 4 == 0 or k % 16 == 11:
            ritmo.pon(bombo(), f, -8.5 + nivel - (3 if k % 4 else 0), 0, .04)
            golpes_bombo.append(f)
        if palmas and k % 4 == 2 and k % 2 == 0:
            ritmo.pon(palma(), f, -19 + nivel, .1, .35)
        ritmo.pon(roce(), f, -27 + nivel + (3 if k % 2 else 0), .3, .15)
        f += 16


def arpegio(notas, desde, hasta, nivel, paso=16, que=marimba):
    f, i = desde, 0
    while f < hasta:
        musica.pon(que(notas[i % len(notas)]), f, nivel + (1.5 if i % 4 == 0 else 0) + azar.uniform(-.8, .8), .5 * np.sin(i * 1.3), .32)
        f, i = f + paso, i + 1


ritmo.pon(bombo(), F["suelta"], -8.5, 0, .2)
golpes_bombo.append(F["suelta"])
base(b(8), F["fin"], -1)
for c, (acorde, raiz, arp) in enumerate((
    (("B2", "F#3", "A3", "D4"), "B1", "B3 F#4 D5 F#4 A4 F#4 D5 C#5"), (("G2", "D3", "B3", "F#4"), "G1", "G3 D4 B4 D4 F#4 D4 B4 A4"), (("D3", "A3", "E4", "F#4"), "D2", "D4 A4 F#5 A4"))):
    dura = 2.5 if c < 2 else 1.3
    fondo.pon(colchon(acorde, dura, .2, .5), b(8 + c), -14.5, 0, .4)
    arpegio(arp.split(), b(8 + c), min(b(9 + c), F["fin"]), -13.5)
    for p in (0, .75, 1.5, 2.5, 3.0):
        if b(8 + c, p) < F["fin"]:
            ritmo.pon(bajo(raiz if p != 2.5 else raiz[:-1] + str(int(raiz[-1]) + 1), .6), b(8 + c, p), -10.5 - (2 if p % 1 else 0), 0, .04)
for f, n in ((b(8, 1), "F#5"), (b(8, 2.5), "D5"), (b(9), "D5"), (b(9, 1.5), "F#5"), (b(9, 2.5), "E5"), (b(10), "A5"), (b(10, 1), "F#5")):
    musica.pon(piano(n, 3), f, -12.5, .15, .45)
# acaba: dos campanadas, y un respiro
for f, n in ((F["fin"] + 10, "A5"), (F["fin"] + 19, "D6")):
    efectos.pon(campanita(n, 2.2), f, -13, .45, .5)
fondo.pon(colchon(("A2", "E3", "A3", "D4"), 1.3, .5, .12), F["fin"], -17, 0, .4)

FAM = ((("D3", "A3", "D4", "F#4"), "D2", "D5 F#5 A5 D6 A5 F#5"), (("B2", "F#3", "B3", "D4"), "B1", "B4 D5 F#5 B5 F#5 D5"), (("G2", "D3", "G3", "B3"), "G1", "G4 B4 D5 G5 B5 D6"), (("A2", "E3", "A3", "D4"), "A1", "A4 D5 E5 A5 D6 E6"))
base(F["cambia"], F["balda"], 0)
for i, (acorde, raiz, _) in enumerate(FAM):
    f = F["cambia"] + i * 64
    fondo.pon(colchon(acorde, 1.35, .06, .3), f, -13, 0, .4)
    for p in (0, 24, 48):
        ritmo.pon(bajo(raiz, .5), f + p, -9.5 - (2 if p else 0), 0, .04)
for g in G:
    if g["que"] == "salto":
        n = FAM[g["v"] // 6][2].split()[g["v"] % 6]
        musica.pon(marimba(n), g["f"], -8.5, (-.3, .3)[g["v"] % 2], .3)
        musica.pon(campanita(n), g["f"], -18, (.4, -.4)[g["v"] % 2], .4)
        efectos.pon(modos(420 + 25 * (g["v"] % 6), [(1, 1, .02), (2.7, .4, .01)], .1, .5, 3000), g["f"], -21, 0, .15)

# ---- 6. Todas a la vez: un arpa, una nota por llama ----
ARPA = "D4 E4 F#4 A4 B4 D5 E5 F#5 A5 B5 D6 E6 A3 B3 D4 E4 F#4 A4 B4 D5 E5 F#5 A5 D6".split()
fondo.pon(colchon(("D2", "A2", "D3", "A3", "F#4", "E5"), 3.0, .12, 1.2), F["balda"], -11, 0, .6)
ritmo.pon(bajo("D1", 2.0), F["balda"], -9, 0, .05)
ritmo.pon(bombo(), F["balda"], -8, 0, .2)
golpes_bombo.append(F["balda"])
for g in G:
    if g["que"] == "prende":
        i = g["v"]
        musica.pon(campanita(ARPA[i]), g["f"], -18.5, -.8 + 1.6 * (i % 12) / 11, .6)
        musica.pon(marimba(ARPA[i]), g["f"], -19.5, -.8 + 1.6 * (i % 12) / 11, .4)
        t = tiempo(.25)
        efectos.pon(filtro(ruido(.25), "bandpass", (180, 1100)) * np.exp(-t / .07) * np.minimum(1, t / .02), g["f"], -27, -.8 + 1.6 * (i % 12) / 11, .3)

# ---- 7. Lo que se escribe, brota ----
for i, n in enumerate("G3 D4 B4 D4 A4 D4 B4 D4".split()):
    musica.pon(marimba(n), b(14) + i * 16, -14, (-.3, .35)[i % 2], .3)
for f, n in ((b(14), "G2"), (b(14, 2), "G2"), (b(14, 3), "A2"), (b(15, 1), "D2"), (b(15, 2.5), "D2"), (b(15, 3.25), "A1")):
    ritmo.pon(bajo(n, .8), f, -12, 0, .05)
fondo.pon(colchon(("G3", "B3", "D4"), 1.8, .2, .5), b(14), -19, 0, .4)
teclas = [g for g in G if g["que"] == "tecla"]
for i, g in enumerate(teclas):
    if i % 3 == 0:
        efectos.pon(modos(azar.uniform(1500, 2100), [(1, 1, .005), (.42, .7, .009)], .06, .8, 5200), g["f"], -24 + azar.uniform(-2, 1), azar.uniform(-.25, .25), .12)
t = tiempo(.12)
efectos.pon(np.sin(2 * np.pi * (380 * t + 2600 * t * t)) * np.exp(-t / .035), F["envia"], -16, .3, .2)
for i, n in enumerate("A3 D4 F#4 A4 D5".split()):
    musica.pon(marimba(n), F["brota"] + i * 5, -13, 0, .3)
for i, n in enumerate("D5 F#5 A5 D6 F#6 A6".split()):
    musica.pon(campanita(n), F["florece"] + i * 4, -13.5, -.5 + i * .2, .6)
    musica.pon(marimba(n), F["florece"] + i * 4, -14, .5 - i * .2, .35)
fondo.pon(colchon(("D3", "A3", "F#4", "A4"), 2.0, .1, .5), F["florece"], -14, 0, .5)
for f, n in ((b(15, 2), "F#5"), (b(15, 2.75), "E5"), (b(15, 3.5), "A4")):
    musica.pon(piano(n, 2.6), f, -13, .1, .4)

# ---- 8. En vela: vuelve la melodía del principio. Se apaga, y se acaba ----
fin = F["final"]
fondo.pon(colchon(("G2", "D3", "B3", "F#4", "A4"), 2.4, .1, .6), fin, -12.5, 0, .5)
fondo.pon(colchon(("D2", "A2", "D3", "A3", "F#4"), 2.1, .25, 1.0), fin + 2 * 64, -13, 0, .5)
ritmo.pon(bajo("G1", 2.0), fin, -11, 0, .05)
ritmo.pon(bajo("D1", 1.6), fin + 128, -12, 0, .05)
for d, n, v in ((0, "G3", -13), (3, "D4", -14), (0, "B4", -9.5), (24, "A4", -12.5), (48, "F#5", -8.5), (80, "E5", -11), (104, "D5", -11), (128, "A3", -14), (131, "F#4", -14), (134, "D5", -10.5), (160, "A5", -13)):
    musica.pon(piano(n, 4), fin + d, v, (-.15, .15)[d % 2], .45)
musica.pon(piano("D4", 2, .35), F["apaga"] + 2, -20, 0, .8)

# ---- Los ruidos ----
def chasquido(f, nivel, tono, lado=0.0):
    efectos.pon(modos(tono, [(1, 1, .006), (2.31, .6, .004), (4.7, .3, .002)], .09, 1.2, 6000), f, nivel, lado, .25)


def soplo(f, s, desde, hasta, nivel, lado=0.0, pico=.5):
    """Aire que se mueve: ruido entre dos frecuencias que van cambiando."""
    t = tiempo(s)
    x, n = ruido(s), len(t)
    k = np.linspace(0, 1, n)
    a, z = filtro(x, "bandpass", (desde * .6, desde * 1.7)), filtro(x, "bandpass", (hasta * .6, hasta * 1.7))
    e = np.where(k < pico, (k / pico) ** 2, ((1 - k) / (1 - pico)) ** 2)
    efectos.pon((a * (1 - k) + z * k) * e, f - s * pico * FPS, nivel, lado, .3)


chasquido(F["duerme"], -13, 1150, -.3)                      # el interruptor
chasquido(F["duerme"] - 3, -20, 1700, -.3)
t = tiempo(.5)
efectos.pon(np.sin(2 * np.pi * (52 * t + 60 * .06 * (1 - np.exp(-t / .06)))) * np.exp(-t / .12), F["negro"], -15, 0, .2)
chasquido(F["negro"], -24, 900)


def rueda(f, nivel):
    """La rueda del mechero contra la piedra."""
    t = tiempo(.13)
    dientes = np.clip(np.sin(2 * np.pi * (95 * t + 260 * t * t)), 0, 1) ** 3
    efectos.pon(filtro(ruido(.13), "bandpass", (2600, 9000)) * dientes * np.exp(-t / .06) * np.minimum(1, t / .004), f, nivel, .25, .3)
    chasquido(f + 5, nivel - 7, 2100, .25)


rueda(F["chispa"] - 3, -14)
rueda(F["mechero"] - 3, -12)
soplo(F["mechero"] + 5, .35, 260, 700, -20, .2, .25)       # prende el gas
soplo(F["vela"] + 5, .8, 130, 420, -12, .1, .18)           # prende la vela
chasquido(F["clic"], -15, 2300, .35)                      # el ratón
chasquido(F["clic"] + 5, -20, 2900, .35)
soplo(F["clic"] + 12, .45, 300, 900, -23, .35)             # sube
chasquido(F["coge"], -25, 600, .3)
soplo(F["suelta"] + 4, .8, 130, 520, -11, .3, .15)         # prende
soplo(F["recoge"] + 14, .8, 900, 260, -22, .1)
soplo(F["balda"] + 5, .5, 400, 1800, -22)
soplo(F["envia"] + 14, .5, 700, 2200, -24, -.1, .7)
chasquido(F["fin"], -24, 480, .3)
# el crepitar, bajito, mientras arde de cerca
for desde, hasta in ((F["vela"] + 20, F["flujo"]), (F["suelta"] + 20, F["fin"]), (fin + 10, F["apaga"])):
    f = desde
    while f < hasta:
        efectos.pon(filtro(ruido(.03) * np.exp(-tiempo(.03) / .0025), "bandpass", (900, 5200)), f, azar.uniform(-46, -35), azar.uniform(-.3, .5), .25)
        f += azar.exponential(11)
# el apagavelas
efectos.pon(modos(2140, [(1, 1, .05), (1.71, .6, .035), (2.63, .5, .02), (4.1, .25, .012)], .4, .3, 7000), F["apaga"] - 1, -17, .15, .4)
t = tiempo(.45)
efectos.pon(filtro(ruido(.45), "bandpass", (3200, 9000)) * np.exp(-t / .09) * np.minimum(1, t / .01), F["apaga"] + 1, -25, .1, .45)


# ---- La sala: ruido que se apaga, y los agudos antes ----
def sala(s=2.6):
    t = tiempo(s)
    y = np.zeros((len(t), 2))
    for bajo_, alto, cae in ((120, 500, .62), (500, 2000, .52), (2000, 5000, .32), (5000, 11000, .16)):
        for lado in (0, 1):
            y[:, lado] += filtro(ruido(s), "bandpass", (bajo_, alto)) * np.exp(-t / cae)
    y *= np.minimum(1, t / .012)[:, None]
    y = np.vstack((np.zeros((int(.018 * R), 2)), y))
    return y / np.sqrt((y ** 2).sum(0))


ir = sala()


def con_sala(p, cuanta):
    h = filtro(p.sala, "highpass", 160)
    return p.x + cuanta * np.column_stack([fftconvolve(h[:, k], ir[:, k])[:N] for k in (0, 1)])


# El PC se duerme: la música pierde velocidad hasta pararse, como un disco
def frenazo(x, a, z):
    i, j = round(a / FPS * R), round(z / FPS * R)
    n = j - i
    k = np.arange(n) / n
    lee = i + n * (k - k * k / 2)
    y = x.copy()
    for lado in (0, 1):
        y[i:j, lado] = np.interp(lee, np.arange(N), x[:, lado]) * (1 - k ** 3)
    tapa = round(F["vela"] / FPS * R) - 200
    y[j:tapa] = 0
    return y


for p in (musica, fondo, ritmo):
    p.x, p.sala = frenazo(p.x, corte, F["negro"]), frenazo(p.sala, corte, F["negro"])
m, a, r, e = (con_sala(p, sala_) * db(g) for p, sala_, g in ((musica, .85, -1.5), (fondo, 1.1, 1.5), (ritmo, .9, 5), (efectos, 1.3, 4)))
aire = np.ones(N)                                          # la música se aparta un poco en cada bombo
for f in golpes_bombo:
    i = round(f / FPS * R)
    n = min(N - i, int(.26 * R))
    aire[i:i + n] = np.minimum(aire[i:i + n], 1 - .32 * np.exp(-np.arange(n) / (.085 * R)))
arranque = np.interp(np.arange(N) / R * FPS, (0, F["negro"], F["vela"], F["final"], F["total"]), (db(3.5), db(3.5), 1, 1, db(1.5)))   # el principio, más presente
mezcla = filtro(((m + a) * aire[:, None] + r) * arranque[:, None] + e, "highpass", 28)
mezcla += .75 * filtro(mezcla, "highpass", 2600, 1)           # un poco de aire
mezcla = np.tanh(mezcla * 1.25) / 1.25
cola = round((F["total"] - 26) / FPS * R)
mezcla[cola:] *= np.linspace(1, 0, N - cola)[:, None] ** 1.5
mezcla /= np.abs(mezcla).max() / db(-3)
wavfile.write(sys.argv[2], R, mezcla.astype(np.float32))
nivel = lambda x: 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
print("compases:", " ".join(f"{nivel(mezcla[round(k * COMPAS / FPS * R):round((k + 1) * COMPAS / FPS * R)]):.0f}" for k in range(round(datos["frames"] / COMPAS))), "| melodia", f"{nivel(m):.1f}", "acordes", f"{nivel(a):.1f}", "ritmo", f"{nivel(r):.1f}", "efectos", f"{nivel(e):.1f}")
