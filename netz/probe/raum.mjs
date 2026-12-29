// Gegenstelle für den Selbsttest der Räume (quelltext/RaumProbe.cs, Gruppe „raumfunk“): passt das Verschlüsseln im Browser zu dem unter Windows?
//   node raum.mjs schloss <öffentlicher Schlüssel> <Schlüssel> <Kanal> <Rahmen>      eine Zeile JSON zurück
//   node raum.mjs echo <Seite> <Kanal> <Schlüssel>                                   hört am echten Dienst mit und antwortet einmal auf jede Nachricht, höchstens 12 Sekunden lang
import { gemeinsam, Leitung, oeffne, paar, schloss, verschliesse, von64, zu64 } from '../spielen/raum.js';
const [was, a, b, c, d] = process.argv.slice(2);
if (was === 'schloss') { const p = await paar(), g = await gemeinsam(p, a), s = await schloss(von64(b)), r = await oeffne([await schloss(new Uint8Array(32)), s], c, d); const eigen = await schloss(g), falsch = await oeffne([s], c + 'x', d), kaputt = await oeffne([s], c, d.slice(0, 60) + (d[60] === 'A' ? 'B' : 'A') + d.slice(61));
  console.log(JSON.stringify({ offen: p.offen, geheim: zu64(g), text: r && r.t, nichts: !falsch && !kaputt, rahmen: await verschliesse(eigen, c, 'Grüße aus dem Browser \u0001 🎹 ' + 'x'.repeat(40000)) })); }
else if (was === 'echo') { const e = await (await fetch(a + '/konto/einstellungen.json')).json(); const l = new Leitung(e.adresse, e.schluessel, (art, ...x) => { if (art === 'lage' && x[0]) l.sende(b, c, 'da'); if (art === 'kommt' && !x[2].startsWith('echo')) l.sende(b, c, 'echo ' + x[2]); }); l.auf(b, c); setTimeout(() => { l.schluss(); setTimeout(() => process.exit(), 600); }, 12000); }
