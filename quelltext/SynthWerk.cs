// Die Werksklänge (daten/synthe.txt), selbst gebaute Klänge und was beim Teilen aus ihnen wird
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
class MeinKlang { public string Name; public Instrument Mit; public Klangdreh Dreh; public double Dumpf; }

static class SynthWerk {
    public const string Marke = "^", Gruppe = "Synthesizer", Endung = ".klang"; static List<Instrument> alle; static readonly Dictionary<string, string> ersatz = new Dictionary<string, string>();
    // Name|Symbol|Pegel|Ersatz für frühere Fassungen|Beschreibung
    public static List<Instrument> Alle { get { if (alle != null) return alle; var l = new List<Instrument>(); foreach (var z in File.ReadAllLines("daten/synthe.txt", Encoding.UTF8)) { if (z.Trim() == "" || z[0] == '#') continue; var t = z.Split('|'); var i = Mach(t[0], Synth.Lies(t[4])); i.Kennung = null; i.Gruppe = Gruppe; i.Symbol = t[1]; i.Pegel = float.Parse(t[2], CultureInfo.InvariantCulture); ersatz[t[0]] = t[3]; l.Add(i); } return alle = l; } }
    static readonly string[] symbole = { "ph-wave-sine-bold", "st-tropfen", "lightning-trio", "ph-star-fill", "ringing-bell", "ph-shooting-star-fill" };
    public static string Symbol(string art) { return symbole[Math.Max(0, Array.IndexOf(Synth.Arten, art))]; }
    // Ein eigener Klang als gewöhnliches Instrument. Wer nur an den Reglern dreht, behält dieselbe Klangdatei
    public static Instrument Mach(string name, Synth s) { var i = new Instrument { Gruppe = EigeneSynthe, Name = name, Kennung = Marke + name, Symbol = Symbol(s.Art), Synth = s, Lage = (int)s[Synth.Lage], Pegel = 1.25f }; if (s.Aufnahme == null || SynthAufnahme.Da(s.Aufnahme)) i.Datei = SynthBau.Datei(s); return i; }
    public const string EigeneSynthe = "Selbst gebaut"; // eigenes Fach, sonst hielte das Studio sie für Aufnahmen
    public static string Sauber(string s) { return EigeneKlaenge.Sauber(s).Replace(Marke, "").Trim(); }
    public static string Zeile(Instrument i) { return i.Synth != null ? "synth|" + i.Name + "|" + i.Synth.Text() : SynthTrommeln.Zeile(i); }
    public static Instrument AusZeile(string[] t) { if (t.Length < 3 || t[1].Trim() == "") throw new FormatException(); return t[0] == "synth" ? Mach(t[1], Synth.Lies(t[2])) : SynthTrommeln.AusZeile(t); }

    // ---------- Ablage neben den eigenen Aufnahmen: eine kleine Textdatei je Klang ----------
    static string Datei(string name) { return Path.Combine(EigeneKlaenge.Ordner, name + Endung); }
    public static List<string> Namen { get { try { return Directory.Exists(EigeneKlaenge.Ordner) ? Directory.GetFiles(EigeneKlaenge.Ordner, "*" + Endung).OrderByDescending(File.GetLastWriteTime).Select(Path.GetFileNameWithoutExtension).ToList() : new List<string>(); } catch (IOException) { return new List<string>(); } } }
    public static string Frei(string name) { var n = Sauber(name); if (n == "") n = Spr.T("Klang", "name"); var f = n; for (int i = 2; File.Exists(Datei(f)); i++) f = n + " " + i; return f; }
    public static void Ablegen(Instrument i) { Directory.CreateDirectory(EigeneKlaenge.Ordner); File.WriteAllText(Datei(i.Name), "KlavierKlang|1\n" + Zeile(i) + "\n", new UTF8Encoding(false)); }
    public static void Weg(string name) { File.Delete(Datei(name)); }
    // null = gibt es nicht oder ist kaputt
    public static Instrument Hole(string name) { try { var f = Datei(name); if (Sauber(name) != name || !File.Exists(f)) return null; var z = File.ReadAllLines(f, Encoding.UTF8); if (z.Length < 2 || !z[0].StartsWith("KlavierKlang|", StringComparison.Ordinal)) return null; return AusZeile(z[1].Split('|')); } catch (FormatException) { return null; } catch (IOException) { return null; } catch (ArgumentException) { return null; } }

    // ---------- „Meine Klänge“: alles, was jemand behalten will, auch ein gewöhnliches Instrument mit seinen Reglern ----------
    public static void Merken(MeinKlang m) { var s = new StudioSpur { Dreh = m.Dreh }; var r = s.ReglerText(0); if (m.Dumpf > .004) r = (r ?? "regler|0") + "|dunkel=" + m.Dumpf.ToString("0.###", CultureInfo.InvariantCulture); Directory.CreateDirectory(EigeneKlaenge.Ordner); File.WriteAllText(Datei(m.Name), "KlavierKlang|1\n" + (m.Mit.Kennung != null && m.Mit.Kennung.StartsWith(Marke, StringComparison.Ordinal) ? Zeile(m.Mit) : "mit|" + m.Name + "|" + (m.Mit.Kennung ?? m.Mit.Name)) + "\n" + (r == null ? "" : r + "\n"), new UTF8Encoding(false)); }
    public static MeinKlang Meiner(string name, Func<string, Instrument> such) {
        try { var f = Datei(name); if (Sauber(name) != name || !File.Exists(f)) return null; var z = File.ReadAllLines(f, Encoding.UTF8); if (z.Length < 2 || !z[0].StartsWith("KlavierKlang|", StringComparison.Ordinal)) return null; var t = z[1].Split('|'); var m = new MeinKlang { Name = name, Mit = t[0] == "mit" ? t.Length == 3 ? such(t[2]) : null : AusZeile(t) }; if (m.Mit == null || m.Mit.Fehlt) return null;
            if (z.Length > 2 && z[2].StartsWith("regler|", StringComparison.Ordinal)) { var r = z[2].Split('|'); var s = new StudioSpur(); s.ReglerLies(r); m.Dreh = s.Dreh; var d = r.FirstOrDefault(x => x.StartsWith("dunkel=", StringComparison.Ordinal)); if (d != null) m.Dumpf = Math.Max(0, Math.Min(1, double.Parse(d.Substring(7), NumberStyles.Float, CultureInfo.InvariantCulture))); } return m; } catch (FormatException) { return null; } catch (IOException) { return null; } catch (ArgumentException) { return null; } }
    public static string Roh(string name) { try { return File.ReadAllText(Datei(name), Encoding.UTF8); } catch (IOException) { return null; } } public static void Zurueck(string name, string roh) { Directory.CreateDirectory(EigeneKlaenge.Ordner); File.WriteAllText(Datei(name), roh, new UTF8Encoding(false)); }
    public static string Umbenennen(string alt, string neu) { neu = Sauber(neu); if (neu == "" || neu == alt) return alt; neu = Frei(neu); var z = Roh(alt).Split('\n'); var t = z[1].Split('|'); t[1] = neu; z[1] = string.Join("|", t); Zurueck(neu, string.Join("\n", z)); Weg(alt); return neu; }
    // Die Regler in den Klang hineinrechnen: klingt gleich und steht wieder in der Mitte
    public static Instrument Fest(Instrument i, Klangdreh g, double dumpf, string name) {
        var s = i.Synth; var w = SynthRegler.Stellung(s, g); double hell = -6200 * dumpf * .7, boden = Math.Min(260, w[Synth.Filter]); float vorher = SynthRegler.Daempfung(s, g, dumpf); var n = s.Neu((x, v) => { for (int j = Synth.Quellwerte; j < v.Length; j++) v[j] = w[j]; if (dumpf > .004) { v[Synth.Filter] = Math.Max(boden, w[Synth.Filter] * Math.Pow(2, hell / 1200)); v[Synth.KTief] = w[Synth.KTief] * Math.Max(.25, 1 + hell / 6000); } });
        for (int r = 0; r < 3; r++) n = n.Setze(Synth.Laut, n[Synth.Laut] + (SynthRegler.Daempfung(n, null, 0) - vorher) / 10); var m = Mach(name, n); m.Pegel = i.Pegel; return m; }

    // Welche eigenen Aufnahmen in einer Zeile vom Song stecken, und dieselbe Zeile mit neuen Namen dafür. Für die Songdatei mit Klängen
    static readonly System.Text.RegularExpressions.Regex steckt = new System.Text.RegularExpressions.Regex(@"(?<=^synth\|[^|]*\|.*;aufnahme=)[^;\r]+|(?<=^trommeln\|[^|]*\|.*?(?<=\|)%7E|^trommeln\|[^|]*\|.*?(?<=\|)~)[^;|\r]+");
    public static IEnumerable<string> Aufnahmen(string z) { return steckt.Matches(z).Cast<System.Text.RegularExpressions.Match>().Select(m => Uri.UnescapeDataString(m.Value)).ToList(); }
    public static string Umbenannt(string z, Dictionary<string, string> um) { string v; return steckt.Replace(z, m => um.TryGetValue(Uri.UnescapeDataString(m.Value), out v) ? Uri.EscapeDataString(v) : m.Value); }

    // ---------- Teilen: Der Server kennt nur Namen. Ein selbst gedrehter Klang wird zum ähnlichsten Werksklang ----------
    static readonly int[] zeiten = { Synth.An, Synth.Ab, Synth.Aus, Synth.KAb };
    static double Abstand(Synth a, Synth b) {
        double d = a.Art == b.Art ? 0 : 6; Func<Synth, double> hell = s => SynthBau.Hinter(s, 1000, 0); d += .25 * Math.Abs(hell(a) - hell(b)); if (a.Welle != b.Welle) d += SynthBau.Klingend.Contains(a.Welle) != SynthBau.Klingend.Contains(b.Welle) ? 3 : 1;
        Func<Synth, double> fc = s => Math.Log(s[Synth.Filter] * Math.Pow(2, Math.Max(0, s[Synth.KTief]) / 2400), 2); d += .8 * Math.Abs(fc(a) - fc(b)); foreach (int z in zeiten) d += .35 * Math.Abs(Math.Log(a[z] / b[z], 2)); d += 3 * Math.Abs(a[Synth.Rest] - b[Synth.Rest]) + 1.5 * Math.Abs(a[Synth.WTief] - b[Synth.WTief]) + (a[Synth.WTief] > .05 && b[Synth.WTief] > .05 && a.Ziel != b.Ziel ? 1 : 0) + .04 * Math.Abs(a[Synth.Guete] - b[Synth.Guete]); return d; }
    public static Instrument Naechster(Synth s) { return Alle.OrderBy(i => Abstand(s, i.Synth)).First(); }
    // Für Fassungen, die noch keine Synths kennen: das gewöhnliche Instrument, das am ehesten passt
    public static string Ersatz(Instrument i) { if (i.Synth == null) return i.Name; var w = i.Kennung == null ? i : Naechster(i.Synth); var a = Alle; string e; return ersatz.TryGetValue(w.Name, out e) ? e : "Flügel"; }
    // Der Song, wie ihn der Server annimmt. verloren: was dabei wegfällt, in Worten für den Hinweis
    public static string Teilbar(string text, List<string> verloren) {
        if (text == null) return null; var z = text.Split('\n'); var neu = new Dictionary<string, string>(); Action<string> weg = w => { if (verloren != null && !verloren.Contains(w)) verloren.Add(w); };
        foreach (var x in z) { var t = x.TrimEnd('\r').Split('|'); if (t[0] != "synth" && t[0] != "trommeln" || t.Length < 3) continue; string n; try { n = t[0] == "synth" ? Naechster(Synth.Lies(t[2])).Name : "Pop-Schlagzeug"; } catch (FormatException) { n = Alle[0].Name; } neu[Marke + t[1]] = n; }
        if (neu.Count > 0) weg(Spr.T("Selbst gebaute Klänge, dafür spielt der ähnlichste Werksklang")); Func<string, string> um = n => { string e; return !n.StartsWith(Marke, StringComparison.Ordinal) ? n : neu.TryGetValue(n, out e) ? e : Alle[0].Name; };
        var r = new List<string>(); foreach (var x in z) { var ende = x.EndsWith("\r") ? "\r" : ""; var t = x.TrimEnd('\r').Split('|'); switch (t[0]) {
                case "synth": case "trommeln": continue; case "regler": weg(Spr.T("Klangregler und Pumpen")); continue; case "fahrt": weg(Spr.T("Regler, die sich im Song bewegen")); continue; case "muster": if (t.Length > 5) t[5] = um(t[5]); break; case "spur": for (int i = 7; i < Math.Min(9, t.Length); i++) t[i] = um(t[i]); break;
                case "fein": { int vor = t.Length; t = t.Where((y, i) => i == 0 || !y.StartsWith("hier", StringComparison.Ordinal)).Select(y => y.StartsWith("mit=") ? "mit=" + um(y.Substring(4)) : y).ToArray(); if (t.Length < vor) weg(Spr.T("Klang, der nur in einem Teil gilt")); if (t.Length < 2) continue; break; } }
            r.Add(string.Join("|", t) + ende); } return string.Join("\n", r.ToArray()); }
}
}
