#!/bin/bash
# buehne.sh <arbeitsbaum> [nurbau]   baut das Programm aus <arbeitsbaum> in <arbeitsbaum>/ausgabe/b (Probefassung mit Selbsttest).
# Mit BUEHNE=<ordner> davor landet alles in <ordner>/ausgabe/b, dann heißt es danach auch pruefe.sh <ordner> …
# Klänge sind Hardlinks (kosten keinen Platz, NIE verändern). Sie kommen aus klaenge (große, sf2) oder, wenn es den Ordner nicht gibt, aus klaenge-klein (sf3). Meldet „gebaut“ oder die Übersetzungsfehler.
B="$(cd "${1:-.}" && pwd)"; Z="${BUEHNE:-$B}/ausgabe/b"; mkdir -p "$Z/klaenge"; NET="/c/Windows/Microsoft.NET/Framework64/v4.0.30319"; W="$(cygpath -w /c/Windows/Microsoft.NET/Framework64/v4.0.30319)"
H="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
# In einem zweiten Arbeitsbaum fehlen die Klänge, dann gelten die aus dem Hauptordner
if [ ! -d "$H/klaenge" ] && [ ! -d "$H/klaenge-klein" ]; then G="$(git -C "$H" rev-parse --path-format=absolute --git-common-dir 2>/dev/null)" && H="$(cd "$(dirname "$(cygpath -u "$G")")" && pwd)"; fi
if [ "$2" != nurbau ]; then mkdir -p "$Z/daten/studio"; cp -rul "$H/inhalt/daten/studio/klaenge" "$Z/daten/studio/" 2>/dev/null; [ -d "$H/inhalt/daten/studio/klaenge" ] || { mkdir -p "$Z/daten/studio/klaenge"; cp -rul "$H/klaenge-klein/studio/." "$Z/daten/studio/klaenge/"; }; cp -ru --remove-destination "$B/inhalt/." "$Z/" 2>&1 | grep -v "are the same file"; (cd "$B/inhalt" && find daten Lieder lizenzen -type f | sort) > "$Z/.soll"; (cd "$Z" && find daten Lieder lizenzen -type f | sort) | comm -13 "$Z/.soll" - | grep -v 'dateien.txt\|^daten/studio/klaenge/\|^Lieder/Eigene Songs/' | while read -r f; do rm -f "$Z/$f"; done; fi
K="$H/klaenge"; [ -d "$K" ] || K="$H/klaenge-klein"; for f in "$K"/*.sf[23]; do n="$Z/klaenge/$(basename "$f")"; [ -e "$n" ] || cp -l "$f" "$n"; done
cd "$B/quelltext" && MSYS_NO_PATHCONV=1 "$NET/csc.exe" -nologo -nowarn:618,649 -utf8output -codepage:65001 -target:winexe -platform:x64 -optimize -define:PROBE -win32icon:klavier.ico "-out:$(cygpath -w "$Z/Klavier.exe")" "-r:$W\\WPF\\PresentationCore.dll" "-r:$W\\WPF\\PresentationFramework.dll" "-r:$W\\WPF\\WindowsBase.dll" "-r:$W\\WPF\\ReachFramework.dll" "-r:$W\\WPF\\System.Printing.dll" "-r:$W\\System.Xaml.dll" "-r:$W\\Microsoft.VisualBasic.dll" "-r:$W\\System.IO.Compression.dll" *.cs 2>&1 | cut -c1-300 | sort -u | head -20
[ "${PIPESTATUS[0]}" = 0 ] && echo gebaut
