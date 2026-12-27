# Stellt den Programmordner und das Paket für die Selbstaktualisierung zusammen. Vorher bauen.ps1 laufen lassen.
# Aufruf: packen.ps1 -Fassung 1.2 -Quelle besitzer/projekt [-Veroeffentlichen] [-MitKonto]     Die kleinen Klänge müssen in "klaenge-klein" liegen (werkzeug\klaenge-klein.py), sonst kommen die großen aus "klaenge" hinein. Beide sind zu groß für Git.
# Quelle ist das GitHub-Projekt, in dessen Releases neue Fassungen liegen. Name, Anschrift, Kontakt und Adressen kommen aus inhalt\daten\kauf.txt.
# Fehlt eine Angabe, warnt das Skript. Mit -Veroeffentlichen bricht es dann ab, ebenso bei allem, was pruefe-paket.ps1 beanstandet.
param([Parameter(Mandatory)][ValidatePattern('^\d+(\.\d+){1,3}$')][string]$Fassung, [ValidatePattern('^$|^[\w.-]+/[\w.-]+$')][string]$Quelle = '', [switch]$Veroeffentlichen, [switch]$MitKonto)
$ErrorActionPreference = 'Stop'; $wurzel = Split-Path $PSScriptRoot; $aus = Join-Path $wurzel 'ausgabe'; $prog = Join-Path $aus 'programm'; . (Join-Path $PSScriptRoot 'festes.ps1')
$bau = Lies-Bau "$aus\Klavier.exe"; if ($bau.Fassung -ne $Fassung) { throw "Klavier.exe ist Fassung $($bau.Fassung), gepackt werden soll $Fassung. Erst bauen.ps1 -Fassung $Fassung ausführen." }
if ($bau.Store) { $Quelle = '' } # den Nachschub liefert der Store

# ---------- Angaben, die nur der Anbieter machen kann ----------
$daten = Join-Path $wurzel 'inhalt\daten'; $braucht = 'anbieter', 'anschrift', 'kontakt', 'webseite', 'projekt', 'quellen', 'kaffee'; $projekt = if ($Quelle) { "https://github.com/$Quelle" } else { '' } # gilt, wenn projekt= leer ist
$fehlt = @($braucht | Where-Object { -not (Hole-Angabe $daten $_) -and -not ($_ -eq 'projekt' -and $projekt) } | ForEach-Object { "$_= in daten\kauf.txt" })
if (-not $bau.Store) { if (-not $Quelle) { $fehlt += '-Quelle, das GitHub-Projekt mit den Releases' }; if (-not ((Lies-Zeilen "$daten\update.txt") -match '^schluessel=.{40,}')) { $fehlt += 'öffentlicher Schlüssel in daten\update.txt (schluessel-anlegen.ps1)' } }
foreach ($f in $fehlt) { Write-Warning "Noch leer: $f" }; if ($fehlt -and $Veroeffentlichen) { throw "Nicht veröffentlichbar, $($fehlt.Count) Angaben fehlen." }

# ---------- Inhalt ----------
if (Test-Path $prog) { Remove-Item -Recurse -Force $prog }; New-Item -ItemType Directory -Force $prog | Out-Null
Copy-Item -Recurse (Join-Path $wurzel 'inhalt\*') $prog; $klein = Join-Path $wurzel 'klaenge-klein'
# Im Projekt liegen nur die kleinen Studio-Klänge. Liegen die großen WAV-Dateien auch da, muss es zu jeder eine kleine geben
$st = "$prog\daten\studio\klaenge"; if (Test-Path "$klein\studio") {
    foreach ($w in @(Get-ChildItem $st -Recurse -Filter *.wav -ErrorAction SilentlyContinue)) { $n = Join-Path "$klein\studio" $w.FullName.Substring($st.Length + 1); if (-not ('.ogg', '.flac' | Where-Object { Test-Path ([IO.Path]::ChangeExtension($n, $_)) })) { throw "Kleiner Klang fehlt: $n (werkzeug\klaenge-klein.py laufen lassen)" } }
    if (Test-Path $st) { Remove-Item -Recurse -Force $st }; New-Item -ItemType Directory -Force $st | Out-Null; Copy-Item -Recurse "$klein\studio\*" $st -Exclude .gitignore }
Copy-Item (Join-Path $aus 'Klavier.exe') $prog; foreach ($n in 'Onno geht spazieren.scr', 'Onno Goes for a Walk.scr') { Copy-Item (Join-Path $aus 'Schoner.scr') (Join-Path $prog $n) }
# Was in der exe steckt, liegt nicht noch einmal offen daneben
$still = Hole-Stille (Join-Path $wurzel 'quelltext')
# Kommentare braucht das Programm nur in zwei Fällen: "# aufbau:" im Studio und die Herkunft unter den Liedtexten (daten\texte). Dazu die Anleitung oben in den Dateien, die man ergänzen darf
foreach ($f in Get-ChildItem "$prog\daten" -Recurse -File -Filter *.txt | Where-Object { $_.FullName -notlike "$prog\daten\texte\*" }) {
    $r = $f.FullName.Substring("$prog\daten\".Length).Replace('\', '/'); $offen = $f.Name -in 'witze.txt', 'onno.txt', 'wissen.txt'; $kopf = $true; $weg = 0
    $neu = foreach ($z in [IO.File]::ReadAllLines($f.FullName, $utf8)) {
        if ($z.TrimStart().StartsWith('#')) { if (($offen -and $kopf) -or ($r -like 'studio/*' -and $z -match '^\s*#\s*aufbau:')) { $z } else { $weg++ }; continue }; if ($z.Trim()) { $kopf = $false }
        if (($f.Name -eq 'onno.txt' -and (Ist-Spruch $z)) -or ($r -like 'en/worte/*' -and (Ist-Still $z $still))) { $weg++; continue }; $z }
    if ($weg) { [IO.File]::WriteAllText($f.FullName, ((@($neu) -join "`n").Trim("`n") + "`n"), $utf8) } }
[IO.File]::WriteAllText("$prog\daten\fassung.txt", "$Fassung`n", $utf8)
$u = [regex]::Replace([IO.File]::ReadAllText("$prog\daten\update.txt"), '(?m)^quelle=.*$', "quelle=$Quelle"); [IO.File]::WriteAllText("$prog\daten\update.txt", $u, $utf8)
if ($projekt -and -not (Hole-Angabe $daten 'projekt')) { $u = [regex]::Replace([IO.File]::ReadAllText("$prog\daten\kauf.txt"), '(?m)^projekt=.*$', "projekt=$projekt"); [IO.File]::WriteAllText("$prog\daten\kauf.txt", $u, $utf8) }
# Konto und Board: Die Adresse und den öffentlichen Schlüssel von Supabase gibt die Webseite selbst heraus (konto/einstellungen.json). So stehen sie nirgends im Projekt. Nur beim Veröffentlichen oder mit -MitKonto: Wer das Projekt selbst baut, soll nicht ungefragt an unserer Datenbank hängen
$seite = ((Lies-Zeilen "$daten\online.txt") -match '^seite=https://') -replace '^seite=', '' | Select-Object -First 1
if ($seite -and ($Veroeffentlichen -or $MitKonto) -and -not ((Lies-Zeilen "$daten\online.txt") -match '^konto_schluessel=.')) { try { [Net.ServicePointManager]::SecurityProtocol = 'Tls12'; $k = (Invoke-WebRequest "$seite/konto/einstellungen.json" -UseBasicParsing -TimeoutSec 30).Content | ConvertFrom-Json
        if ($k.adresse -notmatch '^https://[a-z0-9.-]+$' -or $k.schluessel -notmatch '^sb_publishable_[\w-]+$') { throw 'die Seite nennt kein eingerichtetes Konto' }
        $u = [regex]::Replace([regex]::Replace([IO.File]::ReadAllText("$prog\daten\online.txt"), '(?m)^konto_adresse=.*$', "konto_adresse=$($k.adresse)"), '(?m)^konto_schluessel=.*$', "konto_schluessel=$($k.schluessel)"); [IO.File]::WriteAllText("$prog\daten\online.txt", $u, $utf8); Write-Host "Konto: $($k.adresse)"
    } catch { if ($Veroeffentlichen) { throw "Konto nicht eingetragen: $_" }; Write-Warning "Programm ohne Konto: $_" } }

# ---------- Texte: {name} einsetzen, {nur suche} … {ende} auswählen. Dieselben Regeln wie in Rechtstexte.cs ----------
$gilt = @(if ($Quelle) { 'suche' } else { 'ohnesuche' }) + $(if ($bau.Store) { 'store' } else { 'direkt' }); $bom = New-Object Text.UTF8Encoding $true; $eigene = 'Bedingungen', 'Terms', 'Datenschutz', 'Privacy', 'Sicherheit', 'Security', 'Fremdteile', 'Third-Party'
foreach ($f in @("$prog\LIESMICH.txt", "$prog\README.txt") + ($eigene | ForEach-Object { "$prog\lizenzen\$_.txt" })) {
    $en = (Split-Path $f -Leaf) -in 'README.txt', 'Terms.txt', 'Privacy.txt', 'Security.txt', 'Third-Party.txt'; $t = [IO.File]::ReadAllText($f, $utf8)
    $t = [regex]::Replace($t, '(?ms)^\{nur (\w+)\}\r?\n(.*?)^\{ende\}\r?\n?', { param($m) if ($gilt -contains $m.Groups[1].Value) { $m.Groups[2].Value } else { '' } }); $t = [regex]::Replace($t, '(\r?\n){3,}', "`r`n`r`n")
    $t = [regex]::Replace($t, '\{(\w+)\}', { param($m) $n = $m.Groups[1].Value; if ($n -eq 'fassung') { return $Fassung }; $v = if ($en) { Hole-Angabe $daten "${n}_en" }; if (-not $v) { $v = Hole-Angabe $daten $n }; if (-not $v -and $n -eq 'projekt') { $v = $projekt }; if ($v) { $v } elseif ($en) { "[$n to follow]" } else { "[$n folgt]" } })
    [IO.File]::WriteAllText($f, $t, $bom) }

# Liste aller Dateien mit Prüfsumme: Daran erkennt eine neue Fassung, was jemand selbst geändert hat und was weg kann
$zeilen = Get-ChildItem $prog -Recurse -File | Where-Object { $_.Name -ne 'dateien.txt' } | Sort-Object FullName | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash + '|' + $_.FullName.Substring($prog.Length + 1).Replace('\', '/') }
[IO.File]::WriteAllText("$prog\daten\dateien.txt", ($zeilen -join "`n") + "`n", $utf8)
# Klänge ändern sich selten. Ins Aktualisierungspaket kommen nur neue und geänderte, siehe unten
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = Join-Path $aus 'aktualisierung.zip'; if (Test-Path $zip) { Remove-Item $zip }
if (-not $bau.Store) { $z = [IO.Compression.ZipFile]::Open($zip, 'Create'); try { Get-ChildItem $prog -Recurse -File | ForEach-Object { $n = $_.FullName.Substring($prog.Length + 1).Replace('\', '/'); [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $n, 'Optimal') } } finally { $z.Dispose() } }
$kl = Join-Path $wurzel 'klaenge'; $namen = [IO.File]::ReadAllLines("$prog\daten\instrumente.txt") | Where-Object { $_ -match '\|klaenge/([^|]+)\.sf2\|' } | ForEach-Object { $matches[1] } | Sort-Object -Unique
if (Test-Path "$klein\*.sf3") { New-Item -ItemType Directory -Force "$prog\klaenge" | Out-Null; foreach ($n in $namen) { if (-not (Test-Path "$klein\$n.sf3")) { throw "Kleiner Klang fehlt: $n.sf3 (werkzeug\klaenge-klein.py laufen lassen)" }; Copy-Item "$klein\$n.sf3" "$prog\klaenge" } }
elseif (Test-Path $kl) { Write-Warning 'Ordner klaenge-klein fehlt: Das Paket bekommt die großen Klänge und wird riesig.'; Copy-Item -Recurse $kl $prog } else { Write-Warning 'Ordner klaenge fehlt: Der Programmordner hat keine Klänge.' }

# Wer das Programm schon hat, bekommt neue und bessere Klänge nur über dieses Paket. Verglichen wird mit der ersten Fassung, denn manche überspringen welche
if (-not $bau.Store -and (Test-Path "$klein\grund.txt")) { $grund = Lies-Zeilen "$klein\grund.txt"; $neu = @(Get-ChildItem "$prog\klaenge" -Filter *.sf3 | Where-Object { $grund -notcontains ((Get-FileHash $_.FullName -Algorithm SHA256).Hash + '|' + $_.Name) })
    if ($neu) { $z = [IO.Compression.ZipFile]::Open($zip, 'Update'); try { foreach ($n in $neu) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $n.FullName, "klaenge/$($n.Name)", 'NoCompression') } } finally { $z.Dispose() }; Write-Host "Klänge im Aktualisierungspaket: $(($neu | ForEach-Object Name) -join ', ')" } }

# Zum Schluss prüft ein eigenes Skript den fertigen Ordner und bricht bei jeder Beanstandung ab
& (Join-Path $PSScriptRoot 'pruefe-paket.ps1') -Ordner $prog -Veroeffentlichen:$Veroeffentlichen
