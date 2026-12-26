# Macht aus ausgabe\programm das Paket für den Microsoft Store: ausgabe\Onnos-Klavier.msix. Unterschreiben tut es der Store selbst.
# Aufruf: bauen.ps1 -Store, packen.ps1 -Fassung 1.2, dann store.ps1 [-Einreichen]     Die Angaben vom Partner Center stehen in werkzeug\store\angaben.txt oder kommen als Parameter
# Braucht makeappx und makepri aus dem Windows-SDK. Auf GitHub sind sie da (.github\workflows\store.yml). -NurBilder legt nur Bilder und Manifest an, das geht auch ohne.
# resources.pri muss sein: Ohne sie gäbe es nur einen Namen für alle Sprachen, und Windows fände die Bilder in den übrigen Größen nicht.
param([string]$Name = '', [string]$Herausgeber = '', [string]$HerausgeberName = '', [switch]$Einreichen, [switch]$NurBilder)
$ErrorActionPreference = 'Stop'; $wurzel = Split-Path $PSScriptRoot; $aus = Join-Path $wurzel 'ausgabe'; $prog = Join-Path $aus 'programm'; $ort = Join-Path $aus 'store'; $ziel = Join-Path $aus 'Onnos-Klavier.msix'; . (Join-Path $PSScriptRoot 'festes.ps1')
$bau = Lies-Bau "$prog\Klavier.exe"; if (-not $bau.Store) { throw 'In ausgabe\programm liegt nicht die Fassung für den Store. Erst bauen.ps1 -Store, dann packen.ps1.' }

# ---------- Angaben ----------
$w = @{}; foreach ($z in Lies-Zeilen "$PSScriptRoot\store\angaben.txt") { if ($z -match '^(\w+)=(.*)$') { $w[$matches[1]] = $matches[2].Trim() } }
if ($Name) { $w.name = $Name }; if ($Herausgeber) { $w.herausgeber = $Herausgeber }; if ($HerausgeberName) { $w.herausgeber_name = $HerausgeberName }
if ($w.name -notmatch '^[A-Za-z0-9][A-Za-z0-9.-]{2,49}$') { throw "Der Name taugt nicht als Identität: $($w.name)" }; if ($w.herausgeber -notmatch '^CN=.') { throw 'Der Herausgeber fängt mit CN= an.' }
$offen = @('name', 'herausgeber', 'herausgeber_name' | Where-Object { -not $w[$_] -or $w[$_] -like '*PLATZHALTER*' })
if ($offen) { $t = "Noch Platzhalter in werkzeug\store\angaben.txt: $($offen -join ', ')"; if ($Einreichen) { throw $t }; Write-Warning $t }
# Vier Stellen, die letzte gehört dem Store und bleibt 0
$teile = @($bau.Fassung.Split('.')); if ($teile.Count -gt 3 -or $teile[0] -eq '0') { throw "Der Store nimmt Fassungen wie 1.2 oder 1.2.3, nicht $($bau.Fassung)." }; $w.fassung = (($teile + '0', '0', '0')[0..2] -join '.') + '.0'

# ---------- Bilder: dasselbe Zeichen wie in webseite\bild\favicon.svg, für jede Größe frisch gezeichnet ----------
Add-Type -AssemblyName System.Drawing
if (Test-Path $ort) { Remove-Item -Recurse -Force $ort }; $bilder = "$ort\res\Bilder"; New-Item -ItemType Directory -Force $bilder | Out-Null; $rot = [Drawing.ColorTranslator]::FromHtml('#FF7A59')
# rund: das Zeichen mit runden Ecken auf durchsichtigem Grund. Sonst füllt die Farbe die ganze Kachel, und das Zeichen steht mit Luft in der Mitte
function Zeichne([string]$datei, [int]$b, [int]$h, [switch]$rund, [double]$anteil = .74) {
    $bild = New-Object Drawing.Bitmap $b, $h, ([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g = [Drawing.Graphics]::FromImage($bild); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $grund = New-Object Drawing.SolidBrush $rot; $hell = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#F6F8FA')); $dunkel = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#142130'))
    try {
        if ($rund) { $m = $h / 64 } else { $g.Clear($rot); $m = [math]::Min($b, $h) / 64 * $anteil }; $g.TranslateTransform(($b - 64 * $m) / 2, ($h - 64 * $m) / 2); $g.ScaleTransform($m, $m)
        if ($rund) { $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddArc(0, 0, 26, 26, 180, 90); $p.AddArc(38, 0, 26, 26, 270, 90); $p.AddArc(38, 38, 26, 26, 0, 90); $p.AddArc(0, 38, 26, 26, 90, 90); $p.CloseFigure(); $g.FillPath($grund, $p); $p.Dispose() }
        foreach ($x in 12, 26, 40) { $g.FillRectangle($hell, [single]$x, [single]24, [single]12, [single]28) }; foreach ($x in 20.5, 35.5) { $g.FillRectangle($dunkel, [single]$x, [single]24, [single]7, [single]15) }
        $s = New-Object Drawing.Pen $dunkel, 5; $s.StartCap = $s.EndCap = 'Round'; $s.LineJoin = 'Round'; $k = New-Object Drawing.Drawing2D.GraphicsPath; $k.AddBezier(8, 18, 15, 8, 24, 8, 32, 17); $k.AddBezier(32, 17, 40, 8, 49, 8, 56, 18); $g.DrawPath($s, $k); $k.Dispose(); $s.Dispose()
        $bild.Save("$bilder\$datei", [Drawing.Imaging.ImageFormat]::Png)
    } finally { $grund.Dispose(); $hell.Dispose(); $dunkel.Dispose(); $g.Dispose(); $bild.Dispose() } }
foreach ($x in @('Square44x44Logo', 44, 44, .9), @('Square71x71Logo', 71, 71, .74), @('Square150x150Logo', 150, 150, .6), @('Wide310x150Logo', 310, 150, .6), @('Square310x310Logo', 310, 310, .6), @('StoreLogo', 50, 50, .9), @('Songdatei', 44, 44, .74)) {
    foreach ($s in 100, 125, 150, 200, 400) { $r = { param($n) [int][math]::Floor($n * $s / 100 + .5) }; Zeichne "$($x[0]).scale-$s.png" (& $r $x[1]) (& $r $x[2]) -anteil $x[3] } }
# Taskleiste, Startmenü und Explorer nehmen diese. Ohne „unplated“ säße das Zeichen auf einer Platte in der Windows-Farbe
foreach ($n in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) { Zeichne "Square44x44Logo.targetsize-$n.png" $n $n -anteil .9; foreach ($a in 'unplated', 'lightunplated') { Zeichne "Square44x44Logo.targetsize-${n}_altform-$a.png" $n $n -rund } }

# ---------- Manifest und Texte ----------
$manifest = [IO.File]::ReadAllText("$PSScriptRoot\store\AppxManifest-Vorlage.xml", $utf8); $manifest = [regex]::Replace($manifest, '(?s)\r?\n?<!--.*?-->|\r?\n *<!--.*?-->', ''); $manifest = [regex]::Replace($manifest, '\{(\w+)\}', { param($m) [Security.SecurityElement]::Escape($w[$m.Groups[1].Value]) }); [void][xml]$manifest; [IO.File]::WriteAllText("$ort\AppxManifest.xml", $manifest, $utf8)
$texte = @{ 'de-DE' = @{ Programm = 'Onnos Klavier'; Beschreibung = 'Klavier lernen und spielen mit Onno, einem Papageientaucher mit Geduld.'; Songdatei = 'Song aus dem Studio' }; 'en-US' = @{ Programm = "Onno$([char]0x2019)s Piano"; Beschreibung = 'Learn and play the piano with Onno, a puffin of some patience.'; Songdatei = 'Studio song' } }
foreach ($s in $texte.Keys) { New-Item -ItemType Directory -Force "$ort\res\Strings\$s" | Out-Null; $d = ($texte[$s].GetEnumerator() | Sort-Object Name | ForEach-Object { "<data name=`"$($_.Name)`" xml:space=`"preserve`"><value>$([Security.SecurityElement]::Escape($_.Value))</value></data>" }) -join "`n"
    [IO.File]::WriteAllText("$ort\res\Strings\$s\Resources.resw", "<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<root><resheader name=`"resmimetype`"><value>text/microsoft-resx</value></resheader><resheader name=`"version`"><value>2.0</value></resheader><resheader name=`"reader`"><value>System.Resources.ResXResourceReader, System.Windows.Forms</value></resheader><resheader name=`"writer`"><value>System.Resources.ResXResourceWriter, System.Windows.Forms</value></resheader>`n$d`n</root>", $utf8) }
if ($NurBilder) { Write-Host "Bilder und Manifest liegen in $ort"; return }

# ---------- Packen ----------
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Directory -Filter '10.*' -ErrorAction SilentlyContinue | Where-Object { (Test-Path "$($_.FullName)\x64\makeappx.exe") -and (Test-Path "$($_.FullName)\x64\makepri.exe") } | Sort-Object { [version]$_.Name } | Select-Object -Last 1
if (-not $sdk) { throw 'Hier fehlt das Windows-SDK (makeappx, makepri). Das Paket baut der Ablauf „Store“ auf GitHub.' }; $sdk = "$($sdk.FullName)\x64"
function Ruf([string]$was) { $l = & "$sdk\$was" @args; if ($LASTEXITCODE -ne 0) { $l | Select-Object -Last 30 | Write-Host; throw "$was ist gescheitert." } }
Ruf makepri.exe createconfig /cf "$ort\pri.xml" /dq en-US /pv 10.0.0 /o
$c = [xml][IO.File]::ReadAllText("$ort\pri.xml"); $p = $c.SelectSingleNode('//packaging'); if ($p) { [void]$p.ParentNode.RemoveChild($p) }; $c.Save("$ort\pri.xml") # sonst zerfällt sie in eine Datei je Sprache, das geht nur in einem Bündel
$inhalt = "$ort\inhalt"; Copy-Item -Recurse $prog $inhalt
Ruf makepri.exe new /pr "$ort\res" /cf "$ort\pri.xml" /mn "$ort\AppxManifest.xml" /of "$inhalt\resources.pri" /o
Copy-Item -Recurse $bilder $inhalt; Copy-Item "$ort\AppxManifest.xml" $inhalt
# Der Windows-Bildschirmschoner läuft nicht aus einem Paket: Windows startet ihn von außen, und in den Ordner kommt es nicht hinein. Fehlt die Datei, fehlt auch der Knopf. Nachschub liefert der Store
Remove-Item "$inhalt\*.scr"; Remove-Item "$inhalt\daten\dateien.txt", "$inhalt\daten\update.txt"
if (Test-Path $ziel) { Remove-Item $ziel }; Ruf makeappx.exe pack /d $inhalt /p $ziel /o
Write-Host "Fertig: $ziel, $([math]::Round((Get-Item $ziel).Length / 1MB)) MB, Fassung $($w.fassung), Identität $($w.name)$(if ($offen) { ', nur zum Ausprobieren' })"
