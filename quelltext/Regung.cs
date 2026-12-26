// Dinge, die auf einen Klick reagieren: Türen gehen auf, Lampen an, Uhren schlagen. Was welches Stück tut, steht in daten/regung.txt
// Ein Stück hat höchstens zwei Zustände. Der zweite ist dasselbe Möbel mit ein paar Zeichenteilen mehr und wird wie jedes andere Möbel gezeichnet,
// deshalb kostet er in Ruhe nichts. Bewegt wird nur kurz nach dem Klick
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class Ding {
    public int Zustand; // 1: der zweite Zustand eines Möbels
    // Dasselbe Ding mit zusätzlichen Zeichenteilen. still nimmt Bewegungen weg (puls, dreh, schweb …), also Flammen und Lichtkegel, ohne lässt Teile einer Farbe weg
    public Ding Mit(Ding dazu, string still, string ohne) {
        var d = new Ding { Id = Id, Platz = Platz, Name = Name, Preis = Preis, Saison = Saison, Sagt = Sagt, Datei = Datei, Frei = Frei, Woche = Woche, Start = Start, Zustand = 1, umriss = Umriss }; d.Farben.AddRange(Farben); d.Paletten.AddRange(Paletten);
        foreach (var e in new[] { "hinten", "vorn", "ueber" }) { var l = new List<Zug>(); List<Zug> a; if (Ebenen.TryGetValue(e, out a)) l.AddRange(still != "" || ohne != "" ? Ruhende(a, still.Split(' '), ohne) : a); if (dazu != null && dazu.Ebenen.TryGetValue(e, out a)) l.AddRange(a); if (l.Count > 0) d.Ebenen[e] = l; } return d; }
    static List<Zug> Ruhende(List<Zug> l, string[] weg, string ohne) { var r = new List<Zug>(); foreach (var z in l) { if (z.Art != 'g') { if (ohne == "" || z.Farbe == null || !z.Farbe.StartsWith(ohne)) r.Add(z); continue; } if (weg.Contains(z.Text)) continue; r.Add(new Zug { Art = 'g', Text = z.Text, W = z.W, Kinder = Ruhende(z.Kinder, weg, ohne) }); } return r; }
}
class Regung {
    public string Id, Ort = ""; public Rect Stelle = Rect.Empty; public Ding An; public string Still = "", Ohne = "", Ruf; public Point RufOrt; public bool Kurz; public double Dauer = .3; public readonly List<KeyValuePair<string, double[]>> Spiele = new List<KeyValuePair<string, double[]>>(); public int[] Klang; public double[] Takt; public string Toene; public readonly List<int[]> Schlaege = new List<int[]>();
    public bool Schaltet { get { return (An != null || Still != "" || Ohne != "") && !Kurz; } }
    static double[] Z(string s) { return s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }
    static Dictionary<string, Regung> alle; public static Dictionary<string, Regung> Alle { get { return alle ?? (alle = Lies("daten/regung.txt", null)); } }
    // Gezeichnet wird im Format der Kram-Dateien, dazu kommen: stelle (Klickfläche an einem Ort), spiel, ton, schlag, still, kurz
    public static Dictionary<string, Regung> Lies(string datei, List<string> klagen) {
        var r = new Dictionary<string, Regung>(); if (!File.Exists(datei)) return r; try { Regung g = null; int nr = 0; foreach (var roh in File.ReadAllLines(datei, Encoding.UTF8)) { nr++; var t = roh.Trim().Split('|').Select(x => x.Trim()).ToArray(); try { switch (t[0]) {
            case "ding": g = r[t[1]] = new Regung { Id = t[1], Ort = t[2] == "ort" ? t[1].Split('.')[0] : "" }; break; case "stelle": { var w = Z(t[1]); g.Stelle = new Rect(w[0], w[1], w[2], w[3]); break; }
            case "spiel": { var w = t.Length > 2 ? Z(t[2]) : new double[0]; g.Spiele.Add(new KeyValuePair<string, double[]>(t[1], w)); g.Dauer = Math.Max(g.Dauer, 1.4); break; } case "ton": { var w = Z(t[1]); g.Klang = new[] { (int)w[0], (int)w[1] }; g.Takt = new[] { w[2], w[3] }; g.Toene = t[2]; break; }
            case "schlag": { var w = Z(t[1]); g.Schlaege.Add(new[] { (int)w[0], (int)w[1], w.Length > 2 ? (int)w[2] : 0 }); break; } case "still": g.Still = t.Length > 1 ? t[1] : "puls blink"; break; case "ohne": g.Ohne = t[1]; break; case "ruf": { var w = Z(t[1]); g.RufOrt = new Point(w[0], w[1]); g.Ruf = t[2]; g.Dauer = Math.Max(g.Dauer, 1.4); break; } case "kurz": g.Kurz = true; g.Dauer = Math.Max(g.Dauer, 1.4); break; } } catch (Exception e) { if (klagen != null) klagen.Add("Zeile " + nr + ": " + e.Message); } }
            var form = klagen == null ? null : new List<string>(); foreach (var d in Ding.Lies(datei, form)) if (r.ContainsKey(d.Id)) r[d.Id].An = d; if (klagen != null) klagen.AddRange(form.Where(x => !x.Contains("Unbekannte Zeile") && !x.Contains("nichts zu zeichnen"))); foreach (var x in r.Values) Namen.Gib(x);
        } catch (IOException) { } catch (UnauthorizedAccessException) { } return r; }
    public static Regung Zu(Ding d) { Regung r; return Alle.TryGetValue(d.Id, out r) && r.Ort == "" ? r : null; }

    // ---------- Zustand eines Möbels ----------
    static readonly Dictionary<Ding, Ding> zweite = new Dictionary<Ding, Ding>(); public static bool IstAn(string key) { return Stand.Hole("regung:" + key) > 0; }
    public static Ding Form(Ding d, bool an) { var grund = d.Zustand == 0 ? d : Ding.Such(d.Id) ?? d; if (!an || grund.Zustand != 0) return grund; Ding z; if (zweite.TryGetValue(grund, out z)) return z; var r = Zu(grund); return zweite[grund] = r == null || !r.Schaltet ? grund : grund.Mit(r.An, r.Still, r.Ohne); }
    // Stellt alle Möbel auf ihren gemerkten Zustand. Zurück kommt, was davon anders ist als sonst, fürs Foto vom Raum
    public static string Stellen(List<Platziert> l) { var b = ""; foreach (var p in l) { var r = Zu(p.S.D); if (r == null || !r.Schaltet) continue; bool an = IstAn(p.S.Key); if (an) b += "|" + p.S.Key; var d = Form(p.S.D, an); if (d != p.S.D) p.S = new Stueck { D = d, F_ = p.S.F_ }; } return b; }
}
partial class OnnoBuehne {
    public Action<Regung, double> Geregt; string regtBei = ""; Regung regt_; double regtZeit = -99; Stueck regtAlt; int regtOft; readonly HashSet<string> ortAn = new HashSet<string>(); double gastHops = -99;
    bool RegtSich(Platziert p) { return regt_ != null && p.S.Key == regtBei && uhr - regtZeit < regt_.Dauer; }
    Platziert Darauf(Point m) { Platziert t = null; double tt = 0; foreach (var p in Moebel) if (p.Umriss.Contains(m)) { double x = Tiefe(p); if (t == null || x >= tt) { t = p; tt = x; } } return t; }
    // Ort und Stelle unter der Maus, die vorderste zuerst
    Regung OrtStelle(Point m) { if (!Spaziert || Verdeckt(m.X)) return null; for (int i = 0; i < Orte.Count; i++) { double x = Fern(i + 1) * 850; if (Math.Abs(x) > 1100) continue; foreach (var r in Regung.Alle.Values) if (r.Ort == Orte[i].Id && r.Stelle.Contains(new Point(m.X - x, m.Y))) return r; } return null; }
    bool AufGast(Point m) { if (Gast == null || !Spaziert || Verdeckt(Gast.X) && Ohne(leutelos, Gast.X)) return false; var u = Gast.D.Umriss; u.Inflate(-u.Width * .12, -4); return u.Contains(new Point((m.X - Gast.X) * Gast.Richtung, m.Y - Gast.Y)); }
    // Für den Mauszeiger: Hier lohnt sich ein Klick
    public bool Reagiert(Point q) { if (!Szene || Einrichten || ActualWidth < 10) return false; double k = ActualWidth / 1000; var m = new Point(q.X / k, q.Y / k); if (!Drinnen) return AufGast(m) || OrtStelle(m) != null; var p = Darauf(m); return p != null && (p.S.D.Id == "spielautomat" || Regung.Zu(p.S.D) != null); }
    public bool Regen(Point q) {
        double k = ActualWidth / 1000; var m = new Point(q.X / k, q.Y / k); Regung r;
        if (Drinnen) { var p = Darauf(m); r = p == null ? null : Regung.Zu(p.S.D); if (r == null) return false; regtOft = regtBei == p.S.Key && uhr - regtZeit < 2.5 ? regtOft + 1 : 1; regt_ = r; regtBei = p.S.Key; regtZeit = uhr; regtAlt = p.S; if (r.Schaltet) { bool an = !Regung.IstAn(p.S.Key); Stand.Setze("regung:" + p.S.Key, an ? 1 : 0); p.S = new Stueck { D = Regung.Form(p.S.D, an), F_ = p.S.F_ }; } if (Geregt != null) Geregt(r, p.X); if (regtOft == 4) Melde("moebel", 4); return true; }
        if (Oben != null && UeberBallon(q)) return false; if (AufGast(m)) { gastHops = uhr; Gast.Sagt = Gast.Alt; Gast.Text = moin[wegwurf.Next(moin.Length)]; if (Geregt != null) Geregt(null, Gast.X); return true; }
        r = OrtStelle(m); if (r == null) return false; regt_ = r; regtBei = r.Id; regtZeit = uhr; if (r.Schaltet && !ortAn.Remove(r.Id)) ortAn.Add(r.Id); if (Geregt != null) Geregt(r, m.X); return true; }
    // Ein Möbel, das sich gerade regt
    void RegungMalen(DrawingContext d, Platziert p) {
        double t = uhr - regtZeit, a = Math.Max(0, 1 - t / regt_.Dauer), g = p.Umriss.Width / Math.Max(1, p.S.D.Umriss.Width), s = p.Spiegel ? -1 : 1; int auf = 0; Func<double[], Point> ort = w => new Point(p.X + s * g * w[0], p.Y + g * w[1]);
        foreach (var x in regt_.Spiele) { var w = x.Value; if (x.Key == "wipp") { var o = ort(w); d.PushTransform(new RotateTransform(s * w[2] * Math.Sin(t / regt_.Dauer * Math.PI * 4) * a, o.X, o.Y)); auf++; } else if (x.Key == "dreh") { var o = ort(w); double u = t / regt_.Dauer; u = 1 - (1 - u) * (1 - u) * (1 - u); d.PushTransform(new RotateTransform(360 * u, o.X, o.Y)); auf++; } else if (x.Key == "ruettel") { d.PushTransform(new TranslateTransform(Math.Sin(t * 62) * w[0] * a, Math.Cos(t * 47) * w[0] * .4 * a)); auf++; } else if (x.Key == "huepf") { d.PushTransform(new TranslateTransform(0, -Math.Abs(Math.Sin(t / regt_.Dauer * Math.PI * 2)) * w[0] * a)); auf++; } }
        if (regt_.Schaltet && regtAlt != null && t < .24) { var neu = p.S; p.S = regtAlt; Stellen(d, p, uhr); p.S = neu; var u = p.Umriss; u.Inflate(160, 160); F.Deck(d, t / .24, u); Stellen(d, p, uhr); d.Pop(); d.Pop(); } else Stellen(d, p, uhr);
        if (regt_.Kurz || regt_.Spiele.Count > 0 || regt_.Ruf != null) { d.PushTransform(new MatrixTransform(s * g, 0, 0, g, p.X, p.Y)); gespiegelt = p.Spiegel; Beiwerk(d, regt_, t, p.S.F_); gespiegelt = false; d.Pop(); } for (; auf > 0; auf--) d.Pop(); }
    static readonly Brush kugelMeer = F.B("#4E93AE"), kugelLand = F.B("#6FAE62"), dampfB = F.B("#F4F8FA"), notenB = F.B("#22303C"), funkeB = F.B("#FFC54A");
    // Was für einen Augenblick dazukommt: Dampf, Noten, Blasen, Klangringe
    internal void Beiwerk(DrawingContext d, Regung r, double t, int farbe) {
        double u = t / r.Dauer; if (u < 0 || u >= 1) return;
        foreach (var x in r.Spiele) { var w = x.Value; switch (x.Key) {
            case "dampf": for (int i = 0; i < 4; i++) { double v = u * 1.5 - i * .16; if (v <= 0 || v >= 1) continue; d.DrawEllipse(F.Zart(dampfB, .62 * Math.Sin(v * Math.PI)), null, new Point(w[0] + Math.Sin(v * 6 + i) * 7, w[1] - v * 74), 6 + v * 13, 5 + v * 11); } break;
            case "noten": for (int i = 0; i < 3; i++) { double v = u * 1.4 - i * .2; if (v <= 0 || v >= 1) continue; double nx = w[0] + (i - 1) * 26 + Math.Sin(v * 5 + i) * 8, ny = w[1] - v * 66; var b = F.Zart(notenB, Math.Sin(v * Math.PI)); d.DrawEllipse(b, null, new Point(nx, ny), 7, 5.4); d.DrawRectangle(b, null, new Rect(nx + 4.6, ny - 25, 2.6, 25)); d.DrawRectangle(b, null, new Rect(nx + 4.6, ny - 25, 11, 4.4)); } break;
            case "blasen": for (int i = 0; i < 7; i++) { double v = u * 1.5 - i * .08; if (v <= 0 || v >= 1) continue; d.DrawEllipse(F.Zart(Brushes.White, .75 * Math.Sin(v * Math.PI)), null, new Point(w[0] + (i * 37 % 100 / 100.0 - .5) * w[2] + Math.Sin(v * 9 + i) * 4, w[1] - v * w[3]), 3 + i % 3 * 1.8, 3 + i % 3 * 1.8); } break;
            case "funken": for (int i = 0; i < 9; i++) { double v = u * 1.4 - i % 3 * .12; if (v <= 0 || v >= 1) continue; double w0 = i * .7; d.DrawEllipse(F.Zart(funkeB, 1 - v), null, new Point(w[0] + Math.Cos(w0) * w[2] * v * .6, w[1] - v * w[2] * (.6 + i % 4 * .2)), 3.2, 3.2); } break;
            case "ringe": for (int i = 0; i < 3; i++) { double v = u * 1.5 - i * .22; if (v <= 0 || v >= 1) continue; var st = new Pen(F.Zart(Brushes.White, .6 * (1 - v)), 3.5); st.Freeze(); d.DrawEllipse(null, st, new Point(w[0], w[1]), w[2] * (.4 + v), w[2] * (.4 + v)); } break;
            case "flocken": for (int i = 0; i < 14; i++) { double v = u * 1.3 - i % 5 * .06; if (v <= 0 || v >= 1) continue; double fx = (i * 61 % 100 / 100.0 - .5) * 1.5 * w[2], hoch = Math.Sqrt(Math.Max(0, w[2] * w[2] - fx * fx)) * .86; d.DrawEllipse(F.Zart(Brushes.White, Math.Min(1, (1 - v) * 4)), null, new Point(w[0] + fx + Math.Sin(v * 8 + i) * 3, w[1] - hoch + 2 * hoch * v), 2.4, 2.4); } break;
            case "kugel": { double weg = 1 - (1 - u) * (1 - u); F.Deck(d, Math.Min(1, Math.Min(u, 1 - u) * 9), new Rect(w[0] - w[2], w[1] - w[2], 2 * w[2], 2 * w[2])); d.PushClip(new EllipseGeometry(new Point(w[0], w[1]), w[2], w[2])); d.DrawRectangle(kugelMeer, null, new Rect(w[0] - w[2], w[1] - w[2], 2 * w[2], 2 * w[2])); for (int i = 0; i < 9; i++) d.DrawEllipse(kugelLand, null, new Point(w[0] - w[2] * 1.5 + Kreis(i * w[2] * .72 + weg * w[2] * 9, w[2] * 3.2), w[1] + (i * 53 % 100 / 100.0 - .5) * 1.4 * w[2]), w[2] * (.2 + i % 3 * .09), w[2] * (.15 + i % 2 * .12)); d.DrawEllipse(F.Zart(Brushes.White, .18), null, new Point(w[0] - w[2] * .35, w[1] - w[2] * .4), w[2] * .4, w[2] * .3); d.Pop(); d.Pop(); d.Pop(); break; } } }
        if (r.Kurz && r.An != null) { F.Deck(d, Math.Min(1, Math.Min(u, 1 - u) * 7), new Rect(-600, -800, 2200, 1700)); foreach (var e in new[] { "hinten", "vorn", "ueber" }) r.An.Male(d, 0, e, t); d.Pop(); d.Pop(); }
        if (r.Ruf != null) { double auf = Math.Min(1, Math.Min(t * 7, (r.Dauer - t) * 7)), b = r.Ruf.Length * 15 + 40; d.PushTransform(new TranslateTransform(r.RufOrt.X, r.RufOrt.Y)); d.PushTransform(new ScaleTransform(gespiegelt ? -auf : auf, auf)); d.DrawRoundedRectangle(Brushes.White, null, new Rect(-b / 2, -56, b, 44), 20, 20); d.DrawGeometry(Brushes.White, null, rufZipfel); F.Schreibe(d, r.Ruf, 0, -34, 26, notenB); d.Pop(); d.Pop(); } }
    bool gespiegelt; static readonly Geometry rufZipfel = F.G("M-10 -16 L10 -16 L-4 0 Z");
    // Orte: was geschaltet ist oder sich gerade regt
    void OrtRegungMalen(DrawingContext d, double w) {
        bool jetzt = regt_ != null && regt_.Ort != "" && uhr - regtZeit < regt_.Dauer; if (!jetzt && ortAn.Count == 0) return; double k = w / 1000; for (int i = 0; i < Orte.Count; i++) { double x = Fern(i + 1) * .85; if (Math.Abs(x) > 1.12) continue; foreach (var r in Regung.Alle.Values) { if (r.Ort != Orte[i].Id) continue; bool dran = jetzt && r == regt_, an = ortAn.Contains(r.Id); if (!dran && !an) continue; d.PushTransform(new MatrixTransform(k, 0, 0, k, x * w, 0)); double t = uhr - regtZeit; if (r.Schaltet && r.An != null && (an || dran && t < .24)) { double deck = !dran ? 1 : an ? Math.Min(1, t / .24) : 1 - t / .24; F.Deck(d, deck, new Rect(-200, 0, 1400, 800)); foreach (var e in new[] { "hinten", "vorn", "ueber" }) r.An.Male(d, 0, e, uhr); d.Pop(); d.Pop(); } if (dran) Beiwerk(d, r, t, 0); d.Pop(); } } }
    double GastHub { get { double t = uhr - gastHops; return t < .5 ? 26 * Math.Sin(t / .5 * Math.PI) : 0; } }
}
partial class Fenster {
    // Ton dazu, leise und nur, wenn Onnos Stimme an ist. Ab und zu schaut er kurz hin
    void RegungKlang(Regung r, double x) {
        if (stube == null) return; var o = stube; if (r == null) { if (StimmeAn) klang.An(9, 76, 46); return; } foreach (var s in r.Schlaege) { var n = s; if (n[2] == 0) { if (StimmeAn) klang.An(9, n[0], n[1]); } else if (!Program.Test) OnnoGleich(n[2] / 1000.0, () => { if (StimmeAn) klang.An(9, n[0], n[1]); }); } if (r.Klang != null && !o.V.Redet) Klangfolge(r.Klang[0], r.Klang[1], r.Toene, r.Takt[0], r.Takt[1]);
        if (Program.Test || o.V.Akt != "steh" || o.Spricht || !o.B.Drinnen || zufall.Next(3) > 0) return; double seite = x < o.B.FussX * 1000 / Math.Max(1, o.B.ActualWidth) ? -1 : 1; o.V.Seite = seite; OnnoGleich(1.7, () => { if (stube == o) o.V.Seite = 1; }); }
#if PROBE
    // --regung bild.png [Kram-Datei]: alle reagierenden Stücke in beiden Zuständen, mit Maßgitter
    public static int RegungBogen(string[] a) {
        var klagen = new List<string>(); var alle = Regung.Lies("daten/regung.txt", klagen); if (a.Length > 2) foreach (var d in Ding.Lies(a[2], null)) if (Ding.Such(d.Id) == null) Ding.Dazu(d); var l = alle.Values.ToList(); const int B = 700, H = 470, sp = 4; int ze = (l.Count + sp - 1) / sp; var bild = new DrawingVisual();
        using (var d = bild.RenderOpen()) { d.DrawRectangle(F.B("#24384C"), null, new Rect(0, 0, B * sp, H * ze)); for (int i = 0; i < l.Count; i++) { var r = l[i]; d.PushTransform(new TranslateTransform(i % sp * B, i / sp * H)); d.PushClip(new RectangleGeometry(new Rect(2, 2, B - 4, H - 26))); d.DrawRectangle(F.B("#D9C7A5"), null, new Rect(0, 0, B, H));
            if (r.Ort != "") { var o = OnnoBuehne.WegDing(r.Ort); if (o == null) { klagen.Add(r.Id + " fehlt"); d.Pop(); d.Pop(); continue; } var s = r.Stelle; double m = Math.Min(B / 2 / (s.Width + 160), (H - 30) / (s.Height + 160)); for (int q = 0; q < 2; q++) { d.PushClip(new RectangleGeometry(new Rect(q * B / 2, 0, B / 2, H))); d.PushTransform(new MatrixTransform(m, 0, 0, m, q * B / 2 + (80 - s.X) * m, (100 - s.Y) * m)); o.Male(d, 0, "vorn", 1); if (q == 0) { Gitter(d, new Rect(s.X - 80, s.Y - 100, s.Width + 160, s.Height + 200), m); d.DrawRectangle(null, new Pen(Brushes.Red, 2), s); } else { if (r.An != null) foreach (var e in new[] { "hinten", "vorn", "ueber" }) r.An.Male(d, 0, e, .5); new OnnoBuehne().Beiwerk(d, r, r.Dauer * .4, 0); } d.Pop(); d.Pop(); } }
            else { var g = Ding.Such(r.Id); if (g == null) klagen.Add(r.Id + " fehlt"); else { var u = g.Umriss; double m = Math.Min((B / 2 - 8) / (u.Width + 40), (H - 40) / (u.Height + 60)); for (int q = 0; q < 2; q++) { d.PushClip(new RectangleGeometry(new Rect(q * B / 2, 0, B / 2, H))); d.PushTransform(new MatrixTransform(m, 0, 0, m, q * B / 2 + (20 - u.X) * m, (30 - u.Y) * m)); var f = q == 0 || !r.Schaltet ? g : Regung.Form(g, true); foreach (var e in new[] { "hinten", "vorn", "ueber" }) f.Male(d, 0, e, .5); if (q == 0) Gitter(d, u, m); else new OnnoBuehne().Beiwerk(d, r, r.Dauer * .4, 0); d.Pop(); d.Pop(); } } }
            d.Pop(); F.Schreibe(d, r.Id, B / 2, H - 13, 14, F.Text); d.Pop(); } }
        var rb = new System.Windows.Media.Imaging.RenderTargetBitmap(B * sp, H * ze, 96, 96, PixelFormats.Pbgra32); rb.Render(bild); var p = new System.Windows.Media.Imaging.PngBitmapEncoder(); p.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rb)); using (var o = File.Create(a[1])) p.Save(o); File.WriteAllText(a[1] + ".txt", string.Join("\r\n", klagen.ToArray())); return 0; }
    static void Gitter(DrawingContext d, Rect u, double m) { double st = u.Width > 260 || u.Height > 260 ? 50 : 20; for (double x = Math.Ceiling(u.Left / st) * st; x <= u.Right; x += st) { d.DrawLine(new Pen(F.B("#90FF2D6D"), .7 / m), new Point(x, u.Top), new Point(x, u.Bottom)); F.Schreibe(d, x.ToString(), x, u.Top - 8 / m, 11 / m, Brushes.Red); } for (double y = Math.Ceiling(u.Top / st) * st; y <= u.Bottom; y += st) { d.DrawLine(new Pen(F.B("#90FF2D6D"), .7 / m), new Point(u.Left, y), new Point(u.Right, y)); F.Schreibe(d, y.ToString(), u.Left + 4 / m, y, 11 / m, Brushes.Blue); } }
#endif
}
partial class Ding { public static void Dazu(Ding d) { var a = Alle; nach[d.Id] = d; a.Add(d); } }
}
