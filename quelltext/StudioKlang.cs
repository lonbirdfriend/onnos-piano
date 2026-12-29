// Eigene Klänge: vom Mikrofon oder aus einer WAV-Datei. Aus jeder Aufnahme wird eine kleine Klangdatei gebaut, damit sie auf allen Tasten spielt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Klavier {
// Eine Aufnahme in einem Kanal, Werte von -1 bis 1
class Wav {
    public float[] D = new float[0]; public int Rate = 44100; public double Sekunden { get { return D.Length / (double)Rate; } }
    public static void Kopf(BinaryWriter w, int rate, int kanaele, int proben) { int n = proben * kanaele * 2; w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)kanaele); w.Write(rate); w.Write(rate * kanaele * 2); w.Write((short)(kanaele * 2)); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n); }
    static short S(float x) { return (short)(Math.Max(-1f, Math.Min(1f, x)) * 32767); }
    public void Schreibe(string datei) { Ablage.Versuche(() => { using (var w = new BinaryWriter(File.Create(datei))) { Kopf(w, Rate, 1, D.Length); foreach (var x in D) w.Write(S(x)); } }); }
    public const int Hoechstens = 30; // Sekunden
    public static Wav Lies(string datei) {
        if (new FileInfo(datei).Length > 200000000) throw new Exception(Spr.T("Die Datei ist zu groß.")); var b = File.ReadAllBytes(datei); Func<int, string> wort = p => Encoding.ASCII.GetString(b, p, 4); if (b.Length < 44 || wort(0) != "RIFF" || wort(8) != "WAVE") throw new Exception(Spr.T("Das ist keine WAV-Datei."));
        int art = 0, kan = 0, rate = 0, bit = 0, ab = -1, lang = 0; for (long p = 12; p + 8 <= b.Length; ) { int q = (int)p; long n = BitConverter.ToUInt32(b, q + 4); if (wort(q) == "fmt " && q + 24 <= b.Length) { art = BitConverter.ToUInt16(b, q + 8); kan = BitConverter.ToUInt16(b, q + 10); rate = BitConverter.ToInt32(b, q + 12); bit = BitConverter.ToUInt16(b, q + 22); if (art == 0xFFFE && n >= 40 && q + 34 <= b.Length) art = BitConverter.ToUInt16(b, q + 32); } else if (wort(q) == "data") { ab = q + 8; lang = (int)Math.Min(n, b.Length - ab); break; } p += 8 + n + (n & 1); }
        if (ab < 0 || kan < 1 || kan > 8 || rate < 4000 || rate > 200000 || !(art == 1 && (bit == 8 || bit == 16 || bit == 24 || bit == 32) || art == 3 && bit == 32)) throw new Exception(Spr.T("Diese Sorte WAV-Datei kann ich nicht lesen."));
        int by = bit / 8, alle = Math.Min(lang / (by * kan), rate * Hoechstens); if (alle < rate / 50) throw new Exception(Spr.T("In der Datei ist kein Ton.")); var d = new float[alle]; for (int i = 0; i < alle; i++) { float s = 0; for (int c = 0; c < kan; c++) { int q = ab + (i * kan + c) * by; s += bit == 8 ? (b[q] - 128) / 128f : bit == 16 ? BitConverter.ToInt16(b, q) / 32768f : bit == 24 ? ((b[q] | b[q + 1] << 8 | (sbyte)b[q + 2] << 16)) / 8388608f : art == 3 ? BitConverter.ToSingle(b, q) : BitConverter.ToInt32(b, q) / 2147483648f; } d[i] = float.IsNaN(s) || float.IsInfinity(s) ? 0 : Math.Max(-1f, Math.Min(1f, s / kan)); }
        var w = new Wav { D = d, Rate = rate }; while (w.Rate > 50000) { var h = new float[w.D.Length / 2]; for (int i = 0; i < h.Length; i++) h[i] = (w.D[2 * i] + w.D[2 * i + 1]) / 2; w.D = h; w.Rate /= 2; } return w; }
    public float Spitze { get { float m = 0; foreach (var x in D) m = Math.Max(m, Math.Abs(x)); return m; } }
    // Stille vorn und hinten weg, laut genug, weiche Ränder. null = da war nichts zu hören
    public Wav Fertig(bool schneiden = true) {
        if (D.Length < Rate / 50) return null; double mittel = 0; foreach (var x in D) mittel += x; mittel /= D.Length; var d = D.Select(x => (float)(x - mittel)).ToArray(); int f = Math.Max(1, Rate / 200), n = d.Length / f; var e = new double[n]; for (int i = 0; i < n; i++) { double s = 0; for (int j = 0; j < f; j++) s += d[i * f + j] * d[i * f + j]; e[i] = Math.Sqrt(s / f); }
        double max = e.Max(); if (max < .004) return null; int von = 0, bis = n - 1; if (schneiden) { var sortiert = e.OrderBy(x => x).ToArray(); double grund = sortiert[n / 10], schwelle = Math.Max(max * .07, Math.Min(max * .3, grund * 3)); while (von < n - 1 && e[von] < schwelle) von++; while (bis > von && e[bis] < schwelle * .6) bis--; von = Math.Max(0, von - 4); bis = Math.Min(n - 1, bis + 20); }
        var r = new float[schneiden ? (bis - von + 1) * f : d.Length]; Array.Copy(d, von * f, r, 0, r.Length); float sp = 0; foreach (var x in r) sp = Math.Max(sp, Math.Abs(x)); if (sp < .004) return null; float g = Math.Min(30, .92f / sp); int an = Math.Min(r.Length / 4, Rate / 400), ab = Math.Min(r.Length / 3, schneiden ? Rate / 25 : Rate / 400); for (int i = 0; i < r.Length; i++) r[i] *= g * Math.Min(1f, i / (float)Math.Max(1, an)) * Math.Min(1f, (r.Length - 1 - i) / (float)Math.Max(1, ab)); return new Wav { D = r, Rate = Rate }; }
    public Wav Rueckwaerts() { return new Wav { D = D.Reverse().ToArray(), Rate = Rate }; }
    // Acht Stücke, jedes beginnt möglichst da, wo etwas losgeht
    public int[] Schnitte(int zahl) {
        int f = Math.Max(1, Rate / 200), n = D.Length / f; var e = new double[n + 1]; for (int i = 0; i < n; i++) for (int j = 0; j < f; j++) e[i] += Math.Abs(D[i * f + j]); var l = new List<int> { 0 }; double weit = n / (double)zahl;
        for (int s = 1; s < zahl; s++) { int mitte = (int)(s * weit), best = mitte; double wert = -1; for (int i = Math.Max(1, (int)(mitte - weit * .35)); i <= Math.Min(n - 1, (int)(mitte + weit * .35)); i++) { double v = (e[i] - e[i - 1]) / (1 + .6 * Math.Abs(i - mitte) / Math.Max(1, weit)); if (v > wert) { wert = v; best = i; } } l.Add(Math.Max(l[l.Count - 1] + 1, Math.Max(0, best - 1) * f)); } return l.ToArray(); }

    // ---------- Als Klangdatei (SoundFont 2): ein Klang auf allen Tasten, oder acht Schnipsel auf den weißen Tasten ab dem mittleren C ----------
    class Stueck { public int Von, Bis, Grund, Unten, Oben; }
    public void AlsSf2(string datei, string name, bool schnipsel) {
        var st = new List<Stueck>(); if (!schnipsel) st.Add(new Stueck { Von = 0, Bis = D.Length, Grund = 60, Unten = 0, Oben = 127 }); else { var s = Schnitte(8); int[] weiss = { 60, 62, 64, 65, 67, 69, 71, 72 }; for (int i = 0; i < 8; i++) st.Add(new Stueck { Von = s[i], Bis = i < 7 ? s[i + 1] : D.Length, Grund = weiss[i], Unten = weiss[i], Oben = i == 7 ? 72 : weiss[i + 1] - 1 }); }
        var smpl = new MemoryStream(); var bs = new BinaryWriter(smpl); var ort = new List<int[]>(); int pos = 0; foreach (var s in st) { int n = s.Bis - s.Von, rand = Math.Min(n / 4, Rate / 500); for (int i = 0; i < n; i++) bs.Write(S(D[s.Von + i] * (schnipsel ? Math.Min(1f, Math.Min(i, n - 1 - i) / (float)Math.Max(1, rand)) : 1))); for (int i = 0; i < 64; i++) bs.Write((short)0); ort.Add(new[] { pos, pos + n }); pos += n + 64; } bs.Flush();
        name = Regex.Replace(name, "[^ -~]", "_"); Func<string, byte[]> n20 = t => { var b = new byte[20]; Encoding.ASCII.GetBytes(t.Length > 19 ? t.Substring(0, 19) : t).CopyTo(b, 0); return b; };
        Func<Action<BinaryWriter>, byte[]> bau = a => { var m = new MemoryStream(); var w = new BinaryWriter(m); a(w); w.Flush(); return m.ToArray(); }; Func<string, byte[], byte[]> chunk = (id, b) => bau(w => { w.Write(Encoding.ASCII.GetBytes(id)); w.Write(b.Length); w.Write(b); if ((b.Length & 1) == 1) w.Write((byte)0); }); Func<string, byte[][], byte[]> liste = (id, l) => chunk("LIST", Encoding.ASCII.GetBytes(id).Concat(l.SelectMany(x => x)).ToArray());
        var info = liste("INFO", new[] { chunk("ifil", new byte[] { 2, 0, 1, 0 }), chunk("isng", Encoding.ASCII.GetBytes("EMU8000\0")), chunk("INAM", n20(name)) }); var sdta = bau(w => { w.Write(Encoding.ASCII.GetBytes("LIST")); w.Write((int)(4 + 8 + smpl.Length)); w.Write(Encoding.ASCII.GetBytes("sdtasmpl")); w.Write((int)smpl.Length); w.Write(smpl.ToArray()); });
        Action<BinaryWriter, int, int> gen = (w, op, v) => { w.Write((short)op); w.Write((ushort)(v & 0xFFFF)); };
        var pdta = liste("pdta", new[] {
            chunk("phdr", bau(w => { w.Write(n20(name)); w.Write((short)0); w.Write((short)0); w.Write((short)0); w.Write(new byte[12]); w.Write(n20("EOP")); w.Write((short)0); w.Write((short)0); w.Write((short)1); w.Write(new byte[12]); })), chunk("pbag", bau(w => { w.Write((short)0); w.Write((short)0); w.Write((short)1); w.Write((short)0); })), chunk("pmod", new byte[10]), chunk("pgen", bau(w => { gen(w, 41, 0); gen(w, 0, 0); })),
            chunk("inst", bau(w => { w.Write(n20(name)); w.Write((short)0); w.Write(n20("EOI")); w.Write((short)st.Count); })), chunk("ibag", bau(w => { for (int i = 0; i <= st.Count; i++) { w.Write((short)(i * 5)); w.Write((short)0); } })), chunk("imod", new byte[10]),
            chunk("igen", bau(w => { for (int i = 0; i < st.Count; i++) { gen(w, 43, st[i].Unten | st[i].Oben << 8); gen(w, 38, EigeneKlaenge.Nachklang); gen(w, 54, 0); gen(w, 58, st[i].Grund); gen(w, 53, i); } gen(w, 0, 0); })),
            chunk("shdr", bau(w => { for (int i = 0; i < st.Count; i++) { w.Write(n20(name)); w.Write(ort[i][0]); w.Write(ort[i][1]); w.Write(ort[i][0]); w.Write(ort[i][1]); w.Write(Rate); w.Write((byte)st[i].Grund); w.Write((byte)0); w.Write((short)0); w.Write((short)1); } w.Write(n20("EOS")); w.Write(new byte[26]); })) });
        using (var w = new BinaryWriter(File.Create(datei))) { w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(4 + info.Length + sdta.Length + pdta.Length); w.Write(Encoding.ASCII.GetBytes("sfbk")); w.Write(info); w.Write(sdta); w.Write(pdta); }
    }
}

// Die Sammlung im Ordner „Eigene Klänge“. Jede WAV-Datei darin ist ein Klang, auch selbst hineingelegte
static class EigeneKlaenge {
    public const string Gruppe = "Meine Klänge"; public const int Nachklang = 4500, Kurz = -10000; const string schnipselWort = " (Schnipsel)"; // auf den Tasten klingt eine Aufnahme immer zu Ende, im Song hört sie mit dem Baustein auf
    static string ordner; public static string Ordner { get { return ordner ?? Profile.Eigen("Eigene Klänge"); } set { ordner = value; fertig.Clear(); } }
#if NETZ
    // Im Browser gibt es nur ein Programm und keine Prozessnummern. Was vom letzten Mal übrig ist, kann weg
    static string werk; public static string Werk { get { if (werk != null) return werk; var w = Path.Combine(Path.GetTempPath(), Person.Ordner + "-klaenge", "werk"); try { if (Directory.Exists(w)) Directory.Delete(w, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } Directory.CreateDirectory(w); return werk = w; } }
#else
    static string werk; public static string Werk { get { if (werk != null) return werk; var oben = Path.Combine(Path.GetTempPath(), Person.Ordner + "-klaenge"); try { if (Directory.Exists(oben)) foreach (var d in Directory.GetDirectories(oben)) try { int id; if (int.TryParse(Path.GetFileName(d), out id) && !System.Diagnostics.Process.GetProcesses().Any(p => p.Id == id)) Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } } catch (IOException) { } werk = Path.Combine(oben, System.Diagnostics.Process.GetCurrentProcess().Id.ToString()); Directory.CreateDirectory(werk); return werk; } }
#endif
    public static void Aufraeumen() { if (werk != null) try { Directory.Delete(werk, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    class Fertiges { public Instrument Mit; public double Sek; public DateTime Stand; public float[] Bild; } static readonly Dictionary<string, Fertiges> fertig = new Dictionary<string, Fertiges>(); static int nr;
    public static List<string> Namen { get { try { return Directory.Exists(Ordner) ? Directory.GetFiles(Ordner, "*.*").Where(Klangdatei.Kennt).OrderByDescending(File.GetLastWriteTime).Select(Path.GetFileNameWithoutExtension).ToList() : new List<string>(); } catch (IOException) { return new List<string>(); } } }
    public static string Datei(string name) { var f = Path.Combine(Ordner, name + ".wav"); if (!File.Exists(f)) foreach (var e in Klangdatei.Endungen) if (File.Exists(Path.Combine(Ordner, name + e))) return Path.Combine(Ordner, name + e); return f; }
    public static string Sauber(string s) { return Regex.Replace(s ?? "", "[\\\\/:*?\"<>|.\\r\\n]", "").Trim(); }
    // Ein Klang aus einem hereingezogenen Ordner heißt „Urlaub/Hund“: das Fach „Urlaub/“ und der Rufname „Hund“
    public static string Fach(string name) { return name == null || name.Contains("..") ? "" : name.Substring(0, name.LastIndexOf('/') + 1); } public static string Rufname(string name) { return name.Substring(name.LastIndexOf('/') + 1); }
    public static string Frei(string name) { var frei = name; for (int i = 2; File.Exists(Datei(frei)); i++) frei = name + " " + i; return frei; }
    public static string Naechster(string name) { return Frei(Regex.Replace(name, " \\d{1,2}$", "")); } // nach „Hund“ und „Hund 2“ kommt „Hund 3“
    // Legt eine Aufnahme ab und liefert den Namen, unter dem sie liegt
    public static string Ablegen(Wav w, string name) { var fach = Fach(name); name = Sauber(Rufname(name).Replace(schnipselWort, "")); if (name == "") name = Spr.T("Klang", "name"); var frei = Frei(fach + name); Directory.CreateDirectory(Path.GetDirectoryName(Datei(frei))); w.Schreibe(Datei(frei)); return frei; }
    // Aus dem Namen wird ein Instrument. Fehlt die Aufnahme, bleibt der Name stehen und es klingt nichts
    public static Instrument Hole(string name) {
        Fertiges f; bool schn = name.EndsWith(schnipselWort); var roh = schn ? name.Substring(0, name.Length - schnipselWort.Length) : name; var datei = Datei(roh); bool da = File.Exists(datei); if (fertig.TryGetValue(name, out f) && !f.Mit.Fehlt && (!da || f.Stand == File.GetLastWriteTime(datei))) return f.Mit;
        f = new Fertiges { Mit = new Instrument { Gruppe = Gruppe, Name = name, Symbol = schn ? "st-schere" : "st-mikro", Pegel = .8f }, Bild = new float[0] }; if (da && !schn) try { f.Sek = f.Mit.Sek = Klangdatei.Laenge(datei); f.Stand = File.GetLastWriteTime(datei); f.Mit.Quelle = datei; f.Mit.Lader = () => Klangdatei.Bauen(datei); } catch (Exception) { f.Mit.Lader = null; f.Mit.Datei = null; } else if (da) try { var w = Klangdatei.Lies(datei).Mono(); f.Sek = w.Sekunden; f.Stand = File.GetLastWriteTime(datei); f.Bild = Bild(w, 64); var z = Path.Combine(Werk, "k" + Interlocked.Increment(ref nr) + ".sf2"); w.AlsSf2(z, roh, schn); f.Mit.Datei = z; } catch (Exception) { f.Mit.Datei = null; } fertig[name] = f; return f.Mit; }
    public static Instrument Schnipsel(string name) { return Hole(name + schnipselWort); } public static bool IstSchnipsel(Instrument i) { return i.Name.EndsWith(schnipselWort); }
    public static float[] Welle(string name) { return Klangbild.Hole(Hole(name)); }
    public static float[] Bild(Wav w, int n) { var b = new float[n]; int je = Math.Max(1, w.D.Length / n); for (int i = 0; i < n; i++) for (int j = i * je; j < Math.Min(w.D.Length, (i + 1) * je); j++) b[i] = Math.Max(b[i], Math.Abs(w.D[j])); return b; }
    // Einer ihrer eigenen Klänge? Mitgelieferte stehen in derselben Gruppe und können genauso heißen
    public static bool Meiner(Instrument i) { return i.Gruppe == Gruppe && i.Kennung == null; }
    // Acht Schnipsel als Baustein, sie laufen der Reihe nach durch. Einen ganzen Klang macht Fenster.EigenMuster zum Baustein
    public static Muster AlsMuster(string name) {
        var i = Schnipsel(name); if (i.Fehlt) return null;
        int[] weiss = { 60, 62, 64, 65, 67, 69, 71, 72 }; return new Muster { Id = Muster.NeueId(), Name = name + " zerschnippelt", Art = "klang", Mit = i, Lang = 4, Noten = new[] { 0, 2, 1, 0, 4, 5, 3, 7 }.Select((s, n) => new LNote { T = n * .5, D = .5, M = weiss[s], V = 100 }).ToList() }; }
    public static Action<string> Korb = Papierkorb.Weg; // der Selbsttest nimmt einen eigenen
    public static void Wegwerfen(string name) { fertig.Remove(name); fertig.Remove(name + schnipselWort); Ablage.Versuche(() => Korb(Datei(name))); KlangAblage.Wegwerfen(name); }
}

#if !NETZ // im Browser: netz/bruecke/Klang.cs
// Mikrofon über die Windows-Bordmittel, 44,1 kHz, ein Kanal
class Mikrofon : IDisposable {
    [StructLayout(LayoutKind.Sequential, Pack = 2)] struct Format { public short art, kanaele; public int rate, bytes; public short block, bit, mehr; }
    [StructLayout(LayoutKind.Sequential)] struct Kopf { public IntPtr daten; public int lang, da; public IntPtr nutzer; public int zeichen, runden; public IntPtr naechster, frei; }
    [DllImport("winmm")] static extern int waveInGetNumDevs(); [DllImport("winmm")] static extern int waveInOpen(out IntPtr h, IntPtr geraet, ref Format f, IntPtr r, IntPtr i, int art); [DllImport("winmm")] static extern int waveInPrepareHeader(IntPtr h, IntPtr k, int gr); [DllImport("winmm")] static extern int waveInUnprepareHeader(IntPtr h, IntPtr k, int gr); [DllImport("winmm")] static extern int waveInAddBuffer(IntPtr h, IntPtr k, int gr);
    [DllImport("winmm")] static extern int waveInStart(IntPtr h); [DllImport("winmm")] static extern int waveInReset(IntPtr h); [DllImport("winmm")] static extern int waveInClose(IntPtr h);
    const int Rate = 44100, Teil = 2205, Zahl = 12; public const int Laenge = 15; // Sekunden
    IntPtr h; readonly List<IntPtr> koepfe = new List<IntPtr>(); Thread faden; volatile bool laeuft; readonly List<short[]> daten = new List<short[]>(); public volatile float Pegel; readonly List<float> verlauf = new List<float>(); /* lautester Ausschlag je Zwanzigstelsekunde */ public float[] Verlauf { get { lock (daten) return verlauf.ToArray(); } } public Action Voll; public Action<float[]> Zuhoerer; /* gesetzt: nur durchreichen, nichts merken, ohne Ende */ static readonly int gr = Marshal.SizeOf(typeof(Kopf));
    public double Sekunden { get { lock (daten) return daten.Count * Teil / (double)Rate; } }
    // Welche Mikrofone da sind. Geraet -1 = das, was in Windows eingestellt ist
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)] struct Kann { public short a, b; public int c; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public int formate; public short kanaele, d; } [DllImport("winmm", CharSet = CharSet.Unicode, EntryPoint = "waveInGetDevCapsW")] static extern int waveInGetDevCaps(IntPtr nr, out Kann k, int gr);
    public static int Geraet = -1; public static List<string> Geraete() { var l = new List<string>(); if (Program.Test || Erststart.An) return l; for (int i = 0; i < waveInGetNumDevs(); i++) { Kann k; l.Add(waveInGetDevCaps((IntPtr)i, out k, Marshal.SizeOf(typeof(Kann))) == 0 && !string.IsNullOrEmpty(k.name) ? k.name : Spr.F("Mikrofon {0}", i + 1)); } return l; }
    // null = läuft, sonst eine Meldung, die man verstehen kann
    public string Los() {
        if (Program.Test || Erststart.An) return Spr.T("Im Selbsttest bleibt das Mikrofon aus."); if (waveInGetNumDevs() == 0) return Spr.T("Ich finde kein Mikrofon. Steck eins an oder nimm ein Headset."); var f = new Format { art = 1, kanaele = 1, rate = Rate, bytes = Rate * 2, block = 2, bit = 16 };
        int e = waveInOpen(out h, (IntPtr)(Geraet < waveInGetNumDevs() ? Geraet : -1), ref f, IntPtr.Zero, IntPtr.Zero, 0); if (e != 0) { h = IntPtr.Zero; return Spr.T(e == 4 ? "Das Mikrofon wird gerade von einem anderen Programm benutzt. Schließ das erst." : "Das Mikrofon lässt sich nicht einschalten. Schau in den Windows-Einstellungen unter Datenschutz, Mikrofon, ob es erlaubt ist."); }
        for (int i = 0; i < Zahl; i++) { var k = Marshal.AllocHGlobal(gr); Marshal.StructureToPtr(new Kopf { daten = Marshal.AllocHGlobal(Teil * 2), lang = Teil * 2 }, k, false); koepfe.Add(k); if (waveInPrepareHeader(h, k, gr) != 0 || waveInAddBuffer(h, k, gr) != 0) { Zu(); return Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."); } }
        if (waveInStart(h) != 0) { Zu(); return Spr.T("Das Mikrofon antwortet nicht. Probier es gleich noch einmal."); } laeuft = true; faden = new Thread(Lauf) { IsBackground = true }; faden.Start(); return null; }
    void Lauf() { int i = 0; while (laeuft) { var k = (Kopf)Marshal.PtrToStructure(koepfe[i], typeof(Kopf)); if ((k.zeichen & 1) == 0) { Thread.Sleep(8); continue; } Nimm(k); if (Sekunden >= Laenge) { laeuft = false; var v = Voll; if (v != null) v(); break; } if (waveInAddBuffer(h, koepfe[i], gr) != 0) { laeuft = false; var v = Voll; if (v != null) v(); break; } /* abgezogen: Was schon da ist, zählt */ if (k.da < 2) Thread.Sleep(8); i = (i + 1) % Zahl; } }
    void Nimm(Kopf k) { if (k.da < 2) return; var s = new short[k.da / 2]; Marshal.Copy(k.daten, s, 0, s.Length); int m = 0; foreach (var x in s) m = Math.Max(m, Math.Abs((int)x)); Pegel = m / 32768f; var z = Zuhoerer; if (z != null) { var f = new float[s.Length]; for (int i = 0; i < f.Length; i++) f[i] = s[i] / 32768f; if (laeuft) z(f); return; } lock (daten) { daten.Add(s); verlauf.Add(Pegel); } }
    public Wav Stopp() { Zu(); lock (daten) return new Wav { Rate = Rate, D = daten.SelectMany(x => x).Select(x => x / 32768f).ToArray() }; }
    void Zu() { laeuft = false; if (faden != null && faden != Thread.CurrentThread) faden.Join(500); if (h == IntPtr.Zero) return; waveInReset(h); foreach (var k in koepfe) { waveInUnprepareHeader(h, k, gr); Marshal.FreeHGlobal(((Kopf)Marshal.PtrToStructure(k, typeof(Kopf))).daten); Marshal.FreeHGlobal(k); } koepfe.Clear(); waveInClose(h); h = IntPtr.Zero; }
    public void Dispose() { Zu(); }
}
#endif
}
