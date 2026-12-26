// Werkzeug: Kleidung an Onno in Bewegung und in den Vorschauen des Ladens auf einen Bogen zeichnen, damit man sieht, was nicht sitzt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
static class KleidBild {
    static List<Ding> Was(string t) { var l = t.Split(','); return Ding.Alle.Where(x => x.IstKleid && (l.Contains(x.Platz) || l.Contains(x.Id))).ToList(); }
    static void Sichere(DrawingVisual v, int b, int h, string ziel) { var r = new RenderTargetBitmap(b, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var o = File.Create(ziel)) p.Save(o); }
    // --bewegt bild.png ids-oder-plätze akt:zeit,akt:zeit... [größe] [ab] [anzahl]: je Teil eine Zeile, je Bewegung eine Spalte
    public static int Bewegt(string[] a) {
        double sk = a.Length > 4 ? double.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture) : .8; var l = Was(a[2]).Skip(a.Length > 5 ? int.Parse(a[5]) : 0).Take(a.Length > 6 ? int.Parse(a[6]) : 99).ToList(); var akte = a[3].Split(','); int B = (int)(250 * sk), H = (int)(270 * sk) + 16; var v = new DrawingVisual();
        using (var d = v.RenderOpen()) { d.DrawRectangle(F.B("#33516B"), null, new Rect(0, 0, B * akte.Length, H * l.Count)); for (int z = 0; z < l.Count; z++) for (int s = 0; s < akte.Length; s++) { var t = akte[s].Split(':'); d.PushTransform(new TranslateTransform(s * B, z * H)); d.PushClip(new RectangleGeometry(new Rect(0, 0, B, H))); KramBild.Modell(new[] { new Stueck { D = l[z] } }, t[0], double.Parse(t[1], System.Globalization.CultureInfo.InvariantCulture)).Male(d, H - 20, B * .46, sk); d.Pop(); F.Schreibe(d, s == 0 ? l[z].Id : akte[s], B / 2, H - 9, 11, F.Text); d.Pop(); } }
        Sichere(v, B * akte.Length, H * l.Count, a[1]); return 0; }
    // --vorschau bild.png ids-oder-plätze [spalten] [ab] [anzahl]: je Teil das große Bild im Laden und daneben die kleine Kachel
    public static int Vorschau(string[] a) {
        int sp = a.Length > 3 ? int.Parse(a[3]) : 5; var l = Was(a[2]).Skip(a.Length > 4 ? int.Parse(a[4]) : 0).Take(a.Length > 5 ? int.Parse(a[5]) : 99).ToList(); const int B = 390, H = 262; int ze = (l.Count + sp - 1) / sp; var v = new DrawingVisual();
        using (var d = v.RenderOpen()) { d.DrawRectangle(F.B("#24384C"), null, new Rect(0, 0, B * sp, H * ze)); for (int i = 0; i < l.Count; i++) { var s = new Stueck { D = l[i] }; d.PushTransform(new TranslateTransform(i % sp * B, i / sp * H)); Grossbild.Zeichne(d, s, KramBild.Modell(new[] { s }, "steh", .3), true, 250, 240, 1, 1, new Point(), 42); d.PushTransform(new TranslateTransform(256, 0)); new KramKarte(s, 126, 92).Male(d); d.Pop(); F.Schreibe(d, l[i].Id, B / 2, H - 11, 12, F.Text); d.Pop(); } }
        Sichere(v, B * sp, H * ze, a[1]); return 0; }
}
}
