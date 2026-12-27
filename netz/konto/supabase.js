// Supabase ohne fremde Bibliothek: Auth (GoTrue) und Datenbankfunktionen (PostgREST) über fetch
import { KontoFehler } from './anbieter.js';

const worte = { otp_expired: 'code_falsch', over_email_send_rate_limit: 'mail_zu_oft', over_request_rate_limit: 'zu_oft', email_address_invalid: 'mail_falsch', email_address_not_authorized: 'mail_nicht_eingerichtet', bad_code_verifier: 'link_anderer_browser', flow_state_not_found: 'link_alt', flow_state_expired: 'link_alt', provider_disabled: 'weg_zu', email_provider_disabled: 'weg_zu', otp_disabled: 'weg_zu', signup_disabled: 'weg_zu', user_banned: 'gesperrt',
  invalid_credentials: 'zugang_falsch', email_not_confirmed: 'unbestaetigt', weak_password: 'passwort_schwach', same_password: 'passwort_gleich', current_password_invalid: 'zugang_falsch', current_password_required: 'passwort_bisher', reauthentication_needed: 'abgelaufen', session_not_found: 'abgelaufen', session_expired: 'abgelaufen' };

export class Supabase {
  constructor(e, holer) { this.basis = e.adresse.replace(/\/+$/, ''); this.schluessel = e.schluessel; this.holer = holer || ((...a) => fetch(...a)); }

  async #hole(pfad, inhalt, zugang, mehr = {}) {
    // Der öffentliche Schlüssel steht nur im Kopf „apikey“. „Authorization“ bekommt allein der Ausweis eines Kontos
    const kopf = { apikey: this.schluessel, 'Content-Type': 'application/json' }; if (zugang) kopf.Authorization = 'Bearer ' + zugang; let r, t;
    try { r = await this.holer(this.basis + pfad, { method: 'POST', headers: kopf, body: JSON.stringify(inhalt ?? {}), credentials: 'omit', referrerPolicy: 'no-referrer', cache: 'no-store', ...(mehr.keepalive ? {} : { signal: AbortSignal.timeout?.(12000) }), ...mehr }); t = await r.text(); } catch (e) { throw new KontoFehler('netz', e); }
    let j = null; if (t) try { j = JSON.parse(t); } catch { if (r.ok) throw new KontoFehler('netz'); }
    if (r.ok) return j;
    if (r.status >= 500 || r.status === 408) throw new KontoFehler('netz', j);
    // Eigene Fehler der Datenbank kommen als P0001 mit dem Schlüsselwort
    if (j && j.code === 'P0001' && /^[a-z_]{3,40}$/.test(j.message)) throw new KontoFehler(j.message, j);
    if (r.status === 429 && j?.error_code === 'over_email_send_rate_limit' && /rate limit exceeded/i.test(j.msg)) throw new KontoFehler('mail_voll', j); // für alle zusammen, die andere Bremse gilt je Adresse
    if (r.status === 429) throw new KontoFehler(worte[j?.error_code] || (pfad.startsWith('/auth/') ? 'zu_oft' : 'zu_viele'), j);
    if (pfad.startsWith('/rest/')) throw new KontoFehler(r.status === 401 || r.status === 403 ? 'anmelden' : 'stoerung', j);
    throw new KontoFehler(worte[j?.error_code] || (j?.error_code === 'validation_failed' && /email/i.test(j.msg) ? 'mail_falsch' : 'anmelden_ging_nicht'), j);
  }
  #ausweis(j) {
    if (!j?.access_token || !j.refresh_token) throw new KontoFehler('anmelden_ging_nicht'); const jetzt = Date.now() / 1000;
    return { zugang: j.access_token, erneuerung: j.refresh_token, bis: Math.floor(jetzt + (j.expires_in || 3600)), konto: j.user?.id || '', mail: j.user?.email || '' };
  }
  static #frage(p) { return p ? { code_challenge: p, code_challenge_method: 's256' } : {}; }

  verweis(weg, zurueck, probe) { const u = new URL(this.basis + '/auth/v1/authorize'); u.search = new URLSearchParams({ provider: weg, redirect_to: zurueck, ...Supabase.#frage(probe), ...(weg === 'google' ? { prompt: 'select_account' } : {}) }); return u.href; }
  async mailSenden(mail, zurueck, probe) { await this.#hole('/auth/v1/otp?redirect_to=' + encodeURIComponent(zurueck), { email: mail, create_user: true, ...Supabase.#frage(probe) }); }
  async mailPruefen(mail, code) { return this.#ausweis(await this.#hole('/auth/v1/verify', { type: 'email', email: mail, token: code })); }
  async mitPasswort(mail, passwort) { return this.#ausweis(await this.#hole('/auth/v1/token?grant_type=password', { email: mail, password: passwort })); }
  async vergessen(mail, zurueck, probe) { await this.#hole('/auth/v1/recover?redirect_to=' + encodeURIComponent(zurueck), { email: mail, ...Supabase.#frage(probe) }); }
  async vergessenPruefen(mail, code) { return this.#ausweis(await this.#hole('/auth/v1/verify', { type: 'recovery', email: mail, token: code })); }
  async passwort(a, neu, bisher) { await this.#hole('/auth/v1/user', { password: neu, ...(bisher ? { current_password: bisher } : {}) }, a.zugang, { method: 'PUT' }); }
  async einloesen(code, beweis) { return this.#ausweis(await this.#hole('/auth/v1/token?grant_type=pkce', { auth_code: code, code_verifier: beweis })); }
  async erneuern(a) {
    try { return this.#ausweis(await this.#hole('/auth/v1/token?grant_type=refresh_token', { refresh_token: a.erneuerung })); }
    // Abgemeldet wird nur, wenn der Server den Ausweis ausdrücklich ablehnt. Eine Sperrseite, ein Hotelnetz oder ein angehaltenes Projekt antworten auch mit 402, 403 oder 404
    catch (e) { throw /^(refresh_token_not_found|refresh_token_already_used|session_not_found|session_expired|user_not_found|user_banned)$/.test(e.mehr?.error_code) ? new KontoFehler('abgelaufen', e) : e.wort === 'zu_oft' ? e : new KontoFehler('netz', e); } }
  async abmelden(a) { await this.#hole('/auth/v1/logout?scope=local', {}, a.zugang); }
  ruf(name, angaben, a, mehr) { return this.#hole('/rest/v1/rpc/' + name, angaben, a?.zugang, mehr); }
}
