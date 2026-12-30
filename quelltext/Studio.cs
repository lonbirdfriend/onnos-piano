// Studio: Bausteine auf mehreren Spuren. Hier stecken Lied, Taktgeber, Aufnahme, Speichern und die Ausgabe als Musikdatei; die Seite steht in SeiteStudio.cs
// Alle Zeiten sind in Viertelnoten gespeichert, ein Takt hat vier davon. Töne stehen so in den Mustern, wie sie klingen sollen.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Klavier {
// Ein Baustein aus dem Kasten: ein paar Töne, die sich wiederholen lassen
class Muster {
    public string Sorte; public Paket Paket; // Sorte: genauer als Art, siehe StudioPakete.cs
    public string Id, Name, Art = "eigen"; public double Lang = 4; public Instrument Mit; public bool Folgt; public List<LNote> Noten = new List<LNote>(); // Art: beat, bass, akkorde, melodie, eigen, klang
    public bool Beat { get { return Art == "beat"; } } public bool IstKlang { get { return Art == "klang" || Art == "loop"; } } public bool Fest { get { return Beat || IstKlang || Mit.Gruppe == "Trommeln"; } } // behält sein Instrument, auch wenn die Spur ein anderes hat
    public bool Eigen { get { return Id.StartsWith("e"); } } static int zaehler; public static string NeueId() { return "e" + DateTime.Now.Ticks.ToString("x") + Interlocked.Increment(ref zaehler); }
    public Muster Kopie() { return new Muster { Id = NeueId(), Name = Name, Art = Art, Lang = Lang, Mit = Mit, Folgt = Folgt, Noten = Noten.Select(n => new LNote { T = n.T, D = n.D, M = n.M, V = n.V }).ToList() }; }
    internal System.Windows.Media.Geometry Bild; // für die Anzeige, siehe StudioBild.cs
}
class Baustein { public Fein Fein; internal string Kanal; /* siehe StudioFein.cs */ public Muster M; public int Spur, Stufen; public double Start, Lang; public double Ende { get { return Start + Lang; } } }
partial class StudioSpur { public double Laut = .8, Hall = .15, Echo, Schweben, Dumpf; public bool Stumm, Solo; public Instrument Mit, Set; } // Mit und Set: Instrument und Schlagzeug für die ganze Spur, null = wie im Baustein
struct SEr { public double Echo, Rein, Rate; public bool Fahne, Schnitt; /* siehe Effekt.cs. Rein: so viele Schläge der Aufnahme sind schon vorbei, Schnitt: setzt mitten im Klang neu an, Fahne: klingt nur als Echo */ public double T, D, Zug, Fuer; public int K, Ton, V, Spur; public Fein Fein; } // Zug: über 0 heißt ein Klang am Stück, und so viel schneller läuft er höher oder tiefer gelegt. Fuer: Loop, gestreckt für dieses Tempo, -1 = wird noch gerechnet

// Läuft durch die Töne eines Lieds. Derselbe Ablauf spielt live und schreibt die Musikdatei
partial class Ablauf {
    SEr[] alle = new SEr[0], lange = new SEr[0]; public SEr[] F { get { return alle; } set { alle = value; lange = value.Where(x => x.Zug > 0 && !x.Fahne).ToArray(); } } public List<StudioSpur> Spuren; public double Pos, Von, Bis; public bool Kreis, Fertig; public Func<int, bool> Bereit = k => true; public Action<int, int> Schlag; readonly Klang k; double m; int idx;
    struct Aus { public double T, Ab; public int K, Ton, Spur, Grund; public bool Lang; } struct Hall { public double T, D, Kraft; public int K, Ton, V, Spur, Nr, Proben; public bool Stueck; } readonly List<Aus> aus = new List<Aus>(); readonly List<Hall> echo = new List<Hall>(); public const double EchoWeite = .75;
    public Ablauf(Klang k) { this.k = k; } public double Mono { get { return m; } } public bool Klingt { get { return aus.Count > 0 || echo.Count > 0; } }
    public void Stelle(double p) { Pos = p; Fertig = false; idx = Such(p); Nachholen(); }
    int Such(double p) { int a = 0, b = F.Length; while (a < b) { int c = (a + b) / 2; if (F[c].T < p - 1e-7) a = c + 1; else b = c; } return a; }
    public void Neu(SEr[] f) { double g = Schwelle; F = f; idx = Ab(g); schwelle = double.NaN; if (still) Nachholen(); }
    void An(int kanal, int ton, int v, double bis, SEr n = default(SEr), double ab = 0) { if (!Bereit(kanal)) { kanal = Bereiter(kanal); if (kanal < 0) return; } for (int i = aus.Count - 1; i >= 0; i--) if (aus[i].K == kanal && aus[i].Ton == ton) { k.Aus(kanal, ton); aus.RemoveAt(i); } k.An(kanal, ton, Math.Max(1, Math.Min(127, v))); aus.Add(new Aus { T = bis, K = kanal, Ton = ton, Spur = n.Spur, Lang = n.Zug > 0, Ab = ab, Grund = n.Zug > 0 ? Grund(n) : 0 }); }
    public void Vor(double d) {
        while (d > 1e-12) {
            double s = Fertig ? d : Math.Min(d, Math.Max(0, Bis - Pos)); double mneu = m + s;
            for (int i = aus.Count - 1; i >= 0; i--) if (aus[i].T <= mneu) { k.Aus(aus[i].K, aus[i].Ton); aus.RemoveAt(i); }
            for (int i = 0; i < echo.Count; i++) if (echo[i].T <= mneu) { var e = echo[i]; echo.RemoveAt(i--); if (Spuren == null || e.Spur >= Spuren.Count || Studio.Schweigt(Spuren, e.Spur)) continue; if (e.Stueck) { k.Formen(e.K, 0, e.Proben % 32768); k.Formen(e.K, 4, e.Proben / 32768); fremd[e.K - Studio.EchoAb] = true; } else if (e.K >= Studio.EchoAb && e.K - Studio.EchoAb < Bis_ && fremd[e.K - Studio.EchoAb]) { int c = e.K - Studio.EchoAb; fremd[c] = false; k.Formen(e.K, 0, versatz[c] % 32768); k.Formen(e.K, 4, versatz[c] / 32768); } An(e.K, e.Ton, (int)(e.V * e.Kraft), mneu + e.D); if (e.Nr < 4 && e.Kraft * e.V > 14) { e.T += EchoWeite; e.Kraft *= .68; e.Nr++; echo.Add(e); } }
            if (!Fertig) {
                double pneu = Pos + s; Folge(pneu); if (nachda && s > 0) Einsetzen(); while (idx < F.Length && F[idx].T < pneu - 1e-9) { var n = F[idx++]; if (stille.Count > 0 && Gesperrt(n)) continue; var sp = Spuren == null || n.Spur >= Spuren.Count || n.Spur < 0 ? null : Spuren[n.Spur].Bei(n.T); bool stumm = sp != null && Studio.Schweigt(Spuren, n.Spur); if (n.Zug > 0 && (stumm || !Bereit(n.K))) Merke(n.Spur); if (stumm) continue; if (n.Fahne) { echo.Add(new Hall { T = m + (n.T - Pos), D = n.D, Kraft = Echokraft(n, sp), K = n.K + Studio.EchoAb, Ton = n.Ton, V = n.V, Spur = n.Spur, Nr = 1, Stueck = true, Proben = (int)(n.Rein * 60 / Tempo() * n.Rate * n.Zug) }); continue; } if (Schlag != null) Schlag(n.Spur, n.V); if (n.K < Bis_ && (mitten[n.K] || n.Schnitt)) Vorn(n); An(n.K, n.Ton, n.V, m + (n.T - Pos) + n.D, n, m + (n.T - Pos)); double ek = sp == null || n.Schnitt ? 0 : Echokraft(n, sp); if (ek > .01) echo.Add(new Hall { T = m + (n.T - Pos) + EchoWeite, D = Math.Min(n.D, .7), Kraft = ek, K = n.K + Studio.EchoAb, Ton = n.Ton, V = n.V, Spur = n.Spur, Nr = 1 }); }
                Pos = pneu; if (Pos >= Bis - 1e-9) { if (Kreis && Bis > Von) { Pos = Von; idx = Such(Von); Nachholen(); } else { Fertig = true; if (Kante) Loslassen(); } } }
            m = mneu; d -= s; if (s <= 0 && !Fertig && !Kreis) Fertig = true; }
    }
    // Ein Klang am Stück oder ein Loop ist ein einziger langer Ton. Fängt die Wiedergabe mittendrin an (Strich, Kreis, Rückgängig, Spur wieder an), setzt er da ein, wo er jetzt wäre.
    // nach: auf diesen Spuren steht das noch aus, weil der Klang noch lädt, der Loop noch gestreckt wird oder die Spur stumm ist. Rate und Dauer (Sekunden) kommen vom Studio; die Musikdatei fängt vorn an und braucht nichts davon
    public Func<int, double> Rate, Dauer; public Func<double> Tempo; readonly bool[] nach = new bool[Studio.MaxSpuren + 1]; bool nachda, still; static int Platz(int spur) { return spur < 0 || spur >= Studio.MaxSpuren ? Studio.MaxSpuren : spur; }
    void Merke(int spur) { nach[Platz(spur)] = nachda = true; } void Nachholen() { still = false; nachda = true; for (int i = 0; i < nach.Length; i++) nach[i] = true; }
    void Einsetzen() {
        if (Rate == null) return; nachda = false; double bpm = Tempo(); for (int s = 0; s < nach.Length; s++) { if (!nach[s]) continue;
            int nr = -1; for (int i = 0; i < lange.Length && lange[i].T <= Pos + 1e-7; i++) if (Platz(lange[i].Spur) == s && lange[i].T + lange[i].D > Pos + 1e-6) nr = i;
            var n = nr < 0 ? default(SEr) : lange[nr]; bool mitte = nr >= 0 && n.T < Pos - 1e-7, bleibt = false; double ab = m - (Pos - n.T); int grund = mitte ? Grund(n) : 0; // ab: da hätte er angefangen
            // Was vor dem Sprung klang, hört auf, außer es ist schon genau an der richtigen Stelle
            for (int i = aus.Count - 1; i >= 0; i--) { var a = aus[i]; if (!a.Lang || Platz(a.Spur) != s) continue; if (mitte && a.K == n.K && a.Ton == n.Ton && a.Grund == grund && Math.Abs(a.Ab - ab) < 1e-6) { a.T = ab + n.D; aus[i] = a; bleibt = true; } else { k.Aus(a.K, a.Ton); aus.RemoveAt(i); } }
            if (nr < 0 || bleibt) { nach[s] = false; continue; } if (!mitte || Spuren != null && Studio.Schweigt(Spuren, n.Spur) || n.Fuer != 0 && n.Fuer != bpm || !Bereit(n.K)) { nachda = true; continue; }
            nach[s] = false; double rate = Rate(n.K), p = grund + (Pos - n.T) * 60 / bpm * rate * n.Zug; if (rate <= 0 || Dauer(n.K) > 0 && p > Dauer(n.K) * rate - 2) continue; // schon zu Ende
            mitten[n.K] = true; versatz[n.K] = (int)p; k.Formen(n.K, 0, (int)p % 32768); k.Formen(n.K, 4, (int)p / 32768); k.Formen(n.K, 34, 3200); /* in 6 statt 1 ms auf voller Lautstärke, sonst knackst es */ An(n.K, n.Ton, n.V, ab + n.D, n, ab); } }
    public void Still(Func<int, bool> welche = null) { if (welche == null) still = true; for (int i = aus.Count - 1; i >= 0; i--) if (welche == null || welche(aus[i].K)) { if (welche != null && aus[i].Lang) Merke(aus[i].Spur); k.Aus(aus[i].K, aus[i].Ton); aus.RemoveAt(i); } if (welche == null) echo.Clear(); else echo.RemoveAll(e => welche(e.K)); }
}

partial class Studio : IDisposable {
    public const int ErsterKanal = 32, Kanaele = 92, Probekanal = 125, Klickkanal = 126, EchoAb = 96, MaxSpuren = 16, MinSpuren = 4, MaxTakte = 192, KurzTakte = 64, MaxBpm = 300; public const double Takt = 4, MaxLang = MaxTakte * Takt;
    // ---------- Harmonie: sechs Akkorde aus den weißen Tasten. Begleitungen rücken stufenweise mit, darum passt immer alles zusammen ----------
    public static readonly string[] Akkorde = { "C", "Dm", "Em", "F", "G", "Am" }; static readonly int[] stufen = { 0, 1, 2, -4, -3, -2 }; static readonly int[] grund = { 0, 2, 4, 5, 7, 9 }; static readonly bool[] moll = { false, true, true, false, false, true };
    public static readonly KeyValuePair<string, int[]>[] Stimmungen = { S("Sonnig", 0, 4, 5, 3), S("Nachdenklich", 5, 3, 0, 4), S("Fröhlich", 0, 3, 4, 0), S("Heimweh", 3, 4, 2, 5), S("Feierlich", 0, 5, 3, 4), S("Geheimnisvoll", 5, 1, 3, 2) }; static KeyValuePair<string, int[]> S(string n, params int[] a) { return new KeyValuePair<string, int[]>(n, a); }
    static readonly int[] weiss = { 0, 2, 4, 5, 7, 9, 11 };
    // Um so viele Stufen der C-Dur-Tonleiter verschieben; schwarze Tasten bleiben einen Halbton über der weißen darunter
    public static int Stufe(int m, int um) { if (um == 0) return m; int o = m / 12, i = Array.IndexOf(weiss, m % 12), plus = 0; if (i < 0) { plus = 1; i = Array.IndexOf(weiss, m % 12 - 1); } int s = o * 7 + i + um; if (s < 0) s = 0; return s / 7 * 12 + weiss[s % 7] + plus; }
    static bool Drin(int ton, int a) { int x = ((ton - grund[a]) % 12 + 12) % 12; return x == 0 || x == 7 || x == (moll[a] ? 3 : 4); }
    public static int InHarmonie(Muster mu, LNote n, int akkord) { if (!mu.Folgt) return n.M; if (mu.Art != "melodie") return Stufe(n.M, stufen[akkord]); return n.D >= .5 && !Drin(n.M, akkord) && Drin(n.M - 1, akkord) ? n.M - 1 : n.M; } // eine Melodie bleibt, nur Reibungen einen Halbton über dem Akkord lösen sich

    // ---------- Das Lied ----------
    public readonly List<Baustein> Bausteine = new List<Baustein>(); public readonly List<StudioSpur> Spuren = new List<StudioSpur>(); public readonly int[] Harmonie = new int[MaxTakte]; public string Name = "", Herkunft = ""; /* Kennung des geteilten Songs, auf dem dieser aufbaut */ public int Version; int angefasst, gesichert; public int Aenderung { get { return angefasst; } } public bool Geaendert { get { return angefasst != gesichert; } set { if (value) angefasst++; else gesichert = angefasst; } } public void Gesichert(int bis) { gesichert = Math.Max(gesichert, bis); } // zählt mit, damit eine Änderung während des Sicherns nicht untergeht
    double bpm = 104; public double Bpm { get { return bpm; } } public double BereichVon = -1, BereichBis = -1, Anfang; public bool Kreis = true;
    public double Ende { get { return Bausteine.Count == 0 ? 0 : Math.Ceiling(Bausteine.Max(b => b.Ende) / Takt - 1e-6) * Takt; } }
    readonly Klang k; readonly object schloss = new object(); readonly Stopwatch uhr = Stopwatch.StartNew(); Thread faden; volatile bool ende; readonly Ablauf lauf, probe; bool spielt, will; double letzteZeit, vorlauf; public Action<string> Fehler;
    readonly Dictionary<string, int> kanal = new Dictionary<string, int>(); readonly bool[] bereit = new bool[EchoAb * 3]; int laedt; Task kette; Instrument probeMit; double probeBpm;
    public Studio(Klang k) { this.k = k; lauf = new Ablauf(k) { Bereit = x => bereit[x], Schlag = Leuchte, Rate = x => rate[x], Dauer = x => dauer[x], Tempo = () => bpm }; probe = new Ablauf(k) { Bereit = x => bereit[x], Rate = x => rate[x], Dauer = x => dauer[x], Tempo = () => bpm }; for (int i = 0; i < 6; i++) Spuren.Add(new StudioSpur()); lauf.Spuren = Spuren.ToList(); SetzeStimmung(0); Fein.Filter(k); }
    internal bool OhneUhr; internal double ProbeZeit = -1; /* der Selbsttest gibt den Takt selbst vor */ double Zeit { get { return ProbeZeit >= 0 ? ProbeZeit : uhr.Elapsed.TotalSeconds; } } public void Los() { if (faden != null || OhneUhr) return; faden = new Thread(Lauf) { IsBackground = true, Priority = ThreadPriority.Highest }; faden.Start(); }
    public bool Spielt { get { return spielt || will; } } public bool Wartet { get { return will; } } public bool Bereit { get { return laedt == 0; } } public double Pos { get { lock (schloss) return spielt ? vorlauf > 0 ? lauf.Pos - vorlauf + Math.Min(0, Seitdem) : Gehoert(lauf.Pos) : Anfang; } } public double Vorlauf { get { lock (schloss) return spielt ? VorlaufGehoert : vorlauf; } }

    // Womit ein Baustein wirklich klingt
    public Instrument Klingt(Muster m, int spur) { if (m.Art == "loop") return LoopKlaenge.Da(m.Mit, m.Lang, bpm); var s = spur >= 0 && spur < Spuren.Count ? Spuren[spur] : null; return s == null ? m.Mit : m.Beat ? s.Set ?? m.Mit : m.Fest ? m.Mit : s.Mit ?? m.Mit; }
    public Instrument Klingt(Baustein b) { var w = Wellenklang.Roh(b); return FeinInstrument(b, w == null ? Klingt(b.M, b.Spur) : b.M.Art == "loop" ? LoopKlaenge.Da(w, b.M.Lang, bpm) : w); }
    static int Taste(int ton, Instrument i, int[] karte) { int t = ton - i.Lage; while (t < 0) t += 12; while (t > 127) t -= 12; return karte[t]; }
    readonly Dictionary<Instrument, int[]> karten = new Dictionary<Instrument, int[]>(); int[] Karte(Instrument i) { int[] x; if (!karten.TryGetValue(i, out x)) karten[i] = x = i.Karte(); return x; }
    // Alle Töne der Reihe nach, schon mit Kanal, Harmonie und Verschiebung
    public SEr[] Toene(Func<Baustein, Instrument, int> kanalVon, Func<Baustein, bool> welche = null) {
        var l = new List<SEr>(); foreach (var b in Bausteine) { if (l.Count > 12 * HoechstToene) break; if (welche != null && !welche(b)) continue; bool loop = b.M.Art == "loop"; double fuer = loop && (Wellenklang.Offen(b) || !LoopKlaenge.Passt(Wellenklang.Roh(b) ?? b.M.Mit, b.M.Lang, bpm)) ? -1 : bpm; var i = Klingt(b); if (i.Datei == null || i.Fehlt) continue; int ka = kanalVon(b, i); if (ka < 0) continue; var t = FeinToene(b, i, ka); l.AddRange(loop ? t.Select(x => { x.Fuer = fuer; return x; }) : t); } return l.OrderBy(x => x.T).ToArray(); }
    // Ein Muster allein, durch eine Spur geschickt: links und rechts, 48 kHz. Für den Selbsttest
    public float[][] Einzeln(Muster m, StudioSpur sp, double sek, double lang) { int n = (int)(sek * 48000) / 240 * 240; float[] l = new float[n], r = new float[n]; using (var kl = new Klang(false)) { kl.Laut(.6); foreach (int c in new[] { 40, 40 + EchoAb }) kl.WaehleAuf(c, m.Mit, 1); Effekte(kl, 40, sp, m.Mit); var a = new Ablauf(kl) { F = Toene(m, m.Mit, 0, lang, 0, 40, 0).OrderBy(x => x.T).ToArray(), Spuren = new List<StudioSpur> { sp }, Bis = lang }; a.Stelle(0); for (int i = 0; i < n; i += 240) { a.Vor(.005 * 104 / 60); Fs.fluid_synth_write_float(kl.Synth, 240, l, i, 1, r, i, 1); } Fs.delete_fluid_synth(kl.Synth); } return new[] { l, r }; }
    IEnumerable<SEr> Toene(Muster m, Instrument i, double start, double lang, int um, int kan, int spur) {
        var karte = Karte(i); int hoch = Verschub(m, i); for (double r = 0; r < lang - 1e-6; r += m.Lang) foreach (var n in m.Noten) {
            double t = r + n.T; if (t >= lang - 1e-6) continue; int wo = Math.Max(0, Math.Min(MaxTakte - 1, (int)((start + t + 1e-6) / Takt))), a = ersatz == null ? Harmonie[wo] : ersatz[wo], ton = InHarmonie(m, um == 0 || m.Beat ? n : new LNote { M = Stufe(n.M, um), D = n.D }, a); if (ersatz != null && ersatzZieht && FestesM(m)) ton = Ziehe(ton, Harmonie[wo], a, n.D, start + t); // siehe Live.cs
            yield return new SEr { T = start + t, D = Math.Max(.05, Math.Min(m.IstKlang ? 999 : n.D - .02, lang - t)), K = kan, Ton = Taste(ton + hoch, i, karte), V = n.V, Spur = spur, Zug = Fein.Aufnahme(m) ? Math.Pow(2, (ton - n.M) / 12.0) : 0 }; } }

    // Nach jeder Änderung: Kanäle verteilen, fehlende Klänge laden, Töne neu aufschreiben. Was gerade läuft, läuft weiter
    public void Neu() {
        Version++; TeileRichten(); if (k == null) return; k.Tempo = bpm; Enge = Platzmacher(); LoopsHolen(); Verteile();
        Bereite(); Regle();
    }
    // Ein Loop ist ein einziger langer Ton. Finge er im falschen Tempo an, bliebe er bis zu seinem Ende daneben, deshalb wartet das Abspielen, aber höchstens drei Sekunden
    volatile bool loopsDa = true; double loopsBpm, loopsBis; void LoopsHolen() { loopsBpm = bpm; bool da = Wellenklang.Bestelle(Bausteine); loopsDa = LoopKlaenge.Bestelle(Bausteine.Where(b => b.M.Art == "loop" && !Wellenklang.Offen(b)).Select(Wellenklang.Fuer), bpm) && da; }
    void LoopsAbwarten() { if (loopsBpm != bpm && HatLoops) Neu(); loopsBis = Zeit + 3; }
    // Die Liste der Spuren gehört der Oberfläche. Der Klangfaden bekommt zusammen mit den neuen Tönen seine eigene, die sich nie mehr ändert
    void Bereite() { int ka; var f = NimmtMikro && aufStumm ? new SEr[0] : Toene((b, i) => kanal.TryGetValue(Schluessel(b, i), out ka) ? ka : -1); /* ein Loop kann gerade erst fertig geworden sein, dann ruft er gleich noch einmal */ var teile = Abschnitte(kanal); var sp = Spuren.ToList(); var mit = probeFolgt ? MitToene() : null; var lv = live == null ? null : live.Bereite(teile); lock (schloss) { if (beimNeu != null) beimNeu(); beimNeu = null; if (lv != null) lv(); lauf.Neu(f); lauf.Spuren = sp; lauf.Teile = teile; Grenzen(); if (mit != null && probeFolgt) probe.Neu(mit); } }
    static string Schluessel(int spur, Instrument i) { return spur + "|" + i.Name + "|" + i.Datei + "|" + i.Pegel; }
    readonly double[] rate = new double[EchoAb * 3], dauer = new double[EchoAb * 3]; void Masse(int kan, Instrument i) { rate[kan] = i.Gruppe == EigeneKlaenge.Gruppe ? KlangDatei.Rate(i.Datei) : 0; dauer[kan] = i.Sek; } // für Klänge, die mittendrin einsetzen
    void Lade(int kan, Instrument i, Baustein b) { vergabe[kan]++; lauf.Um[kan] = -1; Hinten(() => { k.WaehleAuf(kan, i, 1); k.WaehleAuf(kan + EchoAb, i, 1); Masse(kan, i); if (i.Synth == null) bereit[kan] = bereit[kan + EchoAb] = true; lock (schloss) { var l = lauf.Spuren; int s = b.Spur; if (s < l.Count) { Effekte(k, kan, l[s], i, b.Fein); Vergessen(kan); } } bereit[kan] = bereit[kan + EchoAb] = true; }, i.Synth == null ? null : i.Datei); } // steht die Spur dort noch nicht, stellt Regle am Ende von Neu die Regler
    // Klänge laden kann dauern und läuft deshalb nebenher, immer eins nach dem anderen
    void Hinten(Action a, string bauen = null) { Interlocked.Increment(ref laedt); Action b = () => { try { if (bauen != null) SynthBau.Sorge(bauen); lock (k) a(); } catch (Exception e) { var f = Fehler; if (f != null) f(e.Message); } finally { Interlocked.Decrement(ref laedt); } }; kette = kette == null ? Task.Factory.StartNew(b) : kette.ContinueWith(t => b()); }
    // Regler einer Spur auf alle ihre Kanäle legen
    public void Regle() { Geaendert = true; RegleAlle(); }
    static void Effekte(Klang k, int kan, StudioSpur s, Instrument i, Fein f = null) { s = Fein.Mische(s, f); Fein.Stelle(k, kan, f);
        foreach (bool echo in new[] { false, true }) { int c = echo ? kan + EchoAb : kan; k.Dreh(c, i, s.Dreh); k.Lautstaerke(c, i, Enge * s.Laut * (echo ? .15 + s.Echo * .7 : 1)); double hall = echo ? Math.Min(1, s.Hall + .2) : s.Hall; k.Regler(c, 91, (int)(127 * hall)); k.Formen(c, 16, (float)(hall * 520)); k.Regler(c, 93, (int)(127 * s.Schweben)); k.Formen(c, 15, (float)(s.Schweben * 900));
            k.Formen(c, 8, (float)(-6200 * s.Dumpf - (echo ? 900 : 0))); k.Formen(c, 38, i.Gruppe == EigeneKlaenge.Gruppe ? EigeneKlaenge.Kurz : 0); } }

    // ---------- Ändern ----------
    public void SetzeTempo(double b) { if (double.IsNaN(b)) return; lock (schloss) { Schritt(); bpm = Math.Max(50, Math.Min(MaxBpm, b)); k.Tempo = bpm; TempoFolgt(); if (MitVeraltet) { probe.Still(); probeAn = false; probeWill = true; } } }
    public void SetzeStimmung(int nr) { for (int i = 0; i < MaxTakte; i++) Harmonie[i] = Stimmungen[nr].Value[i % 4]; }
    public int Stimmung { get { for (int n = 0; n < Stimmungen.Length; n++) if (Enumerable.Range(0, MaxTakte).All(i => Harmonie[i] == Stimmungen[n].Value[i % 4])) return n; return -1; } }
    // Sucht auf der Spur die nächste freie Stelle; -1 = kein Platz
    public double Platz(int spur, double start, double lang, Baustein ohne = null) {
        double best = -1, a = 0; start = Math.Max(0, Math.Min(MaxLang - lang, start)); foreach (var b in Bausteine.Where(x => x.Spur == spur && x != ohne).OrderBy(x => x.Start).Concat(new[] { new Baustein { Start = MaxLang } })) { if (b.Start - a >= lang - 1e-6) { double p = Math.Max(a, Math.Min(b.Start - lang, start)); if (best < 0 || Math.Abs(p - start) < Math.Abs(best - start)) best = p; } a = Math.Max(a, b.Start + b.Lang); } return best; }
    public bool Frei(int spur, double start, double lang, Baustein ohne = null) { return !Bausteine.Any(x => x != ohne && x.Spur == spur && x.Start < start + lang - 1e-6 && x.Ende > start + 1e-6); }
    public double Hoechstens(Baustein b) { return Bausteine.Where(x => x != b && x.Spur == b.Spur && x.Start > b.Start).Select(x => x.Start).DefaultIfEmpty(MaxLang).Min() - b.Start; }
    public static double Standard(Muster m) { return m.IstKlang || m.Eigen || m.Id.StartsWith("x-") ? m.Lang : Math.Max(16, m.Lang); } // so lang ist ein frisch gelegter Baustein
    // Eine Spur, auf der an dieser Stelle Platz ist: am liebsten eine, auf der schon dasselbe Instrument spielt, sonst eine leere
    public int Spurfuer(Muster m, double start, double lang) { var l = Enumerable.Range(0, Spuren.Count).Where(s => Frei(s, start, lang)).ToList(); foreach (var s in l) if (Bausteine.Any(b => b.Spur == s && Klingt(b).Name == m.Mit.Name)) return s; foreach (var s in l) if (Bausteine.All(b => b.Spur != s)) return s; return l.Count > 0 ? l[l.Count - 1] : -1; }
    public IEnumerable<Muster> Eigene { get { return Bausteine.Select(b => b.M).Where(m => m.Eigen && !m.IstKlang).GroupBy(m => m.Id).Select(g => g.First()); } }
    public void SpurWeg(int nr) { if (Spuren.Count <= MinSpuren) return; lock (schloss) { Stille(); Bausteine.RemoveAll(b => b.Spur == nr); foreach (var b in Bausteine) if (b.Spur > nr) b.Spur--; Spuren.RemoveAt(nr); SpurRueckt(nr, -1); } Neu(); }
    public void Stumm(int nr, bool ja) { lock (schloss) { Spuren[nr].Stumm = ja; if (ja) { var l = new HashSet<int>(kanal.Where(x => x.Key.StartsWith(nr + "|")).Select(x => x.Value)); Stille(x => l.Contains(x) || l.Contains(x - EchoAb)); } } Version++; Geaendert = true; }

    // ---------- Rückgängig: Der ganze Song als Text, dazu die Datei, zu der er gehört ----------
    class Gemerkt { public string Text; public SongDatei Datei; public bool Geraten; } public SongDatei Datei;
    readonly List<Gemerkt> zurueck = new List<Gemerkt>(), vor = new List<Gemerkt>(); public Func<string, Instrument> Such; public bool KannZurueck { get { return zurueck.Count > 0; } } public bool KannVor { get { return vor.Count > 0; } }
    public void Merke() { DazuEinbauen(); var t = Text(); if (zurueck.Count == 0 || zurueck[zurueck.Count - 1].Text != t) zurueck.Add(new Gemerkt { Text = t, Datei = Datei, Geraten = ohneTeile }); else { zurueck[zurueck.Count - 1].Datei = Datei; zurueck[zurueck.Count - 1].Geraten = ohneTeile; } if (zurueck.Count > 80) zurueck.RemoveAt(0); vor.Clear(); Geaendert = true; }
    public void Vergiss() { zurueck.Clear(); vor.Clear(); }
    public bool Zurueck() { return Tausch(zurueck, vor); } public bool Vor() { return Tausch(vor, zurueck); }
    bool Tausch(List<Gemerkt> von, List<Gemerkt> nach) { if (dazu != null) Halt(); var jetzt = Text(); bool ger = ohneTeile; while (von.Count > 0 && von[von.Count - 1].Text == jetzt) von.RemoveAt(von.Count - 1); if (von.Count == 0) return false; var t = von[von.Count - 1]; von.RemoveAt(von.Count - 1); nach.Add(new Gemerkt { Text = jetzt, Datei = Datei, Geraten = ger }); Lies(t.Text, false, t.Geraten); Datei = SongDatei.Noch(t.Datei); Geaendert = true; return true; }

    // ---------- Abspielen ----------
    double startZeit;
#if NETZ // Der Browser rechnet ein Stück voraus. Zu sehen und zu treffen ist, was gerade klingt
    double VorlaufGehoert { get { double s = Math.Min(0, Seitdem); return vorlauf > 0 ? vorlauf - s : aufnahme != null ? Math.Max(0, aufStart - lauf.Pos - s) : 0; } }
    double Gehoert(double p) { double s = Seitdem; if (s >= 0) return p; if (Zeit <= startZeit) return Anfang; p += s; return p >= lauf.Von ? p : lauf.Kreis ? Math.Max(lauf.Von, p + lauf.Bis - lauf.Von) : lauf.Von; }
#else
    double VorlaufGehoert { get { return vorlauf; } } static double Gehoert(double p) { return p; }
#endif
    void Grenzen() { if (live != null && live.Laeuft) { live.Spiegle(); return; } bool ber = BereichBis > BereichVon && BereichVon >= 0; if (aufnahme != null) { lauf.Von = aufStart; lauf.Bis = aufStart + aufnahme.Lang; lauf.Kreis = false; return; } if (dazu != null) { lauf.Von = dazuVon; lauf.Bis = dazuVon + dazuLang; lauf.Kreis = true; return; } lauf.Von = ber ? BereichVon : 0; lauf.Bis = ber ? BereichBis : Math.Max(Takt, SongEnde); lauf.Kante = !ber && HatIdeen; lauf.Kreis = Kreis || ber; if (ber && spielt && lauf.Pos > lauf.Bis) lauf.Stelle(lauf.Von); }
    public void SetzeBereich(double von, double bis) { lock (schloss) { BereichVon = von; BereichBis = bis; if (bis > von) { Anfang = von; if (spielt && dazu == null && (lauf.Pos < von || lauf.Pos >= bis)) { lauf.Still(); lauf.Stelle(von); } } Grenzen(); } Version++; }
    public void SetzeKreis(bool ja) { lock (schloss) { Kreis = ja; Grenzen(); } }
    public void Springe(double p) { lock (schloss) { Anfang = Math.Max(0, Math.Min(MaxLang, p)); if (spielt) { lauf.Still(); lauf.Stelle(Anfang); lauf.Fertig = false; if (Anfang >= lauf.Bis || dazu != null && Anfang < lauf.Von) lauf.Stelle(lauf.Von); } } }
    public void Spiele() { if (live != null && live.Laeuft) { live.Spiele(); return; } Los(); ProbeAus(); LoopsAbwarten(); lock (schloss) { vorlauf = 0; Grenzen(); if (Anfang >= lauf.Bis - 1e-6 || Anfang < lauf.Von) Anfang = lauf.Von; will = true; } }
    public void Halt() { DazuSchluss(); lock (schloss) { will = spielt = false; vorlauf = 0; aufnahme = null; offen.Clear(); Stille(); if (live != null) live.Halt(); if (probeFolgt) MitAus(); } Version++; }
    void Schritt() { // im Schloss
        double z = Zeit, d = Math.Min(.5, z - letzteZeit) * bpm / 60; letzteZeit = z; // nach dem Ruhezustand nicht alles nachholen
        bool start = false; if (will && laedt == 0 && (loopsDa || z > loopsBis)) { will = false; spielt = start = true; startZeit = z; lauf.Stelle(Anfang); d = 1e-9; if (vorlauf > 0) Klick(true); }
        if (!probeFolgt && probeWill && laedt == 0 && (!spielt || vorlauf > 0 || Math.Floor(lauf.Pos) != Math.Floor(lauf.Pos + d) || lauf.Pos % 1 < .03)) { probeWill = false; probeAn = true; probe.Stelle(probe.Von); }
        if (!probeFolgt && probeAn) { probe.Vor(d); if (probe.Fertig && !probe.Klingt) probeAn = false; }
        if (!spielt) { if (probeFolgt && !will) MitAus(); if (lauf.Klingt) lauf.Vor(0); return; }
        if (live != null && live.Laeuft) { if (start) live.Beginne(); if (frageArt != 0) FrageSchritt(d); if (probeFolgt) MitSchritt(d); d = live.Schritt(d); if (start) letzteZeit = Zeit; if (live.Laeuft) return; } // d: was nach dem Umschalten auf den Song noch übrig ist
        if (vorlauf > 0) { double alt = vorlauf; vorlauf -= d; if (vorlauf > 0) { if (Math.Ceiling(vorlauf) != Math.Ceiling(alt)) Klick(false); return; } d = -vorlauf; vorlauf = 0; AufNull = z - d * 60 / bpm; if (Metronom) Klick(true); }
        else if ((aufnahme != null || dazu != null) && Metronom && !lauf.Fertig && Math.Floor(lauf.Pos + d) != Math.Floor(lauf.Pos) && (dazu != null || lauf.Pos + d < lauf.Bis - .01)) Klick((int)Math.Floor(lauf.Pos + d >= lauf.Bis ? lauf.Von : lauf.Pos + d) % 4 == 0);
        if (frageArt != 0) FrageSchritt(d); if (probeFolgt) MitSchritt(d); lauf.Vor(d); if (start) letzteZeit = Zeit; /* viele Töne auf einmal dauern, der Takt zählt ab dem ersten Klang */ if (lauf.Fertig) { if (aufnahme != null) { AufnahmeEnde(); return; } if (!lauf.Klingt) { spielt = false; Anfang = lauf.Von; Version++; } }
    }
    void Klick(bool eins) { k.An(Klickkanal, eins ? 76 : 77, eins ? 110 : 84); }
#if NETZ
    IEnumerable<double> Lauf() { double bis = 0; while (!ende) { bool rege = false; Taktvorsprung.Takt(ref bis, .002, () => { lock (schloss) { Schritt(); return rege = spielt || will || probeAn || probeWill; } }); yield return rege ? 8 : 12; } }
#else
    void Lauf() { using (var takt = new Taktgeber()) while (!ende) { bool rege; lock (schloss) { Schritt(); rege = spielt || will || probeAn || probeWill; } takt.Warte(rege ? 1 : 12); } }
#endif

    // ---------- Vorhören ----------
    bool probeAn, probeWill; public Muster Probe { get; private set; } public bool ProbeLaeuft { get { return probeAn || probeWill; } } public double ProbeStand { get { lock (schloss) return probeFolgt ? probeAn ? Math.Max(.001, probe.Pos % Probe.Lang / Probe.Lang) : 0 : probeAn && !probe.Fertig ? (probe.Pos - probe.Von) / Math.Max(.1, probe.Bis - probe.Von) : 0; } } public double ProbePos { get { lock (schloss) return !probeAn ? -1 : probeFolgt ? probe.Pos % Probe.Lang : probe.Pos - probe.Von; } }
    // Folgt die Harmonie mit; roh = so, wie die Töne im Raster stehen, und im Kreis
    public void Hoere(Muster m, bool roh = false, Instrument mit = null) {
        Los(); var i = mit ?? m.Mit; if (i.Datei == null) return; bool folgt = MitGeht(m, roh); double von = 0; if (spielt && !roh) von = Math.Floor((Pos + 1) / Takt) * Takt; double lang = roh ? m.Lang : Math.Min(16, m.IstKlang ? Math.Max(2, m.Lang) : Math.Max(m.Lang, m.Folgt ? 8 : 4)); if (von + lang > MaxLang) von = 0;
        double soll = mit != null && m.Art == "loop" ? bpm : 0; if (probeMit != i || probeBpm != soll) { probeMit = i; probeBpm = soll; bereit[Probekanal] = false; Hinten(() => { if (probeMit != i) return; ProbeSchlicht(); var ist = mit != null && m.Art == "loop" ? LoopKlaenge.Gleich(m.Mit, m.Lang, bpm) : i; k.WaehleAuf(Probekanal, ist, .8); Masse(Probekanal, ist); k.Formen(Probekanal, 38, i.Gruppe == EigeneKlaenge.Gruppe ? EigeneKlaenge.Kurz : 0); k.Regler(Probekanal, 91, 30); bereit[Probekanal] = true; }); }
        if (folgt) { MitAn(m, i); return; } var f = Toene(roh ? new Muster { Lang = m.Lang, Noten = m.Noten, Art = m.Art, Mit = m.Mit } : m, i, von, m.IstKlang && !roh ? m.Lang : lang, 0, Probekanal, -1).OrderBy(x => x.T).ToArray(); lock (schloss) { solo = null; probeFolgt = false; bool weiter = roh && probeAn && Probe == m; double p = probe.Pos; if (!weiter) probe.Still(); probe.Spuren = null; probe.Teile = new Teil[0]; probe.F = f; probe.Von = von; probe.Bis = von + lang; probe.Kreis = roh; if (weiter) probe.Stelle(Math.Min(p, probe.Bis - .01)); else { probeWill = true; probeAn = false; } Probe = m; } }
    public void ProbeAus() { lock (schloss) MitAus(); }
    // Ein Baustein aus dem Song, der gerade allein klingt, und wo im Song er dabei ist
    Baustein solo; public Baustein Solo { get { lock (schloss) return ProbeLaeuft ? solo : null; } } public double SoloPos { get { lock (schloss) return solo == null || !probeAn || probe.Fertig ? -1 : probe.Pos; } }

    // ---------- Selbst einspielen: vier Schläge vorzählen, dann aufnehmen, auf Sechzehntel gezogen ----------
    Muster aufnahme; double aufStart; readonly Dictionary<int, LNote> offen = new Dictionary<int, LNote>(); readonly HashSet<int> gehalten = new HashSet<int>(); bool pedal; public bool Metronom = true; public Action<Muster, double> Aufgenommen; public bool NimmtAuf { get { return aufnahme != null; } } public double AufLang { get { var a = aufnahme; return a == null ? 0 : aufOffen ? Math.Min(a.Lang, Math.Max(Takt, Math.Ceiling((lauf.Pos - aufStart + .01) / Takt) * Takt)) : a.Lang; } } public double AufStart { get { return aufStart; } } public int AufToene { get { lock (schloss) return aufnahme == null ? 0 : aufnahme.Noten.Count + offen.Count; } }
    public void NimmAuf(Instrument i, double start, int takte) {
        Los(); Halt(); if (live != null) live.Raus(); ProbeAus(); LoopsAbwarten(); if (!bereit[Klickkanal]) Hinten(() => { k.WaehleAuf(Klickkanal, StudioKasten.Sets[0], .7); bereit[Klickkanal] = true; });
        lock (schloss) { aufStart = Math.Max(0, Math.Min(MaxLang - takte * Takt, start)); aufnahme = new Muster { Id = Muster.NeueId(), Name = i.Name, Mit = i, Lang = takte > 0 ? takte * Takt : MaxLang - aufStart }; aufOffen = takte <= 0; offen.Clear(); gehalten.Clear(); Anfang = aufStart; vorlauf = Takt; Grenzen(); will = true; } Version++; }
    double AufPos { get { return live != null && live.Laeuft ? live.AufPos : will ? -9 : vorlauf > 0 ? -vorlauf + Math.Min(0, Seitdem) : lauf.Pos - aufStart + Math.Min(.5, Zeit - letzteZeit) * bpm / 60; } }
    // Vom Keyboard gemeldet, siehe Klang.Mitschnitt
    public void Hoert(int typ, int a, int b) {
        lock (schloss) { if (live != null) live.Hoert(typ, a, b); FrageHoert(typ, a, b); if (NimmtMikro) return; if (typ == 11 && a == 64) { pedal = b >= 64; if (!pedal && aufnahme != null) { foreach (var t in gehalten) Los(t); gehalten.Clear(); } else if (!pedal) DazuPedal(); return; } if (aufnahme == null) { DazuHoert(typ, a, b); return; } double p = AufPos;
            if (typ == 9) { Los(a); gehalten.Remove(a); if (p < -.3) return; double t = Math.Max(0, ImTakt ? Math.Round(p * 4) / 4 : p); if (t > aufnahme.Lang - (ImTakt ? .2 : .05)) return; offen[a] = new LNote { T = t, Ab = p, M = a, V = b }; }
            else if (typ == 8) { if (pedal) gehalten.Add(a); else Los(a); } } }
    void Los(int taste) { LNote n; if (!offen.TryGetValue(taste, out n)) return; offen.Remove(taste); n.D = ImTakt ? Math.Max(.25, Math.Round((AufPos - n.Ab) * 4) / 4) : Math.Max(.08, AufPos - n.Ab); n.D = Math.Min(n.D, aufnahme.Lang - n.T); n.Ab = 0; n.M = Geschrieben(n.M + aufnahme.Mit.Lage, aufnahme); aufnahme.Noten.RemoveAll(x => x.M == n.M && x.T == n.T); foreach (var x in aufnahme.Noten) if (x.M == n.M && x.T < n.T && x.T + x.D > n.T) x.D = n.T - x.T; aufnahme.Noten.Add(n); }
    void AufnahmeEnde() { if (NimmtMikro) { MikroEnde(); return; } double bis = lauf.Pos - aufStart; foreach (var t in offen.Keys.ToList()) Los(t); var a = aufnahme; if (bis < a.Lang - .5) a.Lang = Math.Max(Takt, Math.Ceiling((bis - .5) / Takt) * Takt); a.Noten.RemoveAll(n => n.T >= a.Lang); foreach (var n in a.Noten) n.D = Math.Min(n.D, a.Lang - n.T); aufnahme = null; spielt = false; lauf.Still(); Anfang = aufStart; Version++; var f = Aufgenommen; if (f != null) f(a, aufStart); }
    public void AufnahmeFertig() { lock (schloss) if (aufnahme != null) { if (live != null && live.Laeuft) live.AufSchluss(); else if (vorlauf > 0 || will) { aufnahme = null; will = spielt = false; vorlauf = 0; lauf.Still(); Version++; } else AufnahmeEnde(); } }
    // Eine Loop-Spur als Baustein. Das Pedal wird in lange Töne übersetzt
    public static Muster AusLoop(Spur s, double laenge, int nr, List<LNote> noten) {
        var m = new Muster { Id = Muster.NeueId(), Name = "Loop: " + s.Mit.Name, Mit = s.Mit, Lang = laenge }; var ped = s.Regler.Where(x => x.Typ == 11 && x.A == 64).OrderBy(x => x.T).ToList();
        foreach (var n in noten) { double e = n.T + n.D; var vorher = ped.LastOrDefault(x => x.T <= e); if (vorher != null && vorher.B >= 64) { var los = ped.FirstOrDefault(x => x.T > e && x.B < 64); e = los == null ? laenge : los.T; } m.Noten.Add(new LNote { T = n.T, D = Math.Max(.1, Math.Min(e - n.T, laenge - .02)), M = n.M + s.Mit.Lage, V = n.V }); } return m; }

    // ---------- Speichern und Öffnen ----------
    static string Z(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
    static double Z(string s, double von, double bis) { var d = double.Parse(s, CultureInfo.InvariantCulture); if (!(d >= von - 1e-6 && d <= bis + 1e-6)) throw new FormatException(); return d; }
    static string Rein(string s) { return (s ?? "").Replace('|', ' ').Replace('\r', ' ').Replace('\n', ' '); }
    static string Wie(Instrument i) { return i.Kennung ?? (i.Gruppe == EigeneKlaenge.Gruppe ? "~" : "") + i.Name; } // ~ steht vor eigenen Klängen
    // Frühere Fassungen kannten nur 64 Takte. Wer nicht mehr braucht, bekommt weiter genau die, dahinter geht es in Viererschritten so weiter
    int HarmonieBis() { if (Ende > KurzTakte * Takt) return MaxTakte; for (int i = KurzTakte; i < MaxTakte; i++) if (Harmonie[i] != Harmonie[i - 4]) return MaxTakte; return KurzTakte; }
    public string Text() {
        var r = new StringBuilder(); r.AppendLine("KlavierStudio|1|" + Z(bpm) + "|" + Rein(Name)); if (Herkunft != "") r.AppendLine("herkunft|" + Herkunft); r.AppendLine("harmonie|" + string.Join("", Harmonie.Take(HarmonieBis()).Select(x => x.ToString()).ToArray())); TonartSchreib(r);
        foreach (var s in Spuren) r.AppendLine("spur|" + Z(s.Laut) + "|" + (s.Stumm ? 1 : 0) + "|" + Z(s.Hall) + "|" + Z(s.Echo) + "|" + Z(s.Schweben) + "|" + Z(s.Dumpf) + "|" + (s.Mit == null ? "" : Wie(s.Mit)) + "|" + (s.Set == null ? "" : Wie(s.Set)) + (s.Solo ? "|1" : ""));
        SpurenText(r); SyntheText(r); var m = Bausteine.Select(b => b.M).Distinct().ToList(); foreach (var x in m) MusterText(r, x);
        foreach (var b in Bausteine) { r.AppendLine("block|" + b.Spur + "|" + m.IndexOf(b.M) + "|" + Z(b.Start) + "|" + Z(b.Lang) + "|" + b.Stufen); FeinText(r, b); } TeileText(r); return r.ToString(); }
    static void MusterText(StringBuilder r, Muster x) { r.AppendLine("muster|" + x.Id + "|" + x.Art + "|" + (x.Folgt ? 1 : 0) + "|" + Z(x.Lang) + "|" + Wie(x.Mit) + "|" + Rein(x.Name)); foreach (var n in x.Noten) r.AppendLine("n|" + Z(n.T) + "|" + Z(n.D) + "|" + n.M + "|" + n.V); }
    bool MusterLies(string[] t, List<Muster> mu) {
        if (t[0] == "muster") { if (!new[] { "beat", "bass", "akkorde", "melodie", "eigen", "klang", "loop" }.Contains(t[2]) || t[1] == "") throw new FormatException(); mu.Add(new Muster { Id = t[1], Art = t[2], Folgt = t[3] == "1", Lang = Z(t[4], .25, MaxLang), Mit = Angeglichen(t[1], Finde(t[5])), Name = t[6] }); return true; }
        if (t[0] != "n") return false; if (mu.Count == 0) throw new FormatException(); mu[mu.Count - 1].Noten.Add(new LNote { T = Z(t[1], 0, MaxLang), D = Z(t[2], 0, MaxLang), M = (int)Z(t[3], 0, 200), V = (int)Z(t[4], 1, 127) }); return true; }
    // Eigene Bausteine für sich, in denselben Zeilen wie im Song
    public static string EigeneText(List<Muster> l) { var r = new StringBuilder(); r.AppendLine("KlavierBausteine|1"); foreach (var x in l) MusterText(r, x); return r.ToString(); }
    public List<Muster> EigeneLies(string text) { var mu = new List<Muster>(); var z = text.Split('\n').Select(x => x.TrimEnd('\r').Split('|')).Where(x => x[0] != "").ToArray(); if (z.Length == 0 || z[0][0] != "KlavierBausteine") throw new FormatException(); foreach (var t in z.Skip(1)) MusterLies(t, mu); return mu; }
    // Erst alles lesen und prüfen, dann den Song ersetzen. fremd: Datei oder Song von woanders, dann gilt dieselbe Grenze wie auf dem Server. Eigenes darf mehr, sonst käme jemand nicht mehr an seinen Song
    public const int HoechstToene = 40000;
    public void Lies(string text, bool fremd = false, bool raten = false) {
        if (dazu != null) Halt();
        var sp = new List<StudioSpur>(); var mu = new List<Muster>(); var bl = new List<Baustein>(); TeileDaten td; double b; string name, her; var h = new int[MaxTakte]; int ta; try {
            var z = text.Split('\n').Select(x => x.TrimEnd('\r').TrimStart('\uFEFF').Split('|')).Where(x => x[0] != "").ToArray(); if (z.Length == 0 || z[0][0] != "KlavierStudio") throw new FormatException(); b = Z(z[0][2], 20, 400); name = z[0][3]; ta = TonartAus(z); SyntheLies(z); her = z.Where(x => x[0] == "herkunft" && x.Length == 2 && x[1].Length == 10 && x[1].All(c => c >= 'a' && c <= 'z' || c >= '0' && c <= '9')).Select(x => x[1]).FirstOrDefault() ?? "";
            foreach (var t in z.Skip(1)) { if (t[0] == "harmonie") { if (t[1].Length != KurzTakte && t[1].Length != MaxTakte) throw new FormatException(); for (int i = 0; i < MaxTakte; i++) { h[i] = i < t[1].Length ? t[1][i] - '0' : h[i - 4]; if (h[i] < 0 || h[i] > 5) throw new FormatException(); } }
                else if (t[0] == "spur") { if (sp.Count >= MaxSpuren) throw new FormatException(); sp.Add(new StudioSpur { Laut = Z(t[1], 0, 2), Stumm = t[2] == "1", Hall = Z(t[3], 0, 1), Echo = Z(t[4], 0, 1), Schweben = Z(t[5], 0, 1), Dumpf = Z(t[6], 0, 1), Mit = t[7] == "" ? null : Finde(t[7]), Set = t[8] == "" ? null : Finde(t[8]), Solo = t.Length > 9 && t[9] == "1" }); }
                else if (MusterLies(t, mu)) { }
                else if (t[0] == "block") { var x = new Baustein { Spur = (int)Z(t[1], 0, MaxSpuren - 1), M = mu[(int)Z(t[2], 0, mu.Count - 1)], Start = Z(t[3], 0, 2 * MaxLang), Lang = Z(t[4], 0, 2 * MaxLang), Stufen = (int)Z(t[5], -28, 28) }; x.Lang = Math.Min(x.Lang, MaxLang - x.Start); /* frühere Fassungen konnten etwas über das Ende hinaus legen: kürzen, was ganz dahinter liegt, fällt unten weg */ bl.Add(x); } else FeinLies(t, sp, bl); }
            bl.RemoveAll(x => x.Lang < .01); /* frühere Fassungen konnten Bausteine beliebig klein teilen, solche Songs gehen auf */ if (sp.Count < MinSpuren || bl.Any(x => x.Spur >= sp.Count) || bl.Count > MaxSpuren * MaxLang * 4) throw new FormatException();
            // Ein paar Zeilen reichen für Milliarden Töne: viele Töne in einem winzigen Baustein, der sich über den ganzen Song wiederholt
            if (bl.Sum(x => Math.Ceiling(x.Lang / x.M.Lang) * x.M.Noten.Count * (x.Fein != null && x.Fein.Tempo > 1.5 ? 2 : 1)) > (fremd ? HoechstToene : 10 * HoechstToene)) throw new Exception(Spr.T("Er hat zu viele Töne.")); td = TeileAus(z, sp.Count);
        } catch (Exception e) { if (e is FormatException || e is IndexOutOfRangeException || e is ArgumentOutOfRangeException || e is OverflowException) throw new Exception(Spr.T("Die Datei ist beschädigt.")); throw; }
        lock (schloss) { Stille(); Spuren.Clear(); Spuren.AddRange(sp); TeileNimm(td); Bausteine.Clear(); Bausteine.AddRange(bl); Array.Copy(h, Harmonie, MaxTakte); tonart = ta; bpm = Math.Max(50, Math.Min(MaxBpm, b)); Name = name; Herkunft = her; if (BereichBis > MaxLang) BereichVon = BereichBis = -1; if (raten) Raten(); } Neu();
    }
    public void Leere() { Halt(); lock (schloss) { Bausteine.Clear(); Spuren.Clear(); for (int i = 0; i < 6; i++) Spuren.Add(new StudioSpur()); Name = Herkunft = ""; TeileNimm(null); tonart = 0; BereichVon = BereichBis = -1; Anfang = 0; } SetzeStimmung(0); Neu(); }

    // ---------- Als Musikdatei: ein eigener Klangmotor rechnet das ganze Lied, so schnell er kann ----------
    public byte[] AlsWav(Action<double> stand = null) {
        Studio2 t; LoopKlaenge.Warten = true; try { t = new Studio2(this); } finally { LoopKlaenge.Warten = false; } return t.Rechne(stand); }
    // Das Lied, wie es gerade ist: Eine Musikdatei braucht ihre Zeit, und so lange wird hier weitergebaut. Muss im Faden der Oberfläche geholt werden
    public Studio Festgehalten() { return new Studio(this); }
    Studio(Studio s) { var neu = new Dictionary<Muster, Muster>(); foreach (var m in s.Bausteine.Select(b => b.M).Distinct()) { var n = m.Kopie(); n.Id = m.Id; n.Sorte = m.Sorte; n.Paket = m.Paket; neu[m] = n; } Bausteine.AddRange(s.Bausteine.Select(b => new Baustein { M = neu[b.M], Spur = b.Spur, Stufen = b.Stufen, Start = b.Start, Lang = b.Lang, Fein = b.Fein })); foreach (var x in s.Spuren) { var y = x.Kopie(); y.Stumm = x.Stumm; y.Solo = x.Solo; Spuren.Add(y); } s.Harmonie.CopyTo(Harmonie, 0); bpm = s.bpm; tonart = s.tonart; Name = s.Name; TeileNimm(s.TeileJetzt()); TeileRichten(); }
#if NETZ
    // fertig: Nummer der Musikdatei auf der Seite oder ein Fehler
    public void AlsDatei(Action<double> stand, Func<bool> ab, Action<int, string> fertig) { Studio2 t; LoopKlaenge.Warten = true; try { t = new Studio2(this); } finally { LoopKlaenge.Warten = false; } new Thread(() => MitKlage(t.Schreib(stand, ab, fertig), e => fertig(0, e.Message))).Start(); }
    internal static IEnumerable<double> MitKlage(IEnumerable<double> l, Action<Exception> klage) { using (var e = l.GetEnumerator()) while (true) { double w; try { if (!e.MoveNext()) yield break; w = e.Current; } catch (Exception x) { klage(x); yield break; } yield return w; } } // sonst stünde „Musikdatei entsteht“ für immer da
#endif
    class Studio2 {
        readonly SEr[] f; readonly List<StudioSpur> spuren; readonly Teil[] teile; readonly double bpm, bis; readonly bool kante;
        public Studio2(Studio s) { var nr = VerteileFest(s); f = s.Toene((b, i) => nr[Schluessel(b, i)]); teile = s.Abschnitte(nr); bpm = s.bpm; bis = Math.Max(Takt, s.SongEnde); kante = s.HatIdeen; spuren = s.Spuren.Select(x => { var y = x.Kopie(); y.Stumm = Schweigt(s.Spuren, s.Spuren.IndexOf(x)); return y; }).ToList(); }
#if NETZ
        public IEnumerable<double> Schreib(Action<double> stand, Func<bool> ab, Action<int, string> fertig) {
            const int rate = 48000, fein = 80; Fs.NurSchreiben = true; Klang k; try { k = new Klang(false); } finally { Fs.NurSchreiben = false; } Fein.Filter(k); k.Tempo = bpm; foreach (var x in teile.GroupBy(x => x.K).Select(x => x.First())) { k.WaehleAuf(x.K, x.Mit, 1); k.WaehleAuf(x.K + EchoAb, x.Mit, 1); Effekte(k, x.K, spuren[x.Spur], x.Mit, x.Fein); } k.Laut(.5); var a = new Ablauf(k) { F = f, Spuren = spuren, Teile = teile, Bis = bis, Kante = kante, Tempo = () => bpm }; a.Stelle(0);
            var leer = new float[1]; int danach = 0; double seit = Stopwatch.Jetzt; while (danach < 8 * rate / fein) { a.Vor(fein / (double)rate * bpm / 60); Fs.fluid_synth_write_float(k.Synth, fein, leer, 0, 0, leer, 0, 0); if (a.Fertig) { danach++; if (!a.Klingt) break; } if (Stopwatch.Jetzt - seit > .008) { if (ab()) { Fs.delete_fluid_synth(k.Synth); fertig(0, null); yield break; } stand(Math.Min(1, a.Pos / bis) * .5); yield return 1; seit = Stopwatch.Jetzt; } }
            Fs.Rechne(k.Synth, x => stand(.5 + x / 2), fehler => fertig((int)k.Synth, fehler)); }
#endif
        public byte[] Rechne(Action<double> stand) {
            const int rate = 48000, happen = 4800, fein = 80; var stuecke = new List<float[]>(); double spitze = 0; using (var k = new Klang(false)) {
                Fein.Filter(k); k.Tempo = bpm; foreach (var x in teile.GroupBy(x => x.K).Select(x => x.First())) { k.WaehleAuf(x.K, x.Mit, 1); k.WaehleAuf(x.K + EchoAb, x.Mit, 1); Effekte(k, x.K, spuren[x.Spur], x.Mit, x.Fein); } k.Laut(.5); try { var a = new Ablauf(k) { F = f, Spuren = spuren, Teile = teile, Bis = bis, Kante = kante, Tempo = () => bpm }; a.Stelle(0); int still = 0, danach = 0; float[] l = new float[happen], r = new float[happen];
                while (danach < 80 && still < 5) { for (int i = 0; i < happen; i += fein) { a.Vor(fein / (double)rate * bpm / 60); Fs.fluid_synth_write_float(k.Synth, fein, l, i, 1, r, i, 1); } var s = new float[happen * 2]; double laut = 0; for (int i = 0; i < happen; i++) { s[2 * i] = l[i]; s[2 * i + 1] = r[i]; laut = Math.Max(laut, Math.Max(Math.Abs(l[i]), Math.Abs(r[i]))); } spitze = Math.Max(spitze, laut); stuecke.Add(s); if (a.Fertig) { danach++; still = laut < .004 && !a.Klingt ? still + 1 : 0; } if (stand != null && stuecke.Count % 10 == 0) stand(Math.Min(1, a.Pos / bis)); }
                } finally { Fs.delete_fluid_synth(k.Synth); } }
            var o = new MemoryStream(); double g = 1; Begrenzer.Rechne(stuecke, spitze); using (var w = new BinaryWriter(o)) { Wav.Kopf(w, rate, 2, stuecke.Count * happen); var puffer = new byte[happen * 4]; for (int n = 0; n < stuecke.Count; n++) { var s = stuecke[n]; int rest = Math.Max(0, n - (stuecke.Count - 5)); for (int i = 0; i < s.Length; i++) { int v = (int)(s[i] * g * 32767 * (1 - (n >= stuecke.Count - 5 ? (rest + i / (double)s.Length) / 5 : 0))); puffer[2 * i] = (byte)v; puffer[2 * i + 1] = (byte)(v >> 8); } w.Write(puffer); stuecke[n] = null; } w.Flush(); return o.ToArray(); } }
    }
    public void Dispose() { ende = true; if (faden != null) faden.Join(200); }
}
}
