// Zimmer einrichten: große Bühne, kleine Leiste am gewählten Möbel, Ziehen aus der Liste, Einrasten, Rückgängig und Foto
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
// ---------- Auf der Bühne: greifen, ziehen, einrasten, loslassen. Alles in den 1000 mal 800 Einheiten des Zimmers ----------
partial class OnnoBuehne {
    public static bool Magnet { get { return Stand.Hole("raum:frei") == 0; } set { Stand.Setze("raum:frei", value ? 0 : 1); } }
    public Action Gegriffen, Zieht_; public Action<bool> Losgelassen; /* true: ein Stück kam dazu oder ging weg */ public bool Verborgen, Bewegt; bool neuDa, warDrin; Point griffOrt; Platziert statt; List<Tuple<Platziert, Vector>> mit = new List<Tuple<Platziert, Vector>>(); readonly List<double[]> linien = new List<double[]>();
    static readonly Rect ueberall = new Rect(-3000, -3000, 7000, 7000); bool Gezogen(Platziert p) { return zieht && !ziehtOnno && (p == Gewaehlt || mit.Any(t => t.Item1 == p)); } bool ZiehtMoebel { get { return zieht && Bewegt && !ziehtOnno; } } // Onno wird solange durchsichtig, er steht sonst gern im Weg
    public bool AmZiehen { get { return zieht; } } public int Linien { get { return linien.Count; } }

    // Genau getroffen zählt mehr als der Kasten drumherum: So kommt man auch an das Körbchen unter dem Tisch
    bool Trifft(Platziert p, Point m) { var u = p.Umriss; u.Inflate(8, 8); if (!u.Contains(m)) return false; var v = new DrawingVisual(); using (var d = v.RenderOpen()) Stellen(d, p, uhr); bool ja = false; VisualTreeHelper.HitTest(v, null, r => { ja = true; return HitTestResultBehavior.Stop; }, new GeometryHitTestParameters(new EllipseGeometry(m, 6, 6))); return ja; }
    public Platziert Unter(Point m) { var l = Moebel.OrderByDescending(Tiefe).ToList(); return l.FirstOrDefault(p => Trifft(p, m)) ?? l.FirstOrDefault(p => { var u = p.Umriss; u.Inflate(8, 8); return u.Contains(m); }); }

    // Kleinkram, der auf einem Möbel steht, gehört dazu
    public Platziert Traeger(Platziert p) { if (p.Art != "klein") return null; Platziert t = null; double unten = p.Umriss.Bottom; foreach (var b in Moebel) if (b.Art == "boden" && b != p) { var u = b.Umriss; if (u.Bottom > unten && p.X > u.Left && p.X < u.Right && p.Y > u.Top && (t == null || Tiefe(b) > Tiefe(t))) t = b; } return t; }
    public List<Platziert> Darauf(Platziert b) { return b.Art != "boden" ? new List<Platziert>() : Moebel.Where(x => Traeger(x) == b).ToList(); }

    public void Greif(Point m, bool aufOnno) {
        var t = Unter(m); statt = null; bool halt = Gewaehlt != null && Moebel.Contains(Gewaehlt) && t != Gewaehlt && Trifft(Gewaehlt, m); ziehtOnno = !halt && aufOnno && (t == null || Tiefe(t) < OrtY); if (halt) { statt = t; t = Gewaehlt; } Gewaehlt = ziehtOnno ? null : t; griffOrt = m; Bewegt = neuDa = Verborgen = false; warDrin = true; zieht = ziehtOnno || t != null;
        if (ziehtOnno) griff = new Vector(OrtX - m.X, OrtY - m.Y); else if (t != null) { griff = new Vector(t.X - m.X, t.Y - m.Y); Mitnehmen(t); } if (zieht && Gegriffen != null) Gegriffen(); if (Geaendert != null) Geaendert(); InvalidateVisual(); }
    // Rechtsklick wählt aus, ohne etwas zu bewegen. Danach steht die kleine Leiste am Möbel
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { base.OnMouseRightButtonDown(e); if (!Einrichten || zieht) return; var q = e.GetPosition(this); double k = ActualWidth / 1000; Waehle(new Point(q.X / k, q.Y / k)); }
    public Platziert Waehle(Point m) { Gewaehlt = Unter(m); if (Geaendert != null) Geaendert(); InvalidateVisual(); return Gewaehlt; }
    // Aus der Möbelleiste: hängt gleich an der Maus. Steht es schon im Zimmer, wird es von dort geholt
    public void Nimm(Platziert p, bool neu) { var u = p.Umriss; griff = new Vector(p.X - u.X - u.Width / 2, p.Y - u.Y - u.Height / 2); statt = null; ziehtOnno = false; neuDa = neu; warDrin = false; Bewegt = zieht = true; if (Gegriffen != null) Gegriffen(); mit.Clear(); if (!neu) Mitnehmen(p); Verborgen = true; Moebel.Remove(p); Gewaehlt = p; if (Geaendert != null) Geaendert(); }
    void Mitnehmen(Platziert p) { mit = Darauf(p).Select(x => Tuple.Create(x, new Vector(x.X - p.X, x.Y - p.Y))).ToList(); }

    public void Zieh(Point m, bool frei) {
        if (!zieht) return; if (!Bewegt) { if ((m - griffOrt).Length < (Einrichten ? 4 : 9)) return; Bewegt = true; if (ziehtOnno) V.Spiele("flug"); if (Geaendert != null) Geaendert(); } double x = m.X + griff.X, y = m.Y + griff.Y;
        if (ziehtOnno) { ortNeu = 1 + (int)Math.Max(80, Math.Min(920, x)) * 801 + (int)Math.Max(600, Math.Min(785, y)); Lage(); InvalidateVisual(); return; }
        var p = Gewaehlt; if (p == null) return; bool raus = m.X > 1030; if (raus != Verborgen) { Verborgen = raus; if (raus) Moebel.Remove(p); else if (!Moebel.Contains(p)) Moebel.Add(p); } linien.Clear();
        if (!raus) { warDrin = true; p.X = x; p.Y = y; if (p.Ebene != 0) p.Ebene = 0; p.Klemm(); if (Magnet && !frei) Einrasten(p); foreach (var t in mit) { t.Item1.X = p.X + t.Item2.X; t.Item1.Y = p.Y + t.Item2.Y; t.Item1.Klemm(); } }
        if (Zieht_ != null) Zieht_(); InvalidateVisual(); }

    public void LassLos() {
        if (!zieht) return; zieht = false; linien.Clear(); if (IsMouseCaptured) ReleaseMouseCapture(); bool anders = false; var p = Gewaehlt;
        if (ziehtOnno) { if (ortNeu > 0) Stand.Setze(Zimmer.OnnoOrt, ortNeu); ortNeu = 0; ziehtOnno = false; if (Bewegt) { V.Spiele("schuettel"); V.Streue(0, 3); } }
        else if (p != null && Verborgen && !neuDa && !warDrin) Moebel.Add(p); // nur in der Liste gewackelt
        else if (p != null && Verborgen) { Gewaehlt = null; if (!neuDa) { Fallen(p, mit.Select(t => t.Item1)); p.Weg(); anders = true; } }
        else if (p != null && Bewegt) { if (Magnet && p.Art == "klein") Landen(p); p.Merke(); foreach (var t in mit) t.Item1.Merke(); anders = neuDa; }
        else if (statt != null) Gewaehlt = statt;
        Verborgen = neuDa = Bewegt = false; statt = null; mit.Clear(); bool nurOnno = gehoben; gehoben = false; if (Losgelassen != null && !nurOnno) Losgelassen(anders); if (Geaendert != null) Geaendert(); InvalidateVisual(); }

    // Fällt der Tisch weg, landet die Teetasse daneben auf dem Boden und nicht in der Luft
    public void Fallen(Platziert von, IEnumerable<Platziert> was) { foreach (var x in was.ToList()) { x.Y += Math.Max(0, von.Umriss.Bottom - x.Umriss.Bottom); x.Merke(); } }
    // Kleinkram schwebt nicht: Er landet auf dem nächsten Möbel darunter oder auf dem Boden. Auf einem Wandbrett darf er stehen bleiben
    void Landen(Platziert p) {
        double unten = p.Umriss.Bottom; if (unten >= 575 || Traeger(p) != null || Moebel.Any(w => w.Art == "wand" && w.Umriss.Contains(new Point(p.X, unten)))) return; var drunter = Moebel.Where(b => b.Art == "boden" && p.X > b.Umriss.Left && p.X < b.Umriss.Right && b.Umriss.Top >= unten - 4).OrderBy(b => b.Umriss.Top).FirstOrDefault(); p.Y += (drunter == null ? 600 : drunter.Umriss.Top + 5) - unten; p.Klemm(); }

    // Sanftes Einrasten: Zimmermitte, Kante an Kante, Mitte über Mitte, gleiche Höhe. Es zählt nur, was in der Nähe steht
    void Einrasten(Platziert p) {
        const double nah = 9; var u = p.Umriss; double mx = u.X + u.Width / 2, my = u.Y + u.Height / 2, dx = 99, dy = 99, lx = 0, ly = 0; Action<double, double> quer = (d, l) => { if (Math.Abs(d) <= nah && Math.Abs(d) < Math.Abs(dx) - .01) { dx = d; lx = l; } }, hoch = (d, l) => { if (Math.Abs(d) <= nah && Math.Abs(d) < Math.Abs(dy) - .01) { dy = d; ly = l; } };
        quer(500 - mx, 500); foreach (var o in Moebel) {
            if (o == p || mit.Any(t => t.Item1 == o)) continue; var v = o.Umriss; double vx = v.X + v.Width / 2, luecke = Math.Max(0, Math.Max(v.Left - u.Right, u.Left - v.Right)); if (luecke > 260) continue; bool gleich = o.Art == p.Art;
            if (p.Art != "klein" ? o.Art != "klein" : o.Art == "boden" && mx > v.Left && mx < v.Right) quer(vx - mx, vx); if (p.Art == "klein" && o.Art == "boden" && mx > v.Left && mx < v.Right) hoch(v.Top + 5 - u.Bottom, v.Top); if (!gleich || p.Art == "klein" || p.Art == "teppich") continue;
            bool daneben = u.Top < v.Bottom + 30 && u.Bottom > v.Top - 30; if (daneben) { quer(v.Right - u.Left, v.Right); quer(v.Left - u.Right, v.Left); } else { quer(v.Left - u.Left, v.Left); quer(v.Right - u.Right, v.Right); }
            hoch(v.Bottom - u.Bottom, v.Bottom); if (p.Art == "wand") { hoch(v.Top - u.Top, v.Top); hoch(v.Y + v.Height / 2 - my, v.Y + v.Height / 2); } }
        double x0 = p.X, y0 = p.Y; if (dx < 99) p.X += dx; if (dy < 99) p.Y += dy; double x1 = p.X, y1 = p.Y; p.Klemm(); if (dx < 99 && p.X == x1) linien.Add(new[] { 0, lx }); if (dy < 99 && p.Y == y1) linien.Add(new[] { 1, ly }); }

    static readonly Pen hilfe = Strich("#5CC8D7", 2, 5, 4), wahl = Strich("#FF7A59", 3.5, 3, 2.4); static Pen Strich(string f, double b, double an, double aus) { var p = new Pen(F.B(f), b) { DashStyle = new DashStyle(new[] { an, aus }, 0) }; p.Freeze(); return p; }
    void Auswahl(DrawingContext d) { if (Gewaehlt == null || Verborgen) return; foreach (var l in linien) if (l[0] == 0) d.DrawLine(hilfe, new Point(l[1], 0), new Point(l[1], 800)); else d.DrawLine(hilfe, new Point(0, l[1]), new Point(1000, l[1])); var u = Gewaehlt.Umriss; u.Inflate(8, 8); d.DrawRoundedRectangle(null, wahl, u, 10, 10); }

    // Ein guter Platz für etwas Neues: möglichst frei, nicht hinter Onno, nicht halb aus dem Bild
    public Platziert FreierPlatz(Stueck s) {
        var art = s.D.Platz; Platziert best = null; double wert = 1e18; for (double x = 120; x <= 880; x += 40) foreach (double y in art == "wand" ? new double[] { 250, 180, 330 } : art == "teppich" ? new double[] { 725 } : art == "klein" ? new double[] { 770, 640 } : new double[] { 650, 600, 720 }) {
            var p = new Platziert { S = s, X = x, Y = y }; p.Klemm(); var u = p.Umriss; double w = Math.Abs(x - 500) * 8 + Math.Max(0, -u.Left) * 300 + Math.Max(0, u.Right - 1000) * 300 + Math.Max(0, -u.Top) * 300; foreach (var o in Moebel) if (o.Art == art || art == "klein" && o.Art == "boden") w += Flaeche_(u, o.Umriss) * 1.5; if (art == "boden") w += (y - 600) * 20; /* lieber an die Wand */ if (art == "boden" && u.Bottom > OrtY) w += Flaeche_(u, new Rect(OrtX - 85, OrtY - 270, 170, 270)) * 3; /* vor Onno ist schlechter als hinter ihm */ else if (art == "boden" || art == "klein") w += Flaeche_(u, new Rect(OrtX - 100, OrtY - 270, 200, 270)); if (w < wert) { wert = w; best = p; } } return best; }
    static double Flaeche_(Rect a, Rect b) { a.Intersect(b); return a.IsEmpty ? 0 : a.Width * a.Height; }

    // Das Zimmer ohne Rahmen und Hilfslinien, für das Foto
    public BitmapSource Bild(int breite) {
        double k = ActualWidth / 1000, m = breite / ActualWidth; var v = new DrawingVisual(); using (var d = v.RenderOpen()) {
            d.PushTransform(new ScaleTransform(m, m)); d.PushClip(F.Kasten(new Rect(0, 0, ActualWidth, ActualWidth * .8))); var gr = new ScaleTransform(k, k); d.PushTransform(gr); KramBild.Raum(d, Tapete == null ? null : Tapete.D, Tapete == null ? 0 : Tapete.F_, Diele == null ? null : Diele.D, Diele == null ? 0 : Diele.F_); var bau = Zimmer.Bau(Zimmer.Jetzt); if (bau != null) foreach (var e in new[] { "hinten", "vorn", "ueber" }) bau.Male(d, 0, e, uhr);
            bool stand = false; foreach (var p in Moebel.OrderBy(Tiefe)) { if (!stand && Tiefe(p) > Boden / k) { stand = true; d.Pop(); MitFreund(d, false); d.PushTransform(gr); } Stellen(d, p, uhr); } d.Pop(); if (!stand) MitFreund(d, false); d.Pop(); d.Pop(); }
        var b = new RenderTargetBitmap(breite, breite * 4 / 5, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b; }
}

partial class Fenster {
    // ---------- Rückgängig: Es werden nur die Werte gemerkt, die sich bei einem Schritt geändert haben ----------
    class RaumSchritt { public string Art; public double Zeit; public int Ort; public Dictionary<string, int[]> W; }
    readonly List<RaumSchritt> raumAlt = new List<RaumSchritt>(), raumNeu = new List<RaumSchritt>(); Dictionary<string, int> raumStand; static readonly string[] raumWas = { "moebel:", "ort:", "ebene:", "gross:", "regung:", "an:tapete", "an:diele", "onnoort" };
    static Dictionary<string, int> RaumWerte() { return Stand.Alle("").Where(x => raumWas.Any(a => x.Key.StartsWith(a, StringComparison.Ordinal))).ToDictionary(x => x.Key, x => x.Value); }
    void RaumVor() { raumStand = RaumWerte(); }
    void RaumNach(string art = null) {
        if (raumStand == null) return; var vor = raumStand; raumStand = null; var w = new Dictionary<string, int[]>(); foreach (var x in RaumWerte()) { int a; if (!vor.TryGetValue(x.Key, out a)) a = 0; if (a != x.Value) w[x.Key] = new[] { a, x.Value }; } if (w.Count == 0) return; raumNeu.Clear();
        var l = raumAlt.LastOrDefault(); if (art != null && l != null && l.Art == art && l.Ort == Zimmer.Jetzt && Jetzt - l.Zeit < 1.5) { foreach (var x in w) { int[] a; l.W[x.Key] = new[] { l.W.TryGetValue(x.Key, out a) ? a[0] : x.Value[0], x.Value[1] }; } l.Zeit = Jetzt; } else { raumAlt.Add(new RaumSchritt { Art = art, Zeit = Jetzt, Ort = Zimmer.Jetzt, W = w }); if (raumAlt.Count > 100) raumAlt.RemoveAt(0); } RaumKnoepfeZeigen(); }
    bool RaumZurueck(bool vor) {
        var von = vor ? raumNeu : raumAlt; if (von.Count == 0 || stube == null || stube.B.AmZiehen) return false; var s = von[von.Count - 1]; von.RemoveAt(von.Count - 1); (vor ? raumAlt : raumNeu).Add(s); s.Art = null; foreach (var x in s.W) Stand.Setze(x.Key, x.Value[vor ? 1 : 0]);
        Zimmer.Jetzt = s.Ort; drinnen = true; Stand.Setze("drinnen", 1); if (raumPlatz == "draussen") raumPlatz = "boden"; RaumNeu(null); return true; }
    // Zimmer und Liste frisch aufbauen, die Auswahl bleibt oder wechselt auf key
    void RaumNeu(string key) { double y = stubeRolle.VerticalOffset; BuehneLaden(); stube.B.Gewaehlt = key == null ? null : stube.B.Moebel.FirstOrDefault(x => x.S.Key == key); SeiteZeigen(); stubeRolle.ScrollToVerticalOffset(y); stube.B.InvalidateVisual(); }

    // ---------- Was man mit einem Möbel tun kann ----------
    // Alles, was auf dem Möbel steht, macht die Bewegung mit
    void RaumAendern(Platziert p, string art, Action tu) { RaumVor(); var b = stube.B; var mit = b.Darauf(p); double x = p.X, y = p.Y, g = p.Prozent; bool sp = p.Spiegel; tu(); p.Merke(); double f = p.Prozent / g; foreach (var m in mit) { m.X = p.X + (m.X - x) * f * (p.Spiegel == sp ? 1 : -1); m.Y = p.Y + (m.Y - y) * f; m.Merke(); } RaumNach(art == null ? null : art + p.S.Key); LeisteZeigen(); b.InvalidateVisual(); }
    void RaumSchub(Platziert p, double dx, double dy) { RaumAendern(p, "schub:", () => { p.X += dx; p.Y += dy; }); }
    void RaumGroesse(Platziert p, int n) { RaumAendern(p, "gross:", () => p.Prozent = Math.Max(Platziert.Kleinst, Math.Min(Platziert.Groesst, p.Prozent + n))); }
    void RaumSpiegeln(Platziert p) { RaumAendern(p, null, () => p.Spiegel = !p.Spiegel); }
    void RaumEbene(Platziert p, int wohin) { RaumVor(); stube.B.Ruecke(p, wohin); RaumNach(); } // 1 nach vorn, -1 nach hinten
    void RaumWeg(Platziert p) { RaumVor(); stube.B.Fallen(p, stube.B.Darauf(p)); p.Weg(); RaumNach(); RaumNeu(null); }
    void RaumLeer() { if (stube.B.Moebel.Count == 0) return; RaumVor(); foreach (var p in stube.B.Moebel) p.Weg(); RaumNach(); RaumNeu(null); Hinweis("ph-check-bold", "Alles weggeräumt. Es gehört dir natürlich noch.", F.C("#6FD08C"), "Rückgängig", () => { if (stube != null && stubeTab == "raum") RaumZurueck(false); }); if (!Program.Test && !stube.Spricht) OnnoSpruch("truhe"); }
    // Alle Farben, die einem von diesem Möbel gehören
    static List<Stueck> MeineFarben(Ding d) { return Laden.Besitz(d.Platz).Where(x => x.D.Id == d.Id).ToList(); } // nach Kennung: ein eingeschaltetes Möbel ist eine Kopie
    // Die neue Farbe übernimmt Platz, Größe und Ebene, und eine Lampe bleibt an. Steht sie schon irgendwo, tauschen die beiden. Weg kommt dabei nichts
    void RaumFarbe(Platziert p, Stueck neu) {
        if (neu.Key == p.S.Key) return; FarbTausch(p, neu); RaumNeu(neu.Key); }
    void FarbTausch(Platziert p, Stueck neu) {
        RaumVor(); p.Merke(); if (Stand.Hole("moebel:" + neu.Key) == 0) { int hier = Zimmer.Jetzt; Zimmer.Jetzt = 0; var s = Platziert.Aus(neu); if (s != null) s.Merke(); Zimmer.Jetzt = hier; } bool stand = Stand.Hole("moebel:" + neu.Key) > 0 && Stand.Hole("ort:" + neu.Key) < Zimmer.Zahl;
        foreach (var w in new[] { "moebel:", "ort:", "ebene:", "gross:", "regung:" }) { int a = Stand.Hole(w + p.S.Key), n = Stand.Hole(w + neu.Key); Stand.Setze(w + neu.Key, a); Stand.Setze(w + p.S.Key, stand ? n : w == "moebel:" ? -1 : 0); } RaumNach(); }
    // Klick auf eine Karte: aufstellen und auswählen. Klick auf ein schon gewähltes räumt es weg
    void RaumKlick(Stueck s) {
        if (stubeSuche != "" && drinnen == (s.D.Platz == "draussen")) { drinnen = !drinnen; Stand.Setze("drinnen", drinnen ? 1 : 0); BuehneLaden(); }
        if (!s.D.IstMoebel) { RaumVor(); Laden.Zieh(s.D.Platz, s); RaumNach(); RaumNeu(null); if (s.D.Platz == "draussen" && !Program.Test && !stube.Spricht) OnnoSpruch("umzug"); return; }
        var b = stube.B; var da = b.Moebel.FirstOrDefault(x => x.S.Key == s.Key); if (da != null && b.Gewaehlt == da) { RaumWeg(da); return; } if (da == null) { RaumVor(); var p = b.FreierPlatz(s); p.Merke(); p.Ebene = 0; RaumNach(); Hopser(); } RaumNeu(s.Key); }
    void Hopser() { if (stube.V.Akt == "steh" && !stube.Spricht && zufall.Next(3) == 0) stube.V.Spiele("hops"); }

    // ---------- Die kleine Leiste direkt am Möbel ----------
    Border raumLeiste; static readonly Geometry gSpiegel = F.G("M108 52V204H16Z M148 52V204H240Z M122 32H134V224H122Z"), gVorn = F.G("M32 96H160V224H32Z M112 32H224V144H176V122H202V54H134V80H112Z"), gHinten = F.G("F0 M32 96H160V224H32Z M54 118V202H138V118Z M112 32H224V144H176V80H112Z"), gTruhe = F.G("M44 48H212A20 20 0 0 1 232 68V112H24V68A20 20 0 0 1 44 48Z M24 128H104V152H152V128H232V196A20 20 0 0 1 212 216H44A20 20 0 0 1 24 196Z"), gFoto = F.G("F0 M88 44H168L186 70H216A24 24 0 0 1 240 94V190A24 24 0 0 1 216 214H40A24 24 0 0 1 16 190V94A24 24 0 0 1 40 70H70Z M128 92A44 44 0 1 0 128 180A44 44 0 1 0 128 92Z");
    static FrameworkElement Form_(Geometry g, double gr, Brush b) { return new System.Windows.Shapes.Path { Data = g, Fill = b, Width = gr, Height = gr, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false }; }
    static Button Klein_(object inhalt, string tipp, Action tu, double b = 36) { var k = Ui.Knopf(inhalt, tu); k.Width = b; k.Height = 36; k.Padding = new Thickness(0); k.Tag = new CornerRadius(10); k.Margin = new Thickness(0, 0, 5, 0); k.ToolTip = Ui.Text(tipp, 13, F.Dunkel); return k; }
    // Der Farbton, an dem man die Farben eines Möbels auseinanderhält
    static Color Kennfarbe(Stueck s) { if (s.F_ >= Ding.Bunt) return Ding.FarbProbe(s.F_ - Ding.Bunt); var alle = s.D.Paletten; var p = alle[Math.Min(s.F_, alle.Count - 1)]; for (int i = 0; i < p.Length; i++) { int k = i; if (alle.Select(x => k < x.Length ? x[k] : "").Distinct().Count() == alle.Count) return F.C(p[i]); } return p.Length > 0 ? F.C(p[0]) : F.C("#9DB0C1"); }
    void LeisteZeigen() {
        if (stube == null) return; if (raumLeiste != null) { var alt = raumLeiste.Parent as Panel; if (alt != null) alt.Children.Remove(raumLeiste); raumLeiste = null; } var b = stube.B; var p = b.Gewaehlt; if (stubeTab != "raum" || !b.Einrichten || p == null || b.AmZiehen && b.Bewegt) return;
        var name = Ui.Fett(p.S.Name, 14); name.TextWrapping = TextWrapping.NoWrap; name.VerticalAlignment = VerticalAlignment.Center; name.Margin = new Thickness(3, 0, 10, 0); var oben = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) }; oben.Children.Add(name); var farben = MeineFarben(p.S.D);
        if (farben.Count > 1) foreach (var f in farben) { var x = f; bool ja = f.Key == p.S.Key; bool hier = Platziert.Aus(f) != null; var wo = hier ? "" : Woanders(f); var k = Ui.Knopf(ja ? Ui.Zeichen("ph-check-bold", 12, F.Text) : null, () => RaumFarbe(p, x)); k.Width = k.Height = 28; k.Padding = new Thickness(0); k.Tag = new CornerRadius(14); k.Background = F.Pinsel(Kennfarbe(f)); k.BorderThickness = new Thickness(2.5); k.BorderBrush = ja ? F.Text : F.Linie; k.Margin = new Thickness(0, 2, 5, 2); k.ToolTip = Ui.Text(ja || wo == null ? f.Farbe : Spr.F(hier ? "{0}, steht auch hier, wird getauscht" : "{0}, {1}, wird getauscht", f.Farbe, wo), 13, F.Dunkel); oben.Children.Add(k); }
        if (p.S.D.Faerbbar) { bool wort = farben.Count < 2; var t = Klein_(wort ? Ui.Reihe(Ui.Zeichen("st-tropfen", 14, F.Text2), Ui.Rand(Ui.Text("Färben", 13, F.Text2), 5, 0, 0, 0)) : Ui.Zeichen("st-tropfen", 15, F.Text), "Eine neue Farbe anrühren lassen", () => FaerbeMoebel(p), wort ? 78 : 30); t.Height = 30; t.Margin = new Thickness(2, 1, 0, 1); oben.Children.Add(t); }
        var tun = new StackPanel { Orientation = Orientation.Horizontal }; tun.Children.Add(Klein_(Form_(gSpiegel, 18, F.Text), "Spiegeln", () => RaumSpiegeln(p))); tun.Children.Add(Klein_(Form_(gVorn, 18, F.Text), "Nach vorn", () => RaumEbene(p, 1))); tun.Children.Add(Klein_(Form_(gHinten, 18, F.Text), "Nach hinten", () => RaumEbene(p, -1)));
        var kl = Klein_(Ui.Zeichen("ph-minus-bold", 14, F.Text), "Kleiner", () => RaumGroesse(p, -10), 30); var gr = Klein_(Ui.Zeichen("ph-plus-bold", 14, F.Text), "Größer", () => RaumGroesse(p, 10), 30); kl.IsEnabled = p.Prozent > Platziert.Kleinst; gr.IsEnabled = p.Prozent < Platziert.Groesst; var wert = Ui.Text(Spr.F("{0} %", p.Prozent), 13, F.Text2); wert.Width = 44; wert.TextAlignment = TextAlignment.Center; wert.TextWrapping = TextWrapping.NoWrap; wert.VerticalAlignment = VerticalAlignment.Center; kl.Margin = new Thickness(0); tun.Children.Add(kl); tun.Children.Add(wert); tun.Children.Add(gr);
        var weg = Klein_(Ui.Reihe(Form_(gTruhe, 17, F.Dunkel), Ui.Rand(Ui.Fett("Wegräumen", 14, F.Dunkel), 7, 0, 0, 0)), "Kommt in die Truhe und gehört dir weiter. Geht auch mit Entf.", () => RaumWeg(p), 122); weg.Background = F.Text; weg.Margin = new Thickness(3, 0, 0, 0); tun.Children.Add(weg);
        tun.Measure(new Size(2000, 200)); raumLeiste = new Border { Child = Ui.Spalte(oben, tun), Background = F.Flaeche, BorderBrush = F.Linie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(9, 8, 9, 9), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, MaxWidth = tun.DesiredSize.Width + 22 }; raumLeiste.MouseLeftButtonDown += (s, e) => e.Handled = true; raumLeiste.MouseLeftButtonUp += (s, e) => e.Handled = true;
        stube.Children.Add(raumLeiste); raumLeiste.Measure(new Size(stube.Width, stube.Height)); var ort = LeisteOrt(raumLeiste.DesiredSize, p.Umriss, stube.Width); raumLeiste.Margin = new Thickness(ort.X, ort.Y, 0, 0); }
    // Über dem Möbel, sonst darunter, sonst daneben: da, wo sie nichts vom Möbel verdeckt
    static Point LeisteOrt(Size l, Rect u, double breit) {
        double k = breit / 1000, hoch = breit * .8; var r = new Rect(u.X * k, u.Y * k, u.Width * k, u.Height * k); r.Inflate(8 * k, 8 * k); double x = r.X + r.Width / 2 - l.Width / 2, y = r.Y + r.Height / 2 - l.Height / 2; Point best = new Point(8, 8); double wenig = 1e18;
        foreach (var q in new[] { new Point(x, r.Y - l.Height - 8), new Point(x, r.Bottom + 8), new Point(r.Right + 8, y), new Point(r.X - l.Width - 8, y) }) { var o = new Point(Math.Max(8, Math.Min(breit - l.Width - 8, q.X)), Math.Max(8, Math.Min(hoch - l.Height - 8, q.Y))); var s = new Rect(o, l); s.Intersect(r); double f = s.IsEmpty ? 0 : s.Width * s.Height; if (f < wenig - .5) { wenig = f; best = o; } } return best; }

    // ---------- Knöpfe unter dem Zimmer ----------
    Button raumRueck, raumWieder, raumMagnet, raumFoto, raumLeeren; List<FrameworkElement> raumKnoepfe = new List<FrameworkElement>();
    void RaumKnoepfe(Panel tun) {
        raumKnoepfe = new List<FrameworkElement>(); Func<object, string, Action, Button> kn = (z, t, a) => { var b = Klein_(z, t, a, 36); b.Margin = new Thickness(0, 0, 4, 7); b.Visibility = Visibility.Collapsed; raumKnoepfe.Add(b); tun.Children.Add(b); return b; };
        raumRueck = kn(Ui.Zeichen("ph-arrow-counter-clockwise-bold", 17, F.Text), "Rückgängig (Strg+Z)", () => RaumZurueck(false)); raumWieder = kn(Ui.Zeichen("st-vor", 18, F.Text), "Wiederherstellen (Strg+Y)", () => RaumZurueck(true)); /* die beiden bleiben beim Umbruch zusammen */ tun.Children.Remove(raumRueck); tun.Children.Remove(raumWieder); raumRueck.Visibility = raumWieder.Visibility = Visibility.Visible; var paar = Ui.Reihe(raumRueck, raumWieder); paar.Visibility = Visibility.Collapsed; raumKnoepfe = new List<FrameworkElement> { paar }; tun.Children.Add(paar); raumMagnet = kn(null, "Einrasten an Kanten und Mitten. Mit gedrückter Alt-Taste geht es kurz ohne.", () => { OnnoBuehne.Magnet = !OnnoBuehne.Magnet; RaumKnoepfeZeigen(); }); raumFoto = kn(Form_(gFoto, 19, F.Text), "Foto vom Zimmer machen", () => RaumFoto(null));
        raumLeeren = kn(Ui.Reihe(Form_(gTruhe, 17, F.Text), Ui.Rand(Ui.Text("Alles weg", 14), 7, 0, 0, 0)), "Räumt alle Möbel aus diesem Zimmer in die Truhe", RaumLeer); raumLeeren.Width = 106; }
    void RaumKnoepfeZeigen() { if (raumRueck == null || stube == null) return; bool ja = stube.B.Drinnen; raumRueck.IsEnabled = raumAlt.Count > 0; raumWieder.IsEnabled = raumNeu.Count > 0; raumFoto.IsEnabled = ja; raumLeeren.IsEnabled = ja && stube.B.Moebel.Count > 0; bool m = OnnoBuehne.Magnet; raumMagnet.Background = m ? F.Akzent : F.Hoch; raumMagnet.Content = Ui.Zeichen("ph-magnet-fill", 18, m ? F.Dunkel : F.Text2); }
    void RaumFoto(string ziel) {
        if (stube == null || !stube.B.Drinnen) return; try { if (ziel == null) { var o = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Person.Programm); Directory.CreateDirectory(o); ziel = Path.Combine(o, Spr.T(Zimmer.Namen[Zimmer.Jetzt]) + " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".png"); } var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(stube.B.Bild(2000))); using (var s = File.Create(ziel)) e.Save(s); if (Program.Test) return; Hinweis("ph-star-fill", "Foto gemacht. Es liegt bei deinen Bildern.", F.C("#FFC857"), "Zeigen", () => { try { Zeiger.Start("explorer.exe", "/select,\"" + ziel + "\""); } catch (Exception) { } }); }
        catch (Exception) { Hinweis("ph-x-bold", "Das Foto ließ sich nicht speichern.", F.C("#FF5D6C")); } }

    // ---------- Beim Einrichten bekommt das Zimmer fast den ganzen Platz ----------
    double raumInnenB, raumVollH, raumSb, raumH; Grid raumGitter; WrapPanel raumTun; UIElement raumGeld; bool raumGross;
    void RaumMasse(double innenB, double vollH, double sb, Grid g, WrapPanel tun, UIElement geld) { raumInnenB = innenB; raumVollH = vollH; raumSb = sb; raumH = g.Height; raumGitter = g; raumTun = tun; raumGeld = geld; raumGross = false; }
    void RaumPassen() {
        bool ja = stubeTab == "raum"; if (raumGitter == null || ja == raumGross) return; raumGross = ja; foreach (FrameworkElement e in raumTun.Children) if (e != stubeOrt) e.Visibility = ja == raumKnoepfe.Contains(e) ? Visibility.Visible : Visibility.Collapsed; bool eng = raumInnenB < 900; raumGeld.Visibility = ja && eng ? Visibility.Collapsed : Visibility.Visible;
        double sb = raumSb, h = raumH; if (ja) { double rechts = eng ? 318 : Math.Max(kopfMin, raumInnenB * .27); sb = Math.Floor(Math.Min(raumInnenB - rechts, (raumVollH - 50) * 1.25)); for (int i = 0; i < 4; i++) { raumTun.MaxWidth = sb; raumTun.InvalidateMeasure(); raumTun.Measure(new Size(sb, 2000)); double passt = Math.Floor(Math.Min(raumInnenB - rechts, (raumVollH - raumTun.DesiredSize.Height) * 1.25)); if (Math.Abs(passt - sb) < 1) break; sb = Math.Min(sb, passt); } sb = Math.Max(sb, raumSb); raumTun.MaxWidth = sb; raumTun.InvalidateMeasure(); raumTun.Measure(new Size(sb, 2000)); h = Math.Min(raumVollH, Math.Max(raumH, sb * .8 + raumTun.DesiredSize.Height)); }
        raumTun.MaxWidth = sb; stube.Width = sb; stube.Height = sb * .8; raumGitter.ColumnDefinitions[0].Width = new GridLength(sb); raumGitter.Height = h; rechtsBreite = raumInnenB - sb - 24; if (stube.IsLoaded) { UpdateLayout(); DeckeRuht(); } }

    // ---------- Aus der Möbelleiste ins Zimmer ziehen ----------
    // Hört auf die ganze Liste statt auf einzelne Karten. Welches Stück gemeint ist, sagt das Vorschaubild in der Karte
    static T Darin<T>(DependencyObject o) where T : class { if (o == null) return null; var t = o as T; if (t != null) return t; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { t = Darin<T>(VisualTreeHelper.GetChild(o, i)); if (t != null) return t; } return null; }
    static Stueck KartenStueck(object quelle) { var o = quelle as DependencyObject; while (o != null && !(o is Button)) o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); var k = Darin<KramKarte>(o); return k == null ? null : k.Was; }
    void RaumZiehen(ScrollViewer r) {
        Stueck s = null; Point von = new Point(); r.PreviewMouseLeftButtonDown += (o, e) => { s = stubeTab == "raum" && stube != null && stube.B.Einrichten ? KartenStueck(e.OriginalSource) : null; if (s != null && !s.D.IstMoebel) s = null; von = e.GetPosition(r); };
        r.PreviewMouseMove += (o, e) => { if (s == null) return; if (e.LeftButton != MouseButtonState.Pressed) { s = null; return; } if ((e.GetPosition(r) - von).Length < 9) return; var x = s; s = null; RaumNimm(x); if (!stube.B.CaptureMouse()) stube.B.LassLos(); Geist(); e.Handled = true; }; }
    void RaumNimm(Stueck s) { var b = stube.B; var da = b.Moebel.FirstOrDefault(x => x.S.Key == s.Key); b.Nimm(da ?? new Platziert { S = s, X = 500, Y = 600 }, da == null); }
    // Solange die Maus nicht über dem Zimmer ist, hängt das Vorschaubild an ihr
    KramKarte geist; void Geist() {
        var alles = Content as Grid; bool ja = stube != null && stube.B.AmZiehen && stube.B.Verborgen && stube.B.Gewaehlt != null && alles != null; if (!ja) { if (geist != null) { ((Panel)geist.Parent).Children.Remove(geist); geist = null; } return; }
        if (geist == null) { geist = new KramKarte(stube.B.Gewaehlt.S, 104, 84) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Opacity = .92, RenderTransform = new TranslateTransform() }; alles.Children.Add(geist); } var q = Mouse.GetPosition(alles); var t = (TranslateTransform)geist.RenderTransform; t.X = q.X - 52; t.Y = q.Y - 42; }
    void RaumBuehne(OnnoBuehne b) { b.Gegriffen = () => { RaumVor(); if (stube != null) stube.Still(); }; b.Zieht_ = Geist; b.Losgelassen = anders => { Geist(); RaumNach(); if (stube == null) return; if (anders) { if (b.Gewaehlt != null) Hopser(); RaumNeu(b.Gewaehlt == null ? null : b.Gewaehlt.S.Key); } }; }

    // ---------- Tasten: Pfeile schieben, Entf räumt weg, Strg+Z und Strg+Y ----------
    bool RaumTaste(Key k, ModifierKeys m) {
        if (stube == null || stubeTab != "raum" || automat != null || decke.Visibility != Visibility.Visible) return false; var b = stube.B; if (m == ModifierKeys.Control && k == Key.Z) { RaumZurueck(false); return true; } if (m == ModifierKeys.Control && k == Key.Y || m == (ModifierKeys.Control | ModifierKeys.Shift) && k == Key.Z) { RaumZurueck(true); return true; }
        var p = b.Gewaehlt; if (p == null || !b.Einrichten || b.AmZiehen || m != ModifierKeys.None && m != ModifierKeys.Shift) return false; int n = m == ModifierKeys.Shift ? 20 : 2;
        switch (k) { case Key.Left: RaumSchub(p, -n, 0); return true; case Key.Right: RaumSchub(p, n, 0); return true; case Key.Up: RaumSchub(p, 0, -n); return true; case Key.Down: RaumSchub(p, 0, n); return true; case Key.Delete: RaumWeg(p); return true; case Key.Escape: b.Gewaehlt = null; FussZeigen(); b.InvalidateVisual(); return true; } return false; }
}
}
