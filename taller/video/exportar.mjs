/* Saca la película fotograma a fotograma, repartida entre varios Chrome. Sin dependencias: Node 22 o posterior, Chrome y ffmpeg.

     node exportar.mjs --foto 400,520 --a carpeta            fotos sueltas
     node exportar.mjs --video cruda.mkv [--tramo 0,512]     vídeo mudo, sin pérdida
     node exportar.mjs --golpes golpes.json                  los fotogramas que suenan, para sonido.py

   Además: --idioma en, --escena clip, --ancho 960, --muestras 1, --obreros 8 */
import { createServer } from 'node:http';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { readFile, mkdir, mkdtemp, rm, writeFile } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve, extname, dirname, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const arg = (n, si) => { const i = process.argv.indexOf('--' + n); return i < 0 ? si : process.argv[i + 1]; };
const RAIZ = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const CHROME = process.env.CHROME || ['C:/Program Files/Google/Chrome/Application/chrome.exe', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/usr/bin/google-chrome'].find(existsSync);
const TIPOS = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.png': 'image/png', '.jpg': 'image/jpeg', '.ico': 'image/x-icon' };
const TROZO = 48, muestras = arg('muestras'), ancho = arg('ancho');

/* Sirve la carpeta del proyecto y recibe los fotogramas, en bruto */
const llegan = new Map();
const servidor = createServer(async (q, r) => {
  const u = new URL(q.url, 'http://x');
  if (q.method == 'POST') { const b = []; for await (const t of q) b.push(t); const f = llegan.get(u.searchParams.get('id')); llegan.delete(u.searchParams.get('id')); r.end(); return f?.(Buffer.concat(b)); }
  const f = resolve(RAIZ, '.' + decodeURIComponent(u.pathname));
  if (!f.startsWith(RAIZ + sep)) return r.writeHead(403).end();
  try { const d = await readFile(f); r.writeHead(200, { 'content-type': TIPOS[extname(f)] || 'application/octet-stream' }).end(d); } catch { r.writeHead(404).end(); }
}).listen(0, '127.0.0.1');
await once(servidor, 'listening');
const pagina = `http://127.0.0.1:${servidor.address().port}/taller/video/index.html?cinetic=render&idioma=${arg('idioma', 'es')}&escena=${arg('escena', '')}`;

/* Un Chrome sin ventana, por el protocolo de depuración */
const abre = async () => {
  const perfil = await mkdtemp(join(tmpdir(), 'en-vela-video-'));
  const p = spawn(CHROME, ['--headless=new', '--remote-debugging-port=0', '--user-data-dir=' + perfil, '--disable-gpu', '--mute-audio', '--no-first-run', '--disable-extensions', '--disable-background-networking', '--force-color-profile=srgb', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
  const ws = await new Promise((si, no) => { let t = ''; p.stderr.on('data', d => { t += d; const m = t.match(/ws:\/\/\S+/); if (m) si(m[0]); }); p.on('exit', () => no(Error('Chrome no arranca: ' + t))); });
  const puerto = new URL(ws).port, hoja = (await (await fetch(`http://127.0.0.1:${puerto}/json`)).json()).find(x => x.type == 'page');
  const s = new WebSocket(hoja.webSocketDebuggerUrl); await new Promise(si => s.onopen = si);
  let n = 0; const esperan = new Map(); s.onmessage = m => { const d = JSON.parse(m.data); esperan.get(d.id)?.(d); esperan.delete(d.id); };
  const manda = (method, params = {}) => new Promise(si => { esperan.set(++n, si); s.send(JSON.stringify({ id: n, method, params })); });
  const evalua = async e => { const r = await manda('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true }); if (r.error || r.result.exceptionDetails) throw Error(JSON.stringify(r.error || r.result.exceptionDetails.exception?.description || r.result.exceptionDetails)); return r.result.result.value; };
  await manda('Page.navigate', { url: pagina });
  for (let i = 0; !(await evalua('!!window.cinetic').catch(() => false)); i++) { if (i > 600) throw Error('La página no carga'); await new Promise(z => setTimeout(z, 100)); }
  await evalua('cinetic.ready.then(() => 1)');
  return { evalua, cierra: async () => { s.close(); p.kill(); await once(p, 'exit').catch(() => { }); await rm(perfil, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }).catch(() => { }); } };
};

/* Cada fotograma es la media de varias exposiciones, como hace stage.shutter_times de Cinetic */
const SACA = `window.saca = (() => {
  const f = cinetic, W = f.canvas.width, H = f.canvas.height, w = ${ancho || 'W'}, h = Math.round(H * w / W / 2) * 2, o = document.createElement('canvas'); o.width = w; o.height = h;
  const g = o.getContext('2d', { alpha: false, willReadFrequently: true }); g.imageSmoothingQuality = 'high';
  return async (n, id, png) => {
    const m = ${muestras || '(f.muestras ? f.muestras(n) : 1)'}, corte = f.cuts.includes(n);
    for (let j = 0; j < m; j++) { const d = m == 1 ? 0 : .42 * ((j + .5) / m - .5); await f.draw(Math.max(0, n + (corte ? Math.max(0, d) : d)), n); g.globalAlpha = 1 / (j + 1); g.drawImage(f.canvas, 0, 0, w, h); }
    const cuerpo = png ? await new Promise(s => o.toBlob(s, 'image/png')) : g.getImageData(0, 0, w, h).data;
    await fetch('/f?id=' + id, { method: 'POST', body: cuerpo }); return [w, h];
  };
})()`;
const pide = async (b, n, png) => { const id = n + '-' + Math.random(), viene = new Promise(si => llegan.set(id, si)); const [w, h] = await b.evalua(`saca(${n}, '${id}', ${!!png})`); return { w, h, datos: await viene }; };

const primero = await abre(), info = await primero.evalua('({ fps: cinetic.fps, frames: cinetic.frames, golpes: cinetic.golpes })'), todos = [primero];
try {
  if (arg('golpes')) await writeFile(arg('golpes'), JSON.stringify({ fps: info.fps, frames: info.frames, golpes: info.golpes }, null, 1));
  const fotos = arg('foto')?.split(',').map(Number), [a, z] = (arg('tramo') || '0,' + info.frames).split(',').map(Number), video = arg('video');
  const tareas = fotos ? fotos.map(n => [n]) : video ? Array.from({ length: Math.ceil((z - a) / TROZO) }, (_, i) => [a + i * TROZO, Math.min(z, a + (i + 1) * TROZO)]) : [];
  const obreros = Math.min(tareas.length, +arg('obreros', 8)); const mas = await Promise.allSettled(Array.from({ length: Math.max(0, obreros - 1) }, abre)); todos.push(...mas.filter(m => m.value).map(m => m.value)); const mal = mas.find(m => m.reason); if (mal) throw mal.reason; await Promise.all(todos.map(b => b.evalua(SACA + ', 1')));
  const carpeta = resolve(fotos ? arg('a', '.') : video ? video + '.partes' : '.'); if (tareas.length) await mkdir(carpeta, { recursive: true });
  let sig = 0, hechos = 0; const t0 = Date.now();
  await Promise.all(todos.map(async b => {
    for (let i; (i = sig++) < tareas.length;) {
      const [n, fin] = tareas[i];
      if (fotos) { const { datos } = await pide(b, n, true); await writeFile(join(carpeta, String(n).padStart(4, '0') + '.png'), datos); continue; }
      let ff; for (let k = n; k < fin; k++) {
        const { w, h, datos } = await pide(b, k);
        ff ??= spawn('ffmpeg', ['-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgba', '-s', `${w}x${h}`, '-r', String(info.fps), '-i', '-', '-c:v', 'libx264rgb', '-qp', '0', '-preset', 'ultrafast', '-threads', '2', join(carpeta, String(i).padStart(4, '0') + '.mkv')], { stdio: ['pipe', 'inherit', 'inherit'] });
        if (!ff.stdin.write(datos)) await once(ff.stdin, 'drain'); hechos++;
      }
      ff.stdin.end(); const [codigo] = await once(ff, 'close'); if (codigo) throw Error('ffmpeg ha fallado'); console.log(`${hechos}/${z - a} en ${((Date.now() - t0) / 1000).toFixed(0)} s`);
    }
  }));
  if (video) {
    const lista = join(carpeta, 'lista.txt'); await writeFile(lista, tareas.map((_, i) => `file '${String(i).padStart(4, '0')}.mkv'`).join('\n'));
    const ff = spawn('ffmpeg', ['-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', lista, '-c', 'copy', video], { stdio: 'inherit' }); if ((await once(ff, 'close'))[0]) throw Error('ffmpeg no ha podido juntar las partes'); await rm(carpeta, { recursive: true });
  }
} finally { await Promise.all(todos.map(b => b.cierra())); servidor.close(); servidor.closeAllConnections(); }
