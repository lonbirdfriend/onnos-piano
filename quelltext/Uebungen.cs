// Übungen: kurze Notenschrift als Text, erzeugte Stücke für Blattspiel und Rhythmus, lange Fassungen, Begleitband
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Klavier {
static class Uebung {
    public static readonly Random Zufall = new Random();
    // Schreibweise: "c4(1) d e:2 | -:1 c+e+g:4". Ziffer = Oktave (gilt weiter), Klammer = Finger, Doppelpunkt = Länge in Vierteln (sonst 1), Strich = Pause
    static readonly Regex zeichen = new Regex(@"^(-|[a-h][a-z]*\d?(?:\+[a-h][a-z]*\d?)*)(?:\((\d)\))?(?::([\d.]+))?$");
    public static List<Note> N(char hand, string text, double ab = 0) {
        var l = new List<Note>(); int okt = 4; double b = ab; foreach (var t in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) {
            if (t == "|") continue; var m = zeichen.Match(t); if (!m.Success) throw new Exception("Übung: " + t); double len = m.Groups[3].Success ? double.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture) : 1;
            if (m.Groups[1].Value != "-") foreach (var x in m.Groups[1].Value.Split('+')) { var s = x; if (char.IsDigit(s[s.Length - 1])) { okt = s[s.Length - 1] - '0'; s = s.Substring(0, s.Length - 1); } int p = new[] { 9, 10, 0, 2, 4, 5, 7, 11 }[s[0] - 'a'], sch = s == "b" ? 1 : 2; if (s.EndsWith("is")) { p++; sch = 3; } else if (s.Length > 1) { p--; sch = 1; } l.Add(new Note { B = b, L = len, M = 12 * (okt + 1) + p, Hand = hand, V = 80, Schrift = sch, Finger = m.Groups[2].Success ? m.Groups[2].Value[0] - '0' : 0 }); } b += len; }
        return l; }
    public static Lied Stueck(string titel, double bpm, int z, int n, int vz, string rechts, string links) { var l = new List<Note>(); if (rechts != null) l.AddRange(N('r', rechts)); if (links != null) l.AddRange(N('l', links)); var tk = Werkstatt.Takte(rechts ?? links); double fehlt = z * 4.0 / n - tk[0]; if (tk.Count > 1 && fehlt > .002) foreach (var x in l) x.B += fehlt; return Lied.Baue(titel, bpm, z, n, vz, l); }

    // ---------- Rhythmus ----------
    static readonly string[][] zellen = { new[] { "1 1", "2", "1 1" }, new[] { "1 1", "2", "1 -1", "-1 1" }, new[] { ".5 .5 1", "1 .5 .5", ".5 .5 .5 .5", "1 1" }, new[] { "1.5 .5", ".5 .5 1", "1.5 .5", "1 -.5 .5" }, new[] { ".5 1 .5", ".25 .25 .5 1", "-.5 .5 1", ".5 1 .5", "1 .25 .25 .5" }, new[] { ".25 .25 .25 .25 1", "1 .25 .25 .25 .25", ".5 .25 .25 1", "1 .5 .25 .25", ".25 .25 .5 1", ".5 .5 1" } }; // je zwei Schläge
    public static Lied Rhythmus(int stufe) {
        if (stufe == 6) { var s8 = new List<Note>(); double x8 = 0; string[] drei8 = { "1.5", "1 .5", ".5 .5 .5", "1 .5", ".5 .5 .5" }; for (int t = 0; t < 4; t++) for (int h = 0; h < 2; h++) { if (t == 3) { if (h == 0) { s8.Add(R(x8, 3)); x8 += 3; } continue; } foreach (var w in drei8[Zufall.Next(5)].Split(' ')) { double d = double.Parse(w, System.Globalization.CultureInfo.InvariantCulture); s8.Add(R(x8, d)); x8 += d; } } return Lied.Baue("Rhythmus", 76, 6, 8, 0, s8); }
        var l = new List<Note>(); double b = 0; bool drei = stufe == 1 && Zufall.Next(2) == 0; int takt = drei ? 3 : 4; for (int t = 0; t < 4; t++) {
            if (t == 3 || stufe == 0 && t == 1 && Zufall.Next(2) == 0) { l.Add(R(b, t == 3 && !drei ? 4 : takt)); b += takt; continue; }
            for (int i = 0; i < takt; i += 2) { var c = i + 2 > takt ? "1" : zellen[stufe][Zufall.Next(zellen[stufe].Length)]; foreach (var w in c.Split(' ')) { double d = double.Parse(w, System.Globalization.CultureInfo.InvariantCulture); if (d > 0) l.Add(R(b, d)); b += Math.Abs(d); } } }
        if (l[0].B > 0) l.Insert(0, R(0, l[0].B)); return Lied.Baue("Rhythmus", stufe < 3 ? 80 : stufe == 5 ? 60 : 72, takt, 4, 0, l); }
    static Note R(double b, double d) { return new Note { B = b, L = d, M = 71, Hand = 'r', V = 80 }; }
    public static Lied RhythmusAus(string werte, int takt, double bpm) { var l = new List<Note>(); double b = 0; foreach (var w in werte.Split(' ')) { double d = double.Parse(w, System.Globalization.CultureInfo.InvariantCulture); if (d > 0) l.Add(R(b, d)); b += Math.Abs(d); } return Lied.Baue("Rhythmus", bpm, takt, 4, 0, l); }

    // ---------- Blattspiel: jedes Mal eine neue kleine Melodie ----------
    static readonly int[] dur = { 0, 2, 4, 5, 7 }, moll = { 0, 2, 3, 5, 7 };
    public static Lied Blatt(int stufe) {
        int takt = stufe >= 3 && Zufall.Next(2) == 0 ? 3 : 4, art = stufe == 3 ? 1 : stufe == 4 ? Zufall.Next(2) + 2 : stufe == 5 ? Zufall.Next(2) : 0; // Lage: C, G, F, a-Moll
        int[] grund = { 60, 67, 65, 69 }; int vz = new[] { 0, 1, -1, 0 }[art], ton = grund[art]; var reihe = art == 3 ? moll : dur; var l = new List<Note>(); int p = Zufall.Next(3) == 0 ? 2 : 0; double b = 0; string[][] formen = takt == 4 ? new[] { new[] { "1 1 1 1", "2 1 1", "1 1 2", "2 2" }, new[] { ".5 .5 1 1 1", "1 1 .5 .5 1", "1 1 1 1", "2 .5 .5 1" }, new[] { "1.5 .5 1 1", "1 1 1.5 .5", "2 1 1", ".5 .5 1 2" } } : new[] { new[] { "1 1 1", "2 1" }, new[] { "1 .5 .5 1", "1 1 1", "2 .5 .5" }, new[] { "1.5 .5 1", "2 1", "1 1 1" } };
        int f = stufe < 2 ? 0 : stufe <= 3 ? 1 : stufe == 4 ? 2 : 0; for (int t = 0; t < 4; t++) {
            char hand = stufe == 1 || stufe == 2 && t % 2 == 1 ? 'l' : 'r'; int tief = hand == 'l' ? ton - 12 : ton; var werte = t == 3 ? (takt == 4 ? "1 1 2" : "1 2").Split(' ') : formen[f][Zufall.Next(formen[f].Length)].Split(' ');
            for (int i = 0; i < werte.Length; i++) { double d = double.Parse(werte[i], System.Globalization.CultureInfo.InvariantCulture); bool letzte = t == 3 && i == werte.Length - 1; if (letzte) p = 0; else if (t == 3 && i == werte.Length - 2) p = 1; else if (l.Count > 0) { int s = Zufall.Next(10); int w = stufe <= 1 || s < 6 ? 1 : s < 9 ? 2 : stufe >= 4 ? 4 : 1; if (Zufall.Next(2) == 0) w = -w; if (p + w < 0 || p + w > 4) w = -w; if (p + w < 0 || p + w > 4) w = p > 2 ? -1 : 1; p += w; }
                l.Add(new Note { B = b, L = d, M = tief + reihe[p], Hand = hand, V = 80 }); b += d; }
            if (stufe == 5) { int m = ton - 12 + (t == 3 ? 0 : t == 1 ? 7 : t == 2 ? 5 : 0); if (m > 60) m -= 12; l.Add(new Note { B = t * takt, L = takt, M = m, Hand = 'l', V = 70 }); } }
        return Lied.Baue("Blattspiel", stufe < 3 ? 76 : 84, takt, 4, vz, l); }

    // ---------- Aufwärmen und Tonleitern ----------
    static readonly string[] aufwaermen = { "c4(1) d(2) e(3) f(4) | g(5) f(4) e(3) d(2) | c(1) e(3) d(2) f(4) | e(3) g(5) c(1):2", "c4(1) e(3) d(2) f(4) | e(3) g(5) f(4) d(2) | g(5) e(3) f(4) d(2) | e(3) c(1) c(1):2", "c4(1) c(1) d(2) d(2) | e(3) e(3) f(4) f(4) | g(5) g(5) f(4) f(4) | e(3) d(2) c(1):2", "g4(5) f(4) e(3) d(2) | c(1) g(5) c(1) g(5) | e(3) c(1) f(4) d(2) | g(5) h3(1) c4(2):2" };
    public static Lied Aufwaermen() { var t = aufwaermen[Zufall.Next(aufwaermen.Length)]; var l = N('r', t); var li = N('l', t); foreach (var n in li) { n.B += 16; n.M -= 12; n.Finger = n.Finger == 0 ? 0 : 6 - n.Finger; } l.AddRange(li); return Lied.Baue("Aufwärmen", 92, 4, 4, 0, l); }
    public class Leiter { public string Name, Info; public int Ton, Vz; public int[] Schritte; public string R = "12312345", L = "54321321"; }
    static readonly int[] durLeiter = { 0, 2, 4, 5, 7, 9, 11, 12 }, mollLeiter = { 0, 2, 3, 5, 7, 8, 10, 12 };
    public static readonly Leiter[] Leitern = { new Leiter { Name = "C-Dur", Info = "Nur weiße Tasten", Ton = 60, Schritte = durLeiter }, new Leiter { Name = "G-Dur", Info = "Mit Fis", Ton = 67, Vz = 1, Schritte = durLeiter }, new Leiter { Name = "F-Dur", Info = "Mit B, anderer Fingersatz", Ton = 65, Vz = -1, Schritte = durLeiter, R = "12341234" }, new Leiter { Name = "D-Dur", Info = "Mit Fis und Cis", Ton = 62, Vz = 2, Schritte = durLeiter }, new Leiter { Name = "B-Dur", Info = "Mit B und Es, Finger 2 fängt an", Ton = 58, Vz = -2, Schritte = durLeiter, R = "21231234", L = "32143213" }, new Leiter { Name = "a-Moll", Info = "Die traurige Schwester von C-Dur", Ton = 57, Schritte = mollLeiter }, new Leiter { Name = "d-Moll", Info = "Mit B", Ton = 62, Vz = -1, Schritte = mollLeiter }, new Leiter { Name = "e-Moll", Info = "Mit Fis", Ton = 64, Vz = 1, Schritte = mollLeiter }, new Leiter { Name = "g-Moll", Info = "Mit B und Es", Ton = 67, Vz = -2, Schritte = mollLeiter } };
    public static Lied Tonleiter(Leiter t) { var l = new List<Note>(); for (int i = 0; i < 15; i++) { int s = i < 8 ? i : 14 - i; double d = i == 14 ? 2 : 1; l.Add(new Note { B = i, L = d, M = t.Ton + t.Schritte[s], Hand = 'r', V = 80, Finger = t.R[s] - '0' }); l.Add(new Note { B = i, L = d, M = t.Ton - 12 + t.Schritte[s], Hand = 'l', V = 76, Finger = t.L[s] - '0' }); } return Lied.Baue("Tonleiter " + t.Name, 84, 4, 4, t.Vz, l); }

    // ---------- Akkorde ----------
    public static int[] Akkord(string name) { int p = new[] { 9, 10, 0, 2, 4, 5, 7, 11 }[char.ToLower(name[0]) - 'a']; if (name.StartsWith("Fis")) p = 6; int w = 48 + p < 55 ? 60 + p : 48 + p; bool m = name.EndsWith("m") || name.EndsWith("m7"); var l = new List<int> { w, w + (m ? 3 : 4), w + 7 }; if (name.EndsWith("7")) l.Add(w + 10); return l.ToArray(); }

    // ---------- Begleitband zum Drüberspielen ----------
    public class Stil { public string Name, Info; public double Bpm; public string[] Akkorde; public int[] Skala; public int Flaeche, Bass = 33; public string Kick, Snare, Hut; public bool Nachschlag; }
    static readonly int[] fuenf = { 0, 2, 4, 7, 9 };
    // Schlagzeug: 16 Felder je Takt
    public static readonly Stil[] Stile = {
        new Stil { Name = "Pop", Info = "C, G, Am, F", Bpm = 100, Akkorde = new[] { "C", "G", "Am", "F" }, Skala = fuenf, Flaeche = 4, Kick = "x.....x.x.......", Snare = "....x.......x...", Hut = "x.x.x.x.x.x.x.x." },
        new Stil { Name = "Ballade", Info = "Ruhig und ein bisschen traurig", Bpm = 72, Akkorde = new[] { "Am", "F", "C", "G" }, Skala = fuenf, Flaeche = 48, Kick = "x.........x.....", Snare = "........x.......", Hut = "x...x...x...x..." },
        new Stil { Name = "Rock", Info = "Laut und geradeaus", Bpm = 124, Akkorde = new[] { "Am", "Am", "F", "G" }, Skala = fuenf, Flaeche = 29, Bass = 34, Kick = "x.x.....x.x.....", Snare = "....x.......x...", Hut = "x.x.x.x.x.x.x.x." },
        new Stil { Name = "Blues", Info = "Zwölf Takte, schwarze Tasten erlaubt", Bpm = 104, Akkorde = new[] { "C7", "C7", "C7", "C7", "F7", "F7", "C7", "C7", "G7", "F7", "C7", "G7" }, Skala = new[] { 0, 3, 5, 6, 7, 10 }, Flaeche = 17, Bass = 32, Kick = "x.......x.......", Snare = "....x.......x...", Hut = "x..xx..xx..xx..x" },
        new Stil { Name = "Reggae", Info = "Sonne, Strand, viel Platz", Bpm = 78, Akkorde = new[] { "C", "F", "G", "F" }, Skala = fuenf, Flaeche = 16, Kick = "........x.......", Snare = "........x.......", Hut = "x.x.x.x.x.x.x.x.", Nachschlag = true },
        new Stil { Name = "Weltraum", Info = "Schwebend, ohne Schlagzeug", Bpm = 60, Akkorde = new[] { "Dm", "Am", "C", "G" }, Skala = fuenf, Flaeche = 89, Bass = 38, Kick = "", Snare = "", Hut = "" } };
    public static Lied Begleitung(Stil s) {
        var l = new List<Note>(); for (int t = 0; t < s.Akkorde.Length; t++) { double b = t * 4; var a = Akkord(s.Akkorde[t]); int bass = a[0] % 12 + 36; if (bass > 45) bass -= 12;
            if (s.Nachschlag) for (int i = 0; i < 4; i++) foreach (int m in a) l.Add(X(10, b + i + .5, .3, m, 95)); else foreach (int m in a) l.Add(X(10, b, 4, m, s.Flaeche == 29 ? 62 : 88));
            foreach (var x in s.Kick == "" ? new[] { new[] { 0, 4.0 } } : s.Nachschlag ? new[] { new[] { 0, 1.4 }, new[] { 1.5, .5 }, new[] { 2, 1.8 } } : new[] { new[] { 0, 1.4 }, new[] { 1.5, .5 }, new[] { 2, 1.0 }, new[] { 3, .9 } }) l.Add(X(11, b + x[0], x[1], bass + (x[0] == 3 ? 7 : 0), 112));
            Schlag(l, s.Kick, b, 36, 115); Schlag(l, s.Snare, b, 38, 100); Schlag(l, s.Hut, b, 42, 70); } l.Add(X(10, s.Akkorde.Length * 4 - .1, .1, 1, 1)); // hält die Länge der Schleife genau auf ganzen Takten
        var k = Lied.Baue(s.Name, s.Bpm, 4, 4, 0, l); k.Klaenge[10] = s.Flaeche; k.Klaenge[11] = s.Bass; k.Klaenge[9] = 0; return k; }
    static void Schlag(List<Note> l, string muster, double b, int ton, int v) { for (int i = 0; i < muster.Length; i++) if (muster[i] == 'x') l.Add(X(9, b + i * .25, .1, ton, i % 4 == 0 ? v : v * 4 / 5)); }
    static Note X(int kanal, double b, double d, int m, int v) { return new Note { Band = kanal, Hand = 'x', B = b, L = d, M = m, V = v }; }

    // ---------- Lange Fassung: Vorspiel, mehrere Strophen mit wachsender linker Hand, Zwischenspiel, Schluss ----------
    public static Lied Lang(Lied kurz) {
        var r = kurz.Noten.Where(n => n.Hand == 'r').ToList(); var li = kurz.Noten.Where(n => n.Hand == 'l').GroupBy(n => Math.Round(n.B * 24)).OrderBy(g => g.Key).Select(g => g.OrderBy(n => n.M).ToList()).ToList(); if (r.Count == 0 || li.Count < 4 || kurz.MitBand || li.Count(g => g.Count == 3) < li.Count * .8 || kurz.Ende > 75) return null;
        int z = kurz.Takte[0].Zaehler, ne = kurz.Takte[0].Nenner; double schlag = 4.0 / ne, takt = z * schlag, a = kurz.Takte[0].L < takt - .01 ? kurz.Takte[0].B + kurz.Takte[0].L : kurz.Takte[0].B, ende = kurz.Noten.Max(n => n.B + n.L); int takte = (int)Math.Ceiling((ende - a) / takt - .05); double lang = takte * takt, proViertel = kurz.Schlag / schlag, bpm = 60 / proViertel;
        int strophen = Math.Max(3, Math.Min(5, (int)Math.Ceiling((90 / proViertel - 5 * takt) / lang))); var l = new List<Note>(); double b = 0; bool drei = z % 3 == 0; var erster = li[0].Select(n => n.M).ToList(); int[] arten = { 0, 1, 2, 1, 2 };
        for (int i = 0; i < 2; i++) { Muster(l, erster, b, takt, 1, z, schlag, bpm); b += takt; } Rhythmusgruppe(l, erster, 0, 2 * takt, z, schlag, false, false);
        for (int s = 0; s < strophen; s++) { bool letzte = s == strophen - 1; if (letzte) { foreach (var g in li.Where(g => g[0].B >= a + lang - 2 * takt - .01)) { double x = b + g[0].B - (a + lang - 2 * takt), d = Bis(li, g, a + lang) - g[0].B; var p = g.Select(n => n.M).ToList(); Muster(l, p, x, d, 1, z, schlag, bpm); Rhythmusgruppe(l, p, x, d, z, schlag, true, false); } b += 2 * takt; }
            foreach (var g in li) { double x = b + g[0].B - a, d = Bis(li, g, a + lang) - g[0].B; var p = g.Select(n => n.M).ToList(); Muster(l, p, x, d, arten[s], z, schlag, bpm); Rhythmusgruppe(l, p, x, d, z, schlag, s > 0, letzte); }
            foreach (var n in r) { double x = b + n.B - a; if (x < 0) continue; double auf = a - r.Min(q => q.B), platz = a + lang - auf - n.B; /* der Schlusston lässt dem Auftakt der nächsten Strophe Platz */ l.Add(new Note { B = x, L = !letzte && auf > .01 && platz > .1 ? Math.Min(n.L, platz) : n.L, M = n.M, Hand = 'r', V = 88, Schrift = n.Schrift, Finger = n.Finger }); if (letzte && n.L > .9 && Math.Abs((n.B - a) / takt - Math.Round((n.B - a) / takt)) < .01) { var g = li.LastOrDefault(q => q[0].B <= n.B + .01) ?? li[0]; var c = Enumerable.Range(3, 7).Select(q => n.M - q).Where(q => q >= 59 && g.Any(m => m.M % 12 == q % 12)).ToList(); if (c.Count > 0) l.Add(new Note { B = x, L = n.L, M = c[0], Hand = 'r', V = 70 }); } } // letzte Strophe zweistimmig
            b += lang; }
        // Schlussakkord auf dem letzten Klang des Lieds
        var sch = li.Last().Select(n => n.M).ToList(); foreach (int m in sch) l.Add(new Note { B = b, L = takt, M = m, Hand = 'l', V = 76 }); int top = r.Last().M; foreach (int m in new[] { top, sch.Select(q => q % 12).Select(q => Enumerable.Range(3, 10).Select(e => top - e).FirstOrDefault(e => (e % 12 + 12) % 12 == q)).Where(q => q >= 59).DefaultIfEmpty(top).Max() }.Distinct()) l.Add(new Note { B = b, L = takt, M = m, Hand = 'r', V = 80 }); Rhythmusgruppe(l, sch, b, takt, 1, takt, true, true);
        var neu = Lied.Baue(kurz.Titel, bpm, z, ne, kurz.Takte[0].Vz, l); neu.Datei = kurz.Datei; neu.Klaenge[10] = 48; neu.Klaenge[11] = 32; neu.Klaenge[9] = 0; return neu; }
    static double Bis(List<List<Note>> li, List<Note> g, double ende) { int i = li.IndexOf(g); return i + 1 < li.Count ? li[i + 1][0].B : ende; }
    static void Muster(List<Note> l, List<int> p, double b, double d, int art, int z, double schlag, double bpm) {
        Action<double, double, int> t = (x, len, m) => l.Add(new Note { B = x, L = len, M = m, Hand = 'l', V = 66 }); if (p.Count != 3 || art == 0) { foreach (int m in p) t(b, d, m); return; }
        if (art == 1) { int i = 0; for (double x = 0; x < d - .01; x += schlag, i++) { double len = Math.Min(schlag, d - x); if (i % (z % 3 == 0 ? 3 : 2) == 0) t(b + x, len, p[0]); else { t(b + x, len, p[1]); t(b + x, len, p[2]); } } return; }
        double s = bpm > 112 ? schlag : schlag / 2; int[] folge = z % 3 == 0 ? s == schlag ? new[] { 0, 1, 2 } : new[] { 0, 1, 2, 1, 2, 1 } : new[] { 0, 2, 1, 2 }; int k = 0; for (double x = 0; x < d - .01; x += s) t(b + x, Math.Min(s, d - x), p[folge[k++ % folge.Length]]); }
    static void Rhythmusgruppe(List<Note> l, List<int> p, double b, double d, int z, double schlag, bool bass, bool streicher) {
        int grund = p.FirstOrDefault(m => p.Any(x => (x - m + 120) % 12 == 7) && p.Any(x => { int q = (x - m + 120) % 12; return q == 3 || q == 4; })); if (grund == 0) grund = p[0]; int tief = grund % 12 + 36; int i = 0; for (double x = 0; x < d - .01; x += schlag, i++) { bool eins = i % (z % 3 == 0 ? 3 : 2) == 0; l.Add(X(9, b + x, .1, eins ? 36 : z % 3 == 0 ? 42 : 37, eins ? 70 : 52)); if (bass && eins) l.Add(X(11, b + x, Math.Min(d - x, schlag * (z % 3 == 0 ? 2.8 : 1.8)), i % 4 == 2 && z % 3 != 0 ? tief + 7 > 45 ? tief - 5 : tief + 7 : tief, 95)); }
        if (streicher) foreach (int m in p) l.Add(X(10, b, d, m + 12, 60)); }
}
}
