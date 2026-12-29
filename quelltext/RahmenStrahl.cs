// Der Zeitstrahl im neuen Rahmen: nur die gewählte Spur zeigen, senkrecht rollen, und die Spurköpfe, die Song und Live gemeinsam haben
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klavier {
partial class Zeitstrahl {
    // Nur: Ist unten das Feld offen und stehen die Tasten da, bleibt für eine Spur Platz. Dann lieber eine richtig als acht als Striche
    int nur = -1; public int Nur { get { return nur >= 0 && nur < s.Spuren.Count ? nur : -1; } set { if (nur == value) return; nur = value; AbY = 0; Halte(); } }
    public double AbY; int Reihen { get { return Nur >= 0 ? 1 : Math.Max(1, s.Spuren.Count); } }
    double Spurplatz { get { return Math.Max(Mindest, ActualHeight - Lineal - Akkordzeile - Unten); } } public double Spurhoehe { get { return Math.Min(Zeile * Reihen, Spurplatz); } } double Ueber { get { double u = Zeile * Reihen - Spurplatz; return u > 1 ? u : 0; } }
    bool Zeigt(int i) { return Nur < 0 || Nur == i; } public double Oben(int spur) { return Y(spur); }
    public void RolleHoch(double um) { double vor = AbY; AbY = Math.Max(0, Math.Min(Ueber, AbY + um)); if (AbY != vor) { InvalidateVisual(); if (Rollt != null) Rollt(); } }
    public void ZeigeSpur(int i) { if (Ueber <= 0 || i < 0) return; double y = i * Zeile; if (y < AbY) RolleHoch(y - AbY); else if (y + Zeile > AbY + Spurplatz) RolleHoch(y + Zeile - AbY - Spurplatz); }
    public bool AufBild; public bool Schwebend { get { return geist != null; } }
    public Action<DrawingContext, double, double> Dahinter; // was noch über den Spuren liegt: der Schlussstrich
    public double Ort(double schlag) { return X(schlag); } public double Schlagbei(double x) { return B(x); }

    public void MaleKopf(DrawingContext d, int i, double y, double z, bool heiss) {
        double k = Kopf; var sp = s.Spuren[i]; var erstes = s.Bausteine.Where(b => b.Spur == i).OrderBy(b => b.Start).FirstOrDefault(); var mit = erstes == null ? sp.Mit : s.Klingt(erstes); var c = mit == null ? F.C("#2C4358") : erstes == null ? F.Gruppe(mit.Gruppe) : StudioPakete.Farbe(erstes.M, mit); if (Studio.Schweigt(s.Spuren, i)) c = F.Misch(c, F.cFlaeche, .66);
        d.DrawRoundedRectangle(i == SpurWahl ? F.Text : heiss ? F.B("#26394D") : F.Flaeche, null, new Rect(0, y + 1, k - 5, z - 2), 9, 9); double q = Math.Min(38, z - 8); d.DrawRoundedRectangle(F.Pinsel(c), null, new Rect(5, y + (z - q) / 2, q, q), q * .28, q * .28); Zeichen(d, mit == null ? "ph-plus-bold" : mit.Symbol, 5 + q / 2, y + z / 2, q * (mit == null ? .5 : .74), mit == null ? F.Text2 : F.Dunkel); var tinte = i == SpurWahl ? F.Dunkel : F.Text;
        bool laut = z >= 52; Anzeige.Kopf(d, sp.Name != null ? Anzeige.Name(sp.Name, true) : mit == null ? Spr.F("Spur {0}", i + 1) : StudioBild.OhneFach(Anzeige.Von(mit)), q + 13, y + z / 2 - (laut ? 9 : 0), Schmal ? 12 : 13.5, k - q - 13 - 36, z, mit == null ? F.Text2 : tinte);
        if (laut) { double bx = q + 13, bw = k - q - 13 - 40; d.DrawRoundedRectangle(i == SpurWahl ? F.B("#C3CDD6") : F.B("#2C4358"), null, new Rect(bx, y + z / 2 + 10, bw, 5), 2.5, 2.5); d.DrawRoundedRectangle(F.Pinsel(c), null, new Rect(bx, y + z / 2 + 10, Math.Max(5, bw * Math.Min(1, sp.Laut / 1.3)), 5), 2.5, 2.5); }
        Zeichen(d, sp.Stumm ? "ph-speaker-slash-fill" : "ph-speaker-high-fill", k - 21, y + z / 2, 16, sp.Stumm ? F.Falsch : i == SpurWahl ? F.Dunkel : F.Text2);
    }
}
}
