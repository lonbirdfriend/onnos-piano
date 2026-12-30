// Was Onno zeigt: „Dein erster Song“, „Eigene Klänge“ und ein kurzer Weg durchs ganze Programm. Wie ein Rundgang läuft, steht in Tour.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    // ---------- Alle Ziele an einer Stelle. Rect.Empty heißt: gerade nicht zu sehen, dann wird der Schritt nach kurzer Zeit übersprungen ----------
    // Gesucht wird nach Aufschrift, Hinweistext oder Klassenname, damit ein Umbau der Seite hier höchstens eine Zeile kostet
    Rect TourOrt(string name) {
        switch (name) {
            case "paket": return TourRect(TourFinde(name, studioLinks, e => e is Button && TourTipp(e) == TourWort("Anderes Paket aussuchen")));
            case "beat": case "bass": case "akkorde": case "melodie": case "eigenklang": return TourKachel(name);
            case "spur": return TourFreieSpur();
            case "abspielen": return TourRect(studioSpiel);
            case "rand": { var r = TourBlockRect(); return r.IsEmpty ? r : new Rect(Math.Max(r.X, r.Right - 34), r.Y, Math.Min(r.Width, 34) + 6, r.Height); }
            case "weiterrechts": { var r = TourBlockRect(); return r.IsEmpty ? r : new Rect(r.Right + Math.Min(90, r.Width * .6), r.Y, 40, r.Height); }
            case "block": return TourBlockRect();
            case "speichern": return TourRect(TourFinde(name, inhalt, e => e is Button && TourTipp(e) == TourWort("Speichern")));
            case "selber": return TourRect(TourFinde(name, studioLinks, e => TourHeisst(e, "Selber machen")));
            case "aufnehmen": return TourRect(TourFinde(name, studioLinks, e => TourHeisst(e, "Aufnehmen")));
            case "datei": return TourRect(TourFinde(name, studioLinks, e => TourHeisst(e, "WAV-Datei laden", "Dateien holen", "Klangdatei laden")));
            case "f-aufnehmen": return TourRect(TourFinde(name, decke, e => TourHeisst(e, "Aufnehmen", "Fertig", "Noch einmal")));
            case "f-effekt": { var e = TourEffekt; return TourRect(e is CheckBox || e == null ? e : VisualTreeHelper.GetParent(e) as FrameworkElement); }
            case "f-behalten": return TourRect(TourFinde(name, decke, e => TourHeisst(e, "Behalten")));
            case "tasten": return TourRect(tasten);
            case "instrument": { Button b; return kacheln.TryGetValue(instrumente[aktuell == instrumente[1] ? 0 : 1], out b) ? TourRect(b) : Rect.Empty; }
            case "flamme": return TourRect(flamme);
            case "frage": return TourRect(tourKnopf);
            default: { Button b; return name.StartsWith("reiter:") && reiter.TryGetValue(name.Substring(7), out b) ? TourRect(b) : Rect.Empty; }
        } }

    // Was für ein Baustein ist das? Mit den neuen Paketen steht es genauer in „Sorte“
    static readonly FieldInfo tourSorte = typeof(Muster).GetField("Sorte"); static string TourArt(Muster m) { if (m.IstKlang && m.Mit != null && m.Mit.Gruppe == EigeneKlaenge.Gruppe && m.Id.StartsWith("k-")) return "eigenklang"; var s = tourSorte == null ? null : tourSorte.GetValue(m) as string; return string.IsNullOrEmpty(s) ? m.Art : s; }
    // Ein passender Baustein links: entweder als einzelne Kachel oder im gezeichneten Regal
    Muster TourMuster(string art) { var k = kacheln2.FirstOrDefault(x => x.IsVisible && TourArt(x.M) == art); if (k != null) return k.M; var r = TourRegal; return r == null ? null : TourImRegal(r, art); }
    Regal TourRegal { get { return TourFinde("regal", studioLinks, e => e is Regal) as Regal; } }
    static Muster TourImRegal(Regal regal, string art) { foreach (var t in regal.Teile) { if (t.Dazu || t.Zu) continue; foreach (Muster m in t.M) if (TourArt(m) == art) return m; } return null; }
    Rect TourKachel(string art) {
        var k = kacheln2.FirstOrDefault(x => x.IsVisible && TourArt(x.M) == art); if (k != null) return TourRect(k); var reg = TourRegal; if (reg == null) return Rect.Empty; var m = TourImRegal(reg, art); if (m == null) return Rect.Empty; var d = reg; var o = TourRect(reg); if (o.IsEmpty) return o;
        for (int i = 0; i < 2; i++) { Point p = d.Mitte(m); if (p.X >= 0 && p.Y > 8 && p.Y < o.Height - 8) { bool gross = d.Gross; var r = new Rect(o.X + p.X - 40, o.Y + p.Y - (gross ? 31 : 21), gross ? 176 : Math.Max(60, o.Width - 13), gross ? 62 : 42); r.Intersect(o); return r; } d.ZeigeMuster(m); } return Rect.Empty; }
    Rect TourImStrahl(Rect r) { if (strahl == null) return Rect.Empty; var o = TourRect(strahl); if (o.IsEmpty) return o; r.Offset(o.X, o.Y); r.Intersect(new Rect(o.X + strahl.Kopf, o.Y, Math.Max(1, o.Width - strahl.Kopf), o.Height)); return r.IsEmpty || r.Width < 4 ? Rect.Empty : r; }
    Rect TourFreieSpur() { if (studio == null || strahl == null) return Rect.Empty; int n = Enumerable.Range(0, studio.Spuren.Count).Where(i => studio.Bausteine.All(b => b.Spur != i)).DefaultIfEmpty(-1).First(); var r = n < 0 ? Rect.Empty : TourImStrahl(strahl.Ort(new Baustein { Spur = n, Start = strahl.Ab, Lang = 16 })); if (!r.IsEmpty) return r;
        for (double st = Math.Floor(strahl.Ab / 4) * 4; st < strahl.Ab + 64; st += 4) for (int i = 0; i < studio.Spuren.Count; i++) { if (studio.Bausteine.Any(b => b.Spur == i && b.Start < st + 8 && b.Ende > st)) continue; r = TourImStrahl(strahl.Ort(new Baustein { Spur = i, Start = st, Lang = 8 })); if (!r.IsEmpty && r.Height > strahl.Zeile * .6 && r.Width > 40) return r; } return Rect.Empty; } // alles voll: irgendeine Lücke
    Baustein TourBlock { get { if (studio == null || strahl == null || studio.Bausteine.Count == 0) return null; var b = strahl.Gewaehlt; return b != null && studio.Bausteine.Contains(b) ? b : studio.Bausteine[studio.Bausteine.Count - 1]; } }
    Rect TourBlockRect() { var b = TourBlock; return b == null ? Rect.Empty : TourImStrahl(strahl.Ort(b)); }

    // ---------- Handgriffe ----------
    void TourSetze(string feld, object wert) { var f = GetType().GetField(feld, BindingFlags.Instance | BindingFlags.NonPublic); if (f != null) f.SetValue(this, wert); } // Felder, die es erst im neuen Studio gibt
    // Der Kasten zeigt wieder die fertigen Bausteine, ohne Filter und Suche
    void TourKasten() { if (tab != "Studio" || studio.NimmtAuf) return; if (kasten == "fertig" && TourMuster("beat") != null && TourMuster("bass") != null) return; kasten = "fertig"; strahl.SpurWahl = -1; TourSetze("sorteWahl", -1); TourSetze("suchText", ""); TourSetze("regalGross", false); StudioLinksZeigen(); UpdateLayout(); if (TourMuster("beat") == null || TourMuster("bass") == null) { TourSetze("paketWahl", ""); StudioLinksZeigen(); } } // ein leeres eigenes Paket hilft hier nicht, dann das erste
    void TourLege(string art) { TourKasten(); var m = TourMuster(art); if (m != null) Anhaengen(m); }
    int tourZahl; TourSchritt TourLegen(string art, string text) { return new TourSchritt { Text = text, Seite = "Studio", Ziele = new[] { art, "spur" }, Ziehen = true, Davor = () => { TourKasten(); tourZahl = studio.Bausteine.Count; }, Bereite = TourKasten, Fertig = () => !strahl.Zieht && studio.Bausteine.Count > tourZahl, Tu = () => TourLege(art) }; }
    // Einmalig, dann nie wieder
    string TourLohn(string name, int n, string sonst) { if (Stand.Hole("tour:" + name) > 0) return sonst; Stand.Merke("tour:" + name, 1); Laden.Verdiene(n); return Spr.F("Dafür gibt’s {0} Kluntjes.", n); }

    // ---------- Dein erster Song ----------
    SongDatei tourAltDatei; string tourAlt, tourRest; /* was vom Rundgang liegen blieb, das ist nicht ihr Song */ bool tourAltBeispiel; Dictionary<Baustein, double> tourLaengen; UIElement tourInhalt; Border tourLinks; string tourDatei;
    Tour TourSong() {
        var l = new List<TourSchritt>(); Action merkeInhalt = () => { tourLinks = studioLinks; tourInhalt = studioLinks.Child; };
        l.Add(new TourSchritt { Text = "Wir bauen deinen ersten Song. Das hier ist ein Paket: Darin passt alles zusammen. Klick drauf und such dir eins aus.", ImFenster = "Such dir ein Paket aus. Alles darin passt zusammen.", Haltung = "wink", Seite = "Studio", Ziele = new[] { "paket" }, Davor = () => { TourKasten(); merkeInhalt(); }, Fertig = () => { if (studioLinks != tourLinks) { merkeInhalt(); return false; } return kasten == "fertig" && studioLinks.Child != tourInhalt; }, Bereite = () => { TourKasten(); merkeInhalt(); }, Knopf = "Das hier ist gut" });
        l.Add(new TourSchritt { Text = "Das ist ein Beat. Den spielt das Schlagzeug, und alle anderen richten sich danach. Klick drauf und hör rein.", Seite = "Studio", Ziele = new[] { "beat" }, Davor = () => { TourKasten(); studio.ProbeAus(); }, Bereite = TourKasten, Fertig = () => studio.ProbeLaeuft && studio.Probe != null, Tu = () => { var m = TourMuster("beat"); if (m != null) studio.Hoere(m); }, Lob = 1.6 });
        l.Add(TourLegen("beat", "Gut? Dann zieh ihn mit der Maus nach rechts auf die erste Spur. Eine Spur ist eine Zeile für ein Instrument."));
        l.Add(TourLegen("bass", "Jetzt der Bass, das sind die tiefen Töne. Zieh ihn eine Spur tiefer. Das kleine Plus am Baustein geht auch."));
        l.Add(new TourSchritt { Text = Spr.F("Zwei Bausteine, und schon ist es Musik. Drück auf „{0}“! Mit der Leertaste geht es auch.", TourWort("Abspielen")), Seite = "Studio", Ziele = new[] { "abspielen" }, Davor = () => { studio.ProbeAus(); studio.Springe(0); }, Fertig = () => studio.Spielt, Tu = () => { if (!studio.Spielt) StudioSpiel(); }, Lob = 1.5 });
        l.Add(TourLegen("akkorde", "Läuft! Nun Akkorde: mehrere Töne zugleich, wie ein Teppich unter allem. Leg sie einfach dazu."));
        l.Add(TourLegen("melodie", "Fehlt was zum Mitsummen, also eine Melodie. Ab damit auf die nächste Spur."));
        l.Add(new TourSchritt { Text = "Jedes Kästchen ist ein Takt, also viermal klatschen. Zieh den Baustein am rechten Rand länger.", Seite = "Studio", Ziele = new[] { "rand", "weiterrechts" }, Ziehen = true, Davor = () => { strahl.Passe(); tourLaengen = studio.Bausteine.ToDictionary(b => b, b => b.Lang); }, Bereite = () => strahl.Passe(), Fertig = () => { double a; return !strahl.Zieht && studio.Bausteine.Any(b => tourLaengen.TryGetValue(b, out a) && b.Lang > a + .1); }, Tu = () => { var b = TourBlock; if (b == null) return; double bis = Math.Min(studio.Hoechstens(b), b.Lang * 2); if (bis <= b.Lang) return; studio.Merke(); b.Lang = bis; studio.Neu(); StudioNeu(); strahl.Waehle(b); } });
        l.Add(new TourSchritt { Text = nurFinger ? "Halt den Finger lange auf den Baustein. Dann kannst du ihn höher oder tiefer machen, verdoppeln oder etwas dazuspielen." : "Klick den Baustein mit der rechten Maustaste an. Dann kannst du ihn höher oder tiefer machen, verdoppeln oder etwas dazuspielen.", Seite = "Studio", Ziele = new[] { "block" }, Davor = () => tourRechts = false, Bereite = () => strahl.Passe(), Fertig = () => tourRechts, Tu = () => { var b = TourBlock; if (b != null) strahl.Waehle(b); tourRechts = b != null; }, Lob = 2.4 });
        l.Add(new TourSchritt { Text = Spr.F("Das klingt nach dir. Heb ihn auf: Klick auf „{0}“, die kleine Diskette.", TourWort("Speichern")), ImFenster = Spr.F("Gib ihm einen Namen und drück auf „{0}“.", TourWort("Speichern")), Seite = "Studio", Ziele = new[] { "speichern" }, Davor = () => { tourDatei = studioDatei; }, Fertig = () => decke.Visibility != Visibility.Visible && studioDatei != null && studioDatei != tourDatei, Knopf = "Ohne Speichern" });
        l.Add(new TourSchritt { Wort = () => Spr.F("Dein erster Song! Beat, Bass, Akkorde, Melodie: Mehr nehmen die Großen auch nicht. {0}", TourLohn("song", 15, Spr.T("Und jetzt bau dran weiter."))), Egal = () => studio.Bausteine.Count == 0, Haltung = "tanz", Seite = "Studio", Hell = true, Knopf = "Eigene Klänge", Nein = "Fertig", Danach = () => TourStart(TourKlaenge()) });
        return new Tour { Name = "song", Schritte = l, Anfang = TourSongAnfang, Ende = TourSongEnde }; }
    // Der alte Song kommt unter „Deine Songs“ in Sicherheit, dann liegt eine leere Seite da
    void TourSongAnfang() { if (tab != "Studio") Wechsle("Studio"); StudioAn(); if (LiveAn) Umschalten(false); FeldZu(); if (studio.NimmtAuf) studio.AufnahmeFertig(); studio.Halt(); studio.ProbeAus(); if (tourAlt == null || studio.Text() != tourRest) { tourAlt = studio.Bausteine.Count > 0 ? studio.Text() : null; tourAltDatei = studio.Datei; tourAltGeraten = studio.TeileGeraten; tourAltBeispiel = tourAlt == unberuehrt; } StudioLeeren(); studioDatei = null; HinweisWeg(); kasten = "fertig"; StudioLinksZeigen(); strahl.Passe(); }
    void TourSongEnde(bool durch) { if (tourAlt == null) return; if (studio.Bausteine.Count == 0) { TourSongZurueck(); return; } if (!tourAltBeispiel) { tourRest = studio.Text(); Hinweis("ph-folder-open-bold", "Dein Song von vorhin liegt unter „Deine Songs“.", cGelb, "Zurückholen", TourSongZurueck); } else tourAlt = null; }
    void TourSongZurueck() { var t = tourAlt; tourAlt = null; if (t == null || studio.NimmtAuf) return; studio.Halt(); if (!SongSicher()) return; studio.Merke(); try { studio.Lies(t, false, tourAltGeraten); } catch (Exception) { return; } studio.Datei = SongDatei.Noch(tourAltDatei); if (kasten == "spur") kasten = "fertig"; strahl.SpurWahl = -1; strahl.Gewaehlt = null; BlockZeigen(null); StudioLinksZeigen(); StudioNeu(); strahl.Passe(); }

    // ---------- Eigene Klänge ----------
    int tourKlangZahl; bool tourOhne; bool TourNeuerKlang { get { return tourOhne || EigeneKlaenge.Namen.Count > tourKlangZahl; } }
    FrameworkElement TourEffekt { get { return TourFinde("f-effekt", decke, e => e is EffektKachel || e is CheckBox && ((CheckBox)e).Content as string == TourWort("Rückwärts")); } } // Kachel aus der Klangwerkstatt, sonst der alte Schalter
    bool TourEffektAn() { var e = TourEffekt; if (e == null) return false; var c = e as CheckBox; if (c != null) return c.IsChecked == true; var p = VisualTreeHelper.GetParent(e) as Panel; if (p == null) return false; foreach (var k in p.Children.OfType<EffektKachel>()) if (k.An) return true; return false; }
    Tour TourKlaenge() {
        var l = new List<TourSchritt>(); int klaenge = 0, amAnfang = 0; Func<bool> fertigGeholt = () => TourNeuerKlang;
        l.Add(new TourSchritt { Text = Spr.F("Das Studio kann auch deine Geräusche: Klatschen, Singen, Türenknallen. Klick auf „{0}“.", TourWort("Selber machen")), Haltung = "wink", Seite = "Studio", Ziele = new[] { "selber" }, Egal = () => kasten == "selber", Bereite = TourKasten, Fertig = () => kasten == "selber", Tu = () => { kasten = "selber"; StudioLinksZeigen(); } });
        l.Add(new TourSchritt { Wort = () => Spr.F(TourSuche(inhalt, e => e.AllowDrop) != null ? "Drück auf „{0}“. Du hast schon eine Klangdatei? Zieh sie einfach ins Fenster." : "Drück auf „{0}“. Du hast schon eine Klangdatei? Die holst du mit dem Knopf darunter.", TourWort("Aufnehmen")), Seite = "Studio", Ziele = new[] { "aufnehmen", "datei" }, Egal = fertigGeholt, Davor = () => { if (kasten != "selber") { kasten = "selber"; StudioLinksZeigen(); } }, Bereite = () => { kasten = "selber"; StudioLinksZeigen(); }, Fertig = () => decke.Visibility == Visibility.Visible && !TourOrt("f-aufnehmen").IsEmpty || TourNeuerKlang, Knopf = "Ohne Aufnahme", Tu = () => tourOhne = true, Lob = .2 });
        l.Add(new TourSchritt { NurImFenster = true, ImFenster = Spr.F("Drück auf „{0}“ und klatsch oder sag Moin. Dann auf „{1}“.", TourWort("Aufnehmen"), TourWort("Fertig")), Seite = "Studio", Ziele = new[] { "f-aufnehmen" }, Egal = fertigGeholt, Zurueck = 1, Fertig = () => TourNeuerKlang || mikro == null && !TourOrt("f-behalten").IsEmpty && tourGefunden["f-behalten"].IsEnabled, Knopf = "Ohne Aufnahme", Tu = () => { tourOhne = true; DeckeZu(); } });
        l.Add(new TourSchritt { NurImFenster = true, Wort = () => TourEffektWort(), ImFenster = null, Seite = "Studio", Ziele = new[] { "f-effekt" }, Egal = fertigGeholt, Zurueck = 2, Fertig = () => TourNeuerKlang || TourEffektAn(), Knopf = "Ohne Effekt", Lob = 1.6 });
        l.Add(new TourSchritt { NurImFenster = true, ImFenster = Spr.F("Klingt gut? Dann gib ihm einen Namen und drück auf „{0}“.", TourWort("Behalten")), Seite = "Studio", Ziele = new[] { "f-behalten" }, Egal = fertigGeholt, Zurueck = 3, Fertig = () => decke.Visibility != Visibility.Visible && TourNeuerKlang, Knopf = "Doch nicht", Tu = () => { tourOhne = true; DeckeZu(); } });
        l.Add(new TourSchritt { Text = "Da liegt dein Klang. Zieh ihn in den Song, dahin, wo noch Platz ist.", Seite = "Studio", Ziele = new[] { "eigenklang", "spur" }, Ziehen = true, Egal = () => EigeneKlaenge.Namen.Count == 0 || studio.Bausteine.Count(b => b.M.IstKlang) > amAnfang, Davor = () => { if (kasten != "selber") { kasten = "selber"; StudioLinksZeigen(); } klaenge = studio.Bausteine.Count(b => b.M.IstKlang); }, Fertig = () => !strahl.Zieht && studio.Bausteine.Count(b => b.M.IstKlang) > klaenge, Tu = () => { var n = EigeneKlaenge.Namen; var m = TourMuster("eigenklang") ?? (n.Count > 0 ? EigenMuster(n[0]) : null); if (m != null) LegeAnStrich(m); } });
        l.Add(new TourSchritt { Text = Spr.F("Und jetzt „{0}“: Das bist du, mitten im Song.", TourWort("Abspielen")), Seite = "Studio", Ziele = new[] { "abspielen" }, Egal = () => studio.Spielt || studio.Bausteine.All(b => !b.M.IstKlang), Fertig = () => studio.Spielt, Tu = () => { if (!studio.Spielt) StudioSpiel(); }, Lob = 1.5 });
        l.Add(new TourSchritt { Wort = () => tourOhne && EigeneKlaenge.Namen.Count <= tourKlangZahl ? "Auch gut. Das Mikrofon läuft nicht weg, und das Fragezeichen auch nicht." : Spr.F("Aus einer Tür wird ein Schlagzeug. Deine Klänge bleiben auf diesem Computer. {0}", TourLohn("klaenge", 10, Spr.T("Nu man to!"))), Haltung = "hops", Seite = "Studio", Hell = true, Knopf = "Fertig" });
        return new Tour { Name = "klaenge", Schritte = l, Anfang = () => { if (tab != "Studio") Wechsle("Studio"); if (studio.NimmtAuf) studio.AufnahmeFertig(); studio.Halt(); studio.ProbeAus(); if (LiveAn) Umschalten(false); if (kasten != "fertig" && kasten != "selber") { kasten = "fertig"; strahl.SpurWahl = -1; StudioLinksZeigen(); } tourOhne = false; amAnfang = studio.Bausteine.Count(b => b.M.IstKlang); tourKlangZahl = EigeneKlaenge.Namen.Count; } }; }
    string TourEffektWort() { return TourEffekt is CheckBox ? Spr.F("Und jetzt Quatsch: Schalt „{0}“ ein und hör ihn dir an.", TourWort("Rückwärts")) : "Und jetzt Quatsch: Klick auf einen Effekt. Du hörst ihn sofort."; }

    // ---------- Einmal durchs Programm ----------
    Tour TourProgramm() {
        var l = new List<TourSchritt>(); int toene = 0; Instrument vorher = null; Func<string, string, TourSchritt> geh = (seite, text) => new TourSchritt { Text = text, Ziele = new[] { "reiter:" + seite }, Egal = () => tab == seite, Fertig = () => tab == seite, Tu = () => Wechsle(seite), Lob = .4 };
        l.Add(new TourSchritt { Text = "Moin, ich bin Onno. Das ist deine Klaviatur. Drück eine Taste, am Keyboard oder hier mit der Maus.", Haltung = "wink", Seite = "Instrumente", Ziele = new[] { "tasten" }, Davor = () => toene = freieToene, Fertig = () => freieToene != toene, Tu = () => { An(Ton.Von + 24, 90); OnnoGleich(.5, () => Aus(Ton.Von + 24)); } });
        l.Add(new TourSchritt { Text = "Das kann auch ganz anders klingen. Klick auf ein anderes Instrument und probier es aus.", Seite = "Instrumente", Ziele = new[] { "instrument" }, Davor = () => vorher = aktuell, Bereite = () => { filter = "Alle"; ZeigeInstrumente(); }, Fertig = () => aktuell != vorher, Tu = () => Waehle(instrumente[aktuell == instrumente[1] ? 0 : 1], false), Lob = 1.6 });
        l.Add(geh("Songs", "Hier oben wechselst du die Seite. Klick auf „Songs“, da liegen die Lieder."));
        l.Add(geh("Lernen", "Such dir später eins aus. Das Lied wartet, bis du die richtige Taste triffst. Noch nie gespielt? Klick auf „Lernen“."));
        l.Add(geh("Studio", "Hier geht es bei null los, jeden Tag ein Häppchen. Und wer lieber selbst Musik baut, klickt auf „Studio“."));
        l.Add(new TourSchritt { Text = "Hier baust du aus Bausteinen ganze Songs. Zum Schluss zu mir: Die Flamme führt in meine Teestube.", Ziele = new[] { "flamme" }, Fertig = () => stube != null, Tu = () => ZeigeTeestube(), Lob = 0 });
        return new Tour { Name = "programm", Schritte = l, Anfang = () => { if (tab != "Instrumente") Wechsle("Instrumente"); }, Ende = durch => { if (durch) Stand.Merke("tour:programm", 1); } }; }

    // ---------- Nur auf Frage ----------
    // Beim ersten Öffnen sagt Onno einmal, was das Studio kann, mit drei Sprüngen dahin. Danach fragt er nie wieder; die Rundgänge stehen hinter dem Fragezeichen
    bool tourGefragt, studioErst, tourAltGeraten; bool TourOffen { get { return !tourGefragt && Stand.Hole("studio:neu") == 0; } }
    void TourFragen() { if (Program.Test || tour != null || !TourOffen) return; OnnoGleich(.7, () => { if (tab != "Studio" || tour != null || decke.Visibility == Visibility.Visible || studio.Spielt || studio.NimmtAuf || !TourOffen) return; HinweisWeg(); TourStart(TourFrage()); }); }
    Tour TourFrage() {
        tourGefragt = true; Stand.Setze("studio:neu", 1); Func<string, string, Action, Sprung> s = (z, t, tu) => new Sprung { Zeichen = z, Text = t, Tu = tu };
        return new Tour { Name = "frage", Frage = true, Schritte = new List<TourSchritt> { new TourSchritt { Text = studioErst ? "Moin im Studio! Hier kannst du live spielen, an Klängen drehen und aus deiner Stimme Musik machen. Was magst du zuerst?" : "Moin! Dein Studio kann jetzt mehr: live spielen, an Klängen drehen und aus deiner Stimme Musik machen. Was magst du zuerst?", Haltung = "wink", Seite = "Studio", Hell = true,
            Wahl = new[] { s("ph-squares-four-fill", "Live spielen", SprungLive), s("ph-equalizer-fill", "Klang drehen", () => { int n = KlangSpurGut; Leihe(n); KlangDrehen(n); Losspielen(n); }), s("st-mikro", "Stimme aufnehmen", StimmeNeu) } } } }; }
    // Mit offenem Klangfeld sieht man auf einen Blick, was neu ist: Teile als Kacheln und ein Klang zum Drehen
    void SprungLive() { if (!LiveAn) Umschalten(true); int n = KlangSpurGut; if (LiveAn && n >= 0) { FeldZeigen("klang", n); Leihe(n); } if (!LiveAn) return; Losspielen(n); if (studio.Bausteine.Count > 0) Hinweis("ph-play-fill", "Es läuft. Tipp auf andere Kacheln und hör, was passiert.", cGruen); }
    // Los geht es da, wo die Spur zu hören ist, an der gedreht wird
    void Losspielen(int n) { if (studio.Spielt || studio.NimmtAuf || studio.Bausteine.Count == 0) return; if (LiveAn) { var t = studio.SongTeile.FirstOrDefault(x => live.HatWas(n, x)); if (t != null) studio.Live.Starte(t); } else { var b = studio.Bausteine.Where(x => x.Spur == n).OrderBy(x => x.Start).FirstOrDefault(); if (b != null) studio.Springe(b.Start); } studio.Spiele(); StudioStand(); strahl.InvalidateVisual(); }
    // Woran sich gut drehen lässt: die gewählte Spur, sonst eine mit eigenem Klang, sonst die erste, die Töne spielt
    int KlangSpurGut { get { Func<int, bool> geht = i => { bool beat; return i >= 0 && i < studio.Spuren.Count && !SpurFest(i, out beat) && !KlangTrommel(i) && SpurInstrument(i) != null; }; if (geht(strahl.SpurWahl)) return strahl.SpurWahl; var l = Enumerable.Range(0, studio.Spuren.Count).Where(geht).ToList(); /* ein Bass ist aus kleinen Lautsprechern kaum zu hören */ return l.Where(i => SpurInstrument(i).Synth != null).OrderBy(i => SpurInstrument(i).Synth.Art == "bass" ? 1 : 0).Concat(l).DefaultIfEmpty(0).First(); } }
    Button tourKnopf; Button TourKnopf() { tourKnopf = Ui.Knopf("ph-question-bold", null, TourAuswahl); tourKnopf.Width = tourKnopf.Height = 38; tourKnopf.Background = F.Flaeche; tourKnopf.Margin = new Thickness(14, 0, -8, 0); tourKnopf.ToolTip = Ui.Text("Onno zeigt dir, wie alles geht", 13, F.Dunkel); return tourKnopf; }
    void TourAuswahl() {
        if (tour != null) TourAus(false); bool eng = ActualHeight < 640; var s = Ui.Spalte(Ui.Rand(Ui.Fett("Was soll ich dir zeigen?", 26), 0, 0, 44, 4), Ui.Rand(Ui.Text("Du klickst selbst, Onno sagt wo. Aufhören geht jederzeit.", 16, F.Text2), 0, 0, 0, eng ? 8 : 14));
        Action<string, string, string, string, Color, Func<Tour>> k = (name, z, t, u, c, was) => { var tx = Ui.Spalte(Ui.Fett(t, 19), Ui.Text(u, 15, F.Text2)); tx.Width = Math.Min(380, ActualWidth - 260); var r = Ui.Reihe(new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(15), Background = F.Pinsel(c), Child = Ui.Zeichen(z, 28, F.Dunkel) }, Ui.Rand(tx, 16, 0, 10, 0), Stand.Hole("tour:" + name) > 0 ? Ui.Zeichen("ph-check-bold", 20, F.Gut) : new Border { Width = 20 }); var b = Ui.Knopf(r, () => { DeckeZu(); if (was == null) AnfangVonVorn(); else TourStart(was()); }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(12, eng ? 5 : 10, 12, eng ? 5 : 10); b.Tag = new CornerRadius(20); b.Margin = new Thickness(0, 0, 0, eng ? 5 : 9); s.Children.Add(b); };
        k("anfang", "ph-hand-waving-fill", "Die ersten Töne", "Noch nie gespielt? In einer Minute kannst du ein Lied", cGruen, null); k("programm", "ph-piano-keys-fill", "Das ganze Programm", "Instrumente, Songs, Lernen, Studio und die Teestube", F.C("#5CC8D7"), TourProgramm); k("song", "ph-equalizer-fill", "Dein erster Song", "Im Studio, in drei Minuten. Dein alter Song bleibt dir.", F.C("#FFC857"), TourSong); k("klaenge", "st-mikro", "Eigene Klänge", "Aufnehmen, verzaubern, in den Song legen", cRosa, TourKlaenge); var rede = Ui.Text("Wie viel darf Onno reden?", 15, F.Text2); rede.VerticalAlignment = VerticalAlignment.Center; rede.Margin = new Thickness(0, 0, 12, 0); var zeile = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) }; zeile.Children.Add(rede); zeile.Children.Add(OnnoWahl()); s.Children.Add(zeile); if (Online.MeldenDa) { var pm = Ui.Knopf("st-melden", "Problem melden", () => { DeckeZu(); Online.Melden(this); }); pm.FontSize = 15; pm.Margin = new Thickness(0, 12, 0, 0); s.Children.Add(Links(pm)); }
        s.Children.Add(Ui.Reihe(WerLink(), ErwachsenKnopf(), Ui.Rand(SprachWahl(), 14, 12, 0, 0))); Decke(s, 580); }
}
}
