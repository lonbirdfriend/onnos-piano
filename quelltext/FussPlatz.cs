// Wird es in der Fußleiste vom Studio eng, werden Wörter zu Zeichen, eins nach dem anderen. „Das behalten!“ zuletzt: Danach sucht man in Eile.
// Dazu die Wache, dass „Was fehlt noch?“ immer dort steht, wo gerade wirklich Platz ist
using System;
using System.Collections.Generic;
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

    // Was gerade über dem Zeitstrahl schwebt: die Leiste vom gewählten Baustein, Effekte, Akkorde
    List<Rect> FehltHindernisse() { double o = studioUeber.Margin.Top; return studioUeber.Children.OfType<FrameworkElement>().Where(e => e.Visibility == Visibility.Visible && e.DesiredSize.Height > 0).Select(e => { double x = Canvas.GetLeft(e), y = Canvas.GetTop(e); return new Rect((double.IsNaN(x) ? 0 : x) - 3, (double.IsNaN(y) ? 0 : y) + o - 3, e.DesiredSize.Width + 6, e.DesiredSize.Height + 6); }).ToList(); }
    // Wo „Was fehlt noch?“ hinpasst: auf die erste freie Spur, wo nichts im Weg ist, sonst zwischen freien Spuren darunter, sonst neben das, was im Weg ist.
    // gibt: Es gäbe freie Spuren, auch wenn dort gerade alles verdeckt ist. frei: die Spur, auf der die Zeile liegt
    Rect FehltOrt(out int frei, out bool gibt) {
        double z = strahl.Zeile, mind = Daumen.Hat ? 50 : 42, o = strahl.Margin.Top, li = strahl.Kopf + 4, re = studioFeld.ActualWidth - 4, oben = o + Zeitstrahl.Lineal + Zeitstrahl.Akkordzeile, unten = o + strahl.ActualHeight - Zeitstrahl.Unten; int n = studio.Spuren.Count; if (n * z > unten - oben + 1) re -= 12; /* dort ist der Rollbalken */ var weg = FehltHindernisse(); var leer = Enumerable.Range(0, n).Select(i => studio.Bausteine.All(b => b.Spur != i)).ToArray(); frei = Array.IndexOf(leer, true); gibt = false; if (re - li < 60) return Rect.Empty;
        var orte = new List<Rect>(); for (int i = 0; i < n; ) { if (!leer[i]) { i++; continue; } int e = i; while (e < n && leer[e]) e++; double von = Math.Max(oben, o + strahl.Oben(i)), bis = Math.Min(unten, o + strahl.Oben(i) + (e - i) * z);
            if (z >= mind + 2) for (int k = i; k < e; k++) { double y = o + strahl.Oben(k), h = Math.Max(mind, Math.Min(52, z - 4)); if (y >= oben - 1 && y + z <= unten + 1) orte.Add(new Rect(li, y + (z - h) / 2, re - li, h)); }
            if (bis - von >= mind + 2) foreach (double y in new[] { von + 1 }.Concat(weg.Select(w => w.Bottom + 1)).OrderBy(y => y)) if (y > von && y + mind < bis) orte.Add(new Rect(li, y, re - li, mind)); i = e; }
        gibt = orte.Count > 0; var gut = orte.Where(r => !weg.Any(w => w.IntersectsWith(r))).Take(1).ToList();
        if (gut.Count == 0) foreach (var r in orte) { var da = weg.Where(w => w.IntersectsWith(r)).ToList(); double l = da.Min(w => w.X), q = da.Max(w => w.Right); if (Math.Max(l - li, re - q) < 320) continue; gut.Add(re - q >= l - li ? new Rect(q, r.Y, re - q, r.Height) : new Rect(li, r.Y, l - li, r.Height)); break; }
        if (gut.Count == 0) return Rect.Empty; var g = gut[0]; frei = Math.Max(0, Math.Min(n - 1, (int)Math.Floor((g.Y + g.Height / 2 - o - strahl.Oben(0)) / z))); return g; }

    // Jedes Bild im Studio: Hat sich etwas geändert, das Platz braucht oder freigibt?
    void PlatzTakt() {
        var f = ActualWidth + "|" + (behaltenKnopf != null && behaltenKnopf.Visibility == Visibility.Visible) + studio.Live.Schreibt + LiveAn + (tasten.Visibility == Visibility.Visible) + studio.Spielt + oktave.Text; if (f != fussBild) { fussBild = f; FussMass(); FussPassen(); }
        if (fehltZeile == null || studio.Bausteine.Count == 0 || LiveAn) return; var z = strahl.Zeile + "|" + strahl.Oben(0) + "|" + strahl.ActualHeight + "|" + studioFeld.ActualHeight + "|" + strahl.Kopf + string.Join("", FehltHindernisse().Select(o => "|" + o).ToArray()); if (z != fehltBild) { FehltZeigen(); fehltBild = z; } }
}
}
