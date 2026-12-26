// Würfel „Überrasch mich“ und „Gleicher Song, anderer Stil“
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
static class StudioWuerfel {
    static T Eins<T>(IList<T> l, Random z) { return l[z.Next(l.Count)]; }
    // Baut einen ganzen Song aus einem Paket. Der Aufrufer merkt vorher den alten
    public static void Baue(Studio s, Paket p, Random z) {
        Paket q = Voll(p) ? null : StudioPakete.alle.Where(Voll).OrderBy(x => Math.Abs(x.Bpm - p.Bpm) + z.Next(6)).FirstOrDefault(); var teile = q == null ? p.Aufbau.Count > 3 ? Variieren(p, z) : Ausdenken(p, z) : Ausdenken(p, z).Concat(Ausdenken(q, z).Where(t => !p.Von(t.M.Sorte).Any())).ToList(); // Nur Schlagzeug im Paket? Dann borgt es sich Bass, Akkorde und Melodie
        s.Leere(); s.SetzeTempo(p.Bpm); s.SetzeStimmung((q ?? p).Stimmung); s.Spuren.Clear(); foreach (var a in teile.OrderBy(a => Array.IndexOf(reihe, a.M.Sorte)).ThenBy(a => a.Takt)) Lege(s, a); while (s.Spuren.Count < Studio.MinSpuren) s.Spuren.Add(new StudioSpur()); s.Neu(); s.Geaendert = true; }
    static bool Voll(Paket p) { return p.Von("bass").Any() && p.Von("akkorde").Any(); }
    public class Teil { public int Takt, Lang; public Muster M; } static readonly string[] reihe = { "beat", "fill", "perk", "bass", "akkorde", "melodie", "effekt" };
    // Der fertige Aufbau aus dem Paket, einzelne Bausteine gegen Geschwister getauscht. Überall gleich, damit der Refrain wiederzuerkennen ist
    static List<Teil> Variieren(Paket p, Random z) {
        var tausch = new Dictionary<string, Muster>(); var benutzt = new HashSet<string>(p.Aufbau.Select(a => a.Name)); foreach (var n in p.Aufbau.Select(a => a.Name).Distinct()) { var m = p.Hole(n); double wie = m.Sorte == "beat" ? .15 : m.Sorte == "fill" || m.Sorte == "effekt" ? .4 : m.Sorte == "perk" || m.Sorte == "melodie" ? .45 : .3; var l = p.Muster.Where(x => x.Sorte == m.Sorte && !StudioPakete.Krumm(x) && !benutzt.Contains(x.Name) && Math.Abs(x.Lang - m.Lang) <= Math.Max(4, m.Lang)).ToList(); if (z.NextDouble() < wie && l.Count > 0) { m = Eins(l, z); benutzt.Add(m.Name); } tausch[n] = m; }
        return p.Aufbau.Select(a => new Teil { Takt = a.Takt, Lang = a.Lang, M = tausch[a.Name] }).ToList(); }
    // Ohne Vorlage: Anfang 4, Strophe 8, Refrain 8, Pause 4, Refrain 8, Schluss 4 Takte
    static List<Teil> Ausdenken(Paket p, Random z) {
        var l = new List<Teil>(); Func<string, Random, List<Muster>> misch = (so, r) => p.Von(so).Where(x => !StudioPakete.Krumm(x)).OrderBy(x => r.Next()).ToList(); List<Muster> be = misch("beat", z).OrderBy(m => m.Noten.Count / m.Lang).ToList(), pe = misch("perk", z), fi = misch("fill", z), ba = misch("bass", z), ak = misch("akkorde", z), me = misch("melodie", z), ef = misch("effekt", z); Action<List<Muster>, int, int, int> leg = (q, nr, t, la) => { if (q.Count > 0) l.Add(new Teil { Takt = t, Lang = la, M = q[Math.Min(q.Count - 1, nr)] }); }; int voll = Math.Max(0, be.Count - 1), halb = be.Count / 2;
        leg(ak, 0, 0, 4); leg(pe, 0, 2, 2); leg(ef, 0, 3, 1); // Anfang
        leg(be, halb, 4, fi.Count > 0 ? 7 : 8); leg(fi, 0, 11, 1); leg(ba, 0, 4, 8); leg(ak, 0, 4, 8); leg(me, 0, 8, 4); // Strophe
        foreach (int t in new[] { 12, 24 }) { leg(be, voll, t, fi.Count > 0 ? 7 : 8); leg(fi, 1, t + 7, 1); leg(pe, 1, t, 8); leg(ba, 1, t, 8); leg(ak, 1, t, 8); leg(me, 1, t, 8); if (ak.Count > 2 && t == 24) leg(ak, 2, t, 8); if (ef.Count > 1) leg(ef, 1, t, 1); } // Refrain
        leg(ak, 0, 20, 4); leg(me, 0, 20, 4); leg(pe, 0, 22, 2); leg(ef, 0, 23, 1); // Pause
        leg(ak, 0, 32, 4); leg(ba, 0, 32, 2); leg(be, 0, 32, 2); leg(ef, 2, 34, 1); return l; }
    static void Lege(Studio s, Teil t) {
        double start = t.Takt * Studio.Takt, lang = t.M.Sorte == "effekt" ? Math.Max(1, t.M.Lang) : t.Lang * Studio.Takt; if (t.M.Sorte == "effekt") lang = Math.Min(lang, 16); if (start + lang > Studio.MaxLang) return; int sp = -1; Func<int, Muster> erst = i => { var b = s.Bausteine.FirstOrDefault(x => x.Spur == i); return b == null ? null : b.M; }; Func<Muster, string> art = m => m.Sorte == "fill" ? "beat" : m.Sorte;
        for (int i = 0; i < s.Spuren.Count && sp < 0; i++) { var e = erst(i); if (e != null && art(e) == art(t.M) && e.Mit.Name == t.M.Mit.Name && s.Frei(i, start, lang)) sp = i; } for (int i = 0; i < s.Spuren.Count && sp < 0; i++) { var e = erst(i); if (e != null && art(e) == art(t.M) && s.Frei(i, start, lang)) sp = i; }
        if (sp < 0) { if (s.Spuren.Count >= Studio.MaxSpuren) return; s.Spuren.Add(Spur(t.M.Sorte)); sp = s.Spuren.Count - 1; } s.Bausteine.Add(new Baustein { M = t.M, Spur = sp, Start = start, Lang = lang }); }
    // Gute Grundeinstellung je Art
    public static StudioSpur Spur(string sorte) { switch (sorte) { case "beat": case "fill": return new StudioSpur { Laut = .85, Hall = .08 }; case "perk": return new StudioSpur { Laut = .7, Hall = .15 }; case "bass": return new StudioSpur { Laut = .8, Hall = .03 }; case "akkorde": return new StudioSpur { Laut = .65, Hall = .28 }; case "melodie": return new StudioSpur { Laut = .8, Hall = .3, Echo = .12 }; default: return new StudioSpur { Laut = .75, Hall = .3 }; } }
    // Jeder fertige Baustein wird durch einen derselben Art aus dem anderen Paket ersetzt, gleiche durch gleiche. Eigenes bleibt
    public static int Tausche(Studio s, Paket p, Random z) {
        var wer = new Dictionary<string, Muster>(); var zahl = new Dictionary<string, int>(); int n = 0; foreach (var b in s.Bausteine.OrderBy(b => b.Start).ToList()) { if (b.M.Eigen || StudioPakete.NachId(b.M.Id) == null) continue; var so = StudioPakete.Sorte(b.M); Muster neu; if (!wer.TryGetValue(b.M.Id, out neu)) { var l = p.Von(so).Where(x => !StudioPakete.Krumm(x)).ToList(); if (l.Count == 0 && so == "perk" || l.Count == 0 && so == "fill") l = p.Von("beat").ToList(); if (l.Count == 0) continue; if (so == "beat") l = l.OrderBy(m => m.Noten.Count / m.Lang).ToList(); int i; if (!zahl.TryGetValue(so, out i)) i = so == "beat" ? l.Count / 2 : 0; zahl[so] = i + 1; wer[b.M.Id] = neu = l[i % l.Count]; } b.M = neu; if (neu.Sorte == "effekt") b.Lang = Math.Min(b.Lang, Math.Max(1, neu.Lang)); n++; }
        foreach (var sp in s.Spuren) sp.Mit = sp.Set = null; s.SetzeTempo(p.Bpm); s.Neu(); s.Geaendert = true; return n; }
}
}
