// Wohin die Vorschau schaut: aus dem Umriss eines Teils an Onnos Körper wird der Ausschnitt berechnet, der es groß zeigt und trotzdem erkennen lässt, wo es sitzt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class Ding {
    // Umriss mit allem, was sich bewegt, je Ebene. Mehrere Zeitpunkte, damit auch der weiteste Ausschlag im Bild bleibt
    public Rect Reich(string ebene) { var u = Rect.Empty; int n = Ruht(0) ? 1 : 12; for (int i = 0; i < n; i++) { var g = new DrawingGroup(); using (var d = g.Open()) Male(d, 0, ebene, i * .43); u.Union(g.Bounds); } return u; }
    // Schattenriss einer Ebene als eine einzige Form: damit wirft ein Schal einen weichen Schatten auf die Brust. Feines Gefussel zählt nicht mit
    readonly Dictionary<string, Geometry> risse = new Dictionary<string, Geometry>(); public Geometry Riss(string ebene) { Geometry r; if (risse.TryGetValue(ebene, out r)) return r; var g = new GeometryGroup { FillRule = FillRule.Nonzero }; List<Zug> l; if (Ebenen.TryGetValue(ebene, out l)) Risse(g, l, Matrix.Identity); g.Freeze(); return risse[ebene] = g; }
    void Risse(GeometryGroup g, List<Zug> l, Matrix m) {
        foreach (var z in l) { if (z.Art == 'g') { if (z.Text == "nacht" || z.Text == "fall" || z.Text == "deck" && z.W[0] < .6) continue; for (int i = 0; i < (z.Text == "wdh" ? Math.Min(60, z.W[0]) : 1); i++) Risse(g, z.Kinder, z.Text == "lage" ? Lage(z.W).Value * m : z.Text == "wdh" ? new Matrix(1, 0, 0, 1, z.W[1] * i, z.W[2] * i) * m : m); continue; }
            if (z.G == null || Ton_(z.Farbe, 0).A < 150) continue; var f = z.Art == 'l' ? z.G.GetWidenedPathGeometry(new Pen(Brushes.Black, z.Breite) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }) : PathGeometry.CreateFromGeometry(z.G); if (z.Art != 'l' && f.Figures.Count > 12) continue; f.FillRule = FillRule.Nonzero; f.Transform = new MatrixTransform(m); g.Children.Add(f); } }
}
static class Blick {
    // So viel von Onno ist mindestens zu sehen: beim Hut die Augen, bei der Brille das Gesicht, beim Schal Kinn und Brust ...
    static readonly Dictionary<string, Rect> dabei = new Dictionary<string, Rect> { { "hut", new Rect(-38, -198, 126, 74) }, { "brille", new Rect(-38, -200, 128, 82) }, { "bart", new Rect(-32, -186, 124, 76) }, { "hals", new Rect(-44, -160, 131, 84) }, { "koerper", new Rect(-68, -150, 126, 140) }, { "ruecken", new Rect(-62, -172, 148, 134) }, { "fuss", new Rect(-36, -46, 88, 54) }, { "freund", new Rect(-74, -128, 84, 134) } };
    static readonly Dictionary<Ding, Rect> auf = new Dictionary<Ding, Rect>();
    public static double Abstand(Ding d) { return Math.Max(112, Math.Min(165, d.Umriss.Right + 100)); } // so weit links von Onno steht ein Freund
    // Das Teil am ruhig stehenden Onno, Füße bei 0/0
    static Rect Teil(Ding d) {
        var u = Rect.Empty; foreach (var e in d.Ebenen.Keys.ToArray()) { var r = d.Reich(e); if (r.IsEmpty) continue; if (d.Platz == "koerper" && e == "vorn") r.Intersect(new Rect(-58, -132, 110, 115)); u.Union(r); } if (u.IsEmpty) return u;
        if (d.Platz == "fuss") { var l = u; l.Offset(-12, -2); u.Offset(14, -2); u.Union(l); } if (d.Platz == "freund") u.Offset(-Abstand(d), 6); return u; }
    public static Rect Auf(Ding d) { Rect r; if (auf.TryGetValue(d, out r)) return r; r = Teil(d); Rect m; if (dabei.TryGetValue(d.Platz, out m)) r.Union(m); r.Inflate(r.Width * .05 + 2, r.Height * .05 + 2); return auf[d] = r; }
    // Derselbe Ausschnitt, der mitgeht, wenn Onno sich dreht, nickt oder verbeugt
    public static Rect Auf(Ding d, Vogel v) { var r = Auf(d); if (d.Platz == "freund") return r; var m = v.Wo(d.Platz, new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); return new Rect(m.X - r.Width / 2, m.Y - r.Height / 2, r.Width, r.Height); }
    // Onno so zeichnen, dass der Ausschnitt die Fläche füllt
    public static void Male(DrawingContext d, Stueck s, Vogel v, Rect r, double b, double h, double uhr) {
        double sk = Math.Min(b / r.Width, h / r.Height), mx = b / 2 - (r.X + r.Width / 2) * sk, boden = h / 2 - (r.Y + r.Height / 2) * sk;
        if (s.D.Platz == "freund") { d.PushTransform(new MatrixTransform(sk, 0, 0, sk, mx - Abstand(s.D) * sk, boden + 6 * sk)); foreach (var e in new[] { "hinten", "vorn", "ueber" }) s.Male(d, e, uhr); d.Pop(); }
        v.Male(d, boden, mx, sk); }
}
}
