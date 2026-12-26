// Zwischen den Dateien des Programms (Gedaechtnis) und den Spielständen des Kontos (konto/spielstand.js). Das Programm selbst weiß davon nichts: Es findet beim Start fertige Dateien vor
//
// Fächer: Der erste Spielstand ist „haupt“. Jeder weitere liegt im Ordner „Eigenes/<Programm>/Spielstände/2026-12-26 18.22.10“ und heißt im Konto „s-2026-12-26-18-22-10“, unter Windows genauso
import { fuehreZusammen, liesStand, schreibStand, LEER, guterPfad, gleich } from '../konto/zusammen.js';
const T = new TextEncoder(), U = new TextDecoder(), HOECHSTENS = 6;
export const fachZu = kennung => kennung ? 's-' + kennung.toLowerCase().replace(/[^a-z0-9]/g, '-') : 'haupt';
export const kennungZu = fach => { const m = /^s-(\d{4}-\d\d-\d\d)-(\d\d)-(\d\d)-(\d\d)(?:-(\d+))?$/.exec(fach); return m ? `${m[1]} ${m[2]}.${m[3]}.${m[4]}` + (m[5] ? ' ' + m[5] : '') : null; };
const lies = (d, f) => { const x = d.get(f) || d.get(f + '.bak'); return x ? U.decode(x.b) : null; };
const zeilen = t => Object.fromEntries((t || '').replace(/^\uFEFF/, '').split(/\r?\n/).map(z => { const i = z.indexOf('='); return i > 0 ? [z.slice(0, i), z.slice(i + 1)] : null; }).filter(Boolean));

export class Abgleich {
  // wurzel: Ordner mit stand.txt vom ersten Spielstand, sammel: Ordner mit den weiteren
  constructor({ gedaechtnis, staende, wurzel }) { Object.assign(this, { g: gedaechtnis, staende, wurzel, sammel: wurzel + '/Spielstände/', sitzungen: new Map(), uhr: 0 }); }
  // Zum ersten Spielstand gehören die Ordner neben dem Programm, zu jedem weiteren die in seinem eigenen
  ort(k) { return k ? { stand: this.sammel + k + '/', eigen: this.sammel + k + '/' } : { stand: this.wurzel + '/', eigen: '' }; }
  kennungen(d) { const l = new Set(); for (const f of d.keys()) if (f.startsWith(this.sammel)) l.add(f.slice(this.sammel.length).split('/')[0]); return ['', ...[...l].sort()]; }
  paket(d, k, vorher) {
    const o = this.ort(k), p = LEER(); p.epoche = vorher?.epoche || 0; p.stand = liesStand(lies(d, o.stand + 'stand.txt') || ''); const z = zeilen(lies(d, o.stand + 'profil.txt')); if (z.name || z.hut || z.farbe) p.profil = { name: z.name || '', farbe: +z.farbe || 0, hut: z.hut || '' };
    for (const [f, x] of d) if (f.startsWith(o.eigen)) { const r = f.slice(o.eigen.length); if (guterPfad(r)) p.dateien[r] = U.decode(x.b); } return p; }
  leer(p) { return !Object.keys(p.stand).length && !Object.keys(p.dateien).length; }
  lege(d, k, p) {
    const o = this.ort(k), schreib = (f, t) => { const b = T.encode(t), alt = d.get(f); if (alt && alt.b.length === b.length && alt.b.every((x, i) => x === b[i])) return; const x = { b, zeit: Date.now() }; d.set(f, x); this.g.merke(f, b, x.zeit); }, weg = f => { if (d.delete(f)) this.g.vergiss(f); };
    schreib(o.stand + 'stand.txt', schreibStand(p.stand)); for (const e of ['.bak', '.neu']) weg(o.stand + 'stand.txt' + e); if (p.profil && (k || p.profil.name || p.profil.hut)) schreib(o.stand + 'profil.txt', `name=${p.profil.name}\r\nfarbe=${p.profil.farbe}\r\nhut=${p.profil.hut}\r\n`); else if (k) schreib(o.stand + 'profil.txt', 'name=\r\nfarbe=0\r\nhut=\r\n');
    for (const [r, t] of Object.entries(p.dateien)) schreib(o.eigen + r, t); for (const f of [...d.keys()]) if (f.startsWith(o.eigen)) { const r = f.slice(o.eigen.length); if (guterPfad(r) && !(r in p.dateien) && !p.ausgelassen.includes(r)) weg(f); } }
  // Vor dem Start: Dateien und Konto zusammenbringen. d ist die Map aus dem Gedächtnis und wird dabei geändert
  async vorher(d) {
    const l = new Map(this.kennungen(d).map(k => [fachZu(k), k])); try { for (const x of await this.staende.liste()) if (!l.has(x.fach) && l.size < HOECHSTENS) { const k = kennungZu(x.fach); if (k) l.set(x.fach, k); } } catch (e) { console.warn('Liste: ' + e); }
    for (const [fach, k] of l) await this.#eins(d, fach, k); }
  async #eins(d, fach, k) {
    const s = await this.staende.lade(fach), c = s.paket, g = await this.#gesehen(fach), p = this.paket(d, k, g); let z;
    if (this.leer(p)) z = c; else if (g && gleich(ohneZeit(p), ohneZeit(g))) z = this.leer(c) && !c.epoche ? p : c; else { p.geaendert = Date.now(); z = this.leer(c) && !c.epoche ? p : fuehreZusammen(g, p, c); }
    if (this.leer(z) && !c.epoche) { this.sitzungen.set(fach, { s, k }); return; } this.lege(d, k, z); await s.speichere(z); this.sitzungen.set(fach, { s, k }); await this.#sieh(fach, this.paket(d, k, z)); }
  // Was Programm und Konto zuletzt gemeinsam hatten
  #ortG(fach) { return 'gesehen|' + this.staende.wer + '|' + fach; } #gesehen(fach) { return this.staende.lager.hole(this.#ortG(fach)); } #sieh(fach, p) { return this.staende.lager.setze(this.#ortG(fach), p); }
  // Während des Spielens: Ein paar Sekunden nach der letzten Änderung geht der neue Stand ans Konto
  anstoss(f) { if (!/(^|\/)(stand|profil)\.txt$|\.(song|loop)$/.test(f)) return; clearTimeout(this.uhr); this.uhr = setTimeout(() => this.jetzt(), 4000); }
  jetzt() { clearTimeout(this.uhr); this.uhr = 0; return this.laeuft = (this.laeuft || Promise.resolve()).then(async () => { await this.g.fertig(); const d = await this.g.alle(), da = this.kennungen(d);
    for (const k of da) { const fach = fachZu(k); let x = this.sitzungen.get(fach); if (!x) this.sitzungen.set(fach, x = { s: await this.staende.lade(fach), k }); const g = await this.#gesehen(fach), p = this.paket(d, k, g); if (this.leer(p) || g && gleich(ohneZeit(p), ohneZeit(g))) continue; await x.s.speichere(p); await this.#sieh(fach, p); }
    for (const [fach, x] of [...this.sitzungen]) if (x.k && !da.includes(x.k)) { this.sitzungen.delete(fach); x.s.zu(); await this.staende.loesche(fach); } }).catch(e => console.warn('Abgleich: ' + (e.stack || e))); }
}
const ohneZeit = p => ({ ...p, geaendert: 0, kette: [], ausgelassen: [] });
