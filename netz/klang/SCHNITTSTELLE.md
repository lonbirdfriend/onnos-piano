# Klangmotor: Schnittstelle für die Webfassung

Alle Funktionen sind flach und nehmen ganze Zahlen, `double`, Text oder Bytes, damit sie sich mit `[JSImport("name", "klang")]` anbinden lassen. Griffe (`IntPtr` im Programm) sind hier `int`, 0 heißt „gibt es nicht“. Kein Aufruf wartet; was dauert, liefert ein `Promise` (in C# `Task`).

```
await JSHost.ImportAsync("klang", "/klang/motor.js");   await JSHost.ImportAsync("midi", "/klang/midi.js");
await klang_start("./klang/");                           // Ordner mit synth.js, lader.js und daten/
```

Die Seite braucht https oder localhost, sonst gibt es weder AudioWorklet noch Mikrofon noch MIDI. Besondere Kopfzeilen (COOP/COEP) braucht der Motor nicht. `daten/*.bin` und `*.kopf` nicht noch einmal packen; sie dürfen lange im Zwischenspeicher bleiben, solange sich der Ordnername bei neuen Klängen ändert.

## Dateien

| Datei | Aufgabe |
|---|---|
| `synth.js` | der Synthesizer; dieselbe Datei läuft als AudioWorklet, im Export-Worker und direkt |
| `entpacker.js` | FLAC und Ogg Vorbis, in jedem Browser gleich |
| `lager.js`, `lader.js` | Klänge holen und auspacken, das Eiligste zuerst (`lader.js` ist der Worker) |
| `motor.js` | Hauptfaden: alle Funktionen unten |
| `rechner.js` | Export-Worker samt Begrenzer und WAV |
| `mikro.js` | Tonfaden für das Mikrofon |
| `midi.js` | Keyboards |
| `klaenge.py` | macht `daten/` aus `klaenge-klein/*.sf3` |
| `pruefung/` | Vergleich mit FluidSynth, Randfälle, Last, Browserlauf; `faden.mjs` und `haenger.mjs`: bleibt etwas hängen? |

## Start und Zustand (`motor.js`)

| Funktion | |
|---|---|
| `Promise<int> klang_start(string ordner)` | einmal am Anfang. 1 = bereit, 0 = kein Ton möglich |
| `klang_meldung(Action<string,string>)` | Störungen: Art (`ausgang`, `klang`, `netz`) und Text |
| `string klang_letzte_stoerung()` | |
| `int klang_laeuft()` | 0, solange der Browser noch auf die erste Berührung wartet. Der Motor weckt sich bei jedem Klick und Tastendruck selbst |
| `int klang_aufwecken()` | aus einem Klick heraus, etwa beim Vollbild. **Eine MIDI-Taste zählt für Browser nicht als Berührung**, es braucht vorher einen Klick auf der Seite |
| `void klang_sitzung(art)` | sagt iOS, wofür der Ton da ist: `playback` für Musik (sonst schaltet der Stummschalter am iPhone sie ab), `play-and-record`, solange das Mikrofon läuft. Nachgestellt in `pruefung/iphone.mjs` |
| `double klang_uhr()` | Sekunden der Audio-Uhr |
| `klang_plan(double t)` | ab jetzt gelten alle Aufrufe an den Live-Motor zum Zeitpunkt `t` (Sekunden auf `klang_uhr`), auf das Sample genau. −1 = sofort. Für den Taktgeber: jeden Schritt etwa 50–100 ms voraus schreiben, danach wieder −1. Instrumentwechsel ebenso. Auf jedem Kanal bleibt die Reihenfolge der Aufrufe erhalten: Ein sofortiges Aus wartet auf das An, das dort schon geplant ist |
| `double klang_in(double dann)` | der Zeitpunkt in `dann` Sekunden für `klang_plan`. Nicht `klang_uhr() + dann` nehmen, die Uhr springt in Schritten von 3 bis 40 ms |
| `klang_hintergrund(f)` | wird etwa zehnmal in der Sekunde gerufen, solange die Seite verdeckt ist, auch wenn der Browser ihre Uhren bremst |
| `double klang_verzug()` | Verzögerung bis zum Lautsprecher in Sekunden, soweit der Browser sie nennt |
| `double klang_pegel(int seite)` | ersetzt `Pegelmesser.Lies`: 0 links, 1 rechts, 0 bis 1. Nur der Ton des Programms, nicht der des ganzen Rechners |
| `int klang_verworfen()` | Töne, die nicht rechtzeitig geladen waren |
| `double klang_last()` | Auslastung des Tonfadens, 1 = kommt gerade noch mit |
| `int klang_erneuert()` | so oft wurde der Ausgang ersetzt |

**Wenn es hakt**, hilft sich der Motor selbst: Hält der Browser den Ausgang an (Anruf, Kopfhörer, Sperre), staut sich nichts, und danach werden Klänge und Regler neu gesetzt. Steht die Audio-Uhr fünf Sekunden, obwohl der Browser „running“ sagt, oder ist der Tonfaden tot, kommt ein neuer Ausgang mit denselben Klängen, erst nach zehn Sekunden wieder und dann immer seltener. Ein Fehler oder eine kaputte Zahl im Tonfaden beendet nur, was gerade klingt. Über 80 % Auslastung klingen weniger Stimmen zugleich. Meldet sich die Seite sechs Sekunden nicht, lässt der Tonfaden alle Töne los.

## `libfluidsynth-3`

Namen, Reihenfolge und Rückgaben wie im Programm (0 = gut, −1 = Fehler):

```
int  new_fluid_settings()                                   int  fluid_settings_setstr(int s, string name, string wert)
int  fluid_settings_setint(int s, string name, int wert)    int  fluid_settings_setnum(int s, string name, double wert)
int  new_fluid_synth(int s)                                 void delete_fluid_synth(int y)
int  new_fluid_audio_driver(int s, int y)                   void delete_fluid_audio_driver(int d)
int  fluid_synth_sfload(int y, string datei, int reset)     int  fluid_synth_program_select(int y, int kanal, int sf, int bank, int programm)
int  fluid_synth_pin_preset(int y, int sf, int bank, int programm)
int  fluid_synth_noteon(int y, int kanal, int taste, int anschlag)       int fluid_synth_noteoff(int y, int kanal, int taste)
int  fluid_synth_cc(int y, int kanal, int regler, int wert)              int fluid_synth_pitch_bend(int y, int kanal, int wert)
int  fluid_synth_set_gen(int y, int kanal, int generator, double wert)   void fluid_synth_set_gain(int y, double wert)
int  fluid_synth_all_notes_off(int y, int kanal)            int  fluid_synth_all_sounds_off(int y, int kanal)          // −1 = alle Kanäle
int  fluid_synth_set_custom_filter(int y, int 2, int 2)     // nur der Hochpass je Kanal (Generatoren 61, 62)
int  fluid_synth_get_active_voice_count(int y)              int  fluid_synth_get_cc(int y, int kanal, int regler)
int[] fluid_synth_get_program(int y, int kanal)             // {sf, bank, programm} statt out
int  fluid_set_log_function(...)   // tut nichts              double fluid_synth_get_cpu_load(int y)                      // Prozent, wie klang_last
```

* `synth.midi-channels`, `synth.polyphony`, `synth.gain` und `synth.reverb.active` werden beachtet. Hall und Chorus sind fest auf die Werte des Programms gestellt (Raum .5, Dämpfung .2, Breite .8, Pegel .7; Chorus 3, .6, .2, 4.25). `audio.driver` und Puffergrößen entscheidet der Browser.
* `sfload`: vom Dateinamen zählt nur der Teil ohne Ordner und Endung (`klaenge/fluegel.sf2`, `…/fluegel.sf3`, `fluegel`). **`Klein.Finde` fragt `File.Exists`, das muss in der Webfassung für `klaenge/*` wahr sein.** `westerngitarre` fehlt absichtlich.
* Eigene Aufnahmen, Paketklänge, gestreckte Loops: die SF2-Bytes, die das Programm ohnehin baut, mit `int klang_datei(string name, byte[] sf2)` unter demselben Namen hinterlegen, danach `sfload` mit diesem Namen. Noch einmal hinterlegen ersetzt den Inhalt, `klang_datei_weg(name)` räumt auf.
* `program_select` lädt im Hintergrund und kehrt sofort zurück. Ein Ton, dessen Probe noch fehlt, wartet bis 150 ms und setzt dann ein; danach wird er verworfen und zieht seine Probe beim Laden vor. Wird die Taste vorher losgelassen, klingt er mindestens 10 ms.
* `new_fluid_defsfloader`, `fluid_sfloader_set_callbacks`, `fluid_synth_add_sfloader`: nicht nötig, `Klein.Anmelden` in der Webfassung auslassen.
* Nur ein Motor kann am Lautsprecher hängen, ein zweiter Treiber liefert 0.
* Solange der Browser den Ton noch sperrt, merkt sich der Motor nur Klänge und Regler. Töne verfallen, sonst käme beim ersten Klick alles auf einmal.

## Rechnen ohne Lautsprecher

`Task<int> klang_bereit(int y)` holt vorher alles, was die Kanäle dieses Motors gewählt haben. Erst danach rechnen:

| Funktion | |
|---|---|
| `fluid_synth_write_float(y, n, l, lo, li, r, ro, ri)` | nur aus JavaScript, mit `Float32Array` |
| `int klang_write_float_ansicht(int y, int n, [JSMarshalAs<JSType.MemoryView>] Span<byte> b)` | aus C#. `b` hat 8·n Bytes: erst n linke, dann n rechte `float` (`MemoryMarshal.AsBytes`) |
| `int klang_write_float_zeiger(int y, int n, nint l, int li, nint r, int ri)` | ohne Kopie; vorher einmal `klang_heap(() => runtime.localHeapViewF32())` |

**Musikdatei ohne Ruckeln:** Der Ablauf bleibt in C#, das Rechnen geht in einen Worker.

1. `new_fluid_synth`, dann `klang_mitschrift(y)`. Ab jetzt schreibt der Motor nur mit.
2. Alles wie bisher: Instrumente wählen, `Ablauf.Vor`, `write_float` in Schritten von 80 (liefert Stille und zählt die Zeit). Sobald `Ablauf.Fertig`, aufhören.
3. `await klang_rechne(int y, int ausklang, int begrenzer, int wav, Action<double> stand)`. Ausklang und Begrenzer wie in `Studio2.Rechne` und `Begrenzer.Rechne`. Ergebnis ist ein Objekt `{ daten, spitze, sekunden }`; `daten` sind die Bytes der WAV oder verschachtelte `float`.

Hat ein Echo am Ende noch Töne offen, vorher so lange weiter `Vor` rufen, bis `Klingt` falsch ist.

## Dateien auspacken (`sndfile`, Media Foundation)

Ersatz für `Klein.Kanaele` und `Klein.Probe`: `int klang_entpacke(byte[] datei, double hoechstensSekunden)` liest FLAC und Ogg Vorbis sofort und liefert die Zahl der Samples (0 = geht nicht). `Task<int> klang_entpacke_browser(byte[] datei, double sekunden)` liest, was der Browser kann (MP3, WAV, meist M4A), aber immer mit 44,1 kHz. Danach abholen:

`int klang_entpackt_rate()`, `int klang_entpackt_kanaele()` (1 oder 2), `int klang_entpackt_lies(int kanal, Span<byte> 4·n)`, `klang_entpackt_weg()`.

`Task<byte[]> klang_als_sf2(string datei, int bank, int programm)` baut aus einem mitgelieferten Klang eine vollständige SF2, für „Rückwärts“ (`KlangDatei.Rueckwaerts` über `Klein.Bytes`).

MP3 schreiben (`Mp3.cs`) kann kein Browser von Haus aus. Bis es dafür einen eigenen Weg gibt, bietet die Webfassung WAV an.

## Mikrofon (`waveIn`)

Ohne Verstärkungsautomatik, Echo- und Rauschfilter, 44,1 kHz, ein Kanal, Stücke zu 2205 Samples. Die Tonhöhe rechnet das Programm weiter selbst.

| Funktion | |
|---|---|
| `Task<string[]> mikro_geraete()` | Namen; leere Texte, bis das Mikrofon einmal erlaubt wurde. In C# über ein `JSObject` abholen |
| `Task<int> mikro_los(int geraet, double hoechstens)` | −1 = Vorgabe, 15 Sekunden. 0 läuft, 1 kein Mikrofon, 2 nicht erlaubt, 4 belegt, 9 sonstiges |
| `double mikro_pegel()`, `double mikro_sekunden()` | Spitze des letzten Stücks 0 bis 1, Länge bisher |
| `int mikro_voll()` | 1, wenn die Zeit um ist oder das Gerät abgezogen wurde: statt des Ereignisses `Voll` abfragen |
| `int mikro_stopp()` | beendet und legt die Aufnahme zum Abholen hin (`klang_entpackt_lies(0, …)`) |

## Keyboards (`midi.js`)

| `winmm` | hier |
|---|---|
| | `Task<int> midi_start(int sysex)` nach einem Klick. 1 bereit, 2 kann der Browser nicht, 3 nicht erlaubt, 4 gestört. Mit `sysex` = 1 fragt der Browser strenger nach, dafür geht die Modellfrage |
| | `string midi_hinweis()` fertiger Satz, wenn es nicht geht (Safari, iPhone), sonst leer |
| | `midi_aenderung(Action)` bei jedem An- und Abstecken: dann `Pruefe` |
| `midiInGetNumDevs`, `midiInGetDevCapsW` | `int midiInGetNumDevs()`, `string midiInName(int i)` |
| `midiInOpen` + `PrepareHeader`, `AddBuffer`, `Start` | `int midiInOpen(int i)` liefert den Griff sofort. `int midiInStand(int h)`: 0 geht auf, 1 offen, 2 belegt, 3 abgesteckt |
| `midiInReset`, `UnprepareHeader`, `midiInClose` | `int midiInClose(int h)` |
| Rückruf 0x3C3 | `midi_rueckruf(Action<int,int,double> kurz, Action<int,byte[]> lang)`: `kurz(griff, Status \| d1 << 8 \| d2 << 16, Zeit in ms)`, auch 0xF8 und 0xFE wie bei winmm |
| Rückruf 0x3C4 | `lang(griff, bytes)`: immer eine vollständige SysEx von F0 bis F7 |
| `midiOutGetNumDevs`, `midiOutGetDevCapsW` | `int midiOutGetNumDevs()`, `string midiOutName(int i)` |
| `midiOutOpen`, `LongMsg`, `Reset`, `Close` | `int midiOutSend(int i, byte[] bytes)`: 0 unterwegs, 8 = SysEx nicht erlaubt |

Browser liefern immer ganze Nachrichten mit Status. Gerätenamen können anders lauten als unter Windows („Launchkey MK3 49 MIDI 1“), darum beim Erkennen auf Teile des Namens achten.

## Ohne Entsprechung

`timeBeginPeriod`, `timeEndPeriod`, Vorrang des Tonfadens, Wahl des Treibers (WASAPI, DirectSound), `Thread.Sleep` in `MidiAuskunft.Sende`: ersatzlos. Warten im Hauptfaden hält im Browser alles an.

## Klangdaten

`python netz/klang/klaenge.py` macht `daten/` neu (wenige Sekunden, nicht im Repo). Die Proben bleiben Byte für Byte die aus `klaenge-klein`. Große Klänge sind zeitlich geteilt: erst der Anfang jedes Tons, dann der Rest. Lizenzen und Nennungen wie in `inhalt/lizenzen`, sie müssen auf der Webseite stehen.
