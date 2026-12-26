#if !NETZ
// Vollbild unter Windows: ohne Rand über den ganzen Bildschirm, auf dem das Fenster gerade steht, auch über die Taskleiste. Danach steht es wieder genau da, wo es war
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Klavier {
class Vollbild {
    [StructLayout(LayoutKind.Sequential)] struct Rand { public int L, O, R, U; } [StructLayout(LayoutKind.Sequential)] struct Punkt { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Lage { public int Groesse, Art, Zeige; public Punkt Klein, Gross; public Rand Normal; } [StructLayout(LayoutKind.Sequential)] struct Schirm { public int Groesse; public Rand Ganz, Arbeit; public int Art; }
    [DllImport("user32")] static extern bool GetWindowPlacement(IntPtr w, ref Lage l); [DllImport("user32")] static extern bool SetWindowPlacement(IntPtr w, ref Lage l); [DllImport("user32")] static extern IntPtr MonitorFromWindow(IntPtr w, uint sonst);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m, ref Schirm s); [DllImport("user32")] static extern bool SetWindowPos(IntPtr w, IntPtr hinter, int x, int y, int b, int h, uint wie);
    readonly Window f; Lage vorher; WindowStyle art; ResizeMode zieh; bool gemerkt; public bool An { get; private set; } public Vollbild(Window f) { this.f = f; }
    public void Setze(bool ja) {
        if (ja == An) return; var w = new WindowInteropHelper(f).Handle; if (w == IntPtr.Zero) return;
        if (ja) {
            art = f.WindowStyle; zieh = f.ResizeMode; vorher = new Lage { Groesse = Marshal.SizeOf(typeof(Lage)) }; gemerkt = GetWindowPlacement(w, ref vorher); var s = new Schirm { Groesse = Marshal.SizeOf(typeof(Schirm)) }; bool da = GetMonitorInfo(MonitorFromWindow(w, 2), ref s); An = true;
            // Ein Fenster, das schon maximiert ist, bliebe über der Taskleiste stehen. Darum erst normal, dann auf den richtigen Bildschirm, dann groß
            f.WindowState = WindowState.Normal; f.WindowStyle = WindowStyle.None; f.ResizeMode = ResizeMode.NoResize; if (da) SetWindowPos(w, IntPtr.Zero, s.Ganz.L, s.Ganz.O, s.Ganz.R - s.Ganz.L, s.Ganz.U - s.Ganz.O, 0x4 | 0x10 | 0x20); f.WindowState = WindowState.Maximized; }
        else { An = false; f.WindowState = WindowState.Normal; f.WindowStyle = art; f.ResizeMode = zieh; if (gemerkt) { if (vorher.Zeige == 2) vorher.Zeige = 3; /* nie als Symbol zurück */ SetWindowPlacement(w, ref vorher); } else f.WindowState = WindowState.Maximized; } }
}
}
#endif
