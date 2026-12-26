/* La configuración: una estantería con las velas que hay. La encendida es la elegida. */
const Ajustes = (() => {
  const $ = s => document.getElementById(s), app = window.webkit?.messageHandlers?.vela ? m => window.webkit.messageHandlers.vela.postMessage(m) : m => { if (m.que == 'listo') pon({ es: !navigator.language.startsWith('en') }); };
  const E = { vela: 'clasica', quieta: false, alto: 900 }, HUECO = 74, d = Math.max(1, devicePixelRatio || 1); let muestras = [], ya = false;
  const oscuro = () => matchMedia('(prefers-color-scheme: dark)').matches;

  const pinta = (m, viva) => {
    const v = m.v, H = m.H, cera = v.base ? 46 : 58, e = Math.min(.80, (H - 12) / (v.alza + cera + 72), (HUECO - 3) / (2 * Math.max(v.radio + (v.lejos || 0) * .7, v.base))), k = e * d, l = viva;
    const p = { x: Math.round(HUECO * d / 2), suelo: Math.round((H - 4) * d), k, alto: Pintor.alto(v, cera), l, t: 3.35, d: oscuro(), txt: '4 h', luz: HUECO / 2 / e, extra: Math.random() }; m.pintor.quieto(v, p); m.pintor.mueve(v, p);
  };
  const elige = (id, avisa) => { E.vela = id; for (const m of muestras) { const si = m.v.id == id; m.b.setAttribute('aria-checked', si); if (si != m.si) { m.si = si; prende(m); } } nombra(); if (avisa) app({ que: 'vela', id }); };
  const prende = m => { if (!m.si || matchMedia('(prefers-reduced-motion: reduce)').matches) return pinta(m, m.si ? 1 : 0); let viva = 0; const paso = () => { if (!m.si) return; viva += (1 - viva) * .22; pinta(m, viva > .99 ? 1 : viva); if (viva <= .99) requestAnimationFrame(paso); }; paso(); };
  const nombra = v => { const q = v || cual(E.vela); $('nombre').textContent = q ? T(q.n, q.en) : ''; };

  const monta = () => {
    // Las de casa, las hechas a medida y, si la elegida es otra, también ella
    const lista = VELAS.filter(v => v.casa || v.mia || v.id == E.vela).sort((a, b) => (CASA.indexOf(a.id) + 99) % 99 - (CASA.indexOf(b.id) + 99) % 99), filas = Math.ceil(lista.length / 6), H = Math.max(60, Math.min(118, Math.floor((E.alto - 170) / filas)));
    $('velas').textContent = ''; muestras = lista.map(v => {
      const b = document.createElement('button'), cv = document.createElement('canvas'); cv.width = HUECO * d; cv.height = H * d; cv.style.width = HUECO + 'px'; cv.style.height = H + 'px'; b.append(cv); b.setAttribute('role', 'radio'); b.setAttribute('aria-label', T(v.n, v.en));
      b.onclick = () => elige(v.id, true); b.onmouseenter = () => nombra(v); b.onmouseleave = () => nombra(); $('velas').append(b); return { v, b, H, si: null, pintor: new Pintor(cv) };
    });
    conFotos(lista, () => { for (const m of muestras) { m.si = m.v.id == E.vela; m.b.setAttribute('aria-checked', m.si); pinta(m, m.si ? 1 : 0); } nombra(); const r = $('panel').getBoundingClientRect(); app({ que: 'mide', ancho: Math.ceil(r.width + 52), alto: Math.ceil(r.height + 42), centro: Math.ceil(r.width / 2 + 26) }); app({ que: 'muestra' }); });
  };
  const pon = s => { Object.assign(E, s); if ('es' in s) ES = s.es; $('fila').firstChild.textContent = T('Llama en movimiento', 'Moving flame'); $('fila').setAttribute('aria-checked', !E.quieta); if (!ya) { ya = true; monta(); } else if (s.vela) elige(s.vela); };
  $('fila').onclick = () => { E.quieta = !E.quieta; $('fila').setAttribute('aria-checked', !E.quieta); app({ que: 'llama', si: !E.quieta }); };
  addEventListener('keydown', e => { if (e.key == 'Escape') app({ que: 'ocultar' }); });
  addEventListener('pointerdown', e => { if (!e.target.closest('#panel')) app({ que: 'ocultar' }); });
  matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => { for (const m of muestras) pinta(m, m.si ? 1 : 0); });
  return { pon, listo: () => app({ que: 'listo' }) };
})();
Ajustes.listo();
