// Ein Song auf Reisen: die Fassung zum Verschicken, die der Server annimmt, und die Songdatei, in der die eigenen Aufnahmen gleich mit drinstehen. Ohne Oberfläche
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Klavier {
class Teilbar { public string Text; public bool ZuWenig; /* ohne das Weggelassene klingt nichts mehr oder keine vier Sekunden, darunter nimmt der Server nichts (Boardsong.Pruefe) */ public readonly List<string> Fehlt = new List<string>(); } // Fehlt: fertige Zeilen für „Das kommt nicht mit“, leer = alles kommt mit

partial class Fein {
    // Was nur hier gilt, so gut es geht mit den alten Reglern gesagt. Die können Hall, Echo und Schweben nur dazugeben, nicht wegnehmen. genau: false, wenn etwas fehlt
    public Fein OhneHier(StudioSpur s, ref bool genau) {
        if (hier == null) return this; var h = (double[])hier.Clone(); bool g = !h.Skip(hierHell + 1).Any(x => !double.IsNaN(x)); if (h[hierHell] > .02) g = false; else if (!double.IsNaN(h[hierHell])) h[4] = Math.Max(0, -h[hierHell]); Func<double, double, double> dazu = (soll, spur) => { if (soll < spur - .02) g = false; return soll <= spur || spur >= .999 ? 0 : 1 - (1 - soll) / (1 - spur); }; Func<double, double, double> plus = (a, b) => 1 - (1 - a) * (1 - b);
        var r = Neu(this, f => { f.hier = null; if (!double.IsNaN(h[0])) { double l = s.Laut < .001 ? 1 : f.Laut * h[0] / s.Laut; if (l > 1.5 || s.Laut < .001 && h[0] > .001) g = false; f.Laut = Math.Min(1.5, l); } if (!double.IsNaN(h[1])) f.Hall = plus(f.Hall, dazu(h[1], s.Hall)); if (!double.IsNaN(h[2])) f.Echo = plus(f.Echo, dazu(h[2], s.Echo)); if (!double.IsNaN(h[3])) f.Schweben = plus(f.Schweben, dazu(h[3], s.Schweben)); if (!double.IsNaN(h[4])) { double d = dazu(h[4], s.Dumpf); if (f.Farbe > .004) { if (d > .02) g = false; } else f.Farbe = -plus(-f.Farbe, d); } }); if (!g) genau = false; return r; }
}

partial class Studio {
    // Nur Zeilen und Schlüssel, die netz/supabase/migrationen/0008_song_link.sql kennt. Der offene Song bleibt, wie er ist. Ob sonst etwas dagegen spricht (zu kurz, zu groß), sagt danach Boardsong.Pruefe
    public Teilbar TeilbareFassung() {
        var r = new Teilbar(); var q = new Studio(this) { Such = Such, Herkunft = Herkunft }; double bis = SongEnde; if (HatIdeen && q.Bausteine.Any(b => b.Ende > bis + 1e-6)) { r.Fehlt.Add(Spr.T("Ideen hinter dem Schlussstrich")); var l = q.Bausteine.SelectMany(b => q.Zugeschnitten(b, 0, bis)).ToList(); q.Bausteine.Clear(); q.Bausteine.AddRange(l); }
        var eigen = new List<string>(); Func<Instrument, bool> meins = i => { if (i == null || !EigeneKlaenge.Meiner(i)) return false; var n = SongKlaenge.Roh(i.Name); if (!eigen.Contains(n)) eigen.Add(n); return true; };
        foreach (var s in q.Spuren) { if (meins(s.Mit)) s.Mit = null; if (meins(s.Set)) s.Set = null; } q.Bausteine.RemoveAll(b => meins(b.M.Mit)); foreach (var b in q.Bausteine) if (b.Fein != null && meins(b.Fein.Mit)) b.Fein = Fein.Neu(b.Fein, f => f.Mit = null); foreach (var n in eigen) r.Fehlt.Add(Spr.F("Deine Aufnahme „{0}“", EigeneKlaenge.Rufname(n)));
        bool genau = true; foreach (var b in q.Bausteine) if (b.Fein != null && b.Fein.HatHier) b.Fein = b.Fein.OhneHier(q.Spuren[b.Spur], ref genau); if (!genau) r.Fehlt.Add(Spr.T("Klang, der nur in einem Teil gilt")); if (teileEigen && songteile.Count > 1 && !TeileGeraten) r.Fehlt.Add(Spr.T("Die Namen der Teile"));
        foreach (var s in q.Spuren) if (s.Kurve != null) { var k = s.Kurve.Where(p => p[0] <= bis + 1e-6).ToArray(); s.Kurve = k.Length == 0 || k.All(p => p[1] > .9994) ? null : k; } q.TeileNimm(null); r.ZuWenig = q.Ende * 60 / Math.Max(1, q.Bpm) < 4 || !q.Bausteine.Any(b => b.M.Noten.Count > 0 && !Schweigt(q.Spuren, b.Spur) && q.Spuren[b.Spur].Laut > .001 && (b.Fein == null || b.Fein.Laut > .001)); r.Text = Wellenklang.FuersNetz(SynthWerk.Teilbar(q.Text(), r.Fehlt)); return r; }
}

// Songdatei mit Klängen: vorn der gewöhnliche Song, dahinter die Aufnahmen als WAV in Zeilen, die jede Fassung überliest. Eine ältere Fassung öffnet den Song also auch, nur ohne die Aufnahmen
//   klangdatei|Name|Bytes|Prüfsumme der WAV|Prüfsumme der Datei, aus der sie kam      klangdaten|Base64, so viele Zeilen wie nötig
static class SongKlaenge {
    public const int HoechstDatei = 8 << 20, HoechstAlle = 40 << 20, HoechstZahl = 64, HoechstText = 64 << 20; const int zeile = 12000, schnipsel = 12; const string anhang = " (Schnipsel)"; // 8 MB sind anderthalb Minuten, 30 Sekunden stereo gehen sicher hinein
    public static string Roh(string name) { return name.EndsWith(anhang, StringComparison.Ordinal) ? name.Substring(0, name.Length - schnipsel) : name; }
    public static bool Hat(string text) { return text != null && text.IndexOf("\nklangdatei|", StringComparison.Ordinal) >= 0; }
    static string Summe(byte[] b) { using (var s = SHA1.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }
    // Alle Aufnahmen, die ein Songtext nennt
    static readonly Regex wo = new Regex(@"(?<=\||\|mit=)~([^|\r\n]+)"); public static List<string> Namen(string text) { return text.Split('\n').Where(z => z.StartsWith("muster|", StringComparison.Ordinal) || z.StartsWith("spur|", StringComparison.Ordinal) || z.StartsWith("fein|", StringComparison.Ordinal)).SelectMany(z => Stellen(z).Select(m => Roh(m.Groups[1].Value))).Concat(text.Split('\n').SelectMany(SynthWerk.Aufnahmen)).Distinct().ToList(); }
    // Der Name eines Bausteins oder einer Spur darf auch mit ~ anfangen, gemeint ist nur das Feld mit dem Instrument
    static IEnumerable<Match> Stellen(string z) { return wo.Matches(z).Cast<Match>().Where(m => { int feld = z.Take(m.Index).Count(c => c == '|'); return z.StartsWith("muster|", StringComparison.Ordinal) ? feld == 5 : z.StartsWith("spur|", StringComparison.Ordinal) ? feld == 7 || feld == 8 : z.Substring(0, m.Index).EndsWith("|mit=", StringComparison.Ordinal); }); }

    // fehlt: was nicht hineinpasste oder nicht mehr da ist
    public static string Packe(string song, List<string> fehlt) {
        var r = new StringBuilder(Ohne(song)); long alle = 0; int zahl = 0; foreach (var n in Namen(song)) {
            byte[] b, urspr; try { var f = EigeneKlaenge.Datei(n); if (!File.Exists(f)) { fehlt.Add(n); continue; } urspr = File.ReadAllBytes(f); b = AlsWav(f, urspr); } catch (Exception) { fehlt.Add(n); continue; } if (b.Length > HoechstDatei || alle + b.Length > HoechstAlle || ++zahl > HoechstZahl || Sauber(n) != n) { fehlt.Add(n); continue; }
            alle += b.Length; r.Append("klangdatei|" + n + "|" + b.Length + "|" + Summe(b) + "|" + Summe(urspr) + "\r\n"); var t = Convert.ToBase64String(b); for (int i = 0; i < t.Length; i += zeile) r.Append("klangdaten|").Append(t, i, Math.Min(zeile, t.Length - i)).Append("\r\n"); } return r.ToString(); }
    static byte[] AlsWav(string datei, byte[] b) { if (IstWav(b)) return b; var w = Klangdatei.Lies(datei).Mono(); using (var m = new MemoryStream()) { using (var o = new BinaryWriter(m)) { Wav.Kopf(o, w.Rate, 1, w.D.Length); foreach (var x in w.D) o.Write((short)(Math.Max(-1f, Math.Min(1f, x)) * 32767)); } return m.ToArray(); } }
    static string Ohne(string text) { if (!Hat(text)) return text; return string.Join("\n", text.Split('\n').Where(z => !z.StartsWith("klangdatei|", StringComparison.Ordinal) && !z.StartsWith("klangdaten|", StringComparison.Ordinal)).ToArray()); }
    // Schlichtes WAV, bei dem jede Längenangabe zur Datei passt. Alles andere kommt von außen nicht herein
    internal static bool IstWav(byte[] b) {
        if (b.Length < 46 || Encoding.ASCII.GetString(b, 0, 4) != "RIFF" || Encoding.ASCII.GetString(b, 8, 4) != "WAVE" || BitConverter.ToUInt32(b, 4) + 8L > b.Length) return false; int kan = 0, rate = 0, bit = 0; bool fmt = false; for (long p = 12; p + 8 <= b.Length; ) { int q = (int)p; long n = BitConverter.ToUInt32(b, q + 4); if (p + 8 + n > b.Length) return false; var w = Encoding.ASCII.GetString(b, q, 4);
            if (w == "fmt ") { if (fmt || n < 16) return false; fmt = true; int art = BitConverter.ToUInt16(b, q + 8); kan = BitConverter.ToUInt16(b, q + 10); rate = BitConverter.ToInt32(b, q + 12); bit = BitConverter.ToUInt16(b, q + 22); if (art != 1 && !(art == 3 && bit == 32) || kan < 1 || kan > 2 || rate < 8000 || rate > 96000 || bit != 16 && bit != 24 && bit != 32) return false; } else if (w == "data") return fmt && n >= kan * bit / 8 * (rate / 50); p += 8 + n + (n & 1); } return false; }
    // Höchstens ein Fach davor. Kein Weg nach draußen und nichts, was Windows anders versteht
    static string Sauber(string n) { var t = n.Split('/'); if (t.Length > 2 || n.Length > 100) return ""; for (int i = 0; i < t.Length; i++) { t[i] = EigeneKlaenge.Sauber(t[i]); if (t[i] == "" || t[i].Any(char.IsControl) || Regex.IsMatch(t[i], @"^(con|prn|aux|nul|com\d|lpt\d)$", RegexOptions.IgnoreCase)) return ""; } return string.Join("/", t); }

    class Klangstueck { public string Name, Summe, Ursprung; public byte[] B; }
    // Prüft alles, bevor etwas auf die Platte kommt, legt die Aufnahmen zu den eigenen Klängen und gibt den Song für Studio.Lies zurück. Heißt dort schon etwas anderes so, bekommt die neue eine Zahl dahinter. Wirft, wenn die Datei kaputt ist
    public static string Oeffne(string text, List<string> neu = null) {
        if (!Hat(text)) return text; if (text.Length > HoechstText) throw new Exception(Spr.T("Die Datei ist zu groß.")); var l = new List<Klangstueck>(); try {
            StringBuilder t = null; int soll = 0; long alle = 0; Klangstueck k = null; Action zu = () => { if (k == null) return; k.B = Convert.FromBase64String(t.ToString()); if (k.B.Length != soll || Summe(k.B) != k.Summe || !IstWav(k.B)) throw new FormatException(); l.Add(k); k = null; };
            foreach (var roh in text.Split('\n')) { if (!roh.StartsWith("klangdat", StringComparison.Ordinal)) continue; var x = roh.TrimEnd('\r').Split('|'); if (x[0] == "klangdatei") { zu(); if (x.Length < 5 || l.Count >= HoechstZahl || Sauber(x[1]) != x[1] || !int.TryParse(x[2], NumberStyles.None, CultureInfo.InvariantCulture, out soll) || soll > HoechstDatei || (alle += soll) > HoechstAlle || l.Any(y => string.Equals(y.Name, x[1], StringComparison.OrdinalIgnoreCase))) throw new FormatException(); k = new Klangstueck { Name = x[1], Summe = x[3], Ursprung = x[4] }; t = new StringBuilder(); }
                else if (x[0] == "klangdaten") { if (k == null || x.Length != 2 || t.Length + x[1].Length > soll / 3 * 4 + 8) throw new FormatException(); t.Append(x[1]); } } zu(); } catch (FormatException) { throw new Exception(Spr.T("Die Datei ist beschädigt.")); }
        var um = new Dictionary<string, string>(); foreach (var k in l) { var n = k.Name; for (int i = 2; ; i++) { var f = EigeneKlaenge.Datei(n); if (!File.Exists(f)) { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, k.B); if (neu != null) neu.Add(n); break; } var s = Summe(File.ReadAllBytes(f)); if (s == k.Summe || s == k.Ursprung) break; n = k.Name + " " + i; } if (n != k.Name) um[k.Name] = n; }
        var song = Ohne(text); if (um.Count == 0) return song; return string.Join("\n", song.Split('\n').Select(z => { z = SynthWerk.Umbenannt(z, um); if (!z.StartsWith("muster|", StringComparison.Ordinal) && !z.StartsWith("spur|", StringComparison.Ordinal) && !z.StartsWith("fein|", StringComparison.Ordinal)) return z; foreach (var m in Stellen(z).Reverse()) { var g = m.Groups[1]; string v, roh = Roh(g.Value); if (um.TryGetValue(roh, out v)) z = z.Substring(0, g.Index) + v + g.Value.Substring(roh.Length) + z.Substring(g.Index + g.Length); } return z; }).ToArray()); }
}
}
