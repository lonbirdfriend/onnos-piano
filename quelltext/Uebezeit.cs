// Wie lange wirklich gespielt wurde, und was sich daraus und aus dem übrigen Spielstand für Eltern ablesen lässt.
// Gemessen wird sparsam: je Tag eine Zahl „zeit:2026-12-24“ in Sekunden. Kein Verlauf, keine Uhrzeiten, keine einzelnen Töne
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Klavier {
static class Uebezeit {
    public const double Pause = 20; const int Haeppchen = 15; // Längere Pausen zählen nicht. Aufgeschrieben wird in Häppchen, sonst schriebe jeder Ton auf die Platte
    static double letzter = -999, offen; static DateTime tag;
    public static string Schluessel(DateTime d) { return "zeit:" + d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    // Bei jedem gespielten Ton, außer in der Spielekiste
    public static void Ton(double jetzt, DateTime heute) {
        if (heute.Date != tag) { Ablegen(); tag = heute.Date; } double da = jetzt - letzter; letzter = jetzt; if (da <= 0 || da > Pause) return; offen += da; if (offen >= Haeppchen) Ablegen(); }
    public static void Ablegen() { int n = (int)offen; if (n < 1) return; offen -= n; Stand.Setze(Schluessel(tag), Stand.Hole(Schluessel(tag)) + n); }
    public static void Vergiss() { letzter = -999; offen = 0; }
}

// Nur Gemessenes. w ist der Inhalt eines Spielstands, auch eines, der gerade nicht offen ist
class Ueberblick {
    public class LiedStand { public string Datei; public int Sterne, Prozent, Zuletzt; public bool ImTakt; }
    public const int Tage = 14; public readonly DateTime[] Tag = new DateTime[Tage]; public readonly int[] Sekunden = new int[Tage]; public readonly bool[] Geuebt = new bool[Tage]; // vom ältesten bis heute
    public Serie Serie; public HashSet<string> Lektionen; public List<LiedStand> Lieder;
    // Geübt, aber noch ohne Zeit: Solche Tage stammen aus der Zeit vor der Messung
    public bool OhneZeit(int i) { return Geuebt[i] && Sekunden[i] == 0; }
    public static int Minuten(int sekunden) { return sekunden <= 0 ? 0 : Math.Max(1, (int)Math.Round(sekunden / 60.0)); }

    public Ueberblick(IEnumerable<KeyValuePair<string, int>> stand, DateTime heute) {
        var w = stand.ToList(); var d = new Dictionary<string, int>(); foreach (var x in w) d[x.Key] = x.Value; Func<string, int> hole = k => { int v; return d.TryGetValue(k, out v) ? v : 0; };
        for (int i = 0; i < Tage; i++) { var t = Tag[i] = heute.Date.AddDays(i - Tage + 1); Sekunden[i] = hole(Uebezeit.Schluessel(t)); Geuebt[i] = hole("tag:" + t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) > 0; }
        Serie = Serie.Rechne(Serie.Aus(w), heute); Lektionen = new HashSet<string>(w.Where(x => x.Value > 0 && x.Key.StartsWith("lektion:")).Select(x => x.Key.Substring(8)));
        var l = new Dictionary<string, LiedStand>(); Func<string, LiedStand> lied = n => { LiedStand s; if (!l.TryGetValue(n, out s)) l[n] = s = new LiedStand { Datei = n, Zuletzt = hole("zuletzt:" + n) }; return s; };
        foreach (var x in w) if (x.Value > 0 && x.Key.StartsWith("song:")) lied(x.Key.Substring(5)).Sterne = x.Value;
        // best:mitspielen:r:Lied.mid, bei alten Einträgen fehlt die Hand. Mitspielen zählt vor Üben, denn nur dort geht es auch um den Takt
        foreach (var takt in new[] { true, false }) foreach (var x in w) { var vor = takt ? "best:mitspielen:" : "best:ueben:"; if (x.Value <= 0 || !x.Key.StartsWith(vor)) continue; var n = x.Key.Substring(vor.Length); if (n.Length > 1 && n[1] == ':') n = n.Substring(2); var s = lied(n); if (s.Prozent > 0 && s.ImTakt != takt) continue; s.ImTakt = takt; s.Prozent = Math.Max(s.Prozent, x.Value); }
        Lieder = l.Values.Where(x => System.IO.Path.GetExtension(x.Datei) != "") /* Tonleitern haben Bestwerte, aber keine Datei: Sie sind keine Lieder */.OrderByDescending(x => x.Zuletzt).ThenByDescending(x => x.Sterne).ThenBy(x => x.Datei, StringComparer.Ordinal).ToList(); }
}
}
