// Was nebenher läuft: den Bildschirm wach halten, fehlenden Ton melden, Einstellungen von gestern wiederfinden, START und STOP dem Richtigen geben
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    // ---------- Einstellungen ----------
    // Beim Start nie lauter als vorgesehen, das erschreckt mit Kopfhörern. Und nie stumm, sonst sucht sie den Fehler am Keyboard
    static double Leise(double v, double hoechstens) { return Math.Max(.2, Math.Min(hoechstens, v)); }
    static int MerkNr(Instrument i) { return (int)(Laden.Streu(i.Name) & 0x7fffffff); } // hängt nur am Namen, die Liste darf sich ändern
    void EinstellungenLaden() {
        if (Stand.Hole("einst:gemerkt") == 0) return; laut.Value = Leise(Stand.Hole("einst:laut") / 100.0, .85); beatLaut = Leise(Stand.Hole("einst:beatlaut") / 100.0, 1.2);
        tasten.Namen = Stand.Hole("einst:namen") == 1; loop.TaktHilfe = Stand.Hole("einst:takthilfe") == 1; int nr = Stand.Hole("einst:instrument"); aktuell = instrumente.FirstOrDefault(i => MerkNr(i) == nr) ?? instrumente[0]; }
    // Ein Lied leiht sich manchmal ein anderes Instrument, gemerkt wird ihres
    void EinstellungenMerken() {
        Stand.Setze("einst:laut", (int)Math.Round(laut.Value * 100)); Stand.Setze("einst:beatlaut", (int)Math.Round(beatLaut * 100)); Stand.Setze("einst:namen", tasten.Namen ? 1 : 0); Stand.Setze("einst:takthilfe", loop.TaktHilfe ? 1 : 0);
        Stand.Setze("einst:instrument", MerkNr(vorLied != null && aktuell == fuerLied ? vorLied : aktuell)); Stand.Setze("einst:gemerkt", 1); }

    // ---------- Bildschirm wach halten ----------
    // Für Windows ist das MIDI-Keyboard keine Eingabe: Beim Üben ginge sonst mitten im Lied der Bildschirm aus
#if NETZ
    bool wachGesagt; uint SetThreadExecutionState(uint was) { return 1; }
#else
    [DllImport("kernel32")] static extern uint SetThreadExecutionState(uint was);
#endif
    bool WachBleiben { get {
        double still = Jetzt - wachZeit; if (WindowState == WindowState.Minimized) return false; if (still < 300) return true;
        if (ruhe != null) return Jetzt - ruheAuf < 1800; // der Spaziergang soll zu sehen sein, aber nicht die ganze Nacht leuchten
        return still < 1800 && (laeuft && modus != "ueben" || automat != null && automat.Zustand == "spiel" && !automat.Steht || loop.Spielt || DjLaeuft || studio != null && studio.Spielt); } }
    // Ohne „dauerhaft“ stellt der Aufruf nur Windows' Leerlaufuhr zurück. Danach gelten die eingestellten Zeiten von selbst wieder
#if NETZ
    bool Wachhalten() { bool w = WachBleiben; if (w != wachGesagt) { wachGesagt = w; System.Windows.Media.Leinwand.B.Sag("wach", w ? "1" : "0"); } return w; }
#else
    bool Wachhalten() { return WachBleiben && SetThreadExecutionState(0x1 | 0x2) != 0; }
#endif

    // ---------- START und STOP am Keyboard ----------
    // true: Etwas steht vor der Seite, dahinter soll nichts anlaufen. Nur anhalten darf STOP auch von hier, was gerade zu hören ist
    bool Davor(bool start) {
        if (anfang != null) return true;
        if (titel == null && automat == null && (decke.Visibility != Visibility.Visible || auswertung != null)) return false;
        if (!start) return !(loop.NimmtAuf || loop.Spielt || loop.Beat != null || laeuft || dj != null && dj.Spielt || studio != null && studio.Spielt);
        if (titel != null) titel.Los(); else if (automat != null) automat.Knopf(); return true; }

    // ---------- Kein Lautsprecher ----------
    // Beim ersten Mal sofort, danach höchstens alle halbe Minute, und nur, wenn gerade jemand spielt oder klickt
    double tonGesagt = -1e9, wachZeit; void TonPruefen() {
        if (klang.HatAusgang || titel != null || anfang != null || ruhe != null || Jetzt - tonGesagt < 30 || wachZeit < tonGesagt) return;
        tonGesagt = Jetzt; Hinweis("ph-speaker-slash-fill", "Kein Lautsprecher gefunden. Sobald einer da ist, geht es los.", cGelb);
    }
}
}
