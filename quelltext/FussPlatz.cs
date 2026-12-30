// Wird es in der Fußleiste vom Studio eng, werden Wörter zu Zeichen, eins nach dem anderen. „Das behalten!“ zuletzt: Danach sucht man in Eile.
// Dazu die Wache, dass „Was fehlt noch?“ immer dort steht, wo gerade wirklich Platz ist
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    string fussBild = "", fehltBild = "";
    // Nach FussMass, dort bekommt jeder wieder sein Wort
    void FussEng() {
        if (tab != "Studio" || ActualWidth < 10 || studioLeiste == null || fussRechts == null || passtKnopf == null) return; restKurz = false; LiveStand(); if (spielKurz) { spielKurz = false; StudioStand(); } OktavMass(); if (behaltenKnopf != null) behaltenKnopf.Eng(false); Action<Button, string> zeichen = (b, z) => { Ui.Beschrifte(b, z, null); b.Width = Ziel; b.Padding = new Thickness(0); };
        Func<UIElement, double> breit = x => { MassNeu(x); x.Measure(new Size(9999, 99)); return x.DesiredSize.Width; }; Func<bool> passt = () => { double melde = meldeUnten != null && meldeUnten.IsVisible ? breit(meldeUnten) - 58 : 0; /* wird danach von selbst zum Zeichen, siehe FussPassen */ return breit(studioLeiste) + breit(fussRechts) - Math.Max(0, melde) + 48 + 10 <= ActualWidth; };
        foreach (var a in new Action[] { () => { }, () => zeichen(passtKnopf, "ph-magnet-fill"), () => { if (!oktavAmRand) { oktave.Width = 58; oktave.FontSize = 11; } }, () => { restKurz = true; LiveStand(); }, () => zeichen(soBehalten, "ph-check-bold"), () => { var t = ((Panel)mitschreiben.Content).Children.OfType<TextBlock>().FirstOrDefault(x => x != restText); if (t != null) { t.Text = ""; t.Margin = new Thickness(0); mitschreiben.Padding = new Thickness(10, 0, 10, 0); } }, () => { spielKurz = true; StudioStand(); studioSpiel.Width = Ziel + 10; }, () => { if (behaltenKnopf != null) behaltenKnopf.Eng(true); } }) { a(); if (passt()) return; } }
    bool restKurz, spielKurz; // für LiveStand und StudioStand, die schreiben ihre Wörter laufend neu

    // Jedes Bild im Studio: Hat sich etwas geändert, das Platz braucht oder freigibt?
    void PlatzTakt() {
        var f = ActualWidth + "|" + (behaltenKnopf != null && behaltenKnopf.Visibility == Visibility.Visible) + studio.Live.Schreibt + LiveAn + (tasten.Visibility == Visibility.Visible) + studio.Spielt + oktave.Text; if (f != fussBild) { fussBild = f; FussMass(); FussPassen(); }
        if (fehltZeile == null || studio.Bausteine.Count == 0 || LiveAn) return; var z = strahl.Zeile + "|" + strahl.Oben(0) + "|" + strahl.ActualHeight + "|" + studioFeld.ActualHeight + "|" + strahl.Kopf + (strahl.Gewaehlt != null); if (z != fehltBild) { FehltZeigen(); fehltBild = z; } }
}
}
