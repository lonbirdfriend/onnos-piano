// --leerlauf ordner [sekunden] [nur=ort,ort]: Wie viel Rechenzeit braucht das Programm, wenn niemand etwas tut? Der echte Start mit echtem Bildtakt und Tonausgang, aber stumm, neben dem Bildschirm und mit eigenem leeren Ordner.
// Gemessen wird die Prozessorzeit des ganzen Prozesses (100 % = ein Kern), dazu die der Oberfläche und der drei fleißigsten übrigen Fäden
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Klavier {
static class Leerlauf {
    [DllImport("kernel32")] static extern int GetCurrentThreadId(); [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr f, int was, ref int wert, int lang); [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr f, int was, out int wert, int lang);
    static Dictionary<int, double> Faeden() { var d = new Dictionary<int, double>(); using (var p = Process.GetCurrentProcess()) foreach (ProcessThread t in p.Threads) try { d[t.Id] = t.TotalProcessorTime.TotalMilliseconds; } catch (Exception) { } return d; } // ein Faden darf unterwegs enden
    static double Ganz { get { using (var p = Process.GetCurrentProcess()) return p.TotalProcessorTime.TotalMilliseconds; } }
    public static int Los(string[] a) {
        var ordner = Path.GetFullPath(a[1]).TrimEnd('\\'); if (Directory.Exists(ordner) && Directory.EnumerateFileSystemEntries(ordner).Any()) { Console.Error.WriteLine("Der Ordner muss leer sein, sonst träfe es womöglich einen echten Spielstand."); return 2; }
        double lang = 30; if (a.Length > 2) double.TryParse(a[2], out lang); var nur = a.Where(x => x.StartsWith("nur=")).SelectMany(x => x.Substring(4).Split(',')).ToArray(); Erststart.Ordner = ordner; Directory.CreateDirectory(ordner); EigeneKlaenge.Ordner = Profile.Eigen("Eigene Klänge"); Liedtext.Eigene = Erststart.Eigen("Eigene Liedtexte");
        var protokoll = new StringBuilder(); int code = 0, schlecht = 0; var app = new Application(); app.DispatcherUnhandledException += (s, e) => { protokoll.AppendLine("FEHLER  " + e.Exception); e.Handled = true; code = 3; app.Shutdown(3); };
        Stand.Setze("laut", 0); Stand.Setze("willkommen", 1); Stand.Setze("anfang", 3); Stand.Setze("onno", 2); var f = new Fenster(new Klang(true)) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, Width = 1366, Height = 730 }; f.Leise();
        f.SourceInitialized += (s, e) => { int ja = 1; var h = new WindowInteropHelper(f).Handle; DwmSetWindowAttribute(h, 3, ref ja, 4); DwmSetWindowAttribute(h, 13, ref ja, 4); int weg; DwmGetWindowAttribute(h, 14, out weg, 4); if (weg == 0) { protokoll.AppendLine("FEHLER  Das Fenster ließ sich nicht verbergen"); code = 5; app.Shutdown(5); } }; // Windows zeigt es nirgends, auch nicht beim Verkleinern
        var plan = f.LeerlaufPlan().Where(x => nur.Length == 0 || nur.Any(n => x.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase))).ToList(); int nr = -1; double ab = 0, cpu = 0, soll = 0; int ui = GetCurrentThreadId(), bilder = 0; Dictionary<int, double> vorher = null; var uhr = Stopwatch.StartNew(); var takt = new DispatcherTimer(DispatcherPriority.Send);
        takt.Tick += (s, e) => { takt.Stop(); double z = uhr.Elapsed.TotalSeconds;
            if (nr < 0) { if (!f.LeerlaufBereit()) { takt.Interval = TimeSpan.FromMilliseconds(200); takt.Start(); return; } nr = 0; plan[0].Auf(); vorher = null; takt.Interval = TimeSpan.FromSeconds(plan[0].Vorher + 20); takt.Start(); return; } // die Klänge laden noch eine Weile nach
            if (vorher == null) { vorher = Faeden(); cpu = Ganz; ab = uhr.Elapsed.TotalSeconds; bilder = Fenster.BildNr; takt.Interval = TimeSpan.FromSeconds(lang); takt.Start(); return; }
            double dauer = (z - ab) * 10, ganz = (Ganz - cpu) / dauer; var jetzt = Faeden(); var je = jetzt.Select(x => { double v; vorher.TryGetValue(x.Key, out v); return new KeyValuePair<int, double>(x.Key, (x.Value - v) / dauer); }).ToList(); soll = plan[nr].Hoechstens; int gemalt = Fenster.BildNr - bilder; bool gut = ganz <= soll && (gemalt == 0 || !plan[nr].Still); if (!gut) schlecht++;
            protokoll.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}Leerlauf {1}: {2:0.0} % eines Kerns (höchstens {3:0}), {4:0.0} Bilder/s, Oberfläche {5:0.0} %, sonst {6}", gut ? "ok      " : "FEHLER  ", plan[nr].Name, ganz, soll, gemalt / (z - ab), je.Where(x => x.Key == ui).Sum(x => x.Value), string.Join(" / ", je.Where(x => x.Key != ui).OrderByDescending(x => x.Value).Take(3).Select(x => x.Value.ToString("0.0", CultureInfo.InvariantCulture)).ToArray())));
            if (++nr >= plan.Count) { f.Close(); return; } plan[nr].Auf(); vorher = null; takt.Interval = TimeSpan.FromSeconds(plan[nr].Vorher); takt.Start(); };
        f.Loaded += (s, e) => { takt.Interval = TimeSpan.FromMilliseconds(500); takt.Start(); }; app.Run(f); if (code == 0 && nr < plan.Count) { code = 4; protokoll.AppendLine("FEHLER  Das Fenster ging vorzeitig zu"); } File.WriteAllText(Erststart.Eigen("ergebnis.txt"), protokoll.ToString(), Encoding.UTF8); return code != 0 ? code : schlecht > 0 ? 1 : 0; }
}
partial class Fenster {
    internal class LeerlaufOrt { public string Name; public Action Auf; public double Vorher = 6, Hoechstens = 5; public bool Still = true; } // Still: kein einziges Bild. Auf der Startseite bewegt sich Onno in seiner Stube, da muss es laufen
    internal void Leise() { laut.Value = 0; klang.Laut(0); }
    internal bool LeerlaufBereit() { if (!klangDa) return false; if (titel != null) { titel.Los(); return false; } return anfang == null && decke.Visibility != Visibility.Visible; }
    internal List<LeerlaufOrt> LeerlaufPlan() { return new List<LeerlaufOrt> {
        new LeerlaufOrt { Name = "Startseite", Still = false, Hoechstens = 25, Auf = () => { Leise(); Wechsle("Instrumente"); } }, new LeerlaufOrt { Name = "Songs", Auf = () => Wechsle("Songs") }, new LeerlaufOrt { Name = "Studio", Auf = () => { tourGefragt = true; Wechsle("Studio"); } },
        new LeerlaufOrt { Name = "minimiert", Auf = () => { DeckeZu(); Wechsle("Instrumente"); WindowState = WindowState.Minimized; } } }; }
}
}
