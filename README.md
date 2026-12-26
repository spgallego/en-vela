# En vela

Una vela junto al reloj de Windows que mantiene el PC despierto mientras arde.

![Las doce velas, una mano que apaga y un mechero que enciende](vela.png)

- Pulsa su icono y sale. **Estírala** para elegir el tiempo, de 15 minutos a una semana; al soltarla, se enciende.
- **Acércate a la mecha**: el cursor se vuelve un mechero para encenderla, o unos dedos que la apagan de un pellizco.
- **Haz clic fuera** para esconderla: sigue encendida.
- Con el botón derecho: tapa cerrada, pantalla encendida, abrir al iniciar sesión y configuración, donde se elige la vela.

![Configuración, en claro y en oscuro](configuracion.png)

Al acabarse, al apagar el PC o si se cierra de golpe, todo vuelve a la normalidad.

## Instalar

**Con un agente** (Claude Code u otro), abierto en esta carpeta:

> Instala En vela siguiendo el AGENTS.md de esta carpeta

**A mano:** doble clic en `Instalar En vela.cmd`.

Funciona en Windows 10 y 11, sin permisos de administrador. En español e inglés.

## Límites

En los portátiles con "Modern Standby" (`powercfg /a` muestra S0), Windows puede suspender el equipo si va con
batería, aunque la vela esté encendida. Enchufado, no.
