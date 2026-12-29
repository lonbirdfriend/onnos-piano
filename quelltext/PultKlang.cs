// „Eigener Klang“ im DJ-Set: aufnehmen im Takt oder frei, schneiden, verwandeln, Musik daraus machen oder ein Instrument. Gemaltes steht in PultKlangBild.cs, die Umwandlung in Noten in PultWandel.cs
//
// Der Weg: Das Mikrofon läuft schon beim Einzählen mit und wirft nichts weg. Danach wird aus dem Band genau das Stück geschnitten, das zu den Takten gehört. Der Verzug von Lautsprecher und Mikrofon
// ist dabei schon abgezogen, der Rest richtet sich nach den Schlägen in der Aufnahme, und was dann noch fehlt, stellt der Schieber. Nichts davon verlässt das Gerät
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Klavier {
partial class Studio {
    // Der Takt läuft und klickt, auch wenn noch keine Kachel klingt. Danach geht er von allein wieder aus
    internal void Zaehle(bool an) { if (an) { Los(); P.Schlagklang(); } lock (schloss) { P.Klickt = P.Bleibt = an; if (an && !spielt) will = true; } }
}

// Sammelt alles vom Mikrofon und weiß, wann es war
class KlangMikro : IDisposable {
    public const int Rate = 44100, Hoechstens = 60; Mikrofon m; readonly object zu = new object(); readonly List<float[]> teile = new List<float[]>(); readonly List<float> laut = new List<float>(); int n; double anfang = double.MaxValue; readonly Func<double> uhr; public volatile float Pegel; public volatile bool Da, Weg;
    public KlangMikro(Func<double> uhr) { this.uhr = uhr; }
#if PROBE
    public static Func<KlangMikro, string> Ersatz; // im Selbsttest kommt hier eine gerechnete Aufnahme
#endif
    public string Los() {
#if PROBE
        if (Ersatz != null) return Ersatz(this);
#endif
        m = new Mikrofon { Zuhoerer = Nimm, Voll = () => Weg = true }; var f = m.Los(); if (f != null) { m.Dispose(); m = null; } return f; }
    // Jedes Stück kommt erst an, wenn es fertig ist. Das früheste Ankommen verrät, wann das Mikrofon wirklich angefangen hat
    public void Nimm(float[] s) { double j = uhr(); float h = 0; for (int i = 0; i < s.Length; i++) { if (float.IsNaN(s[i]) || float.IsInfinity(s[i])) s[i] = 0; h = Math.Max(h, Math.Abs(s[i])); } lock (zu) { if (n > Hoechstens * Rate) return; teile.Add(s); n += s.Length; laut.Add(h); anfang = Math.Min(anfang, j - n / (double)Rate); } Pegel = h; Da = true; }
    public double Sekunden { get { lock (zu) return n / (double)Rate; } } public double Bis { get { lock (zu) return n == 0 ? 0 : anfang + n / (double)Rate; } } public float Lautestes { get { lock (zu) return laut.Count == 0 ? 0 : laut.Max(); } }
    public Wav Alles() { lock (zu) return new Wav { Rate = Rate, D = teile.SelectMany(x => x).ToArray() }; }
    public Wav Stueck(double von, int zahl) { var a = Alles(); var d = new float[zahl]; int ab = (int)Math.Round((von - anfang) * Rate); for (int i = Math.Max(0, -ab); i < zahl && ab + i < a.D.Length; i++) d[i] = a.D[ab + i]; return new Wav { Rate = Rate, D = d }; }
    public void Dispose() { var x = m; m = null; if (x != null) x.Dispose(); }
}

// Eine Aufnahme und alles, was daraus geworden ist
class Fund {
    public const double Vor = .35, Nach = .35; // so viel vom Band bleibt vorn und hinten dran, damit sich noch schieben lässt
    public Wav Band; public int Takte; public double VonSchlag, Bpm, Ruck; // Takte: im Takt aufgenommen, 0 = frei. Ruck: so viele Sekunden waren die Schläge im Schnitt zu spät
    public double Von, Bis, Tempo; public int Runden; // frei: Ausschnitt in Sekunden, gefundenes Tempo (0 = keins), Runden: so viele Takte dreht er sich, 0 = klingt einmal
    public string Effekt = "", Name, InstrumentName; public Wandel W; public Wav Fertig, Roh; public float[] Bild; public bool Musik, Vorher, AlsMelodie, EinTon = true; public Instrument Satz, Spieler; public double GrundTon = -1; public int Stimm; public double Laenge { get { return Takte > 0 ? Takte * 4 : Runden * 4; } }
    public bool Kreis { get { return Takte > 0 || Runden > 0; } }

    // ---------- Schneiden ----------
    static int Pr(double sek) { return (int)Math.Round(sek * KlangMikro.Rate); }
    // Brummen und Rumpeln weg, zwischen den Tönen leiser, gleichmäßig laut. Die Länge bleibt aufs Sample genau. Mit Absicht einfacher als „Aufhübschen“: Das hier muss im Browser fertig sein, bevor jemand wartet
    public static Wav Putze(Wav w) {
        var d = (float[])w.D.Clone(); double a = Math.Exp(-2 * Math.PI * 65 / w.Rate); for (int lauf = 0; lauf < 2; lauf++) { double x1 = d.Length > 0 ? d[0] : 0, y = 0; for (int i = 0; i < d.Length; i++) { double x = d[i]; y = a * (y + x - x1); x1 = x; d[i] = (float)y; } }
        int f = w.Rate / 200, n = d.Length / f; if (n > 20) { var e = new double[n]; for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < f; j++) s += d[i * f + j] * d[i * f + j]; e[i] = Math.Sqrt(s / f); } var l = e.OrderBy(x => x).ToArray(); double grund = l[n / 10], max = l[n - 1 - n / 100]; if (max > grund * 8) { double tor = Math.Max(max * .004, Math.Min(max * .12, grund * 2.6)), g = 1; /* Manche Mikrofone liefern in den Pausen glatte Nullen: ohne Mindestwert würde hier durch null geteilt */ for (int i = 0; i < n; i++) { double hoch = i + 1 < n ? Math.Max(e[i], e[i + 1]) : e[i], z = hoch > tor ? 1 : Math.Max(.18, Math.Pow(hoch / tor, 1.6)); double neu = z > g ? z : g + (z - g) * .12; for (int j = 0; j < f; j++) d[i * f + j] *= (float)(g + (neu - g) * j / f); g = neu; } } }
        return Klangkunst.Pegel(new Wav { D = d, Rate = w.Rate }); }
    // Das Stück aus dem Band, das zu den Takten gehört. frueher: Sekunden, um die alles nach vorn rückt. Hinten wird in das übergeblendet, was vor der Eins kam, so läuft es ohne Knacks im Kreis
    // Wer einen Hauch vor der Eins loslegt, dessen Anfang gehört ans Ende vom Kreis: Dort klingt er in der nächsten Runde vollständig in die Eins hinein
    static int Frueh(Wav band, int a) { int s = Pr(.015), f = Pr(.005), n = Pr(.25) / f; double max = 0; for (int i = Math.Max(0, a); i < band.D.Length; i++) max = Math.Max(max, Math.Abs(band.D[i])); Func<int, double> laut = k => { double m = 0; for (int i = Math.Max(0, a - (k + 1) * f); i < a - k * f && i < band.D.Length; i++) m = Math.Max(m, Math.Abs(band.D[i])); return m; }; int j = 0; while (j < n && laut(j) < max * .2) j++; if (j >= n) return s; while (j < n && (laut(j) >= max * .06 || laut(j + 1) >= max * .06)) j++; return j >= n ? s : Math.Max(s, (j + 1) * f); }
    public static Wav ImTakt(Wav band, double ab, int zahl) { var d = new float[zahl]; int a = Pr(ab), s = Math.Min(zahl / 4, Frueh(band, a)), kurz = Pr(.005); Func<int, float> von = i => i >= 0 && i < band.D.Length ? band.D[i] : 0; for (int i = 0; i < zahl; i++) d[i] = von(a + i); for (int i = 0; i < s && i < zahl; i++) { float t = (i + 1f) / s, rein = s > Pr(.0151) ? Math.Min(1, (i + 1f) / kurz) : t; int k = zahl - s + i; d[k] = d[k] * (1 - t) + von(a - s + i) * rein; } return new Wav { D = d, Rate = band.Rate }; }
    // Ist wirklich etwas zu hören? Sonst darf es nicht als gelungen durchgehen
    public static bool Klingt(Wav w, float ab) { if (w == null || w.D.Length == 0) return false; float h = 0; foreach (var x in w.D) { if (float.IsNaN(x) || float.IsInfinity(x)) return false; h = Math.Max(h, Math.Abs(x)); } return h >= ab; }
    public static void Weich(float[] d, int rand) { for (int i = 0; i < rand && i < d.Length / 2; i++) { float g = i / (float)rand; d[i] *= g; d[d.Length - 1 - i] *= g; } }
    // Frei: Stille vorn und hinten weg. Die ersten und letzten Hundertstel zählen nicht, da klickt oft der Finger
    public static void Zuschnitt(Wav w, bool finger, out double von, out double bis) {
        int f = w.Rate / 100, n = w.D.Length / f; von = 0; bis = w.Sekunden; if (n < 12) return; var e = new double[n]; for (int i = 0; i < n; i++) { double s = 0, m = 0; for (int j = 0; j < f; j++) m += w.D[i * f + j]; m /= f; for (int j = 0; j < f; j++) s += (w.D[i * f + j] - m) * (w.D[i * f + j] - m); e[i] = Math.Sqrt(s / f); }
        int a = finger ? Math.Min(6, n / 6) : 0, b = finger ? n - Math.Min(8, n / 6) : n; var l = e.Skip(a).Take(b - a).OrderBy(x => x).ToArray(); double max = l[l.Length - 1], grund = l[l.Length / 10], tor = Math.Max(max * .06, Math.Min(max * .3, grund * 3)); int v = a, h = b - 1; while (v < h && e[v] < tor) v++; while (h > v && e[h] < tor * .7) h--; von = Math.Max(0, v - 2) * .01; bis = Math.Min(w.Sekunden, (h + 12) * .01); }
    public Wav Ausschnitt() { int a = Math.Max(0, Pr(Von)), b = Math.Min(Band.D.Length, Pr(Bis)); var d = new float[Math.Max(1, b - a)]; Array.Copy(Band.D, a, d, 0, d.Length); return new Wav { D = d, Rate = Band.Rate }; }
    // Wie viele Takte passen? Hat die Aufnahme ein Tempo, zählt das, sonst das vom Set
    public int Vorschlag(double bpm) { double sek = Bis - Von, b = Tempo > 0 ? Tempo : bpm; foreach (int t in new[] { 1, 2, 4, 8 }) if (t * 240 / b > sek - (Tempo > 0 ? 30 / b : .12)) return t; return 8; }
    // Ein freier Ausschnitt als Kreis: Mit Tempo wird er genau so lang, wie seine Takte sind, und läuft danach im Tempo vom Set. Ohne Tempo kommt hinten Stille dazu, oder er hört auf der Eins auf
    public Wav AlsKreis(double bpm) { var w = Ausschnitt(); double b = Tempo > 0 ? Tempo : bpm; int zahl = Pr(Runden * 240 / b); if (Tempo > 0 && w.D.Length > zahl * 1.06) { double je = w.D.Length / (double)zahl; if (je > 1.4) zahl = w.D.Length; } var d = new float[zahl]; int a = Pr(Von); for (int i = 0; i < zahl; i++) d[i] = i < w.D.Length ? w.D[i] : Tempo > 0 && a + i < Band.D.Length ? Band.D[a + i] : 0; if (w.D.Length < zahl && Tempo <= 0) { int s = Pr(.02); for (int i = 0; i < s && w.D.Length - 1 - i >= 0; i++) d[w.D.Length - 1 - i] *= i / (float)s; } return new Wav { D = d, Rate = w.Rate }; }
}

partial class Fenster {
    // Alles, was zum offenen Fenster gehört
    class Fang {
        public int Spur, Reihe, Takte = 2, Lauf; public bool Taste, Zu, Gemerkt, Rechnet, Gehalten, Tippt, Lief; public string Stufe = "auf", Lage = "ruhe", Sagt = ""; public KlangMikro Mikro; public Fund U, Neu; public double Von, Bpm, SeitDruck, SeitLos, Zuletzt; public readonly List<double> Null = new List<double>(); public Action<Muster, int, int> Vorher; public Border[] Felder; public bool SpieltEin, Vorgespielt; public int Lied = -1, Leer;
        public Grid Platz; public double Hoch, Breit; public DispatcherTimer Uhr; public KlangRing Ring; public TextBlock Gross, Text; public KlangBild Bild; public KlangTasten Tasten; public Button Hoer; public StackPanel Rechts; public Border Zeile; public Panel Chips; public KlangSchieber Schieber; }
    Fang fang; const int KlangVerzugWeit = 200;
    static double KlangFrueher { get { return Math.Max(-KlangVerzugWeit, Math.Min(KlangVerzugWeit, Stand.Hole("djklang:frueher"))) / 1000.0; } }
    // So lange braucht ein Ton vom Takt bis ins Ohr und von dort durchs Mikrofon zurück
    double KlangVerzug { get {
#if NETZ
            return Math.Max(0, Math.Min(.4, Leinwand.B.Klang("verzug", 0, 0, 0, null))) + OhrWeg; } }
#else
            return klang.Verzug + OhrWeg; } }
#endif

    // ---------- Auf und zu ----------
    // reihe 11 ist eine Sofort-Taste
    void KlangZeigen(int spur, int reihe) {
        DjAn(); if (reihe != Studio.Pult.TastenReihe && !DjDarf(spur)) { DjNein(spur); return; } if (pult.NimmtAuf) { Hinweis("ph-record-fill", "Mach erst die Aufnahme fertig.", cGelb); return; } dj.ProbeAus(); var g = new Fang { Spur = spur, Reihe = reihe, Taste = reihe == Studio.Pult.TastenReihe }; fang = g; KlangMass(); g.Takte = g.Taste ? 0 : KlangPasst(2) ? 2 : 1;
        g.Platz.Unloaded += (s, e) => { if (fang == g) KlangZu(); }; fang = null; DeckeFest(g.Platz, 872, KlangZu); fang = g; g.Uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) }; g.Uhr.Tick += (s, e) => KlangTakt(); g.Uhr.Start(); g.Zuletzt = Jetzt; KlangStufe("auf"); }
    // Wie viel Platz da ist. Dreht jemand sein Handy oder zieht am Fenster, richtet sich alles neu ein
    bool KlangMass() { var g = fang; var c = (FrameworkElement)Content; double w = c.ActualWidth, h = c.ActualHeight; bool knapp = h < 560; double hoch = Math.Max(250, Math.Min(452, h - 48 - (knapp ? 30 : 64))), breit = Math.Max(300, Math.Min(800, w - 48 - 72)); if (Math.Abs(hoch - g.Hoch) < 1 && Math.Abs(breit - g.Breit) < 1) return false; g.Hoch = hoch; g.Breit = breit; if (g.Platz == null) g.Platz = new Grid(); g.Platz.Width = breit; g.Platz.Height = hoch; g.Platz.Margin = knapp ? new Thickness(0, -17, 0, -17) : new Thickness(0); for (DependencyObject p = g.Platz; p != null && p != decke; p = VisualTreeHelper.GetParent(p)) { var e = p as UIElement; if (e != null) e.InvalidateMeasure(); } return true; }
    void KlangZu() { var g = fang; if (g == null) return; if (ImRaum && g.U != null) raumFund = g; g.Zu = true; g.Lauf++; g.Uhr.Stop(); KlangMikroZu(); if (g.Tasten != null) g.Tasten.AlleLos(); if (g.SpieltEin) { pult.NimmNicht(); KlangEinspielEnde(); } fang = null; dj.ProbeAus(); DjNeu(); }
    void KlangFertig(string t) { KlangZu(); deckeWeg = null; DeckeZu(); if (t != null) Hinweis("st-mikro", t, cRosa); }
    void KlangMikroZu() { var g = fang; if (g.Mikro != null) { g.Mikro.Dispose(); g.Mikro = null; } dj.Zaehle(false); if (pult.Leise != 1) { pult.Leise = 1; pult.Wirken(); } g.Lage = "ruhe"; }
    bool KlangPasst(int takte) { return takte * 240 / dj.Bpm <= Mikrofon.Laenge + .001; }

    // ---------- Bausteine der Oberfläche ----------
    static Button KKnopf(string symbol, string t, Action a, bool haupt = false) { var b = Ui.Knopf(symbol, t, a, haupt); b.MinHeight = 46; if (t != null) { b.Padding = new Thickness(14, 8, 16, 8); b.Tag = new CornerRadius(14); } else { b.Width = b.Height = 46; b.Tag = new CornerRadius(23); } return b; }
    // Eine große Karte mit Bild, Wort und einem Satz
    Button KKarte(string symbol, string t, string satz, Color c, Action a) { bool knapp = fang.Hoch < 380; var x = Ui.Fett(t, knapp ? 14.5 : 17); x.TextAlignment = TextAlignment.Center; var s = Ui.Spalte(Ui.Zeichen(symbol, knapp ? 20 : 30, F.Pinsel(c)), Ui.Rand(x, 0, knapp ? 4 : 9, 0, 0)); if (!knapp) { var y = Ui.Text(satz, 13, F.Text2); y.TextAlignment = TextAlignment.Center; s.Children.Add(Ui.Rand(y, 0, 3, 0, 0)); } var b = Ui.Knopf(s, a); b.Padding = new Thickness(8, knapp ? 7 : 13, 8, knapp ? 7 : 13); b.Tag = new CornerRadius(16); b.Margin = new Thickness(4, 0, 4, 0); b.MinHeight = knapp ? 60 : 112; b.VerticalAlignment = VerticalAlignment.Stretch; b.ToolTip = knapp ? Tipp(satz) : null; return b; }
    // Kleine Knöpfe in einer Reihe, genau einer ist gewählt
    UniformGrid KChips(IEnumerable<string[]> l, Func<string> ist, Action<string> setze) { var p = new UniformGrid { Rows = 1, Margin = new Thickness(-3, 0, -3, 0) }; var alle = new List<KeyValuePair<string, Button>>(); Action male = () => { foreach (var x in alle) { bool ja = x.Key == ist(); x.Value.Background = ja ? F.Pinsel(cRosa) : F.Hoch; x.Value.Foreground = ja ? F.Dunkel : F.Text; } }; bool knapp = fang.Breit < 740; foreach (var x in l) { var id = x[0]; Button b; if (x.Length > 2) { var z = (System.Windows.Shapes.Path)Ui.Zeichen(x[2], 19, null); var t = Ui.Text(x[1], knapp ? 11.5 : 12.5); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; b = Ui.Knopf(Ui.Spalte(z, Ui.Rand(t, 0, 2, 0, 0)), () => { setze(id); male(); }); z.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { Source = b }); t.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { Source = b }); } else b = Ui.Knopf(x[1], () => { setze(id); male(); }); b.FontSize = 14.5; b.Padding = new Thickness(3, 5, 3, 5); b.Margin = new Thickness(3, 0, 3, 0); b.MinHeight = 46; b.Tag = new CornerRadius(13); alle.Add(new KeyValuePair<string, Button>(id, b)); p.Children.Add(b); } male(); return p; }
    static Grid KKopf(string t, bool knapp, Action zurueck) { var g = new Grid { Margin = new Thickness(0, 0, 44, knapp ? 6 : 12), MinHeight = zurueck != null ? 46 : 0 }; var x = Ui.Fett(t, knapp ? 20 : 25); x.VerticalAlignment = VerticalAlignment.Center; if (zurueck != null) { var b = KKnopf("ph-arrow-left-bold", null, zurueck); b.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(b); x.Margin = new Thickness(58, 0, 0, 0); } g.Children.Add(x); return g; }
    void KlangStufe(string stufe) { var g = fang; g.Stufe = stufe; g.Ring = null; g.Bild = null; if (g.Tasten != null) g.Tasten.AlleLos(); g.Tasten = null; g.Hoer = null; g.Zeile = null; g.Schieber = null; g.Platz.Children.Clear(); g.Platz.Children.Add(stufe == "auf" ? KlangAuf() : stufe == "wahl" ? KlangWahl() : stufe == "musik" ? KlangMusik() : KlangInstrument()); KlangTakt(); }
    void KlangSagt(string t) { var g = fang; if (g.Text != null && g.Text.Text != Spr.T(t)) g.Text.Text = Spr.T(t); }

    // ---------- 1. Aufnehmen ----------
    UIElement KlangAuf() {
        var g = fang; bool knapp = g.Hoch < 380; double gr = Math.Min(g.Hoch - (knapp ? 6 : 70), Math.Min(300, g.Breit * .4)); g.Ring = new KlangRing { Width = gr, Height = gr, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Runter = KlangRunter, Hoch = KlangHoch }; g.Gross = Ui.Fett("", knapp ? 21 : 27); g.Text = Ui.Text("", knapp ? 14.5 : 16, F.Text2); g.Text.Margin = new Thickness(0, 6, 0, knapp ? 8 : 16);
        g.Rechts = Ui.Spalte(); g.Rechts.VerticalAlignment = VerticalAlignment.Center; g.Rechts.Children.Add(g.Gross); g.Rechts.Children.Add(g.Text); g.Zeile = new Border { MinHeight = 46 }; g.Rechts.Children.Add(g.Zeile); var klein_ = Ui.Text("Deine Aufnahmen bleiben auf diesem Gerät.", 12.5, F.Text2); klein_.Margin = new Thickness(0, knapp ? 8 : 14, 0, 0); g.Rechts.Children.Add(klein_); var r = new Grid(); r.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gr + (knapp ? 24 : 44)) }); r.ColumnDefinitions.Add(new ColumnDefinition()); g.Ring.HorizontalAlignment = HorizontalAlignment.Left; r.Children.Add(g.Ring); Grid.SetColumn(g.Rechts, 1); r.Children.Add(g.Rechts); KlangAufStand(); return r; }
    // Was rechts neben dem Knopf steht, richtet sich danach, was gerade geschieht
    void KlangAufStand() {
        var g = fang; if (g.Stufe != "auf" || g.Zeile == null) return; bool ruhe = g.Lage == "ruhe", frei = g.Takte == 0, knapp = g.Hoch < 380; g.Ring.Laeuft = g.Lage == "nimmt"; g.Ring.Ruht = !ruhe && !g.Ring.Laeuft; g.Ring.Zahl = ""; g.Ring.Stand = -1; g.Ring.Striche = frei ? 60 : 48; g.Ring.Felder = frei ? 0 : 4 * g.Takte; g.Ring.Zeichen = g.Lage == "nimmt" ? "ph-stop-fill" : g.Lage == "rechnet" ? "ph-music-notes-fill" : g.Lage == "warte" ? "st-mikro" : "ph-record-fill"; g.Ring.InvalidateVisual();
        if (!ruhe) { g.Gross.Text = Spr.T(g.Lage == "warte" ? "Einen Moment …" : g.Lage == "zaehlt" ? "Gleich geht’s los" : g.Lage == "rechnet" ? "Ich höre mir das an …" : "Ich nehme auf!"); KlangSagt(g.Lage == "warte" ? "Fragt dein Gerät nach dem Mikrofon? Dann sag Ja." : g.Lage == "zaehlt" ? "Nach der 4 bist du dran." : g.Lage == "rechnet" ? "" : frei ? g.Gehalten ? "Lass los, wenn du fertig bist." : "Tipp noch einmal, wenn du fertig bist." : "Sing, klopf oder mach Quatsch im Takt."); g.Zeile.Child = g.Lage == "rechnet" ? null : KlangLinks(KKnopf("ph-x-bold", "Abbrechen", KlangAbbruch)); return; }
        if (g.Sagt != "") { g.Gross.Text = Spr.T("Hoppla!"); KlangSagt(g.Sagt); g.Zeile.Child = Ui.Spalte(KlangLinks(KKnopf("st-mikro", "Noch mal versuchen", () => { g.Sagt = ""; KlangAufStand(); KlangLos(false); }, true)), Ui.Rand(KlangLinks(KKnopf("ph-folder-open-bold", "Datei öffnen", KlangAusDatei)), 0, 8, 0, 0)); return; }
        g.Gross.Text = Spr.T(g.Taste ? "Nimm einen Knall auf!" : "Nimm etwas auf!"); bool kopf = Kopfhoerer; KlangSagt(frei ? "Halt den Knopf gedrückt oder tipp ihn an. Die Stille schneide ich weg." : kopf ? "Ich zähle bis vier, dann bist du dran. Sing, klopf oder mach Quatsch." : "Ich zähle bis vier, dann bist du dran. Mit Kopfhörern klingt es viel besser: Sonst nimmt das Mikrofon die Musik mit auf.");
        var unten = Ui.Spalte(); if (!g.Taste) { var l = new List<string[]>(); foreach (int t in new[] { 1, 2, 4 }) if (KlangPasst(t)) l.Add(new[] { t.ToString(), Spr.N(t, "{0} Takt", "{0} Takte") }); l.Add(new[] { "0", "Frei" }); unten.Children.Add(KChips(l, () => g.Takte.ToString(), v => { g.Takte = int.Parse(v); KlangAufStand(); })); }
        var ko = KKnopf("ph-headphones-fill", kopf ? "Kopfhörer sind auf" : "Kopfhörer?", () => { Stand.Setze("mikro:kopfhoerer", kopf ? 0 : 1); KlangAufStand(); }); if (kopf) { ko.Background = F.Zart(F.Gut, .28); } ko.ToolTip = Tipp("Tipp drauf, wenn du Kopfhörer trägst. Dann bleibt die Musik beim Aufnehmen lauter"); var da = KKnopf("ph-folder-open-bold", "Datei öffnen", KlangAusDatei); da.Margin = new Thickness(8, 0, 0, 0); var ze = Ui.Reihe(ko, da); ze.Margin = new Thickness(0, unten.Children.Count > 0 ? knapp ? 8 : 12 : 0, 0, 0); unten.Children.Add(ze);
        if (g.U != null) { var zu = KKnopf("ph-arrow-left-bold", "Zurück zur Aufnahme davor", () => { KlangStufe("wahl"); KlangKachelAn(); }); zu.Margin = new Thickness(0, 8, 0, 0); unten.Children.Add(KlangLinks(zu)); } g.Zeile.Child = unten; }
    static FrameworkElement KlangLinks(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
    // Halten oder tippen: Kurz angetippt läuft es weiter, bis der nächste Tipp kommt
    void KlangRunter() { var g = fang; if (g == null || g.Lage == "rechnet") return; g.Tippt = false; if (g.Lage == "ruhe") { g.SeitDruck = Jetzt; g.Gehalten = g.Takte == 0; KlangLos(true); return; } if (g.Takte > 0) { KlangAbbruch(); return; } if (g.Lage == "nimmt") { g.Gehalten = false; KlangHalt(); } else KlangAbbruch(); }
    void KlangHoch() { var g = fang; if (g == null || !g.Gehalten) return; if (Jetzt - g.SeitDruck < .35 || g.Lage != "nimmt") { g.Gehalten = false; KlangAufStand(); return; } g.Gehalten = false; KlangHalt(); }
    void KlangLos(bool hand) {
        var g = fang; g.Sagt = ""; if (!hand) g.Gehalten = false; dj.ProbeAus(); OhrZu(); var m = new KlangMikro(() => pult.Uhr); 
#if NETZ
        Mikrofon.Klage = t => Spaeter(() => { if (fang == g && g.Mikro == m) KlangGehtNicht(t); });
#endif
        g.Lage = "warte"; g.Mikro = m; var f = m.Los(); if (f != null) { KlangGehtNicht(f); return; } g.SeitLos = Jetzt; KlangAufStand(); }
    void KlangGehtNicht(string t) { var g = fang; KlangMikroZu(); g.Gehalten = false; g.Sagt = t; KlangAufStand(); }
    void KlangAbbruch() { var g = fang; KlangMikroZu(); g.Gehalten = false; KlangAufStand(); }
    // Das Set wird leise, damit das Mikrofon vor allem dich hört
    void KlangLeise() { double l = Kopfhoerer ? .6 : .22; if (pult.Leise != l) { pult.Leise = l; pult.Wirken(); } }
    void KlangHalt() { var g = fang; var w = g.Mikro.Alles(); KlangMikroZu(); if (w.Sekunden < .3) { g.Sagt = Spr.T("Das war sehr kurz. Lass die Aufnahme ein bisschen länger laufen."); KlangAufStand(); return; } KlangNimm(new Fund { Band = w }, true); }

    // Läuft bei jedem Bild
    void KlangTakt() {
        var g = fang; if (g == null || dj == null) return; double j = Jetzt, dt = Math.Min(.2, Math.Max(0, j - g.Zuletzt)); g.Zuletzt = j; if (KlangMass()) { KlangStufe(g.Stufe); return; }
        if (g.Stufe == "auf" && g.Mikro != null) KlangHoertZu(g, dt); if (g.Bild != null) g.Bild.Bild(); if (g.Tasten != null) g.Tasten.Bild(); if (g.Hoer != null) KlangHoerStand(); if (g.SpieltEin) KlangEinspielStand(); }
    void KlangHoertZu(Fang g, double dt) {
        var m = g.Mikro; g.Ring.Takt(m.Pegel, dt); if (m.Weg) { KlangGehtNicht(Spr.T("Das Mikrofon ist weg. Schau nach, ob es noch steckt, und versuch es noch einmal.")); return; }
        if (g.Lage == "warte") { if (!m.Da) return; if (g.Takte == 0) { g.Lage = "nimmt"; if (dj.Spielt) KlangLeise(); KlangAufStand(); return; } if (!g.Lief) { g.Lief = true; dj.Zaehle(true); KlangLeise(); } if (dj.Wartet || !dj.Spielt) return; g.Lief = false; g.Bpm = dj.Bpm; g.Null.Clear(); g.Von = Math.Ceiling((pult.Schlag + 3.6) / 4) * 4; g.Lage = "zaehlt"; KlangAufStand(); }
        if (g.Lage == "nimmt" && g.Takte == 0) { double s = m.Sekunden; g.Ring.Stand = s / Mikrofon.Laenge; g.Ring.Zahl = ""; if (s > 2.5 && m.Lautestes < .015f) KlangSagt("Ich höre dich kaum. Geh näher ans Mikrofon."); if (s >= Mikrofon.Laenge) { g.Gehalten = false; KlangHalt(); } return; }
        if (g.Lage != "zaehlt" && g.Lage != "nimmt") return; if (!dj.Spielt || Math.Abs(dj.Bpm - g.Bpm) > .01) { KlangGehtNicht(Spr.T("Der Takt ist mittendrin anders geworden. Gleich noch einmal!")); return; }
        double p = pult.Schlag, lang = g.Takte * 4; g.Null.Add(pult.Uhr - p * 60 / g.Bpm); // wann war Schlag 0? Über viele Bilder gemittelt, einzelne wackeln
        if (g.Lage == "zaehlt") { if (p < g.Von) { double rest = g.Von - p; g.Ring.Zahl = rest > 4 ? "" : (5 - (int)Math.Ceiling(rest)).ToString(); g.Ring.Stand = rest > 4 ? 0 : 1 - rest / 4; g.Ring.Felder = 4; return; } g.Lage = "nimmt"; KlangAufStand(); }
        // Läuft das Set, hört man den Takt von allein. Verklingt die letzte Kachel oder lief nie eine, klickt es weiter: Der Takt bleibt in jedem Fall bis zum Schluss
        if (g.Lage == "nimmt") pult.Klickt = !Enumerable.Range(0, Studio.MaxSpuren).Any(i => pult.An(i) >= 0);
        g.Ring.Stand = Math.Min(1, (p - g.Von) / lang); g.Ring.Zahl = p >= g.Von + lang ? "" : p < g.Von + 1 ? Spr.T("Jetzt!") : (Math.Floor((p - g.Von) % 4) + 1).ToString("0"); if (p - g.Von > 5 && m.Lautestes < .015f) KlangSagt("Ich höre dich kaum. Geh näher ans Mikrofon.");
        double null_ = g.Null.OrderBy(x => x).ElementAt(g.Null.Count / 2), von = null_ + g.Von * 60 / g.Bpm + KlangVerzug - Fund.Vor; int zahl = (int)Math.Round((lang * 60 / g.Bpm + Fund.Vor + Fund.Nach) * KlangMikro.Rate); if (m.Bis < von + zahl / (double)KlangMikro.Rate) { if (pult.Uhr > von + zahl / (double)KlangMikro.Rate + 2) KlangGehtNicht(Spr.T("Das Mikrofon ist weg. Schau nach, ob es noch steckt, und versuch es noch einmal.")); return; }
        var band = m.Stueck(von, zahl); KlangMikroZu(); KlangNimm(new Fund { Band = band, Takte = g.Takte, VonSchlag = g.Von, Bpm = g.Bpm }, true); }

    // ---------- Zuhören und rechnen ----------
    // Rechnet in kleinen Stücken nebenher. Kommt inzwischen etwas Neues, zählt nur das Neueste
    void Haeppchen(IEnumerable<double> was, Func<bool> gilt, Action<Exception> dann) {
#if NETZ
        new Thread(() => HappenNetz(was, gilt, dann)).Start(); }
    static IEnumerable<double> HappenNetz(IEnumerable<double> was, Func<bool> gilt, Action<Exception> dann) { Exception f = null; using (var e = was.GetEnumerator()) while (gilt()) { try { if (!e.MoveNext()) break; } catch (Exception x) { f = x; break; } yield return 2; } if (gilt()) dann(f); }
#else
        Task.Factory.StartNew(() => { Exception f = null; try { foreach (var x in was) if (!gilt()) return; } catch (Exception e) { f = e; } Dispatcher.BeginInvoke(new Action(() => { if (gilt()) dann(f); })); }); }
#endif
    // Eine Aufnahme ist da: erst ganz anhören, dann schneiden, dann läuft sie los
    const string zuLeise = "Das war zu leise. Geh näher ans Mikrofon und versuch es noch einmal.";
    void KlangNimm(Fund u, bool finger) {
        var g = fang; if (u.Band.Spitze < .008f) { g.Sagt = Spr.T(zuLeise); KlangAufStand(); return; } g.Lage = "rechnet"; g.Neu = u; int lauf = ++g.Lauf; KlangAufStand(); double bpm = dj.Bpm; int hoch = dj.Versatz; bool taste = g.Taste;
        Haeppchen(KlangHoeren(u, bpm, hoch, finger, taste).Concat(KlangSchritte(u, bpm, KlangFrueher)), () => fang == g && g.Lauf == lauf, f => {
            g.Lage = "ruhe"; if (f != null || u.Fertig == null) { g.Sagt = Spr.T("Damit konnte ich nichts anfangen. Versuch es noch einmal."); KlangAufStand(); return; } if (!Fund.Klingt(u.Roh, .008f) || !Fund.Klingt(u.Fertig, .02f)) { g.Sagt = Spr.T(zuLeise); KlangAufStand(); return; } var alt = g.U; g.U = u; if (KlangAblegen(u)) { if (alt != null && alt.Name != null && alt.Name != u.Name) KlangAltWeg(alt.Name); KlangLege(KlangMuster(u), true); } KlangStufe("wahl"); if (!u.Kreis) KlangHoere(); }); }
    // Die neue Aufnahme hat die alte abgelöst, das ist kein Löschen. Der Browser soll dazu nichts melden
    static void KlangAltWeg(string n) {
#if NETZ
        bool war = Papierkorb.Neu; EigeneKlaenge.Wegwerfen(n); Papierkorb.Neu = war; }
#else
        EigeneKlaenge.Wegwerfen(n); }
#endif
    static IEnumerable<double> KlangHoeren(Fund u, double bpm, int hoch, bool finger, bool taste) {
        if (u.Takte > 0) { u.W = new Wandel(u.Band) { Bpm = u.Bpm, Ab = Fund.Vor, Schlaege = u.Takte * 4, Verschub = hoch, Begleitet = true }; foreach (var x in u.W.Rechne()) yield return x; u.Ruck = u.W.Spaet; yield break; }
        double v, b; Fund.Zuschnitt(u.Band, finger, out v, out b); u.Von = v; u.Bis = b; yield return 0; foreach (var x in KlangFrei(u, bpm, hoch)) yield return x; if (taste) { u.Runden = 0; yield break; }
        double guete; var t = u.W.Einsaetze.Select(x => x.T).ToArray(); double tempo = Wandel.Tempo(t, bpm, out guete); if (t.Length >= 5 && guete > .72 && !u.W.IstMelodie) { u.Tempo = Wandel.Feiner(t, tempo); u.Von = Math.Max(0, u.Von + t[0] - .012); u.Runden = u.Vorschlag(bpm); } else u.Runden = u.Bis - u.Von > 2.2 ? u.Vorschlag(bpm) : 0; }
    // Der freie Ausschnitt, noch einmal angehört
    static IEnumerable<double> KlangFrei(Fund u, double bpm, int hoch) { var w = new Wandel(u.Ausschnitt()) { Bpm = bpm, Verschub = hoch }; foreach (var x in w.Rechne()) yield return x; u.W = w; }
    // Schneiden, putzen, verwandeln. Danach stehen in Roh und Fertig zwei gleich lange Stücke, bei Kreisen schon dahin gedreht, wo sie im Umlauf hingehören
    static IEnumerable<double> KlangSchritte(Fund u, double bpm, double frueher) {
        Wav roh, w; int zahl = 0; bool kreis = u.Kreis; if (u.Takte > 0) { zahl = (int)Math.Round(u.Takte * 240 / u.Bpm * KlangMikro.Rate); roh = Fund.ImTakt(u.Band, Fund.Vor + u.Ruck + frueher, zahl); } else if (kreis) { roh = u.AlsKreis(bpm); zahl = roh.D.Length; } else roh = u.Ausschnitt(); yield return 0; w = Fund.Putze(roh); yield return 0;
        var r = new KlangRezept { Bpm = bpm }; if (u.Effekt != "") {
#if NETZ
            // Das Verwandeln geht nur am Stück. Damit das Set dabei nicht stolpert, rechnet es vorher ein Stück weiter voraus
            bool war = Taktvorsprung.Verdeckt; Taktvorsprung.Verdeckt = true; yield return 120; yield return 120;
#endif
            var e = KlangEffekt.Finde(u.Effekt); r.Effekte[e.Id] = e.Menge; w = r.Effekt(w); if (kreis && w.D.Length != zahl) w = Klangkunst.Rund(w, zahl);
#if NETZ
            Taktvorsprung.Verdeckt = war;
#endif
            yield return 0; }
        u.Bild = EigeneKlaenge.Bild(w, 150); var d = w.D == roh.D ? (float[])w.D.Clone() : w.D; if (u.Takte > 0) { d = Studio.Pult.Drehe(d, u.VonSchlag, u.Takte * 4); roh = new Wav { Rate = roh.Rate, D = Studio.Pult.Drehe(roh.D, u.VonSchlag, u.Takte * 4) }; } Fund.Weich(d, kreis ? 88 : 220); u.Roh = roh; u.Fertig = new Wav { D = d, Rate = w.Rate }; yield return 1; }
    // Neu geschnitten oder verwandelt: ablegen und die Kachel auswechseln, während sie läuft
    void KlangNeu(bool hoeren, bool schnitt = false) {
        var g = fang; var u = g.U; int lauf = ++g.Lauf; g.Rechnet = true; double bpm = dj.Bpm, fr = KlangFrueher; int hoch = dj.Versatz; var erst = schnitt && u.Takte == 0 ? KlangFrei(u, bpm, hoch) : new double[0]; Haeppchen(erst.Concat(KlangSchritte(u, bpm, fr)), () => fang == g && g.Lauf == lauf, f => { g.Rechnet = false; if (f != null || !Fund.Klingt(u.Fertig, .02f)) { KlangSagt("Das ging nicht. Probier etwas anderes."); return; } if (!KlangAblegen(u)) return; if (!u.Musik) KlangLege(KlangMuster(u), hoeren); if (g.Bild != null && g.Stufe == "wahl") KlangBildNeu(); if (hoeren && !u.Kreis) KlangHoere(); }); }
    bool KlangAblegen(Fund u) { try { var r = new KlangRezept { Bpm = dj.Bpm }; if (u.Effekt != "") r.Effekte[u.Effekt] = KlangEffekt.Finde(u.Effekt).Menge; u.Name = KlangAblage.Ersetze(u.Roh, u.Fertig, r, u.Name, Spr.T("Aufnahme")); if (LoopTakte.Hole(u.Name) != u.Laenge / 4) LoopTakte.Setze(u.Name, (int)(u.Laenge / 4)); eigenListe = null; return true; } catch (Exception e) { fang.Sagt = Spr.F("Speichern ging nicht. {0}", e.Message); KlangSagt(fang.Sagt); return false; } }

    // ---------- In die Kachel ----------
    Muster KlangMuster(Fund u) { var i = EigeneKlaenge.Hole(u.Name); double l = u.Kreis ? u.Laenge : StudioPakete.Schlaege(u.Fertig.Sekunden, dj.Bpm); return new Muster { Id = "k-" + u.Name, Name = EigeneKlaenge.Rufname(u.Name), Art = u.Kreis ? "loop" : "klang", Sorte = "klang", Mit = i, Lang = l, Noten = new List<LNote> { new LNote { T = 0, D = l, M = 60, V = 100 } } }; }
    // Der erste Griff wird gemerkt, alles Weitere im selben Fenster gehört dazu: Einmal Rückgängig, und die Kachel ist, wie sie war
    void KlangLege(Muster m, bool los) { var g = fang; if (!g.Gemerkt) { dj.Merke(); g.Gemerkt = true; } pult.Lege(m, g.Spur, g.Reihe); dj.Neu(); dj.Geaendert = true; if (los && !g.Taste && !pult.Kachel(g.Spur, g.Reihe).Einmal) KlangKachelAn(); DjNeu(); }
    bool KlangLaeuft { get { var g = fang; return !g.Taste && (pult.An(g.Spur) == g.Reihe && pult.Soll(g.Spur) != -1 || pult.Soll(g.Spur) == g.Reihe); } }
    void KlangKachelAn() { var g = fang; var b = g.Taste ? null : pult.Kachel(g.Spur, g.Reihe); if (b == null || b.Einmal || KlangLaeuft) return; pult.Schalte(g.Spur, g.Reihe); }
    void KlangKachelAus() { var g = fang; if (!g.Taste && KlangLaeuft) pult.Schalte(g.Spur, -1); }
    void KlangHoere() { var g = fang; var u = g.U; if (u == null || u.Fertig == null) return; if (u.Kreis || u.Musik && !u.Vorher) { if (KlangLaeuft) KlangKachelAus(); else KlangKachelAn(); } else if (dj.ProbeLaeuft) dj.ProbeAus(); else dj.Hoere(KlangMuster(u)); KlangHoerStand(); }
    void KlangHoerStand() { var g = fang; bool an = g.U != null && (g.U.Kreis || g.U.Musik ? KlangLaeuft : dj.ProbeLaeuft); var z = an ? "ph-pause-fill" : "ph-play-fill"; if ((g.Hoer.DataContext as string) == z) return; g.Hoer.DataContext = z; Ui.Beschrifte(g.Hoer, z, null); }
    Button KlangHoerKnopf(double gr) { var b = KKnopf("ph-play-fill", null, KlangHoere); b.Width = b.Height = gr; b.Tag = new CornerRadius(gr / 2); b.Margin = new Thickness(0, 0, 10, 0); b.VerticalAlignment = VerticalAlignment.Center; b.Background = F.Pinsel(cRosa); b.Foreground = F.Dunkel; fang.Hoer = b; return b; }
    // Wo in der Aufnahme gerade gespielt wird. Eine Aufnahme im Takt steht im Bild so, wie sie gesungen wurde
    double KlangStrich() { var g = fang; var u = g.U; if (u == null) return -1; if (u.Kreis || u.Musik) { if (!dj.Spielt || pult.An(g.Spur) != g.Reihe) return -1; double l = u.Musik && !u.Vorher ? u.AlsMelodie ? u.W.MelodieLang : u.W.SchlagLang : u.Laenge, ab = u.VonSchlag; if (l <= 0) return -1; double p = ((pult.Schlag - ab) % l + l) % l / l; if (u.Takte == 0 && !u.Musik) return (u.Von + p * KlangKreisSek(u)) / u.Band.Sekunden; return p; } return dj.ProbeLaeuft && dj.ProbePos >= 0 ? (u.Von + dj.ProbePos * 60 / dj.Bpm) / u.Band.Sekunden : -1; }
    double KlangKreisSek(Fund u) { return u.Fertig == null ? 1 : u.Fertig.Sekunden; }

    // ---------- 2. Was soll daraus werden? ----------
    static readonly string[][] klangSpass = { new[] { "", "Normal" }, new[] { "quietsch", "Höher" }, new[] { "riese", "Tiefer" }, new[] { "rueck", "Rückwärts" }, new[] { "roboter", "Roboter" }, new[] { "chor", "Chor" }, new[] { "telefon", "Telefon" }, new[] { "echo", "Echo" } };
    static string[] KlangSpassZeile(string[] x) { return new[] { x[0], x[1], x[0] == "" ? "st-mikro" : KlangEffekt.Finde(x[0]).Symbol }; }
    UIElement KlangWahl() {
        var g = fang; var u = g.U; u.Musik = false; bool knapp = g.Hoch < 380, frei = u.Takte == 0; var s = new Grid(); foreach (var x in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto, GridLength.Auto }) s.RowDefinitions.Add(new RowDefinition { Height = x }); Action<int, UIElement> in_ = (z, e) => { Grid.SetRow(e, z); s.Children.Add(e); };
        g.Text = Ui.Text("", knapp ? 13 : 14.5, F.Text2); g.Text.VerticalAlignment = VerticalAlignment.Center; g.Text.HorizontalAlignment = HorizontalAlignment.Right; g.Text.TextWrapping = TextWrapping.NoWrap; var kopf = KKopf(u.Kreis ? "Läuft! Und jetzt?" : "Da ist dein Klang!", knapp, null); kopf.Children.Add(g.Text); in_(0, kopf);
        g.Bild = new KlangBild { Strich = KlangStrich, Griffe = frei, MinHeight = 56 }; g.Bild.Losgelassen = () => { u.Von = g.Bild.Von * u.Band.Sekunden; u.Bis = g.Bild.Bis * u.Band.Sekunden; if (u.Runden > 0) u.Runden = u.Vorschlag(dj.Bpm); KlangRundenZeile(); KlangNeu(true, true); }; g.Bild.Gezogen = () => g.Bild.Rechts = KlangSek((g.Bild.Bis - g.Bild.Von) * u.Band.Sekunden); KlangBildNeu(); var oben = new DockPanel { Margin = new Thickness(0, 0, 0, knapp ? 8 : 14) }; var h = KlangHoerKnopf(knapp ? 52 : 64); DockPanel.SetDock(h, Dock.Left); oben.Children.Add(h); oben.Children.Add(g.Bild); in_(1, oben);
        var karten = new UniformGrid { Rows = 1, Margin = new Thickness(-4, 0, -4, knapp ? 8 : 14) }; karten.Children.Add(KKarte("ph-check-bold", "So lassen", g.Taste ? "Liegt auf der Taste" : u.Kreis ? "Läuft weiter mit" : "Liegt in der Kachel", cGruen, () => KlangFertig(g.Taste ? "Dein Klang liegt auf der Sofort-Taste." : u.Kreis ? "Deine Aufnahme läuft mit. Du findest sie auch unter „Meine Klänge“." : "Dein Klang liegt in der Kachel. Du findest ihn auch unter „Meine Klänge“."))); if (!g.Taste) karten.Children.Add(KKarte("ph-music-notes-fill", "Mach Musik daraus", "Aus Klopfen wird Schlagzeug, aus Summen Melodie", cGelb, () => { u.Musik = true; u.Vorher = false; u.AlsMelodie = u.W.IstMelodie; KlangMusikLege(true); KlangStufe("musik"); })); karten.Children.Add(KKarte("ph-piano-keys-fill", "Als Instrument", "Spiel deinen Klang auf allen Tasten", cRosa, () => { KlangKachelAus(); KlangStufe("instrument"); KlangStimme(true); })); karten.Children.Add(KKarte("ph-arrow-counter-clockwise-bold", "Noch mal", "Neu aufnehmen", F.C("#5CC8D7"), () => { dj.ProbeAus(); KlangKachelAus(); g.Sagt = ""; KlangStufe("auf"); })); in_(2, karten);
        in_(3, KChips(klangSpass.Select(KlangSpassZeile), () => u.Effekt, v => { u.Effekt = v; KlangNeu(true); })); g.Zeile = new Border { Margin = new Thickness(0, knapp ? 6 : 12, 0, 0), MinHeight = 46 }; in_(4, g.Zeile); KlangRundenZeile(); return s; }
    static string KlangSek(double s) { return s.ToString("0.0") + " s"; }
    void KlangBildNeu() { var g = fang; var u = g.U; var b = g.Bild; if (u.Takte > 0) { b.Wellen = u.Bild; b.Schlaege = u.Takte * 4; } else { b.Wellen = EigeneKlaenge.Bild(Klangkunst.Pegel(u.Band), 170); b.Von = u.Von / u.Band.Sekunden; b.Bis = u.Bis / u.Band.Sekunden; b.Kuerzest = .06 / u.Band.Sekunden; b.Rechts = KlangSek(u.Bis - u.Von); } b.InvalidateVisual(); }
    // Unten: bei Aufnahmen im Takt der Schieber, bei freien die Frage, ob sie sich drehen
    void KlangRundenZeile() {
        var g = fang; var u = g.U; if (g.Zeile == null || g.Stufe != "wahl") return; if (u.Takte > 0) { g.Schieber = new KlangSchieber { Wert = -Stand.Hole("djklang:frueher") }; g.Schieber.Geschoben = () => { Stand.Setze("djklang:frueher", (int)-g.Schieber.Wert); KlangNeu(true); }; var l = Ui.Text("Früher", 14, F.Text2); var r = Ui.Text("Später", 14, F.Text2); l.VerticalAlignment = r.VerticalAlignment = VerticalAlignment.Center; var t = Ui.Text("Sitzt es im Takt?", 14.5); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(4, 0, 18, 0); var d = new DockPanel(); foreach (var x in new[] { t, l }) { DockPanel.SetDock(x, Dock.Left); d.Children.Add(x); } DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); g.Schieber.Margin = new Thickness(8, 0, 8, 0); d.Children.Add(g.Schieber); g.Zeile.Child = d; return; }
        if (g.Taste) { var x = Ui.Text("Zieh die beiden Griffe, bis nur noch der Klang übrig ist.", 14, F.Text2); x.VerticalAlignment = VerticalAlignment.Center; g.Zeile.Child = x; return; } var wahl = new List<string[]> { new[] { "0", "Klingt einmal" } }; int passt = u.Vorschlag(dj.Bpm); foreach (int t in new[] { 1, 2, 4, 8 }) if (t == passt || t == u.Runden || t * 2 == passt || t == passt * 2) wahl.Add(new[] { t.ToString(), Spr.N(t, "{0} Takt im Kreis", "{0} Takte im Kreis") }); g.Zeile.Child = KChips(wahl, () => u.Runden.ToString(), v => { u.Runden = int.Parse(v); if (u.Runden == 0) KlangKachelAus(); KlangStufe("wahl"); KlangNeu(true); }); }

    // ---------- 3. Mach Musik daraus ----------
    static readonly string[] klangSaetze = { "Pop-Schlagzeug", "Hip-Hop-Maschine", "Disco-Maschine", "Roboter-Schlagzeug", "Rock-Schlagzeug", "Besen-Schlagzeug" }, klangSaetzeKurz = { "Pop", "Hip-Hop", "Disco", "Roboter", "Rock", "Besen" }, klangSaetzeBild = { "drum-kit", "ph-headphones-fill", "ph-star-fill", "vintage-robot", "lightning-trio", "music-spell" }, klangSpieler = { "Flügel", "Xylophon", "Querflöte", "Gitarre", "Trompete", "Videospiel", "E-Bass" };
    Muster KlangNoten(Fund u) {
        var w = u.W; double lang = u.AlsMelodie ? w.MelodieLang : w.SchlagLang; if (u.Satz == null) u.Satz = StudioKasten.Sets[0]; if (u.Spieler == null) u.Spieler = instrumente.First(i => i.Name == klangSpieler[0]); int tief = u.Spieler.Name == "E-Bass" ? -24 : u.Spieler.Name == "Xylophon" ? 12 : 0;
        var m = new Muster { Id = Muster.NeueId(), Name = Spr.T(u.AlsMelodie ? "Meine Melodie" : "Mein Beat"), Art = u.AlsMelodie ? "eigen" : "beat", Mit = u.AlsMelodie ? u.Spieler : u.Satz, Lang = lang }; foreach (var n in u.AlsMelodie ? w.Melodie : w.Schlag) { double t = (n.T + u.VonSchlag) % lang; m.Noten.Add(new LNote { T = t, D = Math.Min(n.D, lang - t), M = n.M + (u.AlsMelodie ? tief : 0), V = n.V }); } m.Noten = m.Noten.OrderBy(n => n.T).ToList(); return m; }
    void KlangMusikLege(bool los) { var u = fang.U; KlangLege(u.Vorher ? KlangMuster(u) : KlangNoten(u), los); if (u.Vorher && !u.Kreis) { KlangKachelAus(); dj.Hoere(KlangMuster(u)); } else dj.ProbeAus(); }
    UIElement KlangMusik() {
        var g = fang; var u = g.U; bool knapp = g.Hoch < 380; var s = new Grid(); foreach (var x in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto, GridLength.Auto }) s.RowDefinitions.Add(new RowDefinition { Height = x }); Action<int, UIElement> in_ = (z, e) => { Grid.SetRow(e, z); s.Children.Add(e); }; var l = u.AlsMelodie ? u.W.Melodie : u.W.Schlag; bool leer = l.Count == 0;
        Action zurueck = () => { u.Musik = false; dj.ProbeAus(); KlangLege(KlangMuster(u), true); if (!u.Kreis) KlangKachelAus(); KlangStufe("wahl"); }; in_(0, KKopf(leer ? "Hm, da war nichts" : u.AlsMelodie ? "Deine Melodie!" : "Dein Schlagzeug!", knapp, zurueck));
        g.Bild = new KlangBild { Strich = KlangStrich, Wellen = u.Takte > 0 ? u.Bild : new float[0], Noten = u.Vorher && u.Takte > 0 ? null : l, Trommeln = !u.AlsMelodie, Lang = u.AlsMelodie ? u.W.MelodieLang : u.W.SchlagLang, MinHeight = 60 }; g.Bild.Schlaege = (int)Math.Round(g.Bild.Lang); var oben = new DockPanel { Margin = new Thickness(0, 0, 0, knapp ? 8 : 14) }; var h = KlangHoerKnopf(knapp ? 52 : 64); DockPanel.SetDock(h, Dock.Left); oben.Children.Add(h); oben.Children.Add(g.Bild); if (leer) { var t = Ui.Text(u.AlsMelodie ? "Ich habe keine Töne gefunden. Summ oder sing sie deutlich, einen nach dem anderen." : "Ich habe keine Schläge gefunden. Klopf auf den Tisch oder mach Bumm und Tsch.", 16); t.TextAlignment = TextAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(90, 0, 24, 0); in_(1, oben); in_(1, t); } else in_(1, oben);
        var arten = new Grid { Margin = new Thickness(0, 0, 0, knapp ? 6 : 12) }; arten.ColumnDefinitions.Add(new ColumnDefinition()); arten.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(knapp ? 16 : 26) }); arten.ColumnDefinitions.Add(new ColumnDefinition()); var a1 = KChips(new[] { new[] { "s", "Schlagzeug" }, new[] { "m", "Melodie" } }, () => u.AlsMelodie ? "m" : "s", v => { u.AlsMelodie = v == "m"; u.Vorher = false; KlangMusikLege(true); KlangStufe("musik"); }); var a2 = KChips(new[] { new[] { "v", "Vorher" }, new[] { "n", "Nachher" } }, () => u.Vorher ? "v" : "n", v => { u.Vorher = v == "v"; KlangMusikLege(true); KlangStufe("musik"); }); Grid.SetColumn(a2, 2); arten.Children.Add(a1); arten.Children.Add(a2); in_(2, arten);
        var kl = u.AlsMelodie ? KChips(klangSpieler.Select(n => new[] { n, n, instrumente.First(i => i.Name == n).Symbol }), () => (u.Spieler ?? instrumente.First(i => i.Name == klangSpieler[0])).Name, v => { u.Spieler = instrumente.First(i => i.Name == v); u.Vorher = false; KlangMusikLege(true); KlangStufe("musik"); }) : KChips(klangSaetze.Select((n, i) => new[] { n, klangSaetzeKurz[i], klangSaetzeBild[i] }), () => (u.Satz ?? StudioKasten.Sets[0]).Name, v => { u.Satz = StudioKasten.Sets.First(x => x.Name == v); u.Vorher = false; KlangMusikLege(true); KlangStufe("musik"); }); in_(3, kl);
        var ok = KKnopf("ph-check-bold", "Das nehme ich", () => { if (u.Vorher) { u.Vorher = false; KlangMusikLege(true); } KlangFertig(u.AlsMelodie ? "Deine Melodie läuft mit. In der Kachel kannst du jeden Ton ändern." : "Dein Beat läuft mit. In der Kachel kannst du jeden Schlag ändern."); }, true); ok.IsEnabled = !leer; ok.Margin = new Thickness(0, knapp ? 7 : 14, 0, 0); ok.HorizontalAlignment = HorizontalAlignment.Right; in_(4, ok); g.Text = Ui.Text(leer ? "" : u.W.EinKlang && !u.AlsMelodie ? "Alles klang gleich, darum habe ich die Trommeln selbst verteilt." : u.AlsMelodie ? "Schief gesungen? Macht nichts, ich habe es gerade gerückt." : "Dumpf wird Bassdrum, hell wird Hi-Hat, der Rest klatscht.", 13.5, F.Text2); g.Text.VerticalAlignment = VerticalAlignment.Center; g.Text.Margin = new Thickness(2, knapp ? 7 : 14, 190, 0); in_(4, g.Text); return s; }

    // ---------- 4. Als Instrument ----------
    UIElement KlangInstrument() {
        var g = fang; var u = g.U; bool knapp = g.Hoch < 380; var s = new Grid(); foreach (var x in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) s.RowDefinitions.Add(new RowDefinition { Height = x }); Action<int, UIElement> in_ = (z, e) => { Grid.SetRow(e, z); s.Children.Add(e); };
        in_(0, KKopf("Spiel dich selbst!", knapp, () => { g.Tasten.AlleLos(); if (g.SpieltEin) { pult.NimmNicht(); KlangEinspielEnde(); } KlangLege(KlangMuster(u), true); KlangStufe("wahl"); })); g.Text = Ui.Text("", knapp ? 13.5 : 14.5, F.Text2); g.Text.VerticalAlignment = VerticalAlignment.Center; g.Text.Margin = new Thickness(2, 0, 12, 0); g.Chips = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, knapp ? 8 : 14) }; in_(1, g.Chips);
        g.Tasten = new KlangTasten { MinHeight = 90, An = (m, v) => An(m, v), Aus = m => Aus(m), Unten = m => klingt.ContainsKey(m) || tasten.Unten.Contains(m) }; in_(2, g.Tasten); g.Zeile = new Border { Margin = new Thickness(0, knapp ? 8 : 14, 0, 0), MinHeight = 46 }; in_(3, g.Zeile); KlangInstrumentZeilen(); return s; }
    void KlangInstrumentZeilen() {
        var g = fang; var u = g.U; if (g.Stufe != "instrument") return; g.Chips.Children.Clear(); g.Felder = null; bool gross = g.SpieltEin; g.Text.FontSize = gross ? 27 : g.Hoch < 380 ? 13.5 : 14.5; g.Text.FontWeight = gross ? FontWeights.Bold : FontWeights.Normal; g.Text.Foreground = gross ? F.Pinsel(cRosa) : F.Text2;
        // Beim Einspielen steht hier groß der Einzähler, und acht Felder füllen sich, eins je Schlag
        if (gross) { var fe_ = new StackPanel { Orientation = Orientation.Horizontal, Height = 46 }; double fb = Math.Min(480, g.Breit * .62) / 8 - 7; g.Felder = new Border[8]; for (int i = 0; i < 8; i++) fe_.Children.Add(g.Felder[i] = new Border { Background = F.Hoch, CornerRadius = new CornerRadius(8), Width = fb, Height = 26, Margin = new Thickness(i == 4 ? 14 : 6, 0, 0, 0) }); DockPanel.SetDock(fe_, Dock.Right); g.Chips.Children.Add(fe_); g.Chips.Children.Add(g.Text); g.Text.Text = ""; g.Zeile.Child = KlangLinks(KKnopf("ph-x-bold", "Abbrechen", () => { pult.NimmNicht(); KlangEinspielEnde(); KlangInstrumentZeilen(); })); return; }
        var tief = KKnopf("ph-minus-bold", null, () => { u.Stimm--; KlangStimme(false); }); var hoch = KKnopf("ph-plus-bold", null, () => { u.Stimm++; KlangStimme(false); }); hoch.Margin = new Thickness(6, 0, 0, 0); var wort = Ui.Text("Stimmen", 14, F.Text2); wort.Margin = new Thickness(18, 0, 10, 0); var stimmen = Ui.Reihe(wort, tief, hoch); if (u.W.Teile > 1) { var c = KChips(new[] { new[] { "1", "Ein Ton" }, new[] { "0", "Alles" } }, () => u.EinTon ? "1" : "0", v => { u.EinTon = v == "1"; KlangStimme(true); }); c.Width = 200; c.Margin = new Thickness(0); stimmen.Children.Insert(0, c); } DockPanel.SetDock(stimmen, Dock.Right); g.Chips.Children.Add(stimmen); ((DockPanel)g.Chips).Children.Add(g.Text); KlangTonSagen();
        var re = new DockPanel { LastChildFill = false }; if (!g.Taste) { var ein = KKnopf("ph-record-fill", "Einspielen", KlangEinspielen); ein.Background = F.Pinsel(cRosa); ein.Foreground = F.Dunkel; ein.ToolTip = Tipp("Ich zähle bis vier, dann spielst du zwei Takte"); var vor = KKnopf("ph-shooting-star-fill", "Spiel mir was vor", KlangVorspielen); vor.Margin = new Thickness(8, 0, 0, 0); re.Children.Add(ein); re.Children.Add(vor); } var fe = KKnopf("ph-check-bold", "Fertig", () => KlangFertig("Dein Instrument liegt auf den Tasten. Du findest es auch unter „Meine Klänge“."), true); DockPanel.SetDock(fe, Dock.Right); re.Children.Add(fe); g.Zeile.Child = re; }
    void KlangTonSagen() { var g = fang; var u = g.U; if (g.SpieltEin) return; g.Text.Text = u.GrundTon < 0 ? Spr.T("Spiel auf den Tasten, am Keyboard oder mit der Tastatur.") : Spr.F("Dein Klang war ein {0}. Jetzt stimmt er auf allen Tasten.", Ton.Name((int)Math.Round(u.GrundTon) - u.Stimm)); }
    static readonly string[] klangLieder = { "60 1 62 1 64 1 65 1 67 2 67 2 69 1 69 1 69 1 69 1 67 4", "60 1 62 1 64 1 60 1 60 1 62 1 64 1 60 1 64 1 65 1 67 2 64 1 65 1 67 2", "67 1 64 1 60 1 64 1 67 1 72 2 67 1 69 1 65 1 60 1 65 1 67 2 60 2" };
    // Der Klang bekommt einen Ton: Auf der C-Taste klingt danach auch ein C. So passt er zu allem anderen, auch später im Studio
    void KlangStimme(bool neu) {
        var g = fang; var u = g.U; int lauf = ++g.Lauf; Wav fertig = null; int stimm = u.Stimm; Haeppchen(KlangBacke(u, stimm, w => fertig = w), () => fang == g && g.Lauf == lauf, f => { if (f != null || fertig == null) { KlangSagt("Das ging nicht. Probier etwas anderes."); return; } try { u.InstrumentName = KlangAblage.Ersetze(fertig, fertig, new KlangRezept { Huebsch = false, Bpm = dj.Bpm }, u.InstrumentName, Spr.T("Mein Instrument")); } catch (Exception e) { KlangSagt(Spr.F("Speichern ging nicht. {0}", e.Message)); return; } eigenListe = null; Waehle(EigeneKlaenge.Hole(u.InstrumentName), false); KlangInstrumentZeilen(); if (g.Vorgespielt) KlangVorspielLege(); else dj.Hoere(KlangEinzel(new[] { 60 }, 2)); }); }
    static IEnumerable<double> KlangBacke(Fund u, int stimm, Action<Wav> da) {
        double a, e; u.W.Stueck(u.EinTon, out a, out e); int von = Math.Max(0, (int)(a * u.W.Rate)), bis = Math.Min(u.W.D.Length, (int)(e * u.W.Rate)); var d = new float[Math.Max(100, bis - von)]; Array.Copy(u.W.D, von, d, 0, Math.Min(d.Length, u.W.D.Length - von)); yield return 0; var w = Fund.Putze(new Wav { D = d, Rate = u.W.Rate }); yield return 0; u.GrundTon = u.W.Tonmitte(a, e); double um = stimm; if (u.GrundTon >= 0) um += Math.Round(u.GrundTon / 12) * 12 - u.GrundTon; double r = Math.Pow(2, um / 12); if (Math.Abs(um) > .02) w = new Wav { Rate = w.Rate, D = Klangkunst.Umrechnen(w.D, r, (int)(w.D.Length / r)) }; Fund.Weich(w.D, 130); da(w); yield return 1; }
    Muster KlangEinzel(int[] toene, double je) { return new Muster { Id = Muster.NeueId(), Name = Spr.T("Mein Instrument"), Art = "eigen", Mit = EigeneKlaenge.Hole(fang.U.InstrumentName), Lang = Math.Max(1, toene.Length * je), Noten = toene.Select((m, i) => new LNote { T = i * je, D = je, M = m, V = 104 }).ToList() }; }
    void KlangVorspielen() { var g = fang; if (g.U.InstrumentName == null) return; g.Lied = (g.Lied + 1) % klangLieder.Length; KlangVorspielLege(); KlangSagt("Läuft! Tipp noch einmal für ein anderes Lied."); }
    void KlangVorspielLege() { var g = fang; var x = klangLieder[g.Lied].Split(' ').Select(int.Parse).ToArray(); var m = KlangEinzel(new[] { 60 }, 1); m.Noten.Clear(); double t = 0; for (int i = 0; i < x.Length; i += 2) { m.Noten.Add(new LNote { T = t, D = x[i + 1], M = x[i], V = 104 }); t += x[i + 1]; } m.Lang = t; dj.ProbeAus(); KlangLege(m, true); g.Vorgespielt = true; }
    void KlangEinspielen() { var g = fang; if (g.U.InstrumentName == null || g.SpieltEin) return; KlangKachelAus(); g.Vorher = pult.Aufgenommen; g.SpieltEin = true; pult.Aufgenommen = (m, s, r) => Dispatcher.BeginInvoke(new Action(() => { if (fang != g || !g.SpieltEin) return; KlangEinspielEnde(); m.Name = Spr.T("Mein Instrument"); g.Vorgespielt = false; KlangLege(m, true); KlangInstrumentZeilen(); KlangSagt("Läuft! Du kannst weiter dazuspielen."); })); dj.Metronom = true; pult.NimmAuf(EigeneKlaenge.Hole(g.U.InstrumentName), g.Spur, g.Reihe, 2); KlangInstrumentZeilen(); }
    void KlangEinspielEnde() { var g = fang; if (!g.SpieltEin) return; g.SpieltEin = false; pult.Aufgenommen = g.Vorher; dj.Metronom = false; }
    void KlangEinspielStand() { var g = fang; if (!pult.NimmtAuf) { if (++g.Leer > 8) { g.Leer = 0; KlangEinspielEnde(); KlangInstrumentZeilen(); KlangSagt("Ich habe keinen Ton gehört. Versuch es noch einmal."); } return; } g.Leer = 0; double p = dj.Wartet ? -9 : pult.NimmtStand * 8; KlangSagt(p < -4 ? "Gleich geht’s los …" : p < 0 ? (5 - (int)Math.Ceiling(-p)).ToString() : p < 1 ? "Jetzt!" : "Spiel!"); if (g.Felder != null) for (int i = 0; i < 8; i++) { int z = p < 0 || i >= p ? 0 : i < Math.Floor(p) ? 1 : 2; if (Equals(g.Felder[i].Tag, z)) continue; g.Felder[i].Tag = z; g.Felder[i].Background = z == 0 ? F.Hoch : z == 1 ? F.Zart(F.Pinsel(cRosa), .5) : F.Pinsel(cRosa); } }
    // Rechnertasten spielen hier auch, obwohl ein Fenster offen ist. Die Leertaste ist der Aufnahmeknopf
    bool KlangTaste(KeyEventArgs e) {
        var g = fang; if (g == null || Keyboard.Modifiers != ModifierKeys.None) return false; if (e.Key == Key.Space) { if (!e.IsRepeat) { if (g.Stufe == "auf") { KlangRunter(); if (g.Gehalten) { g.Gehalten = false; KlangAufStand(); } } else if (g.Stufe != "instrument") KlangHoere(); } return true; } if (g.Stufe != "instrument") return false; int i = PcNr(e.Key); if (i < 0) return false; if (e.IsRepeat || pcTasten.ContainsKey(e.Key)) return true; int m = 60 + i; pcTasten[e.Key] = m; An(m, 100); return true; }

    // ---------- 5. Eine Datei ----------
    void KlangAusDatei() { var g = fang; Dateidialog.Frag(new OpenFileDialog { Title = Spr.T("Klang öffnen"), Filter = Spr.T("Klänge") + "|*.wav;*.mp3;*.m4a;*.aac;*.wma" }, this, l => { if (fang == g && l.Length > 0) KlangAusDateiNimm(l[0]); }); }
    void KlangAusDateiNimm(string f) { var g = fang; Wav w; try { w = Klangdatei.Lies(f, true).Mono(); if (w.Rate != KlangMikro.Rate) w = new Wav { Rate = KlangMikro.Rate, D = Klangkunst.Umrechnen(w.D, w.Rate / (double)KlangMikro.Rate, (int)(w.D.Length * (double)KlangMikro.Rate / w.Rate)) }; } catch (Exception e) { g.Sagt = Spr.F("Die Datei ließ sich nicht öffnen. {0}", e.Message); KlangAufStand(); return; } g.Sagt = ""; KlangNimm(new Fund { Band = w }, false); }
}
}
