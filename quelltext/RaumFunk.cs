#if !NETZ
// Die Leitung der Räume unter Windows: ein Rundfunkkanal bei Supabase, dazu das Verschlüsseln. Im Browser macht dasselbe netz/spielen/raum.js, beide müssen zusammenpassen. Der Aufbau eines Rahmens steht dort
//
// Hinaus geht erst etwas, wenn jemand auf „Zusammen“ drückt. Windows 7 kann diese Art Verbindung nicht
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Klavier {
// Aus einem Schlüssel werden drei: woran man ihn erkennt, zum Verschließen, zum Prüfen
sealed class Raumschloss {
    public readonly byte[] Roh, Wer; readonly byte[] aes, mac; public Raumschloss(byte[] roh) { Roh = roh; Wer = Teil("wer").Take(6).ToArray(); aes = Teil("aes"); mac = Teil("mac"); } byte[] Teil(string w) { using (var h = new HMACSHA256(Roh)) return h.ComputeHash(Encoding.ASCII.GetBytes(w)); }
    byte[] Siegel(string kanal, byte[] b, int n) { var k = Encoding.UTF8.GetBytes(kanal + "|"); var x = new byte[k.Length + n]; Buffer.BlockCopy(k, 0, x, 0, k.Length); Buffer.BlockCopy(b, 0, x, k.Length, n); using (var h = new HMACSHA256(mac)) return h.ComputeHash(x); }
    static Aes Neu(byte[] k, byte[] iv) { var a = Aes.Create(); a.KeySize = 256; a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7; a.Key = k; a.IV = iv; return a; }
    public string Verschliesse(string kanal, string text) { var iv = Raum.Zufall(16); byte[] c; var t = Encoding.UTF8.GetBytes(text); using (var a = Neu(aes, iv)) using (var e = a.CreateEncryptor()) c = e.TransformFinalBlock(t, 0, t.Length); var b = new byte[22 + c.Length + 32]; Wer.CopyTo(b, 0); iv.CopyTo(b, 6); c.CopyTo(b, 22); Siegel(kanal, b, 22 + c.Length).CopyTo(b, 22 + c.Length); return Convert.ToBase64String(b); }
    // null: gehört zu keinem dieser Schlüssel oder ist verändert
    public static string Oeffne(IEnumerable<Raumschloss> l, string kanal, string rahmen, out Raumschloss mit) {
        mit = null; if (rahmen == null || rahmen.Length > 90000 || rahmen.Length < 90) return null; byte[] b; try { b = Convert.FromBase64String(rahmen); } catch (FormatException) { return null; } int n = b.Length - 32; if (n < 38 || (n - 22) % 16 != 0) return null; var s = l.FirstOrDefault(x => { for (int i = 0; i < 6; i++) if (x.Wer[i] != b[i]) return false; return true; }); if (s == null) return null;
        var soll = s.Siegel(kanal, b, n); int d = 0; for (int i = 0; i < 32; i++) d |= soll[i] ^ b[n + i]; if (d != 0) return null; try { var iv = new byte[16]; Buffer.BlockCopy(b, 6, iv, 0, 16); using (var a = Neu(s.aes, iv)) using (var e = a.CreateDecryptor()) { var t = new UTF8Encoding(false, true).GetString(e.TransformFinalBlock(b, 22, n - 22)); if (t.IndexOf('\0') >= 0) return null; mit = s; return t; } } catch (CryptographicException) { return null; } catch (ArgumentException) { return null; } }
}
sealed class Raumpaar : IDisposable {
    readonly ECDiffieHellmanCng k = new ECDiffieHellmanCng(256) { KeyDerivationFunction = ECDiffieHellmanKeyDerivationFunction.Hash, HashAlgorithm = CngAlgorithm.Sha256 }; static readonly byte[] kopf = { 0x45, 0x43, 0x4B, 0x31, 32, 0, 0, 0 }; // „ECK1“, 32 Byte je Zahl
    public string Offen { get { var b = k.PublicKey.ToByteArray(); var r = new byte[65]; r[0] = 4; Buffer.BlockCopy(b, 8, r, 1, 64); return Convert.ToBase64String(r); } }
    public byte[] Gemeinsam(string fremd) { var f = Convert.FromBase64String(fremd); if (f.Length != 65 || f[0] != 4) return null; var b = new byte[72]; kopf.CopyTo(b, 0); Buffer.BlockCopy(f, 1, b, 8, 64); using (var p = CngKey.Import(b, CngKeyBlobFormat.EccPublicBlob)) return k.DeriveKeyMaterial(p); } public void Dispose() { k.Dispose(); }
}
// PBKDF2 mit HMAC-SHA256. Windows bringt es seit Fassung 7 mit; die eigene Klasse von .NET 4 kann nur SHA-1. Der zweite Weg rechnet dasselbe von Hand, viel langsamer
static class Langsam {
    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)] static extern int BCryptOpenAlgorithmProvider(out IntPtr h, string art, string von, int wie); [DllImport("bcrypt.dll")] static extern int BCryptCloseAlgorithmProvider(IntPtr h, int wie); [DllImport("bcrypt.dll")] static extern int BCryptDeriveKeyPBKDF2(IntPtr h, byte[] wort, int wortLang, byte[] salz, int salzLang, ulong runden, byte[] k, int kLang, int wie);
    public static byte[] Rechne(string wort, string salz, int runden) { var w = Encoding.UTF8.GetBytes(wort); var s = Encoding.UTF8.GetBytes(salz); var r = new byte[64]; IntPtr h = IntPtr.Zero; try { if (BCryptOpenAlgorithmProvider(out h, "SHA256", null, 8 /* als HMAC */) == 0 && BCryptDeriveKeyPBKDF2(h, w, w.Length, s, s.Length, (ulong)runden, r, r.Length, 0) == 0) return r; } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { } finally { if (h != IntPtr.Zero) BCryptCloseAlgorithmProvider(h, 0); } return VonHand(w, s, runden); }
    internal static byte[] VonHand(byte[] w, byte[] s, int runden) { var r = new byte[64]; using (var h = new HMACSHA256(w)) for (int t = 0; t < 2; t++) { var u = h.ComputeHash(s.Concat(new byte[] { 0, 0, 0, (byte)(t + 1) }).ToArray()); var x = (byte[])u.Clone(); for (int i = 1; i < runden; i++) { u = h.ComputeHash(u); for (int j = 0; j < 32; j++) x[j] ^= u[j]; } Buffer.BlockCopy(x, 0, r, t * 32, 32); } return r; }
}
// Wie viel ein Kanal annimmt, zählt jeder für sich: Wer die Tür zuschüttet, macht den Raum nicht taub. Den Namen des Raumkanals kennt nur, wer drin ist. Zu viel an der Tür: wahr in Flut
sealed class Schleuse {
    public const int Raum = 150, Tuer = 10; readonly bool tuer; long fenster; int zahl, lange; long langeAb; public bool Flut; public Schleuse(bool tuer) { this.tuer = tuer; }
    public bool Durch(long sek) { if (sek != fenster) { fenster = sek; zahl = 0; } if (sek - langeAb >= 20) { langeAb = sek; lange = 0; } zahl++; lange++; if (tuer && (zahl > 25 || lange > 100)) Flut = true; return !Flut && zahl <= (tuer ? Tuer : Raum); }
}
// Wie lange bis zum nächsten Versuch? Trennt der Dienst alle auf einmal, weil es ihm zu viel war, kämen sonst alle zugleich zurück. Jedes Mal doppelt so lange, jeder anders, höchstens eine halbe Minute. Erst wenn es eine Minute gehalten hat, zählt es wieder von vorn
sealed class Geduld { readonly Random z = new Random(BitConverter.ToInt32(Raum.Zufall(4), 0)); int n; DateTime seit = DateTime.MaxValue; public double Warte() { lock (z) { if (seit < DateTime.UtcNow.AddSeconds(-Haelt)) n = 0; seit = DateTime.MaxValue; return Math.Min(30, Math.Pow(2, Math.Min(6, n++))) * (.4 + 1.2 * z.NextDouble()); } } public void Steht() { lock (z) if (seit == DateTime.MaxValue) seit = DateTime.UtcNow; } internal static double Haelt = 60; }
sealed class Raumfunk : Raumleitung {
    static string adresse, schluessel; readonly SynchronizationContext heim; Raumpaar p;
    // Geht es hier und jetzt? fertig(""): ja. Sonst „netz“, „aus“ oder „alt“ (Windows 7)
    public static void Frage(Action<string> fertig) {
        var heim = SynchronizationContext.Current; var seite = Online.Seite; ThreadPool.QueueUserWorkItem(x => { string r; try { if (Environment.OSVersion.Version < new Version(6, 2)) r = "alt"; else if (seite == "") r = "netz"; else { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; using (var w = new WebClient { Encoding = Encoding.UTF8 }) { w.Headers[HttpRequestHeader.CacheControl] = "no-cache"; var j = Json.Lies(w.DownloadString(seite + "/konto/einstellungen.json")); r = Stelle(Json.Text(j, "adresse"), Json.Text(j, "schluessel")) ? Equals(Json.Hol(j, "raum"), false) ? "aus" : "" : "netz"; } } } catch (Exception) { r = "netz"; } heim.Post(y => fertig(r), null); }); }
    public static bool Stelle(string a, string s) { Uri u; if (a == null || string.IsNullOrEmpty(s) || !Uri.TryCreate(a, UriKind.Absolute, out u) || u.Scheme != "https" || s.StartsWith("sb_secret")) return false; adresse = a.TrimEnd('/'); schluessel = s; return true; }

    class Kanal { public string Ref, Join; public bool Da, Gemeldet; public Schleuse Schleuse; public List<string> Wartet = new List<string>(); public List<Raumschloss> Schloesser = new List<Raumschloss>(); public DateTime Nochmal = DateTime.MaxValue; public readonly Geduld Geduld = new Geduld(); }
    readonly Dictionary<string, Kanal> kanaele = new Dictionary<string, Kanal>(); readonly Queue<string> hinaus = new Queue<string>(); readonly AutoResetEvent etwas = new AutoResetEvent(false); volatile bool ende; volatile bool steht; ClientWebSocket w; int nr; DateTime schluss = DateTime.MaxValue; // alles unter lock (kanaele)
    public bool Steht { get { return steht; } } public Action<string, byte[], string> Kommt { get; set; }
    public Raumfunk() { heim = SynchronizationContext.Current ?? new SynchronizationContext(); new Thread(Lauf) { IsBackground = true, Name = "Raum" }.Start(); }
    void Heim(Action a) { heim.Post(x => { if (!ende) a(); }, null); }
    public void Paar(Action<string> fertig) { ThreadPool.QueueUserWorkItem(x => { string o = null; try { p = new Raumpaar(); o = p.Offen; } catch (Exception) { } Heim(() => fertig(o)); }); }
    public void Gemeinsam(string fremd, Action<byte[]> fertig) { ThreadPool.QueueUserWorkItem(x => { byte[] g = null; try { lock (p) g = p.Gemeinsam(fremd); } catch (Exception) { } Heim(() => fertig(g)); }); }
    public void Langsam(string wort, string salz, Action<byte[]> fertig) { ThreadPool.QueueUserWorkItem(x => { byte[] g = null; try { g = Klavier.Langsam.Rechne(wort, salz, Raum.Runden); } catch (Exception) { } Heim(() => fertig(g)); }); }
    public double Stille { get; private set; } public Action<string> Flut { get; set; } static bool Name(string k) { return k != null && k.Length == 41 && k[0] == 'r' && k.Skip(1).All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f'); } // nur solche Namen kommen in eine Nachricht an den Dienst
    public void Auf(string k, byte[] s, bool tuer = false) { if (!Name(k)) return; lock (kanaele) { var x = new Kanal { Schleuse = new Schleuse(tuer) }; x.Schloesser.Add(new Raumschloss(s)); kanaele[k] = x; if (Offen) Tritt(k, x); Lage(); } }
    public void Dazu(string k, byte[] s) { lock (kanaele) { Kanal x; if (kanaele.TryGetValue(k, out x) && !x.Schloesser.Any(y => y.Roh.SequenceEqual(s))) x.Schloesser.Add(new Raumschloss(s)); } }
    public void Zu(string k) { lock (kanaele) { Kanal x; if (!kanaele.TryGetValue(k, out x)) return; if (x.Da) Schick("realtime:" + k, "phx_leave", "{}", x.Join); kanaele.Remove(k); Lage(); } }
    public void Sende(string k, byte[] s, string text) { var r = new Raumschloss(s).Verschliesse(k, text); lock (kanaele) { Kanal x; if (!kanaele.TryGetValue(k, out x)) return; if (x.Da) Funke(k, x, r); else if (x.Wartet.Count < 12) x.Wartet.Add(r); } }
    // Was schon unterwegs ist, soll noch hinaus: „Tschüss“ zum Beispiel
    public void Dispose() { ende = true; lock (kanaele) schluss = DateTime.UtcNow.AddMilliseconds(700); etwas.Set(); }

    bool Offen { get { return w != null && w.State == WebSocketState.Open; } } void Lage() { steht = Offen && kanaele.Values.All(x => x.Da); }
    void Schick(string topic, string ev, string payload, string join) { hinaus.Enqueue("{\"topic\":\"" + topic + "\",\"event\":\"" + ev + "\",\"payload\":" + payload + ",\"ref\":\"" + ++nr + "\"" + (join == null ? "" : ",\"join_ref\":\"" + join + "\"") + "}"); if (hinaus.Count > 200) hinaus.Dequeue(); etwas.Set(); }
    void Tritt(string k, Kanal x) { x.Join = x.Ref = (nr + 1).ToString(); x.Nochmal = DateTime.UtcNow.AddSeconds(9 + nr % 7); Beitritte++; Schick("realtime:" + k, "phx_join", "{\"config\":{\"broadcast\":{\"ack\":false,\"self\":false},\"presence\":{\"key\":\"\",\"enabled\":false},\"private\":false}}", x.Join); }
    void Funke(string k, Kanal x, string r) { Schick("realtime:" + k, "broadcast", "{\"type\":\"broadcast\",\"event\":\"m\",\"payload\":{\"d\":\"" + r + "\"}}", x.Join); }

    internal static int Beitritte, Verbindungen; // für den Selbsttest
    void Lauf() {
        var geduld = new Geduld(); while (!ende) { var ab = new CancellationTokenSource(); ClientWebSocket s = null; try {
                Verbindungen++; s = new ClientWebSocket(); s.Options.KeepAliveInterval = TimeSpan.FromSeconds(20); if (!s.ConnectAsync(new Uri(adresse.Replace("https://", "wss://") + "/realtime/v1/websocket?apikey=" + Uri.EscapeDataString(schluessel) + "&vsn=1.0.0"), ab.Token).Wait(15000)) throw new TimeoutException();
                lock (kanaele) { w = s; hinaus.Clear(); foreach (var x in kanaele) { x.Value.Da = false; Tritt(x.Key, x.Value); } } var lebt = new long[] { DateTime.UtcNow.Ticks }; var hoert = new Thread(() => { try { Hoere(s, ab.Token, lebt, geduld.Steht); } catch (Exception) { } Stille = (DateTime.UtcNow.Ticks - Interlocked.Read(ref lebt[0])) / (double)TimeSpan.TicksPerSecond; ab.Cancel(); etwas.Set(); }) { IsBackground = true, Name = "Raum hört" }; hoert.Start();
                var herz = DateTime.UtcNow.AddSeconds(25); while (!ab.IsCancellationRequested) { string t = null; bool fertig; lock (kanaele) { var z = DateTime.UtcNow; if (z >= herz) { herz = z.AddSeconds(25); Schick("phoenix", "heartbeat", "{}", null); } if (z.Ticks - Interlocked.Read(ref lebt[0]) > TimeSpan.FromSeconds(55).Ticks) { Stille = 55; break; } foreach (var x in kanaele) if (!x.Value.Da && z >= x.Value.Nochmal) Tritt(x.Key, x.Value); if (hinaus.Count > 0) t = hinaus.Dequeue(); fertig = t == null && ende || z > schluss; }
                    if (fertig) break; if (t == null) { etwas.WaitOne(500); continue; } var b = Encoding.UTF8.GetBytes(t); if (!s.SendAsync(new ArraySegment<byte>(b), WebSocketMessageType.Text, true, ab.Token).Wait(20000)) break; }
                if (ende) try { s.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).Wait(500); } catch (Exception) { }
            } catch (Exception) { } lock (kanaele) { w = null; foreach (var x in kanaele.Values) x.Da = false; Lage(); } ab.Cancel(); if (s != null) s.Dispose(); if (ende) break; int warte = (int)(1000 * geduld.Warte()); for (int i = 0; i < warte && !ende; i += 100) Thread.Sleep(100); }
        if (p != null) lock (p) p.Dispose(); }
    void Hoere(ClientWebSocket s, CancellationToken ab, long[] lebt, Action gut) {
        var puffer = new byte[65536]; var ganz = new System.IO.MemoryStream(); while (!ab.IsCancellationRequested) { ganz.SetLength(0); WebSocketReceiveResult r; do { var t = s.ReceiveAsync(new ArraySegment<byte>(puffer), ab); t.Wait(); r = t.Result; if (r.MessageType == WebSocketMessageType.Close) return; if (ganz.Length < 200000) ganz.Write(puffer, 0, r.Count); } while (!r.EndOfMessage);
            long z = DateTime.UtcNow.Ticks; Interlocked.Exchange(ref lebt[0], z); if (ganz.Length >= 200000) continue; z /= TimeSpan.TicksPerSecond; object j; try { j = Json.Lies(Encoding.UTF8.GetString(ganz.GetBuffer(), 0, (int)ganz.Length)); } catch (KontoFehler) { continue; } var topic = Json.Text(j, "topic"); var ev = Json.Text(j, "event"); if (topic == null || !topic.StartsWith("realtime:")) continue; var k = topic.Substring(9); var pl = Json.Hol(j, "payload"); Kanal x; Raumschloss[] l;
            lock (kanaele) { if (!kanaele.TryGetValue(k, out x)) continue; l = x.Schloesser.ToArray(); if (ev == "phx_reply" && Json.Text(j, "ref") == x.Ref) { if (Json.Text(pl, "status") == "ok") { x.Da = true; x.Geduld.Steht(); gut(); foreach (var f in x.Wartet) Funke(k, x, f); x.Wartet.Clear(); Lage(); } else x.Nochmal = DateTime.UtcNow.AddSeconds(x.Geduld.Warte()); continue; } if ((ev == "phx_error" || ev == "phx_close" || ev == "system" && Json.Text(pl, "status") == "error") && x.Da) { x.Da = false; x.Nochmal = DateTime.UtcNow.AddSeconds(x.Geduld.Warte()); Lage(); continue; }
                if (ev != "broadcast" || Json.Text(pl, "event") != "m") continue; bool durch = x.Schleuse.Durch(z); if (x.Schleuse.Flut && !x.Gemeldet) { x.Gemeldet = true; Heim(() => { if (Flut != null) Flut(k); }); } if (!durch) continue; }
            Raumschloss mit; var text = Raumschloss.Oeffne(l, k, Json.Text(Json.Hol(pl, "payload"), "d"), out mit); if (text == null) continue; var roh = mit.Roh; Heim(() => { if (Kommt != null) Kommt(k, roh, text); }); } }
}
}
#endif
