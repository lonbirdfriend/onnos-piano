// Die Regler: aus Klangbeschreibung, vier Reglern und Klangfeld werden Werte für den Kanal. Reine Rechnung, dazu die Schicht im Klangmotor, die sie auf jeden Kanal legt
//
// Studio, Effekte und Feinheiten stellen weiter dieselben Kanalregler wie immer. Liegt auf dem Kanal ein Synth oder ist an seinen Reglern gedreht, rechnet die Schicht beides zusammen.
// Sonst geht alles unverändert durch, darum klingen alte Songs aufs Bit genau wie vorher. Echo, Looper, Vorhören, das eigene Keyboard und die Musikdatei gehen alle durch dieselbe Schicht.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
// Eine Ecke vom Klangfeld: ein Wort und was sich dort ändert. Cent dazu, Güte in dB dazu, Zeiten mal so lang
class Ecke { public string Wort; public double Fc, Guete, KTief, Wackeln, Hall, Schweben, Rest = 1, KAb = 1, An = 1, Ab = 1, Aus = 1, Tempo = 1; }

static class SynthRegler {
    // Links oben, rechts oben, links unten, rechts unten. Die Mitte ist der Klang, wie er gebaut ist
    static Ecke E(string w, Action<Ecke> tu) { var e = new Ecke { Wort = w }; tu(e); return e; }
    static readonly Dictionary<string, Ecke[]> ecken = new Dictionary<string, Ecke[]> {
        { "bass", new[] { E("Rund", e => { e.Fc = -1100; e.KTief = -900; e.An = 2; e.Guete = -3; }), E("Knurrig", e => { e.Fc = 700; e.Guete = 6; e.KTief = 1300; e.KAb = 1.5; }), E("Trocken", e => { e.Ab = .3; e.Rest = .12; e.Aus = .4; e.KAb = .5; }), E("Blubbernd", e => { e.Wackeln = .55; e.Guete = 4; e.Fc = -500; }) } },
        { "flaeche", new[] { E("Nebel", e => { e.Fc = -1700; e.Hall = .35; e.An = 2; e.Aus = 1.5; }), E("Sonne", e => { e.Fc = 1900; e.Schweben = .3; e.Guete = 1; }), E("Ganz nah", e => { e.An = .12; e.Aus = .25; e.Fc = 300; }), E("Wellen", e => { e.Wackeln = .5; e.Schweben = .35; e.Hall = .15; }) } },
        { "lead", new[] { E("Sanft", e => { e.Fc = -1500; e.An = 7; e.Guete = -3; e.KTief = -600; }), E("Frech", e => { e.Fc = 1100; e.Guete = 4; e.KTief = 1000; }), E("Getupft", e => { e.Ab = .16; e.Rest = .03; e.Aus = .6; e.KAb = .6; }), E("Verträumt", e => { e.Hall = .4; e.Schweben = .3; e.Aus = 5; e.Wackeln = .2; }) } },
        { "zupfer", new[] { E("Holzig", e => { e.Fc = -1300; e.Ab = .55; e.KTief = -400; }), E("Glitzernd", e => { e.Fc = 2000; e.Guete = 2; e.Schweben = .2; }), E("Kurz", e => { e.Ab = .3; e.Aus = .35; e.KAb = .5; }), E("Weit weg", e => { e.Ab = 1.9; e.Aus = 3.5; e.Hall = .45; e.Schweben = .3; e.Fc = -300; }) } },
        { "glocke", new[] { E("Samt", e => { e.Fc = -1900; e.An = 8; }), E("Eis", e => { e.Fc = 1500; e.Hall = .2; e.Schweben = .25; }), E("Teelöffel", e => { e.Ab = .25; e.Aus = .3; e.Fc = 500; }), E("Kirchturm", e => { e.Ab = 1.9; e.Aus = 2.5; e.Hall = .5; e.Fc = -500; }) } },
        { "effekt", new[] { E("Hinterm Deich", e => { e.Fc = -1700; e.Hall = .5; e.An = 1.5; }), E("Direkt am Ohr", e => { e.Fc = 1500; e.Aus = .4; e.Guete = 1; }), E("Zappelig", e => { e.Wackeln = .5; e.Tempo = 2.4; }), E("Endlos", e => { e.Aus = 3.5; e.Ab = 3; e.Hall = .3; e.Tempo = .5; }) } },
        { "", new[] { E("Hell und klar", e => { e.Fc = 1; }), E("Weit weg", e => { e.Hall = .5; e.Aus = 2.5; e.Fc = -.25; }), E("Kuschelig", e => { e.Fc = -.55; e.An = 1.5; }), E("Verträumt", e => { e.Hall = .3; e.Schweben = .6; e.Wackeln = .35; e.Aus = 2; }) } } }; // gewöhnliche Instrumente: Fc ist hier wie der Regler Hell
    public static Ecke[] Ecken(Instrument i) { return ecken[i != null && i.Synth != null ? i.Synth.Art : ""]; }
    // Wörter für die vier Ecken: links oben, rechts oben, links unten, rechts unten
    public static string[] EckWorte(Instrument i) { return Ecken(i).Select(e => Spr.T(e.Wort)).ToArray(); }
    // Von der Mitte aus gleichmäßig nach außen, an den Rändern der Mittelweg der beiden Ecken
    static Ecke Feld(Ecke[] l, Dreh g) {
        if (g == null || Math.Abs(g.X - .5) < .002 && Math.Abs(g.Y - .5) < .002) return null; double r = 2 * Math.Max(Math.Abs(g.X - .5), Math.Abs(g.Y - .5)); double[] w = { (1 - g.X) * (1 - g.Y) * r, g.X * (1 - g.Y) * r, (1 - g.X) * g.Y * r, g.X * g.Y * r }; var e = new Ecke { }; double rest = 0, kab = 0, an = 0, ab = 0, aus = 0, te = 0;
        for (int i = 0; i < 4; i++) { var x = l[i]; double v = w[i]; e.Fc += v * x.Fc; e.Guete += v * x.Guete; e.KTief += v * x.KTief; e.Wackeln += v * x.Wackeln; e.Hall += v * x.Hall; e.Schweben += v * x.Schweben; rest += v * Math.Log(x.Rest); kab += v * Math.Log(x.KAb); an += v * Math.Log(x.An); ab += v * Math.Log(x.Ab); aus += v * Math.Log(x.Aus); te += v * Math.Log(x.Tempo); }
        e.Rest = Math.Exp(rest); e.KAb = Math.Exp(kab); e.An = Math.Exp(an); e.Ab = Math.Exp(ab); e.Aus = Math.Exp(aus); e.Tempo = Math.Exp(te); return e; }

    static double Weg(double von, double bis, double t) { return Math.Exp(Math.Log(von) + (Math.Log(bis) - Math.Log(von)) * t); }
    static double Cent(double sek) { return Math.Max(-12000, 1200 * Math.Log(Math.Max(.0005, sek), 2)); } static double Eng(double x, double a, double b) { return x < a ? a : x > b ? b : x; }
    // So lang werden Anfang und Ende ganz oben, in Sekunden, je Klangart
    static readonly double[] langsam = { .35, 3.5, .9, .5, 1.2, 2.5 }, lange = { 1.2, 7, 2.8, 4, 9, 6 };
    // Der Klang, wie er mit diesen Reglern ist: dieselben Felder wie Synth. Damit kann die Oberfläche auch die Welle malen
    public static double[] Stellung(Synth s, Dreh g) {
        var w = new double[Synth.Felder.Length]; for (int i = 0; i < w.Length; i++) w[i] = s[i]; if (g == null) return w; int art = Math.Max(0, s.ArtNr); var f = Feld(ecken[s.Art], g);
        if (g.Hell > 0) { w[Synth.Filter] *= Math.Pow(2, 2.2 * g.Hell); w[Synth.KTief] *= 1 - .3 * g.Hell; }
        if (g.Anfang > 0) { w[Synth.An] = Weg(w[Synth.An], Math.Max(w[Synth.An], langsam[art]), g.Anfang); if (w[Synth.KTief] > 0) w[Synth.KAn] = Weg(w[Synth.KAn], Math.Max(w[Synth.KAn], langsam[art] * .7), g.Anfang); } else if (g.Anfang < 0) { w[Synth.An] = Weg(w[Synth.An], Math.Min(w[Synth.An], .002), -g.Anfang); w[Synth.KAn] = Weg(w[Synth.KAn], Math.Min(w[Synth.KAn], .002), -g.Anfang); }
        if (g.Ende > 0) { w[Synth.Aus] = Weg(w[Synth.Aus], Math.Max(w[Synth.Aus], lange[art]), g.Ende); if (w[Synth.Rest] < .5) w[Synth.Ab] *= Math.Pow(2.6, g.Ende); w[Synth.KAb] *= Math.Pow(1.6, g.Ende); } else if (g.Ende < 0) { w[Synth.Aus] = Weg(w[Synth.Aus], Math.Min(w[Synth.Aus], .05), -g.Ende); if (w[Synth.Rest] < .5) w[Synth.Ab] *= Math.Pow(.22, -g.Ende); w[Synth.KAb] *= Math.Pow(.45, -g.Ende); }
        double soll = s.Ziel == "ton" ? .55 : .75; if (g.Wackeln > 0) w[Synth.WTief] += (Math.Max(soll, w[Synth.WTief]) - w[Synth.WTief]) * g.Wackeln; else w[Synth.WTief] *= 1 + g.Wackeln;
        if (f != null) { w[Synth.Filter] *= Math.Pow(2, f.Fc / 1200); w[Synth.Guete] += f.Guete; w[Synth.KTief] += w[Synth.KTief] >= 0 ? Math.Max(-w[Synth.KTief], f.KTief) : 0; w[Synth.KAb] *= f.KAb; if (f.An > 1) w[Synth.An] = Math.Max(w[Synth.An], .006); w[Synth.An] *= f.An; if (f.An > 1) w[Synth.An] = Math.Min(w[Synth.An], Math.Max(s[Synth.An], langsam[art])); w[Synth.Ab] *= f.Ab; if (f.Rest < 1 && w[Synth.Rest] > .5) w[Synth.Ab] = Math.Min(w[Synth.Ab], Weg(w[Synth.Ab], .5, 1 - f.Rest)); w[Synth.Rest] *= f.Rest; w[Synth.Aus] *= f.Aus; w[Synth.WTief] += (Math.Max(soll, w[Synth.WTief]) - w[Synth.WTief]) * Math.Min(1, f.Wackeln * 1.4); w[Synth.WTempo] *= f.Tempo; w[Synth.Hall] = 1 - (1 - w[Synth.Hall]) * (1 - f.Hall); w[Synth.Schweben] = 1 - (1 - w[Synth.Schweben]) * (1 - f.Schweben); }
        for (int i = 0; i < w.Length; i++) w[i] = Eng(w[i], Synth.Felder[i].Von, Synth.Felder[i].Bis); w[Synth.Guete] = Math.Min(Math.Max(s[Synth.Guete], 9), w[Synth.Guete]); return w; }

    // Mittlere Stärke eines kurzen Tons, damit ein weicher Anfang oder ein schnelles Ende nicht einfach leiser ist
    static double Huelle(double[] w) { double q = 0, z = 0; const int n = 24; for (int i = 0; i < n; i++) { double t = (i + .5) * .6 / n, a = t < w[Synth.An] ? t / w[Synth.An] : 1, d = Math.Max(0, t - w[Synth.An] - w[Synth.Halte]), v = a * Math.Max(w[Synth.Rest], Math.Pow(10, -2 * d / w[Synth.Ab])); q += v * v; z++; } return 10 * Math.Log10(Math.Max(1e-5, q / z)); }
    static double Offen(Synth s, double[] w, double hell) { double c = w[Synth.KTief] * (w[Synth.KRest] + (1 - w[Synth.KRest]) * .45 * Math.Min(1, w[Synth.KAb] / .35)); return w[Synth.Filter] * Math.Pow(2, (hell + c) / 1200); }
    const double Grundpegel = 40; // cB. So viel Luft nach oben hat der Ausgleich
    // Was am Kanal steht (roh, vom Studio) und der Klang zusammen: aus[Generator]. gleiten: Cent, um die der Ton weiter unten oder oben anfängt
    public static void Rechne(Synth s, Dreh g, float[] roh, double bpm, double gleiten, double[] w, float[] aus) {
        double hell = Math.Min(0, (double)roh[8]) * .8, boden = 1200 * Math.Log(Math.Min(260, w[Synth.Filter]) / 8.176, 2), fc = Math.Max(boden, 1200 * Math.Log(w[Synth.Filter] / 8.176, 2) + hell), kt = w[Synth.KTief] * (hell < 0 ? Math.Max(.25, 1 + hell / 6000) : 1);
        double guete = Eng(w[Synth.Guete] * 10 + roh[9], 0, 150); double je = Math.Max(0, 1 - Math.Max(0, fc + kt - 13500) / 3000); aus[8] = (float)(Math.Min(14600, fc) - 13500); aus[9] = (float)guete; aus[11] = (float)kt; aus[7] = (float)(gleiten != 0 ? gleiten : w[Synth.TonTief]);
        aus[26] = (float)(Cent(w[Synth.KAn]) + 12000); aus[28] = (float)(Cent(gleiten != 0 ? Math.Max(.02, w[Synth.Gleiten]) : w[Synth.KAb]) + 12000); aus[29] = (float)(1000 * (1 - (gleiten != 0 ? 0 : w[Synth.KRest]))); aus[30] = (float)(Cent(w[Synth.KAus]) + 12000); if (gleiten != 0) aus[26] = 0;
        aus[34] = (float)(Cent(w[Synth.An]) + 12000); aus[35] = (float)(Cent(w[Synth.Halte]) + 12000); aus[36] = (float)(Cent(2.5 * w[Synth.Ab]) + 12000); aus[37] = (float)Eng(-200 * Math.Log10(Math.Max(1e-5, w[Synth.Rest])), 0, 1000); aus[38] = (float)(Cent(2.5 * w[Synth.Aus]) + 12000);
        double tief = w[Synth.WTief], hz = w[Synth.WTakt] > .01 ? bpm / 60 / w[Synth.WTakt] : w[Synth.WTempo]; aus[22] = (float)(1200 * Math.Log(Math.Max(.03, hz) / 8.176, 2)); aus[21] = (float)(Cent(w[Synth.WSpaet]) + 12000); aus[5] = s.Ziel == "ton" ? (float)(110 * tief * tief + 12 * tief) : 0; aus[10] = s.Ziel == "filter" ? (float)(2600 * tief) : 0; aus[13] = s.Ziel == "laut" ? (float)(75 * tief) : 0;
        // Gleich laut an jeder Stelle: Was der Filter wegnimmt, kommt oben wieder drauf, aber nicht grenzenlos
        var ur = s; double neutral = SynthBau.Hinter(ur, Offen(s, Eigen(s), 0), s[Synth.Guete]), jetzt = SynthBau.Hinter(ur, Offen(s, w, fc - 1200 * Math.Log(w[Synth.Filter] / 8.176, 2)), guete / 10), h = Huelle(w) - Huelle(Eigen(s)); double dazu = -neutral + .9 * (neutral - jetzt) - .55 * Eng(h, -9, 9); aus[48] = (float)Math.Max(0, Grundpegel - 10 * (Math.Min(11, dazu) + w[Synth.Laut]));
        aus[16] = (float)Math.Min(1000, roh[16] + 620 * w[Synth.Hall]); aus[15] = (float)Math.Min(1000, roh[15] + 800 * w[Synth.Schweben]); }
    // Wie viel Luft nach oben noch ist (cB), für die Prüfung: 0 heißt, lauter geht es nicht
    public static float Daempfung(Synth s, Dreh g) { var a = new float[64]; Rechne(s, g, new float[64], 104, 0, Stellung(s, g), a); return a[48]; }
    static double[] Eigen(Synth s) { return s.Eigen ?? (s.Eigen = Stellung(s, null)); }
    public static readonly int[] Gens = { 5, 7, 8, 9, 10, 11, 13, 15, 16, 21, 22, 26, 28, 29, 30, 34, 35, 36, 37, 38, 48 };

    // ---------- Gewöhnliche Instrumente ----------
    // Was in ihren Klangdateien steht (Timecent): Einschwingen, Ausklingen, Filter. Nur wer vom Üblichen abweicht (sofort da, 13500 offen)
    struct Sitz { public double An, Aus, Fc; } static readonly Dictionary<string, Sitz> sitze = Sitze("Flügel,-12000,-387|Klavier,-12000,-884|Altes Klavier,-12000,-182|Western-Saloon,-12000,-52,7931|80er E-Piano,-12000,-1586|Cembalo,-12000,0|Kirchenorgel,-12000,1783|Jazzorgel,-12000,-617|Rockorgel,-11959,-617|Akkordeon,-3986,-2657|Harfe,-12000,2786|Kalimba,-12000,316|Spieluhr,-12000,2169|Klingende Gläser,-12000,1200|Handpan,-12000,3600|Xylophon,-12000,4688|Glockenspiel,-12000,3216|Große Glocken,-12000,1200|Karibische Steel Drums,-12000,2400|Gitarre,-12000,702|Lagerfeuer-Gitarre,-11959,-281|Ukulele,-12000,-1817|E-Gitarre,-12000,165|Rockgitarre,-9173,-1586,10223|Banjo,-12000,-498,11914|E-Bass,-12000,-1200|Sitar,-12000,2604|Geige,-6814,-1586|Cello,-8857,-884|Streichorchester,-2772,638|Gezupfte Geigen,-12000,2400|Chor,-2470,1018|Blockflöte,-12000,-1586|Okarina,-12000,-1586|Querflöte,-5257,-2400|Panflöte,-8359,-2084|Klarinette,-12000,-1586|Saxophon,-12000,-1200|Trompete,-7973,-2470,9522|Blasorchester,-5257,-1122|Dudelsack,-12000,-1200|Schlagzeug,-12000,7973|Trommeln der Welt,-12000,7973|Elektro-Drums,-12000,7973|Pauken,-12000,2400|Videospiel,-12000,-1586|Weltraum,-12000,1902|Kobolde,-12000,2400|Kristallhöhle,-12000,1200|Traumwelt,-12000,1111|Himmelschor,-12000,1200|Maultrommel,-12000,0|Synth-Bass,-12000,-1200|Synth-Bläser,-12000,-1200|Orchester-Knall,-12000,702");
    static Dictionary<string, Sitz> Sitze(string s) { return s.Split('|').Select(x => x.Split(',')).ToDictionary(t => t[0], t => new Sitz { An = double.Parse(t[1]), Aus = double.Parse(t[2]), Fc = t.Length > 3 ? double.Parse(t[3]) : 13500 }); }
    static double Zu(double da, double soll, double t) { return (soll - da) * t; }
    public static readonly int[] GensPlatt = { 6, 8, 15, 16, 24, 34, 38, 61, 62 };
    // Nur Zuschläge auf das, was die Klangdatei und das Studio schon wollen
    public static void Rechne(Instrument i, Dreh g, float[] roh, float[] aus) {
        Sitz z; if (!sitze.TryGetValue(i.Name, out z)) z = new Sitz { An = -12000, Aus = i.Gruppe == EigeneKlaenge.Gruppe ? EigeneKlaenge.Nachklang : -1200, Fc = 13500 }; foreach (int x in GensPlatt) aus[x] = roh[x]; var f = Feld(ecken[""], g); double hell = g.Hell, an = g.Anfang, ende = g.Ende, wackeln = Math.Max(0, g.Wackeln), hall = 0, schweb = 0;
        if (f != null) { hell = Eng(hell + f.Fc, -1, 1); an = Eng(an + (f.An > 1 ? .35 * Math.Log(f.An, 2) : 0), -1, 1); ende = Eng(ende + .4 * Math.Log(f.Aus, 2), -1, 1); wackeln = Math.Min(1, wackeln + f.Wackeln); hall = f.Hall; schweb = f.Schweben; }
        if (hell < 0) aus[8] += (float)(6200 * hell);
        if (hell > 0) { aus[8] += (float)Math.Max(0, Zu(z.Fc, 13500, hell)); double hz = 40 * Math.Pow(9, hell), da = roh[62] > .5f ? 8.176 * Math.Pow(2, roh[61] / 1200) : 0; if (hz > da) { aus[61] = (float)(1200 * Math.Log(hz / 8.176, 2)); aus[62] = 1; } }
        double a0 = Math.Max(-12000, z.An + roh[34]), r0 = z.Aus + roh[38]; if (an > 0) aus[34] += (float)Zu(Math.Max(-9000, a0), Math.Max(a0, 300), an) + (float)(Math.Max(-9000, a0) - a0); else if (an < 0) aus[34] += (float)Zu(a0, Math.Min(a0, -9000), -an);
        if (ende > 0) aus[38] += (float)Zu(r0, Math.Max(r0, 3600), ende); else if (ende < 0) aus[38] += (float)Zu(r0, Math.Min(r0, -4500), -ende);
        if (wackeln > .004) { aus[6] += (float)(55 * wackeln); aus[24] += -700; } aus[16] = (float)Math.Min(1000, aus[16] + 620 * hall); aus[15] = (float)Math.Min(1000, aus[15] + 800 * schweb); }
}

partial class Klang {
    // Was auf einem Kanal liegt: der Klang, die Regler und was zuletzt an den Motor ging
    sealed class Kanalstand { public Instrument I; public Dreh G; public double[] W; public readonly float[] Aus = Enumerable.Repeat(float.NaN, 64).ToArray(), Neu = new float[64]; public int Ton = -1, Klingt = -1; public double Gleiten; }
    readonly float[][] roh = Enumerable.Range(0, 224).Select(x => new float[64]).ToArray(); readonly Kanalstand[] stand = new Kanalstand[224]; double tempo = 104;
    // Klangformung je Kanal: 8 Filter, 34 Einschwingen, 38 Ausklingen
    public void Formen(int k, int g, float v) { roh[k][g] = v; var s = stand[k]; if (s == null || !Schichtet(s, g)) { Fs.fluid_synth_set_gen(synth, k, g, v); return; } lock (s) Schicke(k, s); }
    static bool Schichtet(Kanalstand s, int g) { return Array.IndexOf(s.I.Synth != null ? SynthRegler.Gens : SynthRegler.GensPlatt, g) >= 0; }
    void Schicke(int k, Kanalstand s) { var l = s.I.Synth != null ? SynthRegler.Gens : SynthRegler.GensPlatt; if (s.I.Synth != null) SynthRegler.Rechne(s.I.Synth, s.G, roh[k], tempo, s.Gleiten, s.W, s.Neu); else SynthRegler.Rechne(s.I, s.G, roh[k], s.Neu); foreach (int g in l) if (s.Neu[g] != s.Aus[g]) { s.Aus[g] = s.Neu[g]; Fs.fluid_synth_set_gen(synth, k, g, s.Neu[g]); } }
    // Legt Klang und Regler auf einen Kanal. Wirkt auch auf Töne, die gerade klingen. Bei gewöhnlichen Instrumenten ohne verstellte Regler passiert nichts
    public void Dreh(int k, Instrument i, Dreh g) {
        var s = stand[k]; if (i == null || i.Synth == null && g == null) { if (s != null) { stand[k] = null; foreach (int x in s.I.Synth != null ? SynthRegler.Gens : SynthRegler.GensPlatt) Fs.fluid_synth_set_gen(synth, k, x, roh[k][x]); } return; }
        if (s == null || s.I.Synth == null != (i.Synth == null)) { if (s != null) Dreh(k, null, null); s = new Kanalstand { I = i }; } lock (s) { s.I = i; s.G = g; if (i.Synth != null) s.W = SynthRegler.Stellung(i.Synth, g); stand[k] = s; Schicke(k, s); } }
    // Wackeln im Takt richtet sich nach dem Tempo vom Song
    public double Tempo { get { return tempo; } set { if (Math.Abs(tempo - value) < .001) return; tempo = value; for (int k = 0; k < stand.Length; k++) { var s = stand[k]; if (s != null && s.I.Synth != null && s.I.Synth[Klavier.Synth.WTakt] > .01) lock (s) Schicke(k, s); } } }
    // Einstimmige Klänge: Der vorige Ton hört auf, der neue rutscht von ihm herüber
    void Einzeln(int k, int t, Kanalstand s) { lock (s) { if (s.Klingt >= 0 && s.Klingt != t) Fs.fluid_synth_noteoff(synth, k, s.Klingt); double von = s.Ton < 0 || s.Ton == t || s.W[Klavier.Synth.Gleiten] < .01 ? 0 : (s.Ton - t) * 100; if (von != s.Gleiten) { s.Gleiten = von; Schicke(k, s); } s.Ton = s.Klingt = t; } }
    // Klangdateien von Synths: höchstens so viele bleiben im Motor, die ältesten ohne Kanal gehen
    public const int SynthDateien = 16; readonly List<string> synthe = new List<string>(); public int SynthGeladen { get { lock (schloss) return synthe.Count; } }
    void SynthRaus(string neu) { synthe.Remove(neu); synthe.Add(neu); for (int i = 0; i < synthe.Count - 1 && synthe.Count > SynthDateien; ) { var f = synthe[i]; if (belegt.Any(b => b != null && b.StartsWith(f + "|", StringComparison.Ordinal))) { i++; continue; } int id; if (geladen.TryGetValue(f, out id)) { Fs.fluid_synth_sfunload(synth, id, 0); geladen.Remove(f); } synthe.RemoveAt(i); } }
    // Einen Kanal freigeben: Seine Klangdatei darf dann gehen
    public void Raeume(int k) { Dreh(k, null, null); if (belegt[k] != null) try { Stelle(k, Standard, 0, 0); } catch (Exception e) { Melde(e.Message); } }
}
}
