// Selbsttest: eigene MIDI-Datei öffnen, und Bilder vom Notenblatt an fünf Stücken verschiedener Schwierigkeit
using System;
using System.IO;
using System.Linq;
using System.Windows;

namespace Klavier {
partial class Fenster {
#if PROBE
    void ProbeErwachsen(Action<string, bool> ok, Action<string> foto) {
        songOrdner = null; songSuche = ""; songDort = null; Wechsle("Songs"); if (lied != null) SpielerZu(); UpdateLayout(); foto("songs-oben");
        var temp = Path.Combine(Path.GetTempPath(), "klavier-holen-" + System.Diagnostics.Process.GetCurrentProcess().Id); Directory.CreateDirectory(temp); var ordner = "Lieder/Eigene Songs"; Func<int> zahl = () => Directory.Exists(ordner) ? Directory.GetFiles(ordner, "Probe Fund*").Length : 0; Func<string, string> finde = n => Directory.GetFiles("Lieder", n, SearchOption.AllDirectories).First(); Action weg = () => { if (Directory.Exists(ordner)) foreach (var f in Directory.GetFiles(ordner, "Probe Fund*")) File.Delete(f); };
        try {
            weg(); var a = Path.Combine(temp, "Probe Fund.midi"); File.Copy(finde("Alle meine Entchen.mid"), a, true); LiederHolen(new[] { a }); ok("Eigene MIDI-Datei geht gleich auf und liegt bei den eigenen Songs", lied != null && lied.Noten.Count > 10 && File.Exists(ordner + "/Probe Fund.mid")); SpielerZu(); LiederHolen(new[] { a }); ok("Dieselbe Datei kommt nicht doppelt", zahl() == 1 && lied != null); SpielerZu(); UpdateLayout(); foto("songs-eigen"); ok("Danach steht sie sichtbar in der Liste", songKarten.Any(x => x.Key.StartsWith("Eigene Songs|") && x.Key.EndsWith("Probe Fund.mid") && dieseRolle.IsAncestorOf(x.Value) && LageIn(dieseRolle, x.Value) < dieseRolle.ViewportHeight));
            var b = Path.Combine(temp, "Probe Fund 7.mid"); File.WriteAllText(b, "kein Lied"); LiederHolen(new[] { b }); ok("Kaputte Datei bleibt draußen und wird erklärt", lied == null && zahl() == 1); File.Copy(finde("Bruder Jakob*.mid"), Path.Combine(temp, "Probe Fund.mid"), true); LiederHolen(new[] { a, Path.Combine(temp, "Probe Fund.mid"), b }); ok("Mehrere auf einmal, gleicher Name überschreibt nichts", zahl() == 2 && lied == null); foto("songs-mehrere");
        } finally { weg(); Directory.Delete(temp, true); songDort = null; ZeigeSongs(); }
        modus = "ueben"; hand = "b"; int nr = 0; foreach (var n in new[] { "Alle meine Entchen", "Habanera (Carmen)", "Beethoven - Für Elise", "Chopin - Nocturne Es-Dur op. 9 Nr. 2", "The Entertainer (leichter gesetzt)" }) { nr++; Oeffne(finde(n + ".mid")); UpdateLayout(); foto("noten-" + nr); int mitte = lied.Takte.Count / 3; Springe(lied.Zeit(lied.Takte[mitte].B) + .01); UpdateLayout(); foto("noten-" + nr + "-weiter"); SpielerZu(); } hand = "r"; ok("Fünf Notenblätter", nr == 5);
        foreach (var x in new[] { "puls:1", "pausen:1", "x-keller:2", "k-bluesfrage:1" }) { var t = x.Split(':'); var l = lektionen.First(y => y.Id == t[0]); Beginne(l); this.nr = Math.Min(l.S.Length - 1, int.Parse(t[1])); SchrittStart(); UpdateLayout(); foto("lektion-" + t[0]); Stopp(); } Wechsle("Lernen"); Stopp(); ZeigeLektionen(); UpdateLayout(); foto("lernweg-oben");
    }
#endif
}
}
