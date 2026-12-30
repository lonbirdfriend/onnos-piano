// Selbsttest, Gruppe „mitschrift“: Ein mitgeschriebenes Set geht nicht verloren, egal, wie die Mitschrift aufhört. Schreibt nur in einen eigenen Ordner unter Temp
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void ProbeMitschrift(Action<string, bool> ok, Action<string> foto) {
        var ordner = Path.Combine(Path.GetTempPath(), "klavier-mitschrift-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(ordner); var altKlang = EigeneKlaenge.Ordner; EigeneKlaenge.Ordner = Path.Combine(ordner, "Klänge"); int nr = 0;
        Func<Func<bool>, int, bool> bis = (f, ms) => { var u = Stopwatch.StartNew(); while (!f() && u.ElapsedMilliseconds < ms) Warte(15); return f(); };
        Func<string[]> sets = () => Directory.Exists(SongOrdner) ? Directory.GetFiles(SongOrdner, "*.song").Where(f => Path.GetFileName(f).Contains("(live)")).ToArray() : new string[0]; Func<string, bool> heil = f => { try { var q = studio.ProbeLeser(); q.Lies(File.ReadAllText(f, Encoding.UTF8)); return q.Bausteine.Count > 0; } catch (Exception) { return false; } };
        Func<bool> passt = () => { UpdateLayout(); var b = Kinder<Button>(hinweis).LastOrDefault(); return b != null && b.TranslatePoint(new System.Windows.Point(b.ActualWidth, 0), hinweis).X <= hinweis.ActualWidth + .5; }; // der Knopf ist nicht abgeschnitten
        Action frisch = () => { studio.Halt(); if (studio.Live.Schreibt) studio.Live.SchreibFertig(); if (tab != "Studio") Wechsle("Studio"); HinweisLeer(); studioOrdner = Path.Combine(ordner, "Songs " + ++nr); studioDatei = null; StudioKasten.Beispiel(studio, instrumente); studio.Name = "Küchenparty"; studio.Vergiss(); studio.SetzeTempo(200); studio.TeileVorschlagen(); StudioNeu(); if (!LiveAn) Umschalten(true); };
        Func<int, bool> spiel = n => { if (!studio.Spielt) StudioSpiel(); if (!studio.Live.Schreibt) Mitschreiben(); return bis(() => studio.Live.Geschrieben >= n, 20000); };
        try { Wechsle("Studio"); bis(() => studio.Bereit, 20000);
            // Antippen, und es liegt da
            frisch(); bool lief = spiel(3); Mitschreiben(); ok("Fertig getippt: liegt sofort unter „Deine Songs“: " + string.Join(", ", sets().Select(Path.GetFileName).ToArray()), lief && sets().Length == 1 && heil(sets()[0]) && Path.GetFileName(sets()[0]).StartsWith("Küchenparty (live), ")); ok("Der Hinweis sagt, wo: " + HinweisText, passt() && HinweisText.Contains("Deine Songs")); foto("mitschrift-hinweis"); HinweisLeer(); Warte(200); ok("Hinweis weg, das Set ist noch da", sets().Length == 1);
            var erst = sets().Length > 0 ? sets()[0] : null; var erstText = erst == null ? null : File.ReadAllText(erst); spiel(2); Mitschreiben(); ok("Gleich noch eins: zweite Datei, die erste bleibt, wie sie war: " + sets().Length, erst != null && sets().Length == 2 && File.ReadAllText(erst) == erstText);
            Druecke(hinweis, "Aufmachen"); ok("„Aufmachen“ ist die Abkürzung: " + studio.Name, sets().Contains(studioDatei) && !LiveAn && !studio.Spielt && studio.Name.StartsWith("Küchenparty (live), ")); Umschalten(true); spiel(1); Mitschreiben(); ok("Ein Set vom Set heißt nicht zweimal live: " + sets().Length, sets().Length == 3 && sets().All(f => Path.GetFileName(f).Split(new[] { "(live)" }, StringSplitOptions.None).Length == 2));
            // Nichts gespielt
            frisch(); Mitschreiben(); Mitschreiben(); ok("Nichts gespielt: kein leerer Song, und das steht da: " + HinweisText, sets().Length == 0 && HinweisText.Contains("nichts zu hören")); Mitschreiben(); Abmelden(false); Abmelden(); StudioTakt(); ok("Bereit, aber noch nichts gespielt: wartet weiter, auch dann keine Datei", studio.Live.Schreibt && sets().Length == 0);
            // Die Platte nimmt nichts an
            frisch(); spiel(2); var gut = studioOrdner; var zu = Path.Combine(ordner, "zu"); File.WriteAllText(zu, "x"); studioOrdner = Path.Combine(zu, "Songs"); Mitschreiben(); Warte(60); ok("Sichern geht nicht: Das steht da, mit Knopf: " + HinweisText, HinweisText.Contains("nicht sichern") && passt()); foto("mitschrift-voll"); studioOrdner = gut; HinweisLeer(); ok("Der Text bleibt im Kopf. Sobald es geht, liegt er da", bis(() => sets().Length == 1, 26000) && heil(sets()[0]));
            // Voll
            frisch(); spiel(2); var l = (System.Collections.IList)studio.Live.GetType().GetField("schrift", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(studio.Live); while (l.Count < Studio.MaxTakte) l.Add(l[l.Count % 2]); bis(() => !studio.Live.Schreibt, 3000); ok("192 Takte: hört von selbst auf, sichert und sagt es, die Musik spielt weiter: " + HinweisText, !studio.Live.Schreibt && studio.Spielt && sets().Length == 1 && heil(sets()[0]) && passt() && HinweisText.Contains("192") && HinweisText.Contains("Deine Songs")); foto("mitschrift-192");
            // Anhalten, zurück zum Song, anderer Reiter, anderer Song
            frisch(); spiel(2); StudioSpiel(); bis(() => !studio.Live.Schreibt, 1500); ok("Angehalten: liegt da", !studio.Spielt && sets().Length == 1 && heil(sets()[0]) && HinweisText.Contains("Deine Songs"));
            frisch(); spiel(2); Umschalten(false); bis(() => !studio.Live.Schreibt, 9000); ok("Zurück zum Song: liegt da", sets().Length == 1 && heil(sets()[0]));
            frisch(); spiel(2); Wechsle("Looper"); Warte(200); ok("Anderer Reiter: liegt da, und das steht da: " + HinweisText, sets().Length == 1 && heil(sets()[0]) && hinweis.Opacity > 0 && HinweisText.Contains("Deine Songs"));
            frisch(); spiel(2); StudioLeeren(); ok("Neuer Song mittendrin: Das Set liegt da", sets().Length == 1 && heil(sets()[0]));
            // Seite versteckt, Programm zu
            frisch(); spiel(2); Abmelden(false); var f1 = sets(); ok("Seite versteckt: liegt da, und es schreibt weiter", f1.Length == 1 && heil(f1[0]) && studio.Live.Schreibt); int g = studio.Live.Geschrieben; bis(() => studio.Live.Geschrieben >= g + 2, 9000); Mitschreiben(); ok("Danach fertig: dieselbe Datei, nur länger", f1.Length == 1 && sets().Length == 1 && sets()[0] == f1[0] && Lang(f1[0]) > 2);
            frisch(); spiel(2); Abmelden(); ok("Seite neu geladen oder Windows fährt herunter: liegt da", sets().Length == 1 && heil(sets()[0]));
            frisch(); spiel(2); StudioAblegen(); ok("Programm geschlossen: liegt da", sets().Length == 1 && heil(sets()[0]));
        } finally { studio.Halt(); if (studio.Live.Schreibt) studio.Live.SchreibFertig(); if (tab != "Studio") Wechsle("Studio"); if (LiveAn) Umschalten(false); ProbeSongsEnde(ordner, altKlang); HinweisLeer(); } }
    int Lang(string f) { var q = studio.ProbeLeser(); q.Lies(File.ReadAllText(f, Encoding.UTF8)); return q.Gesamt; }
}
}
