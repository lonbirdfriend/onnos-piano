// Prüft verschicken.js und songdatei.js ohne Browser und ohne Server: Abschalten, Schlüssel, lange und böse Songs. node pruefe-teilen.mjs
import fs from 'fs'; import path from 'path';
let gut = 0, schlecht = 0; const ok = (was, x, mehr = '') => { x ? gut++ : schlecht++; if (!x) console.log('FEHLT  ' + was, mehr); };
let lager = {}; globalThis.localStorage = { getItem: k => lager[k] ?? null, setItem: (k, v) => { lager[k] = String(v); } };
const { schalteAb, deineLinks, schluessel } = await import('../verschicken.js'), { pruefeSong } = await import('../songdatei.js'), { alleTexte } = await import('../texte.js'), { TEIL } = await import('../teiltexte.js');
ok('Beide Sprachen haben dieselben Sätze', JSON.stringify(Object.keys(TEIL.de).sort()) === JSON.stringify(Object.keys(TEIL.en).sort()) && JSON.stringify(Object.keys(TEIL.de.f).sort()) === JSON.stringify(Object.keys(TEIL.en.f).sort()));

// ---------- Abschalten ----------
const KEY = 'a'.repeat(32), L = { id: 'bcdfghjk22', titel: 'X', wann: 1 }, t = Object.assign(s => s, { fehler: e => 'f:' + e.wort });
const fall = async ({ angemeldet = false, konto = false, ab = null, hol = null }) => { lager = { 'onno-links': JSON.stringify({ schluessel: KEY, links: [{ ...L, konto }] }) }; const rufe = [], wirf = w => { if (w) throw { wort: w }; }; const r = await schalteAb({ t, angemeldet, ruf: async (n, a) => { rufe.push(n); wirf(ab); return null; }, holeSong: async () => { rufe.push('hol'); wirf(hol); return { id: L.id }; } }, { ...L, konto }); return [r, deineLinks().length, rufe.join()].join('|'); };
const soll = async (was, a, b) => { const x = await fall(a); ok(was, x === b, x); };
await soll('Geht', {}, '|0|song_abschalten'); await soll('Schon weg', { ab: 'nicht_da', hol: 'nicht_da' }, '|0|song_abschalten,hol');
await soll('Gehört einem Konto, Anmeldung abgelaufen: bleibt in der Liste', { ab: 'nicht_da' }, 'v_konto|1|song_abschalten,hol'); await soll('Ein anderes Konto ist angemeldet: bleibt in der Liste', { angemeldet: true, konto: true, ab: 'nicht_da' }, 'v_anderes|1|song_abschalten,hol'); await soll('Abgemeldet: fragt gar nicht erst', { konto: true }, 'v_konto|1|');
await soll('Netz weg beim Abschalten', { ab: 'netz' }, 'f:netz|1|song_abschalten'); await soll('Netz weg beim Nachsehen', { ab: 'nicht_da', hol: 'netz' }, 'f:netz|1|song_abschalten,hol');
// ---------- Schlüssel ----------
const wort = f => { try { f(); return ''; } catch (e) { return e.wort || String(e); } }; lager = {}; const a = schluessel(); ok('Schlüssel gewürfelt und gemerkt', /^[\w-]{32}$/.test(a) && schluessel() === a);
const heil = globalThis.localStorage; lager = {}; globalThis.localStorage = { getItem: () => null, setItem: () => { throw new Error('voll'); } }; ok('Speicher voll: kein Schlüssel, also kein Link', wort(schluessel) === 'platte'); globalThis.localStorage = { getItem: () => null, setItem: () => { } }; ok('Speicher vergisst alles: genauso', wort(schluessel) === 'platte'); globalThis.localStorage = { getItem: () => { throw new Error('zu'); }, setItem: () => { throw new Error('zu'); } }; ok('Speicher gesperrt: genauso', wort(schluessel) === 'platte'); globalThis.localStorage = heil;
// ---------- Songs ----------
const O = path.join(import.meta.dirname, '../../../inhalt/daten/studio/beispiele'), alle = fs.readdirSync(O).filter(x => x.endsWith('.song')).map(f => fs.readFileSync(path.join(O, f), 'utf8')); ok('Alle Beispiele', alle.length === 24 && alle.every(x => pruefeSong(x).gut));
const s = alle[2].replace(/\r/g, ''), nr = s.match(/^muster\|/gm).length, lang = n => s.replace(/^harmonie\|.*$/m, 'harmonie|' + '0'.repeat(n)) + `muster|e9|melodie|0|700|Klavier|Lang\nn|690|4|60|100\nblock|1|${nr}|0|768|0\nfein|effekt=dumpf;0;768;0.9;0;0:1,1:0\n`;
ok('192 Takte', pruefeSong(lang(192)).gut); ok('65 Takte gibt es nicht', pruefeSong(lang(65)).wort === 'unlesbar'); ok('Viel zu viele Töne', pruefeSong(s + 'muster|e9|melodie|0|0.25|Klavier|B\n' + 'n|0|0.1|60|100\n'.repeat(20) + `block|0|${nr}|0|768|0\n`).wort === 'zu_gross');
console.log(`${gut} gut, ${schlecht} schlecht`); process.exit(schlecht ? 1 : 0);
