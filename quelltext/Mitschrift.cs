// Ein mitgeschriebenes Set wird sofort ein Song unter „Deine Songs“, egal, wie die Mitschrift aufhört: getippt, voll, angehalten, anderer Reiter, Seite oder Programm zu
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;

namespace Klavier {
partial class Fenster {
    class Mitschrift { public string Text, Da, Name; public SongDatei Datei; public string Pfad { get { return Datei == null ? null : Datei.Pfad; } } } // Da: was davon schon in der Datei steht
    Mitschrift mitschrift; /* die laufende, sobald sie einmal zwischendurch gesichert ist */ readonly List<Mitschrift> mitOffen = new List<Mitschrift>(); double mitWieder; // mitOffen: fertig, aber die Platte wollte nicht

    // Ein Set von einem Set heißt nicht „X (live), 3.5. (live)“
    string MitschriftName() { var n = studio.Name == "" ? "" : EigeneKlaenge.Sauber(Regex.Replace(SongDateiname, @" \(live\)(, .*)?$", "")); return (n == "" ? Spr.T("Live gespielt") : Spr.F("{0} (live)", n)) + ", " + Datumsname(DateTime.Now); }
    bool MitschriftAblegen(Mitschrift m) {
        if (OhneSongs) return true; try { var d = SongDatei.Noch(m.Datei); if (d != null && m.Da == m.Text) return true; if (d != null) d.Schreib(m.Text); else { Directory.CreateDirectory(SongOrdner); var f = FreierName(m.Name, ".song", null); SchreibSong(f, m.Text); m.Datei = SongDatei.Zu(f); } m.Da = m.Text; return true; } catch (Exception) { return false; } }

    // spaeter: Gleich räumt noch jemand die Hinweise weg, darum erst danach reden
    void MitschriftEnde(bool spaeter = false) {
        var v = studio.Live; if (!v.Schreibt) return; bool voll = v.Voll; var m = mitschrift ?? new Mitschrift { Name = MitschriftName() }; mitschrift = null; m.Text = v.SchreibFertig(); LiveStand(); Action sag; var fehlt = v.TastenFehlen ? " " + Spr.T("Ein Teil von deinem Tastenspiel fehlt darin, es war keine Spur mehr frei.") : "";
        if (m.Text == null) { if (spaeter) return; sag = () => Hinweis("st-stift", "Da war nichts zu hören. Es wurde nichts geschrieben.", cGelb); }
        else if (MitschriftAblegen(m)) sag = () => MitschriftDa(m, (voll ? Spr.F("Mehr als {0} Takte passen nicht in einen Song. Dein Set liegt jetzt unter „Deine Songs“.", Studio.MaxTakte) : Spr.T("Dein Set ist jetzt ein Song. Er liegt unter „Deine Songs“.")) + fehlt);
        else { mitOffen.Add(m); mitWieder = Jetzt + 20; sag = MitschriftKlemmt; }
        if (spaeter) Dispatcher.BeginInvoke(sag); else sag(); }
    void MitschriftDa(Mitschrift m, string satz) { Hinweis("ph-check-bold", satz, cGruen, "Aufmachen", () => MitschriftAuf(m)); }
    void MitschriftKlemmt() { Hinweis("ph-floppy-disk-bold", "Dein Set lässt sich nicht sichern. Alles voll? Ich merk es mir solange.", cRot, "Noch einmal", () => { if (!MitschriftNachholen()) MitschriftKlemmt(); }); }
    bool MitschriftNachholen() { Mitschrift da = null; foreach (var m in mitOffen.ToArray()) if (MitschriftAblegen(m)) { mitOffen.Remove(m); da = m; } if (da != null) MitschriftDa(da, Spr.T("Jetzt hat es geklappt. Dein Set liegt unter „Deine Songs“.")); return mitOffen.Count == 0; }
    void MitschriftAuf(Mitschrift m) {
        studio.Halt(); if (tab != "Studio") Wechsle("Studio"); if (m.Pfad != null && File.Exists(m.Pfad)) { if (!StudioLade(m.Pfad)) return; } else { if (!SongSicher()) return; studio.Merke(); studio.Lies(m.Text); studioDatei = null; SongDa(null); }
        studio.Live.An = false; LiveSicht(false); strahl.Passe(); }

    // Jedes Bild: Voll, angehalten oder zurück im Song heißt fertig
    void MitschriftTakt() {
        if (mitOffen.Count > 0 && Jetzt > mitWieder) { mitWieder = Jetzt + 20; MitschriftNachholen(); }
        var v = studio.Live; if (v.Schreibt && v.Geschrieben > 0 && (v.Voll || !studio.Spielt || !v.An && !v.Endet)) MitschriftEnde(); }
    // Seite versteckt, Programm zu: Der Stand bis hier kommt in die Datei, die Mitschrift läuft weiter, falls doch noch jemand spielt
    bool MitschriftSichern() {
        foreach (var x in mitOffen.ToArray()) if (MitschriftAblegen(x)) mitOffen.Remove(x); var v = studio.Live; var t = v.Schreibt && v.Geschrieben > 0 ? v.SchreibBisher() : null; if (t == null) return mitOffen.Count == 0;
        if (mitschrift == null) mitschrift = new Mitschrift { Name = MitschriftName() }; mitschrift.Text = t; return MitschriftAblegen(mitschrift) && mitOffen.Count == 0; }
    void MitschriftZuletzt() { if (studio != null) while (!MitschriftSichern() && MessageBox.Show(this, Spr.T("Dein mitgeschriebenes Set ließ sich nicht sichern. Ist die Festplatte voll? Sonst ist es beim nächsten Mal weg.\n\nNoch einmal versuchen?"), Person.Programm, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) { } }
}
}
