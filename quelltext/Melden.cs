#if !NETZ
// „Problem melden“ aus dem Windows-Programm. C# 5, .NET Framework 4, ohne fremde Bibliothek. Braucht Json, Netz und KontoFehler aus Konto.cs, aber kein Konto
//
//   var m = Melden.Entwurf(ordner) ?? new Meldung();  m.Text = …; m.Seite = "studio"; m.Bild = Melden.Jpeg(Melden.Foto(fenster), kaesten);
//   Melden.Merke(ordner, m);                               beim Tippen und Zumachen: Nichts geht verloren, auch wenn gerade kein Netz da ist
//   Melden.Mitgeschickt(m);  Problemtext.Sauber(m.Text)    vor dem Senden zeigen: genau das wird öffentlich
//   int nr = Melden.Sende("https://SEITE", m);             in einem Nebenfaden. Wirft KontoFehler: leer, zu_viele, zu_gross, aus, netz. Danach Melden.Vergiss(ordner)
// Die fertige Seite dazu steht in MeldenSeite.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
class Meldung { public string Kennung = Guid.NewGuid().ToString(), Text = "", Seite = "sonst", Fassung = "", Groesse = "", Sprache = "de"; public byte[] Bild; }

// Dieselben Regeln wie in problemtext.js, der Server wendet sie auf jeden Fall noch einmal an
static class Problemtext {
    const string L = "A-Za-z0-9ÄÖÜäöüß", Enden = "de|com|net|org|io|gg|tv|me|info|eu|at|ch|co|app|xyz|link|ly|dev|shop|online|site|club|fr|nl|uk|us|ru"; const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly KeyValuePair<Regex, string>[] regeln = {
        R(@"([A-Za-z]:[\\/]{1,2}(?:Users|Benutzer|Dokumente und Einstellungen)[\\/]{1,2})[^\\/\n""<>|:]{1,60}", I, "$1…"), R("(/(?:home|Users)/)[^/ \\n]{1,60}", RegexOptions.None, "$1…"),
        R("(?:https?|ftp|file|javascript|data|mailto):[^ \\n]{1,2000}", I, "[Link entfernt]"),
        R("[^@ \\n<>()\\[\\],;:\"]{1,64}(?:@| @ | {0,2}(?:\\(at\\)|\\[at\\]|\\{at\\}) {0,2})[^@ \\n<>()\\[\\],;:\"]{2,100}", I, "[Adresse entfernt]"), R("[" + L + "._%+-]{1,64} (?:at|ät) [" + L + "-]{1,63}(?:\\.[" + L + "-]{1,63}){0,3}\\.(?:" + Enden + ")(?![" + L + "])", I, "[Adresse entfernt]"), R("@[^@ \\n]{1,60}", RegexOptions.None, "[Name entfernt]"),
        R("(?:[" + L + "-]{1,63}\\.){1,5}(?:" + Enden + ")(?![" + L + "])(?:[/?#][^ \\n]{0,2000})?", I, "[Link entfernt]"), R("www\\.[^ \\n]{1,2000}", I, "[Link entfernt]"),
        R("[A-Z]{2}[0-9]{2}(?: ?[0-9]{4}){3,7}(?: ?[0-9]{1,4})?", RegexOptions.None, "[Nummer entfernt]"), R("(?:\\+|0)[0-9](?:[ /()-]{0,3}[0-9]){7,14}", RegexOptions.None, "[Nummer entfernt]"), R("[0-9]{9,}", RegexOptions.None, "[Nummer entfernt]") };
    static KeyValuePair<Regex, string> R(string muster, RegexOptions o, string neu) { return new KeyValuePair<Regex, string>(new Regex(muster, o), neu); }
    static readonly Regex unsichtbar = new Regex("[\\u0000-\\u0009\\u000b-\\u001f\\u007f-\\u009f\\u00ad\\u034f\\u061c\\u115f\\u1160\\u17b4\\u17b5\\u180b-\\u180f\\u200b-\\u200f\\u202a-\\u202e\\u2060-\\u206f\\u3164\\ufe00-\\ufe0f\\ufeff\\uffa0\\ufff0-\\uffff]|\\udb40[\\udc00-\\udfff]");
    public static string Sauber(string t) {
        t = t ?? ""; t = Regex.Replace(t, "[\\ud800-\\udbff](?![\\udc00-\\udfff])|(?<![\\ud800-\\udbff])[\\udc00-\\udfff]", ""); t = t.Normalize(NormalizationForm.FormC); t = Regex.Replace(t, "\\r\\n?|[\\u2028\\u2029\\u0085]", "\n"); t = unsichtbar.Replace(Regex.Replace(t, "[\\t\\u00a0\\u1680\\u2000-\\u200a\\u202f\\u205f\\u3000]", " "), "");
        t = Regex.Replace(Regex.Replace(t, " +\\n", "\n"), "\\n{3,}", "\n\n").Trim(' ', '\n'); if (t.Length > 2000) { t = t.Substring(0, 2000); if (char.IsHighSurrogate(t[1999])) t = t.Substring(0, 1999); }
        foreach (var r in regeln) t = r.Key.Replace(t, r.Value); return t.Replace("@", "at"); }
    public static bool Genug(string t) { return t.Count(char.IsLetter) >= 3; }
}

static class Melden {
    // ---------- Bild ----------
    // Nur das eigene Fenster, nie der Bildschirm: Was sonst offen ist, geht niemanden etwas an. Vor dem Öffnen der Meldeseite aufrufen, auf dem Faden der Oberfläche
    public static BitmapSource Foto(FrameworkElement e) {
        double b = e.ActualWidth, h = e.ActualHeight; if (b < 1 || h < 1) return null; double f = Math.Min(1, 1600 / Math.Max(b, h)); var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawRectangle(new SolidColorBrush(Color.FromRgb(11, 20, 32)), null, new Rect(0, 0, b * f, h * f)); d.DrawRectangle(new VisualBrush(e) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, b, h) }, null, new Rect(0, 0, b * f, h * f)); }
        var r = new RenderTargetBitmap((int)Math.Ceiling(b * f), (int)Math.Ceiling(h * f), 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r; }
    // Ein Bild aus der Zwischenablage oder einer Datei auf dieselbe Größe bringen
    public static BitmapSource Passend(BitmapSource b) { double f = Math.Min(1, 1600.0 / Math.Max(b.PixelWidth, b.PixelHeight)); BitmapSource r = f < 1 ? new TransformedBitmap(b, new ScaleTransform(f, f)) : b; r = new FormatConvertedBitmap(r, PixelFormats.Bgr24, null, 0); r.Freeze(); return r; }
    // Die Kästen (in Bildpunkten) werden wirklich schwarz gemalt, nicht nur darübergelegt. Frisch verpackt steckt nichts anderes mehr in der Datei
    public static byte[] Jpeg(BitmapSource b, IEnumerable<Rect> schwarz = null) {
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawImage(b, new Rect(0, 0, b.PixelWidth, b.PixelHeight)); if (schwarz != null) foreach (var k in schwarz) d.DrawRectangle(Brushes.Black, null, k); } var r = new RenderTargetBitmap(b.PixelWidth, b.PixelHeight, 96, 96, PixelFormats.Pbgra32); r.Render(v);
        for (int g = 85; ; g -= 15) { var j = new JpegBitmapEncoder { QualityLevel = g }; j.Frames.Add(BitmapFrame.Create(r)); using (var m = new MemoryStream()) { j.Save(m); if (m.Length <= 620000 || g <= 25) return m.ToArray(); } } }

    // ---------- Was mitgeht ----------
    public static string System_ { get { var v = Environment.OSVersion.Version; string s = "Windows"; try { using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int bau; if (k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out bau)) s = bau >= 22000 ? "Windows 11" : bau >= 10240 ? "Windows 10" : bau >= 9200 ? "Windows 8" : "Windows 7"; } } catch (System.Security.SecurityException) { } catch (UnauthorizedAccessException) { } catch (IOException) { } return s; } } // kein Rechnername, kein Benutzername
    // Dasselbe als Mail, wenn der direkte Weg nicht geht. Windows nimmt nur kurze Adressen an, ein langer Text kommt darum in die Zwischenablage und ersatz steht in der Mail
    public static string Brief(Meldung m) { return m.Text.Trim() + "\r\n\r\n" + string.Join(", ", Mitgeschickt(m).Where(x => x != "dein Text" && x != "das Bild").ToArray()); }
    public static string MailAdresse(string an, string betreff, string brief, string ersatz, out bool lang) { Func<string, string> bau = x => "mailto:" + an + "?subject=" + Uri.EscapeDataString(betreff) + "&body=" + Uri.EscapeDataString(x.Replace("\r\n", "\n").Replace("\n", "\r\n")); var a = bau(brief); lang = a.Length > 1800; return lang ? bau(ersatz) : a; }
    public static List<string> Mitgeschickt(Meldung m) { var l = new List<string> { "dein Text" }; if (m.Bild != null) l.Add("das Bild"); if (m.Fassung != "") l.Add("Fassung " + m.Fassung); if (m.Seite != "") l.Add("Seite „" + char.ToUpper(m.Seite[0]) + m.Seite.Substring(1) + "“"); l.Add(System_); if (m.Groesse != "") l.Add("Fenster " + m.Groesse); return l; }

    // ---------- Aufheben, bis es ankommt ----------
    static string Datei(string ordner) { return Path.Combine(ordner, "meldung.json"); }
    public static void Merke(string ordner, Meldung m) {
        if (m.Text.Trim() == "" && m.Bild == null) { Vergiss(ordner); return; } try { Directory.CreateDirectory(ordner); File.WriteAllText(Datei(ordner) + ".neu", Json.Schreib(new Dictionary<string, object> { { "kennung", m.Kennung }, { "text", m.Text }, { "seite", m.Seite }, { "bild", m.Bild == null ? null : Convert.ToBase64String(m.Bild) } }), new UTF8Encoding(false)); if (File.Exists(Datei(ordner))) File.Replace(Datei(ordner) + ".neu", Datei(ordner), null); else File.Move(Datei(ordner) + ".neu", Datei(ordner)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    public static Meldung Entwurf(string ordner) { try { if (!File.Exists(Datei(ordner))) return null; var j = Json.Lies(File.ReadAllText(Datei(ordner), Encoding.UTF8)); Guid g; if (!Guid.TryParse(Json.Text(j, "kennung"), out g)) return null; var b = Json.Text(j, "bild"); return new Meldung { Kennung = g.ToString(), Text = Json.Text(j, "text") ?? "", Seite = Json.Text(j, "seite") ?? "sonst", Bild = b == null ? null : Convert.FromBase64String(b) }; } catch (KontoFehler) { return null; } catch (FormatException) { return null; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }
    public static void Vergiss(string ordner) { try { File.Delete(Datei(ordner)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    // -> Nummer der Meldung. Nach „netz“ mit demselben Meldung-Objekt noch einmal versuchen: Die Kennung sorgt dafür, dass nichts doppelt entsteht
    public static int Sende(string seite, Meldung m) {
        if (!Problemtext.Genug(Problemtext.Sauber(m.Text))) throw new KontoFehler("leer"); var ziel = new Uri(seite.TrimEnd('/') + "/api/melden"); if (ziel.Scheme != "https" && !ziel.IsLoopback) throw new KontoFehler("aus");
        var j = new Dictionary<string, object> { { "kennung", m.Kennung }, { "text", m.Text }, { "wo", "windows" }, { "seite", m.Seite }, { "fassung", m.Fassung }, { "system", System_ }, { "groesse", m.Groesse }, { "sprache", m.Sprache }, { "webseite", "" } }; if (m.Bild != null) j["bild"] = Convert.ToBase64String(m.Bild);
        int art; string t; Netz.Hole(ziel, Json.Schreib(j), new Dictionary<string, string>(), 45000, out art, out t); object a = null; try { a = Json.Lies(t); } catch (KontoFehler) { } if (art == 200 && true.Equals(Json.Hol(a, "ok"))) return (int)Json.Zahl(a, "nr"); var w = Json.Text(a, "wort"); throw new KontoFehler(w == "leer" || w == "zu_viele" || w == "zu_gross" || w == "unlesbar" || w == "aus" ? w : "netz"); }
}
}
#endif
