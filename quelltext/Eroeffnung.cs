// Der Song, der beim allerersten Öffnen schon im Studio liegt. Er zeigt, was es gibt: benannte Teile, eigene Klänge, eine Spur, die pumpt, und einen Klang nur in einem Teil
// In Live klingt jede Kachel mit jeder anderen: Bass und Akkorde folgen dem führenden Teil, die Melodien nehmen nur C D E G A und bleiben über dem Grundakkord. Geprüft in EroeffnungProbe.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
// Ein Song als Tafel: oben die Teile, darunter je Spur eine Zelle pro Teil. Leere Zelle = Pause
class Songtafel {
    public class Teil { public string Name, Akkorde; public int Farbe; }
    public class Spur { public string Mit, Art; public string[][] Zellen; public string[] Namen; public Action<StudioSpur> Stellt; }
    public string Name; public double Bpm; public Teil[] Teile; public Spur[] Spuren; public Action<Studio> Danach;
    static readonly string[] akkorde = { "C", "Dm", "Em", "F", "G", "Am" };
    public void Lege(Studio s, List<Instrument> instrumente) {
        s.Leere(); s.Name = Spr.T(Name); s.SetzeTempo(Bpm); while (s.Spuren.Count > Spuren.Length) s.Spuren.RemoveAt(s.Spuren.Count - 1); while (s.Spuren.Count < Spuren.Length) s.Spuren.Add(new StudioSpur());
        var h = Teile.SelectMany(t => t.Akkorde.Split(' ')).Select(x => Array.IndexOf(akkorde, x)).ToArray(); for (int i = 0; i < Studio.MaxTakte; i++) s.Harmonie[i] = i < h.Length ? h[i] : s.Harmonie[i - 4];
        for (int n = 0; n < Spuren.Length; n++) {
            var sp = Spuren[n]; var mit = StudioKasten.Sets.Concat(SynthWerk.Alle).Concat(instrumente).First(i => i.Name == sp.Mit); if (sp.Art == "beat") s.Spuren[n].Set = mit; else s.Spuren[n].Mit = mit; if (sp.Stellt != null) sp.Stellt(s.Spuren[n]); double ab = 0;
            for (int t = 0; t < Teile.Length; t++) { double takte = Teile[t].Akkorde.Split(' ').Length * 4, lang; var z = sp.Zellen[t]; if (z != null) { var noten = sp.Art == "beat" ? StudioKasten.Beat(z, out lang) : StudioKasten.Toene(string.Join(" ", z), out lang); s.Bausteine.Add(new Baustein { Spur = n, Start = ab, Lang = takte, M = new Muster { Id = Muster.NeueId(), Name = Spr.T(sp.Namen[t]), Art = sp.Art, Folgt = sp.Art != "beat", Lang = lang, Mit = mit, Noten = noten } }); } ab += takte; } }
        s.SetzeTeile(Teile.Select(t => new SongTeil { Name = Spr.T(t.Name), Farbe = t.Farbe }).ToArray(), Teile.Select(t => t.Akkorde.Split(' ').Length).ToArray()); if (Danach != null) Danach(s); s.Neu(); }
}

partial class Studio { // Alle Teile auf einmal, für einen Song, der gerade erst gebaut wird. Kein Schritt fürs Rückgängig
    internal void SetzeTeile(SongTeil[] l, int[] takte) { songteile.Clear(); for (int i = 0; i < l.Length; i++) { l[i].Eigen = takte[i]; songteile.Add(l[i]); } schlussNr = l.Length; teileEigen = true; Neu(); }
}

static partial class StudioKasten {
    public static void Eroeffnung(Studio s, List<Instrument> instrumente) { eroeffnung.Lege(s, instrumente); }
    static Songtafel.Teil Abschnitt(string name, int farbe, string akkorde) { return new Songtafel.Teil { Name = name, Farbe = farbe, Akkorde = akkorde }; } static string[] Z(params string[] z) { return z; }
    // Der Ohrwurm im Refrain: dreimal derselbe Schritt, jedes Mal eine Stufe höher, dann nach Hause
    internal static readonly Songtafel eroeffnung = new Songtafel {
        Name = "Moin, Studio", Bpm = 116, Teile = new[] { Abschnitt("Intro", 5, "Am F C G"), Abschnitt("Strophe", 0, "Am F C G Am F C G"), Abschnitt("Refrain", 2, "F G Am C F G C C"), Abschnitt("Pause", 4, "Dm F Am G"), Abschnitt("Schluss", 6, "F G C C") },
        Spuren = new[] {
            new Songtafel.Spur { Mit = "Disco-Maschine", Art = "beat", Namen = new[] { "Anlauf", "Ruhiger Beat", "Tanzbeat", "Luft holen", "Letzte Runde" }, Zellen = new[] {
                Z("42:x...x...x...x...x...x...x...x...x.x.x.x.x.x.x.x.x.x.x.x.........", "38:........................................................x.x.xxoX", "36:................................o.......o.......o.......o......."),
                Z("36:X.....x.X.......X.....x.X..x....", "39:....X.......X.......X.......X...", "42:x.xxx.x.x.xxx.x.x.xxx.x.x.xxx.xx"),
                Z("49:o...............................................................", "36:X...X...X...X...X...X...X...X...X...X...X...X...X...X...X...X.X.", "39:....X.......X.......X.......X.......X.......X.......X.......X..x", "46:..o...o...o...o...o...o...o...o...o...o...o...o...o...o...o...o.", "42:x..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..xx..x"),
                Z("37:....x.......x.......x.......x.......x.......x.......x...........", "54:x...x...x...x...x...x...x...x...x...x...x...x...................", "48:................................................xoXo............", "45:....................................................xoXo........", "41:........................................................xoXoXXXX"),
                Z("49:o...............................................X...............", "36:X...X...X...X...X...X...X...X...X...X...X...X.X.X...............", "39:....X.......X.......X.......X.......X.......X.XX................", "46:..o...o...o...o...o...o...o...o...o...o...o...o.................") } },
            new Songtafel.Spur { Mit = "Gummistiefel-Bass", Art = "bass", Namen = new[] { "", "Bass", "Hüpfbass", "Bass ganz ruhig", "Bass zum Schluss" }, Zellen = new[] {
                null, Z("C3-6! C3-2 .-4 G3-2 C3-2", "C3-6! .-2 C3-2 .-2 G3-2 C4-2"), Z("C3-2! C4-2 C3-2 C4-2 C3-2! C4-2 G3-2 C4-2"), Z("C3-6 .-6 G3-4?"), Z("C3-2! C4-2 C3-2 C4-2 C3-2! C4-2 G3-2 C4-2", "C3-2! C4-2 C3-2 C4-2 C3-2! C4-2 G3-2 C4-2", "C3-2! C4-2 G3-2 C4-2 C3-4! G3-4", "C3-16!") } },
            new Songtafel.Spur { Mit = "Wattenmeer", Art = "akkorde", Stellt = p => { p.Pumpen = .6; p.Hall = .35; }, Namen = new[] { "Fläche", "Fläche leise", "Fläche weit", "Sonne kommt raus", "Fläche" }, Zellen = new[] {
                Z("C4+E4+G4+C5-16"), Z("C4+G4-16?"), Z("C4+E4+G4+C5-8! C4+E4+G4+C5-8"), Z("C4+G4-8 E4+C5-8"), Z("C4+E4+G4+C5-16 C4+E4+G4+C5-16 C4+E4+G4+C5-16 C4+E4+G4+C5-16") } },
            new Songtafel.Spur { Mit = "Flügel", Art = "akkorde", Stellt = p => p.Hall = .25, Namen = new[] { "", "Klavier dazwischen", "Klavier voll", "Klavier perlt", "Klavier zum Schluss" }, Zellen = new[] {
                null, Z(".-4 C4+E4+G4-2 .-4 C4+E4+G4-2? .-4"), Z("C4+E4+G4-3! C4+E4+G4-3 C4+E4+G4-4 C4+E4+G4-2? C4+E4+G4-4"), Z("C4-2 E4-2? G4-2? C5-2 G4-2? E4-2? G4-2? C5-2"), Z("C4+E4+G4-3! C4+E4+G4-3 C4+E4+G4-10", "C4+E4+G4-3! C4+E4+G4-3 C4+E4+G4-10", "C4+E4+G4-3! C4+E4+G4-3 C4+E4+G4-10", "C4+E4+G4+C5-16!") } },
            new Songtafel.Spur { Mit = "Möwe mit Meinung", Art = "melodie", Stellt = p => { p.Hall = .3; p.Echo = .25; }, Namen = new[] { "", "Erst mal ankommen", "Moin, moin", "", "Moin und tschüs" }, Zellen = new[] {
                null, Z(".-4 A4-2? A4-2? C5-4 A4-4?", "A4-4? C5-8 .-4", ".-4 G4-2? G4-2? C5-4 D5-4?", "D5-12 .-4", ".-4 A4-2? A4-2? C5-4 D5-4?", "C5-4 D5-4 C5-4? .-4", ".-4 G4-2? G4-2? C5-4 E5-4", "D5-12 .-4"),
                Z("C5-3! A4-3 C5-2 D5-4! .-4", "D5-3! C5-3 D5-2 E5-4! .-4", "E5-3! D5-3 E5-2 G5-4! E5-4", "D5-4 C5-4 G4-6 .-2", "C5-3! A4-3 C5-2 D5-4! .-4", "D5-3! C5-3 D5-2 E5-4! .-4", "G5-3! E5-3 D5-2 E5-2 D5-2 C5-4!", "C5-12 .-4"), null,
                Z("C5-3! A4-3 C5-2 D5-4! .-4", "D5-3! C5-3 D5-2 E5-4! .-4", "G5-3! E5-3 D5-2 E5-2 D5-2 C5-4!", "C5-14! .-2") } },
            new Songtafel.Spur { Mit = "Teestubenglocke", Art = "melodie", Stellt = p => { p.Hall = .45; p.Echo = .3; }, Namen = new[] { "Von weit her", "Antwort", "Glitzer", "Glocken allein", "Glocken zum Schluss" }, Zellen = new[] {
                Z("C5-3 A4-3 C5-2 D5-8", ".-16", "E5-3 D5-3 E5-2 G5-8", ".-8 D5-8?"), Z(".-16", ".-12 E5-2? G5-2?", ".-16", ".-8 G5-4? D5-4?"), Z(".-12 A5-2 G5-2?", ".-12 G5-2 A5-2?", ".-16", ".-14 G5-2?", ".-12 A5-2 G5-2?", ".-12 G5-2 A5-2?", ".-16", ".-6 G5-2? A5-2 G5-2 E5-4"),
                Z("A4-6 C5-2 D5-8", "C5-6 D5-2 A4-8", "C5-6 D5-2 E5-8", "G5-6 E5-2 D5-8"), Z(".-12 A5-2 G5-2?", ".-12 G5-2 A5-2?", ".-16", "C5-2 E5-2 G5-2 C6-10") } } },
        // Nur in der Pause: Das Wattenmeer macht auf und hallt weit, ohne zu pumpen
        Danach = s => { var t = s.SongTeile[3]; foreach (var x in new[] { "x:.85", "y:.12", "hall:.85", "pumpen:0" }) { var w = x.Split(':'); s.KlangHier(2, t, w[0], double.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture)); } } };
}
}
