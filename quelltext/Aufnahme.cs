// Aufnehmen zum laufenden Song: das Band vom Mikrofon mit genauer Zeit, die Datei daraus, der Verzug und der Ablauf vom Einzählen bis zum fertigen Baustein. Oberfläche: AufnahmeAnsicht.cs
//
// Das Mikrofon läuft schon beim Einzählen mit und wirft nichts weg. Danach wird genau das Stück geschnitten, das zu den Takten gehört, der Weg durch Lautsprecher und Mikrofon ist dabei abgezogen.
// Fünf Minuten sind viel Speicher, vor allem im Browser. Darum liegt das Band in 16 Bit in kleinen Stücken, geht ohne Zwischenfassung in die Datei und wird danach gleich vergessen
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Klavier {
class AufnahmeBand : IDisposable {
    public const int Rate = 44100, Hoechstens = 300; /* Sekunden */ public const double Rand = .35; // so viel bleibt vor und hinter einer Aufnahme in der Datei, damit „früher, später“ nicht ins Leere greift
    Mikrofon m; readonly object zu = new object(); readonly List<short[]> teile = new List<short[]>(); readonly List<int> ab = new List<int>(); int n; double anfang = double.MaxValue; readonly Func<double> uhr; public volatile float Pegel; public volatile bool Da, Weg; public float Lautestes; public double Seit = -1;
    public AufnahmeBand(Func<double> uhr) { this.uhr = uhr; }
#if PROBE
    public static Func<AufnahmeBand, string> Ersatz; // im Selbsttest kommt hier eine gerechnete Aufnahme, das echte Mikrofon bleibt zu
#endif
    // null = läuft, sonst der Grund zum Anzeigen. Im Browser kommt ein Nein erst später, siehe Mikrofon.Klage
    public string Los() {
#if PROBE
        if (Ersatz != null) return Ersatz(this);
#endif
        m = new Mikrofon { Zuhoerer = Nimm, Voll = () => Weg = true }; var f = m.Los(); if (f != null) { m.Dispose(); m = null; } return f; }
    // Jedes Stück kommt erst an, wenn es fertig ist. Das früheste Ankommen verrät, wann das Mikrofon wirklich angefangen hat
    public void Nimm(float[] s) {
        double j = uhr(); float h = 0; var k = new short[s.Length]; for (int i = 0; i < s.Length; i++) { float x = s[i]; if (float.IsNaN(x) || float.IsInfinity(x)) x = 0; h = Math.Max(h, Math.Abs(x)); k[i] = (short)(Math.Max(-1f, Math.Min(1f, x)) * 32767); }
        lock (zu) { if (n > (Hoechstens + 20) * Rate) return; teile.Add(k); ab.Add(n); n += k.Length; anfang = Math.Min(anfang, j - n / (double)Rate); if (h > Lautestes) Lautestes = h; if (Seit < 0) Seit = j; } Pegel = h; Da = true; }
    public double Sekunden { get { lock (zu) return n / (double)Rate; } } public double Bis { get { lock (zu) return n == 0 ? 0 : anfang + n / (double)Rate; } } public double Anfang { get { lock (zu) return n == 0 ? 0 : anfang; } }
    public int Ort(double zeit) { return (int)Math.Round((zeit - Anfang) * Rate); }
    // Proben ab a in den Puffer, vor dem Anfang und hinter dem Ende ist Ruhe
    public void Hole(int a, short[] ziel, int zahl) { Array.Clear(ziel, 0, zahl); lock (zu) { if (teile.Count == 0) return; int i = ab.BinarySearch(Math.Max(0, a)); if (i < 0) i = Math.Max(0, ~i - 1); for (; i < teile.Count && ab[i] < a + zahl; i++) { int von = Math.Max(a, ab[i]), bis = Math.Min(a + zahl, ab[i] + teile[i].Length); if (bis > von) Array.Copy(teile[i], von - ab[i], ziel, von - a, bis - von); } } }
    public Wav Stueck(double von, double sek) { int z = (int)Math.Round(sek * Rate); var s = new short[z]; Hole(Ort(von), s, z); return new Wav { Rate = Rate, D = s.Select(x => x / 32768f).ToArray() }; }
    public float Laut(double von, double bis) { var p = new short[8192]; int h = 0, a = Ort(von), e = Ort(bis); for (int i = a; i < e; i += p.Length) { int z = Math.Min(p.Length, e - i); Hole(i, p, z); for (int j = 0; j < z; j++) h = Math.Max(h, Math.Abs((int)p[j])); } return h / 32768f; }
    // In kleinen Stücken in die Datei, damit im Browser das Bild weiterläuft. So laut wie andere eigene Klänge auch, mehr passiert nicht mit dem Ton
    public IEnumerable<double> Schreibe(string datei, double von, double bis) {
        int a = Ort(von), zahl = (int)Math.Round((bis - von) * Rate), rand = zahl <= Klangdatei.Hoechstens * Rate + Rate ? (int)(Rand * Rate) : 0; var p = new short[16384]; double summe = 0, hoch = 0; int runde = 0; for (int i = 0; i < zahl; i += p.Length) { int z = Math.Min(p.Length, zahl - i); Hole(a + i, p, z); for (int j = 0; j < z; j++) summe += p[j]; if (++runde % 40 == 0) yield return .1; }
        double mitte = summe / Math.Max(1, zahl); for (int i = 0; i < zahl; i += p.Length) { int z = Math.Min(p.Length, zahl - i); Hole(a + i, p, z); for (int j = 0; j < z; j++) hoch = Math.Max(hoch, Math.Abs(p[j] - mitte)); if (++runde % 40 == 0) yield return .2; }
        double g = Math.Min(30, .92 * 32767 / Math.Max(1, hoch)); int weich = Rate / 400; Func<double, short> s = x => (short)Math.Max(-32767, Math.Min(32767, x)); FileStream f = null; Ablage.Versuche(() => f = File.Create(datei)); using (var w = new BinaryWriter(f)) {
            AufnahmeDatei.Kopf(w, Rate, zahl, rand); f.SetLength(AufnahmeDatei.KopfLang + 4L * rand + 2L * zahl); if (rand > 0) foreach (int ort in new[] { a - rand, a + zahl }) { var r = new short[rand]; Hole(ort, r, rand); foreach (var x in r) w.Write(s((x - mitte) * g)); } AufnahmeDatei.Daten(w, zahl); var b = new byte[p.Length * 2];
            for (int i = 0; i < zahl; i += p.Length) { int z = Math.Min(p.Length, zahl - i); Hole(a + i, p, z); for (int j = 0; j < z; j++) { int k = i + j, e = Math.Min(k, zahl - 1 - k); short x = s((p[j] - mitte) * g * (e < weich ? e / (double)weich : 1)); b[2 * j] = (byte)x; b[2 * j + 1] = (byte)(x >> 8); } w.Write(b, 0, 2 * z); if (++runde % 20 == 0) yield return .2 + .8 * i / zahl; } } }
    public void Leere() { lock (zu) { teile.Clear(); ab.Clear(); n = 0; anfang = double.MaxValue; } } public bool Offen { get { return m != null; } }
    public void Dispose() { var x = m; m = null; if (x != null) x.Dispose(); }
}

// Aufnahmen aus dem Studio sind gewöhnliche WAV-Dateien mit einem Abschnitt „onno“ vor den Daten: Er sagt, dass sie lang sein dürfen, und enthält den Rand vorn und hinten. Andere Programme überlesen ihn
static class AufnahmeDatei {
    public const int KopfLang = 12 + 24 + 20 + 8;
    public static void Kopf(BinaryWriter w, int rate, int zahl, int rand) { Action<string> t = s => w.Write(Encoding.ASCII.GetBytes(s)); t("RIFF"); w.Write(KopfLang - 8 + 4 * rand + 2 * zahl); t("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); t("onno"); w.Write(12 + 4 * rand); w.Write(1); w.Write(rand); w.Write(rand); }
    public static void Daten(BinaryWriter w, int zahl) { w.Write(Encoding.ASCII.GetBytes("data")); w.Write(2 * zahl); }
    // Ein Ausschnitt, auch über den Rand hinaus. Was es nicht gibt, ist Ruhe. pause: so viele Sekunden Ruhe hinten dran
    public static Klangdatei Stueck(string quelle, double von, double bis, double pause) {
        var e = Klangdatei.Eigenes(quelle); Klangdatei ganz = e == null ? Klangdatei.Lies(quelle) : null; int rate = e == null ? ganz.Rate : e.Rate, a = (int)Math.Round(von * rate), zahl = (int)Math.Round((bis - von) * rate), alle = Math.Max(rate / 100, zahl + (int)Math.Round(pause * rate)); var k = new Klangdatei { Rate = rate, L = new float[alle], R = ganz != null && ganz.R != null ? new float[alle] : null };
        if (ganz != null) { for (int i = Math.Max(0, -a); i < zahl && a + i < ganz.L.Length; i++) { k.L[i] = ganz.L[a + i]; if (k.R != null) k.R[i] = ganz.R[a + i]; } }
        else using (var f = File.Open(quelle, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { Action<long, int, int> nimm = (ort, vonB, zahlB) => { /* vonB: Probe in der Zeitrechnung der Aufnahme */ int l = Math.Max(a, vonB), r = Math.Min(a + zahl, vonB + zahlB); if (r <= l) return; var b = new byte[2 * (r - l)]; f.Position = ort + 2L * (l - vonB); int da = 0, z; while (da < b.Length && (z = f.Read(b, da, b.Length - da)) > 0) da += z; for (int i = 0; i < r - l; i++) k.L[l - a + i] = BitConverter.ToInt16(b, 2 * i) / 32768f; };
            nimm(e.RandAb, -e.Vor, e.Vor); nimm(e.Ab, 0, e.Proben); nimm(e.RandAb + 2 * e.Vor, e.Proben, e.Nach); }
        int w = Math.Min(rate / 350, zahl / 4); for (int i = 0; i < w; i++) { float g = i / (float)w; k.L[i] *= g; k.L[zahl - 1 - i] *= g; if (k.R != null) { k.R[i] *= g; k.R[zahl - 1 - i] *= g; } } return k; }
    // Lang und trotzdem ohne alles im Speicher: die Klangdatei für den Klangmotor direkt aus der WAV-Datei, Stück für Stück
    public static string Sf2(string wav, Klangdatei.Eigen e) {
        var z = Path.Combine(EigeneKlaenge.Werk, "l" + Interlocked.Increment(ref nr) + ".sf2"); using (var f = File.Open(wav, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { f.Position = e.Ab; Klangdatei.Sf2Huelle(z, 1, e.Proben, e.Rate, w => { var b = new byte[65536]; long rest = 2L * e.Proben; while (rest > 0) { int n = f.Read(b, 0, (int)Math.Min(b.Length, rest)); if (n <= 0) break; w.Write(b, 0, n); rest -= n; } while (rest > 0) { w.Write((byte)0); rest--; } w.Write(new byte[128]); }); } KlangDatei.Merke(z, e.Rate); return z; } static int nr;
    // Die Spitzen einer Datei in n Spalten, ohne sie ganz zu laden
    public static float[] Bild(string wav, int n) {
        var e = Klangdatei.Eigenes(wav); if (e == null) { var k = Klangdatei.Lies(wav); var r = new float[n]; double je = k.L.Length / (double)n; for (int i = 0; i < n; i++) for (int j = (int)(i * je); j < Math.Min(k.L.Length, (i + 1) * je); j++) r[i] = Math.Max(r[i], k.R == null ? Math.Abs(k.L[j]) : Math.Max(Math.Abs(k.L[j]), Math.Abs(k.R[j]))); return r; }
        var bild = new float[n]; using (var f = File.Open(wav, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { f.Position = e.Ab; var b = new byte[65536]; long p = 0; int z; while (p < e.Proben && (z = f.Read(b, 0, (int)Math.Min(b.Length, 2L * (e.Proben - p)))) > 1) { for (int i = 0; i + 1 < z; i += 2, p++) { int s = (int)(p * n / e.Proben); float x = Math.Abs(BitConverter.ToInt16(b, i) / 32768f); if (x > bild[s]) bild[s] = x; } } } return bild; }
    // Unter einem freien Namen in „Eigene Klänge“
    public static string Frei(string name, out string datei) { name = EigeneKlaenge.Sauber(name); if (name == "") name = Spr.T("Aufnahme"); name = EigeneKlaenge.Frei(name); datei = EigeneKlaenge.Datei(name); Directory.CreateDirectory(Path.GetDirectoryName(datei)); return name; }
}

// Rechnet nebenher in kleinen Stücken und meldet sich im Faden der Oberfläche. Im Browser gibt es nur einen Faden, dort kommt nach jedem Stück das Bild dran
static class Nebenbei {
#if NETZ
    public static void Rechne(IEnumerable<double> was, Func<bool> gilt, Action<Exception> dann) { new Thread(() => Stueckweise(was, gilt, dann)).Start(); }
    static IEnumerable<double> Stueckweise(IEnumerable<double> was, Func<bool> gilt, Action<Exception> dann) { Exception f = null; using (var e = was.GetEnumerator()) while (gilt()) { try { if (!e.MoveNext()) break; } catch (Exception x) { f = x; break; } yield return 2; } if (gilt()) dann(f); }
#else
    public static void Rechne(IEnumerable<double> was, Func<bool> gilt, Action<Exception> dann) { var d = Dispatcher.CurrentDispatcher; Task.Factory.StartNew(() => { Exception f = null; try { foreach (var x in was) if (!gilt()) return; } catch (Exception e) { f = e; } d.BeginInvoke(new Action(() => { if (gilt()) dann(f); })); }); }
#endif
}

partial class Studio {
    // ---------- Das Mikrofon läuft zum Song mit ----------
    Muster mikroMuster; bool aufStumm, aufOffen; public double AufNull { get; private set; } /* auf der Uhr vom Studio: da ist Schlag 0 der Aufnahme */ public double UhrJetzt { get { return uhr.Elapsed.TotalSeconds; } } public bool NimmtMikro { get { var a = aufnahme; return a != null && a == mikroMuster; } } public double MikroLang { get; private set; } // Schläge, wenn es fertig ist, -1 = abgebrochen
    // lang in Schlägen, bis zu so lang, wenn offen. stumm: Der Song ist nicht zu hören, gezählt wird trotzdem
    public void NimmMikro(double start, double lang, bool offenesEnde, bool stumm) {
        Los(); Halt(); if (live != null) live.Raus(); ProbeAus(); LoopsAbwarten(); Klickklang(); var m = new Muster { Id = Muster.NeueId(), Name = "", Mit = StudioKasten.Sets[0], Lang = Math.Min(lang, MaxLang - start) }; MikroLang = -1; aufStumm = stumm; mikroMuster = m; if (stumm) lock (schloss) lauf.Neu(new SEr[0]);
        lock (schloss) { aufStart = start; aufOffen = offenesEnde; aufnahme = m; offen.Clear(); gehalten.Clear(); AufNull = -1; Anfang = start; vorlauf = Takt; Grenzen(); will = true; } Version++; }
    void Klickklang() { if (!bereit[Klickkanal]) Hinten(() => { k.WaehleAuf(Klickkanal, StudioKasten.Sets[0], .7); bereit[Klickkanal] = true; }); }
    void MikroEnde() { double bis = lauf.Pos - aufStart; MikroLang = Math.Min(aufnahme.Lang, aufOffen || bis < aufnahme.Lang - .5 ? Math.Max(Takt, Math.Ceiling((bis - .5) / Takt) * Takt) : aufnahme.Lang); aufnahme = null; spielt = false; lauf.Still(); Anfang = aufStart; Version++; }
    public double AufPosition { get { lock (schloss) return aufnahme == null || will ? -9 : AufPos; } } // in Schlägen seit dem Anfang, davor negativ

    // ---------- Etwas dazulegen, ohne je etwas zu überschreiben ----------
    // Tasten und Trommeln kommen in einen Baustein, der schon da liegt, sofern er mit demselben Instrument klingt. Ein Klang am Stück bekommt eine Spur, auf der Platz ist, notfalls eine neue. null = nirgends Platz
    public Baustein LegeDazu(Muster m, int spur, double start, double lang) {
        lang = Math.Min(lang, MaxLang - start); if (spur < 0 || spur >= Spuren.Count) spur = Math.Max(0, Spurfuer(m, start, lang)); if (Frei(spur, start, lang)) return Lege(m, spur, start, lang);
        if (!m.IstKlang) { var da = Bausteine.Where(b => b.Spur == spur && b.Start < start + lang - 1e-6 && b.Ende > start + 1e-6).OrderBy(b => b.Start).ToList(); if (da.All(b => Aenderbar(b) && b.M.Beat == m.Beat && Klingt(b).Name == m.Mit.Name)) return Mische(m, spur, start, lang, da); }
        int sp = Spurfuer(m, start, lang); if (sp < 0) { if (Spuren.Count >= MaxSpuren) return null; Spuren.Add(new StudioSpur()); sp = Spuren.Count - 1; } return Lege(m, sp, start, lang); }
    Baustein Lege(Muster m, int spur, double start, double lang) { var b = new Baustein { M = m, Spur = spur, Start = start, Lang = lang }; Bausteine.Add(b); return b; }
    // Was in die Lücken zwischen den Bausteinen fällt, bekommt dort einen eigenen
    Baustein Mische(Muster m, int spur, double start, double lang, List<Baustein> da) {
        Baustein letzter = null; var rest = m.Noten.ToList(); foreach (var b in da) { var hier = rest.Where(n => start + n.T >= b.Start - 1e-6 && start + n.T < b.Ende - 1e-6).ToList(); if (hier.Count == 0) continue; foreach (var n in hier) rest.Remove(n); var x = Baue(b, false); Ausrollen(x, b.Lang); foreach (var n in hier) Lege(x, b, start + n.T - b.Start, Math.Min(n.D, b.Ende - start - n.T), Hoehe(m, n, b, start + n.T - b.Start), n.V); x.Bild = null; letzter = b; }
        if (rest.Count == 0) return letzter; double p = start; foreach (var l in da.Select(b => new[] { b.Start, b.Ende }).Concat(new[] { new[] { start + lang, start + lang } })) { double von = p, bis = Math.Min(l[0], start + lang); p = Math.Max(p, l[1]); var hier = rest.Where(n => start + n.T >= von - 1e-6 && start + n.T < bis - 1e-6).ToList(); if (hier.Count == 0) continue; var neu = m.Kopie(); neu.Lang = bis - von; neu.Noten = hier.Select(n => new LNote { T = start + n.T - von, D = Math.Min(n.D, bis - start - n.T), M = n.M, V = n.V }).ToList(); letzter = Lege(neu, spur, von, bis - von); } return letzter; }
}

// Wie viel später als der Takt etwas auf dem Band ankommt: Puffer, Luft, Mikrofon. Einmal gemessen gilt es, sonst wird geschätzt
static class Verzugsmesser {
    const string Merk = "aufnahme:verzug"; public static bool Gemessen { get { return Stand.Hole(Merk) > 0; } } public static void Setze(double sek) { Stand.Setze(Merk, 1000 + (int)Math.Round(sek * 1000)); }
    public static double Jetzt(Klang k) {
        if (Gemessen) return (Stand.Hole(Merk) - 1000) / 1000.0;
#if NETZ
        return Math.Max(0, Math.Min(.4, System.Windows.Media.Leinwand.B.Klang("verzug", 0, 0, 0, null))) + .03; }
#else
        return k.Verzug + .03; }
#endif
    public const int Klicks = 8; // so viele Schläge klickt das Metronom beim Messen, die ersten vier beim Einzählen kommen dazu
    // Sucht in der Aufnahme den Abstand, der für alle Klicks gleichzeitig stimmt. null0: Sekunde vom ersten Klick, je: Sekunden dazwischen. -1 = nicht sicher zu hören
    public static double Miss(Wav w, double null0, double je, int zahl) {
        int f = w.Rate / 1000, n = w.D.Length / f; if (n < 500) return -1; var e = new double[n]; float alt = 0; for (int i = 0; i < n; i++) { double s = 0; for (int j = i * f; j < i * f + f; j++) { double x = w.D[j] - .95 * alt; alt = w.D[j]; s += x * x; } e[i] = Math.Sqrt(s / f); }
        // Zuwachs gegenüber den zehn Millisekunden davor, laut und leise gleich wichtig, damit ein Husten nicht gewinnt
        var z = new double[n]; double mittel = 0; for (int i = 12; i < n; i++) { double vor = 0; for (int j = i - 12; j < i - 2; j++) vor = Math.Max(vor, e[j]); z[i] = Math.Max(0, e[i] - vor * 1.3); } foreach (var x in z) mittel = Math.Max(mittel, x); if (mittel < 2e-4) return -1; int weit = 450; var summe = new double[weit]; for (int k = 0; k < zahl; k++) { int a = (int)Math.Round((null0 + k * je) * 1000); double m = 1e-9; for (int v = 0; v < weit; v++) if (a + v >= 0 && a + v < n) m = Math.Max(m, z[a + v]); if (m < mittel * .02) continue; for (int v = 0; v < weit; v++) for (int q = -2; q <= 2; q++) { int i = a + v + q; if (i >= 0 && i < n) summe[v] += z[i] / m * (3 - Math.Abs(q)) / 9; } }
        int best = 0; for (int v = 1; v < weit; v++) if (summe[v] > summe[best]) best = v; var genau = new List<double>(); for (int k = 0; k < zahl; k++) { int a = (int)Math.Round((null0 + k * je) * 1000) + best, wo = -1; double m = mittel * .05; for (int i = a - 14; i <= a + 14; i++) if (i >= 0 && i < n && z[i] > m) { m = z[i]; wo = i; } if (wo >= 0) genau.Add(Einsatz(w, wo / 1000.0) - null0 - k * je); } if (genau.Count < Math.Max(4, zahl * 5 / 8)) return -1; genau.Sort(); double mitte = genau[genau.Count / 2]; return genau.Count(x => Math.Abs(x - mitte) < .008) < genau.Count * .7 ? -1 : Math.Max(0, mitte); }
    // Die erste Probe, an der es losgeht
    static double Einsatz(Wav w, double t) { int a = Math.Max(0, (int)((t - .006) * w.Rate)), b = Math.Min(w.D.Length, (int)((t + .004) * w.Rate)); float h = 0; for (int i = a; i < b; i++) h = Math.Max(h, Math.Abs(w.D[i])); for (int i = a; i < b; i++) if (Math.Abs(w.D[i]) > h * .25) return i / (double)w.Rate; return t; }
}

// Der Ablauf einer Aufnahme, ohne Oberfläche. Wer ihn zeigt, ruft in jedem Bild Takt()
class AufnahmeLauf {
    public enum Lage { Bereit, Wartet, Zaehlt, Nimmt, Rechnet, Fertig, Klage } readonly Studio s; readonly Klang k; AufnahmeBand band; int lauf; bool misst, klick; double seit, lang0, bpm, null0, wartetSeit;
    public Lage Ist { get; private set; } public string Text { get; private set; } /* warum es nicht ging, fertig übersetzt */ public string Grund { get; private set; } // „mikro“: gar kein Ton möglich, „stumm“: nichts angekommen, „platz“, „datei“
    public int Spur = -1, Takte; /* 0 = bis jemand auf Fertig tippt */ public double Start; public bool SongAn = true, KlickAn = true; public string Name; public Baustein Baustein { get; private set; } public bool Leise { get; private set; } public double Gemessen { get; private set; } public bool Misst { get { return misst; } }
    public Action<Baustein> Gelegt; public Action Vorher; public double Pegel { get { var b = band; return b == null ? 0 : b.Pegel; } } public bool MikroOffen { get { return band != null; } } public double Vorlauf { get { return s.Vorlauf; } } public double Schlaege { get { return s.AufPosition; } } public double Bpm { get { return s.Bpm; } }
    public AufnahmeLauf(Studio s, Klang k) { this.s = s; this.k = k; Gemessen = -1; }
    public double MaxSchlaege { get { return Math.Min(Studio.MaxLang - Start, Math.Floor(AufnahmeBand.Hoechstens * s.Bpm / 60 / 4) * 4); } } public double Soll { get { return misst ? Verzugsmesser.Klicks : Takte > 0 ? Math.Min(Takte * 4, MaxSchlaege) : MaxSchlaege; } }
    void Sag(Lage l, string text = null, string grund = null) { Ist = l; Text = text; Grund = grund; seit = s.UhrJetzt; }
    public void Los() { Beginne(false); } public void Messen() { Beginne(true); }
    void Beginne(bool messen) {
        Zu(); misst = messen; Baustein = null; Leise = false; int nr = ++lauf; band = new AufnahmeBand(() => s.UhrJetzt); bpm = s.Bpm; s.Halt(); s.ProbeAus();
#if NETZ
        Mikrofon.Klage = t => { if (nr == lauf && band != null) { Zu(); Sag(Lage.Klage, t, "mikro"); } };
#endif
        var f = band.Los(); if (f != null) { band.Dispose(); band = null; Sag(Lage.Klage, f, "mikro"); return; } Sag(Lage.Wartet); }
    // Fertig, bevor die Takte um sind. Beim Einzählen heißt das: doch nicht
    public void Stopp() { if (Ist == Lage.Nimmt && s.NimmtMikro) s.AufnahmeFertig(); else if (Ist == Lage.Wartet || Ist == Lage.Zaehlt) { Zu(); Sag(Lage.Bereit); } }
    // Danach ist das Mikrofon in jedem Fall aus
    public void Zu() { lauf++; bool lief = s.NimmtMikro; var b = band; band = null; if (b != null) { b.Dispose(); b.Leere(); } if (lief) { s.Halt(); s.Neu(); } if (klick != s.Metronom && lief) s.Metronom = klick; if (Ist != Lage.Klage && Ist != Lage.Fertig) Ist = Lage.Bereit; }
    public void Takt() {
        var b = band; if (b == null) return; double j = s.UhrJetzt;
        if (Ist == Lage.Wartet) { if (b.Weg) { Zu(); Sag(Lage.Klage, Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."), "mikro"); return; }
            if (!b.Da) {
#if !NETZ // der Browser fragt erst um Erlaubnis, und das darf dauern
                if (j - seit > 4) { Zu(); Sag(Lage.Klage, Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."), "mikro"); }
#endif
                return; }
            klick = s.Metronom; s.Metronom = misst || KlickAn; bpm = s.Bpm; s.NimmMikro(misst ? 0 : Start, Soll, !misst && Takte == 0, misst || !SongAn); Sag(Lage.Zaehlt); return; }
        if (Ist == Lage.Zaehlt && s.NimmtMikro && s.Vorlauf <= 0 && s.AufNull > 0) Sag(Lage.Nimmt);
        if (Ist == Lage.Nimmt && b.Weg && s.NimmtMikro) s.AufnahmeFertig(); // abgezogen: Was schon da ist, zählt
        if ((Ist == Lage.Zaehlt || Ist == Lage.Nimmt) && !s.NimmtMikro) { s.Metronom = klick; if (s.MikroLang <= 0) { Zu(); s.Neu(); Sag(Lage.Bereit); return; } lang0 = s.MikroLang; null0 = s.AufNull; wartetSeit = j; Sag(Lage.Rechnet); }
        if (Ist == Lage.Rechnet && wartetSeit > 0) { double ende = null0 + lang0 * 60 / bpm + (misst ? .5 : Verzugsmesser.Jetzt(k) + AufnahmeBand.Rand); if (b.Bis < ende && !b.Weg && j - wartetSeit < 1.6) return; wartetSeit = 0; b.Dispose(); if (misst) Messung(b); else Schneide(b); } }
    void Messung(AufnahmeBand b) { double je = 60 / bpm; var w = b.Stueck(null0 - .2, lang0 * je + .8); double v = Verzugsmesser.Miss(w, .2, je, (int)lang0); b.Leere(); band = null; s.Neu(); Gemessen = v; if (v < 0) { Sag(Lage.Klage, Spr.T("Ich habe die Klicks nicht gehört. Kopfhörer ab, Lautsprecher lauter, und noch einmal."), "messen"); return; } Verzugsmesser.Setze(v); Sag(Lage.Fertig); }
    void Schneide(AufnahmeBand b) {
        double von = null0 + Verzugsmesser.Jetzt(k), sek = lang0 * 60 / bpm; float laut = b.Laut(von, von + sek); if (laut < .004f) { b.Leere(); band = null; s.Neu(); Sag(Lage.Klage, Spr.T(laut <= 0 ? "Vom Mikrofon kam nur Stille. Vielleicht ist es stumm geschaltet?" : "Da war fast nichts zu hören. Geh näher ans Mikrofon und versuch es noch einmal."), "stumm"); return; } Leise = laut < .03f;
        int nr = ++lauf; string datei = null, name = null; try { name = AufnahmeDatei.Frei(string.IsNullOrEmpty(Name) ? Spr.T("Aufnahme") : Name, out datei); } catch (Exception e) { band = null; s.Neu(); Sag(Lage.Klage, Spr.F("Speichern ging nicht. {0}", e.Message), "datei"); return; }
        Nebenbei.Rechne(b.Schreibe(datei, von, von + sek), () => nr == lauf, f => { b.Leere(); band = null; if (f != null) { try { File.Delete(datei); } catch (IOException) { } catch (UnauthorizedAccessException) { } s.Neu(); Sag(Lage.Klage, Spr.F("Speichern ging nicht. {0}", f.Message), "datei"); return; } Leg(name, sek); }); }
    void Leg(string name, double sek) {
        var i = EigeneKlaenge.Hole(name); bool kreis = sek <= Klangdatei.Hoechstens; int takte = (int)Math.Round(lang0 / 4); if (kreis && takte <= 16) LoopTakte.Setze(name, takte); var m = new Muster { Id = "k-" + name, Name = name, Art = kreis ? "loop" : "klang", Sorte = "klang", Mit = i, Lang = lang0, Noten = new List<LNote> { new LNote { T = 0, D = lang0, M = 60, V = 100 } } };
        if (Vorher != null) Vorher(); s.Merke(); var b = s.LegeDazu(m, Spur, Start, lang0); if (b == null) { s.Neu(); Sag(Lage.Klage, Spr.F("Auf den Spuren ist kein Platz mehr. Deine Aufnahme liegt als „{0}“ bei deinen Klängen.", name), "platz"); return; } Baustein = b; s.Neu(); Sag(Lage.Fertig); if (Gelegt != null) Gelegt(b); }
    public void Zurueck() { if (band == null) Sag(Lage.Bereit); misst = false; }
    // Noch mal: Diese hier war nichts, sie geht aus dem Song und von der Platte
    public void Verwirf() { var b = Baustein; Baustein = null; if (b == null) return; s.Halt(); s.Bausteine.Remove(b); s.Neu(); var n = b.M.Mit.Name; if (s.Bausteine.All(x => x.M.Mit.Name != n)) { LoopTakte.Setze(n, 0); try { File.Delete(EigeneKlaenge.Datei(n)); } catch (IOException) { } catch (UnauthorizedAccessException) { } } Sag(Lage.Bereit); }
    // Je Aufnahme: um so viele Sekunden früher, negativ = später
    public double Frueher { get { return Baustein == null || Baustein.Fein == null ? 0 : Baustein.Fein.Ruck; } set { if (Baustein == null) return; Baustein.Fein = Fein.Neu(Baustein.Fein, f => f.Ruck = Math.Max(-Wellenklang.RuckWeit, Math.Min(Wellenklang.RuckWeit, value))); s.Neu(); } }
}
}
