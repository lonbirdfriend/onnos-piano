// Looper: bis zu sechs Spuren, die im Kreis laufen, dazu ein Begleit-Beat.
// Alle Zeiten sind in Viertelnoten gespeichert. So läuft alles im selben Takt und das Tempo lässt sich jederzeit ändern.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Klavier {
class LNote { public double T, D, Ab; public int M, V; } // Beginn, Dauer, frühestens abspielen ab, Taste, Anschlag
class LEr { public double T, Ab; public int Typ, A, B; }  // Regler (11) und Tonhöhenrad (14)
class Spur {
    public int Kanal; public Instrument Mit; public double Laut = 1; public bool Stumm;
    public List<LNote> Noten = new List<LNote>(); public List<LEr> Regler = new List<LEr>();
    internal int[] Karte; internal Dictionary<int, double> Klingt = new Dictionary<int, double>(); // Ton -> Ende
}

class Looper : IDisposable {
#if NETZ
    static void timeBeginPeriod(int ms) { } static void timeEndPeriod(int ms) { } // der Browser hat seinen eigenen Takt
#else
    [DllImport("winmm")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm")] static extern int timeEndPeriod(int ms);
#endif
    // Je Zeile ein Schlaginstrument (Nummer im General-MIDI-Schlagzeug), 16 Sechzehntel: X laut, x leise
    public static readonly KeyValuePair<string, string[]>[] Beats = {
        B("Pop", "36:X.......X.......", "38:....X.......X...", "42:x.x.x.x.x.x.x.x."),
        B("Rock", "36:X.....X.X.X.....", "38:....X.......X...", "46:x.......x.......", "42:..x.x.x...x.x.x."),
        B("Disco", "36:X...X...X...X...", "39:....X.......X...", "46:..x...x...x...x.", "42:x...x...x...x..."),
        B("Hip-Hop", "36:X..X......X.....", "38:....X.......X..x", "42:x.x.x.x.x.x.x.xx"),
        B("Reggaeton", "36:X...X...X...X...", "38:...X..X....X..X.", "42:x.x.x.x.x.x.x.x."),
        B("Samba", "36:X..xX..xX..xX..x", "70:XxxXxxXxXxxXxxXx", "76:X..X..X...X.X..."),
        B("Klick", "76:X...............", "77:....X...X...X...") };
    static KeyValuePair<string, string[]> B(string n, params string[] z) { return new KeyValuePair<string, string[]>(n, z); }

    public const int MaxSpuren = 6; const int ErsterKanal = 3; const double Takt = 4;
    readonly Klang k; readonly Thread faden; readonly object schloss = new object(); readonly Stopwatch uhr = Stopwatch.StartNew(); volatile bool ende;
    readonly List<Spur> spuren = new List<Spur>();
    double bpm = 100, ankerZeit, ankerPos, letzte, letzterBeat, taktNull, anfang, laenge; bool spielt; int pedal, vibrato, rad = 8192; // Stand der Regler, auch wenn nichts aufgenommen wird
    string beat, gemerkterBeat;
    Spur neu; bool begonnen; readonly Dictionary<int, LNote> offen = new Dictionary<int, LNote>();
    public bool TaktHilfe = true; public int Version { get; private set; } int angefasst, gesichert; public int Aenderung { get { return angefasst; } } public bool Geaendert { get { return angefasst != gesichert; } private set { if (value) angefasst++; else gesichert = angefasst; } } public void Gesichert(int bis) { lock (schloss) gesichert = Math.Max(gesichert, bis); } // zählt mit, damit eine Änderung während des Sicherns nicht untergeht

    public Looper(Klang k) { this.k = k; k.Mitschnitt = Merke; timeBeginPeriod(1); faden = new Thread(Lauf) { IsBackground = true, Priority = ThreadPriority.AboveNormal }; faden.Start(); }

    // ---------- Zustand für die Anzeige ----------
    double Pos { get { return ankerPos + (uhr.Elapsed.TotalSeconds - ankerZeit) * bpm / 60; } }
    public double Bpm { get { return bpm; } }
    public string Beat { get { return beat; } } public string BeatName { get { return beat ?? gemerkterBeat; } } // auch in der Pause
    public bool Spielt { get { return spielt; } }
    public bool NimmtAuf { get { return neu != null; } }
    public bool Wartet { get { return neu != null && laenge == 0 && !begonnen; } } // bereit, wartet auf den ersten Ton
    public bool Leer { get { return spuren.Count == 0; } }
    public bool Voll { get { return spuren.Count >= MaxSpuren; } }
    public double Laenge { get { return laenge; } }
    public int Takte { get { return Math.Max(1, (int)Math.Round(laenge / Takt)); } }
    public double Phase { get { lock (schloss) return laenge > 0 && spielt ? Mod(Pos - anfang, laenge) / laenge : 0; } }
    public double AufnahmeLaenge { get { lock (schloss) return begonnen && laenge == 0 ? Pos - anfang : 0; } }
    public List<Spur> Spuren { get { lock (schloss) { var l = spuren.ToList(); if (neu != null && !l.Contains(neu)) l.Add(neu); return l; } } }
    public bool IstNeu(Spur s) { return s == neu; }
    public List<LNote> Noten(Spur s) { lock (schloss) return s.Noten.ToList(); }
    static double Mod(double a, double b) { var x = a % b; return x < 0 ? x + b : x; }

    // ---------- Beat und Tempo ----------
    public void SetzeBeat(string b) {
        lock (schloss) { gemerkterBeat = null; if (b != null && Beats.All(x => x.Key != b)) b = null; if (beat == null) letzterBeat = Math.Max(letzterBeat, Pos); if (beat == null && b != null && !spielt && !begonnen) { taktNull = Pos + .1; } beat = b; } weck.Set();
    }
    public void SetzeTempo(double b) { lock (schloss) { if (double.IsNaN(b) || begonnen && laenge == 0 && beat == null) return; /* hier bestimmt die Aufnahme das Tempo */ double p = Pos; ankerPos = p; ankerZeit = uhr.Elapsed.TotalSeconds; bpm = Math.Max(50, Math.Min(180, b)); } }
    public void BeatLaut(double v) { k.Regler(9, 7, (int)Math.Max(0, Math.Min(127, 100 * v))); }

    // ---------- Aufnehmen ----------
    // Ein Knopf für alles: aufnehmen, abschließen, nächste Spur
    public bool Aufnehmen(Instrument i) {
        if (Voll) return false; Spur s = new Spur { Mit = i, Karte = i.Karte() };
        lock (schloss) s.Kanal = Enumerable.Range(ErsterKanal, MaxSpuren).First(x => spuren.All(y => y.Kanal != x));
        if (laenge > 0 && !spielt) Spiele();
        lock (schloss) { neu = s; begonnen = laenge > 0; offen.Clear(); if (laenge > 0) { spuren.Add(s); ReglerStand(Pos - anfang); } Version++; } return true; // Klang lädt Bereit()
    }
    // Lädt den Klang der Spur. Kann dauern, daher nicht im Oberflächen-Thread aufrufen.
    public void Bereit(Spur s) { Instrument i; lock (schloss) { if (s == null || s != neu && !spuren.Contains(s)) return; i = s.Mit; } k.WaehleAuf(s.Kanal, i, s.Laut); }
    public Spur Neu { get { return neu; } }
    // Instrument der neuen Spur wechseln, solange noch kein Ton drin ist. Sonst false.
    public bool Tausche(Instrument i) { lock (schloss) { if (neu == null || neu.Noten.Count > 0 || offen.Count > 0) return false; neu.Mit = i; neu.Karte = i.Karte(); Version++; return true; } }
    // Pedal, Vibrato und Rad können beim Start der Aufnahme schon betätigt sein
    void ReglerStand(double t) { t = Math.Max(0, t); if (pedal > 0) neu.Regler.Add(Einordnen(new LEr { T = t, Typ = 11, A = 64, B = pedal })); if (vibrato > 0) neu.Regler.Add(Einordnen(new LEr { T = t, Typ = 11, A = 1, B = vibrato })); if (rad != 8192) neu.Regler.Add(Einordnen(new LEr { T = t, Typ = 14, A = rad & 127, B = rad >> 7 })); }
    // Von der Klangerzeugung gemeldet: gespielte Taste (9 an, 8 aus), Regler (11), Rad (14)
    void Merke(int typ, int a, int b) {
        lock (schloss) {
            if (typ == 11 && a == 64) pedal = b; else if (typ == 11 && a == 1) vibrato = b; else if (typ == 14) rad = b << 7 | a;
            if (neu == null) return; double p = Pos; bool jetzt = false;
            if (!begonnen) {
                if (typ != 9) return; begonnen = jetzt = true;
                // Mit Beat beginnt die Schleife auf der Eins, sonst mit dem ersten Ton
                if (beat != null) anfang = taktNull + Math.Floor((p - taktNull + .5) / Takt) * Takt; else anfang = taktNull = p;
            }
            double t = Math.Max(0, p - anfang); if (jetzt) ReglerStand(t);
            if (typ == 9) { Schliesse(a, p); offen[a] = new LNote { T = beat != null && TaktHilfe ? Math.Round(t * 4) / 4 : t, Ab = p, M = a, V = b }; }
            else if (typ == 8) Schliesse(a, p);
            else neu.Regler.Add(Einordnen(new LEr { T = t, Typ = typ, A = a, B = b }));
        }
    }
    void Schliesse(int taste, double p) {
        LNote n; if (!offen.TryGetValue(taste, out n)) return; offen.Remove(taste); n.D = Math.Max(.08, p - n.Ab); n.Ab = 0; if (laenge > 0) { n.Ab = anfang + n.T + laenge / 2; n.D = Math.Min(n.D, laenge - .05); n.T = Mod(n.T, laenge); } neu.Noten.Add(n); Version++;
    }
    LEr Einordnen(LEr e) { if (laenge > 0) { e.Ab = anfang + e.T + laenge / 2; e.T = Mod(e.T, laenge); } return e; }
    // Aufnahme beenden. Liefert false, wenn nichts gespielt wurde.
    public bool Fertig() {
        Spur s; bool etwas;
        lock (schloss) {
            if (neu == null) return false; double p = Pos; foreach (var a in offen.Keys.ToList()) Schliesse(a, p); s = neu; etwas = s.Noten.Count > 0; bool erste = laenge == 0;
            if (!etwas) spuren.Remove(s);
            else if (laenge == 0) {
                double rel = Math.Max(.25, p - anfang), f = 1;
                if (beat != null) laenge = Math.Max(1, Math.Ceiling((rel - 1) / Takt)) * Takt; // bis zu einem Schlag zu spät gedrückt zählt noch zum letzten Takt
                else { // ohne Beat bestimmt die Aufnahme das Tempo: so viele Takte, dass es in den üblichen Bereich fällt
                    double sek = rel * 60 / bpm, n = Takt; while (60 * n / sek > 180 && n > 1) n /= 2; while (60 * n / sek < 70) n *= 2; double b = Math.Min(180, 60 * n / sek); f = b / bpm; laenge = n; ankerZeit = uhr.Elapsed.TotalSeconds; bpm = b; rel *= f; p = ankerPos = anfang + rel;
                }
                foreach (var n in s.Noten) { n.T *= f; n.D = Math.Min(n.D * f, laenge - .05); n.Ab = anfang + n.T + laenge / 2; n.T = Mod(n.T, laenge); }
                foreach (var e in s.Regler) { e.T *= f; e.Ab = anfang + e.T + laenge / 2; e.T = Mod(e.T, laenge); }
                spuren.Add(s); spielt = true; if (f != 1) letzterBeat = p; letzte = Math.Max(Math.Min(p - 1e-6, anfang + laenge - 1e-6), p - .5); // kurz zu spät gedrückt: die ersten Töne nachholen
            }
            // Pedal, Vibrato und Tonhöhenrad am Ende loslassen, sonst klingt die Spur ewig weiter
            if (etwas && s.Regler.Count > 0) { double t = erste ? laenge - .02 : Mod(Pos - anfang, laenge); foreach (var e in new[] { new LEr { Typ = 11, A = 64 }, new LEr { Typ = 11, A = 1 }, new LEr { Typ = 14, A = 0, B = 64 } }) { e.T = t; e.Ab = erste ? 0 : Pos; s.Regler.Add(e); } }
            neu = null; begonnen = false; Version++; if (etwas) Geaendert = true; if (spuren.Count == 0) Zuruecksetzen();
        }
        weck.Set(); return etwas;
    }

    // ---------- Abspielen und Spuren ----------
    public void Spiele() {
        lock (schloss) { if (laenge == 0) { if (beat == null && gemerkterBeat != null) SetzeBeat(gemerkterBeat); return; } foreach (var s in spuren) { foreach (var n in s.Noten) n.Ab = double.MinValue; foreach (var e in s.Regler) e.Ab = double.MinValue; }
            if (beat == null) beat = gemerkterBeat; gemerkterBeat = null; anfang = taktNull = Pos; letzte = letzterBeat = anfang - 1e-6; spielt = true; Version++; } weck.Set();
    }
    public void Halt() { if (NimmtAuf) Fertig(); lock (schloss) { spielt = false; if (beat != null) gemerkterBeat = beat; beat = null; foreach (var s in spuren) Still(s); Version++; } }
    void Still(Spur s) { foreach (var t in s.Klingt.Keys) k.Aus(s.Kanal, t); s.Klingt.Clear(); k.Regler(s.Kanal, 64, 0); k.Regler(s.Kanal, 1, 0); k.Biege(s.Kanal, 8192); }
    public void Loesche(Spur s) { if (s == neu) { Fertig(); } lock (schloss) { if (!spuren.Remove(s)) return; Still(s); if (spuren.Count == 0) Zuruecksetzen(); Version++; Geaendert = true; } }
    public void Zurueck() { Spur s; lock (schloss) s = neu ?? spuren.LastOrDefault(); if (s != null) { if (s == neu) lock (schloss) { neu = null; begonnen = false; offen.Clear(); spuren.Remove(s); Still(s); if (spuren.Count == 0) Zuruecksetzen(); Version++; } else Loesche(s); } }
    public void Leeren() { lock (schloss) { neu = null; begonnen = false; offen.Clear(); foreach (var s in spuren) Still(s); spuren.Clear(); Zuruecksetzen(); Version++; Geaendert = false; } }
    // Merkt sich die Spuren und liefert die Aktion, die sie zurückholt
    public Action Merkzettel() {
        lock (schloss) { var l = spuren.Where(s => s != neu).ToList(); double la = laenge, b = bpm; var be = beat ?? gemerkterBeat; bool lief = spielt; return () => {
            bool an; lock (schloss) { if (neu != null) return; an = laenge == 0; foreach (var s in spuren) if (!l.Contains(s)) return; spuren.Clear(); spuren.AddRange(l); laenge = la; Geaendert = true; Version++; if (an) { gemerkterBeat = be; beat = null; } }
            if (an) { SetzeTempo(b); if (lief) Spiele(); } }; } }
    void Zuruecksetzen() { laenge = 0; spielt = false; }
    public void Stumm(Spur s, bool ja) { lock (schloss) { s.Stumm = ja; if (ja) Still(s); Version++; Geaendert = true; } }
    public void Laut(Spur s, double v) { s.Laut = v; k.Lautstaerke(s.Kanal, s.Mit, v); Geaendert = true; }

    // Solange nichts klingt, schläft der Faden. Wer etwas anfängt, weckt ihn, sonst käme der erste Schlag zu spät
    readonly AutoResetEvent weck = new AutoResetEvent(false); public int Runden; // zum Nachzählen im Selbsttest
#if NETZ
    IEnumerable<double> Lauf() { double bis = 0; while (!ende) { bool rege = false; Taktvorsprung.Takt(ref bis, .002, () => rege = Runde()); yield return rege ? 8 : 20; } }
#else
    void Lauf() { using (var takt = new Taktgeber()) while (!ende) { if (Runde()) takt.Warte(1); else weck.WaitOne(250); } }
#endif
    bool Runde() { bool rege; Runden++;
            lock (schloss) {
                double p = Pos; if (p - letzte > 2) letzte = p - .01; if (p - letzterBeat > 2) letzterBeat = p - .01; // z. B. nach dem Ruhezustand nicht alles nachholen
                if (beat != null) for (int s = (int)Math.Floor((letzterBeat - taktNull) * 4) + 1; s <= (p - taktNull) * 4; s++) if (s >= 0) foreach (var z in Beats.First(x => x.Key == beat).Value) { char c = z[3 + s % 16]; if (c != '.') k.An(9, int.Parse(z.Substring(0, 2)), c == 'X' ? 100 : 62); }
                foreach (var s in spuren) {
                    if (s.Klingt.Count > 0) foreach (var t in s.Klingt.Where(x => x.Value <= p).Select(x => x.Key).ToList()) { k.Aus(s.Kanal, t); s.Klingt.Remove(t); }
                    if (!spielt || laenge == 0 || s.Stumm) continue;
                    foreach (var e in s.Regler) if (p >= e.Ab && Dran(e.T, p)) { if (e.Typ == 14) k.Biege(s.Kanal, e.B << 7 | e.A); else k.Regler(s.Kanal, e.A, e.B); }
                    foreach (var n in s.Noten) if (p >= n.Ab && Dran(n.T, p)) { int t = s.Karte[n.M]; if (s.Klingt.ContainsKey(t)) k.Aus(s.Kanal, t); k.An(s.Kanal, t, n.V); s.Klingt[t] = p + n.D; }
                }
                letzte = p; letzterBeat = Math.Max(letzterBeat, p); // der Beat läuft nie rückwärts, sonst klingt ein Schlag doppelt
                rege = spielt || beat != null || spuren.Any(s => s.Klingt.Count > 0);
            }
            return rege;
    }
    bool Dran(double t, double p) { double x = p - anfang - t; return x >= 0 && Math.Floor(x / laenge) != Math.Floor((letzte - anfang - t) / laenge); }

    // ---------- Speichern und Öffnen ----------
    static string Z(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
    static double Z(string s) { var d = double.Parse(s, CultureInfo.InvariantCulture); if (double.IsNaN(d) || double.IsInfinity(d)) throw new FormatException(); return d; }
    // Der Loop als Text, ohne eine Spur, die gerade erst aufgenommen wird; null = da ist noch nichts. Fertige Spuren ändern ihre Töne nicht mehr, darum hält das Schloss den Klang nur einen Augenblick auf und geschrieben wird erst danach
    public string Text(out int nr) {
        var r = new StringBuilder(); List<Spur> l; List<bool> stumm; lock (schloss) { nr = angefasst; l = spuren.Where(s => s != neu).ToList(); stumm = l.Select(s => s.Stumm).ToList(); if (l.Count == 0) return null; r.AppendLine("KlavierLoop|1|" + Z(bpm) + "|" + Z(laenge) + "|" + (beat ?? gemerkterBeat ?? "")); }
            for (int i = 0; i < l.Count; i++) { var s = l[i]; r.AppendLine("spur|" + s.Mit.Name + "|" + Z(s.Laut) + "|" + (stumm[i] ? 1 : 0)); foreach (var n in s.Noten) r.AppendLine("n|" + Z(n.T) + "|" + Z(n.D) + "|" + n.M + "|" + n.V); foreach (var e in s.Regler) r.AppendLine("r|" + Z(e.T) + "|" + e.Typ + "|" + e.A + "|" + e.B); }
        return r.ToString(); }
    public void Speichere(string datei) { int nr; var t = Text(out nr); if (t == null) return; Ablage.Schreib(datei, t); Gesichert(nr); }
    public void Lade(string datei, List<Instrument> instrumente) {
        // Erst alles lesen und prüfen, dann den laufenden Loop ersetzen
        var neue = new List<Spur>(); double b, l; string be; try {
        var z = File.ReadAllLines(datei, Encoding.UTF8).Select(x => x.Split('|')).ToArray(); if (!z[0][0].EndsWith("Loop")) throw new FormatException();
        b = Z(z[0][2]); l = Z(z[0][3]); be = z[0][4]; if (!(l >= 1 && l <= 4096 && b >= 20 && b <= 400)) throw new FormatException(); Func<string, int> w = s => Math.Max(0, Math.Min(127, int.Parse(s)));
        foreach (var t in z.Skip(1)) {
            if (t[0] == "spur" && neue.Count < MaxSpuren) { var i = instrumente.FirstOrDefault(x => x.Name == t[1]) ?? instrumente[0]; neue.Add(new Spur { Kanal = ErsterKanal + neue.Count, Mit = i, Karte = i.Karte(), Laut = Z(t[2]), Stumm = t[3] == "1" }); }
            else if (t[0] == "n" && neue.Count > 0) neue.Last().Noten.Add(new LNote { T = Mod(Z(t[1]), l), D = Z(t[2]), M = w(t[3]), V = Math.Max(1, w(t[4])) });
            else if (t[0] == "r" && neue.Count > 0) neue.Last().Regler.Add(new LEr { T = Mod(Z(t[1]), l), Typ = int.Parse(t[2]), A = w(t[3]), B = w(t[4]) }); }
        if (neue.Count == 0) throw new FormatException();
        } catch (Exception e) { if (e is FormatException || e is IndexOutOfRangeException || e is OverflowException) throw new Exception(Spr.T("Die Datei ist beschädigt.")); throw; }
        Halt(); Leeren(); foreach (var s in neue) k.WaehleAuf(s.Kanal, s.Mit, s.Laut);
        lock (schloss) { spuren.AddRange(neue); laenge = l; beat = null; gemerkterBeat = Beats.Any(x => x.Key == be) ? be : null; } SetzeTempo(b); Spiele(); Geaendert = false;
    }
    public void Dispose() { ende = true; weck.Set(); faden.Join(200); timeEndPeriod(1); }
}
}
