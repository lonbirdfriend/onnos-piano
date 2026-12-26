// Selbsttest für Begegnungen am Weg: Sprechblasen der Gäste, Gras auf Brücken, Schilder
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
partial class Fenster {
    void ProbeBegegnung(Action<string, bool> ok) {
        double st = Ding.Stunde; var tag = Ding.Datum; try { int n; string s = OnnoBuehne.AusblendFehler(out n); ok("Unterwegs blendet jede Sprechblase ruhig aus, bevor der Gast weg ist, und ist vorher lange genug zu lesen, " + n + " Begegnungen " + s, s == "" && n > 60);
            s = OnnoBuehne.BlaseFehler(out n); ok("Keine Sprechblase verdeckt Onnos Kopf oder Hut oder ragt aus dem Bild, und der Zipfel zeigt auf den Gast, " + n + " Stellen " + s, s == "" && n > 9999);
            s = OnnoBuehne.PlankenFehler(out n); ok("Auf den Planken am Weg wachsen weder Gras noch Steine, " + n + " Bilder " + s, s == "" && n > 20);
            s = OnnoBuehne.WegweiserFehler(out n); ok("Kein Wegweiser steckt hinter einem Ortsschild, " + n + " Aufschriften " + s, s == "" && n > 1); } finally { Ding.Stunde = st; Ding.Datum = tag; } }
}
partial class OnnoBuehne {
    static readonly Typeface setzart = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal); static OnnoBuehne Begegnungsweg(int w) { var b = Probeweg(new string[0], "w3-dorfstrasse>w3-dorfstrasse", w, w * 4 / 5); b.bisGast = b.bisOben = 9999; b.laufBis = 9999; b.unterwegs = true; b.V.Spiele("bummel"); b.Strecke = 1; Saat = -1; return b; }
    static List<Ding> AlleGaeste { get { return Weg.Where(x => x.Platz == "gast").ToList(); } } static string Erste(List<string> l) { return l.Count == 0 ? "" : l.Count + " Mal: " + string.Join(", ", l.Distinct().Take(6).ToArray()); }
    double DeckVon(Vorbei g) { var a = g == null || g != Gast && g != Oben ? null : BlaseVon(g, ActualWidth); return a == null ? 0 : a.Deck; }
    // In Schritten von einer Zehntelsekunde: Nie fällt die Deckkraft auf einmal, und die Zeit reicht zum Lesen (17 Zeichen je Sekunde), ob Onno zum Gruß stehen bleibt oder weitergeht
    public static string AusblendFehler(out int n) {
        n = 0; var l = new List<string>(); foreach (var d in AlleGaeste) foreach (int r in d.Preis >= 140 ? new[] { -1, 1 } : new[] { -1 }) for (int art = 0; art < 4; art++) {
            var b = Begegnungsweg(1000); if (art == 0 || art == 3) b.Gegruesst = () => b.V.Spiele("wink"); if (art == 3) { b.SichtOben = 257; b.V.Tracht["hut"] = new Stueck { D = Ding.Such("a1-koch") }; } /* über dem hohen Hut ist kein Platz */ b.Komm(d, r); var g = b.Gast; g.Text = d.Sagt; double vor = 0, lesbar = 0; n++; for (int i = 0; i < 400 && b.Gast == g; i++) { b.Weiter(.1); if (art == 2 && g.Sagt >= 0 && g.Alt - g.Sagt > 1) b.Blase = true; /* Onno fällt ihm ins Wort */ double da = b.DeckVon(g); if (vor - da > .5) l.Add(d.Id + (r > 0 ? " überholt" : "") + " fällt von " + vor.ToString("0.0") + " auf " + da.ToString("0.0") + " bei x " + (int)g.X); if (da > .7) lesbar += .1; vor = da; }
            if (art != 2 && lesbar < d.Sagt.Length / 17.0) l.Add(d.Id + " nur " + lesbar.ToString("0.0") + " s"); }
        foreach (bool wort in new[] { false, true }) { var b = Begegnungsweg(1000); b.Komm(WegDing("h1-kiste"), -1); var g = b.Oben; g.Lose = true; g.Boden = 632; g.X = 260; g.Y = 512; g.Liegt = 1; g.Alt = 1; g.Sagt = 1; g.Text = gelandet.OrderByDescending(x => x.Length).First(); double vor = 0; n++; for (int i = 0; i < 200 && b.Oben == g; i++) { b.Weiter(.1); if (wort && i > 12) b.Blase = true; double da = b.DeckVon(g); if (vor - da > .5 || da > .05 && g.X < 0) l.Add("Kiste fällt von " + vor.ToString("0.0") + " auf " + da.ToString("0.0") + " bei x " + (int)g.X); vor = da; } }
        return Erste(l); }
    // Jeder Gast auf seinem Weg an Onno vorbei, in vier Breiten, mit ganzer Bühne und mit oben abgeschnittener, mit flachen und hohen Hüten. Dazu alle Hüte mit drei Gästen
    public static string BlaseFehler(out int n) {
        n = 0; var l = new List<string>(); var alle = AlleGaeste; var huete = Ding.Alle.Where(x => x.Platz == "hut").ToList(); foreach (int w in new[] { 600, 1000, 1366, 1920 }) { var b = Begegnungsweg(w); double k = w / 1000.0;
            foreach (double oben in new[] { 0.0, 257 }) for (int h = -4; h < huete.Count; h++) { b.SichtOben = oben; b.V.Tracht.Remove("hut"); b.V.Hut = h < 0 ? new[] { "", "Mütze", "Hexenhut", "Rote Mütze" }[-1 - h] : ""; if (h >= 0) b.V.Tracht["hut"] = new Stueck { D = huete[h] }; bool wenig = h >= 0 && huete[h].Id != "a1-koch"; var kr = b.V.KopfRaum; var ecke = new Rect(0, oben * k, Math.Min(w * .3, 340) - 1, 58); var kopf = new Rect((500 + kr.X * 1.3) * k, (720 + kr.Y * 1.3) * k, kr.Width * 1.3 * k, kr.Height * 1.3 * k);
                foreach (var d in wenig ? alle.Where(x => x.Id == "g3-enten" || x.Id == "g3-krabbe" || x.Id == "g5-wichtel") : alle) foreach (int r in d.Preis >= 140 && !wenig ? new[] { -1, 1 } : new[] { -1 }) foreach (var text in wenig ? new[] { d.Sagt } : new[] { d.Sagt, "Moin!" }) { b.Komm(d, r); var g = b.Gast; g.Text = text; g.Sagt = 0; g.Alt = 1; var wer = d.Id + " bei " + w + (oben > 0 ? " flach" : "") + " mit " + (h < 0 ? "Hut " + b.V.Hut : huete[h].Id);
                    for (int i = 0; i <= 46; i++) { g.X = r < 0 ? 920 - i * 20 : 80 + i * 20; var a = b.BlaseVon(g, w); if (a == null) continue; n++; double spitze = a.Zipfel + a.Schief * a.Mass, gx = g.X * k; var o = a.Ort; var zipfel = new Rect(new Point(Math.Min(a.Zipfel - 11 * a.Mass, spitze), o.Bottom), new Point(Math.Max(a.Zipfel + 11 * a.Mass, spitze), o.Bottom + 13 * a.Mass));
                        if (o.IntersectsWith(kopf) || zipfel.IntersectsWith(kopf)) l.Add(wer + " verdeckt den Kopf bei x " + (int)g.X); if (oben > 0 && w >= 1000 && o.IntersectsWith(ecke)) l.Add(wer + " liegt auf Ort und Uhrzeit bei x " + (int)g.X); if (o.Top < oben * k || o.Left < 0 || o.Right > w || o.Bottom > w * .8) l.Add(wer + " ragt hinaus bei x " + (int)g.X); if (a.Zeilen.Any(z => F.Zug(z, setzart, a.Schrift, F.Dunkel).Breite > o.Width - 12)) l.Add(wer + " Text zu breit");
                        if (Math.Abs(spitze - gx) > 24 * a.Mass && (oben == 0 || Math.Sign(gx - a.Zipfel) != Math.Sign(a.Schief) || gx < kopf.Left - 60 * k && gx > ecke.Right + 24 * a.Mass || gx > kopf.Right + 60 * k)) l.Add(wer + " zeigt daneben bei x " + (int)g.X); } } } }
        return Erste(l); }
    // Wo eine Verbindung den Boden ganz deckt, darf nichts vom Boden darauf liegen
    public static string PlankenFehler(out int n) {
        n = 0; const int w = 500, h = 400; var l = new List<string>(); Func<Action<DrawingContext>, byte[]> bild = male => { var v = new DrawingVisual(); using (var d = v.RenderOpen()) male(d); var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new byte[w * h * 4]; r.CopyPixels(p, w * 4, 0); return p; };
        foreach (var v in Verbindungen.Where(x => x.Hat("hinten"))) foreach (bool winter in new[] { false, true }) { var b = Begegnungsweg(w); Ding.Datum = new DateTime(2027, winter ? 1 : 7, 15); b.verb.Clear(); for (int i = 0; i < 3; i++) b.verb.Add(v); for (int s = -5; s <= 5; s++) { b.Strecke = 1 + s * .1; n++; var soll = bild(d => b.VerbindungMalen(d, w, "hinten", 1)); var ist = bild(d => b.Boden_(d, w, h, false, winter)); int falsch = 0; for (int i = 0; i < soll.Length; i += 4) if (soll[i + 3] == 255 && Math.Abs(soll[i] - ist[i]) + Math.Abs(soll[i + 1] - ist[i + 1]) + Math.Abs(soll[i + 2] - ist[i + 2]) > 24) falsch++; if (falsch > 0) l.Add(v.Id + " bei " + b.Strecke.ToString("0.0") + ": " + falsch + " Punkte"); } }
        return Erste(l); }
    // Jede Aufschrift in den Verbindungen gegen jeden Ortsnamen, auf dem ganzen Weg durchs Bild
    public static string WegweiserFehler(out int n) {
        n = 0; var l = new List<string>(); string id = ""; var namen = Weg.Where(x => x.Platz == "ort" && x.Id[0] == 'w').Concat(Ding.Alle.Where(HartDing)).Select(x => Tuple.Create(x.Name, HartDing(x))).Concat(new[] { Tuple.Create("Achtern Diek", false) }).ToList(); foreach (var z in Directory.GetFiles("daten/weg", "v*.txt").SelectMany(x => File.ReadAllLines(x))) { var t = z.Split('|'); if (t[0] == "ding") id = t[1]; if (t[0] != "t" || !id.StartsWith("vb-")) continue; n++;
            var ort = t[3].Split(' ').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray(); double gr = double.Parse(t[2], CultureInfo.InvariantCulture), halb = F.Zug(t[4], setzart, gr, F.Dunkel).Breite / 2; if (ort[1] + gr / 2 < 537 || ort[1] - gr / 2 > 593) continue;
            foreach (var name in namen) for (double u = -1; u <= 1; u += .01) { double s = 500 + (u + (name.Item2 ? -.06 : .08)) * 1000, b = SchildBreit(name.Item1) / 2 + 3, x = ort[0] + u * 850, von = Math.Max(0, Math.Max(s - b, x - halb)), bis = Math.Min(1000, Math.Min(s + b, x + halb)); if (bis > von) { l.Add("„" + t[4] + "“ hinter „" + name.Item1 + "“"); break; } } }
        return Erste(l); }
}
}
