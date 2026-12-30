// „Das behalten!“: Was zuletzt auf den Tasten gespielt wurde, wird ein Baustein, auch wenn niemand auf Aufnehmen gedrückt hat. Nur Tasten, nie das Mikrofon.
// Läuft der Song, liegt jeder Ton da, wo er zu hören war. Steht er, sucht das Spielhirn Tempo, Eins, Tonart und Akkorde. Ist es sich nicht sicher, bleibt alles, wie es gespielt wurde
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
class Spielton { public double T, D = -1, Platz = -1; public int M, V; public Instrument Mit; } // T, D in Sekunden, D unter 0 = klingt noch. Platz: Stelle im Song, -1 = er stand

class Spielspeicher {
    public const double Weite = 120, Pause = 4; readonly List<Spielton> alle = new List<Spielton>(); readonly Dictionary<int, Spielton> unten = new Dictionary<int, Spielton>(); readonly HashSet<Spielton> gehalten = new HashSet<Spielton>(); bool pedal; readonly object zu = new object(); public Func<double> Uhr, Ort; public Func<Instrument> Mit; public Func<bool> Taub = () => false; public int Version { get; private set; }
    // Vom Klang gemeldet, siehe Klang.Mitschnitt. Kommt auch aus dem MIDI-Faden
    public void Hoert(int typ, int a, int b) {
        lock (zu) { double j = Uhr(); if (typ == 11) { if (a != 64) return; pedal = b >= 64; if (!pedal) { foreach (var x in gehalten) x.D = j - x.T; gehalten.Clear(); } return; }
            if (typ == 9 || typ == 8) { Spielton x; if (unten.TryGetValue(a, out x)) { unten.Remove(a); if (pedal && typ == 8) gehalten.Add(x); else x.D = Math.Max(.03, j - x.T); } if (typ == 8) return; foreach (var y in gehalten.Where(y => y.M == a).ToList()) { y.D = j - y.T; gehalten.Remove(y); } if (Taub()) return; x = new Spielton { T = j, M = a, V = b, Mit = Mit(), Platz = Ort() }; unten[a] = x; alle.Add(x); alle.RemoveAll(y => y.T < j - Weite); Version++; } } }
    public void Vergiss() { lock (zu) { alle.Clear(); unten.Clear(); gehalten.Clear(); Version++; } }
    // Das letzte zusammenhängende Stück: zurück bis zu einer Pause, einem anderen Instrument oder dem Moment, als der Song anging oder aufhörte
    public List<Spielton> Letztes() {
        lock (zu) { var r = new List<Spielton>(); double j = Uhr(); for (int i = alle.Count - 1; i >= 0; i--) { var x = alle[i]; if (r.Count > 0) { var n = r[r.Count - 1]; double ende = alle.Take(i + 1).Skip(Math.Max(0, i - 12)).Max(y => y.D < 0 ? j : y.T + y.D); if (n.T - Math.Max(ende, x.T) > Pause || x.Mit != n.Mit || x.Platz >= 0 != n.Platz >= 0) break; } r.Add(x); }
            r.Reverse(); return r.Select(x => new Spielton { T = x.T, D = x.D < 0 ? Math.Max(.05, j - x.T) : x.D, Platz = x.Platz, M = x.M, V = x.V, Mit = x.Mit }).ToList(); } }
    public bool Da { get { lock (zu) return alle.Count >= 3 && Uhr() - alle[alle.Count - 1].T < 90 && Letztes().Count >= 3; } }
}

// Aus freiem Spiel werden Schläge, Takte und Akkorde
class Spielhirn {
    public double Bpm, Null; /* Sekunde der ersten Eins */ public bool Sicher; public double Streuung; public int Versatz; /* Tonart, 0 bis 11 */ public int[] Harmonie = new int[0]; public List<LNote> Noten = new List<LNote>(); public double Lang = 4; double[] schlag; int eins; public double Guete;
    class Anschlag { public double T, Kraft, Platz; public int Tief; public List<Spielton> Toene = new List<Spielton>(); }
    // imTakt: auf Sechzehntel ziehen. fest: über 0 = so schnell ist der Song schon
    public static Spielhirn Hoere(List<Spielton> l, bool imTakt) {
        var h = new Spielhirn(); if (l.Count == 0) return h; l = l.OrderBy(x => x.T).ToList(); var a = new List<Anschlag>(); foreach (var x in l) { var letzter = a.Count == 0 ? null : a[a.Count - 1]; if (letzter == null || x.T - letzter.Toene[0].T > .06) a.Add(letzter = new Anschlag { T = x.T, Tief = 127 }); letzter.Toene.Add(x); letzter.Tief = Math.Min(letzter.Tief, x.M); }
        foreach (var x in a) { x.T = x.Toene.Average(y => y.T); x.Kraft = Math.Min(2.2, x.Toene.Average(y => y.V) / 90.0 * (.75 + .25 * x.Toene.Count) + (x.Tief < 55 ? .3 : 0)); }
        h.Sicher = a.Count >= 6 && h.Schlaege(a); if (h.Sicher) { h.Eins(a); h.Setze(l, a, imTakt); } h.Tonart(l); return h; }

    // ---------- Tempo und Schläge ----------
    const double Schritt = .01; bool Schlaege(List<Anschlag> a) {
        double t0 = a[0].T - .5, ende = a[a.Count - 1].T + .5; int n = (int)((ende - t0) / Schritt) + 1; var o = new double[n]; foreach (var x in a) { int m = (int)Math.Round((x.T - t0) / Schritt); for (int i = Math.Max(0, m - 7); i <= Math.Min(n - 1, m + 7); i++) o[i] += x.Kraft * Math.Exp(-.5 * (i - m) * (i - m) / 6.25); }
        double best = double.MinValue, best2 = double.MinValue; for (double b = 56; b < 178; b *= 1.025) { var s = Verfolge(o, 60 / b / Schritt, t0); if (s.Length < 3) continue; double w = Werte(a, s, b); if (w > best) { if (Math.Abs(Math.Log(b / Math.Max(1, Bpm), 2)) > .06) best2 = best; best = w; schlag = s; Bpm = b; } } if (schlag == null) return false;
        // Aus den Schlägen selbst, das Raster beim Suchen war grob
        Glaette(a); var je = new List<double>(); for (int i = 1; i < schlag.Length; i++) je.Add(schlag[i] - schlag[i - 1]); Bpm = 60 * (schlag.Length - 1) / (schlag[schlag.Length - 1] - schlag[0]); if (Math.Abs(Bpm - Math.Round(Bpm)) < 1) Bpm = Math.Round(Bpm); Bpm = Math.Max(50, Math.Min(200, Bpm));
        double q = 0, z = 0; foreach (var x in a) { x.Platz = Ort(x.T); double r = x.Platz * 4 - Math.Round(x.Platz * 4); q += r * r; z++; } Streuung = Math.Sqrt(q / z) / 4; Guete = best; double ungleich = je.Select(x => Math.Abs(x / (60 / Bpm) - 1)).OrderBy(x => x).ElementAt((int)(je.Count * .8)); return Streuung < .046 && best > .33 && ungleich < .16; }
    // Der beste Weg durch die Anschläge, bei dem jeder Schritt ungefähr einen Schlag lang ist
    static double[] Verfolge(double[] o, double je, double t0) {
        int n = o.Length; var c = new double[n]; var her = new int[n]; int kurz = (int)(je * .75), lang = (int)(je * 1.3) + 1; var strafe = new double[lang + 1]; for (int v = kurz; v <= lang; v++) { double x = Math.Log(v / je, 2); strafe[v] = 60 * x * x; } for (int i = 0; i < n; i++) { double b = 0; int w = -1; for (int v = Math.Max(1, kurz); v <= lang && v <= i; v++) { double x = c[i - v] - strafe[v]; if (x > b) { b = x; w = i - v; } } c[i] = b + o[i]; her[i] = w; }
        int e = n - 1; for (int i = n - 1; i >= Math.Max(0, n - 1 - (int)je - 50); i--) if (c[i] > c[e]) e = i; var r = new List<double>(); for (int i = e; i >= 0; i = her[i]) { r.Add(t0 + i * Schritt); if (her[i] < 0) break; } r.Reverse(); return r.ToArray(); }
    // Viele Töne sollen auf dem Schlag liegen, der Rest auf Achteln, wenige dazwischen, und kaum ein Schlag darf leer sein. Um hundert herum ist am wahrscheinlichsten
    double Werte(List<Anschlag> a, double[] s, double bpm) {
        var alt = schlag; schlag = s; double w = 0, z = 0; var voll = new HashSet<int>(); foreach (var x in a) { double p = Ort(x.T), v = Math.Round(p * 4) / 4, r = (p - v) / .055; double wo = Math.Abs(v - Math.Round(v)) < .01 ? 1 : Math.Abs(v * 2 - Math.Round(v * 2)) < .01 ? .62 : .3; w += x.Kraft * wo * Math.Exp(-.5 * r * r); z += x.Kraft; if (wo == 1 && Math.Abs(r) < 2.5) voll.Add((int)Math.Round(v)); } schlag = alt; double leer = 1 - voll.Count / (double)s.Length, l = Math.Log(bpm / 104, 2); return w / z - .42 * leer - .32 * l * l; }
    double Ort(double t) { int n = schlag.Length, i = Array.BinarySearch(schlag, t); if (i < 0) i = ~i - 1; i = Math.Max(0, Math.Min(n - 2, i)); return i + (t - schlag[i]) / (schlag[i + 1] - schlag[i]); }
    // Jeder Schlag rückt halb auf das, was ringsum gespielt wurde: Ein einzelner wackliger Ton soll nicht alle anderen verschieben
    void Glaette(List<Anschlag> a) {
        int n = schlag.Length; var ziel = new double[n]; var kraft = new double[n]; foreach (var x in a) { double p = Ort(x.T); int i = (int)Math.Round(p); if (i < 0 || i >= n || Math.Abs(p - i) > .12) continue; ziel[i] += x.T * x.Kraft; kraft[i] += x.Kraft; } for (int i = 0; i < n; i++) ziel[i] = kraft[i] > 0 ? ziel[i] / kraft[i] : schlag[i];
        var neu = new double[n]; for (int i = 0; i < n; i++) { double sw = 0, sx = 0, sy = 0, sxx = 0, sxy = 0; for (int k = Math.Max(0, i - 4); k <= Math.Min(n - 1, i + 4); k++) { double w = (kraft[k] > 0 ? 1 : .15) * (5 - Math.Abs(k - i)), x = k - i; sw += w; sx += w * x; sy += w * ziel[k]; sxx += w * x * x; sxy += w * x * ziel[k]; } double nen = sw * sxx - sx * sx; neu[i] = nen < 1e-9 ? ziel[i] : (sy * sxx - sx * sxy) / nen; } for (int i = 1; i < n; i++) if (neu[i] <= neu[i - 1] + .1) return; schlag = neu; }

    // ---------- Welcher Schlag ist die Eins? ----------
    // Da wechseln die Akkorde, da kommt der Bass, da wird es lauter, und meistens fängt jemand damit an
    void Eins(List<Anschlag> a) {
        foreach (var x in a) x.Platz = Ort(x.T); var w = new double[4]; Func<double, int> f = p => (((int)Math.Round(p)) % 4 + 4) % 4; double laut = a.Average(x => x.Kraft); HashSet<int> akkord = null; int bass = -1; double basswechsel = -1; foreach (var x in a) { bool auf = Math.Abs(x.Platz - Math.Round(x.Platz)) < .13; var pc = new HashSet<int>(x.Toene.Select(y => y.M % 12)); if (auf) { int i = f(x.Platz); w[i] += .5 * (x.Kraft - laut); if (x.Toene.Count >= 3) { if (akkord == null || pc.Count(y => !akkord.Contains(y)) >= 1) w[basswechsel >= 0 && x.Platz - basswechsel < 1.2 ? f(basswechsel) : i] += 1.6; /* kam der neue Bass schon einen Schlag vorher, gehört ihm der Wechsel */ w[i] += .3; akkord = pc; } if (x.Tief < 57) { w[i] += .45; if (x.Tief != bass) { w[i] += .6; basswechsel = x.Platz; } } double lang = x.Toene.Max(y => y.D) * Bpm / 60; w[i] += Math.Min(.5, lang / 8); } if (x.Tief < 57) bass = x.Tief; }
        double je = Math.Max(1, a.Count / 8.0); w[f(a[0].Platz)] += 1.1 * Math.Min(je, 2.5); if (Math.Abs(a[0].Platz - Math.Round(a[0].Platz)) > .2) w[(f(Math.Ceiling(a[0].Platz)))] += .8; int best = 0; for (int i = 1; i < 4; i++) if (w[i] > w[best] + 1e-9) best = i; eins = best; double p0 = Math.Round(a[0].Platz * 4) / 4; while (eins > p0 + 1e-6) eins -= 4; while (eins + 4 <= p0 + 1e-6) eins += 4;
        // Ein kurzer Auftakt gehört hinten in den Kreis, nicht als fast leerer Takt nach vorn
        Null = eins >= 0 && eins < schlag.Length ? schlag[eins] : schlag[0] + (eins - 0) * 60 / Bpm; }
    void Setze(List<Spielton> l, List<Anschlag> a, bool imTakt) {
        double ende = 0; var alle = new List<LNote>(); foreach (var x in a) foreach (var y in x.Toene) { double p = Ort(y.T) - eins, e = Ort(y.T + y.D) - eins, t = imTakt ? Math.Round((x.Platz - eins) * 4) / 4 : Math.Max(0, p); double d = imTakt ? Math.Max(.25, Math.Round((e - t) * 4) / 4) : Math.Max(.08, e - p); alle.Add(new LNote { T = Math.Max(0, t), D = d, M = y.M, V = y.V }); }
        double letzter = alle.Max(n => n.T); Lang = Math.Max(4, Math.Ceiling((letzter + .24) / 4) * 4); double kurzTakt = alle.Where(n => n.T >= Lang - 4).Sum(n => 1); /* ein einzelner Schlusston auf der nächsten Eins ist ein Ende, kein neuer Takt */ if (Lang > 4 && Lang % 8 == 4 && letzter <= Lang - 4 + .01 && kurzTakt <= 1) { alle.RemoveAll(n => n.T >= Lang - 4 - .01); Lang -= 4; } foreach (var n in alle) { n.D = Math.Min(n.D, Lang - n.T); ende = Math.Max(ende, n.T + n.D); } Noten = Eindeutig(alle); }
    // Derselbe Ton zweimal übereinander geht nicht
    public static List<LNote> Eindeutig(List<LNote> l) { var r = new List<LNote>(); foreach (var g in l.GroupBy(n => n.M)) { LNote vor = null; foreach (var n in g.OrderBy(n => n.T)) { if (vor != null && n.T - vor.T < .05) { vor.D = Math.Max(vor.D, n.D); vor.V = Math.Max(vor.V, n.V); continue; } if (vor != null && vor.T + vor.D > n.T) vor.D = n.T - vor.T; r.Add(n); vor = n; } } return r.OrderBy(n => n.T).ThenBy(n => n.M).ToList(); }

    // ---------- Tonart und Akkorde ----------
    static readonly int[] weiss = { 0, 2, 4, 5, 7, 9, 11 }; static readonly double[] dur = { 1, .1, .55, .1, .75, .6, .1, .85, .1, .6, .1, .45 };
    void Tonart(List<Spielton> l) {
        var w = new double[12]; foreach (var x in l) w[x.M % 12] += Math.Min(1.5, x.D) * x.V / 100.0 + .15; double best = double.MinValue; int tief = l.OrderBy(x => x.T).First().M % 12; for (int k = 0; k < 12; k++) { double s = 0; for (int i = 0; i < 12; i++) s += dur[i] * w[(i + k) % 12]; double aussen = Enumerable.Range(0, 12).Where(i => !weiss.Contains((i - k + 12) % 12)).Sum(i => w[i]); s -= 1.2 * aussen; int v = k > 6 ? 12 - k : k; s = s / w.Sum() - .002 * v + (tief == k ? .02 : tief == (k + 9) % 12 ? .012 : 0); if (s > best) { best = s; Versatz = k; } }
        if (Sicher) { int um = Versatz > 6 ? Versatz - 12 : Versatz; Harmonie = Akkorde(Noten.Select(n => new LNote { T = n.T, D = n.D, M = n.M - um, V = n.V }).ToList(), (int)(Lang / 4)); } }
    // Einer der sechs Akkorde je Takt, für Noten in C. Ein leerer Takt behält den vorigen
    public static int[] Akkorde(List<LNote> n, int takte) {
        var r = new int[Math.Max(1, takte)]; int vor = 0; for (int t = 0; t < r.Length; t++) { double von = t * 4, bis = von + 4; var w = new double[12]; double sum = 0; int tief = 999; double tiefWert = 0; foreach (var x in n) { double a = Math.Max(von, x.T), e = Math.Min(bis, x.T + x.D); if (e - a < .05) continue; double g = (Math.Min(2, e - a) + (x.T % 4 < .01 ? .8 : x.T % 2 < .01 ? .4 : 0)) * x.V / 100.0; w[(x.M % 12 + 12) % 12] += g; sum += g; if (x.T < von + 1.1 && x.M < tief) { tief = x.M; tiefWert = g; } } if (sum <= 0) { r[t] = vor; continue; }
            double best = double.MinValue; for (int a = 0; a < 6; a++) { var ak = Klangkunst.AkkordToene(a); double s = (w[ak[0]] * 1.05 + w[ak[1]] + w[ak[2]] * .9) / sum; for (int i = 0; i < 3; i++) if (w[ak[i]] > 0) s += .07; if (tief < 999 && tief % 12 == ak[0]) s += tief < 57 ? .35 : .08; if (a == vor && t > 0) s += .02; if (t == 0 && (a == 0 || a == 5)) s += .04; s -= a == 2 ? .03 : a == 1 ? .015 : 0; if (s > best) { best = s; r[t] = a; } } vor = r[t]; } return r; }
}

partial class Studio {
    // Wo im Song gerade etwas zu hören ist, -1 = er steht
    public double JetztOrt { get { lock (schloss) return !spielt || will || vorlauf > 0 ? -1 : lauf.Pos + Math.Min(.5, uhr.Elapsed.TotalSeconds - letzteZeit) * bpm / 60; } }
    public class Behaltenes { public Muster Muster; public bool Gut; public Baustein Baustein; public bool Sicher, ImSong; public int Toene; public string Satz; }
    // null = nichts gespielt oder kein Platz. Ein Schritt fürs Rückgängig
    public Behaltenes Behalte(List<Spielton> l, int spur = -1) {
        if (l == null || l.Count == 0) return null; var r = new Behaltenes { ImSong = l[0].Platz >= 0 }; var mit = l[0].Mit; var m = new Muster { Id = Muster.NeueId(), Name = mit.Name, Mit = mit, Art = mit.Gruppe == "Trommeln" && mit.Bank == 128 && mit.Name != "Pauken" && StudioKasten.Sets.Contains(mit) ? "beat" : "eigen" }; double start; if (r.ImSong && live != null && live.Laeuft) return InKachel(l, m, spur, r); Merke(); if (r.ImSong) start = ImSongLage(l, m); else start = AusFreiem(l, m, r); if (m.Noten.Count == 0) return null; r.Toene = m.Noten.Count; foreach (var n in m.Noten) n.M = Geschrieben(n.M + mit.Lage, m); r.Baustein = LegeDazu(m, spur, start, m.Lang); if (r.Baustein == null) { r.Satz = Spr.T("Auf den Spuren ist kein Platz mehr."); return r; }
        r.Satz = r.ImSong ? Spr.T("Behalten. Es liegt da, wo du es gespielt hast.") : r.Sicher && m.Beat ? Spr.F("Behalten: ein Beat, Tempo {0}.", Math.Round(bpm)) : r.Sicher ? Spr.F("Behalten: Tempo {0}, {1}.", Math.Round(bpm), TonartName(tonart, InMoll)) : Spr.T("Behalten, genau so, wie du es gespielt hast."); r.Muster = r.Baustein.M; r.Gut = true; Neu(); return r; }
    // In Live liegt es in der Kachel vom führenden Teil. Was noch im Teil davor gespielt wurde, gehört nicht dazu
    Behaltenes InKachel(List<Spielton> l, Muster m, int spur, Behaltenes r) {
        var t = Live.Fuehrt; l = l.Where(x => x.Platz >= t.Start - 1e-6 && x.Platz < t.Ende + .13).ToList(); if (l.Count == 0) return null; double a = ImSongLage(l, m); foreach (var n in m.Noten) { n.T += a - t.Start; n.M = Geschrieben(n.M + m.Mit.Lage, m); } m.Lang = t.Ende - t.Start; Func<int, bool> passt = i => Bausteine.Where(b => b.Spur == i).All(b => Aenderbar(b) && b.M.Beat == m.Beat && Klingt(b).Name == m.Mit.Name);
        if (spur < 0 || spur >= Spuren.Count || !passt(spur)) spur = Enumerable.Range(0, Spuren.Count).Where(i => passt(i)).OrderBy(i => Bausteine.Any(b => b.Spur == i) ? 0 : 1).DefaultIfEmpty(-1).First(); if (spur < 0) { if (Spuren.Count >= MaxSpuren) { r.Satz = Spr.T("Auf den Spuren ist kein Platz mehr."); return r; } lock (schloss) Spuren.Add(new StudioSpur()); spur = Spuren.Count - 1; }
        r.Toene = m.Noten.Count; r.Muster = m; r.Gut = FuelleKachel(spur, t, m) >= 0; r.Satz = r.Gut ? Spr.F("Behalten. Es liegt in „{0}“.", TeileLeiste.Titel(t)) : TeilGrund ?? Spr.T("Das ging gerade nicht."); return r; }
    // Läuft der Song im Kreis, zählt die letzte Runde: Was davor war, hätte sie ja noch einmal spielen können
    double ImSongLage(List<Spielton> l, Muster m) {
        double von = lauf.Von, bis = lauf.Bis, runde = bis - von, letzter = l[l.Count - 1].T; if (lauf.Kreis && runde > 0) l = l.Where(x => (letzter - x.T) * bpm / 60 < runde - .05).ToList(); var n = new List<LNote>(); foreach (var x in l) { double p = x.Platz, d = x.D * bpm / 60; if (ImTakt) { p = Math.Round(p * 4) / 4; d = Math.Max(.25, Math.Round(d * 4) / 4); } if (lauf.Kreis && p >= bis - 1e-6) p = von; n.Add(new LNote { T = p, D = Math.Max(.08, d), M = x.M, V = x.V }); }
        double a = Math.Floor(n.Min(x => x.T) / 4 + 1e-6) * 4, e = Math.Min(MaxLang, Math.Ceiling((n.Max(x => x.T) + .01) / 4) * 4); m.Lang = Math.Max(4, e - a); foreach (var x in n) { x.T -= a; x.D = Math.Min(x.D, m.Lang - x.T); } m.Noten = Spielhirn.Eindeutig(n.Where(x => x.T >= 0 && x.D > .01).ToList()); return a; }
    double AusFreiem(List<Spielton> l, Muster m, Behaltenes r) {
        var h = Spielhirn.Hoere(l, ImTakt); r.Sicher = h.Sicher; bool leer = Bausteine.Count == 0; double start = leer ? 0 : Math.Floor(Anfang / 4) * 4; if (h.Sicher) { m.Noten = h.Noten; m.Lang = Math.Min(h.Lang, MaxLang - start); m.Noten.RemoveAll(x => x.T >= m.Lang - .01); if (leer) { SetzeTempo(h.Bpm); if (Stimmbar(m.Mit)) { SetzeTonart(h.Versatz); for (int i = 0; i < MaxTakte; i++) Harmonie[i] = h.Harmonie[i % h.Harmonie.Length]; } } return start; }
        double null0 = l.Min(x => x.T); m.Noten = Spielhirn.Eindeutig(l.Select(x => new LNote { T = (x.T - null0) * bpm / 60, D = Math.Max(.08, x.D * bpm / 60), M = x.M, V = x.V }).ToList()); m.Lang = Math.Min(MaxLang - start, Math.Max(4, Math.Ceiling((m.Noten.Max(x => x.T) + .05) / 4) * 4)); m.Noten.RemoveAll(x => x.T >= m.Lang - .01); foreach (var x in m.Noten) x.D = Math.Min(x.D, m.Lang - x.T); return start; }
}
}
