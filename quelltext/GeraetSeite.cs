// Alles rund um das angeschlossene Keyboard: Anzeige oben rechts, Erststart-Einrichtung (tiefste und höchste Taste drücken) und die Seite „Dein Keyboard“
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Klavier {
// Kleines Bild eines Keyboards. Gedrückte Tasten leuchten
class MiniTasten : FrameworkElement {
    public Func<HashSet<int>> Unten; public int Von = 36, Bis = 84, Tief = -1, Hoch = -1, Zeig; public bool Fest; // Zeig: -1 tiefste, 1 höchste Taste hervorheben. Fest: nicht dem Gerät folgen
    // So breit wie der Platz, bei wenigen Tasten schmaler, damit sie nicht zu Kacheln werden
    public double Wunsch { get { return (Ton.Weiss(Fest ? Bis : Ton.Max) - Ton.Weiss(Fest ? Von : Ton.Min) + 1) * Height * .42; } } public MiniTasten() { HorizontalAlignment = HorizontalAlignment.Left; }
    protected override Size MeasureOverride(Size platz) { return new Size(Math.Min(platz.Width, Wunsch), Height); }
    static readonly Brush rand = F.B("#0F1B28"), weiss = F.B("#E9EEF2"), schwarz = F.B("#16222E");
    protected override void OnRender(DrawingContext d) {
        int von = Fest ? Von : Ton.Min, bis = Fest ? Bis : Ton.Max; double w = ActualWidth, h = ActualHeight; int n = Ton.Weiss(bis) - Ton.Weiss(von) + 1; double b = w / n, x0 = 0; d.DrawRoundedRectangle(rand, null, new Rect(x0 - 7, 0, b * n + 14, h), 8, 8); var u = Unten == null ? null : Unten();
        foreach (bool s in new[] { false, true }) for (int m = von; m <= bis; m++) { if (Ton.Schwarz(m) != s) continue; double x = x0 + (Ton.Weiss(m) - Ton.Weiss(von)) * b; var r = s ? new Rect(x - b * .3, 7, b * .6, (h - 14) * .6) : new Rect(x + .5, 7, Math.Max(1, b - 1), h - 14); bool an = u != null && u.Contains(m) || m == Tief || m == Hoch, soll = Zeig < 0 && m == von || Zeig > 0 && m == bis; d.DrawRoundedRectangle(an ? F.Akzent : soll ? F.Sonne : s ? schwarz : weiss, null, r, Math.Min(3, b * .2), Math.Min(3, b * .2)); if (!s && m == 60 && b > 5) d.DrawEllipse(an ? F.Dunkel : F.Akzent, null, new Point(x + b / 2, h - 14), Math.Min(3, b * .25), Math.Min(3, b * .25)); }
    }
}

partial class Fenster {
    class Einrichtung { public int Schritt, Tief, Hoch; public Border Kasten; public string Falsch; public bool Ohne; } // Schritt: 0 kein Keyboard, 1 tiefste, 2 höchste Taste, 3 fertig
    Einrichtung einrichten; MiniTasten mini; Border staerkeBalken; bool keyboardOffen;
    static string Kurz(string name) { name = Geraet.Sauber(name); if (name == Geraet.Mikro) return Spr.T("Klavier am Mikrofon"); return name.Length > 24 ? name.Substring(0, 23).TrimEnd() + "…" : name; }

    // ---------- An- und Abstecken ----------
    void GeraetMelden(bool vorher) {
        bool da = midi.Namen.Count > 0, warDa = Geraet.Da; string alt = Geraet.Name; bool anders = false; bool kannte = da && Geraet.Kannte(Geraet.Gemeint(midi.Namen)); if (da) anders = Geraet.Nimm(Geraet.Gemeint(midi.Namen)); else Geraet.Da = false; bool neues = da && (!warDa || alt != Geraet.Name); if (neues) GeraetFragen();
        if (da) Status(Geraet.IstMikro ? "ph-ear-fill" : "ph-plugs-connected-fill", Spr.Roh(Kurz(Geraet.Name)), F.Gut); else Status("ph-plugs-fill", midi.Belegt ? "Keyboard ist belegt" : "Keyboard anschließen", F.Falsch); tasten.Buchstabe = da || nurFinger ? null : (Func<int, string>)PcBuchstabe;
        if (!da && warDa && laeuft) { Pause(); if (alt != Geraet.Mikro) Hinweis("ph-plugs-fill", "Das Keyboard ist weg. Steck es wieder an, dann geht es hier weiter.", F.C("#FFC857")); }
        if (anders) { bool lief = laeuft; if (lief) Pause(); SetzeOktave(0); if (lied != null) VonVorn(); else if (lektion != null && nr < lektion.S.Length && !wartet) { LageSchritt(lektion.S[nr]); ZeigeSchritt(); } } else TastenZeigen();
        if (anders || da != warDa) ListeAuffrischen(); if (tab == "Instrumente" && IsLoaded) HeldZeigen(); if (einrichten != null) { if (neues || !da) { einrichten.Schritt = !da ? 0 : einrichten.Schritt == 0 ? 3 : 1; einrichten.Falsch = null; } EinrichtenZeigen(); } else if (keyboardOffen) ZeigeKeyboard();
        else { if (neues && IsLoaded && !Program.Test && titel == null && anfang == null) { if (Geraet.IstMikro) Hinweis("ph-ear-fill", "Ich höre deinem Klavier zu. Spiel einfach los.", F.C("#6FD08C")); else if (kannte || Geraet.Bekannt) Hinweis("ph-plugs-connected-fill", Spr.F("{0} ist verbunden.", Kurz(Geraet.Name)), F.C("#6FD08C")); else Hinweis("ph-plugs-connected-fill", NeuText(), F.C("#6FD08C"), Spr.T("Nachzählen"), () => EinrichtenLos(true)); } }
        tasten.InvalidateVisual();
    }
    // Ein unbekanntes Keyboard: Es geht sofort los, Nachzählen ist freiwillig
    static string NeuText() { return Spr.F("{0} ist verbunden, vermutlich mit {1} Tasten. Spiel einfach los.", Kurz(Geraet.Name), Geraet.Tasten); }
    // Nach dem Willkommen: das Keyboard kennenlernen, dann kommt Onno
    void GeraetZu() { einrichten = null; keyboardOffen = false; mini = null; staerkeBalken = null; pegelBalken = null; lauschText = null; }
    // Ein Ton, während die Seite offen ist. Wahr: gehört der Einrichtung
    bool GeraetTon(int m) { if (staerkeBalken != null) staerkeBalken.Width = Math.Max(4, staerke / 127.0 * 200); if (einrichten == null) return false; TonText(); tasten.InvalidateVisual(); EinrichtenTon(m - Ton.Lage); return true; }

    // ---------- Einrichten ----------
    void EinrichtenLos(bool zaehlen = true) { var e = new Einrichtung { Schritt = !Geraet.Da ? 0 : zaehlen ? 1 : 3, Tief = -1, Hoch = -1, Kasten = new Border { Width = 640 } }; Decke(e.Kasten, 712); keyboardOffen = false; einrichten = e; EinrichtenZeigen(); }
    void EinrichtenTon(int m) {
        var e = einrichten; if (e.Schritt == 0 || e.Schritt == 3) return; if (tonVon != null && tonVon.Roh != "" && tonVon.Name != Geraet.Name) { Geraet.Nimm(tonVon.Roh); Status("ph-plugs-connected-fill", Spr.Roh(Kurz(tonVon.Roh)), F.Gut); } e.Falsch = null;
        if (e.Schritt == 1) { e.Tief = m; e.Schritt = 2; EinrichtenZeigen(); return; }
        if (m == e.Tief) return; if (m < e.Tief) { e.Tief = m; EinrichtenZeigen(); return; } int n = m - e.Tief + 1; if (n < 8) { e.Falsch = Spr.T("Das waren erst ein paar Tasten. Drück die allerletzte ganz rechts."); EinrichtenZeigen(); return; }
        e.Hoch = m; if (!Stimmig(n)) e.Falsch = Spr.F("{0} Tasten wären ungewöhnlich. Hast du wirklich die beiden äußersten erwischt?", n); EinrichtenFertig(e.Tief, m); }
    static bool Stimmig(int n) { return Geraet.Groessen.Contains(n) || n == 36 || n == 44 || n == 48 || n == 54 || n == 64 || n == 85 || n == 97 || n == 102 || n == 108 || n == 128; }
    void EinrichtenFertig(int von, int bis) { Geraet.Merke(von, bis); MidiLoslassen(); spuerer.Setze(0); SetzeOktave(0); if (lied != null) VonVorn(); ListeAuffrischen(); einrichten.Schritt = 3; EinrichtenZeigen(); }
    // Tastenzahl von Hand gewählt: Wo sie liegen, sagt die Gewohnheit der Hersteller
    void EinrichtenZahl(int n) { einrichten.Falsch = null; int v = Geraet.Tiefste(n); if (einrichten.Schritt == 2 && einrichten.Tief >= 0) v = einrichten.Tief; EinrichtenFertig(v, v + n - 1); }

    void EinrichtenZeigen() {
        var e = einrichten; if (e == null) return; var l = new StackPanel(); e.Kasten.Child = l; mini = null; staerkeBalken = null; Action<string> kopf = t => l.Children.Add(Ui.Rand(Ui.Fett(t, 28), 0, 0, 44, 4)); Action<string, Brush, double> satz = (t, b, u) => l.Children.Add(Ui.Rand(Ui.Text(t, 16, b), 0, 0, 0, u));
        if (e.Schritt == 0) {
            if (midi.Belegt) { kopf("Das Keyboard ist belegt"); satz(BelegtText(), F.Text2, 16); satz("Hier geht es dann von allein weiter.", F.Text, 20); }
            else { kopf("Kein Keyboard da?"); satz("Ausprobieren geht mit Maus und Computertastatur. Zum Üben lohnt sich ein Keyboard, ein einfaches genügt. Darauf kommt es an:", F.Text2, 10); Kaufhilfe(l); satz("Hast du schon eins? Schalt es ein und steck das USB-Kabel an. Das Programm merkt es von allein.", F.Text, 20); }
            satz("Ein echtes Klavier ohne Kabel geht auch: Dann hört das Mikrofon zu.", F.Text2, 14); var ohne = Ui.Knopf("Erst mal ohne Keyboard", DeckeZu, true); ohne.HorizontalAlignment = HorizontalAlignment.Left; var lausch = LauschKnopf(); lausch.Margin = new Thickness(10, 0, 0, 0);
#if NETZ
            if (Online.App && !midi.Belegt) { var ohneKabel = BluetoothKnopf(); ohneKabel.Margin = new Thickness(10, 0, 0, 0); l.Children.Add(Ui.Rand(Ui.Reihe(ohne, lausch), 0, 0, 0, 10)); ohneKabel.Margin = new Thickness(0); l.Children.Add(ohneKabel); return; }
#endif
            l.Children.Add(Ui.Reihe(ohne, lausch)); return; }
        mini = new MiniTasten { Height = klein ? 84 : 100, Unten = () => tasten.Unten, Fest = e.Schritt != 3, Tief = e.Schritt == 2 ? e.Tief : -1 };
        if (e.Schritt == 3) {
            bool klar = Geraet.Bekannt; kopf(klar ? Spr.F("{0} Tasten, alles klar!", Geraet.Tasten) : Spr.T("Verbunden, los geht’s!")); satz(e.Falsch ?? (klar ? Spr.T("Der Bildschirm zeigt ab jetzt genau dein Keyboard. Der Punkt ist das mittlere C.") : NeuText()), e.Falsch != null ? F.Sonne : F.Text2, 14); l.Children.Add(mini); l.Children.Add(Ui.Rand(AnschlagWahl(), 0, 18, 0, 0)); l.Children.Add(Ui.Rand(DoppeltText(), 0, 14, 0, 22));
            var los = Ui.Knopf("Fertig", DeckeZu, true); var neu = Ui.Knopf(klar ? "Nochmal zählen" : "Tasten zählen", () => { einrichten.Schritt = 1; einrichten.Falsch = null; EinrichtenZeigen(); }); neu.Margin = new Thickness(10, 0, 0, 0); l.Children.Add(Ui.Reihe(los, neu)); return; }
        int n = Geraet.Schaetze(Geraet.Name); if (n == 0) n = 61; mini.Von = e.Schritt == 2 ? e.Tief : Geraet.Tiefste(n); mini.Bis = mini.Von + n - 1; if (Ton.Schwarz(mini.Bis)) mini.Bis++; mini.Zeig = e.Schritt == 1 ? -1 : 1;
        kopf("Wie viele Tasten hat es?"); satz(Spr.F(midi.Namen.Count > 1 ? "{1} Geräte sind verbunden. Drück einfach auf dem, das du spielen willst." : "{0} ist verbunden. Zweimal drücken, dann weiß das Programm Bescheid.", Kurz(Geraet.Name), midi.Namen.Count), F.Text2, 14);
        var pfeil = new System.Windows.Shapes.Path { Data = F.G("M0 0 L20 0 L10 13 Z"), Fill = F.Sonne, Width = 20, Height = 13 }; pfeil.HorizontalAlignment = e.Schritt == 1 ? HorizontalAlignment.Left : HorizontalAlignment.Right; pfeil.Margin = new Thickness(8, 0, 8, 4); var hub = new TranslateTransform(); pfeil.RenderTransform = hub; if (!Program.Test) hub.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-5, 2, TimeSpan.FromMilliseconds(520)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() }); var bahn = new Grid { Width = Math.Min(640, mini.Wunsch), HorizontalAlignment = HorizontalAlignment.Left }; bahn.Children.Add(pfeil); l.Children.Add(bahn); l.Children.Add(mini);
        l.Children.Add(Ui.Rand(Ui.Reihe(Nummer(e.Schritt), Ui.Rand(Ui.Fett(e.Schritt == 1 ? "Drück die tiefste Taste, ganz links." : "Und jetzt die höchste, ganz rechts.", 21), 14, 0, 0, 0)), 0, 18, 0, e.Falsch == null ? 20 : 8)); if (e.Falsch != null) satz(e.Falsch, F.Sonne, 14);
        l.Children.Add(Ui.Rand(Ui.Text("Oder such die Zahl aus:", 14, F.Text2), 0, 0, 0, 6)); var zahl = Ui.Wahl(Geraet.Groessen.Select(x => new[] { x.ToString(), Spr.Roh(x.ToString()) }).ToArray(), () => "", x => EinrichtenZahl(int.Parse(x))); zahl.Background = F.Hoch; zahl.HorizontalAlignment = HorizontalAlignment.Left; var weg = Ui.Knopf("Später", DeckeZu); weg.Background = Brushes.Transparent; weg.Foreground = F.Text2; weg.Margin = new Thickness(14, 0, 0, 0); l.Children.Add(Ui.Reihe(zahl, weg));
    }
    string BelegtText() { return Spr.F("„{0}“ ist angesteckt, aber ein anderes Programm benutzt es gerade. Schließ andere Musikprogramme und Browser-Seiten mit Klavier, dann ist es nach ein paar Sekunden frei.", Kurz(midi.Zu.FirstOrDefault() ?? "")); }
    // Worauf es beim Kauf ankommt, ohne Marken und ohne Preise
    void Kaufhilfe(StackPanel l) { Action<string, string, string> p = (z, t, i) => { var s = Ui.Spalte(Ui.Fett(t, 16.5), Ui.Text(i, 14.5, F.Text2)); s.MaxWidth = 560; l.Children.Add(Ui.Rand(Ui.Reihe(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = F.Hoch, Child = Ui.Zeichen(z, 21, F.Akzent), VerticalAlignment = VerticalAlignment.Top }, Ui.Rand(s, 14, 0, 0, 0)), 0, 0, 0, 12)); };
        p("ph-plugs-connected-fill", "USB-Anschluss", "Oft steht „USB-MIDI“ oder „USB to Host“ dabei. Auch viele Digitalpianos haben ihn."); p("ph-piano-keys-fill", "49 Tasten oder mehr", "Dann haben beide Hände Platz. 61 sind bequemer, 88 sind wie am Klavier. Mit 25 geht es nur einhändig gut."); p("ph-speaker-high-fill", "Anschlagdynamisch", "Fest gedrückt klingt laut, sanft gedrückt klingt leise. Steht manchmal als „Velocity“ in der Beschreibung."); }

    // ---------- Anschlag ----------
    FrameworkElement AnschlagWahl() {
        var w = Ui.Wahl(new[] { new[] { "1", Spr.T("Leicht", "anschlag") }, new[] { "0", Spr.T("Normal", "anschlag") }, new[] { "2", Spr.T("Schwer", "anschlag") } }, () => Geraet.Anschlag.ToString(), x => Geraet.MerkeAnschlag(int.Parse(x))); w.Background = F.Hoch; staerkeBalken = new Border { Height = 8, Width = 4, CornerRadius = new CornerRadius(4), Background = F.Akzent, HorizontalAlignment = HorizontalAlignment.Left }; var bahn = new Grid { Width = 200, Height = 8, Margin = new Thickness(16, 0, 0, 0) }; bahn.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = F.B("#2C4358") }); bahn.Children.Add(staerkeBalken);
        return Ui.Spalte(Ui.Rand(Ui.Fett(Spr.T("Anschlag", "keyboard"), 16), 0, 0, 0, 2), Ui.Rand(Ui.Text("Spiel ein paar Töne. Musst du fest drücken, damit es laut wird, nimm „Leicht“. Ist alles gleich laut, nimm „Schwer“.", 14.5, F.Text2), 0, 0, 0, 8), Ui.Reihe(w, bahn)); }
    static FrameworkElement DoppeltText() { return Ui.Text(Geraet.Gross ? "Klingt es doppelt? Dann spielt dein Klavier selbst mit. Dreh dort die Lautstärke herunter oder stell „Local Off“ ein." : "Klingt es doppelt? Dann spielt das Keyboard selbst mit. Dreh dort die Lautstärke herunter oder stell „Local Off“ ein.", 14.5, F.Text2); }

    // ---------- Seite „Dein Keyboard“, über den Namen oben rechts ----------
#if NETZ
    static Button BluetoothKnopf() { return Ui.Knopf("ph-plugs-connected-fill", "Bluetooth-Keyboard verbinden", () => Online.Bluetooth()); } // Das Fenster dafür bringt die App mit
    string TastenText() { switch (Netz.TastenNein) { case "apple": return "Auf iPhone und iPad kommt ein Browser nicht an Keyboards heran. Auf dem Bildschirm spielen geht trotzdem."; case "kann": return "Dieser Browser kommt nicht an Keyboards heran. Mit Chrome, Edge oder Firefox klappt es."; case "verboten": return "Der Browser lässt mich nicht an dein Keyboard. Klick links neben der Adresse auf das Symbol, erlaub dort MIDI-Geräte und lade die Seite neu."; case "kaputt": return "Der Browser findet gerade gar keine Keyboards. Steck deins neu ein und lade die Seite neu."; } return "Es ist gerade kein Keyboard verbunden. Fragt der Browser nach MIDI-Geräten, sag Ja."; }
    internal void TastenGefragt() { if (keyboardOffen) ZeigeKeyboard(false); }
    void ZeigeKeyboard() { ZeigeKeyboard(true); }
    void ZeigeKeyboard(bool fragen) {
        if (fragen && Netz.TastenNein == "") Netz.TastenFragen();
#else
    string TastenText() { return "Es ist gerade kein Keyboard verbunden."; }
    void ZeigeKeyboard() {
#endif
        lampen.Clear(); mini = null; staerkeBalken = null; var l = Ui.Spalte(Ui.Fett("Dein Keyboard", 30)); bool da = Geraet.Da, a500 = Geraet.A500, amOhr = Geraet.IstMikro;
        l.Children.Add(Ui.Rand(Ui.Text(!da ? midi.Belegt ? BelegtText() : TastenText() : amOhr ? Spr.T("Das Mikrofon hört deinem Klavier zu. Was du spielst, zählt in Songs und Übungen.") : a500 ? Spr.F("{0} ist verbunden. Probier die Knöpfe aus: Kommt etwas an, leuchtet der Punkt auf.", Kurz(Geraet.Name)) : Spr.F(Geraet.Bekannt ? "{0} ist verbunden, mit {1} Tasten." : "{0} ist verbunden, vermutlich mit {1} Tasten.", Kurz(Geraet.Name), Geraet.Tasten), 16, F.Text2), 0, 4, 40, a500 ? 2 : 14)); if (a500) l.Children.Add(Ui.Rand(Ui.Text("Diese Seite passt zum Cakewalk/Roland A-500S. Onnos Klavier ist kein Produkt von Roland.", 13, F.Text2), 0, 0, 40, 14));
        if (midi.Alle.Count > 1) { var alle = midi.Alle.Distinct().ToList(); var werte = new[] { new[] { "", "Alle zusammen" } }.Concat(alle.Select(x => new[] { x, Spr.Roh(Kurz(x)) })).ToArray(); var wahl = Ui.Wahl(werte, () => alle.FirstOrDefault(Geraet.Gewaehlt) ?? "", x => { Geraet.Waehle(x, alle); midi.Erneuern(); MidiPruefen(); }); wahl.Background = F.Hoch; wahl.HorizontalAlignment = HorizontalAlignment.Left; var rolle = new WrapPanel(); rolle.Children.Add(wahl); l.Children.Add(Ui.Rand(Ui.Fett("Welches möchtest du spielen?", 14, F.Sonne), 0, 0, 0, 6)); l.Children.Add(Ui.Rand(rolle, 0, 0, 0, 16)); }
        if (!da && !midi.Belegt) { int nr = 0; var schritte = new List<string> { "Schalt das Keyboard ein.", "Steck das USB-Kabel direkt an den Computer, nicht über einen Verteiler.", "Schließ andere Musikprogramme. Nach ein paar Sekunden steht oben rechts der Name des Keyboards." }; if (Geraet.Kannte("A-500S")) schritte.Insert(1, "Stell den kleinen Schalter ADVANCED DRIVER am Gerät auf OFF."); foreach (var t in schritte) l.Children.Add(Ui.Rand(Ui.Reihe(Nummer(++nr), Ui.Rand(Breit(Ui.Text(t, 16), 620), 14, 0, 0, 0)), 0, 5, 0, 5)); l.Children.Add(Ui.Rand(Ui.Text("Bluetooth: Windows reicht Keyboards ohne Kabel meist nicht an Programme wie dieses weiter. Mit dem USB-Kabel klappt es.", 14.5, F.Text2), 0, 10, 40, 0));
#if NETZ
            if (Online.App) { var bt = BluetoothKnopf(); bt.HorizontalAlignment = HorizontalAlignment.Left; l.Children.Add(Ui.Rand(bt, 0, 12, 0, 0)); }
#endif
        }
        if (da) { mini = new MiniTasten { Height = 76, Unten = () => tasten.Unten }; l.Children.Add(mini); if (!amOhr) { if (!a500) l.Children.Add(Ui.Rand(Ui.Text(HerkunftText(), 14.5, F.Text2), 0, 8, 40, 0)); if (!a500 && Geraet.Dazu != "") l.Children.Add(Ui.Rand(Ui.Text(Spr.F("Dazu spielt gerade {0}. Der Bildschirm zeigt, was beide zusammen erreichen.", Kurz(Geraet.Dazu)), 14.5, F.Text2), 0, 4, 40, 0)); if (!a500) { var zahl = Ui.Knopf("ph-piano-keys-fill", Geraet.Bekannt ? "Tasten neu zählen" : "Tasten zählen", () => EinrichtenLos(true)); zahl.HorizontalAlignment = HorizontalAlignment.Left; l.Children.Add(Ui.Rand(zahl, 0, 12, 0, 0)); } l.Children.Add(Ui.Rand(AnschlagWahl(), 0, 18, 0, 0)); if (!a500) l.Children.Add(Ui.Rand(DoppeltText(), 0, 12, 0, 0)); } }
        if (amOhr || !da || lauscher != null) LauschTeil(l); else if (!a500) { pegelBalken = null; lauschText = null; }
        Action<string> ueber = t => l.Children.Add(Ui.Rand(Ui.Fett(t, 14, F.Sonne), 0, 18, 0, 4)); Action<string, string, string, string> zeile = (id, knopf, tut, wie) => l.Children.Add(KnopfZeile(id, knopf, tut, wie));
        if (a500) { ueber("Instrument wechseln");
            zeile("value", Spr.Roh("PGM CHANGE, VALUE"), "Durch alle Instrumente blättern", "Drück einmal PGM CHANGE und dreh dann am VALUE-Regler. Jeder Schritt ist ein Instrument weiter."); zeile("kanal", Spr.Roh("MIDI CH, VALUE"), "16 Lieblingsinstrumente", "Drück einmal MIDI CH, dreh am VALUE-Regler und spiel eine Taste. Erst beim Spielen wechselt das Instrument.");
            zeile(null, Spr.Roh("OCTAVE − / +"), "Höher oder tiefer spielen", "Von −4 bis +5. Auf dem Bildschirm siehst du es erst, wenn du danach spielst. Beide zusammen: zurück zur Mitte."); zeile("rad", "Hebel links", "Ton biegen und zittern lassen", "Zur Seite drücken biegt den Ton, nach vorn drücken lässt ihn vibrieren."); zeile("pedal", "Pedal", "Töne halten", "Falls du eins hinten ansteckst.");
            ueber("Looper fernsteuern"); l.Children.Add(Ui.Rand(Ui.Text("Drück MIDI CH und PGM CHANGE gleichzeitig, bis beide leuchten. Dann sind sie START und STOP. Drück beide noch einmal, und alles ist wie vorher.", 14, F.Text2), 0, 0, 0, 6));
            zeile("start", Spr.Roh("START (MIDI CH)"), "Aufnehmen, fertig, nächste Spur", "Bei einem Song: Song starten."); zeile("stop", Spr.Roh("STOP (PGM CHANGE)"), "Loop anhalten und wieder starten", "Beim Aufnehmen: Aufnahme beenden."); zeile("laut", Spr.Roh("VALUE"), "Lautstärke", null); }
        else if (da && !amOhr) { ueber("Falls dein Keyboard das hat");
            zeile("pedal", "Haltepedal", "Töne halten", "Kommt etwas an, leuchtet der Punkt auf."); if (!Geraet.Gross) { zeile("rad", "Hebel oder Räder", "Ton biegen und zittern lassen", null); zeile(null, "Oktavtaste", "Höher oder tiefer spielen", "Der Bildschirm wandert mit, sobald du danach spielst."); zeile("value", "Programm + / −", "Durch die Instrumente blättern", null); }
            zeile("laut", "Lautstärkeregler", "Lautstärke", "Wenn das Keyboard ihn über USB meldet."); zeile("start", "Start", "Aufnehmen oder Song starten", null); zeile("stop", "Stopp", "Loop anhalten und wieder starten", null); }
        ueber("Ohne Keyboard");
#if NETZ
        if (Online.App && !Online.Rechner) zeile(null, "Bildschirm", "Auf der Klaviatur unten spielen", "Auch mit mehreren Fingern zugleich."); else
#endif
        zeile(null, Spr.F("Tasten {0} bis {1}", PcName(0), PcName(14)), "Auf der Computertastatur spielen", "Die Leertaste startet Aufnahme oder Song. Die Maus spielt auf der Klaviatur unten.");
        if (!da) { ueber("Lust auf ein Keyboard?"); Kaufhilfe(l); }
        bool offen = keyboardOffen && decke.Visibility == Visibility.Visible; var m = mini; var s = staerkeBalken; Decke(l, 820); if (offen) { decke.BeginAnimation(OpacityProperty, null); decke.Opacity = 1; } mini = m; staerkeBalken = s; keyboardOffen = true;
    }
    string PcName(int i) { return Spr.Roh(PcBuchstabe(pcAb + i)); }
    // Eine Zeile: Knopf, was er tut, und ein Punkt, der aufleuchtet, sobald ein Signal ankommt
    FrameworkElement KnopfZeile(string id, string knopf, string tut, string wie) {
        var g = new Grid { Margin = new Thickness(0, 5, 0, 5) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) }); g.ColumnDefinitions.Add(new ColumnDefinition());
        if (id != null) { var p = lampen.ContainsKey(id) ? null : new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = F.B("#2C4358"), HorizontalAlignment = HorizontalAlignment.Left }; if (p != null) { lampen[id] = p; g.Children.Add(p); } }
        var kn = new Border { Child = Ui.Fett(knopf, 13), Background = F.Hoch, CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 7, 11, 7), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(kn, 1); g.Children.Add(kn); var x = Ui.Spalte(Ui.Fett(tut, 16), wie == null ? null : Ui.Text(wie, 14, F.Text2)); x.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(x, 2); g.Children.Add(x); return g; }
}
}
