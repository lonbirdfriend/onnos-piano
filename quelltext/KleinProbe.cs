// Selbsttest, Gruppe „klein“: kleine und große Klangdateien, fehlende und kaputte. Mit den kleinen Klängen nur auf der Bühne aus werkzeug/buehne-klein.sh
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klavier {
partial class Fenster {
    void ProbeKlein(Action<string, bool> ok, Action<string> foto) {
        var werk = Path.Combine(Path.GetTempPath(), "klavier-klein-" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(werk); try {
            Func<string, string> da = n => Path.Combine(werk, n); File.WriteAllText(da("a.sf3"), "x"); File.WriteAllText(da("b.sf2"), "x"); File.WriteAllText(da("b.sf3"), "x"); File.WriteAllText(da("c.flac"), "x"); ok("Findet die kleine Fassung, nimmt aber die große, wenn es beide gibt", Klein.Finde(da("a.sf2")) == da("a.sf3") && Klein.Finde(da("b.sf2")) == da("b.sf2") && Klein.Finde(da("c.wav")) == da("c.flac") && Klein.Finde(da("d.sf2")) == da("d.sf2"));
            var ausDatei = instrumente.Where(i => i.Gruppe != SynthWerk.Gruppe).ToList(); /* Synthesizer rechnet das Programm selbst */ var kleine = ausDatei.Where(i => Klein.IstSf3(i.Datei)).ToList(); ok(kleine.Count == 0 ? "Große Klänge im Ordner" : "Kleine Klänge im Ordner: " + kleine.Count + " von " + ausDatei.Count + " Instrumenten", kleine.Count == 0 || kleine.Count == ausDatei.Count);
            float[] l = new float[4800], r = new float[4800]; Func<Klang, int, int, double> laut = (k, ton, n) => { double m = 0; k.An(0, k.Ton(ton), 100); for (int i = 0; i < n; i++) { Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, r, 0, 1); m = Math.Max(m, l.Concat(r).Max(x => Math.Abs(x))); } Fs.fluid_synth_all_sounds_off(k.Synth, 0); Fs.fluid_synth_write_float(k.Synth, 4800, l, 0, 1, r, 0, 1); return m; };
            using (var k = new Klang(false)) {
                k.Laut(.6); var stumm = new List<string>(); foreach (var i in instrumente) { k.Waehle(i); if (new[] { 48, 60, 72 }.Max(t => laut(k, t, 2)) < .003) stumm.Add(i.Name); } ok("Alle " + instrumente.Count + " Instrumente klingen" + (stumm.Count > 0 ? ", außer " + string.Join(", ", stumm.ToArray()) : ""), stumm.Count == 0);
                Func<Instrument, string> versuch = i => { try { k.Waehle(i); return ""; } catch (Exception e) { return e.Message; } }; Func<string, Instrument> mit = f => new Instrument { Name = "Test", Datei = f }; Func<string, string, bool> sagt = (t, f) => t.Contains(f) && !t.Contains("{") && t.Length > 40; Func<bool> weiter = () => versuch(instrumente[0]) == "" && laut(k, 60, 2) > .003;
                ok("Fehlende Klangdatei: " + versuch(mit(da("weg.sf2"))), sagt(versuch(mit(da("weg.sf2"))), "weg.sf2") && weiter());
                if (kleine.Count > 0) {
                    var b = File.ReadAllBytes(kleine.OrderBy(i => new FileInfo(i.Datei).Length).First().Datei); File.WriteAllBytes(da("halb.sf3"), b.Take(b.Length / 2).ToArray()); ok("Halbe Klangdatei meldet sich, der Rest spielt weiter", sagt(versuch(mit(da("halb.sf3"))), "halb.sf3") && weiter());
                    var c = (byte[])b.Clone(); for (int i = b.Length / 4; i < b.Length / 2; i++) c[i] = (byte)(i * 31); File.WriteAllBytes(da("kratzer.sf3"), c); var t1 = versuch(mit(da("kratzer.sf3"))); ok("Beschädigte Proben melden sich, der Rest spielt weiter", sagt(t1, "kratzer.sf3") && weiter());
                    File.WriteAllBytes(da("zu.sf3"), b); string t2; using (File.Open(da("zu.sf3"), FileMode.Open, FileAccess.Read, FileShare.None)) t2 = versuch(mit(da("zu.sf3"))); ok("Gesperrte Klangdatei meldet sich und geht danach wieder", sagt(t2, "zu.sf3") && versuch(mit(da("zu.sf3"))) == "" && laut(k, 60, 2) > .003);
                    var f = kleine.First(i => Klein.Gross(i.Datei) < 40000000 && i.Datei != Klang.Standard); var rueck = KlangDatei.Rueckwaerts(f); ok("Rückwärts geht auch aus der kleinen Fassung", rueck != f && rueck.Datei.EndsWith(".sf2") && versuch(rueck) == "" && Enumerable.Range(48, 25).Max(t => laut(k, t, 6)) > .003);
                    int vorher = Ladung.Gepackt; k.Waehle(kleine[0]); k.Waehle(kleine[0]); int einmal = Ladung.Gepackt - vorher; ok("Was schon liegt, wird nicht noch einmal ausgepackt (" + einmal + " Proben)", einmal <= Archiv.Hole(kleine[0].Datei).Proben(kleine[0].Bank, kleine[0].Programm).Length); }
                Fs.delete_fluid_synth(k.Synth); }
            var ef = StudioPakete.Lade("daten/studio", instrumente, null).SelectMany(p => p.Muster).Where(m => m.Mit.Quelle != null).Select(m => m.Mit).ToList(); int schief = 0; foreach (var i in ef.Where((x, n) => n % 9 == 0)) if (Math.Abs(Klangdatei.Lies(i.Quelle).Sekunden - i.Sek) > 1e-6) schief++; ok("Studio-Klänge: " + ef.Count + ", Länge auf das Sample genau", ef.Count > 700 && schief == 0);
            ok("Meldung im Fenster", stumme.Length == 0); stumme = new[] { "Flügel", "Harfe", "Gitarre", "Chor" }; KlangHorchen(); Warte(500); foto("klein-fehlt"); stumme = new string[0]; klang.Meldung = null; HinweisWeg();
        } finally { try { Directory.Delete(werk, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
}
}
