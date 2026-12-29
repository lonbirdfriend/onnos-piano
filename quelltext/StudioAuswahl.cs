// Zeitstrahl, zweiter Teil: mehrere Bausteine auf einmal, Lautstärkeverläufe, rechte Maustaste und die kleinen Zeichen auf den Bausteinen
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Zeitstrahl {
    // zug, Fortsetzung: 7 Rahmen aufziehen, 8 mehrere verschieben, 9 Punkt im Verlauf ziehen
    public readonly HashSet<Baustein> Auswahl = new HashSet<Baustein>(); // leer oder mindestens zwei
    public Action<Point> Menue; public bool Kurven; public Action KurvenGewechselt; bool strgKlick, gruppeZieht, ueberKurve; Point rahmen; double gruppeT, gruppeMin; int gruppeS, kurveSpur = -1, punkt = -1; internal bool TestStrg;
    bool Strg { get { return TestStrg || (Keyboard.Modifiers & ModifierKeys.Control) != 0; } } double KnopfLinks { get { return Kopf - 44; } }
    public List<Baustein> Alle { get { return Auswahl.Count > 1 ? s.Bausteine.Where(Auswahl.Contains).ToList() : Gewaehlt != null ? new List<Baustein> { Gewaehlt } : new List<Baustein>(); } }
    public Baustein Unter(Point p) { return Bei(p); } public double Zeit(Point p) { return B(p.X); } public int Spur(Point p) { return SpurBei(p.Y); } public double Bildschirm(double t) { return X(t); }
    public void WaehleMehr(IEnumerable<Baustein> l) { var a = l.Distinct().ToList(); if (a.Count < 2) { Waehle(a.FirstOrDefault()); return; } Waehle(a[a.Count - 1], a); }
    void Waehle(Baustein b, List<Baustein> alle) { Auswahl.Clear(); foreach (var x in alle) Auswahl.Add(x); Gewaehlt = b; InvalidateVisual(); if (Waehlt != null) Waehlt(b); }
    public void SetzeKurven(bool ja) { Kurven = ja; if (ja) Waehle(null); InvalidateVisual(); if (KurvenGewechselt != null) KurvenGewechselt(); }

    // ---------- Maus ----------
    bool RunterMehr(Point p, int klicks) {
        double top = Lineal + Akkordzeile, unten = top + Zeile * s.Spuren.Count; if (p.X < Kopf) { if (p.Y < top && p.X >= KnopfLinks) { SetzeKurven(!Kurven); return true; } return false; } if (p.Y < top || p.Y > unten) return false;
        ab = p; abB = B(p.X); if (Kurven) { KurveRunter(p, klicks); return true; } if (DehnRunter(p, klicks)) return true; var b = Bei(p);
        if (b == null) { if (!Strg) Waehle(null); zug = 7; rahmen = p; CaptureMouse(); return true; } if (klicks == 2 || AmRand(b, p.X)) return false;
        if (Strg) { strgKlick = true; griff = abB - b.Start; gezogen = b; zielSpur = b.Spur; zielStart = b.Start; zug = 1; CaptureMouse(); return true; } // Loslassen ohne Ziehen: dazu oder weg
        if (Auswahl.Count > 1 && Auswahl.Contains(b)) { gezogen = b; zug = 8; gruppeZieht = false; gruppeT = 0; gruppeS = 0; gruppeMin = Auswahl.Min(x => x.Lang); CaptureMouse(); return true; } return false; }
    bool RueberMehr(Point p) {
        if (zug == 0) { bool k = p.X < Kopf && p.X >= KnopfLinks && p.Y < Lineal + Akkordzeile; if (k != ueberKurve) { ueberKurve = k; ToolTip = k ? Ui.Text(Kurven ? "Verläufe ausblenden" : "Lautstärkeverläufe zeichnen", 13, F.Dunkel) : null; InvalidateVisual(); } if (Kurven && p.X >= Kopf && SpurBei(p.Y) >= 0) { Cursor = PunktBei(p, SpurBei(p.Y)) >= 0 ? Cursors.SizeAll : Cursors.Cross; return true; } return DehnRueber(p); } if (zug == DehnZug) return DehnRueber(p);
        if (zug == 7) { rahmen = p; InvalidateVisual(); return true; } if (zug == 9) { KurveRueber(p); return true; } if (zug != 8) return false;
        if (!gruppeZieht) { if ((p - ab).Length <= 4) return true; gruppeZieht = true; Vorher(); if (Waehlt != null) Waehlt(null); InvalidateVisual(); }
        Rand(p); double altT = gruppeT; int altS = gruppeS; double t = Raste(B(p.X) - abB, gruppeMin); int sp = SpurBei(Math.Max(Lineal + Akkordzeile, Math.Min(Lineal + Akkordzeile + Zeile * s.Spuren.Count - 1, p.Y))), ds = sp - SpurBei(ab.Y); if (Passt(t, ds)) { gruppeT = t; gruppeS = ds; } else if (Passt(t, gruppeS)) gruppeT = t; else if (Passt(gruppeT, ds)) gruppeS = ds; if (altT != gruppeT || altS != gruppeS) InvalidateVisual(); return true; }
    bool Passt(double t, int ds) { return Auswahl.All(b => b.Start + t >= -1e-6 && b.Ende + t <= Studio.MaxLang + 1e-6 && b.Spur + ds >= 0 && b.Spur + ds < s.Spuren.Count && !s.Bausteine.Any(x => !Auswahl.Contains(x) && x.Spur == b.Spur + ds && x.Start < b.Ende + t - 1e-6 && x.Ende > b.Start + t + 1e-6)); }
    bool HochMehr(Point p) {
        if (DehnHoch()) return true; bool strgk = strgKlick; strgKlick = false; if (strgk && zug == 1) { var b = gezogen; zug = 0; gezogen = null; ReleaseMouseCapture(); var l = Alle; if (!l.Remove(b)) l.Add(b); WaehleMehr(l); return true; }
        if (zug == 7) { zug = 0; ReleaseMouseCapture(); if ((p - ab).Length > 5) { var r = new Rect(ab, p); r.Intersect(new Rect(Kopf, 0, Math.Max(1, ActualWidth - Kopf), ActualHeight)); var l = s.Bausteine.Where(b => !r.IsEmpty && r.IntersectsWith(Ort(b))).ToList(); if (Strg) l = Alle.Concat(l).ToList(); WaehleMehr(l); } InvalidateVisual(); return true; }
        if (zug == 8) { zug = 0; var b = gezogen; gezogen = null; ReleaseMouseCapture(); if (!gruppeZieht) { Waehle(b); Tippte(b); return true; } gruppeZieht = false; if (Passt(gruppeT, gruppeS)) foreach (var x in Auswahl) { x.Start = Math.Max(0, x.Start + gruppeT); x.Spur += gruppeS; } gruppeT = 0; gruppeS = 0; s.Neu(); Nachher(); if (Waehlt != null) Waehlt(Auswahl.Contains(b) ? b : Gewaehlt); return true; }
        if (zug == 9) { zug = 0; punkt = -1; ReleaseMouseCapture(); InvalidateVisual(); Nachher(); return true; } return false; }
    // Rechte Maustaste: im Verlauf nimmt sie einen Punkt weg, sonst öffnet sie das Menü
    public void Rechts(Point p) {
        if (zug != 0 || geist != null) return; int sp = SpurBei(p.Y); if (Kurven && p.X >= Kopf && sp >= 0) { int n = PunktBei(p, sp); if (n >= 0) { PunktWeg(sp, n); return; } } else { var b = Bei(p); if (b != null && !Auswahl.Contains(b)) Waehle(b); } if (Menue != null) Menue(p); }

    // ---------- Verläufe ----------
    double KurveY(int sp, double v) { return Y(sp) + 7 + (1 - v) * Math.Max(4, Zeile - 14); }
    int PunktBei(Point p, int sp) { var l = s.Spuren[sp].Kurve; if (l == null) return -1; int best = -1; double weit = Daumen.Mass(11, 18); for (int i = 0; i < l.Length; i++) { double w = (new Point(X(l[i][0]), KurveY(sp, l[i][1])) - p).Length; if (w < weit) { weit = w; best = i; } } return best; }
    double KurveWert(int sp, double y) { return Math.Max(0, Math.Min(1, 1 - (y - Y(sp) - 7) / Math.Max(4, Zeile - 14))); }
    double KurveZeit(double x) { double r = Strg ? .25 : 1; return Math.Max(0, Math.Min(Studio.MaxLang, Math.Round(B(x) / r) * r)); }
    // Beim ersten Punkt kommen Anfang und Ende dazu, damit nur hier etwas leiser wird und nicht die ganze Spur
    void KurveRunter(Point p, int klicks) {
        int sp = SpurBei(p.Y); if (sp < 0) return; int n = PunktBei(p, sp); if (n >= 0 && klicks == 2) { PunktWeg(sp, n); return; } Vorher(); if (n < 0) n = PunktDazu(sp, KurveZeit(p.X), KurveWert(sp, p.Y)); kurveSpur = sp; punkt = n; zug = 9; CaptureMouse(); InvalidateVisual(); }
    public int PunktDazu(int sp, double t, double v) { var l = (s.Spuren[sp].Kurve ?? new[] { new double[] { 0, 1 }, new double[] { Math.Max(4, s.Ende), 1 } }).Where(x => Math.Abs(x[0] - t) > .01).ToList(); var neu = new[] { t, v }; l.Add(neu); s.Spuren[sp].Kurve = l.OrderBy(x => x[0]).ToArray(); s.Version++; return Array.IndexOf(s.Spuren[sp].Kurve, neu); }
    public void PunktWeg(int sp, int n) { Vorher(); var l = s.Spuren[sp].Kurve.Where((x, i) => i != n).ToArray(); s.Spuren[sp].Kurve = l.All(x => x[1] > .995) ? null : l; zug = 0; punkt = -1; if (s.Spuren[sp].Kurve == null) s.Neu(); s.Version++; Nachher(); }
    void KurveRueber(Point p) { var l = s.Spuren[kurveSpur].Kurve; if (l == null || punkt >= l.Length) return; double t = KurveZeit(p.X), min = punkt > 0 ? l[punkt - 1][0] + .25 : 0, max = punkt < l.Length - 1 ? l[punkt + 1][0] - .25 : Studio.MaxLang; if (max < min) max = min; var neu = (double[][])l.Clone(); neu[punkt] = new[] { Math.Max(min, Math.Min(max, t)), KurveWert(kurveSpur, p.Y) }; s.Spuren[kurveSpur].Kurve = neu; InvalidateVisual(); }

    // ---------- Malen ----------
    void MaleMehr(DrawingContext d, double top, double unten) {
        if (Auswahl.Count > 0) { Auswahl.RemoveWhere(b => !s.Bausteine.Contains(b)); foreach (var b in Auswahl) { var r = Ort(b); d.DrawRoundedRectangle(null, new Pen(F.Text, 2.5), r, 9, 9); if (zug == 8 && gruppeZieht) { d.DrawRoundedRectangle(F.B("#990F1A28"), null, r, 9, 9); } } if (zug == 8 && gruppeZieht) foreach (var b in Auswahl) Geist(d, b.M, s.Klingt(b), b.Spur + gruppeS, b.Start + gruppeT, b.Lang, .95); }
        if (zug == 7 && (rahmen - ab).Length > 4) d.DrawRoundedRectangle(F.B("#335CC8D7"), new Pen(F.Rechts, 1.5), new Rect(ab, rahmen), 5, 5);
        for (int i = 0; i < s.Spuren.Count; i++) { var l = s.Spuren[i].Kurve; if (l == null && !Kurven) continue; double y0 = Y(i) + 1, h = Zeile - 2; if (Kurven) d.DrawRoundedRectangle(F.B("#A00F1A28"), null, new Rect(Kopf, y0, ActualWidth - Kopf, h), 6, 6); if (l == null) l = new[] { new double[] { 0, 1 } };
            var g = new StreamGeometry(); var f = new StreamGeometry(); var po = new List<Point> { new Point(Kopf - 5, KurveY(i, s.Spuren[i].Wert(B(Kopf - 5)))) }; po.AddRange(l.Where(x => X(x[0]) > Kopf - 5 && X(x[0]) < ActualWidth + 5).Select(x => new Point(X(x[0]), KurveY(i, x[1])))); po.Add(new Point(ActualWidth + 5, KurveY(i, s.Spuren[i].Wert(B(ActualWidth + 5)))));
            using (var c = g.Open()) { c.BeginFigure(po[0], false, false); c.PolyLineTo(po.Skip(1).ToList(), true, true); } g.Freeze(); bool leer = s.Spuren[i].Kurve == null; if (Kurven && !leer) { using (var c = f.Open()) { c.BeginFigure(new Point(po[0].X, y0 + h), true, true); c.PolyLineTo(po, false, false); c.LineTo(new Point(po[po.Count - 1].X, y0 + h), false, false); } f.Freeze(); d.DrawGeometry(F.B("#30FFC857"), null, f); }
            d.DrawGeometry(null, new Pen(Kurven ? leer ? F.B("#806F8599") : F.Sonne : F.B("#B0FFC857"), Kurven ? 2.5 : 1.5), g); if (!Kurven || leer) continue; for (int j = 0; j < l.Length; j++) { double x = X(l[j][0]); if (x < Kopf - 6 || x > ActualWidth + 6) continue; bool dran = zug == 9 && kurveSpur == i && punkt == j; d.DrawEllipse(dran ? F.Text : F.Sonne, new Pen(F.Dunkel, 2), new Point(x, KurveY(i, l[j][1])), dran ? 7.5 : 6, dran ? 7.5 : 6); if (dran) F.Schreibe(d, Spr.F("{0} %", Math.Round(l[j][1] * 100)), x + (x > ActualWidth - 60 ? -30 : 30), Math.Max(y0 + 9, KurveY(i, l[j][1])), 12.5, F.Text); } }
        if (Kurven && s.Spuren.All(x => x.Kurve == null)) { double b = StudioBild.Breite("Klick in eine Spur und zieh den Punkt nach unten: Da wird es leiser.", 13.5), mx = Kopf + (ActualWidth - Kopf) / 2, my = top + Zeile / 2; if (b + 24 < ActualWidth - Kopf) { d.DrawRoundedRectangle(F.B("#E022364A"), null, new Rect(mx - b / 2 - 12, my - 13, b + 24, 26), 9, 9); F.Schreibe(d, "Klick in eine Spur und zieh den Punkt nach unten: Da wird es leiser.", mx, my, 13.5, F.Text); } } }
    void MaleKurvenKnopf(DrawingContext d, double top) { d.DrawRoundedRectangle(Kurven ? F.Sonne : ueberKurve ? F.Hoch : F.Flaeche, null, new Rect(KnopfLinks, 0, 39, top - 4), 9, 9); Zeichen(d, "fe-kurve", KnopfLinks + 19.5, top / 2 - 2, 20, Kurven ? F.Dunkel : F.Text2); }
    // Blenden als dunkle Keile, dazu ein kleines Zeichen, wenn an dem Baustein gedreht wurde
    void Zier(DrawingContext d, Baustein b, Rect r, double deck) {
        var f = b.Fein; if (f == null || r.Width < 6) return; var dunkel = F.Zart(F.B("#900F1A28"), deck); Action<double, bool> keil = (l, vorn) => { double w = Math.Min(r.Width, l * Schlag); if (w < 3) return; double x = vorn ? r.X : r.Right, x2 = vorn ? r.X + w : r.Right - w; var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x, r.Y), true, true); c.PolyLineTo(new[] { new Point(x2, r.Y), new Point(x, r.Bottom) }, false, false); } g.Freeze(); d.DrawGeometry(dunkel, null, g); };
        keil(f.Ein, true); keil(f.Aus, false); if (f.Effekte != null) Effektlinien(d, b, r, deck); if (!f.Verstellt || r.Width < 26) return; double q = Math.Min(16, r.Height - 6), mx = r.Right - q / 2 - (b == Gewaehlt || b == unter ? 15 : 4), my = r.Bottom - q / 2 - 4; d.DrawRoundedRectangle(F.Zart(F.Dunkel, .8 * deck), null, new Rect(mx - q / 2, my - q / 2, q, q), 5, 5); Zeichen(d, "ph-equalizer-fill", mx, my, q * .66, F.Sonne); }
}
}
