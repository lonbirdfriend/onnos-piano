// Selbsttest, Gruppe „texte“: Quellen und Lizenzen passen zu dem, was wirklich mitgeliefert wird
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Klavier {
partial class Fenster {
    void ProbeTexte(Action<string, bool> ok, Action<string> foto) {
        Func<string, string[]> zeilen = f => File.ReadAllLines(Path.Combine("lizenzen", f), Encoding.UTF8).Select(x => x.TrimStart('\uFEFF')).ToArray(); Func<List<string>, string> zeig = l => l.Count == 0 ? "" : ": " + string.Join(", ", l.Take(6).ToArray());
        // Jedes mitgelieferte Lied steht in einer der beiden Quellenlisten.
        var quellen = zeilen("Lieder-Quellen.txt").Concat(zeilen("Mutopia-Quellen.txt")).Concat(File.Exists("lizenzen/Eigene-Quellen.txt") ? zeilen("Eigene-Quellen.txt") : new string[0]).ToArray(); var lieder = Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories).Where(f => !f.Contains("Eigene Songs")).ToList();
        var ohne = lieder.Select(f => Aktuell.Allgemein(Path.GetFileNameWithoutExtension(f))).Where(n => !quellen.Any(z => z.StartsWith(n + ":") || z.StartsWith(n + " –"))).ToList(); ok(lieder.Count + " Lieder, jedes mit Quelle" + zeig(ohne), lieder.Count > 300 && ohne.Count == 0);
        ok("Keine Noten unter einer Lizenz mit Weitergabepflicht", !zeilen("Mutopia-Quellen.txt").Any(z => z.Contains("BY-SA") || z.Contains("GPL")));
        // Zu jedem mitgelieferten Liedtext gibt es eine Herkunft
        var texte = zeilen("Liedtexte.txt"); ohne = Directory.GetFiles(Path.Combine("daten", "texte"), "*.txt").Select(Path.GetFileNameWithoutExtension).Where(n => !texte.Any(z => z.StartsWith(n + ":"))).ToList(); ok("Jeder Liedtext mit Herkunft" + zeig(ohne), ohne.Count == 0);
        // Jede Datei, auf die eine Liste verweist, liegt da, und zu jeder Bibliothek stehen Fassung und Lizenz
        var programme = string.Join("\n", zeilen("Fremdteile.txt")); var eigene = new[] { "Fremdteile", "Third-Party", "Bedingungen", "Terms", "Datenschutz", "Privacy", "Sicherheit", "Security" }; ohne = Regex.Matches(programme, "[\\w./-]+\\.txt").Cast<Match>().Select(m => m.Value).Distinct().Where(f => !File.Exists(Path.Combine("lizenzen", f))).ToList(); ok("Genannte Lizenzdateien liegen bei" + zeig(ohne), ohne.Count == 0);
        ohne = Directory.GetFiles("lizenzen", "*.txt").Select(Path.GetFileName).Where(f => !eigene.Contains(Path.GetFileNameWithoutExtension(f)) && f != "Eigene-Quellen.txt" && !programme.Contains(f)).ToList(); ok("Keine Lizenzdatei ohne Zuordnung" + zeig(ohne), ohne.Count == 0);
        ok("Bedingungen für FLAC, Ogg, Vorbis und Opus liegen bei", Regex.Matches(File.ReadAllText(Path.Combine("lizenzen", "Xiph.txt")), "Redistributions in binary form").Count == 4);
    }
}
}
