#!/bin/bash
# Baut das Programm für den Mac. Braucht einen Mac mit Xcode (ab 26) und eine fertige app/web/, siehe LIES.md
#   app/mac/bau.sh fertig      build/Onnos Klavier.app für Apple-Chips und Intel, dazu build/Onnos-Klavier-Mac.dmg
#   app/mac/bau.sh pruefung    build/pruefung/Onnos Klavier.app nur für diesen Rechner, mit den Haken für pruefung/pruefe.py und eigener Kennung
#   app/mac/bau.sh signiere <Programm.app>
# FASSUNG, NUMMER: sonst aus app/werte.json. SIGNATUR: Name des Zertifikats „Developer ID Application: …“, sonst ohne Konto (ad hoc)
set -euo pipefail
O="$(cd "$(dirname "$0")" && pwd)"; I="$O/../ios/App"; B="$O/build"; SIGNATUR="${SIGNATUR:-}"
wert() { python3 -c 'import json, sys; print(json.load(open(sys.argv[1], encoding="utf-8"))[sys.argv[2]])' "$O/../werte.json" "$1"; }
FASSUNG="${FASSUNG:-$(wert fassung)}"; NUMMER="${NUMMER:-$(wert nummer)}"; NAME="$(wert name)"

signiere() { # Ohne Konto gilt als Ausweis nur die Kennung. Sonst wäre jede neue Fassung für macOS ein fremdes Programm, das an den alten Spielstand will
  local k; k="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$1/Contents/Info.plist")"; xattr -cr "$1"
  if [ -n "$SIGNATUR" ]; then codesign --force --options runtime --timestamp --entitlements "$O/Rechte.entitlements" --sign "$SIGNATUR" "$1"
  else codesign --force --options runtime --timestamp=none --entitlements "$O/Rechte.entitlements" --requirements "=designated => identifier \"$k\"" --sign - "$1"; fi
  codesign --verify --deep --strict --verbose=2 "$1"
}
uebersetze() { # <Ziel> <arm64|x86_64> [weitere Schalter]
  local z="$1" a="$2"; shift 2
  xcrun --sdk macosx swiftc -O -whole-module-optimization -swift-version 5 -parse-as-library -module-name OnnosKlavier -target "$a-apple-macos13.3" ${@+"$@"} -o "$z" \
    "$O"/App/*.swift "$I/Bereich.swift" "$I/Midi.swift" "$I/UmpZerleger.swift" "$I/Webdateien.swift" "$I/Werte.swift"
}
angaben() { # Womit gebaut wurde. Danach fragt der Mac App Store
  local v; v="$(xcrun --sdk macosx --show-sdk-version)"; export DTPlatformName=macosx DTPlatformVersion="$v" DTSDKName="macosx$v" DTSDKBuild BuildMachineOSBuild DTXcodeBuild DTXcode
  DTSDKBuild="$(xcrun --sdk macosx --show-sdk-build-version)"; BuildMachineOSBuild="$(sw_vers -buildVersion)"; DTXcodeBuild="$(xcodebuild -version | awk '/Build version/ { print $3 }')"
  DTXcode="$(xcodebuild -version | awk '/^Xcode/ { split($2, t, "."); printf "%02d%d%d", t[1], t[2], t[3] }')"
}

case "${1:-fertig}" in
signiere) signiere "$2" ;;
pruefung)
  mkdir -p "$B/pruefung"; uebersetze "$B/pruefung/roh" "$(uname -m)" -D PRUEFUNG
  python3 "$O/buendel.py" "$B/pruefung/$NAME.app" "$B/pruefung/roh" "$FASSUNG" "$NUMMER" .pruefung; signiere "$B/pruefung/$NAME.app" ;;
fertig)
  mkdir -p "$B"; angaben; for a in arm64 x86_64; do uebersetze "$B/roh-$a" "$a"; done; lipo -create -output "$B/roh" "$B/roh-arm64" "$B/roh-x86_64"; lipo -info "$B/roh"
  # Nichts aus der Prüffassung darf hinaus
  if strings -a "$B/roh" | grep -E "ONNO_PRUEF|GESICHERT"; then echo "Prüfteile im Programm"; exit 1; fi
  P="$B/$NAME.app"; python3 "$O/buendel.py" "$P" "$B/roh" "$FASSUNG" "$NUMMER"; signiere "$P"
  D="$B/bild"; rm -rf "$D"; mkdir -p "$D"; ditto "$P" "$D/$NAME.app"; ln -s /Applications "$D/Applications"
  if [ -z "$SIGNATUR" ]; then cp "$O/Zuerst lesen.txt" "$D/Zuerst lesen · Read first.txt"; fi
  Z="$B/Onnos-Klavier-Mac.dmg"; rm -f "$Z"
  for n in 1 2 3; do hdiutil create -volname "$NAME" -srcfolder "$D" -fs HFS+ -format ULFO -ov "$Z" && break; [ "$n" = 3 ] && exit 1; sleep 5; done # „Resource busy“ kommt auf GitHub vor
  rm -rf "$D"; if [ -n "$SIGNATUR" ]; then codesign --force --timestamp --sign "$SIGNATUR" "$Z"; fi
  hdiutil verify -quiet "$Z"; ls -l "$Z" ;;
*) echo "bau.sh fertig | pruefung | signiere <Programm.app>"; exit 2 ;;
esac
