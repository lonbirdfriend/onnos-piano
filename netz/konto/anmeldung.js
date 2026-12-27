// Anmelden, angemeldet bleiben, abmelden. Immer freiwillig
//
// PKCE: Der Browser behält ein Geheimnis (Beweis) und schickt nur dessen Abdruck (Probe) mit. Mit dem Code allein, der über die Adresszeile zurückkommt, kann niemand etwas anfangen.
// Dazu ein Zufallswert (zustand), der beim Zurückkommen stimmen muss: So lässt sich niemandem eine fremde Anmeldung unterschieben.
import { KontoFehler } from './anbieter.js';
import { nacheinander } from './lager.js';
import { pruefePasswort } from './passwort.js';

const AUSWEIS = 'onno-ausweis', OFFEN = 'onno-anmeldung', FRIST = 1800e3; // so lange gilt ein Code, wie „Email OTP Expiration“ in Supabase
export const zufall = n => b64(crypto.getRandomValues(new Uint8Array(n)));
const b64 = b => btoa(String.fromCharCode(...b)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
export const probeZu = async beweis => b64(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(beweis))));

// Nur Wege auf der eigenen Seite. „//boese.de“, „/\boese.de“ und „https:…“ fallen durch
// In der iOS-App heißt die Herkunft onno://app. Für solche Adressen ist „origin“ laut Standard „null“, darum Protokoll und Rechner einzeln
const herkunft = () => location.host ? location.protocol + '//' + location.host : location.origin;
export function innererWeg(w, ursprung = herkunft()) { try { if (typeof w !== 'string' || !w.startsWith('/')) return '/'; const u = new URL(w, ursprung), o = new URL(ursprung); return u.protocol === o.protocol && u.host === o.host ? u.pathname + u.search + u.hash : '/'; } catch { return '/'; } }

const speicher = () => { try { const s = globalThis.localStorage; s.setItem('onno-x', '1'); s.removeItem('onno-x'); return s; } catch { const m = new Map(); return { getItem: k => m.get(k) ?? null, setItem: (k, v) => m.set(k, v), removeItem: k => m.delete(k) }; } };

// Dieselbe Adresse, wie man sie eben tippt. -> bereinigt oder Fehler
export function guteMail(mail) { mail = (mail || '').trim(); if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(mail) || mail.length > 200) throw new KontoFehler('mail_falsch'); return mail; }
const dieselbe = (a, b) => !!a && !!b && a.toLowerCase() === b.toLowerCase();

export class Anmeldung {
  // fenster: (adresse) => Rückkehradresse oder null. Nur in der App: Google und Apple gehen dort im Browserfenster des Systems auf, die Seite bleibt stehen
  constructor(anbieter, { rueckweg = '/konto/zurueck', ablage = speicher(), fenster = null } = {}) {
    this.anbieter = anbieter; this.rueckweg = rueckweg; this.fenster = fenster; this.ablage = ablage; this.hoerer = new Set(); this.vorher = async () => { }; this.fragePasswort = null; this.haelt = null;
    // Meldet sich ein anderer Reiter an oder ab, gilt das hier auch
    globalThis.addEventListener?.('storage', e => { if (e.key === AUSWEIS) this.#sag(); });
  }
  #lies(k) { try { return JSON.parse(this.ablage.getItem(k)); } catch { return null; } }
  #merke(k, v) { if (v) this.ablage.setItem(k, JSON.stringify(v)); else this.ablage.removeItem(k); }
  #sag() { const a = this.wer; for (const h of this.hoerer) try { h(a); } catch (e) { console.error(e); } }
  horche(h) { this.hoerer.add(h); return () => this.hoerer.delete(h); }
  get wer() { const a = this.#lies(AUSWEIS); return a?.konto ? { konto: a.konto, mail: a.mail } : null; }
  get an() { return !!this.wer; }

  async #vorbereitet(weiter, mehr = {}) {
    const beweis = zufall(48), zustand = zufall(18), z = new URL(this.rueckweg, herkunft()); z.searchParams.set('zustand', zustand);
    return { offen: { beweis, zustand, weiter: innererWeg(weiter), seit: Date.now(), ...mehr }, zurueck: z.href, probe: await probeZu(beweis) };
  }
  // Verlässt die Seite. „vorher“ darf den Spielstand noch sichern
  async mit(weg, weiter = location.pathname + location.search) { const { offen, zurueck, probe } = await this.#vorbereitet(weiter), ziel = this.anbieter.verweis(weg, zurueck, probe); this.#merke(OFFEN, offen); await this.vorher(); if (!this.fenster) { location.assign(ziel); return; }
    const a = await this.fenster(ziel); if (!a) { this.#merke(OFFEN, null); throw new KontoFehler('abgebrochen'); } await this.rueckkehr(a); }

  // ---------- Post: art „mail“ (Code statt Passwort), „neu“ (Konto anlegen), „vergessen“ (neues Passwort) ----------
  // „neu“ schickt denselben Anmeldecode wie „mail“, das Passwort geht erst hinaus, wenn der Code gestimmt hat. Damit kann niemand ein Konto auf eine fremde Adresse mit eigenem Passwort vorbereiten,
  // und die Seite verhält sich gleich, ob es die Adresse schon gibt oder nicht. nochmal: Knopf „Noch einmal schicken“
  async schicke(art, mail, { weiter = location.pathname + location.search, nochmal = false } = {}) {
    mail = guteMail(mail); const { offen, zurueck, probe } = await this.#vorbereitet(weiter, { mail, art }), da = this.offenePost, schonDa = da?.art === art && dieselbe(da.mail, mail);
    try { await this.anbieter[art === 'vergessen' ? 'vergessen' : 'mailSenden'](mail, zurueck, probe); }
    // Zu schnell hintereinander: Die Mail von eben gilt noch, also weiter zum Code. Bei „vergessen“ bleibt es still, denn diese Bremse gibt es nur bei Adressen mit Konto
    catch (e) { if (!/^mail_(zu_oft|voll)$/.test(e.wort) || art !== 'vergessen' && (nochmal || !schonDa || e.wort !== 'mail_zu_oft')) throw e; if (schonDa) return mail; }
    this.#merke(OFFEN, offen); return mail; }
  mailSenden(mail, weiter) { return this.schicke('mail', mail, { weiter }); }
  // Worauf gerade gewartet wird. Am Handy räumt das System die Seite gern weg, während jemand in sein Postfach schaut
  get offenePost() { const o = this.#lies(OFFEN); return o?.mail && Date.now() - o.seit < FRIST ? { mail: o.mail, art: o.art, seit: o.seit } : null; }
  verwirf() { if (this.#lies(OFFEN)?.mail) this.#merke(OFFEN, null); this.lassLos(); }
  // -> Ausweis, der noch nicht gilt. Erst nimm oder setzePasswort meldet an
  async pruefe(art, mail, code) { code = (code || '').replace(/\D/g, ''); if (code.length < 6 || code.length > 10) throw new KontoFehler('code_falsch'); return this.anbieter[art === 'vergessen' ? 'vergessenPruefen' : 'mailPruefen'](mail, code); }
  async mailPruefen(mail, code) { await this.nimm(await this.pruefe('mail', mail, code)); }

  // ---------- Passwort ----------
  async mitPasswort(mail, passwort) { mail = guteMail(mail); if (!passwort) throw new KontoFehler('passwort_fehlt'); await this.nimm(await this.anbieter.mitPasswort(mail, passwort)); }
  // Setzt das Passwort und meldet mit diesem Ausweis an. -> „bleibt“, wenn der Anbieter erst das bisherige sehen will (in Supabase „Require current password“, soll aus sein).
  // Das trifft auch neue Konten, denn /otp legt sie mit einem Zufallspasswort an. Angemeldet ist man trotzdem, gespeichert ist das Passwort nicht
  async setzePasswort(a, passwort) {
    const w = pruefePasswort(passwort, a.mail); if (w) throw new KontoFehler(w); let wie = 'gesetzt';
    await this.#tausche(a, async () => { try { await this.anbieter.passwort(a, passwort); } catch (e) { if (e.wort === 'passwort_bisher') wie = 'bleibt'; else if (e.wort !== 'passwort_gleich') throw e; } }); return wie; }
  // Auf der Kontoseite: erst mit dem alten anmelden, dann ändern. So reicht ein offen liegen gelassenes Gerät nicht
  async aenderePasswort(bisher, neu) {
    const wer = this.wer; if (!wer) throw new KontoFehler('anmelden'); if (!bisher) throw new KontoFehler('passwort_fehlt'); const w = pruefePasswort(neu, wer.mail); if (w) throw new KontoFehler(w);
    const a = await this.anbieter.mitPasswort(wer.mail, bisher); if (a.konto !== wer.konto) throw new KontoFehler('abgelaufen');
    try { await this.#tausche(a, () => this.anbieter.passwort(a, neu, bisher)); } catch (e) { if (e.wort === 'netz') await this.nimm(a); /* vielleicht doch geändert, dann gilt nur noch dieser */ else this.anbieter.abmelden(a).catch(() => { }); throw e; } }
  // Ein neues Passwort wirft alle anderen Ausweise des Kontos hinaus, auch den bisherigen von hier. Darum in einem Stück, damit dazwischen niemand den alten erneuern will
  async #tausche(a, tu) { await nacheinander('ausweis', async () => { await tu(); if (this.wer?.konto === a.konto) this.#merke(AUSWEIS, a); }); await this.nimm(a); }
  async nimm(a) { const neu = this.wer?.konto !== a.konto; this.#merke(OFFEN, null); this.lassLos(); this.#merke(AUSWEIS, a); if (neu) this.#sag(); }

  // Wer im selben Browser lieber den Link öffnet, landet in einem zweiten Reiter. Das Passwort steht aber nur im ersten, im Speicher. Der zweite reicht darum den Ausweis herüber, der erste setzt es und meldet an.
  // Beides bleibt innerhalb der eigenen Herkunft, wo der Ausweis ohnehin liegt. Das Passwort selbst wird nie weitergereicht
  halte(mail, passwort) {
    this.lassLos(); const h = this.haelt = { mail, passwort, kanal: globalThis.BroadcastChannel ? new BroadcastChannel('onno-konto') : null }; h.kanal?.unref?.();
    if (h.kanal) h.kanal.onmessage = async ({ data: d }) => { if (d?.was !== 'bestaetigt' || !dieselbe(d.ausweis?.mail, mail) || this.haelt !== h) return; const k = new BroadcastChannel('onno-konto'), sag = was => k.postMessage({ was, konto: d.ausweis.konto }); sag('moment'); try { await this.setzePasswort(d.ausweis, passwort); sag('gesetzt'); } catch { sag('ging_nicht'); } finally { setTimeout(() => k.close(), 500); } }; }
  lassLos() { this.haelt?.kanal?.close(); this.haelt = null; }
  #frageReiter(a) { if (!globalThis.BroadcastChannel) return Promise.resolve(false); return new Promise(gut => { const k = new BroadcastChannel('onno-konto'); let uhr; const ende = x => { clearTimeout(uhr); k.close(); gut(x); }; uhr = setTimeout(() => ende(false), 700);
    k.onmessage = ({ data: d }) => { if (d?.konto !== a.konto) return; if (d.was === 'moment') { clearTimeout(uhr); uhr = setTimeout(() => ende(false), 15000); } else if (d.was === 'gesetzt' || d.was === 'ging_nicht') ende(d.was === 'gesetzt'); }; k.postMessage({ was: 'bestaetigt', ausweis: a }); }); }
  async #nachDemLink(a, art) {
    if (art === 'neu') { const h = this.haelt; if (h && dieselbe(h.mail, a.mail)) try { await this.setzePasswort(a, h.passwort); return; } catch { } else if (!this.fenster && await this.#frageReiter(a)) return; }
    if (art === 'neu' || art === 'vergessen') await this.fragePasswort?.(a, art); }

  // Auf der Rückkehrseite aufrufen. Liefert den Weg, auf den es weitergeht. Der Code verschwindet als Erstes aus Adresszeile und Verlauf
  async rueckkehr(adresse = location.href) {
    if (this.fenster && !adresse.startsWith(this.rueckweg)) throw new KontoFehler('anmelden_ging_nicht');
    const u = new URL(adresse), p = u.searchParams, o = this.#lies(OFFEN), unsere = !!o && p.get('zustand') === o.zustand; if (!this.fenster) globalThis.history?.replaceState?.(null, '', u.pathname);
    if (unsere) this.#merke(OFFEN, null); // erst wenn der Zufallswert stimmt. Sonst könnte jeder fremde Verweis hierher eine laufende Anmeldung abbrechen
    if (p.get('error') || p.get('error_code')) throw new KontoFehler(p.get('error_code') === 'otp_expired' ? 'link_alt' : p.get('error') === 'access_denied' ? 'abgebrochen' : 'anmelden_ging_nicht');
    const code = p.get('code'); if (!code) throw new KontoFehler('anmelden_ging_nicht');
    if (!o) throw new KontoFehler('link_anderer_browser'); if (!unsere) throw new KontoFehler('anmelden_ging_nicht'); if (Date.now() - o.seit > FRIST) throw new KontoFehler('link_alt');
    const a = await this.anbieter.einloesen(code, o.beweis); await this.#nachDemLink(a, o.art); if (this.wer?.konto !== a.konto) await this.nimm(a); return innererWeg(o.weiter);
  }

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
