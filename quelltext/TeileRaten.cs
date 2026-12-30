// Ein geöffneter Song ohne Teile zeigt gleich, was in ihm steckt. Geraten ist nicht geändert: Bis jemand etwas anfasst, steht davon nichts im Songtext
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Klavier {
partial class Studio {
    string geraten; bool ohneTeile; // geraten: der Song und seine Teile, wie sie beim Raten waren. ohneTeile: Der letzte Text() hat sie weggelassen
    public bool TeileGeraten { get { if (geraten == null) return false; Text(); return ohneTeile; } }
    // Läuft im Schloss, vor Neu(). Kurze und gleichförmige Songs bleiben ein Teil
    void Raten() {
        if (teileEigen || Bausteine.Count == 0 || Ende <= 8 * Takt) return; var l = TeileVorschlag(); if (l.Select(t => t.Name).Distinct().Count() < 2) return;
        songteile.Clear(); songteile.AddRange(l); schlussNr = l.Count; teileEigen = true; geraten = ""; geraten = Abdruck(Text()); }
    // Ohne die erste Zeile: Name und Tempo haben mit den Teilen nichts zu tun, und beim Öffnen bekommt der Song den Namen der Datei
    string Abdruck(string rumpf) { var r = new StringBuilder(rumpf.Substring(rumpf.IndexOf('\n') + 1)); foreach (var t in songteile) r.Append(t.Takte).Append('|').Append(t.Farbe).Append('|').Append(t.Name).Append('\n'); return r.Append(schlussNr).ToString(); }
    bool NurGeraten(StringBuilder rumpf) { return ohneTeile = geraten != null && weiter.Count == 0 && fest.Count == 0 && (geraten == "" || Abdruck(rumpf.ToString()) == geraten); }
}
}
