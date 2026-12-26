// Was in einer Landschaft stillsteht, wird nebenher einmal als Bild gerechnet und danach nur noch verschoben.
// Als Flächen gemalt kostet eine Strecke rund 90 ms je Bild, als Platte 3. Bis eine Platte fertig ist, werden solange die Flächen gemalt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klavier {
static class Platten {
    class Platte { public Drawing Was, Fertig; public Rect Ort; public double M; public int Zuletzt; public long Platz; public volatile BitmapSource Bild; public bool Zu; public volatile bool Weg, Aus; /* überholt, nicht mehr rechnen. Aus: ging nicht */ public bool Fest; /* liegt unter dem Ruhebild und wird danach wieder gebraucht */ }
    static readonly Dictionary<Tuple<Drawing, double>, Platte> alle = new Dictionary<Tuple<Drawing, double>, Platte>(); static readonly Queue<Platte> auftrag = new Queue<Platte>(); static Thread faden; static long belegt;
    /* ein Zwanzigstel des Arbeitsspeichers. Das Ruhebild auf einem großen Bildschirm braucht 220 MB, dort hat eine Platte allein 50 */ static readonly long Vorrat = Speicher(), Hoechstens = Math.Max(Vorrat / 5, Math.Min(Vorrat / 3, 104L << 20));
#if NETZ
    static long Speicher() { return 256L << 20; }
#else
    [StructLayout(LayoutKind.Sequential)] struct Lage { public uint Gross, Last; public ulong Ganz, Frei, a, b, c, d, e; } [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Lage l); static long Speicher() { var l = new Lage { Gross = (uint)Marshal.SizeOf(typeof(Lage)) }; long ganz = GlobalMemoryStatusEx(ref l) ? (long)l.Ganz : 0; return Math.Max(160L << 20, Math.Min(480L << 20, ganz / 20)); }
#endif
    public static bool Sofort; /* für Prüfbilder: nicht nebenher, sondern gleich */ public static bool An { get { return Sofort || !Program.Test || Messung.An; } }
    // was: eingefrorene Zeichnung, m: Gerätepixel je Einheit, rahmen: weiter reicht das Bild nicht
    public static void Male(DrawingContext d, Drawing was, double m, Rect rahmen) { var p = Hol(was, m, rahmen); if (p == null || p.Bild == null) { d.DrawDrawing(was); return; } if (p.Fertig == null) { var g = new DrawingGroup(); RenderOptions.SetBitmapScalingMode(g, BitmapScalingMode.NearestNeighbor); g.Children.Add(new ImageDrawing(p.Bild, p.Ort)); g.Freeze(); p.Fertig = g; } d.DrawDrawing(p.Fertig); }
    public static void Bestelle(Drawing was, double m, Rect rahmen) { Hol(was, m, rahmen); }
    // Was so lange nicht im Bild war, kommt erst in vielen Minuten wieder. Die nächste Landschaft wird laufend neu bestellt und altert deshalb nicht
    const int Alt = 20000; public static int Vor; /* für die Prüfung: so viel ist die Uhr voraus */ static int Uhr { get { return unchecked(Environment.TickCount + Vor); } }
    public static int Zahl { get { return alle.Count; } } public static long Belegt { get { return belegt; } } public static int Gerechnet; public static bool Doppelt { get { return alle.Values.Any(p => p.Bild is RenderTargetBitmap); } }
    // Wird gerade noch etwas gerechnet?
    public static bool Offen { get { foreach (var p in alle.Values) if (p.Bild == null && !p.Zu && !p.Aus) return true; return false; } }
    // Das Ruhebild geht auf: Was gerade zu sehen war, etwa die Teestube, bleibt liegen, bis es wieder zu geht. Alles andere fliegt dann hinaus
    public static void Merke() { int jetzt = Uhr; foreach (var p in alle.Values) p.Fest = unchecked(jetzt - p.Zuletzt) < 2000; }
    public static void Leere() { int jetzt = Uhr; foreach (var x in alle.ToList()) if (x.Value.Fest) { x.Value.Fest = false; x.Value.Zuletzt = jetzt; } else Raus(x.Key, x.Value); lock (auftrag) { muell = true; Weck(); } }
    static Platte Hol(Drawing was, double m, Rect rahmen) {
        if (!An || m < .05) return null; m = Math.Round(m, 7); /* derselbe Maßstab, auf zwei Wegen gerechnet, weicht sonst in der letzten Stelle ab */ int jetzt = Uhr; Platte p; var key = Tuple.Create(was, m); if (alle.TryGetValue(key, out p)) { p.Zuletzt = jetzt; return p.Zu ? null : p; }
        var u = was.Bounds; u.Intersect(rahmen); if (u.IsEmpty || u.Width * m < 1 || u.Height * m < 1) return null; int x = (int)Math.Floor(u.X * m) - 1, y = (int)Math.Floor(u.Y * m) - 1, b = (int)Math.Ceiling(u.Right * m) + 1 - x, h = (int)Math.Ceiling(u.Bottom * m) + 1 - y;
        foreach (var alt in alle.Where(q => q.Value.M != m && q.Value.Bild == null && !q.Value.Zu && jetzt - q.Value.Zuletzt > 500).ToList()) Raus(alt.Key, alt.Value); // Fenster größer gezogen: Zwischengrößen braucht niemand mehr
        p = new Platte { Was = was, M = m, Ort = new Rect(x / m, y / m, b / m, h / m), Zuletzt = jetzt, Platz = 4L * b * h };
        foreach (var alt in alle.Where(q => !q.Value.Fest && jetzt - q.Value.Zuletzt > Alt).ToList()) Raus(alt.Key, alt.Value);
        if (belegt + p.Platz > Vorrat) foreach (var alt in alle.Where(q => jetzt - q.Value.Zuletzt > (q.Value.M == m ? 4000 : 500)).OrderBy(q => q.Value.M == m).ThenBy(q => q.Value.Zuletzt).ToList()) { Raus(alt.Key, alt.Value); if (belegt + p.Platz <= Vorrat) break; }
        if (p.Platz > Hoechstens) p.Zu = true; else if (belegt + p.Platz > Vorrat) return null; else belegt += p.Platz; alle[key] = p; if (p.Zu) return null; if (Sofort) { Rechne(p); return p; }
        lock (auftrag) { auftrag.Enqueue(p); Weck(); } if (faden == null) { faden = new Thread(Lauf) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Platten" }; faden.SetApartmentState(ApartmentState.STA); faden.Start(); } return p; }
    static void Raus(Tuple<Drawing, double> key, Platte p) { alle.Remove(key); p.Weg = true; if (!p.Zu) belegt -= p.Platz; }
#if NETZ
    static void Weck() { }
#else
    static void Weck() { Monitor.Pulse(auftrag); }
#endif
    static bool muell; // Nach dem Leeren wird der Speicher zurückgegeben, nebenher und erst, wenn drei Sekunden nichts zu rechnen war
#if NETZ
    static IEnumerable<double> Lauf() { while (true) { if (auftrag.Count == 0) { yield return 60; continue; } var p = auftrag.Dequeue(); if (p.Weg) continue; try { Rechne(p); } catch (Exception) { p.Aus = true; } yield return 12; } }
#else
    static void Lauf() { while (true) { Platte p; lock (auftrag) { while (auftrag.Count == 0) if (!muell) Monitor.Wait(auftrag); else if (!Monitor.Wait(auftrag, 3000)) { muell = false; GC.Collect(2, GCCollectionMode.Forced, false); } p = auftrag.Dequeue(); } if (p.Weg) continue; try { Rechne(p); } catch (Exception) { /* zu wenig Speicher: Dann bleibt es bei den Flächen */ p.Aus = true; } } }
#endif
    static void Rechne(Platte p) { double m = p.M; var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.PushTransform(new MatrixTransform(m, 0, 0, m, -Math.Round(p.Ort.X * m), -Math.Round(p.Ort.Y * m))); d.DrawDrawing(p.Was); d.Pop(); } var r = new RenderTargetBitmap((int)Math.Round(p.Ort.Width * m), (int)Math.Round(p.Ort.Height * m), 96, 96, PixelFormats.Pbgra32); r.Render(v); /* Ein RenderTargetBitmap liegt beim Malen ein zweites Mal im Speicher, ein gewöhnliches Bild nicht */ var fest = new WriteableBitmap(r); fest.Freeze(); p.Bild = fest; Gerechnet++; }
}
partial class Ding {
    // Dieselbe Zeichnung, aber was stillsteht, liegt zu Platten zusammengefasst vor. Tag, Nacht und Jahreszeit sind dabei schon entschieden
    readonly Dictionary<string, List<object>> gefaltet = new Dictionary<string, List<object>>(); static readonly Rect weit = new Rect(-600, -20, 2200, 840);
    public void MalePlatten(DrawingContext d, int palette, string ebene, double uhr, double m) {
        if (!Ebenen.ContainsKey(ebene)) return; if (!Platten.An) { Male(d, palette, ebene, uhr); return; } foreach (var o in Falte(palette, ebene, m)) { var g = o as DrawingGroup; if (g == null) { eins[0] = o; Zeig(d, eins, uhr); } else if (d == null) Platten.Bestelle(g, m, weit); else Platten.Male(d, g, m, weit); } }
    public void Bestelle(int palette, double m) { if (Platten.An) foreach (var e in Ebenen.Keys) foreach (var o in Falte(palette, e, m)) { var g = o as DrawingGroup; if (g != null) Platten.Bestelle(g, m, weit); } }
    readonly List<object> eins = new List<object> { null };
    int faltLicht; List<object> Falte(int palette, string ebene, double m) {
        m = Math.Round(m, 7); if (gefaltet.Count > 60) gefaltet.Clear(); int licht = LichtJetzt; string key = licht.ToString() + palette + ebene + Winter + m; List<object> l; if (gefaltet.TryGetValue(key, out l)) return l;
        /* Wechselt das Licht, während er geht, wird noch im alten gemalt und schon im neuen vorgerechnet: Beide bleiben, sonst würden die alten Platten noch einmal gerechnet */ if (licht != faltLicht) { foreach (var x in gefaltet.Keys.Where(x => x[0] - '0' != faltLicht && x[0] - '0' != licht).ToList()) gefaltet.Remove(x); faltLicht = licht; }
        string roh = Topf(palette, ebene); if (!fertig.ContainsKey(roh)) { var leer = new DrawingGroup(); using (var c = leer.Open()) Male(c, palette, ebene, 0); }
        double k0 = kante0, k1 = kante1; Kante(0, m); l = new List<object>(); var lauf = new List<object>(); Action zu = () => { if (lauf.Count == 0) return; var g = new DrawingGroup(); using (var c = g.Open()) Zeig(c, lauf, 0); g.Freeze(); if (!g.Bounds.IsEmpty) l.Add(g); lauf.Clear(); }; Teile_(fertig[roh], o => o, lauf, l, zu); zu(); kante0 = k0; kante1 = k1; Array.Clear(kanten, 0, 9); gefaltet[key] = l; return l; }
    static void Teile_(List<object> von, Func<object, object> huelle, List<object> lauf, List<object> l, Action zu) {
        foreach (var o in von) { var b = o as Bewegt; if (b != null && (b.Art == "nacht" && !Nacht || b.Art == "tag" && Nacht || b.Art == "abend" && !Rand || b.Art == "mittag" && (Nacht || Rand) || b.Art == "winter" && !Winter || b.Art == "sommer" && Winter)) continue; if (Still(new List<object> { o })) { lauf.Add(huelle(o)); continue; }
            if (b.Art == "nacht" || b.Art == "tag" || b.Art == "abend" || b.Art == "mittag" || b.Art == "licht" || b.Art == "winter" || b.Art == "sommer") Teile_(b.Kinder, huelle, lauf, l, zu); else if (b.Art == "kante" || b.Art == "lage") { var h = b; Teile_(b.Kinder, x => huelle(new Bewegt { Art = h.Art, W = h.W, Kinder = new List<object> { x } }), lauf, l, zu); } else { zu(); l.Add(huelle(o)); } } }
}
}
