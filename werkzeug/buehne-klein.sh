#!/bin/bash
# buehne-klein.sh <arbeitsbaum> <klaenge-klein>   stellt neben die Bühne eine zweite mit den kleinen Klängen, so wie sie im Paket liegen: <arbeitsbaum>/ausgabe/klein/ausgabe/b
# Vorher buehne.sh laufen lassen. Danach: pruefe.sh <arbeitsbaum>/ausgabe/klein <name> ...   Die kleinen Klänge sind Hardlinks und kosten keinen Platz.
B="$(cd "${1:-.}" && pwd)/ausgabe"; K="$(cd "$2" && pwd)" || exit 1; Z="$B/klein/ausgabe/b"; rm -rf "$Z"; mkdir -p "$Z/klaenge" "$Z/daten/studio/klaenge"
(cd "$B/b" && tar cf - --exclude=./klaenge --exclude=./daten/studio/klaenge .) | (cd "$Z" && tar xf -)
cp -l "$K"/*.sf3 "$Z/klaenge/" && cp -rl "$K/studio/." "$Z/daten/studio/klaenge/" && echo "$(ls "$Z/klaenge" | wc -l) Klänge, $(find "$Z/daten/studio/klaenge" -type f | wc -l) Studio-Klänge"
