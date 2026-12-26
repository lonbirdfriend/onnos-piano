// Englische Namen, Farben, Sätze und gemalte Aufschriften für alles aus daten/kram, daten/weg, zimmer.txt und regung.txt. Sie liegen in daten/en/namen/kram.txt.
// Je Zeile, mit Tabulator getrennt: Kennung, Name, Farben (Rot=Red|Blau=Blue), sagt, ruf. Was leer ist, bleibt, wie es ist.
// Das letzte Feld ist der Ruf aus regung.txt oder die gemalten Texte (Zeilen t) in der Reihenfolge der Datei, getrennt durch „ ¦ “.
// Kennungen, Farbnummern und Spielstand ändern sich dadurch nie, es sind nur andere Aufschriften.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
static class Namen {
    static readonly Dictionary<string, string[]> alle = Lies();
    static Dictionary<string, string[]> Lies() { var a = new Dictionary<string, string[]>(); const string f = "daten/en/namen/kram.txt"; try { if (Spr.En && File.Exists(f)) foreach (var z in File.ReadAllLines(f, Encoding.UTF8)) { if (z == "" || z[0] == '#') continue; var t = z.Split('\t').Select(x => x.Trim()).ToArray(); a[t[0]] = t; } } catch (IOException) { } catch (UnauthorizedAccessException) { } return a; }
    static string Feld(string[] t, int i) { return t.Length > i ? t[i] : ""; }
    // Heißt etwas auf Englisch zufällig wie ein deutsches Wort (Wand, Gift), würde die Anzeige es noch einmal übersetzen. Ein unsichtbares Zeichen dahinter verhindert das
    static string Fest(string s) { return Spr.T(Spr.Roh(s)) == s ? s : s + "\u200B"; }
    public static void Gib(Ding d, List<Zug> texte) {
        string[] t; if (!alle.TryGetValue(d.Id, out t)) return; if (Feld(t, 1) != "" && !d.Id.StartsWith("sw-", StringComparison.Ordinal)) d.Name = Fest(t[1]); /* Schwellen: ihr Name zählt Kennungen auf */ if (Feld(t, 3) != "") d.Sagt = Spr.Roh(t[3]);
        var farben = Feld(t, 2).Split('|').Select(x => x.Split('=')).Where(x => x.Length == 2 && x[1].Trim() != "").ToList(); for (int i = 0; i < d.Farben.Count; i++) { var f = farben.FirstOrDefault(x => x[0].Trim() == d.Farben[i]); if (f != null) d.Farben[i] = Fest(f[1].Trim()); } // jede nur einmal: Rosa=Pink|Pink=Hot Pink
        texte = texte.Where(x => (x.Text ?? "").Trim() != "").ToList(); var neu = Feld(t, 4).Split('¦'); if (texte.Count == neu.Length) for (int i = 0; i < neu.Length; i++) { var en = Spr.Roh(neu[i].Trim()); if (en != "" && en != texte[i].Text) texte[i].Text = Fest(en); } } // Unverändertes darf die Wortliste noch übersetzen, zum Beispiel einen Ortsnamen
    public static void Gib(Regung r) { string[] t; if (r.Ruf != null && alle.TryGetValue(r.Id, out t) && Feld(t, 4) != "") r.Ruf = Spr.Roh(t[4]); }
}
}
