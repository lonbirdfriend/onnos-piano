// Beim Bau auf Vercel: macht aus den Umgebungsvariablen die Datei einstellungen.json. Fehlen sie, entsteht keine, und das Programm läuft ohne Konto
//   node netz/konto/bauen.mjs [Zielordner]
// Ohne KONTO_ADRESSE und KONTO_SCHLUESSEL, aber mit KONTO_VON=https://deine-seite.de, kommen die Angaben von der eigenen Webseite (<KONTO_VON>/konto/einstellungen.json, dort steht nur Öffentliches).
// So bauen die App-Abläufe mit denselben Angaben, ohne dass sie irgendwo ein zweites Mal stehen
import fs from 'fs'; import path from 'path';
const WEGE = ['google', 'apple', 'mail', 'passwort'];
export function einstellungen(env) {
  const adresse = (env.KONTO_ADRESSE || '').trim().replace(/\/+$/, ''), schluessel = (env.KONTO_SCHLUESSEL || '').trim(); if (!adresse && !schluessel) return null;
  let u; try { u = new URL(adresse); } catch { throw new Error('KONTO_ADRESSE ist keine Adresse. Sie sieht so aus: https://abcdefgh.supabase.co'); }
  if (u.protocol !== 'https:' && !['127.0.0.1', 'localhost'].includes(u.hostname) || u.pathname !== '/' || u.search || u.username) throw new Error('KONTO_ADRESSE muss mit https:// anfangen und nach dem Namen aufhören.');
  // Der geheime Schlüssel darf nie in den Browser. Lieber bricht der Bau ab
  let rolle = ''; if (schluessel.startsWith('eyJ')) try { rolle = JSON.parse(Buffer.from(schluessel.split('.')[1], 'base64url')).role; } catch { }
  if (/^sb_secret_/.test(schluessel) || rolle && rolle !== 'anon') throw new Error('In KONTO_SCHLUESSEL steht der GEHEIME Schlüssel. Bitte den öffentlichen nehmen („Publishable key“, fängt mit sb_publishable_ an) und den geheimen in Supabase sofort erneuern.');
  if (!/^sb_publishable_[\w-]+$/.test(schluessel) && rolle !== 'anon') throw new Error('KONTO_SCHLUESSEL sieht nicht wie der öffentliche Schlüssel aus („Publishable key“, fängt mit sb_publishable_ an).');
  const wege = (env.KONTO_WEGE || 'google,apple,mail').split(',').map(x => x.trim()).filter(Boolean); for (const w of wege) if (!WEGE.includes(w)) throw new Error('KONTO_WEGE kennt nur google, apple, mail und passwort.');
  // „Problem melden“ gibt es nur, wenn alles dafür da ist. Hier steht nur ja oder nein, die Werte selbst bleiben auf dem Server
  const da = ['GITHUB_MELDUNGEN_REPO', 'GITHUB_MELDUNGEN_TOKEN', 'MELDE_SCHLUESSEL'].filter(x => (env[x] || '').trim()); if (da.length && da.length < 3) throw new Error('Für „Problem melden“ fehlt noch etwas. Da ist nur: ' + da.join(', '));
  const raeume = (env.RAEUME || 'an').trim().toLowerCase(); if (!['an', 'aus'].includes(raeume)) throw new Error('RAEUME kennt nur an und aus.'); // ein Notschalter, der sich verschreibt, soll auffallen
  return { adresse, schluessel, wege, melden: da.length === 3, ...(raeume === 'aus' ? { raum: false } : {}) }; // RAEUME=aus schaltet die gemeinsamen Räume ab
}
// -> dieselbe Form wie oben, oder null, wenn es dort kein Konto gibt (404). Alles andere bricht ab, denn eine App ohne Konto soll niemand aus Versehen bauen
export async function holeVon(von, holer = fetch) {
  const nein = x => { throw new Error('KONTO_VON: ' + x); }; let u; try { u = new URL(String(von).trim()); } catch { nein('Das ist keine Adresse. Sie sieht so aus: https://deine-seite.de'); }
  if (u.protocol !== 'https:' || u.pathname !== '/' || u.search || u.hash || u.username || u.password || u.port) nein('Die Adresse muss mit https:// anfangen und nach dem Namen aufhören.');
  const ort = u.origin + '/konto/einstellungen.json'; let r, t; try { r = await holer(ort, { redirect: 'manual', signal: AbortSignal.timeout(20000), headers: { Accept: 'application/json' } }); if (r.status === 404) return null; t = r.ok ? await r.text() : ''; } catch (e) { nein(ort + ' ist nicht zu erreichen (' + (e.cause?.code || e.message) + ').'); }
  if (r.status >= 300 && r.status < 400) nein(ort + ' leitet woandershin. Bitte gleich die richtige Adresse eintragen.'); if (!r.ok) nein(ort + ' antwortet mit ' + r.status + '.');
  let j; try { if (t.length > 5000) throw 0; j = JSON.parse(t); } catch { nein(ort + ' enthält etwas anderes als die Kontoangaben.'); }
  // Supabase selbst, oder eine eigene Domain dafür unter dem Namen der Seite: konto.deine-seite.de
  const eigen = u.hostname.replace(/^www\./, ''), m = /^https:\/\/([a-z0-9](?:[a-z0-9.-]*[a-z0-9])?)$/.exec(j?.adresse ?? '')?.[1];
  if (!m || !/^[a-z0-9-]+\.supabase\.co$/.test(m) && !(m.endsWith('.' + eigen) && !eigen.endsWith('.vercel.app'))) nein('Die Adresse des Kontoservers sieht nicht aus wie erwartet.');
  if (typeof j.schluessel !== 'string' || !/^sb_publishable_[\w-]{1,200}$/.test(j.schluessel)) nein('Das ist nicht der öffentliche Schlüssel (sb_publishable_…).');
  if (!Array.isArray(j.wege) || !j.wege.length || new Set(j.wege).size !== j.wege.length || !j.wege.every(w => WEGE.includes(w))) nein('Unbekannte Anmeldewege.');
  return { adresse: j.adresse, schluessel: j.schluessel, wege: [...j.wege], melden: j.melden === true, ...(j.raum === false ? { raum: false } : {}) }; }
// Die Mailadresse aus dem Impressum. Dorthin geht „Problem melden“, solange der Weg zu GitHub nicht eingerichtet ist
export function kontakt(datei = path.join(import.meta.dirname, '../../webseite/werte.json')) { try { const m = JSON.parse(fs.readFileSync(datei, 'utf8')).impressum?.email; return typeof m === 'string' && /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(m) ? m : ''; } catch { return ''; } }
// Mit „passwort“ muss in Supabase „Confirm email“ an sein, sonst legt jemand ein Konto auf eine fremde Adresse an und wartet, bis die Richtige mit Google dazukommt. -> null oder der Grund
// Und der Anmeldeserver braucht mindestens 2.198.0: Erst seitdem löschen Code und „Passwort vergessen“ ein Passwort, das jemand vor der Bestätigung gesetzt hat. „Require current password“ verrät er nicht, das steht in der Anleitung
export const MINDESTENS = [2, 198, 0];
export async function pruefeAnbieter(e, holer = fetch, pause = 2000) {
  const hole = async was => { for (let i = 0; ; i++) try { const r = await holer(e.adresse + '/auth/v1/' + was, { headers: { apikey: e.schluessel }, signal: AbortSignal.timeout(15000) }); if (!r.ok) throw new Error(String(r.status)); return await r.json(); } catch (x) { if (i >= 2) throw x; await new Promise(g => setTimeout(g, pause)); } };
  let j, f; try { j = await hole('settings'); f = await hole('health'); } catch { return 'Supabase antwortet gerade nicht, darum lässt sich die Anmeldung nicht prüfen. Bitte später noch einmal bauen. Die bisherige Seite bleibt solange stehen.'; }
  const v = /^v?(\d+)\.(\d+)\.(\d+)/.exec(f?.version ?? '')?.slice(1).map(Number), d = v && v.map((x, i) => x - MINDESTENS[i]).find(x => x);
  if (!v || typeof j?.mailer_autoconfirm !== 'boolean') return 'Supabase nennt seine Fassung oder „Confirm email“ nicht mehr wie gewohnt. Bitte netz/konto/bauen.mjs (pruefeAnbieter) anpassen oder „passwort“ solange aus KONTO_WEGE nehmen.';
  if (d < 0) return 'Der Anmeldeserver von Supabase ist zu alt (' + f.version + ', gebraucht wird ' + MINDESTENS.join('.') + '). Bitte in Supabase unter Project Settings > Infrastructure aktualisieren, erst dann darf „passwort“ in KONTO_WEGE stehen.';
  if (j.mailer_autoconfirm === true) return 'In Supabase ist „Confirm email“ aus. Bitte unter Authentication > Sign In / Providers > Email wieder einschalten, erst dann darf „passwort“ in KONTO_WEGE stehen.';
  if (j.external?.email === false) return 'In Supabase ist die Anmeldung per E-Mail aus. Bitte unter Authentication > Sign In / Providers > Email einschalten oder „passwort“ aus KONTO_WEGE nehmen.'; return null; }

if (process.argv[1] && path.resolve(process.argv[1]) === import.meta.filename) {
  const ziel = path.join(process.argv[2] || import.meta.dirname, 'einstellungen.json');
  try { let e = einstellungen(process.env), woher = ''; const von = (process.env.KONTO_VON || '').trim(); if (!e && von) { e = await holeVon(von); woher = ' (Angaben von ' + new URL(von).host + ')'; }
    if (e?.wege.includes('passwort')) { const x = await pruefeAnbieter(e); if (x) throw new Error(x); }
    if (e) { const m = kontakt(); if (m) e.kontakt = m; fs.writeFileSync(ziel, JSON.stringify(e) + '\n'); console.log('Konto: ' + e.adresse + ', Anmeldung über ' + e.wege.join(', ') + (e.melden ? ', Problem melden an' : e.kontakt ? ', Problem melden per Mail' : ', Problem melden aus') + woher); } else { fs.rmSync(ziel, { force: true }); console.log('Konto: nicht eingerichtet, die Seite läuft ohne Anmeldung.'); } } catch (e) { console.error('Konto: ' + e.message); process.exit(1); }
}
