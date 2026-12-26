// Rechnet Aufträge mit dem Motor der Webfassung: node rechne.mjs auftrag.json   [{baenke:[[Nummer,Name]],plan:[...],bis,einst,o,aus}]
import fs from 'fs'; import { rechne } from '../rechner.js';
const D = new URL('../daten/', import.meta.url), hole = async (n, stueck) => { const b = new Uint8Array(fs.readFileSync(new URL(n, D))); if (stueck) stueck(b, b.length); return b; };
for (const a of JSON.parse(fs.readFileSync(process.argv[2]))) { const t = performance.now(), r = await rechne({ ...a, plan: Float64Array.from(a.plan) }, a.o || {}, '', null, hole); fs.writeFileSync(a.aus, Buffer.from(r.daten.buffer, r.daten.byteOffset, r.daten.byteLength)); console.log(JSON.stringify({ ms: Math.round(performance.now() - t), sekunden: a.bis / 48000, spitze: +r.spitze.toFixed(3) })); }
