// Lässt sich der Spielstand nicht schreiben (Platte voll, Datei gesperrt oder schreibgeschützt), sagt das Programm es, statt den Fortschritt still zu verlieren
using System;
using System.Windows;

namespace Klavier {
partial class Fenster {
    // Läuft alle halbe Sekunde mit. Kurzes Klemmen, etwa durch einen Virenwächter, stört niemanden. Danach kommt der Hinweis alle fünf Minuten
    int klemmt; void StandWache(bool gesperrt, int fehlt) {
        klemmt = gesperrt || fehlt >= 6 ? klemmt + 1 : 0; if (klemmt % 600 != 5) return;
        Hinweis("ph-floppy-disk-bold", gesperrt ? Spr.F("An deinen Spielstand komme ich nicht heran, ein anderes Programm hält ihn fest. Mach {0} zu und gleich wieder auf, sonst wird nichts gesichert.", Person.Programm) : Spr.T("Dein Spielstand lässt sich gerade nicht sichern. Ist die Festplatte voll? Ich versuche es weiter."), cRot); }
    // Beim Schließen ist die letzte Gelegenheit. Fährt Windows herunter, wird nicht gefragt, das hielte nur auf
    void StandZuletzt() {
        if (Program.Test || Program.Abmeldung || Erststart.An || rechnet && !trotzdemZu) return; Stand.Sichern();
        while (!Stand.Gesichert && MessageBox.Show(this, Spr.T("Dein Spielstand ließ sich nicht sichern. Ist die Festplatte voll? Sonst fehlt beim nächsten Mal, was du zuletzt geschafft hast.\n\nNoch einmal versuchen?"), Person.Programm, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) Stand.Sichern(); }
}
}
