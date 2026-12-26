// Lernt beim Spielen, wie groß ein unbekanntes Keyboard ist. Ein Ton neben dem angenommenen Bereich hat zwei mögliche Gründe: Das Keyboard ist größer, oder jemand hat seine Oktavtaste gedrückt.
// Für jede übliche Größe rechnet der Lerner mit, wie gut sie zu allem passt, was bisher kam: Oktavtasten brauchen eine kleine Pause und versetzen die Hand, eine Tonleiter läuft einfach weiter,
// und wer beidhändig weiter auseinander greift, als das Keyboard breit ist, hat ein größeres. Erst wenn eine Größe deutlich besser passt, wächst der Bereich. Er schrumpft nie von selbst
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
class Lerner {
    const double Kappe = 12; readonly double huerde, abzug; const int Unten = -4, Oben = 5, Z = Oben - Unten + 1;
    // Tasten und tiefster Ton üblicher Keyboards; die drei letzten sind so selten, dass es mehr Beweise braucht, 61 ist so häufig, dass weniger reichen
    public static readonly int[][] Ueblich = { new[] { 25, 48 }, new[] { 32, 41 }, new[] { 37, 48 }, new[] { 49, 36 }, new[] { 61, 36 }, new[] { 73, 28 }, new[] { 76, 28 }, new[] { 88, 21 }, new[] { 97, 12 }, new[] { 108, 12 }, new[] { 128, 0 } };
    static double Selten(int tasten) { return tasten > 88 ? 8 : tasten == 61 ? -3 : 0; }
    static readonly double[] nah = Enumerable.Range(0, 300).Select(i => Math.Tanh(.125) * Math.Exp(-i / 4.0)).ToArray(), halb = Enumerable.Range(0, Z + 1).Select(i => Math.Pow(.5, i) / 1.9).ToArray();

    // Eine angenommene Größe: für jede Stellung der Oktavtaste, wie wahrscheinlich sie gerade ist
    class Annahme {
        public int Von, Tasten; public double Punkte; readonly double[] p = new double[Z]; public Annahme(int von, int tasten) { Von = von; Tasten = tasten; for (int i = 0; i < Z; i++) p[i] = i + Unten == 0 ? .998 : .002 * halb[Math.Abs(i + Unten)]; }
        public int Stufe { get { int b = 0; for (int i = 1; i < Z; i++) if (p[i] > p[b]) b = i; return b + Unten; } }
        public double Hoere(int m, List<int> davor, double pause) {
            double w = pause <= .35 ? .8 : .6, u = (1 - w) / Tasten, druck = pause > .35 ? .02 : .0006, summe = 0; var q = new double[Z];
            for (int n = 0; n < Z; n++) { int taste = m - 12 * (n + Unten); if (taste < Von || taste >= Von + Tasten) continue;
                for (int a = 0; a < Z; a++) { int k = n - a; double e = 1.0 / Tasten; if (davor.Count > 0) { int d = 299; foreach (int x in davor) d = Math.Min(d, Math.Abs(m - x - 12 * k)); e = w * nah[d] + u; } q[n] += p[a] * (k == 0 ? 1 - druck : druck * halb[Math.Abs(k)]) * e; } summe += q[n]; }
            if (summe <= 0) return 1e-7; for (int n = 0; n < Z; n++) p[n] = Math.Max(q[n] / summe, 1e-7); return Math.Max(summe, 1e-7); } }

    Annahme jetzt; List<Annahme> groesser; readonly List<KeyValuePair<double, int>> letzte = new List<KeyValuePair<double, int>>();
    int tief, hoch; // der Bereich, den die Hand zuletzt ohne Sprung und ohne lange Pause durchwandert hat
    public int Von { get { return jetzt.Von; } } public int Tasten { get { return jetzt.Tasten; } } public int Stufe { get { return jetzt.Stufe; } } // Stufe: Stellung der Oktavtaste
    public Lerner(int von, int tasten, double huerde, double abzug) { this.huerde = huerde; this.abzug = abzug; jetzt = new Annahme(von, tasten); groesser = Ueblich.Where(x => x[0] > tasten && x[1] <= von && x[1] + x[0] >= von + tasten).Select(x => new Annahme(x[1], x[0])).ToList(); }
    // Wer Schritt für Schritt über mehr Tasten läuft, als in irgendeiner Stellung der Oktavtaste da wären, hat ein breiteres Keyboard: Eine Oktavtaste würde den Klang um eine Oktave springen lassen. Steht die Größe im Namen (hohe Hürde), gilt das nicht: Auf 25 Tasten setzt man Läufe gern mit der Oktavtaste fort
    bool Durchwandert(int m, double pause, List<int> davor) { if (pause > 2.5 || davor.Count == 0 || davor.Min(x => Math.Abs(m - x)) > 5) { tief = hoch = m; return false; } tief = Math.Min(tief, m); hoch = Math.Max(hoch, m); for (int k = Unten; k <= Oben; k++) if (tief >= jetzt.Von + 12 * k && hoch < jetzt.Von + jetzt.Tasten + 12 * k) return false; return true; }
    // Ein Ton zur Zeit t. Wahr, wenn das Keyboard größer sein muss: Dann gelten Von und Tasten neu
    public bool Hoere(int m, double t) {
        double pause = letzte.Count == 0 ? 9 : t - letzte[letzte.Count - 1].Key; var davor = letzte.Skip(letzte.Count - 3).Where(x => t - x.Key < 1.5).Select(x => x.Value).ToList(); if (davor.Count == 0 && letzte.Count > 0) davor.Add(letzte[letzte.Count - 1].Value);
        double hier = Math.Log(jetzt.Hoere(m, davor, pause)), best = 0; foreach (var g in groesser) { g.Punkte = Math.Max(0, g.Punkte + Math.Min(Kappe, Math.Log(g.Hoere(m, davor, pause)) - hier) - abzug); best = Math.Max(best, g.Punkte - Selten(g.Tasten)); }
        letzte.Add(new KeyValuePair<double, int>(t, m)); if (letzte.Count > 3) letzte.RemoveAt(0); var neu = Durchwandert(m, pause, davor) && huerde < 20 ? groesser.FirstOrDefault(g => tief >= g.Von && hoch < g.Von + g.Tasten) : null;
        if (neu == null) { if (best < huerde) return false; neu = groesser.First(g => g.Punkte - Selten(g.Tasten) >= best - 3); } double weg = neu.Punkte; jetzt = neu; groesser = groesser.Where(g => g.Tasten > neu.Tasten && g.Von <= neu.Von && g.Von + g.Tasten >= neu.Von + neu.Tasten).ToList(); foreach (var g in groesser) g.Punkte = Math.Max(0, g.Punkte - weg); return true; }
}
}
