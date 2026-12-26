// Der Windows-Bildschirmschoner: eine kleine .scr-Datei, die das Programm daneben als Bildschirmschoner startet.
// Windows ruft sie mit /s (los), /p Fensternummer (kleine Vorschau) oder /c (Einstellungen) auf
using System;
using System.IO;
using System.Linq;
using System.Reflection;
[assembly: AssemblyTitle("Onno geht spazieren · Onno Goes for a Walk")]
[assembly: AssemblyProduct("Onno geht spazieren · Onno Goes for a Walk")]
[assembly: AssemblyVersion("1.0.0.0")]
static class Starter {
    [STAThread] static int Main(string[] a) {
        try { var f = new[] { "*Klavier.exe", "*Piano.exe" }.SelectMany(x => Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, x)).OrderBy(x => x.Length).FirstOrDefault(); if (f == null) return 1; if (a.Length == 0) a = new[] { "/c" }; return (int)Assembly.LoadFrom(f).EntryPoint.Invoke(null, new object[] { a }); }
        catch (Exception) { return 1; } }
}
