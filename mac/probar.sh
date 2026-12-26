#!/bin/bash
# Comprueba la app ya instalada, de punta a punta, y deja fotos: bash mac/probar.sh <carpeta>
# Es para los Mac de GitHub (.github/workflows/mac.yml): mueve el ratón, y cambia el tema y las animaciones del sistema.
[ -n "${GITHUB_ACTIONS:-}" ] || { echo "Esto cambia ajustes del Mac: solo se ejecuta en GitHub Actions" >&2; exit 1; }
sale="${1:-pruebas-mac}"; mkdir -p "$sale"; sale="$(cd "$sale" && pwd)"
v="$HOME/Applications/En vela.app/Contents/MacOS/en-vela"; mal=0
ve() { if eval "$2"; then echo "bien  $1"; else echo "MAL   $1"; [ -n "${GITHUB_ACTIONS:-}" ] && echo "::error title=En vela::$1: $(printf '%s' "${r:-}" | tr '\n' ' ' | cut -c1-600)"; mal=$((mal + 1)); fi; }
tiene() { printf '%s' "$r" | grep -q -- "$1"; }
pide() { pmset -g assertions | grep -q 'named: "En vela"'; }
sin() { ! pide; }

# Los Mac de GitHub vienen con "reducir movimiento", y la vela lo respeta: para verla moverse hay que quitarlo
"$v" salir >/dev/null; defaults write com.apple.universalaccess reduceMotion -bool false; killall cfprefsd 2>/dev/null; sleep 1; open -g "$HOME/Applications/En vela.app" --args --oculta; sleep 2
r="$("$v" estado)"; ve "responde" 'tiene "\"ok\":true" && tiene "\"proceso\""'
r="$("$v" encender 1h 30m La pizza)"; ve "enciende 90 minutos con aviso" 'tiene "\"minutos\":90" && tiene "La pizza"'
r="$(pmset -g assertions)"; ve "macOS tiene la petición" pide
r="$("$v" apagar)"; ve "apaga y suelta la petición" 'tiene "\"encendida\":false" && sin'
r="$("$v" encender siempre)"; ve "enciende sin hora" 'tiene "\"sin_hora\":true" && tiene "\"hasta\":null" && pide'
r="$("$v" encender 3x)"; ve "rechaza una duración mala" 'tiene "\"ok\":false"'
r="$("$v" velas)"; ve "tiene 24 velas en el menú" '[ "$(printf "%s" "$r" | sed "s/.*\"velas\":\[//; s/\].*//" | tr "," "\n" | grep -c .)" = 24 ]'
r="$("$v" vela Risografía)"; ve "cambia de vela" 'tiene "\"vela\":\"riso\""'
r="$("$v" vela Bauhaus)"; ve "pone una de fuera del menú" 'tiene "\"vela\":\"bauhaus\""'
r="$("$v" vela Nada)"; ve "no pone una que no existe" 'tiene "\"ok\":false"'

for q in todas Clásica Botella; do r="$("$v" retrato "$q" "$sale/retrato-$q.png")"; ve "retrato de $q" 'tiene "\"ok\":true" && [ -s "$sale/retrato-$q.png" ]'; done
cat > "$sale/Cactus.js" <<'FIN'
nueva({ n: 'Cactus', en: 'Cactus', radio: 15, vuelo: 18, ritmo: 80,
  quieto(c, o) { caja(c, -15, 0, 30, o.h, [15, 15, 0, 0]); pinta(c, lin(c, -15, 0, 15, 0, '#2c7a4b', '#4fae72', '#1f5c38')); },
  vivo(c, o) { const r = 4 + 10 * o.l; for (let i = 0; i < 8; i++) { c.save(); c.translate(0, -2 - 5 * o.l); c.rotate(i * TAU / 8); c.beginPath(); c.ellipse(0, -r * .7, r * .36, r * .7, 0, 0, TAU); pinta(c, i % 2 ? '#ff86b6' : '#ff5f9e'); c.restore(); } } });
FIN
echo 'nueva({ n: "Rota", vivo(c, o) { c.fillRect(0, 0, 1 }' > "$sale/Rota.js"
r="$("$v" anadir "$sale/Rota.js")"; ve "no deja entrar una mal escrita" 'tiene "\"ok\":false"'
r="$("$v" anadir "$sale/Cactus.js")"; ve "añade una hecha a medida" 'tiene "\"vela\":\"mia-cactus\""'
r="$("$v" muestra)"; sleep 4; r="$("$v" escena "$sale/vela-cactus.png")"; sleep 1.5; r="$("$v" estado)"; ve "sale la vela a medida" 'tiene "\"a_la_vista\":true" && [ -s "$sale/vela-cactus.png" ]'
screencapture -x "$sale/pantalla.png" 2>/dev/null
"$v" esconde >/dev/null; sleep 1.5; r="$("$v" estado)"; ve "se esconde" 'tiene "\"a_la_vista\":false"'
r="$("$v" quitar Cactus)"; ve "quita la hecha a medida" 'tiene "\"vela\":\"clasica\""'
"$v" encender 4h >/dev/null; "$v" muestra >/dev/null; sleep 3; "$v" escena "$sale/vela.png" >/dev/null; sleep 1.5
ps -axo rss,%cpu,command | grep -i '[e]n-vela\|[W]ebKit.WebContent' > "$sale/consumo.txt"
"$v" configuracion >/dev/null; sleep 4; r="$("$v" escena "$sale/configuracion.png")"; sleep 1.5; ve "abre la configuración" '[ -s "$sale/configuracion.png" ]'
screencapture -x "$sale/pantalla-configuracion.png" 2>/dev/null

r="$("$v" inicio si)"; ve "se abre al iniciar sesión" 'tiene "\"inicio\":true" && plutil -lint "$HOME/Library/LaunchAgents/io.github.spgallego.en-vela.plist" >/dev/null'
r="$("$v" inicio no)"; ve "y deja de hacerlo" 'tiene "\"inicio\":false" && [ ! -e "$HOME/Library/LaunchAgents/io.github.spgallego.en-vela.plist" ]'
m="$sale/raton"; xcrun swiftc -swift-version 5 "$(dirname "$0")/raton.swift" -o "$m" 2>&1 | grep error:
gasto() { ps -axo cputime,rss,command | grep -i '[e]n-vela --oculta\|[W]ebKit.WebContent\|[W]ebKit.GPU\|[W]indowServer' | sed "s/^/$1 /" | cut -c1-90 >> "$sale/consumo.txt"; }
"$m" pulsa 200 400; r="$("$v" encender 1m Fin de la prueba)"; t0=$(date +%s); "$v" muestra >/dev/null; sleep 4; gasto encendida-0s; for i in 1 2 3; do "$v" escena "$sale/llama-$i.png" >/dev/null; sleep 0.4; done; r="sin animaciones: $(defaults read com.apple.universalaccess reduceMotion 2>&1 | tail -1)"; ve "la llama se mueve" '! cmp -s "$sale/llama-1.png" "$sale/llama-2.png"'; sleep 8; gasto encendida-10s; "$v" esconde >/dev/null
sleep 36; gasto escondida; while [ $(( $(date +%s) - t0 )) -lt 60 ]; do sleep 0.3; done
for i in 1 2 3; do sleep 1.5; screencapture -x "$sale/pantalla-aviso-$i.png" 2>/dev/null; done
r="$("$v" estado)"; ve "se consume sola al minuto" 'tiene "\"encendida\":false" && sin'
ve "y avisa" 'tiene "\"avisos\":\"si\"" || tiene "\"avisos\":\"vela\""'
sleep 9; r="$("$v" estado)"; ve "y la vela que avisa se va sola" 'tiene "\"a_la_vista\":false"'

# El ratón de verdad. A 2 h, la Clásica mide 102 puntos y se apoya en el 364 de su ventana; el centro es el 290
foto() { screencapture -x -C "$sale/raton-$1.png" 2>/dev/null; }
di() { r="$("$v" estado)"; }
echo "puede mover el ratón: $("$m" permiso); sin animaciones: $(defaults read com.apple.universalaccess reduceMotion 2>&1 | tail -1)"; r="$("$v" estado)"; echo "tarda: $r"
"$v" muestra >/dev/null; for _ in $(seq 1 60); do [ -n "$("$m" ventana)" ] && break; sleep 0.15; done; sleep 0.5; read -r wx wy ww wh <<< "$("$m" ventana | head -1)"; echo "ventana: $wx $wy $ww $wh"
x=$((wx + 290)); llama=$((wy + 247)); cera=$((wy + 340))
"$v" esconde >/dev/null; sleep 1
"$m" pulsa 200 400; sleep 33; "$m" mueve $x 12; sleep 3; "$m" pulsa $x 12; sleep 2; di; ve "un clic en el icono la saca" 'tiene "\"a_la_vista\":true"'
ve "y ya estaba preparada al acercarse" '[ "$(printf "%s" "$r" | sed "s/.*\"tardo_ms\":\([0-9]*\).*/\1/")" -lt 450 ]'
"$m" mueve $x $llama; sleep 0.4; foto mechero
"$m" pulsa $x $llama; sleep 1; di; ve "el mechero la enciende" 'tiene "\"minutos\":120"'
"$m" mueve $((x + 90)) $cera; sleep 0.5; "$m" mueve $x $llama; sleep 0.4; foto apagavelas
"$m" pulsa $x $llama; sleep 1; di; ve "el apagavelas la apaga" 'tiene "\"encendida\":false" && sin'
rm -f "$sale/a-medias"; "$m" arrastra $x $cera $x $((cera - 80)) "$sale/a-medias" & sleep 0.2
for _ in $(seq 1 40); do [ -e "$sale/a-medias" ] && break; sleep 0.1; done; foto estirando; wait $!; rm -f "$sale/a-medias"; sleep 0.8
di; ve "se estira y se queda en 8 horas o así" 'n="$(printf "%s" "$r" | sed "s/.*\"minutos\":\([0-9]*\).*/\1/")"; [ "$n" -ge 360 ] && [ "$n" -le 600 ]'
"$m" tecla 126; sleep 0.8; antes=$n; di; ve "la flecha de arriba suma" 'n="$(printf "%s" "$r" | sed "s/.*\"minutos\":\([0-9]*\).*/\1/")"; [ "$n" -gt "$antes" ]'
"$m" tecla 53; sleep 1; di; ve "Escape la esconde" 'tiene "\"a_la_vista\":false" && tiene "\"encendida\":true"'
"$m" pulsa $x 12; sleep 1.2; "$m" pulsa 200 400; sleep 1; di; ve "un clic fuera la esconde" 'tiene "\"a_la_vista\":false"'
"$m" derecho $x 12; sleep 0.8; foto menu; di; ve "con el menú abierto sigue atenta" 'tiene "\"ok\":true"'
"$m" tecla 126; "$m" tecla 36; sleep 3; foto configuracion; read -r cx cy cw ch <<< "$("$m" ventana | head -1)"; echo "configuración: $cx $cy $cw $ch"
"$m" pulsa $((cx + 26 + 125)) $((cy + 105)); sleep 0.6; foto granate; di; ve "la configuración cambia la vela" 'tiene "\"vela\":\"granate\""'
"$m" pulsa 200 400; sleep 1; r="$("$m" ventana)"; ve "un clic fuera la cierra" '[ -z "$r" ]'

# En español y en oscuro
"$v" vela Clásica >/dev/null; "$v" salir >/dev/null; sleep 1
osascript -e 'tell application "System Events" to tell appearance preferences to set dark mode to true' & o=$!; sleep 4; kill $o 2>/dev/null
open "$HOME/Applications/En vela.app" --args --oculta -AppleLanguages "(es)" -AppleLocale es_ES; sleep 2
"$v" encender 90m >/dev/null; "$m" pulsa $x 12; sleep 1.2; "$m" mueve $x $cera; sleep 0.6; foto oscuro
"$m" derecho $x $cera; sleep 0.8; foto oscuro-menu; "$m" tecla 53; sleep 0.3
"$v" configuracion >/dev/null; sleep 3; foto oscuro-configuracion; "$m" pulsa 200 400
r="$("$v" estado)"; ve "sin fallos apuntados con el ratón" 'tiene "\"ultimo_fallo\":null"'
rm -f "$m"

"$v" encender 2h >/dev/null; pkill -9 -x en-vela; sleep 1; r="$(pmset -g assertions)"; ve "si muere de golpe, el Mac vuelve a lo normal" sin
r="$("$v" encender 30m)"; ve "una orden la vuelve a abrir" 'tiene "\"minutos\":30" && pide'
r="$("$v" estado)"; ve "sin fallos apuntados" 'tiene "\"ultimo_fallo\":null"'
echo "$mal mal"; exit $((mal > 0))
