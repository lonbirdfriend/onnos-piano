// Was hinter einem großen Fenster im Fenster liegt, wird einmal fotografiert statt in jedem Bild neu gemalt.
// WPF malt sonst alles Verdeckte mit: Ohne Grafikkarte war das mehr als die Hälfte der Rechenzeit in Teestube und Spielhalle.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klavier {
// Rahmen, der unter einem deckenden Kind ein Loch lässt
class Rahmen : Border {
    public FrameworkElement Deckt; Rect loch = Rect.Empty;
    public Rahmen() { LayoutUpdated += (s, e) => { if (!IsVisible) return; var r = Ort(); if (r != loch) { loch = r; InvalidateVisual(); } }; }
    Rect Ort() { if (Deckt == null || !IsAncestorOf(Deckt) || !Deckt.IsVisible || Deckt.ActualWidth < 40 || Deckt.ActualHeight < 40) return Rect.Empty; var r = Deckt.TransformToAncestor(this).TransformBounds(new Rect(Deckt.RenderSize)); r.Inflate(-2, -2); r.Intersect(new Rect(RenderSize)); return r; }
    protected override void OnRender(DrawingContext d) {
        if (loch.IsEmpty || Background == null || BorderThickness.Left > 0) { base.OnRender(d); return; }
        var g = Geometry.Combine(new RectangleGeometry(new Rect(RenderSize), CornerRadius.TopLeft, CornerRadius.TopLeft), new RectangleGeometry(loch), GeometryCombineMode.Exclude, null, .05, ToleranceType.Absolute); g.Freeze(); d.DrawGeometry(Background, null, g); }
}
// Große ruhende Hintergründe als Bild in Gerätepixeln, die letzten paar bleiben im Speicher
static class Foto {
    static readonly List<Tuple<string, ImageSource>> alle = new List<Tuple<string, ImageSource>>();
    // Gerätepixel je Einheit im Element, mit Bildschirmskalierung und Viewbox
    public static double Dichte(FrameworkElement e) { var q = PresentationSource.FromVisual(e); return q == null || q.RootVisual == null || q.CompositionTarget == null ? 0 : Math.Abs(e.TransformToAncestor(q.RootVisual).TransformBounds(new Rect(0, 0, 1000, 1000)).Width / 1000 * q.CompositionTarget.TransformToDevice.M11); }
    // Eine ruhende Ebene als Bild in Gerätepixeln, nur so groß wie nötig
    public static DrawingVisual Flach(DrawingVisual v, double m) {
        var u = v.ContentBounds; if (u.IsEmpty || m < .05) return v; int x = (int)Math.Floor(u.X * m) - 1, y = (int)Math.Floor(u.Y * m) - 1, b = (int)Math.Ceiling(u.Right * m) + 1 - x, h = (int)Math.Ceiling(u.Bottom * m) + 1 - y; if (b > 3000 || h > 3000) return v; var bild = new RenderTargetBitmap(b, h, 96, 96, PixelFormats.Pbgra32); var g = new DrawingVisual(); using (var d = g.RenderOpen()) { d.PushTransform(new MatrixTransform(m, 0, 0, m, -x, -y)); d.DrawDrawing(v.Drawing); d.Pop(); }
        bild.Render(g); bild.Freeze(); var r = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(r, BitmapScalingMode.NearestNeighbor); using (var d = r.RenderOpen()) d.DrawImage(bild, new Rect(x / m, y / m, b / m, h / m)); return r; }
    // Zeichnet malen() auf eine Fläche von w mal h, die im Element e auf breit skaliert erscheint
    public static void Male(DrawingContext d, FrameworkElement e, string name, double w, double h, double breit, Action<DrawingContext> malen) {
        double m = Program.Test && !Messung.An ? 0 : Dichte(e) * breit / w; int pw = (int)Math.Round(w * m), ph = (int)Math.Round(h * m); if (pw < 8 || ph < 8 || pw > 4000 || ph > 4000) { malen(d); return; }
        name += "|" + pw + "|" + ph; int i = alle.FindIndex(x => x.Item1 == name); Tuple<string, ImageSource> f; if (i >= 0) { f = alle[i]; alle.RemoveAt(i); } else { var v = new DrawingVisual(); using (var c = v.RenderOpen()) { c.PushTransform(new ScaleTransform(pw / w, ph / h)); malen(c); c.Pop(); } var b = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); f = Tuple.Create(name, (ImageSource)b); if (alle.Count > 5) alle.RemoveAt(0); }
        alle.Add(f); d.DrawImage(f.Item2, new Rect(0, 0, w, h)); }
}
class Unterlage : FrameworkElement {
    readonly ImageSource bild; readonly Rect platte; readonly double tasten; static readonly Brush dunkel = F.B("#CC060C14");
    public Unterlage(ImageSource bild, Rect platte, double tasten) { this.bild = bild; this.platte = platte; this.tasten = tasten; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; Action<double, double, double, double> streifen = (l, o, r, u) => { if (r - l < .5 || u - o < .5) return; d.PushClip(F.Kasten(new Rect(l, o, r - l, u - o))); d.DrawImage(bild, new Rect(0, 0, w, h)); d.Pop(); };
        streifen(0, 0, w, platte.Top); streifen(0, platte.Top, platte.Left, platte.Bottom); streifen(platte.Right, platte.Top, w, platte.Bottom); streifen(0, platte.Bottom, w, Math.Max(platte.Bottom, tasten)); double t = Math.Max(platte.Bottom, tasten); if (h > t) d.DrawRectangle(dunkel, null, new Rect(0, t, w, h - t)); }
}
partial class Fenster {
    // ---------- Sparstufe ----------
    // Schafft eine Seite die 60 Bilder nicht, wird dort an Nebensachen gespart, und zwar für länger. Später wird es noch einmal versucht, immer seltener. Bilder werden nicht ausgelassen: gemessen macht das den Lauf auf schwachen Rechnern unruhiger
    double bildDauer = .016, stubeRest, grossRest; bool stubeBild; public static int BildNr; public static bool Sparen; double gerollt = -9; TimeSpan bildAlt, bildDran; int traege; readonly Dictionary<string, double[]> halb = new Dictionary<string, double[]>();
    string BildOrt { get { return titel != null ? "titel" : ruhe != null ? "ruhe" : auswertung != null ? "auswertung" : automat != null ? "spiel" : stube != null ? stubeTab + stube.B.Drinnen : lied != null ? "noten" : tab; } }
    public bool Sparort { get { double[] h; return halb.TryGetValue(BildOrt, out h) && Jetzt < h[0]; } }
    bool Dran(TimeSpan rt) {
        if (rt == bildAlt) return false; double ab = (rt - bildAlt).TotalMilliseconds; bildAlt = rt; bool h = Sparort; if (h) traege = 0; else if (ab < 150) { traege = ab > 24 ? traege + 3 : Math.Max(0, traege - 1); if (traege > 45) { traege = 0; var o = BildOrt; double[] x; if (!halb.TryGetValue(o, out x)) halb[o] = x = new[] { 0, 30.0 }; x[1] = Math.Min(3600, x[1] * 3); x[0] = Jetzt + x[1]; h = true; if (o == "titel") Stand.Setze("spartitel", 12); } }
        double seit = (rt - bildDran).TotalMilliseconds; bildDran = rt; Sparen = h; OnnoBuehne.Reihum = h ? 3 : 2; bildDauer = Math.Min(.1, seit / 1000); if (titel != null && !titel.Bereit) titel.Bereit = klangDa; BildNr++; return true; }
#if NETZ
    // Zwischen zwei Bildern: Die Seite ruft das alle paar Millisekunden auf, solange ein Lied läuft (Netz.Zwischendurch)
    bool tonAn; void Tontakt() { if (tonAn || Program.Test && !Messung.An) return; tonAn = true; Netz.Zwischendurch = () => { if (laeuft) { Vorruecken(); if (!laeuft) Zeichne(); } if (!laeuft) { tonAn = false; Netz.Zwischendurch = null; } }; }
#else
    System.Threading.Thread tonFaden; volatile bool tonAn; int tonWartet; [System.Runtime.InteropServices.DllImport("winmm")] static extern int timeBeginPeriod(int ms); [System.Runtime.InteropServices.DllImport("winmm")] static extern int timeEndPeriod(int ms);
    void Tontakt() {
        tonAn = true; if (tonFaden != null || Program.Test && !Messung.An) return; Action rueck = () => { tonWartet = 0; if (laeuft) { Vorruecken(); if (!laeuft) Zeichne(); } else tonAn = false; };
        tonFaden = new System.Threading.Thread(() => { timeBeginPeriod(1); while (tonAn) { System.Threading.Thread.Sleep(6); if (System.Threading.Interlocked.Exchange(ref tonWartet, 1) == 0) Dispatcher.BeginInvoke(DispatcherPriority.Send, rueck); } timeEndPeriod(1); Dispatcher.BeginInvoke(new Action(() => { tonFaden = null; if (laeuft) Tontakt(); })); }) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }; tonFaden.Start(); }
#endif
    DispatcherTimer ruheUhr; bool liegtDrunter; Brush grundFarbe;
    // Kurz nach dem Aufblenden: Foto machen, das Echte dahinter ausblenden. Die Klaviatur bleibt echt, damit gedrückte Tasten weiter leuchten
    void DeckeRuht() {
        DeckeWach(); if (Program.Test && !Messung.An) return; if (ruheUhr == null) { ruheUhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) }; ruheUhr.Tick += (s, e) => { ruheUhr.Stop(); Fotografiere(); }; } ruheUhr.Stop(); ruheUhr.Start(); }
    void Fotografiere() {
        var alles = Content as Grid; if (liegtDrunter || alles == null || decke.Visibility != Visibility.Visible || decke.Children.Count < 2 || stube == null && automat == null && auswertung == null || titel != null) return; var g = (DockPanel)alles.Children[0]; var zu = decke.Children[0] as Border; var box = decke.Children[decke.Children.Count - 1] as Viewbox; var rahmen = box == null ? null : box.Child as FrameworkElement; if (zu == null || rahmen == null || ActualWidth < 50) return;
        var platte = rahmen.TransformToAncestor(decke).TransformBounds(new Rect(rahmen.RenderSize)); platte.Inflate(-30, -30); if (platte.IsEmpty) return; double w = alles.ActualWidth, h = alles.ActualHeight, oben = tasten.TransformToAncestor(alles).Transform(new Point(0, 0)).Y; var m = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice; int pw = (int)Math.Round(w * m.M11), ph = (int)Math.Round(h * m.M22);
        var b = new RenderTargetBitmap(pw, ph, 96 * m.M11, 96 * m.M22, PixelFormats.Pbgra32); var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawRectangle(Background, null, new Rect(0, 0, w, h)); b.Render(v); b.Render(g); v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawRectangle(zu.Background, null, new Rect(0, 0, w, h)); b.Render(v); b.Freeze();
        liegtDrunter = true; grundFarbe = Background; Background = F.Nacht; zu.Background = null; zu.Child = new Unterlage(b, platte, oben); foreach (UIElement x in g.Children) if (x != tasten) x.Opacity = 0; if (platte.Bottom > oben) tasten.Clip = F.Kasten(new Rect(0, platte.Bottom - oben, w, Math.Max(0, h - platte.Bottom)));
    }
    void DeckeWach() {
        if (ruheUhr != null) ruheUhr.Stop(); if (!liegtDrunter) return; liegtDrunter = false; Background = grundFarbe; tasten.Clip = null; foreach (UIElement x in ((DockPanel)((Grid)Content).Children[0]).Children) x.Opacity = 1;
        var zu = decke.Children.Count > 0 ? decke.Children[0] as Border : null; if (zu != null && zu.Child is Unterlage) { zu.Child = null; zu.Background = F.B("#CC060C14"); } }
}
}
