# Onnos Klavier im Microsoft Store: alles zum Einreichen

Stand 26.12.2026, Fassung 1.1. Kopierfertiges steht in Kästen. Zahlen kommen aus `python werkzeug/zahlen.py`, bei einer neuen Fassung dort nachsehen.

## Reihenfolge

1. **Konto**: https://storedeveloper.microsoft.com, Einzelkonto, kostenlos. Privates Microsoft-Konto nehmen, Ausweis und Selfie bereithalten. Ein Wechsel zum Firmenkonto geht später nicht.
2. **Namen reservieren**: Partner Center, „Apps und Spiele“, „Neues Produkt“, „MSIX- oder PWA-App“. Zuerst `Onnos Klavier`, danach in der Produktverwaltung zusätzlich `Onno’s Piano`. Den Strich aus dem Kasten unten kopieren, es ist der gebogene (’). Beide Namen stehen so im Paket, fehlt einer, lehnt der Store es ab.
3. **Identität eintragen**: „Produktverwaltung“, „Produktidentität“. Die drei Werte Zeichen für Zeichen nach `werkzeug/store/angaben.txt`:
   | im Partner Center | in angaben.txt |
   |---|---|
   | Package/Identity/Name | `name=` |
   | Package/Identity/Publisher | `herausgeber=` |
   | Package/Properties/PublisherDisplayName | `herausgeber_name=` |
4. **Paket bauen**: den Zweig `app-store` hochladen und `[paket]` in die Nachricht schreiben. Am Lauf „Store“ hängt danach `Onnos-Klavier-msix`, darin `Onnos-Klavier.msix`. Steht der Ablauf einmal auf `main`, geht es auch mit „Run workflow“. Warnt der Lauf noch vor Platzhaltern, stimmt Schritt 3 nicht.
5. **Übermittlung anlegen** und die Seiten unten ausfüllen. Hochladen lässt sich die `.msix`, wie sie ist. Unterschreiben muss sie niemand, das macht der Store.
6. **Nächste Fassung**: Nummer erhöhen (1.2 wird zu 1.2.0.0, die letzte Stelle bleibt 0), neu bauen, neue Übermittlung.

## Preise und Verfügbarkeit
Alle Märkte, öffentlich, auffindbar, so bald wie möglich. Grundpreis **Kostenlos**, keine Testversion.

## Eigenschaften

| Feld | Eintrag |
|---|---|
| Kategorie | Musik |
| Zweite Kategorie | Bildung |
| Greift auf persönliche Informationen zu? | Ja (Mikrofon, nur wenn jemand aufnimmt. Win32-Programme brauchen die Datenschutzerklärung ohnehin) |
| Datenschutzerklärung | https://onnos-piano.vercel.app/datenschutz.html |
| Datenschutzerklärung, englischer Eintrag, falls getrennt gefragt | https://onnos-piano.vercel.app/en/privacy.html |
| Webseite | https://onnos-piano.vercel.app |
| Support | die E-Mail-Adresse aus dem Impressum |
| Systemanforderungen, mindestens | Maus und Tastatur. Den Arbeitsspeicher frei lassen, dafür gibt es keine Messung. Platz braucht das Programm rund 200 MB |
| Systemanforderungen, empfohlen | Keyboard oder Digitalpiano mit USB-MIDI, Mikrofon |

Bei den Produkterklärungen nur ankreuzen, was stimmt: kein Kauf im Programm, keine Käufe außerhalb des Stores, keine laufende KI im Programm.

## Altersfreigabe (IARC)
Kategorie: weder Spiel noch soziales Netz, sondern **Hilfsprogramm, Produktivität, Kommunikation oder Sonstiges**. Die Fragen heißen nicht jedes Mal gleich, darum hier nach Thema:

| Thema | Antwort | Warum |
|---|---|---|
| Gewalt | Ja, nur gezeichnet und harmlos | In einem der kleinen Spiele wird auf Hühner aus dem Comic geschossen. Kein Blut, keine Menschen |
| Angst und Schrecken | Nein | |
| Sexuelles, Nacktheit | Nein | |
| Schimpfwörter | Nein | |
| Alkohol, Tabak, Drogen | Nein, nichts wird gezeigt oder beworben | Tee zählt nicht. In alten Volksliedern kommt Wein als Wort vor. Fragt der Bogen ausdrücklich nach Erwähnungen: Ja, selten |
| Glücksspiel, auch gespielt | Nein | Die Spielekiste sind Geschicklichkeitsspiele, nichts wird gesetzt |
| Käufe im Programm, Zufallskäufe | Nein | Spielwährung gibt es nur fürs Üben |
| Nutzer reden miteinander oder zeigen sich Inhalte | **Ja, sie zeigen sich Inhalte** | Mit freiwilligem Konto lässt sich ein eigener Song mit Titel und ausgedachtem Namen auf dem Board zeigen. Songs gehen auch per Link hinaus, ohne Konto. Kein Chat, keine Kommentare, keine Bilder, keine Aufnahmen. Songs und Künstler lassen sich auf dem Board melden und ausblenden, die Regeln bestätigt man vor dem Veröffentlichen |
| Standort wird geteilt | Nein | |
| Freier Zugang ins Internet | Nein | Verweise gehen im gewöhnlichen Browser auf |

Der Eintrag richtet sich an alle, die Klavier lernen wollen, nicht an Kinder. Eine Angabe „für Kinder gemacht“ mit Nein beantworten.

## Pakete
`Onnos-Klavier.msix` hochladen. Gerätefamilie nur **Windows Desktop**. Windows 10 ab 1809, Windows 11, 64 Bit.

## Store-Eintrag Deutsch (de-DE)

**Name**
```
Onnos Klavier
```
**Kurzbeschreibung**
```
Klavier lernen mit einer Möwe, die alles besser weiß. Lektionen, Lieder, ein Looper und ein ganzes Studio. Mit Keyboard schöner, zum Ausprobieren reicht die Computertastatur.
```
**Beschreibung**
```
Moin. Irgendwo steht ein Keyboard herum, das seit Weihnachten keiner angefasst hat? Dann mal her damit.

Onnos Klavier zeigt dir, welche Taste dran ist, und wartet, bis sie kommt. Kein Zeitdruck, kein strenger Blick. Na ja, ein bisschen: Onno ist eine Möwe, trinkt zu viel Tee und hat zu allem eine Meinung.

LERNEN
125 kurze Lektionen in acht Stufen, von „Wie sitzt man da eigentlich?“ bis zu Stücken mit beiden Händen. Dazu eine kleine Übung für jeden Tag und Training für Noten, Rhythmus, Gehör, Akkorde und Tonleitern.

SPIELEN
Rund 350 Stücke, von „Alle meine Entchen“ bis zur Mondscheinsonate. Als fallende Balken, als richtige Noten oder beides. Du kannst langsam üben, mitspielen oder erst mal nur zuhören. Schwere Stellen lassen sich einzeln üben, Noten lassen sich drucken. Eigene Lieder kommen als MIDI-Datei dazu.

SELBER MACHEN
55 Instrumente, einige davon vernünftig. Ein Looper mit sechs Spuren. Und ein Studio mit rund 2.900 Bausteinen, in dem aus Beat, Bass und Akkordeon ein Song wird. Den gibt es am Ende als MP3 oder WAV.

WAS DU BRAUCHST
Am schönsten ist ein Keyboard oder Digitalpiano mit USB-MIDI, am besten mit 49 bis 88 Tasten. Das Programm erkennt es von selbst. Zum Ausprobieren reichen Maus und Computertastatur. Das Mikrofon ist freiwillig und nur für eigene Klänge im Studio da. Ein akustisches Klavier hört das Programm nicht.

WAS ES KOSTET
Nichts. Keine Werbung, kein Abo, nichts zu kaufen. Wer mag, kann freiwillig einen Tee ausgeben. Im Programm ändert das nichts.

Ein Konto brauchst du nicht, Internet auch nicht. Was du spielst und aufnimmst, bleibt auf deinem Computer, solange du es nicht teilst oder dich anmeldest. Wer mag, legt sich ein kostenloses Konto an: Dann liegt der Spielstand auf jedem Gerät, und eigene Songs dürfen aufs Board. Wenn du das Programm deinstallierst, räumt Windows auch deine eigenen Songs mit weg. Was du behalten willst, sicherst du vorher.

Das Programm spricht Deutsch und Englisch. Onno spricht außerdem ein bisschen Platt, das lässt sich nicht abstellen.

Programm, Zeichnungen und viele Texte sind mit Hilfe von KI entstanden, der Quelltext ist offen. Im Programm selbst läuft keine KI.
```
**Produktfunktionen** (je Zeile ein Feld)
```
125 kurze Lektionen in acht Stufen
Rund 350 Stücke zum Üben, Mitspielen und Anhören
Wartet beim Üben, bis der richtige Ton kommt
Fallende Balken, Notenblatt, Notennamen und Fingersatz, einzeln an- und ausschaltbar
Erkennt Keyboards und Digitalpianos mit USB-MIDI von selbst
55 Instrumente zum Drauflosspielen
Looper mit sechs Spuren und sieben Beats
Studio mit rund 2.900 Bausteinen, Export als MP3 oder WAV
Training für Noten, Rhythmus, Gehör, Akkorde und Tonleitern
Eigene Lieder als MIDI-Datei, eigene Klänge übers Mikrofon
Bis zu sechs Spielstände an einem Computer
Funktioniert ohne Internet und ohne Konto
```
**Suchbegriffe** (höchstens sieben, je höchstens 30 Zeichen)
```
Klavier lernen
Keyboard lernen
Piano
Noten lernen
MIDI Keyboard
Looper
Musik machen
```
**Bildunterschriften**, Bilder aus `ausgabe/store-bilder/de`
```
Die Startseite: 55 Instrumente zum Drauflosspielen
Ein Lied mit fallenden Balken und Text zum Mitsingen
Dasselbe als Notenblatt, mit Fingersatz
Der Lernweg: 125 kurze Lektionen
Das Studio: Bausteine auf Spuren ziehen, fertig ist der Song
Der Looper: aufnehmen, läuft, noch was dazu
Rund 350 Stücke, nach Schwierigkeit sortiert
Fürs Üben gibt es Kluntjes, und die landen in Onnos Stube
```
**Copyright**
```
© 2026 Leon Janssen. Quelltext unter der AGPL 3.0. Klänge, Noten und Bibliotheken anderer unter ihren eigenen Lizenzen, nachzulesen im Programm.
```
**Zusätzliche Lizenzbedingungen**
```
Es gelten die Lizenzbedingungen im Programm: „Für Erwachsene“, „Über das Programm“, „Lizenzbedingungen“.
```

## Store-Eintrag Englisch (en-US)

**Name**
```
Onno’s Piano
```
**Kurzbeschreibung**
```
Learn the piano with a gull who knows better. Lessons, songs, a looper and an entire studio. A keyboard helps; your computer’s will do for a first try.
```
**Beschreibung**
```
Somewhere in the house there is a keyboard nobody has touched since Christmas. This is for that.

Onno’s Piano shows you which key comes next and waits until you find it. There is no clock and very little judgement. Onno, who is a gull, drinks too much tea and has opinions, but he keeps most of them short.

LEARN
125 brief lessons in eight stages, from how to sit down to pieces for both hands. There is a small exercise for each day, and training for reading music, rhythm, ear, chords and scales.

PLAY
Around 350 pieces, from nursery rhymes to the Moonlight Sonata. Have them as falling bars, as proper sheet music, or both. Practise slowly, play along, or simply listen and call it research. Difficult passages can be practised on their own and sheet music can be printed. Your own songs can join in as MIDI files.

MAKE SOMETHING
55 instruments, some of them sensible. A looper with six tracks. And a studio with about 2,900 blocks, in which a beat, a bass and an accordion may become a song. You can export the result as MP3 or WAV. What the neighbours do with it is up to them.

WHAT YOU NEED
Ideally a keyboard or digital piano with USB MIDI and 49 to 88 keys. The program recognises it by itself. A mouse and a computer keyboard will do for a first try. The microphone is optional and only used to record sounds of your own in the studio. The program can’t hear an acoustic piano.

WHAT IT COSTS
Nothing. No adverts, no subscription, nothing to buy. If you insist, you may buy Onno a cup of tea. It changes nothing in the program.

No account is needed and no internet either. What you play and record stays on your computer unless you share it or sign in. If you like, a free account keeps your progress on every device and lets you put your own songs on the board. If you uninstall the program, Windows clears away your own songs as well, so copy anything you’re fond of first.

The program speaks English and German. Onno also speaks a little Low German. This cannot be switched off.

The program, its drawings and much of its text were made with the help of AI, and the source code is open. No AI runs in the program itself.
```
**Produktfunktionen**
```
125 brief lessons in eight stages
Around 350 pieces to practise, play along with or listen to
Waits for the right note when you practise
Falling bars, sheet music, note names and fingering, each on or off as you like
Recognises keyboards and digital pianos with USB MIDI by itself
55 instruments to play straight away
Looper with six tracks and seven beats
Studio with about 2,900 blocks, export as MP3 or WAV
Training for reading music, rhythm, ear, chords and scales
Your own songs as MIDI files, your own sounds by microphone
Up to six players on one computer
Works without the internet and without an account
```
**Suchbegriffe**
```
learn piano
piano lessons
keyboard practice
sheet music
MIDI keyboard
looper
music studio
```
**Bildunterschriften**, Bilder aus `ausgabe/store-bilder/en`
```
The home page: 55 instruments, ready when you are
A song with falling bars, and words if you feel like singing
The same idea as sheet music, with fingering
The learning path: 125 brief lessons
The studio: drag blocks onto tracks until it is a song
The looper: record, let it run, add some more
Around 350 pieces, sorted by difficulty
Practice earns Kluntjes, which end up in Onno’s parlour
```
**Copyright**
```
© 2026 Leon Janssen. Source code under the AGPL 3.0. Sounds, scores and libraries by others under their own licences, listed in the program.
```
**Zusätzliche Lizenzbedingungen**
```
The licence terms shown in the program apply: “For grown-ups”, “About the program”, “Licence terms”.
```

## Bilder
Je Sprache acht Bildschirmfotos (PNG, 1920 x 1080, erlaubt ab 1366 x 768, höchstens zehn), dazu `zeichen-300.png` für „1:1 App tile icon“. Neu machen aus `medien/programm`, im Hauptordner:
```
python -c "from PIL import Image;import os
for s in ('de','en'):
  os.makedirs('ausgabe/store-bilder/'+s,exist_ok=True)
  for n,b in enumerate('startseite lied-balken lied-notenblatt lernweg studio looper lieder zimmer'.split(),1): Image.open('medien/programm/%s/%s.webp'%(s,b)).convert('RGB').resize((1920,1080),Image.LANCZOS).save('ausgabe/store-bilder/%s/%d-%s.png'%(s,n,b))
Image.open('webseite/bild/icon-512.png').resize((300,300),Image.LANCZOS).save('ausgabe/store-bilder/zeichen-300.png')"
```

## Übermittlungsoptionen

**Eingeschränkte Berechtigung `runFullTrust`** (englisch, das lesen die Prüfer)
```
Onno's Piano is an existing Win32 desktop application (WPF, .NET Framework 4) packaged as MSIX. It needs runFullTrust because it is not a UWP app: it runs as a normal desktop process at medium integrity, talks to USB MIDI keyboards and audio devices through the classic Windows APIs (winmm, WASAPI) and loads the native libraries FluidSynth, libsndfile and SDL3 that ship inside the package. It does not require administrator rights, installs no drivers or services, does not write to its installation folder and does not download or run any additional code. All user data is stored in the package's LocalState folder.
```
**Falls nach dem Mikrofon gefragt wird**
```
The microphone is used only when the user presses the record button in the Studio to record a sound of their own, for at most 15 seconds at a time. The recording stays on the device. Everything else works without a microphone.
```
**Hinweise für die Zertifizierung**
```
No account, no sign-in and no internet connection are needed for lessons, songs, instruments, looper and studio. No special hardware is needed either: a USB MIDI keyboard is optional.

How to test in five minutes:
1. Start the app and press any key on the title screen. The app is in German on a German system and in English otherwise. To switch: question mark at the top, language buttons at the bottom of that panel.
2. Play with the mouse on the on-screen keys, or with the computer keyboard (A S D F G H J K are the white keys from C).
3. Songs page: open any piece and choose "Play along" or "Listen".
4. Studio page: press Play. The microphone is only used if you record a sound of your own there. If access is denied, a message says so and everything else keeps working.
5. Close the app and start it again: progress and the song in the Studio are still there. They are stored in the package's LocalState folder.

Optional account (person icon at the top right): sign-in happens in the default browser and returns to the app. It syncs progress and lets a user publish a Studio song on the online board under a name picked from a list, after agreeing to the rules (https://onnos-piano.vercel.app/en/rules.html). The board itself opens in the browser. Every song and artist there can be reported and hidden, songs containing recordings are refused, and titles are filtered. The account and everything published can be deleted on the website. Test account: [E-MAIL] / [PASSWORD]

Files ending in .song are songs made in the Studio. Double-clicking one opens it there. On the very first start the title screen comes first.

The app never updates itself, updates come from the Store. There are no in-app purchases. The currency in the game-like part (Kluntjes) can only be earned by practising and cannot be bought. A button ("Buy Onno a cup of tea", under the person icon and under "For grown-ups") opens buymeacoffee.com in the default browser for a voluntary donation. Nothing is unlocked or given in return.

One of the small games shows cartoon chickens being shot at. No blood, no people.

Songs can also be sent as a link, without an account. The page behind it has a Report button. The sender can switch the link off, which deletes the song. Links nobody opens for twelve months are deleted.

If you run the Windows App Certification Kit: the optional "Blocked executables" test reports names such as "cmd" or "reg" in .sf3, .ogg and .flac files. These are three-letter coincidences in compressed audio. Process.Start is used to open web links, to show a folder in Explorer and to restart the app after a language change.
```

## Entschieden und warum
- **Spendenknopf bleibt.** Die Regeln des Stores (10.8, Fassung 7.20) erlauben freiwillige Spenden über einen sicheren Anbieter, solange es dafür nichts Digitales gibt. So ist es hier. Bei Apple und Google sieht das anders aus, siehe B14.
- **Kein Windows-Bildschirmschoner** in der Store-Fassung. Windows startet ihn von außen und kommt an den Paketordner nicht heran. Onno geht im Programm trotzdem spazieren.
- **Kein Knopf für ein Desktop-Symbol.** Ein Verweis auf das Programm im Paketordner ginge nach der nächsten Fassung ins Leere. Das Startmenü macht das selbst.
- **Eigenes liegt im Datenordner vom Paket**, `%LOCALAPPDATA%\Packages\…OnnosKlavier…\LocalState`. „Ordner öffnen“ bei den Songs führt hin. Beim Deinstallieren ist er weg.
- **Spielstände der Fassung von der Webseite** übernimmt die Store-Fassung nicht. Beide lassen sich nebeneinander installieren, aber nicht gleichzeitig öffnen.
- **Mindestens Windows 10 1809.** Älteres kennt MSIX nur halb, und .NET Framework 4.7.2 ist ab dort schon dabei.
