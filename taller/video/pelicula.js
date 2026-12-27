/* El vídeo de lanzamiento. La «l» es la vela: no sale nunca del plano, y las palabras cambian a su alrededor.

   Las velas, los punteros, los tiempos y los textos de la app son los suyos: mac/web y taller/estilos. Aquí solo está la película.
   Todo sale del número de fotograma, sin nada que dependa de lo anterior: draw(f, n) pinta el instante f del fotograma n.
   60 por segundo, a 112,5 pulsos por minuto: un pulso son 32 fotogramas y un compás, 128. exportar.mjs lo saca y sonido.py lo pone en música. */
window.cinetic = (() => {
  const W = 1920, H = 1080, FPS = 60, q = new URLSearchParams(location.search), en = q.get('idioma') == 'en', lienzo = document.getElementById('pantalla'), principal = lienzo.getContext('2d', { alpha: false, willReadFrequently: true }); let c = principal;
  ES = !en;
  const C = en ? {
    trabaja: 'You leave your PC working.', duerme: 'You go to bed.', el: ['It falls as', 'eep too.'], titulo: ['Your PC, en ve', 'a.'], glosa: 'en vela: Spanish for “up all night”', estira: ['Pul', ''], arde: 'Candle lit, PC awake.',
    cambia: ['Resty', 'e it.'], pide: ['Or te', 'l your agent.'], ruego: 'Make me one that’s a cactus, and blooms when I light it', aviso: ['The candle has burned down', 'Your PC can sleep now.'], gratis: 'Free. For Windows and Mac.'
  } : {
    trabaja: 'Dejas el PC trabajando.', duerme: 'Te vas a dormir.', el: ['Y é', ' también.'], titulo: ['Tu PC, en ve', 'a.'], glosa: 'en vela: despierto toda la noche', estira: ['Estíra', 'a'], arde: 'Vela encendida, PC despierto.',
    cambia: ['Cámbia', 'a.'], pide: ['O pide ', 'a tuya.'], ruego: 'Hazme una que sea un cactus, y que al encenderla florezca', aviso: ['La vela se ha consumido', 'El PC ya puede dormirse.'], gratis: 'Gratis. Para Windows y Mac.'
  };
  const T = { duerme: 192, tambien: 272, negro: 352, chispa: 448, mechero: 464, vela: 480, flujo: 640, clic: 704, coge: 768, suelta: 896, recoge: 1000, corre: 1056, fin: 1344, cambia: 1408, balda: 1664, pide: 1792, envia: 1892, brota: 1908, florece: 1952, final: 2048, apaga: 2240, total: 2304 };
  const TINTA = '#1b1423';

  /* ---- Curvas ---- */
  const { sin, cos, PI, min, max, abs, exp, round, floor, ceil, hypot, sqrt } = Math;
  const p = (f, a, b) => tope((f - a) / (b - a)), sua = x => x * x * (3 - 2 * x), sale = x => 1 - (1 - x) ** 3, frena = x => 1 - (1 - x) ** 5, entra = x => x ** 3;
  const muelle = (f, desde, hz = 2.6, z = .52) => { const t = (f - desde) / FPS; if (t <= 0) return 0; const w = 2 * PI * hz, d = w * sqrt(1 - z * z); return 1 - exp(-z * w * t) * (cos(d * t) + z * w / d * sin(d * t)); };
  const color = (a, b, k) => { const v = s => [1, 3, 5].map(i => parseInt(s.slice(i, i + 2), 16)), x = v(a), y = v(b); return `rgb(${x.map((q, i) => round(mezcla(q, y[i], k)))})`; };
  const pulso = f => 1 + .035 * sin(f * .19) + .022 * sin(f * .47 + 1) + .012 * sin(f * 1.13);

  /* ---- Letras ---- */
  const FUENTE = "'Segoe UI Variable Display', 'Segoe UI', system-ui, sans-serif", medidas = new Map();
  const letra = (S, peso) => { c.font = `${peso} ${S}px ${FUENTE}`; c.letterSpacing = (S > 60 ? -.024 : -.006) * S + 'px'; };
  /** Dónde empieza cada letra y cuánto ocupa el conjunto, para un cuerpo de 1. */
  const mide = (s, peso = 600, grande = true) => { const k = s + peso + grande; if (!medidas.has(k)) { const S = grande ? 200 : 50; letra(S, peso); medidas.set(k, { x: [...s].map((q, i) => (c.measureText(s.slice(0, i + 1)).width - c.measureText(q).width) / S), w: c.measureText(s).width / S }); } return medidas.get(k); };
  /** Una línea desde x. Las letras entran de una en una desde abajo y salen por arriba. */
  const linea = (s, x, y, S, tinta, { f = 0, viene = -99, va = 1e9, paso = 1, peso = 600, alfa = 1, lejos = .36, orden = 0 } = {}) => {
    const m = mide(s, peso, S > 60), n = s.length; letra(S, peso); c.fillStyle = tinta; c.textBaseline = 'alphabetic';
    for (let i = 0; i < n; i++) { const j = orden < 0 ? n - 1 - i : i, e = frena(p(f, viene + j * paso, viene + j * paso + 15)), z = entra(p(f, va + j * paso * .5, va + j * paso * .5 + 9)), a = alfa * min(1, e * 1.6) * (1 - z); if (a <= 0) continue; c.globalAlpha = a; c.fillText(s[i], x + m.x[i] * S, y + (1 - e) * lejos * S - z * lejos * S); }
    c.globalAlpha = 1; return m.w * S;
  };
  const centrada = (s, y, S, tinta, o = {}) => linea(s, W / 2 - mide(s, o.peso, S > 60).w * S / 2, y, S, tinta, o);
  /** Una palabra partida por la vela: dónde cae la vela para que el conjunto quede centrado. */
  const sitio = ([a, b], S, hueco) => W / 2 + (mide(a).w * S - mide(b).w * S) / 2;
  const partida = ([a, b], x, y, S, hueco, tinta, o = {}, o2 = o) => { linea(a, x - hueco / 2 - mide(a).w * S, y, S, tinta, { orden: -1, ...o }); linea(b, x + hueco / 2, y, S, tinta, o2); };

  /* ---- Luz ---- */
  const PASOS = [[0, .60], [.05, .47], [.12, .325], [.22, .21], [.36, .118], [.52, .056], [.7, .02], [.86, .005], [1, 0]];
  const brillo = (x, y, r, a, tono = '255,150,58') => { if (a <= .002 || r <= 1) return; const g = c.createRadialGradient(x, y, 0, x, y, r); for (const [d, v] of PASOS) g.addColorStop(d, `rgba(${tono},${v * a})`); c.save(); c.globalCompositeOperation = 'screen'; c.fillStyle = g; c.fillRect(x - r, y - r, 2 * r, 2 * r); c.restore(); };
  /** Tinta de letra a la luz de la vela: clara cerca de la llama y apagada lejos. */
  const alumbrada = (x, y, r, fondo = 'rgba(96,78,110,0)') => { const g = c.createRadialGradient(x, y, 0, x, y, max(2, r)); g.addColorStop(0, '#fff8e8'); g.addColorStop(.3, '#ffeccb'); g.addColorStop(.62, '#f2c08a'); g.addColorStop(.86, 'rgba(190,122,86,.75)'); g.addColorStop(1, fondo); return g; };
  const suelo = (a, b = '#0c0913') => { const g = c.createRadialGradient(W / 2, H * .52, 0, W / 2, H * .52, 1150); g.addColorStop(0, a); g.addColorStop(1, b); c.fillStyle = g; c.fillRect(0, 0, W, H); };

  /* ---- Las velas, con el código de la app ---- */
  for (const v of VELAS) { v.luce = v.resplandor; v.resplandor = 0; }              // la luz de alrededor la pone la película
  const fina = CERA.deCera({ id: 'fina', n: 'Fina', radio: 10, alza: 3.2, color: [.93, .862, .735] }); Object.assign(fina, { ...DE_SERIE, ...fina, luce: 1, resplandor: 0, humea: 1 });      // la l: igual de ancha que la letra
  const cactus = nueva({
    id: 'cactus', n: 'Cactus', en: 'Cactus', radio: 15, vuelo: 18, ritmo: 16,        // el de AGENTS.md
    quieto(c, o) {
      const crece = tope((o.h - 78) / 26); c.lineCap = c.lineJoin = 'round';
      const brazo = (s, y, k, w) => { const e = tope(crece * 1.3 - (s > 0 ? .3 : 0)); if (e <= 0) return; c.beginPath(); c.moveTo(12 * s, y); c.lineTo(12 * s + 8 * s * e, y); if (e > .3) c.quadraticCurveTo(28 * s, y, 28 * s, y - 8 * e); if (e > .5) c.lineTo(28 * s, y - 8 - 16 * (e - .5) * 2); traza(c, k, w); };
      brazo(-1, 62, '#2c7a4b', 11); brazo(1, 84, '#1f5c38', 11);
      caja(c, -15, 0, 30, o.h, [15, 15, 0, 0]); pinta(c, lin(c, -15, 0, 15, 0, '#2c7a4b', [.35, '#4fae72'], [1, '#1f5c38']));
      for (const x of [-8, 0, 8]) { c.beginPath(); c.moveTo(x, 9); c.lineTo(x, o.h); traza(c, 'rgba(31,92,56,.6)', 1); for (let y = 14; y < o.h - 3; y += 11) { poli(c, [[x - 2.5, y - 1.6], [x, y], [x + 2.5, y - 1.6]], false); traza(c, '#f4efd8', .9); } }
    },
    vivo(c, o) {
      const r = 4 + 12 * o.l; c.save(); c.translate(0, -2 - 5 * o.l); c.rotate(.05 * sin(o.t * 1.9) + (1 - o.l) * -.9);
      for (let i = 0; i < 8; i++) { c.save(); c.rotate(i * TAU / 8); c.beginPath(); c.ellipse(0, -r * .7, r * .36, r * .7, 0, 0, TAU); pinta(c, i % 2 ? '#ff86b6' : '#ff5f9e'); c.restore(); } c.beginPath(); c.arc(0, 0, r * .36, 0, TAU); pinta(c, '#ffd24a'); c.restore();
    }
  });
  const papel = document.createElement('canvas');
  class Figura {
    constructor(v) { this.v = v; this.q = document.createElement('canvas'); this.fu = document.createElement('canvas'); this.pi = new Pintor(this.q, this.fu); }
    /** De pie en (x, y). l: luz; t: segundos; vence: cuánto se tumba la llama; sombra: cuánto se pierde la cera en lo oscuro. Devuelve la altura de la mecha. */
    pon(x, y, k, alto, { l = 1, t = 0, d = true, txt = '', humo = -1, vence = 0, sombra = 0, alfa = 1, apoya = 1 } = {}) {
      const v = this.v, z = v.id == 'bits' ? k / 2 : 1; k /= z; alto = Pintor.alto(v, max(2, alto)); const w = 2 * ceil(112 * k), pie = ceil(14 * k), h = ceil((alto + v.alza + 150) * k) + pie; if (this.q.width != w || this.q.height != h) { this.q.width = w; this.q.height = h; this.pi.clave = ''; }
      const o = { x: w / 2, suelo: h - pie, k, alto, l: tope(l), t, d, txt, humo, prisa: true }, cima = y - (alto + v.alza) * k * z; let f = this.q;
      this.pi.quieto(v, o); if (sombra > 0) { if (papel.width < w) papel.width = w; if (papel.height < h) papel.height = h; const g = papel.getContext('2d'); g.globalCompositeOperation = 'copy'; g.drawImage(this.q, 0, 0); g.globalCompositeOperation = 'source-atop'; g.fillStyle = `rgba(8,6,12,${sombra})`; g.fillRect(0, 0, w, h); g.globalCompositeOperation = 'source-over'; f = papel; }
      const [fx, fy] = this.pi.mueve(v, { ...o, l: max(0, l), t: v.ritmo > 60 ? floor(t * 1000 / v.ritmo) * v.ritmo / 1000 : t });
      c.save(); c.globalAlpha = alfa; c.translate(x, y); c.scale(z, apoya * z); c.drawImage(f, 0, 0, w, h, -w / 2, pie - h, w, h);
      c.translate(0, -(alto + v.alza) * k); c.transform(1, 0, vence, 1, 0, 0); if (sombra > 0 && l < .05) c.globalAlpha = alfa * (1 - sombra); c.drawImage(this.fu, fx - w / 2, fy - (h - pie - (alto + v.alza) * k)); c.restore(); return cima;
    }
  }
  const clasica = new Figura(cual('clasica')), delgada = new Figura(fina), D = Escritorio(en), muestrario = CASA.map(id => new Figura(cual(id))), pincho = new Figura(cactus);
  const puntero = (que, x, y, e, a = 0, t = 0, alfa = 1) => { if (alfa <= 0) return; c.save(); c.globalAlpha = alfa; c.translate(x, y); c.scale(e, e); if (que == 'mano') NORMALES.mano(c); else if (que == 'mechero') CURSORES[0].pon(c, 'encender', a, t); else if (que == 'campana') APAGAR[0].pon(c, a, 0); else NORMALES.flecha(c); c.restore(); };

  /** La cápsula con el tiempo, a la izquierda de la mecha, como en la app. */
  const capsula = (fuerte, suave, derecha, y, e, alfa) => {
    if (alfa <= 0) return; letra(17 * e, 600); const a = c.measureText(fuerte).width; letra(14 * e, 400); const b = suave ? c.measureText(suave).width + 8 * e : 0, w = a + b + 34 * e, h = 38 * e, x = derecha - w;
    c.save(); c.globalAlpha = alfa; c.shadowColor = 'rgba(0,0,0,.4)'; c.shadowBlur = 14 * e; c.shadowOffsetY = 3 * e; caja(c, x, y, w, h, h / 2); pinta(c, '#2b2a2f'); c.shadowColor = 'transparent'; caja(c, x + .5, y + .5, w - 1, h - 1, h / 2); traza(c, 'rgba(255,255,255,.16)', 1);
    letra(17 * e, 600); c.fillStyle = '#f5f5f7'; c.fillText(fuerte, x + 17 * e, y + h / 2 + 6 * e); letra(14 * e, 400); c.fillStyle = '#a1a1a6'; if (suave) c.fillText(suave, x + 17 * e + a + 8 * e, y + h / 2 + 6 * e); c.restore();
  };
  const reloj = m => { m = floor(m) % 1440; const h = floor(m / 60), z = String(m % 60).padStart(2, '0'); return en ? (h % 12 || 12) + ':' + z + (h < 12 ? ' AM' : ' PM') : h + ':' + z; };


  /* ---- 1. Lo que dejas en marcha. Te vas a dormir. Y él también ---- */
  const LINEA = 112, BASE = 188, hueco = (k, S, r = 23) => 2 * r * k + .085 * S, anchoL = S => mide('l').w * S;
  const cama = (z, f) => { D.usa(c); c.setTransform(1.5 * z, 0, 0, 1.5 * z, W * (1 - z), H * (1 - z)); }, llano = () => c.setTransform(1, 0, 0, 1, 0, 0);
  /** Una sombra arriba para que el titular se lea sobre cualquier fondo. */
  const velo = (a, tono = '4,6,18') => { if (a <= 0) return; const g = c.createLinearGradient(0, 0, 0, 420); g.addColorStop(0, `rgba(${tono},${.86 * a})`); g.addColorStop(.5, `rgba(${tono},${.62 * a})`); g.addColorStop(1, `rgba(${tono},0)`); c.fillStyle = g; c.fillRect(0, 0, W, 420); };
  const fecha = m => { const d = 28 + floor(m / 1440); return en ? `12/${d}/2026` : `${d}/12/2026`; };
  // Al principio, sin escritorio: la frase y, debajo, una cosa cada vez. El Windows entero se guarda para cuando hay que enseñarlo
  const AL = 128, AB = 330, FICHA = [355, 288, 570, 268], PASAN = [0, 48, 96, 144];
  const problema = (f, n) => {
    const oscuro = n >= T.duerme, t = oscuro ? '#f3eefb' : TINTA, av = .58 + .045 * p(f, 0, 316), sueno = sua(p(f, 316, 346)); if (oscuro) suelo('#241b3d', '#120d20'); else suelo('#f8f4ec', '#ebe4d7');
    if (oscuro) { cama(1); D.caso(D.OSCURO, 0, ...FICHA, av, f, f < 316, 1); llano(); } else PASAN.forEach((q, i) => {
      const entra_ = i ? muelle(f, q, 3.2, .72) : 1, sale_ = i < 3 ? frena(p(f, PASAN[i + 1], PASAN[i + 1] + 18)) : 0; if (f < q || sale_ >= 1) return; const [x, y, w, h] = FICHA, e = 1 - .07 * sale_; cama(1); c.globalAlpha = 1 - sale_ ** 2; c.translate(x + w / 2, y + h / 2 - 44 * sale_ + 90 * (1 - entra_)); c.scale(e, e); D.caso(D.CLARO, i, -w / 2, -h / 2, w, h, av, f, true, min(1, .4 + entra_)); llano(); c.globalAlpha = 1; });
    if (!oscuro) centrada(C.trabaja, AB, AL, t, { f, viene: -30, paso: .7, va: 182 }); else centrada(C.duerme, AB, AL, t, { f, viene: T.duerme - 4, paso: .7, va: 252 });
    if (f > T.tambien - 6) { const x = sitio(C.el, AL), w = anchoL(AL); partida(C.el, x, AB, AL, w, t, { f, viene: T.tambien - 2, paso: .7, orden: 0 }, { f, viene: T.tambien + 3, paso: .7 }); linea('l', x - w / 2, AB, AL, t, { f, viene: T.tambien }); }
    if (sueno) { c.fillStyle = `rgba(2,2,8,${.72 * sueno})`; c.fillRect(0, 0, W, H); }
  };

  /* ---- 2. A oscuras se lee el nombre, y la l es una letra. Se enciende, y es la vela ---- */
  const TS = 208, TK = 1.56, TB = 590, ALTO0 = 95.5, viva = f => f < T.vela ? 0 : max(0, muelle(f, T.vela, 2.1, .5)), APAGADO = '#4d455c';
  const titulo = (f, n) => {
    const l = viva(f), v = tope(l), h = hueco(TK, TS, 10), x = sitio(C.titulo, TS), cima = TB - (ALTO0 + 3.2) * TK, fy = cima - 30 * TK, late = pulso(f), abre = frena(p(f, T.vela, T.vela + 44));
    c.fillStyle = '#050408'; c.fillRect(0, 0, W, H); if (v > 0) { c.globalAlpha = sua(p(f, T.vela, T.vela + 40)); suelo('#2a1a30', '#110c1a'); c.globalAlpha = 1; } brillo(x, fy, (300 + 800 * abre) * late, v * late);
    const viaje = sua(p(f, T.negro + 8, T.negro + 46)), w0 = anchoL(AL), lx = mezcla(sitio(C.el, AL), x, viaje), ly = mezcla(AB, TB, viaje), lS = mezcla(AL, TS, viaje), chispa = f >= T.chispa && f < T.chispa + 7 ? 1 - (f - T.chispa) / 7 : 0, fuego = p(f, T.mechero, T.mechero + 5) * (1 - p(f, T.vela + 14, T.vela + 20)), cerca = max(chispa * .5, fuego), cera = sua(p(f, T.vela, T.vela + 12));
    if (cerca > 0) brillo(x + 8, cima - 14 * TK, 380 * late, cerca * .75);
    const luz = v > 0 ? alumbrada(x, fy, 80 + 1800 * abre) : 0; partida(C.titulo, x, TB, TS, h, cerca > 0 ? (g => { g.addColorStop(0, '#c99a6c'); g.addColorStop(1, APAGADO); return g; })(c.createRadialGradient(x, cima, 0, x, cima, 60 + 420 * cerca)) : APAGADO, { f, viene: T.negro + 44, paso: .9, alfa: 1 - v * .999, va: v >= 1 ? 0 : 1e9 }); if (luz) partida(C.titulo, x, TB, TS, h, luz);
    if (cera < 1) linea('l', lx - anchoL(lS) / 2, ly, lS, color('#f3eefb', cerca > 0 ? '#b58a64' : APAGADO, p(f, T.negro, T.negro + 26)), { alfa: 1 - cera });
    if (v > 0) { centrada(C.glosa, 716, 46, '#d3a783', { f, viene: T.vela + 34, paso: .35, peso: 400 }); delgada.pon(x, TB, TK, ALTO0, { l, t: f / 60 + 3, alfa: cera }); }
    const llega = frena(p(f, 400, 440)), va = entra(p(f, T.vela + 18, T.vela + 40)); if (f > 400 && f < T.vela + 42) puntero('mechero', mezcla(x + 460, x + 2, llega) + 420 * va, mezcla(960, cima - 9 * TK, llega) + 330 * va, 2.7, fuego, f / 12, p(f, 400, 412) * (f < T.mechero ? .85 : 1));
    if (chispa > 0) { const r = azar(floor(f - T.chispa) + 11); c.lineCap = 'round'; for (let i = 0; i < 9; i++) { const g = -PI * (.1 + .8 * r()), d = 10 + 30 * r(), e = d + 8 + 14 * r() * chispa; c.beginPath(); c.moveTo(x + 10 + d * cos(g), cima - 6 * TK + d * sin(g)); c.lineTo(x + 10 + e * cos(g), cima - 6 * TK + e * sin(g)); traza(c, `rgba(255,${200 + 40 * r() | 0},130,${chispa})`, 3); } }
  };

  /* ---- 3. Un clic en el icono, sale la vela, se estira y se enciende. 4. Pasa la noche ---- */
  const CORTA_ = altoDe(60), LARGA = altoDe(480), DESPUES = [[52, 214, 492, 262], [566, 198, 398, 174], [566, 386, 398, 162], [84, 490, 470, 142]];
  const tira = f => CORTA_ + (LARGA - CORTA_) * sua(p(f, T.coge, T.suelta - 14)) + 5 * sin(PI * p(f, T.suelta - 34, T.suelta + 4));
  const capa = document.createElement('canvas'); capa.width = W; capa.height = H; const otroDia = capa.getContext('2d', { willReadFrequently: true });
  /** Un trozo de palabra que sale de detrás de la barra a la vez que se tira de la vela: cuanto más lejos de ella, más tarde. */
  const saca = (s, x, y, S, tinta, f, alReves) => { const m = mide(s); letra(S, 600); c.fillStyle = tinta; [...s].forEach((q, i) => { const lejos = alReves ? s.length - 1 - i : i, a = sua(p(f - 3 - lejos * 3.2, T.coge, T.suelta - 26)); if (a > 0) c.fillText(q, x + m.x[i] * S, y + (1 - a) * S * .95); }); };
  const mundo = (f, o) => {
    const claro = !o.oscuro, foco = sua(p(f, 656, 716)) * (1 - sua(p(f, T.recoge, T.recoge + 44))), z = 1 + .32 * foco, t = p(f, T.corre, T.fin), late = pulso(f), acaba = p(f, T.fin, T.fin + 9), queda = 480 * (1 - t), av = .64 + .36 * t;
    const X = u => W * (1 - z) + 1.5 * z * u, Y = u => H * (1 - z) + 1.5 * z * u, k = 1.5 * z, x = X(D.VELA), y = Y(D.SUELO), alto = f < T.corre ? tira(f) : altoDe(queda), l = max(0, muelle(f, T.suelta, 2.1, .5)) * (1 - acaba), sube = f < T.clic + 2 ? 0 : muelle(f, T.clic + 2, 1.9, .72), hundida = (1 - sube) * (alto + 70) * k, cima = y - (alto + 3.2) * k + hundida;
    const abre = [0, 1, 2, 3].map(i => muelle(f, T.recoge + 22 + i * 8, 3, .7)), tit = p(f, T.corre - 40, T.corre - 20) * (1 - p(f, T.fin + 44, T.fin + 58));
    cama(z); D.fondo(o); llano(); if (foco > 0) { c.fillStyle = `rgba(4,6,20,${.5 * foco})`; c.fillRect(0, 0, W, H); } if (abre[0] > 0) { cama(z); D.casos(o, av, f, t < 1, DESPUES, abre); llano(); }
    velo(tit * (claro ? .92 : 1), claro ? '232,242,255' : undefined); centrada(C.arde, BASE, LINEA, claro ? '#0b1a3a' : '#ffffff', { f, viene: T.corre - 34, paso: .6, va: T.fin + 44 });
    brillo(x, cima - 30 * k, 520 * z * late, tope(l) * late * (claro ? .35 : .95));
    // lo que sale de detrás de la barra: la vela y, con ella, la palabra de la que es la l
    c.save(); c.beginPath(); c.rect(0, 0, W, y + 1); c.clip(); const S = 376 * z, h = hueco(k, S), cae = entra(p(f, T.recoge, T.recoge + 20)), dicho = tope(l), [a, b] = C.estira;
    if (f > T.coge && cae < 1) { c.translate(0, S * cae); const xa = x - h / 2 - mide(a).w * S, xb = x + h / 2; for (const [tinta, alfa] of [['#f4f3f6', dicho < 1 ? 1 : 0], [dicho > 0 && alumbrada(x, cima - 30 * k, 400 + 1500 * dicho), dicho]]) if (alfa > 0) { c.globalAlpha = alfa; saca(a, xa, y, S, tinta, f, true); saca(b, xb, y, S, tinta, f, false); } c.globalAlpha = 1; c.translate(0, -S * cae); }
    if (sube > 0) clasica.pon(x, y + hundida, k, alto, { l, t: f / 60 + 3, humo: f > T.fin + 3 ? (f - T.fin - 3) / 60 : -1, d: !claro }); c.restore();
    const m = f < T.corre ? minutosDe(alto) : queda, hay = p(f, T.clic + 20, T.clic + 30) * (1 - p(f, T.suelta + 70, T.suelta + 82)); capsula(duracion(m), reloj(23 * 60 + 12 + m), x - 39 * k, cima - (en ? 40 : 17) * k, k, hay);
    cama(z); D.tareas(o, { hora: reloj(23 * 60 + 12 + 480 * t), fecha: fecha(23 * 60 + 12 + 480 * t), nivel: f < T.suelta || acaba >= 1 ? -1 : queda / 480, toque: f < T.clic - 8 || f > T.clic + 40 ? 0 : f >= T.clic && f < T.clic + 7 ? 2 : 1, abiertas: f > T.recoge + 22 ? ['terminal', 'tienda', 'fotos', 'explorador'] : [] }); D.aviso(o, frena(p(f, T.fin + 10, T.fin + 28)), ...C.aviso); llano();
    // el ratón: va al icono, pulsa, sube a la vela y tira de ella
    const ida = sua(p(f, 648, T.clic - 8)), alza = sua(p(f, T.clic + 22, T.coge - 6)), fuera = sua(p(f, T.suelta + 22, T.suelta + 62)), px = mezcla(mezcla(980, X(D.VELA + 3), ida), x + 5, alza) - 520 * fuera, py = mezcla(mezcla(520, Y(D.SUELO + 25), ida), cima + 30 * k, alza) - 250 * fuera; if (fuera < 1) puntero(alza > .72 && fuera < .06 ? 'mano' : 'flecha', px, py, (alza > .72 ? 2 : 2.1) * z - .14 * p(f, T.clic - 3, T.clic) * (1 - p(f, T.clic + 6, T.clic + 12)), 0, 0, 1 - p(fuera, .8, 1));
  };
  /** Amanece de izquierda a derecha: el mismo escritorio, con el tema claro, detrás de un borde de luz. */
  const noche = (f, n) => {
    const sol = p(p(f, T.corre, T.fin), .60, .86); if (sol >= 1) return mundo(f, D.CLARO); mundo(f, D.OSCURO); if (sol <= 0) return;
    const borde = mezcla(-260, W + 60, sol), ancho = 240; c = otroDia; c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; c.globalCompositeOperation = 'source-over'; mundo(f, D.CLARO);
    const g = c.createLinearGradient(borde, 0, borde + ancho, 50); g.addColorStop(0, '#000'); g.addColorStop(1, 'rgba(0,0,0,0)'); c.globalCompositeOperation = 'destination-in'; c.fillStyle = g; c.fillRect(0, 0, W, H); c.globalCompositeOperation = 'source-over'; c = principal; D.usa(c); c.drawImage(capa, 0, 0); brillo(borde + ancho * .4, 420, 620, .30 * sin(PI * sol), '255,214,150');
  };

  /* ---- 5. Veinticuatro velas para la misma letra ---- */
  const SALTOS = CASA.map((_, i) => T.cambia + floor(i / 6) * 64 + [0, 11, 21, 32, 43, 53][i % 6]), FAMILIAS = [['#5b2440', '#3a1430'], ['#1f5054', '#0f3038'], ['#f3e6cd', '#e6d2ae'], ['#201a3c', '#0f0b20']], CS = 344, CK = 1.48, CB = 772;
  const cualToca = n => { let i = 0; while (i < 23 && SALTOS[i + 1] <= n) i++; return i; };
  const anchoDe = i => { const v = muestrario[i].v; return max(2 * max(v.radio + (v.lejos || 0) * .7, v.base), 34) * CK + .1 * CS; };
  const cambia = (f, n) => {
    const i = cualToca(n), fam = floor(i / 6), v = muestrario[i].v, claro = fam == 2; suelo(...FAMILIAS[fam]); const g = frena(p(f, SALTOS[i], SALTOS[i] + 9)), h = mezcla(i ? anchoDe(i - 1) : anchoDe(0), anchoDe(i), g), x = sitio(C.cambia, CS), tinta = claro ? TINTA : '#fff6e6', alto = 172 - v.alza;
    const y = CB - (172) * CK; if (!claro) brillo(x, y - (v.mecha ? 2 : 34) * CK, 560 * pulso(f), v.luce * .85 * pulso(f)); partida(C.cambia, x, CB, CS, h, tinta, { f, viene: T.cambia - 6, paso: .8 });
    muestrario[i].pon(x, CB, CK, alto, { t: f / 60 + i, d: !claro, txt: '3 h 40 min', apoya: 1 - .10 * (1 - muelle(f, SALTOS[i], 5, .4)) });
  };

  /* ---- 6. Todas a la vez ---- */
  const ALTOS = [92, 150, 118, 74, 176, 132, 104, 88, 96, 62, 82, 96, 134, 70, 112, 158, 90, 140, 116, 168, 84, 104, 150, 98], PRENDE = CASA.map((_, i) => T.balda + 20 + (i % 12) * 4 + floor(i / 12) * 2);
  const balda = (f, n) => {
    suelo('#33203f', '#150e20'); const x0 = sitio(C.cambia, CS); for (const y of [512, 966]) { const a = sua(p(f, T.balda + 6, T.balda + 24)); c.fillStyle = `rgba(8,4,14,${.55 * a})`; c.fillRect(W / 2 - W / 2 * a, y, W * a, 9); c.fillStyle = `rgba(255,220,180,${.10 * a})`; c.fillRect(W / 2 - W / 2 * a, y, W * a, 1.5); }
    partida(C.cambia, x0, CB, CS, anchoDe(23), '#fff6e6', { f, va: T.balda - 2, paso: .5 }); const lugar = i => { const j = i % 12, r = floor(i / 12), v = muestrario[i].v, e = frena(p(f, T.balda + abs(j - 5.5) * .7, T.balda + 20 + abs(j - 5.5) * .7)); return { x: mezcla(x0, W / 2 + (j - 5.5) * 149, e), y: mezcla(CB, r ? 966 : 512, e), k: mezcla(CK, 1.24, e), alto: mezcla(172 - v.alza, max(40, ALTOS[i] - v.alza * .35), e), l: max(0, i == 23 ? 1 : muelle(f, PRENDE[i], 2.4, .5)), e }; };
    const L = CASA.map((_, i) => lugar(i)); L.forEach(({ x, y, k, alto, l }, i) => { const v = muestrario[i].v; brillo(x, y - (alto + v.alza + (v.mecha ? 2 : 34)) * k, 250 * pulso(f + i * 17), .55 * tope(l) * v.luce); }); L.forEach((o, i) => { if (o.e > 0 || i == 23) muestrario[i].pon(o.x, o.y, o.k, o.alto, { l: o.l, t: f / 60 + i * 1.7, txt: '2 h 50 min' }); });
  };

  /* ---- 7. O pide la tuya: lo escrito se convierte en ella ---- */
  const PS = 196, PK = 1.72, PB = 560, RS = 41, AX = W / 2 - 660, AY = 742, teclas = [...C.ruego].map((_, i) => T.pide + 18 + i * 72 / C.ruego.length);
  const pide = (f, n) => {
    suelo('#f8ecd9', '#efdcc0'); const nace = muelle(f, T.brota, 2.2, .55), flor = max(0, muelle(f, T.florece, 2.4, .45)), h = mezcla(48, 136, tope(nace, 0, 1.1)) + .02 * PS, x = sitio(C.pide, PS), alto = 128 * nace;
    partida(C.pide, x, PB, PS, h, TINTA, { f, viene: T.pide - 5, paso: .9 }); const raya = 1 - p(f, T.brota, T.brota + 8), sal = frena(p(f, T.pide, T.pide + 14));
    if (raya > 0) { c.save(); c.globalAlpha = raya * sal; c.setLineDash([11, 9]); c.lineDashOffset = -f * .45; c.lineCap = 'round'; caja(c, x - 16, PB - 144, 32, 143, [8, 8, 2, 2]); traza(c, '#b08a62', 4); gota(c, x, PB - 156, 14, 56, 2); traza(c, '#b08a62', 4); c.restore(); }
    // el recuadro y sus letras
    const abre = frena(p(f, T.pide + 6, T.pide + 24)), cierra = entra(p(f, T.envia + 6, T.envia + 22)), m = mide(C.ruego, 400, false), pulsa = sin(PI * p(f, T.envia - 6, T.envia + 4));
    if (cierra < 1 && abre > 0) {
      c.save(); c.globalAlpha = min(1, abre * 1.5) * (1 - cierra); c.translate(0, 50 * (1 - abre)); c.shadowColor = 'rgba(120,80,40,.20)'; c.shadowBlur = 50; c.shadowOffsetY = 18; caja(c, AX, AY, 1320, 112, 56); pinta(c, '#fffdf9'); c.shadowColor = 'transparent';
      c.translate(AX + 1264, AY + 56); c.scale(1 - .14 * pulsa, 1 - .14 * pulsa); c.beginPath(); c.arc(0, 0, 36, 0, TAU); pinta(c, f > teclas.at(-1) ? '#ff8d1c' : '#d9c9b4'); c.lineCap = c.lineJoin = 'round'; c.beginPath(); c.moveTo(0, 14); c.lineTo(0, -14); c.moveTo(-12, -3); c.lineTo(0, -15); c.lineTo(12, -3); traza(c, '#fff', 5.5); c.restore();
    }
    letra(RS, 400); let ult = AX + 52; [...C.ruego].forEach((s, i) => { if (f < teclas[i]) return; const X = AX + 52 + m.x[i] * RS, Y = AY + 70, w = T.envia + i * .22, e = sua(p(f, w, w + 20)); ult = X + (m.x[i + 1] ?? m.w) * RS - m.x[i] * RS; if (e >= 1) return; const g = e * e; c.globalAlpha = 1 - p(e, .75, 1); c.fillStyle = color(TINTA, '#2c7a4b', e); const mx = (X + x) / 2 + (X - x) * .18, my = AY - 40, u = 1 - g; c.fillText(s, u * u * X + 2 * u * g * mx + g * g * x, u * u * Y + 2 * u * g * my + g * g * (PB - 70)); }); c.globalAlpha = 1;
    if (f < T.envia && f > T.pide + 14 && (f % 32 < 20 || f < teclas.at(-1))) { c.fillStyle = '#ff8d1c'; c.fillRect(ult + 3, AY + 34, 3.5, 46); }
    if (nace > 0) { pincho.pon(x, PB, PK, max(4, alto), { l: flor, t: f / 60, d: false }); const s = p(f, T.florece, T.florece + 34); if (s > 0 && s < 1) { const r = azar(4), cy = PB - (alto + 5) * PK; for (let i = 0; i < 14; i++) { const g = TAU * i / 14 + r() * .3, d = (40 + 90 * r()) * frena(s); c.beginPath(); c.ellipse(x + d * cos(g), cy + d * sin(g) + 50 * s * s, 6 * (1 - s) + 1, 4 * (1 - s) + 1, g, 0, TAU); pinta(c, i % 3 ? '#ff86b6' : '#ffd24a'); } } }
  };

  /* ---- 8. En vela ---- */
  const FS = 308, FK = 2.31, FB = 570, NOMBRE = ['En ve', 'a'];
  const final = (f, n) => {
    const l = f < T.apaga ? 1 : max(0, 1 - (f - T.apaga) / 6), x = sitio(NOMBRE, FS), cima = FB - (ALTO0 + 3.2) * FK, late = pulso(f), h = hueco(FK, FS, 10), abre = frena(p(f, T.final - 4, T.final + 26)), baja = p(f, T.apaga, T.apaga + 14);
    c.fillStyle = '#0a0711'; c.fillRect(0, 0, W, H); c.globalAlpha = l * .9 + .1; suelo('#2a1a30', '#110c1a'); c.globalAlpha = 1; brillo(x, cima - 30 * FK, 1050 * late * (.6 + .4 * abre), l * late);
    partida(NOMBRE, x, FB, FS, h, '#5d5268'); c.globalAlpha = 1; if (l > 0) { const t = alumbrada(x, cima - 30 * FK, 300 + 1300 * abre); partida(NOMBRE, x, FB, FS, h, t, { alfa: l }); }
    centrada(C.gratis, 736, 54, color('#ffeccb', '#a99db6', baja), { f, viene: T.final + 14, paso: .3, peso: 500 }); centrada('github.com/spgallego/en-vela', 816, 44, color('#ffb763', '#d8cde4', baja), { f, viene: T.final + 24, paso: .3, peso: 500 });
    delgada.pon(x, FB, FK, ALTO0, { l, t: f / 60 + 3, humo: f > T.apaga + 2 ? (f - T.apaga - 2) / 60 : -1, sombra: .72 * baja }); if (f > T.apaga + 2) { const s = (f - T.apaga - 2) / 60; c.save(); c.translate(x, cima); c.scale(FK, FK); humo(c, { humo: s * 1.5, d: true }); c.restore(); }
    const v = frena(p(f, T.apaga - 56, T.apaga - 22)), tapa = p(f, T.apaga - 9, T.apaga - 1) * (1 - sua(p(f, T.apaga + 14, T.apaga + 26))), va = entra(p(f, T.apaga + 22, T.apaga + 50)); if (v > 0 && va < 1) puntero('campana', mezcla(x + 620, x + 1, v) + 500 * va, mezcla(200, cima - 13 * FK - 14 * FK * (1 - tapa), v) - 260 * va, 3, tapa);
  };

  /* ---- Aparte: los tres gestos en bucle para el README, uno al lado de otro (--escena gestos) ---- */
  const VUELTA = 288, LADO = 640, MUESTRAS = ['clasica', 'comic', 'botella', 'neon', 'papel', 'cumple', 'plano', 'columna', 'bits', 'vidriera', 'dinamita', 'grabado'].map(id => muestrario[CASA.indexOf(id)]), otra = new Figura(cual('clasica'));
  const gestos = (f, n) => {
    const X = 372, K = 1.75, Y = LADO - 48 * K; c.fillStyle = '#0c0913'; c.fillRect(0, 0, W, H);
    const panel = (i, luz, y, tarea, detras, delante) => {
      const aqui = () => { c.setTransform(1, 0, 0, 1, i * LADO, 0); }, alli = () => { c.setTransform(K, 0, 0, K, i * LADO + X - K * D.VELA, LADO - K * D.ALTO); }; c.save(); aqui(); c.beginPath(); c.rect(0, 0, LADO, LADO); c.clip(); D.usa(c); alli(); D.fondo(D.OSCURO); aqui(); c.fillStyle = 'rgba(4,6,20,.42)'; c.fillRect(0, 0, LADO, LADO); brillo(X, y - 30 * K, 430, luz);
      c.save(); c.beginPath(); c.rect(0, 0, LADO, Y + 1); c.clip(); detras(); c.restore(); alli(); D.tareas(D.OSCURO, { hora: '', fecha: '', idioma: false, ...tarea }); aqui(); delante(); c.restore();
    }, late = pulso(f);
    { // clic, sale, se estira, prende; clic fuera, y se esconde encendida
      const a = sua(p(f, 90, 168)), alto = mezcla(altoDe(60), altoDe(480), a), hund = (1 - (f < 38 ? 0 : muelle(f, 38, 1.9, .72)) + entra(p(f, 250, 270))) * (alto + 80) * K, cima = Y - (alto + 3.2) * K + hund, l = max(0, muelle(f, 178, 2.1, .5)), m = minutosDe(alto), ida = sua(p(f, 0, 30)), alza = sua(p(f, 54, 84)), va = sua(p(f, 204, 236)), px = mezcla(mezcla(190, X + 5, ida), X + 6, alza) - 210 * va, py = mezcla(mezcla(330, Y + 46, ida), cima + 28 * K, alza) - 60 * va, clic = max(sin(PI * p(f, 33, 41)), sin(PI * p(f, 242, 250)));
      panel(0, tope(l) * late * (1 - entra(p(f, 250, 270))), cima, { nivel: f < 178 ? -1 : .85, toque: f > 26 && f < 62 ? f > 33 && f < 41 ? 2 : 1 : 0 }, () => { if (f > 38) clasica.pon(X, Y + hund, K, alto, { l, t: f / 60 + 3 }); }, () => { capsula(duracion(m), reloj(23 * 60 + 12 + m), X - 39 * K, cima - 17 * K, K, p(f, 58, 68) * (1 - p(f, 222, 234))); puntero(f > 74 && f < 206 ? 'mano' : 'flecha', px, py, (f > 74 && f < 206 ? 2.3 : 2.4) - .25 * clic); });
    }
    { // el mechero y el apagavelas
      const ALTO = altoDe(120), cima = Y - (ALTO + 3.2) * K, l = f < 56 ? 0 : f >= 203 ? max(0, 1 - (f - 203) / 6) : max(0, muelle(f, 56, 2.1, .5)), v = frena(p(f, 4, 36)), va = entra(p(f, 76, 102)), w = frena(p(f, 150, 184)), wa = entra(p(f, 222, 250)), tapa = p(f, 194, 202) * (1 - sua(p(f, 214, 226)));
      panel(1, tope(l) * late, cima, { nivel: f < 56 || f > 203 ? -1 : .7 }, () => otra.pon(X, Y, K, ALTO, { l, t: f / 60 + 3, humo: f > 205 ? (f - 205) / 60 * 1.4 : -1 }), () => { if (f < 102) puntero('mechero', X + 2 + 330 * (1 - v) + 330 * va, cima - 10 * K + 200 * (1 - v) + 190 * va, 2.5, p(f, 44, 48) * (1 - p(f, 70, 75)), f / 12); if (f > 150 && f < 250) puntero('campana', X + 1 + 340 * (1 - w) + 340 * wa, cima - 13 * K - 14 * K * (1 - tapa) - 170 * (1 - w) - 170 * wa, 2.5, tapa); });
    }
    const i = floor(n / 24) % MUESTRAS.length, o = MUESTRAS[i], h = 156; panel(2, late * o.v.luce, Y - (h - (o.v.mecha ? 28 : 0)) * K, { nivel: .8 }, () => o.pon(X, Y, K, h - o.v.alza, { t: f / 60 + i, txt: '3 h', apoya: 1 - .10 * (1 - muelle(f, i * 24, 5, .4)) }), () => { });
  };

  const ESCENAS = [[0, problema], [T.negro, titulo], [T.flujo, noche], [T.cambia, cambia], [T.balda, balda], [T.pide, pide], [T.final, final]];
  const draw = (f, n = floor(f)) => { c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; c.globalCompositeOperation = 'source-over'; c.textAlign = 'left'; let i = 0; while (i + 1 < ESCENAS.length && ESCENAS[i + 1][0] <= n) i++; ESCENAS[i][1](f, n); };

  /* Lo que suena, para sonido.py */
  const golpes = []; { let antes = minutosDe(tira(T.coge)); for (let f = T.coge; f <= T.suelta; f++) { const m = minutosDe(tira(f)); if (m > antes) golpes.push({ f, que: 'muesca', v: PARADAS.indexOf(m) - PARADAS.indexOf(60) }); antes = max(antes, m); } }
  SALTOS.forEach((f, i) => golpes.push({ f, que: 'salto', v: i })); PRENDE.forEach((f, i) => golpes.push({ f, que: 'prende', v: i })); teclas.forEach((f, i) => golpes.push({ f: round(f), que: 'tecla', v: C.ruego[i] == ' ' ? 1 : 0 })); for (const [k, f] of Object.entries(T)) golpes.push({ f, que: k, v: 0 });
  golpes.sort((a, b) => a.f - b.f);
  const movido = [[46, 62], [94, 110], [142, 158], [402, 436], [500, 522], [650, 720], [724, 768], [T.recoge, T.recoge + 60], [T.suelta + 24, T.suelta + 60], [1658, 1692], [1892, 1922], [2184, 2220], [2262, 2292]];
  const ready = Promise.all([new Promise(s => conFotos(VELAS, s)), D.listo]); if (q.get('escena') == 'gestos') return { canvas: lienzo, fps: FPS, frames: VUELTA, cuts: MUESTRAS.slice(1).map((_, i) => 24 * i + 24), ready, golpes: [], draw: (f, n = floor(f)) => { c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; gestos(f, n); } };
  return { canvas: lienzo, fps: FPS, frames: T.total, cuts: [T.duerme, T.negro, T.flujo, T.cambia, ...SALTOS.slice(1), T.pide, T.final], ready, draw, golpes, muestras: n => movido.some(([a, b]) => n >= a && n < b) ? 4 : 1, T };
})();

/* En un navegador normal: barra espaciadora para verla, flechas para ir de una en una */
if (new URLSearchParams(location.search).get('cinetic') != 'render') cinetic.ready.then(() => {
  const barra = document.getElementById('barra'), num = document.getElementById('n'); let f = 0, va = 0; barra.max = cinetic.frames - 1;
  const pon = n => { f = tope(n, 0, cinetic.frames - 1); cinetic.draw(f, Math.floor(f)); barra.value = f; num.textContent = Math.floor(f); };
  const sigue = t0 => { const f0 = f, paso = t => { if (!va) return; pon(f0 + (t - t0) * .06); if (f < cinetic.frames - 1) requestAnimationFrame(paso); else va = 0; }; requestAnimationFrame(paso); };
  barra.oninput = () => { va = 0; pon(+barra.value); }; addEventListener('keydown', e => { if (e.key == ' ') { e.preventDefault(); va = !va; if (va) sigue(performance.now()); } if (e.key == 'ArrowRight') pon(f + (e.shiftKey ? 32 : 1)); if (e.key == 'ArrowLeft') pon(f - (e.shiftKey ? 32 : 1)); }); pon(0);
});
