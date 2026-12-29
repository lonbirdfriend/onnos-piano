// Alles, was im Browser anders gehen muss als unter Windows. Die Namen stehen absichtlich im Namensraum Klavier: Dann greifen sie im Programm vor denen aus System, und der Quelltext bleibt derselbe
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
static partial class Netz {
    static readonly HashSet<string> gesagt = new HashSet<string>(); public static Fenster F;
    public static void Nebenher(Action a) { Dispatcher.CurrentDispatcher.BeginInvoke(a, DispatcherPriority.Background); }
    public static void Los() {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Spr.Einstellen(); var app = new Application();
        app.DispatcherUnhandledException += (s, e) => { e.Handled = true; Leinwand.B.Sag("fehler", e.Exception.ToString()); if (!WerSpielt.Offen) Stand.Sichern(); if (gesagt.Count > 2 || !gesagt.Add(e.Exception.GetType() + e.Exception.Message)) return; MessageBox.Show(Spr.T("Da ist etwas schiefgegangen. Meistens kannst du einfach weitermachen. Wenn nicht, schließ das Programm und öffne es neu.") + "\n\n" + e.Exception.Message, Person.Programm); };
        F = new Fenster(new Klang(true)); app.Run(F);
    }
    // Keyboards: Die Seite fragt den Browser erst, wenn jemand sein Keyboard anschließen will. TastenNein: warum es nicht ging, leer = geht oder noch nicht gefragt
    public static string TastenNein = ""; public static void TastenFragen() { if (Tasten.Namen.Count == 0) Leinwand.B.Sag("tasten", ""); }
    // Was die Seite meldet: Art, dann Angaben, getrennt mit \0
    public static void Gesagt(string t) { var x = t.Split('\0'); switch (x[0]) {
        case "keyboards": Tasten.Namen.Clear(); Tasten.Namen.AddRange(x.Skip(1).Where(n => n != "")); break; case "midinein": TastenNein = x[1]; if (F != null) F.TastenGefragt(); break; case "midi": Tasten.Kommt(x[1], int.Parse(x[2])); break;
        case "klang": Fs.Gerechnet(int.Parse(x[1]), x[2], x[3]); break; case "mikros": Mikrofon.Neu(x.Skip(1).ToArray()); break; case "mikronein": Mikrofon.GehtNicht(x[1]); break; case "dateien": { var tu = wartet; wartet = null; var l = Orte(x.Skip(1)); if (tu != null && l.Length > 0) tu(l); break; } case "buchstaben": Buchstaben = x[1]; break;
        case "ziehe": Eingabe.Zieh(int.Parse(x[1]), Zahl(x[2]), Zahl(x[3]), Orte(x.Skip(4))); break; case "online": Online.Neu(x); if (F != null) F.OnlineNeu(); break; case "alles": if (F != null) F.AllesDa(); break; case "vollbild": Online.IstVoll = x[1] == "1"; if (F != null) F.VollbildNeu(); break; case "geh": F.Direkt(() => F.Wechsle(x[1])); break; case "mehr": F.Direkt(F.ZeigeOnline); break; case "hoeren": F.Hoere(x[1], s => Leinwand.B.Sag("gehoert", s.ToString(System.Globalization.CultureInfo.InvariantCulture))); break; case "stille": F.HoerZu(); break; case "song": F.Direkt(() => F.SongVomBoard(x[1], x[2])); break; case "studiotext": Leinwand.B.Gib("studiotext", F.StudioTitel ?? "", Encoding.UTF8.GetBytes(F.StudioText)); break; case "musikdatei": F.SongAlsMusik(); break; case "hinweis": F.Sage(x[1]); break; case "warnung": F.Warne(x[1]); break; case "verdeckt": Taktvorsprung.Verdeckt = x[1] == "1"; break; case "raum": Raumfunk.Gesagt(x); break; case "raumlink": F.Direkt(() => F.RaumLink(x[1])); break; } }
    // Größeres kommt als Bytes: Art (Byte 1), dann der Inhalt ab Byte 8. 1 = ein Stück vom Mikrofon (float32), 2 = eine Datei (ab Byte 4 die Länge vom Namen, dann Name, dann Inhalt)
    public static void Daten(byte[] b) { if (b[1] == 1) { var f = new float[(b.Length - 8) / 4]; Buffer.BlockCopy(b, 8, f, 0, f.Length * 4); Mikrofon.Stueck(f); } else if (b[1] == 2) { int n = BitConverter.ToInt32(b, 4); Angekommen(Encoding.UTF8.GetString(b, 8, n), b.Skip(8 + n).ToArray()); } }
    static double Zahl(string t) { return double.Parse(t, System.Globalization.CultureInfo.InvariantCulture); }
}
sealed class AppDomain { public static readonly AppDomain CurrentDomain = new AppDomain(); public string BaseDirectory { get { return System.IO.Path.TrimEndingDirectorySeparator(System.Environment.CurrentDirectory) + System.IO.Path.DirectorySeparatorChar; } } public event UnhandledExceptionEventHandler UnhandledException { add { } remove { } } }
sealed class SHA256Cng : IDisposable { public byte[] ComputeHash(byte[] b) { return System.Security.Cryptography.SHA256.HashData(b); } public void Dispose() { } }
}
