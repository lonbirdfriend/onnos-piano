// Onnos Spaziergang als Windows-Bildschirmschoner. Kein Klang, kein Klavier, und der Spielstand wird nur gelesen
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
static class Schoner {
    const string Deutsch = "Onno geht spazieren.scr", Englisch = "Onno Goes for a Walk.scr"; public static string Datei { get { return Spr.En && File.Exists(Englisch) ? Englisch : Deutsch; } } /* Windows zeigt den Dateinamen an */ public static bool An; // An: Der Stand darf nur gelesen werden
    [StructLayout(LayoutKind.Sequential)] struct Rand { public int L, O, R, U; }
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Rand r);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    // /s, /p 123, /p:123, /c, /c:123
    public static bool Meint(string[] a) { return a.Length > 0 && a[0].Length > 1 && (a[0][0] == '/' || a[0][0] == '-') && "spc".IndexOf(char.ToLowerInvariant(a[0][1])) >= 0 && (a[0].Length == 2 || a[0][2] == ':'); }
    public static int Los(string[] a) {
        An = true; char was = char.ToLowerInvariant(a[0][1]); if (was == 'c') { MessageBox.Show(Spr.T("Onno geht spazieren, sobald sich eine Weile nichts rührt. Er trägt dabei, was er im Programm gerade anhat.\n\nWie lange gewartet wird, stellst du im Fenster dahinter ein."), Spr.T("Onno geht spazieren")); return 0; }
        if (was == 'p') { long nr; var t = a[0].Length > 3 ? a[0].Substring(3) : a.Length > 1 ? a[1] : ""; return long.TryParse(t, out nr) ? Klein(new IntPtr(nr)) : 1; } return Gross(); }

    static void Merke(Exception e) { try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "onno-schoner.txt"), e.ToString()); } catch (Exception) { } }
    static Ruhebild Bild() { var r = new Ruhebild(); var v = r.B.V; v.Hut = Hut.Jetzt; foreach (var p in Ding.Kleid) { var s = Laden.An(p); if (s != null) v.Tracht[p] = s; } Stueck b; if (v.Tracht.TryGetValue("brille", out b) && b.D.Stirn) { v.Tracht.Remove("hut"); v.Hut = ""; } v.Spiele("steh"); r.B.Hintergrund = Laden.Raum("draussen"); r.B.OrteLaden(); var z = new Random(); r.B.Gegruesst = () => v.Spiele(z.Next(2) == 0 ? "wink" : "huetchen"); return r; }
    static void Laufe(Ruhebild r, double mindest) { var uhr = Stopwatch.StartNew(); double vor = 0; var alt = TimeSpan.Zero; CompositionTarget.Rendering += (s, e) => { var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == alt) return; alt = rt; /* manchmal kommt derselbe Takt zweimal */ double j = uhr.Elapsed.TotalSeconds, nach = j - vor; vor = j; r.Takt(nach, mindest); }; }

    static int Gross() {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (s, e) => { e.Handled = true; Merke(e.Exception); app.Shutdown(); }; var uhr = Stopwatch.StartNew(); Point maus = new Point(-1, -1); Action<string> weg = w => { if (Fest.Probe && Environment.GetEnvironmentVariable("ONNO_PROBE") != null) Merke(new Exception(w)); app.Shutdown(); };
        Func<Window> fenster = () => new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, Topmost = true, Background = Brushes.Black, Cursor = Cursors.None, Title = Spr.T("Onno geht spazieren") };
        Action<Window> horche = w => { // Ein kleiner Schubs an den Tisch zählt noch nicht
            w.PreviewKeyDown += (s, e) => { e.Handled = true; weg("Taste"); }; w.PreviewMouseDown += (s, e) => { e.Handled = true; weg("Klick"); }; w.PreviewMouseWheel += (s, e) => weg("Rad"); w.MouseMove += (s, e) => { var p = w.PointToScreen(e.GetPosition(w)); if (maus.X < 0 || uhr.Elapsed.TotalSeconds < 1.5) { maus = p; return; } if ((p - maus).Length > 16) weg("Maus " + maus + " nach " + p); }; };
        double vl = SystemParameters.VirtualScreenLeft, vo = SystemParameters.VirtualScreenTop, vb = SystemParameters.VirtualScreenWidth, vh = SystemParameters.VirtualScreenHeight, b = SystemParameters.PrimaryScreenWidth, h = SystemParameters.PrimaryScreenHeight;
        if (vb > b + 1 || vh > h + 1) { var schwarz = fenster(); schwarz.Left = vl; schwarz.Top = vo; schwarz.Width = vb; schwarz.Height = vh; horche(schwarz); schwarz.Show(); } // weitere Bildschirme bleiben dunkel
        var bild = Bild(); var haupt = fenster(); haupt.Left = haupt.Top = 0; haupt.Width = b; haupt.Height = h; haupt.Content = bild; horche(haupt); haupt.Loaded += (s, e) => { haupt.Activate(); haupt.Focus(); Laufe(bild, 0); }; haupt.Show(); app.Run(); return 0; }

    // Das kleine Bild im Windows-Fenster. Es gehört Windows und verschwindet mit ihm
    static int Klein(IntPtr dort) {
        Rand r; if (!GetClientRect(dort, out r) || r.R < 4 || r.U < 4) return 1; var bild = Bild(); bild.Width = 760; bild.Height = 760.0 * r.U / r.R; var p = new HwndSourceParameters("Onno", r.R, r.U) { ParentWindow = dort, WindowStyle = 0x50000000, PositionX = 0, PositionY = 0 };
        using (var q = new HwndSource(p) { RootVisual = new Viewbox { Child = bild, Stretch = Stretch.Fill } }) { Laufe(bild, .04); var u = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; u.Tick += (s, e) => { if (!IsWindow(dort)) Dispatcher.CurrentDispatcher.InvokeShutdown(); }; u.Start(); q.Disposed += (s, e) => Dispatcher.CurrentDispatcher.InvokeShutdown(); Dispatcher.Run(); } return 0; }

#if NETZ
    public static bool Da { get { return false; } }
#else
    public static bool Da { get { return File.Exists(Datei); } }
#endif
    // Windows öffnet sein eigenes Fenster mit Onno darin. Übernommen wird er dort, mit OK
    public static bool Einrichten() { try { Process.Start(new ProcessStartInfo("rundll32.exe", "desk.cpl,InstallScreenSaver " + Path.GetFullPath(Datei)) { UseShellExecute = false }); return true; } catch (Exception) { return false; } }
}
partial class Fenster {
    Button spazierKnopf; Button SpazierKnopf() { spazierKnopf = Ui.Knopf("ph-sun-fill", null, () => RuheStart(true)); spazierKnopf.Width = spazierKnopf.Height = 38; spazierKnopf.Background = F.Flaeche; spazierKnopf.Margin = new Thickness(14, 0, -8, 0); spazierKnopf.ToolTip = Ui.Text("Onno geht spazieren, als Bildschirmschoner", 13, F.Dunkel); return spazierKnopf; }
    UIElement SchonerKnoepfe() {
        var r = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; Action<string, string, Action> k = (z, t, a) => { var b = Ui.Knopf(z, t, a); b.FontSize = 14; b.Margin = new Thickness(0, 0, 8, 8); r.Children.Add(b); }; k("ph-sun-fill", "Jetzt losgehen", () => RuheStart(true));
        if (Schoner.Da) k("ph-desktop-bold", "Als Windows-Bildschirmschoner", () => { if (Schoner.Einrichten()) Hinweis("ph-sun-fill", "Gleich kommt ein Fenster von Windows. Mit OK übernimmt Onno.", F.C("#6FD08C")); else Hinweis("ph-x-bold", "Windows macht das Fenster gerade nicht auf. Probier es später noch einmal.", F.C("#FF5D6C")); }); return r; }
}
}
