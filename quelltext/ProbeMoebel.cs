// Selbsttest für die Möbelreihen (daten/kram/e*.txt): ganze Zimmer im gleichen Stil einrichten, und alles kommt in den Laden
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
partial class Fenster {
    // Je Zimmer: Name, dann Stücke als "id:farbe x y", ein ! dahinter spiegelt
    static readonly string[][] musterZimmer = {
        new[] { "jugendzimmer", "e9-punkte:0", "e9-hell:0", "e1-wolkenteppich:0 520 715", "e1-hochbett:0 232 632", "e1-fenster:0 560 230", "e1-schreibtisch:0 600 610", "e1-drehstuhl:0 640 650", "e1-pinnwand:0 850 190", "e1-wuerfelregal:0 880 625", "e1-sitzsack:0 850 745", "e1-klapprechner:0 592 446", "e1-kopfhoerer:0 940 352" },
        new[] { "kueche", "e9-kueche:0", "e9-karo:0", "e2-laeufer:0 500 700", "e2-kuehlschrank:0 105 610", "e2-unterschrank:0 300 610", "e2-herd:0 492 610", "e2-spuele:0 756 610", "e2-oberschrank:0 300 220", "e2-topfleiste:0 560 230", "e2-gewuerze:0 800 220", "e2-tisch:0 255 745", "e2-stuhl:0 80 760", "e2-barhocker:0 930 745", "e2-toaster:0 640 426", "e2-obst:0 320 588" },
        new[] { "bad", "e9-kacheln:2", "e9-bad:2", "e3-matte:2 480 690", "e3-dusche:2 140 610", "e3-waschtisch:2 390 610", "e3-spiegel:2 390 250", "e3-klo:2 560 610", "e3-handtuchhalter:2 640 250", "e3-regal:2 920 605", "e3-wanne:2 760 740", "e3-waeschekorb:2 90 745", "e3-becher:2 345 458" },
        new[] { "musikzimmer", "e9-notenzeilen:0", "diele-eiche:0", "e4-notenteppich:0 500 715", "e4-fluegel:0 270 640", "e4-platten:0 590 170", "e4-harfe:0 600 620", "e4-bandecke:0 820 605", "e4-cello:0 930 735", "e4-notenstaender:0 640 745", "e4-notenstapel:0 80 740" },
        new[] { "kajuete", "e9-kajuete:1", "e9-deck:0", "e5-tauteppich:1 500 710", "e5-koje:0 225 630", "e5-heckfenster:0 660 200", "e5-kartentisch:0 640 620", "e5-bootsregal:0 895 615", "e5-kapitaensstuhl:0 740 730", "e5-globus:0 120 760", "e5-laterne:0 740 452" },
        new[] { "wintergarten", "e9-farn:0", "diele-eiche:0", "e6-juteteppich:0 500 710", "e6-glasfront:0 480 220", "e6-monstera:0 90 610", "e6-korbsofa:0 330 640", "e6-blumentreppe:0 700 615", "e6-anlehnhaus:0 890 640", "e6-haengeampel:0 820 200", "e6-korbtisch:0 180 760", "e6-korbsessel:0 760 760" },
        new[] { "wohnzimmer", "tapete-friesenblau:0", "e9-hell:1", "e9-salon:0 500 710", "e8-buecherwand:1 210 610", "e8-vorhang:1 560 250", "e8-sofa:1 600 635", "e8-bogenlampe:1 850 620", "e8-bilderwand:1 860 180", "e8-couchtisch:1 640 770", "e8-sessel:1 130 740", "e8-pouf:1 330 770" } };
    void ProbeMoebel(Action<string, bool> ok, Action<string> foto) {
        var neu = Ding.Alle.Where(x => x.Id.Length > 2 && x.Id[0] == 'e' && char.IsDigit(x.Id[1]) && (x.IstMoebel || x.Platz == "tapete" || x.Platz == "diele")).ToList(); int farben = neu.Sum(x => x.Paletten.Count);
        ok("Neue Möbelreihen: " + neu.Count + " Stücke in " + farben + " Fassungen, jede mit 2 bis 4 Farben und Spruch", neu.Count >= 100 && neu.All(x => x.Paletten.Count >= 2 && x.Paletten.Count <= 4 && x.Farben.Distinct().Count() == x.Farben.Count && x.Sagt.Length > 5)); ok("Kein Möbelname doppelt", Ding.Alle.GroupBy(x => x.Name).All(g => g.Count() == 1));
        foreach (var p in Ding.Moebel) { string platz = p; var alt = Ding.Alle.Where(x => x.Platz == platz && x.Preis > 0 && !neu.Contains(x)).Average(x => x.Preis); var jetzt = neu.Where(x => x.Platz == platz).Average(x => x.Preis); ok("Preise wie gewohnt (" + p + "): " + jetzt.ToString("0") + " zu " + alt.ToString("0"), Math.Abs(jetzt - alt) < alt * .15); }
        var da = new HashSet<string>(); int jahr = 0; for (int i = 0; i < 1100; i++) { foreach (var s in Laden.Am(new DateTime(2026, 12, 24).AddDays(i)).Alle) da.Add(s.D.Id); if (i == 364) jahr = neu.Count(x => da.Contains(x.Id)); } var nie = neu.Where(x => !da.Contains(x.Id)).Select(x => x.Id).ToList(); ok("Der Laden bietet alle neuen Möbel an, " + jahr + " davon im ersten Jahr" + (nie.Count > 0 ? ", nie: " + string.Join(", ", nie.ToArray()) : ""), nie.Count == 0);
        // Muster-Zimmer in der Teestube, danach steht wieder alles wie vorher
        var vorher = stube.B.Moebel.ToList(); foreach (var p in vorher) p.Weg(); var tap = Laden.Raum("tapete"); var die = Laden.Raum("diele"); string rp = raumPlatz; raumPlatz = "boden"; StubeTab("raum");
        foreach (var z in musterZimmer) { var steht = new List<Platziert>(); bool alles = true;
            foreach (var t in z.Skip(1)) { var w = t.Split(' '); var s = Stueck.Aus(w[0]); if (s == null) { alles = false; continue; } Stand.Setze("hab:" + s.Key, 1); if (w.Length < 3) { Laden.Zieh(s.D.Platz, s); continue; } var p = new Platziert { S = s, X = double.Parse(w[1]), Y = double.Parse(w[2].TrimEnd('!')), Spiegel = t.EndsWith("!") }; p.Merke(); steht.Add(p); }
            BuehneLaden(); stube.B.Gewaehlt = null; SeiteZeigen(); foto("moebelzimmer-" + z[0]); ok("Zimmer eingerichtet: " + z[0], alles && stube.B.Moebel.Count == steht.Count); foreach (var p in steht) p.Weg(); }
        Laden.Zieh("tapete", tap); Laden.Zieh("diele", die); foreach (var p in vorher) p.Merke(); raumPlatz = rp; BuehneLaden(); SeiteZeigen(); }
}
}
