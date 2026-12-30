// Reiter „Klang“ und „Welle“ im unteren Feld. Klang: alles, was der ganzen Spur gehört. Welle: die Aufnahme im gewählten Baustein
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // ---------- Klang ----------
    double KlangHoehe { get { double b = feldDeckt ? ActualWidth - 60 : notenIn.ActualWidth; return (Daumen.Hat ? 46 : 36) + 26 + (b < 760 ? 3 : 2) * (Daumen.Hat ? 46 : 38); } }
    bool SpurFest(int n, out bool beat) { var da = studio.Bausteine.Where(b => b.Spur == n).ToList(); beat = da.Count > 0 && da.All(b => b.M.Beat); return da.Count > 0 && !beat && da.All(b => b.M.Fest); }
    FrameworkElement KlangKopf(int n) {
        if (n < 0 || n >= studio.Spuren.Count) return new Border(); bool beat, fest = SpurFest(n, out beat); var sp = studio.Spuren[n]; var da = studio.Bausteine.Where(b => b.Spur == n).OrderBy(b => b.Start).ToList(); var mit = da.Count == 0 ? sp.Mit : studio.Klingt(beat || fest ? da[0] : da.First(b => !b.M.Fest)); double z = Daumen.Hat ? 44 : 34; var d = new DockPanel { LastChildFill = false }; Action<UIElement> links = e => { DockPanel.SetDock(e, Dock.Left); d.Children.Add(e); };
        if (!fest) { var c = mit == null ? F.C("#2C4358") : F.Gruppe(mit.Gruppe); var na = Ui.Fett(mit == null ? "Instrument aussuchen" : Anzeige.Von(mit), 14); na.TextWrapping = TextWrapping.NoWrap; na.TextTrimming = TextTrimming.CharacterEllipsis; na.MaxWidth = schmal ? 120 : 190; na.VerticalAlignment = VerticalAlignment.Center; var b = Ui.Knopf(Ui.Reihe(new Border { Width = z - 8, Height = z - 8, CornerRadius = new CornerRadius(8), Background = F.Pinsel(c), Child = Ui.Zeichen(mit == null ? "ph-plus-bold" : mit.Symbol, 19, F.Dunkel) }, Ui.Rand(na, 9, 0, 6, 0), Ui.Zeichen("ph-caret-right-bold", 13, F.Text2)), () => InstrumentWaehlen(beat, i => { studio.Merke(); if (beat) sp.Set = i; else sp.Mit = i; studio.Neu(); StudioNeu(); FeldMalen(); }, sp.Mit != null || sp.Set != null)); b.Height = z; b.Padding = new Thickness(4, 0, 9, 0); b.Margin = new Thickness(10, 0, 0, 0); b.ToolTip = Tipp("Anderes Instrument für die ganze Spur"); links(b); }
        Func<string, string, string, Action, Button> k = (s, t, tipp, a) => { var b = Ui.Knopf(s, schmal ? null : t, a); b.Height = z; b.MinWidth = z; b.FontSize = 13.5; b.Padding = schmal ? new Thickness(0) : new Thickness(10, 0, 12, 0); b.Margin = new Thickness(6, 0, 0, 0); b.ToolTip = Tipp(tipp); return b; };
        var stumm = k(sp.Stumm ? "ph-speaker-slash-fill" : "ph-speaker-high-fill", sp.Stumm ? "Stumm" : "An", sp.Stumm ? "Spur wieder anschalten" : "Spur stumm schalten", () => { studio.Merke(); studio.Stumm(n, !sp.Stumm); FeldMalen(); StudioNeu(); }); if (sp.Stumm) stumm.Foreground = F.Falsch; links(stumm); var solo = k("ph-headphones-fill", "Solo", "Nur diese Spur hören", () => { studio.Merke(); studio.SetzeSolo(n, !sp.Solo); FeldMalen(); StudioNeu(); }); if (sp.Solo) { solo.Background = F.Sonne; solo.Foreground = F.Dunkel; } links(solo);
        links(SpurMehr(n)); var weg = LeistenKnopf("ph-trash-bold", da.Count > 0 || studio.Spuren.Count <= Studio.MinSpuren ? "Leeren" : "Spur löschen", () => SpurLeeren(n)); weg.IsEnabled = da.Count > 0 || studio.Spuren.Count > Studio.MinSpuren; links(weg); return d; }
    void SpurLeeren(int n) { studio.Merke(); if (studio.Bausteine.RemoveAll(b => b.Spur == n) > 0) { studio.Neu(); strahl.Waehle(null); StudioNeu(); FeldMalen(); } else if (studio.Spuren.Count > Studio.MinSpuren) { studio.SpurWeg(n); FeldZu(); strahl.SpurWahl = -1; StudioNeu(); } }
    FrameworkElement KlangTeil(int n) {
        spurGezeigt = n; if (n < 0 || n >= studio.Spuren.Count) return new Border(); var sp = studio.Spuren[n]; double b = feldDeckt ? ActualWidth - 60 : notenIn.ActualWidth; var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = b < 760 ? 2 : 3, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 0, 0, 0) };
        Action<string, string, string, double, double, Action<double>, Brush> r = (z, t, tipp, wert, bis, setze, farbe) => { var x = new Grid { Height = Daumen.Hat ? 46 : 38, Background = Brushes.Transparent, ToolTip = Tipp(tipp), Margin = new Thickness(4, 0, 18, 0) }; foreach (var w in new[] { 26.0, 76, 0 }) x.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) }); var tx = Ui.Text(t, 14); tx.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(tx, 1); var sl = new Slider { Minimum = 0, Maximum = bis, Value = wert, Foreground = farbe, VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(sl, 2); bool erst = true; sl.ValueChanged += (o, e) => { if (erst) { studio.Merke(); erst = false; } setze(sl.Value); studio.Regle(); strahl.InvalidateVisual(); }; sl.PreviewMouseLeftButtonUp += (o, e) => { erst = true; studioRueck.IsEnabled = studio.KannZurueck; }; var ze = Ui.Zeichen(z, 17, farbe); ze.HorizontalAlignment = HorizontalAlignment.Left; x.Children.Add(ze); x.Children.Add(tx); x.Children.Add(sl); g.Children.Add(x); };
        r("ph-speaker-high-fill", "Laut", "Wie laut die Spur ist", sp.Laut, 1.3, v => sp.Laut = v, F.Akzent); r("st-hall", "Hall", "Wie in einer großen Kirche", sp.Hall, 1, v => sp.Hall = v, F.B("#B79CF2")); r("st-echo", "Echo", "Jeder Ton kommt ein paar Mal wieder", sp.Echo, 1, v => sp.Echo = v, F.B("#5CC8D7")); r("ph-wave-sine-bold", "Schweben", "Klingt breit und verträumt", sp.Schweben, 1, v => sp.Schweben = v, F.B("#7DD181")); r("st-tropfen", "Taucher", "Als wäre die Spur unter Wasser", sp.Dumpf, 1, v => sp.Dumpf = v, F.B("#6C9BF5"));
        return Ui.Rollen(g, F.C("#152536")); }

    // ---------- Welle ----------
    Baustein WelleVon { get { return FeldBaustein("welle"); } }
    FrameworkElement WelleKopf() { var b = WelleVon; if (b == null) return new Border(); var t = Ui.Fett(Anzeige.Von(b.M), 14); t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new Thickness(12, 0, 0, 0); return t; }
    FrameworkElement WelleTeil() { return new WellenBild(studio, WelleVon); }
}

// Die ganze Aufnahme groß. Griffe und Regler kommen aus der Aufnahme-Seite
class WellenBild : FrameworkElement {
    readonly Studio s; readonly Baustein b; public WellenBild(Studio s, Baustein b) { this.s = s; this.b = b; ClipToBounds = true; }
    protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight; if (b == null || w < 40 || h < 20) return; d.DrawRoundedRectangle(F.Nacht, null, new Rect(0, 0, w, h), 10, 10); var i = s.Klingt(b); d.PushTransform(new MatrixTransform((w - 24) / b.M.Lang, 0, 0, h - 16, 12, 8)); d.DrawGeometry(F.Pinsel(StudioPakete.Farbe(b.M, i)), null, StudioBild.Noten(b.M)); d.Pop(); }
}
}
