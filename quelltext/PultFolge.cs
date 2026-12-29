// DJ-Set: welche Akkorde gelten. Eine von sechs Stimmungen oder eine eigene Folge aus vier Akkorden, fürs ganze Set oder nur für eine Zeile
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Studio {
    // Eine Zahl für beides: 0 bis 5 sind die Stimmungen, ab EigeneAb steckt eine eigene Folge darin (vier Akkorde, jeder 0 bis 5)
    internal const int EigeneAb = 1000; public static bool FolgeGilt(int n) { return n >= 0 && n < Stimmungen.Length || n >= EigeneAb && n < EigeneAb + 1296; }
    public static int[] Folge(int n) { if (n < Stimmungen.Length) return Stimmungen[n].Value; n -= EigeneAb; return new[] { n / 216 % 6, n / 36 % 6, n / 6 % 6, n % 6 }; }
    public static int FolgeNr(int[] f) { int s = Array.FindIndex(Stimmungen, x => x.Value.SequenceEqual(f)); return s >= 0 ? s : EigeneAb + ((f[0] * 6 + f[1]) * 6 + f[2]) * 6 + f[3]; }
    public string FolgeText(IEnumerable<int> f) { return string.Join("  ", f.Select(Akkord).ToArray()); }
}

partial class Fenster {
    string DjFolgeName(int reihe) { int n = pult.Szenen[reihe].Stimmung; return n < 0 ? "" : n < Studio.Stimmungen.Length ? Spr.T(Studio.Stimmungen[n].Key) : dj.FolgeText(Studio.Folge(n)); }
    void DjFolgeSetzen(int reihe, int n) { if (reihe < 0) dj.SetzeStimmung(n); else pult.Szenen[reihe].Stimmung = n; DjFertig(); }
    // reihe -1 = fürs ganze Set
    void DjAkkordMenue(FrameworkElement wo, Point p, int reihe) {
        int ist = reihe < 0 ? dj.Stimmung : pult.Szenen[reihe].Stimmung; var l = new List<Eintrag> { Eintrag.Kopf(reihe < 0 ? "Akkorde fürs ganze Set" : "Akkorde in dieser Zeile") }; Action<int> nimm = n => { dj.Merke(); DjFolgeSetzen(reihe, n); if (reihe < 0 && djKasten == "mehr") DjKastenZeigen("mehr"); };
        if (reihe >= 0) l.Add(new Eintrag { Symbol = ist < 0 ? "ph-check-bold" : null, Text = "Wie im ganzen Set", Taste = dj.FolgeText(dj.Harmonie.Take(4)), Tu = () => nimm(-1) }); for (int i = 0; i < Studio.Stimmungen.Length; i++) { int n = i; l.Add(new Eintrag { Symbol = ist == n ? "ph-check-bold" : null, Text = Studio.Stimmungen[n].Key, Taste = dj.FolgeText(Studio.Folge(n)), Tu = () => nimm(n) }); }
        bool eigen = ist >= Studio.Stimmungen.Length || reihe < 0 && ist < 0; l.Add(Eintrag.Strich); l.Add(Eintrag.Neu(eigen ? "ph-check-bold" : "st-stift", "Eigene Folge", () => DjFolgeZeigen(wo, p, reihe), eigen ? dj.FolgeText(ist < 0 ? dj.Harmonie.Take(4) : Studio.Folge(ist)) : "")); Kontext.Zeige(wo, p, l.ToArray()); }
    // Vier Plätze, sechs Akkorde. Jeder Tipp gilt sofort und rückt einen Platz weiter
    void DjFolgeZeigen(FrameworkElement wo, Point p, int reihe) {
        if (!dj.Spielt) dj.ProbeAus(); int ist = reihe < 0 ? -1 : pult.Szenen[reihe].Stimmung; var f = ist < 0 ? dj.Harmonie.Take(4).ToArray() : (int[])Studio.Folge(ist).Clone(); int platz = 0; bool gemerkt = false; var oben = Ui.Reihe(); var unten = Ui.Reihe(); Action malen = null;
        malen = () => { oben.Children.Clear(); unten.Children.Clear(); for (int i = 0; i < 4; i++) { int n = i; bool dran = i == platz; var k = Ui.Knopf(Ui.Spalte(Ui.Text(Spr.F("Takt {0}", i + 1), 12, dran ? F.Dunkel : F.Text2), Ui.Fett(Spr.Roh(dj.Akkord(f[i])), 20, dran ? F.Dunkel : F.Text)), () => { platz = n; malen(); }); foreach (TextBlock t in ((StackPanel)k.Content).Children) t.TextAlignment = TextAlignment.Center; k.Width = 82; k.Height = 62; k.Padding = new Thickness(0); k.Tag = new CornerRadius(14); k.Margin = new Thickness(0, 0, i < 3 ? 7 : 0, 0); k.Background = dran ? F.Sonne : F.B("#34506A"); oben.Children.Add(k); }
            for (int i = 0; i < 6; i++) { int a = i; var k = Ui.Knopf(Spr.Roh(dj.Akkord(i)), () => { if (!gemerkt) { gemerkt = true; dj.Merke(); } f[platz] = a; DjFolgeSetzen(reihe, Studio.FolgeNr(f)); platz = (platz + 1) % 4; malen(); }); k.Width = 52; k.Height = 48; k.FontSize = 17; k.Padding = new Thickness(0); k.Tag = new CornerRadius(12); k.Margin = new Thickness(0, 0, i < 5 ? 7.6 : 0, 0); bool ja = f[platz] == i; k.Background = ja ? F.Text : F.B("#34506A"); if (ja) k.Foreground = F.Dunkel; unten.Children.Add(k); } };
        malen(); var fe = Ui.Knopf("ph-check-bold", "Fertig", () => { DjBlaseZu(); if (reihe < 0 && djKasten == "mehr") DjKastenZeigen("mehr"); }, true); fe.Height = 44; fe.HorizontalAlignment = HorizontalAlignment.Right; var titel = Ui.Fett(reihe < 0 ? "Deine Akkorde" : "Deine Akkorde für diese Zeile", 17); var text = Ui.Text("Vier Takte im Kreis. Bass, Akkorde und Melodie gehen mit.", 13.5, F.Text2);
        DjBlaseAuf(Ui.Spalte(Ui.Rand(titel, 2, 0, 0, 2), Ui.Rand(text, 2, 0, 0, 10), oben, Ui.Rand(unten, 0, 9, 0, 11), fe), wo.TranslatePoint(p, djMitte)); }
}
}
