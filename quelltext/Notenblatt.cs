// Notenblatt: setzt ein Lied als Klaviernoten (Bravura, Notenschrift nach SMuFL) und zeigt, wo man gerade ist
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
static class Gl { // Notenzeichen als Formen, 1 Einheit = 1 Abstand der Notenlinien
    static GlyphTypeface schrift; static readonly Dictionary<int, Geometry> formen = new Dictionary<int, Geometry>(); static readonly Dictionary<int, double> breiten = new Dictionary<int, double>();
    public static Geometry Form(int code) {
        Geometry g; if (formen.TryGetValue(code, out g)) return g; if (schrift == null) schrift = new GlyphTypeface(new Uri(Path.GetFullPath("daten/schrift/Bravura.otf")));
        ushort nr; if (!schrift.CharacterToGlyphMap.TryGetValue(code, out nr)) g = Geometry.Empty; else { g = schrift.GetGlyphOutline(nr, 4, 4).Clone(); breiten[code] = schrift.AdvanceWidths[nr] * 4; } g.Freeze(); return formen[code] = g; }
    public static double Breite(int code) { Form(code); double b; return breiten.TryGetValue(code, out b) ? b : 0; }
    public static void Male(DrawingContext d, int code, double x, double y, double sp, Brush b) { d.PushTransform(new MatrixTransform(sp, 0, 0, sp, x, y)); d.DrawGeometry(b, null, Form(code)); d.Pop(); }
    public static void Zahl(DrawingContext d, int n, double x, double y, double sp, Brush b, int basis = 0xE080) { var s = n.ToString(); double br = s.Sum(c => Breite(basis + c - 48)) * sp; x -= br / 2; foreach (var c in s) { Male(d, basis + c - 48, x, y, sp, b); x += Breite(basis + c - 48) * sp; } }
}

class Kopf { public Note N; public int Stufe, Vz, Form; public bool ZeigeVz, Versetzt, Weiter; public double Dx, VzX, PunktY; } // Stufe: C4 = 0; Weiter: Haltebogen zum nächsten; Dx, VzX: Kopf und Vorzeichen neben dem Platz des Symbols; PunktY: Punkt über oder unter der Kopfmitte
class Sym { public int A, D; public bool Pause, Triole, Ganztakt; public int Stimme; public char Hand; public List<Kopf> K = new List<Kopf>(); public bool Hoch; public double X, Ende; public int Gruppe = -1; public Sym Naechst; public double Dx, Hals, Punkt, Vor, Nach; public bool Zwei; } // Zwei: Die Hand hat hier zwei Stimmen
class TaktBild { public TaktInfo I; public List<Sym> S = new List<Sym>(); public SortedDictionary<int, double> X = new SortedDictionary<int, double>(); public double Breite, Links; }
class Zeile { public int Von, Bis; public double Kopf, Dehnung; public DrawingGroup Bild; public List<KeyValuePair<Point, Kopf>> Koepfe = new List<KeyValuePair<Point, Kopf>>(); }

partial class Notenblatt : FrameworkElement {
    const int Q = 48; // Unterteilung einer Viertelnote
    static readonly int[] werte = { 288, 192, 144, 96, 72, 48, 36, 24, 18, 12, 9, 6 }, triolen = { 64, 32, 16, 8, 4 };
    static readonly Brush tinte = F.B("#1B2733"), zart = F.B("#8B98A5"), fingerB = F.B("#566675"), linie = F.B("#77848F"), papier = F.B("#FBFAF6"), rechts = F.B("#0E8FA6"), links = F.B("#D07A1C"), gut = F.B("#2A9D57"), grau = F.B("#B4BDC5"), zeiger = F.B("#30FF7A59"), bereich = F.B("#16FFB000");
    Lied lied; List<TaktBild> takte = new List<TaktBild>(); List<Zeile> zeilen = new List<Zeile>(); Size stand; double sp, obenR, spalt, untenL; bool einzeln; int schlR, schlL; int standNamen = -1;
    public double B; public bool Namen, Zuhoeren; public char Hand = 'b'; public int LoopVon = -1, LoopBis = -1; public Action<int> TaktGeklickt; public HashSet<Note> Jetzt = new HashSet<Note>();
    // Vier Schichten über dem Papier: Schleife, Zeiger, Noten, gefärbte Köpfe. Beim Abspielen wandert nur der Zeiger, die Noten bleiben liegen
    readonly DrawingVisual[] schicht = { new DrawingVisual(), new DrawingVisual(), new DrawingVisual(), new DrawingVisual() }; string standNoten = "", standFarbe = "";
    protected override int VisualChildrenCount { get { return 4; } } protected override Visual GetVisualChild(int i) { return schicht[i]; }
    public Notenblatt() { ClipToBounds = true; Cursor = Cursors.Hand; foreach (var v in schicht) AddVisualChild(v); }
    int Ansicht { get { return (Namen ? 1 : 0) + (Zuhoeren ? 2 : 0) + Hand * 4; } }
    public void Frisch() { if (stand != RenderSize || Ansicht != standNamen || lied == null || takte.Count == 0) InvalidateVisual(); else Schichten(false); }
    public bool Treffer; static readonly Dictionary<char, Brush> tief = new Dictionary<char, Brush> { { 'P', F.B("#C98500") }, { 'G', F.B("#2E9E5B") }, { 'O', F.B("#2A8FA6") } }; // auf hellem Papier dunkler
    bool ohneFinger; public bool OhneFinger { get { return ohneFinger; } set { if (ohneFinger == value) return; ohneFinger = value; Setze(); stand = new Size(); InvalidateVisual(); } }
    public Lied Lied { get { return lied; } set { if (lied == value) return; lied = value; Setze(); stand = new Size(); InvalidateVisual(); } }
    public void Neu() { stand = new Size(); InvalidateVisual(); }

    // ---------- Aus Tönen werden Noten ----------
    static int Rund(double b) { double x = b * Q; int best = 0; double f = 1e9; foreach (int r in new[] { 12, 16, 8, 6 }) { int k = (int)Math.Round(x / r) * r; double d = Math.Abs(k - x) + (r == 12 ? 0 : r == 16 ? .6 : 1.2); if (d < f) { f = d; best = k; } } return best; }
    static readonly int[] stamm = { 0, 4, 1, 5, 2, 6, 3 }; // Quintenzirkel ab C -> Stammton
    static int Mod(int a, int b) { return ((a % b) + b) % b; }
    public static double Lage(int stufe, bool bass) { return (bass ? -2 - stufe : 10 - stufe) / 2.0; }
    public static void Schreibweise(int m, int vz, out int stufe, out int zeichen, bool leit = false) {
        for (int q = leit ? vz - 2 : vz - 3; q <= (leit ? vz + 9 : vz + 8); q++) if (Mod(q * 7, 12) == Mod(m, 12)) { int s = stamm[Mod(q, 7)]; zeichen = (int)Math.Floor((q + 1) / 7.0); int natur = new[] { 0, 2, 4, 5, 7, 9, 11 }[s]; stufe = (m - zeichen - natur) / 12 * 7 + s - 35; return; } stufe = 0; zeichen = 0; }
    void Setze() {
        takte.Clear(); zeilen.Clear(); if (lied == null) return; var hoer = lied.Noten.Where(n => n.Hand != 'x').ToList(); einzeln = !hoer.Any(n => n.Hand == 'l') || !hoer.Any(n => n.Hand == 'r');
        schlR = 0; var li = hoer.Where(n => n.Hand == 'l').ToList(); schlL = li.Count > 0 && li.Average(n => n.M) >= 61 ? 0 : 1; foreach (var i in lied.Takte) takte.Add(new TaktBild { I = i });
        foreach (char h in "rl") { if (einzeln && !hoer.Any(n => n.Hand == h)) continue; Stimmen(hoer.Where(n => n.Hand == h).ToList(), h); }
        finger = !OhneFinger && hoer.Any(n => n.Finger > 0); foreach (var t in takte) { Vorzeichen(t); Balken(t); Ordne(t); Breiten(t); } if (Gleich) GleichVerteilt();
        // Platzbedarf über, zwischen und unter den Systemen (in Linienabständen)
        double hr = 0, tr = 0, hl = 0, tl = 0, eng = 0; foreach (var t in takte) { double tief = 0, hoch = 0; var mitZiffer = new HashSet<int>(t.S.Where(s => s.Gruppe >= 0 && s.D < 48 && triolen.Contains(s.D)).Select(s => s.Gruppe)); foreach (var s in t.S) foreach (var k in s.K) { double ziffer = mitZiffer.Contains(s.Gruppe) || s.D < 48 && triolen.Contains(s.D) ? 1.8 : 0; foreach (double y in new[] { Hoehe(k.Stufe, s.Hand), s.Ganztakt || s.D >= 192 ? 2 : s.Hoch ? Math.Min(Hoehe(s.K.Last().Stufe, s.Hand) - 3.2, 2) - ziffer : Math.Max(Hoehe(s.K[0].Stufe, s.Hand) + 3.2, 2) + ziffer }) if (s.Hand == 'r') { hr = Math.Min(hr, y); tief = Math.Max(tief, y); } else { hoch = Math.Min(hoch, y); tl = Math.Max(tl, y); } } tr = Math.Max(tr, tief); hl = Math.Min(hl, hoch); eng = Math.Max(eng, tief - 4 - hoch); }
        if (einzeln) { bool r = hoer.Any(n => n.Hand == 'r'); obenR = Math.Max(3, 1.2 - (r ? hr : hl)); untenL = Math.Max(3, (r ? tr : tl) - 4 + 1.2); spalt = 0; } else { obenR = Math.Max(2.4, .8 - hr); spalt = Math.Max(4.6, eng + 1); untenL = Math.Max(schlL == 0 ? 1.8 : 1.4, tl - 4 + .8); /* der Violinschlüssel reicht tiefer als der Bassschlüssel */ } if (finger) { obenR += 1.3; untenL += 2; if (!einzeln) spalt += .6; } ZeichenPlatz();
    }
    bool finger;
    // Höhe einer Stufe unter der obersten Linie des eigenen Systems
    double Hoehe(int stufe, char h) { return ((h == 'r' ? schlR : schlL) == 0 ? 10 - stufe : -2 - stufe) / 2.0; }
    // Führt der Ton gleich einen Halbton nach oben oder ist er die Terz eines Durdreiklangs, heißt er Dis statt Es (in F-Dur und d-Moll Gis statt As)
    bool Leitton(Note n, int vz, List<IGrouping<int, Note>> gruppen) {
        if (Mod((vz - 3) * 7, 12) != Mod(n.M, 12)) return false; int i = gruppen.FindIndex(g => g.Key == Rund(n.B)); for (int k = i + 1; i >= 0 && k <= i + 2 && k < gruppen.Count; k++) if (gruppen[k].Any(x => x.M == n.M + 1)) return true; else if (gruppen[k].Any(x => x.M == n.M - 1)) return false;
        var da = new HashSet<int>(); foreach (var x in lied.Noten) if (x.Hand != 'x' && x.B < n.B + .05 && x.B + x.L > n.B + .05) da.Add(Mod(x.M, 12)); return da.Contains(Mod(n.M + 8, 12)) && da.Contains(Mod(n.M + 3, 12)); }
    void Stimmen(List<Note> noten, char h) {
        var gruppen = noten.GroupBy(n => Rund(n.B)).OrderBy(g => g.Key).ToList(); var eins = new List<int[]>(); var zwei = new List<int[]>(); var inhalt = new List<List<Note>>();
        for (int i = 0; i < gruppen.Count; i++) {
            int a = gruppen[i].Key, naechste = i + 1 < gruppen.Count ? gruppen[i + 1].Key : int.MaxValue; if (i == gruppen.Count - 1) { int letzter = Bei(a); if (letzter >= 0) { int taktEnde = Rund(takte[letzter].I.B + takte[letzter].I.L), fehlt = taktEnde - Rund(gruppen[i].Max(n => n.B + n.L)); if (fehlt >= 0) naechste = taktEnde; } } var kurz = new List<Note>(); var lang = new List<Note>();
            foreach (var n in gruppen[i].GroupBy(x => x.M).Select(x => x.OrderByDescending(y => y.L).First())) { int e = Rund(n.B + n.L); if (naechste != int.MaxValue && e > naechste + 7) lang.Add(n); else kurz.Add(n); }
            foreach (bool la in new[] { false, true }) { var l = la ? lang : kurz; if (l.Count == 0) continue; int e = l.Max(n => Rund(n.B + n.L)), d = Math.Max(6, e - a); if (!la && naechste != int.MaxValue) { int luecke = naechste - e; if (luecke > 0 && (luecke < 12 && luecke <= d || luecke < 23 && luecke <= d * .3)) d = naechste - a; if (luecke < 0) d = naechste - a; } inhalt.Add(l); (la ? zwei : eins).Add(new[] { a, Math.Max(4, d), inhalt.Count - 1 }); }
        }
        for (int i = 0; i + 1 < zwei.Count; i++) if (zwei[i][0] + zwei[i][1] > zwei[i + 1][0]) zwei[i][1] = zwei[i + 1][0] - zwei[i][0];
        foreach (var liste in new[] { eins, zwei }) { int st = liste == eins ? 1 : 2; Sym vor = null; foreach (var x in liste) { int a = x[0], rest = x[1]; vor = null; while (rest > 0) { // an Taktstrichen teilen und mit Haltebögen verbinden
            int ti = Bei(a); if (ti < 0) break; var t = takte[ti]; int ende = Rund((t.I.B + t.I.L)), stueck = Math.Min(rest, ende - a); if (stueck <= 0) break; int d = Wert(a - Rund(t.I.B), stueck, Achter(t.I)); if (d < 4) break; bool tri = triolen.Contains(d) || Mod(a, 12) != 0 && Mod(a, 16) == 0 && Mod(a, 48) != 0;
            var s = new Sym { A = a, D = d, Triole = tri, Stimme = st, Hand = h }; foreach (var n in inhalt[x[2]].OrderBy(n => n.M)) { int stufe, z = n.Schrift - 2, na = n.Schrift > 0 ? Array.IndexOf(new[] { 0, 2, 4, 5, 7, 9, 11 }, Mod(n.M - z, 12)) : -1; if (na >= 0) stufe = (n.M - z) / 12 * 7 + na - 35; else /* auch wenn die Schreibweise der Datei nicht zum Ton passt */ Schreibweise(n.M, t.I.Vz, out stufe, out z, Leitton(n, t.I.Vz, gruppen)); s.K.Add(new Kopf { N = n, Stufe = stufe, Vz = z }); } if (vor != null) { vor.Naechst = s; foreach (var k in vor.K) k.Weiter = true; } t.S.Add(s); vor = s; a += d; rest -= d; if (rest < 4) break; } } }
        foreach (var t in takte) Richtung(t, h); foreach (var t in takte) Pausen(t, h);
    }
    int Bei(int a) { int i = takte.FindIndex(t => Rund(t.I.B + t.I.L) > a); return i >= 0 && Rund(takte[i].I.B) > a ? -1 : i; }
    // Größter Notenwert, der hier hineinpasst; auf krummen Zählzeiten erst bis zum nächsten Schlag
    static bool Achter(TaktInfo i) { return i.Nenner >= 8 && i.Zaehler % 3 == 0; }
    static int Wert(int pos, int d, bool acht) { if (acht) { pos = Mod(pos, 72); if (pos == 0 && d >= 72) return d >= 288 ? 288 : d >= 144 ? 144 : 72; d = Math.Min(d, 72 - pos); } if (werte.Contains(d) || triolen.Contains(d) && Mod(pos, Q) + d <= Q) return d; int bis = Q - Mod(pos, Q); if (bis < Q && bis < d && (werte.Contains(bis) || triolen.Contains(bis))) return bis; foreach (int w in werte) if (w <= d) return w; return d >= 4 ? 4 : 0; }
    void Richtung(TaktBild t, char h) {
        var e = t.S.Where(s => s.Hand == h && s.Stimme == 1).ToList(); var z = t.S.Where(s => s.Hand == h && s.Stimme == 2).ToList(); if (z.Count > 0 && e.Count > 0) { ZweiStimmen(z, e); return; }
        foreach (var s in e.Concat(z)) { double o = Hoehe(s.K.Last().Stufe, h), u = Hoehe(s.K[0].Stufe, h); s.Hoch = o + u > 4.001; } }
    // Liegt die zweite Stimme über der ersten? Es zählt nur, was wirklich zusammen klingt
    static bool Oben(List<Sym> z, List<Sym> e) { Func<IEnumerable<Sym>, double> m = l => l.SelectMany(s => s.K).Average(k => k.Stufe); double d = 0; foreach (var s in z) { var da = e.Where(x => x.A < s.A + s.D && x.A + x.D > s.A).ToList(); if (da.Count > 0) d += m(new[] { s }) - m(da); } return d == 0 ? m(z) > m(e) : d > 0; }
    // Was zusammenhängend klingt, bekommt seine eigene Halsrichtung. So kreuzen sich die Stimmen auch dann nicht, wenn sie im Takt die Plätze tauschen
    static void ZweiStimmen(List<Sym> z, List<Sym> e) { bool immer = Oben(z, e); var alle = z.Concat(e).OrderBy(s => s.A).ToList(); for (int i = 0; i < alle.Count; ) { int bis = 0; var l = new List<Sym>(); for (; i < alle.Count && (l.Count == 0 || alle[i].A < bis); i++) { l.Add(alle[i]); bis = Math.Max(bis, alle[i].A + alle[i].D); } var lz = l.Where(s => s.Stimme == 2).ToList(); var le = l.Where(s => s.Stimme == 1).ToList(); bool zh = lz.Count > 0 && le.Count > 0 ? Oben(lz, le) : immer; foreach (var s in l) { s.Zwei = true; s.Hoch = s.Stimme == 2 ? zh : !zh; } } }
    // Wo die andere Stimme klingt, braucht die Hand keine Pause
    static void Luecken(List<Sym> zwei, int v, int b, Action<int, int> fuelle) { foreach (var s in zwei.Where(x => x.A < b && x.A + x.D > v).OrderBy(x => x.A)) { fuelle(v, s.A); v = Math.Max(v, s.A + s.D); } fuelle(v, b); }
    void Pausen(TaktBild t, char h) {
        int a = Rund(t.I.B), ende = Rund(t.I.B + t.I.L); var l = t.S.Where(s => s.Hand == h && s.Stimme == 1).OrderBy(s => s.A).ToList(); var zwei = t.S.Where(s => s.Hand == h && s.Stimme == 2).ToList(); if (l.Count == 0 && zwei.Count == 0 && ende - a >= Q * 4 * t.I.Zaehler / t.I.Nenner - 1) { t.S.Add(new Sym { A = a, D = ende - a, Pause = true, Ganztakt = true, Hand = h, Stimme = 1 }); return; }
        Action<int, int> fuelle = (v, b) => { while (b - v >= 6) { int pos = v - a, d = b - v, w; bool acht = Achter(t.I); if (acht) { pos = Mod(pos, 72); d = Math.Min(d, 72 - pos); if (d < 6) { v += d; continue; } } int bis = Q - Mod(pos, Q); if (acht && d == 72) w = 72; else if (bis < Q && bis <= d && (werte.Contains(bis) || triolen.Contains(bis))) w = bis; else w = new[] { 192, 96, 48, 32, 24, 16, 12, 8, 6 }.First(x => x <= d && (x <= Q || Mod(pos, x) == 0) && (!triolen.Contains(x) || d % 6 != 0)); t.S.Add(new Sym { A = v, D = w, Pause = true, Hand = h, Stimme = 1, Triole = triolen.Contains(w) }); v += w; } };
        int p = a; foreach (var s in l) { Luecken(zwei, p, s.A, fuelle); p = Math.Max(p, s.A + s.D); } Luecken(zwei, p, ende, fuelle);
    }
    static int VzVon(int stufe, int vz) { int s = Mod(stufe, 7); int[] kreuz = { 3, 0, 4, 1, 5, 2, 6 }; for (int i = 0; i < Math.Abs(vz); i++) if (kreuz[vz > 0 ? i : 6 - i] == s) return Math.Sign(vz); return 0; }
    static void Vorzeichen(TaktBild t) {
        var stand = new Dictionary<int, int>(); var gehalten = new HashSet<Kopf>(); foreach (var s in t.S.Where(x => !x.Pause).OrderBy(x => x.A)) foreach (var k in s.K) { int g; if (!stand.TryGetValue(k.Stufe * 2 + (s.Hand == 'l' ? 1 : 0), out g)) g = VzVon(k.Stufe, t.I.Vz); bool folge = k.N.B * Q < s.A - 3; k.ZeigeVz = g != k.Vz && !folge; if (!folge) stand[k.Stufe * 2 + (s.Hand == 'l' ? 1 : 0)] = k.Vz; }
        foreach (var s in t.S) for (int i = 1; i < s.K.Count; i++) if (s.K[i].Stufe - s.K[i - 1].Stufe <= 1 && !s.K[i - 1].Versetzt) s.K[i].Versetzt = true;
    }
    int gruppen;
    void Balken(TaktBild t) {
        int a = Rund(t.I.B); foreach (var g in t.S.Where(s => !s.Pause || s.D < Q).GroupBy(s => s.Hand + "" + s.Stimme)) {
            bool achtel = t.I.Nenner >= 8 && t.I.Zaehler % 3 == 0, fein = g.Any(s => s.D < 24 || s.Triole); int einheit = achtel ? 72 : fein || t.I.Zaehler * 4 / t.I.Nenner != 4 ? 48 : 96; List<Sym> l = null; int feld = -1;
            foreach (var s in g.OrderBy(s => s.A)) { int f = (s.A - a) / einheit; if (s.Pause || s.D >= Q || s.D == 32) { l = null; continue; } if (l == null || f != feld || s.Zwei && l[0].Hoch != s.Hoch) { l = new List<Sym>(); feld = f; gruppen++; } s.Gruppe = gruppen; l.Add(s); if (l.Count == 1) continue; if (g.Key[1] == '1' && !t.S.Any(x => x.Hand == s.Hand && x.Stimme == 2)) { double weit = l.SelectMany(x => x.K).Select(k => Hoehe(k.Stufe, s.Hand) - 2).OrderByDescending(x => Math.Abs(x)).First(); foreach (var x in l) x.Hoch = weit > 0; } } } }
    // Bei Rhythmusübungen steht jede Note genau da, wo ihr Schlag ist: Der Zeiger läuft gleichmäßig, und man sieht, wie lang etwas dauert
    public bool Gleich; double jeTeil;
    void GleichVerteilt() {
        jeTeil = 0; Func<TaktBild, List<int>> orte = t => t.S.Where(s => !s.Ganztakt).Select(s => s.A).Distinct().OrderBy(v => v).ToList(); foreach (var t in takte) { var o = orte(t); o.Add(Rund(t.I.B + t.I.L)); for (int i = 0; i + 1 < o.Count; i++) { int d = o[i + 1] - o[i]; jeTeil = Math.Max(jeTeil, Math.Max(i + 2 == o.Count ? 2.9 /* hinter der letzten Note steht noch der Taktstrich */ : 1.75, 2.2 + 1.15 * Math.Log(Math.Max(d, 6) / 12.0, 2)) / d); } } if (jeTeil == 0) jeTeil = 8.0 / 192;
        foreach (var t in takte) { int a = Rund(t.I.B); t.X.Clear(); t.X[a] = 1.3; foreach (int o in orte(t)) t.X[o] = 1.3 + (o - a) * jeTeil; t.Breite = Rund(t.I.L) * jeTeil; } }
    static void Breiten(TaktBild t) {
        var orte = t.S.Where(s => !s.Ganztakt).Select(s => s.A).Distinct().OrderBy(v => v).ToList(); int ende = Rund(t.I.B + t.I.L); double x = 1.3; if (orte.Count == 0) { t.X[Rund(t.I.B)] = x; t.Breite = 8; return; }
        for (int i = 0; i < orte.Count; i++) { bool vz = t.S.Any(s => s.A == orte[i] && s.K.Any(k => k.ZeigeVz)); if (vz) x += 1.1 + t.S.Where(s => s.A == orte[i]).Max(s => s.Vor); t.X[orte[i]] = x; int d = (i + 1 < orte.Count ? orte[i + 1] : ende) - orte[i]; x += Math.Max(1.75, 2.2 + 1.15 * Math.Log(Math.Max(d, 6) / 12.0, 2)); x += t.S.Where(s => s.A == orte[i]).Max(s => s.Nach); } t.Breite = x + .4; }

    // ---------- Was in einer Hand zugleich erklingt, weicht sich aus ----------
    static double KopfBreit(Sym s) { return Gl.Breite(s.D >= 192 ? 0xE0A2 : s.D >= 96 || s.D == 64 ? 0xE0A3 : 0xE0A4); }
    static int VzForm(int vz) { return vz == 0 ? 0xE261 : vz == 1 ? 0xE262 : vz == -1 ? 0xE260 : vz > 1 ? 0xE263 : 0xE264; }
    static void Ordne(TaktBild t) {
        foreach (var g in t.S.Where(s => !s.Pause).GroupBy(s => s.A * 2 + (s.Hand == 'l' ? 1 : 0))) {
            var l = g.ToList(); foreach (var s in l) Sekunden(s); Punkte(l); if (l.Count == 2 && l[0].Hoch != l[1].Hoch) Weiche(l[0].Hoch ? l[0] : l[1], l[0].Hoch ? l[1] : l[0]);
            double weit = l.Max(s => s.K.Max(k => k.Dx)), rand = l.Max(s => s.K.Max(k => k.Dx) + KopfBreit(s)); bool versetzt = l.Any(s => s.Dx > 0); foreach (var s in l) { s.Punkt = (versetzt ? rand : s.K.Max(k => k.Dx) + KopfBreit(s)) + .35; s.Nach = Math.Max(0, weit - .28); s.Vor = Math.Max(0, Davor(l) - 1.25); }
        } }
    // Sekunden im Akkord stehen links und rechts vom Hals
    static void Sekunden(Sym s) { double br = KopfBreit(s) - .1; bool eng = !s.Hoch && s.D < 192 && s.K.Any(k => k.Versetzt); for (int i = s.K.Count - 1; i >= 0; i--) { bool vorn = eng && i + 1 < s.K.Count && s.K[i + 1].Stufe - s.K[i].Stufe <= 1 && s.K[i + 1].Dx > 0; s.K[i].Dx = eng ? vorn ? 0 : br : s.K[i].Versetzt ? br : 0; } s.Dx = 0; s.Hals = s.Hoch ? br + .04 : eng ? br + .06 : .06; }
    // Zwei Stimmen: Die untere rückt nach rechts, bis sich weder Köpfe noch Hälse überdecken. Bei einer Sekunde liegen die Hälse dann auf einer Linie
    static void Weiche(Sym o, Sym u) { double b = KopfBreit(o); var lagen = o.K[0].Stufe > u.K.Last().Stufe ? new[] { 0, b - .12, b + .12, 2 * b } : new[] { 0, b + .12, 2 * b }; double dx = lagen[lagen.Length - 1]; foreach (double x in lagen) if (!Stoss(o, u, x)) { dx = x; break; } u.Dx = dx; foreach (var k in u.K) k.Dx += dx; }
    static bool Stoss(Sym o, Sym u, double dx) {
        double bo = KopfBreit(o), bu = KopfBreit(u), ho = o.Hals, hu = u.Hals + dx; foreach (var a in o.K) foreach (var c in u.K) if (Math.Abs(a.Stufe - c.Stufe) <= 1 && c.Dx + dx < a.Dx + bo - .15 && a.Dx < c.Dx + dx + bu - .15) return true;
        return o.D < 192 && u.K.Any(c => c.Stufe > o.K[0].Stufe && c.Dx + dx < ho + .05 && c.Dx + dx + bu > ho - .05) || u.D < 192 && o.K.Any(a => a.Stufe < u.K.Last().Stufe && a.Dx < hu + .05 && a.Dx + bo > hu - .05); }
    // Vorzeichen beider Stimmen von oben nach unten: so nah wie möglich, aber nie aufeinander. Ergibt den Platz, den sie links brauchen
    static double Davor(List<Sym> l) { var da = new List<double[]>(); foreach (var k in l.SelectMany(s => s.K).Where(k => k.ZeigeVz).OrderByDescending(k => k.Stufe)) { double y = -k.Stufe / 2.0, b = Gl.Breite(VzForm(k.Vz)), ob = y - (k.Vz > 1 ? .5 : k.Vz < 0 ? 1.75 : 1.4), un = y + (k.Vz > 1 ? .5 : k.Vz < 0 ? .7 : 1.4), r = -.25; for (int i = 0; i < da.Count; i++) if (da[i][0] < un && da[i][1] > ob && da[i][2] < r && da[i][3] > r - b) { r = da[i][2] - .1; i = -1; } k.VzX = r - b; da.Add(new[] { ob, un, r - b, r }); } return da.Count == 0 ? 0 : -da.Min(x => x[2]); }
    // Linien liegen auf geraden Stufen (E4 = 2, G2 = -10): Dort rückt der Punkt in den Zwischenraum, nach unten, wenn oben schon einer steht
    static bool Punktiert(Sym s) { return s.D == 288 || s.D == 144 || s.D == 72 || s.D == 36 || s.D == 18 || s.D == 9; }
    static void Punkte(List<Sym> l) { var k = l.Where(Punktiert).SelectMany(s => s.K).ToList(); var da = new HashSet<int>(k.Select(v => v.Stufe).Where(v => Mod(v, 2) != 0)); foreach (var g in k.Where(v => Mod(v.Stufe, 2) == 0).GroupBy(v => v.Stufe).OrderByDescending(g => g.Key)) { bool ab = da.Contains(g.Key + 1) && !da.Contains(g.Key - 1); da.Add(g.Key + (ab ? -1 : 1)); foreach (var v in g) v.PunktY = ab ? .5 : -.5; } }
    // Hilfslinien nur so breit wie die Köpfe, die auf oder hinter ihnen liegen
    void Hilfslinien(DrawingContext d, Pen p, Sym s, double y) { double br = KopfBreit(s); foreach (int r in new[] { -1, 1 }) for (int q = r < 0 ? -1 : 5; ; q += r) { var l = s.K.Where(k => (Hoehe(k.Stufe, s.Hand) - q) * r > -.01).ToList(); if (l.Count == 0) break; d.DrawLine(p, new Point((s.X + l.Min(k => k.Dx) - .4) * sp, y + q * sp), new Point((s.X + l.Max(k => k.Dx) + br + .4) * sp, y + q * sp)); } }

    // ---------- Umbruch und Zeichnen ----------
    bool NeueArt(int i) { return i == 0 || takte[i].I.Zaehler != takte[i - 1].I.Zaehler || takte[i].I.Nenner != takte[i - 1].I.Nenner; } int VzVor(int i) { return i == 0 ? 0 : takte[i - 1].I.Vz; }
    double KopfBreite(int n) { var i = takte[n].I; return 3.4 + Math.Abs(i.Vz == 0 ? VzVor(n) : i.Vz) * 1.0 + (NeueArt(n) ? i.Zaehler > 9 ? 3.9 : 2.6 : .3); }
    // Was in eine einzige Zeile passt, bekommt den ganzen Platz und damit die größten Noten
    double GanzeBreite() { double b = KopfBreite(0) + (einzeln ? 0 : .6); for (int i = 0; i < takte.Count; i++) b += takte[i].Breite + (i == 0 ? 0 : Wechsel(i)); return b; } bool PasstInEine(double platz) { return GanzeBreite() <= platz; }
    void Umbrich(double w, double h) {
        zeilen.Clear(); double hoch = Hoch; int n = h / hoch >= 15.5 && !PasstInEine((w - 28) / Math.Min(einzeln ? 17 : 15, h / hoch)) ? 2 : 1; sp = Math.Min(einzeln ? 17 : n == 2 ? 11 : 15, h / (hoch * n)); bool eine = n == 2 && PasstInEine((w - 28) / sp); if (eine) /* so klein passt alles in eine Zeile, die andere bliebe leer: dann lieber eine, so groß es geht */ sp = Math.Max(sp, Math.Min(einzeln ? 17 : 15, (w - 28) / (GanzeBreite() * .87))); Teile((w - 28) / sp, eine); }
    void Teile(double platz, bool eine) {
        for (int i = 0; i < takte.Count; ) { var z = new Zeile { Von = i, Kopf = KopfBreite(i) + (einzeln ? 0 : .6) }; double b = z.Kopf; while (i < takte.Count && (eine || i == z.Von || (b + takte[i].Breite + Wechsel(i)) * (Gleich ? .85 : 1) <= platz)) { b += takte[i].Breite + Wechsel(i, z.Von); i++; } z.Bis = i; zeilen.Add(z); }
        foreach (var z in zeilen) { double fest = z.Kopf, frei = 0; for (int i = z.Von; i < z.Bis; i++) { fest += Wechsel(i, z.Von); frei += takte[i].Breite; } double f = (platz - fest) / frei; if (z == zeilen.Last()) f = Math.Min(f, 1.5); z.Dehnung = Math.Max(.45, Math.Min(f, 2.6)); }
        foreach (var z in zeilen) { double f = Gleich ? zeilen.Min(y => y.Dehnung) /* in jeder Zeile gleich schnell */ : z.Dehnung, x = z.Kopf; for (int i = z.Von; i < z.Bis; i++) { x += Wechsel(i, z.Von); takte[i].Links = x; strecke[i] = f; x += takte[i].Breite * f; } }
    }
    readonly Dictionary<int, double> strecke = new Dictionary<int, double>();
    double Wechsel(int i, int von = -1) { if (i == 0 || i == von) return 0; var a = takte[i - 1].I; var b = takte[i].I; return (a.Vz != b.Vz ? Math.Abs(b.Vz == 0 ? a.Vz : b.Vz) + .8 : 0) + (a.Zaehler != b.Zaehler || a.Nenner != b.Nenner ? 2.4 : 0); }
    double XBei(double b, Zeile z) {
        double q = b * Q; int i = z.Von; while (i + 1 < z.Bis && Rund(takte[i].I.B + takte[i].I.L) <= q + .5) i++; var t = takte[i]; double f = strecke[i]; if (Gleich) return t.Links + f * (1.3 + (q - Rund(t.I.B)) * jeTeil); double drueben = i + 1 < z.Bis ? (takte[i + 1].Links + strecke[i + 1] * takte[i + 1].X.First().Value - t.Links) / f : t.Breite; /* über den Taktstrich gleitet der Zeiger zur nächsten Note, statt zu springen */ KeyValuePair<int, double> vor = new KeyValuePair<int, double>(Rund(t.I.B), t.X.First().Value), nach = new KeyValuePair<int, double>(Rund(t.I.B + t.I.L), drueben); foreach (var x in t.X) { if (x.Key <= q + .5) vor = x; else { nach = x; break; } }
        double an = nach.Key <= vor.Key ? 0 : Math.Max(0, Math.Min(1, (q - vor.Key) / (nach.Key - vor.Key))); return t.Links + f * (vor.Value + an * (nach.Value - vor.Value)); }
    // Höhe eines Systems in Linienabständen, ohne Notennamen mit etwas Luft für Taktzahl und Fingersatz
    double Hoch { get { return obenR + 4 + (einzeln ? 0 : spalt + 4) + untenL + (Namen ? einzeln ? 1.9 : 3.8 : .5); } }
    double YR(int zeile) { return zeile * ZH + (obenR + (Namen ? 1.9 : .5)) * sp; } double YL(int zeile) { return einzeln ? YR(zeile) : YR(zeile) + (4 + spalt) * sp; }
    public double Mindest { get { return lied == null ? 0 : Hoch * 4.2; } } // darunter werden die Noten sehr klein
    double ZH { get { return Hoch * sp; } }
    internal double ZeigerX(double b, out int zeile) { zeile = ZeileBei(b); return XBei(b, zeilen[zeile]) * sp; } internal double Linie { get { return sp; } } // für den Selbsttest
    int ZeileBei(double b) { int t = lied.TaktBei(b); int z = zeilen.FindIndex(x => t < x.Bis); return z < 0 ? zeilen.Count - 1 : z; }
    int Sichtbar { get { return Math.Max(1, (int)(ActualHeight / ZH + .02)); } }
    double Rand { get { return Math.Max(0, (ActualHeight - Math.Min(Sichtbar, zeilen.Count) * ZH) / 2); } }

    void Bild(Zeile z) {
        z.Koepfe.Clear(); var g = new DrawingGroup(); using (var d = g.Open()) {
            double rechtsX = takte[z.Bis - 1].Links + takte[z.Bis - 1].Breite * strecke[z.Bis - 1], lw = Math.Max(1, sp * .11); var pen = new Pen(linie, lw); var strich = new Pen(tinte, Math.Max(1, sp * .13)); double[] y0 = einzeln ? new[] { YR(0) } : new[] { YR(0), YL(0) }; Func<double, double> px = x => x * sp; double li = einzeln ? 0 : .6;
            foreach (var y in y0) for (int i = 0; i < 5; i++) d.DrawLine(pen, new Point(px(li), y + i * sp), new Point(px(rechtsX), y + i * sp)); double yu = y0.Last() + 4 * sp;
            d.DrawLine(strich, new Point(px(li), y0[0]), new Point(px(li), yu)); if (!einzeln) { d.PushTransform(new MatrixTransform(sp * 2.2, 0, 0, (yu - y0[0]) / 4, px(li) - sp * .95, yu)); d.DrawGeometry(tinte, null, Gl.Form(0xE000)); d.Pop(); }
            bool nurL = einzeln && takte.Any(t => t.S.Any(s => s.Hand == 'l')); var haende = einzeln ? new[] { nurL ? 'l' : 'r' } : new[] { 'r', 'l' };
            for (int i = 0; i < haende.Length; i++) { int sc = haende[i] == 'r' ? schlR : schlL; Gl.Male(d, sc == 0 ? 0xE050 : 0xE062, px(li + .5), y0[i] + (sc == 0 ? 3 : 1) * sp, sp, tinte); Tonart(d, takte[z.Von].I.Vz, VzVor(z.Von), li + 3.5, y0[i], sc); if (NeueArt(z.Von)) Taktart(d, takte[z.Von].I, z.Kopf - (takte[z.Von].I.Zaehler > 9 ? 1.9 : 1.3), y0[i]); }
            for (int i = z.Von; i < z.Bis; i++) { var t = takte[i]; double x = t.Links, f = strecke[i], we = Wechsel(i, z.Von); if (we > 0) { bool art = takte[i - 1].I.Zaehler != t.I.Zaehler || takte[i - 1].I.Nenner != t.I.Nenner; for (int k = 0; k < haende.Length; k++) { if (takte[i - 1].I.Vz != t.I.Vz) Tonart(d, t.I.Vz, takte[i - 1].I.Vz, x - we + .5, y0[k], haende[k] == 'r' ? schlR : schlL); if (art) Taktart(d, t.I, x - 1.1, y0[k]); } }
                double ex = px(x + t.Breite * f); if (i == takte.Count - 1) { d.DrawRectangle(tinte, null, new Rect(ex - sp * .5, y0[0], sp * .5, yu - y0[0])); d.DrawLine(strich, new Point(ex - sp * .95, y0[0]), new Point(ex - sp * .95, yu)); } else d.DrawLine(strich, new Point(ex, y0[0]), new Point(ex, yu)); if (i == z.Von) F.Schreibe(d, (i + 1).ToString(), px(li + .3), Math.Max(4.2, y0[0] - Math.Max(sp * 2.3, sp * 1.6 + 4.5)), Math.Max(9, sp * 1.05), zart, false); else if (i % 4 == 0) Taktzahl(d, t, haende[0], i + 1, px(x - we), y0[0]);
                foreach (var s in t.S) { s.X = s.Ganztakt ? x + t.Breite * f / 2 - .9 : x + f * t.X[s.A]; } foreach (var s in t.S.Where(s => s.Pause)) MalePause(d, s, s.Hand == haende[0] ? y0[0] : y0[1]); foreach (var gr in t.S.Where(s => !s.Pause).GroupBy(s => s.Gruppe < 0 ? "e" + s.GetHashCode() : "g" + s.Gruppe)) MaleGruppe(d, gr.OrderBy(s => s.A).ToList(), gr.First().Hand == haende[0] ? y0[0] : y0[1], z);
                foreach (var gr in t.S.Where(s => s.D < 64 && triolen.Contains(s.D)).GroupBy(s => s.Hand + "" + s.Stimme + (s.A - Rund(t.I.B)) / Q)) Ziffer(d, gr.OrderBy(s => s.A).ToList(), gr.First().Hand == haende[0] ? y0[0] : y0[1]);
            }
            if (Namen) foreach (var h in haende) MaleNamen(d, z, h, h == haende.Last() && haende.Length == 2 ? Math.Min(ZH - 4.2, yu + (untenL + .9) * sp) : Math.Max(4.2, y0[0] - (obenR + .75) * sp));
            foreach (var t in Enumerable.Range(z.Von, z.Bis - z.Von).Select(i => takte[i])) foreach (var s in t.S.Where(s => s.Naechst != null || s.K.Any(k => k.N.B * Q < s.A - 3))) Bogen(d, s, z, s.Hand == haende[0] ? y0[0] : y0[1], rechtsX); MaleZeichen(d, z, y0, rechtsX);
        } g.Freeze(); z.Bild = g;
    }
    // ---------- Notennamen ----------
    class Schild { public string[] T; public double X, Gr, W; public bool Weg; } static readonly Typeface namenSchrift = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    // Zwischen zwei Griffen ist immer mehr Luft als zwischen den Namen in einem Griff
    static double Abstand(Schild a, Schild b) { return a.T.Length + b.T.Length > 2 ? 7 : 3; }
    // Wo es eng wird, werden Akkorde erst kleiner, dann fällt weg, was sich nur wiederholt, dann bleibt der äußere Ton. Übereinander liegt nie etwas
    void MaleNamen(DrawingContext d, Zeile z, char h, double y) {
        var b = h == 'r' ? rechts : links; Action<Schild> miss = s => s.W = F.Zug(string.Join("  ", s.T), namenSchrift, s.Gr, b).Breite; var l = new List<Schild>(); for (int i = z.Von; i < z.Bis; i++) foreach (var g in takte[i].S.Where(s => s.Hand == h && !s.Pause).GroupBy(s => s.A).OrderBy(g => g.Key)) { var alle = g.SelectMany(s => s.K).Where(k => k.N.B * Q > g.Key - 3).OrderBy(k => k.Stufe).Select(k => Notenname(k.Stufe, k.Vz)).Distinct().ToList(); if (alle.Count == 0) continue; var n = new Schild { T = alle.Skip(Math.Max(0, alle.Count - 3)).ToArray(), X = (g.First().X + .6) * sp, Gr = Math.Max(8.5, Math.Min(15, sp * (alle.Count > 1 ? 1.05 : 1.5))) }; miss(n); l.Add(n); }
        for (int stufe = 1; stufe <= 4; stufe++) { Schild vor = null; foreach (var n in l.Where(n => !n.Weg)) { if (vor != null && n.X - n.W / 2 < vor.X + vor.W / 2 + Abstand(vor, n)) { if (stufe == 2) { if (n.T.SequenceEqual(vor.T)) { n.Weg = true; continue; } } else if (stufe == 4) { n.Weg = true; continue; } else { double passt = Math.Max(.5, (n.X - vor.X - Abstand(vor, n) - 1) / ((n.W + vor.W) / 2)); foreach (var s in new[] { vor, n }) { if (stufe == 3 && s.T.Length > 1) s.T = new[] { h == 'r' ? s.T.Last() : s.T[0] }; s.Gr = Math.Min(s.Gr, Math.Max(8.5, s.Gr * passt)); miss(s); } } } vor = n; } }
        foreach (var n in l) if (!n.Weg) F.Schreibe(d, string.Join("  ", n.T), n.X, y, n.Gr, b);
    }
    // Notenname nach der Schreibweise im Notenblatt: Es statt Dis, B statt Ais, auf Englisch E♭ und B♭
    public static string NameIn(int m, int vz) { int s, z; Schreibweise(m, vz, out s, out z); return Notenname(s, z); }
    public static string Tonname(int m, int vz) { int s, z; Schreibweise(m, vz > 0 ? 5 : vz < 0 ? -5 : 0, out s, out z); return Notenname(s, z); }
    static string Notenname(int stufe, int vz) { if (Spr.En) return "CDEFGAB".Substring(Mod(stufe, 7), 1) + new string(vz > 0 ? '♯' : '♭', Math.Abs(vz)); string s = "CDEFGAH".Substring(Mod(stufe, 7), 1); if (vz == 0) return s; if (vz > 0) return s + (vz == 1 ? "is" : "isis"); return s == "H" ? vz == -1 ? "B" : "Heses" : s == "E" || s == "A" ? vz == -1 ? s + "s" : s + "ses" : s + (vz == -1 ? "es" : "eses"); }
    static readonly int[] kreuzStufen = { 10, 7, 11, 8, 5, 9, 6 }, bStufen = { 6, 9, 5, 8, 4, 7, 3 };
    void Tonart(DrawingContext d, int vz, int vorher, double x, double y, int schl) { int n = vz == 0 ? vorher : vz; for (int i = 0; i < Math.Abs(n); i++) { int s = n > 0 ? kreuzStufen[i] : bStufen[i]; Gl.Male(d, vz == 0 ? 0xE261 : n > 0 ? 0xE262 : 0xE260, (x + i) * sp, y + ((10 - s) / 2.0 + (schl == 0 ? 0 : 1)) * sp, sp, tinte); } }
    void Taktart(DrawingContext d, TaktInfo i, double x, double y) { Gl.Zahl(d, i.Zaehler, x * sp, y + sp, sp, tinte); Gl.Zahl(d, i.Nenner, x * sp, y + 3 * sp, sp, tinte); }
    Brush Farbe(Sym s) { return Hand != 'b' && s.Hand != Hand && !Zuhoeren ? grau : tinte; }
    // Die Taktzahl steht über dem Taktstrich, über Haltebogen und Vorzeichen rückt sie hinaus, bei kleinen Noten bleibt sie links der ersten Note
    void Taktzahl(DrawingContext d, TaktBild t, char h, int nr, double x, double y) { double gr = Math.Max(9, sp * 1.05), hoch = nr > 1 && t.I.Vz != takte[nr - 2].I.Vz ? 2.4 : 1.2; foreach (var s in t.S.Where(s => !s.Pause && s.Hand == h && s.A == Rund(t.I.B))) foreach (var k in s.K) hoch = Math.Max(hoch, (k.N.B * Q < s.A - 3 ? 2.1 : k.ZeigeVz ? 2.4 : 0) - Hoehe(k.Stufe, h)); var z = F.Zug(nr.ToString(), namenSchrift, gr, zart); F.Schreibe(d, nr.ToString(), x - Math.Max(0, z.Breite / 2 - .7 * sp), Math.Max(4.2, y - sp * hoch), gr, zart); }
    // Was außerhalb ihrer Tasten liegt, spielt das Programm. Beim Anhören spielt es ohnehin alles
    bool Fern(Kopf k) { return !Zuhoeren && Ton.Fern(k.N.M); } bool Fern(Sym s) { return s.K.Count > 0 && s.K.All(Fern); }
    void MalePause(DrawingContext d, Sym s, double y) {
        int c = s.Ganztakt || s.D >= 192 ? 0xE4E3 : s.D >= 96 || s.D == 64 ? 0xE4E4 : s.D >= 32 ? 0xE4E5 : s.D >= 16 ? 0xE4E6 : s.D >= 8 ? 0xE4E7 : 0xE4E8; Gl.Male(d, c, s.X * sp, y + (c == 0xE4E3 ? 1 : 2) * sp, sp, Farbe(s)); if (s.D == 144 || s.D == 72 || s.D == 36 || s.D == 18) if (!s.Ganztakt) Gl.Male(d, 0xE1E7, (s.X + Gl.Breite(c) + .3) * sp, y + 1.5 * sp, sp, Farbe(s)); }
    static int Fahnen(int d) { return d >= Q || d == 32 ? 0 : d >= 24 || d == 16 ? 1 : d >= 12 || d == 8 ? 2 : 3; }
    void MaleGruppe(DrawingContext d, List<Sym> l, double y, Zeile z) {
        var b = l.All(Fern) ? grau : Farbe(l[0]); bool hoch = l[0].Hoch; var hals = new Pen(b, Math.Max(1, sp * .12)); var hilf = new Pen(b == grau ? grau : tinte, Math.Max(1, sp * .15)); double ende = 0; bool balken = l.Count > 1; Func<Sym, double> hx = s => (s.X + s.Dx + s.Hals) * sp;
        if (balken) { double weit = hoch ? l.Min(s => Hoehe(s.K.Last().Stufe, s.Hand)) : l.Max(s => Hoehe(s.K[0].Stufe, s.Hand)); int f = l.Max(s => Fahnen(s.D)); ende = weit + (hoch ? -1 : 1) * (2.9 + .5 * Math.Max(0, f - 1)); ende = hoch ? Math.Min(ende, 2) : Math.Max(ende, 2); }
        foreach (var s in l) {
            if (b != grau) { bool f = Fern(s); hals = new Pen(f ? grau : b, hals.Thickness); hilf = new Pen(f ? grau : tinte, hilf.Thickness); }
            int kopf = s.D >= 192 ? 0xE0A2 : s.D >= 96 || s.D == 64 ? 0xE0A3 : 0xE0A4; double oben = Hoehe(s.K.Last().Stufe, s.Hand), unten = Hoehe(s.K[0].Stufe, s.Hand); bool punkt = Punktiert(s);
            Hilfslinien(d, hilf, s, y);
            foreach (var k in s.K.AsEnumerable().Reverse()) { Brush kb = Fern(k) ? grau : b; double ky = Hoehe(k.Stufe, s.Hand), kx = s.X + k.Dx; k.Form = kopf; Gl.Male(d, kopf, kx * sp, y + ky * sp, sp, kb); z.Koepfe.Add(new KeyValuePair<Point, Kopf>(new Point(kx * sp, y + ky * sp), k));
                if (k.ZeigeVz) Gl.Male(d, VzForm(k.Vz), (s.X + k.VzX) * sp, y + ky * sp, sp, kb); if (punkt) Gl.Male(d, 0xE1E7, (s.X + s.Punkt) * sp, y + (ky + k.PunktY) * sp, sp, kb); if (finger && k.N.Finger > 0 && k.N.B * Q > s.A - 3 && (s.K.Count == 1 || (k == s.K.Last() && k.N.Finger > 1 /* der Daumen gehört nie auf den äußeren Ton eines Griffs */) || s.K.Any(v => v.N.Finger != k.N.Finger))) Gl.Male(d, 0xED10 + k.N.Finger, (kx + .15) * sp, y + (s.Hand == 'r' ? Math.Min(-1.1, (hoch && s.D < 192 ? balken ? ende : oben - 3.5 : oben) - .9) : Math.Max(5.9, (hoch || s.D >= 192 ? unten : balken ? ende : unten + 3.5) + 1.9)) * sp, sp * .95, kb == grau ? grau : fingerB); }
            if (s.D >= 192) continue; double von = hoch ? unten : oben, bis = balken ? ende : hoch ? Math.Min(oben - 3.4, 2) : Math.Max(unten + 3.4, 2); if (!balken && Fahnen(s.D) > 0 && hoch && (punkt || s.K.Any(k => k.Dx > .5))) bis -= .5; s.Ende = bis; d.DrawLine(hals, new Point(hx(s), y + von * sp), new Point(hx(s), y + bis * sp)); int fa = Fahnen(s.D); if (!balken && fa > 0) Gl.Male(d, (hoch ? 0xE240 : 0xE241) + 2 * (fa - 1), hx(s) - sp * .06, y + bis * sp, sp, b); }
        if (balken) for (int stufe = 1; stufe <= 3; stufe++) for (int i = 0; i < l.Count; i++) { if (Fahnen(l[i].D) < stufe) continue; int j = i; while (j + 1 < l.Count && Fahnen(l[j + 1].D) >= stufe) j++; double yb = y + (ende + (hoch ? 1 : -1) * (stufe - 1) * .75 - (hoch ? 0 : .5)) * sp, x1 = hx(l[i]), x2 = hx(l[j]); if (i == j) { if (i == 0) x2 = x1 + 1.1 * sp; else x1 = x2 - 1.1 * sp; } d.DrawRectangle(b, null, new Rect(x1 - hals.Thickness / 2, yb, x2 - x1 + hals.Thickness, sp * .5)); i = j; }
        
    }
    void Ziffer(DrawingContext d, List<Sym> l, double y) { // 3 über jede Triole, auch wenn eine Pause oder ein Viertel darin den Balken trennt
        var n = l.Where(s => !s.Pause).ToList(); if (n.Count == 0 || l.Count == 1 && l[0].D < 16) return; bool hoch = n[0].Hoch; double e = hoch ? n.Min(s => s.Ende) - .5 : n.Max(s => s.Ende) + 1.6; if (finger && hoch == (n[0].Hand == 'r') && n.Any(s => s.K.Any(k => k.N.Finger > 0))) e = hoch ? Math.Min(-1.1, e - .4) - 1.4 : Math.Max(5.9, e + .3) + 1.6;
        Gl.Zahl(d, l.Count == 6 && l.All(s => s.D == 8) ? 6 : 3, ((l[0].X + l.Last().X) / 2 + (hoch ? 1.1 : .1)) * sp, y + e * sp, sp * .85, Farbe(n[0]), 0xE880); }
    void Bogen(DrawingContext d, Sym s, Zeile z, double y, double rechtsX) {
        bool anfang = s.K.Any(k => k.N.B * Q < s.A - 3) && takte[z.Von].S.Contains(s) && s.A == Rund(takte[z.Von].I.B); Action<double, double, double, bool> male = (x1, x2, yy, ob) => { double h = Math.Min(1.1, .35 + (x2 - x1) * .08) * (ob ? -1 : 1), o = ob ? -.55 : .55; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x1 * sp, y + (yy + o) * sp), true, true); c.QuadraticBezierTo(new Point((x1 + x2) / 2 * sp, y + (yy + o + h * 1.6) * sp), new Point(x2 * sp, y + (yy + o) * sp), true, false); c.QuadraticBezierTo(new Point((x1 + x2) / 2 * sp, y + (yy + o + h * 1.25) * sp), new Point(x1 * sp, y + (yy + o) * sp), true, false); } g.Freeze(); d.DrawGeometry(Fern(s) ? grau : Farbe(s), null, g); };
        for (int i = 0; i < s.K.Count; i++) { bool ob = s.Zwei ? s.Hoch : s.K.Count > 1 ? i >= s.K.Count / 2.0 : !s.Hoch; double yy = Hoehe(s.K[i].Stufe, s.Hand); if (anfang) male(s.X + s.Dx - 1.6, s.X + s.Dx - .1, yy, ob); if (s.Naechst != null && s.K[i].Weiter) { bool hier = Enumerable.Range(z.Von, z.Bis - z.Von).Any(t => takte[t].S.Contains(s.Naechst)); male(s.X + s.Punkt - .3, hier ? s.Naechst.X + s.Naechst.Dx - .1 : rechtsX - .1, yy, ob); } }
    }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 60 || h < 30) return; d.DrawRoundedRectangle(papier, null, new Rect(0, 0, w, h), 14, 14); if (lied == null || takte.Count == 0) { foreach (var v in schicht) v.RenderOpen().Close(); standNoten = standFarbe = ""; return; } int nst = Ansicht; if (stand != RenderSize || nst != standNamen) { stand = RenderSize; standNamen = nst; Umbrich(w, h); }
        Schichten(true); }
    void Schichten(bool neu) {
        int erste = ZeileBei(B); var sicht = new List<Zeile>(); for (int i = 0; i < Sichtbar && erste + i < zeilen.Count; i++) { var z = zeilen[erste + i]; if (z.Bild == null) { Bild(z); neu = true; } sicht.Add(z); } string was = erste + "|" + LoopVon + "|" + LoopBis; double yo = YR(0) - sp * 1.6, yu = YL(0) + 5.6 * sp; Func<int, Transform> lage = i => new TranslateTransform(14, Rand + i * ZH);
        if (neu || was != standNoten) { standNoten = was; standFarbe = ""; using (var d = schicht[0].RenderOpen()) for (int i = 0; i < sicht.Count; i++) { var z = sicht[i]; d.PushTransform(lage(i)); if (LoopVon >= 0) for (int t = Math.Max(z.Von, LoopVon); t < Math.Min(z.Bis, LoopBis); t++) d.DrawRectangle(bereich, null, new Rect(takte[t].Links * sp, yo, takte[t].Breite * strecke[t] * sp, yu - yo)); d.Pop(); }
            using (var d = schicht[2].RenderOpen()) for (int i = 0; i < sicht.Count; i++) { d.PushTransform(lage(i)); d.DrawDrawing(sicht[i].Bild); d.Pop(); } }
        using (var d = schicht[1].RenderOpen()) if (sicht.Count > 0) { double x = (XBei(B, sicht[0]) + .6) * sp; d.PushTransform(lage(0)); d.DrawRoundedRectangle(zeiger, null, new Rect(x - sp * 1.05, yo, sp * 2.1, yu - yo), sp * .5, sp * .5); d.Pop(); }
        var farben = new System.Text.StringBuilder("f"); for (int i = 0; i < sicht.Count; i++) for (int j = 0; j < sicht[i].Koepfe.Count; j++) { var n = sicht[i].Koepfe[j].Value.N; char f = n.Ok ? Treffer ? Fenster.Urteil(n.Abstand)[0] : 'g' : n.Vorbei ? 'v' : Jetzt.Contains(n) ? 'j' : ' '; if (f != ' ') farben.Append(i).Append(',').Append(j).Append(f); } if (farben.ToString() == standFarbe) return; standFarbe = farben.ToString();
        using (var d = schicht[3].RenderOpen()) for (int i = 0; i < sicht.Count; i++) { d.PushTransform(lage(i)); foreach (var k in sicht[i].Koepfe) { var n = k.Value.N; Brush f = n.Ok ? Treffer ? tief[Fenster.Urteil(n.Abstand)[0]] : gut : n.Vorbei ? F.Falsch : Jetzt.Contains(n) ? n.Hand == 'r' ? rechts : links : null; if (f != null) { Gl.Male(d, k.Value.Form, k.Key.X, k.Key.Y, sp, f); } } d.Pop(); }
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) {
        if (TaktGeklickt == null || lied == null || zeilen.Count == 0) return; var p = e.GetPosition(this); int i = (int)((p.Y - Rand) / ZH), z = ZeileBei(B) + Math.Max(0, Math.Min(Sichtbar - 1, i)); if (z >= zeilen.Count) return; for (int t = zeilen[z].Von; t < zeilen[z].Bis; t++) if ((p.X - 14) / sp < takte[t].Links + takte[t].Breite * strecke[t]) { TaktGeklickt(t); return; } }
}
}
