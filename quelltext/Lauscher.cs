// Hört einem echten Klavier übers Mikrofon zu und sagt, welche Tasten gedrückt wurden, auch mehrere zugleich. Nur Rechnung: kein Fenster, kein Gerät. Eingebaut wird es in LauscherSeite.cs
// So geht es: Ein Anschlag ist ein plötzlicher Zuwachs im Spektrum. Was danach neu dazukam, wird aus den Obertonreihen der 88 Tasten zusammengesetzt. Was ein Lied gerade erwartet, darf leiser sein, alles andere muss deutlich da sein
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
class Lauscher {
    public const int Rate = 44100, Tief = 21, Hoch = 108; const int Hop = 512, Kurz = 2048, Mittel = 4096, Lang = 8192, Ring = 32768, Je = 3; // Je: Fächer je Halbton
    const int Tasten = Hoch - Tief + 1, Faecher = (Tasten + 26) * Je;
    public Func<int[]> Erwartet; // was gerade dran ist, leer = freies Spiel
    public Action<int, int, double> An; public Action<int> Aus; // Taste, Stärke 1 bis 127, vor so vielen Sekunden angeschlagen
    public float Pegel { get; private set; } public double Stimmung { get { return stimmung; } } // um so viele Halbtöne ist das Klavier verstimmt
    readonly float[] ring = new float[Ring]; long zeit; int voll; readonly Fft kurz = new Fft(Kurz), lang = new Fft(Lang); readonly double[] re = new double[Lang], im = new double[Lang], fk = Fenster(Kurz), fm = Fenster(Mittel), fl = Fenster(Lang);
    static double[] Fenster(int n) { var w = new double[n]; for (int i = 0; i < n; i++) w[i] = .5 - .5 * Math.Cos(2 * Math.PI * (i + .5) / n); return w; }

    // ---------- Anschläge finden ----------
    const int KurzVon = 3, KurzBis = 260; /* 65 Hz bis 5,6 kHz */ readonly double[] vor = new double[KurzBis], vorvor = new double[KurzBis]; readonly double[] fluss = new double[24]; int flussNr; double f1, f2, boden = 1e-4; long letzter = -Rate; double lauteste = .02;
    class Schlag { public long T; public int Stufe; public double Staerke; public List<int> Schon = new List<int>(); } readonly List<Schlag> offen = new List<Schlag>();
    public void Nimm(float[] s) { float m = 0; foreach (var x in s) { float a = Math.Abs(x); if (a > m) m = a; } Pegel = m; foreach (var x in s) { ring[(int)(zeit & (Ring - 1))] = x; zeit++; if (++voll == Hop) { voll = 0; Schritt(); } } }
    void Schritt() { if (zeit < Kurz) return;
        double e = 0; for (int i = 0; i < Kurz; i++) { double x = ring[(int)((zeit - Kurz + i) & (Ring - 1))]; re[i] = x * fk[i]; im[i] = 0; e += x * x; } e = Math.Sqrt(e / Kurz); boden = e < boden ? boden * .9 + e * .1 : boden * 1.0015; boden = Math.Max(2e-5, Math.Min(.02, boden)); lauteste = Math.Max(.01, Math.Max(e, lauteste * .9998));
        kurz.Vor(re, im); double f = 0, g = 1 / (boden * 60 + lauteste * .8);
        for (int k = KurzVon; k < KurzBis; k++) { double y = Math.Log(1 + g * Math.Sqrt(re[k] * re[k] + im[k] * im[k])); double d = y - Math.Max(vor[k], vorvor[k]); if (d > 0) f += d; vorvor[k] = vor[k]; vor[k] = y; }
        // Höhepunkt des Zuwachses, deutlich über dem, was gerade üblich ist
        var sortiert = (double[])fluss.Clone(); Array.Sort(sortiert); double mitte = sortiert[sortiert.Length / 2]; bool spitze = f1 >= f && f1 > f2 && f1 > 1.6 * mitte + 2.2 && e > boden * 2.5 && e > 8e-5;
        long t = zeit - Kurz / 2 - Hop; if (spitze && t - letzter > Rate * .06 && zeit > Rate * .4) { /* das Einschalten selbst ist kein Anschlag */ letzter = t; offen.Add(new Schlag { T = t - Hop / 2, Staerke = f1 }); }
        fluss[flussNr = (flussNr + 1) % fluss.Length] = f; f2 = f1; f1 = f;
        for (int i = 0; i < offen.Count; i++) { var o = offen[i]; if (o.Stufe == 0 && zeit >= o.T + Vorn + Mittel) { o.Stufe = 1; Werte(o, false); } if (o.Stufe == 1 && zeit >= o.T + Vorn + Lang) { o.Stufe = 2; Werte(o, true); offen.RemoveAt(i--); } }
        if (++pruefNr % 4 == 0) Verklungen(); }
    const int Vorn = 256; int pruefNr;

    // ---------- Welche Tasten sind es? ----------
    // Obertonreihe einer Taste, wie sie in den Fächern aussieht. Klaviersaiten sind steif, deshalb liegen die Obertöne etwas zu hoch
    class Reihe { public int[] I; public double[] W; } static Reihe[] reihenM, reihenL; static readonly object schloss = new object();
    static double Steif(int m) { return m < 40 ? .0003 : .00012 * Math.Pow(2, (m - 40) / 9.0); }
    static double Hz(double m) { return 440 * Math.Pow(2, (m - 69) / 12); }
    static Reihe[] Reihen(int n) {
        var r = new Reihe[Tasten]; for (int t = 0; t < Tasten; t++) { var z = new double[Faecher]; int m = t + Tief; double f0 = Hz(m), b = Steif(m); for (int h = 1; h <= 14; h++) { double fr = h * f0 * Math.Sqrt(1 + b * h * h); if (fr > 9000) break; double mitte = Fach(fr), breit = Math.Max(.62, 1.05 * Rate / (double)n / fr * 12 / Math.Log(2) * Je), a = Math.Pow(h, -.55) * (h == 1 && m < 45 ? .5 : 1); for (int i = Math.Max(0, (int)(mitte - 4 * breit)); i <= Math.Min(Faecher - 1, (int)(mitte + 4 * breit)); i++) z[i] = Math.Max(z[i], a * Math.Exp(-.5 * (i - mitte) * (i - mitte) / (breit * breit))); }
            double s = z.Sum(); var da = Enumerable.Range(0, Faecher).Where(i => z[i] > s * 2e-4).ToArray(); s = da.Sum(i => z[i]); r[t] = new Reihe { I = da, W = da.Select(i => z[i] / s).ToArray() }; } return r; }
    static double Fach(double hz) { return (69 + 12 * Math.Log(hz / 440) / Math.Log(2) - Tief + .5) * Je - .5; }
    double[] Spektrum(long ab, int n) { var w = n == Lang ? fl : fm; Array.Clear(re, 0, Lang); Array.Clear(im, 0, Lang); if (ab >= 0 && ab >= zeit - Ring) for (int i = 0; i < n; i++) re[i] = ring[(int)((ab + i) & (Ring - 1))] * w[i]; lang.Vor(re, im); var a = new double[Lang / 2]; double g = 4.0 / n; for (int i = 0; i < a.Length; i++) a[i] = g * Math.Sqrt(re[i] * re[i] + im[i] * im[i]); return a; }
    double[] InFaecher(double[] a) { var z = new double[Faecher]; for (int i = 0; i < Faecher; i++) { double von = Hz((i - .5) / Je + Tief - .5 + .5 / Je + stimmung) * Lang / Rate, bis = Hz((i + .5) / Je + Tief - .5 + .5 / Je + stimmung) * Lang / Rate; if (bis >= a.Length - 2) break; double x = 0; if (bis - von < 1) { double p = (von + bis) / 2; int k = (int)p; x = a[k] + (a[k + 1] - a[k]) * (p - k); } else for (int k = (int)Math.Ceiling(von); k <= bis; k++) x = Math.Max(x, a[k]); z[i] = x; } return z; }
    double stimmung, stimmX, stimmY; // Das Klavier darf insgesamt verstimmt sein: gemerkt wird, wo die Spitzen zwischen den Halbtönen liegen
    void Stimme(double[] d) { double max = d.Max(); double x = 0, y = 0; for (int k = 25; k < 400; k++) if (d[k] > max * .15 && d[k] > d[k - 1] && d[k] >= d[k + 1]) { double p = (d[k + 1] - d[k - 1]) / (2 * (2 * d[k] - d[k - 1] - d[k + 1]) + 1e-12), m = 69 + 12 * Math.Log((k + p) * Rate / Lang / 440) / Math.Log(2), w = Math.Sqrt(d[k] / max) * Math.Min(1, k / 60.0), c = 2 * Math.PI * m; x += w * Math.Cos(c); y += w * Math.Sin(c); } stimmX = stimmX * .9 + x; stimmY = stimmY * .9 + y; if (Math.Sqrt(stimmX * stimmX + stimmY * stimmY) > 3) stimmung = Math.Atan2(stimmY, stimmX) / (2 * Math.PI); }
    class Ton { public int M; public long Seit; public double Spitze, Zuletzt; public int Leise; } readonly List<Ton> klingt = new List<Ton>(); public int[] Klingend { get { return klingt.Select(x => x.M).ToArray(); } }
    public double[] Gewicht; public string Protokoll; // für die Messung
    void Werte(Schlag o, bool genau) {
        int n = genau ? Lang : Mittel; long ab = o.T + Vorn; if (genau) foreach (var x in offen) if (x.T > o.T && x.T < ab + n - 1500) { if (x.T - ab < Mittel) return; n = Mittel; } // schon der nächste Anschlag darin
        if (genau && n != Lang) return; double[] neu = Spektrum(ab, n), alt = Spektrum(o.T - Vorn - n, n); var d = new double[neu.Length]; double summe = 0, vorher = 0; for (int i = 0; i < d.Length; i++) { d[i] = Math.Max(0, neu[i] - 1.05 * Math.Max(alt[i], Math.Max(i > 0 ? alt[i - 1] : 0, i + 1 < alt.Length ? alt[i + 1] : 0) * .9)); summe += d[i]; vorher += alt[i]; }
        if (summe < 1e-4) return; if (!genau) Stimme(d); var z = InFaecher(d); double spitze = z.Max(); if (spitze < boden * .5) return;
        // Einebnen: Kleine Mikrofone schlucken Bässe, jedes Klavier klingt anders. Was in seiner Umgebung herausragt, zählt
        var eben = new double[Faecher]; for (int i = 0; i < Faecher; i++) { double s = 0, w = 0; for (int k = Math.Max(0, i - 18); k <= Math.Min(Faecher - 1, i + 18); k++) { double g = 1 - Math.Abs(k - i) / 19.0; s += g * z[k] * z[k]; w += g; } eben[i] = z[i] / (Math.Pow(Math.Sqrt(s / w), .6) * Math.Pow(spitze, .4) + spitze * .02); }
        Reihe[] r; lock (schloss) r = genau ? reihenL ?? (reihenL = Reihen(Lang)) : reihenM ?? (reihenM = Reihen(Mittel)); var a = Zerlege(eben, r); Gewicht = a; double groesst = a.Max(); if (groesst <= 0) return;
        var soll = Erwartet == null ? null : Erwartet(); var ist = new List<int>(); double staerkste = 0; var kraft = new double[Tasten]; for (int t = 0; t < Tasten; t++) if (a[t] > groesst * .1) staerkste = Math.Max(staerkste, kraft[t] = Kraft(d, t + Tief));
        bool nach = o.T - davor < Rate * .13; // kurz nach einem Anschlag: meist nur sein Nachschwingen
        for (int t = 0; t < Tasten; t++) {
            int m = t + Tief; bool gilt = soll != null && Array.IndexOf(soll, m) >= 0; double q = a[t] / groesst; if (q < (gilt ? genau ? .12 : .16 : genau || nach ? .5 : .42)) continue; if (m < Bass && !genau) continue; // tiefe Töne liegen zu eng beieinander, sie brauchen das lange Fenster
            if (!gilt && t > 0 && t < Tasten - 1 && (a[t] < a[t - 1] || a[t] < a[t + 1])) continue; if (kraft[t] < staerkste * (gilt ? .04 : .1) || nach && !gilt && kraft[t] < davorKraft * .35) continue;
            double war = Kraft(alt, m); if (klingt.Any(x => x.M == m && o.T - x.Seit < Rate * .15) || Kraft(neu, m) < (gilt ? 1.12 : 1.4) * war) continue; // klang schon vorher
            if (Rein(d, m, gilt)) ist.Add(m); }
        // Oberton oder eigene Taste? Ohne Hinweis aus dem Lied gilt im Zweifel: Oberton
        foreach (int m in ist.ToArray()) { if (soll != null && soll.Contains(m)) continue; foreach (int h in obertoene) { int u = m - h - Tief; if (u < 0) break; bool tief = u + Tief < Bass && !genau; if (a[u] > a[m - Tief] * (tief ? .12 : h == 12 ? .8 : .1) && (tief || ist.Contains(m - h) || klingt.Any(x => x.M == m - h && o.T - x.Seit < Rate * .3))) { ist.Remove(m); break; } } }
        if (!genau) { davor = o.T; davorKraft = staerkste; }
        double alter = (zeit - o.T) / (double)Rate; int v = (int)Math.Max(25, Math.Min(120, 100 + 40 * Math.Log10(Math.Max(1e-6, spitze) / Math.Max(1e-6, laut))));  laut = Math.Max(spitze, laut * .995);
        foreach (int m in ist.OrderBy(x => soll != null && soll.Contains(x) ? 0 : 1)) { if (o.Schon.Contains(m)) continue; o.Schon.Add(m); klingt.RemoveAll(x => x.M == m); klingt.Add(new Ton { M = m, Seit = o.T, Spitze = Kraft(neu, m) }); if (An != null) An(m, v, alter); } }
    double laut = .01; const int Bass = 43; long davor = -Rate; double davorKraft; static readonly int[] obertoene = { 12, 19, 24, 28, 31, 34, 36 };
    // Klingt da wirklich eine Saite? Dann ragen ihre Teiltöne über die Lücken dazwischen. Klopfen und Rauschen füllen auch die Lücken
    bool Rein(double[] d, int m, bool gilt) {
        double f0 = Hz(m + stimmung) * Lang / Rate, b = Steif(m), eins = 0, groesst = 0; int gut = 0, alle = 0, bis = m < Bass ? 10 : 6;
        for (int h = 1; h <= bis; h++) { double p = h * f0 * Math.Sqrt(1 + b * h * h), l = Math.Min(f0 * .5, p * .06); int k = (int)Math.Round(p); if (k + l + 2 >= d.Length || k * (double)Rate / Lang > 5500) break; double an = Math.Max(d[k], Math.Max(d[k - 1], d[k + 1])); if (h == 1) eins = an; groesst = Math.Max(groesst, an); if (m < Bass && h == 1) continue; alle++; if (an > Math.Max(Mitte(d, p - l), Mitte(d, p + l)) * 1.6) gut++; }
        if (m >= 52 && eins < groesst * (gilt ? .03 : .06)) return false; /* ohne Grundton ist es eine höhere Taste */ return alle == 0 || gut >= (gilt || m < Bass ? (alle + 2) / 3 : (alle + 1) / 2); }
    static double Mitte(double[] d, double p) { int k = Math.Max(1, (int)Math.Round(p)); return (d[k - 1] + d[k] + d[k + 1]) / 3; }
    // Nichtnegative Zerlegung, die üblichen multiplikativen Schritte. Summe jeder Reihe ist 1
    static double[] Zerlege(double[] z, Reihe[] r) {
        var a = new double[Tasten]; var y = new double[Faecher]; double s = z.Sum() / Tasten; for (int t = 0; t < Tasten; t++) a[t] = s;
        for (int lauf = 0; lauf < 40; lauf++) { Array.Clear(y, 0, Faecher); double klein = lauf < 6 ? 0 : a.Max() * .002; for (int t = 0; t < Tasten; t++) { if (a[t] <= klein) { a[t] = 0; continue; } var q = r[t]; double x = a[t]; for (int i = 0; i < q.I.Length; i++) y[q.I[i]] += x * q.W[i]; } for (int i = 0; i < Faecher; i++) y[i] = y[i] > 1e-9 ? z[i] / y[i] : 0; for (int t = 0; t < Tasten; t++) if (a[t] > 0) { var q = r[t]; double x = 0; for (int i = 0; i < q.I.Length; i++) x += q.W[i] * y[q.I[i]]; a[t] *= x; } } return a; }

    // ---------- Losgelassen: Der Ton ist weg oder plötzlich viel leiser ----------
    double Kraft(double[] a, int m) { double s = 0, f0 = Hz(m + stimmung), b = Steif(m); for (int h = 1; h <= 4; h++) { double p = h * f0 * Math.Sqrt(1 + b * h * h) * Lang / Rate; int k = (int)Math.Round(p); if (k + 1 >= a.Length) break; double x = Math.Max(a[k], Math.Max(a[k - 1], a[k + 1])); s += x * x; } return Math.Sqrt(s); }
    void Verklungen() { if (klingt.Count == 0) return; var a = Spektrum(zeit - Mittel, Mittel); for (int i = klingt.Count - 1; i >= 0; i--) { var x = klingt[i]; if (zeit - x.Seit < Vorn + Mittel + 1000) continue; double k = Kraft(a, x.M); if (k > x.Spitze) x.Spitze = k; bool weg = k < x.Spitze * .05 || k < boden * .4 || x.Zuletzt > 0 && k < x.Zuletzt * .35 && k < x.Spitze * .3; x.Leise = weg ? x.Leise + 1 : 0; x.Zuletzt = k; if (x.Leise >= 1) { klingt.RemoveAt(i); if (Aus != null) Aus(x.M); } } }
}
}
