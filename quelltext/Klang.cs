// Klangerzeugung (FluidSynth) und MIDI-Eingang (Windows-Bordmittel)
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;

namespace Klavier {
#if !NETZ // im Browser: netz/bruecke/Klang.cs
static class Fs {
    const string D = "libfluidsynth-3.dll"; const CallingConvention C = CallingConvention.Cdecl;
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool SetDllDirectory(string p);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr new_fluid_settings();
    [DllImport(D, CallingConvention = C)] public static extern int fluid_settings_setstr(IntPtr s, string n, string v);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_settings_setint(IntPtr s, string n, int v);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_settings_setnum(IntPtr s, string n, double v);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr new_fluid_synth(IntPtr s);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr new_fluid_audio_driver(IntPtr s, IntPtr y);
    [DllImport(D, CallingConvention = C)] public static extern void delete_fluid_audio_driver(IntPtr d);
    [DllImport(D, CallingConvention = C)] public static extern void delete_fluid_synth(IntPtr y);
    [DllImport(D, CallingConvention = C)] static extern int fluid_synth_sfload(IntPtr y, byte[] f, int reset); [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_sfunload(IntPtr y, int id, int reset); public static int fluid_synth_sfload(IntPtr y, string f, int reset) { return fluid_synth_sfload(y, Encoding.UTF8.GetBytes(f + "\0"), reset); } // erwartet UTF-8, auch bei Umlauten im Pfad
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_program_select(IntPtr y, int ch, int sf, int bank, int prog);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_noteon(IntPtr y, int ch, int key, int vel);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_noteoff(IntPtr y, int ch, int key);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_set_gen(IntPtr y, int ch, int g, float v);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_cc(IntPtr y, int ch, int c, int v);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_pitch_bend(IntPtr y, int ch, int v);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_all_notes_off(IntPtr y, int ch);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_all_sounds_off(IntPtr y, int ch);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_pin_preset(IntPtr y, int sf, int bank, int prog);
    [DllImport(D, CallingConvention = C)] public static extern void fluid_synth_set_gain(IntPtr y, float g);
    [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_write_float(IntPtr y, int len, float[] l, int lo, int li, float[] r, int ro, int ri);
    public delegate void LogFn(int stufe, IntPtr text, IntPtr daten);
    [DllImport(D, CallingConvention = C)] public static extern IntPtr fluid_set_log_function(int stufe, LogFn f, IntPtr daten);
}
#endif

class Instrument {
    public Synth Synth; /* selbst gebauter Klang, siehe SynthForm.cs */ public string Gruppe, Name, Symbol, Kennung, Quelle; public double Sek; public float[] Bild; public Func<string> Lader; string datei; readonly object ladeSchloss = new object(); // Klänge aus Dateien werden erst gebaut, wenn sie jemand braucht
    public string Datei { get { if (Lader != null) lock (ladeSchloss) { var l = Lader; if (l != null) { try { datei = l(); } catch (Exception) { datei = null; } Lader = null; } } return datei; } set { datei = value; } } public bool Fehlt { get { return Lader == null && datei == null; } }
    public int Bank, Programm, Lage; public float Pegel = 1; public int[] Klingend = new int[0]; // Tasten, für die es Klangaufnahmen gibt; leer = alle
    // Ordnet jeder Taste einen Ton zu, der wirklich klingt: erst dieselbe Note in einer anderen Oktave, sonst der Reihe nach
    public int[] Karte() {
        var k = new int[128]; for (int m = 0; m < 128; m++) {
            int t = m + Lage; k[m] = t; if (Klingend.Length == 0 || Klingend.Length > 14 && Array.IndexOf(Klingend, t) >= 0) continue; bool ok = false;
            if (Klingend.Length <= 14) { int w = m / 12 * 7 + "0011233445566".Substring(m % 12, 1)[0] - 48; k[m] = Klingend[w % Klingend.Length]; continue; } // wenige Töne: auf die weißen Tasten verteilen
            if (!Reihe) for (int o = 12; o < 128 && !ok; o += 12) foreach (int x in new[] { t + o, t - o }) if (!ok && Array.IndexOf(Klingend, x) >= 0) { k[m] = x; ok = true; }
            if (!ok) k[m] = Klingend[((m - 36) % Klingend.Length + Klingend.Length) % Klingend.Length];
        } return k; }
    public bool Reihe; // Trommeln: der Reihe nach verteilen
    static int[] Bereich(string s) { var l = new List<int>(); foreach (var b in s.Split(',')) { var x = b.Split('-'); for (int i = int.Parse(x[0]); i <= int.Parse(x[x.Length - 1]); i++) l.Add(i); } return l.ToArray(); }
    public static List<Instrument> Lade(string datei) {
        var l = new List<Instrument>();
        foreach (var z in System.IO.File.ReadAllLines(datei, Encoding.UTF8)) {
            if (z.Trim() == "" || z[0] == '#') continue; var t = z.Split('|');
            l.Add(new Instrument { Gruppe = t[0], Name = t[1], Symbol = t[2], Datei = Klein.Finde(t[3]), Bank = int.Parse(t[4]), Programm = int.Parse(t[5]),
                Lage = t.Length > 6 ? int.Parse(t[6]) : 0, Pegel = t.Length > 7 ? float.Parse(t[7], System.Globalization.CultureInfo.InvariantCulture) : 1, Klingend = t.Length > 8 && t[8] != "" ? Bereich(t[8]) : new int[0], Reihe = t.Length > 9 && t[9] == "r" });
        }
        return l;
    }
}

partial class Klang : IDisposable {
    public static readonly string Standard = Klein.Finde("klaenge/GeneralUser-GS.sf2"); // im Paket die kleine Fassung
    IntPtr einst, synth, treiber; readonly Dictionary<string, int> geladen = new Dictionary<string, int>(); readonly object schloss = new object();
    static Fs.LogFn stumm = delegate { }; // Verweis halten, sonst räumt die Speicherverwaltung ihn weg
    volatile int[] karte; public Action<int, int, int> Mitschnitt; public string Treiber = ""; public double Verzug; // Verzug: Sekunden, bis ein Ton zu hören ist, also der Puffer und rund 10 ms für den Mischer von Windows
    public IntPtr Synth { get { return synth; } }
    public Klang(bool mitAusgabe) {
        for (int i = 1; i < 5; i++) Fs.fluid_set_log_function(i, stumm, IntPtr.Zero);
        einst = Fs.new_fluid_settings();
        Fs.fluid_settings_setint(einst, "synth.dynamic-sample-loading", 1); Fs.fluid_settings_setint(einst, "synth.polyphony", 256); Fs.fluid_settings_setint(einst, "synth.midi-channels", 224); // ab 16: Onno, damit er keiner Begleitband dazwischenfunkt; ab 32: Studio, siehe Studio.cs
        Fs.fluid_settings_setnum(einst, "synth.sample-rate", 48000); Fs.fluid_settings_setnum(einst, "synth.gain", 0.6);
        synth = Fs.new_fluid_synth(einst); if (synth == IntPtr.Zero) throw new Exception(Spr.T("Die Klänge lassen sich nicht starten.")); Klein.Anmelden(einst, synth);
        if (mitAusgabe) { ausgabe = true; ausgang = Ausgang(); Oeffne(); } // Kein Lautsprecher da? Dann öffnet ihn PruefeAusgang, sobald einer kommt
        try { Stelle(1, Standard, 0, 0); Stelle(2, Standard, 0, 0); Stelle(9, Standard, 128, 0); } catch (Exception e) { Melde(e.Message); } // ohne Begleitband geht es auch
    }
    public static bool KeinAusgang = Fest.Probe && Environment.GetEnvironmentVariable("KLAVIER_STUMM") == "1"; // nur für Prüfungen: tut so, als wäre kein Lautsprecher da
    bool Oeffne() {
            versucht = Environment.TickCount; if (KeinAusgang) return false;
            foreach (var t in new[] { "wasapi:256:3:float", "wasapi:256:3:16bits", "wasapi:512:3:16bits", "dsound:512:4:16bits" }) {
                var p = t.Split(':'); Fs.fluid_settings_setstr(einst, "audio.driver", p[0]); Fs.fluid_settings_setint(einst, "audio.period-size", int.Parse(p[1])); Fs.fluid_settings_setint(einst, "audio.periods", int.Parse(p[2])); Fs.fluid_settings_setstr(einst, "audio.sample-format", p[3]); // mit float fängt Windows Spitzen weich ab, statt sie abzuschneiden
                treiber = Fs.new_fluid_audio_driver(einst, synth); if (treiber != IntPtr.Zero) { Treiber = t; Verzug = Math.Min(.06, int.Parse(p[1]) * int.Parse(p[2]) / 48000.0 + .01); Vorrang(); break; }
            }
            return treiber != IntPtr.Zero;
    }
    // Der Tonfaden geht allem anderen vor, auch dem Malen. FluidSynth lässt ihn bei WASAPI auf gewöhnlicher Stufe laufen, deshalb wird jeder Faden gehoben, der in seiner Bibliothek begonnen hat
#if !NETZ
    [DllImport("kernel32")] static extern IntPtr OpenThread(int recht, bool erben, int id); [DllImport("kernel32")] static extern bool SetThreadPriority(IntPtr f, int stufe); [DllImport("kernel32")] static extern int GetThreadPriority(IntPtr f); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("ntdll")] static extern int NtQueryInformationThread(IntPtr f, int was, out IntPtr start, int gr, IntPtr z); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n); [DllImport("kernel32")] static extern bool GetModuleHandleEx(int art, IntPtr adresse, out IntPtr m);
    [DllImport("kernel32")] static extern int WaitForSingleObject(IntPtr h, int ms);
    void Vorrang() { faden = IntPtr.Zero; try { var motor = GetModuleHandle("libfluidsynth-3.dll"); using (var p = System.Diagnostics.Process.GetCurrentProcess()) foreach (System.Diagnostics.ProcessThread t in p.Threads) { var f = OpenThread(0x100060, false, t.Id); if (f == IntPtr.Zero) continue; IntPtr start, m; if (NtQueryInformationThread(f, 9, out start, IntPtr.Size, IntPtr.Zero) == 0 && GetModuleHandleEx(6, start, out m) && m == motor) { SetThreadPriority(f, 15); Gehoben = GetThreadPriority(f) == 15; if (faden == IntPtr.Zero && vergeben.Add(t.Id)) { faden = f; fadenNr = t.Id; continue; } } CloseHandle(f); } } catch (Exception) { } if (faden != IntPtr.Zero) findbar = true; } public static bool Gehoben;
#else
    public static bool Gehoben; void Vorrang() { } static int WaitForSingleObject(IntPtr h, int ms) { return 258; } static bool CloseHandle(IntPtr h) { return true; }
#endif
    // Kopfhörer an- oder abgesteckt: auf den neuen Standard-Ausgang von Windows umziehen. Regelmäßig aufrufen.
    string ausgang = ""; bool ausgabe; volatile bool weg; // weg: Der Ausgang ist verschwunden, sein Tonfaden mit ihm. Kommt derselbe wieder, muss er neu geöffnet werden
    // Windows kann den Tonstrom auch ungültig machen, ohne dass der Ausgang wechselt, etwa bei einer anderen Abtastrate. Dann endet nur der Tonfaden, deshalb wird sein Griff behalten. findbar: Er war schon einmal zu finden, fehlt er jetzt, ist er gleich wieder gestorben
    IntPtr faden; int fadenNr, versucht, pause; static bool findbar; static readonly HashSet<int> vergeben = new HashSet<int>(); bool FadenTot { get { return treiber != IntPtr.Zero && (faden != IntPtr.Zero ? WaitForSingleObject(faden, 0) == 0 : findbar); } }
    public void PruefeAusgang(bool erzwingen = false) {
        if (!ausgabe) return; var j = Ausgang(); if (j == "" && treiber != IntPtr.Zero && !erzwingen) { weg = true; pause = 0; return; } if (FadenTot) weg = true; if (j == ausgang && treiber != IntPtr.Zero && !erzwingen && !weg) return;
        // Lehnt derselbe Ausgang immer wieder ab, wird immer seltener gefragt: Jeder Versuch hält das Bild kurz an
        int seit = Environment.TickCount - versucht; if (erzwingen || j != ausgang || j == "") pause = 0; else { if (seit >= 0 && seit < pause) return; pause = seit >= 0 && seit < pause + 5000 ? Math.Min(15000, Math.Max(3000, pause * 2)) : 0; }
        ausgang = j; Schliesse(); if (weg) Verwerfe(); weg = false; if (j != "") Oeffne(); }
    void Schliesse() { if (treiber != IntPtr.Zero) Fs.delete_fluid_audio_driver(treiber); treiber = IntPtr.Zero; if (faden != IntPtr.Zero) { CloseHandle(faden); vergeben.Remove(fadenNr); } faden = IntPtr.Zero; }
    // Was sich ohne Tonfaden gestaut hat, soll nicht auf einmal losknallen. Instrumente, Lautstärken und Regler bleiben, wie sie sind
    void Verwerfe() { var l = new float[64]; Fs.fluid_synth_write_float(synth, 64, l, 0, 1, l, 0, 1); Fs.fluid_synth_all_sounds_off(synth, -1); Fs.fluid_synth_write_float(synth, 64, l, 0, 1, l, 0, 1); }
    public bool HatAusgang { get { return treiber != IntPtr.Zero && !weg; } }
#if !NETZ
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class GeraeteListe { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraeteListe { [PreserveSig] int EnumAudioEndpoints(int a, int b, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int richtung, int rolle, out IGeraet g); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IGeraet { [PreserveSig] int Activate(IntPtr a, int b, IntPtr c, out IntPtr d); [PreserveSig] int OpenPropertyStore(int a, out IntPtr b); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
    string Ausgang() { if (KeinAusgang) return ""; object o = null; IGeraet g = null; try { o = new GeraeteListe(); string id; return ((IGeraeteListe)o).GetDefaultAudioEndpoint(0, 0, out g) == 0 && g.GetId(out id) == 0 ? id : ""; } catch (COMException) { return ""; } catch (InvalidCastException) { return ausgang; } finally { if (g != null) Marshal.ReleaseComObject(g); if (o != null) Marshal.ReleaseComObject(o); } }
#else
    string Ausgang() { return "Browser"; }
#endif
    // Große Klänge im Speicher halten, sonst stockt ein laufender Loop beim Umschalten
    // Laden hält kurz alle Töne an, deshalb nur, wenn eine Weile niemand gespielt hat
    volatile int letzterTon = Environment.TickCount; volatile bool zu;
    // Mit 4 GB Arbeitsspeicher lohnt es nicht: Dann würde Windows dafür anderes auf die Festplatte auslagern, und das stockt viel länger
#if !NETZ
    [StructLayout(LayoutKind.Sequential)] struct Speicher { public int gr, last; public ulong ganz, frei, a, b, c, d, e; } [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Speicher s);
    static bool Knapp { get { var s = new Speicher { gr = Marshal.SizeOf(typeof(Speicher)) }; return GlobalMemoryStatusEx(ref s) && (s.ganz < 5500000000 || s.frei < 1500000000); } }
#else
    static bool Knapp { get { return false; } }
#endif
#if NETZ
    public void Vorladen(IEnumerable<Instrument> l, Func<bool> spaeter) { } // Im Browser hieße das, alles auf einmal herunterzuladen. Geholt wird, was jemand wählt
#else
    public void Vorladen(IEnumerable<Instrument> l, Func<bool> spaeter) { foreach (var i in l) if (i.Datei != Standard && Riesig(i.Datei)) { while (!zu && (spaeter() || Environment.TickCount - letzterTon < 6000)) Thread.Sleep(400); if (zu || Knapp) return; try { int b = Bank(i.Datei); using (Lade(i.Datei, i.Bank, i.Programm, System.Threading.ThreadPriority.BelowNormal)) if (Fs.fluid_synth_pin_preset(synth, b, i.Bank, i.Programm) == 0) { var w = Wo(i.Datei, i.Bank, i.Programm); lock (fest) fest.Add(w); Mehr(w, 1); } } catch (Exception e) { Melde(e.Message); } } }
#endif
    static bool Riesig(string f) { try { return Klein.Gross(f) > 50000000; } catch (Exception) { return false; } } // kaputt oder weg: Das meldet sich, wenn jemand es wählt
    // Was unterwegs schiefging, ohne dass jemand darauf wartet. Je Text nur einmal
    Action<string> meldung; readonly List<string> gemeldet = new List<string>(); public Action<string> Meldung { set { string[] l; lock (gemeldet) { meldung = value; l = gemeldet.ToArray(); } if (value != null) foreach (var t in l) value(t); } } void Melde(string t) { Action<string> m; lock (gemeldet) { if (gemeldet.Contains(t)) return; gemeldet.Add(t); m = meldung; } if (m != null) m(t); }
    // Kleine Klänge (Klein.cs) werden vor dem Wählen ausgepackt, damit FluidSynth die Töne nicht so lange anhält. Was irgendwo schon liegt, braucht das nicht: FluidSynth teilt die Proben zwischen allen Instanzen
    static readonly Dictionary<string, int> liegt = new Dictionary<string, int>(); readonly string[] belegt = new string[224]; readonly List<string> fest = new List<string>(); static string Wo(string f, int bank, int prog) { return f + "|" + bank + "|" + prog; } static void Mehr(string w, int n) { if (w == null) return; lock (liegt) { int z; liegt.TryGetValue(w, out z); liegt[w] = z + n; } }
    static Ladung Lade(string f, int bank, int prog, System.Threading.ThreadPriority stufe) { if (!Klein.IstSf3(f)) return null; Archiv a; try { a = Archiv.Hole(f); } catch (Exception) { return null; } int z; lock (liegt) liegt.TryGetValue(Wo(f, bank, prog), out z); return new Ladung(a, a.Proben(bank, prog), z == 0, stufe); }
    int Stelle(int kanal, string f, int bank, int prog) {
        int b = Bank(f), r; bool kaputt; using (var l = Lade(f, bank, prog, System.Threading.ThreadPriority.Normal)) { r = Fs.fluid_synth_program_select(synth, kanal, b, bank, prog); kaputt = l != null ? l.Kaputt : Klein.IstSf3(f); }
        if (r == 0) { var w = Wo(f, bank, prog); Mehr(w, 1); Mehr(System.Threading.Interlocked.Exchange(ref belegt[kanal], w), -1); } if (kaputt) throw new Exception(Kaputt(f)); return r; }
    public static string Kaputt(string f) { return Spr.F("Die Klangdatei „{0}“ fehlt oder ist beschädigt. Installiere {1} einfach noch einmal, deine Songs und dein Spielstand bleiben.", System.IO.Path.GetFileName(f), Person.Programm); }
    int Bank(string datei) {
        bool eigen = SynthBau.Ist(datei); if (eigen) SynthBau.Sorge(datei);
        lock (schloss) {
            int id; if (geladen.TryGetValue(datei, out id)) { if (eigen) SynthRaus(datei); return id; }
            id = Fs.fluid_synth_sfload(synth, datei, 0); if (id < 0) throw new Exception(Kaputt(datei));
            geladen[datei] = id; if (eigen) SynthRaus(datei); return id;
        }
    }
#if NETZ
    public bool Da(int kanal) { return Fs.Da(synth, kanal); }
#endif
    public void Waehle(Instrument i) {
        WaehleAuf(0, i, 1); karte = i.Karte();
    }
    public void WaehleAuf(int kanal, Instrument i, double laut) {
        Bank(i.Datei); Fs.fluid_synth_all_notes_off(synth, kanal); Fs.fluid_synth_cc(synth, kanal, 64, 0);
        if (Stelle(kanal, i.Datei, i.Bank, i.Programm) != 0) throw new Exception(Spr.F("Instrument fehlt in {0}", i.Datei));
        Lautstaerke(kanal, i, laut); if (i.Synth != null || stand[kanal] != null) Dreh(kanal, i, null);
    }
    public void Lautstaerke(int kanal, Instrument i, double laut) { Fs.fluid_synth_cc(synth, kanal, 7, (int)Math.Min(127, 100 * Math.Sqrt(i.Pegel * laut))); } // Regler 7 wirkt quadratisch
    public void Band(int kanal, int programm) { if (kanal != 9) { Dreh(kanal, null, null); try { Stelle(kanal, Standard, 0, programm); } catch (Exception e) { Melde(e.Message); } Fs.fluid_synth_cc(synth, kanal, 7, 88); } }
    public int Ton(int m) { var k = karte; return k == null || m < 0 || m > 127 ? m : k[m]; }
    // Eine Taste des Keyboards: sucht den passenden Ton und meldet sie dem Looper. Liefert den Ton, der klingt.
    public int TasteAn(int m, int v) { int t, p = Greife(m, out t); An(0, t, v); var a = Mitschnitt; if (a != null) a(9, p, v); return t; } // p: siehe StudioTonart.cs, sonst gleich m
    public void TasteAus(int m, int t) { int p; if (!Lasse(m, t, out p)) return; Aus(0, t); var a = Mitschnitt; if (a != null) a(8, p, 0); }
    public void MeinRegler(int c, int v) { Regler(0, c, v); var a = Mitschnitt; if (a != null) a(11, c, v); }
    public void MeinRad(int v) { Biege(0, v); var a = Mitschnitt; if (a != null) a(14, v & 127, v >> 7); }
    public Action<int, int> Horcher; /* nur für den Selbsttest */ public readonly int[] Eigen = new int[128]; public volatile int EigenSchlag; // wann welcher Ton zuletzt aus dem Lautsprecher kam, für LauscherSeite.cs
    // Ohne Lautsprecher bleibt es still: Der Motor rechnet dann nicht, die Töne stauten sich und knallten später alle zugleich los
    public void An(int k, int t, int v) { letzterTon = Environment.TickCount; if (k == 9) EigenSchlag = letzterTon; else if (t >= 0 && t < 128) Eigen[t] = letzterTon; var h = Horcher; if (h != null) h(k, t); if (ausgabe && !HatAusgang) return; if (t >= 0 && t < 128) { var s = stand[k]; if (s != null && s.W != null && s.W[Klavier.Synth.Einzeln] > .5) Einzeln(k, t, s); Fs.fluid_synth_noteon(synth, k, t, v); } }
    public void Aus(int k, int t) { if (t >= 0 && t < 128) Fs.fluid_synth_noteoff(synth, k, t); }
    // Formen: siehe SynthRegler.cs
    public void Regler(int k, int c, int v) { Fs.fluid_synth_cc(synth, k, c, v); }
    public void Biege(int k, int v) { Fs.fluid_synth_pitch_bend(synth, k, v); }
    public void Laut(double g) { Fs.fluid_synth_set_gain(synth, (float)g); }
    public void Dispose() { if (!zu) { for (int i = 0; i < belegt.Length; i++) Mehr(System.Threading.Interlocked.Exchange(ref belegt[i], null), -1); lock (fest) { foreach (var w in fest) Mehr(w, -1); fest.Clear(); } } zu = true; Schliesse(); }
}

// Alle angeschlossenen MIDI-Keyboards
partial class MidiEingang : IDisposable {
    delegate void Rueckruf(IntPtr h, int msg, IntPtr inst, IntPtr p1, IntPtr p2);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Caps { public short mid, pid; public int ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public int support; }
#if !NETZ
    [DllImport("winmm")] static extern int midiInGetNumDevs();
    [DllImport("winmm", CharSet = CharSet.Unicode, EntryPoint = "midiInGetDevCapsW")] static extern int midiInGetDevCaps(IntPtr id, ref Caps c, int gr);
    [DllImport("winmm")] static extern int midiInOpen(out IntPtr h, int id, Rueckruf r, IntPtr inst, int flags);
    [DllImport("winmm")] static extern int midiInStart(IntPtr h);
    [DllImport("winmm")] static extern int midiInReset(IntPtr h);
    [DllImport("winmm")] static extern int midiInClose(IntPtr h);
#else
    static int midiInGetNumDevs() { return Tasten.Namen.Count; } static int midiInGetDevCaps(IntPtr id, ref Caps c, int gr) { c.name = Tasten.Namen[(int)id]; return 0; } static int midiInOpen(out IntPtr h, int id, Rueckruf r, IntPtr inst, int flags) { return Tasten.Oeffne(out h, id, (a, b, c, d, e) => r(a, b, c, d, e)); } static int midiInStart(IntPtr h) { return 0; } static int midiInReset(IntPtr h) { return 0; } static int midiInClose(IntPtr h) { return Tasten.Zu(h); }
#endif
    readonly List<IntPtr> offen = new List<IntPtr>(); readonly Rueckruf rueck; string bekannt = null; bool[] auf = new bool[0];
    public Action<int, int, int> Nachricht; public List<string> Namen = new List<string>(); public bool Belegt; public bool Abgegeben, Mikro; /* Mikro: Das Mikrofon hört zu und zählt als Gerät */
    // Alle: was angesteckt ist, Zu: davon gerade von einem anderen Programm benutzt. Gewollt: nur dieses Gerät öffnen, null = alle. Quelle: von wem die letzte Nachricht kam
    public List<string> Alle = new List<string>(), Zu = new List<string>(); public Func<List<string>, string> Gewollt; volatile int takt; readonly object einzeln = new object(); [ThreadStatic] static int status_; int seit; volatile Dictionary<IntPtr, string> wer = new Dictionary<IntPtr, string>(); /* wird nur im Ganzen ersetzt, der MIDI-Faden liest mit */
    public bool MitTakt { get { return takt != 0 && Environment.TickCount - takt < 1000; } } // schickt laufend einen Takt: Dann gehören Start und Stopp zur eigenen Begleitautomatik des Keyboards
    public bool Frisch { get { return Environment.TickCount - seit < 1500; } } // eben erst angesteckt: Manche melden dann reihum alle Einstellungen
    [ThreadStatic] static bool gehoben; public MidiEingang() { rueck = Empfang; }
    void Empfang(IntPtr h, int msg, IntPtr inst, IntPtr p1, IntPtr p2) {
        if (!gehoben) { gehoben = true; Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Highest; } if (msg == 0x3C4) Lang(h, p1); if (msg != 0x3C3) return; int d = (int)(p1.ToInt64() & 0xFFFFFF), s = d & 0xFF; if (s < 0x80) { if (status_ == 0) return; d = d << 8 | status_; s = status_; } else if (s < 0xF0) status_ = s; else if (s < 0xF8) status_ = 0; /* Windows schreibt den Status immer dazu, mancher Treiber vielleicht nicht */ if (s == 0xF8) takt = Environment.TickCount; if (s >= 0xF0 && s != 0xFA && s != 0xFB && s != 0xFC) return; // Start, Weiter und Stopp durchlassen
        string q; if (wer.TryGetValue(h, out q)) Quelle = q; var n = Nachricht; if (n != null) lock (einzeln) n(s, (d >> 8) & 127, (d >> 16) & 127); // zwei Keyboards kommen nacheinander dran
    }
    static string Name(int i) { var c = new Caps(); return midiInGetDevCaps((IntPtr)i, ref c, Marshal.SizeOf(typeof(Caps))) == 0 ? c.name : ""; }
    // Regelmäßig aufrufen: erkennt An- und Abstecken. Liefert true bei Änderung.
    public bool Pruefe() {
        if (Abgegeben) return false; if (Program.Test) return PruefeProbe(); // der Selbsttest fasst das echte Keyboard nicht an
        int n = midiInGetNumDevs(); var l = new List<string>(); for (int i = 0; i < n; i++) l.Add(Name(i));
        var nur = Gewollt == null ? null : Gewollt(l); var jetzt = string.Join("\n", l.ToArray()) + "\n>" + nur + (Mikro ? "\n+" : ""); bool gleich = jetzt == bekannt; if (gleich && !Belegt) return false;
        if (!gleich) { Schliesse(); Namen.Clear(); auf = new bool[n]; seit = Environment.TickCount; } bool neu = !gleich, vorher = Belegt; Belegt = false; bekannt = jetzt; Alle = l; Zu = new List<string>(); if (neu && Mikro) Namen.Add(Geraet.Mikro);
        for (int i = 0; i < n; i++) { if (auf[i] || nur != null && l[i] != nur) continue; IntPtr h; if (midiInOpen(out h, i, rueck, IntPtr.Zero, 0x30000) == 0) { wer = new Dictionary<IntPtr, string>(wer) { { h, l[i] } }; Lausche(h); midiInStart(h); offen.Add(h); Namen.Add(l[i]); auf[i] = neu = true; } else { Belegt = true; Zu.Add(l[i]); } } // belegte Geräte später noch einmal versuchen, die anderen in Ruhe lassen
        return neu || vorher != Belegt;
    }
    void Schliesse() { wer = new Dictionary<IntPtr, string>(); foreach (var h in offen) { midiInReset(h); Taub(h); midiInClose(h); } offen.Clear(); } // erst wer leeren: Dann fasst Lang keinen Puffer mehr an, der gleich frei wird
    public void Abgeben() { Schliesse(); Namen.Clear(); Abgegeben = true; }
    public void Erneuern() { bekannt = null; } // nach Ruhezustand oder Aus- und Einschalten: beim nächsten Pruefe neu öffnen
    public void Zurueckholen() { Abgegeben = false; bekannt = probeAlt = null; }
    public void Dispose() { Schliesse(); }
    // Für den Selbsttest: vorgetäuschte Geräte, davon belegte
    public static string[] Probe = { "A-500S" }, ProbeZu = { }; string probeAlt;
    bool PruefeProbe() { var l = new List<string>(Probe); var nur = Gewollt == null ? null : Gewollt(l); var j = string.Join("\n", Probe) + "|" + string.Join("\n", ProbeZu) + "|" + nur + Mikro; if (j == probeAlt) return false; probeAlt = j; Alle = l; Zu = l.FindAll(x => Array.IndexOf(ProbeZu, x) >= 0); Belegt = Zu.Count > 0; Namen = l.FindAll(x => !Zu.Contains(x) && (nur == null || x == nur)); if (Mikro) Namen.Add(Geraet.Mikro); seit = Environment.TickCount - 9999; return true; }
}
}
