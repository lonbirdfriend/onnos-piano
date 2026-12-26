// ACHTUNG: Hier stehen alle Geheimnisse. Wer weiterliest, schummelt. Onno sieht das.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Klavier {
// Was auf der Bühne neben Onno noch reagiert
partial class OnnoBuehne {
    public Action<string, int> Fund; public double Disco = -99, Fische = -99, Cool = -99; readonly double[] schafZeit = { -99, -99, -99 }; readonly string[] schafText = { "", "", "" }; readonly double[] wolkeZeit = { -99, -99, -99 }; int schafe, wolkig, wackler; double schafLetzt = -99, wolkeLetzt = -99, turmLetzt = -99, postWeg = -99, bootWeg = -99, besuch = -99; string besuchBei = "", wackelBei = ""; double wackelZeit = -99; int turm;
    public bool Kopfueber { get { var h = Ding.Heute; return h.Month == 4 && h.Day == 1; } }
    static double Kreis(double x, double n) { return (x % n + n) % n; }
    // Alle 80 Sekunden kommt etwas vorbeigeschwommen
    double Runde { get { return (uhr + 25) % 80; } }
    bool PostDa { get { return Runde > 30 && Runde < 62 && uhr - postWeg > 60; } } bool BootDa { get { return Runde > 66 && Runde < 79 && uhr - bootWeg > 40; } }
    Point PostOrt(double w, double h) { return new Point(w * (1.04 - (Runde - 30) / 32 * 1.08 + HimmelWeg), h * .66 - 13 + Math.Sin(uhr * 2) * 2); }
    Point BootOrt(double w, double h) { double r = Runde - 66, auf = Math.Min(1, Math.Min(r / 1.5, (13 - r) / 1.5)); return new Point(w * (.66 + HimmelWeg) + r * 3, h * .66 - 6 + (1 - auf) * 26); }
    Point SonneOrt(double w, double h) { bool rand = Ding.RandUm(Ding.Uhr); return new Point(w * .8 + HimmelWeg * w, rand ? h * .66 - 18 : h * .17 + SichtOben * w / 1000); }
    Point WolkeOrt(int i, double w, double h) { return new Point((w * .4 * i + uhr * (5 + i * 2)) % (w + 120) - 60 + HimmelWeg * w, h * (.12 + .1 * i) + SichtOben * w / 1000); }
    Point SchafOrt(int i, double w, double h) { double gang = Math.Sin(uhr * .21 + i * 2) * 14, extra = uhr - schafZeit[i], hops = Math.Max(0, Math.Sin(uhr * 1.3 + i * 2.6) - .93) * 90; if (extra < .55) hops = 34 * Math.Sin(extra / .55 * Math.PI); if (uhr - Disco < 13) hops = Math.Abs(Math.Sin(uhr * 6 + i)) * 13; return new Point(w * (.36 + .24 * i) + Fern(0) * .85 * w + gang + (i == 2 ? w * .06 : 0), h * .66 + 13 + i % 2 * 9 - hops); }
    static bool Nah(Point a, Point b, double x, double y) { return Math.Abs(a.X - b.X) < x && Math.Abs(a.Y - b.Y) < y; }
    void Melde(string was, int n) { if (Fund != null) Fund(was, n); }
    // true, wenn dort etwas war
    public bool Umgebung(Point q) {
        double w = ActualWidth, h = ActualHeight; if (Drinnen) {
            double k = w / 1000; var m = new Point(q.X / k, q.Y / k); Platziert t = null; foreach (var p in Moebel.OrderBy(Tiefe)) if (p.Umriss.Contains(m)) t = p; if (t == null) return false;
            if (t.S.D.Id == "spielautomat") { Melde("automat", 1); return true; }
            if (t.S.D.Id.Contains("fenster")) { besuch = uhr; besuchBei = t.S.Key; Melde("fenster", 1); return true; }
            if (t.S.D.Id.Contains("uhr") || t.S.D.Id.Contains("wecker")) Melde("uhr", 1); wackler = wackelBei == t.S.Key && uhr - wackelZeit < 2.5 ? wackler + 1 : 1; wackelBei = t.S.Key; wackelZeit = uhr; Melde("moebel", wackler); return true; }
        if (BallonKlick(new Point(q.X * 1000 / w, q.Y * 1000 / w))) return true; if (Verdeckt(q.X * 1000 / w)) return false; if (Davor(q, w, h)) return Draussen(q, w, h, true);
        if (PostDa && Nah(q, PostOrt(w, h), 24, 17)) { postWeg = uhr; Melde("post", 1); return true; }
        if (BootDa && Nah(q, BootOrt(w, h), 24, 24)) { bootWeg = uhr; Melde("uboot", 1); return true; }
        for (int i = 0; i < 3; i++) if (Nah(q, SchafOrt(i, w, h), 22, 16)) { schafe = uhr - schafLetzt < 5 ? schafe + 1 : 1; schafLetzt = schafZeit[i] = uhr; schafText[i] = schafe.ToString(); Melde("schafe", schafe); if (schafe >= 7) schafe = 0; return true; }
        double hor = h * .66; if (Math.Abs(q.X - TurmX(w)) < 20 && q.Y > hor - 108 && q.Y < hor + 8) { turm = uhr - turmLetzt < 3 ? turm + 1 : 1; turmLetzt = uhr; if (turm == 3) { Disco = uhr; turm = 0; Melde("disco", 3); } else Melde("disco", turm); return true; }
        if (Nah(q, SonneOrt(w, h), 26, 26)) { Cool = uhr; Melde("sonne", 1); return true; }
        for (int i = 0; i < 3; i++) if (Nah(q, WolkeOrt(i, w, h), 38, 22)) { wolkig = uhr - wolkeLetzt < 5 ? wolkig + 1 : 1; wolkeLetzt = wolkeZeit[i] = uhr; if (wolkig == 3) { wolkig = 0; Fische = uhr; Melde("heringe", 3); } else Melde("heringe", wolkig); return true; }
        return Draussen(q, w, h, false); }
    // Nur für den Selbsttest: Was liegt hier?
    public string WasDa(Point q) { double w = ActualWidth, h = ActualHeight; if (PostDa && Nah(q, PostOrt(w, h), 20, 14)) return "post"; if (BootDa && Nah(q, BootOrt(w, h), 20, 20)) return "uboot"; for (int i = 0; i < 3; i++) if (Nah(q, SchafOrt(i, w, h), 18, 12)) return "schafe"; double hor = h * .66; if (Math.Abs(q.X - TurmX(w)) < 16 && q.Y > hor - 100 && q.Y < hor) return "disco"; if (Nah(q, SonneOrt(w, h), 20, 20)) return "sonne"; for (int i = 0; i < 3; i++) if (Nah(q, WolkeOrt(i, w, h), 30, 16)) return "heringe"; return ""; }
    static readonly Brush silber = F.B("#BFD0DB"), silber2 = F.B("#8FA6B5"), flasche = F.B("#7CC49A"), zettel = F.B("#F7EFD6"), stahl = F.B("#4B5B68"), nachthemd = F.B("#7FA6E0"), tropfen = F.B("#7CC3E6"); static readonly Brush[] bunt = { F.B("#FF5DA2"), F.B("#5CE1E6"), F.B("#FFD93D"), F.B("#8CFF66"), F.B("#B57BFF") };
    static void Fisch(DrawingContext d, double x, double y, double winkel, double gr) { d.PushTransform(new TranslateTransform(x, y)); d.PushTransform(new RotateTransform(winkel)); d.PushTransform(new ScaleTransform(gr, gr)); d.DrawEllipse(silber, null, new Point(0, 0), 15, 5.5); d.DrawGeometry(silber2, null, schwanz); d.DrawEllipse(schafkopf, null, new Point(9, -1.3), 1.4, 1.4); d.Pop(); d.Pop(); d.Pop(); } static readonly Geometry schwanz = Geometry.Parse("M-12 0 L-22 -7 L-19 0 L-22 7 Z"), muetze = Geometry.Parse("M-19 -8 C-14 -32 16 -34 30 -10 C18 -18 12 -14 14 -12 Z");
    // Alles steht in seiner Tiefe: erst Himmel, dann Meer, dann Land, dann die Häuser. Sonst schwimmt etwas vor einer Hauswand
    bool Klemme(DrawingContext d, double w) { if (zonen.Count == 0 || zonen.Any(z => z.X <= 0 && z.Y >= 1000)) return false; Zone(d, w / 1000); return true; }
    void AmHimmel(DrawingContext d, double w, double h) {
        if (sterne.Count > 0 && Nacht) foreach (var s in sterne) { double t = uhr - s.Zeit, gr = (t < .4 ? 1 + (1 - t / .4) * 2.2 : 1) * (1.5 + .5 * Math.Sin(uhr * 3 + s.X * 30)) * w / 500; double x = (s.X + HimmelWeg) * w, y = s.Y * h; d.DrawEllipse(Brushes.White, null, new Point(x, y), gr, gr); d.DrawEllipse(strahl, null, new Point(x, y), gr * 3.4, gr * .45); d.DrawEllipse(strahl, null, new Point(x, y), gr * .45, gr * 3.4); }
        double u = uhr - schnuppe; if (u >= 0 && u < 1.5) { double x = w * (.92 - u * .62 + HimmelWeg), y = h * (.08 + u * .26), l = w * .17; var p = new LinearGradientBrush(Color.FromArgb(230, 255, 243, 196), Color.FromArgb(0, 255, 243, 196), 0); p.Freeze(); var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x, y - 2.6), true, true); c.LineTo(new Point(x + l, y - l * .42), true, false); c.LineTo(new Point(x, y + 2.6), true, false); } g.Freeze(); d.PushOpacity(Math.Min(1, (1.5 - u) * 3)); d.DrawGeometry(p, null, g); d.DrawEllipse(Brushes.White, null, new Point(x, y), 3.6, 3.6); d.Pop(); }
        if (uhr - Cool < 20) { var p = SonneOrt(w, h); double fall = Math.Max(0, 1 - (uhr - Cool) * 3) * 40; if (Nacht) { d.PushTransform(new TranslateTransform(p.X, p.Y - fall)); d.DrawGeometry(nachthemd, null, muetze); d.DrawEllipse(Brushes.White, null, new Point(30, -9), 4.5, 4.5); d.Pop(); F.Schreibe(d, "z", p.X - 32, p.Y - 22 - Kreis(uhr * 9, 16), 17, Brushes.White); } else { var st2 = new Pen(schafkopf, 3); d.DrawRoundedRectangle(schafkopf, null, new Rect(p.X - 18, p.Y - 8 - fall, 16, 10), 3, 3); d.DrawRoundedRectangle(schafkopf, null, new Rect(p.X + 2, p.Y - 8 - fall, 16, 10), 3, 3); d.DrawLine(st2, new Point(p.X - 21, p.Y - 7 - fall), new Point(p.X + 21, p.Y - 7 - fall)); var mund = new StreamGeometry(); using (var c = mund.Open()) { c.BeginFigure(new Point(p.X - 8, p.Y + 8), false, false); c.QuadraticBezierTo(new Point(p.X, p.Y + 16), new Point(p.X + 10, p.Y + 6), true, true); } d.DrawGeometry(null, st2, mund); } } }
    void UnterWolken(DrawingContext d, double w, double h) {
        for (int i = 0; i < 3; i++) { double t = uhr - wolkeZeit[i]; if (t < 1.4) { var p = WolkeOrt(i, w, h); for (int n = 0; n < 5; n++) d.DrawEllipse(tropfen, null, new Point(p.X - 22 + n * 11, p.Y + 14 + ((t * 90 + n * 17) % 60)), 1.8, 3.4); } } }
    void AufDemMeer(DrawingContext d, double w, double h) {
        if (!PostDa && !BootDa) return; double hor = h * .66; bool zu = Klemme(d, w);
        if (PostDa) { var p = PostOrt(w, h); d.PushTransform(new TranslateTransform(p.X, p.Y)); d.PushTransform(new RotateTransform(-24 + Math.Sin(uhr * 1.7) * 14)); d.DrawRoundedRectangle(flasche, null, new Rect(-11, -5, 17, 10), 3, 3); d.DrawRectangle(flasche, null, new Rect(5, -2.2, 7, 4.4)); d.DrawRectangle(turmRot, null, new Rect(11, -2.4, 3, 4.8)); d.DrawRectangle(zettel, null, new Rect(-7, -2.4, 9, 4.8)); d.Pop(); d.Pop(); }
        if (BootDa) { var p = BootOrt(w, h); d.PushClip(new RectangleGeometry(new Rect(0, 0, w, hor - 3))); d.DrawRoundedRectangle(stahl, null, new Rect(p.X - 17, p.Y - 7, 34, 20), 6, 6); d.DrawRectangle(stahl, null, new Rect(p.X - 2, p.Y - 24, 4, 20)); d.DrawRectangle(stahl, null, new Rect(p.X - 2, p.Y - 24, 11, 5)); d.DrawEllipse(turmGelb, null, new Point(p.X + 9, p.Y - 21.5), 2, 2.6); d.DrawRectangle(turmGelb, null, new Rect(p.X - 9, p.Y - 2, 7, 5)); d.DrawRectangle(Brushes.White, null, new Rect(p.X + 2, p.Y - 2, 8, 2)); d.Pop(); }
        if (zu) d.Pop(); }
    void AmTurm(DrawingContext d, double w, double h) {
        double hor = h * .66; if (uhr - Disco >= 13) return; bool zu = Klemme(d, w);
        double disco = uhr - Disco; if (disco < 13) { d.PushOpacity(.34 * Math.Min(1, Math.Min(disco * 2, 13 - disco))); double tx = TurmX(w), ty = hor - 89; for (int i = 0; i < 5; i++) { d.PushTransform(new RotateTransform(-34 + i * 17 + Math.Sin(uhr * 2.6 + i * 1.3) * 22, tx, ty)); var s = new StreamGeometry(); using (var c = s.Open()) { c.BeginFigure(new Point(tx, ty), true, true); c.LineTo(new Point(tx + w * 1.2, ty - 34), true, false); c.LineTo(new Point(tx + w * 1.2, ty + 34), true, false); } d.DrawGeometry(bunt[(i + (int)(uhr * 3)) % 5], null, s); d.Pop(); } d.Pop(); } if (zu) d.Pop(); }
    void Blumen(DrawingContext d, double w, double h, bool fern) {
        if (blumen.Count == 0) return; bool zu = fern && Klemme(d, w);
        if (blumen.Count > 0) { double k = w / 700, r = Rund; blumen.RemoveAll(b => Kreis(Strecke - b.Weg, r) * (.85 + (b.Y - .7) * .7) > b.X + .1); foreach (var b in blumen) { if (b.Y < .75 != fern) continue; double t = uhr - b.Zeit, auf = t > 1 ? 1 : 1 - Math.Exp(-6 * t) * Math.Cos(t * 11), x = (b.X - Kreis(Strecke - b.Weg, r) * (.85 + (b.Y - .7) * .7)) * w, gr = Math.Max(.05, auf) * k * (.75 + (b.Y - .7) * 1.6); d.PushTransform(new MatrixTransform(gr, 0, 0, gr, x, b.Y * h)); d.PushTransform(new RotateTransform(Math.Sin(uhr * 1.6 + b.X * 20) * 5)); d.DrawRectangle(stiel, null, new Rect(-1.3, -20, 2.6, 20)); d.DrawEllipse(stiel, null, new Point(5, -7), 5, 2.2); for (int i = 0; i < 5; i++) d.DrawEllipse(bluete[b.Farbe], null, new Point(Math.Cos(i * 1.2566 - 1.57) * 5.6, -23 + Math.Sin(i * 1.2566 - 1.57) * 5.6), 4.3, 4.3); d.DrawEllipse(blumeMitte, null, new Point(0, -23), 3.6, 3.6); d.Pop(); d.Pop(); } }
        if (zu) d.Pop(); }
    // Steht an dieser Stelle ein Haus oder sonst etwas davor?
    bool Davor(Point q, double w, double h) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) { OrtMalen(d, w, h, "hinten", .6); VerbindungMalen(d, w, "vorn", .85); OrtMalen(d, w, h, "vorn", .85); } return VisualTreeHelper.HitTest(v, q) != null; }
    // Im Bild: hinter Onno
    void Hinten(DrawingContext d, double w, double h) { Blumen(d, w, h, false);
        for (int i = 0; i < 3; i++) { double t = uhr - schafZeit[i]; if (t < 1.2) { var p = SchafOrt(i, w, h); d.PushOpacity(1 - t / 1.2); F.Schreibe(d, schafText[i], p.X, p.Y - 34 - t * 22, 26, F.Sonne); d.Pop(); } } }
    // Vor Onno
    void Vorn(DrawingContext d, double w, double h) { double t = uhr - Fische; if (t < 8) for (int i = 0; i < 42; i++) { double los = i * .13, u = t - los; if (u < 0) continue; double y = -30 + u * (190 + i % 5 * 35), boden = h * (.74 + i * 37 % 23 / 100.0); if (y > boden) { double nach = (y - boden) / 230; if (nach > 1.2) continue; d.PushOpacity(1 - nach / 1.2); Fisch(d, (i * 71 + 29) % 100 / 100.0 * w, boden - Math.Abs(Math.Sin(nach * 9)) * 12, Math.Sin(uhr * 22 + i) * 16, 1.15); d.Pop(); } else Fisch(d, (i * 71 + 29) % 100 / 100.0 * w, y, 90 + Math.Sin(uhr * 7 + i) * 28, 1.15); } }
    void Moebelstueck(DrawingContext d, Platziert p) {
        if (RegtSich(p)) { RegungMalen(d, p); return; }
        double t = uhr - wackelZeit; bool wackelt = p.S.Key == wackelBei && t < .6; if (wackelt) { double a = 1 - t / .6; d.PushTransform(new TranslateTransform(0, -Math.Abs(Math.Sin(t / .6 * Math.PI * 2)) * 24 * a)); d.PushTransform(new RotateTransform(Math.Sin(t * 34) * 4 * a, p.X, p.Y)); } Stellen(d, p, uhr); if (wackelt) { d.Pop(); d.Pop(); }
        double b = uhr - besuch; if (p.S.Key == besuchBei && b < 5) { var u = p.Umriss; double auf = Math.Min(1, Math.Min(b * 2.2, (5 - b) * 2.2)), gr = Math.Min(u.Width, u.Height) / 150, x = u.X + u.Width / 2, y = u.Bottom - 26 * gr + (1 - auf) * 105 * gr; d.PushClip(new RectangleGeometry(new Rect(u.X, u.Y, u.Width, u.Height - 12 * gr))); d.PushTransform(new MatrixTransform(gr, 0, 0, gr, x, y)); d.PushTransform(new RotateTransform(Math.Sin(uhr * 2) * 5));
            d.DrawEllipse(wolle, null, new Point(0, 20), 56, 34); for (int i = 0; i < 5; i++) d.DrawEllipse(wolle, null, new Point(-26 + i * 13, -44 - Math.Sin(i / 4.0 * Math.PI) * 9), 12, 12); foreach (int s in new[] { -1, 1 }) { d.PushTransform(new RotateTransform(s * (22 + Math.Sin(uhr * 5) * 6), s * 24, -26)); d.DrawEllipse(schafkopf, null, new Point(s * 38, -26), 15, 7); d.Pop(); } d.DrawEllipse(schafkopf, null, new Point(0, -16), 25, 33); foreach (int s in new[] { -1, 1 }) { d.DrawEllipse(Brushes.White, null, new Point(s * 10, -25), 7.5, 8.5); d.DrawEllipse(schafkopf, null, new Point(s * 10 + Math.Sin(uhr * 1.6) * 3.4, -24), 3.4, 3.8); d.DrawEllipse(silber2, null, new Point(s * 5, -1), 2, 2.6); } double kau = Math.Sin(uhr * 9) * 3; d.DrawLine(new Pen(silber2, 2.4), new Point(-7 + kau, 8), new Point(7 + kau, 8)); d.DrawLine(new Pen(F.B("#7FC25E"), 2.6), new Point(5 + kau, 8), new Point(27 + kau, 13)); d.Pop(); d.Pop(); d.Pop(); } }
}

partial class Fenster {
    public static readonly string[] Geheim = { "disco", "schafe", "sonne", "heringe", "post", "uboot", "fenster", "moebel", "kluntje", "seegang", "wort", "schwarz", "moin", "altschule", "watt" }; public static int Gefunden { get { return AlleGeheim.Count(x => Stand.Hole("geheim:" + x) > 0); } }
    readonly Dictionary<string, double> geheimZeit = new Dictionary<string, double>(); bool Bald(string id, double sek) { double t; if (geheimZeit.TryGetValue(id, out t) && VerJetzt - t < sek) return true; geheimZeit[id] = VerJetzt; return false; }
    // Etwas entdeckt: beim ersten Mal Finderlohn, danach nur noch Quatsch
    void Entdeckt(string id, string spruch = null, Action danach = null) {
        spruch = spruch ?? "geheim:" + id; if (stube != null) OnnoSpruch(spruch, null, null, danach); else if (OnnoArt != 2 && !laeuft && !Program.Test) OnnoKommt(spruch, null, null, danach);
        if (Stand.Hole("geheim:" + id) > 0) return; Stand.Setze("geheim:" + id, 1); int lohn = Versteck.LohnFuer(id), n = Gefunden, alle = AlleGeheim.Length; string dazu = VerDazu(id); Laden.Verdiene(lohn); if (Geheim.Contains(id) && Geheim.All(x => Stand.Hole("geheim:" + x) > 0)) Laden.Verdiene(150); if (n == alle) Laden.Verdiene(200); Hinweis("ph-shooting-star-fill", n == alle ? Spr.F("Alle {0} Geheimnisse gefunden! Onno ist sprachlos. Fast.", n) : Spr.F("„{0}“: Geheimnis {1} von {2} entdeckt! Finderlohn: {3} Kluntjes.", Versteck.NameVon(id), n, alle, lohn) + dazu, F.C("#FFC857")); if (stube != null && stubeTab == "serie") { double y = stubeRolle.VerticalOffset; SeiteZeigen(); stubeRolle.ScrollToVerticalOffset(y); } }
    void Klangfolge(int programm, int laut, string toene, double lang, double luecke) { if (!StimmeAn) return; StimmeAus(); stimmZeit = folgeRest = 0; stimmFolge.Clear(); StimmeAuf(programm, laut); foreach (var t in toene.Split(' ')) stimmFolge.Enqueue(new[] { double.Parse(t), lang, luecke }); }
    void Maeh(int hoch) { Klangfolge(109, 58, string.Join(" ", new[] { 58, 57, 58, 57, 58, 57, 56 }.Select(x => (x + hoch).ToString()).ToArray()), .06, .004); }

    // Klicks auf der Bühne
    void BuehnenFund(string was, int n) {
        if (stube == null) return; bool frei = stube.V.Akt != "abflug" && stube.V.Akt != "einflug"; switch (was) { case "peng": case "absturz": case "rums": BallonFund(was, n); break;
            case "automat": if (frei) ZeigeAutomat(); break;
            case "schafe": Maeh(n % 5); if (n == 7 && frei) { var o = stube; Entdeckt("schafe", null, () => { if (stube == o) o.V.Spiele("schlaf"); }); } break;
            case "disco": if (n < 3) { if (StimmeAn) klang.An(9, 56, 70); } else { if (frei) stube.V.Spiele("tanz"); Entdeckt("disco"); stimmFolge.Clear(); Tanzlied(); } break;
            case "sonne": if (StimmeAn) klang.An(9, 81, 60); if (!Bald("sonne", 6)) Entdeckt("sonne", stube.B.Nacht ? "geheim:mond" : "geheim:sonne"); break;
            case "heringe": if (n < 3) { if (StimmeAn) klang.An(9, 70, 60); } else { if (frei) stube.V.Spiele("hops"); Entdeckt("heringe"); } break;
            case "post": Klangfolge(76, 80, "72 79 84", .1, .03); Entdeckt("post"); if (!Bald("postgeld", 50) && Stand.Hole("postgeld") != Laden.TagNr(DateTime.Now)) { Stand.Setze("postgeld", Laden.TagNr(DateTime.Now)); Laden.Verdiene(5); } break;
            case "uboot": Klangfolge(80, 60, "84 72 60 48 36", .09, .02); Entdeckt("uboot"); break;
            case "fenster": Maeh(3); if (!Bald("fenster", 5)) Entdeckt("fenster"); break;
            case "moebel": if (StimmeAn) klang.An(9, n % 2 == 0 ? 76 : 77, 80); if (n == 4) { if (frei) stube.V.Spiele("schreck"); Entdeckt("moebel"); } break; default: VerBuehne(was, n); break; } }

    // Kluntjes nachzählen
    int zaehlt; double zaehltZeit = -9; void KluntjeKlick() { if (stube == null) return; zaehlt = Jetzt - zaehltZeit < 3 ? zaehlt + 1 : 1; zaehltZeit = Jetzt; if (StimmeAn) klang.An(9, zaehlt % 2 == 0 ? 80 : 81, 70); stube.V.Streue(7, 1); if (zaehlt == 5) { zaehlt = 0; stube.V.Spiele("klapper"); Entdeckt("kluntje"); } }

    // Das Logo ist seetüchtig
    int logoKlick; double logoZeit = -9; void LogoKlick(FrameworkElement logo) {
        logoKlick = Jetzt - logoZeit < 2.5 ? logoKlick + 1 : 1; logoZeit = Jetzt; var dreh = new RotateTransform(); logo.RenderTransformOrigin = new Point(.5, .5); logo.RenderTransform = dreh; dreh.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-18 * logoKlick, 0, TimeSpan.FromMilliseconds(700)) { EasingFunction = new ElasticEase { Oscillations = 3 } }); if (logoKlick < 5) return; logoKlick = 0; if (!laeuft) Seegang(); }
    void Seegang() {
        var alles = Content as FrameworkElement; if (alles == null || alles.RenderTransform is TransformGroup && Bald("seegang", 7)) return; Bald("seegang", 7); var r = new RotateTransform(); var s = new ScaleTransform(1, 1); var g = new TransformGroup(); g.Children.Add(s); g.Children.Add(r); alles.RenderTransformOrigin = new Point(.5, .5); alles.RenderTransform = g;
        var a = new DoubleAnimationUsingKeyFrames(); double[] grad = { 0, 2.4, -2.8, 3.2, -3, 2.4, -1.6, .8, 0 }; for (int i = 0; i < grad.Length; i++) a.KeyFrames.Add(new EasingDoubleKeyFrame(grad[i], TimeSpan.FromSeconds(i * .8), new SineEase { EasingMode = EasingMode.EaseInOut })); var z = new DoubleAnimationUsingKeyFrames(); foreach (var k in new[] { new[] { 1.0, 0 }, new[] { 1.05, .8 }, new[] { 1.05, 5.4 }, new[] { 1, 6.4 } }) z.KeyFrames.Add(new LinearDoubleKeyFrame(k[0], TimeSpan.FromSeconds(k[1]))); a.Completed += (o, e) => { if (alles.RenderTransform == g) alles.RenderTransform = Transform.Identity; };
        r.BeginAnimation(RotateTransform.AngleProperty, a); s.BeginAnimation(ScaleTransform.ScaleXProperty, z); s.BeginAnimation(ScaleTransform.ScaleYProperty, z); Klangfolge(58, 96, "34 34", 1.1, .3); if (Program.Test) Entdeckt("seegang"); else OnnoGleich(1.6, () => Entdeckt("seegang")); }

    // Wörter aus Tönen, H und B wie im Deutschen, S ist Es. Auf Englisch heißen die Töne anders, darum kommen dort eigene Wörter dazu (Texte: Versteck.Lege)
    static readonly Dictionary<string, int[]> tonWort = new Dictionary<string, int[]> { { "cafe", new[] { 0, 9, 5, 4 } }, { "affe", new[] { 9, 5, 5, 4 } }, { "bach", new[] { 10, 9, 0, 11 } }, { "schaf", new[] { 3, 0, 11, 9, 5 } }, { "dach", new[] { 2, 9, 0, 11 } } }, tonWortEn = new Dictionary<string, int[]> { { "feed", new[] { 5, 4, 4, 2 } }, { "cabbage", new[] { 0, 9, 11, 11, 9, 7, 4 } }, { "face", new[] { 5, 9, 0, 4 } } }; readonly List<int> wortTon = new List<int>(); readonly List<double> wortZeit = new List<double>(); int schwarze;
    string GeheimTon(int m, double jetzt) {
        if (wortZeit.Count > 0 && jetzt - wortZeit[wortZeit.Count - 1] > 2.2) { wortTon.Clear(); wortZeit.Clear(); } wortTon.Add(m); wortZeit.Add(jetzt); if (wortTon.Count > 12) { wortTon.RemoveAt(0); wortZeit.RemoveAt(0); } schwarze = Ton.Schwarz(m) ? schwarze + 1 : 0; if (schwarze == 16) return "schwarz"; int n = wortTon.Count;
        foreach (var w in Spr.En ? tonWort.Concat(tonWortEn) : tonWort) { var f = w.Value; if (n < f.Length) continue; bool ja = true; for (int i = 0; i < f.Length && ja; i++) ja = wortTon[n - f.Length + i] % 12 == f[i] && (i == 0 || wortZeit[n - f.Length + i] - wortZeit[n - f.Length + i - 1] > .07); if (ja) { wortTon.Clear(); wortZeit.Clear(); return w.Key; } } return null; }
    void GeheimHoeren(int m) { VerHoeren(m); if (lied != null || laeuft || loop.NimmtAuf || loop.Spielt || OnnoArt == 2 && stube == null || tab == "Lernen" && UebungLaeuft && stube == null) { wortTon.Clear(); wortZeit.Clear(); schwarze = 0; return; } var g = GeheimTon(m, Jetzt); if (g == null || Program.Test || Bald("ton:" + g, stube == null ? 900 : 25)) return; onnoLetzt = Jetzt; OnnoGleich(.5, () => { if (laeuft) return; if (g == "schwarz") Entdeckt("schwarz"); else Entdeckt("wort", "geheim:wort:" + g); }); }

    // Getippt
    string getippt = ""; double getipptZeit; void Tippt(Key k) {
        if (Keyboard.FocusedElement is TextBox) { getippt = ""; return; }
        getippt = (Jetzt - getipptZeit > 2.5 ? "" : getippt) + "," + k; getipptZeit = Jetzt; if (getippt.Length > 200) getippt = getippt.Substring(100); VerTippt();
        if (getippt.EndsWith(",M,O,I,N,M,O,I,N")) { getippt = ""; Entdeckt("moin", "geheim:moinmoin"); } else if (getippt.EndsWith(",M,O,I,N") || Spr.En && getippt.EndsWith(",H,E,L,L,O")) Entdeckt("moin"); else if (getippt.EndsWith(",Up,Up,Down,Down,Left,Right,Left,Right,B,A")) { getippt = ""; var i = instrumente.FirstOrDefault(x => x.Name == "Videospiel"); if (i != null && stube == null && lied == null && tab == "Instrumente") Waehle(i, false); if (stube != null) stube.V.Spiele("salto"); Entdeckt("altschule", null, () => (stube ?? onno).V.Spiele("salto")); } }

    // Ganz leise gedreht
    int leiser; void LautGeaendert() { int nr = ++leiser; if (!IsLoaded || laut.Value > laut.Minimum + .001 || laeuft) return; if (Program.Test) return; OnnoGleich(1, () => { if (nr == leiser && !laeuft && !Bald("watt", 120)) Entdeckt("watt"); }); }

    // Karte in der Teestube
    UIElement GeheimKarte() {
        int n = Gefunden, alle = AlleGeheim.Length; var z = new DockPanel { LastChildFill = true };
        if (n < alle) { var b = Ui.Knopf("Tipp", () => { var offen = AlleGeheim.Where(x => Stand.Hole("geheim:" + x) == 0).ToArray(); if (offen.Length == 0 || stube == null || stube.V.Akt == "abflug" || stube.V.Akt == "einflug") return; int nr = Stand.Hole("tippnr"); Stand.Setze("tippnr", nr + 1); OnnoSpruch("tipp:" + offen[nr % offen.Length]); }); b.Background = F.Flaeche; b.FontSize = 14; b.Padding = new Thickness(14, 8, 14, 8); b.Margin = new Thickness(10, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, Dock.Right); z.Children.Add(b); }
        z.Children.Add(Ui.Spalte(Ui.Fett(Spr.F("Geheimnisse: {0} von {1} gefunden", n, alle), 16), Ui.Text(n == alle ? "Respekt. Mehr gibt es wirklich nicht. Glaub ich." : "Tipp auf ein Fragezeichen, dann murmelt Onno was.", 13.5, F.Text2))); return Ui.Rand(new Border { Background = F.Hoch, CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 12, 12, 8), Child = Ui.Spalte(z, GeheimListe()), MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left }, 0, 16, 0, 0); }
}
}
