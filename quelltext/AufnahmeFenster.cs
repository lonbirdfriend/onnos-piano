// Was von Aufnahme, Behalten und Welle am Fenster hängt. Wer die Stücke an andere Stellen setzt, ändert nur hier etwas
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    Spielspeicher spielspeicher; BehaltenKnopf behaltenKnopf; AufnahmeLauf aufLauf; AufnahmeAnsicht aufAnsicht; Moment moment; MomentAnsicht momentAnsicht; TrommelFelder trommelFelder; WelleReiter welleReiter, feldWelle; double aufBild; Instrument vorTrommeln;
    // Einmal, wenn das Studio zum ersten Mal aufgeht
    void AufnahmeAn() { spielspeicher = new Spielspeicher { Uhr = () => studio.UhrJetzt, Ort = () => studio.JetztOrt, Mit = () => aktuell, Taub = () => tab != "Studio" || studio.NimmtAuf || studio.Dazu != null }; klang.Mitschnitt += spielspeicher.Hoert; behaltenKnopf = new BehaltenKnopf(spielspeicher) { Klick = BehaltenJetzt }; if (behaltenPlatz != null) behaltenPlatz.Child = behaltenKnopf; }
    double AufAb { get { return Math.Max(0, Math.Min(Studio.MaxLang - 4, Math.Floor(studio.Anfang / 4 + 1e-6) * 4)); } }
    // Aufnehmen mit dem Mikrofon. spur: -1 = auf die gewählte oder die erste freie
    public void AufnahmeZeigen(int spur, SongTeil teil = null) {
        StudioAn(); if (studio.NimmtAuf) return; studio.Halt(); studio.ProbeAus(); MikroAus(); double ab = teil == null ? AufAb : teil.Start; if (spur < 0) spur = strahl != null && strahl.SpurWahl >= 0 ? strahl.SpurWahl : Enumerable.Range(0, studio.Spuren.Count).Where(i => studio.Bausteine.All(b => b.Spur != i)).DefaultIfEmpty(studio.Spuren.Count - 1).First();
        aufLauf = new AufnahmeLauf(studio, klang) { Spur = spur, Start = ab, Gelegt = b => { if (strahl != null) strahl.Waehle(b); StudioNeu(); SpurInsBild(b); } }; aufAnsicht = new AufnahmeAnsicht(aufLauf) { SongDa = studio.Bausteine.Count > 0, Zu = DeckeZu, Hoerend = () => studio.Spielt, Hoer = () => { if (studio.Spielt) studio.Halt(); else { studio.Anfang = aufLauf.Baustein.Start; studio.Spiele(); } }, Einspielen = () => { DeckeZu(); kasten = "einspielen"; StudioLinksZeigen(); } }; aufAnsicht.Neu();
        var l = aufLauf; DeckeFest(aufAnsicht, 760, () => { l.Zu(); aufLauf = null; aufAnsicht = null; studio.Halt(); eigenListe = null; StudioNeu(); StudioLinksZeigen(); SpurInsBild(strahl.Gewaehlt); }); }
    // Eine neue Aufnahme liegt oft auf der untersten Spur, in kleinen Fenstern wäre sie sonst nicht zu sehen
    void SpurInsBild(Baustein b) { if (b == null || strahl == null || LiveAn) return; UpdateLayout(); strahl.ZeigeSpur(b.Spur); BlockZeigen(strahl.Gewaehlt); }
    public void MomentZeigen() {
        StudioAn(); studio.Halt(); studio.ProbeAus(); MikroAus(); var m = moment = new Moment(studio, klang, instrumente) { Geaendert = () => { if (strahl != null) StudioNeu(); }, Spielbar = i => Waehle(i, false) }; momentAnsicht = new MomentAnsicht(m) { Zu = DeckeZu, ZuDenTrommeln = () => { var danach = blattDanach; blattDanach = null; DeckeZu(); TrommelnZeigen(); blattDanach = danach; } }; momentAnsicht.Neu();
        DeckeFest(momentAnsicht, 640, () => { bool da = m.Ist == Moment.Lage.Spielt; m.Zu(da); if (da) { stimmeNeu = studio.Spuren.Select((s, i) => SpurInstrument(i)).Where(i => i != null && i.Synth != null && i.Synth.Aufnahme != null).Select(i => i.Synth.Aufnahme).LastOrDefault(); if (StimmSpur >= 0 && strahl != null) strahl.SpurWahl = StimmSpur; } moment = null; momentAnsicht = null; eigenListe = null; StudioNeu(); StudioLinksZeigen(); if (strahl != null) strahl.Passe(); BlattFertig(da); }); }
    // Trommeln ohne Mikrofon: losklopfen, und „Das behalten!“ macht einen Beat daraus
    public void TrommelnZeigen() {
        StudioAn(); studio.ProbeAus(); vorTrommeln = aktuell; Waehle(StudioKasten.Sets[0], false); spielspeicher.Vergiss(); trommelFelder = new TrommelFelder { Height = 236, An = (t, v) => An(t, v), Aus = Aus }; var knopf = new BehaltenKnopf(spielspeicher) { HorizontalAlignment = HorizontalAlignment.Left, Klick = TrommelnBehalten }; var fuss = new Grid { MinHeight = 46, Margin = new Thickness(0, 14, 0, 0) }; fuss.Children.Add(knopf); trommelKnopf = knopf;
        DeckeFest(Ui.Spalte(Ui.Fett("Beat klopfen", 27), Ui.Rand(AufnahmeTeile.Lang("Klopf einfach los. Gefällt es dir, behältst du es, und ich rücke es in den Takt.", 15.5, F.Text2), 0, 2, 0, 14), trommelFelder, fuss), 820, () => { trommelFelder = null; trommelKnopf = null; if (vorTrommeln != null) Waehle(vorTrommeln, false); vorTrommeln = null; BlattFertig(studio.Bausteine.Count > 0); }); } BehaltenKnopf trommelKnopf;
    public void BehaltenJetzt() {
        if (spielspeicher == null) return; var r = studio.Behalte(spielspeicher.Letztes(), strahl != null && strahl.SpurWahl >= 0 ? strahl.SpurWahl : -1); spielspeicher.Vergiss(); behaltenKnopf.Takt(Jetzt + 1); if (r == null) return; if (r.Muster != null && r.Gut) eigeneMuster.Insert(0, r.Muster); if (tab == "Studio") { StudioNeu(); if (r.Baustein != null) { strahl.Waehle(r.Baustein); SpurInsBild(r.Baustein); } StudioLinksZeigen(); if (r.Gut && r.Baustein == null) LiveZeige(r.Muster); } Hinweis(r.Gut ? "ph-check-bold" : "ph-x-bold", r.Satz, r.Gut ? cGruen : cGelb); }
    // Der Inhalt vom Reiter „Welle“, fertig verdrahtet. Wer ihn einhängt, ruft Zeige(b), sobald etwas anderes gewählt ist
    public WelleReiter WelleBauen() { Baustein hoert = null; return new WelleReiter(studio) { Vorher = studio.Merke, Nachher = StudioNeu, Sagt = t => Hinweis("ph-music-notes-fill", t, cGelb), Hoer = b => { if (studio.ProbeLaeuft) studio.ProbeAus(); else { hoert = b; studio.Halt(); studio.HoereBaustein(b); } }, Hoerend = () => studio.ProbeLaeuft }; }
    public void WelleZeigen(Baustein b) { if (!WelleReiter.Geht(b)) return; strahl.Waehle(b); welleReiter = WelleBauen(); welleReiter.Height = 340; welleReiter.Zeige(b); DeckeFest(welleReiter, 860, () => { studio.ProbeAus(); welleReiter = null; }); }
    // Das Mikrofon ist nur offen, solange man es sieht
    void AufnahmeAus() { if (aufLauf != null) aufLauf.Zu(); if (moment != null && moment.MikroOffen) moment.Stopp(); }
    void AufnahmeTakt() {
        double dt = Math.Min(.1, Math.Max(0, Jetzt - aufBild)); aufBild = Jetzt; if (decke.Visibility != Visibility.Visible || tab != "Studio") { if (aufLauf != null || moment != null) AufnahmeAus(); }
        if (aufAnsicht != null) aufAnsicht.Takt(dt); if (momentAnsicht != null) momentAnsicht.Takt(dt); if (trommelFelder != null) trommelFelder.Takt(Jetzt, tasten.Unten); if (trommelKnopf != null) trommelKnopf.Takt(Jetzt); if (welleReiter != null) welleReiter.Takt(); if (feldWelle != null) { feldWelle.OhneName = feldDeckt; feldWelle.Takt(); } if (behaltenKnopf != null) behaltenKnopf.Takt(Jetzt); }
}
}
