// Selbsttest: was man auf den ersten Blick sieht. Symbole, Sätze, Namen auf Karten, Knöpfe, Fingerzahlen
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
partial class Fenster {
    void ProbeAnsicht(Action<string, bool> ok, Action<string> foto) {
        DeckeZu(); double b0 = Width, h0 = Height; Func<List<string>, string> zeig = l => l.Count == 0 ? "" : ": " + string.Join(", ", l.Take(6).ToArray());
        // Verrutschte Teile ragen aus dem Kasten des Symbols
        var namen = File.ReadAllLines("daten/symbole.txt", Encoding.UTF8).Where(z => z.IndexOf('|') > 0).Select(z => z.Substring(0, z.IndexOf('|'))).ToList(); var schief = namen.Where(n => { var r = F.Form(n).Bounds; double k = n.StartsWith("ph-") ? 256 : 512; return r.Left < -3 || r.Top < -3 || r.Right > k + 3 || r.Bottom > k + 3 || Math.Max(r.Width, r.Height) < k * .2; }).ToList(); ok(namen.Count + " Symbole liegen in ihrem Kasten" + zeig(schief), namen.Count > 100 && schief.Count == 0);
        Wechsle("Lernen"); schief.Clear(); foreach (var k in Kurse) { ZeigeKurs(k); UpdateLayout(); schief.AddRange(Alles<TextBlock>(inhalt).Select(x => x.Text).Where(x => x.Contains("?.") || x.Contains("!.") || x.Contains(".."))); } ok("Trainieren: kein doppeltes Satzzeichen" + zeig(schief), schief.Count == 0); foto("ansicht-trainieren"); ZeigeLektionen();
        // Titel: Gedankenstrich statt Bindestrich, auch hinter dem Komponisten
        var lieder = Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories); schief = lieder.Select(f => Titelteile(f)[1]).Concat(lieder.Select(f => LiedMenue(new LiedGriff { Datei = f })[0].Text)).Where(x => x.Contains(" - ")).ToList(); ok("Liedtitel in Liste und Menü ohne Bindestrich dazwischen" + zeig(schief), schief.Count == 0);
        // Überall dasselbe Zeichen für Favoriten
        var ding = Ding.Alle.First(x => !x.IstMoebel); var st = new Stapel { D = ding, Jetzt = new Stueck { D = ding }, ImLaden = true, HerzDrehen = () => { } }; st.Farben.Add(st.Jetzt); ok("Favoriten im Rechtsklickmenü mit Herz wie auf den Karten", LiedMenue(new LiedGriff { Datei = lieder[0] }).Concat(SachenMenue(st)).Where(x => (Spr.De(x.Text) ?? "").Contains("Favorit")).Select(x => x.Symbol).SequenceEqual(new[] { "st-herz", "st-herz" }) && !F.Form("st-herz").IsEmpty());
        // Das längste Wort eines Namens passt auf die schmalste Karte, sonst bricht es mitten im Wort um
        schief = Ding.Alle.Where(x => x.Name.Split(' ').SelectMany(w => w.Split('-')).Any(w => { var t = Ui.Fett(w, 10); t.TextWrapping = TextWrapping.NoWrap; t.Measure(new Size(2000, 2000)); return t.DesiredSize.Width > 97; })).Select(x => x.Name).ToList(); ok("Kein Name bricht auf der Karte mitten im Wort um" + zeig(schief), schief.Count == 0);
        ProbeFingerzahlen(ok);
        // Der Knopf im Automaten deckt, was dahinter steht. Nur seine Schrift pulsiert
        foreach (var s in new Kleinspiel[] { new SpielKrabben(), new SpielHuhn() }) { var a = new Bildschirm { Width = 1000, Height = 560 }; s.Klinge = (p, t, v, l, n) => { }; a.Waehle(s); int durch = 0; var schrift = new HashSet<int>(); for (int i = 0; i < 12; i++) { a.Takt(.13); a.InvalidateVisual(); a.Measure(new Size(1000, 560)); a.Arrange(new Rect(0, 0, 1000, 560)); a.UpdateLayout(); var r = new RenderTargetBitmap(1000, 560, 96, 96, PixelFormats.Pbgra32); r.Render(a); var pix = new byte[1000 * 560 * 4]; r.CopyPixels(pix, 4000, 0); Func<int, int, int> farbe = (x, y) => pix[(y * 1000 + x) * 4] << 16 | pix[(y * 1000 + x) * 4 + 1] << 8 | pix[(y * 1000 + x) * 4 + 2]; int soll = farbe(640, 380); var c = ((SolidColorBrush)F.Akzent).Color; if (soll != (c.B << 16 | c.G << 8 | c.R)) durch++; for (int x = 340; x < 660; x += 2) for (int y = 370; y < 381; y++) if (farbe(x, y) != soll) durch++; int dunkel = 999; for (int x = 400; x < 600; x++) dunkel = Math.Min(dunkel, farbe(x, 400) & 255); schrift.Add(dunkel); }
            ok(s.Name + ": Der Knopf ist deckend, seine Schrift pulsiert (" + durch + " Stellen scheinen durch)", durch == 0 && schrift.Count > 3); }
        // Kleines Fenster: Hilfetext neben dem Schließkreuz, Rückgängig und Wiederherstellen nebeneinander
        Width = 1093; Height = 600; UpdateLayout(); Func<FrameworkElement, Rect> wo = e => e.TransformToAncestor(this).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        Wechsle("Songs"); Oeffne(Lieddatei("Alle meine Entchen")); ZeigeTextEingabe(); textFeld.Text = ""; DeckeSofort(); var hilfe = Alles<TextBlock>(decke).First(x => Spr.De(x.Text).StartsWith("Jede Zeile für sich")); var kreuz = Alles<Button>(decke).First(x => x.HorizontalAlignment == HorizontalAlignment.Right && x.VerticalAlignment == VerticalAlignment.Top); ok("Das Schließkreuz liegt nicht auf dem Hilfetext", !wo(hilfe).IntersectsWith(wo(kreuz))); ok("Leeres Textfeld: „" + textZahl.Text + "“", Spr.De(textZahl.Text).StartsWith("Speicherst du leer")); foto("ansicht-kreuz"); entwurf.Remove(TextKurz.Titel); DeckeZu(); Stopp();
        int zimmer0 = Stand.Hole("zimmer"); bool drinnen0 = drinnen; var platz0 = raumPlatz; bool zusammen = true, allein = true; Stand.Setze("hab:spielautomat:0", 1); raumPlatz = "boden"; for (int z = 0; z < Zimmer.Hoechstens; z++) { Stand.Setze("zimmer", z); ZeigeTeestube("raum"); DeckeSofort(); zusammen &= raumRueck.IsVisible && Math.Abs(wo(raumRueck).Y - wo(raumWieder).Y) < 1; } ok("Rückgängig und Wiederherstellen bleiben in einer Zeile", zusammen); foto("ansicht-knoepfe");
        StubeTab("laden"); UpdateLayout(); var bilder = Alles<Button>(raumTun).Where(x => x.IsVisible).Select(x => Alles<System.Windows.Shapes.Path>(x).FirstOrDefault()).Where(x => x != null).Select(x => x.Data).ToList(); allein = bilder.Count > 5 && bilder.Distinct().Count() == bilder.Count; ok("Unter der Teestube hat jeder Knopf sein eigenes Zeichen (" + bilder.Count + ")", allein); foto("ansicht-teestube");
        DeckeZu(); Stand.Setze("zimmer", zimmer0); raumPlatz = platz0; drinnen = drinnen0; Width = b0; Height = h0; UpdateLayout(); Wechsle("Instrumente"); }
    // Unter den Fingerzahlen der linken Hand bleibt immer etwas Papier, und mit Notennamen ragt bei keinem Lied etwas über den Rand
    void ProbeFingerzahlen(Action<string, bool> ok) {
        var knapp = new List<string>(); var ueber = new List<string>(); double wenig = 99, rand = 99; int zahl = 0, alle = 0; foreach (var f in Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories)) { var l = Lied.Lade(f); var name = Path.GetFileNameWithoutExtension(f); alle++;
            var b = new Notenblatt { Lied = l, Zuhoeren = true, Namen = true }; double oben, unten; b.ProbeLuft(1045, out oben, out unten); rand = Math.Min(rand, Math.Min(oben, unten)); if (Math.Min(oben, unten) < -.05) ueber.Add(name + " " + oben.ToString("0.00") + "/" + unten.ToString("0.00"));
            if (!l.Noten.Any(n => n.Finger > 0)) continue; zahl++; b = new Notenblatt { Lied = l, Zuhoeren = true }; b.ProbeLuft(1045, out oben, out unten); wenig = Math.Min(wenig, unten); if (unten < .35) knapp.Add(name + " " + unten.ToString("0.00")); }
        ok(zahl + " Lieder mit Fingersatz: Unter den Zahlen bleiben mindestens " + wenig.ToString("0.00") + " Linienabstände" + (knapp.Count == 0 ? "" : ", zu knapp bei " + knapp.Count + ": " + string.Join(", ", knapp.Take(4).ToArray())), zahl > 100 && knapp.Count == 0);
        ok(alle + " Lieder mit Notennamen: Nichts ragt oben oder unten aus dem Blatt, Rand mindestens " + rand.ToString("0.00") + (ueber.Count == 0 ? "" : ", aber bei " + ueber.Count + ": " + string.Join(", ", ueber.Take(8).ToArray())), alle > 300 && ueber.Count == 0); }
}
partial class Notenblatt { // Luft über und unter allem, was gezeichnet ist, über alle Zeilen, in Linienabständen
    public void ProbeLuft(double breite, out double oben, out double unten) { Measure(new Size(breite, Mindest)); Arrange(new Rect(0, 0, breite, Mindest)); UpdateLayout(); oben = unten = 99; foreach (var z in zeilen) { Bild(z); var r = z.Bild.Bounds; oben = Math.Min(oben, r.Top / sp); unten = Math.Min(unten, (ZH - r.Bottom) / sp); } }
}
}
