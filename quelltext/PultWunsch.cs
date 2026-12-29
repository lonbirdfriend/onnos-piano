// Der Streifen mit dem Publikum über dem Brett und die Wünsche der Tiere. Gemalt wird in PultPublikum.cs, der Auftritt steht in PultAuftritt.cs
// Ein Wunsch ist eine kleine Einladung, nie eine Aufgabe: Wer ihn erfüllt, bekommt Jubel. Wer nicht, bekommt nichts zu hören, die Blase geht einfach wieder weg.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Was am Pult gerade los ist, achtmal in der Sekunde nachgesehen
class PultSicht {
    public int An, Schlagzeug, Bass, Melodie, Szene = -1, Reihen, Voll, Aufnahmen; public double Filter, Echo, Hall, Tempo, Drop, Schlag; public bool Hakt, Bremst, Spielt; public long Muster; // Reihen: aus wie vielen Szenen gerade etwas läuft, Voll: in so vielen Spuren liegt etwas, Muster: Fingerabdruck von dem, was läuft
    public int Tasten; // so oft wurde bisher eine Sofort-Taste gedrückt
}
class Wunsch {
    public string Id, Text; public bool Lehrt; public double Dauer = 40; public Func<PultSicht, bool> Geht; /* a: als der Wunsch kam, j: jetzt */ public Func<PultSicht, PultSicht, WunschLauf, bool> Da;
}
// Was seit dem Wunsch geschah
class WunschLauf { public double Zeit, Halt, Ruhig, DropHoch; public bool Leer, OhneBass, Losgelassen; public bool Halte(bool ja, double sek) { return ja && Halt >= sek; } }

class Wuensche {
    static Wunsch W(string id, string text, Func<PultSicht, bool> geht, Func<PultSicht, PultSicht, WunschLauf, bool> da, bool lehrt = false, double dauer = 40) { return new Wunsch { Id = id, Text = text, Geht = geht, Da = da, Lehrt = lehrt, Dauer = dauer }; }
    // Die ersten fünf zeigen, was das Pult kann. Sie kommen nur, solange jemand das noch nie gemacht hat
    public readonly Wunsch[] Alle;
    public Func<bool> KannSingen = () => false, KannTasten = () => false; public Func<int> Szenen = () => 0; public Func<bool> KannBass = () => false;
    public Wuensche() {
        Alle = new[] {
            W("szene", "Nimm mal eine andere Szene", s => Szenen() > 1, (a, j, l) => j.Szene >= 0 && j.Szene != a.Szene, true),
            W("schlagzeug", "Mal nur Schlagzeug", s => s.Schlagzeug > 0 && s.An > s.Schlagzeug, (a, j, l) => l.Halte(j.Schlagzeug > 0 && j.An == j.Schlagzeug, .5), true),
            W("drop", "Halt mal den Drop gedrückt", s => s.An > 1, (a, j, l) => l.Losgelassen && l.DropHoch > .2, true),
            W("pause", "Jetzt eine Pause, dann alles", s => s.An > 2, (a, j, l) => l.Leer && j.An >= Math.Max(2, a.An - 1), true, 50),
            W("singen", "Sing mir was ein", s => KannSingen(), (a, j, l) => j.Aufnahmen > a.Aufnahmen, true, 75),
            W("bass", "Mehr Bass bitte", s => s.Bass == 0 && KannBass(), (a, j, l) => j.Bass > 0),
            W("bassweg", "Bass weg. Und dann wieder rein", s => s.Bass > 0 && s.An > 2, (a, j, l) => l.OhneBass && j.Bass > 0 && j.An > 1, false, 50),
            W("alles", "Alles an, was da ist", s => s.Voll >= 4 && s.An < s.Voll - 1, (a, j, l) => j.An >= j.Voll),
            W("einer", "Nur eine Spur. Ganz allein", s => s.An > 2, (a, j, l) => l.Halte(j.An == 1, .9)),
            W("melodie", "Nur die Melodie", s => s.Melodie > 0 && s.An > s.Melodie + 1, (a, j, l) => l.Halte(j.Melodie > 0 && j.An == j.Melodie, .9)),
            W("ohneschlag", "Mal ohne Schlagzeug", s => s.Schlagzeug > 0 && s.An > s.Schlagzeug + 1, (a, j, l) => l.Halte(j.An > 0 && j.Schlagzeug == 0, 1)),
            W("dumpf", "So, als wär’s nebenan", s => s.An > 1 && Math.Abs(s.Filter) < .1, (a, j, l) => j.Filter < -.45),
            W("duenn", "Jetzt mal ganz dünn", s => s.An > 1 && Math.Abs(s.Filter) < .1, (a, j, l) => j.Filter > .45),
            W("echo", "Mehr Echo, Echo, Echo", s => s.An > 0 && s.Echo < .1, (a, j, l) => j.Echo > .4),
            W("taste", "Drück eine Sofort-Taste", s => KannTasten(), (a, j, l) => j.Tasten > a.Tasten),
            W("dreimal", "Dreimal auf die Sofort-Tasten", s => KannTasten() && s.Tasten > 0, (a, j, l) => j.Tasten >= a.Tasten + 3),
            W("platte", "Halt mal die Platte an", s => s.An > 1, (a, j, l) => j.Bremst),
            W("haengen", "Lass es mal hängen bleiben", s => s.An > 1, (a, j, l) => j.Hakt),
            W("flotter", "Ein bisschen flotter", s => s.Tempo < 140, (a, j, l) => j.Tempo >= a.Tempo + 4),
            W("ruhiger", "Ein bisschen gemütlicher", s => s.Tempo > 84, (a, j, l) => j.Tempo <= a.Tempo - 4),
            W("mischen", "Misch mal zwei Szenen", s => Szenen() > 1 && s.Reihen == 1 && s.An > 1, (a, j, l) => j.Reihen > 1),
            W("anfang", "Noch mal die erste Szene", s => s.Szene > 0, (a, j, l) => j.Szene == 0),
            W("soweiter", "Genau so. Lass es laufen", s => s.An > 2, (a, j, l) => l.Ruhig >= 16, false, 60),
            W("ganzhoch", "Den Drop bis ganz nach oben", s => s.An > 2 && Kennt("drop"), (a, j, l) => l.Losgelassen && l.DropHoch > .9, false, 60),
        }; }

    // ---------- Wann und welcher ----------
    public Func<string, bool> Kennt = x => false; public Action<string> Merke = x => { }; public Func<string, bool> Sag = x => false; public Action Weg = () => { }, Jubel = () => { };
    public Wunsch Jetzt { get; private set; } PultSicht da, vorher; WunschLauf lauf; double bis = 40, blick; readonly List<string> zuletzt = new List<string>(); readonly Random w = new Random(); public double Bis { get { return bis; } set { bis = value; } } public bool Aus;
    // hindert: Gerade nimmt jemand auf, oder ein Fenster ist offen. Dann wünscht sich keiner was
    public void Takt(double dt, Func<PultSicht> sieh, bool hindert) {
        blick += dt; if (blick < .12) return; double z = blick; blick = 0; var j = sieh(); Lerne(j); vorher = vorher ?? j;
        if (Jetzt != null) {
            var l = lauf; l.Zeit += z; if (j.An == 0) l.Leer = true; if (j.Bass == 0 && j.An > 0) l.OhneBass = true; l.Ruhig = j.Muster == vorher.Muster && j.Spielt && j.Drop == 0 ? l.Ruhig + Math.Max(0, j.Schlag - vorher.Schlag) : 0; if (j.Drop > 0) { l.DropHoch = Math.Max(l.DropHoch, j.Drop); l.Losgelassen = false; } else if (l.DropHoch > 0) l.Losgelassen = true; if (j.Muster == vorher.Muster) l.Halt += z; else l.Halt = 0;
            if (Jetzt.Da(da, j, l)) { var x = Jetzt; Jetzt = null; bis = 75 + w.NextDouble() * 70; Merke(x.Id); Weg(); Jubel(); } else if (l.Zeit > Jetzt.Dauer || Aus || hindert && j.Drop == 0 && Jetzt.Id != "singen") { Jetzt = null; bis = 60 + w.NextDouble() * 60; Weg(); } }
        else { if (j.An > 0 && !hindert) bis -= z; if (bis <= 0 && !Aus && !hindert && j.An > 0 && j.Drop == 0) { var x = Waehle(j); if (x == null || !Sag(x.Text)) bis = 6; else { Jetzt = x; da = j; lauf = new WunschLauf(); zuletzt.Add(x.Id); if (zuletzt.Count > 9) zuletzt.RemoveAt(0); } } }
        vorher = j; }
    public Wunsch Waehle(PultSicht s) { foreach (var x in Alle) if (x.Lehrt && !Kennt(x.Id) && !zuletzt.Contains(x.Id) && x.Geht(s)) return x; var l = Alle.Where(x => !x.Lehrt && !zuletzt.Contains(x.Id) && x.Geht(s)).ToList(); return l.Count == 0 ? null : l[w.Next(l.Count)]; }
    // Auch ohne Wunsch gemerkt: Wer es schon kann, dem muss es keiner mehr zeigen
    double dropHoch; bool warLeer; int vollVor;
    void Lerne(PultSicht j) { var v = vorher ?? j; Action<string> kann = x => { if (!Kennt(x)) Merke(x); }; if (Jetzt != null && Jetzt.Lehrt) return; if (v.Szene >= 0 && j.Szene >= 0 && v.Szene != j.Szene) kann("szene"); if (j.Schlagzeug > 0 && j.An == j.Schlagzeug && vollVor > j.An) kann("schlagzeug"); if (j.Drop > 0) dropHoch = Math.Max(dropHoch, j.Drop); else { if (dropHoch > .3) kann("drop"); dropHoch = 0; } if (j.An == 0 && v.An > 2) warLeer = true; else if (j.An > 2 && warLeer) { warLeer = false; kann("pause"); } if (j.Aufnahmen > 0) kann("singen"); if (j.An != v.An) vollVor = v.An; }
}

partial class Fenster {
    Publikum publikum; Grid pubHalle; Button pubMehr; Wuensche wuensche; readonly PublikumLage pubLage = new PublikumLage(); readonly PultSicht sicht = new PultSicht(); double pubDrop, pubFaellig = -1, pubRest; int pubTasten; readonly double[] pubTasteSeit = new double[Studio.Pult.Tasten];
    // Hängt den Streifen und den Auftritt an die Seite. Gerufen in DjAn
    void PublikumAn() { djPublikum = PublikumStreifen; djAuftritt = ZeigeAuftritt; for (int i = 0; i < pubTasteSeit.Length; i++) pubTasteSeit[i] = 99;
        wuensche = new Wuensche { Kennt = x => Stand.Hole("djkann:" + x) > 0, Merke = x => { if (Stand.Hole("djkann:" + x) == 0) Stand.Setze("djkann:" + x, 1); }, Sag = t => publikum != null && publikum.IsVisible && publikum.Sag(t), Weg = () => { if (publikum != null) publikum.Schweig(); }, Jubel = () => { if (publikum != null) publikum.Jubel(publikum.BlaseWer); Jubelklang(false); }, KannSingen = () => djEigenerKlang != null, KannTasten = () => { for (int i = 0; i < Studio.Pult.Tasten; i++) if (pult.Taste(i) != null) return true; return false; }, Szenen = () => { int n = 0; for (int r = 0; r < Studio.Pult.Reihen; r++) if (pult.HatWas(r)) n++; return n; }, KannBass = () => dj.Bausteine.Any(b => b.M != null && StudioPakete.Sorte(b.M) == "bass"), Aus = Stand.Hole("djwunschlos") > 0 }; }

    // Immer derselbe Streifen, egal wie oft die Seite neu gezeichnet wird: Sonst liefen bei jedem Tipp alle Tiere neu ein
    FrameworkElement PublikumStreifen() {
        if (publikum == null) {
            publikum = new Publikum(false) { Cursor = Cursors.Hand }; publikum.MouseLeftButtonUp += (s, e) => { e.Handled = true; TierTipp(publikum, e.GetPosition(publikum)); }; publikum.MouseRightButtonUp += (s, e) => { e.Handled = true; PublikumMenue(e.GetPosition(pubMehr)); };
            var punkte = new StackPanel { Orientation = Orientation.Horizontal, IsHitTestVisible = false }; for (int i = 0; i < 3; i++) punkte.Children.Add(new System.Windows.Shapes.Ellipse { Width = 4.5, Height = 4.5, Fill = F.Text, Margin = new Thickness(2, 0, 2, 0) });
            pubMehr = Ui.Knopf((object)new Border { Width = 32, Height = 26, CornerRadius = new CornerRadius(13), Background = F.B("#8C0B1420"), Child = new Grid { Children = { punkte } } }, () => PublikumMenue(new Point(0, 44))); punkte.HorizontalAlignment = HorizontalAlignment.Center; punkte.VerticalAlignment = VerticalAlignment.Center; pubMehr.Width = pubMehr.Height = 44; pubMehr.Padding = new Thickness(0); pubMehr.Background = Brushes.Transparent; pubMehr.HorizontalAlignment = HorizontalAlignment.Right; pubMehr.VerticalAlignment = VerticalAlignment.Bottom; pubMehr.ToolTip = Ui.Text("Publikum und Wünsche", 13, F.Dunkel);
            pubHalle = new Grid(); pubHalle.Children.Add(publikum); pubHalle.Children.Add(pubMehr); publikum.SizeChanged += (s, e) => publikum.Clip = new RectangleGeometry(new Rect(0, 0, publikum.ActualWidth, publikum.ActualHeight), 16, 16); }
        var p = pubHalle.Parent as Panel; if (p != null) p.Children.Remove(pubHalle); var r = pubHalle.Parent as Decorator; if (r != null) r.Child = null; var c = pubHalle.Parent as ContentControl; if (c != null) c.Content = null; PublikumGroesse(); return pubHalle; }
    // Auf kleinen Schirmen ist das Brett wichtiger
    static double PublikumHoch(double hoch) { return hoch >= 900 ? 128 : hoch >= 800 ? 110 : hoch >= 700 ? 92 : hoch >= 620 ? 76 : hoch >= 560 ? 62 : 0; }
    void PublikumGroesse() { double h = Stand.Hole("djpubweg") > 0 ? 0 : PublikumHoch(ActualHeight); var v = h > 0 ? Visibility.Visible : Visibility.Collapsed; if (pubHalle.Visibility != v) pubHalle.Visibility = v; if (h > 0 && pubHalle.Height != h) pubHalle.Height = h; }
    void PublikumMenue(Point p) { bool an = !wuensche.Aus; var w = Eintrag.Neu("ph-hand-waving-fill", "Tiere wünschen sich was", () => WuenscheAn(!an)); w.An = an; Kontext.Zeige(pubMehr, p, w, Eintrag.Neu("ph-pause-fill", "Publikum ausblenden", () => { PublikumZeigen(false); Hinweis("ph-pause-fill", "Das Publikum macht Pause. Unter „Auftritt“ holst du es zurück.", F.C("#FFC857"), "Zurückholen", () => PublikumZeigen(true)); })); }
    void WuenscheAn(bool an) { wuensche.Aus = !an; Stand.Setze("djwunschlos", an ? 0 : 1); }
    void PublikumZeigen(bool ja) { Stand.Setze("djpubweg", ja ? 0 : 1); if (pubHalle != null) PublikumGroesse(); }

    // ---------- Je Bild ----------
    void PublikumTakt() {
        if (dj == null || wuensche == null) return; double dt = Math.Min(.1, bildDauer); if (auftritt != null) { AuftrittTakt(dt); return; } if (publikum == null || tab != "DJ-Set") return; PublikumGroesse(); LiesPult(); EinschlagSehen(publikum);
        if (publikum.IsVisible && WindowState != WindowState.Minimized) MalPublikum(publikum, dt); wuensche.Takt(dt, SichtJetzt, pult.NimmtAuf || mikro != null || decke.Visibility == Visibility.Visible || !publikum.IsVisible || pult.Droppt); }
    bool PublikumWach { get { return auftritt != null || publikum != null && tab == "DJ-Set" && publikum.IsVisible && publikum.Bewegt; } }
    // Am schwachen Gerät und wenn nichts spielt, reicht jedes zweite Bild
    void MalPublikum(Publikum p, double dt) { p.L = pubLage; p.Sparsam = Sparen; pubRest += dt; if (pubRest < (Sparen ? .036 : p.Bewegt ? 0 : .045)) return; double z = Math.Min(.1, pubRest); pubRest = 0; p.Schritt(z); p.Male(); }
    // Fällt der Drop, setzt auf dem nächsten Schlag alles wieder ein. Genau da springen alle
    void EinschlagSehen(Publikum p) { double d = pult.DropStand; if (pult.Droppt) { pubDrop = Math.Max(d, .01); pubFaellig = -1; } else if (pubDrop > 0) { pubFaellig = Math.Ceiling(pult.Schlag - .05); if (pubDrop < .12 || !dj.Spielt) pubFaellig = -1; pubDrop = 0; } if (pubFaellig >= 0) { if (pult.Schlag >= pubFaellig - .02) { pubFaellig = -1; p.Einschlag(); } else pubLage.Drop = .9; } }
    // Was klingt: Art, Farbe und Licht je Spur. Nichts davon legt je Bild etwas Neues an
    readonly int[] pubArt = new int[Studio.MaxSpuren], pubReihe = Enumerable.Repeat(-9, Studio.MaxSpuren).ToArray(); int pubFassung = -1;
    static int Klangart(Muster m) { switch (StudioPakete.Sorte(m)) { case "beat": case "perk": case "fill": return 1; case "bass": return 2; case "akkorde": return 3; case "melodie": return 4; } if (m.IstKlang) return 5; if (m.Mit != null && m.Mit.Gruppe == "Trommeln") return 1; return m.Noten.Count > 0 && m.Noten.Average(n => n.M) < 48 ? 2 : 4; }
    void LiesPult() {
        var l = pubLage; l.Spielt = dj.Spielt; l.Schlag = Math.Max(0, pult.Schlag); l.Drop = pult.Droppt ? Math.Max(.02, pult.DropStand) : 0; double bass = 0, beat = 0, mel = 0, bl = 0, tl = 0, ml = 0; int n = 0; bool neu = pubFassung != dj.Version; pubFassung = dj.Version;
        for (int i = 0; i < Studio.MaxSpuren; i++) { int r = i < dj.Spuren.Count ? pult.An(i) : -1; if (neu || pubReihe[i] != r) { pubReihe[i] = r; var b = r >= 0 ? pult.Kachel(i, r) : null; pubArt[i] = b == null || b.M == null || Studio.Schweigt(dj.Spuren, i) ? 0 : Klangart(b.M); if (pubArt[i] > 0) l.Farbe[i] = StudioPakete.Farbe(b.M); }
            int a = pubArt[i]; l.An[i] = a > 0; if (a == 0) { l.Licht[i] = 0; continue; } n++; double h = dj.Licht(i); if (a == 5) h = Math.Max(h, Math.Exp(-4 * (l.Schlag - Math.Floor(l.Schlag)))); /* ein Loop ist ein einziger langer Ton, der zeigt nur den Anfang */ l.Licht[i] = h = Math.Min(1, h); if (a == 1) { beat = 1; tl = Math.Max(tl, h); } else if (a == 2) { bass = 1; bl = Math.Max(bl, h); } else if (a == 3) { mel = Math.Max(mel, .5); ml = Math.Max(ml, h * .7); } else if (a == 4) { mel = 1; ml = Math.Max(ml, h); } else { beat = Math.Max(beat, .7); bass = Math.Max(bass, .4); mel = Math.Max(mel, .4); tl = Math.Max(tl, h * .8); ml = Math.Max(ml, h * .5); bl = Math.Max(bl, h * .5); } }
        l.Spuren = n; l.Bass = bass; l.Beat = beat; l.Melodie = mel; l.BassLicht = bl; l.BeatLicht = tl; l.MelodieLicht = ml; l.Betrieb = 1 - Math.Pow(.72, n); if (n > 5) l.Betrieb = 1; }
    PultSicht SichtJetzt() { var s = new PultSicht { Spielt = dj.Spielt, Tempo = dj.Bpm, Filter = pult.Filter, Echo = pult.Echo, Hall = pult.Hall, Hakt = pult.Stotter > 0 && !pult.Droppt && pubFaellig < 0, Bremst = pult.Bremst > 0, Drop = pult.DropStand, Schlag = pult.Schlag, Szene = pult.AktuelleSzene, Tasten = TastenZaehlen() }; int reihen = 0; for (int i = 0; i < Studio.MaxSpuren; i++) { int r = pubReihe[i]; s.Muster = s.Muster * 31 + r + 2; if (pubArt[i] == 0) continue; s.An++; if (r >= 0) reihen |= 1 << r; if (pubArt[i] == 1) s.Schlagzeug++; else if (pubArt[i] == 2) s.Bass++; else if (pubArt[i] == 4) s.Melodie++; } for (; reihen != 0; reihen &= reihen - 1) s.Reihen++; int voll = 0; foreach (var b in dj.Bausteine) { if (Studio.Pult.Reihe(b) < Studio.Pult.Reihen) voll |= 1 << b.Spur; if (b.M != null && b.M.Eigen && Fein.Aufnahme(b.M)) s.Aufnahmen++; } for (; voll != 0; voll &= voll - 1) s.Voll++; return s; }
    int TastenZaehlen() { for (int i = 0; i < pubTasteSeit.Length; i++) { double t = pult.TasteSeit(i); if (t < pubTasteSeit[i]) pubTasten++; pubTasteSeit[i] = t; } return pubTasten; }

    // ---------- Klänge: alles aus dem, was schon da ist, und nur Geräusche. Töne könnten schief zur Musik liegen ----------
    const int PubKanal = 29; int pubTon = -1; bool PubLaut { get { return Stand.Hole("onno:stumm") == 0 && !Program.Test; } }
    void Jubelklang(bool gross) { if (!PubLaut) return; klang.Band(PubKanal, 126); klang.Regler(PubKanal, 7, gross ? 100 : 62); PubTon(60, gross ? 104 : 74, gross ? 5.2 : 1.1); int n = gross ? 26 : 7; for (int i = 0; i < n; i++) { double t = i * (gross ? .17 : .1) + zufall.NextDouble() * .07; int v = (int)((gross ? 66 : 52) * (gross && i > 16 ? 1 - (i - 16) / 12.0 : 1)) + zufall.Next(12); OnnoGleich(t, () => klang.An(9, 39, v)); } OnnoGleich(gross ? .9 : .35, () => Maeh(zufall.Next(-3, 4))); }
    void PubTon(int ton, int laut, double lang) { if (pubTon >= 0) klang.Aus(PubKanal, pubTon); pubTon = ton; klang.An(PubKanal, ton, laut); OnnoGleich(lang, () => { if (pubTon == ton) { klang.Aus(PubKanal, ton); pubTon = -1; } }); }
    // Ein Tipp auf ein Tier: Es hüpft und sagt, was es zu sagen hat
    void TierTipp(Publikum p, Point q) {
        int i = p.Treffer(q); if (i == -2) { if (p.V.Sprung <= 0) p.V.Sprung = 1; if (PubLaut) Quak("kopf"); return; } if (i < 0) return; var t = p.Stups(i); if (!PubLaut) return;
        switch (t) { case "schaf": Maeh(zufall.Next(-3, 4)); break; case "robbe": Klangfolge(66, 62, "50 56 49 55 48", .09, .03); break; case "krabbe": Klangfolge(115, 80, "84 84 88 84", .05, .04); break; case "moewe": Klangfolge(65, 56, "86 82 86 81", .1, .03); break; case "ente": Klangfolge(68, 66, "57 55 56", .08, .06); break; case "igel": Klangfolge(78, 60, "88 91", .07, .03); break; case "hase": Klangfolge(115, 70, "76 79 83", .05, .03); break; default: Klangfolge(57, 60, "43 42 41 40 38", .12, .004); break; } }
}
}
