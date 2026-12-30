// Klänge im Kasten links, neben den Bausteinen: die zwölf eingebauten und „Meine Klänge“. Antippen spielt sie vor, das Plus oder ein Zug herüber gibt sie einer Spur
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class Regal { public Func<Muster, Color?> KlangFarbe = m => null; }
partial class Zeitstrahl {
    // Wohin ein Klang gerade gezogen wird: die Spur unter dem Zeiger, Spuren.Count für die freie Fläche darunter und „+ Spur“, sonst -1
    public int KlangZiel = -1; public int KlangBei(Point p) { if (p.X < 0 || p.Y < 0 || p.X > ActualWidth || p.Y > ActualHeight) return -1; double top = Lineal + Akkordzeile; if (p.Y < top) return p.X < Kopf ? s.Spuren.Count : -1; int n = SpurBei(p.Y); return n >= 0 && n < s.Spuren.Count && p.Y < top + Spurhoehe ? n : s.Spuren.Count; }
    public void ZeigeZiel(int n) { if (n == KlangZiel) return; KlangZiel = n; InvalidateVisual(); }
    void MaleZiel(DrawingContext d) { if (KlangZiel < 0) return; bool neu = KlangZiel >= s.Spuren.Count; var r = neu ? new Rect(1, 1, Kopf - 51, Lineal + Akkordzeile - 6) : new Rect(1, Y(KlangZiel) + 2, ActualWidth - 2, Zeile - 4); d.DrawRoundedRectangle(F.Zart(F.Sonne, .1), new Pen(F.Sonne, 2.5), r, 9, 9); } }

partial class Fenster {
    const int KlangSorte = 7; static readonly Color cKlangSorte = F.C("#FF8FD0"); readonly Dictionary<string, MeinKlang> klangTafel = new Dictionary<string, MeinKlang>(); readonly Dictionary<string, Muster> klangKacheln = new Dictionary<string, Muster>(); string klangWill;
    MeinKlang Klanglich(Muster m) { MeinKlang k; return m != null && m.Id != null && klangTafel.TryGetValue(m.Id, out k) ? k : null; }
    static Color KlangKachelFarbe(MeinKlang k) { return k.Mit.Synth != null ? KlangFeld.FarbeVon(k.Mit.Synth.Art) : F.Gruppe(k.Mit.Gruppe); }
    // Ein paar Töne, die zur Klangart passen: ein Bass brummt, eine Fläche legt sich hin, der Rest tupft
    static List<LNote> KlangToene(Instrument i) {
        Func<string, List<LNote>> l = z => z.Split(' ').Select(x => x.Split(',')).Select(x => new LNote { T = int.Parse(x[0]) / 4.0, D = int.Parse(x[1]) / 4.0, M = int.Parse(x[2]), V = 96 }).ToList(); if (i.Gruppe == StudioKasten.Trommeln) return l("0,1,36 4,1,38 8,1,36 10,1,36 12,1,38 0,1,42 2,1,42 4,1,42 6,1,42 8,1,42 10,1,42 12,1,42 14,1,42");
        switch (i.Synth == null ? "" : i.Synth.Art) { case "bass": return l("0,3,36 4,2,36 6,2,43 8,3,36 12,2,41 14,2,43"); case "flaeche": return l("0,15,57 0,15,60 0,15,64"); case "effekt": return l("0,14,60"); } return l("0,2,60 2,2,64 4,2,67 6,4,72 10,2,67 12,4,64"); }
    Muster KlangKachelMuster(string id, string name, MeinKlang k) { klangTafel[id] = k; Muster m; if (klangKacheln.TryGetValue(id, out m) && m.Mit.Name == k.Mit.Name && m.Mit.Datei == k.Mit.Datei) return m; return klangKacheln[id] = new Muster { Id = id, Name = name, Art = k.Mit.Gruppe == StudioKasten.Trommeln ? "beat" : "melodie", Sorte = "synth", Mit = k.Mit, Lang = 4, Noten = KlangToene(k.Mit) }; }
    void KlangRegalNeu() { if (sorteWahl == KlangSorte) RegalFuellen(false); }
    void KlangRegalFuellen(bool vonOben) {
        klangTafel.Clear(); var w = suchText.Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); Func<string, bool> sucht = n => w.All(x => n.ToLowerInvariant().Contains(x)); var l = new List<RegalTeil>(); Action<string, IEnumerable<Muster>> teil = (t, ms) => { var da = ms.ToList(); if (da.Count > 0) l.Add(new RegalTeil { Titel = t, Farbe = cKlangSorte, M = da }); };
        var meine = SynthWerk.Namen.Where(sucht).Select(n => new { n, k = SynthWerk.Meiner(n, StudioSuch) }).Where(x => x.k != null).Select(x => KlangKachelMuster("*m" + x.n, x.n, x.k)).ToList(); teil("Meine Klänge", meine); teil("Klänge", SynthWerk.Alle.Where(i => sucht(Anzeige.Von(i))).Select(i => KlangKachelMuster("*k" + i.Name, i.Name, new MeinKlang { Name = i.Name, Mit = i }))); bausteinRegal.Leer = "Nichts gefunden.\nVersuch es kürzer."; bausteinRegal.Setze(l, vonOben); }

    // Beim ersten Mal wird ein Klang nebenher gebaut. Kommt er zu spät, weil schon ein anderer angetippt ist, bleibt er still
    void KlangAnhoeren(Muster m) {
        if (studio.ProbeLaeuft && studio.Probe != null && studio.Probe.Id == m.Id) { klangWill = null; studio.ProbeAus(); return; } if (studio.NimmtAuf) return; klangWill = m.Id; var i = m.Mit; SynthBau.Vorbereiten(i, () => Dispatcher.BeginInvoke(new Action(() => { if (klangWill != m.Id || tab != "Studio" || studio.NimmtAuf) return; klangWill = null; if (i.Fehlt) { Hinweis("st-mikro", "Dieser Klang ist weg.", cGelb); return; } studio.Hoere(m, false, i); }))); }
    int KlangUnter(Point p) { if (LiveAn) { var q = ((FrameworkElement)Content).TranslatePoint(p, live); return live.KlangBei(q); } return strahl.KlangBei(((FrameworkElement)Content).TranslatePoint(p, strahl)); }
    int klangZieht = -1; void KlangZiehen(Muster m, Point p, double griff) { if (studio.NimmtAuf) return; klangZieht = KlangUnter(p); strahl.ZeigeZiel(LiveAn ? -1 : klangZieht); GeistZeigen(m, p, griff); if (studioGeist != null) studioGeist.Background = F.Pinsel(KlangKachelFarbe(Klanglich(m) ?? new MeinKlang { Mit = m.Mit })); }
    void KlangZugEnde(Muster m) { int n = klangZieht; klangZieht = -1; GeistZeigen(null, new Point(), 0); strahl.ZeigeZiel(-1); if (m != null && n >= 0) KlangAuf(m, n); }
    // Mit dem Plus: auf die gewählte Spur, sonst auf eine freie
    void KlangAuf(Muster m, int n) {
        var k = Klanglich(m); if (k == null || studio.NimmtAuf) return; klangWill = null; studio.ProbeAus(); bool gemerkt = false; if (n < 0 || n >= studio.Spuren.Count) { n = Enumerable.Range(0, studio.Spuren.Count).Where(x => studio.Bausteine.All(b => b.Spur != x) && studio.Spuren[x].Mit == null && studio.Spuren[x].Set == null).DefaultIfEmpty(-1).First(); if (n < 0) { if (studio.Spuren.Count >= Studio.MaxSpuren) { Hinweis("ph-stack-fill", "Alle Spuren sind belegt. Mach erst eine frei.", cGelb); return; } studio.Merke(); gemerkt = true; studio.Spuren.Add(new StudioSpur()); n = studio.Spuren.Count - 1; } }
        int vorher = klangSpur; klangSpur = n; if (!KlangNimm(k.Mit, k.Dreh, k.Dumpf, gemerkt)) { klangSpur = vorher; return; } bool leer = studio.Bausteine.All(b => b.Spur != n); strahl.Waehle(null); strahl.SpurWahl = n; if (live != null) { live.Wahl = n; live.Neu(); } strahl.ZeigeSpur(n); SpurAufTasten(n); if (feldArt != null && feldArt != "noten") { feldSpur = -9; FeldZeigen("klang", n); } StudioNeu();
        if (leer) { tastenWahl = true; StudioTasten(); FussPassen(); } Hinweis(k.Mit.Symbol, leer ? Spr.F("„{0}“ liegt auf den Tasten. Spiel los!", Anzeige.Von(m)) : Spr.F("Die Spur klingt jetzt nach „{0}“.", Anzeige.Von(m)), KlangKachelFarbe(k)); }
    Eintrag[] KlangRegalMenue(Muster m) { var na = m.Name; bool mein = m.Id.StartsWith("*m"); return new[] { Eintrag.Kopf(Anzeige.Von(m)), Eintrag.Neu("ph-play-fill", "Anhören", () => KlangAnhoeren(m)), Eintrag.Neu("ph-plus-bold", "Auf die Spur legen", () => KlangAuf(m, strahl.SpurWahl)), mein ? Eintrag.Strich : null, mein ? Eintrag.Neu("st-stift", "Umbenennen …", () => KlangNennen(na)) : null, mein ? Eintrag.Weg("Löschen", () => KlangLoeschen(na)) : null }.Where(x => x != null).ToArray(); }
}
}
