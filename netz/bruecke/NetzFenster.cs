// Was im Browser anders bedient wird: Dateien holen und herunterladen, Gelöschtes zurückholen, neu starten
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using IO = System.IO;

namespace Klavier {
static partial class Netz {
    // ---------- Texte: daten/netz.txt, Deutsch wie im Quelltext, dann Deutsch und Englisch für den Browser. In der App gilt davor daten/app.txt ----------
    static Dictionary<string, string> worte; public static Dictionary<string, string> Worte { get { if (worte != null) return worte; var w = new Dictionary<string, string>(); foreach (var d in Online.App ? new[] { "daten/netz.txt", "daten/app.txt" } : new[] { "daten/netz.txt" }) if (IO.File.Exists(d)) foreach (var z in IO.File.ReadAllLines(d, Encoding.UTF8)) { var t = z.Split('\t'); if (t.Length > 2 && z[0] != '#' && !(Online.Rechner && d == "daten/app.txt" && NurFinger(t[0], t[1]))) w[t[0].Replace("\\n", "\n")] = t[Spr.En ? 2 : 1].Replace("\\n", "\n"); } if (Online.Rechner) foreach (var c in "ACDTVXYZ") w["Strg+" + c] = "Cmd+" + c; return worte = w; } }
    // Auf dem Mac gibt es Maus und Tasten. Was app.txt nur wegen des Fingers anders sagt, gilt dort nicht
    static bool NurFinger(string k, string v) { return Regex.IsMatch(k, @"[Kk]lick|Maus|[Tt]astatur|Leertaste|Entf|\(Esc\)|Pfeiltaste|hierher|Strg") && !Regex.IsMatch(k, "Browser|Windows") && (!k.Contains("Strg") || v.Contains("Tipp")); }
    // Die 16 Klaviertasten der Computertastatur in der Reihenfolge der Töne, wie sie hier heißen
    public static string Buchstaben = "AWSEDFTGZHUJKOLP";
    public static Action Zwischendurch; // ruft die Seite zwischen den Bildern alle paar Millisekunden auf
    // ---------- Dateien von der Seite ----------
    static Action<string[]> wartet; public static void Waehle(string filter, bool mehrere, Action<string[]> tu) { wartet = tu; var e = Regex.Matches(filter ?? "", "\\*(\\.\\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct(); Leinwand.B.Sag("waehle", (mehrere ? "1" : "0") + "\u0001" + string.Join(",", e)); }
    const string Eingang = "Eingang"; // hier landen sie, bis das Programm sie sich ansieht. Nichts davon wird gemerkt
    static string Sicher(string n) { n = string.Join("/", n.Replace('\\', '/').Split('/').Where(x => x != "" && x != "." && x != "..").Select(x => string.Concat(x.Select(c => c < 32 || "<>:\"|?*".IndexOf(c) >= 0 ? '_' : c)))); return n == "" ? "Datei" : n; }
    internal static void Angekommen(string name, byte[] b) { var f = Path.Combine(Eingang, Sicher(name)); IO.Directory.CreateDirectory(Path.GetDirectoryName(f)); IO.File.WriteAllBytes(f, b); }
    static string[] Orte(IEnumerable<string> n) { return n.Where(x => x != "").Select(x => Path.GetFullPath(Path.Combine(Eingang, Sicher(x)))).ToArray(); }
    public static bool Fluechtig(string k) { return k.StartsWith(Eingang + "/") || k.EndsWith(".png"); }
    public static void Lade(string f) { Leinwand.B.Gib("lade", Path.GetFileName(f), File.ReadAllBytes(f)); }
}
// „Zeigen“ heißt im Browser: herunterladen. Eine Adresse öffnet sich daneben, ein Ordner wird zur Dateiauswahl
static class Zeiger {
    public static void Start(string was, string wo) {
        if (wo == null) { if (Regex.IsMatch(was, "^(https?|mailto):")) Leinwand.B.Sag("adresse", was); else Netz.Lade(was); return; }
        if (wo.StartsWith("/select,")) { Netz.Lade(wo.Substring(8).Trim('"')); return; } Netz.F.LiederWaehlen(); }
}
// Gelöschtes bleibt da, bis die Seite zugeht oder das nächste wegkommt
static class Papierkorb {
    static readonly List<KeyValuePair<string, byte[]>> letztes = new List<KeyValuePair<string, byte[]>>(); static double seit = -9; public static bool Neu;
    static void Merk(string f) { if (Stopwatch.Jetzt - seit > 1) letztes.Clear(); seit = Stopwatch.Jetzt; letztes.Add(new KeyValuePair<string, byte[]>(Path.GetFullPath(f), IO.File.ReadAllBytes(f))); if (Neu) return; Neu = true; Netz.Nebenher(() => { if (Neu && Netz.F != null) Netz.F.GeloeschtSagen(); }); }
    public static void Weg(string f) { Merk(f); File.Delete(f); }
    public static void Ordner(string o) { foreach (var f in IO.Directory.GetFiles(o, "*", SearchOption.AllDirectories)) Merk(f); Directory.Delete(o, true); }
    public static void Zurueck() { foreach (var x in letztes) if (!IO.File.Exists(x.Key)) { IO.Directory.CreateDirectory(Path.GetDirectoryName(x.Key)); File.WriteAllBytes(x.Key, x.Value); } letztes.Clear(); }
}
static class Netz_ { public static void Neustart(Window f) { if (!WerSpielt.Offen) Stand.Sichern(); Platte.Schreib(); Leinwand.B.Sag("neu", ""); } }
partial class Fenster {
    internal void LiederWaehlen() { Netz.Waehle("*.mid;*.midi;*.kar", true, LiederHolen); }
    internal void GeloeschtSagen() { Hinweis("ph-trash-bold", "Gelöscht.", F.C("#FFC857")); }
    void ZurueckHolen() { Papierkorb.Zurueck(); eigenListe = null; Profile.Neu(); WerKnopfNeu(); if (tab == "Studio") StudioLinksZeigen(); if (ewUeberblick != null) EwUeberblickNeu(); Hinweis("ph-check-bold", "Es ist wieder da.", F.C("#6FD08C")); }
}
}
