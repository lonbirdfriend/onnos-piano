// Zwei Oktopusse laufen über die Klaviatur, einer je Hand, in den Farben der Hände. Fünf Arme spielen und tragen die Fingerzahlen: Arm 1 ist der Daumen, Arm 5 der kleine Finger. Auf den anderen drei laufen sie.
// Nur wer dran ist, liegt auf einer Taste. Die übrigen Arme rollen sich ein, so ist klar, was zu drücken ist.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
class Oktopusse : FrameworkElement {
    public const double Anteil = .66; // so viel höher als die Klaviatur ist die Bühne, auf der sie laufen
    public List<Griff_> L, R; public double T, Tempo = 1; public bool ZeigL, ZeigR, Laeuft, Zu; /* Augen zu */ public double Tasten = 112; public string Satz;
    public Oktopusse() { IsHitTestVisible = false; ClipToBounds = true; }

    // ---------- Wo jeder Arm gerade ist ----------
    // X in Punkten, Y als Anteil der Tastenlänge. Reich: 0 = eingerollt am Körper, 1 = auf der Taste. Seit: Sekunden seit dem Anschlag
    public bool Frei;
    public class Pose { public double Mitte; public double[] X = new double[6], Y = new double[6], Druck = new double[6], Hoch = new double[6], Reich = new double[6], Seit = new double[6]; }
    double Weiss { get { return ActualWidth / Ton.WeisseTasten; } }
    double Ort(double u, bool li) { return ((li ? -u : u) - Ton.Links + .5) * Weiss; }
    static double Weich(double q) { q = Math.Max(0, Math.Min(1, q)); return q * q * (3 - 2 * q); }
    public static int Bei(List<Griff_> g, double t) { int a = 0, b = g.Count; while (a < b) { int m = (a + b) / 2; if (g[m].T <= t + .012) a = m + 1; else b = m; } return a - 1; }
    // Mitte der fünf Finger in weißen Tasten. Kurz vor dem nächsten Griff geht es weiter
    static double Platz(List<Griff_> g, double t, double k) { int i = Bei(g, t); if (i < 0) return g[0].Mitte + 2; if (i + 1 >= g.Count) return g[i].Mitte + 2; double a = g[i].T, b = g[i + 1].T; return 2 + g[i].Mitte + (g[i + 1].Mitte - g[i].Mitte) * Weich((t - Math.Max(a, b - .45 * k)) / Math.Max(.01, Math.Min(b - a, .45 * k))); }
    Point Ziel(int m) { var k = F.Taste(m, ActualWidth, Tasten); return new Point(k.X + k.Width / 2, Ton.Schwarz(m) ? .44 : Frei ? ActualHeight > Tasten * 1.12 ? 1.02 : .9 : .74); } // Frei: Auf den Tasten stehen die Buchstaben der Computertastatur, dann drückt er am Rand
    public Pose Jetzt(List<Griff_> g, bool li) {
        int i = Bei(g, T); double k = Math.Max(.3, Tempo); var p = new Pose(); double u = 0; for (int s = -2; s <= 2; s++) u += Platz(g, T + s * .07 * k, k); p.Mitte = Ort(u / 5, li);
        for (int f = 1; f <= 5; f++) {
            Griff_ a = null, b = null; for (int j = i; j >= 0 && j > i - 24 && a == null; j--) if (g[j].Taste[f] > 0) a = g[j]; for (int j = i + 1; j < g.Count && b == null && (i < 0 ? j == 0 : g[j].T - T < .5 * k); j++) if (g[j].Taste[f] > 0) b = g[j]; p.Seit[f] = 9;
            double weg = 0, hin = 0, los = 0; if (a != null) { los = a.Los[f]; if (b != null && b.Neu[f]) los = Math.Min(los, b.T - Math.Min(.12, (b.T - a.T) * .35)); weg = 1 - Weich((T - los) / (.24 * k)); p.Druck[f] = Weich((los - T) / (.05 * k)); if (a.Neu[f]) p.Seit[f] = (T - a.T) / k; }
            if (b != null) { double ab = Math.Max(b.T - .42 * k, a == null ? 0 : Math.Min(los, b.T - .05 * k)); hin = i < 0 ? 1 : Weich((T - ab) / Math.Max(.01, b.T - .02 * k - ab)); double bald = Weich(1 - (b.T - T) / (.045 * k)); p.Druck[f] = Math.Max(p.Druck[f], bald); }
            if (weg < .01 && hin < .01) continue; p.Reich[f] = Math.Max(weg, hin); var z = weg < .01 ? Ziel(b.Taste[f]) : Ziel(a.Taste[f]); if (weg >= .01 && hin > 0) { var z2 = Ziel(b.Taste[f]); z += (z2 - z) * hin; p.Hoch[f] = Math.Sin(Math.PI * hin); } else p.Hoch[f] = i < 0 ? 0 : Math.Sin(Math.PI * p.Reich[f]) * .7; p.Hoch[f] *= 1 - p.Druck[f]; p.X[f] = z.X; p.Y[f] = z.Y; }
        return p; }

    // ---------- Zeichnen ----------
    static readonly Dictionary<string, Brush> pinsel = new Dictionary<string, Brush>();
    static Brush Merk(string n, Func<Brush> neu) { Brush b; if (pinsel.TryGetValue(n, out b)) return b; b = neu(); b.Freeze(); return pinsel[n] = b; }
    static Pen Stift(Brush b, double dick) { var p = new Pen(b, dick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    static Color Hell(Color c, double t) { return F.Misch(c, Colors.White, t); } static Color Tief(Color c, double t) { return F.Misch(c, F.cNacht, t); }
    // Weiche geschlossene Linie durch alle Punkte
    static Geometry Rund(IList<Point> p) {
        var g = new StreamGeometry { FillRule = FillRule.Nonzero }; int n = p.Count; using (var c = g.Open()) { c.BeginFigure(p[0], true, true); for (int i = 0; i < n; i++) { Point a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; c.BezierTo(b + (d - a) / 6, d - (e - b) / 6, d, true, true); } } g.Freeze(); return g; }
    class Arm { public List<Point> P = new List<Point>(); public List<double> R = new List<double>(); public Geometry G; public int Nr; }
    static Vector Quer(List<Point> p, int i) { var v = p[Math.Min(p.Count - 1, i + 1)] - p[Math.Max(0, i - 1)]; if (v.Length < .01) v = new Vector(0, -1); v.Normalize(); return new Vector(v.Y, -v.X); }
    // Vom Körper in einem Bogen zur Spitze. Was nicht auf der Taste liegt, rollt sich ein
    static Arm Baue(Point von, Vector los, Point nach, double dick, double spitze, double rolle, int dreh, double welle, double phase) {
        var a = new Arm(); var weg = nach - von; double l = weg.Length; if (l < 1) l = 1; var q1 = von + los * l * .42; var q2 = nach - (weg * .6 + new Vector(0, -l * .4)) * .38; const int n = 11; var quer = new Vector(-weg.Y / l, weg.X / l);
        for (int i = 0; i <= n; i++) { double t = i / (double)n, u = 1 - t; var p = new Point(u * u * u * von.X + 3 * u * u * t * q1.X + 3 * u * t * t * q2.X + t * t * t * nach.X, u * u * u * von.Y + 3 * u * u * t * q1.Y + 3 * u * t * t * q2.Y + t * t * t * nach.Y); p += quer * Math.Sin(t * 5.2 + phase) * welle * Math.Sin(Math.PI * t); a.P.Add(p); a.R.Add(dick + (spitze - dick) * Math.Pow(t, .8)); }
        if (rolle > .02) { var v = a.P[n] - a.P[n - 1]; double w = Math.Atan2(v.Y, v.X), s = spitze * 1.25; var o = a.P[n]; const int m = 9; for (int i = 1; i <= m; i++) { w += dreh * (.36 + .05 * i) * rolle; o += new Vector(Math.Cos(w), Math.Sin(w)) * s * (1 - .055 * i) * rolle; a.P.Add(o); a.R.Add(spitze * (1 - .055 * i * rolle)); } }
        var links = new List<Point>(); var rechts = new List<Point>(); int z = a.P.Count; for (int i = 0; i < z; i++) { var q = Quer(a.P, i); links.Add(a.P[i] + q * a.R[i]); rechts.Add(a.P[i] - q * a.R[i]); if (i == z - 1) { var v = new Vector(-q.Y, q.X); foreach (double w in new[] { .6, 0, -.6 }) links.Add(a.P[i] + (v * Math.Cos(w * 1.57) + q * Math.Sin(w * 1.57)) * a.R[i]); } }
        rechts.Reverse(); links.AddRange(rechts); a.G = Rund(links); return a; }

    void Oktopus(DrawingContext d, Pose p, bool li, double mx) {
        double w = Weiss, h = Tasten, frei = Math.Max(0, ActualHeight - h), z = li ? -1 : 1, voll = Math.Min(1, frei / (Anteil * h)); string n = li ? "l" : "r"; Color farbe = ((SolidColorBrush)F.Hand(li ? 'l' : 'r')).Color;
        double druck = 0, seit = 9; for (int f = 1; f <= 5; f++) { druck = Math.Max(druck, p.Druck[f]); seit = Math.Min(seit, p.Seit[f]); } double stups = seit < .3 ? Math.Sin(Math.PI * seit / .3) * (1 - seit / .3) : 0; // beim Anschlag duckt er sich kurz
        double rx = h * (.25 + .08 * voll) * (1 + .1 * stups), ry = h * (.22 + .06 * voll) * (1 - .12 * stups); double schritt = mx / Math.Max(1, h) * 7, wipp = Math.Abs(Math.Sin(schritt)) * h * .035; var c = new Point(mx, h + frei * .43 + h * .02 * (1 - voll) - wipp + stups * h * .03);
        Brush haut = Merk(n + "haut", () => new LinearGradientBrush(Hell(farbe, .38), Tief(farbe, .14), 90)), arm = Merk(n + "arm", () => new LinearGradientBrush(Hell(farbe, .3), Tief(farbe, .1), 90)), hinten = Merk(n + "hinten", () => new LinearGradientBrush(Tief(farbe, .12), Tief(farbe, .34), 90));
        Brush rand = Merk(n + "rand", () => new SolidColorBrush(Tief(farbe, .74))), napf = Merk(n + "napf", () => new SolidColorBrush(Hell(farbe, .66))), dunst = Merk("dunst", () => new SolidColorBrush(Color.FromArgb(70, 4, 10, 18))), glanz = Merk("glanz", () => new SolidColorBrush(Color.FromArgb(105, 255, 255, 255))), fleck = Merk(n + "fleck", () => { var x = Tief(farbe, .3); x.A = 90; return new SolidColorBrush(x); }), wange = Merk("wange", () => new SolidColorBrush(Color.FromArgb(120, 255, 96, 92)));
        var kante = Stift(rand, Math.Max(2, h * .017)); double dick = h * .085, spitze = Math.Min(w * .2, h * .062);
        // Laufarme
        if (frei > h * .2) for (int b = 0; b < 3; b++) { double s = Math.Sin(schritt + b * 2.1), hub = Math.Max(0, Math.Cos(schritt + b * 2.1)); double x = (b - 1) * rx * 1.02 + s * h * .07; var fuss = new Point(c.X + x, Math.Min(h + frei - h * .045, c.Y + ry + h * .1) - hub * h * .05 + wipp * .5); var a = Baue(new Point(c.X + (b - 1) * rx * .55, c.Y + ry * .55), new Vector((b - 1) * .7, .8), fuss, dick, spitze, .55, b == 0 ? 1 : b == 2 ? -1 : (int)z, h * .02, s); d.DrawGeometry(hinten, kante, a.G); }
        // Spielarme: 1 innen bis 5 außen. Wer drückt, liegt vorn
        double[] winkel = { 0, -98, -58, -14, 40, 88 }; var arme = new Arm[6]; for (int f = 1; f <= 5; f++) {
            double r = p.Reich[f], b = winkel[f] * Math.PI / 180, sx = Math.Sin(b) * z, sy = -Math.Cos(b); var ruhe = new Point(c.X + sx * rx * 1.62, Math.Max(h * (voll > .3 ? 1.02 : .93), c.Y + sy * ry * 1.35 + h * .04) + Math.Sin(T * 2.2 + f * 1.3) * h * .012); var ziel = new Point(p.X[f], p.Y[f] * h - p.Hoch[f] * h * .09); var nach = r < .001 ? ruhe : ruhe + (ziel - ruhe) * r; var von = new Point(c.X + sx * rx * .6, c.Y + sy * ry * .45);
            var hoch = new Vector(sx * (1 - .35 * r), sy - .25 * r); hoch.Normalize(); arme[f] = Baue(von, hoch, nach, dick, spitze * (1 + .12 * p.Druck[f]), 1 - r, nach.X >= c.X ? 1 : -1, h * .035 * (1 - .5 * r), f * 1.9 + T * 1.6); arme[f].Nr = f; }
        for (int f = 1; f <= 5; f++) if (p.Druck[f] > .02) { var o = arme[f].P.Last(); var schein = Merk(n + "schein", () => new RadialGradientBrush(Color.FromArgb(235, farbe.R, farbe.G, farbe.B), Color.FromArgb(0, farbe.R, farbe.G, farbe.B))); d.PushOpacity(p.Druck[f]); d.DrawEllipse(schein, null, o, w * .8, w * .8); d.Pop(); if (p.Seit[f] < .32) { double q = p.Seit[f] / .32; d.DrawEllipse(null, Stift(F.Pinsel(Color.FromArgb((byte)(200 * (1 - q)), farbe.R, farbe.G, farbe.B)), 2.5), o, w * (.3 + .6 * q), w * (.3 + .6 * q)); } }
        foreach (var a in arme.Skip(1).OrderBy(x => p.Reich[x.Nr] + 2 * p.Druck[x.Nr])) {
            double r = p.Reich[a.Nr]; if (r > .05) { double s = 2.5 + 6 * p.Hoch[a.Nr]; d.PushTransform(new TranslateTransform(s * .6, s)); d.DrawGeometry(dunst, null, a.G); d.Pop(); }
            d.DrawGeometry(r > .3 ? arm : hinten, kante, a.G); int seite = a.P.Last().X >= c.X ? -1 : 1; for (int i = 4; i < a.P.Count - 1; i++) { var o = a.P[i] + Quer(a.P, i) * a.R[i] * .48 * seite; double g = a.R[i] * .27; d.DrawEllipse(napf, null, o, g, g); }
            if (r > .5) { double an = Weich((r - .5) * 2), g = Math.Min(w * .3, h * .1) * an; var o = a.P[a.P.Count - 1]; d.DrawEllipse(F.Pinsel(p.Druck[a.Nr] > .5 ? Colors.White : Hell(farbe, .25)), Stift(rand, 2), o, g, g); if (an > .6) F.Schreibe(d, a.Nr.ToString(CultureInfo.InvariantCulture), o.X, o.Y, Math.Round(g * 1.45), F.Dunkel); } }
        // Körper: runder Kopf, unten etwas schmaler, neigt sich beim Laufen
        double neig = 0; int zahl = 0; for (int f = 1; f <= 5; f++) if (p.Reich[f] > .3) { neig += p.X[f] - c.X; zahl++; } double blick = zahl == 0 ? 0 : Math.Max(-1, Math.Min(1, neig / zahl / (rx * 2.2))); d.PushTransform(new RotateTransform(blick * 7, c.X, c.Y + ry));
        var kopf = Rund(new[] { new Point(c.X, c.Y - ry), new Point(c.X + rx * .72, c.Y - ry * .74), new Point(c.X + rx, c.Y - ry * .08), new Point(c.X + rx * .8, c.Y + ry * .6), new Point(c.X + rx * .42, c.Y + ry * .93), new Point(c.X, c.Y + ry), new Point(c.X - rx * .42, c.Y + ry * .93), new Point(c.X - rx * .8, c.Y + ry * .6), new Point(c.X - rx, c.Y - ry * .08), new Point(c.X - rx * .72, c.Y - ry * .74) });
        d.DrawGeometry(haut, kante, kopf); d.DrawEllipse(glanz, null, new Point(c.X - rx * .42, c.Y - ry * .62), rx * .2, ry * .1); foreach (var o in new[] { new Point(.45, -.66), new Point(.63, -.44), new Point(.27, -.8) }) d.DrawEllipse(fleck, null, new Point(c.X + o.X * rx, c.Y + o.Y * ry), rx * .07, rx * .06);
        // Gesicht: schaut dorthin, wo er spielt
        double ex = rx * .36, ey = c.Y - ry * .08, er = Math.Min(rx * .27, ry * .33), vx = blick * er * .42; foreach (int s in new[] { -1, 1 }) { var o = new Point(c.X + s * ex + vx * .5, ey); if (Zu) { d.DrawGeometry(null, Stift(rand, er * .26), Bogen(o, er * .8, er * .5)); continue; } d.DrawEllipse(Brushes.White, Stift(rand, Math.Max(1.4, h * .011)), o, er, er * 1.08); var pu = new Point(o.X + vx, o.Y - er * .3); d.DrawEllipse(F.Dunkel, null, pu, er * .56, er * .62); d.DrawEllipse(Brushes.White, null, new Point(pu.X - er * .17, pu.Y - er * .22), er * .2, er * .2); }
        foreach (int s in new[] { -1, 1 }) d.DrawEllipse(wange, null, new Point(c.X + s * rx * .67 + vx * .4, c.Y + ry * .36), rx * .13, ry * .1);
        var mund = new Point(c.X + vx * .8, c.Y + ry * .42); if (seit < .22 && druck > .5) d.DrawEllipse(rand, null, mund, rx * .1, ry * .14); else d.DrawGeometry(null, Stift(rand, Math.Max(1.8, h * .016)), Bogen(mund, rx * .19, ry * .15)); d.Pop(); }
    static Geometry Bogen(Point m, double b, double t) { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(m.X - b, m.Y - t * .4), false, false); c.QuadraticBezierTo(new Point(m.X, m.Y + t * 1.5), new Point(m.X + b, m.Y - t * .4), true, true); } g.Freeze(); return g; }

    // Weit ausgestreckte Arme laufen knapp über der Bühne, bis etwa zur Hälfte ist dort kein Platz für Text
    static double Links(Pose p, double x) { double a = x; for (int f = 1; f <= 5; f++) if (p.Reich[f] > .1) a = Math.Min(a, x + (p.X[f] - x) * p.Reich[f] * .6); return a; } static double Rechts(Pose p, double x) { double a = x; for (int f = 1; f <= 5; f++) if (p.Reich[f] > .1) a = Math.Max(a, x + (p.X[f] - x) * p.Reich[f] * .6); return a; }
    string gemalt = ""; public void Frisch() { var s = T.ToString("0.000") + ZeigL + ZeigR + Satz + Laeuft + Zu + ActualWidth + " " + Tasten + " " + Ton.Links + " " + Ton.WeisseTasten; if (s != gemalt) { gemalt = s; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 50 || h < Tasten - 1) return; if (h > Tasten + 1) d.DrawRectangle(Merk("buehne" + (int)h, () => new LinearGradientBrush(F.C("#0A121C"), F.C("#152333"), 90)), null, new Rect(0, Tasten, w, h - Tasten)); if (h > Tasten + 4) d.DrawRectangle(F.B("#60000000"), null, new Rect(0, Tasten, w, 4));
        // Beide brauchen Platz nebeneinander: Spielen die Hände eng, rücken die Körper auseinander, nur die Arme greifen hinüber
        double br0 = Tasten * .33, eng = br0 * 2.9; bool l = ZeigL && L != null && L.Count > 0, r = ZeigR && R != null && R.Count > 0; Pose pl = l ? Jetzt(L, true) : null, pr = r ? Jetzt(R, false) : null; double xl = l ? pl.Mitte : 0, xr = r ? pr.Mitte : 0; if (l && r && xr - xl < eng) { double m = Math.Max(eng, Math.Min(w - eng, (xl + xr) / 2)); xl = m - eng / 2; xr = m + eng / 2; } double am = br0 * 1.5; xl = Math.Max(am, Math.Min(w - am, xl)); xr = Math.Max(am, Math.Min(w - am, xr));
        if (l) { Oktopus(d, pl, true, xl); belegt.Add(new[] { Math.Min(xl - br0 * 1.9, Links(pl, xl)), Math.Max(xl + br0 * 1.9, Rechts(pl, xl)) }); } if (r) { Oktopus(d, pr, false, xr); belegt.Add(new[] { Math.Min(xr - br0 * 1.9, Links(pr, xr)), Math.Max(xr + br0 * 1.9, Rechts(pr, xr)) }); }
        double sh = Math.Max(0, Math.Min(.22 * Tasten, (h - Tasten) * .5)); if (sh > 1) d.DrawRectangle(Merk("saum" + (int)h, () => new LinearGradientBrush(new GradientStopCollection { new GradientStop(F.C("#000B1420"), 0), new GradientStop(F.C("#F20B1420"), 1) }, new Point(0, h - sh), new Point(0, h)) { MappingMode = BrushMappingMode.Absolute }), null, new Rect(0, h - sh, w, sh));
        // Der Satz dazu steht dort, wo gerade kein Oktopus ist
        if (!string.IsNullOrEmpty(Satz) && h - Tasten > 36) { var zug = F.Zug(Satz, schrift, 15, F.Text); double br = zug.Breite + 28, best = satzX; Func<double, double> stoert = x => belegt.Sum(o => Math.Max(0, Math.Min(o[1], x + br) - Math.Max(o[0], x))); if (Satz != satzFuer || best + br > w - 10 || stoert(best) > 24) { /* er bleibt stehen, bis ein Oktopus davorläuft */ double wert = 1e9; for (int j = 0; j <= 24; j++) { double x = 14 + (w - br - 28) * j / 24, u = stoert(x) + Math.Min(x - 14, w - br - 14 - x) * .02; if (u < wert - .01) { wert = u; best = x; } } satzX = best; satzFuer = Satz; } double y = Tasten + (h - Tasten) / 2 + 2; d.DrawRoundedRectangle(F.B("#E61E3042"), null, new Rect(best, y - 16, br, 32), 16, 16); d.PushTransform(new TranslateTransform(best + 14, y - zug.Hoehe / 2)); d.DrawDrawing(zug.Bild); d.Pop(); }
        belegt.Clear(); }
    double satzX = 14; string satzFuer; readonly List<double[]> belegt = new List<double[]>(); static readonly Typeface schrift = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
}

partial class Fenster {
    readonly Oktopusse oktopusse = new Oktopusse { Visibility = Visibility.Collapsed }; readonly Border buehne = new Border { Height = 0 }; Grid klavierPlatz; string handSatz; double handSatzSeit = -99; int haltungNr;
    // Klaviatur und darunter die Bühne für die Oktopusse. Sie liegen über beidem und lassen jeden Klick durch
    UIElement KlavierPlatz() { klavierPlatz = new Grid(); klavierPlatz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); klavierPlatz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Grid.SetRow(buehne, 1); Grid.SetRowSpan(oktopusse, 2); klavierPlatz.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); klavierPlatz.ColumnDefinitions.Add(new ColumnDefinition()); /* links davon stehen im schmalen Studio die Oktavknöpfe */ foreach (var e in new UIElement[] { tasten, buehne, oktopusse }) { Grid.SetColumn(e, 1); klavierPlatz.Children.Add(e); } return klavierPlatz; }
    double KlavierHoch { get { return tasten.Height + buehne.Height; } }
    void KlavierMasse() { bool da = oktopusse.Visibility == Visibility.Visible; oktopusse.Tasten = tasten.Height; buehne.Height = da ? Math.Round(tasten.Height * (ActualHeight < 640 ? 0 : ActualHeight < 720 ? .4 : Oktopusse.Anteil)) : 0; /* in kleinen Fenstern gehen die Noten vor, dann schaut nur der halbe Kopf heraus */ if (!hinweisLuecke) hinweis.Margin = new Thickness(0, 0, 0, KlavierHoch + 76); onno.UnterRand = KlavierHoch; onno.Lege(); }
    bool OktoSinnvoll { get { return lied != null && (vorgabe == null || !vorgabe.Frei && !vorgabe.EgalTon && vorgabe.Akkorde == null) && lied.Noten.Any(n => n.Hand != 'x' && !Ton.Fern(n.M)); } }
    void OktoSetzen(bool spielerDa) {
        bool da = spielerDa && OktoSinnvoll && An("oktopus", true); var v = da ? Visibility.Visible : Visibility.Collapsed; if (oktopusse.Visibility != v) { oktopusse.Visibility = v; KlavierMasse(); } if (!da) { oktopusse.L = oktopusse.R = null; return; }
        OktoTakt(); }
    // Allgemeines zur Haltung, solange nichts läuft
    static readonly string[] haltung = { "Arm 1 ist dein Daumen, Arm 5 dein kleiner Finger", "Finger rund, als läge ein Ball in der Hand", "Handgelenk so hoch wie die Knöchel, Schultern locker", "Mit den Kuppen drücken, nicht mit den Nägeln", "Der Daumen drückt mit der Seite seiner Kuppe", "Schwarze Tasten sind für die langen Finger" };
    void OktoTakt() {
        if (oktopusse.Visibility != Visibility.Visible || lied == null) return; oktopusse.L = lied.Griffe('l'); oktopusse.R = lied.Griffe('r'); oktopusse.T = T; oktopusse.Frei = tasten.Buchstabe != null; oktopusse.Tempo = Tempo; oktopusse.Laeuft = laeuft; oktopusse.ZeigL = modus == "hoeren" || hand != "r"; oktopusse.ZeigR = modus == "hoeren" || hand != "l";
        if (!laeuft) { if (handSatz == null || !haltung.Contains(handSatz) || Jetzt - handSatzSeit > 9) { handSatz = haltung[haltungNr++ % haltung.Length]; handSatzSeit = Jetzt; } }
        else { string neu = null; foreach (var g in new[] { oktopusse.ZeigR ? oktopusse.R : null, oktopusse.ZeigL ? oktopusse.L : null }) { if (g == null || g.Count == 0) continue; int i = Oktopusse.Bei(g, T); for (int j = Math.Max(0, i); j < g.Count && g[j].T < T + .9 * Tempo && neu == null; j++) if (g[j].Regel != null && g[j].Bis > T) neu = oktopusse.ZeigL && oktopusse.ZeigR ? Spr.F(g == oktopusse.L ? "Links: {0}" : "Rechts: {0}", g[j].Regel) : g[j].Regel; }
            if (neu != handSatz && (Jetzt - handSatzSeit > 2.4 || haltung.Contains(handSatz))) { handSatz = neu; handSatzSeit = Jetzt; } }
        oktopusse.Zu = Jetzt % 4.3 < .13; oktopusse.Satz = haltung.Contains(handSatz) ? Spr.T(handSatz) : handSatz; oktopusse.Frisch(); }
}
}
