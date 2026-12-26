// Suchen, Lieblingssachen (Herz) und Farbstapel: Bausteine für Songs, Laden, Schrank und Einrichten
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Vergleicht ohne Groß und Klein. „Möwe“, „moewe“ und „mowe“ finden dasselbe, ß ist ss, und jedes Wort darf mittendrin stehen
static class Such {
    static string Falte(string s, bool lang) {
        var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) switch (c) { case 'ä': b.Append(lang ? "ae" : "a"); break; case 'ö': b.Append(lang ? "oe" : "o"); break; case 'ü': b.Append(lang ? "ue" : "u"); break; case 'ß': b.Append("ss"); break; case '’': case '\'': break; default: b.Append(c); break; }
        var r = new StringBuilder(); foreach (char c in b.ToString().Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) r.Append(char.IsLetterOrDigit(c) ? c : ' '); return r.ToString(); }
    public static string Heu(params string[] teile) { var s = string.Join(" ", teile.Where(x => !string.IsNullOrEmpty(x)).ToArray()).Normalize(NormalizationForm.FormC); return Falte(s, true) + " " + Falte(s, false); }
    public static string[] Worte(string frage) { return Falte((frage ?? "").Normalize(NormalizationForm.FormC), true).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }
    public static bool Passt(string heu, string[] worte) { foreach (var w in worte) if (heu.IndexOf(w, StringComparison.Ordinal) < 0) return false; return true; }
}

// Suchfeld mit Lupe und kleinem x. Meldet sich kurz nach dem letzten Tastendruck, damit beim Tippen nichts ruckelt
class Suchfeld : Border {
    static readonly Geometry lupe = F.G("F1 M10 2 a8 8 0 1 0 5 14.2 l5.4 5.4 a1.5 1.5 0 0 0 2.1 -2.1 L17 14.1 A8 8 0 0 0 10 2 Z M10 4.6 a5.4 5.4 0 1 1 0 10.8 a5.4 5.4 0 0 1 0 -10.8 Z");
    public readonly TextBox Feld; readonly Button weg; readonly TextBlock leer; readonly DispatcherTimer warten = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(140) }; string gemeldet; public Action<string> Neu;
    public Suchfeld(string frage, string text, double hoehe) {
        gemeldet = text ?? ""; Height = hoehe; CornerRadius = new CornerRadius(hoehe * .32); Background = F.Hoch; BorderThickness = new Thickness(2); BorderBrush = Brushes.Transparent; Cursor = Cursors.IBeam;
        Feld = new TextBox { Text = gemeldet, Tag = this, FontSize = 15, Background = Brushes.Transparent, Foreground = F.Text, CaretBrush = F.Text, SelectionBrush = F.Akzent, BorderThickness = new Thickness(0), Padding = new Thickness(0), MaxLength = 40, VerticalAlignment = VerticalAlignment.Center, FocusVisualStyle = null };
        leer = Ui.Text(frage, 14.5, F.Text2); leer.IsHitTestVisible = false; leer.VerticalAlignment = VerticalAlignment.Center; leer.TextWrapping = TextWrapping.NoWrap; leer.TextTrimming = TextTrimming.CharacterEllipsis; leer.Margin = new Thickness(3, 0, 0, 0);
        weg = Ui.Knopf("ph-x-bold", null, () => { Leere(); Feld.Focus(); }); weg.Width = weg.Height = hoehe - 12; weg.Tag = new CornerRadius((hoehe - 12) / 2); weg.Background = Brushes.Transparent; weg.Foreground = F.Text2; ((FrameworkElement)weg.Content).Width = ((FrameworkElement)weg.Content).Height = 11; weg.ToolTip = Ui.Text("Suche leeren", 13, F.Dunkel);
        var z = new System.Windows.Shapes.Path { Data = lupe, Fill = F.Text2, Width = 16, Height = 16, Stretch = Stretch.Uniform, IsHitTestVisible = false, Margin = new Thickness(11, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; var d = new DockPanel { Background = Brushes.Transparent }; DockPanel.SetDock(z, Dock.Left); d.Children.Add(z); DockPanel.SetDock(weg, Dock.Right); d.Children.Add(Ui.Rand(weg, 2, 0, 4, 0)); var g = new Grid(); g.Children.Add(Feld); g.Children.Add(leer); d.Children.Add(g); Child = d;
        Feld.TextChanged += (s, e) => { Schau(); warten.Stop(); warten.Start(); }; warten.Tick += (s, e) => Sofort(); Feld.GotKeyboardFocus += (s, e) => BorderBrush = F.Akzent; Feld.LostKeyboardFocus += (s, e) => BorderBrush = Brushes.Transparent; MouseLeftButtonDown += (s, e) => { Feld.Focus(); e.Handled = true; }; Schau(); }
    void Schau() { bool da = Feld.Text != ""; leer.Visibility = da ? Visibility.Collapsed : Visibility.Visible; weg.Visibility = da ? Visibility.Visible : Visibility.Hidden; }
    public string Text { get { return Feld.Text; } } public string Frage { set { leer.Text = Spr.T(value); } }
    public void Sofort() { warten.Stop(); var t = Feld.Text.Trim(); if (t == gemeldet) return; gemeldet = t; if (Neu != null) Neu(t); }
    public void Leere() { Feld.Text = ""; Sofort(); }
    public void Still(string t) { gemeldet = t; Feld.Text = t; warten.Stop(); } // setzt den Text, ohne sich zu melden
    // Das Feld, in das gerade getippt wird. Solange gehören ihm alle Tasten
    public static Suchfeld Probe; public static Suchfeld Aktiv { get { if (Probe != null) return Probe; var t = Keyboard.FocusedElement as TextBox; var s = t == null ? null : t.Tag as Suchfeld; return s != null && s.IsVisible ? s : null; } }
}

// Lieblingssachen und Lieblingslieder. Das Herz gilt für das Teil in allen Farben
static class Lieb {
    public static string Lied(string datei) { return "herz:lied:" + System.IO.Path.GetFileName(datei); } public static string Teil(Ding d) { return "herz:ding:" + d.Id; }
    public static bool Ist(string k) { return Stand.Hole(k) > 0; } public static void Dreh(string k) { Stand.Setze(k, Ist(k) ? 0 : 1); }
}
class Herz : FrameworkElement {
    static readonly Geometry form = F.G("M0 8 C-3 5 -9 1 -9 -4 C-9 -7.5 -6.5 -9 -4.5 -9 C-2.3 -9 -.8 -7.8 0 -6.2 C.8 -7.8 2.3 -9 4.5 -9 C6.5 -9 9 -7.5 9 -4 C9 1 3 5 0 8 Z"); static readonly Brush voll = F.B("#FF6B8A"), grund = F.B("#99142130"); static readonly Pen rand = Stift("#C7D3DD", 1.9), hell = Stift("#FFFFFF", 2.1); static Pen Stift(string c, double b) { var p = new Pen(F.B(c), b) { LineJoin = PenLineJoin.Round }; p.Freeze(); return p; }
    readonly string key; readonly bool teller; public Action Gedreht; bool unten;
    public Herz(string key, double gr, bool teller) { this.key = key; this.teller = teller; Width = Height = gr; Cursor = Cursors.Hand; ToolTip = ""; ToolTipOpening += (s, e) => ToolTip = Ui.Text(Lieb.Ist(key) ? "Nicht mehr oben zeigen" : "Als Favorit merken: steht dann oben", 13, F.Dunkel); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnMouseEnter(MouseEventArgs e) { InvalidateVisual(); } protected override void OnMouseLeave(MouseEventArgs e) { unten = false; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { unten = true; e.Handled = true; } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (unten) Klick(); unten = false; }
    public void Klick() { Lieb.Dreh(key); InvalidateVisual(); if (Gedreht != null) Gedreht(); }
    protected override void OnRender(DrawingContext d) { double m = Width / 2; bool ja = Lieb.Ist(key); if (teller) d.DrawEllipse(grund, null, new Point(m, m), m, m); double k = Width / 32 * (IsMouseOver ? 1.1 : 1); d.PushTransform(new MatrixTransform(k, 0, 0, k, m, m + 1)); d.DrawGeometry(ja ? voll : Brushes.Transparent, ja ? null : IsMouseOver ? hell : rand, form); d.Pop(); }
}

// Ein Teil mit allen Farben, die man davon hat (oder kaufen kann). Jetzt ist die gezeigte Farbe
class Stapel {
    public Ding D; public readonly List<Stueck> Farben = new List<Stueck>(); public Stueck Jetzt; public bool ImLaden; public Action Klick, HerzDrehen; public Action<Stueck> FarbeNehmen; /* dasselbe wie Klick auf Karte, Herz und Farbpunkt, für das Rechtsklickmenü; HerzDrehen kann null sein */ int stelle = -1; static double Weit(Color a, Color b) { return Math.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B)); } // die Farbe der Palette, an der man die Fassungen am besten unterscheidet
    public Color Farbe(Stueck s) {
        if (s.F_ >= Ding.Bunt) return Ding.FarbProbe(s.F_ - Ding.Bunt); if (stelle < 0) { stelle = 0; double best = -1; var l = Farben.Where(x => x.F_ < Ding.Bunt).Select(x => D.Paletten[x.F_]).ToList(); for (int i = 0; i < 3 && best < 32; i++) if (l.All(p => p.Length > i)) { double eng = 999; for (int a = 0; a < l.Count; a++) for (int b = 0; b < a; b++) eng = Math.Min(eng, Weit(F.C(l[a][i]), F.C(l[b][i]))); if (eng > best) { best = eng; stelle = i; } } }
        var q = D.Paletten[s.F_]; try { return F.C(q.Length > stelle ? q[stelle] : q[0]); } catch (Exception) { return F.C("#5D7183"); } }
}
// Die Farbpunkte unter einer Karte. Was nicht in eine Zeile passt, steckt hinter „+3“ und klappt beim Klick auf
class FarbPunkte : FrameworkElement {
    readonly Stapel st; readonly double breite, weite, radius; readonly Func<Stueck, bool> an; readonly Action<Stueck> tu; bool auf; int drauf = -1; static readonly Pen gewaehlt = Stift("#F3F6F8", 2), traegt = Stift("#FF7A59", 2), kante = Stift("#33FFFFFF", 1); static Pen Stift(string c, double b) { var p = new Pen(F.B(c), b); p.Freeze(); return p; }
    public FarbPunkte(Stapel st, double breite, double radius, Func<Stueck, bool> an, Action<Stueck> tu) { this.st = st; this.breite = breite; this.radius = radius; weite = radius * 2 + 9; this.an = an; this.tu = tu; Cursor = Cursors.Hand; Width = breite; ToolTip = ""; ToolTipOpening += (s, e) => { int i = Bei(Mouse.GetPosition(this)); var l = Liste(); if (i < 0) { e.Handled = true; return; } ToolTip = Ui.Text(i < l.Count ? l[i].Farbe : "Alle Farben zeigen", 13, F.Dunkel); }; }
    int JeZeile { get { return Math.Max(3, (int)(breite / weite)); } } public bool Gekuerzt { get { return !auf && st.Farben.Count > JeZeile; } }
    List<Stueck> Liste() { if (!Gekuerzt) return st.Farben; var l = st.Farben.Take(JeZeile - 1).ToList(); if (!l.Any(x => x.Key == st.Jetzt.Key)) l[l.Count - 1] = st.Jetzt; return l; }
    int Stellen { get { return Gekuerzt ? JeZeile : st.Farben.Count; } }
    Point Ort(int i) { int z = i / JeZeile, n = Math.Min(JeZeile, Stellen - z * JeZeile); return new Point(breite / 2 + (i % JeZeile - (n - 1) / 2.0) * weite, (z + .5) * weite); }
    int Bei(Point p) { for (int i = 0; i < Stellen; i++) { var o = Ort(i); if (Math.Abs(o.X - p.X) <= weite / 2 && Math.Abs(o.Y - p.Y) <= weite / 2) return i; } return -1; }
    protected override Size MeasureOverride(Size s) { return new Size(breite, Math.Ceiling(Stellen / (double)JeZeile) * weite); }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnMouseMove(MouseEventArgs e) { int i = Bei(e.GetPosition(this)); if (i != drauf) { drauf = i; InvalidateVisual(); } } protected override void OnMouseLeave(MouseEventArgs e) { drauf = -1; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; int i = Bei(e.GetPosition(this)); if (i >= 0) Klick(i); }
    public void Nimm(Stueck s) { tu(s); InvalidateVisual(); }
    public void Klick(int i) { var l = Liste(); if (i < l.Count) { tu(l[i]); InvalidateVisual(); return; } auf = true; InvalidateMeasure(); InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) { var l = Liste(); for (int i = 0; i < l.Count; i++) { var o = Ort(i); bool ja = l[i].Key == st.Jetzt.Key; if (ja || an(l[i])) d.DrawEllipse(null, ja ? gewaehlt : traegt, o, radius + 2.6, radius + 2.6); double r = i == drauf && !ja ? radius + 1.2 : radius; d.DrawEllipse(F.Pinsel(st.Farbe(l[i])), kante, o, r, r); } if (Gekuerzt) { var o = Ort(l.Count); F.Schreibe(d, "+" + (st.Farben.Count - l.Count), o.X, o.Y, radius * 1.75, drauf == l.Count ? F.Text : F.Text2); } }
}

partial class Fenster {
    // ---------- Farbstapel und Karten ----------
    readonly Dictionary<string, int> farbWahl = new Dictionary<string, int>(); HashSet<string> herzSicht = new HashSet<string>(); readonly Dictionary<string, Stapel> regalStapel = new Dictionary<string, Stapel>();
    // Beim Umblättern neu sortieren. Wer gerade ein Herz vergibt oder etwas anzieht, dem springt nichts weg
    List<string> wunschSicht; void SichtNeu() { farbWahl.Clear(); wunschSicht = null; herzSicht = new HashSet<string>(Stand.Alle("herz:ding:").Where(x => x.Value > 0).Select(x => x.Key)); }
    // Fasst gleiche Teile zusammen, Favoriten zuerst. Gezeigt wird die angeklickte Farbe, sonst die getragene
    List<Stapel> Stapeln(IEnumerable<Stueck> l, Func<Stueck, bool> an, bool herzOben = true) {
        var aus = new List<Stapel>(); var da = new Dictionary<string, Stapel>(); foreach (var s in l) { Stapel st; if (!da.TryGetValue(s.D.Id, out st)) { da[s.D.Id] = st = new Stapel { D = s.D }; aus.Add(st); } if (st.Farben.All(x => x.F_ != s.F_)) st.Farben.Add(s); }
        var worte = Such.Worte(stubeSuche); foreach (var st in aus) { int f; st.Jetzt = farbWahl.TryGetValue(st.D.Id, out f) ? st.Farben.FirstOrDefault(x => x.F_ == f) : null; if (st.Jetzt == null) st.Jetzt = st.Farben.FirstOrDefault(an) ?? (worte.Length > 0 && !Such.Passt(DingHeu(st.D), worte) ? st.Farben.FirstOrDefault(x => Trifft(x, worte)) : null) ?? st.Farben[0]; }
        return herzOben ? aus.OrderBy(x => herzSicht.Contains(Lieb.Teil(x.D)) ? 0 : 1).ToList() : aus; }
    // Eine Karte je Teil: Bild, Name, Farbpunkte und Herz. tu bekommt die gerade gezeigte Farbe. statt ersetzt den Preis (Wunschliste)
    FrameworkElement StapelKarte(Stapel st, bool laden, Func<Stueck, bool> an, Action<Stueck> tu, string statt = null, bool herz = true) {
        double b = laden ? Math.Floor(SeitenBreite / Math.Max(2, (int)(SeitenBreite / 158))) - 9 : KartenBreite; var name = Ui.Fett(st.D.Name, laden ? 14.5 : 13); name.TextAlignment = TextAlignment.Center; name.Margin = new Thickness(0, 6, 0, 0); Schmal(name, b - 16); var bild = new Border(); var unten = new Border { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) }; bool viele = st.Farben.Count > 1;
        FarbPunkte pu = null; Button k = null; Action male = () => { var s = st.Jetzt; bild.Child = new KramKarte(s, b - 14, (b - 14) * .78); unten.Child = statt != null ? Ui.Text(statt, 12.5, F.Text2) : laden ? Laden.Hat(s) ? (UIElement)Ui.Fett("Hast du", 13, F.Gut) : Preis(s.Preis, 15) : Mittig(Ui.Text(Woanders(s) ?? s.Farbe, 12.5, F.Text2)); k.BorderBrush = an(s) ? F.Akzent : Brushes.Transparent; };
        if (viele) pu = new FarbPunkte(st, b - 12, 7, an, s => { bool gleich = !laden && !st.D.IstMoebel && s.Key != st.Jetzt.Key && st.Farben.Any(an) && !an(s); farbWahl[st.D.Id] = s.F_; if (laden) { int i = regal.FindIndex(x => x.Key == st.Jetzt.Key); if (i >= 0) regal[i] = s; } st.Jetzt = s; male(); if (gleich) tu(s); }) { Margin = new Thickness(0, 4, 0, 0) }; st.ImLaden = laden; st.Klick = () => tu(st.Jetzt); st.FarbeNehmen = s => { if (pu != null) pu.Nimm(s); };
        k = Ui.Knopf(Ui.Spalte(bild, name, unten, pu), () => tu(st.Jetzt)); k.Width = b; k.HorizontalAlignment = HorizontalAlignment.Left; k.Padding = new Thickness(5, 5, 5, viele ? 4 : 8); k.VerticalContentAlignment = VerticalAlignment.Top; k.Margin = new Thickness(0, 0, 0, viele ? 4 : 0); k.BorderThickness = new Thickness(2); k.Background = F.Hoch; male();
        var g = new Grid { Width = b + 5, Margin = new Thickness(0, 0, 3, viele ? 4 : 8), Tag = st }; if (viele) g.Children.Add(new Border { Background = F.B("#192838"), BorderBrush = F.B("#2C4358"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Margin = new Thickness(6, 8, 0, 0) }); g.Children.Add(k);
        if (herz) { var h = new Herz(Lieb.Teil(st.D), 28, true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 11, 15, 0), Gedreht = () => HerzGesagt(Lieb.Ist(Lieb.Teil(st.D)), laden) }; st.HerzDrehen = h.Klick; g.Children.Add(h); } return g; }
    static TextBlock Mittig(TextBlock t) { t.TextAlignment = TextAlignment.Center; return t; }
    void HerzGesagt(bool an, bool laden) { if (!an || Program.Test || Stand.Hole("herz:gesagt" + (laden ? "2" : "")) > 0) return; Stand.Setze("herz:gesagt" + (laden ? "2" : ""), 1); Hinweis("st-herz", laden ? "Gemerkt. Liegt es im Laden, steht es ganz oben." : "Gemerkt. Favoriten stehen ab jetzt oben.", F.C("#FF6B8A")); }

    // ---------- Suche in Laden, Schrank und Einrichten ----------
    string stubeSuche = ""; Suchfeld stubeFeld; Grid stubeMitte; StackPanel feldLeiste; double feldBreite, feldHoehe;
    static readonly Dictionary<string, string> dingHeu = new Dictionary<string, string>(); static readonly Dictionary<string, string> artWorte = new Dictionary<string, string> { { "hut", "Hut Hüte Mütze Kopf" }, { "brille", "Brille Brillen Augen" }, { "bart", "Bart Bärte Schnabel" }, { "hals", "Hals Schal Kette" }, { "koerper", "Oberteil Oberteile Jacke Pullover" }, { "ruecken", "Rücken Rucksack Flügel" }, { "fuss", "Schuhe Schuh Füße" }, { "freund", "Freund Freunde Tier" }, { "boden", "Möbel" }, { "klein", "Kleinkram Deko" }, { "wand", "Wand Bild" }, { "teppich", "Teppich Teppiche" }, { "tapete", "Tapete Tapeten" }, { "diele", "Fußboden Boden Diele" }, { "draussen", "Draußen Umgebung Aussicht" } };
    static string DingHeu(Ding d) { string h, a; if (dingHeu.TryGetValue(d.Id, out h)) return h; artWorte.TryGetValue(d.Platz, out a); var z = d.Saison == "" ? null : Saison_.Such(d.Saison); return dingHeu[d.Id] = Such.Heu(d.Name, Spr.T(a), Spr.En ? null : d.Saison, z == null ? null : Spr.T(z.Titel)); }
    static bool Trifft(Stueck s, string[] worte) { var h = DingHeu(s.D); return Such.Passt(h, worte) || Such.Passt(h + " " + Such.Heu(s.Farbe), worte); }
    // Ohne Suche alles aus einem Fach, mit Suche die Treffer aus allen Fächern. Passt eine Farbe, kommt das Teil mit allen Farben
    List<Stueck> Fachinhalt(string[] alle, string platz) { return stubeSuche == "" ? Laden.Besitz(platz).ToList() : Treffer(Laden.Besitz(alle)); }
    List<Stueck> Treffer(IEnumerable<Stueck> l) { var w = Such.Worte(stubeSuche); var alle = l.ToList(); var da = new HashSet<string>(alle.Where(x => Trifft(x, w)).Select(x => x.D.Id)); trefferZahl = da.Count; if (da.Count > 60) da = new HashSet<string>(da.OrderBy(x => herzSicht.Contains("herz:ding:" + x) ? 0 : 1).Take(60)); return alle.Where(x => da.Contains(x.D.Id)).ToList(); }
    int trefferZahl; UIElement MehrDa() { return stubeSuche != "" && trefferZahl > 60 ? Ui.Rand(Ui.Text(Spr.F("Und noch {0}. Tipp ein bisschen mehr, dann wird es genauer.", trefferZahl - 60), 13.5, F.Text2), 0, 2, 8, 8) : null; }
    UIElement NichtsDa(string wo) { var k = Ui.Knopf("Suche leeren", () => stubeFeld.Leere()); k.FontSize = 14; return Ui.Rand(Ui.Spalte(Ui.Fett("Nichts gefunden", 18), Ui.Rand(Ui.Text(Spr.F("{0} gibt es nichts zu „{1}“. Probier ein kürzeres Wort, zum Beispiel „Hut“ oder „rot“.", Spr.T(wo), stubeSuche), 14.5, F.Text2), 0, 3, 8, 12), Links(k)), 0, 10, 0, 0); }
    // Um die Rolle herum: links die Felder je Körperstelle (nur im Schrank), darüber das Suchfeld
    UIElement StubenMitte(FrameworkElement rolle, double hoehe) {
        stubeSuche = ""; feldHoehe = hoehe; stubeFeld = new Suchfeld("", "", 36) { Margin = new Thickness(0, 0, 14, 8) }; stubeFeld.Neu = t => { stubeSuche = t; SichtNeu(); SeiteZeigen(); stubeRolle.ScrollToTop(); }; feldLeiste = new StackPanel(); var d = new DockPanel(); DockPanel.SetDock(stubeFeld, Dock.Top); d.Children.Add(stubeFeld); d.Children.Add(rolle);
        stubeMitte = new Grid(); stubeMitte.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); stubeMitte.ColumnDefinitions.Add(new ColumnDefinition()); stubeMitte.Children.Add(feldLeiste); Grid.SetColumn(d, 1); stubeMitte.Children.Add(d); return stubeMitte; }
    void SucheWeg() { stubeSuche = ""; if (stubeFeld != null) stubeFeld.Still(""); SichtNeu(); }
    void StubenKopf() {
        bool da = stubeTab != "serie" && schau == null && !(stubeTab == "schrank" && schrankPlatz == "stimme" && stubeSuche == ""); var v = da ? Visibility.Visible : Visibility.Collapsed; stubeFeld.Frage = stubeTab == "laden" ? "Im Laden suchen" : stubeTab == "schrank" ? "Im Schrank suchen" : "In deinen Sachen suchen"; bool neu = stubeFeld.Visibility != v; stubeFeld.Visibility = v; feldLeiste.Children.Clear(); double alt = feldBreite; feldBreite = feldLeiste.Width = 0; if (stubeTab == "schrank") FelderZeigen(); if (neu || alt != feldBreite) stubeMitte.UpdateLayout(); }

    // ---------- Laden durchsuchen ----------
    void LadenTreffer() {
        regal.Clear(); regalStapel.Clear(); var w = Such.Worte(stubeSuche); Func<Stueck, bool> an = IstAnprobe; var heute = angebot.Alle.ToList(); var au = AutomatDa || Spielzeit.Aus ? null : Ding.Such("spielautomat"); if (au != null) heute.InsertRange(0, Enumerable.Range(0, au.Paletten.Count).Select(i => new Stueck { D = au, F_ = i })); var im = new HashSet<string>(heute.Select(x => x.D.Id)); var da = Treffer(heute);
        if (da.Count > 0) { stubeSeite.Children.Add(Ueberschrift("Heute im Laden")); stubeSeite.Children.Add(Karten(da, true, an, Schau)); }
        if (Farbtag(Ding.Heute)) { var bunt = Laden.Besitz(Ding.Kleid.Concat(Ding.Moebel).ToArray()).Where(x => x.D.Faerbbar && Trifft(x, w)).GroupBy(x => x.D.Id).Select(x => x.First().D).ToList(); if (bunt.Count > 0) { stubeSeite.Children.Add(Ueberschrift("Zum Umfärben", "Das hast du schon. Heute gibt es dafür den Farbtopf.")); var p = new WrapPanel(); foreach (var d in bunt.Take(12)) p.Children.Add(FarbKarte(d)); stubeSeite.Children.Add(p); da.Add(null); } }
        // Was heute nicht da ist, lässt sich mit einem Herz vormerken
        var fehlt = Ding.Alle.Where(x => (x.IstKleid || x.IstMoebel || Ding.Raum.Contains(x.Platz)) && x.Preis > 0 && x.Id != "spielautomat" && !im.Contains(x.Id)).Select(x => new { D = x, F = Enumerable.Range(0, x.Paletten.Count).Select(i => new Stueck { D = x, F_ = i }).Where(s => !Laden.Hat(s)).ToList() }).Where(x => x.F.Any(s => Trifft(s, w))).ToList(); const int hoechstens = 12;
        if (fehlt.Count > 0) { stubeSeite.Children.Add(Ueberschrift("Kommt ein andermal", "Gib ihm ein Herz, dann liegt es ganz oben, sobald es im Laden ist.")); var p = new WrapPanel(); foreach (var st in Stapeln(fehlt.SelectMany(x => x.F), s => false).Take(hoechstens)) { var x = st; Grid g = null; g = (Grid)StapelKarte(x, true, s => false, s => g.Children.OfType<Herz>().First().Klick(), x.D.Saison != "" ? Saison_.Such(x.D.Saison).Titel : "nicht heute"); p.Children.Add(g); } stubeSeite.Children.Add(p); if (fehlt.Count > hoechstens) stubeSeite.Children.Add(Ui.Rand(Ui.Text(Spr.F("Und noch {0}. Tipp ein bisschen mehr, dann wird es genauer.", fehlt.Count - hoechstens), 13.5, F.Text2), 0, 4, 8, 0)); }
        if (da.Count == 0 && fehlt.Count == 0) stubeSeite.Children.Add(NichtsDa("Im Laden")); }
    // Alle Farben, die es von diesem Teil gerade gibt, als große Punkte in der Großansicht
    UIElement SchauFarben(Stueck s) { Stapel st; if (s.F_ >= Ding.Bunt || !regalStapel.TryGetValue(s.D.Id, out st) || st.Farben.Count < 2) return null; st.Jetzt = s; return new FarbPunkte(st, Math.Min(SeitenBreite - 10, st.Farben.Count * 37), 14, x => false, x => { int i = regal.FindIndex(q => q.D == s.D); if (i >= 0) regal[i] = x; farbWahl[s.D.Id] = x.F_; if (!s.D.IstKleid) anprobe = null; Schau(x); }) { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) }; }
}
}
