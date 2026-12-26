// Rechte Maustaste auf Liedern, Sachen im Laden, im Schrank und im Zimmer. Alles hier geht auch mit der linken Taste, nur eben langsamer
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // Sucht von der getroffenen Stelle nach außen das Erste, wofür es ein Menü gibt
    bool RechtsKlick(DependencyObject o, Func<FrameworkElement, Point> wo) {
        for (; o != null; o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o)) {
            var e = o as FrameworkElement; if (e == null) continue; Eintrag[] l = null;
            if (e is Button && e.DataContext is LiedGriff) l = LiedMenue((LiedGriff)e.DataContext); else if (e is Grid && e.Tag is Stapel) l = SachenMenue((Stapel)e.Tag); else if (stube != null && e == stube.B && stube.B.Einrichten) l = ZimmerMenue();
            if (l != null) { Kontext.Zeige(e, wo(e), l); return true; } }
        return false; }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { base.OnMouseRightButtonDown(e); if (!e.Handled && RechtsKlick(e.OriginalSource as DependencyObject, x => e.GetPosition(x))) e.Handled = true; }

    Eintrag[] LiedMenue(LiedGriff g) {
        bool lieb = Lieb.Ist(Lieb.Lied(g.Datei)), eigen = Path.GetFullPath(g.Datei).StartsWith(Path.GetFullPath("Lieder/Eigene Songs"), StringComparison.OrdinalIgnoreCase); var name = Liedname(g.Datei).Replace(" - ", " – ");
        return new[] { Eintrag.Kopf(name.Length > 34 ? name.Substring(0, 32) + "…" : name), Eintrag.Neu("ph-piano-keys-fill", "Üben", () => g.Oeffnen("ueben")), Eintrag.Neu("ph-metronome-fill", "Mitspielen", () => g.Oeffnen("mitspielen")), Eintrag.Neu("ph-headphones-fill", "Nur anhören", () => g.Oeffnen("hoeren")), Eintrag.Strich,
            Eintrag.Neu("st-herz", lieb ? "Kein Favorit mehr" : "Zu den Favoriten", g.HerzDrehen), eigen ? Eintrag.Neu("ph-folder-open-bold", "Im Ordner zeigen", () => Zeiger.Start("explorer.exe", "/select,\"" + Path.GetFullPath(g.Datei) + "\"")) : null }.Where(x => x != null).ToArray(); }

    Eintrag[] SachenMenue(Stapel st) {
        bool lieb = Lieb.Ist(Lieb.Teil(st.D)), an = !st.D.IstMoebel && Laden.An(st.D.Platz) != null && Laden.An(st.D.Platz).Key == st.Jetzt.Key; bool raum = !st.ImLaden && stubeTab == "raum"; var steht = raum && st.D.IstMoebel ? stube.B.Moebel.FirstOrDefault(x => x.S.Key == st.Jetzt.Key) : null;
        var tun = st.ImLaden ? Eintrag.Neu("st-lupe-plus", "Genauer ansehen", st.Klick) : raum ? steht != null ? Eintrag.Neu("st-lupe-plus", "Im Zimmer zeigen", () => RaumNeu(st.Jetzt.Key)) : Eintrag.Neu("ph-plus-bold", st.D.IstMoebel ? "Ins Zimmer stellen" : "Aussuchen", st.Klick) : an ? Eintrag.Neu("ph-x-bold", "Ausziehen", st.Klick) : Eintrag.Neu("ph-check-bold", "Anziehen", st.Klick);
        return new[] { Eintrag.Kopf(st.D.Name), tun, steht != null ? Eintrag.Neu("ph-minus-bold", "Wegräumen", () => RaumWeg(steht), "Entf") : null, st.Farben.Count > 1 ? Eintrag.Neu("ph-shuffle-bold", "Nächste Farbe", () => st.FarbeNehmen(st.Farben[(st.Farben.FindIndex(x => x.Key == st.Jetzt.Key) + 1) % st.Farben.Count])) : null, st.HerzDrehen == null ? null : Eintrag.Neu("st-herz", lieb ? "Kein Favorit mehr" : "Zu den Favoriten", st.HerzDrehen) }.Where(x => x != null).ToArray(); }

    Eintrag[] ZimmerMenue() {
        var p = stube.B.Gewaehlt; if (p == null) return new[] { Eintrag.Neu("ph-arrow-counter-clockwise-bold", "Rückgängig", () => RaumZurueck(false), "Strg+Z", raumAlt.Count == 0), Eintrag.Weg("Alles wegräumen", RaumLeer, "", stube.B.Moebel.Count == 0) };
        var farben = MeineFarben(p.S.D); int i = farben.FindIndex(x => x.Key == p.S.Key);
        return new[] { Eintrag.Kopf(p.S.Name), farben.Count > 1 ? Eintrag.Neu("ph-shuffle-bold", "Nächste Farbe", () => RaumFarbe(p, farben[(i + 1) % farben.Count])) : null, p.S.D.Faerbbar ? Eintrag.Neu("st-tropfen", "Neu färben", () => FaerbeMoebel(p)) : null, Eintrag.Neu("ph-repeat-bold", "Spiegeln", () => RaumSpiegeln(p)), Eintrag.Neu("st-hoch", "Nach vorn", () => RaumEbene(p, 1)), Eintrag.Neu("st-runter", "Nach hinten", () => RaumEbene(p, -1)),
            Eintrag.Neu("ph-plus-bold", "Größer", () => RaumGroesse(p, 10), "", p.Prozent >= Platziert.Groesst), Eintrag.Neu("ph-minus-bold", "Kleiner", () => RaumGroesse(p, -10), "", p.Prozent <= Platziert.Kleinst), Eintrag.Strich, Eintrag.Weg("Wegräumen", () => RaumWeg(p), "Entf") }.Where(x => x != null).ToArray(); }

#if PROBE
    // ---------- Selbsttest ----------
    void ProbeRechtsklick(Action<string, bool> ok, Action<string> foto) {
        Func<FrameworkElement, bool> rechts = e => { UpdateLayout(); return RechtsKlick(e, x => new Point(x.ActualWidth / 2, x.ActualHeight / 2)); };
        ok("Lahmer Grafikchip wird erkannt, ein guter bleibt", Grafik.Probe());
        DeckeZu(); Wechsle("Songs"); UpdateLayout(); if (lied != null) { Zurueck(); UpdateLayout(); } var karte = songKarten.Values.OfType<Button>().Skip(4).First(); var g = (LiedGriff)karte.DataContext; bool vorher = Lieb.Ist(Lieb.Lied(g.Datei));
        ok("Rechtsklick auf ein Lied", rechts(karte) && Kontext.Offen); foto("rechts-lied"); ok("Favorit per Rechtsklick", Kontext.Klick(vorher ? "Kein Favorit mehr" : "Zu den Favoriten") && Lieb.Ist(Lieb.Lied(g.Datei)) != vorher && !Kontext.Offen); g.HerzDrehen();
        karte = songKarten.Values.OfType<Button>().Skip(4).First(); rechts(karte); ok("Anhören per Rechtsklick", Kontext.Klick("Nur anhören") && lied != null && modus == "hoeren"); Stopp(); modus = "ueben"; Zurueck();
        ZeigeTeestube(); StubeTab("laden"); UpdateLayout(); var st = Kinder(stubeSeite).OfType<Grid>().FirstOrDefault(x => x.Tag is Stapel); ok("Rechtsklick im Laden", st != null && rechts(st) && Kontext.Klick("Genauer ansehen") && schau != null); StubeTab("schrank"); UpdateLayout(); st = Kinder(stubeSeite).OfType<Grid>().FirstOrDefault(x => x.Tag is Stapel);
        if (st != null) { ok("Rechtsklick im Schrank", rechts(st)); foto("rechts-schrank"); Kontext.Zu(); } raumPlatz = "draussen"; StubeTab("raum"); ok("Draußen gibt es kein Möbelmenü", !rechts(stube.B)); raumPlatz = "boden"; StubeTab("raum"); BuehneLaden(); if (stube.B.Moebel.Count == 0) { stube.B.FreierPlatz(Laden.Besitz("boden").First()).Merke(); BuehneLaden(); } UpdateLayout(); stube.B.Gewaehlt = stube.B.Moebel.FirstOrDefault(); ok("Rechtsklick im Zimmer", rechts(stube.B)); foto("rechts-zimmer"); if (stube.B.Gewaehlt != null) { var p = stube.B.Gewaehlt; bool sp = p.Spiegel; ok("Spiegeln per Rechtsklick", Kontext.Klick("Spiegeln") && p.Spiegel != sp); RaumSpiegeln(p); } Kontext.Zu(); DeckeZu(); }
#endif
    static System.Collections.Generic.IEnumerable<DependencyObject> Kinder(DependencyObject o) { for (int i = 0, n = VisualTreeHelper.GetChildrenCount(o); i < n; i++) { var k = VisualTreeHelper.GetChild(o, i); yield return k; foreach (var t in Kinder(k)) yield return t; } }
}
}
