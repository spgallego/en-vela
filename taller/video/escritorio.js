/* El Windows 11 del vídeo: barra de tareas, ventanas y avisos, con las medidas de verdad. Todo va en unidades de Windows (1 = un píxel al 100 %).
   El fondo y los iconos salen del Windows de quien lo hace, con windows.ps1; los símbolos, de la fuente Segoe Fluent Icons. */
const Escritorio = en => {
  const ANCHO = 1280, ALTO = 720, BARRA = 48, SUELO = ALTO - BARRA, VELA = 1046;      // la pantalla, a escala 150 %; dónde cae el icono de la vela
  const { min, max, floor, round, sin, cos, PI } = Math;
  const SF = "'Segoe UI Variable Text', 'Segoe UI', system-ui, sans-serif", TIT = "'Segoe UI Variable Display', 'Segoe UI', system-ui, sans-serif", SIMB = "'Segoe Fluent Icons', 'Segoe MDL2 Assets'", MONO = "'Cascadia Mono', Consolas, monospace";
  const OSCURO = { oscuro: true, ventana: '#1f1f1f', titulo: '#262626', tinta: '#ffffff', suave: '#b4b4b8', borde: 'rgba(255,255,255,.13)', carril: 'rgba(255,255,255,.18)', acento: '#4cc2ff', verde: '#6ccb5f', tarea: 'rgba(30,30,38,.80)', filo: 'rgba(255,255,255,.10)', aviso: 'rgba(42,42,46,.97)' };
  const CLARO = { ventana: '#fbfbfb', titulo: '#f0f3f9', tinta: '#1b1b1b', suave: '#5f6066', borde: 'rgba(0,0,0,.16)', carril: 'rgba(0,0,0,.13)', acento: '#0067c0', verde: '#13a10e', tarea: 'rgba(240,243,250,.82)', filo: 'rgba(0,0,0,.08)', aviso: 'rgba(249,249,251,.98)' };
  const imagenes = {}, trae = (n, src) => { const i = new Image(); i.src = src; imagenes[n] = i; return i.decode().catch(() => { throw Error('Falta ' + src + ': ejecuta windows.ps1'); }); };
  const listo = Promise.all(['explorador', 'edge', 'terminal', 'tienda', 'fotos', 'ajustes'].map(n => trae(n, `windows/${n}.png`)).concat(trae('claro', 'windows/claro.jpg'), trae('oscuro', 'windows/oscuro.jpg'), trae('app', '../../src/envela.ico'))).then(() => {
    for (const n of ['claro', 'oscuro']) { const a = document.createElement('canvas'), b = document.createElement('canvas'); a.width = 2560; a.height = 1440; let g = a.getContext('2d'); g.imageSmoothingQuality = 'high'; g.drawImage(imagenes[n], 0, 120, 3840, 2160, 0, 0, 2560, 1440); b.width = 64; b.height = 36; g = b.getContext('2d'); g.imageSmoothingQuality = 'high'; g.filter = 'blur(2px)'; g.drawImage(a, 0, 0, 64, 36); imagenes[n] = a; imagenes[n + 'Borroso'] = b; }
  });
  let c; const usa = g => c = g;
  const txt = (s, x, y, S, col, { peso = 400, al = 'left', fam = S >= 19 ? TIT : SF } = {}) => { c.font = `${peso} ${S}px ${fam}`; c.letterSpacing = '0px'; c.textAlign = al; c.textBaseline = 'alphabetic'; c.fillStyle = col; c.fillText(s, x, y); const w = c.measureText(s).width; c.textAlign = 'left'; return w; };
  const simbolo = (hex, x, y, S, col) => { c.font = `400 ${S}px ${SIMB}`; c.letterSpacing = '0px'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = col; c.fillText(String.fromCharCode(parseInt(hex, 16)), x, y); c.textAlign = 'left'; c.textBaseline = 'alphabetic'; };
  const barra = (x, y, w, h, pct, t, col) => { caja(c, x, y, w, h, h / 2); pinta(c, t.carril); caja(c, x, y, max(h, w * min(1, pct)), h, h / 2); pinta(c, col); };

  /** El icono de la app, como src/Dibujo.cs, centrado en (0, 0) y de 20 unidades de lado. nivel: parte que queda, o -1 si está apagada. */
  const icono = (nivel, tinta) => {
    c.save(); c.translate(-10, -10); const viva = nivel >= 0, alto = viva ? 3 + 7 * nivel : 10, cima = 19 - alto; caja(c, 7, cima, 6, alto, 1.3); pinta(c, tinta);
    if (!viva) { c.beginPath(); c.moveTo(10, cima); c.bezierCurveTo(10, cima - 1.6, 10.2, cima - 2.4, 11.3, cima - 3.6); c.lineCap = 'round'; traza(c, tinta, 1.2); } else { const w = 5.6, h = 7.4, x = 10, y = cima - 1 - h, f = x - w / 2; c.beginPath(); c.moveTo(x, y); c.bezierCurveTo(x + w * .12, y + h * .28, f + w, y + h * .42, f + w, y + h * .67); c.bezierCurveTo(f + w, y + h * .88, x + w * .28, y + h, x, y + h); c.bezierCurveTo(x - w * .28, y + h, f, y + h * .88, f, y + h * .67); c.bezierCurveTo(f, y + h * .42, x - w * .12, y + h * .28, x, y); pinta(c, '#ff9a1f'); }
    c.restore();
  };
  const fondo = t => { c.drawImage(imagenes[t.oscuro ? 'oscuro' : 'claro'], 0, 0, ANCHO, ALTO); };
  /** La barra de tareas. abiertas: nombres de lo que está en marcha. toque: 0 nada, 1 el ratón encima, 2 pulsada. */
  const tareas = (t, { hora, fecha, nivel = -1, toque = 0, abiertas = [], idioma = true }) => {
    c.save(); c.beginPath(); c.rect(0, SUELO, ANCHO, BARRA); c.clip(); c.drawImage(imagenes[(t.oscuro ? 'oscuro' : 'claro') + 'Borroso'], 0, 0, ANCHO, ALTO); c.fillStyle = t.tarea; c.fillRect(0, SUELO, ANCHO, BARRA); c.fillStyle = t.filo; c.fillRect(0, SUELO, ANCHO, .8); c.restore();
    const y = SUELO + 24, pin = ['inicio', 'buscar', 'explorador', 'edge', 'terminal', 'fotos', 'tienda', 'ajustes'], x0 = ANCHO / 2 - (pin.length - 1) * 22;
    pin.forEach((n, i) => {
      const x = x0 + i * 44; if (n == 'inicio') { const g = c.createLinearGradient(x - 11, y - 11, x + 11, y + 11); g.addColorStop(0, '#7fe3ff'); g.addColorStop(1, '#0a78d4'); for (const [a, b] of [[-10.5, -10.5], [.5, -10.5], [-10.5, .5], [.5, .5]]) { caja(c, x + a, y + b, 10, 10, 1); pinta(c, g); } } else if (n == 'buscar') simbolo('E721', x, y, 19, t.tinta); else c.drawImage(imagenes[n], x - 12, y - 12, 24, 24);
      if (abiertas.includes(n)) { caja(c, x - 8, SUELO + 43, 16, 3, 1.5); pinta(c, t.acento); }
    });
    simbolo('E70E', VELA - 32, y, 12, t.tinta); if (toque) { caja(c, VELA - 16, SUELO + 5, 32, 38, 4); pinta(c, t.oscuro ? `rgba(255,255,255,${toque > 1 ? .07 : .12})` : `rgba(255,255,255,${toque > 1 ? .5 : .75})`); }
    c.save(); c.translate(VELA, y); c.scale(.86, .86); icono(nivel, t.tinta); c.restore();
    if (idioma) txt(en ? 'ENG' : 'ESP', VELA + 37, y + 4.5, 12, t.tinta, { al: 'center' }); ['E701', 'E767', 'E83F'].forEach((s, i) => simbolo(s, VELA + 76 + i * 25, y, i == 2 ? 19 : 16, t.tinta));
    txt(hora, ANCHO - 14, y - 3, 12, t.tinta, { al: 'right' }); txt(fecha, ANCHO - 14, y + 13, 12, t.tinta, { al: 'right' });
  };
  /** Una ventana. a: de 0 a 1 mientras se abre. cuerpo(w, h) se dibuja debajo de la barra de título. */
  const ventana = (t, x, y, w, h, titulo, glifo, a, cuerpo, col) => {
    if (a <= 0) return; const e = .90 + .10 * a; c.save(); c.globalAlpha *= min(1, a * 1.5); c.translate(x + w / 2, y + h / 2); c.scale(e, e); c.translate(-w / 2, -h / 2);
    c.shadowColor = t.oscuro ? 'rgba(0,0,0,.55)' : 'rgba(10,30,70,.28)'; c.shadowBlur = 50; c.shadowOffsetY = 18; caja(c, 0, 0, w, h, 8); pinta(c, col || t.ventana); c.shadowColor = 'transparent'; recorta(c, () => caja(c, 0, 0, w, h, 8), () => { c.fillStyle = col ? 'rgba(255,255,255,.06)' : t.titulo; c.fillRect(0, 0, w, 32); }); caja(c, .4, .4, w - .8, h - .8, 7.6); traza(c, t.borde, .8);
    const ti = col ? '#fff' : t.tinta; simbolo(glifo, 18, 16.5, 14, ti); txt(titulo, 34, 20.5, 12.5, ti); ['E8BB', 'E922', 'E921'].forEach((s, i) => simbolo(s, w - 23 - i * 44, 16.5, 10, ti)); c.save(); c.translate(0, 32); cuerpo(w, h - 32); c.restore(); c.restore();
  };

  /* ---- Lo que la gente deja en marcha ---- */
  const horas = m => { m = max(5, round(m / 5) * 5); return m < 60 ? m + ' min' : floor(m / 60) + ' h' + (m % 60 ? ' ' + m % 60 + ' min' : ''); }, queda = (av, k) => 480 * (1 - av) / .36 * k, por = v => floor(min(1, v) * 100 + 1e-6) + (en ? '%' : ' %');
  const T = en ? { agente: 'Agent', orden: 'fix the failing tests and ship it', pasos: ['Read 214 files', 'Edited src/payments.ts'], tests: 'Running the tests', trabaja: 'Working', hecho: 'All 48 tests pass. Pushed to main.', juegos: 'Games', juego: 'North Light', baja: 'Downloading · 84.2 GB', listoj: 'Ready to play', editor: 'Video editor', video: 'holiday_final_v3.mp4', exporta: 'Exporting in 4K', listov: 'Exported', copiando: 'Copying 2,431 items from Photos to Backup (E:)', completado: ' complete', quedan: 'left', mas: 'More details' }
    : { agente: 'Agente', orden: 'arregla los tests que fallan y súbelo', pasos: ['214 archivos leídos', 'src/pagos.ts cambiado'], tests: 'Pasando los tests', trabaja: 'Trabajando', hecho: 'Los 48 tests pasan. Subido a main.', juegos: 'Juegos', juego: 'Faro del Norte', baja: 'Descargando · 84,2 GB', listoj: 'Listo para jugar', editor: 'Editor de vídeo', video: 'vacaciones_final_v3.mp4', exporta: 'Exportando en 4K', listov: 'Exportado', copiando: 'Copiando 2.431 elementos de Fotos a Copia (E:)', completado: ' completado', quedan: 'Quedan', mas: 'Más detalles' };
  const resta = (av, k) => en ? horas(queda(av, k)) + ' ' + T.quedan : T.quedan + ' ' + horas(queda(av, k));
  const agente = (av, f, viva) => (w, h) => {
    const n = min(48, floor(48 * av)), L = (s, y, col, x = 22) => txt(s, x, y, 16, col, { fam: MONO }), fin = av >= 1; L('>', 36, '#4cc2ff'); L(T.orden, 36, '#ffffff', 42);
    T.pasos.forEach((s, i) => { c.beginPath(); c.arc(27, 71 + i * 30, 4, 0, TAU); pinta(c, '#6ccb5f'); L(s, 76 + i * 30, '#d6d6da', 42); }); const y = 136; c.beginPath(); c.arc(27, y - 5, 4, 0, TAU); pinta(c, fin ? '#6ccb5f' : `rgba(255,177,74,${viva ? .55 + .45 * sin(f * .16) : .5})`); L(T.tests, y, '#fff', 42); txt(n + '/48', w - 24, y, 16, '#fff', { fam: MONO, al: 'right' });
    const N = 48, a = (w - 66) / N; for (let i = 0; i < N; i++) { c.fillStyle = i < n ? '#6ccb5f' : i == n && viva ? '#ffb14a' : 'rgba(255,255,255,.14)'; c.fillRect(42 + i * a, y + 16, a - 2.2, 14); }
    if (fin) { L('✓', y + 66, '#6ccb5f'); L(T.hecho, y + 66, '#fff', 42); } else { const g = '·✢✳✻✽✻✳✢'[viva ? floor(f / 7) % 8 : 0]; L(g, y + 66, '#ffb14a'); L(T.trabaja + '…', y + 66, '#ffb14a', 42); }
  };
  const caratula = (x, y, w, h) => { recorta(c, () => caja(c, x, y, w, h, 5), () => {
    pintaRect(x, y, w, h, lin(c, 0, y, 0, y + h, '#10183f', '#4a3a7c', '#f0936b')); c.beginPath(); c.moveTo(x + w * .52, y + h * .30); c.lineTo(x - w * .4, y + h * .02); c.lineTo(x - w * .4, y + h * .44); c.closePath(); pinta(c, 'rgba(255,240,190,.42)'); for (const [d, a, k] of [[.70, 5, '#3a2d63'], [.82, 7, '#1d1a40']]) { c.beginPath(); c.moveTo(x, y + h); for (let i = 0; i <= w; i += 4) c.lineTo(x + i, y + h * d + a * sin(i * .09 + d * 9)); c.lineTo(x + w, y + h); c.closePath(); pinta(c, k); }
    poli(c, [[x + w * .45, y + h * .34], [x + w * .59, y + h * .34], [x + w * .64, y + h * .80], [x + w * .40, y + h * .80]]); pinta(c, '#f4ead8'); c.fillStyle = '#d8483c'; c.fillRect(x + w * .425, y + h * .50, w * .19, h * .08); c.fillRect(x + w * .41, y + h * .67, w * .22, h * .08); caja(c, x + w * .44, y + h * .24, w * .16, h * .10, 2); pinta(c, '#fff0b8'); poli(c, [[x + w * .42, y + h * .24], [x + w * .62, y + h * .24], [x + w * .52, y + h * .16]]); pinta(c, '#d8483c'); }); };
  const pintaRect = (x, y, w, h, f) => { c.fillStyle = f; c.fillRect(x, y, w, h); };
  const juego = (av, t) => (w, h) => { const q = 1 - (1 - av) * 1.22, g = h > 200, cw = g ? 138 : 84, x = cw + 38; caratula(18, 16, cw, h - 32); txt(T.juego, x, g ? 52 : 42, g ? 27 : 21, t.tinta, { peso: 600 }); txt(av >= 1 ? T.listoj : T.baja, x, g ? 80 : 65, g ? 16 : 14, t.suave); barra(x, h - 48, w - x - 22, 6, q, t, t.acento); txt(av >= 1 ? '' : resta(av, .82), x, h - 19, 13, t.suave); txt(por(q), w - 22, h - 17, 17, t.tinta, { al: 'right', peso: 600 }); };
  const video = (av, t) => (w, h) => {
    const q = 1 - (1 - av) * .9, g = h > 200, tw = g ? 296 : min((h - 36) * 16 / 9, w * .33); recorta(c, () => caja(c, 18, 18, tw, h - 36, 5), () => { pintaRect(18, 18, tw, h - 36, lin(c, 0, 18, 0, h - 18, '#5ec3ee', '#bfe9f2', '#f6e2b3')); c.beginPath(); c.arc(18 + tw * .72, 18 + h * .22, 9, 0, TAU); pinta(c, '#fff7d6'); c.fillStyle = '#1d8fb8'; c.fillRect(18, 18 + (h - 36) * .55, tw, h); c.beginPath(); c.moveTo(18, h); c.lineTo(18, h - 34); c.quadraticCurveTo(18 + tw * .45, h - 48, 18 + tw, h - 20); c.lineTo(18 + tw, h); pinta(c, '#ecd4a0'); });
    txt(T.video, 36 + tw, g ? 46 : 39, 17, t.tinta, { peso: 600 }); txt(av >= 1 ? T.listov : T.exporta, 36 + tw, g ? 71 : 61, 14, t.suave); barra(36 + tw, h - 47, w - tw - 58, 6, q, t, t.acento); txt(av >= 1 ? '' : resta(av, .6), 36 + tw, h - 18, 13, t.suave); txt(por(q), w - 22, h - 16, 17, t.tinta, { al: 'right', peso: 600 });
  };
  const copia = (av, t) => (w, h) => { const q = 1 - (1 - av) * .78; txt(T.copiando, 20, 27, 13.5, t.tinta); txt(por(q) + T.completado, 20, 54, 20, t.tinta); simbolo('E769', w - 58, 47, 13, t.tinta); simbolo('E711', w - 28, 47, 13, t.tinta); if (h < 170) return barra(20, 70, w - 40, 16, q, t, t.verde);
    const x = 20, y = 72, W = w - 40, H = h - 112, sube = i => .62 + .16 * sin(i * .09) + .09 * sin(i * .23 + 1) + .05 * sin(i * .61); caja(c, x, y, W, H, 4); pinta(c, t.oscuro ? 'rgba(255,255,255,.06)' : 'rgba(0,0,0,.045)');      // con más sitio, la gráfica de velocidad
    recorta(c, () => caja(c, x, y, W, H, 4), () => { pintaRect(x, y, W * q, H, t.oscuro ? 'rgba(108,203,95,.22)' : 'rgba(19,161,14,.16)'); c.beginPath(); c.moveTo(x, y + H); for (let i = 0; i <= W * q; i += 3) c.lineTo(x + i, y + H * (1 - sube(i))); c.lineTo(x + W * q, y + H); c.closePath(); pinta(c, t.verde); });
    txt(resta(av, .4), 20, h - 16, 13.5, t.suave); txt('112 MB/s', w - 20, h - 16, 13.5, t.suave, { al: 'right' }); };
  /** Una sola de las cuatro. */
  const caso = (t, i, x, y, w, h, av, f, viva, a) => { const q = 1 - (1 - av) * .78; ventana(t, x, y, w, h, [T.agente, T.juegos, T.editor, por(q) + T.completado][i], ['E756', 'E7FC', 'E714', 'E8B7'][i], a, [agente(av, f, viva), juego(av, t), video(av, t), copia(av, t)][i], i ? undefined : '#101014'); };
  /** Las cuatro, en su sitio. donde: [x, y, w, h] de cada una. abre: de 0 a 1 cada una. */
  const casos = (t, av, f, viva, donde, abre) => {
    ventana(t, ...donde[0], T.agente, 'E756', abre[0], agente(av, f, viva), '#101014'); ventana(t, ...donde[1], T.juegos, 'E7FC', abre[1], juego(av, t)); ventana(t, ...donde[2], T.editor, 'E714', abre[2], video(av, t)); ventana(t, ...donde[3], por(1 - (1 - av) * .78) + T.completado, 'E8B7', abre[3], copia(av, t));
  };
  /** La notificación de la app, abajo a la derecha. a: de 0 (fuera) a 1 (dentro). */
  const aviso = (t, a, uno, dos) => { if (a <= 0) return; const w = 364, h = 112, x = ANCHO - 12 - w + (1 - a) * (w + 40), y = SUELO - 12 - h; c.save(); c.shadowColor = 'rgba(0,0,0,.35)'; c.shadowBlur = 40; c.shadowOffsetY = 12; caja(c, x, y, w, h, 8); pinta(c, t.aviso); c.shadowColor = 'transparent'; caja(c, x + .4, y + .4, w - .8, h - .8, 7.6); traza(c, t.borde, .8); c.drawImage(imagenes.app, x + 16, y + 12, 16, 16); txt('En vela', x + 40, y + 25, 12.5, t.tinta); simbolo('E712', x + w - 48, y + 20, 13, t.suave); simbolo('E8BB', x + w - 22, y + 20, 10, t.suave); c.drawImage(imagenes.app, x + 16, y + 46, 48, 48); txt(uno, x + 80, y + 66, 15, t.tinta, { peso: 600 }); txt(dos, x + 80, y + 87, 14, t.suave); c.restore(); };
  return { ANCHO, ALTO, SUELO, VELA, OSCURO, CLARO, listo, usa, fondo, tareas, casos, caso, aviso, icono, txt, imagenes };
};
