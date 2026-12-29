// DJ-Set: das Fenster „Sets“ mit den fertigen Sets, zum Reinhören und Auflegen, dazu ein neues Set aus jedem Paket und der Würfel für eine Zeile. Was in den Sets steckt, weiß PultSets.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Das Brett in klein. Beim Reinhören leuchtet die Zeile, die gerade läuft, im Takt
class SetBild : FrameworkElement {
    readonly FertigesSet s; readonly Brush hell = F.Pinsel(Colors.White), dunkel = F.Dunkel; public int Zeile = -1; public double Schlag; public bool Laedt;
    public SetBild(FertigesSet s, double gr) { this.s = s; Width = Height = gr; IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext d) {
        int n = StudioSets.Spuren; double l = ActualWidth * .032, w = (ActualWidth - l * (n - 1)) / n, puls = Math.Pow(1 - Schlag % 1, 2);
        for (int r = 0; r < n && r < s.Szenen.Count; r++) for (int i = 0; i < n; i++) { var k = s.Szenen[r].K[i]; bool an = r == Zeile && k != null; double g = an ? w * .06 * puls : 0; d.PushOpacity(an ? .72 + .28 * puls : k != null ? .3 : .09); d.DrawRoundedRectangle(an ? hell : dunkel, null, new Rect(i * (w + l) - g, r * (w + l) - g, w + 2 * g, w + 2 * g), w * .28, w * .28); d.Pop(); }
        double m = ActualWidth / 2, q = Math.Max(20, ActualWidth * .2); d.DrawEllipse(dunkel, null, new Point(m, m), q, q);
        if (Laedt) for (int i = 0; i < 3; i++) { d.PushOpacity(.35 + .65 * Math.Max(0, Math.Sin(Schlag * 5 - i))); d.DrawEllipse(hell, null, new Point(m + (i - 1) * q * .5, m), q * .14, q * .14); d.Pop(); }
        else if (Zeile >= 0) d.DrawRoundedRectangle(hell, null, new Rect(m - q * .34, m - q * .34, q * .68, q * .68), q * .12, q * .12);
        else { var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(m - q * .3, m - q * .46), true, true); c.LineTo(new Point(m + q * .52, m), true, false); c.LineTo(new Point(m - q * .3, m + q * .46), true, false); } d.DrawGeometry(hell, null, g); }
    }
}
partial class Fenster {
    // Haken: eigene gesicherte Sets oben im Fenster, das offene Set sichern, bevor ein anderes kommt, und wie ein Set aufs Brett kommt (Text, Name; false = lieber nicht)
    Func<FrameworkElement> djEigeneSets; Action djSichern; Func<string, string, bool> djAuflegen;
    void DjSetsAn() { djSets = SetsZeigen; djWuerfel = ZeileWuerfeln; }
    // Der Text für dj.Lies, wenn jemand das DJ-Set zum allerersten Mal aufmacht
    string ErstesSet() { var l = StudioSets.Alle(instrumente); return l.Count > 0 ? StudioSets.Text(l[0]) : StudioSets.Text(StudioSets.AusPaket(ErstesPaket, new Random(1))); }

    // ---------- Reinhören: vier Takte Strophe, vier Takte Drop. Das offene Set schläft so lange und bleibt, wie es ist ----------
    Studio setHoer; SetBild setHoerBild; DispatcherTimer setHoerWerk;
    void SetHoerAus() {
        if (setHoerWerk != null) setHoerWerk.Stop(); setHoerWerk = null; var b = setHoerBild; setHoerBild = null; if (b != null) { b.Zeile = -1; b.Laedt = false; b.InvalidateVisual(); } var s = setHoer; setHoer = null; if (s == null) return; s.Halt(); s.Schlafe(); s.Dispose(); if (dj != null && tab == "DJ-Set") dj.Wache(); }
    void SetHoeren(FertigesSet f, SetBild bild) {
        if (ImRaum) { Hinweis("ph-speaker-slash-fill", "Reinhören geht im Raum nicht, da läuft schon eure Musik.", cGelb); return; } bool aus = setHoerBild == bild; SetHoerAus(); if (aus) return; DjAn(); dj.Halt(); dj.Schlafe(); var s = new Studio(klang, true) { Such = StudioSuch, Metronom = false }; try { s.Lies(StudioSets.Text(f), true); } catch (Exception) { s.Dispose(); if (tab == "DJ-Set") dj.Wache(); return; }
        setHoer = s; setHoerBild = bild; bild.Laedt = true; bild.Zeile = -1; s.P.Auto = false; s.Los(); int eins = Szene(f, "Strophe", 0), zwei = Szene(f, "Drop", f.Szenen.Count - 1); bool los = false; double seit = Jetzt; var u = setHoerWerk = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        u.Tick += (o, e) => { if (setHoer != s) { u.Stop(); return; } if (!Program.Test && !bild.IsVisible || Jetzt - seit > 90) { SetHoerAus(); return; }
            if (!los) { bild.Schlag = Jetzt - seit; if (s.Bereit) { los = true; s.P.Starte(eins); s.P.Starte(zwei, 16); bild.Laedt = false; bild.Zeile = eins; } bild.InvalidateVisual(); return; }
            double p = s.P.Schlag; if (p >= 32) { SetHoerAus(); return; } bild.Schlag = p; bild.Zeile = p < 16 ? eins : zwei; bild.InvalidateVisual(); }; u.Start(); }
    static int Szene(FertigesSet f, string name, int sonst) { int i = f.Szenen.FindIndex(x => x.Name == name); return i < 0 ? sonst : i; }

    // ---------- Auflegen ----------
    void SetAuflegen(FertigesSet f, string sagt) {
        if (ImRaum) { SetHoerAus(); RaumTausch(() => StudioSets.Text(f), Spr.T(f.Name)); return; } SetHoerAus(); DeckeZu(); DjAn(); if (tab != "DJ-Set") Wechsle("DJ-Set"); var alt = dj.Text(); bool leer = dj.Bausteine.Count == 0; dj.Halt(); var t = StudioSets.Text(f);
        if (djAuflegen != null) { if (!djAuflegen(t, Spr.T(f.Name))) return; } else { if (djSichern != null) djSichern(); dj.Merke(); try { dj.Lies(t, true); } catch (Exception e) { dj.Lies(alt); Hinweis("ph-x-bold", Spr.F("Das Set ließ sich nicht öffnen. {0}", e.Message), cRot); return; } dj.Geaendert = true; DjNeu(); }
        Hinweis(f.Symbol, sagt, f.Farbe, leer ? null : "Zurück", leer ? (Action)null : () => { dj.Halt(); dj.Merke(); dj.Lies(alt); DjNeu(); }); if (!Program.Test) pult.Starte(0); }
    void PaketAuflegen(Paket p) { SetAuflegen(StudioSets.AusPaket(p, zufall), Spr.F(new[] { "{0}, frisch gemischt. Tipp auf die Kacheln.", "Ein neues Set aus {0}. Viel Spaß!" }[zufall.Next(2)], Spr.T(p.Name))); }
    void BrettLeeren() { SetHoerAus(); DeckeZu(); DjAn(); if (dj.Bausteine.Count > 0) DjLeeren(); }

    // ---------- Eine Zeile würfeln ----------
    void ZeileWuerfeln(int reihe) {
        if (dj == null || reihe < 0 || reihe >= Studio.Pult.Reihen) return; var alt = dj.Text(); dj.Merke(); int n = StudioSets.Wuerfle(dj, reihe, zufall, djDarf); if (n == 0) { if (!ImRaum) dj.Lies(alt); DjNeu(); Hinweis("st-wuerfel", "Hier liegt nur Eigenes, das bleibt.", cGelb); return; }
        dj.Neu(); DjNeu(); Hinweis("st-wuerfel", new[] { "Neu gemischt.", "Und jetzt so.", "Mal was anderes." }[zufall.Next(3)], cGelb, "Zurück", () => { if (ImRaum) { DjZurueck(false); return; } dj.Merke(); dj.Lies(alt); DjNeu(); }); }

    // ---------- Das Fenster ----------
    static Brush SetGrund(Color c) { return F.Verlauf(F.Misch(c, Colors.White, .22), F.Misch(c, F.C("#0B1420"), .1), 60); }
    FrameworkElement SetKarte(FertigesSet f, double b) {
        double h = 142, bild = b < 250 ? 88 : 112; var g = new Grid { Width = b, Height = h }; var auf = new Button { Padding = new Thickness(0), Tag = new CornerRadius(18), Background = SetGrund(f.Farbe), HorizontalContentAlignment = HorizontalAlignment.Left }; auf.Click += (o, e) => SetAuflegen(f, Spr.F("{0} liegt auf. Tipp auf die Kacheln.", Spr.T(f.Name)));
        var innen = new Grid { Width = b, Height = h }; double tb = b - bild - 38; var name = Ui.Fett(f.Name, 17, F.Dunkel); name.TextWrapping = TextWrapping.Wrap; name.LineHeight = 21; name.MaxHeight = 46; name.Width = tb; var satz = Ui.Text(f.Satz, 12.5, F.Dunkel); satz.TextWrapping = TextWrapping.Wrap; satz.LineHeight = 16; satz.MaxHeight = 52; satz.Width = tb; satz.Opacity = .82; satz.Margin = new Thickness(0, 3, 0, 0); var t = Ui.Spalte(name, satz); t.HorizontalAlignment = HorizontalAlignment.Left; t.VerticalAlignment = VerticalAlignment.Top; t.Margin = new Thickness(14, 10, 0, 0); innen.Children.Add(t);
        var bpm = Ui.Fett(Spr.Roh(f.Bpm.ToString("0")), 13, F.Dunkel); bpm.Opacity = .72; bpm.VerticalAlignment = VerticalAlignment.Center; var unten = Ui.Reihe(Ui.Zeichen(f.Symbol, 20, F.Dunkel), Ui.Rand(bpm, 7, 0, 0, 0)); unten.VerticalAlignment = VerticalAlignment.Bottom; unten.HorizontalAlignment = HorizontalAlignment.Left; unten.Margin = new Thickness(14, 0, 0, 9); innen.Children.Add(unten); auf.Content = innen; auf.ToolTip = Tipp("Aufs Brett legen"); g.Children.Add(auf);
        var sb = new SetBild(f, bild); var hoer = new Button { Content = sb, Width = bild + 12, Height = bild + 12, Padding = new Thickness(0), Tag = new CornerRadius(14), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), ToolTip = Tipp("Reinhören") }; hoer.Click += (o, e) => SetHoeren(f, sb); g.Children.Add(hoer); return g; }
    FrameworkElement PaketKnopf(string symbol, string name, Color? farbe, double b, Action tu) {
        bool voll = farbe != null; var vorn = voll ? (Brush)F.Dunkel : F.Text; var n = Ui.Fett(name, 13.5, vorn); n.TextTrimming = TextTrimming.CharacterEllipsis; n.TextWrapping = TextWrapping.NoWrap; n.MaxWidth = b - 46; n.VerticalAlignment = VerticalAlignment.Center; var k = new Button { Width = b, Height = 48, Padding = new Thickness(12, 0, 2, 0), Tag = new CornerRadius(14), HorizontalContentAlignment = HorizontalAlignment.Left, Content = Ui.Reihe(Ui.Zeichen(symbol, 22, vorn), Ui.Rand(n, 8, 0, 0, 0)), Margin = new Thickness(0, 0, 9, 9) }; if (voll) k.Background = SetGrund(farbe.Value); else { k.Background = Brushes.Transparent; k.BorderBrush = F.B("#4A627A"); k.BorderThickness = new Thickness(2); } k.Click += (o, e) => tu(); return k; }
    void SetsZeigen() {
        if (RaumGast()) return; DjAn(); HinweisWeg(); double platz = Math.Min(880, ((FrameworkElement)Content).ActualWidth - 48) - 72 - 14; int je = platz >= 770 ? 3 : platz >= 480 ? 2 : 1; double kb = Math.Floor(platz / je) - 10, pb = Math.Floor(platz / Math.Max(2, Math.Floor(platz / 150))) - 9; var s = Ui.Spalte(Ui.Rand(Ui.Fett("Welches Set soll es sein?", 26), 0, 0, 44, 4)); var u = Ui.Text(djSichern != null || djAuflegen != null ? "Kreis: reinhören. Karte: auflegen. Was gerade auf dem Brett liegt, wird vorher gesichert." : "Kreis: reinhören. Karte: auflegen.", 15, F.Text2); u.TextWrapping = TextWrapping.Wrap; s.Children.Add(Ui.Rand(u, 0, 0, 0, 14)); Action<string> kopf = x => s.Children.Add(Ui.Rand(Ui.Fett(x, 18), 0, 12, 0, 8));
        var eigene = djEigeneSets == null ? null : djEigeneSets(); if (eigene != null) { kopf("Deine Sets"); s.Children.Add(eigene); kopf("Fertige Sets"); } var w = new WrapPanel(); foreach (var f in StudioSets.Alle(instrumente)) { var k = SetKarte(f, kb); k.Margin = new Thickness(0, 0, 10, 10); w.Children.Add(k); } s.Children.Add(w);
        kopf("Aus einem Paket"); var v = Ui.Text("Ein Tipp, und ein neues Set liegt auf. Jedes Mal ein anderes.", 15, F.Text2); v.TextWrapping = TextWrapping.Wrap; s.Children.Add(Ui.Rand(v, 0, -4, 0, 12)); var q = new WrapPanel(); foreach (var p in StudioPakete.Alle(instrumente).Where(StudioSets.Taugt).OrderBy(x => PaketGruppe(x.Kurz)).ThenBy(x => PaketPlatz(x.Kurz))) { var e = p; q.Children.Add(PaketKnopf(e.Symbol, e.Name, e.Farbe, pb, () => PaketAuflegen(e))); } s.Children.Add(q); kopf("Ganz von vorn"); s.Children.Add(Ui.Reihe(PaketKnopf("ph-plus-bold", "Leeres Brett", null, Math.Max(190, pb), BrettLeeren)));
        Decke(s, 880); }
}
}
