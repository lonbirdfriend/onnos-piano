// Was beim ersten Öffnen einer Seite sonst das Bild anhält, passiert hier vorher im Hintergrund: die Pakete vom Studio lesen und den Programmcode übersetzen.
// .NET übersetzt jede Funktion erst, wenn sie zum ersten Mal dran ist. Beim Studio sind das tausende auf einen Schlag
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Klavier {
static class Vorwaermen {
    public static volatile bool Fertig; public static int Zahl; public static double Pakete, Dauer; public static string Fehler;
    const BindingFlags alles = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    public static void Los(List<Instrument> instrumente, Func<bool> spaeter) {
#if NETZ
        Fertig = true; return;
#endif
        if (Fertig) return; warten = spaeter; new Thread(() => { try { var u = Stopwatch.StartNew(); StudioPakete.Alle(instrumente); Pakete = u.Elapsed.TotalMilliseconds; seit = uhr.Elapsed.TotalMilliseconds; var typen = typeof(Vorwaermen).Assembly.GetTypes(); foreach (var t in typen) if (Array.IndexOf(klassen, Ganz(t).Name) >= 0) Uebersetze(t, false); foreach (var t in typen) if (Ganz(t) == typeof(Fenster)) Uebersetze(t, true); Dauer = u.Elapsed.TotalMilliseconds; } catch (Exception e) { Fehler = e.ToString(); } Fertig = true; }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Vorwaermen" }.Start(); }
    // Kleine Häppchen: nach jeweils 4 ms Arbeit doppelt so lange Pause, und auf einem schwachen Rechner erst, wenn das Titelbild vorbei ist, sonst wird das zäh
    static readonly Stopwatch uhr = Stopwatch.StartNew(); static double seit; static Func<bool> warten; static void Verschnaufe() { while (warten()) Thread.Sleep(200); double j = uhr.Elapsed.TotalMilliseconds, n = j - seit; if (n < 4) return; Thread.Sleep((int)Math.Min(40, n * 2)); seit = uhr.Elapsed.TotalMilliseconds; }
    // Nur was das Studio braucht: Alles zusammen kostet auf einem alten Laptop zu viel Rechenzeit, während vorn das Titelbild läuft. Vom Fenster zählen die Funktionen mit diesen Wörtern im Namen
    static readonly string[] klassen = { "Studio", "StudioPakete", "StudioKasten", "StudioBild", "StudioSpur", "StudioWuerfel", "StudioLichter", "StudioZeichen", "Zeitstrahl", "Regal", "RegalTeil", "Kachel", "TeileLeiste", "LiveBild", "Ablauf", "Baustein", "Muster", "Paket", "Fein", "Effekt", "EffektArt", "LoopKlaenge", "LoopTakte", "EigeneKlaenge", "Klangbild", "Klangdatei", "LetzterStand", "SongDatei", "Pegelmesser", "Tonleiter" };
    static readonly string[] woerter = { "Studio", "Regal", "Browser", "Paket", "Block", "Spur", "Strahl", "Kachel", "Fein", "Effekt", "Passt", "Tonart", "Stimmung", "Akkord", "Eigen", "Noten", "Export", "Sicher", "Muster", "Aufnahme", "Zoom", "Falle", "Wechsle", "Hinweis", "Tour" };
    static Type Ganz(Type t) { while (t.DeclaringType != null) t = t.DeclaringType; return t; }
    static bool Dran(string n) { if (n.Contains("Probe") || n.Contains("Pruef")) return false; foreach (var w in woerter) if (n.Contains(w)) return true; return false; }
    static void Uebersetze(Type t, bool auswahl) { if (t.ContainsGenericParameters || t.IsInterface) return; foreach (var m in t.GetMethods(alles)) if (!auswahl || Dran(m.Name)) Uebersetze(m); if (!auswahl) foreach (var m in t.GetConstructors(alles)) if (!m.IsStatic) Uebersetze(m); }
    static void Uebersetze(MethodBase m) { if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0 || (m.GetMethodImplementationFlags() & MethodImplAttributes.CodeTypeMask) != MethodImplAttributes.IL) return; try { RuntimeHelpers.PrepareMethod(m.MethodHandle); Zahl++; } catch (Exception) { } Verschnaufe(); } // was hier nicht geht, übersetzt .NET später wie immer
}
}
