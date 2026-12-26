/* La vela: se estira y al soltarla se enciende; se toca y se apaga. Es el mismo comportamiento que src/Vela.cs.
   La app (mac/EnVela.swift) la abre en una ventana transparente bajo la barra de menús. Hablan así:
     de aquí a la app:  { que: 'listo' | 'encender' | 'apagar' | 'ocultar' | 'oculta' | 'menu', ... }
     de la app a aquí:  Vela.pon({ activa, fin, sinFin, ... }), con abre: true para que salga, y Vela.esconde()
   Abierta en un navegador, sin app, se simula sola: sirve para probarla. */
const Vela = (() => {
  const ANCHO = 420, CENTRO = 290, SOBRE = 112, BALDA = 30;                   // la ventana, en puntos
  const $ = s => document.getElementById(s), fijo = $('fijo'), fuego = $('fuego'), todo = $('todo'), rotulo = $('rotulo'), pintor = new Pintor(fijo, fuego);
  const E = { activa: false, fin: null, sinFin: false, vela: 'clasica', quieta: false, minutos: 120, oscuro: false, estirada: true, ausente: false };
  let v = cual('clasica'), suelo = 0, alto = 0, vAlto = 0, altoObj = 0, viva = 0, vViva = 0, brillo = 0, visto = 0, sale = 0, vSale = 0, vaiven = 0, minutos = 120;
  let dura = 0, abierta = false, abriendo = false, antes = 0, apagada = -9e9, encendida = -9e9, zona = '', arr = null, gesto = null, turno = 0, bucle = 0, aviso = '', avisoHasta = 0;
  const calma = matchMedia('(prefers-reduced-motion: reduce)'), dpr = () => Math.max(1, window.devicePixelRatio || 1);
  const minutosAhora = () => arr || !E.activa ? minutos : E.sinFin ? SIEMPRE : Math.max(0, (E.fin - Date.now()) / 6e4);

  /* ---- La app ---- */
  const app = window.webkit?.messageHandlers?.vela ? m => window.webkit.messageHandlers.vela.postMessage(m) : m => {
    if (m.que == 'listo') pon({ abre: true, es: !navigator.language.startsWith('en') });
    if (m.que == 'encender') pon({ activa: true, sinFin: m.min >= SIEMPRE, fin: m.min >= SIEMPRE ? null : Date.now() + m.min * 6e4 });
    if (m.que == 'apagar') pon({ activa: false, fin: null, sinFin: false });
    if (m.que == 'ocultar') esconde(); if (m.que == 'oculta') setTimeout(() => pon({ abre: true }), 500);
  };
  const pon = s => {
    const antesActiva = E.activa, otra = s.vela && s.vela != E.vela; Object.assign(E, s); if ('es' in s) ES = s.es; if ('h12' in s) H12 = s.h12;
    if (!abierta) { if (!E.activa) minutos = s.consumida ? 0 : E.minutos; if (s.abre) aviso = ''; } else if (antesActiva != E.activa) { if (E.activa) { encendida = performance.now(); vViva = 5; } else { apagada = performance.now(); if (s.porque && s.porque != 'manual') minutos = 0; } }
    if (s.aviso) { aviso = s.aviso; dura = s.consumida ? 7500 : 4000; avisoHasta = performance.now() + dura; }
    if (!abierta && !s.abre) return;
    if (!abierta || otra) { v = cual(E.vela) || VELAS[0]; medir(); if (!abierta && !abriendo) { abriendo = true; conFotos([v], () => { abriendo = false; muestra(); }); } }
    if (!arr) altoObj = altoDe(minutosAhora()); arranca();
  };
  const medir = () => {
    suelo = ALTO_MAX + SOBRE + v.alza; const H = suelo + BALDA, d = dpr(); todo.style.width = ANCHO + 'px'; todo.style.height = H + 'px';
    fijo.width = Math.round(ANCHO * d); fijo.height = Math.round(H * d); fijo.style.width = ANCHO + 'px'; fijo.style.height = H + 'px'; pintor.clave = ''; app({ que: 'mide', ancho: ANCHO, alto: H, centro: CENTRO });
  };
  const muestra = () => {
    abierta = true; altoObj = altoDe(minutosAhora()); alto = altoObj; vAlto = 0; brillo = viva = E.activa ? 1 : 0; visto = 0; sale = vSale = 0; antes = performance.now(); encendida = antes; if (aviso) avisoHasta = antes + dura; if (!E.activa && !minutos) apagada = antes;      // sale ya consumida, a avisar
    if (!E.estirada && !E.activa && minutos) setTimeout(() => { if (!arr && !E.activa) { vAlto = 210; arranca(); } }, 650);      // quien nunca la ha estirado ve cómo da un tirón
    app({ que: 'muestra' }); arranca();
  };
  const esconde = () => { if (!abierta || arr) return; abierta = false; arranca(); };

  /* ---- El tiempo es la altura ---- */
  const enciende = () => { if (minutos <= 0) minutos = E.minutos; app({ que: 'encender', min: minutos }); };
  const toca = () => { if (!E.activa) return enciende(); minutos = Math.max(1, Math.ceil(minutosAhora())); app({ que: 'apagar' }); };
  const deja = min => { minutos = min; altoObj = altoDe(min); if (!min) { if (E.activa) app({ que: 'apagar' }); return; } if (min < SIEMPRE) E.minutos = min; E.estirada = true; app({ que: 'encender', min, guarda: min < SIEMPRE }); };
  const paso = s => { const min = vecino(minutosAhora(), s); if (E.activa) deja(min); else { minutos = Math.max(5, min); altoObj = altoDe(minutos); } arranca(); };

  /* ---- Ratón y teclado ---- */
  const cima = () => suelo - v.alza - alto;
  const donde = e => {
    const x = Math.abs(e.clientX - CENTRO), y = e.clientY, c = cima(), sola = e.clientX - CENTRO; if (x < 20 && y < c + 2 && y > c - (E.activa ? 74 : 44)) return 'fuego';
    return y < suelo + 8 && ((x < Math.max(v.radio, 12) + 13 || (sola > 0 && sola < v.radio + (v.lejos || 0) + 13)) && y > c - 8 || x < v.base + 4 && y > suelo - v.alza) ? 'cera' : '';
  };
  addEventListener('pointerdown', e => {
    if (e.button || e.ctrlKey) return; zona = donde(e); if (!zona) return app({ que: 'ocultar' }); todo.setPointerCapture?.(e.pointerId);
    arr = { y: e.clientY, alto, movida: false }; minutos = Math.ceil(E.activa ? E.sinFin ? SIEMPRE : (E.fin - Date.now()) / 6e4 : minutos); if (zona == 'fuego') gesto = { m: E.activa ? 'apagar' : 'encender', t: performance.now(), hecho: 0 }; arranca();
  });
  addEventListener('pointermove', e => {
    if (arr) {
      const sube = arr.y - e.clientY; if (!arr.movida && Math.abs(sube) < 4) return; arr.movida = true; gesto = null; let a = arr.alto + sube; minutos = minutosDe(a);
      if (a > ALTO_MAX) a = ALTO_MAX + 24 * (1 - Math.exp(-(a - ALTO_MAX) / 60)); else if (a > ALTO_CORTO) a = altoDe(minutos) + .3 * (a - altoDe(minutos)); else if (a < ALTO_MIN) a = ALTO_MIN - 6 * (1 - Math.exp(-(ALTO_MIN - a) / 20));
      altoObj = a; arranca();
    } else { const z = donde(e); if (z != zona) { zona = z; arranca(); } }
  });
  const suelta = () => {
    if (!arr) return; const m = arr.movida; arr = null; if (m) return deja(minutos), arranca(); if (!gesto) return toca(), arranca();
    const g = gesto, remata = () => { if (g.hecho) return; g.hecho = performance.now(); if (E.activa == (g.m == 'apagar')) toca(); arranca(); }; setTimeout(remata, calma.matches ? 0 : Math.max(0, (g.m == 'apagar' ? 120 : 190) - (performance.now() - g.t)));
  };
  addEventListener('pointerup', e => { if (!e.button) suelta(); }); addEventListener('pointercancel', suelta); document.addEventListener('pointerleave', () => { if (!arr) { zona = ''; arranca(); } });
  addEventListener('contextmenu', e => { e.preventDefault(); if (donde(e)) app({ que: 'menu', x: e.clientX, y: e.clientY }); });
  addEventListener('keydown', e => { const k = e.key; if (k == 'Escape') app({ que: 'ocultar' }); else if (k == ' ' || k == 'Enter') toca(); else if (k == 'ArrowUp' || k == 'ArrowRight') paso(1); else if (k == 'ArrowDown' || k == 'ArrowLeft') paso(-1); else return; e.preventDefault(); });

  /* ---- Puntero: el mechero y el apagavelas, en negro con borde blanco, como el cursor del Mac ---- */
  const hechos = {}, NEGRO = CURSORES.find(c => c.id == 'negro'), CAMPANA = APAGAR.find(c => c.id == 'apagavelas');
  const punta = (m, p, t = 0) => {
    const clave = m + p.toFixed(1) + (p ? t % 3 : 0); if (hechos[clave]) return hechos[clave]; const W = 56, H = 74, X = 14, Y = 33;
    const pinta = d => {
      const c = document.createElement('canvas'); c.width = W * d; c.height = H * d; const g = c.getContext('2d'); g.setTransform(d, 0, 0, d, X * d, Y * d);
      if (m == 'encender') NEGRO.pon(g, m, p, t / 5); else { CAMPANA.pon(g, p, 0); const q = document.createElement('canvas'); q.width = c.width; q.height = c.height; q.getContext('2d').drawImage(c, 0, 0); g.setTransform(1, 0, 0, 1, 0, 0); g.globalCompositeOperation = 'difference'; g.fillStyle = '#fff'; g.fillRect(0, 0, c.width, c.height); g.globalCompositeOperation = 'destination-in'; g.drawImage(q, 0, 0); }
      return c.toDataURL();
    };
    return hechos[clave] = `-webkit-image-set(url(${pinta(1)}) 1x, url(${pinta(2)}) 2x) ${X} ${Y}, pointer`;
  };
  const apunta = ahora => {
    if (gesto) { const q = ahora - gesto.hecho; if (gesto.hecho && (q > 700 || zona != 'fuego')) gesto = null; }
    let c = zona || arr ? 'pointer' : 'default';
    if (gesto || (zona == 'fuego' && !arr)) { const q = gesto ? ahora - (gesto.hecho || gesto.t) : 0; c = gesto?.m == 'apagar' ? punta('apagar', gesto.hecho ? q < 260 ? 1 : tope(1 - (q - 260) / 160) : tope(q / 120)) : gesto ? punta('encender', gesto.hecho && q > 240 ? 0 : 1, Math.floor(q / 65)) : punta(E.activa ? 'apagar' : 'encender', 0); }
    if (todo.style.cursor != c) todo.style.cursor = c;
  };

  /* ---- Cada fotograma ---- */
  const muelle = (x, vel, obj, f, r, dt) => { for (let i = 0; i < 4; i++) { vel += (f * (obj - x) - r * vel) * dt / 4; x += vel * dt / 4; } return [x, vel]; };
  const arranca = () => { clearTimeout(turno); turno = 0; if (!bucle) { bucle = requestAnimationFrame(cuadro); if (performance.now() - antes > 100) antes = performance.now() - 8; } };
  const cuadro = ahora => {
    bucle = 0; if (abierta && fijo.width != Math.round(ANCHO * dpr())) medir();         // ha pasado a otra pantalla
    const dt = tope((ahora - antes) / 1000, 0, .05), quieta = calma.matches; antes = ahora; const act = E.activa, danza = act && !E.quieta && !quieta && !E.ausente;
    if (quieta) { alto = altoObj; brillo = viva = act ? 1 : 0; sale = abierta ? 1 : 0; vAlto = vViva = vSale = 0; }
    else {
      [alto, vAlto] = arr ? muelle(alto, vAlto, altoObj, 2600, 95, dt) : muelle(alto, vAlto, altoObj, 260, 23, dt); [sale, vSale] = abierta ? muelle(sale, vSale, 1, 210, 26, dt) : muelle(sale, vSale, 0, 420, 40, dt);
      const obj = act ? arr && gesto?.m == 'apagar' ? .45 : arr ? tope((altoObj - ALTO_MIN + 4) / 20) : 1 : 0;
      if (act) [viva, vViva] = muelle(viva, vViva, obj, 170, 15, dt); else { viva = Math.max(0, viva - dt * 7); vViva = 0; }
      brillo += (Math.min(1, viva) - brillo) * Math.min(1, dt * (act ? 7 : 5)); if (!act && brillo < .004) brillo = 0;
    }
    const desde = (ahora - apagada) / 1000, humea = !act && desde < 2.1 && !quieta, hayAviso = aviso && ahora < avisoHasta; if (danza || humea) vaiven += dt;
    const ver = abierta && (arr || !act || zona || hayAviso || ahora - encendida < 1800) && (hayAviso || !(minutos == 0 && !act && !arr)); visto += ((ver ? 1 : 0) - visto) * (quieta ? 1 : Math.min(1, dt * (ver ? 11 : 9))); if (Math.abs(visto - (ver ? 1 : 0)) < .01) visto = ver ? 1 : 0;
    const seMueve = arr || gesto || Math.abs(alto - altoObj) > .15 || Math.abs(vAlto) > 1 || Math.abs(sale - (abierta ? 1 : 0)) > .003 || (act ? Math.abs(viva - 1) > .01 || Math.abs(vViva) > .05 || brillo < .985 : viva > 0 || brillo > 0) || (visto > 0 && visto < 1);
    try { pinta(humea ? desde : -1, hayAviso, seMueve); } catch (e) { if (!v.mia) throw e; app({ que: 'fallo', texto: v.n + ': ' + e }); v = VELAS[0]; medir(); }     // una hecha a medida que falla: sale la Clásica
    apunta(ahora);
    if (!abierta && sale < .02) { fijo.width = fijo.width; app({ que: 'oculta' }); return; }
    // Lo quieto no gasta: sin nada que mover, se para, y lo despierta el ratón o la app
    if (seMueve || humea) arranca(); else if (danza) turno = setTimeout(arranca, Math.max(50, v.ritmo) - 12); else if (hayAviso || (act && ver && !zona)) turno = setTimeout(arranca, 250);
  };
  const pinta = (humo, hayAviso, prisa) => {
    const d = dpr(), a = Pintor.alto(v, Math.max(4, Math.round(alto * d * 2) / (d * 2))), txt = duracion(minutosAhora()), p = { x: CENTRO * d, suelo: Math.round(suelo * d), k: d, alto: a, l: Math.round(brillo * 128) / 128, d: E.oscuro, txt, extra: E.oscuro };
    pintor.quieto(v, p, c => {                          // la balda en la que se apoya
      c.scale(d, d); const w = Math.max(v.radio + (v.lejos || 0), v.base) + 20, y = suelo - .5; c.shadowColor = 'rgba(0,0,0,.34)'; c.shadowBlur = 11 * d; c.shadowOffsetY = 3.5 * d; caja(c, CENTRO - w, y, 2 * w, 5, 2.5); pinta1(c, E.oscuro ? '#5b5b61' : '#fbfbfc'); c.shadowColor = 'transparent';
      caja(c, CENTRO - w + .25, y + .25, 2 * w - .5, 4.5, 2.25); traza(c, E.oscuro ? 'rgba(255,255,255,.22)' : 'rgba(0,0,0,.13)', .5);
    });
    const [x, y] = pintor.mueve(v, { ...p, l: Math.min(1.08, Math.max(0, viva)), t: vaiven + 3, humo, prisa }); fuego.style.transform = `translate(${x / d}px,${y / d}px) scale(${1 / d})`;
    const s = tope(sale); todo.style.opacity = tope(s * 1.6); todo.style.transform = s > .999 ? '' : `translateY(${-22 * (1 - s)}px)`;
    if (visto > 0) {
      let c, h = ''; const act = E.activa && !arr; if (hayAviso) c = aviso; else if (!minutos && !act) c = T('Apagar', 'Off'); else if (act ? E.sinFin : minutos >= SIEMPRE) c = T('Hasta que la apagues', 'Until you blow it out'); else { c = txt; h = cuando(act ? E.fin : Date.now() + minutos * 6e4); }
      if (rotulo._t != c + h) { rotulo._t = c + h; rotulo.firstChild.textContent = c; rotulo.lastChild.textContent = h; todo.setAttribute('aria-valuetext', c + (h ? ', ' + h : '')); }
      rotulo.style.transform = `translate(${CENTRO - Math.max(v.radio, v.vuelo) - 16 - 6 * (1 - visto)}px,${Math.min(suelo - 40, cima() - 17)}px) translateX(-100%)`;
    }
    rotulo.style.opacity = visto; todo.setAttribute('aria-label', T('Vela', 'Candle'));
  };
  const pinta1 = (c, f) => { c.fillStyle = f; c.fill(); };
  return { pon, esconde, listo: () => app({ que: 'listo' }), mira: () => ({ ...E, alto, altoObj, viva, brillo, sale, zona, abierta, minutos, movil: !!bucle || !!turno, cima: cima(), suelo, centro: CENTRO }) };
})();
Vela.listo();
