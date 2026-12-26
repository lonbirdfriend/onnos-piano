// Wie lange am Tag die Spielekiste auf ist. Eltern stellen es unter „Für Erwachsene“ je Spielstand ein: ohne Grenze, 10, 20 oder 30 Minuten oder aus.
// Aus heißt: Die Kiste taucht nirgends auf, nicht im Laden, nicht im Zimmer. Gekauft und gewonnen bleibt alles, es ist nur weggeräumt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
static class Spielzeit {
    public const string Grenzen = "spielzeit:grenze:"; const string tag = "spielzeit:tag", sek = "spielzeit:sek", wand = "spielzeit:wand", lauf = "spielzeit:lauf"; public const int Vorher = 120; // so viele Sekunden vor Schluss sagt das Programm Bescheid
    // Die Grenzen liegen bei den gemeinsamen Einstellungen (Profile.Gemeinsam), damit Eltern sie auch für einen Spielstand setzen können, der gerade nicht offen ist
    public static int Fuer(string kennung) { return Stand.Hole(Grenzen + kennung); } public static void Stelle(string kennung, int minuten) { Stand.Setze(Grenzen + kennung, minuten); }
    public static int Grenze { get { return Fuer(Profile.Jetzt.Kennung); } }
    public static bool Aus { get { return Grenze < 0; } }

#if NETZ
    static ulong GetTickCount64() { return (ulong)System.Environment.TickCount64; }
#else
    [DllImport("kernel32")] static extern ulong GetTickCount64();
#endif
    static Func<DateTime> uhr = () => DateTime.Now; static Func<long> laeuft = () => (long)(GetTickCount64() / 60000); static double offen;
    public static void Probe(Func<DateTime> u, Func<long> l) { uhr = u ?? (() => DateTime.Now); laeuft = l ?? (() => (long)(GetTickCount64() / 60000)); offen = 0; } // nur für den Selbsttest
    static int Heute { get { return Laden.TagNr(uhr()) + 1; } } static int Wand { get { return (int)(uhr().ToUniversalTime() - new DateTime(2020, 1, 1)).TotalMinutes; } }
    // Ein neuer Tag zählt nur, wenn er vergangen ist: Die Uhr des Rechners seit dem Einschalten lässt sich nicht stellen. Ist die Wanduhr ihr davongelaufen oder rückwärts gegangen, bleibt es bei der Zeit von vorher
    static bool Neuer { get { int alt = Stand.Hole(tag); return alt == 0 || Heute > alt && !(laeuft() >= Stand.Hole(lauf) && Wand - Stand.Hole(wand) > laeuft() - Stand.Hole(lauf) + 90); } }
    public static int Gespielt { get { return (Neuer ? 0 : Stand.Hole(sek)) + (int)offen; } }
    public static int Rest { get { return Grenze <= 0 ? int.MaxValue : Math.Max(0, Grenze * 60 - Gespielt); } } // Sekunden
    public static bool Vorbei { get { return Rest == 0; } }
    // Während einer Runde. Aufgeschrieben wird alle fünf Sekunden, darum hilft auch ein Neustart nicht
    public static void Lauft(double dt) { if (Grenze <= 0) return; offen += dt; if (offen >= 5) Ablegen(); }
    public static void Ablegen() { if (Grenze <= 0) return; int n = (int)offen; offen -= n; int da = Neuer ? 0 : Stand.Hole(sek); Stand.Setze(sek, da + n); Stand.Setze(tag, Heute); Stand.Setze(wand, Wand); Stand.Setze(lauf, (int)laeuft()); }
}

partial class Fenster {
    bool spielzeitGesagt;
    void SpielzeitTakt(double dt) {
        if (automat.Zustand != "spiel") { if (spielzeitGesagt) spielzeitGesagt = false; automat.Schluss = Spielzeit.Vorbei; return; } if (automat.Steht) return; Spielzeit.Lauft(dt);
        if (!spielzeitGesagt && Spielzeit.Rest <= Spielzeit.Vorher) { spielzeitGesagt = true; automat.Ansage = "Gleich ist Feierabend. Diese Runde spielst du noch zu Ende."; automat.AnsageRest = 7; /* oben im Bild, damit nichts vom Spiel verdeckt ist */ } }
    void VomAutomatZuSongs() { DeckeZu(); DeckeZu(); Wechsle("Songs"); }
    static string SpielzeitText() { if (Spielzeit.Grenze <= 0) return null; int m = (Spielzeit.Rest + 59) / 60; return m == 0 ? Spr.T("Morgen ist sie wieder offen.") : Spr.N(m, "Heute noch etwa {0} Minute offen.", "Heute noch etwa {0} Minuten offen."); }
    // Für Eltern, im Überblick des gewählten Spielstands
    IEnumerable<UIElement> EwSpielzeit(Spielstand p) {
        var w = Ui.Wahl(new[] { new[] { "0", "Ohne Grenze" }, new[] { "10", "10 Min." }, new[] { "20", "20 Min." }, new[] { "30", "30 Min." }, new[] { "-1", "Aus" } }, () => Spielzeit.Fuer(p.Kennung).ToString(), x => { Spielzeit.Stelle(p.Kennung, int.Parse(x)); RaumLaden(); }); w.HorizontalAlignment = HorizontalAlignment.Left;
        yield return EwZahl("ph-clock-fill", "Spielekiste, Zeit am Tag", Spr.T("Sechs kleine Spiele in Onnos Teestube. Eine angefangene Runde darf zu Ende gespielt werden. Bei „Aus“ ist die Spielekiste im ganzen Programm nicht zu sehen.")); yield return Ui.Rand(w, 34, 8, 0, 0); }

    // Steht in der Teestube und unter dem Fragezeichen, gespeichert wird derselbe Wert
    Border OnnoWahl() { var art = Ui.Wahl(new[] { new[] { "0", "Quasselstrippe" }, new[] { "1", "Nur Hallo" }, new[] { "2", "Urlaub" } }, () => OnnoArt.ToString(), x => { Stand.Setze("onno", int.Parse(x)); if (x == "2" && stube != null) OnnoSpruch("urlaub"); }); art.Background = F.Hoch; art.HorizontalAlignment = HorizontalAlignment.Left; return art; }
}
}
