// Klang, Tasten und Mikrofon im Browser. Der Motor selbst steht in klang/ (AudioWorklet), hier sind nur die Aufrufe mit denselben Namen wie unter Windows
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;

namespace Klavier {
// Die Uhr für Looper und Studio. Der Browser hält den einen Faden manchmal einen Moment an, deshalb rechnen beide ein Stück voraus:
// In Taktvorsprung.Takt läuft diese Uhr vor, und jeder Ton bekommt den Zeitpunkt mit, an dem er klingen soll. Überall sonst zeigt sie die wirkliche Zeit
sealed class Stopwatch {
    static readonly double fein = 1.0 / System.Diagnostics.Stopwatch.Frequency; internal static double Jetzt { get { return System.Diagnostics.Stopwatch.GetTimestamp() * fein; } } internal static double Fest = -1; /* in Takt: der Zeitpunkt, für den gerade gerechnet wird */ internal static double Vor { get { return Fest < 0 ? 0 : Math.Max(0, Fest - Jetzt); } } static double Nun { get { return Fest < 0 ? Jetzt : Fest; } } double an = -1, sum;
    public static Stopwatch StartNew() { var s = new Stopwatch(); s.Start(); return s; } public void Start() { if (an < 0) an = Nun; } public void Stop() { if (an >= 0) sum += Nun - an; an = -1; } public void Restart() { sum = 0; an = Nun; } public void Reset() { sum = 0; an = -1; }
    public bool IsRunning { get { return an >= 0; } } public TimeSpan Elapsed { get { return TimeSpan.FromTicks((long)((sum + (an < 0 ? 0 : Nun - an)) * 1e7)); } } public long ElapsedMilliseconds { get { return (long)Elapsed.TotalMilliseconds; } }
}
static class Taktvorsprung {
    // Bleibt der eine Faden länger hängen als geplant ist (Zeichnen, Sichern, Aufräumen), fehlen Töne. Wo das vorkommt, wird eine Weile etwas weiter voraus geplant
    public static bool Verdeckt; static double stockt, zuletzt; internal static double Weit { get { return Verdeckt ? 1.3 : Math.Max(.07, Math.Min(.2, stockt * 1.2 + .02)); } } internal static bool Drin; static string geklagt;
    static void Miss(double j) { double l = j - zuletzt; zuletzt = j; if (Verdeckt || l > 2) return; stockt = Math.Max(l, stockt * Math.Exp(-l / 8)); }
    // Holt auf, bis so weit voraus gerechnet ist. bis: der Stand dieser Schleife, 0 = neu
    public static void Takt(ref double bis, double schritt, Func<bool> tu) { double j = Stopwatch.Jetzt; Miss(j); double ziel = j + Weit; if (bis < j) bis = j; try { Drin = true; while (bis < ziel) { Stopwatch.Fest = bis; if (!tu()) { bis = 0; break; } bis += schritt; } }
        catch (Exception e) { bis = 0; var t = e.ToString(); if (t != geklagt) Leinwand.B.Sag("fehler", geklagt = t); } /* sonst wäre die Schleife zu Ende, und Studio oder Looper stünden für immer */ finally { Drin = false; Stopwatch.Fest = -1; } }
}
static class Fs {
    public delegate void LogFn(int stufe, string text, IntPtr daten); sealed class Stumm { public double Rest; } static readonly Dictionary<IntPtr, Stumm> stumm = new Dictionary<IntPtr, Stumm>(); // Motoren ohne Lautsprecher schreiben nur mit
    static IBruecke B { get { return Leinwand.B; } }
    // Regler, die schon so stehen, gehen nicht noch einmal hinüber: Ein voller Song stellt bei jeder Änderung über tausend davon
    static readonly Dictionary<long, double> steht = new Dictionary<long, double>(); static bool Schon(IntPtr y, int art, int kan, double a, double b) { if (art == 3 && (a == 64 || a >= 120)) { if (a >= 120) steht.Clear(); return false; } if (art != 3 && art != 4) return false; long s = (long)y << 32 | (long)art << 28 | (long)kan << 12 | (long)a; double alt; if (steht.TryGetValue(s, out alt) && alt == b) return true; steht[s] = b; return false; }
    public static int Regler(IntPtr y, int ch, int c) { double v; return steht.TryGetValue((long)y << 32 | 3L << 28 | (long)ch << 12 | (long)c, out v) ? (int)v : 0; }
    static readonly Dictionary<long, int[]> gewaehlt = new Dictionary<long, int[]>(); public static int fluid_synth_get_program(IntPtr y, int ch, out int sf, out int bank, out int prog) { int[] g; sf = bank = prog = 0; if (!gewaehlt.TryGetValue((long)y << 16 | (long)ch, out g)) return -1; sf = g[0]; bank = g[1]; prog = g[2]; return 0; } public static int fluid_synth_get_active_voice_count(IntPtr y) { return (int)B.Klang("stimmen", (int)y, 0, 0, null); }
    static int Tu(IntPtr y, int art, int kan, double a = 0, double b = 0, double c = 0) {
        if (Schon(y, art, kan, a, b)) return 0; if (art == 6) gewaehlt[(long)y << 16 | (long)kan] = new[] { (int)a, (int)b, (int)c };
        Stumm s; if (stumm.TryGetValue(y, out s)) { if (s.Rest > 0) { B.KlangTu((int)y, 0, 0, 0, s.Rest, 0, 0); s.Rest = 0; } B.KlangTu((int)y, 0, art, kan, a, b, c); return 0; }
        // Wer sofort etwas ändert, während Looper oder Studio schon Töne voraus geplant haben, kommt auf demselben Kanal hinter diese: Sonst käme das Aus vor dem An. Darauf achtet der Motor (reihe in klang/motor.js)
        B.KlangTu((int)y, Taktvorsprung.Drin ? Stopwatch.Vor : 0, art, kan, a, b, c); return 0; }
    public static bool SetDllDirectory(string p) { return true; } public static IntPtr fluid_set_log_function(int stufe, LogFn f, IntPtr daten) { return IntPtr.Zero; }
    public static IntPtr new_fluid_settings() { return (IntPtr)(int)B.Klang("einst", 0, 0, 0, null); } public static int fluid_settings_setstr(IntPtr s, string n, string v) { return 0; } public static int fluid_settings_setint(IntPtr s, string n, int v) { return (int)B.Klang("stell", (int)s, v, 0, n); } public static int fluid_settings_setnum(IntPtr s, string n, double v) { return (int)B.Klang("stell", (int)s, v, 0, n); }
    public static bool NurSchreiben; public static IntPtr new_fluid_synth(IntPtr s) { var y = (IntPtr)(int)B.Klang("motor", (int)s, 0, 0, null); if (NurSchreiben) Mitschrift(y); return y; } public static IntPtr new_fluid_audio_driver(IntPtr s, IntPtr y) { return (IntPtr)(int)B.Klang("treiber", (int)s, (int)y, 0, null); } public static void delete_fluid_audio_driver(IntPtr d) { B.Klang("treiberweg", (int)d, 0, 0, null); } public static void delete_fluid_synth(IntPtr y) { if (!stumm.Remove(y)) B.Klang("motorweg", (int)y, 0, 0, null); }
    // Ab jetzt schreibt dieser Motor nur mit, gerechnet wird danach in einem Rutsch nebenher (Rechne)
    public static void Mitschrift(IntPtr y) { B.Klang("mitschrift", (int)y, 0, 0, null); stumm[y] = new Stumm(); } static readonly Dictionary<int, Action<string>> wartet = new Dictionary<int, Action<string>>(); static readonly Dictionary<int, Action<double>> staende = new Dictionary<int, Action<double>>();
    public static void Rechne(IntPtr y, Action<double> stand, Action<string> fertig) { Stumm s; if (stumm.TryGetValue(y, out s) && s.Rest > 0) { B.KlangTu((int)y, 0, 0, 0, s.Rest, 0, 0); s.Rest = 0; } wartet[(int)y] = fertig; staende[(int)y] = stand; B.Klang("rechne", (int)y, 0, 0, null); }
    internal static void Gerechnet(int y, string art, string wert) { if (art == "stand") { Action<double> st; if (staende.TryGetValue(y, out st) && st != null) st(double.Parse(wert, System.Globalization.CultureInfo.InvariantCulture)); return; } Action<string> f; if (wartet.TryGetValue(y, out f)) { wartet.Remove(y); staende.Remove(y); f(art == "fertig" ? null : wert); } }
    static readonly Dictionary<string, int> nummern = new Dictionary<string, int>(); static readonly HashSet<string> drueben = new HashSet<string>(); // Klangdateien, die das Programm selbst gebaut hat, sind schon beim Motor
    public static int fluid_synth_sfload(IntPtr y, string f, int reset) { if (!Ferne.Kennt(f) && drueben.Add(f)) { if (!File.Exists(f)) return -1; B.Gib("klang", f, File.ReadAllBytes(f)); } int id = (int)B.Klang("laden", (int)y, 0, 0, f); if (drueben.Contains(f)) nummern[f] = id; return id; }
    public static int fluid_synth_sfunload(IntPtr y, int id, int reset) { string f = null; foreach (var x in nummern) if (x.Value == id) f = x.Key; if (f == null || stumm.Count > 0) return -1; /* eine Musikdatei, die noch gerechnet wird, braucht sie vielleicht */ nummern.Remove(f); drueben.Remove(f); B.Klang("dateiweg", 0, 0, 0, f); return 0; }
    public static bool Da(IntPtr y, int kanal) { return B.Klang("da", (int)y, kanal, 0, null) != 0; }
    public static int fluid_synth_program_select(IntPtr y, int ch, int sf, int bank, int prog) { if (stumm.ContainsKey(y)) return Tu(y, 6, ch, sf, bank, prog); return (int)B.Klang("gibt", sf, bank, prog, null) == 0 ? -1 : Tu(y, 6, ch, sf, bank, prog); } public static int fluid_synth_pin_preset(IntPtr y, int sf, int bank, int prog) { return (int)B.Klang("fest", sf, bank, prog, null); }
    public static int fluid_synth_noteon(IntPtr y, int ch, int key, int vel) { return Tu(y, 1, ch, key, vel); } public static int fluid_synth_noteoff(IntPtr y, int ch, int key) { return Tu(y, 2, ch, key); } public static int fluid_synth_cc(IntPtr y, int ch, int c, int v) { return Tu(y, 3, ch, c, v); } public static int fluid_synth_set_gen(IntPtr y, int ch, int g, float v) { return Tu(y, 4, ch, g, v); } public static int fluid_synth_pitch_bend(IntPtr y, int ch, int v) { return Tu(y, 5, ch, v); }
    public static int fluid_synth_all_notes_off(IntPtr y, int ch) { return Tu(y, 7, ch); } public static int fluid_synth_all_sounds_off(IntPtr y, int ch) { return Tu(y, 8, ch); } public static void fluid_synth_set_gain(IntPtr y, float g) { Tu(y, 9, 0, g); } public static int fluid_synth_set_custom_filter(IntPtr y, int art, int wie) { return Tu(y, 10, 0, 1); }
    public static int fluid_synth_write_float(IntPtr y, int len, float[] l, int lo, int li, float[] r, int ro, int ri) { Stumm s; if (stumm.TryGetValue(y, out s)) { s.Rest += len; return 0; } var f = B.Schreib((int)y, len); if (f == null || f.Length < 2 * len) return 0; for (int i = 0; i < len; i++) { l[lo + i * li] = f[i]; r[ro + i * ri] = f[len + i]; } return 0; }
}
// Klangdateien liegen im Netz und kommen erst, wenn sie jemand braucht. Der Motor holt seine selbst, die Klangschnipsel vom Studio stehen in Ferne
static class Klein {
    public static string Finde(string f) { if (string.IsNullOrEmpty(f)) return f; f = Dateidialog.Fest(f); if (Ferne.Kennt(f) || File.Exists(f)) return f; foreach (var e in f.EndsWith(".sf2", StringComparison.OrdinalIgnoreCase) ? new[] { ".sf3" } : f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? new[] { ".ogg", ".flac" } : new string[0]) { var g = Path.ChangeExtension(f, e); if (Ferne.Kennt(g) || File.Exists(g)) return g; } return f; }
    public static bool IstSf3(string f) { return false; } public static bool IstKlang(string f) { return f.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".flac", StringComparison.OrdinalIgnoreCase); } public static long Gross(string f) { return Ferne.Kennt(f) ? Ferne.Gross(f) : new FileInfo(f).Length; } public static byte[] Bytes(string f) { return File.ReadAllBytes(f); } public static void Anmelden(IntPtr einst, IntPtr synth) { }
    public static float[][] Kanaele(string f, int sekunden, out int rate) { var d = Leinwand.B.Entpacke(File.ReadAllBytes(f)); if (d == null || d.Length < 3) throw new Exception(Spr.T("In der Datei ist kein Ton.")); rate = (int)d[0]; int k = Math.Max(1, (int)d[1]), n = Math.Min((d.Length - 2) / k, sekunden * rate); var a = new float[Math.Min(2, k)][]; for (int c = 0; c < a.Length; c++) { a[c] = new float[n]; for (int i = 0; i < n; i++) a[c][i] = Math.Max(-1f, Math.Min(1f, d[2 + i * k + c])); } return a; }
    public static double Sekunden(string f) { return Ferne.Sekunden(f); }
}
sealed class Archiv { public static Archiv Hole(string f) { return null; } public int[] Proben(int b, int p) { return null; } } sealed class Ladung : IDisposable { public bool Kaputt; public static int Gepackt; public Ladung(Archiv a, int[] p, bool g, System.Threading.ThreadPriority s) { } public void Dispose() { } }

// ---------- Keyboards über Web MIDI ----------
static class Tasten {
    public static readonly List<string> Namen = new List<string>(); static readonly Dictionary<IntPtr, KeyValuePair<string, Action<IntPtr, int, IntPtr, IntPtr, IntPtr>>> offen = new Dictionary<IntPtr, KeyValuePair<string, Action<IntPtr, int, IntPtr, IntPtr, IntPtr>>>(); static int nr;
    public static int Oeffne(out IntPtr h, int i, Action<IntPtr, int, IntPtr, IntPtr, IntPtr> r) { h = IntPtr.Zero; if (i < 0 || i >= Namen.Count) return 2; h = (IntPtr)(++nr); offen[h] = new KeyValuePair<string, Action<IntPtr, int, IntPtr, IntPtr, IntPtr>>(Namen[i], r); return 0; } public static int Zu(IntPtr h) { offen.Remove(h); return 0; }
    public static void Kommt(string name, int daten) { foreach (var x in offen.ToArray()) if (x.Value.Key == name) x.Value.Value(x.Key, 0x3C3, IntPtr.Zero, (IntPtr)daten, IntPtr.Zero); }
}
// ---------- Mikrofon, 44,1 kHz, ein Kanal. Die Stücke kommen fertig aus klang/mikro.js ----------
sealed class Mikrofon : IDisposable {
    const int Rate = 44100, Teil = 2205; public const int Laenge = 15; static Mikrofon jetzt; readonly List<float[]> daten = new List<float[]>(); readonly List<float> verlauf = new List<float>(); public float Pegel; public Action Voll; public Action<float[]> Zuhoerer; bool laeuft; public float[] Verlauf { get { return verlauf.ToArray(); } } public double Sekunden { get { return daten.Count * Teil / (double)Rate; } }
    static readonly List<string> namen = new List<string>(); public static int Geraet = -1; public static List<string> Geraete() { return new List<string>(namen); } internal static void Neu(string[] l) { namen.Clear(); for (int i = 0; i < l.Length; i++) namen.Add(l[i] == "" ? Spr.F("Mikrofon {0}", i + 1) : l[i]); }
    public string Los() { if (Program.Test) return Spr.T("Im Selbsttest bleibt das Mikrofon aus."); if (jetzt != null) jetzt.Zu(); jetzt = this; laeuft = true; Leinwand.B.Sag("mikro", Geraet + ""); return null; }
    internal static void Stueck(float[] s) { var m = jetzt; if (m == null || !m.laeuft) return; float h = 0; foreach (var x in s) h = Math.Max(h, Math.Abs(x)); m.Pegel = h; if (m.Zuhoerer != null) { m.Zuhoerer(s); return; } m.daten.Add(s); m.verlauf.Add(h); if (m.Sekunden >= Laenge) { m.laeuft = false; if (m.Voll != null) m.Voll(); } }
    public static Action<string> Klage; internal static void GehtNicht(string grund) { var m = jetzt; if (m == null) return; m.laeuft = false; if (Klage != null) Klage(Spr.T(grund == "keins" ? "Ich finde kein Mikrofon. Steck eins an oder nimm ein Headset." : "Der Browser lässt mich nicht ans Mikrofon. Erlaub es links neben der Adresse und probier es noch einmal.")); if (m.Voll != null) m.Voll(); }
    public Wav Stopp() { Zu(); return new Wav { Rate = Rate, D = daten.SelectMany(x => x).ToArray() }; } void Zu() { laeuft = false; if (jetzt == this) { jetzt = null; Leinwand.B.Sag("mikrozu", ""); } } public void Dispose() { Zu(); }
}
}
