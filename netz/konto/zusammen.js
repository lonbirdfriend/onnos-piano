// Zwei Spielstände werden einer. Dieselben Regeln stehen in quelltext/Konto.cs (Klasse Zusammen), geprüft mit denselben Fällen (pruefung/faelle.json)
//
// Ein Paket: { format: 1, geaendert: ms, stand: { „song:…“: 3, … }, profil: { name, farbe, hut } | null, dateien: { „Eigene Studio-Songs/x.song“: Text }, ausgelassen: [Pfade, die zu groß waren] }
// Dazu epoche (zählt „von vorn“ mit) und kette (Marken der letzten Sicherungen: So erkennt ein Gerät seine eigene Sicherung wieder, wenn die Antwort unterwegs verloren ging, und zählt nichts doppelt)
//
// Immer drei Fassungen: basis (was beide zuletzt gemeinsam hatten), hier und dort.
//   0. Hat eine Seite „von vorn“ angefangen (höhere epoche), gilt sie ganz. Der alte Stand liegt auf dem Server noch 90 Tage unter den früheren Fassungen.
//   1. Nur eine Seite hat etwas geändert: Ihre Änderung gilt.
//   2. Beide haben es geändert:
//        Kluntjes, Kredit, Übezeit    beide Änderungen werden zusammengezählt: 100 gehabt, hier 30 verdient, dort 20 ausgegeben = 110. Nie unter 0
//        Sterne, Lektionen, Rekorde, Gekauftes, Gezeigtes, Tage    das Höhere gilt. Fortschritt (FORTSCHRITT) auch dann, wenn nur eine Seite ihn geändert hat: Weniger wird er nur „von vorn“
//        Einstellungen, was Onno anhat, wo ein Möbel steht         die zuletzt geänderte Seite gilt, zusammengehörige Werte immer im Ganzen
//   3. Fehlt ein Eintrag auf einer Seite, zählt das nie als Löschen: Das Programm löscht keine Einträge, weniger heißt älter oder beschädigt. „Von vorn“ geht deshalb nur ausdrücklich.
//   4. Keine gemeinsame Basis (Erstes Anmelden mit zwei fertigen Ständen): Enthält der eine allen Fortschritt des anderen, ist er der spätere und sein Geld gilt. Sonst sind es zwei
//      verschiedene, dann werden die Kluntjes zusammengezählt. Lieber einmal zu viel als still etwas verloren.
//   5. Dateien: Beide haben denselben Song verschieden geändert, dann bleiben beide, der ältere bekommt eine Zahl an den Namen. „Zuletzt.song“ und „Zuletzt.set“ sind nur das gerade Offene, da gilt das neuere.
//      „sets: 1“ heißt, die Fassung kennt „Eigene Sets“. Ältere lassen sie beim Sichern weg, dann heißt „fehlt“ nicht „gelöscht“.

export const LEER = () => ({ format: 1, epoche: 0, geaendert: 0, stand: {}, profil: null, dateien: {}, ausgelassen: [], kette: [], sets: 1 });
const MAX = 2147483647, SUMME = ['muenzen', 'muenzen:alle', 'kredit'], SUMMEN = ['zeit:'];
const HOCH = ['anfang', 'anfang:pos', 'willkommen', 'onno:da', 'rechtsklick', 'startgeld', 'postgeld', 'studio', 'zimmer', 'gesagt', 'kiste'], HOCHS = ['song:', 'lektion:', 'tr:', 'rekord:', 'best:', 'tag:', 'hutda:', 'geheim:', 'tour:', 'hab:', 'herz:', 'gesagt:', 'zuletzt:'];
const FORTSCHRITT = ['song:', 'lektion:', 'tr:', 'rekord:', 'best:', 'tag:', 'hab:', 'hutda:'];
// Bleibt auf dem Gerät: Einstellungen des Rechners (Profile.Gemeinsam) und die Uhr der Spielekiste
const GERAET = ['suche:aus', 'gesucht', 'grafik', 'grafiktag', 'spartitel'], GERAETE = ['geraet:', 'spielzeit:'];
const faengt = (k, l) => l.some(x => k.startsWith(x));
export const nurGeraet = k => GERAET.includes(k) || faengt(k, GERAETE);
const art = k => SUMME.includes(k) || faengt(k, SUMMEN) ? 's' : HOCH.includes(k) || faengt(k, HOCHS) ? 'h' : 'l';
// Was zusammengehört: alles, was Onno an einer Stelle trägt, und alles zu einem Möbel
const gruppe = k => { let m = /^(an:[^:]+):/.exec(k); if (m) return m[1]; m = /^(?:moebel|ort|ebene|gross|regung):(.+)$/.exec(k); return m ? 'ding:' + m[1] : k; };

// ---------- stand.txt ----------
export function liesStand(text) { const w = {}; for (const z of String(text).replace(/^\uFEFF/, '').split(/[\r\n]+/)) { const i = z.lastIndexOf('='); if (i < 1 || !/^\s*[+-]?\d{1,10}\s*$/.test(z.slice(i + 1))) continue; const v = parseInt(z.slice(i + 1), 10); if (Math.abs(v) <= MAX) w[z.slice(0, i)] = v; } return w; }
export const schreibStand = w => Object.entries(w).map(([k, v]) => k + '=' + v + '\r\n').join('');

const eigen = Object.hasOwn;
export function pruefePaket(p) {
  if (!p || typeof p !== 'object' || p.format !== 1 || !p.stand || typeof p.stand !== 'object') throw new Error('unlesbar'); const r = LEER(); r.sets = p.sets === 1 ? 1 : 0; r.epoche = Number.isInteger(p.epoche) && p.epoche > 0 ? p.epoche : 0; r.kette = (Array.isArray(p.kette) ? p.kette : []).filter(x => typeof x === 'string' && x.length < 40).slice(-12); r.geaendert = Number.isFinite(p.geaendert) ? p.geaendert : 0;
  for (const [k, v] of Object.entries(p.stand)) if (Number.isInteger(v) && Math.abs(v) <= MAX && k && !/[\r\n]/.test(k)) r.stand[k] = v;
  if (p.profil && typeof p.profil === 'object') r.profil = { name: String(p.profil.name ?? '').slice(0, 16), farbe: p.profil.farbe | 0, hut: String(p.profil.hut ?? '').slice(0, 40) };
  for (const [k, v] of Object.entries(p.dateien || {})) if (guterPfad(k) && typeof v === 'string') r.dateien[k] = v;
  r.ausgelassen = (Array.isArray(p.ausgelassen) ? p.ausgelassen : []).filter(guterPfad); return r; }
// Ein Paket kommt aus dem Netz: Es darf nur in diese drei Ordner schreiben und nur diese Sorten
export const guterPfad = p => typeof p === 'string' && p.length < 160 && /^Eigene (Studio-Songs\/[^/\\:*?"<>|\u0000-\u001f]+\.song|Loops\/[^/\\:*?"<>|\u0000-\u001f]+\.loop|Sets\/[^/\\:*?"<>|\u0000-\u001f]+\.set)$/.test(p) && !/\/[. ]|[. ]\.(song|loop|set)$/.test(p);

function spaeter(a, b) { // a enthält allen Fortschritt von b
  let gemeinsam = 0; for (const [k, v] of Object.entries(b)) { if (v <= 0 || !faengt(k, FORTSCHRITT)) continue; if ((a[k] ?? 0) < v) return false; gemeinsam++; } return gemeinsam > 0 || !(b.muenzen > 0); }

const istSet = k => k.endsWith('.set');
export function fuehreZusammen(basis, hier, dort) {
  const kette = [...new Set([...dort.kette, ...hier.kette])].slice(-12); if (hier.epoche !== dort.epoche) { const h = hier.epoche > dort.epoche, g = structuredClone(h ? hier : dort); if (!g.sets) for (const [k, v] of Object.entries((h ? dort : hier).dateien)) if (istSet(k)) g.dateien[k] = v; return { ...g, kette, sets: 1 }; } if (basis && basis.epoche !== hier.epoche) basis = null;
  const b = basis?.stand ?? {}, a = hier.stand, c = dort.stand, hierNeuer = hier.geaendert >= dort.geaendert, r = LEER(), hat = eigen; r.geaendert = Math.max(hier.geaendert, dort.geaendert);
  const einer = basis ? 0 : spaeter(a, c) ? 1 : spaeter(c, a) ? 2 : 0; // ohne Basis: 1 hier ist der spätere, 2 dort, 0 zwei verschiedene
  // Kluntjes nimmt nur ein neues Konto mit. Hat das Konto schon welche, gelten seine, und nur Songs und Fortschritt kommen dazu. Mit Basis (dasselbe Konto hat hier weitergespielt) zählt beides
  const geldDort = !basis && SUMME.some(k => hat(c, k));
  const alle = new Set([...Object.keys(b), ...Object.keys(c), ...Object.keys(a)]), gruppen = new Map();
  for (const k of alle) {
    if (geldDort && SUMME.includes(k)) { if (hat(c, k)) r.stand[k] = c[k]; continue; }
    const vb = b[k] ?? 0, va = hat(a, k) ? a[k] : vb, vc = hat(c, k) ? c[k] : vb, g = art(k); if (g === 'l') { const n = gruppe(k); if (!gruppen.has(n)) gruppen.set(n, []); gruppen.get(n).push([k, vb, va, vc]); continue; }
    const v = g === 's' ? einer === 1 ? va : einer === 2 ? vc : va + vc - vb : !faengt(k, FORTSCHRITT) && basis && va === vb ? vc : !faengt(k, FORTSCHRITT) && basis && vc === vb ? va : Math.max(va, vc);
    r.stand[k] = Math.min(MAX, g === 's' ? Math.max(0, v) : v);
  }
  for (const l of gruppen.values()) { const ha = l.some(x => x[2] !== x[1]), hc = l.some(x => x[3] !== x[1]), nimm = ha && hc || !basis ? (l.every(([k]) => !hat(a, k)) ? 3 : l.every(([k]) => !hat(c, k)) ? 2 : hierNeuer ? 2 : 3) : ha ? 2 : 3; for (const x of l) r.stand[x[0]] = x[nimm]; }
  const pb = JSON.stringify(basis?.profil ?? null), pa = JSON.stringify(hier.profil ?? null), pc = JSON.stringify(dort.profil ?? null);
  r.profil = pa === pc || pc === pb || !dort.profil ? hier.profil : pa === pb || !hier.profil ? dort.profil : hierNeuer ? hier.profil : dort.profil;

  const db = basis?.dateien ?? {}, da = hier.dateien, dc = dort.dateien, weg = (p, seite, k) => !hat(seite, k) && !p.ausgelassen.includes(k) && (!!p.sets || !istSet(k)), ohne = new Set();
  for (const k of new Set([...Object.keys(dc), ...Object.keys(da)])) {
    const x = da[k], y = dc[k], z = db[k]; let v;
    if (x === y) v = x; else if (x === undefined) v = z !== undefined && y === z && weg(hier, da, k) ? undefined : y; else if (y === undefined) v = z !== undefined && x === z && weg(dort, dc, k) ? undefined : x;
    else if (x === z) v = y; else if (y === z) v = x;
    else { v = hierNeuer ? x : y; const alt = hierNeuer ? y : x; if (!/\/Zuletzt\.(song|set)$/.test(k)) { const p = k.lastIndexOf('.'); let n = 2, name; do name = `${k.slice(0, p)} ${n++}${k.slice(p)}`; while ((hat(da, name) || hat(dc, name) || hat(r.dateien, name)) && (r.dateien[name] ?? da[name] ?? dc[name]) !== alt); r.dateien[name] = alt; } }
    if (v !== undefined) r.dateien[k] = v; }
  for (const p of [hier, dort]) for (const k of p.ausgelassen) if (!hat(r.dateien, k)) ohne.add(k); r.ausgelassen = [...ohne].sort(); r.epoche = hier.epoche; r.kette = kette;
  return r;
}
// Unabhängig von der Reihenfolge, für „hat sich etwas geändert?“
export const abdruck = p => JSON.stringify([p.epoche, Object.entries(p.stand).sort(ord), p.profil, Object.entries(p.dateien).sort(ord), [...p.ausgelassen].sort()]);
const ord = (x, y) => x[0] < y[0] ? -1 : x[0] > y[0] ? 1 : 0;
export const gleich = (a, b) => !!a && !!b && abdruck(a) === abdruck(b);
