#!/bin/bash
# Quita En vela: la cierra y borra la app, sus ajustes y el arranque. Las velas hechas a medida se quedan en
# ~/Library/Application Support/En vela, salvo con --todo.
app="$HOME/Applications/En vela.app"
"$app/Contents/MacOS/en-vela" salir >/dev/null 2>&1
sleep 1
rm -f "$HOME/Library/LaunchAgents/io.github.spgallego.en-vela.plist"
defaults delete io.github.spgallego.en-vela >/dev/null 2>&1
grep -q 'io.github.spgallego.en-vela' "$app/Contents/Info.plist" 2>/dev/null && rm -rf "$app"
[ "${1:-}" = --todo ] && rm -rf "$HOME/Library/Application Support/En vela"
echo '{"ok":true,"desinstalada":true}'
