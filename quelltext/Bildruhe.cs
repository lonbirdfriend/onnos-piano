// Bewegt sich nichts, braucht auch niemand sechzig Bilder in der Sekunde. Dann meldet sich das Programm vom Bildtakt ab, und Windows zeichnet gar nicht mehr. Zehnmal in der Sekunde sieht ein kleiner Wecker nach dem Rechten.
// Jede Eingabe und alles, was sich bewegen will, holt den vollen Takt sofort zurück. Töne hängen nie daran, die spielen eigene Fäden
using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class Fenster {
    bool bildVoll = true, bildFrisch, bildProbe; DispatcherTimer bildWecker; double bildLetzt; EventHandler bildFolge; // bildProbe: Der Selbsttest läuft sonst immer mit vollem Takt
    void BildBeginn() { bildFolge = (s, e) => JedesBild(((RenderingEventArgs)e).RenderingTime); CompositionTarget.Rendering += bildFolge; bildWecker = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(100) }; bildWecker.Tick += (s, e) => { double j = Jetzt; bildDauer = Math.Min(.2, j - bildLetzt); bildLetzt = j; AlleTakte(); if (!BildRuht) BildTakten(true); }; StateChanged += (s, e) => { if (WindowState != WindowState.Minimized) BildTakten(true); }; Closed += (s, e) => { bildWecker.Stop(); CompositionTarget.Rendering -= bildFolge; }; }
    void JedesBild(TimeSpan zeit) { Grafik.Bild(zeit, Jetzt, (IsActive || Messung.An) && WindowState != WindowState.Minimized); if (!Dran(zeit)) return; if (bildFrisch) { bildFrisch = false; bildDauer = .016; } AlleTakte(); if (BildRuht) BildTakten(false); }
    void AlleTakte() { Bildtakt(); LoopTakt(); StudioTakt(); DjTakt(); PublikumTakt(); OnnoTakt(); }
    void BildTakten(bool voll) { if (voll == bildVoll || bildWecker == null) return; bildVoll = voll; if (voll) { bildWecker.Stop(); bildFrisch = true; CompositionTarget.Rendering += bildFolge; } else { bildLetzt = Jetzt; CompositionTarget.Rendering -= bildFolge; bildWecker.Start(); } }
    bool BildRuht { get {
        if (Program.Test && !bildProbe || onno == null || laeuft || mikro != null || titel != null || anfang != null || onno.Spricht || stube != null && stube.Spricht || automat != null || ruhe != null || PublikumWach) return false; if (WindowState == WindowState.Minimized) return true; // was niemand sieht, muss nicht flüssig sein
        return Jetzt - eingabeZeit > 2 && onno.V.Versteckt && stube == null && tour == null && sterneLauf == null && decke.Visibility != Visibility.Visible && !(raumBild != null && tab == "Instrumente" && raumBild.IsVisible) && Mouse.LeftButton == MouseButtonState.Released && RuheFrei && !(Grafik.Misst && IsActive); } }
}
}
