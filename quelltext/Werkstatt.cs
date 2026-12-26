// Lieder und Lektionen aus Textdateien
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
static class Werkstatt {
    static double Z(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
    // Summe der Notenwerte je Takt, wie sie zwischen den Strichen stehen
    public static List<double> Takte(string text) { var l = new List<double>(); double s = 0; foreach (var t in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { if (t == "|") { l.Add(s); s = 0; continue; } int i = t.LastIndexOf(':'); s += i > 0 ? Z(t.Substring(i + 1)) : 1; } if (s > 0) l.Add(s); return l; }
    public static void TaktePruefen(string wer, string r, string l, double lang, List<string> klagen) {
        List<double> a = null, b = null; foreach (var h in new[] { "rechts", "links" }) { var x = h == "rechts" ? r : l; if (string.IsNullOrWhiteSpace(x)) continue; try { Uebung.N('r', x); } catch (Exception e) { klagen.Add(wer + " " + h + ": " + e.Message); return; } var t = Takte(x); if (h == "rechts") a = t; else b = t; for (int i = 0; i < t.Count; i++) if (Math.Abs(t[i] - lang) > .002 && !(i == 0 && t[i] < lang) && !(i == t.Count - 1 && t[i] < lang)) klagen.Add(wer + " " + h + ", Takt " + (i + 1) + ": " + t[i].ToString(CultureInfo.InvariantCulture) + " statt " + lang.ToString(CultureInfo.InvariantCulture) + " Schläge"); }
        if (a != null && b != null && (a.Count != b.Count || Math.Abs(a.Sum() - b.Sum()) > .002)) klagen.Add(wer + ": rechts " + a.Count + " Takte (" + a.Sum() + " Schläge), links " + b.Count + " Takte (" + b.Sum() + ")"); }
#if PROBE
    static void Vlq(List<byte> o, int n) { var t = new Stack<byte>(); t.Push((byte)(n & 127)); while ((n >>= 7) > 0) t.Push((byte)(n & 127 | 128)); o.AddRange(t); }
    static void Spur(List<byte> aus, List<byte> s) { aus.AddRange(Encoding.ASCII.GetBytes("MTrk")); s.AddRange(new byte[] { 0, 255, 47, 0 }); for (int i = 3; i >= 0; i--) aus.Add((byte)(s.Count >> i * 8)); aus.AddRange(s); }
    // --lied lied.txt ziel.mid: macht aus dem Text eine MIDI-Datei, Beanstandungen in ziel.mid.txt
    public static int Lied_(string quelle, string ziel) {
        var klagen = new List<string>(); string titel = "", r = "", l = "", quell = "", ordner = ""; double bpm = 90; int z = 4, n = 4, vz = 0, moll = 0; var tempi = new List<double[]>(); int nr = 0;
        foreach (var roh in File.ReadAllLines(quelle, Encoding.UTF8)) { nr++; var s = roh.Trim(); if (s == "" || s.StartsWith("#")) continue; int i = s.IndexOf('|'); if (i < 0) { klagen.Add("Zeile " + nr + " nicht verstanden"); continue; } var k = s.Substring(0, i).Trim(); var w = s.Substring(i + 1).Trim(); try { switch (k) { case "titel": titel = w; break; case "ordner": ordner = w; break; case "quelle": quell = w; break; case "bpm": bpm = Z(w); break; case "takt": { var t = w.Split('/'); z = int.Parse(t[0]); n = int.Parse(t[1]); break; } case "vz": vz = int.Parse(w); break; case "moll": moll = 1; break; case "tempo": { var t = w.Split(' '); tempi.Add(new[] { Z(t[0]), Z(t[1]) }); break; } case "r": r += (r == "" || r.EndsWith("|") || w.StartsWith("|") ? " " : " | ") + w; break; case "l": l += (l == "" || l.EndsWith("|") || w.StartsWith("|") ? " " : " | ") + w; break; case "stufe": case "text": break; default: klagen.Add("Zeile " + nr + ": unbekannt " + k); break; } } catch (Exception e) { klagen.Add("Zeile " + nr + ": " + e.Message); } }
        r = r.Trim(); l = l.Trim(); double lang = z * 4.0 / n; TaktePruefen(titel, r, l, lang, klagen); if (titel == "") klagen.Add("titel fehlt"); if (quell == "") klagen.Add("quelle fehlt"); if (r == "") klagen.Add("rechte Hand fehlt");
        List<Note> nr1 = new List<Note>(), nl = new List<Note>(); try { nr1 = Uebung.N('r', r); if (l != "") nl = Uebung.N('l', l); } catch (Exception e) { klagen.Add(e.Message); File.WriteAllText(ziel + ".txt", string.Join("\r\n", klagen.ToArray()), Encoding.UTF8); return 2; }
        foreach (var h in new[] { nr1, nl }) foreach (var g in h.GroupBy(x => x.B)) { int hoch = g.Max(x => x.M), tief = g.Min(x => x.M); if (hoch - tief > 12) klagen.Add("Schlag " + g.Key + ": Griff größer als eine Oktave"); if (tief < 36 || hoch > 84) klagen.Add("Schlag " + g.Key + ": Ton außerhalb der 49 Tasten (C2 bis C6)"); }
        double auft = 0; var tk = Takte(r); if (tk.Count > 1 && tk[0] < lang - .002) auft = lang - tk[0]; // Auftakt: Pause davor, damit die Taktstriche stimmen
        var aus = new List<byte>(Encoding.ASCII.GetBytes("MThd")); aus.AddRange(new byte[] { 0, 0, 0, 6, 0, 1, 0, (byte)(nl.Count > 0 ? 3 : 2), 1, 224 }); var sp = new List<byte>(); var na = Encoding.UTF8.GetBytes(titel); sp.AddRange(new byte[] { 0, 255, 3 }); Vlq(sp, na.Length); sp.AddRange(na); sp.AddRange(new byte[] { 0, 255, 1, 4, 79, 78, 78, 79 }); sp.AddRange(new byte[] { 0, 255, 0x58, 4, (byte)z, (byte)Math.Round(Math.Log(n, 2)), 24, 8, 0, 255, 0x59, 2, (byte)(sbyte)vz, (byte)moll }); int vor = 0; tempi.Insert(0, new[] { 0, bpm }); foreach (var t in tempi) { int tick = (int)Math.Round((t[0] == 0 ? 0 : t[0] + auft) * 480), us = (int)(6e7 / t[1]); Vlq(sp, tick - vor); vor = tick; sp.AddRange(new byte[] { 255, 0x51, 3, (byte)(us >> 16), (byte)(us >> 8), (byte)us }); } Spur(aus, sp);
        foreach (var h in new[] { nr1, nl }) { if (h.Count == 0) continue; bool re = h == nr1; var ev = new List<int[]>(); foreach (var x in h) { double im = (x.B + auft) % lang; int v = (re ? 84 : 66) + (im < .01 ? 8 : Math.Abs(im % 1) < .01 ? 2 : -4); ev.Add(new[] { (int)Math.Round((x.B + auft) * 480), 1, x.M, v }); ev.Add(new[] { (int)Math.Round((x.B + auft + x.L) * 480) - 8, 0, x.M, x.Schrift + 4 * x.Finger }); } sp = new List<byte>(); vor = 0; foreach (var e in ev.OrderBy(x => x[0]).ThenBy(x => x[1])) { Vlq(sp, e[0] - vor); vor = e[0]; sp.AddRange(new byte[] { (byte)((e[1] == 1 ? 0x90 : 0x80) | (re ? 0 : 1)), (byte)e[2], (byte)e[3] }); } Spur(aus, sp); }
        File.WriteAllBytes(ziel, aus.ToArray()); try { var x = Lied.Lade(ziel); if (nl.Count > 0 && (x.Noten.Count(y => y.Hand == 'r') != nr1.Count)) klagen.Add("Hände werden beim Laden vertauscht oder vermischt (liegt links im Schnitt höher als rechts?)"); if (klagen.Count == 0) klagen.Add("OK, " + tk.Count + " Takte, " + (int)x.Ende + " Sekunden, " + x.Noten.Count + " Noten"); } catch (Exception e) { klagen.Add("Laden: " + e.Message); }
        File.WriteAllText(ziel + ".txt", string.Join("\r\n", klagen.ToArray()), Encoding.UTF8); return klagen[0].StartsWith("OK") ? 0 : 2;
    }
#endif
}
partial class Fenster {
    // Weitere Lektionen aus daten/lektionen/*.txt
    static List<Lek> LiesLektionen(string datei, List<string> klagen) { Func<string, string> roh_ = t => Spr.En && datei.StartsWith("daten/en/") ? Spr.Roh(t) : t; // schon Englisches nicht nachschlagen
        var alle = new List<Lek>(); Lek k = null; var schritte = new List<Schr>(); Schr s = null; int nr = 0; Action<string> klag = t => { if (klagen != null) klagen.Add(Path.GetFileName(datei) + " Zeile " + nr + (k == null ? "" : " (" + k.Id + ")") + ": " + t); }; Action zu = () => { if (k == null) return; k.S = schritte.ToArray(); if (k.S.Length > 0) alle.Add(k); else klag("Lektion ohne Schritte"); schritte = new List<Schr>(); s = null; };
        Func<string, int[]> zahlen = w => w.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        foreach (var roh in File.ReadAllLines(datei, Encoding.UTF8)) {
            nr++; var z = roh.Trim(); if (z == "" || z.StartsWith("#")) continue; int i = z.IndexOf('|'); if (i < 0) { klag("nicht verstanden"); continue; } var a = z.Substring(0, i).Trim(); var w = z.Substring(i + 1).Trim();
            try {
                if (a == "lektion") { zu(); var t = w.Split('|'); k = new Lek { Id = t[0].Trim(), Stufe = int.Parse(t[1]), Titel = roh_(t[2].Trim()), Info = roh_(t[3].Trim()) }; continue; } if (k == null) { klag("Zeile gehört zu keiner Lektion"); continue; }
                if (a == "schritt") { int j = w.IndexOf('|'); s = new Schr { Art = w.Substring(0, j).Trim(), Text = roh_(w.Substring(j + 1).Trim()) }; schritte.Add(s); continue; } if (s == null) { klag("Zeile gehört zu keinem Schritt"); continue; }
                switch (a) { case "r": s.R = (s.R == null ? "" : s.R + (s.R.EndsWith("|") ? " " : " | ")) + w; break; case "l": s.L = (s.L == null ? "" : s.L + (s.L.EndsWith("|") ? " " : " | ")) + w; break; case "werte": s.R = w; break; case "ziel": s.Ziel = zahlen(w); break; case "finger": s.Finger = zahlen(w); break; case "name": s.Name = roh_(w); break; case "namen": s.Namen = w.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); break; case "band": s.Band = w; break; case "zeichen": s.Zeichen = w; break; case "ohne": s.OhneNamen = w == "namen"; break; case "anzahl": s.Anzahl = int.Parse(w); break; case "takt": { var t = w.Split('/'); s.Z = int.Parse(t[0]); if (t.Length > 1) s.N = int.Parse(t[1]); break; } case "vz": s.Vz = int.Parse(w); break; case "bpm": s.Bpm = double.Parse(w, CultureInfo.InvariantCulture); break; default: klag("unbekannt " + a); break; }
            } catch (Exception e) { klag(e.GetType().Name == "IndexOutOfRangeException" ? "Es fehlen Angaben" : e.Message); }
        }
        zu(); if (klagen != null) foreach (var l in alle) PruefeLektion(l, klagen); return alle;
    }
    static void PruefeLektion(Lek l, List<string> klagen) {
        string wer = l.Id; if (l.Stufe < 1 || l.Stufe > 8) klagen.Add(wer + ": Stufe 1 bis 8"); if (l.Titel.Length > 28) klagen.Add(wer + ": Titel höchstens 28 Zeichen"); if (l.Info.Length > 40) klagen.Add(wer + ": Info höchstens 40 Zeichen"); int n = 0;
        foreach (var s in l.S) { n++; var w = wer + " Schritt " + n; if (s.Text.Length > 260) klagen.Add(w + ": Text höchstens 260 Zeichen"); PruefeNamen(s, w, klagen); switch (s.Art) {
            case "stueck": if (s.R == null && s.L == null) klagen.Add(w + ": r oder l fehlt"); else Werkstatt.TaktePruefen(w, s.R, s.L, s.Z * 4.0 / s.N, klagen); try { foreach (var x in Uebung.N('r', s.R ?? "").Concat(Uebung.N('l', s.L ?? ""))) if (x.M < 36 || x.M > 84) klagen.Add(w + ": Ton außerhalb der 49 Tasten"); Vortrag.Mit(Uebung.Stueck(l.Titel, s.Bpm, s.Z, s.N, s.Vz, s.R, s.L), s.Zeichen, klagen, w); } catch (Exception) { } break;
            case "rhythmus": if (s.R == null) { klagen.Add(w + ": werte fehlt"); break; } double summe = s.R.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Sum(x => Math.Abs(double.Parse(x, CultureInfo.InvariantCulture))); if (Math.Abs(summe / s.Z - Math.Round(summe / s.Z)) > .001) klagen.Add(w + ": " + summe + " Schläge gehen nicht in " + s.Z + "er-Takten auf"); break;
            case "folge": case "akkord": case "egal": case "legato": case "staccato": case "lauter": case "leiser": case "noten": if (s.Ziel == null) { klagen.Add(w + ": ziel fehlt"); break; } if (s.Ziel.Any(x => x < 36 || x > 84)) klagen.Add(w + ": Ton außerhalb der 49 Tasten"); if (s.Finger != null && s.Finger.Length != s.Ziel.Length) klagen.Add(w + ": finger und ziel verschieden lang"); if (s.Art == "akkord" && (s.Name == null || s.Ziel.Length > 5)) klagen.Add(w + ": akkord braucht name und höchstens 5 Töne"); if (s.Art == "noten" && s.Anzahl < 3) klagen.Add(w + ": anzahl fehlt"); if (s.Art == "folge" && s.Ziel.Length > 16) klagen.Add(w + ": höchstens 16 Töne, sonst stueck nehmen"); break;
            case "schwarz": if (s.Anzahl < 3) klagen.Add(w + ": anzahl fehlt"); break; case "frei": PruefeFrei(s, w, klagen); break; case "konzert": break; default: klagen.Add(w + ": unbekannte Art " + s.Art); break; } } }
#if PROBE
    public static int LektionenPruefen(string datei, string ziel) { var k = new List<string>(); var l = LiesLektionen(datei, k); File.WriteAllText(ziel, k.Count == 0 ? "OK, " + l.Count + " Lektionen, " + l.Sum(x => x.S.Length) + " Schritte" : string.Join("\r\n", k.ToArray()), Encoding.UTF8); return k.Count == 0 ? 0 : 2; }
#endif
}
}
