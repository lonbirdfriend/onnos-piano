// Selbsttest: Klänge im Kasten links anhören, aussuchen und auf eine Spur ziehen (KLAVIER_NUR=klangkasten)
#if PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void ProbeKlangkasten(Action<string, bool> ok, Action<string> foto) {
        Wechsle("Studio"); Warte(200); studio.Halt(); StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); kasten = "fertig"; suchText = ""; FeldZu(); strahl.SpurWahl = -1; sorteWahl = KlangSorte; StudioLinksZeigen(); StudioNeu(); UpdateLayout(); strahl.Passe(); var r = bausteinRegal; Func<Func<bool>, bool> bis = f => { double t0 = Jetzt; while (!f() && Jetzt - t0 < 25) Warte(30); return f(); };
        int meine = SynthWerk.Namen.Count(n => SynthWerk.Meiner(n, StudioSuch) != null); ok("Kategorie „Klänge“: zwölf eingebaute und " + meine + " eigene", r.Zahl == 12 + meine); foto("kasten-klaenge"); var alle = r.Teile.Last().M; var m = alle[1]; var bassKlang = alle.First(x => x.Mit.Synth.Art == "bass"); var glocke = alle.First(x => x.Mit.Synth.Art == "glocke");
        r.ZeigeMuster(m); r.UpdateLayout(); var o = r.Mitte(m); r.Runter(o); r.Hoch(o); ok("Antippen spielt ihn vor", bis(() => studio.ProbeLaeuft && studio.Probe.Id == m.Id)); r.Runter(o); r.Hoch(o); ok("Noch einmal, und er ist still", !studio.ProbeLaeuft); var ort = r.Mitte(glocke); if (ort.X >= 0) { r.Runter(ort); r.Hoch(ort); r.Runter(o); r.Hoch(o); ok("Zwei schnell nacheinander: Es klingt der letzte", bis(() => studio.ProbeLaeuft && studio.Probe.Id == m.Id)); studio.ProbeAus(); klangWill = null; }
        // Plus
        Action<Muster> plus = x => { r = bausteinRegal; r.ZeigeMuster(x); r.UpdateLayout(); var q = r.Mitte(x); var p = new Point(r.ActualWidth - 30, q.Y); r.Runter(p); r.Hoch(p); UpdateLayout(); }; var vor = studio.Text(); strahl.SpurWahl = 1; plus(bassKlang); ok("Plus: Die gewählte Spur klingt danach, ihre Bausteine bleiben", studio.Spuren[1].Mit != null && studio.Spuren[1].Mit.Name == bassKlang.Name && studio.Bausteine.Count(b => b.Spur == 1) == 1); foto("kasten-klang-gelegt"); StudioZurueck(false); ok("Ein Schritt zurück", studio.Text() == vor);
        strahl.SpurWahl = 0; plus(bassKlang); ok("Auf dem Schlagzeug ändert sich nichts", studio.Text() == vor); int spuren = studio.Spuren.Count; strahl.SpurWahl = -1; plus(glocke); ok("Ohne gewählte Spur kommt eine neue dazu, die Tasten sind bereit", studio.Spuren.Count == spuren + 1 && strahl.SpurWahl == spuren && SpurInstrument(spuren).Name == glocke.Name && aktuell.Name == glocke.Name && tasten.IsVisible); StudioZurueck(false); ok("Auch das ist ein Schritt zurück", studio.Spuren.Count == spuren && studio.Text() == vor); tastenWahl = null; StudioTasten(); UpdateLayout(); strahl.Passe();
        // Ziehen
        Action<Muster, Func<Point>, bool> zieh = (x, wohin, bild) => { r = bausteinRegal; r.ZeigeMuster(x); r.UpdateLayout(); var q = r.Mitte(x); Func<Point> p = () => strahl.TranslatePoint(wohin(), (UIElement)Content); r.Runter(q); r.Rueber(new Point(q.X + 30, q.Y), p); r.Rueber(new Point(q.X + 60, q.Y), p); if (bild) { UpdateLayout(); foto("kasten-klang-zug"); } r.Hoch(new Point(q.X + 60, q.Y)); UpdateLayout(); };
        zieh(glocke, () => new Point(strahl.Kopf + 90, strahl.Oben(2) + strahl.Zeile / 2), true); ok("Hinübergezogen: Spur 3 hat den Klang, kein neuer Baustein", studio.Spuren[2].Mit != null && studio.Spuren[2].Mit.Name == glocke.Name && studio.Bausteine.Count == 9 && strahl.KlangZiel < 0 && studioGeist == null); StudioZurueck(false); ok("Ein Schritt zurück nach dem Ziehen", studio.Text() == vor); zieh(glocke, () => new Point(20, 20), false); ok("Auf „Spur“ gezogen: eine neue Spur", studio.Spuren.Count == spuren + 1); StudioZurueck(false); zieh(glocke, () => new Point(-200, 100), false); ok("Daneben losgelassen: nichts passiert", studio.Text() == vor); tastenWahl = null; StudioTasten(); UpdateLayout(); strahl.Passe();
        // Merken, suchen, wieder weg
        klangSpur = 1; KlangNimm(bassKlang.Mit); var neu = KlangMerken(); ok("Gemerkt steht er oben unter „Meine Klänge“", neu != null && bausteinRegal.Zahl == 13 + meine && bausteinRegal.Teile[0].M.Any(x => x.Name == neu)); foto("kasten-klaenge-meine"); strahl.SpurWahl = 2; var ich = bausteinRegal.Teile[0].M.First(x => x.Name == neu); plus(ich); ok("Auch der eigene lässt sich legen", studio.Spuren[2].Mit != null && studio.Spuren[2].Mit.Name == neu); if (neu != null) KlangLoeschen(neu); ok("Gelöscht ist er aus dem Kasten", bausteinRegal.Zahl == 12 + meine);
        suchText = Anzeige.Von(glocke); RegalFuellen(true); ok("Suchen findet ihn", bausteinRegal.Zahl >= 1 && bausteinRegal.Zahl < 6); suchText = "";
        // In Live geht dasselbe auf die Zeilen
        studio.Halt(); StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); StudioNeu(); Umschalten(true); liveHolt = true; StudioLinksZeigen(); UpdateLayout(); Warte(60); r = bausteinRegal; r.ZeigeMuster(glocke); r.UpdateLayout(); { var q = r.Mitte(glocke); var zeile = live.Ort(2, 0); Func<Point> p = () => live.TranslatePoint(new Point(zeile.X + 20, zeile.Y + 20), (UIElement)Content); r.Runter(q); r.Rueber(new Point(q.X + 30, q.Y), p); r.Rueber(new Point(q.X + 60, q.Y), p); r.Hoch(new Point(q.X + 60, q.Y)); ok("In Live auf eine Zeile gezogen", studio.Spuren[2].Mit != null && studio.Spuren[2].Mit.Name == glocke.Name); foto("kasten-klaenge-live"); } Umschalten(false); FeldZu();
        sorteWahl = -1; tastenWahl = null; StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); strahl.SpurWahl = -1; StudioLinksZeigen(); StudioNeu(); StudioTasten(); HinweisWeg(); }
}
}
#endif
