// Selbsttest für den Rahmen vom Studio: Fußleiste, Feld, Teile-Leiste, Live-Blick, Türen. Bilder und Handgriffe
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Klavier {
partial class Fenster {
    // Die sechzehn Bilder der Aufteilung: Song, Song mit Feld, Live, leerer Song, je mit und ohne Tasten
    void ProbeRahmenBilder(Action<string, bool> ok, Action<string> foto) {
        Wechsle("Studio"); studio.Halt(); StudioKasten.Beispiel(studio, instrumente); studio.Vergiss(); StudioNeu(); strahl.Passe(); var u = Stopwatch.StartNew(); while (!studio.Bereit && u.ElapsedMilliseconds < 20000) Warte(20); HinweisWeg(); Warte(200);
        Action<string> zweimal = n => { foreach (var t in new[] { false, true }) { tastenWahl = t; StudioTasten(); FussPassen(); UpdateLayout(); if (strahl.IsVisible) strahl.Passe(); StudioNeu(); Warte(120); foto("plan-" + n + (t ? "-mit-tasten" : "-ohne-tasten")); } tastenWahl = false; StudioTasten(); };
        int ende = (int)Math.Ceiling(studio.Ende / 4); if (studio.SongTeile.Count < 2) { var l = new List<SongTeil>(); int a = 0, nr = 0; foreach (var x in new[] { "Intro", "Strophe", "Refrain" }) { int lang = Math.Max(2, Math.Min(ende - a, new[] { 2, 4, 2 }[nr])); l.Add(new SongTeil { Name = Spr.T(x), Farbe = nr++, Von = a, Takte = lang }); a += lang; } int schluss = a; l.Add(new SongTeil { Name = Spr.T("Strophe") + " 2", Farbe = 4, Von = a, Takte = 4 }); teileLeiste.Teile = live.Teile = () => l; teileLeiste.Schluss = live.Schluss = () => schluss; live.Fuehrt = () => l[1]; live.Bald = () => null; live.Spielt = i => i == 5 ? null : i == 2 ? l[2] : l[1]; live.Wartet = i => i == 3; live.Soll = i => l[2]; live.Fuellt = i => .6; live.Stand = i => i == 2 ? .7 : .35; live.Runde = () => .35; }
        FehltProbe = () => new Schritt { Id = "teil", Name = "" }; teileLeiste.Wahl = 1; studio.SetzeBereich(teileLeiste.Teile()[1].Start, teileLeiste.Teile()[1].Ende); StudioNeu(); zweimal("song"); var mel = studio.Bausteine.First(b => Studio.Aenderbar(b) && !b.M.Beat); strahl.Waehle(mel); NotenZeigen(mel); zweimal("song-feld"); FeldZeigen("klang", 2); tastenWahl = false; StudioTasten(); UpdateLayout(); Warte(100); foto("plan-song-klang"); FeldZu(); strahl.Waehle(null);
        Umschalten(true); live.Zeigt = true; zweimal("live"); Umschalten(false); ok("Zurück im Song", !LiveAn && strahl.Visibility == Visibility.Visible);
        FehltProbe = null; studio.Leere(); StudioNeu(); ZeigeStudio(); UpdateLayout(); zweimal("leer"); ok("Vier Türen im leeren Song", Kinder<Button>(tueren).Count() == 4); }
}
}
