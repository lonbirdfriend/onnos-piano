// Was gerade entsteht, geht auch bei einem Absturz oder Stromausfall nicht verloren: Loops und Studio-Songs liegen kurz nach der letzten Änderung auf der Platte, Aufnahmen gleich nach dem Einsprechen.
// Geschrieben wird immer in einem Nebenfaden, über eine Zwischendatei und Austausch. Figur, Zimmer, Punkte und Einstellungen stehen im Spielstand, der sichert sich selbst zweimal in der Sekunde
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace Klavier {
// Die eine Datei zu dem Loop, der gerade läuft. Ein älterer Text überschreibt nie einen neueren, und was weg soll, schreibt kein Nachzügler zurück
class LoopSicherung {
    readonly object zu = new object(); int neuester; bool weg; public readonly string Ort; public LoopSicherung(string ort) { Ort = ort; }
    // true = die Datei gab es noch nicht
    public bool Schreib(string t, int nr) { lock (zu) { if (weg || nr < neuester) return false; bool neu = !File.Exists(Ort); Directory.CreateDirectory(Path.GetDirectoryName(Ort)); Ablage.Schreib(Ort, t); neuester = nr; return neu; } }
    public void Weg(bool nurReste = false) { lock (zu) { weg = true; Loesche(Ort, nurReste); } }
    public static void Loesche(string f, bool nurReste = false) { foreach (var x in new[] { f, f + ".bak", f + ".neu" }) if (x != f || !nurReste) try { File.Delete(x); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}
partial class Fenster {
    // ---------- Loops ----------
    static string loopTest; bool sichernProbe; static bool LoopSicher { get { return !Program.Test || loopTest != null; } } // der Selbsttest sichert nur, wenn er einen eigenen Ordner nennt
    LoopSicherung loopDatei; int loopGesehen; volatile int loopFehlt; volatile bool loopSchreibt; double loopRuhe, loopSeit, loopWieder, loopGesagt = -999;
    // Läuft alle halbe Sekunde mit. Gesichert wird anderthalb Sekunden nach der letzten Änderung, bei Dauerbetrieb am Regler spätestens nach fünfzehn
    void LoopWache() {
        if (!LoopSicher || loop.Leer || !loop.Geaendert) { loopGesehen = loop.Aenderung; loopRuhe = loopSeit = Jetzt; return; } if (loop.Aenderung != loopGesehen) { loopGesehen = loop.Aenderung; loopRuhe = Jetzt; }
        if (loopFehlt >= 3 && Jetzt - loopGesagt > 300) { loopGesagt = Jetzt; Hinweis("ph-floppy-disk-bold", "Dein Loop lässt sich gerade nicht sichern. Ist die Festplatte voll? Speicher ihn lieber selbst.", cRot, "Speichern", LoopSpeichern); }
        if (loopSchreibt || Jetzt < loopWieder || Jetzt - loopRuhe < 1.5 && Jetzt - loopSeit < 15) return; int nr; var t = loop.Text(out nr); if (t == null) return; var d = LoopDatei(); loopSchreibt = true; loopWieder = Jetzt + 5;
        Task.Factory.StartNew(() => { try { if (d.Schreib(t, nr)) LoopAlteWeg(d.Ort); loop.Gesichert(nr); loopFehlt = 0; } catch (Exception) { loopFehlt++; } finally { loopSchreibt = false; } }); }
    LoopSicherung LoopDatei() { return loopDatei ?? (loopDatei = new LoopSicherung(Ablage.Frei(LoopOrdner, Sicherungsname, ".loop"))); }
    // Vor dem Öffnen eines anderen Loops und beim Beenden, sofort und nicht nebenher. false = es ging nicht
    bool LoopSichern(string behalte = null, bool anhalten = true) {
        if (loop.NimmtAuf && anhalten) loop.Fertig(); if (!LoopSicher || loop.Leer || !loop.Geaendert) return true; int nr; var t = loop.Text(out nr); if (t == null) return true;
        try { if (LoopDatei().Schreib(t, nr)) LoopAlteWeg(behalte); loop.Gesichert(nr); loopFehlt = 0; return true; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
    // Von den selbst gesicherten bleiben die letzten fünf
    static void LoopAlteWeg(string behalte) { try { foreach (var f in Directory.GetFiles(LoopOrdner, "*.loop").Where(x => automatisch.IsMatch(Path.GetFileNameWithoutExtension(x))).OrderByDescending(File.GetLastWriteTime).Skip(5)) if (f != behalte) LoopSicherung.Loesche(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    // Der Loop hat jetzt einen eigenen Namen. nurReste: Ein anderer ist dran, seine Sicherung bleibt liegen
    void LoopDateiWeg(bool nurReste = false) { var d = loopDatei; loopDatei = null; if (d != null) Task.Factory.StartNew(() => d.Weg(nurReste)); }
    // Ging der Strom genau beim Austauschen aus, liegt nur noch die Fassung davor da
    static void LoopWaisen() { try { if (Directory.Exists(LoopOrdner)) foreach (var x in Directory.GetFiles(LoopOrdner, "*.loop.bak")) { var f = x.Substring(0, x.Length - 4); if (!File.Exists(f)) File.Move(x, f); } } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    // Beim Schließen, solange noch jemand antworten kann. Fährt Windows herunter, wird nicht gefragt
    void LoopZuletzt() { if (Program.Test || Program.Abmeldung || Erststart.An || rechnet && !trotzdemZu) return; MitschriftZuletzt(); while (!LoopSichern() && MessageBox.Show(this, Spr.T("Dein Loop ließ sich nicht sichern. Ist die Festplatte voll? Sonst ist er beim nächsten Mal weg.\n\nNoch einmal versuchen?"), Person.Programm, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) { } }
    // Windows wird heruntergefahren: Vielleicht bleibt keine Zeit mehr für das ordentliche Schließen
    internal void Abmelden(bool ganz = true) { try { LoopSichern(null, ganz); if (studio != null) { StudioSichern(true); MitschriftSichern(); } } catch (Exception) { } }
    void LoopZu() { bool gut = LoopSichern(); if (loopDatei != null && (gut || loop.Leer)) loopDatei.Weg(!loop.Leer); }

    // ---------- Studio-Songs: zwei Sekunden nach der letzten Änderung, nicht mitten im Ziehen. Alle zwanzig Sekunden sichert StudioTakt außerdem ----------
    int songGesehen; double songRuhe, songSeit = -1, songWieder;
    void SongWache() {
        if (studio == null || letzter == null || Program.Test && !sichernProbe) return; int n = studio.Aenderung + eigeneMuster.Count; if (n != songGesehen) { songGesehen = n; songRuhe = Jetzt; if (songSeit < 0) songSeit = Jetzt; } if (songSeit < 0) return;
        if (Jetzt < songWieder || Mouse.LeftButton == MouseButtonState.Pressed || Jetzt - songRuhe < 2 && Jetzt - songSeit < 15) return; songWieder = Jetzt + 4; StudioSichern(false); if (!studio.Geaendert) songSeit = -1; }

    // ---------- Aufnahmen: Bis sie behalten oder weggelegt sind, liegt eine Abschrift neben den eigenen Klängen ----------
    static string AufnahmeOrt { get { return Path.Combine(EigeneKlaenge.Ordner, "Aufnahme.rettung"); } } readonly object aufnahmeZu = new object(); volatile int aufnahmeNr;
    void AufnahmeMerken(Wav x) { if (Program.Test && !sichernProbe || x == null) return; int nr = ++aufnahmeNr; var f = AufnahmeOrt; Task.Factory.StartNew(() => { if (x.Fertig() == null) return; lock (aufnahmeZu) try { if (nr != aufnahmeNr) return; Directory.CreateDirectory(Path.GetDirectoryName(f)); x.Schreibe(f + ".neu"); if (File.Exists(f)) File.Replace(f + ".neu", f, null, true); else File.Move(f + ".neu", f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }); }
    void AufnahmeWeg() { if (Program.Test && !sichernProbe) return; aufnahmeNr++; var f = AufnahmeOrt; Task.Factory.StartNew(() => { lock (aufnahmeZu) LoopSicherung.Loesche(f); }); }
    // Liegt beim Start noch eine da, wurde das Programm mittendrin beendet. Sie wird ein ganz gewöhnlicher eigener Klang
    void AufnahmeHolen() {
        if (Program.Test && !sichernProbe) return; var f = AufnahmeOrt; if (!File.Exists(f)) return;
        try { Wav w; try { w = Wav.Lies(f); } catch (IOException) { return; } catch (UnauthorizedAccessException) { return; } catch (Exception) { File.Delete(f); return; } var n = EigeneKlaenge.Ablegen(w, Spr.T("Aufnahme")); File.Delete(f); eigenListe = null; Hinweis("st-mikro", Spr.F("Deine letzte Aufnahme war noch nicht behalten. Sie liegt jetzt als „{0}“ bei deinen Klängen.", EigeneKlaenge.Rufname(n)), cRosa); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}
}
