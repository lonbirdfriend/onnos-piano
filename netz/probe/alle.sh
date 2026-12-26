#!/bin/bash
# alle.sh <spuren> <gruppe[:sprache]> …   Selbsttests auf der Hülle, höchstens <spuren> zugleich. Ergebnis je Gruppe in %TEMP%/onno-pruefstand/ergebnis
D="$(dirname "$0")"; n=$1; shift; P="$(cygpath "$TEMP")/onno-pruefstand"; export SATZ="$P/satz$$"; cp -r "${SELBST:-$P/selbst/bin/Debug/net10.0}" "$SATZ"; # eigene Kopie, damit nebenher gebaut werden kann
 i=0; for x in "$@"; do ( while ! mkdir "/tmp/onno-spur$((i % n))" 2>/dev/null; do sleep 1; done; bash "$D/selbst.sh" "${x%%:*}" "$([ "${x#*:}" = "$x" ] && echo de || echo "${x#*:}")" $((8810 + i)); rmdir "/tmp/onno-spur$((i % n))" ) & i=$((i + 1)); done; wait; rm -rf "${SATZ:?}"
