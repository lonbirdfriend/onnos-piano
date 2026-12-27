# Probiert ausgabe\Onnos-Klavier.msix aus. Nur für GitHub: Es vertraut einem frisch gemachten Zertifikat, installiert, startet sichtbare Fenster und entfernt alles wieder.
# Aufruf: pruefen.ps1 -Aus ordner [-Zertifizierung]     In den Ordner kommen Bilder und Berichte. -Zertifizierung lässt stattdessen das Windows App Certification Kit laufen
param([Parameter(Mandatory)][string]$Aus, [switch]$Zertifizierung)
$ErrorActionPreference = 'Stop'; if (-not $env:GITHUB_ACTIONS) { throw 'Das läuft nur auf GitHub.' }; $wurzel = Split-Path (Split-Path $PSScriptRoot); New-Item -ItemType Directory -Force $Aus | Out-Null; $probe = Join-Path $env:RUNNER_TEMP 'onno-probe.msix'; $kits = "${env:ProgramFiles(x86)}\Windows Kits\10"
function Gut([string]$was, $ja) { if ($ja) { Write-Host "ok      $was" } else { $script:schlecht++; Write-Host "::error::$was" } }; $schlecht = 0

if ($Zertifizierung) {
    $kit = "$kits\App Certification Kit\appcert.exe"; if (-not (Test-Path $kit)) { Write-Host '::warning::Das Windows App Certification Kit fehlt hier.'; return }
    $bericht = Join-Path $Aus 'zertifizierung.xml'; & $kit reset | Out-Null; & $kit test -appxpackagepath $probe -reportoutputpath $bericht | Select-Object -Last 15; if (-not (Test-Path $bericht)) { throw 'Das Prüfprogramm hat keinen Bericht geschrieben.' }
    $x = [xml][IO.File]::ReadAllText($bericht); Write-Host "Gesamt: $($x.REPORT.OVERALL_RESULT)"
    foreach ($t in $x.SelectNodes('//TEST')) { $r = $t.RESULT.InnerText.Trim(); Write-Host ("{0,-8} {1}{2}" -f $r, $t.NAME, $(if ($t.OPTIONAL -eq 'TRUE') { ' (freiwillig)' })); if ($r -ne 'PASS') { foreach ($m in $t.SelectNodes('.//MESSAGE')) { Write-Host "         $($m.TEXT)" }; if ($r -eq 'FAIL' -and $t.OPTIONAL -ne 'TRUE') { Gut "Zertifizierung: $($t.NAME)" $false } } }
    if ($schlecht) { throw "$schlecht Prüfungen nicht bestanden." }; return }

# ---------- Unterschreiben, nur für diesen Lauf ----------
$name = ([xml][IO.File]::ReadAllText("$wurzel\ausgabe\store\AppxManifest.xml")).Package.Identity; $z = New-SelfSignedCertificate -Type Custom -Subject $name.Publisher -KeyUsage DigitalSignature -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddDays(1) -CertStoreLocation Cert:\CurrentUser\My -TextExtension '2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}'
$cer = Join-Path $env:RUNNER_TEMP 'probe.cer'; Export-Certificate -Cert $z -FilePath $cer | Out-Null; Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null; Copy-Item "$wurzel\ausgabe\Onnos-Klavier.msix" $probe
$sign = Get-ChildItem "$kits\bin" -Directory -Filter '10.*' | Where-Object { Test-Path "$($_.FullName)\x64\signtool.exe" } | Sort-Object { [version]$_.Name } | Select-Object -Last 1; & "$($sign.FullName)\x64\signtool.exe" sign /fd SHA256 /sha1 $z.Thumbprint $probe; if ($LASTEXITCODE) { throw 'Unterschreiben ist gescheitert.' }

# ---------- Installieren ----------
Add-AppxPackage $probe; $p = Get-AppxPackage $name.Name; if (-not $p) { throw 'Das Paket ist nicht installiert.' }; $eigen = "$env:LOCALAPPDATA\Packages\$($p.PackageFamilyName)"; $daten = "$eigen\LocalState"; Write-Host "Installiert: $($p.PackageFullName) in $($p.InstallLocation) ($($p.InstallLocation.Length) Zeichen)"
$start = @(Get-StartApps | Where-Object { $_.AppID -like "$($p.PackageFamilyName)!*" }); Write-Host "Im Startmenü: $($start.Name)"; Gut 'Der Name im Startmenü ist übersetzt' ($start.Count -eq 1 -and $start[0].Name -in "Onno$([char]0x2019)s Piano", 'Onnos Klavier')
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
[ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStart { int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string mit, int wie, out uint id); }
[ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class Starter { }
public static class Paketstart { public static int Los(string app, string mit) { uint id; int e = ((IStart)new Starter()).ActivateApplication(app, mit, 0, out id); if (e != 0) Marshal.ThrowExceptionForHR(e); return (int)id; } }
'@
$app = "$($p.PackageFamilyName)!Klavier"
function Foto([string]$n) { $r = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $r.Width, $r.Height; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$Aus\$n.png"); $g.Dispose(); $b.Dispose() }
function Fenster($k) { for ($i = 0; $i -lt 60; $i++) { $k.Refresh(); if ($k.HasExited) { throw "Das Programm ist gleich wieder zu, Code $($k.ExitCode)." }; if ($k.MainWindowHandle -ne 0) { return }; Start-Sleep 1 }; Foto 'kein-fenster'; throw 'Es kommt kein Fenster.' }
function Zu($k, [string]$n) { Foto $n; $k.Refresh(); [void]$k.CloseMainWindow(); if (-not $k.WaitForExit(45000)) { Foto "$n-haengt"; $k.Kill(); Gut "$n geht zu" $false } else { Gut "$n geht zu, Code $($k.ExitCode)" ($k.ExitCode -eq 0) } }
function Knoepfe($k) { $k.Refresh(); [Windows.Automation.AutomationElement]::FromHandle($k.MainWindowHandle).FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) }
# Das Titelbild geht mit einer Taste weg
function Taste($k) { [void](New-Object -ComObject WScript.Shell).AppActivate($k.Id); Start-Sleep 1; [Windows.Forms.SendKeys]::SendWait(' '); Start-Sleep 5 }
$stand = "$daten\stand.txt"; $song = "$daten\Eigene Studio-Songs\Zuletzt.song"

# ---------- Startprobe aus dem Paket heraus ----------
$k = Get-Process -Id ([Paketstart]::Los($app, '--startprobe')); $null = $k.Handle; if (-not $k.WaitForExit(120000)) { Foto 'startprobe'; $k.Kill(); throw 'Die Startprobe hängt.' }; Gut "Startprobe aus dem Paket, Code $($k.ExitCode)" ($k.ExitCode -eq 0); if ($k.ExitCode) { Get-Content "$env:TEMP\startprobe.txt", "$eigen\AC\Temp\startprobe.txt" -ErrorAction SilentlyContinue }

# ---------- Erster Start: Der Spielstand entsteht im Datenordner ----------
$k = Get-Process -Id ([Paketstart]::Los($app, '')); $null = $k.Handle; Fenster $k; Start-Sleep 12; Foto '1-titel'; Taste $k; Zu $k '1-erster-start'
Gut 'Der Spielstand liegt im Datenordner vom Paket' (Test-Path $stand); if (Test-Path $stand) { Get-Content $stand | Select-Object -First 12 }
[IO.File]::AppendAllText($stand, "storeprobe=4711`r`n") # daran zeigt sich, ob der nächste Start diese Datei wirklich liest und weiterschreibt

# ---------- Zweiter Start: Doppelklick auf eine Songdatei ----------
$quelle = Get-ChildItem "$($p.InstallLocation)\daten\studio\beispiele" -Filter *.song | Select-Object -First 1; $datei = Join-Path $env:RUNNER_TEMP 'Mein Probelied.song'; Copy-Item -LiteralPath $quelle.FullName $datei; $vor = (Get-Item $stand).LastWriteTimeUtc
Start-Process $datei; $k = $null; for ($i = 0; $i -lt 30 -and -not $k; $i++) { Start-Sleep 1; $k = Get-Process Klavier -ErrorAction SilentlyContinue | Select-Object -First 1 }; if (-not $k) { Foto 'song'; throw 'Der Doppelklick auf die Songdatei startet nichts.' }
$null = $k.Handle; Fenster $k; Gut 'Die Songdatei öffnet das Programm aus dem Paket' ($k.Path -like "$($p.InstallLocation)*"); Start-Sleep 15; Zu $k '2-songdatei'
$inhalt = [IO.File]::ReadAllText($stand); Gut 'Der Spielstand wurde gelesen und weitergeschrieben' ($inhalt -match 'storeprobe=4711' -and (Get-Item $stand).LastWriteTimeUtc -gt $vor)
Gut 'Der Song liegt im Datenordner' (Test-Path $song); if (Test-Path $song) { $kopf = Get-Content $song -Encoding UTF8 -TotalCount 4; $kopf }

# ---------- Dritter Start: Song und eigenes Lied sind wieder da ----------
New-Item -ItemType Directory -Force "$daten\Lieder\Eigene Songs" | Out-Null; Copy-Item (Get-ChildItem "$($p.InstallLocation)\Lieder" -Recurse -Filter 'Alle meine Entchen.mid' | Select-Object -First 1).FullName "$daten\Lieder\Eigene Songs\Mein Probestueck.mid"
$k = Get-Process -Id ([Paketstart]::Los($app, '')); $null = $k.Handle; Fenster $k; Start-Sleep 12; Taste $k
# Oben stehen die fünf Seiten nebeneinander: Instrumente, Looper, Studio, Songs, Lernen. Nur die offene zeigt ihren Namen
function Seite($k, [int]$nr) { $l = @(Knoepfe $k); $n = 0..($l.Count - 1) | Where-Object { $l[$_].Current.Name -in 'Instruments', 'Instrumente' } | Select-Object -First 1; $s = @($l[($n + 1)..($l.Count - 1)] | Where-Object { $_.Current.ControlType -eq [Windows.Automation.ControlType]::Button })[$nr - 1]; $s.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 7; @(Knoepfe $k | ForEach-Object { try { $_.Current.Name } catch { } }) }
$songs = Seite $k 3; $songs | Set-Content "$Aus\3-songs.txt" -Encoding UTF8; Foto '3-songs'; Gut 'Ein eigenes Lied im Datenordner steht bei den Songs' (@($songs | Where-Object { $_ -like '*Mein Probestueck*' }).Count -gt 0)
Zu $k '3-neustart'
$k = Get-Process -Id ([Paketstart]::Los($app, '')); $null = $k.Handle; Fenster $k; Start-Sleep 12; Taste $k; $studio = Seite $k 2; $studio | Set-Content "$Aus\4-studio.txt" -Encoding UTF8; Gut 'Nach dem Neustart steht der Song wieder im Studio' (@($studio | Where-Object { $_ -like '*Mein Probelied*' }).Count -gt 0); Zu $k '4-studio'
Gut 'Auch danach ist alles noch da' ([IO.File]::ReadAllText($stand) -match 'storeprobe=4711' -and (Test-Path $song))

# ---------- Nichts daneben, dann entfernen ----------
Get-ChildItem $daten -Recurse -File | ForEach-Object { "$($_.FullName.Substring($eigen.Length)) $($_.Length)" } | Tee-Object "$Aus\datenordner.txt"
$daneben = @("$env:APPDATA\OnnosKlavier", "$env:LOCALAPPDATA\Onnos Klavier", "$eigen\LocalCache\Roaming\OnnosKlavier", "$eigen\LocalCache\Local\OnnosKlavier" | Where-Object { Test-Path $_ }); Gut "Nichts liegt woanders $daneben" (-not $daneben)
Remove-AppxPackage $p.PackageFullName; Start-Sleep 3; Gut 'Entfernt, auch die Daten' (-not (Get-AppxPackage $name.Name) -and -not (Test-Path $stand)); if ($schlecht) { throw "$schlecht Prüfungen nicht bestanden." }; Write-Host 'Installiert, benutzt und wieder entfernt.'
