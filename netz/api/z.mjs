// GET /api/z: zählt einen Seitenaufruf, ohne Cookie, ohne Skript im Browser. Weitergegeben werden nur Seite und Kampagne, nie IP-Adresse oder Browserkennung
const BILD = Buffer.from('R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7', 'base64');
const antwort = () => new Response(BILD, { headers: { 'Content-Type': 'image/gif', 'Cache-Control': 'no-store', 'X-Robots-Tag': 'noindex' } });

export const config = { runtime: 'nodejs', maxDuration: 10, regions: ['fra1'] };
export default { fetch: zaehle };
export async function zaehle(anfrage) {
  try {
    const { ZAEHLER_ADRESSE: adresse, ZAEHLER_SCHLUESSEL: schluessel } = process.env;
    const her = new URL(anfrage.headers.get('referer') || 'x:'), host = anfrage.headers.get('host') || new URL(anfrage.url).host;
    const maschine = /bot|crawl|spider|preview|headless|facebookexternalhit|lighthouse/i.test(anfrage.headers.get('user-agent') || 'bot');
    if (!adresse || !schluessel || her.host !== host || maschine) return antwort();
    const kampagne = new URLSearchParams([...her.searchParams].filter(([k, v]) => /^utm_(source|medium|campaign|content)$/.test(k) && /^[\w-]{1,60}$/.test(v)));
    await fetch(`${adresse}/api/v0/count`, {
      method: 'POST', signal: AbortSignal.timeout(3000),
      headers: { Authorization: 'Bearer ' + schluessel, 'Content-Type': 'application/json' },
      body: JSON.stringify({ no_sessions: true, hits: [{ path: her.pathname.slice(0, 200), query: kampagne.toString() }] }) });
  } catch { /* Zählen darf die Seite nie stören */ }
  return antwort();
}
