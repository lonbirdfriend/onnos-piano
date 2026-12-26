// Tonart, „Passt immer“ und „Frage und Antwort“ im Studio. Nichts davon ist Pflicht: Ohne Zutun klingt alles wie immer
// Innen bleibt jeder Song in C. Die Tonart ist eine Zahl von 0 bis 11 und kommt erst dazu, wenn die Töne für den Klangmotor aufgeschrieben werden (Studio.Toene)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
// Eine Tonleiter, von C aus gezählt. Moll beginnt auf dem A, das sind dieselben Töne
class Leiter {
    public string Name, Kurz, Zeichen, Info; public int[] Toene; public int Blau = -1; public bool NurMoll; // Blau: Ton zum Durchlaufen, auf den nie etwas rutscht
    public static readonly Leiter[] Alle = {
        new Leiter { Name = "Immer schön", Kurz = "Fünftonleiter", Zeichen = "ph-sun-fill", Info = "Nur fünf Töne, und keiner stört.", Toene = new[] { 0, 2, 4, 7, 9 } },
        new Leiter { Name = "Alle passenden", Kurz = "Tonleiter", Zeichen = "ph-stairs-fill", Info = "Alle Töne, die zum Song gehören.", Toene = new[] { 0, 2, 4, 5, 7, 9, 11 } },
        new Leiter { Name = "Blues", Kurz = "Bluesleiter", Zeichen = "saxophone", Info = "Die blaue Taste ist die Blue Note. Spiel sie kurz und geh gleich weiter.", Toene = new[] { 0, 2, 3, 4, 7, 9 }, Blau = 3 },
        new Leiter { Name = "Geheimnisvoll", Kurz = "harmonisch Moll", Zeichen = "ph-shooting-star-fill", Info = "Ein Ton ist anders als sonst. Das klingt nach Wüste und Nebel.", Toene = new[] { 9, 11, 0, 2, 4, 5, 8 }, NurMoll = true } };
    public string Fach(int tonart, bool moll) { int n = Array.IndexOf(Alle, this); if (n == 3) return Spr.F("{0}-Moll, harmonisch", Studio.Grundton(tonart, true)); var t = Studio.TonartName(tonart, moll || NurMoll); return n == 0 ? Spr.F("{0}-Pentatonik", t) : n == 1 ? t : Spr.F("{0}-Bluesleiter", t); }
    public bool Drin(int m, int tonart) { return Toene.Contains(((m - tonart) % 12 + 12) % 12); } public bool IstBlau(int m, int tonart) { return Blau >= 0 && ((m - tonart) % 12 + 12) % 12 == Blau; }
    // Für jede Taste der Ton, der klingen soll: sie selbst oder die nächste passende, bei gleichem Abstand die tiefere
    public int[] Tafel(int tonart) { var r = new int[128]; for (int m = 0; m < 128; m++) { r[m] = m; if (Drin(m, tonart)) continue; for (int d = 1; d < 12; d++) { if (m - d >= 0 && Drin(m - d, tonart) && !IstBlau(m - d, tonart)) { r[m] = m - d; break; } if (m + d < 128 && Drin(m + d, tonart) && !IstBlau(m + d, tonart)) { r[m] = m + d; break; } } } return r; }
}

// Tasten, die auf einen anderen Ton rutschen. Jede gehaltene Taste merkt sich, was sie ausgelöst hat; losgelassen wird genau das
partial class Klang {
    struct Halt { public int M, P, T; } readonly List<Halt> halten = new List<Halt>(); public volatile Func<int, int> Passend; static readonly Dictionary<int, int> nichts = new Dictionary<int, int>(); volatile Dictionary<int, int> gerutscht = nichts; public Dictionary<int, int> Gerutscht { get { return gerutscht; } } // Taste -> die, die klingt; wird immer im Ganzen ersetzt
    int Greife(int m, out int t) { var f = Passend; int p = f == null || m < 0 || m > 127 ? m : f(m); t = Ton(p); lock (halten) { halten.Add(new Halt { M = m, P = p, T = t }); if (p != m) Rutschbild(); } return p; }
    // Falsch: Eine andere Taste hält denselben Ton noch, er klingt weiter
    bool Lasse(int m, int t, out int p) { p = m; lock (halten) { int i = halten.FindLastIndex(x => x.M == m && x.T == t); if (i < 0) return true; p = halten[i].P; halten.RemoveAt(i); int q = p; if (p != m) Rutschbild(); return !halten.Any(x => x.T == t && (x.P != x.M || q != m)); } }
    void Rutschbild() { var d = new Dictionary<int, int>(); foreach (var x in halten) if (x.P != x.M) d[x.M] = x.P; gerutscht = d.Count == 0 ? nichts : d; }
    public int Gehalten { get { lock (halten) return halten.Count; } }
}

partial class Studio {
    // ---------- Tonart ----------
    int tonart; public int Tonart { get { return tonart; } } public int Versatz { get { return tonart > 6 ? tonart - 12 : tonart; } } // höchstens 6 hinauf, 5 hinunter
    static readonly int[] vorzeichen = { 0, -5, 2, -3, 4, -1, 6, 1, -4, 3, -2, 5 }; public int Vorzeichen { get { return vorzeichen[tonart]; } }
    static readonly string[] kreuzNamen = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "H" }, bNamen = { "C", "Db", "D", "Eb", "E", "F", "Gb", "G", "Ab", "A", "B", "H" }, kreuzEn = { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "A♯", "B" }, bEn = { "C", "D♭", "D", "E♭", "E", "F", "G♭", "G", "A♭", "A", "B♭", "B" };
    public string Akkord(int a) { return (Vorzeichen < 0 ? Spr.En ? bEn : bNamen : Spr.En ? kreuzEn : kreuzNamen)[(grund[a] + tonart) % 12] + (moll[a] ? "m" : ""); }
    static readonly string[] durNamen = { "C", "Des", "D", "Es", "E", "F", "Fis", "G", "As", "A", "B", "H" }, mollNamen = { "a", "b", "h", "c", "cis", "d", "dis", "e", "f", "fis", "g", "gis" }, durEn = { "C", "D♭", "D", "E♭", "E", "F", "F♯", "G", "A♭", "A", "B♭", "B" }, mollEn = { "A", "B♭", "B", "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯" };
    public static string Grundton(int t, bool moll) { return (moll ? Spr.En ? mollEn : mollNamen : Spr.En ? durEn : durNamen)[t]; } // deutsch h ist englisch B
    public static string TonartName(int t, bool moll) { return Spr.F(moll ? "{0}-Moll" : "{0}-Dur", Grundton(t, moll)); }
    public static string TonartText(int t, bool moll) { int v = vorzeichen[t], n = Math.Abs(v); var name = TonartName(t, moll); return n == 0 ? Spr.F("{0}, keine Vorzeichen", name) : n == 1 ? Spr.F(v < 0 ? "{0}, ein b" : "{0}, ein Kreuz", name) : Spr.F(v < 0 ? "{0}, {1} b" : "{0}, {1} Kreuze", name, Spr.T(new[] { "zwei", "drei", "vier", "fünf", "sechs" }[n - 2])); }
    // Ein Song steht in Moll, wenn er auf Am anfängt oder die ersten vier Takte dort landen
    public bool InMoll { get { return Harmonie[0] == 5 || Harmonie[0] != 0 && Harmonie[3] == 5; } }
    // Trommeln, Geräusche und Instrumente mit nur ein paar festen Tönen haben keine Tonart
    public static bool Stimmbar(Instrument i) { return i != null && (i.Gruppe != "Trommeln" || i.Name == "Pauken") && (i.Klingend.Length == 0 || i.Klingend.Length > 14); }
    public int Verschub(Muster m, Instrument i) { return tonart == 0 || m.Beat || m.IstKlang || !Stimmbar(i) ? 0 : Versatz; }
    // Selbst gespielt wird, wie es klingen soll; aufgeschrieben wird es in C
    int Geschrieben(int ton, Muster m) { ton -= Verschub(m, m.Mit); while (ton < 0) ton += 12; return ton; }
    public void SetzeTonart(int t) { t = (t % 12 + 12) % 12; if (t == tonart || NimmtAuf) return; if (dazu != null) Halt(); ProbeAus(); lock (schloss) { tonart = t; lauf.Still(); } Neu(); }
    // In der Datei steht die Tonart nur, wenn es nicht C ist. Ältere Fassungen überlesen die Zeile
    void TonartSchreib(System.Text.StringBuilder r) { if (tonart != 0) r.AppendLine("tonart|" + tonart); }
    static int TonartAus(string[][] z) { var t = z.LastOrDefault(x => x[0] == "tonart"); return t == null ? 0 : (int)Z(t[1], 0, 11); }

    // ---------- Frage und Antwort: Zwei Takte spielt Onno, zwei Takte sind für dich. Läuft im selben Takt wie der Song ----------
    public const int FrageKanal = 124; public const double FrageLang = 8; Ablauf frage; volatile int frageArt; Muster antwort; double frageOrt; Func<int, int, List<LNote>> frageVers; Instrument frageMit; readonly Dictionary<int, LNote> frageOffen = new Dictionary<int, LNote>(); readonly HashSet<int> frageHalt = new HashSet<int>(); public Action<Muster, double> Beantwortet;
    public bool FrageAn { get { return frageArt != 0; } } public double FragePos { get { lock (schloss) return frageArt == 2 ? frage.Pos : -9; } } // unter 0 warten, bis 8 Onno, bis 16 die Antwort
    public void Frage(Instrument onno, Instrument mit, Func<int, int, List<LNote>> vers) {
        Los(); FrageAus(); ProbeAus(); if (frage == null) frage = new Ablauf(k) { Bereit = x => bereit[x] }; bereit[FrageKanal] = false; Hinten(() => { k.WaehleAuf(FrageKanal, onno, .9); k.Regler(FrageKanal, 91, 50); bereit[FrageKanal] = true; });
        lock (schloss) { frageMit = onno; frageVers = vers; antwort = new Muster { Id = Muster.NeueId(), Name = "Meine Antwort", Mit = mit, Lang = FrageLang }; frageOffen.Clear(); frageHalt.Clear(); frageArt = 1; } if (!Spielt) Spiele(); }
    public void FrageAus() { lock (schloss) { frageArt = 0; if (frage != null) frage.Still(); frageOffen.Clear(); frageHalt.Clear(); } }
    public void AntwortMit(Instrument i) { lock (schloss) if (frageArt == 2 && antwort.Noten.Count == 0 && frageOffen.Count == 0) antwort.Mit = i; }
    public List<int> FrageToene { get { var l = new List<int>(); lock (schloss) if (frageArt == 2) foreach (var x in frage.F) if (x.T <= frage.Pos && x.T + x.D > frage.Pos) l.Add(x.Ton); return l; } }
    double Voraus(double um) { double p = Math.Round((lauf.Pos + um) / Takt) * Takt, l = lauf.Bis - lauf.Von; if (l >= Takt) while (p >= lauf.Bis - 1e-6) p -= l; return Math.Max(0, Math.Min(MaxLang - Takt, p)); }
    void FrageSchritt(double d) { // im Schloss, der Song läuft
        if (frageArt == 1) { if (!bereit[FrageKanal]) return; double rest = Takt - lauf.Pos % Takt; if (rest < .5) rest += Takt; Func<double, int> ak = um => Harmonie[(int)(Voraus(rest + um) / Takt)]; var m = new Muster { Mit = frageMit, Lang = FrageLang }; int v = Verschub(m, frageMit); var karte = Karte(frageMit);
            frage.F = frageVers(ak(0), ak(Takt)).Select(n => new SEr { T = n.T, D = n.D, K = FrageKanal, Ton = Taste(n.M + v, frageMit, karte), V = n.V, Spur = -1 }).OrderBy(n => n.T).ToArray(); frageOrt = Math.Min(MaxLang - FrageLang, Voraus(rest + FrageLang)); frage.Von = -rest; frage.Bis = 2 * FrageLang; frage.Kreis = false; frage.Stelle(-rest); frageArt = 2; }
        frage.Vor(d); if (!frage.Fertig) return; foreach (var t in frageOffen.Keys.ToList()) FrageLos(t); frage.Still(); var a = antwort; frageArt = 0; var f = Beantwortet; if (f != null) f(a, frageOrt); }
    void FrageHoert(int typ, int a, int b) { // im Schloss
        if (frageArt != 2) return; if (typ == 11 && a == 64 && b < 64) { foreach (var t in frageHalt) FrageLos(t); frageHalt.Clear(); return; } double p = AntwortPos;
        if (typ == 9) { FrageLos(a); frageHalt.Remove(a); if (p < -.3 || p > FrageLang - .2) return; frageOffen[a] = new LNote { T = Math.Min(FrageLang - .25, Math.Max(0, Math.Round(p * 4) / 4)), Ab = p, M = a, V = b }; } else if (typ == 8) { if (pedal) frageHalt.Add(a); else FrageLos(a); } }
    double AntwortPos { get { return frage.Pos - FrageLang + Math.Min(.5, uhr.Elapsed.TotalSeconds - letzteZeit) * bpm / 60; } }
    void FrageLos(int taste) { LNote n; if (!frageOffen.TryGetValue(taste, out n)) return; frageOffen.Remove(taste); n.D = Math.Min(FrageLang - n.T, Math.Max(.25, Math.Round((AntwortPos - n.Ab) * 4) / 4)); n.Ab = 0; n.M = Geschrieben(n.M + antwort.Mit.Lage, antwort); antwort.Noten.RemoveAll(x => x.M == n.M && x.T == n.T); foreach (var x in antwort.Noten) if (x.M == n.M && x.T < n.T && x.T + x.D > n.T) x.D = n.T - x.T; antwort.Noten.Add(n); }

    static readonly double[][] rhythmen = { new[] { 0.0, 1, 2, 3, 4, 6 }, new[] { 0.0, .5, 1, 2, 4, 5, 6 }, new[] { 0.0, 1.5, 2, 3, 4, 5, 6 }, new[] { 0.0, 1, 1.5, 2, 4, 6 }, new[] { 0.0, 1, 2, 4, 4.5, 5, 6 } };
    // Eine kleine Melodie zum Nachspielen: meist Schritt für Schritt, auf der Eins und am Ende ein Ton aus dem Akkord
    public static List<LNote> Vers(Leiter l, int a1, int a2, Random z) {
        var pool = Enumerable.Range(60, 20).Where(m => l.Drin(m, 0)).ToList(); var r = rhythmen[z.Next(rhythmen.Length)]; var e = new List<LNote>(); int i = pool.Count / 2 + z.Next(-1, 2); for (int n = 0; n < r.Length; n++) { bool ende = n == r.Length - 1; int a = r[n] < Takt ? a1 : a2;
            if (n > 0) { int s = new[] { -2, -1, -1, 1, 1, 2 }[z.Next(6)]; if (i + s < 0 || i + s >= pool.Count) s = -s; i += s; } if (r[n] % Takt == 0 || ende) i = Enumerable.Range(0, pool.Count).Where(j => Drin(pool[j], a)).OrderBy(j => Math.Abs(j - i)).ThenBy(j => j).First();
            e.Add(new LNote { T = r[n], D = ende ? 1.5 : (r[n + 1] - r[n]) * .92, M = pool[i], V = r[n] % Takt == 0 ? 104 : 92 }); } return e; }
}

partial class Fenster {
    // ---------- Höher oder tiefer, im Fenster der Stimmung ----------
    List<TextBlock> akkordTexte = new List<TextBlock>(); TextBlock AkkordText(int a) { var t = Ui.Fett(studio.Akkord(a), 14, F.Dunkel); t.Tag = a; akkordTexte.Add(t); return t; }
    static string HoeherText(int v) { int n = Math.Abs(v); return Spr.T(v == 0 ? "So wie immer" : v > 0 ? n == 1 ? "Ein kleines bisschen höher" : n < 4 ? "Etwas höher" : "Viel höher" : n == 1 ? "Ein kleines bisschen tiefer" : n < 4 ? "Etwas tiefer" : "Viel tiefer"); }
    Button[] tonartStufen; UIElement TonartTeil() {
        var texte = akkordTexte; akkordTexte = new List<TextBlock>(); var gross = Ui.Fett("", 18); var fach = Ui.Text("", 13, F.Text2); var balken = new Border[12]; var stufen = new Button[12]; tonartStufen = stufen;
        Action male = () => { foreach (var t in texte) t.Text = studio.Akkord((int)t.Tag); for (int i = 0; i < 12; i++) balken[i].Background = i - 5 == studio.Versatz ? F.Sonne : i == 5 ? F.B("#6F8599") : F.B("#2C4358"); gross.Text = HoeherText(studio.Versatz); fach.Text = Studio.TonartText(studio.Tonart, studio.InMoll); };
        var r = new StackPanel { Orientation = Orientation.Horizontal }; for (int i = 0; i < 12; i++) { int v = i - 5; balken[i] = new Border { Width = schmal ? 22 : 24, Height = 13 + i * 2.6, CornerRadius = new CornerRadius(6), VerticalAlignment = VerticalAlignment.Bottom }; var b = stufen[i] = Ui.Knopf(balken[i], () => TonartNehmen(v, male)); b.Height = 48; b.Padding = new Thickness(3, 2, 3, 2); b.VerticalContentAlignment = VerticalAlignment.Bottom; b.Background = Brushes.Transparent; b.Tag = new CornerRadius(8); b.ToolTip = Tipp(Spr.Roh(HoeherText(v) + ": " + Studio.TonartName((v + 12) % 12, studio.InMoll))); r.Children.Add(b); }
        male(); Func<string, TextBlock> am = t => { var x = Ui.Text(t, 13, F.Text2); x.VerticalAlignment = VerticalAlignment.Bottom; x.Margin = new Thickness(6, 0, 6, 3); return x; }; var treppe = new StackPanel { Orientation = Orientation.Horizontal }; treppe.Children.Add(am("tiefer")); treppe.Children.Add(r); treppe.Children.Add(am("höher")); var wo = Ui.Spalte(gross, fach); wo.Width = 210; wo.VerticalAlignment = VerticalAlignment.Bottom; var zeile = new WrapPanel(); zeile.Children.Add(wo); zeile.Children.Add(treppe);
        return new Border { Background = F.B("#101C2A"), CornerRadius = new CornerRadius(16), Padding = new Thickness(16, 12, 14, 14), Margin = new Thickness(0, 4, 10, 0), Child = Ui.Spalte(Ui.Fett("Wenn du magst: alles höher oder tiefer", 16), Ui.Rand(Ui.Text("Der ganze Song rutscht mit. Praktisch, wenn du dazu singst.", 14, F.Text2), 0, 2, 0, 8), zeile) }; }
    void TonartNehmen(int v, Action danach) {
        if (studio.NimmtAuf) { Hinweis("ph-record-fill", "Mach erst die Aufnahme fertig.", cGelb); return; } if (v == studio.Versatz) { TonartHoeren(); return; } studio.Merke(); studio.SetzeTonart(v); StudioNeu(); PasstNeu(); danach(); TonartHoeren(); }
    // Steht der Song, gibt es einen kleinen Vorgeschmack
    void TonartHoeren() { if (studio.Spielt) return; var t = studio.InMoll ? new[] { 57, 60, 64, 69 } : new[] { 60, 64, 67, 72 }; var m = new Muster { Id = "tonart", Art = "eigen", Mit = instrumente[0], Lang = 4 }; for (int i = 0; i < 4; i++) m.Noten.Add(new LNote { T = i * .5, D = 3.6 - i * .5, M = t[i], V = 88 }); studio.Hoere(m); }

    // ---------- „Passt immer“: passende Tasten leuchten, falsche rutschen ----------
    bool passtAn; volatile int[] passtTafel; string passtBild = ""; Button passtKnopf; static readonly Brush passtGruen = F.B("#3FBF8A"), passtHeim = F.B("#1FA873"), passtBlau = F.B("#3D7BFF");
    int PasstWahl { get { return Math.Max(0, Math.Min(Leiter.Alle.Length - 1, Stand.Hole("passt:leiter"))); } } bool PasstRutscht { get { return Stand.Hole("passt:nurlicht") == 0; } }
    UIElement PasstKnopf() { passtKnopf = Ui.Knopf("ph-magnet-fill", "Passt immer", PasstKlick); passtKnopf.FontSize = 14; passtKnopf.Padding = new Thickness(12, 8, 13, 8); passtKnopf.Margin = new Thickness(16, 0, 0, 0); passtKnopf.ToolTip = Tipp("Spiel zum Song mit. Die passenden Tasten leuchten, und falsche Töne gibt es nicht."); return passtKnopf; }
    void PasstPlatz(bool tastenDa) { if (passtKnopf == null) return; bool eng = schmal && tastenDa; studioTempo.Width = eng ? 64 : 110; passtKnopf.Margin = new Thickness(eng ? 8 : 16, 0, 0, 0); } // neben der Oktave ist es sonst zu voll
    void PasstKlick() { if (studio == null || tab != "Studio") return; if (passtAn && kasten == "passt") PasstAus(); else if (!studio.NimmtAuf) PasstZeigen(); }
    void PasstZeigen() { passtAn = true; kasten = "passt"; if (strahl != null) { strahl.SpurWahl = -1; strahl.InvalidateVisual(); } PasstNeu(); StudioLinksZeigen(); }
    void PasstAus() { FrageSchluss(); passtAn = false; if (kasten == "passt") kasten = "fertig"; PasstNeu(); StudioLinksZeigen(); }
    int Passender(int m) { var t = passtTafel; return t == null || tab != "Studio" || automat != null || stube != null || titel != null ? m : t[m]; } // läuft im MIDI-Faden, darum nur nachschlagen
    // Alles neu rechnen, wenn sich Leiter, Tonart, Instrument oder Seite geändert haben
    void PasstNeu() {
        bool gilt = passtAn && tab == "Studio" && studio != null && Studio.Stimmbar(aktuell); var s = !gilt ? passtAn + "" : PasstWahl + "|" + studio.Tonart + "|" + studio.InMoll + "|" + PasstRutscht + "|" + aktuell.Name; if (s == passtBild) return; passtBild = s; if (passtKnopf != null) { passtKnopf.Background = passtAn ? F.Sonne : F.Hoch; passtKnopf.Foreground = passtAn ? F.Dunkel : F.Text; }
        if (!gilt) { passtTafel = null; klang.Passend = null; tasten.Leise = null; } else { var l = Leiter.Alle[PasstWahl]; int heim = (studio.Tonart + (studio.InMoll || l.NurMoll ? 9 : 0)) % 12; tasten.Leise = Enumerable.Range(0, 128).Select(m => !l.Drin(m, studio.Tonart) ? null : l.IstBlau(m, studio.Tonart) ? passtBlau : m % 12 == heim ? passtHeim : passtGruen).ToArray(); passtTafel = PasstRutscht ? l.Tafel(studio.Tonart) : null; klang.Passend = PasstRutscht ? new Func<int, int>(Passender) : null; }
        tasten.InvalidateVisual(); if (tab == "Studio" && kasten == "passt" && studioLinks != null) StudioLinksZeigen(); }
    void PasstTakt() { if (passtAn || passtBild == "True") PasstNeu(); FrageTakt(); }
    static string TasteName(Dictionary<int, int> g, int m) { int p; return Ton.Name(g.TryGetValue(m, out p) ? p : m); }

    UIElement PasstSeite() {
        if (frageSeite) return FrageSeite(); var s = new StackPanel { Margin = new Thickness(0, 0, 6, 8) }; var zu = Ui.Knopf("ph-arrow-left-bold", null, () => { kasten = "fertig"; StudioLinksZeigen(); }); zu.Width = zu.Height = 36; zu.ToolTip = Tipp("Zurück zu den Bausteinen, die Tasten leuchten weiter"); var aus = Ui.Knopf("Aus", PasstAus); aus.FontSize = 13.5; aus.Padding = new Thickness(11, 7, 11, 7); aus.ToolTip = Tipp("Tasten wieder ganz normal"); var kopf = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 8) }; DockPanel.SetDock(aus, Dock.Right); kopf.Children.Add(zu); kopf.Children.Add(aus); var ti = Ui.Fett("Passt immer", schmal && Spr.En ? 16.5 : 19); ti.VerticalAlignment = VerticalAlignment.Center; ti.Margin = new Thickness(11, 0, 0, 0); kopf.Children.Add(ti); s.Children.Add(kopf);
        var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -6, 0) }; for (int i = 0; i < Leiter.Alle.Length; i++) { int nr = i; var l = Leiter.Alle[i]; bool ja = i == PasstWahl; var na = Ui.Fett(l.Name, schmal ? 12.5 : 14, ja ? F.Dunkel : F.Text); var ku = Ui.Text(i == 1 ? l.Fach(studio.Tonart, studio.InMoll) : l.Kurz, 11.5, ja ? F.B("#4A4022") : F.Text2); foreach (var t in new[] { na, ku }) t.TextWrapping = TextWrapping.NoWrap; var b = Ui.Knopf(Ui.Spalte(na, ku), () => { Stand.Setze("passt:leiter", nr); PasstNeu(); }); b.Height = klein ? 42 : 48; b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(schmal ? 9 : 12, klein ? 2 : 4, 4, klein ? 2 : 4); b.Margin = new Thickness(0, 0, 6, klein ? 5 : 6); b.ToolTip = Tipp(l.Fach(studio.Tonart, studio.InMoll)); if (ja) b.Background = F.Sonne; g.Children.Add(b); } s.Children.Add(g);
        var w = Leiter.Alle[PasstWahl]; bool geht = Studio.Stimmbar(aktuell); s.Children.Add(Ui.Rand(Ui.Text(geht ? Spr.Roh(Spr.T(w.Info) + (klein ? "" : " (" + w.Fach(studio.Tonart, studio.InMoll) + ")")) : Spr.F("{0} hat keine Tonleiter. Hier passt sowieso alles.", Anzeige.Von(aktuell)), 13, F.Text2), 2, 2, 0, 4)); var ru = new CheckBox { Content = Spr.T("Falsche Töne rutschen"), IsChecked = PasstRutscht, Margin = new Thickness(2, 3, 0, klein ? 6 : 9), ToolTip = Tipp("Aus: Die Tasten leuchten nur, und du spielst, was du willst.") }; ru.Click += (o, e) => { Stand.Setze("passt:nurlicht", ru.IsChecked == true ? 0 : 1); PasstNeu(); }; s.Children.Add(ru);
        var fr = Ui.Knopf("ph-music-notes-fill", "Frage und Antwort", FrageBeginnen); fr.HorizontalAlignment = HorizontalAlignment.Stretch; fr.FontSize = 14; fr.Background = F.B("#5CC8D7"); fr.Foreground = F.Dunkel; fr.Height = klein ? 36 : 42; fr.Padding = new Thickness(8, 4, 8, 4); fr.IsEnabled = geht; fr.ToolTip = Tipp("Onno spielt zwei Takte vor, dann bist du dran"); s.Children.Add(fr);
        Func<string, int, Button> p = (z, d) => { var b = Ui.Knopf(z, null, () => { Nachbar(d); PasstNeu(); StudioLinksZeigen(); }); b.Background = Brushes.Transparent; b.Width = b.Height = 30; return b; }; var ins = Ui.Fett(Anzeige.Von(aktuell), 13.5); ins.Width = schmal ? 100 : 158; ins.TextWrapping = TextWrapping.NoWrap; ins.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(new Border { Background = F.Flaeche, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Margin = new Thickness(0, 9, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, Child = Ui.Reihe(p("ph-caret-left-bold", -1), Ui.Zeichen(aktuell.Symbol, 22, F.Pinsel(F.Gruppe(aktuell.Gruppe))), Ui.Rand(ins, 9, 0, 0, 0), p("ph-caret-right-bold", 1)) }); return Ui.Rollen(s); }

    // ---------- Frage und Antwort ----------
    bool frageSeite; Muster frageAntwort; double frageVon; string frageWort; TextBlock frageGross, frageKlein; Border[] fragePunkte; string frageBild = "";
    static readonly string[] frageLob = { "Oh, das war hübsch!", "Das merk ich mir.", "Klingt nach Meer.", "Da wippen mir die Federn.", "Schön! Und jetzt noch mal?" };
    void FrageBeginnen() {
        if (studio.NimmtAuf) return; if (studio.Bausteine.Count == 0) { Hinweis("ph-music-notes-fill", "Leg erst ein paar Bausteine hin, dann spielt Onno dazu.", cGelb); return; } if (!Studio.Stimmbar(aktuell)) return; frageAntwort = null; frageSeite = true; if (!studio.Kreis) { studio.SetzeKreis(true); StudioStand(); }
        var l = Leiter.Alle[PasstWahl]; var o = instrumente.FirstOrDefault(i => i.Name == (aktuell.Name == "Panflöte" ? "Akkordeon" : "Panflöte")) ?? instrumente[0]; studio.Beantwortet = (m, von) => Dispatcher.BeginInvoke(new Action(() => FrageFertig(m, von))); studio.Frage(o, aktuell, (a, b) => Studio.Vers(l, a, b, zufall)); StudioLinksZeigen(); StudioStand(); }
    void FrageFertig(Muster m, double von) { if (!frageSeite || tab != "Studio") return; tasten.Ziele.Clear(); tasten.InvalidateVisual(); frageAntwort = m.Noten.Count == 0 ? null : m; frageVon = von; frageWort = m.Noten.Count == 0 ? "Pst, war da was?" : frageLob[zufall.Next(frageLob.Length)]; if (kasten == "passt") StudioLinksZeigen(); }
    void FrageSchluss() { if (!frageSeite) return; frageSeite = false; frageAntwort = null; studio.FrageAus(); if (tab == "Studio") tasten.Ziele.Clear(); tasten.InvalidateVisual(); }
    void FrageLegen() { var m = frageAntwort; if (m == null || studio.NimmtAuf) return; frageAntwort = null; frageWort = "Liegt im Song."; StudioAufgenommen(m, frageVon); }
    UIElement FrageSeite() {
        var s = new StackPanel { Margin = new Thickness(0, 0, 6, 8) }; var zu = Ui.Knopf("ph-arrow-left-bold", null, () => { FrageSchluss(); StudioLinksZeigen(); }); zu.Width = zu.Height = 36; s.Children.Add(Ui.Rand(Ui.Reihe(zu, Ui.Rand(Ui.Fett("Frage und Antwort", schmal ? 17 : 19), 11, 0, 0, 0)), 0, 0, 0, 10)); bool an = studio.FrageAn; frageBild = ""; frageGross = Ui.Fett(an ? "Gleich geht es los" : frageWort ?? "", 20); frageKlein = Ui.Text(an ? "Hör erst einmal zu, Onno fängt an." : frageAntwort != null ? "Willst du deine Antwort behalten?" : "Magst du noch eine Runde?", 13.5, F.Text2);
        var karte = Ui.Spalte(frageGross, Ui.Rand(frageKlein, 0, 3, 0, 0)); if (an) { var r = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(-2, 12, -2, 0) }; fragePunkte = new Border[8]; for (int i = 0; i < 8; i++) r.Children.Add(fragePunkte[i] = new Border { Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(i == 4 ? 7 : 2, 0, 2, 0), Background = F.B("#2C4358") }); karte.Children.Add(r); } else fragePunkte = null; s.Children.Add(new Border { Background = F.Flaeche, CornerRadius = new CornerRadius(16), Padding = new Thickness(15, 13, 15, 15), Child = karte });
        if (!an) { var w = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; if (frageAntwort != null) { var b = Ui.Knopf("ph-plus-bold", "In den Song", FrageLegen, true); b.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(b); } var n = Ui.Knopf("ph-repeat-bold", "Noch einmal", FrageBeginnen, frageAntwort == null); n.Margin = new Thickness(0, 0, 0, 8); w.Children.Add(n); foreach (Button b in w.Children) { b.FontSize = 14; b.Padding = new Thickness(12, 9, 13, 9); } s.Children.Add(w); } return Ui.Rollen(s); }
    // Jedes Bild: Wer ist dran, welcher Schlag, und welche Tasten Onno gerade drückt
    void FrageTakt() {
        if (!frageSeite) return; if (tab != "Studio" || kasten != "passt" || !passtAn || studio.NimmtAuf) { FrageSchluss(); return; } if (!studio.FrageAn) return; if (!studio.Spielt) { studio.FrageAus(); tasten.Ziele.Clear(); tasten.InvalidateVisual(); frageAntwort = null; frageWort = Spr.T("Pause", "angehalten"); StudioLinksZeigen(); return; }
        studio.AntwortMit(aktuell); double p = studio.FragePos; var on = studio.FrageToene; int teil = p < 0 ? 0 : p < Studio.FrageLang ? 1 : 2; var bild = teil + "|" + (int)Math.Floor(p) + "|" + string.Join(",", on.Select(x => x.ToString()).ToArray()); if (bild == frageBild) return; frageBild = bild; if (frageGross == null || fragePunkte == null) return;
        tasten.Ziele.Clear(); foreach (int t in on) tasten.Ziele[t - aktuell.Lage] = F.Rechts; tasten.InvalidateVisual(); frageGross.Text = Spr.T(teil == 0 ? "Gleich geht es los" : teil == 1 ? "Onno spielt vor" : "Jetzt du!"); frageKlein.Text = Spr.T(teil == 0 ? "Hör erst einmal zu, Onno fängt an." : teil == 1 ? "Die Tasten zeigen, was er spielt." : "Spiel es nach oder denk dir etwas aus."); int schlag = teil == 0 ? -1 : (int)Math.Floor(p) % 8; for (int i = 0; i < 8; i++) fragePunkte[i].Background = i <= schlag ? teil == 1 ? F.Rechts : F.Sonne : F.B("#2C4358"); }
}
}
