// Regler, die sich im Song bewegen, und das Mitschreiben von allem, was man dabei hört: Kacheln, Tasten, Regler, stumme Spuren
//
// Eine Fahrt ist eine Linie je Regler einer Spur, wie die Lautstärkelinie. Wo es eine gibt, gilt sie statt des festen Werts. „Nur hier“ an einem Baustein geht vor.
// Der feste Wert bleibt daneben stehen, als das, was meistens gilt: Daran halten sich ältere Fassungen, die die Zeile überlesen, und geteilte Songs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Klavier {
partial class StudioSpur {
    public static readonly string[] FahrtNamen = { "hall", "echo", "schweben", "pumpen", "hell", "anfang", "ende", "wackeln", "x", "y" };
    public Dictionary<string, double[][]> Fahrt; // null = nichts bewegt sich. Wird nie verändert, nur ersetzt
    public double Regler(string was) { var g = Dreh; switch (was) { case "laut": return Laut; case "hall": return Hall; case "echo": return Echo; case "schweben": return Schweben; case "pumpen": return Pumpen; case "hell": return Hell; case "anfang": return g == null ? 0 : g.Anfang; case "ende": return g == null ? 0 : g.Ende; case "wackeln": return g == null ? 0 : g.Wackeln; case "x": return g == null ? .5 : g.X; case "y": return g == null ? .5 : g.Y; } return 0; }
    public void Stell(string was, double v) { switch (was) { case "laut": Laut = v; break; case "hall": Hall = v; break; case "echo": Echo = v; break; case "schweben": Schweben = v; break; case "pumpen": Pumpen = v; break; case "hell": Hell = v; break; default: Dreh = Klangdreh.Neu(Dreh, g => { if (was == "anfang") g.Anfang = v; else if (was == "ende") g.Ende = v; else if (was == "wackeln") g.Wackeln = v; else if (was == "x") g.X = v; else if (was == "y") g.Y = v; }); break; } }
    // Wer einen Regler selbst anfasst, hat ihn wieder in der Hand
    public void FahrtSetz(string was, double[][] l) { if (l == null && (Fahrt == null || !Fahrt.ContainsKey(was))) return; var n = Fahrt == null ? new Dictionary<string, double[][]>() : new Dictionary<string, double[][]>(Fahrt); if (l == null || l.Length == 0) n.Remove(was); else n[was] = l; Fahrt = n.Count == 0 ? null : n; }
    public void FahrtJe(Func<string, double[][], double[][]> tu) { if (Fahrt != null) foreach (var x in Fahrt) FahrtSetz(x.Key, tu(x.Key, x.Value)); }
    // So steht die Spur an dieser Stelle der Zeitleiste
    public StudioSpur Bei(double p) { var f = Fahrt; if (f == null) return this; var x = Kopie(); x.Fahrt = null; foreach (var y in f) x.Stell(y.Key, Linie(y.Value, p)); return x; }
    public static double Linie(double[][] l, double p) { if (p <= l[0][0]) return l[0][1]; for (int i = 1; i < l.Length; i++) if (p < l[i][0]) { double t = (p - l[i - 1][0]) / Math.Max(1e-6, l[i][0] - l[i - 1][0]); return l[i - 1][1] + (l[i][1] - l[i - 1][1]) * t; } return l[l.Length - 1][1]; }
    // Lässt weg, was auf der Linie liegt
    public static double[][] Duenn(IList<double[]> l, double genau) {
        if (l.Count < 3) return l.ToArray(); var bleibt = new bool[l.Count]; bleibt[0] = bleibt[l.Count - 1] = true; var offen = new Stack<int[]>(); offen.Push(new[] { 0, l.Count - 1 });
        while (offen.Count > 0) { var o = offen.Pop(); double a = l[o[0]][0], b = l[o[1]][0], weit = genau; int nr = -1; for (int i = o[0] + 1; i < o[1]; i++) { double x = Math.Abs(l[i][1] - l[o[0]][1] - (l[o[1]][1] - l[o[0]][1]) * (l[i][0] - a) / Math.Max(1e-9, b - a)); if (x > weit) { weit = x; nr = i; } } if (nr < 0) continue; bleibt[nr] = true; offen.Push(new[] { o[0], nr }); offen.Push(new[] { nr, o[1] }); }
        return l.Where((x, i) => bleibt[i]).ToArray(); }
}

partial class Ablauf {
    readonly double[][] gefahren = new double[Bis_][]; // wie die Regler auf diesem Kanal zuletzt standen, null = weiß niemand
    StudioSpur Gefahren(int c, StudioSpur s, Teil t, double p) {
        if (s.Fahrt == null) return s; s = s.Bei(p); var g = s.Dreh; var n = new[] { s.Hall, s.Echo, s.Schweben, s.Dumpf, g == null ? 0 : g.Hell, g == null ? 0 : g.Anfang, g == null ? 0 : g.Ende, g == null ? 0 : g.Wackeln, g == null ? .5 : g.X, g == null ? .5 : g.Y }; var w = gefahren[c]; bool neu = w == null; for (int i = 0; i < n.Length && !neu; i++) neu = Math.Abs(n[i] - w[i]) > .003;
        if (neu) { gefahren[c] = n; gesetzt[c] = t.Fein; Studio.Stelle(k, c, s, t); Unklar(c); } return s; }
}

partial class Studio {
    const int fahrtPunkte = 600; static double[][] FahrtAus(IEnumerable<KurvStueck> l, double sonst) {
        var p = new List<double[]>(); foreach (var x in l) { if (x.Lang <= 0) continue; double um = x.Nach - x.Von, bis = x.Von + x.Lang; Func<double, double> w = q => x.K == null ? sonst : StudioSpur.Linie(x.K, q); p.Add(new[] { x.Nach, w(x.Von + 1e-7) }); if (x.K != null) foreach (var q in x.K) if (q[0] > x.Von + 1e-6 && q[0] < bis - 1e-6) p.Add(new[] { q[0] + um, q[1] }); p.Add(new[] { bis + um, w(bis - 1e-7) }); }
        return FahrtRein(p, sonst); }
    static double[][] FahrtRein(List<double[]> p, double sonst) { if (p.All(x => Math.Abs(x[1] - sonst) < .001)) return null; double g = .001; var r = StudioSpur.Duenn(p, g); while (r.Length > fahrtPunkte) r = StudioSpur.Duenn(p, g *= 1.6); return r; }
    void FahrtText(StringBuilder r) { for (int i = 0; i < Spuren.Count; i++) { var f = Spuren[i].Fahrt; if (f != null) foreach (var n in StudioSpur.FahrtNamen) if (f.ContainsKey(n)) r.AppendLine("fahrt|" + i + "|" + n + "|" + string.Join("|", f[n].Select(p => Z(p[0]) + ":" + Z(p[1])).ToArray())); } }
    static void FahrtLies(string[] t, StudioSpur s) { if (t.Length < 4) throw new FormatException(); if (Array.IndexOf(StudioSpur.FahrtNamen, t[2]) < 0) return; s.FahrtSetz(t[2], t.Skip(3).Select(x => x.Split(':')).Select(x => { if (x.Length != 2) throw new FormatException(); return new[] { Z(x[0], 0, MaxLang), Z(x[1], -1, 1) }; }).OrderBy(x => x[0]).Take(fahrtPunkte).ToArray()); }
    // Wo eine Spur gerade steht, in Schlägen der Zeitleiste
    public double SpurStand(int spur) { lock (schloss) return !spielt ? Anfang : live != null && live.Laeuft ? live.SpurPos(spur) : lauf.Pos; }
    public Func<KeyValuePair<Instrument, int>> Tasten; // was auf den Tasten liegt und wie welche Spur sie klingen, -1 = wie keine

    internal partial class LiveSpiel {
        public double SpurPos(int i) { return i < 0 || i >= MaxSpuren || a[i].Fertig ? 0 : a[i].Pos; }
        // ---------- Mitschreiben: Tasten, Regler und Stummes, gezählt in Schlägen ab dem Anfang der Mitschrift ----------
        class Griff { public double T, D; public int M, V, Spur; public Instrument Mit; } class Pause { public int Spur; public double Von, Bis; }
        double schriftAb; bool fuss; readonly List<Griff> griffe = new List<Griff>(); readonly Dictionary<int, Griff> liegt = new Dictionary<int, Griff>(); readonly HashSet<int> haelt = new HashSet<int>(); readonly List<Pause> pausen = new List<Pause>(); // schriftAb: dazu T, dann ist es der Schlag in der Mitschrift
        static readonly string[] merkNamen = StudioSpur.FahrtNamen.Concat(new[] { "laut" }).ToArray(); readonly List<double[]>[] stand = Enumerable.Range(0, MaxSpuren).Select(i => new List<double[]>()).ToArray(); double gemerkt = -1; const double jedes = .125; // je Spur: Schlag und dann alle Regler, nur wenn sich etwas ändert
        bool Schreibend { get { return schreibt && schrift.Count > 0 && s.spielt; } }
        void MehrLeer() { griffe.Clear(); liegt.Clear(); haelt.Clear(); pausen.Clear(); foreach (var l in stand) l.Clear(); gemerkt = -1; }
        void Horche() {
            if (!Schreibend) return; double p = Math.Max(0, schriftAb + T + Math.Min(0, s.Seitdem)); if (p >= MaxLang) return; var sp = a[0].Spuren;
            for (int i = 0; i < sp.Count && i < MaxSpuren; i++) { int i0 = i; bool still = Schweigt(sp, i); var o = pausen.FindLast(x => x.Spur == i0); bool war = o != null && double.IsInfinity(o.Bis); if (still && !war) pausen.Add(new Pause { Spur = i, Von = p < .02 ? 0 : p, Bis = double.PositiveInfinity }); else if (war && !still) o.Bis = p; }
            if (gemerkt >= 0 && p < gemerkt + jedes) return; double vorher = gemerkt; gemerkt = p;
            for (int i = 0; i < sp.Count && i < MaxSpuren; i++) { var x = sp[i].Bei(a[i].Pos); if (!a[i].Fertig) { Teil da = null; foreach (var t in a[i].Teile) if (t.Von <= a[i].Pos + 1e-6 && t.Bis > a[i].Pos + 1e-6) da = t; if (da != null && da.Fein != null) x = da.Fein.Hier(x); }
                var l = stand[i]; var n = new double[merkNamen.Length + 1]; n[0] = l.Count == 0 ? 0 : p; for (int j = 0; j < merkNamen.Length; j++) n[j + 1] = x.Regler(merkNamen[j]); if (l.Count > 0) { var v = l[l.Count - 1]; bool anders = false; for (int j = 1; j < n.Length; j++) if (Math.Abs(n[j] - v[j]) > 1e-4) anders = true; if (!anders) continue; if (vorher > v[0] + 1e-6) { v = (double[])v.Clone(); v[0] = vorher; l.Add(v); } } l.Add(n); } }
        public void Hoert(int typ, int m, int v) { // im Schloss
            if (typ == 11 && m == 64) { fuss = v >= 64; if (!fuss) { foreach (int x in haelt) Los(x); haelt.Clear(); } return; } if (typ == 8) { if (fuss) haelt.Add(m); else Los(m); return; } if (typ != 9) return; Los(m); haelt.Remove(m); if (!Schreibend || s.Tasten == null) return; var w = s.Tasten(); double p = Jetzt; if (w.Key == null || p < -.3 || p >= MaxLang) return; liegt[m] = new Griff { T = Math.Max(0, p), M = m, V = Math.Max(1, Math.Min(127, v)), Spur = w.Value, Mit = w.Key }; }
        double Jetzt { get { return schriftAb + T + s.Seitdem; } } void Los(int m) { Griff g; if (!liegt.TryGetValue(m, out g)) return; liegt.Remove(m); g.D = Math.Max(.05, Jetzt - g.T); griffe.Add(g); }
        void MehrRueckt(int ab, int um) {
            foreach (var g in griffe.Concat(liegt.Values)) if (g.Spur >= ab) g.Spur = um < 0 && g.Spur == ab ? -1 : g.Spur + um; if (um < 0) pausen.RemoveAll(x => x.Spur == ab); foreach (var x in pausen.ToList()) { if (x.Spur >= ab) x.Spur += um; if (um > 0 && ab > 0 && x.Spur == ab - 1) pausen.Add(new Pause { Spur = ab, Von = x.Von, Bis = x.Bis }); }
            Rueck(stand, ab, um); if (um < 0) stand[MaxSpuren - 1] = new List<double[]>(); else stand[ab] = ab > 0 ? stand[ab].ToList() : new List<double[]>(); }

        // Alles, was außer den Kacheln zu hören war. Die Listen bleiben, wie sie sind, denn es kann danach weitergehen
        class Mehr { public List<Griff> G; public List<Pause> P; public List<double[]>[] S; }
        Mehr MehrJetzt() { double p = s.spielt ? Jetzt : 1e9; return new Mehr { G = griffe.Concat(liegt.Values.Select(g => new Griff { T = g.T, D = Math.Max(.05, Math.Min(p - g.T, 16)), M = g.M, V = g.V, Spur = g.Spur, Mit = g.Mit })).OrderBy(g => g.T).ToList(), P = pausen.Select(x => new Pause { Spur = x.Spur, Von = Math.Round(x.Von * 80) / 80, Bis = Math.Round(x.Bis * 80) / 80 }).ToList(), S = stand.Select(l => l.ToList()).ToArray() }; }
        // Auf Achtzigstel Schläge: Die Datei hat vier Stellen, und krumme Schnitte rutschten beim Runden über den nächsten Ton
        static void Ausschneiden(Studio q, List<Pause> l) {
            foreach (var x in l) foreach (var b in q.Bausteine.Where(b => b.Spur == x.Spur && b.Start < x.Bis - 1e-6 && b.Ende > x.Von + 1e-6).ToList()) { q.Bausteine.Remove(b); if (x.Von > b.Start + 1e-6) q.Bausteine.AddRange(q.Zugeschnitten(q.Zweiter(b), b.Start, x.Von)); if (x.Bis < b.Ende - 1e-6) q.Bausteine.AddRange(q.Zugeschnitten(q.Zweiter(b), x.Bis, b.Ende)); } }
        // Stellt die Regler einer Spur so, wie sie zu hören waren: Ein fester Wert, wo sich nichts bewegt hat, sonst eine Linie. kurve: Lautstärkelinie aus den Kacheln
        static void Stelle(StudioSpur x, List<double[]> l, List<Baustein> bs, double bis, bool laut) {
            if (l.Count == 0 || bs.Count == 0) return; var orte = new List<KeyValuePair<double, Baustein>>(); foreach (var b in bs) for (double t = b.Start + (b.Lang > .6 ? .3 : b.Lang / 2); t < b.Ende; t += .25) orte.Add(new KeyValuePair<double, Baustein>(t, b));
            for (int n = 0; n < merkNamen.Length; n++) { var was = merkNamen[n]; if (was == "laut" && !laut) continue; int nr = n + 1; var linie = l.Select(y => new[] { Math.Min(y[0], bis), y[nr] }).ToArray(); Func<Baustein, bool> frei = b => b.Fein == null || double.IsNaN(b.Fein.HierWert(was)) && (was != "hell" || double.IsNaN(b.Fein.HierWert("dumpf"))); var w = orte.Where(o => frei(o.Value)).Select(o => StudioSpur.Linie(linie, o.Key)).OrderBy(y => y).ToList(); if (w.Count == 0) w = orte.Select(o => StudioSpur.Linie(linie, o.Key)).OrderBy(y => y).ToList(); x.Stell(was, w[w.Count / 2]);
                var soll = bs.Distinct().ToDictionary(b => b, b => (b.Fein == null ? x : b.Fein.Hier(x)).Regler(was)); if (orte.All(o => Math.Abs(soll[o.Value] - StudioSpur.Linie(linie, o.Key)) < .012)) continue;
                foreach (var b in bs) if (!frei(b)) b.Fein = Fein.Neu(b.Fein, f => f.SetzeHier(was, double.NaN)); if (was != "laut") { x.FahrtSetz(was, FahrtRein(linie.ToList(), double.NaN)); continue; }
                double mx = Math.Max(1e-6, linie.Max(y => y[1])); x.Laut = mx; var g = linie.Select(y => y[0]).Concat(x.Kurve == null ? new double[0] : x.Kurve.Select(y => y[0])).Concat(new[] { 0, bis }).Where(y => y <= bis).Distinct().OrderBy(y => y).ToList(); var k = new List<double[]>(); for (int i = 1; i < g.Count; i++) foreach (double t in new[] { g[i - 1] + 1e-7, (g[i - 1] + g[i]) / 2, g[i] - 1e-7 }) k.Add(new[] { Math.Round(t, 4), x.Wert(t) * StudioSpur.Linie(linie, t) / mx }); double fein = .003; var d = StudioSpur.Duenn(k, fein); while (d.Length > 400) d = StudioSpur.Duenn(k, fein *= 1.6); x.Kurve = d; } }
        // Tasten werden Bausteine, wie gespielt. Je Klang eine eigene Spur, ab einem Takt Pause ein neuer Baustein
        static bool Tastenspuren(Studio q, List<Griff> l, List<double[]>[] stand, double bis) {
            bool alle = true;
            foreach (var gr in l.Where(g => g.T < bis - .05).GroupBy(g => g.Spur + "|" + Schluessel(0, g.Mit))) {
                var mit = gr.First().Mit; int von = gr.First().Spur; var neu = new List<Baustein>(); Baustein b = null; double ende = 0; foreach (var g in gr) { if (b == null || g.T - ende >= Takt) neu.Add(b = new Baustein { Start = Math.Floor(g.T / Takt + 1e-9) * Takt, M = new Muster { Id = Muster.NeueId(), Name = mit.Name, Mit = mit } }); double d = Math.Min(g.D, bis - g.T); b.M.Noten.Add(new LNote { T = g.T - b.Start, D = d, M = q.Geschrieben(g.M + mit.Lage, b.M), V = g.V }); ende = b.M.Noten.Max(n => n.T + n.D) + b.Start; b.M.Lang = b.Lang = Math.Max(Takt, Math.Ceiling((ende - b.Start) / Takt - 1e-6) * Takt); }
                // So klingen die eigenen Tasten: ohne Echo, und Hall und Schweben kommen dort nur auf einem von zwei Wegen an, siehe Klang.WieSpur. Sie sind nicht leiser, wenn viele Spuren zugleich spielen
                var x = new StudioSpur { Hall = 0, Laut = Math.Min(2, 1 / Enge) }; if (von >= 0) { Stelle(x, stand[von], neu, bis, false); x.Echo = x.Pumpen = 0; foreach (var was in new[] { "echo", "pumpen" }) x.FahrtSetz(was, null); foreach (var y in new[] { new { W = "hall", F = 520 / 720.0 }, new { W = "schweben", F = 900 / 1100.0 } }) { x.Stell(y.W, x.Regler(y.W) * y.F); if (x.Fahrt != null && x.Fahrt.ContainsKey(y.W)) x.FahrtSetz(y.W, x.Fahrt[y.W].Select(p => new[] { p[0], p[1] * y.F }).ToArray()); } }
                int s = q.Spuren.Count; if (s < MaxSpuren) q.Spuren.Add(x); else { s = Enumerable.Range(0, s).Where(i => q.Bausteine.All(y => y.Spur != i)).DefaultIfEmpty(-1).First(); if (s >= 0) q.Spuren[s] = x; }
                foreach (var y in neu) { y.Spur = s >= 0 ? s : Enumerable.Range(0, q.Spuren.Count).Where(i => q.Frei(i, y.Start, y.Lang)).DefaultIfEmpty(-1).First(); if (y.Spur < 0) { alle = false; continue; } if (s < 0 && q.Spuren[y.Spur].Mit != null) y.Fein = Fein.Neu(null, f => f.Mit = mit); q.Bausteine.Add(y); } } // Alle 16 Spuren belegt: in die Lücken
            return alle; }
    }
}
}
