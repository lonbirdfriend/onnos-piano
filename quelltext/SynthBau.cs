// Baut aus der Quelle eines Klangs (Synth.Quelle) eine Klangdatei: für je sechs Tasten eine Welle, die nahtlos im Kreis läuft und nur Obertöne enthält, die das Ohr und die Abtastrate vertragen
// Nahtlos ist sie von selbst: Jeder Teilton passt in den Kreis genau ganzzahlig oft hinein. Darum braucht es keine Überblendung, und nichts pumpt
// Alles, was sich am Regler drehen lässt, steht nicht in der Datei, sondern kommt vom Kanal (SynthRegler.cs)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Klavier {
class Probe2 { public short[] D; public int Rate = 44100, Grund = 60, Von, Bis; /* Kreis, Bis = 0: keiner */ }
class Zone2 { public int Unten, Oben = 127, Probe; public int[][] Gen = new int[0][], Mod = new int[0][]; /* Gen: Nummer, Wert. Mod: Quelle, Ziel, Menge */ }
static class Sf2 {
    static byte[] N20(string t) { var b = new byte[20]; Encoding.ASCII.GetBytes(t.Length > 19 ? t.Substring(0, 19) : t).CopyTo(b, 0); return b; }
    static byte[] Bau(Action<BinaryWriter> a) { var m = new MemoryStream(); var w = new BinaryWriter(m); a(w); w.Flush(); return m.ToArray(); }
    static byte[] Chunk(string id, byte[] b) { return Bau(w => { w.Write(Encoding.ASCII.GetBytes(id)); w.Write(b.Length); w.Write(b); if ((b.Length & 1) == 1) w.Write((byte)0); }); }
    static byte[] Liste(string id, params byte[][] l) { return Chunk("LIST", Bau(w => { w.Write(Encoding.ASCII.GetBytes(id)); foreach (var x in l) w.Write(x); })); }
    public static byte[] Baue(List<Probe2> proben, List<Zone2> zonen) {
        const int rand = 48; int ganz = proben.Sum(p => p.D.Length + rand); var ton = new byte[ganz * 2]; var ort = new int[proben.Count]; int pos = 0; for (int i = 0; i < proben.Count; i++) { ort[i] = pos; Buffer.BlockCopy(proben[i].D, 0, ton, pos * 2, proben[i].D.Length * 2); pos += proben[i].D.Length + rand; }
        Action<BinaryWriter, int, int> gen = (w, op, v) => { w.Write((short)op); w.Write((ushort)(v & 0xFFFF)); }; var info = Liste("INFO", Chunk("ifil", new byte[] { 2, 0, 1, 0 }), Chunk("isng", Encoding.ASCII.GetBytes("EMU8000\0")), Chunk("INAM", N20("Klang")));
        var pdta = Liste("pdta",
            Chunk("phdr", Bau(w => { w.Write(N20("Klang")); w.Write(new byte[18]); w.Write(N20("EOP")); w.Write((short)0); w.Write((short)0); w.Write((short)1); w.Write(new byte[12]); })), Chunk("pbag", Bau(w => { w.Write((short)0); w.Write((short)0); w.Write((short)1); w.Write((short)0); })), Chunk("pmod", new byte[10]), Chunk("pgen", Bau(w => { gen(w, 41, 0); gen(w, 0, 0); })),
            Chunk("inst", Bau(w => { w.Write(N20("Klang")); w.Write((short)0); w.Write(N20("EOI")); w.Write((short)zonen.Count); })), Chunk("ibag", Bau(w => { int g = 0, m = 0; foreach (var z in zonen) { w.Write((ushort)g); w.Write((ushort)m); g += z.Gen.Length + 4; m += z.Mod.Length; } w.Write((ushort)g); w.Write((ushort)m); })),
            Chunk("imod", Bau(w => { foreach (var z in zonen) foreach (var m in z.Mod) { w.Write((ushort)m[0]); w.Write((ushort)m[1]); w.Write((short)m[2]); w.Write((ushort)0); w.Write((ushort)0); } w.Write(new byte[10]); })),
            Chunk("igen", Bau(w => { foreach (var z in zonen) { gen(w, 43, z.Unten | z.Oben << 8); foreach (var g in z.Gen) gen(w, g[0], g[1]); var p = proben[z.Probe]; gen(w, 54, p.Bis > 0 ? 1 : 0); gen(w, 58, p.Grund); gen(w, 53, z.Probe); } gen(w, 0, 0); })),
            Chunk("shdr", Bau(w => { for (int i = 0; i < proben.Count; i++) { var p = proben[i]; w.Write(N20("K" + i)); w.Write(ort[i]); w.Write(ort[i] + p.D.Length); w.Write(ort[i] + p.Von); w.Write(ort[i] + (p.Bis > 0 ? p.Bis : p.D.Length)); w.Write(p.Rate); w.Write((byte)p.Grund); w.Write((byte)0); w.Write((short)0); w.Write((short)1); } w.Write(N20("EOS")); w.Write(new byte[26]); })));
        int sd = 4 + 8 + ton.Length; return Bau(w => { w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(4 + info.Length + 8 + sd + pdta.Length); w.Write(Encoding.ASCII.GetBytes("sfbk")); w.Write(info); w.Write(Encoding.ASCII.GetBytes("LIST")); w.Write(sd); w.Write(Encoding.ASCII.GetBytes("sdtasmpl")); w.Write(ton.Length); w.Write(ton); w.Write(pdta); }); }
}

static class SynthBau {
    // Ein Teilton: Vielfaches vom Grundton, Stärke, Phase. Ab über 0: klingt mit dieser Zeit (Sekunden bis auf ein Drittel) weg, sonst bleibt er stehen
    struct Teilton { public double V, A, P, Ab; } const double Oben = 16500, Tau = 2 * Math.PI;
    public static readonly HashSet<string> Klingend = new HashSet<string> { "fm", "glas", "glocke", "holz", "saite" }; // haben ein Eigenleben beim Anschlag
    public static double Hz(double ton) { return 440 * Math.Pow(2, (ton - 69) / 12); }

    // ---------- Woraus die Wellen bestehen ----------
    static readonly double[][] ah = { new[] { 640, 1, 110.0 }, new[] { 1120, .5, 130 }, new[] { 2650, .22, 200 }, new[] { 3500, .12, 260 } };
    static double Formant(double f) { double s = .012; foreach (var x in ah) { double d = (f - x[0]) / x[2]; s += x[1] / (1 + d * d); } return s; }
    static List<Teilton> Welle(Synth s, double f0) {
        var l = new List<Teilton>(); Action<double, double, double, double> t = (v, a, p, ab) => { if (v * f0 < Oben && Math.Abs(a) > 1e-5) l.Add(new Teilton { V = v, A = a, P = p, Ab = ab }); }; int n = Math.Min(700, (int)(Oben / f0)); double hoch = Math.Pow(2, -(Math.Log(f0 / 261.6, 2)) / 2); /* hohe Töne verklingen schneller */
        switch (s.Welle) {
            case "sinus": t(1, 1, 0, 0); break; case "dreieck": for (int h = 1; h <= n; h += 2) t(h, (h % 4 == 1 ? 1.0 : -1) / h / h, 0, 0); break;
            case "rechteck": for (int h = 1; h <= n; h += 2) t(h, 1.0 / h, 0, 0); break; case "puls": { double p = s[Synth.Puls]; for (int h = 1; h <= n; h++) t(h, Math.Sin(Math.PI * h * p) / h * 1.4, Math.PI / 2, 0); break; }
            case "orgel": { double[] v = { .5, 1, 1.5, 2, 3, 4, 5, 6, 8 }, a = { .55, 1, .35, .8, .45, .4, .12, .14, .22 }; for (int i = 0; i < v.Length; i++) t(v[i], a[i], i * 1.3, 0); break; }
            case "stimme": for (int h = 1; h <= n; h++) t(h, Formant(h * f0) * Math.Pow(h, -.35), h * h * .37, 0); break;
            // Ein Weinglas mit nassem Finger: fast nur Grundton, dazu ein Hauch darüber, der leise dagegen schwebt
            case "glas": t(1, 1, 0, 0); t(2, .16, 1, 0); t(3, .05, 2, 0); t(2.76, .22, .5, .55 * hoch); t(5.4, .13, 2, .22 * hoch); t(8.93, .06, 1, .09 * hoch); break;
            case "glocke": t(1, 1, 0, 0); t(2, .3, 1, 0); t(.5, .22, .3, 0); t(1.19, .34, 2, 1.3 * hoch); t(1.5, .28, 1, .8 * hoch); t(2.66, .3, .4, .6 * hoch); t(4.2, .22, 1.4, .32 * hoch); t(5.4, .15, 2.4, .2 * hoch); t(6.8, .1, .9, .12 * hoch); break;
            case "holz": t(1, 1, 0, 0); t(3.93, .55, 1, .06 * hoch); t(9.6, .28, 2, .022 * hoch); t(6.2, .12, .7, .03 * hoch); break;
            case "saite": { double steif = .00022; for (int h = 1; h <= Math.Min(n, 48); h++) { double a = Math.Abs(Math.Sin(Math.PI * h * .21)) / Math.Pow(h, 1.05) + .004 / h; if (h <= 2) t(h, a * (h == 1 ? 1 : .6), h * 1.7, 0); if (h > 1) t(h * Math.Sqrt(1 + steif * h * h), a * (h == 2 ? .6 : 1), h * 2.3, 1.5 * hoch / (1 + .16 * h * h * .35)); } break; }
            default: for (int h = 1; h <= n; h++) t(h, 1.0 / h, 0, 0); break; }
        return l; }
    // Verstimmte Stimmen: Unten bleibt fast nur die mittlere, sonst löschen sich tiefe Töne im Schweben gegenseitig aus
    static readonly double[] lagen = { 0, -1, 1, -.46, .57, -.79, .83 };
    static IEnumerable<double[]> Stimmen(Synth s) { int n = (int)s[Synth.Stimmen]; for (int i = 0; i < n; i++) yield return new[] { lagen[i] * s[Synth.Verstimmt] + 100 * (i == 1 ? s[Synth.Lage2] : i == 2 ? s[Synth.Lage3] : 0), i == 0 ? 1 : i < 3 && (i == 1 ? s[Synth.Lage2] : s[Synth.Lage3]) != 0 ? .7 : .82, i * .381966 }; }

    // ---------- Eine Taste ----------
    // Die Umrechnung aus Klangwerkstatt.cs springt bei langen Kreisen quer durch den Speicher. Diese hier liest der Reihe nach und ist dabei gut dreimal so schnell
    static readonly Dictionary<int, double[][]> kreise = new Dictionary<int, double[][]>();
    public static void Zurueck(ref double[] re, ref double[] im) {
        int N = re.Length; double[][] t; lock (kreise) if (!kreise.TryGetValue(N, out t)) { t = new[] { new double[N / 2], new double[N / 2] }; for (int i = 0; i < N / 2; i++) { t[0][i] = Math.Cos(Tau * i / N); t[1][i] = -Math.Sin(Tau * i / N); } kreise[N] = t; } double[] co = t[0], si = t[1], xr = re, xi = im, yr = new double[N], yi = new double[N];
        for (int n = N, s = 1; n > 1; n >>= 1, s <<= 1) { int m = n / 2; for (int p = 0; p < m; p++) { double c = co[p * s], d = si[p * s]; int a = s * p, b = s * (p + m), z = 2 * s * p, z2 = z + s; for (int q = 0; q < s; q++) { double ar = xr[a + q], ai = xi[a + q], br = xr[b + q], bi = xi[b + q], ur = ar - br, ui = ai - bi; yr[z + q] = ar + br; yi[z + q] = ai + bi; yr[z2 + q] = ur * c - ui * d; yi[z2 + q] = ur * d + ui * c; } } var h = xr; xr = yr; yr = h; h = xi; xi = yi; yi = h; }
        re = xr; im = xi; }
    static double Zufall(ref uint x) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; return x / 4294967296.0; }
    // Kreis der Länge n mit den stehenden Teiltönen. grund: so oft passt der Grundton hinein
    static double[] Kreis(Synth s, List<Teilton> l, int n, int grund, double rate, int ton) {
        var re = new double[n]; var im = new double[n]; double bin = rate / n; uint z = (uint)(ton * 7919 + 17); Action<int, double, double> dazu = (k, a, p) => { if (k < 1 || k >= n / 2) return; re[k] += a * Math.Cos(p); im[k] -= a * Math.Sin(p); };
        if (s.Welle != "rauschen") foreach (var st in Stimmen(s)) { double d = Math.Pow(2, st[0] / 1200); foreach (var t in l) if (t.Ab <= 0) { double f = t.V * grund * bin * d; if (f > Oben) continue; double a = t.A * st[1]; if (st[2] > 0 && Math.Abs(st[0]) < 100) a *= f < 250 ? .22 : f < 900 ? .22 + .78 * (f - 250) / 650 : 1; dazu((int)Math.Round(t.V * grund * d), a, t.P - Math.PI / 2 + Tau * t.V * st[2]); } }
        if (s[Synth.Unterton] > .001) dazu(grund / 2, s[Synth.Unterton], -Math.PI / 2);
        double rausch = s.Welle == "rauschen" ? 1 : s[Synth.Rausch]; if (rausch > .001) { int von = Math.Max(2, (int)(90 / bin)), bis = (int)(Oben / bin); double je = rausch * .9 / Math.Sqrt(bis); for (int k = von; k < bis; k++) { double f = k * bin, a = je * Math.Sqrt(-2 * Math.Log(1 - Zufall(ref z))) * Math.Pow(Math.Max(1, f / 700), -.22); dazu(k, a, Tau * Zufall(ref z)); } }
        Zurueck(ref re, ref im); return re; }
    // FM: Der Klang entsteht aus zwei Schwingungen ineinander. Der Anschlag ist hart und wird weich, das Ende passt in den Kreis
    static double[] Fm(int lang, int an, double w, double f0) { var x = new double[lang]; double fern = Math.Min(1, 1500 / f0), i1 = 1.5 * Math.Min(1, fern + .15), i2 = 14 * f0 < Oben ? .9 * fern : 0, t1 = an / 5.0, t2 = an / 26.0; for (int i = 0; i < lang; i++) { double p = w * i, rest = Math.Max(0, 1 - i / (double)an), a = .28 + i1 * Math.Exp(-i / t1) * rest, b = i2 * Math.Exp(-i / t2) * rest; x[i] = Math.Sin(p + a * Math.Sin(p)) * .8 + .32 * Math.Sin(p + b * Math.Sin(14 * p)) + .1 * Math.Sin(2 * p); } return x; }
    static Probe2 Taste(Synth s, int ton, out double laut, out int versatz) {
        bool eigenleben = Klingend.Contains(s.Welle); double f0 = Hz(ton); int soll = eigenleben && ton < 57 ? 32000 : 44100, n = s[Synth.Stimmen] > 1 || s[Synth.Rausch] > .001 ? 65536 : s.Welle == "rauschen" ? 131072 : 8192; if (s.Welle == "glas" || s.Welle == "glocke") n = 65536;
        int grund = Math.Max(2, 2 * (int)Math.Round(f0 * n / soll / 2)), rate = (int)Math.Round(f0 * n / grund); if (s.Welle == "rauschen") { grund = 2 * (n / 200); rate = 44100; } var l = Welle(s, f0); int an = eigenleben ? (int)(rate * Math.Min(2.6, Math.Max(.5, 1.9 * Math.Pow(2, -(ton - 60) / 30.0)))) : 8; double[] x;
        if (s.Welle == "fm") x = Fm(an + n + 24, an, Tau * grund / n, f0); else {
            // Ein Glas und eine Glocke schweben ganz leicht: ein zweiter Grundton einen Strich daneben
            if (s.Welle == "glas" || s.Welle == "glocke") { l.Add(new Teilton { V = 1 + 1.0 / grund, A = .22, P = 1 }); l.Add(new Teilton { V = 2 + 2.0 / grund, A = .1, P = 2 }); }
            var k = Kreis(s, l, n, grund, rate, ton); x = new double[an + n + 24]; for (int i = 0; i < x.Length; i++) x[i] = k[((i - an) % n + n) % n];
            foreach (var t in l) if (t.Ab > 0) { double w = Tau * t.V * grund / n, co = Math.Cos(w), si = Math.Sin(w), a = Math.Sin(t.P), b = Math.Cos(t.P), ab = Math.Exp(-1 / (t.Ab * rate)), g = t.A; int bis = Math.Min(an, (int)(t.Ab * rate * 9)); for (int i = 0; i < bis; i++) { x[i] += g * a * (1 - i / (double)bis); double na = a * co + b * si; b = b * co - a * si; a = na; g *= ab; } } }
        // Alle Tasten und alle Quellen gleich laut, damit am Regler nur noch der Filter zählt. Wer klingt wie eine Glocke, wird am Anschlag gemessen
        laut = Lautheit(x, eigenleben ? 0 : an, eigenleben ? (int)(rate * .35) : n, rate); double spitze = 0; foreach (var v in x) spitze = Math.Max(spitze, Math.Abs(v)); double m = Math.Min(Ziel / Math.Max(1e-9, laut), .96 / Math.Max(1e-9, spitze)); laut *= m; var d = new short[x.Length]; for (int i = 0; i < d.Length; i++) d[i] = (short)Math.Round(x[i] * m * 32767);
        versatz = eigenleben ? 0 : (int)Math.Round(Math.Round(grund * .3137) * n / grund); return new Probe2 { D = d, Rate = rate, Grund = ton, Von = an, Bis = an + n }; }
    public const double Ziel = .3;
    // Wie laut es dem Ohr vorkommt: Bässe zählen weniger, die Höhen etwas mehr (wie bei der Lautheit im Rundfunk)
    public static double Gewicht(double f) { double h = f * f / (f * f + 38.0 * 38), h2 = f * f / (f * f + 1500.0 * 1500); return h * (1 + .58 * h2); }
    public static double Lautheit(double[] x, int von, int lang, double rate) { double a = Math.Exp(-Tau * 60 / rate), b = Math.Exp(-Tau * 1500 / rate), t = 0, u = 0, q = 0; int bis = Math.Min(x.Length, von + lang); for (int i = von; i < bis; i++) { t += (1 - a) * (x[i] - t); double y = x[i] - t; u += (1 - b) * (y - u); y += .58 * (y - u); q += y * y; } return Math.Sqrt(q / Math.Max(1, bis - von)); }

    // ---------- Lautheit je nach Filter, ohne etwas zu bauen: Damit bleibt der Klang beim Drehen gleich laut ----------
    class Tafel { public double[,] Db; } static readonly Dictionary<string, Tafel> tafeln = new Dictionary<string, Tafel>(); const int Stufen = 31; // alle 300 Cent ab 60 Hz
    // Wie viel leiser (dB, unter 0) die Quelle hinter diesem Filter ist. guete in dB
    public static double Hinter(Synth s, double hz, double guete) {
        Tafel t; lock (tafeln) if (!tafeln.TryGetValue(s.Quelle + s.Art, out t)) { if (tafeln.Count > 200) tafeln.Clear(); tafeln[s.Quelle + s.Art] = t = Rechne(s); }
        double x = Math.Max(0, Math.Min(Stufen - 1.001, 4 * Math.Log(Math.Max(20, hz) / 60, 2))), y = Math.Max(0, Math.Min(3.999, guete / 4)); int i = (int)x, j = (int)y; x -= i; y -= j; return (t.Db[i, j] * (1 - x) + t.Db[i + 1, j] * x) * (1 - y) + (t.Db[i, j + 1] * (1 - x) + t.Db[i + 1, j + 1] * x) * y; }
    static Tafel Rechne(Synth s) {
        int[] tasten = s.Art == "bass" ? new[] { 36, 43 } : s.Art == "flaeche" ? new[] { 52, 60, 67 } : new[] { 60, 69 }; var r = new Tafel { Db = new double[Stufen, 5] }; foreach (int ton in tasten) { double f0 = Hz(ton); var p = new List<double[]>(); foreach (var st in Stimmen(s)) foreach (var t in s.Welle == "fm" ? new List<Teilton> { new Teilton { V = 1, A = 1 }, new Teilton { V = 2, A = .4 }, new Teilton { V = 3, A = .16 }, new Teilton { V = 4, A = .06 } } : s.Welle == "aufnahme" ? Welle(new Synth(), f0) : s.Welle == "rauschen" ? new List<Teilton>() : Welle(s, f0)) { double f = t.V * f0 * Math.Pow(2, st[0] / 1200); p.Add(new[] { f, t.A * t.A * st[1] * st[1] * Gewicht(f) * (t.Ab > 0 ? Math.Min(1, t.Ab * 2.5) : 1) }); } if (s[Synth.Unterton] > 0) p.Add(new[] { f0 / 2, s[Synth.Unterton] * s[Synth.Unterton] * Gewicht(f0 / 2) }); double ra = s.Welle == "rauschen" ? 1 : s[Synth.Rausch]; if (ra > 0) for (double f = 100; f < Oben; f *= 1.12) p.Add(new[] { f, ra * ra * 1.6 * f * .113 / Oben * Math.Pow(Math.Max(1, f / 700), -.44) * Gewicht(f) });
            double offen = p.Sum(x => x[1]); for (int i = 0; i < Stufen; i++) for (int j = 0; j < 5; j++) { double fc = 60 * Math.Pow(2, i / 4.0), sum = 0; foreach (var x in p) sum += x[1] * Durch(x[0], fc, j * 4); r.Db[i, j] += 10 * Math.Log10(Math.Max(1e-7, sum / offen)) / tasten.Length; } }
        return r; }
    // Das Filter vom Motor: zwei Pole, und mit der Güte wird alles andere leiser
    static double Durch(double f, double fc, double db) { double q = Math.Pow(10, (db - 3.01) / 20), x = f / fc, a = 1 - x * x; return 1 / Math.Max(1, q * 1.414) / (a * a + x * x / (q * q)); }

    // ---------- Die ganze Datei ----------
    public static byte[] Baue(Synth s) {
        if (s.Welle == "aufnahme") return SynthAufnahme.Baue(s); var pr = new List<Probe2>(); var zo = new List<Zone2>(); bool rausch = s.Welle == "rauschen", links = s[Synth.Breit] > .01 && !Klingend.Contains(s.Welle); int seite = (int)(500 * s[Synth.Breit]); var mod = Mod(s);
        for (int ton = 24; ton <= 108; ton += 6) { double laut; int versatz; if (rausch) ton = 60; pr.Add(Taste(s, ton, out laut, out versatz)); int unten = rausch || ton == 24 ? 0 : ton - 3, oben = rausch || ton == 108 ? 127 : ton + 2;
            for (int c = 0; c < (links ? 2 : 1); c++) { var g = new List<int[]>(); if (links) { g.Add(new[] { 17, c == 0 ? -seite : seite }); if (c == 1 && versatz > 0) { g.Add(new[] { 0, versatz % 32768 }); g.Add(new[] { 4, versatz / 32768 }); } } if (rausch) g.Add(new[] { 56, 0 }); /* Rauschen hat keine Tonhöhe, das macht das Filter */ zo.Add(new Zone2 { Unten = unten, Oben = oben, Probe = pr.Count - 1, Gen = g.ToArray(), Mod = mod }); }
            if (rausch) break; } return Sf2.Baue(pr, zo); }
    // Harter Anschlag klingt heller, und das Filter wandert mit der Taste
    public static int[][] Mod(Synth s) { var l = new List<int[]>(); if (s[Synth.Dynamik] > 1) l.Add(new[] { 0x0102, 8, -(int)s[Synth.Dynamik] }); if (s[Synth.Folgt] > .005) l.Add(new[] { 0x0203, 8, (int)(6400 * s[Synth.Folgt]) }); return l.ToArray(); }

    // ---------- Vorrat: Der Name der Datei hängt nur an der Quelle, gebaut wird sie erst, wenn der Klangmotor sie laden will ----------
    class Fach { public Func<byte[]> Bau; public int Zuletzt; public object Schloss = new object(); } static readonly Dictionary<string, Fach> vorrat = new Dictionary<string, Fach>(); static int uhr; public const int Behalten = 24; public static int Gebaut; public static double Dauer;
    public static string Datei(Synth s) { return Datei(s.Quelle + (s.Welle == "aufnahme" ? SynthAufnahme.Stand(s.Aufnahme) : ""), () => Baue(s)); }
    public static string Datei(string q, Func<byte[]> bau) { ulong h = 14695981039346656037; foreach (char c in q) { h ^= c; h *= 1099511628211; } var f = Path.Combine(EigeneKlaenge.Werk, "synth-" + h.ToString("x16") + ".sf2"); lock (vorrat) { Fach x; if (!vorrat.TryGetValue(f, out x)) vorrat[f] = new Fach { Bau = bau, Zuletzt = ++uhr }; } return f; }
    public static bool Ist(string datei) { lock (vorrat) return datei != null && vorrat.ContainsKey(datei); }
    public static bool Fertig(string datei) { return File.Exists(datei); }
    // Darf dauern, also nicht im Faden der Oberfläche
    public static void Sorge(string datei) {
        Fach x; lock (vorrat) { if (!vorrat.TryGetValue(datei, out x)) return; x.Zuletzt = ++uhr; } lock (x.Schloss) { if (File.Exists(datei)) return; var z = Stopwatch.StartNew(); var b = x.Bau(); Directory.CreateDirectory(Path.GetDirectoryName(datei)); var neben = datei + "." + System.Threading.Thread.CurrentThread.ManagedThreadId; File.WriteAllBytes(neben, b); if (File.Exists(datei)) File.Delete(neben); else File.Move(neben, datei); Gebaut++; Dauer = z.Elapsed.TotalMilliseconds; } Raeume(); }
    static void Raeume() { string[] weg; lock (vorrat) { var da = vorrat.Where(p => File.Exists(p.Key)).OrderByDescending(p => p.Value.Zuletzt).Skip(Behalten).Select(p => p.Key).ToArray(); weg = da; } foreach (var f in weg) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    // Nebenher schon einmal bauen, damit der erste Ton nicht wartet
    public static void Vorbereiten(Instrument i, Action fertig = null) { if (i.Synth == null || i.Datei == null || Fertig(i.Datei)) { if (fertig != null) fertig(); return; } var f = i.Datei; Task.Factory.StartNew(() => { try { Sorge(f); } catch (Exception) { } }).ContinueWith(t => { if (fertig != null) fertig(); }); }
}
}
