// Prüft die App im Emulator: node pruefe.mjs neu|alt <Ordner für Bilder>. Bedient wird über adb, hineingesehen über die Entwicklerwerkzeuge von WebView
import { execFileSync } from 'child_process'; import fs from 'fs'; import path from 'path';
const [art, AUS] = process.argv.slice(2), PAKET = 'de.onnosklavier.app', H = 'https://appassets.androidplatform.net', warte = ms => new Promise(r => setTimeout(r, ms)); let schlecht = 0;
const adb = (...a) => { try { return execFileSync('adb', a, { encoding: 'utf8', maxBuffer: 1 << 26, stdio: ['ignore', 'pipe', 'pipe'] }).trim(); } catch (e) { return String(e.stdout || '') + String(e.stderr || ''); } }, sh = b => adb('shell', b);
const ok = (w, x, mehr) => { console.log((x ? 'ok      ' : 'FEHLER  ') + w + (mehr === undefined ? '' : '  ' + (typeof mehr === 'string' ? mehr : JSON.stringify(mehr)).slice(0, 500))); if (!x) schlecht++; return x; };
const bild = n => fs.writeFileSync(path.join(AUS, n + '.png'), execFileSync('adb', ['exec-out', 'screencap', '-p'], { maxBuffer: 1 << 28 }));
const vorn = () => /ResumedActivity.*?(\S+\/\S+)/.exec(sh('dumpsys activity activities'))?.[1] || '', inApp = () => vorn().startsWith(PAKET);
const bis = async (f, ms = 20000, takt = 300) => { const t = Date.now(); for (;;) { try { const x = await f(); if (x) return x; } catch { } if (Date.now() - t > ms) return null; await warte(takt); } };
// Knopf auf dem Bildschirm suchen (auch in fremden Fenstern) und antippen
const baum = () => { sh('uiautomator dump /sdcard/baum.xml'); return sh('cat /sdcard/baum.xml'); };
const knoten = re => { for (const m of baum().matchAll(/<node [^>]*>/g)) { const a = n => new RegExp(` ${n}="([^"]*)"`).exec(m[0])?.[1] || ''; if (re.test(a('text')) || re.test(a('resource-id')) || re.test(a('content-desc'))) { const [x, y, u, v] = a('bounds').match(/\d+/g).map(Number); return { x: (x + u) / 2, y: (y + v) / 2, text: a('text') }; } } return null; };
const tippe = async (re, ms = 12000) => { const k = await bis(() => knoten(re), ms); if (k) sh(`input tap ${k.x} ${k.y}`); return k; };

// ---------- Entwicklerwerkzeuge ----------
let ws, nr = 0; const offen = new Map(), klagen = [];
async function verbinde() { for (let i = 0; ; i++) try { return await verbindeEinmal(40000); } catch (e) { if (i > 3) throw e; await warte(3000); } } // ein eben abgestürztes Fenster steht noch kurz in der Liste
async function verbindeEinmal(ms) {
  try { ws?.close(); } catch { } for (const o of offen.values()) o[1](new Error('getrennt')); offen.clear();
  const ziel = await bis(async () => { const pid = sh('pidof ' + PAKET).split(/\s+/)[0]; if (!pid) return null; adb('forward', 'tcp:9333', 'localabstract:webview_devtools_remote_' + pid); return (await (await fetch('http://127.0.0.1:9333/json', { signal: AbortSignal.timeout(3000) })).json()).find(x => x.type === 'page' && x.url.startsWith(H)); }, ms); if (!ziel) throw new Error('Keine Seite in der App gefunden');
  ws = new WebSocket(ziel.webSocketDebuggerUrl); await new Promise((r, n) => { ws.onopen = r; ws.onerror = n; });
  ws.onmessage = e => { const m = JSON.parse(e.data), p = m.params; if (m.id) { const o = offen.get(m.id); offen.delete(m.id); if (o) m.error ? o[1](new Error(JSON.stringify(m.error))) : o[0](m.result); } else if (m.method === 'Runtime.exceptionThrown') klagen.push(p.exceptionDetails.exception?.description || p.exceptionDetails.text); else if (m.method === 'Runtime.consoleAPICalled' && p.type === 'error') klagen.push(p.args.map(a => a.value ?? a.description).join(' ')); };
  await ruf('Runtime.enable', {}, 10000); await ruf('Page.enable', {}, 10000); }
const ruf = (method, params = {}, ms = 100000) => new Promise((a, b) => { const id = ++nr, u = setTimeout(() => { offen.delete(id); b(new Error(method + ' antwortet nicht')); }, ms); offen.set(id, [x => { clearTimeout(u); a(x); }, x => { clearTimeout(u); b(x); }]); ws.send(JSON.stringify({ id, method, params })); });
const js = async (a, geste = true, ms) => { const r = await ruf('Runtime.evaluate', { expression: a, awaitPromise: true, returnByValue: true, userGesture: geste }, ms); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; };
const da = ms => bis(() => js('document.documentElement.classList.contains("da") && !!window.kern'), ms);
// Hört am Ausgang jedes AudioContext mit und merkt sich, was die Hülle schickt
const LAUSCHER = `(() => { if (window.__pegel) return; const A = window.AudioContext, l = [], v = AudioNode.prototype.connect; AudioNode.prototype.connect = function (z, ...r) { if (z instanceof AudioDestinationNode && z.context instanceof A) { let a = l.find(x => x.context === z.context); if (!a) { a = z.context.createAnalyser(); a.fftSize = 2048; l.push(a); } v.call(this, a); } return v.call(this, z, ...r); };
  window.__pegel = async ms => { const b = new Float32Array(2048); let m = 0; const t = performance.now(); while (performance.now() - t < ms) { for (const a of l) { a.getFloatTimeDomainData(b); for (const x of b) m = Math.max(m, Math.abs(x)); } await new Promise(r => setTimeout(r, 20)); } return m; }; window.__uhren = () => l.map(a => [a.context.state, a.context.currentTime, a.context.sampleRate, a.context.baseLatency, a.context.outputLatency]);
  const e = window.__ereignisse = []; let f; Object.defineProperty(window, 'onnoEreignis', { configurable: true, get: () => f && ((w, x) => { e.push([w, x, performance.now()]); return f(w, x); }), set: x => f = x }); })()`;
const ereignisse = was => js(`__ereignisse.filter(x => x[0] === ${JSON.stringify(was)}).map(x => x[1])`);

const hu = `(window.__hu ||= import('/spielen/huelle.js').then(m => m.huelle.bereit))`; let B, HO, p, w, k, r; process.on('unhandledRejection', () => { }); // Dialoge, auf die niemand mehr wartet
// Jeder Teil für sich: Scheitert einer, laufen die anderen trotzdem. Vorher ist die App wieder vorn
async function teil(name, f) { try { if (!inApp()) { sh(`am start -n ${PAKET}/.Haupt`); await warte(1500); } await f(); } catch (e) { ok(name, false, String(e.message || e)); bild('abbruch-' + name.toLowerCase()); try { await verbinde(); await da(60000); } catch { } } }
// Lauteste Stelle, während eine Taste gehalten wird. adb sperrt node, darum hört die Seite schon vorher zu
const klang = async () => { let m = 0; for (let i = 0; i < 3 && m <= 0.001; i++) { const h = js('__pegel(3500)'); await warte(200); sh(`input swipe ${Math.round(B * .5)} ${Math.round(HO * .82)} ${Math.round(B * .5)} ${Math.round(HO * .82)} 700`); m = await h; } return m; };
// Als hätte Android den Speicher gebraucht. „am kill“ rührt den Prozess nicht an, weil das erfundene Keyboard darin läuft
// Schaut zwanzigmal je Sekunde, ob auf der Leinwand etwas zu sehen ist. Wird sie neu bemessen, ist sie leer, bis das Programm wieder malt. Antwort: Millisekunden dunkel, längstes Stück, am Ende hell?
const SCHAUER = `window.__schau = ms => new Promise(fertig => { const k = document.createElement('canvas'); k.width = k.height = 24; const x = k.getContext('2d', { willReadFrequently: true }), t0 = performance.now(); let zuletzt = t0, dunkel = 0, stueck = 0, laengstes = 0, schau0 = 0; const cv = document.getElementById('c'), W = Object.getOwnPropertyDescriptor(HTMLCanvasElement.prototype, 'width'); let bemessen = 0; Object.defineProperty(cv, 'width', { configurable: true, get() { return W.get.call(this); }, set(v) { bemessen++; W.set.call(this, v); } }); (function schau() { const c = cv; schau0++; x.fillRect(0, 0, 24, 24); x.drawImage(c, 0, 0, 24, 24); const d = x.getImageData(0, 0, 24, 24).data; let hell = 0; for (let i = 0; i < d.length; i += 4) if (d[i] + d[i + 1] + d[i + 2] > 60) hell++; const jetzt = performance.now(), da = hell > 60; if (!da) { dunkel += jetzt - zuletzt; stueck += jetzt - zuletzt; laengstes = Math.max(laengstes, stueck); } else stueck = 0; zuletzt = jetzt; if (jetzt - t0 > ms) { delete cv.width; fertig({ dunkel: Math.round(dunkel), laengstes: Math.round(laengstes), bemessen, geschaut: schau0, hell: da }); } else setTimeout(schau, 50); })(); }); 0`;
const beende = async () => { const alt = sh('pidof ' + PAKET); sh('kill -9 ' + alt); await warte(1500); return !!alt && sh('pidof ' + PAKET) !== alt; };
async function neu() {
  sh(`pm enable ${PAKET}/.ProbeKeyboard`); const t0 = Date.now(); console.log(sh(`am start -W -n ${PAKET}/.Haupt`).replace(/\s*\n\s*/g, ' | ')); await warte(350); bild('01-start'); await verbinde();
  const an = await da(120000); ok('Programm läuft', !!an, `${((Date.now() - t0) / 1000).toFixed(1)} s nach dem Antippen (Emulator, ohne Grafikkarte)`); if (!an) { bild('01-haengt'); console.log(klagen.slice(0, 5)); throw new Error('Das Programm startet nicht'); }
  await warte(1500); bild('02-da');
  // Von hier an mit Lauscher, dafür einmal neu laden
  await ruf('Page.addScriptToEvaluateOnNewDocument', { source: LAUSCHER }); const t1 = Date.now(); await ruf('Page.reload'); await warte(1000); ok('Neu geladen', !!await da(120000), `${((Date.now() - t1) / 1000).toFixed(1)} s`); await warte(1500);

  const u = await js(`(async () => { const h = async (p, k) => { const r = await fetch(p, k); return [r.status, r.headers.get('content-type'), r.headers.get('content-length'), new Uint8Array(await r.arrayBuffer())]; }, n = performance.getEntriesByType('resource').map(x => x.name).find(x => /\\.wasm$/.test(x)), w = await h(n), g = await h('/spielen/inhalt.gz'), v = await h('/klang/daten/verzeichnis.json'), l = 'fluegel-0.bin', a = await h('/klang/daten/' + l), t = await h('/klang/daten/' + l, { headers: { Range: 'bytes=100000-100999' } }), o = await h('/klang/daten/' + l, { headers: { Range: 'bytes=-500' } }), gleich = (x, y) => x.length === y.length && x.every((b, i) => b === y[i]);
    let fremd = 'offen'; try { await fetch('https://example.com/'); } catch { fremd = 'zu'; } const fehlt = (await h('/gibtesnicht')).slice(0, 1);
    return { ort: location.href, sicher: isSecureContext, worklet: typeof AudioWorkletNode, mikro: !!navigator.mediaDevices?.getUserMedia, sprache: navigator.language, ua: navigator.userAgent, bild: [innerWidth, innerHeight, devicePixelRatio], wasm: [w[0], w[1], +w[2], w[3].length], gz: [g[1], g[3][0], g[3][1], +g[2] === g[3].length, g[2]], json: v[1], teil: [t[0], t[3].length, gleich(t[3], a[3].slice(100000, 101000))], ende: [o[0], o[3].length, gleich(o[3], a[3].slice(-500))], fremd, fehlt, csp: (await fetch('/spielen/index.html')).headers.get('content-security-policy') }; })()`);
  console.log('        ' + JSON.stringify(u)); ok('Herkunft stimmt', u.ort.startsWith(H + '/spielen/')); ok('Sicherer Kontext, AudioWorklet, Mikrofon möglich', u.sicher && u.worklet === 'function' && u.mikro); ok('WASM mit richtigem Typ und Länge', u.wasm[0] === 200 && u.wasm[1] === 'application/wasm' && u.wasm[2] === u.wasm[3]); ok('inhalt.gz bleibt gepackt', u.gz[1] === 0x1F && u.gz[2] === 0x8B && u.gz[3]);
  ok('Teilstücke (Range)', u.teil[0] === 206 && u.teil[1] === 1000 && u.teil[2] && u.ende[1] === 500 && u.ende[2]); ok('Fremde Adressen sind zu, Fehlendes ist 404', u.fremd === 'zu' && u.fehlt[0] === 404); ok('Sicherheitsregeln (CSP)', /script-src 'self' 'wasm-unsafe-eval'/.test(u.csp || '')); ok('Quer auf dem Telefon', u.bild[0] > u.bild[1]);
  await js('window.__marke = 1; 0');

  // Wo bleibt die Zeit beim Start? Einmal neu laden mit Profil, danach (ganz am Ende) kalte Starts
  await teil('Startprofil', async () => {
  await ruf('Profiler.enable'); await ruf('Profiler.setSamplingInterval', { interval: 2000 }); await ruf('Profiler.start'); const t0 = Date.now(); await ruf('Page.reload'); await warte(500); await da(120000); const ms = Date.now() - t0, { profile: pr } = await ruf('Profiler.stop'); await ruf('Profiler.disable');
  const kn = new Map(pr.nodes.map(n => [n.id, n])), summe = {}, je = {}; pr.samples.forEach((id, i) => { const f = kn.get(id).callFrame, w = (f.url ? f.url.replace(/^.*\/([^/]+)$/, '$1').replace(/\?.*/, '') : f.functionName) || '?', dt = pr.timeDeltas[i] / 1000; summe[w] = (summe[w] || 0) + dt; const n = w + ' ' + (f.functionName || '-') + ':' + f.lineNumber; je[n] = (je[n] || 0) + dt; });
  const oben = (o, n) => Object.entries(o).sort((a, b) => b[1] - a[1]).slice(0, n).map(([k, v]) => k + ' ' + Math.round(v)).join(' | '); console.log(`        Neu laden ${ms} ms, Hauptfaden nach Datei (ms): ${oben(summe, 14)}`); console.log('        nach Funktion: ' + oben(je, 16)); await warte(1500); await js('window.__marke = 1; 0');
  });

  // Navigation nach draußen
  await teil('Navigation', async () => {
  await js(`location.href = 'https://example.com/'; 0`); await warte(4000); const da2 = vorn(); sh(`am start -n ${PAKET}/.Haupt`); await warte(1500); ok('Fremde Seite öffnet sich im Browser, nicht im Fenster', await js('window.__marke === 1 && location.host') === 'appassets.androidplatform.net' && !da2.startsWith(PAKET), da2); const rahmen = await js(`new Promise(r => { const f = document.createElement('iframe'); f.src = 'https://example.com/'; f.onload = () => { f.remove(); r('leer'); }; document.body.append(f); setTimeout(() => r('nichts'), 3000); })`); console.log('        iframe: ' + rahmen);
  });

  // Ton
  await teil('Ton', async () => {
  [B, HO] = sh('wm size').match(/(\d+)x(\d+)/).slice(1).map(Number).sort((a, b) => b - a); await js(`kern.Sag('geh\\0Instrumente'); 0`); await warte(2500); sh(`input swipe ${Math.round(B * .5)} ${Math.round(HO * .82)} ${Math.round(B * .5)} ${Math.round(HO * .82)} 700`); p = await js('__pegel(1500)'); if (!(p > 0.001)) { for (const x of [.3, .6]) { sh(`input swipe ${Math.round(B * x)} ${Math.round(HO * .85)} ${Math.round(B * x)} ${Math.round(HO * .85)} 700`); p = Math.max(p, await js('__pegel(1500)')); } }
  bild('03-instrumente'); ok('Taste antippen klingt', p > 0.001, { pegel: p, uhren: await js('__uhren()') }); const af = sh('dumpsys audio'); ok('Audiofokus liegt bei der App', new RegExp('Audio Focus stack entries[\\s\\S]{0,1200}' + PAKET.replaceAll('.', '\\.')).test(af)); console.log('        ' + (sh('dumpsys media.audio_flinger').split('\n').filter(x => /Sample rate|HAL frame count|Fast track|FastMixer/i.test(x)).slice(0, 5).map(x => x.trim()).join(' | ')));
  });

  // MIDI mit dem erfundenen Keyboard
  await teil('MIDI', async () => {
  const m = await js(`(async () => { const z = await navigator.requestMIDIAccess({ sysex: true }); for (let i = 0; i < 40 && ![...z.inputs.values()].some(x => x.name === 'Probeklavier'); i++) await new Promise(r => setTimeout(r, 100)); const e = [...z.inputs.values()].find(x => x.name === 'Probeklavier'), a = [...z.outputs.values()].find(x => x.name === 'Probeklavier'); if (!e || !a) return { ports: [[...z.inputs.values()].map(x => x.name), [...z.outputs.values()].map(x => x.name)] }; await new Promise(r => setTimeout(r, 600));
    const da = []; e.addEventListener('midimessage', x => da.push([Array.from(x.data).map(y => y.toString(16).padStart(2, '0')).join(''), x.timeStamp, performance.now()])); const t = performance.now(); const wart = async n => { for (let i = 0; i < 500 && da.length < n; i++) await new Promise(r => setTimeout(r, 20)); }; a.send([0xF0, 0x7E, 0x7F, 6, 1, 0xF7]); await wart(8); const l = da.splice(0), weg = []; for (let i = 0; i < 15; i++) { const s = performance.now(); a.send([0x90, 72, 1]); await wart(1); a.send([0x80, 72, 0]); await wart(2); const x = da.splice(0)[0]; if (x) weg.push([x[1] - s, x[2] - s, x[2] - x[1]]); } const mitte = k => weg.map(x => x[k]).sort((a, b) => a - b)[weg.length >> 1]; return { l: l.map(x => x[0]), zeit: l.map(x => [x[1] - t, x[2] - t]), anzahl: weg.length, stempel: mitte(0), da: mitte(1), verzug: mitte(2) }; })()`);
  ok('MIDI: erfundenes Keyboard ist da', !!m.l, m); if (m.l) { ok('MIDI: Strom richtig zerlegt', m.l.join(' ') === '903c64 903e65 f8 904000 f8 f0010203f7 c105 f07e7f0601f7', m.l.join(' ')); ok('MIDI: Zeitstempel passen zur Uhr der Seite', m.zeit.every(([a, b]) => a > -8 && a <= b + 8), { hinUndZurueck: m.da, stempelNach: m.stempel, vomStempelZurSeite: m.verzug }); }
  await js(`kern.Sag('geh\\0Instrumente'); 0`); await warte(500); await js(`(async () => { const z = await navigator.requestMIDIAccess(); const a = [...z.outputs.values()].find(x => x.name === 'Probeklavier'); if (a) { a.send([0x90, 60, 110]); setTimeout(() => a.send([0x80, 60, 0]), 900); } })(); 0`); p = await js('__pegel(1200)'); bild('04-midi'); ok('MIDI-Taste klingt', p > 0.001, { pegel: p });
  });

  // Mikrofon: erst ablehnen, dann erlauben
  await teil('Mikrofon', async () => {
  const mik = () => js(`navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false } }).then(async s => { const c = new AudioContext(), q = c.createMediaStreamSource(s), a = c.createAnalyser(), b = new Float32Array(a.fftSize); q.connect(a); let m = 0, t0 = c.currentTime; for (let i = 0; i < 50; i++) { await new Promise(r => setTimeout(r, 40)); a.getFloatTimeDomainData(b); for (const x of b) m = Math.max(m, Math.abs(x)); } const e = s.getAudioTracks()[0], r = { an: e.readyState, stumm: e.muted, name: e.label, pegel: m, lief: c.currentTime - t0 }; s.getTracks().forEach(x => x.stop()); c.close(); return r; }, e => ({ fehler: e.name }))`, true, 180000);
  w = mik(); k = await tippe(/permission_deny_button/, 60000); r = await w; ok('Mikrofon abgelehnt', !!k && r.fehler === 'NotAllowedError', r); w = mik(); await bis(() => knoten(/permission_allow_foreground_only_button/), 60000); bild('05-mikrofon'); k = await tippe(/permission_allow_foreground_only_button/, 60000); r = await w; ok('Mikrofon erlaubt und läuft', !!k && r.an === 'live' && r.lief > 1, r); await warte(500); ok('Nach dem Mikrofon klingt es noch', (p = await klang()) > 0.001, { pegel: p, uhren: await js('__uhren()') });
  });

  // Datei speichern, öffnen
  await teil('Dateien', async () => {
  r = await js(`${hu}.then(h => h.info)`); ok('info', r.system === 'android' && !!r.fassung && r.midi === true, r); const inh = 'Moin '.repeat(300000);
  w = js(`${hu}.then(h => h.speichere('Probe: Lied.txt', new TextEncoder().encode('Moin '.repeat(300000)), 'text/plain'))`); await bis(() => knoten(/^save$|^speichern$/i), 15000); bild('06-speichern'); k = await tippe(/^save$|^speichern$/i, 3000); r = await Promise.race([w, warte(15000)]); await warte(500); const d = sh('ls -l /sdcard/Download/ /sdcard/Documents/ 2>/dev/null'); ok('Datei gespeichert, in Teilen', r === true && d.includes(String(inh.length)), d.split('\n').filter(x => /Probe/.test(x)).join('|'));
  w = js(`${hu}.then(h => h.speichere('nein.txt', new Uint8Array(10), 'text/plain'))`); await bis(() => knoten(/^save$|^speichern$/i), 15000); for (let i = 0; i < 4 && !inApp(); i++) { sh('input keyevent 4'); await warte(900); } r = await Promise.race([w, warte(8000)]); ok('Speichern abgebrochen', r === false, r);
  await js(`(() => { const i = window.__wahl = document.createElement('input'); i.type = 'file'; i.accept = '.onno,.mid'; i.multiple = true; i.oncancel = () => window.__wahl = 'zu'; document.body.append(i); i.click(); })(); 0`); ok('Dateiauswahl geht auf', !!await bis(() => !inApp(), 8000), vorn()); await warte(1500); await warte(1500); bild('07-dateien'); for (let i = 0; i < 4 && !inApp(); i++) { sh('input keyevent 4'); await warte(900); } await js(`document.querySelectorAll('input[type=file]').forEach(x => x.remove()); 0`);
  });

  // Anmelden: Browser geht auf, Rückweg über onnosklavier://
  await teil('Anmelden', async () => {
  w = js(`${hu}.then(h => h.anmelden('https://example.com/?probe=1'))`); ok('Anmelden öffnet den Browser', !!await bis(() => !inApp(), 10000), vorn()); await warte(2500); bild('08-anmelden'); sh(`am start -a android.intent.action.VIEW -c android.intent.category.BROWSABLE -d 'onnosklavier://konto/zurueck?code=abc&zustand=xyz'`); r = await Promise.race([w, warte(10000)]); ok('Rückkehr bringt die ganze Adresse', r === 'onnosklavier://konto/zurueck?code=abc&zustand=xyz' && await js('__marke') === 1, r);
  w = js(`${hu}.then(h => h.anmelden('https://example.com/?probe=2'))`); await bis(() => !inApp(), 10000); await warte(1500); for (let i = 0; i < 5 && !inApp(); i++) { sh('input keyevent 4'); await warte(900); } r = await Promise.race([w, warte(8000).then(() => 'keine Antwort')]); ok('Anmelden abgebrochen', r === null, r);
  sh(`am start -a android.intent.action.VIEW -d 'onnosklavier://konto/zurueck?code=boese'`); await warte(1200); ok('Ungebetene Rückkehr ändert nichts', await js('__marke') === 1);
  w = js(`${hu}.then(h => h.teile('Mein Lied', 'https://example.com/song/abc'))`); r = await Promise.race([w, warte(8000)]); await warte(1200); const blatt = await bis(() => !inApp() && vorn(), 10000); await warte(1500); bild('09-teilen'); ok('Teilen', r === true && !!blatt, blatt); for (let i = 0; i < 3 && !inApp(); i++) { sh('input keyevent 4'); await warte(700); }
  await js(`${hu}.then(h => { h.wach(true); }); 0`); await warte(500); const wach = /KEEP_SCREEN_ON/.test(sh('dumpsys window windows').split(PAKET + '/').slice(1).join('').slice(0, 6000)); ok('Bildschirm bleibt an', wach);
  });

  // Zurück
  await teil('Zurück', async () => {
  await js(`kern.Sag('geh\\0Studio'); 0`); await warte(3000); bild('10-studio'); const vorher = (await ereignisse('zurueck')).length; sh('input keyevent 4'); await warte(1200); ok('Zurück kommt bei der Seite an', (await ereignisse('zurueck')).length === vorher + 1, vorn()); bild('11-zurueck'); let n = 0; for (; n < 6 && inApp(); n++) { sh('input keyevent 4'); await warte(1000); } console.log(`        nach ${n + 1}-mal Zurück im Hintergrund: ${!inApp()}`); sh(`am start -n ${PAKET}/.Haupt`); await warte(1500); ok('Danach ist alles noch da', await js('__marke') === 1);
  });

  // Bildschirmtastatur: ein Feld ganz unten muss über ihr zu sehen sein, das Suchfeld im Studio auch
  await teil('Tastatur', async () => {
  sh('settings put secure show_ime_with_hard_keyboard 1'); await js(`(() => { const e = window.__f = document.createElement('input'); e.setAttribute('style', 'position:fixed;left:40%;bottom:12px;width:220px;height:36px;z-index:99;font-size:16px'); document.body.append(e); })(); 0`); const k5 = await js('devicePixelRatio * (innerHeight - 30)'), x5 = await js('devicePixelRatio * innerWidth * .4 + 200'); adb('logcat', '-c');
  sh(`input tap ${Math.round(x5)} ${Math.round(k5)}`); await warte(4000); sh('input text Moin'); await warte(1500); bild('18-tastatur'); let z = adb('logcat', '-d', '-s', 'Onno:I').match(/Tastatur (\d+), Seite rückt (-?\d+)/); ok('Seite rückt über die Tastatur', !!z && +z[1] > 0 && +z[2] < 0 && await js('__f.value') === 'Moin', z?.[0] || 'nichts gemeldet, Tastatur offen: ' + /mInputShown=true/.test(sh('dumpsys input_method')));
  sh('input keyevent 4'); await warte(1500); z = adb('logcat', '-d', '-s', 'Onno:I').match(/Tastatur 0, Seite rückt (-?\d+)/); ok('Und wieder zurück', !!z && +z[1] === 0 && inApp(), z?.[0]); await js('__f.remove(); 0');
  await js(`kern.Sag('geh\\0Studio'); 0`); await warte(2500); sh(`input tap ${Math.round(B * .19)} ${Math.round(HO * .42)}`); await warte(3500); bild('19-suche'); if (/mInputShown=true/.test(sh('dumpsys input_method'))) { sh('input keyevent 4'); await warte(1000); }
  });

  // Drehen
  await teil('Drehen', async () => {
  sh('settings put system accelerometer_rotation 0'); for (const x of [3, 0, 1]) { sh('settings put system user_rotation ' + x); await warte(1500); } const g = await js('[innerWidth, innerHeight, window.__marke]'); ok('Drehen: bleibt quer, lädt nicht neu', g[0] > g[1] && g[2] === 1, g);
  const rand = () => js(`(() => { const d = document.createElement('div'); d.style.cssText = 'position:fixed;padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)'; document.body.append(d); const s = getComputedStyle(d), a = [parseFloat(s.paddingLeft), parseFloat(s.paddingRight), innerWidth]; d.remove(); const b = document.getElementById('c').getBoundingClientRect(); return { links: a[0], rechts: a[1], bild: [b.left, a[2] - b.right] }; })()`);
  r = await rand(); ok('Die Kerbe verdeckt nichts', (r.links > 0 || r.rechts > 0) && r.bild[0] >= r.links - 1 && r.bild[1] >= r.rechts - 1, r);
  // Tablet: kleinste Breite 800 dp
  await js(SCHAUER); adb('logcat', '-c'); const dreh = async (tu, ms = 9000) => { const v = js(`__schau(${ms})`); await warte(300); tu(); return await v; }; let d, t;
  d = await dreh(() => { sh('wm size 1600x2560'); sh('wm density 320'); sh('settings put system user_rotation 0'); }); t = await js('[innerWidth, innerHeight, window.__marke]'); bild('12-tablet-hoch'); ok('Tablet hochkant erlaubt, lädt nicht neu', t[1] > t[0] && t[2] === 1, t); ok('Tablet hochkant: gemalt', d.hell, d);
  d = await dreh(() => sh('settings put system user_rotation 1')); t = await js('[innerWidth, innerHeight, window.__marke]'); bild('13-tablet-quer'); ok('Tablet quer', t[0] > t[1] && t[2] === 1, t); ok('Tablet quer: gemalt', d.hell, d); console.log('        Breite beim Drehen: ' + (adb('logcat', '-d', '-s', 'Onno:I').match(/Breite .*/g) || ['nie falsch gesehen']).join(', '));
  // Gegenprobe: dieselbe Drehung, dazu sechsmal je 100 ms ein Pixel schmaler, wie es die Hülle in Lauf 11 tat
  d = await dreh(() => { sh('settings put system user_rotation 0'); sh(`am start -n ${PAKET}/.Haupt --ei ruettel 6`); }); bild('13b-geruettelt'); console.log('        Gegenprobe mit sechs Eingriffen: ' + JSON.stringify(d)); d = await dreh(() => sh('settings put system user_rotation 1')); console.log('        noch einmal ohne: ' + JSON.stringify(d));
  sh('wm size reset'); sh('wm density reset'); sh('settings put system user_rotation 0'); await warte(3000); sh('cmd uimode night yes'); sh('settings put system font_scale 1.3'); await warte(2000); ok('Dunkel, große Schrift: lädt nicht neu', await js('__marke') === 1); sh('settings put system font_scale 1.0');
  });

  // Nur die Dichte ändert sich, wie bei der Anzeigegröße in den Einstellungen: einmal vor aller Augen, einmal im Hintergrund
  await teil('Anzeigegröße', async () => {
  const passt = () => js('[innerWidth, Math.round(innerWidth * devicePixelRatio), devicePixelRatio, window.__marke]'), gut = x => Math.abs(x[1] - B) < B * .02 && x[3] === 1; await js(`kern.Sag('geh\\0Instrumente'); 0`); adb('logcat', '-c');
  sh('wm density 540'); await warte(7000); let g = await passt(); bild('20-dichte'); ok('Größere Anzeige: Seite passt, lädt nicht neu', gut(g) && g[2] > 3, g); sh('input keyevent 3'); await warte(1500); sh('wm density reset'); await warte(1500); sh(`am start -n ${PAKET}/.Haupt`); await warte(7000); g = await passt(); bild('21-dichte-zurueck'); ok('Im Hintergrund zurückgestellt: Seite passt', gut(g) && g[2] < 3, g); console.log('        nachgeholfen: ' + (adb('logcat', '-d', '-s', 'Onno:I').match(/Breite .*/g) || ['nie']).join(', '));
  });

  // Hintergrund: auch länger, als die Seite sichern darf
  await teil('Hintergrund', async () => {
  await js('__ereignisse.length = 0'); const c0 = (await js('__uhren()'))[0]; sh('input keyevent 3'); await warte(14000); sh(`am start -n ${PAKET}/.Haupt`); await warte(2000); const e = (await js('__ereignisse')).map(x => x[0]).filter(x => /ruhe|weiter/.test(x)); ok('Hintergrund und zurück', await js('__marke') === 1 && e[0] === 'ruhe' && e.at(-1) === 'weiter', e); sh(`input swipe ${Math.round(B * .5)} ${Math.round(HO * .82)} ${Math.round(B * .5)} ${Math.round(HO * .82)} 700`); await js(`kern.Sag('geh\\0Instrumente'); 0`); await warte(1500); p = await klang(); ok('Danach klingt es wieder', p > 0.001, { pegel: p, vorher: c0, jetzt: await js('__uhren()') }); bild('15-wieder-da');
  });

  // Prozess beendet, Spielstand noch da
  await teil('Prozess', async () => {
  const liste = `new Promise(r => { const a = indexedDB.open('onno-dateien'); a.onsuccess = () => { const l = [], q = a.result.transaction('dateien').objectStore('dateien').openCursor(); q.onsuccess = () => { const c = q.result; if (c) { l.push([c.key, c.value.b?.length ?? c.value.b?.byteLength ?? -1, c.value.zeit]); c.continue(); } else { a.result.close(); r(l); } }; }; a.onerror = () => r(null); })`;
  sh('input keyevent 3'); await warte(1500); sh(`input swipe ${HO / 2} ${B * .8} ${HO / 2} ${B * .2} 200`); await warte(2000); bild('16-symbol'); sh('input keyevent 3'); await warte(1500);
  const vor = await js(liste); await js(`new Promise((r, n) => { const a = indexedDB.open('pruefung', 1); a.onupgradeneeded = () => a.result.createObjectStore('x'); a.onsuccess = () => { const t = a.result.transaction('x', 'readwrite', { durability: 'relaxed' }); t.objectStore('x').put('Moin', 1); t.oncomplete = () => r(1); t.onerror = n; }; })`); // gerade noch geschrieben, dann ist der Prozess weg
  const weg = await beende(); sh(`am start -W -n ${PAKET}/.Haupt`); await verbinde(); ok('Prozess beendet, startet neu', weg && !!await da(120000)); const nach = await js(liste), da2 = await js(`new Promise(r => { const a = indexedDB.open('pruefung', 1); a.onupgradeneeded = () => a.result.createObjectStore('x'); a.onsuccess = () => { const q = a.result.transaction('x').objectStore('x').get(1); q.onsuccess = () => { a.result.close(); r(q.result); }; }; })`);
  ok('Eben Geschriebenes überlebt', da2 === 'Moin', String(da2)); ok('Spielstand noch da', !!vor?.length && vor.filter(x => !x[0].endsWith('.bak')).every(x => nach?.some(y => y[0] === x[0])), { vorher: vor, nachher: nach });
  });

  // Android beendet die App hinter dem Browser: Die Rückkehr kommt an, sobald die Seite wieder da ist
  await teil('Rückkehr', async () => {
  js(`${hu}.then(h => h.anmelden('https://example.com/?probe=3'))`).catch(() => 0); await bis(() => !inApp(), 10000); await warte(3500); const tot = await beende(); adb('logcat', '-c'); sh(`am start -a android.intent.action.VIEW -d 'onnosklavier://konto/zurueck?code=spaet&zustand=1'`); await verbinde(); await da(120000); ok('Rückkehr, nachdem Android die App beendet hatte', tot && !!await bis(() => adb('logcat', '-d', '-s', 'Onno:I').includes('Ereignis rueckkehr'), 10000));
  });

  // Kerbe. Beim Umschalten legt Android das Fenster neu an, die Seite lädt dann einmal
  await teil('Kerbe', async () => {
  sh('cmd overlay enable-exclusive --category com.android.internal.display.cutout.emulation.double'); await warte(3000); await verbinde(); await da(120000); await warte(2500); bild('14-kerbe'); sh('cmd overlay disable com.android.internal.display.cutout.emulation.double'); await warte(3000); await verbinde(); ok('Nach der Kerbe', !!await da(120000));
  });

  // Absturz der Seite
  await teil('Absturz', async () => {
  await js('window.__marke = 2; 0'); ruf('Page.crash').catch(() => 0); await warte(4000); await verbinde(); ok('Seite abgestürzt, App lädt sie neu', !!await da(120000) && inApp()); await warte(1000); bild('17-nach-absturz');
  });
  await teil('Startzeit', async () => {
  for (const art of ['kalt 1', 'kalt 2', 'kalt 3', 'Bilder']) { sh('am force-stop ' + PAKET); await warte(4000); adb('logcat', '-c'); const uhr = +sh('date +%s%3N'); sh(`am start -n ${PAKET}/.Haupt`); if (art === 'Bilder') for (let i = 0; i < 22; i++) { bild('22-start-' + String(i).padStart(2, '0')); await warte(250); } await verbinde(); await da(120000); await warte(1500);
    const z = adb('logcat', '-d', '-s', 'Onno:I').match(/Zeit .*/g) || [], n = await js(`(() => { const r = performance.getEntriesByType('resource'), f = x => [x.name.split('/').pop().split('?')[0].slice(0, 40), Math.round(x.startTime), Math.round(x.responseEnd), Math.round((x.decodedBodySize || 0) / 1024)], p = performance.getEntriesByType('paint').map(x => [x.name, Math.round(x.startTime)]); return { anzahl: r.length, laengste: r.map(f).sort((a, b) => (b[2] - b[1]) - (a[2] - a[1])).slice(0, 9), letzte: r.map(f).sort((a, b) => a[1] - b[1]).slice(-6), bild: p }; })()`);
    console.log(`        ${art} (ms seit Prozessstart): ${z.map(x => x.slice(5)).join(', ')}`); console.log('        ' + JSON.stringify(n)); const a = await js(`performance.timeOrigin + (performance.getEntriesByName('first-contentful-paint')[0]?.startTime || 0)`), weg = +(z.join().match(/Startbild geht (\d+)/) || [])[1], proz = +(z.join().match(/fertig (\d+)/) || [])[1]; console.log(`        ab dem Antippen: erstes Bild der Seite ${Math.round(a - uhr)} ms; ab Prozessstart: Startbild geht ${weg}, fertig ${proz}`); }
  ok('Startzeit gemessen', true);
  });

  // Konto und Board aus der öffentlichen Seite. Angemeldet wird niemand
  await teil('Konto', async () => {
  ok('Konto ist dabei', await js('!!window.konto && !!konto.da')); await js(`konto.zeigeAnmeldung(); 0`); await warte(2500); bild('23-anmelden'); const wege = await js(`[...document.querySelectorAll('dialog[open] button')].map(x => x.textContent.trim()).filter(Boolean)`); ok('Anmelden bietet Google an', wege.some(x => /google/i.test(x)), wege);
  await js(`[...document.querySelectorAll('dialog[open] button')].find(x => /google/i.test(x.textContent))?.click(); 0`); const wo = await bis(() => !inApp() && vorn(), 20000); await warte(9000); bild('24-google'); ok('Google öffnet sich im Browser', !!wo, wo); for (let i = 0; i < 6 && !inApp(); i++) { sh('input keyevent 4'); await warte(900); } await warte(1500); ok('Abgebrochen, App lebt', inApp() && !!await da(60000)); bild('25-abgebrochen');
  await js(`document.querySelectorAll('dialog[open]').forEach(x => x.close()); (() => { const d = document.getElementById('tafel'); d.showModal(); konto.zeigeBoard(document.getElementById('ort'), { verlauf: false }); })(); 0`); await warte(6000); bild('26-board'); const txt = await js(`document.getElementById('ort').innerText.slice(0, 300)`); ok('Board öffnet sich', txt.length > 20, txt.replace(/\s+/g, ' ')); await js(`document.getElementById('tafel').close(); 0`);
  });
  sh('cmd uimode night no'); const fehler = klagen.filter(x => !/example\.com|Failed to load resource/.test(x)); for (const x of fehler.slice(0, 12)) console.log('        ' + String(x).slice(0, 400)); ok('Keine Ausnahme in der Seite', !fehler.length, fehler.length);
  const lc = adb('logcat', '-d', '-s', 'AndroidRuntime:E'); ok('Kein Absturz der App', !lc.includes(PAKET), lc.slice(-600)); console.log('        ' + sh('dumpsys meminfo ' + PAKET).split('\n').filter(x => /TOTAL PSS|TOTAL:/.test(x)).join(' ').trim() + ', Seite: ' + (sh('dumpsys meminfo | grep -i sandboxed_process | head -1')).trim()); }

async function alt() {
  sh(`am start -W -n ${PAKET}/.Haupt`); const k = await bis(() => knoten(/WebView/), 30000); await warte(500); bild('alt-1'); ok('Altes WebView: freundliche Meldung statt leerer Seite', !!k, k?.text); const b = await tippe(/Update now|Jetzt aktualisieren/); await warte(1500); ok('Knopf stürzt nicht ab (ohne Play Store)', !!b && /onnosklavier/.test(sh('pidof ' + PAKET) ? PAKET : '')); const lc = adb('logcat', '-d', '-s', 'AndroidRuntime:E'); ok('Kein Absturz der App', !lc.includes(PAKET), lc.slice(-600)); }

try { await (art === 'alt' ? alt() : neu()); } catch (e) { console.log('FEHLER  ' + (e.stack || e)); schlecht++; try { bild('abbruch'); } catch { } for (const x of klagen.slice(0, 10)) console.log('        ' + String(x).slice(0, 500)); }
console.log(schlecht ? schlecht + ' Prüfungen fehlgeschlagen' : 'Alles in Ordnung'); process.exit(schlecht ? 1 : 0);
