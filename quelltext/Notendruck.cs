// Noten drucken: Das Notenblatt vom Bildschirm, auf Papier umbrochen. Schwarz auf weiß, als Formen und Schrift statt als Bild, darum in jeder Auflösung scharf
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Klavier {
class Notendruck : DocumentPaginator {
    // Alles in 1/96 Zoll. Der Rand reicht für jeden üblichen Drucker
    const double Rand = 57, Oben = 49, Unten = 49, Fuss = 28; readonly List<DrawingVisual> seiten = new List<DrawingVisual>(); Size papier; public double Sp { get; private set; } public int Systeme { get; private set; } public int Takte { get; private set; } public readonly List<Rect> Feld = new List<Rect>(); // Feld: wo auf jeder Seite die Noten stehen
    static readonly Typeface fett = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), normal = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    public Notendruck(Lied lied, string titel, string wer, bool finger, bool namen, Size blatt) {
        papier = blatt.Width >= 280 && blatt.Height >= 280 && !double.IsInfinity(blatt.Width + blatt.Height) ? blatt : new Size(793.7, 1122.5); double w = papier.Width - 2 * Rand, h = papier.Height - Oben - Unten - Fuss; var n = new Notenblatt { OhneFinger = !finger, Namen = namen, Zuhoeren = true, Lied = lied };
        var kopf = new DrawingGroup(); double kopfH = 0; using (var d = kopf.Open()) { var t = Satz(titel, fett, 23, w, TextAlignment.Center); d.DrawText(t, new Point()); kopfH = t.Height; if (!string.IsNullOrEmpty(wer)) { var x = Satz(wer, normal, 13.5, w, TextAlignment.Right); d.DrawText(x, new Point(0, kopfH + 2)); kopfH += 2 + x.Height; } kopfH += 16; }
        // Üblich sind 7 bis 8 Millimeter je Notensystem. Etwas kleiner nur, wenn es eine Seite spart, etwas größer, wenn es keine kostet
        var best = Verteile(n, 7, w, h, kopfH); Sp = n.Linienabstand; int voll = best.Count; foreach (double sp in new[] { 6.65, 6.3 }) if (voll > 1 && best.Count == voll) { var s = Verteile(n, sp, w, h, kopfH); if (s.Count < voll) { best = s; Sp = n.Linienabstand; } }
        if (best.Count == voll) foreach (double sp in new[] { 7.7, 8.4 }) { var s = Verteile(n, sp, w, h, kopfH); if (s.Count > voll) break; best = s; Sp = n.Linienabstand; }
        Takte = best.Sum(s => s.Sum(t => t.Takte)); for (int i = 0; i < best.Count; i++) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) Male(d, best[i], i, best.Count, kopf, kopfH, w, h, titel); seiten.Add(v); Systeme += best[i].Count; } }
    class Teil { public Drawing Bild; public Rect R; public int Takte; }
    static List<List<Teil>> Verteile(Notenblatt n, double sp, double w, double h, double kopfH) {
        List<Teil> alle; for (int i = 0; ; i++) { alle = n.Systeme(sp, w).Select(b => new Teil { Bild = b.Value, R = b.Value.Bounds, Takte = b.Key }).ToList(); double hoch = alle.Max(t => t.R.Height); if (hoch <= h - kopfH || i == 4) break; sp = n.Linienabstand * (h - kopfH) / hoch * .99; } // was höher ist als die Seite, wird kleiner und nie abgeschnitten
        var seiten = new List<List<Teil>>(); double voll = double.MaxValue; foreach (var t in alle) { if (voll + Luft * n.Linienabstand + t.R.Height > h) { seiten.Add(new List<Teil>()); voll = (seiten.Count == 1 ? kopfH : 0) + t.R.Height; } else voll += Luft * n.Linienabstand + t.R.Height; seiten[seiten.Count - 1].Add(t); } return seiten; }
    const double Luft = 2.2; // zwischen zwei Systemen, in Linienabständen
    void Male(DrawingContext d, List<Teil> l, int nr, int von, Drawing kopf, double kopfH, double w, double h, string titel) {
        double y = Oben + (nr == 0 ? kopfH : 0), rest = h - (nr == 0 ? kopfH : 0) - l.Sum(t => t.R.Height), luft = l.Count < 2 ? 0 : Math.Max(Luft * Sp, Math.Min(rest / (l.Count - 1), (nr == von - 1 ? 4 : 7) * Sp)); if (nr == 0) { d.PushTransform(new TranslateTransform(Rand, Oben)); d.DrawDrawing(kopf); d.Pop(); }
        var feld = Rect.Empty; foreach (var t in l) { d.PushTransform(new TranslateTransform(Rand, y - t.R.Top)); d.DrawDrawing(t.Bild); d.Pop(); feld.Union(new Rect(Rand + t.R.X, y, t.R.Width, t.R.Height)); y += t.R.Height + luft; } Feld.Add(feld);
        double fy = papier.Height - Unten - 11; d.DrawText(Satz(Person.Programm, normal, 10, w / 3, TextAlignment.Left), new Point(Rand, fy)); d.DrawText(Satz(Spr.F("Seite {0} von {1}", nr + 1, von), normal, 10, w / 3, TextAlignment.Right), new Point(Rand + w * 2 / 3, fy)); if (nr > 0) { var t = Satz(titel, normal, 10, w / 3, TextAlignment.Center); t.MaxLineCount = 1; d.DrawText(t, new Point(Rand + w / 3, fy)); } }
    static FormattedText Satz(string t, Typeface art, double gr, double breit, TextAlignment wo) { return new FormattedText(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, art, gr, Brushes.Black) { MaxTextWidth = breit, MaxLineCount = 2, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = wo }; }
    public override DocumentPage GetPage(int nr) { if (nr < 0 || nr >= seiten.Count) return DocumentPage.Missing; var r = new Rect(papier); return new DocumentPage(seiten[nr], papier, r, r); }
    public override bool IsPageCountValid { get { return true; } } public override int PageCount { get { return seiten.Count; } } public override Size PageSize { get { return papier; } set { } } public override IDocumentPaginatorSource Source { get { return null; } }
}

partial class Notenblatt {
    public double Linienabstand { get { return sp; } } // zwischen zwei Notenlinien
    // Alle Systeme für ein Blatt dieser Breite, in Schwarz, dazu, wie viele Takte darin stehen. Ein Takt, der breiter ist als das Blatt, macht die Noten kleiner, statt über den Rand zu laufen
    public List<KeyValuePair<int, Drawing>> Systeme(double abstand, double breite) {
        sp = abstand; for (int i = 0; i < takte.Count; i++) sp = Math.Min(sp, breite / (KopfBreite(i) + (einzeln ? 0 : .6) + takte[i].Breite * .85)); zeilen.Clear(); Teile(breite / sp, false); return zeilen.Select(z => { Enger(z); return new KeyValuePair<int, Drawing>(z.Bis - z.Von, Schwarz(z.Bild)); }).ToList(); }
    // Auf dem Bildschirm sind alle Zeilen gleich hoch, damit beim Weiterblättern nichts springt. Auf Papier stehen die Notennamen dicht an ihren Noten, das spart Seiten
    void Enger(Zeile z) {
        bool mit = Namen; double o = obenR, u = untenL; Namen = false; Bild(z); if (mit) { var r = z.Bild.Bounds; double y = YR(0), yu = (einzeln ? y : YL(0)) + 4 * sp; obenR = (y - r.Top) / sp + .55; untenL = (r.Bottom - yu) / sp + .35; Namen = true; Bild(z); obenR = o; untenL = u; } Namen = mit; }
    // Farben helfen auf dem Bildschirm, auf Papier zählt der Kontrast. Halb Durchsichtiges würde beim Drucken außerdem zum Bild
    Drawing Schwarz(Drawing d) {
        var g = d as DrawingGroup; if (g != null) { var n = new DrawingGroup { Transform = g.Transform, ClipGeometry = g.ClipGeometry }; foreach (var k in g.Children) n.Children.Add(Schwarz(k)); n.Freeze(); return n; }
        var z = d as GlyphRunDrawing; if (z != null) { var n = new GlyphRunDrawing(Brushes.Black, z.GlyphRun); n.Freeze(); return n; }
        var f = d as GeometryDrawing; if (f != null) { Pen p = null; if (f.Pen != null) { p = f.Pen.Clone(); p.Brush = Brushes.Black; if (p.Thickness < 1.01) p.Thickness = sp * .12; } var n = new GeometryDrawing(f.Brush == null ? null : Brushes.Black, p, f.Geometry); n.Freeze(); return n; } return d; }
}

partial class Fenster {
    Button druckKnopf; Action<Func<Size, Notendruck>, string> druckProbe; // der Selbsttest nimmt die Seiten entgegen und öffnet nie den Dialog
    Button DruckKnopf() { var b = druckKnopf = Ui.Knopf("st-drucker", null, NotenDrucken); b.Background = Brushes.Transparent; b.Foreground = F.Text2; b.Padding = new Thickness(9, 8, 9, 8); b.Height = 34; /* nicht höher als die Zeile, sonst fehlt den Balken der Platz */ b.ToolTip = Ui.Text("Noten drucken", 13, F.Dunkel); return b; }
    void NotenDrucken() {
        if (lied == null || blatt.Lied == null) return; Pause(); var l = lied; bool finger = !blatt.OhneFinger, namen = tasten.Namen; string titel, wer = null; if (vorgabe != null) titel = Spr.T(vorgabe.Titel); else { var t = Titelteile(l.Datei == "" ? l.Titel : l.Datei); wer = t[0]; titel = t[1].Replace(" - ", " – "); }
        Func<Size, Notendruck> setze = g => new Notendruck(l, titel, wer, finger, namen, g); if (druckProbe != null) { druckProbe(setze, titel); return; } if (Program.Test) return;
        int seiten = 0; try { Dateidialog.Hier(() => { var p = new PrintDialog(); var wie = p.PrintTicket; if (wie != null) wie.PageOrientation = PageOrientation.Portrait; if (p.ShowDialog() != true) return false; var n = setze(new Size(p.PrintableAreaWidth, p.PrintableAreaHeight)); p.PrintDocument(n, titel); seiten = n.PageCount; return true; }); if (seiten > 0) Hinweis("st-drucker", Spr.N(seiten, "{0} Seite geht an den Drucker.", "{0} Seiten gehen an den Drucker."), F.C("#6FD08C")); }
        catch (PrintingCanceledException) { } // etwa der Dateiname beim Drucken in eine PDF-Datei
        catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Das Drucken ging nicht. {0}", e.Message), F.C("#FF5D6C")); } }
}
}
