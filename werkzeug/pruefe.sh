#!/bin/bash
# pruefe.sh <arbeitsbaum> <ordnername> [gruppe] [breite hoehe] [de|en]   Selbsttest auf der Bühne: höchstens zwei zugleich auf dem ganzen Rechner und nur bei mindestens 1,7 GB freiem Arbeitsspeicher.
B="$(cd "$1" && pwd)"; T="$B/ausgabe/test/$2"; mkdir -p "$T"; P="$(cygpath -u "$LOCALAPPDATA")/Temp/klavier-platz"; mkdir -p "$P"
for i in $(seq 1 1200); do if [ "$(awk '/^MemFree/{print int($2/1024)}' /proc/meminfo)" -ge 1700 ]; then for n in 1 2; do mkdir "$P/$n" 2>/dev/null && { L="$P/$n"; break 2; }; [ -n "$(find "$P/$n" -maxdepth 0 -mmin +12 2>/dev/null)" ] && rmdir "$P/$n" 2>/dev/null; done; fi; sleep 3; done; [ -n "$L" ] || { echo "kein Platz oder zu wenig Arbeitsspeicher frei, später nochmal"; exit 2; }
cd "$B/ausgabe/b"
# Gruppen „erststart“ und „profilprobe“: der echte Start in einem eigenen leeren Ordner. Dabei laufen zwei Programme (eins wartet auf das andere), darum braucht es beide Plätze
if [ "$3" = erststart ] || [ "$3" = profilprobe ]; then
  M="$P/1"; [ "$L" = "$M" ] && M="$P/2"; for i in $(seq 1 400); do mkdir "$M" 2>/dev/null && break; [ -n "$(find "$M" -maxdepth 0 -mmin +12 2>/dev/null)" ] && rmdir "$M" 2>/dev/null; [ $i = 400 ] && { rmdir "$L"; echo "kein zweiter Platz frei, später nochmal"; exit 2; }; sleep 3; done
  trap 'rmdir "$L" "$M" 2>/dev/null' EXIT; trap 'exit 1' INT TERM; rm -rf "$T/lauf"; mkdir -p "$T/lauf"; KLAVIER_STUMM=1 KLAVIER_SPRACHE=${6:-de} timeout 600 ./Klavier.exe --$3 "$(cygpath -w "$T/lauf")"; c=$?; echo "$2 $3 ${6:-de}: Code $c"; cat "$T"/lauf/ergebnis*.txt "$T/lauf/profilprobe.txt" 2>/dev/null | cut -c1-300; exit $c
fi
# Gruppe „leerlauf“: Rechenzeit in Ruhe auf Startseite, Songs, Studio und verkleinert, je 30 Sekunden
if [ "$3" = leerlauf ]; then trap 'rmdir "$L" 2>/dev/null' EXIT; trap 'exit 1' INT TERM; rm -rf "$T/lauf"; mkdir -p "$T/lauf"; KLAVIER_SPRACHE=${6:-de} timeout 600 ./Klavier.exe --leerlauf "$(cygpath -w "$T/lauf")"; c=$?; echo "$2 $3 ${6:-de}: Code $c"; cat "$T/lauf/ergebnis.txt"; exit $c; fi
KLAVIER_SPRACHE=${6:-de} KLAVIER_NUR=$3 ./Klavier.exe --oberflaeche "$(cygpath -w "$T")" ${4:-1366} ${5:-730} >/dev/null 2>&1 & K=$!; trap 'W=$(cat /proc/$K/winpid 2>/dev/null); [ -n "$W" ] && taskkill //PID $W //T //F >/dev/null 2>&1; rmdir "$L" 2>/dev/null' EXIT INT TERM
( sleep 660; W=$(cat /proc/$K/winpid 2>/dev/null); [ -n "$W" ] && taskkill //PID $W //T //F >/dev/null 2>&1 ) >/dev/null 2>&1 & U=$!; wait $K; kill $U 2>/dev/null
echo "$2 ${3:-alles} ${6:-de}: $(grep -c ^ok "$T/ergebnis.txt") ok"; [ "$(grep -c "^ok\|^FEHLER" "$T/ergebnis.txt")" -gt 0 ] || echo "FEHLER  Gruppe ${3:-alles} enthält keine einzige Prüfung"; grep -v '^ok' "$T/ergebnis.txt" | cut -c1-300 | head -25
