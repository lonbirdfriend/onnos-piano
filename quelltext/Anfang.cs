// Die ersten fünf Minuten: eine Frage, der erste Ton, das erste kleine Lied. Mit Keyboard, Maus, Finger oder Computertasten.
// Läuft genau einmal. Wer mittendrin aufhört, macht beim nächsten Start dort weiter. Der Selbsttest dazu steht in AnfangProbe.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Onno steht links auf der Klaviatur. Aus jeder gespielten Taste steigt eine Note auf, und über der nächsten wippt ein Pfeil
class AnfangBuehne : FrameworkElement {
    class Noetchen { public double X, Y, VX, Zeit, Gr, Dreh; public Brush B; } const double Dauer = 2.2;
    public readonly Vogel V = new Vogel(); public double Skala = 1, FussX = 150, Ziel = double.NaN; public bool Drang; double uhr; readonly List<Noetchen> noten = new List<Noetchen>(); readonly Random w = new Random(); public int Noten { get { return noten.Count; } }
    static readonly Geometry pfeil = F.G("M-13 -30 L13 -30 L13 -14 L24 -14 L0 10 L-24 -14 L-13 -14 Z");
    public AnfangBuehne() { V.Weite = 600; V.Spiele("steh"); ClipToBounds = true; }
    bool AufOnno(Point p) { return Math.Abs(p.X - FussX) < 62 * Skala && p.Y > ActualHeight - 215 * Skala; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return AufOnno(p.HitPoint) ? new PointHitTestResult(this, p.HitPoint) : null; }
    public void Ton(double x, Brush b) { if (noten.Count > 40) noten.RemoveAt(0); noten.Add(new Noetchen { X = x, Y = ActualHeight - 6, VX = (w.NextDouble() - .5) * 46, Gr = 30 + w.NextDouble() * 16, Dreh = (w.NextDouble() - .5) * 26, B = b }); }
    public void Takt(double dt) { uhr += dt; V.Schritt(dt); foreach (var n in noten) { n.Zeit += dt; n.X += n.VX * dt; n.Y -= (190 - 60 * n.Zeit) * dt; } noten.RemoveAll(n => n.Zeit > Dauer); InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) {
        double h = ActualHeight; if (h < 20) return; var form = F.Form("ph-music-note-fill");
        foreach (var n in noten) { double k = n.Gr / Math.Max(1, form.Bounds.Height) * Math.Min(1, .4 + n.Zeit * 5), da = Math.Min(1, (Dauer - n.Zeit) / .9); d.PushTransform(new TranslateTransform(n.X, n.Y)); d.PushTransform(new RotateTransform(n.Dreh * Math.Sin(n.Zeit * 3))); d.PushTransform(new ScaleTransform(k, k)); d.PushTransform(new TranslateTransform(-form.Bounds.X - form.Bounds.Width / 2, -form.Bounds.Bottom)); d.DrawGeometry(F.Zart(n.B, da), null, form); for (int i = 0; i < 4; i++) d.Pop(); }
        V.Male(d, h + 2, FussX, Skala);
        if (!double.IsNaN(Ziel)) { double hub = Math.Abs(Math.Sin(uhr * (Drang ? 5.5 : 3.2))) * (Drang ? 16 : 8), k = Drang ? 1.15 : .85; d.PushTransform(new MatrixTransform(k, 0, 0, k, Ziel, h - 14 - hub)); d.DrawGeometry(F.Rechts, null, pfeil); d.Pop(); } }
}

partial class Fenster {
    // ---------- Was gespielt wird: der Anfang von „Bruder Jakob“, vier kleine Stücke aus fünf Nachbartasten ----------
    static readonly int[] anfangLied = { 60, 62, 64, 60, 60, 62, 64, 60, 64, 65, 67, 64, 65, 67 }, anfangEnden = { 4, 8, 11, 14 };
    // Zum Schluss einmal ganz, als Kanon: Ton (vom mittleren C aus) und Länge in Schlägen
    static readonly double[][] anfangGanz = "0 1,2 1,4 1,0 1,0 1,2 1,4 1,0 1,4 1,5 1,7 2,4 1,5 1,7 2,7 .5,9 .5,7 .5,5 .5,4 1,0 1,7 .5,9 .5,7 .5,5 .5,4 1,0 1,0 1,-5 1,0 2,0 1,-5 1,0 2".Split(',').Select(x => x.Split(' ').Select(y => double.Parse(y, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
    const double AnfangSchlag = .44, AnfangStille = 2.5, AnfangLob = 1.6; // Sekunden: ein Schlag im Kanon, Ruhe vor dem Weitergehen am Keyboard, Zeit für das erste Lob

    Grid anfang; AnfangBuehne anfangBuehne; StackPanel anfangMitte, anfangLage; Border anfangBlase; Run anfangDa, anfangNoch; TextBlock anfangText, anfangKlein; Panel anfangKopf; System.Windows.Threading.DispatcherTimer anfangUhr;
    string anfangWo = "", anfangStand = "", anfangVoll = "", anfangSprache; int anfangPos, anfangPatzer; double anfangGezeigt, anfangHalt, anfangRuhig, anfangSeit, anfangKanon = -1, anfangLetzt; bool anfangGespielt, anfangKeyboard, anfangErinnert; Action anfangHaupt;
    readonly Dictionary<int, double> anfangLicht = new Dictionary<int, double>(); int anfangKanonNr; List<double[]> anfangFolge;
    static bool anfangLebt = !Program.Test; // im Selbsttest läuft die Zeit nur auf Zuruf

    // Nur wer das Programm wirklich noch nicht kennt. Ein vorhandener Spielstand zählt immer als bekannt
    static bool AnfangNoetig { get { return Stand.Hole("willkommen") == 0 && Stand.Hole("onno:da") == 0 && !Stand.Alle("song:").Any() && !Stand.Alle("lektion:").Any(); } }
    // Der Einstieg ist freiwillig: Wer neu ist, kann sofort spielen, und Onno bietet die ersten Töne nur an. Später stehen sie hinter dem Fragezeichen
    void NachTitel() { bool neu = AnfangNoetig; Stand.Merke("willkommen", 1); OnnoGleich(.8, neu ? AnfangAnbieten : (Action)OnnoStart); }
    bool bietetAn; void AnfangAnbieten() { if (OnnoArt == 2 || tour != null || anfang != null || tab != "Instrumente") return; bietetAn = true; Stand.Merke("onno:da", 1); OnnoKommt("anfang", "Ja, zeig mal", AnfangVonVorn, () => bietetAn = false); }
    // Wer gleich losgelegt hat, braucht das Angebot nicht mehr, und die Blase läge auf den Noten
    void AngebotWeg() { if (!bietetAn) return; bietetAn = false; if (onno.Spricht || onno.V.Akt == "einflug") OnnoGeh(); }
    void AnfangVonVorn() { if (anfang != null) return; DeckeZu(); Stand.Setze("anfang", 0); Stand.Setze("anfang:pos", 0); AnfangStart(); }
    // Nach dem Umschalten der Sprache kommt das Titelbild nicht noch einmal
    void AnfangOderTitel() { if (Stand.Hole("anfang:sprache") > 0) { Stand.Setze("anfang:sprache", 0); AnfangStart(); } else ZeigeTitel(NachTitel); }

    void AnfangStart() {
        if (tab != "Instrumente") Wechsle("Instrumente"); onno.Still(); onno.V.Versteckt = true; onno.B.InvalidateVisual(); HinweisWeg();
        anfangBuehne = new AnfangBuehne(); KleideAn(anfangBuehne.V); anfangBuehne.MouseLeftButtonDown += (s, e) => { e.Handled = true; AnfangGanz(); anfangBuehne.V.Spiele(new[] { "kicher", "huetchen", "hops" }[zufall.Next(3)]); Quak("bauch"); };
        anfangText = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = F.Dunkel, TextWrapping = TextWrapping.Wrap }; anfangText.Inlines.Add(anfangDa = new Run()); anfangText.Inlines.Add(anfangNoch = new Run { Foreground = Brushes.Transparent }); anfangKlein = new TextBlock { Foreground = F.B("#5A6B7B"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
        anfangBlase = new Border { Child = Ui.Spalte(anfangText, anfangKlein), Background = F.Text, CornerRadius = new CornerRadius(22), HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand }; anfangBlase.MouseLeftButtonUp += (s, e) => { e.Handled = true; AnfangGanz(); };
        anfangMitte = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; anfangLage = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom }; anfangKopf = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 24, 0) };
        var seite = new Grid { ClipToBounds = true }; foreach (UIElement x in new UIElement[] { anfangBuehne, anfangMitte, anfangLage, anfangKopf }) seite.Children.Add(x); seite.SizeChanged += (s, e) => AnfangLegen(); anfang = seite; Zeige(seite); fuss.Visibility = Visibility.Collapsed; ((UIElement)kopfLinks.Parent).Visibility = Visibility.Collapsed;
        anfangStand = ""; anfangKeyboard = midi.Namen.Count > 0; anfangGespielt = false; anfangKanon = -1; int n = Stand.Hole("anfang"); anfangPos = n == 2 ? anfangEnden.Where(x => x <= Stand.Hole("anfang:pos")).DefaultIfEmpty(0).Last() : 0; if (anfangPos >= anfangLied.Length) n = 3; AnfangGeh(n <= 0 ? "frage" : n == 1 ? "ton" : n == 2 ? "melodie" : "fertig", n > 0);
        if (!anfangLebt) return; anfang.Opacity = 0; Ui.Blende(anfang, 1, 260); anfangLetzt = Jetzt; anfangUhr = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(33) }; anfangUhr.Tick += (s, e) => { double j = Jetzt, dt = Math.Min(.12, j - anfangLetzt); anfangLetzt = j; AnfangTakt(dt); }; anfangUhr.Start(); }
    // Räumt nur auf. Wohin es geht, entscheidet AnfangLos. Zeige ruft es auch, falls eine andere Seite dazwischenkommt
    void AnfangWeg() {
        if (anfang == null) return; anfang = null; anfangWo = ""; anfangHaupt = null; if (anfangUhr != null) { anfangUhr.Stop(); anfangUhr = null; } anfangKanon = -1; anfangLicht.Clear(); tasten.Ziele.Clear(); tasten.InvalidateVisual();
        ((UIElement)kopfLinks.Parent).Visibility = Visibility.Visible; KopfPassen(); Stand.Merke("willkommen", 1); Stand.Merke("onno:da", 1); Stand.Merke("anfang", 4); Stand.Merke("tour:anfang", 1); onnoLetzt = ruheSeit = Jetzt; }

    // ---------- Die vier Schritte ----------
    void AnfangGeh(string wo, bool wieder = false) {
        anfangWo = wo; anfangSeit = anfangRuhig = 0; anfangPatzer = 0; anfangErinnert = false; anfangHaupt = null; bool da = midi.Namen.Count > 0; var v = anfangBuehne.V;
        if (wo == "frage") { var s = Spruch.Alle.ContainsKey("erstes1") ? Spruch.Alle["erstes1"][0] : new Spruch { Text = "Moin!" }; AnfangSag(Spr.Roh(Fuelle(s.Text)), Spr.Roh(s.Klein)); v.Spiele("wink"); }
        else if (wo == "ton") { Stand.Merke("anfang", 1); anfangGespielt = false; if (wieder) AnfangSag("Da bist du ja wieder. Drück eine Taste, dann geht es weiter.", AnfangWomit()); else AnfangTonText(); v.Spiele("zeig"); }
        else if (wo == "melodie") { Stand.Merke("anfang", 2); if (wieder) AnfangSag("Da bist du ja wieder. Wir waren mitten im Lied, die blaue Taste ist dran."); else AnfangSag("Jetzt ein Lied. Drück immer die blaue Taste.", "Du kennst es bestimmt."); v.Spiele("zeig"); }
        else { bool ganz = anfangPos >= anfangLied.Length && !wieder; Stand.Merke("anfang", 3); if (ganz) AnfangSag("Das war „Bruder Jakob“. Und jetzt mit mir zusammen.", "Ein Kanon: Ich fange zwei Takte später an."); else AnfangSag(wieder ? "Da bist du ja wieder. Womit machen wir weiter?" : "Auch gut. Womit fangen wir an?"); v.Spiele(ganz ? "tanz" : "wink"); if (ganz) { v.Streue(2, 14); anfangKanon = -1.4; anfangKanonNr = 0; anfangFolge = AnfangFolge(); } }
        AnfangLegen(); }
    void AnfangTonText() { if (midi.Namen.Count > 0) AnfangSag("Dein Keyboard ist da. Drück eine Taste, egal welche."); else AnfangSag("Das hier sind deine Tasten. Drück eine, egal welche.", AnfangWomit()); }
    string AnfangWomit() { if (midi.Namen.Count > 0) return ""; bool finger = Tablet.TabletDevices.Cast<TabletDevice>().Any(x => x.Type == TabletDeviceType.Touch); return Spr.F(finger ? "Mit dem Finger, der Maus oder mit {0} auf der Computertastatur." : "Mit der Maus oder mit {0} auf der Computertastatur.", string.Join(", ", new[] { 0, 2, 4, 5, 7 }.Select(i => PC[i].ToString()).ToArray())); }
    void AnfangSag(string t, string klein = "") { anfangVoll = Spr.T(t); anfangKlein.Text = Spr.T(klein); anfangKlein.Visibility = klein == "" ? Visibility.Collapsed : Visibility.Visible; anfangGezeigt = anfangHalt = 0; anfangDa.Text = ""; anfangNoch.Text = anfangVoll; if (!anfangLebt) AnfangGanz(); }
    void AnfangGanz() { anfangGezeigt = anfangVoll.Length; anfangDa.Text = anfangVoll; anfangNoch.Text = ""; }

    // Womit es danach losgeht. Fehlt die Datei, sind es alle Lieder
    int AnfangKoennen { get { return Stand.Hole("anfang:koennen"); } }
    string AnfangDatei { get { if (AnfangKoennen < 2) return null; var n = midi.Namen.Count == 0 ? "Old MacDonald.mid" /* liegt ganz auf den Computertasten */ : AnfangKoennen == 2 ? "Freude, schöner Götterfunken.mid" : "Petzold - Menuett G-Dur (BWV Anh. 114).mid"; return Directory.Exists("Lieder") ? Directory.GetFiles("Lieder", n, SearchOption.AllDirectories).FirstOrDefault() : null; } }
    string AnfangTitel { get { if (AnfangKoennen < 2) { var l = NaechsteLektion(); return l == null ? "" : Spr.T(l.Titel); } var f = AnfangDatei; return f == null ? Spr.T("Songs") : Liedname(Path.GetFileName(f)).Replace(" - ", " – "); } }
    void AnfangLos(string ziel) {
        int k = AnfangKoennen; var f = AnfangDatei; AnfangWeg(); if (ziel == "los") ziel = k < 2 ? "lektion" : f == null ? "songs" : "lied"; Lek l; if (ziel == "lektion" && (l = NaechsteLektion()) != null) { Wechsle("Lernen"); Beginne(l); }
        else if (ziel == "lied") { Wechsle("Songs"); modus = "ueben"; hand = k == 2 ? "r" : "b"; Oeffne(f); } else if (ziel == "lektion" || ziel == "songs") Wechsle("Songs");
        else { Wechsle("Instrumente"); if (ziel == "tour") { var t = TourProgramm(); t.Schritte.RemoveAt(0); /* die erste Taste kennt sie schon */ TourStart(t); } else if (!Program.Test) OnnoGleich(1.2, () => { if (tab == "Instrumente" && decke.Visibility != Visibility.Visible) OnnoKommt("erstes2", null, null, () => OnnoSpruch("erstes3")); }); } }
    // Überspringen heißt nie hinauswerfen: erst zum nächsten Schritt, am Ende ins Programm
    void AnfangWeiter() { if (anfangWo == "frage") { Stand.Setze("anfang:koennen", 0); AnfangGeh("ton"); } else if (anfangWo == "fertig") AnfangLos("umsehen"); else AnfangGeh("fertig"); }

    // ---------- Töne und Tasten ----------
    void AnfangTon(int m) {
        ruheSeit = Jetzt; anfangRuhig = 0; var r = F.Taste(m, ActualWidth, 100); bool blau = tasten.Ziele.ContainsKey(m); anfangBuehne.Ton(r.X + r.Width / 2, blau ? F.Rechts : F.Pinsel(tasten.Farbe)); if (anfangKanon != -1) { anfangKanon = -1; anfangLicht.Clear(); } tasten.InvalidateVisual();
        if (anfangWo == "melodie") { AnfangMelodie(m); return; } anfangBuehne.V.Ton(false); if (anfangWo != "ton" || anfangGespielt) return;
        anfangGespielt = true; anfangSeit = 0; anfangBuehne.V.Spiele("hops"); anfangBuehne.V.Streue(2, 6); if (midi.Namen.Count > 0) AnfangSag("Das warst du! Spiel ruhig weiter. Hörst du auf, geht es los.", Spr.F("Als Nächstes: {0}", AnfangTitel)); else AnfangSag("Das warst du! Klingt doch."); AnfangLegen(); }
    // Jede Oktave zählt: Kleine Keyboards haben das mittlere C oft woanders
    void AnfangMelodie(int m) {
        if (anfangPos >= anfangLied.Length) return; int soll = anfangLied[anfangPos] % 12, ist = m % 12; anfangErinnert = false;
        if (ist != soll) { if (anfangPos > 0 && ist == anfangLied[anfangPos - 1] % 12) return; /* nachgetippt */ Rot(m); anfangBuehne.V.Ton(true); if (++anfangPatzer == 1 || anfangPatzer == 4) AnfangSag(anfangPatzer == 1 ? "Knapp. Die blaue Taste ist dran." : "Die blaue hier unten. Keine Eile, sie läuft nicht weg."); return; }
        anfangBuehne.V.Ton(false); anfangPatzer = 0; anfangPos++; int teil = Array.IndexOf(anfangEnden, anfangPos); if (teil >= 0) { Stand.Merke("anfang:pos", anfangPos); if (teil < 3) AnfangSag(new[] { "Gut. Und noch mal das Gleiche.", "Jetzt geht es ein Stück nach oben.", "Und noch mal. Gleich hast du es." }[teil]); else { anfangSeit = 0; anfangBuehne.V.Spiele("hops"); AnfangSag("Geschafft!"); } } AnfangLegen(); }
    bool AnfangTaste(Key k, bool gehalten) {
        if (anfang == null || Keyboard.Modifiers != ModifierKeys.None) return false; if (k == Key.Escape) { if (!gehalten) AnfangWeiter(); return true; } if (k != Key.Space && k != Key.Enter) return false; if (gehalten) return true; var wahl = Keyboard.FocusedElement as Button; if (wahl != null && anfang.IsAncestorOf(wahl)) return false; // mit Tab ausgesucht
        if (anfangGezeigt < anfangVoll.Length) AnfangGanz(); else if (anfangHaupt != null) anfangHaupt(); return true; }

    // ---------- Jeder Takt ----------
    void AnfangTakt(double dt) {
        if (anfang == null) return; onnoLetzt = Jetzt; anfangSeit += dt; bool still = tasten.Unten.Count == 0; anfangRuhig = still ? anfangRuhig + dt : 0; AnfangTippe(dt); anfangBuehne.Takt(dt); AnfangGeraete(); AnfangKanonTakt(dt); if (anfang == null) return;
        if (anfangWo == "ton" && anfangGespielt) { if (midi.Namen.Count > 0) { if (anfangRuhig > AnfangStille && anfangSeit > AnfangStille) { AnfangLos("los"); return; } } else if (anfangSeit > AnfangLob) { AnfangGeh("melodie"); return; } }
        if (anfangWo == "melodie") { if (anfangPos >= anfangLied.Length) { if (anfangSeit > .9 && still) AnfangGeh("fertig"); } else if (!anfangErinnert && anfangRuhig > 7) { anfangErinnert = true; anfangBuehne.V.Spiele("zeig"); AnfangSag("Die blaue hier unten. Keine Eile, sie läuft nicht weg."); } }
        AnfangLeuchten(); }
    void AnfangTippe(double dt) {
        if (anfangGezeigt >= anfangVoll.Length) { anfangBuehne.V.Redet = false; return; } if (anfangHalt > 0) anfangHalt -= dt; else { int alt = (int)anfangGezeigt; anfangGezeigt = Math.Min(anfangVoll.Length, anfangGezeigt + dt * 46); for (int i = alt; i < (int)anfangGezeigt; i++) { char c = anfangVoll[i]; if (anfangRuhig > .4 && "aeiouäöüyAEIOUÄÖÜ".IndexOf(c) >= 0) Stimme(c, anfangBuehne.V); if (".!?:".IndexOf(c) >= 0 && i + 1 < anfangVoll.Length) { anfangHalt = .2; anfangGezeigt = i + 1; break; } } anfangDa.Text = anfangVoll.Substring(0, (int)anfangGezeigt); anfangNoch.Text = anfangVoll.Substring((int)anfangGezeigt); }
        anfangBuehne.V.Redet = anfangGezeigt < anfangVoll.Length && anfangHalt <= 0; }
    // Die nächste Taste leuchtet dort, wo der Bildschirm gerade steht, auch wenn das Keyboard auf einer anderen Oktave ist
    void AnfangLeuchten() {
        int ziel = anfangWo == "melodie" && anfangPos < anfangLied.Length ? anfangLied[anfangPos] + Ton.Von - Ton.Min : -1; anfangBuehne.Drang = anfangRuhig > 4; var r = ziel < 0 ? Rect.Empty : F.Taste(ziel, ActualWidth, 100); anfangBuehne.Ziel = ziel < 0 || anfang.ActualWidth < 1 ? double.NaN : (r.X + r.Width / 2) * anfang.ActualWidth / Math.Max(1, ActualWidth);
        var soll = new Dictionary<int, Brush>(); if (ziel >= 0) soll[ziel] = F.Rechts; foreach (var x in anfangLicht) soll[x.Key] = F.Sonne; if (soll.Count == tasten.Ziele.Count && soll.All(x => { Brush b; return tasten.Ziele.TryGetValue(x.Key, out b) && b == x.Value; })) return;
        tasten.Ziele.Clear(); foreach (var x in soll) tasten.Ziele[x.Key] = x.Value; tasten.InvalidateVisual(); }

    // Erste Stimme Klavier, zwei Takte später Onno auf dem Akkordeon, dazu ein Bass. Je Ton: Zeit, Klang, Tonhöhe, Stärke, Länge
    static List<double[]> AnfangFolge() {
        var l = new List<double[]>(); double ende = 0; for (int s = 0; s < 2; s++) { double t = s * 8 * AnfangSchlag; foreach (var n in anfangGanz) { l.Add(new[] { t, s == 0 ? 0 : 21, 60 + n[0], s == 0 ? 84 : 58, n[1] * AnfangSchlag * .92 }); t += n[1] * AnfangSchlag; } ende = t; }
        for (double t = 0; t < ende - .1; t += 2 * AnfangSchlag) l.Add(new[] { t, 32, (int)Math.Round(t / AnfangSchlag) % 4 == 0 ? 36 : 43, 66, 1.7 * AnfangSchlag }); return l.OrderBy(x => x[0]).ToList(); }
    void AnfangKanonTakt(double dt) {
        if (anfangKanon == -1 || anfangFolge == null) return; double vor = anfangKanon; anfangKanon += dt; if (vor < -1 && anfangKanon >= -1) anfangKanon = -.99; // -1 heißt: aus
        foreach (var k in anfangLicht.Where(x => x.Value < anfangKanon).Select(x => x.Key).ToList()) anfangLicht.Remove(k);
        while (anfangKanonNr < anfangFolge.Count && anfangFolge[anfangKanonNr][0] <= anfangKanon) { var n = anfangFolge[anfangKanonNr++]; Klinge((int)n[1], (int)n[2], (int)n[3], n[4], 0); if (n[1] == 32) continue; int m = (int)n[2] + Ton.Von - Ton.Min; anfangLicht[m] = n[0] + n[4]; var r = F.Taste(m, ActualWidth, 100); anfangBuehne.Ton(r.X + r.Width / 2, n[1] == 0 ? F.Rechts : F.Sonne); if (anfangBuehne.V.Akt == "steh") anfangBuehne.V.Spiele("tanz"); }
        if (anfangKanonNr >= anfangFolge.Count && anfangLicht.Count == 0) anfangKanon = -1; }

    // Kommt oder geht ein Keyboard, geht es an derselben Stelle weiter
    // Bei mehreren Geräten das, das die Erkennung für das Keyboard hält
    string AnfangName { get { return midi.Namen.Contains(Geraet.Roh) ? Geraet.Name : midi.Namen[0]; } }
    void AnfangGeraete() {
        bool da = midi.Namen.Count > 0; string lage = da ? "da:" + AnfangName : midi.Belegt ? "belegt" : "ohne"; if (!klang.HatAusgang) lage += "|stumm"; if (lage == anfangStand) return; anfangStand = lage;
        if (da != anfangKeyboard) { anfangKeyboard = da; if (anfangWo == "ton" && !anfangGespielt) AnfangTonText(); else if (anfangWo == "melodie" && anfangPos < anfangLied.Length) AnfangSag(da ? "Da ist dein Keyboard. Spiel einfach darauf weiter." : "Das Keyboard ist weg. Macht nichts, hier geht es auch so weiter."); else if (anfangWo == "ton" && da) AnfangSag("Da ist dein Keyboard. Spiel einfach darauf weiter.", Spr.F("Als Nächstes: {0}", AnfangTitel)); if (da) anfangBuehne.V.Spiele("hops"); }
        AnfangLegen(); }
    void AnfangLauter() { if (laut.Value < .85) laut.Value = .85; klang.PruefeAusgang(true); AnfangSag("Dreh den Ton am Computer lauter und schau, ob Lautsprecher oder Kopfhörer stecken.", "Hier im Programm ist es jetzt laut genug."); }

    // Gewählt wird die Sprache mit einem Klick. Weil manches schon gezeichnet ist, macht das Programm sich dafür kurz zu und gleich wieder auf
    void AnfangSprache(string code) {
        if (code == Spr.Code || anfangSprache == code) return; anfangSprache = code; Stand.Setze("anfang:sprache", 1); var t = Ui.Fett(Spr.Roh(code == "en" ? "One moment, please." : "Einen Moment, bitte."), 30); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
        if (Program.Test || Erststart.An) return; Spr.Merke(code); anfangUhr.Stop(); StimmeAus(); anfang.Children.Clear(); anfang.Children.Add(t); Stand.Sichern(); neuStart = true; OnnoGleich(.25, () => Netz_.Neustart(this)); }

    // ---------- Aussehen ----------
    void AnfangLegen() {
        if (anfang == null) return; double b = anfang.ActualWidth, h = anfang.ActualHeight; if (b < 50 || h < 50) return; bool eng = h < 460 || b < 1000; double platz = eng ? 206 : 330, frei = Math.Min(860, b - platz - (eng ? 26 : 60)); anfangBuehne.Skala = eng ? .78 : Math.Min(1.25, h / 460); anfangBuehne.FussX = eng ? 104 : 170;
        anfangMitte.HorizontalAlignment = HorizontalAlignment.Left; anfangMitte.Width = frei; anfangMitte.Margin = new Thickness(platz, 58, 0, anfangWo == "melodie" && !klang.HatAusgang ? 100 : eng ? 44 : 70); anfangText.FontSize = eng ? 21 : 26; anfangText.LineHeight = eng ? 27 : 34; anfangKlein.FontSize = eng ? 15.5 : 17; anfangBlase.Padding = eng ? new Thickness(18, 11, 18, 12) : new Thickness(24, 16, 24, 18); anfangBlase.MaxWidth = Math.Min(frei, eng ? 640 : 720);
        anfangMitte.Children.Clear(); var alt = anfangBlase.Parent as Panel; if (alt != null) alt.Children.Clear(); var huelle = new Grid { HorizontalAlignment = HorizontalAlignment.Left }; huelle.Children.Add(new System.Windows.Shapes.Path { Data = F.G("M16 0 L0 13 L16 22 Z"), Fill = F.Text, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-15, 0, 0, 20) }); huelle.Children.Add(anfangBlase); anfangMitte.Children.Add(huelle);
        var unten = anfangWo == "frage" ? AnfangFrage(frei, eng) : anfangWo == "melodie" ? AnfangNoten(frei, eng) : anfangWo == "fertig" ? AnfangWahl(frei, eng) : null; anfangHaupt = anfangWo == "fertig" || anfangWo == "ton" && anfangGespielt && midi.Namen.Count > 0 ? () => AnfangLos("los") : (Action)null; if (anfangWo == "ton" && anfangHaupt != null) { var los = Ui.Knopf("Los geht’s", () => AnfangLos("los"), true); los.HorizontalAlignment = HorizontalAlignment.Left; los.FontSize = 17; los.Padding = new Thickness(26, 12, 26, 12); unten = los; }
        if (unten != null) { unten.Margin = new Thickness(0, eng ? 14 : 26, 0, 0); anfangMitte.Children.Add(unten); }
        // Oben rechts: beide Sprachen und der Weg weiter
        anfangKopf.Children.Clear(); if (anfangWo != "fertig") { var weg = Ui.Knopf("Überspringen", AnfangWeiter); weg.Background = Brushes.Transparent; weg.Foreground = F.Text2; anfangKopf.Children.Add(Ui.Rand(weg, 0, 0, 14, 0)); } anfangKopf.Children.Add(Ui.Wahl(new[] { new[] { "de", Spr.Roh("Deutsch") }, new[] { "en", Spr.Roh("English") } }, () => anfangSprache ?? Spr.Code, AnfangSprache));
        AnfangLageZeigen(platz, eng); }
    // Eine leise Zeile über den Tasten: was angeschlossen ist und ob man etwas hört
    void AnfangLageZeigen(double platz, bool eng) {
        anfangLage.Children.Clear(); bool da = midi.Namen.Count > 0, stumm = !klang.HatAusgang, lied = anfangWo == "melodie"; anfangLage.Margin = new Thickness(platz, 0, 0, lied && stumm ? 72 : eng ? 12 : 26); /* der Pfeil über der nächsten Taste braucht Platz */ Action<string, string, Brush> dazu = (z, t, f) => { var x = Ui.Text(t, eng ? 14 : 15.5, F.Text2); x.TextWrapping = TextWrapping.NoWrap; anfangLage.Children.Add(Ui.Rand(Ui.Reihe(Ui.Zeichen(z, 18, f), Ui.Rand(x, 9, 0, 0, 0)), 0, 0, 22, 0)); };
        if (stumm) { dazu("ph-speaker-slash-fill", "Kein Lautsprecher da. Die Tasten leuchten auch so.", F.Sonne); if (!da || lied) return; }
        if (da && !lied) dazu("ph-plugs-connected-fill", Spr.Roh(Spr.F("{0} ist verbunden.", Kurz(AnfangName))), F.Gut); else if (!da && midi.Belegt && !lied) dazu("ph-plugs-fill", "Ein anderes Programm benutzt dein Keyboard. Schließ es, dann geht es hier weiter.", F.Sonne); 
#if NETZ
        // Der Browser rückt Keyboards erst heraus, wenn man ihn fragt
        else if (!lied) { var v = Ui.Knopf("ph-plugs-fill", "Keyboard verbinden", Netz.TastenFragen); v.Background = F.Flaeche; v.FontSize = eng ? 14 : 15; v.Padding = new Thickness(12, 7, 14, 7); v.Margin = new Thickness(0, 0, 14, 0); v.VerticalAlignment = VerticalAlignment.Center; anfangLage.Children.Add(v); }
#else
        else if (!lied) dazu("ph-plugs-fill", "Jedes Keyboard mit USB passt. Einfach anstecken, dann geht es darauf weiter.", F.Text2);
#endif
        if (!stumm && (anfangGespielt || lied)) { var k = Ui.Knopf("ph-speaker-high-fill", "Nichts zu hören?", AnfangLauter); k.Background = Brushes.Transparent; k.Foreground = F.Text2; k.FontSize = eng ? 14 : 15; k.Padding = new Thickness(0, 4, 8, 4); k.VerticalAlignment = VerticalAlignment.Center; anfangLage.Children.Add(k); } }

    FrameworkElement AnfangFrage(double frei, bool eng) {
        var s = Ui.Spalte(Ui.Rand(Ui.Fett("Wie gut kannst du schon spielen?", eng ? 21 : 26), 2, 0, 0, eng ? 10 : 16)); var reihe = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(reihe); double breit = (frei - 24) / 3; Action<int, string, Color, string, string> dazu = (n, z, c, t, u) => reihe.Children.Add(AnfangKarte(z, c, t, u, breit, eng, false, () => { Stand.Setze("anfang:koennen", n); AnfangGeh("ton"); }));
        dazu(1, "ph-music-note-fill", F.C("#5CC8D7"), "Noch nie", "Dann fangen wir ganz vorn an."); dazu(2, "ph-music-notes-fill", F.C("#FFC857"), "Ein bisschen", "Dann ein Lied, das du kennst."); dazu(3, "ph-piano-keys-fill", F.C("#FF7A59"), "Ganz gut", "Dann gleich mit beiden Händen."); return s; }
    static Button AnfangKarte(string symbol, Color c, string titel, string info, double breit, bool eng, bool haupt, Action a) {
        var t = Ui.Spalte(Ui.Fett(titel, eng ? 17 : 20, haupt ? F.Dunkel : F.Text), Ui.Text(info, eng ? 13.5 : 15, haupt ? F.Dunkel : F.Text2)); double k = eng ? 40 : 54; t.Width = Math.Max(60, breit - k - (eng ? 40 : 56)); var bild = new Border { Width = k, Height = k, CornerRadius = new CornerRadius(k * .3), Background = haupt ? F.B("#260B1420") : F.Pinsel(c), Child = Ui.Zeichen(symbol, k * .54, F.Dunkel) };
        var b = Ui.Knopf(Ui.Reihe(bild, Ui.Rand(t, eng ? 12 : 16, 0, 0, 0)), a, haupt); b.Width = breit; b.MinHeight = eng ? 78 : 104; b.Padding = new Thickness(eng ? 13 : 19, 10, eng ? 13 : 19, 10); b.Tag = new CornerRadius(20); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 12, 0); if (!haupt) b.Background = F.Hoch; return b; }
    // Das Lied als Perlenkette. Darunter die passende Computertaste, solange kein Keyboard da ist
    FrameworkElement AnfangNoten(double frei, bool eng) {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; double luecke = eng ? 12 : 20, d = Math.Min(eng ? 42 : 52, (frei - 3 * luecke) / anfangLied.Length - 4); bool ohne = midi.Namen.Count == 0;
        for (int i = 0; i < anfangLied.Length; i++) { bool da = i < anfangPos, dran = i == anfangPos; var s = new StackPanel { Margin = new Thickness(2, 0, anfangEnden.Contains(i + 1) ? 2 + luecke : 2, 0) }; s.Children.Add(new Border { Width = d, Height = d, CornerRadius = new CornerRadius(d / 2), Background = da ? F.Gut : dran ? F.Rechts : F.Hoch, Child = new TextBlock { Text = Ton.Name(anfangLied[i]), FontSize = d * .42, FontWeight = FontWeights.Bold, Foreground = da || dran ? F.Dunkel : F.Text2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
            if (ohne) s.Children.Add(new Border { Width = d * .56, Height = d * .56, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1.5), BorderBrush = dran ? F.Rechts : F.B("#2C4358"), Margin = new Thickness(0, 7, 0, 0), Child = new TextBlock { Text = PC[anfangLied[i] - 60].ToString(), FontSize = d * .3, Foreground = dran ? F.Text : F.Text2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); p.Children.Add(s); }
        return p; }
    // Wer es installiert hat, hat meistens schon eins
#if NETZ
    static bool AnfangSymbolDa() { return true; } // im Browser gibt es keinen Schreibtisch
#else
    static bool AnfangSymbolDa() { try { return new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }.Select(Environment.GetFolderPath).Any(o => new[] { "Onnos Klavier", Person.Programm.Replace('’', '\'') }.Any(n => File.Exists(Path.Combine(o, n + ".lnk")))); } catch (ArgumentException) { return true; } }
#endif
    FrameworkElement AnfangWahl(double frei, bool eng) {
        var los = AnfangKarte(AnfangKoennen < 2 ? "ph-graduation-cap-fill" : "ph-music-notes-fill", F.C("#FF7A59"), AnfangKoennen < 2 ? "Deine erste Lektion" : "Dein nächstes Lied", Spr.Roh(AnfangTitel), Math.Min(frei, eng ? 330 : 420), eng, true, () => AnfangLos("los")); los.HorizontalAlignment = HorizontalAlignment.Left;
        var mehr = new WrapPanel { Margin = new Thickness(0, eng ? 12 : 18, 0, 0) }; Action<string, string, string> dazu = (z, t, ziel) => { var k = Ui.Knopf(z, t, () => AnfangLos(ziel)); k.Margin = new Thickness(0, 0, 10, 6); mehr.Children.Add(k); }; dazu("ph-music-notes-fill", "Ein Lied aussuchen", "songs"); dazu("ph-hand-waving-fill", "Führ mich herum", "tour"); dazu("ph-piano-keys-fill", "Selbst umsehen", "umsehen"); if (Program.Test || !Erststart.An && !Klavier.Fest.Store && !AnfangSymbolDa()) { Button k = null; k = Ui.Knopf("ph-desktop-bold", "Symbol auf den Desktop legen", () => { DesktopSymbol(); k.Visibility = Visibility.Collapsed; }); k.Background = Brushes.Transparent; k.Foreground = F.Text2; k.Margin = new Thickness(0, 0, 0, 6); mehr.Children.Add(k); } return Ui.Spalte(los, mehr); }
}
}
