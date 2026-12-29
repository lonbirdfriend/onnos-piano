// Teile: benannte Abschnitte der Zeitleiste (Intro, Strophe, Refrain …), dahinter der Schlussstrich und die Ideen. Ohne Oberfläche
// Beschrieben in arbeit/studio-teile.md. „Teil“ heißt im Klangkern schon ein Baustein in der Wiedergabe, darum hier SongTeil
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Klavier {
// Name, Farbe (0 bis 7, die Oberfläche hat die Palette) und Länge gehören dem Teil. Von ergibt sich aus der Reihenfolge. Das Objekt bleibt beim Umbauen dasselbe, nur Öffnen und Rückgängig machen neue
class SongTeil { public string Name = ""; public int Farbe; public int Von { get; internal set; } public int Takte { get; internal set; } public int Bis { get { return Von + Takte; } } public double Start { get { return Von * Studio.Takt; } } public double Ende { get { return Bis * Studio.Takt; } } }
class Songform { public string Id, Name, Satz; public static readonly Songform[] Alle = new Songform[0]; }
class Vorschlag { public string Id, Name; } // ohnebass, nurakkorde, pause
class Geholt { public readonly List<SongTeil> Teile = new List<SongTeil>(); public readonly List<string> Hinweise = new List<string>(); }
class Schritt { public string Id, Name, Rolle; } // Id: anfang, spur, teil, song, fertig. Rolle nur bei spur: beat, bass, akkorde, melodie
class Teilbar { public string Text; public readonly List<string> Fehlt = new List<string>(); }

partial class Studio {
    readonly List<SongTeil> songteile = new List<SongTeil> { new SongTeil { Name = "Teil 1", Takte = 4 } };
    public IList<SongTeil> SongTeile { get { return songteile.AsReadOnly(); } } // immer mindestens einer, lückenlos ab Takt 0
    public int Schluss { get { return songteile[songteile.Count - 1].Bis; } } // Takt, an dem der Song aufhört. Teile dahinter sind Ideen
    public double SongEnde { get { return Ende; } } // in Schlägen: So weit spielen Abspielen und Musikdatei
    public bool TeileEigen { get { return false; } } // false: noch nie eingeteilt, dann ist der ganze Song ein Teil
    public bool IstIdee(SongTeil t) { return t.Von >= Schluss; }
    public SongTeil TeilBei(double schlag) { return songteile[0]; }
    public int FreieTakte { get { return MaxTakte - songteile.Sum(t => t.Takte); } }
    public string TeilGrund { get; private set; } // warum das Letzte nicht ging, zum Anzeigen; null = ging
    // Jedes davon ist ein Schritt fürs Rückgängig. null oder false: ging nicht, siehe TeilGrund
    public SongTeil NeuerTeilDaraus(SongTeil t) { return null; }
    public bool TeilSchieb(SongTeil t, int nach) { return false; } // nach: Platz in SongTeile, der danach gilt
    public static int Rast(double takte, bool fein = false) { return 4; } // auf 1, 2, 4, 8, 16, sonst ganze Takte
    public bool TeilLang(SongTeil t, int takte) { return false; }
    public bool TeilTrennen(SongTeil t, int takt) { return false; }
    public bool TeilWeg(SongTeil t) { return false; }
    public void TeilName(SongTeil t, string name) { }
    public void TeilFarbe(SongTeil t, int farbe) { }
    public bool IdeeInSong(SongTeil t, int nach = -1) { return false; } // -1: ans Ende vom Song
    public bool AusSong(SongTeil t) { return false; }
    public void TeileVorschlagen() { }
    public List<SongTeil> TeileIn(string text) { return new List<SongTeil>(); } // was ein anderer Song anzubieten hat
    public Geholt TeileHolen(string text, ICollection<int> welche = null) { return null; } // welche: Plätze aus TeileIn, null = alle
    public bool MachSong(Songform f) { return false; }
    public List<Vorschlag> Vorschlaege(SongTeil t) { return new List<Vorschlag>(); }
    public bool Nimm(Vorschlag v, SongTeil t) { return false; }
    public Schritt NaechsterSchritt() { return null; } // genau einer, null = Ruhe
    public bool SchrittRuhe { get; set; } // weggetippt, gilt für diesen Song
    public string Rolle(int spur) { return ""; } // beat, perk, bass, akkorde, melodie, stimme, effekt, "" = leer
    public Teilbar TeilbareFassung() { return null; }
    // Nur in diesem Teil: schneidet die Bausteine an den Grenzen und gibt sie her. Merke() vorher macht der Aufrufer, einmal je Handgriff
    public List<Baustein> NurHier(int spur, SongTeil t) { return new List<Baustein>(); }
    public void KlangHier(int spur, SongTeil t, string was, double wert) { } // was: laut, hall, echo, schweben, dumpf; ersetzt den Wert der Spur
    // Eingespieltes oder Aufgenommenes in eine Kachel. Überschreibt nie: Tasten kommen dazu, ein Klang am Stück bekommt eine neue Spur. Gibt die Spur zurück, -1 = kein Platz
    public int FuelleKachel(int spur, SongTeil t, Muster m, double abSchlag = 0) { return -1; }
}
}
