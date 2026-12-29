// Seite DJ-Set: das Brett mit den Kacheln und das Pult darunter. Der Klangkern steht in Pult.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    Studio dj; Studio.Pult pult { get { return dj == null ? null : dj.P; } }
    // Haken zwischen den Bauteilen, siehe arbeit/dj-set-technik.md. Fehlt eins, bleibt sein Knopf weg
    Action djRaumKnopf, djAuftritt, djSets; Action<int> djWuerfel; Action<int, int> djEigenerKlang, djNimmDie; Func<int, bool> djDarf; Func<int, Color?> djBesitzer; Func<int, int, Color?> djSpurTier; Func<FrameworkElement> djPublikum;
    void DjAn() {
        djEigenerKlang = KlangZeigen; // PultKlang.cs
        if (dj != null) return; StudioPakete.Alle(instrumente); dj = new Studio(klang, true) { Such = StudioSuch, Metronom = false, Fehler = t => Dispatcher.BeginInvoke(new Action(() => Hinweis("ph-x-bold", t, cRot))) }; klang.Mitschnitt += dj.Hoert; dj.Los(); Closed += (s, e) => dj.Dispose(); PublikumAn(); DjSetsAn(); }
    // Studio und DJ-Set teilen sich die Kanäle: Immer nur eins ist wach
    void ZeigeDj() { DjAn(); if (studio != null) studio.Schlafe(); dj.Wache(); Zeige(new Grid()); DjNeu(); }
    void DjWeg() { if (dj == null) return; dj.Halt(); dj.ProbeAus(); dj.Schlafe(); if (studio != null) studio.Wache(); }
    void DjNeu() { }
    void DjTakt() { if (dj == null || tab != "DJ-Set") return; pult.Bild(); }
    void DjSpiel() { if (dj == null) return; if (dj.Spielt) dj.Halt(); else pult.Starte(Math.Max(0, pult.AktuelleSzene)); }
}
}
