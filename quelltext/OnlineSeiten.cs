#if !NETZ
// Die Seiten zu OnlineWindows.cs: Konto, einen Song aufs Board bringen, und was sich ändert, wenn ein Spielstand aus dem Konto dazukommt. Passwörter fragt das Programm nie, dafür geht der Browser auf
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Wer auf dem Board steht, sucht sich seinen Namen aus Vorschlägen aus und tippt ihn nie. Dieselben Listen wie auf der Webseite, gespeichert werden nur die Nummern
static class Kuenstler {
    static readonly List<string[]> eigen = new List<string[]>(), wort = new List<string[]>(); const string Datei = "daten/kuenstlernamen.txt"; static readonly string[] farben = { "#FF7A59", "#FFC857", "#7ADB7A", "#4FD1D9", "#8E9BFF", "#FF6F91" };
    static void Lies() { if (wort.Count > 0) return; foreach (var z in File.ReadAllLines(Datei, Encoding.UTF8)) { var t = z.Split('|'); if (t.Length == 3 && z[0] != '#') (t[0] == "eigenschaft" ? eigen : wort).Add(t); } }
    public static int Anzahl { get { Lies(); return Math.Min(eigen.Count, wort.Count); } }
    public static string Name(int a, int b, int nr) { Lies(); if (a < 0 || b < 0 || a >= eigen.Count || b >= wort.Count) return ""; var e = eigen[a]; var w = wort[b]; var n = Spr.En ? e[2] + " " + w[2] : char.ToUpper(e[1][0]) + e[1].Substring(1) + (w[0] == "m" ? "er" : w[0] == "s" ? "es" : "e") + " " + w[1]; return nr > 0 ? n + " " + nr : n; }
    public static Color Farbe(int a, int b) { return F.C(farben[(a * 7 + b * 3) % 6]); }
    public static List<int[]> Vorschlaege(int zahl, Random z) { var l = new List<int[]>(); while (l.Count < zahl) { int a = z.Next(Anzahl), b = z.Next(Anzahl); if (!l.Any(x => x[0] == a || x[1] == b)) l.Add(new[] { a, b }); } return l; }
    public static int[] Aus(object o) { var l = o as System.Collections.IEnumerable; if (l == null || o is string) return null; var r = new List<int>(); foreach (var x in l) { long n; if (Json.Ganz(x, out n)) r.Add((int)n); } return r.Count == 3 ? r.ToArray() : null; }
}
// Vorab prüfen, damit niemand erst nach dem Hochladen erfährt, dass etwas nicht geht. Dieselben Regeln wie in netz/konto/songdatei.js, entschieden wird auf dem Server
class Boardsong {
    public string Wort, Titel = "", Datei = "", Herkunft = ""; /* Kennung des Songs, auf dem er aufbaut */ public string MitHerkunft { get { return Herkunft == "" ? Datei : Datei.Insert(Datei.IndexOf('\n') + 1, "herkunft|" + Herkunft + "\n"); } } public List<string> Aufnahmen = new List<string>(), Verloren = new List<string>(); /* was der Server noch nicht kennt und darum ersetzt wird */ const int Hoechstens = 262144;
    public static Boardsong Pruefe(string text) {
        var r = new Boardsong(); text = SynthWerk.Teilbar(text, r.Verloren); var z = (text ?? "").TrimStart('\uFEFF').Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x != "").ToList(); var kopf = z.Count == 0 ? new string[0] : z[0].Split('|'); if (kopf.Length < 4 || kopf[0] != "KlavierStudio") { r.Wort = "unlesbar"; return r; }
        Func<string[], int, string> t = (x, i) => i < x.Length ? x[i] : ""; Action<string> auf = n => { if (!r.Aufnahmen.Contains(n)) r.Aufnahmen.Add(n); }; Action<string> klang = k => { if (k.StartsWith("~")) auf(Regex.Replace(k.Substring(1), " \\(Schnipsel\\)$", "")); }; Func<string, double> zahl = x => { double d; return double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0; };
        int bloecke = 0, noten = 0, harmonie = 0; double ende = 0, toene = 0, letzte = 0; var muster = new List<double[]>(); /* Länge, Töne */ foreach (var x in z.Select(y => y.Split('|'))) switch (x[0]) {
            case "muster": muster.Add(new[] { Math.Max(.25, zahl(t(x, 4))), 0 }); klang(t(x, 5)); if ((t(x, 2) == "klang" || t(x, 2) == "loop") && !Regex.IsMatch(t(x, 5), "^[~§]")) auf(t(x, 6)); break; case "spur": klang(t(x, 7)); klang(t(x, 8)); break; case "fein": foreach (var y in x) if (y.StartsWith("mit=")) klang(y.Substring(4)); else if (y.StartsWith("tempo=") && zahl(y.Substring(6)) > 1.5) toene += letzte; break;
            case "harmonie": harmonie = Regex.IsMatch(t(x, 1), "^([0-5]{64}|[0-5]{192})\\z") ? 1 : 2; break;
            case "n": noten++; if (muster.Count > 0) muster[muster.Count - 1][1]++; break; case "block": { bloecke++; double an = zahl(t(x, 3)), lang = zahl(t(x, 4)), nr = zahl(t(x, 2)); ende = Math.Max(ende, an + lang); letzte = nr >= 0 && nr < muster.Count ? Math.Ceiling(Math.Max(0, Math.Min(lang, Studio.MaxLang - an)) / muster[(int)nr][0]) * muster[(int)nr][1] : 0; toene += letzte; break; } }
        r.Titel = Regex.Replace(kopf[3], "\\s+", " ").Trim(); r.Datei = string.Join("\n", z.Where(x => !Regex.IsMatch(x, "^(datei|herkunft)\\|")).ToArray()) + "\n"; var her = z.FirstOrDefault(x => Regex.IsMatch(x, "^herkunft\\|[a-z0-9]{10}$")); if (her != null) r.Herkunft = her.Substring(9); double bpm = zahl(kopf[2]); if (bpm <= 0) bpm = 104;
        r.Wort = r.Aufnahmen.Count > 0 ? "eigene_aufnahme" : bloecke == 0 || noten == 0 || ende * 60 / bpm < 4 ? "zu_kurz" : harmonie != 1 ? "unlesbar" : Encoding.UTF8.GetByteCount(r.Datei) > Hoechstens || toene > Studio.HoechstToene || noten > 12000 || muster.Count > 1000 || bloecke > 3000 ? "zu_gross" : null; return r; }
}

partial class Fenster {
    internal void Oeffne_(string weg) { EwOeffne(Online.Seite + weg); }
    // Dieselben Sätze wie auf der Webseite (netz/konto/texte.js), nur aus Sicht des Programms
    static string OnlineSatz(string wort) {
        switch (wort) {
            case "": case null: return ""; case "netz": return Spr.T("Gerade kein Netz. Dein Spielstand liegt auf diesem Rechner und geht später mit."); case "abgelaufen": return Spr.T("Bitte melde dich noch einmal an."); case "anmelden": return Spr.T("Dafür brauchst du ein Konto."); case "anmelden_ging_nicht": return Spr.T("Das Anmelden ging nicht. Fang bitte noch einmal an.");
            case "abgebrochen": return Spr.T("Abgebrochen. Du bist nicht angemeldet."); case "link_alt": return Spr.T("Der Link gilt nicht mehr. Fang bitte noch einmal an."); case "browser": return Spr.T("Der Browser ging nicht auf. Versuch es gleich noch einmal."); case "gesperrt": return Spr.T("Dieses Konto darf auf dem Board nichts mehr machen."); case "zu_viele": return Spr.T("Für heute ist es genug. Morgen geht es weiter.");
            case "zu_viele_staende": return Spr.T("Mehr als sechs Spielstände passen nicht in ein Konto."); case "zu_gross": return Spr.T("Das ist zu groß."); case "unlesbar": return Spr.T("Das ließ sich nicht lesen."); case "klemmt": return Spr.T("An deinen Spielstand komme ich gerade nicht heran. Ich versuche es weiter."); case "platte": return Spr.T("Das ließ sich nicht speichern. Ist die Festplatte voll?");
            case "anderes_konto": return Spr.T("Auf diesem Rechner liegt ein Spielstand, der bisher zu einem anderen Konto gehört. Er bleibt, wo er ist, bis du etwas anderes sagst."); case "zu_kurz": return Spr.T("Der Song ist noch zu kurz."); case "eigene_aufnahme": return Spr.T("Songs mit eigenen Aufnahmen bleiben bei dir. Nimm sie heraus, dann geht es.");
            case "titel_kurz": return Spr.T("Der Titel ist zu kurz."); case "titel_lang": return Spr.T("Der Titel ist zu lang, höchstens 40 Zeichen."); case "titel_zeichen": return Spr.T("Im Titel gehen nur Buchstaben, Zahlen und einfache Satzzeichen."); case "titel_unpassend": return Spr.T("Such dir bitte einen anderen Titel aus."); case "name_fehlt": return Spr.T("Such dir erst einen Künstlernamen aus.");
            case "regeln": return Spr.T("Stimm bitte erst den Regeln zu."); case "beispielsong": return Spr.T("Das ist ein Song, den es schon gibt. Bau ihn erst um."); case "schon_da": return Spr.T("Den Song gibt es auf dem Board schon. Bau ihn erst um."); default: return Spr.T("Das ging gerade nicht. Versuch es gleich noch einmal."); } }
    void ImNetz(string ruf, Dictionary<string, object> angaben, Action<object, string> da) { new Thread(() => { object r = null; string w = null; try { r = Online.Ruf(ruf, angaben); } catch (KontoFehler x) { w = x.Wort; } catch (Exception) { w = "stoerung"; } Dispatcher.BeginInvoke(new Action(() => da(r, w))); }) { IsBackground = true, Name = "Konto" }.Start(); }

    // ---------- Konto ----------
    StackPanel kontoInhalt; Action nachAnmelden; string kontoWarum = ""; bool KontoOffen { get { return kontoInhalt != null && kontoInhalt.IsVisible && decke.Visibility == Visibility.Visible; } }
    internal void ZeigeKonto() { ZeigeKonto("", null); }
    void ZeigeKonto(string warum, Action danach) { kontoWarum = warum; nachAnmelden = danach; var s = new StackPanel(); kontoInhalt = null; Decke(s, 620); kontoInhalt = s; KontoMale(); UpdateLayout(); }
    internal void KontoNeu() { if (KontoOffen) KontoMale(); }
    static FrameworkElement Absatz(string t, double unten = 0, Brush b = null) { return Ui.Rand(Ui.Text(t, 16, b ?? F.Text2), 0, 0, 0, unten); }
    static WrapPanel KontoKnoepfe(params Button[] l) { var w = new WrapPanel { Margin = new Thickness(0, 16, 0, 0) }; foreach (var b in l) { b.FontSize = 16; b.Margin = new Thickness(0, 0, 8, 8); w.Children.Add(b); } return w; }
    static Border Kaestchen(params UIElement[] l) { return new Border { Background = F.Hoch, CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 14, 0, 0), Child = Ui.Spalte(l) }; }
    void KontoMale() {
        var s = kontoInhalt; s.Children.Clear(); Action<string> titel = t => s.Children.Add(Ui.Rand(Ui.Fett(t, 28), 0, 0, 44, 8)); var schief = OnlineSatz(Online.Wort);
        if (Online.Wartet) {
            titel("Anmelden"); s.Children.Add(Absatz("Im Browser geht es weiter. Such dir dort aus, wie du dich anmeldest. Danach weiß das Programm von selbst Bescheid.")); s.Children.Add(KontoKnoepfe(Ui.Knopf("Abbrechen", () => Online.Abbrechen(this)))); return; }
        if (!Online.Angemeldet) {
            titel("Anmelden"); if (kontoWarum != "") s.Children.Add(Absatz(kontoWarum, 8, F.Text)); s.Children.Add(Absatz("Mit einem Konto ist dein Spielstand auf jedem Gerät da, und du kannst deine Songs den anderen zeigen. Ohne Konto geht alles andere genauso. Ein neues Konto übernimmt deine Kluntjes von hier. Hast du schon eins, gelten die von dort.", 8)); s.Children.Add(Absatz("Unter 16? Dann frag bitte erst deine Eltern."));
            if (schief != "") s.Children.Add(Ui.Rand(Ui.Text(Spr.Roh(schief), 16, F.Sonne), 0, 14, 0, 0)); s.Children.Add(KontoKnoepfe(Ui.Knopf("st-person", "Im Browser anmelden", () => Online.Anmelden(this), true))); return; }
        titel("Dein Konto"); if (Online.Mail != "") { s.Children.Add(Ui.Text(Spr.F("Angemeldet mit {0}", Online.Mail), 17)); s.Children.Add(Ui.Rand(Ui.Text("Diese Adresse sieht niemand außer dir.", 15, F.Text2), 0, 2, 0, 0)); }
        var wann = Online.Zuletzt; var stand = Ui.Text(Spr.Roh(Online.Laeuft ? Spr.T("Einen Moment …") : schief != "" ? schief : wann == null ? Spr.T("Noch nicht abgeglichen.") : wann.Value.Date == DateTime.Now.Date ? Spr.F("Zuletzt abgeglichen heute um {0}.", wann.Value.ToString("HH:mm")) : Spr.F("Zuletzt abgeglichen am {0} um {1}.", wann.Value.ToString(Spr.En ? "d MMMM" : "d. MMMM", Spr.Kultur), wann.Value.ToString("HH:mm"))), 16, schief != "" && !Online.Laeuft ? F.Sonne : F.Text);
        var jetzt = Ui.Knopf("ph-arrow-counter-clockwise-bold", "Jetzt abgleichen", () => Online.Los(this), true); jetzt.IsEnabled = !Online.Laeuft; var tun = new List<Button> { jetzt }; if (Online.Wort == "anderes_konto" && !Online.Laeuft) tun.Add(Ui.Knopf("In dieses Konto übernehmen", () => Online.Uebergib(this)));
        var knoepfe = KontoKnoepfe(tun.ToArray()); knoepfe.Margin = new Thickness(0, 12, 0, 0); if (tun.Count > 1) tun[1].Background = F.Flaeche; s.Children.Add(Kaestchen(Ui.Rand(Ui.Fett("Spielstand", 18), 0, 0, 0, 4), stand, Ui.Rand(Ui.Text("Sterne, Lektionen, Kluntjes, Zimmer, Loops und Songs gehen mit. Aufnahmen und eigene Klänge bleiben auf diesem Rechner.", 15, F.Text2), 0, 6, 0, 0), knoepfe));
        s.Children.Add(Ui.Rand(Absatz("Künstlername, deine Daten und „Konto löschen“ findest du auf der Webseite. Beim Abmelden bleibt dein Spielstand auf diesem Rechner."), 0, 16, 0, 0)); s.Children.Add(KontoKnoepfe(Ui.Knopf("Konto auf der Webseite", () => Oeffne_("/konto")), Ui.Knopf("Abmelden", () => Online.Abmelden(this)))); }
    internal void KontoFertig(bool ja) {
        var n = nachAnmelden; bool offen = KontoOffen; if (ja) nachAnmelden = null; if (ja && offen && n != null) { n(); return; } KontoNeu(); if (ja) Hinweis("ph-check-bold", "Du bist angemeldet. Dein Spielstand kommt jetzt auf jedes Gerät mit.", cGruen); else if (!offen) Hinweis("st-person", Spr.Roh(OnlineSatz(Online.Wort)), cGelb); }
    internal void KontoAbgelaufen() { if (!KontoOffen && !laeuft) Hinweis("st-person", "Dein Konto ist abgemeldet. Über das Personen-Symbol oben rechts kannst du dich wieder anmelden.", cGelb); }

    // Zusatz zum Datenschutz für Erwachsene. Der erste Satz dort gilt nur ohne Konto, darum wird er ersetzt
    void EwOnline(StackPanel s) {
        if (Online.Da) { ((TextBlock)s.Children[1]).Text = Spr.T("Spielstand, Aufnahmen, Songs und eigene Klänge bleiben auf diesem Rechner, und eine Nutzungsstatistik gibt es nicht. Nur wer sich unter „Mehr“ anmeldet, nimmt Spielstand, Name, Bild, Loops und Songs in sein Konto mit. Aufnahmen und eigene Klänge bleiben auch dann hier."); s.Children.Add(EwText(Online.Angemeldet ? "Hier ist gerade jemand angemeldet. Darum gleicht das Programm den Spielstand alle paar Minuten mit dem Konto ab. Abmelden geht unter „Mehr“." : "Hier ist gerade niemand angemeldet. Das Konto ist freiwillig.")); }
        s.Children.Add(EwText("„Problem melden“ schickt nur, was dort vor dem Senden aufgezählt wird. Der Text ist danach öffentlich, ein Bild sehen nur wir.")); }

    // ---------- Einen Song zeigen ----------
    StackPanel zeigInhalt; internal void ZeigeVeroeffentlichen(string text, string titel) {
        var song = Boardsong.Pruefe(text); if (song.Wort != null) { var namen = song.Aufnahmen.Where(x => x != "").Take(3).ToArray(); Hinweis("st-teilen", Spr.Roh(namen.Length > 0 ? Spr.F("Darin steckt eine eigene Aufnahme: {0}. Nimm sie heraus, dann geht es.", string.Join(", ", namen)) : OnlineSatz(song.Wort)), cGelb); return; }
        if (!Online.Angemeldet) { ZeigeKonto("Damit andere deinen Song hören können, brauchst du ein Konto.", () => ZeigeVeroeffentlichen(text, titel)); return; }
        if (string.IsNullOrEmpty(titel)) titel = song.Titel; if (titel.Length > 40) titel = titel.Substring(0, 40).Trim(); var s = zeigInhalt = new StackPanel(); Decke(s, 620); Func<bool> noch = () => zeigInhalt == s && s.IsVisible; Action<string> kopf = t => { s.Children.Clear(); s.Children.Add(Ui.Rand(Ui.Fett(t, 28), 0, 0, 44, 8)); };
        kopf("Song auf dem Board zeigen"); s.Children.Add(Absatz("Einen Moment …")); UpdateLayout(); // sonst zählt die Seite noch als unsichtbar, wenn die Antwort sofort da ist
        Action<string> schief = w => { kopf("Song auf dem Board zeigen"); s.Children.Add(Absatz(Spr.Roh(w == "netz" ? Spr.T("Gerade kein Netz. Versuch es gleich noch einmal.") : OnlineSatz(w)), 0, F.Sonne)); s.Children.Add(KontoKnoepfe(Ui.Knopf("Noch einmal versuchen", () => ZeigeVeroeffentlichen(text, titel), true))); };
        Action<int[], bool> seite = (name, regeln) => ZeigSeite(s, kopf, noch, song, titel, name, regeln);
        ImNetz("konto_ich", new Dictionary<string, object>(), (ich, w) => { if (!noch()) return; if (w == null && true.Equals(Json.Hol(ich, "gesperrt"))) w = "gesperrt"; if (w == "abgelaufen" || w == "anmelden") { ZeigeKonto(OnlineSatz(w), () => ZeigeVeroeffentlichen(text, titel)); return; } if (w != null) { schief(w); return; } var n = Kuenstler.Aus(Json.Hol(ich, "name")); bool r = Json.Zahl(ich, "regeln") >= 1; if (n != null) seite(n, r); else NamenSeite(s, kopf, noch, x => seite(x, r)); }); }
    void NamenSeite(StackPanel s, Action<string> kopf, Func<bool> noch, Action<int[]> gewaehlt) {
        kopf("Wie willst du auf dem Board heißen?"); s.Children.Add(Absatz("Dein echter Name steht nirgends.", 12)); var liste = new WrapPanel(); s.Children.Add(liste); var sag = Ui.Text("", 15, F.Sonne); s.Children.Add(sag); Button nimm = null; int[] wahl = null; Action male = null; List<int[]> l = null;
        male = () => { liste.Children.Clear(); foreach (var x in l) { var n = x; bool ja = n == wahl; var b = Ui.Knopf(Ui.Reihe(new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = F.Pinsel(Kuenstler.Farbe(n[0], n[1])) }, Ui.Rand(Ui.Fett(Spr.Roh(Kuenstler.Name(n[0], n[1], 0)), 16, ja ? F.Dunkel : F.Text), 10, 0, 0, 0)), () => { wahl = n; male(); }); b.Background = ja ? F.Text : F.Hoch; b.Margin = new Thickness(0, 0, 8, 8); liste.Children.Add(b); } nimm.IsEnabled = wahl != null; };
        nimm = Ui.Knopf("Nehmen", () => { var w = wahl; nimm.IsEnabled = false; ImNetz("konto_name", new Dictionary<string, object> { { "p_a", w[0] }, { "p_b", w[1] } }, (r, f) => { if (!noch()) return; var n = Kuenstler.Aus(r); if (f == null && n != null) { gewaehlt(n); return; } nimm.IsEnabled = true; sag.Text = OnlineSatz(f ?? "stoerung"); }); }, true);
        s.Children.Add(KontoKnoepfe(nimm, Ui.Knopf("Andere Vorschläge", () => { l = Kuenstler.Vorschlaege(8, zufall); wahl = null; male(); }))); l = Kuenstler.Vorschlaege(8, zufall); male(); }
    void ZeigSeite(StackPanel s, Action<string> kopf, Func<bool> noch, Boardsong song, string titel, int[] name, bool regeln) {
        kopf("Song auf dem Board zeigen"); if (song.Verloren.Count > 0) s.Children.Add(Absatz(Spr.Roh(Spr.F("Das kommt nicht mit: {0}", string.Join(", ", song.Verloren.ToArray()))), 8, F.Sonne)); s.Children.Add(Ui.Text("Titel", 15, F.Text2)); var feld = new TextBox { Text = titel, FontSize = 19, MaxLength = 40, Padding = new Thickness(14, 10, 14, 10), Background = Brushes.Transparent, Foreground = F.Text, CaretBrush = F.Text, BorderThickness = new Thickness(0) }; s.Children.Add(new Border { Child = feld, Background = F.Hoch, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 6, 0, 12) });
        s.Children.Add(Absatz(Spr.Roh(Spr.F("Dein Name dort: {0}", Kuenstler.Name(name[0], name[1], name[2])) + ". " + Spr.T("Alle können ihn hören und eine Kopie weiterbauen. Keine echten Namen, keine Adressen.")), 14));
        var ok = new CheckBox { IsChecked = regeln, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 12, 0) }; var satz = Ui.Text("Der Song ist von mir, und ich halte mich an die Regeln. Bin ich unter 16, wissen meine Eltern Bescheid.", 16); satz.Background = Brushes.Transparent; satz.Cursor = Cursors.Hand; satz.MouseLeftButtonUp += (o, e) => ok.IsChecked = ok.IsChecked != true; var zeile = new DockPanel(); DockPanel.SetDock(ok, Dock.Left); zeile.Children.Add(ok); zeile.Children.Add(satz); s.Children.Add(zeile);
        var sag = Ui.Text("", 15, F.Sonne); sag.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(sag); Button ja = null; Action los = () => { if (!ja.IsEnabled) return; if (ok.IsChecked != true) { sag.Text = OnlineSatz("regeln"); return; } sag.Text = ""; ja.IsEnabled = false;
            ImNetz("song_veroeffentlichen", new Dictionary<string, object> { { "p_titel", feld.Text }, { "p_datei", song.MitHerkunft }, { "p_regeln", 1 } }, (r, w) => { if (!noch()) { if (w == null) Hinweis("ph-check-bold", "Dein Song ist auf dem Board.", cGruen); return; } if (w != null) { ja.IsEnabled = true; sag.Text = w == "netz" ? Spr.T("Gerade kein Netz. Versuch es gleich noch einmal.") : OnlineSatz(w); return; }
                var id = Json.Text(r, "id") ?? ""; kopf("Dein Song ist da"); s.Children.Add(Ui.Fett(Spr.Roh(Json.Text(r, "titel") ?? feld.Text), 20)); s.Children.Add(Ui.Rand(Absatz("Auf der Webseite siehst du, wie oft er gehört wird, und kannst ihn wieder zurückziehen."), 0, 6, 0, 0)); s.Children.Add(KontoKnoepfe(Ui.Knopf("ph-music-notes-fill", "Ansehen", () => { DeckeZu(); Oeffne_(Regex.IsMatch(id, "^[a-z0-9]{10}\\z") ? "/song/" + id : "/board"); }, true), Ui.Knopf("Fertig", DeckeZu))); }); };
        ja = Ui.Knopf("st-teilen", "Zeigen", los, true); feld.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; los(); } }; s.Children.Add(KontoKnoepfe(ja, Ui.Knopf("Regeln lesen", () => Oeffne_(Spr.En ? "/en/rules.html" : "/regeln.html")), Ui.Knopf("Abbrechen", DeckeZu))); UpdateLayout(); feld.Focus(); feld.CaretIndex = feld.Text.Length; }

    // ---------- Was der Abgleich vom Fenster braucht (Online.Eins) ----------
    static Action<string> onlineKorb; internal Standort OnlineOrt(Spielstand s, bool offen) { if (offen && !Program.Test && Dispatcher.CheckAccess() && IsLoaded) { Uebezeit.Ablegen(); EinstellungenMerken(); } var o = offen ? Standort.Jetzt(s, SongOrdner, LoopOrdner) : Standort.Zu(s); if (onlineKorb != null) o.Korb = onlineKorb; return o; }
    const string zuletztSong = "Eigene Studio-Songs/Zuletzt.song"; static bool ZuletztGleich(Standpaket a, Standpaket b) { string x, y; a.Dateien.TryGetValue(zuletztSong, out x); b.Dateien.TryGetValue(zuletztSong, out y); return x == y; }
    // Nur in einer Pause: nie mitten im Lied, in einer Aufnahme, einer Lektion oder über einer offenen Seite. Der Song im Studio wird nie unter den Händen ausgetauscht
    internal bool OnlineFrei(Standpaket neu, Standpaket alt) {
        if (laeuft || loop.NimmtAuf || loop.Spielt || loop.Beat != null || titel != null || anfang != null || tour != null || ruhe != null || tippt != null || UebungLaeuft || decke.Visibility == Visibility.Visible && !KontoOffen || Mouse.LeftButton == MouseButtonState.Pressed || Suchfeld.Aktiv != null) return false;
        if (studio == null) return true; if (studio.Spielt || studio.NimmtAuf || studio.Dazu != null) return false; return ZuletztGleich(neu, alt) || tab != "Studio" && !studio.Geaendert; }
    // Manches steht schon auf der Seite oder ist gemerkt. Das wird hier nachgezogen
    internal void OnlineFrisch(Spielstand s, bool offen, bool dazu, Standpaket neu, Standpaket alt) {
        Profile.Neu(); if (dazu) { Stand.Teile(); if (Spielzeit.Grenze != 0) Spielzeit.Stelle(s.Kennung, Spielzeit.Grenze); if (!laeuft) Hinweis("st-person", Spr.F("„{0}“ ist aus deinem Konto dazugekommen.", s.Anzeige), cGruen); } WerKnopfNeu();
        if (offen) {
            if (studio != null && !ZuletztGleich(neu, alt)) { studio.Halt(); studio.BauId = null; notenVon = null; if (kasten == "spur") kasten = "fertig"; StudioHolen(); }
            int a; if (neu.Stand.Any(x => x.Key.StartsWith("einst:") && !(alt.Stand.TryGetValue(x.Key, out a) && a == x.Value))) EinstellungenGelten();
            angebot = null; SichtNeu(); drinnen = Stand.Hole("drinnen") == 1; muenzZahl.Text = Laden.Geld.ToString(); FlammeZeigen(); if (onno != null) KleideAn(onno.V); RaumLaden();
            if (tab == "Instrumente") ZeigeInstrumente(); else if (tab == "Songs" && lied == null && (songFeld == null || songFeld.Text == "")) ZeigeSongs(); else if (tab == "Lernen" && dieseSeite == "lernen") ZeigeLektionen(); }
        KopfPassen(); }
    // Lautstärke, Instrument, Notennamen und Takt-Hilfe vom anderen Gerät. Sonst schriebe EinstellungenMerken gleich wieder die alten hinein
    void EinstellungenGelten() { var i = aktuell; bool leiht = vorLied != null; EinstellungenLaden(); var neu = aktuell; aktuell = i; SetzeNamen(tasten.Namen); if (tab == "Instrumente" || tab == "Looper") loop.BeatLaut(beatLaut); if (neu != i && !leiht) Waehle(neu, false); }
}
}
#endif
