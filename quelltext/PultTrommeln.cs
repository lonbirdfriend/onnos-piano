// DJ-Set: Schlagzeug einspielen. Statt einer Klaviatur acht große Felder, auf jedem steht, was klingt und welche Taste vom Rechner es spielt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
class Trommelfeld : Tastbar {
    public class Fell { public int Ton; public string Name; public Color Farbe; } static Fell F_(int ton, string name, string farbe) { return new Fell { Ton = ton, Name = name, Farbe = F.C(farbe) }; }
    const string Rot = "#FF7A59", Gelb = "#FFC857", Rosa = "#FF8FD0", Blau = "#63B8F0", Gruen = "#6FD9C8", Lila = "#B88CFF", Wiese = "#A5DC86", Sand = "#E3C9A2";
    // Welche Trommel auf welcher Taste liegt, ist in jeder Klangdatei anders
    static readonly Dictionary<string, Fell[]> felle = new Dictionary<string, Fell[]> {
        { "Schlagzeug", new[] { F_(48, "Bassdrum", Rot), F_(50, "Snare", Gelb), F_(52, "Hi-Hat zu", Blau), F_(53, "Hi-Hat offen", Gruen), F_(64, "Tom tief", Lila), F_(61, "Tom hoch", Rosa), F_(58, "Becken", Wiese), F_(54, "Ride", Sand) } },
        { "Elektro-Drums", new[] { F_(48, "Bassdrum", Rot), F_(50, "Snare", Gelb), F_(63, "Klatschen", Rosa), F_(52, "Hi-Hat zu", Blau), F_(54, "Hi-Hat offen", Gruen), F_(61, "Tom", Lila), F_(55, "Becken", Wiese), F_(64, "Rassel", Sand) } },
        { "Trommeln der Welt", new[] { F_(63, "Trommel tief", Rot), F_(64, "Trommel hoch", Gelb), F_(69, "Darbuka tief", Rosa), F_(70, "Darbuka hell", Lila), F_(53, "Bongo tief", Blau), F_(52, "Bongo hoch", Gruen), F_(55, "Rassel", Wiese), F_(60, "Holz", Sand) } } };
    static readonly Fell[] ueblich = { F_(36, "Bassdrum", Rot), F_(38, "Snare", Gelb), F_(39, "Klatschen", Rosa), F_(42, "Hi-Hat zu", Blau), F_(46, "Hi-Hat offen", Gruen), F_(45, "Tom", Lila), F_(49, "Becken", Wiese), F_(70, "Rassel", Sand) };
    // null: kein Schlagzeug (auch Pauken nicht, die haben Töne), dann bleibt es bei der Klaviatur
    public static Fell[] Fuer(Instrument i) { Fell[] l; return i == null || i.Gruppe != "Trommeln" ? null : felle.TryGetValue(i.Name, out l) ? l : i.Bank == 128 ? ueblich : null; }
    // Die mittlere Reihe der Tastatur: A S D F G H J K
    public static readonly int[] Rechner = { 0, 2, 4, 5, 7, 9, 11, 12 };

    public Action<int, int> An; public Action<int> Aus; public Func<int, string> Buchstabe = i => null; public Fell[] Felle = ueblich; readonly DrawingVisual[] glanz = Enumerable.Range(0, 8).Select(i => new DrawingVisual { Opacity = 0 }).ToArray(); readonly double[] seit = Enumerable.Repeat(-9.0, 8).ToArray(); readonly bool[] war = new bool[8]; readonly Dictionary<int, int> halten = new Dictionary<int, int>(); double jetzt; string bild = "";
    public Trommelfeld() { foreach (var g in glanz) AddVisualChild(g); SizeChanged += (s, e) => bild = ""; }
    protected override int VisualChildrenCount { get { return glanz == null ? 0 : 8; } } protected override Visual GetVisualChild(int i) { return glanz[i]; }
    int Spalten { get { return ActualWidth >= 640 ? 8 : 4; } }
    public Rect Ort(int i) { double l = 7, rand = 10; int sp = Spalten, ze = 8 / sp; double w = (ActualWidth - 2 * rand - (sp - 1) * l) / sp, h = (ActualHeight - 8 - rand - (ze - 1) * l) / ze; return new Rect(rand + i % sp * (w + l), 8 + i / sp * (h + l), Math.Max(1, w), Math.Max(1, h)); }
    int Bei(Point q) { for (int i = 0; i < 8; i++) { var r = Ort(i); r.Inflate(3.5, 5); if (r.Contains(q)) return i; } return -1; }
    public override void Runter(int id, Point q) { int i = Bei(q); if (i < 0) return; Hoch(id, q); halten[id] = Felle[i].Ton; seit[i] = jetzt; An(Felle[i].Ton, 104); }
    public override void Hoch(int id, Point q) { int t; if (!halten.TryGetValue(id, out t)) return; halten.Remove(id); if (!halten.ContainsValue(t)) Aus(t); }
    // In jedem Bild: Was klingt, leuchtet, egal ob vom Finger, vom Rechner oder vom Keyboard
    public void Takt(double j, HashSet<int> unten) {
        jetzt = j; var b = string.Join("|", Felle.Select((f, i) => f.Name + Buchstabe(i)).ToArray()); if (b != bild) { bild = b; InvalidateVisual(); }
        for (int i = 0; i < 8; i++) { bool an = unten.Contains(Felle[i].Ton); if (an && !war[i]) seit[i] = j; war[i] = an; double g = Math.Max(an ? .4 : 0, .85 * (1 - (j - seit[i]) / .28)); if (g < .01) g = 0; if (Math.Abs(glanz[i].Opacity - g) > .005) glanz[i].Opacity = g; } }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 80 || h < 40) return; d.DrawRectangle(F.Nacht, null, new Rect(0, 0, w, h)); for (int i = 0; i < 8; i++) {
            var r = Ort(i); var f = Felle[i]; double rund = Math.Min(18, r.Height * .22); d.DrawRoundedRectangle(F.Pinsel(F.Misch(f.Farbe, Colors.Black, .35)), null, new Rect(r.X, r.Y + 3, r.Width, r.Height), rund, rund); d.DrawRoundedRectangle(F.Verlauf(F.Misch(f.Farbe, Colors.White, .28), f.Farbe, 90), null, new Rect(r.X, r.Y, r.Width, r.Height - 1), rund, rund);
            var t = Spr.T(f.Name); var bu = Buchstabe(i); bool zwei = bu != null && r.Height >= 58; double gr = Math.Max(12, Math.Min(20, r.Width * .145)), breit = Math.Min(r.Width - 12, StudioBild.Breite(t, gr)), my = r.Y + r.Height * (zwei ? .36 : .5); StudioBild.Passend(d, t, r.X + (r.Width - breit) / 2, my, gr, r.Width - 10, F.Dunkel);
            if (zwei) { double k = Math.Min(34, r.Height * .32), ky = r.Y + r.Height * .72; d.DrawRoundedRectangle(F.B("#2B0B1420"), null, new Rect(r.X + r.Width / 2 - k / 2, ky - k / 2, k, k), k * .28, k * .28); F.Schreibe(d, Spr.Roh(bu), r.X + r.Width / 2, ky, k * .56, F.Dunkel); }
            using (var g = glanz[i].RenderOpen()) g.DrawRoundedRectangle(F.B("#C8FFFFFF"), new Pen(Brushes.White, 3), new Rect(r.X + 1.5, r.Y + 1.5, r.Width - 3, r.Height - 4), rund, rund); } }
}

partial class Fenster {
    Trommelfeld trommeln; Instrument djFeldFuer, djVorher, djVonSelbst; bool TrommelnDa { get { return trommeln != null && trommeln.Visibility == Visibility.Visible; } }
    // Im DJ-Set liegt unten die Klaviatur oder, wenn ein Schlagzeug gewählt ist, die Trommelfelder. Auf dem Handy reichen zwei Oktaven, dafür trifft man sie. true: Die Felder stehen da
    bool djZwei; bool ZweiOktaven { get { return tab == "DJ-Set" && djEinspielen && ActualWidth < 1000 && !Geraet.Da; } }
    bool TrommelnZeigen() {
        var l = tab == "DJ-Set" && djEinspielen ? Trommelfeld.Fuer(aktuell) : null; if (djEinspielen) djFeldFuer = aktuell; if (djZwei != ZweiOktaven) { djZwei = ZweiOktaven; TastenZeigen(); }
        // Hat das Einspielen von selbst ein anderes Instrument geholt, kommt danach das alte wieder
        if (!djEinspielen && djVorher != null) { var v = djVorher; djVorher = null; if (aktuell == djVonSelbst && v != aktuell) Waehle(v, false); }
        if (l == null) { if (trommeln != null) trommeln.Visibility = Visibility.Collapsed; return false; }
        if (trommeln == null) { trommeln = new Trommelfeld { An = (m, v) => An(m, v), Aus = Aus, Buchstabe = i => nurFinger ? null : PcBuchstabe(pcAb + Trommelfeld.Rechner[i]) }; klavierPlatz.Children.Insert(0, trommeln); } trommeln.Felle = l; trommeln.Height = tasten.Height; trommeln.Visibility = Visibility.Visible; return true; }
    void DjEinspielInstrument(Instrument i) { if (i == null || i == aktuell) return; if (djVorher == null || aktuell != djVonSelbst) djVorher = aktuell; djVonSelbst = i; Waehle(i, false); }
    void TrommelTakt() { if (djEinspielen && djFeldFuer != aktuell && !pult.NimmtAuf) DjKastenZeigen("einspielen"); if (TrommelnDa) trommeln.Takt(Jetzt, tasten.Unten); }
    // Buchstaben vom Rechner, solange die Felder da stehen. true: war dafür
    bool TrommelTaste(KeyEventArgs e) {
        if (!TrommelnDa || fang != null) return false; int nr = PcNr(e.Key); if (nr < 0) return false; e.Handled = true; TastaturDa(); int i = Array.IndexOf(Trommelfeld.Rechner, nr); if (i < 0 || e.IsRepeat || pcTasten.ContainsKey(e.Key)) return true; int m = trommeln.Felle[i].Ton, alter = Environment.TickCount - e.Timestamp; pcTasten[e.Key] = m; An(m, 104, alter > 0 && alter < 300 ? alter : 0); return true; }
}
}
