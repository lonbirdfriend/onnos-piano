// Seite Songs: Liederliste
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    static readonly Color[] farben = { F.C("#7DD181"), F.C("#5CC8D7"), F.C("#F2708A"), F.C("#FFD166"), F.C("#FFB454"), F.C("#B79CF2"), F.C("#6C9BF5"), F.C("#FF7A59") };
    string songOrdner;
    // Titel und Ordner sind Dateinamen und stehen deutsch im Spielstand. Übersetzt wird nur, was man sieht, sortiert und sucht, aus daten/en/worte/lieder.txt. Eigene Songs heißen, wie sie heißen
    static string Liedname(string datei) { bool datei_ = Regex.IsMatch(datei, "\\.(midi?|kar)$", RegexOptions.IgnoreCase); /* ein bloßer Titel darf Punkte haben: op. 49 Nr. 2 */ var n = datei_ ? Path.GetFileNameWithoutExtension(datei) : datei; if (datei_ && Liedtext.Selbst(datei)) return Spr.Roh(n); if (Aktuell.Allgemein(n) != n) return Spr.F("Für {0}", n.Substring(4)); var m = Regex.Match(n, "^\\d\\d (.+)$"); return Spr.T(m.Success ? m.Groups[1].Value : n, "lied"); } // „Erste Schritte“ trägt Nummern für die Reihenfolge, zu sehen sind sie nicht
    static string[] LiederIn(string ordner) { var l = Liedtext.Lieder(ordner); return Spr.En && !ordner.EndsWith("Erste Schritte") ? l.OrderBy(x => { int i = Array.IndexOf(bekannt, Path.GetFileNameWithoutExtension(x)); return i >= 0 ? i : 99; }).ThenBy(x => Zweititel(x) == null ? 0 : 1).ThenBy(x => { var z = Zweititel(x); return z == null ? Liedname(x) : z[1]; }).ToArray() : l; } // auf Englisch nach dem englischen Titel, zuerst, was man dort kennt
    static readonly string[] bekannt = { "Mary Had a Little Lamb", "Old MacDonald", "Bruder Jakob", "This Old Man", "Freude, schöner Götterfunken", "Go Tell Aunt Rhody" }; // die ersten Karten auf Englisch
    // „Alle meine Entchen (All My Ducklings)“: Auf der Karte steht der englische Titel, der deutsche klein darunter. Steht schon im Dateinamen eine Klammer, gehört sie zum Titel
    static string[] Zweititel(string datei) { if (!Spr.En) return null; var n = Path.GetFileNameWithoutExtension(datei); if (n.Contains("(")) return null; var m = Regex.Match(Liedname(datei), "^(.+) \\((.+)\\)$"); return m.Success && n.StartsWith(m.Groups[1].Value) ? new[] { m.Groups[1].Value, m.Groups[2].Value } : null; }
    // Länge und Schwierigkeit stehen in daten/lieder.txt. --liederliste trägt neue Lieder nach und lässt vorhandene Stufen, wie sie sind
    static Dictionary<string, string[]> liedInfo; static string Info(string f) { if (liedInfo == null) { liedInfo = new Dictionary<string, string[]>(); foreach (var d in new[] { "daten/lieder.txt", "daten/eigene-lieder.txt" }) try { if (File.Exists(d)) foreach (var z in File.ReadAllLines(d, Encoding.UTF8)) { var t = z.Split('|'); if (t.Length == 3) liedInfo[t[0]] = t; } } catch (IOException) { } } string[] i; if (!liedInfo.TryGetValue(Path.GetFileName(f), out i) && !liedInfo.TryGetValue(Aktuell.Allgemein(Path.GetFileName(f)), out i)) return null; int s = int.Parse(i[1]); return s / 60 + ":" + (s % 60).ToString("00") + " · " + Spr.T(i[2], "lied"); }
    string songSuche = "", songDort, songBlock; double songLage = double.NaN; Suchfeld songFeld; StackPanel songNormal, songTreffer; const string Lieblinge = "*herz"; static string Kurzname(string o) { return Regex.Replace(Path.GetFileName(o), "^\\d+ ", ""); } // auch Schlüssel der Karten, bleibt deutsch
    // Hängt als DataContext an jeder Liedkarte: was das Rechtsklickmenü braucht. Oeffnen nimmt null, "ueben", "mitspielen" oder "hoeren"
    class LiedGriff { public string Datei; public Action HerzDrehen; public Action<string> Oeffnen; }
    class LiedEintrag { public string Datei, Ordner, Heu; public Color Farbe; } readonly Dictionary<string, FrameworkElement> songKarten = new Dictionary<string, FrameworkElement>(); // Block und Datei -> Karte
    void ZeigeSongs() {
        HoeheMerken(); songKarten.Clear(); var s = new StackPanel { Margin = new Thickness(24, 4, 12, 16) }; string eigene = Path.GetFullPath("Lieder/Eigene Songs"); Action<string> wahl = Oeffne; const string seite = "songs";
        var ordner = Directory.GetDirectories("Lieder").OrderBy(OrdnerNr).ThenBy(x => x).Where(o => Path.GetFileName(o) != "Eigene Songs" && Directory.GetFiles(o, "*.mid").Length > 0).ToList();
        var alle = new List<LiedEintrag>(); Action<string, Color> lies = (o, c) => { foreach (var f in LiederIn(o)) alle.Add(new LiedEintrag { Datei = f, Ordner = o, Farbe = c }); }; for (int i = 0; i < ordner.Count; i++) lies(ordner[i], farben[i % farben.Length]); if (Directory.Exists(eigene)) lies(eigene, F.C("#FF7A59"));
        var lieb = alle.Where(x => Lieb.Ist(Lieb.Lied(x.Datei))).ToList(); if (songOrdner == Lieblinge && lieb.Count == 0) songOrdner = null; var zuletzt = Stand.Alle("zuletzt:").OrderByDescending(x => x.Value).Take(4).Select(x => alle.FirstOrDefault(f => Path.GetFileName(f.Datei) == x.Key.Substring(8))).Where(f => f != null).ToList();
        // Oben das Suchfeld, dann die Gruppen. Die Suche geht immer über alle Ordner
        songFeld = new Suchfeld("Lied suchen", songSuche, 35) { Width = 220, Margin = new Thickness(0, 0, 10, 7) }; var filter = new WrapPanel { Margin = new Thickness(0, 0, 0, 2) }; s.Children.Add(filter); filter.Children.Add(songFeld); songNormal = new StackPanel(); songTreffer = new StackPanel(); s.Children.Add(songNormal); s.Children.Add(songTreffer);
        var knoepfe = new List<Button>(); var gruppen = new[] { (string)null }.Concat(lieb.Count > 0 ? new[] { Lieblinge } : new string[0]).Concat(ordner).ToArray(); Action male = () => { for (int i = 0; i < knoepfe.Count; i++) { bool ja = songSuche == "" && songOrdner == gruppen[i]; knoepfe[i].Background = ja ? F.Text : F.Flaeche; knoepfe[i].Foreground = ja ? F.Dunkel : F.Text2; } };
        foreach (var o in gruppen) { var x = o; var k = Ui.Knopf(o == null ? "Alle" : o == Lieblinge ? "Favoriten" : Kurzname(o), () => { songOrdner = x; songSuche = ""; songDort = null; dieseRolle = null; seitenHoehe[seite] = 0; ZeigeSongs(); }); k.FontSize = 14; k.Padding = new Thickness(13, 7, 13, 7); k.Margin = new Thickness(0, 0, 7, 7); knoepfe.Add(k); filter.Children.Add(k); } filter.Children.Add(LiedHolenKnopf()); // LiedHolen.cs
        Action<string, IEnumerable<LiedEintrag>, StackPanel> block = (name, l, wohin) => { wohin.Children.Add(Abschnitt(name)); var w = new WrapPanel(); foreach (var x in l) w.Children.Add(LiedKarte(x, name, wahl)); wohin.Children.Add(w); }; Func<IEnumerable<LiedEintrag>, IEnumerable<LiedEintrag>> herzOben = l => l.OrderBy(x => lieb.Contains(x) ? 0 : 1);
        if (lieb.Count > 0 && (songOrdner == null || songOrdner == Lieblinge)) block("Favoriten", lieb, songNormal); if (songOrdner == null && zuletzt.Count > 0) block("Weiter üben", zuletzt.Select(x => new LiedEintrag { Datei = x.Datei, Ordner = x.Ordner, Farbe = F.C("#FFC857") }), songNormal);
        foreach (var o in ordner) if (songOrdner == null || songOrdner == o) block(Kurzname(o), herzOben(alle.Where(x => x.Ordner == o)), songNormal);
        if (songOrdner != Lieblinge) { if (alle.Any(x => x.Ordner == eigene)) block("Eigene Songs", herzOben(alle.Where(x => x.Ordner == eigene)), songNormal); else songNormal.Children.Add(Abschnitt("Eigene Songs")); var b = Ui.Knopf("ph-folder-open-bold", "Ordner öffnen und eigene Lieder als MIDI-Datei hineinlegen", () => { Directory.CreateDirectory(eigene); Zeiger.Start("explorer.exe", "\"" + eigene + "\""); }); b.HorizontalAlignment = HorizontalAlignment.Left; songNormal.Children.Add(b); }
        // Beim Suchen bleibt die lange Liste stehen und wird nur ausgeblendet. Karten entstehen erst, wenn sie gebraucht werden, höchstens 36 auf einmal
        var fertig1 = new Dictionary<string, FrameworkElement>(); Action finde = () => {
            foreach (var w in songTreffer.Children.OfType<WrapPanel>()) w.Children.Clear(); songTreffer.Children.Clear(); bool sucht = songSuche != ""; songNormal.Visibility = sucht ? Visibility.Collapsed : Visibility.Visible; songTreffer.Visibility = sucht ? Visibility.Visible : Visibility.Collapsed; male(); if (!sucht) return;
            var worte = Such.Worte(songSuche); foreach (var x in alle) if (x.Heu == null) x.Heu = Such.Heu(Path.GetFileNameWithoutExtension(x.Datei), Titelteile(x.Datei)[1], Kurzname(x.Ordner), Spr.En ? Liedname(x.Datei) + " " + Spr.T(Kurzname(x.Ordner)) : null, Info(x.Datei)); var da = alle.Where(x => Such.Passt(x.Heu, worte)).ToList(); const int hoechstens = 36; int zahl = 0;
            if (da.Count == 0) { var weg = Ui.Knopf("Suche leeren", () => songFeld.Leere()); weg.HorizontalAlignment = HorizontalAlignment.Left; songTreffer.Children.Add(Ui.Rand(Ui.Spalte(Ui.Fett("Kein Lied gefunden", 20), Ui.Rand(Ui.Text(Spr.F("Zu „{0}“ ist nichts dabei. Probier nur einen Teil vom Titel, den Namen des Komponisten oder eine Gruppe wie „Küste“.", songSuche), 15, F.Text2), 0, 4, 0, 14), weg), 2, 16, 0, 0)); return; }
            foreach (var g in da.OrderBy(x => lieb.Contains(x) ? 0 : 1).Take(hoechstens).GroupBy(x => lieb.Contains(x) ? "" : x.Ordner)) { var w = new WrapPanel(); foreach (var x in g) { FrameworkElement k; if (!fertig1.TryGetValue(x.Datei, out k)) fertig1[x.Datei] = k = LiedKarte(x, "?", wahl); w.Children.Add(k); zahl++; } songTreffer.Children.Add(Abschnitt(g.Key == "" ? "Favoriten" : Kurzname(g.Key))); songTreffer.Children.Add(w); }
            if (da.Count > zahl) songTreffer.Children.Add(Ui.Rand(Ui.Text(Spr.N(da.Count - zahl, "Und noch ein Lied. Tipp ein bisschen mehr, dann wird es genauer.", "Und noch {0} Lieder. Tipp ein bisschen mehr, dann wird es genauer."), 15, F.Text2), 2, 8, 0, 0)); };
        songFeld.Neu = t => { songSuche = t; finde(); if (dieseRolle != null) dieseRolle.ScrollToTop(); }; finde(); var rolle = Ui.Rollen(s); LiederFallen(rolle); ZeigeDort(seite, rolle);
        // Das eben gespielte Lied liegt wieder genau da, wo man es angeklickt hat
        FrameworkElement dort; if (songDort == null) return; dieseRolle.UpdateLayout(); /* sonst ist noch keine Karte zu sehen, wenn die Liste ganz oben steht */ if (!songKarten.TryGetValue(songBlock + "|" + songDort, out dort) || !dort.IsVisible) { songLage = double.NaN; dort = songKarten.Where(x => x.Key.EndsWith("|" + songDort) && !x.Key.StartsWith("Weiter üben|")).Select(x => x.Value).FirstOrDefault(x => dieseRolle.IsAncestorOf(x) && x.Visibility == Visibility.Visible); } if (dort == null) return;
        dieseRolle.UpdateLayout(); double y = LageIn(dieseRolle, dort), sicht = dieseRolle.ViewportHeight, soll = y; if (!double.IsNaN(songLage)) soll = songLage; soll = Math.Max(4, Math.Min(Math.Max(4, sicht - dort.ActualHeight - 24), soll)); if (Math.Abs(soll - y) > 1) RolleZu(dieseRolle, dieseRolle.VerticalOffset + y - soll); songLage = double.NaN;
    }
    public static int OrdnerNr(string o) { var m = Regex.Match(Path.GetFileName(o), "^\\d+"); return m.Success ? int.Parse(m.Value) : 99; }
    static TextBlock Einzeilig(TextBlock t) { t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
    static TextBlock Abschnitt(string t) { return Ui.Rand(Ui.Fett(t, 20), 2, 16, 0, 12); }
    // Titel und, wenn er davor steht, wer es geschrieben hat
    static string[] Titelteile(string f) { var n = Liedname(f); string wer = null; int i = n.IndexOf(" - "); if (i > 0) { wer = n.Substring(0, i); n = n.Substring(i + 3).Replace(" - ", " – "); } return new[] { wer, n }; }
    FrameworkElement LiedKarte(LiedEintrag e, string block, Action<string> wahl) {
        var x = e.Datei; var c = e.Farbe; var tt = Zweititel(x) ?? Titelteile(x); string wer = tt[0], n = tt[1]; var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = F.Pinsel(F.Misch(c, F.cFlaeche, .78)), Child = Ui.Rand(Ui.Zeichen("ph-play-fill", 15, F.Pinsel(c)), 2, 0, 0, 0) });
        var t = Ui.Fett("", 15); t.Text = n; t.MaxHeight = 40; t.LineHeight = 19; t.TextTrimming = TextTrimming.CharacterEllipsis; var p = Ui.Spalte(t, Einzeilig(Ui.Text(Spr.Roh((wer == null ? "" : wer) + (wer != null && Info(x) != null ? " · " : "") + Info(x)), 12.5, F.Text2))); p.Margin = new Thickness(13, 0, 8, 0); p.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(p, 1); g.Children.Add(p);
        var herz = new Herz(Lieb.Lied(x), 26, false) { HorizontalAlignment = HorizontalAlignment.Right }; herz.Gedreht = () => { if (!Program.Test && Lieb.Ist(Lieb.Lied(x)) && Stand.Hole("herz:gesagt3") == 0) { Stand.Setze("herz:gesagt3", 1); Hinweis("st-herz", "Gemerkt. Favoriten stehen beim nächsten Mal ganz oben.", F.C("#FF6B8A")); } }; var re = Ui.Spalte(UmfangDazu(x, herz), Ui.Rand(MikroDazu(x, Ui.Sterne(Stand.Hole("song:" + Path.GetFileName(x)), 12)), 0, 4, 0, 0)); re.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(re, 2); g.Children.Add(re);
        Button b = null; b = Ui.Knopf(g, () => { songBlock = block; songLage = dieseRolle != null && dieseRolle.IsAncestorOf(b) ? LageIn(dieseRolle, b) : double.NaN; wahl(x); }); b.Width = 306; b.Height = 70; b.Margin = new Thickness(0, 0, 10, 10); b.Padding = new Thickness(14, 8, 12, 8); b.Tag = new CornerRadius(18); b.Background = F.Flaeche; b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        var voll = Path.GetFullPath(x); if (voll == songDort) { b.BorderThickness = new Thickness(2); b.BorderBrush = dortRand; } songKarten[block + "|" + voll] = b;
        b.DataContext = new LiedGriff { Datei = x, HerzDrehen = herz.Klick, Oeffnen = wie => { if (wie != null) modus = wie; b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); if (wie == "hoeren" && lied != null && !laeuft) Start(); } }; return b; }
}
}
