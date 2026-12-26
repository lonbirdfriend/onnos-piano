// MIDI-Geräteauskunft: Das Programm fragt ein Keyboard einmal, was es ist (Universal SysEx, Identity Request). Wer nicht antwortet, wird nicht vermisst.
// Gefragt wird in einem eigenen Faden, damit ein klemmender Treiber höchstens sich selbst aufhält
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace Klavier {
partial class MidiEingang {
    [StructLayout(LayoutKind.Sequential)] struct Kopf { public IntPtr daten; public int platz, voll; public IntPtr nutzer; public int flaggen; public IntPtr naechster, frei; public int versatz; public IntPtr r0, r1, r2, r3, r4, r5, r6, r7; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct AusCaps { public short mid, pid; public int ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public short art, stimmen, noten, maske; public int support; }
#if !NETZ
    [DllImport("winmm")] static extern int midiInPrepareHeader(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiInUnprepareHeader(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiInAddBuffer(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiOutGetNumDevs();
    [DllImport("winmm", CharSet = CharSet.Unicode, EntryPoint = "midiOutGetDevCapsW")] static extern int midiOutGetDevCaps(IntPtr id, ref AusCaps c, int gr);
    [DllImport("winmm")] static extern int midiOutOpen(out IntPtr h, int id, IntPtr r, IntPtr inst, int flags);
    [DllImport("winmm")] static extern int midiOutPrepareHeader(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiOutUnprepareHeader(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiOutLongMsg(IntPtr h, IntPtr kopf, int gr);
    [DllImport("winmm")] static extern int midiOutReset(IntPtr h);
    [DllImport("winmm")] static extern int midiOutClose(IntPtr h);
#else // Web MIDI nennt den Namen, mehr fragen wir dort nicht
    static int midiInPrepareHeader(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiInUnprepareHeader(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiInAddBuffer(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiOutGetNumDevs() { return 0; }
    static int midiOutGetDevCaps(IntPtr id, ref AusCaps c, int gr) { return 1; }
    static int midiOutOpen(out IntPtr h, int id, IntPtr r, IntPtr inst, int flags) { h = IntPtr.Zero; return 1; }
    static int midiOutPrepareHeader(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiOutUnprepareHeader(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiOutLongMsg(IntPtr h, IntPtr kopf, int gr) { return 1; }
    static int midiOutReset(IntPtr h) { return 1; }
    static int midiOutClose(IntPtr h) { return 1; }
#endif
    static readonly int kopfGr = Marshal.SizeOf(typeof(Kopf)); const int Platz = 256;

    // Von wem die Nachricht kommt, die gerade durchläuft: gilt nur in diesem Faden, denn zwei Keyboards melden sich in zwei Fäden
    [ThreadStatic] static string quelle_; public string Quelle { get { return quelle_ ?? ""; } set { quelle_ = value; } }
    public Action<string, string> Antwort; // Gerätename und Kennung, etwa „00 20 29 36 01 00 00“. Kommt aus dem MIDI-Faden

    static IntPtr NeuerKopf(int laenge) { var d = Marshal.AllocHGlobal(laenge); var k = Marshal.AllocHGlobal(kopfGr); Marshal.StructureToPtr(new Kopf { daten = d, platz = laenge }, k, false); return k; }
    static void Weg(IntPtr k) { Marshal.FreeHGlobal(((Kopf)Marshal.PtrToStructure(k, typeof(Kopf))).daten); Marshal.FreeHGlobal(k); }

    // ---------- Empfangen ----------
    readonly Dictionary<IntPtr, List<IntPtr>> puffer = new Dictionary<IntPtr, List<IntPtr>>(); readonly Dictionary<string, List<byte>> halb = new Dictionary<string, List<byte>>();
    // Vier Puffer je Eingang reichen für die eine Antwort. Sind sie voll, gehen spätere SysEx-Daten verloren, und das schadet nicht
    void Lausche(IntPtr h) { var l = new List<IntPtr>(); for (int i = 0; i < 4; i++) { var k = NeuerKopf(Platz); if (midiInPrepareHeader(h, k, kopfGr) != 0) { Weg(k); break; } l.Add(k); if (midiInAddBuffer(h, k, kopfGr) != 0) break; } puffer[h] = l; }
    // Nach midiInReset gehören die Puffer wieder uns
    void Taub(IntPtr h) { List<IntPtr> l; if (!puffer.TryGetValue(h, out l)) return; puffer.Remove(h); foreach (var k in l) if (midiInUnprepareHeader(h, k, kopfGr) == 0) Weg(k); }
    void Lang(IntPtr h, IntPtr kopf) { string q; if (kopf == IntPtr.Zero || !wer.TryGetValue(h, out q)) return; var k = (Kopf)Marshal.PtrToStructure(kopf, typeof(Kopf)); if (k.voll <= 0 || k.voll > Platz) return; var b = new byte[k.voll]; Marshal.Copy(k.daten, b, 0, b.Length); Stueck(q, b); }
    // Manche Treiber liefern die Antwort in Stücken
    void Stueck(string name, byte[] b) {
        string kennung = null; lock (halb) { List<byte> l; if (!halb.TryGetValue(name, out l)) halb[name] = l = new List<byte>(); foreach (var x in b) { if (x == 0xF0) l.Clear(); else if (l.Count == 0 || x >= 0xF8) continue; if (x >= 0x80 && x != 0xF0 && x != 0xF7) { l.Clear(); continue; } l.Add(x); if (x == 0xF7) { kennung = kennung ?? Lies(l.ToArray()); l.Clear(); } else if (l.Count > 300) l.Clear(); } }
        var a = Antwort; if (kennung != null && a != null) a(name, kennung); }
    // Hersteller (ein oder drei Bytes), Familie und Modell aus einer vollständigen Antwort, sonst null
    public static string Lies(byte[] b) {
        if (b == null || b.Length < 11 || b[0] != 0xF0 || b[1] != 0x7E || b[3] != 6 || b[4] != 2 || b[b.Length - 1] != 0xF7) return null; int n = (b[5] == 0 ? 3 : 1) + 4; if (b.Length < 5 + n + 1) return null;
        for (int i = 1; i < b.Length - 1; i++) if (b[i] >= 0x80) return null; return string.Join(" ", b.Skip(5).Take(n).Select(x => x.ToString("X2")).ToArray()); }

    // ---------- Fragen ----------
    // Ein- und Ausgang desselben Geräts heißen gleich, bis auf „MIDIIN2 (…)“ und „MIDIOUT2 (…)“ oder ein In und Out am Ende
    public static string Stamm(string name) { var n = Regex.Replace(name ?? "", @"^\d+- ", ""); var m = Regex.Match(n, @"^MIDI(?:IN|OUT)(\d+) \((.*?)\)?$", RegexOptions.IgnoreCase); if (m.Success) n = m.Groups[2].Value + "#" + m.Groups[1].Value; return Regex.Replace(n, @"[ _-]*(MIDI )?\b(In|Out|Input|Output)(?= ?\d*$)", "", RegexOptions.IgnoreCase).Trim().ToLowerInvariant(); }
    public static Func<string, byte[][]> ProbeAntwort; // Selbsttest: was das vorgetäuschte Gerät antwortet, null = kein Ausgang oder keine Antwort
    static volatile bool fragt;
    public void Frage(string name) {
        if (Program.Test) { var a = ProbeAntwort == null ? null : ProbeAntwort(name); if (a != null) foreach (var b in a) Stueck(name, b); return; }
        if (fragt) return; fragt = true; var f = new Thread(() => { try { Thread.Sleep(400); Sende(name); } catch (Exception) { } fragt = false; }) { IsBackground = true, Name = "Auskunft" }; f.Start(); }
    static void Sende(string name) {
        int nr = -1, n = midiOutGetNumDevs(); var s = Stamm(name); if (s == "") return; for (int i = 0; i < n && nr < 0; i++) { var c = new AusCaps(); if (midiOutGetDevCaps((IntPtr)i, ref c, Marshal.SizeOf(typeof(AusCaps))) == 0 && Stamm(c.name) == s) nr = i; }
        IntPtr h; if (nr < 0 || midiOutOpen(out h, nr, IntPtr.Zero, IntPtr.Zero, 0) != 0) return; var frage = new byte[] { 0xF0, 0x7E, 0x7F, 6, 1, 0xF7 }; var k = NeuerKopf(frage.Length); bool frei = true;
        try { Marshal.Copy(frage, 0, ((Kopf)Marshal.PtrToStructure(k, typeof(Kopf))).daten, frage.Length); if (midiOutPrepareHeader(h, k, kopfGr) != 0) return; frei = false; if (midiOutLongMsg(h, k, kopfGr) == 0) for (int i = 0; i < 50 && (((Kopf)Marshal.PtrToStructure(k, typeof(Kopf))).flaggen & 1) == 0; i++) Thread.Sleep(10); if ((((Kopf)Marshal.PtrToStructure(k, typeof(Kopf))).flaggen & 1) == 0) midiOutReset(h); frei = midiOutUnprepareHeader(h, k, kopfGr) == 0; }
        finally { if (frei) Weg(k); midiOutClose(h); } }
}
}
