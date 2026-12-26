#!/bin/bash
# Alles, was ohne Lautsprecher und ohne Zuschauer zu prüfen ist: werkzeug/pruefen.sh <Programmordner> <Ergebnisordner>
# Läuft so auf GitHub und in Git Bash. Geprüft wird eine Kopie mit nur zwei Klangdateien: Mehr holt GitHub nicht, und der echte Ordner kommt danach in den Installer.
prog=$(cd "$1" && pwd) || exit 2; mkdir -p "$2"; aus=$(cd "$2" && pwd); kopie=$(mktemp -d) || exit 2; trap 'rm -rf "$kopie"' EXIT; fehler=0
( cd "$prog" && tar -cf - --exclude=./klaenge . ) | tar -xf - -C "$kopie"; mkdir "$kopie/klaenge"; cp "$prog"/klaenge/{GeneralUser-GS,fluegel}.sf[23] "$kopie/klaenge/" || exit 2; cd "$kopie" || exit 2
win() { cygpath -w "$1"; }
schlecht() { fehler=1; echo "FEHLGESCHLAGEN: $1"; [ -n "$GITHUB_ACTIONS" ] && echo "::error::$1"; }
lauf() { local name=$1; shift; timeout -k 10 600 ./Klavier.exe "$@"; local c=$?; [ $c = 0 ] || schlecht "$name, Code $c"; return $c; }

lauf 'Liedtexte' --texte "$(win "$aus/texte.txt")" || grep '^FEHLER' "$aus/texte.txt"
for f in daten/lektionen/*.txt; do b="$aus/lektionen-$(basename "$f")"; lauf "Lektionen $f" --lektionen "$(win "$f")" "$(win "$b")"; echo "$f: $(head -5 "$b")"; done
lauf 'Studiopakete' --pakete 'daten\studio' "$(win "$aus/pakete.txt")"; head -1 "$aus/pakete.txt"; grep '^FEHLER' "$aus/pakete.txt"
mkdir "$aus/erststart"; lauf 'Erster und zweiter Start' --erststart "$(win "$aus/erststart")"; grep -h '^FEHLER' "$aus"/erststart/ergebnis*.txt

export KLAVIER_STUMM=1
for g in anfang start spiel singen rechts stimme suche verstecke leben teilen; do
  mkdir -p "$aus/$g"; KLAVIER_NUR=$g lauf "Selbsttest $g" --oberflaeche "$(win "$aus/$g")" 1366 730; echo "$g: $(grep '^Summe' "$aus/$g/ergebnis.txt")"; grep -E '^(FEHLER|--)' "$aus/$g/ergebnis.txt"
done
exit $fehler
