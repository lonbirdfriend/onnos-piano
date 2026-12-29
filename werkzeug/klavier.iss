; Installer (Inno Setup 6), Deutsch und Englisch. Gebaut wird er mit installer.ps1, das Name und Adressen aus daten\kauf.txt übergibt.
; Installiert ohne Administratorrechte, damit sich das Programm selbst aktualisieren kann.
; Die AppId gehört nur diesem Produkt und bleibt für immer gleich. Ältere und persönliche Fassungen haben eine andere und werden nie angefasst.
#ifndef Fassung
  #define Fassung "0.0"
#endif
#ifndef Anbieter
  #define Anbieter ""
#endif
#ifndef Webseite
  #define Webseite ""
#endif
#ifndef Kompression
  #define Kompression "lzma2/fast"
#endif
; Ordner für Spielstand und Name der Sperre, die das laufende Programm hält. Beides steht in quelltext\Aktuell.cs (Person.Ordner)
#define Eigen "OnnosKlavier"
#define Programm "..\ausgabe\programm"
[Setup]
AppId={{C65FBD6D-1F4D-430E-B22D-5BD50FED80F0}
AppName={cm:Programm}
AppVersion={#Fassung}
AppVerName={cm:Programm} {#Fassung}
AppPublisher={#Anbieter}
AppPublisherURL={#Webseite}
AppSupportURL={#Webseite}
UninstallDisplayName={cm:Programm}
UninstallDisplayIcon={app}\Klavier.exe
VersionInfoVersion={#Fassung}
VersionInfoCompany={#Anbieter}
VersionInfoProductName=Onnos Klavier · Onno’s Piano
VersionInfoDescription=Onnos Klavier · Onno’s Piano Setup
DefaultDirName={localappdata}\Programs\Onnos Klavier
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\ausgabe
OutputBaseFilename=Onnos-Klavier-Setup
SetupIconFile=..\quelltext\klavier.ico
WizardStyle=modern
Compression={#Kompression}
SolidCompression=no
; Läuft das Programm noch, bietet der Installer an, es zu schließen. Es sichert dabei den Spielstand
CloseApplications=yes
RestartApplications=no
SetupMutex={#Eigen}-Setup
ShowLanguageDialog=yes
[Languages]
; Die erste Sprache gilt, wenn Windows weder Deutsch noch Englisch spricht
Name: "en"; MessagesFile: "compiler:Default.isl"; LicenseFile: "{#Programm}\lizenzen\Terms.txt"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"; LicenseFile: "{#Programm}\lizenzen\Bedingungen.txt"
[CustomMessages]
en.Programm=Onno’s Piano
de.Programm=Onnos Klavier
; Dateiname des Symbols, mit geradem Apostroph wie im Programm
en.Symbol=Onno's Piano
de.Symbol=Onnos Klavier
en.Desktop=Put an icon on the desktop
de.Desktop=Symbol auf den Desktop legen
en.Starten=Start Onno’s Piano
de.Starten=Onnos Klavier starten
en.Anleitung=Open the guide
de.Anleitung=Anleitung öffnen
en.Fremd=This folder contains a different, personal version of the program. It stays untouched. Please choose another folder.
de.Fremd=In diesem Ordner liegt eine andere, persönliche Fassung des Programms. Sie bleibt unberührt. Bitte einen anderen Ordner wählen.
en.Neuer=Version %1 is already installed, which is newer than this one (%2).%n%nInstall the older version anyway? Your progress and your own songs are kept.
de.Neuer=Installiert ist schon Fassung %1, und die ist neuer als diese hier (%2).%n%nTrotzdem die ältere einrichten? Spielstand und eigene Songs bleiben erhalten.
en.Abbruch=The newer version stays. Nothing has been changed.
de.Abbruch=Die neuere Fassung bleibt. Es wurde nichts geändert.
en.Offen=Onno’s Piano is still open. Please close it, then click “Retry”.
de.Offen=Onnos Klavier ist noch offen. Bitte schließen und dann auf „Wiederholen“ klicken.
en.Behalten=Keep your progress, your own songs and your own sounds on this computer?%n%nYes: they stay in %1. Install the program there again and everything is back.%nNo: they are deleted.
de.Behalten=Sollen Spielstand, eigene Songs und eigene Klänge auf diesem Computer bleiben?%n%nJa: Sie bleiben in %1. Installierst du das Programm später wieder dorthin, ist alles da.%nNein: Sie werden gelöscht.
en.Sicher=Really delete your progress, songs, loops, lyrics and sounds? This cannot be undone.
de.Sicher=Spielstand, Songs, Loops, Liedtexte und Klänge wirklich löschen? Das lässt sich nicht rückgängig machen.
[Messages]
en.WizardLicense=The small print
en.LicenseLabel=It is short, and most of it is good news.
en.LicenseLabel3=Everything you play and build belongs to you. Please read the terms, you need to accept them before going on.
en.SelectTasksLabel2=One small question, then we can start. Click Next when you are ready.
en.FinishedHeadingLabel=Moin! Onno has moved in
en.FinishedLabel=Onno’s Piano is ready. Connect a keyboard, or just try it with the mouse.
en.ConfirmUninstall=Remove Onno’s Piano from this computer? The next question is whether your progress and songs stay.
en.UninstalledAll=Onno’s Piano has been removed. Onno is taking the next ferry.
de.WizardLicense=Das Kleingedruckte
de.LicenseLabel=Es ist kurz, und das meiste sind gute Nachrichten.
de.LicenseLabel3=Alles, was Sie spielen und bauen, gehört Ihnen. Bitte lesen Sie die Bedingungen. Weiter geht es, wenn Sie zustimmen.
de.SelectTasksLabel2=Eine kleine Frage noch, dann geht es los. Danach auf „Weiter“ klicken.
de.FinishedHeadingLabel=Moin! Onno ist eingezogen
de.FinishedLabel=Onnos Klavier ist fertig eingerichtet. Keyboard anschließen, oder erst mal mit der Maus ausprobieren.
de.ConfirmUninstall=Onnos Klavier von diesem Computer entfernen? Ob Spielstand und Songs bleiben, kommt gleich als eigene Frage.
de.UninstalledAll=Onnos Klavier ist entfernt. Onno nimmt die nächste Fähre.
[Tasks]
Name: "desktop"; Description: "{cm:Desktop}"
[InstallDelete]
; Symbole in der anderen Sprache und Reste einer halben Selbstaktualisierung, die sonst beim Start zurückgestellt würde
Type: files; Name: "{autoprograms}\Onnos Klavier.lnk"; Check: Unser('{autoprograms}\Onnos Klavier.lnk')
Type: files; Name: "{autoprograms}\Onno's Piano.lnk"; Check: Unser('{autoprograms}\Onno''s Piano.lnk')
Type: files; Name: "{autodesktop}\Onnos Klavier.lnk"; Check: Unser('{autodesktop}\Onnos Klavier.lnk')
Type: files; Name: "{autodesktop}\Onno's Piano.lnk"; Check: Unser('{autodesktop}\Onno''s Piano.lnk')
Type: files; Name: "{app}\daten\einspielen.txt"
Type: files; Name: "{app}\daten\gesperrt.txt"
Type: filesandordirs; Name: "{localappdata}\{#Eigen}\neu"
[Files]
Source: "{#Programm}\*"; DestDir: "{app}"; Excludes: "\Lieder\Eigene Songs\*"; Flags: ignoreversion recursesubdirs createallsubdirs
[Dirs]
Name: "{app}\Lieder\Eigene Songs"; Flags: uninsneveruninstall
[Icons]
Name: "{autoprograms}\{cm:Symbol}"; Filename: "{app}\Klavier.exe"
Name: "{autodesktop}\{cm:Symbol}"; Filename: "{app}\Klavier.exe"; Tasks: desktop
[Run]
Filename: "{app}\Klavier.exe"; Description: "{cm:Starten}"; Flags: nowait postinstall skipifsilent
Filename: "{app}\LIESMICH.txt"; Description: "{cm:Anleitung}"; Languages: de; Flags: shellexec nowait postinstall skipifsilent unchecked
Filename: "{app}\README.txt"; Description: "{cm:Anleitung}"; Languages: en; Flags: shellexec nowait postinstall skipifsilent unchecked
[Code]
var AltListe: TArrayOfString; AlteSprache: String; Loeschen: Boolean;

function Verweis(Datei: String): String; { Ziel einer Verknüpfung, leer wenn es keine gibt }
var Sh, V: Variant;
begin
  Result := ''; if not FileExists(Datei) then Exit;
  try Sh := CreateOleObject('WScript.Shell'); V := Sh.CreateShortcut(Datei); Result := V.TargetPath; except end;
end;
function InApp(Datei: String): Boolean; { liegt diese Datei in unserem Ordner? }
var A: String;
begin
  A := AddBackslash(ExpandConstant('{app}')); Result := (Datei <> '') and ((Pos(Lowercase(A), Lowercase(Datei)) = 1) or (Pos(Lowercase(GetShortName(A)), Lowercase(GetShortName(Datei))) = 1));
end;
function Unser(Datei: String): Boolean;
begin Result := InApp(Verweis(ExpandConstant(Datei))); end;

{ Was dem Menschen gehört. Dieselbe Liste wie Eigen() in quelltext\Aktuell.cs }
function IstEigen(R: String): Boolean;
begin
  Result := (Pos('Lieder/Eigene Songs/', R) = 1) or (Pos('Eigene Loops/', R) = 1) or (Pos('Eigene Liedtexte/', R) = 1) or (Pos('Eigene Klänge/', R) = 1) or (Pos('Eigene Studio-Songs/', R) = 1) or (Pos('Eigene Sets/', R) = 1) or (Pos('extras/', R) = 1) or (Pos('daten/eigene-', R) = 1) or (Pos('..', R) > 0) or (Pos(':', R) > 0);
end;
function Pfad(R: String): String;
begin StringChangeEx(R, '/', '\', True); Result := ExpandConstant('{app}\') + R; end;
procedure Lade(var L: TArrayOfString);
begin SetArrayLength(L, 0); LoadStringsFromFile(ExpandConstant('{app}\daten\dateien.txt'), L); end;

{ ---------- Einrichten ---------- }
function InitializeSetup(): Boolean;
begin
  AlteSprache := ''; RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{C65FBD6D-1F4D-430E-B22D-5BD50FED80F0}_is1', 'Inno Setup: Language', AlteSprache); Result := True;
end;
function Fremd(): Boolean; { eine persönliche Fassung erkennt man an daten\name.txt }
begin Result := FileExists(ExpandConstant('{app}\daten\name.txt')); end;
function NextButtonClick(Seite: Integer): Boolean;
begin
  Result := True; if (Seite = wpSelectDir) and FileExists(AddBackslash(WizardDirValue) + 'daten\name.txt') then begin SuppressibleMsgBox(CustomMessage('Fremd'), mbInformation, MB_OK, IDOK); Result := False; end;
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
var Z: TArrayOfString; Da, Hier: Int64;
begin
  Result := ''; if Fremd() then begin Result := CustomMessage('Fremd'); Exit; end;
  if LoadStringsFromFile(ExpandConstant('{app}\daten\fassung.txt'), Z) and (GetArrayLength(Z) > 0) and StrToVersion(Trim(Z[0]), Da) and StrToVersion('{#Fassung}', Hier) and (ComparePackedVersion(Da, Hier) > 0) then
    if SuppressibleMsgBox(FmtMessage(CustomMessage('Neuer'), [Trim(Z[0]), '{#Fassung}']), mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) <> IDYES then Result := CustomMessage('Abbruch');
end;
{ Vorher: Selbst geänderte Datendateien bekommen eine Sicherung mit der Endung .meins, wie bei der Selbstaktualisierung }
procedure Vorher();
var I, P: Integer; R, F: String;
begin
  Lade(AltListe); for I := 0 to GetArrayLength(AltListe) - 1 do begin P := Pos('|', AltListe[I]); if P < 2 then Continue; R := Copy(AltListe[I], P + 1, MaxInt); F := Pfad(R);
    if (Pos('daten/', R) = 1) and (Pos('/', Copy(R, 7, MaxInt)) = 0) and (ExtractFileExt(R) = '.txt') and (R <> 'daten/fassung.txt') and (R <> 'daten/update.txt') and FileExists(F) then
      try if CompareText(GetSHA256OfFile(F), Copy(AltListe[I], 1, P - 1)) <> 0 then CopyFile(F, F + '.meins', False); except end; end;
end;
{ Nachher: Was die alte Fassung mitbrachte und die neue nicht mehr hat, kann weg, sofern es niemand geändert hat }
procedure Nachher();
var Neu: TStringList; L: TArrayOfString; I, P: Integer; R, F: String;
begin
  Lade(L); Neu := TStringList.Create; try
    for I := 0 to GetArrayLength(L) - 1 do Neu.Add(Lowercase(Copy(L[I], Pos('|', L[I]) + 1, MaxInt))); Neu.Sorted := True;
    if Neu.Count > 100 then for I := 0 to GetArrayLength(AltListe) - 1 do begin P := Pos('|', AltListe[I]); if P < 2 then Continue; R := Copy(AltListe[I], P + 1, MaxInt); F := Pfad(R);
      if (Neu.IndexOf(Lowercase(R)) < 0) and not IstEigen(R) and FileExists(F) then try if CompareText(GetSHA256OfFile(F), Copy(AltListe[I], 1, P - 1)) = 0 then DeleteFile(F); except end; end;
  finally Neu.Free; end;
end;
{ Die Sprache des Installers gilt im Programm. Eine spätere Wahl im Programm überschreibt der Installer nur, wenn man hier bewusst eine andere nimmt }
procedure Sprache();
var M: String;
begin
  SaveStringToFile(ExpandConstant('{app}\daten\sprache.txt'), AnsiString(ActiveLanguage), False); M := ExpandConstant('{userappdata}\{#Eigen}\sprache.txt');
  if (AlteSprache <> ActiveLanguage) and FileExists(M) then SaveStringToFile(M, AnsiString(ActiveLanguage), False);
end;
procedure CurStepChanged(Schritt: TSetupStep);
begin if Schritt = ssInstall then Vorher(); if Schritt = ssPostInstall then begin Nachher(); Sprache(); end; end;

{ ---------- Entfernen ---------- }
function InitializeUninstall(): Boolean;
begin
  Result := True; while CheckForMutexes('{#Eigen}') do if SuppressibleMsgBox(CustomMessage('Offen'), mbInformation, MB_RETRYCANCEL, IDCANCEL) <> IDRETRY then begin Result := False; Exit; end;
end;
procedure WegMit(Muster: String);
begin DelTree(ExpandConstant('{app}\') + Muster, False, True, False); end;
{ Dateien, die die Selbstaktualisierung gebracht hat, kennt der Installer nicht. Sie stehen in daten\dateien.txt }
procedure Aufraeumen();
var L: TArrayOfString; I, P: Integer; R, W: String;
begin
  if RegQueryStringValue(HKCU, 'Control Panel\Desktop', 'SCRNSAVE.EXE', W) and InApp(W) then RegDeleteValue(HKCU, 'Control Panel\Desktop', 'SCRNSAVE.EXE');
  if Unser('{userdesktop}\Onnos Klavier.lnk') then DeleteFile(ExpandConstant('{userdesktop}\Onnos Klavier.lnk')); if Unser('{userdesktop}\Onno''s Piano.lnk') then DeleteFile(ExpandConstant('{userdesktop}\Onno''s Piano.lnk'));
  Lade(L); for I := 0 to GetArrayLength(L) - 1 do begin P := Pos('|', L[I]); if P < 2 then Continue; R := Copy(L[I], P + 1, MaxInt); if not IstEigen(R) then DeleteFile(Pfad(R)); end;
  WegMit('*.alt'); WegMit('*.neu'); WegMit('*.weg'); WegMit('daten\*.alt'); WegMit('daten\*.neu'); WegMit('daten\*.weg'); WegMit('motor\*.alt'); WegMit('motor\*.weg');
  DeleteFile(ExpandConstant('{app}\daten\dateien.txt')); DeleteFile(ExpandConstant('{app}\daten\sprache.txt')); DeleteFile(ExpandConstant('{app}\daten\einspielen.txt')); DeleteFile(ExpandConstant('{app}\daten\gesperrt.txt'));
  DelTree(ExpandConstant('{localappdata}\{#Eigen}'), True, True, True); DelTree(ExpandConstant('{%TEMP}\{#Eigen}-klaenge'), True, True, True);
end;
{ Leere Ordner von innen nach außen. RemoveDir löscht nur, was wirklich leer ist }
procedure LeereOrdner(O: String; Tief: Integer);
var S: TFindRec;
begin
  if (Tief < 8) and FindFirst(AddBackslash(O) + '*', S) then try repeat if (S.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0) and (S.Attributes and 1024 = 0) and (S.Name <> '.') and (S.Name <> '..') then LeereOrdner(AddBackslash(O) + S.Name, Tief + 1); until not FindNext(S); finally FindClose(S); end;
  RemoveDir(O);
end;
procedure EigenesLoeschen();
begin
  DelTree(ExpandConstant('{app}\Lieder\Eigene Songs'), True, True, True); DelTree(ExpandConstant('{app}\Eigene Loops'), True, True, True); DelTree(ExpandConstant('{app}\Eigene Liedtexte'), True, True, True); DelTree(ExpandConstant('{app}\Eigene Klänge'), True, True, True); DelTree(ExpandConstant('{app}\Eigene Studio-Songs'), True, True, True); DelTree(ExpandConstant('{app}\Eigene Sets'), True, True, True);
  WegMit('daten\eigene-*'); WegMit('daten\*.meins'); DelTree(ExpandConstant('{userappdata}\{#Eigen}'), True, True, True);
end;
procedure CurUninstallStepChanged(Schritt: TUninstallStep);
begin
  if Schritt = usUninstall then begin
    { Voreinstellung und stilles Entfernen: behalten }
    Loeschen := (SuppressibleMsgBox(FmtMessage(CustomMessage('Behalten'), [ExpandConstant('{app}')]), mbConfirmation, MB_YESNO, IDYES) = IDNO) and (SuppressibleMsgBox(CustomMessage('Sicher'), mbError, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES);
    Aufraeumen(); end;
  if Schritt = usPostUninstall then begin if Loeschen then EigenesLoeschen(); if DirExists(ExpandConstant('{app}')) then LeereOrdner(ExpandConstant('{app}'), 0); end;
end;
