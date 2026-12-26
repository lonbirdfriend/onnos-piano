// Lieder: liest Standard-MIDI-Dateien und baut Übungsstücke. Zeiten gibt es in Sekunden (T, D) und in Viertelnoten (B, L).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Klavier {
// Hand: r rechts, l links, x Begleitband (spielt immer von allein)
class Note { public double T, D, B, L; public int M, Finger, FingerDatei = -1 /* so steht er in der Datei */, Band = -1, V, Schrift, Taste; /* Taste, mit der der Ton getroffen wurde, im Rhythmus zählt jede */ public char Hand; public bool Offen; /* Fingerzahl aus der Datei, die sich so nicht greifen lässt */ public bool Mein, Ok, Vorbei, Gespielt, Ueber, Fehl; public long Seit; /* Uhrzeit des Anschlags */ public double Nach; /* so lange hält das Pedal der Datei den Ton, 0 = gar nicht */ public double Danach; /* wann dieselbe Taste gleich danach wieder dran ist, 0 = nicht */ public double Abstand, Gehalten; /* Anteil der Länge, die gehalten wurde, 0 = noch unten */ public int Kanal { get { return Band >= 0 ? Band : Hand == 'r' ? 1 : 2; } } }
class TaktInfo { public double B, L; public int Zaehler, Nenner, Vz; } // Beginn und Länge in Vierteln, Vorzeichen (+ Kreuze, - b)
static partial class Ton {
    static readonly string[] N = { "C", "Cis", "D", "Dis", "E", "F", "Fis", "G", "Gis", "A", "B", "H" }, NEn = { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "B♭", "B" };
    public static string Name(int m) { return (Spr.En ? NEn : N)[((m % 12) + 12) % 12]; }
    // Im Programm und in allen Dateien heißen Töne und Akkorde deutsch (H, B, Cis, Am, C/E). Erst die Anzeige schreibt sie um: H7 wird B7, B wird B♭
    static readonly Regex akkord = new Regex("^(As|Es|[A-H](?:is|es)?)(m|maj7|m7|m6|7|6|5|sus2|sus4|dim)?(?:/(As|Es|[A-H](?:is|es)?))?$");
    static string Umschreiben(string t) { return t == "H" ? "B" : t == "B" ? "B♭" : (t[0] == 'H' ? "B" : t.Substring(0, 1)) + (t.Length == 1 ? "" : t.EndsWith("is") ? "♯" : "♭"); }
    public static string Zeig(string name) { var m = Spr.En && name != null ? akkord.Match(name) : null; return m == null || !m.Success ? name : Umschreiben(m.Groups[1].Value) + m.Groups[2].Value + (m.Groups[3].Success ? "/" + Umschreiben(m.Groups[3].Value) : ""); }
    // „C-Dur“ und „a-Moll“ heißen auf Englisch C major und A minor
    public static string Tonart(string grund, bool moll) { return Spr.En ? Zeig(grund) + (moll ? " minor" : " major") : moll ? grund.ToLower() + "-Moll" : grund + "-Dur"; }
    public static bool Schwarz(int m) { switch (((m % 12) + 12) % 12) { case 1: case 3: case 6: case 8: case 10: return true; } return false; }
    public static int Min = 36, Max = 84; // Tasten des Keyboards in Grundstellung, siehe Geraet.cs. Ohne Keyboard 49 Tasten
    public static bool Fern(int m) { return !Reicht(m); } // liegt außerhalb ihrer Tasten, spielt das Programm
    public static int Von = 36, Breit = 48; // was der Bildschirm gerade zeigt: erste Taste und Weite in Halbtönen
    public static int Bis { get { return Von + Breit; } }
}
class Lied {
    public string Titel, Datei; public List<Note> Noten; public double Ende, Schlag = .5; public int Takt = 4; public List<TaktInfo> Takte = new List<TaktInfo>(); public Dictionary<int, int> Klaenge = new Dictionary<int, int>(); // Band: Kanal -> Klang
    public Vortrag Zeichen; public bool Wortlaut; /* Die Datei trägt die Marke VORTRAG: Ihre Lautstärken gelten beim Vorspielen genau so */ public bool MitBand { get { return Klaenge.Count > 0; } }
    List<double[]> tempi = new List<double[]> { new double[] { 0, .5, 0 } }; double erst; bool auftakt; static readonly Dictionary<string, double[]> taktstriche = new Dictionary<string, double[]> { { "Beethoven - Sonate G-Dur op. 49 Nr. 2, Menuett", new double[] { 1 } }, { "Burgmüller - Etüde 09 - Die Jagd", new double[] { .5 } }, { "Burgmüller - Etüde 12 - Der Abschied", new double[] { 1.5 } }, { "Chopin - Prélude 4 e-Moll", new double[] { 1 } }, { "Chopin - Prélude 7 A-Dur", new double[] { 1 } }, { "Joplin - Maple Leaf Rag", new double[] { .5 } }, { "Rameau - Tambourin", new double[] { 2 } }, { "Schumann - Träumerei", new double[] { 1 } }, { "Tschaikowski - Altfranzösisches Lied", new double[] { .5 } } }; // Viertel, Sekunden je Viertel, Sekunde
    double Roh(double b) { var x = tempi[0]; foreach (var y in tempi) if (y[0] <= b) x = y; else break; return x[2] + (b - x[0]) * x[1]; }
    public double Zeit(double b) { return Roh(b) - erst; }
    public double Viertel(double t) { t += erst; var x = tempi[0]; foreach (var y in tempi) if (y[2] <= t) x = y; else break; return x[0] + (t - x[2]) / x[1]; }
    // Anschlag beim Anhören: so verschieden wie in der Datei, aber jede Hand im Mittel gleich laut, rechts 92 und links 64. Große Unterschiede werden gestaucht, damit Leises hörbar bleibt und Lautes nicht anstößt
    Dictionary<char, double[]> anschlag; readonly Dictionary<char, List<Griff_>> griffe = new Dictionary<char, List<Griff_>>();
    // Die Zahlen im Blatt und die Hände sollen dasselbe zeigen. In manchen Liedern liegt laut Datei ein Finger auf zwei Tasten zugleich, das wird hier berichtigt
    // Was außerhalb der Tasten liegt, spielt das Programm und braucht keinen Finger. Beim Zuhören zählt alles, denn dann sieht man auch alles. Gerechnet wird nur neu, wenn sich dabei etwas ändert
    string griffStand; bool griffAlle; public void FingerAngleichen(bool alle = false) {
        if (!alle && Noten.All(n => n.Hand == 'x' || !Ton.Fern(n.M))) alle = true; var s = alle ? "" : Ton.Min + Ton.Lage + " " + (Ton.Max + Ton.Lage); if (s == griffStand) return; griffStand = s; griffAlle = alle; griffe.Clear(); foreach (var n in Noten) { if (n.FingerDatei < 0) n.FingerDatei = n.Finger; n.Finger = n.FingerDatei; n.Offen = false; }
        foreach (char h in "rl") { if (!Noten.Any(n => n.Hand == h && n.Finger > 0)) continue; var g = Griffe(h); int i = 0; foreach (var n in Noten.Where(n => n.Hand == h && n.Finger > 0 && (alle || !Ton.Fern(n.M)))) { while (i + 1 < g.Count && g[i + 1].T <= n.T + 1e-6) i++; int f = Array.IndexOf(g[i].Taste, n.M, 1); if (f > 0) n.Finger = f; } } }
    public List<Griff_> Griffe(char hand) { List<Griff_> g; if (!griffe.TryGetValue(hand, out g)) griffe[hand] = g = Fingersatz.Suche(this, hand, griffAlle); return g; }
    public int Anschlag(Note n) {
        if (anschlag == null) anschlag = Noten.Where(x => x.Hand != 'x').GroupBy(x => x.Hand).ToDictionary(g => g.Key, g => { double m = g.Average(x => x.V), ziel = g.Key == 'r' ? 92 : 64; return new[] { m, ziel, Math.Min(1, Math.Min((118 - ziel) / Math.Max(1, g.Max(x => x.V) - m), (ziel - 30) / Math.Max(1, m - g.Min(x => x.V)))) }; });
        var a = anschlag[n.Hand]; return (int)Math.Round(a[1] + (n.V - a[0]) * a[2]); }
    // Das Pedal gilt für beide Hände, egal in welcher Spur es steht. Es hält jeden Ton, der losgelassen wird, solange es unten ist
    void Haltepedal(List<int[]> tritte, int teil) {
        var unten = new List<double[]>(); int an = -1; foreach (var x in tritte.OrderBy(x => x[0])) if (x[2] >= 64) { if (an < 0) an = x[0]; } else { if (an >= 0 && x[0] > an) unten.Add(new[] { Zeit(an / (double)teil), Zeit(x[0] / (double)teil) }); an = -1; }
        if (an >= 0) unten.Add(new[] { Zeit(an / (double)teil), Ende }); if (unten.Count == 0) return; foreach (var n in Noten) { double los = n.T + n.D * .97; var p = n.Hand == 'x' ? null : unten.FirstOrDefault(u => u[0] <= los && u[1] > los); if (p != null) n.Nach = p[1]; } }
    // Länge eines Schlags in Sekunden, von dieser Stelle an
    public double SchlagAb(double b) { double e = 4.0 / Takte[Math.Max(0, TaktBei(b))].Nenner; return Zeit(b + e) - Zeit(b); }
    public int TaktBei(double b) { int i = Takte.FindIndex(x => x.B + x.L > b + 1e-4); return i < 0 ? Takte.Count - 1 : i; }

    class Sp { public List<int[]> N = new List<int[]>(); } public List<List<Textstelle>> Worte = new List<List<Textstelle>>(); // Textereignisse je Spur
    public static Lied Lade(string datei) {
        var b = File.ReadAllBytes(datei); int p = 0;
        Func<int, long> be = k => { long v = 0; while (k-- > 0) v = v << 8 | b[p++]; return v; };
        if (b.Length < 14 || be(4) != 0x4D546864) throw new Exception(Spr.T("Das ist keine MIDI-Datei."));
        int kopf = (int)be(4); p += 4; int teil = (int)be(2); if ((teil & 0x8000) != 0 || teil == 0) throw new Exception(Spr.T("Diese Sorte MIDI-Datei kann ich nicht lesen.")); p = 8 + kopf;
        var tempi = new List<double[]> { new double[] { 0, .5, 0 } }; var spuren = new List<Sp>(); var arten = new SortedDictionary<int, int[]>(); var vz = new SortedDictionary<int, int>(); var klang = new Dictionary<int, int>(); var tritte = new List<int[]>(); int schluss = 0; bool eigen = false, anschlag = false; var worte = new List<List<Textstelle>>();
        try { while (p + 8 <= b.Length) {
            long typ = be(4); int ende = (int)Math.Min(b.Length, p + 4 + be(4));
            if (typ == 0x4D54726B) {
                var s = new Sp(); var wo = new List<Textstelle>(); var offen = new Dictionary<int, int[]>(); int tick = 0, st = 0;
                Func<int> vlq = () => { int n = 0, x, z = 0; do { x = b[p++]; n = n << 7 | x & 127; } while ((x & 128) != 0 && ++z < 4); return n; }; // höchstens vier Bytes, sonst ginge es in einer kaputten Datei rückwärts
                while (p < ende) {
                    tick += vlq(); if (tick < 0) throw new IndexOutOfRangeException(); if ((b[p] & 128) != 0) st = b[p++];
                    if (st == 0xFF) {
                        int art = b[p++], len = vlq();
                        if (art == 1 && len == 4 && b[p] == 79 && b[p + 1] == 78 && b[p + 2] == 78 && b[p + 3] == 79) eigen = true;
                        if ((art == 1 || art == 5) && len > 0 && len < 400 && p + len <= b.Length) wo.Add(new Textstelle { B = tick / (double)teil, Art = art, Roh = b.Skip(p).Take(len).ToArray() }); if (art == 0x51 && (b[p] | b[p + 1] | b[p + 2]) != 0) tempi.Add(new double[] { tick / (double)teil, (b[p] << 16 | b[p + 1] << 8 | b[p + 2]) / 1e6, 0 });
                        if (art == 7 && len == 7 && System.Text.Encoding.ASCII.GetString(b, p, 7) == "VORTRAG") anschlag = true;
                        if (art == 0x58 && b[p] > 0 && b[p + 1] < 6) arten[tick] = new[] { (int)b[p], 1 << b[p + 1] };
                        if (art == 0x59 && Math.Abs((int)(sbyte)b[p]) <= 7) vz[tick] = (sbyte)b[p];
                        p += len; if (art == 0x2F) break;
                    } else if (st >= 0xF0) { int len = vlq(); p += len; }
                    else {
                        int t = st >> 4, k = st & 15, x = b[p++], y = t == 12 || t == 13 ? 0 : b[p++]; if (t == 12) klang[k] = x; if (t == 11 && x == 64) tritte.Add(new[] { tick, k, y });
                        if (t == 9 || t == 8) {
                            int[] alt; if (offen.TryGetValue(k * 128 + x, out alt)) { alt[1] = tick; if (t == 8) alt[5] = y; offen.Remove(k * 128 + x); }
                            if (t == 9 && y > 0) { var n = new[] { tick, tick, x, k, y, 0 }; s.N.Add(n); offen[k * 128 + x] = n; }
                        }
                    }
                }
                foreach (var n in offen.Values) n[1] = tick; schluss = Math.Max(schluss, tick); if (s.N.Count > 0) spuren.Add(s); if (wo.Count > 0) worte.Add(wo);
            }
            p = ende;
        } } catch (IndexOutOfRangeException) { throw new Exception(Spr.T("Die Datei ist beschädigt.")); }
        if (spuren.Any(s => s.N.Any(n => n[1] / (double)teil > 50000))) throw new Exception(Spr.T("Die Datei ist beschädigt.")); // das wären Stunden, und jeder Takt davon käme in eine Liste
        // Stücke mit Begleitband („Erste Schritte“): Kanal 3 und 4 sind die Hände, alles andere ist die Begleitband
        var kan = new HashSet<int>(spuren.SelectMany(x => x.N).Select(n => n[3])); bool band = spuren.Count > 2 && kan.Count > 2 && (kan.Contains(2) || kan.Contains(3)) && kan.Contains(9);
        if (!band) foreach (var s in spuren) s.N.RemoveAll(n => n[3] == 9); spuren.RemoveAll(s => s.N.Count == 0);
        if (spuren.Count == 0) throw new Exception(Spr.T("In der Datei sind keine Noten."));
        var l = new Lied { Datei = datei, Titel = Path.GetFileNameWithoutExtension(datei), Noten = new List<Note>(), Worte = worte, Wortlaut = anschlag }; l.Tempo(tempi); l.auftakt = vz.Count == 0 && spuren.Count == 2;
        var mitte = spuren.Select(s => s.N.Average(n => n[2])).ToList(); int hoch = spuren.Count == 2 ? (mitte[0] >= mitte[1] ? 0 : 1) : -1; // zwei Spuren = zwei Hände
        for (int i = 0; i < spuren.Count; i++) foreach (var n in spuren[i].N) {
            char h = band ? n[3] == 3 ? 'r' : n[3] == 2 ? 'l' : 'x' : hoch >= 0 ? i == hoch ? 'r' : 'l' : spuren.Count > 2 && spuren.Count < 6 ? mitte[i] >= 60 ? 'r' : 'l' : n[2] >= 60 ? 'r' : 'l'; var x = new Note { B = n[0] / (double)teil, L = Math.Max(.05, (n[1] - n[0]) / (double)teil), M = n[2], Hand = h, V = n[4], Schrift = eigen && n[5] < 24 ? n[5] % 4 : 0, Finger = eigen && n[5] < 24 ? n[5] / 4 : 0 };
            if (h == 'x') { x.Band = n[3] == 9 ? 9 : n[3] >= 10 ? n[3] : kan.Contains(10) ? 29 : 10; int kl; if (n[3] != 9) l.Klaenge[x.Band] = klang.TryGetValue(n[3], out kl) ? kl : 0; else l.Klaenge[9] = 0; } l.Noten.Add(x); }
        if (l.Noten.All(n => n.Hand == 'x')) throw new Exception(Spr.T("In der Datei sind keine Noten zum Mitspielen."));
        double[] striche; if (taktstriche.TryGetValue(l.Titel, out striche)) foreach (double x in striche) { int ti = (int)Math.Round(x * teil); arten[ti] = arten.Any(y => y.Key <= ti) ? arten.Last(y => y.Key <= ti).Value : new[] { 4, 4 }; }
        l.Fertig(arten.ToDictionary(x => x.Key / (double)teil, x => x.Value), vz.Count == 0 ? null : vz.ToDictionary(x => x.Key / (double)teil, x => x.Value)); l.Haltepedal(tritte.Where(x => !band || x[1] == 2 || x[1] == 3).ToList(), teil); return l;
    }
    // Übungsstück aus dem Programm heraus
    public static Lied Baue(string titel, double bpm, int zaehler, int nenner, int vz, IEnumerable<Note> noten) {
        var l = new Lied { Titel = titel, Datei = "", Noten = noten.ToList() }; l.Tempo(new List<double[]> { new double[] { 0, 60 / bpm, 0 } }); l.Fertig(new Dictionary<double, int[]> { { 0, new[] { zaehler, nenner } } }, new Dictionary<double, int> { { 0, vz } }); return l; }

    void Tempo(List<double[]> t) { tempi = t.OrderBy(x => x[0]).ToList(); while (tempi.Count > 1 && tempi[1][0] <= 0) tempi.RemoveAt(0); /* der erste Eintrag gilt auch vor dem Lied, also beim Einzählen */ for (int i = 1; i < tempi.Count; i++) tempi[i][2] = tempi[i - 1][2] + (tempi[i][0] - tempi[i - 1][0]) * tempi[i - 1][1]; }
    void Fertig(Dictionary<double, int[]> arten, Dictionary<double, int> vz) {
        if (!arten.Keys.Any(x => x <= 0)) arten[0] = new[] { 4, 4 }; if (vz == null) vz = new Dictionary<double, int> { { 0, Tonart(Noten.Where(n => n.Hand != 'x').ToList()) } };
        double anfang = Noten.Min(n => n.B); erst = Roh(anfang); foreach (var n in Noten) { n.T = Zeit(n.B); n.D = Math.Max(.05, Zeit(n.B + n.L) - n.T); }
        Noten = Noten.OrderBy(n => n.T).ThenBy(n => n.M).ToList(); foreach (var g in Noten.Where(n => n.Hand != 'x').GroupBy(n => n.M)) { Note vorher = null; foreach (var n in g) { if (vorher != null && n.T > vorher.T + .03 && n.T - vorher.T - vorher.D < .12) vorher.Danach = n.T; vorher = n; } } Ende = Noten.Max(n => n.T + n.D); double ende = Noten.Max(n => n.B + n.L * .9), b = 0; var a = arten.OrderBy(x => x.Key).ToList(); var v = vz.OrderBy(x => x.Key).ToList();
        // Die einfachen Lieder beginnen oft mit einem Auftakt, ohne dass es in der Datei steht: Die linke Hand verrät, wo der erste ganze Takt anfängt
        double vor = 0; if (auftakt) { double tl = arten.OrderBy(x => x.Key).First().Value[0] * 4.0 / arten.OrderBy(x => x.Key).First().Value[1]; var li = Noten.Where(n => n.Hand == 'l').ToList(); if (li.Count > 5) { double p = li[0].B % tl; if (p > .01 && p < tl - .01 && li.Count(n => Math.Abs(n.B % tl - p) < .02) >= li.Count * .3) vor = p; } }
        while (b < ende - .01 || Takte.Count == 0) {
            var z = a.Last(x => x.Key <= b + .01).Value; double len = z[0] * 4.0 / z[1]; if (b == 0 && vor > 0) len = vor; foreach (var x in a) if (x.Key > b + .01 && x.Key < b + len - .01) { len = x.Key - b; break; } // Auftakt vor einem Taktwechsel
            Takte.Add(new TaktInfo { B = b, L = len, Zaehler = z[0], Nenner = z[1], Vz = v.Any(x => x.Key <= b + .01) ? v.Last(x => x.Key <= b + .01).Value : v[0].Value }); b += len; }
        int leer = Takte.TakeWhile(x => x.B + x.L <= anfang + .01).Count(); Takte.RemoveRange(0, leer); Takt = Math.Max(1, Takte[0].Zaehler); Schlag = tempi.Last(x => x[0] <= anfang)[1] * 4 / Takte[0].Nenner;
    }
    // Tonart schätzen: die Vorzeichen, bei denen am wenigsten Töne aus der Reihe fallen
    static int Tonart(List<Note> n) {
        var g = new double[12]; foreach (var x in n) g[x.M % 12] += Math.Min(2, x.L); int best = 0; double wert = -1; foreach (int v in new[] { 0, 1, -1, 2, -2, 3, -3, 4, -4, 5, -5, 6 }) { double s = 0; for (int q = -1; q <= 5; q++) s += g[(((q + v) * 7) % 12 + 12) % 12]; if (s > wert + 1e-6) { wert = s; best = v; } } return best; }
}
}
