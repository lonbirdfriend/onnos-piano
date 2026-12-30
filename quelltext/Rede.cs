// Wie Onno redet: Der Text läuft, ein Klick zeigt ihn ganz, erst der nächste geht weiter. Ungelesenes bleibt stehen
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Klavier {
// Onno mit Sprechblase
class Onno : Grid {
    public readonly OnnoBuehne B = new OnnoBuehne(); public Vogel V { get { return B.V; } }
    public Action<char> Silbe; public Action<string> Gestupst; public Action Gekrault; public bool MausDrauf; double strich, strichZeit; Point strichOrt;
    // Die Blase
    readonly Border blase; readonly Grid huelle = new Grid(); readonly Run da = new Run(), noch = new Run { Foreground = Brushes.Transparent }; readonly System.Windows.Shapes.Path zipfel, zeichen;
    readonly TextBlock text = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = F.Dunkel, TextWrapping = TextWrapping.Wrap }, klein = new TextBlock { Foreground = F.B("#5A6B7B"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) };
    readonly WrapPanel knoepfe = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) }; static readonly Geometry mehr = F.G("M0 0 L14 0 L7 9 Z"), schluss = F.G("M1.5 0 L6 4.5 L10.5 0 L12 1.5 L7.5 6 L12 10.5 L10.5 12 L6 7.5 L1.5 12 L0 10.5 L4.5 6 L0 1.5 Z");
    // Was gerade gesagt wird
    string voll = ""; double gezeigt, halt, ruhe, sperre, wipp, zu, laenger; bool ganz; Action danach, amEnde; readonly Queue<string> teile = new Queue<string>(); readonly List<Action> spaeter = new List<Action>(); readonly HashSet<int> luft = new HashSet<int>(); // Kunstpausen
    public double Tempo = 36; double schnell = 36; // Zeichen je Sekunde
    public bool Nebenbei; bool nebenbei; // vor Sag gesetzt: eine Bemerkung am Rande, sie darf nach langer Lesezeit von selbst gehen
    public const double Sperre = .3; const int MaxZeilen = 5;
    public bool Spricht { get { return voll != ""; } } public bool Ganz { get { return voll != "" && ganz; } } public bool Wartet { get { return voll != "" && !nebenbei; } } public string Text { get { return voll; } } public int NochTeile { get { return teile.Count; } }

    public Onno(bool szene) {
        B.Szene = szene; Children.Add(B); text.Inlines.Add(da); text.Inlines.Add(noch); zeichen = new System.Windows.Shapes.Path { Data = mehr, Fill = F.Akzent, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, RenderTransform = new TranslateTransform(), Visibility = Visibility.Hidden };
        var s = Ui.Spalte(text, klein, knoepfe); s.Margin = new Thickness(0, 0, 24, 0); var innen = new Grid(); innen.Children.Add(s); innen.Children.Add(zeichen); blase = new Border { Child = innen, Background = F.Text, CornerRadius = new CornerRadius(22), Cursor = Cursors.Hand }; blase.MouseLeftButtonUp += (o, e) => { e.Handled = true; Klick(); };
        zipfel = new System.Windows.Shapes.Path { Data = F.G(szene ? "M0 0 L34 0 C26 4 19 12 17 23 C15 12 8 4 0 0 Z" : "M0 0 C5 8 13 13 23 15 C13 17 5 22 0 30 Z"), Fill = F.Text }; if (szene) { zipfel.HorizontalAlignment = HorizontalAlignment.Left; zipfel.VerticalAlignment = VerticalAlignment.Bottom; } else { zipfel.HorizontalAlignment = HorizontalAlignment.Right; zipfel.VerticalAlignment = VerticalAlignment.Bottom; zipfel.Margin = new Thickness(0, 0, -22, 20); }
        huelle.Children.Add(new Border { Background = F.B("#2E000000"), CornerRadius = new CornerRadius(23), Margin = new Thickness(-1, 4, -1, -5), IsHitTestVisible = false }); huelle.Children.Add(zipfel); huelle.Children.Add(blase); huelle.Visibility = Visibility.Collapsed; huelle.RenderTransform = new ScaleTransform(1, 1); huelle.RenderTransformOrigin = szene ? new Point(.5, 1) : new Point(1, .85); huelle.HorizontalAlignment = szene ? HorizontalAlignment.Left : HorizontalAlignment.Right; huelle.VerticalAlignment = szene ? VerticalAlignment.Top : VerticalAlignment.Bottom; Children.Add(huelle);
        B.MouseLeftButtonDown += (o, e) => { if (B.Einrichten) return; e.Handled = true; if (B.Szene && !B.AufOnno(e.GetPosition(B))) { if (!B.Regen(e.GetPosition(B))) B.Umgebung(e.GetPosition(B)); return; } draufZeit = -2; /* wer ihn anklickt, meint ihn und nicht den Knopf dahinter */ if (B.Hebe(e.GetPosition(B))) { B.CaptureMouse(); return; } if (Gestupst != null) Gestupst(Stelle(e.GetPosition(B))); }; B.Angetippt = q => { if (Gestupst != null) Gestupst(Stelle(q)); };
        // Hin und her über den Kopf: kraulen
        B.MouseMove += (o, e) => { var q = e.GetPosition(B); if (B.Szene) { bool auf = B.AufOnno(q); MausDrauf = auf; B.Cursor = auf || B.Einrichten ? Cursors.Hand : B.UeberBallon(q) ? Cursors.Cross : B.Reagiert(q) ? Cursors.Hand : Cursors.Arrow; if (!auf) { strich = 0; return; } } double j = B.Zeit; var st = Stelle(q); if (j - strichZeit > .7 || st != "kopf" && st != "hut" || e.LeftButton == MouseButtonState.Pressed) strich = 0; else strich += Math.Abs(q.X - strichOrt.X) / B.Skala; strichZeit = j; strichOrt = q; if (strich > 420) { strich = -600; draufZeit = -2; if (Gekrault != null) Gekrault(); } }; B.Cursor = Cursors.Hand; B.MouseEnter += (o, e) => MausDrauf = true; B.MouseLeave += (o, e) => MausDrauf = false; SizeChanged += (o, e) => Lege(); }
    string Stelle(Point q) { return V.Stelle((q.X - B.FussX) / B.Skala - V[R.X], (q.Y - B.Boden) / B.Skala - V[R.Y]); }

    // ---------- Größe und Platz ----------
    double Weit { get { return ActualWidth > 0 ? ActualWidth : double.IsNaN(Width) ? 1280 : Width; } } double Tief { get { return ActualHeight > 0 ? ActualHeight : double.IsNaN(Height) ? 800 : Height; } }
    bool Eng { get { return B.Szene ? Weit < 480 : Tief < 620 || Weit < 1000; } } public double Schrift { get { return Eng ? 20.5 : 24; } } public double SchriftKlein { get { return Eng ? 17.5 : 19; } } static double Zeile(double schrift) { return Math.Round(schrift * 1.32); }
    Thickness Rand { get { return Eng ? new Thickness(17, 11, 13, 12) : new Thickness(22, 15, 17, 16); } }
    public double MaxBreit { get { return B.Szene ? Math.Min(Weit - 24, 680) : Math.Min(Weit - (208 + Math.Max(platz, platzZiel)) * B.Skala - 24, Eng ? 570 : 650); } }
    double Huthoch { get { return V.Tracht.ContainsKey("hut") ? 40 - Math.Min(-196, V.Tracht["hut"].D.Umriss.Top) : 262; } } const double Kleinst = .62; // so weit tritt er höchstens zurück
    public double MaxHoch { get { double k = Weit / 1000; return B.Szene ? B.OrtY * k - 34 - Huthoch * 1.3 * k * Kleinst : Tief - UnterRand - 100 * B.Skala - 66; } }
    static double Hoch(string t, double gr, FontWeight dick, double breit) { var b = new TextBlock { Text = t, FontFamily = F.Schrift, FontSize = gr, FontWeight = dick, LineHeight = Zeile(gr), TextWrapping = TextWrapping.Wrap }; b.Measure(new Size(Math.Max(60, breit), 9999)); return b.DesiredSize.Height; }
    // Passt der Text in die Blase, mit kleiner Zeile und Knöpfen darunter?
    public bool Passt(string t, string k, bool knopf) { var r = Rand; double b = MaxBreit - r.Left - r.Right - 24, h = Hoch(t.Replace("~", ""), Schrift, FontWeights.SemiBold, b); if (h > MaxZeilen * Zeile(Schrift) + 1) return false; if (k != "") h += 5 + Hoch(k, SchriftKlein, FontWeights.Normal, b); if (knopf) h += Eng ? 48 : 54; return h + r.Top + r.Bottom <= MaxHoch; }
    // Zu lang? Dann in Stücken, am liebsten zwischen zwei Sätzen
    public List<string> Zerlege(string t, string k, bool knopf) { int s = Passt(t, k, knopf) ? 0 : Schnitt(t); if (s <= 0) return new List<string> { t }; var l = Zerlege(t.Substring(0, s).Trim(' ', '~'), "", false); l.AddRange(Zerlege(t.Substring(s).Trim(' ', '~'), k, knopf)); return l; }
    static int Schnitt(string t) {
        if (t.Length < 24) return 0; int best = 0; double wert = 1e9; for (int i = 6; i < t.Length - 5; i++) { if (t[i] != ' ') continue; int e = i - 1; while (e > 0 && (t[e] == '“' || t[e] == '‘' || t[e] == '”' || t[e] == '’' || t[e] == ')' || t[e] == '~')) e--; char c = t[e]; double w = Math.Abs(i - t.Length / 2.0); int wort = 0; while (e - 1 - wort >= 0 && char.IsLetterOrDigit(t[e - 1 - wort])) wort++;
            bool satz = c == '!' || c == '?' || c == '…' || c == '.' && wort > (Spr.En ? 1 : 2) && !(wort < 4 && char.IsDigit(t[e - 1])); if (!satz || w > t.Length * .38) w += c == ',' || c == ';' || c == ':' || c == '–' ? 300 : satz ? 250 : 900; if (w < wert) { wert = w; best = i; } } return best; }
    // Steht die Sprechblase tief, tritt er einen Schritt zurück, damit sie ihn nicht verdeckt
    double klein_ = 1, festLinks = double.NaN, festBreit; /* Die Blase bleibt stehen, wo sie aufgegangen ist, auch wenn Onno noch einen Schritt macht. Nur der Zipfel zeigt weiter auf ihn */ void Platz(double dt) { double k = Math.Max(100, ActualWidth) / 1000, ziel = 1; if (huelle.Visibility == Visibility.Visible) ziel = Math.Max(Kleinst, Math.Min(1, (B.Boden - huelle.ActualHeight - 34) / (Huthoch * 1.3 * k))); klein_ += (ziel - klein_) * Math.Min(1, dt * 9); if (Math.Abs(ziel - klein_) < .002) klein_ = ziel; Lege(); }
    public double BlaseUnten { get { return huelle.Margin.Top + huelle.ActualHeight; } } public Rect BlaseOrt { get { UpdateLayout(); return huelle.TransformToAncestor(this).TransformBounds(new Rect(huelle.RenderSize)); } }
    public double UnterRand; // so hoch ist die Klaviatur, auf der Onno steht
    public void Lege() {
        if (B.Szene) { double k = Math.Max(100, ActualWidth) / 1000; B.FussX = (B.OrtX + B.Gang) * k; B.Boden = B.OrtY * k; B.Skala = 1.3 * k * klein_; V.Weite = ActualWidth / B.Skala; double b = huelle.ActualWidth, links = Math.Max(12, Math.Min(ActualWidth - b - 12, B.FussX - b / 2)); if (b > 0) { if (b != festBreit || double.IsNaN(festLinks) || B.OnnoSchwebt || Math.Abs(links - festLinks) > b * .35) { festLinks = links; festBreit = b; } links = Math.Min(festLinks, Math.Max(12, ActualWidth - b - 12)); } huelle.Margin = new Thickness(links, 12, 0, 0); zipfel.Margin = new Thickness(Math.Max(22, Math.Min(Math.Max(22, b - 56), B.FussX - links - 4)), 0, 0, -22); }
        else { B.Skala = ActualHeight < 720 ? .68 : ActualHeight < 900 ? .82 : 1; B.FussX = ActualWidth - (104 + platz) * B.Skala; B.Boden = ActualHeight - UnterRand + 4; V.Weite = (ActualWidth + 100) / B.Skala; huelle.Margin = new Thickness(20, 0, (208 + platz) * B.Skala, UnterRand + 100 * B.Skala); }
        if (text.FontSize != Schrift || huelle.MaxWidth != MaxBreit) { text.FontSize = Schrift; text.LineHeight = Zeile(Schrift); klein.FontSize = SchriftKlein; klein.LineHeight = Zeile(SchriftKlein); blase.Padding = Rand; huelle.MaxWidth = Math.Max(120, MaxBreit); } }

    // ---------- Aus dem Weg gehen ----------
    // Sein Platz ist rechts in der Ecke. Will die Maus dort an etwas heran, läuft er ein Stück zur Seite, am liebsten dorthin, wo er nichts verdeckt. Liegt unter der Maus ein Knopf, geht er schneller,
    // sonst erst nach ein paar Sekunden, damit man ihn stupsen und kraulen kann. Ist die Maus wieder weg, kommt er zurück
    public const double Geduld = 1.8, Eile = .8, Rueckkehr = 2.5; const double Schritt = 170; double platz, platzZiel, platzVon, draufZeit, wegZeit, ausweich; int gewichen; public double Platz_ { get { return platz; } } public bool Weicht { get { return platz != platzZiel; } } public Func<bool> DarfWeichen; public Func<Point> MausProbe; public Func<Rect, double> Belegt;
    // Je näher und je freier, desto lieber. Mindestens so weit, dass die Maus danach neben ihm steht
    double NeuerPlatz() { if (platz > 0) return 0; double best = 235, wert = 1e9, hoechstens = Math.Max(235, Math.Min(520, (ActualWidth - 424) / B.Skala - 208)); for (double p = 0; p <= hoechstens; p += 26) { double weit = Math.Abs(p - platz); if (weit < Schritt) continue; double x = ActualWidth - (104 + p) * B.Skala, w = weit * .1 + (Belegt == null ? 0 : 60 * Belegt(new Rect(x - 62 * B.Skala, B.Boden - 205 * B.Skala, 136 * B.Skala, 200 * B.Skala))); if (w < wert) { wert = w; best = p; } } return best; }
    bool MausAufIhm { get { if (MausProbe != null) return B.AufOnno(MausProbe()); return MausDrauf && B.IsVisible && B.AufOnno(Mouse.GetPosition(B)); } }
    Point Maus { get { return MausProbe != null ? MausProbe() : Mouse.GetPosition(B); } }
    // Ist die Maus da, wo er sonst steht? Etwas großzügig, damit er nicht zurückkommt, während man dort noch klickt
    bool MausInDerEcke { get { var q = Maus; double s = B.Skala, x = ActualWidth - 104 * s; return q.X > x - 100 * s && q.X < ActualWidth + 4 && q.Y > B.Boden - 235 * s && q.Y < B.Boden + 8; } }
    void Laufe(double ziel) { draufZeit = wegZeit = 0; platzVon = platz; platzZiel = ziel; if (ziel > 0) ausweich = ziel; V.Seite = ziel > platz ? -1 : 1; if (V.Akt != "lauf") V.Spiele("lauf"); }
    void Heim() { if (!B.Szene) V.Seite = -1; draufZeit = wegZeit = 0; B.Schritttempo = -1; if (platz == 0 && platzZiel == 0) return; platz = platzZiel = 0; Lege(); }
    void Weiche(double dt) {
        if (B.Szene) return; if (V.Versteckt || V.Akt == "einflug" && V.Zeit < .1) { Heim(); return; }
        if (!Weicht) { bool ruhig = V.Akt != "kraul" && V.Akt != "einflug" && V.Akt != "abflug" && V.Akt != "auftauchen" && V.Ende == null && !(strich > 90 && B.Zeit - strichZeit < .7) && Mouse.LeftButton != MouseButtonState.Pressed; if (!ruhig) { draufZeit = Math.Min(draufZeit, 0); wegZeit = 0; return; } if (platz > 0) { wegZeit = MausInDerEcke ? 0 : wegZeit + dt; if (wegZeit > Rueckkehr && !Wartet && V.Akt == "steh") { Laufe(0); return; } } if (!MausAufIhm) { draufZeit = 0; return; } draufZeit += dt; if (draufZeit < Eile || DarfWeichen != null && !DarfWeichen() || draufZeit < Geduld && !(Belegt != null && Belegt(new Rect(Maus.X - 7, Maus.Y - 7, 14, 14)) > 0)) return; if (platz > 0 && MausInDerEcke) { draufZeit = 0; return; } if (platz == 0) gewichen++; Laufe(NeuerPlatz()); }
        else if (platzZiel == 0 && MausInDerEcke) Laufe(ausweich); // unterwegs nach Hause, und da ist die Maus schon wieder
        if (V.Akt == "abflug") { platzZiel = platz; B.Schritttempo = -1; return; } if (V.Akt != "lauf") { /* abgelenkt: Er macht erst das zu Ende und läuft dann weiter */ B.Schritttempo = -1; if (V.Akt == "steh") V.Spiele("lauf"); return; }
        double rest = Math.Abs(platzZiel - platz), weg = Math.Abs(platz - platzVon), tempo = Math.Max(26, Math.Min(190, Math.Min(26 + weg * 6, 26 + rest * 5))), s = Math.Min(rest, tempo * dt); platz += Math.Sign(platzZiel - platz) * s; B.Schritttempo = tempo; if (rest - s > .01) { Lege(); return; }
        platz = platzZiel; B.Schritttempo = -1; V.Seite = -1; V.Spiele(platz == 0 ? "steh" : gewichen % 3 == 0 ? "kicher" : gewichen % 3 == 1 ? "steh" : "huetchen"); Lege(); }

    // ---------- Reden ----------
    // Text sagen; dabei läuft er Buchstabe für Buchstabe mit. fertig kommt, wenn er gelesen und weggeklickt ist, getippt schon, wenn er ganz dasteht
    public void Sag(string t, string k = "", string haltung = null, Action fertig = null, double laenger = 0, string knopf = null, Action tu = null, string nein = "Später", Action tuNein = null, Action getippt = null) {
        schnell = Tempo; Tempo = 36; nebenbei = Nebenbei; Nebenbei = false; this.laenger = laenger; danach = fertig; amEnde = getippt; klein.Text = k; knoepfe.Children.Clear(); Lege();
        if (knopf != null) { nebenbei = false; Action<Button> dazu = b => { b.FontSize = Eng ? 16 : 17; b.Padding = new Thickness(18, Eng ? 8 : 10, 18, Eng ? 8 : 10); b.Margin = new Thickness(0, 6, 9, 0); knoepfe.Children.Add(b); }; dazu(Ui.Knopf(knopf, () => { if (!ganz || sperre > 0) return; Still(); tu(); }, true)); var n = Ui.Knopf(nein, () => { if (!ganz || sperre > 0) return; if (tuNein != null) { Still(); tuNein(); } else Weiter(); }); n.Background = F.B("#DDE5EB"); n.Foreground = F.Dunkel; dazu(n); }
        teile.Clear(); foreach (var x in Zerlege(t, k, knopf != null)) teile.Enqueue(x); Zeig(); if (haltung != null) { var h = Program.Test ? haltung : V.Abwandeln(haltung); if (h != "steh") V.Spiele(h); } bool offen = huelle.Visibility == Visibility.Visible && zu <= 0; zu = 0; festLinks = double.NaN; blase.MinWidth = blase.MinHeight = 0; huelle.Visibility = Visibility.Visible; Blende(1);
        // Geht ruhig auf, ohne zu federn. Ist sie schon offen, wechselt nur der Text
        if (offen || Sofort) return; huelle.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200))); var z = (ScaleTransform)huelle.RenderTransform; var a = new DoubleAnimation(.94, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; z.BeginAnimation(ScaleTransform.ScaleXProperty, a); z.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
    static bool Sofort { get { return Program.Test && !Messung.An; } } const double Blendzeit = .38;
    void Blende(double ziel) { huelle.BeginAnimation(OpacityProperty, ziel == 1 || Sofort ? null : new DoubleAnimation(ziel, TimeSpan.FromSeconds(Blendzeit)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }); if (ziel == 1 || Sofort) huelle.Opacity = ziel; }
    void Zeig() {
        var t = teile.Dequeue(); luft.Clear(); var ohne = new StringBuilder(); foreach (char c in t) if (c == '~') luft.Add(ohne.Length); else ohne.Append(c); voll = ohne.ToString(); gezeigt = halt = sperre = 0; ganz = false; da.Text = ""; noch.Text = voll; bool letzter = teile.Count == 0;
        klein.Visibility = letzter && klein.Text != "" ? Visibility.Visible : Visibility.Collapsed; knoepfe.Visibility = letzter && knoepfe.Children.Count > 0 ? Visibility.Hidden : Visibility.Collapsed; zeichen.Visibility = Visibility.Hidden; }
    // Der ganze Text steht da. Kurz gesperrt, damit ein Doppelklick nichts überspringt
    void Fertig() { gezeigt = voll.Length; halt = 0; ganz = true; sperre = Sperre; wipp = 0; ruhe = 4 + (voll.Length + klein.Text.Length) / 12.0 + laenger; da.Text = voll; noch.Text = ""; if (teile.Count > 0) return; if (knoepfe.Children.Count > 0) knoepfe.Visibility = Visibility.Visible; if (amEnde != null) { var a = amEnde; amEnde = null; a(); } }
    // Klick auf die Blase oder auf Onno, Leertaste, Enter: erst alles zeigen, dann weiter. Falsch heißt, er sagt gerade gar nichts
    public bool Klick() { if (voll == "") return false; if (!ganz) Fertig(); else if (sperre <= 0) Weiter(); return true; }
    void Weiter() { if (teile.Count > 0) { /* gleiche Größe behalten, damit beim Blättern nichts springt */ blase.MinWidth = blase.ActualWidth; blase.MinHeight = blase.ActualHeight; Zeig(); return; } var f = danach; Leer(); zu = Blendzeit; zeichen.Visibility = Visibility.Hidden; Blende(0); if (f != null) f(); if (V.Akt == "abflug") { spaeter.Clear(); return; } if (voll == "" && spaeter.Count > 0) { var a = spaeter[0]; spaeter.RemoveAt(0); a(); } }
    // Darf gleich etwas Neues kommen? Sonst ist es dran, sobald das Offene gelesen ist. Wer selbst einen Knopf drückt, blättert damit weiter
    public bool Frei(Action neu, bool vonSelbst) {
        if (voll == "") return true; if (!vonSelbst && ganz && sperre <= 0 && spaeter.Count == 0 && teile.Count == 0 && (danach == null || nebenbei)) return true;
        if (spaeter.Count > 1) spaeter.RemoveAt(1); spaeter.Add(neu); if (!vonSelbst) Klick(); return false; }
    void Leer() { voll = ""; ganz = false; danach = amEnde = null; teile.Clear(); V.Redet = false; B.Blase = false; }
    public void Still() { Leer(); spaeter.Clear(); zu = 0; huelle.Visibility = Visibility.Collapsed; }
    void Tippe(double dt) {
        if (halt > 0) { halt -= dt; return; } int alt = (int)gezeigt; gezeigt = Math.Min(voll.Length, gezeigt + dt * schnell);
        for (int i = alt; i < (int)gezeigt; i++) { char c = voll[i]; if (i > 0 && luft.Remove(i)) { halt = .5; gezeigt = i; break; } if (Silbe != null && "aeiouäöüyAEIOUÄÖÜ".IndexOf(c) >= 0) Silbe(c); if ((c == '.' || c == '!' || c == '?' || c == '…' || c == ':') && i + 1 < voll.Length) { halt = c == '…' ? .5 : .26; gezeigt = i + 1; break; } if (c == ',') halt = .1; }
        if (gezeigt >= voll.Length) Fertig(); else if (!Fenster.Sparen || (Fenster.BildNr & 1) == 0) { da.Text = voll.Substring(0, (int)gezeigt); noch.Text = voll.Substring((int)gezeigt); } }
    public void Takt(double dt) {
        if (zu > 0 && (zu -= dt) <= 0) huelle.Visibility = Visibility.Collapsed;
        if (voll != "") { if (!ganz) Tippe(dt); else { if (sperre > 0) sperre -= dt; Wippe(dt); if (nebenbei && teile.Count == 0 && (Program.Test || !blase.IsMouseOver && !MausDrauf) && (ruhe -= dt) <= 0) Weiter(); } }
        B.Blase = voll != ""; V.Redet = voll != "" && !ganz && halt <= 0; if (V.Versteckt && V.Flusen.Count == 0 && !B.Szene) { Heim(); if (gemalt) { gemalt = false; B.InvalidateVisual(); } return; } gemalt = true; Weiche(dt); B.Weiter(dt); if (B.Szene && !B.Einrichten) Platz(dt); else if (B.Szene) Lege(); B.Neu(); } bool gemalt;
    // Unten rechts: Dreieck heißt, es kommt noch etwas, Kreuz heißt zumachen. Bei Knöpfen braucht es beides nicht
    void Wippe(double dt) { wipp += dt; if (sperre > 0) return; bool weiter = teile.Count > 0 || danach != null || spaeter.Count > 0; zeichen.Data = weiter ? mehr : schluss; zeichen.Fill = weiter ? F.Akzent : grau; zeichen.Visibility = teile.Count == 0 && knoepfe.Children.Count > 0 ? Visibility.Hidden : Visibility.Visible; zeichen.Opacity = Math.Min(1, wipp * 3 - .6); } static readonly Brush grau = F.B("#8597A6");
}

partial class OnnoBuehne { public bool Blase; } // solange er etwas sagt, bleibt er stehen und die anderen halten den Schnabel

partial class Fenster {
    // Bemerkungen am Rande. Alles andere wartet, bis es weggeklickt wird
    static readonly HashSet<string> beilaeufig = new HashSet<string> { "stups", "stups2", "stups3", "stups4", "kraul", "wach", "zurueck", "anprobe", "kauf", "moebel", "umzug", "truhe", "nackt", "laden", "ballon", "luftschaf", "kennich", "witzende", "witzpaket", "entchen", "elise", "leiter", "hoch", "leise", "laut", "faust", "nebelhorn", "gleich", "schnell", "stern0", "stern1", "stern2", "stern3", "lektion" };
    static bool Beilaeufig(string gruppe) { return beilaeufig.Contains(gruppe) || gruppe.StartsWith("an:") || gruppe.StartsWith("instrument:"); }
    void Spruch_(string gruppe, string knopf, Action tu, Action danach, bool vonSelbst) { if (!Spruch.Alle.ContainsKey(gruppe) || tour != null && stube == null) return; /* im Rundgang redet nur der Onno dort, auch wenn der andere schon im Anflug war */ var o = stube ?? onno; if (!o.Frei(() => Spruch_(gruppe, knopf, tu, danach, vonSelbst), vonSelbst)) return; var s = Spruch.Naechster(gruppe); onnoLetzt = Jetzt; KleideAn(o.V); o.Nebenbei = Beilaeufig(gruppe); o.Sag(Fuelle(s.Text), s.Klein, s.Haltung, danach, 0, knopf, tu); }

    // Leertaste und Enter blättern weiter, solange Onno redet. Wo die Leertaste schon etwas tut, bleibt ihm nur Enter
    bool LeertasteBelegt { get { return lied != null || tab == "Studio" || tab == "Looper" || loop.NimmtAuf || loop.Spielt || loop.Wartet; } }
    bool RedeTaste(KeyEventArgs e) {
        if (e.Key != Key.Space && e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || automat != null || Keyboard.FocusedElement is TextBox) return false; var o = stube ?? onno; if (o == null || !o.Spricht) return false;
        if (stube == null && (decke.Visibility == Visibility.Visible || e.Key == Key.Space && LeertasteBelegt)) return false; e.Handled = true; if (!e.IsRepeat) o.Klick(); return true; }

    // Ein Lied beginnt, oder sie spielt richtig drauflos: Dann geht er. Ein paar Töne zwischendurch stören ihn nicht
    int gespielt; double gespieltZeit; void OnnoLauscht() { if (stube != null || !onno.Wartet) { gespielt = 0; return; } gespielt = Jetzt - gespieltZeit < 3 ? gespielt + 1 : 1; gespieltZeit = Jetzt; }
    bool OnnoWeicht(bool sichtbar) { if (!sichtbar || !(laeuft && !vorbeiSicher) && !(gespielt >= 8 && onno.Wartet)) return false; gespielt = 0; OnnoGeh(); return true; }
}
}
