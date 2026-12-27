# El vídeo

38 segundos a 1080p y 60 fotogramas por segundo, sin nada grabado: la imagen sale de `pelicula.js` y el sonido, de `sonido.py`.

La idea: la «l» de *vela*, *estírala* y *cámbiala* es la vela. No sale del plano; cambian las palabras a su alrededor. Las velas,
los punteros, los tiempos y los avisos son los de la app, con su mismo código (`mac/web` y `taller/estilos`). El Windows es
`escritorio.js`: está dibujado con sus medidas de verdad, y las cuatro ventanas (el agente, el juego, el vídeo y la copia) son inventadas.

Para verlo y pasearse por él, sirve la carpeta del proyecto (`python -m http.server`) y abre `/taller/video/`. Espacio, para y
sigue; las flechas, de una en una.

## Hacerlo otra vez

Hacen falta Node 22, Chrome, ffmpeg y Python con numpy y scipy. Con `--idioma en`, la versión en inglés.

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File windows.ps1
node exportar.mjs --golpes golpes.json
node exportar.mjs --video cruda.mkv
python sonido.py golpes.json mezcla.wav
python montar.py C:\ruta\a\cinetic cruda.mkv mezcla.wav en-vela.mp4
```

- `windows.ps1` saca de tu Windows 11 el fondo y los iconos que se ven. Son de Microsoft: por eso no están aquí.
- `exportar.mjs` reparte los fotogramas entre varios Chrome: unos dos minutos. Para probar, `--foto 440,720 --a carpeta`.
- `golpes.json` dice en qué fotograma pasa cada cosa. Si cambias un tiempo en `pelicula.js`, el sonido lo sigue.
- `--escena gestos` saca los tres bucles del README, uno al lado de otro.
- `carteles.py` hace los carteles del README. Son SVG que se ven en el idioma del navegador de cada uno.

## Créditos

Dirigido con [Cinetic Studio](https://github.com/Leonxlnx/cinetic) (MIT), que además mide y ajusta la mezcla en `montar.py`. La
música y los ruidos son síntesis propia, con la misma licencia que el resto. La letra es Segoe UI Variable, y los símbolos, Segoe Fluent Icons:
las de Windows 11.
