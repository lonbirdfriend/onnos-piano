# Gemeinsames für bauen.ps1 und packen.ps1: welche Angaben fest in die exe gehören und im Paket nicht als Klartext liegen.
$utf8 = New-Object Text.UTF8Encoding $false
function Lies-Zeilen([string]$datei) { if (Test-Path -LiteralPath $datei) { [IO.File]::ReadAllLines($datei, $utf8) } }
# Angabe aus daten/kauf.txt, der einen Stelle für Name, Anschrift, Kontakt und Adressen
function Hole-Angabe([string]$daten, [string]$name) { foreach ($z in Lies-Zeilen "$daten\kauf.txt") { if ($z.StartsWith("$name=")) { return $z.Substring($name.Length + 1).Trim() } }; '' }
function Ist-Spruch([string]$zeile) { $zeile -match '^(geheim|tipp):' }
# Texte, die im Quelltext nur in Verstecke*.cs vorkommen. Ihre Übersetzung gehört nicht in eine offene Liste
function Hole-Stille([string]$quelltext) {
    $muster = [regex]'"((?:[^"\\]|\\.)*)"'; $innen = New-Object 'Collections.Generic.HashSet[string]'; $aussen = New-Object Text.StringBuilder
    foreach ($f in Get-ChildItem $quelltext -Filter *.cs) { $t = [IO.File]::ReadAllText($f.FullName, $utf8); if ($f.Name -like 'Verstecke*') { foreach ($m in $muster.Matches($t)) { [void]$innen.Add($m.Groups[1].Value) } } else { [void]$aussen.Append($t) } }
    $a = $aussen.ToString(); $still = New-Object 'Collections.Generic.HashSet[string]'; foreach ($s in $innen) { if ($s.Length -gt 0 -and $a.IndexOf('"' + $s + '"', [StringComparison]::Ordinal) -lt 0) { [void]$still.Add($s) } }; , $still }
function Ist-Still([string]$zeile, $still) { $i = $zeile.IndexOf("`t"); if ($i -lt 1 -or $zeile[0] -eq '#') { return $false }; $k = $zeile.Substring(0, $i).Split([char]0xA7)[0]; $k.StartsWith('wort:') -or $still.Contains($k.Replace('"', '\"')) }
# Was bauen.ps1 in die exe gelegt hat. Geladen wird nur eine Kopie im Speicher, gestartet wird nichts
function Lies-Bau([string]$exe) {
    if (-not (Test-Path -LiteralPath $exe)) { throw 'Klavier.exe fehlt. Erst bauen.ps1 ausführen.' }; $a = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe)); $s = $a.GetManifestResourceStream('fest'); if (-not $s) { throw 'Das ist kein Auslieferungsbau. Bitte bauen.ps1 ohne -Entwicklung ausführen.' }
    $r = New-Object IO.StreamReader (New-Object IO.Compression.DeflateStream $s, ([IO.Compression.CompressionMode]::Decompress)), $utf8; $z = $r.ReadToEnd().Split("`n"); $r.Dispose(); $nach = { param($n) $z[[array]::IndexOf($z, "=== $n") + 1] }
    [pscustomobject]@{ Fassung = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion; Store = (& $nach 'vertrieb') -eq 'store'; Typen = @($a.GetTypes() | ForEach-Object { $_.Name }) } }
