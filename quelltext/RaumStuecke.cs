// Räume: Ein Song oder Set in benannte Teile zerlegt und wieder zusammengesetzt. Ohne Netz, ohne Oberfläche
//
// Jeder Teil ist ein kurzer Text unter einem Namen. So ändern zwei Leute gleichzeitig verschiedene Dinge, ohne sich etwas wegzunehmen:
//   k Tempo (nur im Studio, im DJ-Set gibt es der gemeinsame Takt vor)   h Akkorde   t Tonart   p Raster und „von allein“   z:Zeile Szene   w:Spur:Zeile „läuft weiter“
//   s:Spur eine Spur mit Reglern, Namen, Verlauf und Überblender   m:Kennung ein Muster mit seinen Tönen   b:Spur:Anfang ein Baustein oder eine Kachel. Leer heißt: gibt es nicht mehr
//
// Zwei Fassungen: die eigene (mit eigenen Namen und Aufnahmen, bleibt auf dem Gerät) und die öffentliche, die hinausgeht. Oeffentlich() macht aus der einen die andere, Zurueck() setzt das Eigene wieder ein.
// Pruefe() lässt nur durch, was genau so aussehen darf. Es gilt in beide Richtungen: Was von anderen kommt, ist fremd, und was hinausgeht, enthält keinen freien Text
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Klavier {
static class Stuecke {
    public const int HoechstTeile = 2500, HoechstTeil = 36000 /* passt immer in eine Nachricht */, HoechstAlles = 600000, HoechstNoten = 3500;
    // Was das Programm mitbringt. Stellt das Fenster ein (SeiteRaum.cs), der Selbsttest ebenso
    public static HashSet<string> Klaenge = new HashSet<string>(); /* Instrumente und Schlagzeuge */ public static Func<string, bool> Knaller = k => false; /* mitgelieferter Klang am Stück, §Paket/Datei */
    public static string Ersatzton = "Flügel", Ersatztrommel = "Flügel"; public static Func<double, string> Ersatzklang = lang => "Flügel"; // so viele Schläge lang
    public static Func<string, string> Original = id => null; // ein mitgeliefertes Muster als Teil, null = kennt diese Fassung nicht
    static bool gerichtet; public static void Richte(List<Instrument> instrumente) {
        if (gerichtet) return; gerichtet = true; var alle = StudioPakete.Alle(instrumente).SelectMany(p => p.Muster).ToList(); foreach (var i in StudioKasten.Sets.Concat(instrumente)) if (i.Gruppe != EigeneKlaenge.Gruppe && i.Kennung == null) Klaenge.Add(i.Name); Ersatzton = instrumente[0].Name; Ersatztrommel = StudioKasten.Sets[0].Name; var stuecke = alle.Where(m => m.Mit.Kennung != null).ToList(); var da = new HashSet<string>(stuecke.Select(m => m.Mit.Kennung)); Knaller = da.Contains;
        Original = id => { string o; if (originale.TryGetValue(id, out o)) return o; var m = StudioPakete.NachId(id); return originale[id] = m == null ? null : Studio.AlsTeil(m); }; var kurz = stuecke.Where(m => !StudioPakete.Krumm(m)).ToList(); Ersatzklang = lang => kurz.Count == 0 ? Ersatzton : kurz.OrderBy(m => Math.Abs(m.Lang - lang)).ThenBy(m => m.Id, StringComparer.Ordinal).First().Mit.Kennung; } static readonly Dictionary<string, string> originale = new Dictionary<string, string>();
    // Namen, die Szenen und Spuren im Raum haben dürfen. Alles andere bleibt zu Hause
    public static readonly HashSet<string> Namen = new HashSet<string>(("Anfang,Strophe,Refrain,Pause,Drop,Ende,Intro,Aufbau,Brücke,Zwischenspiel,Höhepunkt,Ruhig,Voll,Leise,Laut,Nur Schlagzeug,Alles zusammen,Schluss,Los geht’s,Mehr,Tanzen,Durchatmen,Finale,Vorspiel,Mitte,Beat,Bass,Akkorde,Melodie,Trommeln,Stimme,Effekte,Schlagzeug,Klang,Dazu,Anlauf,Atempause,Beats,Percussion,Melodien").Split(','));

    // ---------- Zerlegen ----------
    static string Verbinde(string[] t, int ab) { return string.Join("|", t, ab, t.Length - ab); }
    public static Dictionary<string, string> Zerlege(string text, bool dj) {
        var r = new Dictionary<string, string>(); var ids = new List<string>(); var texte = new Dictionary<string, string>(); var spuren = new List<StringBuilder>(); var z = text.Split('\n').Select(x => x.TrimEnd('\r').TrimStart('\uFEFF').Split('|')).Where(x => x[0] != "").ToArray(); var einmal = new HashSet<string>(z.Where(x => x[0] == "einmal").Select(x => x[1] + ":" + x[2]));
        StringBuilder m = null; string mid = null; Action zu = () => { if (m == null) return; var s = m.ToString(); string alt, id = Kennung(mid), o = Original(mid); if (o != null && o != s || texte.TryGetValue(id, out alt) && alt != s) id = Kennung(mid + "#" + Hex(Hash(s), 8)); texte[id] = s; /* verändert, aber noch unter dem mitgelieferten Namen: bekommt eine eigene Kennung, sonst änderte es sich auch bei den anderen */ ids.Add(id); m = null; }; string offen = null;
        foreach (var t in z) switch (t[0]) {
            case "KlavierStudio": if (!dj) r["k"] = t[2]; break; case "harmonie": r["h"] = t[1]; break; case "tonart": r["t"] = t[1]; break; case "pult": r["p"] = t[2] + "|" + t[3]; break;
            case "spur": spuren.Add(new StringBuilder(string.Join("|", t, 1, 8))); break; // „allein“ (Solo) gilt nur für die eigenen Ohren
            case "spurname": { int n = int.Parse(t[1]); if (n < spuren.Count) spuren[n].Append("\nname|" + t[2]); break; } case "kurve": { int n = int.Parse(t[1]); if (n < spuren.Count) spuren[n].Append("\nkurve|" + Verbinde(t, 2)); break; } case "seite": { int n = int.Parse(t[1]); if (n < spuren.Count) spuren[n].Append("\nseite|" + t[2]); break; }
            case "muster": zu(); mid = t[1]; m = new StringBuilder(string.Join("|", t, 2, 5)); break; case "n": m.Append('\n').Append(t[1]).Append('|').Append(t[2]).Append('|').Append(t[3]).Append('|').Append(t[4]); break;
            case "block": zu(); offen = "b:" + t[1] + ":" + t[3]; r[offen] = ids[int.Parse(t[2])] + "|" + t[4] + "|" + t[5] + "|" + (dj && einmal.Contains(t[1] + ":" + (int)((Zahl(t[3]) + 1e-6) / Studio.Pult.Fach)) ? "1" : "0"); break;
            case "fein": if (offen != null) r[offen] += "\n" + Verbinde(t, 1); break;
            case "szene": r["z:" + t[1]] = t[2] + "|" + t[3] + "|" + (t.Length > 4 ? t[4] : "-1"); break; case "weiter": r["w:" + t[1] + ":" + t[2]] = "1"; break; }
        zu(); for (int i = 0; i < spuren.Count; i++) r["s:" + i] = spuren[i].ToString(); foreach (var x in texte) r["m:" + x.Key] = x.Value; if (!r.ContainsKey("t")) r["t"] = "0"; return r; }
    // Mitgelieferte Muster behalten ihre Kennung. In den anderen steckt manchmal ein Dateiname („k-Hund“) oder die Uhrzeit, zu der sie entstanden sind, und die steht auch in veröffentlichten Songs. Darum bekommen sie für diesen Raum eine gewürfelte, und im nächsten Raum eine andere
    static readonly Regex frei = new Regex("^h[0-9a-f]{16}$", RegexOptions.CultureInvariant); static readonly Dictionary<string, string> kennungen = new Dictionary<string, string>(), urkennungen = new Dictionary<string, string>(); static readonly HashSet<string> imRaum = new HashSet<string>();
    public static void NeuerRaum() { kennungen.Clear(); urkennungen.Clear(); herkunft.Clear(); imRaum.Clear(); } public static void Kenne(string id) { if (frei.IsMatch(id)) imRaum.Add(id); } public static bool AusRaum(string id) { return imRaum.Contains(id); } // von jemand anderem hier im Raum
    static readonly Dictionary<string, string> herkunft = new Dictionary<string, string>(); /* nur hier auf dem Gerät: von welchem eigenen Muster eine Raumkennung kommt */ public static string Herkunft(string id) { string k; return herkunft.TryGetValue(id, out k) ? k : id; }
    public static string Kennung(string id) { if (Original(id) != null || imRaum.Contains(id)) return id; string k; if (!kennungen.TryGetValue(id, out k)) { kennungen[id] = k = "h" + Hex(Raum.Zufall(8), 8); imRaum.Add(k); herkunft[k] = Regex.Replace(id, "#[0-9a-f]{16}$", ""); if (id.IndexOf('#') < 0) urkennungen[k] = id; } return k; } public static string OhneRaum(string text) { var neu = new Dictionary<string, string>(); return Regex.Replace(text, "(?m)^muster[|](h[0-9a-f]{16})[|]", m => { var id = m.Groups[1].Value; if (!imRaum.Contains(id)) return m.Value; string n; if (!neu.TryGetValue(id, out n)) neu[id] = n = Muster.NeueId(); return "muster|" + n + "|"; }); } static string Urkennung(string k) { string id; return urkennungen.TryGetValue(k, out id) ? id : k; }
    public static string Hex(byte[] b, int n) { var r = new StringBuilder(); for (int i = 0; i < n; i++) r.Append(b[i].ToString("x2")); return r.ToString(); } public static byte[] Hash(string t) { using (var h = SHA256.Create()) return h.ComputeHash(Encoding.UTF8.GetBytes(t)); }

    // ---------- Zusammensetzen ----------
    class Block { public int Spur; public double Start, Lang; public string Id, Rest, Fein; }
    public static double Zahl(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); } static string Z(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
    public static int Spuren(IDictionary<string, string> t, bool dj) { int n = dj ? Studio.Pult.Anfangs : Studio.MinSpuren; for (int i = n; i < Studio.MaxSpuren; i++) { string s; if (t.TryGetValue("s:" + i, out s) && s != "") n = i + 1; } return n; }
    public static string Fuege(IDictionary<string, string> t, bool dj, double bpm) {
        var r = new StringBuilder(); string s; Func<string, string> hol = k => t.TryGetValue(k, out s) ? s : ""; if (!dj && hol("k") != "") bpm = Zahl(hol("k")); r.Append("KlavierStudio|1|" + Z(bpm) + "|\n"); r.Append("harmonie|" + (hol("h") == "" ? new string('0', Studio.KurzTakte) : hol("h")) + "\n"); if (hol("t") != "" && hol("t") != "0") r.Append("tonart|" + hol("t") + "\n");
        int n = Spuren(t, dj); var dazu = new StringBuilder(); var seiten = new StringBuilder(); for (int i = 0; i < n; i++) { var x = hol("s:" + i); if (x == "") x = "0.8|0|0.15|0|0|0||"; var z = x.Split('\n'); r.Append("spur|" + z[0] + "\n"); foreach (var y in z.Skip(1)) { int p = y.IndexOf('|'); var was = y.Substring(0, p); (was == "seite" ? seiten : dazu).Append((was == "name" ? "spurname" : was) + "|" + i + "|" + y.Substring(p + 1) + "\n"); } } r.Append(dazu);
        var bl = new List<Block>(); foreach (var x in t) if (x.Key[0] == 'b' && x.Value != "") { var k = x.Key.Split(':'); var z = x.Value.Split('\n'); var f = z[0].Split('|'); var b = new Block { Spur = int.Parse(k[1]), Start = Zahl(k[2]), Id = f[0], Lang = Zahl(f[1]), Rest = f[2], Fein = z.Length > 1 ? z[1] : null }; if (b.Spur >= n || hol("m:" + f[0]) == "") continue; bl.Add(b); if (dj && f[3] == "1") seiten.Append("einmal|" + b.Spur + "|" + (int)((b.Start + 1e-6) / Studio.Pult.Fach) + "\n"); }
        bl = bl.OrderBy(b => b.Spur).ThenBy(b => b.Start).ToList(); // im Studio können zwei zugleich etwas auf dieselbe Stelle legen: Dann hört der vordere da auf, wo der hintere anfängt. Das kommt bei allen gleich heraus
        for (int i = 0; i + 1 < bl.Count && !dj; i++) if (bl[i].Spur == bl[i + 1].Spur && bl[i].Start + bl[i].Lang > bl[i + 1].Start + 1e-6) bl[i].Lang = bl[i + 1].Start - bl[i].Start; bl.RemoveAll(b => b.Lang < .01);
        // Mehr Töne, als das Studio liest: Die schwersten Bausteine bleiben weg, bei allen dieselben, und der Rest spielt
        Func<Block, double> schwer = b => { var m = hol("m:" + b.Id); int e = m.IndexOf('\n'); double lang = Zahl((e < 0 ? m : m.Substring(0, e)).Split('|')[2]), n1 = m.Count(c => c == '\n'); return Math.Ceiling(b.Lang / lang) * n1 * (b.Fein != null && b.Fein.Contains("tempo=") ? 2 : 1); }; double platz = Studio.HoechstToene * .95; if (bl.Sum(schwer) > platz) { var leicht = new HashSet<Block>(); foreach (var b in bl.OrderBy(schwer).ThenBy(b => b.Spur).ThenBy(b => b.Start)) if ((platz -= schwer(b)) >= 0) leicht.Add(b); bl.RemoveAll(b => !leicht.Contains(b)); }
        var nr = new Dictionary<string, int>(); foreach (var b in bl) if (!nr.ContainsKey(b.Id)) { nr[b.Id] = nr.Count; var z = hol("m:" + b.Id).Split('\n'); var f = z[0].Split('|'); r.Append("muster|" + Urkennung(b.Id) + "|" + string.Join("|", f, 0, 5) + "\n"); for (int i = 1; i < z.Length; i++) r.Append("n|" + z[i] + "\n"); }
        foreach (var b in bl) { r.Append("block|" + b.Spur + "|" + nr[b.Id] + "|" + Z(b.Start) + "|" + Z(b.Lang) + "|" + b.Rest + "\n"); if (b.Fein != null) r.Append("fein|" + b.Fein + "\n"); }
        if (dj) { r.Append("pult|1|" + (hol("p") == "" ? "1|0" : hol("p")) + "\n"); foreach (var x in t) if (x.Value != "") { if (x.Key[0] == 'z') r.Append("szene|" + x.Key.Substring(2) + "|" + x.Value + "\n"); else if (x.Key[0] == 'w') { var k = x.Key.Split(':'); if (int.Parse(k[1]) < n) r.Append("weiter|" + k[1] + "|" + k[2] + "\n"); } } } r.Append(seiten); return r.ToString(); }
    // Welches Muster ein Baustein braucht
    public static string MusterVon(string block) { int i = block.IndexOf('|'); return i < 0 ? null : "m:" + block.Substring(0, i); }

    // ---------- Was hinausgeht ----------
    static bool Eigen(string klang) { return klang.StartsWith("~"); } static string Musikton(string k) { return !Eigen(k) ? k : EigeneKlaenge.IstSchnipsel(new Instrument { Name = k }) ? Ersatztrommel : Ersatzton; }
    public static bool HatErsatz(string oeffentlich) { return oeffentlich.Split('\n')[0].Split('|').Length > 5; }
    static string NameVon(string id) { var o = Original(id); return o == null ? null : o.Split('\n')[0].Split('|')[4]; } static string Benannt(string name, string id, string mit) { if (NameVon(id) == name || Klaenge.Contains(name) || Namen.Contains(name)) return name; return Klaenge.Contains(mit) ? mit : "Klang"; }
    public static string Oeffentlich(string k, string t) {
        if (t == "") return t; var z = t.Split('\n'); var f = z[0].Split('|');
        if (k[0] == 'm') { bool eigen = Eigen(f[3]); if (eigen && (f[0] == "klang" || f[0] == "loop") && z.Length == 2) { var kl = Ersatzklang(Zahl(f[2])); return "klang|0|" + f[2] + "|" + kl + "|Klang|x\n0|" + f[2] + "|60|100"; } if (eigen) { f[3] = Musikton(f[3]); if (f[0] == "klang" || f[0] == "loop") f[0] = "eigen"; } f[4] = Benannt(f[4], k.Substring(2), f[3]); z[0] = string.Join("|", f, 0, 5) + (eigen ? "|x" : ""); if (t.Length > HoechstTeil - 200) { int n = 1, lang = z[0].Length + 200; while (n < z.Length && (lang += z[n].Length + 1) < HoechstTeil) n++; z = z.Take(n).ToArray(); } if (z.Length > HoechstNoten + 1) z = z.Take(HoechstNoten + 1).ToArray(); }
        else if (k[0] == 's') { f[6] = Musikton(f[6]); if (Eigen(f[7])) f[7] = ""; z[0] = string.Join("|", f); z = z.Where(x => !x.StartsWith("name|") || Namen.Contains(x.Substring(5)) || Klaenge.Contains(x.Substring(5))).ToArray(); }
        else if (k[0] == 'b' && z.Length > 1) z[1] = string.Join("|", z[1].Split('|').Where(x => !x.StartsWith("mit=~")).ToArray());
        else if (k[0] == 'z') { if (!Namen.Contains(f[1])) f[1] = ""; z[0] = string.Join("|", f); }
        return string.Join("\n", z); }
    // Kommt ein Teil von den anderen zurück, der hier Eigenes trägt, steht es danach wieder darin. eigen: so sah er hier zuletzt aus
    public static string Zurueck(string k, string t, string eigen) {
        if (eigen == null || eigen == "" || t == "" || Oeffentlich(k, eigen) == t) return t == "" ? t : eigen == null || eigen == "" ? Ohne(k, t) : eigen; var z = Ohne(k, t).Split('\n'); var f = z[0].Split('|'); var e = eigen.Split('\n'); var ef = e[0].Split('|'); var o = Oeffentlich(k, eigen).Split('\n')[0].Split('|');
        if (k[0] == 'm') { if (Eigen(ef[3])) { if ((ef[0] == "klang" || ef[0] == "loop") && e.Length == 2) return eigen; if (f[3] == o[3]) { f[3] = ef[3]; f[0] = ef[0]; } } if (f[4] == o[4]) f[4] = ef[4]; z[0] = string.Join("|", f); }
        else if (k[0] == 's') { foreach (int i in new[] { 6, 7 }) if (Eigen(ef[i]) && f[i] == o[i]) f[i] = ef[i]; z[0] = string.Join("|", f); var name = e.FirstOrDefault(x => x.StartsWith("name|")); if (name != null && !z.Any(x => x.StartsWith("name|"))) z = new[] { z[0], name }.Concat(z.Skip(1)).ToArray(); }
        else if (k[0] == 'b' && e.Length > 1) { var mit = e[1].Split('|').FirstOrDefault(x => x.StartsWith("mit=~")); if (mit != null && f[0] == ef[0] && !(z.Length > 1 && z[1].Contains("mit="))) z = new[] { z[0], z.Length > 1 && z[1] != "" ? z[1] + "|" + mit : mit }; }
        else if (k[0] == 'z') { if (f[1] == "" && ef[1] != "") f[1] = ef[1]; z[0] = string.Join("|", f); }
        return string.Join("\n", z); }
    static string Ohne(string k, string t) { if (k[0] != 'm') return t; int i = t.IndexOf('\n'); var kopf = i < 0 ? t : t.Substring(0, i); return kopf.EndsWith("|x") ? kopf.Substring(0, kopf.Length - 2) + (i < 0 ? "" : t.Substring(i)) : t; } // das Kennzeichen „Ersatz“ steht nur in der öffentlichen Fassung

    // ---------- Was hereinkommt ----------
    static readonly Regex zahl = new Regex("^-?[0-9]{1,7}([.][0-9]{1,6})?$", RegexOptions.CultureInvariant), schluessel = new Regex("^([khtp]|z:([0-9]|10)|w:([0-9]|1[0-5]):([0-9]|10)|s:([0-9]|1[0-5])|b:([0-9]|1[0-5]):[0-9]{1,3}([.][0-9]{1,4})?|m:[^|\\n\\r\\t\\x00-\\x1f]{1,60})$", RegexOptions.CultureInvariant), effekt = new Regex("^[a-z0-9-]{1,20}(;[0-9.]{1,12}){4};[0-9.:,]{3,1600}$", RegexOptions.CultureInvariant);
    static bool In(string s, double von, double bis) { if (s.Length > 16 || !zahl.IsMatch(s)) return false; var d = Zahl(s); return d >= von - 1e-6 && d <= bis + 1e-6; } static bool Ganz(string s, int von, int bis) { return s.IndexOf('.') < 0 && In(s, von, bis); }
    public static bool Schluessel(string k, bool dj) { if (k.Length > 64 || !schluessel.IsMatch(k)) return false; char a = k[0]; if (a == 'k') return !dj; if (a == 'p' || a == 'z' || a == 'w') return dj; if (a == 'm') { var id = k.Substring(2); return frei.IsMatch(id) || Original(id) != null; }
        if (a == 'b') { var x = k.Split(':'); double s = Zahl(x[2]); if (s >= Studio.MaxLang || x[2] != Z(s)) return false; if (dj) { double q = s / Studio.Pult.Fach; if (q != Math.Floor(q) || q == Studio.Pult.TastenReihe && int.Parse(x[1]) >= Studio.Pult.Tasten) return false; } } return true; }
    static string Klang(string n) { return Klaenge.Contains(n) || n.Length < 90 && n.StartsWith("§") && Knaller(n) ? n : null; }
    static readonly HashSet<string> feinheiten = new HashSet<string>("laut,seite,ein,aus,hall,echo,schweben,farbe,zufall,wuerfel,dauer,tempo,ab,rueck".Split(',')), arten = new HashSet<string>("beat,bass,akkorde,melodie,eigen,klang,loop".Split(','));
    // Kein Mensch spielt mehr als zehn Töne auf einmal, und zweimal derselbe zur selben Zeit ist nur lauter. Was darüber ist, fällt weg, sonst könnte einer den anderen damit in die Ohren brüllen
    const int Zugleich = 10; static string[] Duenner(string[] z) { var schon = new HashSet<string>(); var voll = new Dictionary<int, int>(); var r = new List<string> { z[0] }; for (int i = 1; i < z.Length; i++) { var n = z[i].Split('|'); int t = (int)Math.Round(Zahl(n[0]) * 16); int da; voll.TryGetValue(t, out da); if (da >= Zugleich || !schon.Add(t + ":" + n[2])) continue; voll[t] = da + 1; r.Add(z[i]); } return r.Count == z.Length ? z : r.ToArray(); }
    // Gibt den Teil so zurück, wie er hier gelten darf, oder null
    public static string Pruefe(string k, string t, bool dj) {
        if (!Schluessel(k, dj) || t == null || t.Length > HoechstTeil) return null; char a = k[0]; if (t == "") return a == 'b' || a == 'w' || a == 'z' ? t : null; var z = t.Split('\n'); var f = z[0].Split('|'); if (a != 's' && a != 'm' && a != 'b' && z.Length > 1) return null;
        switch (a) {
            case 'k': return In(t, 50, Studio.MaxBpm) ? t : null; case 't': return Ganz(t, 0, 11) ? t : null; case 'w': return t == "1" ? t : null; case 'h': return (t.Length == Studio.KurzTakte || t.Length == Studio.MaxTakte) && t.All(c => c >= '0' && c <= '5') ? t : null;
            case 'p': return f.Length == 2 && Array.IndexOf(new[] { "0", "1", "4", "16" }, f[0]) >= 0 && (f[1] == "0" || f[1] == "1") ? t : null;
            case 'z': if (f.Length != 3 || !Ganz(f[0], 1, 64) || !Ganz(f[2], -1, Studio.EigeneAb + 1295) || f[2] != "-1" && !Studio.FolgeGilt((int)Zahl(f[2]))) return null; return Namen.Contains(f[1]) ? t : f[0] + "||" + f[2];
            case 's': { if (f.Length != 8 || z.Length > 4 || !In(f[0], 0, 2) || f[1] != "0" && f[1] != "1") return null; for (int i = 2; i < 6; i++) if (!In(f[i], 0, 1)) return null; for (int i = 6; i < 8; i++) if (f[i] != "" && Klang(f[i]) == null) f[i] = i == 6 ? Ersatzton : ""; if (Zahl(f[0]) > 1.3) f[0] = "1.3"; /* weiter geht der Regler auch hier nicht */ var r = new List<string> { string.Join("|", f) }; var war = new HashSet<string>();
                foreach (var y in z.Skip(1)) { var q = y.Split('|'); if (!war.Add(q[0])) return null; if (q[0] == "seite") { if (q.Length != 2 || !Ganz(q[1], 0, 2)) return null; r.Add(y); } else if (q[0] == "name") { if (q.Length == 2 && (Namen.Contains(q[1]) || Klaenge.Contains(q[1]))) r.Add(y); } else if (q[0] == "kurve") { if (q.Length < 2 || q.Length > 401) return null; foreach (var p in q.Skip(1)) { var x = p.Split(':'); if (x.Length != 2 || !In(x[0], 0, Studio.MaxLang) || !In(x[1], 0, 1)) return null; } r.Add(y); } else return null; } return string.Join("\n", r.ToArray()); }
            case 'm': { if (f.Length != 5 && !(f.Length == 6 && f[5] == "x") || !arten.Contains(f[0]) || f[1] != "0" && f[1] != "1" || !In(f[2], .25, Studio.MaxLang) || z.Length > HoechstNoten + 1) return null; if (Klang(f[3]) == null) { f[3] = Ersatzton; if (f[0] == "klang" || f[0] == "loop") f[0] = "eigen"; } f[4] = Benannt(f[4], k.Substring(2), f[3]);
                for (int i = 1; i < z.Length; i++) { var n = z[i].Split('|'); if (n.Length != 4 || !In(n[0], 0, Studio.MaxLang) || !In(n[1], 0, Studio.MaxLang) || !Ganz(n[2], 0, 200) || !Ganz(n[3], 1, 127)) return null; } z[0] = string.Join("|", f); return string.Join("\n", Duenner(z)); }
            case 'b': { if (f.Length != 4 || z.Length > 2 || !Schluessel("m:" + f[0], dj) || !In(f[1], .01, dj ? Studio.Pult.Fach : Studio.MaxLang) || !Ganz(f[2], -28, 28) || f[3] != "0" && f[3] != "1") return null; if (z.Length == 1) return t; int effekte = 0; var gut = new List<string>(); if (z[1].Length > 8000) return null;
                foreach (var x in z[1].Split('|')) { int p = x.IndexOf('='); if (p < 1) return null; string n = x.Substring(0, p), w = x.Substring(p + 1); if (n == "mit") { if (Klang(w) != null) gut.Add(x); } else if (n == "effekt") { if (++effekte > Effekt.Hoechstens || !effekt.IsMatch(w)) return null; gut.Add(x); } else if (feinheiten.Contains(n)) { if (!In(w, -1000000, 1000000)) return null; gut.Add(x); } } if (gut.Count > 0) try { Fein.Lies(new[] { "fein" }.Concat(gut).ToArray(), n => null); } catch (Exception) { return null; } /* derselbe Leser wie nachher im Song */ return gut.Count == 0 ? z[0] : z[0] + "\n" + string.Join("|", gut.ToArray()); } }
        return null; }
}

// Ein Stand aus dem Raum kommt ins laufende Studio, ohne dass etwas aufhört zu spielen: Was gleich geblieben ist, bleibt dasselbe Ding, damit Auswahl und Bilder stimmen
partial class Studio {
    internal Schrittweise ImRaum; /* im Raum: Rückgängig nimmt nur Eigenes zurück */ Studio sieb;
    internal static string AlsTeil(Muster m) { var z = MusterAls(m).Replace("\r", "").TrimEnd('\n').Split('\n'); return string.Join("\n", new[] { string.Join("|", z[0].Split('|'), 2, 5) }.Concat(z.Skip(1).Select(x => x.Substring(2))).ToArray()); } static string MusterAls(Muster m) { var r = new StringBuilder(); MusterText(r, m); return r.ToString(); } string FeinAls(Baustein b) { return b.Fein == null ? "" : b.Fein.Text(Wie); }
    internal void Begrenze(bool an) { k.Begrenze(an); } internal void Begrenzt() { k.Begrenzt(); } // siehe RaumLaut.cs
    internal bool Lesbar(string text) { if (sieb == null) sieb = new Studio(k, P != null) { OhneUhr = true, schlaeft = true }; sieb.Such = Such; try { sieb.Lies(text, true); return true; } catch (Exception) { return false; } finally { sieb.Bausteine.Clear(); } }
    // Nach dem Raum sind die Muster von den anderen gewöhnliche eigene, mit eigener Kennung: Ein Song, den jemand später veröffentlicht, verrät nicht, dass er aus einem Raum kommt
    internal void RaumWeg() { lock (schloss) { var l = Bausteine.Select(b => b.M).Distinct().Where(m => Stuecke.AusRaum(m.Id)).ToList(); foreach (var m in l) m.Id = Muster.NeueId(); } }
    // Falsch: Das ist kein Song, nichts ist geändert
    public bool Uebernimm(string text) {
        if (sieb == null) sieb = new Studio(k, P != null) { OhneUhr = true, schlaeft = true }; sieb.Such = Such; try { sieb.Lies(text, true); } catch (Exception) { return false; }
        lock (schloss) {
            var alt = new Dictionary<string, Muster>(); foreach (var x in Bausteine) alt[x.M.Id] = x.M; var neu = new Dictionary<Muster, Muster>(); Func<Muster, Muster> m = x => { Muster y; if (neu.TryGetValue(x, out y)) return y; if (!alt.TryGetValue(x.Id, out y) || MusterAls(y) != MusterAls(x)) y = x; return neu[x] = y; };
            Func<Baustein, string> ort = b => b.Spur + ":" + Z(b.Start); var da = new Dictionary<string, Baustein>(); foreach (var b in Bausteine) da[ort(b)] = b; var l = new List<Baustein>(); foreach (var x in sieb.Bausteine) { Baustein b; x.M = m(x.M); if (da.TryGetValue(ort(x), out b)) { b.M = x.M; b.Lang = x.Lang; b.Stufen = x.Stufen; b.Einmal = x.Einmal; if (FeinAls(b) != FeinAls(x)) b.Fein = x.Fein; l.Add(b); } else l.Add(x); }
            Bausteine.Clear(); Bausteine.AddRange(l); while (Spuren.Count > sieb.Spuren.Count) Spuren.RemoveAt(Spuren.Count - 1); for (int i = 0; i < sieb.Spuren.Count; i++) { var x = sieb.Spuren[i]; if (i >= Spuren.Count) { Spuren.Add(x); continue; } var s = Spuren[i]; s.Laut = x.Laut; s.Hall = x.Hall; s.Echo = x.Echo; s.Schweben = x.Schweben; s.Dumpf = x.Dumpf; s.Stumm = x.Stumm; s.Mit = x.Mit; s.Set = x.Set; s.Name = x.Name; s.Kurve = x.Kurve; }
            sieb.Harmonie.CopyTo(Harmonie, 0); tonart = sieb.tonart; if (P != null) P.WieDas(sieb.P); sieb.Bausteine.Clear(); sieb.Spuren.Clear(); }
        if (P == null && Math.Abs(bpm - sieb.bpm) > .001) SetzeTempo(sieb.bpm); Neu(); return true; }
}
// Die eigenen Schritte im Raum. Steht an einer Stelle inzwischen etwas von jemand anderem, bleibt das stehen
interface Schrittweise { void Merke(); bool Geh(bool vor); bool Kann(bool vor); }
}
