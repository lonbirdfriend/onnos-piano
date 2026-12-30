// Selbsttest zum Weitergeben: Musikdateien als MP3 gegen dieselbe WAV gehalten, und gedruckte Noten als Seiten ohne Drucker. Der Druckdialog geht dabei nie auf
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#if !NETZ
using System.Windows.Xps.Packaging;
#endif

namespace Klavier {
partial class Fenster {
#if PROBE
    void ProbeWeitergeben(Action<string, bool> ok, Action<string> foto) { ProbeMp3(ok, foto); ProbeDruck(ok, foto); ProbeFehlt(ok, foto); }

    // Zählt die Rahmen einer MP3: Dauer in Sekunden und kbit/s, dazu der Titel aus dem ID3
    static double Mp3Dauer(byte[] b, out int kbit, out string titel) {
        titel = ""; int p = 0; if (b[0] == 'I' && b[1] == 'D' && b[2] == '3') { p = 10 + (b[6] << 21 | b[7] << 14 | b[8] << 7 | b[9]); if (Encoding.ASCII.GetString(b, 10, 4) == "TIT2") { int n = b[14] << 24 | b[15] << 16 | b[16] << 8 | b[17]; titel = Encoding.Unicode.GetString(b, 23, n - 5); } }
        int rahmen = 0; long summe = 0; var bit = new[] { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 }; var rate = new[] { 44100, 48000, 32000, 1 }; int hz = 48000; while (p + 4 <= b.Length && b[p] == 0xFF && (b[p + 1] & 0xFE) == 0xFA) { int k = bit[b[p + 2] >> 4]; hz = rate[b[p + 2] >> 2 & 3]; if (k == 0 || hz == 1) break; p += 144000 * k / hz + (b[p + 2] >> 1 & 1); rahmen++; summe += k; }
        kbit = rahmen == 0 ? 0 : (int)(summe / rahmen); return p < b.Length - 200 ? -1 : rahmen * 1152.0 / hz; }
    static double Grundton(Klangdatei k) { double best = 0, hz = 0; int n = Math.Min(k.L.Length, k.Rate * 2), ab = k.Rate / 2; for (double f = 100; f < 1200; f += .5) { double w = 2 * Math.PI * f / k.Rate, c = 2 * Math.Cos(w), a = 0, b = 0; for (int i = ab; i < n; i += 1) { double s = k.L[i] + c * a - b; b = a; a = s; } double q = a * a + b * b - c * a * b; if (q > best) { best = q; hz = f; } } return hz; }
    static double Mittel(float[] x) { double s = 0; foreach (var v in x) s += v * v; return Math.Sqrt(s / x.Length); }
    static double Db(double a, double b) { return 20 * Math.Log10(Math.Max(1e-9, a) / Math.Max(1e-9, b)); }

    void ProbeMp3(Action<string, bool> ok, Action<string> foto) {
        var ordner = Path.Combine(Path.GetTempPath(), "klavier-teilen-" + Process.GetCurrentProcess().Id); Directory.CreateDirectory(ordner); var altKlang = EigeneKlaenge.Ordner; EigeneKlaenge.Ordner = Path.Combine(ordner, "Klänge"); studioOrdner = Path.Combine(ordner, "Songs"); Directory.CreateDirectory(SongOrdner);
        Func<string> da = () => string.Join(", ", Directory.GetFiles(SongOrdner).Select(Path.GetFileName).Where(n => !n.EndsWith(".song") && !n.EndsWith(".bak") && !n.EndsWith(".txt")).OrderBy(n => n).ToArray()); Func<string, string> ort = n => Path.Combine(SongOrdner, n);
        Action<string, string> los = (name, art) => { HinweisLeer(); DeckeZu(); StudioExport(); UpdateLayout(); Kinder<TextBox>(decke).First().Text = name; if (art != null) Druecke(decke, art); if (name == "Bild") return; Druecke(decke, "Musikdatei machen"); }; Action fertig = () => { var u = Stopwatch.StartNew(); while (rechnet && u.ElapsedMilliseconds < 200000) Warte(10); Warte(30); hinweis.UpdateLayout(); };
        try {
            // Ein reiner Ton, links und rechts verschieden: Länge, Pegel und Tonhöhe müssen stimmen
            const int rate = 48000; var m = new MemoryStream(); var bw = new BinaryWriter(m); Wav.Kopf(bw, rate, 2, rate * 10); for (int i = 0; i < rate * 10; i++) { bw.Write((short)(16000 * Math.Sin(2 * Math.PI * 440 * i / rate))); bw.Write((short)(8000 * Math.Sin(2 * Math.PI * 660 * i / rate))); } bw.Flush(); var ton = m.ToArray(); var mp = Klangdatei.AlsMp3(ton, "Möwe über’m Watt"); if (mp == null) { ok("übersprungen: Dieses Windows bringt keinen MP3-Encoder mit", true); } else {
                int kbit; string titel; double sek = Mp3Dauer(mp, out kbit, out titel); ok("MP3 aus zehn Sekunden Ton: " + sek.ToString("0.00") + " s, " + kbit + " kbit/s, " + mp.Length / 1024 + " statt " + ton.Length / 1024 + " KB, Titel " + titel, Math.Abs(sek - 10) < .12 && kbit >= 192 && titel == "Möwe über’m Watt"); File.WriteAllBytes(ort("ton.mp3"), mp); File.WriteAllBytes(ort("ton.wav"), ton); var a = Klangdatei.Lies(ort("ton.wav")); var b = Klangdatei.Lies(ort("ton.mp3")); double fa = Grundton(a), fb = Grundton(b);
                ok("Wieder eingelesen: " + b.Sekunden.ToString("0.00") + " s, Grundton " + fb + " statt " + fa + " Hz, Pegel links " + Db(Mittel(b.L), Mittel(a.L)).ToString("0.00") + " dB, rechts " + Db(Mittel(b.R), Mittel(a.R)).ToString("0.00") + " dB daneben", b.R != null && Math.Abs(b.Sekunden - a.Sekunden) < .15 && Math.Abs(fa - 440) < 1 && Math.Abs(fb - fa) < 1 && Math.Abs(Db(Mittel(b.L), Mittel(a.L))) < .5 && Math.Abs(Db(Mittel(b.R), Mittel(a.R))) < .5); File.Delete(ort("ton.mp3")); File.Delete(ort("ton.wav")); }
            bool kann = mp != null; string end = kann ? ".mp3" : ".wav";
#if NETZ
            ok("übersprungen: Im Browser geht die Datei zu den Downloads, das prüft der Durchlauf auf der Spielseite", !kann && end == ".wav");
#else
            // Der ganze Weg im Studio
            Wechsle("Studio"); studio.Halt(); studio.Leere(); StudioKasten.Beispiel(studio, instrumente); studio.Neu(); StudioNeu(); UpdateLayout(); los("Bild", null); ok("MP3 ist vorgewählt", exportArt == "mp3"); decke.BeginAnimation(OpacityProperty, null); decke.Opacity = 1; foto("teilen-frage"); DeckeZu(); var wav = studio.Festgehalten().AlsWav(); los("Möwe & Köter ß", null); fertig(); var f = ort("Möwe & Köter ß" + end); ok("Der Song liegt da: " + da() + ". " + HinweisText, File.Exists(f) && HinweisText.Contains("Möwe & Köter ß" + end + " ist fertig")); foto("teilen-fertig");
            if (kann) { int kbit; string titel; var b = File.ReadAllBytes(f); double sek = Mp3Dauer(b, out kbit, out titel), soll = (wav.Length - 44) / 192000.0; File.WriteAllBytes(ort("v.wav"), wav); var x = Klangdatei.Lies(ort("v.wav")); var y = Klangdatei.Lies(f); File.Delete(ort("v.wav")); int je = 48000, n = Math.Min(x.L.Length, y.L.Length) / je; double weit = 0; for (int i = 0; i < n - 2; i++) weit = Math.Max(weit, Math.Abs(Db(Mittel(y.L.Skip(i * je).Take(je).ToArray()), Mittel(x.L.Skip(i * je).Take(je).ToArray()))));
                ok("Beispielsong: MP3 " + sek.ToString("0.0") + " s, WAV " + soll.ToString("0.0") + " s, " + (b.Length / 1024.0 / 1024).ToString("0.00") + " statt " + (wav.Length / 1024.0 / 1024).ToString("0.00") + " MB, Titel " + titel + ", Pegel höchstens " + weit.ToString("0.00") + " dB daneben", Math.Abs(sek - soll) < .15 && titel == "Möwe & Köter ß" && kbit >= 192 && weit < 1.2 && b.Length * 7 < wav.Length); }
            // Zieldatei belegt und gesperrt: Der neue Song bekommt eine Zahl, der alte bleibt
            long gr = new FileInfo(f).Length; using (new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) { los("Möwe & Köter ß", null); fertig(); } ok("Datei gibt es schon und ist gesperrt: " + da(), File.Exists(ort("Möwe & Köter ß 2" + end)) && new FileInfo(f).Length == gr);
            los("Als WAV", "WAV"); fertig(); ok("WAV bleibt wählbar: " + da(), File.Exists(ort("Als WAV.wav")) && new FileInfo(ort("Als WAV.wav")).Length == wav.Length); DeckeZu(); StudioExport(); Druecke(decke, "MP3"); DeckeZu();
            Klangdatei.OhneMp3 = true; los("Ohne", null); fertig(); Klangdatei.OhneMp3 = false; ok("Windows ohne Encoder: es wird eine WAV, und das steht da: " + HinweisText, File.Exists(ort("Ohne.wav")) && !File.Exists(ort("Ohne.mp3")) && HinweisText.Contains("MP3 kann dieses Windows nicht")); foto("teilen-ohne-mp3");
            // Das Schreiben scheitert: Es steht da, und nichts Halbes bleibt liegen
            Directory.CreateDirectory(ort("Voll" + end + Musikdatei.Halb)); var vor = da(); los("Voll", null); fertig(); ok("Schreiben geht nicht: " + HinweisText, HinweisText.Contains("Die Musikdatei ging nicht") && da() == vor); Directory.Delete(ort("Voll" + end + Musikdatei.Halb)); File.WriteAllText(ort("Alt.mp3" + Musikdatei.Halb), "Rest");
            // Der längste und langsamste Song, dabei erst abgebrochen, dann ganz
            studio.Leere(); studio.SetzeTempo(50); var beat = Pakete.SelectMany(p => p.Muster).First(q => q.Sorte == "beat"); var bass = Pakete.SelectMany(p => p.Muster).First(q => q.Sorte == "bass"); studio.Bausteine.Add(new Baustein { M = beat, Spur = 0, Start = 0, Lang = Studio.MaxLang }); studio.Bausteine.Add(new Baustein { M = bass, Spur = 1, Start = 0, Lang = Studio.MaxLang }); studio.Neu(); StudioNeu();
            vor = da(); los("Lang", null); while (rechnet && exportProzent < 8) Warte(5); StudioExport(); Druecke(hinweis, "Abbrechen"); var uhr = Stopwatch.StartNew(); fertig(); ok("Abbrechen geht schnell und hinterlässt nichts: " + uhr.ElapsedMilliseconds + " ms. " + HinweisText, uhr.ElapsedMilliseconds < 4000 && da() == vor && HinweisText.Contains("Abgebrochen"));
            uhr = Stopwatch.StartNew(); los("Lang", null); fertig(); if (kann) { var b = File.ReadAllBytes(ort("Lang.mp3")); int kbit; string titel; double sek = Mp3Dauer(b, out kbit, out titel); ok("Der längste Song: " + sek.ToString("0") + " s Musik in " + (uhr.ElapsedMilliseconds / 1000.0).ToString("0") + " s, " + (b.Length / 1048576.0).ToString("0.0") + " statt " + (sek * 192000 / 1048576).ToString("0.0") + " MB", sek > Studio.MaxTakte * 4.8 - 2 && sek < Studio.MaxTakte * 4.8 + 11 && kbit >= 192); } ok("Der Rest von einem Absturz ist weggeräumt", !File.Exists(ort("Alt.mp3" + Musikdatei.Halb)));
#endif
        } finally { Klangdatei.OhneMp3 = false; exportArt = "mp3"; if (strahl != null) ProbeSongsEnde(ordner, altKlang); } }

    // ---------- Noten drucken ----------
    static void Seitenbild(DocumentPage s, string ziel, double m) { var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(Brushes.White, null, new Rect(s.Size)); d.DrawDrawing(VisualTreeHelper.GetDrawing(s.Visual)); } var r = new RenderTargetBitmap((int)(s.Size.Width * m), (int)(s.Size.Height * m), 96 * m, 96 * m, PixelFormats.Pbgra32); r.Render(v); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var o = File.Create(ziel)) p.Save(o); }
    static bool NurSchwarz(Drawing d) { var g = d as DrawingGroup; if (g != null) return g.Opacity == 1 && g.OpacityMask == null && g.Children.All(NurSchwarz); Func<Brush, bool> s = b => { if (b == null) return true; var f = b as SolidColorBrush; return f != null && f.Color == Colors.Black && f.Opacity == 1; }; var z = d as GlyphRunDrawing; if (z != null) return s(z.ForegroundBrush); var x = d as GeometryDrawing; return x != null && s(x.Brush) && (x.Pen == null || s(x.Pen.Brush)); }
    void ProbeDruck(Action<string, bool> ok, Action<string> foto) {
        var args = Environment.GetCommandLineArgs(); var ziel = args.Length > 2 ? args[2] : Path.GetTempPath(); Size a4 = new Size(793.7, 1122.5), letter = new Size(816, 1056); Func<Size, Notendruck> setze = null; string name = ""; Wechsle("Songs"); bool altNamen = tasten.Namen; int altF = Stand.Hole("ansicht:finger"); bool hatF = Stand.Hat("ansicht:finger");
        druckProbe = (s, t) => { setze = s; name = t; }; try { int nr = 0; foreach (var n in new[] { "Alle meine Entchen", "Petzold - Menuett G-Dur (BWV Anh. 114)", "Beethoven - Für Elise", "Chopin - Nocturne Es-Dur op. 9 Nr. 2", "Joplin - The Entertainer" }) {
                nr++; modus = "ueben"; hand = "b"; Oeffne(Directory.GetFiles("Lieder", n + ".mid", SearchOption.AllDirectories).First()); SetzeNamen(nr == 1 || nr == 3); Stand.Setze("ansicht:finger", nr == 4 ? 0 : 1); Ansicht(); UpdateLayout(); if (nr == 2) foto("teilen-knopf"); ok(n + ": Der Knopf ist da", druckKnopf != null && druckKnopf.IsVisible); setze = null; druckKnopf.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); if (setze == null) { ok("Der Knopf druckt", false); continue; }
                foreach (var g in new[] { a4, letter }) { var uhr = Stopwatch.StartNew(); var d = setze(g); uhr.Stop(); bool drin = d.Feld.All(r => r.Left >= 38 && r.Right <= g.Width - 38 && r.Top >= 40 && r.Bottom <= g.Height - 70), schwarz = Enumerable.Range(0, d.PageCount).All(i => NurSchwarz(VisualTreeHelper.GetDrawing(d.GetPage(i).Visual)));
                    ok(name + ", " + (g == a4 ? "A4" : "Letter") + ": " + d.PageCount + " Seiten, " + d.Systeme + " Systeme, Linienabstand " + (d.Sp * 25.4 / 96).ToString("0.00") + " mm, " + uhr.ElapsedMilliseconds + " ms, jeder Takt genau einmal, nichts ragt über den Rand, alles schwarz", drin && schwarz && d.Takte == lied.Takte.Count && d.Sp > 5.5); for (int i = 0; i < d.PageCount; i++) if (g == a4 || i == 0) Seitenbild(d.GetPage(i), Path.Combine(ziel, "druck-" + nr + (g == a4 ? "" : "-letter") + "-" + (i + 1) + ".png"), 1.25);
#if !NETZ
                    if (g == a4) { var x = Path.Combine(ziel, "druck-" + nr + ".xps"); File.Delete(x); using (var doc = new XpsDocument(x, FileAccess.ReadWrite)) XpsDocument.CreateXpsDocumentWriter(doc).Write(d); int bilder = 0, seiten = 0; using (var p = Package.Open(x, FileMode.Open, FileAccess.Read)) foreach (var t in p.GetParts()) { if (t.ContentType.StartsWith("image/")) bilder++; if (t.Uri.ToString().EndsWith(".fpage")) seiten++; } ok("Als Druckdatei: " + seiten + " Seiten, " + new FileInfo(x).Length / 1024 + " KB, " + bilder + " Bilder darin", seiten == d.PageCount && bilder == 0); File.Delete(x); }
#endif
                    }
                SpielerZu(); }
            // Ein Blatt, das schmaler ist, und eines ohne Angabe
            Oeffne(Directory.GetFiles("Lieder", "Joplin - The Entertainer.mid", SearchOption.AllDirectories).First()); NotenDrucken(); var a5 = setze(new Size(559, 794)); ok("A5: " + a5.PageCount + " Seiten, nichts ragt über den Rand", a5.Feld.All(r => r.Left >= 38 && r.Right <= 559 - 38 && r.Bottom <= 794 - 70)); Seitenbild(a5.GetPage(0), Path.Combine(ziel, "druck-a5.png"), 1.25); ok("Drucker ohne Papiergröße: A4", Math.Abs(setze(new Size(double.NaN, 0)).PageSize.Width - 793.7) < 1);
            Stand.Setze("ansicht:noten", 0); Stand.Setze("ansicht:balken", 1); Ansicht(); UpdateLayout(); ok("Ohne Noten kein Knopf", !druckKnopf.IsVisible); Stand.Setze("ansicht:noten", 1); Ansicht(); SpielerZu(); druckProbe = null; ok("Im Selbsttest geht kein Druckdialog auf", Program.Test);
            // Alle mitgelieferten Lieder umbrechen
            int zahl = 0, viel = 0; var schlecht = new List<string>(); foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { var l = Lied.Lade(f); if (l.Noten.All(q => q.Hand == 'x')) continue; zahl++; try { var d = new Notendruck(l, l.Titel, null, true, zahl % 2 == 0, zahl % 3 == 0 ? letter : a4); viel = Math.Max(viel, d.PageCount); if (d.Feld.Any(r => r.Left < 38 || r.Right > d.PageSize.Width - 38 || r.Bottom > d.PageSize.Height - 70) || d.Sp < 5) schlecht.Add(l.Titel + " (" + d.Sp.ToString("0.0") + ")"); } catch (Exception e) { schlecht.Add(l.Titel + ": " + e.Message); } } ok(zahl + " Lieder passen aufs Papier, das längste auf " + viel + " Seiten" + (schlecht.Count > 0 ? ". Nicht: " + string.Join(", ", schlecht.Take(6).ToArray()) : ""), schlecht.Count == 0 && zahl > 300);
        } finally { druckProbe = null; SetzeNamen(altNamen); Stand.Setze("ansicht:finger", hatF ? altF : 1); hand = "r"; if (lied != null) SpielerZu(); } }
#endif
}
}
