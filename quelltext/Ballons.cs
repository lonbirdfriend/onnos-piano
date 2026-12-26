// Luftballons abschießen: Klick, Peng, und was daran hing, fällt herunter. Kleine Physik ohne Bibliothek: Auftrieb, Luftwiderstand, Drehung, Aufprall
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Ding {
    // g|ballon|nr x y r       ein Ballon oder seine Schnur (dann r = 0). Verschwindet, wenn Ballon nr geplatzt ist
    // g|last|nr x y art hoch  hängt an Ballon nr (9 = an allen, 0 = die ganze Kiste). art 0 fällt, 1 fliegt weg, 2 fällt und läuft davon. x y = Mitte, hoch = halbe Höhe
    public class Ballon { public int Nr; public double X, Y, R; public string Farbe; } public class Last { public int Nr, Art; public double X, Y, Hoch; }
    List<Ballon> ballons; readonly List<Last> lasten = new List<Last>();
    public List<Ballon> Ballons { get { if (ballons == null) { ballons = new List<Ballon>(); foreach (var e in Ebenen.Values) Suche(e); } return ballons; } } public List<Last> Lasten { get { var b = Ballons; return lasten; } }
    void Suche(List<Zug> l) { foreach (var z in l) if (z.Art == 'g') { if (z.Text == "ballon" && z.W[3] > 0) ballons.Add(new Ballon { Nr = (int)z.W[0], X = z.W[1], Y = z.W[2], R = z.W[3], Farbe = ErsteFarbe(z.Kinder) }); if (z.Text == "last") lasten.Add(new Last { Nr = (int)z.W[0], X = z.W[1], Y = z.W[2], Art = (int)z.W[3], Hoch = z.W[4] }); Suche(z.Kinder); } }
    static string ErsteFarbe(List<Zug> l) { foreach (var z in l) { if (z.Art == 'e') return z.Farbe; if (z.Art == 'g') { var f = ErsteFarbe(z.Kinder); if (f != null) return f; } } return null; }
    // Was beim nächsten Zeichnen fehlt: Bit nr für Ballons, Bit nr + 10 für Lasten
    public static int Weg; public static int LastBit(int nr) { return 1 << nr + 10; }
    public void NurLast(DrawingContext d, int palette, int nr, double uhr) { foreach (var e in Ebenen.Keys) { List<object> l; if (!fertig.TryGetValue(palette + e, out l)) continue; var b = SucheLast(l, nr); if (b != null) { Zeig(d, b.Kinder, uhr); return; } } }
    static Bewegt SucheLast(List<object> l, int nr) { foreach (var b in l.OfType<Bewegt>()) { if (b.Art == "last" && (int)b.W[0] == nr) return b; var c = SucheLast(b.Kinder, nr); if (c != null) return c; } return null; }
}
partial class OnnoBuehne {
    const double Schwere = 900; readonly Dictionary<Ding, int> ortWeg = new Dictionary<Ding, int>();
    class Teil { public Ding D; public int F_, Spiegel = 1; public Ding.Last L; public double X, Y, Vx, Vy, A, Va, Boden, Alt, Liegt = -1; } class Fetzen { public double X, Y, Vx, Vy, Alt; public Brush B; }
    readonly List<Teil> teile = new List<Teil>(); readonly List<Fetzen> fetzen = new List<Fetzen>(); double pengX, pengY, pengAlt = 9;
    static readonly string[] gelandet = { "Endstation. Alle aussteigen.", "Sanft geht anders.", "Fünf Sterne. Nicht weich, aber ehrlich.", "Na endlich. Ich hatte Hunger.", "Und wer bezahlt die Kiste?" };
    static int Bits(int m, Ding d) { return d.Ballons.Count(b => (m & 1 << b.Nr) == 0); }
    // Von den Einheiten des Dings auf die Bühne. Die lose Kiste dreht sich um ihre Mitte
    static Point Drauf(Vorbei g, double x, double y) { double a = g.A * Math.PI / 180, dy = y - 60, x1 = x * Math.Cos(a) - dy * Math.Sin(a), y1 = 60 + x * Math.Sin(a) + dy * Math.Cos(a); return new Point(g.X + g.Richtung * x1, g.Y + y1); }
    Ding.Ballon Treffer(Point m, out Vorbei wer, out Ding ort, out Point mitte) {
        wer = null; ort = null; mitte = m; Ding.Ballon b = null; double nah = 1e9;
        if (Oben != null && !(Verdeckt(m.X) && !Oben.Lose && Ohne(himmellos, m.X))) foreach (var x in Oben.D.Ballons) if ((Oben.Weg & 1 << x.Nr) == 0) { var p = Drauf(Oben, x.X, x.Y); double s = (p - m).Length - x.R - 9; if (s < 0 && s < nah) { nah = s; b = x; wer = Oben; mitte = p; } }
        if (!Verdeckt(m.X)) for (int i = 0; i < Orte.Count; i++) { double f = Fern(i + 1) * .85; if (Math.Abs(f) > 1.1 || IstSicht(Orte[i])) continue; int weg_; ortWeg.TryGetValue(Orte[i], out weg_); foreach (var x in Orte[i].Ballons) if ((weg_ & 1 << x.Nr) == 0) { var p = new Point(f * 1000 + x.X, x.Y); double s = (p - m).Length - x.R - 8; if (s < 0 && s < nah) { nah = s; b = x; wer = null; ort = Orte[i]; mitte = p; } } }
        return b; }
    public Point BallonOrt(Vorbei g, Ding.Ballon b) { return Drauf(g, b.X, b.Y); }
    public bool UeberBallon(Point q) { if (Drinnen || !Spaziert) return false; double k = ActualWidth / 1000; Vorbei g; Ding o; Point p; return Treffer(new Point(q.X / k, q.Y / k), out g, out o, out p) != null; }
    bool BallonKlick(Point m) {
        if (!Spaziert) return false; Vorbei g; Ding o; Point p; var b = Treffer(m, out g, out o, out p); if (b == null) return false; var d = g != null ? g.D : o; int f = g != null ? g.F_ : 0, weg_ = 0; if (g != null) weg_ = g.Weg; else ortWeg.TryGetValue(o, out weg_);
        weg_ |= 1 << b.Nr; int noch = Bits(weg_, d); pengX = p.X; pengY = p.Y; pengAlt = 0; var farbe = F.Pinsel(d.Ton_(b.Farbe ?? "#E4483D", f)); for (int i = 0; i < 9 && fetzen.Count < 60; i++) { double a = i * .7 + wegwurf.NextDouble(), v = 130 + wegwurf.Next(170); fetzen.Add(new Fetzen { X = p.X, Y = p.Y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v - 60, B = farbe }); }
        foreach (var l in d.Lasten) if (l.Nr > 0 && (weg_ & Ding.LastBit(l.Nr)) == 0 && (l.Nr == b.Nr || l.Nr == 9 && noch == 0)) { weg_ |= Ding.LastBit(l.Nr); var ort = g != null ? Drauf(g, l.X, l.Y) : new Point(p.X - b.X + l.X, l.Y); teile.Add(new Teil { D = d, F_ = f, L = l, Spiegel = g != null ? g.Richtung : 1, X = ort.X, Y = ort.Y, Vx = g != null ? g.Richtung * g.D.Preis * .6 : 0, Vy = l.Art == 1 ? -120 : 0, Va = l.Art == 0 ? wegwurf.Next(-150, 150) : 0, Boden = 640 + wegwurf.Next(34) - l.Hoch }); }
        if (g != null) { g.Weg = weg_; if (!g.Lose && d.Lasten.Any(l => l.Nr == 0)) { g.Lose = true; g.Vx = g.Richtung * g.D.Preis; g.Boden = 632; } if (g.Lose) { g.Vy += 30; g.Va += (b.X < 0 ? -1 : 1) * 16; } } else ortWeg[o] = weg_;
        Melde("peng", noch); if (noch == 0) Melde("absturz", g != null && g.Lose ? 1 : 0); return true; }
    static double Eck(double a) { double w = a * Math.PI / 180, m = -1e9; foreach (int x in new[] { -62, 62 }) foreach (int y in new[] { 0, 60 }) m = Math.Max(m, x * Math.Sin(w) + y * Math.Cos(w)); return m; }
    void BallonTakt(double dt) {
        if (pengAlt < 9) pengAlt += dt; if (ortWeg.Count > 0) for (int i = 0; i < Orte.Count; i++) if (Math.Abs(Fern(i + 1)) > 1.4) ortWeg.Remove(Orte[i]); // beim nächsten Mal ist wieder alles heil
        double welt = Tempo * 850; dt = Math.Min(dt, .1); int n = Math.Max(1, (int)Math.Ceiling(dt / .017)); double s = dt / n;
        for (int j = fetzen.Count - 1; j >= 0; j--) { var f = fetzen[j]; f.Alt += dt; f.Vx *= 1 - Math.Min(.9, 3 * dt); f.Vy += (Schwere * .45 - f.Vy * 2.2) * dt; f.X += f.Vx * dt; f.Y += f.Vy * dt; if (f.Alt > 1.5) fetzen.RemoveAt(j); }
        for (int j = teile.Count - 1; j >= 0; j--) { var t = teile[j]; t.Alt += dt; if (t.Liegt >= 0) t.Liegt += dt; for (int i = 0; i < n; i++) TeilSchritt(t, s, welt); if (t.X < -160 || t.X > 1160 || t.Y < -160 || t.L.Art == 0 && t.Liegt > 11) teile.RemoveAt(j); }
        var g = Oben; if (g == null) return; if (!g.Lose) { if (g.D.Ballons.Count > 0 && g.D.Lasten.Count > 0 && Bits(g.Weg, g.D) == 0) Oben = null; return; }
        g.Alt += dt; for (int i = 0; i < n; i++) KisteSchritt(g, s, welt); if (g.X < -200 || g.X > 1200) Oben = null; }
    void TeilSchritt(Teil t, double s, double welt) {
        if (t.L.Art == 1) { t.Vy -= 160 * s; t.Vx += 130 * t.Spiegel * s; t.X += (t.Vx - welt * .35) * s; t.Y += t.Vy * s; return; }
        bool unten = t.Y >= t.Boden - .5; t.Vy += (Schwere - t.Vy * .3) * s; t.X += (t.Vx - welt) * s; t.Y += t.Vy * s; t.A += t.Va * s; if (t.Y < t.Boden) { if (unten) t.Va *= 1 - 2 * s; return; }
        t.Y = t.Boden; if (t.L.Art == 2) { if (t.Liegt < 0) { t.Liegt = 0; Melde("rums", 2); } t.A = 0; t.Va = 0; t.Vx = t.Liegt > 1 ? 95 : 0; t.Vy = t.Liegt > 1 ? -150 : 0; return; }
        if (t.Liegt < 0) { t.Liegt = 0; Melde("rums", 0); } if (t.Vy > 80) { t.Vy *= -.36; t.Va = -t.Va * .5 + t.Vx * .4; t.Vx *= .5; } else { t.Vy = 0; t.Vx *= Math.Max(0, 1 - 9 * s); double ziel = Math.Round(t.A / 360) * 360; t.Va += ((ziel - t.A) * 70 - t.Va * 11) * s; } }
    void KisteSchritt(Vorbei g, double s, double welt) {
        var da = g.D.Ballons.Where(b => (g.Weg & 1 << b.Nr) == 0).ToList(); double auf = da.Count / (double)g.D.Ballons.Count; bool haengt = da.Count > 0;
        g.Vy += (Schwere * (1 - auf) - g.Vy * (haengt ? 3 : .2)) * s; if (haengt) { g.Vx += (g.Richtung * g.D.Preis * auf - g.Vx) * s; double ziel = -da.Average(b => b.X) * .4; g.Va += ((ziel - g.A) * 13 - g.Va * 1.5) * s; }
        g.X += (g.Vx - welt * (g.Liegt >= 0 ? 1 : .35 + .65 * Math.Min(1, Math.Max(0, g.Y / g.Boden)))) * s; g.Y += g.Vy * s; g.A += g.Va * s; double tief = g.Y + 60 + Eck(g.A); if (tief < g.Boden) return; g.Y -= tief - g.Boden;
        if (g.Vy > 90) { double wucht = g.Vy; g.Vy *= -.34; g.Vx *= .5; g.Va = -g.Va * .3 + wegwurf.Next(-1, 2) * 26; g.Staub = 0; Melde("rums", wucht > 350 ? 1 : 0); } else { g.Vy = Math.Min(0, g.Vy); g.Vx *= Math.Max(0, 1 - 8 * s); double ziel = Math.Round(g.A / 360) * 360; g.Va += ((ziel - g.A) * 90 - g.Va * 12) * s; }
        if (g.Liegt < 0) { g.Liegt = 0; g.Text = Spr.T(gelandet[wegwurf.Next(gelandet.Length)]); g.Sagt = g.Alt + .9; } g.Liegt += s; g.Staub += s; }
    void BallonMalen(DrawingContext d, double w) {
        double k = w / 1000; if (teile.Count > 0) { d.PushTransform(new ScaleTransform(k, k)); foreach (var t in teile) { if (t.L.Art != 1) Schatten(d, t.X, t.Boden + t.L.Hoch, (t.Boden - t.Y) / 400, 26); bool weg_ = t.L.Art == 0 && t.Liegt > 10; if (weg_) d.PushOpacity(Math.Max(0, 11 - t.Liegt)); d.PushTransform(new TranslateTransform(t.X, t.Y)); d.PushTransform(new RotateTransform(t.A)); d.PushTransform(new ScaleTransform(t.Spiegel, 1)); d.PushTransform(new TranslateTransform(-t.L.X, -t.L.Y)); t.D.NurLast(d, t.F_, t.L.Nr, uhr); d.Pop(); d.Pop(); d.Pop(); d.Pop(); if (weg_) d.Pop(); } d.Pop(); }
        var g = Oben; if (g == null || !g.Lose) return; d.PushTransform(new ScaleTransform(k, k)); Schatten(d, g.X, g.Boden, (g.Boden - g.Y - 120) / 460, 70);
        d.PushTransform(new TranslateTransform(g.X, g.Y)); d.PushTransform(new ScaleTransform(g.Richtung, 1)); d.PushTransform(new RotateTransform(g.A, 0, 60)); Ding.Weg = g.Weg; foreach (var e in new[] { "hinten", "vorn", "ueber" }) g.D.Male(d, g.F_, e, g.Liegt >= 0 ? 0 : uhr); Ding.Weg = 0; d.Pop(); d.Pop(); d.Pop();
        if (g.Staub < .6) { d.PushOpacity(.5 * (1 - g.Staub / .6)); for (int i = 0; i < 6; i++) d.DrawEllipse(schafkopfHell, null, new Point(g.X + (i - 2.5) * (26 + g.Staub * 60), g.Boden - 4 - g.Staub * 16), 9 + g.Staub * 18, 6 + g.Staub * 10); d.Pop(); } d.Pop(); }
    static readonly Brush schafkopfHell = F.B("#E9E2D2");
    static void Schatten(DrawingContext d, double x, double y, double hoch, double breit) { double f = 1 - Math.Max(0, Math.Min(1, hoch)); if (f < .05) return; d.PushOpacity(.2 * f); d.DrawEllipse(Brushes.Black, null, new Point(x, y), breit * (.5 + .5 * f), breit * .12); d.Pop(); }
    // Ganz vorn: Gummifetzen, der Knall und was die Kiste dazu sagt
    void BallonVorn(DrawingContext d, double w) {
        double k = w / 1000; if (fetzen.Count > 0 || pengAlt < .5) { d.PushTransform(new ScaleTransform(k, k)); foreach (var f in fetzen) { d.PushOpacity(Math.Min(1, (1.5 - f.Alt) * 2)); d.DrawEllipse(f.B, null, new Point(f.X, f.Y), 5.5, 2.5 + 2 * Math.Abs(Math.Sin(f.Alt * 14 + f.X))); d.Pop(); }
            if (pengAlt < .5) { double r = 20 + pengAlt * 90; d.PushOpacity(1 - pengAlt * 2); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + .3; d.DrawLine(knall, new Point(pengX + Math.Cos(a) * r, pengY + Math.Sin(a) * r), new Point(pengX + Math.Cos(a) * (r + 13), pengY + Math.Sin(a) * (r + 13))); } F.Schreibe(d, "Peng!", pengX, pengY - 8 - pengAlt * 40, 27, Brushes.White); d.Pop(); } d.Pop(); }
        if (Oben != null && Oben.Lose && Oben.Sagt >= 0 && Oben.Alt >= Oben.Sagt) { var gast = Gast; Gast = Oben; GastSpruch(d, w); Gast = gast; } }
    static readonly Pen knall = Fest_(new Pen(Brushes.White, 4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }); static Pen Fest_(Pen p) { p.Freeze(); return p; }
}
partial class Fenster {
    // Töne und Sprüche zum Ballonschießen
    void BallonFund(string was, int n) {
        bool frei = stube.V.Akt != "abflug" && stube.V.Akt != "einflug"; if (was == "peng") { if (StimmeAn) { klang.An(9, 39, 104); klang.An(9, 37, 84); } if (frei && n > 0 && !stube.Spricht && zufall.Next(3) == 0) stube.V.Spiele("schreck"); }
        else if (was == "absturz") { if (n == 1) Klangfolge(78, 56, "93 91 89 87 85 83 81 79 77 75 73 71", .045, .004); if (!Bald("ballon", 25) && frei) OnnoGleich(n == 1 ? 2.6 : 1.2, () => { if (stube != null && !stube.Spricht) OnnoSpruch(n == 1 ? "luftschaf" : "ballon"); }); }
        else if (was == "rums") { if (StimmeAn) klang.An(9, n == 1 ? 41 : 43, n == 1 ? 100 : 66); if (n > 0) Maeh(n * 2); } }
}
}
