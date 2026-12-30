// „Stimme aufnehmen“ aus Onnos Begrüßung fängt einen neuen Song an. Wird nichts daraus, liegt der alte wieder da, als wäre nichts gewesen
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Klavier {
partial class Studio {
    // Legt den Song weg. Was zurückkommt, holt ihn wieder, samt allem, was „Rückgängig“ noch kannte
    public Action Beiseite() {
        DazuEinbauen(); var t = Text(); bool ger = ohneTeile, kreis = Kreis; var d = Datei; var z = zurueck.ToList(); var v = vor.ToList(); double ab = Anfang, von = BereichVon, bis = BereichBis;
        return () => { Halt(); ProbeAus(); Lies(t, false, ger); Datei = SongDatei.Noch(d); SetzeKreis(kreis); SetzeBereich(von, bis); Anfang = ab; zurueck.Clear(); zurueck.AddRange(z); vor.Clear(); vor.AddRange(v); Geaendert = true; /* inzwischen kann der leere gesichert worden sein */ }; }
}
partial class Fenster {
    Action<bool> blattDanach; // nach der Stimme oder dem Trommeln: ist etwas Neues entstanden?
    void BlattFertig(bool neu) { var w = blattDanach; blattDanach = null; if (w != null) w(neu); }
    void StimmeNeu() {
        if (studio.Bausteine.Count == 0) { MomentZeigen(); return; } studio.Halt(); if (!SongSicher()) return; var kopie = gerettet; bool lv = LiveAn; int spur = strahl.SpurWahl; var mit = aktuell; var alt = SongHalten(); var her = studio.Beiseite(); LeeresBlatt(); MomentZeigen();
        blattDanach = neu => { if (neu) { Hinweis("ph-plus-bold", "Neuer Song. Der alte ist noch da:", cGelb, "Zurückholen", alt); return; } her(); try { if (kopie != null && File.ReadAllText(kopie, Encoding.UTF8) == studio.Text()) { StudioSichern(false); File.Delete(kopie); } } catch (IOException) { } catch (UnauthorizedAccessException) { } /* sonst läge nach jedem Abbrechen eine Abschrift mehr unter „Deine Songs“ */ if (aktuell != mit) Waehle(mit, false); SongDa(null); strahl.SpurWahl = spur < studio.Spuren.Count ? spur : -1; strahl.Passe(); StudioLinksZeigen(); if (lv && tab == "Studio") Umschalten(true); }; }

    // Der vorgewählte Klang ist nur geliehen: Wer das Studio bloß aufmacht, soll nebenan sein Instrument wiederfinden
    Instrument geliehen, vorLeihe;
    void Leihe(int n) { var vor = aktuell; SpurAufTasten(n); if (aktuell == vor) return; if (geliehen == null || vor != geliehen) vorLeihe = vor; geliehen = aktuell; }
    void LeiheZurueck() { if (geliehen != null && aktuell == geliehen) Waehle(vorLeihe, false); geliehen = vorLeihe = null; }
}
}
