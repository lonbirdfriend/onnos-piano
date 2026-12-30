// Gezeichnete Bedienelemente: Klaviatur, fallende Noten, Notenzeile, Looper-Ring und Spurbild
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Klaviatur : FrameworkElement {
    public Action<int, int> An; public Action<int> Aus; public bool Namen = true;
    public HashSet<int> Unten = new HashSet<int>(); public Dictionary<int, Brush> Ziele = new Dictionary<int, Brush>(); public Dictionary<int, DateTime> Falsch = new Dictionary<int, DateTime>();
    public Func<int, string> Buchstabe; public Brush[] Leise; public Func<Dictionary<int, int>> Gerutscht; // Leise: Tasten der gewählten Tonleiter, siehe StudioTonart.cs
    readonly Dictionary<int, int> zeiger = new Dictionary<int, int>();
    public Klaviatur() { Cursor = Cursors.Hand; ClipToBounds = true; IsManipulationEnabled = false; Stylus.SetIsPressAndHoldEnabled(this, false); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    int Bei(Point p) {
        for (int m = Math.Max(0, Ton.Von); m <= Math.Min(127, Ton.Bis); m++) if (Ton.Schwarz(m) && F.Taste(m, ActualWidth, ActualHeight).Contains(p)) return m;
        for (int m = Math.Max(0, Ton.Von); m <= Math.Min(127, Ton.Bis); m++) if (!Ton.Schwarz(m) && F.Taste(m, ActualWidth, ActualHeight).Contains(new Point(p.X, 1))) return m; return -1; }
    void Setze(int id, Point p) { int m = Bei(p), alt; if (zeiger.TryGetValue(id, out alt)) { if (alt == m) return; Aus(alt); zeiger.Remove(id); } if (m >= 0) { zeiger[id] = m; An(m, 60 + (int)(50 * Math.Max(0, Math.Min(1, p.Y / ActualHeight)))); } }
    void Loese(int id) { int m; if (zeiger.TryGetValue(id, out m)) { zeiger.Remove(id); Aus(m); } }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (e.StylusDevice != null) return; var p = e.GetPosition(this); /* vor dem Fangen, danach fragt WPF den Zeiger neu ab */ CaptureMouse(); Setze(-1, p); }
    protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured && zeiger.ContainsKey(-1)) Setze(-1, e.GetPosition(this)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Loese(-1); ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Loese(-1); }
    protected override void OnTouchDown(TouchEventArgs e) { CaptureTouch(e.TouchDevice); Setze(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; }
    protected override void OnTouchMove(TouchEventArgs e) { if (zeiger.ContainsKey(e.TouchDevice.Id)) Setze(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; }
    protected override void OnTouchUp(TouchEventArgs e) { Loese(e.TouchDevice.Id); ReleaseTouchCapture(e.TouchDevice); e.Handled = true; }
    static readonly Brush weiss = F.Verlauf(F.C("#E9EEF2"), F.C("#FFFFFF"), 90), schwarz = F.Verlauf(F.C("#0D1722"), F.C("#26384A"), 90), schatten = F.Verlauf(F.C("#59000000"), F.C("#00000000"), 90), leer = F.B("#1A2A3A"), glanz = F.B("#22FFFFFF"), name = F.B("#5C6E7E");
    public Color Farbe = F.C("#FF7A59"); // Farbe gedrückter Tasten, richtet sich nach dem Instrument
    // Beim Abspielen in jedem Bild gefragt: neu malen nur, wenn sich eine Taste geändert hat
    string gemalt = ""; string Stand_() { var s = new System.Text.StringBuilder(); var jetzt = DateTime.Now; s.Append(Ton.Von).Append(' ').Append(Ton.Breit).Append(' ').Append(Ton.Links).Append(Namen).Append(Farbe); foreach (var x in Ziele.OrderBy(x => x.Key)) s.Append('z').Append(x.Key).Append(x.Value); foreach (var x in Unten.OrderBy(x => x)) s.Append('u').Append(x); foreach (var x in Falsch) if (x.Value > jetzt) s.Append('f').Append(x.Key); return s.ToString(); }
    public void Frisch() { if (Stand_() != gemalt) InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) {
        gemalt = Stand_(); double w = ActualWidth, h = ActualHeight; if (w < 1) return; var jetzt = DateTime.Now; var ru = Gerutscht == null ? null : Gerutscht(); if (ru != null && ru.Count == 0) ru = null; var le = Leise; d.DrawRectangle(F.Nacht, null, new Rect(0, 0, w, h));
        foreach (bool s in new[] { false, true }) {
            for (int m = Ton.MalVon; m <= Ton.MalBis; m++) {
                if (Ton.Schwarz(m) != s) continue; var r = F.Taste(m, w, h); bool da = m >= 0 && m <= 127 && !Ton.Dunkel(m); Brush z; Ziele.TryGetValue(m, out z); DateTime bis; bool rot = Falsch.TryGetValue(m, out bis) && bis > jetzt, unten = Unten.Contains(m), weg = unten && ru != null && ru.ContainsKey(m); if (ru != null && ru.ContainsValue(m)) { unten = true; weg = false; } double rund = Math.Min(8, r.Width * .16);
                r = new Rect(r.X + (s ? 0 : 1), -rund, Math.Max(1, r.Width - (s ? 0 : 2)), r.Height + rund - (s ? 0 : 3) + (unten && !s ? 3 : 0)); var farbe = rot ? F.Falsch : weg ? F.Grau : unten ? z ?? F.Pinsel(Farbe) : null;
                d.DrawRoundedRectangle(farbe ?? (!da ? leer : s ? schwarz : weiss), null, r, rund, rund);
                if (z != null && farbe == null) { d.DrawRoundedRectangle(F.Zart(z, s ? .9 : .6), null, r, rund, rund); }
                if (z == null && farbe == null && le != null && da && le[m] != null) d.DrawRoundedRectangle(F.Zart(le[m], s ? .75 : .38), null, r, rund, rund);
                if (s && da && farbe == null) d.DrawRoundedRectangle(glanz, null, new Rect(r.X + r.Width * .16, 0, r.Width * .68, r.Height - rund - h * .07), rund * .6, rund * .6);
                if (!s && da && (Namen || z != null) && (r.Width > 15 || z != null || m % 12 == 0)) F.Schreibe(d, Ton.Name(m), r.X + r.Width / 2, h - 22, Math.Max(8, Math.Min(17, r.Width * .4)), farbe != null || z != null ? F.Dunkel : name);
                if (!s && m == 60) d.DrawEllipse(farbe != null ? F.Dunkel : F.Akzent, null, new Point(r.X + r.Width / 2, h - (Buchstabe == null ? 41 : 60)), 3, 3); // Punkt am mittleren C
                if (Buchstabe != null && da) BuchstabeMalen(d, m, r, h, farbe != null || z != null);
            }
            if (!s) d.DrawRectangle(schatten, null, new Rect(0, 0, w, 12));
        }
        d.DrawRectangle(F.Pinsel(F.Misch(Farbe, F.cNacht, .35)), null, new Rect(0, 0, w, 3)); // Filzstreifen
        if (Ton.GanzVon < Ton.Von || Ton.GanzBis > Ton.Bis) Ueberblick(d, w);
    }
}

partial class Fall : FrameworkElement {
    public Lied Lied; public double T; public bool Zuhoeren, Namen = true, Treffer; static readonly Brush fussHell = F.B("#F2FFFFFF"), fussZart = F.B("#59FFFFFF");
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; d.DrawRectangle(F.B("#0F1B28"), null, new Rect(0, 0, w, h)); if (Lied == null || h < 2) return;
        double sicht = Math.Max(1.6, Math.Min(Math.Max(3.5, Lied.Schlag * Lied.Takt * 2), h / 55)); /* ist wenig Platz, lieber weniger Zukunft als gestauchte Balken */ Func<double, double> y = t => h - (t - T) / sicht * h; d.PushClip(F.Kasten(new Rect(0, 0, w, h)));
        for (int m = Ton.MalVon; m <= Ton.MalBis; m++) if (m % 12 == 0) d.DrawRectangle(F.B("#14FFFFFF"), null, new Rect(F.Taste(m, w, h).X, 0, 1, h));
        foreach (var n in Lied.Noten) {
            if (n.T > T + sicht) break; if (n.Hand == 'x' || n.T + n.D < T) continue; if (n.M < Ton.MalVon || n.M > Ton.MalBis) { Daneben(d, n, w, y(n.T), Math.Max(10, n.D / sicht * h - 3)); continue; }
            var k = F.Taste(n.M, w, h); double hoch = Math.Max(10, n.D / sicht * h - 3); if (n.Danach > 0) { double platz = (n.Danach - n.T) / sicht * h; hoch = Math.Max(4, Math.Min(hoch, platz - Math.Max(5, Math.Min(14, platz * .3)))); } double oben = y(n.T) - hoch; bool blass = !n.Mein && !Zuhoeren || n.Ueber;
            var f = n.Ok ? Treffer ? Fenster.UrteilFarbe(Fenster.Urteil(n.Abstand)) : F.Gut : n.Vorbei ? F.Grau : F.Hand(n.Hand); d.DrawRoundedRectangle(blass ? F.Zart(f, .35) : f, null, new Rect(k.X + 2, oben, Math.Max(2, k.Width - 4), hoch), 6, 6);
            // Der helle Fuß ist der Anschlag: Jeder davon heißt neu drücken, auch wenn zwei Balken dicht aufeinander folgen
            if (hoch > 8 && !n.Vorbei) { double fuss = Math.Min(5, hoch * .35); d.DrawRoundedRectangle(blass ? fussZart : fussHell, null, new Rect(k.X + 4, y(n.T) - fuss - 1.5, Math.Max(1, k.Width - 8), fuss), fuss / 2, fuss / 2); }
            if (Namen && hoch > 26) F.Schreibe(d, Notenblatt.NameIn(n.M, Lied.Takte[Math.Max(0, Lied.TaktBei(n.B))].Vz), k.X + k.Width / 2, Math.Min(h - 17, oben + hoch - 17), Math.Max(8, Math.Min(16, k.Width * .5)), blass ? F.Zart(F.Dunkel, .35) : F.Dunkel);
            if (Treffer && n.Ok && n.Gehalten > 0 && n.Gehalten < .6 && n.L > .9) { double ab = Math.Max(0, Math.Min(1, n.Gehalten)); d.DrawRoundedRectangle(F.B("#A00F1B28"), null, new Rect(k.X + 2, oben, Math.Max(2, k.Width - 4), hoch * (1 - ab)), 6, 6); }
        }
        // Kurz nach dem Anschlag: wie genau, und wenn nicht, in welche Richtung
        if (Treffer) foreach (var n in Lied.Noten) { if (n.T > T + .4) break; if (!n.Mein || !n.Ok && !n.Vorbei || T - n.T > .9 || n.M < Ton.MalVon || n.M > Ton.MalBis) continue; double seit = T - n.T - (n.Ok ? n.Abstand : .3); if (seit < 0 || seit > .55) continue; var u = n.Ok ? Fenster.Urteil(n.Abstand) : "Verpasst"; var ks = F.Taste(n.M, w, h); var wort = u == "Perfekt" ? "Perfekt" : !n.Ok ? "Verpasst" : n.Abstand < 0 ? "etwas früh" : "etwas spät"; double px = Math.Max(52, Math.Min(w - 52, ks.X + ks.Width / 2)), py = Math.Max(16, h - 26 - seit * 40); d.PushOpacity(seit < .3 ? 1 : Math.Max(0, 1 - (seit - .3) / .25)); d.DrawRoundedRectangle(F.B("#F00F1B28"), null, new Rect(px - 46, py - 13, 92, 26), 13, 13); F.Schreibe(d, wort, px, py, 15, Fenster.UrteilFarbe(u)); d.Pop(); }
        d.Pop();
    }
}

// Eine einzelne Note groß im System, für den Notentrainer
class Notenzeile : FrameworkElement {
    public int M = 60, Vz; public bool Bass; public Notenzeile() { Width = 440; Height = 230; }
    protected override void OnRender(DrawingContext d) {
        const double sp = 18; d.DrawRoundedRectangle(F.B("#FBFAF6"), null, new Rect(0, 0, 440, 230), 14, 14); double y0 = 79; var tinte = F.B("#1B2733"); var linie = new Pen(F.B("#77848F"), 1.8); for (int i = 0; i < 5; i++) d.DrawLine(linie, new Point(28, y0 + i * sp), new Point(412, y0 + i * sp));
        Gl.Male(d, Bass ? 0xE062 : 0xE050, 40, y0 + (Bass ? 1 : 3) * sp, sp, tinte); int stufe, z; Notenblatt.Schreibweise(M, Vz > 0 ? 5 : Vz < 0 ? -5 : 0, out stufe, out z); double h = Notenblatt.Lage(stufe, Bass), x = 236, br = Gl.Breite(0xE0A4) * sp; var hilf = new Pen(tinte, 2.6);
        for (double q = -1; q >= h - .01; q--) d.DrawLine(hilf, new Point(x - 9, y0 + q * sp), new Point(x + br + 9, y0 + q * sp)); for (double q = 5; q <= h + .01; q++) d.DrawLine(hilf, new Point(x - 9, y0 + q * sp), new Point(x + br + 9, y0 + q * sp));
        if (z != 0) Gl.Male(d, z > 0 ? 0xE262 : 0xE260, x - 27, y0 + h * sp, sp, tinte); Gl.Male(d, 0xE0A4, x, y0 + h * sp, sp, tinte); bool hoch = h > 2; d.DrawLine(new Pen(tinte, 2.4), new Point(hoch ? x + br - 1.2 : x + 1.2, y0 + h * sp), new Point(hoch ? x + br - 1.2 : x + 1.2, y0 + (hoch ? Math.Min(h - 3.4, 2) : Math.Max(h + 3.4, 2)) * sp)); }
}

// Der Loop als Kreis: je Spur ein Ring, je Ton ein Bogen, der Zeiger läuft herum
class LoopRing : FrameworkElement {
    readonly Looper l; DrawingGroup bild; int stand = -1; double groesse, gelocht; public double Loch = .36; // Anteil der Mitte, der frei bleibt
    public LoopRing(Looper l) { this.l = l; IsHitTestVisible = false; }
    static Point P(double m, double r, double x) { double a = (x - .25) * 2 * Math.PI; return new Point(m + r * Math.Cos(a), m + r * Math.Sin(a)); }
    static void Bogen(DrawingContext d, Pen s, double m, double r, double von, double lang) {
        if (lang >= .999) { d.DrawEllipse(null, s, new Point(m, m), r, r); return; } var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(P(m, r, von), false, false); c.ArcTo(P(m, r, von + lang), new Size(r, r), 0, lang > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); d.DrawGeometry(null, s, g); }
    static Pen Stift(Brush b, double dicke) { var p = new Pen(b, dicke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }
    protected override void OnRender(DrawingContext d) {
        double g = Math.Min(ActualWidth, ActualHeight), m = g / 2; if (g < 4) return; var spuren = l.Spuren; double innen = m * Loch, breite = (m * .94 - innen) / Looper.MaxSpuren;
        if (l.Version != stand || g != groesse || Loch != gelocht || bild == null) {
            stand = l.Version; groesse = g; gelocht = Loch; bild = new DrawingGroup(); using (var c = bild.Open()) for (int i = 0; i < Looper.MaxSpuren; i++) {
                double r = innen + breite * (i + .5); bool da = i < spuren.Count; c.DrawEllipse(null, new Pen(da ? F.Hoch : Brushes.Transparent, Math.Max(1, breite * .62)), new Point(m, m), r, r); if (!da) { c.DrawEllipse(null, new Pen(F.B("#34495E"), 1), new Point(m, m), r, r); continue; } if (l.Laenge <= 0) continue;
                var f = F.Gruppe(spuren[i].Mit.Gruppe); var st = Stift(F.Pinsel(spuren[i].Stumm ? F.Misch(f, F.cFlaeche, .72) : f), Math.Max(1.5, breite * .5)); foreach (var n in l.Noten(spuren[i])) Bogen(c, st, m, r, n.T / l.Laenge, Math.Max(.004, Math.Min(.98, n.D / l.Laenge) - breite * .5 / (2 * Math.PI * r)));
            } bild.Freeze();
        }
        d.DrawDrawing(bild); if (l.Laenge > 0) for (int i = 0; i < l.Takte && l.Takte <= 16; i++) d.DrawLine(new Pen(F.B("#4A627A"), 1.5), P(m, m * .955, i / (double)l.Takte), P(m, m, i / (double)l.Takte));
        if (l.Spielt) { double x = l.Phase; Bogen(d, Stift(F.Text, Math.Max(1.5, g * .006)), m, m * .975, 0, Math.Max(.001, x)); d.DrawLine(Stift(F.Text, Math.Max(1.5, g * .008)), P(m, innen, x), P(m, m * .975, x)); }
    }
}

// Eine Spur als kleine Notenrolle mit Laufstrich
class SpurBild : FrameworkElement {
    readonly Looper l; readonly Spur s; DrawingGroup bild; int stand = -1; Size groesse;
    public SpurBild(Looper l, Spur s) { this.l = l; this.s = s; IsHitTestVisible = false; ClipToBounds = true; }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 4) return;
        if (l.Version != stand || groesse != RenderSize) {
            stand = l.Version; groesse = RenderSize; bild = new DrawingGroup(); var no = l.Noten(s); using (var c = bild.Open()) {
                c.DrawRoundedRectangle(F.B("#0F1B28"), null, new Rect(0, 0, w, h), 10, 10); if (l.Laenge > 0) {
                    for (int i = 1; i < l.Laenge && l.Takte <= 16; i++) c.DrawRectangle(i % 4 == 0 ? F.B("#3E566D") : F.B("#1E3042"), null, new Rect(i * w / l.Laenge, 0, 1, h));
                    if (no.Count > 0) { int lo = no.Min(n => n.M), hi = Math.Max(lo + 7, no.Max(n => n.M)); double z = (h - 12) / (hi - lo + 1); var f = F.Gruppe(s.Mit.Gruppe); var b = F.Pinsel(s.Stumm ? F.Misch(f, F.cFlaeche, .7) : f); foreach (var n in no) c.DrawRoundedRectangle(b, null, new Rect(n.T / l.Laenge * w, 6 + (hi - n.M) * z, Math.Max(3, Math.Min(w - n.T / l.Laenge * w, n.D / l.Laenge * w - 1)), Math.Max(5, z - 1)), 2.5, 2.5); } } } bild.Freeze(); }
        d.DrawDrawing(bild); if (l.Spielt) d.DrawRectangle(F.Text, null, new Rect(l.Phase * w, 0, 2, h));
    }
}
}
