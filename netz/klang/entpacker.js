// Packt FLAC und Ogg Vorbis aus, geschrieben nach den veröffentlichten Beschreibungen (RFC 9639, Vorbis I). Ohne decodeAudioData, denn das
// kann in älteren Safari kein Ogg, rechnet auf die Rate vom Ausgang um und geht nur mit Warten. Hier kommt überall dasselbe heraus, auch in Workern.
// Beide Entpacker nehmen die Datei in beliebigen Stücken: gib(bytes, ende) liefert die Samples, die damit fertig werden, je Kanal ein Float32Array oder null.
const ZUKURZ = { zukurz: 1 };

// ---------- FLAC ----------
class FlacEntpacker {
  constructor() { this.rest = new Uint8Array(0); this.kopf = false; this.rate = 0; this.kanaele = 0; this.n = 0; this.fertig = 0; this.art = 'flac'; }
  gib(b, ende) {
    if (b && b.length) { if (this.rest.length) { const x = new Uint8Array(this.rest.length + b.length); x.set(this.rest); x.set(b, this.rest.length); this.rest = x; } else this.rest = b; }
    this.b = this.rest; let ort = 0;
    if (!this.kopf) { const k = this.liesKopf(); if (k < 0) return null; ort = k; this.kopf = true; }
    const aus = []; let summe = 0;
    while (ort < this.b.length && this.fertig + summe < this.n) {
      try { this.p = ort; this.bits = 0; this.wert = 0; const f = this.rahmen(); ort = this.p; aus.push(f); summe += f[0].length; } catch (e) { if (e !== ZUKURZ) throw e; break; }
    }
    this.rest = this.b.slice(ort); this.b = null; if (!summe) return null; this.fertig += summe; const m = 1 / (1 << (this.tiefe - 1));
    return aus[0].map((_, c) => { const y = new Float32Array(summe); let o = 0; for (const f of aus) { const q = f[c]; for (let i = 0; i < q.length; i++) y[o + i] = q[i] * m; o += q.length; } return y; });
  }
  liesKopf() {
    const b = this.b; if (b.length < 42) return -1; if (b[0] !== 0x66 || b[1] !== 0x4C || b[2] !== 0x61 || b[3] !== 0x43) throw new Error('kein FLAC'); let p = 4;
    for (;;) { if (p + 4 > b.length) return -1; const letzter = b[p] & 128, art = b[p] & 127, l = b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]; if (p + 4 + l > b.length) return -1; const q = p + 4;
      if (art === 0) { this.block = b[q + 2] << 8 | b[q + 3]; this.rate = b[q + 10] << 12 | b[q + 11] << 4 | b[q + 12] >> 4; this.kanaele = (b[q + 12] >> 1 & 7) + 1; this.tiefe = ((b[q + 12] & 1) << 4 | b[q + 13] >> 4) + 1; this.n = (b[q + 13] & 15) * 4294967296 + (b[q + 14] * 16777216 + (b[q + 15] << 16 | b[q + 16] << 8 | b[q + 17])); }
      p = q + l; if (letzter) return p; }
  }
  hol(n) { // bis 25 Bit
    while (this.bits < n) { if (this.p >= this.b.length) throw ZUKURZ; this.wert = (this.wert << 8 | this.b[this.p++]) >>> 0; this.bits += 8; }
    this.bits -= n; const w = this.wert >>> this.bits; this.wert = this.bits ? this.wert & (1 << this.bits) - 1 : 0; return w;
  }
  zahl(n) { if (n === 0) return 0; if (n > 24) { const h = this.zahl(n - 16); return h * 65536 + this.hol(16); } const w = this.hol(n); return w & 1 << n - 1 ? w - (1 << n) : w; }
  nullen() { let z = 0; for (;;) { if (this.bits === 0) { if (this.p >= this.b.length) throw ZUKURZ; this.wert = this.b[this.p++]; this.bits = 8; } if (this.wert === 0) { z += this.bits; this.bits = 0; continue; } const l = Math.clz32(this.wert) - (32 - this.bits); this.bits -= l + 1; this.wert &= (1 << this.bits) - 1; return z + l; } }
  rahmen() {
    if (this.hol(14) !== 0x3FFE) throw new Error('FLAC: Rahmen verrutscht'); this.hol(2); const bg = this.hol(4), rg = this.hol(4), ks = this.hol(4), tg = this.hol(3); this.hol(1);
    let x = this.hol(8); if (x >= 0xC0) { let m = 0x20, n = 1; while (x & m) { n++; m >>= 1; } while (n--) this.hol(8); }
    const n = bg === 1 ? 192 : bg <= 5 ? 576 << bg - 2 : bg === 6 ? this.hol(8) + 1 : bg === 7 ? this.hol(16) + 1 : 256 << bg - 8; if (rg === 12) this.hol(8); else if (rg > 12) this.hol(16); this.hol(8);
    const tiefe = [this.tiefe, 8, 12, 0, 16, 20, 24, 32][tg], kan = ks < 8 ? ks + 1 : 2, aus = []; for (let c = 0; c < kan; c++) aus.push(this.teil(n, tiefe + (ks === 8 && c === 1 || ks === 9 && c === 0 || ks === 10 && c === 1 ? 1 : 0)));
    this.bits = 0; this.wert = 0; if (this.p + 2 > this.b.length) throw ZUKURZ; this.p += 2; const [a, d] = aus;
    if (ks === 8) for (let i = 0; i < n; i++) d[i] = a[i] - d[i]; else if (ks === 9) for (let i = 0; i < n; i++) a[i] += d[i]; else if (ks === 10) for (let i = 0; i < n; i++) { const s = d[i], m = a[i] * 2 + (s & 1); a[i] = m + s >> 1; d[i] = m - s >> 1; }
    return aus;
  }
  teil(n, tiefe) {
    this.hol(1); const art = this.hol(6); let weg = 0; if (this.hol(1)) weg = this.nullen() + 1; tiefe -= weg; const y = new Int32Array(n);
    if (art === 0) y.fill(this.zahl(tiefe)); else if (art === 1) for (let i = 0; i < n; i++) y[i] = this.zahl(tiefe);
    else if (art >= 8 && art <= 12) { const o = art - 8; for (let i = 0; i < o; i++) y[i] = this.zahl(tiefe); this.reste(y, n, o);
      if (o === 1) for (let i = 1; i < n; i++) y[i] += y[i - 1]; else if (o === 2) for (let i = 2; i < n; i++) y[i] += 2 * y[i - 1] - y[i - 2]; else if (o === 3) for (let i = 3; i < n; i++) y[i] += 3 * (y[i - 1] - y[i - 2]) + y[i - 3]; else if (o === 4) for (let i = 4; i < n; i++) y[i] += 4 * (y[i - 1] + y[i - 3]) - 6 * y[i - 2] - y[i - 4]; }
    else if (art >= 32) { const o = art - 31; for (let i = 0; i < o; i++) y[i] = this.zahl(tiefe); const g = this.hol(4) + 1, s = this.zahl(5), k = new Float64Array(o); for (let i = 0; i < o; i++) k[i] = this.zahl(g); this.reste(y, n, o);
      const m = 1 / 2 ** s; for (let i = o; i < n; i++) { let q = 0; for (let j = 0; j < o; j++) q += k[j] * y[i - 1 - j]; y[i] += Math.floor(q * m); } }
    else throw new Error('FLAC: unbekannte Art ' + art);
    if (weg) for (let i = 0; i < n; i++) y[i] <<= weg; return y;
  }
  reste(y, n, o) {
    const breit = this.hol(2) ? 5 : 4, flucht = breit === 5 ? 31 : 15, teile = 1 << this.hol(4); let i = o; const je = n / teile;
    for (let t = 0; t < teile; t++) { const r = this.hol(breit), bis = (t + 1) * je; if (r === flucht) { const b = this.hol(5); for (; i < bis; i++) y[i] = this.zahl(b); } else for (; i < bis; i++) { const q = this.nullen(), w = r ? q * 2 ** r + this.hol(r) : q; y[i] = w & 1 ? -(w + 1) / 2 : w / 2; } }
  }
}

// ---------- Ogg Vorbis ----------
const nrOb = x => { let n = 0; while (x > 0) { n++; x >>>= 1; } return n; };
class VorbisEntpacker {
  constructor() { this.rest = new Uint8Array(0); this.teile = []; this.nr = 0; this.fertig = 0; this.rate = 0; this.kanaele = 0; this.n = 0; this.ende = -1; this.vor = null; this.art = 'vorbis'; }
  gib(b, ende) {
    if (b && b.length) { if (this.rest.length) { const x = new Uint8Array(this.rest.length + b.length); x.set(this.rest); x.set(b, this.rest.length); this.rest = x; } else this.rest = b; }
    const d = this.rest; let p = 0; const aus = []; let summe = 0;
    while (p + 27 <= d.length) {
      if (d[p] !== 0x4F || d[p + 1] !== 0x67 || d[p + 2] !== 0x67 || d[p + 3] !== 0x53) throw new Error('Ogg: Seite verrutscht'); const ns = d[p + 26]; if (p + 27 + ns > d.length) break; let gr = 0; for (let i = 0; i < ns; i++) gr += d[p + 27 + i]; const ab = p + 27 + ns; if (ab + gr > d.length) break;
      if (d[p + 5] & 4) this.ende = d[p + 6] + d[p + 7] * 256 + d[p + 8] * 65536 + d[p + 9] * 16777216; let q = ab, von = ab;
      for (let i = 0; i < ns; i++) { const l = d[p + 27 + i]; q += l; if (l < 255) { this.teile.push(d.subarray(von, q)); von = q; const y = this.paket(this.teile.length === 1 ? this.teile[0] : verbinde(this.teile)); this.teile = []; if (y) { aus.push(y); summe += y[0].length; } } } if (von < q) this.teile.push(d.slice(von, q)); p = ab + gr;
    }
    this.rest = d.slice(p); if (this.ende >= 0) { this.n = this.ende; summe = Math.min(summe, Math.max(0, this.ende - this.fertig)); } if (!summe) return null; this.fertig += summe;
    return aus[0].map((_, c) => { const y = new Float32Array(summe); let o = 0; for (const f of aus) { if (o >= summe) break; y.set(o + f[c].length > summe ? f[c].subarray(0, summe - o) : f[c], o); o += f[c].length; } return y; });
  }
  // Bits, das niederwertigste zuerst. Hinter dem Ende des Pakets kommen Nullen, voll sagt Bescheid
  auf(b) { this.b = b; this.p = 0; this.w = 0; this.k = 0; this.voll = false; }
  hol(n) { if (n > 24) { const u = this.hol(16); return u + this.hol(n - 16) * 65536; } while (this.k < n) { if (this.p < this.b.length) this.w |= this.b[this.p++] << this.k; else { this.zuviel = (this.zuviel | 0) + 8; if (this.p++ > this.b.length + 4) this.voll = true; } this.k += 8; } const x = this.w & (1 << n) - 1; this.w >>>= n; this.k -= n; return x; }
  paket(b) {
    this.auf(b); if (this.nr < 3) { const art = this.hol(8); for (let i = 0; i < 6; i++) this.hol(8); if (art !== [1, 3, 5][this.nr]) throw new Error('Vorbis: Kopf fehlt'); if (this.nr === 0) { this.hol(32); this.kanaele = this.hol(8); this.rate = this.hol(32); this.hol(32); this.hol(32); this.hol(32); this.gr = [1 << this.hol(4), 1 << this.hol(4)]; } else if (this.nr === 2) this.einrichten(); this.nr++; return null; }
    return this.ton();
  }
  einrichten() {
    this.buecher = []; for (let n = this.hol(8) + 1; n > 0; n--) this.buecher.push(this.buch()); for (let n = this.hol(6) + 1; n > 0; n--) this.hol(16);
    this.boeden = []; for (let n = this.hol(6) + 1; n > 0; n--) { if (this.hol(16) !== 1) throw new Error('Vorbis: Boden 0 kommt hier nicht vor'); this.boeden.push(this.boden()); }
    this.reste_ = []; for (let n = this.hol(6) + 1; n > 0; n--) { const r = { art: this.hol(16), von: this.hol(24), bis: this.hol(24), je: this.hol(24) + 1, kl: this.hol(6) + 1, buch: this.hol(8), b: [] }; const s = []; for (let i = 0; i < r.kl; i++) { let w = this.hol(3); if (this.hol(1)) w |= this.hol(5) << 3; s.push(w); } for (let i = 0; i < r.kl; i++) { const x = new Int32Array(8).fill(-1); for (let j = 0; j < 8; j++) if (s[i] >> j & 1) x[j] = this.hol(8); r.b.push(x); } this.reste_.push(r); }
    this.wege = []; for (let n = this.hol(6) + 1; n > 0; n--) { this.hol(16); const w = { paare: [], mux: [], u: [] }, un = this.hol(1) ? this.hol(4) + 1 : 1; if (this.hol(1)) { const z = nrOb(this.kanaele - 1); for (let i = this.hol(8) + 1; i > 0; i--) w.paare.push([this.hol(z), this.hol(z)]); } this.hol(2); for (let c = 0; c < this.kanaele; c++) w.mux.push(un > 1 ? this.hol(4) : 0); for (let i = 0; i < un; i++) { this.hol(8); w.u.push([this.hol(8), this.hol(8)]); } this.wege.push(w); }
    this.arten = []; for (let n = this.hol(6) + 1; n > 0; n--) { const g = this.hol(1); this.hol(32); this.arten.push([g, this.hol(8)]); }
    this.mdct = this.gr.map(n => new Imdct(n)); this.fenster = this.gr.map(n => { const f = new Float32Array(n / 2); for (let i = 0; i < n / 2; i++) { const s = Math.sin((i + .5) / n * Math.PI); f[i] = Math.sin(Math.PI / 2 * s * s); } return f; }); // aufsteigende Hälfte
    this.y = []; for (let c = 0; c < this.kanaele; c++) this.y.push(new Float32Array(this.gr[1] / 2)); this.roh = new Float32Array(this.gr[1]);
  }
  buch() {
    if (this.hol(24) !== 0x564342) throw new Error('Vorbis: Buch kaputt'); const dim = this.hol(16), n = this.hol(24), l = new Uint8Array(n);
    if (this.hol(1)) { let i = 0, z = this.hol(5) + 1; while (i < n) { const m = this.hol(nrOb(n - i)); l.fill(z, i, i + m); i += m; z++; } } else { const duenn = this.hol(1); for (let i = 0; i < n; i++) if (!duenn || this.hol(1)) l[i] = this.hol(5) + 1; }
    const b = { dim, n, werte: null }, art = this.hol(4);
    if (art) { const komma = () => { const x = this.hol(32), m = x % 2097152, e = Math.floor(x / 2097152) & 1023; return (x >= 2147483648 ? -m : m) * 2 ** (e - 788); }, min = komma(), delta = komma(), bit = this.hol(4) + 1, seq = this.hol(1); let q = n * dim; if (art === 1) { q = Math.floor(n ** (1 / dim)); while ((q + 1) ** dim <= n) q++; while (q ** dim > n) q--; }
      const m = new Float64Array(q); for (let i = 0; i < q; i++) m[i] = this.hol(bit) * delta + min; const w = b.werte = new Float32Array(n * dim); for (let e = 0; e < n; e++) { let letzter = 0, teil = 1; for (let j = 0; j < dim; j++) { const v = m[art === 1 ? Math.floor(e / teil) % q : e * dim + j] + letzter; w[e * dim + j] = v; if (seq) letzter = v; teil *= q; } } }
    // Codes der Reihe nach vergeben, dann ein Baum und für kurze Codes eine Tafel
    const baum = [-1, -1]; const frei = new Float64Array(33); let erster = true; const setze = (code, laenge, e) => { let k = 0; for (let j = 0; j < laenge; j++) { const bit = Math.floor(code / 2 ** (31 - j)) & 1; if (j === laenge - 1) baum[k + bit] = -2 - e; else { if (baum[k + bit] < 0) { baum[k + bit] = baum.length; baum.push(-1, -1); } k = baum[k + bit]; } } };
    let einzig = 0; for (let e = 0; e < n; e++) if (l[e]) einzig++; if (einzig === 1) { const e = l.findIndex(x => x); baum[0] = baum[1] = -2 - e; } else
      for (let e = 0; e < n; e++) { const z = l[e]; if (!z) continue; if (erster) { setze(0, z, e); for (let i = 1; i <= z; i++) frei[i] = 2 ** (32 - i); erster = false; continue; } let i = z; while (i > 0 && !frei[i]) i--; if (!i) throw new Error('Vorbis: Code übervoll'); const code = frei[i]; frei[i] = 0; setze(code, z, e); for (let j = z; j > i; j--) frei[j] = code + 2 ** (32 - j); }
    b.baum = Int32Array.from(baum); const T = 10, tafel = b.tafel = new Int32Array(1 << T); for (let x = 0; x < 1 << T; x++) { let k = 0, j = 0; for (; j < T; j++) { const w = b.baum[k + (x >> j & 1)]; if (w < 0) { k = w; j++; break; } k = w; } tafel[x] = k < -1 ? (-2 - k) << 5 | j : k === -1 ? -1 : -(k + 2); } return b;
  }
  // Ein Codewort: die Nummer des Eintrags, -1 am Ende des Pakets
  wort(b) {
    while (this.k < 10) { if (this.p < this.b.length) this.w |= this.b[this.p] << this.k; this.p++; this.k += 8; } const t = b.tafel[this.w & 1023];
    if (t >= 0) { const l = t & 31; this.w >>>= l; this.k -= l; if (this.p * 8 - this.k > this.b.length * 8) { this.voll = true; return -1; } return t >> 5; } if (t === -1) { this.voll = true; return -1; }
    let k = -t - 2; this.w >>>= 10; this.k -= 10; for (;;) { if (this.k < 1) { if (this.p < this.b.length) this.w |= this.b[this.p] << this.k; this.p++; this.k += 8; } const w = b.baum[k + (this.w & 1)]; this.w >>>= 1; this.k--; if (w < 0) { if (w === -1 || this.p * 8 - this.k > this.b.length * 8) { this.voll = true; return -1; } return -2 - w; } k = w; }
  }
  boden() {
    const f = { kl: [], dim: [], uk: [], haupt: [], neben: [] }, n = this.hol(5); let m = -1; for (let i = 0; i < n; i++) { const k = this.hol(4); f.kl.push(k); m = Math.max(m, k); } for (let i = 0; i <= m; i++) { f.dim.push(this.hol(3) + 1); f.uk.push(this.hol(2)); f.haupt.push(f.uk[i] ? this.hol(8) : -1); const s = []; for (let j = 0; j < 1 << f.uk[i]; j++) s.push(this.hol(8) - 1); f.neben.push(s); }
    f.mal = this.hol(2) + 1; const r = this.hol(4), x = [0, 1 << r]; for (const k of f.kl) for (let j = 0; j < f.dim[k]; j++) x.push(this.hol(r)); f.x = Int32Array.from(x); f.ordnung = x.map((_, i) => i).sort((a, b) => x[a] - x[b]); f.tief = []; f.hoch = []; for (let i = 0; i < x.length; i++) { let t = 0, h = 1; if (i > 1) for (let j = 0; j < i; j++) { if (x[j] < x[i] && x[j] > (x[t] < x[i] ? x[t] : -1)) t = j; if (x[j] > x[i] && x[j] < (x[h] > x[i] ? x[h] : 1e9)) h = j; } f.tief.push(t); f.hoch.push(h); } return f;
  }
  // Der Verlauf der Hüllkurve über die Töne: Stützstellen lesen. null = dieser Kanal schweigt
  liesBoden(f) {
    if (!this.hol(1)) return null; const spanne = [256, 128, 86, 64][f.mal - 1], z = nrOb(spanne - 1), y = [this.hol(z), this.hol(z)];
    for (const k of f.kl) { const d = f.dim[k], u = f.uk[k]; let c = 0; if (u) { c = this.wort(this.buecher[f.haupt[k]]); if (c < 0) return null; } for (let j = 0; j < d; j++) { const b = f.neben[k][c & (1 << u) - 1]; c >>= u; if (b >= 0) { const w = this.wort(this.buecher[b]); if (w < 0) return null; y.push(w); } else y.push(0); } }
    const x = f.x, an = [true, true]; for (let i = 2; i < x.length; i++) { const t = f.tief[i], h = f.hoch[i], dy = y[h] - y[t], ad = Math.floor(Math.abs(dy) * (x[i] - x[t]) / (x[h] - x[t])), soll = dy < 0 ? y[t] - ad : y[t] + ad, hr = spanne - soll, lr = soll, raum = 2 * Math.min(hr, lr), v = y[i]; if (v) { an[t] = an[h] = true; an[i] = true; y[i] = v >= raum ? hr > lr ? v : soll - v + hr - 1 : v & 1 ? soll - (v + 1) / 2 : soll + v / 2; } else { an[i] = false; y[i] = soll; } }
    return { y, an };
  }
  maleBoden(f, b, d, n) {
    let hx = 0, lx = 0, ly = b.y[f.ordnung[0]] * f.mal, hy = ly; for (let i = 1; i < f.ordnung.length; i++) { const j = f.ordnung[i]; if (!b.an[j]) continue; hy = b.y[j] * f.mal; hx = f.x[j]; if (lx < hx) this.strich(lx, ly, hx, hy, d, n); lx = hx; ly = hy; } const g = DB[Math.max(0, Math.min(255, hy))]; for (let i = hx; i < n; i++) d[i] *= g;
  }
  strich(x0, y0, x1, y1, d, n) { const dy = y1 - y0, dx = x1 - x0, base = Math.trunc(dy / dx), sy = dy < 0 ? base - 1 : base + 1, ady = Math.abs(dy) - Math.abs(base) * dx; let y = y0, err = 0; if (x0 < n) d[x0] *= DB[y]; for (let x = x0 + 1; x < x1; x++) { err += ady; if (err >= dx) { err -= dx; y += sy; } else y += base; if (x < n) d[x] *= DB[y]; } }
  liesRest(r, ziele, stumm, n) {
    const zwei = r.art === 2, K = ziele.length; if (zwei && stumm.every(x => x)) return; const lang = zwei ? n * K : n, von = Math.min(r.von, lang), bis = Math.min(r.bis, lang), buch = this.buecher[r.buch], je = buch.dim, teile = Math.floor((bis - von) / r.je); if (teile < 1) return; const kan = zwei ? 1 : K; const kl = []; for (let c = 0; c < kan; c++) kl.push(new Int32Array(teile + je)); let zw = null; if (zwei && K > 1) zw = this.zw && this.zw.length >= lang ? this.zw.fill(0, 0, lang) : this.zw = new Float32Array(this.gr[1] / 2 * K);
    lesen: for (let durch = 0; durch < 8; durch++) for (let t = 0; t < teile;) {
      if (!durch) for (let c = 0; c < kan; c++) if (zwei || !stumm[c]) { let w = this.wort(buch); if (w < 0) break lesen; for (let i = je - 1; i >= 0; i--) { kl[c][t + i] = w % r.kl; w = Math.floor(w / r.kl); } }
      for (let i = 0; i < je && t < teile; i++, t++) for (let c = 0; c < kan; c++) if (zwei || !stumm[c]) { const bn = r.b[kl[c][t]][durch]; if (bn < 0) continue; const b = this.buecher[bn], w = b.werte, dim = b.dim, ab = von + t * r.je, z = zw || ziele[c]; if (r.art === 0) { const s = r.je / dim; for (let q = 0; q < s; q++) { const e = this.wort(b); if (e < 0) break lesen; for (let j = 0; j < dim; j++) z[ab + q + j * s] += w[e * dim + j]; } } else for (let q = 0; q < r.je;) { const e = this.wort(b); if (e < 0) break lesen; for (let j = 0, o = e * dim; j < dim; j++) z[ab + q++] += w[o + j]; } } }
    if (zw) for (let i = 0; i < n; i++) for (let c = 0; c < K; c++) ziele[c][i] += zw[i * K + c];
  }
  ton() {
    if (this.hol(1)) return null; const a = this.arten[this.arten.length > 1 ? this.hol(nrOb(this.arten.length - 1)) : 0], g = a[0], N = this.gr[g], n = N / 2, weg = this.wege[a[1]]; let vorLang = 1, nachLang = 1; if (g) { vorLang = this.hol(1); nachLang = this.hol(1); }
    const K = this.kanaele, bo = [], stumm = []; for (let c = 0; c < K; c++) { this.y[c].fill(0); const f = this.boeden[weg.u[weg.mux[c]][0]]; bo.push(this.liesBoden(f)); stumm.push(!bo[c]); } const still = stumm.slice(); for (const [m, w] of weg.paare) if (!stumm[m] || !stumm[w]) stumm[m] = stumm[w] = false;
    for (let u = 0; u < weg.u.length; u++) { const z = [], s = []; for (let c = 0; c < K; c++) if (weg.mux[c] === u) { z.push(this.y[c]); s.push(stumm[c]); } this.liesRest(this.reste_[weg.u[u][1]], z, s, n); }
    for (let i = weg.paare.length - 1; i >= 0; i--) { const m = this.y[weg.paare[i][0]], w = this.y[weg.paare[i][1]]; for (let j = 0; j < n; j++) { const x = m[j], y = w[j]; if (x > 0) { if (y > 0) w[j] = x - y; else { w[j] = x; m[j] = x + y; } } else if (y > 0) w[j] = x + y; else { w[j] = x; m[j] = x - y; } } }
    const aus = [], neu = [], vor = this.vor, vn = vor ? vor.n : 0; // vor: die hintere Hälfte vom letzten Block
    for (let c = 0; c < K; c++) {
      const y = this.y[c]; if (still[c]) y.fill(0); else this.maleBoden(this.boeden[weg.u[weg.mux[c]][0]], bo[c], y, n); const r = this.roh; this.mdct[g].rechne(y, r);
      // Überlappung von vn/2 und n/2 (Hälfte der Blöcke), Mitte auf Mitte: Es kommt je ein Viertel beider Blockgrößen heraus
      if (vor) { const lang = vn / 2 + n / 2, o = new Float32Array(lang), v = vor.d[c], u = Math.min(vn, n), f = this.fenster[u === this.gr[0] / 2 ? 0 : 1], vAb = vn / 2 - u / 2, nAb = n / 2 - u / 2; for (let i = 0; i < vAb; i++) o[i] = v[i]; for (let i = 0; i < u; i++) o[vAb + i] = v[vAb + i] * f[u - 1 - i] + r[nAb + i] * f[i]; for (let i = vAb + u; i < lang; i++) o[i] = r[nAb + i - vAb]; aus.push(o); }
      neu.push(r.slice(n, N));
    }
    this.vor = { n, d: neu }; return vor ? aus : null;
  }
}
const verbinde = l => { const x = new Uint8Array(l.reduce((a, b) => a + b.length, 0)); let o = 0; for (const t of l) { x.set(t, o); o += t.length; } return x; };
// Tafel aus der Beschreibung (10.1): 256 Stufen, gleichmäßig in dB, von 1.0649863e-07 bis 1
const DB = new Float32Array(256); for (let i = 0; i < 256; i++) DB[i] = Math.exp((i - 255) * -Math.log(1.0649863e-07) / 255);
// Umkehrung der MDCT über eine komplexe FFT mit einem Viertel der Länge
class Imdct {
  constructor(n) { this.n = n; const M = this.M = n / 2, H = this.H = M / 2; this.c = new Float64Array(H); this.s = new Float64Array(H); for (let i = 0; i < H; i++) { const w = -Math.PI * (4 * i + .5) / (4 * M); this.c[i] = Math.cos(w); this.s[i] = Math.sin(w); } this.wc = new Float64Array(H / 2); this.ws = new Float64Array(H / 2); for (let i = 0; i < H / 2; i++) { this.wc[i] = Math.cos(-2 * Math.PI * i / H); this.ws[i] = Math.sin(-2 * Math.PI * i / H); } this.re = new Float64Array(H); this.im = new Float64Array(H); this.u = new Float64Array(M); this.um = new Uint16Array(H); const l = Math.log2(H); for (let i = 0; i < H; i++) { let r = 0; for (let j = 0; j < l; j++) r |= (i >> j & 1) << l - 1 - j; this.um[i] = r; } }
  rechne(x, y) {
    const { M, H, c, s, re, im, wc, ws, u, um } = this; for (let i = 0; i < H; i++) { const a = x[2 * i], b = x[M - 1 - 2 * i], j = um[i]; re[j] = a * c[i] - b * s[i]; im[j] = a * s[i] + b * c[i]; }
    for (let g = 2; g <= H; g *= 2) { const h = g / 2, st = H / g; for (let k = 0; k < h; k++) { const wr = wc[k * st], wi = ws[k * st]; for (let i = k; i < H; i += g) { const j = i + h, tr = re[j] * wr - im[j] * wi, ti = re[j] * wi + im[j] * wr; re[j] = re[i] - tr; im[j] = im[i] - ti; re[i] += tr; im[i] += ti; } } }
    for (let i = 0; i < H; i++) { u[2 * i] = re[i] * c[i] - im[i] * s[i]; u[M - 1 - 2 * i] = -(re[i] * s[i] + im[i] * c[i]); }
    for (let i = 0; i < H; i++) { y[i] = u[i + H]; y[M + H + i] = -u[i]; } for (let i = 0; i < M; i++) y[H + i] = -u[M - 1 - i];
  }
}

export function neuerEntpacker(b) { return b[0] === 0x4F ? new VorbisEntpacker() : new FlacEntpacker(); }
// Alles auf einmal: { rate, kanaele, n, daten: [Float32Array je Kanal] }
export function entpacke(b) { const e = neuerEntpacker(b), d = e.gib(b, true) || []; return { rate: e.rate, kanaele: e.kanaele, n: d.length ? d[0].length : 0, daten: d }; }
// Auf 16 Bit, so wie das Programm es seinem Klangmotor gibt
export function auf16(x) { const y = new Int16Array(x.length); for (let i = 0; i < x.length; i++) { const v = Math.round(x[i] * 32768); y[i] = v > 32767 ? 32767 : v < -32768 ? -32768 : v; } return y; }
