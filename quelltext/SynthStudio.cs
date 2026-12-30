// Selbst gebaute Klänge im Studio: im Song mitspeichern, ohne Lücke wechseln, und das Pumpen mit der großen Trommel
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Klavier {
partial class Studio {
    // ---------- Speichern: Die Beschreibung steht im Song, sonst klänge er anderswo anders. „^Name“ ist ein eigener Klang ----------
    void SyntheText(StringBuilder r) {
        var l = new Dictionary<string, Instrument>(); Action<Instrument> da = i => { if (i != null && i.Kennung != null && i.Kennung.StartsWith(SynthWerk.Marke, StringComparison.Ordinal)) l[i.Kennung] = i; }; foreach (var s in Spuren) { da(s.Mit); da(s.Set); } foreach (var b in Bausteine) { da(b.M.Mit); if (b.Fein != null) da(b.Fein.Mit); }
        foreach (var i in l.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Value)) r.AppendLine(SynthWerk.Zeile(i)); for (int i = 0; i < Spuren.Count; i++) { var t = Spuren[i].ReglerText(i); if (t != null) r.AppendLine(t); } }
    Dictionary<string, Instrument> mitgebracht; // nur beim Lesen: was im Song selbst beschrieben ist
    Instrument Finde(string n) { Instrument i; if (n.StartsWith(SynthWerk.Marke, StringComparison.Ordinal)) return mitgebracht != null && mitgebracht.TryGetValue(n, out i) ? i : SynthWerk.Hole(n.Substring(1)) ?? Such(n); return Such(n); }
    void SyntheLies(string[][] z) { var d = new Dictionary<string, Instrument>(); foreach (var t in z) if (t[0] == "synth" || t[0] == "trommeln") { var i = SynthWerk.AusZeile(t); d[i.Kennung] = i; } mitgebracht = d; }

    // ---------- Wechseln ohne Lücke: Solange der neue Klang noch gebaut wird, spielt der vorige weiter ----------
    readonly List<string> ausgedient = new List<string>(); readonly int[] vergabe = new int[EchoAb + ErsterKanal]; const int Ausgediente = 3;
    Dictionary<string, int> Vorgaenger(Dictionary<string, Baustein> brauche) { var r = new Dictionary<string, int>(); foreach (var b in Bausteine) { if (b.Kanal == null) continue; var i = Klingt(b); if (i.Synth == null || i.Datei == null) continue; var s = Schluessel(b, i); int c; if (b.Kanal != s && !r.ContainsKey(s) && !kanal.ContainsKey(s) && kanal.TryGetValue(b.Kanal, out c)) r[s] = c; } return r; }
    internal int KanalVon(int spur) { int c; var b = Bausteine.FirstOrDefault(x => x.Spur == spur && x.Kanal != null); return b != null && kanal.TryGetValue(b.Kanal, out c) ? c : -1; }
    // Für den Selbsttest: die Wiedergabe selbst, nur ohne Uhr. Gleiche Schritte wie die Musikdatei, gleiche Lautstärke
    internal float[][] Wiedergabe(double sek) { k.Laut(.5); int n = (int)(sek * 48000) / 80 * 80; float[] l = new float[n], r = new float[n]; lock (schloss) { Grenzen(); lauf.Stelle(0); for (int i = 0; i < n; i += 80) { lauf.Vor(80 / 48000.0 * bpm / 60); Fs.fluid_synth_write_float(k.Synth, 80, l, i, 1, r, i, 1); } lauf.Still(); } return new[] { l, r }; }
    void Umleiten(Dictionary<string, int> vorher) { foreach (var x in vorher) { int c; if (!kanal.TryGetValue(x.Key, out c) || c == x.Value) continue; int alt = x.Value; if (!bereit[alt] && lauf.Um[alt] >= 0) alt = lauf.Um[alt]; lauf.Um[c] = alt; } }
    // Klänge, an denen gerade gebastelt wurde, blieben sonst alle liegen. Die letzten paar bleiben, damit nichts abreißt
    void Ausmustern(Dictionary<string, Baustein> brauche, Action<string> los) { ausgedient.RemoveAll(x => brauche.ContainsKey(x) || !kanal.ContainsKey(x)); foreach (var x in kanal.Keys) if (!brauche.ContainsKey(x) && x.Contains("synth-") && !ausgedient.Contains(x)) ausgedient.Add(x); while (ausgedient.Count > Ausgediente) { var x = ausgedient[0]; ausgedient.RemoveAt(0); int c = kanal[x]; los(x); if (kanal.ContainsValue(c)) continue; int v = ++vergabe[c]; Hinten(() => { if (vergabe[c] != v) return; k.Raeume(c); k.Raeume(c + EchoAb); }); } }
}

partial class Studio {
    internal partial class LiveSpiel {
        // In Live hat jede Spur ihren eigenen Ablauf und steht woanders in der Zeitleiste. Gesucht wird in allen Kacheln, gezählt ab demselben Schlag T
        double Stelle(int i) { int r, o; Ort(jetzt.K[i].Takte, jetzt.Takte, takt, out r, out o); return (jetzt.K[i].Von + o) * Takt + T - takt * Takt; }
        double SeitTrittBei(Ablauf l, double p) {
            int ich = Array.IndexOf(a, l); if (jetzt == null || ich < 0 || jetzt.K[ich] == null) return 99; double weiter = p - Stelle(ich), best = double.NaN;
            for (int i = 0; i < a.Length; i++) { if (jetzt.K[i] == null || jetzt.K[i].Leer || a[i].Fertig) continue; double q = Stelle(i) + weiter; var s = a[i].SeitTritt(q); if (s == null) continue; if (s > 90) s = a[i].SeitTritt(q + jetzt.K[i].Takte * Takt); /* noch vor dem ersten: der letzte aus der Runde davor */ if (double.IsNaN(best) || s < best) best = s.Value; }
            return double.IsNaN(best) ? T + weiter - Math.Floor(T + weiter + 1e-9) : best; } }
}

partial class Ablauf {
    // Dieser Kanal lädt noch, solange spielt jener. -1 = keiner
    public readonly int[] Um = Enumerable.Repeat(-1, Studio.EchoAb + Studio.ErsterKanal).ToArray(); /* trocken 32 bis 123, Echo ab 128 */ int Bereiter(int kan) { int b = kan >= Studio.EchoAb + Studio.ErsterKanal ? Studio.EchoAb : 0, i = kan - b; if (i < 0 || i >= Um.Length || Um[i] < 0 || !Bereit(Um[i] + b)) return -1; return Um[i] + b; }
    // ---------- Pumpen: Mit jeder großen Trommel macht die Spur Platz und atmet wieder auf. Ohne Trommel im Song atmet sie auf jedem Schlag ----------
    // Wer live spielt, kann selbst sagen, wie viele Schläge die letzte große Trommel her ist
    public Func<double, double> SeitTrommel; double[] tritte; SEr[] trittVon; const double Atem = .8;
    double Seit(double p) { var f = SeitTrommel; return f != null ? f(p) : SeitTritt(p) ?? p - Math.Floor(p + 1e-9); }
    // Schläge seit der letzten großen Trommel in den eigenen Tönen, null = hier gibt es keine
    public double? SeitTritt(double p) {
        if (trittVon != alle) { trittVon = alle; var beat = new HashSet<int>(Teile.Where(t => t.B != null && t.B.M.Beat).Select(t => t.K)); tritte = alle.Where(n => (n.Ton == 35 || n.Ton == 36) && beat.Contains(n.K)).Select(n => n.T).Distinct().ToArray(); }
        if (tritte.Length == 0) return null; int i = Array.BinarySearch(tritte, p + 1e-9); if (i < 0) i = ~i - 1; return i < 0 ? 99 : p - tritte[i]; }
    double Atme(StudioSpur s, Fein f, double p) { double staerke = f != null && f.HatHier ? f.HierWert("pumpen") : double.NaN; if (double.IsNaN(staerke)) staerke = s.Pumpen; if (staerke < .004) return 1; double x = Math.Max(0, 1 - Seit(p) / Atem); return 1 - .9 * staerke * x * x; }
}
}
