// Live: derselbe Song zum Spielen. Kachel = Spur mal Teil, je Spur ein eigener Ablauf im Kreis. Regeln in arbeit/studio-konzept.md, Abschnitt 4
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Studio {
    LiveSpiel live; public LiveSpiel Live { get { return live ?? (live = new LiveSpiel(this)); } }

    internal partial class LiveSpiel {
        readonly Studio s; public LiveSpiel(Studio s) { this.s = s; }
        public bool An { get; set; } // Umschalten geht auch beim Spielen
        public bool Endet { get { return false; } } // schon auf „Song“ gestellt, die Runde läuft noch zu Ende
        public SongTeil Fuehrt { get { return s.songteile[0]; } } public SongTeil FuehrtBald { get { return null; } } // bestellte Spalte
        public double RundeStand { get { return 0; } } // 0 bis 1 im führenden Teil
        public bool HatWas(int spur, SongTeil t) { return false; }
        public SongTeil Spielt(int spur) { return null; } // null = still
        public bool Wartet(int spur) { return false; } public SongTeil Soll(int spur) { return null; } // Soll gilt nur, wenn Wartet: null = wird still
        public double Wann(int spur) { return 0; } // in so vielen Schlägen
        public double Fuellt(int spur) { return 0; } // 0 bis 1, für den Rand, der sich füllt
        public double Stand(int spur) { return 0; } // 0 bis 1 in der Kachel
        public bool Tippe(int spur, SongTeil t) { return false; } // false = leere Kachel, dann anbieten statt starten
        public void Starte(SongTeil t) { } public void Lass(int spur) { } public void LassSpalte() { } public void Still(int spur) { }
        public bool LaeuftWeiter(int spur, SongTeil t) { return false; } public void SetzeWeiter(int spur, SongTeil t, bool ja) { }
        public bool Gezogen(int spur, SongTeil t) { return true; } public void SetzeGezogen(int spur, SongTeil t, bool ja) { } // Festes auf den Akkord des führenden Teils ziehen, je Kachel, von selbst an
        public SongTeil SoBehalten() { return null; } // null: ging nicht, siehe Studio.TeilGrund
        public bool Schreibt { get { return false; } } public int Geschrieben { get { return 0; } } public int RestTakte { get { return MaxTakte; } } public bool Voll { get { return false; } }
        public void SchreibMit() { } public string SchreibFertig() { return null; } // der neue Song als Text für Studio.Lies, null = nichts zu hören gewesen
        public bool NimmAuf(Instrument i, int spur) { return false; } // eine Runde in die Kachel des führenden Teils, danach kommt Studio.Aufgenommen
    }
}
}
