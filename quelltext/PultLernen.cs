// DJ-Set: Tasten und Regler vom Keyboard steuern das Brett. Erst antippen, was gesteuert werden soll, dann die Taste drücken. Die Zuordnung steht im Stand und bleibt auf diesem Gerät
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // Taste n auf Kanal k: k * 128 + n. Regler: 2048 + k * 128 + n. Darin das Ziel als Zahl, 0 = nichts
    const string djLernOrt = "geraet:dj:"; readonly int[] djZiele = new int[4096]; volatile string djLernt; volatile bool djLernen; Border djLernLeiste; TextBlock djLernText; readonly bool[] djUnten = new bool[4096];
    static int DjZielNr(string n) { if (n == null) return 0; var a = n.Split('|'); int x = a.Length > 1 ? int.Parse(a[1]) : 0; switch (a[0]) { case "k": return 10000 + x * 100 + int.Parse(a[2]); case "s": return 20000 + x; case "aus": return 30000; case "laut": return 40000 + x; case "stumm": return 50000 + x; case "t": return 60000 + x; case "drop": return 70000; case "bremse": return 70001; case "feld": return 70002; case "blende": return 70003; case "st": return 71000 + x; default: return 0; } }
    void DjLernLaden() { for (int i = 0; i < djZiele.Length; i++) djZiele[i] = Stand.Hole(djLernOrt + i); }
    void DjLernModus(bool an) { DjBlaseZu(); djLernen = an; djLernt = null; if (an) DjKastenZeigen("mehr"); DjLernSetzen(); }
    void DjLernSetzen() {
        if (brett == null) return; Func<string, bool> f = djLernen ? DjLernNimm : (Func<string, bool>)null; brett.Lernt = f; if (djFeld != null) djFeld.Lernt = f; if (djTasten != null) djTasten.Lernt = f; foreach (var h in djHalte) h.Lernt = f; if (djLernLeiste != null) { djMitte.Children.Remove(djLernLeiste); djLernLeiste = null; } if (!djLernen) return;
        djLernText = Ui.Fett("", 15.5, F.Dunkel); djLernText.TextAlignment = TextAlignment.Center; djLernText.MaxWidth = 460; var fe = Ui.Knopf("Fertig", () => DjLernModus(false)); fe.Height = 44; var we = Ui.Knopf("Alles vergessen", () => { for (int i = 0; i < djZiele.Length; i++) if (djZiele[i] != 0) { djZiele[i] = 0; Stand.Setze(djLernOrt + i, 0); } DjLernSagt("Vergessen. Tipp an, was du steuern willst."); }); we.Height = 44; var zu = Ui.Knopf(djKasten == "pult" ? "Mehr" : "Zum Pult", () => DjKastenZeigen(djKasten == "pult" ? "mehr" : "pult")); zu.Height = 44; we.Margin = zu.Margin = new Thickness(0, 0, 8, 0); var kn = Ui.Reihe(zu, we, fe); kn.HorizontalAlignment = HorizontalAlignment.Center; kn.Margin = new Thickness(0, 9, 0, 0); djLernLeiste = new Border { Background = F.Sonne, CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 11, 18, 12), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 10), Child = Ui.Spalte(djLernText, kn) }; djMitte.Children.Add(djLernLeiste); DjLernSagt("Tipp an, was du steuern willst."); }
    void DjLernSagt(string t) { if (djLernText != null) djLernText.Text = Spr.T(t); }
    // Angetippt im Lernmodus: Das ist jetzt dran. true = sonst geschieht nichts
    bool DjLernNimm(string name) { if (DjZielNr(name) == 0) return true; djLernt = name; DjLernSagt("Jetzt am Keyboard die Taste drücken oder den Regler drehen."); return true; }

    // Aus dem MIDI-Faden. true = war fürs Brett und spielt darum nicht das Instrument
    bool DjMidi(int s, int a, int b) {
        if (dj == null || tab != "DJ-Set") return false; int typ = s >> 4; if (typ != 8 && typ != 9 && typ != 11) return false; int code = (typ == 11 ? 2048 : 0) + (s & 15) * 128 + (a & 127); bool an = typ == 9 && b > 0 || typ == 11 && b >= 64;
        if (djLernen) { var n = djLernt; if (n == null || typ == 11 && (a == 64 || a >= 120) || typ != 11 && !an) return typ == 11 && n != null || djZiele[code] != 0; djLernt = null; int z = DjZielNr(n); djZiele[code] = z; Spaeter(() => { Stand.Setze(djLernOrt + code, z); DjLernSagt("Sitzt! Tipp das Nächste an, oder du bist fertig."); }); return true; }
        int ziel = djZiele[code]; if (ziel == 0) return false; bool war = djUnten[code]; djUnten[code] = an; if (ziel >= 60000 && ziel < 60008) { if (an && !war) pult.Schlage(ziel - 60000); return true; } double w = typ == 11 ? b / 127.0 : an ? 1 : 0; bool regler = typ == 11; if (!regler && !an && !war) return true; Spaeter(() => DjGesteuert(ziel, w, an && !war, !an && war, regler)); return true; }
    void DjGesteuert(int z, double w, bool runter, bool hoch, bool regler) {
        if (tab != "DJ-Set") return; int g = z / 10000, x = z % 10000; if (g == 1) { int sp = x / 100, r = x % 100; if (runter && sp < dj.Spuren.Count && pult.Kachel(sp, r) != null) if (DjDarf(sp)) pult.Tippe(sp, r); } else if (g == 2) { if (runter && pult.HatWas(x)) pult.Starte(x); } else if (g == 3) { if (runter) pult.AllesAus(); } else if (g == 4) { if (x < dj.Spuren.Count && DjDarf(x) && (regler || runter)) { dj.Spuren[x].Laut = Math.Round(w * 1.3, 3); dj.Regle(); brett.Neukopf(); } } else if (g == 5) { if (runter && x < dj.Spuren.Count && DjDarf(x)) { dj.Stumm(x, !dj.Spuren[x].Stumm); DjFertig(); } }
        else if (z == 70000) { if (runter) pult.Griff("drop", 1); if (hoch) pult.Griff("drop", 0); } else if (z == 70001) { if (runter) pult.Griff("bremse", 1); } else if (z == 70002) { double y = w * 2 - 1; pult.Griff("filter", Math.Abs(y) < .05 ? 0 : y); } else if (z == 70003) { double y = w * 2 - 1; pult.Griff("blende", Math.Abs(y) < .05 ? 0 : y); if (djBlendeRegler != null) djBlendeRegler.Value = y; } else if (z >= 71000 && z < 71003) { if (runter) pult.Griff("stotter", z == 71000 ? 1 : z == 71001 ? .5 : .25); if (hoch) pult.Griff("stotter", 0); } }
}
}
