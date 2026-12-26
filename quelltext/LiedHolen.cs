// Eine eigene MIDI-Datei öffnen: mit dem Knopf oben auf der Seite Songs oder hineingezogen. Sie wird nach „Eigene Songs“ kopiert und geht gleich auf
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
partial class Fenster {
    static readonly string[] midiEndungen = { ".mid", ".midi", ".kar" };
    Button LiedHolenKnopf() { var k = Ui.Knopf("ph-folder-open-bold", "MIDI-Datei öffnen", () => { var d = new Microsoft.Win32.OpenFileDialog { Filter = Spr.T("MIDI-Dateien") + "|*.mid;*.midi;*.kar", Title = Spr.T("Welche Lieder?"), Multiselect = true }; Dateidialog.Frag(d, this, LiederHolen); }); k.FontSize = 14; k.Padding = new Thickness(13, 7, 13, 7); k.Margin = new Thickness(0, 0, 7, 7); k.ToolTip = Ui.Text("Ein eigenes Lied als MIDI-Datei. Du kannst sie auch einfach auf diese Seite ziehen.", 13, F.Dunkel); return k; }
    void LiederFallen(Panel g) {
        g.Background = Brushes.Transparent; g.AllowDrop = true; DragEventHandler ueber = (s, e) => { e.Handled = true; e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) && decke.Visibility != Visibility.Visible ? DragDropEffects.Copy : DragDropEffects.None; }; g.DragEnter += ueber; g.DragOver += ueber;
        g.Drop += (s, e) => { e.Handled = true; var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null || f.Length == 0 || decke.Visibility == Visibility.Visible) return; Activate(); LiederHolen(f); }; }
    // Erst lesen, dann kopieren: Was sich nicht öffnen lässt, kommt gar nicht erst in die Liste. Was schon da ist, wird nicht doppelt
    void LiederHolen(string[] was) {
        var ordner = Klavier.Fest.Lieder; var da = new List<string>(); string klage = null;
        foreach (var f in was) try {
            var endung = Path.GetExtension(f).ToLowerInvariant(); if (!midiEndungen.Contains(endung)) throw new Exception(Spr.T("Das ist keine MIDI-Datei.")); Lied.Lade(f); if (new[] { Path.GetFullPath("Lieder"), ordner }.Any(o => Path.GetFullPath(f).StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))) { da.Add(Path.GetFullPath(f)); continue; }
            var b = File.ReadAllBytes(f); Directory.CreateDirectory(ordner); var ziel = Directory.GetFiles(ordner).FirstOrDefault(x => new FileInfo(x).Length == b.Length && File.ReadAllBytes(x).SequenceEqual(b)); if (ziel == null) { ziel = Ablage.Frei(ordner, Path.GetFileNameWithoutExtension(f), endung == ".kar" ? ".kar" : ".mid"); Ablage.Versuche(() => File.WriteAllBytes(ziel, b)); } da.Add(ziel);
        } catch (Exception e) { klage = e.Message; }
        if (da.Count == 0) { Hinweis("ph-x-bold", Spr.F("Das Lied lässt sich nicht öffnen. {0}", klage), F.C("#FF5D6C")); return; }
        songOrdner = null; songSuche = ""; songBlock = "Eigene Songs"; songLage = double.NaN; songDort = da[0]; if (da.Count == 1 && was.Length == 1) { Oeffne(da[0]); return; }
        ZeigeSongs(); int nicht = was.Length - da.Count; Hinweis("ph-music-notes-fill", nicht > 0 ? Spr.F("{0} von {1} Dateien sind da. Der Rest waren keine lesbaren MIDI-Dateien.", da.Count, was.Length) : Spr.F("{0} Lieder sind da, unten bei „Eigene Songs“.", da.Count), F.C("#FFC857")); }
}
}
