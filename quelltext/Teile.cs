// Teile: benannte Abschnitte der Zeitleiste (Intro, Strophe, Refrain …), dahinter der Schlussstrich und die Ideen. Ohne Oberfläche, die Schnittstelle steht in arbeit/studio-teile.md
// „Teil“ heißt im Klangkern schon ein Baustein in der Wiedergabe, darum hier SongTeil. Die Liste ändert nur der Faden der Oberfläche, der Klangfaden bekommt fertige Kacheln (Live.cs)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Klavier {
// Name, Farbe (0 bis 7, die Oberfläche hat die Palette) und Länge gehören dem Teil, Von ergibt sich aus der Reihenfolge. Das Objekt bleibt beim Umbauen dasselbe, nur Öffnen und Rückgängig machen neue
class SongTeil { public string Name = ""; public int Farbe; public int Von { get; internal set; } public int Takte { get; internal set; } internal int Eigen; /* ohne das, was von selbst angewachsen ist */ public int Bis { get { return Von + Takte; } } public double Start { get { return Von * Studio.Takt; } } public double Ende { get { return Bis * Studio.Takt; } } }

// Was „nur in diesem Teil“ gilt, ersetzt den Wert der Spur. In der Datei sind das Schlüssel mit „hier“ davor, ältere Fassungen überlesen sie
partial class Fein {
    public static readonly string[] HierNamen = { "laut", "hall", "echo", "schweben", "dumpf", "hell", "anfang", "ende", "wackeln", "x", "y", "pumpen" }; const int hierHell = 5; double[] hier; // null = alles wie die Spur, NaN = dieser Wert wie die Spur. Wird nie verändert, nur ersetzt
    public bool HatHier { get { return hier != null; } } public double HierWert(string was) { int i = Array.IndexOf(HierNamen, was); return hier == null || i < 0 ? double.NaN : hier[i]; }
    // Nur aus Fein.Neu heraus. NaN nimmt den Wert zurück
    public void SetzeHier(string was, double w) { int i = Array.IndexOf(HierNamen, was); if (i < 0) return; var n = hier == null ? Enumerable.Repeat(double.NaN, HierNamen.Length).ToArray() : (double[])hier.Clone(); n[i] = double.IsNaN(w) ? w : Math.Max(i >= hierHell && i < hierHell + 4 ? -1 : 0, Math.Min(i == 0 ? 2 : 1, w)); if (i == hierHell) n[4] = double.NaN; else if (i == 4) n[hierHell] = double.NaN; /* „Taucher“ und „Hell“ sind ein Regler */ hier = n.All(double.IsNaN) ? null : n; }
    string HierText(string vor, string name) { var r = new StringBuilder(); if (hier != null) for (int i = 0; i < hier.Length; i++) if (!double.IsNaN(hier[i])) r.Append(vor + (name == "" ? "h" : name) + HierNamen[i] + "=" + Z(hier[i])); return r.ToString(); }
    void HierLies(string was, string w) { double v; if (Array.IndexOf(HierNamen, was) < 0) return; if (!double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || double.IsInfinity(v)) throw new FormatException(); SetzeHier(was, v); }
    public StudioSpur Hier(StudioSpur s) { if (hier == null || s == null) return s; var x = s.Kopie(); if (!double.IsNaN(hier[0])) x.Laut = hier[0]; if (!double.IsNaN(hier[1])) x.Hall = hier[1]; if (!double.IsNaN(hier[2])) x.Echo = hier[2]; if (!double.IsNaN(hier[3])) x.Schweben = hier[3]; if (!double.IsNaN(hier[4])) x.Dumpf = hier[4]; if (!double.IsNaN(hier[hierHell])) x.Hell = hier[hierHell]; var h = hier; Func<int, double, double> o = (i, w) => double.IsNaN(h[i]) ? w : h[i]; for (int i = hierHell + 1; i < hierHell + 6; i++) if (!double.IsNaN(h[i])) { x.Dreh = Klangdreh.Neu(x.Dreh, g => { g.Anfang = o(6, g.Anfang); g.Ende = o(7, g.Ende); g.Wackeln = o(8, g.Wackeln); g.X = o(9, g.X); g.Y = o(10, g.Y); }); break; } x.Pumpen = o(11, x.Pumpen); return x; }
}

partial class Studio {
    readonly List<SongTeil> songteile = new List<SongTeil> { new SongTeil { Name = Spr.F("Teil {0}", 1), Takte = 4, Eigen = 4 } }; int schlussNr = 1; bool teileEigen; // schlussNr: so viele Teile gehören zum Song, die dahinter sind Ideen
    readonly HashSet<string> weiter = new HashSet<string>(), fest = new HashSet<string>(); // „Spur|Platz des Teils“: läuft beim Spaltenwechsel weiter, wird nicht auf den Akkord gezogen
    public IList<SongTeil> SongTeile { get { return songteile.AsReadOnly(); } } // immer mindestens einer, lückenlos ab Takt 0
    public int Gesamt { get { return songteile[songteile.Count - 1].Bis; } } public int FreieTakte { get { return MaxTakte - Gesamt; } }
    public int Schluss { get { return songteile[schlussNr - 1].Bis; } } // Takt, an dem der Song aufhört
    public double SongEnde { get { return teileEigen ? Schluss * Takt : Ende; } } // in Schlägen: So weit spielen Abspielen und Musikdatei
    public bool TeileEigen { get { return teileEigen; } } // false: noch nie eingeteilt, dann ist der ganze Song ein Teil und wächst mit
    // Der letzte Teil vom Song, wenn er so heißt. Songs behalten ihre Namen, auch wenn das Programm eine andere Sprache spricht
    static readonly Regex endeName = new Regex(@"^\s*(Schluss|Ende|Outro|Ending|End)( \d+)?\s*$", RegexOptions.IgnoreCase); public bool IstEnde(SongTeil t) { return schlussNr > 1 && songteile.IndexOf(t) == schlussNr - 1 && endeName.IsMatch(t.Name); }
    public bool IstIdee(SongTeil t) { return songteile.IndexOf(t) >= schlussNr; } public bool HatIdeen { get { return songteile.Count > schlussNr; } }
    public SongTeil TeilBei(double schlag) { foreach (var t in songteile) if (schlag < t.Ende - 1e-6) return t; return songteile[songteile.Count - 1]; }
    public string TeilGrund { get; private set; } // warum das Letzte nicht ging, zum Anzeigen; null = ging
    // Vor dem Verdoppeln und Holen: null = reicht, sonst ein freundlicher Satz
    public string PlatzWarnung(int mehr = 0) { int f = FreieTakte - mehr; return f < 0 ? Spr.F("Dafür fehlen {0} Takte. Ein Song hat höchstens {1}, Ideen zählen mit. Lösch einen Teil, den du nicht brauchst.", -f, MaxTakte) : f < 24 ? Spr.F("Noch Platz für {0} Takte. Ideen zählen mit.", f) : null; }
    bool Passt(int mehr) { TeilGrund = mehr > FreieTakte ? PlatzWarnung(mehr) : null; return TeilGrund == null; } bool Nein(string warum) { TeilGrund = warum; return false; }

    // Vor jedem Neu: Von neu zählen, und was hinter dem letzten Teil liegt, gehört zu ihm
    void TeileRichten() {
        int bis = (int)(Ende / Takt); if (!teileEigen) { var t = songteile[0]; if (songteile.Count > 1) songteile.RemoveRange(1, songteile.Count - 1); schlussNr = 1; t.Von = 0; t.Takte = t.Eigen = bis == 0 ? 4 : bis; return; }
        int p = 0; for (int i = 0; i < songteile.Count; i++) { var t = songteile[i]; t.Von = p; t.Takte = i == songteile.Count - 1 ? Math.Max(t.Eigen, bis - p) : t.Eigen; p += t.Takte; } }
    // Ab jetzt gelten die Teile, auch in der Datei. Am Klang ändert das nichts: Der erste reicht genau so weit wie der Song bisher
    void Einteilen() { foreach (var t in songteile) t.Eigen = t.Takte; teileEigen = true; }

    // ---------- Umbauen: Alles, was Teile verschiebt, verdoppelt oder löscht, ist eine neue Reihenfolge von Strecken der Zeitleiste ----------
    struct Strecke { public int Von, Takte; public Strecke(int von, int takte) { Von = von; Takte = takte; } public int Bis { get { return Von + Takte; } } } Action beimNeu; // läuft im Schloss, genau wenn die neuen Töne übernommen werden
    List<Strecke> Plan() { return songteile.Select(t => new Strecke(t.Von, t.Takte)).ToList(); }
    void SchneideSpur(int spur, double g) { foreach (var b in Bausteine.ToList()) if (b.Spur == spur && b.Start < g - 1e-6 && b.Ende > g + 1e-6) { var n = Teile(b, g, true); foreach (var x in new[] { b, n }) if (x.Lang < Kleinstes - 1e-6) Bausteine.Remove(x); } }
    // zeiger: dieser Platz im Plan bekommt den Strich, wenn eine Strecke mehrmals vorkommt
    void Umbau(List<Strecke> plan, int zeiger = -1) {
        var l = new List<Strecke>(); int zl = -1; for (int i = 0; i < plan.Count; i++) { var x = plan[i]; if (x.Takte <= 0) continue; if (l.Count > 0 && l[l.Count - 1].Bis == x.Von && i != zeiger && zl != l.Count - 1) l[l.Count - 1] = new Strecke(l[l.Count - 1].Von, l[l.Count - 1].Takte + x.Takte); else { l.Add(x); if (i == zeiger) zl = l.Count - 1; } }
        foreach (int g in l.SelectMany(x => new[] { x.Von, x.Bis }).Distinct()) { bool noetig = false; for (int i = 0; i < l.Count; i++) if (l[i].Bis == g && (i + 1 == l.Count || l[i + 1].Von != g) || l[i].Von == g && (i == 0 ? g > 0 : l[i - 1].Bis != g)) noetig = true; if (noetig) Schneide(g * Takt); }
        var alt = Bausteine.Select(b => new { b, b.Start }).ToList(); var neu = new List<Baustein>(); var da = new HashSet<Baustein>(); var h = (int[])Harmonie.Clone(); int p = 0;
        foreach (var x in l) { double von = x.Von * Takt, um = (p - x.Von) * Takt; foreach (var a in alt) { if (a.Start < von - 1e-6 || a.Start >= x.Bis * Takt - 1e-6) continue; var b = da.Add(a.b) ? a.b : Zweiter(a.b); b.Start = a.Start + um; neu.Add(b); } for (int i = 0; i < x.Takte && p + i < MaxTakte; i++) Harmonie[p + i] = h[x.Von + i]; p += x.Takte; }
        int n0 = Gesamt; for (int i = p; i < MaxTakte; i++) Harmonie[i] = p >= 4 ? Harmonie[i - 4] : h[Math.Min(MaxTakte - 1, n0 + i - p)];
        foreach (var s in Spuren) if (s.Kurve != null) { int q = 0; var st = new List<KurvStueck>(); foreach (var x in l) { st.Add(new KurvStueck { Nach = q * Takt, Von = x.Von * Takt, Lang = x.Takte * Takt, K = s.Kurve }); q += x.Takte; } s.Kurve = KurveAus(st); }
        foreach (var s in Spuren) { var sp = s; s.FahrtJe((was, k) => { int q = 0; var st = new List<KurvStueck>(); foreach (var x in l) { st.Add(new KurvStueck { Nach = q * Takt, Von = x.Von * Takt, Lang = x.Takte * Takt, K = k }); q += x.Takte; } return FahrtAus(st, sp.Regler(was)); }); }
        Bausteine.Clear(); Bausteine.AddRange(neu); Zeiger(l, zl); }
    // Der Strich bleibt in der Musik, die er gerade spielt, auch wenn die woanders hinrückt
    void Zeiger(List<Strecke> l, int zl) {
        Func<double, int, double> nach = (s, nur) => { int q = 0; for (int i = 0; i < l.Count; i++) { if ((nur < 0 || i == nur) && s >= l[i].Von * Takt - 1e-9 && s < l[i].Bis * Takt - 1e-9) return s + (q - l[i].Von) * Takt; q += l[i].Takte; } return -1; }; Func<double, double> ort = s => { double r = zl < 0 ? -1 : nach(s, zl); return r >= 0 ? r : nach(s, -1); };
        double bv = BereichVon, bb = BereichBis; bool ber = bb > bv && bv >= 0; double nv = ber ? ort(bv) : -1, nb = ber ? ort(bb - .001) + .001 : -1; if (ber && (nv < 0 || Math.Abs(nb - nv - bb + bv) > 1e-6)) nv = nb = -1; double an = ort(Anfang);
        beimNeu = () => { if (ber) { BereichVon = nv; BereichBis = nb; } if (an >= 0) Anfang = an; if (!spielt || live != null && live.Laeuft) return; double q = ort(lauf.Pos); if (q >= 0) lauf.Rueck(q - lauf.Pos); else { lauf.Still(); lauf.Stelle(Math.Min(lauf.Pos, Math.Max(0, SongEnde - Takt))); } }; }

    // ---------- Verläufe über Strecken: An jeder Naht stehen zwei Punkte auf derselben Stelle, dazwischen wird weggelassen, was auf der Linie liegt ----------
    class KurvStueck { public double Nach, Von, Lang; public double[][] K; }
    static double[][] KurveAus(IEnumerable<KurvStueck> l) {
        var p = new List<double[]>(); foreach (var x in l) { var s = new StudioSpur { Kurve = x.K }; double von = x.Von, bis = x.Von + x.Lang, um = x.Nach - x.Von; p.Add(new[] { von + um, s.Wert(von) }); if (x.K != null) foreach (var q in x.K) if (q[0] > von + 1e-6 && q[0] < bis - 1e-6) p.Add(new[] { q[0] + um, q[1] }); p.Add(new[] { bis + um, x.K == null ? 1 : s.Wert(bis - 1e-6) }); }
        for (int i = p.Count - 2; i > 0; i--) { double a = p[i - 1][0], b = p[i + 1][0]; if (b - a < 1e-6 ? Math.Abs(p[i - 1][1] - p[i][1]) < .0006 : Math.Abs(p[i - 1][1] + (p[i + 1][1] - p[i - 1][1]) * (p[i][0] - a) / (b - a) - p[i][1]) < .0006) p.RemoveAt(i); }
        if (p.Count > 1 && Math.Abs(p[p.Count - 1][1] - p[p.Count - 2][1]) < .0006) p.RemoveAt(p.Count - 1); if (p.Count > 1 && Math.Abs(p[0][1] - p[1][1]) < .0006) p.RemoveAt(0); return p.All(x => x[1] > .9994) ? null : p.Take(400).ToArray(); }

    // ---------- Bearbeiten. Jedes davon ist ein Schritt fürs Rückgängig, null oder false heißt: ging nicht, siehe TeilGrund ----------
    static readonly Regex zahlHinten = new Regex(" \\d{1,3}$"); string TeilNameFrei(string n) { n = zahlHinten.Replace(n, ""); if (songteile.All(t => t.Name != n)) return n; for (int i = 2; ; i++) if (songteile.All(t => t.Name != n + " " + i)) return n + " " + i; }
    int FarbeFrei() { for (int i = 0; i < 8; i++) if (songteile.All(t => t.Farbe != i)) return i; return songteile.Count % 8; }
    static string TeilNameRein(string n) { n = Rein(n).Trim(); return n.Length > 24 ? n.Substring(0, 24).Trim() : n; }
    // Der Teil noch einmal dahinter. Spielt er gerade, geht die Musik ohne Pause im neuen weiter
    public SongTeil NeuerTeilDaraus(SongTeil t) {
        int i = songteile.IndexOf(t); if (i < 0 || !Passt(t.Takte)) return null; Merke(); Einteilen(); var n = new SongTeil { Name = TeilNameFrei(t.Name), Farbe = FarbeFrei(), Eigen = t.Takte }; var plan = Plan(); plan.Insert(i + 1, plan[i]); Umbau(plan, i + 1); Platzt(j => j > i ? j + 1 : j, i, i + 1);
        songteile.Insert(i + 1, n); if (i < schlussNr) schlussNr++; if (live != null) live.Umziehen(t, n); Neu(); return n; }
    // Merkmale, die an „Spur|Platz“ hängen, ziehen mit um. -1 = fällt weg, von/auf: dorthin auch noch
    void Platzt(Func<int, int> nach, int von = -1, int auf = -1) { foreach (var m in new[] { weiter, fest }) { var l = m.Select(x => x.Split('|')).Select(x => new { S = x[0], P = int.Parse(x[1]) }).ToList(); m.Clear(); foreach (var x in l) { int q = nach(x.P); if (q >= 0) m.Add(x.S + "|" + q); if (x.P == von) m.Add(x.S + "|" + auf); } } }
    void SpurRueckt(int ab, int um) { foreach (var m in new[] { weiter, fest }) { var l = m.Select(x => x.Split('|')).Select(x => new { S = int.Parse(x[0]), P = x[1] }).ToList(); m.Clear(); foreach (var x in l) if (um > 0 || x.S != ab) m.Add((x.S >= ab ? x.S + um : x.S) + "|" + x.P); } if (live != null) live.SpurRueckt(ab, um); }
    // nach: Platz in SongTeile, der danach gilt. Über den Schlussstrich hinweg wird aus einer Idee ein Teil vom Song und umgekehrt
    public bool TeilSchieb(SongTeil t, int nach) { int i = songteile.IndexOf(t); if (i < 0) return false; nach = Math.Max(0, Math.Min(songteile.Count - 1, nach)); int s = schlussNr - (i < schlussNr ? 1 : 0); return Ordne(t, nach, nach == s ? i < schlussNr : nach < s); }
    public bool IdeeInSong(SongTeil t, int nach = -1) { if (!songteile.Contains(t)) return false; int s = schlussNr - (IstIdee(t) ? 0 : 1); return Ordne(t, nach < 0 ? s : Math.Min(nach, s), true); } // -1: ans Ende vom Song
    public bool AusSong(SongTeil t) { return !songteile.Contains(t) ? false : IstIdee(t) || Ordne(t, schlussNr - 1, false); }
    // Zieht den Schlussstrich zwischen zwei Teile: platz = so viele Teile stehen davor, 1 bis alle. An der Reihenfolge und den Tönen ändert sich nichts
    public int SchlussPlatz { get { return schlussNr; } }
    public bool SetzeSchluss(int platz) { TeilGrund = null; if (platz < 1) return Nein(Spr.T("Mindestens ein Teil muss im Song bleiben.")); platz = Math.Min(platz, songteile.Count); if (platz == schlussNr) return true; Merke(); Einteilen(); schlussNr = platz; Neu(); return true; }
    bool Ordne(SongTeil t, int nach, bool song) {
        TeilGrund = null; int i = songteile.IndexOf(t); bool war = i < schlussNr; if (i == nach && war == song) return true; if (war && !song && schlussNr == 1) return Nein(Spr.T("Mindestens ein Teil muss im Song bleiben.")); Merke(); Einteilen(); var plan = Plan(); var x = plan[i]; plan.RemoveAt(i); plan.Insert(nach, x); if (i != nach) Umbau(plan);
        Platzt(j => j == i ? nach : j - (j > i ? 1 : 0) + (j - (j > i ? 1 : 0) >= nach ? 1 : 0)); songteile.RemoveAt(i); songteile.Insert(nach, t); schlussNr += (song ? 1 : 0) - (war ? 1 : 0); Neu(); return true; }
    public static int Rast(double takte, bool fein = false) { if (fein) return Math.Max(1, Math.Min(MaxTakte, (int)Math.Round(takte))); return new[] { 1, 2, 4, 8, 16 }.OrderBy(x => Math.Abs(Math.Log(Math.Max(.1, takte) / x))).First(); }
    // Länger heißt: Er geht von vorn weiter. Kürzer heißt: Hinten fällt etwas weg
    public bool TeilLang(SongTeil t, int takte) {
        int i = songteile.IndexOf(t), n = t.Takte; takte = Math.Max(1, takte); if (i < 0) return false; TeilGrund = null; if (takte == n) return true; if (!Passt(takte - n)) return false; Merke(); Einteilen(); var plan = Plan(); int zuletzt = i; plan.RemoveAt(i); for (int r = 0; r < takte; r += n) { plan.Insert(i + r / n, new Strecke(t.Von, Math.Min(n, takte - r))); zuletzt = i + r / n; }
        Umbau(plan); t.Eigen = takte; if (takte > n) { double von = t.Start, bis = von + takte * Takt; Verschmelze(b => b.Start >= von - 1e-6 && b.Start < bis - 1e-6); } Neu(); return true; }
    // Macht aus einem Teil zwei, ohne an der Musik etwas zu ändern. takt: gezählt im Teil
    public SongTeil TeilTrennen(SongTeil t, int takt) { int i = songteile.IndexOf(t); TeilGrund = null; if (i < 0 || takt < 1 || takt >= t.Takte) return null; Merke(); Einteilen(); var n = new SongTeil { Name = TeilNameFrei(t.Name), Farbe = FarbeFrei(), Eigen = t.Takte - takt }; t.Eigen = takt; Platzt(j => j > i ? j + 1 : j, i, i + 1); songteile.Insert(i + 1, n); if (i < schlussNr) schlussNr++; Neu(); return n; }
    public bool TeilWeg(SongTeil t) {
        int i = songteile.IndexOf(t); if (i < 0) return false; TeilGrund = null; if (i < schlussNr && schlussNr == 1) return Nein(Spr.T("Mindestens ein Teil muss im Song bleiben.")); Merke(); Einteilen(); var plan = Plan(); plan.RemoveAt(i); Umbau(plan); Platzt(j => j == i ? -1 : j > i ? j - 1 : j); songteile.RemoveAt(i); if (i < schlussNr) schlussNr--; Neu(); return true; }
    public void TeilName(SongTeil t, string name) { name = TeilNameRein(name); if (!songteile.Contains(t) || name == "" || name == t.Name) return; Merke(); Einteilen(); t.Name = name; Version++; }
    public void TeilFarbe(SongTeil t, int farbe) { if (!songteile.Contains(t) || farbe < 0 || farbe > 7 || farbe == t.Farbe) return; Merke(); Einteilen(); t.Farbe = farbe; Version++; }
    // Ein Takt kommt dazu oder fällt weg (StudioFein.cs)
    void TeilTakt(int takt, int um) { if (!teileEigen) return; Einteilen(); var t = TeilBei(takt * Takt + .1); if (t.Eigen + um >= 1) { t.Eigen += um; TeileRichten(); return; } int i = songteile.IndexOf(t); if (i < schlussNr && schlussNr == 1) return; Platzt(j => j == i ? -1 : j > i ? j - 1 : j); songteile.RemoveAt(i); if (i < schlussNr) schlussNr--; }

    // Gleiche Bausteine, die genau aneinander anschließen, werden einer: So sieht ein kopierter Teil aus wie von Hand gelegt
    void Verschmelze(Func<Baustein, bool> welche) { var neu = Verschmolzen(Bausteine.Where(welche).ToList()); Bausteine.RemoveAll(b => welche(b)); Bausteine.AddRange(neu); }
    static List<Baustein> Verschmolzen(List<Baustein> l) {
        var r = new List<Baustein>(); foreach (var g in l.GroupBy(b => b.Spur)) { Baustein a = null; foreach (var b in g.OrderBy(x => x.Start)) { if (a != null && Schliesst(a, b)) { a.Lang += b.Lang; continue; } r.Add(b); a = b; } } return r; }
    static bool Schliesst(Baustein a, Baustein b) {
        if (a.M != b.M || a.Stufen != b.Stufen || Math.Abs(a.Ende - b.Start) > 1e-6) return false; Fein f = a.Fein, g = b.Fein; if (f != null && (f.Zufall > 0 || f.Aus > 0 || f.Ein > 0 || f.Effekte != null) || g != null && (g.Zufall > 0 || g.Ein > 0 || g.Aus > 0 || g.Effekte != null)) return false;
        double fa = f == null ? 0 : f.Ab, ga = g == null ? 0 : g.Ab, tempo = f == null ? 1 : f.Tempo; if (OhneAb(f) != OhneAb(g)) return false; bool am = Fein.Aufnahme(a.M); if (am) { if (fa > 0) return false; tempo = 1; } double lang = a.M.Lang, p = (fa + a.Lang * tempo - ga) % lang; return p < 1e-4 || lang - p < 1e-4; }
    static string OhneAb(Fein f) { f = f == null ? null : Fein.Neu(f, x => x.Ab = 0); return f == null ? "" : f.Text(Wie); }

    // ---------- Nur in diesem Teil ----------
    // Schneidet die Bausteine einer Spur an den Grenzen und gibt sie her, für Klang und Noten, die nur hier gelten sollen. Merke() macht der Aufrufer, einmal je Handgriff, und danach Neu()
    public List<Baustein> NurHier(int spur, SongTeil t) { SchneideSpur(spur, t.Start); SchneideSpur(spur, t.Ende); return ImTeil(spur, t); }
    public List<Baustein> ImTeil(int spur, SongTeil t) { return Bausteine.Where(b => b.Spur == spur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6).OrderBy(b => b.Start).ToList(); }
    // was: laut (bis 2), hall, echo, schweben, dumpf, pumpen, x, y (0 bis 1), hell, anfang, ende, wackeln (-1 bis 1). NaN nimmt es zurück, dann gilt wieder die Spur
    public void KlangHier(int spur, SongTeil t, string was, double wert) { foreach (var b in NurHier(spur, t)) b.Fein = Fein.Neu(b.Fein, f => f.SetzeHier(was, wert)); Neu(); }
    public double KlangHier(int spur, SongTeil t, string was) { var l = ImTeil(spur, t).Select(b => b.Fein == null ? double.NaN : b.Fein.HierWert(was)).ToList(); return l.Count == 0 || l.Any(x => x != l[0]) ? double.NaN : l[0]; } // NaN = wie die Spur
    public bool KlangNurHier(int spur, SongTeil t) { return ImTeil(spur, t).Any(b => b.Fein != null && b.Fein.HatHier); }

    // Teile, in denen diese Spur genau dasselbe spielt. Für den Schalter „auch in den gleichen Teilen“
    public List<SongTeil> GleicheTeile(int spur, SongTeil t) { var w = TeilBild(spur, t); return songteile.Where(x => x != t && x.Takte == t.Takte && HatWas(spur, x) && TeilBild(spur, x) == w).ToList(); }

    // ---------- Alte Songs einteilen: Grenze, wo mindestens zwei Spuren zugleich wechseln, sonst alle acht Takte. Es wird nichts geschnitten ----------
    public void TeileVorschlagen() { if (teileEigen || Bausteine.Count == 0) return; Merke(); var l = TeileVorschlag(); songteile.Clear(); songteile.AddRange(l); schlussNr = l.Count; teileEigen = true; if (live != null) live.Neuzuordnen(); Neu(); }
    public List<SongTeil> TeileVorschlag() {
        int n = Math.Max(1, (int)(Ende / Takt)); var w = Wechsel(n); var best = new double[n + 1]; var von = new int[n + 1]; for (int i = 1; i <= n; i++) best[i] = -1e9;
        for (int e = 1; e <= n; e++) for (int a = Math.Max(0, e - 16); a < e; a++) { int l = e - a; double p = best[a] + (l == 8 ? 0 : l == 4 ? -1.5 : l == 16 ? -4 : l == 12 ? -2.5 : l == 2 ? -4 : l % 4 == 0 ? -2 : l % 2 == 0 ? -4.5 : -6) + (e == n ? 0 : w[e] >= 2 ? Math.Min(5, w[e]) : -3); if (p > best[e] + 1e-9) { best[e] = p; von[e] = a; } }
        var r = new List<SongTeil>(); for (int e = n; e > 0; e = von[e]) r.Insert(0, new SongTeil { Von = von[e], Takte = e - von[e], Eigen = e - von[e] }); Benennen(r); return r; }
    // Je Takt: So viele Spuren fangen hier etwas Neues an oder hören auf
    int[] Wechsel(int n) {
        var w = new int[n + 1]; foreach (var g in Bausteine.GroupBy(b => b.Spur)) { var was = new object[n + 1]; foreach (var b in g) for (int i = (int)(b.Start / Takt + 1e-6); i < n && i * Takt < b.Ende - 1e-6; i++) was[i] = b.M; for (int i = 1; i < n; i++) if (was[i] != was[i - 1]) w[i]++; } return w; }
    // Was gleich besetzt ist, heißt gleich. Der vollste, der wiederkommt, ist der Refrain
    void Benennen(List<SongTeil> l) {
        var satz = l.Select(t => new HashSet<string>(Bausteine.Where(b => b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6 && Math.Min(b.Ende, t.Ende) - Math.Max(b.Start, t.Start) >= Math.Min(Takt, t.Ende - t.Start) - 1e-6).Select(b => b.Spur + "|" + b.M.Id))).ToList(); var gr = new int[l.Count]; int zahl = 0;
        for (int i = 0; i < l.Count; i++) { gr[i] = -1; for (int j = 0; j < i && gr[i] < 0; j++) { int beide = satz[i].Count(satz[j].Contains), alle = satz[i].Count + satz[j].Count - beide; if (alle == 0 || beide >= .5 * alle) gr[i] = gr[j]; } if (gr[i] < 0) gr[i] = zahl++; }
        if (l.Count == 1) { l[0].Name = Spr.F("Teil {0}", 1); return; } Func<int, double> voll = g => Enumerable.Range(0, l.Count).Where(i => gr[i] == g).Average(i => (double)satz[i].Select(x => x.Substring(0, x.IndexOf('|'))).Distinct().Count()); Func<int, int> oft = g => gr.Count(x => x == g); double mx = Enumerable.Range(0, zahl).Max(voll);
        Func<int, bool> duenn = g => voll(g) <= .7 * mx; int n = l.Count, refr = n == 2 ? gr[1] : Enumerable.Range(0, zahl).OrderByDescending(g => voll(g) + (oft(g) > 1 ? .8 : 0) - (gr[0] == g ? .5 : 0)).First(); if (zahl == 1) refr = -1;
        // Intro und Schluss gibt es erst ab drei Teilen, und nur, wenn sie deutlich dünner sind und nicht wiederkommen
        int intro = n > 2 && gr[0] != refr && oft(gr[0]) == 1 && duenn(gr[0]) ? gr[0] : -1, aus = n > 2 && gr[n - 1] != refr && oft(gr[n - 1]) == 1 && (duenn(gr[n - 1]) || l[n - 1].Takte < 3) ? gr[n - 1] : -1, stro = Enumerable.Range(0, zahl).Where(g => g != refr && g != intro && g != aus).OrderByDescending(g => oft(g) * 2 + voll(g)).DefaultIfEmpty(-1).First(), zw = 0, st = 0; var name = new string[zahl]; var farbe = new int[zahl];
        for (int i = 0; i < n; i++) { int g = gr[i]; if (name[g] == null) { name[g] = g == refr ? Spr.T("Refrain") : g == intro ? Spr.T("Intro") : g == aus ? Spr.T("Schluss") : g == stro || !duenn(g) ? Spr.T("Strophe") + (++st > 1 ? " " + st : "") : ++zw == 1 ? Spr.T("Zwischenteil") : Spr.F("Zwischenteil {0}", zw); farbe[g] = (name.Count(x => x != null) - 1) % 8; } l[i].Name = name[g]; l[i].Farbe = farbe[g]; } }

    // ---------- Speichern: eigene Zeilen hinter allem anderen, nur wenn jemand eingeteilt hat. Ältere Fassungen überlesen sie und spielen die Ideen einfach mit ----------
    class TeileDaten { public List<SongTeil> L = new List<SongTeil>(); public int Schluss = 1; public List<string> Weiter = new List<string>(), Fest = new List<string>(); public bool Ruhe; }
    TeileDaten TeileJetzt() { var d = new TeileDaten { Schluss = schlussNr, Ruhe = SchrittRuhe }; if (teileEigen) d.L = songteile.Select(t => new SongTeil { Name = t.Name, Farbe = t.Farbe, Takte = t.Takte, Eigen = t.Eigen, Von = t.Von }).ToList(); d.Weiter.AddRange(weiter); d.Fest.AddRange(fest); return d; }
    void TeileText(StringBuilder r) {
        if (NurGeraten(r)) { if (SchrittRuhe) r.AppendLine("ruhe|1"); return; } if (teileEigen) { foreach (var t in songteile) r.AppendLine("teil|" + t.Takte + "|" + t.Farbe + "|" + Rein(t.Name)); if (HatIdeen) r.AppendLine("schluss|" + Schluss); }
        foreach (var x in weiter.OrderBy(x => x, StringComparer.Ordinal)) r.AppendLine("weiter|" + x); foreach (var x in fest.OrderBy(x => x, StringComparer.Ordinal)) r.AppendLine("fest|" + x); if (SchrittRuhe) r.AppendLine("ruhe|1"); }
    static int Ganz(string s, int von, int bis) { int i; if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out i) || i < von || i > bis) throw new FormatException(); return i; }
    static TeileDaten TeileAus(string[][] z, int spuren) {
        var d = new TeileDaten(); int p = 0; foreach (var t in z.Where(x => x[0] == "teil")) { var n = new SongTeil { Von = p, Takte = Ganz(t[1], 1, MaxTakte), Farbe = Ganz(t[2], 0, 7), Name = t[3].Length > 40 ? t[3].Substring(0, 40) : t[3] }; n.Eigen = n.Takte; if ((p = n.Bis) > MaxTakte) throw new FormatException(); d.L.Add(n); }
        d.Schluss = Math.Max(1, d.L.Count); foreach (var t in z.Where(x => x[0] == "schluss")) { int s = Ganz(t[1], 1, MaxTakte), i = d.L.FindIndex(x => x.Bis == s); if (i < 0) throw new FormatException(); d.Schluss = i + 1; }
        foreach (var t in z.Where(x => x[0] == "weiter" || x[0] == "fest")) (t[0] == "fest" ? d.Fest : d.Weiter).Add(Ganz(t[1], 0, spuren - 1) + "|" + Ganz(t[2], 0, Math.Max(1, d.L.Count) - 1)); d.Ruhe = z.Any(x => x[0] == "ruhe" && x.Length > 1 && x[1] == "1"); return d; }
    void TeileNimm(TeileDaten d) { geraten = null; songteile.Clear(); weiter.Clear(); fest.Clear(); teileEigen = d != null && d.L.Count > 0; SchrittRuhe = d != null && d.Ruhe; if (teileEigen) songteile.AddRange(d.L); else songteile.Add(new SongTeil { Name = Spr.F("Teil {0}", 1), Takte = 4, Eigen = 4 }); schlussNr = teileEigen ? d.Schluss : 1; if (d != null) { weiter.UnionWith(d.Weiter); fest.UnionWith(d.Fest); } if (live != null) live.Neuzuordnen(); }
}
}
