// Der Rahmen vom Studio: Fußleiste, unteres Feld mit den Reitern Noten, Klang und Welle, der Schalter „Song | Live“ und wo die Tasten stehen
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Klavier {
partial class Fenster {
    Border behaltenPlatz /* für „Das behalten!“, erscheint erst nach dem Spielen */, songLive, feldPlatz, feldMitte, feldInhalt, rahmenBlase; StackPanel feldReiter; Grid rahmenGrund, studioFeld; Button feldMehr, studioAnfang, roterKnopf, tempoKnopf, tastenKnopf, soBehalten, mitschreiben, neuerTeilKnopf, feldZurueck; TextBlock restText; TeileLeiste teileLeiste; LiveBild live; UIElement zoomKnoepfe;
    string feldArt; int feldSpur = -1; bool? tastenWahl; bool tastenAuto, oktavAmRand; double klopfZuletzt = -9; readonly List<double> klopfer = new List<double>();
    bool LiveAn { get { return studio != null && studio.Live.An; } }
    static double Ziel { get { return Daumen.Hat ? 44 : 38; } } // Fingerziele nie unter 44

    // ---------- Fußleiste ----------
    UIElement StudioLeiste() {
        songLive = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        studioSpiel = Ui.Knopf("ph-play-fill", "Abspielen", StudioSpiel, true); studioSpiel.ToolTip = Tipp("Geht auch mit der Leertaste");
        Func<string, string, Action, Button> k = (z, t, a) => { var b = Ui.Knopf(z, null, a); b.ToolTip = Tipp(t); b.Margin = new Thickness(8, 0, 0, 0); return b; };
        studioAnfang = k("st-anfang", "Zum Anfang", () => { studio.Springe(studio.BereichBis > studio.BereichVon ? studio.BereichVon : 0); strahl.Ab = 0; strahl.Halte(); }); studioKreis = k("ph-repeat-bold", "", () => { studio.SetzeKreis(!studio.Kreis); StudioStand(); });
        soBehalten = Ui.Knopf("ph-check-bold", "So behalten", SoBehalten); soBehalten.ToolTip = Tipp("Macht aus dem, was gerade klingt, einen neuen Teil"); restText = Ui.Text("", 12, F.Text2); restText.VerticalAlignment = VerticalAlignment.Center; mitschreiben = Ui.Knopf("st-stift", "Mitschreiben", Mitschreiben); mitschreiben.ToolTip = Tipp("Schreibt einen neuen Song mit, während du spielst. Der alte bleibt"); foreach (var b in new[] { soBehalten, mitschreiben }) b.Margin = new Thickness(8, 0, 0, 0);
        roterKnopf = k("ph-record-fill", "Aufnehmen, auf die gewählte Spur (F9)", RoterKnopf); roterKnopf.Foreground = F.Pinsel(cRot); roterKnopf.MouseRightButtonUp += (s, e) => { e.Handled = true; EinspielenZeigen(); };
        studioTempoText = Ui.Text("", 14); studioTempoText.VerticalAlignment = VerticalAlignment.Center; studioTempo = new Slider { Minimum = 60, Maximum = Studio.MaxBpm, Value = 104, Width = 190, VerticalAlignment = VerticalAlignment.Center }; studioTempo.ValueChanged += (s, e) => TempoGezogen(); studioTempo.PreviewMouseLeftButtonUp += (s, e) => tempoErst = true; studioTempo.LostMouseCapture += (s, e) => tempoErst = true;
        tempoKnopf = Ui.Knopf(Ui.Reihe(Ui.Zeichen("ph-metronome-fill", 16, F.Text2), Ui.Rand(studioTempoText, 7, 0, 0, 0)), TempoZeigen); tempoKnopf.ToolTip = Tipp("Schneller, langsamer oder den Takt klopfen"); tempoKnopf.Margin = new Thickness(8, 0, 0, 0);
        var r = Ui.Reihe(songLive, studioSpiel, studioAnfang, studioKreis, soBehalten, mitschreiben, roterKnopf, tempoKnopf, PasstKnopf(), behaltenPlatz = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        // Wo nur ein Zeichen steht, sagt ein langer Druck (oder die rechte Maustaste), was es tut
        foreach (var b0 in new[] { studioAnfang, studioKreis, soBehalten, mitschreiben, tempoKnopf, passtKnopf }) { var b = b0; b.MouseRightButtonUp += (s, e) => { var t = b.ToolTip as TextBlock; if (t == null) return; e.Handled = true; BlaseZeigen(b, Ui.Text(Spr.Roh(t.Text), 14)); }; }
        r.Visibility = Visibility.Collapsed; return r; }
    // Rechts in der Fußleiste: die Tasten herbeiholen
    UIElement TastenKnopf() { tastenKnopf = Ui.Knopf("ph-piano-keys-fill", null, () => { tastenWahl = tasten.Visibility != Visibility.Visible; StudioTasten(); FussPassen(); }); tastenKnopf.Margin = new Thickness(0, 0, 10, 0); tastenKnopf.Visibility = Visibility.Collapsed; return tastenKnopf; }
    // Größen und was gerade dasteht. Unter 1060 Breite nur Zeichen, der Hinweis sagt den Rest
    void FussMass() {
        if (studioSpiel == null || studio == null) return; double z = Ziel; bool l = LiveAn; bool wort = ActualWidth >= 960; Action<Button, string, string> k = (b, zeichen, t) => { if (b != soBehalten && schmal) t = null; if (b == soBehalten && !wort) t = null; Ui.Beschrifte(b, zeichen, t); b.Height = z; b.FontSize = 14; b.Width = t == null ? z : double.NaN; b.Padding = t == null ? new Thickness(0) : new Thickness(12, 0, 14, 0); };
        k(studioAnfang, "st-anfang", null); k(studioKreis, "ph-repeat-bold", null); k(roterKnopf, "ph-record-fill", null); k(soBehalten, "ph-check-bold", "So behalten"); k(tastenKnopf, "ph-piano-keys-fill", null); k(passtKnopf, "ph-magnet-fill", "Passt immer"); passtKnopf.Margin = new Thickness(8, 0, 0, 0); studioSpiel.Height = z; studioSpiel.Width = schmal ? z + 10 : 128; studioSpiel.Padding = new Thickness(0); tempoKnopf.Height = z; tempoKnopf.Padding = new Thickness(schmal ? 9 : 12, 0, schmal ? 10 : 14, 0);
        mitschreiben.Height = z; mitschreiben.Padding = new Thickness(wort ? 12 : 9, 0, wort ? 14 : 10, 0); mitschreiben.Content = Ui.Reihe(Ui.Zeichen("st-stift", 17, mitschreiben.Foreground), Ui.Rand(Ui.Text(wort ? "Mitschreiben" : "", 14, mitschreiben.Foreground), wort ? 8 : 0, 0, 0, 0), Los(restText)); restText.Margin = new Thickness(8, 0, 0, 0);
        studioAnfang.Visibility = studioKreis.Visibility = l ? Visibility.Collapsed : Visibility.Visible; soBehalten.Visibility = mitschreiben.Visibility = l ? Visibility.Visible : Visibility.Collapsed;
        songLive.Child = Ui.Wahl(new[] { new[] { "song", "Song" }, new[] { "live", "Live" } }, () => LiveAn ? "live" : "song", x => Umschalten(x == "live")); if (Daumen.Hat) ((Border)songLive.Child).Padding = new Thickness(0); foreach (var b in ((StackPanel)((Border)songLive.Child).Child).Children.OfType<Button>()) { b.Height = Daumen.Hat ? 44 : z - 6; b.FontSize = 14; b.Padding = new Thickness(schmal ? 10 : 14, 0, schmal ? 10 : 14, 0); b.ToolTip = Tipp("Song: das Programm spielt ihn vor. Live: du spielst ihn selbst (Tabulator)"); } TempoText(); LiveStand(); }
    static T Los<T>(T e) where T : FrameworkElement { var p = e.Parent as Panel; if (p != null) p.Children.Remove(e); var b = e.Parent as Decorator; if (b != null) b.Child = null; return e; }
    void TempoText() { studioTempoText.Text = Math.Round(studio.Bpm).ToString(); }
    void TempoZeigen() {
        if (rahmenBlase != null) { BlaseZu(); return; } var tap = Ui.Knopf("button-finger", "Takt klopfen", TempoKlopfen); tap.Height = 44; tap.FontSize = 15; tap.ToolTip = Tipp("Klopf viermal im Takt"); var m = new CheckBox { Content = Spr.T("Metronom beim Aufnehmen"), IsChecked = studio.Metronom, FontSize = 14, Margin = new Thickness(2, 12, 0, 2) }; m.Click += (o, e) => studio.Metronom = m.IsChecked == true;
        Func<string, int, Button> eins = (z, d) => { var b = Ui.Knopf(z, null, () => { tempoErst = true; studioTempo.Value = Math.Round(studio.Bpm) + d; tempoErst = true; }); b.Width = b.Height = Ziel; b.Background = Brushes.Transparent; return b; }; BlaseZeigen(tempoKnopf, Ui.Spalte(Ui.Reihe(eins("ph-minus-bold", -1), Los(studioTempo), eins("ph-plus-bold", 1)), Ui.Rand(tap, 0, 8, 0, 0), m)); }
    // Ab dem zweiten Schlag zählt der Durchschnitt, nach zwei Sekunden Pause fängt es neu an
    void TempoKlopfen() { double t = Jetzt; if (t - klopfZuletzt > 2) { klopfer.Clear(); tempoErst = true; } klopfZuletzt = t; klopfer.Add(t); if (klopfer.Count > 9) klopfer.RemoveAt(0); if (klopfer.Count < 2) return; studioTempo.Value = Math.Max(60, Math.Min(Studio.MaxBpm, 60 * (klopfer.Count - 1) / (t - klopfer[0]))); }
    // Eine kleine Blase über einem Knopf der Fußleiste. Ein Klick daneben oder Esc macht sie zu
    void BlaseZeigen(FrameworkElement ueber, UIElement e) {
        BlaseZu(); var alles = (Grid)Content; var p = ueber.TranslatePoint(new Point(0, 0), alles); rahmenBlase = new Border { Child = e, Background = F.B("#22364A"), BorderBrush = F.B("#4A657E"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }; rahmenBlase.Measure(new Size(999, 999)); rahmenBlase.Margin = new Thickness(Math.Max(8, Math.Min(alles.ActualWidth - rahmenBlase.DesiredSize.Width - 8, p.X)), 0, 0, alles.ActualHeight - p.Y + 6); if (alles.RowDefinitions.Count > 1) Grid.SetRowSpan(rahmenBlase, 99); alles.Children.Add(rahmenBlase);
        if (!blaseHoert) { blaseHoert = true; PreviewMouseDown += (s, a) => { if (rahmenBlase == null) return; var o = a.OriginalSource as DependencyObject; while (o != null && o != rahmenBlase && o != tempoKnopf) o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); if (o == null) BlaseZu(); }; } }
    bool blaseHoert; void BlaseZu() { if (rahmenBlase == null) return; rahmenBlase.Child = null; ((Grid)Content).Children.Remove(rahmenBlase); rahmenBlase = null; }

    // ---------- Wo die Tasten stehen ----------
    // Sie kommen von selbst, wo man sie braucht. Wer sie wegklickt oder holt, behält recht, bis der nächste Anlass kommt
    bool TastenAuto { get { return passtAn || studio != null && studio.Dazu != null || kasten == "selber" || kasten == "einspielen"; } }
    void StudioTasten() {
        if (double.IsNaN(tasten.Height)) return; bool st = tab == "Studio", auto = TastenAuto; if (auto != tastenAuto) { tastenAuto = auto; tastenWahl = null; } bool da = !st || (tastenWahl ?? auto); tasten.Visibility = da ? Visibility.Visible : Visibility.Collapsed; namenBox.Visibility = st ? Visibility.Collapsed : Visibility.Visible; if (tastenKnopf != null) { tastenKnopf.Visibility = st ? Visibility.Visible : Visibility.Collapsed; tastenKnopf.Background = da ? F.Text : F.Hoch; tastenKnopf.Foreground = da ? F.Dunkel : F.Text; tastenKnopf.ToolTip = Tipp(da ? "Tasten wegräumen" : "Tasten zum Mitspielen"); }
        OktavOrt(st && schmal); OktavMass(); oktavLeiste.Visibility = da ? Visibility.Visible : Visibility.Collapsed; if (st) FussMass(); if (!st) BlaseZu(); double u = da ? tasten.Height : 0; hinweis.Margin = new Thickness(0, 0, 0, u + 76); if (onno.UnterRand != u) { onno.UnterRand = u; onno.Lege(); } FeldHoehe(); }
    void OktavMass() { bool rand = oktavAmRand, fi = Daumen.Hat && tab == "Studio"; if (oktavLeiste == null) return; foreach (var b in ((Panel)oktavLeiste).Children.OfType<Button>()) { b.Width = rand || fi ? 44 : 32; b.Height = fi ? 44 : rand ? 40 : 32; } oktave.Width = rand ? 58 : 86; oktave.FontSize = rand ? 11 : 14; oktave.Margin = new Thickness(0, !rand ? 0 : fi ? 1 : 4, 0, !rand ? 0 : fi ? 1 : 4); }
    void OktavOrt(bool rand) {
        if (rand == oktavAmRand || oktavLeiste == null || klavierPlatz == null) return; oktavAmRand = rand; var p = (StackPanel)oktavLeiste; var k = p.Children.OfType<Button>().ToList(); if (!rand) k.Reverse(); /* am Rand steht das Plus oben */ p.Children.Clear(); p.Orientation = rand ? Orientation.Vertical : Orientation.Horizontal; if (!rand) { p.Children.Add(k[0]); p.Children.Add(oktave); p.Children.Add(k[1]); }
        if (rand) { p.Children.Clear(); p.Children.Add(k[1]); p.Children.Add(oktave); p.Children.Add(k[0]); } p.VerticalAlignment = VerticalAlignment.Center; Los(p); if (rand) { p.Margin = new Thickness(4, 0, 4, 0); Grid.SetColumn(p, 0); klavierPlatz.Children.Add(p); } else { p.Margin = new Thickness(0); ((Panel)fussRechts).Children.Insert(1, p); } }

    // ---------- Song und Live ----------
    void Umschalten(bool an) {
        if (studio == null || tab != "Studio" || an == LiveAn) return; if (studio.NimmtAuf || studio.Dazu != null) { FussMass(); Hinweis("ph-record-fill", "Mach erst die Aufnahme fertig.", cGelb); return; } BlaseZu(); AkkordZu(); if (an) { FeldZu(); strahl.Waehle(null); } studio.Live.An = an; liveHolt = false; if (an && kasten == "fertig") { } LiveSicht(true); StudioStand(); }
    readonly List<UIElement> nurSong = new List<UIElement>(); bool liveHolt; // In Live ist der Bausteinkasten eingeklappt. Eine leere Kachel holt ihn zurück
    void LiveSicht(bool bewegt) {
        if (live == null) return; bool l = LiveAn; FussMass(); StudioBreite(); var lv = l ? Visibility.Visible : Visibility.Collapsed; live.Visibility = lv; foreach (var b in nurSong) b.Visibility = l ? Visibility.Collapsed : Visibility.Visible; strahl.Visibility = lichter.Visibility = teileLeiste.Visibility = studioUeber.Visibility = l ? Visibility.Hidden : Visibility.Visible; if (zoomKnoepfe != null) zoomKnoepfe.Visibility = l ? Visibility.Collapsed : Visibility.Visible; StudioLeerZeigen(); NeuerTeilStand(); FeldHoehe(); FussPassen(); if (l) { live.Wahl = strahl.SpurWahl; live.Neu(); if (bewegt && Bewegung) live.Schieb(); } }
    internal static bool Bewegung { get { return SystemParameters.ClientAreaAnimation && !Program.Test; } }
    void LiveStand() { if (studio == null || restText == null || !LiveAn) return; var v = studio.Live; var t = Spr.F(schmal ? "{0}" : "noch {0} Takte", v.RestTakte); if (restText.Text != t) restText.Text = t; restText.Visibility = v.Schreibt ? Visibility.Visible : Visibility.Collapsed; mitschreiben.Background = v.Schreibt ? F.Pinsel(cRot) : F.Hoch; restText.Foreground = v.Schreibt ? F.Dunkel : F.Text2; }

    // ---------- Das untere Feld ----------
    // Es liegt über der Seite und nimmt ihr unten Platz weg. In niedrigen Fenstern deckt es sie ganz zu
    void FeldPlatz(Grid g, DockPanel r) {
        rahmenGrund = g; feldReiter = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; feldMitte = new Border(); feldInhalt = new Border(); feldZurueck = LeistenKnopf("ph-arrow-counter-clockwise-bold", "Rückgängig (Strg+Z)", () => StudioZurueck(false)); var zu = LeistenKnopf("ph-x-bold", "Zumachen (Esc)", FeldZu); var kopf = new DockPanel { Margin = new Thickness(0, 0, 0, 6), Height = Daumen.Hat ? 46 : 36 }; DockPanel.SetDock(feldReiter, Dock.Left); DockPanel.SetDock(zu, Dock.Right); DockPanel.SetDock(feldZurueck, Dock.Right); kopf.Children.Add(feldReiter); kopf.Children.Add(zu); kopf.Children.Add(feldZurueck); feldMehr = LeistenKnopf("fe-mehr", "Alles, was mit dem Baustein geht", () => { var b = strahl.Gewaehlt; if (b != null) BlockMenue(b, b.Start + Math.Round(b.Lang / 2), feldMehr, new Point(0, 36)); }); DockPanel.SetDock(feldMehr, Dock.Right); kopf.Children.Add(feldMehr); kopf.Children.Add(feldMitte); DockPanel.SetDock(kopf, Dock.Top);
        var d = new DockPanel(); d.Children.Add(kopf); d.Children.Add(feldInhalt); feldPlatz = notenPlatz = new Border { Child = d, Margin = new Thickness(0, 0, 0, 4), Background = F.B("#152536"), CornerRadius = new CornerRadius(14), Padding = new Thickness(8, 6, 8, 6), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Bottom }; Panel.SetZIndex(feldPlatz, 5); Grid.SetColumn(feldPlatz, 1); g.Children.Add(feldPlatz); notenIn = r; g.SizeChanged += (s, e) => FeldHoehe(); }
    double FeldSoll(double h) { return feldArt == "klang" ? Math.Min(h, KlangHoehe) : Math.Max(150, Math.Min(340, tasten.Visibility == Visibility.Visible ? Math.Max(230, h * .5) : h * .47)); }
    bool feldDeckt; void FeldHoehe() {
        if (feldPlatz == null || rahmenGrund == null) return; double h = rahmenGrund.ActualHeight; bool auf = feldArt != null; if (h <= 0) return; double soll = FeldSoll(h); feldDeckt = auf && ActualHeight < 640 && h - soll < 230; if (feldDeckt) soll = h - 4; bool tast = tasten.Visibility == Visibility.Visible; Grid.SetColumn(feldPlatz, feldDeckt ? 0 : 1); Grid.SetColumnSpan(feldPlatz, feldDeckt ? 2 : 1); feldZurueck.Visibility = feldDeckt ? Visibility.Visible : Visibility.Collapsed; feldPlatz.Height = Math.Max(60, soll); if (auf) FeldWer(); notenIn.Margin = new Thickness(0, 0, 0, auf && !feldDeckt ? soll + 10 : 0);
        strahl.Mindest = Daumen.Hat || tast ? 44 : auf ? 11 : 22; double platz = h - soll - 10 - 46 - TeileLeiste.Hoch - 4 - Zeitstrahl.Lineal - Zeitstrahl.Akkordzeile - Zeitstrahl.Unten; strahl.Nur = auf && (tast || platz < studio.Spuren.Count * 15) ? feldSpur : -1; }
    void NotenHoehe() { FeldHoehe(); }
    void FeldZeigen(string art, int spur) {
        if (feldPlatz == null) return; bool neu = feldArt != art || feldSpur != spur; if (feldArt == "noten" && art != "noten") NotenRaus(); feldArt = art; feldSpur = spur; feldPlatz.Visibility = Visibility.Visible; if (strahl.SpurWahl != spur) { strahl.SpurWahl = spur; strahl.InvalidateVisual(); } if (neu || art != "noten") FeldMalen(); if (blockLeiste != null) { studioUeber.Children.Remove(blockLeiste); blockLeiste = null; } FeldBlock(); RotZeigen(); FeldHoehe(); StudioLeerZeigen(); strahl.ZeigeSpur(spur); }
    void FeldZu() { if (feldArt == null) return; if (feldArt == "noten") NotenRaus(); feldArt = null; feldSpur = -1; if (feldPlatz == null) return; feldMitte.Child = feldInhalt.Child = null; feldPlatz.Visibility = Visibility.Collapsed; RotZeigen(); FeldHoehe(); StudioLeerZeigen(); if (strahl.Gewaehlt != null) BlockZeigen(strahl.Gewaehlt); }
    // Bei offenen Noten steht „Dazuspielen“ im Kopf, zwei rote Knöpfe wären einer zu viel. Der Platz bleibt frei, damit nichts springt
    void RotZeigen() { roterKnopf.Visibility = feldArt == "noten" && studio.Dazu == null && !studio.NimmtAuf ? Visibility.Hidden : Visibility.Visible; }
    void FeldMalen() {
        feldReiter.Children.Clear(); bool wort = ActualWidth >= 960; foreach (var x in new[] { new[] { "noten", "Noten", "ph-music-notes-fill" }, new[] { "klang", "Klang", "ph-equalizer-fill" }, new[] { "welle", "Welle", "ph-wave-sine-bold" } }) { var a = x[0]; bool ja = a == feldArt, geht = ja || a == "klang" || FeldBaustein(a) != null; if (!geht && a == "welle") continue; var b = Ui.Knopf(x[2], !wort && !ja ? null : x[1], () => FeldReiter(a)); b.Height = Daumen.Hat ? 44 : 34; b.MinWidth = b.Height; b.FontSize = 14; b.Padding = new Thickness(!wort && !ja ? 0 : 11, 0, !wort && !ja ? 0 : 13, 0); b.Margin = new Thickness(0, 0, 4, 0); b.Tag = new CornerRadius(10); b.Background = ja ? F.Text : F.Hoch; b.Foreground = ja ? F.Dunkel : F.Text; b.Opacity = geht ? 1 : .4; if (!wort) b.ToolTip = Tipp(x[1]); feldReiter.Children.Add(b); } FeldWer();
        if (feldArt == "klang") { feldMitte.Child = KlangKopf(feldSpur); feldInhalt.Child = KlangTeil(feldSpur); } else if (feldArt == "welle") { feldMitte.Child = WelleKopf(); feldInhalt.Child = WelleTeil(); } }
    // Die Leiste am Baustein würde Takte und Akkorde verdecken. Ist das Feld offen, steckt alles hinter den drei Punkten im Kopf
    void FeldBlock() { if (feldMehr != null) feldMehr.Visibility = feldArt != "klang" && strahl.Gewaehlt != null && strahl.Auswahl.Count < 2 ? Visibility.Visible : Visibility.Collapsed; }
    // Deckt das Feld die Spuren zu, sagt der Kopf, wo man ist: Bild, Spur und Teil
    Border feldWer; void FeldWer() {
        if (feldWer == null) feldWer = new Border { VerticalAlignment = VerticalAlignment.Center }; if (feldWer.Parent != feldReiter) { Los(feldWer); feldReiter.Children.Add(feldWer); } bool da = feldDeckt && feldArt != "klang" && feldSpur >= 0 && feldSpur < studio.Spuren.Count; feldWer.Visibility = da ? Visibility.Visible : Visibility.Collapsed; if (!da) return; var i = SpurInstrument(feldSpur); var g = strahl.Gewaehlt; var t = g == null ? null : teileLeiste.Teile().FirstOrDefault(x => g.Start >= x.Start && g.Start < x.Ende); var na = studio.Spuren[feldSpur].Name ?? (i == null ? null : Anzeige.Von(i)) ?? Spr.F("Spur {0}", feldSpur + 1); var tx = Ui.Fett(Spr.Roh(na + (t == null ? "" : " · " + TeileLeiste.Titel(t))), 13.5); tx.TextWrapping = TextWrapping.NoWrap; tx.TextTrimming = TextTrimming.CharacterEllipsis; tx.MaxWidth = 170; tx.VerticalAlignment = VerticalAlignment.Center;
        feldWer.Child = Ui.Reihe(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(8), Background = F.Pinsel(i == null ? F.C("#2C4358") : g != null ? StudioPakete.Farbe(g.M, i) : F.Gruppe(i.Gruppe)), Child = Ui.Zeichen(i == null ? "ph-plus-bold" : i.Symbol, 19, F.Dunkel) }, Ui.Rand(tx, 8, 0, 0, 0)); feldWer.Margin = new Thickness(8, 0, 4, 0); }
    // Der Baustein, um den es in einem Reiter geht: der gewählte, sonst der nächste passende auf der Spur
    Baustein FeldBaustein(string art) { Func<Baustein, bool> passt = b => art == "noten" ? Studio.Aenderbar(b) : b.M.IstKlang; var g = strahl.Gewaehlt; if (g != null && (feldSpur < 0 || g.Spur == feldSpur) && passt(g)) return g; double p = Strichstelle; return studio.Bausteine.Where(b => b.Spur == feldSpur && passt(b)).OrderBy(b => b.Start <= p && b.Ende > p ? 0 : 1).ThenBy(b => Math.Abs(b.Start - p)).FirstOrDefault(); }
    void FeldReiter(string a) {
        if (a == feldArt) return; if (a == "klang") { FeldZeigen("klang", feldSpur); return; } var b = FeldBaustein(a); if (b == null) { Hinweis(a == "noten" ? "ph-music-notes-fill" : "ph-wave-sine-bold", a == "noten" ? "Auf dieser Spur liegt noch nichts mit Tönen." : "Auf dieser Spur liegt keine Aufnahme.", cGelb); return; } if (strahl.Gewaehlt != b) strahl.Waehle(b); if (a == "noten") NotenZeigen(b); else FeldZeigen("welle", b.Spur); }
    // Ein anderer Baustein ist gewählt: Klang und Welle gehen mit
    void FeldFolgt(Baustein b) { if (b == null || feldArt == null || feldArt == "noten" || strahl.Zieht) return; if (feldArt == "welle" && !b.M.IstKlang) { FeldZeigen("klang", b.Spur); return; } if (feldArt == "welle" || feldSpur != b.Spur) { feldSpur = -9; FeldZeigen(feldArt, b.Spur); } }

    void KlangNeu() { if (feldArt == "klang") FeldMalen(); }
    // Auf den Namen: Spur wählen, auch für Tasten und roten Knopf. Aufs Bild oder noch einmal: unten geht ihr Klang auf
    void SpurKopf(int n) { if (strahl.AufBild || strahl.SpurWahl == n || feldArt != null) { SpurZeigen(n); return; } strahl.Waehle(null); strahl.SpurWahl = n; strahl.InvalidateVisual(); SpurAufTasten(n); }

    // ---------- Alles zusammen ----------
    bool fingerHoert; void FeldBauen(Grid feld) {
#if !NETZ
        if (!fingerHoert) { fingerHoert = true; PreviewTouchDown += (s, e) => Daumen.Hat = true; }
#endif
        double oben = TeileLeiste.Hoch + 4; foreach (var e in new FrameworkElement[] { strahl, lichter = new StudioLichter(studio, strahl), studioUeber }) { e.Margin = new Thickness(0, oben, 0, 0); feld.Children.Add(e); } teileLeiste = new TeileLeiste(studio, strahl) { Height = TeileLeiste.Hoch, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(strahl.Kopf, 0, 0, 0), Wahl = teileLeiste == null ? -1 : teileLeiste.Wahl }; feld.Children.Add(teileLeiste); live = new LiveBild(studio, strahl) { Visibility = Visibility.Collapsed }; feld.Children.Add(live); TuerenBauen(feld); neuerTeilKnopf = Ui.Knopf("", NeuerTeil); neuerTeilKnopf.HorizontalAlignment = HorizontalAlignment.Left; neuerTeilKnopf.VerticalAlignment = VerticalAlignment.Top; feld.Children.Add(neuerTeilKnopf); TeileAnbinden(); }
    void RahmenNeu() { if (teileLeiste == null) return; if (feldSpur >= studio.Spuren.Count) FeldZu(); if (teileLeiste.Wahl >= teileLeiste.Teile().Count) teileLeiste.Wahl = -1; teileLeiste.InvalidateVisual(); live.Neu(); NeuerTeilStand(); StudioLeerZeigen(); FeldHoehe(); }
    // Der erste Finger auf dem Bildschirm: Leisten und Knöpfe wachsen auf 44, sobald er wieder weg ist
    bool fingerStand = Daumen.Hat; void FingerNeu() { ZeigeStudio(); StudioTasten(); FussPassen(); }
    int teilLief = -1; bool schwebte; void RahmenTakt() { if (live == null) return; int ts = LiveAn && tasten.Visibility == Visibility.Visible ? strahl.SpurWahl : -1; if (strahl.TastenSpur != ts) { strahl.TastenSpur = ts; strahl.InvalidateVisual(); } bool fi = Daumen.Hat; if (fi != fingerStand && Mouse.LeftButton != MouseButtonState.Pressed && !live.Haelt) { fingerStand = fi; FingerNeu(); return; } if (LiveAn) { live.Takt(); LiveStand(); return; } int t = teileLeiste.Laeuft(); if (t != teilLief) { teilLief = t; teileLeiste.InvalidateVisual(); NeuerTeilStand(); } if (strahl.Schwebend != schwebte) { schwebte = strahl.Schwebend; StudioLeerZeigen(); } }
    // Tabulator wechselt zwischen Song und Live. In Live wandern die Pfeile über die Kacheln, im Song geht Strg+Pfeil von Teil zu Teil
    bool RahmenTaste(KeyEventArgs e) {
        var m = Keyboard.Modifiers; if (e.Key == Key.Escape && m == ModifierKeys.None) { if (rahmenBlase != null) { BlaseZu(); return true; } if (feldArt != null) { FeldZu(); return true; } return false; } if (e.Key == Key.Tab && m == ModifierKeys.None) { if (!e.IsRepeat) Umschalten(!LiveAn); return true; } if (e.Key == Key.F9 && m == ModifierKeys.None) { if (!e.IsRepeat) RoterKnopf(); return true; } if (e.Key == Key.Enter && m == ModifierKeys.Control) { if (!e.IsRepeat) NeuerTeil(); return true; }
        return LiveAn ? live.Taste(e.Key, m) : teileLeiste.Taste(e.Key, m); }

    // ---------- Der rote Knopf ----------
    void EinspielenZeigen() { if (studio.NimmtAuf) return; if (LiveAn) liveHolt = true; kasten = "einspielen"; StudioLinksZeigen(); }
    void RoterKnopf() {
        if (studio == null || tab != "Studio") return; if (studio.NimmtAuf) { studio.AufnahmeFertig(); StudioLinksZeigen(); StudioStand(); return; } if (studio.Dazu != null) { studio.Halt(); DazuTakt(); return; } if (feldArt == "noten" && notenVon != null) { DazuStart(notenVon); return; }
        int n = strahl.SpurWahl; var bs = n < 0 ? null : studio.Bausteine.FirstOrDefault(b => b.Spur == n); if (bs != null && bs.M.IstKlang) { MikroZeigen(); return; } SpurAufTasten(n); if (LiveAn) { if (liveAuf = studio.Live.NimmAuf(aktuell, Math.Max(0, n))) { } else { Hinweis("ph-record-fill", studio.TeilGrund ?? Spr.T("Das ging gerade nicht."), cGelb); return; } } else studio.NimmAuf(aktuell, Math.Floor(studio.Anfang / 4) * 4, AufnahmeTakte); strahl.Waehle(null); if (n >= 0) strahl.SpurWahl = n; tastenWahl = true; StudioTasten(); StudioStand(); strahl.InvalidateVisual(); }
    // Wiederholt sich gerade ein Teil, wird genau der gefüllt
    int AufnahmeTakte { get { double l = studio.BereichBis - studio.BereichVon; return l >= 4 ? Math.Max(1, Math.Min(16, (int)Math.Round(l / 4))) : aufTakte; } }
    // Die Tasten bekommen den Klang der Spur. Gewechselt wird nur über den Spurkopf
    void SpurAufTasten(int n) { if (n < 0 || n >= studio.Spuren.Count) return; var i = SpurInstrument(n); if (i != null && !i.Fehlt && i != aktuell && i.Datei != null) Waehle(i, false); }
    Instrument SpurInstrument(int n) { var sp = studio.Spuren[n]; var b = studio.Bausteine.Where(x => x.Spur == n).OrderBy(x => x.Start).FirstOrDefault(); return b != null ? studio.Klingt(b) : sp.Mit ?? sp.Set; }
}
}
