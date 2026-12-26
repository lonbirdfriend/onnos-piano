// Singen: Liedtext zum Mitlesen. Texte kommen aus der MIDI-Datei, aus „Eigene Liedtexte“ oder aus daten/texte und hängen an der Liedposition in Vierteln
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
class Textstelle { public double B; public int Art; public byte[] Roh; } // Art 5 Lyric, 1 Text
class Silbe { public string Text; public bool Ende; public int Halte, Vorab; public double Von = double.NaN, Bis; public Silbe Kopie() { return (Silbe)MemberwiseClone(); } } // Ende: Wort zu Ende.  Halte: so viele Töne länger.  Vorab: so viele Töne davor ohne Text
class Textzeile { public List<Silbe> S = new List<Silbe>(); public double Von { get { return S[0].Von; } } public double Bis { get { return S[S.Count - 1].Bis; } } string voll; public string Voll { get { return voll ?? (voll = Bisher(S.Count).TrimEnd()); } } public string Bisher(int n) { return string.Concat(S.Take(n).Select(x => x.Text + (x.Ende ? " " : "")).ToArray()); } }

// Trennt deutsche Wörter in Silben. Es kommt vor allem auf die Anzahl an, denn gezeigt wird das ganze Wort
static class Trenner {
    const string Hell = "aeiouäöüyáàâéèêíóôúûå"; static readonly HashSet<string> paar = new HashSet<string> { "au", "ei", "ai", "eu", "äu", "ie", "ey", "ay", "oi", "oy", "ou", "aa", "ee", "oo", "ui", "ih" };
    // Hier gehören zwei Selbstlaute nicht zusammen: ge-irrt, See-en, Fa-mi-li-e, Mu-se-um
    static readonly Regex auseinander = new Regex("^(?:ge|be)(?=irr|imp|inh|urt|url|unr|unt|ur[^e]|ob|or)|(?:id|^f|^s|arm|all|mosch|tourn|gel)e(?=en$|en[^a-zäöüß]*$)|(?:famil|petersil|lin|lil|ser|fer|stud|akt|mater|komöd|präm|geran|ital|span|brasil|bri|per|foli|tragöd|klin|hebr)i(?=e)|(?:mus|jubil|lyz|kolloss|kolos|kolis)e(?=u)|^[nk]a(?=iv)|(?:ego|athe|hero|kaf|koka|moza|prosa|archa)(?:e|o|a)?(?=i[^e])|^(?:mak|zo)o(?=o)", RegexOptions.IgnoreCase);
    static readonly Regex vorsilbe = new Regex("^(?:ver|zer|ent|aus|auf|ein|mit|weg|hin|her|vor|ab|an|un|um|los|fort)(?=(?:sch[lrmnw]?|st?r?|spr?|spl|[bpgkfc]l|[bdgkpft]r|kn|gn|zw|qu|ch|pf[lr]?|[bcdfghjklmnpqrstvwxzß])[aeiouäöüy])", RegexOptions.IgnoreCase);
    static readonly Dictionary<string, int> eins = new Dictionary<string, int> { { "team", 1 }, { "beat", 1 }, { "dream", 1 }, { "beach", 1 }, { "jeans", 1 }, { "like", 1 }, { "time", 1 }, { "live", 1 }, { "love", 1 }, { "the", 1 }, { "home", 1 }, { "cool", 1 }, { "bear", 1 }, { "blaze", 1 }, { "boat", 1 }, { "broke", 1 }, { "chanced", 1 }, { "ciao", 1 }, { "clear", 1 }, { "dance", 1 }, { "dare", 1 }, { "done", 1 }, { "dyed", 1 }, { "ere", 1 }, { "eyes", 1 }, { "fare", 1 }, { "fior", 1 }, { "foes", 1 }, { "furled", 1 }, { "gained", 1 }, { "gales", 1 }, { "glance", 1 }, { "gone", 1 }, { "grande", 1 }, { "grave", 1 }, { "heads", 1 }, { "heard", 1 }, { "hearts", 1 }, { "heave", 1 }, { "hope", 1 }, { "hove", 1 }, { "ive", 1 }, { "joe", 1 }, { "leagues", 1 }, { "leave", 1 }, { "likea", 1 }, { "loves", 1 }, { "make", 1 }, { "miles", 1 }, { "more", 1 }, { "oer", 1 }, { "please", 1 }, { "praise", 1 }, { "prime", 1 }, { "raise", 1 }, { "roam", 1 }, { "roar", 1 }, { "sea", 1 }, { "served", 1 }, { "shade", 1 }, { "shake", 1 }, { "share", 1 }, { "shore", 1 }, { "shores", 1 }, { "skye", 1 }, { "squared", 1 }, { "starve", 1 }, { "swear", 1 }, { "take", 1 }, { "those", 1 }, { "times", 1 }, { "true", 1 }, { "wake", 1 }, { "waves", 1 }, { "were", 1 }, { "weve", 1 }, { "bide", 1 }, { "bridge", 1 }, { "called", 1 }, { "crave", 1 }, { "eer", 1 }, { "guess", 1 }, { "hear", 1 }, { "house", 1 }, { "hushed", 1 }, { "life", 1 }, { "lives", 1 }, { "looked", 1 }, { "marched", 1 }, { "mine", 1 }, { "none", 1 }, { "peace", 1 }, { "pipes", 1 }, { "place", 1 }, { "robe", 1 }, { "sage", 1 }, { "seam", 1 }, { "sewed", 1 }, { "side", 1 }, { "spear", 1 }, { "stream", 1 }, { "theres", 1 }, { "thyme", 1 }, { "tread", 1 }, { "where", 1 }, { "wide", 1 }, { "are", 1 }, { "blue", 1 }, { "bone", 1 }, { "came", 1 }, { "cause", 1 }, { "dead", 1 }, { "dieu", 1 }, { "fleece", 1 }, { "give", 1 }, { "goose", 1 }, { "heart", 1 }, { "here", 1 }, { "one", 1 }, { "played", 1 }, { "rule", 1 }, { "shoe", 1 }, { "sure", 1 }, { "there", 1 }, { "white", 1 }, { "wifes", 1 }, { "syne", 1 }, { "hae", 1 }, { "frae", 1 }, { "dine", 1 }, { "seas", 1 }, { "roared", 1 }, { "yule", 1 }, { "strike", 1 }, { "while", 1 }, { "some", 1 }, { "horse", 1 }, { "ride", 1 }, { "grace", 1 }, { "saved", 1 }, { "fears", 1 }, { "fear", 1 }, { "have", 1 }, { "lead", 1 }, { "safe", 1 }, { "snares", 1 }, { "come", 1 }, { "once", 1 }, { "hour", 1 }, { "shine", 1 }, { "dear", 1 }, { "year", 1 }, { "stars", 1 } };
    static bool Klingt(string k, int i) { char c = k[i]; if (Hell.IndexOf(c) < 0) return false; if (c == 'u' && i > 0 && k[i - 1] == 'q') return false; return !(c == 'y' && i + 1 < k.Length && Hell.IndexOf(k[i + 1]) >= 0 && (i == 0 || !char.IsLetter(k[i - 1]))); }
    public static List<string> Trenne(string wort) {
        var k = wort.ToLowerInvariant(); var aus = new List<string>(); if (eins.ContainsKey(new string(k.Where(char.IsLetter).ToArray()))) { aus.Add(wort); return aus; } var hart = new HashSet<int>(); foreach (Match m in auseinander.Matches(k)) hart.Add(m.Index + m.Length);
        var kern = new List<int[]>(); for (int i = 0; i < k.Length; i++) if (Klingt(k, i)) { int l = i + 1 < k.Length && !hart.Contains(i + 1) && k[i + 1] != 'h' && paar.Contains(k.Substring(i, 2)) ? 2 : 1; kern.Add(new[] { i, i + l }); i += l - 1; }
        var vs = vorsilbe.Match(k); int vor = 0; for (int q = 0; q + 1 < kern.Count; q++) {
            int a = kern[q][1], b = kern[q + 1][0], c = b - 1; if (b == a) c = b; else { var z = k.Substring(a, b - a); bool nach = false;
                foreach (var e in new[] { "sch", "ch", "ck", "ph", "th", "qu", "sh" }) if (z.EndsWith(e, StringComparison.Ordinal)) { c = b - e.Length; nach = true; break; }
                if (!nach && z.Length > 1 && z[z.Length - 1] == 'r' && "bdfgkpt".IndexOf(z[z.Length - 2]) >= 0) c = b - 2; if (!nach && (z == "hst" || z == "hsp")) c = a + 1; if (!nach && (z == "st" || z == "sp") && a - kern[q][0] == 2 && k[a - 1] == k[a - 2]) c = a; // Tee-stun-de
                while (c > a && !char.IsLetter(k[c - 1]) && k[c - 1] != '\'' && k[c - 1] != '’') c--; }
            if (q == 0 && vs.Success && vs.Length >= a && vs.Length <= b) c = vs.Length; aus.Add(wort.Substring(vor, c - vor)); vor = c; }
        aus.Add(wort.Substring(vor)); return aus; }
}

class Liedtext {
    public List<List<Silbe>> Zeilen = new List<List<Silbe>>(); public List<double> Zeiten; public bool FuerLang; public List<int> Strophen = new List<int>(); /* ab hier fängt die nächste Strophe an */ public string Roh, Herkunft; // leere Zeile = Absatz.  Zeiten: je Silbe die Stelle im Lied in Vierteln, NaN = nicht gesungen
    public int Anzahl { get { return Zeilen.Sum(x => x.Count); } } public List<List<Silbe>> Strophe(int nr) { if (Strophen.Count == 0) return Zeilen; nr %= Strophen.Count + 1; int von = nr == 0 ? 0 : Strophen[nr - 1], bis = nr < Strophen.Count ? Strophen[nr] : Zeilen.Count; return Zeilen.Skip(von).Take(bis - von).ToList(); } public Liedtext NurErste() { return Strophen.Count == 0 ? this : Lies(Regex.Split(Roh, "(?m)^@strophe")[0]); }
    // Getippt werden nur die Zeiten der ersten Strophe, alle weiteren folgen der Melodie
    int Erste { get { return Strophe(0).Sum(x => x.Count); } } bool Gilt(List<double> z) { return z != null && (z.Count == Anzahl || z.Count == Erste); }
    // Die Strophen ab der zweiten, so wie sie in der Datei stehen
    public string Weitere { get { return Strophen.Count == 0 ? "" : "\n" + Roh.Substring(Regex.Match(Roh, "(?m)^@strophe").Index); } }
    public static bool Mitgeliefert(Lied l) { return File.Exists(Path.Combine(Mit, Aktuell.Allgemein(l.Titel) + ".txt")); }
    public void NimmZeiten(Liedtext von) { if (von.Zeiten != null && Gilt(von.Zeiten)) { Zeiten = von.Zeiten; FuerLang = von.FuerLang; } }
    // Nur der Anfang ist getippt: Der Rest behält seine Zeiten oder liegt auf der Melodie. Wo der Anfang schon weiter war, rückt er auf die nächsten Töne
    public List<double> Ergaenzt(List<double> anfang, Lied l, bool lang) {
        var m = Melodie(l); var sonst = Gilt(Zeiten) && FuerLang == lang ? Zeiten.Take(Erste).ToList() : Auto(Strophe(0), m); var z = anfang.ToList();
        for (int i = z.Count; i < sonst.Count; i++) { double b = sonst[i], davor = z.LastOrDefault(x => !double.IsNaN(x)); if (b < davor + .06) { var n = m.FirstOrDefault(x => x.B > davor + .06); b = n == null ? davor + .06 : n.B; } z.Add(b); }
        return z; }
    public int Bedarf { get { return Strophe(0).Sum(x => x.Sum(y => y.Vorab + 1 + y.Halte)); } }
    // ---------- Ordner und Dateien ----------
    public static string Eigene = Path.GetFullPath("Eigene Liedtexte"); const string Mit = "daten/texte"; static readonly Encoding ansi = Encoding.GetEncoding(1252), dos = Encoding.GetEncoding(850);
    public static string Datei(string titel) { return Path.Combine(Eigene, titel + ".txt"); }
    public static string Lesbar(byte[] b) { if (b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) b = b.Skip(3).ToArray(); if (b.Length > 1 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2); try { return new UTF8Encoding(false, true).GetString(b); } catch (ArgumentException) { } bool alt = false; for (int i = 1; i < b.Length; i++) if ((b[i] == 0x81 || b[i] == 0x84 || b[i] == 0x94) && char.IsLetter((char)b[i - 1])) alt = true; return (alt ? dos : ansi).GetString(b); } // alte Karaoke-Dateien stammen noch aus DOS
    // Der Name reicht: Was in „Eigene Liedtexte“ liegt, gewinnt gegen den mitgelieferten Text, und der gegen den Text in der Datei
    public static Liedtext Fuer(Lied l) { if (l == null || string.IsNullOrEmpty(l.Datei)) return null; foreach (var f in new[] { Datei(l.Titel), Path.Combine(Mit, Aktuell.Allgemein(l.Titel) + ".txt") }) try { if (File.Exists(f) && new FileInfo(f).Length < 400000) { bool mit = f.StartsWith(Mit); var roh = Lesbar(File.ReadAllBytes(f)); if (mit) roh = roh.Replace("{silben}", Person.Silben); var t = mit ? Lies(roh) : LiesEigen(roh); if (t.Anzahl > 0) { t.Herkunft = mit ? "mit" : "eigen"; return t; } } } catch (IOException) { } catch (UnauthorizedAccessException) { } return Selbst(l.Datei) ? AusMidi(l) : null; }
    public static bool Selbst(string datei) { return Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(datei))) == "Eigene Songs"; }
    static readonly Dictionary<string, bool> inDatei = new Dictionary<string, bool>(); static HashSet<string> namen; static int namenAlter; public static void Vergiss() { namen = null; }
    // Für die Liederliste: Gibt es einen Text? Muss für Hunderte Lieder schnell gehen
    public static bool Gibt(string datei) {
        if (namen == null || Math.Abs(Environment.TickCount - namenAlter) > 3000) { namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); namenAlter = Environment.TickCount; foreach (var o in new[] { Eigene, Mit }) try { if (Directory.Exists(o)) foreach (var f in Directory.GetFiles(o, "*.txt")) namen.Add(Path.GetFileNameWithoutExtension(f)); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        var n = Path.GetFileNameWithoutExtension(datei); if (namen.Contains(n) || namen.Contains(Aktuell.Allgemein(n))) return true; if (!Selbst(datei)) return false; bool da; if (inDatei.TryGetValue(datei, out da)) return da; try { da = AusMidi(Lied.Lade(datei)) != null; } catch (Exception) { da = false; } return inDatei[datei] = da; }
    public static string[] Lieder(string ordner) { return Directory.GetFiles(ordner, "*.mid").Concat(Directory.GetFiles(ordner, "*.kar")).OrderBy(x => x).ToArray(); } // Karaoke-Dateien sind MIDI-Dateien mit Text
    public void Speichere(string titel) { Directory.CreateDirectory(Eigene); var s = new StringBuilder(Roh.Replace("\r", "").TrimEnd().Replace("\n", "\r\n")).Append("\r\n"); if (Gilt(Zeiten)) s.Append("\r\n@zeiten ").Append(FuerLang ? "lang" : "kurz").Append(": ").Append(string.Join(" ", Zeiten.Select(z => double.IsNaN(z) ? "-" : z.ToString("0.###", CultureInfo.InvariantCulture)).ToArray())).Append("\r\n"); Fenster.SchreibSong(Datei(titel), s.ToString()); Vergiss(); }

    // ---------- Text lesen und schreiben ----------
    // Strich vor kleinem Buchstaben trennt Silben, _ hält eine Silbe über den nächsten Ton (am Zeilenanfang: ein Ton ohne Text), # ist eine Notiz, [Refrain] wird nicht gesungen
    static readonly Regex handTrennung = new Regex("(?<=\\S)[-\u00AD](?=\\p{Ll})"), angehaengt = new Regex("^(?:[’'‘`´][a-zß]{1,2}|[a-z]{1,2}[’'‘`´])[^\\p{L}]*$", RegexOptions.IgnoreCase);
    // Eigene Texte dürfen auch englisch sein. Passen mitgetippte Zeiten nur zur alten Trennung, bleibt es bei der
    public static Liedtext LiesEigen(string roh) { if (!TrennerEn.Passt(roh)) return Lies(roh); var t = Lies(roh, true); if (t.Zeiten == null && Regex.IsMatch(roh, "(?m)^\\s*@zeiten ")) { var alt = Lies(roh); if (alt.Zeiten != null) return alt; } return t; }
    public static Liedtext Lies(string roh, bool en = false) {
        var t = new Liedtext(); var bleibt = new List<string>(); foreach (var zeile in (roh ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) {
            var z = zeile.Trim(); var m = Regex.Match(z, "^@zeiten (kurz|lang):(.*)$"); if (m.Success) { t.FuerLang = m.Groups[1].Value == "lang"; t.Zeiten = m.Groups[2].Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => { double d; return double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : double.NaN; }).ToList(); continue; }
            bleibt.Add(zeile.TrimEnd()); if (z.StartsWith("@strophe")) { if (t.Zeilen.Count > 0 && (t.Strophen.Count == 0 || t.Strophen[t.Strophen.Count - 1] < t.Zeilen.Count)) t.Strophen.Add(t.Zeilen.Count); continue; } if (z.StartsWith("#") || z.StartsWith("@") || Regex.IsMatch(z, "^\\[.*\\]$")) continue; var l = Zeile(z, en); if (l.Count > 0 || t.Zeilen.Count > 0 && t.Zeilen[t.Zeilen.Count - 1].Count > 0) t.Zeilen.Add(l); }
        if (t.Strophen.Count > 0 && t.Strophen[t.Strophen.Count - 1] >= t.Zeilen.Count) t.Strophen.RemoveAt(t.Strophen.Count - 1);
        t.Roh = string.Join("\n", bleibt.ToArray()).Trim('\n', ' '); if (!t.Gilt(t.Zeiten)) t.Zeiten = null; return t; }
    static List<Silbe> Zeile(string z, bool en) {
        var l = new List<Silbe>(); int vorab = 0; string vorn = ""; foreach (var wort in z.Split(new[] { ' ', '\t', '\u00A0' }, StringSplitOptions.RemoveEmptyEntries)) {
            bool hand = handTrennung.IsMatch(wort); var buf = new StringBuilder(); int anfang = l.Count; Action raus = () => { var s = buf.ToString(); buf.Clear(); if (s == "") return;
                if (!s.Any(char.IsLetterOrDigit) || angehaengt.IsMatch(s)) { if (l.Count > 0) l[l.Count - 1].Text += (l.Count == anfang ? " " : "") + s; else vorn += s + (s.Any(char.IsLetter) ? " " : ""); return; }
                foreach (var teil in hand ? new List<string> { s } : en ? TrennerEn.Trenne(s) : Trenner.Trenne(s)) { l.Add(new Silbe { Text = vorn + teil, Vorab = vorab }); vorn = ""; vorab = 0; } };
            for (int i = 0; i < wort.Length; i++) { char c = wort[i]; if (c == '_') { raus(); if (l.Count > 0) l[l.Count - 1].Halte++; else vorab++; } else if ((c == '-' || c == '\u00AD') && i > 0 && i + 1 < wort.Length && char.IsLetterOrDigit(wort[i + 1])) { if (char.IsUpper(wort[i + 1]) && c == '-') buf.Append(c); raus(); } else if (c == '-' && i > 0 && wort[i - 1] == '_') continue; else buf.Append(c); }
            raus(); if (l.Count > 0) l[l.Count - 1].Ende = true; }
        return l; }
    // Zurück in Schreibweise, mit allen Trennstrichen
    public string AlsText() { return string.Join("\n", Zeilen.Select(z => { var s = new StringBuilder(); if (z.Count > 0 && z[0].Vorab > 0) s.Append(new string('_', z[0].Vorab)).Append(' '); foreach (var x in z) { s.Append(x.Text).Append('_', x.Halte).Append(x.Ende ? " " : x.Text.EndsWith("-") && x.Halte == 0 ? "" : "-"); } return s.ToString().TrimEnd(' ', '-'); }).ToArray()).Trim('\n'); }

    // ---------- Text in der MIDI-Datei ----------
    static readonly char[] leer = { ' ', '\t', '\0' };
    public static Liedtext AusMidi(Lied l) {
        List<KeyValuePair<double, string>> best = null; foreach (int art in new[] { 5, 1 }) { foreach (var spur in l.Worte) { var a = spur.Where(x => x.Art == art && x.Roh.Length > 0).ToList(); if (a.Count < 6) continue; var alles = Lesbar(a.SelectMany(x => x.Roh.Concat(new byte[] { 1 })).ToArray()).Split('\x01'); if (alles.Length < a.Count) continue; bool kar = alles.Any(x => x.StartsWith("@")); var w = new List<KeyValuePair<double, string>>(); for (int i = 0; i < a.Count; i++) if (!alles[i].StartsWith("@") && (kar || art == 5 || a[i].B > 0)) w.Add(new KeyValuePair<double, string>(a[i].B, alles[i]));
                if (w.Count >= 6 && w.Average(x => x.Value.Length) < 14 && w.Select(x => Math.Round(x.Key, 3)).Distinct().Count() > w.Count / 3 && (best == null || w.Count > best.Count)) best = w; } if (best != null) break; }
        if (best == null) return null; var inhalt = best.Where(x => x.Value.Trim('/', '\\', '\r', '\n', ' ').Length > 0).ToList(); bool luft = inhalt.Any(x => x.Value.Trim('/', '\\', '\r', '\n').StartsWith(" ") || x.Value.Trim('\r', '\n', '/').EndsWith(" ")), striche = inhalt.Any(x => x.Value.TrimEnd().EndsWith("-"));
        var t = new Liedtext { Herkunft = "midi", Zeiten = new List<double>() }; var z = new List<Silbe>(); Action<bool> um = absatz => { if (z.Count > 0) { z[z.Count - 1].Ende = true; t.Zeilen.Add(z); z = new List<Silbe>(); } if (absatz && t.Zeilen.Count > 0 && t.Zeilen[t.Zeilen.Count - 1].Count > 0) t.Zeilen.Add(z = new List<Silbe>()); if (absatz) z = new List<Silbe>(); }; bool umbrueche = best.Count(x => x.Value.IndexOfAny(new[] { '/', '\\', '\r', '\n' }) >= 0) > 1; double davor = 0;
        foreach (var x in best.OrderBy(q => q.Key)) {
            var s = x.Value.Trim('\0'); while (s.Length > 0 && "/\\\r\n".IndexOf(s[0]) >= 0) { um(s[0] == '\\'); s = s.Substring(1); } bool danach = false, ab = false; while (s.Length > 0 && "/\\\r\n".IndexOf(s[s.Length - 1]) >= 0) { danach = true; ab |= s[s.Length - 1] == '\\'; s = s.Substring(0, s.Length - 1); }
            bool vorne = s.StartsWith(" ") || s.StartsWith("\t"), hinten = s.EndsWith(" ") || s.EndsWith("\t"), weiter = s.TrimEnd().EndsWith("-") && s.Trim().Length > 1; var kern = Regex.Replace(s.Trim(leer), "[\\s_]+", " ").Trim(); if (weiter) kern = kern.TrimEnd('-'); if (vorne && z.Count > 0) z[z.Count - 1].Ende = true;
            if (kern == "") { if (hinten && z.Count > 0) z[z.Count - 1].Ende = true; } else if (!kern.Any(char.IsLetterOrDigit) && z.Count > 0) z[z.Count - 1].Text += kern; else {
                if (!umbrueche && z.Count > 0 && z[z.Count - 1].Ende) { int lang = z.Sum(q => q.Text.Length + (q.Ende ? 1 : 0)); if (lang > 40 || lang > 14 && x.Key - davor > 1.6) um(false); }
                z.Add(new Silbe { Text = kern, Ende = !weiter && (hinten || !luft) }); t.Zeiten.Add(x.Key); davor = x.Key; }
            if (danach) um(ab); }
        um(false); while (t.Zeilen.Count > 0 && t.Zeilen[t.Zeilen.Count - 1].Count == 0) t.Zeilen.RemoveAt(t.Zeilen.Count - 1); if (t.Anzahl < 6) return null; t.Roh = t.AlsText(); return t; }

    // ---------- Silben auf Töne legen ----------
    // Die Melodie: oberste Stimme der rechten Hand. Was unter einem noch klingenden höheren Ton anfängt, ist Begleitung; ein übergebundener Ton bekommt nur eine Silbe
    public static List<Note> Melodie(Lied l) {
        var r = l.Noten.Where(n => n.Hand == 'r').ToList(); if (r.Count == 0) r = l.Noten.Where(n => n.Hand != 'x').ToList(); var m = new List<Note>(); foreach (var g in r.GroupBy(n => Math.Round(n.B * 24)).OrderBy(g => g.Key)) { var o = g.OrderBy(n => n.M).Last(); if (m.Any(n => n.M > o.M && n.B + n.L > o.B + Math.Min(.25, o.L / 2))) continue; m.Add(o); }
        for (int i = m.Count - 2; i >= 0; i--) if (m[i].L < .11 && m[i + 1].B - m[i].B < .13) m.RemoveAt(i); return m; } // Vorschläge zählen nicht
    public List<Textzeile> Zu(Lied gezeigt, Lied kurz) {
        var mk = Melodie(kurz); bool lang = gezeigt != kurz; var mg = lang ? Melodie(gezeigt) : mk; int n = mk.Count, runden = lang && n > 0 ? mg.Count / n : 1; for (int i = 0; lang && i < runden * n; i++) if (mg[i].M != mk[i % n].M) { runden = 0; break; } // lange Fassung: die Melodie mehrmals hintereinander
        var aus = new List<Textzeile>(); if (Gilt(Zeiten) && (FuerLang == lang || !FuerLang && runden > 0)) { var erste = Zeiten.Count == Anzahl ? Zeilen : Strophe(0); if (FuerLang == lang) Lege(aus, erste, Zeiten, mg); else for (int s = 0; s < runden; s++) { int s0 = s * n; if (erste != Zeilen && s % (Strophen.Count + 1) > 0) { var st = Strophe(s); Lege(aus, st, Auto(st, mg.Skip(s0).Take(n).ToList()), mg); continue; } Lege(aus, erste, Zeiten.Select(b => { if (double.IsNaN(b)) return b; int i = 0; while (i + 1 < n && mk[i + 1].B <= b + .02) i++; return mg[s0 + i].B + b - mk[i].B; }).ToList(), mg); } }
        else if (lang && runden > 0 && Bedarf <= n + 2) for (int s = 0; s < runden; s++) { var st = Strophe(s); Lege(aus, st, Auto(st, mg.Skip(s * n).Take(n).ToList()), mg); } else { var st = lang ? Zeilen : Strophe(0); Lege(aus, st, Auto(st, mg), mg); }
        return aus; }
    static List<double> Auto(List<List<Silbe>> zeilen, List<Note> m) { var z = new List<double>(); int i = 0; foreach (var s in zeilen.SelectMany(x => x)) { i += s.Vorab; z.Add(i < m.Count ? m[i].B : double.NaN); i += 1 + s.Halte; } return z; }
    static void Lege(List<Textzeile> aus, List<List<Silbe>> zeilen, List<double> zeiten, List<Note> m) {
        int nr = 0; var da = new List<Silbe>(); foreach (var z in zeilen) { var t = new Textzeile(); foreach (var s in z) { double b = zeiten[nr++]; if (double.IsNaN(b)) continue; var k = s.Kopie(); k.Von = b; t.S.Add(k); da.Add(k); }
            while (t.S.Count > 0) { var kopf = new Textzeile(); int bis = t.S.Count; if (t.Bisher(bis).Length > 64) { int best = -1; for (int i = 1; i < t.S.Count; i++) if (t.S[i - 1].Ende && (best < 0 || Math.Abs(t.Bisher(i).Length - 44) < Math.Abs(t.Bisher(best).Length - 44))) best = i; if (best > 0) bis = best; } kopf.S.AddRange(t.S.Take(bis)); t = new Textzeile { S = t.S.Skip(bis).ToList() }; aus.Add(kopf); } }
        for (int i = 0; i < da.Count; i++) { double naechste = i + 1 < da.Count ? da[i + 1].Von : double.MaxValue, bis = Math.Min(naechste, da[i].Von + 4), ende = -1; foreach (var n in m) if (n.B > da[i].Von - .3 && n.B < bis - .05 && (ende < 0 || n.B < ende + 1)) ende = Math.Max(ende, n.B + n.L); da[i].Bis = Math.Max(da[i].Von + .05, Math.Min(naechste, ende < 0 ? da[i].Von + 1 : ende)); } }
}

#if PROBE
// Werkzeug: --texte ziel.txt [Titelteil] zeigt zu jedem Lied die Melodie und, wenn es einen Text gibt, welche Silbe auf welchem Ton liegt
static class Textpruefung {
    static readonly string[] ton = { "c", "cis", "d", "es", "e", "f", "fis", "g", "as", "a", "b", "h" };
    public static int Los(string ziel, string teil) {
        var s = new StringBuilder(); int fehler = 0; Func<Note, string> n_ = n => ton[n.M % 12] + (n.M / 12 - 1) + ":" + n.L.ToString("0.##", CultureInfo.InvariantCulture);
        foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal)) { var name = Path.GetFileNameWithoutExtension(f); if (teil != "" && name.IndexOf(teil, StringComparison.OrdinalIgnoreCase) < 0) continue; var l = Lied.Lade(f); var t = Liedtext.Fuer(l); var m = Liedtext.Melodie(l); var g = Uebung.Lang(l); int runden = 1; if (g != null) { var mg = Liedtext.Melodie(g); runden = m.Count > 0 ? mg.Count / m.Count : 0; for (int i = 0; i < runden * m.Count; i++) if (mg[i].M != m[i % m.Count].M) { runden = 0; break; } }
            int st = t == null ? 0 : t.Strophen.Count + 1; var klage = ""; if (t != null) for (int i = 0; i < st; i++) { int b = t.Strophe(i).Sum(z => z.Sum(q => q.Vorab + 1 + q.Halte)); if (b != m.Count) klage += " Strophe " + (i + 1) + " hat " + b + " statt " + m.Count + "."; } if (klage != "") fehler++;
            s.AppendLine((t == null ? "OHNE   " : klage == "" ? "ok     " : "FEHLER ") + f.Substring(7) + "  Töne " + m.Count + "  Takt " + l.Takt + "  lange Fassung " + runden + "-mal  Strophen " + st + klage); if (teil == "") continue;
            int nr = 0; foreach (var tk in l.Takte) { var h = m.Where(n => n.B >= tk.B - .01 && n.B < tk.B + tk.L - .01).ToList(); if (h.Count == 0) continue; s.AppendLine("   " + (++nr) + " | " + string.Join("  ", h.Select(n_).ToArray())); }
            if (t != null) for (int i = 0; i < st; i++) { s.AppendLine("   Strophe " + (i + 1)); int k = 0; foreach (var z in t.Strophe(i)) { if (z.Count == 0) continue; s.Append("     "); foreach (var q in z) { k += q.Vorab; s.Append(q.Text + "[" + (k < m.Count ? n_(m[k]) : "ZU VIEL") + (q.Halte > 0 ? " +" + q.Halte : "") + "] "); k += 1 + q.Halte; } s.AppendLine(); } } }
        File.WriteAllText(ziel, s.ToString(), new UTF8Encoding(false)); Console.WriteLine(fehler + " mit falscher Silbenzahl"); return fehler; } }
#endif

// Die Zeile über den Noten: oben groß, was gerade dran ist, darunter klein, was kommt
class Textbahn : FrameworkElement {
    static readonly Typeface schrift = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), duenn = new Typeface(F.Schrift, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
    List<Textzeile> z = new List<Textzeile>(); double b; string stand = ""; public bool Klein; public double Rand = 20; public int Tippen = -1; // Tippen: so viele Silben sind schon gesetzt
    public Textbahn() { IsHitTestVisible = false; ClipToBounds = true; } public List<Textzeile> Zeilen { get { return z; } set { z = value ?? new List<Textzeile>(); stand = ""; InvalidateVisual(); } }
    public int ZeileNr { get { if (Tippen >= 0) { int n = Tippen; for (int i = 0; i < z.Count; i++) { if (n < z[i].S.Count) return i; n -= z[i].S.Count; } } else for (int i = 0; i < z.Count; i++) if (z[i].Bis > b + 1e-3) return i; return z.Count - 1; } }
    // Die Silbe, die jetzt gesungen wird, und wie weit sie ist. -1: noch keine
    public int SilbeNr(int zeile, out double teil) { teil = 0; var s = z[zeile].S; if (Tippen >= 0) { int n = Tippen; for (int i = 0; i < zeile; i++) n -= z[i].S.Count; return Math.Min(n, s.Count); } int nr = -1; for (int i = 0; i < s.Count; i++) if (s[i].Von <= b + 1e-3) nr = i; if (nr >= 0) teil = Math.Max(0, Math.Min(1, (b - s[nr].Von) / Math.Max(.05, s[nr].Bis - s[nr].Von))); return nr; }
    public string Jetzt { get { if (z.Count == 0) return ""; double t; int zn = ZeileNr, n = SilbeNr(zn, out t); return n < 0 || n >= z[zn].S.Count ? "" : z[zn].S[n].Text; } }
    public void Setze(double viertel) { b = viertel; if (z.Count == 0 || !IsVisible) return; double t; int zn = ZeileNr, n = SilbeNr(zn, out t); var neu = zn + "|" + n + "|" + (int)(t * 40) + "|" + Punkte(zn) + "|" + Tippen; if (neu == stand) return; stand = neu; InvalidateVisual(); }
    // Vor einem Einsatz nach längerer Pause zählen Punkte herunter
    int Punkte(int zn) { if (Tippen >= 0) return 0; double fehlt = z[zn].Von - b; return fehlt > .02 && fehlt <= 4 && (zn == 0 || z[zn].Von - z[zn - 1].Bis > 2.9) ? Math.Min(4, (int)Math.Ceiling(fehlt - .02)) : 0; }
    int fuerZeile = -1; double fuerBreite, gross; double[] stellen; Textzeile fuer;
    // Liedtexte bleiben in ihrer Sprache. Das Leerzeichen am Ende hält das Wörterbuch fern (eine Liedzeile kann heißen wie das Lied oder wie ein Knopf) und zählt bei der Breite nicht mit
    static F.Schriftzug Gesungen(string zeile, Typeface art, double gr, Brush b) { return F.Zug(Spr.Roh(zeile + " "), art, gr, b); }
    void Vermiss(int zn) { double w = ActualWidth - 2 * Rand; if (fuer == z[zn] && fuerZeile == zn && fuerBreite == w && gross > 0) return; fuer = z[zn]; fuerZeile = zn; fuerBreite = w; gross = Klein ? 21 : ActualHeight > 78 ? 37 : 31; double voll = Gesungen(fuer.Voll, schrift, gross, F.Text).Breite; if (voll > w && voll > 0) gross = Math.Max(11, Math.Floor(gross * w / voll * 2) / 2); stellen = new double[fuer.S.Count + 1]; for (int i = 1; i <= fuer.S.Count; i++) { var f = new FormattedText(fuer.Bisher(i), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, schrift, gross, F.Text); stellen[i] = f.WidthIncludingTrailingWhitespace; } }
    protected override void OnRenderSizeChanged(SizeChangedInfo i) { gross = 0; InvalidateVisual(); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 40 || h < 10 || z.Count == 0) return; d.DrawRoundedRectangle(F.Flaeche, null, new Rect(0, 0, w, h), 14, 14); int zn = ZeileNr; Vermiss(zn); double teil; int n = SilbeNr(zn, out teil); bool zwei = zn + 1 < z.Count; var weiss = Gesungen(fuer.Voll, schrift, gross, F.Text); var gold = Gesungen(fuer.Voll, schrift, gross, F.Sonne); double klein = Klein ? 12.5 : h > 78 ? 19 : 17, x = (w - weiss.Breite) / 2, y = h * (Klein ? .33 : .37) - weiss.Hoehe / 2;
        d.PushTransform(new TranslateTransform(x, y)); d.DrawDrawing(weiss.Bild); double bis = n < 0 ? 0 : n >= fuer.S.Count ? weiss.Voll + 4 : stellen[n] + (stellen[n + 1] - stellen[n]) * teil; if (bis > 0) { d.PushClip(F.Kasten(new Rect(-4, -4, bis + 4, weiss.Hoehe + 8))); d.DrawDrawing(gold.Bild); d.Pop(); }
        if (n >= 0 && n < fuer.S.Count) { double li = stellen[n], re = stellen[n + 1]; if (fuer.S[n].Ende) re -= gross * .24; d.DrawRoundedRectangle(F.Akzent, null, new Rect(li, weiss.Hoehe - gross * (Klein ? .19 : .1), Math.Max(6, re - li), Klein ? 2 : 3.5), 1.5, 1.5); } d.Pop();
        int p = Punkte(zn); for (int i = 0; i < p; i++) { double px = x - 20 - i * (Klein ? 14 : 18); if (px > 8) d.DrawEllipse(F.Sonne, null, new Point(px, y + weiss.Hoehe / 2), Klein ? 3.5 : 4.5, Klein ? 3.5 : 4.5); }
        if (zwei) { var u = Gesungen(z[zn + 1].Voll, duenn, klein, F.Text2); double m = Math.Min(1, (w - 2 * Rand) / Math.Max(1, u.Breite)); d.PushTransform(new MatrixTransform(m, 0, 0, m, (w - u.Breite * m) / 2, h * (Klein ? .84 : .8) - u.Hoehe * m / 2)); d.DrawDrawing(u.Bild); d.Pop(); } }
}

partial class Fenster {
    Liedtext text; readonly Textbahn textBahn = new Textbahn(); Grid textKasten; Button textWeg; static readonly Dictionary<string, string> entwurf = new Dictionary<string, string>(); // angefangene Texte bleiben, auch wenn das Fenster zugeht
    Lied TextKurz { get { return kurzLied != null && (lied == kurzLied || lied == langLied) ? kurzLied : lied; } }
    // Am Anfang von ZeigeSpieler: Gehört zu diesem Lied ein Text?
    void TextLaden() { tippt = null; textBahn.Tippen = -1; textBahn.Rand = 20; text = vorgabe != null ? null : Liedtext.Fuer(TextKurz); textBahn.Zeilen = text == null ? null : text.Zu(lied, TextKurz); }
    UIElement TextKasten() { if (textKasten == null) { textWeg = Ui.Knopf("Abbrechen", () => TippAus(true)); textWeg.FontSize = 13.5; textWeg.Padding = new Thickness(12, 5, 12, 5); textWeg.HorizontalAlignment = HorizontalAlignment.Right; textWeg.VerticalAlignment = VerticalAlignment.Center; textWeg.Margin = new Thickness(0, 0, 10, 0); textKasten = new Grid { Margin = new Thickness(24, 1, 24, 3) }; textKasten.Children.Add(textBahn); textKasten.Children.Add(textWeg); DockPanel.SetDock(textKasten, Dock.Top); } var alt = textKasten.Parent as Panel; if (alt != null) alt.Children.Remove(textKasten); return textKasten; }
    void TextAnsicht() { if (textKasten == null) return; bool ja = textBahn.Zeilen.Count > 0 && (tippt != null || An("text", true)); textKasten.Visibility = ja ? Visibility.Visible : Visibility.Collapsed; textWeg.Visibility = tippt != null ? Visibility.Visible : Visibility.Collapsed; textBahn.Klein = klein; textKasten.Height = klein ? 42 : ActualHeight > 950 ? 88 : 70; textKasten.Margin = klein ? new Thickness(24, 0, 24, 2) : new Thickness(24, 1, 24, 3); textBahn.InvalidateVisual();
        if (ja && spieler != null && blatt.Visibility == Visibility.Visible && fall.Visibility == Visibility.Visible) { if (klein) blatt.Margin = new Thickness(24, 1, 24, 3); } }
    bool textNamen; void TextBild() { if (textNamen != blatt.Namen) { textNamen = blatt.Namen; BlattPlatz(); } if (textKasten != null && textKasten.Visibility == Visibility.Visible) textBahn.Setze(lied.Viertel(T)); }
    // Schalter „Text“ mit Stift daneben; ohne Text nur der Knopf zum Einfügen
    UIElement TextWahl() {
        if (vorgabe != null || string.IsNullOrEmpty(lied.Datei)) return null; var p = new StackPanel { Orientation = Orientation.Horizontal }; Func<string, string, Action, Button> k = (z, t, a) => { var b = Ui.Knopf(z, t, a); b.FontSize = 13.5; b.Width = b.Height = double.NaN; b.Padding = new Thickness(9, t == null ? 7 : 5, 9, t == null ? 7 : 5); b.Tag = new CornerRadius(9); b.Background = Brushes.Transparent; b.Foreground = F.Text2; p.Children.Add(b); return b; };
        if (text == null) k("st-mikro", "Text einfügen", ZeigeTextEingabe).ToolTip = Ui.Text("Füg den Liedtext ein, dann läuft er beim Spielen mit.", 13, F.Dunkel); else { Button s = null; Action male = () => { bool ja = An("text", true); s.Background = ja ? F.Akzent : Brushes.Transparent; s.Foreground = ja ? F.Dunkel : F.Text2; }; s = k("st-mikro", Spr.T("Text", "lied"), () => { Stand.Setze("ansicht:text", An("text", true) ? 0 : 1); male(); Ansicht(); Zeichne(); }); male(); s.ToolTip = Ui.Text("Liedtext zum Mitsingen ein- und ausblenden", 13, F.Dunkel); var st = k("st-stift", null, ZeigeTextEingabe); st.ToolTip = Ui.Text("Text ändern oder im Takt zurechtrücken", 13, F.Dunkel); }
        return new Border { Child = p, Background = F.Flaeche, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center }; }
    // Für die Liederliste: kleines Mikrofon, wenn es einen Text gibt
    static FrameworkElement MikroDazu(string datei, StackPanel rechts) { if (!Liedtext.Gibt(datei)) return rechts; var r = Ui.Reihe(Ui.Rand(Ui.Zeichen("st-mikro", 13, F.Sonne), 0, 0, 5, 0), rechts); r.HorizontalAlignment = HorizontalAlignment.Right; r.VerticalAlignment = VerticalAlignment.Center; return r; }

    // ---------- Fenster „Text einfügen“ ----------
    TextBox textFeld; TextBlock textZahl;
    void ZeigeTextEingabe() {
        if (lied == null || vorgabe != null) return; if (tippt != null) TippAus(true); Pause(); var kurz = TextKurz; string titelT = kurz.Titel, alt = text == null ? "" : text.NurErste().Roh, vor; bool ausEntwurf = entwurf.TryGetValue(titelT, out vor) && vor != alt; int toene = Liedtext.Melodie(kurz).Count; bool gross = !klein;
        textFeld = new TextBox { Text = ausEntwurf ? vor : alt, FontSize = gross ? 17 : 15, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = gross ? Math.Min(420, Math.Max(200, ActualHeight - 440)) : Math.Max(120, ActualHeight - 378), Padding = new Thickness(12, 10, 8, 10), Background = Brushes.Transparent, Foreground = F.Text, BorderThickness = new Thickness(0), CaretBrush = F.Text, SelectionBrush = F.Akzent, MaxLength = 30000 };
        var feld = textFeld; feld.PreviewKeyDown += (s, e) => getippt = ""; textZahl = Ui.Text("", 14, F.Text2); var zahl = textZahl; Action zaehle = () => { var t = Liedtext.LiesEigen(feld.Text); int n = t.Bedarf; zahl.Text = t.Anzahl == 0 ? Liedtext.Mitgeliefert(kurz) ? Spr.T("Speicherst du leer, kommt der mitgelieferte Text zurück.") : Spr.F("Noch kein Text. Die Melodie hat {0} Töne.", toene) : Spr.N(t.Anzahl, "{0} Silbe für {1} Töne.", "{0} Silben für {1} Töne.", toene) + " " + (n > toene && langLied == null ? Spr.N(n - toene, "Die letzte passt nicht mehr aufs Lied.", "Die letzten {0} passen nicht mehr aufs Lied.") : Spr.T(n == toene ? "Passt genau." : n > toene ? "Der Rest geht auf die nächste Strophe." : n > toene * .97 ? "Passt fast genau." : "Liegt etwas daneben? Tipp den Text einmal im Takt mit.")) + (text != null && text.Strophen.Count > 0 ? " " + Spr.T("Die anderen Strophen bleiben, wie sie sind.") : ""); }; feld.TextChanged += (s, e) => { entwurf[titelT] = feld.Text; zaehle(); }; zaehle();
        Func<bool> sichere = () => { var t = Liedtext.LiesEigen(feld.Text); var f = Liedtext.Datei(titelT); try { if (t.Anzahl == 0) { if (File.Exists(f)) File.Delete(f); Liedtext.Vergiss(); } else if (text == null || feld.Text != alt) { if (text != null) { t = Liedtext.Lies(feld.Text + text.Weitere); t.NimmZeiten(text); } t.Speichere(titelT); } } catch (Exception e) { zahl.Text = Spr.F("Das Speichern hat nicht geklappt. {0}", e.Message); return false; } entwurf.Remove(titelT); DeckeZu(); Stand.Setze("ansicht:text", 1); ZeigeSpieler(); return true; };
        var speichern = Ui.Knopf("ph-check-bold", "Speichern", () => { if (sichere() && text != null) Hinweis("st-mikro", "Der Text läuft jetzt mit.", F.C("#6FD08C")); }, true); var tippen = Ui.Knopf("ph-metronome-fill", "Mittippen", () => { if (Liedtext.LiesEigen(feld.Text).Anzahl == 0) { zahl.Text = Spr.T("Schreib erst einen Text hinein."); return; } if (sichere()) TippLos(); }); tippen.ToolTip = Ui.Text("Speichert und spielt das Lied ab. Du drückst bei jeder Silbe eine Taste, dann sitzt der Text genau.", 13, F.Dunkel);
        var trennen = Ui.Knopf("st-schere", "Silben zeigen", () => { int c = feld.CaretIndex; var t = Liedtext.LiesEigen(feld.Text).AlsText(); feld.SelectAll(); feld.SelectedText = t; feld.Select(Math.Min(c, t.Length), 0); feld.Focus(); }); trennen.ToolTip = Ui.Text("Setzt die Trennstriche in den Text. So siehst du, ob alles richtig getrennt ist, und kannst es ändern.", 13, F.Dunkel);
        foreach (var x in new[] { tippen, trennen }) x.Margin = new Thickness(8, 0, 0, 0); var unten = new WrapPanel(); foreach (var x in new[] { speichern, tippen, trennen }) unten.Children.Add(x);
        var hilfe = Ui.Text(gross ? "Schreib den Text hier hinein oder füg ihn ein, jede Zeile für sich. Silben trennt das Programm selbst. Stimmt eine nicht, setz Striche: Mö-wen-dreck. Ein _ dahinter hält eine Silbe einen Ton länger." : "Jede Zeile für sich. Silben trennen: Mö-wen-dreck. Ein _ hält die Silbe länger.", gross ? 15 : 13.5, F.Text2); var kopf = Ui.Fett(Spr.F("Text zu „{0}“", Songname(kurz)), gross ? 24 : 20); kopf.Margin = new Thickness(0, gross ? 0 : -14, 40, 0); Einzeilig(kopf);
        Decke(Ui.Spalte(kopf, Ui.Rand(hilfe, 0, 4, gross ? 30 : 40, gross ? 12 : 8), new Border { Child = feld, Background = F.Hoch, CornerRadius = new CornerRadius(12), Padding = new Thickness(4, 0, 4, 0) }, Ui.Rand(zahl, 2, gross ? 10 : 6, 0, gross ? 14 : 8), unten), 760); if (!gross) ((UIElement)unten).SetValue(MarginProperty, new Thickness(0, 0, 0, -14)); if (!Program.Test) Dispatcher.BeginInvoke(new Action(() => { feld.Focus(); feld.CaretIndex = 0; }), System.Windows.Threading.DispatcherPriority.Input);
    }

    // ---------- Mittippen: Das Lied läuft, jede Silbe bekommt einen Tastendruck ----------
    class Mittippen { public Lied Lied; public int Zahl; public List<double> B = new List<double>(); public long Zuletzt; public string Modus; public bool Lang; } Mittippen tippt;
    void TippLos() {
        if (text == null || lied == null) return; HinweisWeg(); var t = text.NurErste(); var m = new Mittippen { Modus = modus, Lang = lied == langLied, Zahl = t.Anzahl }; if (m.Lang && t.Bedarf <= Liedtext.Melodie(kurzLied).Count + 2) lied = kurzLied; modus = "hoeren"; abVon = -1; ZeigeSpieler(); m.Lied = lied; tippt = m;
        textBahn.Rand = 130; textBahn.Tippen = 0; textBahn.Zeilen = t.Zeilen.Where(z => z.Count > 0).Select(z => new Textzeile { S = z.ToList() }).ToList(); Ansicht(); VonVorn(); Start(); }
    void TippVorn() { if (tippt == null) return; if (modus != "hoeren" || abVon >= 0 || tippt.Lied != lied) { TippAus(false); return; } tippt.B.Clear(); tippt.Zuletzt = 0; textBahn.Tippen = 0; start = T = -lied.Schlag * Math.Max(3, lied.Takt); klick = int.MinValue; meldung.Text = Spr.T("Drück bei jeder Silbe die Leertaste oder eine Klaviertaste."); }
    // Abbrechen: Nichts wird geändert
    void TippAus(bool zeigen) { if (tippt == null) return; var m = tippt; tippt = null; if (!zeigen) { textBahn.Tippen = -1; textBahn.Rand = 20; textBahn.Zeilen = text.Zu(lied, TextKurz); Ansicht(); return; } TippZurueck(m); }
    void TippZurueck(Mittippen m) { Pause(); modus = m.Modus; if (m.Lang && langLied != null) lied = langLied; ZeigeSpieler(); }
    bool TippTon() {
        if (tippt == null) return false; if (!laeuft || T < -.35 * Tempo || tippt.Zuletzt != 0 && Uhrzeit - tippt.Zuletzt < 70) return true; tippt.Zuletzt = Uhrzeit; double b = lied.Viertel(T), davor = tippt.B.Count > 0 ? tippt.B[tippt.B.Count - 1] : -9; Note nah = null; foreach (var n in lied.Noten) if (n.Hand != 'x' && n.B > davor + .06 && Math.Abs(n.T - T) / Tempo < .2 && (nah == null || Math.Abs(n.T - T) - (n.Hand == 'r' ? .05 : 0) < Math.Abs(nah.T - T) - (nah.Hand == 'r' ? .05 : 0))) nah = n;
        tippt.B.Add(nah != null ? nah.B : Math.Max(b, davor + .06)); textBahn.Tippen = tippt.B.Count; if (tippt.B.Count >= tippt.Zahl) TippFertig(); else Zeichne(); return true; }
    // Alle Silben gesetzt oder das Lied ist zu Ende
    bool TippFertig() {
        if (tippt == null) return false; var m = tippt; tippt = null; if (m.B.Count == 0) { TippZurueck(m); Hinweis("ph-question-bold", "Es kam keine Taste an. Der Text bleibt, wie er war.", F.C("#FFC857")); return true; } bool lang0 = langLied != null && lied == langLied, rest = m.B.Count < m.Zahl, alt = text.Zeiten != null && text.FuerLang == lang0; if (rest) m.B = text.Ergaenzt(m.B, lied, lang0); text.Zeiten = m.B; text.FuerLang = lang0; bool ging = true; try { text.Speichere(TextKurz.Titel); } catch (Exception) { ging = false; }
        TippZurueck(m); Hinweis(ging ? "ph-check-bold" : "ph-x-bold", ging ? rest ? alt ? "Der Anfang sitzt neu, der Rest bleibt, wie er war." : "Der Anfang sitzt, den Rest habe ich geschätzt." : "Fertig, der Text sitzt." : "Der Text ließ sich nicht speichern.", F.C(ging ? "#6FD08C" : "#FF5D6C")); return true; }
    // Vor allen anderen Tastenkürzeln: Beim Mittippen gehört die Leertaste dem Text
    protected override void OnPreviewKeyDown(KeyEventArgs e) {
#if !NETZ
        if (VollTaste(e)) return; // F11, OnlineWindows.cs. Im Browser gehört die Taste dem Browser
#endif
        if (tippt != null && laeuft && decke.Visibility != Visibility.Visible && (e.Key == Key.Space || e.Key == Key.Escape)) { e.Handled = true; if (e.Key == Key.Escape) TippAus(true); else if (!e.IsRepeat) TippTon(); return; } base.OnPreviewKeyDown(e); }
}
}
