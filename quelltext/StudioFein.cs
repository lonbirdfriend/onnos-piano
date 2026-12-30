// Feinheiten je Baustein, Lautstärkeverlauf je Spur und was sich sonst an einem Song fein ändern lässt. Der Ton dazu, ohne Oberfläche
//
// Kanäle: Der Klangmotor hat eine feste Zahl Kanäle fürs Studio (Studio.Kanaele, und ebenso viele dazu fürs Echo). Jedes Instrument je Spur braucht einen. Ein Baustein mit eigenem Klang
// (Lautstärke, Seite, Hall, Echo, Schweben, dumpf/hell, Blenden) bekommt einen eigenen dazu; gleich eingestellte teilen sich einen. Sind alle weg, teilt
// er sich den Kanal seiner Spur und stellt ihn um, sobald er dran ist. Auf einer Spur überlappt nichts, darum stimmt der Klang auch dann, nur der Nachklang
// vom Baustein davor wechselt mit. Alles andere (Tonlänge, Tempo, Laune, rückwärts) steckt in den Tönen selbst und kostet keinen Kanal.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Klavier {
// Unveränderlich: Wer dreht, bekommt eine neue. So dürfen Wiedergabe, Kopien und Musikdatei dieselbe benutzen
partial class Fein {
    public double Laut = 1, Seite, Ein, Aus, Hall, Echo, Schweben, Farbe, Zufall, Dauer, Tempo = 1, Ab, Von, Bis, Pause, Ruck, Ton; /* nur Aufnahmen, siehe Welle.cs */ public int Wuerfel; public bool Rueck; public Instrument Mit; public Effekt[] Effekte; /* null = keine */
    // Seite -1 links bis 1 rechts, Ein und Aus in Schlägen, Farbe -1 dumpf bis 1 hell, Dauer -1 abgehackt bis 1 gebunden, Ab: so viele Schläge im Muster sind schon vorbei
    public static Fein Neu(Fein alt, Action<Fein> tu) { var f = alt == null ? new Fein() : (Fein)alt.MemberwiseClone(); tu(f); f.siegel = null; if (f.Effekte != null && f.Effekte.Length == 0) f.Effekte = null; return f.Leer ? null : f; }
    public bool Leer { get { return !Eigen && Zufall < .005 && Math.Abs(Dauer) < .005 && Tempo == 1 && Ab == 0 && !Rueck && Mit == null && !Welle; } } public bool Welle { get { return Von != 0 || Bis != 0 || Pause != 0 || Ruck != 0 || Ton != 0; } }
    public bool Sichtbar { get { return Effekte != null || Verstellt; } } public bool Verstellt { get { return EigenerKlang || Zufall >= .005 || Math.Abs(Dauer) >= .005 || Tempo != 1 || Rueck || Mit != null || Ton != 0; } } // ein geteilter Baustein sieht aus wie vorher
    public bool Eigen { get { return EigenerKlang || Effekte != null; } } bool EigenerKlang { get { return Math.Abs(Laut - 1) > .004 || Math.Abs(Seite) > .004 || Ein > .01 || Aus > .01 || Hall > .004 || Echo > .004 || Schweben > .004 || Math.Abs(Farbe) > .004 || HatHier; } } // braucht einen eigenen Kanal
    static string Z(double d) { return d.ToString("0.###", CultureInfo.InvariantCulture); }
    string siegel; /* Neu fragt je Baustein mehrmals danach. Nach Fein.Neu ändert sich nichts mehr daran */ public string Siegel { get { return siegel ?? (siegel = SiegelText()); } }
    string SiegelText() { return string.Join(";", new[] { Laut, Seite, Ein, Aus, Hall, Echo, Schweben, Farbe }.Select(Z).ToArray()) + (Effekte == null ? "" : ";" + string.Join(" ", Effekte.Select(e => e.Text()).ToArray())) + HierText(";", ""); }
    public double EchoEffekt { get { double v = 0; if (Effekte != null) foreach (var e in Effekte) if (e.Art.Id == "echo") v = Math.Max(v, e.Stark); return v; } }
    public string Text(Func<Instrument, string> wie) {
        var l = new List<string> { "fein" }; Action<string, double, double> z = (n, w, sonst) => { if (Math.Abs(w - sonst) > .0004) l.Add(n + "=" + Z(w)); }; z("laut", Laut, 1); z("seite", Seite, 0); z("ein", Ein, 0); z("aus", Aus, 0); z("hall", Hall, 0); z("echo", Echo, 0); z("schweben", Schweben, 0); z("farbe", Farbe, 0); z("zufall", Zufall, 0); z("wuerfel", Wuerfel, 0); z("dauer", Dauer, 0); z("tempo", Tempo, 1); if (Ab > 0) l.Add("ab=" + Ab.ToString("0.######", CultureInfo.InvariantCulture)); z("von", Von, 0); z("bis", Bis, 0); z("pause", Pause, 0); z("ruck", Ruck, 0); z("ton", Ton, 0); if (Rueck) l.Add("rueck=1"); if (HatHier) l.Add(HierText("|", "hier").Substring(1)); if (Mit != null) l.Add("mit=" + wie(Mit)); if (Effekte != null) foreach (var e in Effekte) l.Add("effekt=" + e.Text()); return string.Join("|", l.ToArray()); }
    // Unbekanntes wird überlesen, damit auch Songs aus einer späteren Fassung aufgehen
    public static Fein Lies(string[] t, Func<string, Instrument> such) {
        return Neu(null, f => { foreach (var x in t.Skip(1)) { int p = x.IndexOf('='); if (p < 1) continue; var n = x.Substring(0, p); var w = x.Substring(p + 1); if (n == "effekt") { var ef = Effekt.Lies(w); if (ef != null && (f.Effekte == null || f.Effekte.Length < Effekt.Hoechstens)) f.Effekte = (f.Effekte ?? new Effekt[0]).Concat(new[] { ef }).ToArray(); continue; } if (n == "mit") { if (w != "") f.Mit = such(w); continue; } double v; if (n.StartsWith("hier")) { f.HierLies(n.Substring(4), w); continue; } if (!new[] { "laut", "seite", "ein", "aus", "hall", "echo", "schweben", "farbe", "zufall", "wuerfel", "dauer", "tempo", "ab", "rueck", "von", "bis", "pause", "ruck", "ton" }.Contains(n)) continue; if (!double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || double.IsInfinity(v)) throw new FormatException(); Func<double, double, double> in_ = (a, b) => Math.Max(a, Math.Min(b, v));
            if (n == "laut") f.Laut = in_(0, 1.5); else if (n == "seite") f.Seite = in_(-1, 1); else if (n == "ein") f.Ein = in_(0, Studio.MaxLang); else if (n == "aus") f.Aus = in_(0, Studio.MaxLang); else if (n == "hall") f.Hall = in_(0, 1); else if (n == "echo") f.Echo = in_(0, 1); else if (n == "schweben") f.Schweben = in_(0, 1); else if (n == "farbe") f.Farbe = in_(-1, 1); else if (n == "zufall") f.Zufall = in_(0, 1); else if (n == "wuerfel") f.Wuerfel = (int)in_(0, 1000000); else if (n == "dauer") f.Dauer = in_(-1, 1); else if (n == "tempo") f.Tempo = v < .75 ? .5 : v > 1.5 ? 2 : 1; else if (n == "ab") f.Ab = in_(0, Studio.MaxLang); else if (n == "von") f.Von = in_(0, AufnahmeBand.Hoechstens); else if (n == "bis") f.Bis = in_(0, AufnahmeBand.Hoechstens); else if (n == "pause") f.Pause = in_(0, 60); else if (n == "ruck") f.Ruck = in_(-Wellenklang.RuckWeit, Wellenklang.RuckWeit); else if (n == "ton") f.Ton = in_(-12, 12); else f.Rueck = v > 0; } }); }

    public static bool Aufnahme(Muster m) { return m.IstKlang && !EigeneKlaenge.IstSchnipsel(m.Mit); } // ein Klang am Stück, keine einzelnen Töne
    // Das Muster, wie es dieser Baustein spielt
    public Muster Forme(Muster m) {
        if (Aufnahme(m) || Tempo == 1 && Ab == 0 && !Rueck && Math.Abs(Dauer) < .005) return m; double lang = m.Lang, ab = Ab % lang; /* das Muster kann nach dem Teilen kürzer geworden sein */ var l = m.Noten.Select(n => new LNote { T = n.T, D = n.D, M = n.M, V = n.V }).ToList();
        if (Rueck) foreach (var n in l) n.T = Math.Max(0, lang - n.T - (m.Beat ? .25 : n.D));
        if (Math.Abs(Dauer) >= .005 && !m.Beat) { var an = l.Select(n => n.T).Distinct().OrderBy(x => x).ToArray(); foreach (var n in l) { if (Dauer < 0) { n.D = Math.Max(.08, n.D * (1 + Dauer * .8)); continue; } double naechster = an.Where(x => x > n.T + .01).DefaultIfEmpty(lang + (an.Length > 0 ? an[0] : 0)).First(); if (naechster + .04 > n.T + n.D) n.D += (naechster + .04 - n.T - n.D) * Dauer; } }
        if (ab > 0) { foreach (var n in l.ToList()) if (n.T < ab - 1e-6) { double rest = n.T + n.D - ab; if (rest > .1 && !m.Beat) l.Add(new LNote { T = 0, D = rest, M = n.M, V = n.V }); n.T += lang - ab; } else n.T -= ab; }
        if (Tempo != 1) { lang /= Tempo; foreach (var n in l) { n.T /= Tempo; n.D /= Tempo; } } return new Muster { Id = m.Id, Name = m.Name, Art = m.Art, Folgt = m.Folgt, Mit = m.Mit, Lang = lang, Noten = l }; }
    // Immer derselbe Würfelwurf für denselben Ton, sonst klänge der Song bei jedem Mal anders
    public static double Wurf(int samen, int nr) { uint x = (uint)(samen * 7919 + nr * 104729 + 12345); x ^= x << 13; x *= 1274126177; x ^= x >> 16; x *= 2246822519; x ^= x >> 13; return x / 4294967295.0 * 2 - 1; }

    // Die Spur mit den Feinheiten obendrauf: Effekte addieren sich, aber nie über voll hinaus
    public static StudioSpur Mische(StudioSpur s, Fein f) { if (f == null) return s; s = f.Hier(s); Func<double, double, double> plus = (a, b) => 1 - (1 - a) * (1 - b); var x = s.Kopie(); x.Laut = s.Laut * f.Laut; x.Hall = plus(s.Hall, f.Hall); x.Echo = plus(plus(s.Echo, f.Echo), f.EchoEffekt); x.Schweben = plus(s.Schweben, f.Schweben); x.Dumpf = plus(s.Dumpf, Math.Max(0, -f.Farbe)); return x; }
    // Was es nur je Baustein gibt: links/rechts und hell. Hell heißt: die tiefen Anteile gehen weg, wie bei einem kleinen Radio
    public static void Stelle(Klang k, int kan, Fein f) { double hell = f == null ? 0 : Math.Max(0, f.Farbe), seite = f == null ? 0 : f.Seite; foreach (int c in new[] { kan, kan + Studio.EchoAb }) { k.Formen(c, 9, 0); k.Formen(c, 52, 0); /* die verstellt nur ein Effekt */ k.Formen(c, 17, (float)(1000 * seite)); /* über die ganze Breite, damit auch Klänge mit eigener linker und rechter Hälfte ganz hinüberrücken */ k.Formen(c, 61, hell > .004 ? (float)(1200 * Math.Log(150 * Math.Pow(12, hell) / 8.176, 2)) : 0); k.Formen(c, 62, hell > .004 ? 1 : 0); } }
#if NETZ
    static int fluid_synth_set_custom_filter(IntPtr y, int art, int wie) { return Fs.fluid_synth_set_custom_filter(y, art, wie); }
#else
    [DllImport("libfluidsynth-3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int fluid_synth_set_custom_filter(IntPtr y, int art, int wie); // zweites Filter je Kanal, aus solange die Güte 0 ist
#endif
    public static void Filter(Klang k) { try { fluid_synth_set_custom_filter(k.Synth, 2, 2); } catch (EntryPointNotFoundException) { } Ablauf.Aufwaermen(k); }
}

// Ein Baustein in der Wiedergabe: ab wann welcher Kanal wie klingt
class Teil { public double Von, Bis, BVon, BBis; /* der ganze Baustein, wenn eine Aufnahme darin mehrmals neu ansetzt */ public Baustein B; public bool Schnitt; public int K, Spur, Proben; public Fein Fein; public Instrument Mit; public bool Geteilt; }

partial class StudioSpur {
    public string Name; public double[][] Kurve; // Punkte: Schlag, Lautstärke 0 bis 1
    public StudioSpur Kopie() { return (StudioSpur)MemberwiseClone(); }
    public double Wert(double p) { var l = Kurve; return l == null || l.Length == 0 ? 1 : Linie(l, p); }
}

partial class Ablauf {
    public Teil[] Teile = new Teil[0]; readonly Teil[] zuletzt = new Teil[Bis_]; readonly int[] pegel = Enumerable.Repeat(127, Bis_).ToArray(), versatz = new int[Bis_]; readonly Fein[] gesetzt = new Fein[Bis_]; readonly bool[] mitten = new bool[Bis_]; /* dieser Kanal steht noch so, wie der Klang eingesetzt hat, bis zum nächsten Ton */ const int Bis_ = Studio.Probekanal + 1; static readonly Fein niemand = new Fein();
    public void Vergiss(int kanal) { gesetzt[kanal] = niemand; gefahren[kanal] = null; Unklar(kanal); }
    public void Frisch(int c) { pegel[c] = pegelEcho[c] = 127; bunt[c] = false; Unklar(c); foreach (int g in new[] { 9, 52 }) Beide(c, g, 0, 0); versatz[c] = 0; mitten[c] = false; k.Formen(c, 34, 0); foreach (int x in new[] { c, c + Studio.EchoAb }) { k.Regler(x, 11, 127); k.Formen(x, 0, 0); k.Formen(x, 4, 0); } }
    // Vor den Tönen dieses Schritts: Blenden, Verläufe und umgestellte Kanäle. Nur was sich ändert, geht an den Klangmotor
    // Einmal vorab laufen lassen: Sonst wird der Code erst beim ersten Ton übersetzt, und der kommt dann zu spät
    public static void Aufwaermen(Klang k) { var lauf = new Ablauf(k) { Spuren = new List<StudioSpur> { new StudioSpur { Kurve = new[] { new[] { 0.0, 1 }, new[] { 9.0, 1 } } } }, Teile = new[] { new Teil { Bis = 9, K = Studio.ErsterKanal, BBis = 9, Fein = new Fein { Ein = 1, Aus = 1, Effekte = EffektArt.Alle.Select(a => Effekt.Frisch(a, 9).Neu(e => e.Von = 0)).ToArray() } } } }; lauf.Folge(5); lauf.Frisch(Studio.ErsterKanal); foreach (int g in new[] { 8, 15, 16, 17, 61, 62 }) lauf.Beide(Studio.ErsterKanal, g, 0, 0); } // und den Kanal wieder so hinterlassen, wie er war
    void Versetze(int c, int n) { versatz[c] = n; foreach (int x in new[] { c, c + Studio.EchoAb }) { k.Formen(x, 0, n % 32768); k.Formen(x, 4, n / 32768); } }
    int Grund(SEr n) { int r = 0; foreach (var t in Teile) { if (t.Von > n.T + 1e-6) break; if (t.K == n.K) r = t.Proben; } return r; } // Versatz einer geteilten Aufnahme
    void Vorn(SEr n) { mitten[n.K] = n.Schnitt; k.Formen(n.K, 34, n.Schnitt ? 3200 : 0); Versetze(n.K, Grund(n)); }
    Teil[] kanaeleVon; int[] meine; void Folge(double p) {
        var l = Teile; if (l.Length == 0) return; Array.Clear(zuletzt, 0, Bis_); foreach (var t in l) { if (t.Von >= p - 1e-9) break; zuletzt[t.K] = t; }
        if (l != kanaeleVon) { kanaeleVon = l; meine = l.Select(t => t.K).Distinct().ToArray(); } foreach (int c in meine) { var t = zuletzt[c]; if (t == null || Spuren == null || t.Spur >= Spuren.Count) continue; var sp = Gefahren(c, Spuren[t.Spur], t, p); if (t.Geteilt && gesetzt[c] != t.Fein) { gesetzt[c] = t.Fein; Studio.Stelle(k, c, sp, t); Unklar(c); }
            if (t.Proben != versatz[c] && !mitten[c]) Versetze(c, t.Proben);
            double x = sp.Wert(p); if (t.Fein != null) { if (t.Fein.Ein > .01) x *= Math.Max(0, Math.Min(1, (p - t.BVon) / t.Fein.Ein)); if (t.Fein.Aus > .01) x *= Math.Max(0, Math.Min(1, (t.BBis - p) / t.Fein.Aus)); } double trocken = 1; Effekte(c, sp, t, p, ref x, ref trocken); trocken *= Atme(sp, t.Fein, p); int v = Pegel(x * trocken), ve = Pegel(x); if (v != pegel[c]) { pegel[c] = v; k.Regler(c, 11, v); } if (ve != pegelEcho[c]) { pegelEcho[c] = ve; k.Regler(c + Studio.EchoAb, 11, ve); } } }
    static int Pegel(double x) { return (int)Math.Round(127 * Math.Sqrt(Math.Max(0, Math.Min(1, x)))); }
}

partial class Studio {
    // ---------- Kanäle ----------
    static string Schluessel(Baustein b, Instrument i) { var s = Schluessel(b.Spur, i); return b.Fein == null || !b.Fein.Eigen ? s : s + "|#" + b.Fein.Siegel; }
    static string Grund(string s) { int p = s.IndexOf("|#"); return p < 0 ? s : s.Substring(0, p); }
    internal static void Stelle(Klang k, int kan, StudioSpur s, Teil t) { Effekte(k, kan, s, t.Mit, t.Fein); }
    public int KanaeleBelegt { get { return kanal.Values.Distinct().Count(); } } public int KanaeleGeteilt { get { return kanal.Count - KanaeleBelegt; } }
    void Verteile() {
        var brauche = new Dictionary<string, Baustein>(); foreach (var b in Bausteine) { var i = Klingt(b); if (i.Datei != null) { var s = Schluessel(b, i); if (!brauche.ContainsKey(s)) brauche[s] = b; } }
        // Nur an einem Regler gedreht: Der Baustein behält seinen Kanal, dann ist die Änderung sofort zu hören
        foreach (var x in brauche) { var b = x.Value; int c; if (b.Kanal != null && b.Kanal != x.Key && !kanal.ContainsKey(x.Key) && !brauche.ContainsKey(b.Kanal) && Grund(b.Kanal) == Grund(x.Key) && kanal.TryGetValue(b.Kanal, out c) && kanal.Values.Count(y => y == c) == 1) { kanal.Remove(b.Kanal); kanal[x.Key] = c; } }
        var vorher = Vorgaenger(brauche); foreach (var x in brauche) x.Value.Kanal = x.Key; Action<string> los = x => { int alt = kanal[x]; kanal.Remove(x); if (kanal.ContainsValue(alt)) return; lock (schloss) Stille(y => y == alt || y == alt + EchoAb); bereit[alt] = bereit[alt + EchoAb] = false; }; Ausmustern(brauche, los);
        bool eng = kanal.Values.Distinct().Count() < kanal.Count; if (eng || brauche.Keys.Any(x => !kanal.ContainsKey(x)) && kanal.Count + brauche.Keys.Count(x => !kanal.ContainsKey(x)) > Kanaele * 2 / 3) foreach (var x in kanal.Keys.Where(x => !brauche.ContainsKey(x)).ToList()) los(x);
        if (eng) { int platz = Kanaele - kanal.Values.Distinct().Count(); foreach (var x in kanal.Where(x => x.Key.Contains("|#") && kanal.Any(y => y.Value == x.Value && y.Key != x.Key)).Select(x => x.Key).Take(platz).ToList()) kanal.Remove(x); }
        foreach (var x in brauche.Where(x => !kanal.ContainsKey(x.Key)).OrderBy(x => x.Key.Contains("|#") ? 1 : 0).ToList()) {
            var i = Klingt(x.Value); int frei = Frei(kanal); if (frei < 0) { var g = Grund(x.Key); var gleich = kanal.Keys.FirstOrDefault(y => Grund(y) == g); if (gleich != null) { kanal[x.Key] = kanal[gleich]; continue; } // teilen
                foreach (var y in kanal.Keys.Where(y => y.Contains("|#")).ToList()) { var gy = Grund(y); int c = kanal[y]; var andere = kanal.Keys.FirstOrDefault(z => z != y && Grund(z) == gy && kanal[z] != c); if (andere == null) continue; int neu = kanal[andere]; los(y); kanal[y] = neu; frei = Frei(kanal); if (frei >= 0) break; } } // ein Instrument geht vor, Feinheiten rücken zusammen
            if (frei < 0) { kanal[x.Key] = ErsterKanal; continue; } kanal[x.Key] = frei; Lade(frei, i, x.Value); } Umleiten(vorher); }
    static int Frei(Dictionary<string, int> k) { for (int i = ErsterKanal; i < ErsterKanal + Kanaele; i++) if (!k.ContainsValue(i)) return i; return -1; }
    // Dieselbe Aufteilung für die Musikdatei, dort immer frisch
    static Dictionary<string, int> VerteileFest(Studio s) { var r = new Dictionary<string, int>(); foreach (var x in s.Bausteine.Where(b => s.Klingt(b).Datei != null).Select(b => Schluessel(b, s.Klingt(b))).Distinct().OrderBy(x => x.Contains("|#") ? 1 : 0)) { int f = Frei(r); if (f < 0) { var g = Grund(x); var gleich = r.Keys.FirstOrDefault(y => Grund(y) == g); f = gleich == null ? ErsterKanal + Kanaele - 1 : r[gleich]; } r[x] = f; } return r; }
    Teil[] Abschnitte(Dictionary<string, int> k) {
        var l = new List<Teil>(); foreach (var b in Bausteine) { var i = Klingt(b); int c; if (i.Datei == null || !k.TryGetValue(Schluessel(b, i), out c)) continue; var t = new Teil { Von = b.Start, Bis = b.Ende, K = c, Spur = b.Spur, Fein = b.Fein, Mit = i, Geteilt = k.Values.Count(x => x == c) > 1 }; if (Wellenklang.Leicht(b)) t.Proben = Wellenklang.Proben(b, i, bpm, KlangDatei.Rate(i.Datei), Zug(b)); else if (b.Fein != null && b.Fein.Ab > 0 && Fein.Aufnahme(b.M)) { int ton = b.M.Noten.Count > 0 ? b.M.Noten[0].M : 60; t.Proben = (int)(b.Fein.Ab % b.M.Lang * 60 / bpm * KlangDatei.Rate(i.Datei) * Math.Pow(2, (Stufe(ton, b.Stufen) - ton) / 12.0)); } l.Add(t); t.B = b; t.BVon = b.Start; t.BBis = b.Ende;
            if (b.Fein != null && b.Fein.Effekte != null && Fein.Aufnahme(b.M)) foreach (var x in FeinToene(b, i, c)) if (!x.Fahne) l.Add(new Teil { Von = x.T, Bis = b.Ende, BVon = b.Start, BBis = b.Ende, B = b, K = c, Spur = b.Spur, Fein = b.Fein, Mit = i, Geteilt = t.Geteilt, Schnitt = x.Schnitt, Proben = t.Proben + (int)(x.Rein * 60 / bpm * KlangDatei.Rate(i.Datei) * x.Zug) }); } return l.OrderBy(t => t.Von).ToArray(); }
    // Regler einer Spur und Feinheiten auf alle Kanäle legen
    void RegleAlle() { lock (schloss) { foreach (var g in Bausteine.Select(b => new { b, i = Klingt(b) }).Where(x => x.i.Datei != null).GroupBy(x => Schluessel(x.b, x.i))) { int c; if (!kanal.TryGetValue(g.Key, out c)) continue; Vergessen(c); var x = g.First(); if (bereit[c] && x.b.Spur < Spuren.Count) Effekte(k, c, Spuren[x.b.Spur], x.i, x.b.Fein); } } }
    static double Zug(Baustein b) { int ton = b.M.Noten.Count > 0 ? b.M.Noten[0].M : 60; return Math.Pow(2, (Stufe(ton, b.Stufen) - ton) / 12.0); }
    void TempoFolgt() { if (Bausteine.Any(b => b.Fein != null && (b.Fein.Ab > 0 || b.Fein.Effekte != null) && b.M.IstKlang)) { var t = Abschnitte(kanal); lauf.Teile = t; if (live != null) live.Teilen(t); } }

    // ---------- Töne ----------
    Instrument FeinInstrument(Baustein b, Instrument i) { var f = b.Fein; if (f == null) return i; if (f.Mit != null && !b.M.IstKlang) i = f.Mit; return f.Rueck && Fein.Aufnahme(b.M) ? KlangDatei.Rueckwaerts(i) : i; }
    IEnumerable<SEr> FeinToene(Baustein b, Instrument i, int kan) {
        var f = b.Fein; if (f == null) return Toene(b.M, i, b.Start, b.Lang, b.Stufen, kan, b.Spur); int nr = 0; var fertig = Toene(f.Forme(b.M), i, b.Start, b.Lang, b.Stufen, kan, b.Spur).Select(x => { x.Fein = f; if (f.Zufall >= .005) { nr++; x.V = (int)Math.Max(12, Math.Min(127, x.V * (1 + Fein.Wurf(f.Wuerfel, nr * 2) * .38 * f.Zufall))); x.T = Math.Max(b.Start, Math.Min(b.Ende - .06, x.T + Fein.Wurf(f.Wuerfel, nr * 2 + 1) * .075 * f.Zufall)); } return x; }).ToList(); if (Wellenklang.Leicht(b)) fertig = Wellenklang.Ruecke(b, fertig, bpm); return f.Effekte == null ? fertig : Effekttoene(b, i, fertig.OrderBy(x => x.T).ToList()); }
    // Diesen Baustein allein hören, so wie er an seinem Platz klingt. Pausen davor und dahinter fallen weg, sonst wartet man auf den ersten Ton
    public void HoereBaustein(Baustein b, double ab = -1) { // ab: erst ab diesem Schlag im Song
        Los(); var i = Klingt(b); if (i.Datei == null || b.Spur >= Spuren.Count) return; double von = b.Start, bis = b.Ende; var sp = Spuren[b.Spur].Kopie(); sp.Stumm = false; sp.Kurve = null; var f = b.Fein; probeMit = null; bereit[Probekanal] = false;
        Hinten(() => { foreach (int c in new[] { Probekanal, Probekanal + EchoAb }) { k.WaehleAuf(c, i, 1); Masse(c, i); bereit[c] = true; } lock (schloss) probe.Frisch(Probekanal); Effekte(k, Probekanal, sp, i, f); lock (schloss) probe.Vergiss(Probekanal); });
        var toene = FeinToene(b, i, Probekanal).Select(x => { x.Spur = 0; return x; }).OrderBy(x => x.T).ToArray(); var teil = Abschnitte(new Dictionary<string, int> { { Schluessel(b, i), Probekanal } }).Where(t => t.B == b).ToArray(); foreach (var t in teil) t.Spur = 0;
        if (ab >= b.Start && ab < b.Ende) von = ab; else if (toene.Length > 0) { von = Math.Max(von, Math.Floor(toene[0].T * 4 + 1e-6) / 4); bis = Math.Min(bis, Math.Max(von + 1, Math.Ceiling(toene.Max(x => x.T + x.D) * 4 - 1e-6) / 4)); } bis = Math.Min(bis, von + 16); toene = toene.Where(x => x.T < bis - 1e-6).ToArray();
        lock (schloss) { probeFolgt = false; probe.Still(); probe.Spuren = new List<StudioSpur> { sp }; probe.Teile = teil; probe.F = toene; probe.Von = von; probe.Bis = bis; probe.Kreis = false; probeWill = true; probeAn = false; Probe = b.M; solo = b; } }
    // Danach wieder ein gewöhnliches Muster: alles Besondere zurück auf Anfang
    void ProbeSchlicht() { lock (schloss) probe.Frisch(Probekanal); Effekte(k, Probekanal, new StudioSpur { Laut = .8, Hall = 0 }, probeMit ?? new Instrument()); }

    // ---------- Umbauen ----------
    public Baustein Zweiter(Baustein b) { return new Baustein { M = b.M, Spur = b.Spur, Start = b.Start, Lang = b.Lang, Stufen = b.Stufen, Fein = b.Fein }; }
    // Teilt an einer Stelle. Der hintere Teil spielt da weiter, wo der vordere aufhört
    public Baustein Teile(Baustein b, double t, bool immer = false, List<Baustein> wohin = null) { wohin = wohin ?? Bausteine;
        if (!immer && !Teilbar(b, t)) return null; var n = Zweiter(b); double ende = b.Ende, tempo = b.Fein == null ? 1 : b.Fein.Tempo; bool am = Fein.Aufnahme(b.M); if (am) tempo = 1; double ab = ((t - b.Start) * tempo + (b.Fein == null ? 0 : b.Fein.Ab)) % b.M.Lang; if (ab < 1e-6 || b.M.Lang - ab < 1e-6) ab = 0;
        var ef = b.Fein == null ? null : b.Fein.Effekte; double vorn = t - b.Start, ganz = b.Lang; b.Lang = vorn; b.Fein = Fein.Neu(b.Fein, f => { f.Aus = 0; f.Effekte = Effekt.Ausschnitt(ef, 0, vorn); }); n.Start = t; n.Lang = ende - t; n.Fein = Fein.Neu(n.Fein, f => { f.Ein = 0; f.Ab = ab; f.Effekte = Effekt.Ausschnitt(ef, vorn, ganz); }); wohin.Add(n);
        if (am && ab > 0 && n.Lang > b.M.Lang - ab + .01) { double rest = b.M.Lang - ab; if (n.Lang - rest < Kleinstes - 1e-6) return n; if (rest < Kleinstes - 1e-6) { n.Start += rest; n.Lang -= rest; n.Fein = Fein.Neu(n.Fein, f => { f.Ab = 0; f.Effekte = Effekt.Ausschnitt(ef, vorn + rest, ganz); }); return n; } /* ein Fetzen kürzer als ein Sechzehntel bleibt still */ var d = Zweiter(n); d.Start = t + rest; d.Lang = n.Lang - rest; d.Fein = Fein.Neu(d.Fein, f => { f.Ab = 0; f.Effekte = Effekt.Ausschnitt(ef, vorn + rest, ganz); }); n.Lang = rest; n.Fein = Fein.Neu(n.Fein, f => { f.Aus = 0; f.Effekte = Effekt.Ausschnitt(ef, vorn, vorn + rest); }); wohin.Add(d); } return n; } // eine Aufnahme beginnt danach wieder von vorn
    public const double Kleinstes = .25; public static bool Teilbar(Baustein b, double t) { return t >= b.Start + Kleinstes - 1e-6 && t <= b.Ende - Kleinstes + 1e-6; }
    // An einer Taktgrenze muss geschnitten werden. Wird ein Stück dabei kürzer als ein Sechzehntel, fällt es weg
    void Schneide(double g) { foreach (var b in Bausteine.ToList()) if (b.Start < g - 1e-6 && b.Ende > g + 1e-6) { var n = Teile(b, g, true); foreach (var x in new[] { b, n }) if (x.Lang < Kleinstes - 1e-6) Bausteine.Remove(x); } }
    public void SpurDoppelt(int nr) { if (Spuren.Count >= MaxSpuren) return; lock (schloss) { foreach (var b in Bausteine) if (b.Spur > nr) b.Spur++; Spuren.Insert(nr + 1, Spuren[nr].Kopie()); foreach (var b in Bausteine.Where(b => b.Spur == nr).ToList()) { var n = Zweiter(b); n.Spur = nr + 1; Bausteine.Add(n); } SpurRueckt(nr + 1, 1); Stille(); } Neu(); }
    public bool SoloAn(int nr) { return Spuren[nr].Solo && Spuren.Where((s, i) => i != nr).All(s => !s.Solo); }
    public void NurDiese(int nr) { bool an = SoloAn(nr); for (int i = 0; i < Spuren.Count; i++) if (i != nr && Spuren[i].Solo) SetzeSolo(i, false); SetzeSolo(nr, !an); }
    // Ein Takt dazu oder weg: Alles dahinter rückt mit, auch Akkorde und Verläufe
    public bool TaktDazu(int takt) { double t = takt * Takt; if (Math.Max(Ende, Gesamt * Takt) + Takt > MaxLang) return false; Schneide(t); TeilTakt(takt, 1); foreach (var b in Bausteine) if (b.Start >= t - 1e-6) b.Start += Takt; for (int i = MaxTakte - 1; i > takt; i--) Harmonie[i] = Harmonie[i - 1]; foreach (var s in Spuren) if (s.Kurve != null) s.Kurve = s.Kurve.Select(p => p[0] >= t && p[0] > 0 ? new[] { Math.Min(MaxLang, p[0] + Takt), p[1] } : p).ToArray(); foreach (var s in Spuren) s.FahrtJe((was, k) => k.Select(p => p[0] >= t && p[0] > 0 ? new[] { Math.Min(MaxLang, p[0] + Takt), p[1] } : p).ToArray()); Neu(); return true; }
    public void TaktWeg(int takt) { double t = takt * Takt; Schneide(t); Schneide(t + Takt); TeilTakt(takt, -1); Bausteine.RemoveAll(b => b.Start >= t - 1e-6 && b.Start < t + Takt - 1e-6); foreach (var b in Bausteine) if (b.Start >= t + Takt - 1e-6) b.Start -= Takt; for (int i = takt; i < MaxTakte - 1; i++) Harmonie[i] = Harmonie[i + 1]; foreach (var s in Spuren) if (s.Kurve != null) s.Kurve = s.Kurve.Where(p => p[0] < t || p[0] >= t + Takt).Select(p => p[0] < t ? p : new[] { p[0] - Takt, p[1] }).ToArray(); foreach (var s in Spuren) s.FahrtJe((was, k) => k.Where(p => p[0] < t || p[0] >= t + Takt).Select(p => p[0] < t ? p : new[] { p[0] - Takt, p[1] }).ToArray()); Neu(); }

    // ---------- Speichern: eigene Zeilen, nur wenn es etwas zu sagen gibt. Ältere Fassungen überlesen sie ----------
    void SpurenText(StringBuilder r) { for (int i = 0; i < Spuren.Count; i++) { var s = Spuren[i]; if (!string.IsNullOrEmpty(s.Name)) r.AppendLine("spurname|" + i + "|" + Rein(s.Name)); if (s.Kurve != null && s.Kurve.Length > 0) r.AppendLine("kurve|" + i + "|" + string.Join("|", s.Kurve.Select(p => Z(p[0]) + ":" + Z(p[1])).ToArray())); } FahrtText(r); }
    static void FeinText(StringBuilder r, Baustein b) { if (b.Fein != null) r.AppendLine(b.Fein.Text(Wie)); }
    void FeinLies(string[] t, List<StudioSpur> sp, List<Baustein> bl) {
        if (t[0] == "fein") { if (bl.Count == 0) throw new FormatException(); bl[bl.Count - 1].Fein = Fein.Lies(t, Finde); return; } if (t[0] == "regler") { sp[(int)Z(t[1], 0, sp.Count - 1)].ReglerLies(t); return; } if (t[0] == "fahrt") { FahrtLies(t, sp[(int)Z(t[1], 0, sp.Count - 1)]); return; } if (t[0] != "kurve" && t[0] != "spurname") return; var s = sp[(int)Z(t[1], 0, sp.Count - 1)]; if (t[0] == "spurname") { s.Name = t[2] == "" ? null : t[2]; return; }
        s.Kurve = t.Skip(2).Select(x => x.Split(':')).Select(x => new[] { Z(x[0], 0, MaxLang), Z(x[1], 0, 1) }).OrderBy(x => x[0]).Take(400).ToArray(); if (s.Kurve.Length == 0) s.Kurve = null; }
}

// Liest aus einer kleinen Klangdatei (SoundFont) die Abtastrate und dreht sie um
static class KlangDatei {
    static readonly Dictionary<string, int> raten = new Dictionary<string, int>(); static readonly Dictionary<string, Instrument> gedreht = new Dictionary<string, Instrument>(); static int nr;
    static void Suche(byte[] b, int von, int bis, Action<string, int, int> da) { for (long p = von; p + 8 <= bis; ) { int q = (int)p; var id = Encoding.ASCII.GetString(b, q, 4); long n = BitConverter.ToUInt32(b, q + 4); int ende = (int)Math.Min(bis, q + 8 + n); if (id == "LIST" || id == "RIFF") Suche(b, q + 12, ende, da); else da(id, q + 8, ende); p += 8 + n + (n & 1); } }
    public static int Rate(string datei) { lock (raten) { int r; if (raten.TryGetValue(datei, out r)) return r; r = 44100; try { if (new FileInfo(datei).Length < 40000000) { var b = File.ReadAllBytes(datei); Suche(b, 0, b.Length, (id, von, bis) => { if (id == "shdr" && bis - von >= 46) r = BitConverter.ToInt32(b, von + 36); }); } } catch (IOException) { } return raten[datei] = r; } }
    public static void Merke(string datei, int rate) { lock (raten) raten[datei] = rate; }
    public static Instrument Rueckwaerts(Instrument i) {
        if (i.Datei == null) return i; lock (raten) { Instrument r; if (gedreht.TryGetValue(i.Datei, out r)) return r; r = i; try { if (Klein.Gross(i.Datei) < 40000000) { var b = Klein.Bytes(i.Datei); int ton = -1; var stuecke = new List<int[]>(); Suche(b, 0, b.Length, (id, von, bis) => { if (id == "smpl") ton = von; else if (id == "shdr") for (int p = von; p + 92 <= bis; p += 46) stuecke.Add(new[] { BitConverter.ToInt32(b, p + 20), BitConverter.ToInt32(b, p + 24) }); });
            if (ton >= 0) { foreach (var s in stuecke) for (int a = ton + 2 * s[0], e = ton + 2 * s[1] - 2; a < e; a += 2, e -= 2) { byte x = b[a], y = b[a + 1]; b[a] = b[e]; b[a + 1] = b[e + 1]; b[e] = x; b[e + 1] = y; } var f = Path.Combine(EigeneKlaenge.Werk, "r" + ++nr + ".sf2"); File.WriteAllBytes(f, b); r = new Instrument { Gruppe = i.Gruppe, Name = i.Name, Symbol = i.Symbol, Datei = f, Bank = i.Bank, Programm = i.Programm, Lage = i.Lage, Pegel = i.Pegel, Klingend = i.Klingend, Reihe = i.Reihe }; } } } catch (IOException) { } return gedreht[i.Datei] = r; } }
}
}
