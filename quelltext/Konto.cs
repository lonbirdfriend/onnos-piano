#if !NETZ
// Anmelden aus dem Windows-Programm und Spielstand in der Cloud. Eingebunden in OnlineWindows.cs, C# 5, .NET Framework 4, ohne fremde Bibliothek (nur System.Web.Extensions und System.Security, beide in Windows).
//
// ANMELDEN: Das Programm fragt nie nach einem Passwort und zeigt kein eigenes Anmeldefenster.
//   1. Es öffnet einen Horchposten auf 127.0.0.1 (freier Port, von außen nicht erreichbar) und denkt sich ein Geheimnis (Beweis) und einen Zufallswert (Zustand) aus.
//   2. Es öffnet im normalen Browser  https://SEITE/konto/programm?port=…&probe=…&zustand=…  Die Probe ist nur der Abdruck des Geheimnisses.
//   3. Dort sucht man Google, Apple oder Mail aus. Danach schickt der Server den Browser zu  http://127.0.0.1:PORT/fertig?zustand=…&code=…
//   4. Das Programm prüft den Zustand und tauscht den Code zusammen mit dem Geheimnis gegen den Ausweis. Der Code allein nützt niemandem, die Webseite sieht den Ausweis nie.
//   5. Der Ausweis liegt mit DPAPI verschlüsselt in konto.dat: Nur dieses Windows-Konto auf diesem Rechner kann ihn lesen. Auf einem Stick mitgenommen heißt das: neu anmelden, sonst nichts.
//
// EINBINDEN:
//   var konto = new Konto(new KontoEinstellungen { Adresse = "https://….supabase.co", Schluessel = "sb_publishable_…", Seite = "https://…" }, ordnerMitStand);
//   konto.AnmeldenImBrowser(f => Dispatcher.BeginInvoke(…));       f == null: angemeldet, sonst f.Wort. konto.Abbrechen() beendet das Warten
//   konto.Abmelden();  konto.An;  konto.Mail;
//   var ab = new Cloudstand(konto, ordnerMitStand);
//   ab.Gleiche("haupt", aendere);                                   in einem Nebenfaden: nach dem Start, alle paar Minuten, beim Beenden höchstens ein paar Sekunden
// aendere ruft das übergebene f auf dem Faden des Programms mit dem jetzigen Stand auf, übernimmt das Ergebnis (null: nichts zu tun) und sichert es SOFORT mit Standdatei.Sichern.
// Fächer: Der erste Spielstand ist „haupt“, jeder weitere heißt nach seinem Ordner: „2026-12-26 18.22.10“ -> „s-2026-12-26-18-22-10“ (klein, alles außer a-z und 0-9 wird ein Strich). So macht es auch die Webfassung.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Klavier {
class KontoEinstellungen { public string Adresse, Schluessel, Seite; public string Sprache = "de"; public bool Da { get { return !string.IsNullOrEmpty(Adresse) && !string.IsNullOrEmpty(Schluessel) && !string.IsNullOrEmpty(Seite); } } }

// Wort: netz, abgelaufen, anmelden, abgebrochen, link_alt, anderes_konto, zu_gross, zu_viele, nochmal … dieselben wie in texte.js
class KontoFehler : Exception { public readonly string Wort; public bool Ausweis; /* der Server lehnt den Ausweis ausdrücklich ab */ public KontoFehler(string wort, Exception ursache = null) : base(wort, ursache) { Wort = wort; } }

static class Json {
    static JavaScriptSerializer S() { return new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024, RecursionLimit = 40 }; }
    public static object Lies(string t) { try { return S().DeserializeObject(t); } catch (ArgumentException e) { throw new KontoFehler("unlesbar", e); } catch (InvalidOperationException e) { throw new KontoFehler("unlesbar", e); } }
    public static string Schreib(object o) { return S().Serialize(o); }
    public static Dictionary<string, object> Objekt(object o) { return o as Dictionary<string, object>; }
    public static object Hol(object o, string k) { var d = Objekt(o); object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
    public static string Text(object o, string k) { return Hol(o, k) as string; }
    public static long Zahl(object o, string k) { var v = Hol(o, k); long n; return Ganz(v, out n) ? n : 0; }
    public static bool Ganz(object v, out long n) { n = 0; if (v is int) n = (int)v; else if (v is long) n = (long)v; else if (v is decimal && (decimal)v == decimal.Truncate((decimal)v) && Math.Abs((decimal)v) < 9e15m) n = (long)(decimal)v; else if (v is double && (double)v == Math.Truncate((double)v) && Math.Abs((double)v) < 9e15) n = (long)(double)v; else return false; return true; }
}

class Konto {
    readonly KontoEinstellungen e; readonly string datei; readonly object zu = new object(); Ausweis a; TcpListener horcher; int lauf;
    class Ausweis { public string Zugang, Erneuerung, Wer, Mail; public long Bis; }
    static readonly byte[] Wuerze = Encoding.UTF8.GetBytes("Onnos Klavier, Konto 1");

    public Konto(KontoEinstellungen e, string ordner) { this.e = e; datei = Path.Combine(ordner, "konto.dat"); a = Hol(); }
#if PROBE
    readonly Func<string, Dictionary<string, object>, object> nachbau; public Konto(string wer, string mail, string ordner, Func<string, Dictionary<string, object>, object> nachbau) { e = new KontoEinstellungen(); datei = Path.Combine(ordner, "konto.dat"); this.nachbau = nachbau; a = wer == null ? null : new Ausweis { Zugang = "", Erneuerung = "", Wer = wer, Mail = mail }; } // Selbsttest ohne Netz: Ein Nachbau antwortet statt des Servers
#endif
    public bool An { get { return a != null; } } public string Mail { get { var x = a; return x == null ? null : x.Mail; } } public string Wer { get { var x = a; return x == null ? null : x.Wer; } }

    // ---------- Der Ausweis auf der Platte ----------
    Ausweis Hol() {
        try { if (!File.Exists(datei)) return null; var j = Json.Lies(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(datei), Wuerze, DataProtectionScope.CurrentUser))); var x = new Ausweis { Zugang = Json.Text(j, "z"), Erneuerung = Json.Text(j, "e"), Wer = Json.Text(j, "w"), Mail = Json.Text(j, "m"), Bis = Json.Zahl(j, "b") }; return x.Erneuerung == null || x.Wer == null ? null : x; }
        catch (CryptographicException) { return null; } catch (KontoFehler) { return null; } catch (IOException) { return a; } catch (UnauthorizedAccessException) { return a; } }
    void Leg(Ausweis x) {
        a = x; if (x == null) { try { File.Delete(datei); } catch (IOException) { } catch (UnauthorizedAccessException) { } return; }
        var b = ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Schreib(new Dictionary<string, object> { { "z", x.Zugang }, { "e", x.Erneuerung }, { "w", x.Wer }, { "m", x.Mail }, { "b", x.Bis } })), Wuerze, DataProtectionScope.CurrentUser);
        try { Directory.CreateDirectory(Path.GetDirectoryName(datei)); File.WriteAllBytes(datei + ".neu", b); if (File.Exists(datei)) File.Replace(datei + ".neu", datei, null); else File.Move(datei + ".neu", datei); } catch (IOException) { } catch (UnauthorizedAccessException) { } } // geht das nicht, gilt die Anmeldung eben nur bis zum Schließen

    // ---------- Anmelden ----------
    public static string Zufall(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return B64(b); }
    static string B64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    public static string Probe(string beweis) { using (var s = SHA256.Create()) return B64(s.ComputeHash(Encoding.ASCII.GetBytes(beweis))); }

    // fertig kommt genau einmal und aus einem Nebenfaden. oeffne ist nur für die Prüfung da
    public void AnmeldenImBrowser(Action<KontoFehler> fertig, Action<string> oeffne = null, int warteSekunden = 900) {
        Abbrechen(); int ich = lauf; string beweis = Zufall(48), zustand = Zufall(18); TcpListener h; try { h = new TcpListener(IPAddress.Loopback, 0); h.Start(8); } catch (SocketException x) { fertig(new KontoFehler("stoerung", x)); return; }
        horcher = h; int port = ((IPEndPoint)h.LocalEndpoint).Port; int gesagt = 0; Timer uhr = null; Action<KontoFehler> ende = f => { if (Interlocked.Exchange(ref gesagt, 1) != 0) return; if (uhr != null) uhr.Dispose(); try { h.Stop(); } catch (SocketException) { } fertig(f); };
        uhr = new Timer(o => ende(new KontoFehler("abgebrochen")), null, warteSekunden * 1000, Timeout.Infinite);
        // Jede Verbindung bekommt einen eigenen Faden: Browser öffnen gern eine auf Vorrat, die stumm bleibt
        var f0 = new Thread(() => { try { while (true) { var c = h.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(o => Bediene(c, port, zustand, code => { try { Einloesen(code, beweis, ich); ende(null); } catch (KontoFehler x) { ende(x); } catch (Exception x) { ende(new KontoFehler("stoerung", x)); } }, w => ende(new KontoFehler(w)))); } } catch (SocketException) { } catch (InvalidOperationException) { } ende(new KontoFehler("abgebrochen")); }) { IsBackground = true, Name = "Anmelden" }; f0.Start();
        var ziel = e.Seite.TrimEnd('/') + "/konto/programm?port=" + port + "&probe=" + Probe(beweis) + "&zustand=" + zustand; try { if (oeffne != null) oeffne(ziel); else Process.Start(ziel); } catch (Exception x) { ende(new KontoFehler("browser", x)); } }
    public void Abbrechen() { lauf++; var h = horcher; horcher = null; if (h != null) try { h.Stop(); } catch (SocketException) { } }

    void Bediene(TcpClient c, int port, string zustand, Action<string> code, Action<string> fehler) {
        string nimm = null, falsch = null; try { using (c) { c.ReceiveTimeout = c.SendTimeout = 5000; var s = c.GetStream(); var b = new byte[8192]; int n = 0; while (n < b.Length) { int k = s.Read(b, n, b.Length - n); if (k <= 0) break; n += k; if (Encoding.ASCII.GetString(b, 0, n).Contains("\r\n\r\n")) break; }
            var z = Encoding.ASCII.GetString(b, 0, n).Split(new[] { "\r\n" }, StringSplitOptions.None); var m = Regex.Match(z[0], "^GET (/[^ ]*) HTTP/1\\.[01]$"); if (n == 0) return;
            // Der Name im Kopf muss stimmen, sonst hat eine fremde Seite ihren Namen auf diesen Rechner umgebogen
            if (!m.Success || !z.Any(x => string.Equals(x.Trim(), "Host: 127.0.0.1:" + port, StringComparison.OrdinalIgnoreCase))) { Antworte(s, "400 Bad Request", null); return; }
            var weg = m.Groups[1].Value; int i = weg.IndexOf('?'); var p = Fragen(i < 0 ? "" : weg.Substring(i + 1)); if ((i < 0 ? weg : weg.Substring(0, i)) != "/fertig") { Antworte(s, "404 Not Found", null); return; }
            string zu, w; p.TryGetValue("zustand", out zu); if (!Gleich(zu, zustand)) { Antworte(s, "400 Bad Request", null); return; } // nicht von uns: weiter warten
            if (p.TryGetValue("code", out w) && w.Length > 0 && w.Length < 500) { nimm = w; Antworte(s, "200 OK", e.Sprache == "en" ? "Done. You can go back to the app." : "Fertig. Du kannst zurück ins Programm."); }
            else { p.TryGetValue("error_code", out w); string er; p.TryGetValue("error", out er); falsch = w == "otp_expired" ? "link_alt" : er == "access_denied" ? "abgebrochen" : "anmelden_ging_nicht"; Antworte(s, "200 OK", e.Sprache == "en" ? "That did not work. Please try again in the app." : "Das ging nicht. Versuch es im Programm noch einmal."); } } }
        catch (IOException) { } catch (SocketException) { } catch (ObjectDisposedException) { } if (nimm != null) code(nimm); else if (falsch != null) fehler(falsch); }
    static bool Gleich(string a, string b) { if (a == null || a.Length != b.Length) return false; int d = 0; for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i]; return d == 0; }
    static Dictionary<string, string> Fragen(string t) { var d = new Dictionary<string, string>(); foreach (var x in t.Split('&')) { int i = x.IndexOf('='); if (i > 0) d[x.Substring(0, i)] = Uri.UnescapeDataString(x.Substring(i + 1).Replace('+', ' ')); } return d; }
    // Die Seite räumt den Code gleich aus Adresszeile und Verlauf
    static void Antworte(Stream s, string art, string text) {
        var t = text == null ? "" : "<!doctype html><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Onnos Klavier</title><script>history.replaceState(null,'','/')</script><style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#0B1420;color:#F3F6F8;font:600 22px system-ui,sans-serif;text-align:center}p{padding:24px}</style><p>" + WebUtility.HtmlEncode(text) + "</p>";
        var b = Encoding.UTF8.GetBytes(t); var k = Encoding.ASCII.GetBytes("HTTP/1.1 " + art + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; frame-ancestors 'none'\r\nConnection: close\r\n\r\n"); s.Write(k, 0, k.Length); s.Write(b, 0, b.Length); s.Flush(); }

    void Einloesen(string code, string beweis, int ich) { var x = Neu(Sende("/auth/v1/token?grant_type=pkce", new Dictionary<string, object> { { "auth_code", code }, { "code_verifier", beweis } }, null)); lock (zu) { if (ich != lauf) throw new KontoFehler("abgebrochen"); Leg(x); } }
    static Ausweis Neu(object j) { var u = Json.Hol(j, "user"); var x = new Ausweis { Zugang = Json.Text(j, "access_token"), Erneuerung = Json.Text(j, "refresh_token"), Wer = Json.Text(u, "id"), Mail = Json.Text(u, "email") ?? "", Bis = Jetzt() + Math.Max(60, Json.Zahl(j, "expires_in")) }; if (x.Zugang == null || x.Erneuerung == null || x.Wer == null) throw new KontoFehler("anmelden_ging_nicht"); return x; }
    static long Jetzt() { return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds; }
    public void Abmelden() { Ausweis x; lock (zu) { x = a; Leg(null); }
#if PROBE
        if (nachbau != null) return;
#endif
        if (x != null) try { Sende("/auth/v1/logout?scope=local", new Dictionary<string, object>(), x.Zugang); } catch (KontoFehler) { } } // ohne Netz läuft er von selbst ab

    // ---------- Aufrufe ----------
    // Zwei offene Programme dürfen nicht zugleich erneuern: Der Server hielte den zweiten Versuch für einen gestohlenen Ausweis
    Ausweis Gueltig(string alt) {
        lock (zu) { if (a == null) throw new KontoFehler("anmelden"); if (alt == null && a.Bis - Jetzt() > 60 || alt != null && a.Zugang != alt) return a;
            using (var m = new Mutex(false, "Local\\OnnosKlavierKonto")) { bool mein = false; try { try { mein = m.WaitOne(15000); } catch (AbandonedMutexException) { mein = true; }
                var da = Hol(); if (da != null && da.Wer == a.Wer && da.Zugang != a.Zugang && da.Bis - Jetzt() > 60) return a = da;
                try { var x = Neu(Sende("/auth/v1/token?grant_type=refresh_token", new Dictionary<string, object> { { "refresh_token", (da != null && da.Wer == a.Wer ? da : a).Erneuerung } }, null)); Leg(x); return x; }
                catch (KontoFehler f) { if (f.Wort == "zu_viele") throw; if (!f.Ausweis) throw new KontoFehler("netz", f); /* Sperrseite, Hotelnetz oder ein angehaltenes Projekt: angemeldet bleiben */ Leg(null); throw new KontoFehler("abgelaufen", f); } } finally { if (mein) m.ReleaseMutex(); } } } }
    // Eine der Funktionen aus netz/supabase/migrationen. Nie auf dem Faden der Oberfläche
    public object Ruf(string name, Dictionary<string, object> angaben) {
#if PROBE
        if (nachbau != null) { if (a == null) throw new KontoFehler("anmelden"); return nachbau(name, angaben); }
#endif
        var x = Gueltig(null); try { return Sende("/rest/v1/rpc/" + name, angaben, x.Zugang); } catch (KontoFehler f) { if (f.Wort != "anmelden") throw; return Sende("/rest/v1/rpc/" + name, angaben, Gueltig(x.Zugang).Zugang); } }

    // Ohne Ausweis: nur, was die Datenbank jedem erlaubt
    public object RufOhne(string name, Dictionary<string, object> angaben) {
#if PROBE
        if (nachbau != null) return nachbau(name, angaben);
#endif
        return Sende("/rest/v1/rpc/" + name, angaben, null); }

    object Sende(string pfad, Dictionary<string, object> inhalt, string zugang) {
        var ziel = new Uri(e.Adresse.TrimEnd('/') + pfad); if (ziel.Scheme != "https" && !ziel.IsLoopback) throw new KontoFehler("stoerung"); int art; string t; Netz.Hole(ziel, Json.Schreib(inhalt), new Dictionary<string, string> { { "apikey", e.Schluessel }, { "Authorization", zugang == null ? null : "Bearer " + zugang } }, 20000, out art, out t);
        object j = null; if (t != "") try { j = Json.Lies(t); } catch (KontoFehler) { if (art < 300) throw new KontoFehler("netz"); } if (art >= 200 && art < 300) return j; if (art >= 500 || art == 408 || art < 200 || art < 400) throw new KontoFehler("netz");
        string wort = Json.Text(j, "message"), er = Json.Text(j, "error_code"); if (Json.Text(j, "code") == "P0001" && wort != null && Regex.IsMatch(wort, "^[a-z_]{3,40}$")) throw new KontoFehler(wort); if (art == 429) throw new KontoFehler("zu_viele");
        if (pfad.StartsWith("/rest/") && Json.Text(j, "code") == "PGRST202") throw new KontoFehler("fehlt"); /* diese Funktion kennt der Server noch nicht */ if (pfad.StartsWith("/rest/")) throw new KontoFehler(art == 401 || art == 403 ? "anmelden" : "stoerung"); throw new KontoFehler(er == "flow_state_not_found" || er == "flow_state_expired" ? "link_alt" : er == "user_banned" ? "gesperrt" : "anmelden_ging_nicht") { Ausweis = er != null && Regex.IsMatch(er, "^(refresh_token_not_found|refresh_token_already_used|session_not_found|session_expired|user_not_found|user_banned)$") }; }
}

// Eine JSON-Anfrage mit dem, was Windows mitbringt. Wirft „netz“, wenn niemand antwortet; eine Antwort mit Fehlernummer ist keine Ausnahme
static class Netz {
    public static void Hole(Uri ziel, string inhalt, Dictionary<string, string> kopf, int frist, out int art, out string antwort, int hoechstens = 6 * 1024 * 1024) {
        try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch (NotSupportedException) { } ServicePointManager.Expect100Continue = false; // 3072 ist TLS 1.2, in .NET 4 hat es noch keinen Namen
        var b = new UTF8Encoding(false).GetBytes(inhalt); try {
            var r = (HttpWebRequest)WebRequest.Create(ziel); r.Method = "POST"; r.ContentType = "application/json"; r.Timeout = r.ReadWriteTimeout = frist; r.AllowAutoRedirect = false; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; r.UserAgent = "OnnosKlavier"; if (ziel.IsLoopback) r.Proxy = null; foreach (var k in kopf) if (k.Value != null) r.Headers[k.Key] = k.Value;
            using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length); HttpWebResponse w; try { w = (HttpWebResponse)r.GetResponse(); } catch (WebException x) { w = x.Response as HttpWebResponse; if (w == null) throw new KontoFehler("netz", x); }
            using (w) using (var s = w.GetResponseStream()) using (var m = new MemoryStream()) { var p = new byte[16384]; int n; while ((n = s.Read(p, 0, p.Length)) > 0) { m.Write(p, 0, n); if (m.Length > hoechstens) throw new KontoFehler("netz"); } art = (int)w.StatusCode; antwort = Encoding.UTF8.GetString(m.ToArray()); }
        } catch (WebException x) { throw new KontoFehler("netz", x); } catch (IOException x) { throw new KontoFehler("netz", x); } }
}

// Dasselbe Standpaket wie in zusammen.js
class Standpaket {
    public int Epoche; public long Geaendert; public Dictionary<string, int> Stand = new Dictionary<string, int>(); public string Name; public int Farbe; public string Hut = ""; // Name null: kein Profil
    public Dictionary<string, string> Dateien = new Dictionary<string, string>(); public List<string> Ausgelassen = new List<string>(), Kette = new List<string>(); // Dateien: „Eigene Studio-Songs/x.song“, „Eigene Loops/x.loop“ und „Eigene Sets/x.set“
    public bool Sets = true; // Kennt dieses Paket „Eigene Sets“? Fassungen vor dem DJ-Set lassen sie beim Sichern weg, das heißt dann nicht „gelöscht“
    public Standpaket Kopie() { return new Standpaket { Epoche = Epoche, Geaendert = Geaendert, Stand = new Dictionary<string, int>(Stand), Name = Name, Farbe = Farbe, Hut = Hut, Dateien = new Dictionary<string, string>(Dateien), Ausgelassen = new List<string>(Ausgelassen), Kette = new List<string>(Kette), Sets = Sets }; }

    // Aus dem Netz darf nur in diese drei Ordner geschrieben werden, und nur diese Sorten. Was Windows sonst noch besonders behandelt (CON, NUL …), fällt auch weg
    static readonly Regex pfad = new Regex("^Eigene (Studio-Songs/[^/\\\\:*?\"<>|\\x00-\\x1f]+\\.song|Loops/[^/\\\\:*?\"<>|\\x00-\\x1f]+\\.loop|Sets/[^/\\\\:*?\"<>|\\x00-\\x1f]+\\.set)\\z"), schief = new Regex("/[. ]|[. ]\\.(song|loop|set)\\z"), geraet = new Regex("/(con|prn|aux|nul|com\\d|lpt\\d)(\\.|\\z)", RegexOptions.IgnoreCase);
    public static bool GuterPfad(string p) { return p != null && p.Length < 160 && pfad.IsMatch(p) && !schief.IsMatch(p) && !geraet.IsMatch(p); }

    public static Standpaket Lies(object j) {
        var st = Json.Objekt(Json.Hol(j, "stand")); if (st == null || Json.Zahl(j, "format") != 1) throw new KontoFehler("unlesbar"); var r = new Standpaket { Epoche = (int)Math.Max(0, Math.Min(int.MaxValue - 1, Json.Zahl(j, "epoche"))), Geaendert = Json.Zahl(j, "geaendert"), Sets = Json.Zahl(j, "sets") == 1 };
        foreach (var x in st) { long n; if (x.Key != "" && x.Key.IndexOfAny(new[] { '\r', '\n' }) < 0 && Json.Ganz(x.Value, out n) && Math.Abs(n) <= int.MaxValue) r.Stand[x.Key] = (int)n; }
        var p = Json.Objekt(Json.Hol(j, "profil")); if (p != null) { r.Name = Kurz(Json.Text(p, "name"), 16); r.Farbe = (int)Json.Zahl(p, "farbe"); r.Hut = Kurz(Json.Text(p, "hut"), 40); }
        var d = Json.Objekt(Json.Hol(j, "dateien")); if (d != null) foreach (var x in d) if (GuterPfad(x.Key) && x.Value is string) r.Dateien[x.Key] = (string)x.Value;
        r.Ausgelassen = Liste(Json.Hol(j, "ausgelassen")).Where(GuterPfad).ToList(); r.Kette = Letzte(Liste(Json.Hol(j, "kette")).Where(x => x.Length < 40)); return r; }
    static string Kurz(string t, int n) { t = t ?? ""; return t.Length > n ? t.Substring(0, n) : t; } static IEnumerable<string> Liste(object o) { var l = o as IEnumerable; return l == null || o is string ? new string[0] : l.OfType<string>(); }
    public static List<string> Letzte(IEnumerable<string> l) { var a = l.Distinct().ToList(); return a.Count > 12 ? a.GetRange(a.Count - 12, 12) : a; }
    public Dictionary<string, object> Feld() { return new Dictionary<string, object> { { "format", 1 }, { "epoche", Epoche }, { "geaendert", Geaendert }, { "stand", Stand }, { "profil", Name == null ? null : new Dictionary<string, object> { { "name", Name }, { "farbe", Farbe }, { "hut", Hut ?? "" } } }, { "dateien", Dateien }, { "ausgelassen", Ausgelassen }, { "kette", Kette }, { "sets", Sets ? 1 : 0 } }; }
    public string Text() { return Json.Schreib(Feld()); }
    string Wer { get { return Name == null ? null : Name + "\n" + Farbe + "\n" + Hut; } }
    public static bool GleichesProfil(Standpaket a, Standpaket b) { return (a == null ? null : a.Wer) == (b == null ? null : b.Wer); }
    public static bool Gleich(Standpaket a, Standpaket b) { return a != null && b != null && a.Epoche == b.Epoche && GleichesProfil(a, b) && Wie(a.Stand, b.Stand) && Wie(a.Dateien, b.Dateien) && a.Ausgelassen.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(b.Ausgelassen.OrderBy(x => x, StringComparer.Ordinal)); }
    static bool Wie<T>(Dictionary<string, T> a, Dictionary<string, T> b) { T v; return a.Count == b.Count && a.All(x => b.TryGetValue(x.Key, out v) && Equals(v, x.Value)); }
}

// Aus zwei Spielständen einen machen. Die Regeln stehen in zusammen.js und werden mit denselben Fällen geprüft (pruefung/faelle.json). Wer hier etwas ändert, ändert es dort auch
static class Zusammen {
    static readonly HashSet<string> summe = new HashSet<string> { "muenzen", "muenzen:alle", "kredit" }, hoch = new HashSet<string> { "anfang", "anfang:pos", "willkommen", "onno:da", "rechtsklick", "startgeld", "postgeld", "studio", "zimmer", "gesagt", "kiste" }, geraet = new HashSet<string> { "suche:aus", "gesucht", "grafik", "grafiktag", "spartitel" };
    static readonly string[] hochs = { "song:", "lektion:", "tr:", "rekord:", "best:", "tag:", "hutda:", "geheim:", "tour:", "hab:", "herz:", "gesagt:", "zuletzt:" }, fortschritt = { "song:", "lektion:", "tr:", "rekord:", "best:", "tag:", "hab:", "hutda:" };
    static readonly Regex an = new Regex("^(an:[^:]+):"), ding = new Regex("^(?:moebel|ort|ebene|gross|regung):(.+)$");
    static bool Faengt(string k, params string[] l) { return l.Any(x => k.StartsWith(x, StringComparison.Ordinal)); }
    public static bool NurGeraet(string k) { return geraet.Contains(k) || Faengt(k, "geraet:", "spielzeit:"); }
    static string Gruppe(string k) { var m = an.Match(k); if (m.Success) return m.Groups[1].Value; m = ding.Match(k); return m.Success ? "ding:" + m.Groups[1].Value : k; }
    static int W(Dictionary<string, int> d, string k, int sonst) { int v; return d.TryGetValue(k, out v) ? v : sonst; } static string D(Dictionary<string, string> d, string k) { string v; return d.TryGetValue(k, out v) ? v : null; }
    static bool Spaeter(Dictionary<string, int> a, Dictionary<string, int> b) { int n = 0; foreach (var x in b) { if (x.Value <= 0 || !Faengt(x.Key, fortschritt)) continue; if (W(a, x.Key, 0) < x.Value) return false; n++; } return n > 0 || W(b, "muenzen", 0) <= 0; }

    static bool IstSet(string k) { return k.EndsWith(".set", StringComparison.Ordinal); }
    public static Standpaket Fuehre(Standpaket basis, Standpaket hier, Standpaket dort) {
        var kette = Standpaket.Letzte(dort.Kette.Concat(hier.Kette)); if (hier.Epoche != dort.Epoche) { bool h = hier.Epoche > dort.Epoche; var g = (h ? hier : dort).Kopie(); g.Kette = kette; if (!g.Sets) foreach (var x in (h ? dort : hier).Dateien) if (IstSet(x.Key)) g.Dateien[x.Key] = x.Value; g.Sets = true; return g; } if (basis != null && basis.Epoche != hier.Epoche) basis = null;
        var b = basis == null ? new Dictionary<string, int>() : basis.Stand; Dictionary<string, int> a = hier.Stand, c = dort.Stand; bool neuer = hier.Geaendert >= dort.Geaendert; var r = new Standpaket { Epoche = hier.Epoche, Geaendert = Math.Max(hier.Geaendert, dort.Geaendert), Kette = kette };
        int einer = basis != null ? 0 : Spaeter(a, c) ? 1 : Spaeter(c, a) ? 2 : 0; var gruppen = new Dictionary<string, List<string>>();
        bool geldDort = basis == null && summe.Any(c.ContainsKey); // ein vorhandenes Konto behält seine Kluntjes, nur ein neues übernimmt die von hier
        foreach (var k in b.Keys.Concat(c.Keys).Concat(a.Keys).Distinct()) {
            if (geldDort && summe.Contains(k)) { if (c.ContainsKey(k)) r.Stand[k] = c[k]; continue; } bool mehr = Faengt(k, fortschritt); // Fortschritt wird nie weniger, nur „von vorn“
            int vb = W(b, k, 0), va = W(a, k, vb), vc = W(c, k, vb); bool s = summe.Contains(k) || Faengt(k, "zeit:"); if (!s && !hoch.Contains(k) && !Faengt(k, hochs)) { var n = Gruppe(k); List<string> l; if (!gruppen.TryGetValue(n, out l)) gruppen[n] = l = new List<string>(); l.Add(k); continue; }
            long v = s ? Math.Max(0, einer == 1 ? va : einer == 2 ? vc : (long)va + vc - vb) : !mehr && basis != null && va == vb ? vc : !mehr && basis != null && vc == vb ? va : Math.Max(va, vc); r.Stand[k] = (int)Math.Min(int.MaxValue, v); }
        foreach (var l in gruppen.Values) { bool ha = l.Any(k => W(a, k, W(b, k, 0)) != W(b, k, 0)), hc = l.Any(k => W(c, k, W(b, k, 0)) != W(b, k, 0)), nimmA = ha && hc || basis == null ? l.All(k => !a.ContainsKey(k)) ? false : l.All(k => !c.ContainsKey(k)) || neuer : ha; foreach (var k in l) r.Stand[k] = W(nimmA ? a : c, k, W(b, k, 0)); }
        var p = Standpaket.GleichesProfil(hier, dort) || Standpaket.GleichesProfil(dort, basis) || dort.Name == null ? hier : Standpaket.GleichesProfil(hier, basis) || hier.Name == null ? dort : neuer ? hier : dort; r.Name = p.Name; r.Farbe = p.Farbe; r.Hut = p.Hut;

        Dictionary<string, string> db = basis == null ? new Dictionary<string, string>() : basis.Dateien, da = hier.Dateien, dc = dort.Dateien;
        foreach (var k in dc.Keys.Concat(da.Keys).Distinct()) { string x = D(da, k), y = D(dc, k), z = D(db, k), v;
            if (x == y) v = x; else if (x == null) v = z != null && y == z && !hier.Ausgelassen.Contains(k) && (hier.Sets || !IstSet(k)) ? null : y; else if (y == null) v = z != null && x == z && !dort.Ausgelassen.Contains(k) && (dort.Sets || !IstSet(k)) ? null : x; else if (x == z) v = y; else if (y == z) v = x;
            else { v = neuer ? x : y; var alt = neuer ? y : x; if (!k.EndsWith("/Zuletzt.song", StringComparison.Ordinal) && !k.EndsWith("/Zuletzt.set", StringComparison.Ordinal)) { int i = k.LastIndexOf('.'), n = 2; string name, da2; do { name = k.Substring(0, i) + " " + n++ + k.Substring(i); da2 = D(r.Dateien, name) ?? D(da, name) ?? D(dc, name); } while (da2 != null && da2 != alt); r.Dateien[name] = alt; } }
            if (v != null) r.Dateien[k] = v; }
        r.Ausgelassen = hier.Ausgelassen.Concat(dort.Ausgelassen).Where(k => !r.Dateien.ContainsKey(k)).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToList(); return r; }
}

// Der Abgleich. Neben dem Stand liegt je Fach eine Datei „cloud-haupt.json“: was dieses Gerät und die Cloud zuletzt gemeinsam hatten
class Cloudstand {
    const int Hoechstens = 1000000; const string Marke = "geraet:cloud"; // steht im Spielstand selbst: So ist nach einem Stromausfall klar, ob das Zusammengeführte schon drinsteht
    readonly Konto konto; readonly string ordner; readonly object zu = new object(); public Cloudstand(Konto konto, string ordner) { this.konto = konto; this.ordner = ordner; }
    class Merker { public string Wer; public int Fassung, Nr; public Standpaket Basis, Offen; public string OffenMarke; public Merker Plan; }

    string Datei(string fach) { return Path.Combine(ordner, "cloud-" + fach + ".json"); }
    static Dictionary<string, object> Feld(Merker m) { return m == null ? null : new Dictionary<string, object> { { "wer", m.Wer }, { "fassung", m.Fassung }, { "nr", m.Nr }, { "basis", m.Basis == null ? null : m.Basis.Feld() }, { "offen", m.Offen == null ? null : m.Offen.Feld() }, { "marke", m.OffenMarke }, { "plan", Feld(m.Plan) } }; }
    static Merker Aus(object j) { return Json.Objekt(j) == null ? null : new Merker { Wer = Json.Text(j, "wer"), Fassung = (int)Json.Zahl(j, "fassung"), Nr = (int)Json.Zahl(j, "nr"), Basis = P(Json.Hol(j, "basis")), Offen = P(Json.Hol(j, "offen")), OffenMarke = Json.Text(j, "marke"), Plan = Aus(Json.Hol(j, "plan")) }; }
    static Standpaket P(object j) { return Json.Objekt(j) == null ? null : Standpaket.Lies(j); }
    Merker Lies(string fach) { foreach (var f in new[] { Datei(fach), Datei(fach) + ".bak" }) try { if (File.Exists(f)) { var m = Aus(Json.Lies(File.ReadAllText(f, Encoding.UTF8))); if (m != null) return m; } } catch (KontoFehler) { } return null; }
    void Leg(string fach, Merker m) { var f = Datei(fach); var b = new UTF8Encoding(false).GetBytes(Json.Schreib(Feld(m))); Directory.CreateDirectory(ordner); using (var s = new FileStream(f + ".neu", FileMode.Create, FileAccess.Write)) { s.Write(b, 0, b.Length); s.Flush(true); } if (File.Exists(f)) File.Replace(f + ".neu", f, f + ".bak"); else File.Move(f + ".neu", f); }

    static Standpaket Ohne(Standpaket p) { var r = p.Kopie(); foreach (var k in r.Stand.Keys.Where(Zusammen.NurGeraet).ToList()) r.Stand.Remove(k); return r; }
    static Standpaket Mit(Standpaket neu, Standpaket geraet) { var r = neu.Kopie(); foreach (var x in geraet.Stand) if (Zusammen.NurGeraet(x.Key)) r.Stand[x.Key] = x.Value; return r; }
    static int Bytes(string t) { return Encoding.UTF8.GetByteCount(t); }
    // Zu viel für die Cloud: Der Spielstand geht immer mit, die größten Songs bleiben hier und gelten nirgends als gelöscht
    static Standpaket Passend(Standpaket p) { var r = p.Kopie(); foreach (var k in p.Dateien.OrderByDescending(x => x.Value.Length).Select(x => x.Key)) { if (Bytes(r.Text()) <= Hoechstens - 2000) return r; r.Dateien.Remove(k); r.Ausgelassen.Add(k); } if (Bytes(r.Text()) <= Hoechstens - 2000) return r; throw new KontoFehler("zu_gross"); }
    static bool Leer(Standpaket p) { return p.Stand.Count == 0 && p.Dateien.Count == 0 && p.Epoche == 0; }

    // Gehört der Stand auf diesem Rechner zu einem anderen Konto (Geschwister)? Dann wirft Gleiche „anderes_konto“, statt zwei Leute zu vermischen.
    // Das Programm fragt dann: einen neuen Spieler anlegen (Spielstaende) oder diesen Stand wirklich mitnehmen (Uebergib)
    // Was der Merkzettel weiß, ohne das Netz zu fragen. Kennt: Dieses Fach lag hier schon einmal, fehlt es jetzt, wurde es hier gelöscht
    public int Fassung(string fach) { var m = Lies(fach); return m == null || m.Plan != null ? 0 : m.Fassung; } public bool Kennt(string fach) { var m = Lies(fach); return m != null && m.Basis != null; }
    public string Zuletzt(string fach, string datei) { var m = Lies(fach); string t; return m != null && m.Basis != null && m.Basis.Dateien.TryGetValue(datei, out t) ? t : null; }
    // Der Spielstand ist älter als der Merkzettel (aus einer Sicherung geholt, neu angefangen, Datei verloren): Was darin fehlt, hat niemand gelöscht. Dann hilft Uebergib, und beide Seiten zählen voll
    public bool Verrutscht(string fach, int marke, bool leer) { var m = Lies(fach); return m != null && (marke < m.Nr || leer && m.Basis != null); }
    public bool Fremd(string fach) { var m = Lies(fach); return m != null && m.Wer != null && m.Wer != konto.Wer; }
    public void Uebergib(string fach) { lock (zu) Leg(fach, new Merker { Wer = konto.Wer, Nr = (Lies(fach) ?? new Merker()).Nr }); }
    // „Von vorn“ im Programm: Standpaket.Epoche um eins erhöhen, sonst käme der alte Fortschritt aus der Cloud zurück. Epoche gehört deshalb zum gespeicherten Stand, zum Beispiel als Eintrag „geraet:epoche“

    public void Gleiche(string fach, Action<Func<Standpaket, Standpaket>> aendere) {
        if (!Regex.IsMatch(fach, "^[a-z0-9-]{1,40}$")) throw new KontoFehler("unlesbar"); if (!konto.An) throw new KontoFehler("anmelden"); if (Fremd(fach)) throw new KontoFehler("anderes_konto");
        lock (zu) { var m = Lies(fach) ?? new Merker { Wer = konto.Wer }; m.Wer = konto.Wer; Standpaket hier = null; bool plan = false; int stehtDrin = 0;
            aendere(p => { int nr; p.Stand.TryGetValue(Marke, out nr); stehtDrin = nr; plan = m.Plan != null && nr == m.Plan.Nr; hier = Ohne(p); return null; }); if (plan) { m = m.Plan; m.Wer = konto.Wer; Leg(fach, m); } else m.Plan = null; m.Nr = Math.Max(m.Nr, stehtDrin);
            object dort = konto.Ruf("stand_laden", new Dictionary<string, object> { { "p_fach", fach } });
            for (int n = 0; n < 5; n++) {
                int nr = (int)Json.Zahl(dort, "fassung"); var t = Json.Text(dort, "inhalt"); if (t == null) { m.Fassung = 0; m.Basis = null; }
                else if (nr != m.Fassung) { var da = Standpaket.Lies(Json.Lies(t)); var basis = m.Offen != null && da.Kette.Contains(m.OffenMarke) ? m.Offen : m.Basis; var m2 = new Merker { Wer = m.Wer, Fassung = nr, Nr = m.Nr + 1, Basis = da }; m.Plan = m2; Leg(fach, m);
                    bool erstes = basis == null && m.Fassung == 0; aendere(p => { var jetzt = Ohne(p); if (erstes && !Leer(jetzt) && jetzt.Epoche < da.Epoche) jetzt.Epoche = da.Epoche; /* zum ersten Mal beieinander: „von vorn“ anderswo betrifft nicht, was hier unabhängig davon gespielt wurde */ var neu = Leer(jetzt) ? da : Zusammen.Fuehre(basis, jetzt, da); hier = neu; var r = Mit(neu, p); r.Stand[Marke] = m2.Nr; return r; }); m = m2; Leg(fach, m); }
                else { var b = m.Basis; aendere(p => { var jetzt = Ohne(p); hier = b == null ? jetzt : Zusammen.Fuehre(b, jetzt, b); return Standpaket.Gleich(hier, jetzt) ? null : Mit(hier, p); }); } // fehlende Einträge sind kein Löschen, sie kommen zurück
                var paket = Passend(hier); if (m.Basis != null && Standpaket.Gleich(paket, m.Basis)) return; paket.Geaendert = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds; var marke = Konto.Zufall(9); paket.Kette = Standpaket.Letzte((m.Basis == null ? paket.Kette : m.Basis.Kette).Concat(new[] { marke })); m.Offen = paket; m.OffenMarke = marke; Leg(fach, m);
                var r2 = konto.Ruf("stand_speichern", new Dictionary<string, object> { { "p_fach", fach }, { "p_erwartet", m.Fassung }, { "p_inhalt", paket.Text() } });
                if (true.Equals(Json.Hol(r2, "ok"))) { Leg(fach, new Merker { Wer = m.Wer, Fassung = (int)Json.Zahl(r2, "fassung"), Nr = m.Nr, Basis = paket }); return; } dort = r2; }
            throw new KontoFehler("nochmal"); } }
}
}
#endif
