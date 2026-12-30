// Die Teile des Songs als schmale Leiste über den Akkorden: antippen wiederholt einen, am Rand ziehen macht ihn länger, schieben ordnet den Song um.
// Hinter dem Schlussstrich liegen die Ideen. Die spielen im Song nicht mit, in Live schon
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class TeileLeiste : FrameworkElement {
    public static double Hoch { get { return Daumen.Hat ? 44 : 34; } } public static readonly Color[] Farben = new[] { "#6C9BF5", "#7DD181", "#FF9F68", "#B79CF2", "#5CC8D7", "#FF8FD0", "#F2898B", "#B8C4CF" }.Select(F.C).ToArray(); public static Color Farbe(SongTeil t) { return Farben[((t.Farbe % 8) + 8) % 8]; }
    // „Teil 3“ heißt auf Englisch „Part 3“, Selbstgetauftes bleibt
    public static string Titel(SongTeil t) { int n; return t.Name.StartsWith("Teil ") && int.TryParse(t.Name.Substring(5), out n) ? Spr.Roh(Spr.F("Teil {0}", n)) : Fertig(t.Name) ?? Anzeige.Name(t.Name, true); }
    // „Strophe 2“ heißt auf Englisch „Verse 2“, auch wenn der Song auf Deutsch gebaut ist
    static readonly System.Text.RegularExpressions.Regex fertig = new System.Text.RegularExpressions.Regex(@"^(Intro|Strophe|Refrain|Zwischenteil|Pause|Schluss)( \d+)?$"); static string Fertig(string n) { var m = Spr.En ? fertig.Match(n) : null; return m == null || !m.Success ? null : Spr.Roh(Spr.T(m.Groups[1].Value) + m.Groups[2].Value); }
    // Passt der Name nicht, wird aus „Refrain 2“ ein „R2“. Ein halber Name sieht kaputt aus, der ganze steht im Hinweis
    static string Kurz(string titel, double platz) { if (StudioBild.Breite(titel, 10.6) <= platz) return titel; var n = Spr.T(titel).Trim(); if (n == "") return titel; var z = new string(n.Reverse().TakeWhile(char.IsDigit).Reverse().ToArray()); var k = Spr.Roh(n.Substring(0, 1).ToUpper() + (z.Length < n.Length ? z : "")); return StudioBild.Breite(k, 10.6) <= platz ? k : Spr.Roh(""); }
    readonly Studio s; readonly Zeitstrahl z; public Func<IList<SongTeil>> Teile; public Func<int> Schluss; public Func<int> Laeuft; public int Wahl = -1;
    public Action<int> Waehlt; public Action<int, Point> Menue; public Action<int, int> Lang, Schieb; public Action<int> Nenne;
    int zug, wer = -1, unter = -1, ziel; bool amRand; double mausX; Point ab; int neuLang; // zug: 1 gedrückt, 2 schieben, 3 Länge
    public bool Haelt { get { return zug != 0; } }
    public TeileLeiste(Studio s, Zeitstrahl z) { this.s = s; this.z = z; ClipToBounds = true; Teile = () => s.SongTeile; Schluss = () => s.Schluss; Laeuft = () => s.Spielt ? s.SongTeile.IndexOf(s.TeilBei(s.Pos)) : -1; }
    double X(double takt) { return z.Ort(takt * 4) - z.Kopf; } double Takt(double x) { return z.Schlagbei(x + z.Kopf) / 4; } bool Idee(SongTeil t) { return t.Von >= Schluss(); }
    public Rect Ort(int i) { var t = Teile()[i]; int lang = zug == 3 && i == wer ? neuLang : t.Takte; double x = X(t.Von) + 1; return new Rect(x, 1, Math.Max(6, X(t.Von + lang) - 1 - x), Math.Max(1, ActualHeight - 2)); }
    int Bei(double x) { double t = Takt(x); var l = Teile(); for (int i = 0; i < l.Count; i++) if (t >= l[i].Von && t < l[i].Bis) return i; return -1; }
    // Der Griff gehört dem Teil links davon, darum darf der Finger auch etwas daneben liegen
    int RandBei(double x) { var l = Teile(); double weit = Daumen.Mass(7, 20); int best = -1; for (int i = 0; i < l.Count; i++) { double w = Math.Abs(X(l[i].Bis) - x); if (w < weit && (X(l[i].Bis) - X(l[i].Von) > 34 || i == Wahl)) { weit = w; best = i; } } return best; }
    bool AmMehr(int i, double x) { if (i < 0 || i != Wahl) return false; var r = Ort(i); return r.Width > 70 && x > r.Right - 34 && x < r.Right - 7; }

    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight; if (w < 20 || h < 10) return; d.DrawRoundedRectangle(F.B("#111D2A"), null, new Rect(0, 1, w, h - 2), 8, 8); var l = Teile(); int an = Laeuft();
        for (int i = 0; i < l.Count; i++) { if (zug == 2 && i == wer) continue; var r = Ort(i); if (r.Right < 0 || r.X > w) continue; Male(d, l[i], r, i == Wahl, i == an, i == unter, 1); }
        if (zug == 2 && wer < l.Count) { double y = ziel >= l.Count ? X(l[l.Count - 1].Bis) : X(l[ziel].Von); d.DrawRoundedRectangle(F.Sonne, null, new Rect(y - 2, 0, 4, h), 2, 2); var r = Ort(wer); r.X += mausX - ab.X; Male(d, l[wer], r, true, false, true, .85); } }
    void Male(DrawingContext d, SongTeil t, Rect r, bool wahl, bool laeuft, bool heiss, double deck) {
        // Jeder Teil behält seine Farbe. Gewählt heißt weißer Rahmen, der Lautsprecher zeigt, wo es gerade klingt
        var c = Farbe(t); bool idee = Idee(t); if (deck < 1) d.PushOpacity(deck); var grund = F.Misch(c, F.cFlaeche, (idee ? .78 : .16) - (heiss ? .1 : 0)); var stift = wahl ? new Pen(F.Text, 2.5) : idee ? new Pen(F.Pinsel(F.Misch(c, F.cFlaeche, .4)), 1.2) { DashStyle = new DashStyle(new double[] { 4, 3 }, 0) } : null; if (stift != null) r.Inflate(-1, -1); d.DrawRoundedRectangle(F.Pinsel(grund), stift, r, 7, 7);
        double li = Math.Max(4, r.X), re = Math.Min(ActualWidth, r.Right), platz = re - li - 14; var tinte = idee ? F.Text : F.Dunkel; bool mehr = wahl && r.Width > 70; if (mehr) { platz -= 26; Zeichen(d, "fe-mehr", r.Right - 20, r.Y + r.Height / 2, 15, tinte); } if (laeuft && platz > 60) { Zeichen(d, "ph-speaker-high-fill", li + 16, r.Y + r.Height / 2, 14, tinte); li += 20; platz -= 20; }
        if (platz > 14) { d.PushClip(F.Kasten(new Rect(li, r.Y, Math.Max(1, re - li), r.Height))); var na = Kurz(TeileLeiste.Titel(t), platz); double nb = StudioBild.Breite(na, 13); StudioBild.Passend(d, na, li + 9, r.Y + r.Height / 2, 13, platz, tinte); var ta = Spr.N(zug == 3 && wer >= 0 && Teile()[wer] == t ? neuLang : t.Takte, "{0} Takt", "{0} Takte"); if (nb + 90 < platz) F.Schreibe(d, Spr.Roh(ta), li + 9 + nb + 12, r.Y + r.Height / 2, 11.5, idee ? F.Text2 : F.Zart(F.Dunkel, .75), false); d.Pop(); }
        if (deck < 1) d.Pop(); }
    static void Zeichen(DrawingContext d, string n, double x, double y, double gr, Brush b) { LiveBild.Zeichen(d, n, x, y, gr, b); }

    // ---------- Maus und Finger ----------
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Runter(Zeigerort.Von(e, this), e.ClickCount); }
    protected override void OnMouseMove(MouseEventArgs e) { if (Zeigerort.Echt) Rueber(Zeigerort.Von(e, this)); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { Hoch_(Zeigerort.Von(e, this)); }
    protected override void OnMouseLeave(MouseEventArgs e) { if (zug == 0 && unter >= 0) { unter = -1; InvalidateVisual(); } } protected override void OnLostMouseCapture(MouseEventArgs e) { if (zug != 0) { zug = 0; InvalidateVisual(); } }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; var p = e.GetPosition(this); int i = Bei(p.X); if (i >= 0) Menue(i, p); }
    public void Runter(Point p, int klicks) { ab = p; mausX = p.X; int r = RandBei(p.X); amRand = r >= 0; wer = amRand ? r : Bei(p.X); if (wer < 0) return; if (!amRand && AmMehr(wer, p.X)) { Menue(wer, new Point(Ort(wer).Right - 30, ActualHeight)); return; } if (klicks == 2 && !amRand) { Nenne(wer); return; } zug = amRand ? 3 : 1; neuLang = Teile()[wer].Takte; CaptureMouse(); InvalidateVisual(); }
    public void Rueber(Point p) {
        mausX = p.X; if (zug == 0) { int u = Bei(p.X); bool rand = RandBei(p.X) >= 0; Cursor = rand ? Cursors.SizeWE : u >= 0 ? Cursors.Hand : Cursors.Arrow; if (u != unter) { unter = u; ToolTip = u < 0 ? null : Ui.Text(Spr.Roh(Spr.T(Titel(Teile()[u])) + ": " + Spr.T(Idee(Teile()[u]) ? "Eine Idee. Im Song spielt sie nicht mit, in Live schon." : u == Wahl ? "Zieh ihn an eine andere Stelle oder am Rand länger" : "Antippen: diesen Teil im Kreis spielen")), 13, F.Dunkel); InvalidateVisual(); } return; }
        if (zug == 1 && Math.Abs(p.X - ab.X) > 6) zug = 2; if (zug == 3) { bool fein = (Keyboard.Modifiers & ModifierKeys.Control) != 0; double t = Takt(p.X) - Teile()[wer].Von; int n = fein ? Math.Max(1, (int)Math.Round(t)) : Rast(t); if (n != neuLang) { neuLang = n; InvalidateVisual(); } } else if (zug == 2) { var l = Teile(); double t = Takt(p.X); ziel = 0; while (ziel < l.Count && t > (l[ziel].Von + l[ziel].Bis) / 2.0) ziel++; InvalidateVisual(); } }
    static int Rast(double t) { int best = 1; foreach (var n in new[] { 1, 2, 4, 8, 16 }) if (Math.Abs(n - t) < Math.Abs(best - t)) best = n; return best; }
    public void Hoch_(Point p) { int z0 = zug; zug = 0; ReleaseMouseCapture(); if (z0 == 0) return; InvalidateVisual(); if (z0 == 1) Waehlt(wer); else if (z0 == 3) { if (neuLang != Teile()[wer].Takte) Lang(wer, neuLang); } else if (z0 == 2) { int nach = ziel > wer ? ziel - 1 : ziel; if (nach != wer) Schieb(wer, nach); } }

    // ---------- Tasten ----------
    public bool Taste(Key k, ModifierKeys m) {
        int n = Teile().Count; bool strg = m == ModifierKeys.Control, beides = m == (ModifierKeys.Control | ModifierKeys.Shift), da = Wahl >= 0 && Wahl < n; if (n == 0) return false; if ((k == Key.Left || k == Key.Right) && (strg || beides)) { int i = Math.Max(0, Math.Min(n - 1, Wahl < 0 ? Math.Max(0, Laeuft()) : Wahl + (k == Key.Left ? -1 : 1))); if (beides) { if (da && i != Wahl) Schieb(Wahl, i); } else if (i != Wahl) Waehlt(i); return true; }
        if (da && k == Key.F2 && m == ModifierKeys.None) { Nenne(Wahl); return true; } return false; }
}
#if NETZ
partial class TeileLeiste : IFingerFeld {
    int IFingerFeld.Wisch(Point p, Vector weg) { return RandBei(p.X) >= 0 || Bei(p.X) == Wahl && Wahl >= 0 ? 1 : 2; }
    void IFingerFeld.Geschoben(Vector um) { z.Ab -= um.X / z.Schlag; z.Halte(); } bool IFingerFeld.Spreizt(Point mitte, double f) { if (f != 1) z.Zoome(f, mitte.X + z.Kopf); return true; } void IFingerFeld.Zurueck() { zug = 0; Eingabe.Fange(null); InvalidateVisual(); }
}
#endif
}
