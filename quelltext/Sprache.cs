// Zweisprachigkeit. Deutsch ist die Ausgangssprache und steht im Quelltext, Englisch liegt in daten/en.
// Schlüssel im Spielstand, Kennungen und Dateinamen bleiben immer deutsch. Übersetzt wird erst beim Anzeigen.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Klavier {
static class Spr {
    static readonly Dictionary<string, string> w = new Dictionary<string, string>(); static readonly HashSet<string> fertig = new HashSet<string>();
    public static readonly HashSet<string> Fehlt = new HashSet<string>(); // nur im Selbsttest: was auf Englisch noch deutsch erschien
    public static string Code { get; private set; } public static bool En { get { return Code == "en"; } }
    public static CultureInfo Kultur { get { return CultureInfo.GetCultureInfo(En ? "en-GB" : "de-DE"); } }
    static string Merkzettel { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Person.Ordner, "sprache.txt"); } }

    // Mit einem Schalter wie --kram ist das Programm ein Werkzeug und spricht Deutsch, außer KLAVIER_SPRACHE sagt etwas anderes
    static bool Werkzeug { get { var a = Environment.GetCommandLineArgs(); return a.Length > 1 && a[1].StartsWith("--"); } }
    static Spr() { Nimm(Wunsch()); }
    // Reihenfolge: Umgebung (Selbsttest), eigene Wahl, Wahl beim Installieren, Windows
    static string Wunsch() {
        foreach (var s in new[] { Environment.GetEnvironmentVariable("KLAVIER_SPRACHE"), Werkzeug ? "de" : Lies(Merkzettel), Lies(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "daten", "sprache.txt")) }) if (s == "de" || s == "en") return s;
        return CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "de" || CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en"; }
    static string Lies(string f) { try { return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8).Trim().ToLowerInvariant() : ""; } catch (IOException) { return ""; } catch (UnauthorizedAccessException) { return ""; } }
    static void Nimm(string code) {
        Code = code; w.Clear(); fertig.Clear(); if (!En) return;
        var o = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "daten", "en", "worte"); if (!Directory.Exists(o)) return;
        foreach (var f in Directory.GetFiles(o, "*.txt").OrderBy(x => x, StringComparer.Ordinal).Concat(new[] { "" })) foreach (var z in f == "" ? Fest.Worte : File.ReadAllLines(f, Encoding.UTF8)) { int i = z.IndexOf('\t'); if (i < 1 || z[0] == '#') continue; string k = Auf(z.Substring(0, i)), v = Auf(z.Substring(i + 1).TrimEnd('\t', ' ')); if (v == "" || w.ContainsKey(k)) continue; w[k] = v; fertig.Add(v); } }
    static string Auf(string s) { return s.Replace("\\n", "\n"); }
    // Merkt die Wahl. Sie gilt nach dem Neustart des Programms, denn viele Texte sind dann schon gezeichnet
    public static void Merke(string code) {
#if NETZ
        System.Windows.Media.Leinwand.B.Sag("sprache", code); // die Seite weiß es dann schon vor dem Laden
#endif
        try { Directory.CreateDirectory(Path.GetDirectoryName(Merkzettel)); File.WriteAllText(Merkzettel, code, new UTF8Encoding(false)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    // Zahlen, Daten und Wochentage in der gewählten Sprache
    public static void Einstellen() { Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = Kultur; CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Kultur; }

    // Ein fester Text. zusatz trennt gleiche deutsche Wörter mit verschiedener Bedeutung, in der Wortliste als „Wort§zusatz“
    public static string T(string de, string zusatz = null) {
#if NETZ
        string wn; if (!string.IsNullOrEmpty(de) && Netz.Worte.TryGetValue(de, out wn)) { // was im Browser anders heißt
#if PROBE
            if (En && Program.Test) { Merk(de, wn); lock (Fehlt) fertig.Add(wn); }
#endif
            return wn; }
#endif
        if (Code == "de" || string.IsNullOrEmpty(de)) return de; string v; if (zusatz != null && w.TryGetValue(de + "§" + zusatz, out v) || w.TryGetValue(de, out v)) {
#if PROBE
            Merk(de, v);
#endif
            return v; }
        if (Program.Test && !fertig.Contains(de) && Regex.IsMatch(de, "[A-Za-zÄÖÜäöüß]{3}")) lock (Fehlt) Fehlt.Add(de); return de; }
    // Ein Text mit Platzhaltern {0}, {1}: Die Übersetzung darf sie umstellen
    public static string F(string de, params object[] teile) { var t = string.Format(Kultur, T(de), teile); if (Program.Test && En) lock (Fehlt) fertig.Add(t);
#if PROBE
        if (Program.Test && En) Merk(string.Format(CultureInfo.GetCultureInfo("de-DE"), de, teile.Select(x => x is string ? Zurueck((string)x) : x).ToArray()), t);
#endif
        return t; }
    // Einzahl und Mehrzahl: Spr.N(n, "{0} Tag", "{0} Tage")
    public static string N(int n, string eins, string viele, params object[] mehr) { return F(n == 1 ? eins : viele, new object[] { n }.Concat(mehr).ToArray()); }
    // Eigenes der Nutzerin (Namen, Dateien) und schon Übersetztes: nie nachschlagen, nie als fehlend melden
    public static string Roh(string t) {
#if PROBE
        if (En && t != null) lock (Fehlt) fertig.Add(t); // auch schon, bevor der Selbsttest läuft: Die Lektionen lädt das Fenster ganz am Anfang
#endif
        return t; }
    // Ganze Textdateien: daten/onno.txt wird auf Englisch zu daten/en/onno.txt, wenn es die gibt
    public static string Datei(string pfad) { if (!En) return pfad; var p = pfad.Replace('\\', '/'); if (!p.StartsWith("daten/")) return pfad; var e = "daten/en/" + p.Substring(6); return File.Exists(e) || Directory.Exists(e) ? e : pfad; }
#if PROBE
    // ---------- Nur für den Selbsttest: vom angezeigten Englisch zurück zum deutschen Wortlaut, damit eine Prüfung in beiden Sprachen dasselbe vergleicht ----------
    static readonly Dictionary<string, List<string>> her = new Dictionary<string, List<string>>(); // Englisch, wie es dasteht, und woraus es wurde, das Neueste zuerst
    public static readonly HashSet<string> Unklar = new HashSet<string>(); // verglichen, aber auf Englisch nicht aus der Wortliste
    static readonly Regex wort = new Regex("[A-Za-zÄÖÜäöüß]{3}");
    static void Merk(string de, string en) { if (!Program.Test) return; lock (Fehlt) { List<string> l; if (!her.TryGetValue(en, out l)) her[en] = l = new List<string>(); if (l.Count > 0 && l[0] == de) return; l.Remove(de); l.Insert(0, de); } }
    static string Zurueck(string t) { List<string> l; lock (Fehlt) return t != null && her.TryGetValue(t, out l) ? l[0] : t; }
    // Der deutsche Wortlaut zu einem angezeigten Text. Zusammengesetzte Texte Stück für Stück, die längsten zuerst. Was übrig bleibt, steht in Unklar
    public static string De(string t) {
        if (!En || string.IsNullOrEmpty(t)) return t; lock (Fehlt) { if (her.ContainsKey(t)) return her[t][0];
            var teile = new List<string>(); var rest = t; foreach (var k in her.Keys.Where(k => k.Length > 2 && t.Contains(k)).OrderByDescending(k => k.Length)) for (int i = 0; (i = rest.IndexOf(k, i, StringComparison.Ordinal)) >= 0; i++) {
                int e = i + k.Length; if (i > 0 && char.IsLetterOrDigit(rest[i - 1]) && char.IsLetterOrDigit(k[0]) || e < rest.Length && char.IsLetterOrDigit(rest[e]) && char.IsLetterOrDigit(k[k.Length - 1])) continue; rest = rest.Substring(0, i) + (char)(0xE000 + teile.Count) + rest.Substring(e); teile.Add(her[k][0]); }
            if (wort.IsMatch(rest) && !fertig.Contains(t)) Unklar.Add(t); return string.Concat(rest.Select(c => c >= 0xE000 && c < 0xE000 + teile.Count ? teile[c - 0xE000] : c.ToString()).ToArray()); } }
    // Steht da genau dieser deutsche Text, auf Englisch also seine Übersetzung? Unübersetztes Deutsch zählt auf Englisch nicht
    public static bool Ist(string t, string de) { if (!En) return t == de; if (t == null) return false; List<string> l; lock (Fehlt) return her.TryGetValue(t, out l) && l.Contains(de) || t == de && (fertig.Contains(de) || !wort.IsMatch(de)); }
#endif
}
}
