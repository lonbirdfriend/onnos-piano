// Setzt aus dem Baum ein Bild zusammen: Nur was sich geändert hat, wird neu gemalt. Heraus kommt eine Zahlenfolge für seite/leinwand.js
using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

namespace System.Windows.Media {
class Spur { public Inhalt I; public int Fassung; public Matrix M; public double Deck; public Rect Ort; public int Bild; public int Ebene; } // Ebene: Prüfzahl aus allem, was darüber liegt (Schnitte, Durchsichtigkeit)
// Was die Seite können muss. In der Webfassung führt das zu JavaScript, beim Prüfen über eine Verbindung zum Browser
interface IBruecke { void Bild(float[] z, int n); void Form(int nr, float[] fuell, int nf, float[] strich, int ns, int regel); void Rezept(int nr, float[] z); void Weg(int[] nr); void BildDaten(int nr, int b, int h, byte[] bgra); void MalAuf(int nr, int b, int h, float[] z, int n); byte[] Lies(int nr, int x, int y, int b, int h); void Sag(string was, string wert); string Frag(string was, string wert);
    // Klang: siehe klang/motor.js. in_: Sekunden, bis es so weit ist. Gib: eine Datei hinüber, Hole: eine vom Server, Entpacke: Ogg oder FLAC zu [Rate, Kanäle, Samples…]
    void KlangTu(int motor, double in_, int art, int kanal, double a, double b, double c); double Klang(string was, double a, double b, double c, string s); void Gib(string was, string name, byte[] b); byte[] Hole(string weg); float[] Entpacke(byte[] b); float[] Schreib(int motor, int n); } // Schreib: gleich hier rechnen, erst alles links, dann alles rechts
static class Leinwand {
    public static IBruecke B; public static bool Unruhig = true, Alles = true; public static readonly System.Collections.Concurrent.ConcurrentQueue<int> Muell = new System.Collections.Concurrent.ConcurrentQueue<int>();
    static readonly List<Visual> letzte = new List<Visual>(), jetzt = new List<Visual>(); static int bild; static readonly List<Rect> schaden = new List<Rect>(); static readonly Schreiber z = new Schreiber();
    // ---------- Formen und Bilder anmelden ----------
    public static int FormNr(Geometry g) { if (g.Nr != 0) return g.Nr; var p = new PfadListe(); g.Pfad(p); var gr = new Griff(Freezable.NeueNr()); g.Nr = gr.Nr; g.Griff = gr; var f = Zu(p.Fuell); var s = p.Strich == p.Fuell ? f : Zu(p.Strich); B.Form(g.Nr, f, f.Length, s == f ? null : s, s == f ? 0 : s.Length, g.Regel == FillRule.Nonzero ? 1 : 0); return g.Nr; }
    static float[] Zu(List<double> l) { var a = new float[l.Count]; for (int i = 0; i < a.Length; i++) a[i] = (float)l[i]; return a; }
    public static int BildNr(ImageSource s) { return s.LeinwandNr(); }
    // ---------- Ein Bild ----------
    static void Schade(Rect r) { if (r.IsEmpty) return; r.Inflate(1.5, 1.5); for (int i = 0; i < schaden.Count; i++) { var v = Rect.Union(schaden[i], r); if (v.Width * v.Height <= (schaden[i].Width * schaden[i].Height + r.Width * r.Height) * 1.3) { schaden.RemoveAt(i); Schade0(v); return; } } schaden.Add(r); if (schaden.Count > 5) { var a = schaden[0]; for (int i = 1; i < schaden.Count; i++) a.Union(schaden[i]); schaden.Clear(); schaden.Add(a); } } static void Schade0(Rect r) { for (int i = 0; i < schaden.Count; i++) if (schaden[i].IntersectsWith(r)) { r.Union(schaden[i]); schaden.RemoveAt(i); i = -1; } schaden.Add(r); }
    public static bool Mal(IList<Wurzelbild> w, double masse, double breite, double hoehe) { // masse: Bildpunkte je Einheit
        if (!Unruhig && !Alles) return false; Unruhig = false; bild++; schaden.Clear(); jetzt.Clear(); var g = Matrix.Identity; g.Scale(masse, masse); var ganz = new Rect(0, 0, breite * masse, hoehe * masse);
        foreach (var x in w) if (x.Offen) Sammle(x, g, ganz, 1, 17); foreach (var v in letzte) if (v.Spur != null && v.Spur.Bild != bild) { Schade(v.Spur.Ort); v.Spur = null; } letzte.Clear(); letzte.AddRange(jetzt); if (Alles) { schaden.Clear(); schaden.Add(ganz); Alles = false; }
        for (int i = schaden.Count - 1; i >= 0; i--) { var r = schaden[i]; r.Intersect(ganz); if (r.IsEmpty || r.Width < .01 || r.Height < .01) { schaden.RemoveAt(i); continue; } r = new Rect(new Point(Math.Floor(r.X), Math.Floor(r.Y)), new Point(Math.Ceiling(r.Right), Math.Ceiling(r.Bottom))); schaden[i] = r; }
        Raeum(); if (schaden.Count == 0) return false; z.N = 0; z.Z(schaden.Count); foreach (var r in schaden) z.R(r); foreach (var x in w) if (x.Offen) Schreib(x, g, ganz, z, true); z.Z(0); B.Bild(z.Feld, z.N); return true; }
    static void Raeum() { if (Muell.IsEmpty) return; var l = new List<int>(); int n; while (Muell.TryDequeue(out n)) l.Add(n); B.Weg(l.ToArray()); }
    // Erster Durchgang: Was hat sich wo geändert?
    static void Sammle(Visual v, Matrix oben, Rect fach, double deck, int ebene) { if (!v.Zeigt) return; double d = v.Deck.Jetzt; if (d <= 0) return; var m = v.InsEltern(); m.Append(oben); deck *= d; if (v.Fach != null) { fach.Intersect(Rect.Transform(v.Fach.Value, m)); ebene = ebene * 31 + v.Fach.Value.GetHashCode(); } if (v.Schnitt != null) { fach.Intersect(Rect.Transform(v.Schnitt.Bounds, m)); ebene = ebene * 31 + FormNr(v.Schnitt); } if (v.Maske != null) ebene = ebene * 31 + v.Maske.GetHashCode(); if (fach.IsEmpty) return;
        var i = v.Bild; if (i != null && !i.Leer) { var o = Rect.Transform(i.Grenzen, m); o.Intersect(fach); if (!o.IsEmpty) { var s = v.Spur; if (s == null) { v.Spur = s = new Spur(); Schade(o); } else if (s.I != i || s.Fassung != i.Fassung || s.M != m || s.Deck != deck || s.Ebene != ebene || s.Ort != o) { Schade(s.Ort); Schade(o); } s.I = i; s.Fassung = i.Fassung; s.M = m; s.Deck = deck; s.Ebene = ebene; s.Ort = o; s.Bild = bild; jetzt.Add(v); } }
        int n = v.KinderZahl; for (int k = 0; k < n; k++) Sammle(v.Kind(k), m, fach, deck, ebene); }
    static bool Betroffen(Rect r) { for (int i = 0; i < schaden.Count; i++) if (schaden[i].IntersectsWith(r)) return true; return false; }
    static int Zuege(Visual v, int genug) { if (!v.Zeigt || v.Deck.Jetzt <= 0) return 0; int n = 0; if (v.Bild != null && !v.Bild.Leer) { v.Bild.Zahlen(); n = v.Bild.Zuege; } for (int i = 0; i < v.KinderZahl && n < genug; i++) n += Zuege(v.Kind(i), genug - n); return n; }
    // Zweiter Durchgang: 1 Rezept, 2 Rechteckschnitt, 3 Formschnitt, 4 Ebene, 5 zurück, 6 Maske, 7 grobe Ebene
    static void Schreib(Visual v, Matrix oben, Rect fach, Schreiber z, bool nurSchaden) { if (!v.Zeigt) return; double d = v.Deck.Jetzt; if (d <= 0) return; var m = v.InsEltern(); m.Append(oben); int auf = 0;
        if (v.Fach != null) { fach.Intersect(Rect.Transform(v.Fach.Value, m)); if (fach.IsEmpty || nurSchaden && !Betroffen(fach)) return; z.Z(2); z.M(m); z.R(v.Fach.Value); auf++; } if (v.Schnitt != null) { fach.Intersect(Rect.Transform(v.Schnitt.Bounds, m)); if (fach.IsEmpty || nurSchaden && !Betroffen(fach)) { while (auf-- > 0) z.Z(5); return; } z.Z(3); z.M(m); z.Z(FormNr(v.Schnitt)); auf++; }
        if (v.Maske != null) { var r = ContainerVisual.Alles(v); var u = v.InsEltern(); if (u.HasInverse) { u.Invert(); r = Rect.Transform(r, u); } z.Z(6); z.M(m); z.Pinsel(v.Maske, r); z.R(r); auf++; } if (v.Puffer != null && v.Puffer.RenderAtScale < 1) { z.Z(7); z.Z(v.Puffer.RenderAtScale); z.R(fach); auf++; }
        if (d < 1) { if (Zuege(v, 2) > 1) { z.Z(4); z.Z(d); z.R(fach); auf++; } else { z.Z(8); z.Z(d); auf++; } }
        var i = v.Bild; if (i != null && !i.Leer) { var o = Rect.Transform(i.Grenzen, m); o.Intersect(fach); if (!o.IsEmpty && (!nurSchaden || Betroffen(o))) { z.Z(1); z.Z(RezeptNr(i)); z.M(m); } }
        int n = v.KinderZahl; for (int k = 0; k < n; k++) Schreib(v.Kind(k), m, fach, z, nurSchaden); while (auf-- > 0) z.Z(5); }
    static int RezeptNr(Inhalt i) { if (!i.Alt && i.Nr != 0) return i.Nr; if (i.Nr == 0) i.Nr = Freezable.NeueNr(); i.Alt = false; B.Rezept(i.Nr, i.Zahlen()); return i.Nr; }
    // Für RenderTargetBitmap: ein einzelner Teilbaum auf ein eigenes Bild
    public static void MalAuf(int nr, int b, int h, double masse, Visual v) { var s = new Schreiber(); s.Z(1); s.R(new Rect(0, 0, b, h)); var g = Matrix.Identity; if (v.Eltern != null || v is UIElement) { /* WPF nimmt den Versatz des Elements mit, nicht den seiner Eltern */ } g.Scale(masse, masse); Schreib(v, g, new Rect(0, 0, b, h), s, false); s.Z(0); Raeum(); B.MalAuf(nr, b, h, s.Feld, s.N); }
}
class Griff { public readonly int Nr; public Griff(int n) { Nr = n; } ~Griff() { Leinwand.Muell.Enqueue(Nr); } } // solange er lebt, behält die Leinwand Form oder Bild
}
