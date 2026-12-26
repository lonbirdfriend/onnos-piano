// --erststart ordner: der echte Start, wie sie ihn erlebt, einmal ganz neu und einmal am nächsten Tag. Kein Testmodus: Titelbild, Begrüßung, Lied, Studio, Spielhalle und das Sichern beim Schließen laufen wirklich.
// Alles Eigene liegt dabei im angegebenen leeren Ordner. Das Fenster steht neben dem Bildschirm und nicht in der Taskleiste, ohne Ton, Netz, Mikrofon und ohne das angeschlossene Keyboard
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Klavier {
static class Erststart {
    public static string Ordner; public static bool An { get { return Ordner != null; } }
    // Eigene Songs, Loops und Co. liegen sonst im Programmordner
    public static string Eigen(string name) { return An ? Path.Combine(Ordner, name) : Dateidialog.Fest(name); }
    public static string Stand { get { return Path.Combine(Ordner ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Person.Ordner), "stand.txt"); } }

    // Startet nacheinander zwei Programme mit demselben Ordner, selbst ohne Fenster. Erst ein neues Programm hat den Stand wirklich gelesen und nicht nur gemerkt
    const int Hoechstens = 120; public static int Los(string[] a) {
        if (a.Length > 3) return Lauf(a[1], a[2] == "2", int.Parse(a[3]));
        var ordner = Path.GetFullPath(a[1]).TrimEnd('\\'); if (Directory.Exists(ordner) && Directory.EnumerateFileSystemEntries(ordner).Any()) { Console.Error.WriteLine("Der Ordner muss leer sein, sonst träfe es womöglich einen echten Spielstand."); return 2; }
        for (int n = 1; n < 3; n++) using (var p = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--erststart \"" + ordner + "\" " + n + " " + Process.GetCurrentProcess().Id) { UseShellExecute = false })) { if (!p.WaitForExit(Hoechstens * 1000 + 10000)) { p.Kill(); return 5; } if (p.ExitCode != 0) return p.ExitCode; }
        return 0; }
    // Das Fenster sieht niemand, also könnte es auch niemand schließen: Dauert es zu lange oder ist der Aufrufer weg, beendet es sich selbst, auch wenn die Oberfläche hängt. Absturzmeldungen von Windows bleiben aus
    [DllImport("kernel32")] static extern uint SetErrorMode(uint art);
    static void Wache(int aufrufer) { SetErrorMode(0x8003); new Thread(() => { try { using (var p = Process.GetProcessById(aufrufer)) p.WaitForExit(Hoechstens * 1000); } catch (ArgumentException) { } Process.GetCurrentProcess().Kill(); }) { IsBackground = true }.Start(); }

    static int Lauf(string ordner, bool wieder, int aufrufer) {
        Wache(aufrufer); Ordner = ordner; Directory.CreateDirectory(Ordner); EigeneKlaenge.Ordner = Profile.Eigen("Eigene Klänge"); Liedtext.Eigene = Eigen("Eigene Liedtexte"); string wo = "Start"; int code = 4; var protokoll = new StringBuilder();
        var app = new Application(); Action<int, string> aus = (c, t) => { code = c; if (t != null) protokoll.AppendLine("FEHLER  " + t); app.Shutdown(c); }; app.DispatcherUnhandledException += (s, e) => { e.Handled = true; aus(3, wo + ": " + e.Exception); };
        try {
            var f = new Fenster(new Klang(false)) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, Width = 1366, Height = 730 };
            var schritte = f.ErststartSchritte(wieder).GetEnumerator(); Func<bool> bis = null; var uhr = Stopwatch.StartNew(); var takt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            takt.Tick += (s, e) => {
                if (bis != null) { if (!bis()) { if (uhr.Elapsed.TotalSeconds > 25) { takt.Stop(); aus(1, wo); } return; } protokoll.AppendLine("ok      " + wo); }
                if (schritte.MoveNext()) { wo = schritte.Current.Key; bis = schritte.Current.Value; uhr.Restart(); return; }
                takt.Stop(); code = 0; f.Close(); };
            f.Loaded += (s, e) => takt.Start(); app.Run(f); if (code == 4) protokoll.AppendLine("FEHLER  Das Fenster ging vorzeitig zu bei: " + wo);
        } catch (Exception e) { code = 3; protokoll.AppendLine("FEHLER  " + wo + ": " + e); }
        File.WriteAllText(Eigen("ergebnis" + (wieder ? 2 : 1) + ".txt"), protokoll.ToString(), Encoding.UTF8); return code;
    }
}

partial class Fenster {
    bool DeckeSagt(string t) { return decke.Visibility == Visibility.Visible && Alle<TextBlock>(decke).Any(x => x.Text.Contains(t)); }
    // Die ersten fünf Minuten ohne Keyboard, mit der echten Uhr. Pause: so viele Sekunden überlegt jemand vor jedem Ton
    internal IEnumerable<KeyValuePair<string, Func<bool>>> AnfangSchritte(Action<int> taste, double pause) {
        Func<string, Func<bool>, KeyValuePair<string, Func<bool>>> warte = (n, b) => new KeyValuePair<string, Func<bool>>(n, b); double ab = Jetzt; yield return warte("Beim ersten Mal steht man gleich im Programm", () => anfang == null && titel == null && Stand.Hole("willkommen") == 1); AnfangVonVorn(); ab = Jetzt; yield return warte("Wer mag, bekommt den Einstieg. Zuerst die eine Frage", () => anfangWo == "frage" && Jetzt - ab >= pause); Druck(Alle<Button>(anfang).First(b => Alle<TextBlock>(b).Any(t => t.Text == Spr.T("Noch nie"))));
        yield return warte("Danach ist die erste Taste dran", () => anfangWo == "ton"); ab = Jetzt; yield return warte("Zeit zum Hinsehen", () => Jetzt - ab >= pause); taste(60); yield return warte("Der erste Ton wird gefeiert, dann kommt das Lied", () => anfangWo == "melodie");
        for (int i = 0; i < anfangLied.Length; i++) { ab = Jetzt; int n = i; yield return warte("Ton " + (n + 1) + " vom Lied", () => Jetzt - ab >= pause && anfangPos == n); taste(anfangLied[n]); }
        yield return warte("Das Lied ist geschafft", () => anfangWo == "fertig" && Stand.Hole("anfang") == 3); Druck(Alle<Button>(anfang).First(b => Alle<TextBlock>(b).Any(t => t.Text == Spr.T("Deine erste Lektion")))); yield return warte("Es geht in die erste Lektion", () => anfang == null && tab == "Lernen" && Stand.Hole("willkommen") == 1 && Stand.Hole("onno:da") == 1);
    }
    // Jeder Schritt tut etwas und nennt, worauf er wartet
    internal IEnumerable<KeyValuePair<string, Func<bool>>> ErststartSchritte(bool wieder) {
        Func<string, Func<bool>, KeyValuePair<string, Func<bool>>> warte = (n, b) => new KeyValuePair<string, Func<bool>>(n, b); double ab = 0; Action<int> taste = m => { Midi(0x90, m, 90); Midi(0x80, m, 0); }; midi.Abgegeben = true;
        if (wieder) yield return warte("Lautstärke, Notennamen, Instrument und Takt-Hilfe wie verlassen", () => Math.Abs(laut.Value - .4) < .001 && !tasten.Namen && namenBox.IsChecked == false && aktuell == instrumente[2] && !loop.TaktHilfe && Math.Abs(beatLaut - .5) < .001);
        yield return warte("Das Titelbild kommt", () => titel != null); ab = Jetzt; yield return warte("Der Klang ist geladen, das Titelbild läuft", () => klangDa && Jetzt - ab > 1); taste(60); yield return warte("Eine Taste am Keyboard führt ins Programm", () => titel == null);
        if (!wieder) {
            foreach (var x in AnfangSchritte(taste, 0)) yield return x; DeckeZu(); Wechsle("Instrumente");
            yield return warte("Der Spielstand steht auf der Platte", () => File.Exists(Erststart.Stand)); }
        else { ab = Jetzt; yield return warte("Beim zweiten Mal keine Begrüßung", () => Jetzt - ab > 1.5 && anfang == null && decke.Visibility != Visibility.Visible && Stand.Hole("willkommen") == 1); yield return warte("Punkte und Kluntjes vom ersten Mal sind da", () => Stand.Hole("song:Alle meine Entchen.mid") >= 1 && Laden.Geld > 0); }

        Wechsle("Songs"); Oeffne(Directory.GetFiles("Lieder", "Alle meine Entchen.mid", SearchOption.AllDirectories)[0]); yield return warte("Ein Lied geht auf", () => lied != null && spieler != null && spieler.IsVisible);
        Start(); Durch(false); yield return warte("Am Ende kommt die Auswertung", () => auswertung != null && decke.Visibility == Visibility.Visible); DeckeZu(); yield return warte("Sie geht wieder zu", () => auswertung == null && decke.Visibility != Visibility.Visible);

        Wechsle("Studio"); yield return warte("Das Studio geht auf", () => studio != null && studio.Bausteine.Count > 0); int teile = studio.Bausteine.Count; if (wieder) yield return warte("Der Song vom letzten Mal ist noch da", () => studio.Name == "Erststart"); studio.Merke(); studio.Name = "Erststart"; studio.Spiele(); yield return warte("Der Song läuft", () => studio.Spielt); studio.Halt();
        Wechsle("Looper"); yield return warte("Der Looper geht auf", () => tab == "Looper" && File.Exists(Path.Combine(SongOrdner, "Zuletzt.song"))); Wechsle("Lernen"); yield return warte("Lernen geht auf", () => tab == "Lernen");
        ZeigeTeestube(); yield return warte("Die Teestube geht auf", () => stube != null); Stand.Merke("hab:spielautomat:0", 1); ZeigeAutomat(); yield return warte("Der Spielautomat geht auf", () => automat != null); automat.Knopf(); yield return warte("Ein Spiel startet", () => automat.Zustand == "spiel"); ab = Jetzt; for (int i = 0; i < 6; i++) { taste(48 + i * 4); double t = Jetzt; yield return warte("Töne im Spiel " + (i + 1), () => Jetzt - t > .3); }
        DeckeZu(); yield return warte("Zurück in die Teestube", () => automat == null && stube != null); DeckeZu(); Wechsle("Instrumente"); yield return warte("Zurück zum Anfang", () => stube == null && decke.Visibility != Visibility.Visible);
        laut.Value = .4; SetzeNamen(false); Waehle(instrumente[2], false); loop.TaktHilfe = false; beatLaut = .5; // und zu, das nächste Mal muss es so sein
    }
}
}
