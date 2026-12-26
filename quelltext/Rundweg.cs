// Der ewige Spaziergang: Orte und gekaufte Aussichten sind ein einziger Weg. Nebeneinander liegt nur, was zusammenpasst, und dazwischen
// liegt eine lange Strecke, auf der die eine Landschaft langsam zur anderen wird (Strecken.cs). Räume wie der Laternenraum behalten eine Schwelle
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class OnnoBuehne {
    // In einer Aussicht unter Wasser spaziert niemand vorbei, und im Leuchtturm fliegt kein Zeppelin durchs Zimmer
    static readonly string[] leutelos = { "b9-taucherglocke", "b9-laternenraum", "b9-buehne", "b9-dachterrasse", "c8-mond" }, himmellos = { "b9-taucherglocke", "b9-laternenraum", "b9-buehne", "c8-wald", "c8-baumhaus" };
    public static bool IstSicht(Ding d) { return d.Platz == "draussen"; }
    public int Runden; public Func<bool> Bleibt; public bool OhneEcken; public double SichtOben; /* so viel ist im Ruhebild oben abgeschnitten: Sonne, Wolken und Flieger rücken herunter */
    readonly Dictionary<Ding, int> sichtFarbe = new Dictionary<Ding, int>(); readonly List<Ding> verb = new List<Ding>(); string halt; int gehalten = -1; double sichtZeit;
    static List<Ding> verbindungen; static List<Ding> Verbindungen { get { return verbindungen ?? (verbindungen = Weg.Where(x => x.Id.StartsWith("vb-")).ToList()); } }
    static List<T> Gewuerfelt<T>(IEnumerable<T> l, Random w) { return l.OrderBy(x => w.Next()).ToList(); }
    // Weich: geht fließend in die Umgebung über. Hart: ein Raum mit Schwelle
    public static bool WeichDing(Ding d) { return d != null && IstSicht(d) && Strecken.Kennt(d); } static bool HartDing(Ding d) { return d != null && IstSicht(d) && !Strecken.Kennt(d); }
    Ding HaltDing(int i) { i = i % (Orte.Count + 1); return i == 0 ? null : Orte[i - 1]; } int Farbe_(Ding d) { int f; return d != null && sichtFarbe.TryGetValue(d, out f) ? f : 0; }
    // Liegt nach Halt i eine fließende Strecke?
    bool Streift(int i) { var a = HaltDing(i); var b = HaltDing(i + 1); return (WeichDing(a) || WeichDing(b)) && !HartDing(a) && !HartDing(b); }
    // Wo die Halte liegen, in Bildbreiten. Zwischen zwei Orten am Deich eine Breite Weg, auf einer Strecke zwei
    double[] pos; List<Ding> posVon; public double Pos(int i) { if (pos == null || posVon != Orte || pos.Length != Orte.Count + 2) { posVon = Orte; pos = new double[Orte.Count + 2]; for (int j = 0; j <= Orte.Count; j++) pos[j + 1] = pos[j] + (Streift(j) ? 1 + Strecken.Lang / 1000 : 2); } return pos[i]; }
    // Aus den Aussichten werden Ketten, in denen nur Nachbarn nebeneinanderliegen, und jede Kette fängt am Deich an und hört dort auf
    static List<List<Ding>> Ketten(List<Ding> alle, Random w) {
        List<List<Ding>> beste = null; int wenig = 99999; for (int versuch = 0; versuch < 60 && wenig > 0; versuch++) { var rest = Gewuerfelt(alle, w); var l = new List<List<Ding>>(); int falsch = 0;
            while (rest.Count > 0) { var k = new List<Ding> { rest.FirstOrDefault(x => !Strecken.Nachbarn(x, null)) ?? rest[0] }; rest.Remove(k[0]); int ziel = 1 + w.Next(4);
                for (int seite = 0; seite < 2; seite++) while (rest.Count > 0) { var ende = seite == 0 ? k[k.Count - 1] : k[0]; bool amDeich = Strecken.Nachbarn(ende, null); if (amDeich && k.Count >= ziel) break; var n = rest.Where(x => Strecken.Nachbarn(ende, x)).ToList(); if (n.Count == 0) break; var neu = n[w.Next(n.Count)]; rest.Remove(neu); if (seite == 0) k.Add(neu); else k.Insert(0, neu); }
                if (!Strecken.Nachbarn(k[0], null)) falsch++; if (!Strecken.Nachbarn(k[k.Count - 1], null)) falsch++; l.Add(k); }
            if (falsch < wenig) { wenig = falsch; beste = l; } } return beste ?? new List<List<Ding>>(); }
    // Eine neue Runde: Orte und Ketten neu gemischt, die Ketten gleichmäßig verteilt. Am Anfang und am Ende liegt immer ein Ort am Deich, dort wird umgebaut
    void Mische() {
        var letzter = Orte.Count > 0 ? Orte[Orte.Count - 1] : null; var orte = Gewuerfelt(Sorte("ort"), wegwurf); var sichten = Gewuerfelt((NurProbe ?? Laden.Besitz("draussen")).GroupBy(x => x.D), wegwurf); sichtFarbe.Clear(); foreach (var g in sichten) { var l = g.ToList(); sichtFarbe[g.Key] = l[wegwurf.Next(l.Count)].F_; }
        if (Hintergrund != null && sichtFarbe.ContainsKey(Hintergrund.D)) sichtFarbe[Hintergrund.D] = Hintergrund.F_; if (orte.Count > 1 && orte[0] == letzter) { orte.RemoveAt(0); orte.Add(letzter); }
        // Räume liegen nicht am Weg, außer einer ist eingestellt
        var ketten = Gewuerfelt(Ketten(sichten.Select(g => g.Key).Where(WeichDing).ToList(), wegwurf), wegwurf); if (Hintergrund != null && HartDing(Hintergrund.D)) ketten.Add(new List<Ding> { Hintergrund.D });
        Orte = orte.Select((x, i) => Tuple.Create(orte.Count < 2 ? i : i / (orte.Count - 1.0), new List<Ding> { x })).Concat(ketten.Select((x, i) => Tuple.Create((i + .55) / (ketten.Count + .1), x))).OrderBy(x => x.Item1).SelectMany(x => x.Item2).ToList(); pos = null;
        // Erste und letzte Verbindung sind am Deich gerade noch im Bild und bleiben deshalb stehen
        var a = verb.Count > 1 ? verb[0] : null; var b = verb.Count > 1 ? verb[verb.Count - 1] : null; verb.Clear(); if (Verbindungen.Count == 0) return; while (verb.Count < Orte.Count + 1) foreach (var v in Gewuerfelt(Verbindungen, wegwurf)) if (verb.Count < Orte.Count + 1 && (verb.Count == 0 || verb[verb.Count - 1] != v)) verb.Add(v); if (a != null) { verb[0] = a; verb[verb.Count - 1] = b; } }
    // Die eingestellte Aussicht ist der Startpunkt. Wird eine andere eingestellt, steht er sofort dort
    void HaltPruefen() {
        string st = Hintergrund == null ? "" : Hintergrund.Key; if (st == halt) return; bool erst = halt == null; halt = st; if (Hintergrund == null) { if (!erst) { Strecke = 0; Gast = null; if (Oben != null && !Oben.Lose) Oben = null; } gehalten = -1; return; }
        int i = Orte.IndexOf(Hintergrund.D); if (i < 0) { Orte.Add(Hintergrund.D); if (verb.Count > 0) verb.Add(verb[0]); i = Orte.Count - 1; } pos = null; sichtFarbe[Hintergrund.D] = Hintergrund.F_; Strecke = Pos(i + 1); Tempo = 0; gehalten = i; Gast = null; if (Oben != null && !Oben.Lose) Oben = null; if (V.Akt == "bummel") V.Spiele("steh"); unterwegs = false; laufBis = 8; }
    // Die nächste Strecke wird gemalt, während er steht oder noch ein Stück davor ist, damit es beim Gehen nicht hakt
    int bereit = -1, gewartet; void Vorbereiten() { double s = Kreis(Strecke, Rund); int i = 0; while (i < Orte.Count && Pos(i + 1) <= s + .02) i++; if (!Streift(i)) i = (i + 1) % (Orte.Count + 1); bool neu = i != bereit; if (!neu && ++gewartet % 40 != 0) return; bereit = i; double m = ActualWidth / 1000 * punkte; var a = HaltDing(i); var b = HaltDing(i + 1);
        /* Die nächste Landschaft und ihre Schwelle gleich mit, damit sie fertig sind, bevor sie ins Bild kommen */ foreach (var x in new[] { a, b }) if (x != null && IstSicht(x)) { if (WeichDing(x)) x.Breiter.Bestelle(Farbe_(x), m); else { x.Bestelle(Farbe_(x), m); var sw = Schwelle(x.Id); if (sw != null) sw.Bestelle(0, m); } }
        if (!Streift(i)) return; if (!WeichDing(a)) a = null; if (!WeichDing(b)) b = null; foreach (var g in Strecken.Hol(a, Farbe_(a), b, Farbe_(b))) Platten.Bestelle(g, m, streckenBild); }
    // An jeder Aussicht bleibt er stehen und schaut sie sich an
    void AnSichtHalten() { if (gehalten >= 0 && (gehalten >= Orte.Count || Math.Abs(Fern(gehalten + 1)) > .5)) gehalten = -1; for (int i = 0; i < Orte.Count; i++) if (i != gehalten && IstSicht(Orte[i]) && Math.Abs(Fern(i + 1)) < .02) { gehalten = i; V.Spiele("steh"); unterwegs = false; laufBis = 7 + wegwurf.NextDouble() * 5; return; } }
    // Linker Rand einer Aussicht in Bildeinheiten. Räume rasten um die Mitte herum ein, damit im Stehen kein Spalt bleibt
    double SichtX(int i) { double x = Fern(i + 1) * 1000; if (WeichDing(Orte[i])) return x; return Math.Abs(x) < 30 ? 0 : x - 30 * Math.Sign(x); }
    int SichtBei(double mx) { for (int i = 0; i < Orte.Count; i++) if (IstSicht(Orte[i])) { double x = SichtX(i); if (Math.Abs(x) >= 1000) continue; if (x > 0 ? mx > x : mx < x + 1000) return i; } return -1; }
    public bool Verdeckt(double mx) { HaltPruefen(); return SichtBei(mx) >= 0; } bool Ohne(string[] liste, double mx) { int i = SichtBei(mx); return i >= 0 && liste.Contains(Orte[i].Id); }
    public bool SichtGanz { get { for (int i = 0; i < Orte.Count; i++) if (IstSicht(Orte[i]) && Math.Abs(SichtX(i)) < 30) return true; return false; } }
    void VerbindungMalen(DrawingContext d, double w, string ebene, double tiefe) { double k = w / 1000; for (int i = 0; i < verb.Count && i <= Orte.Count; i++) { if (Streift(i)) continue; double r = Rund, x = (Kreis((Pos(i) + Pos(i + 1)) / 2 - Strecke + r / 2, r) - r / 2) * tiefe; if (Math.Abs(x) > .85 || !verb[i].Hat(ebene)) continue; d.PushTransform(new MatrixTransform(k, 0, 0, k, x * w, 0)); verb[i].Male(d, 0, ebene, uhr); d.Pop(); } }

    // ---------- Das Bild draußen ----------
    double punkte = 1, punkt0; // Bildpunkte je Einheit und wo die Bühne auf dem Schirm anfängt
    // Wird es Abend, Nacht oder Tag, blendet das Bild über: Das vorige Licht liegt als Foto obenauf und verblasst, einmal hinter ihm und einmal davor. Onno selbst bleibt, wie er ist.
    // Damit nichts doppelt zu sehen ist, wartet der Wechsel, bis Onno steht und kein Schiff vorbeifährt. So lange wird im alten Licht weitergemalt
    public static bool Blenden; /* nur für den Selbsttest, sonst immer */ const double Wechsel = 5; int lichtBild = -1, gemalt, knips; double lichtStunde, wechsel, wechselBei; System.Windows.Media.Imaging.BitmapSource altHinten, altVorn;
    void Draussen(DrawingContext d) {
        int licht = Ding.LichtJetzt; bool gleich = licht == lichtBild, frisch = Math.Abs(Environment.TickCount - gemalt) < 1500; gemalt = Environment.TickCount; if (altHinten != null && (uhr - wechsel > Wechsel || uhr < wechsel || Math.Abs(Strecke - wechselBei) > .001 || !frisch)) altHinten = altVorn = null;
        if ((Blenden || !Program.Test) && !gleich && lichtBild >= 0 && frisch && ActualWidth >= 10) { double st = Ding.Stunde; bool warte = Tempo > .001 || Oben != null && Oben.D.Platz == "meer"; Ding.Stunde = lichtStunde; try { if (warte) { Landschaft(d); return; } altHinten = Knips(1); altVorn = Knips(2); wechsel = uhr; wechselBei = Strecke; } finally { Ding.Stunde = st; knips = 0; } }
        lichtBild = licht; lichtStunde = Ding.Uhr; Landschaft(d); }
    System.Windows.Media.Imaging.BitmapSource Knips(int teil) { knips = teil; var v = new DrawingVisual(); using (var d = v.RenderOpen()) Landschaft(d); var r = new System.Windows.Media.Imaging.RenderTargetBitmap(Math.Max(1, (int)Math.Round(ActualWidth * punkte)), Math.Max(1, (int)Math.Round(ActualHeight * punkte)), 96 * punkte, 96 * punkte, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r; }
    /* Eine Sekunde deckt das alte Bild ganz, so lange werden darunter die neuen Platten fertig */ void Verblassen(DrawingContext d, System.Windows.Media.Imaging.BitmapSource alt) { if (alt == null) return; double t = Math.Max(0, Math.Min(1, (uhr - wechsel - 1) / (Wechsel - 1))); d.PushOpacity(1 - t * t * (3 - 2 * t)); d.DrawImage(alt, new Rect(0, 0, ActualWidth, ActualHeight)); d.Pop(); }
    void Landschaft(DrawingContext d) {
        HaltPruefen(); double w = ActualWidth, h = ActualHeight, k = w / 1000; if (w < 10) return; if (ebenen.Children.Count > 0) { ebenen.Children.Clear(); gebaut = -1; } var wurzel = PresentationSource.FromVisual(this); punkte = Foto.Dichte(this); if (punkte <= 0) { punkte = 1; punkt0 = 0; } else punkt0 = TransformToAncestor(wurzel.RootVisual).Transform(new Point(0, 0)).X * wurzel.CompositionTarget.TransformToDevice.M11; var grob = CacheMode as BitmapCache; if (grob != null) { punkte *= grob.RenderAtScale; punkt0 = 0; } /* das Ruhebild auf schwachen Rechnern */ d.PushClip(F.Kasten(new Rect(0, 0, w, h))); bool ohne = V.Akt == "einflug" || V.Akt == "abflug";
        var da = new List<int>(); zonen.Clear(); zonen.Add(new Point(0, 1000)); vorSicht = false; for (int i = 0; i < Orte.Count; i++) if (IstSicht(Orte[i])) { double x = SichtX(i); if (Math.Abs(x) >= 1600) continue; da.Add(i); if (Math.Abs(x) >= 1000) continue; Weg_(x, x + 1000); vorSicht = true; }
        strecken.Clear(); for (int i = 0; i <= Orte.Count; i++) if (Streift(i)) { double x = (Kreis(Pos(i) + 1 - Strecke + 2, Rund) - 2) * 1000; if (x >= 1000 || x <= -Strecken.Lang) continue; strecken.Add(Tuple.Create(i, x)); Weg_(x, x + Strecken.Lang); }
        // Am Deich steht der Himmel still, auf den Strecken ziehen Himmel und Boden mit. Wo beides zu sehen ist, liegt eines genau am Rand des anderen
        bool deich = zonen.Count > 0 || strecken.Any(s => IstDeich(s.Item1) || IstDeich(s.Item1 + 1)); if (knips == 2) { } else if (deich) { Deich(d, w, h); if (zonen.Count > 0) { bool ganz = zonen.Any(z => z.X <= 0 && z.Y >= 1000); if (!ganz) Zone(d, k); Hinten(d, w, h); if (!ganz) d.Pop(); } }
        else if (strecken.Count > 0) { for (int i = 0; i < 4; i++) StreckenMalen(d, k, i); Unterwegs(d, w, h); }
        if (knips != 2) foreach (int i in da) Sicht(d, i, k, false); if (knips == 0) { Verblassen(d, altHinten); Mitlaufen(d, w); } if (knips != 2) Schwellen(d, k, false); if (knips == 0) { Schilder(d, w, h);
        MitFreund(d, ohne); if (ohne) Male(d); } if (knips == 1) { d.Pop(); zonen.Clear(); strecken.Clear(); return; }
        if (deich) { VerbindungMalen(d, w, "ueber", 1); OrtMalen(d, w, h, "ueber", 1.25); }
        foreach (int i in da) Sicht(d, i, k, true); Schwellen(d, k, true); if (knips == 2) { d.Pop(); zonen.Clear(); strecken.Clear(); return; } Verblassen(d, altVorn);
        if (Gast != null && !(Verdeckt(Gast.X) && Ohne(leutelos, Gast.X))) GastSpruch(d, w); Vorn(d, w, h); BallonVorn(d, w); if (!OhneEcken) F.Ecken(d, this, Rahmen.IsEmpty ? new Rect(0, 0, w, h) : Rahmen, 20); d.Pop(); zonen.Clear(); strecken.Clear(); }
    // Welche Teile des Bildes gehören dem Deich, welche Strecken sind zu sehen
    readonly List<Point> zonen = new List<Point>(); readonly List<Tuple<int, double>> strecken = new List<Tuple<int, double>>(); bool vorSicht;
    bool IstDeich(int halt) { var x = HaltDing(halt); return x == null || !IstSicht(x); }
    void Weg_(double a, double b) { foreach (var z in zonen.ToList()) { if (b <= z.X || a >= z.Y) continue; zonen.Remove(z); /* Rundungsreste sind keine Lücke: Sonst wird für ein Bild lang der ganze Deich samt zweiter Sonne darübergemalt */ if (a > z.X + .5) zonen.Add(new Point(z.X, a)); if (b < z.Y - .5) zonen.Add(new Point(b, z.Y)); } }
    void Zone(DrawingContext d, double k) { if (zonen.Count == 1) { var z = zonen[0]; d.PushClip(F.Kasten(new Rect((z.X - 1) * k, 0, (z.Y - z.X + 2) * k, ActualHeight))); return; } var g = new GeometryGroup(); foreach (var z in zonen) g.Children.Add(F.Kasten(new Rect((z.X - 1) * k, 0, (z.Y - z.X + 2) * k, ActualHeight))); g.Freeze(); d.PushClip(g); }
    static readonly Rect streckenBild = new Rect(-20, -20, Strecken.Lang + 40, 840); void StreckenMalen(DrawingContext d, double k, int lage) { foreach (var s in strecken) { var a = HaltDing(s.Item1); var b = HaltDing(s.Item1 + 1); if (!WeichDing(a)) a = null; if (!WeichDing(b)) b = null; d.PushTransform(new MatrixTransform(k, 0, 0, k, Raste(s.Item2) * k, 0)); Platten.Male(d, Strecken.Hol(a, Farbe_(a), b, Farbe_(b))[lage], k * punkte, streckenBild); d.Pop(); } }
    // Sonne, Mond, Wolken und Sterne des Deichs ziehen langsam hinaus, bevor die nächste Landschaft ihre eigenen mitbringt
    double HimmelWeg { get { if (Orte.Count == 0) return 0; double s = Kreis(Strecke, Rund); int i = 0; while (i < Orte.Count && Pos(i + 1) <= s) i++; if (!Streift(i)) return 0; return IstDeich(i) ? -(s - Pos(i)) * .42 : IstDeich(i + 1) ? (Pos(i + 1) - s) * .42 : 0; } }
    // Wie sehr ist es an dieser Stelle noch Deich? x in Bildbreiten. Danach richtet sich, wie viel Gras dort steht
    double DeichDa(double x) { double p = Kreis(Strecke + x, Rund); int i = 0; while (i < Orte.Count && Pos(i + 1) <= p) i++; p -= Pos(i); if (p < 1) return IstDeich(i) ? 1 : 0; if (!Streift(i)) return IstDeich(i) || IstDeich(i + 1) ? 1 : 0; double t = (p - 1) * 1000 / Strecken.Lang; return Math.Max(0, 1 - 4 * (IstDeich(i) ? t : IstDeich(i + 1) ? 1 - t : 1)); }
    // Dasselbe für etwas, das mit eigenem Tempo zieht: Es gilt der Boden, auf dem es in der Bildmitte steht. So wächst und schrumpft nichts, während man hinschaut
    double DeichDa(double x, double zug) { return DeichDa(.5 + (x - .5) / zug); }
    // Kommt auf diesem Stück Weg eine der Aussichten? Von einer Drittelbreite hinter dem Bild bis dorthin, wo der rechte Rand in „dauer“ Sekunden Gehen ist
    bool FreieBahn(string[] liste, double dauer) { double bis = 1.4 + .075 * dauer; for (int i = 0; i < Orte.Count; i++) if (IstSicht(Orte[i]) && (liste == null || liste.Contains(Orte[i].Id))) { double x = Kreis(Pos(i + 1) - Strecke + 1.4, Rund) - 1.4; if (x < bis) return false; } return true; }
    // Eine Aussicht, die gerade hereinkommt oder hinausgeht. Was über ihren Rand ragt, steht schon auf der Strecke
    void Sicht(DrawingContext d, int nr, double k, bool vorn) {
        var s = Orte[nr]; int f; sichtFarbe.TryGetValue(s, out f); if (vorn && !s.Hat("ueber")) return; bool weich = WeichDing(s); double x = SichtX(nr), m = k * punkte; bool platten = Platten.An, steht = Math.Abs(x) < .001; x = steht ? 0 : Raste(x); if (weich && (platten || !steht)) s = s.Breiter; /* wer genau im Bild steht, braucht keine Kanten: Da schneidet schon der Bildrand */
        d.PushTransform(new MatrixTransform(k, 0, 0, k, x * k, 0)); bool rand = !steht && !(weich && platten); if (rand) d.PushClip(weich ? weitesBild : ganzesBild); if (weich) Ding.Kante(punkt0 + x * m, m);
        if (vorn) s.MalePlatten(d, f, "ueber", sichtZeit, m); else { s.MalePlatten(d, f, "hinten", sichtZeit, m); s.MalePlatten(d, f, "vorn", sichtZeit, m); } if (rand) d.Pop(); d.Pop(); }
    // Die Landschaft rückt um ganze Bildpunkte weiter. Dazwischen wären die Ränder der Platten halb durchsichtig, und es schiene durch, was darunter liegt
    double Raste(double x) { double m = punkte * ActualWidth / 1000; return !Platten.An || m < .05 ? x : (Math.Round(punkt0 + x * m) - punkt0) / m; }
    static readonly Geometry ganzesBild = F.Kasten(new Rect(0, 0, 1000, 800)), weitesBild = F.Kasten(new Rect(-600, -20, 2200, 840));
    // Wer gerade vorbeikommt, geht auch durch die Aussicht weiter
    void Mitlaufen(DrawingContext d, double w) {
        double k = w / 1000; if (Oben != null && !Oben.Lose && Oben.D.Platz == "himmel" && !(vorSicht && Ohne(himmellos, Oben.X))) Stelle_(d, w, Oben); if (vorSicht) BallonMalen(d, w);
        if (Gast != null && !(vorSicht && Ohne(leutelos, Gast.X))) { d.DrawEllipse(F.Zart(Brushes.Black, .2), null, new Point(Gast.X * k, 652 * k), 46 * k, 6 * k); Stelle_(d, w, Gast); } }
    // Schwellen aus daten/weg, Kennung sw-. Im Feld Name stehen die Aussichten, zu denen sie gehören. Gezeichnet für den linken Rand: Bei x 500 fängt die Aussicht an,
    // dort ist die Schwelle von oben bis unten dicht. Nach rechts ragt sie höchstens 30 hinüber, nach links so weit sie mag. Am rechten Rand steht sie gespiegelt
    static Dictionary<string, Ding> schwellen; static Ding ersteSchwelle; public static Ding Schwelle(string sicht) { if (schwellen == null) { schwellen = new Dictionary<string, Ding>(); foreach (var s in Weg.Where(x => x.Id.StartsWith("sw-"))) { if (ersteSchwelle == null) ersteSchwelle = s; foreach (var n in s.Name.Split(' ')) if (n != "") schwellen[n] = s; } } Ding d; return schwellen.TryGetValue(sicht, out d) ? d : ersteSchwelle; }
#if PROBE
    // Werkzeug: --naht bild.png a>b,b>deich [nacht] [winter] zeigt je Zeile den ganzen Weg von a nach b, vier Bilder nebeneinander, die aneinanderpassen. „alle“ nimmt alle erlaubten Paare
    public static int NahtBogen(string[] a) {
        if (a[1].EndsWith(".txt")) { System.IO.File.WriteAllText(a[1], SchwellenFehler(Ding.Alle.Where(HartDing)).Replace(", ", "\r\n")); return 0; }
        var alt = Ding.Datum; Ding.Datum = new DateTime(2027, a.Contains("winter") ? 1 : 7, 15); Ding.Stunde = a.Contains("nacht") ? 23 : a.Contains("abend") ? Ding.Untergang - .5 : 13; var l = a.Length < 3 || a[2] == "alle" ? Strecken.Paare.Select(x => x.Replace("|", ">")).ToList() : a[2].Split(',').ToList(); const double w = 675, h = 540, m = .8; var bild = new DrawingVisual();
        using (var d = bild.RenderOpen()) for (int z = 0; z < l.Count; z++) { var t = l[z].Split('>'); var von = Ding.Such(t[0]); var nach = Ding.Such(t[1]); var orte = new List<Ding>(); if (von != null) orte.Add(von); if (nach != null) orte.Add(nach); double start = 0; for (int s = 0; s < 4; s++) {
            var b = new OnnoBuehne { Szene = true, uhr = 3 + s * .7, sichtZeit = 3, FussX = w * .5, Boden = h * .9, Skala = 1.3 * .675, halt = "", Orte = orte, OhneEcken = true, Fort = s != 1 }; start = von == null ? 0 : b.Pos(1); b.Strecke = Kreis(start + s, b.Rund); b.Measure(new Size(w, h)); b.Arrange(new Rect(0, 0, w, h)); b.V.Spiele("bummel"); b.V.Schritt(.3 + s * .13);
            d.PushTransform(new MatrixTransform(m, 0, 0, m, s * w * m, z * (h * m + 26) + 20)); b.Draussen(d); d.Pop(); } F.Schreibe(d, l[z], 200, z * (h * m + 26) + 10, 14, Brushes.White); }
        var r = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(4 * w * m), (int)(l.Count * (h * m + 26)), 96, 96, PixelFormats.Pbgra32); var grund = new DrawingVisual(); using (var d = grund.RenderOpen()) d.DrawRectangle(F.Dunkel, null, new Rect(0, 0, r.Width, r.Height)); r.Render(grund); r.Render(bild); var e = new System.Windows.Media.Imaging.PngBitmapEncoder(); e.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(r)); using (var f = System.IO.File.Create(a[1])) e.Save(f); Ding.Datum = alt; Ding.Stunde = -1; return 0; }
    // Prüfung: Jede Aussicht hat ihre eigene Schwelle, die Kante ist zu jeder Zeit verdeckt, nach rechts ragt nichts weiter als 30 hinüber und nach links nichts über die Breite hinaus
    public static string SchwellenFehler(IEnumerable<Ding> sichten) {
        var f = new List<string>(); foreach (var x in sichten) { Schwelle(x.Id); if (schwellen == null || !schwellen.ContainsKey(x.Id)) f.Add(x.Id + " ohne eigene Schwelle"); }
        var alt = Ding.Datum; double stunde = Ding.Stunde; try { foreach (var s in schwellen.Values.Distinct().ToList()) for (int art = 0; art < 4; art++) { Ding.Datum = new DateTime(2027, art > 1 ? 1 : 7, 15); Ding.Stunde = art % 2 == 1 ? 23 : 13; var v = new DrawingVisual(); using (var d = v.RenderOpen()) { s.Male(d, 0, "hinten", 1); s.Male(d, 0, "vorn", 1); }
            var r = new System.Windows.Media.Imaging.RenderTargetBitmap(1000, 800, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new byte[1000 * 800 * 4]; r.CopyPixels(p, 4000, 0); var wo = ""; int loch = 0, rechts = 0, links = 0; for (int y = 0; y < 800; y++) for (int i = 0; i < 1000; i++) { int a = p[(y * 1000 + i) * 4 + 3]; if (i >= 485 && i < 515 && a < 200) { loch++; wo = " bei " + i + "/" + y + " Deckung " + a; } if (i > 531 && a > 8) rechts++; if (i < 500 - SchwelleBreit - 1 && a > 8) links++; }
            var wann = (art > 1 ? " Winter" : " Sommer") + (art % 2 == 1 ? "nacht" : "tag"); if (loch > 0) f.Add(s.Id + wann + " offen " + loch + wo); if (rechts > 0) f.Add(s.Id + wann + " rechts " + rechts); if (links > 0) f.Add(s.Id + wann + " links " + links); } } finally { Ding.Datum = alt; Ding.Stunde = stunde; }
        return string.Join(", ", f.ToArray()); }
#endif
    const double SchwelleBreit = 460;
    void Schwellen(DrawingContext d, double k, bool vorn) { for (int i = 0; i < Orte.Count; i++) { if (!HartDing(Orte[i])) continue; double x = Fern(i + 1) * 1000; if (Math.Abs(x) > 1000 + SchwelleBreit + 30) continue; var s = Schwelle(Orte[i].Id); if (s == null) continue; if (x > -30) SchwelleMalen(d, s, x - 30, 1, k, vorn); if (x < 30) SchwelleMalen(d, s, x + 1030, -1, k, vorn); } }
    void SchwelleMalen(DrawingContext d, Ding s, double x, int seite, double k, bool vorn) {
        if (seite > 0 ? x <= -30 || x - SchwelleBreit > 1000 : x >= 1030 || x + SchwelleBreit < 0) return; if (vorn && !s.Hat("ueber")) return; double m = k * punkte;
        d.PushTransform(new MatrixTransform(k * seite, 0, 0, k, Raste(x - 500 * seite) * k, 0)); if (vorn) s.MalePlatten(d, 0, "ueber", uhr, m); else { s.MalePlatten(d, 0, "hinten", uhr, m); s.MalePlatten(d, 0, "vorn", uhr, m); } d.Pop(); }
}
}
