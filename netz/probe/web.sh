#!/bin/bash
# web.sh [tor]   Die echte Spielseite (/spielen/) samt Konto auf dem Prüfstand, nur die .NET-Laufzeit ist durch eine Leitung ersetzt (probe/leitung). Vorher bauen: dotnet build in netz/probe
H="$(cd "$(dirname "$0")/../.." && pwd -W)"; P="$(cygpath "$TEMP")/onno-pruefstand"; T=${1:-8790}; R=$P/web$T; Z=$P/satzweb$T; rm -rf "${R:?}" "${Z:?}"; mkdir -p "$R/raum" "$R/w/spielen"; cp -r "${BIN:-$P/bin/Debug/net10.0}" "$Z"; cp -r "$P/lauf/." "$R/raum/"; rm -rf "$R/raum/Eigenes"
W="$(cygpath -m "$R")"; mkdir -p "$R/w/konto"; [ -n "$EINST" ] && printf %s "$EINST" > "$R/w/konto/einstellungen.json"
trap 'rm -rf "${R:?}" "${Z:?}"' EXIT
# Reihenfolge: eigene Ordner zuerst. /spielen/x -> netz/spielen/x, netz/seite/x, probe/leitung/x, paket/x
PFADE="$W/w;spielen=$H/netz/spielen;spielen=$H/netz/seite;spielen=$H/netz/probe/leitung;spielen=$(cygpath -m "$P/paket");$H/webseite;$H/netz"
while true; do "$Z/Pruefstand.exe" $T "$PFADE" "$W/raum" ${EINMAL:+einmal}; [ $? = 3 ] || break; rm -rf "$R/raum/Eigenes"; done
