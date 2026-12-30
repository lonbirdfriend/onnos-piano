// Live: dieselben Spuren, aber jeder Teil ist eine Spalte aus Kacheln. Mehrere Finger und die Maus spielen zugleich.
// Drei Ebenen: unten Köpfe und Grund, darüber je Teil eine Spalte Kacheln, die nur bei einer Änderung in ihr gemalt wird, ganz oben je Bild ein paar Striche und Ränder
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class LiveBild : FrameworkElement {
    public const double Klein = 48, Halten = .48, Schiebezeit = .35;
    readonly Studio s; readonly Zeitstrahl z; readonly DrawingVisual fest = new DrawingVisual(), lauf = new DrawingVisual(); readonly ContainerVisual mitte = new ContainerVisual(); readonly List<string> spalten = new List<string>(); readonly Dictionary<int, Griff> griffe = new Dictionary<int, Griff>(); double seit = -9, abX, abY; string sig = ""; bool leer = true;
    class Griff { public Point Ab, Jetzt; public int Spur = -2, Teil = -1; public double Seit; public bool Weg, Lang; public double AbX, AbY; }
    public bool Zeigt; // im Selbsttest: auch ohne Ton malen, was laufen würde
    // Was gerade läuft, sagt der Motor. Der Selbsttest hängt hier sein eigenes Bild ein
    public Func<IList<SongTeil>> Teile; public Func<int> Schluss; public Func<SongTeil> Fuehrt, Bald; public Func<int, SongTeil> Spielt, Soll; public Func<int, bool> Wartet; public Func<int, double> Stand; public Func<double> Runde;
    public Action<int, int> Tippt; public Action<int> Spalte, Kopf, Stumm; public Action<int, int, Point> Menue; public int Wahl = -1, ZeigerSpur = -1, ZeigerTeil; Point? maus;
    public LiveBild(Studio s, Zeitstrahl z) {
        this.s = s; this.z = z; ClipToBounds = true; AddVisualChild(fest); AddVisualChild(mitte); AddVisualChild(lauf); var v = s.Live; Teile = () => s.SongTeile; Schluss = () => s.Schluss; Fuehrt = () => v.Fuehrt; Bald = () => v.FuehrtBald; Spielt = v.Spielt; Soll = v.Soll; Wartet = v.Wartet; Stand = v.Stand; Runde = () => v.RundeStand; SizeChanged += (o, e) => Neu(); }
    protected override int VisualChildrenCount { get { return 3; } } protected override Visual GetVisualChild(int i) { return i == 0 ? fest : i == 1 ? (Visual)mitte : lauf; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }

    // ---------- Maße ----------
    double K { get { return z.Kopf; } } int Spuren { get { return Math.Max(1, s.Spuren.Count); } } public double Zeile { get { return Math.Max(Klein, Math.Min(96, (ActualHeight - Kopfzeile - 2) / Spuren)); } }
    const double Naht = 26, Plus = 4; public double Kopfzeile { get { return 66; } } // Über den Ideen steht „Ideen“. Der Platz ist immer da, sonst rutscht bei der ersten Idee alles nach unten
    int Vorn { get { int n = Schluss(); return Teile().Count(t => t.Von < n); } }
    // Kommt beim Spielen ein Teil dazu, bleiben die Spalten, wie sie sind: Sonst trifft ein gezielter Tipp den Nachbarn. Neu gerechnet wird beim Öffnen, in einem anders breiten Fenster und bei einem anderen Song
    double breit, breitFuer; List<SongTeil> kennt = new List<SongTeil>(); public void Einrichten() { breit = 0; }
    public double Breit { get { if (breit <= 0 || breitFuer != ActualWidth) { breit = Passend(); breitFuer = ActualWidth; kennt = Teile().ToList(); } return breit; } }
    double Passend() { int n = Math.Max(1, Teile().Count); double platz = ActualWidth - K - Plus - (Vorn < n ? Naht : 0); return Math.Max(112, Math.Min(330, platz / n)); }
    double Weit { get { return Math.Max(0, Teile().Count * Breit + (Vorn < Teile().Count ? Naht : 0) + Plus - (ActualWidth - K)); } } double Tief { get { return Math.Max(0, Spuren * Zeile - (ActualHeight - Kopfzeile)); } }
    double SX(int i) { return K + i * Breit + (i >= Vorn ? Naht : 0) - abX; } double SY(int i) { return Kopfzeile + i * Zeile - abY; }
    public Rect Ort(int spur, int teil) { return new Rect(SX(teil) + 2, SY(spur) + 2, Breit - 4, Zeile - 4); } public Rect KopfOrt(int teil) { return new Rect(SX(teil) + 2, Kopfzeile - 48, Breit - 4, 44); }
    int TeilBei(double x) { if (x < K) return -1; int n = Teile().Count; for (int i = 0; i < n; i++) if (x >= SX(i) && x < SX(i) + Breit) return i; return -1; } int SpurBei(double y) { if (y < Kopfzeile) return -1; int n = (int)Math.Floor((y - Kopfzeile + abY) / Zeile); return n >= s.Spuren.Count ? -2 : n; }
    public int KlangBei(Point p) { if (p.X < 0 || p.Y < 0 || p.X > ActualWidth || p.Y > ActualHeight) return -1; int n = SpurBei(p.Y); return n == -2 ? s.Spuren.Count : n; }
    public void Halte() { abX = Math.Max(0, Math.Min(Weit, abX)); abY = Math.Max(0, Math.Min(Tief, abY)); }
    public bool HatWas(int spur, SongTeil t) { return s.Bausteine.Any(b => b.Spur == spur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6); }

    // ---------- Malen ----------
    double versatz; Action fertig; // versatz: so weit rückt das ganze Bild mit, weil der Bausteinkasten ein- oder ausklappt
    public void Schieb(double um = 0, Action zurueck = null) { seit = Uhr; versatz = um; fertig = zurueck; Takt(); } static double Uhr { get { return System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency; } }
    public void Neu() { sig = ""; Takt(); }
    public static void Zeichen(DrawingContext d, string n, double x, double y, double gr, Brush b) { var g = F.Form(n); var r = g.Bounds; if (r.IsEmpty) return; double f = gr / Math.Max(r.Width, r.Height); d.PushTransform(new MatrixTransform(f, 0, 0, f, x - (r.X + r.Width / 2) * f, y - (r.Y + r.Height / 2) * f)); d.DrawGeometry(b, null, g); d.Pop(); }
    public void Takt() {
        if (ActualWidth < K + 60 || ActualHeight < 80 || Visibility != Visibility.Visible) return; if (!s.Spielt && !Teile().Any(kennt.Contains)) breit = 0; Halte(); double wie = Math.Min(1, (Uhr - seit) / Schiebezeit); wie = 1 - Math.Pow(1 - wie, 3); if (fertig != null) { if (wie >= 1) { var a = fertig; fertig = null; a(); return; } wie = Math.Min(.9999, 1 - wie); } foreach (var g in griffe.Values.ToList()) if (!g.Weg && !g.Lang && g.Teil >= 0 && Uhr - g.Seit > Halten) { g.Lang = true; if (g.Spur >= -1 && g.Teil < Teile().Count) Menue(g.Spur, g.Teil, g.Jetzt); }
        var l = Teile(); var f = Fuehrt(); int uT = maus == null ? -1 : TeilBei(maus.Value.X), uS = maus == null ? -9 : SpurBei(maus.Value.Y); var bau = s.Version + "x" + abX + "y" + abY + "b" + Breit + "z" + Zeile + "k" + Klangbild.Stand; var x = bau + "f" + l.IndexOf(f) + s.Spielt + "w" + Wahl + "." + z.SpurWahl + "t" + z.TastenSpur + (uS == -1 ? "o" + uT : maus != null && maus.Value.X < K ? "l" + uS : "") + (zeigt && ZeigerSpur == -1 ? "z" + ZeigerTeil : "");
        bool alles = sig == "" || wie < 1; if (alles || x != sig) { sig = x; using (var d = fest.RenderOpen()) MaleFest(d, l, f, wie); } if (wie < 1) { sig = ""; mitte.Children.Clear(); spalten.Clear(); } else MaleSpalten(l, bau, uT, uS, alles);
        bool still = !Zeigt && !s.Spielt && !Enumerable.Range(0, s.Spuren.Count).Any(Wartet) || wie < 1; if (still && leer) return; leer = still; using (var d = lauf.RenderOpen()) if (!still) MaleLauf(d, l, f); }
    void MaleFest(DrawingContext d, IList<SongTeil> l, SongTeil f, double wie) {
        double w = ActualWidth, h = ActualHeight, k = K; d.DrawRectangle(F.B("#121A2E"), null, new Rect(0, 0, w, h)); d.PushTransform(new TranslateTransform(wie < 1 ? versatz * (1 - wie) : 0, 0)); int spuren = s.Spuren.Count, uT = maus == null ? -1 : TeilBei(maus.Value.X), uS = maus == null ? -9 : SpurBei(maus.Value.Y);
        d.PushClip(F.Kasten(new Rect(k, 0, w - k, h))); int fi = l.IndexOf(f); if (fi >= 0 && wie >= 1) d.DrawRoundedRectangle(F.Zart(F.Pinsel(TeileLeiste.Farbe(f)), .16), null, new Rect(SX(fi) - 1, KopfOrt(fi).Y - 2, Breit + 2, Math.Min(h, SY(spuren) + 3) - KopfOrt(fi).Y + 2), 12, 12);
        if (wie < 1) for (int t = 0; t < l.Count; t++) for (int i = 0; i < spuren; i++) { var r = Ort(i, t); var von = new Rect(z.Ort(l[t].Start), z.Oben(i) + TeileLeiste.Hoch + 4 + 2, Math.Max(2, (l[t].Ende - l[t].Start) * z.Schlag), z.Zeile - 4); r = new Rect(von.X + (r.X - von.X) * wie, von.Y + (r.Y - von.Y) * wie, von.Width + (r.Width - von.Width) * wie, Math.Max(2, von.Height + (r.Height - von.Height) * wie)); if (r.Right < k || r.X > w || r.Bottom < 0 || r.Y > h) continue; Kachel(d, r, i, l[t], Spielt(i) == l[t], false); }
        for (int t = 0; t < l.Count; t++) { var r = KopfOrt(t); if (r.Right < k || r.X > w) continue; Spaltenkopf(d, r, l[t], l[t] == f, t == uT && uS == -1, wie); if (zeigt && ZeigerSpur == -1 && t == ZeigerTeil) d.DrawRoundedRectangle(null, new Pen(F.Sonne, 2.5), r, 12, 12); }
        int mehr = wie < 1 ? -1 : Enumerable.Range(0, l.Count).Where(t => SX(t) > w - 12).DefaultIfEmpty(-1).First(); if (mehr >= 0) d.DrawRoundedRectangle(F.Pinsel(TeileLeiste.Farbe(l[mehr])), null, new Rect(w - 6, KopfOrt(mehr).Y, 12, 44), 6, 6); /* rechts geht es weiter */ if (l.Count > 0 && wie >= 1) { if (Vorn < l.Count) { double x = SX(Vorn) - Naht / 2; d.DrawRoundedRectangle(F.B("#4A657E"), null, new Rect(x - 1, 4, 2, Math.Min(h - 8, SY(spuren) - 4)), 1, 1); double il = SX(Vorn) + 4, ir = SX(l.Count - 1) + Breit - 4, ig = StudioBild.Breite(Spr.T("Ideen"), 12.5); F.Schreibe(d, "Ideen", il, 9, 12.5, F.Text2, false); if (ir > il + ig + 14) d.DrawRectangle(F.B("#2C4358"), null, new Rect(il + ig + 9, 9, ir - il - ig - 9, 1.5)); } } d.Pop();
        d.PushClip(F.Kasten(new Rect(0, Kopfzeile, k, h))); for (int i = 0; i < spuren; i++) { double y = SY(i); if (wie < 1) y = z.Oben(i) + TeileLeiste.Hoch + 4 + (y - z.Oben(i) - TeileLeiste.Hoch - 4) * wie; if (y > h || y + Zeile < 0) continue; int alt = z.SpurWahl; z.MaleKopf(d, i, y, wie < 1 ? z.Zeile + (Zeile - z.Zeile) * wie : Zeile, uS == i && maus.Value.X < k); } d.Pop(); d.Pop(); }
    // Ein Teilwechsel betrifft zwei Spalten. Alle zusammen zu malen hielt im Browser bei 16 Spuren die Bilder an
    void MaleSpalten(IList<SongTeil> l, string bau, int uT, int uS, bool alles) {
        while (mitte.Children.Count > l.Count) { mitte.Children.RemoveAt(mitte.Children.Count - 1); spalten.RemoveAt(spalten.Count - 1); } while (mitte.Children.Count < l.Count) { mitte.Children.Add(new DrawingVisual()); spalten.Add(""); } var spielt = Enumerable.Range(0, s.Spuren.Count).Select(i => l.IndexOf(Spielt(i))).ToArray(); double w = ActualWidth, h = ActualHeight, k = K;
        for (int t = 0; t < l.Count; t++) { int nr = t, u = t == uT ? uS : -9, zs = zeigt && t == ZeigerTeil ? ZeigerSpur : -9; var x = bau + "|" + new string(spielt.Select(i => i == nr ? '1' : '0').ToArray()) + u + "z" + zs; if (!alles && x == spalten[t]) continue; spalten[t] = x;
            using (var d = ((DrawingVisual)mitte.Children[t]).RenderOpen()) { d.PushClip(F.Kasten(new Rect(k, Kopfzeile, w - k, h))); for (int i = 0; i < spielt.Length; i++) { var r = Ort(i, t); if (r.Right < k || r.X > w || r.Bottom < 0 || r.Y > h) continue; Kachel(d, r, i, l[t], spielt[i] == t, i == u); if (i == zs) d.DrawRoundedRectangle(null, new Pen(F.Sonne, 2.5), r, 10, 10); } d.Pop(); } } }
    void Spaltenkopf(DrawingContext d, Rect r, SongTeil t, bool fuehrt, bool heiss, double wie) {
        var c = TeileLeiste.Farbe(t); d.PushOpacity(wie); bool idee = t.Von >= Schluss(); d.DrawRoundedRectangle(F.Pinsel(F.Misch(c, F.cFlaeche, (idee ? .78 : .16) - (heiss ? .1 : 0))), null, r, 11, 11); if (fuehrt) d.DrawRoundedRectangle(null, new Pen(F.Text, 2.5), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 10, 10); var tinte = idee ? F.Text : F.Dunkel; Zeichen(d, fuehrt && s.Spielt ? "ph-speaker-high-fill" : "ph-play-fill", r.X + 18, r.Y + 21, 15, tinte); double platz = r.Width - 40;
        StudioBild.Passend(d, TeileLeiste.Titel(t), r.X + 33, r.Y + 14.5, 14, platz, tinte); F.Schreibe(d, Spr.Roh(Spr.N(t.Takte, "{0} Takt", "{0} Takte")), r.X + 33, r.Y + 29, 11, idee ? F.Text2 : F.Zart(F.Dunkel, .75), false); d.Pop(); }
    void Kachel(DrawingContext d, Rect r, int spur, SongTeil t, bool an, bool heiss) {
        if (!HatWas(spur, t)) { d.DrawRoundedRectangle(heiss ? F.B("#1A2B3D") : F.B("#111D2A"), null, r, 9, 9); if (r.Width > 30) Zeichen(d, "ph-plus-bold", r.X + r.Width / 2, r.Y + r.Height / 2, 15, heiss ? F.Text : F.B("#40586E")); return; }
        double je = r.Width / (t.Ende - t.Start); d.PushClip(new RectangleGeometry(r, 9, 9)); var erst = s.Bausteine.First(b => b.Spur == spur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6); /* auch halb leer eine ganze Kachel */ d.DrawRectangle(F.Pinsel(F.Misch(StudioPakete.Farbe(erst.M, s.Klingt(erst)), F.cFlaeche, an ? .6 : heiss ? .68 : .76)), null, r); bool stumm = Studio.Schweigt(s.Spuren, spur);
        foreach (var b in s.Bausteine.Where(b => b.Spur == spur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6)) { double von = Math.Max(b.Start, t.Start), bis = Math.Min(b.Ende, t.Ende), te = b.Fein == null ? 1 : b.Fein.Tempo; var i = s.Klingt(b); var c = StudioPakete.Farbe(b.M, i); if (!an) c = F.Misch(c, F.cFlaeche, heiss ? .4 : .52); StudioBild.Block(d, new Rect(r.X + (von - t.Start) * je, r.Y, Math.Max(2, (bis - von) * je - (bis < t.Ende - 1e-6 ? 2 : 0)), r.Height), b.M, c, je / te, (bis - von) * te, Anzeige.Von(b.M), stumm || i.Fehlt, 1, 1, ((b.Fein == null ? 0 : b.Fein.Ab) + (von - b.Start) * te) % b.M.Lang, b.Fein != null && b.Fein.Rueck); }
        d.Pop(); if (an) d.DrawRoundedRectangle(null, new Pen(F.Text, 2), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 9, 9); }
    // Jedes Bild: wo die Kacheln gerade sind, und welche gleich an der Reihe sind
    void MaleLauf(DrawingContext d, IList<SongTeil> l, SongTeil f) {
        double w = ActualWidth, k = K; d.PushClip(F.Kasten(new Rect(k, 0, w - k, ActualHeight))); int fi = l.IndexOf(f); if (fi >= 0) { var r = KopfOrt(fi); var ti = l[fi].Von >= Schluss() ? F.Text : F.Dunkel; d.DrawRoundedRectangle(F.Zart(ti, .25), null, new Rect(r.X + 12, r.Bottom - 7, r.Width - 24, 3), 1.5, 1.5); d.DrawRoundedRectangle(ti, null, new Rect(r.X + 12, r.Bottom - 7, Math.Max(3, (r.Width - 24) * Math.Max(0, Math.Min(1, Runde()))), 3), 1.5, 1.5); } var bald = Bald(); int bi = bald == null ? -1 : l.IndexOf(bald); if (bi >= 0) Gleich(d, KopfOrt(bi), 11, null);
        d.PushClip(F.Kasten(new Rect(k, Kopfzeile, w - k, ActualHeight))); for (int i = 0; i < s.Spuren.Count; i++) { int t = l.IndexOf(Spielt(i)); if (t >= 0) { var r = Ort(i, t); double x = r.X + r.Width * Math.Max(0, Math.Min(1, Stand(i))); d.DrawRectangle(F.Zart(F.Dunkel, .5), null, new Rect(x - 2.5, r.Y + 2, 5, r.Height - 4)); d.DrawRectangle(F.Text, null, new Rect(x - 1, r.Y + 2, 2, r.Height - 4)); } if (!Wartet(i)) continue; int so = l.IndexOf(Soll(i)); if (so >= 0) Gleich(d, Ort(i, so), 9, null); else if (t >= 0) Gleich(d, Ort(i, t), 9, "ph-stop-fill"); } MaleBlitz(d); d.Pop(); d.Pop(); }
    static void Gleich(DrawingContext d, Rect r, double rund, string zeichen) {
        double puls = Fenster.Bewegung ? .72 + .28 * Math.Sin(Uhr * 7) : 1; var i = new Rect(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4); d.DrawRoundedRectangle(null, new Pen(F.Zart(F.Akzent, puls), 4), i, rund, rund);
        double g = StudioBild.Breite(Spr.T("gleich"), 11.5) + 14 + (zeichen == null ? 0 : 14); var s = new Rect(r.Right - g - 6, r.Bottom - 24, g, 18); d.DrawRoundedRectangle(F.Akzent, null, s, 7, 7); if (zeichen != null) Zeichen(d, zeichen, s.X + 12, s.Y + 9, 9, F.Dunkel); F.Schreibe(d, "gleich", s.Right - g / 2 + (zeichen == null ? 0 : 7), s.Y + 9, 11.5, F.Dunkel); }

    // ---------- Finger und Maus, jeder für sich. 0 ist die Maus ----------
    public bool Haelt { get { return griffe.Count > 0; } }
    public void Runter(int id, Point p) { zeigt = false; var g = new Griff { Ab = p, Jetzt = p, Seit = Uhr, Spur = SpurBei(p.Y), Teil = TeilBei(p.X), AbX = abX, AbY = abY }; griffe[id] = g; if (p.X < K && g.Spur >= 0) { g.Teil = -1; if (p.X > K - 40) Stumm(g.Spur); else if (z.KlangTrifft(g.Spur, p, SY(g.Spur), Zeile)) z.KlangKlick(g.Spur); else { z.AufBild = z.AufSpurbild(p.X, Zeile); Kopf(g.Spur); } g.Weg = true; } }
    public void Rueber(int id, Point p) { Griff g; if (id == 0 && !griffe.ContainsKey(0)) { maus = p; int t = TeilBei(p.X), sp = SpurBei(p.Y); Cursor = p.X < K && sp >= 0 || t >= 0 && sp >= -1 ? Cursors.Hand : Cursors.Arrow; return; } if (!griffe.TryGetValue(id, out g)) return; g.Jetzt = p; if (g.Lang) return; if (!g.Weg && (p - g.Ab).Length > 12 && (Weit > 0 || Tief > 0)) g.Weg = true; if (g.Weg && (Weit > 0 || Tief > 0) && g.Ab.X >= K) { abX = g.AbX - (p.X - g.Ab.X); abY = g.AbY - (p.Y - g.Ab.Y); Halte(); } }
    public void Hoch(int id, Point p) { Griff g; if (!griffe.TryGetValue(id, out g)) return; griffe.Remove(id); /* erst danach loslassen: OnLostMouseCapture kommt sofort und räumt den Griff weg */ if (id == 0) ReleaseMouseCapture(); if (g.Weg || g.Lang) return; Tu(g.Spur, g.Teil); }
    void Tu(int spur, int teil) { int n = Teile().Count; if (teil < 0 || teil >= n) return; if (spur == -1) Spalte(teil); else if (spur >= 0) Tippt(spur, teil); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null) return; CaptureMouse(); Runter(0, Zeigerort.Von(e, this)); }
    protected override void OnMouseMove(MouseEventArgs e) { if (Zeigerort.Echt) Rueber(0, Zeigerort.Von(e, this)); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Hoch(0, Zeigerort.Von(e, this)); if (IsMouseCaptured) ReleaseMouseCapture(); } protected override void OnMouseLeave(MouseEventArgs e) { maus = null; } protected override void OnLostMouseCapture(MouseEventArgs e) { griffe.Remove(0); }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; var p = e.GetPosition(this); int t = TeilBei(p.X), i = SpurBei(p.Y); if (t >= 0 && t < Teile().Count && i >= -1) Menue(i, t, p); else if (p.X < K && i >= 0) Menue(i, -1, p); }
    protected override void OnTouchDown(TouchEventArgs e) { e.Handled = true; CaptureTouch(e.TouchDevice); Runter(e.TouchDevice.Id + 1, e.GetTouchPoint(this).Position); } protected override void OnTouchMove(TouchEventArgs e) { e.Handled = true; Rueber(e.TouchDevice.Id + 1, e.GetTouchPoint(this).Position); } protected override void OnTouchUp(TouchEventArgs e) { e.Handled = true; Hoch(e.TouchDevice.Id + 1, e.GetTouchPoint(this).Position); ReleaseTouchCapture(e.TouchDevice); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; if (Tief > 0 && Keyboard.Modifiers != ModifierKeys.Shift) abY -= e.Delta / 120.0 * 48; else abX -= e.Delta / 120.0 * 80; Halte(); }

    // ---------- Tasten: Pfeile wandern, Eingabe tippt, Menütaste öffnet das Menü ----------
    bool zeigt; public bool Taste(Key k, ModifierKeys m) {
        int n = Teile().Count; if (m == ModifierKeys.Shift && k == Key.System || k == Key.Apps) { if (!zeigt) return false; var r = ZeigerSpur < 0 ? KopfOrt(ZeigerTeil) : Ort(ZeigerSpur, ZeigerTeil); Menue(ZeigerSpur, ZeigerTeil, new Point(r.X + 20, r.Bottom - 8)); return true; } if (m != ModifierKeys.None) return false; if (k == Key.Enter && zeigt) { Tu(ZeigerSpur, ZeigerTeil); return true; }
        if (k != Key.Left && k != Key.Right && k != Key.Up && k != Key.Down) return false; if (zeigt) { if (k == Key.Left) ZeigerTeil--; else if (k == Key.Right) ZeigerTeil++; else if (k == Key.Up) ZeigerSpur--; else ZeigerSpur++; } zeigt = true;
        ZeigerTeil = Math.Max(0, Math.Min(n - 1, ZeigerTeil)); ZeigerSpur = Math.Max(-1, Math.Min(s.Spuren.Count - 1, ZeigerSpur)); if (SX(ZeigerTeil) < K) abX += SX(ZeigerTeil) - K; else if (SX(ZeigerTeil) + Breit > ActualWidth) abX += SX(ZeigerTeil) + Breit - ActualWidth; if (ZeigerSpur >= 0) { if (SY(ZeigerSpur) < Kopfzeile) abY += SY(ZeigerSpur) - Kopfzeile; else if (SY(ZeigerSpur) + Zeile > ActualHeight) abY += SY(ZeigerSpur) + Zeile - ActualHeight; } Halte(); return true; }
}
// Wo ein Mausereignis steht. Der Selbsttest hat keine eigene Maus, er sagt den Ort an und schickt sonst dieselben Ereignisse
static class Zeigerort {
#if PROBE
    public static Point? Probe; public static UIElement ProbeIn; public static bool Echt { get { return !Program.Test || Probe != null; } }
    public static Point Von(MouseEventArgs e, UIElement wo) { return Probe != null ? ProbeIn.TranslatePoint(Probe.Value, wo) : e.GetPosition(wo); }
#else
    public static bool Echt { get { return true; } } public static Point Von(MouseEventArgs e, UIElement wo) { return e.GetPosition(wo); }
#endif
}
}
