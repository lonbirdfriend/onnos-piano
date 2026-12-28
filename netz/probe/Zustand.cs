// Nur zum Prüfen: sagt der Seite, was im Studio gerade wo liegt, damit netz/probe/finger.mjs messen kann statt Bilder zu vergleichen. Orte in Bildpunkten der Seite (CSS)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Klavier;

static class Zustand {
    const BindingFlags alles = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static object W(object o, string n) { if (o == null) return null; for (var t = o as Type ?? o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, alles); if (f != null) return f.GetValue(o is Type ? null : o); var p = t.GetProperty(n, alles); if (p != null) return p.GetValue(o is Type ? null : o); } return null; }
    static double Z(object o) { return o == null ? 0 : Math.Round(Convert.ToDouble(o), 3); }
    static double zoom; static double[] R(Visual v, Rect r) { var x = Rect.Transform(r, v.Bis(null)); return new[] { x.X, x.Y, x.Width, x.Height }.Select(q => Math.Round(q * zoom, 1)).ToArray(); } static double[] R(UIElement u) { return R(u, new Rect(u.RenderSize)); }
    static string Text(DependencyObject o) { var t = o as TextBlock; if (t != null) return t.Text; for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var x = Text(VisualTreeHelper.GetChild(o, i)); if (!string.IsNullOrEmpty(x)) return x; } return ""; }
    static IEnumerable<UIElement> Alle(DependencyObject o) { var u = o as UIElement; if (u != null) { if (!u.IsVisible) yield break; yield return u; } for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) foreach (var x in Alle(VisualTreeHelper.GetChild(o, i))) yield return x; }
    static bool Trifft(UIElement u) { var m = u.Bis(null).Transform(new Point(u.RenderSize.Width / 2, u.RenderSize.Height / 2)); var t = (UIElement)typeof(Eingabe).GetMethod("Treffer", alles).Invoke(null, new object[] { m }); return t != null && (t == u || t.IsDescendantOf(u) || u.IsDescendantOf(t) && t is ButtonBase); }
    public static string Jetzt() {
        var f = Netz.F; zoom = (double)W(typeof(Laufzeit), "Masse") / Dichte; var a = new Dictionary<string, object> { { "zoom", zoom }, { "tab", W(f, "tab") }, { "kasten", W(f, "kasten") } };
        var st = (Studio)W(f, "studio"); var z = (Zeitstrahl)W(f, "strahl"); if (st != null && z != null) {
            a["bausteine"] = st.Bausteine.Select(b => new { n = b.M.Name, id = b.M.Id, spur = b.Spur, von = b.Start, lang = b.Lang, r = R(z, z.Ort(b)) }).ToArray(); a["spuren"] = st.Spuren.Select(s => new { stumm = s.Stumm, laut = Z(s.Laut), kurve = s.Kurve == null ? 0 : s.Kurve.Length }).ToArray(); a["schritte"] = ((ICollection)W(st, "zurueck")).Count; a["anfang"] = st.Anfang; a["bereich"] = new[] { st.BereichVon, st.BereichBis }; a["spielt"] = st.Spielt; a["probe"] = st.Probe == null ? null : st.Probe.Name; a["solo"] = st.Solo == null ? -1 : st.Bausteine.IndexOf(st.Solo);
            a["strahl"] = new { r = R(z), ab = Z(z.Ab), schlag = Z(z.Schlag * zoom), kopf = z.Kopf * zoom, zeile = z.Zeile * zoom, lineal = Zeitstrahl.Lineal * zoom, akkord = Zeitstrahl.Akkordzeile * zoom, leiste = z.LeisteOben * zoom, zug = Z(W(z, "zug")), geist = W(z, "geist") != null, haelt = z.Haelt, wahl = z.Auswahl.Count, gewaehlt = z.Gewaehlt == null ? -1 : st.Bausteine.IndexOf(z.Gewaehlt), spur = z.SpurWahl, kurven = z.Kurven }; }
        var g = (Regal)W(f, "bausteinRegal"); if (g != null && g.IsVisible) { var orte = new List<object>(); foreach (var o in (IEnumerable)W(g, "orte")) { var m = (Muster)W(o, "M"); var r = (Rect)W(o, "R"); r.Y -= g.Ab; if (m != null && r.Y > 0 && r.Bottom < g.ActualHeight) orte.Add(new { n = m.Name, id = m.Id, r = R(g, r) }); } a["regal"] = new { r = R(g), ab = Z(g.Ab), max = Z(W(g, "Max")), zieht = W(g, "zieht"), orte }; }
        var n = (NotenFeld)W(f, "noten"); if (n != null && n.IsVisible) a["noten"] = new { r = R(n), ab = Z(n.Ab), tief = Z(n.Tief), schlag = Z(n.Schlag * zoom), zeile = n.Zeile * zoom, rand = n.Rand * zoom, zug = Z(W(n, "zug")), wahl = n.Wahl.Count, toene = n.Bild.Noten.Select(x => new { t = x.T, d = x.D, m = x.M }).ToArray(), orte = n.Bild.Noten.Select(x => { var p = n.Bei(x.T, st.Hoehe(n.Bild, x, n.B, x.T)); return R(n, new Rect(p.X, p.Y - n.Zeile / 2, x.D * n.Schlag, n.Zeile)); }).ToArray() };
        var fang = W(typeof(Eingabe), "Fang"); a["hand"] = new { fang = fang == null ? null : fang.GetType().Name, maus = Z(W(typeof(Eingabe), "mausFinger")), finger = ((ICollection)W(typeof(Eingabe), "finger")).Count, links = Mouse.LeftButton == MouseButtonState.Pressed, geist = W(f, "studioGeist") != null };
        a["menue"] = Kontext.Offen ? Kontext.Liste.Where(e => e.Text != null).Select(e => e.Text).ToArray() : null; a["decke"] = ((UIElement)W(f, "decke")).IsVisible;
        a["dinge"] = Wurzelbild.Alle.SelectMany(w => Alle(w)).Where(u => u is ButtonBase || u is Slider || u is RasterBild || u is EffektFeld || u is Kachel || u is TextBox || u is ScrollViewer).Select(u => new { art = u.GetType().Name, t = u is ScrollViewer ? "" : Text(u), tipp = u is FrameworkElement && ((FrameworkElement)u).ToolTip is TextBlock ? ((TextBlock)((FrameworkElement)u).ToolTip).Text : null, r = R(u), da = u.IsEnabled && Trifft(u), wert = u is RangeBase ? Z(((RangeBase)u).Value) : u is ScrollViewer ? Z(((ScrollViewer)u).VerticalOffset) : 0, max = u is ScrollViewer ? Z(((ScrollViewer)u).ScrollableHeight) : 0 }).ToArray();
        return JsonSerializer.Serialize(a, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }); }
    public static double Dichte = 1;
    static void Tu(object o, string n, params object[] a) { var m = o.GetType().GetMethods(alles).First(x => x.Name == n && x.GetParameters().Length >= a.Length && x.GetParameters().Skip(a.Length).All(y => y.IsOptional)); m.Invoke(o, a.Concat(m.GetParameters().Skip(a.Length).Select(y => y.DefaultValue)).ToArray()); }
    // Vor jeder Prüfung derselbe Song, nichts offen, nichts gewählt
    public static void Frisch() {
        var f = Netz.F; var st = (Studio)W(f, "studio"); var z = (Zeitstrahl)W(f, "strahl"); f.GetType().GetField("tourGefragt", alles).SetValue(f, true); Stand.Merke("rechtsklick", 9); Kontext.Zu(); var rm = (System.Windows.Controls.Primitives.Popup)W(f, "regalMenue"); if (rm != null) rm.IsOpen = false; Tu(f, "DeckeZu"); st.Halt(); st.ProbeAus(); Tu(f, "NotenZu"); f.GetType().GetField("kasten", alles).SetValue(f, "fertig"); f.GetType().GetField("regalGross", alles).SetValue(f, false); f.GetType().GetField("effektVon", alles).SetValue(f, null); if (z.Kurven) z.SetzeKurven(false); z.SpurWahl = -1; z.Waehle(null);
        StudioKasten.Beispiel(st, (List<Instrument>)W(f, "instrumente")); st.Neu(); st.SetzeBereich(-1, -1); st.Springe(0); st.Vergiss(); Tu(f, "StudioLinksZeigen"); Tu(f, "StudioNeu"); z.Passe(); Tu(f, "HinweisWeg"); st.Vergiss(); }
    // Mehr Lied, als auf den Schirm passt, sonst gibt es nichts zu wischen
    public static void Zoome(double f) { ((Zeitstrahl)W(Netz.F, "strahl")).Zoome(f); }
}
