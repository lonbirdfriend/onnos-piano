// Selbsttest, Gruppe „onno“: Onno, Laden, Serie
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void ProbeOnno(Action<string, bool> ok, Action<string> foto) {
        ProbeAusweichen(ok, foto); ProbeTragen(ok, foto); ProbeGruss(ok); ProbeStubenGruss(ok); ProbeFreiesSpiel(ok); ProbeMoebelkauf(ok, foto); ProbeLichtschein(ok); ProbeHuete(ok, foto);
        ProbeStirn(ok, foto); ProbeFarbpunkte(ok, foto); ProbeLadentausch(ok, foto); ProbeFarbtag(ok); ProbeSaison(ok, foto); ProbeUhr(ok); ProbeJahre(ok); ProbeKopfzeile(ok, foto); ProbeSerienspruch(ok); ProbeWorte(ok);
    }
    // Leerer Spielstand, damit die Prüfungen auch im großen Durchlauf nicht am Vorrat der anderen Gruppen hängen
    void ProbeStandLeer() { while (stube != null || automat != null) DeckeZu(); foreach (var k in Stand.Alle("").Select(x => x.Key).ToArray()) Stand.Setze(k, 0); anprobe = null; proben.Clear(); Ding.Datum = null; Ding.Stunde = -1; }
    static double Deckt(Rect a, Rect b) { a.Intersect(b); return a.IsEmpty ? 0 : a.Width * a.Height; }

    // ---------- Aus dem Weg gehen ----------
    void ProbeAusweichen(Action<string, bool> ok, Action<string> foto) {
        Wechsle("Instrumente"); onno.Still(); KleideAn(onno.V); onno.V.Spiele("steh"); UpdateLayout(); var weg = new Point(-500, -500); Func<Point> auf = () => new Point(onno.B.FussX, onno.B.Boden - 140 * onno.B.Skala); Point maus = weg; onno.MausProbe = () => maus; Func<double, double> lauf = sek => { double sprung = 0, alt = onno.B.FussX; for (double z = 0; z < sek; z += .02) { onno.Takt(.02); sprung = Math.Max(sprung, Math.Abs(onno.B.FussX - alt)); alt = onno.B.FussX; } return sprung; };
        lauf(.5); double heim = onno.B.FussX; { var kopf = new Point(heim, onno.B.Boden - 140 * onno.B.Skala); onno.V.Spiele("kraul"); maus = kopf; lauf(2.9); ok("Wird er gekrault, läuft er nicht weg", onno.B.FussX == heim && onno.V.Akt == "kraul"); maus = weg; lauf(1.5); onno.V.Spiele("steh"); } var steht = auf(); maus = steht; lauf(1.4); ok("Kurz mit der Maus drauf: Onno bleibt stehen", onno.B.FussX == heim); double weit = lauf(.8); foto("onno-weicht"); ok("Nach knapp zwei Sekunden läuft er los", onno.V.Akt == "lauf" && onno.B.FussX < heim); weit = Math.Max(weit, lauf(3)); foto("onno-gewichen");
        ok("Er steht jetzt " + (int)(heim - onno.B.FussX) + " Punkte weiter links, wo die Maus war, ist frei", !onno.Weicht && heim - onno.B.FussX > 130 * onno.B.Skala && !onno.B.AufOnno(steht)); ok("Er läuft und springt nicht (höchstens " + weit.ToString("0.0") + " je Bild)", weit > 0 && weit < 5); double dort = onno.B.FussX; lauf(12); ok("Und da bleibt er, solange die Maus in der Ecke ist", onno.B.FussX == dort); Func<double, double> hinter = x => OnnoVerdeckt(new Rect(x - 62 * onno.B.Skala, onno.B.Boden - 205 * onno.B.Skala, 136 * onno.B.Skala, 200 * onno.B.Skala)); ok("Hinter ihm liegt jetzt weniger als vorher: " + hinter(dort).ToString("0.000") + " statt " + hinter(heim).ToString("0.0"), hinter(dort) < hinter(heim) && hinter(dort) < .45);
        onno.V.Spiele("steh"); onno.Sag("Moin! Hier drüben ist es auch ganz schön, nur zieht es ein bisschen."); lauf(1); UpdateLayout(); var r = onno.BlaseOrt; ok("Die Sprechblase kommt mit und bleibt im Bild (" + (int)r.Left + " bis " + (int)r.Right + ")", r.Left >= 0 && r.Right < onno.B.FussX - 40 * onno.B.Skala); foto("onno-gewichen-redet"); onno.Still(); onno.V.Spiele("steh");
        maus = weg; lauf(1.5); ok("Kaum ist die Maus weg, wartet er noch einen Moment", onno.B.FussX == dort); weit = lauf(6); ok("Dann läuft er von allein zurück in seine Ecke", onno.B.FussX == heim && !onno.Weicht && weit < 5);
        var schalter = new Point(); for (double y = -200; y < 0 && schalter == new Point(); y += 6) for (double x = -60; x < 72; x += 6) { var p = new Point(onno.B.FussX + x * onno.B.Skala, onno.B.Boden + y * onno.B.Skala); if (onno.B.AufOnno(p) && OnnoVerdeckt(new Rect(p.X - 7, p.Y - 7, 14, 14)) > 0) { schalter = p; break; } } ok("Hinter ihm liegt ein Schalter", schalter != new Point()); maus = schalter; lauf(1.1); ok("Zeigt die Maus auf einen Schalter hinter ihm, macht er schneller Platz", onno.B.FussX < heim); lauf(4); maus = weg; lauf(3); maus = steht; lauf(4); ok("Kommt die Maus zurück, dreht er unterwegs um", !onno.Weicht && onno.B.FussX == dort); maus = weg; lauf(8); maus = steht; lauf(5); maus = weg; lauf(3.2); bool heimwegs = onno.V.Seite > 0; onno.V.Spiele("abflug"); lauf(3); ok("Fliegt er auf dem Heimweg weg, schaut er danach wieder ins Bild", heimwegs && onno.V.Seite < 0); onno.V.Spiele("steh"); lauf(.1); ok("Wer wegfliegt, kommt am alten Platz wieder", onno.B.FussX == heim); onno.MausProbe = null; onno.V.Versteckt = true; onno.V.Akt = "steh"; }

    // ---------- In der Stube herumtragen ----------
    void ProbeTragen(Action<string, bool> ok, Action<string> foto) {
        int ort = Stand.Hole(Zimmer.OnnoOrt); int innen = Stand.Hole("drinnen"); Stand.Setze("drinnen", 1); ZeigeTeestube(); DeckeSofort(); stube.Still(); var b = stube.B; UpdateLayout(); double k = b.ActualWidth / 1000;
        foreach (bool einrichten in new[] { false, true }) {
            string wie = einrichten ? "Beim Einrichten" : "Einfach so"; b.Einrichten = einrichten; Stand.Setze(Zimmer.OnnoOrt, 1 + 500 * 801 + 720); stube.V.Spiele("steh"); stube.Takt(.02); var griff = new Point(500, 650); if (einrichten) { b.Moebel.Clear(); b.Greif(griff, true); } else ok("Er lässt sich hochheben", b.Hebe(new Point(griff.X * k, griff.Y * k)));
            double daneben = 0; for (int i = 1; i <= 60; i++) { b.Zieh(new Point(500 - i * 5, 650 + i * .5), false); double soll = (500 - Math.Max(0, i * 5)) * k; if (i * 5 > 12) daneben = Math.Max(daneben, Math.Abs(b.FussX - soll)); stube.Takt(.02); if (i * 5 > 12) daneben = Math.Max(daneben, Math.Abs(b.FussX - soll)); }
            if (!einrichten) foto("onno-getragen"); ok(wie + ": Er folgt der Maus, ohne zu springen (höchstens " + daneben.ToString("0.0") + " daneben)", daneben < 2.5); b.LassLos(); stube.Takt(.02); ok(wie + ": Er bleibt, wo man ihn absetzt", Math.Abs(b.FussX - 200 * k) < 2.5 && Math.Abs(b.OrtY - 750) < 2 && !b.AmZiehen); }
        b.Einrichten = false; int gestupst0 = 0; var alt = stube.Gestupst; stube.Gestupst = wo => gestupst0++; b.Hebe(new Point(b.FussX, b.Boden - 60 * b.Skala)); b.Zieh(new Point(b.OrtX + 3, b.OrtY - 60), false); double vorher = b.FussX; stube.Takt(.02); ok("Ein wackliger Klick trägt ihn nicht weg", b.FussX == vorher); b.LassLos(); stube.Gestupst = alt; Stand.Setze(Zimmer.OnnoOrt, ort); Stand.Setze("drinnen", innen); DeckeZu(); DeckeSofort(); SeiteZeigen(); }

    // ---------- Begrüßung passt zum Datum ----------
    void ProbeGruss(Action<string, bool> ok) {
        var ser = new Serie { Tage = 5, Rekord = 5, Gesamt = 5, Heute = true }; var falsch = new List<string>(); int imAdvent = 0;
        for (int tag = 1; tag <= 31; tag++) for (int h = 0; h < 24; h++) for (int w = 0; w < 100; w++) { bool a = Begruessung(ser, new DateTime(2027, 12, tag, h, 0, 0), w) == "advent"; if (a && tag >= 24) falsch.Add(tag + "."); if (a && tag < 24) imAdvent++; }
        ok("Vom Advent redet Onno nur bis zum 23. Dezember" + (falsch.Count > 0 ? ", aber auch am " + string.Join(" ", falsch.Distinct().ToArray()) : ""), falsch.Count == 0 && imAdvent > 0);
        var fest = new[] { "morgens", "mittags", "abends", "start" }.SelectMany(g => Spruch.Alle[g]).Select(x => x.Text).Where(t => Spr.En ? Regex.IsMatch(t, "\\b(dark|darkness|sunset|moon|stars)\\b|School’s out[,.]|Homework\\?") : t.Contains("dunkel") || t.Contains("Schule aus? Dann") || t.Contains("Hausaufgaben?")).ToArray(); // die englischen Sprüche sind eigene, also ihr Sinn
        ok("Der tägliche Gruß behauptet nichts über Jahreszeit und Ferien" + string.Concat(fest.Select(t => ": " + t).ToArray()), fest.Length == 0); }

    // ---------- Gruß beim Betreten der Teestube ----------
    void ProbeStubenGruss(Action<string, bool> ok) {
        ProbeStandLeer(); gagZeit.Remove("teezeit"); var tag = new DateTime(2027, 3, 24); var offen = new Serie { Tage = 5, Rekord = 9, Gesamt = 12 }; var ohne = new Serie();
        var sagt = new List<string>(); var arten = new List<string>(); for (int i = 0; i < 10; i++) { var g = StubenGruss(offen, tag.AddHours(14).AddMinutes(i)); arten.Add(g); sagt.Add(Spruch.Naechster(g).Text); }
        ok("Zehnmal in die Teestube mit laufender Serie: " + sagt.Distinct().Count() + " verschiedene Sprüche, keiner für Leute ohne Serie", !arten.Contains("serie0") && sagt.Distinct().Count() >= 5);
        int tee = 0; for (int i = 0; i < 4; i++) if (StubenGruss(offen, tag.AddHours(15).AddMinutes(10 + i)) == "teezeit") tee++; ok("Die Teezeit ruft Onno einmal in der Stunde aus, nicht bei jedem Öffnen: " + tee, tee == 1);
        ok("Ohne Serie sagt er weiter, wie sie anfängt, abends mahnt er freundlich", StubenGruss(ohne, tag.AddHours(14)) == "serie0" && StubenGruss(ohne, tag.AddHours(19)) == "serie0" && StubenGruss(offen, tag.AddHours(19)) == "knapp"); ok("Teezeit und Serienanfang haben mehr als einen Spruch", Spruch.Alle["teezeit"].Count >= 3 && Spruch.Alle["serie0"].Count >= 3); gagZeit.Remove("teezeit"); }

    // ---------- Freies Spielen zählt jeden Tag, auch wenn das Programm über Nacht offen bleibt ----------
    void ProbeFreiesSpiel(Action<string, bool> ok) {
        ProbeStandLeer(); Wechsle("Instrumente"); Func<bool> geuebt = () => Stand.Hole(Tag(DateTime.Now)) > 0; Action<int> spiel = n => { for (int i = 0; i < n; i++) { int m = 60 + i % 12; Midi(0x90, m, 80); Midi(0x80, m, 0); if (i % 10 == 9) Warte(20); } Warte(60); };
        Action gestern = () => { toeneTag = DateTime.Now.Date.AddDays(-1); Stand.Setze(Tag(DateTime.Now), 0); }; toeneHeute = 0; gestern();
        spiel(149); bool zuFrueh = geuebt(); spiel(1); bool erster = geuebt(); int geld = Laden.Geld; spiel(160); bool einmal = Laden.Geld == geld; gestern(); spiel(150); bool zweiter = geuebt();
        ok("150 freie Töne zählen als geübt, an jedem Tag: " + (zuFrueh ? "zu früh " : "") + (erster ? "erster ja, " : "erster nein, ") + (zweiter ? "zweiter ja" : "zweiter nein"), !zuFrueh && erster && zweiter); ok("Weiterspielen zahlt am selben Tag nicht noch einmal", einmal); ProbeStandLeer(); }

    // ---------- Möbel kaufen ----------
    void ProbeMoebelkauf(Action<string, bool> ok, Action<string> foto) {
        // Der echte Weg: ansehen, dann kaufen. Vorschau und Kauf müssen denselben Ort meinen
        Func<string, string, Platziert> kauf = (id, bild) => { var s = new Stueck { D = Ding.Such(id) }; if (s.D == null) { ok("Möbel gibt es: " + id, false); return null; } Schau(s); var vor = stube.B.Moebel.FirstOrDefault(x => x.S.Key == s.Key); if (bild != null) foto(bild + "-vorschau"); var ort = vor == null ? new Point(-1, -1) : new Point(vor.X, vor.Y); Kaufe(s); var p = Platziert.Alle().FirstOrDefault(x => x.S.Key == s.Key); if (bild != null) foto(bild + "-gekauft"); if (p == null || Math.Abs(p.X - ort.X) > 1 || Math.Abs(p.Y - ort.Y) > 1) ok("Vorschau und Kauf stehen am selben Ort: " + s.Name + " " + ort + (p == null ? " fehlt" : " wird " + p.X + "/" + p.Y), false); SchauZu(); return p; };
        Action anfang = () => { ProbeStandLeer(); Ding.Datum = new DateTime(2027, 3, 26); Ding.Stunde = 13; Stand.Setze("muenzen", 99999); Stand.Setze("startgeld", 1); ZeigeTeestube(); DeckeSofort(); StubeTab("laden"); };
        var tisch = new Func<Platziert>(() => Platziert.Alle().First(x => x.S.D.Id == "teetisch"));
        // Verschiedene Größen, in der Reihenfolge, in der man sie kaufen könnte
        var reihe = new[] { "a8-ohrensessel", "a8-stehlampe", "e10-sonne", "e8-couchtisch", "e2-kuehlschrank", "e6-monstera" }; anfang(); var steht = new List<Platziert>(); int nr = 0;
        foreach (var id in reihe) { nr++; var p = kauf(id, nr == 1 || nr == 3 || nr == 6 ? "moebel-" + nr : null); if (p != null) steht.Add(p); }
        ok("Sechs gekaufte Möbel stehen an sechs Orten: " + string.Join(", ", steht.Select(p => p.S.D.Id + " " + p.X + "/" + p.Y).ToArray()), steht.Count == reihe.Length && steht.Select(p => p.X + "/" + p.Y).Distinct().Count() == steht.Count);
        Schau(steht[0].S); ok("Ein Stück, das schon steht, kommt beim Ansehen nicht doppelt ins Zimmer", stube.B.Moebel.Count(x => x.S.Key == steht[0].S.Key) == 1); SchauZu();
        // Einzeln in die leere Stube: Ein Schrank darf weiter hinten hinter dem Teetisch stehen, aber nichts gleichauf mit ihm und nichts halb verdeckt
        var drin = new List<string>(); var onno = new List<string>(); var alle = Ding.Alle.Where(x => x.Platz == "boden" && x.Preis > 0).ToList(); anfang();
        foreach (var d in alle) { var s = new Stueck { D = d }; Schau(s); Kaufe(s); var p = Platziert.Alle().FirstOrDefault(x => x.S.Key == s.Key); if (p == null) { drin.Add(d.Id + " fehlt"); continue; } var t = tisch().Umriss; if (Math.Abs(p.Umriss.Bottom - t.Bottom) < 60 && Deckt(p.Umriss, t) > .25 * t.Width * t.Height || Deckt(p.Umriss, t) > .5 * p.Umriss.Width * p.Umriss.Height) drin.Add(d.Id); if (Deckt(p.Umriss, new Rect(stube.B.OrtX - 60, stube.B.OrtY - 215, 120, 215)) > .3 * 120 * 215 && stube.B.Tiefe(p) > stube.B.OrtY) onno.Add(d.Id); p.Weg(); SchauZu(); }
        ok("Kein erstes Möbel steckt im Teetisch: " + drin.Count + " von " + alle.Count + (drin.Count > 0 ? ", z. B. " + string.Join(", ", drin.Take(8).ToArray()) : ""), drin.Count == 0); ok("Kein erstes Möbel steht vor Onno: " + onno.Count + (onno.Count > 0 ? ", z. B. " + string.Join(", ", onno.Take(8).ToArray()) : ""), onno.Count == 0);
        anfang(); foreach (var id in new[] { "e1-pinnwand", "e8-bilderwand" }) kauf(id, "wand-" + id); anfang(); kauf("e1-wolkenteppich", "teppich"); anfang(); foreach (var id in new[] { "e2-toaster", "e5-laterne" }) kauf(id, "klein-" + id); anfang(); kauf("spielautomat", "automat");
        ProbeStandLeer(); }

    // ---------- Zeichnungen prüfen, egal wie spät es ist ----------
    void ProbeLichtschein(Action<string, bool> ok) {
        ProbeStandLeer(); var f = Path.Combine(Path.GetTempPath(), "klavierprobe-kram.txt"); File.WriteAllText(f, "ding|probelampe|klein|Probelampe|50\r\nfarben|Rot=#C4473D\r\ng|nacht\r\ne|#FFE9A8@.2|0 -42 200 200\r\n/g\r\ne|1|0 -20 20 20\r\n");
        Func<int, Ding> lampe = h => { Ding.Stunde = h; return Ding.Lies(f, null)[0]; }; var mittags = lampe(13); var klagen = new List<string>(); mittags.Pruefe(klagen); Rect u1 = mittags.Umriss, u2 = lampe(23).Umriss; Ding.Stunde = -1; File.Delete(f);
        ok("Ein zu großer Lichtschein fällt der Prüfung auch mittags auf", klagen.Count == 1); ok("Eine Lampe ist abends nicht größer als mittags", u1 == u2); }

    // ---------- Verdiente Hüte ----------
    // Hört Onno zu, bis er fertig ist, und blättert dabei weiter
    string OnnoAusreden() { var t = ""; int still = 0; for (int i = 0; i < 4000 && still < 80; i++) { onno.Takt(.05); if (!onno.Spricht) { still++; continue; } still = 0; if (onno.Ganz && !t.EndsWith(onno.Text)) t += (t == "" ? "" : " ") + onno.Text; onno.Klick(); } return t; }
    // Schon einmal in der Teestube gewesen, heute kommt der n-te Tag dazu
    void ProbeTag(int n) { ProbeStandLeer(); onno.Still(); Stand.Setze("startgeld", 1); for (int i = 1; i < n; i++) Stand.Setze(Tag(DateTime.Now.Date.AddDays(-i)), 1); ZeigeTeestube(); DeckeZu(); Geuebt(); }
    void ProbeHuete(Action<string, bool> ok, Action<string> foto) {
        ProbeTag(30); Feiern(); var t = OnnoAusreden(); ok("Am 30. Tag hat Onno die Krone auf, von der er redet: " + onno.V.Hut + ", „" + t + "“", t.Contains(Spr.En ? "a crown" : "Krone") && onno.V.Hut == "Krone"); ZeigeTeestube(); DeckeSofort(); stube.Takt(.02); foto("krone"); ok("In der Teestube trägt er sie weiter: " + stube.V.Hut, stube.V.Hut == "Krone"); DeckeZu();
        ProbeTag(3); Feiern(); t = OnnoAusreden(); ok("Einen anderen neuen Hut kündigt er gleich nach der Serie an: " + onno.V.Hut + ", „" + t + "“", onno.V.Hut == "Südwester" && t.Contains(Spr.En ? "new hat" : "neuer Hut"));
        ProbeTag(2); Stand.Setze("song:Pusteblume.mid", 2); ZeigeTeestube(); DeckeZu(); ok("Ein Besuch in der Teestube verschluckt keinen neuen Hut", NeuerHut() && Hut.Jetzt == "Blumenkranz"); onno.Still(); ProbeStandLeer(); }

    // ---------- Schlafmaske auf der Stirn: Ein verdienter Hut passt nicht darüber ----------
    void ProbeStirn(Action<string, bool> ok, Action<string> foto) {
        ProbeTag(4); var maske = new Stueck { D = Ding.Such("a3-schlafmaske") }; Stand.Setze("hab:" + maske.Key, 1); ZeigeTeestube("schrank"); DeckeSofort(); FachWaehlen("hut"); Umziehen("brille", maske); UpdateLayout(); Druck(Alle<Button>(stubeSeite).First(b => Alle<TextBlock>(b).Any(x => Spr.Ist(x.Text, "Südwester")))); stube.Takt(.02); foto("hut-statt-maske");
        ok("Ein freigespielter Hut aus dem Schrank sitzt auch, wenn vorher die Schlafmaske auf der Stirn war", stube.V.Hut == "Südwester" && Laden.An("brille") == null); Umziehen("brille", maske); ok("Wer die Maske danach aufsetzt, behält sie", stube.V.Hut == "" && Laden.An("brille") != null); ProbeStandLeer(); }

    // ---------- Farbpunkte am Möbel ----------
    void ProbeFarbpunkte(Action<string, bool> ok, Action<string> foto) {
        ProbeStandLeer(); Ding.Datum = new DateTime(2027, 3, 24); Ding.Stunde = 13; Stand.Setze("startgeld", 1); Stand.Setze("muenzen", 5000); var lampe = Ding.Such("a8-stehlampe"); for (int i = 0; i < 2; i++) Stand.Setze("hab:" + lampe.Id + ":" + i, 1); raumPlatz = "boden"; drinnen = true; Stand.Setze("drinnen", 1); ZeigeTeestube("serie"); DeckeSofort(); new Platziert { S = new Stueck { D = lampe }, X = 260, Y = 690 }.Merke(); BuehneLaden(); UpdateLayout();
        // Einschalten wie mit der Maus, dann im Zimmer auswählen
        var b = stube.B; Func<Platziert> da = () => b.Moebel.First(x => x.S.D.Id == lampe.Id); Func<Point> kopf = () => new Point(da().X, da().Umriss.Top + 40); Action waehlen = () => { b.InvalidateVisual(); UpdateLayout(); b.Waehle(kopf()); UpdateLayout(); }; Func<Button[]> punkte = () => Alle<Button>(raumLeiste).Where(x => x.Width == 28).ToArray(); double k = b.ActualWidth / 1000; b.Regen(new Point(kopf().X * k, kopf().Y * k)); StubeTab("raum"); waehlen(); foto("lampe-farbpunkte");
        ok("Auch an einer eingeschalteten Lampe sind die Farbpunkte: " + punkte().Length, da().S.D.Zustand == 1 && punkte().Length == 2); if (punkte().Length != 2) return; double x0 = da().X; Druck(punkte()[1]); waehlen(); foto("lampe-getauscht"); ok("Ein Klick tauscht ihre Farbe, und sie bleibt an", da().S.F_ == 1 && da().X == x0 && da().S.D.Zustand == 1);
        RaumZurueck(false); waehlen(); ok("Rückgängig holt die alte Farbe zurück, auch die leuchtet noch", da().S.F_ == 0 && da().S.D.Zustand == 1); FaerbeMoebel(da()); UpdateLayout(); Druck(Alle<Button>(stubeSeite).First(x => Alle<TextBlock>(x).Any(t => Spr.Ist(t.Text, "Färben")))); waehlen(); ok("Frisch gefärbt geht sie auch nicht aus", da().S.F_ >= Ding.Bunt && da().S.D.Zustand == 1); ProbeStandLeer(); }

    // ---------- Neu färben: Steht die Farbe schon in einem anderen Zimmer, tauschen die beiden ----------
    void ProbeLadentausch(Action<string, bool> ok, Action<string> foto) {
        var lampe = Ding.Such("a8-stehlampe"); Stueck rot = new Stueck { D = lampe, F_ = Ding.Bunt + 1 }, blau = new Stueck { D = lampe, F_ = Ding.Bunt + 4 }, neu = new Stueck { D = lampe, F_ = Ding.Bunt + 2 }; Func<string> lage = () => { int hier = Zimmer.Jetzt; var t = ""; for (int i = 0; i < 2; i++) { Zimmer.Jetzt = i; t += i + ":" + string.Concat(Platziert.Alle().Where(p => p.S.D.Id == lampe.Id).Select(p => " " + (p.S.F_ - Ding.Bunt) + "@" + p.X + "/" + p.Y + "/" + p.Prozent + (Regung.IstAn(p.S.Key) ? " an" : "")).ToArray()) + "; "; } Zimmer.Jetzt = hier; return t; };
        Action anfang = () => { ProbeStandLeer(); raumAlt.Clear(); raumNeu.Clear(); Ding.Datum = new DateTime(2027, 3, 24); Ding.Stunde = 13; Stand.Setze("startgeld", 1); Stand.Setze("muenzen", 5000); Stand.Setze("zimmer", 1); foreach (var s in new[] { rot, blau }) Stand.Setze("hab:" + s.Key, 1); Zimmer.Jetzt = 1; new Platziert { S = blau, X = 700, Y = 700, Prozent = 120 }.Merke(); Zimmer.Jetzt = 0; new Platziert { S = rot, X = 260, Y = 690 }.Merke(); Stand.Setze("regung:" + rot.Key, 1); raumPlatz = "boden"; drinnen = true; Stand.Setze("drinnen", 1); ZeigeTeestube("raum"); DeckeSofort(); };
        Action<string> knopf = s => { UpdateLayout(); Druck(Alle<Button>(stubeSeite).First(b => Alle<TextBlock>(b).Any(t => Spr.Ist(t.Text, s)))); }; Action<Stueck> faerben = s => { FaerbeMoebel(stube.B.Moebel.First(p => p.S.D.Id == lampe.Id)); Schau(regal.First(r => r.Key == s.Key)); };
        const string vor = "0: 1@260/690/100 an; 1: 4@700/700/120; ", nach = "0: 4@260/690/100 an; 1: 1@700/700/120; "; anfang(); var l0 = lage(); faerben(blau); knopf("Diese Farbe nehmen"); var l1 = lage(); RaumZurueck(false); var l2 = lage(); RaumZurueck(true); var l3 = lage();
        ok("Neu färben über den Laden lässt im anderen Zimmer keine Lücke, der Schalter bleibt beim Platz: " + l1, l0 == vor && l1 == nach); ok("Rückgängig und Wiederholen stellen beide Zimmer richtig: " + l2, l2 == vor && l3 == nach);
        anfang(); faerben(blau); Zimmer.Jetzt = 1; BuehneLaden(); SeiteZeigen(); knopf("Diese Farbe nehmen"); ok("auch wenn sie unterwegs das andere Zimmer ansieht: " + lage(), lage() == nach && Zimmer.Jetzt == 0); anfang(); faerben(neu); knopf("Färben"); ok("Eine frisch gekaufte Farbe ersetzt nur das eine Stück: " + lage(), lage() == "0: 2@260/690/100 an; 1: 4@700/700/120; " && Laden.Hat(rot)); ProbeStandLeer(); raumAlt.Clear(); raumNeu.Clear(); }

    // ---------- Farbtag: Karte und Großansicht zeigen dieselbe Farbe ----------
    void ProbeFarbtag(Action<string, bool> ok) {
        ProbeStandLeer(); Ding.Datum = new DateTime(2027, 3, 24); Stand.Setze("startgeld", 1); foreach (var d in Ding.Alle.Where(x => x.Platz == "hut" && x.Faerbbar && x.Preis > 0).Take(8)) Stand.Setze("hab:" + d.Id + ":0", 1); farbPlatz = "hut"; ZeigeTeestube("laden"); DeckeSofort(); Func<Button[]> karten = () => Alle<Button>(stubeSeite).Where(x => Alle<KramKarte>(x).Any(q => q.Was.F_ >= Ding.Bunt)).ToArray(); Func<Button, Stueck> was = b => Alle<KramKarte>(b).First().Was; int zahl = karten().Length, gleich = 0;
        for (int i = 0; i < zahl; i++) { var karte = karten()[i]; var s = was(karte); Druck(karte); if (schau != null && schau.Key == s.Key) gleich++; SchauZu(); UpdateLayout(); } ok("Farbtag: Die Großansicht hat die Farbe der Karte, " + gleich + " von " + zahl, zahl == 8 && gleich == zahl);
        var hut = was(karten()[0]).D; Suche(stubeFeld, hut.Name); var treffer = karten().First(x => was(x).D == hut); var key = was(treffer).Key; Druck(treffer); ok("In der Suche auch", schau != null && schau.Key == key); ProbeStandLeer(); }

    // ---------- Zwei Saisons zur selben Zeit ----------
    void ProbeSaison(Action<string, bool> ok, Action<string> foto) {
        ProbeStandLeer(); Stand.Setze("startgeld", 1); Ding.Datum = new DateTime(2027, 11, 1); ZeigeTeestube("laden"); DeckeSofort(); Func<string, string> unter = n => { var l = Alle<TextBlock>(stubeSeite).Select(x => Spr.De(x.Text)).ToList(); int i = l.IndexOf(n); return i < 0 ? "fehlt" : l[i + 1]; };
        ok("Am 1. November hat jede Saison ihre eigene Restzeit. Halloween: „" + unter("Halloween") + "“, Herbst: „" + unter("Herbst") + "“", unter("Halloween") == "Heute noch, und beim nächsten Mal wieder." && unter("Herbst").StartsWith("Noch 25 Tage")); stubeRolle.ScrollToVerticalOffset(Alle<TextBlock>(stubeSeite).First(x => Spr.Ist(x.Text, "Halloween")).TranslatePoint(new Point(), stubeSeite).Y - 12); UpdateLayout(); foto("saison-zwei");
        ProbeStandLeer(); Stand.Setze("startgeld", 1); Ding.Datum = new DateTime(2027, 1, 3); ZeigeTeestube("laden"); DeckeSofort(); ok("Neujahr kommt Ende Dezember wieder, Anfang Januar ist also nicht vom nächsten Jahr die Rede: „" + unter("Neujahr") + "“", unter("Neujahr").StartsWith("Noch 5 Tage") && !unter("Neujahr").Contains("Jahr")); ProbeStandLeer(); }

    // ---------- Leere Pufferbatterie: Die Uhr steht vor dem ersten Ladentag ----------
    void ProbeUhr(Action<string, bool> ok) {
        ProbeStandLeer(); Stand.Setze("startgeld", 1); Ding.Datum = new DateTime(2020, 1, 1); var fehler = ""; foreach (var seite in new[] { "laden", "raum" }) try { ZeigeTeestube(seite); UpdateLayout(); if (!Alle<RobbertBild>(stubeSeite).Any()) fehler += seite + " ohne Robbert "; DeckeZu(); } catch (IndexOutOfRangeException) { fehler += seite + " bricht ab "; }
        ok("Mit falsch gestellter Uhr gehen Laden und Einrichten auf " + fehler, fehler == ""); ProbeStandLeer(); }

    // ---------- Serie: Nach dem ersten Jahr zählt jedes weitere ----------
    void ProbeJahre(Action<string, bool> ok) {
        Func<int, int> lohn = n => { ProbeStandLeer(); for (int i = 1; i < n; i++) Stand.Setze(Tag(DateTime.Now.Date.AddDays(-i)), 1); int vor = Laden.Geld; Geuebt(); return Laden.Geld - vor; }; int j1 = lohn(365), j2 = lohn(730), sonst = lohn(731);
        ok("Ein und zwei Jahre Serie bringen das versprochene Ziel: " + j1 + ", " + j2 + ", am Tag danach " + sonst, j1 == 515 && j2 == 515 && sonst == 15); ProbeStandLeer(); }

    // ---------- Serie gerissen und neu angefangen ----------
    void ProbeSerienspruch(Action<string, bool> ok) {
        var heute = DateTime.Now.Date; Func<string, Serie> serie = z => { ProbeStandLeer(); Stand.Setze("startgeld", 1); for (int i = 0; i < z.Length; i++) if (z[i] == 'x') Stand.Setze(Tag(heute.AddDays(i - z.Length + 1)), 1); return Serie.Jetzt(); }; Func<string, string> sagt = z => SerienSpruch(serie(z)); Func<int, string> x = n => new string('x', n);
        ok("Nach einer gerissenen Serie ist sie zurück im Spiel, der allererste Tag bleibt Tag eins: " + sagt(x(4) + ".....x") + ", " + sagt("x.....x") + ", " + sagt("x"), sagt(x(4) + ".....x") == "comeback" && sagt("x.....x") == "comeback" && sagt("x") == "serie1" && sagt(x(4) + ".....xx") == "serie2" && sagt("x.x") == "serie2");
        var g = StubenGruss(serie(x(4) + ".....x"), heute.AddHours(14)); onno.Still(); Feiern(); var t = OnnoAusreden(); ok("Das sagt er einmal, in der Teestube schnackt er dann: " + g + ", „" + t + "“", g == "schnack" && Spruch.Alle["comeback"].Any(q => t.StartsWith(q.Text.Substring(0, 12)))); onno.Still();
        ok("Einen Rekord nennt er nur, was länger ist als früher: " + sagt(x(10) + "....." + x(10)) + ", " + sagt(x(10) + "....." + x(15)) + ", " + sagt(x(10)), sagt(x(10) + "....." + x(10)) == "serieN" && sagt(x(12) + "....." + x(10)) == "serieN" && sagt(x(10) + "....." + x(15)) == "rekord" && sagt(x(10)) == "rekord" && sagt(x(12) + "....." + x(10) + "....." + x(10)) == "serieN");
        ProbeStandLeer(); }

    // ---------- Reiter und Kontostand passen nebeneinander, auch im kleinen Fenster ----------
    // Freier Platz rechts vom Kontostand. Unter null fehlt so viel von der Zahl
    double KopfLuft() { var kopf = (FrameworkElement)stubeReiter.Parent; var t = new TextBlock { Text = stubeGeld.Text, FontFamily = stubeGeld.FontFamily, FontWeight = stubeGeld.FontWeight, FontSize = stubeGeld.FontSize }; t.Measure(new Size(2000, 200)); double reiter = stubeReiter.TranslatePoint(new Point(stubeReiter.ActualWidth, 0), kopf).X, geld = raumGeld.TranslatePoint(new Point(), kopf).X, text = stubeGeld.TranslatePoint(new Point(), kopf).X + t.DesiredSize.Width; return text > kopf.ActualWidth + .5 ? kopf.ActualWidth - text : geld - reiter; }
    void ProbeKopfzeile(Action<string, bool> ok, Action<string> foto) {
        double w0 = Width, h0 = Height; var ab = new List<string>(); var klein = new List<string>(); int zahl = 0;
        foreach (var wh in new[] { "900x520", "980x600", "1000x520", "1000x560", "1000x614", "1040x600", "1080x614", "1093x582", "1093x600", "1100x614", "1120x614", "1200x900", "1366x730" }) { var q = wh.Split('x'); Width = int.Parse(q[0]); Height = int.Parse(q[1]); UpdateLayout();
            foreach (int g in new[] { 150, 1500, 12000 }) { ProbeStandLeer(); Stand.Setze("startgeld", 1); Stand.Setze("muenzen", g); ZeigeTeestube("laden"); DeckeSofort(); foreach (var t in new[] { "laden", "raum" }) { StubeTab(t); UpdateLayout(); if (raumGeld.Visibility != Visibility.Visible) continue; zahl++; double luft = KopfLuft(); if (luft < (Lahm > 1 ? -1.01 : 0) /* im Browser rundet die Schrift anders */) ab.Add(wh + " " + t + " " + g + ": " + Math.Round(-luft));
                if (t == "raum" && luft > 16 && stube.Height + raumTun.ActualHeight < raumVollH - 20) klein.Add(wh + " " + g + ": " + Math.Round(luft)); } if (g == 1500 && (wh == "1000x560" || wh == "1000x614" || wh == "1093x600")) foto("kopf-" + wh); } }
        ok("Der Kontostand steht in jeder Fenstergröße ganz da, " + (zahl - ab.Count) + " von " + zahl + (ab.Count > 0 ? ", es fehlen Punkte bei " + string.Join(", ", ab.ToArray()) : ""), zahl > 50 && ab.Count == 0); ok("und das Zimmer ist dafür nicht kleiner als nötig " + string.Join(", ", klein.ToArray()), klein.Count == 0); Width = w0; Height = h0; UpdateLayout(); ProbeStandLeer(); }
}
}
