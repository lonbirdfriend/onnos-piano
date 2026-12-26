// Klangmotor für Onnos Klavier im Browser: spielt SoundFonts nach der veröffentlichten Beschreibung „SoundFont Technical Specification 2.01“.
// Eigene Arbeit, kein Quelltext aus FluidSynth. Wo die Norm Spielraum lässt (Dämpfung, Pegel, Hall, Chorus), sind die Werte so gewählt, dass es klingt
// wie das Windows-Programm; dazu wurde gemessen, was dort herauskommt (netz/klang/pruefung).
// Diese eine Datei läuft an drei Stellen: als AudioWorklet (live), in rechner.js (Export im Worker) und direkt per import (Rechnen ohne Lautsprecher).
export const BLOCK = 64, ART = { AN: 1, AUS: 2, CC: 3, GEN: 4, BIEGE: 5, PROGRAMM: 6, ALLES_AUS: 7, ALLES_STILL: 8, LAUT: 9, FILTER: 10 };
const GEN = 63, STUMM_DB = 96, VORGABE = new Float64Array(GEN); for (const [n, w] of [[8, 13500], [21, -12000], [23, -12000], [25, -12000], [26, -12000], [27, -12000], [28, -12000], [30, -12000], [33, -12000], [34, -12000], [35, -12000], [36, -12000], [38, -12000], [46, -1], [47, -1], [56, 100], [58, -1]]) VORGABE[n] = w;
const N = 1 / 32768, zweiHoch = x => Math.pow(2, x), klemm = (x, a, b) => x < a ? a : x > b ? b : x, sek = tc => tc <= -32768 ? 0 : zweiHoch(tc / 1200), hertz = ct => 8.175798915643707 * zweiHoch(ct / 1200);
const nurInstrument = n => n <= 4 || n === 12 || n === 45 || n === 46 || n === 47 || n === 50 || n === 54 || n === 57 || n === 58;
// Die zehn Modulatoren, die ohne eigene Angabe gelten (Norm 8.4). Anschlag auf Filter fehlt mit Absicht: Das Programm spielt auch ohne ihn. Ziel 59 = Tonhöhe
const VORGABE_MODS = [[0x0502, 0, 48, 960], [0x000D, 0, 6, 50], [0x0081, 0, 6, 50], [0x0587, 0, 48, 960], [0x028A, 0, 17, 500], [0x058B, 0, 48, 960], [0x00DB, 0, 16, 200], [0x00DD, 0, 15, 200], [0x020E, 0x0010, 59, 12700]].map(m => ({ q: m[0], q2: m[1], ziel: m[2], menge: m[3], um: 0 }));

// ---------- SoundFont: Verzeichnis lesen, Zonen zusammenlegen ----------
// Eine Probe: d = Int16Array, n = Länge, da = wie viel davon schon da ist
export class Bank {
  constructor(pdta, proben) { // pdta: die Tafeln der Datei ab „phdr“. proben: null = Orte stehen in shdr (bei zerlegten Klängen zählt die Schleife ab Probenanfang)
    this.v = new DataView(pdta.buffer, pdta.byteOffset, pdta.byteLength); this.t = {}; for (let p = 0; p + 8 <= pdta.length;) { const n = this.v.getUint32(p + 4, true); this.t[String.fromCharCode(pdta[p], pdta[p + 1], pdta[p + 2], pdta[p + 3])] = [p + 8, n]; p += 8 + n + (n & 1); }
    this.proben = []; const [sh, sn] = this.t.shdr; for (let i = 0; i < Math.floor(sn / 46) - 1; i++) { const q = sh + 46 * i, a = this.v.getUint32(q + 20, true), z = proben ? proben[i] : null, n = z ? z : this.v.getUint32(q + 24, true) - a, ab = z != null ? 0 : a; this.proben.push({ ab: a, n, ls: this.v.getUint32(q + 28, true) - ab, le: this.v.getUint32(q + 32, true) - ab, rate: this.v.getUint32(q + 36, true) || 44100, taste: pdta[q + 40] > 127 ? 60 : pdta[q + 40], korr: this.v.getInt8(q + 41), d: null, da: 0 }); }
    this.presets = new Map(); const [ph, pn] = this.t.phdr; for (let i = 0; i < Math.floor(pn / 38) - 1; i++) { const k = this.w('phdr', 38, i, 22) << 8 | this.w('phdr', 38, i, 20); if (!this.presets.has(k)) this.presets.set(k, { nr: i, zonen: null }); }
  }
  // Eine ganze SF2-Datei aus dem Speicher
  static ausDatei(b) {
    const v = new DataView(b.buffer, b.byteOffset, b.byteLength), w = p => String.fromCharCode(b[p], b[p + 1], b[p + 2], b[p + 3]); if (b.length < 40 || w(0) !== 'RIFF' || w(8) !== 'sfbk') return null; let pdta = null, smpl = null;
    for (let p = 12; p + 12 <= b.length;) { const n = v.getUint32(p + 4, true), a = w(p + 8); if (w(p) === 'LIST') { if (a === 'pdta') pdta = b.slice(p + 12, p + 8 + n); else if (a === 'sdta') for (let q = p + 12; q + 8 <= p + 8 + n;) { const m = v.getUint32(q + 4, true); if (w(q) === 'smpl') smpl = [q + 8, m]; q += 8 + m + (m & 1); } } p += 8 + n + (n & 1); }
    if (!pdta || !smpl) return null; const s = new Bank(pdta, null), a = b.slice(smpl[0], smpl[0] + (smpl[1] & ~1)), alle = new Int16Array(a.buffer); for (const x of s.proben) { x.d = alle.subarray(x.ab, x.ab + x.n); x.n = x.da = x.d.length; } return s;
  }
  w(t, gr, i, o) { return this.v.getUint16(this.t[t][0] + gr * i + o, true); }
  s(t, gr, i, o) { return this.v.getInt16(this.t[t][0] + gr * i + o, true); }
  liesZonen(bag, gen, mod, ziel, a, e) {
    let allg = { g: new Map(), m: [] }; const l = [];
    for (let j = a; j < e; j++) { const g = new Map(), m = []; let weg = -1; for (let k = this.w(bag, 4, j, 0), n = this.w(bag, 4, j + 1, 0); k < n; k++) { const o = this.w(gen, 4, k, 0); if (o === ziel) { weg = this.w(gen, 4, k, 2); break; } g.set(o, o === 43 || o === 44 ? this.w(gen, 4, k, 2) : this.s(gen, 4, k, 2)); }
      for (let k = this.w(bag, 4, j, 2), n = this.w(bag, 4, j + 1, 2); k < n; k++) { const x = { q: this.w(mod, 10, k, 0), ziel: this.w(mod, 10, k, 2), menge: this.s(mod, 10, k, 4), q2: this.w(mod, 10, k, 6), um: this.w(mod, 10, k, 8) }; if (x.ziel < 59 && !((x.q & 0x80) === 0 && (x.q & 0x7F) === 127)) m.push(x); }
      if (weg < 0) { if (j === a) allg = { g, m }; } else l.push({ g, m, weg }); }
    return { allg, l };
  }
  // Alle Zonen eines Presets, fertig verrechnet: Werte aus dem Instrument ersetzen die Vorgabe, Werte aus dem Preset kommen dazu
  zonen(bank, prog) {
    const p = this.presets.get(bank << 8 | prog); if (!p) return null; if (p.zonen) return p.zonen; const aus = [], gleich = (x, y) => x.q === y.q && x.q2 === y.q2 && x.ziel === y.ziel && x.um === y.um;
    const P = this.liesZonen('pbag', 'pgen', 'pmod', 41, this.w('phdr', 38, p.nr, 24), this.w('phdr', 38, p.nr + 1, 24)); for (const z of P.l) {
      const pg = new Map([...P.allg.g, ...z.g]), pm = [...z.m, ...P.allg.m.filter(x => !z.m.some(y => gleich(x, y)))], I = this.liesZonen('ibag', 'igen', 'imod', 53, this.w('inst', 22, z.weg, 20), this.w('inst', 22, z.weg + 1, 20)), von = (m, n) => m.has(n) ? m.get(n) : 0x7F00;
      for (const y of I.l) { const ig = new Map([...I.allg.g, ...y.g]), k = von(ig, 43), pk = von(pg, 43), v = von(ig, 44), pv = von(pg, 44), r = { kl: Math.max(k & 255, pk & 255), kh: Math.min(k >> 8, pk >> 8), vl: Math.max(v & 255, pv & 255), vh: Math.min(v >> 8, pv >> 8), probe: y.weg, gen: Float64Array.from(VORGABE), mods: VORGABE_MODS.map(x => ({ ...x })) }; if (r.kl > r.kh || r.vl > r.vh || !this.proben[y.weg]) continue;
        for (const [n, w] of ig) if (n < 59 && n !== 43 && n !== 44) r.gen[n] = w; for (const [n, w] of pg) if (n < 59 && n !== 43 && n !== 44 && !nurInstrument(n)) r.gen[n] += w;
        for (const x of [...y.m, ...I.allg.m.filter(a => !y.m.some(b => gleich(a, b)))]) { const da = r.mods.find(b => gleich(x, b)); if (da) da.menge = x.menge; else r.mods.push({ ...x }); } for (const x of pm) { const da = r.mods.find(b => gleich(x, b)); if (da) da.menge += x.menge; else r.mods.push({ ...x }); }
        r.mods = r.mods.filter(x => x.menge !== 0); r.gen[48] *= .4; /* Dämpfung aus der Datei zählt wie bei den Karten von damals nur zu 40 % */ aus.push(r); } }
    return p.zonen = aus;
  }
}

// ---------- Modulatoren: Verlauf der Quelle (Norm 8.2) ----------
const konkav = x => x >= 1 ? 1 : x <= 0 ? 0 : Math.min(1, -400 / 960 * Math.log10(1 - x));
function quelle(q, k, taste, wucht) {
  const nr = q & 127; let w, bis = 128; if (q & 128) w = k.cc[nr]; else switch (nr) { case 0: return 1; case 2: w = wucht; break; case 3: w = taste; break; case 13: w = k.druck; break; case 14: w = k.biege; bis = 16384; break; case 16: w = 2; break; default: return 0; }
  const art = q >> 10, bi = q & 0x200, um = q & 0x100; if (art === 3) { const an = w >= bis / 2; return bi ? (an !== !!um ? 1 : -1) : an !== !!um ? 1 : 0; }
  // Gemessen: gerade Quellen durch 128, gebogene durch 127, und ganz oben ist bei 127/128 Schluss
  const o = bis - 1; if (nr === 16 && !(q & 128)) return w / 127; const u = um ? o - w : w, oben = o / bis; if (u >= o) return oben;
  if (!bi) { const x = u / o; return Math.min(oben, art === 1 ? konkav(x) : art === 2 ? 1 - konkav(1 - x) : u / bis); }
  const m = 2 * u - bis; if (art === 0) return m / bis; const b = Math.min(1, Math.abs(m) / o); return Math.sign(m) * (art === 1 ? konkav(b) : 1 - konkav(1 - b));
}

// Dämpfung in ganzen Centibel, wie gemessen
const LEISER = Float64Array.from({ length: 4096 }, (_, i) => Math.pow(10, -i / 200)), leiser = cb => { const i = Math.floor(cb + 1e-6); return i >= 0 && i < 4096 ? LEISER[i] : Math.pow(10, -i / 200); };

// ---------- Eine Stimme ----------
class Stimme {
  constructor() { this.an = false; this.g = new Float64Array(GEN); this.nr = 0; this.k = null; this.z = null; this.p = null; this.d = null; this.taste = this.wucht = this.ton = 0; this.los = false; this.pedal = false; this.alter = 0; this.pos = 0; this.weit = 0; this.lief = false; this.amp = this.L = this.R = this.H = this.C = 0; this.st = 0; this.env = 0; this.rest = 0; this.mst = 0; this.menv = 0; this.mrest = 0; this.t1 = this.f1 = this.t2 = this.f2 = 0; this.x1 = this.x2 = this.y1 = this.y2 = 0; this.b0 = this.b1 = this.a1 = this.a2 = 0; this.frei = 0; this.fc = -1; this.q = 0; this.hoch = false; this.h1 = this.h2 = 0; this.hb0 = this.hb1 = this.ha1 = this.ha2 = 0; this.hfc = -1; this.spaet = -1; this.kurz = 0; this.schnitt = 0; this.wuergt = false;
    this.daempf = this.tonhoehe = this.fcGrund = this.zPan = this.zHall = this.zChor = this.mHoehe = this.mFilter = this.vHoehe = this.lHoehe = this.lFilter = this.lLaut = 0; this.vA = this.vD = this.vS = this.vR = this.mA = this.mD = this.mS = this.mR = this.vWarte = this.vHalt = this.mWarte = this.mHalt = 0; this.s1 = this.s2 = 0; this.schleife = 0; this.anf = this.end = this.ls = this.le = 0; this.je = 1; this.klasse = 0; this.cent = NaN; this.mal = 1; this.duerr = 0; }
}

// ---------- Hall: acht Verzögerungen, über eine Spiegelung miteinander verkoppelt, ein sanfter Tiefpass in jedem Weg ----------
class Hall {
  constructor(rate) { const f = rate / 48000; this.n = [1511, 1627, 1753, 1871, 1999, 2129, 2269, 2411].map(x => Math.round(x * f)); this.gr = 4096; this.m = this.gr - 1; while (this.gr < 2600 * f) { this.gr *= 2; this.m = this.gr - 1; } this.b = this.n.map(() => new Float32Array(this.gr)); this.y = new Float64Array(8); this.p = 0; this.ruhe = 1e9; this.ph = 0; this.dph = 2 * Math.PI * .9 / rate * BLOCK;
    const rt = 2.68, hf = 2.45; this.g = this.n.map(d => Math.pow(10, -3 * d / (rt * rate))); this.a = this.n.map((d, i) => { const r = Math.pow(10, -3 * d / (hf * rate)) / this.g[i]; return (1 - r) / (1 + r); }); /* Tiefpass (1-a)/(1-a/z): unten 1, ganz oben r */ this.st = 1; this.ein = .156; this.x = new Float32Array(this.gr); this.frueh = 1; this.f = this.g.map(q => q * this.frueh); this.breit = .1; }
  rechne(x, L, R, laut) {
    let s = 0; for (let i = 0; i < BLOCK; i++) s += Math.abs(x[i]); if (s < 1e-9) { if (this.ruhe > 48000 * 9 / BLOCK) return; this.ruhe++; } else this.ruhe = 0; const { b, n, y, g, a, m } = this, X = this.x, [f0, f1, f2, f3, f4, f5, f6, f7] = this.f, e = this.ein * laut; let p = this.p; this.ph += this.dph; const w0 = 6 * (1 + Math.sin(this.ph)), w1 = 6 * (1 + Math.cos(this.ph)), alt0 = this.w0 === undefined ? w0 : this.w0, alt1 = this.w1 === undefined ? w1 : this.w1; this.w0 = w0; this.w1 = w1;
    for (let i = 0; i < BLOCK; i++, p = p + 1 & m) {
      const t = i / BLOCK; let sum = 0; for (let j = 0; j < 8; j++) { let v; const q = p - n[j]; if (j < 2) { const o = j ? alt1 + (w1 - alt1) * t : alt0 + (w0 - alt0) * t, oi = o | 0, of = o - oi; v = b[j][q - oi & m] * (1 - of) + b[j][q - oi - 1 & m] * of; } else v = b[j][q & m]; v = y[j] = v * g[j] * (1 - a[j]) + y[j] * a[j] + 1e-20; sum += v; }
      sum *= .25; const q = x[i]; X[p] = q; for (let j = 0; j < 8; j++) b[j][p] = y[j] - sum + q;
      const h0 = X[p - n[0] & m] * f0, h1 = X[p - n[1] & m] * f1, h2 = X[p - n[2] & m] * f2, h3 = X[p - n[3] & m] * f3, h4 = X[p - n[4] & m] * f4, h5 = X[p - n[5] & m] * f5, h6 = X[p - n[6] & m] * f6, h7 = X[p - n[7] & m] * f7; // Das erste Echo jeder Strecke bleibt leise, der Hall wächst erst an
      const y0 = y[0] - h0, y1 = y[1] - h1, y2 = y[2] - h2, y3 = y[3] - h3, y4 = y[4] - h4, y5 = y[5] - h5, y6 = y[6] - h6, y7 = y[7] - h7, l = y0 + y1 - y2 + y3 - y4 - y5 + y6 - y7, r = y0 - y1 + y2 + y3 - y4 + y5 - y6 - y7; L[i] += e * (l + this.breit * r); R[i] += e * (r + this.breit * l);
    } this.p = p; }
}
// ---------- Chorus: drei Wege, die sich langsam verschieben, zwei davon gegenläufig auf den Seiten ----------
class Chor {
  constructor(rate) { this.b = new Float32Array(1024); this.p = 0; this.ph = 0; this.dph = 2 * Math.PI * .2 / rate; this.mitte = 103.05 * rate / 48000; this.hub = 101.9 * rate / 48000; this.s = this.ab(0); this.ruhe = 1e9; }
  ab(ph) { return [-60, 180, 60].map(g => this.mitte + this.hub * Math.sin(ph + g * Math.PI / 180)); }
  rechne(x, L, R, laut) {
    let s = 0; for (let i = 0; i < BLOCK; i++) s += Math.abs(x[i]); if (s < 1e-9) { if (this.ruhe > 8) { this.ph += this.dph * BLOCK; this.s = this.ab(this.ph); return; } this.ruhe++; } else this.ruhe = 0; const b = this.b, alt = this.s; this.ph += this.dph * BLOCK; const neu = this.s = this.ab(this.ph); let p = this.p, d0 = alt[0], d1 = alt[1], d2 = alt[2]; const e0 = (neu[0] - d0) / BLOCK, e1 = (neu[1] - d1) / BLOCK, e2 = (neu[2] - d2) / BLOCK, gross = 1.107 * laut, klein = -.8915 * laut, mitte = .215 * laut;
    // Vier Punkte je Weg: gerade Linien dazwischen nähmen die Höhen weg
    const hol = (d, p) => { const i = d | 0, f = d - i, a = b[p - i + 1 & 1023], c = b[p - i & 1023], e = b[p - i - 1 & 1023], g = b[p - i - 2 & 1023]; return c + .5 * f * (e - a + f * (2 * a - 5 * c + 4 * e - g + f * (3 * (c - e) + g - a))); };
    for (let i = 0; i < BLOCK; i++) { b[p] = x[i]; const a = hol(d0, p), c = hol(d1, p), m = hol(d2, p) * mitte; L[i] += a * klein + c * gross + m; R[i] += a * gross + c * klein + m; d0 += e0; d1 += e1; d2 += e2; p = p + 1 & 1023; } this.p = p; }
}

// ---------- Der Motor ----------
export class Synth {
  constructor(o = {}) {
    this.rate = o.rate || 48000; this.laut = o.laut === undefined ? .6 : o.laut; this.lautSoll = this.laut; this.zeit = 0; this.warteMax = Math.round((o.warten === undefined ? .15 : o.warten) * this.rate); this.meldet = null; // meldet(bank, probe): Diese Probe fehlt gerade
    this.kanaele = []; for (let i = 0; i < (o.kanaele || 224); i++) this.kanaele.push(this.neuerKanal(i)); this.hoechst = o.stimmen || 256; this.vorrat = []; for (let i = 0; i < this.hoechst + 48; i++) this.vorrat.push(new Stimme()); this.stimmen = []; this.nr = 0; this.wartend = [];
    this.baenke = new Map(); this.plan = []; this.L = new Float32Array(BLOCK); this.R = new Float32Array(BLOCK); this.H = new Float32Array(BLOCK); this.C = new Float32Array(BLOCK); this.T = new Float64Array(BLOCK); this.ort = BLOCK; this.hall = new Hall(this.rate); this.chor = new Chor(this.rate); this.hallAn = o.hall !== false; this.chorAn = o.chor !== false; this.filter2 = 0;
    this.pan = new Float64Array(1002); for (let i = 0; i < 1002; i++) this.pan[i] = Math.sin(Math.min(1000, i) / 1000 * Math.PI / 2); this.fMax = .45 * this.rate; this.verdraengt = 0; this.verworfen = 0;
  }
  neuerKanal(nr) { const k = { nr, cc: new Float64Array(128), biege: 8192, druck: 0, gen: new Float64Array(GEN), bank: null, zonen: null, bankNr: -1, b: 0, p: 0 }; k.cc[7] = 100; k.cc[10] = 64; k.cc[11] = 127; return k; }

  // ---------- Klänge ----------
  setzeBank(nr, bank) { this.baenke.set(nr, bank); for (const k of this.kanaele) if (k.bankNr === nr) this.programm(k.nr, nr, k.b, k.p); }
  vergissBank(nr) { this.baenke.delete(nr); for (const k of this.kanaele) if (k.bankNr === nr) { k.zonen = null; k.bank = null; } for (const w of this.wartend) if (!w.k.zonen) w.fehlt = null; }
  setzeProbe(nr, i, d) { const b = this.baenke.get(nr), p = b && b.proben[i]; if (!p) return; if (d === null) { p.d = null; p.da = 0; return; } if (d.length < p.da) return; p.d = d; p.da = d.length; for (const v of this.stimmen) if (v.an && v.p === p) v.d = d; }
  // Bank noch nicht da: Der Kanal merkt sich den Wunsch, setzeBank löst ihn ein
  programm(k, nr, bank, prog) { const c = this.kanaele[k]; if (!c) return -1; c.bankNr = nr; c.b = bank; c.p = prog; const b = this.baenke.get(nr); if (!b) { c.bank = null; c.zonen = null; return 0; } const z = b.zonen(bank, prog); if (!z) return -1; if (c.zonen !== z) for (const w of this.wartend) if (w.k === c) w.fehlt = null; /* wer noch wartet, spielt mit dem neuen Klang */ c.bank = b; c.zonen = z; return 0; }
  // Welche Proben braucht dieser Ton?
  static proben(zonen, t, v) { return zonen.filter(z => t >= z.kl && t <= z.kh && v >= z.vl && v <= z.vh).map(z => z.probe); }

  // ---------- Ereignisse. zeit in Samples seit Beginn, -1 = sofort ----------
  // Was schon fällig ist, kommt vorher dran: Sonst überholte ein Aus, das genau jetzt eintrifft, das An, das auf den nächsten Block wartet
  ereignis(zeit, art, k, a, b, c) { if (!(zeit > this.zeit)) { this.faellig(); this.tu(art, k, a, b, c); return; } const p = this.plan; let i = p.length; while (i > 0 && p[i - 1].zeit > zeit) i--; p.splice(i, 0, { zeit, art, k, a, b, c }); }
  faellig() { const p = this.plan; let n = 0; while (n < p.length && p[n].zeit <= this.zeit) n++; if (n) for (const e of p.splice(0, n)) this.tu(e.art, e.k, e.a, e.b, e.c); }
  tu(art, k, a = 0, b = 0, c = 0) { if (!Number.isFinite(a + b + c)) return; switch (art) { case 1: this.an(k, a, b); break; case 2: this.aus(k, a); break; case 3: this.cc(k, a, b); break; case 4: this.formen(k, a, b); break; case 5: this.biege(k, a); break; case 6: this.programm(k, a, b, c); break; case 7: this.allesAus(k); break; case 8: this.allesStill(k); break; case 9: this.lautSoll = a; break; case 10: this.filter2 = a; } }
  an(kn, t, w) {
    const k = this.kanaele[kn]; if (!k || t < 0 || t > 127) return -1; if (w <= 0) return this.aus(kn, t); for (const v of this.stimmen) if (v.an && v.k === k && v.taste === t && !v.los) this.lasse(v); if (!k.zonen) { if (k.bankNr >= 0 && !this.baenke.has(k.bankNr)) this.wartend.push({ k, t, w, seit: this.zeit, aus: -1, fehlt: null }); return 0; }
    const z = k.zonen.filter(z => t >= z.kl && t <= z.kh && w >= z.vl && w <= z.vh), fehlt = z.filter(x => !this.reicht(k.bank.proben[x.probe])); if (fehlt.length) { if (this.meldet) for (const x of fehlt) this.meldet(k.bankNr, x.probe); this.wartend.push({ k, t, w, seit: this.zeit, aus: -1, fehlt }); return 0; }
    this.beginne(k, z, t, w); return 0;
  }
  reicht(p) { return p.da >= p.n || p.da > 8000; }
  beginne(k, zonen, t, w) { const neu = ++this.nr; for (const z of zonen) this.stimme(k, z, t, w, neu); }
  stimme(k, z, t, w, nr) {
    const p = k.bank.proben[z.probe]; if (!p.d || p.n < 4) return; let v = null; for (const x of this.vorrat) if (!x.an) { v = x; break; } if (!v) return; if (this.stimmen.length >= this.hoechst) this.verdraenge(nr); /* erst nachsehen, dann verdrängen: Sonst löschte ein Schwall von Tönen alles aus, auch sich selbst */
    v.an = true; v.nr = nr; v.k = k; v.z = z; v.p = p; v.d = p.d; v.taste = t; v.ton = z.gen[46] >= 0 ? z.gen[46] : t; v.wucht = z.gen[47] > 0 ? z.gen[47] : w; v.los = v.pedal = v.lief = v.wuergt = false; v.alter = 0; v.amp = 0; v.st = v.mst = 0; v.env = v.menv = 0; v.f1 = v.f2 = 0; v.r1 = v.r2 = 1; v.x1 = v.x2 = v.h1 = v.h2 = 0; v.fc = v.hfc = -1; v.spaet = -1; v.schnitt = 0; v.duerr = 0; v.frisch = true; if (p.da < p.n && this.meldet) this.meldet(k.bankNr, z.probe);
    this.stelle(v); v.pos = v.anf; v.rest = v.vWarte; v.mrest = v.mWarte; v.klasse = v.g[57]; if (v.klasse) for (const x of this.stimmen) if (x.an && x.k === k && x.klasse === v.klasse && x.nr !== nr) { x.klasse = 0; x.schnitt = -2000; this.stelle(x); if (!x.los) this.lasse(x, true); } this.stimmen.push(v);
  }
  // Volles Haus: Zuerst gehen losgelassene leise Stimmen, dann die leisesten alten
  verdraenge(nr) { let best = null, wert = 1e9; for (const v of this.stimmen) { if (v.nr === nr || v.wuergt) continue; const w = v.amp * (v.los ? .2 : 1) + (v.alter < 4800 ? .5 : 0); if (w < wert) { wert = w; best = v; } } if (best) { best.wuergt = true; this.verdraengt++; } }
  aus(kn, t) { const k = this.kanaele[kn]; if (!k) return -1; for (const w of this.wartend) if (w.k === k && w.t === t && w.aus < 0) w.aus = this.zeit; for (const v of this.stimmen) if (v.an && v.k === k && v.taste === t && !v.los && !v.pedal) { if (k.cc[64] >= 64) v.pedal = true; else this.lasse(v); } return 0; }
  lasse(v, sofort) { if (!sofort && v.alter < this.rate / 100) { v.spaet = Math.round(this.rate / 100); v.pedal = false; return; } if (v.st === 1) { const a = v.env; v.env = a > 1e-5 ? klemm(1 + 20 * Math.log10(a) / STUMM_DB, 0, 1) : 0; } if (v.mst === 1) v.menv = konvex(v.menv); v.los = true; v.pedal = false; v.st = v.mst = 5; }
  cc(kn, n, w) { const k = this.kanaele[kn]; if (!k) return -1; k.cc[n] = w; if (n === 64) { if (w < 64) for (const v of this.stimmen) if (v.an && v.k === k && v.pedal && !v.los) this.lasse(v); } else if (n === 120) this.allesStill(kn); else if (n === 123) this.allesAus(kn); for (const v of this.stimmen) if (v.an && v.k === k) this.stelle(v); return 0; }
  biege(kn, w) { const k = this.kanaele[kn]; if (!k) return -1; k.biege = w; for (const v of this.stimmen) if (v.an && v.k === k) this.stelle(v); return 0; }
  formen(kn, n, w) { const k = this.kanaele[kn]; if (!k || n < 0 || n >= GEN) return -1; k.gen[n] = w; if (n > 0 && n !== 4 && n !== 34) for (const v of this.stimmen) if (v.an && v.k === k) this.stelle(v); return 0; }
  allesAus(kn) { this.wartend = this.wartend.filter(w => kn >= 0 && w.k.nr !== kn); for (const v of this.stimmen) if (v.an && (kn < 0 || v.k.nr === kn) && !v.los) this.lasse(v); return 0; }
  allesStill(kn) { this.wartend = this.wartend.filter(w => kn >= 0 && w.k.nr !== kn); for (const v of this.stimmen) if (v.an && (kn < 0 || v.k.nr === kn)) v.wuergt = true; return 0; }

  // ---------- Aus Generatoren, Modulatoren und Reglern werden Zahlen ----------
  stelle(v) {
    const g = v.g, zg = v.z.gen, kg = v.k.gen, m = v.z.mods, je = BLOCK / this.rate; for (let i = 0; i < GEN; i++) g[i] = zg[i] + kg[i]; g[59] = 0; for (let i = 0; i < m.length; i++) { const x = m[i]; let w = quelle(x.q, v.k, v.ton, v.wucht); if (w !== 0) { if (x.q2) w *= quelle(x.q2, v.k, v.ton, v.wucht); w *= x.menge; g[x.ziel] += x.um === 2 ? Math.abs(w) : w; } }
    const p = v.p; v.daempf = Math.floor(klemm(g[48], 0, 1440)); const grund = zg[58] >= 0 ? zg[58] : p.taste; v.tonhoehe = grund * 100 + g[56] * (v.ton - grund) + g[51] * 100 + g[52] + g[59]; v.je = p.rate / this.rate * zweiHoch((p.korr - grund * 100) / 1200);
    v.fcGrund = g[8]; const q = klemm(g[9], 0, 960); if (q !== v.q || v.fc < 0) { v.q = q; v.qLin = Math.pow(10, (q / 10 - 3.01) / 20); v.qGain = 1 / Math.sqrt(v.qLin); v.fc = -1; } v.zPan = klemm(g[17], -500, 500); v.zHall = klemm(g[16], 0, 1000) / 1000; v.zChor = klemm(g[15], 0, 1000) / 1000;
    v.lHoehe = klemm(g[5], -12000, 12000); v.vHoehe = klemm(g[6], -12000, 12000); v.mHoehe = klemm(g[7], -12000, 12000); v.lFilter = klemm(g[10], -12000, 12000); v.mFilter = klemm(g[11], -12000, 12000); v.lLaut = klemm(g[13], -960, 960); v.t1 = g[21] <= -12000 ? 0 : sek(klemm(g[21], -12000, 5000)) * this.rate; v.t2 = g[23] <= -12000 ? 0 : sek(klemm(g[23], -12000, 5000)) * this.rate; v.s1 = 4 * hertz(klemm(g[22], -16000, 4500)) * je; v.s2 = 4 * hertz(klemm(g[24], -16000, 4500)) * je;
    /* Gemessen: Hüllkurven zählen ganze Blöcke. Verzögerung abgeschnitten, Halten und Abfall gerundet, Anstieg und Loslassen angefangen */ const zt = 60 - v.ton, d = (x, o) => sek(klemm(x, -12000, o)) / je, auf = x => 1 / (1 + Math.trunc(x)), rund = x => 1 / Math.max(1, Math.round(x)); v.vWarte = Math.trunc(d(g[33], 5000)); v.vA = auf(d(g[34], 8000)); v.vHalt = Math.round(d(g[35] + zt * g[39], 5000)); v.vD = rund(d(g[36] + zt * g[40], 8000)); v.vS = 1 - klemm(g[37], 0, 1000) / 1000; v.vR = auf(sek(klemm(v.schnitt || g[38], -7200, 8000)) / je);
    v.mWarte = Math.trunc(d(g[25], 5000)); v.mA = auf(d(g[26], 8000)); v.mHalt = Math.round(d(g[27] + zt * g[31], 5000)); v.mD = rund(d(g[28] + zt * g[32], 8000)); v.mS = 1 - klemm(g[29], 0, 1000) / 1000; v.mR = auf(d(v.schnitt || g[30], 8000));
    v.schleife = zg[54] & 3; if (v.schleife === 2) v.schleife = 0; if (v.alter === 0) { const w = (a, b) => Math.trunc(g[a]) + 32768 * Math.trunc(g[b]); v.anf = klemm(w(0, 4), 0, p.n - 4); v.end = klemm(p.n + w(1, 12), v.anf + 2, p.n); v.ls = klemm(p.ls + w(2, 45), 0, p.n - 2); v.le = klemm(p.le + w(3, 50), v.ls, p.n); if (v.le - v.ls < 2) v.schleife = 0; }
    const hf = this.filter2 && g[62] > 0 ? klemm(hertz(g[61]), 5, this.fMax) : 0; if (hf !== v.hfRoh || v.hfc < 0) { v.hfRoh = hf; v.hfc = hf; if (hf) { const ql = Math.pow(10, (g[62] / 10 - 3.01) / 20), o = 2 * Math.PI * hf / this.rate, c = Math.cos(o), al = Math.sin(o) / (2 * ql), a0 = 1 / (1 + al); v.hb0 = (1 + c) / 2 * a0 / Math.sqrt(ql); v.ha1 = -2 * c * a0; v.ha2 = (1 - al) * a0; } }
  }

  // ---------- Rechnen ----------
  schnell(v, d, pos, je, a, da) {
    const L = this.L, R = this.R, b0 = v.b0, a1 = v.a1, a2 = v.a2, zl = v.L, zr = v.R; let x1 = v.x1, x2 = v.x2;
    if (v.H === 0 && v.C === 0) for (let i = 0; i < BLOCK; i++) { const j = pos | 0, x = pos - j, s0 = d[j - 1], s1 = d[j], s2 = d[j + 1], s3 = d[j + 2], q = b0 * a * (s1 + .5 * x * (s2 - s0 + x * (2 * s0 - 5 * s1 + 4 * s2 - s3 + x * (3 * (s1 - s2) + s3 - s0)))), y = q + x1; x1 = q + q - a1 * y + x2; x2 = q - a2 * y; L[i] += y * zl; R[i] += y * zr; a += da; pos += je; }
    else { const H = this.H, C = this.C, zh = v.H, zc = v.C; for (let i = 0; i < BLOCK; i++) { const j = pos | 0, x = pos - j, s0 = d[j - 1], s1 = d[j], s2 = d[j + 1], s3 = d[j + 2], q = b0 * a * (s1 + .5 * x * (s2 - s0 + x * (2 * s0 - 5 * s1 + 4 * s2 - s3 + x * (3 * (s1 - s2) + s3 - s0)))), y = q + x1; x1 = q + q - a1 * y + x2; x2 = q - a2 * y; L[i] += y * zl; R[i] += y * zr; H[i] += y * zh; C[i] += y * zc; a += da; pos += je; } }
    v.pos = pos; v.x1 = x1 < 1e-15 && x1 > -1e-15 ? 0 : x1; v.x2 = x2 < 1e-15 && x2 > -1e-15 ? 0 : x2;
  }
  // Ein Block von 64 Samples für eine Stimme. false = sie ist zu Ende
  spiele(v) {
    // Hüllkurven weiter
    v.alter += BLOCK; if (v.spaet >= 0 && v.alter > v.spaet + BLOCK && !v.los) { v.spaet = -1; this.lasse(v, true); } let e = v.env;
    for (let s = 0; s < 4;) { if (v.st === 0) { if (v.rest >= 1) { v.rest--; break; } v.st = 1; s++; continue; } if (v.st === 1) { e += v.vA; if (e > .99999) { e = 1; v.st = 2; v.rest = v.vHalt; } break; } if (v.st === 2) { if (v.rest >= 1) { v.rest--; break; } v.st = 3; s++; continue; } if (v.st === 3) { e -= v.vD; if (e <= v.vS + 1e-9) { e = v.vS; v.st = 4; } break; } if (v.st === 4) break; e -= v.vR; if (e < 0) e = 0; break; } v.env = e;
    let me = v.menv; for (let s = 0; s < 4;) { if (v.mst === 0) { if (v.mrest >= 1) { v.mrest--; break; } v.mst = 1; s++; continue; } if (v.mst === 1) { me += v.mA; if (me > .99999) { me = 1; v.mst = 2; v.mrest = v.mHalt; } break; } if (v.mst === 2) { if (v.mrest >= 1) { v.mrest--; break; } v.mst = 3; s++; continue; } if (v.mst === 3) { me -= v.mD; if (me <= v.mS) { me = v.mS; v.mst = 4; } break; } if (v.mst === 4) break; me -= v.mR; if (me < 0) me = 0; break; } v.menv = me;
    /* In der Verzögerung läuft die Probe stumm mit, samt LFO */ if (v.alter - BLOCK >= v.t1) { v.f1 += v.s1 * v.r1; if (v.f1 > 1) { v.f1 = 2 - v.f1; v.r1 = -1; } else if (v.f1 < -1) { v.f1 = -2 - v.f1; v.r1 = 1; } } if (v.alter - BLOCK >= v.t2) { v.f2 += v.s2 * v.r2; if (v.f2 > 1) { v.f2 = 2 - v.f2; v.r2 = -1; } else if (v.f2 < -1) { v.f2 = -2 - v.f2; v.r2 = 1; } }
    const m = me === 0 ? 0 : v.mst === 1 ? konvex(me) : me, lz = v.f1 * v.lLaut; let ziel = v.st === 1 ? leiser(v.daempf - lz) * e : e <= 0 ? 0 : leiser(v.daempf - lz + 10 * STUMM_DB * (1 - e)); const ende = v.wuergt || v.st > 1 && (e <= 0 || ziel < 1e-5 && (v.los || v.vS < .02)); if (ende) ziel = 0;
    // Tonhöhe
    const cent = Math.floor(v.tonhoehe + v.f1 * v.lHoehe + v.f2 * v.vHoehe + m * v.mHoehe); if (cent !== v.cent) { v.cent = cent; v.mal = zweiHoch(cent / 1200); } const je = v.je * v.mal, T = this.T; let pos = v.pos, d = v.d, fertig = false; const da = v.p.da, schl = v.schleife === 1 || v.schleife === 3 && !v.los, ls = v.ls, le = v.le, len = le - ls, gr = schl ? le : v.end;
    if (da < v.p.n && pos + je * BLOCK * 12 > da) { v.duerr = (v.duerr || 1) * .7; ziel *= v.duerr; if (pos + je * BLOCK + 3 > da) fertig = true; } else if (v.duerr) v.duerr = 0;
    const fcz = v.fcGrund + v.f1 * v.lFilter + m * v.mFilter;
    // Der häufige Fall in einem Zug: keine Naht in diesem Block, Filter und Seiten unverändert
    if (!v.frisch && !fertig && !ende && v.hfc <= 0 && Math.abs(fcz - v.fc) <= .5 && v.zPan === v.panAlt && (this.hallAn ? v.zHall * N : 0) === v.H && (this.chorAn ? v.zChor * N : 0) === v.C && pos >= (v.lief ? ls + 1 : 1) && pos + je * BLOCK < gr - 2) { this.schnell(v, d, pos, je, v.amp, (ziel - v.amp) / BLOCK); v.amp = ziel; return true; }
    const amp0 = v.frisch ? 0 : v.amp, da_ = (ziel - amp0) / BLOCK; let a = amp0, i = 0; if (fertig && da < gr) { T.fill(0); i = BLOCK; ziel = 0; }
    while (i < BLOCK) {
      let k = Math.min(BLOCK - i, Math.max(0, Math.ceil((gr - 2 - pos) / je))) | 0;
      if (k > 0 && pos >= (v.lief ? ls + 1 : 1)) { const bis = (i + k) | 0; for (; i < bis; i++) { const j = pos | 0, x = pos - j, s0 = d[j - 1], s1 = d[j], s2 = d[j + 1], s3 = d[j + 2]; T[i] = a * (s1 + .5 * x * (s2 - s0 + x * (2 * s0 - 5 * s1 + 4 * s2 - s3 + x * (3 * (s1 - s2) + s3 - s0)))); a += da_; pos += je; } }
      else {
        if (pos >= gr) { if (!schl) { fertig = true; for (; i < BLOCK; i++) T[i] = 0; break; } pos -= len * (Math.floor((pos - le) / len) + 1); v.lief = true; }
        const j = pos | 0, x = pos - j; let j0 = j - 1, j2 = j + 1, j3 = j + 2; if (schl) { if (v.lief && j0 < ls) j0 += len; if (j2 >= le) j2 -= len; if (j3 >= le) j3 = ls + (j3 - ls) % len; } else { if (j2 >= gr) j2 = gr - 1; if (j3 >= gr) j3 = gr - 1; } if (j0 < 0) j0 = 0;
        const s0 = d[j0], s1 = d[j], s2 = d[j2], s3 = d[j3]; T[i++] = a * (s1 + .5 * x * (s2 - s0 + x * (2 * s0 - 5 * s1 + 4 * s2 - s3 + x * (3 * (s1 - s2) + s3 - s0)))); a += da_; pos += je;
      }
    }
    v.pos = pos; v.amp = ziel;
    // Tiefpass zweiter Ordnung, Werte gleiten über den Block. Bei Güte 0 ohne Buckel
    let x1 = v.x1, x2 = v.x2, b0 = v.b0, a1 = v.a1, a2 = v.a2;
    if (Math.abs(fcz - v.fc) > .5) { const f = klemm(hertz(klemm(fcz, 1500, 13500)), 5, this.fMax), o = 2 * Math.PI * f / this.rate, c = Math.cos(o), al = Math.sin(o) / (2 * v.qLin), a0 = 1 / (1 + al), n0 = (1 - c) / 2 * a0 * v.qGain, n1 = -2 * c * a0, n2 = (1 - al) * a0; if (v.fc < 0) { b0 = n0; a1 = n1; a2 = n2; } v.fc = fcz;
      const e0 = (n0 - b0) / BLOCK, e1 = (n1 - a1) / BLOCK, e2 = (n2 - a2) / BLOCK; for (let i = 0; i < BLOCK; i++) { const x = T[i] * b0, y = x + x1; x1 = 2 * x - a1 * y + x2; x2 = x - a2 * y; T[i] = y; b0 += e0; a1 += e1; a2 += e2; } v.b0 = n0; v.a1 = n1; v.a2 = n2; }
    else for (let i = 0; i < BLOCK; i++) { const x = T[i] * b0, y = x + x1; x1 = 2 * x - a1 * y + x2; x2 = x - a2 * y; T[i] = y; }
    if (x1 < 1e-15 && x1 > -1e-15) x1 = 0; if (x2 < 1e-15 && x2 > -1e-15) x2 = 0; v.x1 = x1; v.x2 = x2;
    if (v.hfc > 0) { let h1 = v.h1, h2 = v.h2; const b = v.hb0, a1 = v.ha1, a2 = v.ha2; for (let i = 0; i < BLOCK; i++) { const x = T[i] * b, y = x + h1; h1 = -2 * x - a1 * y + h2; h2 = x - a2 * y; T[i] = y; } v.h1 = Math.abs(h1) < 1e-15 ? 0 : h1; v.h2 = Math.abs(h2) < 1e-15 ? 0 : h2; }
    // Mischen: links, rechts, Hall, Chorus. Änderungen gleiten über den Block
    v.panAlt = v.zPan; const zl = this.pan[Math.round(500 - v.zPan)] * N, zr = this.pan[Math.round(500 + v.zPan)] * N, zh = v.zHall * N, zc = v.zChor * N; if (v.frisch) { v.L = v.R = v.H = v.C = 0; v.frisch = false; } const L = this.L, R = this.R;
    if (v.L === zl && v.R === zr) for (let i = 0; i < BLOCK; i++) { const x = T[i]; L[i] += x * zl; R[i] += x * zr; } else { let l = v.L, r = v.R; const dl = (zl - l) / BLOCK, dr = (zr - r) / BLOCK; for (let i = 0; i < BLOCK; i++) { const x = T[i]; L[i] += x * l; R[i] += x * r; l += dl; r += dr; } v.L = zl; v.R = zr; }
    if (this.hallAn && (zh > 0 || v.H > 0)) { let h = v.H; const dh = (zh - h) / BLOCK, H = this.H; for (let i = 0; i < BLOCK; i++) { H[i] += T[i] * h; h += dh; } v.H = zh; } if (this.chorAn && (zc > 0 || v.C > 0)) { let c = v.C; const dc = (zc - c) / BLOCK, C = this.C; for (let i = 0; i < BLOCK; i++) { C[i] += T[i] * c; c += dc; } v.C = zc; }
    return !(fertig || ende);
  }
  block() {
    if (this.plan.length) this.faellig();
    if (this.wartend.length) { const w = this.wartend; let o = 0; for (let i = 0; i < w.length; i++) { const x = w[i]; if (this.zeit - x.seit > this.warteMax) { this.verworfen++; continue; } if (!x.fehlt && x.k.zonen) { x.fehlt = x.k.zonen.filter(z => x.t >= z.kl && x.t <= z.kh && x.w >= z.vl && x.w <= z.vh); if (this.meldet) for (const z of x.fehlt) if (!this.reicht(x.k.bank.proben[z.probe])) this.meldet(x.k.bankNr, z.probe); } if (x.fehlt && x.k.bank && x.fehlt.every(z => this.reicht(x.k.bank.proben[z.probe]))) { this.beginne(x.k, x.k.zonen.filter(z => x.t >= z.kl && x.t <= z.kh && x.w >= z.vl && x.w <= z.vh), x.t, x.w); if (x.aus >= 0) { const d = Math.max(this.rate / 100, x.aus - x.seit); for (const v of this.stimmen) if (v.nr === this.nr) v.spaet = d; } continue; } w[o++] = x; } w.length = o; }
    const { L, R, H, C, stimmen } = this; L.fill(0); R.fill(0); H.fill(0); C.fill(0); let o = 0; for (let i = 0; i < stimmen.length; i++) { const v = stimmen[i]; if (this.spiele(v)) stimmen[o++] = v; else { v.an = false; v.d = v.p = v.z = null; } } stimmen.length = o;
    if (this.hallAn) this.hall.rechne(H, L, R, 1); if (this.chorAn) this.chor.rechne(C, L, R, 1); const g0 = this.laut, g1 = this.lautSoll; if (g0 === g1) for (let i = 0; i < BLOCK; i++) { L[i] *= g0; R[i] *= g0; } else { const d = (g1 - g0) / BLOCK; for (let i = 0; i < BLOCK; i++) { const g = g0 + d * (i + 1); L[i] *= g; R[i] *= g; } this.laut = g1; } this.zeit += BLOCK; this.ort = 0;
    let s = 0; for (let i = 0; i < BLOCK; i++) s += Math.abs(L[i]) + Math.abs(R[i]); if (!(s < 1e6)) this.rette(); // Eine kaputte Zahl bliebe sonst für immer im Hall, und der Ausgang mit ihr stumm
  }
  // Alles, was klingt oder nachklingt, fängt neu an. Klänge, Regler und geplante Töne bleiben
  rette() { this.gerettet = (this.gerettet || 0) + 1; for (const v of this.stimmen) { v.an = false; v.d = v.p = v.z = null; v.cent = NaN; } this.stimmen.length = 0; this.wartend.length = 0; this.hall = new Hall(this.rate); this.chor = new Chor(this.rate); for (const x of [this.L, this.R, this.H, this.C]) x.fill(0); if (!Number.isFinite(this.laut)) this.laut = this.lautSoll = .6; this.ort = 0; }
  // Kommt der Rechner nicht hinterher, klingen weniger Töne zugleich, dafür ohne Aussetzer
  begrenze(n) { this.hoechst = n; let zuviel = this.stimmen.length - n; for (const v of this.stimmen) if (v.wuergt) zuviel--; for (; zuviel > 0; zuviel--) this.verdraenge(-1); }
  // Wie fluid_synth_write_float: füllt n Samples ab lo und ro in Schritten von li und ri. Reste vom letzten Block kommen zuerst
  rechne(n, l, lo = 0, li = 1, r = l, ro = 0, ri = 1) { while (n > 0) { if (this.ort >= BLOCK) this.block(); let k = Math.min(n, BLOCK - this.ort), q = this.ort; n -= k; this.ort += k; if (li === 1 && ri === 1) while (k--) { l[lo++] = this.L[q]; r[ro++] = this.R[q++]; } else while (k--) { l[lo] = this.L[q]; r[ro] = this.R[q++]; lo += li; ro += ri; } } return 0; }
}
const konvex = x => 1 - konkav(1 - x);

// ---------- Im Tonfaden des Browsers ----------
if (typeof AudioWorkletProcessor !== 'undefined') registerProcessor('onno-klang', class extends AudioWorkletProcessor {
  constructor(o) {
    super(); this.s = new Synth({ ...(o.processorOptions || {}), rate: sampleRate }); this.s.meldet = (b, p) => this.port.postMessage(['fehlt', b, p]); this.spL = this.spR = 0; this.n = 0; this.g = 1; this.last = 0; this.ms = this.runden = 0; this.voll = this.s.hoechst; this.gehoert = 0; this.port.onmessage = e => this.nimm(e.data); this.an = true;
  }
  // Wirft hier etwas, beendet der Browser den Tonfaden ohne ein Wort, und es bleibt still, bis jemand die Seite neu lädt
  stolpert(e) { this.s.rette(); if (!(this.klagen > 5)) { this.klagen = (this.klagen || 0) + 1; this.port.postMessage(['gestolpert', String(e && e.stack || e)]); } }
  nimm(m) {
    this.gehoert = this.s.zeit; if (m instanceof Float64Array) { if (this.versatz === undefined) this.versatz = currentFrame - this.s.zeit; const ab = this.versatz; for (let i = 0; i < m.length; i += 6) try { this.s.ereignis(m[i] < 0 ? -1 : m[i] * sampleRate - ab, m[i + 1], m[i + 2], m[i + 3], m[i + 4], m[i + 5]); } catch (e) { this.stolpert(e); } return; } try { this.stell(m); } catch (e) { this.stolpert(e); }
  }
  stell(m) {
    switch (m[0]) { case 'bank': this.s.setzeBank(m[1], new Bank(m[2], m[3])); break; case 'datei': { const b = Bank.ausDatei(m[2]); if (b) this.s.setzeBank(m[1], b); break; } case 'probe': this.s.setzeProbe(m[1], m[2], m[3]); break; case 'weg': this.s.vergissBank(m[1]); break; case 'tor': m[1].onmessage = e => this.nimm(e.data); break; case 'ende': this.an = false; }
  }
  process(_, aus) {
    const L = aus[0][0], R = aus[0][1] || L, n = L.length; const t0 = Date.now(), ab = currentFrame - this.s.zeit; if (ab !== this.versatz) { if (this.versatz !== undefined) for (const e of this.s.plan) e.zeit -= ab - this.versatz; this.versatz = ab; } // Ereigniszeiten zählen ab Beginn der AudioContext-Uhr, der Motor zählt seine eigenen Blöcke. War der Knoten eine Weile nicht angeschlossen, stand nur die eine
    if (this.s.stimmen.length && this.s.zeit - this.gehoert > 6 * sampleRate) { this.gehoert = this.s.zeit; this.s.allesAus(-1); } // Die Seite meldet sich sonst jede Sekunde. Ist sie eingefroren, kommt auch kein Loslassen mehr
    try { this.s.rechne(n, L, 0, 1, R, 0, 1); } catch (e) { this.stolpert(e); L.fill(0); R.fill(0); } this.ms += Date.now() - t0; if ((this.runden += n) >= sampleRate / 4) { this.last = this.ms / (this.runden / sampleRate * 1000); this.ms = this.runden = 0; const h = this.s.hoechst; if (this.last > .8 && h > 40) this.s.begrenze(Math.max(40, Math.min(h, this.s.stimmen.length) * .75 | 0)); else if (this.last < .5 && h < this.voll) this.s.begrenze(Math.min(this.voll, h + 6)); }
    // Weiche Bremse, wenn es über Vollausschlag ginge (unter Windows macht das der Mischer): sofort herunter, in etwa 0,2 s zurück
    let sp = 0; for (let i = 0; i < n; i++) { const a = Math.abs(L[i]), b = Math.abs(R[i]); if (a > this.spL) this.spL = a; if (b > this.spR) this.spR = b; if (a > sp) sp = a; if (b > sp) sp = b; } const soll = sp > .985 ? .985 / sp : 1, g0 = this.g, g1 = soll < g0 ? soll : Math.min(soll, g0 + (1 - g0) * .015 + 1e-4); if (g0 < 1 || g1 < 1) { for (let i = 0; i < n; i++) { const g = soll < g0 ? soll + (g0 - soll) * Math.max(0, 1 - i / 16) : g0 + (g1 - g0) * i / n; L[i] = klemm(L[i] * g, -1, 1); R[i] = klemm(R[i] * g, -1, 1); } } this.g = g1;
    if ((this.n += n) >= 1024) { this.n = 0; this.port.postMessage(['pegel', Math.min(1, this.spL), Math.min(1, this.spR), this.s.stimmen.length, this.s.zeit + (this.versatz || 0), this.s.verworfen, this.last]); this.spL = this.spR = 0; } return this.an;
  }
});
