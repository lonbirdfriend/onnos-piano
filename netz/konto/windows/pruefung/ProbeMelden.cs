// Nur für pruefung/pruefe-melden.mjs: liest Befehle von der Eingabe, antwortet je Zeile
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Media.Imaging;
namespace Klavier { static class ProbeMelden {
    [STAThread] static void Main() {
        Console.InputEncoding = Console.OutputEncoding = new UTF8Encoding(false); string z; Meldung m = null; while ((z = Console.ReadLine()) != null) { object erg = "ja"; try { var j = Json.Lies(z); var was = Json.Text(j, "was"); var o = Json.Text(j, "ordner");
            if (was == "sauber") erg = ((object[])Json.Hol(j, "texte")).Select(t => (object)Problemtext.Sauber((string)t)).ToArray();
            else if (was == "neu") { m = new Meldung { Text = Json.Text(j, "text"), Seite = "studio", Fassung = "2.0", Groesse = "1280 × 800" };
                if (Json.Hol(j, "bild") != null) { var g = new Canvas { Width = 2000, Height = 1000, Background = Brushes.White }; g.Children.Add(new Border { Width = 2000, Height = 1000, Background = Brushes.Red }); g.Measure(new Size(2000, 1000)); g.Arrange(new Rect(0, 0, 2000, 1000)); g.UpdateLayout(); var f = Melden.Foto(g); m.Bild = Melden.Jpeg(f, new[] { new Rect(0, 0, 800, 800) }); erg = f.PixelWidth + "x" + f.PixelHeight; } }
            else if (was == "farben") { var b = BitmapFrame.Create(new MemoryStream(m.Bild)); erg = new[] { 100, 1500 }.Select(x => { var p = new byte[4]; new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0).CopyPixels(new Int32Rect(x, 100, 1, 1), p, 4, 0); return (object)((p[2] > 200 ? "rot" : p[2] < 30 ? "schwarz" : "?")); }).ToArray(); }
            else if (was == "merke") Melden.Merke(o, m); else if (was == "entwurf") { m = Melden.Entwurf(o); erg = m == null ? "nichts" : m.Text + "|" + (m.Bild == null ? 0 : m.Bild.Length > 0 ? 1 : 0); } else if (was == "vergiss") Melden.Vergiss(o);
            else if (was == "sende") erg = Melden.Sende(Json.Text(j, "seite"), m); else if (was == "mit") erg = string.Join(", ", Melden.Mitgeschickt(m).ToArray());
        } catch (KontoFehler x) { erg = "FEHLER " + x.Wort; } catch (Exception x) { erg = "ABBRUCH " + x; } Console.WriteLine(Json.Schreib(new Dictionary<string, object> { { "erg", erg } })); Console.Out.Flush(); } } } }
