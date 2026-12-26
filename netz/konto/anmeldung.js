// Anmelden, angemeldet bleiben, abmelden. Immer freiwillig
//
// PKCE: Der Browser behält ein Geheimnis (Beweis) und schickt nur dessen Abdruck (Probe) mit. Mit dem Code allein, der über die Adresszeile zurückkommt, kann niemand etwas anfangen.
// Dazu ein Zufallswert (zustand), der beim Zurückkommen stimmen muss: So lässt sich niemandem eine fremde Anmeldung unterschieben.
import { KontoFehler } from './anbieter.js';
import { nacheinander } from './lager.js';

const AUSWEIS = 'onno-ausweis', OFFEN = 'onno-anmeldung';
export const zufall = n => b64(crypto.getRandomValues(new Uint8Array(n)));
const b64 = b => btoa(String.fromCharCode(...b)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
export const probeZu = async beweis => b64(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(beweis))));

// Nur Wege auf der eigenen Seite. „//boese.de“, „/\boese.de“ und „https:…“ fallen durch
// In der iOS-App heißt die Herkunft onno://app. Für solche Adressen ist „origin“ laut Standard „null“, darum Protokoll und Rechner einzeln
const herkunft = () => location.host ? location.protocol + '//' + location.host : location.origin;
export function innererWeg(w, ursprung = herkunft()) { try { if (typeof w !== 'string' || !w.startsWith('/')) return '/'; const u = new URL(w, ursprung), o = new URL(ursprung); return u.protocol === o.protocol && u.host === o.host ? u.pathname + u.search + u.hash : '/'; } catch { return '/'; } }

const speicher = () => { try { const s = globalThis.localStorage; s.setItem('onno-x', '1'); s.removeItem('onno-x'); return s; } catch { const m = new Map(); return { getItem: k => m.get(k) ?? null, setItem: (k, v) => m.set(k, v), removeItem: k => m.delete(k) }; } };

export class Anmeldung {
  // fenster: (adresse) => Rückkehradresse oder null. Nur in der App: Google und Apple gehen dort im Browserfenster des Systems auf, die Seite bleibt stehen
  constructor(anbieter, { rueckweg = '/konto/zurueck', ablage = speicher(), fenster = null } = {}) {
    this.anbieter = anbieter; this.rueckweg = rueckweg; this.fenster = fenster; this.ablage = ablage; this.hoerer = new Set(); this.vorher = async () => { };
    // Meldet sich ein anderer Reiter an oder ab, gilt das hier auch
    globalThis.addEventListener?.('storage', e => { if (e.key === AUSWEIS) this.#sag(); });
  }
  #lies(k) { try { return JSON.parse(this.ablage.getItem(k)); } catch { return null; } }
  #merke(k, v) { if (v) this.ablage.setItem(k, JSON.stringify(v)); else this.ablage.removeItem(k); }
  #sag() { const a = this.wer; for (const h of this.hoerer) try { h(a); } catch (e) { console.error(e); } }
  horche(h) { this.hoerer.add(h); return () => this.hoerer.delete(h); }
  get wer() { const a = this.#lies(AUSWEIS); return a?.konto ? { konto: a.konto, mail: a.mail } : null; }
  get an() { return !!this.wer; }

  async #beginne(weiter) {
    const beweis = zufall(48), zustand = zufall(18), z = new URL(this.rueckweg, herkunft()); z.searchParams.set('zustand', zustand);
    this.#merke(OFFEN, { beweis, zustand, weiter: innererWeg(weiter), seit: Date.now() }); return { zurueck: z.href, probe: await probeZu(beweis) };
  }
  // Verlässt die Seite. „vorher“ darf den Spielstand noch sichern
  async mit(weg, weiter = location.pathname + location.search) { const { zurueck, probe } = await this.#beginne(weiter), ziel = this.anbieter.verweis(weg, zurueck, probe); await this.vorher(); if (!this.fenster) { location.assign(ziel); return; }
    const a = await this.fenster(ziel); if (!a) { this.#merke(OFFEN, null); throw new KontoFehler('abgebrochen'); } await this.rueckkehr(a); }
  async mailSenden(mail, weiter = location.pathname + location.search) {
    mail = (mail || '').trim(); if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(mail) || mail.length > 200) throw new KontoFehler('mail_falsch');
    const { zurueck, probe } = await this.#beginne(weiter); await this.anbieter.mailSenden(mail, zurueck, probe); return mail; }
  async mailPruefen(mail, code) { code = (code || '').replace(/\D/g, ''); if (code.length < 6 || code.length > 10) throw new KontoFehler('code_falsch'); await this.#da(await this.anbieter.mailPruefen(mail, code)); this.#merke(OFFEN, null); }

  // Auf der Rückkehrseite aufrufen. Liefert den Weg, auf den es weitergeht. Der Code verschwindet als Erstes aus Adresszeile und Verlauf
  async rueckkehr(adresse = location.href) {
    if (this.fenster && !adresse.startsWith(this.rueckweg)) throw new KontoFehler('anmelden_ging_nicht');
    const u = new URL(adresse), p = u.searchParams, o = this.#lies(OFFEN); if (!this.fenster) globalThis.history?.replaceState?.(null, '', u.pathname); this.#merke(OFFEN, null);
    if (p.get('error') || p.get('error_code')) throw new KontoFehler(p.get('error_code') === 'otp_expired' ? 'link_alt' : p.get('error') === 'access_denied' ? 'abgebrochen' : 'anmelden_ging_nicht');
    const code = p.get('code'); if (!code) throw new KontoFehler('anmelden_ging_nicht');
    if (!o) throw new KontoFehler('link_anderer_browser'); if (Date.now() - o.seit > 3600e3) throw new KontoFehler('link_alt');
    if (p.get('zustand') !== o.zustand) throw new KontoFehler('anmelden_ging_nicht');
    await this.#da(await this.anbieter.einloesen(code, o.beweis)); return innererWeg(o.weiter);
  }
  async #da(a) { this.#merke(AUSWEIS, a); this.#sag(); }

  // Ein gültiger Ausweis, wenn nötig frisch geholt. Zwei Reiter dürfen nicht zugleich erneuern, sonst gilt der zweite als gestohlen
  async ausweis(neu = false) {
    const a = this.#lies(AUSWEIS); if (!a) return null; if (!neu && a.bis - Date.now() / 1000 > 60) return a;
    return nacheinander('ausweis', async () => {
      const b = this.#lies(AUSWEIS); if (!b) return null; if (b.zugang !== a.zugang && b.bis - Date.now() / 1000 > 60) return b;
      try { const f = await this.anbieter.erneuern(b), da = this.#lies(AUSWEIS); if (da?.konto !== b.konto) return da; /* inzwischen abgemeldet */ f.konto ||= b.konto; f.mail ||= b.mail; this.#merke(AUSWEIS, f); return f; }
      catch (e) { if (e.wort === 'abgelaufen') { this.#merke(AUSWEIS, null); this.#sag(); } throw e; } });
  }
  // pflicht: nur mit Konto. Sonst geht es ohne Anmeldung weiter, falls gerade keine da ist
  async ruf(name, angaben, { pflicht = true, ...mehr } = {}) {
    let a = null; try { a = await this.ausweis(); } catch (e) { if (pflicht || e.wort === 'netz') throw e; } if (!a && pflicht) throw new KontoFehler('anmelden');
    try { return await this.anbieter.ruf(name, angaben, a, mehr); } catch (e) { if (e.wort !== 'anmelden' || !a) throw e; a = await this.ausweis(true); return this.anbieter.ruf(name, angaben, a, mehr); } }
  async abmelden() { const a = this.#lies(AUSWEIS); this.#merke(AUSWEIS, null); this.#sag(); if (a) try { await this.anbieter.abmelden(a); } catch { /* ohne Netz läuft der Ausweis von selbst ab */ } }

  // ---------- Für das Windows-Programm: Es bringt seine eigene Probe mit und bekommt den Code auf 127.0.0.1 zurück. Diese Seite sieht den Ausweis nie ----------
  static windowsAnfrage(adresse = location.href) {
    const p = new URL(adresse).searchParams, port = p.get('port') || '', probe = p.get('probe') || '', zustand = p.get('zustand') || '';
    if (!/^[1-9]\d{3,4}$/.test(port) || +port < 1024 || +port > 65535 || !/^[\w-]{43}$/.test(probe) || !/^[\w-]{16,64}$/.test(zustand)) return null;
    return { probe, zurueck: `http://127.0.0.1:${+port}/fertig?zustand=${zustand}` }; }
  windowsVerweis(weg, anfrage) { return this.anbieter.verweis(weg, anfrage.zurueck, anfrage.probe); }
}
