# Übersetzt das Programm mit dem in Windows enthaltenen Compiler.
#   bauen.ps1 [-Fassung 1.2] [-Store]     Auslieferung: ausgabe\Klavier.exe, ohne Selbsttests und Werkzeugschalter
#   bauen.ps1 -Entwicklung                                       ausgabe\entwicklung\Klavier.exe mit allen Schaltern. Für Selbsttests: buehne.sh und pruefe.sh
# Ohne -Fassung gilt daten\fassung.txt. -Store: Fassung für den Microsoft Store, die sich nie selbst aktualisiert.
param([ValidatePattern('^\d+(\.\d+){1,3}$')][string]$Fassung, [switch]$Store, [switch]$Entwicklung)
$ErrorActionPreference = 'Stop'; $wurzel = Split-Path $PSScriptRoot; $net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $aus = Join-Path $wurzel 'ausgabe'; $daten = Join-Path $wurzel 'inhalt\daten'; $q = Join-Path $wurzel 'quelltext'
. (Join-Path $PSScriptRoot 'festes.ps1'); New-Item -ItemType Directory -Force $aus | Out-Null
$teile = 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsBase.dll', 'WPF\ReachFramework.dll', 'WPF\System.Printing.dll', 'System.Xaml.dll', 'Microsoft.VisualBasic.dll', 'System.IO.Compression.dll' | ForEach-Object { "-r:$net\$_" }
$immer = '-nologo', '-nowarn:618,649,162,429', '-utf8output', '-codepage:65001', '-target:winexe', '-platform:x64', '-optimize+', '-debug-', "-win32icon:$q\klavier.ico"
if ($Entwicklung) {
    New-Item -ItemType Directory -Force "$aus\entwicklung" | Out-Null; & "$net\csc.exe" $immer -define:PROBE "-out:$aus\entwicklung\Klavier.exe" $teile (Get-ChildItem $q -Filter *.cs | ForEach-Object { $_.FullName })
    if ($LASTEXITCODE -ne 0) { throw 'Der Entwicklungsbau ließ sich nicht übersetzen.' }; return }
if (-not $Fassung) { $Fassung = [IO.File]::ReadAllText("$daten\fassung.txt").Trim() }
$bau = Join-Path $aus 'bau'; New-Item -ItemType Directory -Force $bau | Out-Null

# Was fest in die exe kommt, gepackt als Anhang „fest“. Aufbau siehe quelltext\Auslieferung.cs
$fest = New-Object 'Collections.Generic.List[string]'; $fest.Add('=== vertrieb'); $fest.Add($(if ($Store) { 'store' } else { 'direkt' }))
foreach ($p in @('onno.txt', 'sprueche'), @('en\onno.txt', 'sprueche-en')) { $z = (Lies-Zeilen "$daten\$($p[0])") | Where-Object { Ist-Spruch $_ }; if (-not $z) { throw "In daten\$($p[0]) fehlen Zeilen." }; $fest.Add("=== $($p[1])"); foreach ($x in $z) { $fest.Add($x) } }
$still = Hole-Stille $q; $fest.Add('=== worte-en'); foreach ($f in Get-ChildItem "$daten\en\worte" -Filter *.txt | Sort-Object Name) { foreach ($z in Lies-Zeilen $f.FullName) { if (Ist-Still $z $still) { $fest.Add($z) } } }
$s = [IO.File]::Create("$bau\fest.bin"); $d = New-Object IO.Compression.DeflateStream $s, ([IO.Compression.CompressionLevel]::Optimal); $b = $utf8.GetBytes(($fest -join "`n") + "`n"); $d.Write($b, 0, $b.Length); $d.Dispose(); $s.Dispose()

# Angaben, die Windows unter Eigenschaften zeigt
$vier = (($Fassung.Split('.') + '0', '0', '0')[0..3]) -join '.'; $wer = (Hole-Angabe $daten 'anbieter').Replace('\', '').Replace('"', ''); $recht = if ($wer) { "© $((Get-Date).Year) $wer" } else { '' }
$angaben = { param($name, $text) "using System.Reflection;`n[assembly: AssemblyTitle(`"$name`")]`n[assembly: AssemblyProduct(`"$name`")]`n[assembly: AssemblyDescription(`"$text`")]`n[assembly: AssemblyCompany(`"$wer`")]`n[assembly: AssemblyCopyright(`"$recht`")]`n[assembly: AssemblyVersion(`"$vier`")]`n[assembly: AssemblyFileVersion(`"$vier`")]`n[assembly: AssemblyInformationalVersion(`"$Fassung`")]`n" }
[IO.File]::WriteAllText("$bau\Angaben.cs", (& $angaben "Onnos Klavier · Onno$([char]0x2019)s Piano" 'Klavier lernen mit Onno · Learn piano with Onno'), $utf8)
$ohne = 'KleidBild.cs', 'Messung.cs', 'Proben.cs', 'ProbeMoebel.cs', 'Erststart.cs', 'Gangbild.cs'; $quellen = Get-ChildItem $q -Filter *.cs | Where-Object { $_.Name -notin $ohne -and $_.Name -notmatch 'Probe\d*\.cs$' } | ForEach-Object { $_.FullName }
& "$net\csc.exe" $immer "-resource:$bau\fest.bin,fest,private" "-out:$aus\Klavier.exe" $teile $quellen "$bau\Angaben.cs"
if ($LASTEXITCODE -ne 0) { throw 'Das Programm ließ sich nicht übersetzen.' }
# Der Bildschirmschoner ist eine winzige Datei, die das Programm daneben startet
& "$net\csc.exe" -nologo -utf8output -codepage:65001 -target:winexe -platform:x64 -optimize+ -debug- "-win32icon:$q\klavier.ico" "-out:$aus\Schoner.scr" (Join-Path $q 'schoner\Starter.cs')
if ($LASTEXITCODE -ne 0) { throw 'Der Bildschirmschoner ließ sich nicht übersetzen.' }
Remove-Item -Recurse -Force $bau; Write-Host "Gebaut: Fassung $Fassung$(if ($Store) { ', für den Microsoft Store' }), Klavier.exe $([math]::Round((Get-Item "$aus\Klavier.exe").Length / 1KB)) KB"
