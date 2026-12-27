#!/bin/sh
# Richtet Onnos Klavier für dich ein, ohne Administratorrechte: Programm nach ~/.local/lib, Eintrag im Startmenü. Noch einmal ausgeführt, ersetzt es die alte Fassung, der Spielstand bleibt
# Installs Onno’s Piano for your user, no administrator rights needed. Run it again to update; your progress is kept
set -eu
case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in de*|DE*) d=1 ;; *) d= ;; esac
sag() { if [ -n "$d" ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }
hier=$(dirname "$(readlink -f "$0")"); : "${HOME:?}"
if [ "$(id -u)" = 0 ]; then sag 'Bitte ohne sudo starten. Für den ganzen Rechner gibt es das .deb-Paket.' 'Please run this without sudo. For the whole computer, use the .deb package.' >&2; exit 1; fi
command -v python3 >/dev/null 2>&1 || { sag 'Es fehlt Python 3. Installier es mit der Paketverwaltung und starte dieses Skript noch einmal.' 'Python 3 is missing. Install it with your package manager and run this script again.' >&2; exit 1; }
[ -f "$hier/onnos-klavier.py" ] && [ -f "$hier/web/linux.json" ] || { sag 'Hier fehlt etwas. Bitte das ganze Archiv auspacken.' 'Something is missing. Please unpack the whole archive.' >&2; exit 1; }
daten=${XDG_DATA_HOME:-$HOME/.local/share}; ziel=$HOME/.local/lib/onnos-klavier; bin=$HOME/.local/bin
if [ "$hier" != "$(readlink -f "$ziel" || :)" ]; then
  # Erst alles daneben, dann tauschen: Bricht es ab, ist die alte Fassung noch ganz
  mkdir -p "$HOME/.local/lib"; rm -rf "$ziel.neu" "$ziel.alt"; cp -R "$hier" "$ziel.neu"; if [ -e "$ziel" ]; then mv "$ziel" "$ziel.alt"; fi; mv "$ziel.neu" "$ziel"; rm -rf "$ziel.alt"
fi
chmod 755 "$ziel/onnos-klavier" "$ziel/einrichten.sh" "$ziel/entfernen.sh"
mkdir -p "$bin" "$daten/applications"; ln -sfn "$ziel/onnos-klavier" "$bin/onnos-klavier"
for g in 192x192 512x512; do mkdir -p "$daten/icons/hicolor/$g/apps"; cp "$ziel/symbole/$g.png" "$daten/icons/hicolor/$g/apps/onnos-klavier.png"; done
mkdir -p "$daten/icons/hicolor/scalable/apps"; cp "$ziel/symbole/onnos-klavier.svg" "$daten/icons/hicolor/scalable/apps/onnos-klavier.svg"
# In „Exec“ gelten eigene Regeln für Sonderzeichen im Pfad: erst die der Anführungszeichen, dann die der Datei selbst
pfad=$(printf '%s' "$ziel/onnos-klavier" | sed -e 's/[\\"`$]/\\&/g' -e 's/\\/\\\\/g' -e 's/%/%%/g')
while IFS= read -r z || [ -n "$z" ]; do case $z in Exec=*) printf 'Exec="%s"\n' "$pfad" ;; *) printf '%s\n' "$z" ;; esac; done < "$ziel/onnos-klavier.desktop" > "$daten/applications/onnos-klavier.desktop"
if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q "$daten/applications" || :; fi
sag 'Fertig. Onnos Klavier steht jetzt im Startmenü. Entfernen: ~/.local/lib/onnos-klavier/entfernen.sh' 'Done. Onno’s Piano is in your applications menu now. To remove it: ~/.local/lib/onnos-klavier/entfernen.sh'
