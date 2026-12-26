// Tonfaden für das Mikrofon: sammelt Stücke zu 2205 Samples mit 44,1 kHz (0,05 s), wie das Programm sie von Windows bekommt
registerProcessor('onno-mikro', class extends AudioWorkletProcessor {
  constructor() { super(); this.b = new Float32Array(2205); this.n = 0; this.je = sampleRate / 44100; this.p = 0; this.alt = 0; this.t = 0; }
  gib(x) { this.b[this.n++] = x; if (this.n === 2205) { this.port.postMessage(this.b, [this.b.buffer]); this.b = new Float32Array(2205); this.n = 0; } }
  process(e) { const x = e[0] && e[0][0]; if (!x) return true; if (this.je === 1) { for (const w of x) this.gib(w); return true; }
    // Andere Rate: sanft abdunkeln, dann geradlinig dazwischen lesen. p zählt ab dem letzten Sample vom vorigen Stück
    const a = Math.min(1, .9 / this.je); for (const w of x) { const neu = this.t + a * (w - this.t); this.p += 1; while (this.p >= this.je) { this.p -= this.je; const f = 1 - this.p; this.gib(this.t + (neu - this.t) * Math.max(0, Math.min(1, f))); } this.t = neu; } return true; }
});
