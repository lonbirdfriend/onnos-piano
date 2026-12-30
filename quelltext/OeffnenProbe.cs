// Selbsttest: Was man sieht, wenn man das Studio zum ersten Mal aufmacht (KLAVIER_NUR=oeffnen)
#if PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void ProbeOeffnen(Action<string, bool> ok, Action<string> foto) {
        Wechsle("Studio"); Warte(300); studio.Halt(); StudioKasten.Beispiel(studio, instrumente); unberuehrt = studio.Text(); studio.Vergiss(); studio.Geaendert = false; ZeigeStudio(); StudioTasten(); FussPassen(); UpdateLayout(); strahl.Passe(); HinweisWeg(); Warte(200); UpdateLayout(); foto("oeffnen-song"); ok("Der Song füllt das Bild", studio.Bausteine.Count > 0);
        Umschalten(true); UpdateLayout(); Warte(200); foto("oeffnen-live"); ok("Live zeigt Teile", LiveAn);
        // Der Umschalter ist groß, steht oben und bleibt beim Wechsel unter dem Zeiger stehen
        Func<int, Button> seite = i => ((StackPanel)gesichter.Child).Children.OfType<Button>().ElementAt(i); Func<FrameworkElement, Point> wo = e => e.TranslatePoint(new Point(0, 0), (UIElement)Content); var l = wo(gesichter); ok("In Live bleibt Rückgängig oben stehen", studioRueck.IsVisible); Druck(seite(0)); UpdateLayout(); var s = wo(gesichter); ok("Ein Klick auf „Song“ geht zurück", !LiveAn); ok("Der Umschalter springt beim Wechsel nicht (" + l + " und " + s + ")", (l - s).Length < 1); ok("Umschalter: beide Seiten mindestens 80 breit und 38 hoch", seite(0).ActualWidth >= 80 && seite(1).ActualWidth >= 80 && seite(0).ActualHeight >= 38); ok("Der Umschalter ragt in nichts hinein", s.X + gesichter.ActualWidth <= wo(studioRueck).X);
        Druck(seite(1)); ok("Ein Klick auf „Live“ geht hin", LiveAn); Umschalten(false); UpdateLayout();
        // Mitten in der Fahrt: Die Spalten gehen auseinander und wieder zusammen, danach steht alles wie sonst
        Umschalten(true); UpdateLayout(); live.Schieb(spalteBreit); Warte(60); live.Takt(); foto("fahrt-hin"); Warte(400); live.Takt(); bool da = false; live.Schieb(spalteBreit, () => da = true); ok("Die Rückfahrt ist nicht sofort zu Ende", !da); Warte(120); live.Takt(); foto("fahrt-her"); double t0 = Jetzt; while (!da && Jetzt - t0 < 2) { Warte(20); live.Takt(); } ok("Sie dauert höchstens 400 ms und meldet sich einmal", da && LiveBild.Schiebezeit <= .4); Umschalten(false); UpdateLayout(); ok("Danach stehen die Spuren da", strahl.Visibility == Visibility.Visible && live.Visibility != Visibility.Visible);
        // Knopf „Klang“ an der gewählten Spur
        strahl.SpurWahl = 1; strahl.InvalidateVisual(); UpdateLayout(); foto("klang-knopf"); double z = strahl.Zeile, y = strahl.Oben(1); if (z >= 36) { double x = strahl.Kopf - 80, ky = y + (z >= 52 ? 30 : z * .7); Func<bool> undo = () => studio.KannZurueck; bool vorher = undo(); strahl.Runter(new Point(x, ky), 1); strahl.Hoch(new Point(x, ky)); UpdateLayout(); ok("Knopf „Klang“ öffnet das Klangfeld dieser Spur", feldArt == "klang" && feldSpur == 1); ok("und ändert nichts am Song", undo() == vorher); foto("klang-offen"); FeldZu(); UpdateLayout();
            z = strahl.Zeile; y = strahl.Oben(1); if (z >= 52) { double laut = studio.Spuren[1].Laut; strahl.Runter(new Point(x, y + 30), 1); strahl.Rueber(new Point(x - 25, y + 30)); strahl.Hoch(new Point(x - 25, y + 30)); ok("Zur Seite gezogen stellt er die Lautstärke", studio.Spuren[1].Laut != laut && feldArt == null); StudioZurueck(false); ok("Ein Schritt zurück stellt sie wieder her", Math.Abs(studio.Spuren[1].Laut - laut) < 1e-6); }
            strahl.SpurWahl = 1; strahl.Runter(new Point(x, strahl.Oben(2) + strahl.Zeile / 2 - 8), 1); strahl.Hoch(new Point(x, 0)); ok("Eine andere Spur wird dort nur gewählt", strahl.SpurWahl == 2 && feldArt == null); }
        Umschalten(true); UpdateLayout(); var r = live.Ort(2, 0); live.Runter(1, new Point(strahl.Kopf - 80, r.Y + 30)); live.Hoch(1, new Point(0, 0)); UpdateLayout(); ok("Auch in Live öffnet er das Klangfeld", feldArt == "klang" && feldSpur == 2 && LiveAn); foto("klang-live"); FeldZu(); Umschalten(false);
        // Nach der eigenen Stimme schlägt „Und jetzt?“ zuerst das Drehen vor
        StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); var form = new Synth().Neu((q, v) => { q.Welle = "aufnahme"; q.Aufnahme = "probe-stimme"; }); studio.Spuren[3].Mit = new Instrument { Name = "Meine Stimme", Gruppe = instrumente[0].Gruppe, Symbol = "st-mikro", Synth = form, Datei = instrumente[0].Datei }; StudioNeu(); stimmeNeu = "probe-stimme"; ok("Die Spur mit der eigenen Stimme wird gefunden (" + StimmSpur + ")", StimmSpur == 3); FehltZeigen(); UpdateLayout(); foto("und-jetzt-klang"); var drehen = TourSuche(fehltZeile, e => TourHeisst(e, "Dreh an deinem Klang")) as Button; ok("„Und jetzt?“ schlägt zuerst das Drehen vor", drehen != null); if (drehen != null) { Druck(drehen); UpdateLayout(); ok("Der Vorschlag öffnet ihr Klangfeld", feldArt == "klang" && feldSpur == 3); FeldZu(); UpdateLayout(); ok("Danach kommt der gewöhnliche nächste Schritt", TourSuche(fehltZeile, e => TourHeisst(e, "Dreh an deinem Klang")) == null); }
        StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); strahl.SpurWahl = -1; StudioNeu(); }
}
}
#endif
