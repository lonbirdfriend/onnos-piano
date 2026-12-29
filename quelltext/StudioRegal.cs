// Das Regal mit allen Bausteinen: ein einziges gezeichnetes Element, das nur malt, was gerade zu sehen ist. Dazu die Lichter über den Spuren und die Aussteuerung
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
class RegalTeil { public string Titel, Schluessel, Symbol; public Color Farbe; public bool Zu, Klappbar, ZeigePaket, Dazu; public List<Muster> M = new List<Muster>(); }
partial class Regal : FrameworkElement {
    struct Ort { public Rect R; public Muster M; public RegalTeil T; } readonly List<Ort> orte = new List<Ort>(); List<RegalTeil> teile = new List<RegalTeil>(); double hoehe; public double Ab, Ziel; public bool Gross, Klein; public string Leer = "";
    public Func<Muster, bool> Liebling = m => false; public Func<Muster, double> Spielt = m => 0; public Action<Muster> Hoeren, Stern; public Action<Muster, bool> Plus; public Action<Muster, double, double> Menue; public Action<RegalTeil> Klappt; public Action<Muster, Point, double> Zieht; public Action<Muster> Losgelassen; public Action Abgebrochen;
    readonly DrawingVisual oben = new DrawingVisual(); int unter = -1, knopf = -1, griffKnopf = -1; Point? maus; Ort griff; /* beim Drücken ganz gemerkt: Die Liste wird mitten im Zug neu gefüllt, eine Nummer zeigte danach auf einen anderen Baustein */ bool zieht, balken; Point ab; double balkenAb; string obenBild = ""; public int Gemalt;
    public Regal() { ClipToBounds = true; Cursor = Cursors.Hand; AddVisualChild(oben); SizeChanged += (s, e) => { Lege(); }; }
    protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return oben; } protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    public int Zahl { get { return teile.Sum(t => t.M.Count); } } public IList<RegalTeil> Teile { get { return teile; } } double Max { get { return Math.Max(0, hoehe - ActualHeight); } }
    public void Setze(List<RegalTeil> l, bool vonOben) { double alt = orte.Count > 0 && Ab > 4 ? Vorlauf(teile) : 0; teile = l; Lege(); if (vonOben) Ab = Ziel = 0; else if (alt != 0 || Ab > 4) { double um = Vorlauf(teile) - alt; if (Ab > 4) { Ab += um; Ziel += um; } } Halte(); }
    // Höhe der wechselnden Vorschläge ganz oben: Wechseln sie, bleibt der Rest stehen
    double Vorlauf(List<RegalTeil> l) { double h = 0; foreach (var o in orte) if (o.T.Dazu) h = Math.Max(h, o.R.Bottom + 6); return h; }
    public void Lege() {
        orte.Clear(); double w = ActualWidth - 12, y = 0; if (w < 60) return; double hk = Gross ? 62 : Klein ? 38 : 44, lue = Gross ? 7 : 5; int sp = Gross ? Math.Max(2, (int)(w / 178)) : w > 420 ? 2 : 1; double b = (w - (sp - 1) * lue) / sp;
        foreach (var t in teile) { if (t.Titel != null) { orte.Add(new Ort { R = new Rect(0, y, w, 26), T = t }); y += 28; } if (t.Zu) continue; for (int i = 0; i < t.M.Count; i++) { orte.Add(new Ort { R = new Rect(i % sp * (b + lue), y + i / sp * (hk + lue), b, hk), M = t.M[i], T = t }); } y += (t.M.Count + sp - 1) / sp * (hk + lue) + 5; }
        hoehe = y + 10; Halte(); }
    void Halte() { Ziel = Math.Max(0, Math.Min(Max, Ziel)); Ab = Math.Max(0, Math.Min(Max, Ab)); InvalidateVisual(); obenBild = null; }
    int Bei(Point p) { if (p.X > ActualWidth - 11) return -1; double y = p.Y + Ab; for (int i = Erster(Ab); i < orte.Count; i++) { if (orte[i].R.Y > y) break; if (orte[i].R.Contains(new Point(p.X, y))) return i; } return -1; }
    int Erster(double y) { int a = 0, b = orte.Count; while (a < b) { int c = (a + b) / 2; if (orte[c].R.Bottom < y) a = c + 1; else b = c; } return Math.Max(0, a - 6); }
    int KnopfBei(int i, Point p) { if (i < 0 || orte[i].M == null) return -1; double r = orte[i].R.Right - p.X, y = p.Y + Ab - orte[i].R.Y; if (Gross && y < 30) return -1; if (Daumen.Da) return r < Math.Min(Daumen.Mass(32, 34), Math.Max(32, orte[i].R.Width * .4)) ? 0 : -1; return r < 4 ? 0 : r < 32 ? 0 : r < 60 ? 1 : -1; } // 0 Plus, 1 Stern. Den Stern sieht man nur unter der Maus, mit dem Finger steht er im Menü
    static bool Gleich(Ort a, Ort b) { return a.M == null || b.M == null ? a.M == b.M && a.T.Schluessel == b.T.Schluessel : a.M.Id == b.M.Id && a.T.Dazu == b.T.Dazu; }
    static readonly Brush matt = F.B("#4D0B1420"), fest = F.B("#FF0B1420"), schwarz = F.B("#B00B1420");
    static void Zeichen(DrawingContext d, string n, double x, double y, double gr, Brush b) { var g = F.Form(n); var r = g.Bounds; if (r.IsEmpty) return; double f = gr / Math.Max(r.Width, r.Height); d.PushTransform(new MatrixTransform(f, 0, 0, f, x - (r.X + r.Width / 2) * f, y - (r.Y + r.Height / 2) * f)); d.DrawGeometry(b, null, g); d.Pop(); }
    double KnopfY(Rect r) { return Gross ? r.Bottom - 16 : r.Y + r.Height / 2; }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; Gemalt = 0; if (w < 60 || h < 20) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); if (teile.All(t => t.M.Count == 0)) { var z = Spr.T(Leer).Split('\n'); for (int i = 0; i < z.Length; i++) F.Schreibe(d, Spr.Roh(z[i]), w / 2, Math.Min(h / 2, 70) + (i - (z.Length - 1) / 2.0) * 21, 14, F.Text2); }
        for (int i = Erster(Ab); i < orte.Count; i++) { var o = orte[i]; var r = o.R; r.Y -= Ab; if (r.Y > h) break; if (r.Bottom < 0) continue; Gemalt++;
            if (o.M == null) { d.DrawEllipse(F.Pinsel(o.T.Farbe), null, new Point(8, r.Y + 13), 4.5, 4.5); F.Schreibe(d, o.T.Titel, 19, r.Y + 13, 13.5, F.Text2, false); if (o.T.Klappbar) Zeichen(d, o.T.Zu ? "ph-caret-right-bold" : "st-runter", w - 24, r.Y + 13, o.T.Zu ? 11 : 13, F.Text2); else F.Schreibe(d, o.T.M.Count.ToString(), w - 24, r.Y + 13, 12, F.Grau); continue; }
            var m = o.M; var c = StudioPakete.Farbe(m); double rechts = Gross ? 8 : 60; d.PushTransform(new TranslateTransform(r.X, r.Y)); d.DrawDrawing(Kachel(m, c, r.Width, r.Height, rechts)); d.Pop(); bool lieb = Liebling(m); double ky = KnopfY(r); if (lieb) Zeichen(d, "ph-star-fill", r.Right - 46, ky, 14, schwarz); if (!Gross) Zeichen(d, "ph-plus-bold", r.Right - 18, ky, 13, F.Dunkel);
            if (o.T.ZeigePaket && m.Paket != null) Zeichen(d, m.Paket.Symbol, Gross ? r.X + 16 : r.Right - 70, Gross ? r.Bottom - 15 : ky, 15, schwarz); }
        if (Max > 1) { double bh = Math.Max(24, h * h / hoehe), by = Ab / Max * (h - bh); d.DrawRoundedRectangle(balken ? F.B("#4A657E") : F.B("#2C4358"), null, new Rect(w - 7, by, 6, bh), 3, 3); if (Ab < Max - 4) { var g = F.C("#0F1A28"); d.DrawRectangle(F.Verlauf(Color.FromArgb(0, g.R, g.G, g.B), g, 90), null, new Rect(0, h - 26, w - 11, 26)); } } }
    // Fertig gemalte Kacheln bleiben liegen, beim Rollen wird nur verschoben
    readonly Dictionary<string, Drawing> fertig = new Dictionary<string, Drawing>(); int fertigStand = -1;
    Drawing Kachel(Muster m, Color c, double w, double h, double rechts) {
        if (fertigStand != Klangbild.Stand || fertig.Count > 900) { fertig.Clear(); fertigStand = Klangbild.Stand; } var k = m.Id + "|" + m.Lang + "|" + w + "|" + h + "|" + m.Mit.Fehlt; Drawing g; if (fertig.TryGetValue(k, out g)) return g;
        var n = new DrawingGroup(); using (var d = n.Open()) StudioBild.Block(d, new Rect(0, 0, w, h), m, c, (w - rechts - 14) / m.Lang, m.Lang, Anzeige.Von(m), m.Mit.Fehlt, 1, 8); if (n.CanFreeze) n.Freeze(); return fertig[k] = n; }
    // Jedes Bild: weich rollen, und nur die Ebene darüber neu malen (Rahmen unter der Maus, laufender Baustein)
    public void Takt(double puls) {
        unter = zieht ? orte.FindIndex(x => Gleich(x, griff)) : maus == null ? -1 : Bei(maus.Value); knopf = zieht || unter < 0 ? -1 : KnopfBei(unter, maus.Value);
        if (Math.Abs(Ziel - Ab) > .4) { Ab += (Ziel - Ab) * .32; InvalidateVisual(); obenBild = null; } else if (Ab != Ziel) { Ab = Ziel; InvalidateVisual(); obenBild = null; } int laeuft = -1; double st = 0; for (int i = Erster(Ab); i < orte.Count && orte[i].R.Y < Ab + ActualHeight; i++) if (orte[i].M != null && (st = Spielt(orte[i].M)) > 0) { laeuft = i; break; }
        var bild = unter + "|" + knopf + "|" + laeuft + "|" + (laeuft < 0 ? "" : st.ToString("0.000") + puls.ToString("0.0")); if (bild == obenBild) return; obenBild = bild; using (var d = oben.RenderOpen()) {
            if (unter >= 0 && unter < orte.Count) { var o = orte[unter]; var r = o.R; r.Y -= Ab; if (o.M == null) { if (o.T.Klappbar) d.DrawRoundedRectangle(F.B("#14FFFFFF"), null, r, 7, 7); } else { d.DrawRoundedRectangle(null, new Pen(F.B("#8CFFFFFF"), 1.5), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 8, 8); double ky = KnopfY(r); d.DrawEllipse(knopf == 1 ? fest : matt, null, new Point(r.Right - 46, ky), 12, 12); Zeichen(d, Liebling(o.M) ? "ph-star-fill" : "ph-star-bold", r.Right - 46, ky, 13, F.Sonne); d.DrawEllipse(knopf == 0 ? fest : matt, null, new Point(r.Right - 18, ky), 12, 12); Zeichen(d, "ph-plus-bold", r.Right - 18, ky, 12, F.Text); } }
            if (laeuft >= 0) { var r = orte[laeuft].R; r.Y -= Ab; d.DrawRoundedRectangle(F.Zart(F.Text, .10 + .16 * puls), new Pen(F.Text, 2.5), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 8, 8); d.DrawRoundedRectangle(F.Text, null, new Rect(r.X + 5, r.Bottom - 6, Math.Max(3, (r.Width - 10) * Math.Min(1, st)), 3.5), 1.5, 1.5); } } }
    // ---------- Maus. Mit Punkten statt Ereignissen, damit der Selbsttest dieselben Wege geht ----------
    public Point Mitte(Muster m) { foreach (var o in orte) if (o.M != null && o.M.Id == m.Id) return new Point(o.R.X + 40, o.R.Y - Ab + o.R.Height / 2); return new Point(-1, -1); }
    public void ZeigeMuster(Muster m) { foreach (var o in orte) if (o.M != null && o.M.Id == m.Id) { Ab = Ziel = Math.Max(0, o.R.Y - 60); Halte(); return; } }
    public void Runter(Point p) { ab = p; if (p.X > ActualWidth - 11 && Max > 1) { balken = true; balkenAb = Ab; double bh = Math.Max(24, ActualHeight * ActualHeight / hoehe), by = Ab / Max * (ActualHeight - bh); if (p.Y < by || p.Y > by + bh) { Ziel = Ab = balkenAb = Math.Max(0, Math.Min(Max, (p.Y - bh / 2) / (ActualHeight - bh) * Max)); } InvalidateVisual(); return; } int i = Bei(p); griff = i < 0 ? new Ort() : orte[i]; griffKnopf = KnopfBei(i, p); zieht = false; }
    public void Rueber(Point p, Func<Point> imFenster) {
        if (balken) { double bh = Math.Max(24, ActualHeight * ActualHeight / hoehe); Ab = Ziel = Math.Max(0, Math.Min(Max, balkenAb + (p.Y - ab.Y) / Math.Max(1, ActualHeight - bh) * Max)); InvalidateVisual(); return; }
        if (griff.M != null) { if (!zieht && (p - ab).Length > 5 && (griffKnopf < 0 || Daumen.Da)) zieht = true; if (zieht) Zieht(griff.M, imFenster(), Math.Min(ab.X - griff.R.X, 60)); return; } maus = p; }
    public void Hoch(Point p) { if (balken) { balken = false; InvalidateVisual(); return; } var o = griff; griff = new Ort(); if (o.T == null) return; if (zieht) { zieht = false; Losgelassen(o.M); return; } int i = Bei(p); if (i < 0 || !Gleich(orte[i], o)) return; if (o.M == null) { if (o.T.Klappbar) Klappt(o.T); return; } int k = KnopfBei(i, p); if (k == 0) Plus(o.M, o.T.Dazu); else if (k == 1) { Stern(o.M); obenBild = null; InvalidateVisual(); } else Hoeren(o.M); }
    public void Rolle(double um) { Ziel = Math.Max(0, Math.Min(Max, Ziel + um)); if (Program.Test) { Ab = Ziel; InvalidateVisual(); } }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Runter(e.GetPosition(this)); CaptureMouse(); }
    protected override void OnMouseMove(MouseEventArgs e) { if (!Program.Test) Rueber(e.GetPosition(this), () => e.GetPosition((IInputElement)Window.GetWindow(this).Content)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { bool hatte = IsMouseCaptured; var p = e.GetPosition(this); lostOk = true; ReleaseMouseCapture(); lostOk = false; if (hatte) Hoch(p); } bool lostOk;
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (lostOk) return; bool z = zieht; zieht = balken = false; griff = new Ort(); if (z) Abgebrochen(); }
    protected override void OnMouseLeave(MouseEventArgs e) { maus = null; }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { Rolle(-e.Delta * .8); e.Handled = true; }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { var p = e.GetPosition(this); int i = Bei(p); e.Handled = true; if (i >= 0 && orte[i].M != null && Menue != null) Menue(orte[i].M, p.X, p.Y); }
}

// Liegt durchsichtig über dem Zeitstrahl: Jeder Ton lässt seine Spur aufleuchten, auf dem Abspielstrich tanzen Lichtpunkte
class StudioLichter : FrameworkElement {
    readonly Studio s; readonly Zeitstrahl z; bool leer = true; static readonly Dictionary<Color, Brush> schein = new Dictionary<Color, Brush>(); public int Bilder; readonly DrawingVisual v = new DrawingVisual();
    public StudioLichter(Studio s, Zeitstrahl z) { this.s = s; this.z = z; IsHitTestVisible = false; ClipToBounds = true; AddVisualChild(v); }
    protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return v; }
    static Brush Schein(Color c) { Brush b; if (schein.TryGetValue(c, out b)) return b; var g = new RadialGradientBrush(Color.FromArgb(210, c.R, c.G, c.B), Color.FromArgb(0, c.R, c.G, c.B)); g.Freeze(); return schein[c] = g; }
    public void Takt() {
        if (!s.Spielt || s.Wartet || z.ActualWidth < 100) { if (!leer) { leer = true; using (v.RenderOpen()) { } } return; } leer = false; Bilder++; double p = s.Pos, k = z.Kopf, zh = z.Zeile, top = Zeitstrahl.Lineal + Zeitstrahl.Akkordzeile, x = k + (p - z.Ab) * z.Schlag; bool da = x >= k - 1 && x <= z.ActualWidth; using (var d = v.RenderOpen()) {
            for (int i = 0; i < s.Spuren.Count; i++) { double l = s.Licht(i); if (l < .03 || z.Oben(i) < top - 1 || z.Oben(i) >= top + z.Spurhoehe - 1) continue; Baustein b = null; foreach (var q in s.Bausteine) if (q.Spur == i && p >= q.Start && p < q.Ende + .3) { b = q; break; } if (b == null) continue; var c = StudioPakete.Farbe(b.M, b.M.IstKlang ? null : s.Klingt(b)); double y = z.Oben(i), m = Math.Min(38, zh - 8), stark = Math.Min(1, l);
                d.DrawRoundedRectangle(F.Zart(Brushes.White, Math.Round(.55 * stark, 2)), null, new Rect(5, y + (zh - m) / 2, m, m), m * .28, m * .28); double h = (zh - 10) * stark; d.DrawRoundedRectangle(F.Pinsel(c), null, new Rect(k - 9, y + zh - 5 - h, 3, h), 1.5, 1.5);
                if (!da) continue; var r = z.Ort(b); double li = Math.Max(k, r.X), re = Math.Min(z.ActualWidth, r.Right); if (re > li + 2) d.DrawRoundedRectangle(F.Zart(Brushes.White, Math.Round(.26 * stark, 2)), null, new Rect(li, r.Y, re - li, r.Height), 8, 8); double g = (zh * .32 + 7) * (.5 + .7 * stark); d.PushClip(F.Kasten(new Rect(k, 0, Math.Max(1, z.ActualWidth - k), z.ActualHeight))); d.DrawEllipse(Schein(F.Misch(c, Colors.White, .35)), null, new Point(x, y + zh / 2), g * 1.5, g); d.DrawEllipse(Brushes.White, null, new Point(x, y + zh / 2), 1.6 + 2.6 * stark, 1.6 + 2.6 * stark); d.Pop(); } } }
}

// Aussteuerung in zwei Reihen Lämpchen, links und rechts. Der höchste Wert bleibt kurz stehen
class Aussteuerung : FrameworkElement {
    double l, r, hl, hr; string bild; public Aussteuerung() { Height = 22; Width = 96; }
    public void Takt(double sek, bool an) { float a = 0, b = 0; if (an) Pegelmesser.Lies(out a, out b); Setze(a, b, sek); }
    public void Setze(double a, double b, double sek) { l = Math.Max(a, l - sek * 1.6); r = Math.Max(b, r - sek * 1.6); hl = Math.Max(l, hl - sek * .35); hr = Math.Max(r, hr - sek * .35); int n = 14; var s = Lampen(l, n) + "|" + Lampen(r, n) + "|" + Lampen(hl, n) + "|" + Lampen(hr, n); if (s == bild) return; bild = s; InvalidateVisual(); }
    static int Lampen(double v, int n) { return v < .004 ? 0 : (int)Math.Max(0, Math.Min(n, Math.Round(n * (1 + 20 * Math.Log10(v) / 42)))); }
    protected override void OnRender(DrawingContext d) { int n = 14; double b = ActualWidth / n; for (int k = 0; k < 2; k++) { int an = Lampen(k == 0 ? l : r, n), h = Lampen(k == 0 ? hl : hr, n); for (int i = 0; i < n; i++) { var c = i < n - 4 ? F.C("#6FD08C") : i < n - 1 ? F.C("#FFC857") : F.C("#FF5D6C"); bool ja = i < an || i == h - 1; d.DrawRoundedRectangle(ja ? F.Pinsel(c) : F.B("#1B2C3E"), null, new Rect(i * b, k * 11 + 1, b - 2, 8), 2, 2); } } }
}
}
