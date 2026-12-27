#!/bin/sh
# Nimmt Onnos Klavier wieder weg. Der Spielstand bleibt liegen, mit --alles geht auch er
# Removes Onno’s Piano. Your progress is kept unless you add --alles
set -eu
weg() {
  case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in de*|DE*) d=1 ;; *) d= ;; esac
  sag() { if [ -n "$d" ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }
  case "${1:-}" in ''|--alles) ;; *) sag 'Es gibt nur --alles: auch den Spielstand löschen.' 'The only option is --alles: delete your progress as well.' >&2; exit 1 ;; esac
  : "${HOME:?}"; daten=${XDG_DATA_HOME:-$HOME/.local/share}; ziel=$HOME/.local/lib/onnos-klavier
  if [ "$(readlink "$HOME/.local/bin/onnos-klavier" || :)" = "$ziel/onnos-klavier" ]; then rm -f "$HOME/.local/bin/onnos-klavier"; fi
  rm -f "$daten/applications/onnos-klavier.desktop" "$daten/icons/hicolor/192x192/apps/onnos-klavier.png" "$daten/icons/hicolor/512x512/apps/onnos-klavier.png" "$daten/icons/hicolor/scalable/apps/onnos-klavier.svg"
  rm -rf "$ziel"
  if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q "$daten/applications" || :; fi
  if [ "${1:-}" = --alles ]; then
    rm -rf "$daten/onnos-klavier"; for o in "$HOME"/snap/*/common/onnos-klavier "$HOME"/.var/app/*/data/onnos-klavier; do if [ -d "$o" ]; then rm -rf "$o"; fi; done
    sag 'Onnos Klavier ist weg, der Spielstand auch.' 'Onno’s Piano is gone, and so is your progress.'
  else sag 'Onnos Klavier ist weg. Der Spielstand liegt noch da, falls du wiederkommst.' 'Onno’s Piano is gone. Your progress is still there in case you come back.'; fi
}
weg "$@"; exit
