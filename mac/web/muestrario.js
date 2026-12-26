/* Todas las velas juntas, y cómo se pinta una. Lo usan la vela, la configuración y el retrato. */

/** Las del menú, en el orden de la estantería. Las demás existen: se ponen por su nombre (en-vela vela Bauhaus). */
const CASA = ['clasica', 'granate', 'miel', 'torneada', 'azabache', 'pareja', 'burbujas', 'columna', 'palmatoria', 'botella', 'cumple', 'dinamita',
  'grabado', 'boceto', 'linea', 'comic', 'riso', 'papel', 'vidriera', 'plano', 'voxel', 'bits', 'terminal', 'neon'];

/* radio: media anchura de lo que se consume. base y alza: lo que hay debajo y no se consume. vuelo: media anchura del fuego.
   resplandor: luz que echa alrededor. ritmo: ms entre fotogramas. hasta: hasta dónde pinta el fuego por debajo de la mecha (o 'todo'). */
const DE_SERIE = { radio: 17, base: 0, alza: 0, vuelo: 14, resplandor: 0, ritmo: 66, hasta: 14 };
const DATOS = {
  grabado: { en: 'Engraving', vuelo: 56 }, boceto: { en: 'Sketch', ritmo: 200 }, linea: { en: 'One line' }, comic: { en: 'Comic', vuelo: 52, ritmo: 125 }, riso: { en: 'Risograph', ritmo: 160 },
  papel: { en: 'Paper', vuelo: 38, radio: 18 }, vidriera: { en: 'Stained glass', vuelo: 42, resplandor: .45, ritmo: 80, hasta: 'todo' }, plano: { en: 'Blueprint', vuelo: 26, tiempo: true }, voxel: { en: 'Voxel', radio: 19, resplandor: .35, ritmo: 160, hasta: 30 }, terminal: { en: 'Terminal', ritmo: 166 },
  plana: { en: 'Flat' }, letra: { en: 'Letter i', radio: 20 }, minima: { en: 'Minimal', radio: 13, vuelo: 20, ritmo: 80, hasta: 54 }, cristal: { en: 'Glass', hasta: 92 }, aqua: { en: 'Aqua' }, win95: { en: '1995', radio: 19, ritmo: 200 }, uno: { en: '1-bit', radio: 18, vuelo: 36, ritmo: 200, salto: 2 },
  ceras: { en: 'Crayon', vuelo: 44, ritmo: 330 }, tinta: { en: 'Ink', ritmo: 90 }, acuarela: { en: 'Watercolour', vuelo: 24, ritmo: 300 }, bauhaus: { en: 'Bauhaus', vuelo: 20 }, facetas: { en: 'Low poly' }, ladrillos: { en: 'Bricks', radio: 18, ritmo: 140 }, punto: { en: 'Cross-stitch', radio: 18, ritmo: 250, salto: 3.6 },
  deco: { en: 'Art deco', radio: 19, base: 29, alza: 17, vuelo: 40 }, cirio: { en: 'Taper', radio: 7, hasta: 62 }, degradada: { en: 'Dip-dyed', radio: 7.5, hasta: 62 }, salomonica: { en: 'Barley twist', radio: 7, hasta: 62 }, estriada: { en: 'Fluted', radio: 9, hasta: 62 }, pabilo: { en: 'Sliver', radio: 2.6, base: 24, alza: 5, hasta: 62 }
};
const VELAS = [...CERA.velas, ...ESTILOS.filter(e => !CERA.velas.some(v => v.id == e.id))].map(v => { const q = Object.assign(v, { ...DE_SERIE, ...v, ...DATOS[v.id] }); if (!q.quieto) q.hasta = 'todo'; return q; });
for (const v of VELAS) v.casa = CASA.includes(v.id);

/** Añade una vela hecha a medida. Cómo se hace: mac/AGENTS.md. */
const nuevas = [];
const nueva = v => { const q = Object.assign(v, { ...DE_SERIE, ...v }); q.id = 'mia-' + (v.id || v.n).toLowerCase(); q.n = v.n || v.id; q.en = v.en || q.n; q.mia = true; if (!q.quieto) q.hasta = 'todo'; VELAS.push(q); nuevas.push(q.id); return q; };

/* La app deja aquí el código de las que hay en su carpeta de velas. Una mal escrita no estropea las demás. */
const FALLOS = [];
for (const m of window.MIAS || []) try { const n = nuevas.length; (0, eval)(m.codigo); if (nuevas.length == n) FALLOS.push(m.nombre + ': no llama a nueva({...})'); } catch (e) { FALLOS.push(m.nombre + ': ' + e); }

const llano = s => String(s).normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
const cual = q => { const b = llano(q ?? ''); return VELAS.find(v => v.id == q) || VELAS.find(v => v.mia && 'mia-' + b == llano(v.id)) || VELAS.find(v => llano(v.n) == b || llano(v.en) == b || v.id == b); };

/* ---- Tiempo y altura: igual que src/Tiempos.cs ---- */
const SIEMPRE = 1000000, ALTO_MIN = 18, ALTO_CORTO = 224, ALTO_MAX = 252;
const PARADAS = [0, 5, 10, 15, 30, 45, 60, 75, 90, 105, 120, 135, 150, 165, 180, 210, 240, 270, 300, 330, 360, 420, 480, 540, 600, 660, 720, SIEMPRE];
const altoDe = min => min <= 720 ? ALTO_MIN + (ALTO_CORTO - ALTO_MIN) * Math.sqrt(Math.max(0, min / 720)) : Math.min(ALTO_MAX, ALTO_CORTO + (ALTO_MAX - ALTO_CORTO) * (min - 720) / 720);
const minutosDe = alto => PARADAS.reduce((m, p) => Math.abs(altoDe(p) - alto) < Math.abs(altoDe(m) - alto) ? p : m, 0);
const vecino = (min, hacia) => hacia > 0 ? PARADAS.find(p => p > min + .5) ?? SIEMPRE : [...PARADAS].reverse().find(p => p < min - .5) ?? 0;

/* ---- Textos ---- */
let ES = true, H12 = false;
const T = (es, en) => ES ? es : en;
const duracion = min => {
  if (min >= SIEMPRE) return '∞';
  if (min * 60 < 60) return Math.max(0, Math.ceil(min * 60)) + ' s';
  const m = Math.ceil(min - .001); if (m < 60) return m + ' min';
  if (m >= 2880) { const h = Math.ceil(m / 60); return Math.floor(h / 24) + T(' días', ' days') + (h % 24 ? ' ' + h % 24 + ' h' : ''); }
  return Math.floor(m / 60) + ' h' + (m % 60 ? ' ' + m % 60 + ' min' : '');
};
const hora = ms => new Date(ms).toLocaleTimeString(ES ? 'es' : 'en', { hour: 'numeric', minute: '2-digit', hour12: H12 });
const cuando = ms => (ms - Date.now() > 23.9 * 36e5 ? new Date(ms).toLocaleDateString(ES ? 'es' : 'en', { weekday: 'short' }) + ' ' : '') + hora(ms);

/* ---- Pintar una vela de pie ---- */
const FOTOGRAMAS = 28;
class Pintor {
  /** fijo: el lienzo de lo quieto. fuego: el de lo que se mueve, o el mismo si no se va a mover. */
  constructor(fijo, fuego = fijo) { this.fijo = fijo; this.fuego = fuego; this.clave = ''; this.fotos = []; this.deFotos = ''; }
  static alto(v, alto) { return v.salto ? Math.max(2, Math.round(alto / v.salto)) * v.salto : alto; }
  /** p = { x, suelo: dónde se apoya, en píxeles; k: píxeles por unidad; alto, l, t, humo, d: oscuro, txt }. Con debajo(c) se pinta algo antes. */
  quieto(v, p, debajo) {
    const clave = [v.id, p.x, p.suelo, p.k, p.alto, p.l, p.d, v.tiempo && p.txt, p.extra].join(); if (clave == this.clave) return false; this.clave = clave;
    const c = this.fijo.getContext('2d'), o = { h: p.alto + v.alza, l: p.l, t: 0, d: p.d, txt: p.txt, k: p.k };
    c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, this.fijo.width, this.fijo.height); if (debajo) { c.save(); debajo(c); c.restore(); }
    c.setTransform(p.k, 0, 0, p.k, p.x, p.suelo - o.h * p.k);
    if (p.l * v.resplandor > 0) { const l = p.luz || 180; c.globalAlpha = p.l * v.resplandor; c.drawImage(CERA.luz(), -l, (v.mecha ? -2 : -34) - l, 2 * l, 2 * l); c.globalAlpha = 1; }
    if (v.quieto) { c.save(); v.quieto(c, o); c.restore(); } return true;
  }
  /** Dónde va lo que se mueve, en píxeles: [x, y, ancho, alto] */
  sitio(v, p) { const k = p.k, y0 = p.suelo - (p.alto + v.alza) * k, arriba = 122, w = 2 * Math.round(74 * k); return [Math.round(p.x - w / 2), Math.floor(y0 - arriba * k), w, Math.ceil(((v.hasta == 'todo' ? p.alto + v.alza + 3 : Math.min(v.hasta, p.alto + v.alza)) + (v.lejos ? 100 : 0) + arriba) * k)]; }
  mueve(v, p) {
    const c = this.fuego.getContext('2d'), [x, y, w, h] = this.sitio(v, p), o = { h: p.alto + v.alza, l: p.l, t: p.t, humo: p.humo ?? -1, d: p.d, txt: p.txt, k: p.k };
    const pon = (g, ox, oy) => { g.setTransform(p.k, 0, 0, p.k, p.x - ox, p.suelo - o.h * p.k - oy); g.save(); if (o.humo >= 0 && !v.humea) humo(g, o); v.vivo(g, o); g.restore(); g.setTransform(1, 0, 0, 1, 0, 0); };
    if (this.fuego != this.fijo) { if (this.fuego.width != w || this.fuego.height != h) { this.fuego.width = w; this.fuego.height = h; } c.setTransform(1, 0, 0, 1, 0, 0); c.clearRect(0, 0, w, h); }
    const ox = this.fuego == this.fijo ? 0 : x, oy = this.fuego == this.fijo ? 0 : y;
    // Encendida del todo, los fotogramas se dibujan una vez y se repiten de ida y vuelta: gasta diez veces menos
    if (v.humea || o.humo >= 0 || Math.abs(p.l - 1) > .012 || this.fuego == this.fijo || p.prisa) { if (v.vivo) pon(c, ox, oy); return [x, y]; }
    const de = [v.id, w, h, p.k, p.d, (p.x - x), (p.suelo - o.h * p.k - y).toFixed(2), v.hasta == 'todo' && p.alto, v.tiempo && p.txt].join(); if (this.deFotos != de) { this.fotos = []; this.deFotos = de; }
    let n = Math.floor(p.t * 1000 / v.ritmo) % (2 * FOTOGRAMAS - 2); if (n >= FOTOGRAMAS) n = 2 * FOTOGRAMAS - 2 - n;
    if (!this.fotos[n]) { const f = document.createElement('canvas'); f.width = w; f.height = h; o.t = n * v.ritmo / 1000 + 3; o.l = 1; pon(f.getContext('2d'), x, y); this.fotos[n] = f; }
    c.drawImage(this.fotos[n], 0, 0); return [x, y];
  }
}
const humo = (c, o) => { const s = o.humo; c.beginPath(); c.moveTo(1, -10); for (let z = 3; z < Math.min(96, s * 52); z += 3) c.lineTo(1 + 5 * Math.sin(z * .085 - s * 1.7) * z / 60, -10 - z); c.lineCap = 'round'; traza(c, `rgba(${o.d ? '220,220,230' : '90,90,100'},${.5 * Math.max(0, 1 - s / 2)})`, 2.2); };
/** Espera a que estén cargadas las fotos que usan estas velas. */
const conFotos = (velas, que) => { const f = velas.flatMap(v => v.fotos || []).map(CERA.foto); Promise.all(f.map(i => i.decode().catch(() => { }))).then(que); };
