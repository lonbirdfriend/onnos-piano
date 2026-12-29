// „Mach Musik daraus“: aus Klopfen und Beatbox werden Schlagzeugnoten, aus Summen und Singen eine Melodie. Nur Rechnung, kein Fenster, kein Gerät. Das Fenster dazu steht in PultKlang.cs
// So geht es: Ein Schlag ist ein plötzlicher Zuwachs im Spektrum. Welche Trommel er wird, entscheidet der Vergleich innerhalb der Aufnahme: das Dumpfste wird Bass, das Hellste Hi-Hat, egal wie jemand klingt.
// Beim Singen zählt der Verlauf der Tonhöhe: Vibrato und Schleifen werden zum gemeinten Ton zusammengefasst, danach rückt alles auf Sechzehntel und in die Tonart.
// Gerechnet wird in kleinen Stücken (Rechne gibt dazwischen ab), damit im Browser das Bild weiterläuft und das Set nicht stockt
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
class Wandel {
    // ---------- Was hineingeht ----------
    public float[] D; public int Rate = 44100; public double Bpm = 104, Ab, Schlaege; // Ab: bei dieser Sekunde liegt Schlag 0. Schlaege: so lang ist die Aufnahme im Takt, 0 = frei aufgenommen, dann wird das Tempo gesucht
    public int Verschub; public bool Begleitet; // die Tonart vom Set in Halbtönen, und ob es beim Singen zu hören war
    public Wandel() { } public Wandel(Wav w) { D = w.D; Rate = w.Rate; }

    // ---------- Was herauskommt ----------
    public class Einsatz { public double Platz, T, Kraft, Hell, Tief, Hoch; public int Trommel, Haufen; } // Trommel: 0 Bass, 1 Klatschen, 2 Hi-Hat
    public class Gesang { public double Von, Bis, Kraft; public int M; }
    public List<Einsatz> Einsaetze = new List<Einsatz>(); public List<Gesang> Gesungen = new List<Gesang>(); public List<LNote> Schlag = new List<LNote>(), Melodie = new List<LNote>();
    public double SchlagLang = 4, MelodieLang = 4, SchlagBpm, MelodieBpm, Klingend; public bool IstMelodie, EinKlang; public int Gerueckt; // Klingend: Anteil mit klarer Tonhöhe. EinKlang: alles klang gleich, die Trommeln sind nach dem Takt verteilt. Gerueckt: um so viele Halbtöne liegt die Melodie anders als gesungen
    public const int Bass = 36, Klatsch = 38, Hihat = 42; static readonly int[] trommeln = { Bass, Klatsch, Hihat };

    // Alles der Reihe nach. Was zurückkommt, ist der Stand von 0 bis 1
    public IEnumerable<double> Rechne() {
        if (D.Length < Rate / 10) yield break; foreach (var x in Zerlege()) yield return x * .35; Suche(); yield return .4; for (int i = 0; i < Einsaetze.Count; i++) { Hoere(i); if (i % 6 == 5) yield return .4 + .1 * i / Einsaetze.Count; } Takten(); Sortiere(); yield return .5;
        foreach (var x in Tonhoehen()) yield return .5 + x * .45; Toene(); yield return .97; Schlagnoten(); Melodienoten(); Entscheide(); yield return 1; }
    // Geklopft oder gesungen? Gesungenes hat eine klare Tonhöhe und bleibt eine Weile stehen, Schläge sind nach einer Zehntelsekunde fast weg
    public double Verklingt; void Entscheide() {
        double sang = Gesungen.Where(g => g.Bis - g.Von >= .1).Sum(g => g.Bis - g.Von), laut = 0; for (int t = 0; t < stark.Length; t++) if (stark[t] > tor) laut += .01; Klingend = laut <= 0 ? 0 : Math.Min(1, sang / laut);
        var weg = new List<double>(); for (int i = 0; i < Einsaetze.Count; i++) { int a = (int)(Einsaetze[i].T * 100), e = Math.Min(stark.Length, i + 1 < Einsaetze.Count ? (int)(Einsaetze[i + 1].T * 100) - 2 : a + 30); if (e - a < 9) continue; double hoch = -99, s = 0; int z = 0; for (int t = a; t < Math.Min(e, a + 6); t++) hoch = Math.Max(hoch, stark[t]); for (int t = a + 9; t < Math.Min(e, a + 14); t++) { s += stark[t]; z++; } if (z > 0) weg.Add(hoch - s / z); } Verklingt = Quantil(weg, .5); double hell = Einsaetze.Count == 0 ? 0 : Einsaetze.Count(x => x.Hoch > .5) / (double)Einsaetze.Count;
        IstMelodie = Melodie.Count > 0 && (Schlag.Count == 0 || Klingend - Math.Max(0, Verklingt - 5) * .05 - hell * .6 > .5); }
    public Wandel Alles() { foreach (var x in Rechne()) { } return this; }

    // ---------- Spektrum in Bändern, alle knapp 6 Millisekunden ----------
    const int N = 1024, Baender = 22; int hop; float[][] band; float[] fluss; static readonly double[] glocke = Enumerable.Range(0, N).Select(i => .5 - .5 * Math.Cos(2 * Math.PI * (i + .5) / N)).ToArray();
    static double Quantil(IEnumerable<double> x, double q) { var l = x.OrderBy(y => y).ToArray(); return l.Length == 0 ? 0 : l[Math.Max(0, Math.Min(l.Length - 1, (int)(q * l.Length)))]; }
    IEnumerable<double> Zerlege() {
        hop = Math.Max(1, Rate / 172); int zahl = D.Length / hop + 1; band = new float[zahl][]; var zu = new int[N / 2]; for (int k = 0; k < N / 2; k++) { double f = (k + .5) * Rate / N; zu[k] = k == 0 || f > 16000 ? -1 : Math.Min(Baender - 1, (int)(Math.Log(f / 55, 2) * Baender / 8.2)); if (zu[k] < 0 && k > 0 && f < 16000) zu[k] = 0; }
        var fft = new Fft(N); double[] re = new double[N], im = new double[N]; for (int t = 0; t < zahl; t += 2) { // zwei Fenster in einem Rutsch
            for (int i = 0; i < N; i++) { int a = t * hop - N / 2 + i, b = a + hop; re[i] = a >= 0 && a < D.Length ? D[a] * glocke[i] : 0; im[i] = b >= 0 && b < D.Length ? D[b] * glocke[i] : 0; } fft.Vor(re, im); float[] x = new float[Baender], y = new float[Baender];
            for (int k = 1; k < N / 2; k++) { int z = zu[k]; if (z < 0) continue; int m = N - k; double ar = re[k] + re[m], ai = im[k] - im[m], br = im[k] + im[m], bi = re[m] - re[k]; x[z] += (float)(ar * ar + ai * ai); y[z] += (float)(br * br + bi * bi); } for (int b = 0; b < Baender; b++) { x[b] = (float)Math.Sqrt(x[b]); y[b] = (float)Math.Sqrt(y[b]); } band[t] = x; if (t + 1 < zahl) band[t + 1] = y; if (t % 48 == 0) yield return t / (double)zahl; } }

    // ---------- Schläge finden ----------
    void Suche() {
        int zahl = band.Length; var boden = new double[Baender]; double spitze = 0; for (int b = 0; b < Baender; b++) boden[b] = Quantil(band.Select(x => (double)x[b]), .12); spitze = Quantil(band.Select(x => (double)x.Max()), .985); if (spitze <= 0) { fluss = new float[zahl]; return; }
        var l = new float[zahl][]; for (int t = 0; t < zahl; t++) { l[t] = new float[Baender]; for (int b = 0; b < Baender; b++) l[t][b] = (float)Math.Log(1 + band[t][b] / (2.5 * boden[b] + .012 * spitze)); }
        fluss = new float[zahl]; for (int t = 2; t < zahl; t++) { double s = 0; for (int b = 0; b < Baender; b++) { float alt = l[t - 2][b]; if (b > 0) alt = Math.Max(alt, l[t - 2][b - 1]); if (b < Baender - 1) alt = Math.Max(alt, l[t - 2][b + 1]); s += Math.Max(0, l[t][b] - alt); } fluss[t] = (float)(s / Baender); }
        var spitzen = new List<int>(); for (int t = 2; t < zahl - 1; t++) { bool hoch = fluss[t] > .05; for (int j = Math.Max(0, t - 4); hoch && j <= Math.Min(zahl - 1, t + 4); j++) if (fluss[j] > fluss[t] || fluss[j] == fluss[t] && j < t) hoch = false; if (hoch) spitzen.Add(t); } if (spitzen.Count == 0) return;
        double stark = spitzen.Select(t => (double)fluss[t]).OrderByDescending(x => x).Take(Math.Max(3, spitzen.Count / 4)).Average(), schwelle = Math.Max(.09, stark * .2); double weg = hop / (double)Rate; int nah = (int)(.068 / weg);
        foreach (int t in spitzen) { double um = 0; int z = 0; for (int j = Math.Max(0, t - 18); j < Math.Min(zahl, t + 12); j++) { um += fluss[j]; z++; } if (fluss[t] < schwelle || fluss[t] < 1.7 * um / z) continue; double zeit = Genau(t * weg), kraft = Kraft(zeit); if (kraft <= 0) continue; var letzter = Einsaetze.Count == 0 ? null : Einsaetze[Einsaetze.Count - 1]; if (letzter != null && zeit - letzter.T < .068) { if (letzter.Kraft < kraft * .12) Einsaetze[Einsaetze.Count - 1] = new Einsatz { T = zeit, Kraft = kraft }; else letzter.Kraft = Math.Max(letzter.Kraft, kraft); continue; } Einsaetze.Add(new Einsatz { T = zeit, Kraft = kraft }); }
        if (Einsaetze.Count == 0) return; double laut = Quantil(Einsaetze.Select(x => x.Kraft), .8); Einsaetze.RemoveAll(x => x.Kraft < laut * .035); }
    double Huelle(double t, double breit = .003) { int a = Math.Max(0, (int)((t - breit / 2) * Rate)), b = Math.Min(D.Length, (int)((t + breit / 2) * Rate)); double s = 0; for (int i = a; i < b; i++) s += D[i] * D[i]; return b > a ? Math.Sqrt(s / (b - a)) : 0; }
    double Genau(double t) { double hoch = 0, still = double.MaxValue; for (double x = t - .035; x < t + .03; x += .0015) { double h = Huelle(x); hoch = Math.Max(hoch, h); if (x < t) still = Math.Min(still, h); } for (double x = t - .035; x < t + .03; x += .0015) if (Huelle(x) > still + .28 * (hoch - still)) return Math.Max(0, x); return t; }
    double Kraft(double t) { double m = 0; for (double x = t; x < t + .06; x += .006) m = Math.Max(m, Huelle(x, .012)); return m; }

    // ---------- Welche Trommel? ----------
    static readonly double[] kanten = { 45, 130, 260, 500, 1000, 2000, 4000, 7000, 16000 }; static readonly Fft lang = new Fft(2048);
    double[] Farben(double t) { int n = 2048, ab = (int)(t * Rate); double[] re = new double[n], im = new double[n], r = new double[kanten.Length - 1]; for (int i = 0; i < n; i++) { int q = ab + i; if (q >= 0 && q < D.Length) re[i] = D[q] * (i < 60 ? i / 60.0 : .5 + .5 * Math.Cos(Math.PI * (i - 60) / (n - 60))); } lang.Vor(re, im); for (int k = 1; k < n / 2; k++) { double f = k * (double)Rate / n; for (int b = 0; b < r.Length; b++) if (f >= kanten[b] && f < kanten[b + 1]) r[b] += re[k] * re[k] + im[k] * im[k]; } return r; }
    void Hoere(int nr) { // was schon vorher klang, zählt nicht mit
        var e = Einsaetze[nr]; var neu = Farben(e.T - .003); var alt = Farben(e.T - .003 - 2048.0 / Rate); double summe = 0, mitte = 0; var a = new double[neu.Length]; for (int b = 0; b < a.Length; b++) { a[b] = Math.Sqrt(Math.Max(0, neu[b] - .7 * alt[b])); summe += a[b]; mitte += a[b] * b; } if (summe <= 0) { e.Hell = 3; return; } e.Hell = mitte / summe; e.Tief = (a[0] + a[1] + a[2]) / summe; e.Hoch = (a[6] + a[7]) / summe; }
    static double Fern(Einsatz a, Einsatz b) { double x = a.Hell - b.Hell, y = (a.Tief - b.Tief) / .4, z = (a.Hoch - b.Hoch) / .4; return Math.Sqrt(x * x + y * y + z * z); }
    // Wo im Takt jeder Schlag liegt, in Schlägen
    void Takten() {
        var l = Einsaetze; SchlagBpm = Bpm; if (l.Count == 0) return; double ab = Ab, g; if (Schlaege <= 0) { SchlagBpm = Tempo(l.Select(x => x.T).ToArray(), Bpm, out g); ab = l[0].T; } var t = l.Select(x => (x.T - ab) * SchlagBpm / 60).ToArray(); double v = Versatz(t, .25); if (Math.Abs(v) * 60 / SchlagBpm > .07) v = 0; for (int i = 0; i < t.Length; i++) l[i].Platz = Ziehe(t[i] - v); if (Schlaege > 0 && t.Length >= 4 && Einig(t, .25) > .75 && Math.Abs(v) * 60 / SchlagBpm < .06) Spaet = v * 60 / SchlagBpm; }
    // Zwei Klänge: Ist der hellere ein Klatschen oder eine Hi-Hat? Das Klatschen liegt gern auf zwei und vier und kommt seltener als der Bass, die Hi-Hat füllt die Lücken
    static double Klatscht(List<Einsatz> tief, List<Einsatz> hell) { double zwei = hell.Count(x => Math.Abs((x.Platz % 2 + 2) % 2 - 1) < .01) / (double)hell.Count; return 1.6 * zwei + (hell.Count < tief.Count ? .7 : hell.Count > tief.Count ? -.5 : 0) - .5; }
    static double Passt(double hell, int trommel) { double x = (hell - new[] { 1.6, 4.2, 6 }[trommel]) / new[] { 1.1, 1, .9 }[trommel]; return -.5 * x * x; }
    void Sortiere() {
        var l = Einsaetze; if (l.Count == 0) return; var h = l.Select(x => new List<Einsatz> { x }).ToList(); Func<List<Einsatz>, List<Einsatz>, double> weit = (a, b) => { double s = 0; foreach (var x in a) foreach (var y in b) s += Fern(x, y); return s / (a.Count * b.Count); };
        while (h.Count > 1) { int bi = 0, bj = 1; double best = double.MaxValue; for (int i = 0; i < h.Count; i++) for (int j = i + 1; j < h.Count; j++) { double w = weit(h[i], h[j]); if (w < best) { best = w; bi = i; bj = j; } } bool winzig = h.Count > 3 || h.Min(x => x.Count) * 14 < l.Count; if (best > 1.15 && !winzig) break; h[bi].AddRange(h[bj]); h.RemoveAt(bj); }
        h = h.OrderBy(x => x.Average(y => y.Hell)).ToList(); var mitte = h.Select(x => x.Average(y => y.Hell)).ToArray(); int[] wer; if (h.Count == 3) wer = new[] { 0, 1, 2 }; else if (h.Count == 2) wer = new[] { new[] { 0, 1 }, new[] { 0, 2 }, new[] { 1, 2 } }.OrderByDescending(w => Passt(mitte[0], w[0]) + Passt(mitte[1], w[1]) + (w[1] == 1 && w[0] == 0 ? Klatscht(h[0], h[1]) : 0)).First(); else wer = new[] { Enumerable.Range(0, 3).OrderByDescending(t => Passt(mitte[0], t)).First() };
        EinKlang = h.Count == 1 && l.Count >= 4 && wer[0] != 2 && Passt(mitte[0], wer[0]) < (wer[0] == 0 ? -.3 : 9); for (int i = 0; i < h.Count; i++) foreach (var x in h[i]) { x.Haufen = i; x.Trommel = wer[i]; } }

    // ---------- Auf den Takt ----------
    // Alle ein bisschen zu spät oder zu früh? Das ist meist der Weg durch Mikrofon und Lautsprecher. In Schlägen
    static double Versatz(double[] t, double raster) { if (t.Length < 3) return 0; double x = 0, y = 0; foreach (double b in t) { double p = 2 * Math.PI * b / raster; x += Math.Cos(p); y += Math.Sin(p); } return Math.Sqrt(x * x + y * y) / t.Length < .55 ? 0 : Math.Atan2(y, x) / (2 * Math.PI) * raster; }
    static double Einig(double[] t, double raster) { double x = 0, y = 0; foreach (double b in t) { double p = 2 * Math.PI * b / raster; x += Math.Cos(p); y += Math.Sin(p); } return Math.Sqrt(x * x + y * y) / Math.Max(1, t.Length); }
    public double Spaet; // so viele Sekunden kommen die Schläge im Schnitt zu spät, 0 = nicht sicher genug
    static double Ziehe(double b) { double best = 0, wert = double.MaxValue; for (double q = Math.Floor(b * 4) / 4 - .25; q < b + .5; q += .25) { double w = Math.Abs(b - q) + (Math.Abs(q * 2 - Math.Round(q * 2)) > .01 ? .03 : 0); if (w < wert) { wert = w; best = q; } } return best; } // gerade Achtel haben einen kleinen Vorsprung
    // Das Tempo einer freien Aufnahme: Bei welchem liegen die Schläge am besten auf Sechzehnteln? Nahe am Tempo vom Set ist wahrscheinlicher
    public static double Tempo(double[] t, double um, out double guete) {
        guete = 0; if (t.Length < 4) return um; double best = um, wert = double.MinValue; for (double b = 62; b < 185; b *= 1.004) { double sech = 15 / b, x = 0, y = 0, ax = 0, ay = 0; foreach (double z in t) { double p = 2 * Math.PI * (z - t[0]) / sech; x += Math.Cos(p); y += Math.Sin(p); ax += Math.Cos(p / 2); ay += Math.Sin(p / 2); } double r = Math.Sqrt(x * x + y * y) / t.Length, ra = Math.Sqrt(ax * ax + ay * ay) / t.Length, w = r + .45 * ra - .5 * Math.Pow(Math.Log(b / um, 2), 2) - .12 * b / 120; if (w > wert) { wert = w; best = b; guete = Math.Max(r, ra); } } return best; }
    // Für ganze Kreise muss es genauer sein: Über viele Schläge summiert sich jeder kleine Fehler
    public static double Feiner(double[] t, double bpm) { double best = bpm, wert = -1; for (double b = bpm * .985; b < bpm * 1.015; b *= 1.0002) { double w = Einig(t.Select(x => (x - t[0]) * b / 60).ToArray(), .25); if (w > wert) { wert = w; best = b; } } return Math.Abs(best - Math.Round(best)) < .12 ? Math.Round(best) : best; }
    static double Takte(double bis) { double t = 4; while (t < bis - .13 && t < 32) t *= 2; return t; }
    void Schlagnoten() {
        var l = Einsaetze; if (l.Count == 0) return; bool frei = Schlaege <= 0; var s = l.Select(x => x.Platz).ToArray(); SchlagLang = frei ? Takte(s.Last() + .25) : Schlaege;
        var laut = new double[3]; for (int i = 0; i < l.Count; i++) laut[l[i].Trommel] = Math.Max(laut[l[i].Trommel], l[i].Kraft); double ganz = laut.Max(); var da = new Dictionary<int, LNote>();
        // Ein Sechzehntel vor der Eins: Gibt es keine Eins, war sie das, nur zu früh. Sonst ist es ein Auftakt und gehört ans Ende vom Kreis
        if (!frei) { bool eins = s.Any(x => Math.Abs(x) < .01); for (int i = 0; i < l.Count; i++) if (Math.Abs(s[i] + .25) < .01) s[i] = eins ? SchlagLang - .25 : 0; }
        for (int i = 0; i < l.Count; i++) { if (s[i] < -.01 || s[i] > SchlagLang - .01) continue; int tr = l[i].Trommel; if (EinKlang) { double p = s[i] % 4; tr = Math.Abs(p % 1) > .01 ? 2 : (int)Math.Round(p) % 2; } double db = 20 * Math.Log10(l[i].Kraft / (EinKlang ? ganz : Math.Sqrt(laut[l[i].Trommel] * ganz))); int k = (int)Math.Round(Math.Max(48, Math.Min(118, 108 + 2.4 * db))), wo = (int)Math.Round(s[i] * 4) * 100 + trommeln[tr]; LNote n; if (da.TryGetValue(wo, out n)) n.V = Math.Max(n.V, k); else da[wo] = new LNote { T = s[i], D = .25, M = trommeln[tr], V = k }; }
        Schlag = da.Values.OrderBy(n => n.T).ThenBy(n => n.M).ToList(); }

    // ---------- Tonhöhe, alle 10 Millisekunden ----------
    double[] ton, stark; double tor;
    // Für das Instrument: ein einzelner Ton oder alles, und wie hoch er ist. -1 = keine klare Höhe
    public int Teile { get { return Math.Max(Gesungen.Count, Einsaetze.Count); } }
    public void Stueck(bool eins, out double von, out double bis) {
        double ende = D.Length / (double)Rate; if (eins && Gesungen.Count > 0 && (IstMelodie || Einsaetze.Count == 0)) { var g = Gesungen.OrderByDescending(x => Math.Min(1.2, x.Bis - x.Von)).First(); von = Math.Max(0, g.Von - .02); bis = Math.Min(ende, g.Bis + .06); return; }
        if (eins && Einsaetze.Count > 0) { var e = Einsaetze.OrderByDescending(x => x.Kraft).First(); double nach = Einsaetze.Where(x => x.T > e.T + .12).Select(x => x.T - .015).DefaultIfEmpty(ende).First(); von = Math.Max(0, e.T - .006); bis = Math.Min(ende, Math.Min(nach, e.T + 1.5)); return; } Fund.Zuschnitt(new Wav { D = D, Rate = Rate }, false, out von, out bis); }
    public double Tonmitte(double von, double bis) { var l = new List<double>(); int a = Math.Max(0, (int)(von * 100)), b = Math.Min(ton == null ? 0 : ton.Length, (int)(bis * 100)); for (int t = a; t < b; t++) if (ton[t] > 0) l.Add(ton[t]); return l.Count < 7 || l.Count < (b - a) * .25 ? -1 : Quantil(l, .5); }
    IEnumerable<double> Tonhoehen() {
        int je = Rate / 100, zahl = D.Length / je; ton = new double[zahl]; stark = new double[zahl]; for (int t = 0; t < zahl; t++) { double s = 0; int z = 0; for (int i = Math.Max(0, t * je - je); i < Math.Min(D.Length, t * je + je); i++) { s += D[i] * D[i]; z++; } stark[t] = 10 * Math.Log10(s / Math.Max(1, z) + 1e-10); } double hoch = Quantil(stark, .97), still = Quantil(stark, .06); tor = Math.Max(hoch - 32, Math.Min(still + 9, hoch - 14)); yield return 0;
        const int stueck = 60, rand = 12; for (int von = 0; von < zahl; von += stueck) { // in Stücken, jedes mit etwas Rand
            bool leise = true; for (int t = von; t < Math.Min(zahl, von + stueck); t++) if (stark[t] > tor) leise = false; if (leise) continue; int a = Math.Max(0, von - rand), b = Math.Min(zahl, von + stueck + rand); var x = new float[(b - a) * je]; Array.Copy(D, a * je, x, 0, x.Length); double schritt; var f = Klangkunst.Grundton(new Wav { D = x, Rate = Rate }, out schritt); for (int t = von; t < Math.Min(zahl, von + stueck); t++) { int i = t - a; if (i < f.Length && f[i] > 0 && stark[t] > tor) ton[t] = 69 + 12 * Math.Log(f[i] / 440, 2); } yield return von / (double)zahl; } }

    // ---------- Aus dem Verlauf werden Töne ----------
    static readonly int[] weiss = { 0, 2, 4, 5, 7, 9, 11 }; static readonly double[] dur = { 1, .1, .55, .1, .7, .6, .1, .85, .1, .55, .1, .45 }, moll = { .8, .1, .5, .1, .75, .5, .1, .55, .1, 1, .1, .5 }; int key; double stimmung;
    // Zu welchem Ton jede Stelle gehört. Wechseln kostet etwas, darum bleibt ein Vibrato ein Ton
    int[] Weg(int von, int bis, int[] erlaubt, double wechsel) { int z = bis - von; var k = new double[erlaubt.Length]; var her = new int[z][]; for (int i = 0; i < z; i++) { double m = ton[von + i] - stimmung; int min = 0; for (int j = 1; j < k.Length; j++) if (k[j] < k[min]) min = j; double neu = k[min] + (i == 0 ? 0 : wechsel); her[i] = new int[k.Length]; for (int j = 0; j < k.Length; j++) { double a = m - erlaubt[j]; bool bleib = k[j] <= neu; her[i][j] = bleib ? j : min; k[j] = (bleib ? k[j] : neu) + Math.Min(6, a * a); } } var r = new int[z]; int b = Array.IndexOf(k, k.Min()); for (int i = z - 1; i >= 0; i--) { r[i] = erlaubt[b]; b = her[i][b]; } return r; }
    void Toene() {
        int zahl = ton.Length; Ausreisser(); double x = 0, y = 0; for (int t = 3; t < zahl - 3; t++) if (ton[t - 3] > 0 && ton[t] > 0 && ton[t + 3] > 0 && Math.Abs(ton[t + 3] - ton[t - 3]) < .35) { double p = 2 * Math.PI * ton[t]; x += Math.Cos(p); y += Math.Sin(p); } stimmung = x == 0 && y == 0 ? 0 : Math.Atan2(y, x) / (2 * Math.PI);
        var strecken = new List<int[]>(); for (int t = 0; t < zahl; ) { if (ton[t] <= 0) { t++; continue; } int e = t; while (e < zahl && ton[e] > 0) e++; if (e - t >= 5) strecken.Add(new[] { t, e }); t = e; } if (strecken.Count == 0) return; var alle = Enumerable.Range(28, 72).ToArray(); var wieviel = new double[12]; foreach (var s in strecken) foreach (int m in Weg(s[0], s[1], alle, 3)) wieviel[m % 12]++;
        // In welcher Tonart wurde gesungen? Mit dem Set im Ohr am ehesten in seiner
        double summe = wieviel.Sum(), best = double.MinValue; Func<int, double> drin = k => weiss.Sum(w => wieviel[(w + k + 12) % 12]) / summe; for (int k = -5; k <= 6; k++) { double d = 0, m = 0; for (int i = 0; i < 12; i++) { d += dur[i] * wieviel[(i + k + 12) % 12]; m += moll[i] * wieviel[(i + k + 12) % 12]; } double w = drin(k) + .3 * Math.Max(d, m) / summe - .004 * Math.Abs(k) + (Begleitet ? new[] { .3, .15, 0, 0, 0, 0, 0, 0, 0, 0, 0, .15 }[((k - Verschub) % 12 + 12) % 12] : 0); if (w > best) { best = w; key = k; } }
        var leiter = alle.Where(m => weiss.Contains(((m - key) % 12 + 12) % 12)).ToArray(); foreach (var s in strecken) { var w = Weg(s[0], s[1], leiter, 3.2); int von = 0; for (int i = 1; i <= w.Length; i++) if (i == w.Length || w[i] != w[von] || Neu(s[0] + i, s[0] + von)) { Gesungen.Add(new Gesang { Von = (s[0] + von) * .01, Bis = (s[0] + i) * .01, M = w[von] }); von = i; } } Glaette(); }
    // Einzelne Stellen, an denen die Messung eine Oktave danebenliegt
    void Ausreisser() { int z = ton.Length; for (int lauf = 0; lauf < 2; lauf++) for (int t = 1; t < z; t++) { if (ton[t] <= 0 || ton[t - 1] <= 0) continue; double d = ton[t] - ton[t - 1]; if (Math.Abs(Math.Abs(d) - 12) > 1.5) continue; int e = t; while (e < z && ton[e] > 0 && Math.Abs(ton[e] - ton[t]) < 2) e++; if (e - t <= 9 && (e >= z || ton[e] <= 0 || Math.Abs(ton[e] - ton[t - 1]) < 3)) for (int i = t; i < e; i++) ton[i] -= 12 * Math.Sign(d); } }
    // Wurde derselbe Ton neu angesungen? Dann gibt es eine kurze Delle in der Lautstärke
    bool Neu(int t, int seit) { if (t - seit < 7 || t + 5 >= stark.Length) return false; double tal = stark[t]; for (int i = t - 2; i <= t + 2; i++) if (stark[i] < tal) return false; double l = -99, r = -99; for (int i = Math.Max(seit, t - 14); i < t; i++) l = Math.Max(l, stark[i]); for (int i = t; i < Math.Min(stark.Length, t + 12); i++) r = Math.Max(r, stark[i]); double tief = Math.Min(l, r) - tal; if (tief < 3) return false; if (tief > 6.5) return true; int f = (int)((t * .01) * Rate / hop); double hoch = 0; for (int i = Math.Max(0, f - 3); i < Math.Min(fluss.Length, f + 14); i++) hoch = Math.Max(hoch, fluss[i]); return hoch > .16; }
    void Glaette() {
        var l = Gesungen; for (int i = 0; i < l.Count; i++) { int a = (int)(l[i].Von * 100), b = Math.Max(a + 1, (int)(l[i].Bis * 100)); double m = -99; for (int t = a; t < Math.Min(stark.Length, b); t++) m = Math.Max(m, stark[t]); l[i].Kraft = m; }
        for (int i = 0; i < l.Count; i++) { // ein Schleifer auf dem Weg zum nächsten Ton gehört zu diesem, eine kurze Lücke in der Messung ist keine Pause
            double lang = l[i].Bis - l[i].Von; bool vorn = i > 0 && l[i].Von - l[i - 1].Bis < .015, hinten = i + 1 < l.Count && l[i + 1].Von - l[i].Bis < .015; if (lang < .085 && hinten) { l[i + 1].Von = l[i].Von; l.RemoveAt(i--); continue; } if (lang < .085 && vorn) { l[i - 1].Bis = l[i].Bis; l.RemoveAt(i--); continue; } if (lang < .06) { l.RemoveAt(i--); continue; }
            if (i > 0 && l[i].M == l[i - 1].M && l[i].Von - l[i - 1].Bis > 0 && l[i].Von - l[i - 1].Bis < .05) { double tal = 99; for (int t = (int)(l[i - 1].Bis * 100); t <= (int)(l[i].Von * 100) && t < stark.Length; t++) tal = Math.Min(tal, stark[t]); if (tal > Math.Min(l[i].Kraft, l[i - 1].Kraft) - 4) { l[i - 1].Bis = l[i].Bis; l[i - 1].Kraft = Math.Max(l[i].Kraft, l[i - 1].Kraft); l.RemoveAt(i--); } } } }
    void Melodienoten() {
        var l = Gesungen; MelodieBpm = Bpm; if (l.Count == 0) return; double ab = Ab, g; bool frei = Schlaege <= 0; if (frei) { ab = l[0].Von; MelodieBpm = Tempo(l.Select(x => x.Von).ToArray(), Bpm, out g); if (g < .6) MelodieBpm = Bpm; } double f = MelodieBpm / 60, v = Versatz(l.Select(x => (x.Von - ab) * f).ToArray(), .25); if (Math.Abs(v) / f > .07) v = 0; double laut = l.Max(x => x.Kraft); var r = new List<LNote>(); var ende = new List<double>();
        foreach (var x in l) { double b = (x.Von - ab) * f - v, e = (x.Bis - ab) * f - v, t = Ziehe(b); if (t < 0) { if (e < .2) continue; t = 0; } if (r.Count > 0 && t <= r[r.Count - 1].T + .01) { double hier = e - b; if (hier < .3 * (ende[ende.Count - 1] - r[r.Count - 1].Ab)) continue; if (ende[ende.Count - 1] - r[r.Count - 1].Ab < .13) { r.RemoveAt(r.Count - 1); ende.RemoveAt(ende.Count - 1); } else t = r[r.Count - 1].T + .25; } if (!frei && t > Schlaege - .2) continue; r.Add(new LNote { T = t, Ab = b, M = x.M - key, V = (int)Math.Round(Math.Max(58, Math.Min(112, 106 + 2 * (x.Kraft - laut)))) }); ende.Add(e); }
        if (r.Count == 0) return; MelodieLang = frei ? Takte(Math.Max(r.Last().T + .25, Math.Round(ende.Last() * 4) / 4)) : Schlaege; for (int i = 0; i < r.Count; i++) { double bis = i + 1 < r.Count ? r[i + 1].T : MelodieLang, e = Math.Max(r[i].T + .25, Math.Round(ende[i] * 4) / 4); if (bis - e < .3) e = bis; r[i].D = Math.Min(e, bis) - r[i].T; r[i].Ab = 0; }
        // In eine Lage, in der die meisten Instrumente gut klingen
        double mitte = r.Sum(n => n.M * n.D) / r.Sum(n => n.D); int um = 12 * (int)Math.Round((68 - mitte) / 12); foreach (var n in r) n.M += um; Gerueckt = um - key; Melodie = r; }
}
}
