// Das angeschlossene Keyboard: wie viele Tasten, wo sie liegen, wie der Anschlag zählt und welche Eigenheiten es hat.
// Gemerkt wird je Gerätename im Spielstand: geraet:<Name>:von, :bis, :anschlag, :hebel, geraet:<Name>:gelernt und :auskunft (tiefster Ton * 256 + Tastenzahl), dazu geraet:nur:<Name> für das gewählte Gerät
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
static partial class Ton {
    static readonly int[] stufe = { 0, 1, 1, 2, 2, 3, 4, 4, 5, 5, 6, 6 }, weiss = { 0, 2, 4, 5, 7, 9, 11 };
    // Weiße Tasten durchgezählt; eine schwarze bekommt die Nummer der weißen rechts daneben
    public static int Weiss(int m) { int o = (int)Math.Floor(m / 12.0); return o * 7 + stufe[m - o * 12]; }
    public static int VonWeiss(int n) { int o = (int)Math.Floor(n / 7.0); return o * 12 + weiss[n - o * 7]; }
    public static int WeisseTasten { get { return Weiss(Bis) - Weiss(Von) + 1; } }
    // Linker Rand der gezeichneten Klaviatur, in weißen Tasten. Gleitet weich hinterher, wenn Von springt
    public static double Links = 21; public static bool Gleitet { get { return Links != Weiss(Von); } }
    public static int MalVon { get { return Gleitet ? VonWeiss((int)Math.Floor(Links)) - 1 : Von; } } public static int MalBis { get { return Gleitet ? VonWeiss((int)Math.Ceiling(Links + WeisseTasten)) : Bis; } }
    // Um so viele Halbtöne rückt das Programm das Keyboard für ein Lied oder eine Übung, immer ganze Oktaven. Gilt schon beim Eingang der Töne
    public static volatile int Lage;
    public static bool Reicht(int m) { return m >= Min + Lage && m <= Max + Lage; }
    // Sehr kleine Keyboards: Die Tasten daneben sind dunkel, es gibt sie nicht
    public static bool Dunkel(int m) { return RandDunkel && (m < SpielVon || m > SpielBis); } public static bool RandDunkel;
    // Alles, was sich gerade zeigen ließe; ist es mehr als Von bis Bis, steht nur ein Ausschnitt auf dem Bildschirm
    public static int GanzVon = 36, GanzBis = 84;
    // Was das Keyboard gerade erreicht, für die Spiele: von links nach rechts über das ganze Bild
    public static int SpielVon = 36, SpielBis = 84;
}

static class Geraet {
    // Von und Bis: was die Tasten erreichen, mit einem zweiten Keyboard (Dazu) beide zusammen. Roh: der Name, wie Windows ihn nennt
    public const string Mikro = "Klavier am Mikrofon"; public static bool IstMikro { get { return Da && Name == Mikro; } } // LauscherSeite.cs
    public static string Name = "", Roh = "", Dazu = ""; public static Wie Herkunft; public static Lerner Lerner; static int eigenVon = 36, eigenBis = 84, dazuVon, dazuBis;
    public static bool Da, Bekannt = true, Hebel; public static int Von = 36, Bis = 84, Anschlag; // Anschlag: 0 normal, 1 leicht, 2 schwer
    public static readonly int[] Groessen = { 25, 32, 37, 49, 61, 73, 76, 88 };
    public static int Tasten { get { return Bis - Von + 1; } }
    // Große Keyboards und Digitalpianos haben keine Oktavtaste, und ihre Töne liegen fest
    public static bool Gross { get { return Tasten >= 73; } }
    // ---------- Geräteprofil: Cakewalk/Roland A-500S. Seine Knöpfe PGM CHANGE, MIDI CH, VALUE und OCTAVE kennt das Programm genau ----------
    public static bool IstA500(string name) { return name.IndexOf("A-500S", StringComparison.OrdinalIgnoreCase) >= 0; }
    public static bool A500 { get { return Da && IstA500(Name); } }

    // Windows setzt manchmal „2- “ davor, wenn das Kabel in einer anderen Buchse steckt. Es bleibt dasselbe Keyboard
    public static string Sauber(string name) { var n = Regex.Replace(name ?? "", @"^\d+- ", "").Trim(); var m = Regex.Match(n, @"^MIDIIN\d+ \((.*?)\)?$"); return m.Success ? m.Groups[1].Value : n; }
    // Weitere Anschlüsse desselben Keyboards, gedacht für Musikprogramme
    public static bool IstNeben(string name) { return Regex.IsMatch(name ?? "", @"MIDIIN\d+ \(|\b(DAW|HUI|MCU|Mackie|InControl)\b", RegexOptions.IgnoreCase); }
    public static bool IstPads(string name) { var x = Modelle.Name(Sauber(name)); return x != null && x[1] == 0; }
    static bool NurSoftware(string name) { return Regex.IsMatch(name ?? "", @"loopMIDI|LoopBe|loopback|\bvirtual\b", RegexOptions.IgnoreCase); }
    static string Schluessel(string name) { return "geraet:" + Regex.Replace(Sauber(name), @"[^\w .+\-]", "_"); }
    public static bool Gewaehlt(string name) { return Stand.Hole("geraet:nur:" + Schluessel(name).Substring(7)) == 1; }
    public static void Waehle(string name, IEnumerable<string> alle) { foreach (var x in alle) Stand.Setze("geraet:nur:" + Schluessel(x).Substring(7), x == name ? 1 : 0); }
    // Bei mehreren Geräten zuerst das, das schon gezählt ist oder das man kennt, zuletzt Pads, Nebenanschlüsse und Software. Sobald eins gespielt wird, gilt das
    public static string Gemeint(List<string> namen) { return namen.OrderBy(x => x == Mikro ? -1 : IstA500(x) ? 0 : IstPads(x) ? 8 : NurSoftware(x) ? 7 : IstNeben(x) ? 6 : Stand.Hat(Schluessel(x) + ":von") ? 1 : Modelle.Name(Sauber(x)) != null ? 2 : Stand.Hat(Schluessel(x) + ":gelernt") || Stand.Hat(Schluessel(x) + ":auskunft") ? 3 : Schaetze(x) > 0 ? 4 : 5).First(); }
    public static bool Kannte(string name) { return Stand.Hat(Schluessel(name) + ":da"); }

    // Übliche Lage der tiefsten Taste, je nachdem, wie viele es sind (60 ist das mittlere C)
    public static int Tiefste(int tasten) { return tasten > 108 ? 0 : tasten > 88 ? 12 : tasten < 18 ? 60 : tasten <= 25 ? 48 : tasten == 32 ? 41 : tasten <= 37 ? 48 : tasten <= 61 ? 36 : tasten < 88 ? 28 : 21; }
    // Viele Namen verraten die Größe: „Keystation 61“, „P-125“, „Digital Piano“. 0 = keine Ahnung
    public static int Schaetze(string name) {
        if (Regex.IsMatch(name, @"\b(CLP|CVP|YDP|CSP|FP|HP|RP|GP|PX|CDP|KDP|ES|CN|CA|P)-?\d", RegexOptions.IgnoreCase)) return 88; // Digitalpianos: Die Zahl dahinter ist die Modellnummer
        var m = Regex.Match(name, @"(?<!\d)(25|32|37|44|49|54|61|64|73|76|88|97|108)(?!\d)"); if (m.Success) return int.Parse(m.Value);
        if (Regex.IsMatch(name, @"clavinova|privia|celviano|digital ?piano|e-?piano", RegexOptions.IgnoreCase)) return 88;
        return Regex.IsMatch(name, @"\bmini\b", RegexOptions.IgnoreCase) ? 25 : 0; }

    // Übernimmt das Keyboard mit allem, was von ihm gemerkt ist. Wahr, wenn sich der Tastenbereich ändert
    public static bool Nimm(string name) {
        int v = Von, b = Bis; Roh = name ?? ""; Name = Sauber(name); Da = Name != ""; Dazu = ""; gleich = 0; if (!Da) { Lerner = null; return false; } var k = Schluessel(Name); Stand.Setze(k + ":da", 1); Anschlag = Stand.Hole(k + ":anschlag"); Hebel = A500 || Stand.Hole(k + ":hebel") == 1; Herkunft = Bestimme(Name, out eigenVon, out eigenBis); Bekannt = Herkunft >= Wie.Auskunft; Neu(); Gelten(); return v != Von || b != Bis; }
    static Wie Bestimme(string name, out int von, out int bis) {
        var k = Schluessel(name); int[] x; von = 36; bis = 84; if (IstA500(name)) return Wie.Modell; if (name == Mikro) { von = Lauscher.Tief; bis = Lauscher.Hoch; return Wie.Modell; } if (Stand.Hat(k + ":von")) { von = Stand.Hole(k + ":von"); bis = Stand.Hole(k + ":bis"); if (bis - von >= 7 && von >= 0 && bis <= 127) return Wie.Hand; }
        x = Modelle.Name(name); if (x != null && x[1] > 0) { von = x[0]; bis = von + x[1] - 1; return Wie.Modell; } foreach (var w in new[] { "auskunft", "gelernt" }) { int z = Stand.Hole(k + ":" + w), n = z & 255; if (n < 8 || (z >> 8) + n > 128) continue; von = z >> 8; bis = von + n - 1; return w == "auskunft" ? Wie.Auskunft : Wie.Gelernt; }
        int s = Schaetze(name); if (s == 0) { von = 36; bis = 84; return Wie.Angenommen; } von = Tiefste(s); bis = von + s - 1; return Wie.Name; } // 49 ist mit Absicht wenig: Zu viele angenommene Tasten könnte man nicht spielen, zu wenige fallen beim Spielen auf
    // Gelernt wird nur, wo es etwas zu lernen gibt. Steht die Größe im Namen, braucht es erdrückende Beweise
    static void Neu() { Lerner = Herkunft == Wie.Name ? new Lerner(eigenVon, eigenBis - eigenVon + 1, 60, 1) : Herkunft < Wie.Auskunft ? new Lerner(eigenVon, eigenBis - eigenVon + 1, 8, .15) : null; }
    public static void Gelernt() { eigenVon = Lerner.Von; eigenBis = eigenVon + Lerner.Tasten - 1; Herkunft = Wie.Gelernt; Stand.Setze(Schluessel(Name) + ":gelernt", eigenVon << 8 | Lerner.Tasten); Gelten(); }
    // Das Gerät hat gesagt, was es ist. Wahr, wenn sich der Bereich ändert
    public static bool Erfahren(int von, int tasten) { int v = Von, b = Bis; eigenVon = von; eigenBis = von + tasten - 1; Herkunft = Wie.Auskunft; Bekannt = true; Stand.Setze(Schluessel(Name) + ":auskunft", von << 8 | tasten); Neu(); Gelten(); return v != Von || b != Bis; }
    // Ein zweites Keyboard spielt mit
    public static bool Zusammen(string name) { int v = Von, b = Bis; Dazu = Sauber(name); Bestimme(Dazu, out dazuVon, out dazuBis); Gelten(); return v != Von || b != Bis; }
    public static bool Allein() { int v = Von, b = Bis; Dazu = ""; Gelten(); return v != Von || b != Bis; }
    static void Gelten() { Von = Dazu == "" ? eigenVon : Math.Min(eigenVon, dazuVon); Bis = Dazu == "" ? eigenBis : Math.Max(eigenBis, dazuBis); Ton.Min = Ton.Schwarz(Von) ? Von - 1 : Von; Ton.Max = Ton.Schwarz(Bis) ? Bis + 1 : Bis; }
    public static void Merke(int von, int bis) { eigenVon = von; eigenBis = bis; Herkunft = Wie.Hand; Bekannt = true; Lerner = null; Gelten(); if (!Da || A500) return; var k = Schluessel(Name); Stand.Setze(k + ":von", von); Stand.Setze(k + ":bis", bis); }
    public static void MerkeAnschlag(int a) { Anschlag = a; if (Da) Stand.Setze(Schluessel(Name) + ":anschlag", a); }
    public static void MerkeHebel() { Hebel = true; if (Da) Stand.Setze(Schluessel(Name) + ":hebel", 1); }

    // ---------- Anschlag ----------
    static int gleich, zuletzt; // wie oft hintereinander genau dieselbe Stärke kam
    public static bool OhneAnschlag { get { return gleich >= 24; } } // solche Keyboards melden immer dieselbe Stärke
    public static int Staerke(int v) { if (v == zuletzt) gleich++; else { gleich = 0; zuletzt = v; } return Anschlag == 0 ? v : Kurve(v, Anschlag); }
    public static int Kurve(int v, int art) { return art == 0 ? v : Math.Max(1, Math.Min(127, (int)Math.Round(127 * Math.Pow(v / 127.0, art == 1 ? .6 : 1.6)))); }
}

partial class Klaviatur {
    // Ohne Keyboard steht auf jeder Taste, welcher Buchstabe sie spielt
    static readonly Brush buchHell = F.B("#DCE4EA"), buchDunkel = F.B("#33475A"), buchText = F.B("#33475A");
    void BuchstabeMalen(DrawingContext d, int m, Rect r, double h, bool bunt) {
        var b = Buchstabe(m); if (b == null || r.Width < 13) return; bool s = Ton.Schwarz(m); double frei = h * .38 - 30 /* zwischen schwarzer Taste und Notenname */, g = Math.Min(20, Math.Min(r.Width * .78, s ? 20 : frei + 3)), x = r.X + r.Width / 2, y = s ? r.Bottom - g * .5 - 7 : h - 29 - frei / 2; if (g < 8) return;
        d.DrawRoundedRectangle(bunt ? null : s ? buchDunkel : buchHell, null, new Rect(x - g / 2, y - g / 2, g, g), 5, 5); F.Schreibe(d, Spr.Roh(b), x, y, g * (g < 15 ? .72 : .62), bunt ? F.Dunkel : s ? F.Text : buchText); }
    // Mehr Tasten als Platz: Der Streifen oben zeigt das ganze Keyboard, hell ist der Ausschnitt darunter
    static readonly Brush streifen = F.B("#1E3042"), hell = F.B("#8FA5B8");
    void Ueberblick(DrawingContext d, double w) { double von = Ton.Weiss(Ton.GanzVon), alle = Ton.Weiss(Ton.GanzBis) - von + 1, x = Math.Max(0, (Ton.Links - von) / alle * w); d.DrawRectangle(streifen, null, new Rect(0, 0, w, 7)); d.DrawRoundedRectangle(hell, null, new Rect(x, 1, Math.Min(w - x, Ton.WeisseTasten / alle * w), 5), 2.5, 2.5); }
}

partial class Fall {
    // Noten, die nicht auf die gezeigte Klaviatur passen, laufen als schmaler Strich am Rand mit
    void Daneben(DrawingContext d, Note n, double w, double unten, double hoch) { d.DrawRoundedRectangle(F.Zart(F.Hand(n.Hand), .55), null, new Rect(n.M < Ton.Von ? 1 : w - 6, unten - hoch, 5, hoch), 2.5, 2.5); }
}
}
