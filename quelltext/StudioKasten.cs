// Der Bausteinkasten vom Studio: Schlagzeuge, sechs Stile mit je sieben Mustern, Extras und der Beispielsong. Alles selbst geschrieben
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
static class StudioKasten {
    public const string Trommeln = "Trommeln"; static Instrument Set(string n, string symbol, int prog, double pegel) { return new Instrument { Gruppe = Trommeln, Name = n, Symbol = symbol, Datei = Klang.Standard, Bank = 128, Programm = prog, Pegel = (float)pegel }; }
    // Ganze Schlagzeuge mit der üblichen Belegung (36 große Trommel, 38 kleine, 42 Hi-Hat)
    public static readonly Instrument[] Sets = { Set("Pop-Schlagzeug", "drum-kit", 0, 1.25), Set("Rock-Schlagzeug", "drum-kit", 16, 1.1), Set("Hip-Hop-Maschine", "vintage-robot", 25, 1.2), Set("Disco-Maschine", "vintage-robot", 26, 1.1), Set("Roboter-Schlagzeug", "vintage-robot", 24, 1.2), Set("Besen-Schlagzeug", "drum-kit", 40, 1.4), Set("Orchester-Schlagzeug", "drum", 48, 1.3) };
    // Zeilen im Schlagzeugraster
    public static readonly KeyValuePair<int, string>[] Zeilen = { Z(49, "Becken"), Z(46, "Hi-Hat offen"), Z(42, "Hi-Hat zu"), Z(39, "Klatschen"), Z(48, "Tom hoch"), Z(43, "Tom tief"), Z(38, "Snare"), Z(36, "Bassdrum") }; static KeyValuePair<int, string> Z(int m, string n) { return new KeyValuePair<int, string>(m, n); }
    public static readonly string[] Stile = { "Pop", "Hip-Hop", "Disco", "Küste", "Traum", "Videospiel", "Extras" };

    // Schreibweise: Schlagzeug je Zeile "Nummer:X...x..." in Sechzehnteln (X laut, x leise, o mittel). Töne "C4+E4-2 .-4" = Klang oder Pause mit Länge in Sechzehnteln, ! laut, ? leise
    static readonly string[][] roh = {
        T("Pop|beat|Pop-Beat|Pop-Schlagzeug", "36:X.....x.X.......X.....x.X..x....", "38:....X.......X.......X.......X...", "42:x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x."),
        T("Pop|beat|Refrain-Beat|Rock-Schlagzeug", "49:o...............................", "36:X..X..X.X..X..X.X..X..X.X..X..x.", "38:....X.......X.......X.......X.xx", "51:x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.x."),
        T("Pop|bass|Pop-Bass|E-Bass", "C2-3 C2-3 C2-2 C2-4 E2-2 G2-2"),
        T("Pop|akkorde|Klavier-Akkorde|Flügel", "C4+E4+G4-4! C4+E4+G4-2? C4+E4+G4-4 C4+E4+G4-2? C4+E4+G4-4"),
        T("Pop|akkorde|Zupfgitarre|Gitarre", "C3-2! G3-2 C4-2 E4-2 G4-2! E4-2 C4-2 G3-2"),
        T("Pop|melodie|Ohrwurm|Xylophon", "E5-2 G5-2 G5-4! E5-2 D5-2 C5-4 D5-2 E5-2 G5-4! D5-8 E5-2 G5-2 A5-4! C6-2 A5-2 G5-4 A5-2 G5-2 E5-2 D5-2 C5-8!"),
        T("Pop|melodie|Refrain|Saxophon", "G4-6 E4-2 C5-6! A4-2 G4-8 .-4 D4-2 E4-2 A4-6! G4-2 E4-4 G4-4 C5-6! A4-2 G4-8"),

        T("Hip-Hop|beat|Kopfnicker|Hip-Hop-Maschine", "36:X..X......X.....X..X...X..X.....", "38:....X.......X.......X.......X...", "42:x.x.x.xxx.x.x.x.x.x.x.xxx.x.xxxx"),
        T("Hip-Hop|beat|Späti-Beat|Hip-Hop-Maschine", "36:X......X..X.....X.....X...X.....", "39:........X...............X.......", "42:x.x.x.x.xxx.x.x.x.x.x.x.xxxxx.x.", "46:..............o................."),
        T("Hip-Hop|bass|Tiefer Wumms|Synth-Bass", "C2-3! C2-3 .-4 C2-2 G1-4"),
        T("Hip-Hop|akkorde|Samt-Akkorde|80er E-Piano", "C4+E4+G4+B4-6 .-2 C4+E4+G4+B4-2? .-6"),
        T("Hip-Hop|akkorde|Zupfmuster|Gezupfte Geigen", "C4-2! E4-2 G4-2 E4-2 B4-2! G4-2 E4-2 G4-2"),
        T("Hip-Hop|melodie|Nachtfahrt|Kalimba", "A4-3! G4-3 E4-2 .-8 D4-3 E4-3 G4-2 .-8 A4-3! C5-3 A4-2 G4-4 E4-4 D4-4 C4-4 .-8"),
        T("Hip-Hop|melodie|Flötenhaken|Panflöte", "E5-1 .-1 E5-2! D5-2 C5-2 A4-4 .-4 G4-2 A4-2 C5-4! .-8 E5-1 .-1 E5-2! D5-2 C5-2 A4-4 .-4 G4-2 E4-2 G4-4 A4-8"),

        T("Disco|beat|Tanzfläche|Disco-Maschine", "36:X...X...X...X...", "39:....X.......X...", "46:..o...o...o...o.", "42:xx.xxx.xxx.xxx.x"),
        T("Disco|beat|Glitzer|Disco-Maschine", "36:X...X...X...X...X...X...X...X.X.", "38:....X.......X.......X.......X..x", "54:x.xxx.xxx.xxx.xxx.xxx.xxx.xxx.xx", "63:...x..x....x..x....x..x....x..x."),
        T("Disco|bass|Hüpf-Bass|Synth-Bass", "C2-2 C3-2! C2-2 C3-2! C2-2 C3-2! C2-2 C3-2!"),
        T("Disco|akkorde|Geigenstöße|Streichorchester", ".-4 C5+E5+G5-2! .-2 .-2 C5+E5+G5-2 .-4"),
        T("Disco|akkorde|Funk-Gitarre|E-Gitarre", "C4+E4+G4-1! .-1 C4+E4+G4-1? C4+E4+G4-1? .-2 C4+E4+G4-1! .-1 C4+E4+G4-1 .-1 C4+E4+G4-1? C4+E4+G4-1! .-4"),
        T("Disco|melodie|Diskokugel|Synth-Bläser", "C5-2! .-2 C5-1 .-1 D5-2 E5-4! .-4 D5-2! .-2 D5-1 .-1 E5-2 G4-4 .-4 A4-2 C5-2 D5-2 E5-2 G5-4! E5-4 D5-2 C5-2 A4-4 C5-8!"),
        T("Disco|akkorde|Raketenlauf|Glockenspiel", "C5-1! E5-1 G5-1 C6-1 G5-1 E5-1 C5-1 G4-1 C5-1! E5-1 G5-1 C6-1 G5-1 E5-1 C5-1 G4-1"),

        T("Küste|beat|Deich-Stampfer|Pop-Schlagzeug", "36:X.......X.......", "39:....X.......X...", "54:..x...x...x...x.", "37:x.......x......."),
        T("Küste|beat|Kutter-Marsch|Besen-Schlagzeug", "36:X...X...X...X...X...X...X...X...", "38:..o...o...o.x.xx..o...o...o.xxxx", "51:x...x...x...x...x...x...x...x..."),
        T("Küste|bass|Dicke Tuba|Blasorchester", "C2-3! .-1 G1-3 .-1 C2-3! .-1 G1-3 .-1"),
        T("Küste|akkorde|Quetschkommode|Akkordeon", ".-2 C4+E4+G4-2 .-2 C4+E4+G4-2 .-2 C4+E4+G4-2 .-2 C4+E4+G4-2"),
        T("Küste|akkorde|Schunkel-Akkorde|Akkordeon", "C4+E4+G4-6! C4+E4+G4-2 C4+E4+G4-8"),
        T("Küste|melodie|Moin-Lied|Akkordeon", "G4-2 C5-2! C5-2 D5-2 E5-4! C5-4 D5-2 E5-2 D5-2 C5-2 A4-4 G4-4 A4-2 C5-2! C5-2 D5-2 E5-4 G5-4! E5-2 D5-2 C5-2 D5-2 C5-8!"),
        T("Küste|melodie|Möwentanz|Geige", "C5-1 D5-1 E5-2! G5-2 E5-2 D5-1 E5-1 D5-2 C5-4 D5-1 E5-1 D5-2! C5-2 A4-2 G4-4 .-4 A4-1 C5-1 D5-2 E5-2 G5-2 A5-2! G5-2 E5-4 G5-1 E5-1 D5-2 E5-2 D5-2 C5-8!"),

        T("Traum|beat|Wattwandern|Besen-Schlagzeug", "36:o.........x.....", "37:....x.......x...", "70:x.x.x.x.x.x.x.x."),
        T("Traum|beat|Sommerregen|Besen-Schlagzeug", "51:o...x.x.x...x.x.o...x.x.x...xxx.", "36:o...............o.........x.....", "38:........x...............x......."),
        T("Traum|bass|Cello-Boden|Cello", "C3-8 G2-8?"),
        T("Traum|akkorde|Harfenwelle|Harfe", "C3-2! G3-2 C4-2 E4-2 G4-2! C5-2 G4-2 E4-2"),
        T("Traum|akkorde|Wolkenteppich|Streichorchester", "C4+E4+G4+C5-16?"),
        T("Traum|melodie|Sternschnuppe|Spieluhr", "G5-6 E5-2 C6-8! D6-6 C6-2 G5-8 A5-6 C6-2 E6-4! D6-4 C6-8 A5-4 G5-4"),
        T("Traum|melodie|Schlaflied|Querflöte", "E5-8 G5-8 D5-12 E5-4 C5-8 A4-4 C5-4 A4-4 C5-4 G4-8"),

        T("Videospiel|beat|Pixel-Beat|Roboter-Schlagzeug", "36:X...X.X.X...X...", "38:....X.......X..x", "42:x.xxx.xxx.xxx.xx"),
        T("Videospiel|beat|Level zwei|Roboter-Schlagzeug", "36:X.X...X.X.X...X.X.X...X.X.X.X.X.", "38:....X..x....X..x....X..x....XxXx", "46:..x...x...x...x...x...x...x...x."),
        T("Videospiel|bass|Sprung-Bass|Videospiel", "C3-1! .-1 C3-1 C3-1 C4-1! .-1 C3-2 C3-1! .-1 C3-1 C3-1 C4-1! .-1 C3-2"),
        T("Videospiel|akkorde|Turbo-Akkorde|Videospiel", "C4-1 E4-1 G4-1 C5-1! C4-1 E4-1 G4-1 C5-1! C4-1 E4-1 G4-1 C5-1! C4-1 E4-1 G4-1 C5-1!"),
        T("Videospiel|akkorde|Raumstation|Weltraum", "C4+E4+G4-16"),
        T("Videospiel|melodie|Extraleben|Videospiel", "C5-2! E5-2 G5-2 E5-2 C6-4! G5-4 D5-2 E5-2 G5-4! D5-2 E5-2 D5-4 A5-2! G5-2 E5-2 G5-2 A5-4 C6-4! A5-2 G5-2 E5-2 D5-2 C5-8!"),
        T("Videospiel|melodie|Endgegner|Synth-Bläser", "A4-2! A4-2 C5-4 A4-2 G4-2 E4-4 D4-2 E4-2 G4-4 .-8 A4-2! A4-2 C5-4 D5-2 E5-2 G5-4! E5-4 D5-4 C5-8!"),

        T("Extras|beat|Trommelwirbel|Pop-Schlagzeug", "38:xoXo............", "48:....XoXo........", "45:........XoXo....", "41:............XoXX", "36:X...X...X...X..."),
        T("Extras|beat|Beckenschlag|Pop-Schlagzeug", "49:X...............", "36:X..............."),
        T("Extras|beat|Alle klatschen|Disco-Maschine", "39:....X.......X.X."),
        T("Extras|beat|Paukenschlag|Orchester-Schlagzeug", "41:X.......xxxxoooX", "49:X..............."),
        T("Extras|akkorde|Zaubertreppe|Harfe", "C4-1? D4-1? E4-1 G4-1 A4-1 C5-1 D5-1 E5-1 G5-1 A5-1 C6-1! D6-1 E6-1 G6-3!"),
        T("Extras|akkorde|Orchester-Knall|Orchester-Knall", "C4-4! .-12"),
        T("Extras|bass|Große Glocke|Große Glocken", "C5-16!") };
    static string[] T(string kopf, params string[] zeilen) { return new[] { kopf }.Concat(zeilen).ToArray(); }

    public static int Ton(string s) { int o = "C.D.EF.G.A.B".IndexOf(s[0]), i = 1; if (s[i] == '#') { o++; i++; } return o + 12 * (s[i] - '0' + 1); }
    public static List<LNote> Beat(IEnumerable<string> zeilen, out double lang) { var l = new List<LNote>(); lang = 4; foreach (var z in zeilen) { int m = int.Parse(z.Substring(0, 2)); lang = (z.Length - 3) / 4.0; for (int i = 3; i < z.Length; i++) if (z[i] != '.') l.Add(new LNote { T = (i - 3) / 4.0, D = .25, M = m, V = z[i] == 'X' ? 108 : z[i] == 'o' ? 86 : 64 }); } return l; }
    static List<LNote> Toene(string s, out double lang) { var l = new List<LNote>(); double t = 0; foreach (var w in s.Split(' ')) { int i = w.IndexOf('-'); char e = w[w.Length - 1]; int v = e == '!' ? 104 : e == '?' ? 68 : 88; double d = int.Parse(w.Substring(i + 1).TrimEnd('!', '?')) / 4.0; if (w[0] != '.') foreach (var n in w.Substring(0, i).Split('+')) l.Add(new LNote { T = t, D = d, M = Ton(n), V = v }); t += d; } lang = t; return l; }
    // Ausgleich nach Messung, damit alle Bausteine ähnlich laut sind
    static readonly Dictionary<string, double> kraft = new Dictionary<string, double> { { "Schlaflied", .72 }, { "Sternschnuppe", 1.2 }, { "Orchester-Knall", 1.2 }, { "Wattwandern", 1.7 }, { "Sommerregen", 1.5 }, { "Alle klatschen", 1.2 }, { "Refrain", .92 }, { "Moin-Lied", .92 }, { "Deich-Stampfer", 1.15 } };
    static List<Muster> alle; static List<string> stil;
    public static List<Muster> Alle(List<Instrument> instrumente) {
        if (alle != null) return alle; var l = new List<Muster>(); stil = new List<string>(); foreach (var r in roh) { var k = r[0].Split('|'); double lang; var no = k[1] == "beat" ? Beat(r.Skip(1), out lang) : Toene(r[1], out lang); var i = Sets.Concat(instrumente).FirstOrDefault(x => x.Name == k[3]) ?? instrumente[0]; double f; if (!kraft.TryGetValue(k[2], out f)) f = k[3] == "Besen-Schlagzeug" ? 1.35 : 1; foreach (var n in no) n.V = (int)Math.Max(1, Math.Min(127, n.V * f));
            l.Add(new Muster { Id = (k[0] == "Extras" ? "x-" : "m-") + k[2].Replace(' ', '-').ToLowerInvariant(), Name = k[2], Art = k[1], Folgt = k[1] != "beat", Lang = lang, Noten = no, Mit = i }); stil.Add(k[0]); } return alle = l; }
    public static IEnumerable<Muster> Stil(string s, List<Instrument> i) { return Alle(i).Where((m, n) => stil[n] == s); }

    // Liegt beim ersten Öffnen schon da: acht Takte, erst ruhig, dann mit allen
    public static void Beispiel(Studio s, List<Instrument> instrumente) {
        s.Leere(); s.Name = "Moin, Studio"; s.SetzeTempo(104); s.SetzeStimmung(0); var a = Alle(instrumente); Action<string, int, double, double, int> lege = (n, spur, von, lang, um) => s.Bausteine.Add(new Baustein { M = a.First(x => x.Name == n), Spur = spur, Start = von * 4, Lang = lang * 4, Stufen = um });
        lege("Pop-Beat", 0, 0, 4, 0); lege("Refrain-Beat", 0, 4, 3, 0); lege("Trommelwirbel", 0, 7, 1, 0); lege("Pop-Bass", 1, 2, 6, 0); lege("Klavier-Akkorde", 2, 0, 8, 0); lege("Zupfgitarre", 3, 4, 4, 0); lege("Ohrwurm", 4, 0, 4, 0); lege("Refrain", 4, 4, 4, 0); lege("Geigenstöße", 5, 4, 3, 0);
        s.Spuren[2].Laut = .6; s.Spuren[3].Laut = .6; s.Spuren[4].Echo = .3; s.Spuren[4].Hall = .4; s.Spuren[5].Laut = .5; s.Spuren[5].Hall = .5; s.Neu();
    }
}

// Zusätzliche Symbole fürs Studio, gezeichnet auf 256 x 256 wie die übrigen
static class StudioZeichen {
    static readonly Dictionary<string, string> w = new Dictionary<string, string> {
        { "st-drucker", "M76 32H180a8 8 0 0 1 8 8V72H68V40a8 8 0 0 1 8-8ZM44 84H212a24 24 0 0 1 24 24V172a8 8 0 0 1-8 8H200V148H56V180H28a8 8 0 0 1-8-8V108A24 24 0 0 1 44 84ZM196 104a12 12 0 1 0 0 24a12 12 0 0 0 0-24ZM72 164H184V216a8 8 0 0 1-8 8H80a8 8 0 0 1-8-8Z" },
        { "dj-zu", "M208 80H176V56a48 48 0 0 0-96 0V80H48A16 16 0 0 0 32 96V208a16 16 0 0 0 16 16H208a16 16 0 0 0 16-16V96A16 16 0 0 0 208 80ZM96 56a32 32 0 0 1 64 0V80H96ZM128 172a20 20 0 1 1 0-40a20 20 0 0 1 0 40Z" },
        { "dj-auf", "M208 80H96V56a32 32 0 0 1 62-11a8 8 0 0 0 15-6A48 48 0 0 0 80 56V80H48A16 16 0 0 0 32 96V208a16 16 0 0 0 16 16H208a16 16 0 0 0 16-16V96A16 16 0 0 0 208 80ZM128 172a20 20 0 1 1 0-40a20 20 0 0 1 0 40Z" },
        { "dj-platte", "M128 24A104 104 0 1 0 232 128A104 104 0 0 0 128 24ZM128 88a40 40 0 1 1 0 80a40 40 0 0 1 0-80ZM128 112a16 16 0 1 0 0 32a16 16 0 0 0 0-32Z" },
        { "dj-menge", "M72 72a28 28 0 1 0 0 56a28 28 0 0 0 0-56ZM184 72a28 28 0 1 0 0 56a28 28 0 0 0 0-56ZM128 104a32 32 0 1 0 0 64a32 32 0 0 0 0-64ZM24 200V176a40 40 0 0 1 56-37a56 56 0 0 0-10 61ZM232 200V176a40 40 0 0 0-56-37a56 56 0 0 1 10 61ZM80 224a48 48 0 0 1 96 0Z" },
        { "fe-mehr", "M128 104a24 24 0 1 0 0 48a24 24 0 0 0 0-48ZM56 104a24 24 0 1 0 0 48a24 24 0 0 0 0-48ZM200 104a24 24 0 1 0 0 48a24 24 0 0 0 0-48Z" },
        { "fe-effekt", "M104 36L125 99L188 120L125 141L104 204L83 141L20 120L83 99ZM196 20L205 47L232 56L205 65L196 92L187 65L160 56L187 47ZM196 164L205 191L232 200L205 209L196 236L187 209L160 200L187 191Z" },
        { "fe-kurve", "M32 178L84 126A32 32 0 1 1 137 126L175 158A32 32 0 0 1 199 150L222 104A12 12 0 0 1 243 114L220 161A32 32 0 1 1 160 177L121 144A32 32 0 0 1 101 143L49 195A12 12 0 0 1 32 178Z" },
        { "fe-einfuegen", "M200 40H164a40 40 0 0 0-72 0H56A16 16 0 0 0 40 56V216a16 16 0 0 0 16 16H200a16 16 0 0 0 16-16V56A16 16 0 0 0 200 40ZM128 40a24 24 0 0 1 24 24H104A24 24 0 0 1 128 40ZM200 216H56V56H88V80H168V56H200Z" },
        { "st-mikro", "M80 128V64a48 48 0 0 1 96 0v64a48 48 0 0 1-96 0ZM208 128a8 8 0 0 0-16 0a64 64 0 0 1-128 0a8 8 0 0 0-16 0a80.11 80.11 0 0 0 72 79.6V240a8 8 0 0 0 16 0V207.6A80.11 80.11 0 0 0 208 128Z" },
        { "st-kopie", "M216 32H88a8 8 0 0 0-8 8V80H40a8 8 0 0 0-8 8V216a8 8 0 0 0 8 8H168a8 8 0 0 0 8-8V176h40a8 8 0 0 0 8-8V40A8 8 0 0 0 216 32ZM208 160H176V88a8 8 0 0 0-8-8H96V48H208Z" },
        { "st-stift", "M227.31 73.37L182.63 28.68a16 16 0 0 0-22.63 0L36.69 152A15.86 15.86 0 0 0 32 163.31V208a16 16 0 0 0 16 16H92.69A15.86 15.86 0 0 0 104 219.31L227.31 96a16 16 0 0 0 0-22.63ZM192 108.68L147.31 64l24-24L216 84.68Z" },
        { "st-hoch", "M216.49 168.49a12 12 0 0 1-17 0L128 97L56.49 168.49a12 12 0 0 1-17-17l80-80a12 12 0 0 1 17 0l80 80A12 12 0 0 1 216.49 168.49Z" },
        { "st-runter", "M216.49 104.49l-80 80a12 12 0 0 1-17 0l-80-80a12 12 0 0 1 17-17L128 159l71.51-71.52a12 12 0 0 1 17 17Z" },
        { "st-tropfen", "M174 47.75a254.19 254.19 0 0 0-41.45-38.3a8 8 0 0 0-9.18 0A254.19 254.19 0 0 0 82 47.75C54.51 79.32 40 112.6 40 144a88 88 0 0 0 176 0C216 112.6 201.49 79.32 174 47.75Z" },
        { "st-anfang", "M52 40H72a8 8 0 0 1 8 8V208a8 8 0 0 1-8 8H52a8 8 0 0 1-8-8V48a8 8 0 0 1 8-8ZM212 47V209a12 12 0 0 1-18.4 10.1L100 138a12 12 0 0 1 0-20l93.6-81.1A12 12 0 0 1 212 47Z" },
        { "st-vor", "M224 48V104a12 12 0 0 1-12 12H156a12 12 0 0 1 0-24h26L164 75A76 76 0 1 0 166 182a12 12 0 0 1 17 17A100 100 0 1 1 181 58L200 76V48a12 12 0 0 1 24 0Z" },
        { "st-schere", "M76 40a36 36 0 1 0 22 64.5L118 118L98 131.500A36 36 0 1 0 111.500 151.500L226 74a12 12 0 0 0-13.500-20L139.500 103.500L108.500 82.500A36 36 0 0 0 76 40ZM76 64a12 12 0 1 1 0 24a12 12 0 0 1 0-24ZM76 168a12 12 0 1 1 0 24a12 12 0 0 1 0-24ZM162 133L226 182a12 12 0 0 1-13.500 20L141 147Z" },
        { "st-echo", "M36 88H60a8 8 0 0 1 8 8v64a8 8 0 0 1-8 8H36a8 8 0 0 1-8-8V96a8 8 0 0 1 8-8ZM96 60h20a8 8 0 0 1 8 8V188a8 8 0 0 1-8 8H96a8 8 0 0 1-8-8V68a8 8 0 0 1 8-8ZM152 88h14a8 8 0 0 1 8 8v64a8 8 0 0 1-8 8H152a8 8 0 0 1-8-8V96a8 8 0 0 1 8-8ZM202 108h8a8 8 0 0 1 8 8v24a8 8 0 0 1-8 8h-8a8 8 0 0 1-8-8V116a8 8 0 0 1 8-8Z" },
        { "st-hall", "M128 24L24 92V224H72V140a56 56 0 0 1 112 0V224H232V92ZM128 108a32 32 0 0 0-32 32V224h64V140A32 32 0 0 0 128 108Z" },
        { "st-raster", "M40 40H104V104H40ZM152 40H216V104H152ZM40 152H104V216H40ZM152 152H216V216H152Z" },
        { "st-note-datei", "M213.660 82.340l-56-56A8 8 0 0 0 152 24H56A16 16 0 0 0 40 40V216a16 16 0 0 0 16 16H200a16 16 0 0 0 16-16V88A8 8 0 0 0 213.660 82.340ZM164 140a8 8 0 0 1-10.500 7.600L140 143V180a24 24 0 1 1-16-22.600V132a8 8 0 0 1 10.500-7.600l24 8A8 8 0 0 1 164 140Z" },
        { "st-wuerfel", "M60 32H196a28 28 0 0 1 28 28V196a28 28 0 0 1-28 28H60a28 28 0 0 1-28-28V60a28 28 0 0 1 28-28ZM86 68a18 18 0 1 0 0 36a18 18 0 0 0 0-36ZM170 68a18 18 0 1 0 0 36a18 18 0 0 0 0-36ZM128 110a18 18 0 1 0 0 36a18 18 0 0 0 0-36ZM86 152a18 18 0 1 0 0 36a18 18 0 0 0 0-36ZM170 152a18 18 0 1 0 0 36a18 18 0 0 0 0-36Z" },
        { "st-lupe", "M116 28a88 88 0 1 0 54 157.5l40 40a12 12 0 0 0 17-17l-40-40A88 88 0 0 0 116 28ZM116 52a64 64 0 1 1 0 128a64 64 0 0 1 0-128Z" },
        { "st-person", "M128 28A50 50 0 1 1 128 128A50 50 0 1 1 128 28ZM128 146C182 146 222 178 228 220C229 225 225 230 219 230H37C31 230 27 225 28 220C34 178 74 146 128 146Z" },
        { "st-gross", "M40 40H112V64H81L112 95L95 112L64 81V112H40ZM216 216H144V192H175L144 161L161 144L192 175V144H216ZM216 40V112H192V81L161 112L144 95L175 64H144V40ZM40 216V144H64V175L95 144L112 161L81 192H112V216Z" },
        { "st-lupe-plus", "M116 28a88 88 0 1 0 54 157.500l40 40a12 12 0 0 0 17-17l-40-40A88 88 0 0 0 116 28ZM116 52a64 64 0 1 1 0 128a64 64 0 0 1 0-128ZM104 84h24v20h20v24H128v20H104V128H84V104h20Z" },
        { "st-herz", "M128 216C92 184 28 144 28 88C28 48 56 32 80 32C104 32 120 46 128 64C136 46 152 32 176 32C200 32 228 48 228 88C228 144 164 184 128 216Z" },
        { "st-lupe-minus", "M116 28a88 88 0 1 0 54 157.500l40 40a12 12 0 0 0 17-17l-40-40A88 88 0 0 0 116 28ZM116 52a64 64 0 1 1 0 128a64 64 0 0 1 0-128ZM84 104h64v24H84Z" } };
    public static System.Windows.Media.Geometry Form(string n) { string d; return w.TryGetValue(n, out d) ? System.Windows.Media.Geometry.Parse("F0 " + d) : System.Windows.Media.Geometry.Empty; }
}
}
