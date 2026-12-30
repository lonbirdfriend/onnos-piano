// Aus einer Aufnahme wird ein Instrument: erkennen, was es ist, den Ton finden, stimmen und endlos halten
//
// Ein Stück der Aufnahme im Kreis laufen zu lassen, pumpt fast immer, und hohe Tasten klängen nach Micky-Maus. Darum wird der Klang zerlegt: Die Klangfarbe (wie stark welche Höhe ist, alle 20 ms)
// bleibt auf jeder Taste, wo sie ist, und die Teiltöne werden für jede Taste neu daruntergelegt. In der Nähe des eigenen Tons beginnt die Taste mit der echten Aufnahme und geht dann in den Kreis über.
// Aus einem Geräusch ohne Ton wird so ein Ton mit dessen Farbe, spielbar vom Bass bis zur Melodie; das Geräusch selbst sitzt vorn als Anschlag.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klavier {
// Was in einer Aufnahme steckt. Ton: MIDI, auf Cent genau, -1 = keiner. Von, Bis: das Stück (Sekunden), in dem er am ruhigsten steht
class Fundstueck { public const string Melodie = "melodie", Klopfen = "klopfen", EinTon = "ton", Geraeusch = "geraeusch"; public string Art = Geraeusch; public double Ton = -1, Von, Bis, Sicher; public int Schlaege, Toene; public bool Verklingt; /* angeschlagen, nicht gehalten: wie eine Tasse, nicht wie eine Stimme */ }

static class SynthAufnahme {
    const int Rate = 44100, Hop = 882, Fenster = 2048, Kreis = 65536; const double Laengste = 6;
    public static bool Da(string name) { try { return File.Exists(EigeneKlaenge.Datei(name)); } catch (ArgumentException) { return false; } }
    public static string Stand(string name) { try { var f = new FileInfo(EigeneKlaenge.Datei(name)); return f.Exists ? f.LastWriteTimeUtc.Ticks + "|" + f.Length : "fehlt"; } catch (ArgumentException) { return "fehlt"; } }
    static float[] Lade(string name) { var k = Klangdatei.Lies(EigeneKlaenge.Datei(name)); return Glatt(k.L, k.R, k.Rate); }
    static float[] Glatt(float[] l, float[] r, int rate) { int n = (int)Math.Min(Laengste * Rate, l.Length * (long)Rate / rate); var d = new float[n]; double je = rate / (double)Rate; for (int i = 0; i < n; i++) { double p = i * je; int a = (int)p; double t = p - a; int b = Math.Min(l.Length - 1, a + 1); double x = l[a] + (l[b] - l[a]) * t; if (r != null) x = .5 * (x + r[a] + (r[b] - r[a]) * t); d[i] = (float)x; }
        float max = 0; foreach (var x in d) max = Math.Max(max, Math.Abs(x)); if (max < 1e-5) return new float[Rate / 10]; int von = 0, bis = n; while (von < n && Math.Abs(d[von]) < max * .02f) von++; while (bis > von && Math.Abs(d[bis - 1]) < max * .01f) bis--; von = Math.Max(0, von - 60); var o = new float[Math.Max(2205, bis - von)]; for (int i = 0; i < o.Length && von + i < n; i++) o[i] = d[von + i] / max; return o; }

    // ---------- Was ist das? ----------
    public static Fundstueck Erkenne(Wav w) { return Erkenne(Glatt(w.D, null, w.Rate)); }
    static double Midi(double hz) { return 69 + 12 * Math.Log(hz / 440, 2); }
    static Fundstueck Erkenne(float[] d) {
        var r = new Fundstueck(); double schritt; var f = Klangkunst.Grundton(new Wav { D = d, Rate = Rate }, out schritt); int n = f.Length, je = (int)(schritt * Rate); var e = new double[n]; for (int i = 0; i < n; i++) { double s = 0; for (int j = i * je; j < Math.Min(d.Length, (i + 1) * je); j++) s += d[j] * (double)d[j]; e[i] = Math.Sqrt(s / je); } double max = Math.Max(1e-9, e.Max()); int laut = e.Count(x => x > max * .1);
        // Pfeifen liegt höher, als die Stimmerkennung sucht: Steht fast alles in einer einzigen Linie, ist das der Ton
        if (Enumerable.Range(0, n).Count(i => e[i] > max * .1 && f[i] > 0) < laut * .5) { var g = Linie(d, n, je); if (Enumerable.Range(0, n).Count(i => e[i] > max * .1 && g[i] > 0) > laut * .5) f = g; }
        // Anschläge: Es wird plötzlich viel lauter als eben noch
        int ruhe = -99; for (int i = 0; i < n; i++) { double davor = 1e9; for (int j = Math.Max(0, i - 6); j < i - 1; j++) davor = Math.Min(davor, e[j]); if (i < 3) davor = i == 0 ? 0 : 1e9; if (e[i] > max * .16 && e[i] > davor * 3 && i - ruhe > 8) { r.Schlaege++; ruhe = i; } }
        int klingt = 0; var m = new double[n]; for (int i = 0; i < n; i++) { m[i] = f[i] > 0 && e[i] > max * .06 ? Midi(f[i]) : -1; if (m[i] >= 0) klingt++; } r.Sicher = klingt / (double)Math.Max(1, laut);
        // Ruhige Stücke: mindestens 90 ms, in denen der Ton nicht mehr als einen Halbton wandert
        var l = new List<double[]>(); for (int i = 0; i < n; ) { if (m[i] < 0) { i++; continue; } double mitte = m[i]; int a = i, z = 1; i++; while (i < n && m[i] >= 0 && Math.Abs(m[i] - mitte) < .7) { mitte += (m[i] - mitte) / Math.Min(20, ++z); i++; } if (i - a >= 9) l.Add(new[] { a, i, Median(m, a, i), e.Skip(a).Take(i - a).Average() }); }
        if (l.Count > 0) { var best = l.OrderByDescending(x => (x[1] - x[0]) * Math.Sqrt(x[3])).First(); r.Von = best[0] * schritt; r.Bis = best[1] * schritt; r.Ton = best[2]; var haupt = l.Where(x => x[1] - x[0] >= 10).ToList(); double ton = -99; foreach (var x in haupt) { if (Math.Abs(x[2] - ton) > .8) r.Toene++; ton = x[2]; } double tief = haupt.Select(x => x[2]).DefaultIfEmpty(0).Min(), hoch = haupt.Select(x => x[2]).DefaultIfEmpty(0).Max(); bool echt = r.Sicher > .45 && l.Sum(x => x[1] - x[0]) > laut * .4; if (echt && r.Ton >= 0) r.Ton += 12 * Oktave(d, (int)((r.Von + r.Bis) * .5 * Rate), SynthBau.Hz(r.Ton)); if (echt) r.Art = r.Toene >= 3 && hoch - tief > 1.3 ? Fundstueck.Melodie : Fundstueck.EinTon; else r.Ton = -1; }
        { int a = (int)(r.Von / schritt), b = Math.Max(a + 1, (int)(r.Bis / schritt)); if (r.Ton >= 0) { double vorn = e.Skip(a).Take(Math.Max(3, (b - a) / 4)).Max(), hinten = e.Skip(b - Math.Max(3, (b - a) / 4)).Take(Math.Max(3, (b - a) / 4)).Average(); r.Verklingt = hinten < vorn * .3; } }
        if (r.Art == Fundstueck.EinTon && r.Schlaege >= 3) r.Art = Fundstueck.Klopfen; double sek = n * schritt; if (r.Art == Fundstueck.Geraeusch && r.Schlaege < 6 * Math.Max(1, sek) && (r.Schlaege >= 2 || r.Schlaege == 1 && laut < 18)) r.Art = Fundstueck.Klopfen; return r; }
    // Steht auf den ungeraden Obertönen fast nichts, liegt der wirkliche Ton eine Oktave höher
    static int Oktave(float[] d, int mitte, double hz) { Func<double, double> kraft = f => { double a = 0, b = 0; for (int i = 0; i < 4096; i++) { int p = mitte - 2048 + i; if (p < 0 || p >= d.Length) continue; double x = d[p] * (.5 - .5 * Math.Cos(2 * Math.PI * i / 4096)); a += x * Math.Cos(2 * Math.PI * f * i / Rate); b += x * Math.Sin(2 * Math.PI * f * i / Rate); } return a * a + b * b; }; int o = 0; while (o < 3 && hz < 2000 && kraft(hz) + kraft(3 * hz) + kraft(5 * hz) < .01 * (kraft(2 * hz) + kraft(4 * hz))) { o++; hz *= 2; } return o; }
    static double Median(double[] m, int a, int b) { var x = m.Skip(a).Take(b - a).OrderBy(y => y).ToArray(); return x[x.Length / 2]; }
    static double[] Linie(float[] d, int n, int je) { var r = new double[n]; var fft = new Fft(1024); var re = new double[1024]; var im = new double[1024]; for (int i = 0; i < n; i++) { int a = i * je + je / 2 - 512; double ganz = 0; for (int j = 0; j < 1024; j++) { int p = a + j; re[j] = p < 0 || p >= d.Length ? 0 : d[p] * (.5 - .5 * Math.Cos(2 * Math.PI * j / 1024)); im[j] = 0; } fft.Vor(re, im); int k0 = 0; double best = 0; var b = new double[512]; for (int k = 6; k < 511; k++) { b[k] = re[k] * re[k] + im[k] * im[k]; ganz += b[k]; if (b[k] > best) { best = b[k]; k0 = k; } } if (k0 < 8 || k0 > 500 || b[k0 - 2] + b[k0 - 1] + b[k0] + b[k0 + 1] + b[k0 + 2] < .7 * ganz) continue; double x = Math.Log(b[k0 - 1] + 1e-20), y = Math.Log(b[k0] + 1e-20), z = Math.Log(b[k0 + 1] + 1e-20); r[i] = (k0 + .5 * (x - z) / (x - 2 * y + z)) * Rate / 1024; } return r; }

    // Ein Klang aus einer Aufnahme, wie er zu ihr passt: Kurzes verklingt, Langes bleibt stehen
    // art: „bass“ für denselben Klang als Bass. Beide teilen sich eine Klangdatei, der zweite ist also sofort da
    public static Synth Vorschlag(string name, Fundstueck f, string art = null) { bool steht = f.Ton >= 0 && !f.Verklingt && f.Art != Fundstueck.Klopfen && f.Bis - f.Von > .35, bass = art == "bass"; return new Synth().Neu((s, v) => { s.Welle = "aufnahme"; s.Aufnahme = name; s.Art = art ?? (steht ? "lead" : "zupfer"); if (bass) { v[Synth.Filter] = 2200; v[Synth.Guete] = 1; v[Synth.Lage] = -12; } v[Synth.Dynamik] = 900; v[Synth.Folgt] = 0; v[Synth.An] = .003; v[Synth.Aus] = steht ? .25 : .5; if (!steht) { v[Synth.Ab] = 1.1; v[Synth.Rest] = 0; } v[Synth.Hall] = .08; v[Synth.Laut] = steht ? 1 : 5; }); }

    // ---------- Zerlegen: Farbe über die Zeit ----------
    sealed class Farbe { public double[][] Bild; /* je 20 ms: Stärke bei k * Rate / Fenster */ public double[] Ruhig, Pegel; public double[] X; public double Ton; public bool Hat; public int Steht, Ende; }
    static double Hz(double ton) { return SynthBau.Hz(ton); }
    static Farbe Zerlege(float[] roh, Fundstueck f) {
        var r = new Farbe { X = roh.Select(x => (double)x).ToArray(), Hat = f.Ton >= 0, Ton = f.Ton >= 0 ? f.Ton : 60 }; int bis = f.Hat() ? (int)(f.Bis * Rate) : roh.Length; if (f.Hat()) { int von = (int)(f.Von * Rate); if (f.Art == Fundstueck.Melodie || f.Von > .5) { int a = Math.Max(0, von - 900); r.X = r.X.Skip(a).Take(bis - a).ToArray(); r.Steht = von - a; } else { r.X = r.X.Take(Math.Max(bis, 2205)).ToArray(); r.Steht = von; } } r.Ende = r.X.Length;
        double f0 = Hz(r.Ton), bin = Rate / (double)Fenster; int zahl = Math.Max(2, r.X.Length / Hop + 1), h = Fenster / 2; var fft = new Fft(Fenster); r.Bild = new double[zahl][]; double[] re = new double[Fenster], im = new double[Fenster]; int breit = r.Hat ? Math.Max(1, (int)(f0 * .5 / bin)) : 2;
        for (int i = 0; i < zahl; i++) { for (int j = 0; j < Fenster; j++) { int p = i * Hop + j - h; re[j] = p < 0 || p >= r.X.Length ? 0 : r.X[p] * (.5 - .5 * Math.Cos(2 * Math.PI * j / Fenster)); im[j] = 0; } fft.Vor(re, im); var b = new double[h + 1]; for (int k = 1; k <= h; k++) b[k] = Math.Sqrt(re[k] * re[k] + im[k] * im[k]) * 4 / Fenster; var g = new double[h + 1];
            // Mit Ton: von Oberton zu Oberton verbunden. Ohne: über eine Terz gemittelt
            if (r.Hat) { double va = 0; int vk = 0; for (int o = 1; o * f0 < Rate / 2 - 200; o++) { int c = (int)Math.Round(o * f0 / bin), w = Math.Max(1, Math.Min(breit, 2 + c / 60)); double a = 0; for (int k = Math.Max(1, c - w); k <= Math.Min(h, c + w); k++) a = Math.Max(a, b[k]); if (o == 1) va = a * .7; for (int k = vk; k <= Math.Min(h, c); k++) g[k] = va + (a - va) * (c == vk ? 1 : (k - vk) / (double)(c - vk)); va = a; vk = c; } }
            else for (int k = 1; k <= h; k++) { int w = Math.Max(2, k / 9), a = Math.Max(1, k - w), z = Math.Min(h, k + w); double s = 0; for (int j = a; j <= z; j++) s += b[j] * b[j]; g[k] = Math.Sqrt(s / (z - a + 1)) * 1.6; } r.Bild[i] = g; }
        var staerke = r.Bild.Select(g => g.Sum(x => x * x)).ToArray(); double max = staerke.Max(); var ruhig = new double[h + 1]; double sum = 0; int ab = r.Hat ? r.Steht / Hop : 0; for (int i = 0; i < zahl; i++) { double v = staerke[i] / Math.Max(1e-20, max); if (i < ab || v < .05) continue; /* gleich viel aus jedem Moment, egal wie laut er war */ double g = Math.Sqrt(v) / Math.Sqrt(staerke[i]); if (!r.Hat) g *= v; for (int k = 0; k <= h; k++) ruhig[k] += r.Bild[i][k] * r.Bild[i][k] * g * g; sum += r.Hat ? v : v * v * v; } double q = Math.Sqrt(max) / Math.Sqrt(Math.Max(1e-20, sum)) * (sum > 0 ? 1 : 0); for (int k = 0; k <= h; k++) ruhig[k] = Math.Sqrt(ruhig[k]) * q; r.Ruhig = ruhig; double steht = Math.Sqrt(Math.Max(1e-20, ruhig.Sum(x => x * x))); r.Pegel = staerke.Select(x => Math.Min(1.5, Math.Sqrt(x) / steht)).ToArray(); return r; }
    static bool Hat(this Fundstueck f) { return f.Ton >= 0; }
    static double Bei(double[] g, double hz) { double p = hz * Fenster / Rate; int i = (int)p; return i >= g.Length - 1 ? 0 : g[i] + (g[i + 1] - g[i]) * (p - i); }

    // ---------- Für jede Taste neu zusammensetzen ----------
    static Probe2 Taste(Farbe a, int ton) {
        double f0 = Hz(ton), ab = ton - a.Ton; int grund = 2 * (int)Math.Round(f0 * Kreis / Rate / 2), rate = (int)Math.Round(f0 * Kreis / grund); bool echt = a.Hat && Math.Abs(ab) <= 4.5; int zahl = Math.Min(a.Hat ? 64 : 48, (int)(15500 / f0)); if (f0 < 90) zahl = Math.Min(140, (int)(9000 / f0));
        var st = new double[zahl + 1]; for (int o = 1; o <= zahl; o++) st[o] = Bei(a.Ruhig, o * f0); // Tief gespielt fehlt vielen Aufnahmen unten herum alles: ein wenig Grundton dazu
        double kraft = Math.Sqrt(st.Sum(y => y * y)); if (kraft < 1e-9) { st[1] = kraft = 1; } if (f0 < 260 && !echt) { double soll = kraft * (a.Hat ? .3 : .55); if (st[1] < soll) st[1] = soll; if (zahl > 1 && st[2] < soll * .6) st[2] = soll * .6; } else if (!a.Hat && !echt && st[1] < kraft * .5) st[1] = kraft * .5;
        // Der Kreis: Jeder Oberton steckt in drei Nachbarlinien. Das atmet ein wenig, pumpt aber nicht
        var re = new double[Kreis]; var im = new double[Kreis]; var ph = new double[zahl + 1]; uint z = (uint)(ton * 7919 + 5); Func<double> w = () => { z ^= z << 13; z ^= z >> 17; z ^= z << 5; return z / 4294967296.0; }; for (int o = 1; o <= zahl; o++) { ph[o] = 2 * Math.PI * w(); int k = o * grund; if (k + 1 >= Kreis / 2) break; Action<int, double, double> dazu = (b, s, p) => { re[b] += s * Math.Cos(p); im[b] -= s * Math.Sin(p); }; dazu(k, st[o], ph[o]); if (o > 2) { dazu(k + 1, st[o] * .09, 6.28 * w()); dazu(k - 1, st[o] * .09, 6.28 * w()); } }
        SynthBau.Zurueck(ref re, ref im); double lk = Staerke(re, 0, Kreis);
        // Vorn: so lange, wie sich die Farbe noch bewegt
        int an = (int)(Math.Min(a.Hat ? .9 : .6, Math.Max(.12, a.Ende / (double)Rate - .06)) * rate), blende = Math.Min(an / 2, (int)(.12 * rate)); var x = new double[an + Kreis + 24]; for (int i = 0; i < x.Length; i++) x[i] = re[((i - an) % Kreis + Kreis) % Kreis];
        var vorn = new double[an]; if (echt) { double je = Math.Pow(2, ab / 12) * Rate / rate; for (int i = 0; i < an; i++) vorn[i] = Mitte(a.X, i * je); }
        else { for (int o = 1; o <= zahl; o++) { double wo = 2 * Math.PI * o * grund / Kreis, co = Math.Cos(wo), si = Math.Sin(wo), p = ph[o] - wo * an, c = Math.Cos(p), s = Math.Sin(p); double hop = rate * Hop / (double)Rate, v = Mindest(a, 0, o, st[o], o * f0); int fertig = 0; for (int b = 0; fertig < an; b++) { int bis = Math.Min(an, (int)((b + 1) * hop)); double n = Mindest(a, b + 1, o, st[o], o * f0), d = (n - v) / Math.Max(1, bis - fertig); for (int i = fertig; i < bis; i++) { vorn[i] += v * c; v += d; double t = c * co - s * si; s = s * co + c * si; c = t; } fertig = bis; v = n; } }
            // Das Geräusch selbst sitzt als Anschlag davor, kaum verstimmt
            if (!a.Hat) { double je = Math.Pow(2, Math.Max(-12, Math.Min(12, ton - 60)) / 40.0) * Rate / rate; for (int i = 0; i < an; i++) vorn[i] = vorn[i] * .8 + .55 * Mitte(a.X, i * je) * Math.Exp(-i / (.09 * rate)); } }
        // Beide Hälften gleich laut, wo sie ineinandergehen
        double lv = Staerke(vorn, an - blende - blende / 2, blende), g = lv < 1e-7 ? 1 : Math.Max(.25, Math.Min(a.Hat ? 4 : 1.6, lk / lv)); if (!a.Hat) { double m = 0; int happen = rate / 50; for (int i = 0; i + happen < an; i += happen) m = Math.Max(m, Staerke(vorn, i, happen)); g = m < 1e-7 ? 1 : lk * 1.25 / m; }
        for (int i = 0; i < an; i++) { double t = Math.Max(0, Math.Min(1, (i - (an - blende)) / (double)blende)), rest = a.Hat ? 0 : Math.Min(1, i / (.1 * rate)); /* ohne Ton steht der Kreis schon früh darunter, sonst reißt es */ double kr = Math.Max(Math.Sin(t * Math.PI / 2), rest * .85); x[i] = vorn[i] * g * Math.Cos(t * Math.PI / 2) + x[i] * kr; }
        for (int i = 0; i < 40; i++) x[i] *= i / 40.0; double laut = SynthBau.Lautheit(x, 0, a.Hat ? x.Length : (int)(rate * .35), rate), spitze = x.Max(y => Math.Abs(y)), mal = Math.Min(SynthBau.Ziel / Math.Max(1e-9, laut), .96 / Math.Max(1e-9, spitze)); return new Probe2 { D = x.Select(y => (short)Math.Round(y * mal * 32767)).ToArray(), Rate = rate, Grund = ton, Von = an, Bis = an + Kreis }; }
    // Was dem Kreis unten dazugegeben wird, gehört von Anfang an dazu, sonst setzt es hörbar später ein
    static double Mindest(Farbe a, int b, int o, double steht, double hz) { double v = Stark(a, b, hz); return o > 2 || b >= a.Bild.Length ? v : Math.Max(v, steht * a.Pegel[b]); }
    static double Stark(Farbe a, int b, double hz) { return b >= a.Bild.Length ? a.Hat ? Bei(a.Ruhig, hz) : 0 : Bei(a.Bild[b], hz); }
    static double Mitte(double[] x, double p) { int i = (int)p; if (i >= x.Length - 2) return 0; double t = p - i; return x[i] + (x[i + 1] - x[i]) * t; }
    static double Staerke(double[] x, int von, int lang) { double q = 0; von = Math.Max(0, von); int bis = Math.Min(x.Length, von + lang); for (int i = von; i < bis; i++) q += x[i] * x[i]; return Math.Sqrt(q / Math.Max(1, bis - von)); }

    public static byte[] Baue(Synth s) { return Baue(Lade(s.Aufnahme), s); }
    public static byte[] Baue(Wav w, Synth s) { return Baue(Glatt(w.D, null, w.Rate), s); }
    static byte[] Baue(float[] d, Synth s) { var f = Erkenne(d); var a = Zerlege(d, f); var pr = new List<Probe2>(); var zo = new List<Zone2>(); var mod = SynthBau.Mod(s); for (int ton = 30; ton <= 96; ton += 6) { pr.Add(Taste(a, ton)); zo.Add(new Zone2 { Unten = ton == 30 ? 0 : ton - 3, Oben = ton == 96 ? 127 : ton + 2, Probe = pr.Count - 1, Mod = mod }); } return Sf2.Baue(pr, zo); }
}
}
