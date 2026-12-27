# Google Play: Texte und Antworten

Stand: Dezember 2026, passend zu Fassung 1.1. Was sich an der App ändert, muss auch hier stimmen. Hintergründe zu den Regeln stehen in der Recherche zu den App-Läden, Abschnitt 2.

## 1. Eintrag im Laden

| Feld | Deutsch (Standard) | English |
|---|---|---|
| Name (höchstens 30 Zeichen) | Onnos Klavier | Onno’s Piano |
| Kurzbeschreibung (höchstens 80) | Klavier lernen mit einer Möwe, die alles besser weiß. Ohne Werbung, ohne Abo. | Learn piano with a seagull who knows best. No ads, no subscription. |
| Kategorie | Musik & Audio | Music & Audio |
| Webseite | `seite` aus `app/werte.json` | dieselbe Adresse mit `/en/` |
| Datenschutzerklärung | `…/datenschutz.html` | `…/en/privacy.html` |

### Lange Beschreibung, Deutsch

Onno ist eine Möwe und weiß alles besser. Klavier lernst du bei ihm trotzdem.

LERNEN
• 125 kurze Lektionen, von der ersten Taste bis zum ganzen Lied
• Die App wartet, bis der richtige Ton kommt
• Mit Noten, mit Buchstaben oder nur mit leuchtenden Tasten

SPIELEN
• Über 300 Lieder zum Mitspielen
• 55 Instrumente, vom Flügel bis zur Ukulele
• Auf dem Bildschirm oder auf deinem eigenen Keyboard, mit USB-Kabel oder über Bluetooth

SELBER MACHEN
• Ein Studio mit Schlagzeug, Bass und so vielen Spuren, wie du brauchst
• Looper und eigene Klänge aus dem Mikrofon
• Fertige Songs als Datei speichern oder auf dem Board zeigen

FAIR
• Kostenlos, ohne Werbung, ohne Käufe in der App
• Läuft ohne Internet und ohne Konto
• Mit Konto liegt dein Spielstand auf mehreren Geräten. Das ist freiwillig
• Der Quelltext ist offen

Für Keyboards brauchst du ein Modell mit USB-Anschluss und den passenden Adapter fürs Telefon, oder eines mit Bluetooth-MIDI. Ohne Keyboard geht es genauso.

### Full description, English

Onno is a seagull and he knows best. You will learn the piano with him anyway.

LEARN
• 125 short lessons, from your first key to a whole song
• The app waits until you play the right note
• With sheet music, with letters or just with glowing keys

PLAY
• More than 300 songs to play along with
• 55 instruments, from grand piano to ukulele
• On the screen or on your own keyboard, by USB cable or Bluetooth

MAKE YOUR OWN
• A studio with drums, bass and as many tracks as you need
• A looper, and your own sounds from the microphone
• Save finished songs as a file or show them on the board

FAIR
• Free, no ads, no in-app purchases
• Works offline and without an account
• With an account your progress follows you to other devices. That is optional
• The source code is open

To connect a keyboard you need one with a USB port and the right adapter for your phone, or one with Bluetooth MIDI. It works just as well without.

### Bilder

| Was | Maß | Stand |
|---|---|---|
| Symbol | 512 x 512, PNG, ohne runde Ecken (Google rundet selbst) | `webseite/bild/icon-rand-512.png` passt |
| Vorstellungsgrafik | 1024 x 500, PNG oder JPG | muss noch gemacht werden |
| Bildschirmfotos Telefon | 2 bis 8, quer, kurze Seite ab 1080 Pixel | aus der App, je Sprache |
| Bildschirmfotos Tablet 7 und 10 Zoll | bis 8 | aus der App, je Sprache |

Nicht kindlich gestalten und keine Kinder zeigen, sonst kann Google die App als an Kinder gerichtet einstufen (Abschnitt 3).

## 2. Data Safety

**Werden Daten erhoben oder geteilt? / Does your app collect or share user data?** Ja, erhoben. Nein, nicht geteilt. *Yes, collected. No, not shared.* (Supabase, Vercel und GitHub arbeiten im Auftrag. Das zählt bei Google nicht als Teilen. Ausnahme sind veröffentlichte Songs und Problemberichte: Das löst der Nutzer selbst aus, auch das zählt nicht.)

**Verschlüsselt übertragen? / Encrypted in transit?** Ja. *Yes.* Unverschlüsselte Verbindungen lässt die App nicht zu.

**Kann man die Löschung verlangen? / Can users request deletion?** Ja, in der App unter Konto und auf der Webseite. *Yes, in the app under Account and on the website.*

| Art (Deutsch / English) | Erhoben | Freiwillig | Zweck |
|---|---|---|---|
| E-Mail-Adresse / Email address | ja, nur mit Konto | ja / optional | Kontoverwaltung / Account management |
| Nutzer-IDs / User IDs (Kontonummer, Spielname) | ja, nur mit Konto | ja / optional | Kontoverwaltung, App-Funktion / Account management, App functionality |
| Name / Name | ja, wenn Google oder Apple ihn bei der Anmeldung mitschicken. Benutzt wird er nicht | ja / optional | Kontoverwaltung / Account management |
| Fotos / Photos | ja, nur ein selbst angehängtes Bild in „Problem melden“ | ja / optional | App-Funktion / App functionality |
| App-Interaktionen / App interactions (Lernstand, Sterne) | ja, nur mit Konto | ja / optional | App-Funktion / App functionality |
| Andere von Nutzern erstellte Inhalte / Other user-generated content (Songs, Text von Problemberichten) | ja | ja / optional | App-Funktion / App functionality |
| Sprach- und Tonaufnahmen / Voice or sound recordings | **nein**: Aufnahmen bleiben auf dem Gerät, auch mit Konto | | |
| Standort, Kontakte, Geräte-IDs, Zahlungsdaten, Absturzberichte / Location, contacts, device IDs, payment, crash logs | nein | | |

Nichts davon dient Werbung oder Auswertung. *Nothing is used for advertising or analytics.* Die Statistik von WebView ist in der App abgeschaltet.

Vor dem Absenden noch einmal prüfen: Steckt in einem veröffentlichten Song eine eigene Mikrofonaufnahme, gehört die Zeile mit den Tonaufnahmen auf „ja“.

**Adresse zum Löschen des Kontos / Account deletion URL:** eine Seite, auf der das ohne App geht. Sie muss den Namen der App nennen und sagen, was gelöscht wird und wie lange etwas liegen bleibt (ältere Spielstände bis zu 90 Tage, solange das Konto besteht).

## 3. Zielgruppe und Inhalte / Target audience and content

* Altersgruppen: **13–15, 16–17, 18 und älter**. *13–15, 16–17, 18 and over.* Nicht darunter: Sonst gelten die Regeln für Familien, und Board und Google-Anmeldung müssten für Jüngere gesperrt sein.
* Könnte die App unbeabsichtigt Kinder ansprechen? *Could your store listing unintentionally appeal to children?* Ehrlich mit **Ja** antworten, wenn Onno auf den Bildern zu sehen ist. Dann zeigt Google den Hinweis „Nicht für Kinder entwickelt“.
* Werbung / Ads: **nein / no**
* Werbe-ID / Advertising ID: **nein / no** (die Berechtigung ist nicht in der App)
* Nachrichten-App, Gesundheit, Finanzen, Behörden / News, health, finance, government: **nein / no**

## 4. Inhaltsfreigabe (IARC) / Content rating

Kategorie / category: **Alle anderen App-Arten / All other app types**

| Frage | Antwort |
|---|---|
| Gewalt, Sexualität, Schimpfwörter, Drogen, Grusel / violence, sexuality, language, controlled substances, fear | nein / no |
| Glücksspiel, auch gespieltes / gambling, simulated gambling | nein / no |
| Können Nutzer Inhalte austauschen oder miteinander in Kontakt treten? / users interact or exchange content | **ja / yes**: Songs mit Titel und ausgedachtem Spielnamen. Kein Chat, keine Bilder, keine Kommentare |
| Lassen sich Inhalte und Nutzer melden und blockieren? / report and block | **ja / yes**: Songs melden, Künstler ausblenden (beides am Song auf dem Board, auch ohne Anmeldung) |
| Standort teilen / share location | nein / no |
| Digitale Käufe / digital purchases | nein / no |
| Freier Zugang zum Internet / unrestricted internet | nein / no. Verweise nach draußen öffnen im Browser |

## 5. Hinweise für Prüfer / App access

**Deutsch:** Alles Wesentliche geht ohne Anmeldung und ohne Internet: Lektionen, Lieder, Instrumente und Studio. Ein Konto braucht man nur, um den Spielstand auf mehreren Geräten zu haben und Songs auf dem Board zu zeigen. Angemeldet wird sich mit Google oder mit einem Code per E-Mail. Mikrofon: Lernen, dort eine Übung zum Singen öffnen. Erst dann fragt die App, und wer ablehnt, lernt einfach weiter. Bluetooth: Die Erlaubnis „Geräte in der Nähe“ kommt erst, wenn man nach einem Bluetooth-Keyboard sucht. Gesucht wird im Fenster des Systems, den Standort braucht die App nicht. Ein Keyboard ist zum Prüfen nicht nötig, die Tasten sind auf dem Bildschirm.

**English:** All core features work without signing in and without a network connection: lessons, songs, instruments and studio. An account is only needed to keep progress on several devices and to show songs on the board. Sign in with Google or with a code sent by email. Microphone: open Learn and pick a singing exercise. The app asks only then, and declining lets you carry on. Bluetooth: the “Nearby devices” permission is requested only when searching for a Bluetooth keyboard. The search uses the system’s companion device dialog, and the app never requests location. No keyboard is needed for review, the keys are on the screen.

Google fragt außerdem nach Zugangsdaten für den Teil mit Konto. Der Code per E-Mail hilft Prüfern nicht weiter. Es braucht darum ein eigenes Testkonto, dessen Postfach oder Google-Zugang man angeben kann.

## 6. Berechtigungen

| Berechtigung | Wofür | Wird gefragt |
|---|---|---|
| `INTERNET` | Konto, Spielstand, Board, Problem melden | nein |
| `RECORD_AUDIO` | Singen, eigene Klänge | beim ersten Benutzen |
| `MODIFY_AUDIO_SETTINGS` | verlangt WebView fürs Mikrofon | nein |
| `BLUETOOTH_CONNECT` (ab Android 12) | Keyboard über Bluetooth verbinden | bei der Suche danach |
| `BLUETOOTH`, `BLUETOOTH_ADMIN` (nur bis Android 11) | dasselbe auf alten Geräten | nein |

Keine davon braucht bei Play ein eigenes Formular. Eine Bluetooth-Suche ohne Standort geht, weil das System sucht (`CompanionDeviceManager`).

## 7. Bauen, unterschreiben, hochladen

* Kennung und Fassung stehen in `app/werte.json`. Für jeden Upload muss `nummer` größer sein als beim letzten Mal. Die Kennung lässt sich nach dem ersten Upload nie mehr ändern.
* Der Ablauf „App Android“ auf GitHub baut das AAB. Ohne Schlüssel ist es nicht unterschrieben, Play nimmt es dann nicht an.
* Konto und Board sind nur dabei, wenn bei GitHub unter Settings, Secrets and variables, Actions, Variables dieselben drei öffentlichen Angaben stehen wie bei Vercel: `KONTO_ADRESSE`, `KONTO_SCHLUESSEL` (der mit `sb_publishable_`), `KONTO_WEGE`. Ohne sie passen die Antworten oben zu Konto und Board nicht.
* Der Hochladeschlüssel wird einmal auf dem eigenen Rechner erzeugt und gut aufgehoben, nie ins Projekt gelegt:
  `keytool -genkeypair -keystore onno-hochladen.jks -alias onno -keyalg RSA -keysize 4096 -validity 10000`
* Bei GitHub kommen vier Secrets dazu: `ANDROID_SCHLUESSEL` (die Datei als Base64), `ANDROID_SCHLUESSEL_PASSWORT`, `ANDROID_SCHLUESSEL_NAME` (hier `onno`) und, falls anders als das erste, `ANDROID_SCHLUESSEL_NAME_PASSWORT`.
* Auf dem eigenen Rechner heißen die Umgebungsvariablen genauso, nur steht statt `ANDROID_SCHLUESSEL` der Pfad in `ANDROID_SCHLUESSEL_DATEI`.
* Soll es die App auch als APK neben Play geben, muss vor der allerersten Veröffentlichung der eigene App-Schlüssel bei Play hinterlegt werden. Sonst kann niemand zwischen beiden wechseln.
* Die APK zum Ausprobieren hat den Debug-Schlüssel. Vor dem Wechsel zur Fassung aus Play muss sie deinstalliert werden, dabei geht ihr Spielstand verloren.
