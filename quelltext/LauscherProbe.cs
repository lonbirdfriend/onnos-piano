// Selbsttest, Gruppe „mikro“: Klavier übers Mikrofon. Das echte Mikrofon bleibt aus, die Klänge werden hier gerechnet
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Klavier {
partial class Fenster {
    // Ein einfacher Klavierton: Obertöne, die verschieden schnell verklingen, dazu das Klopfen des Hammers
    static void HorchTon(float[] b, double t, int m, double dauer, double laut) {
        var z = new Random(m); double f0 = 440 * Math.Pow(2, (m - 69) / 12.0); int ab = (int)(t * Lauscher.Rate), n = (int)((dauer + .12) * Lauscher.Rate);
        for (int h = 1; h <= 10 && f0 * h < 12000; h++) { double w = 2 * Math.PI * f0 * h * Math.Sqrt(1 + .0002 * h * h) / Lauscher.Rate, a = laut * Math.Pow(h, -1.3), weg = (.9 + h * .7 + m / 60.0) / Lauscher.Rate, ph = z.NextDouble() * 6; for (int i = 0; i < n && ab + i < b.Length; i++) { double aus = i < dauer * Lauscher.Rate ? 1 : Math.Exp(-(i - dauer * Lauscher.Rate) / 900); b[ab + i] += (float)(a * Math.Min(1, i / 90.0) * Math.Exp(-weg * i) * aus * Math.Sin(w * i + ph)); } }
        for (int i = 0; i < 500 && ab + i < b.Length; i++) b[ab + i] += (float)(laut * .12 * (z.NextDouble() - .5) * Math.Exp(-i / 120.0)); }
    static float[] HorchStille(double sek, double laut) { var z = new Random(1); var b = new float[(int)(sek * Lauscher.Rate)]; for (int i = 0; i < b.Length; i++) b[i] = (float)((z.NextDouble() - .5) * laut); return b; }
    static List<double[]> Horche(float[] b, Func<int[]> soll = null) { var da = new List<double[]>(); int bei = 0; var l = new Lauscher { Erwartet = soll }; l.An = (m, v, alter) => da.Add(new[] { m, bei / (double)Lauscher.Rate - alter, v }); for (int i = 0; i + 2205 <= b.Length; i += 2205) { bei = i + 2205; l.Nimm(b.Skip(i).Take(2205).ToArray()); } return da; }

    void ProbeMikro(Action<string, bool> ok, Action<string> foto) {
        // ---------- Das Ohr allein ----------
        var b = HorchStille(20, .0006); var soll = new List<int>(); for (int i = 0; i < 25; i++) { soll.Add(48 + i * 3 / 2); HorchTon(b, .5 + i * .75, soll[i], .6, .2); }
        var uhr = Stopwatch.StartNew(); var da = Horche(b); double last = uhr.Elapsed.TotalMilliseconds / 20; int treffer = Enumerable.Range(0, 25).Count(i => da.Any(x => x[0] == soll[i] && Math.Abs(x[1] - .5 - i * .75) < .06)), dazu = da.Count(x => !Enumerable.Range(0, 25).Any(i => x[0] == soll[i] && Math.Abs(x[1] - .5 - i * .75) < .06));
        ok("Einzelne Töne von C3 bis C6: " + treffer + " von 25 erkannt, " + dazu + " zu viel, Rechenlast " + last.ToString("0") + " ms je Sekunde", treffer >= 24 && dazu <= 2);
        var griffe = new[] { new[] { 60, 64, 67 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 57, 60, 64 }, new[] { 62, 65, 69 } }; b = HorchStille(7, .0006); for (int i = 0; i < 5; i++) foreach (int m in griffe[i]) HorchTon(b, .5 + i * 1.2, m, 1, .12);
        int nr0 = 0; da = Horche(b, () => griffe[Math.Min(4, nr0++ / 1000)]); da = Horche(b, () => griffe.SelectMany(x => x).Distinct().ToArray()); int g = 0; for (int i = 0; i < 5; i++) foreach (int m in griffe[i]) if (da.Any(x => x[0] == m && Math.Abs(x[1] - .5 - i * 1.2) < .08)) g++; ok("Griffe, die im Lied stehen: " + g + " von 15 Tönen", g >= 13);
        var still0 = Horche(HorchStille(6, .0006)); var rausch = Horche(HorchStille(12, .05)); ok("Stille und Rauschen: " + still0.Count + " und " + rausch.Count + " Töne" + string.Concat(rausch.Select(x => ", " + x[0] + " bei " + x[1].ToString("0.0")).ToArray()), still0.Count == 0 && rausch.Count == 0);
        b = HorchStille(5, .0006); var z = new Random(3); for (int k = 0; k < 6; k++) for (int i = 0; i < 1500; i++) b[(int)((.6 + k * .7) * Lauscher.Rate) + i] += (float)((z.NextDouble() - .5) * .5 * Math.Exp(-i / 200.0)); int klopf = Horche(b).Count; ok("Klopfen auf den Tisch: " + klopf + " Töne", klopf <= 1);

        // ---------- Im Programm ----------
        ProbeGeraet(); ok("Ohne Keyboard: Der Weg übers Mikrofon steht auf der Seite", !Geraet.Da); ZeigeKeyboard(); ProbeDeckeDa(); foto("mikro-angebot"); LauschAn(); ok("Im Selbsttest bleibt das Mikrofon aus", lauscher == null && !midi.Mikro); DeckeZu();
        LauscherNeu(); midi.Mikro = true; MidiPruefen(); Warte(40); ok("Das Klavier zählt als Gerät: " + verbunden + ", " + Geraet.Tasten + " Tasten", Geraet.IstMikro && Geraet.Tasten == 88 && Geraet.Von == 21 && Spr.De(verbunden) == Geraet.Mikro);
        ZeigeKeyboard(); ProbeDeckeDa(); LauschBild(); foto("mikro-an"); DeckeZu(); Stand.Setze("mikro:kopfhoerer", 0); Array.Clear(klang.Eigen, 0, 128);
        LauschTon(64, 80, .1); Bearbeite(); ok("Gehörter Ton leuchtet und klingt nicht noch einmal", tasten.Unten.Contains(64) && klang.Gehalten == 0); LauschLos(64); Bearbeite(); ok("Verklungen: Die Taste geht aus", !tasten.Unten.Contains(64));
        klang.An(0, 60, 40); klang.Aus(0, 60); LauschTon(60, 80, .1); LauschTon(72, 80, .1); LauschTon(65, 80, .1); Bearbeite(); ok("Der eigene Lautsprecher zählt nicht mit", !tasten.Unten.Contains(60) && !tasten.Unten.Contains(72) && tasten.Unten.Contains(65)); LauschLos(65); Bearbeite(); Array.Clear(klang.Eigen, 0, 128);
        klang.An(9, 76, 40); LauschTon(80, 80, -OhrWeg); Bearbeite(); bool klick0 = tasten.Unten.Contains(80); Warte(320 + (int)(klang.Verzug * 1000)); LauschTon(81, 80, 0); Bearbeite(); ok("Das Metronom zählt nicht als Ton, danach geht es weiter", !klick0 && tasten.Unten.Contains(81)); LauschLos(81); Bearbeite(); klang.EigenSchlag = 0;

        // Ein ganzes Lied übers Ohr, von der Aufnahme bis zum Stern
        LiedAuf(Lieddatei("Alle meine Entchen"), "ueben", "r", false); var meine = Meine(); int laut0 = 0; klang.Horcher = (k, t) => { if (k != 9) laut0++; }; b = HorchStille((meine.Last().T - meine[0].T) / .8 + 3, .0006); foreach (var n in meine) HorchTon(b, .4 + (n.T - meine[0].T) / .8, n.M, n.D / .8 * .85, .2);
        Start(); Abwarten(meine[0]); uhrwerk.Stop(); try { for (int i = 0; i + 2205 <= b.Length && !fertig; i += 2205) { lauschNeu = 0; LauschBild(); lauscher.Nimm(b.Skip(i).Take(2205).ToArray()); Bearbeite(); Zeitraffer(.05); } } finally { uhrwerk.Start(); klang.Horcher = null; }
        ok("Alle meine Entchen übers Ohr: " + meine.Count(n => n.Ok) + " von " + meine.Count + " Tönen, " + fehler + "-mal daneben", meine.All(n => n.Ok) && fehler <= 1); ok("Die Begleitung schweigt beim Zuhören", laut0 == 0); ok("Notenlängen werden nicht bemängelt", meine.Where(n => n.Ok).All(n => n.Gehalten >= 1)); foto("mikro-lied"); DeckeZu(); Stopp();
        // Mitspielen: Der Ton kommt später an, zählt aber dort, wo er gespielt wurde
        LiedAuf(Lieddatei("Alle meine Entchen"), "mitspielen", "r", false); meine = Meine(); Start(); uhrwerk.Stop(); try { foreach (var n in meine.Take(8)) { while (T < n.T + .17 * Tempo && laeuft) Zeitraffer(.01); lauschNeu = 0; LauschBild(); LauschTon(n.M, 80, .14 - klang.Verzug); Bearbeite(); LauschLos(n.M); Bearbeite(); } } finally { uhrwerk.Start(); }
        double schief = meine.Take(8).Where(n => n.Ok).Select(n => Math.Abs(n.Abstand)).DefaultIfEmpty(9).Max(); ok("Mitspielen: Die Laufzeit wird herausgerechnet, höchstens " + (schief * 1000).ToString("0") + " ms daneben", meine.Take(8).All(n => n.Ok) && schief < .05); Stopp();
        // Ein Griff aus drei Tönen, von denen einer nicht gehört wird
        LiedAuf(Lieddatei("Alle meine Entchen"), "ueben", "b", false); Start(); var voll = lied.Noten.Where(n => n.Mein).GroupBy(n => Math.Round(n.T * 30)).OrderBy(x => x.Key).First(x => x.Count() >= 3).ToList(); Abwarten(voll[0]); long wg = Uhrzeit - 130; lauschNeu = 0; LauschBild(); foreach (var n in voll.Skip(1)) { LauschDa(n.M, 80, wg); } int offen0 = voll.Count(n => !n.Ok); Warte(320); ok("Ein überhörter Ton im Griff (" + voll.Count + " Töne) hält das Lied nicht auf", offen0 == 1 && voll.All(n => n.Ok)); Stopp();
        LauschAus(); Warte(40); ok("Nicht mehr zuhören: alles wie vorher", lauscher == null && !Geraet.Da && !midi.Mikro); ProbeGeraet("A-500S"); Wechsle("Instrumente"); }
}
}
