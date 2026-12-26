// Was die ausgelieferte Fassung fest in sich trägt, statt es aus einer Textdatei daneben zu lesen:
// ob sie aus dem Microsoft Store kommt, und ein paar Texte, die niemand zufällig finden soll. werkzeug/bauen.ps1 legt es als Anhang "fest" in die exe.
// Der Entwicklungsbau (PROBE) hat keinen Anhang und liest überall die Dateien.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

#pragma warning disable 162, 429 // je nach Bau ist die eine oder andere Hälfte unerreichbar
namespace Klavier {
static class Fest {
#if PROBE
    public const bool Probe = true;
#else
    public const bool Probe = false;
#endif
    static readonly Dictionary<string, List<string>> teile = Lies();
    // Aufbau: Zeilen "=== name", darunter der Inhalt, alles gepackt
    static Dictionary<string, List<string>> Lies() {
        var d = new Dictionary<string, List<string>>(); if (Probe) return d;
        using (var s = typeof(Fest).Assembly.GetManifestResourceStream("fest")) { if (s == null) return d; using (var z = new DeflateStream(s, CompressionMode.Decompress)) using (var r = new StreamReader(z, Encoding.UTF8)) { string x; List<string> l = null; while ((x = r.ReadLine()) != null) if (x.StartsWith("=== ")) d[x.Substring(4)] = l = new List<string>(); else if (l != null && x != "") l.Add(x); } }
        return d; }
    static List<string> Teil(string name) { List<string> l; return teile.TryGetValue(name, out l) ? l : null; }
    static string Wort(string name) { var l = Teil(name); return l == null || l.Count == 0 ? "" : l[0]; }
    // Fassung aus dem Microsoft Store: Den Nachschub liefert der Store, das Programm sucht selbst nie
    public static bool Store { get { return Wort("vertrieb") == "store"; } }
    // ---------- Wohin mit Eigenem ----------
    // Aus dem Store liegt das Programm in einem Ordner, in den niemand schreiben darf. Dann kommt alles Eigene an die eine Stelle Daten. Sonst bleibt es, wo es immer war: Songs, Loops und Klänge neben dem Programm, der Spielstand in AppData
#if NETZ
    static string Paket { get { return null; } }
#else
    [System.Runtime.InteropServices.DllImport("kernel32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetCurrentPackageFamilyName(ref int lang, StringBuilder name);
    static string Paket { get { try { int n = 256; var s = new StringBuilder(n); return GetCurrentPackageFamilyName(ref n, s) == 0 ? s.ToString() : null; } catch (EntryPointNotFoundException) { return null; } } }
#endif
    // Der Ordner vom Paket heißt für den Explorer genauso wie für das Programm. AppData biegt Windows bei Paketen um, „Ordner öffnen“ ginge dort ins Leere
    static string daten; static string Daten { get { if (daten != null) return daten; var o = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); var p = Paket; o = p != null ? Path.Combine(o, "Packages", p, "LocalState") : Path.Combine(o, "Onnos Klavier"); Directory.CreateDirectory(o); return daten = o; } }
    public static string Eigen(string name) { return Store ? Path.Combine(Daten, name.Replace('/', '\\')) : Dateidialog.Fest(name); }
    public static string Spielstand { get { return Store ? Daten : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Person.Ordner); } }
    public static string Lieder { get { return Eigen("Lieder/Eigene Songs"); } }
    public static void Sprueche(Dictionary<string, List<Spruch>> alle) {
        foreach (var z in Teil(Spr.En ? "sprueche-en" : "sprueche") ?? new List<string>()) { var t = z.Split('|'); if (t.Length < 3 || t[2].Trim() == "") continue; List<Spruch> l; if (!alle.TryGetValue(t[0].Trim(), out l)) alle[t[0].Trim()] = l = new List<Spruch>(); l.Add(new Spruch { Haltung = t[1].Trim(), Text = t[2].Trim(), Klein = t.Length > 3 ? t[3].Trim() : "" }); } }
    public static IEnumerable<string> Worte { get { return Teil("worte-en") ?? new List<string>(); } }
}
#if !PROBE
// Das Messwerkzeug fehlt in der Auslieferung, seine Fragen stehen aber mitten im Programm
static class Messung { public const bool An = false; }
partial class Fenster { void TempoLauf() { } }
partial class OnnoBuehne { static Random Wurf() { return new Random(); } static readonly List<Stueck> NurProbe = null; }
// Ohne den nachgestellten ersten Start liegt alles Eigene immer am gewöhnlichen Ort
static class Erststart {
    public const bool An = false; public static string Eigen(string name) { return Fest.Eigen(name); }
    public static string Stand { get { return Path.Combine(Fest.Spielstand, "stand.txt"); } }
}
#endif
// Die Startprobe gibt es auch in der Auslieferung, sonst wüsste niemand, ob genau diese exe läuft
partial class Fenster {
    // Startprobe: was nach den Seiten noch dazugehört
    bool ProbeSchrittWeiter(int n) {
        switch (n) {
            case 8: Wechsle("Studio"); return true;
            case 9: studio.Spiele(); return true;
            case 10: Oeffne(Directory.GetFiles("Lieder/1 Zum Anfangen", "*.mid")[0]); return true;
            case 11: zeigAuswertung = true; Start(); Durch(false); zeigAuswertung = false; if (auswertung == null) throw new Exception("Nach dem Lied kam keine Auswertung."); return true;
            case 12: DeckeZu(); Stand.Setze("hab:spielautomat:0", 1); ZeigeAutomat(); automat.Knopf(); return true;
            case 13: if (automat.Zustand != "spiel") throw new Exception("Der Spielautomat läuft nicht."); Spiel(60, 80); return true;
            case 14: DeckeZu(); DeckeZu(); Wechsle("Instrumente"); return true;
            default: return false; } }
}
}
