#if !NETZ
// Ein Spielstand auf diesem Rechner als Paket fürs Konto (Standpaket in Konto.cs) und wieder zurück: stand.txt, Name und Bild, „Eigene Studio-Songs/*.song“ „Eigene Loops/*.loop“ und „Eigene Sets/*.set“.
// Aufnahmen und eigene Klänge bleiben hier. Einstellungen des Geräts (Zusammen.NurGeraet) gehen nie mit und werden nie überschrieben.
// Im Spielstand selbst stehen dazu drei Einträge: geraet:epoche (wie oft von vorn angefangen wurde), geraet:cloud (setzt Cloudstand) und geraet:abgleich (Minuten seit 2020, wann es zuletzt geklappt hat)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Klavier {
class Standort {
    const string Songs = "Eigene Studio-Songs/", Loops = "Eigene Loops/", Sets = "Eigene Sets/", Offen = Songs + "Zuletzt.song", OffenesSet = Sets + "Zuletzt.set", Epoche = "geraet:epoche", Marke = "geraet:cloud", Wann = "geraet:abgleich"; static readonly DateTime null_ = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public readonly Spielstand S; readonly Dictionary<string, int> w; readonly Standdatei datei; readonly string songs, loops, sets; public Action<string> Korb = Papierkorb.Weg;
    Standort(Spielstand s, Dictionary<string, int> w, Standdatei d, string songs, string loops, string sets) { S = s; this.w = w; datei = d; this.songs = songs; this.loops = loops; this.sets = sets; }
    // Der offene Spielstand wird immer über Stand angefasst, jeder andere über seine Datei
    public static Standort Jetzt(Spielstand s, string songs, string loops, string sets) { return new Standort(s, Stand.Eigenes, Stand.Datei, songs, loops, sets); }
    public static Standort Zu(Spielstand s) { var d = new Standdatei(s.Datei, false); return new Standort(s, d.W, d, s.Eigen("Eigene Studio-Songs"), s.Eigen("Eigene Loops"), s.Eigen("Eigene Sets")); }

    // ---------- Fächer ----------
    // Dieselbe Regel wie in netz/spielen/abgleich.js
    public static string Fach(string kennung) { return kennung == "" ? "haupt" : "s-" + Regex.Replace(kennung.ToLowerInvariant(), "[^a-z0-9]", "-"); }
    // null: Den Ordnernamen dazu kann niemand erraten, das Fach bleibt in der Cloud
    public static string Kennung(string fach) { if (fach == "haupt") return ""; var m = Regex.Match(fach, "^s-([0-9]{4}-[0-9]{2}-[0-9]{2})-([0-9]{2})-([0-9]{2})-([0-9]{2})(?:-([0-9]+))?\\z"); return !m.Success ? null : m.Groups[1].Value + " " + m.Groups[2].Value + "." + m.Groups[3].Value + "." + m.Groups[4].Value + (m.Groups[5].Success ? " " + m.Groups[5].Value : ""); }

    // ---------- Merker ----------
    int W(string k) { int v; return w.TryGetValue(k, out v) ? v : 0; } void Setze(string k, int v) { int alt; if (w.TryGetValue(k, out alt) && alt == v) return; w[k] = v; if (datei != null) datei.Offen = true; }
    public bool Gesperrt { get { return datei != null && datei.Gesperrt; } } public int Gemerkt { get { return W(Marke); } } public bool Frisch { get { return !w.ContainsKey(Wann); } }
    public DateTime? Zuletzt { get { int n = W(Wann); return n > 0 ? null_.AddMinutes(n).ToLocalTime() : (DateTime?)null; } }
    public void Geklappt() { Setze(Wann, (int)(DateTime.UtcNow - null_).TotalMinutes); if (datei != null && datei != Stand.Datei) datei.Sichern(); }

    // ---------- Hinein ----------
    // Dateien ändern sich selten, gelesen wird darum nur, was neu ist
    class Gelesen { public DateTime Zeit; public long Lang; public string Text; } static readonly Dictionary<string, Gelesen> gelesen = new Dictionary<string, Gelesen>(StringComparer.OrdinalIgnoreCase);
    static string Lies(FileInfo f) { Gelesen g; lock (gelesen) if (gelesen.TryGetValue(f.FullName, out g) && g.Zeit == f.LastWriteTimeUtc && g.Lang == f.Length) return g.Text; string t = null; Ablage.Versuche(() => t = File.ReadAllText(f.FullName, Encoding.UTF8)); lock (gelesen) gelesen[f.FullName] = new Gelesen { Zeit = f.LastWriteTimeUtc, Lang = f.Length, Text = t }; return t; }
    static long Zeit(DateTime utc) { return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }
    // Klemmt eine Datei, bricht das hier ab. Weglassen dürfte man sie nicht, das hieße „gelöscht“
    public Standpaket Paket() {
        var p = new Standpaket { Epoche = Math.Max(0, W(Epoche)), Stand = new Dictionary<string, int>(w) }; if (datei != null && S.Ordner != null && File.Exists(S.Datei)) p.Geaendert = Zeit(File.GetLastWriteTimeUtc(S.Datei));
        if (Profilordner.Beschriftet(S)) { p.Name = S.Name; p.Farbe = S.Farbe; p.Hut = S.Hut; }
        foreach (var o in new[] { new[] { songs, Songs, ".song" }, new[] { loops, Loops, ".loop" }, new[] { sets, Sets, ".set" } }) { if (string.IsNullOrEmpty(o[0])) continue; var d = new DirectoryInfo(o[0]); if (!d.Exists) continue; foreach (var f in d.GetFiles("*" + o[2])) { var n = o[1] + f.Name; if (!Standpaket.GuterPfad(n)) continue; p.Dateien[n] = Lies(f); p.Geaendert = Math.Max(p.Geaendert, Zeit(f.LastWriteTimeUtc)); } }
        return p; }
    static Dictionary<string, int> OhneGeraet(Standpaket p) { return p.Stand.Where(x => !Zusammen.NurGeraet(x.Key)).ToDictionary(x => x.Key, x => x.Value); }
    // Nur das, was wirklich mitgeht. Zwei gleiche Abdrücke: Es gibt nichts zu tun
    public static string Abdruck(Standpaket p) { var r = p.Kopie(); r.Stand = OhneGeraet(p); r.Geaendert = 0; r.Kette.Clear(); r.Ausgelassen.Clear(); return r.Text(); }
    public static bool Anders(Standpaket a, Standpaket b) { var x = a.Kopie(); var y = b.Kopie(); x.Stand = OhneGeraet(a); y.Stand = OhneGeraet(b); x.Ausgelassen.Clear(); y.Ausgelassen.Clear(); return !Standpaket.Gleich(x, y); }

    // ---------- Und zurück ----------
    string Pfad(string n) { return n.StartsWith(Songs, StringComparison.Ordinal) ? Path.Combine(songs, n.Substring(Songs.Length)) : n.StartsWith(Sets, StringComparison.Ordinal) ? Path.Combine(sets, n.Substring(Sets.Length)) : Path.Combine(loops, n.Substring(Loops.Length)); }
    // Erst die Dateien, ganz zuletzt stand.txt mit der Marke darin: Bricht es vorher ab, fängt der nächste Abgleich einfach noch einmal an. zuletzt: was dieser Rechner und das Konto davor gemeinsam hatten
    public void Nimm(Standpaket neu, Standpaket alt, Func<string, string> zuletzt) {
        if (neu.Epoche != alt.Epoche && S.Ordner != null && File.Exists(S.Datei)) File.Copy(S.Datei, S.Datei + ".vorher", true); // jemand hat woanders von vorn angefangen. Der alte Stand bleibt hier liegen
        foreach (var k in alt.Dateien.Keys.Where(k => !neu.Dateien.ContainsKey(k) && !neu.Ausgelassen.Contains(k)).ToList()) { var f = Pfad(k); if (File.Exists(f)) Korb(f); }
        var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (var x in neu.Dateien) {
            string vor; bool gab = alt.Dateien.TryGetValue(x.Key, out vor); if (!Standpaket.GuterPfad(x.Key)) continue; var f = Pfad(x.Key); if (!da.Add(f)) { f = Ablage.Frei(Path.GetDirectoryName(f), Path.GetFileNameWithoutExtension(f), Path.GetExtension(f)); da.Add(f); } /* „a.song“ und „A.song“ sind für Windows dieselbe Datei */ else if (gab && vor == x.Value) continue;
            if ((x.Key == Offen || x.Key == OffenesSet) && gab && vor != zuletzt(x.Key)) Rette(vor, x.Key == OffenesSet); Directory.CreateDirectory(Path.GetDirectoryName(f)); Ablage.Schreib(f, x.Value); }
        foreach (var k in w.Keys.Where(k => !neu.Stand.ContainsKey(k)).ToList()) { w.Remove(k); if (datei != null) datei.Offen = true; } foreach (var x in neu.Stand) Setze(x.Key, x.Value); if (neu.Epoche != W(Epoche)) Setze(Epoche, neu.Epoche);
        if (datei != null) { datei.Sichern(); if (datei.Offen) throw new IOException(); }
        if (S.Ordner != null && (neu.Name != null && !Standpaket.GleichesProfil(neu, alt) || !S.Erster && !Profilordner.Beschriftet(S))) { S.Name = Profilordner.Sauber(neu.Name); S.Hut = ProfilBild.Huete.Contains(neu.Hut) ? neu.Hut : "Mütze"; S.Farbe = neu.Farbe >= 0 && neu.Farbe < ProfilBild.Farben.Length ? neu.Farbe : 0; Profile.Ort.Beschrifte(S); } }
    // Der Song (oder das Set), der hier zuletzt offen war, wird durch einen anderen ersetzt. Hat er keinen eigenen Namen, bekommt er jetzt einen, sonst wäre er weg
    void Rette(string t, bool set) {
        var wo = set ? sets : songs;
        int i = t.LastIndexOf("\ndatei|", StringComparison.Ordinal); var von = i < 0 ? "" : t.Substring(i + 7).Trim(); if (i >= 0) t = t.Substring(0, i + 1); if (von == "*" || !t.Contains("\nblock|")) return;
        if (von != "" && von.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) { var f = Path.Combine(wo, von); if (File.Exists(f) && File.ReadAllText(f, Encoding.UTF8) == t) return; }
        var kopf = t.Split('\n')[0].Split('|'); var n = EigeneKlaenge.Sauber(kopf.Length > 3 ? kopf[3] : ""); if (n.Length > 40) n = n.Substring(0, 40).Trim(); if (n == "") n = Spr.T(set ? "Mein Set" : "Mein Song"); Ablage.Schreib(Ablage.Frei(wo, n + ", " + Spr.T("von diesem Rechner"), set ? ".set" : ".song"), t); }
}
}
#endif
