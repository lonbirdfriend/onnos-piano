// Selbsttest für die Schärfe des Ruhebilds und den Speicher der Platten
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // Ein gedachter Rechner: kosten(Stufe, Sekunde) sagt, wie lange ein Bild dauert. Heraus kommen die Wechsel der Stufe mit ihrer Zeit
    static List<Tuple<double, int>> Gedacht(Feinheit f, double dauer, Func<int, double, double> kosten) {
        var l = new List<Tuple<double, int>>(); double t = 0, nach = 1 / 60.0; int alt = f.Stufe; while (t < dauer) { t += nach; double w = f.Takt(nach, 0, x => true); if (f.Stufe != alt) { alt = f.Stufe; l.Add(Tuple.Create(t, alt)); } nach = w > 0 ? Math.Max(1 / 60.0, kosten(f.Stufe, t)) : 1 / 60.0; } return l; }
    static Func<int, double, double> Kosten(params double[] k) { return (s, t) => k[s]; }
    void ProbeSchaerfe(Action<string, bool> ok) {
        Func<Feinheit> neu = () => new Feinheit { Offen = () => false }; Func<List<Tuple<double, int>>, string> text = l => string.Join(", ", l.Take(8).Select(x => x.Item2 + " nach " + x.Item1.ToString("0.0") + " s").ToArray());
        // Haken
        var weg = ""; foreach (double lang in new[] { .18, .25, .8, 3 }) for (double wann = 0; wann < 9; wann += .37) { bool war = false; double w = wann; var l = Gedacht(neu(), 20, (s, t) => { if (war || t < w) return .008; war = true; return lang; }); if (l.Count > 0) weg += " " + lang + " bei " + w; } ok("Ein einzelner Haken macht das Ruhebild nicht unscharf" + weg.Substring(0, Math.Min(60, weg.Length)), weg == "");
        double naechster = 5; var oft = Gedacht(neu(), 600, (s, t) => { if (t < naechster) return .008; naechster = t + 5; return .25; }); ok("Auch alle fünf Sekunden einer nicht " + text(oft), oft.Count == 0);
        // Schwache Rechner
        foreach (var k in new[] { new[] { .045, .02, .012 }, new[] { .1, .04, .02 }, new[] { .4, .12, .06 } }) { var f = neu(); var l = Gedacht(f, 30, Kosten(k)); var g = neu(); g.Offen = () => true; var m = Gedacht(g, 30, Kosten(k)); ok("Bei " + k[0] * 1000 + " ms je Bild wird es nach " + (l.Count == 0 ? "nie" : l[0].Item1.ToString("0.0")) + " s gröber, während noch gerechnet wird nach " + (m.Count == 0 ? "nie" : m[0].Item1.ToString("0.0")) + " s", l.Count > 0 && l[0].Item1 < 11 && m.Count > 0 && m[0].Item1 < 11); }
        var sehr = neu(); Gedacht(sehr, 30, Kosten(.4, .12, .06)); ok("Reicht die halbe Auflösung nicht, wird es ein Drittel", sehr.Stufe == 2);
        // Kein Pendeln, und die Drosselung auf 32 Bilder ist kein Beweis, dass es fein ginge
        var schwach = neu(); var stunde = Gedacht(schwach, 3600, Kosten(.045, .02, .012)); double fein = 0, ab = 0; int stufe = 0; foreach (var x in stunde.Concat(new[] { Tuple.Create(3600.0, 1) })) { if (stufe == 0) fein += x.Item1 - ab; ab = x.Item1; stufe = x.Item2; } int hoch = stunde.Count(x => x.Item2 == 0); ok("Ein schwacher Rechner probiert es in einer Stunde " + hoch + "-mal feiner, zusammen " + fein.ToString("0") + " s lang", hoch >= 2 && hoch <= 9 && fein < 60 && schwach.Stufe == 1);
        // Erholung
        var kurz = neu(); var er = Gedacht(kurz, 120, (s, t) => t < 15 ? new[] { .06, .03, .02 }[s] : .008); ok("War der Rechner nur kurz beschäftigt, wird es wieder fein: " + text(er), er.Count == 2 && er[1].Item2 == 0 && er[1].Item1 < 60);
        schwach.Neu(); ok("Der nächste Spaziergang fängt mit der Erfahrung an", schwach.Stufe == 1); var spaeter = Gedacht(schwach, 600, Kosten(.008, .008, .008)); ok("und wird wieder fein, wenn es geht: " + text(spaeter), schwach.Stufe == 0 && spaeter.Count == 1 && spaeter[0].Item1 < 300);
        // Umgestellt wird erst, wenn die Landschaft im neuen Maßstab bereitliegt
        var warte = neu(); warte.Stufe = 1; double um = 0, mal = 0, zeit = 0; int gefragt = 0; while (zeit < 60 && warte.Stufe == 1) { zeit += 1 / 60.0; warte.Takt(1 / 60.0, 0, x => { mal = x; gefragt++; if (um == 0) um = zeit; return zeit > um + 4; }); } ok("Feiner wird es erst mit fertiger Landschaft, " + (zeit - um).ToString("0.0") + " s nach der Bestellung", warte.Stufe == 0 && mal == 2 && zeit - um >= 4 && zeit - um < 5 && gefragt > 5); }
    void ProbePlatten(Action<string, bool> ok) {
        var altSofort = Platten.Sofort; int altVor = Platten.Vor; Platten.Sofort = true; Ding.Stunde = 13; try {
            // In der Teestube liegt eine Aussicht, darüber geht das Ruhebild auf
            foreach (var x in Ding.Alle.Where(x => x.Platz == "draussen")) Stand.Setze("hab:" + x.Id + ":0", 1); Wechsle("Instrumente"); Laden.Zieh("draussen", new Stueck { D = Ding.Such("a9-hafen") }); Stand.Setze("drinnen", 0); ZeigeTeestube(); DeckeSofort(); var b = stube.B; b.Drinnen = false; b.Spaziert = true; b.OrteLaden(); Action stubeMalen = () => { b.InvalidateVisual(); UpdateLayout(); }; b.Weiter(.01); stubeMalen(); int unten = Platten.Zahl; ok("Die Aussicht der Teestube liegt als Platten bereit (" + unten + ")", unten > 0);
            RuheStart(false); ruhe.BeginAnimation(OpacityProperty, null); ruhe.Opacity = 1; UpdateLayout(); var r = ruhe.B; ruhe.Fein.Stufe = 0; ruhe.Fein.Neu(); ruhe.Takt(.02); UpdateLayout(); ok("Das Ruhebild fängt scharf an", r.CacheMode == null);
            // Ein schwacher Rechner: Beim Wechsel ist nichts mehr zu rechnen
            Action<double, double, int> laufe = (d, lang, ziel) => { for (double t = 0; t < lang && ruhe.Fein.Stufe != ziel; t += d) { ruhe.Takt(d); } }; laufe(.05, 12, 1); int vorher = Platten.Gerechnet; UpdateLayout(); r.InvalidateVisual(); UpdateLayout(); var c = r.CacheMode as BitmapCache; ok("Zu langsam: Es wird in halber Auflösung gemalt, und dafür liegt alles bereit (" + (Platten.Gerechnet - vorher) + " fehlten)", c != null && c.RenderAtScale == .5 && Platten.Gerechnet == vorher);
            laufe(1 / 60.0, 60, 0); vorher = Platten.Gerechnet; UpdateLayout(); r.InvalidateVisual(); UpdateLayout(); ok("Nach einer ruhigen Weile wird es wieder scharf, auch dafür liegt alles bereit (" + (Platten.Gerechnet - vorher) + " fehlten)", r.CacheMode == null && Platten.Gerechnet == vorher);
            // Zwei Runden im Zeitraffer, in drittel Auflösung geht das schnell. Eine Bildbreite sind rund 15 Sekunden
            ruhe.Fein.Stufe = 2; ruhe.Fein.Neu(); ruhe.Takt(.04); UpdateLayout(); r.V.Spiele("steh"); int meist = 0, spaet = 0; long platz = 0; double weit = r.Rund * 2; int ab = Platten.Gerechnet; for (double s = 0; s < weit; s += .25) { r.Strecke = s % r.Rund; r.Gast = null; Platten.Vor += 3750; if (s % r.Rund > .3) { int g = Platten.Gerechnet; r.InvalidateVisual(); UpdateLayout(); spaet += Platten.Gerechnet - g; } r.Vorgerechnet(1); meist = Math.Max(meist, Platten.Zahl); platz = Math.Max(platz, Platten.Belegt); }
            ok("Zwei Runden Spaziergang: höchstens " + meist + " Platten zugleich, " + (platz >> 20) + " MB, gerechnet " + (Platten.Gerechnet - ab), meist < 140 && platz < 150L << 20 && Platten.Gerechnet - ab > 300); ok("Keine Platte wird erst gerechnet, wenn sie schon im Bild ist (" + spaet + ")", spaet == 0); ok("Keine Platte liegt doppelt im Speicher", !Platten.Doppelt);
            // Zurück in der Teestube
            RuheEnde(); int bleibt = Platten.Zahl; vorher = Platten.Gerechnet; stubeMalen(); ok("Danach sind die Platten des Spaziergangs weg (" + bleibt + " übrig), die der Teestube liegen noch da (" + (Platten.Gerechnet - vorher) + " neu)", bleibt <= unten && Platten.Gerechnet == vorher);
            // Wird es Abend oder Nacht, während er geht, wird eine Weile im alten Licht gemalt und schon im neuen vorgerechnet. Keins von beiden darf das andere hinauswerfen
            int zweimal = 0, dinge = 0, alles = Platten.Gerechnet; string wer = ""; foreach (var x in Ding.Alle.Where(OnnoBuehne.IstSicht).Select(x => OnnoBuehne.WeichDing(x) ? x.Breiter : x).Concat(OnnoBuehne.Weg)) { dinge++; double davor = 13; Ding.Stunde = 13; x.Bestelle(0, .1); foreach (double st in new[] { Ding.Untergang - .5, 23 }) { Ding.Stunde = st; x.Bestelle(0, .1); int g = Platten.Gerechnet; Ding.Stunde = davor; x.Bestelle(0, .1); Ding.Stunde = st; x.Bestelle(0, .1); if (Platten.Gerechnet > g) { zweimal += Platten.Gerechnet - g; wer = x.Id; } davor = st; } }
            ok("Wechselt das Licht unterwegs, wird bei " + dinge + " Dingen nichts zweimal gerechnet (" + zweimal + " von " + (Platten.Gerechnet - alles) + (wer == "" ? "" : ", zuletzt " + wer) + ")", Platten.Gerechnet - alles > 300 && zweimal == 0);
        } finally { RuheEnde(); Platten.Sofort = altSofort; Platten.Vor = altVor; Ding.Stunde = -1; ruheFein.Stufe = 0; ruheFein.Neu(); Laden.Zieh("draussen", null); DeckeZu(); } }
}
}
