// Kluntjes, Onnos Laden und was ihm gehört. Alles nur mit erspielten Kluntjes, nie mit echtem Geld.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
class Angebot { public readonly List<Stueck> Neu = new List<Stueck>(), Heute = new List<Stueck>(), Woche = new List<Stueck>(); public readonly List<SaisonRegal> Saison = new List<SaisonRegal>(); public IEnumerable<Stueck> Alle { get { return Neu.Concat(Heute).Concat(Woche).Concat(Saison.SelectMany(x => x.Da)); } } }
class SaisonRegal { public string Titel; public int Tage; /* nach heute noch */ public readonly List<Stueck> Da = new List<Stueck>(); }
class Witzpaket { public string Id, Name, Text, Farbe; public int Preis; public string[] Dateien; public bool Da { get { return Stand.Hole("hab:" + Id + ":0") > 0; } }
    public static readonly Witzpaket[] Alle = { new Witzpaket { Id = "witze-schlecht", Name = "Schlechte Ostfriesenwitze", Text = "Vor denen hat Oma immer gewarnt.", Preis = 60, Farbe = "#B98A5A", Dateien = new[] { "witze-schlecht" } }, new Witzpaket { Id = "witze-okay", Name = "Okaye Ostfriesenwitze", Text = "Drei von vier Schafen haben gelächelt.", Preis = 120, Farbe = "#5CC8D7", Dateien = new[] { "witze-okay" } }, new Witzpaket { Id = "witze-gut", Name = "“Gute” Ostfriesenwitze", Text = "Behauptet Onno. Ohne Gewähr.", Preis = 200, Farbe = "#FFC857", Dateien = new[] { "witze-gut", "witze-gut2" } } }; }
static class Laden {
    static readonly DateTime anfang = new DateTime(2026, 12, 21); // ein Montag
    public static int TagNr(DateTime d) { return (d.Date - anfang).Days; } public static int WocheNr(DateTime d) { return (int)Math.Floor(TagNr(d) / 7.0); }
    public static uint Streu(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } h ^= h >> 13; h *= 1540483477; return h ^ h >> 15; }
    public static int Mod(int a, int b) { return b == 0 ? 0 : (a % b + b) % b; }

    // ---------- Kluntjes ----------
    public static Action<int> Klimper; public static int Geld { get { return Stand.Hole("muenzen"); } }
    public static int Topf; /* seit der letzten Anzeige verdient */ public static int Verdiene(int n) { if (n <= 0) return 0; Topf += n; Stand.Setze("muenzen", Geld + n); Stand.Setze("muenzen:alle", Stand.Hole("muenzen:alle") + n); if (Klimper != null) Klimper(n); return n; }
    // Dasselbe am selben Tag bringt jedes Mal weniger, damit sich Abwechslung lohnt
    public static int Verdiene(string was, int n) { string k = "mz:" + was; int tag = TagNr(DateTime.Now) + 1, v = Stand.Hole(k), mal = v / 100 == tag ? v % 100 : 0; Stand.Setze(k, tag * 100 + Math.Min(99, mal + 1)); return Verdiene(mal == 0 ? n : mal == 1 ? (n + 1) / 2 : mal < 5 ? Math.Max(1, n >> mal) : 0); }
    public static bool KisteDa { get { return Stand.Hole("kiste") != TagNr(DateTime.Now) + 1 && Stand.Hole("tag:" + DateTime.Now.ToString("yyyy-MM-dd")) > 0; } }
    public static int KisteAuf() { if (!KisteDa) return 0; int t = TagNr(DateTime.Now) + 1; Stand.Setze("kiste", t); return Verdiene(10 + (int)(Streu("kiste" + t) % 5) * 5); }

    // ---------- Besitz ----------
    static int Seit(string key) { return Stand.Hole("hab:" + key); }
    public static bool Hat(Stueck s) { return s.Preis == 0 || Seit(s.Key) > 0; }
    public static bool Kauf(string key, int preis) { if (Geld < preis || Seit(key) > 0) return false; Stand.Setze("muenzen", Geld - preis); Stand.Setze("hab:" + key, Math.Max(1, TagNr(DateTime.Now) + 10)); if (Klimper != null) Klimper(-preis); return true; }
    // Zum Vorführen: Wer im Konto als Admin eingetragen ist, hat alles. Jeder Start füllt auf, was inzwischen dazugekommen ist. Verdientes und Möbel, die schon stehen, bleiben, wie sie sind
    public static readonly string[] Spiele = { "fang", "huhn", "deich", "rennen", "flug", "krabben" };
    public static bool AllesDa() {
        bool neu = Stand.Hole("alles") == 0; Action<string> hab = k => { if (Seit(k) == 0) Stand.Setze("hab:" + k, 1); }; foreach (var d in Ding.Alle.Where(x => x.Preis > 0)) for (int i = 0; i < d.Paletten.Count; i++) hab(new Stueck { D = d, F_ = i }.Key);
        foreach (var s in OnnoStimme.Alle.Where(x => x.Preis > 0)) hab(s.Id); foreach (var w in Witzpaket.Alle) hab(w.Id + ":0"); foreach (var s in Spiele) hab("spiel-" + s + ":0");
        if (Stand.Hole("zimmer") < Zimmer.Hoechstens - 1) Stand.Setze("zimmer", Zimmer.Hoechstens - 1); if (Zimmer.Schuld > 0) Stand.Setze("kredit", 0); if (Geld < 9999) Stand.Setze("muenzen", 9999); if (neu) Stand.Setze("alles", 1); return neu; }
    public static IEnumerable<Stueck> Besitz(params string[] plaetze) { foreach (var d in Ding.Alle) if (plaetze.Contains(d.Platz) && !(d.Id == "spielautomat" && Spielzeit.Aus)) for (int i = 0; i < d.Paletten.Count; i++) { var s = new Stueck { D = d, F_ = i }; if (Hat(s)) yield return s; } foreach (var k in Gesetzt("hab:").Where(x => x.Contains(":" + "10"))) { var s = Stueck.Aus(k); if (s != null && s.F_ >= Ding.Bunt && plaetze.Contains(s.D.Platz)) yield return s; } }
    static IEnumerable<string> Gesetzt(string anfang) { return Stand.Alle(anfang).Where(x => x.Value > 0).Select(x => x.Key.Substring(anfang.Length)).ToArray(); }
    public static Stueck An(string platz) { platz = Zimmer.Platz(platz); foreach (var k in Gesetzt("an:" + platz + ":")) { var s = Stueck.Aus(k); if (s != null) return s; } return null; }
    public static void Zieh(string platz, Stueck s) { platz = Zimmer.Platz(platz); foreach (var k in Gesetzt("an:" + platz + ":")) Stand.Setze("an:" + platz + ":" + k, 0); if (s == null) return; Stand.Setze("an:" + platz + ":" + s.Key, 1); if (s.D.Stirn) Zieh("hut", null); if (platz == "hut") StirnRaeumen(); }
    // Eine Brille auf der Stirn macht dem Hut Platz. Eigene Methode, denn verdiente Hüte sind kein Stück aus dem Laden
    public static void StirnRaeumen() { var b = An("brille"); if (b != null && b.D.Stirn) Zieh("brille", null); }
    public static Stueck Raum(string platz) { return An(platz) ?? (platz == "draussen" ? null : Besitz(platz).FirstOrDefault(x => x.D.Preis == 0)); }

    // ---------- Angebot ----------
    static List<Ding> Gemischt(IEnumerable<Ding> l, string salz) { return l.OrderBy(x => Streu(salz + x.Id)).ToList(); }
    // Alle Kleidungsstücke in fester Folge: erst jede Form einmal, dann die weiteren Farben
    static List<Stueck> folge; static List<Stueck> Folge { get { if (folge != null) return folge; var l = Gemischt(Ding.Alle.Where(x => x.IstKleid && x.Saison == "" && !x.Woche && x.Preis > 0), "f"); folge = new List<Stueck>(); for (int r = 0; r < 4; r++) foreach (var d in l) if (r < d.Paletten.Count) folge.Add(new Stueck { D = d, F_ = (int)((Streu(d.Id) + r) % d.Paletten.Count) }); return folge; } }
    const int Stamm = 36; // die ersten Stücke der Folge gelten vom ersten Tag an als bekannt
    public static int Vorrat { get { return Folge.Count - Stamm; } }
    static List<Stueck> Zieh(List<Stueck> aus, int n, string salz, int tag, HashSet<string> weg, bool verschieden) {
        var l = new List<Stueck>(); var plaetze = new HashSet<string>(); foreach (var s in aus.OrderBy(x => { int q = Seit(x.Key); return q > 0 && q < tag + 10 ? 1 : 0; }).ThenBy(x => Streu(salz + tag + x.Key))) { if (l.Count >= n) break; if (weg.Contains(s.D.Id) || verschieden && !plaetze.Add(s.D.Platz)) continue; weg.Add(s.D.Id); l.Add(s); } return l; }
    static List<Stueck> Bunt(IEnumerable<Ding> l) { return l.SelectMany(d => Enumerable.Range(0, d.Paletten.Count).Select(i => new Stueck { D = d, F_ = i })).ToList(); }
    static Stueck Rundum(List<Ding> l, int nr) { if (l.Count == 0) return null; int i = Mod(nr, l.Count), r = Math.Abs((int)Math.Floor(nr / (double)l.Count)); return new Stueck { D = l[i], F_ = r % l[i].Paletten.Count }; }
    public static Angebot Am(DateTime d) {
        var a = new Angebot(); int t = TagNr(d), w = WocheNr(d); var weg = new HashSet<string>(); var f = Folge; if (f.Count == 0) return a;
        int frei = Math.Max(1, f.Count - Stamm); var neu = f[Math.Min(f.Count - 1, Math.Min(Stamm, f.Count - 1) + Mod(t, frei))]; a.Neu.Add(neu); weg.Add(neu.D.Id);
        int bekannt = Math.Min(f.Count, Stamm + (t >= frei ? frei : Math.Max(0, t))); a.Heute.AddRange(Zieh(f.Take(bekannt).ToList(), 4, "h", t, weg, true));
        a.Heute.AddRange(Zieh(Bunt(Ding.Alle.Where(x => x.IstMoebel && x.Id != "spielautomat" && x.Saison == "" && !x.Woche && x.Preis > 0)), 2, "m", t, weg, true));
        var wk = Gemischt(Ding.Alle.Where(x => x.IstKleid && x.Woche && x.Saison == ""), "w"); for (int i = 0; i < 2; i++) { var s = Rundum(wk, w * 2 + i); if (s != null) a.Woche.Add(s); }
        foreach (var s in new[] { Rundum(Gemischt(Ding.Alle.Where(x => x.Platz == "draussen" && x.Saison == "" && x.Preis > 0), "d"), w), Rundum(Gemischt(Ding.Alle.Where(x => (x.Platz == "tapete" || x.Platz == "diele") && x.Saison == "" && x.Preis > 0), "t"), w), Rundum(Gemischt(Ding.Alle.Where(x => x.IstMoebel && x.Woche && x.Saison == "" && x.Preis > 0), "p"), w) }) if (s != null) a.Woche.Add(s);
        var jetzt = Saison_.Alle.Where(x => x.Ist(d)).ToList(); foreach (var z in jetzt) { var l = Gemischt(Ding.Alle.Where(x => x.Saison == z.Name && x.Preis > 0), "s"); int n = Math.Min(l.Count, jetzt.Count > 1 ? 3 : 4); var r = new SaisonRegal { Titel = z.Titel }; while (r.Tage < 99 && z.Ist(d.AddDays(r.Tage + 1))) r.Tage++; for (int i = 0; i < n; i++) r.Da.Add(Rundum(l, t * n + i)); a.Saison.Add(r); }
        return a; }
}
}
