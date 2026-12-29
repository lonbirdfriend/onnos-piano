// Mehrere Spielstände an einem Computer. Hier steht nur, wo was liegt und wie sicher gewechselt wird, die Seiten dazu stehen in WerSpielt.cs.
//
// Wem gehört was?
// - Jedem Spielstand für sich: alles in stand.txt (Lieder, Lektionen, Serie, Übezeit, Kluntjes, Laden, Zimmer, Kleidung, Geheimnisse, gezeigte Hinweise und Rundgänge,
//   ansicht:*, passt:*, einst:* wie Lautstärke, Instrument und Notennamen), dazu die Ordner „Eigene Loops“, „Eigene Studio-Songs“, „Eigene Sets“ und „Eigene Klänge“, denn Songs spielen diese Aufnahmen.
// - Dem Computer, also allen gemeinsam:
//     suche:aus, gesucht                 Suche nach neuen Fassungen: Es gibt nur ein Programm, gefragt wird höchstens einmal am Tag
//     grafik, grafiktag, spartitel       was der Rechner schafft, nicht wer davor sitzt
//     geraet:*                           Keyboard-Erkennung: Es steht nur ein Keyboard da
//     spielzeit:grenze:<Kennung>         Grenze der Spielekiste je Spielstand: So können Eltern sie für jeden einstellen, ohne ihn zu öffnen
//   Außerhalb von stand.txt sind ohnehin gemeinsam: Sprache (sprache.txt), Audiogerät (nimmt das Programm von Windows), „Lieder/Eigene Songs“ und die Texte dazu in „Eigene Liedtexte“.
//
// Der erste Spielstand liegt, wo er immer lag: stand.txt im Datenordner, seine Loops, Songs und Klänge beim Programm. Solange es nur ihn gibt, entsteht hier keine einzige Datei.
// Jeder weitere ist ein eigener Ordner unter „Spielstände“ mit allem darin, auch Name und Bild. Es gibt bewusst keine Liste, die kaputtgehen könnte: Was als Ordner da ist, gibt es.
// Darum taucht ein gelöschter Spielstand von selbst wieder auf, sobald ihn jemand aus dem Papierkorb zurückholt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Klavier {
class Spielstand {
    public string Kennung = "", Ordner, Programm, Name = "", Hut = "Mütze"; public int Farbe, Nummer = 1; // Kennung "" ist der erste. Programm: Dort liegen Loops, Songs und Klänge
    public bool Erster { get { return Kennung == ""; } }
    public string Datei { get { return Path.Combine(Ordner, "stand.txt"); } }
    public string Eigen(string name) { return Path.Combine(Programm, name); }
    public string Anzeige { get { return Name != "" ? Spr.Roh(Name) : Spr.F("Spielstand {0}", Nummer); } }
}

class Profilordner {
    public const int Hoechstens = 6, Namenslaenge = 16; const string Zettel = "profil.txt", Zeiger = "aktiv.txt", Sammel = "Spielstände", Gemeinsam = "gemeinsam.txt";
    public static readonly string[] Eigenes = { "Eigene Loops", "Eigene Studio-Songs", "Eigene Sets", "Eigene Klänge" }; static readonly string[] fassungen = { "", ".neu", ".bak" }, teile = { "", ".bak", ".tag", ".neu", ".defekt" };
    readonly string wurzel, programm; public Profilordner(string wurzel, string programm) { this.wurzel = wurzel; this.programm = programm; } // wurzel null: Selbsttest ohne eigenen Ordner, es gibt genau einen und nichts wird geschrieben

    // ---------- Lesen ----------
    static bool Da(string f) { return File.Exists(f) || File.Exists(f + ".bak"); }
    public static bool Beschriftet(Spielstand s) { return s.Ordner != null && Da(Path.Combine(s.Ordner, Zettel)); }
    // Der Platz für einen Spielstand, den es hier noch nicht gibt (er kommt aus dem Konto, siehe OnlineStand.cs). Er zählt erst, wenn etwas darin liegt
    public Spielstand Platz(string kennung) { return wurzel == null ? null : kennung == "" ? Hole("", wurzel, programm) : Hole(kennung, Path.Combine(wurzel, Sammel, kennung), Path.Combine(wurzel, Sammel, kennung)); }
    // Zeilen „name=wert“ aus der ersten Fassung, die etwas taugt
    static Dictionary<string, string> Lies(string f) {
        foreach (var x in fassungen) try { if (!File.Exists(f + x)) continue; var d = new Dictionary<string, string>(); foreach (var z in File.ReadAllText(f + x, Encoding.UTF8).Split('\r', '\n')) { int i = z.IndexOf('='); if (i > 0) d[z.Substring(0, i)] = z.Substring(i + 1); } if (d.Count > 0) return d; } catch (IOException) { } catch (UnauthorizedAccessException) { }
        return new Dictionary<string, string>(); }
    public static string Sauber(string name) { var s = new string((name ?? "").Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim(); return s.Length > Namenslaenge ? s.Substring(0, Namenslaenge).Trim() : s; }
    Spielstand Hole(string kennung, string ordner, string wo) {
        var s = new Spielstand { Kennung = kennung, Ordner = ordner, Programm = wo }; if (wurzel == null) return s; var d = Lies(Path.Combine(ordner, Zettel)); string v; int n;
        if (d.TryGetValue("name", out v)) s.Name = Sauber(v); if (d.TryGetValue("hut", out v) && ProfilBild.Huete.Contains(v)) s.Hut = v; if (d.TryGetValue("farbe", out v) && int.TryParse(v, out n) && n >= 0 && n < ProfilBild.Farben.Length) s.Farbe = n; return s; }
    public List<Spielstand> Alle() {
        var l = new List<Spielstand>(); if (wurzel != null) try { var o = Path.Combine(wurzel, Sammel); if (Directory.Exists(o)) foreach (var d in Directory.GetDirectories(o).OrderBy(x => x, StringComparer.Ordinal)) if (Da(Path.Combine(d, Zettel)) || Da(Path.Combine(d, "stand.txt"))) l.Add(Hole(Path.GetFileName(d), d, d)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        // Der erste kann gelöscht sein, aber nur, wenn es andere gibt
        if (l.Count == 0 || Da(Path.Combine(wurzel, "stand.txt")) || File.Exists(Path.Combine(wurzel, "stand.txt.tag")) || Da(Path.Combine(wurzel, Zettel))) l.Insert(0, Hole("", wurzel, programm));
        for (int i = 0; i < l.Count; i++) l[i].Nummer = i + 1; return l; }
    // Wer zuletzt dran war. Ein leerer oder unsinniger Zeiger schadet nicht: Dann gilt die Fassung davor, sonst der erste
    public Spielstand Aktiv(string wunsch = null) {
        var l = Alle(); foreach (var k in new[] { wunsch }.Concat(wurzel == null || l.Count < 2 ? new string[0] : fassungen.Select(x => { try { var f = Path.Combine(wurzel, Zeiger) + x; return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8).Trim('\0', ' ', '\r', '\n', '\uFEFF') : null; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }))) if (!string.IsNullOrEmpty(k)) { var s = l.FirstOrDefault(x => Zeichen(x) == k); if (s != null) return s; }
        return l[0]; }
    public static string Zeichen(Spielstand s) { return s.Erster ? "-" : s.Kennung; }

    // ---------- Schreiben ----------
    public void Merke(Spielstand s) { if (wurzel != null && Alle().Count > 1) Ablage.Schreib(Path.Combine(wurzel, Zeiger), Zeichen(s) + "\r\n"); }
    public void Beschrifte(Spielstand s) { if (wurzel == null) return; Directory.CreateDirectory(s.Ordner); Ablage.Schreib(Path.Combine(s.Ordner, Zettel), "name=" + s.Name + "\r\nfarbe=" + s.Farbe + "\r\nhut=" + s.Hut + "\r\n"); }
    string NeuerOrdner(out string kennung) { var n = DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss", System.Globalization.CultureInfo.InvariantCulture); kennung = n; for (int i = 2; Directory.Exists(Path.Combine(wurzel, Sammel, kennung)); i++) kennung = n + " " + i; return Path.Combine(wurzel, Sammel, kennung); }
    // Der Ordner zählt erst, wenn der Zettel darin fertig geschrieben ist. Bricht es vorher ab, ist nur ein leerer Ordner übrig
    public Spielstand Anlegen(string name, int farbe, string hut) {
        var l = Alle(); if (wurzel == null || l.Count >= Hoechstens) return null; string k; var o = NeuerOrdner(out k); name = Sauber(name); if (name == "") name = Spr.F("Spielstand {0}", l.Count + 1);
        var s = new Spielstand { Kennung = k, Ordner = o, Programm = o, Name = name, Farbe = farbe, Hut = hut, Nummer = l.Count + 1 }; Beschrifte(s); return s; }

    // Was für alle gilt, liegt ab dem zweiten Spielstand in einer eigenen Datei. Angefangen wird sie mit dem, was der erste davon schon wusste
    public Standdatei Gemeinsames(Dictionary<string, int> erster, bool nurLesen) {
        if (wurzel == null) return null; var f = Path.Combine(wurzel, Gemeinsam); if (!File.Exists(f) && !File.Exists(f + ".bak") && !File.Exists(f + ".tag") && Alle().Count < 2) return null;
        var g = new Standdatei(f, nurLesen); if (g.W.Count > 0) return g; foreach (var x in (erster ?? new Standdatei(Path.Combine(wurzel, "stand.txt"), true).W).Where(x => Profile.Gemeinsam(x.Key)).ToList()) { g.W[x.Key] = x.Value; g.Offen = true; } return g; }

    // ---------- Löschen ----------
    // Alles kommt in einem Stück in den Papierkorb und lässt sich dort in einem Stück zurückholen. Der erste liegt verstreut, er wird vorher zu einem Ordner wie die anderen.
    // Die Reihenfolge ist so, dass ein Abbruch an jeder Stelle nur etwas übrig lässt, aber nie etwas verliert. true: weg
    public bool Loesche(Spielstand s, Action<string> korb) {
        if (wurzel == null || Alle().Count < 2) return false; try { var o = s.Erster ? Einsammeln(s) : s.Ordner; korb(o); return !Directory.Exists(o); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
    string Einsammeln(Spielstand s) {
        string k; var o = NeuerOrdner(out k); var alt = Path.Combine(wurzel, "stand.txt"); var um = new List<string>(); try { Directory.CreateDirectory(o); foreach (var x in teile) if (File.Exists(alt + x)) { var y = x; Ablage.Versuche(() => File.Copy(alt + y, Path.Combine(o, "stand.txt" + y), true)); }
            Beschrifte(new Spielstand { Kennung = k, Ordner = o, Programm = o, Name = s.Name != "" ? s.Name : Spr.F("Spielstand {0}", s.Nummer), Farbe = s.Farbe, Hut = s.Hut }); // ab hier ist er ein vollständiger zweiter Eintrag, der alte darf weg
            foreach (var n in Eigenes) if (Directory.Exists(Path.Combine(programm, n))) { Umziehen(Path.Combine(programm, n), Path.Combine(o, n)); um.Add(n); } }
        catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; foreach (var n in um) Umziehen(Path.Combine(o, n), Path.Combine(programm, n)); if (Directory.Exists(o)) Directory.Delete(o, true); throw; } // ein Ordner klemmt: alles zurück, übrig ist dann nur die Abschrift
        foreach (var x in teile) { var f = alt + x; Ablage.Versuche(() => File.Delete(f)); } foreach (var x in fassungen) { var f = Path.Combine(wurzel, Zettel) + x; Ablage.Versuche(() => File.Delete(f)); } return o; }
    // Programm und Daten können auf verschiedenen Laufwerken liegen, dann wird erst alles kopiert und danach gelöscht
    static void Umziehen(string von, string nach) {
        if (string.Equals(Path.GetPathRoot(Path.GetFullPath(von)), Path.GetPathRoot(Path.GetFullPath(nach)), StringComparison.OrdinalIgnoreCase)) { Ablage.Versuche(() => Directory.Move(von, nach)); return; }
        try { Kopiere(von, nach); } catch (Exception) { try { Directory.Delete(nach, true); } catch (IOException) { } throw; } try { Directory.Delete(von, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } } // die Abschrift ist vollständig, ein Rest am alten Ort stört nicht
    public static void Kopiere(string von, string nach) { Directory.CreateDirectory(nach); foreach (var f in Directory.GetFiles(von)) File.Copy(f, Path.Combine(nach, Path.GetFileName(f)), true); foreach (var d in Directory.GetDirectories(von)) Kopiere(d, Path.Combine(nach, Path.GetFileName(d))); }

    // ---------- Papierkorb ----------
    // Anders als der Aufruf aus VisualBasic fragt Windows hier nach, falls es keinen Papierkorb gibt oder der Ordner nicht hineinpasst. Endgültig gelöscht wird nie still
#if NETZ
    public static void Papierkorb(string ordner) { Klavier.Papierkorb.Ordner(ordner); }
#else
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Auftrag { public IntPtr fenster; public uint was; public string von, nach; public ushort wie; [MarshalAs(UnmanagedType.Bool)] public bool abgebrochen; public IntPtr namen; public string titel; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref Auftrag a);
    public static void Papierkorb(string ordner) { var a = new Auftrag { was = 3, von = Path.GetFullPath(ordner) + "\0", wie = 0x40 | 0x10 | 0x4 | 0x200 | 0x4000 }; if (SHFileOperation(ref a) != 0 || a.abgebrochen) throw new IOException(); }
#endif
}

static class Profile {
    static Profilordner ort; public static Profilordner Ort { get { return ort ?? (ort = Program.Test ? new Profilordner(null, null) : new Profilordner(Path.GetDirectoryName(Erststart.Stand), Path.GetDirectoryName(Erststart.Eigen("stand.txt")))); } set { ort = value; jetzt = null; } }
    // Steht fest, sobald das erste Mal danach gefragt wird, und ändert sich bis zum Ende des Programms nicht mehr: So kann nie der eine in die Dateien des anderen schreiben
    const string Umgebung = "KLAVIER_PROFIL"; static Spielstand jetzt; public static Spielstand Jetzt { get { return jetzt ?? (jetzt = Ort.Aktiv(Program.Test ? null : Environment.GetEnvironmentVariable(Umgebung))); } }
    public static bool Mehrere { get { return Ort.Alle().Count > 1; } }
    // Beim Start wird nur gefragt, wenn es etwas zu wählen gibt, und nicht gleich nach einem Wechsel noch einmal
    public static bool Fragen { get { return string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Umgebung)) && Mehrere; } }
    public static void Waehle(Spielstand s) { jetzt = s; try { Ort.Merke(s); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static void Neu() { jetzt = Ort.Alle().FirstOrDefault(x => x.Kennung == Jetzt.Kennung) ?? jetzt; } // nach dem Umbenennen
    public static string Eigen(string name) { return Jetzt.Erster ? Erststart.Eigen(name) : Jetzt.Eigen(name); }

    static readonly string[] gemeinsam = { "suche:aus", "gesucht", "grafik", "grafiktag", "spartitel" }; const string geraet = "geraet:";
    public static bool Gemeinsam(string k) { return k.StartsWith(geraet, StringComparison.Ordinal) || k.StartsWith(Spielzeit.Grenzen, StringComparison.Ordinal) || Array.IndexOf(gemeinsam, k) >= 0; }

    // Gewechselt wird durch einen Neustart. Erst wenn das alte Fenster zu und alles gesichert ist, wird der Zeiger umgestellt. Stürzt es davor ab, ist einfach noch der alte dran
    public static Spielstand Ziel;
    public static ProcessStartInfo Nochmal(string datei) { if (Ziel != null) Waehle(Ziel); var p = new ProcessStartInfo(datei) { UseShellExecute = false, WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory }; p.EnvironmentVariables[Umgebung] = Profilordner.Zeichen(Jetzt); return p; }
}
}
