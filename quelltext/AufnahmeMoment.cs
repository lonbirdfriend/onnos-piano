// „Mach was mit deiner Stimme“: ein Geräusch, höchstens drei Sekunden, und gleich danach spielt es als kleines Stück: schlichter Beat, der Klang tief als Bass, der Klang hoch als Melodie.
// Alles liegt als gewöhnliche Bausteine auf drei Spuren. Die Oberfläche dazu ist MomentAnsicht in AufnahmeAnsicht.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klavier {
// Die eine Stelle, an der aus einer Aufnahme ein Instrument wird. Ab Werk der einfache Weg: auf das nächste C gestimmt, ein Klang auf allen Tasten
class Gestimmt { public Instrument Mit; public int Hoch, Tief, Grund = 60; } // Hoch, Tief: so viele Tasten daneben spielen Melodie und Bass, damit sie in einer guten Lage klingen. Grund: die Taste, auf der es klingt wie aufgenommen
static class KlangNaht {
    public const string Instrument = "instrument", Schlagzeug = "schlagzeug", Lassen = "lassen";
    public static Func<string, Wav, Gestimmt> AlsInstrument = Einfach; public static Func<Wav, Wandel, string> Erkenne = (w, x) => !x.IstMelodie && x.Schlag.Count >= 3 && x.Einsaetze.Count >= 3 ? Schlagzeug : Instrument;
    public static double Ton(Wav w) { double je; var f = Klangkunst.Grundton(w, out je); var l = f.Where(x => x > 0).OrderBy(x => x).ToArray(); return l.Length < 7 || l.Length < f.Length * .3 ? -1 : 69 + 12 * Math.Log(l[l.Length / 2] / 440, 2); } // -1 = keine klare Höhe
    static Gestimmt Einfach(string name, Wav w) {
        double t = Ton(w); int c = t < 0 ? 60 : Math.Max(36, Math.Min(84, (int)Math.Round(t / 12) * 12)); var g = w; if (t >= 0) { double r = Math.Pow(2, (c - t) / 12); g = Klangkunst.Pegel(new Wav { Rate = w.Rate, D = Klangkunst.Umrechnen(w.D, r, Math.Max(64, (int)(w.D.Length / r))) }); }
        return new Gestimmt { Mit = EigeneKlaenge.Hole(EigeneKlaenge.Ablegen(g, Spr.F("{0} gestimmt", name))), Hoch = c >= 84 ? -12 : c <= 36 ? 12 : 0, Tief = Math.Max(0, 60 - c) }; }
}

class Moment {
    public enum Lage { Bereit, Wartet, Hoert, Rechnet, Spielt, Klage } public const double Laengste = 3, Ruhe = .55, Geduld = 8, Takte = 4;
    readonly Studio s; readonly Klang k; readonly List<Instrument> instrumente; AufnahmeBand band; int lauf; double seit, pos, still, boden, hoch, ab, endeUhr; bool offen; Wav ganz, stueck; Wandel wandel; string rohName; Gestimmt satz; readonly List<string> angelegt = new List<string>(); readonly List<Baustein> meine = new List<Baustein>(); int[] spuren; double start; bool gemerkt, leer, bereich; int melodie;
    public Lage Ist { get; private set; } public string Text { get; private set; } public string Grund { get; private set; } public string Art { get; private set; } public string Vorschlag { get; private set; } public double Pegel { get { var b = band; return b == null ? 0 : b.Pegel; } } public bool MikroOffen { get { return band != null; } } public bool HatGehoert { get { return offen; } }
    public double Stand { get { return !offen ? 0 : Math.Min(1, (pos - ab) / Laengste); } } public double Dauer { get; private set; } // von der letzten Probe bis zum ersten Ton, in Sekunden
    public Action<Instrument> Spielbar; public Action Geaendert; public Wav Klang_ { get { return ganz; } } public IEnumerable<Baustein> Bausteine { get { return meine; } }
    public Moment(Studio s, Klang k, List<Instrument> instrumente) { this.s = s; this.k = k; this.instrumente = instrumente; }
    void Sag(Lage l, string text = null, string grund = null) { Ist = l; Text = text; Grund = grund; seit = s.UhrJetzt; }

    // ---------- Aufnehmen, bis es still wird ----------
    public void Los() {
        MikroZu(); int nr = ++lauf; s.Halt(); s.ProbeAus(); if (meine.Count > 0) { Raeume(); s.Neu(); if (Geaendert != null) Geaendert(); } Weg(null); offen = false; still = 0; pos = -1; boden = 1; hoch = 0; band = new AufnahmeBand(() => s.UhrJetzt);
#if NETZ
        Mikrofon.Klage = t => { if (nr == lauf && band != null) { MikroZu(); Sag(Lage.Klage, t, "mikro"); } };
#endif
        var f = band.Los(); if (f != null) { MikroZu(); Sag(Lage.Klage, f, "mikro"); return; } Sag(Lage.Wartet); }
    void MikroZu() { var b = band; band = null; if (b != null) { b.Dispose(); b.Leere(); } }
    public void Takt() {
        if (Ist == Lage.Rechnet && endeUhr > 0 && s.Spielt && !s.Wartet) { Dauer = s.UhrJetzt - endeUhr; endeUhr = 0; Sag(Lage.Spielt); if (Geaendert != null) Geaendert(); return; }
        var b = band; if (b == null) return; double j = s.UhrJetzt; if (b.Weg && !b.Da) { MikroZu(); Sag(Lage.Klage, Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."), "mikro"); return; }
        if (!b.Da) {
#if !NETZ
            if (j - seit > 4) { MikroZu(); Sag(Lage.Klage, Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."), "mikro"); }
#endif
            return; }
        if (Ist == Lage.Wartet) Sag(Lage.Hoert); if (Ist != Lage.Hoert) return; const double st = .05; if (pos < 0) pos = b.Anfang + .15; /* beim Aufmachen knackst es gern */
        while (pos + st <= b.Bis) {
            float l = b.Laut(pos, pos + st); pos += st; if (!offen) { if (l > Math.Max(.02, boden * 4) || l > .25) { offen = true; ab = pos - st; hoch = l; still = 0; } else boden = Math.Min(boden, Math.Max(.001, l)); continue; }
            hoch = Math.Max(hoch, l); if (l < Math.Max(.01, Math.Max(hoch * .1, Math.Min(hoch * .4, boden * 2.5)))) still += st; else still = 0; if (still >= Ruhe || pos - ab >= Laengste) { Nimm(b, ab - .1, pos - Math.Max(0, still - .15)); return; } }
        if (b.Weg && offen) { Nimm(b, ab - .1, b.Bis); return; } if (!offen && j - seit > Geduld) { bool ganzStill = b.Lautestes < .0005f; MikroZu(); Sag(Lage.Klage, Spr.T(ganzStill ? "Vom Mikrofon kam nur Stille. Vielleicht ist es stumm geschaltet?" : "Ich habe nichts gehört. Mach ruhig Krach."), "stumm"); } }
    public void Stopp() { var b = band; if (Ist == Lage.Hoert && offen) Nimm(b, ab - .1, b.Bis); else { lauf++; MikroZu(); if (Ist == Lage.Wartet || Ist == Lage.Hoert) Sag(Lage.Bereit); } }
    void Nimm(AufnahmeBand b, double von, double bis) { var w = b.Stueck(von, bis - von); endeUhr = s.UhrJetzt; MikroZu(); int nr = ++lauf; Sag(Lage.Rechnet); Nebenbei.Rechne(Rechne(w), () => nr == lauf, f => { if (ganz == null || f != null) { endeUhr = 0; Sag(Lage.Klage, Spr.T(f == null ? "Da war fast nichts zu hören. Geh näher ans Mikrofon und versuch es noch einmal." : "Das hat nicht geklappt. Versuch es noch einmal."), "stumm"); return; } Leg(); }); }
    IEnumerable<double> Rechne(Wav w) {
        ganz = w.Fertig(); if (ganz == null) yield break; yield return .1; wandel = new Wandel(ganz) { Bpm = s.Bpm, Verschub = s.Versatz }; foreach (var x in wandel.Rechne()) yield return x;
        stueck = ganz; if (wandel.Teile >= 2) { double von, bis; wandel.EinStueck(out von, out bis); int a = (int)(von * ganz.Rate), z = Math.Min(ganz.D.Length - a, (int)((bis - von) * ganz.Rate)); if (z > ganz.Rate / 20) { var d = new float[z]; Array.Copy(ganz.D, a, d, 0, z); int weich = Math.Min(z / 4, ganz.Rate / 60); for (int i = 0; i < weich; i++) d[z - 1 - i] *= i / (float)weich; for (int i = 0; i < Math.Min(60, z / 4); i++) d[i] *= i / 60f; stueck = Klangkunst.Pegel(new Wav { D = d, Rate = ganz.Rate }); } } double je; Klangkunst.Grundton(stueck, out je); yield return 1; } // die Tonhöhe merkt sich die Klangwerkstatt, gleich danach ist sie sofort da

    // ---------- In den Song ----------
    void Leg() {
        try { rohName = EigeneKlaenge.Ablegen(ganz, Spr.T("Mein Klang")); angelegt.Add(rohName); satz = KlangNaht.AlsInstrument(rohName, stueck); if (satz.Mit.Name != rohName && EigeneKlaenge.Meiner(satz.Mit)) angelegt.Add(satz.Mit.Name); var au = satz.Mit.Synth == null ? null : satz.Mit.Synth.Aufnahme; if (au != null && !angelegt.Contains(au)) angelegt.Add(au); } catch (Exception e) { endeUhr = 0; Weg(null); Sag(Lage.Klage, Spr.F("Speichern ging nicht. {0}", e.Message), "datei"); return; }
        Vorschlag = KlangNaht.Erkenne(ganz, wandel); if (!gemerkt) { s.Merke(); gemerkt = true; } leer = s.Bausteine.Count == 0; if (!Platz()) { endeUhr = 0; Weg(null); Sag(Lage.Klage, Spr.T("Der Song ist randvoll. Mach erst eine Spur frei oder fang einen neuen an."), "platz"); return; }
        if (leer) { s.SetzeStimmung(0); s.SetzeKreis(true); if (EigeneMelodie || EigenerBeat) { double t = EigeneMelodie ? wandel.MelodieBpm : wandel.SchlagBpm; while (t < 72) t *= 2; while (t > 150) t /= 2; if (Math.Abs(t - s.Bpm) > 3) s.SetzeTempo(Math.Round(t)); } if (EigeneMelodie) Begleite(); }
        s.SetzeBereich(leer ? -1 : start, leer ? -1 : start + 16); bereich = !leer; melodie = 0; Art = null; Waehle(Vorschlag); s.Springe(start); s.Spiele(); if (Spielbar != null) Spielbar(satz.Mit); }
    bool EigeneMelodie { get { return wandel.IstMelodie && wandel.Melodie.Count >= 3; } } bool EigenerBeat { get { return !wandel.IstMelodie && wandel.Schlag.Count >= 3; } }
    bool Platz() {
        double ende = s.Bausteine.Count == 0 ? 0 : s.Bausteine.Max(b => b.Ende); start = Math.Ceiling(ende / 4 - 1e-6) * 4; if (start + 16 > Studio.MaxLang) return false; var l = Enumerable.Range(0, s.Spuren.Count).Where(i => s.Bausteine.All(b => b.Spur != i) && s.Spuren[i].Mit == null && s.Spuren[i].Set == null).Take(3).ToList();
        while (l.Count < 3 && s.Spuren.Count < Studio.MaxSpuren) { s.Spuren.Add(new StudioSpur()); l.Add(s.Spuren.Count - 1); } foreach (int i in Enumerable.Range(0, s.Spuren.Count)) if (l.Count < 3 && !l.Contains(i) && s.Spuren[i].Mit == null && s.Spuren[i].Set == null) l.Add(i); if (l.Count < 3) return false; l.Sort(); spuren = l.ToArray(); return true; }
    void Raeume() { foreach (var b in meine) s.Bausteine.Remove(b); meine.Clear(); }
    void Dazu(int nr, Muster m, double ab = 0, double lang = 16) { var b = new Baustein { M = m, Spur = spuren[nr], Start = start + ab, Lang = lang }; meine.Add(b); s.Bausteine.Add(b); }
    // Eins der drei Bilder. Läuft die Musik, wechselt es mitten im Takt
    public void Waehle(string art) {
        if (satz == null || art == Art) return; Art = art; Bau(); }
    public void AndereMelodie() { melodie++; if (Art != KlangNaht.Instrument) Art = KlangNaht.Instrument; Bau(); } public int MelodieZahl { get { return Motive().Count; } }
    void Bau() {
        Raeume(); if (Art == KlangNaht.Instrument) { Dazu(0, Beat("36:X.......X.......X.......X.x.....", "38:....X.......X.......X.......X...", "42:x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.xx")); Dazu(1, Bass()); Dazu(2, Melodie()); }
        else if (Art == KlangNaht.Schlagzeug) { Dazu(0, Beat("36:X.......X.......", "42:..x...x...x...x.")); Dazu(1, Trommel()); Dazu(2, FertigerBass()); }
        else { Dazu(0, Beat("36:X.......X.......X.......X.x.....", "38:....X.......X.......X.......X...", "42:x.x.x.x.x.x.x.x.x.x.x.x.x.x.x.xx")); double lang = Math.Min(8, Math.Max(1, Math.Ceiling(ganz.Sekunden * s.Bpm / 60 - .05))), je = lang <= 2 ? 4 : 8; var i = EigeneKlaenge.Hole(rohName); var m = new Muster { Id = "k-" + rohName, Name = rohName, Art = "klang", Sorte = "klang", Mit = i, Lang = lang, Noten = new List<LNote> { new LNote { T = 0, D = lang, M = 60, V = 100 } } }; for (double t = 0; t < 16; t += je) Dazu(1, m, t, lang); Dazu(2, FertigerBass()); }
        s.Spuren[spuren[0]].Laut = .62; s.Neu(); if (Geaendert != null) Geaendert(); }
    static Muster Beat(params string[] zeilen) { double lang; var n = StudioKasten.Beat(zeilen, out lang); return new Muster { Id = Muster.NeueId(), Name = Spr.T("Schlichter Beat"), Art = "beat", Lang = lang, Mit = StudioKasten.Sets[0], Noten = n }; }
    // Folgt der Harmonie wie jeder Bass aus dem Kasten
    Muster Bass() { double lang; var n = StudioKasten.Toene("C2-6! .-2 C2-3 .-1 G1-2 C2-2 C2-6! .-2 C2-4 E2-2 G1-2", out lang); foreach (var x in n) x.M += satz.Tief; return new Muster { Id = Muster.NeueId(), Name = Spr.F("{0} tief", Spr.T("Mein Klang")), Art = "bass", Folgt = true, Lang = lang, Mit = satz.Mit, Noten = n }; }
    Muster FertigerBass() { var alle = StudioKasten.Alle(instrumente).Where(m => m.Art == "bass" && m.Lang <= 8).ToList(); var v = alle.FirstOrDefault(m => m.Noten.Count >= 3 && m.Noten.Count <= 6 * m.Lang / 4) ?? alle[0]; var r = v.Kopie(); r.Name = v.Name; return r; }
    // Der Klang als Trommel: tief, normal und hoch. Geklopftes behält seinen Rhythmus
    Muster Trommel() {
        double lang = 8; var n = new List<LNote>(); Action<double, int, int> t = (wo, um, v) => n.Add(new LNote { T = wo, D = um < 0 ? .5 : .25, M = satz.Grund + um, V = v }); if (EigenerBeat) { lang = Math.Min(16, wandel.SchlagLang); foreach (var x in wandel.Schlag.Where(x => x.T < lang)) t(x.T, x.M == Wandel.Bass ? -12 : x.M == Wandel.Hihat ? 12 : 0, x.V); } else { foreach (double x in new[] { 0, 2, 4, 6, 6.75 }) t(x, -12, 108); foreach (double x in new[] { 1, 3, 5, 7 }) t(x, 0, 96); foreach (double x in new[] { .5, 1.5, 2.5, 3.5, 3.75, 4.5, 5.5, 6.5, 7.5 }) t(x, 12, 62); }
        return new Muster { Id = Muster.NeueId(), Name = Spr.F("{0} als Trommel", Spr.T("Mein Klang")), Art = "eigen", Lang = lang, Mit = satz.Mit, Noten = n }; }

    // ---------- Melodien ----------
    // Vier Takte über C G Am F. Kurzes hüpft, Mittleres singt, Langes schwebt. Jede hat eine Frage und eine Antwort, die nach Hause will
    static readonly string[][] motive = {
        new[] { "G4-2! .-1 G4-1 E4-2 G4-2 C5-4! .-4 B4-2! .-1 B4-1 G4-2 B4-2 D5-4! .-4 C5-2! .-1 C5-1 A4-2 C5-2 E5-4! .-4 C5-2! A4-2 F4-2 A4-2 G4-4 .-4", "E4-2! E4-2 G4-2 C5-2! .-2 G4-2 .-4 D4-2! D4-2 G4-2 B4-2! .-2 G4-2 .-4 E4-2! E4-2 A4-2 C5-2! .-2 E5-2 D5-2 C5-2 A4-4! C5-4 F4-4 .-4" },
        new[] { "E4-3! G4-3 C5-2 B4-2 C5-2 .-4 B4-3! D5-3 G4-2 A4-2 B4-2 .-4 C5-3! E5-3 C5-2 B4-2 A4-2 .-4 A4-3! C5-3 A4-2 G4-4! .-4", "E4-4! G4-4 C5-6! B4-2 B4-4! D5-4 G4-6 .-2 A4-4! C5-4 E5-6! D5-2 C5-4! A4-4 F4-4 G4-4" },
        new[] { "E4-12! G4-4 G4-8! D4-8 E4-8! C5-8 A4-12! G4-4", "C5-8! G4-8 B4-12! A4-4 A4-8! E4-8 A4-8! F4-4 G4-4" } };
    static readonly int[] akkordC = { 0, 4, 5, 3 };
    List<string> Motive() { double sek = stueck.Sekunden * .65; /* höher gespielt ist er früher vorbei */ int g = sek < .38 || KlangNaht.Ton(stueck) < 0 && sek < .7 ? 0 : sek < 1.1 ? 1 : 2; var r = new List<string>(); if (EigeneMelodie) r.Add(null); foreach (int i in new[] { g, g == 1 ? 0 : 1, g == 2 ? 0 : 2 }) r.AddRange(motive[i]); return r; }
    Muster Melodie() {
        var l = Motive(); var t = l[melodie % l.Count]; double lang; List<LNote> n; if (t == null) { lang = Math.Min(16, wandel.MelodieLang); n = wandel.Melodie.Where(x => x.T < lang).Select(x => new LNote { T = x.T, D = Math.Min(x.D, lang - x.T), M = x.M, V = x.V }).ToList(); }
        else { n = StudioKasten.Toene(t, out lang); /* andere Harmonie: Betontes rückt auf den nächsten Akkordton, der Rest auf die Leiter */ foreach (var x in n) { int takt = (int)(x.T / 4), a = s.Harmonie[(int)(start / 4) + takt]; if (a == akkordC[takt]) continue; if (x.T % 2 < .01 || x.D >= 1) x.M = Naechster(x.M, Klangkunst.AkkordToene(a)); } }
        foreach (var x in n) x.M += satz.Hoch; return new Muster { Id = Muster.NeueId(), Name = Spr.F("{0} hoch", Spr.T("Mein Klang")), Art = "melodie", Folgt = true, Lang = lang, Mit = satz.Mit, Noten = n }; }
    public static int Naechster(int m, int[] toene) { for (int um = 0; um < 7; um++) { if (toene.Contains((m - um + 120) % 12)) return m - um; if (toene.Contains((m + um) % 12)) return m + um; } return m; }
    // Zu einer gesungenen Melodie in einem leeren Song: Akkorde, die zu ihr passen
    void Begleite() { double lang = Math.Min(16, wandel.MelodieLang); var h = Spielhirn.Akkorde(wandel.Melodie, (int)Math.Ceiling(lang / 4)); for (int i = 0; i < Studio.MaxTakte; i++) s.Harmonie[i] = h[i % h.Length]; }

    // ---------- Zumachen ----------
    // Was im Song liegt, bleibt. Dateien, die niemand benutzt, gehen wieder weg
    void Weg(ICollection<Instrument> benutzt) { foreach (var n in angelegt) if (benutzt == null || !benutzt.Any(i => i.Synth == null ? i.Name == n : i.Synth.Aufnahme == n)) try { File.Delete(EigeneKlaenge.Datei(n)); } catch (IOException) { } catch (UnauthorizedAccessException) { } angelegt.Clear(); }
    public void Zu(bool behalten) { lauf++; MikroZu(); if (bereich) { s.SetzeBereich(-1, -1); bereich = false; } if (!behalten && meine.Count > 0) { s.Halt(); Raeume(); s.Neu(); } Weg(s.Bausteine.Select(b => b.M.Mit).ToList()); meine.Clear(); if (satz != null && !behalten) satz = null; gemerkt = false; Ist = Lage.Bereit; }
}
}
