#if !NETZ
// Wartet eine Millisekunde, und zwar wirklich eine. Thread.Sleep(1) dauert unter Windows 11 bis zu 15 ms, sobald das Fenster verdeckt ist;
// bei 300 BPM hört man das. Der feine Zeitgeber gilt ab Windows 10 (1803), davor bleibt es bei Sleep
using System;
using System.Runtime.InteropServices;
using System.Threading;
namespace Klavier {
sealed class Taktgeber : IDisposable {
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr CreateWaitableTimerEx(IntPtr schutz, string name, int art, int recht);
    [DllImport("kernel32")] static extern bool SetWaitableTimer(IntPtr h, ref long wann, int immer, IntPtr rueck, IntPtr zu, bool wecken);
    [DllImport("kernel32")] static extern int WaitForSingleObject(IntPtr h, int ms); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    IntPtr h; public bool Fein { get { return h != IntPtr.Zero; } }
    public Taktgeber() { try { h = CreateWaitableTimerEx(IntPtr.Zero, null, 2, 0x1F0003); } catch (EntryPointNotFoundException) { } }
    public void Warte(double ms) { long t = -(long)(ms * 10000); if (h == IntPtr.Zero || ms > 5 || !SetWaitableTimer(h, ref t, 0, IntPtr.Zero, IntPtr.Zero, false)) { Thread.Sleep(Math.Max(1, (int)ms)); return; } WaitForSingleObject(h, 40); }
    public void Dispose() { if (h != IntPtr.Zero) CloseHandle(h); h = IntPtr.Zero; }
}
}
#endif
