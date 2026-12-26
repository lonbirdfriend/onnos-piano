// Tonleitern und Blues: eigene Sammlung neben dem Lernweg, freies Spiel in Lektionen (mit und ohne Band), Folgen zum Vorspielen
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    // ---------- Nachgereichte Lektionen (k-) ----------
    // Wer im Lernweg schon weiter ist, wird nicht zurückgeschickt: Ist die nächste ältere Lektion geschafft, zählt eine neue davor nicht als offen
    static bool Nachgereicht(Lek l) { return l.Id.StartsWith("k-"); }
    static bool Vorbei(Lek l) { if (!Nachgereicht(l)) return false; var n = lektionen.SkipWhile(x => x != l).FirstOrDefault(x => !Nachgereicht(x)); return n != null && Fertig(n); }
    static Lek NaechsteLektion() { return lektionen.FirstOrDefault(l => !Fertig(l) && !Vorbei(l)) ?? lektionen.FirstOrDefault(l => !Fertig(l)); }
    static bool StufeVoll(int stufe) { return lektionen.Where(l => l.Stufe == stufe).All(l => Fertig(l) || Vorbei(l)); }

    // ---------- Sammlung: alles zu Tonleitern und Blues auf einer Seite ----------
    const string sammelTitel = "Tonleitern und Blues";
    static readonly string[][] sammlung = {
        new[] { "Fünf Töne", "impro", "k-fuenfdur", "k-fuenfmoll" },
        new[] { "Dur", "leiter", "t-daumen", "k-bauplan", "t-gdur", "t-fdur", "k-bdur", "s8-ddur", "t-ddur" },
        new[] { "Moll", "k-durmoll", "k-dmoll", "s6-amoll", "t-emoll", "k-gmoll" },
        new[] { "Mit eigener Farbe", "k-vampir", "k-dorisch", "k-mixo", "k-ganzton", "s8-chromatik" },
        new[] { "Blues", "k-bluenote", "s7-boogie", "e-blues", "k-bluesa", "k-bluesfrage", "k-blueslauf" } };
    static IEnumerable<Lek> Gesammelt(string[] gruppe) { return gruppe.Skip(1).Select(id => lektionen.FirstOrDefault(l => l.Id == id)).Where(l => l != null); }
    // Kurzer Weg dorthin, gleich neben den Stufen
    Button SammelKnopf() { var b = Ui.Knopf(sammelTitel, () => { LernVon(sammelTitel); ZeigeSammlung(); }); b.FontSize = 13.5; b.Padding = new Thickness(11, 6, 11, 6); b.Margin = new Thickness(0, 0, 6, 6); b.Tag = new CornerRadius(10); b.Background = F.Hoch; b.Foreground = F.Sonne; return b; }
    Lek[] reihe; // Reihenfolge der Sammlung, solange man von dort übt; sonst null
    Lek Danach(Lek l) { var r = reihe ?? lektionen; int i = Array.IndexOf(r, l); return i >= 0 && i + 1 < r.Length ? r[i + 1] : null; }
    void ZeigeSammlung() {
        Stopp(); heute = null; lernZurueck = ZeigeSammlung; reihe = sammlung.SelectMany(Gesammelt).ToArray(); var s = new StackPanel(); int gr = 0;
        foreach (var g in sammlung) { var f = farben[(gr++ * 3 + 1) % farben.Length]; var ab = Ui.Fett(g[0], 20); ab.Margin = new Thickness(2, gr == 1 ? 0 : 12, 0, 10); s.Children.Add(ab); var w = new WrapPanel(); s.Children.Add(w);
            foreach (var l in Gesammelt(g)) { var x = l; bool da = Fertig(l); var k = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = da ? F.Gut : F.Pinsel(f), Child = Ui.Zeichen(da ? "ph-check-bold" : "ph-music-note-fill", 18, F.Dunkel) }; var b = LernKarte(k, l.Titel, l.Info, null, () => Beginne(x), false, 300, 76); b.ToolTip = Ui.Text(Spr.F("Stufe {0}: {1}", l.Stufe, Spr.T(stufen[l.Stufe - 1])), 13, F.Dunkel); w.Children.Add(Dort(b, l.Id, false)); }
            if (g[0] == "Blues") { var st = Uebung.Stile.First(x => x.Name == "Blues"); w.Children.Add(LernKarte(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = F.Hoch, Child = Ui.Zeichen("ph-guitar-fill", 20, F.Text) }, "Blues mit Band", "Die Band spielt, du schimpfst", null, () => Uebe(Uebung.Begleitung(st), new Vorgabe { Titel = Spr.F("Band: {0}", Spr.T("Blues")), Text = "Die gelben Tasten passen immer. Spiel, was dir einfällt.", Frei = true, Modus = "hoeren", Skala = st.Skala, Akkorde = st.Akkorde, Zurueck = ZeigeSammlung }), false, 300, 76)); }
            if (g[0] == "Dur") w.Children.Add(LernKarte(new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), Background = F.Hoch, Child = Ui.Zeichen("ph-stairs-fill", 20, F.Text) }, Spr.T("Rauf und runter", "leiter"), "Jede Leiter zum Üben, auch Moll", null, () => { LernVon("Tonleitern"); ZeigeLeitern(); }, false, 300, 76)); }
        Unterseite(sammelTitel, "Such dir aus, was gut klingt. Wo du anfängst, ist egal.", s);
    }

    // ---------- Freies Spiel in einer Lektion ----------
    // "Stil" oder "Stil Akkord Akkord ...": die Stile stehen bei „Mit Band spielen“
    static Uebung.Stil BandAus(string text) {
        var t = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var a = Uebung.Stile.First(x => x.Name == t[0]); if (t.Length == 1) return a;
        return new Uebung.Stil { Name = a.Name, Info = a.Info, Bpm = a.Bpm, Akkorde = t.Skip(1).ToArray(), Skala = a.Skala, Flaeche = a.Flaeche, Bass = a.Bass, Kick = a.Kick, Snare = a.Snare, Hut = a.Hut, Nachschlag = a.Nachschlag }; }
    void FreiMitBand(Lek l, int k, Schr s) { var st = BandAus(s.Band); Uebe(Uebung.Begleitung(st), new Vorgabe { Titel = l.Titel, Text = s.Text, Frei = true, Modus = "hoeren", Skala = s.Ziel.Select(m => m % 12).Distinct().ToArray(), Akkorde = st.Akkorde, Weiter = () => { Stopp(); lektion = l; nr = k + 1; SchrittStart(); } }); }
    void FreiLeuchten(Schr s) { for (int m = Ton.Von; m <= Ton.Bis; m++) if (s.Ziel.Any(x => x % 12 == m % 12)) tasten.Ziele[m] = skalaFarbe; }

    // ---------- Eine Tonfolge vorspielen ----------
    DispatcherTimer hoerUhr;
    void FolgeStumm() { foreach (var m in vorklang) klang.Aus(0, m); vorklang.Clear(); }
    void FolgeHoeren() {
        if (hoerUhr != null) hoerUhr.Stop(); FolgeStumm(); var l = lektion; int k = nr, p = pos, i = 0; if (l == null || wartet) return; var s = l.S[k]; hoerUhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) }; var u = hoerUhr;
        u.Tick += (o, e) => { bool gilt = lektion == l && nr == k && pos == p && !wartet && lied == null; if (!gilt) { u.Stop(); if (hoerUhr == u) { hoerUhr = null; FolgeStumm(); } return; }
            FolgeStumm(); if (i >= s.Ziel.Length) { u.Stop(); hoerUhr = null; ZeigeSchritt(); return; } u.Interval = TimeSpan.FromMilliseconds(i == s.Ziel.Length - 1 ? 900 : 380); int m = s.Ziel[i++], t = klang.Ton(m); klang.An(0, t, 86); vorklang.Add(t); tasten.Ziele.Clear(); tasten.Ziele[m] = F.Rechts; tasten.InvalidateVisual(); }; u.Start();
    }

    // ---------- Prüfungen ----------
    static void PruefeFrei(Schr s, string w, List<string> klagen) {
        if (s.Ziel == null || s.Ziel.Length < 3) klagen.Add(w + ": ziel mit mindestens drei Tönen fehlt"); if (s.Band == null && s.Anzahl < 3) klagen.Add(w + ": band oder anzahl fehlt"); if (s.Band == null) return;
        try { var st = BandAus(s.Band); foreach (var a in st.Akkorde) { if (!System.Text.RegularExpressions.Regex.IsMatch(a, "^[A-H](m|7|m7)?$")) klagen.Add(w + ": Akkord " + a); Uebung.Akkord(a); } } catch (Exception) { klagen.Add(w + ": Band " + s.Band + " gibt es nicht"); } }
    static void PruefeNamen(Schr s, string w, List<string> klagen) {
        if (s.Namen == null) return; if (s.Ziel == null || s.Namen.Length != s.Ziel.Length) { klagen.Add(w + ": namen und ziel verschieden lang"); return; }
        for (int i = 0; i < s.Namen.Length; i++) try { if (Uebung.N('r', s.Namen[i].ToLower() + "4")[0].M % 12 != s.Ziel[i] % 12) klagen.Add(w + ": " + s.Namen[i] + " ist nicht die Taste " + s.Ziel[i]); } catch (Exception) { klagen.Add(w + ": Tonname " + s.Namen[i]); } }

#if PROBE
    // Freier Schritt im Oberflächentest: Die Band läuft im Kreis, die gelben Tasten stimmen. Danach weiter wie mit dem Knopf
    bool ProbeFrei() {
        var v = vorgabe; var s = lektion.S[nr]; Start(); bool gut = laeuft; int rund = 0; for (int i = 0; i < 1200 && rund == 0; i++) { laeuft = true; double t0 = T; Schritt(.05); if (T < t0 - 1) rund++; } gut = gut && lied != null && rund == 1 && !fertig; Zeichne();
        for (int m = Ton.Von; m <= Ton.Bis; m++) gut = gut && tasten.Ziele.ContainsKey(m) == s.Ziel.Any(x => x % 12 == m % 12); gut = gut && akkordFelder != null && akkordFelder.Length == BandAus(s.Band).Akkorde.Length; v.Weiter(); return gut; }
    void ProbeTonleitern(Action<string, bool> ok, Action<string> foto) {
        // Alle neuen Lektionen Schritt für Schritt ansehen
        var neue = lektionen.Where(Nachgereicht).ToArray(); ok(neue.Length + " Lektionen zu Tonleitern und Blues", neue.Length == 15); ok("Alle Töne auf 49 Tasten, ohne Oktavtaste", neue.SelectMany(l => l.S).All(s => (s.Ziel ?? new int[0]).Concat(Uebung.N('r', s.R ?? "").Concat(Uebung.N('l', s.L ?? "")).Select(n => n.M)).All(m => m >= Ton.Min && m <= Ton.Max)));
        foreach (var l in neue) for (int i = 0; i < l.S.Length; i++) { Beginne(l); nr = i; SchrittStart(); if (lied != null && l.S[i].Art == "frei") { Start(); laeuft = true; for (int j = 0; j < 30; j++) Schritt(.05); } UpdateLayout(); foto("leiter-" + l.Id + "-" + (i + 1)); Stopp(); }
        // Vorspielen: Töne klingen der Reihe nach, ein eigener Ton bricht ab
        Beginne(lektionen.First(x => x.Id == "k-fuenfdur")); FolgeHoeren(); ok("Folge lässt sich vorspielen", hoerUhr != null); LektionTon(60); ok("Beim Spielen geht die Lektion normal weiter", pos == 1); Stopp(); if (hoerUhr != null) { hoerUhr.Stop(); hoerUhr = null; }
        var gm = lektionen.First(x => x.Id == "k-gmoll"); Beginne(gm); nr = 1; SchrittStart(); UpdateLayout(); var worte = Alle<TextBlock>(this).Select(t => t.Text).ToList(); ok("g-Moll zeigt Es und Fis", worte.Contains(Ton.Zeig("Es")) && worte.Contains(Ton.Zeig("Fis")) && !worte.Contains(Ton.Zeig("Dis"))); Stopp();
        // Sammlung: öffnen, üben, zurück an dieselbe Stelle, Reihenfolge der Sammlung
        Wechsle("Lernen"); UpdateLayout(); Druck(Alle<Button>(dieseRolle).First(b => Alle<TextBlock>(b).Any(t => t.Text == Spr.T(sammelTitel)))); UpdateLayout(); ok("Sammlung geöffnet, jede neue Lektion ist drin", dieseSeite == "lernen:" + sammelTitel && neue.All(l => reihe.Contains(l)) && reihe.Distinct().Count() == reihe.Length && reihe.Length == sammlung.Sum(g => g.Length - 1)); foto("sammlung");
        dieseRolle.ScrollToBottom(); UpdateLayout(); foto("sammlung-unten"); double h0 = dieseRolle.VerticalOffset; var blues = lektionen.First(x => x.Id == "k-bluesa"); Druck(Alle<Button>(dieseRolle).First(b => Alle<TextBlock>(b).Any(t => t.Text == blues.Titel))); ok("Lektion aus der Sammlung läuft, danach käme die nächste von dort", lektion == blues && Danach(blues).Id == "k-bluesfrage");
        nr = blues.S.Length; SchrittStart(); UpdateLayout(); foto("sammlung-geschafft"); Tipp(System.Windows.Input.Key.Escape); UpdateLayout(); ok("Esc führt zurück in die Sammlung an dieselbe Stelle", dieseSeite == "lernen:" + sammelTitel && Math.Abs(dieseRolle.VerticalOffset - h0) < 3); Tipp(System.Windows.Input.Key.Escape); UpdateLayout(); ok("Noch einmal Esc: Lernweg", dieseSeite == "lernen" && reihe == null && Danach(blues).Id == "s7-tonart");
        // Alter Spielstand: bis Stufe 6 alles geschafft, die neuen Lektionen gab es noch nicht
        var merk = lektionen.ToDictionary(x => x.Id, x => Stand.Hole("lektion:" + x.Id)); foreach (var x in lektionen) Stand.Setze("lektion:" + x.Id, 0); ok("Neuer Spielstand fängt vorn an", NaechsteLektion() == lektionen[0]);
        foreach (var x in lektionen.Where(x => !Nachgereicht(x) && x.Stufe <= 6)) Stand.Setze("lektion:" + x.Id, 1); int geld = Laden.Geld; var dran = NaechsteLektion(); stufeOffen = 0; ZeigeLektionen(); UpdateLayout(); ok("Alter Spielstand macht weiter, wo er war: " + dran.Titel, dran == lektionen.First(x => x.Stufe == 7) && Enumerable.Range(1, 6).All(StufeVoll) && !StufeVoll(7) && Laden.Geld == geld); foto("alter-stand");
        foreach (var x in lektionen) Stand.Setze("lektion:" + x.Id, Nachgereicht(x) ? 0 : 1); ok("Alles Alte geschafft: Dann sind die neuen dran", NaechsteLektion().Id == "k-fuenfdur"); foreach (var x in lektionen) Stand.Setze("lektion:" + x.Id, 0); foreach (var x in lektionen.TakeWhile(x => x.Id != "k-fuenfdur")) Stand.Setze("lektion:" + x.Id, 1); ok("Wer der Reihe nach geht, kommt an der neuen vorbei", NaechsteLektion().Id == "k-fuenfdur"); foreach (var x in merk) Stand.Setze("lektion:" + x.Key, x.Value); stufeOffen = 0; lernDort = null; Stopp(); seitenHoehe.Clear();
    }
#endif
}
}
