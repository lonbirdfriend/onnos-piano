// Ablage im Browser: IndexedDB, und wenn es die nicht gibt (manche Privatfenster), nur für diese Sitzung im Speicher
export class Lager {
  constructor(name = 'onno-konto') { this.name = name; this.rest = new Map(); this.db = null; this.fest = true; }
  #auf() {
    return this.db ||= new Promise(gut => { try { const a = indexedDB.open(this.name, 1); a.onupgradeneeded = () => a.result.createObjectStore('dinge'); a.onsuccess = () => { a.result.onversionchange = () => { a.result.close(); this.db = null; }; gut(a.result); }; a.onerror = a.onblocked = () => gut(null); } catch { gut(null); } }).then(d => { this.fest = !!d; return d; });
  }
  async #tu(art, f) { const d = await this.#auf(); if (!d) return undefined; return new Promise((gut, schlecht) => { const t = d.transaction('dinge', art, art === 'readwrite' ? { durability: 'strict' } : undefined), r = f(t.objectStore('dinge')); t.oncomplete = () => gut(r?.result); t.onabort = t.onerror = () => schlecht(t.error); }); }
  async hole(k) { const v = await this.#tu('readonly', s => s.get(k)); return this.fest ? v : structuredClone(this.rest.get(k)); }
  async setze(k, v) { await this.#auf(); if (this.fest) await this.#tu('readwrite', s => s.put(v, k)); else this.rest.set(k, structuredClone(v)); }
  async weg(k) { await this.#auf(); if (this.fest) await this.#tu('readwrite', s => s.delete(k)); else this.rest.delete(k); }
  async alle(vorn) { await this.#auf(); const l = this.fest ? await this.#tu('readonly', s => s.getAllKeys()) : [...this.rest.keys()]; return l.filter(k => k.startsWith(vorn)); }
}
// Immer nur einer zugleich, auch über mehrere Reiter hinweg
const schlange = new Map();
export function nacheinander(name, f) {
  if (globalThis.navigator?.locks) return navigator.locks.request('onno-' + name, f);
  const n = (schlange.get(name) || Promise.resolve()).then(f, f); schlange.set(name, n.catch(() => { })); return n;
}
