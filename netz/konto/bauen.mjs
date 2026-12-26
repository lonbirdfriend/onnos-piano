// Beim Bau auf Vercel: macht aus den Umgebungsvariablen die Datei einstellungen.json. Fehlen sie, entsteht keine, und das Programm läuft ohne Konto
//   node netz/konto/bauen.mjs [Zielordner]
import fs from 'fs'; import path from 'path';
export function einstellungen(env) {
  const adresse = (env.KONTO_ADRESSE || '').trim().replace(/\/+$/, ''), schluessel = (env.KONTO_SCHLUESSEL || '').trim(); if (!adresse && !schluessel) return null;
  let u; try { u = new URL(adresse); } catch { throw new Error('KONTO_ADRESSE ist keine Adresse. Sie sieht so aus: https://abcdefgh.supabase.co'); }
  if (u.protocol !== 'https:' && !['127.0.0.1', 'localhost'].includes(u.hostname) || u.pathname !== '/' || u.search || u.username) throw new Error('KONTO_ADRESSE muss mit https:// anfangen und nach dem Namen aufhören.');
  // Der geheime Schlüssel darf nie in den Browser. Lieber bricht der Bau ab
  let rolle = ''; if (schluessel.startsWith('eyJ')) try { rolle = JSON.parse(Buffer.from(schluessel.split('.')[1], 'base64url')).role; } catch { }
  if (/^sb_secret_/.test(schluessel) || rolle && rolle !== 'anon') throw new Error('In KONTO_SCHLUESSEL steht der GEHEIME Schlüssel. Bitte den öffentlichen nehmen („Publishable key“, fängt mit sb_publishable_ an) und den geheimen in Supabase sofort erneuern.');
  if (!/^sb_publishable_[\w-]+$/.test(schluessel) && rolle !== 'anon') throw new Error('KONTO_SCHLUESSEL sieht nicht wie der öffentliche Schlüssel aus („Publishable key“, fängt mit sb_publishable_ an).');
  const wege = (env.KONTO_WEGE || 'google,apple,mail').split(',').map(x => x.trim()).filter(Boolean); for (const w of wege) if (!['google', 'apple', 'mail'].includes(w)) throw new Error('KONTO_WEGE kennt nur google, apple und mail.');
  // „Problem melden“ gibt es nur, wenn alles dafür da ist. Hier steht nur ja oder nein, die Werte selbst bleiben auf dem Server
  const da = ['GITHUB_MELDUNGEN_REPO', 'GITHUB_MELDUNGEN_TOKEN', 'MELDE_SCHLUESSEL'].filter(x => (env[x] || '').trim()); if (da.length && da.length < 3) throw new Error('Für „Problem melden“ fehlt noch etwas. Da ist nur: ' + da.join(', '));
  return { adresse, schluessel, wege, melden: da.length === 3 };
}
if (process.argv[1] && path.resolve(process.argv[1]) === import.meta.filename) {
  const ziel = path.join(process.argv[2] || import.meta.dirname, 'einstellungen.json');
  try { const e = einstellungen(process.env); if (e) { fs.writeFileSync(ziel, JSON.stringify(e) + '\n'); console.log('Konto: ' + e.adresse + ', Anmeldung über ' + e.wege.join(', ') + (e.melden ? ', Problem melden an' : ', Problem melden aus')); } else { fs.rmSync(ziel, { force: true }); console.log('Konto: nicht eingerichtet, die Seite läuft ohne Anmeldung.'); } } catch (e) { console.error('Konto: ' + e.message); process.exit(1); }
}
