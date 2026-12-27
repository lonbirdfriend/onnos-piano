// Bilder der Programmseiten für Webseite und Store, nur in der Probefassung: ein eigenes Fenster in 1920 mal 1080, ein gut gefüllter Spielstand, der nirgends gespeichert wird.
// Aufruf: --medien <ordner> [seite,…]   Mit KLAVIER_SPRACHE=en entstehen dieselben Bilder auf Englisch
#if PROBE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    public static int Medien(string[] a) {
        Directory.CreateDirectory(a[1]); int code = 4; var app = new Application(); app.DispatcherUnhandledException += (s, e) => { Console.Error.WriteLine("Medien: " + e.Exception); e.Handled = true; code = 3; app.Shutdown(3); };
        MedienStand(); MidiEingang.Probe = new[] { "Keyboard" }; /* kein fremder Produktname in der Werbung */ Stand.Setze("geraet:Keyboard:von", 36); Stand.Setze("geraet:Keyboard:bis", 96); var k = new Klang(true); k.Laut(0); var f = new Fenster(k) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Left = -6000, Top = 0, Width = 1920, Height = 1080 };
        f.Loaded += (s, e) => f.Dispatcher.BeginInvoke(new Action(() => { try { code = f.MedienBilder(a[1], a.Skip(2).Where(x => !x.Contains("=")).SelectMany(x => x.Split(',')).ToArray(), a.Contains("fach=2") ? 2 : 1); } catch (Exception x) { code = 1; Console.Error.WriteLine("Medien: " + x); } app.Shutdown(); }), DispatcherPriority.ApplicationIdle); app.Run(f); return code; }

    // ---------- Der Spielstand: jemand, der seit zwölf Tagen dabei ist ----------
    static void Meins(string id) { Stand.Setze("hab:" + Mit(id).Key, 1); } static Stueck Mit(string id) { var s = Stueck.Aus(id.Contains(":") ? id : id + ":0"); if (s == null) throw new Exception("Das Stück " + id + " gibt es nicht."); return s; }
    static void Trage(string ids) { foreach (var p in Ding.Kleid) Laden.Zieh(p, null); foreach (var s in Film.Stuecke(ids)) { Stand.Setze("hab:" + s.Key, 1); Laden.Zieh(s.D.Platz, s); } }
    static void Stell(string id, double x, double y, bool spiegel = false, int prozent = 100) { Meins(id); new Platziert { S = Mit(id), X = x, Y = y, Spiegel = spiegel, Prozent = prozent }.Merke(); }
    static void Leg(string platz, string id) { Meins(id); Laden.Zieh(platz, Mit(id)); }
    static void MedienStand() {
        for (int i = 0; i < 12; i++) Stand.Setze(Tag(DateTime.Now.AddDays(-i)), 1); foreach (int i in new[] { 14, 15, 17, 18, 19, 21, 24, 25 }) Stand.Setze(Tag(DateTime.Now.AddDays(-i)), 1); foreach (var x in new[] { "willkommen", "startgeld", "tour:nie", "hut" }) Stand.Setze(x, 1); Stand.Setze("kiste", Laden.TagNr(DateTime.Now) + 1); Stand.Setze("muenzen", 385); Stand.Setze("muenzen:alle", 1460);
        foreach (var l in lektionen.TakeWhile(x => x.Id != "leiter")) Stand.Setze("lektion:" + l.Id, 1); foreach (var x in new[] { "noten:0=3", "noten:1=2", "blatt:0=2", "rhythmus:0=3", "rhythmus:1=3", "gehoer:0=3", "gehoer:1=2", "akkord:0=3" }) { var t = x.Split('='); Stand.Setze("tr:" + t[0], int.Parse(t[1])); }
        var sterne = new[] { "Alle meine Entchen=3", "Bruder Jakob=3", "Freude, schöner Götterfunken=3", "Hänschen klein=3", "Alle Vögel sind schon da=2", "Der Kuckuck und der Esel=3", "Backe, backe Kuchen=3", "Hopp, hopp, hopp=2", "Summ, summ, summ=3", "Morgen kommt der Weihnachtsmann=3", "Ein Vogel wollte Hochzeit machen=1", "Der Mai ist gekommen=2", "Onnos Morgenflug=2", "Kluntjewalzer=1" }; foreach (var x in sterne) { var t = x.Split('='); Stand.Setze("song:" + t[0] + ".mid", int.Parse(t[1])); }
        int jetzt = (int)(DateTime.Now - new DateTime(2026, 1, 1)).TotalMinutes, n = 0; foreach (var x in new[] { "Freude, schöner Götterfunken", "Für Elise (Thema)", "Onnos Morgenflug", "Bruder Jakob" }) Stand.Setze("zuletzt:" + x + ".mid", jetzt - 60 * n++);
        // Die Teestube, hübsch eingerichtet
        foreach (var d in Ding.Alle.Where(x => x.IstMoebel && x.Preis == 0)) for (int i = 0; i < d.Paletten.Count; i++) Stand.Setze("moebel:" + new Stueck { D = d, F_ = i }.Key, -1);
        Leg("tapete", "e9-farn"); Leg("diele", "b8-fischgraet"); Leg("draussen", "a9-leuchtturm");
        Stell("e9-salon", 500, 712); Stell("fenster-deich", 440, 262); Stell("c7-lichterkette", 455, 66); Stell("e1-leuchtschrift", 775, 205);
        Stell("a8-klavier", 185, 640); Stell("a8-ohrensessel", 830, 668, true); Stell("e6-monstera", 645, 600); Stand.Setze("drinnen", 1);
        foreach (var platz in new[] { "wand", "klein", "teppich", Mit("pulli-norweger").D.Platz }) foreach (var d in Ding.Alle.Where(x => x.Platz == platz && x.Preis > 0).OrderBy(x => x.Preis).ThenBy(x => x.Id).Take(platz == "wand" ? 29 : 18)) Stand.Setze("hab:" + new Stueck { D = d, F_ = 0 }.Key, 1); }

    // ---------- Knipsen ----------
#if NETZ
    static void Knipse(FrameworkElement was, Brush grund, double fach, string ziel) { double b = was.ActualWidth, h = was.ActualHeight; var r = new RenderTargetBitmap((int)Math.Round(b * fach), (int)Math.Round(h * fach), 96 * fach, 96 * fach, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { if (grund != null) c.DrawRectangle(grund, null, new Rect(0, 0, b, h)); } r.Render(d); r.Render(was); Film.Sichere(r, ziel); }
#else
    static void Knipse(FrameworkElement was, Brush grund, double fach, string ziel) { double b = was.ActualWidth, h = was.ActualHeight; var r = new RenderTargetBitmap((int)Math.Round(b * fach), (int)Math.Round(h * fach), 96 * fach, 96 * fach, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { if (grund != null) c.DrawRectangle(grund, null, new Rect(0, 0, b, h)); c.DrawRectangle(new VisualBrush(was) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, b, h), Stretch = Stretch.Fill }, null, new Rect(0, 0, b, h)); } r.Render(d); Film.Sichere(r, ziel); }
#endif
    void Ruhig() { UpdateLayout(); Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle); UpdateLayout(); }
    // Spielt ein Lied bis zur Stelle und hält kurz nach dem nächsten Anschlag an, die klingenden Tasten sind gedrückt
    void SpielBis(string datei, string wie, string welche, double sek) { modus = wie; hand = welche; Oeffne(datei); VonVorn(); laeuft = true; for (int i = 0; i < 20000 && !fertig && (T < sek || !lied.Noten.Any(n => n.Hand != 'x' && T - n.T > .05 && T - n.T < .12)); i++) { foreach (var n in lied.Noten.Where(n => n.Mein && !n.Ok && Math.Abs(n.T - T) < .02).ToList()) SongTon(n.M); Schritt(.02); } Gedrueckt(); }
    void Gedrueckt() { tasten.Unten.Clear(); foreach (var n in lied.Noten.Where(n => n.Hand != 'x' && n.Mein && n.T <= T && n.T + n.D * .97 > T)) tasten.Unten.Add(n.M); letzte = uhrwerk.ElapsedMilliseconds; StartText("Pause"); Zeichne(); tasten.InvalidateVisual(); }
    static string Lied_(string name) { return Directory.GetFiles("Lieder", name + ".mid", SearchOption.AllDirectories)[0]; } static void Zeig(string noten, string balken, string live) { foreach (var x in new[] { "noten=" + noten, "balken=" + balken, "live=" + live, "licht=1", "finger=1", "lang=0" }) { var t = x.Split('='); Stand.Setze("ansicht:" + t[0], int.Parse(t[1])); } }
    void Tastenzahl(int n) { if (Geraet.Tasten == n) return; int von = Geraet.Tiefste(n); Geraet.Merke(von, von + n - 1); spuerer.Setze(0); SetzeOktave(0); TastenZeigen(); }
    void Leer() { Stand.Setze("muenzen", 385); muenzZahl.Text = "385"; muenzPlus.Text = ""; muenzPlus.MinWidth = 0; muenzZahl.Visibility = Visibility.Visible; muenzSumme = 0; DeckeZu(); laeuft = false; Stopp(); lied = gemerkt = null; tasten.Unten.Clear(); tasten.InvalidateVisual(); HinweisWeg(); Tastenzahl(61); }
    void Stube(string seite, string ort) { ZeigeTeestube(seite); DeckeSofort(); drinnen = ort == "drinnen"; raumPlatz = drinnen ? "boden" : "draussen"; if (stubeTab != "raum") { BuehneLaden(); SeiteZeigen(); } StubenLauf(.8); } void StubenLauf(double s) { for (double t = 0; t < s; t += .02) stube.Takt(.02); }
    int MedienBilder(string ordner, string[] nur, double fach) {
        aktuell = instrumente[0]; Warte(500); int zahl = 0; Film.Setz(this, "zufall", new Random(8)); Action<string> bild = n => { Ruhig(); Knipse((FrameworkElement)Content, Background, fach, Path.Combine(ordner, n + ".png")); Console.WriteLine("  " + n); zahl++; };
        var seiten = new List<KeyValuePair<string, Action>>(); Action<string, Action> dazu = (n, x) => seiten.Add(new KeyValuePair<string, Action>(n, x));
        dazu("startseite", () => { Trage("tuch-punkte,pulli-norweger"); Wechsle("Instrumente"); Waehle(instrumente[0], false); HeldZeigen(); Warte(300); foreach (int m in new[] { 60, 64, 67, 72 }) tasten.Unten.Add(m); tasten.InvalidateVisual(); });
        dazu("lieder", () => { gemerkt = lied = null; Wechsle("Songs"); });
        dazu("lied-balken", () => { Zeig("0", "1", "1"); Wechsle("Songs"); if (Spr.En) SpielBis(Lied_("Old MacDonald"), "mitspielen", "b", 9.4); else SpielBis(Lied_("Freude, schöner Götterfunken"), "mitspielen", "b", 9.4); });
        dazu("lied-noten", () => { Zeig("1", "0", "0"); Wechsle("Songs"); SpielBis(Lied_("Für Elise (Thema)"), "ueben", "b", 6.2); });
        dazu("lied-notenblatt", () => { Zeig("1", "0", "0"); Wechsle("Songs"); SpielBis(Lied_("Kluntjewalzer"), "mitspielen", "b", 9.0); });
        dazu("lied-beides", () => { Zeig("1", "1", "0"); Wechsle("Songs"); SpielBis(Lied_("Onnos Morgenflug"), "mitspielen", "b", 8.1); });
        dazu("lernweg", () => { stufeOffen = 0; Wechsle("Lernen"); });
        dazu("lektion", () => { Wechsle("Lernen"); Beginne(lektionen.First(x => x.Id == "rechts")); LektionTon(60); LektionTon(62); tasten.Unten.Add(62); ZeigeSchritt(); });
        dazu("lektion-stueck", () => { Wechsle("Lernen"); var l = lektionen.First(x => x.Id == "rechts"); Beginne(l); nr = Array.FindIndex(l.S, x => x.Art == "stueck"); SchrittStart(); VonVorn(); laeuft = true; for (int i = 0; i < 9000 && T < 5.2; i++) { foreach (var n in Gruppe().Where(n => n.T <= T + .02)) SongTon(n.M); Schritt(.02); } Gedrueckt(); });
        dazu("auswertung", () => { Trage("a1-strohhut,a4-latzhose"); Zeig("1", "1", "0"); Wechsle("Songs"); zeigAuswertung = true; modus = "mitspielen"; hand = "b"; Oeffne(Lied_("Alle meine Entchen")); VonVorn(); Durch(true); DeckeSofort(); AuswertungBis(14); auswertung.Vogel.V.Spiele("lach"); AuswertungBis(.9); zeigAuswertung = false; });
        dazu("gehoer", () => { Wechsle("Lernen"); GehoerLos(1); if (warte != null) warte.Stop(); gehoer.Nr = 3; gehoer.Punkte = 3; gehoer.Spielt = false; ZeigeGehoer(Spr.T("Jetzt du. Der erste Ton leuchtet."), null); LektionTon(gehoer.Toene[0]); tasten.Unten.Add(gehoer.Toene[0]); tasten.InvalidateVisual(); });
        dazu("studio", () => { Wechsle("Studio"); StudioKasten.Beispiel(studio, instrumente); studio.Anfang = 18; Warte(700); });
        dazu("looper", () => { Wechsle("Looper"); var f = Path.Combine(Path.GetTempPath(), "klavier-medien-" + System.Diagnostics.Process.GetCurrentProcess().Id + ".loop"); File.WriteAllText(f, MedienLoop(), new UTF8Encoding(false)); try { loop.Lade(f, instrumente); } finally { File.Delete(f); } ZeigeLooper(); LoopBild(); Warte(900); });
        dazu("laden", () => { Trage("a1-elbsegler,b10-trenchcoat"); Stube("laden", "draussen"); });
        dazu("schrank", () => { foreach (var x in "hut-bommel,a1-strohhut,a1-suedwester,a1-koch,a1-detektiv,a1-basken,a2-klavier,a2-propeller,b1-kopfhoerer,b1-jazzhut,b4-sonnenhut,c1-zauberhut,c1-krone,c10-pilot,d8-sonnenblume,c2-dreispitz".Split(',')) Meins(x); Trage("d1-klavierpulli,d3-klavierbrille,a2-klavier"); schrankPlatz = "hut"; Stube("schrank", "drinnen"); });
        dazu("zimmer", () => { Trage("pulli-norweger,hut-bommel"); Stube("raum", "drinnen"); raumPlatz = "wand"; SeiteZeigen(); StubenLauf(.4); });
        dazu("teestube", () => { Trage("pulli-norweger,hut-bommel"); foreach (var x in "d1-klavierpulli,a4-latzhose,a4-friesennerz,b6-daunenjacke,b10-trenchcoat".Split(',')) Meins(x); schrankPlatz = Mit("pulli-norweger").D.Platz; Stube("schrank", "drinnen"); stube.V.Spiele("tee"); StubenLauf(3.4); });
        dazu("spaziergang", () => { Trage("a4-friesennerz,a1-elbsegler"); RuheStart(true); ruhe.BeginAnimation(OpacityProperty, null); ruhe.Opacity = 1; Film.Weg(ruhe.B, "w2-strand,w1-sielhafen,w1-faehre", new Random(3)); ruhe.B.Strecke = ruhe.B.Pos(1) - .1; ruhe.B.V.Spiele("bummel"); ruhe.Children[1].Visibility = Visibility.Hidden; /* die Uhrzeit von eben passt nicht zum Tageslicht */ for (double t = 0; t < 3; t += .02) ruhe.Weiter(.02); });
        dazu("keyboard", () => { Wechsle("Instrumente"); ZeigeKeyboard(); DeckeSofort(); foreach (int m in new[] { 60, 64, 67 }) tasten.Unten.Add(m); if (mini != null) mini.InvalidateVisual(); });
        dazu("keyboard-zaehlen", () => { Wechsle("Instrumente"); EinrichtenLos(true); DeckeSofort(); NachTon(36); DeckeSofort(); });
        foreach (int zahl_ in new[] { 25, 49, 61, 88 }) { int n = zahl_; dazu("tasten-" + n, () => { Tastenzahl(n); Zeig("1", "1", "0"); Wechsle("Songs"); SpielBis(Lied_(Spr.En ? "Mary Had a Little Lamb" : "Alle meine Entchen"), "mitspielen", n < 49 ? "r" : "b", 7.2); }); }
        dazu("szene-zimmer", () => { Trage("pulli-norweger,hut-bommel"); Stube("serie", "drinnen"); stube.V.Spiele("wink"); StubenLauf(1); Ruhig(); Knipse(stube.B, null, 2000 / stube.B.ActualWidth, Path.Combine(ordner, "szene-zimmer.png")); });
        foreach (var s in seiten.Where(x => nur.Length == 0 || nur.Contains(x.Key))) { Leer(); if (ruhe != null) RuheEnde(); s.Value(); if (s.Key.StartsWith("szene")) { zahl++; Console.WriteLine("  " + s.Key); } else bild(s.Key); }
        Console.WriteLine("Medien: " + zahl + " Bilder"); return zahl > 0 ? 0 : 5; }
    // Ein kleines Studiostück aus den Bausteinen des Pakets Lofi, gespielt nur mit Klängen unter CC0. Das Schlagzeug wandert dafür auf die Elektro-Drums
    static readonly Dictionary<int, int> aufElektro = new Dictionary<int, int> { { 36, 48 }, { 37, 66 }, { 38, 50 }, { 39, 63 }, { 42, 52 }, { 46, 54 }, { 49, 55 }, { 51, 53 }, { 54, 64 }, { 70, 64 } };
    public static int StudioMischung(string was, List<Instrument> instrumente, string ziel) {
        var p = StudioPakete.Lade(StudioPakete.Ordner, instrumente, null).First(x => x.Kurz == was); using (var s = new Studio(new Klang(false))) {
            s.Leere(); s.SetzeTempo(84); s.SetzeStimmung(p.Stimmung); s.Spuren.Clear(); for (int i = 0; i < 4; i++) s.Spuren.Add(new StudioSpur { Laut = new[] { .75, .8, .62, .8 }[i], Hall = new[] { .08, .05, .3, .4 }[i] });
            Action<string, int, double, double, string> lege = (name, spur, ab, lang, mit) => { var m = p.Hole(name).Kopie(); m.Mit = instrumente.First(x => x.Name == mit); if (m.Beat) { m.Art = "eigen"; m.Folgt = false; m.Noten = m.Noten.Select(n => new LNote { T = n.T, D = n.D, M = aufElektro[n.M], V = n.V }).ToList(); } s.Bausteine.Add(new Baustein { M = m, Spur = spur, Start = ab * 4, Lang = lang * 4 }); };
            lege("Fensterbank leise", 0, 1, 1, "Elektro-Drums"); lege("Fensterbank Refrain", 0, 2, 5, "Elektro-Drums"); lege("Kakao Refrain", 1, 2, 5, "E-Bass"); lege("Plüschsofa Rhythmus", 2, 0, 7, "80er E-Piano"); lege("Schneekugel Frage", 3, 0, 2, "Kalimba"); lege("Papierboot Refrain", 3, 2, 4, "Klarinette"); lege("Schneekugel Antwort", 3, 6, 1, "Kalimba");
            s.Neu(); File.WriteAllBytes(ziel, s.AlsWav()); Console.WriteLine("Studio: " + string.Join(", ", s.Bausteine.Select(x => x.M.Mit.Name + " aus " + x.M.Mit.Datei).Distinct().ToArray())); } return 0; }
    // Vier Spuren über zwei Akkorde, so wie man sie nacheinander einspielt
    static string MedienLoop() {
        var r = new StringBuilder("KlavierLoop|1|96|16|Pop\n"); int[][] akk = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } }; var w = System.Globalization.CultureInfo.InvariantCulture; Action<double, double, int, int> n = (t, d, m, v) => r.Append("n|" + t.ToString(w) + "|" + d.ToString(w) + "|" + m + "|" + v + "\n");
        r.Append("spur|Klavier|0.9|0\n"); for (int i = 0; i < 4; i++) foreach (int m in akk[i]) { n(i * 4, 1.8, m, 74); n(i * 4 + 2.5, 1.2, m, 66); }
        r.Append("spur|E-Bass|1|0\n"); for (int i = 0; i < 4; i++) { n(i * 4, 1.4, akk[i][0] - 24, 92); n(i * 4 + 1.5, .9, akk[i][0] - 24, 80); n(i * 4 + 3, .9, akk[i][2] - 24, 84); }
        r.Append("spur|Kalimba|1|0\n"); var mel = new[] { 72, 76, 79, 76, 72, 71, 69, 72, 69, 65, 69, 72, 74, 71, 67, 71 }; for (int i = 0; i < 16; i++) n(i + (i % 4 == 2 ? .5 : 0), .8, mel[i], 86);
        r.Append("spur|Himmelschor|0.6|0\n"); for (int i = 0; i < 4; i++) n(i * 4, 3.9, akk[i][1] + 12, 58); return r.ToString(); }
}
}
#endif
