// „Wer spielt?“: die Auswahl beim Start (nur bei mehreren Spielständen), der Wechsel unter dem Fragezeichen und der Überblick für Eltern
// auf der Seite „Für Erwachsene“. Wo die Spielstände liegen und wem was gehört, steht in Profile.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Onno im Passbildformat: ein Hut und eine Farbe dahinter. Der Hut hier hat nichts damit zu tun, was Onno im Programm trägt
class ProfilBild : FrameworkElement {
    public static readonly string[] Huete = { "Mütze", "Rote Mütze", "Südwester", "Kopfhörer", "Sonnenbrille", "Blumenkranz", "Hexenhut", "Krone" };
    public static readonly Color[] Farben = { F.C("#5CC8D7"), F.C("#FFC857"), F.C("#F2708A"), F.C("#7DD181"), F.C("#B79CF2"), F.C("#FF7A59") };
    public static readonly string[] Farbnamen = { "Türkis", "Gelb", "Rosa", "Grün", "Lila", "Orange" };
    readonly Vogel v; readonly Color farbe; public ProfilBild(double gr, string hut, int farbe) { Width = Height = gr; this.farbe = Farben[farbe]; IsHitTestVisible = false; v = new Vogel { Hut = hut, Versteckt = false }; v.Spiele("steh"); for (int i = 0; i < 60; i++) v.Schritt(.016); }
    protected override void OnRender(DrawingContext d) {
        double g = Width, k = g / 158; var form = new RectangleGeometry(new Rect(0, 0, g, g), g * .26, g * .26); d.DrawGeometry(F.Verlauf(F.Misch(farbe, Colors.White, .22), F.Misch(farbe, F.cNacht, .22), 90), null, form); d.PushClip(form); v.Male(d, g + 92 * k, g / 2 - (v[R.X] + 13) * k, k); d.Pop(); }
}

// Die Karten der Startseite. Pfeiltasten und Eingabe gehen auch
class WerKarten : Grid {
    readonly List<Button> knoepfe = new List<Button>(); readonly List<Spielstand> alle; readonly Action<Spielstand> wahl; int vorn; bool gewaehlt; readonly TextBlock unten;
    public WerKarten(List<Spielstand> alle, string zuletzt, Action<Spielstand> wahl) {
        this.alle = alle; this.wahl = wahl; vorn = Math.Max(0, alle.FindIndex(x => x.Kennung == zuletzt)); Background = F.Verlauf(F.cNacht, F.C("#101C2C"), 90);
        var g = new UniformGrid { Columns = alle.Count <= 4 ? alle.Count : (alle.Count + 1) / 2, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var x in alle) { var s = x; var b = Ui.Knopf(Fenster.WerKarte(s, 132, 18), () => Nimm(s)); b.Tag = new CornerRadius(28); b.Padding = new Thickness(20, 20, 20, 16); b.Margin = new Thickness(10); b.Background = F.Flaeche; b.BorderThickness = new Thickness(3); knoepfe.Add(b); g.Children.Add(b); }
        var titel = Ui.Fett("Wer spielt?", 40); titel.HorizontalAlignment = HorizontalAlignment.Center; unten = Ui.Text("", 16, F.Text2); unten.HorizontalAlignment = HorizontalAlignment.Center; unten.MinHeight = 24;
        Children.Add(new Viewbox { StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(24), Child = Ui.Spalte(titel, Ui.Rand(g, 0, 22, 0, 14), unten) }); Male(); }
    void Male() { for (int i = 0; i < knoepfe.Count; i++) knoepfe[i].BorderBrush = i == vorn ? F.Text2 : Brushes.Transparent; }
    void Nimm(Spielstand s) { if (gewaehlt) return; gewaehlt = true; vorn = alle.IndexOf(s); Male(); unten.Text = Spr.F("Moin, {0}! Einen Moment.", s.Anzeige); wahl(s); }
    public bool Taste(Key k) { int n = alle.Count; if (gewaehlt) return true; if (k == Key.Left || k == Key.Up) vorn = (vorn + n - 1) % n; else if (k == Key.Right || k == Key.Down || k == Key.Tab) vorn = (vorn + 1) % n; else if (k == Key.Enter || k == Key.Space) { Nimm(alle[vorn]); return true; } else return false; Male(); return true; }
}

// Steht vor dem Hauptfenster. Erst nach der Wahl wird überhaupt ein Spielstand geöffnet
class WerSpielt : Window {
    public static bool Offen; // solange niemand gewählt hat, darf niemand Stand anfassen, sonst läge der falsche offen
    public WerSpielt(Func<Window> haupt) {
        Offen = true; Title = Person.Programm; Width = 1280; Height = 860; MinWidth = 640; MinHeight = 420; WindowState = WindowState.Maximized; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = F.Nacht; FontFamily = F.Schrift; FontSize = 16; Foreground = F.Text; UseLayoutRounding = true; Resources = Ui.Stile; Icon = Ui.Logo(64);
        WerKarten k = null; k = new WerKarten(Profile.Ort.Alle(), Profile.Ort.Aktiv().Kennung, s => Dispatcher.BeginInvoke(new Action(() => { Profile.Waehle(s); Offen = false; Window f; try { f = haupt(); } catch (Exception e) { Program.NichtGestartet(e); Application.Current.Shutdown(1); return; } /* nicht noch einmal wählen lassen: Der Spielstand ist schon offen, alles Weitere landete beim Falschen */ f.ContentRendered += (o, e) => Close(); f.Show(); Application.Current.MainWindow = f; }), DispatcherPriority.ContextIdle)); // erst nach dem nächsten Bild, sonst sähe man das „Einen Moment“ nie
        Closed += (s, e) => { if (Offen) Aktuell.Ungezaehlt(AppDomain.CurrentDomain.BaseDirectory); }; Content = k; PreviewKeyDown += (s, e) => { if (k.Taste(e.Key)) e.Handled = true; }; }
}

partial class Fenster {
    public static FrameworkElement WerKarte(Spielstand s, double gr, double schrift) { var n = Ui.Fett(s.Anzeige, schrift); n.HorizontalAlignment = HorizontalAlignment.Center; n.TextAlignment = TextAlignment.Center; n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; n.MaxWidth = gr + 26; var p = Ui.Spalte(new ProfilBild(gr, s.Hut, s.Farbe), Ui.Rand(n, 0, 10, 0, 0)); p.Width = gr + 26; return p; }

    // ---------- Zugang: unter dem Fragezeichen, und bei mehreren Spielständen das eigene Bild oben rechts ----------
    Button werKnopf; Button WerKnopf() { werKnopf = Ui.Knopf(null, ZeigeWer); werKnopf.Width = werKnopf.Height = 38; werKnopf.Padding = new Thickness(0); werKnopf.Background = Brushes.Transparent; werKnopf.Margin = new Thickness(14, 0, -8, 0); werKnopf.Visibility = Visibility.Collapsed; WerKnopfNeu(); return werKnopf; }
    bool werMehrere; void WerKnopfNeu() { werMehrere = Profile.Mehrere; if (!werMehrere) return; var s = Profile.Jetzt; werKnopf.Content = new ProfilBild(38, s.Hut, s.Farbe); werKnopf.ToolTip = Ui.Text(Spr.F("{0} spielt. Klick zum Wechseln.", s.Anzeige), 13, F.Dunkel); }
    void WerKnopfZeigen() { werKnopf.Visibility = werMehrere && ActualWidth >= 1200 ? Visibility.Visible : Visibility.Collapsed; }
    FrameworkElement WerLink() { var b = Ui.Knopf("Wer spielt?", ZeigeWer); b.FontSize = 15; b.Margin = new Thickness(0, 12, 8, 0); return b; }

    // ---------- Seite „Wer spielt?“ ----------
    void ZeigeWer() {
        if (stube != null) { stube.Still(); stube = null; } stimmFolge.Clear(); var alle = Profile.Ort.Alle(); var jetzt = Profile.Jetzt.Kennung; var karten = new WrapPanel { Margin = new Thickness(-6, 0, -6, 0) };
        foreach (var x in alle) { var s = x; bool dran = s.Kennung == jetzt; var k = WerKarte(s, 92, 16); ((StackPanel)k).Children.Add(InDieMitte(Ui.Text(dran ? "spielt gerade" : "", 13, F.Text2))); var b = Ui.Knopf(k, () => ProfilWechsel(s)); b.Tag = new CornerRadius(22); b.Padding = new Thickness(14, 14, 14, 10); b.Margin = new Thickness(6); b.BorderThickness = new Thickness(2); b.BorderBrush = dran ? F.Text2 : Brushes.Transparent; karten.Children.Add(b); }
        var neu = alle.Count < Profilordner.Hoechstens ? Ui.Knopf("ph-plus-bold", "Neuer Spielstand", () => ZeigeProfil(null), alle.Count == 1) : null; var um = Ui.Knopf("Name und Bild ändern", () => ZeigeProfil(Profile.Jetzt)); var r = new WrapPanel { Margin = new Thickness(0, 16, 0, 0) }; foreach (var b in new[] { neu, um }) if (b != null) { b.FontSize = 15; b.Margin = new Thickness(0, 0, 8, 8); r.Children.Add(b); }
        Decke(Ui.Spalte(Ui.Rand(Ui.Fett("Wer spielt?", 28), 0, 0, 44, 4), Ui.Rand(Ui.Text(alle.Count == 1 ? "Spielt hier noch jemand? Dann bekommt jeder einen eigenen Spielstand, mit eigenen Sternen, Kluntjes, Zimmern und Songs." : "Klick auf dein Bild. Jeder hat eigene Sterne, Kluntjes, Zimmer und Songs. Beim Wechseln startet das Programm kurz neu.", 16, F.Text2), 0, 0, 0, 14), karten, r), 560); }
    static FrameworkElement InDieMitte(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; return t; }

    // Erst sichern, dann schließen, dann umstellen. Umgestellt wird in Profile.Nochmal, wenn dieses Fenster ganz zu ist
    void ProfilWechsel(Spielstand s) {
        if (s.Kennung == Profile.Jetzt.Kennung) { DeckeZu(); return; } Uebezeit.Ablegen(); EinstellungenMerken(); Stand.Sichern();
        if (!Stand.Gesichert) { Hinweis("ph-floppy-disk-bold", "Der Spielstand lässt sich gerade nicht sichern. Versuch es gleich noch einmal.", cRot); return; }
        Profile.Ziel = s; if (Program.Test) return; neuStart = true; Close(); if (IsVisible) { neuStart = false; Profile.Ziel = null; } } // bleibt offen, solange noch eine Musikdatei geschrieben wird

    // ---------- Anlegen und ändern ----------
    TextBox ProfilFeld(string vor) { return new TextBox { Text = vor, FontSize = 19, MaxLength = Profilordner.Namenslaenge, Padding = new Thickness(14, 10, 14, 10), Background = Brushes.Transparent, Foreground = F.Text, CaretBrush = F.Text, BorderThickness = new Thickness(0) }; }
    TextBox profilName, profilErster; string profilHut; int profilFarbe;
    void ZeigeProfil(Spielstand s) {
        var alle = Profile.Ort.Alle(); bool neu = s == null; profilHut = neu ? ProfilBild.Huete.FirstOrDefault(h => alle.All(x => x.Hut != h)) ?? "Mütze" : s.Hut; profilFarbe = neu ? Enumerable.Range(0, ProfilBild.Farben.Length).FirstOrDefault(n => alle.All(x => x.Farbe != n)) : s.Farbe;
        profilName = ProfilFeld(neu ? "" : s.Name); profilErster = neu && alle.Count == 1 && alle[0].Name == "" ? ProfilFeld("") : null; Func<TextBox, Border> kasten = f => new Border { Child = f, Background = F.Hoch, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 6, 0, 14) };
        var gross = new ContentControl { VerticalAlignment = VerticalAlignment.Top, Focusable = false }; var huete = new WrapPanel { Margin = new Thickness(-3, 0, -3, 8) }; var farben = new WrapPanel { Margin = new Thickness(-3, 0, -3, 0) }; Action male = null;
        male = () => { gross.Content = new ProfilBild(136, profilHut, profilFarbe); huete.Children.Clear(); farben.Children.Clear();
            foreach (var h in ProfilBild.Huete) { var n = h; var b = Ui.Knopf(new ProfilBild(40, n, profilFarbe), () => { profilHut = n; male(); }); b.Padding = new Thickness(3); b.Margin = new Thickness(3); b.Tag = new CornerRadius(15); b.Background = Brushes.Transparent; b.BorderThickness = new Thickness(2.5); b.BorderBrush = n == profilHut ? F.Text : Brushes.Transparent; b.ToolTip = Tipp(n); huete.Children.Add(b); }
            for (int i = 0; i < ProfilBild.Farben.Length; i++) { int n = i; var b = Ui.Knopf(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = F.Pinsel(ProfilBild.Farben[n]) }, () => { profilFarbe = n; male(); }); b.Padding = new Thickness(3); b.Margin = new Thickness(3); b.Tag = new CornerRadius(21); b.Background = Brushes.Transparent; b.BorderThickness = new Thickness(2.5); b.BorderBrush = n == profilFarbe ? F.Text : Brushes.Transparent; b.ToolTip = Tipp(ProfilBild.Farbnamen[n]); farben.Children.Add(b); } }; male();
        Action los = () => ProfilFertig(s); foreach (var f in new[] { profilName, profilErster }) if (f != null) f.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; los(); } }; var ja = Ui.Knopf(neu ? "Anlegen" : "Speichern", los, true); ja.FontSize = 16; ja.Margin = new Thickness(0, 0, 8, 0); var nein = Ui.Knopf("Abbrechen", ZeigeWer); nein.FontSize = 16;
        var rechts = Ui.Spalte(Ui.Text("Wie heißt du?", 15, F.Text2), kasten(profilName), profilErster == null ? null : Ui.Text("Und wem gehört der Spielstand, der schon da ist?", 15, F.Text2), profilErster == null ? null : kasten(profilErster), huete, farben); var g = new DockPanel(); DockPanel.SetDock(gross, Dock.Left); gross.Margin = new Thickness(0, 4, 24, 0); g.Children.Add(gross); g.Children.Add(rechts);
        Decke(Ui.Spalte(Ui.Rand(Ui.Fett(neu ? "Neuer Spielstand" : "Name und Bild ändern", 28), 0, 0, 44, 14), g, Ui.Rand(Ui.Reihe(ja, nein), 0, 20, 0, 0)), 680); profilName.Focus(); profilName.SelectAll(); }
    void ProfilFertig(Spielstand s) {
        try {
            if (s == null) { if (profilErster != null) { var e = Profile.Ort.Alle()[0]; e.Name = Profilordner.Sauber(profilErster.Text); Profile.Ort.Beschrifte(e); } var n = Profile.Ort.Anlegen(profilName.Text, profilFarbe, profilHut); if (n != null) { Stand.Teile(); if (Spielzeit.Grenze != 0) Spielzeit.Stelle(n.Kennung, Spielzeit.Grenze); /* sonst wäre ein neuer Spielstand der Weg um die Grenze herum */ } }
            else { s.Name = Profilordner.Sauber(profilName.Text); s.Hut = profilHut; s.Farbe = profilFarbe; Profile.Ort.Beschrifte(s); }
        } catch (IOException) { Hinweis("ph-floppy-disk-bold", "Das ließ sich nicht speichern. Ist die Festplatte voll?", cRot); return; } catch (UnauthorizedAccessException) { Hinweis("ph-floppy-disk-bold", "Das ließ sich nicht speichern. Ist die Festplatte voll?", cRot); return; }
        Profile.Neu(); WerKnopfNeu(); KopfPassen(); ZeigeWer(); }

    // ---------- Überblick für Eltern ----------
    static string ewWer; bool ewFrageWeg, ewAlleLieder; Border ewUeberblick;
    UIElement EwUeberblick() { ewFrageWeg = ewAlleLieder = false; ewWer = Profile.Jetzt.Kennung; ewUeberblick = EwTeil("Überblick"); EwUeberblickNeu(); return ewUeberblick; }
    void EwUeberblickNeu() {
        var s = (StackPanel)ewUeberblick.Child; s.Children.RemoveRange(1, s.Children.Count - 1); var alle = Profile.Ort.Alle(); var p = alle.FirstOrDefault(x => x.Kennung == ewWer) ?? alle.First(x => x.Kennung == Profile.Jetzt.Kennung); bool offen = p.Kennung == Profile.Jetzt.Kennung;
        if (alle.Count > 1) { var w = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) }; foreach (var x in alle) { var k = x; bool ja = k == p; var n = Ui.Fett(k.Anzeige, 15, ja ? F.Dunkel : F.Text); var b = Ui.Knopf(Ui.Reihe(new ProfilBild(30, k.Hut, k.Farbe), Ui.Rand(n, 9, 0, 4, 0)), () => { ewWer = k.Kennung; ewFrageWeg = ewAlleLieder = false; EwUeberblickNeu(); }); b.Padding = new Thickness(6, 5, 10, 5); b.Margin = new Thickness(0, 0, 8, 8); b.Tag = new CornerRadius(14); b.Background = ja ? F.Text : F.Flaeche; w.Children.Add(b); } s.Children.Add(w); }
        if (offen) Uebezeit.Ablegen(); var u = new Ueberblick(offen ? Stand.Alle("") : new Standdatei(p.Datei, true).W, DateTime.Now);
        s.Children.Add(Ui.Rand(Ui.Fett("Minuten am Klavier, die letzten 14 Tage", 15), 0, 6, 0, 8)); s.Children.Add(EwTage(u)); int tage = u.Sekunden.Count(x => x > 0);
        s.Children.Add(Ui.Rand(EwText(Spr.Roh((tage == 0 ? Spr.T("In dieser Zeit wurde noch nichts gemessen.") : Spr.N(tage, "Zusammen {1} an {0} Tag.", "Zusammen {1} an {0} Tagen.", EwDauer(u.Sekunden.Sum()))) + " " + Spr.T("Gezählt wird, solange wirklich gespielt wird, in Liedern, Übungen und frei. Längere Pausen und die Spielekiste zählen nicht mit."))), 0, 8, 0, 4));
        if (Enumerable.Range(0, Ueberblick.Tage).Any(u.OhneZeit)) s.Children.Add(EwText("Ein Punkt heißt: An dem Tag wurde geübt, die Dauer wurde aber nicht gemessen."));
        s.Children.Add(EwZahl("ph-fire-fill", "Serie", u.Serie.Gesamt == 0 ? Spr.T("Noch kein Übungstag.") : Spr.N(u.Serie.Tage, "{0} Tag in Folge", "{0} Tage in Folge") + ", " + Spr.F("längste Serie {0}, geübt an insgesamt {1}", Spr.N(u.Serie.Rekord, "{0} Tag", "{0} Tage"), Spr.N(u.Serie.Gesamt, "{0} Tag", "{0} Tagen"))));
        var weit = lektionen.LastOrDefault(l => u.Lektionen.Contains(l.Id)); int fertig_ = lektionen.Count(l => u.Lektionen.Contains(l.Id)); s.Children.Add(EwZahl("ph-graduation-cap-fill", "Lektionen", Spr.F("{0} von {1} geschafft", fertig_, lektionen.Length) + (weit == null ? "" : ", " + Spr.F("am weitesten vorn: „{0}“", Spr.T(weit.Titel)))));
        s.Children.Add(EwZahl("ph-music-notes-fill", "Lieder", u.Lieder.Count == 0 ? Spr.T("Noch kein Lied bis zum Ende gespielt.") : Spr.N(u.Lieder.Count, "{0} Lied bis zum Ende gespielt", "{0} Lieder bis zum Ende gespielt") + ". " + Spr.T("Hier steht jeweils das beste Ergebnis, zuletzt Geübtes zuerst.")));
        int zeigen = ewAlleLieder ? u.Lieder.Count : 8; foreach (var l in u.Lieder.Take(zeigen)) s.Children.Add(EwLied(l)); if (u.Lieder.Count > zeigen) { var m = Ui.Knopf(Spr.F("Alle {0} Lieder zeigen", u.Lieder.Count), () => { ewAlleLieder = true; EwUeberblickNeu(); }); s.Children.Add(Ui.Rand(EwKnoepfe(m), 34, 6, 0, 0)); }
        if (Ding.Such("spielautomat") != null) foreach (var x in EwSpielzeit(p)) s.Children.Add(x);
#if !NETZ
        if (Online.Angemeldet) s.Children.Add(Ui.Rand(EwText("Das alles liegt auf diesem Computer und, weil hier jemand angemeldet ist, im Konto. Sonst sieht es niemand."), 0, 14, 0, 4)); else
#endif
        s.Children.Add(Ui.Rand(EwText("Das alles bleibt auf diesem Computer. Nichts davon wird verschickt."), 0, 14, 0, 4));
        var wer = Ui.Knopf(alle.Count > 1 ? "Spielstände anlegen und umbenennen" : "Spielstand für ein weiteres Kind", ZeigeWer); if (alle.Count < 2) { s.Children.Add(EwText("Löschen lässt sich ein Spielstand, sobald es einen zweiten gibt.")); s.Children.Add(EwKnoepfe(wer)); return; }
        if (offen) { s.Children.Add(EwText(Spr.F("„{0}“ ist gerade offen. Löschen geht erst, wenn jemand anderes spielt.", p.Anzeige))); s.Children.Add(EwKnoepfe(wer)); return; }
        if (!ewFrageWeg) { s.Children.Add(EwKnoepfe(wer, Ui.Knopf("ph-trash-bold", "Spielstand löschen", () => { ewFrageWeg = true; EwUeberblickNeu(); ewUeberblick.UpdateLayout(); ((FrameworkElement)s.Children[s.Children.Count - 1]).BringIntoView(); }))); return; }
        var ja_ = Ui.Knopf("ph-trash-bold", "In den Papierkorb", () => EwProfilWeg(p)); ja_.Foreground = F.Dunkel; var nein = Ui.Knopf("Behalten", () => { ewFrageWeg = false; EwUeberblickNeu(); }); var knoepfe = EwKnoepfe(nein, ja_); nein.Background = F.Hoch; ja_.Background = F.Falsch;
        s.Children.Add(new Border { Background = F.Flaeche, CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 4, 0, 0), Child = Ui.Spalte(Ui.Fett(Spr.F("„{0}“ wirklich löschen?", p.Anzeige), 17), Ui.Rand(EwText("Sterne, Lektionen, Kluntjes, Zimmer, Loops, Songs und aufgenommene Klänge kommen in den Papierkorb von Windows. Von dort lassen sie sich zurückholen, bis er geleert wird."), 0, 4, 0, 8), knoepfe) }); }
    public static Action<string> ProfilKorb = Profilordner.Papierkorb; // der Selbsttest nimmt einen eigenen
    void EwProfilWeg(Spielstand p) {
        bool weg = p.Kennung != Profile.Jetzt.Kennung && Profile.Ort.Loesche(p, ProfilKorb); Profile.Neu(); WerKnopfNeu(); KopfPassen(); ewFrageWeg = false; if (weg) ewWer = Profile.Jetzt.Kennung; EwUeberblickNeu(); ewUeberblick.BringIntoView();
        if (weg) Hinweis("ph-trash-bold", Spr.F("„{0}“ liegt im Papierkorb von Windows.", p.Anzeige), cGelb); else Hinweis("ph-x-bold", "Das Löschen hat nicht geklappt. Es ist noch alles da.", cRot); }

    static string EwDauer(int sek) { int m = Ueberblick.Minuten(sek); return m < 60 ? Spr.N(m, "{0} Minute", "{0} Minuten") : m % 60 == 0 ? Spr.N(m / 60, "{0} Stunde", "{0} Stunden") : Spr.F("{0} Std. {1} Min.", m / 60, m % 60); }
    static UIElement EwZahl(string symbol, string was, string wie) { var z = new DockPanel { Margin = new Thickness(0, 10, 0, 2) }; var bild = Ui.Zeichen(symbol, 20, F.Sonne); bild.VerticalAlignment = VerticalAlignment.Top; bild.Margin = new Thickness(0, 1, 14, 0); DockPanel.SetDock(bild, Dock.Left); z.Children.Add(bild); z.Children.Add(Ui.Spalte(Ui.Fett(was, 15), Ui.Text(Spr.Roh(wie), 15, F.Text2))); return z; }
    static UIElement EwLied(Ueberblick.LiedStand l) {
        var eigen = Path.Combine("Lieder", "Eigene Songs", l.Datei); var n = Ui.Text(Liedname(File.Exists(eigen) ? eigen : l.Datei).Replace(" - ", " – "), 15); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; var z = new DockPanel { Margin = new Thickness(34, 5, 0, 0) };
        var wert = Ui.Text(l.Prozent == 0 ? "" : Spr.F(l.ImTakt ? "Mitspielen {0} %" : "Üben {0} %", l.Prozent), 14, F.Text2); wert.Width = 130; wert.TextAlignment = TextAlignment.Right; DockPanel.SetDock(wert, Dock.Right); z.Children.Add(wert); var st = Ui.Sterne(l.Sterne, 14); DockPanel.SetDock(st, Dock.Right); st.Margin = new Thickness(12, 0, 0, 0); z.Children.Add(st); z.Children.Add(n); return z; }
    // Ein Balken je Tag. Die Höhe misst sich nur an diesem Spielstand, mindestens aber an einer halben Stunde, damit fünf Minuten nicht wie ein Rekord aussehen
    static UIElement EwTage(Ueberblick u) {
        const double hoch = 76; var g = new UniformGrid { Rows = 1 }; int max = Math.Max(1800, u.Sekunden.Max()); for (int i = 0; i < Ueberblick.Tage; i++) { int sek = u.Sekunden[i]; bool heute = i == Ueberblick.Tage - 1; var s = new StackPanel();
            var zahl = InDieMitte(Ui.Text(sek > 0 ? Spr.Roh(Ueberblick.Minuten(sek).ToString()) : "", 13, F.Text)); var saeule = new Grid { Height = hoch + 20, Margin = new Thickness(3, 0, 3, 0) }; FrameworkElement oben = sek > 0 ? new Border { Height = Math.Max(4, hoch * sek / max), Background = F.Rechts, CornerRadius = new CornerRadius(4, 4, 0, 0) } : u.OhneZeit(i) ? new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = F.Rechts, Margin = new Thickness(0, 0, 0, 6) } : new Border { Height = 0 };
            saeule.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Children = { zahl, oben } }); s.Children.Add(saeule); s.Children.Add(new Border { Height = 2, Background = F.Linie }); s.Children.Add(Ui.Rand(InDieMitte(Ui.Text(Spr.Roh(u.Tag[i].ToString("ddd", Spr.Kultur).TrimEnd('.')), 12.5, heute ? F.Text : F.Text2)), 0, 5, 0, 0)); s.Children.Add(InDieMitte(Ui.Text(Spr.Roh(u.Tag[i].Day.ToString()), 12.5, heute ? F.Text : F.Text2))); g.Children.Add(s); }
        return g; }
}
}
