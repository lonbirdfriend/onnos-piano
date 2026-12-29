// Seite Instrumente: links groß das gewählte, rechts alle zum Anklicken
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
    readonly Dictionary<Instrument, Button> kacheln = new Dictionary<Instrument, Button>(); string filter = "Alle"; Rahmen held; ColumnDefinition heldSpalte; int wahlNr;
    static readonly Dictionary<string, string> kurz = new Dictionary<string, string> { { "Orgeln und Akkordeon", "Orgeln" }, { "Gitarren und Bass", "Gitarren" }, { "Geigen und Chor", "Geigen" }, { "Verrückt und elektronisch", "Verrückt" } };
    void ZeigeInstrumente() {
        var g = new Grid { Margin = new Thickness(24, 4, 12, 0) }; heldSpalte = new ColumnDefinition { Width = new GridLength(330) }; g.ColumnDefinitions.Add(heldSpalte); g.ColumnDefinitions.Add(new ColumnDefinition());
        held = new Rahmen { CornerRadius = new CornerRadius(26), Margin = new Thickness(0, 0, 24, 6), Padding = new Thickness(28) }; g.Children.Add(held);
        var r = new DockPanel(); Grid.SetColumn(r, 1); g.Children.Add(r); var chips = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) }; DockPanel.SetDock(chips, Dock.Top); r.Children.Add(chips);
        foreach (var x in new[] { "Alle" }.Concat(instrumente.Select(i => i.Gruppe).Distinct())) { var n = x; string t; var b = Ui.Knopf(kurz.TryGetValue(n, out t) ? t : n, () => { filter = n; ZeigeInstrumente(); }); b.FontSize = 14; b.Padding = new Thickness(13, 7, 13, 7); b.Margin = new Thickness(0, 0, 7, 7); if (n == filter) { b.Background = n == "Alle" ? F.Text : F.Pinsel(F.Gruppe(n)); b.Foreground = F.Dunkel; } else { b.Background = F.Flaeche; b.Foreground = F.Text2; } chips.Children.Add(b); }
        kacheln.Clear(); var s = new StackPanel { Margin = new Thickness(0, 0, 6, 12) };
        foreach (var gr in instrumente.Where(i => filter == "Alle" || i.Gruppe == filter).GroupBy(i => i.Gruppe)) {
            if (filter == "Alle") s.Children.Add(Ui.Rand(Ui.Fett(gr.Key, 15, F.Text2), 2, 10, 0, 8)); var w = new WrapPanel();
            foreach (var i in gr) { var x = i; var b = Ui.Knopf(null, () => Waehle(x, false)); b.Width = 134; b.Height = 124; b.Margin = new Thickness(0, 0, 10, 10); b.Padding = new Thickness(8, 14, 8, 10); b.Tag = new CornerRadius(18); b.VerticalContentAlignment = VerticalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; kacheln[i] = b; Male(i); w.Children.Add(b); } s.Children.Add(w); }
        r.Children.Add(Ui.Rollen(s)); Zeige(g); HeldZeigen(); Button da; if (kacheln.TryGetValue(aktuell, out da)) Dispatcher.BeginInvoke(new Action(() => da.BringIntoView()), DispatcherPriority.Loaded);
    }
    void Male(Instrument i) {
        Button b; if (!kacheln.TryGetValue(i, out b)) return; bool ja = i == aktuell; var c = F.Gruppe(i.Gruppe); var t = Ui.Text(i.Name, 14, ja ? F.Dunkel : F.Text); t.FontWeight = ja ? FontWeights.SemiBold : FontWeights.Medium; t.TextAlignment = TextAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; t.LineHeight = 16; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        var d = new Grid(); d.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) }); d.RowDefinitions.Add(new RowDefinition()); d.Children.Add(Ui.Zeichen(i.Symbol, 48, ja ? F.Dunkel : F.Pinsel(c))); Grid.SetRow(t, 1); t.Margin = new Thickness(0, 6, 0, 0); d.Children.Add(t); b.Content = d; b.Background = ja ? F.Verlauf(c, F.Misch(c, F.C("#FFFFFF"), .22), 60) : F.Flaeche;
    }
    double heldHoehe;
    void HeldZeigen() {
        if (held == null) return; bool platz = ActualHeight >= 640 && ActualWidth >= 1040 || !IsLoaded; heldSpalte.Width = new GridLength(platz ? 354 : 0); held.Visibility = platz ? Visibility.Visible : Visibility.Collapsed; var c = F.Gruppe(aktuell.Gruppe); held.Background = F.Verlauf(F.Misch(c, F.C("#FFFFFF"), .12), F.Misch(c, F.C("#3A1030"), .16), 70);
        double hoehe = heldHoehe = inhalt.ActualHeight; int lang = Spr.T(aktuell.Name).Length; var name = Ui.Fett(aktuell.Name, lang > 15 ? hoehe > 560 ? 28 : 22 : lang > 10 && hoehe <= 560 ? 26 : 32, F.Dunkel); name.LineHeight = name.FontSize * 1.08; var gr = Ui.Text(aktuell.Gruppe, 15, F.B("#E60B1420")); gr.FontWeight = FontWeights.Medium;
        Func<string, Action, Button> k = (z, a) => { var b = Ui.Knopf(z, null, a); b.Background = F.B("#260B1420"); b.Foreground = F.Dunkel; b.Width = b.Height = 46; b.Tag = new CornerRadius(23); b.Margin = new Thickness(0, 0, 8, 0); return b; };
        var u = Ui.Knopf("ph-shuffle-bold", "Überrasch mich", () => { Instrument n; do n = instrumente[zufall.Next(instrumente.Count)]; while (n == aktuell); Waehle(n, false); }); u.Background = F.Dunkel; u.Height = 46; u.Tag = new CornerRadius(23);
        bool gross = hoehe > 560; var kopf = Ui.Spalte(gr, Ui.Rand(name, 0, 2, 0, 0)); kopf.VerticalAlignment = VerticalAlignment.Center; kopf.MaxWidth = gross ? 280 : 210; var unten = Ui.Spalte(gross ? (UIElement)Ui.Rand(kopf, 0, 0, 0, 16) : Ui.Rand(Ui.Reihe(Ui.Zeichen(aktuell.Symbol, 54, F.Dunkel), Ui.Rand(kopf, 14, 0, 0, 0)), 0, 0, 0, 14), Ui.Reihe(k("ph-caret-left-bold", () => Nachbar(-1)), k("ph-caret-right-bold", () => Nachbar(1)), u)); if (hoehe > 470 && Geraet.A500) unten.Children.Add(Ui.Rand(Ui.Text("Am Keyboard: Drück PGM CHANGE und dreh dann am VALUE-Regler.", 14, F.B("#E60B1420")), 0, 16, 0, 0));
        var d = new DockPanel(); held.Padding = new Thickness(10); unten.Margin = new Thickness(18, 0, 14, 16); DockPanel.SetDock(unten, Dock.Bottom); d.Children.Add(unten); unten.Measure(new Size(278, 999)); double frei = Math.Max(120, hoehe - 6 - 20 - unten.DesiredSize.Height); var raum = RaumBild(310, Math.Min(248, frei - 14)); DockPanel.SetDock(raum, Dock.Top); d.Children.Add(raum); held.Deckt = raum;
        double rest = frei - raum.Height; d.Children.Add(rest > 130 ? Ui.Zeichen(aktuell.Symbol, Math.Min(200, rest - 50), F.Dunkel) : new Border()); held.Child = d;
    }
    void Nachbar(int d) { int i = instrumente.IndexOf(aktuell); Waehle(instrumente[(i + d + instrumente.Count) % instrumente.Count], true); }
    // Vom VALUE-Regler: Programmnummer 0-127. Hinter dem letzten Instrument geht es von vorn los.
    void WaehleNr(int n) { int z = instrumente.Count; Waehle(instrumente[(n % z + z) % z], true); }
    void Waehle(Instrument i, bool melden, bool geladen = false) { // geladen: der MIDI-Faden hat den Klang schon gewählt, der erste Ton klingt bereits
        // Mitten in einer Aufnahme bleibt es beim Instrument, sonst wäre sie aus Versehen vorbei
        if (loop.NimmtAuf && i != aktuell && !loop.Tausche(i)) { Hinweis("ph-record-fill", "Mach erst die Aufnahme fertig, dann kannst du das Instrument wechseln.", F.C("#FF5D6C")); return; }
        VerInstrument(i.Name);
        var alt = aktuell; aktuell = i; if (melden) OnnoInstrument(i.Name); int nr = ++wahlNr; tasten.Farbe = F.Gruppe(i.Gruppe); tasten.InvalidateVisual(); if (melden && tab != "Looper" && (tab != "Instrumente" || held == null || held.Visibility != Visibility.Visible)) Hinweis(i.Symbol, i.Name, F.Gruppe(i.Gruppe));
        if (tab == "Instrumente") { if (anfang == null && filter != "Alle" && i.Gruppe != filter) { filter = "Alle"; ZeigeInstrumente(); } else { Male(alt); Male(i); HeldZeigen(); Button b; if (melden && kacheln.TryGetValue(i, out b)) b.BringIntoView(); } } else if (tab == "Looper") DuSpielst();
        Task.Factory.StartNew(() => { lock (klang) if (nr == wahlNr) { if (!geladen) klang.Waehle(i); loop.Bereit(loop.Neu); } }).ContinueWith(t => { klangDa = true; if (t.IsFaulted) Hinweis("ph-x-bold", t.Exception.InnerException.Message, F.C("#FF5D6C"));
#if NETZ
            else if (!Program.Test && anfang == null && alt != null && alt != i) KlangKommt(i, nr); // beim Start ist es dasselbe wie vorher, das muss niemand gemeldet bekommen
#endif
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }
#if NETZ
    // Im Browser kommt jeder Klang erst aus dem Netz. Dauert das spürbar, steht es da, und auch, wenn er da ist
    System.Windows.Threading.DispatcherTimer klangUhr;
    void KlangKommt(Instrument i, int nr) {
        if (klangUhr != null) klangUhr.Stop(); int n = 0; var u = klangUhr = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        u.Tick += (s, e) => { if (nr != wahlNr) { u.Stop(); return; } if (klang.Da(0)) { u.Stop(); if (n > 0) Hinweis(i.Symbol, i.Name, F.Gruppe(i.Gruppe)); return; } if (n++ % 8 == 0) Hinweis(i.Symbol, Spr.F("{0} lädt noch einen Moment …", Spr.T(i.Name)), F.Gruppe(i.Gruppe)); if (n > 150) u.Stop(); }; u.Start(); }
#endif
}
}
