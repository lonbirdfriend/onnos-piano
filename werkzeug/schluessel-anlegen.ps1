# Einmal ausführen: legt das Schlüsselpaar für die Aktualisierungen an.
# Der öffentliche Teil kommt nach inhalt\daten\update.txt, der geheime in eine Datei außerhalb des Projekts.
$ErrorActionPreference = 'Stop'; $ziel = Join-Path $env:USERPROFILE '.geheim\onnos-klavier-produkt-update.xml'; if (Test-Path $ziel) { throw "Es gibt schon einen Schlüssel: $ziel" }
New-Item -ItemType Directory -Force (Split-Path $ziel) | Out-Null; $rsa = New-Object Security.Cryptography.RSACryptoServiceProvider 3072; $rsa.PersistKeyInCsp = $false
$p = $rsa.ExportParameters($false); $oeff = [Convert]::ToBase64String($p.Modulus) + ',' + [Convert]::ToBase64String($p.Exponent)
$f = Join-Path (Split-Path $PSScriptRoot) 'inhalt\daten\update.txt'; $t = [regex]::Replace([IO.File]::ReadAllText($f), '(?m)^schluessel=.*$', "schluessel=$oeff"); $utf8 = New-Object Text.UTF8Encoding $false
[IO.File]::WriteAllText($ziel, $rsa.ToXmlString($true), $utf8); [IO.File]::WriteAllText($f, $t, $utf8)
"Fertig. Den Inhalt von $ziel bei GitHub unter Settings, Secrets and variables, Actions als UPDATE_SCHLUESSEL eintragen."
'Die Datei gut aufheben und niemandem schicken. Geht sie verloren, nehmen ausgelieferte Programme keine neuen Fassungen mehr an.'
