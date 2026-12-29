// Startet das fertig gebaute Spiel in einem echten Browser und geht einmal durch alle Seiten. Vorher: node netz/probe/vorschau.mjs fertig 8795
//   KNIPS_AUS=bilder node webseite/werkzeug/knips.mjs netz/probe/rauch.mjs
export default async s => {
  const A = process.env.SEITE || 'http://127.0.0.1:8795'; let schlecht = 0; const ok = (w, x) => { console.log((x ? 'ok      ' : 'FEHLER  ') + w); if (!x) schlecht++; };
  const da = async () => { for (let i = 0; i < 300; i++) { try { if (await s.js('document.documentElement.classList.contains("da") && !!window.kern')) return true; } catch { } await s.warte(200); } return false; };
  const takt = () => s.js('new Promise(r=>{let n=0,a=performance.now(),l=0,v=a;const f=t=>{l=Math.max(l,t-v);v=t;if(++n<90)requestAnimationFrame(f);else r([Math.round(90000/(performance.now()-a)),Math.round(l)])};requestAnimationFrame(f)})');
  await s.groesse(1366, 768); await s.geh(A + '/', 2500); await s.bild('start'); ok('Startseite', (await s.js('document.title')).length > 5); await s.geh(A + '/board', 1500); await s.bild('board');
  for (const [sprache, orte] of [['de', ['Instrumente', 'Looper', 'Studio', 'DJ-Set', 'Songs', 'Lernen']], ['en', ['Instrumente', 'Studio', 'DJ-Set', 'Lernen']]]) {
    const t0 = Date.now(); await s.geh(A + '/spielen/?sprache=' + sprache, 200); const ja = await da(); ok(`Spiel startet (${sprache}) nach ${((Date.now() - t0) / 1000).toFixed(1)} s`, ja); if (!ja) { await s.bild('haengt-' + sprache); break; }
    await s.warte(800); await s.klick(683, 700); await s.warte(1500);
    for (const o of orte) { const t = await s.js(`(()=>{const a=performance.now();kern.Sag("geh\\0${o}");return new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(Math.round(performance.now()-a)))))})()`); await s.warte(1200); const [bilder, laengstes] = await takt(); console.log(`        ${sprache} ${o}: ${t} ms bis zum Bild, ${bilder} Bilder je Sekunde, längstes ${laengstes} ms`); await s.bild(sprache + '-' + o); }
  }
  await s.groesse(667, 375, true, 2); const handyAb = Date.now(); await s.geh(A + '/spielen/?sprache=de', 200); ok('Spiel startet auf Handygröße', await da()); await s.warte(1200); await s.finger(333, 340); await s.warte(1500); await s.bild('handy');
  // Manches meldet sich erst nach einer halben Minute (Suche nach neuer Fassung, Offline-Vorrat). Auch danach muss es noch laufen
  await s.warte(Math.max(0, 38000 - (Date.now() - handyAb))); const lebt = await Promise.race([s.js('kern.Sag("geh\\0Lernen");new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(1))))'), s.warte(5000).then(() => 0)]); ok('Läuft nach über einer halben Minute noch', lebt === 1);
  // Verweigerte Dinge (Mikrofon, fehlendes Konto) sind keine Fehler, Ausnahmen schon
  const f = s.meldungen.filter(m => /^FEHLER|^error /.test(m)); for (const m of f.slice(0, 10)) console.log('        ' + m.slice(0, 600)); ok('Keine Ausnahme im Browser', !f.length); if (schlecht) throw new Error(schlecht + ' Prüfungen fehlgeschlagen');
};
