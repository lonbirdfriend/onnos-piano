// GET /api/tasse: wie viel in der Teekasse liegt (Buy Me a Coffee), als { summe, stand }. Nach außen geht nur diese eine Zahl, nie Name, Adresse oder Nachricht.
// Ohne Schlüssel oder bei jeder Unklarheit kommt summe: null, dann zeigt die Seite nur die Ziele. Lieber keine Zahl als eine falsche.
// Umgebung: TASSE_SCHLUESSEL = Zugangsschlüssel von developers.buymeacoffee.com, TASSE_SEIT = 2026-12-26 (älteres zählt nicht mit)
const QUELLE = 'https://developers.buymeacoffee.com/api/v1/supporters?page=', KURS = { EUR: 1, USD: .8, GBP: 1.1, CHF: 1 }; // mit Absicht knapp umgerechnet, andere Währungen zählen nicht
const HOECHSTENS = 200, STUNDE = 36e5; let gemerkt = null, laeuft = null;
const antwort = (d, sek) => new Response(JSON.stringify(d), { headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': `public, max-age=300, s-maxage=${sek}, stale-while-revalidate=86400`, 'X-Robots-Tag': 'noindex' } });
const leer = { summe: null, stand: null };

export const config = { runtime: 'nodejs', maxDuration: 10, regions: ['fra1'] };
export default { fetch: tasse };
export async function tasse(anfrage, { env = process.env, hole = fetch, jetzt = Date.now } = {}) {
  if (anfrage.method !== 'GET' || new URL(anfrage.url, 'http://x').search) return antwort(leer, 86400); // mit Anhängsel ließe sich der Zwischenspeicher umgehen
  if (!env.TASSE_SCHLUESSEL) return antwort(leer, 300);
  if (!gemerkt || jetzt() - gemerkt.um > STUNDE) {
    laeuft ??= zaehle(env, hole).then(summe => { gemerkt = { summe, um: jetzt() }; }).catch(() => { if (gemerkt) gemerkt.um = jetzt() - STUNDE + 3e5; }).finally(() => { laeuft = null; }); // klemmt es, gilt der alte Stand weiter
    await laeuft;
  }
  return gemerkt ? antwort({ summe: gemerkt.summe, stand: new Date(gemerkt.wann ??= gemerkt.um).toISOString().slice(0, 10) }, 3600) : antwort(leer, 300);
}
export function vergiss() { gemerkt = null; }

async function zaehle(env, hole) {
  const bis = AbortSignal.timeout(8000), seit = Date.parse(env.TASSE_SEIT || '2026-12-26');
  const blatt = async n => {
    const r = await hole(QUELLE + n, { signal: bis, headers: { Authorization: 'Bearer ' + env.TASSE_SCHLUESSEL, Accept: 'application/json' } }), d = await r.json();
    if (/no supporters/i.test(d?.error || d?.message || '')) return { data: [], last_page: 1 }; // so meldet die Schnittstelle eine leere Kasse
    if (!r.ok || !Array.isArray(d?.data)) throw new Error('unlesbar');
    return d;
  };
  const eins = await blatt(1), ende = Number(eins.last_page);
  if (!(ende >= 0 && ende <= HOECHSTENS)) throw new Error('Seitenzahl');
  const alle = [...eins.data];
  for (let n = 2; n <= ende; n += 10) for (const d of await Promise.all(Array.from({ length: Math.min(10, ende - n + 1) }, (_, i) => blatt(n + i)))) alle.push(...d.data);
  let summe = 0; const gesehen = new Set();
  for (const x of alle) {
    if (x.support_id != null) { if (gesehen.has(x.support_id)) continue; gesehen.add(x.support_id); }
    const geld = Number(x.support_coffee_price) * Number(x.support_coffees), wann = Date.parse(String(x.support_created_on || '').replace(' ', 'T'));
    if (!Number.isFinite(geld) || !Number.isFinite(wann)) throw new Error('Feld fehlt');
    if (wann < seit || Number(x.is_refunded) || x.is_refunded === true || geld <= 0) continue;
    summe += geld * (KURS[String(x.support_currency || '').toUpperCase()] || 0);
  }
  return Math.floor(summe);
}
