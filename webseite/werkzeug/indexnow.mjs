// Meldet neue und geänderte Seiten an Bing und die anderen IndexNow-Suchmaschinen (Yandex, Seznam, Naver, Yep). Google macht dabei nicht mit, dort reicht die sitemap.xml.
//   node werkzeug/indexnow.mjs            zeigt nur, was gemeldet würde
//   node werkzeug/indexnow.mjs --senden   meldet wirklich. Erst nach dem Veröffentlichen laufen lassen
// Der Schlüssel ist nicht geheim: bauen.py legt ihn als <schlüssel>.txt neben die Startseite, und genau dort prüft ihn die Suchmaschine.
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url';
const WEB = path.join(path.dirname(fileURLToPath(import.meta.url)), '..'), datei = fs.readdirSync(WEB).find(f => /^[0-9a-f]{32}\.txt$/.test(f));
if (!datei) { console.error('Kein Schlüssel da. Erst python bauen.py laufen lassen.'); process.exit(1); }
const key = datei.slice(0, -4), urlList = [...fs.readFileSync(path.join(WEB, 'sitemap.xml'), 'utf8').matchAll(/<loc>([^<]+)<\/loc>/g)].map(m => m[1]), host = new URL(urlList[0]).host, keyLocation = new URL('/' + datei, urlList[0]).href;
console.log(`${host}: ${urlList.length} Seiten\n` + urlList.join('\n'));
if (/(^|\.)example\.(org|com)$/.test(host)) { console.error('In werte.json steht noch keine echte Domain, es wird nichts gemeldet.'); process.exit(1); }
if (!process.argv.includes('--senden')) { console.log('Nur angesehen. Zum Melden: --senden'); process.exit(0); }
const da = await fetch(keyLocation).then(r => r.ok ? r.text() : '').catch(() => ''); if (da.trim() !== key) { console.error(`${keyLocation} ist noch nicht erreichbar. Erst veröffentlichen.`); process.exit(1); }
const r = await fetch('https://api.indexnow.org/indexnow', { method: 'POST', headers: { 'content-type': 'application/json; charset=utf-8' }, body: JSON.stringify({ host, key, keyLocation, urlList }) });
console.log(r.status === 200 || r.status === 202 ? 'Gemeldet.' : `Antwort ${r.status}: ${(await r.text()).slice(0, 300)}`); process.exit(r.status === 200 || r.status === 202 ? 0 : 1);
