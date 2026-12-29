// Räume, der Teil fürs DJ-Set: die gemeinsame Uhr, was gestartet wird, Griffe, der gemeinsame Drop, die Klaviatur
//
// Der Wirt sagt, welcher Schlag gerade ist. Wie weit seine Uhr von der eigenen weg ist, verrät der Hin- und Rückweg kurzer Fragen; die schnellste Antwort zählt, weil sie am wenigsten unterwegs war.
// Alles, was klingt, nennt seinen Schlag. So setzt es überall an derselben Stelle ein, und wer es zu spät erfährt, springt an der richtigen Stelle hinein
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Raum {
    // ---------- Die Uhr ----------
    readonly List<double[]> messungen = new List<double[]>(); double versatz; public bool HatUhr { get { return BinWirt || messungen.Count > 0; } } public double Umweg { get { return messungen.Count == 0 ? 0 : messungen.Min(x => x[0]); } } public double Versatz { get { return versatz; } } // Uhr vom Wirt minus eigene
    double gZeit, gSchlag, gBpm = 104, wSchlag = -1, wBpm, tempoWunsch = -1; bool gleis; double wirtZ, wirtS, wirtB = -1, wirtWs = -1, wirtWb;
    void Gleisbau() { if (!Dj) return; gZeit = Jetzt; gSchlag = P.Laeuft ? P.Schlag : 0; gBpm = s.Bpm; wSchlag = -1; gleis = true; P.Anker(gZeit, gSchlag); }
    public double SchlagBei(double z) { double x = gSchlag + (z - gZeit) * gBpm / 60; return wSchlag >= 0 && x > wSchlag ? wSchlag + (x - wSchlag) * wBpm / gBpm : x; } public double Schlag { get { return SchlagBei(Jetzt); } }
    string TaktSatz() { return "takt" + C + Siegel() + C + leuteNr + (Dj ? C + Z(gZeit) + C + Z(gSchlag) + C + Z(gBpm) + C + Z(wSchlag) + C + Z(wBpm) + C + P.Lage() : ""); }
    void TaktLies(string[] f) {
        if (f[1].Length != 128) throw new FormatException(); if (Dj) { wirtZ = Zahl(f[3], -1e9, 1e9); wirtS = Zahl(f[4], -1e6, 1e9); wirtB = Zahl(f[5], 50, Studio.MaxBpm); wirtWs = Zahl(f[6], -1, 1e9); wirtWb = Zahl(f[7], 0, Studio.MaxBpm); if (wirtWs >= 0 && wirtWb < 50) throw new FormatException(); Stellen(); Vergleiche(f[8]); }
        var mein = Siegel(); int m = 0; for (int i = 0; i < 16; i++) if (string.CompareOrdinal(mein, i * 8, f[1], i * 8, 8) != 0) m |= 1 << i; if (Wo != Ort.Drin || m == 0 || Jetzt - teileZuletzt < 1.5) { ungleich = 0; return; } if (++ungleich >= 2) { ungleich = 0; Bitte("bitte" + C + m, true); } } int ungleich;
    void Stellen() { if (!Dj || BinWirt || messungen.Count == 0 || wirtB < 0) return; double z = Jetzt; messungen.RemoveAll(x => z - x[2] > 150 && messungen.Count > 1); var gut = messungen.OrderBy(x => x[0] + (z - x[2]) * .0003).Take(3).ToList(); double best = gut[0][0] + (z - gut[0][2]) * .0003; versatz = gut.Where(x => x[0] + (z - x[2]) * .0003 < best + .01).Average(x => x[1]); gZeit = wirtZ - versatz; gSchlag = wirtS; gBpm = wirtB; wSchlag = wirtWs; wBpm = wirtWb; gleis = true; }
    void TempoAb(double bpm) { double z = Jetzt; if (wSchlag >= 0) { tempoWunsch = bpm; return; } tempoWunsch = -1; bpm = Math.Max(50, Math.Min(Studio.MaxBpm, bpm)); if (Math.Abs(bpm - gBpm) < .01) return; wSchlag = Math.Ceiling(SchlagBei(z + .45)); wBpm = bpm; bestellt = -1; taktWieder = 0; Bitte(TaktSatz(), true); } double bestellt = -1;

    // ---------- Was andere am Pult tun ----------
    const double Weit = 80; double Bei(string t) { double b = Zahl(t, 0, 1e9), j = Schlag; if (gleis && (b < j - Weit || b > j + Weit)) throw new FormatException(); return b; }
    double pultZuletzt = -9, dropHalt = -1, dropSeit; int anders; int szeneVon = -1, szeneReihe = -1; double szeneBei = -1;
    void SpielSatz(Mitglied v, string[] f, bool wirt) { switch (f[0]) {
        case "an": { int sp = Ganz(f[1], 0, Studio.MaxSpuren - 1), r = Ganz(f[2], -2, Studio.Pult.Reihen - 1); double b = r == -2 ? 0 : Bei(f[3]); if (!Darf(v.Nr, sp) || Wo != Ort.Drin) return; pultZuletzt = Jetzt; Erst(sp, r); if (r == -2) { if (P.Soll(sp) != -2) P.Lass(sp); } else P.Schalte(sp, r, b); if (r >= 0) Getippt(v.Nr, sp, r); return; }
        case "szene": { int r = Ganz(f[1], -1, Studio.Pult.Reihen - 1); double b = Bei(f[2]); if (Wo != Ort.Drin) return; if (szeneBei > Schlag && (szeneBei < b || szeneBei == b && szeneVon <= v.Nr) && szeneVon != v.Nr) return; Szene(v.Nr, r, b); return; } // wer zuerst da ist, ist dran
        case "griff": { if (Array.IndexOf(Studio.Pult.Griffe, f[1]) < 0 || f[1] == "tempo" || f[1] == "drop" || f[1] == "bremse" && !Alle && !wirt) return; double w = Zahl(f[2], -2, 2); v.Regler[f[1]] = w; P.Griff(f[1], w, false); if (f[1] == "bremse") pultZuletzt = Jetzt; return; }
        case "tempo": if (BinWirt) TempoAb(Zahl(f[1], 50, Studio.MaxBpm)); return;
        case "taste": { int n = Ganz(f[1], 0, Studio.Pult.Tasten - 1); double b = Bei(f[2]); if (Wo != Ort.Drin || P.Taste(n) == null) return; b = Math.Round(b * 4) / 4; double frueh = Schlag + .1; while (b < frueh) b++; P.Schlage(n, b); return; }
        case "drop": { bool an = f[1] == "1"; if (an != v.Haelt) { v.Haelt = an; Gehalten(); } return; }
        case "dropaus": if (wirt) { double b = Bei(f[1]); dropHalt = -1; dropLeer = -1; P.DropEnde(b); foreach (var m in Leute) m.Haelt = false; ichHalte = false; Neu(); } return;
        case "ton": Toene(v, f); return; } }
    // Die Kachel gibt es schon, sie ist hier nur noch nicht gezeichnet
    void Erst(int spur, int reihe) { RaumTeil t; if (dreckig && reihe >= 0 && P.Kachel(spur, reihe) == null && stand.TryGetValue("b:" + spur + ":" + Z(reihe * Studio.Pult.Fach), out t) && t.Text != "") Zeichne(); }
    void Szene(int wer, int reihe, double b) { szeneVon = wer; szeneReihe = reihe; szeneBei = b; pultZuletzt = Jetzt; if (reihe >= 0) { if (dreckig) Zeichne(); P.Starte(reihe, b); } else P.AllesAus(b); SzeneKommt(wer, reihe); Neu(); }
    public int SzeneVon { get { return szeneBei > Schlag ? szeneVon : -1; } } public int SzeneReihe { get { return szeneReihe; } } public double SzeneIn { get { return szeneBei - Schlag; } } // in so vielen Schlägen
    // Eine Szene kommt mindestens einen Takt später, damit alle es kommen sehen. Steht schon eine an, zählt kein zweiter Wunsch
    bool WillSzene(int reihe) { if (Wo != Ort.Drin || !gleis) return true; double j = Schlag; if (szeneBei > j) { Sag("dran", szeneVon); return true; } bool still = !P.Klingt; double ra = P.SzenenRaster, b = still ? Math.Ceiling((SchlagBei(Jetzt + .4)) / 4) * 4 : Math.Ceiling((j + 4 - .12) / ra) * ra; if (still && Math.Ceiling(b / 16) * 16 - j < 5) b = Math.Ceiling(b / 16) * 16; if (reihe >= 0 && !P.HatWas(reihe)) return true; if (Abgleich()) dringend = true; Bitte("szene" + C + reihe + C + Z(b), true); Szene(Ich, reihe, b); return true; }
    bool WillGriff(string was, double w) { if (Wo != Ort.Drin) return false; if (was == "tempo") { if (BinWirt) TempoAb(w); else Regler("tempo", "tempo" + C + Z(w)); return true; } if (was == "drop") { HalteDrop(w > .5); return true; } if (was == "bremse" && !Alle && !BinWirt) { Sag("bremse", Wirt); return true; } return false; }
    void Gegriffen(string was, double w) { if (Wo != Ort.Drin || was == "tempo" || was == "drop") return; if (was == "bremse") { pultZuletzt = Jetzt; Bitte("griff" + C + was + C + "1", true); } else { Regler(was, "griff" + C + was + C + Z(w)); if (was == "stotter") dringend = true; } }
    double Griffstand(string g) { return g == "filter" ? P.Filter : g == "hall" ? P.Hall : g == "echo" ? P.Echo : P.Blende; }
    void Geschaltet(int spur, int reihe, double b) { lock (vomPult) vomPult.Add(new[] { 0, spur, reihe, b }); } void Geschlagen(int nr) { lock (vomPult) vomPult.Add(new[] { 1, nr, 0, Schlag }); } readonly List<double[]> vomPult = new List<double[]>(); // aus dem Schloss heraus, vielleicht aus einem anderen Faden

    // Zweimal hintereinander läuft beim Wirt etwas anderes als hier, und keiner hat gerade etwas gestartet: Dann gilt der Wirt
    void Vergleiche(string lage) { if (Wo != Ort.Drin || lage.Length > 900) return; if (!erstLage) { if (messungen.Count == 0) return; P.Anker(gZeit, gSchlag); erstLage = true; P.LageLies(lage); return; } Func<string, string[]> an = t => t.Split(';')[0].Split(',').Select(x => { var y = x.Split(':'); return y[0]; }).ToArray(); var a = an(lage); var b = an(P.Lage()); if (Jetzt - pultZuletzt < 3 || a.SequenceEqual(b)) { anders = 0; return; } if (++anders >= 2) { anders = 0; P.LageLies(lage); } } bool erstLage;

    // ---------- Der gemeinsame Drop: Jeder hält den Knopf, mit jedem mehr baut es sich weiter auf, und wenn alle loslassen, kommt alles auf einmal wieder ----------
    bool ichHalte; double dropLeer = -1; public bool IchHalte { get { return ichHalte; } } public int Halter { get { return Leute.Count(m => m.Haelt); } } public bool DropLaeuft { get { return dropHalt >= 0; } }
    public void HalteDrop(bool an) { if (an == ichHalte || Wo != Ort.Drin || an && !P.Klingt) return; ichHalte = an; var ich = Selbst; if (ich != null) ich.Haelt = an; Bitte("drop" + C + (an ? 1 : 0), true); Gehalten(); }
    void Gehalten() { int n = Halter, von = Math.Max(1, Leute.Count(m => m.Drin && !m.Wackelt)); if (n > 0) { if (dropHalt < 0) { dropHalt = Schlag; P.Schlagklang(); P.DropAn(dropHalt); } dropLeer = -1; P.DropDeckel = von == 1 ? 1 : .4 + .6 * n / von; } else if (dropHalt >= 0 && dropLeer < 0) dropLeer = Jetzt; Neu(); }
    void DropTakt(double z) { if (dropHalt < 0) return; if (Halter == 0 && dropLeer < 0) dropLeer = z; bool lang = Schlag - dropHalt > 32; if (BinWirt && (dropLeer >= 0 || lang)) { double b = Math.Ceiling(SchlagBei(z + (Anzahl > 1 ? .3 : .02))); Bitte("dropaus" + C + Z(b), true); dropHalt = dropLeer = -1; ichHalte = false; foreach (var m in Leute) m.Haelt = false; P.DropEnde(b); Neu(); } else if (!BinWirt && (dropLeer >= 0 && z - dropLeer > 2 || Schlag - dropHalt > 40)) { dropHalt = dropLeer = -1; ichHalte = false; P.DropEnde(Math.Ceiling(Schlag)); Neu(); } }

    // ---------- Klaviatur: bei den anderen genau einen Umlauf der Akkorde später ----------
    class Taste { public double Von; public int Ton, V, Akkord; } class Kommend { public int Fach, Ton, V, Akkord; public double Bei, Lang; public Instrument I; } readonly Dictionary<int, Taste> offen = new Dictionary<int, Taste>(); readonly List<string> toene = new List<string>(); readonly List<Kommend> kommend = new List<Kommend>(); Instrument spielt; double tonZeit; public const double Umlauf = 16; readonly List<double[]> gespielt = new List<double[]>(); public Func<Instrument> Klaviatur = () => null; public Func<string, Instrument> Such = n => null; public Action<int> Spielt = nr => { };
    // Vom Keyboard gemeldet, siehe Klang.Mitschnitt. Kommt aus dem Faden vom Keyboard
    public void Hoert(int typ, int a, int b) { if (!Dj || Wo != Ort.Drin || typ != 8 && typ != 9) return; lock (vomPult) if (gespielt.Count < 500) gespielt.Add(new[] { typ, a, b, Jetzt }); }
    void SpielTakt(double z) {
        double[][] g; lock (vomPult) { g = gespielt.ToArray(); gespielt.Clear(); } if (g.Length > 0) { var i = Klaviatur(); if (i != null && Leute.Count > 1 && P.Laeuft) { if (i != spielt) { SendeToene(); offen.Clear(); spielt = i; } foreach (var x in g) { int k = (int)x[1]; double sch = SchlagBei(x[3]); Taste t; if (offen.TryGetValue(k, out t)) { offen.Remove(k); if (toene.Count < 60) toene.Add(Z(Math.Round(t.Von, 3)) + ":" + Z(Math.Round(Math.Max(.05, Math.Min(16, sch - t.Von)), 3)) + ":" + t.Ton + ":" + t.V + ":" + t.Akkord); } if (x[0] == 9 && x[2] > 0) offen[k] = new Taste { Von = sch, Ton = Math.Max(0, Math.Min(127, k + i.Lage)), V = (int)x[2], Akkord = P.Akkord(sch) }; } } }
        // Wer eine Taste lange liegen lässt, soll trotzdem rechtzeitig drüben sein
        foreach (var x in offen.Where(x => SchlagBei(z) - x.Value.Von > 10).ToList()) { offen.Remove(x.Key); toene.Add(Z(Math.Round(x.Value.Von, 3)) + ":10:" + x.Value.Ton + ":" + x.Value.V + ":" + x.Value.Akkord); } if (toene.Count > 0 && (z - tonZeit > 1 || toene.Count > 40)) SendeToene();
        for (int i = kommend.Count - 1; i >= 0; i--) { var x = kommend[i]; if (x.Bei - SchlagBei(z) > .8) continue; kommend.RemoveAt(i); int ton = s.Heran(x.Ton, x.Akkord, P.Akkord(x.Bei)); P.GastTon(x.Fach, s.TasteFuer(ton, x.I), x.V, x.Bei, x.Lang); } }
    void SendeToene() { if (toene.Count == 0 || spielt == null) return; var n = spielt.Gruppe == EigeneKlaenge.Gruppe || !Stuecke.Klaenge.Contains(spielt.Name) ? Stuecke.Ersatzton : spielt.Name; Bitte("ton" + C + n + C + string.Join(",", toene.ToArray())); toene.Clear(); tonZeit = Jetzt; }
    void Toene(Mitglied v, string[] f) { if (Wo != Ort.Drin || !Stuecke.Klaenge.Contains(f[1])) return; var i = Such(f[1]); if (i == null || i.Datei == null) return; int n = 0; bool neu = false; double j = Schlag; foreach (var x in f[2].Split(',')) { if (++n > 64 || kommend.Count > 600) break; var y = x.Split(':'); if (y.Length != 5) throw new FormatException(); double b = Zahl(y[0], 0, 1e9); var k = new Kommend { Fach = v.Tier, Bei = b + Umlauf, Lang = Zahl(y[1], .01, 16), Ton = Ganz(y[2], 0, 127), V = Ganz(y[3], 1, 127), Akkord = Ganz(y[4], 0, 5), I = i }; if (k.Bei < j - .2 || k.Bei > j + 40) continue; kommend.Add(k); neu = true; } if (neu) { P.Gast(v.Tier, i); Spielt(v.Nr); } }

    // ---------- Anschließen ----------
    Action<int, int, double> altGeschaltet; Action<string, double> altGegriffen; Action<int> altGeschlagen;
    void Haken() { s.ImRaum = this; if (!Dj) return; altGeschaltet = P.Geschaltet; altGegriffen = P.Gegriffen; altGeschlagen = P.Geschlagen; P.Geschaltet += Geschaltet; P.Gegriffen += Gegriffen; P.Geschlagen += Geschlagen; P.VorGriff = WillGriff; P.VorSzene = WillSzene; P.Darf = sp => Wo != Ort.Drin || Darf(sp); if (!BinWirt && !(Ich == 0 && Wirt == 0)) { s.Halt(); P.Griff("filter", 0, false); P.Griff("hall", 0, false); P.Griff("echo", 0, false); P.Griff("blende", 0, false); } }
    void Loesen() { if (s.ImRaum != this) return; s.ImRaum = null; if (!Dj) return; P.Geschaltet = altGeschaltet; P.Gegriffen = altGegriffen; P.Geschlagen = altGeschlagen; P.VorGriff = null; P.VorSzene = null; P.Darf = null; P.Ruhig = false; if (dropHalt >= 0) P.DropEnde(Math.Ceiling(Schlag)); P.Griff("stotter", 0, false); P.DropDeckel = 1; P.AnkerLos(); }
    void PultTakt(double z) {
        if (!gleis) return; if (wSchlag >= 0) { if (bestellt != wSchlag) { bestellt = wSchlag; if (P.Laeuft) P.TempoBei(wSchlag, wBpm); } double x = gSchlag + (z - gZeit) * gBpm / 60; if (x >= wSchlag) { gZeit += (wSchlag - gSchlag) * 60 / gBpm; gSchlag = wSchlag; gBpm = wBpm; wSchlag = -1; if (!BinWirt) { wirtZ = gZeit + versatz; wirtS = gSchlag; wirtB = gBpm; wirtWs = -1; } umgestellt = z; if (BinWirt && tempoWunsch > 0) TempoAb(tempoWunsch); } }
        if (Math.Abs(s.Bpm - gBpm) > .001 && wSchlag < 0) { if (!P.Laeuft || z - umgestellt > .4) { s.SetzeTempo(gBpm); s.LoopsNach(); } } else if (Math.Abs(s.Bpm - gBpm) < .001) { P.Anker(gZeit, gSchlag); s.LoopsNach(); }
        double[][] v; lock (vomPult) { v = vomPult.ToArray(); vomPult.Clear(); } if (v.Length > 0 && Wo == Ort.Drin) { pultZuletzt = z; Abgleich(); foreach (var x in v) if (x[0] == 1) Bitte("taste" + C + (int)x[1] + C + Z(x[3]), true); else if (x[1] >= 0) Bitte("an" + C + (int)x[1] + C + (int)x[2] + C + Z(Math.Max(0, x[3])), true); }
        if (Wo == Ort.Drin) { DropTakt(z); SpielTakt(z); } } double umgestellt = -9;
}
}
