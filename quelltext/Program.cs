using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
#if PROBE // die Angaben der Auslieferung schreibt werkzeug/bauen.ps1
[assembly: AssemblyTitle("Klavier")]
[assembly: AssemblyProduct("Klavier")]
[assembly: AssemblyVersion("1.0.0.0")]
#endif

namespace Klavier {
static class Program {
    public static bool Test, Abmeldung; // Abmeldung: Windows fährt herunter, dann wird nichts mehr gefragt
    // Mit einem Schalter ist es ein Werkzeug: Dann geht nie ein Fenster auf, Fehler stehen nur in der Ausgabe
    [STAThread] static int Main(string[] a) { if (a.Length == 0) return Start(a); try { return Start(a); } catch (Exception e) { Console.Error.WriteLine(e.Message); return 2; } }
    // „Klavier.exe Lied.song“ öffnet den Song gleich im Studio, so geht auch Ziehen auf das Programm
    public static string Song;
    static int Start(string[] a) {
        if (a.Length == 1 && a[0].EndsWith(".song", StringComparison.OrdinalIgnoreCase)) { Song = Path.GetFullPath(a[0]); if (!File.Exists(Song)) Song = null; a = new string[0]; }
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory; Spr.Einstellen(); Fs.SetDllDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "motor"));
#if PROBE
        if (a.Length > 1 && a[0] == "--symbol") { Ui.SchreibeIco(a[1]); return 0; }
        if (a.Length > 1 && a[0] == "--onno") return OnnoBild(a[1], a.Length > 2);
        if (a.Length > 1 && a[0] == "--stimmen") return OnnoStimme.Proben(a[1]);
        if (a.Length > 1 && a[0] == "--stimme") { // misst, wie laut Onnos Stimme gegenüber dem Klavier ist
            using (var k = new Klang(false)) { k.Laut(.85); Func<int, int, int, int, double> miss = (kanal, ton, st, n) => { float[] l = new float[4800], re = new float[4800]; double q = 0; k.An(kanal, ton, st); for (int i = 0; i < n; i++) { Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1); q = Math.Max(q, Math.Sqrt(l.Concat(re).Average(x => x * x))); } k.Aus(kanal, ton); for (int i = 0; i < 20; i++) Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1); return q; };
                k.Waehle(Instrument.Lade("daten/instrumente.txt")[0]); var r = "Flügel " + miss(0, 60, 80, 4); k.Band(16, 59); k.Regler(16, 7, 84); r += "\nStimme " + miss(16, 62, 78, 1) + " " + miss(16, 70, 78, 1); k.Regler(16, 7, 88); r += "\nSchrei " + miss(16, 79, 80, 2); k.Band(16, 21); k.Regler(16, 7, 88); r += "\nPolka " + miss(16, 74, 80, 2); File.WriteAllText(a[1], r); Fs.delete_fluid_synth(k.Synth); } return 0; }
        if (a.Length > 1 && a[0] == "--oktave") { // sucht die beste Einstellung für die Oktaverkennung
            var alle = Directory.GetDirectories("Lieder").SelectMany(x => Directory.GetFiles(x, "*.mid")).Select(Lied.Lade).ToList(); var aus = new System.Text.StringBuilder(); foreach (double h in new[] { 200.0 }) foreach (double k in new[] { 1.25, 2, 3.0 }) foreach (double la in new[] { .6, .9, 1.2, 1.5, 2 }) { OktavSpuerer.Huerde = h; OktavSpuerer.Kurz = k; OktavSpuerer.Lang = la; int falsch = 0, da12 = 0; foreach (var l in alle) foreach (int um in new[] { 0, 12, -12 }) { var sp = new OktavSpuerer(); double bis = 0; bool da = false; foreach (var n in l.Noten.Where(x => x.Hand == 'r' && x.M >= 36 && x.M <= 84).OrderBy(x => x.T).Take(um == 0 ? 400 : 12)) { sp.Hoere(n.M + um, n.T - bis); bis = Math.Max(bis, n.T + n.D); if (um == 0 ? sp.Stufe != 0 : sp.Stufe == um / 12) da = true; } if (da) { if (um == 0) falsch++; else da12++; } }
                var t1 = new OktavSpuerer(); int gut = 0; int[] tn = { 62, 74, 86, 98, 110, 122, 110, 98, 86, 74, 62, 50, 38, 26, 14, 26, 62 }; foreach (var m in tn) { t1.Hoere(m, 1); if (t1.Stufe == (int)Math.Floor((m - 62) / 12.0)) gut++; } aus.AppendLine(h + " " + k + " " + la + ": falsch " + falsch + " erkannt " + da12 + " gleiche Taste " + gut + "/17"); } File.WriteAllText(a[1], aus.ToString()); return 0; }
        if (a.Length > 2 && a[0] == "--lied") return Werkstatt.Lied_(a[1], a[2]);
        if (a.Length > 2 && a[0] == "--lektionen") return Fenster.LektionenPruefen(a[1], a[2]);
        if (a.Length > 2 && a[0] == "--songwav") return StudioPakete.SongWav(a[1], a[2]);
        if (a.Length > 2 && a[0] == "--pakete") return StudioPakete.Pruefen(a[1], a[2], a.Length > 3 ? a[3] : "");
        if (a.Length > 1 && a[0] == "--setmass") return SetMesser.Mass(a); if (a.Length > 1 && a[0] == "--sets") return SetMesser.Sets(a);
        if (a.Length > 1 && a[0] == "--laengen") return StudioPakete.LaengenSchreiben(a[1]);
        if (a.Length > 2 && a[0] == "--kram") return KramBild.Bogen(a);
        if (a.Length > 3 && a[0] == "--bewegt") return KleidBild.Bewegt(a);
        if (a.Length > 2 && a[0] == "--vorschau") return KleidBild.Vorschau(a);
        if (a.Length > 1 && a[0] == "--naht") return OnnoBuehne.NahtBogen(a);
        if (a.Length > 1 && a[0] == "--film") return OnnoBuehne.Film(a);
        if (a.Length > 1 && a[0] == "--naehte") return OnnoBuehne.Naehte(a);
        if (a.Length > 1 && a[0] == "--kosten") return OnnoBuehne.Kosten(a);
        if (a.Length > 1 && a[0] == "--sprung") return OnnoBuehne.Spruenge(a);
        if (a.Length > 1 && a[0] == "--streckenzeit") return Strecken.Zeit(a[1]);
        if (a.Length > 1 && a[0] == "--texte") return Textpruefung.Los(a[1], a.Length > 2 ? a[2] : "");
        if (a.Length > 1 && a[0] == "--rand") return Strecken.RandBogen(a);
        if (a.Length > 1 && a[0] == "--regung") return Fenster.RegungBogen(a);
        if (a.Length > 4 && a[0] == "--outfits") return KramBild.Outfits(a);
        if (a.Length > 1 && a[0] == "--anatomie") return KramBild.Anatomie(a[1]);
        if (a.Length > 0 && a[0] == "--liederliste") { Liederliste(); return 0; }
        if (a.Length > 5 && a[0] == "--noten") return NotenBild(a);
        if (a.Length > 1 && a[0] == "--fingersatz") return FingersatzVergleich(a[1]);
        if (a.Length > 1 && a[0] == "--klangtest") return Klangtest(a[1]);
        if (a.Length > 1 && a[0] == "--bereiche") return Bereiche(a[1]);
        if (a.Length > 1 && a[0] == "--oberflaeche") { Test = true; return Oberflaeche(a[1]); }
        if (a.Length > 1 && a[0] == "--tempo") return Messung.Los(a);
        if (a.Length > 1 && a[0] == "--erststart") return Erststart.Los(a);
        if (a.Length > 1 && a[0] == "--profilprobe") return ProfilLauf.Los(a);
        if (a.Length > 1 && a[0] == "--leerlauf") return Leerlauf.Los(a);
#endif
        if (a.Length > 0 && a[0] == "--startprobe") { Test = true; return Startprobe(); }
#if PROBE
        if (Film.Meint(a)) return Film.Los(a); // Bilder, Filme und Hörproben für Webseite und Store, FilmProbe.cs
#endif
        if (Schoner.Meint(a)) return Schoner.Los(a);
        if (a.Length > 0 && a[0].StartsWith("-")) { Console.WriteLine("Unbekannter Schalter oder zu wenige Angaben: " + string.Join(" ", a)); return 2; }
        if (!File.Exists("motor/libfluidsynth-3.dll")) { if (File.Exists("werkzeug.txt")) { Console.WriteLine("Das hier ist nur das Werkzeug, kein ganzes Programm."); return 2; } MessageBox.Show(Spr.T("Es fehlt der Ordner „motor“, und ohne ihn gibt es keinen Ton. Wurde vielleicht nur ein Teil kopiert? Kopier bitte den ganzen Ordner noch einmal."), Person.Programm); return 1; }
        bool neu; using (var einmal = new Mutex(true, Person.Ordner, out neu)) {
            bool nochmal = false, leise = false; if (!neu && Song != null && Doppelstart.Gib(Song)) return 0; if (!neu && !Doppelstart.Warte(einmal, Doppelstart.Marke, Doppelstart.Da, 2, 30, 120, Doppelstart.Fenster, out nochmal, out leise)) { if (!leise) MessageBox.Show(Spr.F("{0} ist schon offen.", Person.Programm), Person.Programm); return 0; }
            if (nochmal || Aktuell.BeimStart(AppDomain.CurrentDomain.BaseDirectory)) { einmal.ReleaseMutex(); einmal.Dispose(); System.Diagnostics.Process.Start(System.Reflection.Assembly.GetExecutingAssembly().Location); return 0; }
            if (ZuTief(AppDomain.CurrentDomain.BaseDirectory)) MessageBox.Show(Spr.T("Der Ordner mit dem Programm liegt zu tief, deshalb gehen manche Seiten nicht auf. Schließ das Programm und leg den ganzen Ordner zum Beispiel direkt unter „Dokumente“."), Person.Programm);
            try { var app = new Application(); var gesagt = new System.Collections.Generic.HashSet<string>(); app.DispatcherUnhandledException += (s, e) => { e.Handled = true; if (!WerSpielt.Offen) Stand.Sichern(); if (gesagt.Count > 2 || !gesagt.Add(e.Exception.GetType() + e.Exception.Message)) return; MessageBox.Show(Spr.T("Da ist etwas schiefgegangen. Meistens kannst du einfach weitermachen. Wenn nicht, schließ das Programm und öffne es neu.") + "\n\n" + e.Exception.Message, Person.Programm); }; AppDomain.CurrentDomain.UnhandledException += (s, e) => Notfall(); app.SessionEnding += (s, e) => { Abmeldung = true; Aktuell.Bereit = null; if (!WerSpielt.Offen) Stand.Sichern();
#if !NETZ
                foreach (var f in app.Windows.OfType<Fenster>().ToList()) f.Abmelden();
#endif
            }; Func<Window> haupt = () => { Grafik.Start(); return new Fenster(new Klang(true)) { WindowState = WindowState.Maximized }; }; Window erstes = Profile.Fragen ? new WerSpielt(haupt) : haupt(); erstes.ContentRendered += (s, e) => Doppelstart.Gezeigt(); app.Run(erstes); return Fenster.NeuStarten(einmal); }
            catch (Exception e) { NichtGestartet(e); return 1; }
        }
    }
    // Stirbt ein Nebenfaden, beendet Windows das Programm sofort. Vorher noch sichern und es sagen, sonst ist es einfach weg
    static void Notfall() { try { if (!WerSpielt.Offen) Stand.Sichern(); } catch (Exception) { } MessageBox.Show(Spr.F("Da ist etwas schiefgegangen, und {0} muss schließen. Öffne es einfach noch einmal.", Person.Programm), Person.Programm); }
    public static void NichtGestartet(Exception e) { MessageBox.Show(Spr.F("{0} konnte nicht starten. Öffne es noch einmal. Klappt es wieder nicht, hilft oft ein Neustart vom Computer.", Person.Programm) + "\n\n" + e.Message, Person.Programm); }
    // Windows kommt bis 259 Zeichen je Datei. Nachgesehen wird nur, wenn es knapp werden kann: Im Paket ist der längste Name ab hier 87 Zeichen lang, dazu kommen eigene Lieder
    public static bool ZuTief(string ordner) { if (ordner.Length < 120) return false; try { return Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories).Any(f => f.Length > 259); } catch (PathTooLongException) { return true; } catch (Exception) { return false; } }
#if PROBE
    // FluidSynth ist nur innerhalb eines Prozesses je Instanz sicher, daher teilen mehrere Prozesse sich die Liste: "--klangtest datei 2 4" = zweites Viertel
    static System.Collections.Generic.IEnumerable<Instrument> Teil() { var a = Environment.GetCommandLineArgs(); var l = Instrument.Lade("daten/instrumente.txt"); return a.Length < 5 ? l : l.Where((x, n) => n % int.Parse(a[4]) == int.Parse(a[3]) - 1); }
    // Prüft jedes Instrument auf jeder Taste, ohne Ton auszugeben
    static int Klangtest(string ziel) {
        var r = new StringBuilder(); int schlecht = 0;
        foreach (var z in Teil().Select(i => { var r1 = new StringBuilder(); float[] l = new float[4800], re = new float[4800]; try {
            using (var k = new Klang(false)) { k.Laut(.6); k.Waehle(i); var stumm = new System.Collections.Generic.List<int>(); double max = 0, summe = 0; int zahl = 0;
                for (int m = 0; m < 128; m++) { k.An(0, k.Ton(m), 100); float s = 0; for (int x = 0; x < 3; x++) { Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1); foreach (var y in l) s = Math.Max(s, Math.Abs(y)); } Fs.fluid_synth_all_sounds_off(k.Synth, 0); Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1); if (s < .003) stumm.Add(m); else { summe += s; zahl++; } max = Math.Max(max, s); }
                if (zahl == 0) r1.Append("FEHLER ohne Ton "); r1.Append(string.Format("{0,-22} stumm {1,3}/128 {2,-14} Mittel {3:0.000} max {4:0.000}", i.Name, stumm.Count, stumm.Count > 0 ? stumm.First() + ".." + stumm.Last() : "", zahl == 0 ? 0 : summe / zahl, max)); Fs.delete_fluid_synth(k.Synth); }
        } catch (Exception e) { r1.Append("FEHLER " + i.Name + ": " + e.Message); } return r1.ToString(); })) { r.AppendLine(z); if (z.StartsWith("FEHLER")) schlecht++; }
        int lieder = 0; foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) try { var x = Lied.Lade(f); if (x.Ende < 3 || x.Schlag < .1 || x.Schlag > 3) r.AppendLine("Auffällig: " + f + " " + x.Ende + " " + x.Schlag); lieder++; } catch (Exception e) { schlecht++; r.AppendLine("FEHLER " + f + ": " + e.Message); }
        r.AppendLine("Lieder lesbar: " + lieder + "  Probleme: " + schlecht); File.WriteAllText(ziel, r.ToString(), Encoding.UTF8); return schlecht;
    }
    // Misst für jedes Instrument, welche Töne es gibt, wie laut sie sind und ob die Tonhöhe stimmt (Hilfe beim Zusammenstellen)
    static int Bereiche(string ziel) {
        var r = new StringBuilder(); 
        foreach (var z in Teil().Select(i => { float[] l = new float[4800], re = new float[4800]; string erg; try { using (var k = new Klang(false)) {
            k.Laut(.6); i.Pegel = 1; i.Lage = 0; i.Klingend = new int[0]; k.Waehle(i); var da = new System.Collections.Generic.List<int>(); var laut = new System.Collections.Generic.List<double>(); var hoehe = new System.Collections.Generic.List<string>();
            for (int m = 0; m < 128; m++) { double best = 0; float[] w = null; Fs.fluid_synth_noteon(k.Synth, 0, m, 100); for (int x = 0; x < 6; x++) { Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1); double q = 0; for (int y = 0; y < 4800; y++) q += (l[y] * l[y] + re[y] * re[y]) / 9600; q = Math.Sqrt(q); if (x == 2) w = (float[])l.Clone(); best = Math.Max(best, q); } Fs.fluid_synth_all_sounds_off(k.Synth, 0); Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, re, 0, 1);
                if (best > .0008) { da.Add(m); if (m >= 48 && m <= 84 || da.Count < 12) laut.Add(best); if (m % 6 == 0 && m > 35 && m < 90) hoehe.Add(m + ":" + Hoehe(w, m)); } }
            var b = new StringBuilder(); for (int x = 0; x < da.Count; ) { int y = x; while (y + 1 < da.Count && da[y + 1] == da[y] + 1) y++; b.Append(b.Length > 0 ? "," : "").Append(da[x]); if (y > x) b.Append("-").Append(da[y]); x = y + 1; }
            erg = (i.Name + "|" + b + "|" + (laut.Count == 0 ? 0 : laut.OrderBy(x => x).ElementAt(laut.Count / 2)).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + "|" + string.Join(" ", hoehe.ToArray())); Fs.delete_fluid_synth(k.Synth); } } catch (Exception e) { erg = i.Name + "|FEHLER " + e.Message; } return erg; })) r.AppendLine(z);
        File.WriteAllText(ziel, r.ToString(), new UTF8Encoding(false)); return 0;
    }
    // Abweichung in Halbtönen vom erwarteten Ton (Autokorrelation im Bereich +-30 Halbtöne)
    static string Hoehe(float[] w, int m) {
        double f0 = 440 * Math.Pow(2, (m - 69) / 12.0); int n = 2400, bestLag = 0; double best = 0; int von = Math.Max(8, (int)(48000 / f0 / 4.5)), bis = Math.Min(2300, (int)(48000 / f0 * 2.4)); var c = new double[bis + 2];
        for (int lag = von; lag <= bis; lag++) { double s = 0, a = 0, d = 0; for (int x = 0; x < n; x++) { s += w[x] * w[x + lag]; a += w[x] * w[x]; d += w[x + lag] * w[x + lag]; } c[lag] = s / Math.Sqrt(a * d + 1e-20); if (c[lag] > best) best = c[lag]; }
        for (int lag = von + 1; lag < bis; lag++) if (c[lag] > best * .93 && c[lag] >= c[lag - 1] && c[lag] >= c[lag + 1]) { bestLag = lag; break; }
        return bestLag == 0 || best < .5 ? "?" : (12 * Math.Log(48000.0 / bestLag / f0, 2)).ToString("+0.0;-0.0;0", System.Globalization.CultureInfo.InvariantCulture);
    }
    // Bildbogen aller Haltungen von Onno
    static int OnnoBild(string ziel, bool neu = false) {
        var liste = neu ? new[] { "kicher:0.5:Mütze", "nies:0.9:Mütze", "nies:1.15:Mütze", "kratz:0.6:Mütze", "putz:0.9:Mütze", "kraul:1.4:Mütze", "guck:0.7:Mütze", "guck:1.6:Mütze", "schuettel:0.25:Mütze", "gaehn:1.1:Mütze", "klapper:0.4:Mütze", "huetchen:0.7:Mütze", "stolper:0.15:Mütze", "stolper:0.4:Mütze", "salto:0.15:Mütze", "salto:0.42:Mütze", "salto:0.55:Mütze", "salto:0.65:Mütze", "salto:0.85:Mütze", "salto:1.05:Mütze" } : new[] { "steh:1:Mütze", "zeig:1:Mütze", "einflug:1.05:Mütze", "einflug:1.33:Mütze", "abflug:0.5:Mütze", "auftauchen:1.2:Mütze", "hops:0.25:Mütze", "hops:0.9:Rote Mütze", "tanz:1.2:Kopfhörer", "tanz:2.4:Sonnenbrille", "schmoll:1.2:Mütze", "schmoll:2.2:Mütze", "tee:1.5:Mütze", "tee:3:Südwester", "schlaf:3:Mütze", "schreck:0.2:Mütze", "lach:0.8:Blumenkranz", "verbeug:0.8:Krone", "wink:0.9:Hexenhut", "wut:0.7:Mütze" };
        int b = 300, h = 310; var bild = new DrawingVisual(); using (var d = bild.RenderOpen()) { d.DrawRectangle(F.Nacht, null, new Rect(0, 0, b * 5, h * 4)); for (int i = 0; i < liste.Length; i++) { var t = liste[i].Split(':'); var v = new Vogel { Hut = t[2] }; v.Spiele(t[0]); v.Redet = t[0] == "zeig" || t[0] == "wut"; double bis = double.Parse(t[1], System.Globalization.CultureInfo.InvariantCulture); for (double s = 0; s < bis; s += .016) v.Schritt(.016); double x = i % 5 * b, y = i / 5 * h; d.PushClip(new RectangleGeometry(new Rect(x, y, b, h - 20))); v.Male(d, y + h - 24, x + b / 2 - v[R.X] * (t[0].EndsWith("flug") ? 1 : 0), 1); d.Pop(); d.DrawRectangle(F.Hoch, null, new Rect(x, y + h - 20, b, 20)); F.Schreibe(d, liste[i], x + b / 2, y + h - 10, 12, F.Text2); } }
        var r = new RenderTargetBitmap(b * 5, h * 4, 96, 96, PixelFormats.Pbgra32); r.Render(bild); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var o = File.Create(ziel)) p.Save(o); return 0;
    }
    // Die Stufen in daten/lieder.txt sind von Hand nachgesehen und bleiben stehen. Geschätzt wird nur, was neu dazukommt
    static void Liederliste() {
        var alt = (File.Exists("daten/lieder.txt") ? File.ReadAllLines("daten/lieder.txt", Encoding.UTF8) : new string[0]).Select(x => x.Split('|')).Where(x => x.Length == 3).ToDictionary(x => x[0], x => x[2]);
        var z = new System.Collections.Generic.List<string>(); foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { var l = Lied.Lade(f); var g = Uebung.Lang(l) ?? l; var n = l.Noten.Where(x => x.Hand != 'x').ToList(); double dicht = n.Count / Math.Max(1, l.Ende), schwarz = n.Count(x => Ton.Schwarz(x.M)) / (double)n.Count, wert = dicht + schwarz * 3 + (l.Ende > 150 ? .8 : 0); var o = Path.GetFileName(Path.GetDirectoryName(f)); int nr; int.TryParse(o.Split(' ')[0], out nr); string stufe; if (!alt.TryGetValue(Path.GetFileName(f), out stufe)) stufe = nr == 1 || nr == 8 || wert < 3.2 && nr != 5 ? "leicht" : wert < 5.6 ? "mittel" : wert < 8.6 ? "schwer" : "sehr schwer"; z.Add(Path.GetFileName(f) + "|" + (int)Math.Round(g.Ende) + "|" + stufe); }
        File.WriteAllText("daten/lieder.txt", string.Join("\n", z.ToArray()) + "\n", new UTF8Encoding(false)); File.WriteAllText("daten/tonumfang.txt", Umfang.Liste(), new UTF8Encoding(false));
    }
    // Zeichnet das Notenblatt eines Lieds in eine Datei: --noten lied.mid bild.png breite höhe viertel [namen]
    static int NotenBild(string[] a) {
        int w = int.Parse(a[3]), h = int.Parse(a[4]); var b = new Notenblatt { Lied = Lied.Lade(a[1]), B = double.Parse(a[5], System.Globalization.CultureInfo.InvariantCulture), Namen = a.Length > 6, Zuhoeren = true }; b.Measure(new Size(w, h)); b.Arrange(new Rect(0, 0, w, h)); b.UpdateLayout();
        var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(b); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var o = File.Create(a[2])) p.Save(o); return 0;
    }
    // Vergleicht den berechneten Fingersatz mit den Zahlen, die in den Liedern stehen, und zeigt die Tonleitern
    static int FingersatzVergleich(string aus) {
        var s = new System.Text.StringBuilder(); foreach (var t in Uebung.Leitern) { var l = Uebung.Tonleiter(t); foreach (var n in l.Noten) n.Finger = 0; foreach (char h in "rl") { var g = Fingersatz.Suche(l, h); s.AppendLine(t.Name + " " + h + ": " + string.Concat(g.Select(x => Array.FindIndex(x.Taste, m => m > 0).ToString()).ToArray()) + "   Buch " + (h == 'r' ? t.R : t.L)); } }
        int gleich = 0, alle = 0, lieder = 0; double lang = 0; string wer = ""; foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { var l = Lied.Lade(f); var soll = l.Noten.Where(n => n.Finger > 0).ToDictionary(n => n, n => n.Finger); foreach (var n in l.Noten) n.Finger = 0; int gl = 0; var u = System.Diagnostics.Stopwatch.StartNew(); foreach (char h in "rl") { var g = Fingersatz.Suche(l, h); foreach (var n in soll.Where(x => x.Key.Hand == h)) { var x = g.FirstOrDefault(y => Math.Abs(y.T - n.Key.T) < .03 && y.Taste.Contains(n.Key.M)); if (x != null && x.Taste[n.Value] == n.Key.M) gl++; } } if (u.ElapsedMilliseconds > lang) { lang = u.ElapsedMilliseconds; wer = l.Titel; } gleich += gl; alle += soll.Count; if (soll.Count > 0) { lieder++; s.AppendLine((100 * gl / soll.Count) + " % " + l.Titel); } }
        // Was keine Hand schafft, mit den Fingersätzen, die das Programm wirklich zeigt
        int geht = 0, art = 0; var zahl = new System.Collections.Generic.Dictionary<string, int>(); foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { var l = Lied.Lade(f); foreach (char h in "rl") { bool vor = l.Noten.Any(n => n.Hand == h && n.Finger > 0); l.FingerAngleichen(); var g = l.Griffe(h); int hier = 0; string bsp = ""; for (int i = 0; i < g.Count; i++) { geht++; var u = Fingersatz.Unmoeglich(g[i], h == 'l') ?? (i > 0 ? Fingersatz.Unmoeglich(g[i - 1], g[i], h == 'l') : null); if (u == null) continue; hier++; art++; string k = (vor ? "vorgegeben " : "berechnet ") + u.Split(' ')[0]; int c; zahl.TryGetValue(k, out c); zahl[k] = c + 1; if (hier < 5) bsp += "  " + u + " bei " + g[i].T.ToString("0.0"); } if (hier > 0) s.AppendLine("UNMÖGLICH " + hier + " von " + g.Count + " " + h + (vor ? " (vorgegeben) " : " ") + l.Titel + bsp); } }
        s.AppendLine("Unmöglich " + art + " von " + geht + ": " + string.Join(", ", zahl.Select(x => x.Key + " " + x.Value).ToArray()));
        s.AppendLine("Gleich " + gleich + " von " + alle + " in " + lieder + " Liedern. Längste Rechnung " + lang + " ms: " + wer); File.WriteAllText(aus, s.ToString(), System.Text.Encoding.UTF8); return 0; }
#endif
    // Für GitHub: Geht das Fenster auf, laufen Startseite, Seitenwechsel und Teestube ein paar Sekunden ohne Fehler?
    static int Startprobe() { int code = 9; var app = new Application(); app.DispatcherUnhandledException += (s, e) => { Console.Error.WriteLine(e.Exception); File.WriteAllText(Path.Combine(Path.GetTempPath(), "startprobe.txt"), e.Exception.ToString()); e.Handled = true; code = 3; app.Shutdown(3); }; var k = new Klang(false); var f = new Fenster(k) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0 }; /* läuft außerhalb des Bildschirms */ int n = 0; var u = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) }; u.Tick += (s, e) => { if (f.ProbeSchritt(n++)) return; u.Stop(); if (code == 9) code = 0; app.Shutdown(code); }; f.Loaded += (s, e) => u.Start(); app.Run(f); return code; }
#if PROBE
    // Windows hält ein Fenster auf der Größe des Bildschirms, und der ist auf GitHub klein. Die Bilder sollen trotzdem überall gleich werden
    static void GenauSoGross(Window f, int b, int h) {
        f.SourceInitialized += (s, e) => { ((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(f)).AddHook((IntPtr w, int m, IntPtr wp, IntPtr lp, ref bool fertig) => { if (m == 0x24) { System.Runtime.InteropServices.Marshal.WriteInt32(lp, 32, 16000); System.Runtime.InteropServices.Marshal.WriteInt32(lp, 36, 16000); } return IntPtr.Zero; }); f.Width = b; f.Height = h; };
    }
    static int Oberflaeche(string ordner) {
        Directory.CreateDirectory(ordner); var ergebnis = Path.Combine(ordner, "ergebnis.txt"); File.Delete(ergebnis); /* nie ein altes Ergebnis stehen lassen */ var app = new Application(); int code = 4; string aussen = ""; app.DispatcherUnhandledException += (s, e) => { aussen += "FEHLER  Ausnahme außerhalb der Prüfung: " + e.Exception + "\r\n"; File.WriteAllText(ergebnis, aussen, Encoding.UTF8); e.Handled = true; code = 3; app.Shutdown(3); }; var k = new Klang(true); k.Laut(0); var f = new Fenster(k) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0 }; var gr = Environment.GetCommandLineArgs(); if (gr.Length > 4) GenauSoGross(f, int.Parse(gr[3]), int.Parse(gr[4]));
        f.Loaded += (s, e) => f.Dispatcher.BeginInvoke(new Action(() => {
#if NETZ
            try { var t = f.Pruefen(n => { if (n == "farbbogen!") { Fenster.FarbBogen(Path.Combine(ordner, "farbbogen.png")); return; } f.UpdateLayout(); f.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle); var v = (FrameworkElement)f.Content; var b = new RenderTargetBitmap((int)v.ActualWidth, (int)v.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { c.DrawRectangle(f.Background, null, new Rect(0, 0, v.ActualWidth, v.ActualHeight)); } b.Render(d); b.Render(v); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var o = File.Create(Path.Combine(ordner, n + ".png"))) p.Save(o); }); var zeilen = t.Split('\n'); int alle = zeilen.Count(z => z.StartsWith("ok ") || z.StartsWith("FEHLER")), falsch = zeilen.Count(z => z.StartsWith("FEHLER")), aus = zeilen.Count(z => z.StartsWith("--      ")); if (code == 4) code = alle == 0 ? 5 : Math.Min(255, falsch); if (Spr.En) File.WriteAllLines(Path.Combine(ordner, "fehlt.txt"), Spr.Fehlt.OrderBy(z => z, StringComparer.Ordinal).Select(z => z.Replace("\n", "\\n")).ToArray(), Encoding.UTF8); /* was noch deutsch erschien */ File.WriteAllText(ergebnis, "Audio: " + (k.HatAusgang ? k.Treiber : "keins") + ", Fenster: " + f.ActualWidth + " x " + f.ActualHeight + "\r\n" + aussen + t + "Summe: " + alle + " Prüfungen, " + falsch + " Fehler" + (aus > 0 ? ", " + aus + " übersprungen" : "") + "\r\n", Encoding.UTF8); }
#else
            try { var t = f.Pruefen(n => { if (n == "farbbogen!") { Fenster.FarbBogen(Path.Combine(ordner, "farbbogen.png")); return; } f.UpdateLayout(); f.Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.ContextIdle); var v = (FrameworkElement)f.Content; var b = new RenderTargetBitmap((int)v.ActualWidth, (int)v.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) { c.DrawRectangle(f.Background, null, new Rect(0, 0, v.ActualWidth, v.ActualHeight)); c.DrawRectangle(new VisualBrush(v) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, v.ActualWidth, v.ActualHeight) }, null, new Rect(0, 0, v.ActualWidth, v.ActualHeight)); } b.Render(d); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var o = File.Create(Path.Combine(ordner, n + ".png"))) p.Save(o); }); var zeilen = t.Split('\n'); int alle = zeilen.Count(z => z.StartsWith("ok ") || z.StartsWith("FEHLER")), falsch = zeilen.Count(z => z.StartsWith("FEHLER")), aus = zeilen.Count(z => z.StartsWith("--      ")); if (code == 4) code = alle == 0 ? 5 : Math.Min(255, falsch); if (Spr.En) File.WriteAllLines(Path.Combine(ordner, "fehlt.txt"), Spr.Fehlt.OrderBy(z => z, StringComparer.Ordinal).Select(z => z.Replace("\n", "\\n")).ToArray(), Encoding.UTF8); /* was noch deutsch erschien */ File.WriteAllText(ergebnis, "Audio: " + (k.HatAusgang ? k.Treiber : "keins") + ", Fenster: " + f.ActualWidth + " x " + f.ActualHeight + "\r\n" + aussen + t + "Summe: " + alle + " Prüfungen, " + falsch + " Fehler" + (aus > 0 ? ", " + aus + " übersprungen" : "") + "\r\n", Encoding.UTF8); }
#endif
            catch (Exception x) { code = 1; File.WriteAllText(ergebnis, aussen + "FEHLER  Abgebrochen: " + x, Encoding.UTF8); } app.Shutdown();
        }), DispatcherPriority.ApplicationIdle); app.Run(f); return code;
    }
#endif
}
}
