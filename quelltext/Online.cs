// Der Knopf „Mehr“ oben rechts: Songs der anderen, Konto, Problem melden, ein Kaffee. Im Browser und unter Windows dieselbe Seite, nur der Weg dahinter ist ein anderer (Online: netz/bruecke/NetzOnline.cs und OnlineWindows.cs)
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    Button onlineKnopf, vollKnopf, meldeKnopf;
    // „Problem melden“ steht unten rechts, so lang wie der Platz es erlaubt. Spielt gerade ein Lied, ist die Leiste weg, dann steht das Zeichen oben. Es steht auch unter dem Fragezeichen und hinter der Person
    Button meldeUnten; FrameworkElement fussRechts; bool fussVoll; bool MeldenOben { get { return Online.MeldenDa && fuss != null && (fuss.Visibility != Visibility.Visible || fussVoll); } }
    Button MeldeUnten() { meldeUnten = Ui.Knopf("st-melden", "Problem melden", () => Online.Melden(this)); meldeUnten.Height = 38; meldeUnten.Background = F.Flaeche; meldeUnten.Margin = new Thickness(20, 0, 0, 0); meldeUnten.ToolTip = Ui.Text("Problem melden", 13, F.Dunkel); return meldeUnten; }
    // Auf der Startseite steht Onno unten rechts in der Ecke. Damit er nicht davorsteht, rückt dort alles um seine Breite nach links. Reicht der Platz dafür nicht (kleines Handy), steht das Zeichen auch dort oben
    double OnnoEcke { get { return tab == "Instrumente" && onno != null && OnnoArt != 2 ? 172 * (ActualHeight < 720 ? .68 : ActualHeight < 900 ? .82 : 1) - 24 : 0; } }
    void FussPassen() {
        fussVoll = false; if (meldeUnten == null || ActualWidth < 10) return; meldeUnten.Visibility = Online.MeldenDa ? Visibility.Visible : Visibility.Collapsed; if (!Online.MeldenDa) { fussRechts.Margin = new Thickness(0); return; } Func<UIElement, double> breit = x => { if (x.Visibility != Visibility.Visible) return 0; MassNeu(x); x.Measure(new Size(9999, 99)); return x.DesiredSize.Width; };
        double e = OnnoEcke; foreach (var w in new[] { "Problem melden", "Problem?", null }) { fussRechts.Margin = new Thickness(0, 0, e, 0); Ui.Beschrifte(meldeUnten, "st-melden", w); meldeUnten.Width = w == null ? 38 : double.NaN; meldeUnten.Padding = w == null ? new Thickness(0) : new Thickness(13, 0, 15, 0); if (breit(loopLeiste) + breit(studioLeiste) + breit(fussRechts) + 48 + (e > 0 && w == null ? 8 : 90) /* der gespielte Ton in der Mitte */ <= ActualWidth) return; }
        if (e > 0) { fussVoll = true; fussRechts.Margin = new Thickness(0); meldeUnten.Visibility = Visibility.Collapsed; } }
    UIElement OnlineKnoepfe() {
        onlineKnopf = Ui.Knopf("st-person", null, ZeigeOnline); onlineKnopf.Width = onlineKnopf.Height = 38; onlineKnopf.Background = F.Flaeche; onlineKnopf.Margin = new Thickness(14, 0, -8, 0); onlineKnopf.ToolTip = Ui.Text("Songs der anderen, Konto, Problem melden", 13, F.Dunkel);
        meldeKnopf = Ui.Knopf("st-melden", null, () => Online.Melden(this)); meldeKnopf.Width = meldeKnopf.Height = 38; meldeKnopf.Background = F.Flaeche; meldeKnopf.Margin = new Thickness(14, 0, -8, 0); meldeKnopf.ToolTip = Ui.Text("Problem melden", 13, F.Dunkel); meldeKnopf.Visibility = Visibility.Collapsed;
        if (!Online.MitVollbild) return Ui.Reihe(meldeKnopf, TourKnopf(), WerKnopf(), onlineKnopf); vollKnopf = Ui.Knopf("st-voll", null, () => Online.Vollbild(!Online.IstVoll)); vollKnopf.Width = vollKnopf.Height = 38; vollKnopf.Background = F.Flaeche; vollKnopf.Margin = new Thickness(14, 0, -8, 0); VollbildNeu(); return Ui.Reihe(meldeKnopf, TourKnopf(), vollKnopf, WerKnopf(), onlineKnopf); }
    internal void VollbildNeu() { if (vollKnopf == null) return; Ui.Beschrifte(vollKnopf, Online.IstVoll ? "st-klein" : "st-voll", null); vollKnopf.ToolTip = Ui.Text(Online.IstVoll ? "Vollbild verlassen (F11)" : "Vollbild (F11)", 13, F.Dunkel); }
    internal void ZeigeOnline() {
        bool eng = ActualHeight < 640; var s = Ui.Spalte(Ui.Rand(Ui.Fett("Mehr", 26), 0, 0, 44, eng ? 8 : 14));
        Action<string, string, string, Color, Action> k = (z, t, u, c, tu) => { var tx = Ui.Spalte(Ui.Fett(t, 19), Ui.Text(u, 15, F.Text2)); tx.Width = Math.Min(400, ActualWidth - 240); var r = Ui.Reihe(new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(15), Background = F.Pinsel(c), Child = Ui.Zeichen(z, 27, F.Dunkel) }, Ui.Rand(tx, 16, 0, 10, 0));
            var b = Ui.Knopf(r, () => { DeckeZu(); tu(); }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(12, eng ? 7 : 10, 12, eng ? 7 : 10); b.Margin = new Thickness(0, 0, 0, 8); b.Tag = new CornerRadius(18); s.Children.Add(b); };
        // Wer nicht angemeldet ist, sieht das Konto zuerst. Von allein fragt das Programm nie danach
        bool wege = true;
#if NETZ
        wege = Online.Wege;
#endif
        if (Online.Da && !Online.Angemeldet && wege) { var an = Ui.Knopf("st-person", "Anmelden", () => { DeckeZu(); Online.Konto(this); }, true); an.FontSize = 16; an.VerticalAlignment = VerticalAlignment.Center; an.Margin = new Thickness(14, 0, 0, 0); var satz = Ui.Text(Laden.Geld > 0 ? Spr.F("Freiwillig. Ein neues Konto übernimmt deinen Spielstand und deine {0} Kluntjes.", Laden.Geld) : Spr.T("Freiwillig. Alles geht auch ohne Konto."), 15, F.Text2); satz.TextWrapping = TextWrapping.Wrap;
            var reihe = new DockPanel(); DockPanel.SetDock(an, Dock.Right); reihe.Children.Add(an); reihe.Children.Add(Ui.Spalte(Ui.Fett("Spielstand mitnehmen", 19), satz)); s.Children.Add(new Border { Background = F.Hoch, CornerRadius = new CornerRadius(18), Padding = new Thickness(18, eng ? 9 : 14, 14, eng ? 9 : 14), Margin = new Thickness(0, 0, 0, eng ? 8 : 12), Child = reihe }); }
        if (Online.Da && Online.Angemeldet) k("st-person", "Dein Konto", "Dein Spielstand kommt auf jedes Gerät mit", F.C("#5CC8D7"), () => Online.Konto(this));
        k("st-person", "Wer spielt?", "Jeder bekommt einen eigenen Spielstand", F.C("#8FD6A0"), ZeigeWer);
        if (Online.Da) k("ph-music-notes-fill", "Songs der anderen", "Anhören, Sterne geben, selbst einen zeigen", cGruen, () => Online.Board(this));
        if (Online.MeldenDa) k("st-melden", "Problem melden", "Etwas klemmt? Zwei Sätze reichen", cRosa, () => Online.Melden(this));
        var tasse = Kaufinfo.Kasse; if (tasse != "") k("ph-coffee-fill", "Onno einen Tee ausgeben", "Freiwillig. Dort steht auch, was Onno kostet und wie voll die Teekasse ist", cGelb, () => EwOeffne(tasse));
        if (Online.Andere != "") k(Online.AndereBild, Online.AndereName, Online.AndereSatz, F.C("#B79CFF"), () => EwOeffne(Online.Andere));
#if NETZ
        if (Online.App) k("ph-book-open-text-fill", "Datenschutz und Kontakt", "Regeln, Impressum und an wen du schreiben kannst", F.C("#B79CFF"), () => Online.Rechtliches());
#endif
        var na = new CheckBox { Content = Spr.T("Notennamen auf den Tasten"), IsChecked = tasten.Namen, FontSize = 15, Margin = new Thickness(6, eng ? 4 : 8, 0, 0) }; na.Click += (o, e) => SetzeNamen(na.IsChecked == true); s.Children.Add(na);
        Decke(s, 620); }
    // Den Song aus dem Studio aufs Board
    void SongZeigen() { SongZeigen(false); } void SongZeigen(bool gefragt) { if (studio == null || studio.Bausteine.Count == 0) { Hinweis("ph-music-notes-fill", "Leg erst einen Baustein auf eine Spur.", cGelb); return; } Action<string> hin = t => Online.Zeigen(this, t, studio.Name); if (gefragt) { studio.Halt(); hin(studio.TeilbareFassung().Text); } else Hinaus(hin); }
    // Ein Song vom Board: als Kopie ins Studio. Der eigene kommt vorher unter „Deine Songs“
    internal void SongVomBoard(string titel, string text) {
        DeckeZu(); if (tab != "Studio") Wechsle("Studio"); try { studio.Halt(); if (!SongSicher()) return; studio.Merke(); studio.Lies(text, true, true); studioDatei = null; studio.Name = EigeneKlaenge.Sauber(titel); studio.Anfang = 0; studio.SetzeBereich(-1, -1); unberuehrt = studio.Text(); if (kasten == "spur") kasten = "fertig"; strahl.SpurWahl = -1; strahl.Gewaehlt = null; BlockZeigen(null); StudioLinksZeigen(); StudioNeu(); strahl.Passe(); FehlendesMelden(); }
        catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Der Song ließ sich nicht öffnen. {0}", e.Message), cRot); } }
    // Nur anhören, ohne das Studio anzufassen. stand bekommt die Sekunden, am Ende einmal -1
    Studio hoerSong; DispatcherTimer hoerWerk; internal void HoerZu() { if (hoerWerk != null) hoerWerk.Stop(); hoerWerk = null; if (hoerSong != null) { hoerSong.Halt(); hoerSong.Dispose(); hoerSong = null; } }
    internal void Hoere(string text, Action<double> stand) {
        HoerZu(); if (studio != null) studio.Halt(); loop.Halt(); StudioPakete.Alle(instrumente); var s = hoerSong = new Studio(klang) { Such = StudioSuch }; try { s.Lies(text, true); } catch (Exception) { HoerZu(); stand(-1); return; } s.Kreis = false; s.Los(); s.Spiele(); var u = hoerWerk = new DispatcherTimer { Interval = TimeSpan.FromSeconds(.2) };
        u.Tick += (o, e) => { if (hoerSong != s) { u.Stop(); return; } if (!s.Spielt) { HoerZu(); stand(-1); return; } if (!s.Wartet) stand(s.Pos * 60 / s.Bpm); }; u.Start(); }
}
}
