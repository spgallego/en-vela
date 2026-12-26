# En vela

Una vela junto al reloj de Windows que mantiene el PC despierto mientras arde.

![Las veinticuatro velas](vela.png)

- Pulsa su icono y sale. **Estírala** para elegir el tiempo, de 5 minutos a 12 horas; arriba del todo, hasta que la apagues.
- **Acércate a la mecha**: el cursor se vuelve un mechero para encenderla, o un apagavelas para apagarla.
- **Haz clic fuera** para esconderla: sigue encendida.
- Al consumirse, **te avisa** sin hacer ruido.
- Con el botón derecho, unas pocas opciones y la configuración, donde se elige la vela.

![Configuración, en claro y en oscuro](configuracion.png)

Al acabarse, al apagar el PC o si se cierra de golpe, todo vuelve a la normalidad.

## Pídele a tu agente lo que falte

Tiene pocos botones a propósito. Lo demás, con palabras:

> Que no se duerma hasta el lunes a las 9

> Avísame en 25 minutos de la pizza

> Hazme una vela que sea un cactus, y que al encenderla florezca

![Un cactus que florece, hecho por un agente](cactus.png)

Otras veinte velas, y los punteros que no se quedaron, están en [extra](extra).

## Instalar

**Con un agente** (Claude Code, Codex u otro), en el PC donde la quieras:

> Ponme en-vela: https://github.com/spgallego/en-vela

**A mano:** descarga el [.zip](https://github.com/spgallego/en-vela/archive/refs/heads/main.zip) y, antes de extraerlo,
clic derecho > Propiedades > Desbloquear. Dentro, doble clic en `Instalar En vela.cmd`.

Funciona en Windows 10 y 11, sin permisos de administrador. En español e inglés.

**En Mac** (macOS 13 o posterior), la misma frase a tu agente, o los pasos de [mac/AGENTS.md](mac/AGENTS.md). Es nueva, y con la
tapa cerrada no aguanta: macOS no deja sin permisos de administrador.

<img src="mac.png" width="290" alt="En vela en un Mac: la vela sale bajo su icono, en la barra de menús">

### Si eres el agente

En Mac, lee [mac/AGENTS.md](mac/AGENTS.md). En Windows son dos comandos. El segundo responde en JSON: está instalada solo si trae `"ok":true`; si no, sigue su `solucion`.

```powershell
git clone --depth 1 https://github.com/spgallego/en-vela "$env:TEMP\en-vela"
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:TEMP\en-vela\src\Instalar.ps1" -Agente -Inicio
```

Sin git, los errores, las órdenes para usarla y lo que toca en el sistema: en [AGENTS.md](AGENTS.md).

## Límites

Con la tapa cerrada aguanta si está enchufado. Con batería, solo si se lo pides a tu agente: en una mochila se calienta.

En los portátiles con "Modern Standby" (`powercfg /a` muestra S0), Windows puede suspender el equipo si va con
batería, aunque la vela esté encendida. Enchufado, no.

## Licencia

[MIT](LICENSE).
