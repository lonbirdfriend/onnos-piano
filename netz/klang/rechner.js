// Worker: rechnet eine Mitschrift schneller als in Echtzeit, mit demselben Motor wie live. Danach auf Wunsch der Begrenzer der Musikdatei und eine fertige WAV.
import { Synth, Bank } from './synth.js';
import { Lager, kurz } from './lager.js';
const RATE = 48000, HAPPEN = 4800;
// Wie Begrenzer.Rechne im Programm: Stücke zu 4800 Samples, zwei Kanäle verschachtelt
export function begrenze(st, spitze) {
  const DECKE = .93, B = 48, W = 6; if (spitze < 1e-6 || !st.length) return; const p = st.map(x => { let m = 0; for (const v of x) { const a = Math.abs(v); if (a > m) m = a; } return m; }).filter(x => x > spitze * .05).sort((a, b) => a - b), g = Math.min(3, Math.min(DECKE / p[Math.min(p.length - 1, Math.floor(p.length * 8 / 10))], 1.7 * DECKE / spitze)), je = Math.floor(st[0].length / 2 / B), n = st.length * je, b = new Float64Array(n);
  for (let i = 0; i < n; i++) { const x = st[Math.floor(i / je)], ab = i % je * B * 2; let m = 0; for (let j = 0; j < B * 2; j++) { const a = Math.abs(x[ab + j]); if (a > m) m = a; } b[i] = m * g > DECKE ? DECKE / (m * g) : 1; }
  const mi = new Float64Array(n); for (let i = 0; i < n; i++) { let q = 1; for (let j = Math.max(0, i - W); j <= Math.min(n - 1, i + W); j++) if (b[j] < q) q = b[j]; mi[i] = q; } let alt = 1; for (let i = 0; i < n; i++) alt = mi[i] = Math.min(mi[i], alt + (1 - alt) * .012 + .00005);
  const gl = new Float64Array(n); for (let i = 0; i < n; i++) { let q = 0, z = 0; for (let j = Math.max(0, i - W); j <= Math.min(n - 1, i + W); j++) { q += mi[j]; z++; } gl[i] = q / z; }
  for (let i = 0; i < n; i++) { const x = st[Math.floor(i / je)], ab = i % je * B * 2, v = gl[i], nx = i + 1 < n ? gl[i + 1] : v; for (let j = 0; j < B; j++) { const f = g * (v + (nx - v) * j / B); for (let c = 0; c < 2; c++) x[ab + 2 * j + c] = Math.max(-.955, Math.min(.955, x[ab + 2 * j + c] * f)); } }
}
export function wav(st, ausblenden) {
  const n = st.reduce((s, x) => s + x.length, 0), b = new Uint8Array(44 + 2 * n), v = new DataView(b.buffer), w = (p, t) => { for (let i = 0; i < 4; i++) b[p + i] = t.charCodeAt(i); }; w(0, 'RIFF'); v.setUint32(4, 36 + 2 * n, true); w(8, 'WAVE'); w(12, 'fmt '); v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 2, true); v.setUint32(24, RATE, true); v.setUint32(28, RATE * 4, true); v.setUint16(32, 4, true); v.setUint16(34, 16, true); w(36, 'data'); v.setUint32(40, 2 * n, true);
  const y = new Int16Array(b.buffer, 44); let p = 0; st.forEach((s, k) => { const rest = k - (st.length - 5); for (let i = 0; i < s.length; i++) y[p++] = Math.trunc(Math.max(-1, Math.min(1, s[i])) * 32767 * (ausblenden && rest >= 0 ? 1 - (rest + i / s.length) / 5 : 1)); }); return b;
}
// a: { baenke: [[Nummer, Name, Bytes|null]], einst, plan: Float64Array(6 je Ereignis: Sample, Art, Kanal, a, b, c), bis (Samples) }, o: { ausklang, begrenzer, wav }
export async function rechne(a, o, basis, stand, hole) {
  const s = new Synth({ ...a.einst, rate: RATE, warten: 0 }), nr = new Map(), lager = new Lager({ basis, hole, probe: (n, i, d) => s.setzeProbe(nr.get(n), i, d) }), art = new Map(); let fehler = null; lager.meldung = t => fehler = t;
  const namen = new Map(a.baenke.map(b => [b[0], b])); for (const [k, f, bytes] of a.baenke) if (bytes) { const b = Bank.ausDatei(bytes); if (b) s.setzeBank(k, b); }
  const p = a.plan; for (let i = 0; i < p.length; i += 6) if (p[i + 1] === 6) art.set(p[i + 3] + '|' + p[i + 4] + '|' + p[i + 5], [p[i + 3], p[i + 4], p[i + 5]]);
  // Nur die Proben auspacken, die in diesem Song wirklich vorkommen
  for (const [k, f, bytes] of a.baenke) if (!bytes) { const n = kurz(f); nr.set(n, k); s.setzeBank(k, (await lager.kopf(n)).bank); } lager.nur = new Map([...nr.keys()].map(n => [n, new Set()])); const wahl = new Map();
  for (let i = 0; i < p.length; i += 6) if (p[i + 1] === 6) { const b = namen.get(p[i + 3]); wahl.set(p[i + 2], b && !b[2] ? [kurz(b[1]), p[i + 4], p[i + 5]] : null); } else if (p[i + 1] === 1) { const w = wahl.get(p[i + 2]); if (w) for (const x of lager.baenke.get(w[0]).bank.zonen(w[1], w[2]) || []) if (p[i + 3] >= x.kl && p[i + 3] <= x.kh && p[i + 4] >= x.vl && p[i + 4] <= x.vh) lager.nur.get(w[0]).add(x.probe); }
  await Promise.all([...art.values()].map(async ([k, bank, prog]) => { const b = namen.get(k); if (b && !b[2]) await lager.preset(kurz(b[1]), bank, prog); })); if (fehler) throw new Error(fehler); if (stand) stand(.1);
  const st = []; let i = 0, t = 0, spitze = 0, still = 0, danach = 0; const L = new Float32Array(HAPPEN), R = new Float32Array(HAPPEN), bis = Math.max(1, a.bis);
  while (t < bis || o.ausklang && danach < 80 && still < 5) {
    let q = 0; while (q < HAPPEN) { while (i < p.length && p[i] <= t + q) { s.tu(p[i + 1], p[i + 2], p[i + 3], p[i + 4], p[i + 5]); i += 6; } const w = i < p.length ? Math.min(HAPPEN - q, Math.max(1, p[i] - t - q)) : HAPPEN - q; s.rechne(w, L, q, 1, R, q, 1); q += w; } t += HAPPEN;
    const x = new Float32Array(HAPPEN * 2); let laut = 0; for (let j = 0; j < HAPPEN; j++) { x[2 * j] = L[j]; x[2 * j + 1] = R[j]; const m = Math.max(Math.abs(L[j]), Math.abs(R[j])); if (m > laut) laut = m; } spitze = Math.max(spitze, laut); st.push(x); if (t >= bis) { danach++; still = laut < .004 ? still + 1 : 0; } if (stand && st.length % 20 === 0) { stand(.1 + .85 * Math.min(1, t / bis)); await 0; }
  }
  if (o.begrenzer) begrenze(st, spitze); if (o.wav) return { daten: wav(st, o.ausklang), spitze, sekunden: st.length / 10 }; const y = new Float32Array(st.length * HAPPEN * 2); st.forEach((x, k) => y.set(x, k * HAPPEN * 2)); return { daten: o.ausklang ? y : y.slice(0, 2 * a.bis), spitze, sekunden: st.length / 10 };
}
if (typeof WorkerGlobalScope !== 'undefined' && self instanceof WorkerGlobalScope) onmessage = async e => { const [id, a, o, basis] = e.data; try { const r = await rechne(a, o, basis, x => postMessage([id, 'stand', x])); postMessage([id, 'fertig', r], [r.daten.buffer]); } catch (x) { postMessage([id, 'fehler', String(x.message || x)]); } };
