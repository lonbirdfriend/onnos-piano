// Die Datei mit dem Spielstand: lesen, sichern, notfalls aus einer Sicherung holen. Sie kennt nur ihren Pfad, damit der Selbsttest jeden Schaden in einem eigenen Ordner nachstellen kann
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Klavier {
class Standdatei {
    public readonly Dictionary<string, int> W; public volatile bool Offen; // Offen: seit dem letzten Sichern geändert
    public volatile int Fehlt; // so oft hintereinander ließ sich nichts schreiben
    public readonly bool Gesperrt; // Datei da, aber nicht lesbar: lieber nichts speichern, als alles zu überschreiben
    readonly string datei; readonly object zu = new object(); int fassung;

    public Standdatei(string datei, bool nurLesen) {
        this.datei = datei; bool klemmt = false; Dictionary<string, int> rest = null; string restAus = null;
        foreach (var f in new[] { datei, datei + ".bak", datei + ".tag" }) {
            bool ganz; var l = new Dictionary<string, int>(); int n = Lies(f, l, out ganz);
            // Abgeschnitten: Der Rest zählt nur, wenn keine Sicherung mindestens ebenso viel weiß. Einträge fallen nie weg, weniger heißt also älter
            if (n == 1 && !ganz) { if (rest == null) { rest = l; restAus = f; } continue; }
            if (n == 1 && (rest == null || l.Count >= rest.Count)) { W = l; break; }
            if (n == 2) klemmt = true; else if (n == 0 && File.Exists(f) && !nurLesen) Beiseite(f);
        }
        if (W == null) W = rest ?? new Dictionary<string, int>(); else if (rest != null && !nurLesen) Beiseite(restAus);
        Gesperrt = W.Count == 0 && klemmt || nurLesen;
        if (W.Count > 0 && !nurLesen) try { if (!File.Exists(datei + ".tag") || File.GetLastWriteTime(datei + ".tag").Date < DateTime.Now.Date) Schreib(datei + ".tag", Inhalt()); } catch (Exception) { }
    }
    // Unbrauchbares wird aufgehoben, steht dem Sichern aber nicht mehr im Weg
    void Beiseite(string f) { try { File.Copy(f, datei + ".defekt", true); File.Delete(f); } catch (Exception) { } }
    // 1 gelesen, 0 fehlt oder unbrauchbar, 2 gesperrt. Eine ganze Datei endet immer mit einem Zeilenende
    static int Lies(string f, Dictionary<string, int> l, out bool ganz) {
        ganz = false; for (int n = 0; n < 8 && File.Exists(f); n++) try {
            var t = File.ReadAllText(f); ganz = t.EndsWith("\n"); foreach (var z in t.Split('\r', '\n')) { int i = z.LastIndexOf('='); int v; if (i > 0 && int.TryParse(z.Substring(i + 1), out v)) l[z.Substring(0, i)] = v; }
            return l.Count > 0 ? 1 : 0;
        } catch (IOException) { Thread.Sleep(120); } catch (UnauthorizedAccessException) { Thread.Sleep(120); }
        return File.Exists(f) ? 2 : 0;
    }
    byte[] Inhalt() { return new UTF8Encoding(false).GetBytes(string.Join("\r\n", W.Select(x => x.Key + "=" + x.Value).ToArray()) + "\r\n"); }
    static void Schreib(string f, byte[] b) { using (var s = new FileStream(f, FileMode.Create, FileAccess.Write)) { s.Write(b, 0, b.Length); s.Flush(true); } }
    void Ablegen(byte[] b) { Directory.CreateDirectory(Path.GetDirectoryName(datei)); Schreib(datei + ".neu", b); if (File.Exists(datei)) File.Replace(datei + ".neu", datei, datei + ".bak"); else File.Move(datei + ".neu", datei); }
    // Im laufenden Betrieb schreibt ein Nebenfaden, eine alte Festplatte hielte sonst das Bild an. Nur der jeweils neueste Stand zählt
    public void SichernNebenbei() {
        if (!Offen || Gesperrt) return; Offen = false; var b = Inhalt(); int nr = ++fassung;
        Task.Factory.StartNew(() => { lock (zu) { if (nr != fassung) return; try { Ablegen(b); Fehlt = 0; } catch (IOException) { Offen = true; Fehlt++; } catch (UnauthorizedAccessException) { Offen = true; Fehlt++; } } });
    }
    public void Sichern() { if (Gesperrt) return; lock (zu) try { if (!Offen && fassung == 0) return; fassung++; Ablegen(Inhalt()); Offen = false; Fehlt = 0; } catch (IOException) { Offen = true; Fehlt++; } catch (UnauthorizedAccessException) { Offen = true; Fehlt++; } }
}
}
