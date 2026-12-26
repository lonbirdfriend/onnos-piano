// POST /api/melden: macht aus einer Meldung aus dem Programm ein GitHub-Issue. Läuft auf Vercel (Node), ohne fremde Pakete
//
// Hinein, JSON, höchstens 1,2 MB:
//   { kennung: UUID vom Absender, bleibt beim zweiten Versuch gleich, text, bild: JPEG als Base64 oder weggelassen, wo: 'web' | 'windows', seite, fassung, system, groesse, sprache, webseite: '' (Honigtopf) }
// Heraus: 200 { ok: true, nr }  oder 4xx/5xx { wort }: leer, unlesbar, zu_gross, zu_viele, aus, netz. Bei „netz“ lohnt ein neuer Versuch mit derselben Kennung
//
// Umgebungsvariablen: GITHUB_MELDUNGEN_REPO (name/repo), GITHUB_MELDUNGEN_TOKEN (fein begrenzt: nur dieses Repo, nur Issues), MELDE_SCHLUESSEL (aus klavier.melde_schluessel_neu()),
// KONTO_ADRESSE und KONTO_SCHLUESSEL wie für das Konto, wahlweise SEITE (https://…). Fehlt etwas, antwortet die Funktion „aus“
import { LAENGE, angaben, genug, kasten, sauber, tafel, titel, worte } from '../konto/problemtext.js';

export const config = { runtime: 'nodejs', maxDuration: 40, regions: ['fra1'] };
const GROESSTE = 1200000, sag = (art, j) => new Response(JSON.stringify(j), { status: art, headers: { 'Content-Type': 'application/json', 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff' } });
class Fehler extends Error { constructor(art, wort) { super(wort); this.art = art; this.wort = wort; } }

// Die beiden Apps: dieselbe Seite, aber aus der App heraus geladen. Sonst darf niemand von einer anderen Adresse aus
const APPS = ['https://appassets.androidplatform.net', 'onno://app'], darf = her => ({ 'Access-Control-Allow-Origin': her, Vary: 'Origin', 'Access-Control-Allow-Methods': 'POST', 'Access-Control-Allow-Headers': 'Content-Type', 'Access-Control-Max-Age': '86400' });
export default { fetch: bearbeite };
export async function bearbeite(anfrage) {
  const her = anfrage.headers.get('origin'), app = APPS.includes(her); if (anfrage.method === 'OPTIONS') return new Response(null, { status: app ? 204 : 403, headers: app ? darf(her) : {} });
  const r = await antworte(anfrage); if (app) for (const [k, v] of Object.entries(darf(her))) r.headers.set(k, v); return r; }
async function antworte(anfrage) {
  try { return sag(200, await annehmen(anfrage, process.env)); }
  catch (e) { if (!(e instanceof Fehler)) console.error('melden:', e?.name, e?.message); return sag(e.art || 500, { wort: e.wort || 'netz' }); } } // nie den Text der Meldung ins Protokoll

async function annehmen(q, env) {
  if (q.method !== 'POST') throw new Fehler(405, 'unlesbar');
  const e = { repo: env.GITHUB_MELDUNGEN_REPO, token: env.GITHUB_MELDUNGEN_TOKEN, github: env.GITHUB_API || 'https://api.github.com', db: (env.KONTO_ADRESSE || '').replace(/\/+$/, ''), oeffentlich: env.KONTO_SCHLUESSEL, schluessel: env.MELDE_SCHLUESSEL }; if (!/^[\w.-]+\/[\w.-]+$/.test(e.repo || '') || !e.token || !e.db || !e.oeffentlich || !e.schluessel) throw new Fehler(503, 'aus');
  // Andere Webseiten dürfen das nicht im Namen ihrer Besucher aufrufen. Das Windows-Programm schickt keine Herkunft mit
  const her = q.headers.get('origin'), host = q.headers.get('host') || new URL(q.url).host, app = APPS.includes(her); if (her && !app) { let h; try { h = new URL(her).host; } catch { } if (h !== host) throw new Fehler(403, 'unlesbar'); } if (!app && q.headers.get('sec-fetch-site') === 'cross-site') throw new Fehler(403, 'unlesbar'); if (!/^application\/json\b/i.test(q.headers.get('content-type') || '')) throw new Fehler(415, 'unlesbar');
  if (+q.headers.get('content-length') > GROESSTE) throw new Fehler(413, 'zu_gross'); const roh = await lies(q); let j; try { j = JSON.parse(roh); } catch { throw new Fehler(400, 'unlesbar'); } if (!j || typeof j !== 'object' || typeof j.text !== 'string') throw new Fehler(400, 'unlesbar');
  if (j.webseite) return { ok: true, nr: null }; // Das Feld sieht kein Mensch. Wer es ausfüllt, erfährt nichts
  if (typeof j.kennung !== 'string' || !/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/.test(j.kennung)) throw new Fehler(400, 'unlesbar'); if (j.text.length > LAENGE * 4) throw new Fehler(413, 'zu_gross');
  const { text } = sauber(j.text), a = angaben(j); if (!genug(text)) throw new Fehler(400, 'leer'); const bild = j.bild ? jpeg(j.bild) : null; let ti = titel(text, a.seite);

  const m = await db(e, 'problem_annehmen', { p_schluessel: e.schluessel, p_kennung: j.kennung, p_worte: worte(text), p_seite: a.seite, p_titel: ti.replace(/^[^:]*: /, ''), p_netz: q.headers.get('x-real-ip') || q.headers.get('x-forwarded-for') || '', ...(bild ? { p_bild: bild.toString('base64') } : {}) });
  if (m.nr) return { ok: true, nr: m.nr }; if (!m.titel) ti = titel('', a.seite); // ein Schimpfwort muss nicht in der Überschrift stehen
  const seite = env.SEITE || (env.VERCEL_PROJECT_PRODUCTION_URL ? 'https://' + env.VERCEL_PROJECT_PRODUCTION_URL : 'https://' + host), t = tafel(a, bild && `[ansehen](${seite.replace(/\/+$/, '')}/konto?meldung=${m.id}) (nur mit Admin-Konto, 30 Tage lang)`), marke = `<!-- meldung ${m.id} -->`;
  let nr = null; if (m.nochmal) nr = (await github(e, 'GET', '/issues?state=all&sort=created&direction=desc&per_page=50')).find(x => x.body?.includes(marke))?.number ?? null; // war es beim ersten Versuch schon da?
  if (!nr && m.aehnlich) { let alt = null; try { alt = await github(e, 'GET', '/issues/' + m.aehnlich); } catch (x) { if (x.gh !== 404 && x.gh !== 410) throw x; }
    if (alt?.state === 'open') { const mal = await db(e, 'problem_fertig', { p_schluessel: e.schluessel, p_id: m.id, p_nr: m.aehnlich }); if (bild || [2, 3, 5, 10, 20, 50, 100].includes(mal)) try { await github(e, 'POST', `/issues/${m.aehnlich}/comments`, { body: `Noch einmal gemeldet, jetzt ${mal}-mal.\n\n${t}\n\n${marke}` }); } catch { /* gezählt ist es */ } return { ok: true, nr: m.aehnlich }; }
    if (alt) ti += ` (wie #${m.aehnlich})`; }
  nr ??= (await github(e, 'POST', '/issues', { title: ti, body: `${kasten(text)}\n\n${t}\n\nÜber „Problem melden“ geschickt. Hinter dem Text steht kein GitHub-Konto, Rückfragen kommen nicht an.\n\n${marke}`, labels: ['gemeldet', a.wo] })).number;
  try { await db(e, 'problem_fertig', { p_schluessel: e.schluessel, p_id: m.id, p_nr: nr }); } catch { /* das Issue steht, ein zweiter Versuch fände es wieder */ } return { ok: true, nr }; }

async function lies(q) { const l = []; let n = 0; if (!q.body) return ''; for await (const x of q.body) { n += x.length; if (n > GROESSTE) throw new Fehler(413, 'zu_gross'); l.push(x); } return Buffer.concat(l).toString('utf8'); }

// Nur JPEG, wie es Browser und Windows-Programm erzeugen. Alles außer dem Bild selbst fliegt heraus: Ort und Kamera (EXIF), Kommentare, Vorschaubilder, Angehängtes
export function jpeg(b64) {
  if (typeof b64 !== 'string' || b64.length > 1000000) throw new Fehler(413, 'zu_gross'); const b = Buffer.from(b64, 'base64'), schlecht = () => { throw new Fehler(400, 'unlesbar'); }; if (b.length < 100 || b[0] !== 0xff || b[1] !== 0xd8) schlecht(); const aus = [b.subarray(0, 2)]; let i = 2, mass = false;
  while (true) { if (i + 4 > b.length || b[i] !== 0xff) schlecht(); const m = b[i + 1]; if (m === 0xff) { i++; continue; } const n = b.readUInt16BE(i + 2); if (n < 2 || i + 2 + n > b.length) schlecht();
    if (m >= 0xc0 && m <= 0xcf && ![0xc4, 0xc8, 0xcc].includes(m)) { if (n < 8) schlecht(); const h = b.readUInt16BE(i + 5), w = b.readUInt16BE(i + 7); if (!w || !h || w > 4096 || h > 4096) schlecht(); mass = true; }
    if (m === 0xda) break; if (m < 0xc0 || m === 0xd8 || m === 0xd9 || m >= 0xd0 && m <= 0xd7) schlecht(); if (!(m >= 0xe0 && m <= 0xef && m !== 0xee || m === 0xfe)) aus.push(b.subarray(i, i + 2 + n)); i += 2 + n; }
  const ende = b.indexOf(Buffer.from([0xff, 0xd9]), i); if (!mass || ende < 0) schlecht(); aus.push(b.subarray(i, ende + 2)); return Buffer.concat(aus); }

async function hole(u, o) { try { return await fetch(u, { ...o, redirect: 'error', signal: AbortSignal.timeout(12000) }); } catch { throw new Fehler(502, 'netz'); } }
async function db(e, name, ang) {
  const r = await hole(`${e.db}/rest/v1/rpc/${name}`, { method: 'POST', headers: { apikey: e.oeffentlich, 'Content-Type': 'application/json' }, body: JSON.stringify(ang) }); let j = null; try { j = await r.json(); } catch { } if (r.ok) return j;
  if (j?.message === 'zu_viele') throw new Fehler(429, 'zu_viele'); if (j?.message === 'melde_schluessel') { console.error('melden: MELDE_SCHLUESSEL passt nicht zur Datenbank'); throw new Fehler(503, 'aus'); } if (j?.code === 'P0001') throw new Fehler(400, 'unlesbar'); console.error('melden: Datenbank antwortet', r.status); throw new Fehler(502, 'netz'); }
async function github(e, art, weg, inhalt) {
  const r = await hole(`${e.github}/repos/${e.repo}${weg}`, { method: art, headers: { Authorization: 'Bearer ' + e.token, Accept: 'application/vnd.github+json', 'X-GitHub-Api-Version': '2026-03-10', 'User-Agent': 'onnos-klavier-melden', ...(inhalt ? { 'Content-Type': 'application/json' } : {}) }, ...(inhalt ? { body: JSON.stringify(inhalt) } : {}) });
  if (!r.ok) { console.error('melden: GitHub antwortet', r.status, art); const f = new Fehler(502, 'netz'); f.gh = r.status; throw f; } return r.json(); }
