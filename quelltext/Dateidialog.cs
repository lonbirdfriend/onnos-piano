// Der Dateidialog von Windows verstellt das Arbeitsverzeichnis, je nachdem, wo jemand gerade blättert. Das Programm findet Lieder, Texte und Bilder aber von seinem Ordner aus, auch während der Dialog offen ist.
// Darum gehen alle Dialoge über diese eine Stelle: Sie bittet Windows, es zu lassen, sieht währenddessen nach und stellt es am Ende in jedem Fall zurück
using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Klavier {
static class Dateidialog {
    static string Daheim { get { return AppDomain.CurrentDomain.BaseDirectory; } }
    public static void Zurueck() { if (!string.Equals(Environment.CurrentDirectory.TrimEnd('\\'), Daheim.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) Environment.CurrentDirectory = Daheim; }
    // Die Dateien oder null. zeig gibt es nur für die Prüfung
    public static string[] Zeig(OpenFileDialog d, Window f, Func<bool> zeig = null) {
        d.RestoreDirectory = true; return Hier(zeig ?? (() => d.ShowDialog(f) == true)) ? d.FileNames : null; }
    // Dasselbe, nur geht es danach in tu weiter: Im Browser kommen die Dateien erst später
    public static void Frag(OpenFileDialog d, Window f, Action<string[]> tu) {
#if NETZ
        Netz.Waehle(d.Filter, d.Multiselect, tu);
#else
        var l = Zeig(d, f); if (l != null) tu(l);
#endif
    }
    // Das Arbeitsverzeichnis bleibt, solange tu läuft. Auch der Druckdialog kann einen Dateidialog öffnen, nämlich beim Drucken in eine PDF-Datei
    public static bool Hier(Func<bool> tu) {
        var u = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(50) }; u.Tick += (s, e) => Zurueck(); u.Start();
        try { return tu(); } finally { u.Stop(); Zurueck(); } }
    // Ein Pfad im Ordner vom Programm, egal wo das Arbeitsverzeichnis gerade steht. Für alles, was nebenher lädt oder sichert
    public static string Fest(string f) { return Path.IsPathRooted(f) ? f : Path.GetFullPath(Path.Combine(Daheim, f)); }
}
}
