/* La misma vela, en muchos estilos.
   Origen: el centro de la cara de arriba. La cera baja hasta y = h; el fuego sube hacia y negativa. 1 unidad = 1 de la app.
   quieto(c, o): lo que no se mueve (se guarda dibujado). vivo(c, o): lo que cambia en cada fotograma.
   o = { h alto de la cera, l encendida (0-1), t segundos, d fondo oscuro, txt duración, k píxeles por unidad } */
const TAU = Math.PI * 2;
const azar = s => () => { s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const mezcla = (a, b, k) => a + (b - a) * k, tope = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v;
const caja = (c, x, y, w, h, r = 0) => { c.beginPath(); c.roundRect(x, y, w, h, r); };
const poli = (c, p, cierra = true) => { c.beginPath(); p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); if (cierra) c.closePath(); };
const pinta = (c, f) => { c.fillStyle = f; c.fill(); };
const traza = (c, f, w = 1) => { c.strokeStyle = f; c.lineWidth = w; c.stroke(); };
const recorta = (c, forma, dentro) => { c.save(); forma(); c.clip(); dentro(); c.restore(); };
const tinta = o => o.d ? '#ffffff' : '#1a1a1f';
const lin = (c, x0, y0, x1, y1, ...p) => { const g = c.createLinearGradient(x0, y0, x1, y1); p.forEach((q, i) => Array.isArray(q) ? g.addColorStop(q[0], q[1]) : g.addColorStop(i / (p.length - 1), q)); return g; };
const rad = (c, x, y, r, ...p) => { const g = c.createRadialGradient(x, y, 0, x, y, r); p.forEach((q, i) => Array.isArray(q) ? g.addColorStop(q[0], q[1]) : g.addColorStop(i / (p.length - 1), q)); return g; };

/** Una llama: apoyada en (x, y), de media anchura W y altura H, con la punta vencida s. */
const gota = (c, x, y, W, H, s = 0) => {
  c.beginPath(); c.moveTo(x, y);
  c.bezierCurveTo(x - W * 1.3, y - H * .02, x - W * 1.15, y - H * .46, x - W * .38 + s * .45, y - H * .70);
  c.quadraticCurveTo(x - W * .08 + s * .8, y - H * .85, x + s, y - H);
  c.quadraticCurveTo(x + W * .14 + s * .75, y - H * .83, x + W * .42 + s * .4, y - H * .67);
  c.bezierCurveTo(x + W * 1.18, y - H * .44, x + W * 1.3, y - H * .02, x, y); c.closePath();
};
const baile = t => ({ s: 3 * Math.sin(t * 1.9) + 1.5 * Math.sin(t * 4.3 + 1), k: 1 + .05 * Math.sin(t * 3.1) + .03 * Math.sin(t * 7.7) });
const mecha = (c, col, w = 2, y = 9) => { c.lineCap = 'round'; c.beginPath(); c.moveTo(0, 1); c.quadraticCurveTo(.4, -y * .5, 1.4, -y); traza(c, col, w); };
const aura = (c, l, r = 92, col = '255,176,70', a = .34) => { if (l > 0) { c.fillStyle = rad(c, 0, -30, r, `rgba(${col},${a * l})`, [.35, `rgba(${col},${a * .38 * l})`], [1, `rgba(${col},0)`]); c.fillRect(-r, -30 - r, 2 * r, 2 * r); } };

/** Llama realista, para las de cera. */
const llamaReal = (c, o, e = 1) => {
  if (o.l < .02) return;
  const b = baile(o.t), H = 60 * e * b.k * o.l, W = 10 * e;
  c.globalAlpha = .35; gota(c, .8, -3, W * 1.25, H * 1.07, b.s); pinta(c, lin(c, 0, -3, 0, -H, 'rgba(255,140,30,0)', 'rgba(255,150,40,.8)', 'rgba(255,110,10,.5)'));
  c.globalAlpha = 1; gota(c, .8, -4, W, H, b.s); pinta(c, lin(c, 0, -4, 0, -H, [0, 'rgba(70,130,255,.35)'], [.14, 'rgba(255,170,70,.75)'], [.4, '#ffcf6b'], [.75, '#ffb23c'], [1, '#ff8a1c']));
  gota(c, .8, -11, W * .58, H * .66, b.s * .5); pinta(c, lin(c, 0, -11, 0, -H * .8, 'rgba(255,235,180,.5)', '#fff9e2', 'rgba(255,220,130,.7)'));
};

/* ---- Utilidades de textura ---- */
const guardadas = new Map();
const una = (clave, w, h, f) => { if (!guardadas.has(clave)) { const v = document.createElement('canvas'); v.width = w; v.height = h; f(v.getContext('2d'), w, h); guardadas.set(clave, v); } return guardadas.get(clave); };
const grano = (color, falta, semilla = 3) => una('grano' + color + falta + semilla, 160, 160, (g, w, h) => {
  const a = azar(semilla); g.fillStyle = color;
  for (let y = 0; y < h; y += 1) for (let x = 0; x < w; x += 1) { const v = a(); if (v > falta) { g.globalAlpha = tope(.55 + v * .6); g.fillRect(x, y, 1, 1); } }
});
const patron = (c, lienzo, k) => { const p = c.createPattern(lienzo, 'repeat'); p.setTransform(new DOMMatrix().scale(1 / k)); return p; };
const temblor = (a, j) => (a() - .5) * 2 * j;
const lapiz = (c, a, x1, y1, x2, y2, j = 1.1) => {
  c.beginPath(); c.moveTo(x1 + temblor(a, j), y1 + temblor(a, j));
  c.bezierCurveTo(mezcla(x1, x2, .3) + temblor(a, j), mezcla(y1, y2, .3) + temblor(a, j), mezcla(x1, x2, .7) + temblor(a, j), mezcla(y1, y2, .7) + temblor(a, j), x2 + temblor(a, j), y2 + temblor(a, j)); c.stroke();
};
const celdas = (c, filas, lado, x0, y0, color) => filas.forEach((f, j) => [...f].forEach((q, i) => { const k = color[q]; if (k) { c.fillStyle = k; c.fillRect(x0 + i * lado, y0 + j * lado, lado + .06, lado + .06); } }));

const ESTILOS = [
  {
    id: 'plana', n: 'Plana', q: 'Vector limpio, dos tonos', g: 'Limpias',
    quieto(c, o) {
      caja(c, -17, 0, 34, o.h, [6, 6, 0, 0]); pinta(c, '#ff6a55');
      recorta(c, () => caja(c, -17, 0, 34, o.h, [6, 6, 0, 0]), () => { c.fillStyle = '#e4483f'; c.fillRect(4, 0, 13, o.h); });
      c.beginPath(); c.moveTo(-17, 6); c.quadraticCurveTo(-17, 0, -11, 0); c.lineTo(11, 0); c.quadraticCurveTo(17, 0, 17, 6); c.lineTo(17, 22); c.arc(13, 22, 4, 0, Math.PI); c.lineTo(9, 14); c.arc(5.5, 14, 3.5, 0, Math.PI, true); c.lineTo(2, 34); c.arc(-3, 34, 5, 0, Math.PI); c.lineTo(-8, 16); c.arc(-12.5, 16, 4.5, 0, Math.PI, false); c.closePath(); pinta(c, '#ffd8c4');
    },
    vivo(c, o) {
      mecha(c, '#4a2430', 2.6, 8); if (o.l < .02) return; const b = baile(o.t);
      gota(c, 1, -6, 12, 52 * b.k * o.l, b.s); pinta(c, '#ff9a1f'); gota(c, 1, -7, 7, 32 * b.k * o.l, b.s * .4); pinta(c, '#ffe27a');
    }
  },
  {
    id: 'linea', n: 'Un solo trazo', q: 'Sin levantar el boli', g: 'Limpias',
    vivo(c, o) {
      const h = o.h - 1.4, b = baile(o.t), H = 46 * b.k * o.l, W = 11 * o.l, y = -9;
      const llama = () => { c.bezierCurveTo(-W * 1.5, y - H * .05, -W * 1.2, y - H * .5, b.s * o.l, y - H); c.bezierCurveTo(W * 1.2 + b.s * .2, y - H * .55, W * 1.5, y - H * .05, 0, y); };
      if (o.l > .02) { c.beginPath(); c.moveTo(0, y); llama(); pinta(c, '#ffc233'); }
      c.lineJoin = c.lineCap = 'round'; c.beginPath(); c.moveTo(-44, h); c.lineTo(-23, h); c.quadraticCurveTo(-17, h, -17, h - 6); c.lineTo(-17, 7); c.quadraticCurveTo(-17, 0, -10, 0); c.lineTo(-4, 0); c.quadraticCurveTo(0, 0, 0, y);
      if (o.l > .02) llama(); c.quadraticCurveTo(0, 0, 4, 0); c.lineTo(10, 0); c.quadraticCurveTo(17, 0, 17, 7); c.lineTo(17, h - 6); c.quadraticCurveTo(17, h, 23, h); c.lineTo(44, h); traza(c, tinta(o), 2.7);
    }
  },
  {
    id: 'letra', n: 'Letra i', q: 'La llama es el punto', g: 'Limpias',
    vivo(c, o) {
      const h = o.h, k = tinta(o); c.fillStyle = k;
      c.beginPath(); c.moveTo(-23, 2); c.quadraticCurveTo(-8, 1, 10, -5); c.lineTo(10, h - 13); c.quadraticCurveTo(11, h - 5, 25, h - 4.5); c.lineTo(25, h); c.lineTo(-25, h); c.lineTo(-25, h - 4.5); c.quadraticCurveTo(-11, h - 5, -10, h - 13); c.lineTo(-10, 15); c.quadraticCurveTo(-11, 7.5, -23, 6.5); c.closePath(); c.fill();
      if (o.l < 1) { c.globalAlpha = 1 - o.l; c.beginPath(); c.arc(0, -30, 11.5, 0, TAU); c.fill(); c.globalAlpha = 1; }
      if (o.l > .02) { const b = baile(o.t); gota(c, 0, -17, 12.5, 48 * b.k * o.l, b.s); pinta(c, lin(c, 0, -17, 0, -62, '#ff4d1f', '#ff8a1c', '#ffc12e')); }
    }
  },
  {
    id: 'minima', n: 'Mínima', q: 'Una cápsula y una luz', g: 'Limpias',
    quieto(c, o) { caja(c, -13, 0, 26, o.h, [13, 13, 0, 0]); pinta(c, lin(c, -13, 0, 13, 0, '#ffffff', '#f3f3f6', '#d9d9e0')); if (!o.d) traza(c, 'rgba(0,0,0,.07)', .7); },
    vivo(c, o) {
      if (o.l < .02) { c.beginPath(); c.arc(0, -19, 7, 0, TAU); pinta(c, o.d ? 'rgba(255,255,255,.16)' : 'rgba(0,0,0,.10)'); return; }
      const p = 1 + .035 * Math.sin(o.t * 2.1); c.save(); c.translate(0, -23); c.scale(1, 1.28); const g = 48 * p * o.l;
      c.fillStyle = rad(c, 0, 0, g, 'rgba(255,170,50,.75)', [.3, 'rgba(255,170,60,.34)'], [1, 'rgba(255,170,60,0)']); c.fillRect(-g, -g, 2 * g, 2 * g);
      c.beginPath(); c.arc(0, 0, 10.5 * p * o.l, 0, TAU); pinta(c, rad(c, 0, 3, 13, '#ffffff', '#fff3cf', '#ffc65a')); c.restore();
      recorta(c, () => caja(c, -13, 0, 26, o.h, [13, 13, 0, 0]), () => { c.fillStyle = rad(c, 0, -6, 50, `rgba(255,180,80,${.75 * o.l})`, 'rgba(255,190,100,0)'); c.fillRect(-13, 0, 26, 50); });
    }
  },
  {
    id: 'cristal', n: 'Cristal', q: 'Deja ver lo que hay detrás', g: 'Limpias',
    quieto(c, o) {
      const f = () => caja(c, -16, 0, 32, o.h, [15, 15, 4, 4]);
      f(); pinta(c, lin(c, -16, 0, 16, 0, 'rgba(255,255,255,.62)', 'rgba(255,255,255,.16)', 'rgba(255,255,255,.10)', 'rgba(255,255,255,.42)'));
      recorta(c, f, () => { f(); traza(c, o.d ? 'rgba(255,255,255,.35)' : 'rgba(60,80,130,.28)', 5); caja(c, -11.5, 9, 4, o.h - 20, 2); pinta(c, 'rgba(255,255,255,.75)'); caja(c, 9.5, 20, 1.8, o.h - 40, 1); pinta(c, 'rgba(255,255,255,.55)'); });
      f(); traza(c, lin(c, -16, 0, 16, o.h, 'rgba(255,255,255,1)', 'rgba(255,255,255,.35)', 'rgba(255,255,255,.9)'), 1.2);
      c.beginPath(); c.moveTo(0, 2); c.lineTo(0, o.h - 3); traza(c, o.d ? 'rgba(255,255,255,.28)' : 'rgba(60,70,100,.28)', 1);
    },
    vivo(c, o) {
      recorta(c, () => caja(c, -16, 0, 32, o.h, [15, 15, 4, 4]), () => { c.fillStyle = rad(c, 0, -4, 84, `rgba(255,160,50,${.8 * o.l})`, [.4, `rgba(255,140,70,${.36 * o.l})`], [1, 'rgba(255,110,120,0)']); c.fillRect(-16, 0, 32, 90); });
      mecha(c, o.d ? '#e8e8f0' : '#5a5f70', 1.4, 7); if (o.l < .02) return; const b = baile(o.t);
      aura(c, o.l, 70, '255,170,90', .4); for (const [e, a] of [[1.5, .16], [1.25, .3], [1, .9]]) { gota(c, .6, -5, 9 * e, 48 * b.k * o.l * (.8 + .2 * e), b.s); pinta(c, lin(c, 0, -5, 0, -52, `rgba(255,255,255,${a})`, `rgba(255,214,130,${a})`, `rgba(255,120,60,${a * .5})`)); }
    }
  },
  {
    id: 'aqua', n: 'Aqua', q: 'Gelatina brillante de 2001', g: 'De pantalla',
    quieto(c, o) {
      const f = () => caja(c, -17, 0, 34, o.h, [15, 15, 6, 6]); f(); pinta(c, lin(c, -17, 0, 17, 0, '#0a49b8', '#2f8bf0', '#69c1ff', '#2f8bf0', '#0a49b8'));
      recorta(c, f, () => { c.fillStyle = lin(c, 0, 0, 0, o.h, 'rgba(0,30,120,.45)', [.25, 'rgba(0,60,200,0)'], [.65, 'rgba(130,215,255,.25)'], [1, 'rgba(190,240,255,.85)']); c.fillRect(-17, 0, 34, o.h); caja(c, -11.5, 4, 13, o.h - 16, 6.5); pinta(c, lin(c, 0, 4, 0, o.h, 'rgba(255,255,255,.95)', [.3, 'rgba(255,255,255,.5)'], [1, 'rgba(255,255,255,.06)'])); });
      f(); traza(c, '#07398f', 1);
    },
    vivo(c, o) {
      mecha(c, '#20304f', 2.2, 8); if (o.l < .02) return; const b = baile(o.t), H = 52 * b.k * o.l; aura(c, o.l, 70, '255,180,60', .3);
      gota(c, 1, -6, 12.5, H, b.s); pinta(c, lin(c, 0, -6, 0, -56, '#ffe95c', '#ffb11a', '#f0560a')); traza(c, '#b93f00', .9); gota(c, -1.6, -20, 5, H * .55, b.s * .7); pinta(c, lin(c, 0, -20, 0, -50, 'rgba(255,255,255,.1)', 'rgba(255,255,255,.9)'));
    }
  },
  {
    id: 'win95', n: '1995', q: 'La cera es una barra de progreso', g: 'De pantalla',
    quieto(c, o) {
      const b = (x, y, w, h, a, d) => { c.fillStyle = a; c.fillRect(x, y, w, 1.6); c.fillRect(x, y, 1.6, h); c.fillStyle = d; c.fillRect(x, y + h - 1.6, w, 1.6); c.fillRect(x + w - 1.6, y, 1.6, h); };
      c.fillStyle = '#c0c0c0'; c.fillRect(-19, 0, 38, o.h); b(-19, 0, 38, o.h, '#ffffff', '#404040'); b(-17.4, 1.6, 34.8, o.h - 3.2, '#dfdfdf', '#808080'); c.fillStyle = '#ffffff'; c.fillRect(-13, 6, 26, o.h - 12); b(-13, 6, 26, o.h - 12, '#808080', '#ffffff');
      c.fillStyle = '#000080'; for (let y = 9.5; y + 8 < o.h - 7; y += 10) c.fillRect(-10, y, 20, 8);
    },
    vivo(c, o) {
      c.fillStyle = '#000'; c.fillRect(-1.25, -7.5, 2.5, 7.5); if (o.l < .02) return; const f = Math.floor(o.t * 5) % 2;
      const m = [['....k......', '...kk......', '...kyk.....', '..kryk.k...', '..kryykk...', '.krryyrk...', '.kryyyrrk..', 'krryywyrk..', 'kryywwyrk..', 'kryywwyrk..', '.kryyyrk...', '..kkkkk....'], ['.....k.....', '....kk.....', '...kyk.....', '..kyrk.....', '.kkyyrk....', '.kryyrrk...', '.kryyyrrk..', 'krywyyrrk..', 'krywwyyrk..', 'kryywwyrk..', '.kryyyrk...', '..kkkkk....']][f];
      celdas(c, m, 2.5, -11.2, -37, { k: '#000', r: '#ff0000', y: '#ffff00', w: '#fff' });
    }
  },
  {
    id: 'uno', n: '1 bit', q: 'Solo blanco y negro, 1984', g: 'De pantalla',
    quieto(c, o) {
      const p = 2, M = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5], n = Math.round(o.h / p);
      for (let j = 0; j < n; j++) for (let i = 0; i < 18; i++) {
        const borde = i == 0 || i == 17 || j == 0 || j == n - 1, u = i / 17, v = tope(1.12 - Math.pow(Math.max(0, u - .28) / .72, 1.25) * 1.05 - (u < .12 ? .25 : 0) - .15 * j / 90), got = (i > 3 && i < 7 && j > 2 && j < 14) || (i > 10 && i < 13 && j > 2 && j < 9);
        if (j == 0 && (i == 0 || i == 17)) continue; c.fillStyle = borde || (!got && v <= (M[(j % 4) * 4 + i % 4] + .5) / 16) ? '#000' : '#fff'; c.fillRect(-18 + i * p, j * p, p + .05, p + .05);
      }
    },
    vivo(c, o) {
      c.fillStyle = o.d && o.l < .5 ? '#fff' : '#000'; c.fillRect(-1, -8, 2, 8); if (o.l < .02) return; const f = Math.floor(o.t * 5) % 3;
      const m = [['......k.....', '.....kk.....', '.....kwk....', '....kwwk....', '....kwwwk...', '...kwwwwk...', '...kwwwwwk..', '..kwwwwwwk..', '..kwwkwwwwk.', '.kwwkwkwwwk.', '.kwwwkwkwwk.', '.kwwkwkwwwk.', '.kwwwkwkwk..', '..kwwkwwwk..', '...kwwwkk...', '....kkk.....'], ['.....k......', '.....kk.....', '....kwk.....', '....kwwk....', '...kwwwk....', '...kwwwwk...', '..kwwwwwk...', '..kwwwwwwk..', '.kwwwkwwwk..', '.kwwkwkwwwk.', '.kwkwkwkwwk.', '.kwwkwkwwwk.', '..kwwkwkwk..', '..kwwwkwwk..', '...kkwwkk...', '.....kk.....'], ['............', '.....k......', '.....kk.....', '....kwwk....', '....kwwk.k..', '...kwwwwkk..', '...kwwwwwk..', '..kwwwwwwk..', '..kwwkwwwwk.', '.kwwkwkwwwk.', '.kwkwkwkwwk.', '.kwwkwkwwwk.', '.kwwwkwkwk..', '..kwwwwwwk..', '...kwwwkk...', '....kkk.....']][f];
      celdas(c, m, 2, -11, -39, { k: '#000', w: '#fff' });
      if (Math.floor(o.t * 2.5) % 2) { c.fillStyle = tinta(o); for (let a = 0; a < 12; a++) { const x = Math.round(Math.cos(a / 12 * TAU) * 17) * 2, y = Math.round(Math.sin(a / 12 * TAU) * 17) * 2 - 24; if (y < 2) c.fillRect(x, y, 2, 2); } }
    }
  },
  {
    id: 'terminal', n: 'Terminal', q: 'Hecha de caracteres', g: 'De pantalla',
    vivo(c, o) {
      const cw = 5.6, ch = 8.6, f = Math.floor(o.t * 6), a = azar(Math.floor(o.t * 2) + 9); c.font = '700 9.2px "Cascadia Mono",Consolas,"Roboto Mono",monospace'; c.textAlign = 'center'; c.textBaseline = 'middle';
      const fila = (s, y, col) => { c.fillStyle = col; const m = (s.length - 1) / 2; [...s].forEach((q, i) => q != ' ' && c.fillText(q, (i - m) * cw, y)); }, v = o.d ? '#4dff9a' : '#0b7d43', n = Math.max(2, Math.floor(o.h / ch));
      const y0 = o.h - n * ch + ch / 2; fila('.-----.', y0, v);
      for (let j = 1; j < n; j++) { const b = j == 1 ? ' o  ' : j == 2 ? ' | :' : j == 3 ? ' ` :' : '  .:'; let s = [...(b + (j % 2 ? '%#' : '#%'))].slice(1); if (a() > .9) s[Math.floor(a() * 3)] = '\''; fila(j == n - 1 ? '|_____|' : '|' + s.join('').slice(0, 5) + '|', y0 + j * ch, v); }
      fila('|', y0 - ch * .95, v); if (o.l < .02) return;
      const m = [['  .  ', ' /(  ', '( )) ', '(( ))', " \\*/ "], ['   . ', '  )\\ ', ' (( )', '(( ))', " \\*/ "], ["  '  ", ' (\\  ', ' ))( ', '(( ))', " \\*/ "]][f % 3];
      m.forEach((s, i) => fila(s, y0 - ch * (6.4 - i) + 2, i < 2 ? '#ff6b1a' : i < 4 ? (o.d ? '#ffb02e' : '#e07a00') : (o.d ? '#fff3b0' : '#c25a00')));
    }
  },
  {
    id: 'boceto', n: 'Boceto', q: 'Lápiz que tiembla', g: 'A mano',
    vivo(c, o) {
      const a = azar(20 + Math.floor(o.t * 5) % 4), h = o.h, g = '#3d3d47'; caja(c, -17, 0, 34, h, 3); pinta(c, '#fdfcf8'); c.lineCap = 'round'; c.strokeStyle = g;
      recorta(c, () => caja(c, -17, 0, 34, h, 3), () => { c.lineWidth = .75; c.globalAlpha = .7; for (let y = -6; y < h + 20; y += 4.2) lapiz(c, a, 17, y, 3 + temblor(a, 2.5), y + 13, .9); c.globalAlpha = .5; for (let y = 10; y < h; y += 6.5) lapiz(c, a, 17, y, 10, y - 8, .8); });
      c.globalAlpha = .95; for (const w of [1.3, .8]) { c.lineWidth = w; lapiz(c, a, -17, 1, -17, h, 1.1); lapiz(c, a, 17, 0, 17, h, 1.1); lapiz(c, a, -20, h - .6, 21, h - .6, .9); c.beginPath(); c.ellipse(temblor(a, .6), 1 + temblor(a, .5), 17, 3.6, temblor(a, .02), 0, TAU); c.stroke(); }
      c.beginPath(); c.moveTo(-9, 4); c.quadraticCurveTo(-10, 22, -7, 25); c.quadraticCurveTo(-4, 23, -5, 5); c.stroke(); c.lineWidth = 1.7; c.strokeStyle = o.d ? '#d8d8e0' : g; lapiz(c, a, 0, 1, 1, -9, .5); if (o.l < .02) return;
      const b = baile(o.t), H = 50 * o.l * b.k; c.lineWidth = 1.2; c.strokeStyle = '#ffb21f'; recorta(c, () => gota(c, 1, -8, 11, H, b.s), () => { for (let y = -4; y > -H - 8; y -= 3) lapiz(c, a, -14, y, 15, y - 7, 1); });
      c.strokeStyle = '#f0641a'; c.lineWidth = 1.1; for (let i = 0; i < 3; i++) { gota(c, 1 + temblor(a, 1), -7 + temblor(a, 1), 11.5 + temblor(a, 1), H + temblor(a, 2.5), b.s + temblor(a, 1.5)); c.stroke(); }
    }
  },
  {
    id: 'ceras', n: 'Ceras', q: 'La que pintabas de peque', g: 'A mano',
    vivo(c, o) {
      const f = Math.floor(o.t * 3) % 2, a = azar(41 + f), h = o.h, P = (k, s = 3) => patron(c, grano(k, .30, s), 1.15); c.lineCap = c.lineJoin = 'round';
      caja(c, -17, 1, 34, h - 2, 4); pinta(c, '#fffaf0'); c.strokeStyle = P('#ef3e4a'); c.lineWidth = 4.6; c.beginPath(); c.moveTo(-14, 5); for (let y = 5; y < h - 4; y += 4.4) c.lineTo((Math.round(y / 4.4) % 2 ? 14 : -14) + temblor(a, 1.8), y + temblor(a, 1)); c.stroke();
      c.strokeStyle = P('#8c1f3a', 5); c.lineWidth = 3.2; c.beginPath(); c.moveTo(-17 + temblor(a, 1), h - 2); c.lineTo(-17 + temblor(a, 1.4), h / 2); c.lineTo(-18 + temblor(a, 1), 2); c.quadraticCurveTo(0, -4, 18, 2); c.lineTo(17 + temblor(a, 1.4), h / 2); c.lineTo(18, h - 2); c.closePath(); c.stroke();
      if (h > 60) { c.fillStyle = '#2b1420'; for (const x of [-6.5, 6.5]) { c.beginPath(); c.arc(x, 27, 2.1, 0, TAU); c.fill(); } c.beginPath(); c.arc(0, 30, 6.5, .25, Math.PI - .25); traza(c, '#2b1420', 2); }
      c.strokeStyle = P(o.d ? '#e9e2d8' : '#3b2a2a', 6); c.lineWidth = 2.8; c.beginPath(); c.moveTo(0, 0); c.lineTo(1, -9); c.stroke(); if (o.l < .02) return;
      const b = baile(o.t), H = 46 * o.l; c.strokeStyle = P('#ffcf1f', 7); c.lineWidth = 5; c.beginPath(); for (let i = 0; i < 9; i++) c.lineTo((i % 2 ? 1 : -1) * (9 - i) * .95 + b.s * i / 9, -13 - i * H / 11); c.stroke(); c.strokeStyle = P('#ff7a1a', 8); c.lineWidth = 3.2; gota(c, 0, -9, 13, H + 4, b.s); c.stroke();
      c.strokeStyle = P('#ffb81f', 9); c.lineWidth = 3; for (let i = 0; i < 9; i++) { const g = Math.PI * (1.02 + i * .12 - .0) , r = 33 + f * 2; c.beginPath(); c.moveTo(Math.cos(g) * r, -28 + Math.sin(g) * r); c.lineTo(Math.cos(g) * (r + 10), -28 + Math.sin(g) * (r + 10)); c.stroke(); }
    }
  },
  {
    id: 'tinta', n: 'Tinta', q: 'Una pincelada y un sello', g: 'A mano',
    quieto(c, o) {
      const a = azar(12), h = o.h; c.lineCap = 'round'; const k = o.d ? '244,240,232' : '22,20,24';
      for (let i = 0; i <= 96; i++) { const u = i / 96 * 2 - 1, x = u * 16.5 + temblor(a, .5), seca = .10 + .55 * Math.pow(Math.abs(u), 3) + a() * .28, y0 = -2 + temblor(a, 2.6) + 3 * u * u; let y = y0; const deriva = temblor(a, 1.1);
        while (y < h - 1) { const s = 9 + a() * 16, p = y / h; if (a() > seca * (.25 + 1.15 * p * p)) { c.strokeStyle = `rgba(${k},${.34 + a() * .5})`; c.lineWidth = .55 + a() * .95; c.beginPath(); c.moveTo(x + deriva * p, y); c.lineTo(x + deriva * (y + s) / h, Math.min(h, y + s)); c.stroke(); } y += s; } }
      c.fillStyle = `rgba(${k},.55)`; c.beginPath(); c.ellipse(-2, 1, 15.5, 4, -.05, 0, TAU); c.fill(); for (let i = 0; i < 8; i++) { c.beginPath(); c.arc(22 + a() * 9, 6 + a() * 40, .4 + a() * 1.1, 0, TAU); c.fill(); }
      if (h > 70) { caja(c, 21, h - 19, 13, 13, 1.6); pinta(c, '#c9291e'); c.strokeStyle = '#fff4ea'; c.lineWidth = 1.1; for (const p of [[[24, h - 15.5], [31, h - 15.5]], [[27.5, h - 17], [27.5, h - 9]], [[24, h - 11.5], [27, h - 13], [31, h - 8.8]], [[24, h - 8.6], [26, h - 11]]]) { poli(c, p, false); c.stroke(); } }
    },
    vivo(c, o) {
      mecha(c, o.d ? '#f4f0e8' : '#161418', 2, 9); if (o.l < .02) return; const b = baile(o.t * .7), H = 54 * b.k * o.l;
      c.globalAlpha = .18; gota(c, 1, -5, 16, H + 9, b.s); pinta(c, '#e2412b'); c.globalAlpha = .9; gota(c, 1, -9, 9.5, H, b.s); pinta(c, lin(c, 0, -9, 0, -H, 'rgba(222,60,38,.55)', '#d62c1c', '#e8502d')); c.globalAlpha = .5; gota(c, 0, -13, 3.4, H * .5, b.s * .4); pinta(c, '#ffc9a0'); c.globalAlpha = 1;
    }
  },
  {
    id: 'acuarela', n: 'Acuarela', q: 'Aguada que se corre', g: 'A mano',
    quieto(c, o) {
      const a = azar(77); aguada(c, a, [[-17, 0], [17, 0], [17, o.h * .62], [-17, o.h * .62]], '#f0567f', 26, 3.6); aguada(c, a, [[-17, o.h * .34], [17, o.h * .30], [17, o.h - 1], [-17, o.h - 1]], '#5b63d6', 26, 3.6); aguada(c, a, [[4, 4], [16, 4], [16, o.h - 6], [8, o.h - 6]], '#6b2f8f', 14, 3);
      c.globalAlpha = .28; for (let i = 0; i < 3; i++) { c.beginPath(); for (let y = 0; y <= o.h; y += 9) c.lineTo(-17.5 + temblor(a, 1), y); for (let y = o.h; y >= 0; y -= 9) c.lineTo(17.5 + temblor(a, 1), y); c.closePath(); traza(c, '#5c2a86', .7); } c.globalAlpha = 1;
    },
    vivo(c, o) {
      mecha(c, o.d ? '#cbb9e8' : '#4a2c60', 1.8, 9); if (o.l < .02) return; const f = Math.floor(o.t * 3.2) % 4, k = Math.round(o.k * 4) / 4;
      const v = una('ac' + f + k, 130 * k, 130 * k, g => { g.scale(k, k); g.translate(65, 112); const a = azar(90 + f * 7), s = [0, 3, 1, -3][f]; const G = (W, H, n = 22) => [...Array(n)].map((_, i) => { const q = i / n * TAU, y = (1 - Math.cos(q)) / 2; return [Math.sin(q) * W * Math.pow(Math.sin(Math.PI * Math.pow(y, .62)), .8) + s * y * y, -7 - y * H]; });
        aguada(g, a, G(24, 76), '#ffb84d', 6, 5, .022); aguada(g, a, G(13, 58), '#ff8a1f', 18, 2.4); aguada(g, a, G(8, 38), '#ffcf3a', 20, 1.8); aguada(g, a, G(4, 16), '#e0315a', 7, 1); });
      c.globalAlpha = o.l; c.drawImage(v, -65, -112, 130, 130); c.globalAlpha = 1;
    }
  },
  {
    id: 'grabado', n: 'Grabado', q: 'De libro del siglo XIX', g: 'Impresas',
    quieto(c, o) {
      const k = '#1c1712', h = o.h; caja(c, -17, 0, 34, h, 1); pinta(c, '#f7efdc');
      recorta(c, () => caja(c, -17, 0, 34, h, 1), () => { c.strokeStyle = k; for (let y = 3; y < h + 4; y += 2.3) { const L = (x0, x1, w) => { c.beginPath(); for (let x = x0; x <= x1 + .01; x += 1.5) c.lineTo(x, y + 3.4 * Math.sqrt(1 - (x / 17.2) ** 2)); c.lineWidth = w; c.stroke(); }; L(-17, -11, .8); L(1, 17, .45); L(6, 17, .75); L(10.5, 17, 1.15); } c.lineWidth = .5; for (let x = 11; x < 17; x += 1.7) { c.beginPath(); c.moveTo(x, 4); c.lineTo(x, h); c.stroke(); } });
      c.beginPath(); c.ellipse(0, 1.5, 17, 3.6, 0, 0, TAU); pinta(c, '#f7efdc'); traza(c, k, 1); for (const r of [12.5, 8]) { c.beginPath(); c.ellipse(0, 1.8, r, r * .2, 0, .3, Math.PI * 1.1); traza(c, k, .6); }
      for (const [x, l, w] of [[-10, 30, 4], [-3, 17, 3.2], [6, 24, 3.6]]) { c.beginPath(); c.moveTo(x - w * .7, 4); c.lineTo(x - w * .5, l); c.arc(x, l, w * .55, Math.PI, 0, true); c.lineTo(x + w * .7, 4); pinta(c, '#f7efdc'); traza(c, k, .7); }
      caja(c, -17, 1.5, 34, h - 1.5, 1); c.beginPath(); c.moveTo(-17, 1.5); c.lineTo(-17, h); c.lineTo(17, h); c.lineTo(17, 1.5); traza(c, k, 1.1);
    },
    vivo(c, o) {
      const k = o.d ? '#f2e8d2' : '#1c1712'; mecha(c, k, 1.6, 9); if (o.l < .02) return; const b = baile(o.t), H = 52 * o.l * b.k;
      for (let i = 0; i < 44; i++) { const g = -Math.PI * .5 + (i - 21.5) / 44 * TAU * .80, r0 = 34 + (i % 2) * 4, r1 = r0 + [17, 7, 12, 7][i % 4] + 2 * Math.sin(o.t * 2 + i * 2.4); c.beginPath(); c.moveTo(Math.cos(g) * r0, -30 + Math.sin(g) * r0); c.lineTo(Math.cos(g) * r1, -30 + Math.sin(g) * r1); traza(c, k, .75); }
      gota(c, 1, -7, 11, H, b.s); pinta(c, '#f7efdc'); traza(c, '#1c1712', 1.1); recorta(c, () => gota(c, 1, -7, 11, H, b.s), () => { for (let i = 1; i < 6; i++) { gota(c, 2.6 + i * .5, -7, 11 - i * 1.7, H - i * 4.6, b.s); traza(c, '#1c1712', .45); } }); gota(c, 0, -9, 3.4, H * .42, b.s * .3); pinta(c, '#f7efdc'); traza(c, '#1c1712', .5);
    }
  },
  {
    id: 'comic', n: 'Cómic', q: 'Tramas y línea gorda', g: 'Impresas',
    quieto(c, o) {
      const f = () => caja(c, -17, 0, 34, o.h, [5, 5, 1, 1]); f(); pinta(c, '#ff3b30');
      recorta(c, f, () => { c.fillStyle = '#9c0f2e'; for (let j = 0, y = 2; y < o.h; y += 3.6, j++) for (let x = -1 + (j % 2) * 2.1; x < 19; x += 4.2) { c.beginPath(); c.arc(x, y, tope((x + 3) / 9, 0, 2.15), 0, TAU); c.fill(); } caja(c, -12, 28, 3.6, Math.max(0, o.h - 60), 2); pinta(c, '#fff'); caja(c, -12, 19, 3.6, 5, 2); pinta(c, '#fff'); });
      c.beginPath(); c.moveTo(-17, 5); c.quadraticCurveTo(-17, 0, -12, 0); c.lineTo(12, 0); c.quadraticCurveTo(17, 0, 17, 5); c.lineTo(17, 20); c.arc(12.5, 20, 4.5, 0, Math.PI); c.lineTo(8, 13); c.arc(5, 13, 3, 0, Math.PI, true); c.arc(-3, 15, 5, 0, Math.PI); c.lineTo(-8, 10); c.arc(-12.5, 11, 4.5, 0, Math.PI); c.closePath(); pinta(c, '#fff'); traza(c, '#111', 2.4); f(); traza(c, '#111', 3.4);
    },
    vivo(c, o) {
      if (o.l > .02) { const r = 1 + .03 * Math.sin(o.t * 9), p = []; for (let i = 0; i < 26; i++) { const g = i / 26 * TAU + .1, d = (i % 2 ? 31 : [47, 42, 50, 44][(i >> 1) % 4]) * r * o.l; p.push([Math.cos(g) * d, -29 + Math.sin(g) * d]); } c.lineJoin = 'miter'; c.save(); c.beginPath(); c.rect(-80, -110, 160, 109.5); c.clip(); poli(c, p); pinta(c, '#ffe600'); c.save(); poli(c, p); c.clip(); c.fillStyle = '#ff9d00'; for (let y = -84, j = 0; y < 20; y += 4, j++) for (let x = -52 + (j % 2) * 2.3; x < 54; x += 4.6) { const d = Math.hypot(x, y + 29); if (d > 22) { c.beginPath(); c.arc(x, y, tope((d - 22) / 14, 0, 1.75), 0, TAU); c.fill(); } } c.restore(); poli(c, p); traza(c, '#111', 2.4); c.restore(); }
      mecha(c, o.d && o.l < .5 ? '#fff' : '#111', 3, 8); if (o.l < .02) return; const b = baile(Math.floor(o.t * 8) / 8); c.lineJoin = 'round'; gota(c, 1, -6, 12, 46 * o.l * b.k, b.s); pinta(c, '#ff3b30'); traza(c, '#111', 2.8); gota(c, 1, -8, 6.4, 25 * o.l, b.s * .3); pinta(c, '#fff');
    }
  },
  {
    id: 'riso', n: 'Risografía', q: 'Dos tintas mal casadas', g: 'Impresas',
    quieto(c, o) {
      const f = (x, y) => caja(c, -17 + x, y, 34, o.h - y, [4, 4, 0, 0]); f(0, 0); pinta(c, '#ff5fb7'); c.globalCompositeOperation = 'multiply'; c.fillStyle = lin(c, -17, 0, 19, 0, 'rgba(30,110,215,0)', [.35, 'rgba(30,110,215,.10)'], [1, 'rgba(30,110,215,.95)']); f(2.4, 1.6); c.fill();
      c.beginPath(); c.moveTo(-14.6, 1.6); c.lineTo(19.4, 1.6); c.lineTo(19.4, 15); c.quadraticCurveTo(14, 26, 11, 13); c.quadraticCurveTo(7, 6, 3, 18); c.quadraticCurveTo(-1, 42, -5, 18); c.quadraticCurveTo(-9, 8, -14.6, 15); c.closePath(); pinta(c, 'rgba(30,110,215,.88)'); c.globalCompositeOperation = 'destination-out'; c.fillStyle = patron(c, grano('#000', .86, 21), o.k * .9); c.fillRect(-20, -2, 44, o.h + 4); c.globalCompositeOperation = 'source-over';
    },
    vivo(c, o) {
      mecha(c, '#1e6ed7', 2.6, 9); if (o.l < .02) return; const b = baile(Math.floor(o.t * 6) / 6), k = Math.round(o.k * 2) / 2, v = una('riso' + k, 120 * k, 120 * k, () => { }), g = v.getContext('2d'); g.setTransform(1, 0, 0, 1, 0, 0); g.globalCompositeOperation = 'source-over'; g.clearRect(0, 0, v.width, v.height); g.scale(k, k); g.translate(60, 105);
      gota(g, 0, -6, 14, 56 * b.k * o.l, b.s); pinta(g, '#ffe83d'); g.globalCompositeOperation = 'multiply'; gota(g, 3, -5, 8.5, 38 * b.k * o.l, b.s * .6); pinta(g, '#ff5fb7'); g.globalCompositeOperation = 'destination-out'; g.fillStyle = patron(g, grano('#000', .88, 23), k * .9); g.fillRect(-40, -80, 80, 80); g.globalCompositeOperation = 'source-over'; c.drawImage(v, -60, -105, 120, 120);
    }
  },
  {
    id: 'bauhaus', n: 'Bauhaus', q: 'Círculo, cuadrado, triángulo', g: 'Impresas',
    quieto(c, o) {
      const L = 34, C = ['#d8321f', '#1d4f9f', '#f3ead7', '#f2b41b', '#141414']; recorta(c, () => caja(c, -17, 0, L, o.h), () => {
        for (let i = 0; i * L < o.h; i++) { const y = i * L, m = i % 5; c.save(); c.translate(0, y);
          c.fillStyle = [C[0], C[2], C[1], C[3], C[2]][m]; c.fillRect(-17, 0, L, L + .2);
          if (m == 0) { c.beginPath(); c.moveTo(17, 34); c.arc(17, 34, 34, Math.PI, Math.PI * 1.5); pinta(c, C[4]); c.beginPath(); c.moveTo(17, 34); c.arc(17, 34, 17, Math.PI, Math.PI * 1.5); pinta(c, C[2]); }
          if (m == 1) { c.beginPath(); c.arc(0, 17, 11, 0, TAU); pinta(c, C[3]); c.beginPath(); c.arc(0, 17, 11, -Math.PI / 2, Math.PI / 2); pinta(c, C[0]); }
          if (m == 2) { poli(c, [[-17, 0], [17, 34], [-17, 34]]); pinta(c, C[2]); poli(c, [[-17, 17], [0, 34], [-17, 34]]); pinta(c, C[4]); }
          if (m == 3) { c.fillStyle = C[4]; for (let x = -17; x < 17; x += 8.5) c.fillRect(x, 0, 4.25, 34); }
          if (m == 4) { c.beginPath(); c.moveTo(-17, 0); c.arc(-17, 0, 34, 0, Math.PI / 2); pinta(c, C[1]); } c.restore(); } });
    },
    vivo(c, o) {
      c.fillStyle = tinta(o); c.fillRect(-1.5, -9, 3, 9); c.save(); c.translate(0, -31); if (o.l < .5) { c.beginPath(); c.arc(0, 0, 16, 0, TAU); traza(c, tinta(o), 2.2); c.restore(); return; }
      c.rotate(.13 * Math.sin(o.t * 1.6)); const p = 1 + .03 * Math.sin(o.t * 3); c.scale(p, p); c.beginPath(); c.arc(0, 0, 19, 0, TAU); pinta(c, '#f2b41b'); c.beginPath(); c.arc(0, 0, 19, Math.PI * .5, Math.PI * 1.5); pinta(c, '#d8321f'); poli(c, [[-9, 8], [0, -30], [9, 8]]); pinta(c, '#f3ead7'); poli(c, [[0, 8], [0, -30], [9, 8]]); pinta(c, '#141414'); c.restore();
    }
  },
  {
    id: 'vidriera', n: 'Vidriera', q: 'Plomo y vidrio de color', g: 'De taller',
    quieto(c, o) { vidrios(c, o, 0); },
    vivo(c, o) {
      if (o.l > .01) { c.globalAlpha = o.l; vidrios(c, o, 1); c.globalAlpha = 1; }
    }
  },
  {
    id: 'papel', n: 'Papel', q: 'Capas recortadas', g: 'De taller',
    quieto(c, o) {
      const s = () => { c.shadowColor = 'rgba(40,10,20,.42)'; c.shadowBlur = 4 * o.k; c.shadowOffsetX = 1.2 * o.k; c.shadowOffsetY = 1.8 * o.k; }, h = o.h;
      const tira = (x0, amp, col, fase) => { c.beginPath(); c.moveTo(18, 0); c.lineTo(18, h); c.lineTo(x0, h); for (let y = h; y >= 0; y -= 4) c.lineTo(x0 + amp * Math.sin(y * .075 + fase), y); c.closePath(); pinta(c, col); };
      c.save(); s(); caja(c, -18, 0, 36, h, 2); pinta(c, '#ffd9c9'); c.restore(); recorta(c, () => caja(c, -18, 0, 36, h, 2), () => { s(); tira(-7, 3, '#ffb39c', 0); tira(2, 3.4, '#f77f6e', 1.4); tira(10, 2.6, '#d9485a', 2.9); });
      c.save(); s(); c.beginPath(); c.moveTo(-20, -2); c.lineTo(20, -2); c.lineTo(20, 14); c.arc(15.5, 14, 4.5, 0, Math.PI); c.arc(8, 13, 3, 0, Math.PI, true); c.lineTo(5, 27); c.arc(0, 27, 5, 0, Math.PI); c.lineTo(-5, 14); c.arc(-8, 14, 3, 0, Math.PI, true); c.lineTo(-11, 20); c.arc(-15.5, 20, 4.5, 0, Math.PI); c.closePath(); pinta(c, '#fffaf2'); c.restore();
    },
    vivo(c, o) {
      c.save(); c.shadowColor = 'rgba(40,10,20,.4)'; c.shadowBlur = 3.4 * o.k; c.shadowOffsetX = 1 * o.k; c.shadowOffsetY = 1.5 * o.k; c.fillStyle = '#4b2a3a'; c.fillRect(-1.6, -9, 3.2, 8);
      if (o.l > .02) { const b = baile(o.t), H = o.l * b.k; [['#ffedc2', 25, 74, 2], ['#e8432f', 15, 56, -6], ['#ff8c2b', 11, 43, -8], ['#ffc83d', 7.4, 30, -10], ['#fff6d6', 4, 17, -12]].forEach(([k, W, h, y], i) => { if (!i) { c.beginPath(); for (let j = 0; j <= 60; j++) { const g = j / 60 * TAU, r = (35 + 2.4 * Math.cos(g * 15 + o.t * .4)) * o.l; c.lineTo(Math.cos(g) * r, -32 + Math.sin(g) * r); } c.save(); const q = new Path2D(); q.rect(-90, -120, 180, 117); c.clip(q); pinta(c, k); c.restore(); } else { gota(c, 0, y, W, h * H, b.s * (1 - i * .16)); pinta(c, k); } }); } c.restore();
    }
  },
  {
    id: 'facetas', n: 'Facetas', q: 'Papiroflexia de triángulos', g: 'De taller',
    quieto(c, o) {
      const a = azar(8), X = [-17, -5, 6, 17], F = []; for (let y = 0, j = 0; y < o.h + 24; y += 21, j++) F.push(X.map((x, i) => [x + (i % 3 ? temblor(a, 3.5) : 0), Math.max(0, j ? y + temblor(a, 6) : i == 1 ? 3 : i == 2 ? 2 : 0)]));
      recorta(c, () => caja(c, -17, 0, 34, o.h), () => { for (let j = 0; j + 1 < F.length; j++) for (let i = 0; i < 3; i++) { const [p, q, r, s] = [F[j][i], F[j][i + 1], F[j + 1][i + 1], F[j + 1][i]]; (((i + j) % 2) ? [[p, q, r], [p, r, s]] : [[p, q, s], [q, r, s]]).forEach(t => { const x = (t[0][0] + t[1][0] + t[2][0]) / 3, L = 73 - x * 1.05 + temblor(a, 8), H = 268 + temblor(a, 10) + x * .9; poli(c, t); const k = `hsl(${H} 62% ${L}%)`; pinta(c, k); traza(c, k, .5); }); } });
    },
    vivo(c, o) {
      c.fillStyle = o.d ? '#d9cff5' : '#3b2a5c'; c.fillRect(-1.2, -8, 2.4, 8); if (o.l < .02) return; const b = baile(o.t), H = 56 * o.l * b.k, s = b.s, P = { b: [0, -5], l: [-12 * o.l, -20], r: [12 * o.l, -19], m: [1 + s * .1, -24], L: [-8 + s * .4, -5 - H * .52], R: [8.5 + s * .4, -5 - H * .50], u: [s * .6, -5 - H * .62], t: [s, -5 - H] };
      [['b', 'l', 'm', '#ffcf4a'], ['b', 'm', 'r', '#ff9f2e'], ['l', 'L', 'm', '#ffe27d'], ['m', 'R', 'r', '#ff7a2a'], ['L', 'u', 'm', '#fff0b3'], ['u', 'R', 'm', '#ffb23a'], ['L', 't', 'u', '#ff9a30'], ['t', 'R', 'u', '#f0541e']].forEach(([x, y, z, k]) => { poli(c, [P[x], P[y], P[z]]); pinta(c, k); traza(c, k, .5); });
    }
  },
  {
    id: 'voxel', n: 'Vóxel', q: 'Cubitos en isométrica', g: 'De taller',
    quieto(c, o) {
      const s = 7, n = Math.ceil(o.h / s); recorta(c, () => c.rect ? (c.beginPath(), c.rect(-40, -14, 80, o.h + 14)) : 0, () => { for (let z = 0; z < n; z++) { const j = n - 1 - z; for (let x = 0; x < 3; x++) for (let y = 0; y < 3; y++) if (x == 2 || y == 2 || !j) { const g = j < [2, 4, 1, 3, 1, 2, 5, 1, 3][(x * 3 + y)]; cubo(c, s, x - 1, y - 1, -j, g ? ['#ffffff', '#f3ead9', '#dccfb8'] : ['#ffe3b0', '#f3c987', '#d79f5c'], 7 + (n * s - o.h) * 0); } } });
    },
    vivo(c, o) {
      const s = 7; for (let i = 0; i < 1; i++) cubo(c, s * .6, 0, 0, 1.5, ['#5a4040', '#3c2a2c', '#2a1c1f'], -1); if (o.l < .02) return; const f = Math.floor(o.t * 6) % 4, A = [[0, 0, 0], [1, 0, 0], [0, 1, 0], [-1, 0, 0], [0, -1, 0], [0, 0, 1], [1, 0, 1], [0, 1, 1], [-1, 0, 1], [0, -1, 1], [0, 0, 2], f % 2 ? [1, 0, 2] : [0, 1, 2], [0, 0, 3], [f == 1 ? 1 : 0, 0, 4], ...(f == 3 ? [[0, 0, 5]] : [])];
      A.sort((p, q) => p[2] - q[2] || p[0] + p[1] - q[0] - q[1]).forEach(([x, y, z]) => cubo(c, s, x, y, z + 1.9, z < 1 ? ['#fff2b0', '#ffd95a', '#ffb52e'] : z < 3 ? ['#ffd15a', '#ffab2e', '#f58220'] : ['#ff9a3c', '#f3701f', '#d94f12'], 0));
    }
  },
  {
    id: 'ladrillos', n: 'Ladrillos', q: 'Encajan de dos en dos', g: 'De taller',
    quieto(c, o) {
      const K = [['#e3342b', '#b51f1a', '#ff6a5e'], ['#ffcc18', '#d99a00', '#ffe27a'], ['#1f6fd1', '#124b98', '#62a4f2'], ['#2f9e4a', '#1c7031', '#6cc983'], ['#ffffff', '#cfd2da', '#ffffff']], L = 16; for (const x of [-12, 0, 12]) { caja(c, x - 4, -4, 8, 6, [1.4, 1.4, 0, 0]); pinta(c, lin(c, x - 4, 0, x + 4, 0, K[0][2], K[0][0], K[0][1])); }
      recorta(c, () => { c.beginPath(); c.rect(-20, 0, 40, o.h); }, () => { for (let i = 0; i * L < o.h; i++) { const [k, s, b] = K[i % 5], y = i * L, trozo = (x, w) => { caja(c, x, y, w, L, 1); pinta(c, k); c.fillStyle = b; c.fillRect(x + .8, y + .8, w - 1.6, 1.4); c.fillStyle = s; c.fillRect(x, y + L - 2.4, w, 2.4); c.fillRect(x + w - 1.8, y, 1.8, L); traza(c, 'rgba(0,0,0,.16)', .6); }; if (i % 2) { trozo(-18, 12); trozo(-6, 24); } else trozo(-18, 36); } });
    },
    vivo(c, o) {
      caja(c, -2.2, -9, 4.4, 6, 1); pinta(c, '#2a2a30'); if (o.l < .02) return; const b = baile(Math.floor(o.t * 7) / 7), H = 50 * o.l; c.save(); c.rotate(b.s * .012); caja(c, -5, -11, 10, 5, 1); pinta(c, '#f0641a'); gota(c, 0, -9, 12.5, H, b.s * .5); pinta(c, lin(c, -12, 0, 12, 0, '#ffb347', '#ff8a1c', '#e85a10')); traza(c, 'rgba(150,40,0,.35)', .8); gota(c, -1.5, -13, 6, H * .58, b.s * .3); pinta(c, 'rgba(255,236,150,.92)'); caja(c, -7.4, -31, 2, 10, 1); pinta(c, 'rgba(255,255,255,.85)'); c.restore();
    }
  },
  {
    id: 'punto', n: 'Punto de cruz', q: 'Bordada, hilo a hilo', g: 'De taller',
    quieto(c, o) {
      const s = 3.6, M = ['rrrrrrrrrr', 'rrrrrrrrrr', 'wwwwwwwwww', 'wrwwrrwwrw', 'wwrrwwrrww', 'wrwwrrwwrw', 'wwwwwwwwww', 'rrrrrrrrrr', 'rrrrwwrrrr', 'rwrrwwrrwr', 'rrwrwwrwrr', 'rrrwwwwrrr', 'wwwwggwwww', 'rrrwwwwrrr', 'rrwrwwrwrr', 'rwrrwwrrwr', 'rrrrwwrrrr', 'rrrrrrrrrr', 'wwwwwwwwww', 'gwgwgwgwgw', 'wgwgwgwgwg', 'wwwwwwwwww']; const K = { r: ['#c8253c', '#8e1226', '#e8566a'], w: ['#fbf6ec', '#cfc5b2', '#ffffff'], g: ['#2f7d5b', '#1c5239', '#5aa984'] };
      for (let j = 0; j * s < o.h - .5; j++) [...M[j % M.length]].forEach((q, i) => cruz(c, -18 + i * s, j * s, s, K[q]));
    },
    vivo(c, o) {
      const s = 3.6, Y = { y: ['#ffc830', '#c98a00', '#ffe388'], o: ['#f5791f', '#b04c07', '#ffa863'], w: ['#fff3c4', '#dcc57e', '#ffffff'], k: ['#4a3a3a', '#2a2020', '#776363'] }; cruz(c, -1.8, -3.6, s, Y.k); cruz(c, -1.8, -7.2, s, Y.k); if (o.l < .02) return; const f = Math.floor(o.t * 4) % 2;
      [['...o....', '...oo...', '..ooo...', '..oyoo..', '.ooyyo..', '.oyyyoo.', 'ooywyyo.', 'oyywwyo.', 'oyywwyo.', '.oyyyo..', '..ooo...'], ['....o...', '...oo...', '...ooo..', '..ooyo..', '..oyyoo.', '.ooyyyo.', '.oyywyoo', '.oywwyyo', '.oywwyyo', '..oyyyo.', '...ooo..']][f].forEach((r, j) => [...r].forEach((q, i) => q != '.' && cruz(c, (i - 3.5 - .5 + (f ? -.5 : .5)) * s, -7.2 - (11 - j) * s, s, Y[q])));
    }
  },
  {
    id: 'plano', n: 'Plano técnico', q: 'La cota dice cuánto queda', g: 'Impresas',
    quieto(c, o) {
      const h = o.h, k = o.d ? '#9cc4ff' : '#1f57c8'; caja(c, -17, 0, 34, h); pinta(c, '#1f57c8'); recorta(c, () => caja(c, -17, 0, 34, h), () => { c.strokeStyle = 'rgba(255,255,255,.2)'; c.lineWidth = .5; for (let y = 0; y < h; y += 6) { c.beginPath(); c.moveTo(-17, y); c.lineTo(17, y); c.stroke(); } for (let x = -12; x < 17; x += 6) { c.beginPath(); c.moveTo(x, 0); c.lineTo(x, h); c.stroke(); } });
      c.beginPath(); c.rect(-15.6, 1.4, 31.2, h - 2.8); traza(c, '#fff', 1); c.setLineDash([9, 2.5, 2, 2.5]); c.beginPath(); c.moveTo(0, 3); c.lineTo(0, h - 3); traza(c, 'rgba(255,255,255,.9)', .8); c.setLineDash([]);
      c.beginPath(); c.moveTo(20, .5); c.lineTo(37, .5); c.moveTo(20, h - .5); c.lineTo(37, h - .5); c.moveTo(32, 2); c.lineTo(32, h - 2); traza(c, k, .9); for (const [y, s] of [[.8, 1], [h - .8, -1]]) { poli(c, [[32, y], [29.6, y + 7 * s], [34.4, y + 7 * s]]); pinta(c, k); }
      c.font = '600 11px "Segoe UI",Inter,sans-serif'; c.textAlign = 'center'; c.save(); c.translate(43, h / 2); c.rotate(-Math.PI / 2); c.fillStyle = k; c.fillText(o.txt || '4 h', 0, 0); c.restore();
    },
    vivo(c, o) {
      const k = o.d ? '#cfe2ff' : '#1f57c8'; c.beginPath(); c.moveTo(0, 0); c.lineTo(0, -9); traza(c, k, 1.6); if (o.l < .02) return; const b = baile(o.t), H = 50 * b.k * o.l; c.beginPath(); c.arc(0, -20, 13, 0, TAU); c.moveTo(-24, -20); c.lineTo(24, -20); c.moveTo(0, -70); c.lineTo(0, -12); c.setLineDash([4, 2.5]); traza(c, o.d ? 'rgba(156,196,255,.75)' : 'rgba(31,87,200,.55)', .7); c.setLineDash([]); gota(c, 0, -8, 11.5, H, b.s); pinta(c, o.d ? 'rgba(31,87,200,.85)' : 'rgba(255,255,255,.75)'); traza(c, k, 1.6); gota(c, 0, -10, 5.4, H * .5, b.s * .4); traza(c, '#ff7a1a', 1.4);
    }
  },
  {
    id: 'deco', n: 'Art déco', q: 'Laca negra y oro', g: 'Impresas',
    quieto(c, o) {
      const O = lin(c, -26, 0, 26, 0, '#a87a2c', '#f3d98d', '#c9983f', '#f6e3a4', '#9c6f26'), h = o.h, b = h - 17; caja(c, -15, 0, 30, h); pinta(c, '#15120f'); c.strokeStyle = O; for (const x of [-14.2, -11, 11, 14.2]) { c.beginPath(); c.moveTo(x, 7); c.lineTo(x, b); c.lineWidth = Math.abs(x) > 12 ? 1.6 : .8; c.stroke(); }
      recorta(c, () => { c.beginPath(); c.rect(-10, 7, 20, Math.max(0, b - 7)); }, () => { for (let y = 12; y < h; y += 34) for (let k = 0; k < 4; k++) { poli(c, [[-9, y + 10 + k * 4], [0, y + k * 4], [9, y + 10 + k * 4]], false); c.lineWidth = [2, 1.2, .8, .5][k]; c.stroke(); } });
      for (const [w, y, a] of [[19, -1, 4], [17, 3, 3]]) { caja(c, -w, y, 2 * w, a, .6); pinta(c, O); } for (const [w, y] of [[20, h - 17], [24, h - 11.5], [29, h - 6]]) { caja(c, -w, y, 2 * w, 6, .4); pinta(c, '#15120f'); c.fillStyle = O; c.fillRect(-w, y, 2 * w, 1.7); }
    },
    vivo(c, o) {
      const O = lin(c, 0, -60, 0, 0, '#fff3c4', '#ecc56a', '#b98432'); c.fillStyle = '#c9983f'; c.fillRect(-1.3, -8, 2.6, 7); if (o.l < .02) return; const p = 1 + .03 * Math.sin(o.t * 2.6), H = 50 * o.l * p; c.save(); c.translate(0, -7); c.lineJoin = 'round';
      for (let i = 0; i < 9; i++) { c.save(); c.rotate((i - 4) * .33); c.beginPath(); c.moveTo(0, -31); c.lineTo(0, -31 - (i % 2 ? 11 : 20) * o.l * (1 + .1 * Math.sin(o.t * 3 + i))); traza(c, o.d ? '#ecc56a' : '#b98432', 1.4); c.restore(); }
      for (const [g, W, k] of [[.62, 5.4, .62], [-.62, 5.4, .62], [.34, 5.6, .78], [-.34, 5.6, .78], [0, 7, 1]]) { c.save(); c.rotate(g); c.beginPath(); c.moveTo(0, 0); c.quadraticCurveTo(-W * 1.7, -H * k * .5, 0, -H * k); c.quadraticCurveTo(W * 1.7, -H * k * .5, 0, 0); pinta(c, O); traza(c, '#15120f', 1.2); c.restore(); } c.restore();
    }
  },

  /* ---- Esbeltas, de cera ---- */
  ...[
    { id: 'cirio', n: 'Cirio', q: 'Marfil, alto y fino', R: 7, K: ['#fffaf0', '#f3e9d6', '#cdbfa6'] },
    { id: 'azabache', n: 'Azabache', q: 'Negra mate', R: 6.5, K: ['#5a5662', '#25232a', '#0e0d11'], luz: .55 },
    { id: 'degradada', n: 'Degradada', q: 'Teñida por inmersión', R: 7.5, r: 4.6, K: ['#fff4e8', '#f7e3d2', '#d3b8a6'], baja: ['rgba(224,96,72,0)', 'rgba(224,96,72,.85)', 'rgba(140,38,70,.95)'] },
    { id: 'salomonica', n: 'Salomónica', q: 'Retorcida y delgada', R: 7, giro: 1, K: ['#e8f0ff', '#a9c0ee', '#5f7bbd'] },
    { id: 'estriada', n: 'Estriada', q: 'Acanalada, color mantequilla', R: 9, canal: 1, K: ['#fff0b8', '#f6d873', '#cf9f34'] },
    { id: 'pareja', n: 'Pareja', q: 'Una larga y otra corta', R: 5.6, dos: 1, K: ['#dfeadb', '#a9c3a2', '#6d8c69'] },
    { id: 'pabilo', n: 'Varita', q: 'Finísima, en su platillo', R: 2.6, plato: 1, K: ['#ffe2a0', '#e8b551', '#ab7420'], e: .62 }
  ].map(v => ({
    ...v, g: 'Esbeltas',
    quieto(c, o) {
      if (v.plato) { c.beginPath(); c.ellipse(0, o.h - 5, 24, 5, 0, 0, TAU); pinta(c, lin(c, -24, 0, 24, 0, '#f7f7f8', '#dcdce2')); c.beginPath(); c.moveTo(-24, o.h - 5); c.quadraticCurveTo(-20, o.h + 1, -9, o.h); c.lineTo(9, o.h); c.quadraticCurveTo(20, o.h + 1, 24, o.h - 5); c.quadraticCurveTo(0, o.h + 4, -24, o.h - 5); pinta(c, lin(c, -24, 0, 24, 0, '#ffffff', '#c9c9d2')); c.beginPath(); c.ellipse(0, o.h - 5.4, 20, 3.6, 0, 0, TAU); pinta(c, '#cfcfd8'); }
      const h = v.plato ? o.h - 5 : o.h; if (v.dos) { c.save(); c.translate(19, h * .36); cilindro(c, { ...v, K: ['#f6dfcd', '#dda988', '#a86f50'] }, h * .64); c.translate(-19, 0); c.restore(); } cilindro(c, v, h);
      if (v.dos) for (const x of [0, 19]) { c.beginPath(); c.moveTo(x - 8.5, h - 9); c.lineTo(x + 8.5, h - 9); c.lineTo(x + 6.5, h - 2); c.lineTo(x + 10, h); c.lineTo(x - 10, h); c.lineTo(x - 6.5, h - 2); c.closePath(); pinta(c, lin(c, x - 10, 0, x + 10, 0, '#f3d38a', '#c8953d', '#8a5f1d')); }
    },
    vivo(c, o) {
      const uno = (l) => { recorta(c, () => caja(c, -(v.r || v.R), -2, 2 * (v.r || v.R), o.h * .6, 2), () => { c.fillStyle = lin(c, 0, -2, 0, 58, `rgba(255,190,90,${.95 * l * (v.luz || 1)})`, [.3, `rgba(255,165,70,${.5 * l * (v.luz || 1)})`], [1, 'rgba(255,150,60,0)']); c.fillRect(-20, -2, 40, 60); }); mecha(c, '#2b2322', 1.6, 8 * (v.e || 1)); llamaReal(c, { ...o, l }, (v.e || .86)); };
      aura(c, o.l, 88); if (v.dos) { c.save(); c.translate(19, o.h * .36); aura(c, o.l, 60, '255,176,70', .2); const t = o.t; o.t += 2.3; uno(o.l); o.t = t; c.restore(); } uno(o.l);
    }
  }))
];

function cilindro(c, v, h) {
  const R = v.R, r = v.r || R, f = () => { c.beginPath(); c.moveTo(-r, 0); c.lineTo(-R, h); c.lineTo(R, h); c.lineTo(r, 0); c.closePath(); };
  if (v.giro) {                          // dos cordones enroscados, calculados punto a punto
    const k = 3, W = Math.ceil((2 * R + 5) * k), H = Math.ceil(h * k), n = q => [1, 3, 5].map(a => parseInt(q.slice(a, a + 2), 16)), [A, M, B] = v.K.map(n);
    const l = una('giro' + v.id + H, W, H, g => { const im = g.createImageData(W, H); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const X = (x + .5 - W / 2) / k, Y = y / k, e = X > 0 ? .25 : -.25, F = q => { q -= Math.floor(q); return 1 - (2 * q - 1) ** 2; }, borde = R * (.80 + .30 * F(e * 2 + Y / 13)), u = X / borde; if (Math.abs(u) > 1.08) continue;
      const q = F(Math.asin(tope(u, -1, 1)) / Math.PI + Y / 13), luz = tope(.12 + .74 * q + .22 * -u), K = luz > .5 ? A.map((z, i) => mezcla(M[i], z, (luz - .5) * 2)) : B.map((z, i) => mezcla(z, M[i], luz * 2)); im.data.set([...K, 255 * tope((1 - Math.abs(u)) * borde * k + .5)], (y * W + x) * 4); } g.putImageData(im, 0, 0); });
    c.drawImage(l, -W / 2 / k, 0, W / k, H / k); }
  else {
    f(); pinta(c, lin(c, -R, 0, R, 0, v.K[1], [.24, v.K[0]], [.55, v.K[1]], [1, v.K[2]]));
    if (v.baja) { f(); pinta(c, lin(c, 0, 26, 0, 190, ...v.baja)); f(); pinta(c, lin(c, -R, 0, R, 0, 'rgba(0,0,0,.06)', 'rgba(255,255,255,.22)', 'rgba(0,0,0,0)', 'rgba(40,0,20,.35)')); }
    if (v.canal) recorta(c, f, () => { for (let i = 0; i < 9; i++) { const u = Math.sin((i / 8 - .5) * Math.PI) * R; c.beginPath(); c.moveTo(u, 2); c.lineTo(u, h); traza(c, 'rgba(140,90,10,.38)', 1); c.beginPath(); c.moveTo(u + .9, 2); c.lineTo(u + .9, h); traza(c, 'rgba(255,255,255,.45)', .7); } });
    c.beginPath(); c.ellipse(0, .4, r, Math.max(1, r * .2), 0, 0, TAU); pinta(c, v.K[0]);
  }
}
function aguada(c, a, base, color, capas, corre, alfa = .062) {
  c.fillStyle = color; for (let n = 0; n < capas; n++) { let p = base; for (let v = 0; v < 3; v++) { const q = []; for (let i = 0; i < p.length; i++) { const A = p[i], B = p[(i + 1) % p.length], L = Math.hypot(B[0] - A[0], B[1] - A[1]), j = Math.min(corre / (v + 1), L * .24); q.push(A, [(A[0] + B[0]) / 2 + temblor(a, j), (A[1] + B[1]) / 2 + temblor(a, j)]); } p = q; } c.globalAlpha = alfa; poli(c, p); c.fill(); } c.globalAlpha = 1;
}
function cubo(c, s, x, y, z, [T, I, D], baja) {
  const X = (x - y) * s * .866, Y = (x + y) * s * .5 - z * s + baja, w = s * .866, h = s * .5, p = (q, k) => { poli(c, q); pinta(c, k); traza(c, 'rgba(60,20,0,.13)', .45); };
  p([[X, Y - h], [X + w, Y], [X, Y + h], [X - w, Y]], T); p([[X - w, Y], [X, Y + h], [X, Y + h + s], [X - w, Y + s]], I); p([[X + w, Y], [X, Y + h], [X, Y + h + s], [X + w, Y + s]], D);
}
function cruz(c, x, y, s, [k, os, cl]) {
  c.lineCap = 'round'; const m = .7, L = (x0, y0, x1, y1) => { c.beginPath(); c.moveTo(x0, y0); c.lineTo(x1, y1); traza(c, os, 1.75); traza(c, k, 1.25); c.beginPath(); c.moveTo(mezcla(x0, x1, .3), mezcla(y0, y1, .3) - .2); c.lineTo(mezcla(x0, x1, .7), mezcla(y0, y1, .7) - .2); traza(c, cl, .4); };
  L(x + m, y + m, x + s - m, y + s - m); L(x + s - m, y + m, x + m, y + s - m);
}
function vidrios(c, o, enc) {
  const h = o.h, a = azar(31), P = [], K = enc ? ['#ff4d5e', '#ff8a3c', '#e0367f', '#ffb52e', '#ff5f45'] : ['#8e1230', '#a8431a', '#6d1450', '#a56a10', '#93201f'], B = enc ? ['#3f8cff', '#57c4ff', '#2f63e6', '#7fdcff'] : ['#17346e', '#1f5a86', '#132655', '#2a6f94'], b = enc ? baile(o.t * .8) : { s: 0, k: 1 };
  const C = [0, -33], N = 12; for (let i = 0; i < N; i++) { const g0 = i / N * TAU - Math.PI / 2, g1 = (i + 1) / N * TAU - Math.PI / 2, q = (g, r) => [C[0] + Math.cos(g) * r, C[1] + Math.sin(g) * r]; P.push([[q(g0, 6), q(g0, 40), q((g0 + g1) / 2, 41.4), q(g1, 40), q(g1, 6)], B[i % 4]]); }
  let y = 0, izq = 0, der = 0; for (let j = 0; y < h; j++) { const s = 20 + a() * 12, i2 = Math.min(h, y + s + temblor(a, 5)), d2 = Math.min(h, y + s + temblor(a, 5)), m0 = temblor(a, 7), m1 = temblor(a, 7); const e = y + s > h - 8, I = e ? h : i2, D = e ? h : d2; if (j % 3 == 1) P.push([[[-17, izq], [17, der], [17, D], [-17, I]], K[j % 5]]); else { const t = u => mezcla(izq, der, (u + 17) / 34), w = u => mezcla(I, D, (u + 17) / 34); P.push([[[-17, izq], [m0, t(m0)], [m1, w(m1)], [-17, I]], K[j % 5]], [[[m0, t(m0)], [17, der], [17, D], [m1, w(m1)]], K[(j + 2) % 5]]); } izq = I; der = D; if (e) break; y += s; }
  c.lineJoin = 'round'; for (const [p, k] of P) { poli(c, p); pinta(c, k); recorta(c, () => poli(c, p), () => { const [x, z] = p[0]; c.fillStyle = lin(c, x - 14, z, x + 20, z + 26, 'rgba(255,255,255,.30)', 'rgba(255,255,255,0)', 'rgba(0,0,0,.22)'); c.fillRect(-60, -90, 120, h + 100); }); }
  if (enc) { c.save(); c.globalCompositeOperation = 'source-atop'; c.fillStyle = rad(c, 0, -30, 80, 'rgba(255,244,190,.62)', [.5, 'rgba(255,220,140,.18)'], [1, 'rgba(255,220,140,0)']); c.fillRect(-60, -90, 120, 160); c.restore(); }
  const plomo = w => { for (const [p] of P) { poli(c, p); traza(c, w > 1.2 ? '#1a1a20' : 'rgba(170,175,190,.5)', w); } }; plomo(2.6); plomo(.5);
  for (const [W, H, k] of [[13, 58, enc ? '#ff7a1f' : '#5b3a20'], [7.6, 36, enc ? '#ffd23f' : '#7a5a2a'], [3.6, 17, enc ? '#fffbe0' : '#9a8250']]) { gota(c, 0, -5, W, H * b.k, b.s); pinta(c, k); traza(c, '#1a1a20', 2.2); }
}
