// Die Noten eines Bausteins zum Anfassen: setzen, ziehen, länger machen, löschen, kopieren. Zeigt den ganzen Baustein so, wie er klingt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klavier {
partial class NotenFeld : FrameworkElement {
    public const double Lineal = 17, Balken = 9; readonly Studio s; readonly DrawingVisual strich = new DrawingVisual(); public Baustein B; public Muster Bild; public readonly HashSet<LNote> Wahl = new HashSet<LNote>(); // Bild: das Muster selbst oder, solange noch nichts geändert ist, eine geebnete Kopie davon
    public bool Alle, Halb, TestStrg; public Action Geaendert; public Action<string> Sagt; public Action<Point> Menue; public double Ab, Schlag = 40, Tief; int[] hoehen = new int[0]; string[] namen = new string[0]; bool gepasst; double letzte = .5; Action still; readonly DispatcherTimer ruhe = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
    public NotenFeld(Studio s) { this.s = s; ClipToBounds = true; Focusable = false; AddVisualChild(strich); ruhe.Tick += (o, e) => Still(); Unloaded += (o, e) => Still(); SizeChanged += (o, e) => { if (!gepasst && ActualWidth > 100) { gepasst = true; Passe(); } else if (e.PreviousSize.Height > 0) Tief += (e.PreviousSize.Height - e.NewSize.Height) / 2; Halte(); }; }
    protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return strich; }
    protected override HitTestResult HitTestCore(PointHitTestParameters p) { return new PointHitTestResult(this, p.HitPoint); }
    public double Rand { get { return Bild != null && (Bild.Beat || Bild.IstKlang) ? 96 : 40; } } double Breite { get { return Math.Max(10, ActualWidth - Rand); } } double Unten { get { return Eng ? Balken : 0; } } bool Eng { get { return B != null && Schlag * B.Lang > Breite + 1; } } double Hoch_ { get { return Math.Max(10, ActualHeight - Lineal - Unten); } }
    public double Zeile { get { return Math.Max(Daumen.Hat ? 22 : Bild != null && Bild.Beat ? 13 : 15, Math.Min(26, Hoch_ / Math.Max(1, hoehen.Length))); } } public double Ort(double t) { return Rand + (t - Ab) * Schlag; } double Zeit(double x) { return (x - Rand) / Schlag + Ab; } public int[] Hoehen { get { return hoehen; } }
    public Point Bei(double t, int hoehe) { return new Point(Ort(t), Lineal + (Array.IndexOf(hoehen, hoehe) + .5) * Zeile - Tief); } // Mitte der Zeile, für den Selbsttest
    int ZeileBei(double y) { int n = (int)Math.Floor((y - Lineal + Tief) / Zeile); return y < Lineal || y > ActualHeight - Unten || n < 0 || n >= hoehen.Length ? -1 : n; }

    // Anderer Baustein oder derselbe nach einer Änderung von außen
    public void Nimm(Baustein b) {
        bool neu = b != B; B = b; var alt = Bild; if (s.Selbst(b, Alle)) Bild = b.M; else if (neu || Bild == b.M || quelle != b.M || quelleArt != Art(b)) Bild = s.Eben(b); quelle = b.M; quelleArt = Art(b); if (Bild != alt) { var w = alt == null ? new List<LNote>() : Wahl.ToList(); Wahl.Clear(); if (!neu) foreach (var x in w) { var n = Bild.Noten.FirstOrDefault(y => y.T == x.T && y.M == x.M); if (n != null) Wahl.Add(n); } } else Wahl.RemoveWhere(x => !Bild.Noten.Contains(x));
        if (zug == 0) Zeilen(); if (neu && gepasst) Passe(); Halte(); }
    Muster quelle; string quelleArt; string Art(Baustein b) { return b.Stufen + "|" + b.Start + "|" + b.Lang + "|" + s.Tonart + "|" + s.Klingt(b).Name + "|" + (b.Fein == null ? "" : b.Fein.Ab + "|" + b.Fein.Tempo + "|" + b.Fein.Rueck + "|" + b.Fein.Dauer) + string.Join("", s.Harmonie.Select(x => x.ToString()).ToArray()); }
    static readonly bool[] weiss = { true, false, true, false, true, true, false, true, false, true, false, true };
    // Zeilen: beim Schlagzeug die Trommeln, sonst die Töne, die zum Song passen, und dazu jeder andere, der vorkommt
    void Zeilen() {
        if (Bild.Beat) { var l = StudioKasten.Zeilen.ToList(); foreach (var x in Bild.Noten.Select(n => n.M).Distinct().Where(x => l.All(y => y.Key != x)).OrderBy(x => x)) l.Insert(0, new KeyValuePair<int, string>(x, Fenster.Trommel(x))); hoehen = l.Select(x => x.Key).ToArray(); namen = l.Select(x => x.Value).ToArray(); return; }
        if (Bild.IstKlang) { hoehen = new[] { 72, 71, 69, 67, 65, 64, 62, 60 }; namen = hoehen.Select((x, i) => Spr.F("Schnipsel {0}", 8 - i)).ToArray(); return; }
        double mitte = hoehen.Length == 0 ? -1 : MitteHoehe(); int hoch = s.Verschub(Bild, s.Klingt(B)); var da = new HashSet<int>(Stellen().Select(x => x.Hoehe)); hoehen = Enumerable.Range(0, 128).Where(h => h > 20 && h < 109 && (Halb || weiss[((h - hoch) % 12 + 12) % 12]) || da.Contains(h)).Reverse().ToArray(); namen = hoehen.Select(h => s.Tonart == 0 ? Ton.Name(h) : Notenblatt.NameIn(h, s.Vorzeichen)).ToArray(); if (mitte > 0) Zeige(mitte); }
    double MitteHoehe() { return hoehen[Math.Max(0, Math.Min(hoehen.Length - 1, (int)((Tief + Hoch_ / 2) / Zeile)))]; } void Zeige(double hoehe) { int i = 0; while (i < hoehen.Length - 1 && hoehen[i] > hoehe) i++; Tief = (i + .5) * Zeile - Hoch_ / 2; }
    // Jede Note an jeder Stelle, an der sie klingt
    struct Stelle { public LNote N; public double T, D; public int Hoehe, Runde; }
    IEnumerable<Stelle> Stellen() { for (int r = 0; r * Bild.Lang < B.Lang - 1e-6; r++) foreach (var n in Bild.Noten) { double t = r * Bild.Lang + n.T; if (t < B.Lang - 1e-6) yield return new Stelle { N = n, T = t, D = Math.Min(Bild.Beat ? .25 : n.D, B.Lang - t), Hoehe = s.Hoehe(Bild, n, B, t), Runde = r }; } }
    public bool Wiederholt { get { return Bild.Lang < B.Lang - 1e-6; } } public bool Haelt { get { return zug != 0; } }
    public void Passe() { Schlag = Math.Max(36, Breite / B.Lang); Ab = 0; var l = Stellen().Select(x => x.Hoehe).ToList(); if (!Bild.Beat && !Bild.IstKlang) Zeige(l.Count == 0 ? 69 : (l.Min() + l.Max()) / 2.0); Halte(); }
    public void Halte() { if (B == null || Bild == null) return; Schlag = Math.Max(Schlag, Breite / B.Lang); Ab = Math.Max(0, Math.Min(B.Lang - Breite / Schlag, Ab)); Tief = Math.Max(0, Math.Min(hoehen.Length * Zeile - Hoch_, Tief)); InvalidateVisual(); }
    void Rolle(double t) { if (Ort(t) < Rand || Ort(t) > ActualWidth - 20) { Ab = Math.Floor(t / 4) * 4; Halte(); } }

    protected override void OnRender(DrawingContext d) {
        double w = ActualWidth, h = ActualHeight, k = Rand, z = Zeile, unten = h - Unten; if (w < k + 30 || h < 40 || B == null || Bild == null) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); var c = StudioPakete.Farbe(Bild, s.Klingt(B)); int hoch = s.Verschub(Bild, s.Klingt(B)); bool ton = !Bild.Beat && !Bild.IstKlang;
        d.PushClip(F.Kasten(new Rect(0, Lineal, w, unten - Lineal))); double rechts = Math.Min(w, Ort(B.Lang));
        for (int i = Math.Max(0, (int)(Tief / z)); i < hoehen.Length && Lineal + i * z - Tief < unten; i++) { double y = Lineal + i * z - Tief; int g = ((hoehen[i] - hoch) % 12 + 12) % 12; bool grund = ton && g == 0; d.DrawRectangle(ton && !weiss[g] ? F.B("#0F1A26") : i % 2 == 0 ? F.B("#1D3043") : F.B("#1A2B3D"), null, new Rect(k, y, rechts - k, z - 1)); if (grund) d.DrawRectangle(F.Zart(F.Sonne, .07), null, new Rect(k, y, rechts - k, z - 1)); F.Schreibe(d, namen[i], 3, y + z / 2, Math.Min(13, z * .72), grund ? F.Sonne : F.Text2, false); }
        d.PushClip(F.Kasten(new Rect(k, Lineal, w - k, unten - Lineal))); double fein = Schlag / 4; for (int j = (int)(Ab * 4); j <= B.Lang * 4 + .01 && Ort(j / 4.0) < w; j++) { bool takt = j % 16 == 0, viertel = j % 4 == 0; if (!viertel && fein < 7) continue; d.DrawRectangle(takt ? F.B("#4C667F") : viertel ? F.B("#2F475D") : F.B("#16273A"), null, new Rect(Ort(j / 4.0) - .5, Lineal, 1, unten - Lineal)); }
        var voll = F.Pinsel(c); var zart = F.Pinsel(F.Misch(c, F.cFlaeche, .42)); var hell = new Pen(F.Text, 2);
        foreach (var x in Stellen()) { int i = Array.IndexOf(hoehen, x.Hoehe); if (i < 0) continue; var r = Kasten(x, i); if (r.Right < k || r.X > w || r.Bottom < Lineal || r.Y > unten) continue; bool an = Wahl.Contains(x.N); if (x.Runde > 0) d.PushOpacity(.62); d.DrawRoundedRectangle(x.N.V < 75 ? zart : voll, an ? hell : null, r, 3.5, 3.5); if (!Bild.Beat && r.Width > 14) d.DrawRectangle(F.B("#660B1420"), null, new Rect(r.Right - 4.5, r.Y + 3.5, 1.5, Math.Max(1, r.Height - 7))); if (x.Runde > 0) d.Pop(); }
        for (int r = 1; r * Bild.Lang < B.Lang - 1e-6; r++) d.DrawRectangle(F.Zart(F.Sonne, .55), null, new Rect(Ort(r * Bild.Lang) - 1, Lineal, 2, unten - Lineal)); // ab hier fängt es wieder von vorn an
        if (zug == 5) d.DrawRectangle(F.B("#22FFFFFF"), new Pen(F.Text2, 1), new Rect(ab, bis)); if (Bild.Noten.Count == 0) F.Schreibe(d, Spr.T("Klick hinein, und da ist ein Ton"), k + (rechts - k) / 2, Lineal + (unten - Lineal) / 2, 16, F.Text2); d.Pop(); d.Pop();
        d.PushClip(F.Kasten(new Rect(k, 0, w - k, h))); d.DrawRoundedRectangle(F.Flaeche, null, new Rect(k, 0, rechts - k, Lineal - 2), 5, 5); for (int t = (int)(Ab / 4); t * 4 < B.Lang; t++) F.Schreibe(d, ((s.P == null ? Math.Floor(B.Start / 4) : 0) + t + 1).ToString(), Ort(t * 4) + 5, Lineal / 2 - 1, 11, F.Text2, false); d.Pop();
        if (Eng) { d.DrawRoundedRectangle(F.Flaeche, null, new Rect(k, h - 7, w - k, 6), 3, 3); d.DrawRoundedRectangle(F.B("#5D7183"), null, new Rect(k + Ab / B.Lang * Breite, h - 7, Breite / Schlag / B.Lang * Breite, 6), 3, 3); } }
    Rect Kasten(Stelle x, int zeile) { return new Rect(Ort(x.T) + 1, Lineal + zeile * Zeile - Tief + 1, Math.Max(5, x.D * Schlag - 2), Math.Max(4, Zeile - 3)); }
    // Jedes Bild: der Strich, und beim Dazuspielen die Töne, die gerade gedrückt sind
    public void Takt() {
        if (B == null || Bild == null || ActualWidth < 60) return; double p = s.P == null ? s.Pos - B.Start : s.P.An(B.Spur) == Studio.Pult.Reihe(B) ? s.P.Stand(B.Spur) * B.Lang : -1; bool drin = p >= -1e-6 && p <= B.Lang + 1e-6; if (drin && s.Spielt && zug == 0 && (Ort(p) > ActualWidth - 12 || Ort(p) < Rand)) { Ab = Math.Floor(p / 4) * 4; Halte(); } var l = s.Dazu == B ? s.DazuGedrueckt() : null;
        if (l != null && zug == 0) foreach (var n in l) { int i = Array.IndexOf(hoehen, n.M); double y = i * Zeile - Tief; if (i >= 0 && (y < 0 || y > Hoch_ - Zeile)) { Tief = (i + .5) * Zeile - Hoch_ / 2; Halte(); } } // was gespielt wird, soll auch zu sehen sein
        using (var d = strich.RenderOpen()) { if (l != null) foreach (var n in l) { int i = Array.IndexOf(hoehen, n.M); double y = i >= 0 ? Lineal + i * Zeile - Tief : -99; if (y > Lineal - Zeile && y < ActualHeight) d.DrawRoundedRectangle(F.Falsch, null, new Rect(Ort(n.T) + 1, y + 1, Math.Max(5, n.D * Schlag - 2), Zeile - 3), 3.5, 3.5); } double x = Ort(p); if (drin && x >= Rand - 1 && x < ActualWidth) d.DrawRectangle(F.Text, null, new Rect(x - 1, 2, 2, ActualHeight - Unten - 2)); } }

    // ---------- Vorhören ----------
    void Still() { ruhe.Stop(); if (still != null) { var a = still; still = null; a(); } }
    void Tippe(int hoehe, int v = 96) { Still(); still = s.Tippe(B, hoehe, v); ruhe.Start(); }

    // ---------- Maus ----------
    // zug: 1 Note gedrückt, 2 verschieben, 3 Länge, 4 gerade gesetzt, 5 Rahmen, 6 Schläge malen, 7 Schläge wegwischen, 8 Zeitleiste, 9 Rollbalken
    int zug, runde, zelle; Point ab, bis; bool geaendert; LNote neu; List<Alt> alte = new List<Alt>(); class Alt { public LNote N; public double T, D; public int M, Zeile, Hoehe; }
    bool Dazu { get { return TestStrg || (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0; } }
    bool Finde(Point p, out Stelle s1, out bool rand) { s1 = default(Stelle); rand = false; bool da = false; int z = ZeileBei(p.Y); if (z < 0 || p.X < Rand) return false; foreach (var x in Stellen()) { if (x.Hoehe != hoehen[z]) continue; var r = Kasten(x, z); if (p.X < r.X - 1 || p.X > r.Right + 1) continue; da = true; s1 = x; rand = !Bild.Beat && r.Right - p.X < Math.Min(Daumen.Mass(9, 14), r.Width * .35); } return da; }
    // Vor der ersten Änderung eines Handgriffs: ein Schritt zurück, und das Muster ist ab jetzt ein eigenes
    void Fang() { if (geaendert) return; geaendert = true; s.Merke(); Bild = s.Baue(B, Alle, Bild); quelle = B.M; }
    void Nach() { Bild.Bild = null; s.Neu(); InvalidateVisual(); if (Geaendert != null) Geaendert(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Runter(e.GetPosition(this), e.ClickCount); if (zug != 0) CaptureMouse(); }
    protected override void OnMouseMove(MouseEventArgs e) { if (!Program.Test) Rueber(e.GetPosition(this)); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; Hoch(e.GetPosition(this)); }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (zug != 0) return; var p = e.GetPosition(this); Stelle x; bool r; if (Finde(p, out x, out r) && !Wahl.Contains(x.N)) { Wahl.Clear(); Wahl.Add(x.N); InvalidateVisual(); } if (Menue != null) Menue(p); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { if (zug != 0) Hoch(bis); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; double n = e.Delta / 120.0; if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { double x = e.GetPosition(this).X, t = Zeit(x); Schlag = Math.Min(160, Schlag * (n > 0 ? 1.2 : 1 / 1.2)); Schlag = Math.Max(24, Schlag); Ab = t - (x - Rand) / Schlag; } else if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 || hoehen.Length * Zeile <= Hoch_ + 1) Ab -= n * 60 / Schlag; else Tief -= n * Zeile * 3; Halte(); }
    // Mit Punkten statt Ereignissen, damit der Selbsttest dieselben Wege geht
    public void Runter(Point p, int klicks = 1) {
        if (B == null || zug != 0) return; ab = bis = p; geaendert = false; if (Eng && p.Y > ActualHeight - Balken) { zug = 9; Rueber(p); return; } if (p.Y < Lineal) { if (p.X >= Rand) { zug = 8; Rueber(p); } return; }
        int z = ZeileBei(p.Y); if (z < 0) return; if (p.X < Rand) { Tippe(hoehen[z]); return; } double t = Zeit(p.X); if (t >= B.Lang) return; Stelle x; bool rand; bool da = Finde(p, out x, out rand); if (da && Dazu) { if (!Wahl.Remove(x.N)) Wahl.Add(x.N); InvalidateVisual(); return; } if (Dazu) { zug = 5; return; }
        if (da && klicks == 2 && !Bild.Beat) { if (x.N == neu && Environment.TickCount - neuUm < 700) return; /* der erste Klick hat ihn gerade gesetzt */ Wahl.Clear(); Wahl.Add(x.N); Loesche(); return; } if (Bild.Beat && !(da && Wahl.Contains(x.N))) { Wahl.Clear(); zug = da ? 7 : 6; zelle = -1; Male(p); return; }
        if (da) { if (!Wahl.Contains(x.N)) { Wahl.Clear(); Wahl.Add(x.N); } runde = x.Runde; alte = Wahl.Select(n => { int ho = s.Hoehe(Bild, n, B, runde * Bild.Lang + n.T); return new Alt { N = n, T = n.T, D = n.D, M = n.M, Hoehe = ho, Zeile = Array.IndexOf(hoehen, ho) }; }).ToList(); zug = rand ? 3 : 1; if (!rand) Tippe(x.Hoehe, x.N.V); InvalidateVisual(); return; }
        Fang(); t = Math.Floor(t * 4 + 1e-6) / 4; double frei = B.Lang - t; neu = s.Lege(Bild, B, t, Math.Min(letzte, frei), hoehen[z], 96); Wahl.Clear(); Wahl.Add(neu); neuUm = Environment.TickCount; zug = 4; Tippe(hoehen[z]); Nach(); }
    void Male(Point p) {
        int z = ZeileBei(p.Y); double t = Math.Floor(Zeit(p.X) * 4) / 4; if (z < 0 || t < 0 || t >= B.Lang) return; int c = z * 4096 + (int)(t * 4); if (c == zelle) return; zelle = c; var da = Stellen().Where(x => x.Hoehe == hoehen[z] && x.T > t - .06 && x.T < t + .19).Select(x => x.N).ToList(); if (zug == 7) { if (da.Count == 0) return; Fang(); foreach (var n in da) Bild.Noten.Remove(n); } else { if (da.Count > 0) return; Fang(); s.Lege(Bild, B, t, .25, hoehen[z], 100); Tippe(hoehen[z], 100); } Nach(); }
    public void Rueber(Point p) {
        if (B == null) return; bis = p; Zeiger = p; if (zug == 0) { Stelle x; bool r; Cursor = p.Y < Lineal ? Cursors.Hand : Finde(p, out x, out r) ? r ? Cursors.SizeWE : Bild.Beat && !Wahl.Contains(x.N) ? Cursors.Hand : Cursors.SizeAll : p.X < Rand ? Cursors.Hand : Cursors.Pen; return; }
        if (zug == 9) { Ab = (p.X - Rand) / Breite * B.Lang - Breite / Schlag / 2; Halte(); return; } if (zug == 8) { double st = B.Start + Math.Max(0, Math.Min(B.Lang - .25, Math.Floor(Zeit(p.X) * 4) / 4)); if (st != strichAuf) { strichAuf = st; s.Springe(st); } return; } if (zug == 6 || zug == 7) { Male(p); return; } if (zug == 5) { InvalidateVisual(); return; }
        if (zug == 4) { if (Math.Abs(p.X - ab.X) < 5) return; double d = Math.Max(.25, Math.Min(Bild.Lang - neu.T, Math.Floor(Zeit(p.X) * 4) / 4 + .25 - Math.Floor(Zeit(ab.X) * 4 + 1e-6) / 4)); if (d != neu.D) { neu.D = d; Nach(); } return; }
        double weit = Math.Round((p.X - ab.X) / Schlag * 4) / 4; if (zug == 3) { if (weit == 0 && !geaendert) return; Fang(); foreach (var a in alte) a.N.D = Math.Max(.25, Math.Min(Math.Max(Bild.Lang, B.Lang) - a.T, a.D + weit)); Nach(); return; }
        if (zug == 1) { if ((p - ab).Length < 4) return; zug = 2; } int dz = (int)Math.Floor((p.Y - Lineal + Tief) / Zeile) - (int)Math.Floor((ab.Y - Lineal + Tief) / Zeile); dz = Math.Max(-alte.Min(a => a.Zeile), Math.Min(hoehen.Length - 1 - alte.Max(a => a.Zeile), dz)); weit = Math.Max(-alte.Min(a => Math.Floor(a.T * 4 + 1e-6) / 4), Math.Min(Math.Ceiling((Bild.Lang - .25 - alte.Max(a => a.T)) * 4 - 1e-6) / 4, weit)); if (weit == 0 && dz == 0 && !geaendert || weit == warWeit && dz == warZeile && geaendert) return; Fang(); if (dz != warZeile) Tippe(hoehen[alte[0].Zeile + dz], alte[0].N.V); warWeit = weit; warZeile = dz;
        foreach (var a in alte) { a.N.T = Math.Max(0, a.T + weit); int g; if (weit == 0 && dz == 0) a.N.M = a.M; else if (s.Schreib(Bild, B, runde * Bild.Lang + a.N.T, hoehen[a.Zeile + dz], a.D, out g)) a.N.M = g; } Nach(); }
    double warWeit, strichAuf = -1; int warZeile, neuUm;
    public void Hoch(Point p) {
        int z = zug; zug = 0; strichAuf = -1; warWeit = 0; warZeile = 0; if (IsMouseCaptured) ReleaseMouseCapture(); if (z == 5) { var r = new Rect(ab, p); if (r.Width + r.Height > 6) foreach (var x in Stellen()) { int i = Array.IndexOf(hoehen, x.Hoehe); if (i >= 0 && Kasten(x, i).IntersectsWith(r)) Wahl.Add(x.N); } InvalidateVisual(); return; }
        if (geaendert && (z == 2 || z == 3 || z == 4)) { foreach (var n in z == 4 ? new List<LNote> { neu } : alte.Select(a => a.N).ToList()) if (Bild.Noten.Contains(n)) Studio.Platz(Bild, n); if (z != 2 && Wahl.Count == 1) letzte = Math.Max(.25, Math.Round(Wahl.First().D * 4) / 4); Wahl.RemoveWhere(x => !Bild.Noten.Contains(x)); Nach(); } if (geaendert) { geaendert = false; Zeilen(); Halte(); } }

    // ---------- Tasten und Menü ----------
    static List<LNote> ablage = new List<LNote>(); static bool ablageBeat; static double ablageLang, ablageVon; double zuletzt = -1, strichWar = -1; LNote eingefuegt; public static bool KannEinfuegen { get { return ablage.Count > 0; } } // Tonhöhen in der Ablage sind die, die man hört
    public void Alles() { Wahl.Clear(); foreach (var n in Bild.Noten) Wahl.Add(n); InvalidateVisual(); }
    public void Loesche() { if (Leer()) return; geaendert = false; Fang(); geaendert = false; Bild.Noten.RemoveAll(Wahl.Contains); Wahl.Clear(); Zeilen(); Nach(); Halte(); }
    bool Leer() { if (Wahl.Count > 0) return false; Sagt("Klick erst einen Ton an. Mit Strg ziehst du einen Rahmen um mehrere."); return true; }
    public bool Kopiere() { if (Leer()) return false; double von = Wahl.Min(n => n.T), b = Math.Floor(von + 1e-6); ablageVon = b; ablageLang = Math.Max(1, Math.Ceiling(Wahl.Max(n => n.T + (Bild.Beat ? .25 : n.D)) - b - 1e-6)); ablageBeat = Bild.Beat; ablage = Wahl.OrderBy(n => n.T).Select(n => new LNote { T = n.T - b, D = n.D, M = s.Hoehe(Bild, n, B, n.T), V = n.V }).ToList(); zuletzt = -1; return true; }
    // Dort, wo die Maus über den Tönen steht: Der erste Ton kommt unter den Zeiger. Sonst beim Strich, wenn er in diesem Baustein steht. Beim zweiten Mal an derselben Stelle gleich dahinter
    public Point? Zeiger; double ZeigerZeit { get { if (Zeiger == null || Zeiger.Value.X < Rand || ZeileBei(Zeiger.Value.Y) < 0) return -1; double t = Math.Floor(Zeit(Zeiger.Value.X) * 4 + 1e-6) / 4; return t >= 0 && t < B.Lang ? t : -1; } } protected override void OnMouseLeave(MouseEventArgs e) { Zeiger = null; }
    public void FuegeEin() {
        if (ablage.Count == 0) { Sagt("Noch nichts kopiert. Klick einen Ton an und drück Strg+C."); return; } if (ablageBeat != Bild.Beat) { Sagt(Bild.Beat ? "Das waren Töne, hier sind Trommeln." : "Das waren Trommeln, hier sind Töne."); return; }
        double maus = ZeigerZeit; if (maus >= 0) { double hier = zuletzt >= 0 && strichWar == -2 - maus && Bild.Noten.Contains(eingefuegt) ? zuletzt : maus - ablage[0].T; if (Setz(hier)) { zuletzt = hier + ablageLang; strichWar = -2 - maus; } return; }
        double strich = Math.Round((s.Pos - B.Start) * 4) / 4, t0 = strich; bool drin = strich >= 0 && strich < B.Lang; if (!s.Spielt && zuletzt >= 0 && strich == strichWar || !drin) t0 = zuletzt >= 0 ? zuletzt : ablageVon + ablageLang; else if (!s.Spielt && Math.Abs(strich - ablageVon) < 1e-6) t0 = ablageVon + ablageLang; if (!Setz(t0)) return; zuletzt = t0 + ablageLang; strichWar = strich; }
    public void Verdoppele() { var a = ablage; bool b = ablageBeat; double l = ablageLang, v = ablageVon, z = zuletzt; if (!Kopiere()) return; Setz(ablageVon + ablageLang); ablage = a; ablageBeat = b; ablageLang = l; ablageVon = v; zuletzt = z; }
    bool Setz(double t0) { if (ablage[0].T + t0 >= B.Lang - 1e-6) { Sagt("Dahinter ist der Baustein zu Ende. Zieh ihn im Song länger, dann passt mehr hinein."); return false; } geaendert = false; Fang(); geaendert = false; Wahl.Clear(); foreach (var n in ablage) if (t0 + n.T < B.Lang - 1e-6) Wahl.Add(s.Lege(Bild, B, t0 + n.T, Math.Min(n.D, B.Lang - t0 - n.T), n.M, n.V)); Wahl.RemoveWhere(x => !Bild.Noten.Contains(x)); eingefuegt = Wahl.FirstOrDefault(); Zeilen(); Nach(); Rolle(t0); return true; }
    public void Anschlag(int v) { if (Leer()) return; geaendert = false; Fang(); geaendert = false; foreach (var n in Wahl) n.V = v; Nach(); }
    // Jede Wiederholung für sich, ab jetzt ändert ein Handgriff nur noch eine Stelle
    public void Einzeln() { geaendert = false; Fang(); geaendert = false; Studio.Ausrollen(Bild, B.Lang); Nach(); }
    public void Nenne(string n) { n = n.Replace('|', ' ').Trim(); if (n == "" || n == Bild.Name) return; geaendert = false; Fang(); geaendert = false; Bild.Name = n; Nach(); }
}
}
