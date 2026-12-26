// Reinhören, während der Song läuft: Beats, Muster und Loops spielen an der Stelle mit, an der sie wären, wenn sie sich vom Songanfang an wiederholten.
// Sie setzen mit dem nächsten Sechzehntel ein, springen mit, wenn der Song springt oder von vorn anfängt, und laufen weiter, bis man sie noch einmal anklickt oder der Song steht
using System;
using System.Linq;

namespace Klavier {
partial class Ablauf {
    // Mitten hinein: Was gerade gehalten würde, klingt gleich mit. Sonst bliebe ein liegender Akkord bis zum nächsten stumm
    public void Mittendrin() { for (int i = 0; i < idx; i++) { var n = F[i]; if (n.Zug == 0 && n.T + n.D > Pos + .2) An(n.K, n.Ton, n.V, m + n.T + n.D - Pos, n); } }
}
partial class Studio {
    bool probeFolgt; Muster mitM; Instrument mitI; double mitBpm; public bool ProbeFolgt { get { return probeFolgt; } } public bool MitVeraltet { get { return probeFolgt && mitM.Art == "loop" && mitBpm != bpm; } } // der Loop ist noch fürs alte Tempo gestreckt
    bool MitGeht(Muster m, bool roh) { return Spielt && !roh && aufnahme == null && (!m.IstKlang || m.Art == "loop"); }
    SEr[] MitToene() { return Toene(mitM, mitI, 0, MaxLang, 0, Probekanal, -1).OrderBy(x => x.T).ToArray(); }
    void MitAn(Muster m, Instrument i) { mitM = m; mitI = i; mitBpm = bpm; var f = MitToene(); lock (schloss) { solo = null; probe.Still(); probe.Spuren = null; probe.Teile = new Teil[0]; probe.F = f; probeFolgt = probeWill = true; probeAn = false; Probe = m; } }
    void MitAus() { solo = null; probeAn = probeWill = probeFolgt = false; probe.Still(); Probe = null; } // im Schloss
    void MitSchritt(double d) { // im Schloss, der Song läuft. Kommt vor ihm dran, damit beide dieselbe Strecke gehen
        if (vorlauf > 0) return; probe.Von = lauf.Von; probe.Bis = lauf.Bis; probe.Kreis = lauf.Kreis; if (probeWill) { if (laedt != 0 || MitVeraltet || Math.Ceiling(lauf.Pos * 4 - 1e-6) / 4 >= lauf.Pos + d) return; probeWill = false; probeAn = true; probe.Stelle(lauf.Pos); if (!mitM.Beat) probe.Mittendrin(); }
        if (!probeAn) return; if (Math.Abs(probe.Pos - lauf.Pos) > 1e-6) { probe.Still(); probe.Stelle(lauf.Pos); if (!mitM.Beat) probe.Mittendrin(); } probe.Vor(d); }
}
partial class Fenster {
    // Was gerade vorgehört und nun in den Song gelegt wurde, klingt ab jetzt von dort, nicht doppelt
    void MitGelegt(Muster m) { if (studio.ProbeFolgt && studio.Probe != null && studio.Probe.Id == m.Id) studio.ProbeAus(); }
}
}
