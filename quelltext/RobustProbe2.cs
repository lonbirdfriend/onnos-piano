// Selbsttest für das Sichern nebenher: Loops, Studio-Songs und Aufnahmen kurz nach der letzten Änderung auf der Platte, dazu Dateidialog, Spuren im laufenden Song und der Bildtakt in Ruhe. Läuft in der Gruppe „profile“ mit
#if PROBE
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace Klavier {
partial class Fenster {
    bool RobustBis(Func<bool> w, int ms) { var u = Stopwatch.StartNew(); while (!w() && u.ElapsedMilliseconds < ms) Warte(20); return w(); }
    void RobustLoops(Action<string, bool> ok, string o) {
        loopTest = Path.Combine(o, "Loops"); Wechsle("Looper"); loop.Leeren(); loopDatei = null; loopFehlt = 0; loopWieder = 0; Func<string[]> da = () => Directory.Exists(loopTest) ? Directory.GetFiles(loopTest, "*.loop") : new string[0]; Func<int, string> text = n => { try { return da().Length == n ? File.ReadAllText(da().OrderBy(File.GetLastWriteTime).Last(), Encoding.UTF8) : ""; } catch (IOException) { return ""; } }; int nr; Action nimm = () => { LoopKnopf(); Spiel(60, 90); Spiel(64, 90); LoopKnopf(); };
        try {
            nimm(); var u = Stopwatch.StartNew(); ok("Loop: kurz nach der Aufnahme von selbst gesichert, nach " + (RobustBis(() => !loop.Geaendert && text(1) == loop.Text(out nr), 6000) ? u.ElapsedMilliseconds + " ms" : "gar nicht"), text(1) == loop.Text(out nr));
            loopWieder = 0; var vorher = text(1); LoopKnopf(); Spiel(67, 80); ok("Loop: Eine laufende Aufnahme steht noch nicht im Text", loop.NimmtAuf && loop.Text(out nr) == vorher); LoopKnopf(); loop.Laut(loop.Spuren[0], .5); ok("Loop: Die nächste Änderung geht in dieselbe Datei", RobustBis(() => text(1) != vorher && text(1) == loop.Text(out nr) && !loop.Geaendert, 6000));
            var eins = loopDatei.Ort; using (new FileStream(eins, FileMode.Open, FileAccess.Read, FileShare.None)) {
                hinweis.Child = null; loopGesagt = -999; loop.Laut(loop.Spuren[0], .6); RobustBis(() => { loopWieder = 0; return loopFehlt >= 3; }, 15000); Warte(700); ok("Loop: Lässt er sich nicht schreiben, sagt das Programm es. " + HinweisText, HinweisText.Contains("Dein Loop lässt sich gerade nicht sichern") && loop.Geaendert); ok("Loop: Auch das Schließen merkt es", !LoopSichern()); }
            loopWieder = 0; ok("Loop: Sobald es wieder geht, ist er gesichert", RobustBis(() => !loop.Geaendert && loopFehlt == 0, 9000) && text(1) == loop.Text(out nr)); HinweisWeg();
            var name = Path.Combine(loopTest, "Mein Loop.loop"); loop.Speichere(name); LoopDateiWeg(); ok("Loop: Selbst gespeichert, dann braucht es die Sicherung nicht mehr", RobustBis(() => da().Length == 1 && !File.Exists(eins) && !File.Exists(eins + ".bak"), 3000) && File.Exists(name));
            loop.Laut(loop.Spuren[0], .7); ok("Loop: Danach geändert, der gespeicherte bleibt, wie er war", LoopSichern() && da().Length == 2 && File.ReadAllText(name, Encoding.UTF8) != loop.Text(out nr)); var zwei = loopDatei.Ort; loop.Laut(loop.Spuren[0], .75); LoopZu(); ok("Loop: Beim Schließen bleibt genau die eine Datei, ohne Reste", File.Exists(zwei) && Directory.GetFiles(loopTest).Length == 2);
            loopDatei = null; File.Move(zwei, zwei + ".bak"); LoopWaisen(); ok("Loop: Strom weg genau beim Austauschen, die Fassung davor kommt wieder", File.Exists(zwei) && !File.Exists(zwei + ".bak")); loop.Lade(zwei, instrumente); ok("Loop: Sie lässt sich öffnen", loop.Spuren.Count == 2 && !loop.Geaendert);
            for (int i = 0; i < 8; i++) File.WriteAllText(Path.Combine(loopTest, "Gesichert 01.02. um 10.00.0" + i + ".loop"), "x"); LoopAlteWeg(null); ok("Loop: Fünf Sicherungen bleiben, eigene Loops immer", da().Length == 6 && File.Exists(name));
            loop.Laut(loop.Spuren[0], .3); LoopSichern(); var drei = loopDatei.Ort; loop.Leeren(); LoopZu(); ok("Loop: Weggeworfen ist weggeworfen", !File.Exists(drei));
            for (int s = 0; s < 6; s++) { LoopKnopf(); for (int i = 0; i < 6; i++) Spiel(50 + s * 3 + i, 12); LoopKnopf(); } foreach (var s in loop.Spuren) s.Noten = s.Noten.Concat(Enumerable.Range(0, 3000).Select(i => new LNote { T = 3, D = .1, M = 60, V = 1 })).ToList(); /* neue Liste statt Anhängen: der Loop läuft und zählt die alte gerade durch */ loop.Stumm(loop.Spuren[0], true); u.Restart(); loop.Text(out nr); ok("Loop: Sechs Spuren mit je 3000 Tönen als Text in " + u.ElapsedMilliseconds + " ms", u.ElapsedMilliseconds < 400);
        } finally { loop.Leeren(); loop.Halt(); loopTest = null; loopDatei = null; loopFehlt = 0; HinweisWeg(); hinweis.Child = null; LoopBild(); } }

    void RobustStudio(Action<string, bool> ok, string o) {
        bool tg = tourGefragt; tourGefragt = true; Wechsle("Studio"); Warte(200); var altLetzter = letzter; var altText = studio.Text(); var altKlang = Path.Combine(o, "Klang"); string altOrdner = EigeneKlaenge.Ordner; var f = Path.Combine(o, "Zuletzt.song"); Func<string> liegt = () => { try { return File.ReadAllText(f, Encoding.UTF8); } catch (IOException) { return ""; } };
        try {
            // Sichern kurz nach der Änderung
            letzter = new LetzterStand(o, "Zuletzt", ".song"); sichernProbe = true; songWieder = 0; studioZeit = Jetzt + 999; StudioKasten.Beispiel(studio, instrumente); studio.Name = "Robust"; studio.Neu(); var u = Stopwatch.StartNew(); bool da = RobustBis(() => !studio.Geaendert && liegt().StartsWith(studio.Text()), 8000); ok("Song: kurz nach der letzten Änderung von selbst gesichert, nach " + u.ElapsedMilliseconds + " ms", da && u.ElapsedMilliseconds < 7000); studio.Spuren[0].Laut = .33; studio.Regle(); ok("Song: die nächste Änderung auch", RobustBis(() => !studio.Geaendert && liegt().StartsWith(studio.Text()), 9000));
            var m = Pakete.SelectMany(p => p.Muster).Where(x => x.Sorte == "beat" || x.Sorte == "bass").Take(24).ToList(); studio.Leere(); while (studio.Spuren.Count < Studio.MaxSpuren) studio.Spuren.Add(new StudioSpur()); for (int s = 0; s < Studio.MaxSpuren; s++) for (int t = 0; t < Studio.MaxTakte; t += 4) studio.Bausteine.Add(new Baustein { Spur = s, M = m[(s + t) % m.Count], Start = t * 4, Lang = 16 }); u.Restart(); for (int i = 0; i < 5; i++) studio.Text(); double ms = u.Elapsed.TotalMilliseconds / 5; ok("Song: Der größte Song mit " + studio.Bausteine.Count + " Bausteinen ist in " + ms.ToString("0.0") + " ms aufgeschrieben, das merkt beim Spielen niemand", ms < 40);
            // Spuren kommen und gehen, während der Klangfaden spielt
            sichernProbe = false; string schief = null; var altFehler = studio.Fehler; studio.Fehler = t => schief = t; StudioKasten.Beispiel(studio, instrumente); studio.Neu(); studio.Spiele(); RobustBis(() => studio.Spielt && !studio.Wartet, 6000); int mal = 0; double groesste = 0; u.Restart(); while (u.ElapsedMilliseconds < 2500) { var e = Stopwatch.StartNew(); studio.SpurDoppelt(0); studio.Spuren.Add(new StudioSpur()); studio.Spuren.RemoveAt(studio.Spuren.Count - 1); studio.SetzeSolo(1, mal % 2 == 0); studio.SpurWeg(1); groesste = Math.Max(groesste, e.Elapsed.TotalMilliseconds); if (++mal % 8 == 0) Warte(1); }
            double p0 = studio.Pos; ok("Spuren: " + mal + "-mal verdoppelt und gelöscht, während der Song spielt. Er spielt weiter, ohne Fehler", schief == null && studio.Spielt && RobustBis(() => Math.Abs(studio.Pos - p0) > .2, 3000)); ok("Spuren: Der Klangfaden hat seine eigene Liste", studio.EigeneListe()); studio.Halt(); studio.Fehler = altFehler;
            // Aufnahme, dann Absturz
            EigeneKlaenge.Ordner = altKlang; sichernProbe = true; var ton = ProbeTon(440, 1); AufnahmeMerken(ton); ok("Aufnahme: liegt gleich danach auf der Platte", RobustBis(() => File.Exists(AufnahmeOrt), 3000)); HinweisWeg(); AufnahmeHolen(); var klang1 = Directory.GetFiles(altKlang, "*.wav"); ok("Aufnahme: Nach einem Absturz ist sie ein eigener Klang. " + HinweisText, klang1.Length == 1 && Klangdatei.Laenge(klang1[0]) > .9 && !File.Exists(AufnahmeOrt) && HinweisText.Contains("„Aufnahme"));
            AufnahmeMerken(ton); AufnahmeWeg(); Warte(400); ok("Aufnahme: Behalten oder weggelegt, dann bleibt keine Abschrift", !File.Exists(AufnahmeOrt)); AufnahmeMerken(new Wav { Rate = 44100, D = new float[44100] }); Warte(300); ok("Aufnahme: Stille wird nicht aufgehoben", !File.Exists(AufnahmeOrt));
        } finally { sichernProbe = false; EigeneKlaenge.Ordner = altOrdner; eigenListe = null; letzter = altLetzter; studio.Halt(); studio.Lies(altText); studio.Vergiss(); studio.Geaendert = false; StudioNeu(); studioZeit = Jetzt; tourGefragt = tg; HinweisWeg(); hinweis.Child = null; } }

    void RobustRuhe(Action<string, bool> ok, string o) {
#if !NETZ
        // Dateidialog: Windows verstellt das Arbeitsverzeichnis, solange er offen ist und danach
        var haus = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); Func<string> hier = () => Environment.CurrentDirectory.TrimEnd('\\'); string waehrend = "", gleich = ""; var erg = Dateidialog.Zeig(new Microsoft.Win32.OpenFileDialog(), this, () => { Environment.CurrentDirectory = o; gleich = LoopOrdner + "|" + Klein.Finde("daten/instrumente.txt"); Warte(250); waehrend = hier(); Environment.CurrentDirectory = o; return false; });
        ok("Dateidialog: Das Arbeitsverzeichnis stimmt währenddessen und danach", erg == null && waehrend == haus && hier() == haus); ok("Dateidialog: Klänge und eigene Ordner hängen nie daran", gleich.Split('|').All(x => x.StartsWith(haus, StringComparison.OrdinalIgnoreCase)) && instrumente.All(i => i.Datei == null || Path.IsPathRooted(i.Datei)) && Path.IsPathRooted(Klang.Standard));
        try { Dateidialog.Zeig(new Microsoft.Win32.OpenFileDialog(), this, () => { Environment.CurrentDirectory = o; throw new InvalidOperationException(); }); } catch (InvalidOperationException) { } ok("Dateidialog: auch wenn er scheitert", hier() == haus);
#endif
        // Bildtakt
        try {
            Wechsle("Songs"); HinweisWeg(); onno.Still(); onno.V.Versteckt = true; tasten.Unten.Clear(); Action still = () => { eingabeZeit = Jetzt - 10; }; bildProbe = true; still(); ok("Ruhe: Nichts rührt sich, der Bildtakt hört auf", RobustBis(() => { still(); return !bildVoll; }, 2000)); int n = BildNr; double t0 = pruefTakt; Warte(600); ok("Ruhe: In einer halben Sekunde kein Bild (" + (BildNr - n) + ")", BildNr == n && !bildVoll);
            Eingabe(); ok("Ruhe: Eine Eingabe holt ihn sofort zurück", bildVoll); n = BildNr; Warte(500); ok("Ruhe: Danach laufen die Bilder wieder (" + (BildNr - n) + ")", BildNr - n > 8 && bildVoll); still(); RobustBis(() => { still(); return !bildVoll; }, 2000); var u = Stopwatch.StartNew(); onno.V.Versteckt = false; onno.V.Spiele("steh"); ok("Ruhe: Kommt Onno, ist er nach " + (RobustBis(() => bildVoll, 1000) ? u.ElapsedMilliseconds + " ms" : "nie") + " wieder da", bildVoll); onno.V.Versteckt = true;
            Oeffne(Directory.GetFiles("Lieder/1 Zum Anfangen", "*.mid")[0]); modus = "hoeren"; Start(); still(); Warte(400); ok("Ruhe: Spielt ein Lied, bleibt der volle Takt", laeuft && bildVoll); Pause(); Stopp();
            Wechsle("Looper"); loop.SetzeBeat("Pop"); LoopKnopf(); Spiel(60, 60); LoopKnopf(); still(); Warte(400); ok("Ruhe: Läuft ein Loop, bleibt der volle Takt", loop.Spielt && bildVoll); loop.Leeren(); loop.Halt();
        } finally { bildProbe = false; BildTakten(true); loop.Leeren(); loop.Halt(); eingabeZeit = Jetzt; Wechsle("Instrumente"); } }
}
partial class Studio { internal bool EigeneListe() { return !ReferenceEquals(lauf.Spuren, Spuren) && lauf.Spuren.SequenceEqual(Spuren); } }
}
#endif
