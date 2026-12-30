// Live: eine Kachel ins Bild holen und kurz aufleuchten lassen. Behaltenes landet sonst auf einer Spur unter dem Rand, und keiner sieht es
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class LiveBild {
    const double Blitzzeit = 1.4; int blitzSpur = -1, blitzTeil; double blitzSeit; public bool Blitzt { get { return blitzSpur >= 0 && Uhr - blitzSeit < Blitzzeit; } }
    public void Zeige(int spur, int teil) {
        if (spur < 0 || teil < 0 || teil >= Teile().Count) return; double y = spur * Zeile, x = teil * Breit + (teil >= Vorn ? Naht : 0); if (y < abY) abY = y; else if (y + Zeile > abY + ActualHeight - Kopfzeile) abY = y + Zeile - ActualHeight + Kopfzeile; if (x < abX) abX = x; else if (x + Breit > abX + ActualWidth - K) abX = Math.Min(x, x + Breit + Plus - ActualWidth + K);
        blitzSpur = spur; blitzTeil = teil; blitzSeit = Uhr; Neu(); }
    void MaleBlitz(DrawingContext d) { if (!Blitzt || blitzTeil >= Teile().Count) return; double w = (Uhr - blitzSeit) / Blitzzeit, g = (1 - w) * (Fenster.Bewegung ? .6 + .4 * Math.Cos(w * 4 * Math.PI) : 1); d.DrawRoundedRectangle(F.Zart(F.Text, .55 * g), new Pen(F.Zart(F.Sonne, Math.Min(1, 1.6 * g)), 4), Ort(blitzSpur, blitzTeil), 9, 9); }
}
partial class Fenster {
    void LiveZeige(Muster m) { var b = studio.Bausteine.LastOrDefault(x => x.M == m || x.M.Id == m.Id); if (b == null || live == null || !LiveAn) return; UpdateLayout(); live.Zeige(b.Spur, studio.SongTeile.ToList().FindIndex(t => b.Start >= t.Start - 1e-6 && b.Start < t.Ende - 1e-6)); }
    // Ein geklopfter Beat läuft nach dem Behalten gleich weiter, wie die Stimme. War der Song leer, dann im Kreis
    void TrommelnBehalten() { bool leer = studio.Bausteine.Count == 0; BehaltenJetzt(); DeckeZu(); var b = strahl == null ? null : strahl.Gewaehlt; if (LiveAn || studio.Spielt || b == null || !b.M.Beat) return; if (leer) studio.SetzeKreis(true); studio.Springe(b.Start); studio.Spiele(); StudioStand(); }
}
}
