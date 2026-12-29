// Welche Tasten der Bildschirm zeigt: das ganze Keyboard oder ein Ausschnitt, der dem Spiel folgt. Dazu das Verschieben um Oktaven, wenn ein Lied nicht auf ein kleines Keyboard passt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // Weiße Tasten unter 22 Punkten Breite sind zum Lesen und Klicken zu schmal: Dann stehen fünf Oktaven da, und der Streifen darüber zeigt, wo sie liegen
    const double MinTaste = 22; const int Fenstergroesse = 60; int oktavStufe, ausschnitt = 36, zeigVon = -1, zeigBis = -1; bool gezoomt; readonly string[] oktavZeichen = new string[3]; double ausschnittUhr = -9, gleitUhr; readonly double[] zuletztAn = new double[128];

    void OktaveGilt(int n) { oktavStufe = Geraet.Gross ? 0 : n; if (n == 0) ausschnitt = 36; Ton.Lage = 0; zeigVon = -1; TastenZeigen(); }
    void OktavSchritt(int d) { if (!Geraet.Gross) { SetzeOktave(oktavStufe + d); spuerer.Setze(oktavStufe); return; } var l = Ausschnitte(); int i = l.FindIndex(x => x >= ausschnitt); i = Math.Max(0, Math.Min(l.Count - 1, (i < 0 ? l.Count - 1 : i) + d)); ausschnitt = l[i]; TastenZeigen(); }
    void TastenZeigen() {
        int um = 12 * oktavStufe + Ton.Lage, von = Ton.Min + um, bis = Ton.Max + um; if (djZwei) { von = 48 + um; bis = von + 24; } /* DJ-Set auf dem Handy: zwei Oktaven, die man trifft */ Ton.SpielVon = von; Ton.SpielBis = bis; if (zeigVon >= 0) { von = Math.Min(von, zeigVon); bis = Math.Max(bis, zeigBis); } Ton.RandDunkel = Geraet.Da && bis - von < 23; if (Ton.RandDunkel) { von = Math.Max(0, von / 12 * 12); bis = Math.Max(von + 24, bis); if (bis > 127) { bis = 127; von = 103; } }
        double platz = tasten.ActualWidth > 10 ? tasten.ActualWidth : ActualWidth > 10 ? ActualWidth : 1280; Ton.GanzVon = von; Ton.GanzBis = bis; gezoomt = bis - von > Fenstergroesse && platz / (Ton.Weiss(bis) - Ton.Weiss(von) + 1) < MinTaste;
        if (gezoomt) { var l = Ausschnitte(); int wunsch = ausschnitt; ausschnitt = l.OrderBy(x => Math.Abs(x - wunsch)).First(); von = ausschnitt; bis = von + Fenstergroesse; }
        Ton.Von = von; Ton.Breit = bis - von; if (Program.Test || Sparen || !tasten.IsVisible || Math.Abs(Ton.Links - Ton.Weiss(von)) > 15) Ton.Links = Ton.Weiss(von); gleitUhr = Jetzt; pcAb = PcMitte(); OktavZeigen(); tasten.InvalidateVisual(); fall.InvalidateVisual();
    }
    void OktavZeigen() {
        bool da = !Geraet.Gross || gezoomt; int n = oktavStufe; foreach (UIElement x in ((System.Windows.Controls.StackPanel)oktavLeiste).Children) x.Visibility = da ? Visibility.Visible : Visibility.Collapsed;
        for (int i = 0; i < 3; i += 2) { var kn = (System.Windows.Controls.Button)((System.Windows.Controls.StackPanel)oktavLeiste).Children[i]; var z = Geraet.Gross ? i == 0 ? "ph-caret-left-bold" : "ph-caret-right-bold" : i == 0 ? "ph-minus-bold" : "ph-plus-bold"; if (oktavZeichen[i] != z) Ui.Beschrifte(kn, oktavZeichen[i] = z, null); }
        bool mitte = Geraet.Gross ? ausschnitt == 36 : n == 0; oktave.Text = Geraet.Gross ? Spr.T("Ausschnitt") : n == 0 ? Spr.T("Oktave") : Spr.F("Oktave {0}", (n > 0 ? "+" : "−") + Math.Abs(n)); oktave.Foreground = mitte ? F.Text2 : F.Sonne; }
    // In jedem Bild: Die Klaviatur gleitet zu ihrem neuen Platz, statt zu springen
    void TastenGleiten() { if (!Ton.Gleitet) return; double ziel = Ton.Weiss(Ton.Von), dt = Math.Min(.1, Jetzt - gleitUhr), weg = ziel - Ton.Links; gleitUhr = Jetzt; Ton.Links = Math.Abs(weg) < .02 ? ziel : Ton.Links + weg * (1 - Math.Exp(-dt * 13)); tasten.InvalidateVisual(); if (fall.IsVisible) fall.InvalidateVisual(); }

    // ---------- Ausschnitt auf großen Keyboards ----------
    List<int> Ausschnitte() { var l = new List<int> { Ton.GanzVon }; for (int m = (Ton.GanzVon + 11) / 12 * 12; m + Fenstergroesse <= Ton.GanzBis; m += 12) if (m > Ton.GanzVon) l.Add(m); int letzter = Ton.GanzBis - Fenstergroesse; if (letzter > l[l.Count - 1]) l.Add(letzter); return l; }
    // Der Ausschnitt, bei dem am wenigsten außerhalb liegt. Gewechselt wird nur, wenn es sich lohnt
    void AusschnittFuer(double[] wert, double huerde) {
        Func<int, double> kosten = v => { double s = 0; for (int m = 0; m < 128; m++) if (m < v || m > v + Fenstergroesse) s += wert[m]; return s + Math.Abs(v - ausschnitt) * .0001; }; int best = Ausschnitte().OrderBy(kosten).First();
        if (best == ausschnitt || kosten(ausschnitt) - kosten(best) <= huerde) return; ausschnitt = best; ausschnittUhr = Jetzt; TastenZeigen(); }
    void AusschnittFolgt(int m) {
        zuletztAn[m] = Jetzt; if (!gezoomt || lied != null || m >= Ton.Von && m <= Ton.Bis) return;
        var w = new double[128]; for (int i = 0; i < 128; i++) if (zuletztAn[i] > 0 && Jetzt - zuletztAn[i] < 2.5) w[i] = 1; w[m] = 3; AusschnittFuer(w, 0); }
    // Was als Nächstes zu spielen ist, muss immer im Bild sein. Erst danach zählt, wie viel vom Rest noch hineinpasst
    void AusschnittSong() {
        if (!gezoomt || lied == null || laeuft && !Program.Test && Jetzt - ausschnittUhr < .8) return; double sicht = Math.Max(3.5, lied.Schlag * lied.Takt * 2), ab = Math.Max(T, AbStart), summe = 0; var w = new double[128]; Note erste = null;
        foreach (var n in lied.Noten) { if (n.T > ab + sicht) break; if (n.Hand == 'x' || n.Ok || n.Ueber || n.T + n.D < T - .05 || n.M < 0 || n.M > 127) continue;
            double g = (n.Mein ? 4 : 1) * (1.2 - Math.Max(0, n.T - T) / (sicht + 9)); summe += g; if (n.Mein && !n.Vorbei) { if (erste == null) erste = n; if (n.T - erste.T < .03) g += 1000; } w[n.M] += g; }
        AusschnittFuer(w, summe * .02); }

    // ---------- Kleine Keyboards: um Oktaven rücken, bis das Lied passt ----------
    int Verlegt(int a) { return Math.Max(0, Math.Min(127, a + Ton.Lage)); }
    int Fehlend(ICollection<int> toene, int um) { return toene.Count(m => m < Ton.Min + um || m > Ton.Max + um); }
    // Liefert, wie viele der Töne danach noch neben dem Keyboard liegen
    int LageFuer(ICollection<int> toene) {
        int best = 0, wert = int.MaxValue; if (!Geraet.Gross && toene.Count > 0) foreach (int um in new[] { 0, 12, -12, 24, -24, 36, -36 }) { int f = Fehlend(toene, um), k = f == 0 ? Math.Abs(um) / 12 - 100 : f + Math.Abs(um) / 12 * Math.Max(1, toene.Count / 20); if (k < wert) { wert = k; best = um; } }
        if (Ton.Lage != best) { Ton.Lage = best; TastenZeigen(); } if (!Geraet.Da) PcFuer(toene); return Fehlend(toene, Geraet.Gross ? 0 : best); }
    void LageWeg() { if (zeigVon < 0 && Ton.Lage == 0) return; zeigVon = -1; Ton.Lage = 0; TastenZeigen(); }
    int liedFehlt; string lageGesagt = "";
    void LageLied() {
        if (lied == null) return; bool hoeren = modus == "hoeren", egal = vorgabe != null && vorgabe.EgalTon; var l = lied.Noten.Where(n => n.Hand != 'x' && (hoeren || hand == "b" || n.Hand == hand[0])).Select(n => n.M).ToList(); int vor = zeigVon; zeigVon = -1;
        // Beim Zuhören zählt nur, dass man alles sieht
        if (hoeren && l.Count > 0) { zeigVon = Ton.Schwarz(l.Min()) ? l.Min() - 1 : l.Min(); zeigBis = Ton.Schwarz(l.Max()) ? l.Max() + 1 : l.Max(); if (zeigVon >= Ton.Min && zeigBis <= Ton.Max) zeigVon = -1; Ton.Lage = 0; TastenZeigen(); liedFehlt = 0; lied.FingerAngleichen(true); return; }
        if (vor >= 0) TastenZeigen(); liedFehlt = egal ? 0 : LageFuer(l); lied.FingerAngleichen(); }
    // Einmal je Lied und Hand sagen, was das Programm angepasst hat
    void LageSagen() {
        if (lied == null || !Geraet.Da || modus == "hoeren") return; int o = Ton.Lage / 12; if (o == 0) { lageGesagt = ""; return; } var k = lied.Titel + "|" + hand + "|" + o + "|" + liedFehlt; if (k == lageGesagt || Fest && liedFehlt == 0) return; lageGesagt = k; Hinweis("ph-piano-keys-fill", LageText(o, liedFehlt), F.C("#FFC857")); }
    static string LageText(int o, int fehlt) {
        var r = new List<string>(); if (o != 0) r.Add(Spr.F(Math.Abs(o) == 1 ? o > 0 ? "Für dieses Lied klingen deine Tasten eine Oktave höher." : "Für dieses Lied klingen deine Tasten eine Oktave tiefer." : o > 0 ? "Für dieses Lied klingen deine Tasten {0} Oktaven höher." : "Für dieses Lied klingen deine Tasten {0} Oktaven tiefer.", Math.Abs(o)));
        if (fehlt > 0) r.Add(Spr.T("Die grauen Noten liegen außerhalb deiner Tasten, die spiele ich.")); return Spr.Roh(string.Join(" ", r.ToArray())); }
    // Ein Schritt einer Lektion: nur wo die genaue Taste zählt
    void LageSchritt(Schr s) { bool genau = s.Ziel != null && (s.Art == "folge" || s.Art == "akkord" || s.Art == "legato" || s.Art == "staccato" || s.Art == "lauter" || s.Art == "leiser"); LageFuer(genau ? s.Ziel : new[] { 60, 67 }); }
    // Liegt die gesuchte Taste neben dem Keyboard, zählt dieselbe Note in einer anderen Oktave
    static int Ersatz(int m, int ziel) { return m != ziel && Geraet.Da && !Ton.Reicht(ziel) && (m - ziel) % 12 == 0 ? ziel : m; }
    // Laut und leise geht nur mit Anschlagdynamik. Kommt jeder Ton genau gleich stark an, liegt es am Gerät, und die Lektion geht weiter
    bool GleichLaut() { if (werte.Distinct().Count() > 1) return false; Hinweis("ph-piano-keys-fill", Geraet.Da ? "Dein Keyboard schickt immer dieselbe Lautstärke. Laut und leise geht damit leider nicht." : "Auf der Computertastatur klingt alles gleich laut. Laut und leise geht mit einem Keyboard.", F.C("#FFC857")); return true; }
    string OktavRat() { return Spr.T(Geraet.A500 ? "Dein Keyboard spielt in einer anderen Oktave. Drück OCTAVE − und + gleichzeitig." : !Geraet.Da || Geraet.Gross ? "Richtige Taste, aber eine andere Oktave. Der Punkt zeigt das mittlere C." : "Dein Keyboard spielt in einer anderen Oktave. Drück seine Oktavtaste, bis es passt."); }

    // ---------- Ohne Keyboard: Computertastatur ----------
    // Zählt die Stelle auf der Tastatur, nicht der Buchstabe: Zwischen T und U liegt auf deutschen Tastaturen das Z, auf englischen das Y
    static readonly uint[] stelle = { 0x1E, 0x11, 0x1F, 0x12, 0x20, 0x21, 0x14, 0x22, 0x15, 0x23, 0x16, 0x24, 0x25, 0x18, 0x26, 0x19 };
#if NETZ // Welcher Buchstabe wo liegt, sagt der Browser, soweit er es weiß (Netz.Buchstaben). Hier zählt nur: Stelle zu Buchstabe und zurück
    static uint MapVirtualKey(uint was, uint art) { if (art == 0) { int i = Netz.Buchstaben.IndexOf(char.ToUpperInvariant((char)was)); return i < 0 ? 0 : stelle[i]; } if (art == 1) { int i = Array.IndexOf(stelle, was); return i < 0 ? 0 : (uint)Netz.Buchstaben[i]; } return was; }
#else
    [DllImport("user32")] static extern uint MapVirtualKey(uint was, uint art);
#endif
    static int PcNr(Key k) { int v = KeyInterop.VirtualKeyFromKey(k); return v < 0x30 || v == 0x5B || v == 0x5C || v >= 0x60 && v < 0xBA ? -1 : Array.IndexOf(stelle, MapVirtualKey((uint)v, 0)); }
    // Die 16 Buchstabentasten in der Reihenfolge der Töne, so wie sie auf dieser Tastatur heißen
    static Key[] PC { get { return Enumerable.Range(0, 16).Select(i => Enum.GetValues(typeof(Key)).Cast<Key>().FirstOrDefault(k => k != Key.None && PcNr(k) == i)).ToArray(); } }
    int pcAb = 60; static int PcMitte() { return Math.Max(0, (Ton.Von + Ton.Breit / 2) / 12 * 12); }
    // Die 16 Buchstaben dorthin legen, wo das Lied die meisten Töne hat
    void PcFuer(ICollection<int> toene) { int alt = pcAb; pcAb = PcMitte(); if (toene.Count > 0) pcAb = Enumerable.Range(1, 8).Select(o => o * 12).OrderBy(b => toene.Count(m => m < b || m > b + 15) + Math.Abs(b - 60) * .01).First(); if (pcAb != alt) tasten.InvalidateVisual(); }
    // Handy und Tablet im Browser: Dort stehen keine Buchstaben auf den Tasten, bis jemand eine Computertaste drückt
    static bool nurFinger = Environment.GetEnvironmentVariable("KLAVIER_FINGER") == "1"; void TastaturDa() { if (!nurFinger) return; nurFinger = false; if (!Geraet.Da) tasten.Buchstabe = PcBuchstabe; tasten.InvalidateVisual(); }
    static string[] pcNamen; string PcBuchstabe(int m) { int i = m - pcAb; if (i < 0 || i > 15) return null; if (pcNamen == null) pcNamen = stelle.Select(x => { uint c = MapVirtualKey(MapVirtualKey(x, 1), 2) & 0xFFFF; return c > 32 ? ((char)c).ToString().ToUpperInvariant() : "?"; }).ToArray(); return pcNamen[i]; }

    // ---------- Pedal, Programmtasten und „Alles aus“, aus dem MIDI-Faden ----------
    void MidiPedal(bool an) { if (an == pedal) return; pedal = an; klang.MeinRegler(64, an ? 127 : 0); Spaeter(() => { Lampe("pedal"); if (an && automat != null) automat.Knopf(); }); }
    // Programmtasten eines beliebigen Keyboards: Eins vor oder zurück blättert mit. Alles andere (Klangwahl am Digitalpiano) geht das Programm nichts an
    void MidiProgramm(int a) { if (Geraet.Gross || midi.Frisch) return; Spaeter(() => { int alt = programmNr, d = a - alt; programmNr = a; if (alt < 0) return; if (d == -127) d = 1; else if (d == 127) d = -1; if (Math.Abs(d) != 1) return; Lampe("value"); WaehleNr(instrumente.IndexOf(aktuell) + d); }); }
    // 120 und 123: alle Töne aus. Manche Keyboards schicken das nach jedem Loslassen, dann ist nichts mehr zu tun. 121: alle Regler zurück
    void MidiStill(int a) {
        if (a == 121) { MidiPedal(false); klang.MeinRegler(1, 0); klang.MeinRad(8192); return; }
        for (int i = 0; i < 128; i++) if (midiTon[i] >= 0) { int m = midiAls[i]; klang.TasteAus(m, midiTon[i]); midiTon[i] = -1; midiKanal[i] = 0; Spaeter(() => { tasten.Unten.Remove(m); SongLos(m); TasteLos(m); TonText(); tasten.InvalidateVisual(); }); } }
}
}
