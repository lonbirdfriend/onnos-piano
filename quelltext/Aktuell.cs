// Neue Fassungen: Einmal am Tag nachsehen, im Hintergrund laden, beim Beenden einspielen. Ohne Eintrag in daten/update.txt passiert nichts.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Klavier {
// Wie das Programm heißt und wem es gehört, steht in daten/name.txt. Fehlt die Datei, gehört es Onno.
static class Person {
    static readonly Dictionary<string, string> w = Lies(); static Dictionary<string, string> Lies() { var d = new Dictionary<string, string>(); try { foreach (var z in File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "daten", "name.txt"), Encoding.UTF8)) { int i = z.IndexOf('='); if (i > 0) d[z.Substring(0, i).Trim()] = z.Substring(i + 1).Trim(); } } catch (IOException) { } return d; }
    static string Hole(string k, string sonst) { string v; return w.TryGetValue(k, out v) && v != "" ? v : sonst; }
    public static string Programm { get { var p = Hole("programm", "Onnos Klavier"); return Spr.En && p == "Onnos Klavier" ? Spr.Roh("Onno’s Piano") : p; } } public static string Wer { get { return Hole("person", ""); } } public static string Ordner { get { return Regex.Replace(Hole("ordner", "OnnosKlavier"), "[^\\w-]", ""); } }
    public static string Silben { get { return Hole("silben", "On-no"); } } // der Name im Geburtstagslied
    public static string Anrede(string t) { var n = Profile.Jetzt.Name != "" ? Profile.Jetzt.Name : Wer; return t.Replace("{name}", n == "" ? "" : " " + n); } }

static class Aktuell {
    public const string Paket = "aktualisierung.zip"; const long Hoechstens = 300L * 1024 * 1024;
    static string Ablage { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Person.Ordner, "neu"); } }
    public static string Bereit; // Ordner mit der geprüften neuen Fassung
    static Dictionary<string, string> Wahl() { var d = new Dictionary<string, string>(); if (Klavier.Fest.Store) return d; try { foreach (var z in File.ReadAllLines("daten/update.txt", Encoding.UTF8)) { int i = z.IndexOf('='); if (i > 0 && !z.StartsWith("#")) d[z.Substring(0, i).Trim()] = z.Substring(i + 1).Trim(); } } catch (IOException) { } return d; }
    public static string Fassung { get { try { return File.ReadAllText("daten/fassung.txt", Encoding.UTF8).Trim(); } catch (IOException) { return "0"; } } }
    public static bool Neuer(string a, string b) { Func<string, int[]> z = s => { var m = Regex.Match(s ?? "", "\\d+(\\.\\d+){0,3}"); return m.Success ? m.Value.Split('.').Select(int.Parse).Concat(new[] { 0, 0, 0 }).Take(4).ToArray() : new[] { 0, 0, 0, 0 }; }; var x = z(a); var y = z(b); for (int i = 0; i < 4; i++) if (x[i] != y[i]) return x[i] > y[i]; return false; }
    // Nur Pakete mit gültiger Unterschrift. Der geheime Schlüssel liegt allein bei GitHub, der öffentliche in update.txt.
    public static bool Echt(byte[] daten, byte[] unterschrift, string schluessel) { try { var t = schluessel.Split(','); using (var r = new RSACryptoServiceProvider()) { r.PersistKeyInCsp = false; r.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(t[0]), Exponent = Convert.FromBase64String(t[1]) }); return r.KeySize >= 2048 && r.VerifyData(daten, "SHA256", unterschrift); } } catch (Exception) { return false; } }
    static byte[] Hole(string url) {
        var u = new Uri(url); if (u.Scheme != "https") throw new WebException("nur https"); var q = (HttpWebRequest)WebRequest.Create(u); q.UserAgent = "Klavier"; q.Timeout = 15000; q.ReadWriteTimeout = 30000; using (var a = q.GetResponse()) { if (a.ResponseUri.Scheme != "https" || a.ContentLength > Hoechstens) throw new WebException("Antwort passt nicht"); using (var s = a.GetResponseStream()) using (var m = new MemoryStream()) { var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > Hoechstens) throw new WebException("zu groß"); } return m.ToArray(); } } }
    public static bool Sucht { get { string o; return Wahl().TryGetValue("quelle", out o) && o != ""; } } // für den Datenschutz-Absatz unter „Für Erwachsene“
    public static void Suche(Action<string> gefunden) {
#if NETZ
        return; // die Webfassung ist immer die neueste
#endif
        if (Stand.Hole("suche:aus") > 0) return; // dort lässt sie sich abschalten
        var w = Wahl(); string ort, schluessel; if (!w.TryGetValue("quelle", out ort) || !w.TryGetValue("schluessel", out schluessel) || !Regex.IsMatch(ort, "^[\\w.-]+/[\\w.-]+$") || schluessel == "") return; string da = Fassung;
        Task.Factory.StartNew(() => { try {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; var j = Encoding.UTF8.GetString(Hole("https://api.github.com/repos/" + ort + "/releases/latest")); var m = Regex.Match(j, "\"tag_name\"\\s*:\\s*\"v?([\\d.]+)\""); if (!m.Success || !Neuer(m.Groups[1].Value, da)) return; string neu = m.Groups[1].Value, wurzel = "https://github.com/" + ort + "/releases/download/v" + neu + "/";
            if (File.Exists(Sperre) && File.ReadAllText(Sperre).Trim() == neu || !Darf()) return; string merk = Path.Combine(Ablage, neu + ".zip"); byte[] paket = null, unterschrift = null; try { paket = File.ReadAllBytes(merk); unterschrift = File.ReadAllBytes(merk + ".sig"); } catch (IOException) { }
            if (paket == null || unterschrift == null || !Echt(paket, unterschrift, schluessel)) { paket = Hole(wurzel + Paket); unterschrift = Hole(wurzel + Paket + ".sig"); if (!Echt(paket, unterschrift, schluessel)) return; Directory.CreateDirectory(Ablage); File.WriteAllBytes(merk, paket); File.WriteAllBytes(merk + ".sig", unterschrift); } string ziel = Path.Combine(Ablage, neu); if (Directory.Exists(ziel)) Directory.Delete(ziel, true); Auspacken(paket, ziel); if (File.ReadAllText(Path.Combine(ziel, "daten", "fassung.txt")).Trim() != neu) return; Bereit = ziel; gefunden(neu);
        } catch (Exception) { } }); } // kein Netz, kein Problem: morgen wieder
    public static void Auspacken(byte[] paket, string ziel) { ziel = Path.GetFullPath(ziel) + Path.DirectorySeparatorChar; using (var z = new ZipArchive(new MemoryStream(paket))) foreach (var e in z.Entries) { if (e.FullName.EndsWith("/")) continue; var f = Path.GetFullPath(Path.Combine(ziel, e.FullName)); if (!f.StartsWith(ziel, StringComparison.OrdinalIgnoreCase)) throw new IOException("Pfad führt hinaus"); Directory.CreateDirectory(Path.GetDirectoryName(f)); using (var a = e.Open()) using (var b = File.Create(f)) a.CopyTo(b); } }
    static string Summe(string f) { using (var s = SHA256.Create()) using (var d = File.OpenRead(f)) return BitConverter.ToString(s.ComputeHash(d)).Replace("-", ""); }
    static Dictionary<string, string> Liste(string ordner) { var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); var f = Path.Combine(ordner, "daten", "dateien.txt"); if (File.Exists(f)) foreach (var z in File.ReadAllLines(f, Encoding.UTF8)) { int i = z.IndexOf('|'); if (i > 0) d[z.Substring(i + 1)] = z.Substring(0, i); } return d; }
    // ---------- Einspielen ----------
    // Was dem Menschen gehört, fasst keine Aktualisierung an, weder beim Ersetzen noch beim Wegräumen
    static bool Eigen(string r) { return new[] { "Lieder/Eigene Songs/", "Eigene Loops/", "Eigene Liedtexte/", "Eigene Klänge/", "Eigene Studio-Songs/", "Eigene Sets/", "extras/", "daten/eigene-" }.Any(x => r.StartsWith(x, StringComparison.OrdinalIgnoreCase)) || new[] { "daten/name.txt", "daten/update.txt", Merkblatt, Sperre }.Contains(r) || r.Contains("..") || r == "LIESMICH.txt" && File.Exists("daten/name.txt"); }
    const string Merkblatt = "daten/einspielen.txt", Sperre = "daten/gesperrt.txt";
    // Ein Ordner darf hier anders heißen als im Paket, zum Beispiel mit einem Namen dahinter
    static string Hin(string r, string hier, string exe) { if (r == "Klavier.exe") return exe; if (r.StartsWith("Lieder/3 Extra/") && Directory.Exists(Path.Combine(hier, "Lieder"))) { var o = Directory.GetDirectories(Path.Combine(hier, "Lieder"), "3 Extra *").FirstOrDefault(); if (o != null) return "Lieder/" + Path.GetFileName(o) + r.Substring(14); } return r; }
    // Das Stück mit dem Namen drin gibt es öffentlich als „Für dich“. Wer die persönliche Fassung hat, braucht es nicht doppelt
    static bool Doppelt(string r, string hier) { if (!r.StartsWith("Lieder/3 Extra") || !r.EndsWith("/Für dich.mid")) return false; var o = Path.Combine(hier, Path.GetDirectoryName(r)); return Directory.Exists(o) && Directory.GetFiles(o, "Für *.mid").Any(x => Path.GetFileName(x) != "Für dich.mid"); }
    // Im Paket gibt es dieses Stück nur als „Für dich“. Trotzdem ist es nicht überflüssig
    static bool Persoenlich(string r) { return r.StartsWith("Lieder/3 Extra ") && Path.GetFileName(r).StartsWith("Für ") && !r.EndsWith("/Für dich.mid"); }
    public static string Allgemein(string titel) { return Person.Wer != "" && titel.StartsWith("Für " + Person.Wer) ? "Für dich" + titel.Substring(4 + Person.Wer.Length) : titel; }
    static void Fest(string f, string text) { using (var s = new FileStream(f, FileMode.Create, FileAccess.Write)) { var b = Encoding.UTF8.GetBytes(text); s.Write(b, 0, b.Length); s.Flush(true); } }
    static void Zaeh(Action a) { for (int n = 0; ; n++) try { a(); return; } catch (IOException) { if (n >= 5) throw; } catch (UnauthorizedAccessException) { if (n >= 5) throw; } finally { if (n > 0) System.Threading.Thread.Sleep(150); } }
    // Erst liegt alles Neue fertig daneben, dann wird nur noch umbenannt. Das Merkblatt weiß, was schon getauscht ist:
    // Geht der Strom weg oder startet die neue Fassung nicht, stellt der nächste Start die alte wieder her.
    public static Action<int> Stolper; // nur für den Selbsttest
    public static bool Einspielen(string neu, string hier, string exe, string fassung = "") {
        var plan = new List<string[]>(); string blatt = Path.Combine(hier, Merkblatt); try {
            var alt = Liste(hier); var jetzt = Liste(neu); var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase); neu = neu.TrimEnd('\\', '/');
            foreach (var q in Directory.GetFiles(neu, "*", SearchOption.AllDirectories)) { string r = Hin(q.Substring(neu.Length + 1).Replace('\\', '/'), hier, exe), z = Path.Combine(hier, r), s; da.Add(r); if (Eigen(r) || Doppelt(r, hier)) continue; bool gibt = File.Exists(z); if (gibt) { var ist = Summe(z); if (ist == Summe(q)) continue; if (r.StartsWith("daten/") && r.EndsWith(".txt") && r != "daten/dateien.txt" && r != "daten/fassung.txt" && alt.TryGetValue(r, out s) && ist != s) File.Copy(z, z + ".meins", true); }
                Directory.CreateDirectory(Path.GetDirectoryName(z)); using (var a = File.OpenRead(q)) using (var b = new FileStream(z + ".neu", FileMode.Create, FileAccess.Write)) { a.CopyTo(b); b.Flush(true); } plan.Add(new[] { gibt ? "E" : "N", r }); }
            foreach (var r in alt.Keys) { var z = Path.Combine(hier, r); if (jetzt.Count > 0 && !da.Contains(r) && !Eigen(r) && !r.StartsWith("klaenge/") /* das Paket enthält nur neue Klänge */ && !Persoenlich(r) && r != "Klavier.exe" && File.Exists(z) && Summe(z) == alt[r]) plan.Add(new[] { "W", r }); }
            if (plan.Count == 0) return true; plan = plan.OrderBy(x => x[1] == exe ? 1 : 0).ToList(); foreach (var p in plan) { var a = Path.Combine(hier, p[1]) + ".alt"; if (File.Exists(a)) Zaeh(() => File.Delete(a)); }
            Fest(blatt, "laeuft|" + fassung + "\n" + string.Join("\n", plan.Select(x => x[0] + "|" + x[1]).ToArray()) + "\n"); int nr = 0;
            foreach (var p in plan) { if (Stolper != null) Stolper(nr++); string z = Path.Combine(hier, p[1]); if (p[0] != "N") Zaeh(() => File.Move(z, z + ".alt")); if (p[0] != "W") Zaeh(() => File.Move(z + ".neu", z)); }
            Fest(blatt, "probe 0|" + fassung + "\n" + string.Join("\n", plan.Select(x => x[0] + "|" + x[1]).ToArray()) + "\n"); return true;
        } catch (Exception) { if (File.Exists(blatt)) Zurueck(hier); else foreach (var p in plan) try { File.Delete(Path.Combine(hier, p[1]) + ".neu"); } catch (Exception) { } return false; } }
    // Stellt nach dem Merkblatt den Zustand von vorher her. Darf beliebig oft laufen.
    static bool Zurueck(string hier) { bool alles = true; string blatt = Path.Combine(hier, Merkblatt); try { foreach (var zeile in File.ReadAllLines(blatt, Encoding.UTF8).Skip(1)) { int i = zeile.IndexOf('|'); if (i < 1) continue; string art = zeile.Substring(0, i), z = Path.Combine(hier, zeile.Substring(i + 1)); try { if (File.Exists(z + ".neu")) { File.Delete(z + ".neu"); if (art == "N") continue; } if (art == "N") { if (File.Exists(z) && File.Exists(z + ".weg")) File.Delete(z + ".weg"); if (File.Exists(z)) Zaeh(() => File.Move(z, z + ".weg")); } else if (File.Exists(z + ".alt")) { if (File.Exists(z)) { if (File.Exists(z + ".weg")) File.Delete(z + ".weg"); Zaeh(() => File.Move(z, z + ".weg")); } Zaeh(() => File.Move(z + ".alt", z)); } } catch (Exception) { alles = false; } } if (alles) File.Delete(blatt); } catch (Exception) { alles = false; } return alles; }
    // Ganz am Anfang jedes Starts. true: Es wurde zurückgestellt, bitte neu starten.
    public static bool BeimStart(string hier) { string blatt = Path.Combine(hier, Merkblatt); if (!File.Exists(blatt)) return false; try { var z = File.ReadAllLines(blatt, Encoding.UTF8); var k = (z.Length > 0 ? z[0] : "").Split('|'); int n; if (k[0].StartsWith("probe ") && int.TryParse(k[0].Substring(6), out n)) { if (n < 2) { z[0] = "probe " + (n + 1) + "|" + (k.Length > 1 ? k[1] : ""); Fest(blatt, string.Join("\n", z) + "\n"); return false; } Fest(Path.Combine(hier, Sperre), k.Length > 1 ? k[1] : ""); z[0] = "laeuft|" + (k.Length > 1 ? k[1] : ""); Fest(blatt, string.Join("\n", z) + "\n"); } else if (k[0] != "laeuft") { File.Delete(blatt); return false; } return Zurueck(hier); } catch (Exception) { return false; } }
    // „Wer spielt?“ kam und wurde ohne Wahl geschlossen: Das war kein Fehlstart und zählt nicht mit
    public static void Ungezaehlt(string hier) { string blatt = Path.Combine(hier, Merkblatt); try { if (!File.Exists(blatt)) return; var z = File.ReadAllLines(blatt, Encoding.UTF8); var k = z[0].Split('|'); int n; if (!k[0].StartsWith("probe ") || !int.TryParse(k[0].Substring(6), out n) || n < 1) return; z[0] = "probe " + (n - 1) + "|" + (k.Length > 1 ? k[1] : ""); Fest(blatt, string.Join("\n", z) + "\n"); } catch (Exception) { } }
    // Die Fassung läuft: Das Alte darf weg, auch was es in ihr nicht mehr gibt. Fehlt sonst irgendwo das Original, bleibt die Sicherung liegen.
    public static void Laeuft(string hier) {
#if NETZ
        return; // hier spielt niemand etwas ein, es gibt nichts wegzuräumen
#endif
        if (Klavier.Fest.Store) return; string blatt = Path.Combine(hier, Merkblatt); try { if (File.Exists(blatt) && File.ReadAllText(blatt, Encoding.UTF8).StartsWith("laeuft")) return; /* der Weg zurück ist noch nicht fertig, der nächste Start versucht es wieder */ var weg = File.Exists(blatt) ? File.ReadAllLines(blatt, Encoding.UTF8).Where(x => x.StartsWith("W|")).Select(x => Path.Combine(hier, x.Substring(2))).ToList() : new List<string>(); File.Delete(blatt); foreach (var z in weg) try { if (!File.Exists(z)) File.Delete(z + ".alt"); } catch (Exception) { } } catch (Exception) { return; } foreach (var o in new[] { ".", "daten", "motor", "klaenge", "Lieder", "quelltext", "lizenzen" }) { var p = Path.Combine(hier, o); if (!Directory.Exists(p)) continue; string[] alle; try { alle = Directory.GetFiles(p, "*.*", o == "." ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories); } catch (Exception) { continue; } foreach (var f in alle) try { if (f.EndsWith(".weg") || f.EndsWith(".neu")) File.Delete(f); else if (f.EndsWith(".alt")) { var z = f.Substring(0, f.Length - 4); if (File.Exists(z)) File.Delete(f); } } catch (Exception) { } } }
    static bool Darf() { try { File.WriteAllText("daten/probe.neu", ""); File.Delete("daten/probe.neu"); return true; } catch (Exception) { return false; } }
    public static void BeimBeenden() { if (Bereit == null) return; using (Doppelstart.Zeichen(Doppelstart.Marke)) if (Einspielen(Bereit, AppDomain.CurrentDomain.BaseDirectory, Path.GetFileName(System.Reflection.Assembly.GetExecutingAssembly().Location), Path.GetFileName(Bereit))) try { Directory.Delete(Ablage, true); } catch (Exception) { } Bereit = null; }
}
}
