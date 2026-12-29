// Effekte je Baustein: jeder setzt an einer Stelle ein, hört an einer auf, und eine gezeichnete Kurve sagt dazwischen, wie stark er gerade ist
//
// Es gibt keine eigene Rechnerei am fertigen Ton: Der Ablauf dreht in jedem Schritt an den Reglern des Kanals (Filter, Tonhöhe, Seite, Hall, Lautstärke),
// Stottern und Echofahne stecken in den Tönen selbst. Darum klingt es live, beim Anhören und in der Musikdatei gleich.
// Was im Takt wackelt, richtet sich nach dem Schlag im Song. So bleibt es beim Teilen und Verschieben immer auf dem Raster.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Klavier {
class EffektArt {
    public string Id, Name, Symbol, Tipp, Farbe; public bool Kurvig = true; public double Stark = .8, Teil; public double[] Teile; /* wie schnell, in Schlägen. null = kein Takt */ public double Hinten; /* über 0: sitzt von allein so viele Schläge vor dem Ende */ public double[][] Form;
    static double[][] P(params double[] a) { var r = new double[a.Length / 2][]; for (int i = 0; i < r.Length; i++) r[i] = new[] { a[2 * i], a[2 * i + 1] }; return r; }
    public static readonly double[][][] Formen = { P(0, 0, 1, 1), P(0, 1, 1, 0), P(0, 0, .5, 1, 1, 0), P(0, 1, .5, 0, 1, 1), P(0, 0, .75, .05, 1, 1), P(0, 1, 1, 1) }; public static readonly string[] FormNamen = { "Steigt an", "Klingt ab", "Berg", "Tal", "Erst zum Schluss", "Immer gleich" };
    static readonly double[] schnell = { 1, .5, .25, .125 }, mittel = { 2, 1, .5, .25 }, langsam = { 8, 4, 2, 1 };
    public static readonly EffektArt[] Alle = {
        new EffektArt { Id = "dumpf", Name = "Unter Wasser", Symbol = "st-tropfen", Farbe = "#6C9BF5", Tipp = "Klingt dumpf und taucht dann auf, oder umgekehrt", Form = Formen[1], Stark = .9 },
        new EffektArt { Id = "duenn", Name = "Ausdünnen", Symbol = "ph-wave-sine-bold", Farbe = "#5CC8D7", Tipp = "Der Bass geht weg, bis nur noch die Höhen da sind", Form = Formen[0], Stark = .9 },
        new EffektArt { Id = "wobble", Name = "Wobble", Symbol = "sound-waves", Farbe = "#7DD181", Tipp = "Macht im Takt auf und zu, wie ein Wah-Wah", Form = Formen[5], Teil = .5, Teile = mittel },
        new EffektArt { Id = "hacken", Name = "Zerhacken", Symbol = "st-schere", Farbe = "#FF7A59", Tipp = "An, aus, an, aus, genau im Takt", Form = Formen[5], Stark = 1, Teil = .5, Teile = schnell },
        new EffektArt { Id = "stottern", Name = "Stottern", Symbol = "ph-repeat-bold", Farbe = "#FFC857", Tipp = "Ein kleines Stück kommt immer wieder", Kurvig = false, Form = Formen[5], Stark = 1, Teil = .25, Teile = schnell, Hinten = 1 },
        new EffektArt { Id = "stopp", Name = "Band-Stopp", Symbol = "ph-stop-fill", Farbe = "#F2708A", Tipp = "Wird langsam und tief, als zieht einer den Stecker", Form = Formen[0], Stark = 1, Hinten = 2 },
        new EffektArt { Id = "hoch", Name = "Hochziehen", Symbol = "st-hoch", Farbe = "#FFB454", Tipp = "Die Tonhöhe steigt, bis zu einer Oktave", Form = Formen[0], Stark = 1, Hinten = 4 },
        new EffektArt { Id = "leiern", Name = "Leiern", Symbol = "ph-shooting-star-fill", Farbe = "#C9A27E", Tipp = "Eiert wie eine alte Kassette", Form = Formen[5], Stark = .5, Teil = 1, Teile = mittel },
        new EffektArt { Id = "wandern", Name = "Wandern", Symbol = "ph-headphones-fill", Farbe = "#E3D26F", Tipp = "Läuft von links nach rechts und zurück", Form = Formen[5], Teil = 4, Teile = langsam },
        new EffektArt { Id = "pumpen", Name = "Pumpen", Symbol = "ph-metronome-fill", Farbe = "#FF5D6C", Tipp = "Macht auf jedem Schlag Platz für die Bassdrum", Form = Formen[5], Teil = 1, Teile = mittel },
        new EffektArt { Id = "hall", Name = "Hallwolke", Symbol = "st-hall", Farbe = "#B79CF2", Tipp = "Verschwindet in einem riesigen Raum", Form = Formen[0], Stark = .9, Hinten = 4 },
        new EffektArt { Id = "echo", Name = "Echofahne", Symbol = "st-echo", Farbe = "#4FD1B5", Tipp = "Die letzten Töne kommen immer wieder und werden leiser", Form = Formen[5], Hinten = 1 },
        new EffektArt { Id = "schweben", Name = "Schweben", Symbol = "ph-star-fill", Farbe = "#FF8FD0", Tipp = "Klingt breit und verträumt", Form = Formen[5] },
        new EffektArt { Id = "leise", Name = "Leiser", Symbol = "ph-speaker-high-fill", Farbe = "#9DB0C1", Tipp = "Wo die Kurve oben ist, wird es leise", Form = Formen[2], Stark = .9 } };
    public static EffektArt Such(string id) { foreach (var a in Alle) if (a.Id == id) return a; return null; }
    public static string TeilName(double t) { return t >= 8 ? "2 Takte" : t >= 4 ? "1 Takt" : t >= 2 ? "½" : t >= 1 ? "¼" : t >= .5 ? "⅛" : t >= .25 ? "1/16" : "1/32"; }
}
// Unveränderlich wie Fein. Von und Bis in Schlägen ab dem Anfang vom Baustein, Kurve: Punkte von 0 bis 1 zwischen Von und Bis, der erste bei 0, der letzte bei 1
class Effekt {
    public EffektArt Art; public double Von, Bis, Stark = 1, Teil; public double[][] Kurve; public const int Hoechstens = 12, Punkte = 60; public const double Kleinster = .0625;
    public Effekt Neu(Action<Effekt> tu) { var e = (Effekt)MemberwiseClone(); tu(e); return e; }
    public static Effekt Frisch(EffektArt a, double lang) { double von = a.Hinten > 0 ? lang - Math.Min(a.Hinten, lang / 2) : 0; return new Effekt { Art = a, Von = von, Bis = lang, Stark = a.Stark, Teil = a.Teil, Kurve = a.Form }; }
    // Die Kurve bei x zwischen 0 und 1
    public static double Hoehe(double[][] l, double x) { if (x <= l[0][0]) return l[0][1]; for (int i = 1; i < l.Length; i++) if (x < l[i][0]) { var a = l[i - 1]; var b = l[i]; return a[1] + (b[1] - a[1]) * (x - a[0]) / Math.Max(1e-9, b[0] - a[0]); } return l[l.Length - 1][1]; }
    // Wie stark er q Schläge nach dem Anfang vom Baustein ist
    public double Wert(double q) { return q < Von - 1e-9 || q > Bis + 1e-9 ? 0 : Stark * Hoehe(Kurve, (q - Von) / Math.Max(1e-9, Bis - Von)); }
    static string Z(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
    public string Text() { return Art.Id + ";" + Z(Von) + ";" + Z(Bis) + ";" + Z(Stark) + ";" + Z(Teil) + ";" + string.Join(",", Kurve.Select(p => Z(p[0]) + ":" + Z(p[1])).ToArray()); }
    static double Zahl(string s, double von, double bis) { double v; if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || double.IsInfinity(v)) throw new FormatException(); return Math.Max(von, Math.Min(bis, v)); }
    // null = den kennt diese Fassung nicht
    public static Effekt Lies(string s) {
        var t = s.Split(';'); var a = EffektArt.Such(t[0]); if (a == null) return null; if (t.Length < 6) throw new FormatException(); var e = new Effekt { Art = a, Von = Zahl(t[1], 0, Studio.MaxLang), Bis = Zahl(t[2], 0, Studio.MaxLang), Stark = Zahl(t[3], 0, 1), Teil = Zahl(t[4], 0, 16) }; if (e.Bis - e.Von < Kleinster / 2) return null; if (a.Teile != null && e.Teil < .06) e.Teil = a.Teil;
        var l = t[5].Split(',').Take(Punkte).Select(x => x.Split(':')).Select(x => { if (x.Length != 2) throw new FormatException(); return new[] { Zahl(x[0], 0, 1), Zahl(x[1], 0, 1) }; }).OrderBy(x => x[0]).ToArray(); e.Kurve = Rund(l); return e; }
    // Anfang und Ende gehören immer dazu
    static double[][] Rund(double[][] l) { if (l.Length == 0) return EffektArt.Formen[5]; var r = l.ToList(); if (r[0][0] > 1e-6) r.Insert(0, new[] { 0, r[0][1] }); if (r[r.Count - 1][0] < 1 - 1e-6) r.Add(new[] { 1, r[r.Count - 1][1] }); return r.ToArray(); }
    public Effekt PunktDazu(double x, double y, out int nr) { x = Math.Max(0, Math.Min(1, x)); var l = Kurve.ToList(); int i = l.FindIndex(p => Math.Abs(p[0] - x) < 1e-3); if (i < 0) { i = l.FindIndex(p => p[0] > x); l.Insert(i, null); } l[i] = new[] { i == 0 ? 0 : i == l.Count - 1 ? 1 : x, y }; nr = i; return Neu(e => e.Kurve = l.ToArray()); }
    public Effekt PunktZu(int nr, double x, double y) { var l = Kurve.ToArray(); x = nr == 0 ? 0 : nr == l.Length - 1 ? 1 : Math.Max(l[nr - 1][0] + .002, Math.Min(l[nr + 1][0] - .002, x)); l[nr] = new[] { x, Math.Max(0, Math.Min(1, y)) }; return Neu(e => e.Kurve = l); }
    public Effekt PunktWeg(int nr) { return nr <= 0 || nr >= Kurve.Length - 1 ? this : Neu(e => e.Kurve = Kurve.Where((p, i) => i != nr).ToArray()); }
    // Nur was zwischen a und b liegt, gezählt ab a. Beim Teilen klingt danach alles wie vorher
    public static Effekt[] Ausschnitt(Effekt[] l, double a, double b) {
        if (l == null) return null; var r = new List<Effekt>(); foreach (var e in l) { double v = Math.Max(a, e.Von), z = Math.Min(b, e.Bis), w = e.Bis - e.Von; if (z - v < Kleinster / 2) continue; double x0 = (v - e.Von) / w, x1 = (z - e.Von) / w; var k = new List<double[]> { new[] { 0, Hoehe(e.Kurve, x0) } }; k.AddRange(e.Kurve.Where(p => p[0] > x0 + 1e-6 && p[0] < x1 - 1e-6).Select(p => new[] { (p[0] - x0) / (x1 - x0), p[1] })); k.Add(new[] { 1, Hoehe(e.Kurve, x1) }); r.Add(e.Neu(n => { n.Von = v - a; n.Bis = z - a; if (x0 > 0 || x1 < 1) n.Kurve = k.ToArray(); })); } return r.Count == 0 ? null : r.ToArray(); }
    // Der Baustein ist länger oder kürzer geworden: Was über alles ging, geht weiter über alles, was am Ende saß, sitzt wieder am Ende
    public Effekt Gezogen(double alt, double neu) { double w = Bis - Von; return Neu(e => { if (Bis >= alt - .01) { e.Bis = neu; if (Von > .01) e.Von = Math.Max(0, neu - w); } else if (Bis > neu) { e.Bis = neu; if (Von > neu - Kleinster) e.Von = Math.Max(0, neu - w); } }); }
    public static Effekt[] Gezogen(Effekt[] l, double alt, double neu) { return l == null || Math.Abs(alt - neu) < 1e-9 ? l : l.Select(e => e.Gezogen(alt, neu)).ToArray(); }
}

partial class Ablauf {
    // Was zuletzt an den Klangmotor ging. NaN = weiß niemand
    readonly bool[] bunt = new bool[Bis_]; readonly int[] pegelEcho = Enumerable.Repeat(127, Bis_).ToArray(); readonly float[][] war = Enumerable.Range(0, 9).Select(i => Enumerable.Repeat(float.NaN, Bis_).ToArray()).ToArray(); readonly bool[] fremd = new bool[Bis_]; /* der Echokanal steht noch auf einer Echofahne */ const int gReso = 0, gFilter = 1, gHoch = 2, gGuete = 3, gTon = 4, gSeite = 5, gHall = 6, gSchweb = 7;
    void Unklar(int c) { for (int i = 0; i < war.Length; i++) war[i][c] = float.NaN; }
    bool Anders(int was, int c, double v, double ab) { float a = war[was][c]; if (Math.Abs(a - v) < ab) return false; war[was][c] = (float)v; return true; } // mit NaN ist der Vergleich immer falsch
    void Beide(int c, int g, double v, double echo) { k.Formen(c, g, (float)v); k.Formen(c + Studio.EchoAb, g, (float)echo); }
    static double Plus(double a, double b) { return 1 - (1 - a) * (1 - b); } static double Sinus(double x) { return Math.Sin(2 * Math.PI * x); }
    // Alle Effekte eines Kanals an dieser Stelle. laut gilt für Ton und Echo, trocken nur für den Ton. Hinter dem Baustein bleibt stehen, was zuletzt war, damit der Nachklang nicht springt
    void Effekte(int c, StudioSpur s, Teil t, double p, ref double laut, ref double trocken) {
        var f = t.Fein; var l = f == null ? null : f.Effekte; if (l == null) { if (bunt[c]) { bunt[c] = false; Unklar(c); Studio.Stelle(k, c, s, t); } return; } bunt[c] = true; if (f.Statt != null) s = Statt.Auf(s, f); p = Math.Min(p, t.BBis); double q = p - t.BVon, dumpf = 0, duenn = 0, reso = 0, ton = 0, seite = f.Seite, hall = Plus(s.Hall, f.Hall), schweb = Plus(s.Schweben, f.Schweben);
        for (int i = 0; i < l.Length; i++) { var e = l[i]; double v = e.Wert(q); if (v <= 0) continue; double u = e.Teil > 0 ? p / e.Teil : 0, ph = u - Math.Floor(u); switch (e.Art.Id) {
                case "dumpf": dumpf = Plus(dumpf, v); break; case "duenn": duenn = Plus(duenn, v); break; case "wobble": dumpf = Plus(dumpf, v * (.5 + .5 * Math.Cos(2 * Math.PI * ph))); reso = Math.Max(reso, 110 * v); break;
                case "hacken": { double r = Math.Min(.12, .03 / e.Teil); trocken *= 1 - v * (ph < .5 ? Math.Max(0, 1 - ph / r) * .5 : Math.Min(1, (ph - .5) / r)); break; } // weiche Kanten, sonst knackst es
                case "stopp": ton += v >= 1 ? -6000 : Math.Max(-6000, 1200 * Math.Log(1 - v, 2)); laut *= Math.Min(1, (1 - v) * 5); break; case "hoch": ton += 1200 * v; break; case "leiern": ton += v * (75 * Sinus(u) + 30 * Sinus(u * 2.7)); break;
                case "wandern": seite += v * Sinus(u); break; case "pumpen": trocken *= 1 - .92 * v * (1 - ph) * (1 - ph); break; case "hall": hall = Plus(hall, v); trocken *= 1 - .35 * v; break; case "schweben": schweb = Plus(schweb, v); break; case "leise": laut *= 1 - v; break; } }
        double d0 = Plus(s.Dumpf, Math.Max(0, -f.Farbe)), hell = Math.Max(0, f.Farbe), tief = -6200 * d0 - 7600 * dumpf * (1 - .8 * d0), hz = Math.Max(hell > .004 ? 150 * Math.Pow(12, hell) : 0, duenn > .004 ? 40 * Math.Pow(60, duenn) : 0);
        if (Anders(gFilter, c, tief, 8)) Beide(c, 8, tief, tief - 900); if (Anders(gReso, c, reso, 2)) Beide(c, 9, reso, reso); if (Anders(gTon, c, ton, .7)) Beide(c, 52, ton, ton); seite = 1000 * Math.Max(-1, Math.Min(1, seite)); if (Anders(gSeite, c, seite, 6)) Beide(c, 17, seite, seite);
        if (hz > 0 && Anders(gHoch, c, 1200 * Math.Log(hz / 8.176, 2), 8)) Beide(c, 61, war[gHoch][c], war[gHoch][c]); if (Anders(gGuete, c, hz > 0 ? 1 : 0, .5)) Beide(c, 62, hz > 0 ? 1 : 0, hz > 0 ? 1 : 0);
        if (Anders(gHall, c, hall, .008)) { double he = Math.Min(1, hall + .2); k.Regler(c, 91, (int)(127 * hall)); k.Regler(c + Studio.EchoAb, 91, (int)(127 * he)); Beide(c, 16, hall * 520, he * 520); } if (Anders(gSchweb, c, schweb, .008)) { foreach (int x in Zwei) k.Regler(c + x, 93, (int)(127 * schweb)); Beide(c, 15, schweb * 900, schweb * 900); } }
    static readonly int[] Zwei = { 0, Studio.EchoAb };
    // Wie laut das erste Echo eines Tons ist, 0 = keins. Der Echokanal steht so laut, wie der stärkste Echoeffekt es braucht, schwächere Stellen schlagen leiser an
    static double Echokraft(SEr n, StudioSpur sp) { if (n.Fein != null && n.Fein.Statt != null) sp = Statt.Auf(sp, n.Fein); double fest = n.Fein == null ? sp.Echo : Plus(sp.Echo, n.Fein.Echo), jetzt = Plus(fest, n.Echo); if (jetzt <= .02) return 0; double voll = n.Fein == null ? fest : Plus(fest, n.Fein.EchoEffekt); return .8 * (.15 + .7 * jetzt) / (.15 + .7 * voll); }
}

partial class Studio {
    static LNoteStueck Bei(List<SEr> l, double t) { for (int i = l.Count - 1; i >= 0; i--) if (l[i].T < t - 1e-6 && l[i].T + l[i].D > t + 1e-6) return new LNoteStueck { Da = true, N = l[i] }; return new LNoteStueck(); } struct LNoteStueck { public bool Da; public SEr N; }
    // Stottern, Echofahne und das Weiterlaufen einer Aufnahme nach einem Effekt, der sie schneller oder langsamer gemacht hat
    static List<SEr> Effekttoene(Baustein b, Instrument i, List<SEr> l) {
        var ef = b.Fein.Effekte; bool aufn = Fein.Aufnahme(b.M); foreach (var e in ef.Where(x => x.Art.Id == "stottern").OrderBy(x => x.Von)) l = Stottere(b, l, e, aufn);
        // Ein Loop ist höher gespielt zu früh zu Ende und läuft aus dem Takt. Darum setzt er auf jedem Schlag neu an und bleibt so im Rhythmus
        if (b.M.Art == "loop") foreach (var e in ef.Where(x => x.Art.Id == "hoch")) { double z = b.Start + Math.Min(e.Bis, b.Lang), ab = b.Fein.Ab % b.M.Lang, weit = Math.Pow(2, e.Stark); for (double t = b.Start + Math.Max(e.Von, .001); t < z - .05; t++) { var n = Bei(l, t); if (!n.Da) continue; l = l.Select(x => { if (x.T < t - 1e-6 && x.T + x.D > t) x.D = t - x.T; return x; }).ToList(); var w = Ab(n.N, t); w.Schnitt = true; w.Rein = Math.Max(0, Math.Min(w.Rein, b.M.Lang - ab - Math.Min(1, z - t) * weit)); l.Add(w); l = l.OrderBy(x => x.T).ToList(); } }
        if (aufn) foreach (var e in ef.Where(x => x.Art.Id == "stopp" || x.Art.Id == "hoch")) { double z = b.Start + e.Bis; if (e.Bis > b.Lang - .05) continue; var n = Bei(l, z); if (!n.Da) continue; l = l.Select(x => { if (x.T < z - 1e-6 && x.T + x.D > z) x.D = z - x.T; return x; }).ToList(); var w = Ab(n.N, z); w.Schnitt = true; l.Add(w); l = l.OrderBy(x => x.T).ToList(); }
        var echo = ef.Where(x => x.Art.Id == "echo").ToList(); if (echo.Count == 0) return l; if (!aufn) return l.Select(x => { foreach (var e in echo) x.Echo = Math.Max(x.Echo, e.Wert(x.T - b.Start)); return x; }).ToList();
        // Bei einer Aufnahme kommt das letzte Stück vor dem Ende immer wieder
        foreach (var e in echo) { double z = b.Start + Math.Min(e.Bis, b.Lang), v = e.Wert(Math.Min(e.Bis, b.Lang) - .01); var n = Bei(l, z - .01); if (!n.Da || v < .02) continue; double st = Math.Max(n.N.T, z - Math.Min(Ablauf.EchoWeite, e.Bis - e.Von)); var x = Ab(n.N, st); x.D = z - st; x.T = z - 1e-6; x.Fahne = true; x.Echo = v; x.Rein += b.Fein.Ab % b.M.Lang; x.Rate = KlangDatei.Rate(i.Datei); l.Add(x); } return l.OrderBy(x => x.T).ToList(); }
    // Derselbe Ton, ab hier gespielt. Bei einer Aufnahme merkt er sich, wie viel von ihr schon vorbei ist
    static SEr Ab(SEr x, double t) { double weg = t - x.T; x.Rein += weg; x.D -= weg; x.T = t; return x; }
    static List<SEr> Stottere(Baustein b, List<SEr> l, Effekt e, bool aufn) {
        double v = b.Start + e.Von, z = b.Start + Math.Min(e.Bis, b.Lang), h = e.Teil; if (z - v < .05 || h < .06) return l; var neu = new List<SEr>(); var drin = new List<SEr>(); double von = v; bool beat = b.M.Beat;
        if (!l.Any(x => x.T > v - 1e-3 && x.T < v + h - 1e-3 || !beat && x.T < v && x.T + x.D > v + .02)) { var erster = l.Where(x => x.T >= v && x.T < z).ToList(); if (erster.Count == 0) return l; von = v + Math.Floor((erster[0].T - v) / h + 1e-3) * h; } // da ist gerade Pause: dann das erste Stück, in dem etwas klingt
        foreach (var x in l) { double ende = x.T + x.D; if (x.T < v - 1e-3) { var a = x; if (ende > v && !beat) a.D = v - x.T; neu.Add(a); } if (x.T >= z - 1e-6) { neu.Add(x); continue; }
            if (x.T < von - 1e-3) { if (!beat && ende > von + .02) { var m = Ab(x, von); m.D = Math.Min(m.D, h); drin.Add(m); } } else if (x.T < von + h - 1e-3) { var m = x; m.D = Math.Min(m.D, von + h - x.T); drin.Add(m); } if (!beat && ende > z + .05) neu.Add(Ab(x, z)); }
        for (int r = 0; v + r * h < z - .02 && r < 4000 && neu.Count < Studio.HoechstToene; r++) /* so viel braucht kein echter Song */ foreach (var x in drin) { var m = x; m.T = v + r * h + (x.T - von); if (m.T > z - .02) continue; m.D = Math.Max(.05, Math.Min(m.D, z - m.T) - (aufn ? 0 : .01)); m.Schnitt = aufn; neu.Add(m); } return neu.OrderBy(x => x.T).ToList(); }
}
}
