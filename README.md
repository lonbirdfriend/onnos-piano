# Onno’s Piano · Onnos Klavier

A piano program for the browser, Windows, Mac and Linux that wants to be fun first. Plug in a keyboard, pick an instrument, play. It is free, has no ads and nothing to buy, and its source code is open.

*Deutsche Kurzfassung [weiter unten](#auf-deutsch).*

What is in it:

- around 350 songs with falling notes, sheet music, fingering and lyrics, from nursery rhymes to the Moonlight Sonata
- a learning path with over 120 short lessons, plus training for notes, rhythm, ear, chords and scales
- 55 instruments, a looper with beats, and a studio with about 2,900 blocks for building your own songs
- Onno, an East Frisian seagull with opinions. He lives in a tea room you can furnish. Practising earns Kluntjes, his play money. Real money cannot buy them

**The DJ set** is a board of tiles, each one a short piece of music. Tap a tile and it plays along in time. Twelve ready-made sets are included, any pack can be turned into a new one with one tap, and you can add your own notes and recordings. In a room up to eight people play on the same board, each on their own device. There is no chat, no names and no list of rooms: everyone is an animal, and whoever opened the room decides who comes in.

The program speaks German and English. It works with any keyboard or digital piano that has USB MIDI. An acoustic piano works too: switch on “Piano by microphone” and the program listens, on your device only. A mouse and a computer keyboard are enough to try it out. It was developed with a Roland A-500S (49 keys), other sizes have only been tested with simulated input.

It all began as a Christmas present for a little cousin. We liked it so much that we just kept building.

**This program was built with AI.** The code, the drawings and much of the text were made with the help of AI. A human decided what went in and what did not.

## Play

- **In the browser:** on the project website, no installation. Chrome and Edge can talk to a MIDI keyboard, other browsers depend on their Web MIDI support.
- **On Windows 10 or 11:** download `Onnos-Klavier-Setup.exe` from the [latest release](../../releases/latest) and run it. It needs no administrator rights. The installer is not code-signed, so Windows may warn you: “More info”, then “Run anyway”.
- **On a Mac:** open `Onnos-Klavier-Mac.dmg` from the [latest release](../../releases/latest) and drag Onno into your applications folder. macOS 13.3 or newer. Details in [app/mac/LIES.md](app/mac/LIES.md) (in German).
- **On Linux:** unpack `Onnos-Klavier-Linux.tar.gz` and run `./einrichten.sh` (no root needed), or install `onnos-klavier_all.deb`, both from the [latest release](../../releases/latest). It uses a browser you already have, preferably Chromium or Chrome, and works offline. Details in [app/linux/LIES.md](app/linux/LIES.md) (in German).

The Windows program works offline. If an update source is set, it looks for a new version at most once a day and installs it only if the signature is valid. You can turn that off under “For grown-ups”.

## Build for Windows

You only need Windows 10 or 11. The compiler (C# 5, .NET Framework 4) is part of Windows.

```powershell
powershell -ExecutionPolicy Bypass -File werkzeug\bauen.ps1 -Fassung 0.1     # ausgabe\Klavier.exe
powershell -ExecutionPolicy Bypass -File werkzeug\packen.ps1 -Fassung 0.1    # ausgabe\programm, ready to run
powershell -ExecutionPolicy Bypass -File werkzeug\installer.ps1              # optional, needs Inno Setup 6
```

Then start `ausgabe\programm\Klavier.exe`. `packen.ps1` warns about details only the publisher can fill in. For your own use you can ignore that.

For development use Git Bash. `werkzeug/buehne.sh .` builds a test version in `ausgabe/b`, and `werkzeug/pruefe.sh . <name> <group>` runs one group of self-tests there, for example `studio` or `kind`. The groups are listed in `quelltext/SeiteProgramme.cs`.

## Build for the web

The web version compiles the same source files with the symbol `NETZ`. `netz/huelle` replaces the WPF classes, `netz/bruecke` connects sound and files, and the sound engine is `netz/klang`. You need the .NET 10 SDK, Node and Python 3.

```
python netz/bau.py       # website, web version and sounds, ready in fertig/
```

On Vercel, `vercel.json` runs the same build through `netz/vercel.sh`.

Accounts, song sharing and problem reports are optional. How to set them up is described in `netz/konto/EINRICHTEN.md` (in German).

## Where things are

| Folder | Contents |
|---|---|
| `quelltext` | program source, shared by Windows and web |
| `app` | wrappers for Android, iOS, Mac and Linux |
| `api` | small server functions for the website |
| `inhalt` | songs, lessons, texts, furniture and clothes, licences, libraries |
| `klaenge-klein` | sounds as SF3, Ogg and FLAC |
| `netz` | web version, sound engine, accounts, database |
| `webseite` | website |
| `werkzeug` | scripts for building, testing and packing |

Names in the code are German. Most content is plain text, so you can add songs, jokes, clothes or furniture without writing code.

## Your own version

A copy you build yourself has no accounts, no board and does not talk to our database. If you pass on a changed version, please give it your own name, symbol and contact details: `inhalt/daten/kauf.txt`, `inhalt/daten/online.txt` and `webseite/werte.json`. Accounts then need a database of your own, see [netz/konto/EINRICHTEN.md](netz/konto/EINRICHTEN.md) (German).

## Contributing

Bug reports, translations, songs and code are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. Found a security problem? See [SECURITY.md](SECURITY.md).

## Licence

The source code and the project’s own content are licensed under the [GNU Affero General Public License, version 3](LICENSE). This choice is provisional and may still change. Versions already published keep the licence they came with.

Sounds, scores, fonts, icons and libraries made by others keep their own licences. They are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) and, piece by piece, in `inhalt/lizenzen`. What you play, record and build with the program is yours.

Onno’s Piano is not a Roland product and is not connected with Roland.

## Coffee

If you like the program, you can [buy us a coffee](https://buymeacoffee.com/federbox). It is voluntary and unlocks nothing, because nothing is locked.

---

## Auf Deutsch

Onnos Klavier ist ein Klavierprogramm für den Browser, Windows, Mac und Linux. Es ist kostenlos, ohne Werbung, ohne Käufe und quelloffen. Keyboard per USB anstecken und losspielen: rund 350 Lieder, über 120 Lektionen, 55 Instrumente, Looper, Studio und Onno, eine ostfriesische Möwe mit Meinung. Angefangen hat alles als Weihnachtsgeschenk für eine kleine Cousine.

Neu ist **das DJ-Set**: ein Brett voller Kacheln, jede ein kurzes Stück Musik. Antippen, und sie läuft im Takt mit. Zwölf fertige Sets liegen bereit, aus jedem Paket wird mit einem Tipp ein neues, und eigene Töne und Aufnahmen passen auch hinein. In einem Raum spielen bis zu acht Leute auf demselben Brett, jeder auf seinem Gerät. Es gibt keinen Chat, keine Namen und keine Liste der Räume: Jeder ist ein Tier, und wer den Raum aufgemacht hat, lässt die anderen herein.

- **Installieren:** `Onnos-Klavier-Setup.exe` aus der [neuesten Fassung](../../releases/latest) laden und starten. Administratorrechte braucht es nicht. Falls Windows warnt: „Weitere Informationen“, dann „Trotzdem ausführen“.
- **Mac:** `Onnos-Klavier-Mac.dmg` öffnen und Onno in den Programme-Ordner ziehen. Ab macOS 13.3. Mehr in [app/mac/LIES.md](app/mac/LIES.md).
- **Linux:** `Onnos-Klavier-Linux.tar.gz` auspacken und `./einrichten.sh` starten, oder `onnos-klavier_all.deb` installieren. Gebraucht wird ein Browser, am besten Chromium oder Chrome. Mehr in [app/linux/LIES.md](app/linux/LIES.md).
- **Selbst bauen:** `werkzeug\bauen.ps1 -Fassung 0.1`, danach `werkzeug\packen.ps1 -Fassung 0.1`. Der Compiler steckt schon in Windows.
- **Mitmachen:** siehe [CONTRIBUTING.md](CONTRIBUTING.md), gern auf Deutsch.
- **Lizenz:** vorläufig [AGPL-3.0](LICENSE). Fremde Bestandteile haben eigene Lizenzen, siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **Mit KI gebaut:** Quelltext, Zeichnungen und viele Texte sind mit Hilfe von KI entstanden. Was hineinkommt, hat ein Mensch entschieden.
- **Kaffee:** [freiwillig](https://buymeacoffee.com/federbox). Es schaltet nichts frei, denn es ist nichts gesperrt.
