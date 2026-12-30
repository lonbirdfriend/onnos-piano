// Das eigene Schlagzeug: acht Felder, auf jedem ein eigener oder fertiger Klang. Danach ist es ein gewöhnliches Schlagzeug, im Raster und auf den Tasten
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Klavier {
// Quelle: „~Hund“ eigene Aufnahme, „§id“ Klang aus einem Paket, „“ die eingebaute Trommel. Laut 0 bis 2, Ton in Halbtönen
class Trommelfeld { public string Quelle = ""; public double Laut = 1, Ton; }

static class SynthTrommeln {
    // In der Reihenfolge der Felder: Taste und Wort. Die Wörter sind dieselben wie im Raster (StudioKasten.Zeilen)
    public static readonly int[] Tasten = { 36, 38, 39, 42, 46, 49, 43, 48 }; public static readonly string[] Worte = { "Bassdrum", "Snare", "Klatschen", "Hi-Hat zu", "Hi-Hat offen", "Becken", "Tom tief", "Tom hoch" };
    // Was sonst noch in Schlagzeugstücken vorkommt, spielt das Feld, das am ehesten passt
    static readonly int[][] auch = { new[] { 35 }, new[] { 37, 40 }, new[] { 54, 56 }, new[] { 44 }, new int[0], new[] { 51, 52, 53, 55, 57, 59 }, new[] { 41, 45 }, new[] { 47, 50 } }; static readonly int[] weiss = { 60, 62, 64, 65, 67, 69, 71, 72 }; const int Rate = 44100;
    static readonly Dictionary<string, Trommelfeld[]> felder = new Dictionary<string, Trommelfeld[]>(); // je Klangdatei
    public static Instrument Mach(string name, Trommelfeld[] f) { if (f.Length != 8) throw new FormatException(); var q = "trommeln|" + string.Join("|", f.Select(x => Feld(x) + (x.Quelle.StartsWith("~") ? "@" + SynthAufnahme.Stand(x.Quelle.Substring(1)) : "")).ToArray()); var d = SynthBau.Datei(q, () => Baue(f)); lock (felder) felder[d] = f; return new Instrument { Gruppe = StudioKasten.Trommeln, Name = name, Kennung = SynthWerk.Marke + name, Symbol = "drum-kit", Datei = d, Pegel = 1 }; }
    // Die acht Felder eines eigenen Schlagzeugs, null = ist keins
    public static Trommelfeld[] Felder(Instrument i) { Trommelfeld[] f; lock (felder) return i.Datei != null && felder.TryGetValue(i.Datei, out f) ? f : null; }
    static string Z(double d) { return d.ToString("0.##", CultureInfo.InvariantCulture); } static string Feld(Trommelfeld x) { return Uri.EscapeDataString(x.Quelle) + ";" + Z(x.Laut) + ";" + Z(x.Ton); }
    public static string Zeile(Instrument i) { return "trommeln|" + i.Name + "|" + string.Join("|", (Felder(i) ?? Leer()).Select(Feld).ToArray()); }
    public static Trommelfeld[] Leer() { return Enumerable.Range(0, 8).Select(x => new Trommelfeld()).ToArray(); }
    public static Instrument AusZeile(string[] t) {
        if (t.Length != 10) throw new FormatException(); return Mach(t[1], t.Skip(2).Select(x => { var y = x.Split(';'); double l, h; if (y.Length != 3 || !double.TryParse(y[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out l) || !double.TryParse(y[2], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out h) || l > 2 || Math.Abs(h) > 24) throw new FormatException(); var q = Uri.UnescapeDataString(y[0]); if (q != "" && q[0] != '~' && !q.StartsWith(StudioPakete.Marke, StringComparison.Ordinal) || q.Length > 200 || q.Contains("..") || q.IndexOfAny(new[] { '|', '\r', '\n', ':', '\\' }) >= 0) throw new FormatException(); return new Trommelfeld { Quelle = q, Laut = l, Ton = h }; }).ToArray()); }

    static float[] Lade(string q) { try { if (q == "") return null; var i = q[0] == '~' ? null : StudioPakete.Hole(q); var datei = q[0] == '~' ? EigeneKlaenge.Datei(q.Substring(1)) : i.Quelle; if (datei == null) return null; var k = Klangdatei.Lies(datei).Fertig(false); if (k == null) return null; int n = Math.Min(k.L.Length, k.Rate * 4); var d = new float[(int)(n * (long)Rate / k.Rate)]; for (int j = 0; j < d.Length; j++) { double p = j * (double)k.Rate / Rate; int a = Math.Min(n - 1, (int)p), b = Math.Min(n - 1, a + 1); double x = k.L[a] + (k.L[b] - k.L[a]) * (p - a); if (k.R != null) x = .5 * (x + k.R[a] + (k.R[b] - k.R[a]) * (p - a)); d[j] = (float)x; } return d; } catch (Exception) { return null; } } // fehlt die Aufnahme, springt die eingebaute Trommel ein
    static byte[] Baue(Trommelfeld[] f) {
        var pr = new List<Probe2>(); var zo = new List<Zone2>(); for (int i = 0; i < 8; i++) { var d = Lade(f[i].Quelle) ?? Eingebaut(i); int happen = Rate / 20; double laut = 0, spitze = 1e-6; for (int a = 0; a < d.Length; a += happen) { double q = 0; for (int j = a; j < Math.Min(d.Length, a + happen); j++) { q += d[j] * d[j]; spitze = Math.Max(spitze, Math.Abs(d[j])); } laut = Math.Max(laut, Math.Sqrt(q / happen)); } double g = Math.Min(.95 / spitze, .3 / Math.Max(1e-5, laut)) * Math.Min(1, f[i].Laut); int ab = Math.Min(d.Length / 4, Rate / 50); pr.Add(new Probe2 { D = d.Select((x, j) => (short)(x * g * 32767 * Math.Min(1.0, (d.Length - 1 - j) / (double)Math.Max(1, ab)))).ToArray() });
            foreach (int taste in new[] { Tasten[i], weiss[i] }.Concat(auch[i])) { var gen = new List<int[]> { new[] { 38, 4500 }, new[] { 56, 0 }, new[] { 51, (int)Math.Floor(f[i].Ton) }, new[] { 52, (int)Math.Round((f[i].Ton - Math.Floor(f[i].Ton)) * 100) }, new[] { 17, new[] { 0, 0, -60, 150, 150, -200, -180, 120 }[i] } }; if (i == 3 || i == 4) gen.Add(new[] { 57, 1 }); /* die geschlossene Hi-Hat beendet die offene */ zo.Add(new Zone2 { Unten = taste, Oben = taste, Probe = i, Gen = gen.ToArray() }); } } return Sf2.Baue(pr, zo.OrderBy(z => z.Unten).ToList()); }
    // Eingebaut, damit ein leeres Feld nicht stumm ist: gerechnete Trommeln
    static float[] Eingebaut(int nr) {
        double[] lang = { .5, .3, .32, .07, .45, 1.6, .55, .4 }; int n = (int)(lang[nr] * Rate); var d = new float[n]; uint z = (uint)(nr * 977 + 3); Func<double> w = () => { z ^= z << 13; z ^= z >> 17; z ^= z << 5; return z / 2147483648.0 - 1; }; double ph = 0, t1 = 0, t2 = 0, h1 = 0;
        for (int i = 0; i < n; i++) { double t = i / (double)Rate, r = w(), x; t1 += .25 * (r - t1); t2 += .06 * (r - t2); double hoch = r - t1, mitte = t1 - t2; switch (nr) {
                case 0: ph += 2 * Math.PI * (48 + 130 * Math.Exp(-t / .028)) / Rate; x = Math.Sin(ph) * Math.Exp(-t / .16) + .25 * hoch * Math.Exp(-t / .004); break; case 1: ph += 2 * Math.PI * (185 + 60 * Math.Exp(-t / .02)) / Rate; x = .6 * Math.Sin(ph) * Math.Exp(-t / .07) + .7 * (hoch * .7 + mitte) * Math.Exp(-t / .085); break;
                case 2: { double e = t < .03 ? Math.Exp(-(t % .0105) / .004) : Math.Exp(-(t - .03) / .07); x = 1.6 * mitte * e + .3 * hoch * e; break; } case 3: case 4: { double m = 0; foreach (int f in new[] { 4127, 5333, 6011, 7793, 9001 }) m += Math.Sign(Math.Sin(2 * Math.PI * f * t)); x = (.12 * m + .8 * hoch) * Math.Exp(-t / (nr == 3 ? .018 : .13)); h1 += .5 * (x - h1); x -= h1; break; }
                case 5: { double m = 0; foreach (int f in new[] { 3121, 4327, 5659, 7001, 8513, 9767 }) m += Math.Sin(2 * Math.PI * f * t + 2 * Math.Sin(2 * Math.PI * f * .37 * t)); x = (.1 * m + .8 * hoch) * Math.Exp(-t / .42); break; } default: { double f0 = nr == 6 ? 92 : 155; ph += 2 * Math.PI * f0 * (1 + .5 * Math.Exp(-t / .03)) / Rate; x = Math.Sin(ph) * Math.Exp(-t / (nr == 6 ? .17 : .12)) + .12 * mitte * Math.Exp(-t / .03); break; } }
            d[i] = (float)(x * Math.Min(1, i / 20.0)); } return d; }
}
}
