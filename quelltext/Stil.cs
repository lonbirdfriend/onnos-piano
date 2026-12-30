// Aussehen: Farben, Schrift, Symbole und wiederkehrende Bausteine
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Shape = System.Windows.Shapes.Shape;


namespace Klavier {
static class F {
    // Farben, Pinsel, Verläufe und Schriftzüge werden je Bild hundertfach gebraucht: einmal anlegen, dann wiederverwenden
    static readonly ConcurrentDictionary<string, Color> farben = new ConcurrentDictionary<string, Color>(); static readonly ConcurrentDictionary<Color, SolidColorBrush> pinsel = new ConcurrentDictionary<Color, SolidColorBrush>(); static readonly ConcurrentDictionary<Tuple<Color, Color, double>, Brush> verlaeufe = new ConcurrentDictionary<Tuple<Color, Color, double>, Brush>();
    public static SolidColorBrush B(string s) { return Pinsel(C(s)); }
    // Derselbe Pinsel, nur durchsichtiger. Für einzelne Formen viel billiger als PushOpacity, das jedes Mal eine ganze Zwischenebene anlegt
    public static Brush Zart(Brush b, double deck) { var c = ((SolidColorBrush)b).Color; return Pinsel(Color.FromArgb((byte)Math.Round(c.A * Math.Max(0, Math.Min(1, deck))), c.R, c.G, c.B)); }
    static readonly ConcurrentDictionary<string, Geometry> fertigeFormen = new ConcurrentDictionary<string, Geometry>(); public static Geometry G(string s) { Geometry g; if (!fertigeFormen.TryGetValue(s, out g)) { g = Geometry.Parse(s); if (g.CanFreeze) g.Freeze(); fertigeFormen[s] = g; } return g; }
    // Mehrere Formen zusammen durchsichtig: Mit engem Rahmen bleibt die Zwischenebene klein. Danach zweimal Pop
    public static void Deck(DrawingContext d, double deck, Rect rahmen) { if (deck > .995) { d.PushTransform(Transform.Identity); d.PushTransform(Transform.Identity); return; } d.PushClip(Kasten(rahmen)); d.PushOpacity(deck); }
    public static Geometry Haufen(params Rect[] l) { var g = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (var r in l) g.Children.Add(new EllipseGeometry(r)); g.Freeze(); return g; } // mehrere Ellipsen als eine Form
    public static Geometry Kasten(Rect r) { var g = new RectangleGeometry(r); g.Freeze(); return g; }
    // Runde Ecken als vier Zwickel in der Farbe des Untergrunds. Ein runder PushClip kostet dagegen bei jeder einzelnen Form Rechenzeit
    static readonly Geometry zwickel = G("M0 0 L1 0 C.4477 0 0 .4477 0 1 Z");
    public static void Ecken(DrawingContext d, FrameworkElement e, Rect r, double rund, Brush grund = null) {
        System.Windows.Controls.Border b = null; var g = grund as SolidColorBrush; if (grund == null) { DependencyObject o = e; while ((o = VisualTreeHelper.GetParent(o)) != null) { b = o as System.Windows.Controls.Border; if (b != null && b.ActualWidth > 0 && (b.Background is LinearGradientBrush || b.Background is SolidColorBrush && ((SolidColorBrush)b.Background).Color.A == 255)) break; b = null; } if (b == null) return; }
        var l = b == null ? null : b.Background as LinearGradientBrush; var hin = l == null ? null : e.TransformToAncestor(b); if (b != null && l == null) g = (SolidColorBrush)b.Background;
        for (int i = 0; i < 4; i++) { bool re = i % 2 == 1, un = i > 1; var p = new Point(re ? r.Right : r.X, un ? r.Bottom : r.Y); Brush f = g; if (l != null) { var q = hin.Transform(p); var v = l.EndPoint - l.StartPoint; double t = ((q.X / b.ActualWidth - l.StartPoint.X) * v.X + (q.Y / b.ActualHeight - l.StartPoint.Y) * v.Y) / v.LengthSquared; f = Pinsel(Misch(l.GradientStops[0].Color, l.GradientStops[1].Color, Math.Max(0, Math.Min(1, t)))); }
            d.PushTransform(new MatrixTransform(re ? -rund : rund, 0, 0, un ? -rund : rund, p.X, p.Y)); d.DrawGeometry(f, null, zwickel); d.Pop(); } }
    public static Brush Strahl(double deck, bool rechts) { int n = (int)Math.Round(Math.Max(0, Math.Min(1, deck)) * 100) * 2 + (rechts ? 1 : 0); Brush b; if (strahlen.TryGetValue(n, out b)) return b; var m = new LinearGradientBrush(Color.FromArgb((byte)(n / 2 * 2.55), 255, 240, 185), Color.FromArgb(0, 255, 240, 185), new Point(rechts ? 0 : 1, .5), new Point(rechts ? 1 : 0, .5)); m.Freeze(); return strahlen[n] = m; } static readonly ConcurrentDictionary<int, Brush> strahlen = new ConcurrentDictionary<int, Brush>();
    public static Color C(string s) { Color c; if (!farben.TryGetValue(s, out c)) farben[s] = c = (Color)ColorConverter.ConvertFromString(s); return c; }
    public static Color Misch(Color a, Color b, double t) { return Color.FromArgb((byte)(a.A + (b.A - a.A) * t), (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t)); }
    public static Brush Verlauf(Color a, Color b, double winkel) { var k = Tuple.Create(a, b, winkel); Brush f; if (verlaeufe.TryGetValue(k, out f)) return f; if (verlaeufe.Count > 600) verlaeufe.Clear(); var v = new LinearGradientBrush(a, b, winkel); v.Freeze(); return verlaeufe[k] = v; }
    public static readonly Color cNacht = C("#0B1420"), cFlaeche = C("#142130"), cHoch = C("#1E3042");
    public static readonly Brush Nacht = B("#0B1420"), Flaeche = B("#142130"), Hoch = B("#1E3042"), Linie = B("#24384C"), Text = B("#F3F6F8"), Text2 = B("#9DB0C1"), Dunkel = B("#0B1420"),
        Akzent = B("#FF7A59"), Sonne = B("#FFC857"), Rechts = B("#5CC8D7"), Links = B("#FFB454"), Falsch = B("#FF5D6C"), Gut = B("#6FD08C"), Grau = B("#5D7183");
    public static Brush Hand(char h) { return h == 'r' ? Rechts : Links; }
    static readonly Dictionary<string, Color> gruppen = new Dictionary<string, Color> { { "Klaviere", C("#FF7A59") }, { "Orgeln und Akkordeon", C("#FFB454") }, { "Zum Träumen", C("#5CC8D7") }, { "Gitarren und Bass", C("#F2708A") }, { "Geigen und Chor", C("#B79CF2") }, { "Zum Pusten", C("#7DD181") }, { "Trommeln", C("#FFD166") }, { "Verrückt und elektronisch", C("#6C9BF5") }, { "Meine Klänge", C("#FF8FD0") }, { "Synthesizer", C("#A7C957") }, { "Selbst gebaut", C("#FF8FD0") } };
    public static Color Gruppe(string g) { Color c; return gruppen.TryGetValue(g, out c) ? c : C("#FF7A59"); }
    public static SolidColorBrush Pinsel(Color c) { SolidColorBrush b; if (pinsel.TryGetValue(c, out b)) return b; if (pinsel.Count > 5000) pinsel.Clear(); b = new SolidColorBrush(c); b.Freeze(); return pinsel[c] = b; }

    public static readonly FontFamily Schrift = Directory.Exists("daten/schrift") ? new FontFamily(new Uri(Path.GetFullPath("daten/schrift/").Replace('\\', '/')), "./#Outfit, Segoe UI") : new FontFamily("Segoe UI");
    static readonly Typeface schrift = new Typeface(Schrift, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), symbol = new Typeface("Segoe UI Symbol");
    public static void Schreibe(DrawingContext d, string t, double x, double y, double gr, Brush b, bool mitte = true, bool sym = false) {
        var z = Zug(t, sym ? symbol : schrift, gr, b); d.PushTransform(new TranslateTransform(mitte ? x - z.Breite / 2 : x, y - z.Hoehe / 2)); d.DrawDrawing(z.Bild); d.Pop(); }
    // Ein Schriftzug als fertige Zeichnung
    public class Schriftzug { public Drawing Bild; public double Breite, Voll, Hoehe; } static readonly Dictionary<Tuple<string, Typeface, double, Brush>, Schriftzug> zuege = new Dictionary<Tuple<string, Typeface, double, Brush>, Schriftzug>();
    public static Schriftzug Zug(string t, Typeface art, double gr, Brush b) {
        t = Spr.T(t); var k = Tuple.Create(t, art, Math.Round(gr, 2), b); Schriftzug z; lock (zuege) { if (zuege.TryGetValue(k, out z)) return z; if (zuege.Count > 1500) zuege.Clear(); }
        var f = new FormattedText(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, art, gr, b); var g = new DrawingGroup(); using (var d = g.Open()) d.DrawText(f, new Point()); g.Freeze(); z = new Schriftzug { Bild = g, Breite = f.Width, Voll = f.WidthIncludingTrailingWhitespace, Hoehe = f.Height }; lock (zuege) zuege[k] = z; return z; }

    // Lage einer Taste auf der gezeigten Klaviatur, siehe Geraet.cs
    public static Rect Taste(int m, double breite, double hoehe) {
        double w = breite / Ton.WeisseTasten, x = (Ton.Weiss(m) - Ton.Links) * w; return Ton.Schwarz(m) ? new Rect(x - w * .29, 0, w * .58, hoehe * .62) : new Rect(x, 0, w, hoehe); }

    static readonly Dictionary<string, string> daten = new Dictionary<string, string>(); static readonly ConcurrentDictionary<string, Geometry> formen = new ConcurrentDictionary<string, Geometry>();
    public static Geometry Form(string n) {
        Geometry g; if (formen.TryGetValue(n, out g)) return g; lock (daten) if (daten.Count == 0) foreach (var z in File.ReadAllLines("daten/symbole.txt", Encoding.UTF8)) { int i = z.IndexOf('|'); if (i > 0) daten[z.Substring(0, i)] = z.Substring(i + 1); }
        string d; g = daten.TryGetValue(n, out d) ? Geometry.Parse("F1 " + d) : StudioZeichen.Form(n); g.Freeze(); return formen[n] = g; }
}

// Bausteine der Oberfläche
static class Ui {
    public static readonly ResourceDictionary Stile = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style TargetType='Button'><Setter Property='Foreground' Value='#F3F6F8'/><Setter Property='Background' Value='#1E3042'/><Setter Property='FontSize' Value='15'/><Setter Property='FontWeight' Value='Medium'/><Setter Property='Padding' Value='16,9'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Focusable' Value='False'/><Setter Property='BorderThickness' Value='0'/><Setter Property='BorderBrush' Value='Transparent'/>
<Setter Property='Tag'><Setter.Value><CornerRadius>12</CornerRadius></Setter.Value></Setter>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Grid x:Name='g' RenderTransformOrigin='.5,.5'><Grid.RenderTransform><ScaleTransform/></Grid.RenderTransform>
<Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}'/>
<Border x:Name='h' Background='White' Opacity='0' CornerRadius='{Binding Tag, RelativeSource={RelativeSource TemplatedParent}}'/>
<ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='{TemplateBinding VerticalContentAlignment}'/></Grid>
<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='h' Storyboard.TargetProperty='Opacity' To='.09' Duration='0:0:0.1'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='h' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.18'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
<Trigger Property='IsPressed' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='g' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='.97' Duration='0:0:0.06'/><DoubleAnimation Storyboard.TargetName='g' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='.97' Duration='0:0:0.06'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='g' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleX)' To='1' Duration='0:0:0.12'/><DoubleAnimation Storyboard.TargetName='g' Storyboard.TargetProperty='(UIElement.RenderTransform).(ScaleTransform.ScaleY)' To='1' Duration='0:0:0.12'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
<Trigger Property='IsEnabled' Value='False'><Setter TargetName='g' Property='Opacity' Value='.35'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='TextBlock'><Setter Property='Foreground' Value='#F3F6F8'/><Setter Property='TextWrapping' Value='Wrap'/></Style>
<Style x:Key='voll' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='4' CornerRadius='2' Background='{TemplateBinding Foreground}' VerticalAlignment='Center'/></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style x:Key='frei' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='Slider'><Setter Property='Focusable' Value='False'/><Setter Property='Foreground' Value='#FF7A59'/><Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Cursor' Value='Hand'/><Setter Property='VerticalAlignment' Value='Center'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'><Grid Height='24' Background='Transparent'><Border Height='4' CornerRadius='2' Background='#2C4358' VerticalAlignment='Center'/>
<Track x:Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource voll}' Foreground='{TemplateBinding Foreground}'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource frei}'/></Track.IncreaseRepeatButton>
<Track.Thumb><Thumb Focusable='False'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='16' Height='16' Fill='#F3F6F8'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ScrollBar'><Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/><Setter Property='Background' Value='Transparent'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Style='{StaticResource frei}'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Style='{StaticResource frei}'/></Track.IncreaseRepeatButton>
<Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border x:Name='t' Width='6' CornerRadius='3' Background='#2C4358'/><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='t' Property='Background' Value='#4A657E'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='CheckBox'><Setter Property='Foreground' Value='#9DB0C1'/><Setter Property='FontSize' Value='14'/><Setter Property='Focusable' Value='False'/><Setter Property='Cursor' Value='Hand'/><Setter Property='VerticalAlignment' Value='Center'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'><StackPanel Orientation='Horizontal' Background='Transparent'><Grid Width='34' Height='20' Margin='0,0,9,0'><Border x:Name='b' CornerRadius='10' Background='#2C4358'/><Ellipse x:Name='k' Width='14' Height='14' Fill='#F3F6F8' HorizontalAlignment='Left' Margin='3,0'/></Grid><ContentPresenter VerticalAlignment='Center'/></StackPanel>
<ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#FF7A59'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='#F3F6F8' CornerRadius='8' Padding='10,6' MaxWidth='320'><ContentPresenter><ContentPresenter.Resources><Style TargetType='TextBlock'><Setter Property='Foreground' Value='#0B1420'/><Setter Property='TextWrapping' Value='Wrap'/></Style></ContentPresenter.Resources></ContentPresenter></Border></ControlTemplate></Setter.Value></Setter></Style></ResourceDictionary>");

    public static FrameworkElement Zeichen(string n, double gr, Brush b) { return new System.Windows.Shapes.Path { Data = F.Form(n), Fill = b, Width = gr, Height = gr, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false }; }
    public static TextBlock Text(string t, double gr = 16, Brush b = null) { var x = new TextBlock { Text = Spr.T(t), FontSize = gr }; if (b != null) x.Foreground = b; return x; }
    public static TextBlock Fett(string t, double gr, Brush b = null) { var x = Text(t, gr, b); x.FontWeight = FontWeights.SemiBold; return x; }
    public static T Rand<T>(T e, double l, double o, double r, double u) where T : FrameworkElement { e.Margin = new Thickness(l, o, r, u); return e; }
    public static StackPanel Reihe(params UIElement[] e) { return Stapel(Orientation.Horizontal, e); }
    public static StackPanel Spalte(params UIElement[] e) { return Stapel(Orientation.Vertical, e); }
    static StackPanel Stapel(Orientation o, UIElement[] e) { var s = new StackPanel { Orientation = o }; foreach (var x in e) if (x != null) { var f = x as FrameworkElement; if (o == Orientation.Horizontal && f != null) f.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(x); } return s; }
    public static Button Knopf(object inhalt, Action a, bool haupt = false) { var b = new Button { Content = inhalt is string ? Spr.T((string)inhalt) : inhalt }; b.Click += (s, e) => a(); if (haupt) Haupt(b, true); return b; }
    // Knopf mit Symbol vor dem Text; ohne Text ein runder Symbolknopf
    public static Button Knopf(string symbol, string t, Action a, bool haupt = false) {
        var b = Knopf(null, a, haupt); Beschrifte(b, symbol, t); if (t == null) { b.Width = b.Height = 40; b.Padding = new Thickness(0); b.Tag = new CornerRadius(20); } return b; }
    public static void Beschrifte(Button b, string symbol, string t) { var z = (System.Windows.Shapes.Path)Zeichen(symbol, 17, null); z.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { Source = b }); if (t == null) { b.Content = z; return; } var x = Text(t); x.SetBinding(TextBlock.FontSizeProperty, new System.Windows.Data.Binding("FontSize") { Source = b }); x.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { Source = b }); x.Margin = new Thickness(9, 0, 0, 0); x.TextWrapping = TextWrapping.NoWrap; b.Content = Reihe(z, x); }
    public static void Haupt(Button b, bool ja) { b.Background = ja ? F.Akzent : F.Hoch; b.Foreground = ja ? F.Dunkel : F.Text; }
    public static Border Karte(UIElement e, double innen = 18) { return new Border { Child = e, Background = F.Flaeche, CornerRadius = new CornerRadius(20), Padding = new Thickness(innen) }; }
    // Auswahl nebeneinander, genau eins ist gewählt
    public static Border Wahl(string[][] werte, Func<string> ist, Action<string> setze) {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; var l = new List<Button>(); Action male = () => { for (int i = 0; i < l.Count; i++) { bool ja = werte[i][0] == ist(); l[i].Background = ja ? F.Text : Brushes.Transparent; l[i].Foreground = ja ? F.Dunkel : F.Text2; } };
        foreach (var w in werte) { var k = w[0]; var b = Knopf(w[1], () => { setze(k); male(); }); b.FontSize = 13.5; b.Padding = new Thickness(10, 6, 10, 6); b.Tag = new CornerRadius(9); l.Add(b); p.Children.Add(b); } male();
        return new Border { Child = p, Background = F.Flaeche, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center }; }
    // Schalter nebeneinander, jeder für sich an oder aus
    public static Border Schalter(string[] namen, Func<int, bool> ist, Action<int> tu) {
        var p = new StackPanel { Orientation = Orientation.Horizontal }; var l = new List<Button>(); Action male = () => { for (int i = 0; i < l.Count; i++) { bool ja = ist(i); l[i].Background = ja ? F.Akzent : Brushes.Transparent; l[i].Foreground = ja ? F.Dunkel : F.Text2; } };
        for (int i = 0; i < namen.Length; i++) { int k = i; var b = Knopf(namen[i], () => { tu(k); male(); }); b.FontSize = 13.5; b.Padding = new Thickness(9, 6, 9, 6); b.Margin = new Thickness(i == 0 ? 0 : 3, 0, 0, 0); b.Tag = new CornerRadius(9); l.Add(b); p.Children.Add(b); } male();
        return new Border { Child = p, Background = F.Flaeche, CornerRadius = new CornerRadius(12), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center }; }
    public static StackPanel Sterne(int n, double gr) { var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; for (int i = 0; i < 3; i++) p.Children.Add(Rand(Zeichen("ph-star-fill", gr, i < n ? F.Sonne : F.B("#2C4358")), 1.5, 0, 1.5, 0)); return p; }
    // Rollbereich; unten läuft er weich aus, solange noch etwas kommt
    public static Grid Rollen(UIElement e, Color? grund = null, double rund = 0) {
        var s = new ScrollViewer { Content = e, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, PanningMode = PanningMode.VerticalOnly, Focusable = false, Background = Brushes.Transparent /* sonst griffe Wischen nur auf den Knöpfen */ }; var c = grund ?? F.C("#0F1A28"); var aus = new Border { Height = 34, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 12, 0), IsHitTestVisible = false, Visibility = Visibility.Collapsed, CornerRadius = new CornerRadius(0, 0, 0, rund), Background = F.Verlauf(Color.FromArgb(0, c.R, c.G, c.B), c, 90) };
        s.ScrollChanged += (o, x) => aus.Visibility = s.ScrollableHeight - s.VerticalOffset > 4 ? Visibility.Visible : Visibility.Collapsed; var g = new Grid(); g.Children.Add(s); g.Children.Add(aus); return g; }
    public static void Blende(UIElement e, double nach, double ms, double warten = 0) { e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(nach, TimeSpan.FromMilliseconds(ms)) { BeginTime = TimeSpan.FromMilliseconds(warten) }); }

    // Programmsymbol: drei Tasten auf Abendrot
    public static BitmapSource Logo(int gr) {
        var v = new DrawingVisual(); using (var d = v.RenderOpen()) Logo(d, gr); var b = new RenderTargetBitmap(gr, gr, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b; }
    public static void Logo(DrawingContext d, double g) {
        d.DrawRoundedRectangle(F.Verlauf(F.C("#FFB454"), F.C("#F2557A"), 60), null, new Rect(0, 0, g, g), g * .24, g * .24);
        d.PushClip(new RectangleGeometry(new Rect(g * .16, g * .2, g * .68, g * .6), g * .07, g * .07)); double w = g * .68 / 3; for (int i = 0; i < 3; i++) d.DrawRoundedRectangle(Brushes.White, null, new Rect(g * .16 + i * w + g * .012, g * .2, w - g * .024, g * .6), g * .035, g * .035);
        for (int i = 1; i < 3; i++) d.DrawRoundedRectangle(F.Dunkel, null, new Rect(g * .16 + i * w - w * .32, g * .14, w * .64, g * .42), g * .035, g * .035); d.Pop();
    }
#if PROBE
    // Schreibt das Symbol als .ico in mehreren Größen
    public static void SchreibeIco(string datei) {
        var gr = new[] { 16, 24, 32, 48, 64, 256 }; var png = gr.Select(g => { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(Logo(g))); using (var m = new MemoryStream()) { e.Save(m); return m.ToArray(); } }).ToArray();
        using (var w = new BinaryWriter(File.Create(datei))) { w.Write((short)0); w.Write((short)1); w.Write((short)gr.Length); int o = 6 + 16 * gr.Length; for (int i = 0; i < gr.Length; i++) { w.Write((byte)(gr[i] % 256)); w.Write((byte)(gr[i] % 256)); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(o); o += png[i].Length; } foreach (var p in png) w.Write(p); }
    }
#endif
}
}
