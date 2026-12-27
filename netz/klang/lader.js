// Worker: holt Klänge und reicht sie am Hauptfaden vorbei direkt in den Tonfaden (tor). Der Hauptfaden sagt nur, was gebraucht wird.
import { Lager, kurz } from './lager.js';
let lager, tor; const nummern = new Map(), namen = new Map(), gewaehlt = new Map(), fest = new Set(); // Nummer ist die Kennung aus fluid_synth_sfload
const melde = (...m) => postMessage(m), schluessel = (n, b, p) => n + '|' + b + '|' + p;
// Der Kopf muss in den Tonfaden, sonst bleibt jeder Kanal mit diesem Klang stumm. Ging es schief, versucht es der nächste Aufruf noch einmal
const drueben = new Map(); function bank(nr) { let v = drueben.get(nr); if (v) return v; const zu = tor; v = lager.kopf(namen.get(nr)).then(b => { zu.postMessage(['bank', nr, b.pdta, b.laengen]); }); drueben.set(nr, v); v.catch(() => { if (drueben.get(nr) === v) drueben.delete(nr); }); return v; }
async function lade(nr, b, p, stufe) { const n = namen.get(nr), l = lager; if (!n) return; try { await bank(nr); await l.preset(n, b, p, stufe, true); melde('spielbar', nr, b, p); await l.preset(n, b, p, stufe); melde('ganz', nr, b, p); } catch (e) { if (l !== lager) return; melde('fehler', n, String(e.message || e)); const k = schluessel(n, b, p); setTimeout(() => { if (l === lager && (fest.has(k) || [...gewaehlt.values()].includes(k))) lade(nr, b, p, stufe); }, 5000); } } // ohne Netz so lange weiter versuchen, wie ihn jemand braucht
let ticker = 0;
onmessage = async e => {
  const m = e.data; switch (m[0]) {
    case 'takt': clearInterval(ticker); ticker = m[1] ? setInterval(() => melde('takt'), m[1]) : 0; break; // Im Hintergrund bremst der Browser die Uhren der Seite, die eines Workers nicht
    case 'nochmal': { const g = new Map([...gewaehlt.values(), ...fest].map(k => [k, k.split('|')])); drueben.clear(); for (const nr of namen.keys()) bank(nr).catch(() => { }); for (const [n, b, p] of g.values()) lade(nummern.get(n), +b, +p, 1); break; } // neuer Tonfaden (nach „start“): alles noch einmal hinüber
    case 'start': tor = m[2]; lager = new Lager({ basis: m[1], grenze: m[3], probe: (n, i, d) => { const nr = nummern.get(n); if (nr === undefined) return; if (d) tor.postMessage(['probe', nr, i, d], [d.buffer]); else tor.postMessage(['probe', nr, i, null]); }, meldung: t => melde('meldung', t) }); lager.behalten = (n, b) => { const s = new Set(); for (const k of [...gewaehlt.values(), ...fest]) { const [x, bank, prog] = k.split('|'); if (x === n) for (const i of b.presets[bank + '/' + prog] || []) s.add(i); } return s; }; break;
    case 'bank': { const n = kurz(m[2]); nummern.set(n, m[1]); namen.set(m[1], n); bank(m[1]).catch(x => melde('fehler', n, String(x.message || x))); break; }
    case 'waehle': { const [, k, nr, b, p] = m, n = namen.get(nr); if (n) { gewaehlt.set(k, schluessel(n, b, p)); lade(nr, b, p, 1); } else gewaehlt.delete(k); break; }
    case 'fest': { const n = namen.get(m[1]); if (n) { fest.add(schluessel(n, m[2], m[3])); lade(m[1], m[2], m[3], 4); } break; }
    case 'gesehen': melde('gesehen', performance.getEntriesByType('resource').map(x => x.name)); break; // für den Offline-Vorrat (spielen/onno.js)
    case 'dringend': { const n = namen.get(m[1]); if (n) lager.dringend(n, m[2]); break; }
  }
};
