// Seite Studio, eigene Noten: Der Bereich unter dem Zeitstrahl zeigt, was im gewählten Baustein steckt. Dort setzt man Töne mit der Maus oder spielt sie dazu
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    NotenFeld noten; Border notenPlatz /* = feldPlatz */; DockPanel notenKopf; Baustein notenVon; int notenSpur; double notenStart; string notenId, notenSieht; bool notenAktiv, alleGleich; TextBlock dazuZahl; Muster gebautAus; // notenAktiv: zuletzt hierher geklickt, Entf und Strg+C meinen dann die Töne und nicht den Baustein
    Instrument dazuVorher, dazuMit; Baustein dazuVon;

    DockPanel notenIn; void NotenPlatz(Grid g, DockPanel r) {
        studio.Gebaut = NotenGebaut; noten = null; var art = feldArt; int sp = feldSpur; feldArt = null; FeldPlatz(g, r); feldPlatz.PreviewMouseDown += (s, e) => notenAktiv = true; strahl.PreviewMouseDown += (s, e) => notenAktiv = false;
        var b = notenVon; notenVon = null; if (b != null && art == "noten" && studio.Bausteine.Contains(b)) NotenZeigen(b); else if (art == "klang" && sp >= 0 && sp < studio.Spuren.Count) FeldZeigen("klang", sp); }
    void NotenZeigen(Baustein b) {
        if (!Studio.Aenderbar(b) || notenPlatz == null) return; if (notenVon == b && noten != null) return; if (studio.Dazu != null && studio.Dazu != b) studio.Halt(); bool neu = noten == null; notenVon = b; notenAktiv = false; alleGleich = false; notenSieht = null; if (studio.Dazu != b) studio.BauId = null; // jedes Öffnen fängt mit einer frischen Fassung an, die alte steckt vielleicht noch in einem anderen Song
        if (neu) { noten = new NotenFeld(studio) { Geaendert = StudioNeu, Sagt = t => Hinweis("st-stift", t, cGelb), Menue = NotenMenue }; notenKopf = new DockPanel { VerticalAlignment = VerticalAlignment.Center, Height = 34, Margin = new Thickness(8, 0, 0, 0) }; } noten.Alle = false; FeldZeigen("noten", b.Spur); feldMitte.Child = notenKopf; feldInhalt.Child = noten; NotenNeu(); }
    void NotenZu() { FeldZu(); }
    // Der Reiter Noten gibt das Feld her
    void NotenRaus() { if (studio.Dazu != null) { studio.Halt(); DazuTakt(); } studio.BauId = null; notenVon = null; noten = null; notenAktiv = false; }
    // Ein anderer Baustein ist gewählt: Der Bereich zeigt gleich ihn
    void NotenFolgt(Baustein b) { if (noten == null || b == null || b == notenVon || strahl == null || strahl.Zieht || strahl.Auswahl.Count > 1) return; if (Studio.Aenderbar(b)) NotenZeigen(b); else FeldZeigen(b.M.IstKlang ? "welle" : "klang", b.Spur); }
    // Nach jeder Änderung am Song. Rückgängig tauscht alle Bausteine aus, dann ist es der an derselben Stelle
    void NotenNeu() {
        NotenKasten(); if (noten == null) return; if (!studio.Bausteine.Contains(notenVon)) { var b = studio.Bausteine.FirstOrDefault(x => x.Spur == notenSpur && Math.Abs(x.Start - notenStart) < 1e-6) ?? studio.Bausteine.FirstOrDefault(x => x.M.Id == notenId); if (!Studio.Aenderbar(b)) { NotenZu(); return; } notenVon = b; if (strahl.Gewaehlt == null) strahl.Waehle(b); }
        notenSpur = notenVon.Spur; notenStart = notenVon.Start; notenId = notenVon.M.Id; feldSpur = notenSpur; FeldHoehe(); noten.Nimm(notenVon); NotenKopf(); }

    // ---------- Der Kasten „Meine Bausteine“ zieht mit ----------
    void NotenGebaut(Muster alt, Muster neu) { gebautAus = null; if (neu.IstKlang) return; /* Schnipsel gehören zu ihrem Klang */ int n = eigeneMuster.FindIndex(x => x.Id == alt.Id); if (n >= 0 && studio.Bausteine.All(b => b.M != alt)) { gebautAus = eigeneMuster[n]; eigeneMuster[n] = neu; } else eigeneMuster.Insert(0, neu); if (tab == "Studio" && kasten == "selber") Dispatcher.BeginInvoke(new Action(() => { if (tab == "Studio" && kasten == "selber") StudioLinksZeigen(); })); }
    // Nach Rückgängig steckt im Song ein anderes Stück mit derselben Kennung, der Kasten nimmt dann dieses
    void NotenKasten() { if (studio.BauId == null) return; var m = studio.Bausteine.Select(b => b.M).FirstOrDefault(x => x.Id == studio.BauId); if (m == null || m.IstKlang) return; int n = eigeneMuster.FindIndex(x => x.Id == m.Id); if (n < 0) eigeneMuster.Insert(0, m); else eigeneMuster[n] = m; }
    // Ganz zurück bis vor die erste Änderung: Die eigene Fassung gibt es dann nicht mehr
    void NotenZurueck() { if (studio.BauId == null || studio.Bausteine.Any(b => b.M.Id == studio.BauId)) return; int n = eigeneMuster.FindIndex(x => x.Id == studio.BauId); if (n < 0) return; if (gebautAus != null && eigeneMuster.All(x => x.Id != gebautAus.Id)) eigeneMuster[n] = gebautAus; else eigeneMuster.RemoveAt(n); gebautAus = null; }

    // ---------- Kopfzeile ----------
    void NotenKopf() {
        var b = notenVon; bool auf = studio.Dazu == b; int gleich = studio.Gleiche(b).Count + 1; if (gleich < 2) alleGleich = false; var sig = b.M.Id + "|" + b.M.Name + "|" + auf + "|" + gleich + alleGleich + noten.Wiederholt + noten.Halb + studio.Klingt(b).Name; if (sig == notenSieht) return; notenSieht = sig; notenKopf.Children.Clear(); dazuZahl = null; bool eng = feldMitte.ActualWidth > 0 ? feldMitte.ActualWidth < 700 : ActualWidth < 1200;
        Action<UIElement, bool> dran = (e, rechts) => { DockPanel.SetDock(e, rechts ? Dock.Right : Dock.Left); notenKopf.Children.Add(e); }; Func<string, string, bool, Action<bool>, CheckBox> haken = (t, tipp, an, tu) => { var x = new CheckBox { Content = Spr.T(t), IsChecked = an, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), ToolTip = Tipp(tipp) }; x.Click += (o, e) => tu(x.IsChecked == true); return x; };
        if (!auf && !b.M.Beat && !b.M.IstKlang) { var h = Ui.Knopf("♯", () => { noten.Halb = !noten.Halb; noten.Nimm(notenVon); NotenKopf(); }); h.Width = h.Height = 34; h.Padding = new Thickness(0); h.FontSize = 17; h.Tag = new CornerRadius(9); h.Background = noten.Halb ? F.Sonne : Brushes.Transparent; h.Foreground = noten.Halb ? F.Dunkel : F.Text; h.ToolTip = Tipp(noten.Halb ? "Nur die Töne zeigen, die zum Song passen" : "Auch die Töne dazwischen zeigen"); dran(h, true); }
        var los = Ui.Knopf(auf ? "ph-check-bold" : "ph-record-fill", auf ? "Fertig" : "Dazuspielen", () => { if (studio.Dazu != null) { studio.Halt(); DazuTakt(); } else DazuStart(notenVon); }); los.Height = 34; los.Padding = new Thickness(12, 0, 14, 0); los.FontSize = 14; los.Background = auf ? F.Text : F.Pinsel(cRot); los.Foreground = F.Dunkel; los.ToolTip = Tipp(auf ? "Geht auch mit der Leertaste" : "Der Baustein läuft im Kreis, und was du spielst, kommt dazu"); dran(los, false);
        if (auf) { dazuZahl = Ui.Fett("", 14); dazuZahl.Width = 148; dazuZahl.TextWrapping = TextWrapping.NoWrap; dazuZahl.VerticalAlignment = VerticalAlignment.Center; dazuZahl.Margin = new Thickness(14, 0, 0, 0); dran(dazuZahl, false); dran(haken("Im Takt", "Rückt jeden Ton auf das nächste Sechzehntel", studio.ImTakt, x => studio.ImTakt = x), false); dran(haken("Metronom", "Klickt mit, solange du dazuspielst", studio.Metronom, x => studio.Metronom = x), false); notenKopf.Children.Add(new Border()); DazuText(); return; }
        if (gleich > 1) dran(haken(Spr.F(eng ? "Alle {0}" : "Alle {0} gleichen", gleich), Spr.F("Diesen Baustein gibt es {0}-mal im Song. Mit Haken ändern sich alle, ohne nur dieser.", gleich), alleGleich, x => { alleGleich = noten.Alle = x; noten.Nimm(notenVon); }), true); noten.Alle = alleGleich;
        if (noten.Wiederholt) dran(haken(eng ? "Jede Runde" : "In jeder Runde", "Das Muster wiederholt sich in diesem Baustein. Mit Haken gilt eine Änderung für jede Wiederholung, ohne nur für die eine Stelle.", true, x => { if (!x) noten.Einzeln(); }), true);
        var feld = new TextBox { Text = Anzeige.Name(noten.Bild.Name, true), FontSize = 14.5, FontWeight = FontWeights.SemiBold, Background = Brushes.Transparent, Foreground = F.Text, BorderThickness = new Thickness(0), CaretBrush = F.Text, MaxLength = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 8, 0), ToolTip = Tipp("Klick hinein, um ihn umzubenennen") }; feld.LostKeyboardFocus += (o, e) => { if (noten != null && notenKopf.Children.Contains(feld)) noten.Nenne(feld.Text == Anzeige.Name(noten.Bild.Name, true) ? noten.Bild.Name : feld.Text); }; feld.KeyDown += (o, e) => { if (e.Key == Key.Enter || e.Key == Key.Escape) { if (e.Key == Key.Escape && noten != null) feld.Text = Anzeige.Name(noten.Bild.Name, true); e.Handled = true; FensterFokus(); } }; notenKopf.Children.Add(feld); }
    void NotenMenue(Point p) {
        bool leer = noten.Wahl.Count == 0; Kontext.Zeige(noten, p, Eintrag.Kopf(leer ? "Töne" : Spr.N(noten.Wahl.Count, "{0} Ton", "{0} Töne")), Eintrag.Neu("st-kopie", "Kopieren", () => noten.Kopiere(), "Strg+C", leer), Eintrag.Neu("st-schere", "Ausschneiden", () => { if (noten.Kopiere()) noten.Loesche(); }, "Strg+X", leer), Eintrag.Neu("fe-einfuegen", "Einfügen", () => { noten.Zeiger = p; noten.FuegeEin(); noten.Zeiger = null; }, "Strg+V", !NotenFeld.KannEinfuegen), Eintrag.Neu("ph-plus-bold", "Verdoppeln", noten.Verdoppele, "Strg+D", leer), Eintrag.Neu("ph-check-bold", "Alle auswählen", noten.Alles, "Strg+A"), leer ? null : Eintrag.Reihe("ph-speaker-high-fill", Spr.T("Anschlag", "noten"), Eintrag.Neu(null, "leise", () => noten.Anschlag(60)), Eintrag.Neu(null, "mittel", () => noten.Anschlag(90)), Eintrag.Neu(null, "laut", () => noten.Anschlag(116))), Eintrag.Strich, Eintrag.Weg("Löschen", noten.Loesche, "Entf", leer)); }
    // Ging der letzte Klick in die Töne, gelten Entf und die Kürzel für die Töne
    bool NotenTaste(KeyEventArgs e, bool strg, bool weg) {
        if (noten == null) return false; if (e.Key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None) { if (notenAktiv && noten.Wahl.Count > 0) { noten.Wahl.Clear(); noten.InvalidateVisual(); } else NotenZu(); return true; } if (!notenAktiv) return false;
        if (weg) noten.Loesche(); else if (!strg) return false; else if (e.Key == Key.C) noten.Kopiere(); else if (e.Key == Key.X) { if (noten.Kopiere()) noten.Loesche(); } else if (e.Key == Key.V) noten.FuegeEin(); else if (e.Key == Key.D) noten.Verdoppele(); else if (e.Key == Key.A) noten.Alles(); else return false; return true; }

    // ---------- Dazuspielen ----------
    void DazuKnopf(StackPanel r, Baustein b) { if (!Studio.Aenderbar(b) || noten != null && notenVon == b) return; /* steht dann schon unten */ var x = Ui.Knopf("ph-record-fill", "Dazuspielen", () => DazuStart(b)); x.Height = 34; x.Padding = new Thickness(11, 0, 12, 0); x.FontSize = 13.5; x.Tag = new CornerRadius(9); x.Background = F.Pinsel(cRot); x.Foreground = F.Dunkel; x.Margin = new Thickness(0, 0, 4, 0); x.ToolTip = Tipp("Der Baustein läuft im Kreis, und was du spielst, kommt dazu"); r.Children.Insert(0, x); }
    void DazuStart(Baustein b) {
        if (!Studio.Aenderbar(b) || studio.NimmtAuf) return; var i = studio.Klingt(b); if (i.Fehlt || i.Datei == null) { Hinweis("ph-record-fill", "Der Klang von diesem Baustein fehlt gerade.", cGelb); return; } studio.Halt(); DazuTakt(); NotenZeigen(b); dazuVorher = aktuell; dazuMit = i; if (aktuell != i) Waehle(i, false); studio.DazuAn(b); dazuVon = b; if (blockLeiste != null) { studioUeber.Children.Remove(blockLeiste); blockLeiste = null; } StudioTasten(); StudioBreite(); NotenNeu(); StudioStand(); strahl.InvalidateVisual(); }
    void DazuText() { if (dazuZahl == null) return; int n = studio.DazuToene, r = studio.DazuRunde; var t = r == 0 ? Spr.T("Gleich geht es los") : n == 0 ? Spr.F("Runde {0}, spiel los!", r) : Spr.F("Runde {0}, {1}", r, Spr.N(n, "{0} Ton", "{0} Töne")); if (dazuZahl.Text != t) dazuZahl.Text = t; }
    // Jedes Bild: Gespieltes in den Baustein holen, und aufräumen, sobald die Aufnahme zu Ende ist, egal wodurch
    void DazuTakt() {
        if (studio.Dazu != null) { if (!studio.DazuPasst) studio.Halt(); else { if (studio.DazuEinbauen()) StudioNeu(); if (aktuell != dazuMit) { Waehle(dazuMit, false); Hinweis("ph-record-fill", "Mach erst fertig, dann kannst du das Instrument wechseln.", cRot); } DazuText(); } }
        if (studio.Dazu == null && dazuVon != null) { dazuVon = null; NotenKasten(); if (aktuell == dazuMit && dazuVorher != null) Waehle(dazuVorher, false); dazuVorher = dazuMit = null; if (tab != "Studio" || strahl == null) return; int n = studio.DazuToene; StudioTasten(); StudioBreite(); StudioNeu(); if (strahl.Gewaehlt != null) BlockZeigen(strahl.Gewaehlt); Hinweis(n == 0 ? "ph-record-fill" : "ph-check-bold", n == 0 ? "Da war kein Ton. Der Baustein ist wie vorher." : Spr.N(n, "{0} Ton ist dazugekommen. Strg+Z nimmt ihn wieder heraus.", "{0} Töne sind dazugekommen. Strg+Z nimmt sie wieder heraus."), n == 0 ? cGelb : cGruen); }
        if (noten != null && tab == "Studio") noten.Takt(); }
}
}
