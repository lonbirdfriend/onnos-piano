// Der Weg zurück: Jede Liste merkt sich, wo man war. Nach einem Lied oder einer Übung geht es genau dort weiter
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    readonly Dictionary<string, double> seitenHoehe = new Dictionary<string, double>(); string dieseSeite = ""; ScrollViewer dieseRolle; Action lernZurueck = () => { }; string lernDort; static readonly Brush dortRand = F.B("#5B7C99");
    void HoeheMerken() { if (dieseRolle != null) seitenHoehe[dieseSeite] = dieseRolle.VerticalOffset; dieseRolle = null; }
    // Zeigt eine Liste und rollt dahin, wo sie zuletzt stand
    void ZeigeDort(string seite, Grid rollen) { Zeige(rollen); dieseSeite = seite; dieseRolle = (ScrollViewer)rollen.Children[0]; double h; if (seitenHoehe.TryGetValue(seite, out h) && h > 0) RolleZu(dieseRolle, h); }
    static void RolleZu(ScrollViewer r, double h) { r.UpdateLayout(); r.ScrollToVerticalOffset(Math.Max(0, h)); r.UpdateLayout(); }
    static double LageIn(ScrollViewer r, FrameworkElement e) { return e.TransformToAncestor(r).Transform(new Point(0, 0)).Y; }
    // Dezenter Rand um das, was man eben gemacht hat
    Button Dort(Button b, string id, bool dran) { if (id == lernDort) { b.BorderThickness = new Thickness(2); if (!dran) b.BorderBrush = dortRand; } return b; }
    void LernVon(string titel) { lernDort = null; HoeheMerken(); seitenHoehe.Remove("lernen:" + titel); }
    // Esc geht einen Schritt zurück, wie der Pfeil oben links
    bool Zurueck() {
        if (lied != null && spieler != null) { SpielerZu(); return true; }
        if (tab == "Lernen" && (UebungLaeuft || dieseRolle == null)) { lernZurueck(); return true; } if (tab == "Lernen" && dieseSeite != "lernen") { ZeigeLektionen(); return true; }
        if (songFeld != null && songFeld.IsVisible) { if (songFeld.Text != "") { songFeld.Leere(); return true; } } return false; }
    // Beim Tippen ins Suchfeld gehören alle Tasten dem Feld: keine Töne, keine Kürzel
    bool SuchTaste(KeyEventArgs e) { var f = Suchfeld.Aktiv; if (f == null) return false; if (e.Key == Key.Escape) { if (f.Text != "") f.Leere(); else FensterFokus(); e.Handled = true; } else if (e.Key == Key.Enter) { f.Sofort(); e.Handled = true; } return true; }
}
}
