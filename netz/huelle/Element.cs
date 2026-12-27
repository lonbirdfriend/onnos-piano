// Der Baum: Visual, UIElement, FrameworkElement. Messen und Anordnen folgen den Regeln von WPF, damit jede Seite genauso sitzt wie im Windows-Programm
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows.Media {
public abstract class Visual : DependencyObject {
    internal Visual Eltern; internal Inhalt Bild; internal Vector Lage; // Lage: Versatz im Elternteil
    internal Wert Deck = new Wert(1); internal Geometry Schnitt; internal Rect? Fach; internal Brush Maske; internal BitmapCache Puffer; // Fach: Rechteck, über das nichts hinausragt
    internal Spur Spur; // was von ihm zuletzt auf der Leinwand stand (Leinwand.cs)
    protected virtual int VisualChildrenCount { get { return 0; } } protected virtual Visual GetVisualChild(int i) { throw new ArgumentOutOfRangeException("i"); }
    internal int KinderZahl { get { return VisualChildrenCount; } } internal Visual Kind(int i) { return GetVisualChild(i); }
    protected void AddVisualChild(Visual v) { if (v == null) return; if (v.Eltern != null) throw new InvalidOperationException("Das Element hängt schon woanders: " + v.GetType().Name + " in " + v.Eltern.GetType().Name); v.Eltern = this; Unruhe(); if (Wurzel() is Wurzelbild) Baum.Kommt(v); }
    protected void RemoveVisualChild(Visual v) { if (v == null || v.Eltern != this) return; bool drin = Wurzel() is Wurzelbild; v.Eltern = null; Unruhe(); if (drin) Baum.Geht(v); }
    internal void Haenge(Visual v) { AddVisualChild(v); } internal void Loese(Visual v) { RemoveVisualChild(v); }
    internal Visual Wurzel() { var v = this; while (v.Eltern != null) v = v.Eltern; return v; }
    internal static void Unruhe() { Leinwand.Unruhig = true; }
    internal virtual bool Zeigt { get { return true; } } internal virtual Transform Dreh { get { return null; } } internal virtual Point Drehpunkt { get { return new Point(); } }
    // Abbildung ins Elternteil
    internal Matrix InsEltern() { var t = Dreh; if (t == null) return new Matrix(1, 0, 0, 1, Lage.X, Lage.Y); var m = t.Value; if (m.IsIdentity) return new Matrix(1, 0, 0, 1, Lage.X, Lage.Y); var p = Drehpunkt; if (p.X != 0 || p.Y != 0) { var a = new Matrix(1, 0, 0, 1, -p.X, -p.Y); a.Append(m); a.Translate(p.X, p.Y); m = a; } m.Translate(Lage.X, Lage.Y); return m; }
    internal Matrix Bis(Visual oben) { var m = Matrix.Identity; for (var v = this; v != oben; v = v.Eltern) { if (v == null) throw new InvalidOperationException("Kein gemeinsamer Vorfahr"); m.Append(v.InsEltern()); } return m; }
    public bool IsAncestorOf(DependencyObject d) { return ((Visual)d).IsDescendantOf(this); } public bool IsDescendantOf(DependencyObject d) { for (var v = this; v != null; v = v.Eltern) if (v == d) return true; return false; }
    public GeneralTransform TransformToAncestor(Visual v) { return new MatrixTransform(Bis(v)); }
    public GeneralTransform TransformToVisual(Visual v) { var o = v.Bis(null); if (o.HasInverse) o.Invert(); var m = Bis(null); m.Append(o); return new MatrixTransform(m); }
    public Point PointToScreen(Point p) { return Bis(null).Transform(p); }
    protected virtual HitTestResult HitTestCore(PointHitTestParameters p) { return Bild != null && Bild.Trifft(p.HitPoint) ? new PointHitTestResult(this, p.HitPoint) : null; } internal HitTestResult Triff(Point p) { return HitTestCore(new PointHitTestParameters(p)); }
}
public class ContainerVisual : Visual {
    readonly VisualCollection kinder; public ContainerVisual() { kinder = new VisualCollection(this); } public VisualCollection Children { get { return kinder; } }
    protected override int VisualChildrenCount { get { return kinder.Count; } } protected override Visual GetVisualChild(int i) { return kinder[i]; }
    public double Opacity { get { return Deck.Fest; } set { if (Deck.Fest == value) return; Deck.Fest = value; Unruhe(); } } public Vector Offset { get { return Lage; } set { if (Lage == value) return; Lage = value; Unruhe(); } } public Geometry Clip { get { return Schnitt; } set { Schnitt = value; Unruhe(); } }
    Transform dreh; Horch dh; public Transform Transform { get { return dreh; } set { dreh = value; dh = Horch.Auf(value, Unruhe); Unruhe(); } } internal override Transform Dreh { get { return dreh; } }
    public Rect ContentBounds { get { return Bild == null ? Rect.Empty : Bild.Enge; } } public Rect DescendantBounds { get { var r = Rect.Empty; for (int i = 0; i < kinder.Count; i++) r.Union(Alles(kinder[i], true)); return r; } }
    internal static Rect Alles(Visual v, bool eng = false) { var r = v.Bild == null ? Rect.Empty : eng ? v.Bild.Enge : v.Bild.Grenzen; for (int i = 0; i < v.KinderZahl; i++) r.Union(Alles(v.Kind(i), eng)); if (v.Schnitt != null && !r.IsEmpty) r.Intersect(v.Schnitt.Bounds); if (r.IsEmpty) return r; return Rect.Transform(r, v.InsEltern()); }
}
public class DrawingVisual : ContainerVisual { public DrawingContext RenderOpen() { return new DrawingContext(i => { Bild = i; i.Fuer(this); Unruhe(); }); } public DrawingGroup Drawing { get { return Bild == null ? null : Bild.AlsGruppe(); } } }
public sealed class VisualCollection : System.Collections.ICollection { readonly Visual von; readonly List<Visual> l = new List<Visual>(); public VisualCollection(Visual v) { von = v; } public int Count { get { return l.Count; } } public Visual this[int i] { get { return l[i]; } set { if (l[i] == value) return; von.Loese(l[i]); l[i] = value; von.Haenge(value); } }
    public int Add(Visual v) { von.Haenge(v); l.Add(v); return l.Count - 1; } public void Insert(int i, Visual v) { von.Haenge(v); l.Insert(i, v); } public void Remove(Visual v) { if (l.Remove(v)) von.Loese(v); } public void RemoveAt(int i) { var v = l[i]; l.RemoveAt(i); von.Loese(v); } public void Clear() { var a = l.ToArray(); l.Clear(); foreach (var v in a) von.Loese(v); } public bool Contains(Visual v) { return l.Contains(v); }
    public System.Collections.IEnumerator GetEnumerator() { return l.GetEnumerator(); } public void CopyTo(Array a, int i) { ((System.Collections.ICollection)l).CopyTo(a, i); } public bool IsSynchronized { get { return false; } } public object SyncRoot { get { return l; } } }
// Hält eine Meldung fest, solange der Besitzer lebt (Freezable merkt sich Zuhörer nur schwach)
class Horch : IHorcher { readonly Action a; Horch(Action x) { a = x; } public void Veraltet() { a(); } public static Horch Auf(Freezable f, Action a) { if (f == null || f.IsFrozen) return null; var h = new Horch(a); f.Horche(h); return h; } }
public class HitTestResult { public DependencyObject VisualHit { get; internal set; } } public class PointHitTestResult : HitTestResult { public Point PointHit; public PointHitTestResult(Visual v, Point p) { VisualHit = v; PointHit = p; } }
public class HitTestParameters { } public class PointHitTestParameters : HitTestParameters { public Point HitPoint { get; private set; } public PointHitTestParameters(Point p) { HitPoint = p; } } public class GeometryHitTestParameters : HitTestParameters { internal readonly Geometry Form; public GeometryHitTestParameters(Geometry g) { Form = g; } }
public enum HitTestResultBehavior { Stop, Continue } public enum HitTestFilterBehavior { ContinueSkipChildren = 2, ContinueSkipSelfAndChildren = 0, ContinueSkipSelf = 4, Continue = 6, Stop = 8 } public delegate HitTestResultBehavior HitTestResultCallback(HitTestResult r); public delegate HitTestFilterBehavior HitTestFilterCallback(DependencyObject d);
public static class VisualTreeHelper {
    public static DrawingGroup GetDrawing(Visual v) { return v == null || v.Bild == null ? null : v.Bild.AlsGruppe(); } public static DependencyObject GetParent(DependencyObject d) { return ((Visual)d).Eltern; } public static int GetChildrenCount(DependencyObject d) { return ((Visual)d).KinderZahl; } public static DependencyObject GetChild(DependencyObject d, int i) { return ((Visual)d).Kind(i); }
    public static HitTestResult HitTest(Visual v, Point p) { return Such(v, p, null); }
    internal static HitTestResult Such(Visual v, Point p, HitTestFilterCallback nur) { // p in den Maßen von v
        if (!v.Zeigt) return null; if (v.Fach != null && !v.Fach.Value.Contains(p)) return null; if (v.Schnitt != null && !v.Schnitt.Enthaelt(p)) return null; var f = nur == null ? HitTestFilterBehavior.Continue : nur(v); if (f == HitTestFilterBehavior.ContinueSkipSelfAndChildren) return null;
        if (f != HitTestFilterBehavior.ContinueSkipChildren) for (int i = v.KinderZahl - 1; i >= 0; i--) { var k = v.Kind(i); var m = k.InsEltern(); if (!m.HasInverse) continue; m.Invert(); var r = Such(k, m.Transform(p), nur); if (r != null) return r; }
        if (f == HitTestFilterBehavior.ContinueSkipSelf) return null; var e = v.Triff(p); return e != null && (v is System.Windows.Controls.ScrollViewer || ImUmfang(v, p)) ? e : null; }
    // WPF fragt HitTestCore nur, wenn der Punkt im Umfang des Elements samt Kindern liegt. Ohne das finge ein Element, das immer Ja sagt, Klicks auf der ganzen Seite ab
    static bool ImUmfang(Visual v, Point p) { if (!v.Zeigt || v.Fach != null && !v.Fach.Value.Contains(p) || v.Schnitt != null && !v.Schnitt.Enthaelt(p)) return false; if (v.Bild != null && v.Bild.Grenzen.Contains(p)) return true; for (int i = v.KinderZahl - 1; i >= 0; i--) { var k = v.Kind(i); var m = k.InsEltern(); if (!m.HasInverse) continue; m.Invert(); if (ImUmfang(k, m.Transform(p))) return true; } return false; }
    // Mit einer Form statt eines Punkts: Es genügt dem Programm, die Umrisse über ihre Rechtecke und Stichpunkte zu prüfen
    public static void HitTest(Visual v, HitTestFilterCallback nur, HitTestResultCallback und, HitTestParameters p) { var pp = p as PointHitTestParameters; if (pp != null) { var r = Such(v, pp.HitPoint, nur); if (r != null) und(r); return; } var g = ((GeometryHitTestParameters)p).Form; FormSuch(v, g, Matrix.Identity, nur, und); }
    static bool FormSuch(Visual v, Geometry g, Matrix m, HitTestFilterCallback nur, HitTestResultCallback und) { if (!v.Zeigt) return true; var f = nur == null ? HitTestFilterBehavior.Continue : nur(v); if (f == HitTestFilterBehavior.Stop) return false; if (f == HitTestFilterBehavior.ContinueSkipSelfAndChildren) return true;
        if (f != HitTestFilterBehavior.ContinueSkipChildren) for (int i = v.KinderZahl - 1; i >= 0; i--) { var k = v.Kind(i); var km = k.InsEltern(); km.Append(m); if (!FormSuch(k, g, km, nur, und)) return false; }
        if (f == HitTestFilterBehavior.ContinueSkipSelf || v.Bild == null) return true; var r = v.Bild.Grenzen; if (r.IsEmpty) return true; r = Rect.Transform(r, m); r.Intersect(g.Bounds); if (r.IsEmpty) return true; var um = m; if (!um.HasInverse) return true; um.Invert();
        for (int y = 0; y <= 6; y++) for (int x = 0; x <= 6; x++) { var q = new Point(r.X + r.Width * x / 6, r.Y + r.Height * y / 6); if (g.Enthaelt(q) && v.Bild.Trifft(um.Transform(q))) return und(new HitTestResult { VisualHit = v }) == HitTestResultBehavior.Continue; } return true; }
}
public class CacheMode : Animatable { } public class BitmapCache : CacheMode { public double RenderAtScale { get; set; } public BitmapCache() { RenderAtScale = 1; } public BitmapCache(double g) { RenderAtScale = g; } }
}
namespace System.Windows.Media.Effects { public abstract class Effect : Animatable { } }

namespace System.Windows {
public enum Visibility { Visible, Hidden, Collapsed } public enum HorizontalAlignment { Left, Center, Right, Stretch } public enum VerticalAlignment { Top, Center, Bottom, Stretch }
public class SizeChangedInfo { public Size NewSize, PreviousSize; public bool WidthChanged, HeightChanged; } public class SizeChangedEventArgs : RoutedEventArgs { public Size NewSize { get; internal set; } public Size PreviousSize { get; internal set; } public bool WidthChanged { get { return NewSize.Width != PreviousSize.Width; } } public bool HeightChanged { get { return NewSize.Height != PreviousSize.Height; } } internal override void Rufe(Delegate d, object s) { ((SizeChangedEventHandler)d)(s, this); } } public delegate void SizeChangedEventHandler(object s, SizeChangedEventArgs e);
public interface IInputElement { bool Focus(); bool IsMouseOver { get; } bool CaptureMouse(); void ReleaseMouseCapture(); }
// Wer neu im Fenster ist, bekommt Loaded nach dem nächsten Anordnen; wer geht, bekommt Unloaded
static class Baum {
    static readonly List<FrameworkElement> neu = new List<FrameworkElement>(), fort = new List<FrameworkElement>();
    public static void Kommt(Visual v) { var u = v as UIElement; if (u != null) u.Vergessen(); var f = v as FrameworkElement; if (f != null) { fort.Remove(f); if (!f.IsLoaded) neu.Add(f); } for (int i = 0; i < v.KinderZahl; i++) Kommt(v.Kind(i)); }
    public static void Geht(Visual v) { Eingabe.Weg(v); var f = v as FrameworkElement; if (f != null) { neu.Remove(f); if (f.IsLoaded) fort.Add(f); } for (int i = 0; i < v.KinderZahl; i++) Geht(v.Kind(i)); }
    public static bool Melde() { if (neu.Count == 0 && fort.Count == 0) return false; var w = fort.ToArray(); fort.Clear(); foreach (var f in w) if (f.IsLoaded) f.LadeMeldung(false); var n = neu.ToArray(); neu.Clear(); foreach (var f in n) if (!f.IsLoaded) f.LadeMeldung(true); return true; }
}
// Reihe der Elemente, die neu gemessen oder angeordnet werden müssen: immer die obersten zuerst
static class Ordnung {
    // Oben im Baum zuerst. Jede Schlange liegt nach Tiefe in Fächern, sonst sucht jedes einzelne Element die ganze Liste ab, und die Liederliste braucht eine halbe Sekunde
    class Schlange { readonly HashSet<UIElement> drin = new HashSet<UIElement>(); List<UIElement> neu = new List<UIElement>(); readonly List<Queue<UIElement>> fach = new List<Queue<UIElement>>(); int ab; public int Count { get { return drin.Count; } }
        public void Add(UIElement u) { if (drin.Add(u)) neu.Add(u); }
        void Ins(UIElement u, int d) { while (fach.Count <= d) fach.Add(new Queue<UIElement>()); fach[d].Enqueue(u); if (d < ab) ab = d; }
        public UIElement Nimm() { if (neu.Count > 0) { foreach (var u in neu) { int d = Tiefe(u); if (d < 0) drin.Remove(u); else Ins(u, d); } neu.Clear(); }
            for (; ab < fach.Count; ) { if (fach[ab].Count == 0) { ab++; continue; } int hier = ab; var u = fach[ab].Dequeue(); int d = Tiefe(u); if (d < 0) { drin.Remove(u); continue; } if (d != hier) { Ins(u, d); continue; } drin.Remove(u); return u; } return null; } }
    static readonly Schlange messen = new Schlange(), legen = new Schlange(); static bool laeuft; static readonly System.Collections.Generic.List<WeakReference<UIElement>> hoerer = new System.Collections.Generic.List<WeakReference<UIElement>>();
    // Wer nach jedem Anordnen gerufen werden will. Nur lose gehalten, wie in WPF: Sonst bliebe jede alte Seite für immer im Speicher und würde weiter gefragt
    internal static void Hoert(UIElement u) { hoerer.Add(new WeakReference<UIElement>(u)); }
    static void Melde() { int n = 0, k = hoerer.Count; for (int i = 0; i < k; i++) { UIElement u; if (!hoerer[i].TryGetTarget(out u)) continue; hoerer[n++] = hoerer[i]; u.Angeordnet(); } hoerer.RemoveRange(n, k - n); }
    public static void Miss(UIElement u) { messen.Add(u); Leinwand.Unruhig = true; } public static void Leg(UIElement u) { legen.Add(u); Leinwand.Unruhig = true; }
    public static bool Offen { get { return messen.Count > 0 || legen.Count > 0; } }
    static int Tiefe(Visual v) { int n = 0; while (v.Eltern != null) { v = v.Eltern; n++; } return v is Wurzelbild ? n : -1; }
    public static void Los() { if (laeuft) return; laeuft = true; try { for (int runde = 0; runde < 12; runde++) { int n = 0; while (Offen && n++ < 20000) { UIElement u; while ((u = messen.Nimm()) != null) u.NachMessen(); while (messen.Count == 0 && (u = legen.Nimm()) != null) u.NachLegen(); } FrameworkElement.GroessenMelden(); if (Offen) continue; Melde(); if (!Offen) break; } } finally { laeuft = false; } }
}
public partial class UIElement : Visual, IInputElement, IAnimatable {
    // ---------- Aussehen ----------
    Visibility sicht; Transform dreh; Horch dh, sh; Point ursprung; bool enabled = true, treffbar = true, schneidet; Geometry clip;
    public Visibility Visibility { get { return sicht; } set { if (sicht == value) return; bool vorher = sicht == Visibility.Collapsed; sicht = value; if (vorher || value == Visibility.Collapsed) { neuMessen = true; Ordnung.Miss(this); var p = Ueber; if (p != null) p.InvalidateMeasure(); } Unruhe(); Eingabe.Nachsehen(); } }
    internal override bool Zeigt { get { return sicht == Visibility.Visible; } } public bool IsVisible { get { Visual v = this, l = this; for (; v != null; v = v.Eltern) { if (!v.Zeigt) return false; l = v; } return l is Wurzelbild && ((Wurzelbild)l).Offen; } }
    public double Opacity { get { return Deck.Jetzt; } set { if (Deck.Fest == value) return; Deck.Fest = value; if (!Deck.Liegt) Unruhe(); } }
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Neu("Opacity", o => ((UIElement)o).Opacity, (o, v) => ((UIElement)o).Opacity = (double)v, (o, v) => { var u = (UIElement)o; u.Deck.Bewegt = (double)v; u.Deck.Liegt = true; Unruhe(); }, o => { ((UIElement)o).Deck.Liegt = false; Unruhe(); });
    public Brush OpacityMask { get { return Maske; } set { Maske = value; Unruhe(); } } public Media.Effects.Effect Effect { get; set; } public CacheMode CacheMode { get { return Puffer; } set { Puffer = value as BitmapCache; Unruhe(); } }
    public Transform RenderTransform { get { return dreh ?? Transform.Identity; } set { dreh = value; dh = Horch.Auf(value, Unruhe); Unruhe(); } } public Point RenderTransformOrigin { get { return ursprung; } set { ursprung = value; Unruhe(); } } internal override Transform Dreh { get { return dreh; } } internal override Point Drehpunkt { get { return new Point(ursprung.X * RenderSize.Width, ursprung.Y * RenderSize.Height); } }
    public Geometry Clip { get { return clip; } set { clip = value; sh = Horch.Auf(value, () => { FachNeu(); Unruhe(); }); Schnitt = value; FachNeu(); Unruhe(); } } public bool ClipToBounds { get { return schneidet; } set { schneidet = value; FachNeu(); Unruhe(); } }
    internal void FachNeu() { Rect? r = schneidet ? new Rect(RenderSize) : (Rect?)null; var g = LayoutFach(); if (g != null) { if (r == null) r = g; else { var a = r.Value; a.Intersect(g.Value); r = a; } } if (r != Fach) { Fach = r; Unruhe(); } } internal virtual Rect? LayoutFach() { return null; }
    public bool IsHitTestVisible { get { return treffbar; } set { treffbar = value; } } public bool IsEnabled { get { for (Visual v = this; v != null; v = v.Eltern) { var u = v as UIElement; if (u != null && !u.enabled) return false; } return true; } set { if (enabled == value) return; enabled = value; AnMelden(this); Eingabe.Nachsehen(); } } static void AnMelden(Visual v) { var u = v as UIElement; if (u != null) u.EnabledAnders(); for (int i = 0; i < v.KinderZahl; i++) AnMelden(v.Kind(i)); } internal virtual void EnabledAnders() { }
    public bool Focusable { get; set; } public bool AllowDrop { get; set; } public bool IsManipulationEnabled { get; set; } public bool SnapsToDevicePixels { get; set; }
    public void BeginAnimation(DependencyProperty p, AnimationTimeline t) { Bewegung.Beginne(this, p, t); }
    // ---------- Messen und Anordnen ----------
    internal UIElement Ueber { get { return InBox ?? Eltern as UIElement; } }
    internal bool neuMessen = true, neuLegen = true, neuMalen = true, misst, gemessen, gelegt; Size erlaubt; Rect platz; public Size DesiredSize { get; private set; } public Size RenderSize { get; set; } public bool IsMeasureValid { get { return !neuMessen; } } public bool IsArrangeValid { get { return !neuLegen; } }
    internal void Vergessen() { neuMessen = neuLegen = neuMalen = true; }
    public void InvalidateMeasure() { if (misst) return; neuMessen = true; if (Eltern == null && !(this is Wurzelbild)) return; Ordnung.Miss(this); if (!gemessen) { var p = Ueber; if (p != null && !p.neuMessen) p.InvalidateMeasure(); } } public void InvalidateArrange() { neuLegen = true; Ordnung.Leg(this); } public void InvalidateVisual() { if (neuMalen && neuLegen) { Ordnung.Leg(this); return; } neuMalen = true; InvalidateArrange(); }
    public void Measure(Size s) { if (double.IsNaN(s.Width) || double.IsNaN(s.Height)) throw new InvalidOperationException("Messen mit NaN: " + GetType().Name); if (sicht == Visibility.Collapsed) { if (!gemessen || s != erlaubt) { erlaubt = s; gemessen = true; neuMessen = true; } DesiredSize = new Size(); return; }
        if (!neuMessen && gemessen && s == erlaubt) return; erlaubt = s; gemessen = true; neuLegen = true; misst = true; Size d; try { d = MeasureCore(s); } finally { misst = false; } neuMessen = false; var alt = DesiredSize; DesiredSize = d; var p = Ueber; if (p != null && !p.misst) { if (alt != d) p.InvalidateMeasure(); Ordnung.Leg(this); /* von Hand gemessen: Bleibt die Größe gleich, legt sonst niemand den neuen Inhalt an seinen Platz */ } }
    public void Arrange(Rect r) { if (sicht == Visibility.Collapsed) { platz = r; gelegt = true; return; } if (neuMessen || !gemessen) Measure(gemessen ? erlaubt : r.Size); if (gelegt && !neuLegen && r == platz && !neuMalen) return; platz = r; gelegt = true; neuLegen = false; var alt = RenderSize; ArrangeCore(r); FachNeu(); if (alt != RenderSize || neuMalen) { neuMalen = false; Male(); } Unruhe(); }
    internal void Male() { var dc = new DrawingContext(i => { Bild = i.Leer ? null : i; i.Fuer(this); }); OnRender(dc); dc.Close(); Unruhe(); }
    internal void NachMessen() { if (!neuMessen) return; if (gemessen) Measure(erlaubt); if (neuLegen && gelegt) Ordnung.Leg(this); } internal void NachLegen() { if (!gelegt || !neuLegen && !neuMalen) return; Arrange(platz); }
    protected virtual Size MeasureCore(Size s) { return new Size(); } protected virtual void ArrangeCore(Rect r) { Lage = new Vector(r.X, r.Y); RenderSize = r.Size; } protected virtual void OnRender(DrawingContext d) { }
    public void UpdateLayout() { Ordnung.Los(); } EventHandler angeordnet; bool gemeldet; internal void Angeordnet() { var f = angeordnet; if (f != null) f(null, EventArgs.Empty); } public event EventHandler LayoutUpdated { add { angeordnet += value; if (!gemeldet) { gemeldet = true; Ordnung.Hoert(this); } } remove { angeordnet -= value; } }
    public Point TranslatePoint(Point p, UIElement e) { return TransformToVisual(e).Transform(p); }
}
interface IAnimatable { }
public class FrameworkElement : UIElement {
    public DependencyObject TemplatedParent { get { return null; } }
    double w = double.NaN, h = double.NaN, mw, mh, xw = double.PositiveInfinity, xh = double.PositiveInfinity; Thickness rand; HorizontalAlignment ha = HorizontalAlignment.Stretch; VerticalAlignment va = VerticalAlignment.Stretch; Size? ungekuerzt; bool kuerzt; Cursor cursor;
    void M() { InvalidateMeasure(); Oben(); } void Oben() { var p = Ueber; if (p != null) p.InvalidateMeasure(); }
    public double Width { get { return w; } set { if (w.Equals(value)) return; w = value; M(); } } public double Height { get { return h; } set { if (h.Equals(value)) return; h = value; M(); } } public double MinWidth { get { return mw; } set { if (mw == value) return; mw = value; M(); } } public double MinHeight { get { return mh; } set { if (mh == value) return; mh = value; M(); } } public double MaxWidth { get { return xw; } set { if (xw == value) return; xw = value; M(); } } public double MaxHeight { get { return xh; } set { if (xh == value) return; xh = value; M(); } }
    public Thickness Margin { get { return rand; } set { if (rand == value) return; rand = value; M(); } } public static readonly DependencyProperty MarginProperty = DependencyProperty.Neu("Margin", o => ((FrameworkElement)o).Margin, (o, v) => ((FrameworkElement)o).Margin = (Thickness)v);
    public HorizontalAlignment HorizontalAlignment { get { return ha; } set { if (ha == value) return; ha = value; InvalidateArrange(); } } public VerticalAlignment VerticalAlignment { get { return va; } set { if (va == value) return; va = value; InvalidateArrange(); } }
    public double ActualWidth { get { return RenderSize.Width; } } public double ActualHeight { get { return RenderSize.Height; } } public object Tag { get { return tag; } set { tag = value; TagAnders(); } } object tag; internal virtual void TagAnders() { } public object ToolTip { get; set; } public object DataContext { get; set; } public string Name { get; set; } public Style FocusVisualStyle { get; set; } public bool UseLayoutRounding { get; set; } public ResourceDictionary Resources { get; set; } public Style Style { get; set; }
    public Cursor Cursor { get { return cursor; } set { cursor = value; Eingabe.Nachsehen(); } }
    public DependencyObject Parent { get { return logisch ?? Eltern; } } internal DependencyObject logisch;
    struct Grenze { public double w0, w1, h0, h1; } Grenze G() { var g = new Grenze(); double a = Rund(xw), b = Rund(mw), l = Rund(w); double hoch = double.IsNaN(l) ? double.PositiveInfinity : l; g.w1 = Math.Max(Math.Min(hoch, a), b); g.w0 = Math.Max(Math.Min(a, double.IsNaN(l) ? 0 : l), b); a = Rund(xh); b = Rund(mh); l = Rund(h); hoch = double.IsNaN(l) ? double.PositiveInfinity : l; g.h1 = Math.Max(Math.Min(hoch, a), b); g.h0 = Math.Max(Math.Min(a, double.IsNaN(l) ? 0 : l), b); return g; }
    internal static double Punkte = 1; // Bildpunkte je Einheit, darauf wird gerundet (UseLayoutRounding gilt im ganzen Programm)
    internal static double Rund(double v) { if (double.IsNaN(v) || double.IsInfinity(v)) return v; return Math.Round(v * Punkte) / Punkte; } static Size Rund(Size s) { return new Size(Rund(s.Width), Rund(s.Height)); } static Thickness Rund(Thickness t) { return new Thickness(Rund(t.Left), Rund(t.Top), Rund(t.Right), Rund(t.Bottom)); }
    protected override Size MeasureCore(Size s) { var m = Rund(rand); double mx = m.Left + m.Right, my = m.Top + m.Bottom; var g = G(); double b = Math.Max(g.w0, Math.Min(Math.Max(0, s.Width - mx), g.w1)), t = Math.Max(g.h0, Math.Min(Math.Max(0, s.Height - my), g.h1)); var d = MeasureOverride(new Size(b, t)); d = new Size(Math.Max(d.Width, g.w0), Math.Max(d.Height, g.h0)); var ganz = d; bool kurz = false; if (d.Width > g.w1) { d.Width = g.w1; kurz = true; } if (d.Height > g.h1) { d.Height = g.h1; kurz = true; }
        double cw = d.Width + mx, ch = d.Height + my; if (cw > s.Width) { cw = s.Width; kurz = true; } if (ch > s.Height) { ch = s.Height; kurz = true; } var e = Rund(new Size(Math.Max(0, cw), Math.Max(0, ch))); ungekuerzt = kurz || cw < 0 || ch < 0 ? Rund(ganz) : (Size?)null; return e; }
    protected override void ArrangeCore(Rect r) { kuerzt = false; var m = Rund(rand); double mx = m.Left + m.Right, my = m.Top + m.Bottom; double aw = Math.Max(0, r.Width - mx), ah = Math.Max(0, r.Height - my); var d = ungekuerzt ?? new Size(Math.Max(0, DesiredSize.Width - mx), Math.Max(0, DesiredSize.Height - my)); if (Kleiner(aw, d.Width)) { kuerzt = true; aw = d.Width; } if (Kleiner(ah, d.Height)) { kuerzt = true; ah = d.Height; } if (ha != HorizontalAlignment.Stretch) aw = d.Width; if (va != VerticalAlignment.Stretch) ah = d.Height;
        var g = G(); double ew = Math.Max(d.Width, g.w1), eh = Math.Max(d.Height, g.h1); if (Kleiner(ew, aw)) { kuerzt = true; aw = ew; } if (Kleiner(eh, ah)) { kuerzt = true; ah = eh; } var alt = RenderSize; var ink = Rund(ArrangeOverride(new Size(aw, ah))); RenderSize = ink; double iw = Math.Min(ink.Width, g.w1), ih = Math.Min(ink.Height, g.h1); kuerzt |= Kleiner(iw, ink.Width) || Kleiner(ih, ink.Height); double kw = Math.Max(0, r.Width - mx), kh = Math.Max(0, r.Height - my); kuerzt |= Kleiner(kw, iw) || Kleiner(kh, ih);
        var o = Aus(kw, kh, iw, ih); Lage = new Vector(Rund(o.X + r.X + m.Left), Rund(o.Y + r.Y + m.Top)); slotW = kw; slotH = kh; innenX = iw; innenY = ih; if (alt != ink) Groesse(alt); }
    double slotW, slotH, innenX, innenY; static bool Kleiner(double a, double b) { return a < b - 1e-6; }
    Vector Aus(double kw, double kh, double iw, double ih) { var a = ha == HorizontalAlignment.Stretch && iw > kw ? HorizontalAlignment.Left : ha; var b = va == VerticalAlignment.Stretch && ih > kh ? VerticalAlignment.Top : va; return new Vector(a == HorizontalAlignment.Center || a == HorizontalAlignment.Stretch ? (kw - iw) / 2 : a == HorizontalAlignment.Right ? kw - iw : 0, b == VerticalAlignment.Center || b == VerticalAlignment.Stretch ? (kh - ih) / 2 : b == VerticalAlignment.Bottom ? kh - ih : 0); }
    internal override Rect? LayoutFach() { if (!kuerzt || this is Canvas || this is Wurzelbild) return null; var g = G(); bool max = Kleiner(g.w1, RenderSize.Width) || Kleiner(g.h1, RenderSize.Height); bool fach = Kleiner(slotW, innenX) || Kleiner(slotH, innenY); if (!max && !fach) return null; var r = new Rect(0, 0, max ? Math.Min(g.w1, 1e7) : 1e7, max ? Math.Min(g.h1, 1e7) : 1e7); if (fach) { var o = Aus(slotW, slotH, innenX, innenY); r.Intersect(new Rect(-o.X, -o.Y, slotW, slotH)); } return r; }
    protected virtual Size MeasureOverride(Size s) { return new Size(); } protected virtual Size ArrangeOverride(Size s) { return s; } internal Size MissInnen(Size s) { return MeasureOverride(s); }
    // Größenänderungen melden sich erst, wenn alles liegt
    static readonly List<KeyValuePair<FrameworkElement, Size>> anders = new List<KeyValuePair<FrameworkElement, Size>>(); void Groesse(Size alt) { for (int i = 0; i < anders.Count; i++) if (anders[i].Key == this) return; anders.Add(new KeyValuePair<FrameworkElement, Size>(this, alt)); }
    internal static void GroessenMelden() { while (anders.Count > 0) { var l = anders.ToArray(); anders.Clear(); foreach (var x in l) { var f = x.Key; if (f.RenderSize == x.Value) continue; f.OnRenderSizeChanged(new SizeChangedInfo { NewSize = f.RenderSize, PreviousSize = x.Value, WidthChanged = f.RenderSize.Width != x.Value.Width, HeightChanged = f.RenderSize.Height != x.Value.Height }); } } }
    protected virtual void OnRenderSizeChanged(SizeChangedInfo i) { var h = SizeChanged; if (h != null) h(this, new SizeChangedEventArgs { NewSize = i.NewSize, PreviousSize = i.PreviousSize, RoutedEvent = GroesseEreignis }); } static readonly RoutedEvent GroesseEreignis = new RoutedEvent("SizeChanged", 2);
    public event SizeChangedEventHandler SizeChanged; public event RoutedEventHandler Loaded, Unloaded; public event ToolTipEventHandler ToolTipOpening; internal bool TipFragen() { var h = ToolTipOpening; if (h == null) return true; var e = new ToolTipEventArgs(true) { Source = this, OriginalSource = this }; h(this, e); return !e.Handled; }
    public bool IsLoaded { get; private set; } internal void LadeMeldung(bool da) { IsLoaded = da; var h = da ? Loaded : Unloaded; if (h != null) h(this, new RoutedEventArgs(null) { Source = this, OriginalSource = this }); }
    public void BringIntoView() { for (Visual v = Eltern; v != null; v = v.Eltern) { var s = v as ScrollViewer; if (s != null) { s.Zeige(this); return; } } }
    public void SetBinding(DependencyProperty p, Data.BindingBase b) { ((Data.Binding)b).Binde(this, p); }
    // Schrift und Farbe erben von oben, bis jemand etwas anderes sagt
    internal static T Erbe<T>(Visual v, Func<UIElement, T> f, T sonst) where T : class { for (; v != null; v = v.Eltern) { var u = v as UIElement; if (u == null) continue; var x = f(u); if (x != null) return x; } return sonst; }
    internal static void ErbeNeu(Visual v, bool messen) { var t = v as TextBlock; if (t != null) t.Geerbt(messen); var s = v as Shapes.Shape; if (s == null) for (int i = 0; i < v.KinderZahl; i++) ErbeNeu(v.Kind(i), messen); }
}
public class Style { public Style() { } public Style(Type t) { } } public class ResourceDictionary { public object this[object k] { get { return null; } set { } } }
public class ToolTipEventArgs : RoutedEventArgs { public ToolTipEventArgs(bool auf) : base(null) { } } public delegate void ToolTipEventHandler(object s, ToolTipEventArgs e);
public static class LogicalTreeHelper { public static DrawingGroup GetDrawing(Visual v) { return v == null || v.Bild == null ? null : v.Bild.AlsGruppe(); } public static DependencyObject GetParent(DependencyObject d) { var f = d as FrameworkElement; return f == null ? null : f.Parent; } public static System.Collections.IEnumerable GetChildren(DependencyObject d) { var c = d as ContentControl; if (c != null) { if (c.Content != null) yield return c.Content; yield break; } var t = d as TextBlock; if (t != null) { foreach (var x in t.Inlines) yield return x; yield break; } var v = d as Visual; if (v != null) for (int i = 0; i < v.KinderZahl; i++) yield return v.Kind(i); } }
}
namespace System.Windows.Data {
public abstract class BindingBase { } public class Binding : BindingBase { readonly string pfad; public object Source; public Binding(string p) { pfad = p; }
    internal void Binde(FrameworkElement ziel, DependencyProperty p) { var c = (Control)Source; Action a = () => { object v = pfad == "Foreground" ? (object)c.Foreground : pfad == "FontSize" ? c.FontSize : c.Background; ziel.SetValue(p, v); }; c.Gebunden += a; a(); } }
}
namespace System.Windows.Controls.Primitives { public static class LayoutInformation { public static Geometry GetLayoutClip(FrameworkElement f) { var r = f.LayoutFach(); return r == null ? null : new RectangleGeometry(r.Value); } } }
