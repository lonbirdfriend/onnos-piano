// Hauptfenster: Rahmen, Töne, Keyboard-Knöpfe, Hinweise. Die Seiten stehen in den Dateien Seite*.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Klavier {
static class Stand { // merkt sich Sterne und geschaffte Lektionen. Gelesen und geschrieben wird in Standdatei.cs, der Selbsttest rührt sie nicht an
    static readonly Standdatei d; static readonly Dictionary<string, int> w = new Dictionary<string, int>(); static Standdatei alle; // alle: was für den ganzen Computer gilt, erst ab dem zweiten Spielstand (Profile.cs)
    static Stand() { if (Program.Test) return; d = new Standdatei(Profile.Jetzt.Datei, Schoner.An); w = d.W; Teile(); }
    public static void Teile() { if (d != null && alle == null) alle = Profile.Ort.Gemeinsames(Profile.Jetzt.Erster ? w : null, Schoner.An); }
    static Dictionary<string, int> W(string k) { return alle != null && Profile.Gemeinsam(k) ? alle.W : w; }
    // Setze merkt nur vor. Geschrieben wird gesammelt, höchstens zweimal je Sekunde, und dann wirklich bis auf die Platte.
    public static void SichernNebenbei() { if (d != null) d.SichernNebenbei(); if (alle != null) alle.SichernNebenbei(); }
    public static void Sichern() { if (d != null) d.Sichern(); if (alle != null) alle.Sichern(); }
    public static bool Gesichert { get { return d == null || d.Gesperrt || !d.Offen; } } // gesperrt: Es wird nie etwas geschrieben, also gibt es auch nichts zu verlieren
    public static bool Gesperrt { get { return d != null && d.Gesperrt; } } public static int Fehlt { get { return d == null ? 0 : d.Fehlt; } }
    public static Standdatei Datei { get { return d; } } public static Dictionary<string, int> Eigenes { get { return w; } } // für den Abgleich mit dem Konto (OnlineStand.cs): nur dieser Spielstand, ohne das Gemeinsame
    public static int Hole(string k) { int v; return W(k).TryGetValue(k, out v) ? v : 0; }
    public static bool Drei { get { return w.Any(x => x.Value >= 3 && x.Key.StartsWith("song:")); } } // schon einmal drei Sterne in einem Lied
    public static IEnumerable<KeyValuePair<string, int>> Alle(string anfang) { return W(anfang).Where(x => x.Key.StartsWith(anfang)); }
    public static bool Hat(string k) { return W(k).ContainsKey(k); }
    public static void Vergiss(string anfang) { if (Program.Test) foreach (var k in w.Keys.Where(x => x.StartsWith(anfang)).ToArray()) w.Remove(k); } // nur für den Selbsttest
    public static void Merke(string k, int v) { if (v > Hole(k)) Setze(k, v); }
    public static void Setze(string k, int v) { int alt; var m = W(k); if (m.TryGetValue(k, out alt) && alt == v) return; m[k] = v; if (d != null) (m == w ? d : alle).Offen = true; }
}

partial class Fenster : Window {
    readonly Klang klang; readonly Looper loop; readonly MidiEingang midi = new MidiEingang(); readonly Klaviatur tasten = new Klaviatur(); readonly Fall fall = new Fall();
    readonly Grid inhalt = new Grid(), decke = new Grid(); readonly TextBlock ton = Ui.Fett("", 17, F.Text), oktave = Ui.Text("", 14, F.Text2), marke = Ui.Fett(Person.Programm, 21);
    readonly StackPanel status = new StackPanel { Orientation = Orientation.Horizontal }; readonly Slider laut = new Slider { Minimum = 0, Maximum = 1.8, Value = .85, Width = 110 }; readonly Border hinweis;
    readonly Dictionary<string, Button> reiter = new Dictionary<string, Button>(); readonly Dictionary<int, int> klingt = new Dictionary<int, int>(); // Taste -> klingender Ton
    readonly List<Instrument> instrumente; Instrument aktuell; string tab = ""; readonly Random zufall = new Random(); UIElement loopLeiste, oktavLeiste; bool klein, schmal; string verbunden = "";

    public Fenster(Klang k) {
        RuheHorchen(); klang = k; loop = new Looper(k); instrumente = KlaengeDa(Instrument.Lade("daten/instrumente.txt")); aktuell = instrumente[0];
        EinstellungenLaden(); Closing += (s, e) => { if (!rechnet || trotzdemZu) RundeSichern(); /* sonst bleibt das Fenster offen und die Runde zählte zweimal */ Uebezeit.Ablegen(); EinstellungenMerken(); StandZuletzt(); LoopZuletzt(); };
        Title = Person.Programm; Width = 1280; Height = 860; MinWidth = 900; MinHeight = 520; Background = F.Verlauf(F.cNacht, F.C("#101C2C"), 90); FontFamily = F.Schrift; FontSize = 16; Foreground = F.Text; UseLayoutRounding = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Resources = Ui.Stile; Icon = Ui.Logo(64); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        var g = new DockPanel(); var kopf = Kopf(); DockPanel.SetDock(kopf, Dock.Top); g.Children.Add(kopf); var platz = KlavierPlatz(); DockPanel.SetDock(platz, Dock.Bottom); g.Children.Add(platz); var fuss = Fuss(); DockPanel.SetDock(fuss, Dock.Bottom); g.Children.Add(fuss); g.Children.Add(inhalt);
        hinweis = new Border { Background = F.Text, BorderBrush = F.Flaeche, BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(19), Padding = new Thickness(18, 12, 20, 12), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Opacity = 0, IsHitTestVisible = false, MaxWidth = 720 };
        var alles = new Grid(); alles.Children.Add(g); OnnoBau(alles); decke.Visibility = Visibility.Collapsed; alles.Children.Add(decke); RaumBau(kopf, g, alles); alles.Children.Add(hinweis); Content = alles;
        tasten.Gerutscht = () => klang.Gerutscht; tasten.An = (m, v) => An(m, v); tasten.Aus = Aus; midi.Nachricht = Midi; midi.Gewollt = l => l.FirstOrDefault(Geraet.Gewaehlt); midi.Antwort = GeraetAntwort; tasten.SizeChanged += (s, e) => TastenZeigen(); laut.ValueChanged += (s, e) => { klang.Laut(laut.Value); LautGeaendert(); }; if (!Program.Test) klang.Laut(laut.Value);
        PreviewMouseDown += (s, e) => { var f = Suchfeld.Aktiv; if (f != null && !f.IsMouseOver) FensterFokus(); }; PreviewKeyDown += (s, e) => { if (Suchfeld.Aktiv == null && !e.IsRepeat && Keyboard.Modifiers == ModifierKeys.None) Tippt(e.Key); }; PreviewKeyDown += TasteUnten; PreviewKeyUp += (s, e) => { int m; if (pcTasten.TryGetValue(e.Key, out m)) { pcTasten.Remove(e.Key); Aus(m); e.Handled = true; } };
        Deactivated += (s, e) => { pcTasten.Clear(); foreach (var m in klingt.Keys.ToArray()) Aus(m); if (automat != null) automat.Halt(); };
        SizeChanged += (s, e) => { if (liegtDrunter) DeckeRuht(); klein = ActualHeight < 720; tasten.Height = klein ? 112 : Math.Min(190, ActualHeight * .19); KlavierMasse(); bool s1 = ActualWidth < 1060; if (s1 != schmal) { schmal = s1; if (tab == "Looper") ZeigeLooper(); else if (tab == "Studio") ZeigeStudio(); } laut.Width = ActualWidth < 1000 ? 70 : 110; KopfPassen(); StudioTasten(); if (tab == "Instrumente") HeldZeigen(); DjGroesse(); };
        AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((s, e) => { if (e.VerticalChange != 0) gerollt = Jetzt; })); BildBeginn();
        var uhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; var tag = DateTime.Now.Date; uhr.Tick += (s, e) => { LauschWache(); MidiPruefen(); klang.PruefeAusgang(); if (tag != DateTime.Now.Date) { tag = DateTime.Now.Date; FlammeZeigen(); } }; uhr.Start(); var merker = new DispatcherTimer { Interval = TimeSpan.FromSeconds(.5) }; merker.Tick += (s, e) => { Stand.SichernNebenbei(); StandWache(Stand.Gesperrt, Stand.Fehlt); LoopWache(); SongWache(); SetWache(); }; merker.Start(); Microsoft.Win32.PowerModeChangedEventHandler wach = (s, e) => { if (e.Mode == Microsoft.Win32.PowerModes.Resume) Dispatcher.BeginInvoke(new Action(() => { GeraeteNeu(); klang.PruefeAusgang(true); })); }; Microsoft.Win32.SystemEvents.PowerModeChanged += wach;
        uhr.Tick += (s, e) => { if (!Program.Test) { Wachhalten(); EinstellungenMerken(); } TonPruefen(); };
        SourceInitialized += (s, e) => ((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(this)).AddHook(Fensterpost);
        Closed += (s, e) => { OhrZu(); DjSichern(true); StudioZu(); Microsoft.Win32.SystemEvents.PowerModeChanged -= wach; loop.Halt(); LoopZu(); loop.Dispose(); midi.Dispose(); klang.Dispose(); Stand.Sichern(); if (!Program.Test && !Erststart.An) { Aktuell.Laeuft(AppDomain.CurrentDomain.BaseDirectory); Aktuell.BeimBeenden(); } };
        VersteckeAn();
        SetzeOktave(0); Wechsle("Instrumente"); Loaded += (s, e) => { KlangHorchen(); MidiPruefen(); Waehle(aktuell, false); Task.Factory.StartNew(() => klang.Vorladen(instrumente, () => titel != null || anfang != null)); Vorwaermen.Los(instrumente, () => Sparen && (titel != null || anfang != null)); if (Messung.An) TempoLauf(); else if (!Program.Test) { if (Program.Song != null && !AnfangNoetig) OnnoGleich(.3, () => SongOeffnen(Program.Song)); else AnfangOderTitel(); OnnoGleich(25, NeuesSuchen);
#if !NETZ
            Doppelstart.Horche(f => Dispatcher.BeginInvoke(new Action(() => SongVonAussen(f))));
#endif
        } };
    }

    // Doppelt angeklickt, während das Programm offen ist. Mitten in einem Lied oder einer Aufnahme wartet er auf einen Klick
    void SongVonAussen(string f) { if (WindowState == WindowState.Minimized) WindowState = WindowState.Maximized; Activate(); if (titel != null || anfang != null) { OnnoGleich(1, () => SongVonAussen(f)); return; }
        Action auf = () => { if (decke.Visibility == Visibility.Visible) DeckeZu(); SongOeffnen(f); }; if (laeuft || automat != null || loop.NimmtAuf || studio != null && studio.NimmtAuf) Hinweis("ph-music-notes-fill", Spr.F("„{0}“ liegt bereit.", Path.GetFileNameWithoutExtension(f)), cGruen, "Öffnen", auf); else auf(); }
    // Höchstens einmal am Tag, und nie mitten in einem Lied stören
    void NeuesSuchen() { if (Erststart.An) return; Aktuell.Laeuft(AppDomain.CurrentDomain.BaseDirectory); int tag = Laden.TagNr(DateTime.Now); if (Stand.Hole("gesucht") == tag) return; Stand.Setze("gesucht", tag); Aktuell.Suche(neu => Dispatcher.BeginInvoke(new Action(() => NeuesDa(neu)))); }
    void NeuesDa(string neu) { if (laeuft || loop.NimmtAuf || automat != null || titel != null || anfang != null) { OnnoGleich(20, () => NeuesDa(neu)); return; } Hinweis("ph-shooting-star-fill", Spr.F("Fassung {0} ist da. Sie wird beim Schließen eingespielt.", neu), F.C("#6FD08C")); }

    // ---------- Rahmen ----------
    static readonly string[][] seiten = { new[] { "Instrumente", "ph-piano-keys-fill" }, new[] { "Looper", "ph-repeat-bold" }, new[] { "Studio", "ph-equalizer-fill" }, new[] { "DJ-Set", "ph-squares-four-fill" }, new[] { "Songs", "ph-music-notes-fill" }, new[] { "Lernen", "ph-graduation-cap-fill" } };
    UIElement Kopf() {
        var k = new Grid { Margin = new Thickness(24, 14, 24, 12), Height = 44 }; var logo = new Image { Source = Ui.Logo(96), Width = 38, Height = 38 }; RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality); logo.MouseLeftButtonDown += (s, e) => LogoKlick(logo);
        var nav = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var s in seiten) { var n = s[0]; var b = Ui.Knopf(s[1], n, () => Wechsle(n)); b.Padding = new Thickness(14, 8, 16, 8); b.Tag = new CornerRadius(11); reiter[n] = b; nav.Children.Add(b); }
        var links = Ui.Reihe(logo, Ui.Rand(marke, 12, 0, 26, 0), Ui.Rand(new Border { Child = nav, Background = F.Flaeche, CornerRadius = new CornerRadius(14), Padding = new Thickness(3) }, 12, 0, 0, 0)); kopfLinks = links; links.HorizontalAlignment = HorizontalAlignment.Left; marke.TextWrapping = TextWrapping.NoWrap; k.Children.Add(links); ReiterZeigen();
        var st = Ui.Knopf(status, ZeigeKeyboard); st.Background = F.Flaeche; st.Tag = new CornerRadius(14); st.Padding = new Thickness(14, 9, 16, 9); st.Margin = new Thickness(10, 0, 0, 0); st.ToolTip = Ui.Text("Dein Keyboard: Tasten zählen, Anschlag einstellen, Knöpfe", 13, F.Dunkel);
        var rechts = Ui.Reihe(Ui.Rand(Ui.Zeichen("ph-speaker-high-fill", 18, F.Text2), 0, 0, 10, 0), laut, FlammeBauen(), st, Ui.Rand((FrameworkElement)OnlineKnoepfe(), 6, 0, 8, 0)); /* erst was zum Spielen gehört, dann Hilfe und Konto. Der Spaziergang steht in der Teestube */ kopfRechts = rechts; rechts.HorizontalAlignment = HorizontalAlignment.Right; k.Children.Add(rechts); return k;
    }
    UIElement Fuss() {
        var f = new DockPanel { Margin = new Thickness(24, 8, 24, 10), Height = 44, LastChildFill = true }; fuss = f;
        var namen = namenBox = new CheckBox { Content = Spr.T("Notennamen"), IsChecked = tasten.Namen }; namen.Click += (s, e) => SetzeNamen(namen.IsChecked == true);
        Func<string, int, Button> ok = (z, d) => { var b = Ui.Knopf(z, null, () => OktavSchritt(d)); b.Width = b.Height = 32; b.Tag = new CornerRadius(10); return b; };
        oktave.TextAlignment = TextAlignment.Center; oktave.Width = 86; oktave.Cursor = Cursors.Hand; oktave.MouseLeftButtonUp += (s, e) => { SetzeOktave(0); spuerer.Setze(0); };
        oktavLeiste = Ui.Reihe(ok("ph-minus-bold", -1), oktave, ok("ph-plus-bold", 1)); var r = Ui.Reihe(oktavLeiste, Ui.Rand(namen, 24, 0, 0, 0), MeldeUnten()); fussRechts = r; DockPanel.SetDock(r, Dock.Right); f.Children.Add(r);
        loopLeiste = LoopLeiste(); DockPanel.SetDock(loopLeiste, Dock.Left); f.Children.Add(loopLeiste); studioLeiste = StudioLeiste(); DockPanel.SetDock(studioLeiste, Dock.Left); f.Children.Add(studioLeiste); ton.VerticalAlignment = VerticalAlignment.Center; ton.Margin = new Thickness(18, 0, 18, 0); ton.TextWrapping = TextWrapping.NoWrap; ton.TextTrimming = TextTrimming.CharacterEllipsis; f.Children.Add(ton); return f;
    }
    // Wenig Platz: nur der gewählte Reiter behält seinen Text
    FrameworkElement kopfLinks, kopfRechts; bool reiterKurz; static void MassNeu(DependencyObject o) { var u = o as UIElement; if (u != null) u.InvalidateMeasure(); for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) MassNeu(VisualTreeHelper.GetChild(o, i)); }
    void ReiterEng(bool ja) { foreach (var b in reiter.Values) b.Padding = ja ? new Thickness(9, 8, 10, 8) : new Thickness(14, 8, 16, 8); marke.Margin = new Thickness(12, 0, ja ? 10 : 26, 0); }
    void KopfPassen() {
        if (kopfLinks == null || ActualWidth < 10) return; WerKnopfZeigen(); Func<double> breit = () => { MassNeu(kopfLinks); MassNeu(kopfRechts); kopfLinks.Measure(new Size(9999, 99)); kopfRechts.Measure(new Size(9999, 99)); return kopfLinks.DesiredSize.Width + kopfRechts.DesiredSize.Width + 100; };
        FussPassen(); meldeKnopf.Visibility = MeldenOben ? Visibility.Visible : Visibility.Collapsed;
        // von viel nach wenig Platz: Schriftzug, enge Reiter, kurze Reiter
        reiterKurz = false; StatusKurz(false); foreach (var x in new[] { "100", "110", "000", "010", "001", "011" }) { marke.Visibility = x[0] == '1' ? Visibility.Visible : Visibility.Collapsed; ReiterEng(x[1] == '1'); reiterKurz = x[2] == '1'; ReiterZeigen(); if (breit() <= ActualWidth) return; }
        StatusKurz(true); /* Tablet hochkant: vom Keyboard bleibt das Zeichen */ }
    void StatusKurz(bool ja) { laut.Width = ja ? 70 : 110; if (status.Children.Count > 1) status.Children[1].Visibility = ja ? Visibility.Collapsed : Visibility.Visible; }
    void ReiterZeigen() { foreach (var s in seiten) { var b = reiter[s[0]]; bool nur = reiterKurz && s[0] != tab; Ui.Beschrifte(b, s[1], nur ? null : s[0]); b.ToolTip = nur ? Ui.Text(s[0], 13, F.Dunkel) : null; } }
    UIElement fuss; CheckBox namenBox; void SetzeNamen(bool ja) { tasten.Namen = ja; namenBox.IsChecked = ja; tasten.InvalidateVisual(); if (lied != null) Zeichne(); }
    void Zeige(UIElement e) { if (e != anfang) AnfangWeg(); HoeheMerken(); inhalt.Children.Clear(); inhalt.Children.Add(e); var fv = fuss.Visibility; fuss.Visibility = lied != null && spieler != null || tab == "DJ-Set" ? Visibility.Collapsed : Visibility.Visible; if (fv != fuss.Visibility) KopfPassen(); OktoSetzen(lied != null && spieler != null); }
    public void Wechsle(string t) { if (RaumFest(t)) return; AngebotWeg();
        if (lied != null && vorgabe == null) { gemerkt = lied; gemerktLang = langLied; } Stopp(); heute = null; bool mitLoop = t == "Instrumente" || t == "Looper", lief = (!mitLoop || tab == "Looper" && t != "Looper") && (loop.Spielt || loop.Beat != null || loop.NimmtAuf); if (lief) { loop.Halt(); LoopBild(); } if (mitLoop) loop.BeatLaut(beatLaut); if (mitLoop || t == "Studio" || t == "DJ-Set") InstrumentZurueck(); if (tab == "Studio") StudioWeg(); if (tab == "DJ-Set" && !RaumBleibt(t)) DjWeg(); tab = t; if (reiterKurz) KopfPassen(); foreach (var r in reiter) { r.Value.Background = r.Key == t ? F.Text : Brushes.Transparent; r.Value.Foreground = r.Key == t ? F.Dunkel : F.Text2; }
        HinweisWeg(); if (lief && !loop.Leer) Hinweis("ph-repeat-bold", t == "Instrumente" ? "Dein Loop macht Pause. Unten in der Leiste geht er weiter." : t == "Studio" ? Spr.F("Dein Loop macht Pause. Du findest ihn hier unter „{0}“.", TourWort("Selber machen")) : Spr.F("Dein Loop macht Pause. Im Looper geht er mit „{0}“ weiter.", TourWort("Abspielen")), F.C("#FFC857")); tasten.Ziele.Clear(); tasten.InvalidateVisual(); oktavLeiste.Visibility = t == "Songs" || t == "Lernen" ? Visibility.Collapsed : Visibility.Visible; loopLeiste.Visibility = t == "Instrumente" ? Visibility.Visible : Visibility.Collapsed; studioLeiste.Visibility = t == "Studio" ? Visibility.Visible : Visibility.Collapsed; if (t == "Songs" || t == "Lernen") SetzeOktave(0);
        if (t == "Instrumente") ZeigeInstrumente(); else if (t == "Looper") ZeigeLooper(); else if (t == "Studio") { ZeigeStudio(); TourFragen(); } else if (t == "DJ-Set") ZeigeDj(); else if (t == "Songs") { if (gemerkt != null) { lied = gemerkt; langLied = gemerktLang; gemerkt = gemerktLang = null; } if (lied != null) ZeigeSpieler(); else ZeigeSongs(); } else ZeigeLektionen(); StudioTasten(); bool voll = fussVoll; FussPassen(); if (voll != fussVoll) KopfPassen(); if (t == "Instrumente") { UpdateLayout(); if (Math.Abs(inhalt.ActualHeight - heldHoehe) > 1) HeldZeigen(); } RaumNachWechsel(); // Vom Studio kommend ist die Seite erst jetzt so hoch, wie sie bleibt
    }

    // ---------- Hinweise und Fenster im Fenster ----------
    // Kurzer Hinweis über der Klaviatur, verschwindet von allein
    void HinweisWeg() { hinweis.BeginAnimation(OpacityProperty, null); hinweis.IsHitTestVisible = false; }
    void Hinweis(string symbol, string text, Color? farbe = null, string knopf = null, Action tu = null) {
#if NETZ
        if (symbol == "ph-trash-bold" && knopf == null && Papierkorb.Neu) { knopf = "Zurückholen"; tu = ZurueckHolen; } Papierkorb.Neu = false;
#endif
        text = Spr.T(text); var c = farbe ?? F.C("#FF7A59"); var t = Ui.Fett(text, 17, F.Dunkel); t.MaxWidth = knopf == null ? 600 : 520; /* sonst schneidet der Rand den Knopf ab */ hinweis.Child = Ui.Reihe(new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(10), Background = F.Pinsel(c), Child = Ui.Zeichen(symbol, 20, F.Dunkel) }, Ui.Rand(t, 12, 0, 0, 0)); if (knopf != null) { var b = Ui.Knopf(knopf, () => { HinweisWeg(); tu(); }); b.Margin = new Thickness(18, 0, 0, 0); ((StackPanel)hinweis.Child).Children.Add(b); } hinweis.IsHitTestVisible = knopf != null;
        hinweis.Margin = new Thickness(0, 0, 0, auftritt != null ? AuftrittFrei() : onno.UnterRand + (blatt.IsVisible ? 10 : 76)); // über Noten so tief wie möglich, dort ist das Blatt meist leer
        double dauer = knopf != null ? 7000 : 1400 + text.Length * 32; var a = new DoubleAnimationUsingKeyFrames(); a.KeyFrames.Add(new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(120))); a.KeyFrames.Add(new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(dauer))); a.KeyFrames.Add(new LinearDoubleKeyFrame(0, TimeSpan.FromMilliseconds(dauer + 350))); if (knopf != null) { var h = hinweis.Child; a.Completed += (s, e) => { if (hinweis.Child == h) hinweis.IsHitTestVisible = false; }; } hinweis.BeginAnimation(OpacityProperty, a);
    }
    // Arbeitsflächen gehen bei einem Klick daneben nicht zu. weg läuft, wenn sie mit Esc oder dem Kreuz geschlossen werden: Was schon da ist, darf nicht verloren sein
    bool deckeFest; Action deckeWeg; void DeckeFest(UIElement e, double breite, Action weg) { Decke(e, breite); deckeFest = true; deckeWeg = weg; }
    void Weglegen() { var w = deckeWeg; deckeWeg = null; deckeFest = false; if (w != null) w(); }
    void Decke(UIElement e, double breite) {
        DeckeWach(); Weglegen(); decke.Children.Clear(); var zu = new Border { Background = F.B("#CC060C14") }; zu.MouseLeftButtonUp += (s, x) => { if (!deckeFest) DeckeZu(); }; decke.Children.Add(zu);
        var x1 = Ui.Knopf("ph-x-bold", null, DeckeZu); x1.HorizontalAlignment = HorizontalAlignment.Right; x1.VerticalAlignment = VerticalAlignment.Top; x1.Margin = new Thickness(0, 16, 16, 0); x1.ToolTip = null;
        var g = new Grid(); var r = Ui.Rollen(new Border { Child = e, Padding = new Thickness(36, 32, 36, 32) }, F.cFlaeche, 26); g.Children.Add(r); g.Children.Add(x1);
        decke.Children.Add(new Border { Child = g, Background = F.Flaeche, CornerRadius = new CornerRadius(26), MaxWidth = breite, Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }); decke.Opacity = 0; decke.Visibility = Visibility.Visible; Ui.Blende(decke, 1, 140);
    }
    void DeckeZu() { DeckeWach(); Weglegen(); GeraetZu(); if (auswertung != null) { auswertung = null; decke.Visibility = Visibility.Collapsed; decke.Children.Clear(); stimmFolge.Clear(); ruheSeit = onnoLetzt = Jetzt; if (!Program.Test) OnnoGleich(1.2, () => { if (!laeuft && decke.Visibility != Visibility.Visible && OnnoArt == 0) NeuerHut(); }); return; } if (automat != null) { RundeSichern(); Spielzeit.Ablegen(); automat = null; klang.Regler(0, 11, 127); ZeigeTeestube(stubeTab); return; } RaumLaden(); decke.Visibility = Visibility.Collapsed; decke.Children.Clear(); lampen.Clear(); if (stube != null) { stube.Still(); stube = null; stimmFolge.Clear(); ruheSeit = onnoLetzt = Jetzt; } }
    void DesktopSymbol() {
        try {
            var typ = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(typ); var exe = System.Reflection.Assembly.GetExecutingAssembly().Location; Func<object, string, System.Reflection.BindingFlags, object[], object> ruf = (o, n, f, p) => o.GetType().InvokeMember(n, f, null, o, p);
            var l = ruf(sh, "CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Person.Programm.Replace('’', '\'') + ".lnk") });
            ruf(l, "TargetPath", System.Reflection.BindingFlags.SetProperty, new object[] { exe }); ruf(l, "WorkingDirectory", System.Reflection.BindingFlags.SetProperty, new object[] { Path.GetDirectoryName(exe) }); ruf(l, "Save", System.Reflection.BindingFlags.InvokeMethod, null); Hinweis("ph-check-bold", "Das Symbol liegt jetzt auf dem Desktop.", F.C("#6FD08C"));
        } catch (Exception) { Hinweis("ph-x-bold", "Das Symbol ließ sich nicht anlegen. Macht nichts, das Programm läuft auch ohne.", F.C("#FF5D6C")); }
    }

    // ---------- Töne ----------
    readonly Dictionary<Key, int> pcTasten = new Dictionary<Key, int>();
    void TasteUnten(object s, KeyEventArgs e) {
        if (titel != null) { if (e.Key != Key.LeftAlt && e.Key != Key.RightAlt && e.Key != Key.System) { e.Handled = true; if (!e.IsRepeat) titel.Los(); } return; }
        if (AnfangTaste(e.Key, e.IsRepeat)) { e.Handled = true; return; } if (SuchTaste(e)) return;
        if (Keyboard.FocusedElement is TextBox && e.Key != Key.Escape) return; // wer tippt, will tippen
        if (RaumTippt(e) || AuftrittTaste(e) || StudioLeer(e) || RedeTaste(e) || DjTaste(e)) return;
        if (auswertung != null && Keyboard.Modifiers == ModifierKeys.None) { if (e.Key == Key.Space || e.Key == Key.Enter) { e.Handled = true; if (!e.IsRepeat && !auswertung.Klick() && auswertung.Uhr > .8) auswertung.Nochmal(); return; } if (e.Key == Key.Escape) { e.Handled = true; DeckeZu(); return; } }
        if (!(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase) && RaumTaste(e.Key, Keyboard.Modifiers)) { e.Handled = true; return; } if (stube != null && schau != null && (e.Key == Key.Escape || e.Key == Key.Left || e.Key == Key.Right)) { if (e.Key == Key.Escape) SchauZu(); else Blaettern(e.Key == Key.Left ? -1 : 1); e.Handled = true; return; } if (e.Key == Key.Escape && decke.Visibility == Visibility.Visible) { DeckeZu(); e.Handled = true; return; }
        if (KlangTaste(e)) { e.Handled = true; return; } // PultKlang.cs
        if (automat != null && Keyboard.Modifiers == ModifierKeys.None) { if (automat.Steht || e.Key == Key.Space || e.Key == Key.Enter || e.Key == Key.Up && automat.Zustand != "spiel") { e.Handled = true; if (!e.IsRepeat) automat.Knopf(); return; } if (e.Key == Key.Left || e.Key == Key.Right || e.Key == Key.Up || e.Key == Key.Down) { e.Handled = true; return; } int k = PcNr(e.Key), n = Ton.SpielVon + 2 + k * Math.Max(1, (Ton.SpielBis - Ton.SpielVon - 1) / 15); if (k >= 0) { e.Handled = true; if (!e.IsRepeat && !pcTasten.ContainsKey(e.Key)) { if (automat.Spiel is SpielKrabben) n = 60 + k; pcTasten[e.Key] = n; An(n, Anschlag); } } return; } if (Keyboard.Modifiers != ModifierKeys.None || decke.Visibility == Visibility.Visible) return; if (e.Key == Key.Escape) { if (!e.IsRepeat && Zurueck()) e.Handled = true; return; }
        if (!e.IsRepeat && lied == null && MitteTaste(e.Key)) { e.Handled = true; return; }
        if (e.Key == Key.Space) { e.Handled = true; if (!e.IsRepeat) { if (lied != null) Start(); else if (tab == "Studio") StudioSpiel(); else if (tab == "DJ-Set") DjSpiel(); else if (tab == "Instrumente" || tab == "Looper") LoopKnopf(); } return; }
        int i = PcNr(e.Key); if (i < 0) return; TastaturDa(); e.Handled = true; if (e.IsRepeat || pcTasten.ContainsKey(e.Key)) return; int m = pcAb + i; if (m < 0 || m > 127) return; pcTasten[e.Key] = m; int alter = Environment.TickCount - e.Timestamp; An(m, 96, alter > 0 && alter < 300 ? alter : 0);
    }
    void An(int m, int v, int alter = 0) { long wann = Uhrzeit - alter; double wo = LiedStelle(wann); Aus(m); klingt[m] = klang.TasteAn(m, v); staerke = v; NachTon(m, wann, wo); } // alter: vor so vielen Millisekunden gedrückt
    void Aus(int m) { int t; if (klingt.TryGetValue(m, out t)) { klang.TasteAus(m, t); klingt.Remove(m); tasten.Unten.Remove(m); SongLos(m); TasteLos(m); } tasten.Unten.Remove(m); TonText(); tasten.InvalidateVisual(); }
    int programmNr = -1, letzterKanal = -1; static readonly string[] lieblinge = { "Flügel", "80er E-Piano", "Kirchenorgel", "Akkordeon", "Harfe", "Spieluhr", "Handpan", "Gitarre", "Rockgitarre", "Geige", "Chor", "Panflöte", "Saxophon", "Schlagzeug", "Videospiel", "Weltraum" };
    Instrument Liebling(int kanal) { return instrumente.FirstOrDefault(i => i.Name == lieblinge[kanal]) ?? instrumente[Math.Min(kanal, instrumente.Count - 1)]; } // fehlen Klangdateien, sind es weniger als sechzehn
    readonly int[] midiTon = Enumerable.Repeat(-1, 128).ToArray(), midiAls = new int[128]; readonly long[] midiKanal = new long[128]; volatile bool pedal; // midiAls: als welche Taste sie gilt, wenn das Programm das Keyboard um Oktaven rückt. midiKanal: Kanäle, auf denen sie gerade liegt
    void Spaeter(Action a) { Dispatcher.BeginInvoke(a, DispatcherPriority.Input); }
    // Läuft im MIDI-Thread: Klang sofort, Anzeige danach
    void Midi(int s, int a, int b) {
        if (RuheMidi(s, a, b) || DjMidi(s, a, b)) return;
        var q = QuelleJetzt(); bool a500 = q.A500; double jetzt = Jetzt; if (s >= 0xF0) { if (!a500 && midi.MitTakt) return; Spaeter(() => { Lampe(s == 0xFC ? "stop" : "start"); if (Davor(s != 0xFC)) return; if (s == 0xFC) StoppKnopf(); else { if (s == 0xFB) LoopAbspielen(); else if (lied != null) Start(); else if (tab == "Studio") StudioSpiel(); else if (tab == "DJ-Set") DjSpiel(); else if (tab == "Instrumente" || tab == "Looper") LoopKnopf(); } }); return; }
        int typ = s >> 4, m = a; long auf = Bit(q, s & 15); if ((typ == 8 || typ == 9) && !NurTasten(q, typ, s & 15, a, b)) return; bool liegt = midiTon[a] >= 0, dieser = (midiKanal[a] >> 16 * q.Platz & 0xFFFF) != 0;
        // VALUE ohne PGM CHANGE verstellt am A-500S den Sendekanal. Das merkt man erst am nächsten Ton: Jede der 16 Stellungen ist ein Lieblingsinstrument.
        if (typ == 9 && b > 0 && a500) { int kanal = s & 15, alt = letzterKanal; letzterKanal = kanal; if (alt >= 0 && alt != kanal && !loop.NimmtAuf) { var i = Liebling(kanal); if (i != aktuell) { try { lock (klang) { wahlNr++; klang.Waehle(i); } } catch (Exception) { } Spaeter(() => { Lampe("kanal"); Waehle(i, true, true); }); } } }
        if (typ == 9 && b > 0) { long wann = Uhrzeit; double wo = LiedStelle(wann); if (liegt && !a500 && (midiKanal[a] & auf) == 0 && (dieser || jetzt - midiSeit[a] < .04)) { midiKanal[a] |= auf; return; } /* Digitalpianos schicken zwei Klänge übereinander auf zwei Kanälen, manche jeden Ton an zwei Anschlüssen: Das ist trotzdem ein Anschlag */ if (liegt) klang.TasteAus(midiAls[a], midiTon[a]); midiKanal[a] = liegt && !a500 ? midiKanal[a] | auf : auf; midiSeit[a] = jetzt; b = Geraet.Staerke(b); m = midiAls[a] = Verlegt(a); midiTon[a] = klang.TasteAn(m, b); Spaeter(() => { staerke = b; TonVon(q, a, m, jetzt); NachTon(m, wann, wo); }); }
        else if (typ == 8 || typ == 9) { long wann = Uhrzeit; double wo = LiedStelle(wann); if (!a500 && liegt && midiKanal[a] != auf && ((midiKanal[a] & auf) != 0 || !dieser)) { midiKanal[a] &= ~auf; return; } midiKanal[a] = 0; m = midiTon[a] >= 0 ? midiAls[a] : Verlegt(a); if (midiTon[a] >= 0) klang.TasteAus(m, midiTon[a]); midiTon[a] = -1; Spaeter(() => { if (!klingt.ContainsKey(m)) { tasten.Unten.Remove(m); if (tasten.Unten.Count == 0) allesLos = Jetzt; SongLos(m, wann, wo); TasteLos(m); TonText(); tasten.InvalidateVisual(); } }); }
        else if (typ == 12 && !a500) MidiProgramm(a);
        else if (typ == 12) Spaeter(() => { Lampe("value"); int alt = programmNr; programmNr = a; WaehleNr(instrumente.IndexOf(aktuell) + (alt < 0 ? 1 : a - alt)); }); // PGM CHANGE + VALUE: von da weiterblättern, wo man gerade ist
        else if (typ == 11 && a == 7 && !midi.Frisch) Spaeter(() => { Lampe("laut"); laut.Value = laut.Maximum * b / 127; }); // VALUE im Start/Stop-Modus: Lautstärke
        else if (typ == 11 && a == 64) MidiPedal(b >= 64);
        else if (typ == 11 && (a == 120 || a == 121 || a == 123)) MidiStill(a);
        else if (typ == 11 && (a == 1 || a == 11 || a == 66 || a == 67 || a == 71 || a == 74 || a == 91 || a == 93)) { klang.MeinRegler(a, b); if (a == 1) Spaeter(() => Hebel(1, b)); if (a == 1 || a == 11) Spaeter(() => Lampe(a == 1 ? "rad" : "pedal")); }
        else if (typ == 14) { klang.MeinRad(b << 7 | a); Spaeter(() => { if (!Geraet.Hebel && Math.Abs((b << 7 | a) - 8192) > 900) Geraet.MerkeHebel(); Hebel(0, b << 7 | a); Lampe("rad"); }); }
    }
    // Alles loslassen, was das Keyboard gerade hält: Tasten, Pedal, Hebel
    void MidiLoslassen() { for (int i = 0; i < 128; i++) if (midiTon[i] >= 0) { klang.TasteAus(midiAls[i], midiTon[i]); midiTon[i] = -1; midiKanal[i] = 0; tasten.Unten.Remove(midiAls[i]); TasteLos(midiAls[i]); } klang.MeinRegler(64, 0); pedal = false; klang.MeinRegler(1, 0); klang.MeinRad(8192); hebelX = hebelY = 0; hebelMitte = true; TonText(); tasten.InvalidateVisual(); }
    void NachTon(int m, long wann = -1, double wo = double.NaN) { tasten.Unten.Add(m); if (GeraetTon(m)) return; if (titel != null) { titel.Los(); tasten.InvalidateVisual(); return; } if (anfang != null) { AnfangTon(m); return; } if (automat != null) { ruheSeit = Jetzt; automat.Ton(m, staerke); return; } Uebezeit.Ton(Jetzt, DateTime.Now); TonText(); OnnoHoert(m, false); if (lied != null) SongTon(m, wann, wo); else if (tab == "Lernen") LektionTon(m); tasten.InvalidateVisual(); }
    void TonText() { if (mini != null) mini.InvalidateVisual(); ton.Text = string.Join("   ", tasten.Unten.OrderBy(x => x).Select(x => TasteName(klang.Gerutscht, x)).Distinct().ToArray()); }
    int falscheOktave; void OktavePruefen(bool andere) { falscheOktave = andere ? falscheOktave + 1 : 0; if (falscheOktave >= 2) OktavHinweis(); }
    void OktavHinweis() { if ((DateTime.Now - oktavHinweis).TotalSeconds < 6) return; oktavHinweis = DateTime.Now; Hinweis("ph-piano-keys-fill", OktavRat(), F.C("#FFC857")); }
    void Rot(int m) { if (lied == null) OktavePruefen(tasten.Ziele.Keys.Any(k => k != m && (k - m) % 12 == 0)); if (onno != null) onno.V.Ton(true); tasten.Falsch[m] = DateTime.Now.AddMilliseconds(260); var u = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) }; u.Tick += (s, e) => { u.Stop(); tasten.InvalidateVisual(); }; u.Start(); }

    // ---------- Oktaven: Der Bildschirm wandert mit, wenn am Keyboard OCTAVE gedrückt wird ----------
    void SetzeOktave(int n) {
        n = Math.Max(OktavSpuerer.Unten, Math.Min(OktavSpuerer.Oben, n)); foreach (var m in klingt.Keys.ToArray()) if (!pcTasten.ContainsValue(m)) Aus(m); OktaveGilt(n);
    }
    DateTime oktavHinweis;
    // OCTAVE selbst meldet das Keyboard nicht, erst die nächsten Töne sind verschoben. Der Spürer schließt daraus auf die Stellung.
    readonly OktavSpuerer spuerer = new OktavSpuerer(); double allesLos = -9;
    void ZeigeOktaveVon(int m) {
        if (Geraet.Gross) { AusschnittFolgt(m); return; } if (automat != null && m >= Ton.Von && m <= Ton.Bis) return; // in den Spielen sind weite Sprünge nach einer Pause das normale Zielen
        int stufe = spuerer.Hoere(m - Ton.Lage, tasten.Unten.Count == 0 ? Jetzt - allesLos : 0); if (m >= Ton.Von && m <= Ton.Bis) { if (lied == null && (tab == "Instrumente" || tab == "Looper" || tab == "Studio" || tab == "DJ-Set") && stufe != oktavStufe) SetzeOktave(stufe); return; }
        if (lied != null || tab == "Lernen" && UebungLaeuft) { if (lied == null || !Fernton(m, T)) OktavHinweis(); return; }
        SetzeOktave(stufe);
    }

    // ---------- Keyboard ----------
    readonly Dictionary<string, Border> lampen = new Dictionary<string, Border>();
    void Lampe(string n) { Border b; if (!lampen.TryGetValue(n, out b)) return; b.Background = new SolidColorBrush(F.C("#6FD08C")); b.Background.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(F.C("#2C4358"), TimeSpan.FromMilliseconds(1600))); }
    void Status(string symbol, string text, Brush farbe) { if (verbunden == text) return; verbunden = text; status.Children.Clear(); var t = Ui.Text(text, 14, F.Text); t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; status.Children.Add(Ui.Zeichen(symbol, 18, farbe)); status.Children.Add(Ui.Rand(t, 9, 0, 0, 0)); KopfPassen(); }
    // Windows meldet jede Änderung an den Geräten. Auch wenn das Keyboard gleich wieder da ist, muss es neu geöffnet werden.
    DispatcherTimer geraete; IntPtr Fensterpost(IntPtr h, int m, IntPtr w, IntPtr l, ref bool erledigt) { if (m == 0x219 && (int)w == 7) GeraeteNeu(); if (m == 0x112 && (w.ToInt64() & 0xFFF0) == 0xF140 && WachBleiben) erledigt = true; /* SC_SCREENSAVE: kein Bildschirmschoner mitten im Lied */ return IntPtr.Zero; }
    void GeraeteNeu() { if (Program.Test) return; if (geraete == null) { geraete = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; geraete.Tick += (s, e) => { if (midiTon.Any(x => x >= 0) && midi.Namen.Count > 0 && ++geduld < 5) return; geduld = 0; geraete.Stop(); midi.Erneuern(); MidiPruefen(); }; } geraete.Stop(); geraete.Start(); }
    int geduld;
    void MidiPruefen() {
        if (midi.Abgegeben) return; bool vorher = midi.Namen.Count > 0; if (!midi.Pruefe() && verbunden != "") return;
        MidiLoslassen(); QuellenNeu(); programmNr = letzterKanal = -1; spuerer.Setze(0); if (automat != null) SpielHilfe();
        GeraetMelden(vorher);
    }
    static T Breit<T>(T e, double b) where T : FrameworkElement { e.MaxWidth = b; return e; }
    static Border Nummer(int n) { return new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = F.Akzent, Child = new TextBlock { Text = n.ToString(), Foreground = F.Dunkel, FontWeight = FontWeights.Bold, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; }
}

// Errät, wie OCTAVE am Keyboard steht: merkt sich für jede Stellung, wie gut die gehörten Töne dazu passen
class OktavSpuerer {
    public const int Unten = -4, Oben = 5; readonly double[] p = new double[Oben - Unten + 1]; int davor = -1; public int Stufe; public static double Huerde = 200, Kurz = 1.25, Lang = .9;
    public OktavSpuerer() { Setze(0); }
    public void Setze(int n) { for (int i = 0; i < p.Length; i++) p[i] = i + Unten == n ? 1 : .0001; Stufe = n; davor = -1; }
    public int Hoere(int m, double pause) {
        var q = new double[p.Length]; double summe = 0;
        for (int n = 0; n < p.Length; n++) { int lage = m - Ton.Min - 12 * (n + Unten), weit_ = Ton.Max - Ton.Min; if (lage < 0 || lage > weit_) continue; double mitte = Math.Exp(-Math.Pow((lage - weit_ / 2.0) / (22 * weit_ / 48.0), 2) / 2);
            for (int a = 0; a < p.Length; a++) { int weit = Math.Abs(n - a), weg = davor < 0 ? 5 : Math.Abs(m - davor - 12 * (n - a)); double wechsel = weit == 0 ? .9 : (pause > .35 ? .05 : .0006) / Math.Sqrt(weit) * mitte; q[n] += p[a] * wechsel * (Math.Exp(-weg / 4.0) + .02 + (weg == 0 && pause > .35 ? 8 : 0)); } summe += q[n]; } if (summe <= 0) return Stufe; // außerhalb von allem, was dieses Keyboard schicken könnte
        bool sprung = davor >= 0 && m != davor && (m - davor) % 12 == 0 && pause > Lang; davor = m; int best = 0; for (int n = 0; n < p.Length; n++) { p[n] = q[n] / summe + 1e-7; if (p[n] > p[best]) best = n; } if (p[best] > p[Stufe - Unten] * (sprung ? Kurz : Huerde)) Stufe = best + Unten; return Stufe; }
}
}
