// Hauptfaden: flache Funktionen mit denselben Namen und Rückgaben wie die benutzten Stellen aus libfluidsynth-3, waveIn und sndfile. Kein Aufruf wartet.
// Vorher einmal: await klang_start('./klang/'). Welche es gibt und was sie tun, steht in SCHNITTSTELLE.md.
import { Synth, Bank } from './synth.js';
import { Lager, kurz } from './lager.js';
import { entpacke } from './entpacker.js';
let basis = './', ctx = null, knoten = null, lader = null, verzeichnis = {}, plan = -1, naechste = 1, geste = 0, meldung = null, heap = null, stoerung = '';
const dinge = new Map(), dateien = new Map(), pegel = [0, 0], zahlen = { stimmen: 0, verworfen: 0 }, zustand = new Map(); const neu = x => { const n = naechste++; dinge.set(n, x); return n; };
const sage = (art, text) => { stoerung = text; if (meldung) meldung(art, text); else console.warn('Klang: ' + text); };
const knapp = () => typeof navigator !== 'undefined' && (navigator.deviceMemory && navigator.deviceMemory <= 4 || /iPhone|iPad|Android/.test(navigator.userAgent || ''));

// ---------- Start ----------
export async function klang_start(ort = './') {
  basis = new URL(ort, typeof document === 'undefined' ? import.meta.url : document.baseURI).href; verzeichnis = await (await fetch(basis + 'daten/verzeichnis.json')).json(); const A = globalThis.AudioContext || globalThis.webkitAudioContext; if (!A) { sage('ausgang', 'Dieser Browser kann keinen Ton ausgeben.'); return 0; }
  try { ctx = new A({ sampleRate: 48000, latencyHint: 'interactive' }); } catch { try { ctx = new A({ latencyHint: 'interactive' }); } catch { return 0; } }
  try { if (!ctx.audioWorklet) throw new Error('kein AudioWorklet (die Seite braucht https)'); await ctx.audioWorklet.addModule(basis + 'synth.js'); } catch (e) { sage('ausgang', String(e.message || e)); ctx.close(); ctx = null; return 0; }
  knoten = new AudioWorkletNode(ctx, 'onno-klang', { numberOfInputs: 0, outputChannelCount: [2], processorOptions: { kanaele: 224 } }); knoten.onprocessorerror = () => sage('ausgang', 'Der Tonfaden ist stehen geblieben.');
  const tor = new MessageChannel(); lader = new Worker(basis + 'lader.js', { type: 'module' }); lader.postMessage(['start', basis + 'daten/', tor.port1, knapp() ? 160e6 : 500e6], [tor.port1]); knoten.port.postMessage(['tor', tor.port2], [tor.port2]);
  lader.onmessage = e => { const m = e.data; if (m[0] === 'spielbar' || m[0] === 'ganz') { const k = m[1] + '|' + m[2] + '|' + m[3], z = zustand.get(k) || { stand: 0, w: [] }; z.stand = Math.max(z.stand, m[0] === 'ganz' ? 2 : 1); zustand.set(k, z); z.w = z.w.filter(([ab, ja]) => z.stand >= ab ? (ja(1), false) : true); } else if (m[0] === 'fehler') { sage('klang', m[1] + ': ' + m[2]); for (const z of zustand.values()) for (const w of z.w.splice(0)) w[1](0); } else if (m[0] === 'meldung') sage('netz', m[1]); };
  knoten.port.onmessage = e => { const m = e.data; if (m[0] === 'pegel') { pegel[0] = m[1]; pegel[1] = m[2]; zahlen.stimmen = m[3]; zahlen.verworfen = m[5]; zahlen.gemessen = performance.now(); } else if (m[0] === 'fehlt') lader.postMessage(['dringend', m[1], m[2]]); };
  // Browser geben erst nach einer Berührung Ton. iOS hält ihn außerdem an, wenn die Seite in den Hintergrund geht
  const wach = () => { geste = performance.now(); if (ctx && ctx.state !== 'running') ctx.resume().catch(() => { }); }; for (const a of ['pointerdown', 'pointerup', 'touchend', 'keydown']) addEventListener(a, wach, { capture: true, passive: true }); document.addEventListener('visibilitychange', () => { if (!document.hidden && geste && ctx.state !== 'running') ctx.resume().catch(() => { }); }); return 1;
}
export function klang_meldung(f) { meldung = f; } export function klang_letzte_stoerung() { return stoerung; }
export function klang_laeuft() { return ctx && ctx.state === 'running' ? 1 : 0; }
export function klang_aufwecken() { geste = performance.now(); if (ctx && ctx.state !== 'running') ctx.resume().catch(() => { }); return klang_laeuft(); }
export function klang_uhr() { return ctx ? ctx.currentTime : 0; }
export function klang_plan(t) { plan = t; } // Sekunden auf klang_uhr(), -1 = sofort. Gilt für alle folgenden Aufrufe an den Live-Motor
export function klang_verzug() { return ctx ? (ctx.outputLatency || 0) + (ctx.baseLatency || 0) + 128 / ctx.sampleRate : 0; }
export function klang_pegel(seite) { return zahlen.gemessen && performance.now() - zahlen.gemessen < 200 ? pegel[seite ? 1 : 0] : 0; }
export function klang_verworfen() { return zahlen.verworfen; }

// ---------- libfluidsynth-3 ----------
export function new_fluid_settings() { return neu({ art: 'einst', 'synth.gain': .2, 'synth.midi-channels': 16, 'synth.polyphony': 256 }); }
const setze = (s, n, v) => { const e = dinge.get(s); if (!e) return -1; e[n] = v; return 0; };
export function fluid_settings_setstr(s, n, v) { return setze(s, n, v); } export function fluid_settings_setint(s, n, v) { return setze(s, n, v); } export function fluid_settings_setnum(s, n, v) { return setze(s, n, v); }
// lebt: am Lautsprecher. sonst Rechnen im Speicher (motor) oder Mitschrift für den Export (schrift)
class Geraet { constructor(e) { this.einst = { kanaele: e['synth.midi-channels'], stimmen: e['synth.polyphony'], laut: e['synth.gain'] }; this.lebt = false; this.motor = null; this.schrift = null; this.vorher = []; this.zeit = 0; this.kan = new Map(); this.baenke = new Map(); this.stapel = []; this.cc = new Map(); this.hallAus = e['synth.reverb.active'] === 0; } }
export function new_fluid_synth(s) { return neu(new Geraet(dinge.get(s) || {})); }
export function delete_fluid_synth(y) { const g = dinge.get(y); if (g && g.lebt) delete_fluid_audio_driver(g.treiber); dinge.delete(y); }
export function new_fluid_audio_driver(s, y) { const g = dinge.get(y); if (!g || !knoten || g.motor || g.schrift) return 0; for (const d of dinge.values()) if (d instanceof Geraet && d !== g && d.lebt) return 0; g.lebt = true; knoten.connect(ctx.destination); const v = g.vorher; g.vorher = []; sende(g, -1, 9, 0, g.einst.laut, 0, 0); for (const e of v) tu(g, ...e); spuele(g); return g.treiber = neu({ art: 'treiber', y }); }
export function delete_fluid_audio_driver(d) { const t = dinge.get(d); if (!t) return; const g = dinge.get(t.y); dinge.delete(d); if (g && g.lebt) { fluid_synth_all_sounds_off(t.y, -1); spuele(g); g.lebt = false; knoten.disconnect(); } }
function sende(g, zeit, art, k, a, b, c) { g.stapel.push(zeit, art, k, a, b, c); if (art === 1 || art === 2 || g.stapel.length > 600) spuele(g); else if (!g.gleich) { g.gleich = true; queueMicrotask(() => { g.gleich = false; spuele(g); }); } }
function spuele(g) { if (g.stapel.length) { const f = Float64Array.from(g.stapel); g.stapel.length = 0; knoten.port.postMessage(f, [f.buffer]); } }
function tu(g, art, k, a = 0, b = 0, c = 0) { if (g.lebt) { sende(g, plan, art, k, a, b, c); if (art === 6) lader.postMessage(['waehle', k, a, b, c]); } else if (g.motor) g.motor.tu(art, k, a, b, c); else if (g.schrift) g.schrift.push(g.zeit, art, k, a, b, c); else g.vorher.push([art, k, a, b, c]); return 0; }
const G = y => { const g = dinge.get(y); return g instanceof Geraet ? g : null; };
// Klänge liegen im Verzeichnis oder wurden mit klang_datei hineingegeben. Die Kennung gilt für alle Motoren
const kennungen = new Map(), namen = new Map();
export function klang_datei(name, bytes) { const b = bytes.slice ? bytes.slice() : new Uint8Array(bytes); dateien.set(name, b); const id = kennungen.get(name); if (id) { namen.get(id).presets = null; if (knoten) knoten.port.postMessage(['datei', id, b]); } return b.length; }
export function klang_datei_weg(name) { dateien.delete(name); const id = kennungen.get(name); if (id) { kennungen.delete(name); namen.delete(id); if (knoten) knoten.port.postMessage(['weg', id]); } }
export function fluid_synth_sfload(y, name, reset) {
  const b = dateien.get(name), n = kurz(name); if (!b && !verzeichnis[n]) return -1; const s = b ? name : n; let id = kennungen.get(s); if (id) return id; id = kennungen.size ? Math.max(...kennungen.values()) + 1 : 1; kennungen.set(s, id); namen.set(id, { name: s, presets: null }); if (b) { if (knoten) knoten.port.postMessage(['datei', id, b.slice()]); } else if (lader) lader.postMessage(['bank', id, n]); return id;
}
function hatPreset(id, bank, prog) { const n = namen.get(id); if (!n) return false; if (!n.presets) { if (dateien.has(n.name)) { const b = Bank.ausDatei(dateien.get(n.name)); n.presets = new Set(b ? [...b.presets.keys()].map(k => (k >> 8) + '/' + (k & 255)) : []); } else n.presets = new Set(verzeichnis[n.name].presets.map(p => p[0] + '/' + p[1])); } return n.presets.has(bank + '/' + prog); }
export function fluid_synth_program_select(y, k, sf, bank, prog) { const g = G(y); if (!g || !hatPreset(sf, bank, prog)) return -1; g.kan.set(k, [sf, bank, prog]); return tu(g, 6, k, sf, bank, prog); }
export function fluid_synth_get_program(y, k) { const g = G(y); return g && g.kan.get(k) || [0, 0, 0]; }
export function fluid_synth_pin_preset(y, sf, bank, prog) { if (!hatPreset(sf, bank, prog)) return -1; if (lader && !dateien.has(namen.get(sf).name)) lader.postMessage(['fest', sf, bank, prog]); return 0; }
export function fluid_synth_noteon(y, k, t, v) { const g = G(y); if (!g || k < 0 || k >= g.einst.kanaele || t < 0 || t > 127 || v < 0 || v > 127) return -1; if (g.lebt && ctx.state !== 'running' && performance.now() - geste > 700) return 0; /* noch stumm: nichts anstauen */ return tu(g, v ? 1 : 2, k, t, v); }
export function fluid_synth_noteoff(y, k, t) { const g = G(y); return g ? tu(g, 2, k, t) : -1; }
export function fluid_synth_cc(y, k, c, v) { const g = G(y); if (!g || c < 0 || c > 127 || v < 0 || v > 127) return -1; g.cc.set(k * 128 + c, v); return tu(g, 3, k, c, v); }
export function fluid_synth_get_cc(y, k, c) { const g = G(y), v = g && g.cc.get(k * 128 + c); return v !== undefined ? v : c === 7 ? 100 : c === 10 ? 64 : c === 11 ? 127 : 0; }
export function fluid_synth_set_gen(y, k, n, v) { const g = G(y); return g ? tu(g, 4, k, n, v) : -1; }
export function fluid_synth_pitch_bend(y, k, v) { const g = G(y); return g && v >= 0 && v <= 16383 ? tu(g, 5, k, v) : -1; }
export function fluid_synth_all_notes_off(y, k) { const g = G(y); return g ? tu(g, 7, k) : -1; }
export function fluid_synth_all_sounds_off(y, k) { const g = G(y); return g ? tu(g, 8, k) : -1; }
export function fluid_synth_set_gain(y, v) { const g = G(y); if (g) { g.einst.laut = v; tu(g, 9, 0, v); } }
export function fluid_synth_set_custom_filter(y, art, wie) { const g = G(y); return g && art === 2 ? tu(g, 10, 0, 1) : -1; } // nur der Hochpass, mehr braucht das Programm nicht
export function fluid_synth_get_active_voice_count(y) { const g = G(y); return !g ? 0 : g.motor ? g.motor.stimmen.length : zahlen.stimmen; }
export function fluid_synth_get_cpu_load() { return 0; } export function fluid_set_log_function() { return 0; } // der Tonfaden misst seine Last nicht

// ---------- Rechnen ohne Lautsprecher ----------
// Holt alles, was die Kanäle dieses Motors gerade gewählt haben. Danach rechnet fluid_synth_write_float ohne Lücken
export async function klang_bereit(y) {
  const g = G(y); if (!g) return 0; if (g.lebt) { const l = await Promise.all([...g.kan.values()].map(([sf, b, p]) => dateien.has(namen.get(sf).name) ? 1 : new Promise(ja => { const k = sf + '|' + b + '|' + p, z = zustand.get(k) || { stand: 0, w: [] }; zustand.set(k, z); if (z.stand) ja(1); else z.w.push([1, ja]); }))); return l.every(x => x) ? 1 : 0; }
  eigen(g); if (g.schrift) return 1; const m = g.motor; g.lager = g.lager || new Lager({ basis: basis + 'daten/', probe: (n, i, d) => m.setzeProbe(kennungen.get(n), i, d) }); let gut = 1; await Promise.all([...g.kan.values()].map(async ([sf, b, p]) => { const n = namen.get(sf); if (!n || dateien.has(n.name)) return; try { const k = await g.lager.kopf(n.name); if (!m.baenke.has(sf)) m.setzeBank(sf, new Bank(k.pdta, k.laengen)); if (!await g.lager.preset(n.name, b, p)) gut = 0; } catch (e) { gut = 0; sage('klang', String(e.message || e)); } })); return gut;
}
function eigen(g) { if (g.motor || g.schrift || g.lebt) return; g.motor = new Synth({ ...g.einst, rate: 48000, hall: !g.hallAus }); for (const [n, id] of kennungen) if (dateien.has(n)) { const b = Bank.ausDatei(dateien.get(n)); if (b) g.motor.setzeBank(id, b); } const v = g.vorher; g.vorher = []; for (const e of v) g.motor.tu(...e); }
export function fluid_synth_write_float(y, n, l, lo, li, r, ro, ri) { const g = G(y); if (!g || g.lebt) return -1; if (g.schrift) { g.zeit += n; for (let i = 0; i < n; i++) l[lo + i * li] = r[ro + i * ri] = 0; return 0; } eigen(g); for (const [n2, id] of kennungen) if (dateien.has(n2) && !g.motor.baenke.has(id)) { const b = Bank.ausDatei(dateien.get(n2)); if (b) g.motor.setzeBank(id, b); } return g.motor.rechne(n, l, lo, li, r, ro, ri); }
// Dasselbe in den Speicher von .NET: klang_heap(() => runtime.localHeapViewF32()), Zeiger in Bytes, Schritte in Samples
export function klang_heap(f) { heap = f; } export function klang_write_float_zeiger(y, n, l, li, r, ri) { return fluid_synth_write_float(y, n, heap(), l >> 2, li, heap(), r >> 2, ri); }
let puffer = new Float32Array(0); // Für Span<byte> (MemoryView): hintereinander alle linken, dann alle rechten Samples
export function klang_write_float_ansicht(y, n, ansicht) { if (puffer.length < 2 * n) puffer = new Float32Array(2 * n); const e = fluid_synth_write_float(y, n, puffer, 0, 1, puffer, n, 1); ansicht.set(new Uint8Array(puffer.buffer, 0, 8 * n)); return e; }

// ---------- Export im Hintergrund ----------
// Ein Motor ohne Lautsprecher schreibt nur mit (die Uhr läuft mit fluid_synth_write_float), gerechnet wird danach im Worker
export function klang_mitschrift(y) { const g = G(y); if (!g || g.lebt || g.motor) return -1; g.schrift = []; g.zeit = 0; const v = g.vorher; g.vorher = []; for (const e of v) tu(g, ...e); return 0; }
export function klang_rechne(y, ausklang, begrenzer, alsWav, stand) {
  const g = G(y); if (!g || !g.schrift) return Promise.reject(new Error('keine Mitschrift')); const baenke = [...new Set([...g.schrift].filter((_, i, l) => i % 6 === 3 && l[i - 2] === 6))].map(id => [id, namen.get(id).name, dateien.get(namen.get(id).name) || null]), w = new Worker(basis + 'rechner.js', { type: 'module' });
  return new Promise((ja, nein) => { w.onmessage = e => { const [, art, x] = e.data; if (art === 'stand') { if (stand) stand(x); return; } w.terminate(); art === 'fertig' ? ja(x) : nein(new Error(x)); }; w.onerror = e => { w.terminate(); nein(new Error(e.message || 'Export-Worker')); }; w.postMessage([1, { baenke, einst: g.einst, plan: Float64Array.from(g.schrift), bis: g.zeit }, { ausklang: !!ausklang, begrenzer: !!begrenzer, wav: !!alsWav }, basis + 'daten/']); });
}

// ---------- Dateien auspacken (sndfile) ----------
let offen = null; // Ergebnis der letzten Datei, bis klang_entpackt_weg
export function klang_entpacke(bytes, sekunden) { try { offen = entpacke(bytes.slice ? bytes.slice() : bytes); if (sekunden > 0) { const n = Math.min(offen.n, sekunden * offen.rate); offen.daten = offen.daten.map(d => d.subarray(0, n)); offen.n = n; } return offen.n; } catch { offen = null; return 0; } }
export function klang_entpackt_rate() { return offen ? offen.rate : 0; } export function klang_entpackt_kanaele() { return offen ? Math.min(2, offen.kanaele) : 0; }
export function klang_entpackt_lies(kanal, ansicht) { const d = offen.daten[kanal]; ansicht.set(new Uint8Array(d.buffer, d.byteOffset, d.byteLength)); return d.length; } export function klang_entpackt_weg() { offen = null; }
// MP3, M4A und was der Browser sonst kennt (Media Foundation im Programm). Danach wie oben mit klang_entpackt_… abholen
export async function klang_entpacke_browser(bytes, sekunden) { try { const c = new OfflineAudioContext(1, 1, 44100), b = await c.decodeAudioData((bytes.slice ? bytes.slice() : new Uint8Array(bytes)).buffer), n = Math.min(b.length, Math.floor((sekunden || 1e9) * b.sampleRate)); offen = { rate: b.sampleRate, kanaele: b.numberOfChannels, n, daten: Array.from({ length: Math.min(2, b.numberOfChannels) }, (_, i) => b.getChannelData(i).slice(0, n)) }; return n; } catch { offen = null; return 0; } }
export async function klang_als_sf2(name, bank, prog) { const l = new Lager({ basis: basis + 'daten/' }); try { return await l.alsSf2(kurz(name), bank, prog); } catch { return null; } }

// ---------- Mikrofon (waveIn): 44,1 kHz, ein Kanal, Stücke zu 2205 Samples ----------
let mikro = null, mikrofone = [];
export async function mikro_geraete() { try { mikrofone = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'audioinput' && d.deviceId !== 'default' && d.deviceId !== 'communications'); } catch { mikrofone = []; } return mikrofone.map(d => d.label); } // Namen gibt es erst nach der Erlaubnis
// 0 = läuft, sonst wie das Programm unterscheidet: 1 kein Mikrofon, 2 nicht erlaubt, 4 belegt, 9 sonst
export async function mikro_los(nr, hoechstens) {
  mikro_schluss(); if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return 1; let strom; try { const g = mikrofone[nr]; strom = await navigator.mediaDevices.getUserMedia({ audio: { deviceId: g && g.deviceId ? { ideal: g.deviceId } : undefined, channelCount: 1, echoCancellation: false, noiseSuppression: false, autoGainControl: false } }); } catch (e) { return e.name === 'NotFoundError' || e.name === 'OverconstrainedError' ? 1 : e.name === 'NotAllowedError' || e.name === 'SecurityError' ? 2 : e.name === 'NotReadableError' ? 4 : 9; }
  try { let c; try { c = new (globalThis.AudioContext || globalThis.webkitAudioContext)({ sampleRate: 44100 }); c.createMediaStreamSource(strom); } catch { if (c) c.close(); c = new (globalThis.AudioContext || globalThis.webkitAudioContext)(); } /* Firefox verlangt dieselbe Rate wie das Mikrofon */ await c.audioWorklet.addModule(basis + 'mikro.js'); const q = c.createMediaStreamSource(strom), k = new AudioWorkletNode(c, 'onno-mikro', { numberOfOutputs: 0, channelCount: 1, channelCountMode: 'explicit' }), m = mikro = { strom, c, k, stuecke: [], n: 0, pegel: 0, voll: false, hoechstens: (hoechstens || 15) * 44100 }; k.port.onmessage = e => { if (m.voll) return; const d = e.data; m.stuecke.push(d); m.n += d.length; let p = 0; for (const x of d) { const a = Math.abs(x); if (a > p) p = a; } m.pegel = p; if (m.n >= m.hoechstens) m.voll = true; }; strom.getAudioTracks()[0].onended = () => m.voll = true; q.connect(k); await c.resume(); return 0; } catch { for (const t of strom.getTracks()) t.stop(); return 9; }
}
export function mikro_pegel() { return mikro ? mikro.pegel : 0; } export function mikro_sekunden() { return mikro ? Math.min(mikro.n, mikro.hoechstens) / 44100 : 0; } export function mikro_voll() { return mikro && mikro.voll ? 1 : 0; }
function mikro_schluss() { if (!mikro) return; for (const t of mikro.strom.getTracks()) t.stop(); mikro.c.close(); mikro = null; }
// Hört auf und legt die Aufnahme zum Abholen hin (klang_entpackt_…). Liefert die Zahl der Samples
export function mikro_stopp() { if (!mikro) { offen = null; return 0; } const n = Math.min(mikro.n, mikro.hoechstens), d = new Float32Array(n); let p = 0; for (const s of mikro.stuecke) { if (p >= n) break; d.set(p + s.length > n ? s.subarray(0, n - p) : s, p); p += s.length; } offen = { rate: 44100, kanaele: 1, n, daten: [d] }; mikro_schluss(); return n; }
