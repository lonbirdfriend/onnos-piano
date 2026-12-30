// Der Knopf „Teilen“ im Studio: Link verschicken, auf dem Board zeigen oder als Musikdatei speichern. Das Blatt dazu zeigt im Browser die Seite (netz/konto/verschicken.js), unter Windows TeilenWindows.cs
using System.Windows;
using System.Windows.Controls;

namespace Klavier {
partial class Fenster {
    // In der Farbe des Hauptknopfs, aber so klein wie die Knöpfe daneben. Text, sobald Platz ist
    Button TeilenKnopf(bool text) { var b = Ui.Knopf("st-teilen", text ? "Teilen" : null, SongTeilen, true); if (text) { b.FontSize = 14; b.Padding = new Thickness(12, 7, 13, 7); } else b.Width = b.Height = 36; b.ToolTip = Tipp("Song teilen: Link verschicken, auf dem Board zeigen oder als Musikdatei"); b.Margin = new Thickness(10, 0, 0, 0); return b; }
    internal void SongTeilen() { if (studio == null || studio.Bausteine.Count == 0) { Hinweis("ph-music-notes-fill", "Leg erst einen Baustein auf eine Spur.", cGelb); return; } studio.Halt(); StudioStand(); var t = studio.Text(); Online.Teilen(this, Wellenklang.FuersNetz(t), SongVorschlag, t == unberuehrt); }
    internal void SongAlsMusik() { if (studio != null) StudioExport(); }
}
}
