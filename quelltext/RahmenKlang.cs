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
    double KlangHoehe { get { return (Daumen.Hat ? 46 : 36) + 18 + KlangInhaltHoch; } }
    bool SpurFest(int n, out bool beat) { var da = studio.Bausteine.Where(b => b.Spur == n).ToList(); beat = da.Count > 0 && da.All(b => b.M.Beat); return da.Count > 0 && !beat && da.All(b => b.M.Fest); }
    FrameworkElement KlangKopf(int n) {
        if (n < 0 || n >= studio.Spuren.Count) return new Border(); bool beat, fest = SpurFest(n, out beat); var sp = studio.Spuren[n]; var da = studio.Bausteine.Where(b => b.Spur == n).OrderBy(b => b.Start).ToList(); var mit = da.Count == 0 ? sp.Mit : studio.Klingt(beat || fest ? da[0] : da.First(b => !b.M.Fest)); double z = Daumen.Hat ? 44 : 34; var d = new DockPanel { LastChildFill = false }; Action<UIElement> links = e => { DockPanel.SetDock(e, Dock.Left); d.Children.Add(e); };
        if (!fest) { var c = mit == null ? F.C("#2C4358") : F.Gruppe(mit.Gruppe); var na = Ui.Fett(mit == null ? "Instrument aussuchen" : Anzeige.Von(mit), 14); na.TextWrapping = TextWrapping.NoWrap; na.TextTrimming = TextTrimming.CharacterEllipsis; na.MaxWidth = schmal ? 120 : 190; na.VerticalAlignment = VerticalAlignment.Center; var b = Ui.Knopf(Ui.Reihe(new Border { Width = z - 8, Height = z - 8, CornerRadius = new CornerRadius(8), Background = F.Pinsel(c), Child = Ui.Zeichen(mit == null ? "ph-plus-bold" : mit.Symbol, 19, F.Dunkel) }, Ui.Rand(na, 9, 0, 6, 0), Ui.Zeichen("ph-caret-right-bold", 13, F.Text2)), () => InstrumentWaehlen(beat, i => { studio.Merke(); if (beat) sp.Set = i; else sp.Mit = i; studio.Neu(); StudioNeu(); FeldMalen(); }, sp.Mit != null || sp.Set != null)); b.Height = z; b.Padding = new Thickness(4, 0, 9, 0); b.Margin = new Thickness(10, 0, 0, 0); b.ToolTip = Tipp("Anderes Instrument für die ganze Spur"); links(b); }
        Func<string, string, string, Action, Button> k = (s, t, tipp, a) => { var b = Ui.Knopf(s, schmal ? null : t, a); b.Height = z; b.MinWidth = z; b.FontSize = 13.5; b.Padding = schmal ? new Thickness(0) : new Thickness(10, 0, 12, 0); b.Margin = new Thickness(6, 0, 0, 0); b.ToolTip = Tipp(tipp); return b; };
        var stumm = k(sp.Stumm ? "ph-speaker-slash-fill" : "ph-speaker-high-fill", sp.Stumm ? "Stumm" : "An", sp.Stumm ? "Spur wieder anschalten" : "Spur stumm schalten", () => { studio.Merke(); studio.Stumm(n, !sp.Stumm); FeldMalen(); StudioNeu(); }); if (sp.Stumm) stumm.Foreground = F.Falsch; links(stumm); var solo = k("ph-headphones-fill", "Solo", "Nur diese Spur hören", () => { studio.Merke(); studio.SetzeSolo(n, !sp.Solo); FeldMalen(); StudioNeu(); }); if (sp.Solo) { solo.Background = F.Sonne; solo.Foreground = F.Dunkel; } links(solo);
        links(SpurMehr(n)); var weg = LeistenKnopf("ph-trash-bold", da.Count > 0 || studio.Spuren.Count <= Studio.MinSpuren ? "Leeren" : "Spur löschen", () => SpurLeeren(n)); weg.IsEnabled = da.Count > 0 || studio.Spuren.Count > Studio.MinSpuren; links(weg); return d; }
    void SpurLeeren(int n) { studio.Merke(); if (studio.Bausteine.RemoveAll(b => b.Spur == n) > 0) { studio.Neu(); strahl.Waehle(null); StudioNeu(); FeldMalen(); } else if (studio.Spuren.Count > Studio.MinSpuren) { studio.SpurWeg(n); FeldZu(); strahl.SpurWahl = -1; StudioNeu(); } }
    FrameworkElement KlangTeil(int n) { return KlangInhalt(n); } // KlangSeite.cs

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
