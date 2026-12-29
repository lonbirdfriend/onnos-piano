// Selbsttest: Wie viel geht über den Dienst? Zwei, vier und acht machen eine halbe Stunde lang dasselbe, einmal ruhig, einmal eifrig, dazu alle auf einmal mit allen Händen
#if PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Klavier {
static class Lastliste { public static int Rund(this int[] l, int nr) { return l[nr % l.Length]; } }
partial class Fenster {
    // Der Dienst zählt jede Nachricht einmal beim Absenden und einmal bei jedem, der sie bekommt
    double LastJeSekunde(double sek, Action<int, int> tu) { rNetz.Briefe = rNetz.Zustellungen = 0; int n = (int)Math.Round(sek * 10); for (int i = 0; i < n; i++) { if (tu != null) for (int k = 0; k < rKinder.Count; k++) tu(k, i); RaumVor(.1); } return (rNetz.Briefe + rNetz.Zustellungen) / sek; }
    // Eifrig: Kacheln alle vier Sekunden, ein Drittel der Zeit an einem Regler, ein paar Töne, ab und zu Szene, Drop, Zeichen und Umbauen. i: Zehntelsekunden
    void Eifrig(int k, int i) {
        var x = rKinder[k]; var p = x.S.P; int j = i + k * 37, sp = Enumerable.Range(0, 16).First(y => x.R.Besitz[y] == x.R.Ich); if (j % 40 == 0) { int r = Enumerable.Range(0, 11).Where(y => p.Kachel(sp, y) != null).ToArray().Rund(j / 40); p.Tippe(sp, r); } if (j % 100 < 33) p.Griff(j / 100 % 2 == 0 ? "filter" : "echo", Math.Sin(j * .07) * .5 + .5); if (j % 150 < 50 && j % 5 == 0) { x.R.Hoert(9, 60 + j / 5 % 7, 90); } if (j % 150 < 50 && j % 5 == 3) x.R.Hoert(8, 60 + j / 5 % 7, 0); if (j % 1200 == 0) p.Starte(j / 1200 % 2); if (j % 600 == 300) p.Griff("drop", 1); if (j % 600 == 330) p.Griff("drop", 0); if (j % 300 == 80) x.R.Gib("tanzen"); if (j % 200 < 20) { x.S.Spuren[sp].Laut = .4 + j % 20 * .02; x.S.Regle(); } }
    // Alles auf einmal: jeder hält ununterbrochen zwei Regler, tippt jede Sekunde und spielt dabei
    void Voll(int k, int i) { var x = rKinder[k]; var p = x.S.P; int j = i + k * 37, sp = Enumerable.Range(0, 16).First(y => x.R.Besitz[y] == x.R.Ich); p.Griff("filter", Math.Sin(j * .07) * .8); p.Griff("echo", Math.Cos(j * .07) * .4 + .5); if (j % 10 == 0) p.Tippe(sp, Enumerable.Range(0, 11).Where(y => p.Kachel(sp, y) != null).ToArray().Rund(j / 10)); if (j % 5 == 0) x.R.Hoert(9, 60 + j / 5 % 7, 90); if (j % 5 == 3) x.R.Hoert(8, 60 + j / 5 % 7, 0); if (j % 40 == 7) x.R.Gib("winken"); }
    void ProbeRaumLast(Action<string, bool> ok) {
        StudioAn(); studio.Schlafe(); Stuecke.Richte(instrumente); var pop = StudioPakete.Alle(instrumente).First(x => x.Kurz == "alt-Pop"); foreach (int n in new[] { 2, 4, 8 }) {
            rNetz = new Probenetz(); rKinder = new List<Spielkind>(); var w = Kind(true, 0); w.S.P.Lege(pop.Von("beat").First(), 0, 0); w.S.P.Lege(pop.Von("beat").Last(), 0, 1); w.S.P.Lege(pop.Von("bass").First(), 0, 2); w.S.P.Lege(pop.Von("akkorde").First(), 1, 1); w.S.Regle(); w.R.Oeffne(); RaumVor(.5); while (rKinder.Count < n) Dazu(true, w, true); w.S.P.Starte(0); RaumVor(30);
            double ruhig = LastJeSekunde(240, null), eifrig = LastJeSekunde(240, Eifrig), voll = LastJeSekunde(60, Voll); RaumVor(20); bool gleich = Gleich(rKinder); RaumVor(660); rNetz.Klartext.Clear(); double still = LastJeSekunde(600, null); var wer = string.Join(", ", rNetz.Klartext.GroupBy(t => t.Split('\u0001')[0] == "0" ? "Wirt " + t.Substring(t.LastIndexOf('\u0001') + 1).Split('\u0003')[0] : "Gast " + t.Substring(t.LastIndexOf('\u0001') + 1).Split('\u0003')[0]).OrderByDescending(g => g.Count()).Take(5).Select(g => g.Key + " " + g.Count()).ToArray());
            ok("Zu " + n + " je Stunde: ruhig " + (ruhig * 3600).ToString("0") + ", eifrig " + (eifrig * 3600).ToString("0") + ", nach zehn stillen Minuten " + (still * 3600).ToString("0") + ". Mit allen Händen zugleich " + voll.ToString("0.0") + " je Sekunde. In den zehn stillen: " + wer, voll <= 45 && ruhig <= 5 && still <= 1.5); ok("und danach haben alle dasselbe", gleich); foreach (var k in rKinder) { k.R.Dispose(); k.S.Dispose(); } }
        studio.Wache(); }
}
}
#endif
