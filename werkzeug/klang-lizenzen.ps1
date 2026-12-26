# Packt die Lizenztexte der Klangbänke in ausgabe\klaenge-lizenzen.zip. Das Archiv gehört auf GitHub neben die sf2-Dateien.
$ErrorActionPreference = 'Stop'; $wurzel = Split-Path $PSScriptRoot; $aus = Join-Path $wurzel 'ausgabe'; $q = Join-Path $wurzel 'inhalt\lizenzen'; New-Item -ItemType Directory -Force $aus | Out-Null
Compress-Archive -Force -DestinationPath "$aus\klaenge-lizenzen.zip" -Path "$q\klaenge", "$q\GeneralUser-GS.txt"
@'
Klangbänke für Onnos Klavier. Lizenzen und Urheber je Datei in klaenge-lizenzen.zip. Fast alle sind CC0 (FreePats, die Lagerfeuer-Gitarre von Meta). Ausnahmen:
- fluegel.sf2: YDP Grand Piano, CC BY 3.0 (https://creativecommons.org/licenses/by/3.0/)
- schlagzeug.sf2: MuldjordKit von Lars Muldjord, CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/)
- GeneralUser-GS.sf2: S. Christian Collins, eigene freie Lizenz (GeneralUser-GS.txt)
'@
