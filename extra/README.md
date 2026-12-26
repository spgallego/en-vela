# Lo que no entró

Dibujos que se hicieron para En vela y no están en el menú. Se pueden usar, cambiar o tomar como punto de partida.

## Velas

![Las veinte velas que no entraron](velas.png)

Cada archivo de `velas` está listo para usarse. Con la app instalada, esto la añade a tu configuración y la deja puesta:

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File "$env:LOCALAPPDATA\Programs\En vela\Control.ps1" anadir extra\velas\Bauhaus.cs
```

Para quitarla, `quitar Bauhaus`. Cómo se hace una nueva: [AGENTS.md](../AGENTS.md#hacerla-suya).

En movimiento, y al lado de las que sí entraron: abre `taller/estilos/index.html` en el navegador.

## Punteros

![Los punteros](punteros.png)

- `punteros/svg`: en reposo y pulsados. La punta del cursor es el punto (0, 0) del dibujo.
- `punteros/exportar.mjs`: los vuelve a sacar de `taller/estilos`, donde están dibujados.
- `punteros/3d`: la mano y el mechero de la versión 4, hechos con Blender.

La app usa el mechero `sistema` y el `apagavelas`. Para poner otros, cambia el dibujo en `src/Manos.cs` y vuelve a instalar.
