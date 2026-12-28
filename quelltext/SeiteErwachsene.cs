// Die Seite „Für Erwachsene“, hinter einer kleinen Rechenaufgabe: Überblick, Kaffee, Sprache, Datenschutz, Kontakt und Lizenzen.
// Alle Angaben kommen aus daten/kauf.txt, was dort leer ist, wird nicht gezeigt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Angaben zum Anbieter und der freiwillige Kaffee. Verkauft wird nichts
static class Kaufinfo {
    public static string Datei = "daten/kauf.txt";
    static IEnumerable<string> Zeilen() { try { return File.Exists(Datei) ? File.ReadAllLines(Datei, Encoding.UTF8).Select(x => x.Trim()).Where(x => x != "" && x[0] != '#').ToList() : new List<string>(); } catch (IOException) { return new List<string>(); } catch (UnauthorizedAccessException) { return new List<string>(); } }
    static string Zeile(string k) { return Zeilen().Where(z => z.StartsWith(k + "=")).Select(z => z.Substring(k.Length + 1).Trim()).FirstOrDefault() ?? ""; }
    public static string Hole(string k) {
#if NETZ
        if (Online.App && (k == "kaffee" || k == "projekt")) return ""; // Die Läden mögen keine anderen Bezahlwege, und beim Quelltext liegen Fassungen für andere Geräte
#endif
        var en = Spr.En ? Zeile(k + "_en") : ""; return en != "" ? en : Zeile(k); }
    public static string Kaffee { get { var a = Hole("kaffee"); return Sicher(a) ? a : ""; } } public static string Projekt { get { var a = Hole("projekt"); return Sicher(a) ? a : ""; } }
    // Die Seite „Was Onno kostet“ mit der Teekasse, ohne eigene Webseite gleich der Kaffee
    public static string Kasse { get { var w = Zeile("webseite").TrimEnd('/'); return Kaffee == "" || !Sicher(w) ? Kaffee : w + (Spr.En ? "/en/costs.html" : "/kosten.html"); } }
    // Nur https. Alles andere öffnet das Programm nicht
    static bool Sicher(string a) { Uri u; return Uri.TryCreate(a, UriKind.Absolute, out u) && u.Scheme == "https"; }
    public static string Kontakt { get { var a = Hole("kontakt"); return Sicher(a) || Regex.IsMatch(a, "^[\\w.+-]+@[\\w-]+(\\.[\\w-]+)+$") ? a : ""; } }
}
partial class Fenster {
    // ---------- Zugang ----------
    FrameworkElement ErwachsenKnopf() { var b = Ui.Knopf("Für Erwachsene", ZeigeErwachsene); b.FontSize = 15; b.Margin = new Thickness(0, 12, 0, 0); return Links(b); }
    static int ewFehler; static DateTime ewBis; int ewA, ewB; TextBlock ewMeldung; TextBox ewFeld; Button ewWeiter;
    void ZeigeErwachsene() {
        if (stube != null) { stube.Still(); stube = null; } stimmFolge.Clear(); ewFeld = new TextBox { FontSize = 24, MaxLength = 4, Width = 110, Padding = new Thickness(12, 7, 12, 7), Background = Brushes.Transparent, Foreground = F.Text, CaretBrush = F.Text, BorderThickness = new Thickness(0), TextAlignment = TextAlignment.Center }; ewFeld.PreviewTextInput += (s, e) => e.Handled = !e.Text.All(char.IsDigit); ewFeld.KeyDown += (s, e) => { if (e.Key == Key.Enter) { e.Handled = true; EwPruefe(); } };
        var frage = Ui.Fett("", 24); ewWeiter = Ui.Knopf("Weiter", EwPruefe, true); ewWeiter.FontSize = 16; ewMeldung = Ui.Text("", 15, F.Text2); ewMeldung.MinHeight = 22;
        Decke(Ui.Spalte(Ui.Rand(Ui.Fett("Für Erwachsene", 28), 0, 0, 44, 6), Ui.Text("Was geübt wurde, Spielzeit, Spielstände, Sprache und Datenschutz. Davor steht eine kleine Rechenaufgabe.", 16, F.Text2), Ui.Rand(Ui.Reihe(frage, Ui.Rand(new Border { Child = ewFeld, Background = F.Hoch, CornerRadius = new CornerRadius(12) }, 14, 0, 12, 0), ewWeiter), 0, 20, 0, 12), ewMeldung), 620); ewFrage = frage; EwNeu(); if (DateTime.Now < ewBis) EwPause(); else ewFeld.Focus(); }
    TextBlock ewFrage; void EwNeu() { do ewA = zufall.Next(12, 40); while (ewA % 10 < 2); ewB = zufall.Next(3, 10); ewFrage.Text = Spr.F("{0} mal {1} =", ewA, ewB); ewFeld.Text = ""; }
    void EwPruefe() {
        if (DateTime.Now < ewBis || ewFeld.Text == "") return; int n; if (int.TryParse(ewFeld.Text, out n) && n == ewA * ewB) { ewFehler = 0; EwSeite(); return; }
        if (++ewFehler >= 3) { ewFehler = 0; ewBis = DateTime.Now.AddSeconds(30); EwNeu(); EwPause(); return; } EwNeu(); ewMeldung.Text = Spr.T("Das stimmt nicht. Hier ist eine neue Aufgabe."); ewFeld.Focus(); }
    void EwPause() {
        var feld = ewFeld; var knopf = ewWeiter; var m = ewMeldung; feld.IsEnabled = knopf.IsEnabled = false; Action zeig = () => m.Text = Spr.F("Kurze Pause. In {0} Sekunden geht es weiter.", Math.Max(1, (int)Math.Ceiling((ewBis - DateTime.Now).TotalSeconds))); zeig(); var u = new DispatcherTimer { Interval = TimeSpan.FromSeconds(.5) };
        u.Tick += (s, e) => { if (ewFeld != feld) { u.Stop(); return; } if (DateTime.Now < ewBis) { zeig(); return; } u.Stop(); m.Text = ""; feld.IsEnabled = knopf.IsEnabled = true; if (feld.IsVisible) feld.Focus(); }; u.Start(); }

    // ---------- Seite ----------
    static Border EwTeil(string titel, params UIElement[] was) { var s = Ui.Spalte(Ui.Rand(Ui.Fett(titel, 19), 0, 0, 0, 6)); foreach (var x in was) if (x != null) s.Children.Add(x); return new Border { Child = s, Background = F.Hoch, CornerRadius = new CornerRadius(16), Padding = new Thickness(20, 16, 20, 18), Margin = new Thickness(0, 0, 0, 10) }; }
    static TextBlock EwText(string t) { var x = Ui.Text(t, 15, F.Text2); x.Margin = new Thickness(0, 0, 0, 8); return x; }
    static WrapPanel EwKnoepfe(params Button[] l) { var w = new WrapPanel { Margin = new Thickness(0, 4, 0, -8) }; foreach (var b in l) if (b != null) { b.FontSize = 14.5; b.Margin = new Thickness(0, 0, 8, 8); if (b.Background != F.Akzent) b.Background = F.Flaeche; w.Children.Add(b); } return w; }
    static int SachenZahl { get { return Ding.Alle.Count(x => x.IstKleid || x.IstMoebel || Ding.Raum.Contains(x.Platz)); } }
    void EwSeite() {
        ewFeld = null; var s = Ui.Spalte(Ui.Rand(Ui.Fett("Für Erwachsene", 28), 0, 0, 44, 4), Ui.Rand(Ui.Text("Alles hier ist kostenlos und quelloffen.", 16, F.Text2), 0, 0, 0, 14)); s.Children.Add(EwUeberblick());
        int lieder = Directory.Exists("Lieder") ? Directory.GetDirectories("Lieder").Where(o => Path.GetFileName(o) != "Eigene Songs").Sum(o => Directory.GetFiles(o, "*.mid", SearchOption.AllDirectories).Length) : 0, pakete = Pakete.Count(p => !p.Alt);
        s.Children.Add(EwTeil("Kostenlos zum Lernen", EwText(Spr.F("Hier ist alles kostenlos: {0} Lieder, {1} Lektionen, {2} Instrumente, Mitsingen, der Looper, das Studio mit {3} Paketen und Onno mit {4} Sachen in seinem Laden.", lieder, lektionen.Length, instrumente.Count, pakete, SachenZahl)), EwText("Im Laden kostet alles Kluntjes, und die gibt es nur fürs Üben und Spielen, nie für Geld."), EwText("Keine Werbung, kein Abo, nichts zu kaufen. Das Programm ist mit KI gebaut.")));
        var tasse = Kaufinfo.Kaffee; if (tasse != "") s.Children.Add(EwTeil("Onno einen Tee ausgeben", EwText("Wer mag, kann das Projekt mit einem Tee unterstützen. Das ist freiwillig und ändert im Programm nichts."), EwKnoepfe(Ui.Knopf(Spr.Roh("Buy me a coffee"), () => EwOeffne(tasse)))));
        s.Children.Add(EwSprache()); s.Children.Add(EwDatenschutz()); var kontakt = Kaufinfo.Kontakt; if (kontakt != "") s.Children.Add(EwTeil("Kontakt und Sicherheit", EwText("Fragen, Fehler oder eine Sicherheitslücke gefunden? Schreiben Sie uns:"), Kaufinfo.Hole("anbieter") == "" ? null : EwText(Spr.Roh(string.Join(", ", new[] { Kaufinfo.Hole("anbieter"), Kaufinfo.Hole("anschrift") }.Where(x => x != "").ToArray()))), EwKnoepfe(Ui.Knopf(Spr.Roh(kontakt), () => EwOeffne(kontakt.Contains("://") ? kontakt : "mailto:" + kontakt)))));
        s.Children.Add(EwUeber()); Decke(s, 760); }
    void EwOeffne(string was) { if (Program.Test) return; try { Zeiger.Start(was, null); } catch (Exception) { Hinweis("ph-x-bold", "Windows macht das gerade nicht auf.", cRot); } }

    // ---------- Sprache ----------
    // Der Hinweis steht in der Sprache, die gerade gewählt wurde. Sie gilt erst nach dem Neustart, denn vieles ist schon gezeichnet
    static string ewSprache; static bool neuStart;
    UIElement EwSprache() {
        var satz = Ui.Text("", 15, F.Text2); satz.Margin = new Thickness(0, 10, 0, 6); var los = Ui.Knopf("", () => { Stand.Sichern(); neuStart = true; Netz_.Neustart(this); if (IsVisible) neuStart = false; }, true); var dazu = Ui.Spalte(satz, EwKnoepfe(los)); Action male = () => { bool anders = ewSprache != null && ewSprache != Spr.Code, en = ewSprache == "en"; dazu.Visibility = anders ? Visibility.Visible : Visibility.Collapsed; satz.Text = Spr.Roh(en ? "The language changes after a restart. Your progress is saved first." : "Die Sprache wechselt nach einem Neustart. Der Spielstand wird vorher gesichert."); los.Content = Spr.Roh(en ? "Restart now" : "Jetzt neu starten"); };
        var w = Ui.Wahl(new[] { new[] { "de", Spr.Roh("Deutsch") }, new[] { "en", Spr.Roh("English") } }, () => ewSprache ?? Spr.Code, x => { ewSprache = x; if (!Program.Test) Spr.Merke(x); male(); }); w.HorizontalAlignment = HorizontalAlignment.Left; male(); return EwTeil(Spr.Roh("Sprache / Language"), w, dazu); }
    // Dieselbe Wahl unter dem Fragezeichen: Wer in der falschen Sprache gelandet ist, findet sie dort ohne Rechenaufgabe. Sie gilt sofort
    FrameworkElement SprachWahl() { var w = Ui.Wahl(new[] { new[] { "de", Spr.Roh("Deutsch") }, new[] { "en", Spr.Roh("English") } }, () => ewSprache ?? Spr.Code, x => { if (x == (ewSprache ?? Spr.Code)) return; ewSprache = x; if (Program.Test) return; Spr.Merke(x); Stand.Sichern(); neuStart = true; OnnoGleich(.25, () => { Netz_.Neustart(this); if (IsVisible) neuStart = false; }); }); w.VerticalAlignment = VerticalAlignment.Center; return w; }
    // Aufruf aus Program.cs, wenn das Fenster zu ist: Erst den Platz räumen, dann neu starten, sonst hieße es „ist schon offen“
    public static int NeuStarten(Mutex einmal) { if (!neuStart) return 0; einmal.ReleaseMutex(); einmal.Dispose(); Process.Start(Profile.Nochmal(System.Reflection.Assembly.GetExecutingAssembly().Location)); return 0; }

    // ---------- Datenschutz: nur, was im Code auch so steht. Einziger Netzzugriff ist Aktuell.Suche ----------
    UIElement EwDatenschutz() {
        var t = EwTeil("Datenschutz", EwText("Spielstand, Aufnahmen, Songs und eigene Klänge bleiben auf diesem Rechner. Nichts davon wird verschickt, auch keine Nutzungsstatistik."), EwText("Das Mikrofon läuft nur, solange im Studio ein eigener Klang aufgenommen wird oder das Programm deinem Klavier zuhört, weil du es eingeschaltet hast. Beim Zuhören wird nichts gespeichert.")); var s = (StackPanel)t.Child;
#if !NETZ
        if (Online.MeldenDa) EwOnline(s); // was mit Konto und „Problem melden“ dazukommt, OnlineSeiten.cs
#endif
        if (!Aktuell.Sucht) { s.Children.Add(EwText("Diese Fassung stellt von sich aus keine Verbindung ins Internet her.")); return t; }
        s.Children.Add(EwText("Es funktioniert ohne Internet. Nur die Suche nach neuen Fassungen fragt höchstens einmal am Tag bei GitHub nach. Dabei sieht GitHub, wie jede Internetseite, die IP-Adresse. Die Suche lässt sich hier abschalten.")); var an = Ui.Wahl(new[] { new[] { "0", "Suche an" }, new[] { "1", "Suche aus" } }, () => Stand.Hole("suche:aus").ToString(), x => Stand.Setze("suche:aus", int.Parse(x))); an.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(an); return t; }
}
}
