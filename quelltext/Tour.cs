// Rundgänge: Onno zeigt auf eine Stelle, der Rest wird sanft dunkler, und erst wenn man es selbst gemacht hat, geht es weiter.
// Hier steht nur, wie ein Rundgang läuft und aussieht. Was er zeigt und wo die Stellen sind, steht in TourSchritte.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Klavier {
class Sprung { public string Zeichen, Text; public Action Tu; }
class TourSchritt {
    public string Text = "", Haltung = "zeig"; public Func<string> Wort; // Wort: Text, der sich erst zeigt, wenn der Schritt dran ist
    public string[] Ziele = new string[0]; // Namen aus der Tabelle TourOrt; das erste ist die Hauptsache
    public Func<bool> Fertig; // null: nur etwas zum Lesen, weiter geht es per Klick
    public Func<bool> Egal; // stimmt das, fällt der Schritt weg
    public string Seite; // auf dieser Seite spielt der Schritt
    public string ImFenster; // Text, solange ein Fenster im Fenster offen ist. Ohne ihn macht Onno so lange Platz
    public bool NurImFenster; public int Zurueck; // schließt sie das Fenster vorzeitig, geht es so viele Schritte zurück
    public Action Davor, Bereite, Tu; // Davor: Stand merken. Bereite: Ziel herbeischaffen, falls es fehlt. Tu: Onno macht es selbst
    public string Knopf; public string Nein = "Später"; public Action Danach; // Knopf: Aufschrift neben „Später“; Danach: nach dem Klick darauf
    public Sprung[] Wahl; // statt „Weiter“ und „Später“ stehen diese Knöpfe da, jeder führt gleich dorthin. Wer daneben klickt, macht einfach weiter
    public bool Ziehen, Hell; public double Lob = .75; // Ziehen: ein Pfeil zeigt vom ersten zum zweiten Ziel. Hell: nichts abdunkeln
}
class Tour { public string Name; public List<TourSchritt> Schritte = new List<TourSchritt>(); public Action Anfang; public Action<bool> Ende; /* wahr: ganz durch */ public bool Frage; }

// Dunkler Schleier mit Löchern
class TourSchleier : FrameworkElement {
    public List<Rect> Loecher = new List<Rect>(); public bool Ring; public Color Farbe = F.C("#FFC857"); public bool Aus; public TourSchleier() { IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext d) {
        if (Ring) { var stift = new Pen(F.Pinsel(Farbe), 3.5); foreach (var r in Loecher) d.DrawRoundedRectangle(null, stift, r, 14, 14); return; }
        if (Aus) return; var g = new GeometryGroup { FillRule = FillRule.EvenOdd }; g.Children.Add(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight))); Geometry l = null; foreach (var r in Loecher) { var e = new RectangleGeometry(r, 14, 14); l = l == null ? (Geometry)e : new CombinedGeometry(GeometryCombineMode.Union, l, e); } if (l != null) g.Children.Add(l); g.Freeze(); d.DrawGeometry(F.B("#8F060C14"), null, g); } }

// Onno, klein, neben seiner Sprechblase
class TourOnno : FrameworkElement { public readonly Vogel V = new Vogel(); public const double Skala = .46; public TourOnno() { Width = 104; Height = 128; V.Spiele("steh"); Cursor = Cursors.Hand; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnRender(DrawingContext d) { V.Male(d, Height - 3, 46, Skala); } }

class TourBild : Grid {
    public readonly TourSchleier Schleier = new TourSchleier(), Ring = new TourSchleier { Ring = true }; public readonly TourOnno Vogel = new TourOnno(); public readonly StackPanel Gruppe = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    public readonly Border Blase; readonly Run da = new Run(), noch = new Run { Foreground = Brushes.Transparent }; readonly TextBlock text = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = F.Dunkel, TextWrapping = TextWrapping.Wrap }; public readonly WrapPanel Knoepfe = new WrapPanel { VerticalAlignment = VerticalAlignment.Center }; readonly StackPanel punkte = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    public readonly System.Windows.Shapes.Path Pfeil = new System.Windows.Shapes.Path { Data = F.G("M0 0 L0 25 L6 19.5 L10 29 L14.5 27 L10.5 18 L18.5 17.5 Z"), Fill = F.Text, Stroke = F.Dunkel, StrokeThickness = 1.6, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
    public static bool Lebt = !Program.Test; // im Selbsttest steht das Bild still
    readonly StackPanel spalte; readonly DockPanel unten = new DockPanel { Margin = new Thickness(0, 12, 0, 0), MinHeight = 38 }; public Action Klick; string voll = ""; double gezeigt, halt; public double Sperre; public bool Ganz { get { return gezeigt >= voll.Length; } } public string Text { get { return voll; } } public Action<char> Silbe; readonly TranslateTransform weg = new TranslateTransform();
    public TourBild() {
        ClipToBounds = true; // Schneeflocken und Sterne bleiben im Fenster
        text.Inlines.Add(da); text.Inlines.Add(noch); DockPanel.SetDock(punkte, Dock.Right); punkte.Margin = new Thickness(6, 0, 0, 0); unten.Children.Add(punkte); unten.Children.Add(Knoepfe); spalte = Ui.Spalte(text, unten); Blase = new Border { Child = spalte, Background = F.Text, CornerRadius = new CornerRadius(20), Padding = new Thickness(20, 14, 18, 13), Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Bottom };
        var zipfel = new System.Windows.Shapes.Path { Data = F.G("M16 0 L0 13 L16 22 Z"), Fill = F.Text, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(-6, 0, -1, 44) }; Vogel.VerticalAlignment = VerticalAlignment.Bottom; Gruppe.Children.Add(Vogel); Gruppe.Children.Add(zipfel); Gruppe.Children.Add(Blase); Pfeil.RenderTransform = weg;
        MouseButtonEventHandler k = (s, e) => { e.Handled = true; if (Klick != null) Klick(); }; Blase.MouseLeftButtonUp += k; Vogel.MouseLeftButtonUp += k; Blase.MouseLeftButtonDown += (s, e) => e.Handled = true; Vogel.MouseLeftButtonDown += (s, e) => e.Handled = true; // sonst käme der Klick auch darunter an
        foreach (UIElement x in new UIElement[] { Schleier, Ring, Pfeil, Gruppe }) Children.Add(x); if (Lebt) { var a = new DoubleAnimation(1, .35, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }; Timeline.SetDesiredFrameRate(a, 20); Ring.BeginAnimation(OpacityProperty, a); } }
    public void Sag(string t) { voll = t = Spr.T(t); gezeigt = halt = 0; Sperre = .3; da.Text = ""; noch.Text = t; }
    public void AllesZeigen() { gezeigt = voll.Length; da.Text = voll; noch.Text = ""; }
    // Der Text läuft Buchstabe für Buchstabe mit, wie sonst auch bei ihm
    public void Takt(double dt) {
        if (!Ganz) { if (halt > 0) halt -= dt; else { int alt = (int)gezeigt; gezeigt = Math.Min(voll.Length, gezeigt + dt * 42); for (int i = alt; i < (int)gezeigt; i++) { char c = voll[i]; if (Silbe != null && "aeiouäöüyAEIOUÄÖÜ".IndexOf(c) >= 0) Silbe(c); if (".!?:".IndexOf(c) >= 0 && i + 1 < voll.Length) { halt = .22; gezeigt = i + 1; break; } } da.Text = voll.Substring(0, (int)gezeigt); noch.Text = voll.Substring((int)gezeigt); } } else if (Sperre > 0) Sperre -= dt;
        Vogel.V.Redet = !Ganz && halt <= 0; Vogel.V.Schritt(dt); Vogel.InvalidateVisual(); }
    public void Punkte(int bei, int von) { punkte.Children.Clear(); if (von < 2) return; for (int i = 0; i < von; i++) punkte.Children.Add(new Border { Width = i == bei ? 13 : 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = i < bei ? F.B("#7DB98F") : i == bei ? F.Akzent : F.B("#C6D0D8"), Margin = new Thickness(0, 0, i + 1 < von ? 3 : 0, 0) }); }
    public Size Mass(double breit, bool klein) { text.FontSize = klein ? 21.5 : 24; text.LineHeight = klein ? 28 : 31; Blase.Width = breit; Gruppe.Margin = new Thickness(); foreach (UIElement x in new UIElement[] { text, punkte, Knoepfe, unten, spalte, Blase, Gruppe }) x.InvalidateMeasure(); /* sonst misst WPF den alten Text */ Gruppe.Measure(new Size(9999, 9999)); return Gruppe.DesiredSize; }
    public void Hin(Point p) { Gruppe.Margin = new Thickness(p.X, p.Y, 0, 0); }
    // Der Zeiger macht vor, wohin es geht
    Point von, bis; public void Zeig(Point a, Point b) { if (Pfeil.Visibility == Visibility.Visible && (a - von).Length < 3 && (b - bis).Length < 3) return; von = a; bis = b; Pfeil.Visibility = Visibility.Visible; if (!Lebt) { weg.X = b.X; weg.Y = b.Y; return; }
        Func<double, double, DoubleAnimationUsingKeyFrames> an = (x, y) => { var f = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromSeconds(2.6) }; f.KeyFrames.Add(new DiscreteDoubleKeyFrame(x, KeyTime.FromTimeSpan(TimeSpan.Zero))); f.KeyFrames.Add(new LinearDoubleKeyFrame(x, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(.5)))); f.KeyFrames.Add(new SplineDoubleKeyFrame(y, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.8)), new KeySpline(.4, 0, .3, 1))); f.KeyFrames.Add(new LinearDoubleKeyFrame(y, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.6)))); return f; };
        weg.BeginAnimation(TranslateTransform.XProperty, an(a.X, b.X)); weg.BeginAnimation(TranslateTransform.YProperty, an(a.Y, b.Y)); }
    public void PfeilWeg() { if (Pfeil.Visibility == Visibility.Collapsed) return; Pfeil.Visibility = Visibility.Collapsed; weg.BeginAnimation(TranslateTransform.XProperty, null); weg.BeginAnimation(TranslateTransform.YProperty, null); }
}

partial class Fenster {
    Tour tour; TourBild tourBild; DispatcherTimer tourUhr; int tourNr; double tourLetzt, tourLob, tourFehlt, tourMess; bool tourGelobt, tourFalsch, tourImFenster, tourRechts, tourBereitet, tourTasteDa; Size tourGr1, tourGr2; double tourBreit1, tourBreit2; string tourLage = "";
    readonly Dictionary<string, FrameworkElement> tourGefunden = new Dictionary<string, FrameworkElement>(); readonly Dictionary<string, double> tourGesucht = new Dictionary<string, double>(); Rect[] tourRechteck = new Rect[0];
    TourSchritt TourJetzt { get { return tour == null ? null : tour.Schritte[tourNr]; } }

    void TourStart(Tour t) {
        if (tour != null) TourAus(false); if (t.Schritte.Count == 0) return; tour = t; tourTat = TourTat; tourNr = -1; tourLetzt = tourMess = 0; if (onno != null) { onno.Still(); onno.V.Versteckt = true; onno.B.InvalidateVisual(); onnoLetzt = Jetzt; }
        if (!tourTasteDa) { tourTasteDa = true; PreviewMouseDown += (s, e) => { if (tour == null || !tour.Frage) return; var o = e.OriginalSource as DependencyObject; while (o != null && o != tourBild.Gruppe) o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); if (o == null) TourSpaeter(); }; PreviewKeyDown += (s, e) => { if (tour != null && tour.Frage && !e.Handled && e.Key == Key.Escape) { e.Handled = true; TourSpaeter(); return; } if (tour != null && !e.Handled && !e.IsRepeat && TourJetzt.Wahl != null && Keyboard.Modifiers == ModifierKeys.None) { int n = e.Key == Key.Enter ? 0 : e.Key >= Key.D1 && e.Key <= Key.D9 ? e.Key - Key.D1 : -1; if (n >= 0 && n < TourJetzt.Wahl.Length) { e.Handled = true; var w = TourJetzt.Wahl[n]; TourAus(true); w.Tu(); return; } } if (tour == null || e.Handled || e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || Keyboard.FocusedElement is TextBox || tourBild.Visibility != Visibility.Visible) return; e.Handled = true; if (!e.IsRepeat) TourKlick(); }; PreviewMouseRightButtonDown += (s, e) => { if (tour == null || strahl == null || !strahl.IsVisible) return; var p = e.GetPosition(strahl); if (p.X >= 0 && p.Y >= 0 && p.X < strahl.ActualWidth && p.Y < strahl.ActualHeight) tourRechts = true; }; }
        tourBild = new TourBild { Klick = TourKlick }; var b = tourBild; b.Silbe = c => { if (studio == null || !studio.Spielt && !studio.ProbeLaeuft) Stimme(c, b.Vogel.V); }; KleideAn(b.Vogel.V); ((Grid)Content).Children.Add(tourBild); TourAllein(true); if (TourBild.Lebt) { tourBild.Opacity = 0; Ui.Blende(tourBild, 1, 220); } if (t.Anfang != null) t.Anfang(); if (tour != t) return; TourWeiter();
        if (!TourBild.Lebt || tour != t) return; tourLetzt = Jetzt; tourUhr = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(33) }; tourUhr.Tick += (s, e) => { double j = Jetzt, dt = Math.Min(.12, j - tourLetzt); tourLetzt = j; TourTakt(dt); }; tourUhr.Start(); }
    void TourAus(bool durch) {
        if (tour == null) return; var t = tour; tour = null; if (tourUhr != null) { tourUhr.Stop(); tourUhr = null; } TourRandWeg(); ((Grid)Content).Children.Remove(tourBild); tourBild = null; TourAllein(false); tourGefunden.Clear(); tourGesucht.Clear(); onnoLetzt = Jetzt; if (t.Ende != null) t.Ende(durch); }
    // Es gibt nur einen Onno: Solange er erklärt, fehlt er auf der Karte, in der Ecke und in der Teestube
    void TourAllein(bool an) { foreach (var b in new[] { onno == null ? null : onno.B, raumBild, stube == null ? null : stube.B }) if (b != null && b.Fort != an) { b.Fort = an; b.InvalidateVisual(); } }
    // Wer einfach loslegt, hat die Frage beantwortet: Klick daneben, Taste oder Finger, dann geht sie zu wie bei „Später“
    string tourTat; string TourTat { get { return studio == null || tab != "Studio" ? "" : string.Join("|", new object[] { studio.Spielt, studio.NimmtAuf, LiveAn, feldArt, kasten, studio.Bausteine.Count, studio.SongTeile.Count, studio.Spuren.Count, studio.Bpm, tasten.Visibility, strahl == null ? -1 : strahl.SpurWahl, teileLeiste == null ? -1 : teileLeiste.Wahl }.Select(x => x + "").ToArray()); } }
    // „Später“, egal wo
    void TourSpaeter() { TourAus(false); }
    void TourWeiter() { TourGeh(tourNr + 1); }
    void TourGeh(int n) {
        while (tour != null) { if (n >= tour.Schritte.Count) { TourAus(true); return; } var s = tour.Schritte[n]; if (s.Egal != null && s.Egal()) { n++; continue; } break; } if (tour == null) return; tourNr = Math.Max(0, n); tourFehlt = 0; tourGelobt = tourFalsch = tourRechts = tourBereitet = false; tourImFenster = decke.Visibility == Visibility.Visible; tourGerollt = -9; tourGefunden.Clear(); tourGesucht.Clear(); var j = TourJetzt; if (j.Davor != null) j.Davor(); tourRechteck = new Rect[0]; TourSagen(); if (j.Haltung != "steh") tourBild.Vogel.V.Spiele(j.Haltung); TourMessen(); }

    // Text und Knöpfe passend zur Lage: Schritt, offenes Fenster oder falsche Seite
    void TourSagen() {
        var s = TourJetzt; tourLage = ""; tourBild.Ring.Farbe = F.C("#FFC857"); var k = tourBild.Knoepfe; k.Children.Clear();
        if (s.Wahl != null && !tourFalsch) { tourBild.Sag(s.Text); for (int i = 0; i < s.Wahl.Length; i++) { var w = s.Wahl[i]; var b = Ui.Knopf(w.Zeichen, w.Text, () => { TourAus(true); w.Tu(); }, i == 0); b.FontSize = 16; b.MinHeight = 44; b.Padding = new Thickness(13, 0, 15, 0); b.Margin = new Thickness(0, 0, 8, 6); if (i > 0) { b.Background = F.B("#DDE5EB"); b.Foreground = F.Dunkel; } k.Children.Add(b); } tourBild.Punkte(0, 0); TourGroesse(); return; }
        Action<string, Action, bool> dazu = (t, a, haupt) => { var b = Ui.Knopf(t, a, haupt); b.FontSize = 16; b.Padding = new Thickness(16, 8, 16, 8); b.Margin = new Thickness(0, 0, 8, 0); if (!haupt) { b.Background = F.B("#DDE5EB"); b.Foreground = F.Dunkel; } k.Children.Add(b); };
        if (tourFalsch) { tourBild.Sag(s.Seite == "Studio" ? "Wir waren gerade im Studio. Soll es da weitergehen?" : Spr.F("Wir waren gerade bei „{0}“. Soll es da weitergehen?", Spr.T(s.Seite))); dazu("Zurück dahin", () => Wechsle(s.Seite), true); }
        else { tourBild.Sag(tourImFenster && s.ImFenster != null ? s.ImFenster : s.Wort != null ? s.Wort() : s.Text); if (s.Fertig == null) dazu(s.Knopf ?? "Weiter", () => { if (!TourBereit()) return; var a = s.Danach; TourWeiter(); if (a != null) a(); }, true); else if (!tourImFenster || s.NurImFenster) dazu(s.Knopf ?? "Mach du mal", TourVormachen, false); }
        bool ende = s.Fertig == null && tourNr == tour.Schritte.Count - 1; if (!ende || tourFalsch) dazu(s.Nein, TourSpaeter, false); else if (s.Danach != null) dazu(s.Nein, () => TourAus(true), false); tourBild.Punkte(tour.Frage ? 0 : tourNr, tour.Frage ? 0 : tour.Schritte.Count); TourGroesse(); }
    bool TourKlein { get { return ActualHeight < 720 || ActualWidth < 1000; } }
    // Wie überall bei Onno: Der erste Klick zeigt den ganzen Text, erst der nächste geht weiter
    bool TourBereit() { if (!tourBild.Ganz) { tourBild.AllesZeigen(); return false; } return tourBild.Sperre <= 0; }
    void TourKlick() { if (tour == null || !TourBereit() || tourFalsch) return; var s = TourJetzt; if (s.Fertig == null && s.Danach == null && s.Wahl == null) TourWeiter(); else tourBild.Vogel.V.Spiele("zeig"); }
    // Onno macht es vor. Geht das nicht, wird der Schritt übersprungen
    void TourVormachen() { var s = TourJetzt; int nr = tourNr; var t = tour; if (tourGelobt) return; if (s.Tu == null) { TourWeiter(); return; } s.Tu(); if (tour == t && tourNr == nr && !tourGelobt && (s.Fertig == null || !s.Fertig())) TourWeiter(); }

    void TourTakt(double dt) {
        if (tour == null) return; var s = TourJetzt; onnoLetzt = Jetzt; tourBild.Takt(dt); if (tourGelobt) { tourLob -= dt; if (tourLob <= 0) TourWeiter(); return; } tourMess -= dt; if (tourMess > 0) return; double seit = .1 - tourMess; tourMess = .1;
        if (s.Fertig != null && s.Fertig()) { tourGelobt = true; tourLob = s.Lob; tourBild.Ring.Farbe = F.C("#6FD08C"); tourBild.Ring.InvalidateVisual(); tourBild.PfeilWeg(); if (s.Lob > 0) tourBild.Vogel.V.Spiele("hops"); return; }
        bool zu = decke.Visibility == Visibility.Visible || titel != null; if (tour.Frage && (zu || s.Seite != null && tab != s.Seite || TourTat != tourTat)) { TourAus(false); return; }
        if (!zu && s.NurImFenster) { TourGeh(tourNr - Math.Max(1, s.Zurueck)); return; } bool falsch = !zu && s.Seite != null && tab != s.Seite; if (falsch != tourFalsch || zu != tourImFenster) { tourFalsch = falsch; if (tourImFenster) TourRandWeg(); tourImFenster = zu; tourFehlt = 0; TourSagen(); }
        bool weg = zu && s.ImFenster == null && !s.NurImFenster; tourBild.Visibility = weg ? Visibility.Collapsed : Visibility.Visible; TourAllein(!weg); if (weg) return; TourMessen();
        // Fehlt das Ziel: erst herbeischaffen, dann freundlich weitergehen. Hängen bleibt es nie
        if (tourFalsch || s.Ziele.Length == 0 || zu && !s.NurImFenster || !tourRechteck[0].IsEmpty) { tourFehlt = 0; return; } tourFehlt += seit; if (tourFehlt > .5 && !tourBereitet) { tourBereitet = true; if (s.Bereite != null) s.Bereite(); } if (tourFehlt > 2.5) { if (s.Fertig != null) TourWeiter(); } }

    // ---------- Wo ist was, und wohin mit der Sprechblase ----------
    void TourMessen() {
        var s = TourJetzt; double w = ((Grid)Content).ActualWidth, h = ((Grid)Content).ActualHeight; bool zu = tourImFenster; var l = tourFalsch ? new Rect[0] : s.Ziele.Select(x => zu && !s.NurImFenster ? Rect.Empty : TourOrt(x)).ToArray(); tourRechteck = l; var da = l.Where(r => !r.IsEmpty).Select(r => { r.Inflate(6, 6); r.Intersect(new Rect(3, 3, Math.Max(1, w - 6), Math.Max(1, h - 6))); return r; }).Where(r => !r.IsEmpty).ToList();
        bool zieht = strahl != null && tab == "Studio" && strahl.Zieht; tourBild.Gruppe.Opacity = zieht ? .3 : 1; tourBild.Gruppe.IsHitTestVisible = !zieht; if (zieht) { tourBild.PfeilWeg(); return; } // beim Ziehen steht nichts im Weg und nichts springt
        if (s.Ziehen && l.Length > 1 && !l[0].IsEmpty && !l[1].IsEmpty) tourBild.Zeig(new Point(l[0].X + Math.Min(60, l[0].Width / 2), l[0].Y + l[0].Height * .5), new Point(l[1].X + Math.Min(70, l[1].Width / 2), l[1].Y + l[1].Height * .5)); else tourBild.PfeilWeg();
        var lage = zu + "|" + (int)w + "|" + (int)h + "|" + string.Join(";", da.Select(r => (int)Math.Round(r.X / 2) + "," + (int)Math.Round(r.Y / 2) + "," + (int)Math.Round(r.Width / 2) + "," + (int)Math.Round(r.Height / 2)).ToArray()); if (lage == tourLage) return; bool anders = !tourLage.StartsWith(zu + "|" + (int)w + "|" + (int)h); if (anders && tourLage != "") TourGroesse(); tourLage = lage;
        foreach (var x in new[] { tourBild.Schleier, tourBild.Ring }) { x.Loecher = da; x.Aus = zu || s.Hell || tourFalsch; x.InvalidateVisual(); } if (zu) { TourUnten(w, h); return; }
        // Alle Plätze im Raster durchgehen: nichts verdecken, was gezeigt wird, aber nah dran sein
        Rect best = Rect.Empty; double wert = 1e9; bool schmaler = true; var meide = da.ToList(); if (blockLeiste != null && blockLeiste.IsVisible) meide.Add(TourRect(blockLeiste)); if (da.Count == 0 && tab == "Studio") foreach (var e in new FrameworkElement[] { studioLeiste as FrameworkElement, fehltZeile, teileLeiste, tueren == null ? null : tueren.Child as FrameworkElement }) { var q = e == null || !e.IsVisible ? Rect.Empty : TourRect(e); if (!q.IsEmpty) meide.Add(q); } /* das Angebot am Anfang soll nichts zudecken, was man gleich braucht */ double unten = tasten.IsVisible ? h - tasten.ActualHeight : h;
        for (int i = 0; i < 2; i++) { var g = i == 0 ? tourGr1 : tourGr2; for (double x = 12; ; x += 32) { bool lx = x + g.Width > w - 12; if (lx) x = Math.Max(4, w - 12 - g.Width); for (double y = 12; ; y += 22) { bool ly = y + g.Height > h - 10; if (ly) y = Math.Max(4, h - 10 - g.Height); var r = new Rect(x, y, g.Width, g.Height); double v = i * 40; foreach (var m in meide) { var q = r; q.Intersect(m); if (!q.IsEmpty) v += 400 + q.Width * q.Height; } if (r.Bottom > unten) v += 60 + (r.Bottom - unten); if (r.Y < 66) v += 50; if (da.Count == 0) v += Math.Abs(x + g.Width / 2 - w / 2) + Math.Abs(r.Bottom - unten + 24); else { var z = da[0]; double dx = Math.Max(0, Math.Max(z.X - r.Right, r.X - z.Right)), dy = Math.Max(0, Math.Max(z.Y - r.Bottom, r.Y - z.Bottom)), ab = Math.Sqrt(dx * dx + dy * dy); v += Math.Abs(ab - 16) + Math.Abs((r.Y + r.Bottom) / 2 - (z.Y + z.Bottom) / 2) * .15; } if (v < wert) { wert = v; best = r; schmaler = i == 0; } if (ly) break; } if (lx) break; } }
        tourBild.Mass(schmaler ? tourBreit1 : tourBreit2, TourKlein); tourBild.Hin(best.TopLeft); }
    void TourGroesse() { tourBreit1 = TourJetzt != null && TourJetzt.Wahl != null ? Math.Min(590, ActualWidth - 160) /* die Sprungknöpfe nebeneinander */ : ActualWidth < 1000 ? 392 : 430; tourBreit2 = Math.Min(640, ActualWidth - 160); tourGr2 = tourBild.Mass(tourBreit2, TourKlein); tourGr1 = tourBild.Mass(tourBreit1, TourKlein); }
    // Ein Fenster im Fenster ist offen: Onno steht darunter, und das Fenster rückt so weit hoch, dass er nichts verdeckt
    Border tourFensterRand; Thickness tourRandVorher; void TourUnten(double w, double h) { var g = tourBild.Mass(Math.Min(640, w - 160), TourKlein); tourBild.Hin(new Point(Math.Max(4, (w - g.Width) / 2), h - g.Height - 8)); var b = decke.Children.Count == 2 ? decke.Children[1] as Border : null; if (b == null) return; if (b != tourFensterRand) { TourRandWeg(); tourFensterRand = b; tourRandVorher = b.Margin; } b.Margin = new Thickness(tourRandVorher.Left, Math.Min(12, tourRandVorher.Top), tourRandVorher.Right, g.Height + 14); }
    void TourRandWeg() { if (tourFensterRand != null) tourFensterRand.Margin = tourRandVorher; tourFensterRand = null; }

    // Lage eines Elements im Fenster, nur der sichtbare Teil. Steckt es in einem Rollbereich, wird es herbeigerollt
    double tourGerollt; Rect TourRect(FrameworkElement e) {
        var c = (Grid)Content; if (e == null || !e.IsVisible || e.ActualWidth < 2 || e.ActualHeight < 2 || !e.IsDescendantOf(c)) return Rect.Empty; var r = e.TransformToAncestor(c).TransformBounds(new Rect(e.RenderSize)); double ganz = r.Width * r.Height; r.Intersect(new Rect(0, 0, c.ActualWidth, c.ActualHeight));
        for (DependencyObject o = e; o != null && o != c; o = VisualTreeHelper.GetParent(o)) { var sv = o as ScrollViewer; if (sv == null || r.IsEmpty) continue; r.Intersect(sv.TransformToAncestor(c).TransformBounds(new Rect(sv.RenderSize))); }
        if (r.IsEmpty ? Jetzt - tourGerollt > 1.6 : tourGerollt < 0 && r.Width * r.Height < ganz * .8 && e.ActualHeight < 200) { tourGerollt = Jetzt; e.BringIntoView(); } return r.IsEmpty || r.Width < 4 || r.Height < 4 ? Rect.Empty : r; }
    // Sucht im sichtbaren Baum. Gefundenes wird gemerkt, solange es zu sehen ist; sonst höchstens drei Suchen je Sekunde
    FrameworkElement TourFinde(string name, DependencyObject wo, Func<FrameworkElement, bool> f) {
        FrameworkElement e; if (tourGefunden.TryGetValue(name, out e) && e != null && e.IsVisible && e.IsDescendantOf((Grid)Content)) return e; double t; if (!Program.Test && tourGesucht.TryGetValue(name, out t) && Jetzt - t < .3) return null; tourGesucht[name] = Jetzt; return tourGefunden[name] = wo == null ? null : TourSuche(wo, f); }
    static FrameworkElement TourSuche(DependencyObject o, Func<FrameworkElement, bool> f) { var e = o as FrameworkElement; if (e != null) { if (e.Visibility != Visibility.Visible) return null; if (f(e)) return e; } for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var x = TourSuche(VisualTreeHelper.GetChild(o, i), f); if (x != null) return x; } return null; }
    static string TourTipp(FrameworkElement e) { var t = e.ToolTip as TextBlock; return t != null ? t.Text : e.ToolTip as string ?? ""; }
    static string TourWort(string de) { return Spr.T(de); } // Aufschrift eines Knopfs, wie sie gerade dasteht. Übersetzt wird sie dort, wo der Knopf entsteht
    static bool TourHeisst(FrameworkElement e, params string[] worte) { var b = e as Button; if (b == null) return false; worte = worte.Select(TourWort).ToArray(); var s = b.Content as string; if (s != null) return worte.Contains(s); var t = b.Content as DependencyObject; return t != null && TourLogisch(t).Any(worte.Contains); }
    static IEnumerable<string> TourLogisch(DependencyObject o) { var t = o as TextBlock; if (t != null) { yield return t.Text; yield break; } var p = o as Panel; if (p != null) foreach (UIElement x in p.Children) foreach (var y in TourLogisch(x)) yield return y; var b = o as Border; if (b != null && b.Child != null) foreach (var y in TourLogisch(b.Child)) yield return y; }
}
}
