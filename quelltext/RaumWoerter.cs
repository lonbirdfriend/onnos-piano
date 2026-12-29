// Die Bildwörter für die Räume: vier davon sind der Code zum Vorlesen. Deutsch und Englisch haben dieselbe Nummer, darum passt „Kutter Mond Krabbe Laterne“ zu „trawler moon crab lantern“.
// Die Reihenfolge darf sich nie ändern und nichts darf dazwischenkommen, sonst führt derselbe Code in zwei Fassungen zu verschiedenen Türen
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klavier {
static class Bildwoerter {
    const string alle = @"Adler|eagle,Affe|monkey,Akkordeon|accordion,Ameise|ant,Ampel|traffic light,Ananas|pineapple,Anker|anchor,Apfel|apple,Aquarium|fish tank,Auto|car,Bagger|digger,Ball|ball,
Banane|banana,Bär|bear,Baum|tree,Besen|broom,Biene|bee,Blitz|lightning,Blume|flower,Bonbon|sweet,Boot|boat,Brezel|pretzel,Briefkasten|postbox,Brille|glasses,Brot|bread,
Brücke|bridge,Buch|book,Burg|castle,Bus|bus,Clown|clown,Computer|computer,Dachs|badger,Delfin|dolphin,Diamant|diamond,Dino|dinosaur,Drache|dragon,Dusche|shower,
Eichel|acorn,Eidechse|lizard,Eimer|bucket,Einhorn|unicorn,Eisbär|polar bear,Eis|ice cream,Elefant|elephant,Ente|duck,Erdbeere|strawberry,Esel|donkey,Eule|owl,Fahne|flag,
Fahrrad|bicycle,Feder|feather,Fenster|window,Fernglas|binoculars,Feuerwehr|fire engine,Feuer|fire,Fischbrötchen|fish roll,Fisch|fish,Flöte|flute,Flugzeug|aeroplane,
Frosch|frog,Fuchs|fox,Fußball|football,Gabel|fork,Gans|goose,Garten|garden,Geige|violin,Geschenk|present,Gespenst|ghost,Giraffe|giraffe,Gitarre|guitar,Glocke|bell,
Gorilla|gorilla,Gurke|cucumber,Hafen|harbour,Hammer|hammer,Handschuh|glove,Hängematte|hammock,Harfe|harp,Hase|rabbit,Haus|house,Herz|heart,Hexe|witch,Himbeere|raspberry,
Honig|honey,Hubschrauber|helicopter,Hummel|bumblebee,Hund|dog,Hut|hat,Igel|hedgehog,Iglu|igloo,Insel|island,Jacke|jacket,Joghurt|yoghurt,Jojo|yo-yo,Käfer|beetle,
Kaktus|cactus,Kamel|camel,Känguru|kangaroo,Karotte|carrot,Kartoffel|potato,Käse|cheese,Katze|cat,Keks|biscuit,Kerze|candle,Kirsche|cherry,Kissen|pillow,Klavier|piano,
Kleeblatt|clover,Koffer|suitcase,Kokosnuss|coconut,Kompass|compass,Krabbe|crab,Kran|crane,Krokodil|crocodile,Krone|crown,Kuchen|cake,Kuh|cow,Küken|chick,Kürbis|pumpkin,
Kutter|trawler,Lama|llama,Lampe|lamp,Laterne|lantern,Leiter|ladder,Leuchtturm|lighthouse,Libelle|dragonfly,Löffel|spoon,Lokomotive|locomotive,Löwe|lion,
Luftballon|balloon,Lupe|magnifying glass,Mais|sweetcorn,Marienkäfer|ladybird,Maus|mouse,Melone|melon,Milch|milk,Mond|moon,Möwe|seagull,Mühle|windmill,Muschel|seashell,
Nadel|needle,Nase|nose,Nashorn|rhino,Nest|nest,Nilpferd|hippo,Nuss|nut,Ofen|oven,Oktopus|octopus,Oma|grandma,Osterei|Easter egg,Otter|otter,Paddel|paddle,Palme|palm tree,
Papagei|parrot,Paprika|pepper,Pfanne|frying pan,Pfannkuchen|pancake,Pfau|peacock,Pferd|horse,Pilz|mushroom,Pinguin|penguin,Pinsel|paintbrush,Pirat|pirate,Pizza|pizza,
Planet|planet,Popcorn|popcorn,Prinzessin|princess,Puppe|doll,Puzzle|jigsaw,Pyramide|pyramid,Qualle|jellyfish,Radio|radio,Rakete|rocket,Raupe|caterpillar,
Regenbogen|rainbow,Regenschirm|umbrella,Ring|ring,Ritter|knight,Robbe|seal,Roboter|robot,Rucksack|backpack,Rutsche|slide,Säge|saw,Sandburg|sandcastle,Schaf|sheep,
Schal|scarf,Schatz|treasure,Schaukel|swing,Schere|scissors,Schildkröte|tortoise,Schlange|snake,Schlitten|sledge,Schlüssel|key,Schmetterling|butterfly,Schnecke|snail,
Schneeflocke|snowflake,Schneemann|snowman,Schokolade|chocolate,Schwan|swan,Schwein|pig,Seepferdchen|seahorse,Seestern|starfish,Seife|soap,Sofa|sofa,Sonne|sun,
Spiegel|mirror,Spinne|spider,Stern|star,Storch|stork,Strandkorb|beach basket,Strand|beach,Stuhl|chair,Taschenlampe|torch,Teddy|teddy,Tee|tea,Telefon|telephone,
Teller|plate,Teppich|carpet,Tiger|tiger,Tisch|table,Tomate|tomato,Traktor|tractor,Trommel|drum,Trompete|trumpet,Tukan|toucan,Tulpe|tulip,Tunnel|tunnel,Turm|tower,
Ufo|flying saucer,Vogel|bird,Vorhang|curtain,Vulkan|volcano,Waffel|waffle,Wal|whale,Waschbär|raccoon,Wasserfall|waterfall,Wecker|alarm clock,Welle|wave,Wippe|seesaw,
Wolf|wolf,Wolke|cloud,Würfel|dice,Xylofon|xylophone,Yak|yak,Yeti|yeti,Zahnbürste|toothbrush,Zauberer|wizard,Zebra|zebra,Zelt|tent,Ziege|goat,Zirkus|circus,Zitrone|lemon,
Zucker|sugar,Zug|train,Zwerg|dwarf,Zwiebel|onion";
    static readonly string[][] l = alle.Replace("\r", "").Replace("\n", "").Split(',').Select(x => x.Split('|')).ToArray(); public static int Zahl { get { return l.Length; } }
    public static string Wort(int nr) { return Spr.Roh(l[nr][Spr.En ? 1 : 0]); } public static string Wort(int nr, bool en) { return l[nr][en ? 1 : 0]; }
    public static string Text(IEnumerable<int> code) { return string.Join("  ", code.Select(Wort).ToArray()); }
    // Unter welchem Buchstaben es steht. Umlaute stehen beim Grundbuchstaben
    public static char Buchstabe(int nr) { return Glatt(Wort(nr))[0]; }
    public static string Glatt(string t) { return t.ToUpperInvariant().Replace('Ä', 'A').Replace('Ö', 'O').Replace('Ü', 'U'); }
    static int[] reihe; static bool reiheEn; static int[] Reihe { get { if (reihe == null || reiheEn != Spr.En) { reiheEn = Spr.En; reihe = Enumerable.Range(0, l.Length).OrderBy(i => Glatt(Wort(i)), StringComparer.Ordinal).ToArray(); } return reihe; } }
    public static char[] Buchstaben { get { return Reihe.Select(Buchstabe).Distinct().ToArray(); } } public static List<int> Mit(string anfang) { var a = Glatt(anfang); return Reihe.Where(i => Glatt(Wort(i)).StartsWith(a, StringComparison.Ordinal)).ToList(); }
}
}
