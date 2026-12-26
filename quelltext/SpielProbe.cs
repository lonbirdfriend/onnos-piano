// Selbsttest, Gruppe „spiel“: Automat, Rundgang, Oktave
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    void ProbeSpiel(Action<string, bool> ok, Action<string> foto) {
        Stand.Setze("hab:spielautomat:0", 1);
        ProbeSpielEingaben(ok); ProbeSpielRunden(ok, foto); ProbeSpielRetten(ok); ProbeSpielLohn(ok); ProbeSpielKnoepfe(ok); ProbeSpielPause(ok, foto); ProbeSpielOhneKeyboard(ok, foto); ProbeSpielEnde(ok); ProbeSpielOktave(ok); ProbeWach(ok); ProbeLooperTakt(ok);
        SpielZu(); ProbeWorte(ok);
    }
    // Alles zu, Startseite vorn, Keyboard in Grundstellung
    void SpielZu() { while (stube != null || automat != null || decke.Visibility == Visibility.Visible) DeckeZu(); Wechsle("Instrumente"); MidiLoslassen(); spuerer.Setze(0); SetzeOktave(0); }
    void SpielAuf(string wer) { SpielZu(); ZeigeAutomat(); DeckeSofort(); SpielWahl(spiele.First(x => x.Id == wer)); }

    // ---------- Töne, Hebel und Computertasten nehmen im Selbsttest denselben Weg wie bei ihr ----------
    void Kommt() { Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Background); }
    void TonVor(int m, int v) { Midi(0x90, m, v); Midi(0x80, m, 0); Kommt(); }
    void HebelVor(double seite, double vorn) { int w = 8192 + (int)(seite * 8191); Midi(0xE0, w & 127, w >> 7); Midi(0xB0, 1, (int)(vorn * 127)); Kommt(); }
    void Buchstabe(Key k) { Tipp(k); int m; if (pcTasten.TryGetValue(k, out m)) { pcTasten.Remove(k); Aus(m); } }

    void ProbeSpielEingaben(Action<string, bool> ok) {
        SpielAuf("fang"); var s = automat.Spiel; HebelVor(1, 0); AutomatTakt(.03); ok("Der Hebel startet ein Spiel und lenkt nach rechts", automat.Zustand == "spiel" && s.HebelX > .99 && s.V.Seite == 1); HebelVor(-1, 0); AutomatTakt(.03); ok("nach links", s.HebelX == -8191 / 8192.0 && s.V.Seite == -1); HebelVor(0, 1); AutomatTakt(.03); ok("nach vorn", s.HebelX == 0 && s.HebelY == 1); HebelVor(0, 0); AutomatTakt(.03); ok("und wieder in die Mitte", s.HebelX == 0 && s.HebelY == 0); HebelVor(1, 1); MidiLoslassen(); AutomatTakt(.03); ok("Kabel ab bei ausgelenktem Hebel: Er gilt als losgelassen", s.HebelX == 0 && s.HebelY == 0);
        SpielAuf("fang"); s = automat.Spiel; Tipp(Key.Space); ok("Die Leertaste startet ein Spiel", automat.Zustand == "spiel"); Buchstabe(Key.P); AutomatTakt(.03); bool rechts = s.V.Akt == "lauf" && s.V.Seite == 1; Buchstabe(Key.A); AutomatTakt(.03); ok("Computertasten: P ist rechts, A ist links", rechts && s.V.Seite == -1);
        SpielAuf("deich"); s = automat.Spiel; Tipp(Key.Enter); AutomatTakt(.03); Buchstabe(Key.D); AutomatTakt(.03); ok("Computertasten: Eine Taste springt", s.V.Akt == "flug");
        SpielAuf("krabben"); s = automat.Spiel; Tipp(Key.Space); for (int i = 0; i < 300 && s.Rat() == null; i++) AutomatTakt(.033); var r = s.Rat(); if (r != null) Buchstabe(PC[r[0] % 12]); ok("Computertasten: A, S, D, F und G sind C, D, E, F und G", s.Punkte == 1 && s.Leben == 3);
    }

    // ---------- Jedes Spiel einmal ganz, bis zum Ergebnis ----------
    void ProbeSpielRunden(Action<string, bool> ok, Action<string> foto) {
        SpielAuf("fang"); ok("Automat geht an, sechs Spiele", spiele.Length == 6); var bilder = new Dictionary<string, double[]> { { "huhn", new[] { 5.9, 19.6, 31.5, 40, 48.6, 72, 84.9, 110 } }, { "rennen", new[] { 10.0, 25 } } }; var soll = new Dictionary<string, int> { { "fang", 30 }, { "huhn", 1000 }, { "deich", 60 }, { "rennen", 150 }, { "flug", 50 }, { "krabben", 28 } };
        foreach (var s in spiele) {
            SpielWahl(s); foto("spiel-" + s.Id + "-titel"); TonVor(60, 90); ok(s.Name + " startet mit einem Ton", automat.Zustand == "spiel"); double[] wann; if (!bilder.TryGetValue(s.Id, out wann)) wann = new[] { 9.9 }; int bild = 0, geladen = 0, leer = 0;
            for (int n = 1; automat.Zustand == "spiel" && n < 9000; n++) {
                AutomatTakt(.033); var hu = s as SpielHuhn; var re = s as SpielRennen; bool endlos = s.Anzeige == null, krabben = s is SpielKrabben;
                if (hu != null && hu.Schuss == 0) { leer++; HebelVor(-1, 0); AutomatTakt(.01); if (hu.Schuss == SpielHuhn.Voll) geladen++; HebelVor(0, 0); }
                else if (re != null) { if (n % 3 == 0) Lenke(re); if (n == 295) TonVor(60, 90); }
                else if (n % (hu != null ? 9 : s is SpielDeich ? 1 : 3) == 0 && (!endlos || krabben || s.Zeit < 40)) { var r = s.Rat(); if (r != null) TonVor(krabben && s.Punkte >= 28 ? 61 : r[0], r[1]); } // was kein Ende hat, wird nach einer Weile verloren
                if (bild < wann.Length && s.Zeit >= wann[bild]) foto("spiel-" + s.Id + (s is SpielHuhn ? "-" + (int)wann[bild++] : bild++ == 0 ? "" : "-2")); }
            ok(s.Name + ": " + s.Punkte + " Punkte in " + (int)s.Zeit + " s, der Rekord steht" + (leer > 0 ? ", " + geladen + "-mal nachgeladen" : ""), automat.Zustand == "ende" && s.Punkte >= soll[s.Id] && Stand.Hole("rekord:" + s.Id) == s.Punkte && geladen == leer); if (s.Id == "fang") foto("spiel-ende"); HebelVor(0, 0); }
        // Deichhuhn ohne Keyboard: Buchstaben statt Tasten, die Pfeile geben die Höhe vor, die Leertaste lädt nach
        SpielAuf("huhn"); var h = (SpielHuhn)automat.Spiel; Tipp(Key.Space); for (int n = 1; automat.Zustand == "spiel" && n < 9000; n++) { AutomatTakt(.033); if (h.Schuss == 0) { Tipp(Key.Space); continue; } var r = n % 9 == 0 ? h.Rat() : null; pfeilProbe.Clear(); if (r != null && r[1] <= 55) pfeilProbe.Add(Key.Down); else if (r != null && r[1] > 90) pfeilProbe.Add(Key.Up); if (r != null) Buchstabe(PC[Math.Max(0, Math.Min(15, (int)Math.Round((r[0] - Ton.Von - 2) / 3.0)))]); }
        ok("Deichhuhn mit der Computertastatur: " + h.Punkte + " Punkte", automat.Zustand == "ende" && h.Punkte >= 300); pfeilProbe.Clear(); SpielZu();
    }
    // Um alles herum, Kluntjes mitnehmen, eine Weile Extragas. Nach 40 s stur geradeaus, sonst ist es nie vorbei
    void Lenke(SpielRennen r) { var na = r.Teile.Where(q => !q.Weg && q.Z > 1.2 && q.Z < 9).OrderBy(q => q.Z).FirstOrDefault(); double wo = na == null || r.Zeit > 40 ? 0 : na.Art == 3 ? na.X : na.X > 0 ? na.X - .75 : na.X + .75; HebelVor(Math.Max(-1, Math.Min(1, (wo - r.Lage_) * 3)), r.Zeit > 8 && r.Zeit < 14 ? 1 : 0); }

    // Startet ein Spiel und tut so, als wären schon Punkte da
    void SpielLauf(string wer, int punkte) { SpielAuf(wer); Stand.Setze("rekord:" + wer, 12); foreach (var x in Stand.Alle("mz:spiel").Select(x => x.Key).ToArray()) Stand.Setze(x, 0); automat.Knopf(); automat.Spiel.Punkte = punkte; UpdateLayout(); }
    void ProbeSpielRetten(Action<string, bool> ok) {
        Stand.Setze("hab:spiel-flug:0", 1); Func<string, Button> liste = n => Alle<Button>(spielListe).First(b => Alle<TextBlock>(b).Any(t => Spr.Ist(t.Text, n))); Func<int> rekord = () => Stand.Hole("rekord:flug");
        SpielLauf("flug", 30); int geld = Laden.Geld; Tipp(Key.Escape); ok("Esc mitten in der Runde: Der Rekord steht, Kluntjes gibt es auch", automat == null && rekord() == 30 && Laden.Geld == geld + 9); ZeigeAutomat(); DeckeSofort(); ok("In der Liste steht er auch", Alle<TextBlock>(liste("Höhenflug")).Any(t => Spr.Ist(t.Text, "Rekord 30")));
        SpielLauf("flug", 40); Druck(liste("Höhenflug")); ok("Ein Klick auf das laufende Spiel ändert nichts", automat.Zustand == "spiel" && automat.Spiel.Id == "flug" && automat.Spiel.Punkte == 40); Druck(liste("Brötchenregen")); ok("Ein Klick auf ein anderes: Die Runde davor zählt", automat.Spiel.Id == "fang" && automat.Zustand == "titel" && rekord() == 40);
        SpielLauf("flug", 8); SpielZu(); ok("Eine schwächere Runde lässt den Rekord stehen", rekord() == 12); SpielLauf("flug", 0); geld = Laden.Geld; SpielZu(); ok("Ohne Punkte gibt es nichts", rekord() == 12 && Laden.Geld == geld);
        SpielLauf("flug", 50); OnClosing(new System.ComponentModel.CancelEventArgs()); ok("Auch wer das ganze Programm schließt, behält ihn", rekord() == 50); foreach (var x in Stand.Alle("einst:").Select(x => x.Key).ToArray()) Stand.Setze(x, 0); automat.Spiel.Punkte = 0; SpielZu();
    }

    void ProbeSpielLohn(Action<string, bool> ok) {
        SpielLauf("fang", 0); SpielZu(); int geld = Laden.Geld; SpielAuf("fang"); foreach (var s in spiele) for (int i = 0; i < 5; i++) { SpielWahl(s); automat.Knopf(); s.Punkte = 100; s.Aus = true; AutomatTakt(.001); if (automat.Zustand != "ende") geld = -9999; }
        ok("Sechs Spiele je fünfmal mit 100 Punkten bringen zusammen " + (Laden.Geld - geld) + " Kluntjes", Laden.Geld - geld == 28); SpielZu();
    }

    // START, Weiter und STOP am Keyboard
    void ProbeSpielKnoepfe(Action<string, bool> ok) {
        Action<int> knopf = s => { Midi(s, 0, 0); Kommt(); }; Func<bool> still = () => !loop.NimmtAuf && !loop.Spielt && loop.Beat == null; int an = 0xFA, weiter = 0xFB, aus = 0xFC;
        SpielZu(); loop.Leeren(); SetzeBeat(null); LoopKnopf(); Spiel(60, 300); LoopKnopf(); loop.Halt(); bool etwas = !loop.Leer; // im Looper liegt etwas, das losgehen könnte
        SpielAuf("deich"); knopf(an); ok("START im Automaten startet das Spiel, der Looper bleibt still", etwas && automat.Zustand == "spiel" && still()); AutomatTakt(.03); knopf(weiter); AutomatTakt(.03); ok("Weiter springt", automat.Spiel.V.Akt == "flug" && still()); knopf(aus); ok("STOP lässt das Spiel laufen und startet nichts", automat.Zustand == "spiel" && still());
        automat.Spiel.Punkte = 0; SpielZu(); ZeigeTeestube(); foreach (int s in new[] { an, weiter, aus }) { knopf(s); ok("In der Teestube startet " + (s == an ? "START" : s == aus ? "STOP" : "Weiter") + " nichts", stube != null && still()); } SpielZu(); ZeigeKeyboard(); knopf(an); ok("Auf „Dein Keyboard“ leuchtet nur der Punkt", still() && lampen["start"].Background.HasAnimatedProperties);
        SpielZu(); knopf(weiter); bool laut1 = loop.Spielt; ZeigeTeestube(); knopf(aus); ok("Läuft der Loop noch, hält STOP ihn auch aus der Teestube an", laut1 && still());
        SpielZu(); knopf(an); ok("Auf der Startseite macht START wie immer aufnahmebereit", loop.NimmtAuf); loop.Leeren(); LoopBild();
        titel = new Titelbild(); bool auf = false; titel.Fertig = () => auf = true; ((Grid)Content).Children.Add(titel); titel.Weiter(1); knopf(an); for (int i = 0; i < 90; i++) titel.Weiter(.02); ((Grid)Content).Children.Remove(titel); titel = null; ok("START führt auch am Titelbild vorbei", auf && still());
    }

    // Eine Meldung, ein Blick in ein anderes Fenster: Die Runde wartet
    void ProbeSpielPause(Action<string, bool> ok, Action<string> foto) {
        Action weg = () => OnDeactivated(EventArgs.Empty); SpielAuf("huhn"); var h = (SpielHuhn)automat.Spiel; weg(); ok("Vor dem Start gibt es nichts anzuhalten", !automat.Steht); automat.Knopf(); for (int i = 0; i < 150; i++) AutomatTakt(.033);
        double t = h.Zeit; weg(); for (int i = 0; i < 600; i++) AutomatTakt(.033); wachZeit = Jetzt - 400; ok("Anderes Fenster vorn: Die Runde steht nach 20 s noch genauso da", h.Zeit == t && automat.Zustand == "spiel"); ok("und hält den Bildschirm nicht wach", !WachBleiben); wachZeit = Jetzt; foto("spiel-pause");
        var vorn = automat.Vorn; automat.Vorn = () => false; TonVor(60, 90); ok("Ein Ton am Keyboard, solange das andere Fenster vorn ist, ändert daran nichts", automat.Steht && h.Schuss == SpielHuhn.Voll); automat.Vorn = vorn;
        TonVor(60, 90); AutomatTakt(.033); ok("Zurück im Fenster: Der erste Ton geht weiter und ist kein Schuss", !automat.Steht && h.Zeit > t && h.Schuss == SpielHuhn.Voll); TonVor(60, 90); ok("der zweite schon", h.Schuss == SpielHuhn.Voll - 1);
        foreach (var wie in new Dictionary<string, Action> { { "der Leertaste", () => Tipp(Key.Space) }, { "einem Pfeil", () => Tipp(Key.Left) }, { "einem Buchstaben", () => Buchstabe(Key.G) }, { "dem Hebel", () => { HebelVor(1, 0); HebelVor(0, 0); } }, { "START", () => { Midi(0xFA, 0, 0); Kommt(); } }, { "einem Klick", () => automat.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = MouseLeftButtonDownEvent }) } }) { weg(); bool stand = automat.Steht; wie.Value(); ok("Weiter geht es auch mit " + wie.Key, stand && !automat.Steht && h.Schuss >= SpielHuhn.Voll - 1); }
        weg(); automat.Knopf(); h.Punkte = 0; SpielZu();
    }

    void ProbeSpielOhneKeyboard(Action<string, bool> ok, Action<string> foto) {
        Action<Key> pfeil = k => { pfeilProbe.Clear(); if (k != Key.None) pfeilProbe.Add(k); }; SpielAuf("huhn"); string mit = Spr.De(spielHilfe.Text); SpielAuf("rennen"); string mit2 = Spr.De(spielHilfe.Text); ok("Mit Keyboard steht nichts von Pfeiltasten da", !(mit + mit2).Contains("Pfeil"));
        midi.Abgeben(); try {
            SpielAuf("rennen"); ok("Rallye ohne Keyboard: " + Spr.De(spielHilfe.Text).Substring(mit2.Length), Spr.De(spielHilfe.Text) == mit2 + " Ohne Keyboard: Pfeiltasten."); automat.Knopf(); pfeil(Key.Right); AutomatTakt(.03); ok("und sie lenken auch", automat.Spiel.HebelX == 1); pfeil(Key.None); automat.Spiel.Punkte = 0;
            SpielAuf("huhn"); var h = (SpielHuhn)automat.Spiel; ok("Deichhuhn ohne Keyboard: " + Spr.De(spielHilfe.Text).Substring(mit.Length), Spr.De(spielHilfe.Text).StartsWith(mit) && Spr.De(spielHilfe.Text).Contains("Pfeiltaste lädt nach")); automat.Knopf(); AutomatTakt(.03);
            string vorher = h.Anzeige; pfeil(Key.Down); Buchstabe(Key.O); for (int i = 0; i < 18; i++) AutomatTakt(.03); ok("Mit Pfeil runter geht der Schuss auf halbe Höhe: " + vorher + ", dann " + h.Anzeige, vorher == "120 s" && h.Anzeige == "125 s"); pfeil(Key.None);
            foto("spiel-huhn-ohne"); while (h.Schuss > 0) Buchstabe(Key.A); AutomatTakt(.03); foto("spiel-huhn-leer"); pfeil(Key.Left); AutomatTakt(.03); ok("Eine Pfeiltaste lädt nach", h.Schuss == SpielHuhn.Voll); pfeil(Key.None); h.Punkte = 0;
        } finally { midi.Zurueckholen(); MidiPruefen(); } ok("Keyboard wieder da: Der Zusatz verschwindet", Spr.De(spielHilfe.Text) == mit); SpielZu();
    }

    void ProbeSpielEnde(Action<string, bool> ok) {
        Action<string> bisEnde = wer => { SpielAuf(wer); automat.Knopf(); AutomatTakt(.01); }; Action aus = () => { automat.Spiel.Aus = true; AutomatTakt(.01); }; Action<double> warten = s => { for (double z = 0; z < s - .01; z += .05) AutomatTakt(.05); }; Action klick = () => automat.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = MouseLeftButtonDownEvent });
        bisEnde("fang"); aus(); int n = 0; for (int i = 0; i < 5; i++) { warten(.4); TonVor(60 + i, 90); if (automat.Zustand == "ende") n++; } ok("Fünf Töne nach dem Ende: Das Ergebnis steht noch (" + n + " von 5)", n == 5); warten(1); TonVor(60, 90); ok("Nach einer Sekunde Ruhe beginnt der nächste Ton neu", automat.Zustand == "spiel");
        bisEnde("huhn"); aus(); n = 0; for (int i = 0; i < 5; i++) { warten(.4); klick(); if (automat.Zustand == "ende") n++; } ok("Mit der Maus genauso", n == 5); warten(1); klick(); ok("und dann los", automat.Zustand == "spiel"); automat.Spiel.Punkte = 0;
        bisEnde("rennen"); HebelVor(1, 0); aus(); warten(3); HebelVor(.9, 0); HebelVor(1, 0); ok("Der Hebel liegt noch vom Lenken zur Seite: Das zählt nicht", automat.Zustand == "ende"); HebelVor(0, 0); HebelVor(-1, 0); ok("Einmal in die Mitte und wieder raus: Los geht es", automat.Zustand == "spiel"); HebelVor(0, 0); automat.Spiel.Punkte = 0; SpielZu();
    }

    // Weite Sprünge mit Pausen sind in den Spielen das normale Zielen und kein Druck auf OCTAVE
    void ProbeSpielOktave(Action<string, bool> ok) {
        SpielAuf("huhn"); var z = new Random(3); int falsch = 0; for (int i = 0; i < 300; i++) { allesLos = Jetzt - (1 + z.NextDouble()); int m = z.Next(36, 85); Midi(0x90, m, 90); Warte(6); if (Ton.Von != 36) falsch++; Midi(0x80, m, 0); Warte(2); }
        ok("300 weite Sprünge im Spiel: Das Spielfeld bleibt stehen (verschoben bei " + falsch + ")", falsch == 0 && Ton.Von == 36);
        allesLos = Jetzt - 1.5; Spiel(96, 20); Warte(20); ok("Ein Ton außerhalb, also wirklich OCTAVE gedrückt: Es wandert mit", Ton.Von > 36); for (int i = 0; i < 3; i++) { Spiel(48 + i * 5, 10); Warte(5); } ok("Die nächsten Töne rücken es zurecht", Ton.Von == 48); SpielZu();
        foreach (double pause in new[] { 1.0, 1.4, 2.0 }) { foreach (int m in new[] { 40, 45, 52, 57 }) { allesLos = Jetzt - pause; Spiel(m, 10); Warte(5); } ok("Auf der Startseite bleibt die Anzeige bei ruhigem Spiel mit " + pause + " s Pause stehen", Ton.Von == 36); }
        SpielZu();
    }

    // Das Fenster ist im Selbsttest nie zu sehen, genau dann wird ein gewöhnliches Sleep unter Windows ungenau. Bis zu fünf Versuche, weil nebenher anderes rechnen kann
#if NETZ
    const double Eng = 20; // im Browser zählt der vorausgeplante Zeitpunkt im Klangmotor, hier gemessen wird nur, wann er gerufen wird
#else
    const double Eng = 5;
#endif
    void ProbeLooperTakt(Action<string, bool> ok) {
        if (!MitTon(ok, "Looper auf wenige Millisekunden genau")) return; SpielZu(); loop.Leeren(); SetzeBeat(null); loop.SetzeTempo(180); const double Achtel = 60000 / 180.0 / 2;
        Func<Action, double> daneben = an => { var l = new List<double>(); klang.Horcher = (k, t) => { if (k == 9 && t == 42) lock (l) l.Add(uhrwerk.Elapsed.TotalMilliseconds); }; an(); Warte(2500); loop.Halt(); klang.Horcher = null; if (l.Count < 12) return 999; double x = 0; for (int i = 1; i < l.Count; i++) x = Math.Max(x, Math.Abs(l[i] - l[0] - i * Achtel)); return x; };
        Func<Action, double> bestes = an => { double b = 999; for (int i = 0; i < 5 && b >= 5; i++) { Warte(300); b = Math.Min(b, daneben(an)); } return b; };
        double beat = bestes(() => SetzeBeat("Pop")); ok("Looper: Der Beat sitzt, höchstens " + beat.ToString("0.0") + " ms daneben", beat < Eng);
        SetzeBeat("Pop"); LoopKnopf(); Spiel(60, 200); Warte(900); LoopKnopf(); double kreis = bestes(() => loop.Spiele()); ok("Looper: Beim Weiterspielen sitzt schon der erste Schlag, höchstens " + kreis.ToString("0.0") + " ms daneben", !loop.Leer && kreis < Eng);
        // Läuft der Loop schon, setzt ein Beat mitten im Takt an der passenden Stelle ein und nicht mit seiner Eins
        SetzeBeat(null); double T0 = loop.Noten(loop.Spuren[0])[0].T, schief = 999; string wann = ""; foreach (int nach in new[] { 430, 950, 1610 }) { double fehl = 999; for (int v = 0; v < 4 && fehl >= 12; v++) { var eins = new List<double>(); var ton = new List<double>(); klang.Horcher = (kk, t) => { lock (eins) if (kk == 9 && t == 76) eins.Add(uhrwerk.Elapsed.TotalMilliseconds); else if (kk != 9 && t == 60) ton.Add(uhrwerk.Elapsed.TotalMilliseconds); }; loop.Spiele(); Warte(nach); SetzeBeat("Klick"); Warte(2900); SetzeBeat(null); loop.Halt(); klang.Horcher = null; Warte(150); fehl = eins.Count < 2 || ton.Count == 0 ? 999 : eins.Max(e => { double x = ((e - ton[0]) / (2 * Achtel) + T0) % 4; if (x < 0) x += 4; return Math.Min(x, 4 - x) * 2 * Achtel; }); } schief = schief == 999 ? fehl : Math.Max(schief, fehl); wann += (wann == "" ? "" : ", ") + fehl.ToString("0.0"); }
        ok("Looper: Ein Beat, der zum laufenden Loop dazukommt, sitzt auf dessen Eins (" + wann + " ms daneben)", schief < 12);
        Warte(300); int r0 = loop.Runden; Warte(1000); r0 = loop.Runden - r0; ok("Looper: Ohne Beat und Loop schläft er, " + r0 + " Runden in einer Sekunde", r0 < 20 * Lahm); loop.Leeren(); loop.SetzeTempo(100); LoopBild();
    }

    void ProbeWach(Action<string, bool> ok) {
        SpielZu(); double j = Jetzt; Action<double> still = s => wachZeit = Jetzt - s; Func<int, bool> schoner = was => { bool weg = false; Fensterpost(IntPtr.Zero, 0x112, (IntPtr)was, IntPtr.Zero, ref weg); return weg; };
        still(400); ok("Fünf Minuten nichts getan: Windows darf den Bildschirm ausschalten", !WachBleiben && !schoner(0xF140)); Spiel(60, 10); ok("Ein Ton am Keyboard hält den Bildschirm wach", WachBleiben && Wachhalten()); ok("und den Bildschirmschoner ab, andere Fensterbefehle nicht", schoner(0xF140) && !schoner(0xF020));
        SpielAuf("fang"); automat.Knopf(); still(400); ok("Ein laufendes Spiel hält wach", automat.Zustand == "spiel" && WachBleiben); still(1900); ok("aber nicht die ganze Nacht", !WachBleiben); SpielZu();
        Oeffne(Directory.GetFiles("Lieder/1 Zum Anfangen", "*.mid")[0]); var alt = modus; modus = "hoeren"; laeuft = true; still(400); ok("Zuhören hält wach", WachBleiben); modus = "ueben"; ok("Wartet das Lied seit fünf Minuten auf sie, dann nicht", !WachBleiben); laeuft = false; modus = alt; Stopp(); SpielZu();
        RuheStart(true); still(2000); ok("Onnos Spaziergang hält wach", WachBleiben); ruheAuf = Jetzt - 1801; ok("nach einer halben Stunde nicht mehr", !WachBleiben); RuheEnde(); SpielZu();
    }
}
}
