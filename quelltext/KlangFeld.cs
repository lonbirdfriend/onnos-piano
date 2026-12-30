// Zum Anfassen auf der Seite „Klang“: das Feld mit den vier Ecken und der Regler. Beide wissen nichts vom Song, sie melden nur, wohin gezogen wurde (KlangSeite.cs)
// Maus und Finger gehen denselben Weg. Beim Loslassen wird erst fertig gerechnet und dann die Maus freigegeben: OnLostMouseCapture kommt sofort
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Was Feld und Regler gemeinsam haben: ein Griff, gleich ob Maus oder Finger. -1 = keiner, 0 = Maus
abstract class Griffstueck : FrameworkElement {
    int wer = -1; public bool Haelt { get { return wer >= 0; } } public Action Anfasst, Los;
    protected Griffstueck() { Focusable = false; ClipToBounds = true; Cursor = Cursors.Hand; }
    protected abstract void Runter(Point p, bool finger, int klicks); protected abstract void Rueber(Point p); protected abstract void Hoch(Point? p); // null: weggenommen, es bleibt, wo es ist
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    void An(int id, Point p, bool finger, int klicks) { if (wer >= 0) return; wer = id; if (Anfasst != null) Anfasst(); Runter(p, finger, klicks); }
    void Ab(int id, Point? p) { if (wer != id) return; Hoch(p); wer = -1; if (Los != null) Los(); InvalidateVisual(); }
    public void LassLos() { if (wer < 0) return; Ab(wer, null); if (IsMouseCaptured) ReleaseMouseCapture(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null || wer >= 0) return; CaptureMouse(); An(0, Zeigerort.Von(e, this), false, e.ClickCount); }
    protected override void OnMouseMove(MouseEventArgs e) { if (wer == 0 && Zeigerort.Echt) Rueber(Zeigerort.Von(e, this)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (wer != 0) return; e.Handled = true; Ab(0, Zeigerort.Von(e, this)); if (IsMouseCaptured) ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Ab(0, null); }
    protected override void OnTouchDown(TouchEventArgs e) { e.Handled = true; if (wer >= 0) return; CaptureTouch(e.TouchDevice); An(e.TouchDevice.Id + 1, e.GetTouchPoint(this).Position, true, 1); }
    protected override void OnTouchMove(TouchEventArgs e) { e.Handled = true; if (wer == e.TouchDevice.Id + 1) Rueber(e.GetTouchPoint(this).Position); }
    protected override void OnTouchUp(TouchEventArgs e) { e.Handled = true; Ab(e.TouchDevice.Id + 1, e.GetTouchPoint(this).Position); ReleaseTouchCapture(e.TouchDevice); }
#if !NETZ
    protected override void OnLostTouchCapture(TouchEventArgs e) { Ab(e.TouchDevice.Id + 1, null); }
#endif
}

// Ein Regler mit Bild und Wort. Die ganze Zeile zählt, nicht nur der Knopf. Lange drücken oder rechte Maustaste: ein Regler am Keyboard übernimmt ihn
class KlangRegler : Griffstueck
#if NETZ
    , IFingerFeld
#endif
{
    public string Was, Wort, Zeichen; public Color Farbe; public double Von, Bis = 1, Neutral, Wert, WortBreit = 66; public bool Lernt; public Action<double> Geaendert; public Action Lernen; public int Dran = -1; // Dran: Nummer des Reglers am Keyboard
    bool Mittig { get { return Von < 0; } } double Links { get { return 28 + WortBreit; } } double Knopf { get { return Daumen.Hat ? 11 : 8.5; } } double X0 { get { return Links + Knopf; } } double X1 { get { return Math.Max(X0 + 20, ActualWidth - Knopf - 8); } }
    public double OrtVon(double v) { return X0 + (v - Von) / (Bis - Von) * (X1 - X0); } double Zu(double x) { double v = Von + Math.Max(0, Math.Min(1, (x - X0) / (X1 - X0))) * (Bis - Von); return Mittig && Math.Abs(v) < .05 ? 0 : v; } // in der Mitte rastet er ein
    protected override void OnRender(DrawingContext d) {
        double h = ActualHeight, my = Math.Round(h / 2); if (ActualWidth < 60) return; var pin = F.Pinsel(Farbe); d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, h)); if (Lernt || Haelt) d.DrawRoundedRectangle(F.Zart(pin, Lernt && Fenster.Bewegung ? .16 + .12 * Math.Sin(Environment.TickCount / 160.0) : .16), null, new Rect(0, 1, ActualWidth, h - 2), 10, 10);
        var g = F.Form(Zeichen); var b = g.Bounds; double m = 17 / Math.Max(b.Width, b.Height); d.PushTransform(new MatrixTransform(m, 0, 0, m, 13 - (b.X + b.Width / 2) * m, my - (b.Y + b.Height / 2) * m)); d.DrawGeometry(pin, null, g); d.Pop(); StudioBild.Passend(d, Wort, 28, my, 14, WortBreit - 4, F.Text);
        if (Lernt) { StudioBild.Passend(d, Spr.T("Jetzt drehen"), X0 - 4, my, 13, X1 - X0 + 8, F.Text); return; }
        double x = OrtVon(Wert), n = OrtVon(Mittig ? 0 : Von); d.DrawRoundedRectangle(F.B("#2C4358"), null, new Rect(X0, my - 2, X1 - X0, 4), 2, 2); if (Mittig) d.DrawRoundedRectangle(F.B("#5D7183"), null, new Rect(n - 1, my - 6, 2, 12), 1, 1); if (Math.Abs(x - n) > 1) d.DrawRoundedRectangle(pin, null, new Rect(Math.Min(x, n), my - 2, Math.Abs(x - n), 4), 2, 2); d.DrawEllipse(Haelt ? pin : F.Text, new Pen(F.B("#152536"), 2), new Point(x, my), Knopf, Knopf); }
    Point ab; int seit; bool still, fest; ScrollViewer rollt; double rollAb;
    protected override void Runter(Point p, bool finger, int klicks) {
        ab = p; seit = Environment.TickCount; still = true; rollt = null; fest = !finger; if (klicks == 2) { Stelle(Neutral); still = false; fest = false; return; } if (finger) { DependencyObject o = this; while (o != null && !(o is ScrollViewer)) o = VisualTreeHelper.GetParent(o); var s = o as ScrollViewer; if (s != null && s.ScrollableHeight > 0) { rollt = s; rollAb = s.VerticalOffset; } }
        InvalidateVisual(); }
    // Mit dem Finger erst schauen, wohin er will: quer dreht, hoch und runter rollt die Seite, wenn es etwas zu rollen gibt
    int will; protected override void Rueber(Point p) {
        var w = p - ab; if (still) { if (w.Length < 5) return; still = false; will = !fest && rollt != null && Math.Abs(w.Y) > Math.Abs(w.X) ? 2 : 1; } if (will == 2) { if (rollt != null) rollt.ScrollToVerticalOffset(rollAb - w.Y); return; } if (will == 1) Stelle(Zu(p.X)); }
    protected override void Hoch(Point? p) { if (still && p != null && !Lernt) Stelle(Zu(p.Value.X)); else if (will == 1 && p != null) Stelle(Zu(p.Value.X)); still = false; will = 0; rollt = null; }
    void Stelle(double v) { if (Math.Abs(v - Wert) < 1e-6) return; Wert = v; if (Geaendert != null) Geaendert(v); InvalidateVisual(); }
    // Je Bild, solange er gehalten wird
    public void Takt() { if (Lernt) InvalidateVisual(); if (!still || !Haelt || Lernen == null || Environment.TickCount - seit < 600) return; still = false; will = 0; Lernen(); }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (Lernen != null) { still = false; Lernen(); } }
#if NETZ
    int IFingerFeld.Wisch(Point p, Vector weg) { return Math.Abs(weg.X) >= Math.Abs(weg.Y) ? 1 : 3; } void IFingerFeld.Geschoben(Vector um) { } bool IFingerFeld.Spreizt(Point mitte, double f) { return false; } void IFingerFeld.Zurueck() { LassLos(); }
#endif
}

// Die Fläche mit vier Ecken in Alltagswörtern. Jede Klangart hat ihr eigenes Bild, und die gezeichnete Welle verformt sich mit
class KlangFeld : Griffstueck {
    public string Art = "", Unten; public string[] Ecken = { "", "", "", "" }; public Synth Mit; public double X = .5, Y = .5, Hell, Anfang, Ende, Wackeln; public Color Farbe; public Action<double, double> Geaendert; public Action<double, double> Spiel; const double Rand = 13;
    public static Color FarbeVon(string art) { switch (art) { case "bass": return F.C("#FFB454"); case "flaeche": return F.C("#5CC8D7"); case "lead": return F.C("#FF7A59"); case "zupfer": return F.C("#7DD181"); case "glocke": return F.C("#B79CF2"); case "effekt": return F.C("#F2708A"); } return F.C("#6C9BF5"); }
    public Point OrtVon(double x, double y) { return new Point(Rand + x * (ActualWidth - 2 * Rand), Rand + y * (ActualHeight - 2 * Rand)); }
    protected override void Runter(Point p, bool finger, int klicks) { if (klicks == 2) { Stelle(.5, .5); return; } Rueber(p); }
    protected override void Rueber(Point p) { double x = Math.Max(0, Math.Min(1, (p.X - Rand) / Math.Max(1, ActualWidth - 2 * Rand))), y = Math.Max(0, Math.Min(1, (p.Y - Rand) / Math.Max(1, ActualHeight - 2 * Rand))); if (Math.Abs(x - .5) < .035 && Math.Abs(y - .5) < .05) x = y = .5; Stelle(x, y); }
    protected override void Hoch(Point? p) { }
    void Stelle(double x, double y) { if (Math.Abs(x - X) < 1e-6 && Math.Abs(y - Y) < 1e-6) { InvalidateVisual(); return; } X = x; Y = y; if (Geaendert != null) Geaendert(x, y); InvalidateVisual(); }

    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 60 || h < 40) return; var c = Farbe; var alles = new Rect(0, 0, w, h); var grund = F.C("#0E1A27"); d.DrawRoundedRectangle(F.Verlauf(F.Misch(grund, c, .26), F.Misch(grund, c, .07), 90), null, alles, 12, 12); d.PushClip(new RectangleGeometry(alles, 12, 12)); Bild(d, w, h, c);
        // Je näher an einer Ecke, desto heller leuchtet sie
        double[] nah = { (1 - X) * (1 - Y), X * (1 - Y), (1 - X) * Y, X * Y }; double r = 2 * Math.Max(Math.Abs(X - .5), Math.Abs(Y - .5)); for (int i = 0; i < 4; i++) { double st = nah[i] * r; if (st > .02) d.DrawEllipse(F.Zart(F.Pinsel(c), .34 * st), null, new Point(i % 2 == 0 ? 0 : w, i < 2 ? 0 : h), w * .42, h * .6); }
        var p = OrtVon(X, Y); var fein = new Pen(F.B("#26FFFFFF"), 1); d.DrawLine(fein, new Point(p.X, 0), new Point(p.X, h)); d.DrawLine(fein, new Point(0, p.Y), new Point(w, p.Y)); Welle(d, w, h, c);
        for (int i = 0; i < 4; i++) { bool re = i % 2 == 1; double gr = 13.5, br = StudioBild.Breite(Ecken[i], gr), platz = w / 2 - 16; double wx = re ? Math.Max(w / 2 + 4, w - 11 - br) : 11; F.Schreibe(d, Spr.Roh(Ecken[i]), wx, WortHoch(p, i < 2, wx, wx + Math.Min(br, platz), h), br > platz ? gr * platz / br : gr, F.Zart(F.Text, .62 + .38 * Math.Min(1, 2 * nah[i] * r)), false); }
        if (Unten != null) { double b = Math.Min(w - 30, StudioBild.Breite(Unten, 12) + 20); d.DrawRoundedRectangle(F.Sonne, null, new Rect((w - b) / 2, 5, b, 19), 9, 9); StudioBild.Passend(d, Unten, (w - b) / 2 + 10, 14.5, 12, b - 18, F.Dunkel); }
        double g = Daumen.Hat ? 14 : 11; d.DrawEllipse(F.Zart(F.Pinsel(c), .35), null, p, g + (Haelt ? 11 : 5), g + (Haelt ? 11 : 5)); d.DrawEllipse(Haelt ? F.Text : F.Pinsel(F.Misch(c, Colors.White, .55)), new Pen(F.Dunkel, 2), p, g, g); d.Pop(); }

    // Steht der Punkt auf einem Wort, macht es Platz: nach innen, gerade so weit, dass man es lesen kann
    double Weg { get { return (Daumen.Hat ? 14 : 11) + 17; } }
    public double WortHoch(Point p, bool oben, double von, double bis, double h) { double y = oben ? 14 : h - 14, dx = Math.Max(0, Math.Max(von - p.X, p.X - bis)), nah = Math.Max(0, Math.Min(1, (Weg - dx) / 12)), dy = oben ? p.Y - y : y - p.Y; if (dy >= Weg - 4) return y; nah *= Math.Min(1, (Weg - 4 - dy) / 6); double um = (dy + Weg) * nah; return oben ? y + um : y - um; }
    // Hinter allem ein ruhiges Bild je Klangart
    void Bild(DrawingContext d, double w, double h, Color c) {
        var s = new Pen(F.Zart(F.Pinsel(c), .2), 1.6); var f = F.Zart(F.Pinsel(c), .1);
        switch (Art) {
            case "bass": for (int i = 1; i < 6; i++) d.DrawEllipse(null, s, new Point(w / 2, h * 1.05), w * .13 * i, h * .24 * i); break;
            case "flaeche": for (int i = 0; i < 3; i++) { var g = new StreamGeometry(); using (var x = g.Open()) { double y = h * (.5 + .17 * i); x.BeginFigure(new Point(0, h), true, true); x.LineTo(new Point(0, y), false, false); x.BezierTo(new Point(w * .25, y - h * .3), new Point(w * (.3 + .1 * i), y + h * .25), new Point(w * .6, y), false, false); x.BezierTo(new Point(w * .8, y - h * .16), new Point(w * .9, y), new Point(w, y - h * .1), false, false); x.LineTo(new Point(w, h), false, false); } g.Freeze(); d.DrawGeometry(f, null, g); } break;
            case "lead": for (int i = 0; i < 9; i++) { double a = i * Math.PI / 16; d.DrawLine(s, new Point(0, h), new Point(Math.Cos(a) * w * 1.5, h - Math.Sin(a) * w * 1.5)); } break;
            case "zupfer": for (int i = 1; i < 8; i++) d.DrawLine(new Pen(F.Zart(F.Pinsel(c), .13 + .015 * i), .8 + .35 * i), new Point(w * i / 8, 0), new Point(w * i / 8, h)); break;
            case "glocke": for (int i = 1; i < 6; i++) d.DrawEllipse(null, s, new Point(w / 2, h / 2), w * .1 * i, h * .13 * i); break;
            case "effekt": { uint z = 77; for (int i = 0; i < 34; i++) { z = z * 1664525 + 1013904223; double x = (z >> 16) % 1000 / 1000.0; z = z * 1664525 + 1013904223; double y = (z >> 16) % 1000 / 1000.0, r = 1 + i % 4 * .7; d.DrawEllipse(F.Zart(F.Pinsel(c), .3), null, new Point(x * w, y * h), r, r); } break; }
            default: for (int i = 1; i < 6; i++) d.DrawLine(s, new Point(0, h * i / 6), new Point(w, h * i / 6)); break; } }

    // Ein Ton von links nach rechts: wie er anfängt, wie hell er ist, wie er wackelt und wie er aufhört
    static readonly Synth schlicht = new Synth().Neu((s, v) => { s.Welle = "saege"; v[Synth.Filter] = 2600; v[Synth.An] = .02; v[Synth.Ab] = 3; v[Synth.Rest] = .55; v[Synth.Aus] = .35; });
    void Welle(DrawingContext d, double w, double h, Color c) {
        var s = Mit ?? schlicht; var g = Klangdreh.Neu(null, q => { q.Hell = Math.Max(0, Hell); q.Anfang = Anfang; q.Ende = Ende; q.Wackeln = Wackeln; if (Mit != null) { q.X = X; q.Y = Y; } }); if (Mit == null && r2(X, Y) > .05) g = Klangdreh.Neu(g, q => { double oben = 1 - Y, li = 1 - X; q.Hell += 1.6 * (oben * li - .25) - .6 * Y * li; q.Ende += 1.2 * (X - .5); q.Wackeln += 1.1 * (X * Y - .25); q.Anfang += .5 * (Y - .5); });
        var v = SynthRegler.Stellung(s, g); double an = v[Synth.An], ab = v[Synth.Ab], rest = v[Synth.Rest], aus = v[Synth.Aus], tief = v[Synth.WTief], hz = v[Synth.WTakt] > .01 ? 1.6 / v[Synth.WTakt] : v[Synth.WTempo], fc = Math.Max(120, v[Synth.Filter] * Math.Pow(2, (.5 * v[Synth.KTief] + 6200 * .7 * Math.Min(0, Hell)) / 1200)), hell = Math.Max(0, Math.Min(1, Math.Log(fc / 180, 2) / 6)); if (Mit == null && Hell < 0) hell = Math.Max(0, hell + .8 * Hell); double lang = Math.Max(1.5, Math.Min(5, an * 1.4 + 1.1)), alles = lang + Math.Min(3, Math.Max(.4, aus)); bool rausch = s.Welle == "rauschen";
        int n = Math.Max(60, (int)(w / 1.6)); var l = new Point[n]; double mit = h * .5, hoch = h * .27, kreise = s.Art == "bass" ? 13 : s.Art == "glocke" ? 30 : 21; uint z = 5; for (int i = 0; i < n; i++) {
            double t = alles * i / (n - 1), e = t < lang ? (t < an ? t / an : rest + (1 - rest) * Math.Pow(10, -2 * (t - an) / ab)) : 0; if (t >= lang) { double da = lang < an ? lang / an : rest + (1 - rest) * Math.Pow(10, -2 * (lang - an) / ab); e = da * Math.Pow(10, -2 * (t - lang) / aus); } double wob = Math.Sin(2 * Math.PI * hz * t * .8) * tief, ph = 2 * Math.PI * kreise * i / n + (s.Ziel == "ton" ? 2.6 * wob : 0), y = Math.Sin(ph), sum = 1; double he = Math.Max(0, Math.Min(1, hell + (s.Ziel == "filter" ? .35 * wob : 0)));
            for (int k = 2; k <= 7; k++) { double a = Math.Pow(he, .35 * k) / k; y += a * Math.Sin(k * ph); sum += .55 * a; } if (rausch) { z = z * 1664525 + 1013904223; y = ((z >> 16) % 2000 / 1000.0 - 1) * (.4 + .6 * he); sum = 1; } if (s.Ziel == "laut") e *= 1 - .5 * tief * (1 + Math.Sin(2 * Math.PI * hz * t * .8)) * .5; l[i] = new Point(w * i / (n - 1), mit - hoch * e * y / sum); }
        var geo = new StreamGeometry(); using (var x = geo.Open()) { x.BeginFigure(l[0], false, false); x.PolyLineTo(l.Skip(1).ToList(), true, true); } geo.Freeze(); d.DrawGeometry(null, new Pen(F.Zart(F.Pinsel(c), .25), 6) { LineJoin = PenLineJoin.Round }, geo); d.DrawGeometry(null, new Pen(F.Pinsel(F.Misch(c, Colors.White, .25)), 2) { LineJoin = PenLineJoin.Round }, geo); }
    static double r2(double x, double y) { return Math.Max(Math.Abs(x - .5), Math.Abs(y - .5)) * 2; }
}
}
