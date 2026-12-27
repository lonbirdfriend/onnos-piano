#!/bin/sh
# Startet Onnos Klavier. Starts Onno’s Piano.
hier=$(dirname "$(readlink -f "$0")")
if ! command -v python3 >/dev/null 2>&1; then echo "Onnos Klavier braucht Python 3. Onno’s Piano needs Python 3." >&2; exit 1; fi
exec python3 -I "$hier/onnos-klavier.py" "$@"
