# In den App Store: alles zum Eintragen

Stand Dezember 2026. Die Regeln dazu stehen bei Apple: <https://developer.apple.com/app-store/review/guidelines/>. In den Texten nie andere Systeme oder andere App-Läden nennen (Regel 2.3.10), nicht „für Kinder“ schreiben und die Kategorie „Kinder“ nicht wählen.

## 1. Was nur der Inhaber einrichten kann

1. Apple Developer Program, 99 USD im Jahr, mit Zwei-Faktor-Anmeldung. Der bürgerliche Name steht als Anbieter öffentlich im Laden.
2. In App Store Connect unter „Geschäftliches“ den Vertrag für kostenlose Apps annehmen und den Händlerstatus nach dem DSA erklären. Ohne diese Angabe gibt es die App in der EU nicht.
3. Unter „Identifiers“ die Kennung aus `app/werte.json` anlegen (`de.onnosklavier.app`). Zusätzliche Fähigkeiten braucht sie nicht.
4. In App Store Connect eine neue App anlegen: Plattform iOS, Hauptsprache Deutsch, diese Kennung, SKU zum Beispiel `onnosklavier`.
5. Unter „Benutzer und Zugriff“ > „Integrationen“ einen Team-Schlüssel für die App Store Connect API anlegen, Rolle „Admin“ (nur damit klappt das Signieren in der Cloud). Die Datei `.p8` gibt es genau einmal zum Laden.
6. Im GitHub-Projekt unter „Settings“ > „Secrets and variables“ > „Actions“ vier Geheimnisse eintragen:

| Name | Inhalt |
|---|---|
| `APPLE_TEAM_ID` | zehn Zeichen, steht unter „Membership“ |
| `ASC_KEY_ID` | Kennung des Schlüssels |
| `ASC_ISSUER_ID` | Aussteller-ID über der Liste der Schlüssel |
| `ASC_KEY_P8` | der ganze Text der Datei `.p8` |

7. Unter „Actions“ > „App iOS“ > „Run workflow“ das Häkchen „Signieren und zu TestFlight hochladen“ setzen. Der Lauf baut alles neu, prüft auf iPhone und iPad und lädt dann hoch. Danach liegt die Fassung nach einiger Bearbeitungszeit bei Apple in TestFlight. Damit der Knopf erscheint, muss `.github/workflows/app-ios.yml` auf dem Hauptzweig liegen.
   Bricht das Archivieren ab, weil keine Geräte registriert sind („no devices“), unter „Certificates, Identifiers & Profiles“ > „Devices“ einmal das eigene iPhone eintragen und den Lauf wiederholen. **[noch nie ausprobiert]**
8. Vor dem Einreichen einmal auf einem echten iPhone und einem echten iPad durchgehen, siehe Abschnitt 9.

Soll die Anmeldung mit Google in der App erscheinen, verlangt Apple gleichwertig „Mit Apple anmelden“ (Regel 4.8). Dafür bei Apple eine Service-ID und einen Schlüssel anlegen und in Supabase eintragen. Ohne „Mit Apple anmelden“ blendet die App Google auf iPhone und iPad aus. Dann bleibt das eigene Konto mit E-Mail und Passwort, das ist ohne Weiteres erlaubt. Welche Wege es gibt, übernimmt der Bau von der Webseite (`KONTO_WEGE` dort). Steht dort nur `google`, läuft die App ganz ohne Anmeldung. Vor dem Bau für den Laden also `passwort` freischalten, sonst in Abschnitt 7 die Sätze zu Konto und Board streichen. In Supabase muss `onnosklavier://konto/zurueck` als Rückkehradresse zugelassen sein.

## 2. Name und Texte

| Feld | Deutsch | Englisch |
|---|---|---|
| Name (höchstens 30 Zeichen) | Onnos Klavier | Onno’s Piano |
| Untertitel (30) | Lernen, spielen, Musik bauen | Learn, play and make music |
| Stichwörter (100) | `piano,keyboard,midi,noten,lieder,üben,anfänger,studio,looper,beat,akkorde,musik,lernen,klassik,orgel` | `keyboard,midi,learn,lessons,songs,sheet,notes,practice,beginner,studio,looper,beat,chords,organ` |
| Kategorie | Musik, dazu Bildung | Music, Education |
| Copyright | 2026 und der Name des Anbieters | same |
| Support-Adresse | Seite aus `app/werte.json` + `/fragen.html` | + `/en/questions.html` |
| Datenschutz-Adresse | + `/datenschutz.html` | + `/en/privacy.html` |

**Werbetext (170), deutsch:** Dieses Klavier hat einen Vogel. Onno, die Möwe, zeigt dir die Tasten, wartet auf den richtigen Ton und weiß natürlich alles besser. Auch ohne Internet.

**Werbetext, englisch:** This piano comes with a bird. Onno the seagull shows you the keys, waits for the right note and naturally knows better. Works without internet too.

**Beschreibung, deutsch**

> Klavier lernen mit einer Möwe, die alles besser weiß.
>
> Spiel die leuchtende Taste. Onno wartet, bis der richtige Ton kommt, und dann geht es weiter. So wird aus einer Taste ein Lied und aus dem Lied irgendwann ein Stück mit beiden Händen.
>
> LERNEN
> 125 Lektionen in acht Stufen, vom ersten Ton über Noten und Rhythmus bis zu Akkorden und eigenen Begleitungen.
>
> LIEDER
> Über 300 Lieder und Stücke zum Mitspielen: von der Küste, aus aller Welt, Weihnachten, Blues und Boogie, große Komponisten. Eigene MIDI-Dateien öffnest du direkt aus „Dateien“.
>
> SPIELEN
> 55 Instrumente, vom Flügel bis zur Okarina.
>
> LOOPER UND STUDIO
> Einen Beat anwerfen, etwas darüber spielen, übereinanderlegen. Im Studio baust du daraus ganze Songs, nimmst deine Stimme auf und gibst das Ergebnis als Musikdatei weiter.
>
> DEIN KEYBOARD
> Schließ ein Keyboard oder E-Piano mit USB-Kabel an oder verbinde es über Bluetooth.
>
> OHNE INTERNET, OHNE KONTO
> Alle Lektionen, Lieder und Klänge stecken in der App. Ein Konto ist freiwillig: Damit liegt dein Spielstand auf mehreren Geräten, und du kannst eigene Songs auf dem Board zeigen.
>
> Keine Werbung, keine Käufe in der App, keine Nutzungsstatistik. Der Quelltext ist offen.

**Beschreibung, englisch**

> Learn the piano with a seagull who knows better.
>
> Play the glowing key. Onno waits until the right note comes, and on it goes. One key becomes a song, and one day the song becomes a piece for both hands.
>
> LEARN
> 125 lessons on eight levels, from the first note through reading music and rhythm to chords and your own accompaniments.
>
> SONGS
> More than 300 songs and pieces to play along with: from the coast, from around the world, Christmas, blues and boogie, great composers. Open your own MIDI files straight from Files.
>
> PLAY
> 55 instruments, from the grand piano to the ocarina.
>
> LOOPER AND STUDIO
> Start a beat, play over it, stack it up. In the studio you turn it into whole songs, record your voice and share the result as a music file.
>
> YOUR KEYBOARD
> Connect a keyboard or digital piano with a USB cable or over Bluetooth.
>
> NO INTERNET, NO ACCOUNT
> All lessons, songs and sounds are inside the app. An account is optional: it keeps your progress on several devices and lets you show your own songs on the board.
>
> No ads, no in-app purchases, no usage tracking. The source code is open.

**Neu in dieser Fassung:** „Die erste Fassung für iPhone und iPad.“ / “The first version for iPhone and iPad.”

## 3. Datenschutz-Etiketten

„Do you or your third-party partners collect data from this app?“ > **Yes**. Tracking: **überall nein**. Zweck: **überall nur „App Functionality“**. Alle Punkte sind mit der Person verknüpft („Linked to you“). Dasselbe steht in `App/PrivacyInfo.xcprivacy`; ändert sich das eine, muss das andere mit.

| Bei Apple | Was es bei uns ist |
|---|---|
| Contact Info > Email Address | nur mit freiwilligem Konto |
| Identifiers > User ID | Kontonummer und ausgedachter Spielname |
| User Content > Gameplay Content | Spielstand im Konto |
| User Content > Other User Content | Songs auf dem Board und per Link, Sterne |
| Contact Info > Name | nur mit freiwilligem Konto: der Name, den jemand bei „Wer spielt?“ eintippt, und was Google oder Apple mitschicken |
| User Content > Customer Support | „Problem melden“, auf Wunsch mit Bild vom Bildschirm |

Nicht erhoben: Audio (Aufnahmen bleiben auf dem Gerät, das Board lehnt Songs mit Aufnahmen ab), Standort, Kontakte, Werbekennung, Nutzungsdaten, Absturzberichte.

## 4. Altersfreigabe

| Frage | Antwort |
|---|---|
| Gewalt in Zeichentrick oder Fantasie (Cartoon or Fantasy Violence) | **selten (infrequent)**: In „Deichhuhn“ wird auf Hühner aus dem Comic geschossen, ohne Blut, ohne Menschen |
| Andere Gewalt, Sex, Drogen, Grusel, Schimpfwörter, Glücksspiel, Wettbewerbe um Preise | nein, keine |
| Lootboxen / Zufallsgewinne gegen Geld | nein. Münzen kann man nur erspielen, nicht kaufen |
| User-Generated Content | **ja**, das Board |
| Social Media (Nutzerinhalte in einer Liste für viele, mit Sternen) | **ja** |
| Messaging and Chat | nein |
| Unrestricted Web Access | nein, Verweise öffnen sich im Browser des Systems |
| Advertising | nein |
| Medical or Wellness | nein |
| Parental Controls / Age Assurance | nein |
| Made for Kids | nein |

Ergebnis voraussichtlich **13+**, wegen des Boards.

## 5. Exportkontrolle, Rechte, Preis

* Verschlüsselung: In der `Info.plist` steht `ITSAppUsesNonExemptEncryption = NO`. Die App benutzt nur HTTPS und die eingebauten Funktionen des Systems. Die Frage erscheint beim Einreichen dann nicht.
* Rechte an fremden Inhalten: „Ja, enthält fremde Inhalte, und ich habe die Rechte.“ Welche Klänge, Schriften und Noten das sind, steht in der App unter „Lizenzen“.
* Preis: 0, in allen Ländern. Käufe in der App: keine. Einen Spendenverweis gibt es in der App nicht (Regel 3.1.1).
* Mac und Vision Pro: Unter „Preise und Verfügbarkeit“ die Häkchen für Macs mit Apple-Chip und für Apple Vision Pro wegnehmen, dort ist die App nicht geprüft.
* Lizenz: Die App im Laden stellt der Urheber selbst ein, zusätzlich zur AGPL-Fassung. Beiträge anderer brauchen dafür ihre Zustimmung.

## 6. Bildschirmfotos

PNG oder JPG ohne Transparenz, quer, je 3 bis 10 Stück, deutsch und englisch:

* iPhone groß: 2868 × 1320, fertig in `ausgabe/laden-bilder/apple-iphone/{de,en}/`
* iPad 13 Zoll: 2752 × 2064, fertig in `ausgabe/laden-bilder/apple-ipad/{de,en}/`

Neu machen: `python app/bau.py`, dann `node webseite/werkzeug/knips.mjs app/ladenbilder.mjs`. Die Bilder liegen nicht im Repo.

Die Reihenfolge steht im Dateinamen: Lied mit leuchtender Taste, Lernweg, Studio, Looper, Instrumente, Lektion. Nur echte Bilder aus der App nehmen (Regel 2.3.3).

## 7. Hinweise für die Prüfer (englisch ins Feld „Notes“ kopieren)

> Onno's Piano is a complete piano course and small music studio. All lessons, songs, sounds and code ship inside the app; it runs fully offline, no code is downloaded. Please try it in airplane mode.
>
> No account is needed. Everything except cloud save and publishing on the board works without signing in; the board can be browsed by anyone. The optional account can be deleted in the app under More > Your account > Delete account; this also removes published songs.
>
> Native features you may want to look at:
> - CoreMIDI: plug in any USB MIDI keyboard, or long-press the app icon and choose "Connect a keyboard" for Bluetooth MIDI and MIDI over Wi-Fi. Without a keyboard, use the on-screen keys.
> - Microphone: only asked for when you record a sound of your own in the studio, or tap the keyboard name at the top and choose "Piano by microphone" so the app can follow an acoustic piano. Audio is analysed on the device and never leaves it.
> - Files: open a .mid file from the Files app with Onno's Piano; export songs as audio through the share sheet.
> - Home screen quick actions, iPad windowing in any size.
>
> One of the small games shows cartoon chickens being shot at. No blood, no people.
>
> Local network permission is only requested if the user switches on "MIDI over Wi-Fi".
>
> User-generated content: the board shows songs (note data only, no audio, no chat). Every song can be reported, every artist can be blocked, titles are filtered before publishing, and users accept the board rules before their first upload. Songs can also be sent as a link, without an account. The page behind it has a Report button. The sender can switch the link off, which deletes the song. Links nobody opens for twelve months are deleted. Reports are handled promptly, usually within one day. Contact address: in the app under "Privacy and contact".
>
> Test account: (E-Mail) / (Passwort)

Zum Testkonto: In der App ein eigenes Konto mit E-Mail und Passwort anlegen, die Adresse bestätigen und beides nur in App Store Connect eintragen, nie ins Projekt. Vorher selbst einmal damit anmelden.

**Vom Betreiber zu bestätigen:** „promptly, usually within one day“ (zeitnah, in der Regel innerhalb eines Tages) ist ein Vorschlag. Passt das nicht, den Satz ändern.

## 8. Prüfliste vor dem Einreichen

* [ ] `python app/bau.py` hat `app/web/` frisch gebaut, mit vorübersetztem Programm
* [ ] Fassung in `app/werte.json` ist höher als die letzte im Laden. Die Baunummer zählt der Ablauf selbst
* [ ] In der App kommt nirgends ein Spendenverweis, ein anderes System oder ein anderer Laden vor, auch nicht in Impressum, Datenschutz und Hilfe
* [ ] Datenschutz, Regeln, Kontakt und Konto löschen sind in der App zu finden
* [ ] Server und Board laufen, das Testkonto geht
* [ ] Texte, Etiketten, Altersfreigabe und Händlerstatus sind ausgefüllt

## 9. Nur auf echten Geräten zu prüfen

Der Simulator kann das nicht zeigen:

* Ton trotz Stummschalter, Verzögerung zwischen Taste und Ton
* Anruf und Siri während eines Lieds, Kopfhörer an und ab, Bluetooth-Kopfhörer: Der Ton kommt danach von selbst wieder
* USB-Keyboard an- und abstecken, Bluetooth-Keyboard finden, MIDI vom Mac übers WLAN
* Teilen auf einem iPhone mit iOS 26, quer gehalten: Im Simulator zeigt das System dort keinen Knopf zum Schließen, darum setzt die App einen eigenen rechts daneben. Prüfen, dass auf dem Gerät nicht zwei Kreuze stehen
* Mikrofon: im Studio etwas aufnehmen, danach ist der Ton wieder laut und kommt aus dem Lautsprecher
* Konto anlegen und anmelden mit E-Mail und Passwort, dazu Google und Apple, falls eingerichtet, und zurück in der App
* Ältere Geräte mit iOS 16.4: Startzeit und Speicher
* Spielstand nach langer Pause und bei fast vollem Speicher. Er übersteht Neustarts, aber WebKit sagt keinen dauerhaften Speicher zu. Sicher ist er im freiwilligen Konto
