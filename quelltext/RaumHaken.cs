// Was die Räume am Studio und am Pult brauchen, ohne dass es dort im Weg steht. Benutzt von Raum.cs
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Studio {
    // Ein Loop muss nach jedem Tempowechsel neu gestreckt werden
    public void LoopsNach() { if (P != null && loopsBpm != bpm && HatLoops) Neu(); }
    // Der Akkord, der bei diesem Schlag gilt, 0 bis 5
    int AkkordPult(double schlag) { int t = Math.Max(0, (int)(schlag / Takt)); return P.Stimmung >= 0 ? Stimmungen[P.Stimmung].Value[t % 4] : Harmonie[Math.Max(0, P.AktuelleSzene) * 16 + t % 16]; }
    // Zieht einen klingenden Ton auf den nächsten Ton des Akkords, der dann gilt. Durchgangstöne, die auch vorher nicht zum Akkord gehörten, bleiben
    internal int Heran(int ton, int alt, int neu) { if (alt == neu || alt < 0 || alt > 5 || Drin(ton - Versatz, neu)) return ton; if (!Drin(ton - Versatz, alt) && LeiterDrin(ton - Versatz)) return ton; for (int d = 1; d < 7; d++) { if (Drin(ton - Versatz - d, neu)) return ton - d; if (Drin(ton - Versatz + d, neu)) return ton + d; } return ton; }
    static bool LeiterDrin(int ton) { return Array.IndexOf(weiss, (ton % 12 + 12) % 12) >= 0; } internal int TasteFuer(int ton, Instrument i) { return Taste(Math.Max(0, Math.Min(127, ton)), i, Karte(i)); }

    partial class Pult {
        // ---------- Für den Raum ----------
        public Func<string, double, bool> VorGriff; /* wahr: der Raum macht das, mit allen zusammen */ public Func<int, bool> VorSzene; /* ebenso, -1 = alles aus */ public Func<int, bool> Darf; public double DropDeckel = 1; bool ruhig; public bool Ruhig { get { return ruhig; } set { if (ruhig == value) return; ruhig = value; wirken = true; } } // Ruhig: nur hier ist es still, der Takt läuft weiter
        internal int Akkord(double schlag) { return s.AkkordPult(schlag); }
        internal void WieDas(Pult o) { Raster = o.Raster; Auto = o.Auto; for (int i = 0; i < Reihen; i++) if (Szenen[i].Name != o.Szenen[i].Name || Szenen[i].Takte != o.Szenen[i].Takte || Szenen[i].Stimmung != o.Szenen[i].Stimmung) Szenen[i] = new Szene { Name = o.Szenen[i].Name, Takte = o.Szenen[i].Takte, Stimmung = o.Szenen[i].Stimmung }; bool seite = !Seite.SequenceEqual(o.Seite); o.Seite.CopyTo(Seite, 0); Weiter.Clear(); foreach (int w in o.Weiter) Weiter.Add(w); if (seite) wirken = true; } // im Schloss
        // Neues Tempo genau auf diesem Schlag. Der Anker zieht mit, sonst spränge der Takt
        public void TempoBei(double bei, double bpm) { lock (s.schloss) { spaeter.RemoveAll(x => x.Art == 3); if (s.spielt) spaeter.Add(new Spaet { Art = 3, T = Math.Max(bei, schlag), Lang = bpm }); } }
        void Umstellen(Spaet x) { ankerZeit += (x.T - ankerSchlag) * 60 / s.bpm; ankerSchlag = x.T; s.bpm = Math.Max(50, Math.Min(MaxBpm, x.Lang)); s.TempoFolgt(); s.Version++; }
        public bool HatAnker { get { return anker; } } public bool Laeuft { get { return s.spielt; } } internal bool WirdLauter { get { return s.will; } }
        public void DropAn(double bei) { lock (s.schloss) if (s.spielt && dropSeit < 0) dropSeit = bei; wirken = true; }
        // Alle haben losgelassen: Auf diesem Schlag setzt alles wieder ein
        public void DropEnde(double bei) { lock (s.schloss) { if (dropSeit < 0) return; dropSeit = -1; DropDeckel = 1; if (s.spielt) { spaeter.RemoveAll(x => x.Art == 2); spaeter.Add(new Spaet { Art = 2, T = Math.Max(bei, schlag) }); } else Stotter = 0; } wirken = true; }
        internal double SzeneWann { get { return szeneSoll >= 0 ? szeneWann : -1; } }
    }
}
}
