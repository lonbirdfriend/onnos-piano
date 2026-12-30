// Konto, Board und „Problem melden“ zeigt im Browser die Seite selbst (netz/konto), als Tafel über dem Programm. Hier steht nur, wer wen ruft
using System;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace Klavier {
static class Online {
    public static bool Da, MeldenDa, Angemeldet, IstVoll; public static bool MitVollbild { get { return !App || Rechner; } }
    // In der Android- oder iOS-App (netz/spielen/huelle.js sagt es vor dem Start): kein Vollbild, kein Verweis auf andere Fassungen, kein Spendenlink. Rechner: die App auf dem Mac, mit Maus, Tasten und Vollbild. Wege: Es gibt dort einen Weg, sich anzumelden
    public static readonly bool App = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KLAVIER_HUELLE")), Rechner = Environment.GetEnvironmentVariable("KLAVIER_HUELLE") == "mac"; public static bool Wege = true;
    public static void Bluetooth() { Leinwand.B.Sag("bluetooth", ""); } public static void Rechtliches() { Leinwand.B.Sag("rechtliches", ""); }
    static void S(string was) { Leinwand.B.Sag("tafel", was); }
    public static void Board(Fenster f) { S("board"); } public static void Konto(Fenster f) { S("konto"); } public static void Melden(Fenster f) { S("melden\u0001" + f.WoGerade); }
    public static void Zeigen(Fenster f, string text, string titel) { Leinwand.B.Gib("zeigen", titel ?? "", Encoding.UTF8.GetBytes(Hinaus(f, text))); }
    public static void Teilen(Fenster f, string text, string titel, bool unberuehrt) { Leinwand.B.Gib("teilen", titel + (unberuehrt ? "\u0001" : ""), Encoding.UTF8.GetBytes(Hinaus(f, text))); }
    static string Hinaus(Fenster f, string text) { var weg = new System.Collections.Generic.List<string>(); var t = SynthWerk.Teilbar(text, weg); if (weg.Count > 0) f.Sage(Spr.F("Das kommt nicht mit: {0}", string.Join(", ", weg.ToArray()))); return t; } // was der Server noch nicht kennt
    public static void Vollbild(bool ja) { Leinwand.B.Sag("vollbild", ja ? "1" : "0"); }
    public static string Andere = "", AndereBild = "ph-desktop-bold", AndereName = "Für Windows laden", AndereSatz = "Zum Installieren, läuft auch ohne Internet";
    // online \0 Konto da \0 Melden da \0 angemeldet \0 Adresse vom Windows-Programm \0 Anmelden geht
    public static void Neu(string[] x) { Da = x[1] == "1"; MeldenDa = x[2] == "1"; Angemeldet = x[3] == "1"; Andere = App ? "" : x[4]; Wege = x.Length < 6 || x[5] == "1"; }
}
partial class Fenster {
    // Wer über einen Link kommt (Studio, ein Song vom Board), will nicht erst das Titelbild sehen. Die Begrüßung für Neue kommt dann beim nächsten Mal
    internal void Direkt(Action tu) { Dispatcher.BeginInvoke(new Action(() => { if (titel != null) { titel.Fertig = () => { }; if (titel.Geht != null) titel.Geht(); ((System.Windows.Controls.Grid)Content).Children.Remove(titel); titel = null; } tu(); }), System.Windows.Threading.DispatcherPriority.Background); }
    // Zurück-Geste der App: dasselbe wie Escape, danach die Tour, dann nach Hause. Falsch heißt: Hier ist nichts mehr offen, die App darf gehen
    internal bool Geste() {
        if (titel != null) return false; if (Kontext.Offen) { Kontext.Zu(); return true; } if (System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox) FensterFokus();
        // Im Studio nimmt Escape die Auswahl weg und gilt immer als erledigt. Ist nichts gewählt und nichts offen, geht es gleich weiter
        bool nichts = tab == "Studio" && decke.Visibility != System.Windows.Visibility.Visible && lied == null && effektVon == null && noten == null && (strahl == null || strahl.Gewaehlt == null);
        bool r = !nichts && System.Windows.Eingabe.Taste(System.Windows.Input.Key.Escape, true, false, System.Windows.Input.ModifierKeys.None); if (!nichts) System.Windows.Eingabe.Taste(System.Windows.Input.Key.Escape, false, false, System.Windows.Input.ModifierKeys.None); if (r) return true;
        if (tour != null) { TourSpaeter(); return true; } if (tab != "Instrumente") { Wechsle("Instrumente"); return true; } return false; }
    internal void OnlineNeu() { KopfPassen(); if (tab == "Studio") ZeigeStudio(); } internal void AllesDa() { bool neu = Laden.AllesDa(); Geklimper(0); if (neu) Hinweis("ph-star-fill", "Alles da: jedes Stück, jeder Hut, jedes Zimmer.", cGelb); } internal void Sage(string t) { Hinweis("ph-check-bold", t, cGruen); } internal void Warne(string t) { Hinweis("ph-x-bold", t, cGelb); } internal string WoGerade { get { return tab == "Studio" ? "studio" : tab == "Looper" ? "looper" : tab == "Instrumente" ? "instrumente" : tab == "Songs" ? "lieder" : "lernen"; } } internal string StudioText { get { return studio == null || studio.Bausteine.Count == 0 ? "" : studio.Text(); } } internal string StudioTitel { get { return studio == null ? "" : studio.Name; } } }
}
