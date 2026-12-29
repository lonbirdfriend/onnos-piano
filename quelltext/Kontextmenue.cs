// Menü für die rechte Maustaste, im Stil vom Programm. Für alle Seiten: Kontext.Zeige(element, punkt, Eintrag.Neu("ph-trash-bold", "Löschen", tu, "Entf"), ...)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
// Eine Zeile im Menü. Teile: mehrere kleine Knöpfe nebeneinander, das Menü bleibt dabei offen
class Eintrag {
    public string Symbol, Text, Taste = ""; public Action Tu; public bool Aus, Gefahr, An; public Eintrag[] Teile;
    public static Eintrag Neu(string symbol, string text, Action tu, string taste = "", bool aus = false) { return new Eintrag { Symbol = symbol, Text = text, Tu = tu, Taste = taste, Aus = aus }; }
    public static Eintrag Weg(string text, Action tu, string taste = "", bool aus = false) { return new Eintrag { Symbol = "ph-trash-bold", Text = text, Tu = tu, Taste = taste, Aus = aus, Gefahr = true }; }
    public static Eintrag Reihe(string symbol, string text, params Eintrag[] teile) { return new Eintrag { Symbol = symbol, Text = text, Teile = teile }; }
    public static Eintrag Kopf(string text) { return new Eintrag { Text = text }; } // Überschrift
    public static Eintrag Strich { get { return new Eintrag(); } }
    public bool Waehlbar { get { return Tu != null && !Aus; } }
}

static class Kontext {
    static Grid grund, schicht; static Window fenster; static Border karte; static Eintrag[] liste = new Eintrag[0]; static readonly Dictionary<Eintrag, Button> knoepfe = new Dictionary<Eintrag, Button>(); static int wahl = -1; static Point ort; static readonly Brush Unter = F.B("#3D5870");
    public static bool Offen { get { return schicht != null; } } public static Eintrag[] Liste { get { return liste; } } public static Rect Lage { get { return karte == null ? Rect.Empty : new Rect(karte.Margin.Left, karte.Margin.Top, karte.DesiredSize.Width - karte.Margin.Left, karte.DesiredSize.Height - karte.Margin.Top); } }
    // Punkt gilt in den Maßen des Elements. Passt das Menü nicht hin, klappt es zur anderen Seite
    public static void Zeige(FrameworkElement wo, Point p, params Eintrag[] eintraege) {
        Zu(); var l = eintraege.Where(e => e != null).ToList(); if (l.All(e => e.Tu == null && e.Teile == null)) return; var w = Window.GetWindow(wo); var g = w == null ? null : w.Content as Grid; if (g == null) return;
        fenster = w; grund = g; liste = l.ToArray(); ort = wo.TranslatePoint(p, g); wahl = -1; knoepfe.Clear(); bool eng = g.ActualHeight < 720; double hoch = Daumen.Hat ? 42 : eng ? 29 : 33;
        var s = new StackPanel(); foreach (var e in l) s.Children.Add(Zeile(e, hoch)); var rollen = new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.VerticalOnly, Focusable = false, MaxHeight = Math.Max(120, g.ActualHeight - 24) };
        karte = new Border { Child = rollen, Background = F.B("#22364A"), BorderBrush = F.B("#4A657E"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, MinWidth = 212 }; TextOptions.SetTextFormattingMode(karte, TextFormattingMode.Ideal);
        schicht = new Grid { Background = Brushes.Transparent }; if (g.RowDefinitions.Count > 1) Grid.SetRowSpan(schicht, 99); if (g.ColumnDefinitions.Count > 1) Grid.SetColumnSpan(schicht, 99); schicht.Children.Add(karte); g.Children.Add(schicht);
        karte.Measure(new Size(g.ActualWidth, g.ActualHeight)); double b = karte.DesiredSize.Width, h = karte.DesiredSize.Height, x = ort.X + 2, y = ort.Y + 2; if (x + b > g.ActualWidth - 6) x = Math.Max(6, ort.X - b - 2); if (y + h > g.ActualHeight - 6) y = Math.Max(6, Math.Min(g.ActualHeight - h - 6, ort.Y - h - 2 > 6 ? ort.Y - h - 2 : g.ActualHeight)); karte.Margin = new Thickness(x, y, 0, 0);
        karte.MouseDown += (o, e) => e.Handled = true; schicht.MouseDown += (o, e) => { e.Handled = true; Zu(); }; schicht.MouseWheel += (o, e) => { e.Handled = true; Zu(); }; if (!Program.Test) { karte.Opacity = 0; Ui.Blende(karte, 1, 90); }
        InputManager.Current.PreProcessInput += Taste; w.Deactivated += Weg; w.SizeChanged += Weg2; }
    static void Weg(object s, EventArgs e) { Zu(); } static void Weg2(object s, SizeChangedEventArgs e) { Zu(); }
    public static void Zu() { if (schicht == null) return; InputManager.Current.PreProcessInput -= Taste; fenster.Deactivated -= Weg; fenster.SizeChanged -= Weg2; grund.Children.Remove(schicht); schicht = grund = null; karte = null; fenster = null; liste = new Eintrag[0]; knoepfe.Clear(); }
    static UIElement Zeile(Eintrag e, double hoch) {
        if (e.Text == null) return new Border { Height = 1, Background = F.B("#3A5268"), Margin = new Thickness(8, 4, 8, 4) };
        if (e.Tu == null && e.Teile == null) { var k = Ui.Fett(e.Text, 13, F.Text2); k.TextWrapping = TextWrapping.NoWrap; k.TextTrimming = TextTrimming.CharacterEllipsis; k.MaxWidth = 250; k.HorizontalAlignment = HorizontalAlignment.Left; k.Margin = new Thickness(11, 4, 11, 4); return k; }
        var g = new Grid { Height = hoch, Margin = new Thickness(9, 0, 9, 0) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); var farbe = e.Gefahr ? F.B("#FF9AA4") : F.Text;
        if (e.Symbol != null) { var z = Ui.Zeichen(e.Symbol, 16, e.An ? F.Sonne : farbe); z.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(z); } var t = Ui.Text(e.Text, 14.5, farbe); t.TextWrapping = TextWrapping.NoWrap; t.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(t, 1); g.Children.Add(t);
        if (e.Teile != null) { var r = Ui.Reihe(); foreach (var x in e.Teile) { var teil = x; var kn = teil.Symbol != null ? Ui.Knopf(teil.Symbol, null, () => Klick(teil)) : Ui.Knopf(teil.Text, () => Klick(teil)); kn.Height = hoch - 4; kn.MinWidth = hoch - 2; kn.Width = double.NaN; kn.FontSize = 13.5; kn.Padding = teil.Symbol != null ? new Thickness(0) : new Thickness(8, 0, 8, 0); kn.Tag = new CornerRadius(8); kn.Margin = new Thickness(4, 0, 0, 0); kn.Background = teil.An ? F.Sonne : F.B("#34506A"); if (teil.An) kn.Foreground = F.Dunkel; kn.IsEnabled = !teil.Aus; if (teil.Symbol != null) kn.ToolTip = Ui.Text(teil.Text, 13, F.Dunkel); knoepfe[teil] = kn; r.Children.Add(kn); } r.Margin = new Thickness(16, 0, -5, 0); Grid.SetColumn(r, 2); g.Children.Add(r); return g; }
        if (e.Taste != "") { var ta = Ui.Text(e.Taste, 12.5, F.Text2); ta.VerticalAlignment = VerticalAlignment.Center; ta.Margin = new Thickness(26, 0, 0, 0); ta.TextWrapping = TextWrapping.NoWrap; Grid.SetColumn(ta, 2); g.Children.Add(ta); }
        var b = Ui.Knopf(g, () => Klick(e)); b.Padding = new Thickness(0); b.Tag = new CornerRadius(9); b.Background = Brushes.Transparent; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.IsEnabled = !e.Aus; knoepfe[e] = b; return b; }
    // Kleine Knöpfe in einer Reihe lassen das Menü offen
    public static void Klick(Eintrag e) { if (!e.Waehlbar) return; bool bleibt = liste.Any(x => x.Teile != null && x.Teile.Contains(e)); if (!bleibt) Zu(); e.Tu(); }
#if PROBE
    // Für den Selbsttest: Eintrag nach seinem Namen
    public static bool Klick(string text) { var e = liste.Concat(liste.Where(x => x.Teile != null).SelectMany(x => x.Teile)).FirstOrDefault(x => (x.Text == text || Spr.Ist(x.Text, text)) && x.Waehlbar); if (e == null) return false; Klick(e); return true; }
#endif
    public static Func<Key, bool, bool> Durch; // Tasten, die das Menü zumachen und danach tun, was sie sonst auch tun; wahr im zweiten Wert: ein Eintrag ist markiert
    static void Taste(object s, PreProcessInputEventArgs a) { var k = a.StagingItem.Input as KeyEventArgs; if (k == null || k.RoutedEvent != Keyboard.PreviewKeyDownEvent && k.RoutedEvent != Keyboard.KeyDownEvent) return; if (Durch != null && Durch(k.Key, wahl >= 0)) { Zu(); return; } if (k.RoutedEvent == Keyboard.PreviewKeyDownEvent) Taste(k.Key == Key.System ? k.SystemKey : k.Key); a.Cancel(); }
    public static void Taste(Key k) {
        if (!Offen) return; if (k == Key.Escape || k == Key.Apps || k == Key.F10) { Zu(); return; } var l = liste.Where(e => e.Waehlbar).Concat(liste.Where(e => e.Teile != null).SelectMany(e => e.Teile).Where(e => e.Waehlbar)).OrderBy(e => Array.FindIndex(liste, x => x == e || x.Teile != null && x.Teile.Contains(e))).ToList(); if (l.Count == 0) return;
        if (k == Key.Enter || k == Key.Space) { if (wahl >= 0) Klick(l[wahl]); return; } int d = k == Key.Down || k == Key.Right || k == Key.Tab ? 1 : k == Key.Up || k == Key.Left ? -1 : 0; if (d == 0) return;
        if (wahl >= 0) knoepfe[l[wahl]].Background = l[wahl].An && !liste.Contains(l[wahl]) ? F.Sonne : liste.Contains(l[wahl]) ? Brushes.Transparent : F.B("#34506A"); wahl = wahl < 0 ? (d > 0 ? 0 : l.Count - 1) : (wahl + d + l.Count) % l.Count; knoepfe[l[wahl]].Background = Unter; knoepfe[l[wahl]].BringIntoView(); }
    public static bool IstMenueTaste(KeyEventArgs e) { return e.Key == Key.Apps || e.Key == Key.System && e.SystemKey == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift; }
}
}
