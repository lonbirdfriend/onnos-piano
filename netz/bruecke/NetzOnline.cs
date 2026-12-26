// Konto, Board und „Problem melden“ zeigt im Browser die Seite selbst (netz/konto), als Tafel über dem Programm. Hier steht nur, wer wen ruft
using System;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace Klavier {
static class Online {
    public static bool Da, MeldenDa, Angemeldet, IstVoll; public static bool MitVollbild { get { return true; } }
    static void S(string was) { Leinwand.B.Sag("tafel", was); }
    public static void Board(Fenster f) { S("board"); } public static void Konto(Fenster f) { S("konto"); } public static void Melden(Fenster f) { S("melden\u0001" + f.WoGerade); }
    public static void Zeigen(Fenster f, string text, string titel) { Leinwand.B.Gib("zeigen", titel ?? "", Encoding.UTF8.GetBytes(text)); }
    public static void Vollbild(bool ja) { Leinwand.B.Sag("vollbild", ja ? "1" : "0"); }
    public static string Andere = "", AndereBild = "ph-desktop-bold", AndereName = "Für Windows laden", AndereSatz = "Zum Installieren, läuft auch ohne Internet";
    // online \0 Konto da \0 Melden da \0 angemeldet \0 Adresse vom Windows-Programm
    public static void Neu(string[] x) { Da = x[1] == "1"; MeldenDa = x[2] == "1"; Angemeldet = x[3] == "1"; Andere = x[4]; }
}
partial class Fenster {
    // Wer über einen Link kommt (Studio, ein Song vom Board), will nicht erst das Titelbild sehen. Die Begrüßung für Neue kommt dann beim nächsten Mal
    internal void Direkt(Action tu) { Dispatcher.BeginInvoke(new Action(() => { if (titel != null) { titel.Fertig = () => { }; if (titel.Geht != null) titel.Geht(); ((System.Windows.Controls.Grid)Content).Children.Remove(titel); titel = null; } tu(); }), System.Windows.Threading.DispatcherPriority.Background); }
    internal void OnlineNeu() { if (tab == "Studio") ZeigeStudio(); } internal void Sage(string t) { Hinweis("ph-check-bold", t, cGruen); } internal void Warne(string t) { Hinweis("ph-x-bold", t, cGelb); } internal string WoGerade { get { return tab == "Studio" ? "studio" : tab == "Looper" ? "looper" : tab == "Instrumente" ? "instrumente" : tab == "Songs" ? "lieder" : "lernen"; } } internal string StudioText { get { return studio == null || studio.Bausteine.Count == 0 ? "" : studio.Text(); } } internal string StudioTitel { get { return studio == null ? "" : studio.Name; } } }
}
