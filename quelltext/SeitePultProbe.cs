// Selbsttest für die Seite DJ-Set: bedient das Brett und das Pult mit denselben Wegen wie Maus und Finger und macht Bilder
#if PROBE
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    void ProbeDjSeite(Action<string, bool> ok, Action<string> foto) {
        Wechsle("DJ-Set"); UpdateLayout(); Warte(300); foto("dj-anfang");
    }
}
}
#endif
