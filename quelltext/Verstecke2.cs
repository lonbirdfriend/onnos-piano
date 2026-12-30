// ACHTUNG: Hier geht es mit den Geheimnissen weiter. Wer bis hier gelesen hat, schummelt immer noch. Onno hat es gesehen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
// Ein Geheimnis: Name (steht erst nach dem Fund da), Satz von Onno, vager Hinweis, Geräusch und was herumfliegt
class Versteck {
    public string Id, Name, Haltung, Text, Klein = "", Tipp, Klang, Dazu; public int Stufe, Streu = -1, Zahl = 5; static readonly int[] lohn = { 15, 10, 25, 50 };
    static Versteck V(int stufe, string name, string haltung, string text, string tipp, string klang, int streu, int zahl = 5, string klein = "", string dazu = null) { name = Spr.T(name); text = Spr.T(text); tipp = Spr.T(tipp); klein = Spr.T(klein); return new Versteck { Stufe = stufe, Name = name, Haltung = haltung, Text = text, Tipp = tipp, Klang = klang, Streu = streu, Zahl = zahl, Klein = klein, Dazu = dazu }; }
    // Klang: Instrument|Stärke|Länge|Lücke|Töne. Streu: 0 Feder, 1 Note, 2 Kluntje, 3 Z, 4 Herz, 5 Dampf, 6 Tropfen, 7 Stern, 8 Ärger
    public static readonly Versteck[] Alle = Nummern(new[] {
        V(1, "Rückwärtsgang", "stolper", "Tonleiter abwärts. Rauf kann ja jeder. Runter heißt bei uns: Feierabend.", "Jede Treppe hat zwei Richtungen. Die meisten üben nur eine.", "13|66|.09|.01|84 83 81 79 77 76 74 72 60", 1),
        V(1, "Keller und Dachboden", "zeig", "Ganz unten, ganz oben. Dazwischen hätten noch 47 Tasten Zeit gehabt.", "Zwei wohnen an den Enden derselben Straße. Die haben sich ewig nicht gesehen.", "58|70|.3|.08|36 84", 1),
        V(1, "Kuschelwarnung", "schmoll", "Dreimal! Das bleibt unter uns. Ich hab einen Ruf als grimmige Küstenmöwe.", "Einmal ist nett. Zweimal ist Glück. Und danach ist es Zuneigung.", "11|58|.12|.02|72 76 79 84", 4, 7),
        V(1, "Nachtsicht", "stolper", "Sonnenbrille bei Nacht. Ich seh nix. Aber ich seh gut aus dabei.", "Wer im Dunkeln cool ist, findet den Türrahmen erst später.", "32|74|.16|.04|40 43 45 43", 7),
        V(1, "Gutes Gespräch", "steh", "Drei Minuten nix gesagt. Das war das beste Gespräch seit Wochen.", "Eine Stube, zwei Leute, kein Wort und keine Bewegung. Ostfriesische Unterhaltung.", "14|46|.8|.1|60", 5),
        V(1, "Moin zurück", "wink", "Du grüßt ja Wildfremde! In der Stadt gucken die da komisch. Hier kriegst du Tee.", "Wer unterwegs ist, freut sich über einen Fingerzeig.", "56|62|.12|.04|67 72", 4, 3),
        V(1, "Zugvogel zu Fuß", "schmoll", "Fünf Dörfer. Zu Fuß! Ich hab Flügel. Das sagt mir ja auch keiner.", "Hinter dem Deich kommt ein Dorf. Und dahinter? Nicht umdrehen, mitgehen.", "78|60|.13|.03|67 69 71 72 74", 0),
        V(1, "Grüner Daumen", "lach", "Du hast den Deich bepflanzt. Die Schafe sagen danke. Und Mahlzeit.", "Eine Wiese, auf der nur Gras wächst, hat noch keiner angefasst.", "108|66|.1|.02|72 74 76 79 81", 4, 4),
        V(1, "Nur mal gucken", "klapper", "Acht Sachen angeguckt, nix gekauft. So macht meine Oma auch Urlaub.", "Gucken kostet nix. Viel gucken kostet auch nix.", "10|60|.1|.03|79 76 72 67", 2, 1),
        V(1, "Qual der Wahl", "steh", "Fünf Lieder angeguckt, keins gespielt. So steh ich auch immer vorm Kühlschrank.", "Fünf Türen auf, und durch keine durchgegangen.", "68|58|.14|.03|64 65 64 65 60", 1, 3),
        V(1, "Doppelt hält besser", "verbeug", "Die Lektion konntest du schon. Und machst sie noch mal? Freiwillig? Hut ab.", "Was man kann, kann man auch noch mal können.", "56|62|.13|.03|72 72 76 79", 7),
        V(1, "Nullnummer", "klapper", "Null Punkte. Fehlerfrei nichts gemacht. Das muss man erst mal schaffen.", "Auch wer gar nichts gewinnt, hat was erreicht. Genau genommen: nichts.", "57|66|.22|.03|58 57 56 55", 6, 4),
        V(1, "Sitzfleisch", "verbeug", "Du hast den ganzen Vorspann geguckt! Nächstes Mal gibt es Popcorn. Also Krabben.", "Wer ganz am Anfang nicht drängelt, sieht mehr.", "46|58|.1|.02|60 64 67 72 76 79", 7),
        V(1, "Gummiband", "stolper", "Jaulst du oder jaul ich? Der Ton ist jetzt seekrank.", "Hin und her und hin und her. Ein Ton ist auch nur ein Gummiband.", "80|50|.08|.01|60 64 60 64 60 64 60", 6, 4),
        V(1, "Drehwurm", "stolper", "Zehn Instrumente im Vorbeirennen. Mir dreht sich der Schnabel.", "Wer zu schnell durchs Orchester rennt, hört nur Wind.", "20|54|.06|.01|60 62 64 66 68 70 72 74 76", 7, 7),
        V(2, "Morgenglocke", "schreck", "Ich schlaf noch! Und ich heiß Onno, nicht Jakob.", "Ein Bruder hat verschlafen. Wo bleiben denn die Glocken?", "14|62|.42|.06|60 55 60", 3, 4, "", "d4-wecker"),
        V(2, "Auflaufend Wasser", "zeig", "Erst Geplätscher, dann Flut. Das nennt man auflaufend Wasser. Oder Crescendo.", "Erst ein Flüstern, dann immer ein bisschen mehr. Und dann steht die Flut im Zimmer.", "46|70|.07|.01|48 52 55 60 64 67 72 76 79", 6, 9),
        V(2, "Mäh-Dur, Mäh-Moll", "lach", "Mäh-Dur und Mäh-Moll! Der ganze Deich singt mit. Zweistimmig. Und schief.", "Drei stehen zusammen und lachen. Dann macht sich der mittlere ein Stück kleiner.", "109|58|.14|.02|60 64 67 64 60 63 67 63", 1),
        V(2, "Elführtje", "tee", "Elf Uhr, Elführtje! Die wichtigste Tasse zwischen der davor und der danach.", "Vormittags gibt es eine Stunde, die hat bei uns einen eigenen Namen und eine Kanne.", "8|58|.18|.04|72 76 79 76 84", 5, 6, "Elführtje = Teepause um elf"),
        V(2, "Einmal durchgecheckt", "lach", "Kopf, Schnabel, Bauch, Fuß. Alles dran. Die Plakette hält jetzt ein Jahr.", "Von oben nach unten, sagt die Frau Doktor. Und keine Station auslassen.", "12|62|.1|.05|84 79 72 60", 0, 4),
        V(2, "Käpt’n an Bord", "verbeug", "Käpt’n Onno meldet sich an Bord. Wo ist das Schiff? Ach. Das ist ein Klavier.", "Ein Bart allein fährt nicht zur See. Da fehlt noch Wind im Rücken.", "56|66|.16|.04|60 65 69 72", 7),
        V(2, "Anbaden", "hops", "Anbaden im Winter! Das Wasser ist herrlich. Sagt man, wenn man nix mehr spürt.", "Im Sommer kann das jeder. Zieh mir mal was Luftiges an, wenn der Teich zu ist.", "9|58|.07|.02|84 88 91 96 91 88", 6, 9),
        V(2, "Kuchenalarm", "hops", "Kuchen?! Wo? Du kannst doch nicht Kuchen schreiben, und dann ist da keiner!", "Manche Wörter wirken auf Möwen sofort. Eins davon krümelt. Hinschreiben reicht.", "13|66|.09|.02|72 76 79 84 79 84", 8, 2),
        V(2, "Eine Stunde futsch", "steh", "Heute ist die Uhr umgestellt. Mein Magen hat den Brief dazu nicht gekriegt.", "Zweimal im Jahr ist die Zeit nicht ganz dicht. Dann komm mal rein.", "115|72|.16|.18|72 67 72 67", 3, 3),
        V(2, "Überstunden", "tanz", "Längster Tag im Jahr! Die Sonne macht Überstunden. Ich nicht.", "An einem Tag im Jahr will die Sonne einfach nicht ins Bett.", "24|64|.12|.02|60 64 67 72 67 72 76", 7, 8),
        V(2, "Hausmusik", "tanz", "Drei Instrumente in einer Stube. Die Nachbarn sind begeistert. Sie ziehen um.", "Eins ist ein Solo, zwei sind ein Streit. Und wenn in der Stube noch eins steht?", "0|64|.11|.02|60 64 67 70 72 70 72", 1, 8),
        V(2, "Viel Platz", "steh", "Alles leer. Hallo? … Hallo? … Das Echo redet mehr als ich.", "Wo nichts mehr steht, hört man sich selber.", "73|54|.3|.4|67 67 67", 0, 3),
        V(2, "Dreimal gefunkelt", "zeig", "Eine Sternschnuppe! Ich hab mir was gewünscht. Riecht schon nach Fischbrötchen.", "Nachts ist da oben nicht alles festgeschraubt.", "8|58|.06|.01|96 93 91 88 86 84 81 79 76", 7, 9),
        V(2, "Volle Kapelle", "tanz", "Sechs Spuren! Und das bist alles du? Dann brauch ich ja sechs Autogramme.", "Eine Runde, in der kein Stuhl mehr frei ist.", "61|66|.12|.03|60 64 67 72 67 72", 1, 9),
        V(2, "Hm, geheimnisvoll", "zeig", "Geheimnisvoll, soso. Wer so eine Stimmung aussucht, hat was gefunden. Nämlich das hier.", "Im Studio heißt eine Stimmung genau so, wie du gerade guckst.", "99|52|.28|.03|57 60 64 68", 7),
        V(3, "Ist offen", "wink", "Wer klopft? Ach, das Klavier. Komm rein, ist offen.", "Fünf Töne fragen, zwei antworten. So klopft man bei Freunden an.", "115|84|.12|.1|67 60 60", 1),
        V(3, "Großes Gepäck", "lach", "B, A, G, A, G, E. Bagage! Das heißt Gepäck. Oder meine Verwandtschaft.", "Sechs Buchstaben vom Klavier, und der Koffer ist gepackt.", "58|66|.16|.03|58 57 55 57 55 52", 0, 9),
        V(3, "Norddeutsche Oper", "verbeug", "Ein Ton. Ganz lange nix. Derselbe Ton. Das war das Norddeutscheste, was ich je gehört hab.", "Ein Wort sagen. Eine halbe Minute aufs Meer gucken. Dasselbe Wort noch mal.", "48|56|.9|.2|60 60", 7),
        V(3, "Ganze Kurve", "klapper", "Bam, bam, badabam! Jetzt klatscht die ganze Kurve. Also Swantje und ich.", "Auf einem einzigen Ton kann man klatschen. Zwei lange Schritte, dann haben es die Füße eilig.", "118|76|.2|.06|50 50 50", 7, 7),
        V(3, "Kreisverkehr", "tanz", "Immer eine Quinte weiter, und irgendwann ist man wieder da. Wie mit dem Bus durch Emden.", "Eine Handbreit weiter, und noch eine, und noch eine. Wer so geht, kommt im Kreis an.", "4|60|.14|.02|48 55 62 69 76 83", 1, 7),
        V(3, "Der Maestro", "verbeug", "Frack, Stab, Frisur. Ruhe im Watt! Wir fangen mit der Pause an. Die kann ich auswendig.", "Er spielt kein Instrument und ist trotzdem der Wichtigste. Sagt er. Auch die Haare müssen sitzen.", "48|66|.2|.03|55 60 64 67 72", 1, 9),
        V(3, "Stiefel raus", "hops", "Was an den Füßen, und das heute? Dann guck mal rein. Da hat einer was reingetan.", "Einmal im Dezember lohnt sich gutes Schuhwerk. Auch für Möwen.", "9|62|.12|.03|79 83 86 91", 2, 7),
        V(3, "Vier Gleiche", "klapper", "Guck auf die Uhr. Vier Gleiche! Das schaff ich beim Würfeln nie.", "Zweimal am Tag sind sich alle vier Ziffern einig. Wer dann in der Stube sitzt …", "10|62|.1|.06|72 72 72 72 84", 7, 4, "", "c5-pokal"),
        V(3, "Glockenschlag", "verbeug", "Genau so viele Schläge, wie es geschlagen hat! Jetzt geht sie richtig. Das ging sie noch nie.", "Eine Uhr will nicht bloß angestupst werden. Sie will, dass du richtig zählst.", "14|58|.5|.1|67 64 60", 7, 6),
        V(3, "Widmung", "verbeug", "Ein Lied, das Onno heißt? Ich hab da was im Auge. Sand. Bestimmt Sand.", "Im Studio kann ein Lied heißen, wie es will. Nach mir hat noch nie einer eins benannt.", "40|58|.3|.02|64 67 72 71 72", 4, 9, "", "b7-buddelschiff") });
    static Versteck[] Nummern(Versteck[] l) { for (int i = 0; i < l.Length; i++) l[i].Id = "v" + (i + 1).ToString("00"); return l; }
    public static Versteck Such(string id) { return Alle.FirstOrDefault(x => x.Id == id); } public int Lohn { get { return lohn[Stufe]; } } public static int LohnFuer(string id) { var v = Such(id); return v == null ? lohn[0] : v.Lohn; }
    static readonly Dictionary<string, string> alteNamen = new Dictionary<string, string> { { "disco", "Deichdisco" }, { "schafe", "Bis sieben" }, { "sonne", "Da oben ist wer" }, { "heringe", "Heringsschauer" }, { "post", "Flaschenpost" }, { "uboot", "Sehrohr" }, { "fenster", "Besuch am Fenster" }, { "moebel", "Hüpfende Möbel" }, { "kluntje", "Nachgezählt" }, { "seegang", "Windstärke zehn" }, { "wort", "Tasten mit Buchstaben" }, { "schwarz", "Nur die schwarzen" }, { "moin", "Post für Onno" }, { "altschule", "Alte Schule" }, { "watt", "Watt in den Ohren" } };
    public static string NameVon(string id) { var v = Such(id); string n; return v != null ? v.Name : alteNamen.TryGetValue(id, out n) ? Spr.T(n) : id; }
    // Texte zu Onnos Sprüchen legen, einmal beim Start
    public static void Lege(Dictionary<string, List<Spruch>> l) { Fest.Sprueche(l); foreach (var v in Alle) { l["geheim:" + v.Id] = new List<Spruch> { new Spruch { Haltung = v.Haltung, Text = v.Text, Klein = v.Klein } }; l["tipp:" + v.Id] = new List<Spruch> { new Spruch { Haltung = "steh", Text = v.Tipp } }; } if (Spr.En) foreach (var k in new[] { "feed", "cabbage", "face" }) { var t = Spr.T("wort:" + k).Split('|'); if (t.Length > 1) l["geheim:wort:" + k] = new List<Spruch> { new Spruch { Haltung = t[0], Text = t[1] } }; } }
}

// Draußen: Blumen auf der Wiese, Sterne am Nachthimmel, Leute auf dem Weg
partial class OnnoBuehne {
    class Blume { public double X, Y, Weg, Zeit; public int Farbe; } readonly List<Blume> blumen = new List<Blume>(), sterne = new List<Blume>(); int gepflanzt, funkel; double sternLetzt = -99, schnuppe = -99; static readonly Brush stiel = F.B("#3F8F4C"), blumeMitte = F.B("#FFD93D"); static readonly Brush[] bluete = { F.B("#FF8FD0"), F.B("#FFFFFF"), F.B("#FF7A59"), F.B("#B79CF2"), F.B("#FFC857") };
    bool GastBei(Point q, double w) { if (Gast == null) return false; double x = q.X * 1000 / w, y = q.Y * 1000 / w; return Math.Abs(x - Gast.X) < 70 && y < Gast.Y + 14 && y > Gast.Y + Math.Max(-330, Gast.D.Umriss.Top) - 6; }
    bool Draussen(Point q, double w, double h, bool davor) {
        if (GastBei(q, w)) { Gast.Text = Spr.T("Moin!"); Gast.Sagt = Gast.Alt; Melde("gast", 1); return true; }
        if (q.Y > h * .71 && q.Y < h * .985) { if (blumen.Count > 13) blumen.RemoveAt(0); blumen.Add(new Blume { X = q.X / w, Y = q.Y / h, Weg = Strecke, Zeit = uhr, Farbe = blumen.Count == 0 ? 0 : (blumen[blumen.Count - 1].Farbe + 1) % bluete.Length }); Melde("blume", ++gepflanzt); if (gepflanzt >= 5) gepflanzt = 0; return true; }
        if (Nacht && !davor && q.Y < h * .56) { funkel = uhr - sternLetzt < 6 ? funkel + 1 : 1; sternLetzt = uhr; if (sterne.Count > 11) sterne.RemoveAt(0); sterne.Add(new Blume { X = q.X / w - HimmelWeg, Y = q.Y / h, Zeit = uhr }); Melde("stern", funkel); if (funkel == 3) { funkel = 0; schnuppe = uhr; } return true; }
        return false; }
}

partial class Fenster {
    static string[] alleGeheim; public static string[] AlleGeheim { get { return alleGeheim ?? (alleGeheim = Geheim.Concat(Versteck.Alle.Select(x => x.Id)).ToArray()); } } static bool Offen(int nr) { return Stand.Hole("geheim:" + Versteck.Alle[nr - 1].Id) == 0; }
    bool verProbe; double verZeit = -1; DateTime? verUhr; bool VerAktiv { get { return !Program.Test || verProbe; } } double VerJetzt { get { return verZeit >= 0 ? verZeit : Jetzt; } } DateTime VerUhr { get { return verUhr ?? DateTime.Now; } }
    // Einmal je Sekunde nachsehen genügt, nichts davon läuft im Bildtakt
    // Ein Fund hieß im Spielstand früher anders und soll nicht verloren gehen
    static void AlterFund() { var alt = "geheim:" + new string("imanok".Reverse().ToArray()); if (Stand.Hole(alt) > 0 && Stand.Hole("geheim:altschule") == 0) Stand.Setze("geheim:altschule", 1); }
    void VersteckeAn() { AlterFund(); Versteck.Lege(Spruch.Alle); var stups = onno.Gestupst; onno.Gestupst = wo => { stups(wo); VerStups(wo); }; var kraul = onno.Gekrault; onno.Gekrault = () => { kraul(); VerKraul(onno); }; if (Program.Test) return; var u = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) }; u.Tick += (s, e) => VerSekunde(); u.Start(); }
    void VersteckeStube() { var o = stube; var stups = o.Gestupst; o.Gestupst = wo => { stups(wo); VerStups(wo); }; var kraul = o.Gekrault; o.Gekrault = () => { kraul(); VerKraul(o); }; vOrte.Clear(); vGeschaut.Clear(); vTees = 0; vRuhig = 0; }

    // ---------- Stören verboten: Solange etwas läuft, wird still vorgemerkt ----------
    bool VerSpielt { get { return laeuft || loop.NimmtAuf || loop.Spielt || studio != null && (studio.Spielt || studio.NimmtAuf || studio.ProbeLaeuft) || mikro != null || stube == null && (lied != null || UebungLaeuft); } }
    bool VerFrei { get { if (VerSpielt || titel != null || auswertung != null || automat != null || stube == null && decke.Visibility == Visibility.Visible) return false; var v = (stube ?? onno).V; return stube == null && v.Versteckt || v.Akt != "einflug" && v.Akt != "abflug" && v.Akt != "auftauchen"; } }
    bool VerUrlaub { get { return OnnoArt == 2 && stube == null; } }
    readonly List<int> vWartet = new List<int>(); int vFrei;
    // Nichts klingt ins Spiel hinein: erst nach zwei Sekunden Stille
    readonly List<int> vNachher = new List<int>(); double vGespielt = -9; void VerNachher(int nr) { if (!vNachher.Contains(nr)) vNachher.Add(nr); }
    void VerStille() { if (vNachher.Count == 0 || VerJetzt - vGespielt < 2 || (stube ?? onno).Spricht) return; int nr = vNachher[0]; vNachher.RemoveAt(0); Ver(nr); }
    void Ver(int nr) { if (!VerAktiv || onno == null || VerUrlaub) return; if (VerFrei) { VerLos(nr); return; } if (Offen(nr) && !vWartet.Contains(nr)) vWartet.Add(nr); }
    void VerLos(int nr) {
        var v = Versteck.Alle[nr - 1]; if (Bald("v:" + nr, stube == null ? 900 : 25) && !Offen(nr)) return; onnoLetzt = Jetzt; vFrei = 0;
        if (v.Klang != null) { var t = v.Klang.Split('|'); Func<string, double> z = x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture); Klangfolge((int)z(t[0]), (int)z(t[1]), t[4], z(t[2]), z(t[3])); }
        Entdeckt(v.Id); if (v.Streu < 0) return; if (stube != null) stube.V.Streue(v.Streu, v.Zahl, v.Streu == 3 ? "z" : null); else if (!Program.Test) OnnoGleich(1.5, () => { if (stube == null && !onno.V.Versteckt) onno.V.Streue(v.Streu, v.Zahl, v.Streu == 3 ? "z" : null); }); }
    // Seltener Trödel zum Fund. Was schon da ist, gibt es nicht noch einmal
    static string VerDazu(string id) { var v = Versteck.Such(id); var d = v == null || v.Dazu == null ? null : Ding.Such(v.Dazu); if (d == null) return ""; var s = new Stueck { D = d }; if (Laden.Hat(s)) return ""; Stand.Setze("hab:" + s.Key, Math.Max(1, Laden.TagNr(DateTime.Now) + 10)); return " " + Spr.F("Dazu ein Fundstück: {0}.", d.Name); }

    // ---------- Töne ----------
    readonly List<int> vTon = new List<int>(), vLaut = new List<int>(); readonly List<double> vZeit = new List<double>();
    void VerHoeren(int m) {
        if (!VerAktiv) return; vGespielt = VerJetzt; if (VerSpielt || lied != null || UebungLaeuft || automat != null) { vTon.Clear(); vZeit.Clear(); vLaut.Clear(); return; } vRuhig = 0; int nr = VerTon(m, staerke, VerJetzt); if (nr == 0) return; vTon.Clear(); vZeit.Clear(); vLaut.Clear(); onnoLetzt = Jetzt; VerNachher(nr); }
    static readonly int[] vRunter = { -1, -2, -2, -2, -1, -2, -2 }, vJakob = { 2, 2, -4, 0, 2, 2, -4 }, vKlopf = { -5, 0, 2, -2, 4, 1 }, vGepaeck = Spr.En ? new[] { 11, 9, 7, 7, 9, 7, 4 } : new[] { 10, 9, 7, 9, 7, 4 };
    bool VerEndet(int[] f, double hoechstens) { int s = vTon.Count - f.Length - 1; if (s < 0) return false; for (int i = 0; i < f.Length; i++) if (vTon[s + i + 1] - vTon[s + i] != f[i] || !VerAbstand(s + i, .07, hoechstens)) return false; return true; }
    bool VerWort(int[] w) { int s = vTon.Count - w.Length; if (s < 0) return false; for (int i = 0; i < w.Length; i++) if (vTon[s + i] % 12 != w[i] || i > 0 && !VerAbstand(s + i - 1, .07, 2.4)) return false; return true; }
    bool VerAbstand(int i, double von, double bis) { double g = vZeit[i + 1] - vZeit[i]; return g >= von && g <= bis; }
    static int Tonart(IEnumerable<int> drei, int terz) { var s = new HashSet<int>(drei.Select(x => x % 12)); if (s.Count == 3) foreach (int g in s) if (s.Contains((g + terz) % 12) && s.Contains((g + 7) % 12)) return g; return -1; }
    // Welches Geheimnis endet mit diesem Ton? 0 heißt: keins
    int VerTon(int m, int v, double zeit) {
        vTon.Add(m); vZeit.Add(zeit); vLaut.Add(v); if (vTon.Count > 16) { vTon.RemoveAt(0); vZeit.RemoveAt(0); vLaut.RemoveAt(0); } int n = vTon.Count; if (n < 2) return 0; double luecke = zeit - vZeit[n - 2];
        if (vTon[n - 2] == m && luecke >= 25 && luecke <= 90 && (n == 2 || vZeit[n - 2] - vZeit[n - 3] > 4)) return 33; if (luecke > 3) return 0;
        if (m == Ton.Von && vTon[n - 2] == Ton.Bis || m == Ton.Bis && vTon[n - 2] == Ton.Von) return 2; if (VerEndet(vRunter, 1.6)) return 1; if (VerEndet(vJakob, 2)) return 16; if (VerEndet(vKlopf, 2.4)) return 31;
        if (n >= 5) { bool gleich = true; for (int i = n - 5; i < n; i++) gleich &= vTon[i] == m; if (gleich) { double a1 = vZeit[n - 4] - vZeit[n - 5], a2 = vZeit[n - 3] - vZeit[n - 4], b1 = vZeit[n - 2] - vZeit[n - 3], b2 = luecke, a = (a1 + a2) / 2; if (a > .26 && a < 1.2 && Math.Abs(a1 - a2) < a * .25 && b1 > a * .32 && b1 < a * .68 && b2 > a * .32 && b2 < a * .68) return 34; } }
        if (n >= 6) { if (VerWort(vGepaeck)) return 32; bool quint = true, quart = true, abstand = true; for (int i = 0; i < 5; i++) { int j = n - 6 + i; int q = ((vTon[j + 1] - vTon[j]) % 12 + 12) % 12; quint &= q == 7; quart &= q == 5; abstand &= VerAbstand(j, .07, 2.4); } if (abstand && (quint || quart)) return 35; if (zeit - vZeit[n - 6] < 8) { int g = Tonart(vTon.Skip(n - 6).Take(3), 4); if (g >= 0 && g == Tonart(vTon.Skip(n - 3), 3)) return 18; } }
        if (n >= 7 && vLaut[n - 1] - vLaut[n - 7] >= 40) { bool auf = true; for (int i = n - 7; i < n - 1 && auf; i++) auf = vLaut[i + 1] - vLaut[i] >= 2 && VerAbstand(i, .07, 1.8); if (auf) return 17; } return 0; }

    // ---------- Hebel, Drehregler, Klicks, Getipptes ----------
    int vSeite, vHin; double vHebelZeit = -9; void VerHebel(int regler, int wert) { if (!VerAktiv || regler != 0 || automat != null || titel != null) return; int s = wert < 2600 ? -1 : wert > 13800 ? 1 : 0; if (s == 0 || s == vSeite) return; double j = VerJetzt; vHin = j - vHebelZeit < 1.6 ? vHin + 1 : 1; vHebelZeit = j; vSeite = s; if (vHin == 5) { vHin = 0; if (!VerSpielt) VerNachher(14); } }
    readonly List<KeyValuePair<double, string>> vKlaenge = new List<KeyValuePair<double, string>>(); void VerInstrument(string name) { if (!VerAktiv || VerSpielt) return; double j = VerJetzt; vKlaenge.RemoveAll(x => j - x.Key > 12 || x.Value == name); vKlaenge.Add(new KeyValuePair<double, string>(j, name)); if (vKlaenge.Count >= 10) { vKlaenge.Clear(); Ver(15); } }
    int vKrauler; double vKraulZeit = -999; void VerKraul(Onno o) { if (!VerAktiv || o.V.Akt != "kraul") return; double j = VerJetzt; vKrauler = j - vKraulZeit < 60 ? vKrauler + 1 : 1; vKraulZeit = j; if (vKrauler == 3) { vKrauler = 0; Ver(3); } }
    int vStation; double vStationZeit; void VerStups(string wo) { if (!VerAktiv) return; int n = wo == "hut" || wo == "kopf" ? 0 : wo == "schnabel" ? 1 : wo == "bauch" ? 2 : wo == "fuss" ? 3 : -1; if (n < 0) return; double j = VerJetzt; if (n == 0) { vStation = 1; vStationZeit = j; return; } if (n == vStation - 1) return; vStation = n == vStation && j - vStationZeit < 25 ? n + 1 : 0; if (vStation == 4) { vStation = 0; Ver(20); } }
    void VerTippt() { if (VerAktiv && stube != null && (getippt.EndsWith(",K,U,C,H,E,N") || Spr.En && getippt.EndsWith(",C,A,K,E"))) { getippt = ""; Ver(23); } }
    int vSchlag; double vSchlagZeit; void VerBuehne(string was, int n) {
        vRuhig = 0; if (was == "gast") { if (StimmeAn) klang.An(9, 76, 60); Ver(6); } else if (was == "blume") { if (StimmeAn) klang.An(9, 75, 54); if (n == 5) Ver(8); } else if (was == "stern") { if (StimmeAn) klang.An(9, 81, 40 + n * 10); if (n == 3) Ver(28); }
        else if (was == "uhr") { double j = VerJetzt; vSchlag = j - vSchlagZeit < 2.2 ? vSchlag + 1 : 1; vSchlagZeit = j; } }

    // ---------- Einmal je Sekunde ----------
    readonly HashSet<string> vOrte = new HashSet<string>(), vGeschaut = new HashSet<string>(); readonly HashSet<Lied> vLieder = new HashSet<Lied>(); Lek vLek; bool vLekAlt; int vLekSek, vTees, vRuhig, vTitel, vStimmung = -2, vGeld; Point vMaus; bool vNull;
    static readonly string[] vDunkel = { "c4-sonnenbrille", "a3-pilotenbrille", "a3-sternbrille", "b4-melonenbrille" }, vBaden = { "b4-badeanzug", "a6-schwimmring", "c5-badekappe", "b4-hawaiihemd", "b4-schnorchel" }, vMusik = { "klavier", "fluegel", "gitarre", "schlagzeug", "grammophon", "plattenspieler", "harfe", "orgel", "trommel", "cello", "geige", "akkordeon" };
    static bool Traegt(string platz, params string[] ids) { var s = Laden.An(platz); return s != null && ids.Contains(s.D.Id); }
    void VerSekunde() {
        if (!VerAktiv || onno == null) return; if (titel != null) { if (++vTitel == 25) Ver(13); return; } VerLiefern(); VerStille(); double j = VerJetzt; var z = VerUhr;
        // Lieder, Lektion, Looper, Studio, Spielhalle
        if (laeuft) vLieder.Clear(); else if (tab == "Songs" && lied != null && vorgabe == null && Offen(10) && vLieder.Add(lied) && vLieder.Count == 5) { vLieder.Clear(); Ver(10); }
        if (lektion != null && lektion != vLek) { vLek = lektion; vLekAlt = Fertig(lektion); vLekSek = 0; } else if (lektion != null && vLekAlt && ++vLekSek == 20) Ver(11);
        if (automat != null) { bool aus = automat.Zustand == "ende" && automat.Spiel != null && automat.Spiel.Punkte == 0; if (aus && !vNull) Ver(12); vNull = aus; }
        if (Offen(29) && loop.Voll && !loop.NimmtAuf) Ver(29);
        if (tab == "Studio" && studio != null) { if (Offen(30)) { int s = studio.Stimmung; if (s == 5 && vStimmung >= -1 && vStimmung != 5 && stimmungSelbst && studio.Bausteine.Count > 0) Ver(30); vStimmung = s; } if (Offen(40) && string.Equals((studio.Name ?? "").Trim(), "onno", StringComparison.OrdinalIgnoreCase)) Ver(40); }
        if (stube == null || automat != null) { vRuhig = 0; return; }
        // In der Teestube
        var b = stube.B; if (vSchlag > 0 && j - vSchlagZeit >= 2.2) { int soll = z.Hour % 12 == 0 ? 12 : z.Hour % 12; bool stimmt = vSchlag == soll; vSchlag = 0; if (stimmt) Ver(39); }
        if (tees != vTees) { bool mehr = tees > vTees; vTees = tees; vRuhig = 0; if (mehr && z.Hour == 11) Ver(19); }
        if (Offen(5)) { var p = Mouse.GetPosition(this); if ((p - vMaus).Length > 2 || stube.Spricht || !IsActive && !Program.Test) vRuhig = 0; vMaus = p; if (++vRuhig == 180) Ver(5); }
        if (Offen(7) && !b.Drinnen && b.Hintergrund == null && b.Orte.Count > 3 && vOrte.Add(b.OrtName) && vOrte.Count >= 5) Ver(7);
        if (Offen(9)) { if (Laden.Geld < vGeld) vGeschaut.Clear(); vGeld = Laden.Geld; if (stubeTab == "laden" && schau != null && !Laden.Hat(schau) && vGeschaut.Add(schau.D.Id) && vGeschaut.Count >= 8) Ver(9); }
        if (Offen(4) && (z.Hour >= 21 || z.Hour < 5) && (Traegt("brille", vDunkel) || Laden.An("hut") == null && Hut.Jetzt == "Sonnenbrille")) Ver(4);
        if (Offen(21) && Traegt("bart", "bart-kaeptn") && Traegt("ruecken", "umhang-kaeptn")) Ver(21);
        if (Offen(36) && Traegt("koerper", "a4-smoking") && Traegt("bart", "b1-taktstock") && Traegt("hut", "b1-maestrohaar", "a10-zylinder")) Ver(36);
        if (Offen(22) && (z.Month == 12 || z.Month < 3) && (Traegt("koerper", vBaden) || Traegt("ruecken", vBaden) || Traegt("hut", vBaden) || Traegt("brille", vBaden))) Ver(22);
        if (Offen(37) && z.Month == 12 && (z.Day == 5 || z.Day == 6) && Laden.An("fuss") != null) Ver(37);
        if (Offen(24) && z.DayOfWeek == DayOfWeek.Sunday && (z.Month == 3 || z.Month == 10) && z.Day > 24) Ver(24); if (Offen(25) && z.Month == 6 && z.Day == 21) Ver(25);
        if (Offen(38) && z.Hour == z.Minute && (z.Hour == 11 || z.Hour == 22)) Ver(38);
        if (b.Drinnen && Offen(26) && b.Moebel.Select(x => x.S.D.Id).Where(x => vMusik.Any(x.Contains)).Distinct().Count() >= 3) Ver(26); if (b.Drinnen && Offen(27) && !b.Moebel.Any(x => x.Art != "wand" && x.Art != "teppich")) Ver(27); }
    // Vorgemerktes kommt erst, wenn drei Sekunden lang wirklich nichts los ist
    void VerLiefern() { if (vWartet.Count == 0 || VerUrlaub) return; if (!VerFrei || (stube ?? onno).Spricht) { vFrei = 0; return; } if (++vFrei < 3) return; int nr = vWartet[0]; vWartet.RemoveAt(0); if (Offen(nr)) VerLos(nr); }

    // ---------- Übersicht auf der Karte: Gefundenes mit Namen, der Rest bleibt ein Fragezeichen ----------
    void GeheimSag(string gruppe) { if (stube != null && stube.V.Akt != "abflug" && stube.V.Akt != "einflug") OnnoSpruch(gruppe); }
    UIElement GeheimListe() {
        var w = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) }; foreach (var x in AlleGeheim.OrderBy(x => Stand.Hole("geheim:" + x) > 0 ? 0 : 1)) { var id = x; bool da = Stand.Hole("geheim:" + id) > 0; var t = Ui.Fett(da ? Versteck.NameVon(id) : "?", 13, da ? F.Dunkel : F.Text2); t.TextAlignment = TextAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 26, MinWidth = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 6, 6), Padding = da ? new Thickness(11, 0, 11, 1) : new Thickness(0), Background = da ? F.Sonne : F.Flaeche, Cursor = Cursors.Hand, Child = t }; string gruppe = !da ? "tipp:" + id : id == "wort" ? "geheim:wort:bach" : "geheim:" + id; b.MouseLeftButtonUp += (o, e) => { e.Handled = true; GeheimSag(gruppe); }; w.Children.Add(b); } return w; }

    // ---------- Selbsttest. Die Namen verraten nichts ----------
#if PROBE
    void ProbeVerRuhe(Action<string, bool> ok) {
        DeckeZu(); Wechsle("Instrumente"); vWartet.Clear(); Stand.Setze("geheim:v01", 1); geheimZeit.Remove("v:1"); double letzt = -1; int mal = 0; bool mitten = false; var toene = new[] { 72, 71, 69, 67, 65, 64, 62, 60, 62, 64, 65 };
        Action<bool> schau = spielt => { VerSekunde(); double t; if (geheimZeit.TryGetValue("v:1", out t) && t != letzt) { letzt = t; mal++; mitten |= spielt; } };
        for (int i = 0; i < 5; i++) { foreach (int m in toene) { verZeit += .3; GeheimHoeren(m); schau(true); } for (int s = 0; s < 30; s++) { verZeit += 1; schau(false); } } ok("Verstecke stören nicht beim Spielen: " + mal + (mitten ? ", mittendrin" : ""), mal == 1 && !mitten);
        Stand.Setze("geheim:v01", 0); var art = Stand.Hole("onno"); Stand.Setze("onno", 2); for (int i = 0; i < 2; i++) { foreach (int m in toene) { verZeit += .3; GeheimHoeren(m); } for (int s = 0; s < 8; s++) { verZeit += 1; VerSekunde(); } } ok("Verstecke halten sich an Onnos Urlaub", OnnoArt == 2 && Offen(1) && vWartet.Count == 0); Stand.Setze("onno", art); }
    void ProbeVerstecke(Action<string, bool> ok, Action<string> foto, Action<double> onnoLauf) {
        verProbe = true; verZeit = 1000; verUhr = new DateTime(2027, 5, 11, 14, 5, 0); Ding.Datum = verUhr; Ding.Stunde = 14; int altGeld = Laden.Geld; Stand.Setze("muenzen", 1000); foreach (var x in AlleGeheim) Stand.Setze("geheim:" + x, 0); foreach (var x in new[] { "d4-wecker", "c5-pokal", "b7-buddelschiff" }) Stand.Setze("hab:" + x + ":0", 0); DeckeZu(); Wechsle("Instrumente");
        ok("Verstecke: 40 Stück, alle Namen und Texte verschieden", Versteck.Alle.Length == 40 && Versteck.Alle.Select(x => x.Name).Distinct().Count() == 40 && Versteck.Alle.Select(x => x.Text).Distinct().Count() == 40 && Versteck.Alle.Select(x => x.Tipp).Distinct().Count() == 40 && Versteck.Alle.All(x => x.Klang != null && (x.Dazu == null || Ding.Such(x.Dazu) != null))); ok("Verstecke: " + string.Join(", ", Enumerable.Range(1, 3).Select(s => Versteck.Alle.Count(x => x.Stufe == s).ToString()).ToArray()) + " nach Schwierigkeit, Finderlohn zusammen " + Versteck.Alle.Sum(x => x.Lohn), Versteck.Alle.Sum(x => x.Lohn) + 200 <= 1500);
        Action<int> sek = n => { for (int i = 0; i < n; i++) { verZeit += 1; VerSekunde(); } }; Action<string, double> spiel = (s, g) => { verZeit += 10; foreach (var x in s.Split(' ')) { verZeit += g; GeheimHoeren(int.Parse(x)); } }; Action<string, string> an = (platz, id) => Laden.Zieh(platz, id == null ? null : new Stueck { D = Ding.Such(id) }); Action nackt = () => { foreach (var p in Ding.Kleid) Laden.Zieh(p, null); }; Action<string> tag = s => verUhr = DateTime.ParseExact(s, "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        Func<string[], List<Platziert>> stell = l => l.Select((x, i) => new Platziert { S = new Stueck { D = Ding.Such(x) }, X = 180 + i * 210, Y = 690 }).ToList();
        // Auslösen, Wirkung prüfen, noch einmal auslösen: Beim zweiten Mal gibt es nichts mehr
        Action<int, Action, bool> probe = (nr, los, bild) => {
            var v = Versteck.Alle[nr - 1]; if (stube != null) { stube.Still(); stube.V.Spiele("steh"); } vWartet.Clear(); vNachher.Clear(); Stand.Setze("geheim:" + v.Id, 0); int g0 = Laden.Geld; los(); sek(8); bool da = !Offen(nr); int lohn = Laden.Geld - g0; bool sagt = stube == null || stube.Spricht; if (bild) { onnoLauf(2.6); if (stube != null) stube.B.InvalidateVisual(); Warte(150); foto("versteck-" + nr.ToString("00")); } verZeit += 1000; if (stube != null) stube.Still(); los(); sek(8); int danach = Laden.Geld - g0 - lohn;
            ok("Versteck " + nr + " geht" + (da && lohn == v.Lohn && danach == 0 && sagt && vWartet.Count == 0 ? "" : " (gefunden " + da + ", Lohn " + lohn + ", danach " + danach + ", sagt " + sagt + ")"), da && lohn == v.Lohn && danach == 0 && sagt && vWartet.Count == 0); };
        ZeigeTeestube(); DeckeSofort(); var b = stube.B; b.Spaziert = false; drinnen = false; BuehneLaden(); staerke = 80; double w = b.ActualWidth, h = b.ActualHeight; nackt();
        probe(1, () => spiel("72 71 69 67 65 64 62 60", .3), true); probe(2, () => spiel(Ton.Von + " " + Ton.Bis, .8), false); probe(16, () => spiel("60 62 64 60 60 62 64 60", .4), false); probe(31, () => spiel("72 67 67 69 67 71 72", .3), false); probe(32, () => spiel(Spr.En ? "71 69 67 67 69 67 64" : "70 69 67 69 67 64", .4), false); probe(35, () => spiel("36 43 50 57 64 71", .5), false);
        probe(18, () => { spiel("60 64 67", .01); verZeit -= 9; foreach (int m in new[] { 60, 63, 67 }) GeheimHoeren(m); }, false); probe(33, () => { spiel("64", 1); verZeit += 30; GeheimHoeren(64); }, false); probe(17, () => { verZeit += 10; for (int i = 0; i < 7; i++) { staerke = 40 + i * 9; verZeit += .3; GeheimHoeren(60 + i % 3); } staerke = 80; }, false); probe(34, () => { verZeit += 10; foreach (var g in new[] { .5, .6, .6, .3, .3 }) { verZeit += g; GeheimHoeren(62); } }, false);
        probe(3, () => { for (int i = 0; i < 3; i++) { stube.Still(); stube.V.Spiele("steh"); verZeit += 5; stube.Gekrault(); } }, true); probe(20, () => { foreach (var x in new[] { "hut", "schnabel", "bauch", "fuss" }) { verZeit += 1; stube.Gestupst(x); } }, false); probe(23, () => { foreach (var k in Spr.En ? new[] { Key.C, Key.A, Key.K, Key.E } : new[] { Key.K, Key.U, Key.C, Key.H, Key.E, Key.N }) Tippt(k); }, false);
        probe(5, () => sek(185), false); probe(14, () => { foreach (int x in new[] { 0, 16383, 0, 16383, 0, 16383 }) { verZeit += .4; Hebel(0, x); } Hebel(0, 8192); }, false);
        // Draußen
        probe(6, () => { b.Komm(OnnoBuehne.Sorte("gast").First(), 1); b.Gast.X = 250; b.Umgebung(new Point(.25 * w, .60 * w)); }, true); b.Gast = null; probe(8, () => { for (int i = 0; i < 5; i++) b.Umgebung(new Point((.1 + i * .17) * w, (i % 2 * .1 + .8) * h)); }, true);
        Ding.Stunde = 23; probe(28, () => { for (int i = 0; i < 3; i++) b.Umgebung(new Point((.3 + i * .12) * w, (.34 + i % 2 * .1) * h)); }, false); b.Weiter(.5); b.Weiter(.1); b.InvalidateVisual(); foto("versteck-28"); Ding.Stunde = 14; b.OrteLaden(); probe(7, () => { vOrte.Clear(); for (int i = 0; i < 6; i++) { b.Strecke = b.Pos(i); sek(1); } b.Strecke = 0; }, false);
        // Drinnen
        drinnen = true; BuehneLaden(); probe(26, () => { b.Moebel = stell(new[] { "a8-klavier", "c7-gitarre", "c7-schlagzeug" }); sek(1); }, true); probe(27, () => { b.Moebel = new List<Platziert>(); sek(1); }, true);
        verUhr = new DateTime(2027, 5, 11, 15, 5, 0); probe(39, () => { b.Moebel = stell(new[] { "a8-standuhr" }); var u = b.Moebel[0].Umriss; for (int i = 0; i < 3; i++) { verZeit += .6; b.Umgebung(new Point((u.X + u.Width / 2) * w / 1000, (u.Y + u.Height / 2) * w / 1000)); } }, true); Stand.Setze("geheim:v39", 0); int gg = Laden.Geld; for (int i = 0; i < 4; i++) { verZeit += .6; VerBuehne("uhr", 1); } sek(4); ok("Versteck 39 nur, wenn es stimmt", Offen(39) && Laden.Geld == gg); Stand.Setze("geheim:v39", 1); BuehneLaden();
        // Kleidung und Kalender
        probe(21, () => { an("bart", "bart-kaeptn"); an("ruecken", "umhang-kaeptn"); BuehneLaden(); sek(1); }, true); nackt(); probe(36, () => { an("bart", "b1-taktstock"); an("koerper", "a4-smoking"); an("hut", "b1-maestrohaar"); BuehneLaden(); sek(1); }, true); nackt(); tag("2027-05-11 22:10"); probe(4, () => { an("brille", "c4-sonnenbrille"); BuehneLaden(); sek(1); }, false); nackt(); tag("2027-01-20 14:00"); probe(22, () => { an("koerper", "b4-badeanzug"); BuehneLaden(); sek(1); }, true); nackt(); tag("2027-12-06 14:00"); probe(37, () => { an("fuss", "stiefel-gummi"); sek(1); }, false); nackt(); BuehneLaden();
        tag("2027-05-11 11:30"); probe(19, () => { OnnoTee(); sek(1); }, false); tees = vTees = 0; tag("2027-03-28 14:00"); probe(24, () => sek(1), false); tag("2027-06-21 14:00"); probe(25, () => sek(1), false); tag("2027-05-11 11:11"); probe(38, () => sek(1), false); tag("2027-05-11 14:05"); ok("Versteck 38 bringt ein Fundstück, aber nur eins", Stand.Hole("hab:c5-pokal:0") > 0 && VerDazu("v38") == "");
        // Laden
        StubeTab("laden"); probe(9, () => { vGeschaut.Clear(); foreach (var x in Ding.Alle.Where(x => x.IstKleid && x.Preis > 0 && !Laden.Hat(new Stueck { D = x })).Take(8).ToList()) { Schau(new Stueck { D = x }); sek(1); } SchauZu(); }, false); DeckeZu();
        // Rund ums Klavier. Hier ist Onnos Stube zu, vorgemerkt wird trotzdem
        probe(15, () => { foreach (var i in instrumente.Take(10).ToList()) { verZeit += .5; Waehle(i, true); } }, false); Waehle(instrumente[0], false); probe(13, () => { titel = new Titelbild(); vTitel = 0; sek(26); titel = null; }, false);
        Wechsle("Songs"); probe(10, () => { foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories).Take(5)) { Oeffne(f); sek(1); } Stopp(); }, false); Wechsle("Lernen"); Stand.Merke("lektion:" + lektionen[0].Id, 1); probe(11, () => { vLek = null; Beginne(lektionen[0]); sek(22); ok("Versteck 11 wartet, bis die Übung vorbei ist", Offen(11) == (vWartet.Count == 1)); Stopp(); ZeigeLektionen(); }, false);
        Wechsle("Studio"); int stimmung = studio.Stimmung; string name = studio.Name; { bool auf = Offen(30); int wartet = vWartet.Count; stimmungSelbst = false; studio.SetzeStimmung(0); sek(2); studio.SetzeStimmung(5); sek(1); ok("Eine mitgebrachte Stimmung bleibt unkommentiert", Offen(30) == auf && vWartet.Count == wartet); } probe(30, () => { studio.SetzeStimmung(0); sek(2); stimmungSelbst = true; studio.SetzeStimmung(5); sek(1); }, false); studio.SetzeStimmung(Math.Max(0, stimmung)); probe(40, () => { studio.Name = " onno "; sek(1); studio.Name = name; }, false); studio.Name = name; Wechsle("Instrumente");
        var feld = typeof(Looper).GetField("spuren", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); var spuren = (List<Spur>)feld.GetValue(loop); var schloss = typeof(Looper).GetField("schloss", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(loop); var alteSpuren = spuren.ToList();
        probe(29, () => { lock (schloss) while (spuren.Count < 6) spuren.Add(new Spur { Mit = instrumente[0] }); sek(1); }, false); lock (schloss) { spuren.Clear(); spuren.AddRange(alteSpuren); } // der Looper läuft nebenher
        foreach (var x in Ding.Alle.Where(x => x.Id == "spielautomat")) Stand.Setze("hab:" + x.Id + ":0", 1); probe(12, () => { ZeigeAutomat(); vNull = false; automat.Spiel.Punkte = 0; automat.Zustand = "ende"; sek(1); DeckeZu(); DeckeZu(); }, false);
        // Ein ganz normales Lied: nichts davon darf sich melden, auch wenn die Töne passen würden
        DeckeZu(); foreach (var x in AlleGeheim) Stand.Setze("geheim:" + x, 0); vWartet.Clear(); Wechsle("Songs"); zeigAuswertung = false; modus = "mitspielen"; hand = "b"; Oeffne(Directory.GetFiles("Lieder", "Alle meine Entchen.mid", SearchOption.AllDirectories)[0]); VonVorn(); vLieder.Clear(); int takte = 0, toene = 0; while (!fertig && takte++ < 40000) { laeuft = true; foreach (var n in lied.Noten.Where(n => n.Mein && !n.Ok && Math.Abs(n.T - T) < .02).ToList()) { toene++; verZeit += .02; GeheimHoeren(n.M); SongTon(n.M); if (fertig) break; } if (!fertig) Schritt(.02); verZeit += .02; if (takte % 50 == 0) VerSekunde(); }
        laeuft = true; spiel("72 71 69 67 65 64 62 60 62 64 60 60 62 64 60", .3); sek(5); laeuft = false; Wechsle("Instrumente"); sek(10); ok("Ein normal gespieltes Lied löst keins aus (" + toene + " Töne)", toene > 40 && Gefunden == 0 && vWartet.Count == 0);
        ProbeVerRuhe(ok);
        // Und bei allen anderen Liedern: Würde die Erkennung überhaupt ständig zuschlagen, wenn man frei spielt?
        int treffer = 0, stuecke = 0; foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { Lied l; try { l = Lied.Lade(f); } catch (Exception) { continue; } stuecke++; vTon.Clear(); vZeit.Clear(); vLaut.Clear(); foreach (var n in l.Noten.Where(x => x.Hand == 'r').OrderBy(x => x.T)) { int nr = VerTon(n.M, 80, n.T); if (nr > 0) { treffer++; vTon.Clear(); vZeit.Clear(); vLaut.Clear(); } } } ok("Frei gespielt melden sich die Töne selten: " + treffer + " mal in " + stuecke + " Liedern", treffer < stuecke); vTon.Clear(); vZeit.Clear(); vLaut.Clear();
        // Alles gefunden: einmal Zuschlag. Die Karte zeigt Namen und Fragezeichen
        ZeigeTeestube(); DeckeSofort(); foreach (var x in AlleGeheim) Stand.Setze("geheim:" + x, 1); Stand.Setze("geheim:v01", 0); int vor = Laden.Geld; Entdeckt("v01"); int zu = Laden.Geld - vor; Entdeckt("v01"); ok("Alle " + AlleGeheim.Length + " gefunden: einmal Zuschlag", zu == 210 && Laden.Geld == vor + 210 && Gefunden == AlleGeheim.Length); stube.Still(); StubeTab("serie"); stubeRolle.ScrollToEnd(); foto("versteck-karte-voll");
        foreach (var x in AlleGeheim) Stand.Setze("geheim:" + x, 0); foreach (var x in new[] { "disco", "wort", "v03", "v12", "v18", "v27", "v38" }) Stand.Setze("geheim:" + x, 1); SeiteZeigen(); stubeRolle.ScrollToEnd(); foto("versteck-karte"); GeheimSag("tipp:v36"); onnoLauf(4); foto("versteck-hinweis");
        foreach (var x in AlleGeheim) Stand.Setze("geheim:" + x, 0); Stand.Setze("muenzen", altGeld); nackt(); stube.Still(); Ding.Datum = null; Ding.Stunde = -1; DeckeZu(); HinweisWeg(); verProbe = false; verZeit = -1; verUhr = null; vWartet.Clear(); vNachher.Clear(); geheimZeit.Clear(); }
#endif
}
}
