# Die Apps: eine Hülle, eine Brücke

Android- und iOS-App sind dünne eigene Hüllen (Java, Swift) um dieselbe Webfassung, die auch auf der Seite läuft. Programm, Inhalte und Klänge liegen vollständig in der App, sie startet und spielt ohne Internet. Fremde Bibliotheken braucht keine der beiden.

| Ordner | Inhalt |
|---|---|
| `app/werte.json` | Kennung, Name, Fassung, Adressen. Die einzige Stelle dafür |
| `app/bau.py` | sammelt `fertig/` (aus `netz/bau.py`) zu `app/web/` zusammen, setzt die Werte in beide Hüllen ein |
| `app/android/` | Gradle-Projekt, Paket `de.onnosklavier.app` |
| `app/ios/` | Xcode-Projekt, dieselbe Kennung |
| `netz/spielen/huelle.js` | die Webseite der Brücke. Außerhalb der App tut sie nichts |

## Herkunft (Origin)

Sie darf sich nie ändern, sonst sind alle Spielstände weg. Darum hängt sie nicht an der Webadresse:

* Android: `https://appassets.androidplatform.net/` (von Google dafür reserviert), beantwortet von `shouldInterceptRequest`
* iOS: `onno://app/`, beantwortet von `WKURLSchemeHandler`

Dahinter liegt `app/web/` mit demselben Aufbau wie die Webseite: `/spielen/`, `/klang/`, `/konto/`, Rechtstexte. Start ist `/spielen/index.html`. `/api/…` gibt es dort nicht, solche Aufrufe gehen an `seite` aus `app/werte.json`.

## Nachrichten

Seite an Hülle, immer ein JSON-Text `{"nr":7,"was":"teilen", …}`:

* Android: `window.OnnoNativ.postMessage(text)` (`addJavascriptInterface`, nur für die eigene Herkunft)
* iOS: `webkit.messageHandlers.onno.postMessage(text)`

Hülle an Seite: `window.onnoAntwort(nr, gut, wert)` und `window.onnoEreignis(was, wert)`, `wert` ist JSON.

| was | Angaben | Antwort |
|---|---|---|
| `info` | | `{"system":"android"\|"ios","fassung":"1.1","geraet":"…","midi":true}` |
| `speichern` | `name`, `art` (MIME), `teil`, `teile`, `daten` (Base64, höchstens 512 KB je Teil) | nach dem letzten Teil `{"gut":true}`, abgebrochen `{"gut":false}`. Öffnet den Speichern- oder Teilen-Dialog des Systems |
| `teilen` | `titel`, `adresse` | `{"gut":…}` |
| `oeffne` | `adresse` (nur `https:` und `mailto:`) | außerhalb der App öffnen |
| `anmelden` | `adresse` | Anmeldung im Browserfenster des Systems (Custom Tab, `ASWebAuthenticationSession`), Antwort ist die volle Rückkehradresse `onnosklavier://konto/zurueck?…`, abgebrochen `null` |
| `wach` | `an` | Bildschirm bleibt an |
| `midi.auf` | | fragt nach Erlaubnissen, danach kommen Ereignisse |
| `midi.sende` | `port`, `daten` (Zahlenliste) | |
| `bluetooth` | | Suche nach Bluetooth-Keyboards öffnen |
| `fertig` | | das Programm ist da, Startbild weg |
| `beenden` | | App in den Hintergrund (nur Android) |

| Ereignis | Wert |
|---|---|
| `midi.ports` | `[{"id":"…","name":"…","art":"input"\|"output"}]`, vollständig bei jeder Änderung |
| `midi.daten` | `[port, zeit in ms (performance.now-Maß, 0 = jetzt), [bytes]]` |
| `zurueck` | Zurück-Geste bei Android. Die Seite schließt, was offen ist, oder antwortet mit `beenden` |
| `ruhe`, `weiter` | App geht in den Hintergrund oder kommt zurück |

## Was in der App anders ist als im Browser

* Kein Spendenlink, kein Verweis auf andere Kaufwege, kein Windows-Download.
* Anmelden über das Browserfenster des Systems. Google sperrt eingebettete Ansichten.
* Kein Service Worker, kein „Zurück zur Webseite“, kein Knopf für Vollbild.
* `navigator.requestMIDIAccess` wird durch die Brücke ersetzt, gleiche Schnittstelle. `netz/klang/midi.js` merkt davon nichts.
* Dateien speichern, Teilen und fremde Adressen laufen über die Hülle.
