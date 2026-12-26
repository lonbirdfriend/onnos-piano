# Unterschreibt ausgabe\aktualisierung.zip. Der geheime Schlüssel kommt aus der Umgebungsvariable UPDATE_SCHLUESSEL (GitHub-Secret).
$ErrorActionPreference = 'Stop'; $aus = Join-Path (Split-Path $PSScriptRoot) 'ausgabe'; $xml = $env:UPDATE_SCHLUESSEL
if (-not $xml) { throw 'Das Secret UPDATE_SCHLUESSEL fehlt.' }
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider; $rsa.PersistKeyInCsp = $false; $rsa.FromXmlString($xml)
$daten = [IO.File]::ReadAllBytes("$aus\aktualisierung.zip"); $sig = $rsa.SignData($daten, 'SHA256')
# Passt der geheime Schlüssel zum öffentlichen im Programm? Sonst nähme niemand die neue Fassung an.
$p = $rsa.ExportParameters($false); $oeff = [Convert]::ToBase64String($p.Modulus) + ',' + [Convert]::ToBase64String($p.Exponent)
if (-not ([IO.File]::ReadAllText("$aus\programm\daten\update.txt") -split "`r?`n" -contains "schluessel=$oeff")) { throw 'Der öffentliche Schlüssel in inhalt\daten\update.txt passt nicht zum Secret.' }
[IO.File]::WriteAllBytes("$aus\aktualisierung.zip.sig", $sig); 'Unterschrieben.'
