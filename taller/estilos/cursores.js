/* Punteros para la mecha, con el trazo del cursor de Windows: relleno liso y contorno fino.
   El origen es la punta. pon(c, modo, p, t): modo 'encender' o 'apagar', p de 0 (en reposo) a 1 (pulsado). */
{
  const suave = (c, p) => { c.beginPath(); c.moveTo(p[0][0], p[0][1]); for (let i = 1; i < p.length - 1; i++) { const m = i == p.length - 2 ? p[i + 1] : [(p[i][0] + p[i + 1][0]) / 2, (p[i][1] + p[i + 1][1]) / 2]; c.quadraticCurveTo(p[i][0], p[i][1], m[0], m[1]); } if (p.length == 2) c.lineTo(p[1][0], p[1][1]); };
  const tubos = (c, P, col, mas) => { c.lineJoin = c.lineCap = 'round'; for (const [p, w, corte] of P) { c.lineCap = corte ? 'butt' : 'round'; suave(c, p); traza(c, col, w + mas); } };
  const entre = (a, b, t) => a.map((q, i) => [mezcla(q[0], b[i][0], t), mezcla(q[1], b[i][1], t)]);
  const G = 2.3;                                    // contorno, repartido a los dos lados

  const mano = (c, p, F, L) => {
    const ind = entre([[1.6, -7.4], [6, -12.2], [13.4, -12], [19.5, -5]], [[1, -2.7], [4.6, -9.2], [13, -10.6], [19.5, -5]], p), pul = entre([[1.6, 6.2], [8, 8.6], [14, 5.6], [19, 3.4]], [[1, 2.7], [7, 7.2], [14, 5.4], [19, 3.4]], p);
    const palma = [[[18, -2], [24, 4]], 13.6], muneca = [[[21, 2], [31, 10.4]], 12];
    c.save(); c.scale(.86, .86); tubos(c, [palma, muneca, [ind, 5.4], [pul, 5.6]], L, G);
    c.save(); c.translate(31, 10.4); c.rotate(Math.atan2(8.4, 10)); caja(c, -1.5, -7.2, 2.7, 14.4, 1.2); pinta(c, L); c.restore();   // cierra la muñeca
    tubos(c, [palma, muneca, [ind, 5.4], [pul, 5.6]], F, 0);
    const cor = [[17.5, -4.6], [11.2, -3.4], [11.6, 1.4]]; tubos(c, [[cor, 4.8]], L, G); tubos(c, [[cor, 4.8], [[[17, -5], [21, 0]], 7]], F, 0);
    c.lineCap = 'round'; suave(c, [[13.4, 1.6], [15.6, 1.2], [17, -.8]]); traza(c, L, 1.1); suave(c, [[18.4, 3.6], [20.6, 4.6], [21.6, 7]]); traza(c, L, 1.1);
    c.restore();
  };
  const llamita = (c, x, y, W, H, t, L, F = '#ff9d1f') => { const s = 1.1 * Math.sin(t * 9); gota(c, x, y, W, H, s); traza(c, L, G); gota(c, x, y, W, H, s); pinta(c, F); gota(c, x, y - .8, W * .5, H * .5, s * .4); pinta(c, '#ffe48a'); };
  const mechero = (c, p, t, F, L, color) => {
    c.save(); c.translate(3.4, 11.5); if (p > .05) llamita(c, 0, 0, 3.4 * p, 13.5 * p, t, L); c.rotate(-.30); c.translate(4.6, 0);
    const formas = [[-7, 7, 14, 17, 2.4], [-6, 1.4, 7.4, 6.4, 1]]; for (const [x, y, w, h, r] of formas) { caja(c, x, y, w, h, r); traza(c, L, G); } c.beginPath(); c.arc(4, 4.2, 2.9, 0, TAU); traza(c, L, G);
    c.beginPath(); c.arc(4, 4.2, 2.9, 0, TAU); pinta(c, F); caja(c, -6, 1.4, 7.4, 6.4, 1); pinta(c, F); caja(c, -7, 7, 14, 17, 2.4); pinta(c, color || F);
    c.beginPath(); c.moveTo(-7, 7.2); c.lineTo(7, 7.2); traza(c, L, 1.1); c.beginPath(); c.arc(4, 4.2, .9, 0, TAU); pinta(c, L); caja(c, -4.4, 10, 1.7, 10.4, .8); pinta(c, color ? 'rgba(255,255,255,.65)' : 'rgba(0,0,0,.13)'); c.restore();
  };
  const flecha = (c, F, L, e = 1) => { const p = [[0, 0], [0, 17], [4, 13.3], [6.6, 19.4], [9.5, 18.2], [6.9, 12.2], [12.2, 12]]; c.save(); c.scale(e, e); c.lineJoin = 'round'; poli(c, p); traza(c, L, G); poli(c, p); pinta(c, F); c.restore(); };
  const indice = (c, F, L) => { // la mano de los enlaces
    const P = [[[[0, 2.5], [0, 13]], 4.6], [[[5, 9.4], [5, 14]], 4.6], [[[9.4, 10.2], [9.4, 14]], 4.4], [[[13.4, 11.6], [13.2, 15]], 4], [[[-5.4, 12.6], [-1, 18.4]], 4.4], [[[4, 15], [6.6, 19.5]], 12.4]]; c.save(); tubos(c, P, L, G); tubos(c, P, F, 0); for (const x of [2.4, 7.1, 11.5]) { c.beginPath(); c.moveTo(x, 10); c.lineTo(x, 14.4); traza(c, L, 1); } c.restore();
  };
  const campana = (c, p, F, L) => { // apagavelas
    c.save(); c.translate(0, mezcla(-13, -1.5, p)); const m = [[2, -7.6], [15, -11], [31, -9]]; tubos(c, [[m, 2.6]], L, G); const f = () => { c.beginPath(); c.moveTo(-7, 6); c.quadraticCurveTo(-6, -7.6, 0, -8.6); c.quadraticCurveTo(6, -7.6, 7, 6); c.closePath(); }; c.lineJoin = 'round'; f(); traza(c, L, G); tubos(c, [[m, 2.6]], F, 0); f(); pinta(c, F); c.beginPath(); c.moveTo(-6.6, 3.2); c.lineTo(6.6, 3.2); traza(c, L, 1); c.beginPath(); c.arc(31, -9, 2.4, 0, TAU); traza(c, L, G); c.beginPath(); c.arc(31, -9, 2.4, 0, TAU); pinta(c, F); c.restore();
  };
  const humo = (c, x, y, L, F, t) => { c.lineCap = 'round'; for (const [k, w] of [[L, 4], [F, 1.8]]) { c.beginPath(); for (let i = 0; i <= 12; i++) c.lineTo(x + 2.1 * Math.sin(i * .62 + t * 3), y - i * .95); traza(c, k, w); } };

  const chica = document.createElement('canvas'), nitida = document.createElement('canvas');
  const pixelado = (c, f) => { // el mismo dibujo, a un píxel por unidad y sin grises: como los cursores antiguos
    chica.width = nitida.width = 60; chica.height = nitida.height = 60; const g = chica.getContext('2d', { willReadFrequently: true }); g.translate(13, 21); f(g); const d = g.getImageData(0, 0, 60, 60), q = d.data;
    for (let i = 0; i < q.length; i += 4) { const a = q[i + 3] > 118, l = (q[i] + q[i + 1] + q[i + 2]) / 3, col = q[i] - q[i + 2] > 70; q[i + 3] = a ? 255 : 0; if (!col) q[i] = q[i + 1] = q[i + 2] = l > 128 ? 255 : 0; else if (l > 190) { q[i] = 255; q[i + 1] = 228; q[i + 2] = 110; } else { q[i] = 255; q[i + 1] = 140; q[i + 2] = 20; } }
    nitida.getContext('2d').putImageData(d, 0, 0); c.imageSmoothingEnabled = false; c.drawImage(nitida, -13, -21); c.imageSmoothingEnabled = true;
  };

  const B = '#ffffff', N = '#111114';
  window.CURSORES = [
    { id: 'sistema', n: 'Como el de Windows', q: 'Blanco con contorno negro, igual que tu cursor', pon: (c, m, p, t) => m == 'apagar' ? mano(c, p, B, N) : mechero(c, p, t, B, N) },
    { id: 'color', n: 'Con un toque de color', q: 'El mismo trazo; el mechero, rojo', pon: (c, m, p, t) => m == 'apagar' ? mano(c, p, B, N) : mechero(c, p, t, B, N, '#e8382e') },
    { id: 'negro', n: 'Como el de Mac', q: 'Negro con contorno blanco', pon: (c, m, p, t) => m == 'apagar' ? mano(c, p, N, B) : mechero(c, p, t, N, B) },
    { id: 'pixel', n: 'Píxel', q: 'Como los cursores de antes', pon: (c, m, p, t) => pixelado(c, g => m == 'apagar' ? mano(g, p, B, N) : mechero(g, p, Math.floor(t * 5) / 5, B, N)) },
    { id: 'flecha', n: 'Tu flecha de siempre', q: 'No cambia: solo gana una llamita, o un hilo de humo', pon: (c, m, p, t) => { flecha(c, B, N); if (m == 'encender') llamita(c, 17.5, 15 + 1.5 * p, 3.4 + p, 11.5 + 3 * p, t, N); else humo(c, 17.5, 15, N, B, t); } },
    { id: 'campana', n: 'Cerilla y apagavelas', q: 'Las herramientas de toda la vida', pon: (c, m, p, t) => { if (m == 'apagar') campana(c, p, B, N); else { c.save(); c.rotate(-.62); const f = () => { c.beginPath(); c.moveTo(0, 2); c.lineTo(0, 32); }; c.lineCap = 'round'; f(); traza(c, N, 4.8); f(); traza(c, '#f2d6a2', 2.6); c.beginPath(); c.ellipse(0, 2, 2.4, 3.3, 0, 0, TAU); traza(c, N, G); c.beginPath(); c.ellipse(0, 2, 2.4, 3.3, 0, 0, TAU); pinta(c, '#d8321f'); c.restore(); if (p > .05) llamita(c, 1, 3, 3.6 * p, 14 * p, t, N); } } }
  ];
  window.NORMALES = { flecha: c => flecha(c, B, N), mano: c => indice(c, B, N) };
}
