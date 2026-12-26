// Damit das Klavier auch ohne Internet angeht: Was einmal geladen war, liegt danach im Browser.
// Klänge, Schriften und Bilder ändern sich fast nie und kommen gleich von dort, alles andere zuerst aus dem Netz. Konto, Board und Meldungen (api, andere Server) gehen nie hier durch
const LAGER = 'onno-1', WOCHE = 7 * 864e5, FEST = /^\/(klang\/daten|spielen\/fern|schrift|bild)\//;
const nie = u => u.origin !== self.location.origin || /^\/(api|song|board|konto$|konto\/(zurueck|programm|einstellungen\.json))/.test(u.pathname);
const alt = r => { const d = Date.parse(r.headers.get('date') || ''); return !d || Date.now() - d > WOCHE; };
async function lege(lager, frage, antwort) { try { if (antwort.ok && antwort.status === 200 && antwort.type === 'basic') await lager.put(frage, antwort); } catch { /* voll: dann eben nicht */ } }
// Adresse ohne Fragezeichen: ?sprache=de ist dieselbe Seite
const schluessel = r => { const u = new URL(r.url); if (r.mode === 'navigate') u.search = ''; u.hash = ''; return u.href; };

async function fest(e, frage) { const lager = await caches.open(LAGER), k = schluessel(frage), da = await lager.match(k); const hole = () => fetch(frage).then(a => { e.waitUntil(lege(lager, k, a.clone())); return a; }); if (!da) return hole(); if (alt(da)) e.waitUntil(hole().catch(() => 0)); return da; }
async function frisch(e, frage) { const lager = await caches.open(LAGER), k = schluessel(frage); let wecker;
  const netz = fetch(frage).then(a => { e.waitUntil(lege(lager, k, a.clone())); return a; }); netz.catch(() => 0);
  // Hängt das Netz (Zug, schlechtes WLAN), geht es nach vier Sekunden mit dem Gespeicherten los
  const lang = new Promise(r => { wecker = setTimeout(() => r(null), 4000); });
  try { const a = await Promise.race([netz, lang]); if (a && (a.ok || a.status < 500)) return a; return (await lager.match(k)) || await netz; } catch (f) { const da = await lager.match(k); if (da) return da; throw f; } finally { clearTimeout(wecker); } }

self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', e => e.waitUntil((async () => { for (const n of await caches.keys()) if (n.startsWith('onno-') && n !== LAGER) await caches.delete(n); await self.clients.claim(); })()));
self.addEventListener('fetch', e => { const r = e.request; if (r.method !== 'GET' || r.headers.has('range')) return; const u = new URL(r.url); if (nie(u)) return; e.respondWith(FEST.test(u.pathname) ? fest(e, r) : frisch(e, r)); });
