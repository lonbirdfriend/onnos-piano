// Wie viele Tasten ein Lied braucht. Für die mitgelieferten steht es in daten/tonumfang.txt (erzeugt mit --liederliste, geprüft in der Gruppe „tasten“),
// eigene Lieder sieht das Programm einmal nebenbei durch und merkt es sich neben dem Spielstand. Die Liederliste zeigt damit ein kleines Zeichen, wenn das Keyboard zu klein ist
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klavier {
static class Umfang {
    // Je Lied dreimal zwölf Zeichen: rechte Hand, beide Hände, beide Hände in der langen Fassung. Das Keyboard rückt nur um ganze Oktaven, darum steht für jeden der zwölf Töne,
    // mit denen es unten anfangen kann, wie weit es reichen muss (Halbtöne + 40 als Zeichen). Bis zu 5 % der Töne dürfen daneben liegen, die spielt das Programm
    const int Zeichen = 36; static Dictionary<string, string> fest, eigene; static readonly Dictionary<string, List<Action>> wartet = new Dictionary<string, List<Action>>(); static Task reihe = Task.Factory.StartNew(() => { });
    static readonly string merk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Person.Ordner, "tonumfang.txt");
    static Dictionary<string, string> Lies(string f) { var d = new Dictionary<string, string>(); try { if (File.Exists(f)) foreach (var z in File.ReadAllLines(f, Encoding.UTF8)) { int i = z.IndexOf('|'); if (i > 0 && z.Length - i - 1 == Zeichen) d[z.Substring(0, i)] = z.Substring(i + 1); } } catch (IOException) { } catch (UnauthorizedAccessException) { } return d; }
    static string Weiten(IEnumerable<int> toene) { var s = toene.OrderBy(x => x).ToArray(); var r = new StringBuilder(); for (int g = 0; g < 12; g++) { int best = s.Length == 0 ? 0 : 80; for (int ab = g; ab < 128 && s.Length > 0; ab += 12) { int unter = s.Count(m => m < ab), darf = s.Length / 20 - unter; if (darf < 0) break; best = Math.Min(best, Math.Max(0, s[s.Length - 1 - darf] - ab)); } r.Append((char)(40 + best)); } return r.ToString(); }
    public static string Aus(Lied l) { var lang = Uebung.Lang(l) ?? l; return Weiten(l.Noten.Where(n => n.Hand == 'r').Select(n => n.M)) + Weiten(l.Noten.Where(n => n.Hand != 'x').Select(n => n.M)) + Weiten(lang.Noten.Where(n => n.Hand != 'x').Select(n => n.M)); }
    public static string Liste() { return string.Join("\n", Directory.GetFiles("Lieder", "*.mid", SearchOption.AllDirectories).Where(f => !Liedtext.Selbst(f)).Select(f => Path.GetFileName(f) + "|" + Aus(Lied.Lade(f))).OrderBy(x => x, StringComparer.Ordinal).ToArray()) + "\n"; }
    // 0 passt, 1 nur mit beiden Händen zu weit, 2 schon rechts zu weit
    public static int Stufe(string u, bool lang) { int g = Ton.Min % 12, weit = Ton.Max - Ton.Min + 40; return !Geraet.Da || u == null ? 0 : u[g] > weit ? 2 : u[g + (lang ? 24 : 12)] > weit ? 1 : 0; }

    static string Schluessel(string datei) { return Path.GetFileName(datei) + ":" + new FileInfo(datei).Length; }
    // null: noch nicht bekannt
    public static string Hole(string datei) {
        string u; var n = Path.GetFileName(datei); if (!Liedtext.Selbst(datei)) { if (fest == null) fest = Lies("daten/tonumfang.txt"); if (fest.TryGetValue(n, out u) || fest.TryGetValue(Aktuell.Allgemein(n), out u)) return u; }
        if (eigene == null) eigene = Lies(merk); try { return eigene.TryGetValue(Schluessel(datei), out u) ? u : null; } catch (IOException) { return null; } }
    // Eigene Lieder nebenbei durchsehen, eins nach dem anderen. Was sich nicht lesen lässt, bekommt kein Zeichen
    public static void Ermittle(string datei, Action fertig) {
        List<Action> l; if (wartet.TryGetValue(datei, out l)) { l.Add(fertig); return; } string k; try { k = Schluessel(datei); } catch (IOException) { return; } wartet[datei] = new List<Action> { fertig }; var hier = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        reihe = reihe.ContinueWith(x => { string u; try { u = Aus(Lied.Lade(datei)); } catch (Exception) { u = new string((char)40, Zeichen); } hier.BeginInvoke(new Action(() => { eigene[k] = u; if (!Program.Test) try { Directory.CreateDirectory(Path.GetDirectoryName(merk)); File.AppendAllText(merk, k + "|" + u + "\n", new UTF8Encoding(false)); } catch (IOException) { } catch (UnauthorizedAccessException) { } var alle = wartet[datei]; wartet.Remove(datei); foreach (var a in alle) a(); })); }); }
}

// Das kleine Zeichen selbst. Zeichnet nur und teilt sich die Erklärung mit allen anderen, damit die lange Liste schnell bleibt
class UmfangZeichen : FrameworkElement {
    static readonly ToolTip[] tipp = new ToolTip[3]; static int tasten = -1; public int Stufe;
    public void Setze(int st) {
        Stufe = st; Visibility = st == 0 ? Visibility.Collapsed : Visibility.Visible; if (st == 0) return; if (tasten != Geraet.Tasten) { tasten = Geraet.Tasten; tipp[1] = tipp[2] = null; }
        if (tipp[st] == null) tipp[st] = new ToolTip { Content = Ui.Text(st == 2 ? Spr.F("Braucht mehr als deine {0} Tasten. Was nicht passt, spielt das Programm.", tasten) : Spr.F("Mit beiden Händen braucht es mehr als deine {0} Tasten. Rechts allein passt.", tasten), 13, F.Dunkel) }; ToolTip = tipp[st]; Opacity = st == 2 ? .9 : .5; InvalidateVisual(); }
    protected override Size MeasureOverride(Size s) { return new Size(20, 26); }
    protected override void OnRender(DrawingContext d) { d.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); d.PushTransform(new MatrixTransform(13 / 256.0, 0, 0, 13 / 256.0, 3, 6.5)); d.DrawGeometry(F.Text2, null, F.Form("ph-piano-keys-fill")); d.Pop(); }
}

partial class Fenster {
    // Stellt das Zeichen neben das Herz einer Liedkarte, da kostet es keinen Platz. Passt das Lied, ändert sich nichts
    FrameworkElement UmfangDazu(string datei, FrameworkElement herz) {
        if (!Geraet.Da || Geraet.Gross) return herz; var u = Umfang.Hole(datei); int st = Umfang.Stufe(u, lang); if (u != null && st == 0) return herz;
        var z = new UmfangZeichen(); z.Setze(st); if (u == null) Umfang.Ermittle(datei, () => z.Setze(Umfang.Stufe(Umfang.Hole(datei), lang))); var r = Ui.Reihe(z, herz); r.HorizontalAlignment = HorizontalAlignment.Right; return r; }
    // Anderes Keyboard, andere Zeichen
    void ListeAuffrischen() { if (IsLoaded && tab == "Songs" && lied == null) ZeigeSongs(); }
}
}
