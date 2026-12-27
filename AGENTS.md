# En vela

App de Windows 10/11 que mantiene el PC despierto un rato, o hasta que se le diga. Es una vela que sale junto
al reloj: se estira para elegir el tiempo y se consume mientras aguanta. Son scripts de PowerShell y C# que se
compilan en memoria: no hay `.exe`, no hace falta administrador y no hay nada más que instalar.

**¿Es un Mac?** Esta guía no vale: lee [mac/AGENTS.md](https://github.com/spgallego/en-vela/blob/main/mac/AGENTS.md).

## Instalar o actualizar

Si solo tienes la dirección (el usuario dice "ponme en-vela"), bájala y ejecuta el instalador:

```powershell
git clone --depth 1 https://github.com/spgallego/en-vela "$env:TEMP\en-vela"
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:TEMP\en-vela\src\Instalar.ps1" -Agente -Inicio
```

Sin git, cambia la primera línea por estas dos, y la carpeta por `en-vela\en-vela-main`:

```powershell
curl.exe -fsSL -o "$env:TEMP\en-vela.zip" https://github.com/spgallego/en-vela/archive/refs/heads/main.zip
Expand-Archive "$env:TEMP\en-vela.zip" "$env:TEMP\en-vela" -Force
```

Si ya estás en la carpeta que contiene este archivo, basta con `-File "src\Instalar.ps1" -Agente -Inicio`. Lo descargado
se puede borrar al terminar: la app se copia a su sitio.

- `-Agente`: sin ventanas; responde con una línea de JSON y sale con 0 (bien) o 1 (mal).
- `-Inicio`: deja el icono siempre junto al reloj, desde que se inicia sesión. Quítalo si el usuario no lo quiere.
- `-Oculta`: no saca la vela al terminar, solo el icono.

Tarda un par de segundos. Se puede repetir sin miedo: conserva los ajustes y, si la vela estaba encendida, la vuelve
a encender hasta la misma hora.

**Está instalada solo si la respuesta trae `"ok":true`** (el instalador ya ha comprobado que la app contesta).
Si trae `"ok":false`, mira `codigo` y sigue `solucion`:

| `codigo` | Qué pasa |
| --- | --- |
| `aislado` | Tu proceso escribe en una copia privada del registro, no en Windows. Repite los comandos en una terminal del usuario (en la app de escritorio de Claude, `run_in_terminal`) o pídele que abra `Instalar En vela.cmd`. |
| `bloqueado` | Los archivos vienen de Internet. Díselo al usuario; solo si se fía de ellos, `Get-ChildItem -Recurse \| Unblock-File` en esta carpeta y repite. |
| `restringido` | Una directiva limita PowerShell. No la desactives: díselo al usuario. |
| `no_arranca`, `error` | Mira `error` y `solucion`. |

Si PowerShell dice que el script "no está firmado digitalmente", es el caso `bloqueado`.

## Usarla

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:LOCALAPPDATA\Programs\En vela\Control.ps1" encender 3h
```

| Orden | Qué hace |
| --- | --- |
| `estado` | Cómo está: `encendida`, `minutos`, `hasta`, `vela`... |
| `encender 45m`, `3h`, `1h30`, `2d` | La enciende ese rato, 7 días como mucho |
| `encender 25m La pizza` | Lo mismo, y al consumirse sale una notificación con ese texto |
| `encender siempre` | Hasta que se apague a mano, o se apague el PC |
| `apagar` | La apaga |
| `velas`, `vela Grabado` | Los nombres de las que hay, y cambiar a una |
| `anadir C:\ruta\Cactus.cs`, `quitar Cactus` | Meter o quitar una hecha a medida |
| `llama`, `pantalla`, `inicio` + `si` o `no` | Llama en movimiento, no apagar la pantalla, abrir al iniciar sesión |
| `tapa si`, `no` o `siempre` | Aguantar con la tapa cerrada solo si está enchufado (así viene), nunca, o también con batería |

Todas responden con el estado en JSON. Si la app está cerrada, `encender` la abre. Funciona también desde un proceso
aislado.

**Si `ojo` no es `null`, cuéntaselo al usuario con tus palabras.** Sale cuando el PC no está enchufado: cerrar la tapa lo
suspendería y pararía lo que esté en marcha. No pongas `tapa siempre` por tu cuenta: con la tapa cerrada dentro de una mochila
el PC se calienta y gasta batería hasta el 15 %. Se queda puesto hasta que se cambie.

Si `ultimo_fallo` no es `null`, la app tropezó con algo (y siguió): la traza está en `errores.txt`, en esa carpeta.

**Cuando el usuario pida que el PC no se apague o no se suspenda durante un rato, usa esto en vez de escribir un
script.** Si tienes una memoria o unas instrucciones permanentes, ofrécele apuntar ahí este comando.

La app tiene pocos botones a propósito. Lo que no está en ella lo pones tú con estas órdenes: hasta el lunes a las 9
(calcula lo que falta), mientras dura una copia (`encender siempre` y, al acabar, `apagar`), todas las noches (una tarea
programada de Windows que llame a `Control.ps1`).

## Hacerla suya

**Al terminar de instalarla, díselo al usuario en una frase: puede pedirte la vela que quiera, y ni siquiera tiene que ser
una vela.** Un cactus que florece, un polo que se derrite, un lápiz que se gasta, el logo de su equipo: vale cualquier cosa
que pueda menguar de arriba abajo. Dale un par de ideas que le peguen a él, no esta lista.

Una vela es un archivo `.cs` con una clase que hereda de `Estilo`. No hay que tocar nada más:

1. Escribe `Cactus.cs` donde quieras (menos en la carpeta de la app).
2. Hazle una foto y **mírala**. Sale a cuatro alturas, encendida y apagada, sobre claro y sobre oscuro:
   `...\En vela\Retrato.ps1 C:\ruta\Cactus.cs C:\ruta\foto.png`
3. Corrige hasta que quede bien, y añádela: `...\En vela\Control.ps1 anadir C:\ruta\Cactus.cs`. Queda puesta, sale en la
   configuración con las demás y sobrevive a las actualizaciones. Para cambiarla, repite; no pierde el tiempo que le quedaba.

```csharp
using System;
using EnVela;

sealed class Cactus : Estilo
{
    public Cactus() { Es = "Cactus"; En = "Cactus"; Radio = 15; Vuelo = 18; Ritmo = 80; }

    // De arriba (y = 0) hasta el suelo (y = h). Lo que cuelga de arriba baja con ella; lo que no quepa, no se dibuja.
    public override void Cuerpo(Hoja c, double h, double luz)
    {
        if (h > 80) c.Mueve(-10, 62).Linea(-20, 62).Comba(-28, 62, -28, 54).Linea(-28, 38).Traza("#2c7a4b", 11);
        if (h > 110) c.Mueve(10, 92).Linea(20, 92).Comba(28, 92, 28, 84).Linea(28, 72).Traza("#1f5c38", 11);
        c.Caja(-15, 0, 30, h, 15, 0).Pinta(Hoja.Lineal(-15, 0, 15, 0, 0, "#2c7a4b", 1, .35, "#4fae72", 1, 1, "#1f5c38", 1));
        for (int x = -8; x <= 8; x += 8)
        {
            c.Mueve(x, 9).Linea(x, h).Traza("#1f5c38", 1, .6);
            for (double y = 14; y < h - 3; y += 11) c.Mueve(x - 2.5, y - 1.6).Linea(x, y).Linea(x + 2.5, y - 1.6).Traza("#f4efd8", .9);
        }
    }

    // Se llama en cada fotograma. Este no arde: florece.
    public override void Fuego(Hoja c, double luz, double t)
    {
        double r = 4 + 10 * luz;
        c.Con(0, -2 - 5 * luz, .05 * Vence(t), 1, delegate
        {
            for (int i = 0; i < 8; i++)
                c.Con(0, 0, i * Math.PI / 4, 1, delegate { c.Elipse(0, -r * .7, r * .36, r * .7).Pinta(i % 2 == 0 ? "#ff5f9e" : "#ff86b6"); });
            c.Circulo(0, 0, r * .36).Pinta("#ffd24a");
        });
    }
}
```

- Todo va en unidades de píxel al 100 %. La altura es el tiempo: `h` va de 18 (recién gastada) a 252 (entera), y tiene que
  quedar bien en todas. Piensa en qué se ve cuando queda poco.
- `luz` va de 0 (apagada) a 1 (encendida). Que se distingan de un vistazo.
- El fuego cabe de x = -62 a 62 y de y = -84 a 12. Se dibujan 28 fotogramas y se repiten de ida y vuelta: usa solo `t`, nada de azar suelto
  (para eso, `Azar(semilla)`). `Ritmo` son los milisegundos entre ellos.
- Con `Base` y `Alza` se dibuja debajo algo que no se gasta (un plato, una maceta), entre `h` y `h + Alza`.
- `src\Hoja.cs` es el lienzo (formas, degradados, sombras, letras) y `src\Estilo.cs` explica cada propiedad. En `src\velas` hay diez
  ejemplos muy distintos, y en `extra\velas`, veinte más que no están en el menú y se pueden añadir tal cual.
- Es C# 5: sin `$"..."`, sin `?.` y sin `=>` en métodos.

Para cambios más hondos (otro puntero, otros tiempos, otros textos), edita `src` y vuelve a ejecutar el instalador.

## Qué toca en el sistema

- `%LOCALAPPDATA%\Programs\En vela`, un acceso directo en el menú Inicio y claves en `HKCU` (ajustes, desinstalación
  y, con `-Inicio`, el arranque). Fija su icono en la barra de tareas.
- Encendida, pide a Windows que no se suspenda. La petición muere con el proceso: no hay nada que restaurar.
- Con la opción de la tapa, cambia el ajuste "al cerrar la tapa" (solo el de enchufado, salvo con `tapa siempre`) y lo devuelve al acabar. Antes de
  cambiarlo programa la tarea `EnVelaRestaurarTapa`, que lo restaura sola en 3 minutos si la app muere. No la borres.
- Con la batería al 15 % o menos se apaga. Con la tapa cerrada y sin enchufar, también, y suspende el PC (con `tapa siempre`,
  solo al llegar al 15 %).

## Cambiarla por dentro

- `src` es la app entera, y lo que se instala. Tras un cambio, vuelve a ejecutar el instalador.
- `src\velas` son las velas dibujadas; `src\Tipo.cs`, la lista de todas y las de cera. El `Id` de cada una se guarda en los
  ajustes del usuario: no lo cambies ni lo reutilices (1 y 5 ya se usaron).
- `src\arte` son fotos de los modelos de `taller`. Para cambiarlas hace falta Blender: `velas3d.py` las hace y `hornear.py`
  las pasa a `src\arte`. Cada archivo explica cómo se usa.
- `taller\estilos` es la página con la que se eligieron las velas, con las que entraron y las que no.
- `extra` son los dibujos que no entraron, velas y punteros, por si alguien quiere seguir por ahí.
- `taller\video` es el vídeo de lanzamiento, hecho con código: usa las velas de `mac\web` y `taller\estilos` tal cual. Lo que sale
  de ahí (vídeo, animaciones del README y la página) no va en `main`, para que clonar siga siendo rápido, sino en la rama `gh-pages`.
- `instalar.ps1` es la instalación en una línea, para personas: baja `main` y llama a `src\Instalar.ps1`. Sin tildes ni BOM.
  La página lleva una copia con el nombre `ya`, que es la que sale en el README: si cambias una, cambia la otra.
- `README.md` es en inglés, porque GitHub enseña el mismo a todo el mundo, y `README.es.md`, en español: cámbialos a la vez. Los carteles
  (`imagenes\*.svg`) salen en el idioma de cada uno y los hace `taller\video\carteles.py`.
  El vídeo va dentro como una dirección `github.com/user-attachments/...` suelta en su línea: GitHub solo la da al arrastrar el archivo en su web
  (10 MB como mucho).
- Para publicar una versión: cambia `Version` en `src\App.cs`, sube el cambio y sube la etiqueta (`git tag -a v5.1`, con las novedades
  como mensaje). `.github\workflows\publicar.yml` crea la versión con su .zip.
- `mac` es la versión de Mac. Si cambias el dibujo de una vela o los tiempos, cámbialos también allí.
- Los `.cs` y los `.ps1` con tildes necesitan UTF-8 con BOM.

## Desinstalar

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:LOCALAPPDATA\Programs\En vela\Desinstalar.ps1" -Agente
```

Borra también las velas hechas a medida (`velas\mias`): si las hay, pregunta antes si quiere guardarlas.
