// Räume am DJ-Set: ein anderes Set für alle, der Mitschnitt, und die anderen im Publikum
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    string raumDatei, raumSchnitt; // die Datei des eigenen Sets, solange der Raum offen ist, und ein Mitschnitt, der ins Studio soll
    // Wahr: Hier bin ich zu Gast. Welches Set aufliegt, entscheidet, wer die Tür hat
    bool RaumGast() { if (!ImRaum || !raumSet || raum.BinWirt) return false; var w = raum.Wer(raum.Wirt); Hinweis("st-person", w == null || w.Tier < 0 ? "Im Raum bleibt ihr bei diesem Set." : Spr.F("{0} sucht hier das Set aus.", Tiere.Der(w.Tier)), cGelb); return true; }
    // Ein anderes Set auflegen, solange ein Raum offen ist: nur der Gastgeber, und nie ungefragt. text: null = leeres Brett. Wahr: Der Raum kümmert sich darum
    bool RaumTausch(Func<string> text, string name = null) {
        if (!ImRaum) return false; if (decke.Visibility == Visibility.Visible) DeckeZu(); if (!raumSet) return RaumHindert(); if (RaumGast()) return true; if (djBuehne) { DjFest(); return true; }
        if (raum.Anzahl < 2) { RaumTauscht(text, name); return true; } var ja = Ui.Knopf("ph-check-bold", "Ja, für alle", () => { DeckeZu(); RaumTauscht(text, name); }, true); var nein = Ui.Knopf("Lieber nicht", DeckeZu); foreach (var b in new[] { ja, nein }) { b.MinHeight = 48; b.FontSize = 16; b.Padding = new Thickness(20, 0, 22, 0); } ja.Margin = new Thickness(0, 0, 10, 0);
        Decke(Ui.Spalte(Ui.Rand(Ui.Fett("Ein anderes Set für alle?", 26), 0, 0, 44, 6), Ui.Rand(Ui.Text("Dann liegt bei allen etwas anderes auf dem Brett, auch auf den Spuren der anderen.", 16, F.Text2), 0, 0, 0, 18), Ui.Reihe(ja, nein)), 520); return true; }
    void RaumTauscht(Func<string> text, string name) {
        if (!ImRaum || !raum.BinWirt) return; double bpm; var alt = dj.Name; try { var t = text(); var n = new Studio(klang, true) { OhneUhr = true, Such = StudioSuch }; n.Schlafe(); try { if (t == null) n.Leere(); else { n.Lies(t, true); RaumGabe.Fuelle(raum, n, instrumente); } bpm = n.Bpm; if (!raum.Tausche(n.Text())) return; } finally { n.Dispose(); } if (t != null && Math.Abs(bpm - dj.Bpm) > .01) pult.Griff("tempo", bpm); } catch (Exception e) { Hinweis("ph-x-bold", Spr.F("Das Set ließ sich nicht öffnen. {0}", e.Message), cRot); return; }
        djDatei = null; djUnberuehrt = null; dj.Name = name ?? ""; DjGewechselt(); int r = Enumerable.Range(0, Studio.Pult.Reihen).Where(pult.HatWas).DefaultIfEmpty(-1).First(); if (r >= 0) pult.Starte(r); Hinweis("ph-check-bold", r < 0 ? "Das Brett ist leer, bei allen." : "Das neue Set liegt bei allen auf.", cGruen, "Zurückholen", () => { dj.Name = alt; DjZurueck(false); }); }
    // Ins Studio geht es aus dem Raum nicht. Der Mitschnitt wartet, bis man gegangen ist
    bool RaumSchnitt(string text) { if (!ImRaum) return false; raumSchnitt = text; Hinweis("ph-record-fill", "Dein Mitschnitt wartet auf dich, bis du den Raum verlässt.", cGruen); return true; }
    void RaumSchnittDa() { var t = raumSchnitt; raumSchnitt = null; if (t != null) Hinweis("ph-record-fill", "Dein Mitschnitt aus dem Raum ist noch da.", cGruen, "Im Studio weiterbauen", () => DjInsStudio(t)); }

    // Was jemand gerade aufgenommen hat, lässt sich auch später noch in Noten verwandeln, solange er im Raum ist
    Fang raumFund; bool RaumFundDa(int spur, int reihe) { return raumFund != null && raumFund.U != null && raumFund.U.W != null && !raumFund.Taste && raumFund.Spur == spur && raumFund.Reihe == reihe && pult.Kachel(spur, reihe) != null && Stuecke.Herkunft(pult.Kachel(spur, reihe).M.Id) == "k-" + raumFund.U.Name; }
    void RaumMachMusik(int spur, int reihe) { if (!RaumFundDa(spur, reihe)) return; var u = raumFund.U; KlangZeigen(spur, reihe); if (fang == null) return; fang.U = u; u.Musik = true; u.Vorher = false; u.AlsMelodie = u.W.IstMelodie; KlangMusikLege(true); KlangStufe("musik"); }

    // Die anderen tanzen im Publikum mit, jeder in seiner Farbe. Frosch, Fuchs, Eule, Katze und Bär gibt es dort nicht, sie haben ein festes Ebenbild
    static readonly string[] raumTaenzer = { "krabbe", "robbe", "ente", "igel", "moewe", "kuh", "hase", "schaf" }; readonly Dictionary<int, int> raumTanzen = new Dictionary<int, int>();
    void RaumTanzt(List<Mitglied> da) {
        if (publikum == null) return; if (da == null || !raumSet) { if (raumTanzen.Count > 0) publikum.GaesteWeg(); raumTanzen.Clear(); return; } foreach (int nr in raumTanzen.Keys.Where(k => da.All(m => m.Nr != k)).ToList()) { publikum.GastWeg(nr); raumTanzen.Remove(nr); }
        foreach (var m in da) { int t; if (m.Nr == raum.Ich || m.Tier < 0 || !m.Drin || raumTanzen.TryGetValue(m.Nr, out t) && t == m.Tier && publikum.HatGast(m.Nr)) continue; publikum.Gast(m.Nr, raumTaenzer[m.Tier], Tiere.Farbe(m.Tier)); raumTanzen[m.Nr] = m.Tier; } }
}
}
