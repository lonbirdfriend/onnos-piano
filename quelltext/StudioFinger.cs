// Das Studio mit dem Finger. Kurz tippen, wischen und lange halten heißen hier etwas anderes als mit der Maus: Eingabe.cs wartet erst ab, was es wird, und fragt dann das Feld.
// Mit der Maus und unter Windows gilt nichts davon
using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Klavier {
// Trefferflächen: mit der Maus wie angegeben, unter dem Finger mindestens so viele Pixel des Bildschirms
static class Daumen {
#if NETZ
    public static bool Da { get { return Mouse.VomFinger; } } public static bool Hat { get { return Eingabe.HatFinger; } } public static bool Rollt { get { return Eingabe.FeldRollt; } }
    public static double Mass(double maus, double pixel) { return Da ? Math.Max(maus, pixel / Laufzeit.Klein) : maus; }
#else
    public static bool Da { get { return false; } } public static bool Hat { get; set; } /* wahr, sobald jemand den Bildschirm berührt hat */ public static bool Rollt { get { return false; } } public static double Mass(double maus, double pixel) { return maus; }
#endif
}
#if NETZ
partial class Zeitstrahl : IFingerFeld {
    // Baustein, Bereich und Übersicht zieht man wie mit der Maus. Alles Leere schiebt den Song
    int IFingerFeld.Wisch(Point p, Vector weg) {
        double top = Lineal + Akkordzeile, unten = top + Spurhoehe; bool quer = Math.Abs(weg.X) > Math.Abs(weg.Y); if (p.X < Kopf) { int n = p.Y < top ? -1 : SpurBei(p.Y); return n >= 0 && quer && Zeile >= 52 && p.X < Kopf - 40 && p.X > Bildmass(Zeile) + 8 && p.Y > Y(n) + Zeile / 2 + 4 ? 1 : 0; }
        if (p.Y < Lineal) return 1; if (p.Y < top) return 2; if (p.Y > unten) return p.Y >= LeisteOben - 5 && p.Y <= LeisteOben + 20 ? 1 : 2; if (Kurven) return PunktBei(p, SpurBei(p.Y)) >= 0 ? 1 : 2; if (DehnBei(p) != null) return 1; return Bei(p) != null ? 1 : 2; }
    void IFingerFeld.Geschoben(Vector um) { if (Ueber > 0) RolleHoch(-um.Y); double vor = Ab; Ab -= um.X / Schlag; Ab = Math.Max(0, Math.Min(Rest, Ab)); if (Ab != vor) Halte(); }
    bool IFingerFeld.Spreizt(Point mitte, double f) { if (f != 1) Zoome(f, mitte.X); return true; }
    void IFingerFeld.Zurueck() { var b = gezogen; if (zug == 3 && b != null) b.Lang = langVorher; DehnAb(); strgKlick = gruppeZieht = false; gruppeT = 0; gruppeS = 0; int z = zug; Eingabe.Fange(null); if (z == 2 || z == 3 || z == DehnZug) Waehle(s.Bausteine.Contains(b) ? b : null); else if (z == 8 && Waehlt != null) Waehlt(Gewaehlt); }
}
partial class Regal : IFingerFeld {
    // Hoch und runter rollt, zur Seite holt einen Baustein heraus
    int IFingerFeld.Wisch(Point p, Vector weg) { if (p.X > ActualWidth - 11 && Max > 1) return 1; int i = Bei(p); return Math.Abs(weg.X) > Math.Abs(weg.Y) && i >= 0 && orte[i].M != null ? 1 : 2; }
    void IFingerFeld.Geschoben(Vector um) { double vor = Ab; maus = null; Ab = Ziel = Math.Max(0, Math.Min(Max, Ab - um.Y)); if (Ab != vor) { InvalidateVisual(); obenBild = null; } }
    bool IFingerFeld.Spreizt(Point mitte, double f) { return false; } void IFingerFeld.Zurueck() { Eingabe.Fange(null); }
}
partial class Kachel : IFingerFeld {
    int IFingerFeld.Wisch(Point p, Vector weg) { return Math.Abs(weg.X) > Math.Abs(weg.Y) ? KnopfBei(p) >= 0 ? 0 : 1 : 3; }
    void IFingerFeld.Geschoben(Vector um) { } bool IFingerFeld.Spreizt(Point mitte, double f) { return false; } void IFingerFeld.Zurueck() { Eingabe.Fange(null); gedrueckt = zieht = false; }
}
partial class NotenFeld : IFingerFeld {
    // Töne, Zeitleiste und Rollbalken zieht man. Trommeln malt man, solange alles ins Bild passt
    int IFingerFeld.Wisch(Point p, Vector weg) { if (B == null || Bild == null) return 0; if (Eng && p.Y > ActualHeight - Balken || p.Y < Lineal) return 1; Stelle x; bool r; if (p.X < Rand) return 2; if (Bild.Beat) return Eng || hoehen.Length * Zeile > Hoch_ + 1 ? 2 : 1; return Finde(p, out x, out r) ? 1 : 2; }
    void IFingerFeld.Geschoben(Vector um) { Ab -= um.X / Schlag; Tief -= um.Y; Halte(); }
    bool IFingerFeld.Spreizt(Point mitte, double f) { if (f != 1) { double t = Zeit(mitte.X); Schlag = Math.Max(24, Math.Min(160, Schlag * f)); Ab = t - (mitte.X - Rand) / Schlag; Halte(); } return true; }
    void IFingerFeld.Zurueck() { Eingabe.Fange(null); }
}
partial class EffektFeld : IFingerFeld {
    int IFingerFeld.Wisch(Point p, Vector weg) { return p.Y < Balken || PunktBei(p) >= 0 || Math.Abs(weg.X) > Math.Abs(weg.Y) ? 1 : 3; }
    void IFingerFeld.Geschoben(Vector um) { } bool IFingerFeld.Spreizt(Point mitte, double f) { return false; } void IFingerFeld.Zurueck() { Eingabe.Fange(null); }
}
#endif
}
