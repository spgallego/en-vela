// Pasa a SVG los punteros que se dibujaron para la app: node extra/punteros/exportar.mjs
// Los dibujos están en taller/estilos/cursores.js y apagar.js, hechos con canvas. Aquí se apunta lo que pintan.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';

const aqui = path.dirname(fileURLToPath(import.meta.url)), taller = path.join(aqui, '../../taller/estilos'), sale = path.join(aqui, 'svg');
const n = v => +v.toFixed(3);

class Apunta {                                   // lo justo de CanvasRenderingContext2D
  constructor() { this.m = [1, 0, 0, 1, 0, 0]; this.pila = []; this.sale = []; this.d = ''; this.e = { fillStyle: '#000', strokeStyle: '#000', lineWidth: 1, lineCap: 'butt', lineJoin: 'miter', globalAlpha: 1 }; for (const k in this.e) Object.defineProperty(this, k, { get: () => this.e[k], set: v => { this.e[k] = v; } }); }
  save() { this.pila.push([[...this.m], { ...this.e }]); }
  restore() { [this.m, this.e] = this.pila.pop(); }
  por(a, b, c, d, e, f) { const m = this.m; this.m = [m[0] * a + m[2] * b, m[1] * a + m[3] * b, m[0] * c + m[2] * d, m[1] * c + m[3] * d, m[0] * e + m[2] * f + m[4], m[1] * e + m[3] * f + m[5]]; }
  translate(x, y) { this.por(1, 0, 0, 1, x, y); }
  scale(x, y) { this.por(x, 0, 0, y, 0, 0); }
  rotate(g) { this.por(Math.cos(g), Math.sin(g), -Math.sin(g), Math.cos(g), 0, 0); }
  beginPath() { this.d = ''; }
  a(l, ...p) { this.d += l + p.map(n).join(' '); }
  moveTo(x, y) { this.a('M', x, y); }
  lineTo(x, y) { this.a(this.d ? 'L' : 'M', x, y); }
  bezierCurveTo(...p) { this.a('C', ...p); }
  quadraticCurveTo(...p) { this.a('Q', ...p); }
  closePath() { this.d += 'Z'; }
  arc(x, y, r, a, b, al = false) { this.ellipse(x, y, r, r, 0, a, b, al); }
  ellipse(x, y, rx, ry, giro, a, b, al = false) {
    const T = Math.PI * 2, en = g => [x + rx * Math.cos(g), y + ry * Math.sin(g)];
    if (Math.abs(b - a) >= T - 1e-6) { this.moveTo(...en(a)); this.a('A', rx, ry, 0, 1, 1, ...en(a + Math.PI)); this.a('A', rx, ry, 0, 1, 1, ...en(a)); return; }
    let s = al ? a - b : b - a; s = ((s % T) + T) % T; this.lineTo(...en(a)); if (rx > 0) this.a('A', rx, ry, 0, s > Math.PI ? 1 : 0, al ? 0 : 1, ...en(b));
  }
  roundRect(x, y, w, h, r) { this.moveTo(x + r, y); this.a('H', x + w - r); this.a('A', r, r, 0, 0, 1, x + w, y + r); this.a('V', y + h - r); this.a('A', r, r, 0, 0, 1, x + w - r, y + h); this.a('H', x + r); this.a('A', r, r, 0, 0, 1, x, y + h - r); this.a('V', y + r); this.a('A', r, r, 0, 0, 1, x + r, y); this.closePath(); }
  pon(estilo) { const t = this.m.map(n).join(' '), o = this.e.globalAlpha < 1 ? ` opacity="${n(this.e.globalAlpha)}"` : ''; this.sale.push(`<path d="${this.d}"${t == '1 0 0 1 0 0' ? '' : ` transform="matrix(${t})"`} ${estilo}${o}/>`); }
  fill() { this.pon(`fill="${this.e.fillStyle}"`); }
  stroke() { this.pon(`fill="none" stroke="${this.e.strokeStyle}" stroke-width="${n(this.e.lineWidth)}" stroke-linecap="${this.e.lineCap}" stroke-linejoin="${this.e.lineJoin}"`); }
}

const lienzo = () => ({ getContext: () => new Apunta() }), mundo = { window: {}, document: { createElement: lienzo }, Math, console };
vm.createContext(mundo);
const estilos = fs.readFileSync(path.join(taller, 'estilos.js'), 'utf8').split('/* ---- Utilidades de textura ---- */')[0];
for (const f of [estilos, ...['cursores.js', 'apagar.js'].map(f => fs.readFileSync(path.join(taller, f), 'utf8'))]) vm.runInContext(f, mundo);

fs.rmSync(sale, { recursive: true, force: true }); fs.mkdirSync(sale, { recursive: true });
let cuantos = 0;
const guarda = (nombre, f) => {
  const c = new Apunta(); f(c); cuantos++;
  fs.writeFileSync(path.join(sale, nombre + '.svg'), `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-20 -36 64 76" width="64" height="76">\n${c.sale.join('\n')}\n</svg>\n`);
};
for (const q of mundo.window.CURSORES) {
  if (q.id == 'pixel') continue;                 // ese se hace redondeando píxeles: no es un dibujo de trazos
  for (const [modo, que] of [['encender', 'enciende'], ['apagar', 'apaga']]) for (const p of [0, 1]) guarda(`${que}-${q.id}${p ? '-pulsado' : ''}`, c => q.pon(c, modo, p, 0));
}
for (const q of mundo.window.APAGAR) for (const p of [0, 1]) guarda(`apaga-${q.id == 'dedos' ? 'dedos2' : q.id}${p ? '-pulsado' : ''}`, c => q.pon(c, p, 0));
console.log(cuantos + ' SVG en ' + sale);
