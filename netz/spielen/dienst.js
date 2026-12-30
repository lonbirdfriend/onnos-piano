// Damit das Klavier auch ohne Internet angeht: Was einmal geladen war, liegt danach im Browser. Konto, Board und Meldungen (api, andere Server) gehen nie hier durch
//
// Zwei Fächer:
//   KERN   das Programm selbst, immer eine ganze Fassung. LISTE nennt jede Datei mit ihrer Prüfsumme, netz/bau.py trägt sie ein. Eine neue Fassung lädt neben der laufenden nur, was sich geändert hat,
//          und gilt erst, wenn alles da ist und stimmt. Alt und neu mischen sich so nie, auch nicht im Zug. onno.js („neueste“) schaltet um, bevor das Programm losgeht
//   LAGER  Klänge, Schriften und Bilder. Sie ändern sich fast nie und kommen, sobald sie da sind, von hier
const LISTE = null, KERN = 'onno-kern', LAGER = 'onno-1', WOCHE = 7 * 864e5, FEST = /^\/(klang\/daten|spielen\/fern|schrift|bild)\//;
const nie = u => u.origin !== self.location.origin || /^\/(api|_vercel|song|board|konto$|konto\/(zurueck|programm)$)/.test(u.pathname);
const alt = r => { const d = Date.parse(r.headers.get('date') || ''); return !d || Date.now() - d > WOCHE; };
async function lege(lager, frage, antwort) { try { if (antwort.ok && antwort.status === 200 && antwort.type === 'basic') await lager.put(frage, antwort); } catch { /* voll: dann eben nicht */ } }
// Adresse ohne Fragezeichen: ?sprache=de ist dieselbe Seite
const schluessel = r => { const u = new URL(r.url); if (r.mode === 'navigate') u.search = ''; u.hash = ''; return u.href; };

// ---------- Das Programm ----------
const ort = (pfad, summe) => self.location.origin + pfad + '?h=' + summe, imKern = pfad => LISTE?.[pfad === '/spielen/index.html' ? '/spielen/' : pfad];
const summe = async b => Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', b)).slice(0, 8), x => x.toString(16).padStart(2, '0')).join('');
async function holeKern(lager, pfad, soll, gelegt) {
  // Dateien mit Prüfsumme im Namen darf der Browser aus seinem eigenen Vorrat nehmen, bei allen anderen fragt er nach
  let grund = 'netz'; for (const cache of [/\.[a-z0-9]{10}\.\w+$/.test(pfad) ? 'default' : 'no-cache', 'reload']) {
    const r = await fetch(pfad, { cache }); if (!r.ok) continue; const b = await r.arrayBuffer(); if (await summe(b) !== soll) { grund = 'falsch'; continue; }
    const kopf = new Headers(r.headers); kopf.delete('content-encoding'); kopf.set('content-length', b.byteLength); try { await lager.put(ort(pfad, soll), new Response(b, { headers: kopf })); } catch (e) { grund = 'voll'; break; } gelegt.push(ort(pfad, soll)); return; }
  throw Object.assign(new Error(pfad + ': ' + grund), { grund }); }
async function ladeKern() {
  if (!LISTE) return; const lager = await caches.open(KERN), da = new Set((await lager.keys()).map(x => x.url)), offen = Object.entries(LISTE).filter(([p, s]) => !da.has(ort(p, s))), gelegt = []; let i = 0;
  // Reißt nur die Leitung ab, bleibt das Geladene liegen, und beim nächsten Mal geht es dort weiter. Ist der Speicher voll, kommt es wieder weg, sonst fehlt der Platz dem Spielstand. Die Seite erfährt, woran es lag
  try { await Promise.all(Array.from({ length: 6 }, async () => { while (i < offen.length) await holeKern(lager, ...offen[i++], gelegt); })); }
  catch (e) { i = offen.length; if (e.grund === 'voll') { await new Promise(r => setTimeout(r, 300)); for (const x of gelegt) await lager.delete(x); } for (const c of await self.clients.matchAll({ includeUncontrolled: true })) c.postMessage(e.grund || 'netz'); throw e; } }
async function kern(e, frage, soll, pfad) { return (await (await caches.open(KERN)).match(ort(pfad, soll))) || frisch(e, frage); }

// ---------- Alles andere ----------
async function fest(e, frage) { const lager = await caches.open(LAGER), k = schluessel(frage), da = await lager.match(k); const hole = () => fetch(frage).then(a => { e.waitUntil(lege(lager, k, a.clone())); return a; }); if (!da) return hole(); if (alt(da)) e.waitUntil(hole().catch(() => 0)); return da; }
async function frisch(e, frage) { const lager = await caches.open(LAGER), k = schluessel(frage); let wecker;
  const netz = fetch(frage).then(a => { e.waitUntil(lege(lager, k, a.clone())); return a; }); netz.catch(() => 0);
  // Hängt das Netz (Zug, schlechtes WLAN), geht es nach vier Sekunden mit dem Gespeicherten los. Genauso, wenn statt der Datei eine Absage kommt (Sperrseite, Server macht Pause)
  const lang = new Promise(r => { wecker = setTimeout(() => r(null), 4000); });
  try { const a = await Promise.race([netz, lang]); if (a && (a.ok || a.status === 404 || a.status === 410)) return a; return (await lager.match(k)) || a || await netz; } catch (f) { const da = await lager.match(k); if (da) return da; throw f; } finally { clearTimeout(wecker); } }

// Beim ersten Mal gilt er gleich, eine neue Fassung wartet auf das Zeichen der Seite
self.addEventListener('install', e => e.waitUntil(ladeKern().then(() => { if (!LISTE || !self.registration.active) return self.skipWaiting(); })));
self.addEventListener('message', e => { if (e.data === 'los') self.skipWaiting(); else if (e.data === 'leeren') e.waitUntil(caches.delete(KERN).then(() => e.source?.postMessage('leer'))); });
self.addEventListener('activate', e => e.waitUntil((async () => {
  for (const n of await caches.keys()) if (n.startsWith('onno-') && n !== LAGER && n !== KERN) await caches.delete(n);
  if (LISTE) { const gilt = new Set(Object.entries(LISTE).map(([p, s]) => ort(p, s))), k = await caches.open(KERN), l = await caches.open(LAGER); for (const x of await k.keys()) if (!gilt.has(x.url)) await k.delete(x); for (const x of await l.keys()) if (!FEST.test(new URL(x.url).pathname)) await l.delete(x); }
  await self.clients.claim(); })()));
self.addEventListener('fetch', e => { const r = e.request; if (r.method !== 'GET' || r.headers.has('range')) return; const u = new URL(r.url); if (nie(u)) return; const s = imKern(u.pathname); e.respondWith(s ? kern(e, r, s, u.pathname === '/spielen/index.html' ? '/spielen/' : u.pathname) : FEST.test(u.pathname) ? fest(e, r) : frisch(e, r)); });
