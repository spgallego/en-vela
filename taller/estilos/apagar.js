/* Maneras de apagar, con el mismo trazo que el mechero. Origen: la punta. */
{
  const B = '#ffffff', N = '#111114', G = 2.3;
  const dos = (c, f, w) => { c.lineCap = c.lineJoin = 'round'; f(); traza(c, N, w + G); f(); traza(c, B, w); };
  const forma = (c, f, k = B) => { c.lineJoin = 'round'; f(); traza(c, N, G); f(); pinta(c, k); };
  window.APAGAR = [
    { id: 'apagavelas', n: 'Apagavelas', q: 'La pareja natural del mechero: baja y tapa la llama', rec: 1, pon: (c, p) => {
      c.save(); c.translate(0, -9 + 9 * p); c.rotate(-.10 * (1 - p)); dos(c, () => { c.beginPath(); c.moveTo(0, -7); c.bezierCurveTo(3, -14, 12, -8, 19, -11.5); c.bezierCurveTo(23, -13.5, 26, -15.5, 30, -15.5); }, 2.7); dos(c, () => { c.beginPath(); c.arc(33, -15.5, 2.6, 0, TAU); }, 2);
      forma(c, () => { c.beginPath(); c.moveTo(-7.4, 5); c.bezierCurveTo(-5.6, 1, -5, -8.6, 0, -8.6); c.bezierCurveTo(5, -8.6, 5.6, 1, 7.4, 5); c.closePath(); }); forma(c, () => caja(c, -8.8, 4.4, 17.6, 3.6, 1.8)); c.beginPath(); c.moveTo(-2.6, -3.4); c.bezierCurveTo(-3.4, -1.4, -3.8, .4, -4.4, 2); traza(c, 'rgba(0,0,0,.16)', 1.5); c.restore(); } },
    { id: 'soplo', n: 'Soplido', q: 'Tres rachas de aire que empujan la llama', pon: (c, p, t) => {
      c.save(); c.translate(-3 - 5 * p, 0); const L = (y, x0, x1, r, s) => () => { c.beginPath(); c.moveTo(x1, y); c.lineTo(x0 + r, y); c.arc(x0 + r, y + s * r, r, s > 0 ? -Math.PI / 2 : Math.PI / 2, s > 0 ? Math.PI * .75 : -Math.PI * .75, s > 0); };
      const a = 1.4 * Math.sin((t || 0) * 5); for (const f of [L(-3.6, 8 + a, 27, 3.6, -1), L(2, 2 - a, 31, 0, 1), L(7.6, 11 + a, 26, 3.4, 1)]) dos(c, f, 2.7); c.restore(); } },
    { id: 'gota', n: 'Gota de agua', q: 'Cae sobre la mecha', pon: (c, p) => {
      c.save(); c.translate(0, -7 + 8 * p); c.scale(1 + .12 * p, 1 - .12 * p); forma(c, () => { c.beginPath(); c.moveTo(0, -11); c.bezierCurveTo(2.4, -5, 8.2, -.6, 8.2, 5); c.arc(0, 5, 8.2, 0, Math.PI); c.bezierCurveTo(-8.2, -.6, -2.4, -5, 0, -11); c.closePath(); }, '#58b7f5'); c.beginPath(); c.arc(0, 5, 5, Math.PI * .62, Math.PI * .98); c.lineCap = 'round'; traza(c, '#fff', 1.9); c.restore(); } },
    { id: 'dedos', n: 'Dedos, otra vez', q: 'Rehechos a partir de la mano de los enlaces', pon: (c, p) => {
      // la mano de Windows, boca abajo: índice y pulgar cierran sobre la mecha
      c.save(); c.translate(0, -1.5); const a = mezcla(6.2, 2.7, p), P = [[[[-a, 0], [-a - .4, -9], [-3, -14]], 5], [[[a, 0], [a + .6, -8], [6, -13]], 5], [[[8.6, -8.6], [10.2, -13]], 4.6], [[[13, -10], [13.6, -14]], 4.2], [[[2, -15.4], [9.6, -17]], 13], [[[7, -18], [11, -26]], 11]];
      const T = (k, m) => { for (const [q, w] of P) { c.lineCap = c.lineJoin = 'round'; c.beginPath(); c.moveTo(...q[0]); if (q.length == 3) c.quadraticCurveTo(...q[1], ...q[2]); else c.lineTo(...q[1]); traza(c, k, w + m); } }; T(N, G); T(B, 0);
      for (const [x, y, x1, y1] of [[6.3, -9, 6.6, -12.6], [10.9, -9.8, 11.4, -13]]) { c.beginPath(); c.moveTo(x, y); c.lineTo(x1, y1); traza(c, N, 1); } c.save(); c.translate(11, -26); c.rotate(.46); caja(c, -7, -4.4, 14, 3.4, 1.2); traza(c, N, G); caja(c, -7, -4.4, 14, 3.4, 1.2); pinta(c, B); c.restore(); c.restore(); } }
  ];
}
