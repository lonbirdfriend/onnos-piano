// Selbsttest für Onnos Sprechblase: Klicken, Warten, Weggehen, und passt jeder Text hinein?
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Klavier {
partial class Fenster {
    bool Druck(Key k) { var e = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this), 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }; TasteUnten(this, e); return e.Handled; }
    void ProbeRede(Action<string, bool> ok, Action<string> foto, Action<double> lauf) {
        const string kurz = "Moin! Ich steh hier nur so rum.", nochwas = "Und das ist der zweite Satz."; Action<string, Action> sag = (t, f) => { onno.Still(); onno.V.Versteckt = false; onno.V.Spiele("steh"); onno.Sag(t, "", null, f); }; int zu = 0;
        sag(kurz, () => zu++); lauf(.3); ok("Text läuft noch", onno.Spricht && !onno.Ganz); onno.Klick(); ok("Erster Klick zeigt alles", onno.Ganz && zu == 0); onno.Klick(); onno.Klick(); ok("Doppelklick überspringt nichts", onno.Spricht && zu == 0); lauf(.4); onno.Klick(); ok("Zweiter Klick geht weiter", !onno.Spricht && zu == 1);
        sag(kurz, () => zu++); lauf(3.5); bool da0 = onno.Ganz; lauf(60); ok("Ungelesenes steht nach 60 Sekunden noch da", da0 && onno.Spricht && onno.Text == kurz && zu == 1);
        // Neues überschreibt nichts
        onno.Still(); sag(kurz, null); lauf(.2); Spruch_("serie3", null, null, null, true); ok("Ein neuer Spruch wartet, bis der alte gelesen ist", onno.Text == kurz); lauf(9); ok("auch wenn der alte fertig dasteht", onno.Text == kurz); onno.Klick(); ok("und kommt dann dran", onno.Spricht && onno.Text != kurz); onno.Still();
        sag(kurz, () => onno.Sag(nochwas)); lauf(5); Spruch_("start", null, null, null, false); ok("Ein Knopf blättert erst zur Fortsetzung", onno.Text == nochwas); lauf(4); onno.Klick(); ok("dann kommt das Neue", onno.Spricht && onno.Text != nochwas); onno.Still(); lauf(.4);
        onno.Nebenbei = true; onno.Sag(kurz); int sek = 0; while (onno.Spricht && sek < 60) { lauf(1); sek++; } ok("Eine Bemerkung am Rande geht nach " + sek + " s", sek >= 7 && sek < 14);
        // Tasten
        Wechsle("Instrumente"); sag(kurz, () => zu++); lauf(.3); ok("Leertaste zeigt alles", Druck(Key.Space) && onno.Ganz && !loop.Wartet); lauf(.4); bool e1 = Druck(Key.Enter); ok("Enter geht weiter", e1 && !onno.Spricht && zu == 2);
        sag(kurz, null); lauf(.3); Druck(Key.A); ok("Klaviertasten der PC-Tastatur spielen weiter", pcTasten.ContainsKey(Key.A) && onno.Spricht && !onno.Ganz); int mt; if (pcTasten.TryGetValue(Key.A, out mt)) { pcTasten.Remove(Key.A); Aus(mt); }
        tab = "Studio"; ok("Im Studio gehört die Leertaste dem Studio", LeertasteBelegt); tab = "Instrumente"; ok("Ohne Lied und Loop nicht", !LeertasteBelegt);
        // Wer spielt, hat keine Zeit zum Lesen
        sag(kurz, null); gespielt = 0; for (int i = 0; i < 3; i++) OnnoHoert(60 + i, false); ok("Drei Töne stören Onno nicht", !OnnoWeicht(true) && onno.Spricht); for (int i = 0; i < 6; i++) OnnoHoert(64 + i, false); ok("Wer richtig losspielt, den lässt er in Ruhe", OnnoWeicht(true) && !onno.Spricht && onno.V.Akt == "abflug"); gehoert.Clear(); gehoertZeit.Clear();
        var altLied = lied; var altModus = modus; Oeffne(Directory.GetFiles("Lieder", "Alle meine Entchen.mid", SearchOption.AllDirectories)[0]); sag(kurz, null); lauf(1); laeuft = true; ok("Lied startet, Onno geht", OnnoWeicht(true) && !onno.Spricht && onno.V.Akt == "abflug"); laeuft = false; Pause(); lied = altLied; modus = altModus; Wechsle("Instrumente");
        // Passt alles hinein?
        PasstAlles(ok, onno, "Klavier", Wissen.Saetze.Select(x => "Weißt du eigentlich? " + x)); var lang = "Weißt du eigentlich? " + Wissen.Saetze.OrderByDescending(x => x.Length).First(); sag(lang, null); lauf(2); onno.Klick(); lauf(1); Warte(400); foto("rede-lang"); Freiraum(ok, "Klavier");
        { var satz = string.Join(" ", Wissen.Saetze.Take(4).ToArray()); var st = onno.Zerlege(satz, "", false); sag(satz, () => zu++); int vorher = zu, seiten = 1; lauf(.3); for (int i = 0; i < 40 && zu == vorher; i++) { onno.Klick(); lauf(.4); if (i == 0) { Warte(300); foto("rede-teile"); } var t0 = onno.Text; onno.Klick(); if (onno.Spricht && onno.Text != t0) seiten++; } ok(satz.Length + " Zeichen kommen in " + st.Count + " Teilen, jeder mit eigenem Klick", st.Count > 1 && seiten == st.Count && zu == vorher + 1 && st.All(x => onno.Passt(x, "", false))); }
        onno.Still(); onno.Sag("Moin! Heute schon geübt? Der Deich ist hoch, der Tee ist heiß, und das Klavier wartet auf dich.", "Und hier steht noch, was das auf Hochdeutsch heißt.", null, null, 0, "Heute üben", () => { }); lauf(1); onno.Klick(); lauf(1); Warte(400); foto("rede-knoepfe"); Freiraum(ok, "Klavier mit Knöpfen"); onno.Still(); lauf(.5); onno.V.Spiele("steh"); }
    void ProbeRedeStube(Action<string, bool> ok, Action<string> foto, Action<double> lauf) {
        stube.Still(); stube.V.Spiele("steh"); lauf(.5); PasstAlles(ok, stube, "Teestube", Ding.Alle.Where(x => x.Sagt != "").Select(x => x.Sagt)); double w = stube.ActualWidth; var weg = new[] { "gast", "himmel", "meer" }.SelectMany(OnnoBuehne.Sorte).Where(x => x.Sagt != "").ToList(); ok(weg.Count + " Grüße unterwegs sind groß genug", weg.All(x => (w - 50) / x.Sagt.Length / .54 >= 11 || x.Platz != "gast"));
        var lang = Witz.Alle.SelectMany(x => x.Teile).OrderByDescending(x => x.Length).First(); stube.Sag(lang, "", null, () => { }); lauf(1); stube.Klick(); lauf(1.2); Warte(400); foto("rede-stube"); while (stube.NochTeile > 0) { stube.Klick(); stube.Klick(); lauf(1); } Warte(400); foto("rede-stube-ende");
        ok("Leertaste blättert in der Teestube", Druck(Key.Space) && !stube.Spricht); OnnoWitz(); int teil0 = witzTeil; lauf(70); ok("Die Pointe wartet auf den Klick", witzTeil == teil0 && stube.Spricht); stube.Still(); lauf(.5); }
    // Jeder Text aus den Dateien, in Stücken, die in die Blase passen
    void PasstAlles(Action<string, bool> ok, Onno o, string wo, IEnumerable<string> dazu) {
        o.UpdateLayout(); var klagen = new List<string>(); int zahl = 0, meiste = 0, zeichen = 0; Action<string, string, bool> pruefe = (t, k, knopf) => { zahl++; var l = o.Zerlege(t, k, knopf); meiste = Math.Max(meiste, l.Count); zeichen = Math.Max(zeichen, l.Max(x => x.Length)); if (string.Join("", l.ToArray()).Replace(" ", "").Replace("~", "") != t.Replace(" ", "").Replace("~", "")) klagen.Add("verloren: " + t); for (int i = 0; i < l.Count; i++) if (!o.Passt(l[i], i == l.Count - 1 ? k : "", knopf && i == l.Count - 1)) klagen.Add(l[i]); };
        foreach (var x in Spruch.Alle) foreach (var s in x.Value) { pruefe(Fuelle(s.Text), s.Klein, false); pruefe(Fuelle(s.Text), s.Klein, true); } foreach (var p in new[] { "witze" }.Concat(Witzpaket.Alle.SelectMany(x => x.Dateien))) foreach (var x in Witz.Lies(p)) for (int i = 0; i < x.Teile.Length; i++) pruefe(x.Teile[i], "", i >= x.Teile.Length - 2); foreach (var t in dazu) pruefe(t, "", false);
        ok(wo + ": " + zahl + " Texte passen in die Blase, Schrift " + o.Schrift + ", höchstens " + meiste + " Teile zu " + zeichen + " Zeichen" + (klagen.Count > 0 ? ", " + klagen.Count + " nicht: " + klagen[0] : ""), klagen.Count == 0 && o.Schrift >= 18); }
    // Die Blase bleibt im Fenster und lässt Onno, Tasten und Leiste frei
    void Freiraum(Action<string, bool> ok, string wo) { var r = onno.BlaseOrt; ok(wo + ": Blase liegt frei (" + (int)r.Left + "," + (int)r.Top + " bis " + (int)r.Right + "," + (int)r.Bottom + ")", r.Left >= 0 && r.Top >= 56 && r.Bottom <= onno.ActualHeight - onno.UnterRand - 60 && r.Right <= onno.B.FussX - 70 * onno.B.Skala); }
}
}
