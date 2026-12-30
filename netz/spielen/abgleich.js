// Zwischen den Dateien des Programms (Gedaechtnis) und den Spielständen des Kontos (konto/spielstand.js). Das Programm selbst weiß davon nichts: Es findet beim Start fertige Dateien vor
//
// Fächer: Der erste Spielstand ist „haupt“. Jeder weitere liegt im Ordner „Eigenes/<Programm>/Spielstände/2026-12-26 18.22.10“ und heißt im Konto „s-2026-12-26-18-22-10“, unter Windows genauso
import { fuehreZusammen, liesStand, schreibStand, LEER, guterPfad, gleich } from '../konto/zusammen.js';
import { ohneGast, passend } from '../konto/spielstand.js';
const T = new TextEncoder(), U = new TextDecoder(), HOECHSTENS = 6;
export const fachZu = kennung => kennung ? 's-' + kennung.toLowerCase().replace(/[^a-z0-9]/g, '-') : 'haupt';
export const kennungZu = fach => { const m = /^s-(\d{4}-\d\d-\d\d)-(\d\d)-(\d\d)-(\d\d)(?:-(\d+))?$/.exec(fach); return m ? `${m[1]} ${m[2]}.${m[3]}.${m[4]}` + (m[5] ? ' ' + m[5] : '') : null; };
const lies = (d, f) => { const x = d.get(f) || d.get(f + '.bak'); return x ? U.decode(x.b) : null; };
const zeilen = t => Object.fromEntries((t || '').replace(/^\uFEFF/, '').split(/\r?\n/).map(z => { const i = z.indexOf('='); return i > 0 ? [z.slice(0, i), z.slice(i + 1)] : null; }).filter(Boolean));

export class Abgleich {
  // wurzel: Ordner mit stand.txt vom ersten Spielstand, sammel: Ordner mit den weiteren
  constructor({ gedaechtnis, staende, wurzel }) { Object.assign(this, { g: gedaechtnis, staende, wurzel, sammel: wurzel + '/Spielstände/', sitzungen: new Map(), geloescht: new Set(), uhr: 0 }); }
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
    this.fuer = null; await this.staende.angekommen; const wer = this.staende.wer; await this.#gehoert(d); const l = new Map(this.kennungen(d).map(k => [fachZu(k), k])); try { for (const x of await Promise.race([this.staende.liste(), new Promise((_, nein) => setTimeout(() => nein(new Error('zu langsam')), 5000))])) if (!l.has(x.fach) && l.size < HOECHSTENS) { const k = kennungZu(x.fach); if (k) l.set(x.fach, k); } } catch (e) { console.warn('Liste: ' + e); }
    const seit = Date.now(); for (const [fach, k] of l) await this.#eins(d, fach, k, Math.max(0, 6000 - (Date.now() - seit))); if (wer !== 'gast') await this.staende.lager.setze('besitzer', wer); this.fuer = wer; }
  // Wem gehören die Dateien auf diesem Gerät? Meldet sich jemand anderes an, bekommt er sie nicht in sein Konto und sieht sie auch nicht. Vorher kommt zum Besitzer, was er noch nicht hat.
  // Was nie in die Cloud geht (Aufnahmen, eigene Bausteine, zu große Songs), liegt so lange unter „ablage“ und ist wieder da, wenn er sich hier anmeldet
  async #gehoert(d) {
    const L = this.staende.lager, wer = this.staende.wer, leere = await L.hole('leeren'), da = await L.hole('besitzer');
    if (da && (leere && (!leere.wer || leere.wer === da) || wer !== 'gast' && da !== wer)) {
      const seins = new Map(await L.hole('ablage|' + da) || []), weg = [], l = this.kennungen(d); for (const k of l) {
        const fach = fachZu(k), p = this.paket(d, k), o = this.ort(k); let gross = []; try { gross = passend(p).ausgelassen; } catch { gross = Object.keys(p.dateien); }
        if (!this.leer(p)) { const g = await this.#gesehen(fach, da) || null, gast = await L.hole('gaststand|' + fach); await this.staende.legeZu(da, fach, ...(gast ? ohneGast(g || gast, p, gast).reverse() : [p, g])); await this.#sieh(fach, p); } // bricht es gleich danach ab, zählt beim nächsten Mal nichts doppelt
        for (const [f, x] of d) if (k ? f.startsWith(o.stand) : !f.startsWith(this.sammel) && /^Eigene[s ]/.test(f)) { const r = f.slice(o.eigen.length); weg.push(f); if (!/^(stand\.txt(\.bak|\.neu)?|profil\.txt)$/.test(f.slice(o.stand.length)) && (!guterPfad(r) || gross.includes(r))) seins.set(f, x); } }
      if (seins.size) await L.setze('ablage|' + da, [...seins]); for (const f of weg) { d.delete(f); this.g.vergiss(f); } await this.g.fertig(); for (const k of l) { await L.weg('gesehen|' + fachZu(k)); await L.weg('gaststand|' + fachZu(k)); } await L.weg('besitzer'); }
    if (leere) await L.weg('leeren');
    const meins = await L.hole('ablage|' + wer); if (!meins) return; const selbe = (a, b) => a.length === b.length && a.every((x, i) => x === b[i]);
    for (const [f, x] of meins) { let n = f; const p = f.lastIndexOf('.'); for (let i = 2; d.has(n) && !selbe(d.get(n).b, x.b); i++) n = f.slice(0, p) + ' ' + i + f.slice(p); if (!d.has(n)) { d.set(n, x); this.g.merke(n, x.b, x.zeit); } } await this.g.fertig(); await L.weg('ablage|' + wer); }
  async #eins(d, fach, k, warte) {
    const s = await this.staende.lade(fach, { warte }), c = s.paket, g = await this.#gesehen(fach), p = this.paket(d, k, g), L = this.staende.lager, gast = this.staende.wer !== 'gast' && await L.hole('gaststand|' + fach); let z;
    if (this.leer(p)) z = c; else if (g && gleich(ohneZeit(p), ohneZeit(g))) z = this.leer(c) && !c.epoche ? p : c; else { p.geaendert = Date.now(); z = this.leer(c) && !c.epoche ? p : gast ? fuehreZusammen(...ohneGast(g || gast, { ...p, epoche: c.epoche }, gast), c) : fuehreZusammen(g, p, c); }
    if (this.leer(z) && !c.epoche) { this.sitzungen.set(fach, { s, k }); return; } this.lege(d, k, z); await s.speichere(z); this.sitzungen.set(fach, { s, k }); await this.#sieh(fach, this.paket(d, k, z)); if (gast) await L.weg('gaststand|' + fach); }
  // Was die Dateien und der Spielstand daneben zuletzt gemeinsam hatten. Absichtlich nicht je Konto: Beim An- und Abmelden wandert der Stand mit, und mit einer älteren Grundlage zählten Kluntjes doppelt
  async #gesehen(fach, wer = this.staende.wer) { const L = this.staende.lager; return await L.hole('gesehen|' + fach) || await L.hole('gesehen|' + wer + '|' + fach); /* so hieß es bis Dezember 2026 */ } #sieh(fach, p) { return this.staende.lager.setze('gesehen|' + fach, p); }
  // Während des Spielens: Ein paar Sekunden nach der letzten Änderung geht der neue Stand ans Konto
  anstoss(f, weg) { if (f.startsWith(this.sammel) && f.endsWith('/stand.txt')) { const k = f.slice(this.sammel.length).split('/')[0]; weg ? this.geloescht.add(k) : this.geloescht.delete(k); } if (!/(^|\/)(stand|profil)\.txt$|\.(song|loop)$/.test(f)) return; clearTimeout(this.uhr); this.uhr = setTimeout(() => this.jetzt(), 4000); }
  // Die Dateien gehören dem, für den „vorher“ sie zurechtgelegt hat. Wechselt unterwegs das Konto, ist Schluss, der Rest kommt nach dem Neuladen dazu. Ging „vorher“ schief, wird gar nichts abgeglichen
  zu() { this.fuer = null; clearTimeout(this.uhr); }
  jetzt() { clearTimeout(this.uhr); this.uhr = 0; const fremd = () => !this.fuer || this.staende.wer !== this.fuer; return this.laeuft = (this.laeuft || Promise.resolve()).then(async () => { if (fremd()) return; await this.g.fertig(); const d = await this.g.alle(), da = this.kennungen(d);
    for (const k of da) { if (fremd()) return; const fach = fachZu(k); let x = this.sitzungen.get(fach); if (!x) this.sitzungen.set(fach, x = { s: await this.staende.lade(fach), k }); const g = await this.#gesehen(fach); if (g && x.s.epoche > g.epoche) { g.epoche = x.s.epoche; await this.#sieh(fach, g); } const p = this.paket(d, k, g); if (this.leer(p) || g && gleich(ohneZeit(p), ohneZeit(g))) continue; if (fremd()) return; await x.s.speichere(p); await this.#sieh(fach, p); }
    // Im Konto löschen nur, was du im Programm gelöscht hast. Dass eine Datei fehlt, reicht dafür nicht
    for (const [fach, x] of [...this.sitzungen]) if (x.k && !da.includes(x.k) && this.geloescht.has(x.k)) { if (fremd()) return; this.geloescht.delete(x.k); this.sitzungen.delete(fach); x.s.zu(); await this.staende.loesche(fach); } }).catch(e => console.warn('Abgleich: ' + (e.stack || e))); }
}
const ohneZeit = p => ({ ...p, geaendert: 0, kette: [], ausgelassen: [] });
