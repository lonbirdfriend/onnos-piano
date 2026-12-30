// Ergänzungen zum Studio-Lied: Solo, Lichter im Takt, Loops im richtigen Tempo, Platz im Klang und der Begrenzer für die Musikdatei
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Klavier {
partial class Studio {
    // Töne und Regler einzeln, für das Messen der Lautstärken
    public SEr[] ToeneVon(Muster m, Instrument i, double lang, int kan) { return Toene(m, i, 0, lang, 0, kan, 0).OrderBy(x => x.T).ToArray(); }
    public void Einstellen(int kan, StudioSpur s, Instrument i) { Effekte(k, kan, s, i); }
    // ---------- Solo ----------
    public static bool Schweigt(List<StudioSpur> l, int n) { if (n < 0 || n >= l.Count) return false; if (l[n].Stumm) return true; if (l[n].Solo) return false; for (int i = 0; i < l.Count; i++) if (l[i].Solo) return true; return false; }
    public void SetzeSolo(int nr, bool ja) { lock (schloss) { Spuren[nr].Solo = ja; if (ja) Spuren[nr].Stumm = false; var l = new HashSet<int>(kanal.Where(x => { int s = int.Parse(x.Key.Substring(0, x.Key.IndexOf('|'))); return Schweigt(Spuren, s); }).Select(x => x.Value)); lauf.Still(x => l.Contains(x) || l.Contains(x - EchoAb)); } Version++; Geaendert = true; }
    // ---------- Lichter: Jeder Ton lässt seine Spur aufleuchten, danach klingt das Licht ab ----------
    readonly float[] licht = new float[MaxSpuren]; readonly double[] lichtZeit = new double[MaxSpuren]; void Leuchte(int spur, int v) { if (spur < 0 || spur >= MaxSpuren) return; licht[spur] = Math.Max((float)Licht(spur), v / 127f); lichtZeit[spur] = uhr.Elapsed.TotalSeconds; }
    public double Licht(int spur) { if (spur < 0 || spur >= MaxSpuren || !spielt) return 0; return licht[spur] * Math.Exp(-(uhr.Elapsed.TotalSeconds - lichtZeit[spur]) * 5); }
    // ---------- Viele Spuren auf einmal: alle ein wenig leiser, damit es nicht zerrt ----------
    public static double Enge = 1; double Platzmacher() { if (Bausteine.Count < 7) return 1; int n = 0; foreach (var b in Bausteine) { int z = 0; foreach (var c in Bausteine) if (c.Start <= b.Start && c.Ende > b.Start) z++; n = Math.Max(n, z); } return n <= 6 ? 1 : Math.Sqrt(6.0 / n); }
    static Instrument Angeglichen(string id, Instrument i) { var m = StudioPakete.NachId(id); return m != null && m.Mit.Name == i.Name && m.Mit.Datei == i.Datei ? m.Mit : i; }
    public bool HatLoops { get { return Bausteine.Any(b => b.M.Art == "loop" || Wellenklang.Leicht(b)); } }
    public List<string> Fehlend { get { return Bausteine.Where(b => b.M.Mit.Fehlt).Select(b => b.M.Mit.Name).Distinct().ToList(); } }
}

// Loops laufen im Tempo vom Song. Gerechnet wird nebenher, eine Fassung nach der anderen, bis dahin klingt die vorige
static class LoopKlaenge {
    // Nach jeder Änderung am Klang ist Roh ein neues Instrument, eine ältere Fassung passt dann nicht mehr
    class Fassung { public Instrument Roh, Mit; public double Lang, Bpm; public int Zuletzt; public bool Passt(Fassung f) { return Roh == f.Roh && Lang == f.Lang && SoSchnell(f); } public bool SoSchnell(Fassung f) { return Math.Abs(Bpm - f.Bpm) < .05; } public bool Derselbe(Fassung f) { return Roh.Quelle == f.Roh.Quelle && Lang == f.Lang; } }
    const int Behalten = 3; static readonly List<Fassung> alle = new List<Fassung>(), vorige = new List<Fassung>(), offen = new List<Fassung>(); static readonly object bau = new object(); static Task arbeit; static int zaehler; public static volatile int Stand; [ThreadStatic] public static bool Warten;
    static double Faktor(Instrument roh, double lang, double bpm) { double soll = lang * 60 / bpm; return roh.Sek / soll; }
    // null = so, wie er ist, passt er schon oder ist nicht zu dehnen
    static Fassung Frage(Instrument roh, double lang, double bpm) { if (roh.Quelle == null || roh.Sek <= 0) return null; double f = Faktor(roh, lang, bpm); return Math.Abs(f - 1) < .003 || f > 4 || f < .25 ? null : new Fassung { Roh = roh, Lang = lang, Bpm = bpm }; }
    public static bool Passt(Instrument roh, double lang, double bpm) { var f = Frage(roh, lang, bpm); if (f == null) return true; lock (alle) return alle.Exists(f.Passt); }
    // Nur was schon da ist, das darf auch beim Malen gefragt werden
    public static Instrument Da(Instrument roh, double lang, double bpm) {
        var f = Frage(roh, lang, bpm); if (f != null && Warten) return Baue(f); if (roh.Quelle == null) return roh;
        lock (alle) { var das = f ?? new Fassung { Roh = roh, Lang = lang, Mit = roh }; var v = vorige.Find(das.Derselbe); if (f != null && (das = alle.Find(f.Passt)) == null) return v == null ? roh : v.Mit; das.Zuletzt = ++zaehler; if (v == null) vorige.Add(v = new Fassung { Roh = roh, Lang = lang }); return v.Mit = das.Mit; } }
    // Was das Lied jetzt braucht. Was davor bestellt und noch nicht angefangen ist, ist überholt. true = alles da
    public static bool Bestelle(IEnumerable<Muster> loops, double bpm) { lock (alle) { offen.Clear(); foreach (var m in loops) { var f = Frage(m.Mit, m.Lang, bpm); if (f != null && !alle.Exists(f.Passt) && !offen.Exists(f.Passt)) offen.Add(f); } Los(); return offen.Count == 0; } }
    public static Instrument Hole(Instrument roh, double lang, double bpm) { var f = Frage(roh, lang, bpm); lock (alle) if (f != null && !alle.Exists(f.Passt)) { offen.RemoveAll(f.Passt); offen.Insert(0, f); Los(); } return Da(roh, lang, bpm); }
    // Zum Reinhören: wartet einen Moment auf das richtige Tempo
    public static Instrument Gleich(Instrument roh, double lang, double bpm) { var u = System.Diagnostics.Stopwatch.StartNew(); var f = Frage(roh, lang, bpm); while (f != null && u.ElapsedMilliseconds < 1500) { lock (alle) if (alle.Exists(f.Passt)) break; Hole(roh, lang, bpm); System.Threading.Thread.Sleep(5); } return Da(roh, lang, bpm); }
    static void Los() { if (arbeit == null && offen.Count > 0) arbeit = Task.Factory.StartNew(Arbeite, TaskCreationOptions.LongRunning); } // im Schloss
    static void Arbeite() { while (true) { Fassung f; lock (alle) { if (offen.Count == 0) { arbeit = null; return; } f = offen[0]; offen.RemoveAt(0); } Baue(f); } }
    static Instrument Baue(Fassung f) {
        lock (bau) { lock (alle) { var da = alle.Find(f.Passt); if (da != null) { da.Zuletzt = ++zaehler; return da.Mit; } } try { f.Mit = Baue(f.Roh, Faktor(f.Roh, f.Lang, f.Bpm)); } catch (Exception) { f.Mit = f.Roh; }
            lock (alle) { f.Zuletzt = ++zaehler; alle.Add(f); foreach (var x in alle.Where(f.Derselbe).OrderByDescending(x => x.Zuletzt).Skip(Behalten).Where(x => !x.SoSchnell(f)).ToList()) { alle.Remove(x); if (x.Mit != x.Roh) try { File.Delete(x.Mit.Datei); } catch (IOException) { } catch (UnauthorizedAccessException) { } } } Stand++; return f.Mit; } }
    public static Task[] Laufende { get { var w = Wellenklang.Arbeit; lock (alle) return new[] { w, arbeit }.Where(x => x != null).ToArray(); } }
    static Instrument Baue(Instrument roh, double faktor) { var s = Strecke(Klangdatei.Lies(roh.Quelle), faktor); return new Instrument { Gruppe = roh.Gruppe, Name = roh.Name, Symbol = roh.Symbol, Kennung = roh.Kennung, Pegel = roh.Pegel, Quelle = roh.Quelle, Sek = s.Sekunden, Bild = roh.Bild, Datei = s.Sf2() }; }
    // Hängt an, was dem Ende am ähnlichsten ist. Ohne das fehlt dem letzten Fenster die Hälfte, und ein langsamer Loop wird am Ende leiser
    static float[] Weiter(float[] x, int z) { int n = x.Length, w = 2048, weit = 2205; if (n < z + w + weit) return x; int l = z; double best = double.MinValue; for (int v = z; v < z + weit; v++) { double c = 0, e = 1e-9; for (int i = n - w; i < n; i += 3) { c += x[i] * x[i - v]; e += x[i - v] * x[i - v]; } c /= Math.Sqrt(e); if (c > best) { best = c; l = v; } } var y = new float[n + z]; x.CopyTo(y, 0); for (int i = 0; i < 400; i++) { float t = (i + 1) / 401f; y[n - 400 + i] = x[n - 400 + i] * (1 - t) + x[n - 400 + i - l] * t; } /* weich hinüber, ein Knick zählte als Anschlag */ for (int i = 0; i < z; i++) y[n + i] = x[n + i - l]; return y; }
    // Mitte und Seite getrennt, damit das Bild links und rechts beim Strecken stehen bleibt
    public static Klangdatei Strecke(Klangdatei k, double faktor) { Func<float[], float[]> r = x => { int l = Math.Max(1, (int)Math.Round(x.Length / faktor)); var y = Weiter(x, 4096); y = Klangkunst.TempoOhneTon(new Wav { D = y, Rate = k.Rate }, faktor).D; Array.Resize(ref y, l); return y; }; if (k.R == null) return new Klangdatei { Rate = k.Rate, L = r(k.L) }; int n = k.L.Length; float[] m = new float[n], s = new float[n]; for (int i = 0; i < n; i++) { m[i] = (k.L[i] + k.R[i]) / 2; s[i] = (k.L[i] - k.R[i]) / 2; } m = r(m); s = r(s); n = Math.Min(m.Length, s.Length); var e = new Klangdatei { Rate = k.Rate, L = new float[n], R = new float[n] }; for (int i = 0; i < n; i++) { e.L[i] = m[i] + s[i]; e.R[i] = m[i] - s[i]; } return e; }
}

// Wellenbild eines Klangs für die Kacheln, nebenher gelesen
static class Klangbild {
    static readonly float[] leer = new float[0]; static readonly HashSet<Instrument> dran = new HashSet<Instrument>(); public static volatile int Stand;
    public static float[] Hole(Instrument i) { if (i.Bild != null) return i.Bild; if (i.Quelle == null) return leer; lock (dran) if (!dran.Add(i)) return leer; Task.Factory.StartNew(() => { try { i.Bild = Wellenklang.Klein(i.Quelle); } catch (Exception) { i.Bild = new[] { .1f, .1f }; } Stand++; }); return leer; }
}

// Hebt den Song auf gute Lautstärke und fängt einzelne Spitzen weich ab, statt den ganzen Song ihretwegen leise zu machen
static class Begrenzer {
    public const double Decke = .93; const int Block = 48;
    public static void Rechne(List<float[]> st, double spitze) {
        if (spitze < 1e-6 || st.Count == 0) return; var p = st.Select(x => { float m = 0; foreach (var v in x) m = Math.Max(m, Math.Abs(v)); return m; }).Where(x => x > spitze * .05).OrderBy(x => x).ToArray(); double g = Math.Min(3, Math.Min(Decke / p[Math.Min(p.Length - 1, p.Length * 8 / 10)], 1.7 * Decke / spitze)); int je = st[0].Length / 2 / Block, n = st.Count * je; var b = new double[n];
        for (int i = 0; i < n; i++) { var x = st[i / je]; int ab = i % je * Block * 2; float m = 0; for (int j = 0; j < Block * 2; j++) m = Math.Max(m, Math.Abs(x[ab + j])); b[i] = m * g > Decke ? Decke / (m * g) : 1; }
        const int w = 6; var mi = new double[n]; for (int i = 0; i < n; i++) { double q = 1; for (int j = Math.Max(0, i - w); j <= Math.Min(n - 1, i + w); j++) q = Math.Min(q, b[j]); mi[i] = q; } double alt = 1; for (int i = 0; i < n; i++) alt = mi[i] = Math.Min(mi[i], alt + (1 - alt) * .012 + .00005);
        var gl = new double[n]; for (int i = 0; i < n; i++) { double q = 0; int z = 0; for (int j = Math.Max(0, i - w); j <= Math.Min(n - 1, i + w); j++) { q += mi[j]; z++; } gl[i] = q / z; }
        for (int i = 0; i < n; i++) { var x = st[i / je]; int ab = i % je * Block * 2; double v = gl[i], nx = i + 1 < n ? gl[i + 1] : v; for (int j = 0; j < Block; j++) { double f = g * (v + (nx - v) * j / Block); for (int c = 0; c < 2; c++) { double y = x[ab + 2 * j + c] * f; x[ab + 2 * j + c] = (float)Math.Max(-.955, Math.Min(.955, y)); } } } }
}

// Was gerade wirklich aus dem Lautsprecher kommt: Windows misst das selbst, der Tonfaden hat keine Arbeit damit
static class Pegelmesser {
#if NETZ
    public static void Lies(out float l, out float r) { l = (float)System.Windows.Media.Leinwand.B.Klang("pegel", 0, 0, 0, null); r = (float)System.Windows.Media.Leinwand.B.Klang("pegel", 1, 0, 0, null); }
#else
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Liste { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IListe { [PreserveSig] int EnumAudioEndpoints(int a, int b, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int richtung, int rolle, out IGeraet g); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraet { [PreserveSig] int Activate(ref Guid was, int art, IntPtr mit, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMesser { [PreserveSig] int GetPeakValue(out float w); [PreserveSig] int GetMeteringChannelCount(out int n); [PreserveSig] int GetChannelsPeakValues(int n, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] w); }
    static IMesser m; static int seit; static readonly float[] w2 = new float[2];
    // Links und rechts, 0 bis 1. Alle fünf Sekunden neu nachsehen, falls jemand Kopfhörer eingesteckt hat
    public static void Lies(out float l, out float r) { l = r = 0; try { if (m == null || Environment.TickCount - seit > 5000 || Environment.TickCount < seit) { if (m == null && Environment.TickCount - seit < 1500 && seit != 0) return; seit = Environment.TickCount; if (m != null) Marshal.ReleaseComObject(m); m = null; var li = new Liste(); IGeraet g = null; try { if (((IListe)li).GetDefaultAudioEndpoint(0, 0, out g) != 0) return; object o; var id = typeof(IMesser).GUID; if (g.Activate(ref id, 1, IntPtr.Zero, out o) == 0) m = (IMesser)o; } finally { if (g != null) Marshal.ReleaseComObject(g); Marshal.ReleaseComObject(li); } if (m == null) return; } int n; if (m.GetMeteringChannelCount(out n) == 0 && n == 2 && m.GetChannelsPeakValues(2, w2) == 0) { l = w2[0]; r = w2[1]; } else { float x; if (m.GetPeakValue(out x) == 0) l = r = x; else m = null; } } catch (COMException) { m = null; } catch (InvalidCastException) { m = null; } }
#endif
}
}
