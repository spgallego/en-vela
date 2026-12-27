/* Las velas que no están en taller/estilos: las de cera, los objetos, la de neón y la de 8 bits.
   Es la misma cuenta que src/Pincel.cs y src/Arte.cs, píxel a píxel. Si cambias una, cambia la otra. */
const CERA = (() => {
  const RADIO = 23, BOCA = 4.6, BASE = 2.4, LLAMA_W = 48, LLAMA_H = 128, PIE = 12;
  const { sin, cos, exp, sqrt, abs, pow, floor, round, min, max, asin, PI } = Math;
  const sat = v => v < 0 ? 0 : v > 1 ? 1 : v, suave = (a, b, v) => { v = sat((v - a) / (b - a)); return v * v * (3 - 2 * v); }, mix = (a, b, k) => a + (b - a) * k;
  const srgb = new Uint8Array(4097).map((_, i) => { const c = i / 4096; return round(255 * (c <= .0031308 ? 12.92 * c : 1.055 * pow(c, 1 / 2.4) - .055)); });
  const tono = c => { if (c <= 0) return 0; const q = c * c; return srgb[4096 * min(1, c / sqrt(sqrt(1 + q * q * .92))) | 0]; };
  const lienzo = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
  /** Un lienzo que se reutiliza mientras no cambie de tamaño, con sus píxeles a cero. */
  const hoja = (casa, clave, w, h) => {
    let q = casa[clave]; if (!q || q.cv.width != w || q.cv.height != h) { const cv = lienzo(w, h), g = cv.getContext('2d'); q = casa[clave] = { cv, g, im: g.createImageData(w, h) }; }
    q.im.data.fill(0); return q;
  };

  /* ---- La cera ---- */
  const iluminar = (u, nz) => [.34 + .84 * sat((-.62 * u + .74 * nz + .42) / 1.34) + .08 * suave(.55, 1, u), .085 * exp(-(((u + .46) / .17) ** 2)) + .03 * exp(-(((u + .38) / .42) ** 2))];
  const panal = (a, y) => {
    const A = sqrt(3); a = a / 6.2 + 100; y = y / 6.2 + 100;
    let ax = a % 1 - .5, ay = y % A - A / 2; const bx = (a + .5) % 1 - .5, by = (y + A / 2) % A - A / 2; if (bx * bx + by * by < ax * ax + ay * ay) { ax = bx; ay = by; }
    const d = .5 - max(abs(ax), abs(ax) * .5 + abs(ay) * .8660254), pared = suave(.20, .06, d);
    return [.20 * (1 - pared), -.55 * ax * (1 - pared), .30 * ay * (1 - pared) + .10 * pared];
  };
  const cordon = (giro, y) => { const f = giro * 5 / (2 * PI) + y / 30 + 100; return f - floor(f) - .5; };
  const trenza = (giro, y) => { const q = cordon(giro, y); return [.5 * suave(.26, .5, abs(q)), .95 * q, -.22 * q]; };

  const cera = (q, s, alto, luz, t) => {
    const w = q.cv.width, h = q.cv.height, D = q.im.data, cx = w / 2, R = t.radio * s, esb = sqrt(t.radio / RADIO), boca = BOCA * s * esb, pie = BASE * s * esb, suelo = h - pie - 1, cima = suelo - alto * s;
    const [r0, g0, b0] = t.color, tr = r0 / .93, tg = g0 / .862, tb = b0 / .735, paso = t.paso ?? 1, lg = t.luzG ?? .44, lb = t.luzB ?? .085, satin = t.satin ?? 1;
    const cerca = new Float64Array(h), lejos = new Float64Array(h), apoyo = new Float64Array(h);
    for (let y = 0; y < h; y++) { const d = max(0, (y - cima) / s); cerca[y] = paso * luz * (.80 * exp(-d / 12) + .66 * exp(-d / 40)); lejos[y] = paso * luz * .20 * exp(-d / 120); apoyo[y] = 1 - .42 * exp(-max(0, suelo - y) / (7 * s)) - .05 * sat(d / 240); }
    for (let x = max(0, (cx - R | 0) - 1); x < min(w, cx + R + 1); x++) {
      const dx = x + .5 - cx, u = max(-1, min(1, dx / R)), au = abs(u), ladoCub = sat(R - abs(dx) + .5), nz = sqrt(max(0, 1 - u * u)), pasa = .60 + .40 * nz, canto = .35 * suave(.80, 1, au), yLabio = cima + boca * nz, yPie = suelo + pie * nz, giro = asin(u);
      let [clave, brillo] = iluminar(u, nz);
      for (let y = max(0, (cima - boca | 0) - 1); y < h; y++) {
        const yy = y + .5, lado = sat(yy - yLabio + .5); let cub = ladoCub * sat(yPie - yy + .5) * sat(yy - (cima - boca * nz) + .5); if (cub <= 0) continue;
        let talla = 1;
        if (t.relieve && lado > 0) {
          const [hueco, ladea, sube] = t.relieve == 'panal' ? panal(giro * t.radio, (suelo - yy) / s) : trenza(giro, (suelo - yy) / s), un = max(-.98, min(.98, u + ladea * nz));
          [clave, brillo] = iluminar(un, sqrt(1 - un * un)); clave += sube; talla = 1 - hueco;
          if (t.relieve == 'trenza' && au > .8) { const k = cordon(dx > 0 ? PI / 2 : -PI / 2, (suelo - yy) / s); cub *= sat(R * (1 - .24 * k * k) - abs(dx) + .5); if (cub <= 0) continue; }
        }
        const e = cerca[y] * pasa * (.55 + .45 * talla), l = lejos[y] * talla, k = clave * apoyo[y] * (1 - .24 * luz) * talla, st = brillo * satin * apoyo[y] * talla, labio = exp(-(((yy - yLabio) / (1.15 * s)) ** 2)) * (.10 + .38 * luz);
        let r = r0 * k + st + e + l + labio * mix(1, tr, .6) + canto * e, g = g0 * k + st + e * lg + l * (lg + .02) + labio * .74 * mix(1, tg, .6) + canto * e * lg * .77, b = b0 * k + st * .95 + (e + l) * lb + labio * .42 * mix(1, tb, .6) + canto * e * lb * .6;
        if (lado < 1) {
          const v = (yy - cima) / boca, ro = sqrt(u * u + v * v), borde = suave(.74, .90, ro), charco = 1 - borde, nu = exp(-ro * ro / .16) * charco, f = 1.02 + .08 * v - .13 * charco * (1 - sat(ro)), z = luz * .92;
          r = mix(mix(r0 * f, (1.10 + .30 * borde) * mix(1, tr, .8) + .9 * nu * mix(1, tr, .35), z), r, lado); g = mix(mix(g0 * f, (.56 + .13 * borde) * mix(1, tg, .8) + .80 * nu * mix(1, tg, .45), z), g, lado); b = mix(mix(b0 * f, (.17 + .02 * borde) * mix(1, tb, .8) + .52 * nu * mix(1, tb, .55), z), b, lado);
        }
        const i = (y * w + x) * 4; D[i] = tono(r); D[i + 1] = tono(g); D[i + 2] = tono(b); D[i + 3] = 255 * cub + .5;
      }
    }
    return q;
  };
  /** Sombra de contacto, por debajo de lo que haya. */
  const sombra = (q, s, R) => {
    const w = q.cv.width, h = q.cv.height, D = q.im.data;
    for (let x = 0; x < w; x++) { const fuera = max(0, abs(x + .5 - w / 2) / s - R); for (let y = max(0, h - (9 * s | 0)); y < h; y++) {
      const sube = (h - 1 - y) / s, a = .34 * exp(-fuera / 9) * exp(-sube * sube / 7) * suave(38, 20, fuera), i = (y * w + x) * 4, pa = D[i + 3]; if (pa == 255 || a < .004) continue;
      const suma = pa + (255 - pa) * a; for (let c = 0; c < 3; c++) D[i + c] = D[i + c] * pa / suma; D[i + 3] = suma; } }
  };

  /* ---- La llama ---- */
  const llama = (q, s, t, viva, humo, mecha = true) => {
    const w = q.cv.width, h = q.cv.height, D = q.im.data; viva = min(1.15, viva);
    const cx = w / 2, y0 = h - PIE * s, late = 1 + .028 * sin(t * 2.3) + .020 * sin(t * 5.9 + 1.3) + .010 * sin(t * 11.7), F = 64 * viva * late, W = 9.2 * sqrt(max(0, viva)) * (2 - late), vaiven = 1.5 * sin(t * 1.27) + sin(t * 2.91 + .7), prende = sat(viva * 1.5);
    for (let y = 0; y < h; y++) {
      const Y = (y0 - y - .5) / s, p = (Y - 3.4) / max(F, .01), hay = viva > .02 && p > 0 && p < 1.02; let ancho = 0, eje = 0, bajo = 0, punta = 0;
      if (hay) { const z = min(p, .9999); ancho = W * 2.86 * pow(z, .52) * pow(1 - z, 1.10) + .25; eje = pow(z, 1.7) * (vaiven + .9 * sin(t * 6.1 - z * 4.5) * z); bajo = suave(.03, .34, z); punta = suave(1, .80, z); }
      const xm = 1.5 * sin(Y * .16) * suave(0, 6, Y); let izq = 4, der = 4;
      if (hay) { izq = max(izq, ancho * 1.5 - eje); der = max(der, ancho * 1.5 + eje); }
      if (humo >= 0) { izq = max(izq, 24); der = max(der, 24); } else if (!hay && (Y > 11 || !mecha)) continue;
      for (let x = max(0, (cx - izq * s | 0) - 1), xb = min(w, (cx + der * s | 0) + 2); x < xb; x++) {
        const X = (x + .5 - cx) / s; let r = 0, g = 0, b = 0, a = 0;
        if (humo >= 0 && Y > 9) { const sube = humo * 46, z = Y - 9; if (z < sube) { const xh = suave(0, 40, z) * (5 * sin(z * .085 - humo * 1.7) + 2.2 * sin(z * .19 + humo * 2.3)), k = .34 * exp(-(((X - xh - 1.2) / (.9 + z * .040)) ** 2)) / (.75 + z * .018) * suave(0, 14, sube - z) * suave(2.1, .4, humo) * suave(116, 70, Y); r = g = b = .70 * k; a = k; } }
        if (mecha && Y > -2 && Y < 11) { const k = sat((1.05 - abs(X - xm)) * s + .5) * sat((9.6 - Y) * s + .5) * suave(-2, 0, Y), brasa = suave(6.8, 9.4, Y) * prende, to = .13 + .05 * sat(.5 - (X - xm)); r = mix(r, mix(to * 1.1, 1, brasa), k); g = mix(g, mix(to * .95, .42, brasa), k); b = mix(b, mix(to * .90, .10, brasa), k); a = mix(a, 1, k); }
        if (hay) { const d = abs(X - eje) / ancho; if (d < 1.5) {
          const fuera = suave(1.30, .62, d), dentro = suave(1.02, .18, d), calor = dentro * mix(1, .62, suave(.45, 1, p)), blanco = suave(.35, 1, calor) * suave(.06, .34, p) * suave(.98, .52, p), azul = .8 * suave(.30, .02, p) * suave(.25, .95, d) * suave(1.35, .95, d);
          const fr = mix(1, .30, azul), fg = mix(mix(mix(.47, .76, calor), .955, blanco), .56, azul), fb = mix(mix(mix(.08, .30, calor), .80, blanco), 1, azul), fa = max(fuera * mix(.62, 1, dentro) * punta * mix(.30 + .10 * d, 1, bajo), .30 * azul) * suave(0, .05, p);
          r = fr * fa + r * (1 - fa); g = fg * fa + g * (1 - fa); b = fb * fa + b * (1 - fa); a = fa + a * (1 - fa); } }
        if (a > .003) { const i = (y * w + x) * 4; D[i] = 255 * min(1, r / a); D[i + 1] = 255 * min(1, g / a); D[i + 2] = 255 * min(1, b / a); D[i + 3] = 255 * a + .5; }
      }
    }
    return q;
  };
  const trae = (c, q, k, x, y) => { q.g.putImageData(q.im, 0, 0); c.drawImage(q.cv, x, y, q.cv.width / k, q.cv.height / k); };
  const ponLlama = (casa, c, o, t, clave = 'llama', mecha = true) => { const w = 2 * round(LLAMA_W * o.k / 2), h = round(LLAMA_H * o.k), q = llama(hoja(casa, clave, w, h), o.k, t, o.l, o.humo ?? -1, mecha); trae(c, q, o.k, -w / 2 / o.k, PIE - h / o.k); };

  /* ---- Chispas ---- */
  const dado = (a, b) => { let h = (Math.imul(a, 374761393) + Math.imul(b, 668265263)) >>> 0; h = Math.imul(h ^ h >>> 13, 1274126177) >>> 0; return ((h ^ h >>> 16) & 0xFFFFFF) / 16777216; };
  const punto = (c, x, y, r, a, v, z) => { if (a < .01) return; const k = `255,${255 * v | 0},${255 * z | 0}`; a = min(1, a); c.fillStyle = rad(c, x, y, r * 2.2, [0, `rgba(${k},${a})`], [.25, `rgba(${k},${a * .74})`], [.5, `rgba(${k},${a * .30})`], [.75, `rgba(${k},${a * .066})`], [1, `rgba(${k},0)`]); c.fillRect(x - r * 2.2, y - r * 2.2, r * 4.4, r * 4.4); };
  const chispas = (c, t, viva) => {
    const late = .86 + .14 * sin(t * 31) * sin(t * 17.3); viva = min(1, viva); punto(c, 0, -1.5, 9.5 * viva * late, .55, .50, .10);
    for (let k = 0; k < 26; k++) {
      const v = t / (.22 + .30 * dado(k, 1)) + dado(k, 2) * 9, n = floor(v), p = v - n, giro = PI * (-.30 + 1.60 * dado(k, n * 7 + 3)), lejos = (12 + 30 * pow(dado(k, n * 7 + 5), 1.5)) * viva;
      for (let q = 0; q < 5; q++) { const z = p - q * .045; if (z < 0) break; const d = 2 + lejos * pow(z, .62), a = (1 - z) * (1 - q * .17) * viva; punto(c, cos(giro) * d, -(sin(giro) * d - 13 * z * z + 1.5), 1.15 - .10 * q, a * 1.25, .93 - .42 * z, .62 - .55 * z); }
      if (p > .82 && dado(k, n * 7 + 6) > .55) { const d = 2 + lejos * .94, e = 3.4 * (p - .7) * 6; for (let q = 0; q < 5; q++) punto(c, cos(giro) * d + e * cos(q * 1.257 + k), -(sin(giro) * d - 9.5 + e * sin(q * 1.257 + k)), .7, .9 * viva, .80, .35); }
    }
    punto(c, 0, -1.2, 3.4 * viva * late, 1, .86, .45); punto(c, 0, -1.2, 2.1 * viva, 1, .99, .92);
  };

  /* ---- Neón ---- */
  const TUBO = 1.7;
  const gas = (D, i, d, s, luz, [r, g, b]) => {
    const borde = sat((TUBO - d) * s + .5), fuera = max(0, d - TUBO), centro = suave(TUBO, .2, d), vidrio = borde * (.42 + .30 * centro) * (1 - luz), gs = borde * luz, halo = luz * (.40 * exp(-fuera / 2.6) + .17 * exp(-fuera / 9)) * (1 - borde) * suave(34, 18, fuera), a = vidrio + gs + halo; if (a < .004) return;
    [[r, .62], [g, .62], [b, .64]].forEach(([q, v], j) => { D[i + j] = 255 * min(1, (vidrio * mix(v, q, .25) + gs * mix(q, 1, centro * .8) + halo * q) / a); }); D[i + 3] = 255 * min(1, a) + .5;
  };
  const neon = (q, s, alto, luz, radio) => {
    const w = q.cv.width, h = q.cv.height, cima = h - 1 - 2.4 * s - alto * s, pie = h - 1 - 3 * s, A = radio - TUBO, B = max(TUBO, (pie - cima) / s / 2 - TUBO * .5), my = (cima + pie) / 2 + TUBO * .5 * s, r = min(8, B), derrite = suave(30, 60, alto);
    for (let y = max(0, cima - 34 * s | 0); y < h; y++) for (let x = 0; x < w; x++) {
      const X = (x + .5 - w / 2) / s, Y = (y + .5 - my) / s, qx = abs(X) - A + r, qy = abs(Y) - B + r, Z = (y + .5 - cima) / s; let d = abs(sqrt(max(0, qx) ** 2 + max(0, qy) ** 2) + min(0, max(qx, qy)) - r);
      if (derrite > 0 && abs(X) < A - 3.6 && Z < 60) { const e1 = exp(-((X + 6) ** 2) / 10), e2 = exp(-((X - 6.5) ** 2) / 7), pend = -15 * e1 * (X + 6) / 5 - 7 * e2 * (X - 6.5) / 3.5; d = min(d, abs(Z - 11 - 15 * e1 - 7 * e2) / sqrt(1 + pend * pend) + (1 - derrite) * 40); }
      if (d < 34) gas(q.im.data, (y * w + x) * 4, d, s, luz, [1, .13, .50]);
    }
    return q;
  };
  const llamaNeon = (casa, c, o) => {
    const s = o.k, w = 2 * round(LLAMA_W * s / 2), h = round(LLAMA_H * s), q = hoja(casa, 'llama', w, h);
    if (!casa.lejos || casa.lejos.length != w * h) { const m = casa.lejos = new Float32Array(w * h), y0 = h - PIE * s; for (let i = 0; i < m.length; i++) {      // la forma no cambia: se mide una vez
      const X = abs((i % w + .5 - w / 2) / s), Y = (y0 - floor(i / w) - .5) / s; let d = Y > 1 && Y < 5 ? X : min(Math.hypot(X, Y - 1), Math.hypot(X, Y - 5));
      if (Y > -10 && Y < 76) for (let k = 0; k <= 44; k++) { const p = k / 44; d = min(d, Math.hypot(27 * pow(p, .55) * pow(1 - p, 1.05) - X, 9.5 + 45 * p - Y)); } m[i] = d; } }
    const luz = sat(o.l) * (dado(o.t * 14 | 0, 3) > .955 ? .45 : .97 + .03 * sin(o.t * 50)); casa.lejos.forEach((d, i) => { if (d < 30) gas(q.im.data, i * 4, d, s, luz, [1, .52, .06]); }); trae(c, q, s, -w / 2 / s, PIE - h / s);
  };

  /* ---- 8 bits ---- */
  const G = 4, CABEZA = ['.OOOOOOOOO.', 'OWLLLLLLLLO', 'OWLLLLLLLDO', 'OWLDLLLLDDO', 'OWLDLLDLDDO', 'OWLDLLDDMDO', 'OLLDLLDMMDO', 'OLDMDLDMMDO', 'ODMMDLDMMDO', 'OWMMMDMMMDO'], TONOS = { O: [0x4A, 0x2E, 0x3B], W: [0xFF, 0xFD, 0xF2], L: [0xFF, 0xEF, 0xCB], M: [0xF3, 0xD6, 0xA0], D: [0xDD, 0xAE, 0x74] };
  const FUEGO = [['...R...', '...R...', '..RR...', '..RYR..', '.RYYR..', '.RYYYR.', 'RYYWYYR', 'RYWWWYR', 'RYWWWYR', '.RYWYR.', '..RRR..'], ['....R..', '...R...', '...RR..', '..RYR..', '..RYYR.', '.RYYYR.', 'RYYWYYR', 'RYWWWYR', 'RYWWWYR', '.RYWYR.', '..RRR..'], ['.......', '...R...', '..RR...', '..RYRR.', '.RYYYR.', '.RYYYYR', 'RYYWYYR', 'RYWWWYR', '.RWWWR.', '.RYWYR.', '..RRR..']];
  const gordos = (c, alto, luz) => {
    const n = max(2, round(alto / G));
    for (let f = 0; f < n; f++) { const fila = f == n - 1 ? 'OOOOOOOOOOO' : CABEZA[f] || 'OWMMMMMMDDO', k = .75 * round(4 * luz * exp(-f / 3.2)) / 4; [...fila].forEach((q, i) => { const p = TONOS[q]; if (!p) return; const z = q == 'O' ? k * .5 : k; c.fillStyle = `rgb(${p.map((v, j) => mix(v, [255, 196, 84][j], z) | 0)})`; c.fillRect(-22 + i * G, f * G, G + .03, G + .03); }); }
  };
  const llamaGorda = (c, o) => {
    c.fillStyle = '#4A2E3B'; c.fillRect(-2, -8, 4, 8); const filas = round(11 * sat(o.l)), m = FUEGO[[0, 1, 2, 1][floor(o.t * 7) & 3]];
    for (let f = 0; f < filas; f++) [...m[10 - floor(f * 11 / filas)]].forEach((q, i) => { if (q == '.') return; c.fillStyle = q == 'R' ? '#EE5A1C' : q == 'Y' ? '#FFB730' : '#FFF3B8'; c.fillRect(-2 + (i - 3) * G, -(f + 2) * G, G + .03, G + .03); });
    if (o.humo >= 0) for (let k = 0; k < 4; k++) { const z = floor(o.humo * 13) - 3 * k; if (z < 0 || z > 22) continue; c.fillStyle = `rgba(190,190,198,${.55 * sat(1.6 - o.humo * .75) * (1 - k * .15)})`; c.fillRect(-2 + round(1.4 * sin(z * .7 + k)) * G, -(z + 3) * G, G, G); }
  };

  /* ---- Fotos de la carpeta arte: 2 píxeles por unidad ---- */
  const fotos = {}, foto = n => fotos[n] || (fotos[n] = Object.assign(new Image(), { src: '../../src/arte/' + n + '.png' }));
  const lista = i => i.complete && i.naturalWidth > 0;
  const pieza = (casa, c, o, t) => {
    const k = o.k, alto = o.h - t.alza, partes = ['c0', 'c1', ...(t.base ? ['b0', 'b1'] : [])].map(q => foto(t.arte + '_' + q)); if (!partes.every(lista)) return;
    const [c0, c1, b0, b1] = partes, w = c0.width / 2, H = min(c0.height / 2, 12 + alto + (t.base ? 5 : 0));
    // se funden aparte: la apagada y, encima, la encendida según la luz
    const mezcla = (clave, a, b, l) => { if (l <= 0) return a; if (l >= 1) return b; const q = casa[clave] || (casa[clave] = lienzo(a.width, a.height)), g = q.getContext('2d'); g.globalCompositeOperation = 'copy'; g.globalAlpha = 1 - l; g.drawImage(a, 0, 0); g.globalCompositeOperation = 'lighter'; g.globalAlpha = l; g.drawImage(b, 0, 0); return q; };
    c.imageSmoothingQuality = 'high'; const m = mezcla('mc', c0, c1, o.l); c.save();
    if (!t.base) { c.beginPath(); c.moveTo(-90, -40); c.lineTo(90, -40); c.lineTo(t.pisa, alto - 1.6); c.ellipse(0, alto - 1.6, t.pisa, 2.4, 0, 0, PI); c.lineTo(-t.pisa, alto - 1.6); c.closePath(); c.clip(); }
    if (!t.mecha) c.drawImage(m, 0, 0, c0.width, 2 * H, -w / 2, -12, w, H);
    else for (let y = 0; y < H; y += .5) { const d = y - 12, lado = 2.4 * sin(d * .10) * sat(d / 26) * sat((alto - d) / 26); c.drawImage(m, 0, 2 * y, c0.width, 1, -w / 2 + lado, y - 12, w, .5 + .6 / k); }      // la mecha hace una ese
    c.restore();
    if (t.base) { const b = mezcla('mb', b0, b1, o.l * min(1, exp(-(alto - 40) / 90))); c.drawImage(b, -b0.width / 4, o.h - b0.height / 2, b0.width / 2, b0.height / 2); }
  };
  const pisada = (casa, c, o, R) => { const k = o.k, w = 2 * round((R + 40) * k), h = round(10 * k), q = hoja(casa, 'pisa', w, h); sombra(q, k, R); q.g.putImageData(q.im, 0, 0); c.save(); c.globalCompositeOperation = 'destination-over'; c.drawImage(q.cv, -w / 2 / k, o.h - h / k, w / k, h / k); c.restore(); };

  /* ---- El muestrario ---- */
  const deCera = t => { const casa = {}; const uno = (c, o, v, x, parte, clave) => { const k = o.k, alto = (o.h - t.alza) * parte, w = 2 * round((v.radio + 40) * k), h = round((alto + 16) * k), q = cera(hoja(casa, clave, w, h), k, alto, o.l, v); sombra(q, k, v.radio); trae(c, q, k, x - w / 2 / k, o.h - h / k); };
    return { alza: 3.2, resplandor: 1, ritmo: 50, ...t, quieto(c, o) { uno(c, o, t, 0, 1, 'cera'); if (t.otra) uno(c, o, t.otra, t.lejos, CORTA, 'otra'); },
      vivo(c, o) { if (t.otra) { c.save(); c.translate(t.lejos, (1 - CORTA) * (o.h - t.alza)); ponLlama(casa, c, o, o.t + 2.3, 'llama2'); c.restore(); } ponLlama(casa, c, o, o.t); } }; };
  const CORTA = .64;
  const dePieza = t => { const casa = {}; return { resplandor: 1, ritmo: 50, ...t, fotos: ['c0', 'c1', ...(t.base ? ['b0', 'b1'] : [])].map(q => t.arte + '_' + q), quieto(c, o) { pieza(casa, c, o, t); pisada(casa, c, o, t.pisa); }, vivo(c, o) { if (t.mecha) { if (o.l > .02) chispas(c, o.t, o.l); if (o.humo >= 0) ponLlama(casa, c, { ...o, l: 0 }, o.t, 'llama', false); } else ponLlama(casa, c, o, o.t); } }; };

  const velas = [
    deCera({ id: 'clasica', n: 'Clásica', en: 'Classic', radio: 23, alza: 3.2, color: [.93, .862, .735] }),
    deCera({ id: 'granate', n: 'Granate', en: 'Garnet', radio: 23, alza: 3.2, color: [.33, .018, .03], luzG: .06, luzB: .02, paso: .42, satin: .55 }),
    deCera({ id: 'miel', n: 'Miel', en: 'Honey', radio: 21, alza: 3.2, color: [.86, .47, .085], luzG: .40, luzB: .03, satin: .7, relieve: 'panal' }),
    deCera({ id: 'torneada', n: 'Torneada', en: 'Twist', radio: 18, alza: 3.2, color: [.44, .57, .52], luzG: .72, luzB: .42, paso: .42, satin: .9, relieve: 'trenza' }),
    deCera({ id: 'azabache', n: 'Azabache', en: 'Jet', radio: 9, alza: 3.2, color: [.014, .013, .018], luzG: .52, luzB: .26, paso: .045, satin: 1.5 }),
    deCera({ id: 'pareja', n: 'Pareja', en: 'Pair', radio: 8.5, alza: 3.2, color: [.40, .56, .37], luzG: .62, luzB: .20, paso: .55, satin: .8, lejos: 22, otra: { radio: 8.5, color: [.74, .36, .20], luzG: .42, luzB: .08, paso: .7, satin: .8 } }),
    dePieza({ id: 'burbujas', n: 'Burbujas', en: 'Bubbles', arte: 'burbujas', radio: 23, alza: 3.2, pisa: 20 }),
    dePieza({ id: 'columna', n: 'Columna', en: 'Column', arte: 'columna', radio: 27, base: 27, alza: 25, pisa: 27 }),
    dePieza({ id: 'palmatoria', n: 'Palmatoria', en: 'Chamberstick', arte: 'palmatoria', radio: 13, base: 56, alza: 26, pisa: 30 }),
    dePieza({ id: 'botella', n: 'Botella', en: 'Bottle', arte: 'botella', radio: 12, base: 34, alza: 120, pisa: 32 }),
    dePieza({ id: 'cumple', n: 'Cumpleaños', en: 'Birthday', arte: 'cumple', radio: 10, base: 33, alza: 61, pisa: 23 }),
    dePieza({ id: 'dinamita', n: 'Dinamita', en: 'Dynamite', arte: 'dinamita', radio: 6, base: 25, alza: 72, pisa: 23, mecha: true, vuelo: 26 }),
    { id: 'bits', n: '8 bits', en: '8-bit', radio: 22, alza: 0, salto: G, resplandor: 1, ritmo: 70, humea: 1, quieto(c, o) { gordos(c, o.h, o.l); pisada(this, c, o, 22); }, vivo: llamaGorda },
    { id: 'neon', n: 'Neón', en: 'Neon', radio: 18, alza: 3.2, resplandor: .43, ritmo: 50, quieto(c, o) { const k = o.k, w = 2 * round(58 * k), h = round((o.h + 36) * k), q = neon(hoja(this, 'tubo', w, h), k, o.h - 3.2, o.l, 18); trae(c, q, k, -w / 2 / k, o.h - h / k); }, vivo(c, o) { llamaNeon(this, c, o); } }
  ];
  for (const v of velas) v.humea = 1;             // dibujan su propio humo
  velas.find(v => v.id == 'neon').humea = 0;

  /** El resplandor sobre el escritorio, de 360 unidades de lado, con un grano finísimo para que no haga escalones. */
  let luzHecha; const luz = () => { if (luzHecha) return luzHecha; const N = 360, q = hoja({}, 'l', N, N), D = q.im.data, a = azar(7); for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const r = Math.hypot(x + .5 - N / 2, y + .5 - N / 2) / (N / 2); if (r >= 1) continue; const i = (y * N + x) * 4, z = exp(-r / .2); D[i] = 255; D[i + 1] = mix(150, 196, z); D[i + 2] = mix(56, 104, z); D[i + 3] = 255 * (.40 * exp(-r * r / .012) + .20 * exp(-r / .13) + .085 * exp(-r / .34)) * suave(1, .45, r) + a(); } q.g.putImageData(q.im, 0, 0); return luzHecha = q.cv; };
  return { velas, luz, foto, lista, deCera };
})();
