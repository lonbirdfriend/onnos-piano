#if !NETZ
// Das Blatt „Song teilen“ unter Windows. Dieselben Wege und Sätze wie netz/konto/verschicken.js. Hochgeladen wird erst auf „Link machen“, ein Konto braucht das nicht
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
class Songlink { public string Id, Titel; public DateTime Wann; public bool Konto; } // Konto: angemeldet verschickt, dann schaltet ihn das Konto ab
// Was von diesem Rechner aus verschickt wurde, dazu der gewürfelte Schlüssel, mit dem sich ein Link ohne Konto wieder abschalten lässt
class Linkliste {
    readonly string datei; public readonly List<Songlink> Alle = new List<Songlink>(); string schluessel; readonly Exception ungelesen; // die Datei ist da, ging aber nicht auf. Dann darf sie niemand überschreiben, sonst ist der Schlüssel weg
    public Linkliste(string ordner) { datei = Path.Combine(ordner ?? "", "links.txt"); try { if (File.Exists(datei)) foreach (var z in File.ReadAllLines(datei, Encoding.UTF8)) { var t = z.Split('|'); DateTime w; if (t[0] == "schluessel" && t.Length == 2 && Regex.IsMatch(t[1], "^[A-Za-z0-9_-]{32,64}$")) schluessel = t[1]; else if (t[0] == "link" && t.Length == 5 && Gut(t[1]) && DateTime.TryParseExact(t[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out w)) Alle.Add(new Songlink { Id = t[1], Wann = w, Konto = t[3] == "1", Titel = t[4] }); } } catch (IOException x) { ungelesen = x; } catch (UnauthorizedAccessException x) { ungelesen = x; } }
    public static bool Gut(string id) { return id != null && Regex.IsMatch(id, "^[a-z0-9]{10}\\z"); }
    // Erst schreiben, dann verschicken: Ein Link, den hier niemand mehr abschalten kann, darf nicht entstehen
    public string Schluessel { get { if (ungelesen != null) throw new KontoFehler("platte", ungelesen); if (schluessel == null) { schluessel = Klavier.Konto.Zufall(32); Schreib(); } return schluessel; } }
    public void Dazu(Songlink l) { Alle.RemoveAll(x => x.Id == l.Id); Alle.Insert(0, l); if (Alle.Count > 200) Alle.RemoveRange(200, Alle.Count - 200); Schreib(); }
    public void Weg(string id) { Alle.RemoveAll(x => x.Id == id); Schreib(); }
    void Schreib() { if (ungelesen != null) throw new KontoFehler("platte", ungelesen); try { Ablage.Schreib(datei, string.Join("\r\n", new[] { "schluessel|" + schluessel }.Concat(Alle.Select(x => "link|" + x.Id + "|" + x.Wann.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|" + (x.Konto ? "1" : "0") + "|" + x.Titel.Replace("|", " "))).ToArray()) + "\r\n"); } catch (IOException x) { throw new KontoFehler("platte", x); } catch (UnauthorizedAccessException x) { throw new KontoFehler("platte", x); } }
}

partial class Fenster {
    internal static Action<string> TeilenAblage, TeilenOeffner; // Der Selbsttest rührt die Zwischenablage nicht an und macht nichts auf
    StackPanel teilInhalt; static string LinkZu(string id) { return Online.Seite + "/song/" + id + (Spr.En ? "?l=en" : ""); }
    static string TeilText(string titel, bool unberuehrt, bool weiter) { return Spr.F(unberuehrt ? "Hör mal: „{0}“. Läuft direkt im Browser, und du kannst weiterbauen." : weiter ? "Hör mal, hab ich weitergebaut: „{0}“. Läuft direkt im Browser, und du kannst weiterbauen." : "Hör mal, hab ich selbst gebaut: „{0}“. Läuft direkt im Browser, und du kannst weiterbauen.", titel); }
    void Kopiere(string t, string gut) { try { if (TeilenAblage != null) TeilenAblage(t); else Clipboard.SetDataObject(t, true); Hinweis("ph-check-bold", gut, cGruen); } catch (System.Runtime.InteropServices.ExternalException) { Hinweis("ph-x-bold", "Die Zwischenablage ist gerade belegt. Versuch es gleich noch einmal.", cGelb); } }
    void TeilOeffne(string a) { if (TeilenOeffner != null) TeilenOeffner(a); else EwOeffne(a); }
    static Border TeilFeld(TextBox f) { f.Padding = new Thickness(14, 10, 14, 10); f.Background = Brushes.Transparent; f.Foreground = f.CaretBrush = F.Text; f.BorderThickness = new Thickness(0); return new Border { Child = f, Background = F.Hoch, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 5, 0, 10) }; }
    static TextBox TeilTextfeld(string t) { return new TextBox { Text = t, FontSize = 16, MaxLength = 300, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 64, MaxHeight = 110, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; }
    static string OnlineSatzTeilen(string w) { switch (w) { case "netz": return Spr.T("Gerade kein Netz. Als Musikdatei geht es auch ohne."); case "fehlt": return Spr.T("Links gehen hier noch nicht. Als Musikdatei geht es immer."); case "voll": return Spr.T("Gerade sind sehr viele Links unterwegs. Versuch es morgen noch einmal."); case "links_voll": return Spr.T("Du hast schon sehr viele Links. Schalt ein paar alte ab, dann passt wieder einer."); case "platte": return Spr.T("Deine Linkliste lässt sich gerade nicht lesen oder speichern. Ohne sie ließe sich der Link nie wieder abschalten."); case "song_gesperrt": return Spr.T("Dieser Song passt nicht zu den Regeln und lässt sich nicht verschicken."); case "gesperrt": return Spr.T("Dieses Konto darf keine Songs mehr verschicken."); default: return OnlineSatz(w); } }

    internal void ZeigeTeilen(string text, string titel, bool unberuehrt) {
        var s = teilInhalt = new StackPanel(); Func<bool> noch = () => teilInhalt == s && s.IsVisible; var song = Boardsong.Pruefe(text); if (titel.Length > 40) titel = titel.Substring(0, 40).Trim(); s.Children.Add(Ui.Rand(Ui.Fett("Song teilen", 28), 0, 0, 44, 6));
        if (!Online.Da) s.Children.Add(Absatz("Links gehen hier noch nicht. Als Musikdatei geht es immer.", 6));
        else if (song.Wort != null) { var namen = song.Aufnahmen.Where(x => x != "").Take(3).ToArray(); s.Children.Add(Absatz(Spr.Roh(namen.Length > 0 ? Spr.F("Darin steckt eine eigene Aufnahme: {0}. Die bleibt bei dir, darum gibt es keinen Link. Als Musikdatei geht es.", string.Join(", ", namen)) : OnlineSatz(song.Wort)), 6, F.Sonne)); }
        else {
            var feld = new TextBox { Text = titel, FontSize = 18, MaxLength = 40 }; var botschaft = TeilTextfeld(TeilText(titel, unberuehrt, song.Herkunft != "")); bool eigen = false, selbst = false;
            botschaft.TextChanged += (o, e) => { if (!selbst) eigen = true; }; feld.TextChanged += (o, e) => { if (eigen) return; selbst = true; botschaft.Text = TeilText(feld.Text.Trim(), unberuehrt, song.Herkunft != ""); selbst = false; };
            s.Children.Add(Absatz("Schick jemandem einen Link. Ein Konto brauchst du dafür nicht.", 12)); if (song.Verloren.Count > 0) s.Children.Add(Absatz(Spr.Roh(Spr.F("Das kommt nicht mit: {0}", string.Join(", ", song.Verloren.ToArray()))), 6, F.Sonne)); s.Children.Add(Ui.Text("Titel", 14, F.Text2)); s.Children.Add(TeilFeld(feld)); s.Children.Add(Ui.Text("Text dazu", 14, F.Text2)); s.Children.Add(TeilFeld(botschaft));
            s.Children.Add(Ui.Text("Wer den Link hat, kann den Song hören und eine Kopie weiterbauen. Er bleibt online, bis ihn zwölf Monate lang niemand öffnet oder du ihn abschaltest. Mit „Link machen“ nimmst du die Regeln an.", 14, F.Text2)); var sag = Ui.Text("", 15, F.Sonne); sag.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(sag); Button los = null;
            Action mach = () => { if (!los.IsEnabled) return; los.IsEnabled = false; sag.Text = ""; bool konto = Online.Angemeldet; Linkliste l; string k; try { l = new Linkliste(Online.Ordner); k = l.Schluessel; } catch (KontoFehler x) { los.IsEnabled = true; sag.Text = OnlineSatzTeilen(x.Wort); return; }
                var ang = new Dictionary<string, object> { { "p_titel", feld.Text }, { "p_datei", song.MitHerkunft }, { "p_schluessel", k } };
                ImNetzOffen("song_verschicken", ang, (r, w) => { var id = Json.Text(r, "id"); if (w == null) w = Json.Text(r, "fehler"); if (w == null && !Linkliste.Gut(id)) w = "stoerung"; if (w == null) { var neu = new Songlink { Id = id, Titel = Json.Text(r, "titel") ?? feld.Text, Wann = DateTime.Now, Konto = true.Equals(Json.Hol(r, "meiner")) }; try { l.Dazu(neu); } catch (KontoFehler) { } if (noch()) LinkSeite(s, neu, botschaft.Text); return; } if (!noch()) return; los.IsEnabled = true; sag.Text = OnlineSatzTeilen(w); }); };
            los = Ui.Knopf("st-teilen", "Link machen", mach, true); feld.KeyDown += (o, e) => { if (e.Key == Key.Enter) { e.Handled = true; mach(); } }; var kn = KontoKnoepfe(los, Ui.Knopf("Regeln lesen", () => TeilOeffne(Online.Seite + (Spr.En ? "/en/rules.html" : "/regeln.html")))); kn.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(kn); }
        var wege = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; Action<string, string, Color, Action> weg = (z, t, c, tu) => { var b = Ui.Knopf(Ui.Reihe(new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(11), Background = F.Pinsel(c), Child = Ui.Zeichen(z, 20, F.Dunkel) }, Ui.Rand(Ui.Fett(t, 16), 12, 0, 4, 0)), () => { DeckeZu(); tu(); }); b.Padding = new Thickness(9, 8, 12, 8); b.Tag = new CornerRadius(16); b.Margin = new Thickness(0, 0, 8, 8); wege.Children.Add(b); };
        s.Children.Add(new Border { Height = 1, Background = F.Hoch, Margin = new Thickness(0, 8, 0, 4) }); if (Online.Da && song.Wort == null) weg("ph-music-notes-fill", "Allen auf dem Board zeigen", cGruen, () => SongZeigen(true) /* was nicht mitkommt, stand schon da */); weg("st-note-datei", "Als Musikdatei speichern", cGelb, StudioExport); s.Children.Add(wege);
        if (Online.Da) { var alte = new Linkliste(Online.Ordner).Alle; if (alte.Count > 0) { var b = Ui.Knopf(Spr.F("Deine Links ({0})", alte.Count), () => LinkListe(s)); b.FontSize = 14; b.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(b); } }
        Decke(s, 620); }
    void ImNetzOffen(string ruf, Dictionary<string, object> angaben, Action<object, string> da) { new System.Threading.Thread(() => { object r = null; string w = null; try { r = Online.RufOffen(ruf, angaben); } catch (KontoFehler x) { w = x.Wort; } catch (Exception) { w = "stoerung"; } Dispatcher.BeginInvoke(new Action(() => da(r, w))); }) { IsBackground = true, Name = "Teilen" }.Start(); }

    // Der Link ist da: jetzt hinaus damit
    void LinkSeite(StackPanel s, Songlink l, string botschaft) {
        s.Children.Clear(); s.Children.Add(Ui.Rand(Ui.Fett("Dein Link ist da", 28), 0, 0, 44, 2)); s.Children.Add(Ui.Rand(Ui.Fett(Spr.Roh(l.Titel), 18, F.Text2), 0, 0, 0, 10)); var url = LinkZu(l.Id); var text = TeilTextfeld(botschaft); s.Children.Add(TeilFeld(text));
        var zeile = new TextBox { Text = url, FontSize = 16, IsReadOnly = true }; s.Children.Add(TeilFeld(zeile)); Func<string> alles = () => (text.Text.Trim() + "\r\n" + url).Trim();
        s.Children.Add(KontoKnoepfe(Ui.Knopf("ph-check-bold", "Text und Link kopieren", () => Kopiere(alles(), "Kopiert. Jetzt nur noch einfügen."), true), Ui.Knopf("Nur Link kopieren", () => Kopiere(url, "Link kopiert.")), Ui.Knopf("WhatsApp", () => TeilOeffne("https://wa.me/?text=" + Uri.EscapeDataString(alles().Replace("\r", "")))), Ui.Knopf("E-Mail", () => TeilOeffne("mailto:?subject=" + Uri.EscapeDataString(l.Titel) + "&body=" + Uri.EscapeDataString(alles())))));
        var sag = Ui.Text("", 15, F.Sonne); var ab = Ui.Knopf("Link wieder abschalten", () => LinkAb(l, () => { if (teilInhalt == s && s.IsVisible) DeckeZu(); Hinweis("ph-check-bold", "Der Link ist abgeschaltet.", cGruen); }, w => sag.Text = w)); ab.Background = Brushes.Transparent; ab.Foreground = F.Text2; ab.FontSize = 14; var an = Ui.Knopf("Ansehen", () => TeilOeffne(url)); an.Background = Brushes.Transparent; an.Foreground = F.Text2; an.FontSize = 14; s.Children.Add(Ui.Reihe(an, ab)); s.Children.Add(sag); s.UpdateLayout(); }
    // „nicht_da“ heißt: schon weg. Gehört er zu einem Konto, das hier gerade nicht angemeldet ist, sagt der Server dasselbe. Darum danach nachsehen, ob es ihn noch gibt
    void LinkAb(Songlink l, Action weg, Action<string> schief) {
        Linkliste liste; string k; try { liste = new Linkliste(Online.Ordner); k = liste.Schluessel; } catch (KontoFehler x) { schief(OnlineSatzTeilen(x.Wort)); return; } if (l.Konto && !Online.Angemeldet) { schief(Spr.T("Diesen Link hast du angemeldet verschickt. Melde dich an, dann kannst du ihn abschalten.")); return; }
        Action fort = () => { try { liste.Weg(l.Id); } catch (KontoFehler) { } weg(); };
        ImNetzOffen("song_abschalten", new Dictionary<string, object> { { "p_id", l.Id }, { "p_schluessel", k } }, (r, w) => { if (w == null) fort(); else if (w != "nicht_da") schief(OnlineSatzTeilen(w)); else ImNetzOffen("song_holen", new Dictionary<string, object> { { "p_id", l.Id } }, (r2, w2) => { if (w2 == "nicht_da") fort(); else schief(w2 != null ? OnlineSatzTeilen(w2) : Online.Angemeldet ? Spr.T("Diesen Link hast du mit einem anderen Konto verschickt. Melde dich mit dem an, dann kannst du ihn abschalten.") : Spr.T("Diesen Link hast du angemeldet verschickt. Melde dich an, dann kannst du ihn abschalten.")); }); }); }
    void LinkListe(StackPanel s) {
        s.Children.Clear(); s.Children.Add(Ui.Rand(Ui.Fett("Deine Links", 28), 0, 0, 44, 6)); s.Children.Add(Absatz("Von diesem Rechner aus verschickt. Abgeschaltet heißt gelöscht, dann führt der Link ins Leere.", 6)); var sag = Ui.Text("", 15, F.Sonne);
        foreach (var x in new Linkliste(Online.Ordner).Alle.Take(30)) { var l = x; var p = new DockPanel(); var kn = Ui.Reihe(Ui.Knopf("Kopieren", () => Kopiere(LinkZu(l.Id), "Link kopiert.")), Ui.Rand(Ui.Knopf("Abschalten", () => LinkAb(l, () => { if (teilInhalt == s && s.IsVisible) LinkListe(s); }, w => sag.Text = w)), 8, 0, 0, 0)); foreach (var b in kn.Children.OfType<Button>()) { b.FontSize = 14; b.Background = F.Flaeche; } DockPanel.SetDock(kn, Dock.Right); p.Children.Add(kn); var n = Ui.Fett(Spr.Roh(l.Titel), 16); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; p.Children.Add(Ui.Spalte(n, Ui.Text(Spr.Roh(l.Wann.ToString(Spr.En ? "d MMMM yyyy" : "d. MMMM yyyy", Spr.Kultur)), 14, F.Text2))); var kasten = Kaestchen(p); kasten.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(kasten); }
        s.Children.Add(sag); s.UpdateLayout(); }
}
}
#endif
