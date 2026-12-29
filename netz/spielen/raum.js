// Die Leitung der Räume im Browser: ein Rundfunkkanal bei Supabase, dazu das Verschlüsseln. Was in den Nachrichten steht, weiß nur Raum.cs. Unter Windows macht dasselbe quelltext/RaumFunk.cs, beide müssen zusammenpassen
//
// Ein Rahmen ist Base64 aus: 6 Byte, an denen man den Schlüssel erkennt, 16 Byte Zufall, AES-CBC, 32 Byte HMAC-SHA256 über Kanal und alles davor. Erst wird geprüft, dann aufgeschlossen.
// Der Dienst sieht: eine Internetadresse, den zufälligen Namen eines Kanals und unlesbare Rahmen. Er bewahrt nichts davon auf.
const K = globalThis.crypto.subtle, U8 = new TextEncoder(), U = new TextDecoder('utf-8', { fatal: true });
export const zu64 = b => { let r = ''; for (let i = 0; i < b.length; i += 8192) r += String.fromCharCode(...b.subarray(i, i + 8192)); return btoa(r); }, von64 = t => Uint8Array.from(atob(t), c => c.charCodeAt(0));
const eng = (...l) => { const r = new Uint8Array(l.reduce((s, x) => s + x.length, 0)); let p = 0; for (const x of l) { r.set(x, p); p += x.length; } return r; };
async function mac(schluessel, daten) { return new Uint8Array(await K.sign('HMAC', schluessel, daten)); }
export async function schloss(roh) { // aus einem Schlüssel werden drei
  const h = await K.importKey('raw', roh, { name: 'HMAC', hash: 'SHA-256' }, false, ['sign']), teil = async w => mac(h, U8.encode(w));
  return { b64: zu64(roh), wer: (await teil('wer')).slice(0, 6), aes: await K.importKey('raw', await teil('aes'), 'AES-CBC', false, ['encrypt', 'decrypt']), mac: await K.importKey('raw', await teil('mac'), { name: 'HMAC', hash: 'SHA-256' }, false, ['sign', 'verify']) }; }
export async function verschliesse(s, kanal, text) { const iv = crypto.getRandomValues(new Uint8Array(16)), c = new Uint8Array(await K.encrypt({ name: 'AES-CBC', iv }, s.aes, U8.encode(text))), r = eng(s.wer, iv, c); return zu64(eng(r, await mac(s.mac, eng(U8.encode(kanal + '|'), r)))); }
// null: gehört zu keinem dieser Schlüssel oder ist verändert
export async function oeffne(schloesser, kanal, rahmen) {
  if (typeof rahmen !== 'string' || rahmen.length > 90000 || rahmen.length < 90) return null; let b; try { b = von64(rahmen); } catch { return null; } const n = b.length - 32; if (n < 38 || (n - 22) % 16) return null; const s = schloesser.find(x => x.wer.every((v, i) => v === b[i])); if (!s) return null;
  if (!await K.verify('HMAC', s.mac, b.subarray(n), eng(U8.encode(kanal + '|'), b.subarray(0, n)))) return null; try { const t = U.decode(await K.decrypt({ name: 'AES-CBC', iv: b.subarray(6, 22) }, s.aes, b.subarray(22, n))); return t.includes('\0') ? null : { s, t }; } catch { return null; } }
export async function paar() { const p = await K.generateKey({ name: 'ECDH', namedCurve: 'P-256' }, false, ['deriveBits']); return { geheim: p.privateKey, offen: zu64(new Uint8Array(await K.exportKey('raw', p.publicKey))) }; }
export async function gemeinsam(p, fremd) { const o = await K.importKey('raw', von64(fremd), { name: 'ECDH', namedCurve: 'P-256' }, false, []); return new Uint8Array(await K.digest('SHA-256', await K.deriveBits({ name: 'ECDH', public: o }, p.geheim, 256))); }

const HERZ = 25000, JE_SEKUNDE = 150;
export class Leitung {
  // sag(art, ...Angaben): was zu melden ist
  constructor(adresse, schluessel, sag) { this.u = adresse.replace(/^http/, 'ws') + '/realtime/v1/websocket?apikey=' + encodeURIComponent(schluessel) + '&vsn=1.0.0'; this.sag = sag; this.kanaele = new Map(); this.ref = 0; this.versuch = 0; this.hinaus = this.herein = Promise.resolve(); this.steht = false; this.zahl = 0; this.fenster = 0; this.verbinde(); }
  verbinde() {
    if (this.ende || this.w) return; const w = this.w = new WebSocket(this.u); this.lebt = Date.now(); for (const k of this.kanaele.values()) k.da = false;
    const weg = () => { if (this.w !== w) return; this.w = null; clearInterval(this.takt); try { w.close(); } catch { } this.lage(); if (!this.ende) setTimeout(() => this.verbinde(), Math.min(15000, 700 * 2 ** this.versuch++) * (.7 + Math.random() * .6)); };
    w.onopen = () => { for (const k of this.kanaele.keys()) this.tritt(k); this.takt = setInterval(() => { if (Date.now() - this.lebt > HERZ * 2.2) return weg(); this.schick('phoenix', 'heartbeat', {}); }, HERZ); }; w.onclose = w.onerror = weg;
    w.onmessage = m => { this.lebt = Date.now(); if (typeof m.data !== 'string' || m.data.length > 200000) return; const z = Math.floor(Date.now() / 1000); if (z !== this.fenster) { this.fenster = z; this.zahl = 0; } if (++this.zahl > JE_SEKUNDE) return; let j; try { j = JSON.parse(m.data); } catch { return; } const n = typeof j?.topic === 'string' && j.topic.startsWith('realtime:') ? j.topic.slice(9) : null, k = n && this.kanaele.get(n); if (!k) return;
      if (j.event === 'phx_reply' && j.ref === k.ref) { if (j.payload?.status === 'ok') { this.versuch = 0; k.da = true; const l = k.wartet; k.wartet = []; for (const f of l) this.funke(n, f); this.lage(); } else setTimeout(() => { if (this.kanaele.get(n) === k && !k.da) this.tritt(n); }, 3000 + Math.random() * 3000); }
      else if (j.event === 'phx_error' || j.event === 'phx_close') { if (k.da) { k.da = false; this.lage(); setTimeout(() => { if (this.kanaele.get(n) === k && !k.da) this.tritt(n); }, 1500); } }
      else if (j.event === 'broadcast' && j.payload?.event === 'm') { const d = j.payload.payload?.d; this.herein = this.herein.then(async () => { const r = await oeffne(await Promise.all(k.schloesser), n, d); if (r && !this.ende) this.sag('kommt', n, r.s.b64, r.t); }).catch(() => 0); } }; }
  schick(topic, event, payload, join) { if (this.w?.readyState !== 1) return; const ref = '' + ++this.ref; this.w.send(JSON.stringify({ topic, event, payload, ref, join_ref: join })); return ref; }
  tritt(n) { const k = this.kanaele.get(n); if (!k) return; k.join = '' + (this.ref + 1); k.ref = this.schick('realtime:' + n, 'phx_join', { config: { broadcast: { ack: false, self: false }, presence: { key: '', enabled: false }, private: false } }, k.join); }
  funke(n, d) { const k = this.kanaele.get(n); if (!k) return; if (!k.da) { if (k.wartet.length < 40) k.wartet.push(d); return; } this.schick('realtime:' + n, 'broadcast', { type: 'broadcast', event: 'm', payload: { d } }, k.join); }
  lage() { const s = this.w?.readyState === 1 && [...this.kanaele.values()].every(k => k.da); if (s !== this.steht) { this.steht = s; if (!this.ende) this.sag('lage', s ? 1 : 0); } }
  auf(n, b64) { this.kanaele.set(n, { da: false, wartet: [], schloesser: [schloss(von64(b64))] }); if (this.w?.readyState === 1) this.tritt(n); this.lage(); }
  dazu(n, b64) { this.kanaele.get(n)?.schloesser.push(schloss(von64(b64))); }
  zu(n) { const k = this.kanaele.get(n); if (!k) return; this.hinaus = this.hinaus.then(() => { this.schick('realtime:' + n, 'phx_leave', {}, k.join); if (this.kanaele.get(n) === k) this.kanaele.delete(n); this.lage(); }); }
  sende(n, b64, text) { this.hinaus = this.hinaus.then(async () => this.funke(n, await verschliesse(await schloss(von64(b64)), n, text))).catch(() => 0); }
  async paar() { try { this.p = await paar(); this.sag('paar', this.p.offen); } catch { this.sag('paar', ''); } }
  async gemeinsam(nr, fremd) { try { this.sag('geheim', nr, zu64(await gemeinsam(this.p, fremd))); } catch { this.sag('geheim', nr, ''); } }
  // Was schon unterwegs ist, soll noch hinaus: „Tschüss“ zum Beispiel
  schluss() { this.hinaus.then(() => setTimeout(() => { this.ende = true; clearInterval(this.takt); this.w?.close(); }, 400)); }
}
// Verbindet die Leitungen mit dem Programm. ruf(text): an Netz.Gesagt in C#. einstellungen(): Adresse und öffentlicher Schlüssel, raum:false schaltet alles ab. teile(Kennung, Text): verschickt den Link, wahr: er liegt in der Zwischenablage
export function Funk(ruf, einstellungen, teile) { const l = new Map(); let e = null;
  return v => { const x = v.split('\0'), nr = x[1], a = l.get(nr); switch (x[0]) {
    case 'frage': einstellungen().then(j => { e = j; ruf(['raum', 'darf', !j?.adresse || !j.schluessel ? 'netz' : j.raum === false ? 'aus' : ''].join('\0')); }).catch(() => ruf('raum\0darf\0netz')); break;
    case 'teile': Promise.resolve(teile(x[1], x[2])).then(ja => ja && ruf('raum\0kopiert')).catch(() => 0); break;
    case 'neu': l.set(nr, new Leitung(e.adresse, e.schluessel, (...m) => ruf(['raum', nr, ...m].join('\0')))); break; case 'schluss': a?.schluss(); l.delete(nr); break;
    case 'paar': a?.paar(); break; case 'gemeinsam': a?.gemeinsam(x[2], x[3]); break; case 'auf': a?.auf(x[2], x[3]); break; case 'dazu': a?.dazu(x[2], x[3]); break; case 'zu': a?.zu(x[2]); break; case 'sende': a?.sende(x[2], x[3], x[4]); break; } }; }
