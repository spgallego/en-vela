<p align="center"><img src="imagenes/cabecera.svg" width="100%" alt="En vela. Vela encendida, PC despierto."></p>
<p align="center"><a href="README.md"><img src="imagenes/idioma-es.svg" width="100%" alt="Read this page in English"></a></p>

<!-- VIDEO -->
<p align="center"><a href="https://spgallego.github.io/en-vela/"><img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/ver.jpg" width="100%" alt="Ver el vídeo, 38 segundos con sonido"></a></p>
<!-- /VIDEO -->

<img src="imagenes/noche.svg" width="24%" align="right" alt="Una noche. La vela baja, con las horas marcadas en la cera. A las 0:00 tú duermes y tu PC no; a la 1:00, tu agente va por 29 de 48 tests; a las 4:00, los tests están en verde; a las 7:12, todo acabado y buenos días.">

Dejas algo en marcha, te vas a dormir… y tu PC también. **En vela** es una vela junto al reloj de Windows: mientras arde,
el PC no se duerme. Cuando se consume, te avisa.

### Ponla

```powershell
irm https://spgallego.github.io/en-vela/ya | iex
```

O díselo a tu agente: *«ponme en-vela: github.com/spgallego/en-vela»*. Es gratis, tarda unos segundos, y no pide
administrador ni trae ningún `.exe`. [En Mac](mac/AGENTS.md), con la misma frase.

### Clic, estira y suelta

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/estirar.webp" width="68%" alt="Un clic en el icono, sale la vela, se estira de 1 a 8 horas y se enciende al soltarla">

Su altura es el tiempo: de 5 minutos a 12 horas. Arriba del todo, hasta que la apagues. Haz clic fuera y se esconde, pero sigue
encendida.

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/mecha.webp" width="33.4%" alt="Un mechero la enciende y un apagavelas la apaga"> <img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/elegir.webp" width="33.4%" alt="La misma vela en doce estilos">

Acércate a la mecha y el cursor se vuelve mechero, o apagavelas. Y si no te gusta esta, hay veinticuatro:

<img src="imagenes/velas.jpg" width="68%" alt="Las veinticuatro velas, encendidas en dos estantes">

### Déjale lo largo

<img src="imagenes/casos.svg" width="68%" alt="Tus agentes de IA, juegos y descargas, renders y vídeos, copias de seguridad, entrar desde fuera, la pantalla encendida">

### Lo que falte, pídelo

<img src="https://raw.githubusercontent.com/spgallego/en-vela/gh-pages/cactus.webp" width="68%" alt="«Hazme una que sea un cactus, y que al encenderla florezca»: el texto se convierte en un cactus que florece">

Tiene pocos botones a propósito. Lo demás, a tu agente y con palabras:

> Que no se duerma hasta el lunes a las 9

> Avísame en 25 minutos de la pizza

> Que aguante mientras dura la copia, y luego apágala

### Y duerme tranquilo

- **No se conecta a Internet.** Son 4.000 líneas que puedes leer, y se compilan en tu PC.
- **No deja nada cambiado,** ni aunque se cierre de golpe.
- **Apagada, no gasta:** 0 ms de procesador en un minuto, medido.
- **Con la batería al 15 %,** se apaga sola.

<br clear="all">

<details>
<summary><b>La letra pequeña:</b> tapa cerrada, batería, instalarla a mano, PowerToys</summary>
<br>

**Con la tapa cerrada** aguanta si está enchufado. Con batería, solo si se lo pides a tu agente: en una mochila se calienta.

**En algunos portátiles con batería** (Modern Standby: `powercfg /a` muestra S0), Windows puede suspender el equipo aunque la
vela esté encendida. Enchufado, no.

**A mano:** descarga el [.zip](https://github.com/spgallego/en-vela/archive/refs/heads/main.zip) y, antes de extraerlo, clic
derecho > Propiedades > Desbloquear. Dentro, doble clic en `Instalar En vela.cmd`. Se quita desde Configuración > Aplicaciones.

**¿Y PowerToys Awake?** Si ya lo usas, te vale. En vela es para quien quiere solo eso, y ver de un vistazo cuánto queda.

**La configuración** tiene poco más que las velas:

![Configuración, en claro y en oscuro](imagenes/configuracion.png)

</details>

<details>
<summary><b>En Mac</b></summary>
<br>

<img src="imagenes/mac.png" width="220" align="right" alt="En vela en un Mac: la vela sale bajo su icono, en la barra de menús">

Con macOS 13 o posterior, la misma frase a tu agente, o los pasos de [mac/AGENTS.md](mac/AGENTS.md). Es nueva: pasa todas las
pruebas en los Mac de GitHub, pero aún la ha usado poca gente. Si algo falla,
[cuéntalo](https://github.com/spgallego/en-vela/issues).

Con la tapa cerrada no aguanta: macOS no deja sin permisos de administrador.

<br clear="right">
</details>

<details>
<summary><b>Si eres el agente</b></summary>
<br>

```powershell
git clone --depth 1 https://github.com/spgallego/en-vela "$env:TEMP\en-vela"
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:TEMP\en-vela\src\Instalar.ps1" -Agente -Inicio
```

Responde en JSON: está instalada solo si trae `"ok":true`; si no, sigue su `solucion`. Lo demás, en [AGENTS.md](AGENTS.md). En
Mac, [mac/AGENTS.md](mac/AGENTS.md). Para dibujar una vela nueva, [esta parte](AGENTS.md#hacerla-suya); hay otras veinte en
[extra](extra).

</details>

<p align="center"><sub><a href="LICENSE">MIT</a> · Hecha en vela · <a href="README.md">English</a> · <a href="taller/video">El vídeo también es código</a></sub></p>
