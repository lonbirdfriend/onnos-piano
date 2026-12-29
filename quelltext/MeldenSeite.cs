#if !NETZ
// Die Seite „Problem melden“ im Programm, gebaut aus den vorhandenen Teilen (Ui, F, Decke). Den Weg dorthin zeigt die Seite „Mehr“ (Online.cs), die Adresse kommt aus daten/online.txt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Klavier {
partial class Fenster {
    public static string MeldeSeite = "", MeldeTest; static string MeldeOrdner { get { return MeldeTest ?? (Program.Test ? System.IO.Path.GetTempPath() : System.IO.Path.GetDirectoryName(Erststart.Stand)); } } // MeldeTest: der Selbsttest nimmt einen eigenen Ordner
    string MeldeWo { get { return tab == "Studio" || tab == "DJ-Set" ? "studio" : tab == "Looper" ? "looper" : tab == "Instrumente" ? "instrumente" : tab == "Songs" ? "lieder" : "lernen"; } }

    // Dieselbe Liste wie in Melden.cs, in der Sprache des Programms
    static string MeldeTeile(Meldung m) { return string.Join(", ", Melden.Mitgeschickt(m).Select(x => { foreach (var v in new[] { "Fassung ", "Fenster " }) if (x.StartsWith(v)) return Spr.F(v + "{0}", x.Substring(v.Length)); return x.StartsWith("Seite ") ? Spr.F("Seite „{0}“", Spr.T(x.Substring(7).TrimEnd('“'))) : x.StartsWith("Windows") ? x : Spr.T(x); }).ToArray()); }
    internal void ZeigeMelden() {
        UpdateLayout(); var foto = Melden.Foto((FrameworkElement)Content); // zuerst, noch ohne diese Seite darüber
        var m = Melden.Entwurf(MeldeOrdner) ?? new Meldung { Seite = MeldeWo }; bool alt = m.Text != "", fertig = false; m.Fassung = Aktuell.Fassung; m.Groesse = (int)ActualWidth + " × " + (int)ActualHeight; m.Sprache = Spr.En ? "en" : "de"; BitmapSource bild = null; if (m.Bild != null) try { bild = BitmapFrame.Create(new System.IO.MemoryStream(m.Bild), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); } catch (Exception) { m.Bild = null; } var kaesten = new List<Rect>();
        var feld = new TextBox { Text = m.Text, FontSize = 17, Padding = new Thickness(14, 11, 14, 11), Background = Brushes.Transparent, Foreground = F.Text, BorderThickness = new Thickness(0), CaretBrush = F.Text, MaxLength = 2000, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 200, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var platz = new StackPanel(); var geht = Ui.Text("", 14, F.Text2); var so = Ui.Text("", 14, F.Text2); geht.TextWrapping = so.TextWrapping = TextWrapping.Wrap; so.MaxHeight = 90; var warum = Ui.Text(alt ? "Das hattest du noch nicht gesendet." : "", 14, F.Sonne); warum.TextWrapping = TextWrapping.Wrap; warum.Margin = new Thickness(2, 10, 0, 0);
        Action packe = () => { m.Text = feld.Text; m.Bild = bild == null ? null : Melden.Jpeg(bild, kaesten); };
        Action zeig = () => { var s = Problemtext.Sauber(feld.Text); bool anders = s != feld.Text.Replace("\r\n", "\n").Trim(); if (bild == null) m.Bild = null; else if (m.Bild == null) m.Bild = new byte[0]; geht.Text = Spr.T("Mitgeschickt wird:") + " " + MeldeTeile(m) + "."; so.Text = anders && s != "" ? Spr.T("So steht dein Text dann da:") + "\n" + s : ""; so.Visibility = so.Text == "" ? Visibility.Collapsed : Visibility.Visible; };
        Action malBild = null; malBild = () => {
            platz.Children.Clear(); zeig(); if (bild == null) {
                var reihe = new WrapPanel(); if (foto != null) reihe.Children.Add(Ui.Rand(Ui.Knopf("Bildschirmfoto", () => { bild = foto; kaesten.Clear(); malBild(); }), 0, 0, 10, 0)); reihe.Children.Add(Ui.Knopf("Aus der Zwischenablage", () => { try { var z = Clipboard.ContainsImage() ? Clipboard.GetImage() : null; if (z == null) { warum.Text = Spr.T("In der Zwischenablage ist kein Bild."); return; } bild = Melden.Passend(z); kaesten.Clear(); warum.Text = ""; malBild(); } catch (System.Runtime.InteropServices.COMException) { warum.Text = Spr.T("In der Zwischenablage ist kein Bild."); } })); platz.Children.Add(reihe); return; }
            var hin = Ui.Text("Das Bild sehen nur wir, nach 30 Tagen ist es gelöscht. Zieh über alles, was niemand sehen soll.", 14, F.Text2); hin.TextWrapping = TextWrapping.Wrap; platz.Children.Add(hin);
            var g = new Canvas { Width = bild.PixelWidth, Height = bild.PixelHeight, Background = new ImageBrush(bild), Cursor = Cursors.Cross, ClipToBounds = true }; Action male = () => { g.Children.Clear(); foreach (var k in kaesten) { var r = new Rectangle { Width = k.Width, Height = k.Height, Fill = Brushes.Black }; Canvas.SetLeft(r, k.X); Canvas.SetTop(r, k.Y); g.Children.Add(r); } }; Point von = new Point(); bool zieht = false;
            g.MouseLeftButtonDown += (s, e) => { von = e.GetPosition(g); zieht = g.CaptureMouse(); kaesten.Add(new Rect(von, von)); e.Handled = true; }; g.MouseMove += (s, e) => { if (!zieht) return; var p = e.GetPosition(g); p = new Point(Math.Max(0, Math.Min(g.Width, p.X)), Math.Max(0, Math.Min(g.Height, p.Y))); kaesten[kaesten.Count - 1] = new Rect(von, p); male(); }; g.LostMouseCapture += (s, e) => { if (!zieht) return; zieht = false; var k = kaesten.Last(); if (k.Width < 6 || k.Height < 6) kaesten.RemoveAt(kaesten.Count - 1); male(); }; g.MouseLeftButtonUp += (s, e) => { g.ReleaseMouseCapture(); e.Handled = true; }; male();
            platz.Children.Add(new Border { Child = new Viewbox { Child = g, MaxHeight = 280, Stretch = Stretch.Uniform }, Margin = new Thickness(0, 10, 0, 10) }); var weg = Ui.Reihe(Ui.Knopf("Rückgängig", () => { if (kaesten.Count > 0) kaesten.RemoveAt(kaesten.Count - 1); male(); }), Ui.Rand(Ui.Knopf("Bild weglassen", () => { bild = null; kaesten.Clear(); malBild(); }), 10, 0, 0, 0)); platz.Children.Add(weg); };
        Button senden = null, post = null; var mail = Kaufinfo.Kontakt; if (mail.Contains("://")) mail = "";
        // Geht der direkte Weg nicht, dann eben mit der Post. Was nicht in die Adresse passt, liegt in der Zwischenablage
        post = Ui.Knopf("Als Mail schicken", () => { packe(); var t = feld.Text.Trim(); if (t == "") { warum.Text = Spr.T("Schreib bitte kurz, was los ist."); return; } var brief = Melden.Brief(m); bool lang; var ziel = Melden.MailAdresse(mail, Spr.T("Problem mit Onnos Klavier"), brief, Spr.T("(Der Text liegt in der Zwischenablage, hier einfügen)"), out lang);
            if (lang) try { Clipboard.SetText(brief); } catch (System.Runtime.InteropServices.COMException) { } EwOeffne(ziel); warum.Text = Spr.F("Dein Mailprogramm geht auf, dort nur noch absenden. Tut sich nichts? Dann schreib uns an {0}.", mail); }); post.Visibility = Visibility.Collapsed; post.Margin = new Thickness(10, 0, 0, 0);
        senden = Ui.Knopf("Senden", () => { packe(); Melden.Merke(MeldeOrdner, m); warum.Text = ""; senden.IsEnabled = false; var seite = MeldeSeite; var x = new Meldung { Kennung = m.Kennung, Text = m.Text, Seite = m.Seite, Fassung = m.Fassung, Groesse = m.Groesse, Sprache = m.Sprache, Bild = m.Bild };
            Task.Factory.StartNew(() => { string wort = null; try { Melden.Sende(seite, x); Melden.Vergiss(MeldeOrdner); } catch (KontoFehler f) { wort = f.Wort; } catch (Exception) { wort = "netz"; }
                Dispatcher.BeginInvoke((Action)(() => { senden.IsEnabled = true; if (wort == null) { fertig = true; if (senden.IsVisible) DeckeZu(); Hinweis("ph-check-bold", "Danke, ist angekommen.", F.C("#6FD08C")); return; } warum.Text = Spr.T(wort == "leer" ? "Schreib bitte kurz, was los ist." : wort == "zu_viele" ? "Heute kam schon sehr viel an. Dein Text bleibt hier liegen, versuch es morgen noch einmal." : wort == "aus" ? "Meldungen gehen gerade nicht. Dein Text bleibt hier liegen." : "Das ging gerade nicht raus. Dein Text bleibt hier liegen, versuch es später noch einmal."); if (wort != "leer" && mail != "") { post.Visibility = Visibility.Visible; if (wort == "aus") warum.Text = Spr.T("Direkt geht es gerade nicht, aber per Mail."); } })); }); }, true);
        feld.TextChanged += (s, e) => zeig(); var offen = Ui.Text("Der Text steht danach für alle lesbar im Internet. Bitte keine Namen, Adressen oder Telefonnummern.", 14, F.Text2); offen.TextWrapping = TextWrapping.Wrap;
        DeckeFest(Ui.Spalte(Ui.Rand(Ui.Fett("Problem melden", 26), 0, 0, 44, 4), Ui.Rand(Ui.Text("Was ist los?", 15, F.Text2), 0, 8, 0, 6), new Border { Child = feld, Background = F.Hoch, CornerRadius = new CornerRadius(12) }, Ui.Rand(offen, 0, 8, 0, 14), platz, Ui.Rand(geht, 0, 14, 0, 0), Ui.Rand(so, 0, 6, 0, 0), warum, Ui.Rand(Ui.Reihe(senden, post), 0, 14, 0, 0)), 640, () => { if (!fertig) { packe(); Melden.Merke(MeldeOrdner, m); } }); malBild(); UpdateLayout(); feld.Focus(); feld.CaretIndex = feld.Text.Length; }
}
}
#endif
