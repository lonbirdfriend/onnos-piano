// Webfassung: verbindet das Programm (WebAssembly) mit der Seite. Gegenstück: onno.js
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
[SupportedOSPlatform("browser")]
static partial class Seite {
    // ---------- Vom Programm zur Seite. Zahlenfolgen gehen als Bytes hinüber, denn float kennt die Brücke nicht ----------
    const string M = "onno";
    [JSImport("bild", M)] static partial void JBild([JSMarshalAs<JSType.MemoryView>] Span<byte> z);
    [JSImport("form", M)] static partial void JForm(int nr, [JSMarshalAs<JSType.MemoryView>] Span<byte> f, [JSMarshalAs<JSType.MemoryView>] Span<byte> s, bool strich, int regel);
    [JSImport("rezept", M)] static partial void JRezept(int nr, [JSMarshalAs<JSType.MemoryView>] Span<byte> z);
    [JSImport("weg", M)] static partial void JWeg([JSMarshalAs<JSType.MemoryView>] Span<int> nr);
    [JSImport("bildDaten", M)] static partial void JBildDaten(int nr, int b, int h, [JSMarshalAs<JSType.MemoryView>] Span<byte> p);
    [JSImport("malAuf", M)] static partial void JMalAuf(int nr, int b, int h, [JSMarshalAs<JSType.MemoryView>] Span<byte> z);
    [JSImport("lies", M)] static partial void JLies(int nr, int x, int y, int b, int h, [JSMarshalAs<JSType.MemoryView>] Span<byte> aus);
    [JSImport("sag", M)] static partial void JSag(string was, string wert); [JSImport("frag", M)] internal static partial string JFrag(string was, string wert);
    [JSImport("klangTu", M)] static partial void JKlangTu(int y, double in_, int art, int k, double a, double b, double c);
    [JSImport("klang", M)] internal static partial double JKlang(string was, double a, double b, double c, string s);
    [JSImport("gib", M)] static partial void JGib(string was, string name, [JSMarshalAs<JSType.MemoryView>] Span<byte> b);
    [JSImport("hole", M)] internal static partial int JHole(string weg); [JSImport("entpacke", M)] internal static partial int JEntpacke([JSMarshalAs<JSType.MemoryView>] Span<byte> b); [JSImport("schreib", M)] internal static partial int JSchreib(int y, int n);
    [JSImport("nimm", M)] static partial void JNimm([JSMarshalAs<JSType.MemoryView>] Span<byte> aus); // holt ab, was hole, entpacke oder schreib bereitgelegt haben
    sealed class Bruecke : IBruecke {
        static Span<byte> B(float[] a, int n) { return MemoryMarshal.AsBytes(a.AsSpan(0, n)); }
        static float[] Zahlen(int bytes) { if (bytes <= 0) return null; var f = new float[bytes / 4]; JNimm(MemoryMarshal.AsBytes(f.AsSpan())); return f; }
        public void Bild(float[] z, int n) { JBild(B(z, n)); } public void Form(int nr, float[] f, int nf, float[] s, int ns, int regel) { JForm(nr, B(f, nf), s == null ? Span<byte>.Empty : B(s, ns), s != null, regel); } public void Rezept(int nr, float[] z) { JRezept(nr, B(z, z.Length)); } public void Weg(int[] nr) { if (nr.Length > 0) JWeg(nr); }
        public void BildDaten(int nr, int b, int h, byte[] p) { JBildDaten(nr, b, h, p); } public void MalAuf(int nr, int b, int h, float[] z, int n) { JMalAuf(nr, b, h, B(z, n)); } public byte[] Lies(int nr, int x, int y, int b, int h) { var a = new byte[b * h * 4]; JLies(nr, x, y, b, h, a); return a; }
        public void Sag(string was, string wert) { JSag(was, wert ?? ""); } public string Frag(string was, string wert) { return JFrag(was, wert ?? "") ?? ""; }
        public void KlangTu(int y, double in_, int art, int k, double a, double b, double c) { JKlangTu(y, in_, art, k, a, b, c); } public double Klang(string was, double a, double b, double c, string s) { return JKlang(was, a, b, c, s ?? ""); }
        public void Gib(string was, string name, byte[] b) { JGib(was, name, b); } public byte[] Hole(string weg) { int n = JHole(weg); if (n <= 0) return null; var a = new byte[n]; JNimm(a); return a; }
        public float[] Entpacke(byte[] b) { return Zahlen(JEntpacke(b)); } public float[] Schreib(int y, int n) { return Zahlen(JSchreib(y, n)); }
    }
    static void Main() { Leinwand.B = new Bruecke(); } // die Namen oben setzt onno.js mit setModuleImports

    // ---------- Von der Seite zum Programm ----------
    // Alles, was beim Start da sein muss, in einem Stück: Zahl, dann je Datei Länge vom Namen, Länge vom Inhalt, Name, Inhalt
    [JSExport] static void Inhalt(byte[] alles, string ort) {
        System.IO.Directory.CreateDirectory(ort); System.Environment.CurrentDirectory = ort; ReadOnlySpan<byte> s = alles; int n = BitConverter.ToInt32(s), i = 4;
        for (; n > 0; n--) { int a = BitConverter.ToInt32(s.Slice(i)), b = BitConverter.ToInt32(s.Slice(i + 4)); i += 8; var f = Encoding.UTF8.GetString(s.Slice(i, a)); i += a; var o = Path.GetDirectoryName(f); if (!string.IsNullOrEmpty(o)) System.IO.Directory.CreateDirectory(o); System.IO.File.WriteAllBytes(f, s.Slice(i, b).ToArray()); i += b; } }
    // Eine gemerkte Datei zurücklegen
    [JSExport] static void Zurueck(string name, double zeit, byte[] b) { var o = Path.GetDirectoryName(name); if (!string.IsNullOrEmpty(o)) System.IO.Directory.CreateDirectory(o); System.IO.File.WriteAllBytes(name, b); if (zeit > 0) System.IO.File.SetLastWriteTimeUtc(name, DateTimeOffset.FromUnixTimeMilliseconds((long)zeit).UtcDateTime); }
    [JSExport] static bool Geste() { bool r = false; Sicher(() => r = Netz.F != null && Netz.F.Geste()); return r; } // Zurück-Geste der App
    [JSExport] static void Umgebung(string name, string wert) { System.Environment.SetEnvironmentVariable(name, wert); }
    [JSExport] static void Los() { Netz.Los(); }
    static void Sicher(Action a) { try { a(); } catch (Exception e) { JSag("fehler", e.ToString()); } }
    [JSExport] static double Schritt() { try { return Laufzeit.Schritt(); } catch (Exception e) { JSag("fehler", e.ToString()); return .1; } }
    [JSExport] static bool Zwischen() { var z = Netz.Zwischendurch; if (z == null) return false; Sicher(z); return true; }
    [JSExport] static void Groesse(double b, double h, double d) { Sicher(() => Laufzeit.Groesse(b, h, d)); }
    [JSExport] static void Maus(double x, double y, int m) { Sicher(() => { Keyboard.Modifiers = (ModifierKeys)m; Eingabe.Bewegt(x, y); }); }
    [JSExport] static void Knopf(int k, bool ab, double x, double y, int m) { Sicher(() => { Keyboard.Modifiers = (ModifierKeys)m; Eingabe.Knopf(k, ab, x, y); }); }
    [JSExport] static void Raus() { Sicher(Eingabe.Raus); }
    [JSExport] static void Rad(double x, double y, int w) { Sicher(() => Eingabe.Rad(x, y, w)); }
    [JSExport] static void Finger(int nr, int art, double x, double y) { Sicher(() => Eingabe.Finger(nr, art, x, y)); }
    [JSExport] static bool Taste(int k, bool ab, bool nochmal, int m) { bool r = false; Sicher(() => r = Eingabe.Taste((Key)k, ab, nochmal, (ModifierKeys)m)); return r; }
    [JSExport] static void Feld(string t, int a, int b) { Sicher(() => { var f = Keyboard.FocusedElement as System.Windows.Controls.TextBox; if (f != null) f.VomFeld(t, a, b); }); }
    [JSExport] static void Aktiv(bool ja) { Sicher(() => Laufzeit.Aktiv(ja)); }
    [JSExport] static void Schaut(bool ja) { Sicher(() => Laufzeit.Schaut(ja)); }
    [JSExport] static void Sag(string t) { Sicher(() => Netz.Gesagt(t)); }
    [JSExport] static void Mikro(byte[] f) { var b = new byte[8 + f.Length]; b[1] = 1; f.CopyTo(b, 8); Sicher(() => Netz.Daten(b)); }
    [JSExport] static void Datei(string name, byte[] b) { Sicher(() => Netz.Angekommen(name, b)); }
    // Sichern, bevor die Seite zugeht oder in den Hintergrund rutscht
    // Für netz/probe/speicher.mjs: was nach dem Aufräumen noch lebt, was der Aufräumer belegt, und alles zusammen
    [JSExport] static double[] Speicher() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return new[] { (double)GC.GetTotalMemory(true), GC.GetGCMemoryInfo().TotalCommittedBytes, System.Environment.WorkingSet }; }
    // ganz: Die Seite geht zu. Sonst ist nur ein anderer Reiter vorn, dann läuft eine Aufnahme im Looper weiter
    [JSExport] static void Sichern(bool ganz) { Sicher(() => { if (Netz.F == null) return; if (!WerSpielt.Offen) { Netz.F.Abmelden(ganz); Stand.Sichern(); } Platte.Schreib(); }); }
}
}
