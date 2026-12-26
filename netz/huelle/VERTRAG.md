# Browser-Hülle: Aufteilung

Alles in einem Assembly, Namensräume und öffentliche Namen genau wie WPF, nur die Mitglieder aus `benutzt.txt`. C# (modernes .NET erlaubt), keine Fremdpakete.

| Datei | Inhalt | wer |
|---|---|---|
| Grund.cs | DependencyObject, Freezable, Listen | Hauptsitzung |
| Zahlen.cs | Point, Vector, Size, Rect, Int32Rect, Matrix, Thickness, CornerRadius, GridLength, Duration, Color, Colors, ColorConverter | Geometrie |
| Form.cs | Transform und Kinder, Geometry und Kinder, PathFigure/Segmente, StreamGeometryContext, Pen, DashStyle, Pinsel, HitTest-Hilfen | Geometrie |
| Schrift.cs | FontFamily, Typeface, FontWeight(s), FontStyle(s), FontStretch(es), GlyphTypeface, GlyphRun, FormattedText, Satz | Geometrie |
| Bewegung.cs, Element.cs, Behaelter.cs, Steuer.cs, Eingabe.cs, Zeichnen.cs, Rahmen.cs, Bild.cs | Baum, Layout, Eingabe, Bewegung, Zeichnen, Fenster | Hauptsitzung |

## Innere Schnittstellen, die die Hauptsitzung benutzt

- `Geometry`: `internal void Pfad(PfadListe p)` schreibt Befehle mit angewandter eigener `Transform`: 0=M x y, 1=L x y, 2=C 6 Zahlen, 3=Q 4 Zahlen, 4=Z; Bögen als C. `internal bool Gefuellt(int figur)`. `internal bool Enthaelt(Point p)`, `internal bool AufStrich(Pen s, Point p)`, `public Rect Bounds`, `internal Rect RandBounds(Pen s)`. `internal FillRule Regel`. Nicht gefüllte Figuren (isFilled=false) und nicht gestrichene Abschnitte (isStroked=false) müssen getrennt abrufbar sein: `PfadListe` mit `Fuell` und `Strich`, beide `List<double>`; gleich, wenn sie sich nicht unterscheiden (dieselbe Liste).
- `Pen`, `Brush`: Eigenschaften wie WPF, `Freezable`, `Clone()`, melden Änderungen über `Neu()`. `SolidColorBrush.ColorProperty`, `RotateTransform.AngleProperty`, `ScaleTransform.ScaleX/YProperty`, `TranslateTransform.X/YProperty` mit `Bewege`/`Ruhe` (siehe `Wert` in Grund.cs).
- `Satz.Setze(IList<Lauf> laeufe, double breite, bool umbruch, TextTrimming auslassung, TextAlignment buendig, double zeilenHoehe /* NaN = Schrift */, int hoechstZeilen)` → `Zeilen` (`Y, Hoehe, Grundlinie, Stuecke`), `Breite`, `BreiteMitLeer`, `Hoehe`. `Lauf { string Text; Typeface Schrift; double Groesse; Brush Farbe; }`, `Stueck { string Text; double X, Breite; Lauf Lauf; }`. Maße wie WPF im Modus Ideal, Umbruch wie WPF, Zeilenumbruch \n.
