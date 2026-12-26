// Musikdateien zum Verschicken: MP3 mit dem Encoder, den Windows selbst mitbringt (Media Foundation), Titel als ID3. Fehlt er, wie bei Windows N, bleibt es bei WAV
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;

namespace Klavier {
static class Musikdatei {
    // Erst fertig daneben schreiben, bis auf die Platte, dann umbenennen. Ein belegter Name bekommt eine Zahl, auch wenn er erst inzwischen vergeben wurde. Liefert den Pfad
    public static string Ablegen(string ordner, string name, string endung, byte[] b) {
        Directory.CreateDirectory(ordner); foreach (var alt in Directory.GetFiles(ordner, "*" + Halb)) try { File.Delete(alt); } catch (IOException) { } catch (UnauthorizedAccessException) { } // Rest von einem Absturz
        string f = Ablage.Frei(ordner, name, endung), neu = f + Halb; try { Ablage.Versuche(() => { using (var s = new FileStream(neu, FileMode.Create, FileAccess.Write)) { s.Write(b, 0, b.Length); s.Flush(true); } }); Ablage.Versuche(() => { f = Ablage.Frei(ordner, name, endung); File.Move(neu, f); }); return f; }
        catch (Exception) { try { File.Delete(neu); } catch (Exception) { } throw; } }
    public const string Halb = ".halbfertig";
}

partial class Klangdatei {
    public const int Mp3Rate = 192; // kbit/s
    [DllImport("mfplat")] static extern int MFCreateAttributes(out IntPtr a, int n); [DllImport("mfplat")] static extern int MFCreateSample(out IntPtr p); [DllImport("mfplat")] static extern int MFCreateMemoryBuffer(int n, out IntPtr p); [DllImport("mfplat")] static extern int MFCreateMFByteStreamOnStream(IStream s, out IntPtr b);
    [DllImport("mfreadwrite", CharSet = CharSet.Unicode)] static extern int MFCreateSinkWriterFromURL(string url, IntPtr strom, IntPtr attr, out IntPtr w); [DllImport("mf")] static extern int MFTranscodeGetAudioOutputAvailableTypes(ref Guid art, int welche, IntPtr wahl, out IntPtr liste); [DllImport("ole32")] static extern int CreateStreamOnHGlobal(IntPtr h, bool weg, out IStream s);
    delegate int Nichts(IntPtr t); delegate int HolStueck(IntPtr t, int nr, out IntPtr was); delegate int Dazu(IntPtr t, IntPtr typ, out int nr); delegate int SetEin(IntPtr t, int nr, IntPtr typ, IntPtr attr); delegate int SchreibProbe(IntPtr t, int nr, IntPtr probe); delegate int SetZeit(IntPtr t, long zeit); delegate int SetLang(IntPtr t, int n); delegate int SetPuffer(IntPtr t, IntPtr p); delegate int HolAnzahl(IntPtr t, out int n);
    static Guid gHaupt = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), gUnter = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), gAudio = new Guid("73647561-0000-0010-8000-00aa00389b71"), gPcm = new Guid("00000001-0000-0010-8000-00aa00389b71"), gMp3 = new Guid("00000055-0000-0010-8000-00aa00389b71"), gBits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"), gKan = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), gRate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"),
        gJeSek = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731"), gBlock = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d"), gFest = new Guid("c9173739-5e56-461c-b713-46fb995cb95f"), gBehaelter = new Guid("150ff23f-4abc-478b-ac4f-e1916fba1cca"), gBehaelterMp3 = new Guid("e438b912-83f1-4de6-9e3a-9ffbc6dd24d1"), gTyp = new Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555");
    public static bool OhneMp3; // der Selbsttest spielt damit ein Windows ohne Encoder
    // Macht aus einer fertigen WAV (Stereo, 16 Bit, 44 Byte Kopf, siehe Wav.Kopf) eine MP3. null = dieses Windows hat keinen Encoder. Läuft nebenher, stand darf zum Abbrechen werfen
    public static byte[] AlsMp3(byte[] wav, string titel, Action<double> stand = null) {
        if (OhneMp3) return null; byte[] erg = null; Exception grund = null; var t = new Thread(() => { try { lock (mfSchloss) if (!gestartet) { if (MFStartup(0x20070, 1) != 0) return; gestartet = true; } erg = Packe(wav, titel, stand); } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { } catch (Exception e) { grund = e; } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join();
        if (grund is OperationCanceledException) throw new OperationCanceledException(); if (grund != null) throw new Exception(grund.Message, grund); return erg; }
    static void Geht(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
    static byte[] Packe(byte[] wav, string titel, Action<double> stand) {
        int kan = BitConverter.ToInt16(wav, 22), rate = BitConverter.ToInt32(wav, 24), satz = kan * 2; IntPtr aus = IntPtr.Zero, ein = IntPtr.Zero, attr = IntPtr.Zero, strom = IntPtr.Zero, w = IntPtr.Zero; IStream s = null; try {
            aus = Mp3Typ(kan, rate); if (aus == IntPtr.Zero) return null; Geht(MFCreateMediaType(out ein)); Fn<SetGuid>(ein, 24)(ein, ref gHaupt, ref gAudio); Fn<SetGuid>(ein, 24)(ein, ref gUnter, ref gPcm); var zahl = Fn<SetZahl>(ein, 21); zahl(ein, ref gBits, 16); zahl(ein, ref gKan, kan); zahl(ein, ref gRate, rate); zahl(ein, ref gBlock, satz); zahl(ein, ref gJeSek, satz * rate); zahl(ein, ref gFest, 1);
            // Geschrieben wird in den Arbeitsspeicher, höchstens ein paar Megabyte. Auf die Platte kommt nur, was ganz fertig ist
            Geht(CreateStreamOnHGlobal(IntPtr.Zero, true, out s)); Geht(MFCreateMFByteStreamOnStream(s, out strom)); Geht(MFCreateAttributes(out attr, 1)); Fn<SetGuid>(attr, 24)(attr, ref gBehaelter, ref gBehaelterMp3); Geht(MFCreateSinkWriterFromURL(null, strom, attr, out w));
            int nr; Geht(Fn<Dazu>(w, 3)(w, aus, out nr)); Geht(Fn<SetEin>(w, 4)(w, nr, ein, IntPtr.Zero)); Geht(Fn<Nichts>(w, 5)(w)); var schreib = Fn<SchreibProbe>(w, 6); long alle = (wav.Length - 44) / satz;
            for (long p = 0; p < alle; ) { int n = (int)Math.Min(rate / 2, alle - p), max, da; IntPtr probe = IntPtr.Zero, pu = IntPtr.Zero, hin; try {
                    Geht(MFCreateMemoryBuffer(n * satz, out pu)); Geht(Fn<Sperr>(pu, 3)(pu, out hin, out max, out da)); Marshal.Copy(wav, (int)(44 + p * satz), hin, n * satz); Fn<Entsperr>(pu, 4)(pu); Geht(Fn<SetLang>(pu, 6)(pu, n * satz)); Geht(MFCreateSample(out probe)); Geht(Fn<SetPuffer>(probe, 42)(probe, pu)); Fn<SetZeit>(probe, 36)(probe, p * 10000000 / rate); Fn<SetZeit>(probe, 38)(probe, (long)n * 10000000 / rate); Geht(schreib(w, nr, probe));
                } finally { if (probe != IntPtr.Zero) Marshal.Release(probe); if (pu != IntPtr.Zero) Marshal.Release(pu); } p += n; if (stand != null) stand(p / (double)alle); }
            Geht(Fn<Nichts>(w, 11)(w)); System.Runtime.InteropServices.ComTypes.STATSTG st; s.Stat(out st, 1); var b = new byte[st.cbSize]; s.Seek(0, 0, IntPtr.Zero); var stueck = new byte[1 << 16]; var zahlP = Marshal.AllocHGlobal(4); try { for (int q = 0; q < b.Length; ) { s.Read(stueck, Math.Min(stueck.Length, b.Length - q), zahlP); int n = Marshal.ReadInt32(zahlP); if (n <= 0) throw new EndOfStreamException(); Array.Copy(stueck, 0, b, q, n); q += n; } } finally { Marshal.FreeHGlobal(zahlP); }
            if (st.cbSize < alle * Mp3Rate * 1000 / 8 / rate / 2) throw new EndOfStreamException(); return MitTitel(b, titel); // Eine viel zu kurze Datei wäre schlimmer als gar keine
        } finally { foreach (var x in new[] { w, strom, attr, ein, aus }) if (x != IntPtr.Zero) Marshal.Release(x); if (s != null) Marshal.ReleaseComObject(s); } }
    // Die passende Einstellung aus der Liste von Windows, null, wenn es keinen Encoder gibt
    static IntPtr Mp3Typ(int kan, int rate) {
        IntPtr liste; if (MFTranscodeGetAudioOutputAvailableTypes(ref gMp3, 0x3F, IntPtr.Zero, out liste) != 0 || liste == IntPtr.Zero) return IntPtr.Zero; IntPtr best = IntPtr.Zero; int wert = int.MaxValue; try { int n; Fn<HolAnzahl>(liste, 3)(liste, out n);
            for (int i = 0; i < n; i++) { IntPtr o, typ; if (Fn<HolStueck>(liste, 4)(liste, i, out o) != 0) continue; int hr = Marshal.QueryInterface(o, ref gTyp, out typ); Marshal.Release(o); if (hr != 0) continue; int k, r, je; var zahl = Fn<HolZahl>(typ, 7); if (zahl(typ, ref gKan, out k) == 0 && k == kan && zahl(typ, ref gRate, out r) == 0 && r == rate && zahl(typ, ref gJeSek, out je) == 0 && je >= Mp3Rate * 125 && je < wert) { wert = je; if (best != IntPtr.Zero) Marshal.Release(best); best = typ; } else Marshal.Release(typ); }
        } finally { Marshal.Release(liste); } return best; }
    // ID3 in der Fassung 2.3, die jeder Abspieler kennt: Titel und womit es gemacht ist. Kein Name, kein Datum. Windows schreibt schon ein eigenes mit der genauen Länge davor, das bleibt darin stehen: Zwei hintereinander verstehen manche Abspieler nicht
    static byte[] MitTitel(byte[] ton, string titel) {
        int ab = 0, alt = 0; if (ton.Length > 10 && ton[0] == 0x49 && ton[1] == 0x44 && ton[2] == 0x33) { ab = 10 + (ton[6] << 21 | ton[7] << 14 | ton[8] << 7 | ton[9]); if (ab > ton.Length) ab = 0; else if (ton[3] == 3 && ton[5] == 0) alt = ab - 10; }
        var o = new MemoryStream(); foreach (var x in new[] { new[] { "TIT2", titel }, new[] { "TSSE", Person.Programm } }) { if (string.IsNullOrEmpty(x[1])) continue; var t = Encoding.Unicode.GetBytes(x[1]); int n = t.Length + 5; o.Write(Encoding.ASCII.GetBytes(x[0]), 0, 4); o.Write(new byte[] { (byte)(n >> 24), (byte)(n >> 16), (byte)(n >> 8), (byte)n, 0, 0, 1, 0xFF, 0xFE }, 0, 9); o.Write(t, 0, t.Length); o.Write(new byte[2], 0, 2); }
        o.Write(ton, 10, alt); int l = (int)o.Length; var b = new byte[10 + l + ton.Length - ab]; new byte[] { 0x49, 0x44, 0x33, 3, 0, 0, (byte)(l >> 21 & 127), (byte)(l >> 14 & 127), (byte)(l >> 7 & 127), (byte)(l & 127) }.CopyTo(b, 0); o.ToArray().CopyTo(b, 10); Array.Copy(ton, ab, b, 10 + l, ton.Length - ab); return b; }
}
}
