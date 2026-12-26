// Spieler: Noten und fallende Balken, Üben, Mitspielen, Anhören, Abschnitte in der Schleife. Auch die Übungen der Seite Lernen laufen hier.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Wie eine Übung den Spieler benutzt. Ohne Vorgabe ist es ein gewöhnlicher Song.
class Vorgabe {
    public string Titel, Text, Modus = "ueben", Hand = "b"; public bool Noten = true, Balken, Licht, Metronom, EgalTon, Frei, Namen, Offen; public double Tempo = 1, Toleranz = .3; public Action Zurueck, Weiter; public Action<double, int> Fertig; public int[] Skala; public string[] Akkorde; // Offen: alle Schalter wie im Song.  Fertig: Anteil richtig, Fehler
}
// Schmaler Balken: wo im Lied man ist. Anklicken springt dorthin.
class Verlauf : FrameworkElement {
    public Lied Lied; public double T, Von, Bis; public Action<double> Springe; public Verlauf() { Height = 18; Cursor = Cursors.Hand; }
    protected override void OnRender(DrawingContext d) { double w = ActualWidth; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, 18)); d.DrawRoundedRectangle(F.Hoch, null, new Rect(0, 6, w, 6), 3, 3); if (Lied == null || Lied.Ende <= 0) return; Func<double, double> x = t => Math.Max(0, Math.Min(1, t / Lied.Ende)) * w; if (Bis > Von) d.DrawRoundedRectangle(F.B("#7A5A2C"), null, new Rect(x(Von), 6, Math.Max(3, x(Bis) - x(Von)), 6), 3, 3); double a = Bis > Von ? x(Von) : 0; d.DrawRoundedRectangle(F.Akzent, null, new Rect(a, 6, Math.Max(0, x(T) - a), 6), 3, 3); d.DrawEllipse(F.Text, null, new Point(Math.Max(5, Math.Min(w - 5, x(T))), 9), 5, 5); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { CaptureMouse(); Setze(e); } protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) Setze(e); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); }
    void Setze(MouseEventArgs e) { if (Lied != null && Springe != null) Springe(Math.Max(0, Math.Min(1, e.GetPosition(this).X / ActualWidth)) * Lied.Ende); }
}
partial class Fenster {
    Lied lied, gemerkt, gemerktLang; Vorgabe vorgabe; bool laeuft, fertig; double T, start; long letzte; int fehler, klick; string modus = "ueben", hand = "r"; double tempoSong = .8; Button startKnopf, vonVorn; TextBlock meldung, abText, tempoZahl; Slider tempoRegler; StackPanel sterne; Grid spieler; Verlauf verlauf; readonly List<Note> klingend = new List<Note>(); readonly Stopwatch uhrwerk = Stopwatch.StartNew(); readonly Notenblatt blatt = new Notenblatt();
    int abVon = -1, abLang = 4, sauber, daneben; // Abschnitt: erster Takt (-1 = ganzes Lied), Länge in Takten, Serie der Durchgänge
    bool Fest { get { return vorgabe != null && !vorgabe.Offen; } } bool lang { get { return An("lang", true); } } Lied kurzLied, langLied; bool vorspiel; int patzer; TextBlock[] akkordFelder;
    static bool An(string was, bool sonst) { return Stand.Hat("ansicht:" + was) ? Stand.Hole("ansicht:" + was) == 1 : sonst; }
    bool ZeigNoten { get { return Fest ? vorgabe.Noten : An("noten", true); } } bool ZeigBalken { get { return Fest ? vorgabe.Balken : An("balken", true); } } bool ZeigLicht { get { return patzer >= 2 || (Fest ? KursLicht : An("licht", true)); } } bool Metronom { get { return Fest ? An("klick:" + vorgabe.Modus, vorgabe.Metronom) : An("metronom", false); } } bool Band { get { return Fest || An("band", true); } }

    // Im Kurs ist das Tastenlicht anfangs an und später aus. Wer es umschaltet, stellt es für den jeweiligen Teil des Kurses um
    string LichtWahl { get { return "licht:" + (vorgabe.Licht ? "anfang" : "kurs"); } } bool KursLicht { get { return vorgabe.Modus == "ueben" ? An(LichtWahl, vorgabe.Licht) : vorgabe.Licht; } }
    // Beim ersten Stück ohne Licht Bescheid sagen, sonst sieht es aus wie kaputt
    void OhneLicht() { if (!KursLicht) Einmal("ohnelicht", "ph-piano-keys-fill", "Ab hier ohne Tastenlicht, das kannst du. Der Schalter ist oben links."); }
    void Einmal(string was, string symbol, string text) { if (Stand.Hole("gesagt:" + was) > 0) return; Stand.Setze("gesagt:" + was, 1); Hinweis(symbol, text, F.C("#FFC857")); }
    void KursLichtUm() { Stand.Setze("ansicht:" + LichtWahl, KursLicht ? 0 : 1); patzer = 0; }
    public void Oeffne(string f) { AngebotWeg(); Lied l; try { l = Lied.Lade(f); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Das Lied lässt sich nicht öffnen. {0}", e.Message), F.C("#FF5D6C")); return; } vorgabe = null; songDort = Path.GetFullPath(f); abVon = -1; kurzLied = l; langLied = Uebung.Lang(l); if (langLied != null && lang) l = langLied; lied = l; if (hand != "b" && !l.Noten.Any(n => n.Hand == hand[0])) hand = "b"; if (!Program.Test) Stand.Setze("zuletzt:" + Path.GetFileName(f), (int)(DateTime.Now - new DateTime(2026, 1, 1)).TotalMinutes); ZeigeSpieler(); Passend(f); }
    string modusSong = "ueben", handSong = "r"; void Uebe(Lied l, Vorgabe v) { vorspiel = false; Pause(); if (vorgabe == null) { modusSong = modus; handSong = hand; } vorgabe = v; abVon = -1; lied = l; langLied = null; modus = v.Modus; hand = v.Hand; tempoUebung = tempoUebung0 = v.Tempo; Laden.Topf = 0; ZeigeSpieler(); if (!v.Frei) Passend(""); }
    double tempoUebung = 1, tempoUebung0 = 1; double Tempo { get { return vorgabe != null ? tempoUebung : tempoSong; } set { value = Math.Max(.3, Math.Min(1.3, value)); if (vorgabe != null) tempoUebung = value; else tempoSong = value; if (tempoRegler != null && Math.Abs(tempoRegler.Value - value) > .001) tempoRegler.Value = value; if (tempoZahl != null) tempoZahl.Text = Spr.F("Tempo {0} %", (int)Math.Round(value * 100)); } }
    void SpielerZu() { var v = vorgabe; Stopp(); if (v == null) ZeigeSongs(); else if (v.Zurueck != null) v.Zurueck(); else lernZurueck(); }
    void ZeigeSpieler() {
        lied.FingerAngleichen(); TextLaden(); var textWahl = TextWahl(); bool textOben = ActualWidth > 1200; SetzeOktave(0); klang.Regler(9, 7, 100); foreach (var k in lied.Klaenge) klang.Band(k.Key, k.Value); var v = vorgabe; var g = new DockPanel(); var oben = new DockPanel { Margin = new Thickness(24, 0, 24, klein ? 5 : 10), LastChildFill = true }; DockPanel.SetDock(oben, Dock.Top); g.Children.Add(oben);
        startKnopf = Ui.Knopf("ph-play-fill", "Start", Start, true); startKnopf.MinWidth = 116; vonVorn = Ui.Knopf("ph-arrow-counter-clockwise-bold", null, () => { VorspielAus(); VonVorn(); }); vonVorn.ToolTip = Ui.Text("Von vorn", 13, F.Dunkel); var re = Ui.Reihe(textWahl != null && textOben ? Ui.Rand(textWahl as FrameworkElement, 0, 0, 12, 0) : null, Fest ? null : Abschnittwahl(), v != null && v.Fertig != null ? Ui.Rand(Ui.Knopf("ph-headphones-fill", "Vorspielen", () => { vorspiel = true; modus = "hoeren"; VonVorn(); Start(); }), 0, 0, 8, 0) : null, v != null && v.Weiter != null ? Ui.Rand(Ui.Knopf("Weiter", v.Weiter), 0, 0, 8, 0) : null, startKnopf, Ui.Rand(vonVorn, 8, 0, 0, 0)); DockPanel.SetDock(re, Dock.Right); oben.Children.Add(re);
        var zur = Ui.Knopf("ph-arrow-left-bold", null, SpielerZu); zur.ToolTip = Ui.Text(v == null ? "Alle Songs" : "Zurück", 13, F.Dunkel); meldung = Ui.Text("", 15, F.Text2); meldung.TextWrapping = TextWrapping.NoWrap; meldung.TextTrimming = TextTrimming.CharacterEllipsis; if (Fest) { meldung.TextWrapping = TextWrapping.Wrap; meldung.TextTrimming = TextTrimming.None; meldung.FontSize = klein ? 14 : 16; } sterne = new StackPanel { Orientation = Orientation.Horizontal }; var titel = v != null ? Ui.Fett(v.Titel, klein ? 19 : 22) : SongText(lied, klein ? 19 : 22); titel.TextWrapping = TextWrapping.NoWrap; titel.TextTrimming = TextTrimming.CharacterEllipsis;
        DockPanel.SetDock(zur, Dock.Left); oben.Children.Add(zur); var unter = new DockPanel(); DockPanel.SetDock(sterne, Dock.Left); unter.Children.Add(sterne); unter.Children.Add(meldung); oben.Children.Add(Ui.Rand(Ui.Spalte(titel, unter), 14, 0, 20, 0));
        var zeile = new WrapPanel { Margin = new Thickness(24, 0, 12, 0) }; DockPanel.SetDock(zeile, Dock.Top); g.Children.Add(zeile); Action<FrameworkElement> dazu = e => { e.Margin = new Thickness(0, 0, 10, 6); zeile.Children.Add(e); };
        if (!Fest) {
            dazu(Ui.Wahl(new[] { new[] { "ueben", "Üben" }, new[] { "mitspielen", "Mitspielen" }, new[] { "hoeren", "Anhören" } }, () => modus, x => { modus = x; VonVorn(); }));
            dazu(Ui.Wahl(new[] { new[] { "l", "Links" }, new[] { "r", "Rechts" }, new[] { "b", "Beide" } }, () => hand, x => { hand = x; VonVorn(); }));
            var was = new List<string> { "noten", "balken", "licht", "namen", "finger", "oktopus", "metronom", "live" }; var wie = new List<string> { Spr.T("Noten", "ansicht"), Spr.T("Balken", "ansicht"), "Tastenlicht", "Notennamen", "Fingersatz", "Oktopus", "Metronom", "Treffer" }; if (lied.MitBand) { was.Add("band"); wie.Add("Band"); } if (!lied.Noten.Any(n => n.Finger > 0)) { was.Remove("finger"); wie.Remove("Fingersatz"); } if (!OktoSinnvoll) { was.Remove("oktopus"); wie.Remove("Oktopus"); } /* wo es keine Zahlen gibt, schaltet auch nichts */ Func<int, bool> ist = i => { switch (was[i]) { case "noten": return ZeigNoten; case "balken": return ZeigBalken; case "namen": return tasten.Namen; case "metronom": return Metronom; case "band": return Band; default: return An(was[i], was[i] != "live"); } }; if (langLied != null) dazu(Ui.Wahl(new[] { new[] { "1", "Lang" }, new[] { "0", "Kurz" } }, () => lang ? "1" : "0", x => { Stand.Setze("ansicht:lang", x == "1" ? 1 : 0); Pause(); lied = x == "1" ? langLied : kurzLied; abVon = -1; ZeigeSpieler(); })); if (textWahl != null && !textOben) dazu((FrameworkElement)textWahl); var sch = Ui.Schalter(wie.ToArray(), ist, i => { bool neu = !ist(i); if (i == 3) { SetzeNamen(neu); return; } Stand.Setze("ansicht:" + was[i], neu ? 1 : 0); if (!neu && i < 2 && !ist(1 - i)) Stand.Setze("ansicht:" + was[1 - i], 1); Ansicht(); Zeichne(); }); sch.ToolTip = Ui.Text("Blende ein, was dir hilft, und Stück für Stück wieder aus. Am Ende spielst du nur nach Noten.", 13, F.Dunkel); dazu(sch); }
        if (Fest && !v.Frei) { var fw = new List<string> { "Metronom", v.Modus == "mitspielen" ? "Treffer" : "Tastenlicht" }; if (OktoSinnvoll) fw.Add("Oktopus"); var fs = Ui.Schalter(fw.ToArray(), i => i == 2 ? An("oktopus", true) : i == 0 ? Metronom : v.Modus == "ueben" ? KursLicht : LiveDa, i => { if (i == 2) Stand.Setze("ansicht:oktopus", An("oktopus", true) ? 0 : 1); else if (i == 0) Stand.Setze("ansicht:klick:" + v.Modus, Metronom ? 0 : 1); else if (v.Modus == "ueben") KursLichtUm(); else Stand.Setze("ansicht:live:uebung", LiveDa ? 0 : 1); Ansicht(); Zeichne(); }); fs.ToolTip = Ui.Text(v.Modus == "ueben" ? "Das Metronom klickt den Takt. Das Tastenlicht zeigt, was als Nächstes kommt. Nach zwei Patzern hilft es von selbst." : "Das Metronom klickt den Takt. „Treffer“ zeigt bei jeder Note, wie genau sie saß.", 13, F.Dunkel); dazu(fs); }
        if (v == null || !v.Frei) { tempoZahl = Ui.Text("", 14, F.Text2); tempoZahl.Width = 90; tempoRegler = new Slider { Minimum = .3, Maximum = 1.3, Value = Tempo, Width = !Fest && lied.MitBand && langLied != null ? 56 : 90 /* sonst rutscht der Drucker in eine eigene Zeile */ }; tempoRegler.ValueChanged += (s, e) => Tempo = tempoRegler.Value; Tempo = Tempo; dazu(Ui.Rand(Ui.Reihe(tempoZahl, tempoRegler), 0, 4, 0, 0)); } druckKnopf = null; if (!Fest) dazu(DruckKnopf()); // Notendruck.cs
        verlauf = new Verlauf { Lied = lied, Margin = new Thickness(24, 0, 24, 2), Springe = Springe }; DockPanel.SetDock(verlauf, Dock.Top); if (!Fest) g.Children.Add(verlauf); if (v == null) g.Children.Add(TextKasten()); fall.Namen = !Fest || v.Namen;
        spieler = new Grid(); spieler.SizeChanged += (s, e) => BlattPlatz(); foreach (FrameworkElement e in new FrameworkElement[] { blatt, fall }) { var alt = e.Parent as Panel; if (alt != null) alt.Children.Remove(e); spieler.Children.Add(e); } blatt.Lied = lied.Noten.Any(n => n.Hand != 'x') ? lied : null; blatt.TaktGeklickt = Fest ? (Action<int>)null : t => { if (abVon >= 0) { abVon = t; AbschnittZeigen(); VonVorn(); } else Springe(lied.Zeit(lied.Takte[t].B)); }; Ansicht(); akkordFelder = null; if (v != null && v.Akkorde != null) g.Children.Add(AkkordFelder(v.Akkorde)); else g.Children.Add(spieler); Zeige(g); VonVorn();
    }
    UIElement AkkordFelder(string[] a) { akkordFelder = a.Select(x => new TextBlock { Text = Ton.Zeig(x), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = a.Length > 4 ? klein ? 24 : 34 : klein ? 44 : 64, Foreground = F.Text2 }).ToArray(); var p = new UniformGrid { Columns = 4, Margin = new Thickness(20, 6, 20, 10), MaxHeight = a.Length > 4 ? 420 : 240 }; foreach (var t in akkordFelder) p.Children.Add(new Border { Child = t, Background = F.Flaeche, CornerRadius = new CornerRadius(20), Margin = new Thickness(5) }); return p; }
    // Noten oben, Balken darunter; was ausgeblendet ist, gibt seinen Platz ab
    void Ansicht() {
        if (spieler == null) return; bool n = ZeigNoten && blatt.Lied != null, b = ZeigBalken || !n; spieler.RowDefinitions.Clear(); spieler.RowDefinitions.Add(new RowDefinition { Height = n ? new GridLength(b ? 1.5 : 1, GridUnitType.Star) : new GridLength(0) }); spieler.RowDefinitions.Add(new RowDefinition { Height = b ? new GridLength(1, GridUnitType.Star) : new GridLength(0) }); Grid.SetRow(blatt, 0); Grid.SetRow(fall, 1);
        blatt.Treffer = fall.Treffer = LiveDa; blatt.OhneFinger = !Fest && !An("finger", true); blatt.Visibility = n ? Visibility.Visible : Visibility.Collapsed; fall.Visibility = b ? Visibility.Visible : Visibility.Collapsed; blatt.Margin = new Thickness(24, 2, 24, b ? 8 : 2); blatt.MaxHeight = 560; if (druckKnopf != null) druckKnopf.Visibility = blatt.Visibility; TextAnsicht(); BlattPlatz(); if (spieler.IsLoaded) OktoSetzen(true); }
    // Das Blatt ist immer ganz zu sehen: Braucht das Lied mehr als seinen Anteil, geben die Balken Platz ab. Einen Rest behalten sie, dann werden eben die Noten etwas kleiner
    void BlattPlatz() { if (spieler == null || spieler.RowDefinitions.Count < 2) return; blatt.Namen = Fest ? vorgabe.Namen : tasten.Namen; spieler.RowDefinitions[0].MinHeight = blatt.Visibility != Visibility.Visible || fall.Visibility != Visibility.Visible ? 0 : Math.Max(0, Math.Min(blatt.Mindest + blatt.Margin.Top + blatt.Margin.Bottom, Math.Max(spieler.ActualHeight - 40, Math.Min(112, spieler.ActualHeight - 28)))); }
    static string Songname(Lied l) { return Liedname(l.Datei == "" ? l.Titel : l.Datei).Replace(" - ", " – "); }
    static TextBlock SongText(Lied l, double gr, Brush b = null) { var t = Ui.Fett("", gr, b); t.Text = Songname(l); return t; } // nicht noch einmal nachschlagen: Eigene Songs heißen, wie sie heißen

    // ---------- Abschnitt: ein paar Takte in der Schleife ----------
    UIElement Abschnittwahl() {
        Func<string, Action, string, Button> k = (z, a, tip) => { var b = Ui.Knopf(z, null, a); b.Width = 30; b.Height = 34; b.Background = Brushes.Transparent; b.ToolTip = Ui.Text(tip, 13, F.Dunkel); return b; }; abText = Ui.Text("", 14); abText.TextAlignment = TextAlignment.Center; abText.VerticalAlignment = VerticalAlignment.Center; var mitte = Ui.Knopf(abText, () => { if (abVon < 0) { abLang = Math.Min(4, lied.Takte.Count); abVon = Math.Max(0, Math.Min(lied.Takte.Count - abLang, lied.TaktBei(lied.Viertel(Math.Max(0, T))))); } else if (abLang == 4 && lied.Takte.Count > 4) abLang = 8; else if (abLang == 8) abLang = 2; else abVon = -1; AbschnittZeigen(); VonVorn(); }); mitte.Background = Brushes.Transparent; mitte.Width = 118; mitte.Padding = new Thickness(4, 7, 4, 7); mitte.ToolTip = Ui.Text("Ein Stück aus dem Lied so lange wiederholen, bis es sitzt. Klicken wechselt zwischen 4, 8 und 2 Takten und dem ganzen Lied.", 13, F.Dunkel);
        Action<int> schieb = r => { if (abVon < 0) { abLang = Math.Min(4, lied.Takte.Count); abVon = 0; } else abVon = Math.Max(0, Math.Min(Math.Max(0, lied.Takte.Count - 1), abVon + r * abLang)); AbschnittZeigen(); VonVorn(); }; var x = new Border { Child = Ui.Reihe(k("ph-caret-left-bold", () => schieb(-1), "Abschnitt davor"), mitte, k("ph-caret-right-bold", () => schieb(1), "Nächster Abschnitt")), Background = F.Flaeche, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 12, 0), Padding = new Thickness(2, 1, 2, 1) }; AbschnittZeigen(); return x;
    }
    int AbBis { get { return Math.Min(lied.Takte.Count, abVon + abLang); } } double AbStart { get { return abVon < 0 ? 0 : Math.Max(0, lied.Zeit(lied.Takte[abVon].B)); } } double AbEnde { get { if (abVon < 0) return lied.Ende; var t = lied.Takte[AbBis - 1]; return Math.Min(lied.Ende, lied.Zeit(t.B + t.L)); } }
    void AbschnittZeigen() { sauber = daneben = 0; if (abText != null) { abText.Text = abVon < 0 ? Spr.T("Abschnitt üben") : abLang == 1 || AbBis == abVon + 1 ? Spr.F("Takt {0}", abVon + 1) : Spr.F("Takte {0}–{1}", abVon + 1, AbBis); abText.Foreground = abVon < 0 ? F.Text2 : F.Sonne; } }
    void Springe(double t) { if (lied == null || tippt != null) return; bool lief = laeuft; int takt = lied.TaktBei(lied.Viertel(t)); if (abVon >= 0) { abVon = takt; AbschnittZeigen(); } VonVorn(); if (abVon < 0) { T = Math.Max(0, lied.Zeit(lied.Takte[takt].B)); start = T; gesprungen = takt > 0; foreach (var n in lied.Noten) if (n.T < T - .01) { n.Gespielt = n.Ueber = true; n.Mein = false; /* zählt am Ende auch nicht als verpasst */ } } if (lief) Start(); Zeichne(); }
    bool gesprungen; double zaehlBis;

    // ---------- Ablauf ----------
    // Sekunden zum Einzählen: ein Takt in der Taktart und dem Tempo, die an dieser Stelle gelten
    double Vorlauf(double t) { double b = lied.Viertel(t); return Math.Max(2, lied.Takte[Math.Max(0, lied.TaktBei(b))].Zaehler) * lied.SchlagAb(b); }
    void StartText(string t) { vonVorn.Visibility = t == "Noch einmal" ? Visibility.Collapsed : Visibility.Visible; Ui.Beschrifte(startKnopf, t == "Pause" ? "ph-pause-fill" : t == "Noch einmal" ? "ph-arrow-counter-clockwise-bold" : "ph-play-fill", t == "Weiter" ? Spr.T(t, "pause") : t); }
    void VonVorn() {
        if (lied == null) return; Stumm(); patzer = 0; geholfen = false; if (vorspiel && modus != "hoeren") vorspiel = false; laeuft = false; fertig = false; gesprungen = false; fehler = 0; klick = int.MinValue; zug = 1; zugVon = double.NaN; angesagt = false; start = AbStart - (modus == "mitspielen" ? Vorlauf(AbStart) : modus == "ueben" ? .15 : .4); zaehlBis = 0; T = start; Zuruecksetzen();
        StartText("Start"); zaehlText = null; knapp = null; meldung.Text = Grundtext;
        if (!Fest && ZeigNoten && modus != "hoeren" && lied.Noten.Any(n => Ton.Fern(n.M) && MeineHand(n))) Einmal("grau", "ph-piano-keys-fill", "Die grauen Noten liegen außerhalb deiner Tasten, die spiele ich.");
        TippVorn(); LageSagen(); fall.Lied = lied; fall.Zuhoeren = blatt.Zuhoeren = modus == "hoeren"; Zeichne();
    }
    string Grundtext { get { return Spr.T(vorgabe != null && vorgabe.Text != null ? vorgabe.Text : modus != "hoeren" && !lied.Noten.Any(n => n.Mein) ? "Diese Hand hat hier nichts zu spielen. Nimm die andere Hand." : modus == "ueben" ? Aufruf : modus == "mitspielen" ? "Spiel im Takt mit. Vorher wird eingezählt." : "Lehn dich zurück und hör zu."); } }
    // Nach dem Start steht da, wie weit das Einzählen ist. Sonst weiß man beim ersten Mal nicht, ab wann es gilt
    string zaehlText; Note knapp; // zaehlText: null = aus, sonst was gerade dasteht.  knapp: Note, die zu früh gespielt wurde
    void Einzaehlen() {
        if (zaehlText == null) return; double ziel = Math.Max(AbStart, zaehlBis);
        if (T < ziel - .001) { double seit; bool eins; int z = lied.Takte[Math.Max(0, lied.TaktBei(lied.Viertel(ziel)))].Zaehler, s = SchlagNr(T, out seit, out eins) % 1000, n = (s % z + z) % z + 1; string t = n.ToString(); if (zaehlText == "") { PlatzHalten(); zaehlText = meldung.Text = Spr.F("Einzählen: {0}", t); meldung.Foreground = F.Sonne; } else if (!zaehlText.EndsWith(" " + t)) zaehlText = meldung.Text = zaehlText + ", " + t; return; }
        if (meldung.Text == zaehlText) { meldung.Text = LiveDa ? Spr.T("Jetzt du!") : Grundtext; meldung.Foreground = F.Text2; } zaehlText = null; }
    // Ein Ton, bevor es läuft. In den Rhythmusübungen zählt jede Taste, darum startet dort auch jede. Sonst steht da, was zu tun ist, statt dass der Ton einfach verpufft
    bool VorStart(int m) {
        if (laeuft || fertig || vorspiel || lied == null || decke.Visibility == Visibility.Visible || vorgabe != null && vorgabe.Frei) return false;
        if (modus == "mitspielen") { if (vorgabe != null && vorgabe.EgalTon) Start(); else { meldung.Text = Spr.F("Drück auf „{0}“. Dann wird eingezählt, und du spielst im Takt mit.", T > start + .01 ? Spr.T("Weiter", "pause") : Spr.T("Start")); meldung.Foreground = F.Sonne; } return true; }
        if (modus != "ueben" || !Fest || !double.IsNaN(zugVon) || Gruppe().Count == 0) return false; patzer++; Rot(m); Hilfe(); Zeichne(); return true; }
    // Zweimal daneben: Die richtige Taste leuchtet, und ihr Name steht oben
    void Hilfe() { if (patzer < 2 || !Fest || modus != "ueben") return; var gr = Gruppe(); if (gr.Count == 0) return; int vz = lied.Takte[Math.Max(0, lied.TaktBei(gr[0].B))].Vz; var namen = gr.OrderBy(n => n.M).Select(n => Notenblatt.Tonname(n.M, vz)).Distinct().ToArray(); geholfen = true; PlatzHalten(); meldung.Text = namen.Length == 1 ? Spr.F("Gesucht ist {0}. Die Taste leuchtet.", namen[0]) : Spr.F("Gesucht sind {0} und {1}. Die Tasten leuchten.", string.Join(", ", namen.Take(namen.Length - 1).ToArray()), namen.Last()); meldung.Foreground = F.Sonne; } bool geholfen;
    void PlatzHalten() { meldung.MinHeight = Math.Max(meldung.MinHeight, meldung.ActualHeight); } // damit das Blatt nicht verrutscht, wenn der neue Text kürzer ist
    void HilfeWeg() { if (!geholfen) return; geholfen = false; meldung.Text = Grundtext; meldung.Foreground = F.Text2; }
    bool MeineHand(Note n) { return n.Hand != 'x' && (hand == "b" || n.Hand == hand[0]); }
    // Einen Ton außerhalb ihrer Tasten spielt das Programm, sie darf ihn aber mitspielen. Beim Üben hat sie dafür Zeit, solange das Lied auf ihren nächsten wartet
    bool Fernton(int m, double wo) { double spiel = Toleranz * Tempo, ab = modus == "ueben" && zugVon < wo ? zugVon : wo; return Ton.Fern(m) && lied.Noten.Any(x => x.M == m && MeineHand(x) && x.T >= ab - spiel && x.T <= wo + spiel); }
    void Zuruecksetzen() { sterne.Children.Clear(); LageLied(); double a = AbStart, b = AbEnde; foreach (var n in lied.Noten) { n.Ueber = n.T < a - .01 || abVon >= 0 && n.T >= b - .01; n.Mein = !n.Ueber && n.Hand != 'x' && modus != "hoeren" && (Ton.Reicht(n.M) || vorgabe != null && vorgabe.EgalTon) && (hand == "b" || n.Hand == hand[0]); n.Ok = n.Vorbei = n.Fehl = false; n.Gespielt = n.Ueber; n.Gehalten = 0; } gutAmStueck = schief = 0; still = false; daneben_.Clear(); kette = 0; meldung.Foreground = F.Text2; }
    void Stumm() { foreach (var n in klingend) klang.Aus(n.Kanal, n.M); klingend.Clear(); }
    void Pause() { if (!laeuft) return; laeuft = false; Stumm(); if (startKnopf != null) StartText("Weiter"); VorspielAus(); }
    // Vorspielen angehalten: Danach ist sie wieder selbst dran, sonst bliebe die Übung stumm im Zuhören stecken
    void VorspielAus() { if (!vorspiel) return; vorspiel = false; modus = vorgabe.Modus; VonVorn(); }
    public void Start() { if (lied == null) return; if (auswertung != null) DeckeZu(); if (laeuft) { Pause(); return; } if (fertig) VonVorn(); if (modus == "mitspielen" && (vorgabe == null || !vorgabe.Frei) && T >= AbStart) { zaehlBis = Math.Max(zaehlBis, T); T = zaehlBis - Vorlauf(zaehlBis); klick = int.MinValue; } zaehlText = modus == "mitspielen" && (vorgabe == null || !vorgabe.Frei) && tippt == null ? "" : null; laeuft = true; letzte = Uhrzeit; Tontakt(); StartText("Pause"); }
    List<Note> Gruppe() { var e = lied.Noten.FirstOrDefault(n => n.Mein && !n.Ok && !n.Ueber); return e == null ? new List<Note>() : lied.Noten.Where(n => n.Mein && !n.Ok && !n.Ueber && Math.Abs(n.T - e.T) < .03).ToList(); }
    void Bildtakt() { TastenGleiten(); if (laeuft) { Vorruecken(); Zeichne(); } else OktoTakt(); }
    // Die Begleitung hängt nicht am Bild: Ein eigener Takt rückt das Lied alle paar Millisekunden vor, auch wenn das Malen länger dauert
    long uhrVor; long Uhrzeit { get { return uhrwerk.ElapsedMilliseconds + uhrVor; } } // uhrVor: Zeitraffer, nur für den Selbsttest
    bool ohneBild; void Vorruecken() { if (laeuft) { long j = Uhrzeit; double dt = Math.Min(.1, (j - letzte) / 1000.0); letzte = j; ohneBild = true; try { Schritt(dt); } finally { ohneBild = false; } } }
    public void Schritt(double dt) {
        double t = T + dt * Tempo * VortragTempo * zug; List<Note> gr = modus == "ueben" ? Gruppe() : null; if (gr != null && gr.Count > 0) t = Math.Min(t, Math.Max(T, gr[0].T)); T = t; if (Zurueck(0)) return; if (gr != null) Ansage(gr); Einzaehlen();
        if ((modus == "mitspielen" || tippt != null) && T < Math.Max(AbStart, zaehlBis) - .001 || Metronom && (modus != "ueben" || gr.Count == 0 || T < gr[0].T - .01)) { double seit; bool eins; int nr = SchlagNr(T, out seit, out eins); if (nr != klick) { if (klick != int.MinValue || seit < .2) klang.An(9, eins ? 76 : 77, 100); klick = nr; } }
        for (int i = klingend.Count - 1; i >= 0; i--) if (T >= KlingtBis(klingend[i])) { klang.Aus(klingend[i].Kanal, klingend[i].M); klingend.RemoveAt(i); }
        foreach (var n in lied.Noten) {
            if (n.T > T) break; if (n.Ueber) continue;
            if (!n.Mein && !n.Gespielt) { n.Gespielt = true; if (n.Hand == 'x' && !Band) continue; klingend.RemoveAll(k => k.M == n.M && k.Kanal == n.Kanal); klang.An(n.Kanal, n.M, n.Hand == 'x' ? Math.Max(20, n.V * 3 / 5) : modus == "hoeren" ? VortragLaut(n) : 58); klingend.RemoveAll(x => x.M == n.M && x.Kanal == n.Kanal); /* sonst beendet der alte Ton den neuen */ klingend.Add(n); }
            if (n.Mein && !n.Ok && modus == "mitspielen" && (T - n.T) / Tempo > Toleranz + klang.Verzug && !n.Vorbei) { n.Vorbei = true; if (n != knapp) Live("Verpasst"); }
        }
        if (T >= AbEnde + (vorgabe != null && vorgabe.Frei ? 0 : vorspiel ? .5 : abVon >= 0 && modus != "mitspielen" ? .05 : .3) && (gr == null || Gruppe().Count == 0)) Geschafft(); if (!ohneBild) Zeichne();
    }
    double Toleranz { get { return vorgabe != null ? vorgabe.Toleranz : .3; } }
    // Beim Einzählen wird von der Zielstelle aus rückwärts gezählt, in ihrem Tempo und ihrer Taktart, egal was davor steht
    int SchlagNr(double t, out double seit, out bool eins) { double ziel = Math.Max(AbStart, zaehlBis); bool vor = (modus == "mitspielen" || tippt != null) && t < ziel; double v = lied.Viertel(vor ? ziel : t); int tn = Math.Max(0, lied.TaktBei(v)); var ti = lied.Takte[tn]; double pos = (v - ti.B) / (4.0 / ti.Nenner); if (tn == 0) pos += Math.Max(0, ti.Zaehler - ti.L / (4.0 / ti.Nenner)); if (vor) pos -= (ziel - t) / lied.SchlagAb(v); int s = (int)Math.Floor(pos + 1e-6); seit = pos - s; eins = s % ti.Zaehler == 0; return tn * 1000 + s; }
    // wann: Uhrzeit des Anschlags, wo: Stelle im Lied zu diesem Zeitpunkt. Beides wird gemerkt, wenn die Taste ankommt, denn verarbeitet wird sie erst nach dem nächsten Bild
    // Beim Mitspielen richtet sie sich nach dem, was sie hört, und das kommt um den Verzug der Tonausgabe später
    double LiedStelle(long wann) { return laeuft ? T + (Math.Max(-.15, Math.Min(.1, (wann - letzte) / 1000.0)) - (modus == "mitspielen" ? klang.Verzug : 0)) * Tempo : T; }
    void SongTon(int m, long wann = -1, double wo = double.NaN) { if (TippTon()) return; if (double.IsNaN(wo) || modus != "mitspielen" || Math.Abs(wo - T) > 1) wo = T;
        if (!laeuft && !fertig && lied != null && modus == "ueben" && (vorgabe == null || !vorgabe.Frei) && decke.Visibility != Visibility.Visible) { var g0 = Gruppe(); if (g0.Any(x => x.M == m)) { Start(); ausStand = true; } else if (double.IsNaN(zugVon)) OktavePruefen(g0.Any(x => (x.M - m) % 12 == 0)); }
        if (VorStart(m)) return;
        if (!laeuft || modus == "hoeren" || vorgabe != null && vorgabe.Frei) { getan |= laeuft && Fest; return; } Note n; bool egal = vorgabe != null && vorgabe.EgalTon;
        if (modus == "ueben") { bool zaehlt = Folge(m, wann, out n); ausStand = false; if (!zaehlt) return; }
        else { if (wo < Math.Max(AbStart, zaehlBis) - .4) return; n = lied.Noten.Where(x => x.Mein && !x.Ok && (egal || x.M == m) && Math.Abs(x.T - wo) / Tempo <= Toleranz).OrderBy(x => Math.Abs(x.T - wo)).ThenBy(x => x.T).FirstOrDefault(); if (n != null) n.Vorbei = false; }
        if (n == null && Fernton(m, wo)) return;
        if (n != null) { patzer = falscheOktave = 0; HilfeWeg(); n.Ok = true; n.Taste = m; n.Seit = wann < 0 ? Uhrzeit : wann; n.Abstand = abstand = (wo - n.T) / Tempo; foreach (var x in lied.Noten.Where(x => x != n && x.Mein && !x.Ok && x.M == n.M && Math.Abs(x.T - n.T) < .03)) { x.Ok = true; x.Taste = m; x.Vorbei = false; x.Seit = n.Seit; x.Abstand = n.Abstand; } Live(modus == "ueben" ? n.Fehl ? "Okay" : "Gut" : Urteil(n.Abstand)); } else { if (!egal) OktavePruefen(lied.Noten.Any(x => x.Mein && !x.Ok && Math.Abs(x.T - T) < .6 && x.M != m && (x.M - m) % 12 == 0)); fehler++; daneben_.Add(wo); if (egal) { knapp = lied.Noten.Where(x => x.Mein && !x.Ok && Math.Abs(x.T - wo) / Tempo < .45).OrderBy(x => Math.Abs(x.T - wo)).FirstOrDefault(); abstand = knapp == null ? 0 : wo - knapp.T; } Live("Daneben"); if (!egal) patzer++; if (modus == "ueben") { foreach (var x in Gruppe()) x.Fehl = true; Hilfe(); } if (!egal) Rot(m); } Zeichne();
    }

    // ---------- Üben: Das Lied wartet, läuft aber nie davon und springt nie vor ----------
    // In Songs bleibt die Zeit, wie sie ist: Ein Ton zählt frühestens Frueh Sekunden vor seiner Stelle, und das Lied läuft danach im Takt weiter. Nur in den Übungen der Seite Lernen folgt es dem Tempo der Hände
    const double Frueh = .3; long rundeSeit = -9999; bool ausStand; // rundeSeit: wann der Abschnitt von vorn anfing.  ausStand: Diese Taste hat das stehende Lied gestartet
    bool Taktfest { get { return modus == "ueben" && !Fest; } }
    void NochNicht() { geholfen = true; PlatzHalten(); meldung.Text = Spr.T(ZeigLicht ? "Noch nicht. Warte, bis die Taste hell leuchtet." : ZeigBalken ? "Noch nicht. Warte, bis der Balken unten ankommt." : "Noch nicht. Der Ton kommt gleich."); meldung.Foreground = F.Sonne; }
    // Ihr richtiger Ton bestimmt, wo das Lied ist, auch wenn es selbst noch nicht so weit war. Spielt sie schneller als der Regler, läuft die Begleitung um den Faktor zug schneller, sonst holperte sie bei jedem Ton ein Stück nach
    double zug = 1, zugVon = double.NaN, zugWeg, zugDauer; long zugWann, prellWann; int prellTaste = -1; bool angesagt;
    string Aufruf { get { return ZeigLicht ? "Drück die leuchtende Taste. Das Lied wartet auf dich." : "Spiel die nächste Note. Das Lied wartet auf dich."; } }
    // Solange noch kein eigener Ton dran ist
    void Ansage(List<Note> gr) { if (vorgabe != null && vorgabe.Text != null || gr.Count == 0) return; bool vor = double.IsNaN(zugVon) && (gr[0].T - T) / Tempo > .6; if (vor == angesagt) return; angesagt = vor; meldung.Text = Spr.T(!vor ? Aufruf : gesprungen || abVon >= 0 ? "Gleich bist du dran." : "Vorspiel. Gleich bist du dran."); }
    // Welcher Ton ist gemeint? false: Der Anschlag geht das Lied nichts an, weil sie in einer langen Pause klimpert oder die Taste prellt
    bool Folge(int m, long wann, out Note n) {
        n = null; Zurueck(Taktfest ? Frueh : .6, m); var gr = Gruppe(); if (gr.Count == 0 && abVon >= 0 && !Prellt(m, wann, .12) && ErsterTon(lied.Noten, m) && (!Taktfest || (AbEnde - T) / Tempo <= Frueh)) { Geschafft(); gr = Gruppe(); } if (gr.Count == 0) return false;
        n = gr.FirstOrDefault(x => x.M == m); bool prellt = Prellt(m, wann, n == null ? .12 : Math.Min(.12, (gr[0].T - zugVon) / Tempo / 2)); if (wann >= 0) { prellTaste = m; prellWann = wann; } if (prellt) return false; double bis = (gr[0].T - T) / (Tempo * zug);
        if (Taktfest && !ausStand && !(gr[0].T <= AbStart + .03 && Uhrzeit - rundeSeit < 1000 * Frueh)) { if (bis > Frueh) { if (n != null) NochNicht(); n = null; return false; } } /* ein Abschnitt fängt von vorn an: Wer im Takt weiterspielt, ist sofort wieder drin */ else if (n != null) ZiehNach(gr[0].T);
        if (n == null) return bis <= .6; if (Taktfest) zugVon = n.T; else Zug(n, wann); return true; }
    bool Prellt(int m, long wann, double grenze) { return wann >= 0 && m == prellTaste && wann - prellWann < 1000 * grenze; }
    // Gehört die Taste zum ersten eigenen Ton oder Akkord davon?
    static bool ErsterTon(IEnumerable<Note> l, int m) { var a = l.FirstOrDefault(x => x.Mein); return a != null && l.Any(x => x.Mein && x.M == m && Math.Abs(x.T - a.T) < .03); }
    // Übersprungene Begleitung bleibt still, sonst käme sie als Haufen. Was an der neuen Stelle noch klingen soll, setzt jetzt ein
    void ZiehNach(double hin) {
        if (hin <= T) return; foreach (var x in lied.Noten) { if (x.T >= hin - .03) break; if (!x.Mein && x.T + x.D * .97 < hin + .3) x.Gespielt = true; }
        double s; bool e; if (SchlagNr(hin, out s, out e) != SchlagNr(T, out s, out e)) klick = int.MinValue; T = hin; }
    // Wie schnell spielt sie? Die letzten Töne zählen am meisten, langsamer als der Regler wird es nie: Dann wartet das Lied
    void Zug(Note n, long wann) {
        double weg = n.T - zugVon, dauer = (wann - zugWann) / 1000.0 * Tempo; bool neu = double.IsNaN(zugVon); if (!neu && Math.Abs(weg) < .03) return; zugVon = n.T; if (wann < 0) return; zugWann = wann; if (neu) { zugWeg = zugDauer = 0; return; }
        if (weg < 0) return; zugWeg = zugWeg * .6 + weg; zugDauer = zugDauer * .6 + Math.Min(dauer, weg * 1.5); zug = Math.Max(1, Math.Min(1.5 / Tempo, zugWeg / Math.Max(.01, zugDauer))); }
    // Losgelassen: Wie viel von der Länge wurde gehalten? Beim Üben zählt die echte Zeit, denn dort wartet das Lied auf sie. Hält das Pedal den Ton, ist er nicht zu kurz
    void SongLos(int m, long wann = -1, double wo = double.NaN) {
        if (lied == null || !laeuft || modus == "hoeren") return; if (wann < 0) wann = Uhrzeit; if (double.IsNaN(wo) || Math.Abs(wo - T) > 1) wo = T;
        foreach (var n in lied.Noten.Where(x => x.Mein && x.Ok && x.Gehalten == 0 && x.Taste == m && x.T <= T + Toleranz * Math.Max(1, Tempo))) n.Gehalten = pedal ? 1 : Math.Max(pedal ? 1 : .01, (modus == "ueben" ? (wann - n.Seit) / 1000.0 * Tempo * zug : wo - n.T) / Math.Max(.05, n.D)); }
    // Beim Mitspielen läuft das Lied auch allein durch. Schlecht gespielt zählt, gar nicht gespielt nicht
    bool Mitgemacht { get { return lied == null || modus == "ueben" || lied.Noten.Count(n => n.Mein && n.Ok) + fehler >= Math.Min(4, lied.Noten.Count(n => n.Mein)); } }
    void Geschafft() { if (TippFertig()) return;
        Stumm(); int alle = lied.Noten.Count(n => n.Mein), ok = lied.Noten.Count(n => n.Mein && n.Ok); double q = alle == 0 ? 0 : modus == "ueben" ? (double)alle / (alle + fehler) : Math.Max(0, ok - fehler * .5) / alle;
        if (vorgabe != null && vorgabe.Frei) { T = Math.Max(0, T - AbEnde); foreach (var n in lied.Noten) n.Gespielt = false; return; }
        if (vorspiel) { vorspiel = false; modus = vorgabe.Modus; VonVorn(); return; } // Begleitung läuft im Kreis
        if (abVon >= 0) { AbschnittWeiter(q, alle); return; }
        laeuft = false; fertig = true; StartText("Noch einmal"); if (vorgabe != null && vorgabe.Fertig != null) { var f = vorgabe.Fertig; int fe = fehler; f(q, fe); return; } if (alle == 0) { meldung.Text = Spr.T("Fertig."); if (modus == "hoeren") OnnoWissen(); return; }
        if (!Mitgemacht) { meldung.Text = Spr.T("Das Lied ist ohne dich zu Ende gegangen. Zählt nicht, macht aber auch nichts."); return; }
        int st = modus == "ueben" ? q >= .9 ? 2 : 1 : q >= .9 ? 3 : q >= .7 ? 2 : q >= .4 ? 1 : 0; bool leicht = modus == "mitspielen" && st == 3 && Tempo < .79; if (leicht) st = 2; var gruende = new List<string>(); int geldVor = Laden.Geld; if (!gesprungen) { if (lied.Datei != "") { bool erstmals = st == 3 && Stand.Hole("song:" + Path.GetFileName(lied.Datei)) < 3; Stand.Merke("song:" + Path.GetFileName(lied.Datei), st); if (alle > 11 && Laden.Verdiene("song:" + Path.GetFileName(lied.Datei), LiedLohn(st)) > 0) gruende.Add(Spr.T("für das Lied")); if (erstmals) { Laden.Verdiene(15); gruende.Add(Spr.T("15 extra für die ersten drei Sterne")); } } int gv = Laden.Geld; Geuebt(); if (Laden.Geld > gv) gruende.Add(Spr.F("{0} extra, weil du heute geübt hast", Laden.Geld - gv)); }
        if (!zeigAuswertung) OnnoSterne(st); meldung.Foreground = F.Text2; sterne.Children.Add(Ui.Rand(Ui.Sterne(st, 15), 0, 0, 10, 0)); meldung.Text = modus == "ueben" ? (fehler == 0 ? Spr.T("Geschafft, ohne Fehler.") : Spr.N(fehler, "Geschafft, einmal daneben.", "Geschafft, {0}-mal daneben.")) + " " + Spr.T(q >= .9 ? "Den dritten Stern gibt es beim Mitspielen." : "Noch eine Runde, dann sitzt es.") : Spr.F("{0} von {1} Noten getroffen.", ok, alle) + " " + Spr.T(leicht ? "Ab Tempo 80 % gibt es den dritten Stern." : q < .7 ? "Üb die schweren Stellen als Abschnitt, rechts oben." : "");
        int gewinn = Laden.Geld - geldVor; if (zeigAuswertung) { var l0 = lied; if (Program.Test) ZeigeAuswertung(st, alle, ok, q, gewinn, gruende.ToArray(), leicht); else OnnoGleich(.35, () => { if (lied == l0 && fertig && !laeuft && decke.Visibility != Visibility.Visible) ZeigeAuswertung(st, alle, ok, q, gewinn, gruende.ToArray(), leicht); }); }
    }
    // Schleife: zwei saubere Durchgänge machen es schneller, zwei verpatzte langsamer
    void AbschnittWeiter(double q, int alle) {
        string text = "Noch einmal."; if (alle > 0 && Mitgemacht) { Geuebt(); if (q >= .9) { sauber++; if (lied.Datei != "") Laden.Verdiene("schleife:" + Path.GetFileName(lied.Datei) + ":" + (int)AbStart, 3); daneben = 0; text = "Sauber!"; } else { daneben++; sauber = 0; text = modus == "ueben" ? Spr.N(fehler, "Einmal daneben.", "{0}-mal daneben.") : "Noch nicht ganz."; }
            if (modus == "mitspielen" && sauber >= 2) { sauber = 0; if (Tempo < .99) { Tempo = Math.Min(1, Tempo + .1); text = "Zweimal sauber, jetzt etwas schneller."; } else text = "Sitzt! Nimm oben rechts den nächsten Abschnitt."; } else if (modus == "mitspielen" && daneben >= 2 && Tempo > .55) { daneben = 0; Tempo = Math.Max(.5, Tempo - .1); text = "Wir machen es etwas langsamer."; } else if (modus == "ueben" && sauber >= 2) text = "Sitzt! Probier den Abschnitt jetzt mit „Mitspielen“."; }
        fehler = 0; zaehlBis = 0; klick = int.MinValue; rundeSeit = Uhrzeit; Zuruecksetzen(); T = AbStart - (modus == "hoeren" ? .4 : modus == "ueben" ? .8 : Vorlauf(AbStart)); meldung.Text = Spr.T(text);
    }
    // Kommt derselbe Ton gleich noch einmal, geht das Licht kurz vorher aus. Sonst sähe es nach einem langen Ton aus
    bool Luecke(Note n) { return modus != "ueben" && n.Danach > 0 && n.Danach - T < Math.Min(.1, (n.Danach - n.T) * .3); }
    void Zeichne() {
        if (lied == null) return; AusschnittSong(); tasten.Ziele.Clear(); blatt.Jetzt.Clear(); var gr = modus == "ueben" ? Gruppe() : lied.Noten.Where(n => n.Hand != 'x' && !n.Ueber && n.T <= T && n.T + n.D > T).ToList(); if (modus == "ueben" || laeuft) foreach (var n in gr) { blatt.Jetzt.Add(n); if (ZeigLicht && !Luecke(n)) tasten.Ziele[n.M] = Taktfest && laeuft && (n.T - T) / Tempo > Frueh ? F.Zart(F.Hand(n.Hand), .35) : F.Hand(n.Hand); } if (modus == "mitspielen" && laeuft && patzer >= 2) { var e = lied.Noten.FirstOrDefault(n => n.Mein && !n.Ok && !n.Vorbei && !n.Ueber); if (e != null) foreach (var n in lied.Noten.Where(n => n.Mein && !n.Ok && Math.Abs(n.T - e.T) < .03)) tasten.Ziele[n.M] = F.Hand(n.Hand); } if (vorgabe != null && vorgabe.Skala != null) for (int m = Ton.Von; m <= Ton.Bis; m++) if (vorgabe.Skala.Contains(m % 12)) tasten.Ziele[m] = skalaFarbe;
        fall.T = T; if (fall.Visibility == Visibility.Visible) fall.InvalidateVisual(); if (blatt.Visibility == Visibility.Visible) { double b = lied.Viertel(T); blatt.B = Math.Max(lied.Takte[Math.Max(0, abVon)].B, Math.Min(b, lied.Takte.Last().B + lied.Takte.Last().L - .01)); blatt.Namen = Fest ? vorgabe.Namen : tasten.Namen; blatt.Hand = hand[0]; blatt.LoopVon = abVon; blatt.LoopBis = abVon < 0 ? -1 : AbBis; blatt.Frisch(); }
        if (akkordFelder != null) { int jetzt = laeuft && T >= 0 ? (int)(lied.Viertel(T) / 4) % akkordFelder.Length : -1; for (int i = 0; i < akkordFelder.Length; i++) { ((Border)akkordFelder[i].Parent).Background = i == jetzt ? F.Akzent : F.Flaeche; akkordFelder[i].Foreground = i == jetzt ? F.Dunkel : F.Text2; } }
        TextBild(); if (verlauf != null) { verlauf.T = T; verlauf.Von = AbStart; verlauf.Bis = abVon < 0 ? 0 : AbEnde; verlauf.InvalidateVisual(); } tasten.Frisch(); OktoTakt();
    }
    static readonly Brush skalaFarbe = F.B("#7FFFC857");
    // Für das Wochenziel: Heute wurde geübt
    // Zehn Lieder komplett gespielt, und der Laden ist für heute leer: Neuheit und Tagesangebot kosten zusammen im Schnitt gut 600, Üben bringt höchstens zwei Sterne
    public static int LiedLohn(int st) { return 45 + st * 8; }
    static new string Tag(DateTime d) { return "tag:" + d.ToString("yyyy-MM-dd"); } static void Geuebt() { bool neu = Stand.Hole(Tag(DateTime.Now)) == 0; Stand.Merke(Tag(DateTime.Now), 1); if (!neu) return; Laden.Verdiene(15); var s = Serie.Jetzt(); if (Serie.Ziele.Contains(s.Tage) || s.Tage > 365 && s.Tage % 365 == 0) Laden.Verdiene(ZielMuenzen(s.Tage)); if (NeuGeuebt != null) NeuGeuebt(); }
}
}
