// Eigene Noten in einem Baustein, der schon im Song liegt: Muster zum Bearbeiten herrichten und Mitgespieltes Runde für Runde dazulegen
// Muster und Bausteine ändert nur der Faden der Oberfläche. Was am Keyboard ankommt, sammelt sich unter dem Schloss und wird von dort abgeholt
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Ablauf {
    // Gerade erst gespielt: Rückt das Raster den Ton ein Stück nach hinten, klänge er in derselben Runde gleich noch einmal
    struct Stille { public int Spur, Ton; public double T, Bis; } readonly List<Stille> stille = new List<Stille>();
    public void Sperre(int spur, int ton, double t, double bis) { stille.Add(new Stille { Spur = spur, Ton = ton, T = t, Bis = bis }); }
    bool Gesperrt(SEr n) { stille.RemoveAll(x => x.Bis < m); return stille.Any(x => x.Spur == n.Spur && x.Ton == n.Ton && Math.Abs(x.T - n.T) < .11); }
}
partial class Studio {
    // ---------- Ein Muster, in dem man etwas ändern darf ----------
    public string BauId; /* an diesem Muster wird gerade gebaut, es darf sich an Ort und Stelle ändern */ public Action<Muster, Muster> Gebaut; // altes und neues Muster, für den Kasten
    public static bool Aenderbar(Baustein b) { return b != null && !Fein.Aufnahme(b.M); }
    int Akkordbei(double t) { return Harmonie[Math.Max(0, Math.Min(MaxTakte - 1, (int)((t + 1e-6) / Takt)))]; }
    // Dasselbe Muster, wie es in diesem Baustein klingt: Höher und tiefer, geteilt, rückwärts, halbes Tempo und Länge der Töne stehen danach in den Noten selbst
    public Muster Eben(Baustein b) {
        var m = (b.Fein == null ? b.M : b.Fein.Forme(b.M)).Kopie(); m.Mit = Klingt(b); if (!m.Beat) foreach (var n in m.Noten) n.M = Stufe(n.M, b.Stufen); if (m.Art == "melodie") Ausschreiben(m, b); return m; }
    // Die Harmonie rückt danach keinen Ton mehr. Klingt eine Wiederholung anders als die erste, stehen danach alle einzeln da
    void Ausschreiben(Muster m, Baustein b) {
        if (!m.Folgt) return; Func<LNote, double, int> ton = (n, r) => InHarmonie(m, n, Akkordbei(b.Start + r + n.T)); bool gleich = m.Noten.All(n => { for (double r = m.Lang; r + n.T < b.Lang - 1e-6; r += m.Lang) if (ton(n, r) != ton(n, 0)) return false; return true; }); if (!gleich) Ausrollen(m, b.Lang); foreach (var n in m.Noten) n.M = ton(n, 0); m.Folgt = false; }
    // Jede Wiederholung bekommt eigene Noten
    public static void Ausrollen(Muster m, double lang) { if (m.Lang >= lang - 1e-6) return; foreach (var n in m.Noten.ToList()) for (double r = m.Lang; r + n.T < lang - 1e-6; r += m.Lang) m.Noten.Add(new LNote { T = r + n.T, D = Math.Min(n.D, lang - r - n.T), M = n.M, V = n.V }); m.Lang = lang; }
    static string Bild(Muster m) { return m.Folgt + "|" + Z(m.Lang) + "|" + m.Mit.Name + "|" + string.Join(" ", m.Noten.OrderBy(n => n.T).ThenBy(n => n.M).Select(n => Z(n.T) + ":" + Z(n.D) + ":" + n.M + ":" + n.V).ToArray()); }
    // Bausteine, die genau dasselbe spielen. Nur bei denen kann eine Änderung für alle gelten
    public List<Baustein> Gleiche(Baustein b) { var l = Bausteine.Where(x => x != b && x.M == b.M).ToList(); if (l.Count == 0) return l; var w = Bild(Eben(b)); return l.Where(x => Bild(Eben(x)) == w).ToList(); }
    // Das Muster vom Baustein gehört schon zu diesem Umbau, und niemand sonst hängt daran, der nicht mit soll
    public bool Selbst(Baustein b, bool alle) { if (b.M.Id != BauId) return false; var l = Bausteine.Where(x => x != b && x.M == b.M).ToList(); return l.Count == 0 || alle && Gleiche(b).Count == l.Count; }
    // Liefert das Muster zum Bearbeiten. Mitgelieferte und mehrfach benutzte bekommen erst eine eigene Fassung, sonst änderte sich woanders etwas mit. bild: Eben(b) von vorhin, damit gewählte Noten dieselben bleiben
    public Muster Baue(Baustein b, bool alle, Muster bild = null) {
        var alt = b.M; if (Selbst(b, alle)) return alt; var ziele = alle ? Gleiche(b) : new List<Baustein>(); ziele.Add(b); var m = bild ?? Eben(b); m.Name = alt.Name; if (!alt.Eigen) { if (!m.Name.EndsWith(" (meins)")) m.Name += " (meins)"; } else if (Bausteine.Any(x => x.M == alt && !ziele.Contains(x))) m.Name = Zweitname(alt.Name);
        foreach (var x in ziele) { x.M = m; x.Stufen = 0; x.Fein = Fein.Neu(x.Fein, f => { f.Ab = f.Dauer = 0; f.Tempo = 1; f.Rueck = false; }); } BauId = m.Id; if (Gebaut != null) Gebaut(alt, m); return m; }

    // Zwei Fassungen im selben Song sollen nicht gleich heißen
    string Zweitname(string n) { var stamm = System.Text.RegularExpressions.Regex.Replace(n, " \\d{1,2}$", ""); for (int i = 2; ; i++) if (Bausteine.All(x => x.M.Name != stamm + " " + i)) return stamm + " " + i; }

    // ---------- Welche Note klingt so? ----------
    // Tonhöhen hier sind die, die man hört, mit Tonart und Harmonie. t: Schlag im Baustein
    public int Hoehe(Muster m, LNote n, Baustein b, double t) { return m.Beat ? n.M : InHarmonie(m, n, Akkordbei(b.Start + t)) + Verschub(m, Klingt(b)); }
    // false: Mit der Harmonie zusammen kommt dieser Ton an dieser Stelle nicht heraus
    public bool Schreib(Muster m, Baustein b, double t, int hoehe, double d, out int geschrieben) {
        geschrieben = hoehe; if (m.Beat) return true; int ton = hoehe - Verschub(m, Klingt(b)); while (ton < 0) ton += 12; geschrieben = ton; if (!m.Folgt) return true; geschrieben = Stufe(ton, -stufen[Akkordbei(b.Start + t)]); return InHarmonie(m, new LNote { M = geschrieben, D = d }, Akkordbei(b.Start + t)) == ton; }
    // Ein Ton an diese Stelle, so wie er klingen soll. Liegt da schon derselbe, wird es einer
    public LNote Lege(Muster m, Baustein b, double t, double d, int hoehe, int v) {
        int g; if (!Schreib(m, b, t, hoehe, d, out g)) { Ausschreiben(m, b); Schreib(m, b, t, hoehe, d, out g); } double tm = t % m.Lang; if (m.Lang - tm < 1e-6) tm = 0; var n = new LNote { T = tm, D = d, M = g, V = v }; Platz(m, n); m.Noten.Add(n); return n; }
    // Auf einer Taste klingt immer nur ein Ton: Der davor hört auf, wo dieser anfängt, und dieser vor dem nächsten
    public static void Platz(Muster m, LNote n) {
        foreach (var x in m.Noten.Where(x => x != n && x.M == n.M).ToList()) { if (Math.Abs(x.T - n.T) < .06) { n.V = Math.Max(n.V, x.V); m.Noten.Remove(x); } else if (m.Beat) continue; else if (x.T < n.T && x.T + x.D > n.T) x.D = n.T - x.T; else if (x.T > n.T && x.T < n.T + n.D) n.D = x.T - n.T; } }
    // Kurz anspielen, mit allem, was die Spur und der Baustein an Klang mitbringen. Liefert, womit es wieder aufhört
    public Action Tippe(Baustein b, int hoehe, int v) { var i = Klingt(b); int c; if (i.Datei == null || !kanal.TryGetValue(Schluessel(b, i), out c) || !bereit[c]) return () => { }; int ton = Taste(hoehe, i, Karte(i)); k.An(c, ton, v); return () => k.Aus(c, ton); }

    // ---------- Dazuspielen: Der Baustein läuft im Kreis, der Rest vom Song spielt mit, und jede Runde kommt dazu, was gespielt wird ----------
    Baustein dazu; double dazuAb, dazuVon, dazuLang; bool dazuGemerkt; readonly Dictionary<int, LNote> dazuOffen = new Dictionary<int, LNote>(); readonly List<LNote> dazuFertig = new List<LNote>(); public bool ImTakt = true; public int DazuToene { get; private set; } // Ab: Stand von Ablauf.Mono beim Anschlag
    public Baustein Dazu { get { return dazu; } } public bool DazuPasst { get { return dazu == null || Bausteine.Contains(dazu) && dazu.Start == dazuVon && dazu.Lang == dazuLang; } } // verschoben, gekürzt oder gelöscht: dann ist Schluss
    double Seitdem { get { return Math.Min(.5, uhr.Elapsed.TotalSeconds - letzteZeit) * bpm / 60; } } // seit dem letzten Schritt des Taktgebers
    public int DazuRunde { get { lock (schloss) return dazu == null || !spielt ? 0 : 1 + Math.Max(0, (int)((lauf.Mono - dazuAb) / dazuLang)); } }
    public void DazuAn(Baustein b) {
        if (!Aenderbar(b) || !Bausteine.Contains(b)) return; Los(); if (aufnahme != null || dazu != null || live != null && live.Laeuft) { Halt(); if (live != null) live.Raus(); } if (frageArt != 0) FrageAus(); ProbeAus(); LoopsAbwarten(); if (!bereit[Klickkanal]) Hinten(() => { k.WaehleAuf(Klickkanal, StudioKasten.Sets[0], .7); bereit[Klickkanal] = true; });
        lock (schloss) { dazu = b; dazuVon = b.Start; dazuLang = b.Lang; dazuOffen.Clear(); dazuFertig.Clear(); gehalten.Clear(); dazuGemerkt = false; DazuToene = 0; Grenzen(); bool drin = spielt && lauf.Pos >= b.Start && lauf.Pos < b.Ende; Anfang = b.Start; if (!drin) { if (spielt) { lauf.Still(); lauf.Stelle(b.Start); } else will = true; } dazuAb = lauf.Mono - (drin ? lauf.Pos - b.Start : 0); } Version++; }
    void DazuHoert(int typ, int a, int b) { // im Schloss
        if (dazu == null || !spielt) return; if (typ == 8) { if (pedal) gehalten.Add(a); else DazuLos(a); } if (typ != 9) return;
        DazuLos(a); gehalten.Remove(a); double p = lauf.Pos - dazuVon + Seitdem; if (p < 0) { if (lauf.Mono + Seitdem < dazuAb) return; p += dazuLang; } p %= dazuLang; double t = ImTakt ? Math.Round(p * 4) / 4 : p; if (t > dazuLang - .08) t = 0; /* knapp vor der Eins gehört zur nächsten Runde */ dazuOffen[a] = new LNote { T = t, Ab = lauf.Mono + Seitdem, M = a, V = b }; }
    void DazuLos(int taste) { LNote n; if (!dazuOffen.TryGetValue(taste, out n)) return; dazuOffen.Remove(taste); double d = lauf.Mono + Seitdem - n.Ab; n.D = Math.Min(dazuLang - n.T, ImTakt ? Math.Max(.25, Math.Round(d * 4) / 4) : Math.Max(.1, d)); dazuFertig.Add(n); }
    void DazuPedal() { foreach (var t in gehalten) DazuLos(t); gehalten.Clear(); }
    // Was gerade gedrückt ist, fürs Bild: Taste, Anfang und Dauer bis jetzt
    public List<LNote> DazuGedrueckt() { lock (schloss) { if (dazu == null) return new List<LNote>(); var i = Klingt(dazu); return dazuOffen.Values.Select(n => new LNote { T = n.T, D = Math.Max(.1, Math.Min(dazuLang - n.T, lauf.Mono + Seitdem - n.Ab)), M = n.M + i.Lage, V = n.V }).ToList(); } }
    // Holt fertige Töne in den Baustein. Eine ganze Aufnahme ist ein Schritt zurück
    public bool DazuEinbauen() {
        List<LNote> l; Baustein b; lock (schloss) { if (dazuFertig.Count == 0) return false; l = dazuFertig.ToList(); dazuFertig.Clear(); b = dazu; } if (b == null || !Bausteine.Contains(b)) return false; if (!dazuGemerkt) { dazuGemerkt = true; Merke(); }
        var m = Baue(b, false); Ausrollen(m, b.Lang); var i = Klingt(b); var ka = Karte(i); foreach (var n in l.OrderBy(x => x.Ab)) { DazuToene++; int hoehe = n.M + i.Lage; var x = Lege(m, b, n.T, m.Beat ? .25 : n.D, hoehe, n.V); lock (schloss) lauf.Sperre(b.Spur, Taste(Hoehe(m, x, b, n.T), i, ka), b.Start + n.T, n.Ab + dazuLang / 2); }
        m.Bild = null; Neu(); return true; }
    // Fertig: Was noch gedrückt ist, endet hier. Hält nichts an, das macht Halt
    void DazuSchluss() { if (dazu == null) return; lock (schloss) { foreach (var t in dazuOffen.Keys.ToList()) DazuLos(t); gehalten.Clear(); } DazuEinbauen(); lock (schloss) { dazu = null; dazuFertig.Clear(); Grenzen(); } Version++; }
}
}
