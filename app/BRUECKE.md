# Die Apps: eine Hülle, eine Brücke

Die Programme für Android, iOS und Mac sind dünne eigene Hüllen (Java, Swift) um dieselbe Webfassung, die auch auf der Seite läuft. Programm, Inhalte und Klänge liegen vollständig in der App, sie startet und spielt ohne Internet. Fremde Bibliotheken braucht keine davon.

| Ordner | Inhalt |
|---|---|
| `app/werte.json` | Kennung, Name, Fassung, Adressen. Die einzige Stelle dafür |
| `app/bau.py` | sammelt `fertig/` (aus `netz/bau.py`) zu `app/web/` zusammen, setzt die Werte in beide Hüllen ein |
| `app/rechtstexte.json` | Datenschutz und Lizenzen, wie sie in der App stehen (deutsch, englisch) |
| `app/android/` | Gradle-Projekt, Paket `de.onnosklavier.app` |
| `app/ios/` | Xcode-Projekt, dieselbe Kennung |
| `app/mac/` | Mac-Programm, nimmt einen Teil der Dateien aus `app/ios/App`, siehe `app/mac/LIES.md` |
| `netz/spielen/huelle.js` | die Webseite der Brücke. Außerhalb der App tut sie nichts |

## Herkunft (Origin)

Sie darf sich nie ändern, sonst sind alle Spielstände weg. Darum hängt sie nicht an der Webadresse:

* Android: `https://appassets.androidplatform.net/` (von Google dafür reserviert), beantwortet von `shouldInterceptRequest`
* iOS und Mac: `onno://app/`, beantwortet von `WKURLSchemeHandler`

Dahinter liegt `app/web/` mit demselben Aufbau wie die Webseite: `/spielen/`, `/klang/`, `/konto/`, Rechtstexte. Start ist `/spielen/index.html`. `/api/…` gibt es dort nicht, solche Aufrufe gehen an `seite` aus `app/werte.json`.

## Nachrichten

Seite an Hülle, immer ein JSON-Text `{"nr":7,"was":"teilen", …}`:

* Android: `window.OnnoNativ.postMessage(text)` (`addJavascriptInterface`, nur für die eigene Herkunft)
* iOS und Mac: `webkit.messageHandlers.onno.postMessage(text)`. Auf dem Mac steht vorher `window.onnoArt = "mac"`

Hülle an Seite: `window.onnoAntwort(nr, gut, wert)` und `window.onnoEreignis(was, wert)`, `wert` ist JSON.

| was | Angaben | Antwort |
|---|---|---|
| `info` | | `{"system":"android"\|"ios"\|"mac","fassung":"1.1","geraet":"…","midi":true}` |
| `speichern` | `name`, `art` (MIME), `teil`, `teile`, `daten` (Base64, höchstens 512 KB je Teil) | nach dem letzten Teil `{"gut":true}`, abgebrochen `{"gut":false}`. Öffnet den Speichern- oder Teilen-Dialog des Systems |
| `teilen` | `titel`, `adresse`, wahlweise `text` | `{"gut":…}`. `adresse` ist immer nur die Adresse. `text` ist die Botschaft dazu (Song verschicken); eine Hülle, die ihn nicht kennt, übergeht ihn |
| `oeffne` | `adresse` (nur `https:` und `mailto:`) | außerhalb der App öffnen |
| `anmelden` | `adresse` | Anmeldung im Browserfenster des Systems (Custom Tab, `ASWebAuthenticationSession`), Antwort ist die volle Rückkehradresse `onnosklavier://konto/zurueck?…`, abgebrochen `null` |
| `wach` | `an` | Bildschirm bleibt an |
| `midi.auf` | | fragt nach Erlaubnissen, danach kommen Ereignisse |
| `midi.sende` | `port`, `daten` (Zahlenliste) | |
| `bluetooth` | | Suche nach Bluetooth-Keyboards öffnen |
| `fertig` | | das Programm ist da, Startbild weg |
| `beenden` | | App in den Hintergrund (Android), Programm zu (Mac) |
| `vollbild` | `an` | nur Mac |

| Ereignis | Wert |
|---|---|
| `midi.ports` | `[{"id":"…","name":"…","art":"input"\|"output"}]`, vollständig bei jeder Änderung |
| `midi.daten` | `[port, zeit in ms (performance.now-Maß, 0 = jetzt), [bytes]]` |
| `zurueck` | Zurück-Geste bei Android. Die Seite schließt, was offen ist, oder antwortet mit `beenden` |
| `ruhe`, `weiter` | App geht in den Hintergrund oder kommt zurück. Der Mac schickt nur `ruhe`, kurz vor dem Beenden |
| `vollbild` | `true` oder `false`, nur Mac, auch wenn jemand den grünen Knopf nimmt |
| `rueckkehr` | volle Adresse `onnosklavier://konto/zurueck?…`, wenn niemand mehr auf die Antwort von `anmelden` wartet: Verweis aus der Anmelde-Mail, oder Android hatte die App hinter dem Browser beendet. Erst nach `fertig` schicken |

Dazu verabredet:

* `teil` zählt ab 1. Die Seite schickt 384 KB Rohdaten je Teil, das sind genau 512 KB Base64. Eine leere Datei ist ein Teil mit leeren `daten`.
* `wert` darf Wert oder JSON-Text sein. Auf `info` wartet die Seite höchstens 4 Sekunden, dann startet sie ohne. Auf Dialoge (`speichern`, `teilen`, `anmelden`) wartet sie ohne Frist.
* Die Hülle zeigt `alert` und `confirm`, öffnet die Dateiauswahl bei `<input type="file">` und reicht die Mikrofon-Erlaubnis nur an die eigene Herkunft weiter.
* Kommen die `midi.ports` nicht binnen 1,5 Sekunden, geht es ohne Keyboard los. Es darf jederzeit später kommen.

## Was in der App anders ist als im Browser

* Kein Spendenlink, kein Verweis auf andere Kaufwege, kein Windows-Download.
* Anmelden über das Browserfenster des Systems. Google sperrt eingebettete Ansichten.
* Kein Service Worker, kein „Zurück zur Webseite“, kein Knopf für Vollbild (den gibt es nur auf dem Mac).
* `navigator.requestMIDIAccess` wird durch die Brücke ersetzt, gleiche Schnittstelle. `netz/klang/midi.js` merkt davon nichts.
* Drucken gibt es nicht, `window.print` fehlt dort. Noten werden ein PDF und gehen über `speichern`.
* Langes Halten (550 ms, unter 10 Punkten Bewegung) gilt als rechte Maustaste, sonst käme man am Finger nicht an die Menüs.
* Datenschutz, Regeln, Impressum und Lizenzen liegen in der App und öffnen sich als Tafel, nicht als neue Seite.
* iOS: Google steht nur da, wenn auch Apple eingerichtet ist. E-Mail mit Passwort oder Code geht immer allein, ein Hinweis erklärt, wie man damit in ein vorhandenes Konto kommt. Bleibt gar kein Weg, gibt es dort kein Konto, das Board lässt sich trotzdem ansehen, melden und ausblenden.
* Links aus Mails öffnen sich im normalen Browser, nicht in der App. Darum fragt die App immer nach dem Code. Kommt doch einmal jemand über den Link zurück (`rueckkehr`), geht es auch damit weiter.
* Aus `onnosklavier:` nimmt die Seite nur `onnosklavier://konto/zurueck…` an, und nur mit dem Zustand, den sie selbst vergeben hat.
* Dateien speichern, Teilen und fremde Adressen laufen über die Hülle.

## Bauen und prüfen

```
python netz/bau.py                       # fertig/
python app/bau.py                        # fertig/ nach app/web/, wahlweise --von <ordner> --nach <ordner>
node webseite/werkzeug/knips.mjs netz/probe/huelle.mjs app/web   # nachgebaute Hülle, braucht PostgreSQL
```

`app/bau.py` schreibt `app/web/huelle.json` (Werte und Kontaktadresse) und bricht ab, wenn in `app/web/` ein Spendenlink, ein geheimer Schlüssel, eine fremde Quelle, ein Verweis auf Windows oder andere Stores oder auf das Projekt bei GitHub steht. Der öffentliche Schlüssel `sb_publishable_…` ist erlaubt. Konto und Board kommen aus `KONTO_ADRESSE`, `KONTO_SCHLUESSEL` und `KONTO_WEGE` beim Bau von `fertig/` oder, wenn die fehlen, mit `KONTO_VON=https://…` von der eigenen Webseite.
