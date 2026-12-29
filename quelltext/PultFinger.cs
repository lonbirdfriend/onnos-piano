// Maus und Finger auf dem Brett. Eine Kachel antwortet schon beim Runterdrücken. Wird daraus ein Ziehen oder langes Drücken, nimmt sie die Bestellung zurück
// Jeder Finger hat seinen eigenen Griff, mehrere zugleich gehen immer. Steht noch alles still, wartet der erste Ton einen Wimpernschlag: Beim Ziehen bleibt es dann leise
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Klavier {
partial class Brett {
    class Griff { public int Id; public Point Ab, Jetzt; public double Seit, Wert, X0, Y0; public Stelle O; public bool Finger, Bewegt, Lang, Zieht, Rollt, Bestellt, Getippt, Fremd, StandStill, Regelt; public int AltAn, AltSoll; }
    readonly Dictionary<int, Griff> griffe = new Dictionary<int, Griff>(); readonly List<Griff> durch = new List<Griff>(); bool zieht; Stelle ueber; Point? maus; Stelle mausBei; string mausSig;
    const double Halten = .48, Leise = .085;
    static bool Gleich(Stelle a, Stelle c) { return a.W == c.W && a.S == c.S && a.R == c.R; } Baustein Da(Stelle o) { return o.W != Was.Kachel || o.S >= Sp || o.R >= Re ? null : kachel[o.S, o.R]; } public bool Greift { get { return griffe.Count > 0; } }
    // So heißt eine Stelle beim Anlernen
    public static string Heisst(Stelle o) { return o.W == Was.Kachel ? "k|" + o.S + "|" + o.R : o.W == Was.Szene ? "s|" + o.R : o.W == Was.AllesAus ? "aus" : o.W == Was.Laut ? "laut|" + o.S : o.W == Was.Stumm ? "stumm|" + o.S : null; }

    public void Runter(int id, Point q, bool finger) {
        if (version != s.Version || dreckig) Takt(jetzt); var o = Bei(q); if (Lernt != null) { var name = Heisst(o); if (Lernt(name)) return; } var g = new Griff { Id = id, Ab = q, Jetzt = q, Seit = jetzt, O = o, Finger = finger, X0 = AbX, Y0 = AbY }; griffe[id] = g; if (Angefasst != null) Angefasst();
        if (o.W == Was.Kachel && Da(o) != null) { if (!Darf(o.S)) g.Fremd = true; else { g.AltAn = p.An(o.S); g.AltSoll = p.Soll(o.S); g.StandStill = !s.Spielt && !Enumerable.Range(0, n).Any(i => p.Soll(i) != -2); if (g.StandStill) { g.Bestellt = true; bestellt[o.S] = o.R; } else { p.Tippe(o.S, o.R); g.Getippt = true; } version = -1; } }
        else if (o.W == Was.Szene) { if (p.HatWas(o.R)) { p.Starte(o.R); if (ladeText != null && Lade.W == Was.Szene) LadeFertig(); } } else if (o.W == Was.AllesAus) { if (s.Spielt) p.AllesAus(); } else if (o.W == Was.Laut && Darf(o.S)) g.Wert = s.Spuren[o.S].Laut; else if (o.W == Was.Stumm || o.W == Was.Allein || o.W == Was.Laut) { if (!Darf(o.S)) g.Fremd = true; } UnterMaus(); }
    void LadeFertig() { if (Eingeladen != null) Eingeladen(Lade); } public Action<Stelle> Eingeladen;
    void Los(Griff g) { if (!g.Bestellt) return; g.Bestellt = false; if (bestellt[g.O.S] == g.O.R) bestellt[g.O.S] = -1; if (Da(g.O) == null) return; p.Tippe(g.O.S, g.O.R); g.Getippt = true; version = -1; }
    // Doch kein Tippen: so, wie es vorher war
    void Zuruecknehmen(Griff g) {
        int i = g.O.S; if (g.Bestellt) { g.Bestellt = false; if (bestellt[i] == g.O.R) bestellt[i] = -1; } else if (g.Getippt) { g.Getippt = false; if (g.StandStill && g.AltAn < 0) { bool andere = Enumerable.Range(0, n).Any(k => k != i && (p.An(k) >= 0 || p.Soll(k) >= 0)); if (andere) { if (p.An(i) == g.O.R) p.Schalte(i, -1); else p.Tippe(i, g.O.R); } else s.Halt(); } else if (p.An(i) == g.AltAn) { if (p.Soll(i) == g.O.R) p.Tippe(i, g.O.R); else if (p.Soll(i) == -1) p.Tippe(i, -1); /* läuft einfach weiter, ohne neu anzufangen */ } else p.Schalte(i, g.AltAn); } version = -1; }

    public void Rueber(int id, Point q) {
        Griff g; if (!griffe.TryGetValue(id, out g)) { maus = q; UnterMaus(); return; } g.Jetzt = q; var weg = q - g.Ab; double ab = g.Finger ? Math.Max(13, Daumen.Mass(13, 12)) : 7; if (g.Lang || g.Fremd && !g.Rollt && !(g.Finger && Rollbar)) return;
        if (g.O.W == Was.Laut && !g.Fremd) { if (!g.Regelt && Math.Abs(weg.X) < 3) return; if (!g.Regelt) { g.Regelt = true; Vorher(); } double breit; Bahn(g.O.S, out breit); s.Spuren[g.O.S].Laut = Math.Round(Math.Max(0, Math.Min(1.3, g.Wert + (weg.X - Math.Sign(weg.X) * 3) / Math.Max(70, breit) * 1.3)), 3); s.Regle(); KopfMalen(g.O.S, KopfJetzt(g.O.S)); return; }
        if (!g.Bewegt) { if (weg.Length < ab) return; g.Bewegt = true; bool voll = g.O.W == Was.Kachel && Da(g.O) != null; if (g.Finger && Rollbar && jetzt - g.Seit < .3) g.Rollt = true; else if (voll && !Buehne && !g.Fremd && !zieht) { g.Zieht = zieht = true; Cursor = Cursors.SizeAll; } if ((g.Rollt || g.Zieht) && voll && !g.Fremd) Zuruecknehmen(g); if (g.Zieht) LadeSetzen(); }
        if (g.Rollt) { Rolle(g.X0 - weg.X - AbX, g.Y0 - weg.Y - AbY); return; } if (g.Zieht) ZugMalen(g); }
    public void Rolle(double um, double runter) { double ax = AbX, ay = AbY; AbX = Math.Max(0, Math.Min(MaxX, AbX + um)); AbY = Math.Max(0, Math.Min(MaxY, AbY + runter)); if (ax != AbX || ay != AbY) { Gerollt(); mausSig = null; } }
    // Liegt eine Zeile außerhalb, rollt das Brett zu ihr
    public void InsBild(int spur, int reihe) { if (version != s.Version || dreckig) Takt(jetzt); if (spur >= n || reihe >= reihen) return; var o = Ort(spur, reihe); double dx = o.X < 0 ? o.X : o.Right > w - szB - L ? Math.Min(o.X, o.Right - (w - szB - L)) : 0, dy = o.Y < kopf + L ? o.Y - kopf - L : o.Bottom > h ? o.Bottom - h : 0; if (dx != 0 || dy != 0) Rolle(dx, dy); }

    void ZugMalen(Griff g) {
        var q = Da(g.O); if (q == null) return; var z = Bei(g.Jetzt); if (z.W != Was.Kachel || !Darf(z.S)) z = new Stelle(); ueber = z; using (var d = unterMaus.RenderOpen()) { if (z.W == Was.Kachel) d.DrawRoundedRectangle(F.B("#33FFFFFF"), Stift(Brushes.White, 3), Ort(z.S, z.R), 13, 13); var o = Ort(g.O.S, g.O.R); if (!Gleich(z, g.O)) d.DrawRoundedRectangle(F.B("#8C0B1420"), null, o, 12, 12); } mausSig = null;
        double bb = b[g.O.S], griffX = g.Ab.X - Ort(g.O.S, g.O.R).X, griffY = g.Ab.Y - (kopf + L + g.O.R * (zeile + L) - g.Y0); if (!geistDa) { geistDa = true; using (var d = ziel.RenderOpen()) { d.DrawRoundedRectangle(schatten, null, new Rect(3, 7, bb, zeile), 13, 13); Kachelbild(d, q, FarbeVon(q), Z.Laeuft, bb, zeile, null); } } ziel.Opacity = .92; ziel.Offset = new Vector(g.Jetzt.X - griffX, g.Jetzt.Y - griffY - 4); } bool geistDa;
    void ZugEnde() { zieht = geistDa = false; Cursor = Cursors.Hand; using (ziel.RenderOpen()) { } using (unterMaus.RenderOpen()) { } mausSig = null; ueber = new Stelle(); LadeSetzen(); }

    public void Hoch(int id, Point q) {
        Griff g; if (!griffe.TryGetValue(id, out g)) return; griffe.Remove(id); g.Jetzt = q; if (g.Zieht) { var von = Da(g.O); var z = ueber; bool strg = Kopieren; ZugEnde(); if (von != null && z.W == Was.Kachel && !Gleich(z, g.O)) { Vorher(); if (strg) { var neu = s.Zweiter(von); p.Weg(z.S, z.R); neu.Spur = z.S; neu.Start = z.R * Studio.Pult.Fach; s.Bausteine.Add(neu); } else p.Setze(von, z.S, z.R); Nachher(); } UnterMaus(); return; }
        if (g.Rollt || g.Lang) { UnterMaus(); return; } if (g.Regelt) { if (Reglerlos != null) Reglerlos(true); UnterMaus(); return; } if (g.Bestellt) Los(g); if (g.Getippt && ladeText != null && Gleich(Lade, g.O)) LadeFertig(); if (g.Fremd) { if (NeinDanke != null) NeinDanke(g.O.S); return; }
        var o = Bei(q); if (!Gleich(o, g.O)) { UnterMaus(); return; } if (o.W == Was.Kachel && Da(o) == null) { if (Buehne) return; if (!Darf(o.S)) { if (NeinDanke != null) NeinDanke(o.S); return; } var r = Ort(o.S, o.R); Leere(o.S, o.R, new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); }
        else if (o.W == Was.Kopf) { if (!Darf(o.S)) { if (NeinDanke != null) NeinDanke(o.S); } else KopfMenue(o.S, new Point(KopfOrt(o.S).X + 8, kopf + 2)); } else if (o.W == Was.Stumm) { Vorher(); s.Stumm(o.S, !s.Spuren[o.S].Stumm); Nachher(); } else if (o.W == Was.Allein) { Vorher(); s.SetzeSolo(o.S, !s.Spuren[o.S].Solo); Nachher(); }
        else if (o.W == Was.SzeneMehr) SzeneMenue(o.R, new Point(w - 10, SzeneOrt(o.R).Y + 6)); else if (o.W == Was.Wuerfel) Wuerfel(o.R); else if (o.W == Was.SpurDazu) Dazu(); else if (o.W == Was.ZeileDazu) { Mehr = Math.Min(Re, reihen + 1); Frisch(); Takt(jetzt); Rolle(0, 999); } UnterMaus(); }
    public bool TestStrg; bool Kopieren { get { return Program.Test ? TestStrg : (Keyboard.Modifiers & ModifierKeys.Control) != 0; } }
    public void Abbruch(int id) { Griff g; if (!griffe.TryGetValue(id, out g)) return; griffe.Remove(id); if (g.Zieht) ZugEnde(); if (g.Bestellt) Los(g); if (g.Regelt && Reglerlos != null) Reglerlos(true); }
    public void Rechts(Point q) { var o = Bei(q); if (Buehne) return; if (o.W == Was.Kachel) { if (!Darf(o.S)) { if (Da(o) != null && NimmDie != null) NimmDie(o.S, o.R); } else Menue(o.S, o.R, q); } else if (o.W == Was.Szene || o.W == Was.SzeneMehr || o.W == Was.Wuerfel) SzeneMenue(o.R, q); else if ((o.W == Was.Kopf || o.W == Was.Laut || o.W == Was.Stumm || o.W == Was.Allein) && Darf(o.S)) KopfMenue(o.S, q); }
    // Was mit der Zeit geschieht: der erste Ton und langes Drücken
    void GriffeTakt() {
        if (griffe.Count == 0) return; durch.Clear(); durch.AddRange(griffe.Values); foreach (var g in durch) { double da = jetzt - g.Seit; if (g.Bestellt && da >= Leise) Los(g); if (g.Bewegt || g.Lang || Buehne || da < Halten) continue; if (g.O.W == Was.Kachel && Da(g.O) != null) { g.Lang = true; if (g.Fremd) { if (NimmDie != null) NimmDie(g.O.S, g.O.R); } else { Zuruecknehmen(g); Menue(g.O.S, g.O.R, g.Jetzt); } } else if (g.O.W == Was.Kachel && Darf(g.O.S)) { g.Lang = true; Menue(g.O.S, g.O.R, g.Jetzt); } else if (g.O.W == Was.Kopf && !g.Fremd && Darf(g.O.S)) { g.Lang = true; KopfMenue(g.O.S, g.Jetzt); } } }

    // Unter der Maus wird heller, was man antippen kann
    void UnterMaus() {
        if (zieht) return; var o = maus == null || Daumen.Da ? new Stelle() : Bei(maus.Value); mausBei = o; var g = griffe.Values.FirstOrDefault(); bool ab = g != null && !g.Rollt && !g.Lang; if (ab) o = g.O; var sig1 = o.W + "|" + o.S + "|" + o.R + ab + AbX + "|" + AbY; if (sig1 == mausSig) return; mausSig = sig1; using (var d = unterMaus.RenderOpen()) {
            Rect r; double my = kopf - 21; if (o.W == Was.Kachel) r = Ort(o.S, o.R); else if (o.W == Was.Szene) r = SzeneOrt(o.R); else if (o.W == Was.AllesAus) r = Alles_; else if (o.W == Was.SpurDazu) { r = PlusOrt(true); r.Height = kopf; } else if (o.W == Was.ZeileDazu) { r = PlusOrt(false); r.Width = Math.Min(r.Width, w - szB - L); } else if (o.W == Was.Kopf) r = KopfOrt(o.S); else if (o.W == Was.Stumm && kopf >= 60) r = new Rect(KopfOrt(o.S).X + 3, my - 17, Knopfbreite(o.S) - 4, 34); else if (o.W == Was.Allein) r = new Rect(KopfOrt(o.S).Right - Knopfbreite(o.S) + 1, my - 17, Knopfbreite(o.S) - 4, 34); else if (o.W == Was.SzeneMehr || o.W == Was.Wuerfel) { r = SzeneOrt(o.R); bool wu = WuerfelWo == 1, neben = WuerfelWo == 2, wf = o.W == Was.Wuerfel; double br = neben ? MehrB / 2 : MehrB; r = new Rect(r.Right - (neben && wf ? MehrB : br) + 2, r.Y + (wf && wu ? r.Height / 2 : 0) + 3, br - 5, (wu ? r.Height / 2 : r.Height) - 6); } else return;
            if (r.Y < -1 || r.Width < 4) return; d.PushClip(F.Kasten(new Rect(0, o.W == Was.Kachel || o.W == Was.Szene || o.W == Was.ZeileDazu ? kopf + L - 3 : 0, w, h))); d.DrawRoundedRectangle(F.Pinsel(Color.FromArgb((byte)(ab ? 46 : 16), 255, 255, 255)), Stift(F.Pinsel(Color.FromArgb((byte)(ab ? 200 : 90), 255, 255, 255)), 1.5), new Rect(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 12, 12); d.Pop(); } }

    // ---------- Von außen ----------
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null) return; CaptureMouse(); maus = e.GetPosition(this); Runter(-1, e.GetPosition(this), false); }
    protected override void OnMouseMove(MouseEventArgs e) { if (Program.Test || e.StylusDevice != null) return; maus = e.GetPosition(this); Rueber(-1, maus.Value); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice != null) return; var q = e.GetPosition(this); Hoch(-1, q); ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Abbruch(-1); } protected override void OnMouseLeave(MouseEventArgs e) { maus = null; UnterMaus(); }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (e.StylusDevice == null) Rechts(e.GetPosition(this)); }
    protected override void OnMouseWheel(MouseWheelEventArgs e) { e.Handled = true; bool quer = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 || MaxY < 1; Rolle(quer ? -e.Delta * .6 : 0, quer ? 0 : -e.Delta * .6); }
    protected override void OnTouchDown(TouchEventArgs e) { CaptureTouch(e.TouchDevice); Runter(e.TouchDevice.Id, e.GetTouchPoint(this).Position, true); e.Handled = true; }
    protected override void OnTouchMove(TouchEventArgs e) { if (griffe.ContainsKey(e.TouchDevice.Id)) Rueber(e.TouchDevice.Id, e.GetTouchPoint(this).Position); e.Handled = true; }
    protected override void OnTouchUp(TouchEventArgs e) { Hoch(e.TouchDevice.Id, e.GetTouchPoint(this).Position); ReleaseTouchCapture(e.TouchDevice); e.Handled = true; }
}
}
