#!/bin/bash
# selbst.sh <gruppe> [de|en] [tor]   Selbsttest des Programms auf der Hülle: gezeichnet wird im Browser (Edge ohne Fenster), gerechnet im Prüfstand. Vorher bauen: dotnet build -p:Selbst=1
H="$(cd "$(dirname "$0")/../.." && pwd -W)"; P="$(cygpath "$TEMP")/onno-pruefstand"; G=$1; L=${2:-de}; T=${3:-8800}; O=$P/ergebnis/$G-$L; R=$P/raum$T; rm -rf "${O:?}"; mkdir -p "$O" "$R"; cp -r "$P/lauf/." "$R/"
export KNIPS_AUS="$(cygpath -m "$O")/edge"; KLAVIER_SPRACHE=$L KLAVIER_NUR=$G DOTNET_TieredPGO=1 "${SATZ:-$P/selbst/bin/Debug/net10.0}/Selbsttest.exe" $T "$H/netz/seite;$(cygpath -m "$R");$(cygpath -m "$P/paket");$H/netz" "$(cygpath -m "$R")" einmal --oberflaeche "$(cygpath -m "$O")" 1366 730 > "$O/ausgabe.txt" 2>&1 & N=$!; sleep 1.5
TOR=$T timeout ${FRIST:-100} node "$H/webseite/werkzeug/knips.mjs" "$H/netz/probe/selbst.mjs" > "$O/browser.txt" 2>&1; kill $N 2>/dev/null; wait $N 2>/dev/null; rm -rf "${R:?}"
[ -s "$O/ergebnis.txt" ] || { echo "$G $L: KEIN ERGEBNIS"; tail -c 1500 "$O/ausgabe.txt"; head -c 600 "$O/browser.txt"; exit 1; }
echo "$G $L: $(grep -c ^ok "$O/ergebnis.txt") ok, $(grep -c "FEHLER  " "$O/ergebnis.txt") Fehler"; sed "1s/^\xEF\xBB\xBF//" "$O/ergebnis.txt" | grep ^FEHLER -A2 | grep "^FEHLER\|^   at" | cut -c1-260 | head -${ZEILEN:-12}
