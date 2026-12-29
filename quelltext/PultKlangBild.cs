// Was im Fenster „Eigener Klang“ gemalt ist: der große Aufnahmeknopf, das Wellenbild mit Griffen und Noten, der Schieber für früher und später und die kleine Klaviatur. Das Fenster selbst steht in PultKlang.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Der große runde Knopf. Er zählt ein, zeigt, wie laut es ist und wie viel schon da ist
class KlangRing : FrameworkElement {
    public Action Runter, Hoch; public string Zahl = "", Zeichen = "ph-record-fill"; public double Stand = -1, Pegel; public int Striche = 48, Felder = 4; public bool Laeuft, Ruht; double weich, spitze; bool drueber;
    public KlangRing() { Cursor = Cursors.Hand; Stylus.SetIsPressAndHoldEnabled(this, false); }
    static readonly Brush leer = F.B("#26394C"), gruen = F.B("#6FD08C"), gelb = F.B("#FFC857"), rot = F.B("#FF5A4F"), rosa = F.B("#FF8FD0"), rosaHell = F.B("#FFB0DF");
    public void Takt(double pegel, double dt) { double z = Welle.Stufe(pegel); weich = z > weich ? weich + (z - weich) * Math.Min(1, dt * 30) : Math.Max(z, weich - dt * 1.1); spitze = pegel > .97 ? 1 : Math.Max(0, spitze - dt * 1.2); Pegel = pegel; InvalidateVisual(); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return (p.HitPoint - new Point(ActualWidth / 2, ActualHeight / 2)).Length < Math.Min(ActualWidth, ActualHeight) / 2 ? new PointHitTestResult(this, p.HitPoint) : null; }
    protected override void OnRender(DrawingContext d) {
        double r = Math.Min(ActualWidth, ActualHeight) / 2; if (r < 20) return; var m = new Point(ActualWidth / 2, ActualHeight / 2); double aussen = r - 5;
        // Außen läuft die Zeit herum, je Schlag ein größerer Punkt
        for (int i = 0; i < Striche; i++) { double w = i * 2 * Math.PI / Striche - Math.PI / 2; bool an = Stand >= 0 && i < Stand * Striche - 1e-6, gross = Felder > 0 && i % Math.Max(1, Striche / Felder) == 0; d.DrawEllipse(an ? rosaHell : leer, null, new Point(m.X + Math.Cos(w) * aussen, m.Y + Math.Sin(w) * aussen), gross ? 4.2 : 2.3, gross ? 4.2 : 2.3); }
        double innen = r - 20; if (Laeuft) { double p = innen * (.72 + .28 * weich); d.DrawEllipse(F.Zart(spitze > 0 ? rot : weich > .82 ? gelb : gruen, .3), null, m, p, p); innen *= .72; } else if (Ruht) innen *= .72; d.DrawEllipse(Laeuft ? rot : Ruht ? F.Hoch : drueber ? rosaHell : rosa, null, m, innen, innen);
        if (Zahl != "") { F.Schreibe(d, Spr.Roh(Zahl), m.X, m.Y, innen * (Zahl.Length < 3 ? 1.15 : Math.Min(.62, 3.4 / Zahl.Length)), Laeuft ? F.Dunkel : F.Text); return; } var g = F.Form(Zeichen); var b = g.Bounds; double f = innen * .8 / Math.Max(b.Width, b.Height); d.PushTransform(new MatrixTransform(f, 0, 0, f, m.X - (b.X + b.Width / 2) * f, m.Y - (b.Y + b.Height / 2) * f)); d.DrawGeometry(Laeuft || !Ruht ? F.Dunkel : F.Text2, null, g); d.Pop(); }
    protected override void OnMouseEnter(MouseEventArgs e) { drueber = true; InvalidateVisual(); } protected override void OnMouseLeave(MouseEventArgs e) { drueber = false; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; CaptureMouse(); if (Runter != null) Runter(); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (!IsMouseCaptured) return; ReleaseMouseCapture(); if (Hoch != null) Hoch(); }
}

// Das Bild einer Aufnahme. Mit Griffen lässt sich der Anfang und das Ende ziehen, mit Noten liegt darüber, was daraus geworden ist
class KlangBild : FrameworkElement {
    public float[] Wellen = new float[0]; public Brush Farbe = F.B("#FF8FD0"); public bool Griffe, Blass; public double Von, Bis = 1, Kuerzest = .02; public int Schlaege; public Func<double> Strich; public Action Gezogen, Losgelassen; public List<LNote> Noten; public bool Trommeln; public double Lang = 4; public string Links = "", Rechts = "";
    int zieht; double alt = -1; static readonly Brush grund = F.B("#0F1B28"), linie = F.B("#1D2F42"), dick = F.B("#33495F"), zu = F.B("#B80B1420"), griff = F.B("#F3F6F8"); public static readonly Brush[] Toepfe = { F.B("#FF7A59"), F.B("#FFC857"), F.B("#5CC8D7") }; static readonly Brush melodie = F.B("#7DD181"); const double rand = 14;
    public KlangBild() { Stylus.SetIsPressAndHoldEnabled(this, false); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    public void Bild() { double s = Strich == null ? -1 : Strich(); if (Math.Abs(s - alt) < 1e-4) return; alt = s; InvalidateVisual(); }
    double X(double t) { return rand + t * (ActualWidth - 2 * rand); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 40 || h < 20) return; d.DrawRoundedRectangle(grund, null, new Rect(0, 0, w, h), 14, 14); double breit = w - 2 * rand; if (Schlaege > 0) for (int i = 0; i <= Schlaege; i++) d.DrawRectangle(i % 4 == 0 ? dick : linie, null, new Rect(X(i / (double)Schlaege) - .75, 6, 1.5, h - 12));
        int n = Wellen.Length; double jetzt = Strich == null ? -1 : Strich(), b = n == 0 ? 0 : breit / n; var blass = F.Zart(Farbe, .28); for (int i = 0; i < n; i++) { double t = (i + .5) / n, y = Math.Max(2, Math.Min(1, Wellen[i]) * (h - 18)); bool drin = !Griffe || t >= Von && t <= Bis; d.DrawRoundedRectangle(Noten != null || Blass || !drin ? blass : Farbe, null, new Rect(X(i / (double)n), h / 2 - y / 2, Math.Max(1, b - 1), y), 1, 1); }
        if (Noten != null && Noten.Count > 0) if (Trommeln) { double z = (h - 16) / 3; foreach (var x in Noten) { int zeile = x.M == Wandel.Bass ? 0 : x.M == Wandel.Hihat ? 2 : 1; double g = Math.Max(5, Math.Min(z * .46, breit / Lang / 4 * .62) * (.55 + .45 * x.V / 118.0)); d.DrawEllipse(Toepfe[zeile], null, new Point(X((x.T + .06) / Lang), 8 + (2.5 - zeile) * z), g, g); } }
            else { int u = Noten.Min(x => x.M) - 1, o = Noten.Max(x => x.M) + 1; while (o - u < 8) { o++; if (o - u < 8) u--; } double z = (h - 14) / (o - u + 1), dic = Math.Min(16, Math.Max(5, z)); foreach (var x in Noten) d.DrawRoundedRectangle(F.Zart(melodie, .55 + .45 * x.V / 112.0), null, new Rect(X(x.T / Lang) + 1, 7 + (o - x.M + .5) * z - dic / 2, Math.Max(5, breit * x.D / Lang - 2), dic), 4, 4); }
        if (Griffe) { double a = X(Von), e = X(Bis); if (Von > 0) d.DrawRectangle(zu, null, new Rect(rand, 4, Math.Max(0, a - rand), h - 8)); if (Bis < 1) d.DrawRectangle(zu, null, new Rect(e, 4, Math.Max(0, w - rand - e), h - 8)); foreach (double x in new[] { a, e }) { d.DrawRectangle(griff, null, new Rect(x - 1.5, 3, 3, h - 6)); d.DrawRoundedRectangle(griff, null, new Rect(x - 9, h / 2 - 17, 18, 34), 8, 8); d.DrawRectangle(F.Grau, null, new Rect(x - 3, h / 2 - 7, 1.5, 14)); d.DrawRectangle(F.Grau, null, new Rect(x + 1.5, h / 2 - 7, 1.5, 14)); } }
        if (Links != "") F.Schreibe(d, Links, 12, 13, 12, F.Text2, false); if (Rechts != "") { var z = F.Zug(Rechts, new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 12.5, F.Text2); F.Schreibe(d, Rechts, w - 12 - z.Breite, 13, 12.5, F.Text2, false); } if (jetzt >= 0 && jetzt <= 1) d.DrawRectangle(F.Text, null, new Rect(X(jetzt) - 1, 4, 2, h - 8)); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (!Griffe) return; e.Handled = true; double x = e.GetPosition(this).X, a = Math.Abs(x - X(Von)), b = Math.Abs(x - X(Bis)); zieht = a < b || a == b && x < X(Von) ? 1 : 2; CaptureMouse(); Zieh(x); }
    protected override void OnMouseMove(MouseEventArgs e) { double x = e.GetPosition(this).X; if (zieht == 0) { Cursor = Griffe ? Cursors.SizeWE : Cursors.Arrow; return; } Zieh(x); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Lass(); ReleaseMouseCapture(); } protected override void OnLostMouseCapture(MouseEventArgs e) { Lass(); }
    void Lass() { if (zieht == 0) return; zieht = 0; if (Losgelassen != null) Losgelassen(); }
    public void Zieh(int griff_, double t) { zieht = griff_; Zieh(X(t)); Lass(); } // für den Selbsttest
    void Zieh(double x) { double t = Math.Max(0, Math.Min(1, (x - rand) / Math.Max(1, ActualWidth - 2 * rand))); if (zieht == 1) Von = Math.Min(t, Bis - Kuerzest); else Bis = Math.Max(t, Von + Kuerzest); Von = Math.Max(0, Von); Bis = Math.Min(1, Bis); InvalidateVisual(); if (Gezogen != null) Gezogen(); }
}

// Schieber mit einer Mitte, groß genug für Finger
class KlangSchieber : FrameworkElement {
    public double Wert, Weit = 200, Schritt = 10; public Action Geschoben; bool zieht; static readonly Brush bahn = F.B("#2C4358"); public KlangSchieber() { Height = 46; Cursor = Cursors.Hand; Stylus.SetIsPressAndHoldEnabled(this, false); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnRender(DrawingContext d) { double w = ActualWidth, m = ActualHeight / 2, x = 16 + (w - 32) * (Wert / Weit + 1) / 2; if (w < 50) return; d.DrawRoundedRectangle(bahn, null, new Rect(10, m - 2.5, w - 20, 5), 2.5, 2.5); d.DrawRectangle(F.Text2, null, new Rect(w / 2 - 1, m - 9, 2, 18)); d.DrawRoundedRectangle(F.B("#FF8FD0"), null, new Rect(Math.Min(x, w / 2), m - 2.5, Math.Abs(x - w / 2), 5), 2, 2); d.DrawEllipse(F.Text, null, new Point(x, m), 13, 13); }
    void Setze(double x) { double v = ((x - 16) / Math.Max(1, ActualWidth - 32) * 2 - 1) * Weit; v = Math.Max(-Weit, Math.Min(Weit, Math.Round(v / Schritt) * Schritt)); if (Math.Abs(v) < Schritt * 1.5) v = 0; if (v == Wert) return; Wert = v; InvalidateVisual(); if (Geschoben != null) Geschoben(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; zieht = true; CaptureMouse(); Setze(e.GetPosition(this).X); } protected override void OnMouseMove(MouseEventArgs e) { if (zieht) Setze(e.GetPosition(this).X); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { zieht = false; ReleaseMouseCapture(); } protected override void OnLostMouseCapture(MouseEventArgs e) { zieht = false; }
}

// Zwei Oktaven zum Ausprobieren, mit mehreren Fingern zugleich
class KlangTasten : FrameworkElement {
    public Action<int, int> An; public Action<int> Aus; public Func<int, bool> Unten; public int Ab = 48, Weisse = 15; readonly Dictionary<int, int> finger = new Dictionary<int, int>(); string gemalt = ""; static readonly Brush weiss = F.B("#EEF3F6"), schwarz = F.B("#142130"), rosa = F.B("#FF8FD0"), rosaTief = F.B("#D968AC"); static readonly int[] stufen = { 0, 2, 4, 5, 7, 9, 11 };
    public KlangTasten() { Cursor = Cursors.Hand; Stylus.SetIsPressAndHoldEnabled(this, false); } protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    static bool Schwarz(int m) { return "010100101010"[m % 12] == '1'; } int Weiss(int nr) { return Ab + nr / 7 * 12 + stufen[nr % 7]; } public int Bis { get { return Weiss(Weisse - 1); } }
    int Bei(Point p) { double b = ActualWidth / Weisse; int nr = Math.Max(0, Math.Min(Weisse - 1, (int)(p.X / b))); int m = Weiss(nr); if (p.Y < ActualHeight * .6) { double x = p.X / b - nr; if (x < .3 && m > Ab && Schwarz(m - 1)) return m - 1; if (x > .7 && m < Bis && Schwarz(m + 1)) return m + 1; } return m; }
    void Setze(int id, Point p) { int m = p.X < 0 || p.X > ActualWidth || p.Y < -30 || p.Y > ActualHeight + 30 ? -1 : Bei(p), alt; if (finger.TryGetValue(id, out alt)) { if (alt == m) return; finger.Remove(id); Aus(alt); } if (m >= 0) { finger[id] = m; An(m, 104); } InvalidateVisual(); }
    void Lass(int id) { int m; if (!finger.TryGetValue(id, out m)) return; finger.Remove(id); Aus(m); InvalidateVisual(); } public void AlleLos() { foreach (int id in finger.Keys.ToList()) Lass(id); }
    public void Bild() { var s = string.Join(",", Enumerable.Range(Ab, Bis - Ab + 1).Where(m => Unten != null && Unten(m)).Select(m => m.ToString()).ToArray()); if (s == gemalt) return; gemalt = s; InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight, b = w / Weisse; if (w < 50) return; Func<int, bool> an = m => finger.ContainsValue(m) || Unten != null && Unten(m); for (int i = 0; i < Weisse; i++) { int m = Weiss(i); d.DrawRoundedRectangle(an(m) ? rosa : weiss, null, new Rect(i * b + 1, 0, b - 2, h), 7, 7); if (m % 12 == 0) F.Schreibe(d, "C", (i + .5) * b, h - 14, 13, F.Grau); } for (int i = 0; i < Weisse - 1; i++) { int m = Weiss(i) + 1; if (Schwarz(m)) d.DrawRoundedRectangle(an(m) ? rosaTief : schwarz, null, new Rect((i + 1) * b - b * .3, 0, b * .6, h * .6), 5, 5); } }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null) return; CaptureMouse(); Setze(-1, e.GetPosition(this)); } protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured && finger.ContainsKey(-1)) Setze(-1, e.GetPosition(this)); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Lass(-1); ReleaseMouseCapture(); } protected override void OnLostMouseCapture(MouseEventArgs e) { Lass(-1); }
    protected override void OnTouchDown(TouchEventArgs e) { CaptureTouch(e.TouchDevice); Setze(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; } protected override void OnTouchMove(TouchEventArgs e) { if (finger.ContainsKey(e.TouchDevice.Id)) Setze(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; } protected override void OnTouchUp(TouchEventArgs e) { Lass(e.TouchDevice.Id); ReleaseTouchCapture(e.TouchDevice); e.Handled = true; }
}
}
