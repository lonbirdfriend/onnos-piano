// Dateien, die niemand verlieren will: sicher schreiben und beim Start die beste lesbare Fassung finden
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace Klavier {
#if !NETZ
static class Papierkorb { public static void Weg(string f) { Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); } }
static class Zeiger { public static void Start(string was, string wo) { if (wo == null) System.Diagnostics.Process.Start(was); else System.Diagnostics.Process.Start(was, wo); } }
static class Netz_ { public static void Neustart(System.Windows.Window f) { f.Close(); } } // die Webfassung lädt stattdessen die Seite neu
#endif
static class Ablage {
    // Virenwächter und Sicherungsprogramme halten eine frische Datei manchmal einen Augenblick fest. Darum ein paar Versuche
    public static void Versuche(Action a, int mal = 5, int pause = 60) { for (int n = 1; ; n++) { try { a(); return; } catch (IOException) { if (n >= mal) throw; } catch (UnauthorizedAccessException) { if (n >= mal) throw; } Thread.Sleep(pause); } }
    // Erst daneben schreiben, wirklich bis auf die Platte, dann tauschen. Die Fassung davor bleibt als .bak liegen: Geht der Strom aus, ist immer eine heil
    public static void Schreib(string f, string t) { Versuche(() => { using (var s = new FileStream(f + ".neu", FileMode.Create, FileAccess.Write)) { foreach (var b in new[] { Encoding.UTF8.GetPreamble(), Encoding.UTF8.GetBytes(t) }) s.Write(b, 0, b.Length); s.Flush(true); } if (File.Exists(f)) File.Replace(f + ".neu", f, f + ".bak"); else File.Move(f + ".neu", f); }); }
    // Hängt eine Zahl an, bis der Name frei ist
    public static string Frei(string ordner, string name, string endung) { var f = Path.Combine(ordner, name + endung); for (int i = 2; File.Exists(f); i++) f = Path.Combine(ordner, name + " " + i + endung); return f; }
}

// Zu welcher Datei ein Song gehört, und was dort von ihm steht. Steht inzwischen etwas anderes drin oder ist sie weg, ist es nicht mehr seine
class SongDatei {
    public string Pfad; string inhalt; static readonly Dictionary<string, SongDatei> alle = new Dictionary<string, SongDatei>(StringComparer.OrdinalIgnoreCase);
    static string Lies(string f) { try { return File.ReadAllText(f, Encoding.UTF8); } catch (Exception) { return null; } }
    public static SongDatei Zu(string f) { if (f == null) return null; var t = Lies(f); SongDatei d; if (!alle.TryGetValue(f, out d) || d.inhalt != t) alle[f] = d = new SongDatei { Pfad = f, inhalt = t }; return d; }
    public static SongDatei Noch(SongDatei d) { return d != null && d.inhalt != null && d.inhalt == Lies(d.Pfad) ? d : null; }
    public void Schreib(string t) { Ablage.Schreib(Pfad, t); inhalt = t; }
}

// Der letzte Stand einer Sache in einem Ordner. Was sich beim Start nicht lesen lässt, wird beiseitegelegt und nie überschrieben
class LetzterStand {
    readonly string ordner, name, endung, f; readonly object zu = new object(); int neuester; bool fremd; // fremd: In der Datei steht noch etwas, das nicht gelesen werden konnte
    public string Beiseite { get; private set; } public bool Klemmt { get; private set; } // so heißt jetzt, was beschädigt war; ein anderes Programm hielt die Datei fest
    public LetzterStand(string ordner, string name, string endung) { this.ordner = ordner; this.name = name; this.endung = endung; f = Path.Combine(ordner, name + endung); }
    // nimm prüft und übernimmt den Text. Wirft es, taugt diese Fassung nichts, und die nächste ist dran
    public bool Lies(Action<string> nimm) {
        foreach (var x in new[] { f, f + ".neu", f + ".bak" }) {
            if (!File.Exists(x)) continue; string t = null; try { var y = x; Ablage.Versuche(() => t = File.ReadAllText(y, Encoding.UTF8), 8, 120); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (t == null) { if (x == f) fremd = Klemmt = true; continue; } if (t.Trim('\0', ' ', '\r', '\n', '\t', '\uFEFF') == "") continue;
            try { nimm(t); } catch (Exception) { try { Lege(x, "beschädigt"); } catch (IOException) { fremd |= x == f; } catch (UnauthorizedAccessException) { fremd |= x == f; } continue; }
            if (x != f && !fremd) try { File.Copy(x, f, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } return true; }
        return false; }
    void Lege(string x, string wie) { var ziel = Ablage.Frei(ordner, name + ", " + Spr.T(wie) + " " + DateTime.Now.ToString("dd.MM. HH.mm"), endung); Ablage.Versuche(() => File.Move(x, ziel)); Beiseite = Beiseite ?? Path.GetFileNameWithoutExtension(ziel); }
    // Darf aus einem Nebenfaden kommen. nr zählt hoch: Ein älterer Text überschreibt nie einen neueren
    public void Schreib(string t, int nr) { lock (zu) { if (nr < neuester) return; Directory.CreateDirectory(ordner); if (fremd) { if (File.Exists(f)) Lege(f, "nicht geöffnet"); fremd = false; } Ablage.Schreib(f, t); neuester = nr; } }
}
}
