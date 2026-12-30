// Was von Aufnahme, Behalten und Welle am Fenster hängt. Wer die Stücke an andere Stellen setzt, ändert nur hier etwas
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Klavier {
partial class Fenster {
    Spielspeicher spielspeicher;
    // Einmal, wenn das Studio zum ersten Mal aufgeht
    void AufnahmeAn() { spielspeicher = new Spielspeicher { Uhr = () => studio.UhrJetzt, Ort = () => studio.JetztOrt, Mit = () => aktuell, Taub = () => studio.NimmtAuf || studio.Dazu != null }; klang.Mitschnitt += spielspeicher.Hoert; }
}
}
