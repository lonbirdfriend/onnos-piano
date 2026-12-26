// Onnos Stimme: weiches Silbengeplapper auf einem Instrument. Eine ist von Anfang an da, weitere gibt es im Laden
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
class OnnoStimme {
    public int Nr, Programm, Basis, Laut, Dumpf, Weich, Gleiten, Preis; public double Lang, Pause; public string Name, Text, Satz;
    static OnnoStimme S(int nr, string name, int preis, int programm, int basis, int laut, int dumpf, int weich, int gleiten, double lang, double pause, string text, string satz) { return new OnnoStimme { Nr = nr, Name = name, Preis = preis, Programm = programm, Basis = basis, Laut = laut, Dumpf = dumpf, Weich = weich, Gleiten = gleiten, Lang = lang, Pause = pause, Text = text, Satz = satz }; }
    // Dumpf: Filter in Cent nach unten. Weich: Einschwingen länger (Zeitcent). Gleiten: jede Silbe rutscht von unten (minus) oder oben in den Ton
    public static readonly OnnoStimme[] Alle = {
        S(0, "Onno, gemütlich", 0, 71, 51, 78, 2300, 1500, -900, .105, .03, "Seine normale Stimme. Weich und tief.", "Moin. So red ich, wenn ich gut geschlafen hab."),
        S(1, "Alte Möwe", 0, 59, 55, 127, 2100, 900, 700, .09, .03, "Etwas knarzig, wie früher.", "So klang ich vor dem ersten Tee."),
        S(2, "Brummbär", 40, 60, 43, 85, 1200, 1500, -700, .12, .035, "Waldhorn. Ganz tief und rund.", "Ich bin jetzt ein Bär. Ein sehr kleiner."),
        S(3, "Opa Harm", 45, 70, 43, 62, 1900, 1200, -900, .115, .03, "Fagott. Erzählt gern von früher.", "Früher war mehr Watt. Und weniger Handy."),
        S(4, "Regentropfen", 50, 108, 60, 62, 1200, 0, 0, .1, .035, "Kalimba. Tropft und plätschert.", "Plitsch, platsch. Endlich Schietwetter."),
        S(5, "Holzschuh", 50, 12, 53, 63, 900, 0, 0, .1, .03, "Marimba. Klappert freundlich.", "Klapper, klapper. Ich trag die Schuhe im Hals."),
        S(6, "Teelöffel", 60, 11, 60, 55, 1500, 0, 0, .12, .035, "Vibrafon. Klingt nach Teetasse.", "Drei Tassen sind Ostfriesenrecht. Umrühren nicht."),
        S(7, "Muschel", 60, 79, 60, 52, 1500, 1300, -800, .11, .03, "Okarina. Da hört man das Meer.", "Halt mich ans Ohr. Rauscht es?"),
        S(8, "Shantychor", 80, 53, 50, 75, 1200, -1200, 0, .13, .03, "Alle auf einmal. Fast gleichzeitig.", "Wir sind viele. Und alle haben Hunger."),
        S(9, "Quetschkommode", 70, 23, 55, 86, 2100, 900, 0, .11, .03, "Bandoneon. Ein bisschen wehmütig.", "Paris? Nee. Pewsum."),
        S(10, "Kellerbass", 50, 32, 36, 93, 600, 0, 0, .12, .035, "Kontrabass, gezupft. Lässig.", "Jazz. Da ist jeder Fehler Absicht."),
        S(11, "Himmelsharfe", 90, 46, 57, 54, 900, 0, 0, .11, .035, "Harfe. Benimmt sich trotzdem daneben.", "Ich bin ein Engel. Frag nicht nach.") };
    public static OnnoStimme Jetzt { get { int n = Stand.Hole("onno:stimme"); return n >= 0 && n < Alle.Length && Alle[n].Da ? Alle[n] : Alle[0]; } }
    public string Id { get { return "stimme-" + Nr; } } public bool Da { get { return Preis == 0 || Stand.Hole("hab:" + Id) > 0; } }
    // Fünf Töne, die immer zusammenpassen, und nie weiter als zwei Stufen vom letzten weg: So wird aus Geplapper eine kleine Melodie
    static readonly int[] leiter = { 0, 2, 4, 7, 9, 12 }; int stufe = 2;
    public int Ton(char c, string akt, Random z) { int soll = "uoöaäeüi".IndexOf(char.ToLower(c)); soll = soll < 0 ? 2 : new[] { 0, 1, 1, 2, 2, 3, 4, 4 }[soll] + (z.Next(4) == 0 ? 1 : 0); stufe = Math.Max(stufe - 2, Math.Min(stufe + 2, soll)); return Basis + leiter[stufe] + (akt == "schmoll" ? -3 : akt == "hops" || akt == "schreck" ? 4 : akt == "wut" ? 2 : 0); }
    // Quaker und Rufe sind für die alte Trompete um 60 herum notiert. Hier rücken sie in die Lage der Stimme und werden flacher
    public double Lage(double ton) { return Basis + 5 + Math.Round((ton - 64) * .5); }
    public void Klang_(Klang k, int kanal) { k.Formen(kanal, 8, -Dumpf); k.Formen(kanal, 34, Weich); k.Formen(kanal, 38, Weich > 0 ? 900 : 0); }
#if PROBE
    // Werkzeug: jede Stimme als Tondatei, dazu Lautheit und wie viel davon schrill ist
    public static int Proben(string ordner) {
        Directory.CreateDirectory(ordner); var aus = new System.Text.StringBuilder(); const int rate = 48000, st = 480; using (var k = new Klang(false)) { k.Laut(.85); var alt = new OnnoStimme { Nr = 99, Programm = 59, Basis = 60, Laut = 84, Lang = .085, Name = "bisher" };
            foreach (var s in Alle.Concat(new[] { alt })) { var z = new Random(5); k.Band(16, s.Programm); k.Regler(16, 7, s.Laut); if (s.Nr == 99) { k.Formen(16, 8, 0); k.Formen(16, 34, 0); k.Formen(16, 38, 0); } else s.Klang_(k, 16); var w = new List<float>(); float[] l = new float[st], r = new float[st]; double warte = 0, rest = 0; int ton = -1; string text = "Moin! Hab gar nicht auf dich gewartet. Steh hier nur zufällig. Seit gestern.";
                Action takt = () => { Fs.fluid_synth_write_float(k.Synth, st, l, 0, 1, r, 0, 1); for (int i = 0; i < st; i++) w.Add((l[i] + r[i]) / 2); if (rest > 0) { rest -= .01; k.Biege(16, s.Bogen(rest)); if (rest <= 0) { k.Aus(16, ton); warte = s.Pause; } } else warte -= .01; };
                foreach (char c in text) { for (int i = 0; i < 3; i++) takt(); if (c == '.' || c == '!') for (int i = 0; i < 26; i++) takt(); if ("aeiouäöü".IndexOf(char.ToLower(c)) < 0 || rest > 0 || warte > 0) continue; ton = s.Ton(c, "", z); if (s.Nr == 99) ton = 60 + "uoaeiöäüy".IndexOf(char.ToLower(c)) + z.Next(-1, 3); rest = s.Lang; k.An(16, ton, 78); } for (int i = 0; i < 40; i++) takt(); k.Biege(16, 8192); for (int i = 0; i < 200; i++) { Fs.fluid_synth_write_float(k.Synth, st, l, 0, 1, r, 0, 1); }
                using (var f = new BinaryWriter(File.Create(Path.Combine(ordner, s.Nr.ToString("00") + " " + s.Name + ".wav")))) { int n = w.Count * 2; f.Write("RIFF".ToCharArray()); f.Write(36 + n); f.Write("WAVEfmt ".ToCharArray()); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(rate); f.Write(rate * 2); f.Write((short)2); f.Write((short)16); f.Write("data".ToCharArray()); f.Write(n); foreach (var x in w) f.Write((short)(Math.Max(-1, Math.Min(1, x)) * 32000)); }
            } Fs.delete_fluid_synth(k.Synth); } return 0; }
#endif
    public int Bogen(double rest) { double t = Lang - rest, weg = Math.Max(0, 1 - t / .055); return Math.Max(0, Math.Min(16383, 8192 + (int)(Gleiten * weg))); }
}
partial class Fenster {
    // ---------- Stimme ----------
    const int StimmKanal = 16; int stimmTon = -1; double stimmZeit; bool stimmEigen; readonly Queue<double[]> stimmFolge = new Queue<double[]>(); double folgeRest; int stimmProgramm = -1; OnnoStimme probe;
    bool StimmeAn { get { return Stand.Hole("onno:stumm") == 0 && !Program.Test && !laeuft && !loop.Spielt && !loop.NimmtAuf && klingt.Count == 0; } }
    void StimmeStellen(bool an) { Stand.Setze("onno:stumm", an ? 0 : 1); if (an) return; StimmeAus(); stimmFolge.Clear(); }
    static void StimmKnopfBild(Button b) { bool an = Stand.Hole("onno:stumm") == 0; b.Content = Ui.Reihe(Ui.Zeichen(an ? "ph-speaker-high-fill" : "ph-speaker-slash-fill", 17, an ? F.Text : F.Text2), Ui.Rand(Ui.Text(an ? "Stimme an" : "Stimme aus", 14, an ? F.Text : F.Text2), 8, 0, 0, 0)); b.ToolTip = Ui.Text(an ? "Klick, und Onno schnattert nur noch in Sprechblasen." : "Klick, und Onno schnattert wieder laut.", 13, F.Dunkel); }
    void StimmeAuf(int programm, int laut) { if (stimmEigen || stimmProgramm != programm) { klang.Band(StimmKanal, programm); klang.Formen(StimmKanal, 8, 0); klang.Formen(StimmKanal, 34, 0); klang.Formen(StimmKanal, 38, 0); klang.Biege(StimmKanal, 8192); stimmEigen = false; stimmProgramm = programm; } klang.Regler(StimmKanal, 7, laut); }
    OnnoStimme OnnoAuf() { var s = probe ?? OnnoStimme.Jetzt; if (!stimmEigen || stimmProgramm != s.Programm) { klang.Band(StimmKanal, s.Programm); s.Klang_(klang, StimmKanal); stimmEigen = true; stimmProgramm = s.Programm; } klang.Regler(StimmKanal, 7, s.Laut); return s; }
    void StimmeAus() { if (stimmTon >= 0) klang.Aus(StimmKanal, stimmTon); stimmTon = -1; }
    void Stimme(char c, Vogel v) { if (stimmFolge.Count > 0 || !StimmeAn || stimmZeit > 0 || folgeRest > .01) return; var s = OnnoAuf(); StimmeAus(); stimmTon = s.Ton(c, v.Akt, zufall); stimmZeit = s.Lang; folgeRest = s.Pause; klang.Biege(StimmKanal, s.Bogen(s.Lang)); klang.An(StimmKanal, stimmTon, 74 + zufall.Next(10)); }
    void Rufe(string toene, double lang, double luecke, int z) { if (!StimmeAn) return; StimmeAus(); stimmZeit = folgeRest = 0; stimmFolge.Clear(); var s = OnnoAuf(); foreach (var t in toene.Split(' ')) stimmFolge.Enqueue(new[] { s.Lage(int.Parse(t)) + z, lang, luecke }); }
    void Schrei() { Rufe("72 76 74", .15, .05, 0); }
    // Kurzer Laut auf jede Berührung, je Stelle anders
    void Quak(string wo) { string f; switch (wo) { case "schnabel": f = "74 60 74"; break; case "bauch": f = "66 70 68 72 70 74"; break; case "fuss": f = "56 52"; break; case "hut": f = "66 72"; break; case "fluegel": f = "70 66 70 66"; break; case "kraul": f = "60 64 68 70 68 64"; break; case "kopf": f = "72 66"; break; default: f = "68 74"; break; } Rufe(f, wo == "kraul" ? .14 : .085, .025, zufall.Next(-1, 2)); }
    // Eigene kleine Polka auf dem Akkordeon
    void Tanzlied() { if (!StimmeAn) return; stimmFolge.Clear(); StimmeAuf(21, 80); foreach (var z in "67 71 74 71 72 74 72 69 66 69 72 69 71 72 71 67 67 71 74 79 78 76 74 72 71 74 69 72 67".Split(' ')) stimmFolge.Enqueue(new[] { double.Parse(z) - 5, .16, .034 }); }
    void StimmeTakt(double dt) {
        if (stimmZeit > 0) { stimmZeit -= dt; var s = probe ?? OnnoStimme.Jetzt; if (stimmEigen && stimmTon >= 0) klang.Biege(StimmKanal, s.Bogen(Math.Max(0, stimmZeit))); if (stimmZeit <= 0) { StimmeAus(); klang.Biege(StimmKanal, 8192); } return; } if (folgeRest > 0) { folgeRest -= dt; return; }
        if (stimmFolge.Count > 0) { if (klingt.Count > 0 || laeuft) { stimmFolge.Clear(); return; } var t = stimmFolge.Dequeue(); stimmTon = (int)t[0]; stimmZeit = t[1]; folgeRest = t[2]; klang.An(StimmKanal, stimmTon, 78); } else if (probe != null && (stube == null || !stube.Spricht)) { probe = null; stimmEigen = false; stimmProgramm = -1; } }

    // ---------- Auswahl ----------
    void StimmeHoeren(OnnoStimme s) { if (stube == null) return; stube.Still(); StimmeAus(); stimmFolge.Clear(); stimmZeit = folgeRest = 0; probe = s; stimmEigen = false; stimmProgramm = -1; stube.Nebenbei = true; stube.Sag(Spr.T(s.Satz), "", "zeig"); }
    void StimmeNehmen(OnnoStimme s) { Stand.Setze("onno:stimme", s.Nr); double y = stubeRolle.VerticalOffset; SeiteZeigen(); stubeRolle.ScrollToVerticalOffset(y); StimmeHoeren(s); }
    // Im Laden stehen die, die noch fehlen, im Schrank die eigenen
    void StimmenListe(bool laden) {
        foreach (var x in OnnoStimme.Alle) { var s = x; if (s.Da == laden) continue; bool an = OnnoStimme.Jetzt == s; var hoer = Ui.Knopf("ph-speaker-high-fill", null, () => StimmeHoeren(s)); hoer.Background = F.Flaeche; hoer.Margin = new Thickness(0, 0, 12, 0); hoer.VerticalAlignment = VerticalAlignment.Center; hoer.ToolTip = Ui.Text("Anhören", 13, F.Dunkel); var tx = Ui.Spalte(Ui.Fett(s.Name, 15), Ui.Text(s.Text, 13, F.Text2)); tx.VerticalAlignment = VerticalAlignment.Center;
            FrameworkElement r = an ? (FrameworkElement)Ui.Fett("Ist an", 14, F.Gut) : laden ? Ui.Knopf(Preis(s.Preis, 15), () => { if (!Laden.Kauf(s.Id, s.Preis)) { OnnoSpruch("arm"); return; } stube.V.Streue(7, 6); StimmeNehmen(s); }) : Ui.Knopf("Nehmen", () => StimmeNehmen(s)); r.VerticalAlignment = VerticalAlignment.Center; r.Margin = new Thickness(10, 0, 0, 0); var kn = r as Button; if (kn != null) { kn.Background = F.Flaeche; kn.FontSize = 14; }
            var z = new DockPanel(); DockPanel.SetDock(hoer, Dock.Left); DockPanel.SetDock(r, Dock.Right); z.Children.Add(hoer); z.Children.Add(r); z.Children.Add(tx); stubeSeite.Children.Add(new Border { Child = z, Background = F.Hoch, CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 10, 14, 10), Margin = new Thickness(0, 0, 0, 8), BorderThickness = new Thickness(2), BorderBrush = an ? F.Akzent : Brushes.Transparent }); } }
}
}
