// Anstecken und losspielen: Welches Gerät ist das, wie viele Tasten hat es, und wer spielt gerade? Von Hand Gezähltes geht vor, dann belegte Modelle (daten/keyboards.txt, Name oder
// MIDI-Geräteauskunft), dann das Gelernte, zuletzt eine Annahme. Pads, Regler und Steueranschlüsse zählen nicht als Tasten
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace Klavier {
// Woher die Tastenzahl stammt, nach Verlässlichkeit
enum Wie { Angenommen, Name, Gelernt, Auskunft, Modell, Hand }

static class Modelle {
    class Zeile { public bool Auskunft; public string Muster; public int Tasten, Tief; } static List<Zeile> alle;
    static List<Zeile> Alle { get { if (alle == null) { alle = new List<Zeile>(); try { foreach (var z in File.ReadAllLines("daten/keyboards.txt", Encoding.UTF8)) { var t = z.Split('\t'); int n, v = -1; if (z.StartsWith("#") || t.Length != 4 || !int.TryParse(t[2], out n) || t[3] != "-" && !int.TryParse(t[3], out v)) continue; alle.Add(new Zeile { Auskunft = t[0] == "auskunft", Muster = t[1], Tasten = n, Tief = v < 0 ? Geraet.Tiefste(n) : v }); } } catch (IOException) { } } return alle; } }
    static int[] Als(Zeile z) { return z == null ? null : new[] { z.Tief, z.Tasten }; }
    // Tiefster Ton und Tastenzahl, null = nicht in der Liste. 0 Tasten: Pads oder Regler
    public static int[] Name(string name) { return Als(Alle.FirstOrDefault(z => !z.Auskunft && Regex.IsMatch(name, z.Muster, RegexOptions.IgnoreCase))); }
    public static int[] Kennung(string k) { return Als(Alle.FirstOrDefault(z => z.Auskunft && (k + " ").StartsWith(z.Muster + " "))); }
    public static int Zahl { get { return Alle.Count; } }
    public static IEnumerable<string> Fehler() { foreach (var z in Alle) { string f = null; try { Regex.IsMatch("", z.Muster); } catch (ArgumentException) { f = "Muster"; } if (z.Tasten != 0 && (z.Tasten < 8 || z.Tief + z.Tasten > 128)) f = "Bereich"; if (f != null) yield return f + " " + z.Muster; } }
}

// Ein Anschluss, von dem Töne kommen
class Quelle { public string Roh, Name; public int Platz, Kanaele; public bool Neben, A500, Pads, Echt; public double Zuletzt = -99; } // Kanaele: auf welchen schon Tasten kamen (ohne Kanal 10). Echt: ein Nebenanschluss, der doch Tasten schickt

partial class Fenster {
    readonly Dictionary<string, Quelle> quellen = new Dictionary<string, Quelle>(); Quelle tonVon; readonly double[] midiSeit = new double[128];
    // Läuft im MIDI-Faden
    Quelle QuelleJetzt() { return QuelleVon(midi.Quelle == "" ? Geraet.Roh : midi.Quelle); }
    Quelle QuelleVon(string roh) {
        lock (quellen) { Quelle q; if (quellen.TryGetValue(roh, out q)) return q; q = new Quelle { Roh = roh, Name = Geraet.Sauber(roh), Platz = quellen.Count % 3, Neben = Geraet.IstNeben(roh), A500 = Geraet.IstA500(roh), Pads = Geraet.IstPads(roh) }; return quellen[roh] = q; } }
    void QuellenNeu() { lock (quellen) quellen.Clear(); }
    // Ist das ein Tastenton? Falsch: Knopf oder Pad, dann ist alles Nötige schon getan
    bool NurTasten(Quelle q, int typ, int kanal, int a, int b) {
        if (q.A500) return true; bool an = typ == 9 && b > 0, allein = midi.Namen.Count < 2;
        // Der zweite Anschluss vieler Keyboards ist für Musikprogramme gedacht. Seine Knöpfe melden sich als Töne mit voller Stärke, Tasten verraten sich durch ihren Anschlag
        if (q.Neben && !q.Echt && !allein) { if (!an) return midiTon[a] >= 0; if (b == 127) return false; q.Echt = true; }
        bool pads = kanal == 9 && q.Kanaele != 0 || q.Pads && !allein; if (!pads) { if (an && kanal != 9) q.Kanaele |= 1 << kanal; return true; }
        if (midiTon[a] >= 0 && !an && (midiKanal[a] & Bit(q, kanal)) != 0) return true; if (an) klang.An(9, a, b); else klang.Aus(9, a); return false; }
    static long Bit(Quelle q, int kanal) { return 1L << kanal + 16 * q.Platz; }

    // Ein Ton ist da: Wer spielt, wird genommen. Danach lernen und den Bildschirm nachziehen
    void TonVon(Quelle q, int a, int m, double t) {
        tonVon = q; if (einrichten == null) Wechseln(q, t); q.Zuletzt = t; if (q.Name != Geraet.Name) { if (Geraet.Gross) AusschnittFolgt(m); return; }
        if (einrichten == null && Geraet.Lerner != null && Geraet.Lerner.Hoere(a, t)) Gewachsen(); ZeigeOktaveVon(m); }
    double ZuletztAuf(string name) { lock (quellen) return quellen.Values.Where(x => x.Name == name).Select(x => x.Zuletzt).DefaultIfEmpty(-99).Max(); }
    void Wechseln(Quelle q, double t) {
        if (q.Name == Geraet.Name) { if (Geraet.Dazu != "" && lied == null && t - ZuletztAuf(Geraet.Dazu) > 30 && Geraet.Allein()) BereichNeu(); return; }
        double aktiv = ZuletztAuf(Geraet.Name); bool nie = aktiv < 0, frei = lied == null && !UebungLaeuft && !loop.NimmtAuf;
        if (frei && (nie || t - aktiv > 8)) { GeraetNehmen(q.Roh); return; }
        if (nie && lied != null && !lied.Noten.Any(n => n.Mein && (n.Ok || n.Vorbei))) { bool lief = laeuft; if (lief) Pause(); GeraetNehmen(q.Roh); VonVorn(); if (lief) Start(); return; }
        if (Geraet.Zusammen(q.Roh)) BereichNeu(); } // beide sind im Spiel: Der Bildschirm zeigt, was sie zusammen erreichen
    void GeraetNehmen(string roh) { Geraet.Nimm(roh); Status("ph-plugs-connected-fill", Spr.Roh(Kurz(Geraet.Name)), F.Gut); spuerer.Setze(0); SetzeOktave(0); GeraetFragen(); ListeAuffrischen(); if (keyboardOffen) ZeigeKeyboard(); }
    // Mehr Tasten als gedacht. Ein laufendes Lied bleibt, wie es ist, nur die Klaviatur wird breiter
    void Gewachsen() { Geraet.Gelernt(); BereichNeu(); if (!laeuft && anfang == null) Hinweis("ph-piano-keys-fill", Spr.F("Dein Keyboard hat mehr Tasten als gedacht. Der Bildschirm zeigt jetzt {0}.", Geraet.Tasten), F.C("#6FD08C")); }
    void BereichNeu() { int n = Geraet.Gross || Geraet.Lerner == null ? 0 : Geraet.Lerner.Stufe; spuerer.Setze(n); oktavStufe = n; if (n == 0 && lied == null) ausschnitt = 36; TastenZeigen(); ListeAuffrischen(); if (keyboardOffen) ZeigeKeyboard(); }

    // Ein Gerät, das noch keiner kennt, fragen, was es ist. Die Antwort kommt später oder nie
    void GeraetFragen() { if (Geraet.Da && Geraet.Herkunft < Wie.Auskunft) midi.Frage(Geraet.Roh); }
    void GeraetAntwort(string roh, string kennung) { Spaeter(() => { var x = Modelle.Kennung(kennung); if (x == null || x[1] == 0 || Geraet.Sauber(roh) != Geraet.Name || Geraet.Herkunft >= Wie.Auskunft) return; if (!Geraet.Erfahren(x[0], x[1])) { if (keyboardOffen) ZeigeKeyboard(); return; } if (einrichten != null) EinrichtenZeigen(); if (laeuft) { BereichNeu(); return; } SetzeOktave(0); BereichNeu(); if (lied != null) VonVorn(); }); }
    string HerkunftText() {
        switch (Geraet.Herkunft) { case Wie.Hand: return Spr.T("Von dir gezählt."); case Wie.Modell: return Spr.T("Das Programm kennt dieses Modell."); case Wie.Auskunft: return Spr.T("Das Keyboard hat es selbst gemeldet."); case Wie.Gelernt: return Spr.T("Beim Spielen gelernt. Kommen höhere oder tiefere Tasten dazu, wächst der Bildschirm mit."); case Wie.Name: return Spr.T("Aus dem Namen geschlossen. Stimmt es nicht, zähl kurz nach."); }
        return Spr.T("Das ist angenommen. Spiel einfach los: Hat es mehr Tasten, wächst der Bildschirm mit. Hat es weniger, zähl kurz nach."); }
}
}
