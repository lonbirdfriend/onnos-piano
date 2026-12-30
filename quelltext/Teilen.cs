// Der Knopf „Teilen“ im Studio: Link verschicken, auf dem Board zeigen oder als Musikdatei speichern. Das Blatt dazu zeigt im Browser die Seite (netz/konto/verschicken.js), unter Windows TeilenWindows.cs
using System;
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    // In der Farbe des Hauptknopfs, aber so klein wie die Knöpfe daneben. Text, sobald Platz ist
    Button TeilenKnopf(bool text) { var b = Ui.Knopf("st-teilen", text ? "Teilen" : null, SongTeilen, true); if (text) { b.FontSize = 14; b.Padding = new Thickness(12, 7, 13, 7); } else b.Width = b.Height = 36; b.ToolTip = Tipp("Song teilen: Link verschicken, auf dem Board zeigen oder als Musikdatei"); b.Margin = new Thickness(10, 0, 0, 0); return b; }
    internal void SongTeilen() { if (studio == null || studio.Bausteine.Count == 0) { Hinweis("ph-music-notes-fill", "Leg erst einen Baustein auf eine Spur.", cGelb); return; } Hinaus(t => Online.Teilen(this, t, SongVorschlag, studio.Text() == unberuehrt)); }
    // Der Server kennt noch nicht alles, was ein Song haben kann. Das steht da, bevor etwas hinausgeht. Ohne Server gibt es ohnehin keinen Link, dann ist auch nichts zu fragen
    void Hinaus(Action<string> weiter) {
        studio.Halt(); StudioStand(); var t = studio.TeilbareFassung(); if (t.Fehlt.Count == 0 || !Online.Da) { weiter(t.Text); return; }
        bool zuWenig = t.ZuWenig; Action musik = () => { DeckeZu(); SongAlsMusik(); }, trotzdem = () => { DeckeZu(); weiter(t.Text); };
        var s = Ui.Spalte(Ui.Rand(Ui.Fett("Das kommt nicht mit", 26), 0, 0, 44, 12)); foreach (var x in t.Fehlt) { var z = new DockPanel { Margin = new Thickness(0, 0, 0, 9) }; var p = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Background = F.Sonne, Margin = new Thickness(2, 9, 12, 0), VerticalAlignment = VerticalAlignment.Top }; DockPanel.SetDock(p, Dock.Left); z.Children.Add(p); z.Children.Add(Ui.Text(Spr.Roh(x), 16)); s.Children.Add(z); }
        s.Children.Add(Ui.Rand(Ui.Text(zuWenig ? "Ohne das bleibt für einen Link zu wenig übrig. In der Musikdatei klingt dein Song genau so wie hier." : "In der Musikdatei klingt dein Song genau so wie hier.", 16, F.Text2), 0, 6, 0, 0));
        var m = Ui.Knopf("st-note-datei", Spr.Roh(Spr.T("Als Musikdatei", "teilen")), musik, zuWenig); var kn = new WrapPanel { Margin = new Thickness(0, 18, 0, 0) }; if (!zuWenig) kn.Children.Add(Ui.Knopf("st-teilen", "Trotzdem teilen", trotzdem, true)); kn.Children.Add(m); foreach (Button b in kn.Children) { b.FontSize = 16; b.MinHeight = 44; b.Margin = new Thickness(0, 0, 8, 8); } s.Children.Add(kn); Decke(s, 520); deckeJa = zuWenig ? musik : trotzdem; }
    internal void SongAlsMusik() { if (studio != null) StudioExport(); }
}
}
