// Ruhebild: Rührt fünf Minuten niemand etwas an, geht Onno bildfüllend spazieren. Jede Eingabe bringt sofort zurück, darunter bleibt alles, wie es war
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Wie fein das große Bild gemalt wird: ganz, in halber oder in drittel Auflösung. Das ist ein Bruchteil der Arbeit und auf dem ganzen Bildschirm kaum zu sehen.
// Gröber wird es erst, wenn mehrere Sekunden hintereinander zu langsam waren; ein Haken zählt nicht. Wieder feiner wird es auf Probe, und wenn das nicht hält, beim nächsten Mal erst nach doppelter Zeit
class Feinheit {
    const double Ruhig = 30, Hoechstens = 960; static readonly double[] fein = { 1, .5, .34 }, lahm = { .044, .07, 9 }; // lahm: Sekunden je Bild, ab denen es gröber wird. Gröber sind es auch nur 30 Bilder, dafür lohnt es sich nicht, 30 scharfe aufzugeben
    public int Stufe; public double Fein { get { return fein[Stufe]; } } public Func<bool> Offen = () => Platten.Offen; double geduld = Ruhig, rest, abstand, danach, zeit, anlauf = 2, unklar = 2, ruhig, gehalten, warten, gefragt; int schlecht, ziel = -1; bool gestiegen; readonly List<double> bilder = new List<double>();
    // Der nächste Spaziergang fängt so an, wie der letzte aufgehört hat, versucht es aber eher wieder feiner. Die erste Zeit zählt nicht, da wird noch eingeblendet und gerechnet
    public void Neu() { geduld = Math.Max(Ruhig, Math.Min(240, geduld / 2)); rest = abstand = zeit = ruhig = gehalten = 0; anlauf = unklar = 2; schlecht = 0; ziel = -1; gestiegen = false; bilder.Clear(); }
    // nach: Sekunden seit dem letzten Takt. Zurück kommt, wie weit das nächste Bild weitergeht, 0 heißt: noch nicht malen. bereite rechnet die Landschaft im neuen Maßstab vor und sagt, ob sie fertig ist
    public double Takt(double nach, double mindest, Func<double, bool> bereite) {
        if (abstand == 0) danach = nach; rest += Math.Min(.4, nach); abstand += nach; if (rest < Math.Max(mindest, Stufe > 0 ? .027 : .012)) return 0; double weiter = Math.Min(.2, rest); if (ziel < 0) Zaehle(abstand, danach); else Wechsle(abstand, bereite); rest = abstand = 0; return weiter; }
    // d: Sekunden seit dem letzten Bild. k: davon bis zum ersten Takt danach, so lange hat das Bild gebraucht. Mehr verrät das gedrosselte Malen nicht, ob es feiner ginge, zeigt nur der Versuch
    void Zaehle(double d, double k) {
        d = Math.Min(1, d); gehalten += d; if (anlauf > 0) { anlauf -= d; return; } bilder.Add(k); zeit += d; if (zeit < 1 || bilder.Count < 5) return; bilder.Sort(); double mitte = bilder[bilder.Count / 2], grenze = lahm[Stufe], z = zeit; bilder.Clear(); zeit = 0; ruhig = mitte < .04 ? ruhig + z : 0;
        if (mitte <= grenze) { schlecht = 0; unklar = 0; if (Stufe > 0 && ruhig >= geduld) Ziele(Stufe - 1); return; } if (Offen() && unklar < 4) { unklar += z; return; } // Solange die Platten noch gerechnet werden, ist es ohnehin langsamer
        schlecht += mitte > grenze * 3 ? 2 : 1; if (schlecht >= 3 && Stufe < 2) Ziele(Stufe + 1); }
    void Ziele(int stufe) { ziel = stufe; warten = 0; gefragt = -1; }
    // Erst wenn die Landschaft im neuen Maßstab bereitliegt, wird umgestellt. Sonst stünde Onno einen Moment still und spränge dann
    void Wechsle(double d, Func<double, bool> bereite) {
        warten += Math.Min(1, d); if (warten - gefragt < .25) return; gefragt = warten; bool da = bereite(fein[ziel] / fein[Stufe]), hoch = ziel < Stufe; if (!da && warten < (hoch ? 20 : 1.5)) return;
        if (!da && hoch) geduld = Math.Min(Hoechstens, geduld * 2); else { if (!hoch && gestiegen) geduld = gehalten < geduld * 4 ? Math.Min(Hoechstens, geduld * 2) : Math.Max(Ruhig, geduld / 2); gestiegen = hoch; Stufe = ziel; gehalten = 0; anlauf = 1; unklar = 0; } ziel = -1; ruhig = 0; schlecht = 0; }
}
partial class OnnoBuehne {
    // Bestellt alles, was zu sehen ist und gleich kommt, in anderem Maßstab. true: liegt fertig bereit
    public bool Vorgerechnet(double faktor) { if (!Platten.An) return true; double p = punkte; punkte = p * faktor; bereit = -1; Vorbereiten(); punkte = p; return !Platten.Offen; }
}
class Ruhebild : Grid {
    public readonly OnnoBuehne B = new OnnoBuehne { Szene = true, OhneEcken = true, Spaziert = true, IsHitTestVisible = false }; readonly TextBlock ort = Ui.Fett("", 17, F.Text), zeit = Ui.Text("", 15, F.Text); readonly Border schild; double takt = 9;
    public Ruhebild() {
        ClipToBounds = true; Background = F.Nacht; Cursor = Cursors.None; Focusable = false; B.HorizontalAlignment = HorizontalAlignment.Left; B.VerticalAlignment = VerticalAlignment.Top; Children.Add(B); foreach (var t in new[] { ort, zeit }) { t.TextWrapping = TextWrapping.NoWrap; t.VerticalAlignment = VerticalAlignment.Center; } zeit.Margin = new Thickness(12, 0, 0, 0);
        schild = new Border { Child = Ui.Reihe(ort, zeit), Background = F.B("#8C0B1730"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 7, 14, 8), Margin = new Thickness(18), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }; Children.Add(schild); SizeChanged += (s, e) => Lege(); }
    // Die Bühne ist 1000 mal 800. Breite Fenster sehen davon den unteren Teil, hohe die Mitte
    void Lege() { double w = Math.Max(ActualWidth, ActualHeight * 1.25), k = w / 1000, v = ActualHeight / k; if (k < .05) return; B.SichtOben = Math.Max(0, 773 - v); B.Width = w; B.Height = w * .8; B.Margin = new Thickness((ActualWidth - w) / 2, -B.SichtOben * k, 0, 0); B.Skala = 1.3 * k; B.Boden = 720 * k; B.V.Weite = w / B.Skala; }
    public void Weiter(double dt) { B.Weiter(dt); B.FussX = (500 + B.Gang) * B.ActualWidth / 1000; B.InvalidateVisual(); takt += dt; if (takt < .5) return; takt = 0; if (ort.Text != B.OrtName) ort.Text = B.OrtName; var z = DateTime.Now.ToString("HH:mm"); if (zeit.Text != z) zeit.Text = z; }
    // Bei jedem Bildtakt, nach Sekunden seit dem letzten. Malt so fein und so oft, wie der Rechner es schafft
    public Feinheit Fein = new Feinheit(); public void Takt(double nach, double mindest = 0) { double dt = Fein.Takt(nach, mindest, B.Vorgerechnet); if (dt <= 0) return; var c = B.CacheMode as BitmapCache; if ((c == null ? 1 : c.RenderAtScale) != Fein.Fein) B.CacheMode = Fein.Fein == 1 ? null : new BitmapCache(Fein.Fein); Weiter(dt); }
}
partial class Fenster {
    // ---------- Wann es losgeht und was es weckt ----------
    const double RuheNach = 300; Ruhebild ruhe; volatile bool ruht; double eingabeZeit, ruheAuf, geweckt = -9, ruheTakt, ruheBild; static readonly Feinheit ruheFein = new Feinheit(); bool hochWeg, ruheHand, ruheProbe; Point mausOrt;
    static bool RuheErlaubt { get { return Stand.Hole("ruhebild:aus") == 0; } }
    // Muss vor allen anderen Horchern stehen, damit die weckende Eingabe nichts weiter auslöst
    void RuheHorchen() {
        PreviewMouseMove += (s, e) => { var p = e.GetPosition(this); double weit = (p - mausOrt).Length; if (ruht && Jetzt - ruheAuf < (ruheHand ? 1.6 : .3)) { mausOrt = p; return; } if (weit < (ruht ? 5 : 1.5)) return; mausOrt = p; Eingabe(); };
        PreviewMouseDown += (s, e) => { if (Eingabe() || Jetzt - geweckt < .35) { hochWeg = true; e.Handled = true; } }; PreviewMouseUp += (s, e) => { if (hochWeg) { hochWeg = false; e.Handled = true; } }; PreviewMouseWheel += (s, e) => { if (Eingabe()) e.Handled = true; };
        PreviewKeyDown += (s, e) => { if (Eingabe() || e.IsRepeat && Jetzt - geweckt < 2) e.Handled = true; }; Deactivated += (s, e) => RuheEnde(); SizeChanged += (s, e) => eingabeZeit = Jetzt; }
    // true, wenn diese Eingabe das Ruhebild beendet hat
    bool Eingabe() { eingabeZeit = wachZeit = Jetzt; BildTakten(true); if (!ruht) return false; RuheEnde(); return true; }
    // Aus dem MIDI-Faden: Eine Taste klingt, sonst weckt sie nur
    bool RuheMidi(int s, int a, int b) { if (s == 0xF8 || s == 0xFE) return false; eingabeZeit = wachZeit = Jetzt; int typ = s >> 4; if (!ruht || typ == 8 || typ == 9 && b == 0) return false; int m = Verlegt(a); if (typ == 9) { if (midiTon[a] >= 0) klang.TasteAus(midiAls[a], midiTon[a]); midiKanal[a] = 1 << (s & 15); midiAls[a] = m; midiTon[a] = klang.TasteAn(m, Geraet.Staerke(b)); } Spaeter(() => { Eingabe(); if (typ == 9) { tasten.Unten.Add(m); tasten.InvalidateVisual(); } }); return true; }
    bool RuheFrei { get { if (titel != null || laeuft || automat != null || mikro != null || loop.Spielt || loop.NimmtAuf || UebungLaeuft || ruhe != null || studio != null && (studio.Spielt || studio.NimmtAuf || studio.ProbeLaeuft) || dj != null && (dj.Spielt || dj.Wartet || dj.ProbeLaeuft || pult.NimmtAuf) || klingt.Count > 0 || tasten.Unten.Count > 0 || Mouse.Captured != null || auswertung != null && auswertung.Uhr < 20) return false; var t = Keyboard.FocusedElement as TextBox; return t == null || t.Text == "" || t.IsReadOnly; } }
    void RuheStart(bool vonHand) {
        if (ruhe != null) return; var alles = Content as Grid; if (alles == null) return; if (onno != null && !onno.V.Versteckt) { onno.Still(); onno.V.Versteckt = true; onno.B.InvalidateVisual(); } if (stube != null) stube.Still(); stimmFolge.Clear(); StimmeAus(); HinweisWeg();
        Platten.Merke(); ruheFein.Neu(); ruhe = new Ruhebild { Fein = ruheFein }; KleideAn(ruhe.B.V); ruhe.B.V.Spiele("steh"); ruhe.B.Hintergrund = Laden.Raum("draussen"); ruhe.B.OrteLaden(); var r = ruhe; ruhe.B.Gegruesst = () => r.B.V.Spiele(zufall.Next(2) == 0 ? "wink" : "huetchen"); ruheHand = vonHand; ruheAuf = eingabeZeit = Jetzt; ruheBild = Jetzt; alles.Children.Add(ruhe); ruht = true; ruhe.Opacity = 0; Ui.Blende(ruhe, 1, vonHand ? 500 : 1800); if (!Program.Test || Messung.An) OnnoGleich(vonHand ? .7 : 2, () => { if (ruhe == r) Darunter(false); }); }
    // Was unter dem Ruhebild liegt, muss nicht mitgemalt werden. Es bleibt aber liegen, samt Rollstellung
    void Darunter(bool da) { foreach (UIElement x in ((Grid)Content).Children) if (x != ruhe && x != onno) x.Clip = da ? null : F.Kasten(new Rect(0, 0, 0, 0)); }
    void RuheEnde() { if (ruhe == null) return; Darunter(true); ((Grid)Content).Children.Remove(ruhe); ruhe = null; ruht = false; Platten.Leere(); geweckt = ruheSeit = onnoLetzt = eingabeZeit = Jetzt; }
    // Jeder Bildtakt. true: Das Ruhebild ist da, alles andere hat Pause
    bool RuheTakt(double dt) {
        if (ruhe != null) { double j = Jetzt, nach = j - ruheBild; ruheBild = j; ruhe.Takt(nach); return true; }
        ruheTakt += dt; if (ruheTakt < 1) return false; ruheTakt = 0; if (!RuheFrei) { eingabeZeit = Jetzt; return false; } if (Program.Test && !ruheProbe || !IsActive && !ruheProbe || WindowState == WindowState.Minimized || !RuheErlaubt || Jetzt - eingabeZeit < RuheNach) return false; RuheStart(false); return true; }
    // Schalter in der Teestube, bei Onnos übrigen Einstellungen
    UIElement RuheKarte() { var w = Ui.Wahl(new[] { new[] { "0", "Nach 5 Minuten" }, new[] { "1", "Nie von allein" } }, () => Stand.Hole("ruhebild:aus").ToString(), x => Stand.Setze("ruhebild:aus", int.Parse(x))); w.Background = F.Hoch; w.HorizontalAlignment = HorizontalAlignment.Left; return Ui.Spalte(Ui.Rand(Ui.Fett("Onno geht allein spazieren", 17), 0, 18, 0, 2), Ui.Rand(Ui.Text("Rührt sich nichts mehr, füllt er den ganzen Bildschirm. Eine Bewegung holt alles zurück.", 13.5, F.Text2), 0, 0, 0, 9), w, SchonerKnoepfe()); }
}
}
