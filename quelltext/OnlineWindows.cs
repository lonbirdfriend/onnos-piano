#if !NETZ
// Gegenstück unter Windows zu netz/bruecke/NetzOnline.cs: Konto, Abgleich, Board, „Problem melden“ und Vollbild. Die Seiten dazu stehen in OnlineSeiten.cs, das Paket in OnlineStand.cs, der Weg ins Netz in Konto.cs.
//
// Ohne Angaben in daten/online.txt gibt es davon nichts zu sehen, und hier geht keine einzige Anfrage hinaus. Mit Angaben erst, wenn sich jemand anmeldet oder etwas meldet.
//
// ABGLEICH: kurz nach dem Start alle Spielstände, danach alle fünf Minuten der offene, beim Schließen noch einmal, höchstens drei Sekunden lang. Er läuft in einem Nebenfaden; angefasst wird der Spielstand nur auf dem Faden
// der Oberfläche. Übernommen wird, wenn gerade niemand spielt. Fehlt das Netz, bleibt es still, und beim nächsten Mal geht es weiter. Zusammengeführt wird nach den Regeln in Konto.cs (Klasse Zusammen)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Input;
using System.Windows.Threading;

namespace Klavier {
static class Online {
    // ---------- Angaben ----------
    static KontoEinstellungen e = new KontoEinstellungen(); static Konto konto; static Cloudstand wolke; static string ordner;
    static Online() { if (!Program.Test && !Erststart.An) Lade("daten/online.txt", Path.GetDirectoryName(Erststart.Stand)); }
    public static void Lade(string datei, string wohin) {
        var d = new Dictionary<string, string>(); try { if (File.Exists(datei)) foreach (var z in File.ReadAllLines(datei, Encoding.UTF8)) { int i = z.IndexOf('='); if (i > 0 && z[0] != '#') d[z.Substring(0, i).Trim()] = z.Substring(i + 1).Trim(); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        Func<string, string> hol = k => { string v; return d.TryGetValue(k, out v) ? v : ""; }; Stelle(hol("seite"), hol("konto_adresse"), hol("konto_schluessel"), wohin); }
    public static void Stelle(string seite, string adresse, string schluessel, string wohin) {
        e = new KontoEinstellungen { Seite = Sicher(seite), Adresse = Sicher(adresse), Schluessel = Geheim(schluessel) ? "" : schluessel, Sprache = Spr.Code }; ordner = wohin; Setze(e.Da ? new Konto(e, wohin) : null); }
    static void Setze(Konto k) { konto = k; wolke = k == null ? null : new Cloudstand(k, ordner); abdruck.Clear(); alleDurch = Wartet = false; Wort = ""; }
#if PROBE
    public static void Nachbau(Konto k) { Setze(k); } // der Selbsttest spielt den Server selbst
#endif
    static string Sicher(string a) { Uri u; return Uri.TryCreate(a, UriKind.Absolute, out u) && u.Scheme == "https" ? a.TrimEnd('/') : ""; }
    // Ein geheimer Schlüssel hat in einem Programm, das jeder auspacken kann, nichts verloren
    static bool Geheim(string s) { if (s.StartsWith("sb_secret", StringComparison.OrdinalIgnoreCase)) return true; var t = s.Split('.'); if (t.Length != 3) return false; try { var b = t[1].Replace('-', '+').Replace('_', '/'); return Encoding.UTF8.GetString(Convert.FromBase64String(b.PadRight((b.Length + 3) / 4 * 4, '='))).Contains("service_role"); } catch (FormatException) { return true; } }

    // ---------- Was Online.cs braucht ----------
    public static bool Da { get { return e.Da; } } public static bool MeldenDa { get { return Seite != ""; } } public static bool Angemeldet { get { return konto != null && konto.An; } } public static bool IstVoll; public static bool MitVollbild { get { return true; } }
    public static string Seite { get { return e.Seite ?? ""; } } public static string Mail { get { return konto == null ? "" : konto.Mail ?? ""; } }
    public static string Andere { get { return Seite == "" ? "" : Seite + "/spielen/" + (Spr.En ? "?sprache=en" : ""); } } public const string AndereBild = "ph-desktop-bold", AndereName = "Im Browser spielen", AndereSatz = "Dasselbe Programm ohne Installation, auch auf dem Tablet";
    public static void Board(Fenster f) { f.Oeffne_("/board"); } public static void Konto(Fenster f) { f.ZeigeKonto(); } public static void Melden(Fenster f) { Fenster.MeldeSeite = Seite; f.ZeigeMelden(); }
    public static void Teilen(Fenster f, string text, string titel, bool unberuehrt) { f.ZeigeTeilen(text, titel, unberuehrt); } public static string Ordner { get { return ordner; } }
    public static void Zeigen(Fenster f, string text, string titel) { f.ZeigeVeroeffentlichen(text, titel); } public static void Vollbild(bool ja) { var f = System.Windows.Application.Current == null ? null : System.Windows.Application.Current.Windows.OfType<Fenster>().FirstOrDefault(); if (f != null) f.VollSetzen(ja); }
    public static object Ruf(string name, Dictionary<string, object> angaben) { var k = konto; if (k == null) throw new KontoFehler("anmelden"); return k.Ruf(name, angaben); } // nie auf dem Faden der Oberfläche
    // Was auch ohne Konto geht. Ist jemand angemeldet, gehört es zu seinem Konto. Ist der Ausweis abgelaufen, geht es eben ohne
    public static object RufOffen(string name, Dictionary<string, object> angaben) { var k = konto; if (k == null) throw new KontoFehler("fehlt"); if (k.An) try { return k.Ruf(name, angaben); } catch (KontoFehler x) { if (x.Wort != "abgelaufen" && x.Wort != "anmelden") throw; } return k.RufOhne(name, angaben); }

    // ---------- An- und Abmelden ----------
    public static bool Wartet; static int anmeldung; public static Action<string> Oeffner; // Oeffner: Der Selbsttest macht keinen Browser auf
    public static void Anmelden(Fenster f) {
        if (konto == null) return; int ich = ++anmeldung; Wartet = true; Wort = ""; konto.AnmeldenImBrowser(x => f.Dispatcher.BeginInvoke(new Action(() => { if (ich != anmeldung) return; Wartet = false; Wort = x == null ? "" : x.Wort; if (x == null) alleDurch = false; f.KontoFertig(x == null); if (x == null) Los(f); })), Oeffner); f.KontoNeu(); }
    public static void Abbrechen(Fenster f) { anmeldung++; Wartet = false; if (konto != null) konto.Abbrechen(); f.KontoNeu(); }
    public static void Abmelden(Fenster f) { var k = konto; if (k == null) return; Wort = ""; abdruck.Clear(); new Thread(() => { try { k.Abmelden(); } catch (Exception) { } f.Dispatcher.BeginInvoke(new Action(f.KontoNeu)); }) { IsBackground = true, Name = "Abmelden" }.Start(); SpinWait.SpinUntil(() => !k.An, 400); f.KontoNeu(); }
    // Der Spielstand hier gehörte bisher zu einem anderen Konto. Erst auf ausdrücklichen Wunsch zieht er um
    public static void Uebergib(Fenster f) { foreach (var s in Profile.Ort.Alle()) { var fach = Standort.Fach(s.Kennung); if (wolke.Fremd(fach)) wolke.Uebergib(fach); } alleDurch = false; Los(f); }

    // ---------- Abgleich ----------
    const int Pause = 300, Gleich_ = 30, Schluss = 3000; static readonly object tor = new object(); static volatile bool schluss; static bool zuSpaet, alleDurch; static Thread faden; static DateTime naechster; static readonly Dictionary<string, string> abdruck = new Dictionary<string, string>();
    public static bool Laeuft { get; private set; } public static string Wort = ""; // Wort: woran es zuletzt lag, siehe Fenster.OnlineSatz
    public static DateTime? Zuletzt { get { return Standort.Jetzt(Profile.Jetzt, "", "", "").Zuletzt; } }
    public static void Start(Fenster f) { if (konto == null) return; naechster = DateTime.UtcNow.AddSeconds(4); var u = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) }; u.Tick += (s, x) => { if (Angemeldet && !Laeuft && DateTime.UtcNow >= naechster) Los(f); }; u.Start(); }
    public static void Los(Fenster f) {
        if (!Angemeldet || Laeuft || schluss) return; Laeuft = true; bool alle = !alleDurch; f.KontoNeu();
        faden = new Thread(() => { var w = Abgleich(f, alle); f.Dispatcher.BeginInvoke(new Action(() => { Laeuft = false; bool ab = w == "abgelaufen" && Wort != w; Wort = w == "spaeter" || w == "anmelden" ? "" : w; if (w == "") alleDurch = true; naechster = DateTime.UtcNow.AddSeconds(w == "spaeter" ? Gleich_ : Pause); f.KontoNeu(); if (ab) f.KontoAbgelaufen(); })); }) { IsBackground = true, Name = "Abgleich" }; faden.Start(); }
    // Alles geschafft: "". Fehler eines Spielstands halten die anderen nicht auf, ohne Netz oder Ausweis ist gleich Schluss
    public static string Abgleich(Fenster f, bool alle) {
        try {
            var w = wolke; var k = konto; if (w == null || k == null) return "anmelden"; List<Spielstand> l = null; string jetzt = null; AmFaden(f, () => { l = Profile.Ort.Alle(); jetzt = Profile.Jetzt.Kennung; }); l = l.OrderBy(s => s.Kennung == jetzt ? 0 : 1).ToList();
            var dort = new Dictionary<string, int>(); var a = k.Ruf("stand_liste", new Dictionary<string, object>()) as System.Collections.IEnumerable; if (a != null) foreach (var x in a) { var n = Json.Text(x, "fach"); if (n != null) dort[n] = (int)Json.Zahl(x, "fassung"); }
            string wort = ""; var war = new HashSet<string>(); Action<Spielstand, bool> eins = (s, neu) => { var fach = Standort.Fach(s.Kennung); if (fach.Length > 40 || !war.Add(fach)) return; int fassung; dort.TryGetValue(fach, out fassung); try { Eins(f, w, s, fach, fassung, s.Kennung == jetzt, neu); } catch (KontoFehler x) { if (x.Wort == "netz" || x.Wort == "abgelaufen" || x.Wort == "anmelden") throw; if (wort == "" || wort == "spaeter") wort = x.Wort; } };
            foreach (var s in l) if (alle || s.Kennung == jetzt) eins(s, false);
            // Was es nur im Konto gibt, kommt als neuer Spielstand dazu. Hat ihn hier jemand gelöscht, bleibt er weg
            if (alle) foreach (var fach in dort.Keys.OrderBy(x => x, StringComparer.Ordinal)) { var kenn = Standort.Kennung(fach); if (war.Contains(fach) || kenn == null || w.Kennt(fach) || w.Fremd(fach)) continue; Spielstand platz = null; AmFaden(f, () => { if (Profile.Ort.Alle().Count < Profilordner.Hoechstens) platz = Profile.Ort.Platz(kenn); }); if (platz != null) eins(platz, true); }
            return wort; }
        catch (KontoFehler x) { return x.Wort; } catch (Exception) { return "stoerung"; } } // ein Fehler hier darf nie das Programm beenden
    static void Eins(Fenster f, Cloudstand w, Spielstand s, string fach, int fassung, bool offen, bool neu) {
        if (w.Fremd(fach)) throw new KontoFehler("anderes_konto"); Func<Standort> ort = () => { var o = f.OnlineOrt(s, offen); if (o.Gesperrt) throw new KontoFehler("klemmt"); return o; }; string stand = null; bool nichts = false;
        AmFaden(f, () => { var o = ort(); if (!neu && w.Verrutscht(fach, o.Gemerkt, o.Frisch)) w.Uebergib(fach); string alt; lock (abdruck) abdruck.TryGetValue(fach, out alt); nichts = alt != null && fassung > 0 && fassung == w.Fassung(fach) && alt == Standort.Abdruck(o.Paket()); }); if (nichts) return;
        w.Gleiche(fach, tu => AmFaden(f, () => {
            var o = ort(); var alt = o.Paket(); var n = tu(alt); if (n == null) { stand = Standort.Abdruck(alt); return; } bool echt = Standort.Anders(n, alt); if (echt && offen && !schluss && !f.OnlineFrei(n, alt)) throw new KontoFehler("spaeter");
            o.Nimm(n, alt, d => w.Zuletzt(fach, d)); stand = Standort.Abdruck(n); if (echt && !schluss) f.OnlineFrisch(s, offen, neu, n, alt); }));
        AmFaden(f, () => ort().Geklappt()); lock (abdruck) abdruck[fach] = stand; }

    // Der Spielstand gehört dem Faden der Oberfläche. Beim Schließen steht der still und wartet, dann darf der Nebenfaden selbst heran, aber nie länger als gewartet wird
    static void AmFaden(Fenster f, Action a) {
        Exception schief = null; Action b = () => { try { a(); } catch (Exception x) { schief = x; } }; bool getan = false;
        if (!schluss) { var op = f.Dispatcher.BeginInvoke(b, DispatcherPriority.Background); while (!getan) { var z = op.Wait(TimeSpan.FromMilliseconds(50)); if (z == DispatcherOperationStatus.Completed) getan = true; else if (z == DispatcherOperationStatus.Aborted || schluss && op.Abort()) break; } }
        if (!getan) lock (tor) { if (!schluss || zuSpaet) throw new KontoFehler("netz"); b(); }
        if (schief is KontoFehler) throw new KontoFehler(((KontoFehler)schief).Wort, schief); if (schief is IOException || schief is UnauthorizedAccessException) throw new KontoFehler("platte", schief); if (schief != null) throw new KontoFehler("stoerung", schief); }

    // Nach dem Schließen, auf dem Faden der Oberfläche. Gewartet wird nur, wenn es wirklich etwas mitzunehmen gibt
    public static void Ende(Fenster f) {
        if (!Angemeldet) return; var uhr = System.Diagnostics.Stopwatch.StartNew(); Func<int> rest = () => (int)Math.Max(0, Schluss - uhr.ElapsedMilliseconds); Func<bool> offen = () => { string a; lock (abdruck) if (!abdruck.TryGetValue(Standort.Fach(Profile.Jetzt.Kennung), out a)) return true; try { return a != Standort.Abdruck(f.OnlineOrt(Profile.Jetzt, true).Paket()); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } };
        bool lief = Laeuft && faden != null && faden.IsAlive; if (!lief && !offen()) return; schluss = true; if (lief) faden.Join(rest());
        if (rest() > 0 && (!lief || !faden.IsAlive && offen())) { faden = new Thread(() => Abgleich(f, false)) { IsBackground = true, Name = "Abgleich" }; faden.Start(); faden.Join(rest()); } lock (tor) zuSpaet = true; }
#if PROBE
    public static void Nochmal() { schluss = zuSpaet = Laeuft = false; }
#endif
}

partial class Fenster {
    // ---------- Anfang und Ende ----------
    protected override void OnContentRendered(EventArgs e) { base.OnContentRendered(e); if (!Program.Test && !Messung.An && !Erststart.An) Online.Start(this); }
    protected override void OnClosed(EventArgs e) { base.OnClosed(e); if (!Program.Test && !Program.Abmeldung && !Erststart.An && !neuStart) Online.Ende(this); }

    // ---------- Vollbild: F11 und der Knopf oben. Esc führt auch hinaus, wenn es sonst nichts zu schließen gibt ----------
    Vollbild voll; internal void VollSetzen(bool ja) { if (voll == null) voll = new Vollbild(this); if (Program.Test) Online.IstVoll = ja; /* der Selbsttest läuft neben dem Bildschirm und bleibt da */ else { voll.Setze(ja); Online.IstVoll = voll.An; } VollbildNeu(); }
    bool VollTaste(KeyEventArgs e) {
        if (e.Key == Key.F11 && Keyboard.Modifiers == ModifierKeys.None) { e.Handled = true; if (!e.IsRepeat) VollSetzen(!Online.IstVoll); return true; }
        if (e.Key != Key.Escape || !Online.IstVoll || e.IsRepeat || Keyboard.Modifiers != ModifierKeys.None || !VollFrei) return false; e.Handled = true; VollSetzen(false); return true; }
    // Steht noch etwas offen, das Esc zuerst schließt?
    bool VollFrei { get {
        if (titel != null || anfang != null || ruhe != null || tour != null || tippt != null || decke.Visibility == System.Windows.Visibility.Visible || Suchfeld.Aktiv != null || Keyboard.FocusedElement is System.Windows.Controls.TextBox || lied != null && spieler != null) return false;
        if (tab == "Lernen" && (UebungLaeuft || dieseRolle == null || dieseSeite != "lernen") || songFeld != null && songFeld.IsVisible && songFeld.Text != "") return false;
        return tab != "Studio" || strahl == null || noten == null && effektVon == null && strahl.Alle.Count == 0 && !strahl.Haelt && !studio.Spielt && studio.Solo == null; } }
}
}
#endif
