// Namen im Studio und im Looper zeigen. Innen und in jeder Datei bleiben Bausteine, Pakete, Klänge und Instrumente deutsch, übersetzt wird erst hier.
// So geht ein Song auf Deutsch und auf Englisch gleich auf. Was die Nutzerin selbst benannt hat, bleibt, wie es heißt
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace Klavier {
static class Anzeige {
    // Eigene Klänge heißen wie ihre Datei. Die Effekte aus den Paketen haben eine Kennung und eine Übersetzung
    static bool Eigen(Instrument i) { return i != null && i.Gruppe == EigeneKlaenge.Gruppe && i.Kennung == null; }
    public static string Von(Instrument i) { return Eigen(i) ? Datei(i.Name) : Name(i.Name); }
    public static string Von(Muster m) { return m.IstKlang && Eigen(m.Mit) ? Datei(m.Name) : Name(m.Name, m.Eigen); }
    // Der Name einer Datei. Nur was das Programm selbst anhängt, wird übersetzt
    public static string Datei(string n) {
        if (!Spr.En || string.IsNullOrEmpty(n)) return n; string r;
        return Hinten(n, " (Schnipsel)", out r) ? Spr.F("{0} (Schnipsel)", r) : Hinten(n, " zerschnippelt", out r) ? Spr.F("{0} zerschnippelt", r) : Hinten(n, " (meins)", out r) ? Spr.F("{0} (meins)", r) : Fest(n); }
    // Zusammengesetzte Namen werden zerlegt: „Loop: Flügel“, „Pop-Beat (meins)“. frei: kann selbst ausgedacht sein
    public static string Name(string n, bool frei = false) {
        if (!Spr.En || string.IsNullOrEmpty(n)) return n; string r;
        if (Vorn(n, "Loop: Beat ", out r)) return Spr.F("Loop: Beat {0}", Name(r, true)); if (Vorn(n, "Loop: ", out r)) return Spr.F("Loop: {0}", Name(r, true));
        if (Hinten(n, " (meins)", out r)) return Spr.F("{0} (meins)", Name(r, true)); if (Hinten(n, " (Schnipsel)", out r) || Hinten(n, " zerschnippelt", out r)) return Datei(n);
        return Fest(frei && !Kennt(n) ? n : Spr.T(n)); }
    // Übersetzt wird nur, was das Programm selbst so genannt hat: Instrumente, Bausteine, Vorgaben und alles in den mitgelieferten Beispielen.
    // Nennt jemand einen Baustein „Hall“, heißt er auch auf Englisch Hall und nicht Reverb
    static HashSet<string> namen; static object paketStand;
    static bool Kennt(string n) {
        if (namen == null || paketStand != StudioPakete.alle) {
            paketStand = StudioPakete.alle; namen = new HashSet<string>(StudioKasten.Sets.Select(i => i.Name).Concat(Looper.Beats.Select(b => b.Key))) { "Mein Beat", "Meine Melodie", "Meine Antwort", "Moin, Studio" };
            if (StudioPakete.alle != null) namen.UnionWith(StudioPakete.alle.SelectMany(p => p.Muster).Select(m => m.Name));
            try { namen.UnionWith(Instrument.Lade("daten/instrumente.txt").Concat(SynthWerk.Alle).Select(i => i.Name)); foreach (var b in Fenster.BeispielDateien()) { namen.Add(b.Value); namen.UnionWith(File.ReadLines(b.Key, Encoding.UTF8).Where(x => x.StartsWith("spurname|", StringComparison.Ordinal) || x.StartsWith("muster|", StringComparison.Ordinal)).Select(x => x.Substring(x.LastIndexOf('|') + 1))); } } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        return namen.Contains(n); }
    // Ui.Text und F.Schreibe schlagen jeden Text noch einmal nach. Heißt ein fertiger Name zufällig wie ein deutsches Wort (Hall, Möwe), würde er dort verwandelt.
    // Ein unsichtbares Zeichen dahinter verhindert das. Für Eingabefelder und Dateinamen nimmt Klar es wieder weg
    public static string Fest(string s) { return !Spr.En || string.IsNullOrEmpty(s) || Spr.T(Spr.Roh(s)) == s ? s : Spr.Roh(s + "\u200B"); }
    public static string Klar(string s) { return s.Replace("\u200B", ""); }
    // Name im Kopf einer Spur. Englische Namen haben oft zwei Wörter: Bevor „Grand piano“ gekürzt wird, stehen sie untereinander
    public static void Kopf(DrawingContext d, string t, double x, double y, double gr, double platz, double hoehe, Brush b) {
        if (StudioBild.Breite(t, 10.6) > platz) {
            x -= 2; platz += 5; int bei = -1; double kurz = double.MaxValue; t = Trennbar(t); if (hoehe >= 34) for (int i = 1; i < t.Length - 1; i++) { if (t[i] != ' ' && t[i] != '-') continue; double br = Math.Max(StudioBild.Breite(Spr.Roh(Vorne(t, i)), 10.6), StudioBild.Breite(Spr.Roh(t.Substring(i + 1)), 10.6)); if (br < kurz) { kurz = br; bei = i; } }
            if (bei > 0) { gr = Math.Min(gr, 11.5); StudioBild.Passend(d, Fest(Vorne(t, bei)), x, y - 6.5, gr, platz, b); StudioBild.Passend(d, Fest(t.Substring(bei + 1)), x, y + 6.5, gr, platz, b); return; } }
        StudioBild.Passend(d, t, x, y, gr, platz, b); }
    static string Vorne(string t, int bei) { return t.Substring(0, t[bei] == '-' ? bei + 1 : bei); }
    // „Streichorchester“ hat keine Lücke. Die langen Instrumente enden aber alle auf dieselben Wörter
    static readonly string[] enden = { "orchester", "gitarre", "schlagzeug", "trommel", "orgel", "flöte", "höhle", "spiel", "chor", "welt" };
    static string Trennbar(string t) { if (Spr.En || t.IndexOf(' ') > 0 || t.IndexOf('-') > 0) return t; foreach (var e in enden) if (t.Length > e.Length + 2 && t.EndsWith(e, StringComparison.Ordinal)) return t.Substring(0, t.Length - e.Length) + "-" + e; return t; }
    static bool Vorn(string n, string v, out string rest) { bool ja = n.Length > v.Length && n.StartsWith(v, StringComparison.Ordinal); rest = ja ? n.Substring(v.Length) : null; return ja; }
    static bool Hinten(string n, string h, out string rest) { bool ja = n.Length > h.Length && n.EndsWith(h, StringComparison.Ordinal); rest = ja ? n.Substring(0, n.Length - h.Length) : null; return ja; }
}

partial class Fenster {
    // Ein gespeicherter Song heißt wie seine Datei. Die mitgelieferten Beispiele sind innen deutsch, bis jemand sie speichert
    string SongName { get { return studioDatei != null || studio.Name == "" ? Spr.Roh(studio.Name) : Anzeige.Name(studio.Name, true); } }
    string SongVorschlag { get { return studio.Name == "" ? Spr.T("Mein Song") : Anzeige.Klar(SongName); } }
    // Für die Sicherung eines Songs, der noch keine eigene Datei hat
    string SongDateiname { get { return studio.Name == "" ? Spr.T("Nicht gespeichert") : studioDatei != null || !Spr.En ? studio.Name : EigeneKlaenge.Sauber(Anzeige.Klar(SongName)); } }
    static string Datumsname(DateTime t) { return Spr.En ? t.ToString("d MMM HH.mm", CultureInfo.InvariantCulture) : t.ToString("dd.MM. HH.mm"); }
}
}
