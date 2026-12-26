// Seite „Für Erwachsene“, Abschnitt „Über das Programm“: Fassung, Anleitung, Lizenzbedingungen, Datenschutz, Sicherheit und fremde Bestandteile.
// Die Texte liegen als Paare in lizenzen (Bedingungen.txt und Terms.txt …). packen.ps1 hat Name und Adressen aus daten/kauf.txt schon eingesetzt,
// nur im Entwicklungsbau stehen noch Platzhalter darin.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
static class Rechtstext {
    // Kennung, Titel auf dem Knopf, deutsche und englische Datei
    public static readonly string[][] Alle = { new[] { "Lizenzbedingungen", "Bedingungen.txt", "Terms.txt" }, new[] { "Datenschutz im Einzelnen", "Datenschutz.txt", "Privacy.txt" }, new[] { "Sicherheit", "Sicherheit.txt", "Security.txt" }, new[] { "Fremde Bestandteile", "Fremdteile.txt", "Third-Party.txt" } };
    public static string Anleitung { get { return Path.GetFullPath(Spr.En ? "README.txt" : "LIESMICH.txt"); } }
    public static string Datei(string[] t) { return Path.Combine("lizenzen", t[Spr.En ? 2 : 1]); }
    // Dieselben Regeln wie in packen.ps1: {name} wird ersetzt, {nur suche} … {ende} gilt nur in diesem Fall
    public static string Fuelle(string t) {
        if (t.IndexOf('{') < 0) return t; var gilt = new HashSet<string> { Aktuell.Sucht ? "suche" : "ohnesuche", Fest.Store ? "store" : "direkt" };
        t = Regex.Replace(t, "(?ms)^\\{nur (\\w+)\\}\\r?\\n(.*?)^\\{ende\\}\\r?\\n?", m => gilt.Contains(m.Groups[1].Value) ? m.Groups[2].Value : ""); t = Regex.Replace(t, "(\\r?\\n){3,}", "\r\n\r\n");
        return Regex.Replace(t, "\\{(\\w+)\\}", m => m.Groups[1].Value == "fassung" ? Aktuell.Fassung : Kaufinfo.Hole(m.Groups[1].Value) != "" ? Kaufinfo.Hole(m.Groups[1].Value) : "[" + m.Groups[1].Value + (Spr.En ? " to follow]" : " folgt]")); }
    public static string Lies(string[] t) { try { return Fuelle(File.ReadAllText(Datei(t), Encoding.UTF8)); } catch (IOException) { return ""; } catch (UnauthorizedAccessException) { return ""; } }
}
partial class Fenster {
    UIElement EwUeber() {
#if NETZ
        if (Online.App) return EwTeil("Über das Programm", EwText(Spr.F("{0}, Fassung {1}", Spr.T(Person.Programm), Aktuell.Fassung)), EwText("Das Programm, seine Zeichnungen und viele Texte sind mit Hilfe von KI entstanden. Was hineinkommt und was nicht, hat ein Mensch entschieden."), EwKnoepfe(Ui.Knopf("Datenschutz und Kontakt", () => Online.Rechtliches()), Ui.Knopf("Fremde Bestandteile", () => EwLies(Rechtstext.Alle[3]))));
#endif
        var projekt = Kaufinfo.Projekt; var da = Rechtstext.Alle.Where(t => File.Exists(Rechtstext.Datei(t))).Select(t => Ui.Knopf(t[0], () => EwLies(t))).ToList(); if (File.Exists(Rechtstext.Anleitung)) da.Insert(0, Ui.Knopf("ph-question-bold", "Anleitung öffnen", () => EwOeffne(Rechtstext.Anleitung))); if (Directory.Exists("lizenzen")) da.Add(Ui.Knopf("ph-folder-open-bold", "Lizenzen öffnen", () => EwOeffne(Path.GetFullPath("lizenzen"))));
        if (projekt != "") da.Add(Ui.Knopf("Quelltext ansehen", () => EwOeffne(projekt)));
        return EwTeil("Über das Programm", EwText(Spr.F("{0}, Fassung {1}", Spr.T(Person.Programm), Aktuell.Fassung)), EwText("Das Programm, seine Zeichnungen und viele Texte sind mit Hilfe von KI entstanden. Was hineinkommt und was nicht, hat ein Mensch entschieden."), da.Count == 0 ? null : EwKnoepfe(da.ToArray())); }
    // Ein Text aus dem Ordner lizenzen. Ein Absatz beginnt mit seiner Überschrift, einzelne Zeilen sind gewöhnlicher Text
    void EwLies(string[] t) {
        var zurueck = Ui.Knopf("ph-arrow-left-bold", "Zurück", EwSeite); zurueck.HorizontalAlignment = HorizontalAlignment.Left; zurueck.Margin = new Thickness(0, 0, 0, 14); var s = Ui.Spalte(zurueck); s.Margin = new Thickness(0, 0, 28, 0); /* Platz für das Kreuz */ var roh = Rechtstext.Lies(t).Replace("\r", "").Trim(); bool titel = true;
        foreach (var absatz in Regex.Split(roh, "\\n{2,}")) { var z = absatz.Split('\n').ToList(); if (titel || z.Count > 1 && z[0].Length < 60 && !z[0].StartsWith("-") && !".:,".Contains(z[0].Substring(z[0].Length - 1))) { var kopf = Ui.Fett("", titel ? 24 : 17); kopf.Text = Spr.Roh(z[0]); /* erst hier, sonst übersetzt Ui.Text Überschriften wie „Links“ */ s.Children.Add(Ui.Rand(kopf, 0, titel ? 0 : 10, 0, 4)); z.RemoveAt(0); } titel = false; if (z.Count > 0) s.Children.Add(EwText(Spr.Roh(string.Join("\n", z.Select(x => Regex.Replace(x.Trim(), " {2,}", ": ")).ToArray())))); }
        Decke(s, 760); }
}
}
