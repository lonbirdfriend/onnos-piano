// Die zwei Gesichter des Studios, groß neben dem Songnamen: Song (die Spuren als Band) und Live (dieselben Teile als Spalten zum Antippen)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
// Das kleine Bild auf dem Umschalter: links ein Band aus Bausteinen, rechts Kacheln in Spalten, je Spur leuchtet eine
class GesichtBild : FrameworkElement {
    public bool Live, An; public GesichtBild() { Width = 30; Height = 21; IsHitTestVisible = false; }
    static readonly double[][] band = { new double[] { 0, 17 }, new double[] { 18.5, 11.5 }, new double[] { 7, 14 }, new double[] { 0, 10 }, new double[] { 11.5, 18.5 } }; static readonly int[] reihe = { 0, 0, 1, 2, 2 };
    protected override void OnRender(DrawingContext d) {
        Func<string, double, Brush> f = (c, a) => An ? F.Zart(F.Dunkel, a) : F.Zart(F.B(c), a); var farben = new[] { "#FFC857", "#7C93FF", "#7DD181" };
        if (!Live) { for (int i = 0; i < band.Length; i++) d.DrawRoundedRectangle(f(farben[reihe[i]], i % 2 == 0 ? .95 : .7), null, new Rect(band[i][0], reihe[i] * 7.5, band[i][1], 6), 2, 2); return; }
        for (int s = 0; s < 3; s++) for (int z = 0; z < 3; z++) d.DrawRoundedRectangle(f(farben[z], (s + z * 2) % 3 == 1 ? 1 : .32), null, new Rect(s * 10.4, z * 7.5, 9.2, 6), 2, 2); } }

partial class Fenster {
    Border gesichter; DockPanel obenNamen; double spalteBreit = 300; bool liveFaehrt; // liveFaehrt: Die Spalten schieben sich gerade wieder zum Band zusammen
    static readonly Color cSong = F.C("#6C9BF5"), cLive = F.C("#B79CF2");
    static double ObenHoch { get { return Daumen.Hat ? 46 : 44; } }
    void GesichterMalen() {
        if (gesichter == null || studio == null) return; var r = Ui.Reihe(); bool eng = ActualWidth < 960; foreach (bool lv in new[] { false, true }) {
            bool l = lv, ja = l == LiveAn; var t = Ui.Fett(l ? "Live" : "Song", eng ? 14.5 : 16, ja ? F.Dunkel : F.Text2); t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.Margin = new Thickness(eng ? 6 : 9, 0, 0, 0);
            var b = Ui.Knopf(Ui.Reihe(new GesichtBild { Live = l, An = ja, VerticalAlignment = VerticalAlignment.Center }, t), () => Umschalten(l)); b.Height = Daumen.Hat ? 44 : 38; b.Padding = new Thickness(eng ? 9 : 14, 0, eng ? 10 : 16, 0); b.Tag = new CornerRadius(12); b.Background = ja ? F.Verlauf(F.Misch(l ? cLive : cSong, Colors.White, .22), l ? cLive : cSong, 90) : Brushes.Transparent; b.ToolTip = Tipp(l ? "Live: Tipp auf die Kacheln und spiel deinen Song selbst (Tabulator)" : "Song: Alles der Reihe nach, das Programm spielt ihn vor (Tabulator)"); r.Children.Add(b); }
        gesichter.Child = r; gesichter.Padding = new Thickness(Daumen.Hat ? 1 : 3); if (stimmungKnopf != null && stimmungKnopf.Child != null) StimmungZeigen(); }
    // Klappt in Live der Bausteinkasten ein, rücken Stimmung und Name an seine Stelle. Der Umschalter bleibt unter dem Zeiger stehen
    void ObenLegen(bool eingeklappt) {
        if (gesichter == null || obenNamen == null) return; Los(gesichter); Los(obenNamen); obenNamen.Width = eingeklappt ? spalteBreit : double.NaN; foreach (var e in eingeklappt ? new FrameworkElement[] { obenNamen, gesichter } : new FrameworkElement[] { gesichter, obenNamen }) { DockPanel.SetDock(e, Dock.Left); studioOben.Children.Add(e); } obenNamen.Margin = new Thickness(eingeklappt ? 0 : 10, 0, 0, 0); }
}
}
