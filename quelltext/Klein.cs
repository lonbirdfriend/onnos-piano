// Kleine Klangdateien fürs Paket: SF3 statt SF2, FLAC und Ogg Vorbis statt WAV (macht werkzeug/klaenge-klein.py). Für die Entwicklung gehen die großen weiter, Klein.Finde ist die eine Stelle, die beide findet.
// FluidSynth könnte SF3 auch selbst lesen, packt dabei aber eine Probe nach der anderen aus und hält so lange alle Töne an. Deshalb packt das Programm vorher auf mehreren Fäden aus und zeigt FluidSynth eine gewöhnliche SF2, die es nur im Arbeitsspeicher gibt. Klappt das nicht, liest FluidSynth die Datei selbst.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Klavier {
#if !NETZ // im Browser: netz/bruecke/Klang.cs
static class Klein {
    public static string Finde(string f) { if (string.IsNullOrEmpty(f)) return f; f = Dateidialog.Fest(f); if (File.Exists(f)) return f; foreach (var e in Endet(f, ".sf2") ? new[] { ".sf3" } : Endet(f, ".wav") ? new[] { ".ogg", ".flac" } : new string[0]) { var g = Path.ChangeExtension(f, e); if (File.Exists(g)) return g; } return f; }
    static bool Endet(string f, string e) { return f.EndsWith(e, StringComparison.OrdinalIgnoreCase); } public static bool IstSf3(string f) { return f != null && Endet(f, ".sf3"); } public static bool IstKlang(string f) { return Endet(f, ".ogg") || Endet(f, ".flac"); }
    public static long Gross(string f) { return IstSf3(f) ? Archiv.Hole(f).Gross : new FileInfo(f).Length; } // ausgepackt
    public static byte[] Bytes(string f) { return IstSf3(f) ? Archiv.Hole(f).Alles() : File.ReadAllBytes(f); } // immer als SF2

    // ---------- libsndfile, die auch FluidSynth benutzt ----------
    const string D = "sndfile.dll"; const CallingConvention C = CallingConvention.Cdecl;
    [StructLayout(LayoutKind.Sequential)] struct Info { public long N; public int Rate, Kanaele, Art, Teile, Springt; }
    [UnmanagedFunctionPointer(C)] delegate long Zahl(IntPtr u); [UnmanagedFunctionPointer(C)] delegate long Springe(long o, int wie, IntPtr u); [UnmanagedFunctionPointer(C)] delegate long Bewege(IntPtr z, long n, IntPtr u);
    [StructLayout(LayoutKind.Sequential)] struct Wege { public Zahl Lang; public Springe Spring; public Bewege Lies, Schreib; public Zahl Stelle; }
    [DllImport(D, CallingConvention = C)] static extern IntPtr sf_open_virtual(ref Wege w, int art, ref Info i, IntPtr u); [DllImport(D, CallingConvention = C)] static extern int sf_close(IntPtr h);
    [DllImport(D, CallingConvention = C)] static extern long sf_readf_short(IntPtr h, IntPtr z, long n); [DllImport(D, CallingConvention = C)] static extern long sf_readf_float(IntPtr h, float[] z, long n);
    static T Auf<T>(byte[] b, Func<IntPtr, Info, T> tu) {
        long p = 0; var w = new Wege { Lang = u => b.Length, Stelle = u => p, Schreib = (z, n, u) => 0, Spring = (o, wie, u) => p = Math.Max(0, Math.Min(b.Length, wie == 0 ? o : wie == 1 ? p + o : b.Length + o)), Lies = (z, n, u) => { int m = (int)Math.Max(0, Math.Min(n, b.Length - p)); if (m > 0) Marshal.Copy(b, (int)p, z, m); p += m; return m; } };
        var i = new Info(); var h = sf_open_virtual(ref w, 0x10, ref i, IntPtr.Zero); if (h == IntPtr.Zero) throw new InvalidDataException(); try { return tu(h, i); } finally { sf_close(h); foreach (var x in new Delegate[] { w.Lang, w.Stelle, w.Schreib, w.Spring, w.Lies }) GC.KeepAlive(x); } }
    // Eine Probe mit genau n Samples, 16 Bit, in frischem Speicher. Wer sie bekommt, gibt sie frei
    public static IntPtr Probe(byte[] b, int n) { return Auf(b, (h, i) => { if (i.Kanaele != 1 || i.N != n) throw new InvalidDataException(); var z = Marshal.AllocHGlobal(Math.Max(2, n * 2)); if (sf_readf_short(h, z, n) != n) { Marshal.FreeHGlobal(z); throw new InvalidDataException(); } return z; }); }
    public static float[][] Kanaele(string f, int sekunden, out int rate) { int ra = 0; var r = Auf(File.ReadAllBytes(f), (h, i) => { ra = i.Rate; int k = Math.Max(1, i.Kanaele), n = (int)Math.Min(i.N, (long)sekunden * i.Rate); var d = new float[n * k]; n = (int)Math.Max(0, sf_readf_float(h, d, n)); var a = new float[Math.Min(2, k)][]; for (int c = 0; c < a.Length; c++) { a[c] = new float[n]; for (int j = 0; j < n; j++) a[c][j] = Math.Max(-1f, Math.Min(1f, d[j * k + c])); } return a; }); rate = ra; return r; }
    // Zahl der Samples, ohne auszupacken: bei FLAC steht sie im Kopf, bei Ogg auf der letzten Seite. Kaputtes gibt 0
    public static long Laenge(Stream s, long ab, long lang, out int rate) {
        rate = 0; if (lang < 48) return 0; var k = new byte[48]; s.Position = ab; Ganz(s, k); if (k[0] == 'f' && k[1] == 'L' && k[2] == 'a' && k[3] == 'C') { rate = k[18] << 12 | k[19] << 4 | k[20] >> 4; return (long)(k[21] & 15) << 32 | (uint)(k[22] << 24 | k[23] << 16 | k[24] << 8 | k[25]); }
        if (k[0] != 'O' || k[1] != 'g' || k[28] != 1 || k[29] != 'v') return 0; rate = BitConverter.ToInt32(k, 40); int m = (int)Math.Min(lang, 66000); var e = new byte[m]; s.Position = ab + lang - m; Ganz(s, e); for (int i = m - 27; i >= 0; i--) if (e[i] == 'O' && e[i + 1] == 'g' && e[i + 2] == 'g' && e[i + 3] == 'S' && e[i + 4] == 0) return BitConverter.ToInt64(e, i + 6); return 0; }
    public static double Sekunden(string f) { using (var s = File.OpenRead(f)) { int r; long n = Laenge(s, 0, s.Length, out r); return r < 1 ? 0 : n / (double)r; } }
    public static void Ganz(Stream s, byte[] b) { for (int p = 0; p < b.Length; ) { int n = s.Read(b, p, b.Length - p); if (n <= 0) throw new EndOfStreamException(); p += n; } }

    // ---------- So liest FluidSynth: über fünf Funktionen von hier. Sie dürfen nie eine Ausnahme hinauslassen ----------
    const string M = "libfluidsynth-3.dll"; [UnmanagedFunctionPointer(C)] delegate IntPtr FOeffne(IntPtr name); [UnmanagedFunctionPointer(C)] delegate int FLies(IntPtr z, long n, IntPtr g); [UnmanagedFunctionPointer(C)] delegate int FSpring(IntPtr g, long o, int wie); [UnmanagedFunctionPointer(C)] delegate int FZu(IntPtr g); [UnmanagedFunctionPointer(C)] delegate long FStelle(IntPtr g);
    [DllImport(M, CallingConvention = C)] static extern IntPtr new_fluid_defsfloader(IntPtr einst); [DllImport(M, CallingConvention = C)] static extern int fluid_sfloader_set_callbacks(IntPtr l, FOeffne a, FLies b, FSpring c, FStelle d, FZu e); [DllImport(M, CallingConvention = C)] static extern void fluid_synth_add_sfloader(IntPtr y, IntPtr l);
    static readonly Dictionary<int, Griff> offen = new Dictionary<int, Griff>(); static int nr; static Griff G(IntPtr g) { lock (offen) return offen[(int)g]; }
    static readonly FOeffne fOeffne = n => { try { int l = 0; while (Marshal.ReadByte(n, l) != 0) l++; var b = new byte[l]; Marshal.Copy(n, b, 0, l); var f = Encoding.UTF8.GetString(b); if (!IstSf3(f)) return IntPtr.Zero; var g = new Griff(Archiv.Hole(f), Ladung.Jetzt); lock (offen) { offen[++nr] = g; return (IntPtr)nr; } } catch (Exception) { return IntPtr.Zero; } };
    static readonly FLies fLies = (z, n, g) => { try { return G(g).Lies(z, n) ? 0 : -1; } catch (Exception) { return -1; } };
    static readonly FSpring fSpring = (g, o, wie) => { try { var x = G(g); long p = wie == 0 ? o : wie == 1 ? x.Stelle + o : x.Gross + o; if (p < 0 || p > x.Gross) return -1; x.Stelle = p; return 0; } catch (Exception) { return -1; } };
    static readonly FStelle fStelle = g => { try { return G(g).Stelle; } catch (Exception) { return -1; } };
    static readonly FZu fZu = g => { try { Griff x; lock (offen) { x = offen[(int)g]; offen.Remove((int)g); } x.Dispose(); } catch (Exception) { } return 0; };
    public static void Anmelden(IntPtr einst, IntPtr synth) { try { var l = new_fluid_defsfloader(einst); if (l != IntPtr.Zero && fluid_sfloader_set_callbacks(l, fOeffne, fLies, fSpring, fStelle, fZu) == 0) fluid_synth_add_sfloader(synth, l); } catch (EntryPointNotFoundException) { } } // andere Fassung der Bibliothek: Dann liest FluidSynth selbst
}

// Eine SF3 von außen: Verzeichnis und die Orte der verpackten Proben. Von innen eine SF2 mit denselben Zahlen wie das Original
class Archiv {
    public struct Stueck { public long Ab, Ziel; public int Lang, N; }
    static readonly Dictionary<string, Archiv> alle = new Dictionary<string, Archiv>(); public readonly string Datei; public readonly long Gross; public readonly byte[] Vorn, Hinten; public readonly Stueck[] Stuecke; readonly Dictionary<int, int[]> von = new Dictionary<int, int[]>();
    public static Archiv Hole(string f) { lock (alle) { Archiv a; if (!alle.TryGetValue(f, out a)) alle[f] = a = new Archiv(f); return a; } }
    Archiv(string f) {
        Datei = f; using (var s = File.OpenRead(f)) {
            long ab = 0, lang = 0; byte[] info = null, pd = null; var k = new byte[12]; Klein.Ganz(s, k); if (Wort(k, 0) != "RIFF" || Wort(k, 8) != "sfbk") throw new InvalidDataException();
            for (long p = 12; p + 12 <= s.Length; ) { s.Position = p; Klein.Ganz(s, k); long n = BitConverter.ToUInt32(k, 4); if (n < 4 || p + 8 + n > s.Length) throw new EndOfStreamException(); var art = Wort(k, 8); if (art == "sdta") { var q = new byte[8]; Klein.Ganz(s, q); ab = p + 20; lang = BitConverter.ToUInt32(q, 4); if (lang > n - 12) throw new InvalidDataException(); } else if (n < 50000000) { var b = new byte[n - 4]; Klein.Ganz(s, b); if (art == "INFO") info = b; else if (art == "pdta") pd = b; } p += 8 + n + (n & 1); }
            if (info == null || pd == null || ab == 0) throw new InvalidDataException(); var ort = new Dictionary<string, int[]>(); foreach (var b in new[] { info, pd }) for (int p = 0; p + 8 <= b.Length; ) { int n = BitConverter.ToInt32(b, p + 4); if (n < 0 || n > b.Length - p - 8) throw new InvalidDataException(); ort[Wort(b, p)] = new[] { p + 8, n }; p += 8 + n + (n & 1); }
            int v = ort["ifil"][0]; info[v] = 2; info[v + 2] = 1; int sh = ort["shdr"][0]; Stuecke = new Stueck[ort["shdr"][1] / 46 - 1]; long ziel = 92; // zwischen den Proben etwas Stille, so will es die Norm
            for (int i = 0; i < Stuecke.Length; i++) { int q = sh + 46 * i, rate; uint a = BitConverter.ToUInt32(pd, q + 20), e = BitConverter.ToUInt32(pd, q + 24); if (e < a || e > lang) throw new InvalidDataException(); long n = Klein.Laenge(s, ab + a, e - a, out rate); if (n < 1 || n > 500000000) throw new InvalidDataException(); Stuecke[i] = new Stueck { Ab = ab + a, Lang = (int)(e - a), Ziel = ziel, N = (int)n };
                uint an = (uint)(ziel / 2), sa = BitConverter.ToUInt32(pd, q + 28), se = BitConverter.ToUInt32(pd, q + 32); Setze(pd, q + 20, an); Setze(pd, q + 24, an + (uint)n); Setze(pd, q + 28, an + sa); Setze(pd, q + 32, an + se); pd[q + 44] &= 0xEF; ziel += 2 * (n + 46); }
            Gross = 24 + info.Length + 20 + ziel + 12 + pd.Length; Vorn = Bau(w => { Schreib(w, "RIFF"); w.Write((uint)(Gross - 8)); Schreib(w, "sfbkLIST"); w.Write(info.Length + 4); Schreib(w, "INFO"); w.Write(info); Schreib(w, "LIST"); w.Write((uint)(ziel + 12)); Schreib(w, "sdtasmpl"); w.Write((uint)ziel); }); Hinten = Bau(w => { Schreib(w, "LIST"); w.Write(pd.Length + 4); Schreib(w, "pdta"); w.Write(pd); });
            if (Gross > 2000000000 || Vorn.Length + ziel + Hinten.Length != Gross) throw new InvalidDataException(); for (int i = 0; i < Stuecke.Length; i++) Stuecke[i].Ziel += Vorn.Length; Verzeichnis(pd, ort); } }
    static string Wort(byte[] b, int p) { return Encoding.ASCII.GetString(b, p, 4); } static void Schreib(BinaryWriter w, string t) { w.Write(Encoding.ASCII.GetBytes(t)); } static byte[] Bau(Action<BinaryWriter> a) { var m = new MemoryStream(); var w = new BinaryWriter(m); a(w); w.Flush(); return m.ToArray(); } static void Setze(byte[] b, int p, uint v) { for (int i = 0; i < 4; i++) b[p + i] = (byte)(v >> 8 * i); }
    // Welche Proben gehören zu welchem Instrument?
    void Verzeichnis(byte[] b, Dictionary<string, int[]> ort) {
        Func<string, int, int, int, int> z = (t, gr, i, o) => BitConverter.ToUInt16(b, ort[t][0] + gr * i + o); Func<string, string, int, int, int, List<int>> such = (bag, gen, a, e, art) => { var l = new List<int>(); for (int g = z(bag, 4, a, 0), h = z(bag, 4, e, 0); g < h; g++) if (z(gen, 4, g, 0) == art) l.Add(z(gen, 4, g, 2)); return l; };
        for (int i = 0; i < ort["phdr"][1] / 38 - 1; i++) von[z("phdr", 38, i, 22) << 16 | z("phdr", 38, i, 20)] = such("pbag", "pgen", z("phdr", 38, i, 24), z("phdr", 38, i + 1, 24), 41).Distinct().SelectMany(n => such("ibag", "igen", z("inst", 22, n, 20), z("inst", 22, n + 1, 20), 53)).Distinct().Where(x => x < Stuecke.Length).ToArray(); }
    public int[] Proben(int bank, int programm) { int[] l; return von.TryGetValue(bank << 16 | programm, out l) ? l : new int[0]; }
    public IntPtr Packe(int i) { var b = new byte[Stuecke[i].Lang]; using (var s = new FileStream(Datei, FileMode.Open, FileAccess.Read, FileShare.Read, 1)) { s.Position = Stuecke[i].Ab; Klein.Ganz(s, b); } return Klein.Probe(b, Stuecke[i].N); }
    public byte[] Alles() { var b = new byte[Gross]; var fest = GCHandle.Alloc(b, GCHandleType.Pinned); try { using (var l = new Ladung(this, Enumerable.Range(0, Stuecke.Length).ToArray(), false)) using (var g = new Griff(this, l)) if (!g.Lies(fest.AddrOfPinnedObject(), Gross)) throw new InvalidDataException(); } finally { fest.Free(); } return b; }
}

// Packt die Proben eines Instruments auf mehreren Fäden aus. Solange sie lebt, holt sich FluidSynth auf demselben Faden die Proben hier ab
class Ladung : IDisposable {
    [ThreadStatic] public static Ladung Jetzt; public static int Gepackt; // ausgepackte Proben, für den Selbsttest
    public readonly Archiv Von; readonly int[] was; readonly Dictionary<int, int> platz = new Dictionary<int, int>(); readonly IntPtr[] da; readonly bool[] fertig; readonly object schloss = new object(); int naechste, faeden; bool los; volatile bool zu; public volatile bool Kaputt; readonly Ladung vorher;
    public Ladung(Archiv a, int[] proben, bool gleich, ThreadPriority stufe = ThreadPriority.Normal) { Von = a; was = proben; Stufe = stufe; for (int i = 0; i < was.Length; i++) platz[was[i]] = i; da = new IntPtr[was.Length]; fertig = new bool[was.Length]; vorher = Jetzt; if (gleich) { Los(); lock (schloss) while (fertig.Contains(false)) Monitor.Wait(schloss); } Jetzt = this; }
    readonly ThreadPriority Stufe; void Los() { if (los) return; los = true; int n = Math.Min(was.Length, Math.Max(2, Math.Min(8, Environment.ProcessorCount - 1))); lock (schloss) faeden = n; for (int i = 0; i < n; i++) new Thread(Packe) { IsBackground = true, Priority = Stufe }.Start(); }
    void Packe() { try { for (int i; !zu && (i = Interlocked.Increment(ref naechste) - 1) < was.Length; ) { var z = IntPtr.Zero; try { z = Von.Packe(was[i]); Interlocked.Increment(ref Gepackt); } catch (Exception) { } /* Nimm versucht es noch einmal */ lock (schloss) { da[i] = z; fertig[i] = true; Monitor.PulseAll(schloss); } } } finally { lock (schloss) { faeden--; Monitor.PulseAll(schloss); } } }
    // Null: nicht lesbar
    public IntPtr Nimm(int probe) { int i; if (!platz.TryGetValue(probe, out i)) return Einzeln(probe); Los(); lock (schloss) { while (!fertig[i]) Monitor.Wait(schloss); var z = da[i]; da[i] = IntPtr.Zero; if (z != IntPtr.Zero) return z; } return Einzeln(probe); }
    IntPtr Einzeln(int probe) { try { return Von.Packe(probe); } catch (Exception) { Kaputt = true; return IntPtr.Zero; } }
    public void Dispose() { Jetzt = vorher; zu = true; lock (schloss) { while (faeden > 0) Monitor.Wait(schloss); for (int i = 0; i < da.Length; i++) if (da[i] != IntPtr.Zero) { Marshal.FreeHGlobal(da[i]); da[i] = IntPtr.Zero; } } }
}

// Eine geöffnete SF2, die es nur scheinbar gibt
class Griff : IDisposable {
    [DllImport("kernel32", EntryPoint = "RtlMoveMemory")] static extern void Kopie(IntPtr ziel, IntPtr quelle, IntPtr n); [DllImport("kernel32", EntryPoint = "RtlZeroMemory")] static extern void Null(IntPtr ziel, IntPtr n);
    readonly Archiv a; readonly Ladung l; public long Stelle; public long Gross { get { return a.Gross; } } int probe = -1; IntPtr z;
    public Griff(Archiv a, Ladung l) { this.a = a; this.l = l != null && l.Von == a ? l : null; }
    void Weg() { if (z != IntPtr.Zero) Marshal.FreeHGlobal(z); z = IntPtr.Zero; probe = -1; } public void Dispose() { Weg(); }
    public bool Lies(IntPtr ziel, long n) {
        if (n < 0 || Stelle + n > a.Gross) return false; var st = a.Stuecke; long hinten = a.Gross - a.Hinten.Length;
        while (n > 0) { long m; if (Stelle < a.Vorn.Length) { m = Math.Min(n, a.Vorn.Length - Stelle); Marshal.Copy(a.Vorn, (int)Stelle, ziel, (int)m); } else if (Stelle >= hinten) { m = Math.Min(n, a.Gross - Stelle); Marshal.Copy(a.Hinten, (int)(Stelle - hinten), ziel, (int)m); }
            else { int u = 0, o = st.Length - 1, i = -1; while (u <= o) { int q = (u + o) / 2; if (st[q].Ziel <= Stelle) { i = q; u = q + 1; } else o = q - 1; } long ende = i < 0 ? 0 : st[i].Ziel + 2L * st[i].N;
                if (i >= 0 && Stelle < ende) { if (probe != i) { Weg(); z = l != null ? l.Nimm(i) : a.Packe(i); if (z == IntPtr.Zero) return false; probe = i; } m = Math.Min(n, ende - Stelle); Kopie(ziel, IntPtr.Add(z, (int)(Stelle - st[i].Ziel)), (IntPtr)m); if (Stelle + m == ende) Weg(); }
                else { m = Math.Min(n, (i + 1 < st.Length ? st[i + 1].Ziel : hinten) - Stelle); Null(ziel, (IntPtr)m); } }
            Stelle += m; n -= m; ziel = IntPtr.Add(ziel, (int)m); } return true; }
}
#endif

// Fehlt oder klemmt eine Klangdatei, sagt es das Programm und macht mit dem Rest weiter
partial class Fenster {
    string[] stumme = new string[0]; List<Instrument> KlaengeDa(List<Instrument> alle) { var da = alle.Where(i => File.Exists(i.Datei)).ToList(); stumme = alle.Except(da).Select(i => i.Name).ToArray(); if (da.Count == 0) throw new Exception(Spr.F("Im Ordner „klaenge“ fehlen die Klänge. Installiere {0} einfach noch einmal, deine Songs und dein Spielstand bleiben.", Person.Programm)); da.AddRange(SynthWerk.Alle); return da; }
    void KlangMelden(string t) { if (titel != null) OnnoGleich(1, () => KlangMelden(t)); else Hinweis("ph-x-bold", t, F.C("#FF5D6C")); }
    void KlangHorchen() { klang.Meldung = t => Dispatcher.BeginInvoke(new Action(() => KlangMelden(t))); if (stumme.Length > 0) KlangMelden(Spr.F("Es fehlen Klänge ({0}). Installiere {1} einfach noch einmal, deine Songs und dein Spielstand bleiben.", string.Join(", ", stumme.Take(3).Select(n => Spr.T(n)).ToArray()) + (stumme.Length > 3 ? " …" : ""), Person.Programm)); }
}
}
