#!/bin/bash
# Bauschritt bei Vercel (siehe vercel.json). Das .NET-SDK fehlt dort und wird von Microsoft geholt
set -e; cd "$(dirname "$0")/.."
if ! command -v dotnet >/dev/null || ! dotnet --list-sdks | grep -q '^10\.'; then
  curl -fsSL --retry 3 https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh; bash /tmp/dotnet-install.sh --channel 10.0 --install-dir /tmp/dotnet --no-path; export DOTNET_ROOT=/tmp/dotnet PATH="/tmp/dotnet:$PATH"
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# Die Vorschau zum Ausprobieren nimmt die öffentlichen Angaben der echten Seite, sonst fehlen dort Konto und Teilen
if [ "$VERCEL_ENV" = preview ] && [ "$VERCEL_GIT_COMMIT_REF" = studio-gross ] && [ -z "$KONTO_ADRESSE" ]; then export KONTO_VON=https://onnos-piano.vercel.app; fi
echo ".NET $(dotnet --version)"
# Vorübersetzt läuft das Programm im Browser um ein Mehrfaches schneller. Klappt das Werkzeug dafür nicht, geht die Seite trotzdem online, nur langsamer
if [ "${AOT:-1}" = 1 ]; then if dotnet workload install wasm-tools --skip-manifest-update >/tmp/werkzeug.txt 2>&1; then export AOT=1; else echo 'ACHTUNG: wasm-tools ließ sich nicht holen, das Programm wird langsamer'; tail -5 /tmp/werkzeug.txt; export AOT=0; fi; fi
if [ "$AOT" = 1 ]; then python3 netz/bau.py && exit 0; echo 'ACHTUNG: Vorübersetzen ging nicht, jetzt ohne'; rm -rf fertig; fi
AOT=0 python3 netz/bau.py
