// Worker: holt Klänge und reicht sie am Hauptfaden vorbei direkt in den Tonfaden (tor). Der Hauptfaden sagt nur, was gebraucht wird.
import { Lager, kurz } from './lager.js';
let lager, tor; const nummern = new Map(), namen = new Map(), gewaehlt = new Map(), fest = new Set(); // Nummer ist die Kennung aus fluid_synth_sfload
const melde = (...m) => postMessage(m), schluessel = (n, b, p) => n + '|' + b + '|' + p;
async function lade(nr, b, p, stufe) { const n = namen.get(nr); if (!n) return; try { await lager.preset(n, b, p, stufe, true); melde('spielbar', nr, b, p); await lager.preset(n, b, p, stufe); melde('ganz', nr, b, p); } catch (e) { melde('fehler', n, String(e.message || e)); } }
onmessage = async e => {
  const m = e.data; switch (m[0]) {
    case 'start': tor = m[2]; lager = new Lager({ basis: m[1], grenze: m[3], probe: (n, i, d) => { const nr = nummern.get(n); if (nr === undefined) return; if (d) tor.postMessage(['probe', nr, i, d], [d.buffer]); else tor.postMessage(['probe', nr, i, null]); }, meldung: t => melde('meldung', t) }); lager.behalten = (n, b) => { const s = new Set(); for (const k of [...gewaehlt.values(), ...fest]) { const [x, bank, prog] = k.split('|'); if (x === n) for (const i of b.presets[bank + '/' + prog] || []) s.add(i); } return s; }; break;
    case 'bank': { const n = kurz(m[2]); nummern.set(n, m[1]); namen.set(m[1], n); try { const b = await lager.kopf(n); tor.postMessage(['bank', m[1], b.pdta, b.laengen]); } catch (x) { melde('fehler', n, String(x.message || x)); } break; }
    case 'waehle': { const [, k, nr, b, p] = m, n = namen.get(nr); if (n) { gewaehlt.set(k, schluessel(n, b, p)); lade(nr, b, p, 1); } else gewaehlt.delete(k); break; }
    case 'fest': { const n = namen.get(m[1]); if (n) { fest.add(schluessel(n, m[2], m[3])); lade(m[1], m[2], m[3], 4); } break; }
    case 'dringend': { const n = namen.get(m[1]); if (n) lager.dringend(n, m[2]); break; }
  }
};
