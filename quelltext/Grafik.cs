// Manche Grafikchips zeichnen über Windows nur eine Handvoll Bilder in der Sekunde, selbst wenn fast nichts zu tun ist.
// Das Programm misst mit, probiert es dann einmal ohne den Chip und bleibt bei dem, was flüssiger läuft.
using System;
using System.Collections.Generic;
using System.Windows.Interop;
using System.Windows.Media;

namespace Klavier {
class GrafikWahl {
    public const double Lahm = 22, Besser = 1.6, Fenster = 1.4; // Bilder je Sekunde, ab wann es sich lohnt, Messdauer in Sekunden
    public bool Fertig, OhneChip; public double Mit, Ohne; readonly Action<bool> stelle; double ab = -1, warteBis, letztes; readonly List<double> abstand = new List<double>();
    public GrafikWahl(Action<bool> stelle) { this.stelle = stelle; }
    // Bei jedem gezeigten Bild. darf: Fenster vorn und sichtbar, sonst zählt die Messung nicht
    public void Bild(double jetzt, bool darf) {
        if (Fertig) return; if (!darf) { ab = -1; warteBis = jetzt + .5; return; } if (jetzt < warteBis) return; if (ab < 0) { ab = letztes = jetzt; abstand.Clear(); return; }
        abstand.Add(jetzt - letztes); letztes = jetzt; if (jetzt - ab < Fenster) return; abstand.Sort(); double rate = 1 / Math.Max(.001, abstand[abstand.Count / 2]); ab = -1; // der mittlere Abstand: Ein einzelner Hänger beim Laden zählt nicht
        if (!OhneChip) { if (rate >= Lahm) return; Mit = rate; OhneChip = true; stelle(true); warteBis = jetzt + .4; return; }
        Ohne = rate; Fertig = true; if (Ohne < Mit * Besser) { OhneChip = false; stelle(false); } }
}
static class Grafik {
    static readonly DateTime null_ = new DateTime(2026, 1, 1); static GrafikWahl wahl; static TimeSpan letzt;
    static int Tag { get { return (int)(DateTime.Now - null_).TotalDays; } }
    // Vor dem ersten Fenster. Das Ergebnis gilt zwei Wochen, dann bekommt der Chip eine neue Chance (vielleicht gibt es einen neuen Treiber)
    public static void Start() {
        if (RenderCapability.Tier >> 16 == 0) return; int seit = Tag - Stand.Hole("grafiktag"); bool gilt = Stand.Hole("grafik") == 1 && seit >= 0 && seit < 14;
        if (gilt) { RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; return; }
        wahl = new GrafikWahl(ohne => RenderOptions.ProcessRenderMode = ohne ? RenderMode.SoftwareOnly : RenderMode.Default); }
    public static bool Misst { get { return wahl != null; } }
    public static void Bild(TimeSpan zeit, double jetzt, bool darf) {
        if (wahl == null || zeit == letzt) return; letzt = zeit; wahl.Bild(jetzt, darf); if (!wahl.Fertig) return;
        Stand.Setze("grafik", wahl.OhneChip ? 1 : 0); Stand.Setze("grafiktag", Tag); wahl = null; }
    // Spielt die drei Fälle durch, ohne etwas umzustellen
    public static bool Probe() {
        Func<double, double, double, GrafikWahl> lauf = (mit, ohne, weg) => { bool soft = false; var w = new GrafikWahl(x => soft = x); double t = 0; while (t < 30 && !w.Fertig) { t += 1 / (soft ? ohne : mit); w.Bild(t, t < weg || t > weg + 5); } return w.OhneChip == soft ? w : null; };
        var gut = lauf(60, 60, 99); var lahm = lauf(5, 60, 99); var beides = lauf(9, 10, 99); var weg1 = lauf(5, 60, .7); bool um = false; var h = new GrafikWahl(x => um = true); double t1 = 0; for (int i = 0; i < 300; i++) { t1 += i % 40 == 9 ? 1.1 : .0167; h.Bild(t1, true); }
        return gut != null && !gut.Fertig && !gut.OhneChip && lahm != null && lahm.Fertig && lahm.OhneChip && beides != null && beides.Fertig && !beides.OhneChip && weg1 != null && weg1.OhneChip && !um; }
}
}
