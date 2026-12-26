#!/bin/bash
# Compila En vela en este Mac y la deja en ~/Applications. Se puede repetir: conserva los ajustes y, si estaba
# encendida, la vuelve a encender hasta la misma hora.
#
#   bash mac/instalar.sh [--agente] [--inicio] [--oculta]
#
#   --agente   responde solo con una línea de JSON; sale con 0 (bien) o 1 (mal)
#   --inicio   la abre también al iniciar sesión
#   --oculta   no saca la vela al terminar, solo el icono
#
# Se compila aquí, con las herramientas de Apple, y por eso macOS se fía de ella sin firma ni permisos de administrador.
set -uo pipefail
raiz="$(cd "$(dirname "$0")/.." && pwd)"
agente=0 inicio=0 oculta=0
for a in "$@"; do case "$a" in --agente) agente=1 ;; --inicio) inicio=1 ;; --oculta) oculta=1 ;; esac; done

destino="$HOME/Applications/En vela.app"
orden="$destino/Contents/MacOS/en-vela"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

limpio() { printf '%s' "$1" | tr '\n\t' '  ' | sed 's/\\/\\\\/g; s/"/\\"/g'; }
fallar() {      # codigo, error, solucion
  if [ $agente = 1 ]; then printf '{"ok":false,"codigo":"%s","error":"%s","solucion":"%s"}\n' "$1" "$(limpio "$2")" "$(limpio "$3")"; else printf '%s\n%s\n' "$2" "$3" >&2; fi
  exit 1
}
dato() { printf '%s' "$1" | sed -n "s/.*\"$2\":\"\{0,1\}\([^\",}]*\).*/\1/p"; }

[ "$(uname)" = Darwin ] || fallar no_es_mac "Esto es para macOS" "En Windows, usa src\\Instalar.ps1"
[ "$(sw_vers -productVersion | cut -d. -f1)" -ge 13 ] || fallar macos_antiguo "Hace falta macOS 13 o posterior" "Actualiza macOS"
xcrun --find swiftc >/dev/null 2>&1 || fallar sin_herramientas "Faltan las herramientas de línea de comandos de Apple" "Ejecuta xcode-select --install, acepta la ventana que sale y repite"

app="$tmp/En vela.app/Contents"
mkdir -p "$app/MacOS" "$app/Resources/en-vela/mac" "$app/Resources/en-vela/taller/estilos" "$app/Resources/en-vela/src/arte"
if ! xcrun swiftc -O -swift-version 5 -parse-as-library -target "$(uname -m)-apple-macos13.0" "$raiz/mac/EnVela.swift" -o "$app/MacOS/en-vela" 2>"$tmp/compila.txt"; then
  [ $agente = 1 ] && cat "$tmp/compila.txt" >&2
  fallar no_compila "$(grep -m1 'error:' "$tmp/compila.txt" || tail -1 "$tmp/compila.txt")" "Mira los errores del compilador"
fi
cp -R "$raiz/mac/web" "$app/Resources/en-vela/mac/web"
cp "$raiz"/taller/estilos/*.js "$app/Resources/en-vela/taller/estilos/"
cp "$raiz"/src/arte/*.png "$app/Resources/en-vela/src/arte/"
cp "$raiz/mac/AGENTS.md" "$raiz/mac/desinstalar.sh" "$app/Resources/"

version="$(sed -n 's/^let versionApp = "\(.*\)"/\1/p' "$raiz/mac/EnVela.swift")"
cat > "$app/Info.plist" <<FIN
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleIdentifier</key><string>io.github.spgallego.en-vela</string>
  <key>CFBundleName</key><string>En vela</string>
  <key>CFBundleDisplayName</key><string>En vela</string>
  <key>CFBundleExecutable</key><string>en-vela</string>
  <key>CFBundleIconFile</key><string>icono</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>CFBundleDevelopmentRegion</key><string>es</string>
  <key>CFBundleLocalizations</key><array><string>es</string><string>en</string></array>
  <key>LSMinimumSystemVersion</key><string>13.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
</dict></plist>
FIN
iconos="$tmp/icono.iconset"
mkdir "$iconos"
for n in 16 32 128 256 512; do
  sips -z $n $n "$raiz/mac/icono.png" --out "$iconos/icon_${n}x${n}.png" >/dev/null 2>&1
  sips -z $((2 * n)) $((2 * n)) "$raiz/mac/icono.png" --out "$iconos/icon_${n}x${n}@2x.png" >/dev/null 2>&1
done
iconutil -c icns "$iconos" -o "$app/Resources/icono.icns" 2>/dev/null       # sin icono también funciona
codesign --force --sign - "$tmp/En vela.app" 2>"$tmp/firma.txt" || fallar no_firma "$(tail -1 "$tmp/firma.txt")" "Mira el error de codesign"

# Si ya estaba, se cierra; luego vuelve a encenderse hasta la misma hora
antes=""
if [ -x "$orden" ]; then
  antes="$("$orden" estado 2>/dev/null)"
  "$orden" salir >/dev/null 2>&1
  for _ in 1 2 3 4 5 6 7 8 9 10; do "$orden" estado 2>/dev/null | grep -q '"abierta":false' && break; sleep 0.3; done
fi
mkdir -p "$HOME/Applications"
if [ -d "$destino" ] && ! grep -q 'io.github.spgallego.en-vela' "$destino/Contents/Info.plist" 2>/dev/null; then fallar ocupado "Ya hay otra cosa en $destino" "Muévela de ahí y repite"; fi
rm -rf "$destino"
cp -R "$tmp/En vela.app" "$destino" || fallar error "No se ha podido copiar a $destino" "Mira los permisos de esa carpeta"

if [ $oculta = 1 ]; then open -g "$destino" --args --oculta; else open "$destino"; fi
r=""
for _ in $(seq 1 40); do r="$("$orden" estado 2>/dev/null)"; printf '%s' "$r" | grep -q '"proceso"' && break; sleep 0.4; done
printf '%s' "$r" | grep -q '"proceso"' || fallar no_arranca "En vela no responde" "Ábrela a mano desde $destino y mira qué dice"
if [ "$(dato "$antes" sin_hora)" = true ]; then r="$("$orden" encender siempre)"
elif [ "$(dato "$antes" encendida)" = true ]; then r="$("$orden" encender "$(dato "$antes" minutos)m")"; fi
[ $inicio = 1 ] && r="$("$orden" inicio si)"
if [ $agente = 1 ]; then printf '{"ok":true,"version":"%s","carpeta":"%s","control":"\\"%s\\" estado","estado":%s}\n' "$version" "$destino" "$orden" "$r"; else echo "En vela está en la barra de menús."; fi
