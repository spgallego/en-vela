# En vela para Mac

La misma vela, en la barra de menús. macOS 13 o posterior. Se ha hecho sin tener un Mac delante: pasa todas
las pruebas en los Mac de GitHub (macOS 15 y 26), pero aún es nueva. Si algo falla, `ultimo_fallo` dice qué, y se agradece
que lo cuentes en GitHub.

## Instalar o actualizar

```bash
git clone --depth 1 https://github.com/spgallego/en-vela "$TMPDIR/en-vela"
bash "$TMPDIR/en-vela/mac/instalar.sh" --agente --inicio
```

Se compila en ese Mac y queda en `~/Applications/En vela.app`, sin firma de pago ni permisos de administrador. Se puede
repetir: conserva los ajustes y la hora de fin.

- `--agente`: responde con una línea de JSON y sale con 0 (bien) o 1 (mal).
- `--inicio`: la abre también al iniciar sesión. Quítalo si el usuario no lo quiere.
- `--oculta`: no saca la vela al terminar, solo el icono.

**Está instalada solo si la respuesta trae `"ok":true`.** Si no, mira `codigo` y sigue `solucion`. El más probable es
`sin_herramientas`: hay que ejecutar `xcode-select --install`, y el usuario tiene que aceptar la ventana de Apple.

## Usarla

```bash
~/Applications/En\ vela.app/Contents/MacOS/en-vela encender 3h
```

Las órdenes son las de Windows (`estado`, `encender 45m`, `encender 25m La pizza`, `encender siempre`, `apagar`, `velas`,
`vela Grabado`, `llama si`, `pantalla no`, `inicio si`) y responden igual, en JSON. Además:

| Orden | Qué hace |
| --- | --- |
| `muestra`, `configuracion` | Saca la vela, o abre la configuración |
| `retrato Cactus.js foto.png` | Una foto de una vela a cuatro alturas. También con un nombre, o `todas` |
| `anadir Cactus.js`, `quitar Cactus` | Meter o quitar una hecha a medida |

**Con la tapa cerrada no aguanta** (díselo al usuario si es un portátil), salvo con corriente y un monitor externo, que es como lo hace macOS. Lo demás pide
permisos de administrador y cambia el sistema (`sudo pmset disablesleep 1`): si el usuario lo necesita, explícaselo y que
decida él.

Al consumirse sale una notificación. Si macOS no admite las de esta app, porque no lleva firma de pago, sale la propia vela
con el texto y se va sola.

## Hacerle una vela

**Al terminar de instalarla, díselo al usuario en una frase: puede pedirte la vela que quiera, y ni siquiera tiene que ser
una vela.** Un cactus que florece, un polo que se derrite, un lápiz que se gasta. Dale un par de ideas que le peguen a él.

Es un archivo `.js` que llama a `nueva`. Se dibuja con canvas: el origen es el centro de la cara de arriba, lo que se
consume va de `y = 0` a `y = o.h` y el fuego sube hacia `y` negativa.

```js
nueva({
  n: 'Cactus', en: 'Cactus', radio: 15, vuelo: 18, ritmo: 80,
  quieto(c, o) {                       // lo que no se mueve. o.h: altura; o.l: de 0 (apagada) a 1; o.d: fondo oscuro
    caja(c, -15, 0, 30, o.h, [15, 15, 0, 0]); pinta(c, lin(c, -15, 0, 15, 0, '#2c7a4b', '#4fae72', '#1f5c38'));
    for (let y = 14; y < o.h - 3; y += 11) for (const x of [-8, 0, 8]) { poli(c, [[x - 2.5, y - 1.6], [x, y], [x + 2.5, y - 1.6]], false); traza(c, '#f4efd8', .9); }
  },
  vivo(c, o) {                         // en cada fotograma. o.t: segundos
    const r = 4 + 10 * o.l;
    for (let i = 0; i < 8; i++) { c.save(); c.translate(0, -2 - 5 * o.l); c.rotate(i * TAU / 8); c.beginPath(); c.ellipse(0, -r * .7, r * .36, r * .7, 0, 0, TAU); pinta(c, i % 2 ? '#ff86b6' : '#ff5f9e'); c.restore(); }
  }
});
```

1. Escríbelo donde quieras y hazle un `retrato`. **Mira la foto**: `o.h` va de 18 a 252 y tiene que quedar bien siempre.
2. Cuando te guste, `anadir`. Queda puesta y sale en la configuración.

En `taller/estilos/estilos.js` hay 32 ejemplos, y arriba, las ayudas (`caja`, `pinta`, `traza`, `lin`, `gota`, `mecha`, `azar`...).
Los que no están en el menú se pueden usar igual: `vela Bauhaus`.

## Cambiarla por dentro

- `mac/web` es la vela, la configuración y los retratos. **Se prueban en cualquier navegador**, sin Mac: abre
  `mac/web/vela.html` y se comporta como si tuviera la app detrás.
- `mac/web/cera.js` repite las cuentas de `src/Pincel.cs` y `src/Arte.cs`, y `muestrario.js`, los tiempos de `src/Tiempos.cs`.
- `mac/EnVela.swift` es lo que una página no puede hacer: mantener despierto el Mac, el icono, el menú y las órdenes.
- `mac/probar.sh` lo comprueba todo, con `raton.swift` moviendo el ratón, y deja fotos. Lo ejecuta `.github/workflows/mac.yml`
  en los Mac de GitHub en cada cambio. No funciona en otro Mac, porque cambia ajustes del sistema.

## Qué toca en el sistema

- `~/Applications/En vela.app`, sus ajustes y, con `--inicio`, un archivo en `~/Library/LaunchAgents`.
- Encendida, le pide a macOS que no se duerma. La petición muere con el proceso: no hay nada que restaurar.
- Con la batería al 15 % o menos se apaga.

Para quitarla: `bash mac/desinstalar.sh`. Con `--todo`, también las velas hechas a medida; pregunta antes.
