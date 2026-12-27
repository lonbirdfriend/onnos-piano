// Prüft die Teekasse ohne echten Zugang: node netz/konto/pruefung/pruefe-tasse.mjs
import { tasse, vergiss } from '../../api/tasse.mjs';
let gut = 0, faul = 0; const ok = (was, x) => { x ? gut++ : (faul++, console.log('FEHLER ' + was)); };
const env = { TASSE_SCHLUESSEL: 'probe' }, frage = (u = '/api/tasse', m = 'GET') => ({ url: u, method: m });
const gabe = (o = {}) => ({ support_id: Math.random(), support_coffees: 1, support_coffee_price: '5.0000', support_currency: 'EUR', support_created_on: '2027-01-02 10:00:00', is_refunded: null, supporter_name: 'Geheim Name', support_email: 'geheim@beispiel.test', support_note: 'geheime Nachricht', ...o });
const bank = (l, je = 5) => { const f = async u => { f.rufe++; const n = +new URL(u).searchParams.get('page'); return Response.json({ data: l.slice((n - 1) * je, n * je), last_page: Math.max(1, Math.ceil(l.length / je)) }); }; f.rufe = 0; return f; };
const stand = async (hole, mehr = {}) => { vergiss(); const r = await tasse(frage(), { env, hole, ...mehr }), t = await r.text(); return { ...JSON.parse(t), t, r }; };
let a = await stand(bank([gabe(), gabe({ support_coffees: 3 })])); ok('Anzahl mal Preis', a.summe === 20); ok('nur Summe und Stand', Object.keys(JSON.parse(a.t)).join() === 'summe,stand' && !/geheim/i.test(a.t)); ok('eine Stunde gemerkt', /s-maxage=3600/.test(a.r.headers.get('cache-control')));
ok('viele Seiten', (await stand(bank(Array.from({ length: 123 }, () => gabe())))).summe === 615);
ok('Rückzahlung zählt nicht', (await stand(bank([gabe(), gabe({ is_refunded: 1 }), gabe({ is_refunded: true }), gabe({ is_refunded: '1' })]))).summe === 5);
ok('Altes zählt nicht', (await stand(bank([gabe(), gabe({ support_created_on: '2025-05-01 10:00:00' })]))).summe === 5);
ok('Dollar knapp, Fremdes gar nicht', (await stand(bank([gabe({ support_currency: 'USD', support_coffees: 2 }), gabe({ support_currency: 'JPY', support_coffee_price: 500 })]))).summe === 8);
const doppelt = gabe(); ok('Doppeltes nur einmal', (await stand(bank([doppelt, doppelt]))).summe === 5);
ok('leere Liste', (await stand(bank([]))).summe === 0); ok('„No supporters“', (await stand(async () => Response.json({ error: 'No supporters' }, { status: 404 }))).summe === 0);
for (const [was, f] of Object.entries({ abgelehnt: async () => Response.json({ error: 'Unauthenticated' }, { status: 401 }), 'keine JSON': async () => new Response('<html>'), Netz: async () => { throw new Error('weg'); }, 'Feld umbenannt': bank([gabe({ support_coffee_price: undefined })]), 'Seitenzahl fehlt': async () => Response.json({ data: [gabe()] }) })) { const x = await stand(f); ok(was + ': keine Zahl statt einer falschen', x.summe === null && x.r.status === 200); }
let b = bank([gabe()]), zeit = 1e12; vergiss(); const mal = (hole = b, u) => tasse(frage(u), { env, hole, jetzt: () => zeit }).then(r => r.json());
await Promise.all([mal(), mal(), mal()]); ok('gleichzeitig nur eine Frage', b.rufe === 1); zeit += 1e6; await mal(); ok('gemerkt', b.rufe === 1); zeit += 4e6; const alt = await mal(async () => { throw new Error('weg'); }); ok('klemmt es, bleibt der alte Stand mit altem Datum', alt.summe === 5 && alt.stand === '2001-09-09');
b.rufe = 0; vergiss(); ok('Anhängsel fragt nicht nach', (await mal(b, '/api/tasse?x=1')).summe === null && b.rufe === 0); vergiss(); ok('ohne Schlüssel', (await (await tasse(frage(), { env: {}, hole: b })).json()).summe === null && b.rufe === 0);
console.log(`Teekasse: ${gut} gut, ${faul} Fehler`); process.exit(faul ? 1 : 0);
