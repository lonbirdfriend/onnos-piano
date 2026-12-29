// Seite Looper und die kleine Loop-Leiste über der Klaviatur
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
    Button aufKlein, spielKlein, zurueckKlein, aufGross, spielGross, zurueckGross, allesWeg; TextBlock beatName, aufText, tempoText; LoopRing ringKlein, ringGross; StackPanel spurListe; Border duSpielst; Slider tempo; string spurBild = "", loopBild = "";
    readonly List<SpurBild> rollen = new List<SpurBild>(); readonly List<Button> beatKnoepfe = new List<Button>(); static readonly Brush rot = F.B("#FF5D6C");
    static string LoopOrdner { get { return loopTest ?? Profile.Eigen("Eigene Loops"); } }

    // ---------- Bedienung, gemeinsam für Maus, Leertaste und die Knöpfe am Keyboard ----------
    void LoopKnopf() {
        if (loop.NimmtAuf) { if (loop.Fertig()) { if (tab != "Looper") Hinweis("ph-repeat-bold", loop.Spuren.Count == 1 ? "Läuft im Kreis! Spiel jetzt etwas dazu." : Spr.F("Spur {0} ist drin.", loop.Spuren.Count), F.Gruppe(aktuell.Gruppe)); } else Hinweis("ph-record-fill", "Da war noch kein Ton. Drück noch einmal auf „Aufnehmen“ und spiel los.", F.C("#FFC857")); }
        else if (!loop.Aufnehmen(aktuell)) Hinweis("ph-repeat-bold", "Alle sechs Spuren sind voll. Lösch eine, dann geht es weiter.", F.C("#FFC857"));
        else { var s = loop.Neu; Task.Factory.StartNew(() => { lock (klang) loop.Bereit(s); }); if (tab == "Looper") HinweisWeg(); else Hinweis("ph-record-fill", loop.Wartet ? "Spiel los! Die Aufnahme beginnt mit deinem ersten Ton." : Spr.F("Spur {0} nimmt auf.", loop.Spuren.Count), F.C("#FF5D6C")); } LoopBild();
    }
    void StoppKnopf() { if (loop.NimmtAuf) LoopKnopf(); else if (lied != null) { VorspielAus(); VonVorn(); } else if (tab == "Studio") StudioSpiel(); else if (tab == "DJ-Set") DjSpiel(); else if (tab != "Instrumente" && tab != "Looper") return; else if (loop.Spielt || loop.Beat != null) { loop.Halt(); LoopBild(); } else LoopAbspielen(); }
    void LoopAbspielen() { if (lied != null) return; loop.Spiele(); LoopBild(); }
    void SpielKnopf() { if (loop.NimmtAuf) loop.Fertig(); if (loop.Spielt) loop.Halt(); else loop.Spiele(); LoopBild(); }
    void LoopZurueck() { if (loop.NimmtAuf) { loop.Zurueck(); Hinweis("ph-arrow-counter-clockwise-bold", "Aufnahme verworfen.", F.C("#FFC857")); LoopBild(); } else if (!loop.Leer) SpurWeg(loop.Spuren.Last()); }
    // Mehrere schnell hintereinander gelöschte Spuren kommen zusammen zurück
    Action merkzettel; int weggenommen; long wegZeit = -99999; Action Merkzettel() { long j = uhrwerk.ElapsedMilliseconds; if (merkzettel == null || j - wegZeit > 3000 || loop.NimmtAuf) { merkzettel = loop.Merkzettel(); weggenommen = 0; } wegZeit = j; weggenommen++; var m = merkzettel; return () => { if (loop.NimmtAuf) loop.Zurueck(); m(); merkzettel = null; }; }
    void SpurWeg(Spur s) { if (loop.IstNeu(s)) { LoopZurueck(); return; } if (!loop.Spuren.Contains(s)) return; var zurueck = Merkzettel(); loop.Loesche(s); LoopBild(); Hinweis("ph-trash-bold", weggenommen > 1 ? Spr.F("{0} Spuren sind gelöscht.", weggenommen) : Spr.F("Die Spur mit {0} ist gelöscht.", Anzeige.Von(s.Mit)), F.C("#FFC857"), "Zurückholen", () => { zurueck(); LoopBild(); }); }
    void AllesWeg() { if (loop.NimmtAuf) loop.Zurueck(); if (!loop.Leer) { var zurueck = Merkzettel(); loop.Leeren(); Hinweis("ph-trash-bold", "Der Loop ist gelöscht.", F.C("#FFC857"), "Zurückholen", () => { zurueck(); LoopBild(); }); } LoopBild(); }
    void SetzeBeat(string b) { loop.SetzeBeat(b); LoopBild(); }

    // ---------- Leiste über der Klaviatur ----------
    UIElement LoopLeiste() {
        aufKlein = Ui.Knopf("ph-record-fill", "Aufnehmen", LoopKnopf); aufKlein.Padding = new Thickness(14, 8, 16, 8); aufKlein.ToolTip = Ui.Text("Spiel etwas ein und drück noch einmal: Dann läuft es im Kreis. Geht auch mit der Leertaste.", 13, F.Dunkel); spielKlein = Ui.Knopf("ph-play-fill", null, SpielKnopf); zurueckKlein = Ui.Knopf("ph-arrow-counter-clockwise-bold", null, LoopZurueck); zurueckKlein.ToolTip = Ui.Text("Letzte Spur löschen", 13, F.Dunkel);
        ringKlein = new LoopRing(loop) { Width = 42, Height = 42, Loch = .2 }; var zumLooper = Ui.Knopf(ringKlein, () => Wechsle("Looper")); zumLooper.Padding = new Thickness(0); zumLooper.Background = Brushes.Transparent; zumLooper.Tag = new CornerRadius(21); zumLooper.ToolTip = Ui.Text("Zum Looper", 13, F.Dunkel);
        beatName = Ui.Text("Kein Beat", 14); beatName.Width = 74; beatName.TextAlignment = TextAlignment.Center; Func<string, int, Button> p = (z, d) => { var b = Ui.Knopf(z, null, () => { var l = new[] { (string)null }.Concat(Looper.Beats.Select(x => x.Key)).ToList(); int i = l.IndexOf(loop.Beat); SetzeBeat(l[(i + d + l.Count) % l.Count]); }); b.Width = b.Height = 32; b.Tag = new CornerRadius(10); return b; };
        return Ui.Reihe(zumLooper, Ui.Rand(aufKlein, 12, 0, 8, 0), spielKlein, Ui.Rand(zurueckKlein, 8, 0, 22, 0), Ui.Rand(Ui.Zeichen("ph-metronome-fill", 18, F.Text2), 0, 0, 8, 0), p("ph-caret-left-bold", -1), beatName, p("ph-caret-right-bold", 1));
    }

    // ---------- Seite ----------
    void ZeigeLooper() {
        spurBild = "?"; var g = new Grid { Margin = new Thickness(24, 4, 12, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(.8, GridUnitType.Star), MinWidth = 280, MaxWidth = 560 }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
        // links: der Kreis mit dem großen Aufnahmeknopf
        var links = new DockPanel { Margin = new Thickness(0, 0, 24, 6) }; spielGross = Ui.Knopf("ph-play-fill", "Abspielen", SpielKnopf); zurueckGross = Ui.Knopf("ph-arrow-counter-clockwise-bold", "Letzte Spur weg", LoopZurueck); var u = Ui.Reihe(spielGross, Ui.Rand(zurueckGross, 8, 0, 0, 0)); u.HorizontalAlignment = HorizontalAlignment.Center; u.Margin = new Thickness(0, 12, 0, 0); DockPanel.SetDock(u, Dock.Bottom); links.Children.Add(u);
        ringGross = new LoopRing(loop) { Loch = .4 }; aufText = Ui.Fett("Aufnehmen", 17, F.Dunkel); aufText.TextAlignment = TextAlignment.Center; aufGross = Ui.Knopf(null, LoopKnopf); aufGross.Padding = new Thickness(4); var kreis = new Grid(); kreis.Children.Add(ringGross); kreis.Children.Add(aufGross);
        kreis.SizeChanged += (s, e) => { double m = Math.Min(kreis.ActualWidth, kreis.ActualHeight); ringGross.Loch = m < 300 ? .5 : .4; ringGross.Width = ringGross.Height = Math.Max(10, m); aufGross.Width = aufGross.Height = Math.Max(10, m * ringGross.Loch - 18); aufGross.Tag = new CornerRadius(aufGross.Width / 2); aufText.FontSize = Math.Max(12, Math.Min(22, m * .043)); }; links.Children.Add(kreis); g.Children.Add(links);
        // rechts: Instrument, Beat, Spuren
        var r = new StackPanel { Margin = new Thickness(0, 0, 12, 12) }; duSpielst = new Border(); DuSpielst(); var sp = Ui.Knopf("ph-floppy-disk-bold", schmal ? null : "Speichern", LoopSpeichern); var of = Ui.Knopf("ph-folder-open-bold", schmal ? null : "Öffnen", LoopOeffnen); if (schmal) { sp.ToolTip = Ui.Text("Speichern", 13, F.Dunkel); of.ToolTip = Ui.Text("Öffnen", 13, F.Dunkel); } var weg = allesWeg = Ui.Knopf("ph-trash-bold", null, AllesWeg); weg.ToolTip = Ui.Text("Alles löschen", 13, F.Dunkel);
        var oben = new DockPanel { LastChildFill = false }; var akt = Ui.Reihe(sp, Ui.Rand(of, 8, 0, 8, 0), weg); DockPanel.SetDock(akt, Dock.Right); oben.Children.Add(akt); oben.Children.Add(duSpielst); r.Children.Add(oben);
        var chips = new WrapPanel(); beatKnoepfe.Clear(); foreach (var b in Looper.Beats) { var n = b.Key; var k = Ui.Knopf(n, () => SetzeBeat(loop.Beat == n ? null : n)); k.FontSize = 14; k.Padding = new Thickness(14, 7, 14, 7); k.Margin = new Thickness(0, 0, 7, 7); beatKnoepfe.Add(k); chips.Children.Add(k); }
        tempoText = Ui.Text("", 14, F.Text2); tempoText.Width = 82; tempo = new Slider { Minimum = 60, Maximum = 180, Value = loop.Bpm, Width = 130 }; tempo.ValueChanged += (s, e) => { if (Math.Abs(tempo.Value - loop.Bpm) > .01) loop.SetzeTempo(tempo.Value); }; var bl = new Slider { Minimum = 0, Maximum = 1.2, Value = beatLaut, Width = 90 }; bl.ValueChanged += (s, e) => { beatLaut = bl.Value; loop.BeatLaut(beatLaut); };
        var hilfe = new CheckBox { Content = Spr.T("Takt-Hilfe"), IsChecked = loop.TaktHilfe, ToolTip = Ui.Text("Rückt deine Töne genau auf den Beat. Wirkt, wenn ein Beat läuft.", 13, F.Dunkel) }; hilfe.Click += (s, e) => loop.TaktHilfe = hilfe.IsChecked == true;
        var regler = new WrapPanel(); foreach (var x in new[] { Ui.Reihe(tempoText, tempo), Ui.Reihe(Ui.Zeichen("ph-speaker-high-fill", 16, F.Text2), Ui.Rand(bl, 8, 0, 0, 0)), Ui.Reihe(hilfe) }) { x.Margin = new Thickness(0, 4, 26, 0); regler.Children.Add(x); }
        r.Children.Add(Ui.Rand(Ui.Karte(Ui.Spalte(Ui.Rand(Ui.Fett("Beat", 15, F.Text2), 0, 0, 0, 10), chips, regler), 16), 0, 14, 0, 14)); spurListe = new StackPanel(); r.Children.Add(spurListe); var rr = Ui.Rollen(r); Grid.SetColumn(rr, 1); g.Children.Add(rr); Zeige(g); LoopBild();
    }
    double beatLaut = 1;
    void DuSpielst() {
        if (duSpielst == null) return; var c = F.Gruppe(aktuell.Gruppe); Func<string, int, Button> p = (z, d) => { var b = Ui.Knopf(z, null, () => Nachbar(d)); b.Background = Brushes.Transparent; b.Width = b.Height = 34; return b; }; var name = Ui.Fett(Anzeige.Von(aktuell), 17); name.TextWrapping = TextWrapping.NoWrap; name.MinWidth = 120;
        var m = Ui.Knopf(Ui.Reihe(new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(11), Background = F.Pinsel(c), Child = Ui.Zeichen(aktuell.Symbol, 25, F.Dunkel) }, Ui.Rand(name, 12, 0, 6, 0)), () => Wechsle("Instrumente")); m.Background = Brushes.Transparent; m.Padding = new Thickness(4); m.ToolTip = Ui.Text("Anderes Instrument aussuchen", 13, F.Dunkel);
        duSpielst.Child = Ui.Reihe(p("ph-caret-left-bold", -1), m, p("ph-caret-right-bold", 1)); duSpielst.Background = F.Flaeche; duSpielst.CornerRadius = new CornerRadius(14); duSpielst.Padding = new Thickness(4, 2, 4, 2);
    }
    void SpurenZeigen() {
        spurListe.Children.Clear(); rollen.Clear(); int nr = 0; var l = loop.Spuren;
        foreach (var x in l) {
            var s = x; nr++; var c = F.Gruppe(s.Mit.Gruppe); var g = new Grid(); foreach (var b in new[] { 44.0, 156, 0, 150, 40 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = b == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(b) });
            Action<UIElement, int> rein = (e, i) => { Grid.SetColumn(e, i); g.Children.Add(e); }; rein(new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(13), Background = F.Pinsel(s.Stumm ? F.Misch(c, F.cFlaeche, .6) : c), Child = Ui.Zeichen(s.Mit.Symbol, 29, F.Dunkel) }, 0);
            var t = Ui.Spalte(Ui.Fett(Anzeige.Von(s.Mit), 15), Ui.Text(loop.IstNeu(s) ? "nimmt auf" : Spr.F("Spur {0}", nr), 13, loop.IstNeu(s) ? rot : F.Text2)); t.VerticalAlignment = VerticalAlignment.Center; rein(Ui.Rand(t, 12, 0, 8, 0), 1); var bild = new SpurBild(loop, s) { Height = 48 }; rollen.Add(bild); rein(bild, 2);
            var stumm = Ui.Knopf(s.Stumm ? "ph-speaker-slash-fill" : "ph-speaker-high-fill", null, () => { loop.Stumm(s, !s.Stumm); LoopBild(); }); stumm.Background = Brushes.Transparent; stumm.ToolTip = Ui.Text(s.Stumm ? "Wieder anmachen" : "Stumm schalten", 13, F.Dunkel); var laut = new Slider { Minimum = 0, Maximum = Math.Max(1, Math.Min(1.5, 1.61 / s.Mit.Pegel)), Value = s.Laut, Width = 84, Foreground = F.Pinsel(c) }; laut.ValueChanged += (o, e) => loop.Laut(s, laut.Value); rein(Ui.Rand(Ui.Reihe(stumm, laut), 12, 0, 0, 0), 3);
            var weg = Ui.Knopf("ph-trash-bold", null, () => SpurWeg(s)); weg.Background = Brushes.Transparent; weg.ToolTip = Ui.Text("Spur löschen", 13, F.Dunkel); rein(weg, 4); spurListe.Children.Add(Ui.Rand(Ui.Karte(g, 10), 0, 0, 0, 8));
        }
        if (l.Count == 0) { var k = new StackPanel(); int i = 0; foreach (var t in new[] { "Such dir einen Beat aus, wenn du magst.", "Drück auf „Aufnehmen“ und spiel etwas ein.", "Drück noch einmal: Es läuft im Kreis. Nimm ein anderes Instrument und spiel dazu." }) { var z = new DockPanel { Margin = new Thickness(0, i == 0 ? 0 : 12, 0, 0) }; var n = Nummer(++i); DockPanel.SetDock(n, Dock.Left); z.Children.Add(n); var satz = Ui.Rand(Breit(Ui.Text(t, 16), 494), 14, 0, 0, 0); satz.HorizontalAlignment = HorizontalAlignment.Left; satz.VerticalAlignment = VerticalAlignment.Center; z.Children.Add(satz); k.Children.Add(z); } spurListe.Children.Add(Ui.Karte(k, 20)); }
        else if (l.Count < Looper.MaxSpuren && !loop.NimmtAuf) spurListe.Children.Add(Ui.Rand(Ui.Text(Spr.N(Looper.MaxSpuren - l.Count, "Noch Platz für {0} Spur.", "Noch Platz für {0} Spuren."), 14, F.Text2), 12, 4, 0, 0));
    }
    // Alles, was vom Zustand des Loopers abhängt
    void LoopBild() {
        bool auf = loop.NimmtAuf; Ui.Beschrifte(aufKlein, auf ? "ph-check-bold" : "ph-record-fill", auf ? loop.Wartet ? "Spiel los!" : "Fertig" : "Aufnehmen"); aufKlein.Background = auf ? F.Text : rot; aufKlein.Foreground = F.Dunkel; Ui.Beschrifte(spielKlein, loop.Spielt ? "ph-stop-fill" : "ph-play-fill", null); spielKlein.ToolTip = Ui.Text(loop.Spielt ? "Loop anhalten" : "Loop abspielen", 13, F.Dunkel); spielKlein.IsEnabled = zurueckKlein.IsEnabled = !loop.Leer || auf;
        beatName.Text = Spr.T(loop.Beat ?? "Kein Beat"); beatName.Foreground = loop.Beat == null ? F.Text2 : F.Sonne; ringKlein.InvalidateVisual(); if (tab != "Looper" || ringGross == null) return;
        aufText.Text = Spr.T(auf ? loop.Wartet ? "Spiel los!" : "Fertig" : loop.Voll ? "Voll" : loop.Leer ? "Aufnehmen" : "Neue Spur"); bool voll = loop.Voll && !auf; aufText.Foreground = voll ? F.Text2 : F.Dunkel; allesWeg.IsEnabled = !loop.Leer || auf; var z = Ui.Spalte(voll ? null : Ui.Rand(Ui.Zeichen(auf ? "ph-check-bold" : "ph-record-fill", aufText.FontSize * 1.5, F.Dunkel), 0, 0, 0, 4)); var alt = aufText.Parent as Panel; if (alt != null) alt.Children.Remove(aufText); z.Children.Add(aufText); aufGross.Content = z; aufGross.Background = auf ? F.Text : voll ? F.Hoch : rot;
        Ui.Beschrifte(spielGross, loop.Spielt ? "ph-stop-fill" : "ph-play-fill", loop.Spielt ? "Anhalten" : "Abspielen"); spielGross.IsEnabled = zurueckGross.IsEnabled = !loop.Leer || auf; for (int i = 0; i < beatKnoepfe.Count; i++) { var b = beatKnoepfe[i]; bool ja = Looper.Beats[i].Key == loop.Beat; b.Background = ja ? F.Sonne : F.Hoch; b.Foreground = ja ? F.Dunkel : F.Text; }
        if (!tempo.IsMouseCaptureWithin && Math.Abs(tempo.Value - loop.Bpm) > .5) tempo.Value = loop.Bpm; tempoText.Text = Spr.F("Tempo {0}", Math.Round(loop.Bpm)); ringGross.InvalidateVisual();
        var sig = string.Join(";", loop.Spuren.Select(s => s.Kanal + s.Mit.Name + s.Stumm + loop.IstNeu(s)).ToArray()) + auf; if (sig != spurBild) { spurBild = sig; SpurenZeigen(); }
    }
    // Jedes Bild: Zeiger bewegen, bei geändertem Zustand neu beschriften
    void LoopTakt() {
        if (tab != "Instrumente" && tab != "Looper") return; var sig = loop.Version + "|" + loop.NimmtAuf + loop.Wartet + loop.Spielt + loop.Beat + Math.Round(loop.Bpm); if (sig != loopBild) { loopBild = sig; LoopBild(); foreach (var r in rollen) r.InvalidateVisual(); }
        if (!loop.Spielt) return; if (tab == "Instrumente") ringKlein.InvalidateVisual(); else { ringGross.InvalidateVisual(); foreach (var r in rollen) r.InvalidateVisual(); }
    }

    // ---------- Speichern und Öffnen ----------
    void LoopSpeichern() {
        if (loop.NimmtAuf) loop.Fertig(); if (loop.Leer) { Hinweis("ph-floppy-disk-bold", "Nimm erst etwas auf, dann kannst du es speichern.", F.C("#FFC857")); return; } int n = 1; while (File.Exists(Path.Combine(LoopOrdner, "Loop " + n + ".loop"))) n++;
        var feld = new TextBox { Text = "Loop " + n, FontSize = 19, Padding = new Thickness(14, 11, 14, 11), Background = Brushes.Transparent, Foreground = F.Text, BorderThickness = new Thickness(0), CaretBrush = F.Text, MaxLength = 40, Width = 400 };
        Action ab = () => { var name = Regex.Replace(feld.Text, "[\\\\/:*?\"<>|.]", "").Trim(); if (name == "") name = "Loop " + n; var f = Path.Combine(LoopOrdner, name + ".loop"); for (int i = 2; File.Exists(f); i++) f = Path.Combine(LoopOrdner, name + " " + i + ".loop"); try { Directory.CreateDirectory(LoopOrdner); loop.Speichere(f); LoopDateiWeg(); DeckeZu(); Hinweis("ph-check-bold", Spr.F("Gespeichert als {0}.", Path.GetFileNameWithoutExtension(f)), F.C("#6FD08C")); } catch (Exception e) { DeckeZu(); Hinweis("ph-x-bold", Spr.F("Speichern ging nicht. {0}", e.Message), F.C("#FF5D6C")); } };
        feld.KeyDown += (s, e) => { if (e.Key == Key.Enter) ab(); }; var k = Ui.Knopf("Speichern", ab, true); k.HorizontalAlignment = HorizontalAlignment.Left; Decke(Ui.Spalte(Ui.Rand(Ui.Fett("Wie heißt dein Loop?", 26), 0, 0, 44, 0), new Border { Child = feld, Background = F.Hoch, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 18, 0, 18) }, k), 480); feld.Focus(); feld.SelectAll();
    }
    void LoopOeffnen() {
        LoopWaisen(); var l = Directory.Exists(LoopOrdner) ? Directory.GetFiles(LoopOrdner, "*.loop").OrderByDescending(File.GetLastWriteTime).ToArray() : new string[0]; var s = Ui.Spalte(Ui.Rand(Ui.Fett("Deine Loops", 26), 0, 0, 40, 14)); if (l.Length == 0) s.Children.Add(Ui.Text("Hier ist noch nichts. Speichere einen Loop, dann findest du ihn hier wieder.", 16, F.Text2));
        foreach (var x in l) { var f = x; var b = Ui.Knopf("ph-repeat-bold", Anzeige.Fest(Path.GetFileNameWithoutExtension(f)), () => { DeckeZu(); HinweisWeg(); if (!LoopSichern(f)) { Hinweis("ph-floppy-disk-bold", "Dein Loop lässt sich gerade nicht sichern. Ist die Festplatte voll? Speicher ihn lieber selbst.", cRot, "Speichern", LoopSpeichern); return; } try { loop.Lade(f, instrumente); LoopDateiWeg(true); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Der Loop ließ sich nicht öffnen. {0}", e.Message), F.C("#FF5D6C")); } LoopBild(); }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.FontSize = 16; b.Margin = new Thickness(0, 0, 0, 8); b.Padding = new Thickness(16, 12, 16, 12); b.Width = 380; var z = Ui.Knopf("ph-trash-bold", null, (Action)(() => { })); z.ToolTip = Ui.Text("In den Papierkorb", 13, F.Dunkel); z.Margin = new Thickness(8, 0, 0, 8); z.Background = Brushes.Transparent; var zeile = Ui.Reihe(b, z); z.Click += (o, e) => { try { Papierkorb.Weg(f); LoopSicherung.Loesche(f, true); s.Children.Remove(zeile); } catch (Exception) { Hinweis("ph-x-bold", "Das Löschen ging nicht.", F.C("#FF5D6C")); } }; s.Children.Add(zeile); } Decke(s, 520);
    }
    // Nicht gespeicherte Loops sichern sich selbst, siehe Sicherungen.cs. So heißen ihre Dateien
    static readonly Regex automatisch = new Regex("^(Gesichert \\d\\d\\.\\d\\d\\. um|Autosave \\d+ [A-Z][a-z]+) \\d\\d\\.\\d\\d\\.\\d\\d$"); // beide Sprachen, damit nach einem Wechsel nichts liegen bleibt
    static string Sicherungsname { get { var t = DateTime.Now; return Spr.En ? "Autosave " + t.ToString("d MMM HH.mm.ss", System.Globalization.CultureInfo.InvariantCulture) : "Gesichert " + t.ToString("dd.MM. 'um' HH.mm.ss"); } }
}
}
