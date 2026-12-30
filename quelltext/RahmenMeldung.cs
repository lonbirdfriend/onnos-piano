// Kurze Meldungen im Studio und „Passt immer“ in Live. Beides braucht einen Platz, an dem es niemandem auf den Knöpfen sitzt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // Onno räumt das Feld, wenn etwas anderes gesagt oder aufgemacht wird
    void OnnoLeise() { if (onno != null && tab == "Studio" && tour == null && onno.Spricht) onno.Still(); }

    // ---------- Meldungen ----------
    // Überall sonst steht die Meldung unten in der Mitte. Im Studio läge sie da auf Spuren und Kacheln, darum sucht sie sich eine Lücke: in der Fußleiste, sonst neben dem Namen vom Song
    bool hinweisLuecke; void HinweisOrt() {
        var alles = Content as Grid; var reihe = hinweis.Child as StackPanel; bool da = alles != null && reihe != null && reihe.Children.Count >= 2 && tab == "Studio" && studio != null && studioName != null && studioName.IsVisible && studioLeiste != null && studioLeiste.IsVisible && decke.Visibility != Visibility.Visible; if (da) OnnoLeise();
        if (!da) { if (!hinweisLuecke) return; hinweisLuecke = false; hinweis.HorizontalAlignment = HorizontalAlignment.Center; hinweis.VerticalAlignment = VerticalAlignment.Bottom; hinweis.Padding = new Thickness(18, 12, 20, 12); hinweis.CornerRadius = new CornerRadius(19); hinweis.Margin = new Thickness(0, 0, 0, onno.UnterRand + 76); return; }
        hinweisLuecke = true; UpdateLayout(); Func<FrameworkElement, Rect> ort = e => new Rect(e.TranslatePoint(new Point(0, 0), alles), e.RenderSize); var bild = (Border)reihe.Children[0]; var text = reihe.Children[1] is Border ? (TextBlock)((Border)reihe.Children[1]).Child : (TextBlock)reihe.Children[1]; var knopf = reihe.Children.Count > 2 ? reihe.Children[2] as Button : null;
        bild.Width = bild.Height = 26; bild.CornerRadius = new CornerRadius(8); text.FontSize = 14; text.TextWrapping = TextWrapping.Wrap; text.VerticalAlignment = VerticalAlignment.Center; double extra = 26 + 12 + 26; if (knopf != null) { knopf.FontSize = 13.5; knopf.Height = Daumen.Hat ? 40 : 30; knopf.Padding = new Thickness(11, 0, 12, 0); knopf.Margin = new Thickness(10, 0, 0, 0); knopf.Measure(new Size(999, 99)); extra += knopf.DesiredSize.Width; } hinweis.Padding = new Thickness(9, 4, knopf == null ? 14 : 5, 4); hinweis.CornerRadius = new CornerRadius(14); double braucht = StudioBild.Breite(text.Text, 14) + 6 + extra;
        var fuss = Sichtbar(studioLeiste).Select(ort).Where(r => r.Width > 0).ToList(); var name = ort(studioName); double nb = Math.Min(name.Width, StudioBild.Breite(studioName.Text, 15) + 4), fr = Sichtbar(fussRechts).Select(ort).Where(r => r.Width > 0).Select(r => r.X).DefaultIfEmpty(alles.ActualWidth - 12).Min();
        var luecken = new List<Rect>(); if (fuss.Count > 0) { double x = fuss.Max(r => r.Right) + 12; luecken.Add(new Rect(x, fuss[0].Y, Math.Max(0, fr - 12 - x), fuss[0].Height)); } luecken.Add(new Rect(name.X + nb + 12, name.Y, Math.Max(0, name.Width - nb - 16), name.Height)); double weit = luecken.Max(r => r.Width); if (weit < 260 || weit < braucht && (weit - extra + 34) * 2 < (braucht - extra) * 1.15) luecken.Add(name); /* sonst würden es drei Zeilen */ var passt = luecken.Where(r => r.Width >= braucht).ToList(); var l = passt.Count > 0 ? passt[0] : luecken.OrderByDescending(r => r.Width).First();
        bild.Visibility = Visibility.Visible; if (l.Width < braucht) { /* eng: ohne Bild, dafür höchstens zwei Zeilen */ text.FontSize = 13; bild.Visibility = Visibility.Collapsed; extra -= 34; } text.MaxWidth = Math.Max(90, l.Width - extra); hinweis.HorizontalAlignment = HorizontalAlignment.Left; hinweis.VerticalAlignment = VerticalAlignment.Top; hinweis.Margin = new Thickness(0); var frei = new Size(alles.ActualWidth, alles.ActualHeight); hinweis.Measure(frei); if (hinweis.DesiredSize.Height > 50) { text.FontSize = 12; hinweis.Measure(frei); } var g = hinweis.DesiredSize; hinweis.Margin = new Thickness(Math.Max(4, Math.Min(alles.ActualWidth - g.Width - 4, l.X)), Math.Max(4, Math.Min(alles.ActualHeight - g.Height - 4, l.Y + (l.Height - g.Height) / 2)), 0, 0); }
    static IEnumerable<FrameworkElement> Sichtbar(object p) { var x = p as Panel; return x == null ? new FrameworkElement[0] : x.Children.OfType<FrameworkElement>().Where(e => e.IsVisible); }

    // ---------- „Passt immer“ in Live ----------
    // Beim Jammen darf nichts verrutschen: Der Knopf schaltet nur, die Tonleiter wählt man in einem kleinen Fenster darüber
    void PasstLive() { FrageSchluss(); passtAn = !passtAn; if (kasten == "passt") kasten = "fertig"; PasstNeu(); if (passtAn) PasstWahlZeigen(); else BlaseZu(); }
    void PasstWahlZeigen() {
        var g = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -6, 0) }; for (int i = 0; i < Leiter.Alle.Length; i++) { int nr = i; var l = Leiter.Alle[i]; bool ja = i == PasstWahl; var b = Ui.Knopf(l.Name, () => { Stand.Setze("passt:leiter", nr); PasstNeu(); PasstWahlZeigen(); }); b.Height = Daumen.Hat ? 44 : 38; b.MinWidth = 138; b.FontSize = 14; b.Padding = new Thickness(12, 0, 12, 0); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 0, 6, 6); b.ToolTip = Tipp(l.Fach(studio.Tonart, studio.InMoll)); if (ja) { b.Background = F.Sonne; b.Foreground = F.Dunkel; } g.Children.Add(b); }
        var ru = new CheckBox { Content = Spr.T("Falsche Töne rutschen"), IsChecked = PasstRutscht, FontSize = 14, MinHeight = Daumen.Hat ? 44 : 30, Margin = new Thickness(2, 4, 0, 0) }; ru.Click += (o, e) => { Stand.Setze("passt:nurlicht", ru.IsChecked == true ? 0 : 1); PasstNeu(); }; BlaseZeigen(passtKnopf, Ui.Spalte(Ui.Rand(Ui.Fett("Passt immer", 15), 2, 0, 0, 8), g, ru)); }
}
}
