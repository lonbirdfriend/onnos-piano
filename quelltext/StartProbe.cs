// Selbsttest, Gruppe „start“: Spielstand, Einstellungen, Ton, Update
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void ProbeStart(Action<string, bool> ok, Action<string> foto) {
        var ordner = Path.Combine(Path.GetTempPath(), "klavier-start-" + Process.GetCurrentProcess().Id);
        try { ProbeStand(ok, ordner); ProbeEinstellungen(ok); ProbeDoppelstart(ok, foto); ProbeAusgang(ok, foto); ProbeTonfaden(ok); ProbeZuTief(ok, ordner); ProbeWorte(ok); }
        finally { try { Directory.Delete(ordner, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    // Der erste Start wird von einem Faden gespielt, mit eigenen Namen: mal schließt er nur, mal spielt er etwas ein, mal bleibt er offen
#if NETZ // im Browser sorgt die Seite dafür, dass nur ein Reiter spielt
    void ProbeDoppelstart(Action<string, bool> ok, Action<string> foto) { }
#else
    void ProbeDoppelstart(Action<string, bool> ok, Action<string> foto) {
        int nr = 0; Action<string, double, bool, bool, bool, bool, bool, double, bool> fall = (was, haelt, spieltEin, stirbt, frei, zeigt, nochmalSoll, sichtbar, leiseSoll) => { // sichtbar: Sekunden, bis vom ersten etwas zu sehen ist
            string name = "klavier-probe-" + Process.GetCurrentProcess().Id + "-" + ++nr; var steht = new ManualResetEvent(false); var ende = new ManualResetEvent(false);
            var erster = new Thread(() => { bool neu; var m = new Mutex(true, name, out neu); var z = spieltEin ? Doppelstart.Zeichen(name + "-neu") : null; IDisposable da = null; if (sichtbar == 0) da = Doppelstart.Zeichen(name + "-da"); steht.Set(); if (sichtbar > 0 && sichtbar < haelt) { ende.WaitOne((int)(sichtbar * 1000)); da = Doppelstart.Zeichen(name + "-da"); } ende.WaitOne((int)((sichtbar < haelt ? haelt - sichtbar : haelt) * 1000)); if (z != null) z.Dispose(); if (da != null) da.Dispose(); if (!stirbt) { m.ReleaseMutex(); m.Dispose(); } }) { IsBackground = true }; erster.Start(); steht.WaitOne();
            bool meins, nochmal, leise; int auf = 0, zu = 0; var u = Stopwatch.StartNew(); using (var m = new Mutex(true, name, out meins)) { bool da = Doppelstart.Warte(m, name + "-neu", name + "-da", .6, 2.2, 4, x => { if (x) auf++; else zu++; }, out nochmal, out leise); double s = u.Elapsed.TotalSeconds; if (da) m.ReleaseMutex(); ende.Set(); erster.Join();
                ok("Zweiter Start, " + was + ", nach " + s.ToString("0.0") + " s", !meins && da == frei && nochmal == nochmalSoll && leise == leiseSoll && auf == (zeigt ? 1 : 0) && zu == auf && s < (zeigt ? 4.5 : sichtbar > 0 ? 2.7 : 1.2) && (sichtbar < 9 || s > 2)); } };
        fall("der erste schließt gerade: Er bekommt den Platz ohne ein Wort", .25, false, false, true, false, false, 0, false); fall("der erste ist abgestürzt: Er bekommt den Platz", .25, false, true, true, false, false, 0, false); fall("der erste ist wirklich offen: kurz gewartet, dann die Meldung", 9, false, false, false, false, false, 0, false);
        fall("der erste baut sich noch auf: gewartet, bis er zu sehen ist, dann ohne ein Wort zu Ende", 9, false, false, false, false, false, 1.3, true); fall("der erste hängt und zeigt nie etwas: irgendwann doch die Meldung", 9, false, false, false, false, false, 9, false);
        fall("eine neue Fassung wird eingespielt: Hinweis, und danach mit der neuen Programmdatei von vorn", 1.6, true, false, true, true, true, 0, false); fall("das Einspielen hängt: irgendwann ist Schluss mit Warten", 9, true, false, false, true, true, 0, false);
        var alt = decke.Visibility; decke.Children.Clear(); decke.Children.Add(new Viewbox { StretchDirection = StretchDirection.DownOnly, Child = Doppelstart.Bild() }); decke.BeginAnimation(OpacityProperty, null); decke.Opacity = 1; decke.Visibility = Visibility.Visible; Warte(200); foto("neue-fassung"); var hinweis = Alle<TextBlock>(decke).Select(x => x.Text).ToList(); ok("Der Hinweis beim Einspielen steht in der gewählten Sprache da", hinweis.Count == 2 && Spr.Ist(hinweis[0], "Eine neue Fassung wird eingespielt") && Spr.Ist(hinweis[1], "Das dauert einen Moment, dann geht es von selbst los.")); decke.Children.Clear(); decke.Visibility = alt;
    }
#endif
    void ProbeEinstellungen(Action<string, bool> ok) {
        Func<Instrument, int> k = i => (int)(Laden.Streu(i.Name) & 0x7fffffff); ok("Jedes Instrument hat seine eigene Merknummer", instrumente.Select(k).Distinct().Count() == instrumente.Count && instrumente.All(i => k(i) > 0)); var orgel = instrumente.First(i => i.Gruppe.StartsWith("Orgeln")); var pusten = instrumente.First(i => i.Gruppe == "Zum Pusten");
        Func<double, string> nach = l => { laut.Value = l; EinstellungenMerken(); laut.Value = 1.1; EinstellungenLaden(); return laut.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); };
        Wechsle("Looper"); UpdateLayout(); Alle<Slider>(inhalt).First(s => s.Maximum == 1.2).Value = .6; var hilfe = Alle<CheckBox>(inhalt).First(c => Spr.Ist(c.Content as string, "Takt-Hilfe")); hilfe.IsChecked = false; hilfe.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Waehle(orgel, false); namenBox.IsChecked = false; namenBox.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); laut.Value = .5; EinstellungenMerken();
        beatLaut = 1; loop.TaktHilfe = true; aktuell = instrumente[0]; tasten.Namen = true; laut.Value = .85; EinstellungenLaden(); ok("Lautstärke, Notennamen, Instrument, Beat-Lautstärke und Takt-Hilfe sind beim nächsten Start wie verlassen", Math.Abs(laut.Value - .5) < .001 && !tasten.Namen && aktuell == orgel && Math.Abs(beatLaut - .6) < .001 && !loop.TaktHilfe);
        ok("Start: nie lauter als vorgesehen, " + nach(1.8), laut.Value == .85); ok("Start: gemerkte Null startet leise, aber hörbar, " + nach(0), laut.Value == .2); ok("Start: dazwischen genau wie verlassen, " + nach(.37), Math.Abs(laut.Value - .37) < .001); beatLaut = 0; EinstellungenMerken(); EinstellungenLaden(); ok("Start: auch der Beat ist nie stumm", beatLaut == .2);
        Waehle(pusten, false); vorLied = null; Wechsle("Songs"); Oeffne(Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories).First(f => TypischFuer(f) != null && instrumente.Any(i => i.Name == TypischFuer(f) && i.Gruppe != pusten.Gruppe))); bool anders = aktuell != pusten; EinstellungenMerken(); aktuell = instrumente[0]; EinstellungenLaden(); ok("Gemerkt wird, was sie gewählt hat, nicht das Instrument zum Lied", anders && aktuell == pusten);
        Stand.Setze("einst:instrument", 4711); aktuell = instrumente[0]; EinstellungenLaden(); ok("Gibt es das Instrument nicht mehr, bleibt es beim Flügel", aktuell == instrumente[0]);
        foreach (var x in Stand.Alle("einst:").Select(x => x.Key).ToArray()) Stand.Setze(x, 0); vorLied = fuerLied = null; beatLaut = 1; loop.BeatLaut(1); loop.TaktHilfe = true; SetzeNamen(true); laut.Value = .85; Stopp(); Wechsle("Instrumente"); Waehle(instrumente[0], false); klang.Laut(0); }
    // ---------- Kein Lautsprecher da: erzwungen, an den Windows-Einstellungen ändert sich nichts ----------
    // Ohne Tonausgang, so wie auf GitHub, hat manches nichts zu prüfen. Im Ergebnis soll das zu sehen sein
    bool MitTon(Action<string, bool> ok, string was) { if (klang.HatAusgang) return true; ok("übersprungen, kein Tonausgang: " + was, true); return false; }
    void ProbeAusgang(Action<string, bool> ok, Action<string> foto) {
#if NETZ
        ok("übersprungen, der Browser verwaltet den Tonausgang selbst", true);
#else
        bool stumm = Klang.KeinAusgang, gabEs = klang.HatAusgang; Klang.KeinAusgang = true; try {
            Klang k = null; string fehler = ""; try { k = new Klang(true); } catch (Exception e) { fehler = e.Message; } ok("Ohne Lautsprecher startet der Klang trotzdem" + (fehler == "" ? "" : ": " + fehler), k != null && !k.HatAusgang);
            if (k != null) using (k) { k.Laut(.85); k.Waehle(instrumente[0]); for (int i = 0; i < 300; i++) k.TasteAus(40 + i % 40, k.TasteAn(40 + i % 40, 90)); k.PruefeAusgang(); ok("Ohne Lautsprecher bleibt es dabei, solange keiner kommt", !k.HatAusgang); var l = new float[9600]; Fs.fluid_synth_write_float(k.Synth, 9600, l, 0, 1, new float[9600], 0, 1); double knall = l.Max(x => Math.Abs(x)); ok("300 stumm gespielte Töne knallen nicht los, wenn der Lautsprecher kommt: Spitze " + knall.ToString("0.00"), knall < .3); }
            HinweisWeg(); hinweis.Child = null; tonGesagt = Jetzt - 40; wachZeit = Jetzt; klang.PruefeAusgang(); TonPruefen(); ok("Lautsprecher weg: Das Programm merkt es und sagt es", !klang.HatAusgang && hinweis.Child != null && Alle<TextBlock>(hinweis).Any(x => Spr.De(x.Text).StartsWith("Kein Lautsprecher"))); Warte(250); foto("ohne-ton");
            hinweis.Child = null; TonPruefen(); ok("Es sagt es nicht dauernd", hinweis.Child == null); tonGesagt = Jetzt - 40; wachZeit = Jetzt - 50; TonPruefen(); ok("Es sagt es nicht noch einmal, wenn niemand da ist", hinweis.Child == null); wachZeit = Jetzt; TonPruefen(); ok("Spielt sie weiter, erinnert es nach einer Weile", hinweis.Child != null); HinweisWeg();
        } finally { Klang.KeinAusgang = stumm; }
        klang.PruefeAusgang(); if (gabEs) ok("Lautsprecher wieder da, derselbe wie vorher: Er wird neu geöffnet", klang.HatAusgang); else ok("übersprungen, kein Tonausgang: Lautsprecher wieder da", true); hinweis.Child = null; TonPruefen(); if (gabEs) ok("Mit Lautsprecher kein Hinweis", hinweis.Child == null);
#endif
    }

    // Meldet Windows den Tonstrom als ungültig, endet nur der Tonfaden, der Ausgang bleibt derselbe. Das wird hier nur diesem Prozess vorgemacht, und alles bleibt stumm
#if NETZ // geprüft wird hier die Tonausgabe von Windows, im Browser macht sie die Seite
    void ProbeTonfaden(Action<string, bool> ok) { }
#else
    void ProbeTonfaden(Action<string, bool> ok) {
        if (!MitTon(ok, "Tonstrom ungültig, Studio ohne Lautsprecher")) return; var k = new Klang(true); try {
            k.Laut(0); for (int i = 0; i < 4; i++) k.WaehleAuf(i, instrumente[i * 5], .3 + i * .1); k.Regler(2, 64, 127); Thread.Sleep(300); Func<string> stand = () => string.Join(" ", Enumerable.Range(0, 16).Select(c => { int sf, b, p, v, ped; TonProbe.fluid_synth_get_program(k.Synth, c, out sf, out b, out p); TonProbe.fluid_synth_get_cc(k.Synth, c, 7, out v); TonProbe.fluid_synth_get_cc(k.Synth, c, 64, out ped); return sf + "/" + b + "/" + p + "/" + v + "/" + ped; }).ToArray()); string vorher = stand(); int lebt = TonProbe.Faeden();
            TonProbe.Ungueltig(() => Thread.Sleep(300)); int tot = TonProbe.Faeden(); for (int i = 0; i < 60; i++) k.An(i % 4, 40 + i % 40, 90); int stau = TonProbe.fluid_synth_get_active_voice_count(k.Synth); k.PruefeAusgang(); int rest = TonProbe.fluid_synth_get_active_voice_count(k.Synth);
            ok("Tonstrom ungültig, derselbe Ausgang: Beim nächsten Nachsehen kommt der Ton zurück (" + lebt + ", " + tot + ", danach " + TonProbe.Faeden() + ")", lebt > 0 && tot == 0 && TonProbe.Faeden() > 0 && k.HatAusgang); ok("Was sich dabei gestaut hat, knallt nicht los: " + stau + " Stimmen, danach " + rest, stau >= 60 && rest == 0); ok("Instrumente, Lautstärken und Pedal bleiben dabei, wie sie waren", stand() == vorher);
            int auf = 0; k.PruefeAusgang(true); TonProbe.Ungueltig(() => { Thread.Sleep(300); int r = TonProbe.Rufe; for (int i = 0; i < 25; i++) { k.PruefeAusgang(); Thread.Sleep(100); } auf = TonProbe.Rufe - r; }); ok("Stirbt der Ton jedes Mal gleich wieder, wird nicht dauernd neu geöffnet (" + auf + "-mal) und der Hinweis kommt", auf > 0 && auf < 4 && !k.HatAusgang); k.PruefeAusgang(true); ok("Danach ist der Ton wieder da", k.HatAusgang && TonProbe.Faeden() > 0);
            int g0 = TonProbe.Griffe; for (int i = 0; i < 25; i++) k.PruefeAusgang(true); int g1 = TonProbe.Griffe; ok("25-mal neu geöffnet, kein Griff bleibt liegen: " + g0 + ", " + g1, g1 - g0 < 15);
            string fehler = ""; TonProbe.OhneGeraet(() => { typeof(Pegelmesser).GetField("seit", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, Environment.TickCount - 6000); float l, r; Pegelmesser.Lies(out l, out r); try { k.PruefeAusgang(); } catch (Exception e) { fehler = e.GetType().Name; } }); ok("Studio misst, und kein Lautsprecher ist da: Hinweis statt Fehlermeldung " + fehler, fehler == "" && !k.HatAusgang);
            try { k.PruefeAusgang(); } catch (Exception e) { fehler = e.GetType().Name; } ok("Studio misst, und der Lautsprecher kommt wieder: Der Ton ist da " + fehler, fehler == "" && k.HatAusgang);
        } finally { k.Dispose(); GC.Collect(); GC.WaitForPendingFinalizers(); klang.PruefeAusgang(true); } }
#endif
    void ProbeZuTief(Action<string, bool> ok, string wurzel) {
        Directory.CreateDirectory(wurzel); Func<int, int, bool> tief = (ordnerLang, name) => { var o = wurzel + "\\"; while (o.Length < ordnerLang) o += new string('t', ordnerLang - o.Length > 41 ? 30 : ordnerLang - o.Length - 1) + "\\"; Directory.CreateDirectory(o); var f = "\\\\?\\" + o + new string('n', name); CloseHandle(CreateFile(f, 0x40000000, 0, IntPtr.Zero, 1, 0, IntPtr.Zero)); bool t = Program.ZuTief(o); return DeleteFile(f) && t; };
        ok("Ordner nicht zu tief: 165 Zeichen und ein Name mit 86", !tief(165, 86)); ok("Ordner zu tief: 178 Zeichen und ein Name mit 86, das wird beim Start gesagt", tief(178, 86)); ok("Genau die Grenze: 259 Zeichen gehen noch", !tief(174, 85)); }

    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr CreateFile(string n, int recht, int teilen, IntPtr s, int art, int merkmale, IntPtr v); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool DeleteFile(string n); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);

    // ---------- Spielstand: jeder Schaden einmal, immer an echten Dateien in einem eigenen Ordner ----------
    void ProbeStand(Action<string, bool> ok, string wurzel) {
        int nr = 0; string f = null; Action neu = () => { f = Path.Combine(wurzel, "stand" + ++nr, "stand.txt"); Directory.CreateDirectory(Path.GetDirectoryName(f)); };
        Func<Dictionary<string, int>, string> text = w => string.Join("\r\n", w.Select(x => x.Key + "=" + x.Value).ToArray()) + "\r\n"; Func<string, string> ist = e => { for (int n = 0; File.Exists(f + e); n++) try { return File.ReadAllText(f + e); } catch (IOException) { if (n > 50) throw; Thread.Sleep(20); } return null; };
        Func<int, Dictionary<string, int>> stand = geld => { var w = new Dictionary<string, int> { { "willkommen", 1 }, { "muenzen", geld } }; for (int i = 0; i < 60; i++) w["song:Lied " + i + " mit = im Namen.mid"] = i % 4; w["hab:hut:ü 3"] = geld + 1; return w; };
        Func<Dictionary<string, int>, Dictionary<string, int>, bool> gleich = (a, b) => a.Count == b.Count && a.All(x => { int v; return b.TryGetValue(x.Key, out v) && v == x.Value; });
        Action<Standdatei, string, int> setze = (d, k, v) => { d.W[k] = v; d.Offen = true; }; Func<Standdatei, Func<bool>, bool> bald = (d, b) => { for (int i = 0; i < 40 && !b(); i++) { Thread.Sleep(100); d.SichernNebenbei(); } return b(); }; // wie im Betrieb: Was nicht ging, versucht der nächste Takt noch einmal
        Action<string, string> lege = (e, t) => File.WriteAllText(f + e, t, new UTF8Encoding(false)); Action<string> altern = e => File.SetLastWriteTime(f + e, DateTime.Now.AddDays(-2));

        neu(); Directory.Delete(Path.GetDirectoryName(f)); var s = new Standdatei(f, false); bool leer = s.W.Count == 0 && !s.Gesperrt && !Directory.Exists(Path.GetDirectoryName(f)); s.Sichern(); s.SichernNebenbei(); Thread.Sleep(80); ok("Spielstand frisch: startet leer und legt nichts an, solange nichts passiert ist", leer && !Directory.Exists(Path.GetDirectoryName(f)));
        foreach (var x in stand(100)) setze(s, x.Key, x.Value); s.Sichern(); ok("Spielstand frisch: das erste Sichern legt Ordner und Datei an", ist("") == text(stand(100)) && ist(".neu") == null && ist(".bak") == null);
        s = new Standdatei(f, false); ok("Spielstand normal: alles wieder da, auch = und Umlaute im Namen", gleich(s.W, stand(100)) && !s.Gesperrt); ok("Spielstand normal: der erste Start am Tag legt eine Tagessicherung an", ist(".tag") == text(stand(100)));
        setze(s, "muenzen", 150); s.Sichern(); ok("Spielstand sichern: das Neue steht in der Datei, das Vorige in der Sicherung", ist("").Contains("muenzen=150\r\n") && ist(".bak") == text(stand(100)) && ist(".neu") == null);
        setze(s, "muenzen", 160); s.SichernNebenbei(); bool vor1 = !s.Offen; ok("Spielstand sichern im Betrieb: der Nebenfaden schreibt und behält das Vorige", vor1 && bald(s, () => (ist("") ?? "").Contains("muenzen=160\r\n") && (ist(".bak") ?? "").Contains("muenzen=150\r\n")));
        for (int i = 0; i < 40; i++) { setze(s, "muenzen", 200 + i); s.SichernNebenbei(); } setze(s, "muenzen", 999); s.Sichern(); Thread.Sleep(300); ok("Spielstand sichern: der neueste gewinnt, auch wenn noch ältere unterwegs sind", ist("").Contains("muenzen=999\r\n"));
        s = new Standdatei(f, false); ok("Spielstand: die Tagessicherung bleibt den Tag über, wie sie war", ist(".tag") == text(stand(100))); altern(".tag"); s = new Standdatei(f, false); ok("Spielstand: am nächsten Tag kommt eine neue", ist(".tag").Contains("muenzen=999\r\n"));

        neu(); lege("", ""); lege(".bak", text(stand(80))); s = new Standdatei(f, false); ok("Hauptdatei leer: die Sicherung springt ein", gleich(s.W, stand(80)) && !s.Gesperrt); setze(s, "muenzen", 81); s.Sichern(); ok("Hauptdatei leer: danach wird normal weitergesichert", ist("").Contains("muenzen=81\r\n") && ist(".defekt") == "");
        neu(); lege("", new string('\0', 900)); lege(".bak", text(stand(80))); s = new Standdatei(f, false); ok("Hauptdatei voller Nullen, wie nach einem Stromausfall: die Sicherung springt ein", gleich(s.W, stand(80)) && ist(".defekt").Length == 900);
        foreach (var teil in new[] { .5, .93 }) { neu(); var ganz = text(stand(80)); var kurz1 = ganz.Substring(0, ganz.IndexOf('\n', (int)(ganz.Length * teil)) - 4); lege("", kurz1); lege(".bak", text(stand(79))); s = new Standdatei(f, false); bool gut = gleich(s.W, stand(79)); setze(s, "muenzen", 82); s.Sichern(); ok("Hauptdatei nach " + teil * 100 + " % abgeschnitten: der ganze Stand kommt aus der Sicherung", gut && ist("").Contains("hab:hut:ü 3=80") && ist(".defekt") == kurz1); }
        neu(); lege("", text(stand(80)).TrimEnd()); lege(".bak", "willkommen=1\r\nmuenzen=3\r\n"); lege(".tag", "willkommen=1\r\n"); s = new Standdatei(f, false); ok("Hauptdatei ohne letztes Zeilenende, Sicherungen wissen weniger: Die Hauptdatei gilt", gleich(s.W, stand(80)) && ist("") != null);
        neu(); lege("", text(stand(80)).Substring(0, 400)); s = new Standdatei(f, false); ok("Hauptdatei abgeschnitten und keine Sicherung da: gerettet wird, was noch lesbar ist", s.W.Count > 8 && s.W["muenzen"] == 80 && !s.Gesperrt);
        neu(); lege(".bak", text(stand(70))); s = new Standdatei(f, false); ok("Nur die Sicherung da: Sie wird gelesen", gleich(s.W, stand(70)));
        neu(); lege(".tag", text(stand(60))); altern(".tag"); s = new Standdatei(f, false); ok("Nur die Tagessicherung da: Sie wird gelesen", gleich(s.W, stand(60)) && !s.Gesperrt); setze(s, "muenzen", 61); s.Sichern(); ok("Nur die Tagessicherung da: danach gibt es wieder eine Hauptdatei", ist("").Contains("muenzen=61\r\n"));
        neu(); lege("", "Quatsch"); lege(".bak", ""); lege(".tag", text(stand(60))); s = new Standdatei(f, false); ok("Hauptdatei und Sicherung unbrauchbar: die Tagessicherung rettet", gleich(s.W, stand(60)));

        neu(); lege("", text(stand(90))); lege(".bak", text(stand(89))); using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) { s = new Standdatei(f, false); ok("Hauptdatei gesperrt: gelesen wird die Sicherung", gleich(s.W, stand(89)) && !s.Gesperrt); setze(s, "muenzen", 95); s.Sichern(); ok("Hauptdatei gesperrt: Sichern scheitert leise und bleibt vorgemerkt", s.Offen); s.SichernNebenbei(); Thread.Sleep(200); ok("Hauptdatei gesperrt: im Betrieb ebenso", s.Offen); } ok("Hauptdatei gesperrt: sie ist danach unversehrt", ist("") == text(stand(90))); s.SichernNebenbei(); ok("Sperre weg: Der nächste Versuch holt es nach", bald(s, () => (ist("") ?? "").Contains("muenzen=95\r\n")));
        neu(); lege("", text(stand(90))); using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) s = new Standdatei(f, false); setze(s, "muenzen", 1); s.Sichern(); s.SichernNebenbei(); Thread.Sleep(150); ok("Alles gesperrt: lieber gar nicht speichern, als den Fortschritt zu überschreiben", s.Gesperrt && s.W.Count == 1 && ist("") == text(stand(90)));
        neu(); lege("", text(stand(90))); s = new Standdatei(f, true); setze(s, "muenzen", 1); s.Sichern(); s.SichernNebenbei(); Thread.Sleep(150); ok("Bildschirmschoner: liest den Stand und schreibt nie", s.W.Count == stand(90).Count && ist("") == text(stand(90)) && ist(".tag") == null && ist(".neu") == null);
        neu(); lege("", text(stand(90))); s = new Standdatei(f, false); setze(s, "muenzen", 91); lege(".neu", "halb fert"); s.Sichern(); ok("Rest eines abgebrochenen Sicherns stört nicht", ist("").Contains("muenzen=91\r\n") && ist(".neu") == null);
    }
}
// Macht nur diesem Prozess vor, der Tonstrom sei ungültig oder es gebe keinen Lautsprecher. An Windows ändert sich nichts
static class TonProbe {
#if NETZ // im Browser gibt es weder Griffe noch Fäden
    public static int fluid_synth_get_active_voice_count(IntPtr y) { return Fs.fluid_synth_get_active_voice_count(y); } public static int fluid_synth_get_program(IntPtr y, int ch, out int sf, out int bank, out int prog) { return Fs.fluid_synth_get_program(y, ch, out sf, out bank, out prog); } public static int fluid_synth_get_cc(IntPtr y, int ch, int c, out int v) { v = Fs.Regler(y, ch, c); return 0; }
    public static int Griffe { get { return 0; } } public static int Faeden() { return 1; }
#else
    [DllImport("kernel32")] static extern IntPtr OpenThread(int r, bool e, int id); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h); [DllImport("ntdll")] static extern int NtQueryInformationThread(IntPtr f, int was, out IntPtr start, int gr, IntPtr z); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n); [DllImport("kernel32")] static extern bool GetModuleHandleEx(int art, IntPtr a, out IntPtr m); [DllImport("kernel32")] static extern bool VirtualProtect(IntPtr a, IntPtr n, int neu, out int alt); [DllImport("ole32")] static extern int CoCreateInstance(ref Guid c, IntPtr a, int b, ref Guid i, out IntPtr o);
    const string D = "libfluidsynth-3.dll"; const CallingConvention C = CallingConvention.Cdecl; [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_get_active_voice_count(IntPtr y); [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_get_program(IntPtr y, int ch, out int sf, out int bank, out int prog); [DllImport(D, CallingConvention = C)] public static extern int fluid_synth_get_cc(IntPtr y, int ch, int c, out int v);
    public static int Griffe { get { GC.Collect(); GC.WaitForPendingFinalizers(); using (var p = Process.GetCurrentProcess()) return p.HandleCount; } }
    // Wie viele Tonfäden gerade leben
    public static int Faeden() { int z = 0; var motor = GetModuleHandle(D); using (var p = Process.GetCurrentProcess()) foreach (ProcessThread t in p.Threads) { var f = OpenThread(0x40, false, t.Id); if (f == IntPtr.Zero) continue; IntPtr s, m; if (NtQueryInformationThread(f, 9, out s, IntPtr.Size, IntPtr.Zero) == 0 && GetModuleHandleEx(6, s, out m) && m == motor) z++; CloseHandle(f); } return z; }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Fuellstand(IntPtr ich, out int n); public static int Rufe; static int Weg(IntPtr i, out int n) { n = 0; Interlocked.Increment(ref Rufe); return unchecked((int)0x88890004); }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Geraet(IntPtr ich, int r, int o, out IntPtr g); static int Keins(IntPtr i, int r, int o, out IntPtr g) { g = IntPtr.Zero; return unchecked((int)0x80070490); }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Oeffnen(IntPtr ich, ref Guid was, int art, IntPtr mit, out IntPtr o);
    static IntPtr Stelle(IntPtr o, int nr) { return IntPtr.Add(Marshal.ReadIntPtr(o), nr * IntPtr.Size); } static T Ruf<T>(IntPtr o, int nr) where T : class { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Stelle(o, nr)), typeof(T)); }
    static IntPtr Liste() { var c = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"); var i = new Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"); IntPtr o; Marshal.ThrowExceptionForHR(CoCreateInstance(ref c, IntPtr.Zero, 23, ref i, out o)); return o; }
    static void Umbiegen(IntPtr platz, Delegate p, Action waehrend) { int alt; var echt = Marshal.ReadIntPtr(platz); VirtualProtect(platz, (IntPtr)8, 4, out alt); Marshal.WriteIntPtr(platz, Marshal.GetFunctionPointerForDelegate(p)); try { waehrend(); } finally { Marshal.WriteIntPtr(platz, echt); VirtualProtect(platz, (IntPtr)8, alt, out alt); GC.KeepAlive(p); } }
    public static void OhneGeraet(Action waehrend) { var o = Liste(); try { Umbiegen(Stelle(o, 4), (Geraet)Keins, waehrend); } finally { Marshal.Release(o); } }
    public static void Ungueltig(Action waehrend) { IntPtr o = Liste(), g, c; var id = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"); try { Marshal.ThrowExceptionForHR(Ruf<Geraet>(o, 4)(o, 0, 0, out g)); Marshal.ThrowExceptionForHR(Ruf<Oeffnen>(g, 3)(g, ref id, 23, IntPtr.Zero, out c)); Marshal.Release(g); } finally { Marshal.Release(o); } try { Umbiegen(Stelle(c, 6), (Fuellstand)Weg, waehrend); } finally { Marshal.Release(c); } }
#endif
}
}
