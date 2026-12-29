// Tasten im Studio: Leertaste und Kürzel greifen immer, egal was zuletzt angeklickt wurde. Nur wer in ein Textfeld schreibt, schreibt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    Button rasterSpiel;
    // Das Fenster merkt sich, welches Feld zuletzt dran war, und reicht den Fokus sonst gleich wieder dorthin zurück
    void FensterFokus() { FocusManager.SetFocusedElement(this, null); Keyboard.Focus(this); }
    // Ohne Tastaturfokus stellt Windows jede Taste ins Leere zu. Knöpfe nehmen hier keinen, also bekommt ihn das Fenster zurück, sobald ihn ein Textfeld loslässt
    void StudioFokus() {
        Kontext.Durch = (k, markiert) => tab == "Studio" && (k == Key.Space && !markiert || k == Key.Delete || Keyboard.Modifiers == ModifierKeys.Control && k >= Key.A && k <= Key.Z);
        Action zurueck = () => { if (tab == "Studio" && Keyboard.FocusedElement == null && (IsActive || Program.Test)) FensterFokus(); };
        LostKeyboardFocus += (s, e) => { if (e.NewFocus == null) Dispatcher.BeginInvoke(zurueck, DispatcherPriority.Input); }; Activated += (s, e) => Dispatcher.BeginInvoke(zurueck, DispatcherPriority.Input);
        PreviewMouseDown += (s, e) => { if (tab != "Studio" || !(Keyboard.FocusedElement is TextBox)) return; DependencyObject o = e.OriginalSource as Visual; while (o != null && !(o is TextBoxBase)) o = VisualTreeHelper.GetParent(o); if (o == null) FensterFokus(); }; }
    static void Klicke(Button b) { if (b != null && b.IsEnabled) b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
    // Die Leertaste tut immer, was der Abspielknopf tut, den man gerade vor sich hat: im Raster und in der Klangwerkstatt der dort, sonst der vom Song
    bool StudioLeer(KeyEventArgs e) {
        if (e.Key != Key.Space || tab != "Studio" || studio == null || lied != null || stube != null || automat != null || auswertung != null) return false; e.Handled = true; if (e.IsRepeat) return true;
        if (decke.Visibility == Visibility.Visible) { if (rasterOffen) { Klicke(rasterSpiel); return true; } if (werk != null) { Klicke(mikro != null ? werk.Auf : werk.Hoer); return true; } } StudioSpiel(); return true; }
    void StudioTaste(object s, KeyEventArgs e) {
        if (e.Handled || Keyboard.FocusedElement is TextBox || tab != "Studio" || lied != null || decke.Visibility == Visibility.Visible || strahl == null || strahl.Haelt || noten != null && noten.Haelt) return; /* mitten im Ziehen ändert keine Taste den Song */ bool strg = Keyboard.Modifiers == ModifierKeys.Control, ohne = Keyboard.Modifiers == ModifierKeys.None, weg = ohne && (e.Key == Key.Delete || e.Key == Key.Back);
        if (strg && e.IsRepeat && new[] { Key.C, Key.X, Key.V, Key.D, Key.A, Key.S }.Contains(e.Key)) { e.Handled = true; return; } // liegen gelassene Taste
        if (NotenTaste(e, strg, weg)) { e.Handled = true; return; }
        if (strg && e.Key == Key.Z) StudioZurueck(false); else if (strg && e.Key == Key.Y || e.Key == Key.Z && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) StudioZurueck(true); else if (strahl.Alle.Count == 0 && (weg || strg && (e.Key == Key.C || e.Key == Key.X || e.Key == Key.D))) Hinweis(weg ? "ph-trash-bold" : "st-kopie", "Klick erst einen Baustein im Song an.", cGelb);
        else if (strg && e.Key == Key.D) BlockKopie(); else if (strg && e.Key == Key.S) StudioSpeichern(); else if (weg) BlockWeg(); else if (e.Key == Key.Escape && effektVon != null) EffekteZu(); else if (RahmenTaste(e)) { } else if (e.Key == Key.Escape) { strahl.Waehle(null); studio.ProbeAus(); } else if (!FeinTaste(e, strg)) return; e.Handled = true; }
    // Beim Strich: solange der Song läuft, ist das die Stelle, die gerade klingt
    double Strichstelle { get { return Math.Max(0, studio.Spielt ? studio.Pos : studio.Anfang); } }
    // Strg+V: dort, wo die Maus über den Spuren steht, sonst beim Strich
    void EinfuegenHier() { if (strahl.ZeigerDa) Einfuegen(Math.Max(0, strahl.Zeit(strahl.Zeiger.Value)), strahl.Spur(strahl.Zeiger.Value)); else Einfuegen(Strichstelle, -1, !studio.Spielt); }
    // Rollt nur so weit wie nötig, damit der Rest vom Song nicht wegspringt
    void InsBild(Baustein b) { var o = strahl.Ort(b); double breit = strahl.ActualWidth - strahl.Kopf; if (o.X >= strahl.Kopf - 1 && o.X <= strahl.ActualWidth - Math.Min(o.Width, 120)) return; strahl.Ab = o.X < strahl.Kopf || o.Width > breit - 40 ? Math.Max(0, b.Start - 4) : b.Ende + 4 - breit / strahl.Schlag; strahl.Halte(); }
}
}
