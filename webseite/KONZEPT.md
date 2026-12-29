# Webseite „Onnos Klavier“: Konzept

## Idee

Ein kleiner Planet mit einer Klaviatur um den Bauch. Onno geht darauf spazieren, und wo er hintritt, klingt eine Taste. Beim Scrollen dreht sich der Planet weiter: fünf Halte, je ein Satz und höchstens ein großer Knopf.

| Halt | Himmel | Anfassen |
|---|---|---|
| 1 Titel | Türkis | Onno steht in der Lücke der Überschrift und spaziert los |
| 2 Fünf Tasten | Sonnengelb | die leuchtende Taste anklicken, daraus wird der Anfang der Ode an die Freude |
| 3 Freiluftkino | Nacht | echte Bilder aus dem Programm, die Schafe schauen zu. Die Leinwand steht nur, wenn man davor steht |
| 4 Studio | Violett | sechs Spuren an und aus, die Türme zeigen den echten Pegel |
| 5 Abflug | Sterne | der Planet wird klein, Knopf, Tee ausgeben, Fußzeile |

## Aufbau

- `quelle/` wird beim Bauen zu **zwei** Dateien. `skript/start.js` (`klang.js`, `start.js`) ist die Seite: Scrollen, Knöpfe, Klang, Himmel. `skript/buehne.js` (`vogel.js`, `zeichner.js`, `planet.js`, `buehne.js`) ist die Welt und läuft in einem eigenen Arbeiter mit OffscreenCanvas, damit Scrollen und Zeichnen sich nie im Weg stehen. Kann ein Browser das nicht oder steht `?pruef` in der Adresse, läuft die Bühne in der Seite.
- Der Himmel ist eine kleine Leinwand mit 64 x 192 Punkten, groß gezogen und nur beim Scrollen neu gemalt. Bildschirmgroße Verläufe übereinander brachten Firefox ins Stocken.
- Vor dem ersten Bild misst die Bühne, welche Auflösung und Kantenglättung das Gerät schafft, und zeichnet jeden Halt einmal unsichtbar vor.
- `vorlage/`, `texte/`, `werte.json`, `kurz.json` → `python bauen.py`. Danach `python werkzeug/pruefe.py`.
- Ansehen: `python -m http.server 8791` in diesem Ordner. Verweise zeigen auf Ordner, deshalb nicht per Doppelklick.
- Das Programm im Browser liegt unter `spielen/` und wird anderswo gebaut. `werte.json` nennt nur die Adresse.
- Hat sich am Planeten etwas geändert: `node werkzeug/knips.mjs werkzeug/standbilder.mjs` rendert Rückfall- und Vorschaubilder neu.

## Regeln

- Nichts klingt vor einem Klick. Klänge werden erst dann geladen.
- Zwischen Studio und Abflug liegt die Tanzfläche (`vorlage/tanz.html`): das Brett aus dem DJ-Set, darauf die Tiere aus den Räumen. Kein eigener Halt des Planeten, sondern reines CSS. Solange sie zu sehen ist, wartet der Planet unsichtbar und rechnet nicht. Läuft die Studiomusik noch, blinken die Kacheln in ihrem Takt.
- Ohne WebGL2 oder ohne JavaScript stehen gerenderte Bilder da, die Tasten und Spuren sind trotzdem bedienbar. Bei `prefers-reduced-motion` steht der Planet still und springt von Halt zu Halt.
- Wird es zäh, sinkt die Auflösung, nicht die Bildrate. Im verdeckten Tab ruht alles.
- Keine fremden Server, keine Cookies, keine Fotos, kein Verkaufston. Onno wirbt nie.

## Suchmaschinen

Titel, Beschreibung, canonical, hreflang, Vorschaubild und strukturierte Daten kommen aus den Vorlagen, `sitemap.xml` und `robots.txt` aus `bauen.py`. Rechtstexte bleiben `noindex` und aus der Sitemap heraus, solange darin eine gelbe Lücke steht. Nach dem Veröffentlichen `node werkzeug/indexnow.mjs --senden`.
