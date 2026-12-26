// Künstler ausblenden: Ihre Songs stehen dann nicht mehr auf dem Board, und sie erfahren nichts davon.
// Ohne Anmeldung liegt die Liste nur auf diesem Gerät, mit Anmeldung am Konto (supabase/migrationen/0007). Kennt der Server das noch nicht, bleibt es beim Gerät.
// Ein Eintrag: { id: Song, über den es ging, name: [a, b, nr], nr: Kennung am Konto oder nichts }
const ORT = 'onno-ausgeblendet', gleich = (a, b) => Array.isArray(a) && Array.isArray(b) && a.length === 3 && a.every((x, i) => x === b[i]);
const lies = ablage => { try { const l = JSON.parse(ablage.getItem(ORT)); return Array.isArray(l) ? l.filter(x => x && Array.isArray(x.name) && x.name.length === 3) : []; } catch { return []; } };

export class Ausblenden {
  constructor(ruf, { anmeldung = null, ablage = globalThis.localStorage } = {}) { this.ruf = ruf; this.anmeldung = anmeldung; this.ablage = ablage; this.eintraege = lies(ablage); this.laeuft = null;
    anmeldung?.horche(a => { this.laeuft = null; if (!a) this.#setze(this.eintraege.filter(x => !x.nr)); }); } // was am Konto hängt, geht beim Abmelden mit
  #setze(l) { this.eintraege = l.slice(-500); try { this.ablage.setItem(ORT, JSON.stringify(this.eintraege)); } catch { } }
  hat(song) { return this.eintraege.some(x => gleich(x.name, song.name)); }
  // Holt die Liste vom Konto und bringt hin, was vorher nur hier lag. Einmal je Anmeldung
  gleiche() { if (!this.anmeldung?.an) return Promise.resolve(); return this.laeuft ||= (async () => {
    try { let l = await this.ruf('konto_ausgeblendet', {}); for (const x of this.eintraege.filter(x => !x.nr && x.id && !l.some(y => gleich(y.name, x.name)))) try { l = await this.ruf('konto_ausblenden', { p_id: x.id }); } catch (e) { if (e.wort !== 'nicht_da' && e.wort !== 'eigener') throw e; }
      this.#setze([...l.map(x => ({ name: x.name, nr: x.nr })), ...this.eintraege.filter(x => !x.nr && !l.some(y => gleich(y.name, x.name)))]); } catch { this.laeuft = null; /* kein Netz oder ein älterer Server: Es gilt, was hier liegt */ } })(); }
  async aus(song) { if (this.hat(song)) return; this.#setze([...this.eintraege, { id: song.id, name: song.name }]); if (this.anmeldung?.an) { this.laeuft = null; await this.gleiche(); } }
  async zeig(e) { if (e.nr) await this.ruf('konto_wieder_zeigen', { p_nr: e.nr }); this.#setze(this.eintraege.filter(x => !gleich(x.name, e.name))); }
}
