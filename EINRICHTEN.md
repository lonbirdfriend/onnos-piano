# Einmal einrichten

Für alle, die Onnos Klavier selbst veröffentlichen. Zum Bauen und Mitmachen reicht README.md.

Name, Anschrift, Kontakt und Adressen stehen an einer Stelle: `inhalt/daten/kauf.txt`. Von dort kommen sie in die Bedingungen, den Datenschutz, die Anleitungen, das Programm und den Installer. Die Webseite hat ihre eigenen Angaben in `webseite/werte.json`.

1. `inhalt/daten/kauf.txt` ausfüllen. Alles darin ist danach öffentlich. `quellen` ist die Seite mit den Quelltexten von FluidSynth, libsndfile, mpg123 und LAME. Die LGPL verlangt, dass man sie dort bekommt, wo es auch das Programm gibt. Den Release `quellen-1` mit den Archiven legt der Ablauf „Quelltexte“ (`.github/workflows/quellen.yml`) auf Knopfdruck an.
2. `werkzeug\schluessel-anlegen.ps1` ausführen. Der öffentliche Teil landet in `inhalt/daten/update.txt` und kommt ins Projekt. Der geheime Teil landet im Ordner `.geheim` in deinem Benutzerordner und kommt nie ins Projekt. Dieses Programm braucht ein eigenes Schlüsselpaar.
3. Bei GitHub unter Settings, Environments eine Umgebung `release` anlegen. Dort als Secret `UPDATE_SCHLUESSEL` den Inhalt der geheimen Datei eintragen, unter „Deployment branches and tags“ nur Tags `v*` zulassen und dich auf Wunsch als „Required reviewer“ setzen. Dann startet keine Veröffentlichung ohne dein Ja.
4. Unter Settings, Code security „Private vulnerability reporting“ einschalten, darauf verweist SECURITY.md.
5. Unter Settings, Rules die Tags `v*` für alle anderen sperren.
6. Neue Fassung: `git tag v1.2`, dann `git push origin v1.2`. Der Ablauf „Veröffentlichen“ baut, prüft, unterschreibt und legt den Release mit `Onnos-Klavier-Setup.exe` an.

Geht der geheime Schlüssel verloren, nehmen installierte Programme keine neuen Fassungen mehr an. Also gut aufheben. Wer Schreibrechte im Projekt hat, kann Fassungen vorbereiten, die sich bei allen einspielen. Vergib sie nur an Leute, denen du vertraust, und schalte bei GitHub die Anmeldung in zwei Schritten ein.

## Webseite und Browserfassung

1. `webseite/werte.json` ausfüllen: Domain, Adresse des Projekts, Impressum, Angaben für den Datenschutz. Solange etwas Nötiges fehlt, sagt `python webseite/bauen.py` was.
2. Bei Vercel „Add New Project“, dieses Projekt wählen, nichts umstellen, „Deploy“. Den Rest regelt `vercel.json`. Jeder Push auf `main` stellt danach von selbst neu bereit.
3. Anmeldung, Board und „Problem melden“ sind wahlweise. Schritt für Schritt steht es in [netz/konto/EINRICHTEN.md](netz/konto/EINRICHTEN.md). Ohne das läuft alles andere genauso.
4. Zählung wahlweise: Bei Vercel im Projekt unter „Analytics“ einschalten, danach neu bereitstellen. Wer nicht zählen will, leert `zaehlung` in `webseite/werte.json`, dann fehlen Skript und Absatz im Datenschutz. Konto, Board, verschickte Songs und die Apps werden nie gezählt, dafür sorgt `webseite/quelle/zaehlung.js`.

Örtlich bauen: `python netz/bau.py` legt die ganze Seite nach `fertig/`. Mit `--ohne-programm` ohne das Klavier selbst, das braucht dann kein .NET.

## Von Hand bauen

Das geht ohne GitHub-Ablauf, nötig ist nur Inno Setup 6:

    werkzeug\bauen.ps1 -Fassung 1.2
    werkzeug\packen.ps1 -Fassung 1.2 -Quelle besitzer/projekt -Veroeffentlichen
    werkzeug\installer.ps1 -Kompression lzma2/max

Danach liegt `ausgabe\Onnos-Klavier-Setup.exe` bereit. Fürs Aktualisieren aus dem Programm heraus gehören zusätzlich `aktualisierung.zip` und `aktualisierung.zip.sig` an den Release. Die Unterschrift macht `werkzeug\unterschreiben.ps1`, der Schlüssel steht dabei in der Umgebungsvariable `UPDATE_SCHLUESSEL`.

`packen.ps1` warnt, solange Angaben fehlen. Mit `-Veroeffentlichen` bricht es dann ab. Am Ende prüft `pruefe-paket.ps1` den fertigen Ordner auf Quelltext, Geheimnisse, fremde E-Mail-Adressen, Nutzerpfade, gesperrte Namen und fehlende Lizenzen.

Für den Microsoft Store: `bauen.ps1 -Fassung 1.2 -Store`. Diese Fassung sucht nie selbst nach neuen Fassungen, denn das macht der Store. Danach `packen.ps1 -Fassung 1.2` und `store.ps1`, das ergibt `ausgabe\Onnos-Klavier.msix`. Ohne Windows-SDK baut es der Ablauf „Store“ auf GitHub. Alles zum Einreichen steht in `werkzeug/store/STORE.md`.

Zum Verschenken: `werkzeug\persoenlich.ps1` macht aus dem fertigen Programmordner eine Fassung mit eigenem Namen. Aufruf und Beispiel stehen oben im Skript.

## Klänge

Im Projekt liegen die kleinen Klänge (`klaenge-klein`), auch die fürs Studio. Wer die großen Originale hat (`.sf2` im Ordner `klaenge`, `.wav` in `inhalt/daten/studio/klaenge`), macht daraus neue kleine: `python werkzeug/klaenge-klein.py klaenge klaenge-klein --studio inhalt/daten/studio/klaenge` (Python mit numpy, dauert einige Minuten).

## Öffentliches Projekt aus dem Arbeitsstand

`python werkzeug/repo-export.py <leerer Ordner>` legt eine saubere Kopie ohne Git-Geschichte an. Vorher prüft das Skript jede Datei auf private Namen (Liste in `arbeit/sperrliste.txt`, kommt nie mit), Pfade, Schlüssel, E-Mail-Adressen und Größe und bricht bei einem Fund ab. Mit `--pruefen` sieht es nur nach.
