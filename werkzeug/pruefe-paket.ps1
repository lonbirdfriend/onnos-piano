# Prüft einen fertigen Programmordner, bevor er hinausgeht. Bricht bei jeder Beanstandung ab.
# Aufruf: pruefe-paket.ps1 [-Ordner ausgabe\programm] [-Sperrliste datei] [-Veroeffentlichen]
# Die Sperrliste (je Zeile ein Name oder regulärer Ausdruck, # = Kommentar) liegt in arbeit\sperrliste.txt und gehört nicht ins Git.
param([string]$Ordner = '', [string]$Sperrliste = '', [switch]$Veroeffentlichen)
$ErrorActionPreference = 'Stop'; $wurzel = Split-Path $PSScriptRoot; . (Join-Path $PSScriptRoot 'festes.ps1'); if (-not $Ordner) { $Ordner = Join-Path $wurzel 'ausgabe\programm' }; $Ordner = (Resolve-Path -LiteralPath $Ordner).Path.TrimEnd('\')
$klagen = New-Object 'Collections.Generic.List[string]'; $hinweise = New-Object 'Collections.Generic.List[string]'; $lat = [Text.Encoding]::GetEncoding(28591); $uni = [Text.Encoding]::Unicode; $daten = Join-Path $Ordner 'daten'
# Wo in einer Ogg- oder FLAC-Datei die Angaben aufhören und der Ton anfängt
function Hole-Vorspann($s) {
    $k = New-Object byte[] ([int][math]::Min(65536, $s.Length)); $s.Position = 0; [void]$s.Read($k, 0, $k.Length); $t = $lat.GetString($k)
    if ($t.StartsWith('fLaC')) { $p = 4; do { $letzter = $k[$p] -band 128; $p += 4 + $k[$p + 1] * 65536 + $k[$p + 2] * 256 + $k[$p + 3] } until ($letzter -or $p + 4 -gt $k.Length); return $p }
    $p = $t.IndexOf("$([char]5)vorbis", [StringComparison]::Ordinal); if ($p -lt 0) { return $s.Length }; $p }
$alle = @(Get-ChildItem -LiteralPath $Ordner -Recurse -File -Force); $kurz = { param($f) $f.FullName.Substring($Ordner.Length + 1).Replace('\', '/') }

# ---------- Was nicht dabei sein darf ----------
$verboten = '.cs', '.pdb', '.ps1', '.py', '.sh', '.iss', '.yml', '.md', '.xml', '.config', '.pfx', '.key', '.pem', '.snk', '.csproj', '.sln', '.log', '.bak', '.neu', '.alt', '.tmp'
foreach ($f in $alle) { if ($f.Extension -in $verboten) { $klagen.Add("Dateiart: $(& $kurz $f)") } }
foreach ($o in 'quelltext', 'werkzeug', '.git', '.github', 'arbeit', 'ausgabe') { if (Test-Path "$Ordner\$o") { $klagen.Add("Ordner $o") } }
foreach ($n in 'daten\name.txt', 'daten\sprache.txt', 'daten\eigene-witze.txt', 'daten\eigene-sprueche.txt') { if (Test-Path "$Ordner\$n") { $klagen.Add("Datei $n") } }

# ---------- Inhalt aller Dateien, als Bytes und als UTF-16 gelesen ----------
$sperr = @(); if (-not $Sperrliste) { $orte = @("$wurzel\arbeit\sperrliste.txt"); $g = & { $ErrorActionPreference = 'Continue'; git -C $wurzel rev-parse --path-format=absolute --git-common-dir 2>$null }; if ($g) { $orte += Join-Path (Split-Path $g) 'arbeit\sperrliste.txt' }; $Sperrliste = $orte | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1 }
if ($Sperrliste) { $sperr = @((Lies-Zeilen $Sperrliste) | Where-Object { $_.Trim() -and -not $_.StartsWith('#') } | ForEach-Object { $_.Trim() }) } else { $t = 'Die Sperrliste arbeit\sperrliste.txt fehlt, Namen sind nicht geprüft.'; if ($Veroeffentlichen -and -not $env:GITHUB_ACTIONS) { $klagen.Add($t) } else { $hinweise.Add($t) } }
$erlaubt = @('anbieter', 'anschrift', 'kontakt', 'webseite', 'quellen', 'projekt', 'kaffee') | ForEach-Object { Hole-Angabe $daten $_; Hole-Angabe $daten "${_}_en" } | Where-Object { $_ }; $kontakt = @((Hole-Angabe $daten 'kontakt'), (Hole-Angabe $daten 'kontakt_en'))
$eigene = 'Bedingungen.txt', 'Terms.txt', 'Datenschutz.txt', 'Privacy.txt', 'Sicherheit.txt', 'Security.txt'
$pfad = [regex]'(?i)[a-z]:[\\/]+(users|benutzer|dokumente)[\\/]|[\\/]users[\\/]\w|appdata[\\/]local[\\/]temp'; $geheim = [regex]'(?i)<RSAKeyValue>|<(P|Q|DP|DQ|InverseQ|D)>[A-Za-z0-9+/=]{40,}|BEGIN [A-Z ]*PRIVATE KEY|\bghp_[A-Za-z0-9]{20,}|github_pat_|\bAKIA[0-9A-Z]{16}|\bsk-[A-Za-z0-9_-]{20,}|UPDATE_SCHLUESSEL|xox[abp]-|glpat-'; $post = [regex]'(?i)\b[\w.+-]+@[a-z0-9-]+(\.[a-z0-9-]+)*\.[a-z]{2,}\b'; $namen = if ($sperr) { [regex]('(?i)' + ($sperr -join '|')) }; $platz = [regex]'\{(nur \w+|ende|anbieter|anschrift|kontakt|webseite|quellen|projekt|fassung)\}'
foreach ($f in $alle) {
    $n = & $kurz $f; $s = [IO.File]::Open($f.FullName, 'Open', 'Read', 'ReadWrite') # bei Klängen nur die Angaben vorn und hinten. In den Tönen selbst ergeben drei Buchstaben leicht einmal ein Wort
    try { $w = New-Object byte[] 8; $stelle = { param($wo) $s.Position = $wo; [void]$s.Read($w, 0, 8); [long][BitConverter]::ToUInt32($w, 4) + 8 }
        $stuecke = New-Object Collections.ArrayList; if ($f.Extension -in '.sf2', '.sf3') { $i = 12 + (& $stelle 12); $j = $i + (& $stelle $i); [void]$stuecke.Add(@(0, $i)); [void]$stuecke.Add(@($j, $s.Length)) } elseif ($f.Extension -eq '.wav') { [void]$stuecke.Add(@(0, 4096)); [void]$stuecke.Add(@([math]::Max(0, $s.Length - 4096), $s.Length)) }
        elseif ($f.Extension -in '.ogg', '.flac') { [void]$stuecke.Add(@(0, (Hole-Vorspann $s))) } else { [void]$stuecke.Add(@(0, $s.Length)) }
        $m = New-Object IO.MemoryStream; foreach ($x in $stuecke) { $s.Position = $x[0]; $lang = [int]([math]::Min($x[1], $s.Length) - $x[0]); $b = New-Object byte[] $lang; $da = 0; while ($da -lt $lang) { $k = $s.Read($b, $da, $lang - $da); if ($k -le 0) { break }; $da += $k }; $m.Write($b, 0, $lang) }; $b = $m.ToArray(); $lang = $b.Length } finally { $s.Dispose() }
    $text = $f.Extension -in '.txt', '.song', '.loop'; $lesarten = if ($text) { , $utf8.GetString($b) } elseif ($f.Extension -in '.exe', '.scr', '.dll') { $lat.GetString($b), $uni.GetString($b), $(if ($lang -gt 1) { $uni.GetString($b, 1, $lang - 1) }) } else { , $lat.GetString($b) }
    $fremd = $n -like 'motor/*' -or ($n -like 'lizenzen/*' -and $f.Name -notin $eigene) -or $n -like 'klaenge/*'
    foreach ($t in @($f.FullName.Substring($Ordner.Length)) + $lesarten) { if (-not $t) { continue }; foreach ($e in $erlaubt) { $t = $t.Replace($e, '') }
        $m = $pfad.Match($t); if ($m.Success) { $klagen.Add("Nutzerpfad in ${n}: $($m.Value)") }; $m = $geheim.Match($t); if ($m.Success) { $klagen.Add("Geheimnis in ${n}: $($m.Value.Substring(0, [math]::Min(14, $m.Length)))…") }
        if ($namen) { $m = $namen.Match($t); if ($m.Success) { $klagen.Add("Sperrliste, Eintrag passt in $n") } }
        if (-not $fremd -and ($text -or $f.Extension -in '.exe', '.scr')) { foreach ($m in $post.Matches($t)) { if ($m.Value -notin $kontakt) { $klagen.Add("E-Mail-Adresse in ${n}: $($m.Value)") } }; $m = $platz.Match($t); if ($m.Success) { $klagen.Add("Platzhalter in ${n}: $($m.Value)") } } } }

# ---------- Die exe: Auslieferungsbau ohne Tests, Angaben gesetzt ----------
$bau = Lies-Bau "$Ordner\Klavier.exe"; $exe = [IO.File]::ReadAllBytes("$Ordner\Klavier.exe"); $u = $uni.GetString($exe) + $uni.GetString($exe, 1, $exe.Length - 1)
foreach ($x in '--oberflaeche', '--klangtest', '--kram', '--lektionen', '--tempo', '--film', '--naehte', '--kosten', '--sprung', '--erststart', 'KLAVIER_STUMM', 'KLAVIER_NUR', 'FEHLER  ') { if ($u.Contains($x)) { $klagen.Add("Prüfschalter oder Testtext in Klavier.exe: $x") } }; foreach ($x in 'KleidBild', 'Textpruefung', 'StudioMesser') { if ($bau.Typen -contains $x) { $klagen.Add("Werkzeug in Klavier.exe: $x") } }
if ($bau.Fassung -ne [IO.File]::ReadAllText("$daten\fassung.txt").Trim()) { $klagen.Add('daten\fassung.txt passt nicht zur exe') }

# ---------- Datendateien ----------
foreach ($f in "$daten\onno.txt", "$daten\en\onno.txt") { if (@(Lies-Zeilen $f | Where-Object { Ist-Spruch $_ })) { $klagen.Add("Interne Zeilen in $(Split-Path $f -Leaf)") } }
if ($bau.Store -and (Lies-Zeilen "$daten\update.txt") -match '^quelle=.') { $klagen.Add('Die Fassung für den Store hat eine Updatequelle') }

# ---------- Lizenzen: Jede Klangdatei, jede Bibliothek und jede Schrift braucht ihren Text ----------
$braucht = $eigene + 'Fremdteile.txt', 'Third-Party.txt', 'agpl-3.0.txt', 'dotnet.txt', 'lgpl-2.1.txt', 'Xiph.txt', 'SDL3.txt', 'Outfit.txt', 'Bravura.txt', 'Phosphor.txt', 'GeneralUser-GS.txt', 'Lieder-Quellen.txt', 'Mutopia-Quellen.txt', 'Liedtexte.txt', 'Studio-Klaenge.txt'
foreach ($n in $braucht) { $f = "$Ordner\lizenzen\$n"; if (-not (Test-Path $f) -or (Get-Item $f).Length -lt 200) { $klagen.Add("Lizenztext fehlt: lizenzen\$n") } }; foreach ($n in 'LIESMICH.txt', 'README.txt', 'motor\libfluidsynth-3.dll', 'motor\sndfile.dll', 'motor\SDL3.dll', 'Onno geht spazieren.scr', 'Onno Goes for a Walk.scr', 'daten\dateien.txt') { if (-not (Test-Path "$Ordner\$n")) { $klagen.Add("Es fehlt $n") } }
$ins = @((Lies-Zeilen "$daten\instrumente.txt") | Where-Object { $_.Contains('|') -and $_[0] -ne '#' } | ForEach-Object { $_.Split('|')[3] } | Sort-Object -Unique); $sf = @(Get-ChildItem "$Ordner\klaenge" -File -ErrorAction SilentlyContinue)
foreach ($k in @($ins | ForEach-Object { [IO.Path]::GetFileName($_) }) + @($sf | ForEach-Object { $_.Name }) | Sort-Object -Unique) { $n = [IO.Path]::GetFileNameWithoutExtension($k); if ($n -ne 'GeneralUser-GS' -and -not (Test-Path "$Ordner\lizenzen\klaenge\$n.txt")) { $klagen.Add("Lizenztext fehlt für den Klang $k") } }
if (-not $sf) { $t = 'Der Ordner klaenge fehlt.'; if ($Veroeffentlichen) { $klagen.Add($t) } else { $hinweise.Add($t) } } else { foreach ($i in $ins) { $p = "$Ordner\$($i.Replace('/', '\'))"; if (-not (Test-Path $p) -and -not (Test-Path ([IO.Path]::ChangeExtension($p, '.sf3')))) { $klagen.Add("Klangdatei fehlt: $i") } } }
if (@($sf | Where-Object { $_.Extension -ne '.sf3' }).Count -or @(Get-ChildItem "$daten\studio\klaenge" -Recurse -Filter *.wav -ErrorAction SilentlyContinue).Count) { $t = 'Im Paket sind große Klänge (sf2 oder wav) statt der kleinen aus klaenge-klein.'; if ($Veroeffentlichen) { $klagen.Add($t) } else { $hinweise.Add($t) } }

foreach ($h in $hinweise) { Write-Warning $h }; if ($klagen.Count) { $klagen | Select-Object -Unique | ForEach-Object { Write-Host "BEANSTANDET  $_" }; throw "Der Ordner ist nicht in Ordnung: $(@($klagen | Select-Object -Unique).Count) Beanstandungen." }
Write-Host "Ordner in Ordnung: $($alle.Count) Dateien, $([math]::Round(($alle | Measure-Object Length -Sum).Sum / 1MB)) MB, Fassung $($bau.Fassung)$(if ($bau.Store) { ', Store' })$(if ($sperr) { ", Sperrliste mit $($sperr.Count) Einträgen" })"
