// Im Raum bestimmen auch andere, was hier aus dem Lautsprecher kommt. Damit niemand jemandem in die Ohren brüllen kann, gibt es eine Decke für alles zusammen:
// Jeder Ton zählt mit seiner Stärke und der Lautstärke seiner Spur. Ist die Summe größer, als ein volles Set sie braucht, wird das Ganze so lange leiser. Allein am Gerät gilt sie nicht
using System;

namespace Klavier {
partial class Klang {
    sealed class Grenze {
        const int N = 512; readonly int[] kanal = new int[N], ton = new int[N]; readonly double[] kraft = new double[N], seit = new double[N], aus = new double[N]; int n; readonly double[] spur = new double[224]; public double Senke = 1, Zuletzt, Hoechste; public Grenze() { for (int i = 0; i < spur.Length; i++) spur[i] = 1; }
        public void Spur(int k, double laut) { if (k >= 0 && k < spur.Length) spur[k] = laut; }
        public void An(int k, int t, int v, double z) { double a = v / 127.0 * (v / 127.0) * (k >= 0 && k < spur.Length ? spur[k] : 1); int p = n < N ? n++ : 0; if (n == N) for (int i = 1; i < N; i++) if (seit[i] < seit[p]) p = i; kanal[p] = k; ton[p] = t; kraft[p] = a; seit[p] = z; aus[p] = 1e18; }
        public void Aus(int k, int t, double z) { for (int i = 0; i < n; i++) if (kanal[i] == k && ton[i] == t && aus[i] > 1e17) aus[i] = z; }
        // Im ersten Augenblick addieren sich gleichzeitige Töne fast ganz
        public double Summe(double z) { double s = 0; for (int i = 0; i < n; i++) { double a = kraft[i] * (.45 + .55 * Math.Exp(-(z - seit[i]) / .9)) * (z > aus[i] ? Math.Exp(-(z - aus[i]) / .25) : 1); if (z - aus[i] > 2) { n--; kanal[i] = kanal[n]; ton[i] = ton[n]; kraft[i] = kraft[n]; seit[i] = seit[n]; aus[i] = aus[n]; i--; continue; } s += a; } return s; }
        // Sofort leiser, langsam wieder lauter
        public bool Takt(double z) { double s = Summe(z), will = s > Decke ? Decke / s : 1, alt = Senke; Hoechste = Math.Max(Hoechste, s); double dt = Math.Max(0, Math.Min(.5, z - Zuletzt)); Zuletzt = z; Senke = will < Senke ? will : Math.Min(will, Senke + (1 - Senke) * dt / .8 + dt * .05); return Senke != alt; }
    }
    public const double Decke = 11; Grenze grenze; readonly object grenzSchloss = new object(); double lautJetzt = .6; Func<double> grenzUhr; internal double GrenzSenke { get { var g = grenze; return g == null ? 1 : g.Senke; } } internal double GrenzHoechste { get { var g = grenze; return g == null ? 0 : g.Hoechste; } }
    public void Begrenze(bool an, Func<double> uhr = null) { lock (grenzSchloss) { if (an == (grenze != null)) return; grenzUhr = uhr ?? (() => Environment.TickCount / 1000.0); grenze = an ? new Grenze() : null; if (an) for (int i = 0; i < 224; i++) grenze.Spur(i, spurLaut[i] > 0 ? spurLaut[i] : 1); if (!an) Fs.fluid_synth_set_gain(synth, (float)lautJetzt); } }
    // Von Zeit zu Zeit aufrufen, damit es wieder lauter wird
    public void Begrenzt() { if (grenze == null) return; lock (grenzSchloss) if (grenze != null && grenze.Takt(grenzUhr())) Fs.fluid_synth_set_gain(synth, (float)(lautJetzt * grenze.Senke)); }
    void GrenzeAn(int k, int t, int v) { lock (grenzSchloss) { if (grenze == null) return; grenze.An(k, t, v, grenzUhr()); } Begrenzt(); } void GrenzeAus(int k, int t) { lock (grenzSchloss) if (grenze != null) grenze.Aus(k, t, grenzUhr()); }
    readonly double[] spurLaut = new double[224]; void GrenzeSpur(int k, double pegel, double laut) { if (k < 0 || k >= 224) return; spurLaut[k] = Math.Min(laut, 1.61 / Math.Max(.01, pegel)); lock (grenzSchloss) if (grenze != null) grenze.Spur(k, spurLaut[k]); }
}
}
