// Räume: Wer in ein DJ-Set dazukommt, bekommt zwei Spuren, auf denen schon etwas Passendes liegt. Dann klingt der erste Tipp gleich gut
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
static class RaumGabe {
    static readonly string[] reihenfolge = { "beat", "bass", "akkorde", "melodie", "perk", "melodie", "akkorde", "effekt", "perk", "melodie", "bass", "effekt", "akkorde", "perk", "melodie", "effekt" };
    // Beim Wirt. Danach steht in raum.Besitz, was wem gehört
    public static void Gib(Raum raum, Studio s, List<Instrument> instrumente, int nr) {
        var p = s.P; int voll = Enumerable.Range(0, s.Spuren.Count).Count(i => Voll(s, i)), reihen = Math.Max(3, p.Letzte + 1); var paket = Passt(s, instrumente); int neu = 0;
        for (int k = 0; k < 2; k++) { int sp = Platz(raum, s, nr); if (sp < 0) break; raum.GibSpur(sp, nr); if (Voll(s, sp)) continue; neu++; Leg(s, paket, sp, voll + k, reihen); }
        s.Neu(); }
    // Der Wirt tauscht das Set: Auf den Spuren der anderen, die dabei leer blieben, liegt danach wieder etwas Passendes
    public static void Fuelle(Raum raum, Studio neu, List<Instrument> instrumente) {
        while (neu.Spuren.Count < Studio.MaxSpuren && Enumerable.Range(neu.Spuren.Count, Studio.MaxSpuren - neu.Spuren.Count).Any(i => raum.Besitz[i] >= 0 && raum.Besitz[i] != raum.Ich)) neu.Spuren.Add(new StudioSpur()); int voll = Enumerable.Range(0, neu.Spuren.Count).Count(i => Voll(neu, i)), reihen = Math.Max(3, neu.P.Letzte + 1), n = 0; var paket = Passt(neu, instrumente);
        for (int sp = 0; sp < neu.Spuren.Count; sp++) if (raum.Besitz[sp] >= 0 && raum.Besitz[sp] != raum.Ich && !Voll(neu, sp)) Leg(neu, paket, sp, voll + n++, reihen); neu.Neu(); }
    static void Leg(Studio s, Paket paket, int sp, int wievielte, int reihen) {
        var p = s.P; var sorte = Fehlt(s, wievielte, sp); var l = Muster(paket, sorte); if (l.Count == 0) l = Muster(paket, "melodie"); if (l.Count == 0) return;
        var schon = new HashSet<string>(s.Bausteine.Select(b => b.M.Id)); l = l.OrderBy(m => schon.Contains(m.Id) ? 1 : 0).ToList(); for (int r = 0; r < Math.Min(reihen, Studio.Pult.Reihen); r++) if (s.Spuren.Count <= 8 || (r + sp) % 2 == 0) p.Lege(l[r / 2 % l.Count], sp, r); s.Spuren[sp].Laut = sorte == "akkorde" ? .55 : sorte == "beat" || sorte == "bass" ? .8 : .65; s.Spuren[sp].Hall = sorte == "beat" || sorte == "bass" ? .1 : .3; }
    static bool Voll(Studio s, int spur) { return s.Bausteine.Any(b => b.Spur == spur && Studio.Pult.Reihe(b) < Studio.Pult.Reihen); }
    // Was jemand dagelassen hat, was leer ist, was noch Platz hat. Sind alle sechzehn verteilt, gibt ab, wer die meisten hat
    static int Platz(Raum raum, Studio s, int nr) {
        var alle = Enumerable.Range(0, s.Spuren.Count).ToList(); foreach (int i in alle) if (raum.Besitz[i] < 0 && Voll(s, i)) return i; foreach (int i in alle) if (raum.Besitz[i] != nr && !Voll(s, i)) return i; if (s.Spuren.Count < Studio.MaxSpuren) { s.Spuren.Add(new StudioSpur()); return s.Spuren.Count - 1; }
        var viel = alle.Where(i => raum.Besitz[i] != nr).GroupBy(i => raum.Besitz[i]).OrderByDescending(g => g.Count()).FirstOrDefault(); return viel == null || viel.Count() <= 2 ? -1 : viel.Max(); }
    static string Fehlt(Studio s, int nr, int spur) { var da = new HashSet<string>(s.Bausteine.Where(b => b.Spur != spur).Select(b => StudioPakete.Sorte(b.M))); foreach (var x in reihenfolge.Take(4)) if (!da.Contains(x)) return x; return reihenfolge[4 + Math.Max(0, nr) % (reihenfolge.Length - 4)]; }
    static List<Muster> Muster(Paket p, string sorte) { return p.Von(sorte).Where(m => !m.Mit.Fehlt && !StudioPakete.Krumm(m) && (sorte != "effekt" || m.Art == "loop")).ToList(); }
    // Das Paket, aus dem das Set schon das meiste hat
    static Paket Passt(Studio s, List<Instrument> instrumente) { var alle = StudioPakete.Alle(instrumente); var da = s.Bausteine.Select(b => b.M.Id).ToList(); var p = alle.Where(x => !x.Alt).Select(x => new { x, n = da.Count(id => x.Muster.Any(m => m.Id == id)) }).OrderByDescending(x => x.n).FirstOrDefault(); if (p != null && p.n > 0) return p.x; return alle.Where(x => !x.Alt).OrderBy(x => Math.Abs(x.Bpm - s.Bpm)).FirstOrDefault() ?? alle[0]; }
}
}
