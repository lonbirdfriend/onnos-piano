// Selbsttest für das, was auf fremden Rechnern schiefgeht: Platte voll, Datei gesperrt, beschädigte Lieder. Läuft in der Gruppe „profile“ mit, in Ordnern unter Temp
#if PROBE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    void RobustDateien(Action<string, bool> ok, Action<string> foto, string o) {
        var datei = Path.Combine(o, "stand.txt"); var s = new Standdatei(datei, false); s.W["muenzen"] = 1; s.Offen = true; s.Sichern(); s.W["muenzen"] = 2; s.Offen = true; using (new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.None)) { s.Sichern(); s.Sichern(); } ok("Sichern geht nicht: Es wird gezählt und bleibt offen", s.Offen && s.Fehlt == 2 && ProfilWert(datei, "muenzen") == 1);
        s.Sichern(); ok("Danach ist alles gesichert", !s.Offen && s.Fehlt == 0 && ProfilWert(datei, "muenzen") == 2);
        Func<string> sagt = () => { var t = hinweis.Child == null ? null : Alle<TextBlock>(hinweis).Select(x => x.Text).FirstOrDefault(x => x.Length > 20); hinweis.Child = null; UpdateLayout(); return t ?? ""; }; Func<int, bool, int, string> wache = (n, zu, fehlt) => { for (int i = 0; i < n; i++) StandWache(zu, fehlt); UpdateLayout(); return sagt(); };
        sagt(); StandWache(false, 0); ok("Klemmt es nur kurz, bleibt es still", wache(20, false, 5) == ""); var satz = wache(5, false, 6); ok("Klemmt es länger, sagt das Programm Bescheid: " + satz, satz == Spr.T("Dein Spielstand lässt sich gerade nicht sichern. Ist die Festplatte voll? Ich versuche es weiter.")); ok("aber nicht dauernd", wache(500, false, 6) == ""); StandWache(false, 0); satz = wache(5, true, 0); ok("Spielstand von Anfang an gesperrt: " + satz, satz == Spr.F("An deinen Spielstand komme ich nicht heran, ein anderes Programm hält ihn fest. Mach {0} zu und gleich wieder auf, sonst wird nichts gesichert.", Person.Programm)); StandWache(false, 0); for (int i = 0; i < 5; i++) StandWache(true, 0); Warte(300); foto("robust-hinweis"); StandWache(false, 0); HinweisWeg();
        // Neue Fassung, mehrere Spielstände: „Wer spielt?“ ohne Wahl zu schließen ist kein Fehlstart
        Directory.CreateDirectory(Path.Combine(o, "daten")); var blatt = Path.Combine(o, "daten", "einspielen.txt"); File.WriteAllText(blatt, "probe 0|2.0\nE|x.txt\n"); bool heil = true; for (int i = 0; i < 6; i++) { heil &= !Aktuell.BeimStart(o); Aktuell.Ungezaehlt(o); } ok("Sechsmal ohne Wahl geschlossen: Die neue Fassung bleibt", heil && File.ReadAllText(blatt) == "probe 0|2.0\nE|x.txt\n"); ok("Echte Fehlstarts zählen weiter", !Aktuell.BeimStart(o) && !Aktuell.BeimStart(o) && Aktuell.BeimStart(o) && !File.Exists(blatt) && File.Exists(Path.Combine(o, "daten", "gesperrt.txt"))); Aktuell.Ungezaehlt(o); ok("Ohne Merkblatt passiert nichts", !File.Exists(blatt));
        ok("Auch mit wenigen Klangdateien hat jeder Kanal ein Instrument", RobustKanal()); }
    bool RobustKanal() { var weg = instrumente.Skip(3).ToList(); instrumente.RemoveRange(3, weg.Count); try { return Enumerable.Range(0, 16).All(k => Liebling(k) != null); } catch (ArgumentOutOfRangeException) { return false; } finally { instrumente.AddRange(weg); } }

    static byte[] RobustMidi(int teil, params byte[] spur) { return new byte[] { 0x4D, 0x54, 0x68, 0x64, 0, 0, 0, 6, 0, 0, 0, 1, (byte)(teil >> 8), (byte)teil, 0x4D, 0x54, 0x72, 0x6B, 0, 0, (byte)(spur.Length >> 8), (byte)spur.Length }.Concat(spur).ToArray(); }
    void RobustLieder(Action<string, bool> ok, string o) {
        var ton = new byte[] { 0, 0x90, 60, 90, 0x60, 0x80, 60, 0 }; var ende = new byte[] { 0, 0xFF, 0x2F, 0 }; int nr = 0;
        // null: gelesen, sonst die Meldung. Hängt es, ist nach fünf Sekunden Schluss
        Func<byte[], string> lies = b => { var f = Path.Combine(o, ++nr + ".mid"); File.WriteAllBytes(f, b); var t = Task.Factory.StartNew(() => { try { var l = Lied.Lade(f); return l.Noten.All(n => n.T >= 0 && n.T < 1e6) && !double.IsNaN(l.Viertel(1)) && !double.IsInfinity(l.Viertel(1)) ? null : "Zeiten"; } catch (Exception e) { return e.Message; } }); return t.Wait(5000) ? t.Result : "hängt"; };
        var kaputt = Spr.T("Die Datei ist beschädigt."); ok("Kleines Lied als Gegenprobe", lies(RobustMidi(96, ton.Concat(ende).ToArray())) == null);
        ok("Tempo null in der Datei: Das normale Tempo gilt", lies(RobustMidi(96, new byte[] { 0, 0xFF, 0x51, 3, 0, 0, 0 }.Concat(ton).Concat(ende).ToArray())) == null);
        // Eine Länge aus fünf Bytes wird negativ und springt an den Anfang zurück
        var m = lies(RobustMidi(96, ton.Concat(new byte[] { 0, 0xFF, 1, 0x8F, 0xFF, 0xFF, 0xFF, 0x70 }).Concat(ende).ToArray())); ok("Länge, die rückwärts zeigt: kein Hänger (" + (m ?? "gelesen") + ")", m != "hängt" && m != "Zeiten");
        m = lies(RobustMidi(1, new byte[] { 0, 0x90, 60, 90, 0xFF, 0xFF, 0xFF, 0x7F, 0x80, 60, 0 }.Concat(ende).ToArray())); ok("Ein Ton von Jahren: " + m, m == kaputt); m = lies(RobustMidi(96, Enumerable.Repeat(new byte[] { 0xFF, 0xFF, 0xFF, 0x7F, 0x90, 60, 90 }, 9).SelectMany(x => x).Concat(ende).ToArray())); ok("Zeiten laufen über: " + m, m == kaputt);
        var gut = RobustMidi(96, ton.Concat(ton).Concat(new byte[] { 0, 0xFF, 0x51, 3, 7, 0xA1, 0x20, 0, 0xFF, 0x58, 4, 3, 2, 24, 8 }).Concat(ton).Concat(ende).ToArray()); var z = new Random(5); int haenger = 0, zeiten = 0; var uhr = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 400 && haenger == 0; i++) { var b = (byte[])gut.Clone(); for (int k = 0; k < 1 + i % 5; k++) b[14 + z.Next(b.Length - 14)] = (byte)z.Next(256); var r = lies(b); if (r == "hängt") haenger++; if (r == "Zeiten") zeiten++; } ok("400 zufällig beschädigte Dateien: kein Hänger, keine unmöglichen Zeiten (" + haenger + ", " + zeiten + ", " + uhr.ElapsedMilliseconds + " ms)", haenger == 0 && zeiten == 0); }
}
}
#endif
