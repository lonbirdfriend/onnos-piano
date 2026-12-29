// DJ-Set: Sichern und Öffnen im Ordner „Eigene Sets“, das erste Set, und der Mitschnitt mit dem, was danach aus ihm wird
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    static string setOrdner; static string SetOrdner { get { return setOrdner ?? Profile.Eigen("Eigene Sets"); } } static bool OhneSets { get { return Program.Test && setOrdner == null; } } // Der Selbsttest rührt den echten Ordner nie an
    LetzterStand letztesSet; string djDatei, djUnberuehrt; int djGesehen, djSichernFehlt; double djRuhe, djSeit = -1, djWieder;

    // ---------- Der letzte Stand ----------
    void DjHolen() {
        bool da = false; djDatei = null; letztesSet = null; if (!OhneSets) { letztesSet = new LetzterStand(SetOrdner, "Zuletzt", ".set"); da = letztesSet.Lies(t => { dj.Lies(t); djDatei = DjStandDatei(t); djUnberuehrt = t.EndsWith("\ndatei|*\r\n") ? dj.Text() : null; }) && dj.Bausteine.Count > 0; } if (!da) DjErstes(); dj.Vergiss(); dj.Geaendert = false;
        if (letztesSet != null && letztesSet.Beiseite != null) Hinweis("st-note-datei", Spr.F("Dein letztes Set war beschädigt. Die kaputte Datei heißt jetzt „{0}“, weggeworfen ist nichts.", letztesSet.Beiseite), cGelb); }
    static string DjStandDatei(string t) { int i = t.LastIndexOf("\ndatei|"); var n = i < 0 ? "" : t.Substring(i + 7).Trim(); if (n == "" || n == "*" || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null; var f = Path.Combine(SetOrdner, n); return File.Exists(f) ? f : null; }
    void DjSichern(bool warten) {
        if (dj == null || letztesSet == null || !dj.Geaendert) return; int nr = dj.Aenderung; var t = dj.Text(); t += "datei|" + (t == djUnberuehrt ? "*" : Path.GetFileName(djDatei ?? "")) + "\r\n"; var wo = letztesSet; Action a = () => { try { wo.Schreib(t, nr); djSichernFehlt = 0; dj.Gesichert(nr); } catch (Exception) { if (++djSichernFehlt == 3) Dispatcher.BeginInvoke(new Action(() => Hinweis("ph-floppy-disk-bold", "Dein Set lässt sich gerade nicht sichern. Ist die Festplatte voll?", cRot))); } }; if (warten) a(); else Task.Factory.StartNew(a); }
    // Läuft alle halbe Sekunde mit: zwei Sekunden nach der letzten Änderung, spätestens nach fünfzehn
    void SetWache() { if (dj == null || letztesSet == null || Program.Test && !sichernProbe) return; if (dj.Aenderung != djGesehen) { djGesehen = dj.Aenderung; djRuhe = Jetzt; if (djSeit < 0) djSeit = Jetzt; } if (djSeit < 0 || Jetzt < djWieder || Mouse.LeftButton == MouseButtonState.Pressed || Jetzt - djRuhe < 2 && Jetzt - djSeit < 15) return; djWieder = Jetzt + 4; DjSichern(false); if (!dj.Geaendert) djSeit = -1; }

    // Der Abgleich mit dem Konto fragt, ob er gerade darf, und sagt, was er getauscht hat (OnlineSeiten.cs)
    const string zuletztSet = "Eigene Sets/Zuletzt.set";
#if !NETZ
    bool DjOnlineFrei(Standpaket neu, Standpaket alt) { return dj == null || auftritt == null && !dj.Spielt && !dj.Wartet && !pult.NimmtAuf && !pult.Schneidet && (ZuletztGleich(neu, alt, zuletztSet) || tab != "DJ-Set" && !dj.Geaendert); }
    void DjOnlineFrisch(Standpaket neu, Standpaket alt) { if (dj == null || ZuletztGleich(neu, alt, zuletztSet)) return; dj.Halt(); DjHolen(); DjGewechselt(); }
#endif

    // ---------- Das erste Set ----------
    // Liegt da, wenn noch nichts gebaut ist: fünf Zeilen, die von leise nach laut gehen, und acht Sofort-Tasten
    void DjErstes() {
        var p = Pakete.FirstOrDefault(x => x.Name == "Glitzerpop"); if (p == null || p.Muster.Count < 20) { DjAusPaket(Pakete.First(x => x.Kurz == "alt-Pop")); return; } dj.Leere(); dj.Name = ""; dj.SetzeTempo(p.Bpm); dj.SetzeStimmung(p.Stimmung); Action<int, string[]> spur = (n, l) => { for (int r = 0; r < l.Length; r++) { var m = l[r] == null ? null : p.Muster.FirstOrDefault(x => x.Name == l[r]); if (m != null) pult.Lege(DjFrisch(m), n, r); } }; dj.Spuren.Clear(); foreach (var so in new[] { "beat", "perk", "bass", "akkorde", "melodie", "effekt" }) dj.Spuren.Add(StudioWuerfel.Spur(so));
        spur(0, new[] { "Konfetti leise", "Konfetti", "Konfetti voll", "Konfetti Refrain", "Turnschuh" }); spur(1, new[] { null, "Schellen im Ärmel", "Schnipsgruppe", "Doppelt klatscht mehr", null }); spur(2, new[] { null, "Geleebär", "Geleebär hüpft", "Geleebär Refrain", "Tiefe Schublade" }); spur(3, new[] { "Zuckerwatte Fläche", "Zuckerwatte", "Pumpende Wolke", "Zuckerwatte Refrain", "Hopsende Harfe" }); spur(4, new[] { "Wimpernschlag links", "Kaugummi Frage", "Kaugummi Antwort", "Kaugummi Refrain", null }); spur(5, new[] { null, null, "Zerhacktes Oh-ah", "Zerhackter Chor", "Zerhacktes Ju-hi" });
        var na = new[] { "Anfang", "Strophe", "Anlauf", "Refrain", "Atempause" }; var ta = new[] { 4, 8, 4, 8, 4 }; for (int i = 0; i < 5; i++) { pult.Szenen[i].Name = na[i]; pult.Szenen[i].Takte = ta[i]; } int t = 0; foreach (var n in new[] { "Turnhalle klatscht", "Wumms mit Watte", "Kleines Uuh", "Schulterpolster-Akkord", "Funkenflug", "Haarspray, zu viel", "Glitzer nimmt Anlauf", "Rolltreppe abwärts" }) { var m = p.Muster.FirstOrDefault(x => x.Name == n); if (m != null) pult.LegeTaste(DjFrisch(m), t); t++; }
        dj.Neu(); djUnberuehrt = dj.Text(); djDatei = null; }
    // Aus jedem Paket wird ein kleines Set: je Sorte eine Spur, und von oben nach unten kommt immer mehr dazu
    void DjAusPaket(Paket p) {
        dj.Leere(); dj.SetzeTempo(p.Bpm > 0 ? p.Bpm : 104); dj.SetzeStimmung(Math.Max(0, p.Stimmung)); dj.Spuren.Clear(); var ab = new Dictionary<string, int> { { "akkorde", 0 }, { "beat", 0 }, { "bass", 1 }, { "melodie", 1 }, { "perk", 2 }, { "effekt", 3 } }; foreach (var so in new[] { "beat", "perk", "bass", "akkorde", "melodie", "effekt" }) { int n = dj.Spuren.Count; dj.Spuren.Add(StudioWuerfel.Spur(so)); var l = p.Von(so).Where(m => !StudioPakete.Krumm(m) && m.Art != "klang").ToList(); for (int r = ab[so]; r < 5 && l.Count > 0; r++) pult.Lege(DjFrisch(l[(r - ab[so]) % l.Count]), n, r); }
        var na = new[] { "Anfang", "Strophe", "Anlauf", "Refrain", "Atempause" }; for (int i = 0; i < 5; i++) pult.Szenen[i].Name = na[i]; int t = 0; foreach (var m in p.Muster.Where(m => m.Art == "klang").Concat(Pakete.Where(x => x.Kurz == "alt-Extras").SelectMany(x => x.Muster)).Take(Studio.Pult.Tasten)) pult.LegeTaste(DjFrisch(m), t++); dj.Neu(); djUnberuehrt = dj.Text(); djDatei = null; }

    // ---------- Speichern und Öffnen ----------
    void DjSetMenue() { DjBlaseZu(); Kontext.Zeige(djName, new Point(0, 48), Eintrag.Neu("ph-floppy-disk-bold", "Speichern", DjSpeichern, "Strg+S"), Eintrag.Neu("ph-folder-open-bold", "Deine Sets", DjOeffnen), Eintrag.Strich, Eintrag.Neu("ph-plus-bold", "Leeres Brett", DjLeeren), Eintrag.Neu("ph-star-fill", "Das Set vom Anfang", () => { if (!DjTauschbar()) return; dj.Merke(); DjErstes(); DjGewechselt(); })); }
    static string DjFrei(string n, string eigene) { var f = Path.Combine(SetOrdner, n + ".set"); for (int i = 2; File.Exists(f) && f != eigene; i++) f = Path.Combine(SetOrdner, n + " " + i + ".set"); return f; }
    void DjSpeichern() {
        if (dj.Bausteine.Count == 0) { Hinweis("ph-floppy-disk-bold", "Leg erst etwas aufs Brett.", cGelb); return; } if (OhneSets) return; StudioFrage("Wie heißt dein Set?", "Speichern", dj.Name == "" ? Spr.T("Mein Set") : dj.Name, n => { try { Directory.CreateDirectory(SetOrdner); var f = DjFrei(n, djDatei); dj.Name = Path.GetFileNameWithoutExtension(f); Ablage.Schreib(f, dj.Text()); djDatei = f; dj.Geaendert = true; DjSichern(false); DjNeu(); Hinweis("ph-check-bold", Spr.F("Gespeichert als {0}.", dj.Name), cGruen); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Speichern ging nicht. {0}", e.Message), cRot); } }); }
    // Bevor ein anderes Set kommt: Was noch nicht gespeichert ist, landet unter „Deine Sets“
    internal bool DjTauschbar() {
        if (djBuehne) { DjFest(); return false; } if (djDarf != null && Enumerable.Range(0, dj.Spuren.Count).Any(i => !djDarf(i))) { DjNein(0); return false; } if (OhneSets || dj.Bausteine.Count == 0) return true;
        try { var t = dj.Text(); if (t == djUnberuehrt || djDatei != null && File.Exists(djDatei) && File.ReadAllText(djDatei, Encoding.UTF8) == t) return true; Directory.CreateDirectory(SetOrdner); Ablage.Schreib(DjFrei((dj.Name == "" ? Spr.T("Mein Set") : dj.Name) + ", " + Datumsname(DateTime.Now), null), t); return true; } catch (Exception) { Hinweis("ph-floppy-disk-bold", "Dein Set lässt sich gerade nicht sichern. Ist die Festplatte voll?", cRot); return false; } }
    internal void DjGewechselt() { if (pult.NimmtAuf) pult.NimmNicht(); if (brett != null) { brett.Mehr = 0; brett.AbX = brett.AbY = 0; } if (tab == "DJ-Set") DjKastenZeigen("pult"); DjNeu(); }
    void DjLeeren() { if (!DjTauschbar()) return; dj.Merke(); dj.Leere(); djDatei = null; djUnberuehrt = null; DjGewechselt(); Hinweis("ph-plus-bold", "Ein leeres Brett. Das alte Set ist noch da:", cGelb, "Zurückholen", () => DjZurueck(false)); }
    // Text von anderswo: fertiges Set, geöffnete Datei, Raum. name null: der aus dem Text. fertig: gilt als unberührt und wird beim Wechseln nicht aufgehoben
    internal bool DjNimmText(string t, string name, string datei, bool fertig) { try { if (!DjTauschbar()) return false; dj.Halt(); dj.Merke(); dj.Lies(t, true); if (name != null) dj.Name = name; djDatei = datei; djUnberuehrt = fertig ? dj.Text() : null; DjGewechselt(); return true; } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Das Set ließ sich nicht öffnen. {0}", e.Message), cRot); return false; } }
    void DjOeffnen() {
        string[] l; try { l = !OhneSets && Directory.Exists(SetOrdner) ? Directory.GetFiles(SetOrdner, "*.set").Where(x => Path.GetFileNameWithoutExtension(x) != "Zuletzt").OrderByDescending(File.GetLastWriteTime).ToArray() : new string[0]; } catch (IOException) { l = new string[0]; } var s = Ui.Spalte(Ui.Rand(Ui.Fett("Deine Sets", 26), 0, 0, 40, 14)); if (l.Length == 0) s.Children.Add(Ui.Rand(Ui.Text("Hier ist noch nichts. Speichere ein Set, dann findest du es hier wieder.", 16, F.Text2), 0, 0, 0, 12));
        foreach (var x in l) { var f = x; var b = Ui.Knopf("ph-squares-four-fill", Spr.Roh(Path.GetFileNameWithoutExtension(f)), () => { DeckeZu(); HinweisWeg(); try { DjNimmText(File.ReadAllText(f, Encoding.UTF8), Path.GetFileNameWithoutExtension(f), f, false); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Das Set ließ sich nicht öffnen. {0}", e.Message), cRot); } }); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.FontSize = 16; b.Margin = new Thickness(0, 0, 0, 8); b.Padding = new Thickness(16, 12, 16, 12); b.Width = 380; var z = Ui.Knopf("ph-trash-bold", null, (Action)(() => { })); z.Width = z.Height = 44; z.ToolTip = Tipp("In den Papierkorb"); z.Margin = new Thickness(8, 0, 0, 8); z.Background = Brushes.Transparent; var zeile = Ui.Reihe(b, z); z.Click += (o, e) => { try { Papierkorb.Weg(f); s.Children.Remove(zeile); if (f == djDatei) djDatei = null; } catch (Exception) { Hinweis("ph-x-bold", "Das Löschen ging nicht.", cRot); } }; s.Children.Add(zeile); } Decke(s, 520); }

    // ---------- Mitschneiden ----------
    string djMitSieht; void DjMitKnopf() {
        if (rechnet) { Hinweis("st-note-datei", Spr.F("Einen Moment noch, {0} % sind fertig.", exportProzent), cGelb, "Abbrechen", () => exportAb = true); return; } if (pult.Schneidet || pult.SchnittWartet) { DjSchnittEnde(); DjSchnittZeigen(); return; } pult.SchneideMit(); if (!dj.Spielt) Hinweis("ph-record-fill", "Läuft mit. Tipp jetzt eine Kachel an.", cRot); }
    void DjSchnittEnde() { djSchnitt = pult.SchnittFertig(); }
    void DjMitTakt() { string t; if (rechnet) t = "r" + exportProzent; else if (pult.Schneidet) { double sek = pult.MitschnittLang * 60 / dj.Bpm; t = "m" + (int)sek; } else t = pult.SchnittWartet ? "w" : ""; if (t == djMitSieht) return; if (t == "w") { djMitSieht = t; DjSchnittEnde(); DjSchnittZeigen(); return; } djMitSieht = t; bool an = t.StartsWith("m"); djMitText.Text = t == "" ? Spr.T(ActualWidth < 960 ? "Mitschnitt" : "Mitschneiden") : t[0] == 'r' ? Spr.F("Rechnet, {0} %", exportProzent) : Spielzeitname(int.Parse(t.Substring(1))); djMit.Background = an ? F.Pinsel(cRot) : F.Hoch; djMitText.Foreground = an ? F.Dunkel : F.Text; ((System.Windows.Shapes.Path)((StackPanel)djMit.Content).Children[0]).Fill = an ? F.Dunkel : F.Pinsel(cRot); }
    static string Spielzeitname(int s) { return s / 60 + ":" + (s % 60).ToString("00"); }
    void DjSchnittZeigen() {
        if (djSchnitt == null) { Hinweis("ph-record-fill", "Da war noch nichts zu hören. Tipp eine Kachel an und schneid noch mal mit.", cGelb); return; } var text = djSchnitt; var g = Ui.Reihe(); Action<string, string, string, Color, Action> k = (z, t, u, c, a) => { var x = Ui.Spalte(Ui.Zeichen(z, 40, F.Dunkel), Ui.Rand(Ui.Fett(t, 17, F.Dunkel), 0, 10, 0, 2), Ui.Text(u, 13, F.Dunkel)); foreach (var y in x.Children.OfType<TextBlock>()) y.TextAlignment = TextAlignment.Center; var b = Ui.Knopf(x, a); b.Width = 214; b.Height = 148; b.Padding = new Thickness(10); b.Tag = new CornerRadius(20); b.Margin = new Thickness(g.Children.Count == 0 ? 0 : 12, 0, 0, 0); b.Background = F.Verlauf(F.Misch(c, Colors.White, .2), c, 75); g.Children.Add(b); };
        if (pult.HatAuftritt) k("st-note-datei", "Als Musikdatei", "Zum Anhören und Verschicken", F.C("#FFC857"), () => { DeckeZu(); DjExport(); }); k("ph-equalizer-fill", "Im Studio weiterbauen", "Als Song mit allen Spuren", F.C("#8FDCA6"), () => { DeckeZu(); DjInsStudio(text); }); Decke(Ui.Spalte(Ui.Rand(Ui.Fett("Im Kasten!", 28), 0, 0, 44, 2), Ui.Rand(Ui.Text("Was soll daraus werden?", 16, F.Text2), 0, 0, 0, 18), g), 540); }
    void DjInsStudio(string text) {
        Wechsle("Studio"); studio.Halt(); if (!SongSicher()) return; try { studio.Merke(); studio.Lies(text); studioDatei = null; unberuehrt = null; if (kasten == "spur") kasten = "fertig"; strahl.SpurWahl = -1; strahl.Gewaehlt = null; BlockZeigen(null); StudioLinksZeigen(); StudioNeu(); strahl.Passe(); Hinweis("ph-check-bold", "Hier ist dein Auftritt als Song.", cGruen); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Der Song ließ sich nicht öffnen. {0}", e.Message), cRot); } }
    bool djSchliesst; void DjExport() {
        if (rechnet || OhneSets && !sichernProbe) return; if (!djSchliesst) { djSchliesst = true; Closing += (s, e) => { if (studio == null) StudioSchliesst(s, e); }; }
        StudioFrage("Wie soll die Musikdatei heißen?", "Musikdatei machen", dj.Name == "" ? Spr.T("Mein Auftritt") : dj.Name, n => {
            rechnet = true; exportAb = false; exportProzent = 0; Hinweis("st-note-datei", "Einen Moment, dein Auftritt wird gerechnet. Du kannst so lange weiterspielen.", cGelb);
#if NETZ
            pult.AuftrittDatei(x => exportProzent = Math.Max(exportProzent, (int)(x * 99)), () => exportAb, (y, fehler) => { rechnet = false; if (exportAb) { Hinweis("st-note-datei", "Abgebrochen.", cGelb); return; } if (fehler != null) { Hinweis("ph-x-bold", Spr.F("Die Musikdatei ging nicht. {0}", fehler), cRot); return; } Action laden = () => System.Windows.Media.Leinwand.B.Sag("musikdatei", y + "\u0001" + n + ".wav"); djExportiert = n + ".wav"; if (!Program.Test) laden(); Hinweis("ph-check-bold", Spr.F("{0} ist fertig.", n + ".wav"), cGruen, "Noch einmal laden", laden); }); });
#else
            bool mp3 = exportArt == "mp3", ohne = false; string f = null; Action<double> stand = x => { if (exportAb) throw new OperationCanceledException(); exportProzent = Math.Max(exportProzent, (int)(x * 99)); };
            Task.Factory.StartNew(() => { var b = pult.AuftrittWav(x => stand(mp3 ? x * .93 : x)); if (mp3) { byte[] m = null; try { m = Klangdatei.AlsMp3(b, n, x => stand(.93 + .07 * x)); } catch (OperationCanceledException) { throw; } catch (Exception) { } ohne = m == null; b = m ?? b; } f = Musikdatei.Ablegen(SetOrdner, n, mp3 && !ohne ? ".mp3" : ".wav", b); }).ContinueWith(t => { rechnet = false; if (t.IsFaulted && t.Exception.InnerException is OperationCanceledException) Hinweis("st-note-datei", "Abgebrochen.", cGelb); else if (t.IsFaulted) Hinweis("ph-x-bold", Spr.F("Die Musikdatei ging nicht. {0}", t.Exception.InnerException.Message), cRot); else { djExportiert = f; Hinweis("ph-check-bold", Spr.F(ohne ? "{0} ist fertig, als WAV. MP3 kann dieses Windows nicht." : "{0} ist fertig.", Path.GetFileName(f)), cGruen, "Zeigen", () => { try { Zeiger.Start("explorer.exe", "/select,\"" + f + "\""); } catch (Exception) { } }); } }, TaskScheduler.FromCurrentSynchronizationContext()); }, ExportWahl());
#endif
    }
    string djExportiert;
}
}
