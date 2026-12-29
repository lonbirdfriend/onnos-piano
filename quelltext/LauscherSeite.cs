// Klavier ohne Kabel: Das Mikrofon hört zu, und das Programm behandelt das Gehörte wie ein angestecktes Keyboard mit 88 Tasten. Gerechnet wird in Lauscher.cs, alles bleibt auf dem Gerät
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    Lauscher lauscher; Mikrofon ohr; Border pegelBalken; volatile int[] lauschZiele; double lauschNeu, lauschLeise; long lauschRichtig = -9999; TextBlock lauschText;
    const double OhrWeg = .03; // Sekunden, bis ein Ton vom Mikrofon im Programm ankommt
    static bool Kopfhoerer { get { return Stand.Hole("mikro:kopfhoerer") == 1; } }
    bool Lauscht { get { return lauscher != null; } }
    // Ohne Kopfhörer hört das Mikrofon auch die Begleitung aus dem Lautsprecher. Dann schweigt sie lieber
    bool LauschStill { get { return lauscher != null && !Kopfhoerer && midi.Namen.Count < 2; } }

    void LauschAn() {
        if (lauscher != null) return; var f = OhrAuf(); if (f != null) { Hinweis("ph-ear-fill", f, F.C("#FFC857")); return; }
        LauscherNeu(); lauschNeu = 0; lauschLeise = Jetzt; midi.Mikro = true; MidiPruefen(); }
    void LauscherNeu() { lauscher = new Lauscher { Erwartet = () => lauschZiele }; lauscher.An = LauschTon; lauscher.Aus = LauschLos; }
    string OhrAuf() {
        var l0 = new Mikrofon(); l0.Zuhoerer = s => { var x = lauscher; if (x != null && ohr == l0) x.Nimm(s); }; l0.Voll = () => Spaeter(() => { if (ohr == l0) { LauschAus(); Hinweis("ph-ear-fill", "Das Mikrofon ist weg. Schalte das Zuhören neu ein, wenn es wieder da ist.", F.C("#FFC857")); } });
#if NETZ
        Mikrofon.Klage = t => Spaeter(() => { if (ohr != l0) return; LauschAus(); Hinweis("ph-ear-fill", t, F.C("#FFC857")); });
#endif
        var f = l0.Los(); if (f == null) ohr = l0; else l0.Dispose(); return f; }
    void OhrZu() { var o = ohr; ohr = null; if (o != null) o.Dispose(); }
    void LauschAus() { OhrZu(); if (lauscher == null) return; lauscher = null; lauschZiele = null; midi.Mikro = false; MidiPruefen(); }
    // Die Klangwerkstatt braucht das Mikrofon für sich. Danach geht das Zuhören von allein weiter
    void LauschWache() { if (lauscher == null || ohr != null || mikro != null || Program.Test) return; if (OhrAuf() != null) LauschAus(); }

    // ---------- Gehörte Töne ----------
    // Läuft unter Windows im Faden des Mikrofons
    void LauschTon(int m, int v, double alter) { long wann = Uhrzeit - (long)((alter + OhrWeg) * 1000); if (SelbstGespielt(m, alter)) return; Spaeter(() => LauschDa(m, v, wann)); }
    void LauschLos(int m) { Spaeter(() => { if (klingt.ContainsKey(m) || midiTon[m] >= 0 || !tasten.Unten.Remove(m)) return; if (tasten.Unten.Count == 0) allesLos = Jetzt; TasteLos(m); TonText(); tasten.InvalidateVisual(); }); }
    // Was aus dem eigenen Lautsprecher kommt, ist nicht gespielt
    bool SelbstGespielt(int m, double alter) {
        if (Kopfhoerer) return false; int j = Environment.TickCount, spaet = (int)(klang.Verzug * 1000), nach = j - (int)((alter + OhrWeg) * 1000) - klang.EigenSchlag; var z = lauschZiele;
        if (klang.EigenSchlag != 0 && nach > -50 && nach < spaet + 190 && (z == null || !z.Contains(m))) return true; // Metronom und Schlagzeug: Das Klopfen klingt für das Ohr wie ein hoher Ton
        for (int p = m; p >= 0 && p >= m - 24; p--) { int h = m - p; if (h != 0 && h != 12 && h != 19 && h != 24) continue; int s = klang.Eigen[p]; if (s != 0 && j - s < 750 + spaet) return true; } return false; }
    void LauschDa(int m, int v, long wann) {
        if (lauscher == null || mikro != null) return; lauschLeise = Jetzt; var q = QuelleVon(Geraet.Mikro); staerke = v; double wo = laeuft ? T + ((wann - letzte) / 1000.0 - (modus == "mitspielen" ? klang.Verzug : 0)) * Tempo : T;
        // Ein Beiklang neben dem richtigen Ton ist kein Fehler, das Ohr irrt sich dabei zu leicht
        var ziele = lauschZiele; bool richtig = ziele != null && ziele.Contains(m); if (richtig) lauschRichtig = wann; else if (ziele != null && Math.Abs(wann - lauschRichtig) < 60) return;
        TonVon(q, m, m, Jetzt); NachTon(m, wann, wo); if (lied != null) foreach (var n in lied.Noten) if (n.Ok && n.Mein && n.Taste == m && n.Gehalten == 0) n.Gehalten = 1; // wie lange ein Ton gehalten wurde, hört das Mikrofon nicht sicher genug
        if (lied != null && laeuft && richtig) { var g = lied.Noten.FirstOrDefault(n => n.Ok && n.Mein && n.Taste == m && n.Seit == wann); if (g != null) { var l0 = lied; var u = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; u.Tick += (x, y) => { u.Stop(); if (lied == l0 && lauscher != null) GriffErgaenzen(g.T, wann, wo); }; u.Start(); } } }
    // In einem vollen Griff überhört das Ohr leicht einen Ton. Sind zwei Drittel da, gilt er als gespielt
    void GriffErgaenzen(double t, long wann, double wo) { if (!laeuft) return; var griff0 = lied.Noten.Where(n => n.Mein && !n.Ueber && Math.Abs(n.T - t) < .03).ToList(); int da = griff0.Count(n => n.Ok); if (griff0.Count < 3 || da == griff0.Count || da * 3 < griff0.Count * 2) return; foreach (var n in griff0.Where(n => !n.Ok)) { n.Ok = true; n.Vorbei = false; n.Taste = n.M; n.Seit = wann; n.Abstand = (wo - n.T) / Tempo; n.Gehalten = 1; } Zeichne(); }
    // Jedes Bild: Was ist gerade dran? Darauf achtet das Ohr besonders
    void LauschBild() {
        if (lauscher == null) return; if (pegelBalken != null) pegelBalken.Width = Math.Max(4, Math.Min(200, 200 * Math.Sqrt(lauscher.Pegel * 1.6))); if (Jetzt < lauschNeu) return; lauschNeu = Jetzt + .05; lauschZiele = LauschZiele();
        if (lauscher.Pegel > .004) lauschLeise = Jetzt; if (lauschText != null) { string t = Spr.T(Jetzt - lauschLeise > 6 ? "Ich höre nichts. Stell das Gerät näher ans Klavier." : lauscher.Pegel > .97 ? "Das ist zu laut. Geh etwas weiter weg vom Mikrofon." : "Ich höre zu. Spiel ein paar Töne, die Tasten oben leuchten mit."); if (lauschText.Text != t) lauschText.Text = t; } }
    int[] LauschZiele() {
        if (lied == null) return tab == "Lernen" && tasten.Ziele.Count > 0 && tasten.Ziele.Count < 12 ? tasten.Ziele.Keys.ToArray() : null;
        if (modus == "hoeren" || tippt != null || vorgabe != null && (vorgabe.EgalTon || vorgabe.Frei)) return null;
        if (modus == "mitspielen") return lied.Noten.Where(n => n.Mein && !n.Ok && !n.Ueber && Math.Abs(n.T - T) / Tempo < .6).Select(n => n.M).Distinct().ToArray();
        var gr = Gruppe(); if (gr.Count == 0) return null; double t = gr[0].T; var dann = lied.Noten.FirstOrDefault(n => n.Mein && !n.Ok && !n.Ueber && n.T > t + .03); return gr.Concat(dann == null ? new Note[0] : lied.Noten.Where(n => n.Mein && !n.Ueber && Math.Abs(n.T - dann.T) < .03)).Select(n => n.M).Distinct().ToArray(); }

    // ---------- Auf der Seite „Dein Keyboard“ und beim Einrichten ----------
    Button LauschKnopf() { return Ui.Knopf("ph-ear-fill", "Klavier übers Mikrofon", () => { LauschAn(); if (lauscher != null && !keyboardOffen) ZeigeKeyboard(); }); }
    void LauschTeil(StackPanel l) {
        pegelBalken = null; lauschText = null; Func<string, TextBlock> leise = t => Ui.Text(t, 14.5, F.Text2);
        if (lauscher == null) {
            l.Children.Add(Ui.Rand(Ui.Fett("Klavier ohne Kabel", 14, F.Sonne), 0, 18, 0, 4)); l.Children.Add(Ui.Rand(leise("Ein echtes Klavier oder ein Keyboard ohne USB? Dann hört das Mikrofon zu. Das geht mit einzelnen Tönen sehr gut, mit vollen Griffen meistens. Der Ton bleibt auf dem Gerät."), 0, 0, 40, 10));
            var an = LauschKnopf(); an.HorizontalAlignment = HorizontalAlignment.Left; l.Children.Add(an); return; }
        pegelBalken = new Border { Height = 8, Width = 4, CornerRadius = new CornerRadius(4), Background = F.Akzent, HorizontalAlignment = HorizontalAlignment.Left }; var bahn = new Grid { Width = 200, Height = 8, HorizontalAlignment = HorizontalAlignment.Left }; bahn.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = F.B("#2C4358") }); bahn.Children.Add(pegelBalken);
        lauschText = Ui.Text("Ich höre zu. Spiel ein paar Töne, die Tasten oben leuchten mit.", 16); l.Children.Add(Ui.Rand(lauschText, 0, 14, 40, 8)); l.Children.Add(bahn);
        l.Children.Add(Ui.Rand(leise("Am besten steht das Gerät auf dem Klavier und es ist sonst still im Zimmer. Für Loops und Aufnahmen im Studio brauchst du ein Keyboard mit Kabel."), 0, 12, 40, 14));
        var wahl = Ui.Wahl(new[] { new[] { "0", "Lautsprecher" }, new[] { "1", "Kopfhörer" } }, () => Kopfhoerer ? "1" : "0", x => { Stand.Setze("mikro:kopfhoerer", int.Parse(x)); }); wahl.Background = F.Hoch; wahl.HorizontalAlignment = HorizontalAlignment.Left; l.Children.Add(wahl); l.Children.Add(Ui.Rand(leise("Mit Kopfhörern spielt die Begleitung mit. Über Lautsprecher schweigt sie, sonst hört das Mikrofon sie auch."), 0, 6, 40, 14));
        var aus = Ui.Knopf("ph-x-bold", "Nicht mehr zuhören", LauschAus); aus.HorizontalAlignment = HorizontalAlignment.Left; l.Children.Add(aus); }
}
}
