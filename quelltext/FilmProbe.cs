// Werkzeug nur für die Probefassung: Bilder, Filme und Hörproben für Webseite, Store und Werbung, gezeichnet und gerechnet vom Programm selbst. Aufruf siehe werkzeug/medien.sh
//   --film <ordner|bild.png> <akt[:s][+akt[:s]…]> <von> <bis> <bilder je s> <höhe px> [kleidungs-ids,…] [hut=Mütze] [weite=420] [blende=.2] [weg=1.15] [rein]   Onno freigestellt. Gleiche Zeiten = ein einzelnes Bild, „rein“ lässt Sterne und Federn weg
//   --filme <liste.txt> <ordner> <höhe px>   viele davon in einem Rutsch, je Zeile: Name|Akt|von|bis|Bilder je s|Stücke|Angaben
//   --strecke <ordner|-> <von> <bis> <bilder je s> <b>x<h> [tag|abend|nacht|winter] [an=ids] [weg=orte] [ab=halt+breiten] [gast=id@s] [oben=id@s] [saat=n]   Spaziergang bildfüllend, „-“ gibt rohe Bilder (bgra) an ffmpeg
//   --titel <ordner|-> <von> <bis> <bilder je s> <b>x<h> [tag|nacht] [winter] [ton=datei.wav]   das Titelbild
//   --hoerprobe <lied.mid|studio:paket> <instrument[+instrument für links]> <von> <bis> <ziel.wav>   Zeiten in Sekunden oder T9 für den Anfang von Takt 9
//   --medien <ordner> [seite,…]   Seiten des Programms in 1920 mal 1080, steht in MedienProbe.cs
#if PROBE
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
static partial class Film {
    static readonly string[] kann = { "--film", "--filme", "--strecke", "--titel", "--hoerprobe", "--medien", "--baukasten", "--klangbaukasten" };
    public static bool Meint(string[] a) { return a.Length > 1 && kann.Contains(a[0]); }
    public static int Los(string[] a) { Program.Test = true; /* der Spielstand auf dem Rechner bleibt unberührt */ Ding.Datum = Ding.Datum ?? new DateTime(2027, 6, 16); Ding.Stunde = 13; switch (a[0]) { case "--film": return Onno(a); case "--filme": return Viele(a); case "--strecke": return Strecke(a); case "--titel": return Titel(a); case "--hoerprobe": return Hoerprobe(a); case "--baukasten": return Baukasten(a); case "--klangbaukasten": return KlangProbe.Los(a); default: return Fenster.Medien(a); } }

    // ---------- Kleine Helfer ----------
    static double Z(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); } static string W(string[] a, string name, string sonst = null) { var x = a.FirstOrDefault(y => y.StartsWith(name + "=")); return x == null ? sonst : x.Substring(name.Length + 1); }
    static FieldInfo Such(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); if (f != null) return f; } throw new Exception("Das Feld " + n + " gibt es nicht mehr."); }
    // Die Figuren würfeln und haben Launen. Für wiederholbare Bilder werden ihre inneren Werte vorgegeben, ohne dass am Programm etwas zu ändern wäre
    public static void Setz(object o, string n, object w) { Such(o, n).SetValue(o, w); } public static T Lies<T>(object o, string n) { return (T)Such(o, n).GetValue(o); }
    public static void Sichere(BitmapSource b, string ziel) { var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var o = File.Create(ziel)) p.Save(o); }
    public static List<Stueck> Stuecke(string ids) { var l = new List<Stueck>(); foreach (var x in (ids ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { var s = Stueck.Aus(x.Contains(":") ? x : x + ":0"); if (s == null) throw new Exception("Das Stück " + x + " gibt es nicht."); l.Add(s); } return l; }
    static void ZiehAn(Vogel v, string ids, string hut) { v.Hut = hut; v.Tracht.Clear(); foreach (var s in Stuecke(ids)) v.Tracht[s.D.Platz] = s; Stueck b; if (v.Tracht.ContainsKey("hut")) v.Hut = ""; if (v.Tracht.TryGetValue("brille", out b) && b.D.Stirn) { v.Tracht.Remove("hut"); v.Hut = ""; } }

    // ---------- Onno freigestellt ----------
    // Alles, was schwingt, wird auf ganze Schwingungen je Durchlauf gebracht: So ist das letzte Bild der Nachbar des ersten
    static void Takte(List<Zug> l, double lang) { foreach (var z in l) { if (z.Art != 'g') continue; int i = z.Text == "wieg" ? 3 : z.Text == "dreh" || z.Text == "schweb" ? 2 : z.Text == "puls" ? 1 : z.Text == "blink" ? 0 : -1; if (z.Text == "bahn") { double f = lang / Math.Max(1, Math.Round(lang / z.W[0])) / z.W[0]; z.W[0] *= f; for (int k = 1; k < z.W.Length; k += 4) z.W[k] *= f; } if (i >= 0) { double s = Math.Max(.05, Math.Abs(z.W[i])); z.W[i] = Math.Sign(z.W[i]) * lang / Math.Max(1, Math.Round(lang / s)); } Takte(z.Kinder, lang); } }
    const double Mitte = 2.2439948 + 2 * 8.9759790; // hier wendet sein Kopf, dort darf die Zeit unbemerkt zurückspringen
    class Schauspiel {
        public readonly Vogel V = new Vogel(); public readonly List<KeyValuePair<string, double>> Akte = new List<KeyValuePair<string, double>>(); public double Lang, Atem, Blende, Von, Weg = 1.15; public bool Rein; int nr; bool fertig; public double Zeit; int runde0; double zeit0;
        public void Los() { nr = 0; Beginne(); } void Beginne() { fertig = false; int n = nr; V.Spiele(Akte[nr].Key == "hoer" ? "steh" : Akte[nr].Key == "flieg" ? "flug" : Akte[nr].Key, () => { if (n == nr) fertig = true; }); }
        public void Merke() { runde0 = Lies<int>(V, "runde"); zeit0 = V.Zeit; }
        // Jeder Durchlauf beginnt gleich, auch beim Blinzeln und Umherschauen
        public void Anfang(bool neu) { Zeit = 0; Setz(V, "wuerfel", new Random(11)); Setz(V, "blinzel", 1.35); Setz(V, "blick", 2.1); Setz(V, "letzterDampf", -9.0); V.Uhr = Mitte - Atem / 2; Los(); if (!neu) { V.Zeit = zeit0; Setz(V, "runde", runde0); } if (Blende > 0) V.Flusen.Clear(); }
        public void Weiter(double dt) { Zeit += dt; Setz(V, "bisLeer", 99.0); V.Uhr = Mitte - Atem / 2 + Atem * Zeit / Math.Max(Lang, .001) - dt; if (Akte[nr].Key == "hoer") { double takt = Lang / Math.Max(1, Math.Round(Lang / .6)); if (Math.Floor(Zeit / takt - 1e-6) > Math.Floor((Zeit - dt) / takt - 1e-6)) V.Ton(false); } /* so nickt er, wenn das Klavier klingt */ if (Akte[nr].Key == "flieg") { Lies<double[]>(V, "p")[(int)R.Y] = -400; Lies<double[]>(V, "v")[(int)R.Y] = 0; } V.Schritt(dt); if (Akte[nr].Key == "flieg") Lies<double[]>(V, "p")[(int)R.Y] = -400; if (Rein) V.Flusen.Clear(); if (nr + 1 < Akte.Count && (fertig || Akte[nr].Value > 0 && V.Zeit >= Akte[nr].Value)) { nr++; Beginne(); } }
        // Anflug und Abflug kommen sanft aus dem Nichts, sonst stünde er plötzlich in der Luft
        public double Da { get { if (Blende <= 0) return 1; double t = V.Zeit; return V.Akt == "einflug" ? Math.Max(0, Math.Min(1, (t - Von) / Blende)) : V.Akt == "abflug" ? Math.Max(0, Math.Min(1, (Weg - t) / Blende)) : 1; } }
        public void Male(DrawingContext d, double skala) { if (Da <= 0) return; if (Da < 1) d.PushOpacity(Da); Stueck f; if (V.Tracht.TryGetValue("freund", out f)) { d.PushTransform(new MatrixTransform(skala, 0, 0, skala, -150 * skala, 6 * skala)); d.DrawEllipse(F.Zart(Brushes.Black, .24), null, new Point(0, 0), 34, 4.5); foreach (var e in new[] { "hinten", "vorn", "ueber" }) f.Male(d, e, V.Uhr); d.Pop(); } V.Male(d, 0, 0, skala); if (Da < 1) d.Pop(); } }
    static int Viele(string[] a) {
        int schlimm = 0; foreach (var z in File.ReadAllLines(a[1])) { if (z.Trim() == "" || z[0] == '#') continue; var t = z.Split('|').Select(x => x.Trim()).ToArray(); if (t.Length != 7) throw new Exception("Diese Zeile braucht 7 Felder: " + z); bool bild = t[2] == t[3]; Directory.CreateDirectory(a[2]);
            GC.Collect(); GC.WaitForPendingFinalizers(); /* Leinwände liegen außerhalb der Müllabfuhr */ schlimm = Math.Max(schlimm, Onno(new[] { "--film", Path.Combine(a[2], t[0] + (bild ? ".png" : "")), t[1], t[2], t[3], t[4] == "" ? "30" : t[4], a[3], t[5] }.Concat(t[6].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).ToArray())); } return schlimm; }
    static int Onno(string[] a) {
        double von = Z(a[3]), bis = Z(a[4]), fps = Z(a[5]); int hoch = int.Parse(a[6]); bool einzeln = bis <= von; var s = new Schauspiel { Lang = einzeln ? 1 : bis - von, Blende = Z(W(a, "blende", "0")), Rein = a.Contains("rein"), Von = von, Weg = Z(W(a, "weg", "1.15")) }; foreach (var x in a[2].Split('+')) { var t = x.Split(':'); s.Akte.Add(new KeyValuePair<string, double>(t[0], t.Length > 1 ? Z(t[1]) : 0)); }
        ZiehAn(s.V, a.Skip(7).FirstOrDefault(x => !x.Contains("=") && x != "rein"), W(a, "hut", "Mütze").Replace('_', ' ')); s.V.Weite = Z(W(a, "weite", "420")); var fuss = s.Akte[0].Key; if (!einzeln && (fuss == "bummel" || fuss == "lauf")) s.V.Zug = 38.5 * Math.Max(1, Math.Round(s.Lang / (fuss == "lauf" ? 2 * Math.PI / 17 : 38.5 / 57.7))) / s.Lang; /* ganze Schritte je Durchlauf, beim Rennen im Takt des Rumpfs */ double zug = 2 * Math.PI / (s.Akte[0].Key == "schlaf" ? 1.4 : 2.3) /* im Schlaf atmet er langsamer */; s.Atem = einzeln ? 0 : Math.Max(1, Math.Round(s.Lang / zug)) * zug; if (!einzeln) foreach (var x in s.V.Tracht.Values) foreach (var e in x.D.Ebenen.Values) Takte(e, s.Atem);
        // Erst bis zum Anfang spielen, dann zwei Durchläufe zum Einschwingen, der dritte wird gezeichnet
        int n = einzeln ? 1 : Math.Max(1, (int)Math.Round(s.Lang * fps)); const int fein = 4; double dt = s.Lang / n / fein; var bilder = new List<DrawingGroup>(); double sprung = 0; double herunter = s.Akte[0].Key == "flieg" ? 400 : 0; Action<double> halt = sk => { var g = new DrawingGroup(); using (var d = g.Open()) { d.PushTransform(new TranslateTransform(0, herunter)); s.Male(d, sk); d.Pop(); } g.Freeze(); bilder.Add(g); };
        if (einzeln) { s.Lang = Math.Max(.01, von); s.Atem = von; s.Anfang(true); for (double t = 0; t < von - 1e-6; t += .01) s.Weiter(.01); halt(1); }
        else { s.Anfang(true); if (von > 0) { double l = s.Lang; for (double t = 0; t < von - 1e-6; t += .01) s.Weiter(.01); s.Lang = l; } s.Merke(); for (int r = 0; r < 3; r++) { s.Anfang(von <= 0 && r > 0 || von <= 0); var p0 = (double[])Lies<double[]>(s.V, "p").Clone(); for (int i = 0; i < n; i++) { if (r == 2) halt(1); for (int k = 0; k < fein; k++) s.Weiter(dt); } if (r == 2) { var p1 = Lies<double[]>(s.V, "p"); for (int i = 0; i < p1.Length; i++) if (!(s.Blende > 0 && i < 2)) sprung = Math.Max(sprung, Math.Abs(p1[i] - p0[i])); } } }
        // Der Rahmen ist so groß wie alles, was in irgendeinem Bild wirklich zu sehen ist
        Rect u = Rect.Empty; const double klein = .3; const int GB = 840, GH = 480; var klecks = new RenderTargetBitmap(GB, GH, 96, 96, PixelFormats.Pbgra32); foreach (var g in bilder) { var b = Punkte(klecks, g, klein, GB / 2, 444); if (!b.IsEmpty) u.Union(new Rect((b.X - GB / 2) / klein, (b.Y - 444) / klein, b.Width / klein, b.Height / klein)); }
        if (u.IsEmpty) throw new Exception("Auf den Bildern ist nichts zu sehen."); u.Inflate(4 + u.Height * .012, 4 + u.Height * .012); klecks = null; double fest = Z(W(a, "skala", "0")), m = fest > 0 ? fest : hoch / u.Height; if (fest > 0) hoch = (int)Math.Ceiling(u.Height * m / 2) * 2; int breit = (int)Math.Ceiling(u.Width * m / 2) * 2; double rand = (breit / m - u.Width) / 2; bool bild = a[1].EndsWith(".png"); if (!bild) Directory.CreateDirectory(a[1]);
        var wand = new RenderTargetBitmap(breit, hoch, 96, 96, PixelFormats.Pbgra32); for (int i = 0; i < bilder.Count; i++) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.PushTransform(new MatrixTransform(m, 0, 0, m, (rand - u.X) * m, -u.Y * m)); d.DrawDrawing(bilder[i]); d.Pop(); } wand.Clear(); wand.Render(v); Sichere(wand, bild ? a[1] : Path.Combine(a[1], i.ToString("0000") + ".png")); }
        var masse = Path.Combine(Path.GetDirectoryName(a[1].TrimEnd('/', '\\')) ?? ".", "masse.txt"); File.AppendAllText(masse, string.Join("|", new[] { Path.GetFileNameWithoutExtension(a[1].TrimEnd('/', '\\')), breit.ToString(), hoch.ToString(), Svg.N((rand - u.X) * m, 1), Svg.N(-u.Y * m, 1), Svg.N(m, 4), bilder.Count.ToString(), Svg.N(einzeln ? 0 : s.Lang, 4) }) + "\n"); if (bild) Svg.Sichere(Path.ChangeExtension(a[1], ".svg"), Svg.Flach(bilder[0]), new Rect(u.X - rand, u.Y, breit / m, hoch / m), "Onno");
        Console.WriteLine(Path.GetFileName(a[1].TrimEnd('/', '\\')) + ": " + bilder.Count + " Bilder " + breit + "x" + hoch + (einzeln ? "" : ", je " + (s.Lang / n * 1000).ToString("0.00", CultureInfo.InvariantCulture) + " ms, Sprung an der Naht " + sprung.ToString("0.000", CultureInfo.InvariantCulture))); return sprung < .6 ? 0 : 3; }
    static Rect Punkte(RenderTargetBitmap r, Drawing g, double m, double mx, double my) { int b = r.PixelWidth, h = r.PixelHeight; var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.PushTransform(new MatrixTransform(m, 0, 0, m, mx, my)); d.DrawDrawing(g); d.Pop(); } r.Clear(); r.Render(v); var p = new byte[b * h * 4]; r.CopyPixels(p, b * 4, 0); int x0 = b, x1 = -1, y0 = h, y1 = -1; for (int y = 0; y < h; y++) for (int x = 0; x < b; x++) if (p[(y * b + x) * 4 + 3] > 2) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } return x1 < 0 ? Rect.Empty : new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1); }

    // ---------- Der Spaziergang bildfüllend ----------
    class Kamera : IDisposable {
        readonly string ordner; readonly int b, h; readonly Stream aus; readonly RenderTargetBitmap r; readonly byte[] roh; int nr;
        public Kamera(string wohin, int breit, int hoch) { ordner = wohin; b = breit; h = hoch; r = new RenderTargetBitmap(b, h, 96, 96, PixelFormats.Pbgra32); if (wohin == "-") { aus = Console.OpenStandardOutput(); roh = new byte[b * h * 4]; } else Directory.CreateDirectory(wohin); }
        public void Nimm(FrameworkElement e) { e.Measure(new Size(b, h)); e.Arrange(new Rect(0, 0, b, h)); e.UpdateLayout(); r.Clear(); r.Render(e); if (aus != null) { r.CopyPixels(roh, b * 4, 0); aus.Write(roh, 0, roh.Length); } else { var k = new WriteableBitmap(r); k.Freeze(); Sichere(k, Path.Combine(ordner, (nr++).ToString("0000") + ".png")); } }
        public void Dispose() { if (aus != null) aus.Flush(); } }
    static void Wetter(string[] a) { bool abend = a.Contains("abend"), nacht = a.Contains("nacht"), winter = a.Contains("winter"); Ding.Datum = new DateTime(2027, winter ? 1 : 6, 16); Ding.Stunde = nacht ? 23.2 : abend ? Ding.Untergang - .4 : 13; }
    public static void Weg(OnnoBuehne o, string weg, Random w) { o.Orte = weg.Split(',').Select(x => { var d = Ding.Such(x) ?? OnnoBuehne.WegDing(x); if (d == null) throw new Exception("Den Ort " + x + " gibt es nicht."); return d; }).ToList(); var alle = OnnoBuehne.WegVerbindungen; var l = Lies<List<Ding>>(o, "verb"); l.Clear(); for (int i = 0; i <= o.Orte.Count; i++) l.Add(alle[(i + w.Next(alle.Count)) % alle.Count]); }
    static int Strecke(string[] a) {
        double von = Z(a[2]), bis = Z(a[3]), fps = Z(a[4]); var gr = a[5].Split('x'); int b = int.Parse(gr[0]), h = int.Parse(gr[1]); Wetter(a); var w = new Random(int.Parse(W(a, "saat", "3"))); var r = new Ruhebild(); r.Children.RemoveAt(1); /* das Schild mit der Uhrzeit */ var o = r.B; ZiehAn(o.V, W(a, "an"), W(a, "hut", "Mütze")); Setz(o.V, "wuerfel", new Random(5)); Setz(o, "wegwurf", w);
        o.OrteLaden(); var weg = W(a, "weg"); if (weg != null) Weg(o, weg, w);
        var ab = W(a, "ab", "0+0").Split('+'); o.Strecke = o.Pos(int.Parse(ab[0])) + (ab.Length > 1 ? Z(ab[1]) : 0); o.Gegruesst = () => o.V.Spiele("wink"); o.V.Spiele("bummel"); Setz(o, "unterwegs", true); Setz(o, "laufBis", 99.0); Setz(o, "bisGast", 999.0); Setz(o, "bisOben", 999.0); r.Measure(new Size(b, h)); r.Arrange(new Rect(0, 0, b, h)); r.UpdateLayout();
        var gaeste = new List<Tuple<double, string>>(); foreach (var x in a.Where(y => y.StartsWith("gast=") || y.StartsWith("oben="))) { var t = x.Substring(5).Split('@'); gaeste.Add(Tuple.Create(t.Length > 1 ? Z(t[1]) : 0, t[0])); }
        // Ein Vorlauf, damit er beim ersten Bild schon richtig läuft
        double zeit = -1.2, dt = 1 / fps / 2; int n = 0, soll = (int)Math.Round((bis - von) * fps); using (var k = new Kamera(a[1], b, h)) while (n < soll) { zeit += dt; Setz(o.V, "bisLeer", 99.0); foreach (var g in gaeste.Where(x => x.Item1 <= zeit).ToList()) { gaeste.Remove(g); o.Komm(OnnoBuehne.WegDing(g.Item2), OnnoBuehne.WegDing(g.Item2).Platz == "gast" ? -1 : 1); } r.Weiter(dt); if (zeit < 0) { o.Strecke = o.Pos(int.Parse(ab[0])) + (ab.Length > 1 ? Z(ab[1]) : 0); continue; } if (zeit >= von + n / fps - 1e-9) { n++; k.Nimm(r); } }
        Console.Error.WriteLine("Spaziergang: " + n + " Bilder, zuletzt " + o.OrtName); return 0; }

    // ---------- Das Titelbild, mit seiner eigenen kleinen Melodie ----------
    static int Titel(string[] a) {
        double von = Z(a[2]), bis = Z(a[3]), fps = Z(a[4]); var gr = a[5].Split('x'); int b = int.Parse(gr[0]), h = int.Parse(gr[1]); Wetter(a); var t = new Titelbild(a.Contains("nacht"), a.Contains("winter")); Setz(t.V, "wuerfel", new Random(5)); var toene = new List<double[]>(); double jetzt = 0; t.Klinge = (instr, ton, v, lang, spaeter) => toene.Add(new[] { jetzt + spaeter, instr, ton, v, lang }); double dt = 1 / fps / 2; int n = 0, soll = (int)Math.Round((bis - von) * fps); t.Measure(new Size(b, h)); t.Arrange(new Rect(0, 0, b, h));
        using (var k = new Kamera(a[1], b, h)) while (n < soll) { if (jetzt >= von + n / fps - 1e-9) { n++; k.Nimm(t); } t.Weiter(dt); jetzt += dt; }
        var ziel = W(a, "ton"); if (ziel != null) using (var k = new Klang(false)) { var kanal = new Dictionary<int, int>(); foreach (int i in toene.Select(x => (int)x[1]).Distinct()) { int c = 32 + kanal.Count; kanal[i] = c; k.Band(c, i); } Aufnahme(k, toene.SelectMany(x => new[] { Tuple.Create(x[0] - von, kanal[(int)x[1]], (int)x[2], (int)x[3]), Tuple.Create(x[0] + x[4] - von, kanal[(int)x[1]], (int)x[2], 0) }), bis - von, ziel, .02, .6); }
        Console.Error.WriteLine("Titelbild: " + n + " Bilder"); return 0; }

    // ---------- Hörproben ----------
    // Ereignisse: Zeit, Kanal, Ton, Anschlag (0 = loslassen)
    static void Aufnahme(Klang k, IEnumerable<Tuple<double, int, int, int>> ereignisse, double lang, string ziel, double ein, double aus) {
        const int rate = 48000, happen = 480; var l = ereignisse.OrderBy(x => x.Item1).ThenBy(x => x.Item4 > 0).ToList(); int n = (int)(lang * rate / happen), nr = 0; var stuecke = new List<float[]>(); double spitze = 0; k.Laut(.7); float[] li = new float[happen], re = new float[happen];
        for (int i = 0; i < n; i++) { while (nr < l.Count && l[nr].Item1 <= i * happen / (double)rate) { var e = l[nr++]; if (e.Item4 > 0) k.An(e.Item2, e.Item3, e.Item4); else k.Aus(e.Item2, e.Item3); } Fs.fluid_synth_write_float(k.Synth, happen, li, 0, 1, re, 0, 1); var s = new float[2 * happen]; for (int j = 0; j < happen; j++) { s[2 * j] = li[j]; s[2 * j + 1] = re[j]; spitze = Math.Max(spitze, Math.Max(Math.Abs(li[j]), Math.Abs(re[j]))); } stuecke.Add(s); }
        double g = spitze < 1e-6 ? 1 : .84 / spitze; using (var w = new BinaryWriter(File.Create(ziel))) { Wav.Kopf(w, rate, 2, stuecke.Count * happen); long pos = 0; foreach (var s in stuecke) for (int j = 0; j < s.Length; j += 2) { double t = pos++ / (double)rate, f = Math.Min(1, Math.Min(ein <= 0 ? 1 : t / ein, aus <= 0 ? 1 : (lang - t) / aus)); f = Math.Max(0, f) * g * 32767; w.Write((short)(s[j] * f)); w.Write((short)(s[j + 1] * f)); } } Fs.delete_fluid_synth(k.Synth); }
    static int Hoerprobe(string[] a) {
        var instrumente = Instrument.Lade("daten/instrumente.txt"); if (a[1].StartsWith("studio:")) return Mischung(a[1].Substring(7), instrumente, a[5]);
        var lied = Uebung.Lang(Lied.Lade(a[1])) ?? Lied.Lade(a[1]); Func<string, double> wo = x => x[0] == 'T' ? lied.Zeit(lied.Takte[Math.Min(lied.Takte.Count - 1, int.Parse(x.Substring(1)) - 1)].B) : Z(x); double von = wo(a[3]), bis = wo(a[4]); using (var k = new Klang(false)) {
            // Rechte und linke Hand auf eigenen Kanälen, Anschlag und Pedal wie beim Anhören im Programm
            var namen = a[2].Split('+'); for (int i = 0; i < 2; i++) { var ins = instrumente.First(x => x.Name == namen[Math.Min(i, namen.Length - 1)]); k.WaehleAuf(32 + i, ins, 1); k.Regler(32 + i, 91, 46); Console.WriteLine("  " + ins.Name + " aus " + ins.Datei); } foreach (var x in lied.Klaenge) if (x.Key != 9) k.Band(x.Key, x.Value);
            var e = new List<Tuple<double, int, int, int>>(); foreach (var n in lied.Noten.Where(x => x.T >= von - .01 && x.T < bis)) { if (n.Hand == 'x') continue; int v0 = lied.Zeichen == null ? 0 : lied.Zeichen.Laut(n.B), v = v0 > 0 ? n.Hand == 'r' ? v0 : v0 * 3 / 4 : Math.Max(30, Math.Min(112, n.V)); double p = lied.Zeichen == null ? 0 : lied.Zeichen.PedalBis(n.B), ende = p == 0 ? n.T + n.D * .97 : Math.Max(n.T + n.D * .97, lied.Zeit(p) - .02); int kanal = n.Hand == 'r' ? 32 : 33; e.Add(Tuple.Create(n.T - von, kanal, n.M, v)); e.Add(Tuple.Create(ende - von, kanal, n.M, 0)); }
            Aufnahme(k, e, bis - von + 1.6, a[5], 0, 1.6); }
        Console.WriteLine("Hörprobe: " + Path.GetFileName(a[5]) + ", " + (bis - von + 1.6).ToString("0.0", CultureInfo.InvariantCulture) + " s, Lied " + (int)lied.Ende + " s"); return 0; }
    static int Mischung(string was, List<Instrument> instrumente, string ziel) { return Fenster.StudioMischung(was, instrumente, ziel); }
}
partial class OnnoBuehne { public static List<Ding> WegVerbindungen { get { return Verbindungen; } } }
}
#endif
