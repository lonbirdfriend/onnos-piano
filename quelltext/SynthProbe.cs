// Selbsttest für Synthesizer und eigene Instrumente
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
partial class Fenster {
    // Gruppe „synthalt“: Fingerabdruck der Beispielsongs als Musikdatei. Vor und nach einem Umbau am Klangweg laufen lassen, die Zeilen müssen gleich sein
    void ProbeSynthAlt(Action<string, bool> ok) {
        Wechsle("Studio"); StudioPakete.Alle(instrumente); int n = 0; foreach (var b in BeispielDateien()) { if (n++ % 3 != 0) continue; using (var s = new Studio(new Klang(false)) { Such = StudioSuch }) { s.Lies(File.ReadAllText(b.Key, Encoding.UTF8)); var w = s.AlsWav(); using (var h = System.Security.Cryptography.SHA256.Create()) ok(b.Value + " " + w.Length + " " + BitConverter.ToString(h.ComputeHash(w)).Replace("-", "").Substring(0, 16), w.Length > 100000); } } }

    // ---------- Messen ----------
    // Ein Instrument allein auf einem frischen Motor. toene: Zeit, Ton, Anschlag, Länge in Sekunden. danach: greift unterwegs ein
    static float[][] SynthTon(Instrument i, Dreh g, double lang, IEnumerable<double[]> toene, Action<Klang, double> unterwegs = null, float dumpf = 0) {
        int n = (int)(lang * 48000) / 240 * 240; float[] l = new float[n], r = new float[n]; var auf = toene.ToList(); var ab = new List<double[]>(); using (var k = new Klang(false)) { k.WaehleAuf(40, i, 1); k.Dreh(40, i, g); k.Regler(40, 91, 0); k.Formen(40, 8, dumpf); k.Laut(.5); for (int p = 0; p < n; p += 240) { double t = p / 48000.0; foreach (var x in ab.Where(x => x[0] <= t).ToList()) { k.Aus(40, (int)x[1]); ab.Remove(x); } foreach (var x in auf.Where(x => x[0] <= t).ToList()) { k.An(40, (int)x[1], (int)x[2]); ab.Add(new[] { x[0] + x[3], x[1] }); auf.Remove(x); } if (unterwegs != null) unterwegs(k, t); Fs.fluid_synth_write_float(k.Synth, 240, l, p, 1, r, p, 1); } Fs.delete_fluid_synth(k.Synth); } return new[] { l, r }; }
    static double SynthDb(float[][] w, double von, double bis) { var x = w[0].Select((v, i) => (double)v).ToArray(); var y = w[1].Select(v => (double)v).ToArray(); int a = (int)(von * 48000), n = (int)((bis - von) * 48000); double p = SynthBau.Lautheit(x, a, n, 48000), q = SynthBau.Lautheit(y, a, n, 48000); return 10 * Math.Log10(p * p + q * q + 1e-12); }
    // Das lauteste Drittel einer halben Sekunde, so vergleicht das Ohr Zupfer mit Flächen am ehesten
    static double SynthLaut(float[][] w, double bis = 1.5) { var l = new List<double>(); for (double t = 0; t + .1 <= bis; t += .05) l.Add(Math.Pow(10, SynthDb(w, t, t + .1) / 10)); return 10 * Math.Log10(l.OrderByDescending(x => x).Take(6).Average()); }
    static void SynthWav(string datei, float[][] w) { using (var b = new BinaryWriter(File.Create(datei))) { Wav.Kopf(b, 48000, 2, w[0].Length); for (int i = 0; i < w[0].Length; i++) { b.Write((short)Math.Max(-32768, Math.Min(32767, w[0][i] * 32767))); b.Write((short)Math.Max(-32768, Math.Min(32767, w[1][i] * 32767))); } } }
    static readonly int[][] synthTasten = { new[] { 28, 36, 43 }, new[] { 48, 60, 67 }, new[] { 60, 67, 76 }, new[] { 55, 64, 76 }, new[] { 60, 72, 84 }, new[] { 48, 60, 72 } };
    // Gruppe „synthmass“: Klänge als Musikdatei und Pegel zum Nachrechnen, kein Selbsttest. Ergebnis im Ordner mess
    void ProbeSynthMass(Action<string, bool> ok) {
        var o = Path.Combine(Environment.GetCommandLineArgs()[2], "mess"); Directory.CreateDirectory(o); var r = new StringBuilder(); var nur = Environment.GetEnvironmentVariable("KLAVIER_MESS") ?? "";
        if (nur == "alt") foreach (var i in instrumente.Where(x => x.Synth == null && x.Gruppe != "Trommeln")) { int m = i.Name.Contains("ass") ? 36 : 60; r.AppendLine("alt|" + i.Name + "|" + string.Join("|", new[] { m, m + 7, m + 12 }.Select(t => SynthLaut(SynthTon(i, null, 1.5, new[] { new[] { 0.0, t, 90, .8 } })).ToString("0.0")).ToArray())); }
        if (nur != "alt") foreach (var i in SynthWerk.Alle.Where(x => nur == "" || x.Name.Contains(nur))) {
                var t = synthTasten[i.Synth.ArtNr]; var z = System.Diagnostics.Stopwatch.StartNew(); SynthBau.Sorge(i.Datei); double bau = SynthBau.Dauer; var w = SynthTon(i, null, 13, t.Select((x, n) => new[] { n * 3.0, x, 90, 1.6 }).Concat(t.Select(x => new[] { 9.0, x, 90, 1.6 }))); SynthWav(Path.Combine(o, i.Name + ".wav"), w); double sp = Math.Max(w[0].Max(x => Math.Abs(x)), w[1].Max(x => Math.Abs(x)));
                var einzeln = t.Select((x, n) => { var a = w.Select(y => y.Skip((int)(n * 3 * 48000)).Take(144000).ToArray()).ToArray(); return SynthLaut(a); }).ToArray(); r.AppendLine("synth|" + i.Name + "|bau " + bau.ToString("0") + " ms|" + (new FileInfo(i.Datei).Length / 1024) + " kB|spitze " + sp.ToString("0.00") + "|daempfung " + SynthRegler.Daempfung(i.Synth, null).ToString("0") + "|" + string.Join("|", einzeln.Select(x => x.ToString("0.0")).ToArray()));
                if (Environment.GetEnvironmentVariable("KLAVIER_FELD") == null) continue; double neutral = einzeln[1]; Action<string, Dreh, float> mess = (n, g, d) => { var a = SynthTon(i, g, 3, new[] { new[] { 0.0, t[1], 90, 1.6 } }, null, d); r.AppendLine("feld|" + i.Name + "|" + n + "|" + (SynthLaut(a) - neutral).ToString("0.0") + "|" + Math.Max(a[0].Max(x => Math.Abs(x)), a[1].Max(x => Math.Abs(x))).ToString("0.00")); SynthWav(Path.Combine(o, i.Name + "-" + n + ".wav"), a); };
                for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) { if (x == 1 && y == 1) continue; int x_ = x, y_ = y; mess("f" + x + y, Dreh.Neu(null, g => { g.X = x_ / 2.0; g.Y = y_ / 2.0; }), 0); } mess("hell", Dreh.Neu(null, g => g.Hell = 1), 0); mess("dumpf", null, -6200); foreach (double v in new[] { -1.0, 1 }) { double q = v; mess("anfang" + v, Dreh.Neu(null, g => g.Anfang = q), 0); mess("ende" + v, Dreh.Neu(null, g => g.Ende = q), 0); mess("wackeln" + v, Dreh.Neu(null, g => g.Wackeln = q), 0); } }
        File.WriteAllText(Path.Combine(o, "mess.txt"), r.ToString(), new UTF8Encoding(false)); ok("gemessen", true); }
}
}
