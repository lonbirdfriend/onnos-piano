// Ein Song zum Anhören, ohne das Programm zu zeigen: Es läuft unsichtbar mit und spielt nur vor. Gebraucht auf /song/<id> (konto/empfang.js). Geholt wird es erst, wenn jemand auf Abspielen tippt. Danach liegt es bereit, „Im Studio weiterbauen“ geht dann schnell
// Kein Spielstand, kein Sperren anderer Reiter: Was das Programm sich merken oder zeigen will, fällt hier unter den Tisch
import { Klangbruecke } from './klangbruecke.js';
const ORT = '/spielen/', Ton = window.AudioContext || window.webkitAudioContext; let kern = null, K = null, ctx = null, start = null, jetzt = null, fort = () => { };
export const geht = () => typeof WebAssembly === 'object' && typeof DecompressionStream === 'function' && !!window.AudioWorkletNode && !!Ton;
export const klingt = () => !!K?.laeuft();
// In der Berührung rufen: Der Ausgang entsteht sofort und läuft schon, während das Programm noch lädt. klang/motor.js bekommt ihn dann, statt selbst einen anzulegen
export function wecke() {
  try { if (navigator.audioSession) navigator.audioSession.type = 'playback'; } catch { } if (K) { K.wecke(); return; } if (ctx) { ctx.resume().catch(() => 0); return; }
  try { ctx = new Ton({ sampleRate: 48000, latencyHint: 'interactive' }); } catch { try { ctx = new Ton(); } catch { return; } } ctx.resume().catch(() => 0); const q = ctx.createBufferSource(); q.buffer = ctx.createBuffer(1, 1, ctx.sampleRate); q.connect(ctx.destination); q.start(); }
async function mitMeinemTon(tu) { if (!ctx) return tu(); const name = window.AudioContext ? 'AudioContext' : 'webkitAudioContext'; window[name] = function () { window[name] = Ton; return ctx; }; try { return await tu(); } finally { window[name] = Ton; } }

async function lade(adresse, zeig) { const r = await fetch(adresse); if (!r.ok) throw new Error(adresse + ' ' + r.status); const n = +r.headers.get('content-length') || 0, q = r.body.getReader(), l = []; let da = 0; for (;;) { const { done, value } = await q.read(); if (done) break; l.push(value); da += value.length; if (n) zeig(Math.min(1, da / n)); } zeig(1); return new Blob(l); }
async function inhalt(zeig) { const b = await lade(ORT + 'inhalt.gz', zeig), a = new Uint8Array(await b.slice(0, 1).arrayBuffer()); return new Uint8Array(await (a[0] === 31 ? new Response(b.stream().pipeThrough(new DecompressionStream('gzip'))) : b).arrayBuffer()); }
const fern = w => ORT + 'fern/' + w.split('/').map(encodeURIComponent).join('/'), vorrat = new Map();
const bestelle = l => { for (const w of l) if (w && !vorrat.has(w)) { vorrat.set(w, null); fetch(fern(w)).then(r => r.ok ? r.arrayBuffer() : null).then(b => b ? vorrat.set(w, new Uint8Array(b)) : vorrat.delete(w), () => vorrat.delete(w)); } };
function sofort(w) { const da = vorrat.get(w); if (da) return da; try { const r = new XMLHttpRequest(); r.open('GET', fern(w), false); r.overrideMimeType('text/plain; charset=x-user-defined'); r.send(); if (r.status === 200) return Uint8Array.from(r.responseText, c => c.charCodeAt(0) & 255); } catch { } return null; }

async function starte(sprache) {
  const teil = [0, 0], zeig = i => x => { teil[i] = Math.max(teil[i], x); fort((teil[0] * 3 + teil[1] * 7) / 10 * .92); }, inhaltDa = inhalt(zeig(0)); inhaltDa.catch(() => 0);
  const { dotnet } = await import(ORT + '_framework/dotnet.js'), laufzeit = await dotnet.withModuleConfig({ onDownloadResourceProgress: (a, b) => b && zeig(1)(a / b) }).create(); let liegt = null; const lege = b => { liegt = b; return b ? b.byteLength : 0; }, bytes = f => new Uint8Array(f.buffer, f.byteOffset, f.byteLength);
  const nichts = () => { }, sag = (was, wert) => { if (was === 'fehler') console.error(wert); else if (was === 'bestelle') bestelle(wert.split('\n')); else if (was === 'gehoert') { const s = +wert, j = jetzt; if (!j) return; if (s < 0) { jetzt = null; j.ende(); } else j.stand(s); } };
  laufzeit.setModuleImports('onno', { bild: nichts, form: nichts, rezept: nichts, weg: nichts, bildDaten: nichts, malAuf: nichts, gib: (was, name, v) => { if (was === 'klang') K.datei(name, v.slice()); }, lies: (nr, x, y, b, h, aus) => aus.set(new Uint8Array(b * h * 4)), sag, frag: () => '',
    klangTu: (...a) => K.tu(...a), klang: (...a) => +K.frag(...a) || 0, hole: w => lege(sofort(w)), entpacke: v => { const o = K.entpacke(v.slice()); return lege(o && bytes(o)); }, nimm: v => { v.set(liegt); liegt = null; }, schreib: (y, n) => { const f = new Float32Array(2 * n); K.M.fluid_synth_write_float(y, n, f, 0, 1, f, n, 1); return lege(bytes(f)); } });
  const alles = await inhaltDa; K = await mitMeinemTon(() => Klangbruecke('/klang/', (...a) => kern?.Sag(a.join('\0')), nichts)); fort(.94);
  const ex = (await laufzeit.getAssemblyExports(laufzeit.getConfig().mainAssemblyName)).Klavier.Seite; await laufzeit.runMain(); await ex.Inhalt(alles, '/onno'); await ex.Umgebung('KLAVIER_SPRACHE', sprache); kern = globalThis.kern = ex; await ex.Groesse(1000, 600, 1); await ex.Los(); await ex.Schaut(false); fort(.98);
  const tritt = async () => { let s = .05; try { s = await ex.Schritt(); } catch (e) { console.error(e); } setTimeout(tritt, Math.max(8, Math.min(50, s * 1000))); }, zwischen = async () => { let an = false; try { an = await ex.Zwischen(); } catch { } setTimeout(zwischen, an ? 4 : 60); }; tritt(); zwischen(); }

// a: { sprache, fort(0 bis 1), gilt(): will das noch jemand hören, stand(sekunden), ende() }
export async function spiele(datei, a) { fort = a.fort; await (start = start || starte(a.sprache).catch(e => { start = null; throw e; })); if (!a.gilt()) return; K.wecke(); jetzt = a; kern.Sag('hoeren\0' + datei); }
export function halt() { jetzt = null; kern?.Sag('stille'); }
