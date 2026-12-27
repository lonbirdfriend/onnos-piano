// Merkt sich im Browser (IndexedDB), was du machst: Spielstand, Songs, Loops, eigene Klänge. Ein Eintrag je Datei: { b: Inhalt, zeit: ms }
const NAME = 'onno-dateien', FACH = 'dateien';
export class Gedaechtnis {
  #db; #offen = new Map(); #laeuft = null; #geht = true; #hoerer = [];
  async auf() { try { this.#db = await new Promise((ja, nein) => { const a = indexedDB.open(NAME, 1); a.onupgradeneeded = () => a.result.createObjectStore(FACH); a.onsuccess = () => ja(a.result); a.onerror = () => nein(a.error); a.onblocked = () => nein(new Error('belegt')); }); this.#db.onversionchange = () => this.#db.close(); } catch (e) { console.warn('Kein Gedächtnis: ' + e); this.#geht = false; } return this.#geht; }
  get geht() { return this.#geht; }
  // Alle Einträge als Map: Pfad -> { b, zeit }. Was sich nicht schreiben ließ (Speicher voll, gesperrt), gilt trotzdem. Sonst sähe es für den Abgleich so aus, als hätte es jemand gelöscht
  async alle() { const m = await this.#da(); for (const [k, v] of this.#offen) v ? m.set(k, v) : m.delete(k); return m; }
  #da() { const m = new Map(); if (!this.#geht) return Promise.resolve(m); return new Promise((ja, nein) => { const a = this.#db.transaction(FACH).objectStore(FACH).openCursor(); a.onsuccess = () => { const c = a.result; if (!c) return ja(m); m.set(c.key, c.value); c.continue(); }; a.onerror = () => nein(a.error); }); }
  beiAenderung(f) { this.#hoerer.push(f); }
  merke(name, b, zeit = Date.now()) { this.#offen.set(name, { b, zeit }); this.#los(name, false); } vergiss(name) { this.#offen.set(name, null); this.#los(name, true); }
  #los(name, weg) { for (const f of this.#hoerer) f(name, weg); queueMicrotask(() => this.fertig()); /* alles, was in einem Zug kommt, in einem Zug schreiben. Beim Schließen der Seite gibt es keinen zweiten */ }
  // Alles, was gerade ansteht, in einem Zug. Kommt inzwischen etwas dazu, gleich noch einmal
  fertig() { return this.#laeuft ||= (async () => { while (this.#offen.size && this.#geht) { const l = this.#offen; this.#offen = new Map(); try { await new Promise((ja, nein) => { const t = this.#db.transaction(FACH, 'readwrite', { durability: 'relaxed' }), s = t.objectStore(FACH); for (const [k, v] of l) v ? s.put(v, k) : s.delete(k); t.commit?.(); t.oncomplete = ja; t.onerror = t.onabort = () => nein(t.error); }); } catch (e) { for (const [k, v] of l) if (!this.#offen.has(k)) this.#offen.set(k, v); if (this.voll) this.voll(e); break; } } })().finally(() => this.#laeuft = null); }
}
