// Der Reiter „Klang“: links das Klangfeld, daneben die vier Regler, rechts Klänge zum Aussuchen, die eigenen und alles Weitere. Was hier gedreht wird, hört man sofort, auch auf den eigenen Tasten
// Rahmen: RahmenKlang.cs ruft KlangInhalt. Feld und Regler: KlangFeld.cs. Klänge, Aufnahmen und Schlagzeug: KlangMeine.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    KlangFeld klangFeld; readonly List<KlangRegler> klangRegler = new List<KlangRegler>(); string klangReiter = "klaenge"; bool klangHier; int klangSpur = -1; Border klangRechts; CheckBox klangHierKnopf, klangPumpKnopf;
    static double KlangZeile { get { return Daumen.Hat ? 46 : 44; } } double KlangInhaltHoch { get { return Math.Max(4 * KlangZeile, (Daumen.Hat ? 50 : 40) + 136); } }

    // ---------- Aufbau ----------
    FrameworkElement KlangInhalt(int n) {
        spurGezeigt = n; klangRegler.Clear(); klangFeld = null; klangRechts = null; if (n < 0 || n >= studio.Spuren.Count) return new Border(); klangSpur = n; SpurAufTasten(n);
        var g = new Grid { Margin = new Thickness(2, 0, 2, 0) }; for (int i = 0; i < 3; i++) g.ColumnDefinitions.Add(new ColumnDefinition()); Action teile = () => { for (int i = 0; i < 2; i++) g.ColumnDefinitions[i].Width = new GridLength(KlangSpalte(i)); }; teile();
        // Fenster oder Leisten ändern sich: Spalten nachziehen und rechts neu anordnen, das Feld selbst bleibt dabei stehen
        g.SizeChanged += (s, e) => { if (Math.Abs(e.NewSize.Width - klangWeit) < 3) return; klangWeit = e.NewSize.Width; teile(); var r0 = klangRechts; Dispatcher.BeginInvoke(new Action(() => { if (klangRechts == r0) { KlangRechtsZeigen(); KlangFrisch(); } })); };
        klangFeld = new KlangFeld { ToolTip = Daumen.Hat ? null : Tipp("Zieh den Punkt in eine Ecke. Doppelklick: zurück in die Mitte"), Geaendert = (x, y) => KlangStell("x", x, "y", y), Anfasst = () => KlangAnfassen(true), Los = KlangFertig }; g.Children.Add(klangFeld);
        var r = new System.Windows.Controls.Primitives.UniformGrid { Columns = 1, Margin = new Thickness(10, 0, 6, 0) }; Grid.SetColumn(r, 1); g.Children.Add(r); foreach (var was in new[] { "hell", "anfang", "ende", "wackeln" }) r.Children.Add(KlangReglerNeu(was));
        klangRechts = new Border { Margin = new Thickness(6, 0, 0, 0) }; Grid.SetColumn(klangRechts, 2); g.Children.Add(klangRechts); KlangRechtsZeigen(); KlangFrisch(); return g; }
    double klangWeit; double KlangSpalte(int i) { double b = klangWeit > 300 ? klangWeit : 760; return i == 0 ? Math.Max(210, Math.Min(400, b * .3)) : Math.Max(190, Math.Min(320, b * .26)); } double KlangRechtsBreit { get { return (klangWeit > 300 ? klangWeit : 760) - KlangSpalte(0) - KlangSpalte(1) - 14; } }
    static readonly Dictionary<string, string[]> klangWorte = new Dictionary<string, string[]> { // Wort, Bild, Farbe, was er tut
        { "hell", new[] { "Hell", "ph-sun-fill", "#FFC857", "Links dunkel wie unter Wasser, rechts hell" } }, { "anfang", new[] { "Anfang", "ph-caret-right-bold", "#7DD181", "Links ist der Ton sofort da, rechts kommt er langsam" } }, { "ende", new[] { "Ende", "ph-stop-fill", "#F2708A", "Links hört er sofort auf, rechts klingt er lange nach" } }, { "wackeln", new[] { "Wackeln", "ph-wave-sine-bold", "#5CC8D7", "Links ruhig, rechts wackelt er" } },
        { "laut", new[] { "Laut", "ph-speaker-high-fill", "#FF7A59", "Wie laut die Spur ist" } }, { "hall", new[] { "Hall", "st-hall", "#B79CF2", "Wie in einer großen Kirche" } }, { "echo", new[] { "Echo", "st-echo", "#5CC8D7", "Jeder Ton kommt ein paar Mal wieder" } }, { "schweben", new[] { "Schweben", "ph-wave-sine-bold", "#7DD181", "Klingt breit und verträumt" } } };
    KlangRegler KlangReglerNeu(string was) {
        var w = klangWorte[was]; KlangRegler k = null; k = new KlangRegler { Was = was, Wort = Spr.T(w[0]), Zeichen = w[1], Farbe = F.C(w[2]), Von = was == "hell" || was == "anfang" || was == "ende" || was == "wackeln" ? -1 : 0, Bis = was == "laut" ? 1.3 : 1, Neutral = was == "laut" ? 1 : 0, MinHeight = Daumen.Hat ? 46 : 38, ToolTip = Daumen.Hat ? null : Ui.Text(Spr.Roh(Spr.T(w[3]) + ". " + Spr.T("Lange drücken: Ein Regler an deinem Keyboard übernimmt ihn")), 13, F.Dunkel) };
        k.Anfasst = () => KlangAnfassen(false); k.Geaendert = v => KlangStell(was, v); k.Los = KlangFertig; k.Lernen = () => KlangLernen(was); klangRegler.Add(k); return k; }
    static readonly string[][] klangReiterListe = { new[] { "klaenge", "Klänge" }, new[] { "meine", "Meine" }, new[] { "mehr", "Mehr" } };
    void KlangRechtsZeigen() {
        if (klangRechts == null) return; klangRegler.RemoveAll(x => x.Von == 0); klangPumpKnopf = klangHierKnopf = null; double z = Daumen.Hat ? 44 : 34; var kopf = new DockPanel { Height = z, LastChildFill = false, Margin = new Thickness(0, 0, 0, 6) };
        foreach (var x in klangReiterListe) { var k = x[0]; bool ja = k == klangReiter; var b = Ui.Knopf(x[1], () => { klangReiter = k; KlangRechtsZeigen(); KlangFrisch(); }); b.Height = z; b.MinWidth = z; b.FontSize = 13.5; b.Padding = new Thickness(KlangRechtsBreit < 330 ? 7 : 11, 0, KlangRechtsBreit < 330 ? 7 : 11, 0); b.Margin = new Thickness(0, 0, 4, 0); b.Tag = new CornerRadius(10); b.Background = ja ? F.B("#4A657E") : F.Hoch; b.Foreground = ja ? F.Text : F.Text2; DockPanel.SetDock(b, Dock.Left); kopf.Children.Add(b); }
        Action<string, string, Action> k2 = (s, t, a) => { var b = LeistenKnopf(s, t, a); b.Width = b.Height = z; b.Background = F.Hoch; b.Margin = new Thickness(4, 0, 0, 0); DockPanel.SetDock(b, Dock.Right); kopf.Children.Add(b); }; k2("st-herz", "In „Meine Klänge“ legen", () => KlangMerken()); k2("st-wuerfel", "Überrasch mich", KlangWuerfeln);
        var d = new DockPanel(); DockPanel.SetDock(kopf, Dock.Top); d.Children.Add(kopf); d.Children.Add(klangReiter == "mehr" ? KlangMehr() : klangReiter == "meine" ? KlangMeine() : KlangAuswahl()); klangRechts.Child = d; }
    FrameworkElement KlangMehr() {
        var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 }; foreach (var was in new[] { "laut", "hall", "echo", "schweben" }) { var r = KlangReglerNeu(was); r.WortBreit = Math.Max(was == "echo" || was == "laut" ? 40 : 74, Math.Min(80, StudioBild.Breite(r.Wort, 14) + 6)); r.Height = Daumen.Hat ? 46 : 42; g.Children.Add(r); }
        double z = Daumen.Hat ? 44 : 36; var w = new WrapPanel { Margin = new Thickness(4, 4, 0, 0) }; Func<string, string, Action<bool>, CheckBox> s = (t, tipp, a) => { var c = new CheckBox { Content = Ui.Text(t, 13.5), MinHeight = z, Margin = new Thickness(0, 0, 14, 0), ToolTip = Tipp(tipp), VerticalContentAlignment = VerticalAlignment.Center }; c.Click += (o, e) => a(c.IsChecked == true); w.Children.Add(c); return c; };
        klangPumpKnopf = s("Pumpen", "Der Klang macht jeder großen Trommel kurz Platz und atmet wieder auf", an => { KlangAnfassen(false); KlangStell("pumpen", an ? .7 : 0); KlangFertig(); }); klangHierKnopf = s(KlangHierWort(), "Alles, was du jetzt drehst, gilt nur in diesem Teil vom Song", KlangHierSchalten);
        var zu = Ui.Knopf("ph-arrow-counter-clockwise-bold", "Alles in die Mitte", KlangMitte); zu.FontSize = 13; zu.Height = z; zu.Padding = new Thickness(10, 0, 12, 0); zu.ToolTip = Tipp("Feld und Regler zurück, so wie der Klang gebaut ist"); w.Children.Add(zu); return Ui.Rollen(Ui.Spalte(g, w), F.C("#152536")); }
    string KlangHierWort() { var t = TeilJetzt; return t == null || studio.SongTeile.Count < 2 ? Spr.T("Nur in diesem Teil") : Spr.F("Nur hier: {0}", TeileLeiste.Titel(t)); }

    // ---------- Werte: von der ganzen Spur oder nur aus dem gewählten Teil ----------
    SongTeil KlangTeilHier { get { if (!klangHier || studio.SongTeile.Count < 2) return null; return LiveAn ? studio.Live.Fuehrt : TeilNr(teileLeiste.Wahl); } }
    static double KlangVon(StudioSpur s, string was) { var g = s.Dreh; switch (was) { case "laut": return s.Laut; case "hall": return s.Hall; case "echo": return s.Echo; case "schweben": return s.Schweben; case "pumpen": return s.Pumpen; case "hell": return s.Hell; case "anfang": return g == null ? 0 : g.Anfang; case "ende": return g == null ? 0 : g.Ende; case "wackeln": return g == null ? 0 : g.Wackeln; case "x": return g == null ? .5 : g.X; case "y": return g == null ? .5 : g.Y; } return 0; }
    static void KlangSetz(StudioSpur s, string was, double v) { switch (was) { case "laut": s.Laut = v; break; case "hall": s.Hall = v; break; case "echo": s.Echo = v; break; case "schweben": s.Schweben = v; break; case "pumpen": s.Pumpen = v; break; case "hell": s.Hell = v; break; default: s.Dreh = Klangdreh.Neu(s.Dreh, g => { if (was == "anfang") g.Anfang = v; else if (was == "ende") g.Ende = v; else if (was == "wackeln") g.Wackeln = v; else if (was == "x") g.X = v; else if (was == "y") g.Y = v; }); break; } }
    // So klingt die Spur gerade, samt dem, was nur in diesem Teil gilt
    StudioSpur KlangStand(int n) { var s = studio.Spuren[n]; var t = KlangTeilHier; if (t == null) return s; var b = studio.Bausteine.FirstOrDefault(x => x.Spur == n && x.Fein != null && x.Fein.HatHier && x.Start >= t.Start - 1e-6 && x.Start < t.Ende - 1e-6); return b == null ? s : b.Fein.Hier(s); }
    bool klangGemerkt; readonly Dictionary<string, double> klangWartet = new Dictionary<string, double>(); double klangGestellt;
    void KlangStell(string was, double v, string was2 = null, double v2 = 0) {
        int n = klangSpur; if (n < 0 || n >= studio.Spuren.Count) return; var s = KlangStand(n); if (Math.Abs(KlangVon(s, was) - v) < 5e-4 && (was2 == null || Math.Abs(KlangVon(s, was2) - v2) < 5e-4) && klangWartet.Count == 0) return; if (!klangGemerkt) { studio.Merke(); klangGemerkt = true; }
        if (KlangTeilHier == null) { KlangSetz(studio.Spuren[n], was, v); if (was2 != null) KlangSetz(studio.Spuren[n], was2, v2); studio.Regle(); strahl.InvalidateVisual(); }
        else { klangWartet[was] = v; if (was2 != null) klangWartet[was2] = v2; if (Jetzt - klangGestellt > .06) KlangHierStellen(); } // schneidet Bausteine und rechnet den Song neu, darum nicht bei jeder kleinen Bewegung
        if (klangFeld != null) { klangFeld.Hell = was == "hell" ? v : klangFeld.Hell; if (was == "anfang") klangFeld.Anfang = v; if (was == "ende") klangFeld.Ende = v; if (was == "wackeln") klangFeld.Wackeln = v; klangFeld.InvalidateVisual(); } KlangTasten(); }
    void KlangHierStellen() { var t = KlangTeilHier; klangGestellt = Jetzt; if (t != null) foreach (var x in klangWartet) studio.KlangHier(klangSpur, t, x.Key, x.Value); klangWartet.Clear(); }
    void KlangAnfassen(bool feld) { klangGemerkt = false; if (feld) KlangVorspiel(); }
    void KlangFertig() { if (klangWartet.Count > 0) KlangHierStellen(); if (klangGemerkt && KlangTeilHier != null) StudioNeu(); klangGemerkt = false; KlangStumm(); if (studioRueck != null) studioRueck.IsEnabled = studio.KannZurueck; KlangFrisch(); }
    void KlangMitte() { klangGemerkt = false; var t = KlangTeilHier; if (t != null) { studio.Merke(); foreach (var x in Fein.HierNamen) studio.KlangHier(klangSpur, t, x, double.NaN); StudioNeu(); KlangFertig(); return; } foreach (var x in new[] { "hell", "anfang", "ende", "wackeln" }) KlangStell(x, 0); KlangStell("x", .5, "y", .5); KlangFertig(); }
    void KlangHierSchalten(bool an) {
        if (an) { var t = TeilJetzt; if (studio.SongTeile.Count < 2) { an = false; Hinweis("ph-stack-fill", "Dein Song hat noch keine Teile.", cGelb, Uneingeteilt ? "In Teile aufteilen" : null, NeuerTeil); } else if (t == null || !studio.Bausteine.Any(b => b.Spur == klangSpur && b.Start < t.Ende - 1e-6 && b.Ende > t.Start + 1e-6)) { an = false; Hinweis("ph-stack-fill", "In diesem Teil spielt die Spur gar nicht.", cGelb); } else if (!LiveAn && teileLeiste.Wahl < 0) TeilWaehlen(studio.SongTeile.IndexOf(t), true); }
        klangHier = an; KlangFrisch(); }

    // Zeigt, was gerade gilt, ohne die Seite neu zu bauen. Wer gerade zieht, wird nicht gestört
    void KlangFrisch() {
        if (klangFeld == null || klangSpur >= studio.Spuren.Count || klangFeld.Haelt || klangRegler.Any(r => r.Haelt)) return; if (klangHier && KlangTeilHier == null) klangHier = false; var s = KlangStand(klangSpur); var i = SpurInstrument(klangSpur); foreach (var r in klangRegler) { double v = KlangVon(s, r.Was); bool lernt = klangLernt == r.Was; if (r.Wert != v || r.Lernt != lernt) { r.Wert = v; r.Lernt = lernt; r.InvalidateVisual(); } }
        var f = klangFeld; f.Mit = i == null ? null : i.Synth; f.Art = f.Mit == null ? "" : f.Mit.Art; f.Farbe = f.Mit == null && i != null ? F.Gruppe(i.Gruppe) : KlangFeld.FarbeVon(f.Art); f.Ecken = SynthRegler.EckWorte(i); f.X = KlangVon(s, "x"); f.Y = KlangVon(s, "y"); f.Hell = KlangVon(s, "hell"); f.Anfang = KlangVon(s, "anfang"); f.Ende = KlangVon(s, "ende"); f.Wackeln = KlangVon(s, "wackeln"); f.Unten = KlangTeilHier == null ? null : Spr.F("Nur hier: {0}", TeileLeiste.Titel(KlangTeilHier)); f.InvalidateVisual();
        if (klangPumpKnopf != null) klangPumpKnopf.IsChecked = KlangVon(s, "pumpen") > .01; if (klangHierKnopf != null) { klangHierKnopf.IsChecked = klangHier; ((TextBlock)klangHierKnopf.Content).Text = KlangHierWort(); } klangGezeigt = KlangSiegel(); }
    string klangGezeigt; string KlangSiegel() { var s = KlangStand(klangSpur); var i = SpurInstrument(klangSpur); return string.Join("|", new[] { "laut", "hall", "echo", "schweben", "pumpen", "hell", "anfang", "ende", "wackeln", "x", "y" }.Select(x => KlangVon(s, x).ToString("0.###")).ToArray()) + klangHier + (i == null ? "" : i.Name + i.Datei) + (teileLeiste == null ? 0 : teileLeiste.Wahl) + klangLernt + studio.SongTeile.Count; }

    // ---------- Die eigenen Tasten klingen wie die gewählte Spur ----------
    DispatcherTimer klangUhr2; double klangGeschaut; volatile bool klangHoert;
    void KlangTasten() { int n = strahl == null ? -1 : strahl.SpurWahl; bool da = tab == "Studio" && n >= 0 && n < studio.Spuren.Count; var i = da ? SpurInstrument(n) : null; if (i != null && (i.Name != aktuell.Name || i.Datei != aktuell.Datei)) i = null; klang.WieSpur(aktuell, i == null ? null : n == klangSpur ? KlangStand(n) : studio.Spuren[n]); }
    // Aus StudioTakt, bei jedem Bild. Wer das Studio verlässt, nimmt die Regler nicht mit
    void KlangTakt() {
        if (klangNummern == null) klangLernt = KlangNummern == null ? null : klangLernt; klangHoert = strahl.SpurWahl >= 0 && strahl.SpurWahl < studio.Spuren.Count; if (klangUhr2 == null) { KlangNaht.AlsInstrument = KlangInstrument.Aus; klangUhr2 = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; klangUhr2.Tick += (s, e) => { if (tab == "Studio") return; klangUhr2.Stop(); klangUhr2 = null; klangHoert = false; klangLernt = null; KlangStumm(); klang.WieSpur(aktuell, null); }; klangUhr2.Start(); }
        bool offen = feldArt == "klang" && klangFeld != null; if (offen) foreach (var r in klangRegler.ToList()) r.Takt(); if (klangWartet.Count > 0 && Jetzt - klangGestellt > .06) KlangHierStellen(); if (klangKeyboard > 0 && Jetzt - klangKeyboard > .9) { klangKeyboard = 0; KlangFertig(); } if (klangLernt != null && Jetzt - klangLerntSeit > 25) KlangLernenAus();
        KlangVorspielTakt(); if (Jetzt - klangGeschaut < .1) return; klangGeschaut = Jetzt; KlangTasten(); if (offen && klangSpur < studio.Spuren.Count && KlangSiegel() != klangGezeigt) KlangFrisch(); }

    // ---------- Vorspielen: Steht die Musik und liegt keine Taste, klingt beim Ziehen ein Ton, damit man hört, was man tut ----------
    readonly List<int> klangToene = new List<int>(); double klangTonSeit, klangTonBis; Instrument klangGleich; double klangGleichSeit;
    bool KlangStill { get { return !studio.Spielt && !studio.Wartet && !studio.NimmtAuf && tasten.Unten.Count == 0 && pcTasten.Count == 0; } }
    void KlangVorspiel() { klangGleich = null; KlangStumm(); if (!KlangStill || !klangDa) return; var s = aktuell.Synth; bool trommel = aktuell.Gruppe == StudioKasten.Trommeln; foreach (int t in trommel ? new[] { klangSchlagNr >= 0 ? SynthTrommeln.Tasten[klangSchlagNr] : 38 } : s != null && s.Art == "flaeche" ? new[] { 57, 60, 64 } : s != null && s.Art == "bass" ? new[] { 48 } : new[] { 60 }) { int x = trommel ? t : klang.Ton(t); klang.An(0, x, s != null && s.Art == "flaeche" ? 76 : 92); klangToene.Add(x); } klangTonSeit = Jetzt; klangTonBis = 0; }
    void KlangStumm() { foreach (int t in klangToene) klang.Aus(0, t); klangToene.Clear(); klangTonBis = 0; }
    // Ein kurzer Ton, sobald der neue Klang auf den Tasten liegt
    void KlangHoeren() { klangGleich = aktuell; klangGleichSeit = Jetzt; }
    void KlangVorspielTakt() {
        if (klangGleich != null) { if (klangGleich != aktuell || Jetzt - klangGleichSeit > 6 || !KlangStill) klangGleich = null; else if (klang.Liegt(0, aktuell)) { KlangTasten(); KlangVorspiel(); klangTonBis = Jetzt + .8; } }
        if (klangToene.Count == 0) return; if (klangTonBis > 0 && Jetzt > klangTonBis) KlangStumm(); else if (klangTonBis == 0 && Jetzt - klangTonSeit > .7 && klangFeld != null && klangFeld.Haelt && (aktuell.Gruppe == StudioKasten.Trommeln || aktuell.Synth != null && aktuell.Synth[Synth.Rest] < .3 || aktuell.Synth == null)) KlangVorspiel(); /* Gezupftes ist längst verklungen, also noch einmal */ }

    // ---------- Regler am Keyboard ----------
    // Ab Werk liegen die üblichen Nummern auf den vier Reglern. Wer einen eigenen will, drückt am Bildschirm lange und dreht dann am Keyboard
    static readonly string[] klangLernbar = { "hell", "anfang", "ende", "wackeln", "laut", "hall", "echo", "schweben" }; static readonly int[] klangWerk = { 74, 73, 72, 77, -1, 91, -1, 93 }; volatile int[] klangNummern; readonly int[] klangNeu = new int[8]; int klangDaNeu; string klangLernt; double klangLerntSeit, klangKeyboard; volatile bool klangLerntJetzt;
    // Je Nummer am Keyboard, welcher Regler. -1 = keiner
    int[] KlangNummern { get { var l = klangNummern; if (l != null) return l; l = Enumerable.Repeat(-1, 128).ToArray(); for (int i = 0; i < 8; i++) if (Stand.Hole("klangregler:" + klangLernbar[i]) == 0 && klangWerk[i] >= 0) l[klangWerk[i]] = i; for (int i = 0; i < 8; i++) { int n = Stand.Hole("klangregler:" + klangLernbar[i]) - 1; if (n >= 0 && n < 128) l[n] = i; } return klangNummern = l; } }
    // Läuft im MIDI-Faden. true: erledigt. Pedal, Bankwahl und „Alles aus“ bleiben, was sie sind
    bool KlangMidi(int a, int b) {
        if (a == 0 || a == 32 || a == 6 || a == 38 || a == 64 || a >= 96 && a <= 101 || a >= 120 || midi.Frisch) return false; if (klangLerntJetzt) { klangLerntJetzt = false; Spaeter(() => KlangGelernt(a, b)); return true; } var l = klangNummern; if (!klangHoert || l == null) return false; int i = l[a]; if (i < 0) return false;
        Interlocked.Exchange(ref klangNeu[i], b + 1); if (Interlocked.Exchange(ref klangDaNeu, 1) == 0) Spaeter(KlangVomKeyboard); return true; }
    void KlangVomKeyboard() {
        Interlocked.Exchange(ref klangDaNeu, 0); int n = strahl.SpurWahl; if (tab != "Studio" || n < 0 || n >= studio.Spuren.Count) return; bool offen = feldArt == "klang" && klangFeld != null; if (!offen) klangSpur = n; if (klangKeyboard == 0) { klangGemerkt = false; if (!offen) klangHier = false; }
        for (int i = 0; i < 8; i++) { int v = Interlocked.Exchange(ref klangNeu[i], 0) - 1; if (v < 0) continue; double w = i < 4 ? v == 64 ? 0 : v / 63.5 - 1 : i == 4 ? v / 127.0 * 1.3 : v / 127.0; var r = klangRegler.FirstOrDefault(x => offen && x.Was == klangLernbar[i]); if (r != null && r.Haelt) continue; bool erst = klangKeyboard == 0; klangKeyboard = Jetzt; KlangStell(klangLernbar[i], w); if (r != null) { r.Wert = w; r.InvalidateVisual(); } else if (erst) Hinweis(klangWorte[klangLernbar[i]][1], Spr.Roh(Spr.T(klangWorte[klangLernbar[i]][0]) + ": " + (studio.Spuren[n].Name ?? Anzeige.Von(aktuell)))); } }
    void KlangLernen(string was) { if (klangLernt == was) { KlangLernenAus(); HinweisWeg(); return; } var wort = Spr.T(klangWorte[was][0]); if (midi.Namen.All(x => x == Geraet.Mikro)) { Hinweis("ph-plugs-fill", Spr.F("Steck ein Keyboard mit Drehreglern an, dann kannst du „{0}“ darauf legen.", wort), cGelb); return; } klangLernt = was; klangLerntSeit = Jetzt; klangLerntJetzt = true; KlangFrisch(); Hinweis("ph-piano-keys-fill", Spr.F("Dreh jetzt an deinem Keyboard an dem Regler, der „{0}“ sein soll.", wort), cGruen, "Doch nicht", KlangLernenAus); }
    void KlangLernenAus() { klangLernt = null; klangLerntJetzt = false; KlangFrisch(); }
    void KlangGelernt(int nummer, int wert) {
        var was = klangLernt; if (was == null) return; klangLernt = null; var alt = klangLernbar.Select(x => Stand.Hole("klangregler:" + x)).ToArray(); int[] vor = KlangNummern; int ander = vor[nummer]; Stand.Setze("klangregler:" + was, nummer + 1); if (ander >= 0 && klangLernbar[ander] != was && Stand.Hole("klangregler:" + klangLernbar[ander]) == nummer + 1) Stand.Setze("klangregler:" + klangLernbar[ander], 0); klangNummern = null; KlangFrisch();
        Hinweis("ph-check-bold", Spr.F("„{0}“ liegt jetzt auf diesem Regler.", Spr.T(klangWorte[was][0])), cGruen, "Wieder lösen", () => { for (int i = 0; i < 8; i++) Stand.Setze("klangregler:" + klangLernbar[i], alt[i]); klangNummern = null; }); }
}
}
