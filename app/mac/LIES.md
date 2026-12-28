# Onnos Klavier für den Mac

Ein eigenes kleines Mac-Programm (Swift, AppKit) um dieselbe Webfassung wie bei den Apps. `Midi`, `UmpZerleger`, `Bereich`, `Webdateien` und `Werte` kommen aus `app/ios/App`, der Rest liegt in `app/mac/App`. Es läuft ab macOS 13.3 auf Apple-Chips und Intel. Eine Xcode-Projektdatei gibt es nicht, `bau.sh` ruft den Übersetzer selbst auf.

```
python3 netz/bau.py && python3 app/bau.py    # app/web/
bash app/mac/bau.sh fertig                   # app/mac/build/Onnos-Klavier-Mac.dmg
```

Auf GitHub baut `app-mac.yml`: auf dem Zweig `app-mac`, von Hand und bei jeder Veröffentlichung. Das dmg hängt dann am Release, der feste Verweis ist `releases/latest/download/Onnos-Klavier-Mac.dmg`.

## Ohne Apple-Konto öffnen

Solange die Geheimnisse unten fehlen, kennt Apple das Programm nicht. Dann geht das erste Öffnen so:

1. dmg öffnen, „Onnos Klavier“ auf „Programme“ ziehen und dort doppelklicken. macOS meldet, dass es das Programm nicht prüfen konnte. „Fertig“ wählen, nicht „In den Papierkorb legen“.
2. Systemeinstellungen > Datenschutz & Sicherheit, nach unten zu „Sicherheit“, „Dennoch öffnen“, Passwort eingeben. Der Knopf steht dort etwa eine Stunde.

Rechtsklick und „Öffnen“ reicht seit macOS 15 nicht mehr. Neuere Fassungen von macOS werden strenger, es gibt Berichte, dass manche solche Programme gar nicht mehr annehmen. Für alle, die sich nicht auskennen, lohnt sich darum die Beglaubigung.

## Mit Apple-Konto: fünf Geheimnisse

Bei GitHub unter Settings > Secrets and variables > Actions > Repository secrets. Sind sie da, unterschreibt und beglaubigt der nächste Lauf von allein.

| Name | Inhalt |
|---|---|
| `MAC_ZERTIFIKAT` | Zertifikat „Developer ID Application“ samt Schlüssel, als p12 in Base64 |
| `MAC_ZERTIFIKAT_KENNWORT` | das Kennwort dieser p12-Datei |
| `ASC_KEY_ID`, `ASC_ISSUER_ID`, `ASC_KEY_P8` | dieselben wie für iOS, siehe `app/ios/APPSTORE.md` |

Das Zertifikat geht auch ohne Mac, in Git Bash. Vorher einen leeren Ordner außerhalb des Projekts anlegen und dorthin wechseln:

```
export MSYS_NO_PATHCONV=1
openssl req -new -newkey rsa:2048 -nodes -keyout mac.key -out mac.csr -subj "/CN=Onnos Klavier"
```

Auf developer.apple.com unter Certificates > „+“ > „Developer ID Application“ > „G2 Sub-CA“ die `mac.csr` hochladen (das darf nur der Inhaber des Kontos) und das Ergebnis als `developerID_application.cer` in den Ordner legen. Dazu `DeveloperIDG2CA.cer` von apple.com/certificateauthority. Dann:

```
openssl x509 -inform der -in developerID_application.cer -out mac.pem
openssl x509 -inform der -in DeveloperIDG2CA.cer -out apple.pem
openssl pkcs12 -export -inkey mac.key -in mac.pem -certfile apple.pem -keypbe PBE-SHA1-3DES -certpbe PBE-SHA1-3DES -macalg sha1 -out mac.p12
base64 -w0 mac.p12 > mac.txt
```

Die alten Verfahren im dritten Befehl müssen sein, neuere liest der Schlüsselbund nicht. Der Inhalt von `mac.txt` ist `MAC_ZERTIFIKAT`. Danach `mac.p12` und das Kennwort sicher aufheben und den Rest löschen. Nichts davon gehört ins Projekt.

Beim Wechsel von der Fassung ohne Konto zur beglaubigten kann macOS einmal fragen, ob das Programm auf seine alten Daten zugreifen darf. „Erlauben“, dann bleibt der Spielstand.

## Prüfen

`pruefung/pruefe.py` startet die Prüffassung: Lädt sie, klingt sie, kommt ein erfundenes CoreMIDI-Keyboard an, wird gesichert, ist der Spielstand nach einer neuen Fassung noch da? Bilder liegen danach im Artefakt `bilder-mac`. Steht etwas länger als 15 Sekunden, liegt dort auch ein `steht-….txt`, in dem steht, woran es hing. Auf GitHub läuft das auf einem Intel-Rechner, denn solche mit Apple-Chip sind dort oft nicht zu haben. Gebaut wird für beide, gestartet nur die Intel-Fassung. Nicht geprüft werden Mikrofon, echtes Bluetooth, Teilen und Anmelden, denn dafür muss jemand klicken.
