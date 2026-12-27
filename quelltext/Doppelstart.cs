// Ein zweiter Start, während der erste noch da ist: Schließt er gerade, wird kurz gewartet. Spielt er dabei eine neue Fassung ein, sagt ein kleines Fenster, warum es dauert
using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
static class Doppelstart {
    // Steht, solange eine neue Fassung eingespielt wird. Endet das Programm, egal wie, ist sie von selbst weg
    public static string Marke { get { return Person.Ordner + "-neu"; } }
    public static IDisposable Zeichen(string marke) { return new EventWaitHandle(false, EventResetMode.ManualReset, marke); }
    // Steht, sobald vom Programm etwas zu sehen ist. Vorher hieße „ist schon offen“ nur, dass der Start noch dauert
    public static string Da { get { return Person.Ordner + "-da"; } } static IDisposable gezeigt; public static void Gezeigt() { if (gezeigt == null) gezeigt = Zeichen(Da); }
    static bool Steht(string marke) { EventWaitHandle h; if (!EventWaitHandle.TryOpenExisting(marke, out h)) return false; h.Dispose(); return true; }

    // true: Der Platz ist jetzt frei und gehört uns. nochmal: Unsere eigene Programmdatei ist inzwischen die alte. leise: Der erste war noch beim Starten und ist jetzt zu sehen, da gibt es nichts zu sagen
    public static bool Warte(Mutex einmal, string marke, string da, double still, double geduld, double lang, Action<bool> fenster, out bool nochmal, out bool leise) {
        nochmal = leise = false; bool startet = !Steht(da); var u = Stopwatch.StartNew(); try {
            while (u.Elapsed.TotalSeconds < (nochmal ? lang : startet ? geduld : still)) {
                if (!nochmal && Steht(marke)) { nochmal = true; fenster(true); }
                if (!nochmal && startet && Steht(da)) { leise = true; return false; }
                try { if (einmal.WaitOne(40)) return true; } catch (AbandonedMutexException) { return true; }
                if (nochmal) Dispatcher.CurrentDispatcher.Invoke(new Action(() => { }), DispatcherPriority.Background); }
            return false;
        } finally { if (nochmal) fenster(false); } }

    // Ein Song wurde doppelt angeklickt, und das Programm ist schon offen: Der zweite Start reicht ihn hinüber und geht wieder
    static string Song { get { return Person.Ordner + "-song"; } } static string Zettel { get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Person.Ordner, "oeffnen.txt"); } }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int wer); static EventWaitHandle song;
    public static bool Gib(string datei) { EventWaitHandle h; if (!EventWaitHandle.TryOpenExisting(Song, out h)) return false; try { using (h) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Zettel)); System.IO.File.WriteAllText(Zettel, datei, System.Text.Encoding.UTF8); AllowSetForegroundWindow(-1); h.Set(); return true; } } catch (System.IO.IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
    public static void Horche(Action<string> da) { if (song != null) return; song = new EventWaitHandle(false, EventResetMode.AutoReset, Song); ThreadPool.RegisterWaitForSingleObject(song, (s, zu) => { try { var f = System.IO.File.ReadAllText(Zettel, System.Text.Encoding.UTF8).Trim(); System.IO.File.Delete(Zettel); if (f.EndsWith(".song", StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(f)) da(f); } catch (Exception) { } }, null, -1, false); }

    // Nichts aus dem Programmordner benutzen, auch keine Schrift: Was hier offen ist, ließe sich nicht austauschen
    public static FrameworkElement Bild() {
        Func<string, double, string, TextBlock> zeile = (t, g, f) => new TextBlock { Text = Spr.T(t), FontSize = g, FontFamily = new FontFamily("Segoe UI"), Foreground = (Brush)new BrushConverter().ConvertFromString(f), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) };
        var s = new StackPanel { Margin = new Thickness(40, 30, 40, 32) }; s.Children.Add(zeile("Eine neue Fassung wird eingespielt", 21, "#F4F7FB")); s.Children.Add(zeile("Das dauert einen Moment, dann geht es von selbst los.", 15, "#A9B7C9"));
        s.Children.Add(new ProgressBar { IsIndeterminate = true, Height = 5, Margin = new Thickness(0, 14, 0, 0), BorderThickness = new Thickness(0), Background = (Brush)new BrushConverter().ConvertFromString("#22344A"), Foreground = (Brush)new BrushConverter().ConvertFromString("#FF7A59") });
        return new Border { Background = (Brush)new BrushConverter().ConvertFromString("#101C2C"), BorderBrush = (Brush)new BrushConverter().ConvertFromString("#3E566D"), BorderThickness = new Thickness(1), Child = s }; }
    static Window w; public static void Fenster(bool da) { if (!da) { w.Close(); return; } w = new Window { Title = Person.Programm, Content = Bild(), SizeToContent = SizeToContent.WidthAndHeight, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen }; w.Show(); }
}
}
