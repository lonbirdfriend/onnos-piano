// Aufnahmen im Song: Ausschnitt, früher und später, höher ohne schneller, dehnen. Das Original bleibt immer, wie es ist; alles steht als Zahl beim Baustein (Fein: von, bis, pause, ruck, ton).
//
// Zwei Wege. Ein Klang am Stück, an dem nur geschnitten oder geschoben ist, braucht keine neue Datei: Der Klangmotor fängt mittendrin an (Leicht). Alles andere bekommt nebenher eine eigene Fassung (Roh),
// und die läuft danach wie jeder andere Loop durch LoopKlaenge. Gedehnt heißt: ein Loop mit anderer Länge. Er geht damit auch beim Tempo mit
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
static class Wellenklang {
    public const string Marke = "g-"; /* Kennung von Mustern, an denen gedehnt oder geschnitten wurde: Andere Bausteine mit demselben Klang gehen sie nichts an */ public const double RuckWeit = .2, Kleinster = .5, Groesster = 2, Kuerzest = .05; static int nr;
    public static bool Geht(Baustein b) { return b != null && Fein.Aufnahme(b.M) && b.M.Mit.Quelle != null && b.M.Mit.Sek > 0; }
    public static void Schlicht(Fein f) { f.Von = f.Bis = f.Pause = f.Ruck = f.Ton = f.Ab = 0; }
    // Was von der Aufnahme zu hören ist, in Sekunden
    public static void Ausschnitt(Muster m, Fein f, out double von, out double bis) { double sek = m.Mit.Sek; von = f == null ? 0 : Math.Min(f.Von, sek - Kuerzest); bis = f == null || f.Bis <= 0 ? sek : Math.Min(sek, f.Bis); if (bis < von + Kuerzest) bis = Math.Min(sek, von + Kuerzest); }
    static double Spanne(Muster m, Fein f) { double v, b; Ausschnitt(m, f, out v, out b); return b - v + (f == null ? 0 : f.Pause); }

    // ---------- Eigene Fassungen ----------
    class Fassung { public Instrument Aus, Mit; public double Von, Bis, Pause, Ton; public int Zuletzt; public bool Fertig; public bool Gleich(Fassung f) { return Aus == f.Aus && Von == f.Von && Bis == f.Bis && Pause == f.Pause && Ton == f.Ton; } }
    static readonly List<Fassung> alle = new List<Fassung>(); static readonly object bau = new object(); static Task arbeit; static int zaehler; public static Task Arbeit { get { lock (alle) return arbeit; } }
    static bool Schwer(Baustein b) { var f = b.Fein; return f != null && f.Welle && Geht(b) && (b.M.Art == "loop" || f.Ton != 0) && Spanne(b.M, f) <= Klangdatei.Hoechstens + 1; }
    public static bool Leicht(Baustein b) { return b.Fein != null && b.Fein.Welle && b.M.Art == "klang" && Geht(b) && !Schwer(b); }
    static Fassung Frage(Baustein b) { double v, e; Ausschnitt(b.M, b.Fein, out v, out e); return new Fassung { Aus = b.M.Mit, Von = v + b.Fein.Ruck, Bis = e + b.Fein.Ruck, Pause = b.Fein.Pause, Ton = b.Fein.Ton }; }
    public static bool Offen(Baustein b) { if (!Schwer(b)) return false; var f = Frage(b); lock (alle) return !alle.Exists(x => x.Fertig && x.Gleich(f)); }
    // null = der Klang selbst tut es, oder die Fassung ist noch nicht gerechnet
    public static Instrument Roh(Baustein b) { if (!Schwer(b)) return null; var f = Frage(b); lock (alle) { var da = alle.Find(x => x.Fertig && x.Gleich(f)); if (da != null) return da.Mit; } return LoopKlaenge.Warten ? Baue(f) : null; }
    public static Muster Fuer(Baustein b) { var w = Roh(b); return w == null ? b.M : new Muster { Id = b.M.Id, Art = b.M.Art, Lang = b.M.Lang, Mit = w }; }
    // Was der Song jetzt braucht. Was niemand mehr braucht, geht nach einer Weile, damit beim Schieben nicht der Speicher vollläuft
    public static bool Bestelle(IEnumerable<Baustein> l) {
        var soll = l.Where(Schwer).Select(Frage).ToList(); lock (alle) { alle.RemoveAll(x => !x.Fertig && !soll.Exists(x.Gleich)); foreach (var f in soll) { var da = alle.Find(f.Gleich); if (da == null) alle.Add(da = f); da.Zuletzt = ++zaehler; }
            foreach (var x in alle.Where(x => x.Fertig && !soll.Exists(x.Gleich)).OrderByDescending(x => x.Zuletzt).Skip(4).ToList()) { alle.Remove(x); if (x.Mit != x.Aus) try { File.Delete(x.Mit.Quelle); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            if (arbeit == null && alle.Exists(x => !x.Fertig)) arbeit = Task.Factory.StartNew(Arbeite, TaskCreationOptions.LongRunning); return alle.TrueForAll(x => x.Fertig); } }
    static void Arbeite() { while (true) { Fassung f; lock (alle) { f = alle.Find(x => !x.Fertig); if (f == null) { arbeit = null; return; } } Baue(f); } }
    static Instrument Baue(Fassung f) {
        lock (bau) { lock (alle) { var da = alle.Find(x => x.Fertig && x.Gleich(f)); if (da != null) return da.Mit; } Instrument m; try { m = Rechne(f); } catch (Exception) { m = f.Aus; } lock (alle) { f.Mit = m; f.Fertig = true; f.Zuletzt = ++zaehler; if (!alle.Contains(f)) alle.Add(f); } } LoopKlaenge.Stand++; return f.Mit; }
    static Instrument Rechne(Fassung f) {
        var k = AufnahmeDatei.Stueck(f.Aus.Quelle, f.Von, f.Bis, f.Pause); if (f.Ton != 0) k = Toene(k, f.Ton); var z = Path.Combine(EigeneKlaenge.Werk, "w" + Interlocked.Increment(ref nr) + ".wav"); k.Schreibe(z); var a = f.Aus;
        return new Instrument { Gruppe = a.Gruppe, Name = a.Name, Symbol = a.Symbol, Kennung = a.Kennung, Pegel = a.Pegel, Quelle = z, Sek = k.Sekunden, Lader = () => Klangdatei.Bauen(z) }; }
    static Klangdatei Toene(Klangdatei k, double um) { Func<float[], float[]> r = x => Klangkunst.TonOhneTempo(new Wav { D = x, Rate = k.Rate }, um).D; if (k.R == null) return new Klangdatei { Rate = k.Rate, L = r(k.L) }; int n = k.L.Length; float[] m = new float[n], s = new float[n]; for (int i = 0; i < n; i++) { m[i] = (k.L[i] + k.R[i]) / 2; s[i] = (k.L[i] - k.R[i]) / 2; } m = r(m); s = r(s); var e = new Klangdatei { Rate = k.Rate, L = new float[n], R = new float[n] }; for (int i = 0; i < n; i++) { e.L[i] = m[i] + s[i]; e.R[i] = m[i] - s[i]; } return e; }

    // ---------- Der leichte Weg: der Klangmotor setzt mitten in der Aufnahme ein ----------
    // Sekunde in der Klangdatei, an der es losgeht. Unter null: erst so viel später
    static double Einstieg(Baustein b, double bpm, double zug, out double ende) { double v, e, sek = b.M.Mit.Sek; Ausschnitt(b.M, b.Fein, out v, out e); ende = b.Fein.Rueck ? sek - v : e; return (b.Fein.Rueck ? sek - e : v) + b.Fein.Ab % b.M.Lang * 60 / bpm * zug + b.Fein.Ruck; }
    public static int Proben(Baustein b, Instrument i, double bpm, double rate, double zug) { double ende; return (int)(Math.Max(0, Einstieg(b, bpm, zug, out ende)) * rate); }
    public static List<SEr> Ruecke(Baustein b, List<SEr> l, double bpm) { var r = new List<SEr>(); foreach (var y in l) { var x = y; if (x.Zug <= 0) { r.Add(x); continue; } double ende, o = Einstieg(b, bpm, x.Zug, out ende), spaet = Math.Max(0, -o) / x.Zug * bpm / 60; x.T += spaet; x.D = Math.Min(x.D - spaet, (ende - Math.Max(0, o)) / x.Zug * bpm / 60); if (x.D > .03) r.Add(x); } return r; }

    // ---------- Schneiden und dehnen: neue Muster, das alte bleibt für alle anderen, wie es war ----------
    static Muster Neu(Muster m, string art, double lang) { return new Muster { Id = Marke + Muster.NeueId(), Name = m.Name, Art = art, Sorte = m.Sorte ?? "klang", Mit = m.Mit, Lang = lang, Noten = m.Noten.Select(n => new LNote { T = 0, D = lang, M = n.M, V = n.V }).Take(1).ToList() }; }
    // Wie lang ein Baustein gedehnt werden darf: vom halben bis zum doppelten Tempo der Aufnahme, darüber klingt es nach Roboter
    public static void Grenzen(Baustein b, double bpm, out double min, out double max) { double jetzt = b.M.Art == "loop" ? b.M.Lang * 60 / bpm / Math.Max(Kuerzest, Spanne(b.M, b.Fein)) : 1; min = Math.Min(b.Lang, b.Lang * Kleinster / jetzt); max = Math.Max(b.Lang, b.Lang * Groesster / jetzt); }
    public static double Raste(double roh, bool fein) { if (fein) return Math.Max(.5, Math.Round(roh * 4) / 4); double takt = Math.Round(roh / 4) * 4; return takt >= 4 && Math.Abs(roh - takt) < .7 ? takt : Math.Max(1, Math.Round(roh)); }
    public static string Laenge(double schlaege) { return Math.Abs(schlaege % 4) < 1e-6 ? Spr.N((int)Math.Round(schlaege / 4), "{0} Takt", "{0} Takte") : Math.Abs(schlaege - 1) < 1e-6 ? Spr.T("1 Schlag") : Spr.F("{0} Schläge", Zahl(schlaege)); }
    public static string Zahl(double x) { var t = x.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); return Spr.En ? t : t.Replace('.', ','); }
    // Der Server kennt diese Angaben nicht und lehnt den Song sonst ab. Mitgelieferte Loops klingen dort dann ganz und in ihrer Höhe
    public static string FuersNetz(string song) { return string.Join("\n", song.Split('\n').Select(z => !z.StartsWith("fein|") ? z : System.Text.RegularExpressions.Regex.Replace(z, "\\|(von|bis|pause|ruck|ton)=[^|\r]*", "")).Where(z => z.TrimEnd('\r') != "fein").ToArray()); }
    // Liefert den Grund, wenn es nicht geht. lang: Länge vom Baustein, neu: so lang soll er werden
    public static string Dehne(Muster m, Fein f, double lang, double neu, double bpm, out Muster mNeu, out Fein fNeu) {
        double q = neu / lang; mNeu = m; fNeu = f; if (m.Art == "loop") { mNeu = Neu(m, "loop", m.Lang * q); if (f != null && f.Ab > 0) fNeu = Fein.Neu(f, x => x.Ab *= q); return null; }
        double von, bis, ab = f == null ? 0 : f.Ab % m.Lang * 60 / bpm; Ausschnitt(m, f, out von, out bis); if (ab > 0) { if (f.Rueck) bis -= ab; else von += ab; } double runde = lang < m.Lang || ab > 0 ? lang : m.Lang, sek = runde * 60 / bpm; if (sek > Klangdatei.Hoechstens + 1) return Spr.T("Dehnen geht bis zu einer Minute. Teil die Aufnahme, dann geht es Stück für Stück."); if (bis - von < Kuerzest) return Spr.T("Hier ist nichts zum Dehnen.");
        double da = Math.Min(bis - von, sek); if (f != null && f.Rueck) von = bis - da; else bis = von + da; mNeu = Neu(m, "loop", runde * q); fNeu = Fein.Neu(f, x => { x.Von = Math.Round(von, 3); x.Bis = Math.Round(bis, 3); x.Pause = Math.Round(Math.Max(0, sek - da), 3); x.Ab = 0; }); return null; }
    public static string Dehne(Studio s, Baustein b, double neu) { double min, max; Grenzen(b, s.Bpm, out min, out max); neu = Math.Max(min, Math.Min(max, Math.Min(neu, s.Hoechstens(b)))); Muster m; Fein f; var g = Dehne(b.M, b.Fein, b.Lang, neu, s.Bpm, out m, out f); if (g != null) return g; double alt = b.Lang; b.M = m; b.Fein = f == null ? null : Fein.Neu(f, x => x.Effekte = Effekt.Gezogen(x.Effekte, alt, neu)); b.Lang = neu; return null; }
    // Neuer Anfang und neues Ende in Sekunden der Aufnahme. Das Tempo bleibt, auch wenn schon gedehnt ist, und bis zum nächsten Schlag ist danach Ruhe
    public static void Schneide(Studio s, Baustein b, double von, double bis) {
        var m = b.M; double sek = m.Mit.Sek, je = m.Art == "loop" ? m.Lang / Math.Max(Kuerzest, Spanne(m, b.Fein)) : s.Bpm / 60; von = Math.Max(0, Math.Min(sek - Kuerzest, von)); bis = Math.Max(von + Kuerzest, Math.Min(sek, bis)); double lang = Math.Max(1, Math.Ceiling((bis - von) * je - .03)); bool eins = Math.Abs(b.Lang - m.Lang) < 1e-6 || b.Fein != null && b.Fein.Ab > 0; b.M = Neu(m, m.Art, lang); if (eins || b.Lang > lang && m.Art == "klang") b.Lang = Math.Min(s.Hoechstens(b), lang);
        b.Fein = Fein.Neu(b.Fein, f => { f.Ab = 0; f.Von = Math.Round(von, 3); f.Bis = bis > sek - .002 ? 0 : Math.Round(bis, 3); f.Pause = m.Art == "loop" ? Math.Round(Math.Max(0, lang / je - (bis - von)), 3) : 0; }); }
    public static void Ruecke(Baustein b, double sek) { b.Fein = Fein.Neu(b.Fein, f => f.Ruck = Math.Round(Math.Max(-RuckWeit, Math.Min(RuckWeit, sek)), 3)); }
    public static string Hoeher(Baustein b, double ton) { if (Spanne(b.M, b.Fein) > Klangdatei.Hoechstens + 1) return Spr.T("Höher und tiefer geht bis zu einer Minute. Teil die Aufnahme, dann geht es Stück für Stück."); b.Fein = Fein.Neu(b.Fein, f => f.Ton = Math.Max(-12, Math.Min(12, ton))); return null; }

    // ---------- Bilder ----------
    public const int Spalten = 1200; static readonly Dictionary<string, float[]> bilder = new Dictionary<string, float[]>(); static readonly HashSet<string> dran = new HashSet<string>(); static string Merk(string q) { return q + "|" + File.GetLastWriteTime(q).Ticks; }
    // Die Spitzen der ganzen Aufnahme, null = wird noch gelesen. Danach zählt Klangbild.Stand weiter
    public static float[] Fein_(string quelle) { string m; try { m = Merk(quelle); } catch (IOException) { return null; } lock (bilder) { float[] b; if (bilder.TryGetValue(m, out b)) return b; if (!dran.Add(m)) return null; } Task.Factory.StartNew(() => { float[] b; try { b = AufnahmeDatei.Bild(quelle, Spalten); } catch (Exception) { b = new float[Spalten]; } lock (bilder) { if (bilder.Count > 60) bilder.Clear(); bilder[m] = b; dran.Remove(m); } Klangbild.Stand++; }); return null; }
    public static float[] Klein(string quelle) { if (Klangdatei.Eigenes(quelle) == null) return Klangdatei.Lies(quelle).Bild(64); var b = AufnahmeDatei.Bild(quelle, 64); float m = Math.Max(.01f, b.Max()); for (int i = 0; i < b.Length; i++) b[i] = b[i] / m * .95f; return b; }
    // Für den Zeitstrahl: dasselbe Muster, aber mit dem Bild vom Ausschnitt
    static readonly Dictionary<Fein, Muster> schau = new Dictionary<Fein, Muster>();
    public static Muster Schau(Baustein b) {
        if (b.Fein == null || !b.Fein.Welle || !Geht(b)) return b.M; Muster m; if (schau.TryGetValue(b.Fein, out m) && m.Id == b.M.Id && m.Lang == b.M.Lang) return m; var g = Fein_(b.M.Mit.Quelle); if (g == null) return b.M; double von, bis, ganz = Spanne(b.M, b.Fein), sek = b.M.Mit.Sek; Ausschnitt(b.M, b.Fein, out von, out bis); var k = new float[64]; float h = .01f; for (int i = 0; i < 64; i++) { double t = von + i * ganz / 64, e = von + (i + 1) * ganz / 64; if (t >= bis) continue; for (int j = (int)(t / sek * g.Length); j <= Math.Min(g.Length - 1, (int)(Math.Min(e, bis) / sek * g.Length)); j++) k[i] = Math.Max(k[i], g[j]); h = Math.Max(h, k[i]); } for (int i = 0; i < 64; i++) k[i] = k[i] / h * .95f;
        if (schau.Count > 200) schau.Clear(); return schau[b.Fein] = new Muster { Id = b.M.Id, Name = b.M.Name, Art = b.M.Art, Sorte = b.M.Sorte, Lang = b.M.Lang, Noten = b.M.Noten, Mit = new Instrument { Gruppe = b.M.Mit.Gruppe, Name = b.M.Mit.Name, Symbol = b.M.Mit.Symbol, Kennung = b.M.Mit.Kennung, Quelle = b.M.Mit.Quelle, Bild = k } }; }
}

// Der Griff „Dehnen“: oben am rechten Rand einer Aufnahme, unten bleibt Wiederholen und Kürzen. Beim Ziehen ändert sich das Bild sofort, gerechnet wird nach dem Loslassen
partial class Zeitstrahl {
    Muster dehnM; Fein dehnF; double dehnLang, dehnGriff; bool dehnt; public Action<string> DehnSagt; Baustein dehnUnter; const int DehnZug = 10;
    public Rect DehnOrt(Baustein b) { if (!Wellenklang.Geht(b)) return Rect.Empty; var r = Ort(b); bool finger = Daumen.Da; if (finger) return b == Gewaehlt ? new Rect(r.Right - 30, r.Y + r.Height * .25 - 22, 44, 44) : Rect.Empty; if (Zeile < 30 || r.Width < 24) return Rect.Empty; double w = b == Gewaehlt || b == unter ? 24 : 12; return new Rect(r.Right - Math.Min(w, r.Width * .4), r.Y, Math.Min(w, r.Width * .4) + 3, r.Height / 2); }
    Baustein DehnBei(Point p) { if (p.X < Kopf || Kurven || Strg) return null; if (Gewaehlt != null && s.Bausteine.Contains(Gewaehlt) && DehnOrt(Gewaehlt).Contains(p)) return Gewaehlt; var b = Bei(p); return b != null && DehnOrt(b).Contains(p) ? b : null; }
    bool DehnRunter(Point p, int klicks) { var b = Auswahl.Count > 1 || klicks > 1 ? null : DehnBei(p); if (b == null) return false; Waehle(b); ab = p; gezogen = b; dehnM = b.M; dehnF = b.Fein; dehnLang = b.Lang; dehnGriff = B(p.X) - b.Ende; dehnt = false; zug = DehnZug; CaptureMouse(); InvalidateVisual(); return true; }
    bool DehnRueber(Point p) {
        if (zug == 0) { var u = DehnBei(p); if (u != dehnUnter) { dehnUnter = u; if (u != null) unter = u; ToolTip = u == null ? null : Ui.Text("Dehnen: länger oder kürzer, die Tonhöhe bleibt", 13, F.Dunkel); InvalidateVisual(); } if (u != null) Cursor = Cursors.SizeWE; return u != null; } if (zug != DehnZug) return false; if (!dehnt && Math.Abs(p.X - ab.X) < 4) return true;
        var b = gezogen; DehnSetze(b, B(p.X) - dehnGriff - b.Start, Strg); return true; }
    void DehnSetze(Baustein b, double roh, bool genau) {
        double jetzt = b.Lang, min, max; var m = b.M; var f = b.Fein; b.M = dehnM; b.Fein = dehnF; b.Lang = dehnLang; Wellenklang.Grenzen(b, s.Bpm, out min, out max); max = Math.Min(max, s.Hoechstens(b)); double neu = Wellenklang.Raste(roh, genau); if (neu < min) neu = Math.Ceiling(min * 4 - 1e-6) / 4; if (neu > max) neu = Math.Floor(max * 4 + 1e-6) / 4;
        Muster mn; Fein fn; var grund = Wellenklang.Dehne(dehnM, dehnF, dehnLang, neu, s.Bpm, out mn, out fn); if (grund != null) { zug = 0; gezogen = null; ReleaseMouseCapture(); InvalidateVisual(); if (DehnSagt != null) DehnSagt(grund); return; }
        if (Math.Abs(neu - jetzt) < 1e-6 && dehnt) { b.M = m; b.Fein = f; b.Lang = jetzt; return; } if (!dehnt) { if (Math.Abs(neu - dehnLang) < 1e-6) return; dehnt = true; Vorher(); } if (Math.Abs(neu - dehnLang) < 1e-6) { InvalidateVisual(); return; } b.M = mn; b.Fein = fn; b.Lang = neu; InvalidateVisual(); }
    bool DehnHoch() { if (zug != DehnZug) return false; zug = 0; var b = gezogen; gezogen = null; ReleaseMouseCapture(); if (!dehnt) { InvalidateVisual(); return true; } dehnt = false; if (b.Fein != null) b.Fein = Fein.Neu(b.Fein, f => f.Effekte = Effekt.Gezogen(f.Effekte, dehnLang, b.Lang)); s.Neu(); Waehle(b); Nachher(); return true; }
    // Mittendrin abgebrochen, ein zweiter Finger zum Beispiel
    void DehnAb() { if (zug != DehnZug || gezogen == null) return; if (dehnt) { gezogen.M = dehnM; gezogen.Fein = dehnF; gezogen.Lang = dehnLang; } dehnt = false; }
    void DehnBild(DrawingContext d, Baustein b, Rect r, double deck) {
        bool zieht = zug == DehnZug && gezogen == b; if (!zieht && (b != Gewaehlt && b != unter && b != dehnUnter) || deck < 1) return; var o = DehnOrt(b); if (o.IsEmpty && !zieht) return; double q = Math.Min(Daumen.Da ? 26 : 18, r.Height * .5), mx = r.Right - q / 2 - 2, my = r.Y + 2 + q / 2; d.DrawRoundedRectangle(zieht || b == dehnUnter ? F.Text : F.Akzent, null, new Rect(mx - q / 2, my - q / 2, q, q), q * .3, q * .3); double w = q * .3; var g = new StreamGeometry(); using (var c = g.Open()) foreach (int v in new[] { -1, 1 }) { c.BeginFigure(new Point(mx + v * w * .45, my - w * .6), false, false); c.PolyLineTo(new[] { new Point(mx + v * w * 1.1, my), new Point(mx + v * w * .45, my + w * .6) }, true, true); } g.Freeze(); d.DrawGeometry(null, new Pen(F.Dunkel, Math.Max(1.6, q * .1)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, g);
        if (!zieht) return; var t = Wellenklang.Laenge(b.Lang); double br = StudioBild.Breite(Spr.Roh(t), 15) + 22, x = Math.Max(Kopf + 2, Math.Min(ActualWidth - br - 2, r.Right - br / 2)), y = r.Y > Lineal + Akkordzeile + 34 ? r.Y - 32 : r.Bottom + 4; d.DrawRoundedRectangle(F.Text, null, new Rect(x, y, br, 28), 9, 9); F.Schreibe(d, Spr.Roh(t), x + br / 2, y + 14, 15, F.Dunkel); }
}
}
