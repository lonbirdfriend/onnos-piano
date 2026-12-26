// Rechenlast: node last.mjs. Echtzeitfaktor des Motors bei 64 und 200 klingenden Stimmen, ein Faden, mit Hall, Chorus und Tiefpass
import fs from 'fs'; import { Synth } from '../synth.js'; import { Lager } from '../lager.js';
const D = new URL('../daten/', import.meta.url), hole = async (n, st) => { const b = new Uint8Array(fs.readFileSync(new URL(n, D))); if (st) st(b, b.length); return b; };
for (const [name, bank, prog] of [['fluegel', 0, 0], ['GeneralUser-GS', 0, 48], ['kirchenorgel', 0, 0]]) for (const ziel of [64, 200]) {
  const s = new Synth({ kanaele: 224, laut: .1, rate: 48000 }), l = new Lager({ hole, probe: (n, i, d) => s.setzeProbe(1, i, d) }); s.setzeBank(1, (await l.kopf(name)).bank); await l.preset(name, bank, prog);
  for (let k = 0; k < 16; k++) { s.programm(k, 1, bank, prog); s.cc(k, 91, 50); s.cc(k, 93, 30); s.cc(k, 64, 127); } let k = 0, t = 40; const L = new Float32Array(128), R = new Float32Array(128); while (s.stimmen.length < ziel) { s.an(k, t, 100); if (++t > 80) { t = 40; k++; } } s.rechne(128, L, 0, 1, R, 0, 1); const vor = s.stimmen.length;
  for (let i = 0; i < 1500; i++) s.rechne(128, L, 0, 1, R, 0, 1); let max = 0, n = 1500, t0 = performance.now(); for (let i = 0; i < n; i++) { const a = performance.now(); s.rechne(128, L, 0, 1, R, 0, 1); max = Math.max(max, performance.now() - a); } const ms = performance.now() - t0; console.log(name.padEnd(16), vor, 'bis', s.stimmen.length, 'Stimmen: Echtzeit x' + (n * 128 / 48000 * 1000 / ms).toFixed(1), 'Auslastung ' + (ms / (n * 128 / 48) * 100).toFixed(1) + ' %', 'längster Block ' + max.toFixed(2) + ' ms (Frist 2,67)');
}
process.exit(0);
