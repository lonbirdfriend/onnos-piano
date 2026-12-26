// Kleines Programm nur für pruefe-windows.mjs: liest Befehle von der Eingabe, antwortet je Zeile
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Net; using System.Text; using System.Threading;
namespace Klavier { static class Probe {
    static void Main(string[] w) {
        Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false); string z; var e = new KontoEinstellungen(); string ordner = null; Konto konto = null; Standpaket stand = new Standpaket();
        while ((z = Console.ReadLine()) != null) { object erg; try { var j = Json.Lies(z); var was = Json.Text(j, "was"); Func<string, string> t = k => Json.Text(j, k); erg = "ja";
            if (was == "faelle") erg = ((object[])Json.Hol(j, "faelle")).Select(f => { Func<string, Standpaket> p = k => { var o = Json.Objekt(Json.Hol(f, k)); if (o == null) return null; o["format"] = 1; return Standpaket.Lies(o); }; return (object)Zusammen.Fuehre(p("basis"), p("hier"), p("dort")).Feld(); }).ToArray();
            else if (was == "pfade") erg = ((object[])Json.Hol(j, "pfade")).Select(p => (object)Standpaket.GuterPfad((string)p)).ToArray();
            else if (was == "start") { ordner = t("ordner"); e = new KontoEinstellungen { Adresse = t("adresse"), Schluessel = t("schluessel"), Seite = t("seite") }; konto = new Konto(e, ordner); erg = konto.An ? konto.Mail : "nein"; }
            else if (was == "anmelden") { var fertig = new ManualResetEvent(false); KontoFehler f = null; konto.AnmeldenImBrowser(x => { f = x; fertig.Set(); }, u => { Console.WriteLine(Json.Schreib(new Dictionary<string, object> { { "oeffne", u } })); Console.Out.Flush(); }, (int)Math.Max(1, Json.Zahl(j, "frist"))); fertig.WaitOne(); erg = f == null ? "gut" : f.Wort; }
            else if (was == "stand") { stand = Standpaket.Lies(Json.Hol(j, "paket")); }
            else if (was == "zeig") erg = stand.Feld();
            else if (was == "gleiche") { int n = 0; new Cloudstand(konto, ordner).Gleiche("haupt", f => { var r = f(stand.Kopie()); n++; if (r != null) { stand = r; if (Json.Hol(j, "strom") != null) throw new KontoFehler("strom weg"); } else if (n == 1 && Json.Hol(j, "dazu") != null) stand.Stand["muenzen"] += (int)Json.Zahl(j, "dazu"); }); }
            else if (was == "uebergib") new Cloudstand(konto, ordner).Uebergib("haupt");
            else if (was == "ruf") erg = konto.Ruf(t("name"), Json.Objekt(Json.Hol(j, "angaben"))); else if (was == "abmelden") konto.Abmelden(); else if (was == "wer") erg = konto.An ? konto.Mail : "nein"; else if (was == "probe") erg = Konto.Probe(t("beweis"));
        } catch (KontoFehler x) { erg = "FEHLER " + x.Wort; } catch (Exception x) { erg = "ABBRUCH " + x; }
            Console.WriteLine(Json.Schreib(new Dictionary<string, object> { { "erg", erg } })); Console.Out.Flush(); } } } }
