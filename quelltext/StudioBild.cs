// Gezeichnete Teile vom Studio: Zeitstrahl mit Spuren und Bausteinen, Kacheln im Kasten, Raster zum Antippen, Welle einer Aufnahme
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
static class StudioBild {
    public static string OhneFach(string n) { return n.Substring(n.LastIndexOf('/') + 1); } // „Urlaub/Hund“ heißt im Bild nur „Hund“
    // Kleines Notenbild eines Musters: ein Schlag breit = 1, ganze Höhe = 1
    public static Geometry Noten(Muster m) {
        if (m.Bild != null) return m.Bild; var g = new StreamGeometry { FillRule = FillRule.Nonzero }; using (var c = g.Open()) { Action<double, double, double, double> kasten = (x, y, w, h) => { c.BeginFigure(new Point(x, y), true, true); c.PolyLineTo(new[] { new Point(x + w, y), new Point(x + w, y + h), new Point(x, y + h) }, false, false); };
            if (m.IstKlang && !EigeneKlaenge.IstSchnipsel(m.Mit)) { var b = Klangbild.Hole(m.Mit); if (b.Length == 0) return Geometry.Empty; for (int i = 0; i < b.Length; i++) { double h = Math.Max(.04, b[i] * .95); kasten((i + .15) * m.Lang * .96 / b.Length, .5 - h / 2, .7 * m.Lang * .96 / b.Length, h); } }
            else if (m.Noten.Count > 0) { var hoehen = m.Beat ? m.Noten.Select(n => n.M).Distinct().OrderByDescending(x => x == 36 ? 0 : x == 38 || x == 39 ? 1 : x).ToList() : null; int hi = m.Noten.Max(n => n.M), lo = m.Noten.Min(n => n.M); double zahl = m.Beat ? Math.Max(3, hoehen.Count) : Math.Max(9, hi - lo + 1), rand = m.Beat ? 0 : (zahl - (hi - lo + 1)) / 2;
                foreach (var n in m.Noten) { double y = m.Beat ? hoehen.IndexOf(n.M) : hi - n.M + rand; kasten(n.T, y / zahl, m.Beat ? .16 : Math.Max(.12, n.D - .07), .82 / zahl); } } } g.Freeze(); return m.Bild = g; }
    public static double Breite(string t, double gr) { return F.Zug(t, schrift, gr, F.Dunkel).Breite; } static readonly Typeface schrift = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    // Erst etwas kleiner schreiben, dann mit Punkten kürzen
    public static void Passend(DrawingContext d, string t, double x, double y, double gr, double platz, Brush b) { while (gr > 10.6 && Breite(t, gr) > platz) gr -= .5; if (Breite(t, gr) > platz) { t = Spr.T(t); while (t.Length > 2 && Breite(Spr.Roh(t + "…"), gr) > platz) t = t.Substring(0, t.Length - 1); t = Spr.Roh(t.TrimEnd(' ', '-') + "…"); } F.Schreibe(d, t, x, y, gr, b, false); }
    public static void Block(DrawingContext d, Rect r, Muster m, Color c, double jeSchlag, double lang, string name, bool matt, double deck = 1, double einzug = 1, double ab = 0, bool rueck = false) {
        if (r.Width < 1) return; if (matt) c = F.Misch(c, F.cFlaeche, .66); double rund = Math.Min(9, Math.Min(r.Width, r.Height) / 3); if (deck < 1) d.PushOpacity(deck); d.DrawRoundedRectangle(F.Verlauf(F.Misch(c, Colors.White, .16), c, 90), null, r, rund, rund); d.PushClip(F.Kasten(new Rect(r.X + 1, r.Y, Math.Max(0, r.Width - 2), r.Height)));
        bool text = r.Height >= 34; double oben = text ? 17 : 3, h = r.Height - oben - 5; var tinte = F.Pinsel(Color.FromArgb((byte)(text ? 165 : 90), 11, 20, 32)); var g = Noten(m); double takt = m.Lang * jeSchlag; int zahl = (int)Math.Ceiling((lang + ab) / m.Lang - 1e-6);
        for (int i = 0; i < zahl && i < 400; i++) { double x = r.X + einzug - 1 + i * takt - ab * jeSchlag; if (i > 0 && takt > 5) d.DrawRectangle(F.Pinsel(Color.FromArgb(70, 11, 20, 32)), null, new Rect(x - .75, r.Y + 3, 1.5, r.Height - 6)); d.PushTransform(new MatrixTransform(rueck ? -jeSchlag : jeSchlag, 0, 0, h, rueck ? x + takt - 1 : x + 1, r.Y + oben)); d.DrawGeometry(tinte, null, g); d.Pop(); }
        if (r.Width > 26 && !text) d.DrawRoundedRectangle(F.Zart(F.Pinsel(F.Misch(c, Colors.White, .08)), .8), null, new Rect(r.X + 4, r.Y + r.Height / 2 - 8, Math.Min(r.Width - 8, Breite(name, 11.5) + 8), 16), 4, 4); if (r.Width > 26) Passend(d, name, r.X + 8, text ? r.Y + 10 : r.Y + r.Height / 2, text ? 12 : 11.5, r.Width - 12, F.Dunkel); d.Pop(); if (deck < 1) d.Pop(); }
}

// Die Spuren mit allem darauf. Gemalt wird nur, wenn sich etwas ändert; der Abspielstrich ist eine eigene Ebene und wird nur verschoben
partial class Zeitstrahl : FrameworkElement {
    public const double Lineal = 22, Akkordzeile = 22, Unten = 16; readonly Studio s; readonly DrawingVisual strich = new DrawingVisual(), soloStrich = new DrawingVisual(); double strichHoehe = -1, soloHoehe = -1; public Action<Baustein> Angeklickt;
    public double Ab, Schlag = 20; public Baustein Gewaehlt; public int SpurWahl = -1; public Action<Baustein> Waehlt, Bearbeite; public Action<int> SpurKlick; public Action<int, Point> AkkordKlick; public Action Vorher, Nachher, Rollt; public bool Schmal; bool gepasst;
    public Zeitstrahl(Studio s) { this.s = s; ClipToBounds = true; AddVisualChild(strich); AddVisualChild(soloStrich); soloStrich.Opacity = 0; Focusable = false; SizeChanged += (o, e) => { if (!gepasst && ActualWidth > 200) { gepasst = true; Passe(); } Halte(); }; }
    protected override int VisualChildrenCount { get { return 2; } } protected override Visual GetVisualChild(int i) { return i == 0 ? strich : soloStrich; }
    public double Kopf { get { return Schmal ? 134 : 184; } } double Breite { get { return Math.Max(10, ActualWidth - Kopf); } } public double Mindest = 15; public double Zeile { get { return Math.Max(Mindest, Math.Min(100, (ActualHeight - Lineal - Akkordzeile - Unten) / s.Spuren.Count)); } }
    double X(double b) { return Kopf + (b - Ab) * Schlag; } double B(double x) { return (x - Kopf) / Schlag + Ab; } double Y(int spur) { return Lineal + Akkordzeile + spur * Zeile; } int SpurBei(double y) { int n = (int)Math.Floor((y - Lineal - Akkordzeile) / Zeile); return y < Lineal + Akkordzeile || n >= s.Spuren.Count ? -1 : n; }
    public Rect Ort(Baustein b) { return new Rect(X(b.Start) + 1, Y(b.Spur) + 2, Math.Max(4, b.Lang * Schlag - 2), Zeile - 4); }
    public void Passe() { double takte = Math.Max(8, Math.Min(24, s.Ende / 4 + 1)); Schlag = Breite / (takte * 4); Ab = 0; Halte(); }
    public void Zoome(double f, double anker = -1) { if (anker < Kopf) anker = Kopf + Breite / 2; double b = B(anker); Schlag = Math.Max(3, Math.Min(70, Schlag * f)); Ab = b - (anker - Kopf) / Schlag; Halte(); }
    // So weit reicht das Blatt: immer 64 Takte, bei längeren Songs wächst es mit und lässt hinten Platz zum Weiterbauen
    double Reicht { get { return Math.Min(Studio.MaxLang, Math.Max(Studio.KurzTakte * 4, Math.Ceiling((s.Ende + 32) / 64) * 64)); } } double Rest { get { return Math.Max(0, Reicht - Breite / Schlag); } }
    public void Halte() { Ab = Math.Max(0, Math.Min(Rest, Ab)); InvalidateVisual(); Strich(); if (Rollt != null) Rollt(); }
    // Jedes Bild beim Abspielen: nur den Strich schieben, am Rand weiterblättern
    public void Strich() {
        double p = s.Pos, h = Lineal + Akkordzeile + Zeile * s.Spuren.Count; if (h != strichHoehe) { strichHoehe = h; using (var d = strich.RenderOpen()) { d.DrawRectangle(F.Text, null, new Rect(-1, 6, 2, Math.Max(1, h - 6))); d.DrawGeometry(F.Text, null, F.G("M-7 2 H7 V9 L0 17 L-7 9 Z")); } }
        if (s.Spielt && zug == 0 && geist == null && !Daumen.Rollt) { double x0 = X(p); if (x0 > ActualWidth - 30 || x0 < Kopf - 2 && p >= 0) { Ab = Math.Max(0, Math.Floor(p / 4) * 4 - (x0 < Kopf ? 0 : 0)); Halte0(); } }
        double x = X(p); strich.Offset = new Vector(Math.Round(x), 0); strich.Opacity = x < Kopf - 1 || x > ActualWidth + 8 ? 0 : 1; }
    // Klingt ein Baustein allein, läuft in ihm ein eigener kleiner Strich. Der große bleibt, wo er ist
    public void SoloStrich() {
        var b = s.Solo; double p = b == null ? -1 : s.SoloPos; if (p < 0 || X(p) < Kopf || X(p) > ActualWidth) { if (soloStrich.Opacity != 0) soloStrich.Opacity = 0; return; }
        double h = Zeile - 4; if (h != soloHoehe) { soloHoehe = h; using (var d = soloStrich.RenderOpen()) d.DrawRoundedRectangle(F.Text, new Pen(F.B("#0B1420"), 1), new Rect(-2, 0, 4, h), 2, 2); } soloStrich.Offset = new Vector(Math.Round(X(p)), Y(b.Spur) + 2); soloStrich.Opacity = 1; }
    void Halte0() { Ab = Math.Max(0, Math.Min(Rest, Ab)); InvalidateVisual(); if (Rollt != null) Rollt(); }

    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight, k = Kopf, z = Zeile, top = Lineal + Akkordzeile, unten = top + z * s.Spuren.Count; if (w < k + 20 || h < 40) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); double ende = s.Ende;
        // Spuren
        for (int i = 0; i < s.Spuren.Count; i++) d.DrawRoundedRectangle(i == SpurWahl ? F.B("#1A2B3D") : F.B("#111D2A"), null, new Rect(k, Y(i) + 1, w - k, z - 2), 6, 6);
        d.PushClip(F.Kasten(new Rect(k, 0, w - k, h))); int erster = (int)Math.Floor(Ab / 4), letzter = (int)Math.Min(Reicht / 4, Math.Ceiling(B(w) / 4)); double takt = Schlag * 4; int jede = takt >= 26 ? 1 : takt >= 13 ? 2 : 4;
        d.DrawRoundedRectangle(F.Flaeche, null, new Rect(k, 0, w - k, Lineal - 2), 6, 6); if (s.BereichBis > s.BereichVon) { d.DrawRoundedRectangle(F.Zart(F.Sonne, .85), null, new Rect(X(s.BereichVon), 0, (s.BereichBis - s.BereichVon) * Schlag, Lineal - 2), 6, 6); d.DrawRectangle(F.Zart(F.Sonne, .07), null, new Rect(X(s.BereichVon), top, (s.BereichBis - s.BereichVon) * Schlag, unten - top)); }
        for (int t = erster; t <= letzter; t++) { double x = X(t * 4); d.DrawRectangle(t % 4 == 0 ? F.B("#3E566D") : F.B("#22364A"), null, new Rect(x - .5, top, 1, unten - top)); if (Schlag >= 11) for (int j = 1; j < 4; j++) d.DrawRectangle(F.B("#182636"), null, new Rect(x + j * Schlag, top, 1, unten - top)); if (t >= letzter) break; bool drin = t * 4 >= s.BereichVon && t * 4 < s.BereichBis;
            if (t % jede == 0) F.Schreibe(d, (t + 1).ToString(), x + 6, Lineal / 2 - 1, 11.5, drin ? F.Dunkel : F.Text2, false);
            if (takt >= 20) { bool da = t * 4 < ende; d.DrawRoundedRectangle(t == akkordUnter ? F.B("#2C4358") : da ? F.Hoch : F.B("#111D2A"), null, new Rect(x + 1, Lineal, takt - 2, Akkordzeile - 3), 6, 6); F.Schreibe(d, s.Akkord(s.Harmonie[t]), x + takt / 2, Lineal + Akkordzeile / 2 - 1.5, Math.Min(12.5, takt * .45), da ? F.Sonne : F.B("#5D7183")); } }
        foreach (var b in s.Bausteine) { if (b == Gewaehlt || b == gezogen) continue; Male(d, b, 1); } if (Gewaehlt != null && Gewaehlt != gezogen) Male(d, Gewaehlt, 1); if (gezogen != null) { if (zug == 2 && (zielSpur != gezogen.Spur || zielStart != gezogen.Start)) Male(d, gezogen, .3); if (zug == 2) Geist(d, gezogen.M, s.Klingt(gezogen.M, zielSpur), zielSpur, zielStart, gezogen.Lang, 1); else Male(d, gezogen, 1); }
        if (geist != null && zielSpur >= 0) Geist(d, geist, s.Klingt(geist, zielSpur), zielSpur, zielStart, Studio.Standard(geist), .9);
        if (s.Dazu != null) { var r = Ort(s.Dazu); r.Inflate(2, 2); d.DrawRoundedRectangle(null, new Pen(F.B("#FF5D6C"), 3), r, 10, 10); }
        if (s.NimmtAuf) { var r = new Rect(X(s.AufStart), top, s.AufLang * Schlag, unten - top); d.DrawRectangle(F.B("#22FF5D6C"), new Pen(F.B("#FF5D6C"), 1.5), r); }
        if (s.Bausteine.Count == 0 && geist == null) { F.Schreibe(d, "Zieh einen Baustein hierher", k + (w - k) / 2, top + (unten - top) / 2, 18, F.Text2); } MaleMehr(d, top, unten); d.Pop();
        // Köpfe
        for (int i = 0; i < s.Spuren.Count; i++) { var sp = s.Spuren[i]; double y = Y(i); var erstes = s.Bausteine.Where(b => b.Spur == i).OrderBy(b => b.Start).FirstOrDefault(); var mit = erstes == null ? sp.Mit : s.Klingt(erstes); var c = mit == null ? F.C("#2C4358") : erstes == null ? F.Gruppe(mit.Gruppe) : StudioPakete.Farbe(erstes.M, mit); if (Studio.Schweigt(s.Spuren, i)) c = F.Misch(c, F.cFlaeche, .66);
            d.DrawRoundedRectangle(i == SpurWahl ? F.Text : i == kopfUnter ? F.B("#26394D") : F.Flaeche, null, new Rect(0, y + 1, k - 5, z - 2), 9, 9); double q = Math.Min(38, z - 8); d.DrawRoundedRectangle(F.Pinsel(c), null, new Rect(5, y + (z - q) / 2, q, q), q * .28, q * .28); Zeichen(d, mit == null ? "ph-plus-bold" : mit.Symbol, 5 + q / 2, y + z / 2, q * (mit == null ? .5 : .74), mit == null ? F.Text2 : F.Dunkel); var tinte = i == SpurWahl ? F.Dunkel : F.Text;
            bool laut = z >= 52; Anzeige.Kopf(d, sp.Name != null ? Anzeige.Name(sp.Name, true) : mit == null ? Spr.F("Spur {0}", i + 1) : StudioBild.OhneFach(Anzeige.Von(mit)), q + 13, y + z / 2 - (laut ? 9 : 0), Schmal ? 12 : 13.5, k - q - 13 - 36, z, mit == null ? F.Text2 : tinte);
            if (laut) { double bx = q + 13, bw = k - q - 13 - 40; d.DrawRoundedRectangle(i == SpurWahl ? F.B("#C3CDD6") : F.B("#2C4358"), null, new Rect(bx, y + z / 2 + 10, bw, 5), 2.5, 2.5); d.DrawRoundedRectangle(F.Pinsel(c), null, new Rect(bx, y + z / 2 + 10, Math.Max(5, bw * Math.Min(1, sp.Laut / 1.3)), 5), 2.5, 2.5); }
            Zeichen(d, sp.Stumm ? "ph-speaker-slash-fill" : "ph-speaker-high-fill", k - 21, y + z / 2, 16, sp.Stumm ? F.Falsch : i == SpurWahl ? F.Dunkel : F.Text2); }
        // Übersicht: der ganze Song in klein, das helle Fenster lässt sich schieben
        double uy = LeisteOben, uh = 11, ub = w - k; d.DrawRoundedRectangle(F.Flaeche, null, new Rect(k, uy, ub, uh), 5, 5); foreach (var b in s.Bausteine) d.DrawRectangle(F.Zart(F.Pinsel(StudioPakete.Farbe(b.M, s.Klingt(b))), .75), null, new Rect(k + b.Start / Reicht * ub, uy + 1 + b.Spur * (uh - 2) / s.Spuren.Count, Math.Max(1, b.Lang / Reicht * ub), Math.Max(1, (uh - 2) / s.Spuren.Count)));
        d.DrawRoundedRectangle(F.B("#18FFFFFF"), new Pen(F.B("#8FA5B8"), 1.2), new Rect(k + Ab / Reicht * ub + .5, uy - .5, Math.Min(ub - 1, Breite / Schlag / Reicht * ub), uh + 1), 5, 5); if (s.Spuren.Count < Studio.MaxSpuren) { bool u = kopfUnter == -2 && !ueberKurve; d.DrawRoundedRectangle(u ? F.Hoch : F.Flaeche, null, new Rect(0, 0, k - 49, top - 4), 9, 9); Zeichen(d, "ph-plus-bold", 18, top / 2 - 2, 13, F.Text2); F.Schreibe(d, "Spur", 32, top / 2 - 2, 13, F.Text2, false); } MaleKurvenKnopf(d, top);
    }
    static void Zeichen(DrawingContext d, string n, double x, double y, double gr, Brush b) { var g = F.Form(n); var r = g.Bounds; if (r.IsEmpty) return; double f = gr / Math.Max(r.Width, r.Height); d.PushTransform(new MatrixTransform(f, 0, 0, f, x - (r.X + r.Width / 2) * f, y - (r.Y + r.Height / 2) * f)); d.DrawGeometry(b, null, g); d.Pop(); }
    static string Titel(Baustein b) { return b.Stufen == 0 ? Anzeige.Von(b.M) : Spr.Roh(Anzeige.Von(b.M) + (b.Stufen > 0 ? "  +" + b.Stufen : "  −" + -b.Stufen)); }
    void Male(DrawingContext d, Baustein b, double deck) { var r = Ort(b); if (r.Right < Kopf || r.X > ActualWidth) return; var i = s.Klingt(b); double te = b.Fein == null ? 1 : b.Fein.Tempo; StudioBild.Block(d, r, b.M, StudioPakete.Farbe(b.M, i), Schlag / te, b.Lang * te, Titel(b), Studio.Schweigt(s.Spuren, b.Spur) || i.Fehlt, deck, 1, b.Fein == null ? 0 : b.Fein.Ab % b.M.Lang, b.Fein != null && b.Fein.Rueck); Zier(d, b, r, deck); if (b == Gewaehlt) d.DrawRoundedRectangle(null, new Pen(F.Text, 2.5), r, 9, 9); if (r.Width > 30 && (b == Gewaehlt || b == unter)) for (int j = 0; j < 2; j++) d.DrawRoundedRectangle(F.B("#B00B1420"), null, new Rect(r.Right - 10 + j * 4, r.Y + r.Height * .28, 2, r.Height * .44), 1, 1); }
    void Geist(DrawingContext d, Muster m, Instrument i, int spur, double start, double lang, double deck) { var r = new Rect(X(start) + 1, Y(spur) + 2, Math.Max(4, lang * Schlag - 2), Zeile - 4); StudioBild.Block(d, r, m, StudioPakete.Farbe(m, i), Schlag, lang, Anzeige.Von(m), false, deck); d.DrawRoundedRectangle(null, new Pen(F.Text, 2), r, 9, 9); }

    // ---------- Maus ----------
    // zug: 1 gedrückt, 2 verschieben, 3 länger oder kürzer, 4 Zeitleiste, 5 Übersicht, 6 Lautstärke
    int zug, zielSpur = -1, kopfUnter = -1, akkordUnter = -1, lautSpur; double zielStart, griff, abB, langVorher; Point ab; Baustein gezogen, unter; Muster geist; public bool Zieht { get { return zug == 2 || zug == 3 || zug == 8 && gruppeZieht || geist != null; } } public bool Haelt { get { return zug != 0 || geist != null; } } // die Maus hält gerade etwas fest
    // Bausteine ab einem Takt rasten auf ganze Takte, kürzere auf Schläge. Mit Strg geht es feiner
    double Raste(double b, double lang) { double r = (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? .5 : lang >= 4 ? 4 : 1; return Math.Round(b / r) * r; }
    Baustein Bei(Point p) { if (p.X < Kopf) return null; int sp = SpurBei(p.Y); if (sp < 0) return null; double b = B(p.X); return s.Bausteine.FirstOrDefault(x => x.Spur == sp && b >= x.Start && b < x.Ende); }
    bool AmRand(Baustein b, double x) { double r = X(b.Ende); return r - x < Math.Min(Daumen.Mass(12, b == Gewaehlt ? 26 : 12), b.Lang * Schlag * (Daumen.Da && b == Gewaehlt ? .4 : .3)); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Runter(e.GetPosition(this), e.ClickCount); }
    // Mit Punkten statt Ereignissen, damit der Selbsttest dieselben Wege geht
    public Func<Baustein, bool> Gesperrt; // im Raum: daran baut gerade jemand anders
    public void Runter(Point p, int klicks) {
        if (Gesperrt != null) { var g = Bei(p); if (g != null && Gesperrt(g)) return; } if (RunterMehr(p, klicks)) return; ab = p; abB = B(p.X); double top = Lineal + Akkordzeile, unten = top + Zeile * s.Spuren.Count;
        if (p.X < Kopf) { if (p.Y < top) { if (s.Spuren.Count < Studio.MaxSpuren) { Vorher(); s.Spuren.Add(new StudioSpur()); s.Neu(); Nachher(); } return; } int n = SpurBei(p.Y); if (n < 0) return; double z = Zeile, q = Math.Min(38, z - 8); if (p.X > Kopf - 40) { Vorher(); s.Stumm(n, !s.Spuren[n].Stumm); Nachher(); return; } if (z >= 52 && p.X > q + 8 && p.Y > Y(n) + z / 2 + 4) { zug = 6; lautSpur = n; Vorher(); CaptureMouse(); LautBei(p.X); return; } SpurKlick(n); return; }
        if (p.Y < Lineal) { zug = 4; CaptureMouse(); return; } if (p.Y < top) { int t = (int)Math.Floor(abB / 4); if (t >= 0 && t < Studio.MaxTakte) AkkordKlick(t, new Point(X(t * 4) + Schlag * 2, top)); return; } if (p.Y > unten) { if (p.Y < LeisteOben - 5 || p.Y > LeisteOben + 20) { Waehle(null); return; } zug = 5; CaptureMouse(); UebersichtBei(p.X); return; }
        var b = Bei(p); if (b == null) { Waehle(null); return; } if (klicks == 2) { Waehle(b); if (Bearbeite != null) Bearbeite(b); return; } Waehle(b); griff = abB - b.Start; gezogen = b; zielSpur = b.Spur; zielStart = b.Start; zug = AmRand(b, p.X) ? 3 : 1; langVorher = b.Lang; if (zug == 3) Vorher(); CaptureMouse(); InvalidateVisual(); }
    void LautBei(double x) { double q = Math.Min(38, Zeile - 8), bx = q + 13, bw = Kopf - q - 13 - 40; s.Spuren[lautSpur].Laut = Math.Max(0, Math.Min(1, (x - bx) / bw)) * 1.3; s.Regle(); InvalidateVisual(); }
    public double LeisteOben { get { return Math.Min(ActualHeight - Unten + 4, Lineal + Akkordzeile + Zeile * s.Spuren.Count + 5); } }
    void UebersichtBei(double x) { Ab = (x - Kopf) / (ActualWidth - Kopf) * Reicht - Breite / Schlag / 2; Halte(); }
    public void Waehle(Baustein b) { Auswahl.Clear(); Gewaehlt = b; if (b != null) SpurWahl = SpurWahl < 0 ? -1 : b.Spur; InvalidateVisual(); if (Waehlt != null) Waehlt(b); }
    protected override void OnMouseMove(MouseEventArgs e) { if (!Program.Test) Rueber(e.GetPosition(this)); } // im Selbsttest stört sonst die echte Maus
    public void Rueber(Point p) {
        Zeiger = p; if (RueberMehr(p)) return; if (zug == 0) { var b = Bei(p); int ku = p.X >= Kopf ? -1 : p.Y < Lineal + Akkordzeile ? -2 : SpurBei(p.Y), au = p.X >= Kopf && p.Y >= Lineal && p.Y < Lineal + Akkordzeile ? (int)Math.Floor(B(p.X) / 4) : -1; Cursor = b != null ? AmRand(b, p.X) ? Cursors.SizeWE : Cursors.SizeAll : ku != -1 || au >= 0 || p.Y < Lineal ? Cursors.Hand : Cursors.Arrow; if (b != unter || ku != kopfUnter || au != akkordUnter) { unter = b; kopfUnter = ku; akkordUnter = au; InvalidateVisual(); } return; }
        if (zug == 1 && (p - ab).Length > 4) { zug = 2; Vorher(); if (Waehlt != null) Waehlt(null); InvalidateVisual(); }
        if (zug == 2) { Rand(p); int sp = SpurBei(Math.Max(Lineal + Akkordzeile, Math.Min(Lineal + Akkordzeile + Zeile * s.Spuren.Count - 1, p.Y))); double st = s.Platz(sp, Math.Max(0, Raste(B(p.X) - griff, gezogen.Lang)), gezogen.Lang, gezogen); if (st >= 0 && (sp != zielSpur || st != zielStart)) { zielSpur = sp; zielStart = st; InvalidateVisual(); } } // neu malen nur, wenn er wirklich springt
        else if (zug == 3) { Rand(p); double r = (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? .5 : 1, l = Math.Round((Daumen.Da ? langVorher + B(p.X) - abB : B(p.X) - gezogen.Start) / r) * r; l = Math.Min(s.Hoechstens(gezogen), Math.Max(Math.Min(r, gezogen.M.Lang), l)); if (l != gezogen.Lang) { gezogen.Lang = l; InvalidateVisual(); } }
        else if (zug == 4 && Math.Abs(p.X - ab.X) > 6) { double a = Math.Max(0, Math.Floor(Math.Min(abB, B(p.X)) / 4) * 4), b = Math.Min(Studio.MaxLang, Math.Ceiling(Math.Max(abB, B(p.X)) / 4) * 4); if (a != s.BereichVon || b != s.BereichBis) { s.SetzeBereich(a, b); InvalidateVisual(); Strich(); } }
        else if (zug == 5) UebersichtBei(p.X); else if (zug == 6) LautBei(p.X); }
    // Am Rand weiterrollen, solange der Baustein dort gehalten wird: je Bild ein Stück, nicht je Mausbewegung
    int rollen; Point zuletzt; double griffX; void Rand(Point p) { zuletzt = p; rollen = p.X > ActualWidth - 14 && p.X > ab.X + 4 ? 1 : p.X < Kopf + 8 && Ab > 0 ? -1 : 0; }
    public void Rolle(double sek) { if (rollen == 0) return; if (zug != 2 && zug != 3 && zug != 8 && geist == null) { rollen = 0; return; } double vor = Ab; Ab += rollen * Math.Min(.1, sek) * 300 / Schlag; Halte(); if (Ab == vor) return; if (geist != null) Schwebt(geist, zuletzt, griffX); else Rueber(zuletzt); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Hoch(e.GetPosition(this)); }
    public void Hoch(Point p) {
        if (HochMehr(p)) return; int z = zug; zug = 0; var b = gezogen; gezogen = null; ReleaseMouseCapture(); bool da = s.Bausteine.Contains(b); if (z == 2) { double st = da ? s.Platz(zielSpur, zielStart, b.Lang, b) : -1; /* eine Aufnahme kann inzwischen fertig geworden sein und genau dort liegen */ if (st >= 0) { b.Spur = zielSpur; b.Start = st; } s.Neu(); Waehle(da ? b : null); Nachher(); } else if (z == 3) { if (da && b.Fein != null && b.Lang != langVorher) b.Fein = Fein.Neu(b.Fein, f => f.Effekte = Effekt.Gezogen(f.Effekte, langVorher, b.Lang)); s.Neu(); Waehle(da ? b : null); Nachher(); if ((p - ab).Length <= 4) Tippte(da ? b : null); } else if (z == 1) { InvalidateVisual(); Tippte(da ? b : null); }
        else if (z == 4 && Math.Abs(p.X - ab.X) <= 6) { if (s.BereichBis > s.BereichVon && (abB < s.BereichVon || abB >= s.BereichBis)) s.SetzeBereich(-1, -1); s.Springe(Math.Max(0, Math.Floor(abB))); Strich(); InvalidateVisual(); } else if (z == 4 || z == 6) Nachher(); else InvalidateVisual(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (zug != 0) { zug = 0; gezogen = null; s.Neu(); InvalidateVisual(); } }
    // Wo die Maus zuletzt über den Spuren war. Dort landet, was man einfügt
    public Point? Zeiger; public bool ZeigerDa { get { return Zeiger != null && Zeiger.Value.X >= Kopf && Zeiger.Value.X < ActualWidth && SpurBei(Zeiger.Value.Y) >= 0; } }
    protected override void OnMouseLeave(MouseEventArgs e) { Zeiger = null; if (zug == 0 && (unter != null || kopfUnter != -1 || akkordUnter >= 0)) { unter = null; kopfUnter = akkordUnter = -1; InvalidateVisual(); } }
    void Tippte(Baustein b) { if (b != null && Angeklickt != null) Angeklickt(b); }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; Rechts(e.GetPosition(this)); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) Zoome(e.Delta > 0 ? 1.18 : 1 / 1.18, e.GetPosition(this).X); else { Ab -= e.Delta / 120.0 * 60 / Schlag; Halte(); } e.Handled = true; }
    // Ein Muster aus dem Kasten schwebt über dem Zeitstrahl. Liefert, ob es hier landen kann
    public bool Schwebt(Muster m, Point p, double griffX) { bool drin = m != null && p.X >= Kopf - 20 && p.X < ActualWidth + 10 && p.Y > 0 && p.Y < ActualHeight; if (!drin) { if (geist != null) { geist = null; InvalidateVisual(); } return false; }
        var alt = geist; int altSpur = zielSpur; double altStart = zielStart; if (geist == null) ab = p; geist = m; Rand(p); this.griffX = griffX; double lang = Studio.Standard(m); int sp = SpurBei(Math.Max(Lineal + Akkordzeile, Math.Min(Lineal + Akkordzeile + Zeile * s.Spuren.Count - 1, p.Y))); double st = s.Platz(sp, Math.Max(0, Raste(B(p.X - griffX), lang)), lang); zielSpur = st < 0 ? -1 : sp; zielStart = st; if (alt != geist || altSpur != zielSpur || altStart != zielStart) InvalidateVisual(); return st >= 0; }
    public Baustein LegeAb() { var m = geist; geist = null; InvalidateVisual(); if (m == null || zielSpur < 0) return null; double lang = Studio.Standard(m), st = s.Platz(zielSpur, zielStart, lang); if (st < 0) return null; Vorher(); var b = new Baustein { M = m, Spur = zielSpur, Start = st, Lang = lang }; s.Bausteine.Add(b); s.Neu(); Waehle(b); Nachher(); return b; }
}

// Ein Muster im Kasten: anklicken zum Hören, ziehen in den Song. Rechts bis zu drei kleine Knöpfe
partial class Kachel : FrameworkElement {
    public Muster M; public string[] Knoepfe = { "ph-plus-bold" }; public string[] Tipps = { "In den Song legen" }; public Action Hoeren; public Action<int> Knopf; public Action<Point, double> Zieht; public Action Losgelassen, Abgebrochen; public Func<double> Stand; readonly Color farbe; bool gedrueckt, zieht, drueber; int unter = -1; Point ab;
    public Kachel(Muster m) { M = m; farbe = StudioPakete.Farbe(m); Height = 46; Cursor = Cursors.Hand; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    int KnopfBei(Point p) { int i = (int)Math.Floor((ActualWidth - 3 - p.X) / (Knoepfe.Length == 1 ? Math.Min(Daumen.Mass(28, 34), Math.Max(28, ActualWidth * .4)) : 28)); return i >= 0 && i < Knoepfe.Length && p.X < ActualWidth ? Knoepfe.Length - 1 - i : -1; }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight, rechts = Knoepfe.Length * 28 + 4; if (w < 30) return; StudioBild.Block(d, new Rect(0, 0, w, h), M, farbe, (w - rechts - 14) / M.Lang, M.Lang, Anzeige.Von(M), false, 1, 8); double st = Stand == null ? 0 : Stand(); if (st > 0) { d.DrawRoundedRectangle(null, new Pen(F.Text, 2.5), new Rect(1, 1, w - 2, h - 2), 8, 8); d.DrawRoundedRectangle(F.Text, null, new Rect(5, h - 5, Math.Max(3, (w - 10) * Math.Min(1, st)), 3), 1.5, 1.5); }
        for (int i = 0; i < Knoepfe.Length; i++) { double x = w - 3 - (Knoepfe.Length - i) * 28 + 14; if (drueber || Knoepfe.Length > 1) d.DrawEllipse(F.B(i == unter ? "#FF0B1420" : "#4D0B1420"), null, new Point(x, h / 2), 12.5, 12.5); var g = F.Form(Knoepfe[i]); var r = g.Bounds; if (r.IsEmpty) continue; double f = 13 / Math.Max(r.Width, r.Height); d.PushTransform(new MatrixTransform(f, 0, 0, f, x - (r.X + r.Width / 2) * f, h / 2 - (r.Y + r.Height / 2) * f)); d.DrawGeometry(drueber || Knoepfe.Length > 1 ? F.Text : F.Dunkel, null, g); d.Pop(); } }
    protected override void OnMouseEnter(MouseEventArgs e) { drueber = true; InvalidateVisual(); } protected override void OnMouseLeave(MouseEventArgs e) { drueber = false; unter = -1; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { ab = e.GetPosition(this); e.Handled = true; int k = KnopfBei(ab); if (k >= 0) { Knopf(k); return; } gedrueckt = true; CaptureMouse(); }
    protected override void OnMouseMove(MouseEventArgs e) { var p = e.GetPosition(this); if (!gedrueckt) { int u = KnopfBei(p); if (u != unter) { unter = u; ToolTip = u < 0 ? null : Ui.Text(Tipps[u], 13, F.Dunkel); InvalidateVisual(); } return; } if (!zieht && (p - ab).Length > 5) zieht = true; if (zieht) Zieht(e.GetPosition((IInputElement)Window.GetWindow(this).Content), Math.Min(ab.X, 60)); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!gedrueckt) return; bool z = zieht; gedrueckt = zieht = false; ReleaseMouseCapture(); if (z) Losgelassen(); else Hoeren(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (zieht) { gedrueckt = zieht = false; Abgebrochen(); } }
}

// Raster zum Antippen: oben hohe, unten tiefe Töne, je Takt 16 Schritte. Ziehen malt oder radiert
class RasterBild : FrameworkElement {
    public Muster M; public int[] Hoehen; public string[] Namen; public Color Farbe; public Action Geaendert; public Action<int> Antippen; public int Seite; public double Laeuft = -1; public double Rand = 104; int malt, letzteZelle = -1;
    public RasterBild() { Cursor = Cursors.Hand; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    public LNote Bei(int zeile, int schritt) { double t = Seite * 4 + schritt / 4.0; return M.Noten.FirstOrDefault(n => n.M == Hoehen[zeile] && Math.Abs(n.T - t) < .12); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 50 || Hoehen == null) return; double z = h / Hoehen.Length, b = (w - Rand) / 16; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); var an = F.Pinsel(Farbe); var zart = F.Pinsel(F.Misch(Farbe, F.cFlaeche, .4));
        for (int i = 0; i < Hoehen.Length; i++) { F.Schreibe(d, Namen[i], 2, i * z + z / 2, Math.Min(14, z * .62), F.Text2, false); for (int j = 0; j < 16; j++) d.DrawRoundedRectangle(j / 4 % 2 == 0 ? F.B("#24384C") : F.B("#1B2C3E"), null, new Rect(Rand + j * b + 1.5, i * z + 1.5, b - 3, z - 3), 4, 4); }
        for (int i = 0; i < Hoehen.Length; i++) foreach (var n in M.Noten.Where(n => n.M == Hoehen[i] && n.T < Seite * 4 + 4 && n.T + (M.Beat ? 0 : n.D - .01) >= Seite * 4)) { double x = Math.Max(0, (n.T - Seite * 4) * 4), l = M.Beat ? 1 : Math.Max(.6, Math.Min(16 - x, (n.T + n.D - Seite * 4) * 4 - x)); d.DrawRoundedRectangle(n.V < 75 ? zart : an, null, new Rect(Rand + x * b + 1.5, i * z + 1.5, l * b - 3, z - 3), 4, 4); }
        if (Laeuft >= Seite * 4 && Laeuft < Seite * 4 + 4) d.DrawRectangle(F.B("#33FFFFFF"), null, new Rect(Rand + Math.Floor((Laeuft - Seite * 4) * 4) * b, 0, b, h)); }
    void Tipp(Point p, bool neu) {
        int z = (int)Math.Floor(p.Y / (ActualHeight / Hoehen.Length)), j = (int)Math.Floor((p.X - Rand) / ((ActualWidth - Rand) / 16)); if (z < 0 || z >= Hoehen.Length || j < 0 || j > 15) { if (neu && z >= 0 && z < Hoehen.Length && p.X < Rand && Antippen != null) Antippen(Hoehen[z]); return; } if (z * 16 + j == letzteZelle) return; Setze(z, j, neu); letzteZelle = z * 16 + j; }
    // Beim Malen von Melodien wird ein Ton länger, wenn man nach rechts zieht
    public void Setze(int z, int j, bool neu) {
        var da = Bei(z, j); double t = Seite * 4 + j / 4.0; if (neu) malt = da != null ? 2 : M.Beat ? 1 : 3; if (malt == 2) { if (da == null && !M.Beat && neu == false) return; if (da != null) M.Noten.Remove(da); }
        else if (malt == 1) { if (da == null) M.Noten.Add(new LNote { T = t, D = .25, M = Hoehen[z], V = 100 }); }
        else { var alt = neu ? null : M.Noten.LastOrDefault(); if (alt != null && alt.M == Hoehen[z] && t > alt.T) alt.D = t - alt.T + .25; else if (neu) { foreach (var x in M.Noten) if (x.M == Hoehen[z] && x.T < t && x.T + x.D > t) x.D = t - x.T; M.Noten.Add(new LNote { T = t, D = .25, M = Hoehen[z], V = 96 }); } }
        if (neu && malt != 2 && Antippen != null) Antippen(Hoehen[z]); M.Bild = null; InvalidateVisual(); if (Geaendert != null) Geaendert(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { letzteZelle = -1; CaptureMouse(); Tipp(e.GetPosition(this), true); e.Handled = true; } protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Tipp(e.GetPosition(this), false); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); e.Handled = true; }
}

// Aussteuerung beim Aufnehmen und danach die fertige Welle
class Welle : FrameworkElement {
    // ---------- Während der Aufnahme ----------
    // Oben wächst die Aufnahme von links nach rechts, so sieht man auch, wie viel Platz noch ist. Darunter die Aussteuerung: grün gut, gelb kräftig, rot zu laut. Beides in Dezibel, sonst sähe man leise Stimmen kaum
    public const double Still = -54; public static double Stufe(double p) { return p <= 1e-5 ? 0 : Math.Max(0, Math.Min(1, 1 - 20 * Math.Log10(p) / Still)); }
    public bool Nimmt; public float[] Verlauf = new float[0]; public double Sekunden, Laenge = 15, Aussteuerung, Spitze; double spitzeZeit, blink; static readonly Brush gruen = F.B("#6FD08C"), gelb = F.B("#FFC857"), rot = F.B("#FF5A4F"), leise = F.B("#22354A"), zeit = F.B("#DCE6EE");
    public void Los(double laenge) { Nimmt = true; Fertig = null; Verlauf = new float[0]; Sekunden = Aussteuerung = Spitze = spitzeZeit = blink = 0; Laenge = laenge; InvalidateVisual(); }
    // Schnell hoch, gemächlich herunter. Der helle Strich bleibt gut eine Sekunde auf dem lautesten Wert stehen
    public void Takt(float pegel, float[] verlauf, double sek, double dt) { Verlauf = verlauf; Sekunden = sek; blink += dt; double z = Stufe(pegel); Aussteuerung = z > Aussteuerung ? Aussteuerung + (z - Aussteuerung) * Math.Min(1, dt * 40) : Math.Max(z, Aussteuerung - dt * .55); spitzeZeit += dt; if (z >= Spitze) { Spitze = z; spitzeZeit = 0; } else if (spitzeZeit > 1.2) Spitze = Math.Max(Aussteuerung, Spitze - dt * .7); InvalidateVisual(); }
    void MaleAufnahme(DrawingContext d, double w, double h) {
        double text = 74, breit = w - 20 - text, unten = h - 17, mitte = (unten + 5) / 2, hoch = unten - 9; const int Balken = 100; double b = breit / Balken; int je = Math.Max(1, (int)Math.Round(Laenge * 20 / Balken)); d.DrawRectangle(leise, null, new Rect(10, mitte - .5, breit, 1));
        for (int i = 0; i < Balken && i * je < Verlauf.Length; i++) { float m = 0; for (int j = i * je; j < Math.Min(Verlauf.Length, (i + 1) * je); j++) m = Math.Max(m, Verlauf[j]); double y = Math.Max(2, Stufe(m) * hoch); d.DrawRoundedRectangle(m > .97f ? rot : Farbe, null, new Rect(10 + i * b, mitte - y / 2, Math.Max(1, b - 1.2), y), 1, 1); }
        double jetzt = 10 + breit * Math.Min(1, Sekunden / Laenge); d.DrawRectangle(F.Text, null, new Rect(jetzt, mitte - hoch / 2, 1.5, hoch)); d.PushOpacity(.55 + .45 * Math.Cos(blink * 5)); d.DrawEllipse(rot, null, new Point(w - text + 8, mitte), 4.5, 4.5); d.Pop(); F.Schreibe(d, Sekunden.ToString("0.0") + " s", w - text / 2 + 9, mitte, 15, zeit);
        const int Felder = 48; double f = (w - 20) / Felder; for (int i = 0; i < Felder; i++) { double s = (i + 1.0) / Felder; bool an = Aussteuerung >= s - .5 / Felder, spitze = Spitze > .02 && (int)Math.Min(Felder - 1, Spitze * Felder) == i; var c = s > 1 - 2.5 / -Still ? rot : s > 1 - 12 / -Still ? gelb : gruen; if (!an && !spitze) d.PushOpacity(.16); d.DrawRoundedRectangle(c, null, new Rect(10 + i * f, h - 13, f - 2, 7), 1.5, 1.5); if (!an && !spitze) d.Pop(); } }

    public float[] Fertig; public Brush Farbe = F.Akzent;
    protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight; d.DrawRoundedRectangle(F.B("#0F1B28"), null, new Rect(0, 0, w, h), 12, 12); if (Nimmt && w > 120) { MaleAufnahme(d, w, h); return; } var l = Fertig; if (l == null) return; double b = (w - 20) / l.Length; for (int i = 0; i < l.Length; i++) { double y = Math.Max(3, Math.Min(1, l[i]) * (h - 16)); d.DrawRoundedRectangle(Farbe, null, new Rect(10 + i * b, h / 2 - y / 2, Math.Max(1, b - 1.5), y), 1.5, 1.5); } }
}
}
