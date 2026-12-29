// Das Pult neben dem Brett: Klangfeld, Drop und Sofort-Tasten, alles zum Anfassen mit mehreren Fingern zugleich. Hinter „Mehr“ steckt, was man erst später braucht
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Alles, was man am Pult anfasst: Maus (-1) und Finger gehen denselben Weg
abstract class Tastbar : FrameworkElement {
    public Func<string, bool> Lernt; public Action Angefasst; readonly HashSet<int> unten = new HashSet<int>(); public bool Unten { get { return unten.Count > 0; } }
    protected Tastbar() { Cursor = Cursors.Hand; IsManipulationEnabled = false; Stylus.SetIsPressAndHoldEnabled(this, false); }
    public abstract void Runter(int id, Point q); public virtual void Rueber(int id, Point q) { } public abstract void Hoch(int id, Point q); public virtual void Rechts(Point q) { }
    void Ab(int id, Point q) { unten.Add(id); if (Angefasst != null) Angefasst(); Runter(id, q); } void Auf(int id, Point q) { if (unten.Remove(id)) Hoch(id, q); }
    protected override HitTestResult HitTestCore(PointHitTestParameters q) { return new PointHitTestResult(this, q.HitPoint); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null) return; CaptureMouse(); Ab(-1, e.GetPosition(this)); }
    protected override void OnMouseMove(MouseEventArgs e) { if (!Program.Test && unten.Contains(-1)) Rueber(-1, e.GetPosition(this)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; Auf(-1, e.GetPosition(this)); ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Auf(-1, new Point(-1, -1)); }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice == null) Rechts(e.GetPosition(this)); }
    protected override void OnTouchDown(TouchEventArgs e) { CaptureTouch(e.TouchDevice); Ab(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; }
    protected override void OnTouchMove(TouchEventArgs e) { if (unten.Contains(e.TouchDevice.Id)) Rueber(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; }
    protected override void OnTouchUp(TouchEventArgs e) { Auf(e.TouchDevice.Id, e.GetTouchPoint(this).Position); ReleaseTouchCapture(e.TouchDevice); e.Handled = true; }
}

// Ein Feld für den Finger: links dumpf, rechts dünn, nach oben immer mehr Echo. Loslassen, und alles schnappt zurück
class Klangfeld : Tastbar {
    readonly Studio.Pult p; readonly DrawingVisual punkt = new DrawingVisual(); int wer = -99; double f, e; bool zurueck, da; public Klangfeld(Studio.Pult p) { this.p = p; ClipToBounds = true; AddVisualChild(punkt); SizeChanged += (o, x) => { da = false; }; }
    protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return punkt; }
    public override void Runter(int id, Point q) { if (Lernt != null && Lernt("feld")) return; if (wer != -99) return; wer = id; zurueck = false; Rueber(id, q); }
    public override void Rueber(int id, Point q) { if (id != wer || ActualWidth < 20) return; double x = Math.Max(0, Math.Min(1, q.X / ActualWidth)) * 2 - 1, y = 1 - Math.Max(0, Math.Min(1, q.Y / ActualHeight)); f = Math.Abs(x) < .08 ? 0 : (x - Math.Sign(x) * .08) / .92; e = Math.Max(0, (y - .3) / .7); Greife(); Punkt(q); }
    public override void Hoch(int id, Point q) { if (id != wer) return; wer = -99; zurueck = true; }
    void Greife() { p.Griff("filter", Math.Round(f, 3)); p.Griff("echo", Math.Round(e * .85, 3)); }
    void Punkt(Point q) { if (!da) { da = true; using (var d = punkt.RenderOpen()) { var s = new RadialGradientBrush(F.C("#B3FFFFFF"), F.C("#00FFFFFF")); s.Freeze(); d.DrawEllipse(s, null, new Point(), 60, 60); d.DrawEllipse(null, new Pen(F.B("#66FFFFFF"), 1.5), new Point(), 32, 32); d.DrawEllipse(Brushes.White, null, new Point(), 13, 13); } } punkt.Offset = new Vector(Math.Max(0, Math.Min(ActualWidth, q.X)), Math.Max(0, Math.Min(ActualHeight, q.Y))); punkt.Opacity = 1; }
    public void Takt(double sek) { if (!zurueck) return; double k = Math.Exp(-14 * sek); f *= k; e *= k; if (Math.Abs(f) < .02 && e < .02) { f = e = 0; zurueck = false; punkt.Opacity = 0; } Greife(); if (zurueck) { punkt.Offset = new Vector((f + 1) / 2 * ActualWidth, (1 - (e > 0 ? .3 + e * .7 : 0)) * ActualHeight); punkt.Opacity = Math.Min(1, Math.Max(Math.Abs(f), e) * 1.5); } }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 30 || h < 30) return; var r = new Rect(0, 0, w, h); d.DrawRoundedRectangle(F.Verlauf(F.C("#2F6FC4"), F.C("#E8743B"), 0), null, r, 16, 16); d.DrawRoundedRectangle(F.Verlauf(F.C("#8CB48CFF"), F.C("#E60F1C2A"), 90), null, r, 16, 16); var pu = F.B("#33FFFFFF"); int nx = (int)(w / 26), ny = (int)(h / 26);
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) d.DrawEllipse(pu, null, new Point((i + .5) * w / nx, (j + .5) * h / ny), 1.4, 1.4); d.DrawRoundedRectangle(null, new Pen(F.B("#40FFFFFF"), 1.5), new Rect(1, 1, w - 2, h - 2), 15, 15); double gr = h < 110 ? 12.5 : 14.5; F.Schreibe(d, "Echo", w / 2, 15, gr, F.Text); F.Schreibe(d, "dumpf", 12, h / 2 + (h < 90 ? 8 : 0), gr, F.Text, false); double b = StudioBild.Breite("dünn", gr); F.Schreibe(d, "dünn", w - 12 - b, h / 2 + (h < 90 ? 8 : 0), gr, F.Text, false); if (h > 130) { foreach (double r1 in new[] { 13.0, 24, 36 }) d.DrawEllipse(r1 < 14 ? F.B("#59FFFFFF") : null, new Pen(F.B(r1 < 30 ? "#59FFFFFF" : "#2EFFFFFF"), 1.5), new Point(w / 2, h / 2), r1, r1); F.Schreibe(d, "Wisch hier herum", w / 2, h - 20, 12.5, F.B("#CCFFFFFF")); } }
}

// Ein Knopf, der wirkt, solange man ihn hält
class HalteKnopf : Tastbar {
    readonly string name, symbol; string text; readonly Color c; public Action An, Aus; public Func<double> Stand; readonly DrawingVisual fuell = new DrawingVisual(), schrift = new DrawingVisual(); int gehalten, bild = -1; bool gross;
    public HalteKnopf(string name, string symbol, string text, Color c, bool gross = false) { this.name = name; this.symbol = symbol; this.text = text; this.c = c; this.gross = gross; ClipToBounds = true; AddVisualChild(fuell); AddVisualChild(schrift); SizeChanged += (o, x) => { bild = -1; Schrift(); Takt(); }; }
    protected override int VisualChildrenCount { get { return 2; } } protected override Visual GetVisualChild(int i) { return i == 0 ? fuell : schrift; }
    public bool Haelt { get { return gehalten > 0; } }
    public override void Runter(int id, Point q) { if (Lernt != null && Lernt(name)) return; Halte(true); } public override void Hoch(int id, Point q) { Halte(false); }
    public void Halte(bool ja) { if (!ja && gehalten == 0) return; gehalten = Math.Max(0, gehalten + (ja ? 1 : -1)); if (ja && gehalten == 1 && An != null) An(); if (!ja && gehalten == 0 && Aus != null) Aus(); InvalidateVisual(); Schrift(); }
    public string Text { set { if (text == value) return; text = value; Schrift(); } }
    public void Takt() { double v = Stand == null ? 0 : Stand(), w = ActualWidth, h = ActualHeight; int n = (int)(v * (w - 8)); if (n == bild || w < 20) return; bild = n; using (var d = fuell.RenderOpen()) if (n > 0) d.DrawRoundedRectangle(F.Verlauf(F.C("#FFC857"), F.C("#FFFFFF"), 0), null, new Rect(4, 4, Math.Max(16, n), h - 8), 12, 12); }
    void Schrift() { double w = ActualWidth, h = ActualHeight; if (w < 20) return; bool da = gehalten > 0; Brush f = gross || da ? F.Dunkel : F.Text; using (var d = schrift.RenderOpen()) { double gr = gross ? (h > 60 ? 24 : 19) : 14, z = symbol == null ? 0 : gross ? gr * 1.15 : 18; if (text == null) { Brett.Zeichen(d, symbol, w / 2, h / 2, z, f); return; } double b = Math.Min(w - z - 22, StudioBild.Breite(text, gr)), x = (w - b - (z > 0 ? z + 9 : 0)) / 2; if (z > 0) Brett.Zeichen(d, symbol, x + z / 2, h / 2, z, f); StudioBild.Passend(d, text, x + (z > 0 ? z + 9 : 0), h / 2, gr, w - z - 20, f); } }
    protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight; if (w < 10) return; bool da = gehalten > 0; d.DrawRoundedRectangle(gross ? F.Verlauf(F.Misch(c, Colors.White, da ? .45 : .2), c, 90) : da ? F.Pinsel(c) : (Brush)F.Hoch, da ? new Pen(Brushes.White, 3) : null, new Rect(1.5, 1.5, w - 3, h - 3), gross ? 16 : 12, gross ? 16 : 12); }
}

// Acht Tasten, die im selben Augenblick klingen. Leere laden ein, volle leuchten beim Schlag
class Sofort : Tastbar {
    readonly Studio s; readonly Studio.Pult p; readonly DrawingVisual[] glanz = Enumerable.Range(0, 8).Select(i => new DrawingVisual()).ToArray(); string bild; public Action<int> Leere; public Action<int, Point> Menue; public Func<bool> Buehne = () => false; public Func<bool> Darf = () => true; readonly Dictionary<int, KeyValuePair<int, double>> halten = new Dictionary<int, KeyValuePair<int, double>>(); double jetzt; public int Spalten = 4;
    public Sofort(Studio s) { this.s = s; p = s.P; foreach (var g in glanz) { g.Opacity = 0; AddVisualChild(g); } SizeChanged += (o, e) => { bild = null; }; }
    protected override int VisualChildrenCount { get { return glanz == null ? 0 : 8; } } protected override Visual GetVisualChild(int i) { return glanz[i]; }
    public Rect Ort(int i) { double l = 7, w = (ActualWidth - (Spalten - 1) * l) / Spalten; int ze = 8 / Spalten; double h = (ActualHeight - (ze - 1) * l) / ze; return new Rect(i % Spalten * (w + l), i / Spalten * (h + l), Math.Max(1, w), Math.Max(1, h)); }
    int Bei(Point q) { for (int i = 0; i < 8; i++) { var r = Ort(i); r.Inflate(3.5, 3.5); if (r.Contains(q)) return i; } return -1; }
    public override void Runter(int id, Point q) { int i = Bei(q); if (i < 0 || Lernt != null && Lernt("t|" + i)) return; halten[id] = new KeyValuePair<int, double>(i, jetzt); if (p.Taste(i) != null) p.Schlage(i); }
    public override void Hoch(int id, Point q) { KeyValuePair<int, double> h; if (!halten.TryGetValue(id, out h)) return; halten.Remove(id); if (Bei(q) == h.Key && p.Taste(h.Key) == null && !Buehne() && Darf()) Leere(h.Key); }
    public override void Rechts(Point q) { int i = Bei(q); if (i >= 0 && !Buehne() && Darf()) Menue(i, q); }
    public void Takt(double zeit) {
        jetzt = zeit; foreach (var h in halten.ToArray()) if (zeit - h.Value.Value > .6 && !Buehne() && Darf() && p.Taste(h.Value.Key) != null) { halten.Remove(h.Key); var r = Ort(h.Value.Key); Menue(h.Value.Key, new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); }
        if (sig != s.Version || bild == null || welle != Klangbild.Stand) { sig = s.Version; welle = Klangbild.Stand; /* im Browser kommen die Wellen erst nach und nach */ var neu = welle + "|" + string.Join("|", Enumerable.Range(0, 8).Select(i => p.Taste(i)).Select(b => b == null ? "" : b.M.Id + b.M.Mit.Fehlt + b.Fein).ToArray()) + Buehne(); if (neu != bild) { bild = neu; InvalidateVisual(); for (int i = 0; i < 8; i++) { var r = Ort(i); using (var d = glanz[i].RenderOpen()) d.DrawRoundedRectangle(F.B("#A6FFFFFF"), new Pen(Brushes.White, 3), new Rect(r.X + 1, r.Y + 1, Math.Max(1, r.Width - 2), Math.Max(1, r.Height - 2)), 12, 12); } } }
        for (int i = 0; i < 8; i++) { double t = p.TasteSeit(i), o = t < 0 || t > .45 ? 0 : 1 - t / .45; if (glanz[i].Opacity != o) glanz[i].Opacity = o; } } int sig = -1, welle = -1;
    static List<string> Umbruch(string t, double platz, int hoechstens) { var l = new List<string>(); foreach (var w in t.Split(' ')) if (l.Count > 0 && (l.Count == hoechstens || StudioBild.Breite(l[l.Count - 1] + " " + w, 11) <= platz)) l[l.Count - 1] += " " + w; else l.Add(w); return l; }
    protected override void OnRender(DrawingContext d) { if (ActualWidth < 40) return; for (int i = 0; i < 8; i++) { var r = Ort(i); var b = p.Taste(i); if (b == null) { d.DrawRoundedRectangle(F.B("#0F1C2A"), new Pen(F.B("#1D3043"), 1.2), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 12, 12); if (!Buehne()) Brett.Zeichen(d, "ph-plus-bold", r.X + r.Width / 2, r.Y + r.Height / 2, 13, F.B("#3A556F")); continue; }
            var c = StudioPakete.Farbe(b.M); if (b.M.Mit.Fehlt) c = F.Misch(c, F.cFlaeche, .6); d.DrawRoundedRectangle(F.Verlauf(F.Misch(c, F.cNacht, .42), F.Misch(c, F.cNacht, .66), 75), new Pen(F.Zart(F.Pinsel(c), .8), 1.5), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 12, 12); var hell = F.Pinsel(F.Misch(c, Colors.White, .6)); bool hoch = r.Height >= 52; double bh = hoch ? r.Height - 42 : r.Height - 26, bx = r.X + (Daumen.Hat ? 8 : 19), bb = r.Right - 8 - bx; var g = StudioBild.Noten(b.M); d.PushTransform(new MatrixTransform(bb / Math.Max(.01, b.M.Lang), 0, 0, bh, bx, r.Y + 7)); d.DrawGeometry(F.Pinsel(F.Misch(c, Colors.White, .25)), null, g); d.Pop(); var ze = Umbruch(Anzeige.Von(b.M), r.Width - 8, hoch ? 2 : 1); for (int j = 0; j < ze.Count; j++) { double br = Math.Min(r.Width - 8, StudioBild.Breite(ze[j], 11)); StudioBild.Passend(d, Spr.Roh(ze[j]), r.X + (r.Width - br) / 2, r.Bottom - 10 - (ze.Count - 1 - j) * 12.5, 11, r.Width - 8, hell); } if (!Daumen.Hat && r.Width > 40) F.Schreibe(d, Spr.Roh((i + 1).ToString()), r.X + 10, r.Y + 11, 10.5, F.Zart(hell, .6)); } }
}
}
