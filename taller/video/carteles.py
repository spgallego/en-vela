"""Los carteles del README: SVG que se ven en el idioma del navegador de cada uno (con <switch systemLanguage>).

    python carteles.py ../../imagenes

El nombre va con el contorno de Segoe UI Variable; el resto, con la letra de cada sistema. Necesita fonttools y Pillow.
"""
import random
import sys

from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont
from PIL import ImageFont

RUTA = "C:/Windows/Fonts/SegUIVar.ttf"
fuente = TTFont(RUTA)
glifos, mapa, em = fuente.getGlyphSet(location={"wght": 600, "opsz": 36}), fuente.getBestCmap(), fuente["head"].unitsPerEm
medida = ImageFont.truetype(RUTA, 1000)
medida.set_variation_by_axes([600, 36])
ALTO_NOCHE = 3130                            # si cambia el largo del README, cámbialo: a un ancho de 830, cada unidad son 0,83 píxeles
LETRA = "'Segoe UI Variable Display','Segoe UI',-apple-system,BlinkMacSystemFont,Roboto,'Helvetica Neue',sans-serif"
TEXTO = "'Segoe UI Variable Text','Segoe UI',-apple-system,BlinkMacSystemFont,Roboto,'Helvetica Neue',sans-serif"


def ancho(s, S):
    return medida.getlength(s) / 1000 * S - .024 * S * len(s)


def contorno(s, x, y, S):
    d = []
    for i, q in enumerate(s):
        px = x + ancho(s[:i + 1], S) - ancho(q, S)
        pluma = SVGPathPen(glifos, ntos=lambda v: f"{v:.1f}".rstrip("0").rstrip("."))
        glifos[mapa[ord(q)]].draw(TransformPen(pluma, (S / em, 0, 0, -S / em, px, y)))
        d.append(pluma.getCommands())
    return "".join(d)


# Chrome compara letra a letra con los idiomas del navegador: a quien tiene solo «es-MX» no le vale «es»
ESPANOL = ",".join(["es", *("es-" + q for q in "419 AR BO CL CO CR CU DO EC ES GT HN MX NI PA PE PR PY SV US UY VE".split()), "ca", "ca-ES", "gl", "gl-ES", "eu", "eu-ES"])


def idiomas(es, en):
    return f'<switch><g systemLanguage="{ESPANOL}">{es}</g><g>{en}</g></switch>'


def t(s, x, y, S, col, peso=400, al="middle", letra=TEXTO):
    return f'<text x="{x}" y="{y}" font-family="{letra}" font-size="{S}" font-weight="{peso}" fill="{col}" text-anchor="{al}">{s}</text>'


def llama(x, y, k, i=""):
    """Una llama viva: tres formas que se estiran y se vencen cada una a su ritmo."""
    f = lambda w, h: f"M0 0C{-1.3 * w:.1f} {-.02 * h:.1f} {-1.15 * w:.1f} {-.46 * h:.1f} {-.36 * w:.1f} {-.70 * h:.1f}Q{-.08 * w:.1f} {-.85 * h:.1f} 0 {-h}Q{.14 * w:.1f} {-.83 * h:.1f} {.42 * w:.1f} {-.67 * h:.1f}C{1.18 * w:.1f} {-.44 * h:.1f} {1.3 * w:.1f} {-.02 * h:.1f} 0 0Z"
    return (f'<g transform="translate({x} {y}) scale({k})"><path d="M0 4Q.4 -4 1.2 -9" fill="none" stroke="#2a1b1d" stroke-width="2.2" stroke-linecap="round"/><g transform="translate(.8 -5)"><g class="v{i}"><path d="{f(10.5, 62)}" fill="url(#f1)"/><path d="{f(6.2, 42)}" fill="url(#f2)" transform="translate(0 -5)"/></g></g></g>')


ESTILO = """<style>
.v{transform-origin:0 0;animation:a 2.3s ease-in-out infinite alternate,b 3.7s ease-in-out infinite alternate}
.h{animation:h 2.9s ease-in-out infinite alternate}
@keyframes a{0%{transform:skewX(-3deg) scale(1,.97)}35%{transform:skewX(2deg) scale(.97,1.05)}70%{transform:skewX(-1deg) scale(1.03,.95)}100%{transform:skewX(4deg) scale(.98,1.03)}}
@keyframes h{0%{opacity:.86}40%{opacity:1}75%{opacity:.9}100%{opacity:.97}}
@media (prefers-reduced-motion:reduce){.v,.h{animation:none}}
</style>"""
DEFS = """<defs>
<radialGradient id="g" cx="{gx}" cy="{gy}" r="{gr}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#ff9a45" stop-opacity=".62"/><stop offset=".12" stop-color="#ff9640" stop-opacity=".36"/><stop offset=".32" stop-color="#ff8f3a" stop-opacity=".14"/><stop offset=".62" stop-color="#ff8a36" stop-opacity=".035"/><stop offset="1" stop-color="#ff8a36" stop-opacity="0"/></radialGradient>
<radialGradient id="l" cx="{gx}" cy="{gy}" r="{gr}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#fff8e8"/><stop offset=".45" stop-color="#ffeccb"/><stop offset="1" stop-color="#f0b982"/></radialGradient>
<linearGradient id="n" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#251731"/><stop offset="1" stop-color="#120c1b"/></linearGradient>
<linearGradient id="c" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fbeed3"/><stop offset=".3" stop-color="#fffaf0"/><stop offset=".62" stop-color="#eee0c6"/><stop offset="1" stop-color="#b9a78d"/></linearGradient>
<linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffb85c" stop-opacity=".75"/><stop offset=".45" stop-color="#ffb85c" stop-opacity=".12"/><stop offset="1" stop-color="#5a4636" stop-opacity=".25"/></linearGradient>
<linearGradient id="f1" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#5b8dff" stop-opacity=".5"/><stop offset=".16" stop-color="#ff9a2e" stop-opacity=".9"/><stop offset=".55" stop-color="#ffbe4f"/><stop offset="1" stop-color="#ff8a1c" stop-opacity=".9"/></linearGradient>
<linearGradient id="f2" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#ffe9b0" stop-opacity=".5"/><stop offset=".5" stop-color="#fffbea"/><stop offset="1" stop-color="#ffdf8f" stop-opacity=".9"/></linearGradient>
</defs>"""


def vela(x, y, w, h):
    return (f'<rect x="{x - w / 2:.1f}" y="{y - h:.1f}" width="{w}" height="{h}" rx="3" fill="url(#c)"/><rect x="{x - w / 2:.1f}" y="{y - h:.1f}" width="{w}" height="{h}" rx="3" fill="url(#s)"/>'
            f'<ellipse cx="{x}" cy="{y - h + 1:.1f}" rx="{w / 2}" ry="{w * .15:.1f}" fill="#ffd79a"/>')


def cartel(w, h, dentro, titulo, desc):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}" role="img" aria-label="{titulo}. {desc}">{ESTILO}{dentro}</svg>\n')


# El README es una noche: la l del título es una vela que baja por toda la página, con las horas marcadas en la cera.
VELA, CERA = 795, 40                        # dónde está y cuánto mide, sobre un ancho de 1000. La columna de la noche son los últimos 240


def estrellas(n, w, h, semilla, x0=0, libre=()):
    """libre: alturas de los rótulos, donde no cae ninguna."""
    r = random.Random(semilla)
    sitios = [q for q in ((x0 + r.random() * w, r.random() * h) for _ in range(n)) if not any(-26 < q[1] - y < 74 for y in libre)]
    return "".join(f'<circle cx="{a:.0f}" cy="{b:.0f}" r="{.7 + 1.5 * r.random() ** 3:.1f}" fill="#fff4dc" opacity="{.25 + .55 * r.random():.2f}">'
                   + (f'<animate attributeName="opacity" values=".15;.8;.15" dur="{3 + 4 * r.random():.1f}s" repeatCount="indefinite"/>' if r.random() < .3 else "") + "</circle>" for a, b in sitios)


def gotas(x, y, lista):
    """Chorretones de cera: (a qué lado, cuánto bajan, cuánto abultan)."""
    return "".join(f'<path d="M{x + dx - g} {y + 4}C{x + dx - g} {y + b * .6:.0f} {x + dx - g - 1} {y + b * .8:.0f} {x + dx - g} {y + b}A{g} {g} 0 0 0 {x + dx + g} {y + b}C{x + dx + g + 1} {y + b * .8:.0f} {x + dx + g} {y + b * .6:.0f} {x + dx + g} {y + 4}Z" fill="#fff6e2" fill-opacity=".62"/>' for dx, b, g in lista)


def cabecera():
    W, H, S, base = 1000, 480, 285, 335
    hueco, alto = S * .245, S * .735
    x0, cima = VELA - hueco / 2 - ancho("En ve", S), base - alto
    lema = lambda a: t(a, x0 + 6, 420, 41, "#ffe3ba", 600, "start", LETRA)
    return cartel(W, H, DEFS.format(gx=VELA, gy=round(cima - 34), gr=640) + f'<linearGradient id="m" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1c1229"/><stop offset="1" stop-color="#1a1230"/></linearGradient>'
                  f'<clipPath id="r"><path d="M0 22Q0 0 22 0H978Q1000 0 1000 22V{H}H0Z"/></clipPath><g clip-path="url(#r)"><rect width="{W}" height="{H}" fill="url(#m)"/>{estrellas(46, W, H - 60, 5)}<g class="h"><rect width="{W}" height="{H}" fill="url(#g)"/></g>'
                  f'<path d="{contorno("En ve", x0, base, S)}{contorno("a", VELA + hueco / 2, base, S)}" fill="url(#l)"/>'
                  f'<rect x="{VELA - CERA / 2}" y="{cima:.1f}" width="{CERA}" height="{H - cima + 9:.1f}" rx="3" fill="url(#c)"/><rect x="{VELA - CERA / 2}" y="{cima:.1f}" width="{CERA}" height="{H - cima + 9:.1f}" fill="url(#s)"/><ellipse cx="{VELA}" cy="{cima + 1:.1f}" rx="{CERA / 2}" ry="6" fill="#ffd79a"/>'
                  + gotas(VELA, round(cima), [(-13, 92, 7), (9, 54, 6), (15, 128, 5)]) + llama(VELA, round(cima), 1.42) + idiomas(lema("Vela encendida, PC despierto."), lema("Candle lit, PC awake.")) + "</g>",
                  "En vela", "Candle lit, PC awake. / Vela encendida, PC despierto.")


def noche(H):
    """De medianoche a las 7:12. H: su alto, para que amanezca donde acaba el texto."""
    W, x, suelo = 240, VELA - 760, H - 92
    y = lambda h: 70 + (suelo - 70) * h / 7.2
    es = {0: ("Tú duermes.", "Tu PC, no."), 1: ("Tu agente,", "29 de 48 tests"), 2: ("El juego,", "al 58 %"), 3: ("Exportando", "tu vídeo"), 4: ("Tests en verde.", "Subido a main"), 5: ("2.431 fotos,", "a salvo"), 6: ("Juego listo", "para jugar"), 7.2: ("Todo acabado.", "Buenos días")}
    en = {0: ("You’re asleep.", "Your PC isn’t"), 1: ("Your agent,", "29 of 48 tests"), 2: ("The game,", "58% there"), 3: ("Exporting", "your video"), 4: ("Tests are green.", "Pushed to main"), 5: ("2,431 photos,", "backed up"), 6: ("Game ready", "to play"), 7.2: ("All done.", "Good morning")}

    def horas(q):
        s = ""
        for h, (a, b) in q.items():
            col, suave = ("#3a1c3a", "#4d2745") if h > 5.5 else ("#fff0d2", "#f6dcd6" if h >= 4 else "#c9b5c4")
            yy = y(h) - (92 if h == 7.2 else 0)
            s += t("7:12" if h == 7.2 else f"{h}:00", 74, round(yy + 9), 27, col, 600, "start", LETRA) + t(a, 74, round(yy + 36), 20, suave, 400, "start") + t(b, 74, round(yy + 60), 20, suave, 400, "start")
        return s
    marcas = "".join(f'<path d="M{x - CERA / 2} {y(h / 2):.0f}h{15 if h % 2 else CERA}" stroke="#7a4a2c" stroke-opacity="{.4 if h % 2 else .75}" stroke-width="{2 if h % 2 else 3}"/>' for h in range(15))
    loma = lambda d, a, col: f'<path d="M0 {H}V{d:.0f}Q60 {d - a:.0f} 120 {d:.0f}T240 {d - a * .4:.0f}V{H}Z" fill="{col}"/>'
    luna = f'<path transform="translate(178 {y(2.62):.0f}) rotate(-20)" d="M0 -27A27 27 0 1 0 26 9A23 23 0 0 1 0 -27Z" fill="#fbf1d6"/>'
    return cartel(W, H, f"""<defs><linearGradient id="k" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1a1230"/><stop offset=".34" stop-color="#2a2048"/><stop offset=".58" stop-color="#4c3769"/><stop offset=".74" stop-color="#96597f"/><stop offset=".87" stop-color="#e79a83"/><stop offset="1" stop-color="#ffd9a2"/></linearGradient>
<linearGradient id="c" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#f0e2c8"/><stop offset=".3" stop-color="#fffaf0"/><stop offset=".62" stop-color="#eadcc3"/><stop offset="1" stop-color="#b3a088"/></linearGradient>
<radialGradient id="o" cx="196" cy="{suelo - 4}" r="230" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#fff3c9" stop-opacity=".95"/><stop offset=".3" stop-color="#ffd58a" stop-opacity=".5"/><stop offset="1" stop-color="#ffb870" stop-opacity="0"/></radialGradient>
<clipPath id="r"><path d="M0 0H{W}V{H - 22}Q{W} {H} {W - 22} {H}H0Z"/></clipPath></defs><g clip-path="url(#r)"><rect width="{W}" height="{H}" fill="url(#k)"/>{estrellas(round(H / 20), W - 70, H * .5, 9, 66, [y(h) for h in range(8)])}{luna}<rect width="{W}" height="{H}" fill="url(#o)"/><circle cx="196" cy="{suelo - 4}" r="30" fill="#fffbe6"/>{loma(suelo + 4, 26, "#8a4f74")}{loma(suelo + 34, 18, "#54315a")}
<rect x="{x - CERA / 2}" y="-6" width="{CERA}" height="{suelo + 46}" fill="url(#c)"/>{gotas(x, -4, [(-12, round(y(.62)), 6), (13, round(y(.28)), 5)])}{gotas(x, round(y(2.2)), [(10, 120, 6)])}{marcas}<ellipse cx="{x}" cy="{suelo + 40}" rx="38" ry="9" fill="#f3e4c6"/>{loma(suelo + 62, 10, "#2f1c40")}""" + idiomas(horas(es), horas(en)) + "</g>",
                  "One night / Una noche", "From midnight to 7:12 the candle burns down while the PC gets everything done / De medianoche a las 7:12, la vela baja y el PC lo va acabando todo")


def idioma(de):
    """El aviso de idioma: en grande para quien no lee el de esta página, y discreto para quien sí."""
    W, H = 1660, 96
    grande = lambda s: f'<rect x="1.5" y="1.5" width="{W - 3}" height="{H - 3}" rx="22" fill="#ffb04a"/>' + t(s, W / 2, 61, 40, "#2a1608", 600, letra=LETRA)
    chico = lambda s: t(s, W / 2, 58, 34, "#8d8398", 400)
    return cartel(W, H, idiomas(chico("Read this in English") if de == "es" else grande("Esta página también está en español  →"), grande("Read this page in English  →") if de == "es" else chico("Leer en español")), "Idioma / Language", "English / Español")


ICONOS = {   # dibujados a mano, en 48 x 48
    "agente": '<rect x="5" y="8" width="38" height="32" rx="6"/><path d="M13 19l7 5-7 5M24 30h11"/>',
    "juego": '<path d="M15 14h18c6 0 9 6 10 14 .6 6-5 8-9 4l-3-4H17l-3 4c-4 4-9.600 2-9-4 1-8 4-14 10-14z"/><path d="M16 18.500v7M12.500 22h7M31 20.500v.1M35 24v.1"/>',
    "video": '<rect x="5" y="10" width="38" height="28" rx="5"/><path d="M20.500 18.500v11l9.500-5.500z"/>',
    "copia": '<path d="M9 14c0-3.300 6.700-6 15-6s15 2.700 15 6-6.700 6-15 6-15-2.700-15-6zM9 14v20c0 3.300 6.700 6 15 6s15-2.700 15-6V14M9 24c0 3.300 6.700 6 15 6s15-2.700 15-6"/>',
    "fuera": '<path d="M24 41s13-11 13-21a13 13 0 0 0-26 0c0 10 13 21 13 21z"/><circle cx="24" cy="20" r="4.500"/>',
    "pantalla": '<rect x="5" y="8" width="38" height="25" rx="4"/><path d="M17 41h14M24 33v8"/>',
}


def casos():
    W, H = 1660, 760
    es = [("agente", "Tus agentes de IA", "que sigan solos toda la noche"), ("juego", "Juegos y descargas", "ochenta gigas de una sentada"), ("video", "Renders y vídeos", "que acaben de exportar"), ("copia", "Copias de seguridad", "sin quedarse a medias"), ("fuera", "Entrar desde fuera", "a tu PC o a tus películas"), ("pantalla", "La pantalla encendida", "para una receta o una charla")]
    en = [("agente", "Your AI agents", "working on their own all night"), ("juego", "Games and downloads", "eighty gigs in one go"), ("video", "Renders and video", "until the export is done"), ("copia", "Backups", "that never stop halfway"), ("fuera", "Getting in from afar", "to your PC or your movies"), ("pantalla", "Keeping the screen on", "for a recipe or a talk")]
    w, h = 530, 355

    def fichas(q):
        s = ""
        for i, (icono, uno, dos) in enumerate(q):
            x, y = 15 + (i % 3) * (w + 20), 15 + (i // 3) * (h + 20)
            s += (f'<g transform="translate({x} {y})"><rect width="{w}" height="{h}" rx="26" fill="url(#n)"/><g transform="translate(40 40) scale(1.75)" fill="none" stroke="#ffb04a" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">{ICONOS[icono]}</g>'
                  + t(uno, 42, 218, 41, "#fff3dc", 600, "start", LETRA) + t(dos, 42, 270, 32, "#cfae93", 400, "start")
                  + f'<rect x="42" y="310" width="{w - 84}" height="7" rx="3.500" fill="#fff" fill-opacity=".12"/><rect x="42" y="310" height="7" rx="3.500" fill="#ffb04a" width="{w - 84}"><animate attributeName="width" values="30;{w - 84};{w - 84};30" keyTimes="0;.86;.98;1" dur="{9 + i * 1.7}s" begin="-{(i * 2.6) % 9}s" repeatCount="indefinite"/></rect></g>')
        return s
    return cartel(W, H, DEFS.format(gx=0, gy=0, gr=10) + idiomas(fichas(es), fichas(en)), "Para qué", "Agentes de IA, juegos y descargas, renders, copias de seguridad, acceso remoto, pantalla encendida / AI agents, downloads, renders, backups, remote access, keeping the screen on")


for nombre, s in (("cabecera.svg", cabecera()), ("noche.svg", noche(ALTO_NOCHE)), ("idioma-es.svg", idioma("es")), ("idioma-en.svg", idioma("en")), ("casos.svg", casos())):
    open(f"{sys.argv[1]}/{nombre}", "w", encoding="utf8", newline="\n").write(s)
    print(nombre, len(s) // 1024, "KB")
