// Ein Klang als Beschreibung: woraus er gemacht ist (Quelle) und wie er sich verhält (Regler). Nur Daten, Lesen und Schreiben; gebaut wird in SynthBau.cs, gestellt in SynthRegler.cs
// Quelle ändern heißt eine Klangdatei neu bauen, alles andere geht live über die Regler des Kanals
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Klavier {
class SynthFeld { public string Name; public double Von, Bis, Sonst; }

// Unveränderlich wie Fein: Wer dreht, bekommt einen neuen
class Synth {
    public const int Fassung = 1;
    public static readonly string[] Arten = { "bass", "flaeche", "lead", "zupfer", "glocke", "effekt" }, ArtNamen = { "Bass", "Fläche", "Lead", "Zupfer", "Glocke", "Effekt" }, Ziele = { "ton", "filter", "laut" };
    public static readonly string[] Wellen = { "sinus", "dreieck", "saege", "rechteck", "puls", "rauschen", "orgel", "stimme", "fm", "glas", "glocke", "holz", "saite", "aufnahme" };
    // Quelle, braucht einen Neubau. Verstimmt in Cent, Lage2 und Lage3 in Halbtönen, Breit: links und rechts verschieden, Folgt: der Filter wandert mit der Taste, Dynamik: harter Anschlag klingt heller (Cent)
    public const int Puls = 0, Stimmen = 1, Verstimmt = 2, Lage2 = 3, Lage3 = 4, Unterton = 5, Rausch = 6, Breit = 7, Folgt = 8, Dynamik = 9;
    // Live. Zeiten in Sekunden; Abfall und Ausklang gelten bis 40 dB leiser. K…: die Kurve am Filter, Tief in Cent. W…: Wackeln, Takt in Schlägen, 0 = frei
    public const int Filter = 10, Guete = 11, KTief = 12, KAn = 13, KAb = 14, KRest = 15, KAus = 16, An = 17, Halte = 18, Ab = 19, Rest = 20, Aus = 21, WTief = 22, WTempo = 23, WTakt = 24, WSpaet = 25, Gleiten = 26, Einzeln = 27, Hall = 28, Schweben = 29, Lage = 30, Laut = 31, TonTief = 32;
    static SynthFeld F(string n, double von, double bis, double sonst) { return new SynthFeld { Name = n, Von = von, Bis = bis, Sonst = sonst }; }
    public static readonly SynthFeld[] Felder = {
        F("puls", .03, .5, .25), F("stimmen", 1, 7, 1), F("verstimmt", 0, 60, 10), F("lage2", -24, 24, 0), F("lage3", -24, 24, 0), F("unterton", 0, 1, 0), F("rausch", 0, 1, 0), F("breit", 0, 1, 0), F("folgt", 0, 1, .4), F("dynamik", 0, 4800, 1200),
        F("filter", 60, 19000, 19000), F("guete", 0, 12, 0), F("ktief", -6000, 6000, 0), F("kan", .001, 8, .002), F("kab", .005, 10, .3), F("krest", 0, 1, 0), F("kaus", .005, 10, .3), F("an", .001, 6, .004), F("halte", 0, 4, 0), F("ab", .01, 20, 1), F("rest", 0, 1, 1), F("aus", .01, 12, .15),
        F("wtief", 0, 1, 0), F("wtempo", .05, 14, 5), F("wtakt", 0, 16, 0), F("wspaet", 0, 4, 0), F("gleiten", 0, 1.5, 0), F("einzeln", 0, 1, 0), F("hall", 0, 1, 0), F("schweben", 0, 1, 0), F("lage", -24, 24, 0), F("laut", -12, 12, 0), F("tontief", -2400, 2400, 0) };
    public const int Quellwerte = 10; static readonly HashSet<int> ganz = new HashSet<int> { Stimmen, Lage2, Lage3, Einzeln, Lage };

    public string Art = "lead", Welle = "saege", Ziel = "ton", Aufnahme; readonly double[] w; string text, quelle; internal double[] Eigen; /* siehe SynthRegler.cs */ // Aufnahme: Name aus „Eigene Klänge“, nur bei Welle „aufnahme“
    public Synth() { w = Felder.Select(f => f.Sonst).ToArray(); } Synth(Synth s) { w = (double[])s.w.Clone(); Art = s.Art; Welle = s.Welle; Ziel = s.Ziel; Aufnahme = s.Aufnahme; }
    public double this[int i] { get { return w[i]; } }
    // Der Editor stellt so: s.Neu((x, v) => { x.Welle = "puls"; v[Synth.Puls] = .1; }). Alles wird auf seine Grenzen gebracht
    public Synth Neu(Action<Synth, double[]> tu) { var n = new Synth(this); tu(n, n.w); for (int i = 0; i < n.w.Length; i++) { double v = n.w[i]; if (double.IsNaN(v) || double.IsInfinity(v)) v = Felder[i].Sonst; n.w[i] = Math.Max(Felder[i].Von, Math.Min(Felder[i].Bis, ganz.Contains(i) ? Math.Round(v) : v)); } if (Array.IndexOf(Arten, n.Art) < 0) n.Art = "lead"; if (Array.IndexOf(Ziele, n.Ziel) < 0) n.Ziel = "ton"; if (Array.IndexOf(Wellen, n.Welle) < 0) n.Welle = "saege"; if (n.Welle != "aufnahme") n.Aufnahme = null; return n; }
    public Synth Setze(int feld, double wert) { return Neu((s, v) => v[feld] = wert); }
    static string Z(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
    // Eine Zeile, nur was von der Vorgabe abweicht. Kein senkrechter Strich darin, sie steht im Song zwischen welchen
    public string Text() { if (text != null) return text; var l = new List<string> { Fassung.ToString(CultureInfo.InvariantCulture), "art=" + Art, "welle=" + Welle }; if (Ziel != "ton") l.Add("ziel=" + Ziel); for (int i = 0; i < w.Length; i++) if (Z(w[i]) != Z(Felder[i].Sonst)) l.Add(Felder[i].Name + "=" + Z(w[i])); if (Aufnahme != null) l.Add("aufnahme=" + Uri.EscapeDataString(Aufnahme)); return text = string.Join(";", l.ToArray()); }
    // Woraus die Klangdatei gebaut wird. Zwei Klänge mit derselben Quelle teilen sich eine
    public string Quelle { get { return quelle ?? (quelle = Welle + ";" + string.Join(";", w.Take(Quellwerte).Select(Z).ToArray()) + ";" + (Aufnahme ?? "")); } }
    // Streng: Unbekanntes, Doppeltes und alles außerhalb der Grenzen gilt als kaputt. Nur eine spätere Fassung darf Unbekanntes mitbringen, das wird überlesen
    public static Synth Lies(string s) {
        var t = (s ?? "").Trim().Split(';'); int f; if (s == null || s.Length > 2000 || !int.TryParse(t[0], NumberStyles.None, CultureInfo.InvariantCulture, out f) || f < 1) throw new FormatException(); bool neuer = f > Fassung; var da = new HashSet<string>(); var r = new Synth();
        foreach (var x in t.Skip(1)) {
            int p = x.IndexOf('='); if (p < 1) throw new FormatException(); string n = x.Substring(0, p), v = x.Substring(p + 1); if (!da.Add(n)) throw new FormatException();
            if (n == "art") { r.Art = Eins(Arten, v, neuer, "lead"); continue; } if (n == "welle") { r.Welle = Eins(Wellen, v, neuer, "saege"); continue; } if (n == "ziel") { r.Ziel = Eins(Ziele, v, neuer, "ton"); continue; }
            if (n == "aufnahme") { var a = Uri.UnescapeDataString(v); if (a.Trim() == "" || a.Length > 200 || a.Contains("..") || a.IndexOfAny(new[] { '|', '\r', '\n', ':', '\\' }) >= 0) throw new FormatException(); r.Aufnahme = a; continue; }
            int i = Array.FindIndex(Felder, y => y.Name == n); if (i < 0) { if (neuer) continue; throw new FormatException(); } double d; if (!double.TryParse(v, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d) || double.IsNaN(d) || double.IsInfinity(d)) throw new FormatException();
            if (d < Felder[i].Von - 1e-6 || d > Felder[i].Bis + 1e-6) { if (!neuer) throw new FormatException(); d = Math.Max(Felder[i].Von, Math.Min(Felder[i].Bis, d)); } if (ganz.Contains(i) && d != Math.Round(d)) throw new FormatException(); r.w[i] = d; }
        if ((r.Welle == "aufnahme") != (r.Aufnahme != null)) throw new FormatException(); return r; }
    static string Eins(string[] l, string v, bool neuer, string sonst) { if (Array.IndexOf(l, v) >= 0) return v; if (neuer) return sonst; throw new FormatException(); }
    // Von selbst wackelt nicht jeder. Nur wer es tut, bekommt am Regler auch eine Hälfte zum Beruhigen
    public bool WackeltSchon { get { return w[WTief] > .01; } } public int ArtNr { get { return Array.IndexOf(Arten, Art); } }
}

// Wie weit die vier Regler und der Punkt im Klangfeld verschoben sind. Regler -1 bis 1, 0 = so wie der Klang gebaut ist; X und Y 0 bis 1 von links oben, die Mitte ist neutral
class Klangdreh {
    public double Hell, Anfang, Ende, Wackeln, X = .5, Y = .5; static double G(double x, double a, double b) { return double.IsNaN(x) ? (a + b) / 2 : Math.Max(a, Math.Min(b, x)); }
    public bool Leer { get { return Math.Abs(Hell) < .004 && Math.Abs(Anfang) < .004 && Math.Abs(Ende) < .004 && Math.Abs(Wackeln) < .004 && Math.Abs(X - .5) < .004 && Math.Abs(Y - .5) < .004; } }
    // null = nichts verstellt
    public static Klangdreh Neu(Klangdreh alt, Action<Klangdreh> tu) { var g = alt == null ? new Klangdreh() : (Klangdreh)alt.MemberwiseClone(); tu(g); g.Hell = G(g.Hell, -1, 1); g.Anfang = G(g.Anfang, -1, 1); g.Ende = G(g.Ende, -1, 1); g.Wackeln = G(g.Wackeln, -1, 1); g.X = G(g.X, 0, 1); g.Y = G(g.Y, 0, 1); return g.Leer ? null : g; }
}

// Was nur an diesem Baustein gilt und den Wert der Spur ersetzt. null = wie die Spur
class Statt {
    public double? Hell, Anfang, Ende, Wackeln, X, Y, Hall, Echo, Schweben, Pumpen, Laut;
    static readonly string[] namen = { "nurhell", "nuranfang", "nurende", "nurwackeln", "nurx", "nury", "nurhall", "nurecho", "nurschweben", "nurpumpen", "nurlaut" };
    double? Hol(int i) { switch (i) { case 0: return Hell; case 1: return Anfang; case 2: return Ende; case 3: return Wackeln; case 4: return X; case 5: return Y; case 6: return Hall; case 7: return Echo; case 8: return Schweben; case 9: return Pumpen; default: return Laut; } }
    void Setz(int i, double? v) { switch (i) { case 0: Hell = v; break; case 1: Anfang = v; break; case 2: Ende = v; break; case 3: Wackeln = v; break; case 4: X = v; break; case 5: Y = v; break; case 6: Hall = v; break; case 7: Echo = v; break; case 8: Schweben = v; break; case 9: Pumpen = v; break; default: Laut = v; break; } }
    public bool Leer { get { for (int i = 0; i < namen.Length; i++) if (Hol(i) != null) return false; return true; } }
    public static Statt Neu(Statt alt, Action<Statt> tu) { var s = alt == null ? new Statt() : (Statt)alt.MemberwiseClone(); tu(s); return s.Leer ? null : s; }
    public IEnumerable<string> Texte() { for (int i = 0; i < namen.Length; i++) { var v = Hol(i); if (v != null) yield return namen[i] + "=" + v.Value.ToString("0.###", CultureInfo.InvariantCulture); } }
    public static bool Kennt(string n) { return Array.IndexOf(namen, n) >= 0; }
    public static Statt Lies(Statt da, string n, double v) { int i = Array.IndexOf(namen, n); return Neu(da, s => s.Setz(i, Math.Max(i < 4 ? -1 : 0, Math.Min(i == 10 ? 2 : 1, v)))); }
    // Die Spur, wie sie für diesen Baustein gilt
    public static StudioSpur Auf(StudioSpur s, Fein f) {
        var t = f == null ? null : f.Statt; if (t == null) return s; var x = s.Kopie(); if (t.Laut != null) x.Laut = t.Laut.Value; if (t.Hall != null) x.Hall = t.Hall.Value; if (t.Echo != null) x.Echo = t.Echo.Value; if (t.Schweben != null) x.Schweben = t.Schweben.Value; if (t.Pumpen != null) x.Pumpen = t.Pumpen.Value; if (t.Hell != null) x.Hell = t.Hell.Value;
        if (t.Anfang != null || t.Ende != null || t.Wackeln != null || t.X != null || t.Y != null) x.Dreh = Klangdreh.Neu(x.Dreh, g => { g.Anfang = t.Anfang ?? g.Anfang; g.Ende = t.Ende ?? g.Ende; g.Wackeln = t.Wackeln ?? g.Wackeln; g.X = t.X ?? g.X; g.Y = t.Y ?? g.Y; }); return x; }
}

partial class StudioSpur {
    public Klangdreh Dreh; public double Pumpen; // Pumpen 0 bis 1: atmet mit der großen Trommel
    // „Taucher“ und „Hell“ sind ein Regler. Die dunkle Hälfte steht wie eh und je in Dumpf, nur die helle ist neu. So klingen alte Songs wie immer, und dunkel darf auch geteilt werden
    public double Hell { get { return Dumpf > .004 || Dreh == null ? -Dumpf : Dreh.Hell; } set { Dumpf = Math.Max(0, Math.Min(1, -value)); Dreh = Klangdreh.Neu(Dreh, g => g.Hell = Math.Max(0, value)); } }
    static string Z(double d) { return d.ToString("0.###", CultureInfo.InvariantCulture); }
    // Eine eigene Zeile im Song, nur wenn etwas verstellt ist
    public string ReglerText(int nr) { var g = Dreh; if (g == null && Pumpen < .004) return null; var l = new List<string> { "regler", nr.ToString(CultureInfo.InvariantCulture) }; Action<string, double, double> z = (n, w, sonst) => { if (Math.Abs(w - sonst) > .0004) l.Add(n + "=" + Z(w)); }; if (g != null) { z("hell", g.Hell, 0); z("anfang", g.Anfang, 0); z("ende", g.Ende, 0); z("wackeln", g.Wackeln, 0); z("x", g.X, .5); z("y", g.Y, .5); } z("pumpen", Pumpen, 0); return l.Count < 3 ? null : string.Join("|", l.ToArray()); }
    public void ReglerLies(string[] t) { foreach (var x in t.Skip(2)) { int p = x.IndexOf('='); if (p < 1) throw new FormatException(); double v; if (!double.TryParse(x.Substring(p + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v) || double.IsInfinity(v)) throw new FormatException(); var n = x.Substring(0, p); if (n == "pumpen") Pumpen = Math.Max(0, Math.Min(1, v)); else Dreh = Klangdreh.Neu(Dreh, g => { switch (n) { case "hell": g.Hell = Math.Max(0, v); break; case "anfang": g.Anfang = v; break; case "ende": g.Ende = v; break; case "wackeln": g.Wackeln = v; break; case "x": g.X = v; break; case "y": g.Y = v; break; } }); } }
}
}
