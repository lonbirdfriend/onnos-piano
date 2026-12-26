// Fingersatz: sucht für jede Hand den bequemsten Weg durch das ganze Lied.
// Spannweiten und die zwölf Regeln stehen in: Parncutt, Sloboda, Clarke, Raekallio, Desain: An Ergonomic Model of Keyboard Fingering for Melodic Fragments (1997).
// Dort geht es um einzelne Töne. Für Griffe kommt hinzu, was die Hand zugleich greifen kann, und wie weit sie als Ganzes wandert.
// Fingersätze, die im Lied stehen, gelten immer.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
// Ein Anschlag einer Hand: welcher Finger liegt auf welcher Taste. Finger 1 bis 5, 0 = frei
class Griff_ { public double T, Bis; public int[] Taste = new int[6]; public bool[] Neu = new bool[6]; public double[] Los = new double[6]; public double Mitte; /* wo der Daumen in Ruhe läge, in weißen Tasten ab C-1, nach außen gezählt */ public string Regel; }

static class Fingersatz {
    // MinPrac, MinComf, MinRel, MaxRel, MaxComf, MaxPrac in Halbtönen, rechte Hand aufwärts
    static readonly Dictionary<int, int[]> weiten = new Dictionary<int, int[]> { { 12, new[] { -5, -3, 1, 5, 8, 10 } }, { 13, new[] { -4, -2, 3, 7, 10, 12 } }, { 14, new[] { -3, -1, 5, 9, 12, 14 } }, { 15, new[] { -1, 1, 7, 10, 13, 15 } }, { 23, new[] { 1, 1, 1, 2, 3, 5 } }, { 24, new[] { 1, 1, 3, 4, 5, 7 } }, { 25, new[] { 2, 2, 5, 6, 8, 10 } }, { 34, new[] { 1, 1, 1, 2, 2, 4 } }, { 35, new[] { 1, 1, 3, 4, 5, 7 } }, { 45, new[] { 1, 1, 1, 2, 3, 5 } } };
    static readonly int[] nichts = new int[6];
    static int[] Weite(int a, int b) { if (a == b) return nichts; int[] w = weiten[Math.Min(a, b) * 10 + Math.Max(a, b)]; return a < b ? w : new[] { -w[5], -w[4], -w[3], -w[2], -w[1], -w[0] }; }
    // Was keine Hand schafft, je Stelle ein Satz. null = geht
    public static string Unmoeglich(Griff_ g, bool li) { int z = li ? -1 : 1; for (int a = 1; a <= 5; a++) for (int b = a + 1; b <= 5; b++) if (g.Taste[a] > 0 && g.Taste[b] > 0) { int d = (g.Taste[b] - g.Taste[a]) * z; var w = Weite(a, b); if (d < Math.Max(1, w[0]) || d > w[5]) return (g.Neu[a] && g.Neu[b] ? "Griff " : "Liegend ") + a + "-" + b + " " + d; } return null; }
    public static string Unmoeglich(Griff_ x, Griff_ y, bool li) { if (y.T > x.Bis + .12 || y.T - x.T > .4) return null; /* hat die Hand Zeit, setzt sie um */ int z = li ? -1 : 1; for (int a = 1; a <= 5; a++) for (int b = 1; b <= 5; b++) if (x.Taste[a] > 0 && y.Taste[b] > 0 && y.Neu[b] && x.Los[a] > y.T - .12) { int d = (y.Taste[b] - x.Taste[a]) * z; if (a == b) { if (d != 0 && Math.Abs(d) > 2 ) return "Rutscht " + a + " " + d; continue; } if (d == 0) continue; var w = Weite(a, b); if (x.Taste.Count(m => m > 0) == 1 && y.Taste.Count(m => m > 0) == 1 && (d < w[0] || d > w[5]) && Math.Abs(d) <= 12) return "Folge " + a + "-" + b + " " + d; } return null; }
    static double Ueber(double s, double min, double max) { return s < min ? min - s : s > max ? s - max : 0; }
    static readonly double[] platz = { 0, .55, 1, 1.45, 2, 3, 3.55, 4, 4.5, 5, 5.45, 6 };
    // Lage einer Taste in weißen Tasten. Links wird gespiegelt, dann gilt für beide Hände: Daumen innen, kleiner Finger außen
    public static double Lage(int m, bool links) { double x = m / 12 * 7 + platz[m % 12]; return links ? -x : x; }

    class Wahl { public int[] F; public double Kosten, Mitte; }
    class Stelle { public double T, Bis; public List<Note> Alle = new List<Note>(); /* nach außen geordnet, liegende dabei */ public HashSet<Note> Neu = new HashSet<Note>(); public List<Wahl> Wahl; public int[] M; /* gespiegelte Höhe */ }

    static IEnumerable<int[]> Griffe(int n, int ab = 1) { if (n == 0) { yield return new int[0]; yield break; } for (int f = ab; f <= 6 - n; f++) foreach (var r in Griffe(n - 1, f + 1)) yield return new[] { f }.Concat(r).ToArray(); }
    static readonly int[][][] griffe = Enumerable.Range(0, 6).Select(n => Griffe(n).ToArray()).ToArray();

    // Regeln 6, 10 und 11 für sich, dazu die Spannweiten im Griff
    static double Griffkosten(Stelle s, int[] f) {
        double k = 0; for (int i = 0; i < f.Length; i++) {
            if (s.Alle[i].Finger > 0 && s.Alle[i].Finger != f[i]) k += s.Alle[i].Offen ? 1.5 : 200; if (f.Length == 1 && f[i] >= 4) k += .7; if (f[i] == 1 && Ton.Schwarz(s.Alle[i].M)) k += 2.5;
            for (int j = i + 1; j < f.Length; j++) { var w = Weite(f[i], f[j]); int d = s.M[j] - s.M[i]; k += .5 * Ueber(d, w[2], w[3]) + 2 * Ueber(d, Math.Max(1, w[1]), w[4]) + 8 * Ueber(d, Math.Max(1, w[0]), w[5]); } }
        return k; }

    // Von einem einzelnen Ton zum nächsten: Regeln 1 bis 3 und 7 bis 12, soweit sie zwei Töne betreffen
    static double Schritt(int ma, bool sa, int a, int mb, bool sb, int b) {
        int d = mb - ma; if (a == b) return d == 0 ? 0 : 16 + Math.Abs(d); if (d == 0) return 2; var w = Weite(a, b);
        bool kreuz = (b - a) * d < 0; double k = (kreuz ? 0 : .8 * Math.Abs(d * 7 / 12.0 - (b - a))) + 2 * Ueber(d, w[1], w[4]) + (a == 1 || b == 1 ? 1 : 2) * Ueber(d, w[2], w[3]) + 10 * Ueber(d, w[0], w[5]);
        if (a == 3 && b == 4) k += 1; if (a == 3 && b == 4 && !sa && sb || a == 4 && b == 3 && sa && !sb) k += 1; if (b == 1 && sb && !sa) k += 2; if (a == 1 && sa && !sb) k += 2; if (b == 5 && sb && !sa) k += 2; if (a == 5 && sa && !sb) k += 2;
        if (kreuz) { if (a != 1 && b != 1) k += 30; else if (sa == sb) k += 1; else if (a == 1 ? sa : sb) k += 3; } return k; }
    // Regeln 4, 5 und 7: drei Töne hintereinander
    static double Dreier(int m1, int f1, int m2, int f2, int m3, int f3) {
        double k = 0; int d = m3 - m1; var w = Weite(f1, f3); double zu = Ueber(d, w[1], w[4]); if (zu > 0) { bool ganz = f2 == 1 && (m2 - m1) * (m3 - m2) > 0 && Ueber(d, w[0], w[5]) > 0; k += (ganz ? 2 : 1) + zu; } else if (d == 0 && f1 != f3) k += 1;
        if (f1 >= 3 && f2 >= 3 && f3 >= 3 && f1 != f2 && f2 != f3 && f1 != f3) k += 1; return k; }

    static double Uebergang(Stelle a, Wahl x, Stelle b, Wahl y) {
        double pause = b.T - a.Alle.Max(n => n.T + n.D), frei = pause > .6 ? .15 : pause > .2 ? .5 : 1; // in einer Pause setzt die Hand neu an
        if (x.F.Length == 1 && y.F.Length == 1) return frei * Schritt(a.M[0], Ton.Schwarz(a.Alle[0].M), x.F[0], b.M[0], Ton.Schwarz(b.Alle[0].M), y.F[0]);
        double k = 1.1 * Math.Abs(y.Mitte - x.Mitte); for (int i = 0; i < y.F.Length; i++) for (int j = 0; j < x.F.Length; j++) { var p = b.Alle[i]; var q = a.Alle[j]; if (p == q) { if (y.F[i] != x.F[j]) k += 40; } else if (p.M == q.M) { if (y.F[i] != x.F[j]) k += 1.5; } else if (y.F[i] == x.F[j]) k += b.Neu.Contains(p) && b.Alle.Contains(q) ? 40 : 1.2; else if ((y.F[i] - x.F[j]) * (b.M[i] - a.M[j]) < 0 && y.F[i] != 1 && x.F[j] != 1) k += 4; } return k * frei; }

    static void Kuerze(List<Note> l, HashSet<Note> neu) { // mehr als fünf Töne: die äußeren bleiben, liegende gehen zuerst
        while (l.Count > 5) { var weg = l.FirstOrDefault(n => !neu.Contains(n)) ?? l[l.Count / 2]; l.Remove(weg); } }

    // Alle Griffe einer Hand der Reihe nach. Vorgaben, die sich in der Schnelle nicht greifen lassen, gelten danach nur noch als Vorschlag
    public static List<Griff_> Suche(Lied lied, char hand, bool alle = false) {
        var g = Weg(lied, hand, alle); bool li = hand == 'l'; for (int mal = 0; mal < 3; mal++) { var enge = new List<double>(); for (int i = 1; i < g.Count; i++) { var u = Unmoeglich(g[i - 1], g[i], li); if (u != null && g[i - 1].Taste.Count(m => m > 0) == 1 && g[i].Taste.Count(m => m > 0) == 1 && Math.Abs(int.Parse(u.Split(' ')[2])) <= 12) for (int j = Math.Max(0, i - 2); j <= Math.Min(g.Count - 1, i + 1); j++) enge.Add(g[j].T); }
            bool neu = false; if (enge.Count > 0) { var wo = new HashSet<double>(enge); foreach (var n in lied.Noten) if (n.Hand == hand && n.Finger > 0 && !n.Offen && wo.Contains(n.T)) n.Offen = neu = true; } if (!neu) break; g = Weg(lied, hand, alle); }
        return g; }
    static bool Greifbar(Stelle s, int[] f) { for (int i = 0; i < f.Length; i++) for (int j = i + 1; j < f.Length; j++) { var w = Weite(f[i], f[j]); int d = s.M[j] - s.M[i]; if (d < Math.Max(1, w[0]) || d > w[5]) return false; } return true; }
    static List<Griff_> Weg(Lied lied, char hand, bool alle) {
        bool li = hand == 'l'; var noten = lied.Noten.Where(n => n.Hand == hand && (alle || !Ton.Fern(n.M))).OrderBy(n => n.T).ToList(); var st = new List<Stelle>(); int o = 0;
        while (o < noten.Count) {
            var s = new Stelle { T = noten[o].T }; var l = new List<Note>(); while (o < noten.Count && noten[o].T < s.T + .03) { if (!l.Any(n => n.M == noten[o].M)) l.Add(noten[o]); o++; } foreach (var n in l) s.Neu.Add(n);
            // Was noch liegt, belegt seinen Finger weiter, solange die Hand beides erreicht
            if (st.Count > 0) foreach (var n in st[st.Count - 1].Alle) { if (n.T + n.D < s.T + Math.Min(.12, n.D * .3) || l.Any(q => q.M == n.M)) continue; if (Math.Max(l.Max(q => q.M), n.M) - Math.Min(l.Min(q => q.M), n.M) > 13) continue; int zn = li ? -1 : 1; if (n.Finger > 0 && l.Any(q => q.Finger > 0 && (q.Finger - n.Finger) * (q.M - n.M) * zn <= 0)) continue; /* laut Vorgabe wird der Finger schon woanders gebraucht */ if (n.Finger == 0 && l.Any(q => q.Finger > 0)) continue; l.Add(n); }
            // Liegen bleibt nur, was ein Finger neben den neuen Tönen wirklich noch halten kann. Den Rest hält das Pedal
            while (true) { l = l.OrderBy(n => li ? -n.M : n.M).ToList(); Kuerze(l, s.Neu); s.Alle = l; s.M = l.Select(n => li ? -n.M : n.M).ToArray(); if (l.All(n => s.Neu.Contains(n)) || griffe[l.Count].Any(f => Greifbar(s, f) && !l.Where((n, i) => n.Finger > 0 && !n.Offen && n.Finger != f[i]).Any())) break; double mitte = s.Neu.Average(n => (double)n.M); l.Remove(l.Where(n => !s.Neu.Contains(n)).OrderByDescending(n => Math.Abs(n.M - mitte)).First()); }
             s.Wahl = griffe[l.Count].Select(f => new Wahl { F = f, Kosten = Griffkosten(s, f), Mitte = l.Select((n, i) => Lage(n.M, li) - (f[i] - 1)).Average() }).ToList(); if (griffe[l.Count].Any(f => Greifbar(s, f))) foreach (var x in s.Wahl) if (!Greifbar(s, x.F)) x.Kosten += 60; st.Add(s); }
        var aus = new List<Griff_>(); if (st.Count == 0) return aus;
        // Bester Weg. Ein Zustand sind zwei Griffe hintereinander, denn manche Regeln brauchen drei Töne
        var her = new List<int[,]>(); double[,] k0 = null; for (int i = 0; i < st.Count; i++) {
            var b = st[i]; int nb = b.Wahl.Count; if (i == 0) { k0 = new double[1, nb]; for (int y = 0; y < nb; y++) k0[0, y] = b.Wahl[y].Kosten; her.Add(new int[1, nb]); continue; }
            var a = st[i - 1]; int na = a.Wahl.Count, nv = k0.GetLength(0); var k1 = new double[na, nb]; var h = new int[na, nb]; var v = i > 1 ? st[i - 2] : null; bool drei = v != null && v.Alle.Count == 1 && a.Alle.Count == 1 && b.Alle.Count == 1 && b.T - v.T < 2;
            for (int x = 0; x < na; x++) for (int y = 0; y < nb; y++) { double best = double.MaxValue; int wer = 0; for (int z = 0; z < nv; z++) { double k = k0[z, x]; if (drei) k += Dreier(v.M[0], v.Wahl[z].F[0], a.M[0], a.Wahl[x].F[0], b.M[0], b.Wahl[y].F[0]); if (k < best) { best = k; wer = z; } } k1[x, y] = best + b.Wahl[y].Kosten + Uebergang(a, a.Wahl[x], b, b.Wahl[y]); h[x, y] = wer; }
            k0 = k1; her.Add(h); }
        int bx = 0, by = 0; for (int x = 0; x < k0.GetLength(0); x++) for (int y = 0; y < k0.GetLength(1); y++) if (k0[x, y] < k0[bx, by]) { bx = x; by = y; }
        var weg = new int[st.Count]; for (int i = st.Count - 1; i >= 0; i--) { weg[i] = by; int z = her[i][bx, by]; by = bx; bx = z; }
        for (int i = 0; i < st.Count; i++) { var s = st[i]; var w = s.Wahl[weg[i]]; var g = new Griff_ { T = s.T, Mitte = w.Mitte }; for (int j = 0; j < w.F.Length; j++) { int f = w.F[j]; var n = s.Alle[j]; g.Taste[f] = n.M; g.Neu[f] = s.Neu.Contains(n); double los = n.T + n.D; if (n.Danach > 0) los = Math.Min(los, n.Danach - Math.Min(.12, (n.Danach - n.T) * .35)); g.Los[f] = Math.Max(n.T + .03, los); } g.Bis = g.Los.Max(); aus.Add(g); }
        for (int i = 1; i < aus.Count; i++) { aus[i].Regel = Regel(aus[i - 1], aus[i], li); } return aus; }

    // Was an dieser Stelle zu lernen ist, in einem Satz. null = nichts Besonderes
    static string Regel(Griff_ a, Griff_ b, bool li) {
        var fa = Enumerable.Range(1, 5).Where(f => a.Taste[f] > 0).ToArray(); var fb = Enumerable.Range(1, 5).Where(f => b.Taste[f] > 0).ToArray(); int z = li ? -1 : 1;
        if (fa.Length == 1 && fb.Length == 1 && b.T - a.T < 1.6) { int x = fa[0], y = fb[0], d = (b.Taste[y] - a.Taste[x]) * z; if (x != 1 && y == 1 && d > 0 && d <= 5) return Spr.T("Der Daumen wandert unter der Hand durch"); if (x == 1 && y != 1 && d < 0 && d >= -5) return Spr.F("Finger {0} steigt über den Daumen", y); if (d == 0 && x != y) return Spr.T("Gleiche Taste, anderer Finger"); }
        if (fb.Length > 1 && b.Taste[1] > 0 && b.Taste[5] > 0 && Math.Abs(b.Taste[5] - b.Taste[1]) == 12) return Spr.T("Oktave: Daumen und kleiner Finger");
        if (Math.Abs(b.Mitte - a.Mitte) >= 4.5) return Spr.T("Sprung: Schau schon auf die neue Taste"); if (fb.Length >= 3) return Spr.T("Griff: Alle Finger drücken zusammen");
        if (fb.Any(f => Ton.Schwarz(b.Taste[f])) && !fa.Any(f => Ton.Schwarz(a.Taste[f]))) return Spr.T("Schwarze Taste: Die Hand rutscht ein Stück nach vorn"); return null; }
}
}
