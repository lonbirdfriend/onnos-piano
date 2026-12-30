// Neue Teile aus vorhandenem Material: „Mach einen Song draus“, „So behalten“, Mitschreiben und das Holen aus anderen Songs. Dazu die Rollen der Spuren und „Was fehlt noch?“
// Alles geht durch dieselbe Partitur: Je Takt steht da, welcher Akkord gilt und welche Spur welchen Takt aus welchem Stoff spielt. Setze macht daraus echte Bausteine
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
// Laenge in Takten, wenn das Material es hergibt. Die letzte Zeile bekommt noch einen Takt mit einem gemeinsamen Schlusston
class Songform {
    public string Id; string name, satz; public string Name { get { return Spr.T(name); } } public string Satz { get { return Spr.T(satz); } } internal string[] Plan; public int Takte { get { return Plan.Sum(x => int.Parse(x.Split(':')[1])) + 1; } }
    public static readonly Songform[] Alle = {
        new Songform { Id = "kurz", name = "Kurz", satz = "Eine gute Minute, zum Vorzeigen", Plan = new[] { "intro:4", "strophe:8", "refrain:8", "luft:4", "refrain:8", "schluss:4" } },
        new Songform { Id = "ganz", name = "Ganzer Song", satz = "Zwei Strophen, drei Refrains, einmal Luft holen", Plan = new[] { "intro:4", "strophe:8", "refrain:8", "strophe2:8", "refrain:8", "luft:8", "refrain:16", "schluss:4" } },
        new Songform { Id = "tanz", name = "Zum Tanzen", satz = "Baut sich langsam auf, macht Pause und kommt groß zurück", Plan = new[] { "aufbau:16", "refrain:16", "strophe2:8", "luft:8", "refrain:16", "abbau:8" } } };
}
class Vorschlag { public string Id, Name; } // ohnebass, nurakkorde, ohnebeat, pause
class Geholt { public readonly List<SongTeil> Teile = new List<SongTeil>(); public readonly List<string> Hinweise = new List<string>(); }
class Schritt { public string Id, Name, Rolle = ""; } // Id: anfang, spur, teil, song, fertig. Rolle nur bei spur: beat, bass, akkorde, melodie

partial class Studio {
    // Was eine Spur in einem Stück der Zeitleiste spielt, herausgeschnitten und von 0 an gezählt. Bleibt, wie es ist, auch wenn der Song sich ändert
    internal class Stoff { public int Spur, Takte; public List<Baustein> B; public double[][] K; public Dictionary<string, double[][]> F; public int[] H; } // K: Lautstärkelinie, F: Reglerfahrten
    internal struct Quelle { public Stoff S; public int Takt; public double Bis; public bool Zieht; } // Bis: so viele Schläge vom Takt, 0 = alle. Zieht: Festes auf den geltenden Akkord ziehen
    internal class Zeile { public int Akkord; public Quelle[] Q = new Quelle[MaxSpuren]; }

    internal Stoff Schnitt(int spur, int von, int takte, bool kopie = false) {
        double a = von * Takt, z = a + takte * Takt; var l = new List<Baustein>(); foreach (var b in Bausteine) if (b.Spur == spur && b.Start < z - 1e-6 && b.Ende > a + 1e-6) l.AddRange(Zugeschnitten(Zweiter(b), a, z)); foreach (var b in l) b.Start -= a;
        if (kopie) foreach (var g in l.GroupBy(b => b.M).ToList()) { var n = g.Key.Kopie(); n.Id = g.Key.Id; n.Sorte = g.Key.Sorte; n.Paket = g.Key.Paket; foreach (var b in g) b.M = n; }
        Dictionary<string, double[][]> f = null; if (spur < Spuren.Count && Spuren[spur].Fahrt != null) f = Spuren[spur].Fahrt.ToDictionary(x => x.Key, x => FahrtAus(new[] { new KurvStueck { Von = a, Lang = z - a, K = x.Value } }, double.NaN));
        return new Stoff { Spur = spur, Takte = takte, B = l, F = f, K = spur < Spuren.Count ? KurveAus(new[] { new KurvStueck { Von = a, Lang = z - a, K = Spuren[spur].Kurve } }) : null, H = Harmonie.Skip(von).Take(takte).ToArray() }; }
    // Nur was zwischen a und z liegt. b gehört schon dem Aufrufer
    List<Baustein> Zugeschnitten(Baustein b, double a, double z) {
        var l = new List<Baustein> { b }; foreach (double g in new[] { a, z }) foreach (var x in l.ToList()) if (x.Start < g - 1e-6 && x.Ende > g + 1e-6) Teile(x, g, true, l); l.RemoveAll(x => x.Lang < Kleinstes - 1e-6 || x.Start < a - 1e-6 || x.Start >= z - 1e-6); return l; }

    // ---------- Fest eingespielte Töne auf einen anderen Akkord ----------
    static bool FestesM(Muster m) { return !m.Folgt && !m.Beat && !m.IstKlang && m.Mit.Gruppe != "Trommeln"; }
    // Was lang ist, auf dem Schlag liegt oder zum alten Akkord gehörte, rückt auf den nächsten Ton des neuen. Kurze Durchgangstöne bleiben, sonst wird aus der Melodie eine Treppe. Ein tiefer Grundton bleibt Grundton
    internal static int Ziehe(int ton, int alt, int neu, double d, double t) {
        if (alt == neu || Drin(ton, neu)) return ton; double auf = Math.Abs(t - Math.Round(t)); if (d < .45 && auf > .02 && !Drin(ton, alt)) return ton;
        if (ton < 52 && ton % 12 == grund[alt] % 12) { int w = ((grund[neu] - ton) % 12 + 12) % 12; return w > 6 && ton + w - 12 >= 0 ? ton + w - 12 : ton + w; } for (int i = 1; i < 12; i++) { if (ton - i >= 0 && Drin(ton - i, neu)) return ton - i; if (Drin(ton + i, neu)) return ton + i; } return ton; }
    // Dasselbe als echter Baustein mit eigenen Noten. Rückt nichts, bleibt er, wie er ist
    Baustein Angepasst(Baustein b, Func<double, int> alt, Func<double, int> neu) {
        if (!FestesM(b.M)) return b; bool gleich = true; for (double t = 0; t < b.Lang - 1e-6; t += Takt) if (alt(b.Start + t) != neu(b.Start + t)) gleich = false; if (alt(b.Ende - .01) != neu(b.Ende - .01)) gleich = false; if (gleich) return b;
        var m = (b.Fein == null ? b.M : b.Fein.Forme(b.M)).Kopie(); m.Name = b.M.Name; if (b.Stufen != 0) foreach (var n in m.Noten) n.M = Stufe(n.M, b.Stufen); Ausrollen(m, b.Lang); m.Noten.RemoveAll(n => n.T >= b.Lang - 1e-6); bool anders = false; foreach (var n in m.Noten) { double t = b.Start + n.T; int x = Ziehe(n.M, alt(t), neu(t), n.D, t); if (x != n.M) { n.M = x; anders = true; } } if (!anders) return b;
        m.Noten = m.Noten.GroupBy(n => n.M + "|" + Z(n.T)).Select(g => g.OrderByDescending(n => n.D).First()).ToList(); if (m.Lang > b.Lang) m.Lang = Math.Max(.25, b.Lang); var r = Zweiter(b); r.M = m; r.Stufen = 0; r.Fein = Fein.Neu(b.Fein, f => { f.Ab = f.Dauer = 0; f.Tempo = 1; f.Rueck = false; }); return r; }

    // ---------- Partitur zu Bausteinen ----------
    List<Baustein> Setze(List<Zeile> z) {
        var alle = new List<Baustein>(); for (int s = 0; s < MaxSpuren; s++) foreach (var l in Laeufe(z, s)) {
            var q = z[l.Von].Q[s]; double von = q.Takt * Takt, um = l.Von * Takt - von, bis = von + (l.Takte - 1) * Takt + (z[l.Bis - 1].Q[s].Bis > 0 ? z[l.Bis - 1].Q[s].Bis : Takt); foreach (var a in q.S.B) { if (a.Start >= bis - 1e-6 || a.Ende <= von + 1e-6) continue; foreach (var x in Zugeschnitten(Zweiter(a), von, bis)) {
                x.Spur = s; x.Start += um; alle.Add(!q.Zieht ? x : Angepasst(x, t => q.S.H[Math.Max(0, Math.Min(q.S.H.Length - 1, (int)((t - um + 1e-6) / Takt)))], t => z[Math.Min(z.Count - 1, (int)((t + 1e-6) / Takt))].Akkord)); } } }
        var da = Bausteine.Select(b => b.M).Distinct().ToList(); foreach (var b in alle) b.M = Derselbe(b.M, da); return Verschmolzen(alle); }
    // Aufeinanderfolgende Takte aus demselben Stoff gehören zusammen
    static IEnumerable<Strecke> Laeufe(List<Zeile> z, int s) { for (int a = 0; a < z.Count; ) { var q = z[a].Q[s]; if (q.S == null) { a++; continue; } int e = a + 1; while (e < z.Count && z[e].Q[s].S == q.S && z[e].Q[s].Takt == q.Takt + e - a && z[e].Q[s].Zieht == q.Zieht && z[e - 1].Q[s].Bis <= 0) e++; yield return new Strecke(a, e - a); a = e; } }
    // Dasselbe Muster nicht zweimal in die Datei. Gleiche Kennung mit anderen Noten bekommt eine eigene
    static Muster Derselbe(Muster m, List<Muster> da) { foreach (var x in da) if (x == m || x.Id == m.Id && x.Art == m.Art && x.Mit == m.Mit && Bild(x) == Bild(m)) return x; foreach (var x in da) if (x.Mit == m.Mit && x.Art == m.Art && x.Name == m.Name && Bild(x) == Bild(m)) return x; if (da.Any(x => x.Id == m.Id)) { var n = m.Kopie(); n.Sorte = m.Sorte; m = n; } da.Add(m); return m; }
    // was: ein Regler statt der Lautstärke
    IEnumerable<KurvStueck> KurveVon(List<Zeile> z, int s, double ab, string was = null) {
        int p = 0; foreach (var l in Laeufe(z, s)) { if (l.Von > p) yield return new KurvStueck { Nach = ab + p * Takt, Lang = (l.Von - p) * Takt }; var q = z[l.Von].Q[s]; double[][] k = q.S.K; if (was != null && (q.S.F == null || !q.S.F.TryGetValue(was, out k))) k = null; yield return new KurvStueck { Nach = ab + l.Von * Takt, Von = q.Takt * Takt, Lang = l.Takte * Takt, K = k }; p = l.Bis; }
        if (p < z.Count) yield return new KurvStueck { Nach = ab + p * Takt, Lang = (z.Count - p) * Takt }; }
    // Hängt fertige Takte hinten an. Danach fehlen noch die Teile dazu
    void Haenge(List<Zeile> z) {
        int ab = Gesamt; var neu = Setze(z); foreach (var b in neu) b.Start += ab * Takt; Bausteine.AddRange(neu); for (int i = 0; i < z.Count; i++) Harmonie[ab + i] = z[i].Akkord; for (int i = ab + z.Count; i < MaxTakte; i++) Harmonie[i] = Harmonie[i - 4 < 0 ? 0 : i - 4];
        for (int s = 0; s < Spuren.Count; s++) { FahrtenVon(z, s, ab * Takt); var k = KurveVon(z, s, ab * Takt).ToList(); if (Spuren[s].Kurve == null && k.All(x => x.K == null)) continue; k.Insert(0, new KurvStueck { Lang = ab * Takt, K = Spuren[s].Kurve }); Spuren[s].Kurve = KurveAus(k); } }
    void FahrtenVon(List<Zeile> z, int s, double ab) { var x = Spuren[s]; var alt = x.Fahrt; foreach (var was in z.Select(y => y.Q[s].S).Where(y => y != null && y.F != null).SelectMany(y => y.F.Keys).Concat(alt == null ? new string[0] : alt.Keys.ToArray()).Distinct().ToList()) { var k = KurveVon(z, s, ab, was).ToList(); double[][] da = null; if (alt != null) alt.TryGetValue(was, out da); if (ab > 0) k.Insert(0, new KurvStueck { Lang = ab, K = da }); x.FahrtSetz(was, FahrtAus(k, x.Regler(was))); } }
    // Ein Teil, wie er in der Zeitleiste steht
    List<Zeile> Voll(SongTeil t) { var st = Enumerable.Range(0, Spuren.Count).Select(s => Schnitt(s, t.Von, t.Takte)).ToArray(); return Enumerable.Range(0, t.Takte).Select(i => { var z = new Zeile { Akkord = Harmonie[t.Von + i] }; for (int s = 0; s < st.Length; s++) if (st[s].B.Count > 0) z.Q[s] = new Quelle { S = st[s], Takt = i }; return z; }).ToList(); }
    bool HatWas(int spur, SongTeil t) { foreach (var b in Bausteine) if (b.Spur == spur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6) return true; return false; }

    // ---------- Rollen: was eine Spur im Song tut ----------
    static string RolleVon(Muster m) {
        if (m.IstKlang) return EigeneKlaenge.Meiner(m.Mit) ? "stimme" : "effekt"; if (m.Beat) { if (StudioPakete.Sorte(m) == "perk") return "perk"; return m.Noten.Any(n => n.M == 35 || n.M == 36 || n.M == 38 || n.M == 40) ? "beat" : "perk"; } if (m.Mit.Gruppe == "Trommeln") return "perk"; if (m.Art == "bass" || m.Art == "akkorde" || m.Art == "melodie") return m.Art;
        if (m.Noten.Count == 0) return ""; double je = m.Noten.Count / (double)m.Noten.Select(n => Math.Round(n.T * 8)).Distinct().Count(); var h = m.Noten.Select(n => n.M).OrderBy(x => x).ToArray(); return je >= 2.2 ? "akkorde" : h[h.Length / 2] < 52 ? "bass" : "melodie"; }
    public string Rolle(int spur) { var l = Bausteine.Where(b => b.Spur == spur).GroupBy(b => RolleVon(b.M)).Select(g => new { g.Key, L = g.Sum(b => b.Lang) }).Where(x => x.Key != "").OrderByDescending(x => x.L).ToList(); return l.Count == 0 ? "" : l[0].Key; } // beat, perk, bass, akkorde, melodie, stimme, effekt, "" = leer

    // ---------- „Mach einen Song draus“ ----------
    // Wer wann spielt. Karg anfangen, im Refrain sind alle da, vor dem letzten Refrain Luft
    class Besetzung {
        public List<int> Alle, Grund, Karg, Bett, Rhythmus; public int Mehr = -1; readonly Dictionary<int, string> r = new Dictionary<int, string>();
        // eigen: Spuren, die in der Strophe etwas anderes spielen als im Refrain. Eine Melodie davon gehört in die Strophe
        public Besetzung(Studio s, IEnumerable<int> spuren, Func<int, bool> eigen) {
            foreach (int i in spuren) r[i] = s.Rolle(i); Func<string, List<int>> von = x => r.Where(y => y.Value == x).Select(y => y.Key).ToList(); var beat = von("beat"); var perk = von("perk"); var bass = von("bass"); var akk = von("akkorde"); var stimme = von("stimme"); var mel = von("melodie"); var eff = von("effekt"); Alle = r.Keys.ToList(); int n = Alle.Count; Rhythmus = beat.Concat(perk).Concat(bass).ToList();
            Bett = akk.Concat(mel).Concat(stimme).Concat(bass).Concat(perk).Concat(eff).Concat(beat).Take(1).ToList(); Karg = Bett.ToList(); if (n >= 4) Karg.AddRange(perk.Concat(mel).Concat(bass).Where(x => !Bett.Contains(x)).Take(1));
            Grund = beat.Concat(bass).Concat(akk.Take(1)).ToList(); if (n >= 5) Grund.AddRange(stimme.Count > 0 ? stimme.Take(1) : mel.Count > 1 ? mel.Take(1) : mel.Take(0)); if (Grund.Count == 0) Grund.AddRange(Bett); foreach (var weg in new[] { mel, akk, bass, Alle }) for (int i = weg.Count - 1; i >= 0 && Grund.Count >= n && n > 1; i--) Grund.Remove(weg[i]); Grund.AddRange(mel.Concat(stimme).Where(x => eigen(x) && !Grund.Contains(x)).ToList());
            if (Grund.Count + 1 < n) Mehr = perk.Concat(stimme).Concat(akk).Concat(mel).Concat(eff).Where(x => !Grund.Contains(x)).DefaultIfEmpty(-1).First(); }
        public string Rolle(int s) { return r[s]; }
        // takt von takte; das Ergebnis je Spur: so viele Schläge vom Takt
        public Dictionary<int, double> Dabei(string was, int takt, int takte) {
            List<int> l; bool hinten = takt * 2 >= takte; double bis = 0; switch (was) {
                case "intro": l = hinten ? Karg : Bett; break; case "strophe": l = Grund; break; case "strophe2": l = Grund.ToList(); if (hinten && Mehr >= 0) l.Add(Mehr); if (takt == takte - 1 && takte >= 4 && l.Count > 2) l = l.Where(s => r[s] != "beat").ToList(); break;
                case "luft": l = Alle.Where(s => (Bett.Contains(s) || r[s] == "stimme" || r[s] == "melodie" && Alle.Count > 3) && !(Rhythmus.Contains(s) && Alle.Count > 1 && !Bett.Contains(s))).Take(2).ToList(); if (takt == takte - 1) bis = 2; break;
                case "aufbau": { var o = Reihe(); int max = Math.Max(1, Alle.Count - 1), zahl = 1 + takt * 4 / takte * Math.Max(0, max - 1) / 3; l = o.Take(Math.Min(max, zahl)).ToList(); break; } case "abbau": { var o = Reihe(); int max = Math.Max(1, Alle.Count - 1); l = o.Take(hinten ? 1 : Math.Max(1, (max + 1) / 2)).ToList(); break; }
                case "schluss": l = hinten ? Bett : Karg; break; default: l = Alle; break; } return l.Distinct().ToDictionary(s => s, s => bis); }
        List<int> Reihe() { var o = new[] { "beat", "perk", "bass", "akkorde", "effekt", "stimme", "melodie" }; return Alle.OrderBy(s => Array.IndexOf(o, r[s])).ToList(); }
    }
    static bool Heisst(SongTeil t, params string[] w) { var n = t.Name.ToLowerInvariant(); return w.Any(n.Contains); }
    // Legt die eigenen Teile über eine Songform. Schon ein Teil mit drei Spuren reicht, dann sind Strophe und Refrain verschieden volle Fassungen davon. Eigene Teile, von denen etwas nicht vorkommt, bleiben als Ideen
    public bool MachSong(Songform form) {
        TeilGrund = null; if (Bausteine.Count == 0) return Nein(Spr.T("Hier ist noch nichts, woraus ein Song werden könnte.")); var alt = teileEigen ? null : TeileJetzt(); var liste = teileEigen || Gesamt <= 16 ? songteile.ToList() : TeileVorschlag(); int ideenAb = teileEigen ? schlussNr : liste.Count; var stoff = liste.Take(ideenAb).Where(t => Enumerable.Range(0, Spuren.Count).Any(s => HatWas(s, t))).ToList(); if (stoff.Count < 2) stoff = liste.Where(t => Enumerable.Range(0, Spuren.Count).Any(s => HatWas(s, t))).ToList();
        // Dieselbe Strophe dreimal ist ein Stoff, nicht drei
        stoff = stoff.GroupBy(t => zahlHinten.Replace(t.Name, "") + "|" + string.Join(" ", Enumerable.Range(0, Spuren.Count).Select(s => TeilBild(s, t)).ToArray())).Select(g => g.First()).ToList(); Func<SongTeil, int> voll = t => Enumerable.Range(0, Spuren.Count).Count(s => HatWas(s, t));
        var refr = stoff.OrderByDescending(t => (Heisst(t, "refrain", "chorus", "hook") ? 100 : Heisst(t, "strophe", "verse", "intro", "schluss", "outro") ? -100 : 0) + voll(t)).ThenByDescending(t => t.Von).First(); var rest = stoff.Where(t => t != refr).OrderByDescending(t => (Heisst(t, "strophe", "verse") ? 100 : Heisst(t, "intro", "schluss", "outro", "ending", "zwischen", "bridge") ? -100 : 0) + voll(t)).ToList(); var stro = rest.Count > 0 ? rest[0] : refr;
        var stro2 = rest.Skip(1).FirstOrDefault(t => Heisst(t, "strophe", "verse")) ?? stro; var luft = rest.Skip(1).FirstOrDefault(t => Heisst(t, "zwischen", "bridge")) ?? rest.Skip(1).FirstOrDefault(t => t != stro2) ?? refr; var intro = stoff.FirstOrDefault(t => Heisst(t, "intro")) ?? stro; var schluss = stoff.FirstOrDefault(t => Heisst(t, "schluss", "outro", "ending")) ?? refr;
        var alleTeile = new[] { refr, stro, stro2, luft, intro, schluss }.Distinct().ToList(); var spuren = Enumerable.Range(0, Spuren.Count).Where(s => alleTeile.Any(t => HatWas(s, t))).ToList(); Func<int, SongTeil, string> noten = (s, t) => { var x = TeilBild(s, t); return x.Substring(0, x.LastIndexOf('/')); }; var be = new Besetzung(this, spuren, s => new[] { stro, stro2 }.Any(t => HatWas(s, t) && noten(s, t) != noten(s, refr))); var schnitte = new Dictionary<string, Stoff>(); Func<int, SongTeil, Stoff> hol = (s, t) => { Stoff x; var k = s + "|" + t.Von; if (!schnitte.TryGetValue(k, out x)) schnitte[k] = x = Schnitt(s, t.Von, t.Takte); return x; };
        int trommel = spuren.Where(s => be.Rolle(s) == "beat").DefaultIfEmpty(-1).First(); var wirbel = new List<int>(); // vor diesen Takten
        var z = new List<Zeile>(); var teile = new List<SongTeil>(); var benutzt = new HashSet<string>(); Func<string, string> schoen = w => w == "refrain" ? Spr.T("Refrain") : w.StartsWith("strophe") ? Spr.T("Strophe") : w == "intro" || w == "aufbau" ? Spr.T("Intro") : w == "luft" ? Spr.T("Zwischenteil") : Spr.T("Schluss"); var farben = new List<string>(); int nr = 0;
        Action<SongTeil, int, Func<int, Dictionary<int, double>>, int> lege = (f, n, wer, tonika) => { for (int i = 0; i < n; i++) { int j = i % f.Takte; var ze = new Zeile { Akkord = tonika >= 0 ? tonika : Harmonie[f.Von + j] }; foreach (var w in wer(i)) { var von = HatWas(w.Key, f) ? f : alleTeile.First(t => HatWas(w.Key, t)); if (be.Rolle(w.Key) == "stimme" && von != f && von.Takte > f.Takte) continue; benutzt.Add(w.Key + "|" + von.Von); ze.Q[w.Key] = new Quelle { S = hol(w.Key, von), Takt = j % von.Takte, Bis = w.Value, Zieht = von != f || tonika >= 0 }; } z.Add(ze); } };
        foreach (var p in form.Plan) { var x = p.Split(':'); int soll = int.Parse(x[1]); var f = x[0] == "refrain" ? refr : x[0] == "strophe" ? stro : x[0] == "strophe2" ? stro2 : x[0] == "luft" ? luft : x[0] == "intro" || x[0] == "aufbau" ? intro : schluss; int n = f.Takte <= soll ? Math.Max(1, (int)Math.Round(soll / (double)f.Takte)) * f.Takte : x[0] == "refrain" || x[0].StartsWith("strophe") ? f.Takte : soll; bool eigen = f.Name != "" && (x[0] == "intro" && Heisst(f, "intro") || x[0] == "schluss" && f != refr); int ab = z.Count, letzter = ++nr == form.Plan.Length ? 1 : 0;
            if (x[0] == "refrain" && trommel >= 0 && ab > 0) { wirbel.Add(ab); z[ab - 1].Q[trommel].Bis = 2; }
            lege(f, n, i => eigen ? spuren.Where(s => HatWas(s, f)).ToDictionary(s => s, s => 0.0) : be.Dabei(x[0], i, n), -1);
            // Der Schlusston: noch einmal die Eins vom Refrain, alle zusammen auf dem Grundakkord, dann ist Ruhe
            if (letzter == 1) { int ton = Harmonie[refr.Von] == 5 || Harmonie[refr.Von] == 0 ? Harmonie[refr.Von] : InMoll ? 5 : 0; lege(refr, 1, i => spuren.Where(s => be.Rolle(s) != "stimme" && be.Rolle(s) != "effekt").ToDictionary(s => s, s => be.Bett.Contains(s) ? 0.0 : 1), ton); }
            var name = schoen(x[0]); if (!farben.Contains(name)) farben.Add(name); teile.Add(new SongTeil { Name = name, Farbe = farben.IndexOf(name) % 8, Eigen = z.Count - ab }); }
        int lang = z.Count; var ideen = liste.Where(t => liste.IndexOf(t) >= ideenAb && !alleTeile.Contains(t) || Enumerable.Range(0, Spuren.Count).Any(s => HatWas(s, t) && !benutzt.Contains(s + "|" + t.Von) && !stoff.Any(u => u != t && benutzt.Contains(s + "|" + u.Von) && TeilBild(s, u) == TeilBild(s, t)))).ToList(); if (lang > MaxTakte) return Nein(Spr.F("Mit deinen Teilen würde der Song {0} Takte lang, höchstens {1} gehen. Nimm eine kürzere Form.", lang, MaxTakte));
        int zahl = teile.Count; TeilHinweis = null; foreach (var t in ideen) { if (z.Count + t.Takte > MaxTakte) { TeilHinweis = Spr.F("„{0}“ passte nicht mehr dahinter. Ein Schritt zurück holt es wieder.", t.Name); continue; } z.AddRange(Voll(t)); teile.Add(new SongTeil { Name = t.Name, Farbe = t.Farbe, Eigen = t.Takte }); }
        Merke(); var neu = Setze(z); if (wirbel.Count > 0) { var w = Wirbel(Bausteine.First(b => b.Spur == trommel && b.M.Beat).M.Mit); neu.AddRange(wirbel.Select(t => new Baustein { M = w, Spur = trommel, Start = t * Takt - w.Lang, Lang = w.Lang })); } var kurven = Enumerable.Range(0, Spuren.Count).Select(s => KurveVon(z, s, 0).ToList()).ToList(); for (int i = 0; i < MaxTakte; i++) Harmonie[i] = i < z.Count ? z[i].Akkord : Harmonie[i - 4]; for (int s = 0; s < Spuren.Count; s++) { if (Spuren[s].Kurve != null) Spuren[s].Kurve = KurveAus(kurven[s]); if (Spuren[s].Fahrt != null) FahrtenVon(z, s, 0); }
        Bausteine.Clear(); Bausteine.AddRange(neu); weiter.Clear(); fest.Clear(); songteile.Clear(); songteile.AddRange(teile); schlussNr = zahl; teileEigen = true; if (live != null) live.Neuzuordnen(); beimNeu = () => { BereichVon = BereichBis = -1; Anfang = 0; if (spielt && (live == null || !live.Laeuft)) { lauf.Still(); lauf.Stelle(0); } }; Neu(); return true; }
    // Zwei Schläge, die in den Refrain hineinrollen: nur Trommeln, die jedes Schlagzeug hat
    static Muster Wirbel(Instrument mit) { var m = new Muster { Id = Muster.NeueId(), Name = "Trommelwirbel", Art = "beat", Mit = mit, Lang = 2 }; int[] ton = { 38, 38, 38, 38, 48, 48, 43, 43 }; for (int i = 0; i < 8; i++) m.Noten.Add(new LNote { T = i * .25, D = .25, M = ton[i], V = (i % 2 == 0 ? 74 : 58) + 6 * i }); for (int i = 0; i < 2; i++) m.Noten.Add(new LNote { T = i, D = .25, M = 36, V = 100 }); return m; }
    public string TeilHinweis { get; private set; } // es ging, aber etwas sollte man wissen
    // Damit gleiche Teile zu erkennen sind
    string TeilBild(int spur, SongTeil t) { return string.Join(";", Schnitt(spur, t.Von, t.Takte).B.OrderBy(b => b.Start).Select(b => b.M.Id + "," + Z(b.Start) + "," + Z(b.Lang) + "," + b.Stufen + "," + (b.Fein == null ? "" : b.Fein.Text(Wie))).ToArray()) + "/" + string.Join("", Harmonie.Skip(t.Von).Take(t.Takte).Select(x => x.ToString()).ToArray()); }

    // ---------- Vorschläge, um einen Teil anders zu machen: Es wird nur weggenommen ----------
    public List<Vorschlag> Vorschlaege(SongTeil t) {
        var r = new List<Vorschlag>(); var da = Enumerable.Range(0, Spuren.Count).Where(s => HatWas(s, t)).ToList(); Func<string, bool> gibt = x => da.Any(s => Rolle(s) == x); if (da.Count > 1) { if (gibt("bass")) r.Add(new Vorschlag { Id = "ohnebass", Name = Spr.T("Ohne Bass") }); if (gibt("akkorde")) r.Add(new Vorschlag { Id = "nurakkorde", Name = Spr.T("Nur Akkorde") }); if (gibt("beat")) r.Add(new Vorschlag { Id = "ohnebeat", Name = Spr.T("Ohne Beat") }); }
        if (da.Count > 0 && da.Any(s => Bausteine.Any(b => b.Spur == s && b.Ende > t.Ende - 2 + 1e-6 && b.Start < t.Ende - 1e-6))) r.Add(new Vorschlag { Id = "pause", Name = Spr.T("Pause vor dem Schluss") }); return r; }
    public bool Nimm(Vorschlag v, SongTeil t) {
        if (!songteile.Contains(t) || !Vorschlaege(t).Any(x => x.Id == v.Id)) return false; Merke(); Einteilen(); for (int s = 0; s < Spuren.Count; s++) { var ro = Rolle(s); if (v.Id == "pause") { double p = t.Ende - 2; SchneideSpur(s, p); SchneideSpur(s, t.Ende); Bausteine.RemoveAll(b => b.Spur == s && b.Start >= p - 1e-6 && b.Start < t.Ende - 1e-6); }
            else if (v.Id == "nurakkorde" ? ro != "akkorde" : ro == (v.Id == "ohnebass" ? "bass" : "beat")) { var l = NurHier(s, t); Bausteine.RemoveAll(b => l.Contains(b)); } } Neu(); return true; }

    // ---------- Teile aus einem anderen Song. Innen steht jeder Song in C und zählt in Schlägen, Tempo und Tonart passen darum von selbst ----------
    Studio(Func<string, Instrument> such) { Such = such; lauf = new Ablauf((Klang)null); probe = new Ablauf((Klang)null); } // nur zum Lesen, ohne Klang
    Studio Gelesen(string text) { var q = new Studio(Such); q.Lies(text, true); if (!q.teileEigen && q.Gesamt > 16) { var l = q.TeileVorschlag(); q.songteile.Clear(); q.songteile.AddRange(l); q.schlussNr = l.Count; q.teileEigen = true; } return q; }
    public List<SongTeil> TeileIn(string text) { return Gelesen(text).songteile.ToList(); } // was ein anderer Song anzubieten hat. Wirft wie Lies, wenn er kaputt ist
    public Geholt TeileHolen(string text, ICollection<int> welche = null) { // welche: Plätze aus TeileIn, null = alle
        TeilGrund = null; Studio q; try { q = Gelesen(text); } catch (Exception e) { Nein(e.Message); return null; } var r = new Geholt(); var wahl = q.songteile.Where((t, i) => (welche == null || welche.Contains(i)) && Enumerable.Range(0, q.Spuren.Count).Any(s => q.HatWas(s, t))).ToList(); int frei = Bausteine.Count == 0 && !teileEigen ? MaxTakte - Gesamt : FreieTakte; var nimm = new List<SongTeil>(); foreach (var t in wahl) if (t.Takte <= frei) { nimm.Add(t); frei -= t.Takte; } else r.Hinweise.Add(Spr.F("„{0}“ passte nicht mehr hinein, dafür fehlen {1} Takte.", t.Name, t.Takte - frei)); if (nimm.Count == 0) { Nein(r.Hinweise.Count > 0 ? r.Hinweise[0] : Spr.T("In dem Song ist nichts zum Holen.")); return null; }
        Merke(); Einteilen(); var auf = Zuordnen(q, nimm, r); var z = new List<Zeile>(); foreach (var t in nimm) foreach (var v in q.Voll(t)) { var n = new Zeile { Akkord = v.Akkord }; for (int s = 0; s < q.Spuren.Count; s++) if (v.Q[s].S != null && auf[s] >= 0) { v.Q[s].S.Spur = auf[s]; n.Q[auf[s]] = v.Q[s]; } z.Add(n); }
        // Der Klang kommt mit: Spielt die Spur hier ein anderes Instrument, steht das alte am Baustein
        foreach (var st in z.SelectMany(x => x.Q).Select(x => x.S).Where(x => x != null).Distinct()) foreach (var b in st.B) { if (b.M.IstKlang) continue; int s = Enumerable.Range(0, q.Spuren.Count).First(i => auf[i] == st.Spur && q.Bausteine.Any(x => x.Spur == i && x.M == b.M)); b.Spur = s; var soll = q.Klingt(b); b.Spur = st.Spur; if (soll != Klingt(b.M, st.Spur)) b.Fein = Fein.Neu(b.Fein, f => f.Mit = soll); else if (b.Fein != null && b.Fein.Mit != null) b.Fein = Fein.Neu(b.Fein, f => f.Mit = null); }
        Haenge(z); foreach (var t in nimm) { var n = new SongTeil { Name = TeilNameFrei(t.Name == Spr.F("Teil {0}", 1) && q.Name != "" ? TeilNameRein(q.Name) : t.Name), Farbe = t.Farbe, Eigen = t.Takte }; songteile.Add(n); r.Teile.Add(n); }
        if (q.tonart != tonart && nimm.Any(t => q.Bausteine.Any(b => b.M.IstKlang && b.Start < t.Ende && b.Ende > t.Start))) r.Hinweise.Add(Spr.T("Aufnahmen und Loops behalten ihre Tonhöhe. Klingt eine schief, stell sie höher oder tiefer.")); Neu(); return r; }
    // Welche Spur von dort auf welche hier. Zuerst gleiche Rolle mit gleichem Klang, dann gleiche Rolle, sonst eine leere, sonst eine neue
    int[] Zuordnen(Studio q, List<SongTeil> nimm, Geholt r) {
        var auf = Enumerable.Repeat(-1, MaxSpuren).ToArray(); var weg = new HashSet<int>(); var hier = Enumerable.Range(0, Spuren.Count).Select(i => Rolle(i)).ToList(); var dort = Enumerable.Range(0, q.Spuren.Count).Where(s => nimm.Any(t => q.HatWas(s, t))).ToList(); Func<Studio, int, string> klang = (x, i) => { var b = x.Bausteine.Where(y => y.Spur == i && !y.M.IstKlang).OrderByDescending(y => y.Lang).FirstOrDefault(); return b == null ? "" : x.Klingt(b).Name; };
        for (int runde = 0; runde < 3; runde++) foreach (int s in dort) { if (auf[s] >= 0) continue; var ro = q.Rolle(s); int z = Enumerable.Range(0, hier.Count).Where(i => !weg.Contains(i) && (runde == 2 ? hier[i] == "" : hier[i] == ro && (runde == 1 || klang(this, i) == klang(q, s)))).DefaultIfEmpty(-1).First(); if (z < 0 && runde == 2 && Spuren.Count < MaxSpuren) { lock (schloss) Spuren.Add(new StudioSpur()); hier.Add(""); z = Spuren.Count - 1; } if (z < 0) continue;
                auf[s] = z; weg.Add(z); if (runde == 2) { var n = q.Spuren[s].Kopie(); n.Stumm = n.Solo = false; n.Kurve = null; lock (schloss) Spuren[z] = n; } }
        foreach (int s in dort) if (auf[s] < 0) r.Hinweise.Add(Spr.F("Mehr als {0} Spuren gehen nicht, „{1}“ blieb weg.", MaxSpuren, q.Spuren[s].Name ?? q.Bausteine.First(b => b.Spur == s).M.Name)); return auf; }

    // ---------- Eingespieltes in eine Kachel. Überschreibt nie ----------
    // m ist geschrieben wie bei Aufgenommen, ab: so viele Schläge nach dem Anfang vom Teil. Kürzere Muster wiederholen sich bis ans Ende vom Teil. Gibt die Spur zurück, auf der es liegt, -1 = kein Platz
    public int FuelleKachel(int spur, SongTeil t, Muster m, double ab = 0) {
        TeilGrund = null; if (!songteile.Contains(t) || spur < 0 || spur >= Spuren.Count) return -1; bool klang = m.IstKlang; double von = t.Start + Math.Max(0, ab), bis = klang ? Math.Min(songteile.Count > 1 ? t.Ende : MaxLang, von + m.Lang) : t.Ende; /* eine längere Aufnahme ragt nicht in den nächsten Teil, am Rand gezogen kommt der Rest wieder */ var da = Bausteine.Where(b => b.Spur == spur && b.Start < bis - 1e-6 && b.Ende > (klang ? von : t.Start) + 1e-6).ToList(); bool neueSpur = da.Count > 0 && (klang || da.Any(b => !Aenderbar(b) || b.M.Beat != m.Beat || b.M.Fest != m.Fest)); int frei = -1;
        if (neueSpur) { var ro = RolleVon(m); frei = Enumerable.Range(0, Spuren.Count).Where(s => s != spur && Rolle(s) == ro && Frei(s, von, bis - von)).Concat(Enumerable.Range(0, Spuren.Count).Where(s => Bausteine.All(b => b.Spur != s))).DefaultIfEmpty(-1).First(); if (frei < 0 && Spuren.Count >= MaxSpuren) { Nein(Spr.F("Alle {0} Spuren sind voll. Mach erst eine frei.", MaxSpuren)); return -1; } }
        Merke(); if (neueSpur) { if (frei < 0) { lock (schloss) Spuren.Add(new StudioSpur { Laut = Spuren[spur].Laut }); frei = Spuren.Count - 1; } spur = frei; }
        if (klang) Bausteine.Add(new Baustein { M = m, Spur = spur, Start = von, Lang = bis - von }); else {
            var noten = new List<LNote>(); for (double r = von - t.Start; r < bis - t.Start - 1e-6; r += m.Lang) foreach (var n in m.Noten) if (r + n.T < bis - t.Start - 1e-6) noten.Add(new LNote { T = r + n.T, D = Math.Min(n.D, bis - t.Start - r - n.T), M = n.M, V = n.V });
            double p = von; var stuecke = NurHier(spur, t); // Lücken bekommen das Muster als eigenen Baustein, wo schon etwas liegt, kommen die Töne dazu
            foreach (var b in stuecke.Concat(new Baustein[] { null })) { double e = b == null ? bis : b.Start; if (e - p >= Kleinstes - 1e-6) { var l = Zugeschnitten(new Baustein { M = m, Spur = spur, Start = von, Lang = bis - von }, p, e); if (l.Any(x => x.M.Noten.Count > 0)) Bausteine.AddRange(l); } if (b != null) p = Math.Max(p, b.Ende); }
            foreach (var b in stuecke) { var l = noten.Where(n => n.T >= b.Start - t.Start - 1e-6 && n.T < b.Ende - t.Start - 1e-6).ToList(); if (l.Count == 0) continue; var alt = b.M; var x = Baue(b, false); Ausrollen(x, b.Lang); foreach (var n in l) Lege(x, b, n.T + t.Start - b.Start, x.Beat ? n.D : Math.Min(n.D, b.Ende - t.Start - n.T), n.M + Verschub(x, Klingt(b)), n.V); x.Bild = null; } BauId = null; }
        if (live != null) live.Gefuellt(spur, t); Neu(); return spur; }

    // ---------- „Was fehlt noch?“ ----------
    public bool SchrittRuhe { get; private set; } public void SchrittWeg() { SchrittRuhe = true; Geaendert = true; Version++; } // weggetippt, gilt für diesen Song
    // Immer genau einer, null = Ruhe. Das Nächste, was diesem Song am meisten hilft
    public Schritt NaechsterSchritt() {
        if (SchrittRuhe) return null; var da = Enumerable.Range(0, Spuren.Count).Select(s => Rolle(s)).Where(x => x != "").ToList(); if (da.Count == 0) return new Schritt { Id = "anfang", Name = Spr.T("Womit fängst du an?") }; int voll = Enumerable.Range(0, schlussNr).Count(i => Enumerable.Range(0, Spuren.Count).Any(s => HatWas(s, songteile[i]))); if (voll >= 4 || SongEnde >= 32 * Takt) return new Schritt { Id = "fertig", Name = Spr.T("Anhören und als Musikdatei") }; if (voll >= 2) return new Schritt { Id = "song", Name = Spr.T("Mach einen Song draus") };
        if (da.Count < 3) { Func<string, string, Schritt> spur = (r, n) => new Schritt { Id = "spur", Rolle = r, Name = n }; if (!da.Contains("beat") && !da.Contains("perk")) return spur("beat", Spr.T("Beat dazu")); if (!da.Contains("bass")) return spur("bass", Spr.T("Bass dazu")); if (!da.Contains("akkorde")) return spur("akkorde", Spr.T("Akkorde dazu")); return spur("melodie", Spr.T("Melodie oder Stimme dazu")); } return new Schritt { Id = "teil", Name = Spr.T("Neuer Teil daraus") }; }
}
}
