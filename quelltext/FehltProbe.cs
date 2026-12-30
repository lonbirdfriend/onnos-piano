// Selbsttest für das Fenster „Das kommt nicht mit“ vor dem Teilen (Gruppe „teilen“, siehe TeilenProbe.cs)
#if PROBE && NETZ
namespace Klavier { partial class Fenster { void ProbeFehlt(System.Action<string, bool> ok, System.Action<string> foto) { } } } // im Browser zeigt die Seite das Blatt danach
#elif PROBE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Klavier {
partial class Fenster {
    // „Das kommt nicht mit“: Teile, Ideen, eigene Aufnahmen und selbst gebaute Klänge kennt der Server noch nicht
    void ProbeFehlt(Action<string, bool> ok, Action<string> foto) {
        var o = Path.Combine(Path.GetTempPath(), "klavier-fehlt-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(o); var altKlang = EigeneKlaenge.Ordner; EigeneKlaenge.Ordner = Path.Combine(o, "Klänge"); Directory.CreateDirectory(EigeneKlaenge.Ordner); studioOrdner = Path.Combine(o, "Songs"); Directory.CreateDirectory(studioOrdner); Wechsle("Studio"); studio.Halt(); var alt = studio.Text(); var altName = studio.Name;
        Func<List<string>> texte = () => { UpdateLayout(); return FreiTexte(decke); }; Func<bool> fragt = () => texte().Contains(Spr.T("Das kommt nicht mit")), blatt = () => { UpdateLayout(); return FreiKnopf(decke, "Link machen") != null; }; Func<Button> musik = () => { UpdateLayout(); return FreiKnopf(decke, Spr.T("Als Musikdatei", "teilen")); };
        try {
            var s = new Servernachbau(); Online.Stelle(pSeite, pAdresse, pSchluessel, o); Online.Nachbau(new Konto(null, "", o, s.Ruf)); ProbeTon(300, 1).Schreibe(Path.Combine(EigeneKlaenge.Ordner, "Hund.wav"));
            Pruefsong(studio); studio.Name = "Alles drin"; studio.Spuren[3].Mit = SynthWerk.Mach("Meine Säge", new Synth().Neu((x, v) => x.Welle = "saege")); studio.Bausteine.Add(new Baustein { M = EigenMuster("Hund"), Spur = 4, Start = 0, Lang = 4 }); studio.Neu(); StudioNeu(); unberuehrt = null;
            var voll = studio.Text(); var tb = studio.TeilbareFassung(); var q = Boardsong.Pruefe(tb.Text); ok("FEHLT Teile, Synthspur, Aufnahme und Idee: ungekürzt sagt die Prüfung „" + (Boardsong.Pruefe(voll).Wort ?? "gut") + "“, die teilbare Fassung „" + (q.Wort ?? "gut") + "“", studio.HatIdeen && Boardsong.Pruefe(voll).Wort != null && q.Wort == null && q.Verloren.Count == 0 && ServerSagt(tb.Text) == "gut"); ok("FEHLT Vier Zeilen: " + string.Join(", ", tb.Fehlt.ToArray()), tb.Fehlt.Count == 4 && !tb.ZuWenig);
            SongTeilen(); ok("FEHLT Erst das Fenster, mit jeder Zeile, noch kein Teilen-Blatt", fragt() && tb.Fehlt.All(texte().Contains) && !blatt() && FreiKnopf(decke, "Trotzdem teilen") != null && musik() != null); ok("FEHLT Knöpfe groß genug", Alle<Button>(decke).Where(b => b.Content != null && b.ActualWidth > 60).All(b => b.ActualHeight >= 44)); DeckeSofort(); var g = Gekappt((FrameworkElement)decke.Children[1]); ok("FEHLT Nichts abgeschnitten " + string.Join(" | ", g.ToArray()), g.Count == 0); foto("teilen-fehlt");
            TasteUnten(this, Taste(Key.Escape, false)); ok("FEHLT Esc schließt, nichts ging hinaus, der Song ist unverändert", decke.Visibility != Visibility.Visible && s.Song == null && studio.Text() == voll);
            SongTeilen(); OnlineDrueck("Trotzdem teilen"); UpdateLayout(); ok("FEHLT „Trotzdem teilen“ führt zum Blatt", blatt() && !fragt()); OnlineDrueck("Link machen"); ok("FEHLT Hinaus geht die teilbare Fassung", OnlineBis(() => s.Song != null) && (string)s.Song["p_datei"] == q.MitHerkunft && !((string)s.Song["p_datei"]).Contains("~Hund")); OnlineBis(() => OnlineSteht("Dein Link ist da")); DeckeZu();
            SongTeilen(); TasteUnten(this, Taste(Key.Enter, false)); UpdateLayout(); ok("FEHLT Die Eingabetaste auch", blatt()); OnlineDrueck("Allen auf dem Board zeigen"); ok("FEHLT Von dort aufs Board: kein zweites Mal gefragt", !fragt() && decke.Visibility == Visibility.Visible); DeckeZu(); SongZeigen(); ok("FEHLT Gleich aufs Board: da steht es auch", fragt()); OnlineDrueck("Trotzdem teilen"); ok("FEHLT und danach geht es dort weiter", !fragt() && decke.Visibility == Visibility.Visible); DeckeZu();
            SongTeilen(); Druck(musik()); UpdateLayout(); ok("FEHLT „Als Musikdatei“ fragt nach dem Namen", FreiKnopf(decke, "Musikdatei machen") != null); DeckeZu();
            unberuehrt = studio.Text(); SongTeilen(); OnlineDrueck("Trotzdem teilen"); UpdateLayout(); ok("FEHLT Unberührt bleibt unberührt, auch wenn etwas fehlt", Alle<TextBox>(decke).Any(x => x.Text == TeilText("Alles drin", true, false))); DeckeZu(); unberuehrt = null;
            // Bleibt nichts Hörbares, hilft nur die Musikdatei
            Action<string> nur = was => { SongTeilen(); ok("FEHLT " + was + ": gleich zur Musikdatei, kein „Trotzdem teilen“", fragt() && FreiKnopf(decke, "Trotzdem teilen") == null && musik() != null && texte().Contains(Spr.T("Ohne das bleibt für einen Link zu wenig übrig. In der Musikdatei klingt dein Song genau so wie hier."))); }; studio.Leere(); studio.Bausteine.Add(new Baustein { M = EigenMuster("Hund"), Spur = 0, Start = 0, Lang = 4 }); studio.Neu(); StudioNeu(); nur("Nur eine Aufnahme"); DeckeSofort(); foto("teilen-fehlt-alles"); TasteUnten(this, Taste(Key.Enter, false)); UpdateLayout(); ok("FEHLT Eingabe macht dort die Musikdatei", FreiKnopf(decke, "Musikdatei machen") != null); DeckeZu();
            studio.Spuren[1].Stumm = true; studio.Bausteine.Add(new Baustein { M = PaketJetzt.Von("beat").First(), Spur = 1, Start = 0, Lang = 32 }); studio.Neu(); nur("Der Rest ist stumm"); DeckeZu();
            StudioKasten.Beispiel(studio, instrumente); studio.Neu(); StudioNeu(); SongTeilen(); ok("FEHLT Ein Song, bei dem alles mitkommt, wird nicht gefragt", !fragt() && blatt()); DeckeZu(); Online.Stelle("", "", "", o); studio.Lies(voll); SongTeilen(); ok("FEHLT Ohne Server gibt es keinen Link, also auch keine Frage", !fragt() && FreiKnopf(decke, "Als Musikdatei speichern") != null); DeckeZu();
        } catch (Exception e) { ok("FEHLT Abgebrochen: " + e, false); } finally { DeckeZu(); HinweisWeg(); Online.Stelle("", "", "", o); Online.Nochmal(); unberuehrt = null; studio.Halt(); studio.Leere(); studio.Lies(alt); studio.Name = altName; studio.Vergiss(); studio.Geaendert = false; EigeneKlaenge.Ordner = altKlang; Wechsle("Instrumente"); studioOrdner = null; letzter = bausteine = null; studioDatei = null; try { Directory.Delete(o, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } } }
}
}
#endif
