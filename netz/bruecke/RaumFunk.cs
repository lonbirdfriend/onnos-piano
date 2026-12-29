// Die Leitung der Räume im Browser. Funk und Verschlüsseln macht die Seite (netz/spielen/raum.js), hier wird nur weitergereicht
using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Klavier {
sealed class Raumfunk : Raumleitung {
    static readonly Dictionary<string, Raumfunk> alle = new Dictionary<string, Raumfunk>(); static int zaehler; static Action<string> wartet; readonly string nr = (++zaehler).ToString(); readonly List<Action<byte[]>> fragen = new List<Action<byte[]>>(); Action<string> paar;
    static void S(params string[] x) { Leinwand.B.Sag("raum", string.Join("\0", x)); }
    // Geht es hier und jetzt? fertig(""): ja. Sonst „netz“, „aus“ oder „alt“
    public static void Frage(Action<string> fertig) { wartet = fertig; S("frage"); }
    public Raumfunk() { alle[nr] = this; S("neu", nr); } public bool Steht { get; private set; } public double Stille { get; private set; } public Action<string> Flut { get; set; } public Action<string, byte[], string> Kommt { get; set; }
    public void Paar(Action<string> fertig) { paar = fertig; S("paar", nr); } public void Gemeinsam(string fremd, Action<byte[]> fertig) { fragen.Add(fertig); S("gemeinsam", nr, (fragen.Count - 1).ToString(), fremd); }
    public void Langsam(string wort, string salz, Action<byte[]> fertig) { fragen.Add(fertig); S("langsam", nr, (fragen.Count - 1).ToString(), wort, salz, Raum.Runden.ToString()); }
    public void Auf(string k, byte[] s, bool tuer = false) { S("auf", nr, k, Convert.ToBase64String(s), tuer ? "1" : ""); } public void Dazu(string k, byte[] s) { S("dazu", nr, k, Convert.ToBase64String(s)); } public void Zu(string k) { S("zu", nr, k); }
    public void Sende(string k, byte[] s, string text) { S("sende", nr, k, Convert.ToBase64String(s), text); } public void Dispose() { if (alle.Remove(nr)) S("schluss", nr); }
    // raum \0 Nummer der Leitung \0 was \0 Angaben
    public static Action Kopiert; public static void Teile(string kennung, string text) { S("teile", kennung, text); }
    public static void Gesagt(string[] x) { if (x[1] == "kopiert") { if (Kopiert != null) Kopiert(); return; } if (x[1] == "darf") { var w = wartet; wartet = null; if (w != null) w(x[2]); return; } Raumfunk r; if (!alle.TryGetValue(x[1], out r)) return; switch (x[2]) {
        case "lage": r.Stille = double.Parse(x[4], System.Globalization.CultureInfo.InvariantCulture); r.Steht = x[3] == "1"; break; case "flut": if (r.Flut != null) r.Flut(x[3]); break; case "paar": if (r.paar != null) r.paar(x[3] == "" ? null : x[3]); break; case "geheim": r.fragen[int.Parse(x[3])](x[4] == "" ? null : Convert.FromBase64String(x[4])); break;
        case "kommt": if (r.Kommt != null) r.Kommt(x[3], Convert.FromBase64String(x[4]), x[5]); break; } }
}
}
