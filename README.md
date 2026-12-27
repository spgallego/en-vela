<p align="center"><img src="imagenes/cabecera.svg" width="100%" alt="En vela. Candle lit, PC awake."></p>
<p align="center"><a href="README.es.md"><img src="imagenes/idioma-en.svg" width="100%" alt="Leer esta página en español"></a></p>

<!-- VIDEO -->
<p align="center"><a href="https://spgallego.github.io/en-vela/en.html"><img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/ver-en.jpg" width="100%" alt="Watch the video, 38 seconds with sound"></a></p>
<!-- /VIDEO -->

<img src="imagenes/noche.svg" width="24%" align="right" alt="One night. The candle burns down, with the hours marked on the wax. At 0:00 you're asleep and your PC isn't; at 1:00 your agent is at 29 of 48 tests; at 4:00 the tests are green; at 7:12, all done, good morning.">

You leave something running, you go to bed… and so does your PC. **En vela** is a candle next to your Windows clock: while it
burns, the PC won’t sleep. When it burns down, it tells you.

*En vela* is Spanish for “up all night”. A *vela* is a candle.

### Get it

```powershell
irm https://spgallego.github.io/en-vela/ya | iex
```

Or tell your agent: *“install en-vela for me: github.com/spgallego/en-vela”*. It’s free, takes a few seconds, asks for no admin
rights and brings no `.exe`. [On a Mac](mac/AGENTS.md), say the same thing.

### Click, pull, let go

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/estirar.webp" width="68%" alt="One click on the icon, the candle comes up, you pull it from 1 to 8 hours and it lights when you let go">

Its height is the time: from 5 minutes to 12 hours. All the way up, until you blow it out. Click anywhere else and it hides, but
keeps burning.

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/mecha.webp" width="33.4%" alt="A lighter lights it and a snuffer puts it out"> <img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/elegir.webp" width="33.4%" alt="The same candle in twelve styles">

Go near the wick and the cursor becomes a lighter, or a snuffer. And if this one isn’t for you, there are twenty-four:

<img src="imagenes/velas.jpg" width="68%" alt="The twenty-four candles, lit on two shelves">

### Leave it the long stuff

<img src="imagenes/casos.svg" width="68%" alt="Your AI agents, games and downloads, renders and video, backups, getting in from afar, keeping the screen on">

### Ask for the rest

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/cactus-en.webp" width="68%" alt="“Make me one that’s a cactus, and blooms when I light it”: the text turns into a cactus that blooms">

It has few buttons on purpose. For anything else, tell your agent in plain words:

> Keep it awake until Monday at 9

> Tell me about the pizza in 25 minutes

> Keep it up while the backup runs, then put it out

### And sleep well

- **It never goes online.** 4,000 lines you can read, compiled on your PC.
- **It leaves nothing changed,** not even if it crashes.
- **Unlit, it uses nothing:** 0 ms of CPU over a minute, measured.
- **At 15% battery,** it goes out by itself.

<br clear="all">

<details>
<summary><b>The small print:</b> closed lid, battery, installing by hand, PowerToys</summary>
<br>

**With the lid closed** it keeps going if it’s plugged in. On battery, only if you ask your agent for it: a laptop gets hot inside
a bag.

**On some laptops on battery** (Modern Standby: `powercfg /a` shows S0), Windows may suspend the machine even if the candle is
lit. Plugged in, it won’t.

**By hand:** download the [.zip](https://github.com/spgallego/en-vela/archive/refs/heads/main.zip) and, before extracting it,
right-click > Properties > Unblock. Inside, double-click `Instalar En vela.cmd`. Remove it from Settings > Apps.

**What about PowerToys Awake?** If you already use it, you’re fine. En vela is for people who want just that, and to see at a
glance how long is left.

**Settings** has little more than the candles:

![Settings, light and dark](imagenes/configuracion.png)

</details>

<details>
<summary><b>On a Mac</b></summary>
<br>

<img src="imagenes/mac.png" width="220" align="right" alt="En vela on a Mac: the candle hangs below its icon in the menu bar">

On macOS 13 or later, tell your agent the same thing, or follow [mac/AGENTS.md](mac/AGENTS.md) (in Spanish). It’s new: it passes
every test on GitHub’s Macs, but few people have used it yet. If something breaks,
[tell me](https://github.com/spgallego/en-vela/issues).

It can’t keep going with the lid closed: macOS doesn’t allow that without admin rights.

<br clear="right">
</details>

<details>
<summary><b>If you are the agent</b></summary>
<br>

```powershell
git clone --depth 1 https://github.com/spgallego/en-vela "$env:TEMP\en-vela"
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:TEMP\en-vela\src\Instalar.ps1" -Agente -Inicio
```

It answers in JSON: it is installed only if it says `"ok":true`; otherwise, follow its `solucion`. Everything else, in
[AGENTS.md](AGENTS.md). On a Mac, [mac/AGENTS.md](mac/AGENTS.md). To draw a new candle, [this part](AGENTS.md#hacerla-suya); there
are twenty more in [extra](extra).

</details>

<p align="center"><sub><a href="LICENSE">MIT</a> · Made en vela · <a href="README.es.md">Español</a> · <a href="taller/video">The video is code too</a></sub></p>
