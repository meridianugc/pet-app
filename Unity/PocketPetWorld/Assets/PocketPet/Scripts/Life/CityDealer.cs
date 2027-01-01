using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The car dealership of a city abroad: which house block it stands on, its name, who sells you the car, and the cars people
    /// drive there (the kit without "bl-"; the first one stands in the middle of the hall). A new city needs one line here; the
    /// finder in Tools/preview (DEALER=1) lists the blocks nobody needs. What it looks like: TownCityDealer.cs. What you do there: LifeCityDealer.cs.
    public class CityDealer
    {
        public string Land, Name, Sub, Hex, Seller, Say, Cars; public int I = -1, J = -1; public bool Woman;
        /// Out west and in your home towns (WestDealers.cs): which town, about where, how the building looks, and the short name on its tall sign.
        public string Place, Look, Board; public float X, Z;
        int[] models;
        /// The numbers in Car.Lineup of what it sells, in order. A car the game doesn't have (yet) is left out.
        public int[] Models
        {
            get
            {
                if (models != null) return models; var l = new List<int>();
                foreach (var kit in Cars.Split(' ')) { int n = System.Array.FindIndex(Car.Lineup, m => m.Kit == "bl-" + kit); if (n >= 0) l.Add(n); else Debug.Log("[PocketPet] " + Name + ": no car called " + kit); }
                return models = l.ToArray();
            }
        }
        public static CityDealer Of(string land) => System.Array.Find(All, d => d.Land == land);

        /// The West: shore metres of where it'd like to stand; it takes the nearest block with room.
        public static readonly CityDealer[] Western =
        {
            new CityDealer { Land = "west", Place = "Beverly Hills", X = -530, Z = 1700, Look = "exotic", Name = "BEVERLY HILLS EXOTICS", Board = "BEVERLY HILLS\nEXOTICS", Sub = "SUPERCARS", Hex = "#C9A24A", Seller = "Sloane", Woman = true, Say = "Valet's out back. The fast ones are up front.", Cars = "laferrari p1 918 huayra chiron svj 720s sf90 huracan urus f40 countach testarossa 930 ghost phantom continental" },
            new CityDealer { Land = "west", Place = "Van Nuys", X = -2060, Z = 1400, Look = "valley", Name = "VAN NUYS AUTO ROW", Board = "AUTO ROW", Sub = "NEW & USED", Hex = "#2E6FD8", Seller = "Ray", Say = "It's a hundred and four out. The AC works in every one of these.", Cars = "model3 modely tacoma 4runner prius plaid cybertruck r1s g70 golfr fjcruiser mustang bronco2 wrangler4 ioniq5n civicr m3" },
            new CityDealer { Land = "west", Place = "Little Tokyo", X = 150, Z = 3600, Look = "imports", Name = "LITTLE TOKYO IMPORTS", Board = "LITTLE TOKYO\nIMPORTS", Sub = "JDM", Hex = "#FF3E7F", Seller = "Kenji", Say = "Right-hand drive, left-hand drive. They all go sideways.", Cars = "r34 supra rx7 nsx s15 ae86 240z evo9 sti s2000 ek9 eclipse miata z23 gtr35 lfa integra" },
            new CityDealer { Land = "west", Place = "Palmdale", X = -3620, Z = 1600, Look = "desert", Name = "HIGH DESERT OFF-ROAD", Board = "HIGH DESERT\nOFF-ROAD", Sub = "4X4", Hex = "#E0762B", Seller = "Dusty", Say = "If it isn't scratched, you're not using it right.", Cars = "broncoraptor wrangler4 cj7 fj40 raptorr gladiator bronco69 scout 4runner tacoma willys trx h1 xj" },
            new CityDealer { Land = "west", Place = "Fort Worth", X = -300, Z = 6600, Look = "texas", Name = "COWTOWN TRUCKS", Board = "COWTOWN\nTRUCKS", Sub = "TRUCKS", Hex = "#B3262B", Seller = "Wade", Say = "Come on in, y'all. We got trucks, and we got bigger trucks.", Cars = "f250 raptorr trx f150 silverado sierra tundra powerwagon titan ranger colorado canyon c10 maverick hauler" },
            new CityDealer { Land = "west", Place = "Dallas", X = -200, Z = 8300, Look = "texas", Name = "BIG D MOTORS", Board = "BIG D\nMOTORS", Sub = "TRUCKS & MUSCLE", Hex = "#1F4FA8", Seller = "Loretta", Woman = true, Say = "Everything's bigger here, sugar. Look at that hood.", Cars = "escalade f150 tahoe navigator demon charger22 camaro69 gt500 chevelle cuda silverado sequoia viper c8 ct5v hummerev" },
            new CityDealer { Land = "west", Place = "Steamboat Springs", X = -5000, Z = 5550, Look = "lodge", Name = "YAMPA VALLEY 4X4", Board = "YAMPA\nVALLEY 4X4", Sub = "4X4", Hex = "#2D6CDF", Seller = "Hank", Say = "Snow tires are on all of them. Even the one in July.", Cars = "4runner defender110 sti landcruiser tacoma wrangler4 grandwagoneer gx460 v60 r1t bronco96 lc80 ridgeline quattro" },
            new CityDealer { Land = "west", Place = "Breckenridge", X = -4170, Z = 8050, Look = "lodge", Name = "TEN MILE MOTORS", Board = "TEN MILE\nMOTORS", Sub = "MOUNTAIN CARS", Hex = "#3F7A5A", Seller = "June", Woman = true, Say = "Ten thousand feet. Turbos breathe easier up here than you do.", Cars = "r1s g63 rangerover grenadier sti gx550 wrangler4 bronco2 defender90 rs6 fj40 jimny taycan f150" },
        };

        /// The towns at home. Where each stands is up to its town: TownSilverBay.cs, TownPalmStrip.cs, TownPinecrest.cs.
        public static readonly CityDealer[] Home =
        {
            new CityDealer { Land = "home", Place = "Silver Bay", Look = "bay", Name = "SILVER BAY IMPORTS", Board = "SILVER BAY\nIMPORTS", Sub = "NEW & PRE-OWNED", Hex = "#2F9DB8", Seller = "Marcus", Say = "Bridge traffic's terrible. Might as well sit in something nice.", Cars = "taycan m3g80 s580 golfr plaid ioniq5n rs6 amggtr g63 minijcw civicr integra g70 stinger k5 q60 model3" },
            new CityDealer { Land = "home", Place = "Palm Shores", Look = "palm", Name = "PALM SHORES MOTORS", Board = "PALM SHORES\nMOTORS", Sub = "ROOF DOWN", Hex = "#FF5FA2", Seller = "Bianca", Woman = true, Say = "Top down, music up. That's the whole sales pitch.", Cars = "300sl miata mustang wrangler2 beetle bronco69 c8 spyder db5 stingray63 woody lc500 z23 abarth continental fj40" },
            new CityDealer { Land = "home", Place = "Pinecrest", Look = "lodge", Name = "PINECREST 4X4", Board = "PINECREST\n4X4", Sub = "SNOW READY", Hex = "#3E7A5A", Seller = "Gus", Say = "Chains are in the trunk. You'll thank me on the pass.", Cars = "landcruiser sti wrangler4 4runner defender90 tacoma f250 bronco96 xj lc80 grenadier gx470 quattro sequoia" },
        };

        public static readonly CityDealer[] All =
        {
            new CityDealer { Land = "florence", I = 5, J = 6, Name = "FIORENTINA AUTO", Sub = "CONCESSIONARIA", Hex = "#6A2FA0", Seller = "Lorenzo", Woman = false, Say = "Prego, sit in it. Cars are like shoes.", Cars = "giulia abarth mc20 huracan f40 testarossa golfr beetle panda fiat500 m3g80 urus defender110 sf90 minijcw" },
            new CityDealer { Land = "milan", I = 7, J = 7, Name = "AUTOSALONE DUOMO", Sub = "NUOVO E USATO", Hex = "#D8232A", Seller = "Ginevra", Woman = true, Say = "In Milan, your car enters the room before you do.", Cars = "urus mc20 giulia huracan laferrari abarth fiat500 panda sf90 taycan rs6 countach huayra s580 golfr" },
            new CityDealer { Land = "naples", I = 7, J = 4, Name = "VESUVIO MOTORI", Sub = "AUTO NUOVE E USATE", Hex = "#1F8FD6", Seller = "Gennaro", Woman = false, Say = "For you, a special price. For everybody, a special price.", Cars = "abarth giulia fiat500 panda renegade beetle minijcw golfr etype mc20 testarossa jimny clio" },
            new CityDealer { Land = "vesuvius", I = 1, J = 0, Name = "POMPEI AUTO", Sub = "DAL 1979", Hex = "#C2472F", Seller = "Carmela", Woman = true, Say = "This one's fast. Around here that's not a luxury.", Cars = "abarth giulia fiat500 panda renegade beetle minijcw golfr etype mc20 testarossa jimny clio" },
            new CityDealer { Land = "modena", I = 1, J = 0, Name = "EMILIA AUTO", Sub = "CONCESSIONARIA", Hex = "#F2C21A", Seller = "Enzo", Woman = false, Say = "The factory sells dreams. I sell the cars people drive to go look at them.", Cars = "giulia abarth mc20 huracan f40 testarossa golfr beetle panda fiat500 m3g80 urus defender110 sf90 minijcw" },
            new CityDealer { Land = "gothenburg", I = 5, J = 7, Name = "BILHUSET GÖTEBORG", Sub = "NYA OCH BEGAGNADE", Hex = "#1F5FA8", Seller = "Astrid", Woman = true, Say = "Built for moose, snow and children.", Cars = "v60 volvo240 xc90 taycan golfr modely rs6 model3 defender110 beetle m3e46 quattro ioniq5n octavia jesko" },
            new CityDealer { Land = "malmo", I = 5, J = 4, Name = "ÖRESUNDS BIL", Sub = "BILHANDLARE", Hex = "#E0A21E", Seller = "Nils", Woman = false, Say = "Denmark's twenty minutes over the bridge. Take the long way.", Cars = "v60 volvo240 xc90 taycan golfr modely rs6 model3 defender110 beetle m3e46 quattro ioniq5n octavia jesko" },
            new CityDealer { Land = "copenhagen", I = 5, J = 7, Name = "KØBENHAVNS BILHUS", Sub = "NYE OG BRUGTE", Hex = "#C8102E", Seller = "Freja", Woman = true, Say = "Yes, we know everybody cycles. Then it rains.", Cars = "golfr v60 modely model3 octavia p208 minijcw taycan ioniq5n rs6 beetle clio mini64 m3g80" },
            new CityDealer { Land = "italy", I = 13, J = 13, Name = "AUTOSALONE VIA VENETO", Sub = "CONCESSIONARIA", Hex = "#B3262B", Seller = "Giulia", Woman = true, Say = "Small for the city, loud for Sunday. Everyone needs both.", Cars = "panda fiat500 abarth giulia renegade minijcw huracan mc20 laferrari countach testarossa golfr clio" },
            new CityDealer { Land = "sweden", I = 12, J = 0, Name = "STRANDVÄGENS BIL", Sub = "BILHALL", Hex = "#1F5FA8", Seller = "Linnea", Woman = true, Say = "The heated seats come first. The rest we can talk about.", Cars = "v60 xc90 volvo240 modely model3 ioniq5n octavia golfr rs6 taycan defender110 quattro jesko" },
            new CityDealer { Land = "norrland", I = 4, J = 0, Name = "KIRUNA BIL", Sub = "BIL OCH SKOTER", Hex = "#C8322E", Seller = "Ánte", Say = "Engine heater, studded tires, big lights for the moose. Then we talk color.", Cars = "xc90 v60 hilux lc300 defender110 g63 volvo240 jimny raptorr quattro wrangler4 landcruiser" },
            new CityDealer { Land = "paris", I = 6, J = 5, Name = "AUTOMOBILES RIVOLI", Sub = "CONCESSIONNAIRE", Hex = "#1F3F8A", Seller = "Camille", Woman = true, Say = "The small ones fit between two scooters. I've checked.", Cars = "clio p208 ds21 cv2 chiron golfr duster minijcw 930 abarth rs6 yaris octavia emira" },
            new CityDealer { Land = "riviera", I = 5, J = 5, Name = "PRESTIGE AZUR", Sub = "VOITURES DE RÊVE", Hex = "#18A0C8", Seller = "Bastien", Woman = false, Say = "The harbor is full of boats nobody drives. These, people drive.", Cars = "chiron sf90 ghost continental svj etype ds21 cv2 f40 urus 300sl db5 abarth p208 300" },
            new CityDealer { Land = "chamonix", I = 2, J = 5, Name = "GARAGE DU MONT-BLANC", Sub = "TOUTES MARQUES", Hex = "#D8432A", Seller = "Élodie", Woman = true, Say = "It starts at minus twenty-five. So do I.", Cars = "duster defender110 p208 cv2 jimny quattro rs6 clio g63 v60 wrangler4 octavia beetle" },
            new CityDealer { Land = "london", I = 6, J = 6, Name = "MAYFAIR MOTOR HOUSE", Sub = "NEW AND PRE-OWNED", Hex = "#0F4D3A", Seller = "Imogen", Woman = true, Say = "Steering wheel's on the proper side, obviously.", Cars = "db5 rangerover mini64 minijcw defender110 etype vantage continental ghost golfr p208 ftype p1 emira 720s" },
            new CityDealer { Land = "edinburgh", I = 4, J = 5, Name = "CALEDONIAN CARS", Sub = "MOTOR DEALERS", Hex = "#2A4A8A", Seller = "Callum", Woman = false, Say = "Heated seats. You'll be thanking me by October.", Cars = "defender90 defender110 rangerover mini64 etype minijcw octavia golfr grenadier v60 db5 landcruiser ftype" },
            new CityDealer { Land = "inverness", I = 3, J = 4, Name = "HIGHLAND 4X4", Sub = "CARS AND LAND ROVERS", Hex = "#4A6E3A", Seller = "Morag", Woman = true, Say = "It's been through two rivers and a wedding.", Cars = "defender90 defender110 rangerover mini64 etype minijcw octavia golfr grenadier v60 db5 landcruiser ftype" },
            new CityDealer { Land = "dublin", I = 4, J = 6, Name = "LIFFEY MOTORS", Sub = "NEW AND USED", Hex = "#1E8A4A", Seller = "Aoife", Woman = true, Say = "One careful owner. Well, one owner.", Cars = "octavia golfr yaris minijcw defender110 hilux duster p208 v60 ioniq5n landcruiser mini64 delorean m3e46" },
            new CityDealer { Land = "tokyo", I = 5, J = 4, Name = "銀座オートサロン", Sub = "GINZA AUTO SALON", Hex = "#FF2E7E", Seller = "Haruka", Woman = true, Say = "Welcome! Please, open every door. We polished the insides of the handles.", Cars = "gtr35 grsupra civicr r34 crown nbox alphard rx7 lfa z23 ae86 jimny prius grcorolla lc300 lc500 nsx brz" },
            new CityDealer { Land = "hakone", I = 2, J = 2, Name = "箱根モータース", Sub = "HAKONE MOTORS", Hex = "#E8432A", Seller = "Takumi", Woman = false, Say = "The pass is empty after eleven. I've heard.", Cars = "ae86 rx7 s2000 evo9 s15 jimny nbox r34 sti miata ek9 240z prius grcorolla brz" },
            new CityDealer { Land = "amsterdam", I = 6, J = 7, Name = "AUTOHUIS AMSTEL", Sub = "NIEUW EN OCCASION", Hex = "#F07A1E", Seller = "Femke", Woman = true, Say = "Parking costs more than the car. I'm honest about that.", Cars = "modely golfr model3 taycan v60 octavia p208 yaris ioniq5n minijcw cv2 beetle rs6 clio" },
            new CityDealer { Land = "brussels", I = 4, J = 5, Name = "GARAGE ROYAL", Sub = "NEUF ET OCCASION", Hex = "#E0B330", Seller = "Lucas", Woman = false, Say = "In two languages, and a third for the forms.", Cars = "m3g80 s580 golfr v60 octavia p208 clio duster taycan rs6 minijcw cv2 modely 300sl" },
            new CityDealer { Land = "bruges", I = 5, J = 6, Name = "AUTO BRUGSE VRIJ", Sub = "NIEUW EN TWEEDEHANDS", Hex = "#A8202E", Seller = "Lotte", Woman = true, Say = "Mind the cobbles. Good springs, this one.", Cars = "m3g80 s580 golfr v60 octavia p208 clio duster taycan rs6 minijcw cv2 modely 300sl" },
            new CityDealer { Land = "antwerp", I = 8, J = 5, Name = "SCHELDE MOTORS", Sub = "AUTOHANDEL", Hex = "#2E7FB8", Seller = "Wout", Woman = false, Say = "Everything here sparkles. It's the neighborhood.", Cars = "m3g80 s580 golfr v60 octavia p208 clio duster taycan rs6 minijcw cv2 modely 300sl" },
            new CityDealer { Land = "berlin", I = 4, J = 4, Name = "AUTOHAUS MITTE", Sub = "NEU- UND GEBRAUCHTWAGEN", Hex = "#E8E02A", Seller = "Jonas", Woman = false, Say = "No limit on the autobahn. Legally, I have to smile when I say it.", Cars = "gt3rs golfr m3g80 rs6 s580 g63 taycan amggtr r8 m3e46 beetle 930 300sl quattro i8" },
            new CityDealer { Land = "hamburg", I = 4, J = 3, Name = "AUTOHAUS HANSE", Sub = "NEU- UND GEBRAUCHTWAGEN", Hex = "#C8102E", Seller = "Wiebke", Woman = true, Say = "It rains sideways here. The wipers are excellent.", Cars = "s580 g63 amggtr golfr taycan gt3rs rs6 octavia m3g80 beetle 300sl modely 930" },
            new CityDealer { Land = "munich", I = 5, J = 5, Name = "AUTOHAUS ISAR", Sub = "NEU- UND GEBRAUCHTWAGEN", Hex = "#2E8FD8", Seller = "Korbinian", Woman = false, Say = "Built ten minutes from here. I could show you the bolt.", Cars = "m3g80 m3 i8 m3e46 rs6 golfr r8 quattro gt3rs s580 octavia beetle g63" },
            new CityDealer { Land = "garmisch", I = 3, J = 0, Name = "AUTOHAUS ZUGSPITZE", Sub = "ALLRAD-ZENTRUM", Hex = "#3A7A4A", Seller = "Leni", Woman = true, Say = "All four wheels pull. The mountain insists.", Cars = "g63 quattro rs6 golfr octavia defender110 m3g80 beetle taycan duster jimny v60" },
            new CityDealer { Land = "zurich", I = 3, J = 5, Name = "LIMMAT AUTOMOBILE", Sub = "GARAGE", Hex = "#E0342A", Seller = "Reto", Woman = false, Say = "You may pay in cash. Everybody does. Nobody mentions it.", Cars = "gt3rs taycan octavia quattro golfr rs6 continental s580 g63 ghost modely m3g80 urus v60" },
            new CityDealer { Land = "zermatt", I = 4, J = 3, Name = "MATTERHORN GARAGE", Sub = "ALLRAD UND ELEKTRO", Hex = "#2A9AC8", Seller = "Seraina", Woman = true, Say = "No engines in the village! You collect it at the bottom. Or you're very quiet.", Cars = "modely jimny taycan duster quattro g63 octavia ioniq5n defender110 model3 minijcw v60" },
            new CityDealer { Land = "vienna", I = 4, J = 5, Name = "AUTOHAUS RINGSTRASSE", Sub = "NEU- UND GEBRAUCHTWAGEN", Hex = "#B8202E", Seller = "Valerie", Woman = true, Say = "First a coffee. Then the car. There's an order to these things.", Cars = "gt3rs g63 golfr octavia 930 rs6 taycan quattro m3g80 beetle duster s580 i8" },
            new CityDealer { Land = "salzburg", I = 2, J = 4, Name = "AUTOHAUS SALZACH", Sub = "NEU- UND GEBRAUCHTWAGEN", Hex = "#D8A82A", Seller = "Xaver", Woman = false, Say = "Porsche started up the road in a sawmill. I'm just saying.", Cars = "gt3rs g63 golfr octavia 930 rs6 taycan quattro m3g80 beetle duster s580 i8" },
            new CityDealer { Land = "prague", I = 2, J = 3, Name = "AUTOSALON VLTAVA", Sub = "NOVÉ A OJETÉ VOZY", Hex = "#2E8A4A", Seller = "Tereza", Woman = true, Say = "The boot holds a bicycle, a dog and a grandmother.", Cars = "octavia golfr duster rs6 m3g80 beetle v60 yaris ioniq5n stinger minijcw p208 s580" },
            new CityDealer { Land = "budapest", I = 4, J = 4, Name = "DUNA AUTÓHÁZ", Sub = "ÚJ ÉS HASZNÁLT", Hex = "#2E8A5A", Seller = "Bence", Woman = false, Say = "It knows the way to the lake by itself.", Cars = "octavia duster golfr yaris s580 rs6 stinger m3e46 p208 hilux jimny clio beetle" },
            new CityDealer { Land = "warsaw", I = 0, J = 0, Name = "SALON WISŁA", Sub = "NOWE I UŻYWANE", Hex = "#D8233A", Seller = "Zofia", Woman = true, Say = "The German cried when he sold it. I have a letter from him.", Cars = "octavia yaris golfr duster m3e46 v60 rs6 stinger hilux fiat500 clio s580 defender110" },
            new CityDealer { Land = "krakow", I = 2, J = 1, Name = "AUTO WAWEL", Sub = "SALON SAMOCHODOWY", Hex = "#C23A2A", Seller = "Kacper", Woman = false, Say = "My grandfather had one of these. My grandfather still has it.", Cars = "octavia yaris golfr duster m3e46 v60 rs6 stinger hilux fiat500 clio s580 defender110" },
            new CityDealer { Land = "newyork", I = 4, J = 5, Name = "MANHATTAN MOTOR CARS", Sub = "EST. 1948", Hex = "#F2B21E", Seller = "Tony", Woman = false, Say = "Zero to sixty in three seconds. Zero to the next red light in two.", Cars = "escalade model3 modely m3g80 300 grandwagoneer tahoe charger22 stingray63 s580 wrangler4 plaid chevelle rangerover c8 navigator" },
            new CityDealer { Land = "vegas", I = 4, J = 0, Name = "HIGH ROLLER MOTORS", Sub = "OPEN ALL NIGHT", Hex = "#FF3EA5", Seller = "Roxy", Woman = true, Say = "Won big? Smart. Lost big? We finance.", Cars = "c8 svj huracan hummerev escalade demon ghost stingray63 raptorr cybertruck 300 transam plaid wrangler4 charger22" },
            new CityDealer { Land = "dubai", I = 5, J = 6, Name = "FALCON MOTORS", Sub = "NEW AND PRE-OWNED", Hex = "#D8A82A", Seller = "Khalid", Woman = false, Say = "The gold one is sold. The other gold one isn't.", Cars = "lc300 g63 patrol ghost urus svj g4x4 chiron lx600 rangerover continental escalade laferrari jesko hilux" },
            new CityDealer { Land = "barcelona", I = 5, J = 4, Name = "AUTOMÒBILS DIAGONAL", Sub = "CONCESSIONARI", Hex = "#E8A51E", Seller = "Laia", Woman = true, Say = "Small enough for the Gothic Quarter, quick enough for Montjuïc.", Cars = "leon golfr abarth clio p208 octavia duster yaris m3g80 minijcw defender110 beetle sandero cv2" },
            new CityDealer { Land = "madrid", I = 3, J = 6, Name = "MOTOR CASTELLANA", Sub = "CONCESIONARIO", Hex = "#C8202E", Seller = "Álvaro", Woman = false, Say = "Leave at noon, be in Toledo for lunch at three.", Cars = "leon golfr abarth clio p208 octavia duster yaris m3g80 minijcw defender110 beetle sandero cv2" },
            new CityDealer { Land = "seville", I = 4, J = 6, Name = "AUTOS GUADALQUIVIR", Sub = "CONCESIONARIO", Hex = "#F2A01E", Seller = "Macarena", Woman = true, Say = "The most important thing here? The air conditioning.", Cars = "leon golfr abarth clio p208 octavia duster yaris m3g80 minijcw defender110 beetle sandero cv2" },
            new CityDealer { Land = "ibiza", I = 2, J = 4, Name = "ISLA BLANCA MOTOR", Sub = "COCHES Y DESCAPOTABLES", Hex = "#18B0B8", Seller = "Nuria", Woman = true, Say = "Sand in the carpets is part of the price.", Cars = "defender90 cv2 wrangler4 beetle abarth emira leon g63 minijcw 300sl urus jimny miata" },
            new CityDealer { Land = "lisbon", I = 2, J = 4, Name = "AUTO LIBERDADE", Sub = "STAND DE AUTOMÓVEIS", Hex = "#1E8A5A", Seller = "Inês", Woman = true, Say = "Good handbrake. In this city you want a good handbrake.", Cars = "clio p208 sandero golfr duster beetle minijcw octavia m3e46 yaris hilux modely defender90 cv2" },
            new CityDealer { Land = "porto", I = 0, J = 5, Name = "STAND DO DOURO", Sub = "AUTOMÓVEIS", Hex = "#2A5FA8", Seller = "Rui", Woman = false, Say = "It climbs like a tram, and it's cheaper than the fine.", Cars = "clio p208 sandero golfr duster beetle minijcw octavia m3e46 yaris hilux modely defender90 cv2" },
            new CityDealer { Land = "oslo", I = 2, J = 3, Name = "FJORD BIL", Sub = "NYBIL OG BRUKTBIL", Hex = "#2E6FD8", Seller = "Ingrid", Woman = true, Say = "Nine in ten we sell make no sound at all.", Cars = "modely model3 ioniq5n taycan plaid v60 xc90 defender110 landcruiser rs6 i8 octavia jimny" },
            new CityDealer { Land = "bergen", I = 4, J = 5, Name = "BRYGGEN BIL", Sub = "BILFORHANDLER", Hex = "#D8432A", Seller = "Sindre", Woman = false, Say = "Waterproof. We test that by parking it outside.", Cars = "modely model3 ioniq5n taycan plaid v60 xc90 defender110 landcruiser rs6 i8 octavia jimny" },
            new CityDealer { Land = "helsinki", I = 2, J = 4, Name = "AUTOTALO KESKUSTA", Sub = "UUDET JA KÄYTETYT", Hex = "#2A6FB8", Seller = "Aino", Woman = true, Say = "It is a good car.", Cars = "octavia v60 evo9 quattro yaris golfr model3 xc90 rs6 sti landcruiser volvo240 minijcw" },
            new CityDealer { Land = "reykjavik", I = 3, J = 3, Name = "BÍLASALA REYKJAVÍKUR", Sub = "NÝIR OG NOTAÐIR BÍLAR", Hex = "#2E8FC8", Seller = "Sigga", Woman = true, Say = "It can cross a river. Ask first which river.", Cars = "landcruiser defender110 jimny lc80 duster hilux defender90 lc300 wrangler4 modely patrol octavia f150 grenadier" },
            new CityDealer { Land = "athens", I = 4, J = 4, Name = "ΑΤΤΙΚΗ MOTORS", Sub = "ΚΑΙΝΟΥΡΓΙΑ ΚΑΙ ΜΕΤΑΧΕΙΡΙΣΜΕΝΑ", Hex = "#1F7FD0", Seller = "Eleni", Woman = true, Say = "Two people fit in the back. Or nine. It's Greece.", Cars = "yaris p208 jimny abarth fiat500 golfr duster minijcw octavia hilux clio m3e46 wrangler2" },
            new CityDealer { Land = "santorini", I = 3, J = 4, Name = "CALDERA CARS", Sub = "ΑΥΤΟΚΙΝΗΤΑ", Hex = "#1F6FC8", Seller = "Nikos", Woman = false, Say = "Turn the wheels to the wall when you park. Always to the wall.", Cars = "yaris p208 jimny abarth fiat500 golfr duster minijcw octavia hilux clio m3e46 wrangler2" },
            new CityDealer { Land = "dubrovnik", I = -1, J = -1, Name = "AUTOSALON ADRIATIC", Sub = "NOVA I RABLJENA VOZILA", Hex = "#C8202E", Seller = "Marija", Woman = true, Say = "No cars inside the walls. So we have the best view of both.", Cars = "octavia golfr clio duster jimny nevera yaris p208 m3e46 rs6 beetle abarth s580" },
            new CityDealer { Land = "belgrade", I = 1, J = 4, Name = "AUTO KUĆA SAVA", Sub = "NOVA I POLOVNA VOZILA", Hex = "#C23A3A", Seller = "Miloš", Woman = false, Say = "Sit, sit. First a rakija. No, you drive tomorrow.", Cars = "octavia golfr fiat500 duster clio m3e46 s580 p208 panda rs6 g63 niva beetle" },
            new CityDealer { Land = "bucharest", I = 2, J = 2, Name = "AUTO VICTORIEI", Sub = "MAȘINI NOI ȘI RULATE", Hex = "#2A5FB8", Seller = "Ioana", Woman = true, Say = "It does the Transfăgărășan. It likes the Transfăgărășan.", Cars = "duster clio octavia golfr logan yaris m3e46 rs6 s580 jimny p208 hilux sandero" },
            new CityDealer { Land = "istanbul", I = 1, J = 3, Name = "BOĞAZİÇİ OTOMOTİV", Sub = "SIFIR VE İKİNCİ EL", Hex = "#D8232A", Seller = "Emre", Woman = false, Say = "Tea first. Apple or black? Then we talk about Europe or Asia.", Cars = "egea clio golfr octavia p208 duster s580 m3g80 fiat500 hilux minijcw rs6 rangerover" },
            new CityDealer { Land = "tallinn", I = 2, J = 1, Name = "AUTOKESKUS TALLINN", Sub = "UUED JA KASUTATUD", Hex = "#2A7FC8", Seller = "Kadri", Woman = true, Say = "You can sign for it on your phone. We signed while you walked in.", Cars = "octavia yaris golfr v60 modely duster rs6 landcruiser m3g80 stinger minijcw niva xc90" },
            new CityDealer { Land = "riga", I = 1, J = 2, Name = "RĪGAS AUTO", Sub = "JAUNI UN LIETOTI", Hex = "#8E2A3A", Seller = "Jānis", Woman = false, Say = "Good on ice, good on sand. We have both.", Cars = "octavia yaris golfr v60 modely duster rs6 landcruiser m3g80 stinger minijcw niva xc90" },
            new CityDealer { Land = "vilnius", I = 1, J = 2, Name = "VILNIAUS AUTO", Sub = "NAUJI IR NAUDOTI", Hex = "#E0A82A", Seller = "Rūta", Woman = true, Say = "Everybody's cousin sells cars here. I'm the good cousin.", Cars = "octavia yaris golfr v60 modely duster rs6 landcruiser m3g80 stinger minijcw niva xc90" },
            new CityDealer { Land = "luxembourg", I = 1, J = 2, Name = "GARAGE GRAND-DUCAL", Sub = "NEUF ET OCCASION", Hex = "#18A0D8", Seller = "Félix", Woman = false, Say = "Fill up before you cross the border. Everybody else does it the other way.", Cars = "gt3rs m3g80 golfr modely taycan rs6 s580 p208 clio v60 continental octavia g63" },
            new CityDealer { Land = "bern", I = 1, J = 2, Name = "AARE GARAGE", Sub = "NEUWAGEN UND OCCASION", Hex = "#D8232A", Seller = "Ueli", Woman = false, Say = "No hurry. This is Bern.", Cars = "gt3rs taycan octavia quattro golfr rs6 continental s580 g63 ghost modely m3g80 urus v60" },
            new CityDealer { Land = "vaduz", I = 1, J = 2, Name = "GARAGE RHEINTAL", Sub = "NEUWAGEN UND OCCASION", Hex = "#2A4FA8", Seller = "Nadja", Woman = true, Say = "You can test it through the whole country. Twice, before lunch.", Cars = "gt3rs taycan octavia quattro golfr rs6 continental s580 g63 ghost modely m3g80 urus v60" },
            new CityDealer { Land = "bratislava", I = 1, J = 2, Name = "AUTOSALÓN DUNAJ", Sub = "NOVÉ A JAZDENÉ", Hex = "#2A5FB8", Seller = "Lucia", Woman = true, Say = "No country builds more cars per person. We need somewhere to put them.", Cars = "octavia stinger golfr p208 duster rs6 m3g80 yaris beetle ioniq5n s580 urus clio" },
            new CityDealer { Land = "ljubljana", I = 1, J = 2, Name = "AVTOHIŠA ZMAJ", Sub = "NOVA IN RABLJENA VOZILA", Hex = "#3A9A4A", Seller = "Maja", Woman = true, Say = "Sea by ten, skiing by noon. Same tank.", Cars = "clio octavia golfr duster p208 v60 jimny m3g80 yaris rs6 beetle minijcw" },
            new CityDealer { Land = "zagreb", I = 1, J = 2, Name = "AUTO ZAGREB", Sub = "NOVA I RABLJENA VOZILA", Hex = "#2A6FC8", Seller = "Luka", Woman = false, Say = "The fastest one in the world is made down the road. I keep one. Just to look at.", Cars = "octavia golfr clio duster jimny nevera yaris p208 m3e46 rs6 beetle abarth s580" },
            new CityDealer { Land = "sarajevo", I = 1, J = 2, Name = "AUTO MILJACKA", Sub = "NOVA I POLOVNA VOZILA", Hex = "#D89A2A", Seller = "Amra", Woman = true, Say = "This Golf? They built them here. It's practically family.", Cars = "golfr octavia beetle duster m3e46 s580 jimny clio rs6 yaris p208 fiat500" },
            new CityDealer { Land = "podgorica", I = 1, J = 2, Name = "AUTO MORAČA", Sub = "NOVA I POLOVNA VOZILA", Hex = "#C8302A", Seller = "Vuk", Woman = false, Say = "Good brakes for the serpentines. Good horn, too.", Cars = "golfr octavia duster jimny s580 g63 m3e46 wrangler4 clio rs6 p208 defender110" },
            new CityDealer { Land = "tirana", I = 1, J = 2, Name = "AUTO SKANDERBEG", Sub = "MAKINA TË REJA DHE TË PËRDORURA", Hex = "#D8232A", Seller = "Besa", Woman = true, Say = "A Mercedes isn't a car here. It's a member of the family.", Cars = "s580 golfr g63 m3e46 octavia rangerover duster p208 hilux yaris rs6 fiat500" },
            new CityDealer { Land = "skopje", I = 1, J = 2, Name = "АВТО ВАРДАР", Sub = "НОВИ И ПОЛОВНИ", Hex = "#E0A01E", Seller = "Marko", Woman = false, Say = "The statue outside is bigger. The car is quicker.", Cars = "octavia golfr fiat500 duster clio m3e46 s580 p208 panda rs6 g63 niva beetle" },
            new CityDealer { Land = "pristina", I = 1, J = 2, Name = "AUTO DARDANIA", Sub = "VETURA TË REJA", Hex = "#2A5FC8", Seller = "Arta", Woman = true, Say = "My uncle drove it from Stuttgart himself. Only stopped for coffee.", Cars = "s580 golfr g63 m3e46 octavia rangerover duster p208 hilux yaris rs6 fiat500" },
            new CityDealer { Land = "sofia", I = 1, J = 2, Name = "АВТО ВИТОША", Sub = "НОВИ И УПОТРЕБЯВАНИ", Hex = "#2E8A5A", Seller = "Petya", Woman = true, Say = "When I shake my head, it means yes. The price is good.", Cars = "octavia duster golfr yaris m3e46 s580 rs6 clio niva g63 lc300 jimny p208" },
            new CityDealer { Land = "chisinau", I = 1, J = 2, Name = "AUTO CODRU", Sub = "MAȘINI NOI ȘI RULATE", Hex = "#2A5FB8", Seller = "Andrei", Woman = false, Say = "It knows every vineyard from here to Cricova.", Cars = "duster octavia logan golfr yaris m3e46 niva clio lc300 s580 hilux jimny" },
            new CityDealer { Land = "valletta", I = 1, J = 2, Name = "HARBOUR MOTORS", Sub = "KAROZZI", Hex = "#C8202E", Seller = "Karmenu", Woman = false, Say = "We drive in the shade. It's not a side of the road, it's a way of life.", Cars = "jimny yaris mini64 p208 minijcw fiat500 wrangler2 clio defender90 octavia miata golfr etype" },
            new CityDealer { Land = "nicosia", I = 1, J = 2, Name = "APHRODITE CARS", Sub = "ΑΥΤΟΚΙΝΗΤΑ", Hex = "#E0822A", Seller = "Andreas", Woman = false, Say = "On the left, like in London. With sun, not like in London.", Cars = "yaris hilux jimny minijcw s580 defender110 golfr civicr m3e46 p208 landcruiser gx550 wrangler2 emira" },
            new CityDealer { Land = "andorra", I = 1, J = 2, Name = "MOTOR PIRINEUS", Sub = "SENSE IMPOSTOS", Hex = "#2A5FC8", Seller = "Meritxell", Woman = true, Say = "No tax. Please don't shout it in Spain.", Cars = "cv2 duster gt3rs defender110 p208 leon golfr rs6 octavia quattro g63 jimny minijcw" },
            new CityDealer { Land = "sanmarino", I = 1, J = 2, Name = "TITANO AUTO", Sub = "CONCESSIONARIA", Hex = "#2AA0D8", Seller = "Federica", Woman = true, Say = "The whole republic fits in second gear.", Cars = "mc20 abarth giulia fiat500 f40 panda huracan golfr testarossa miata minijcw urus" },
            new CityDealer { Land = "minsk", I = 1, J = 2, Name = "АВТОСАЛОН НЁМАН", Sub = "НОВЫЕ И С ПРОБЕГОМ", Hex = "#2E8A3A", Seller = "Alesya", Woman = true, Say = "The streets are wide and very clean. Please keep it clean.", Cars = "niva octavia golfr duster yaris logan s580 m3e46 landcruiser rs6 v60 lc300" },
            new CityDealer { Land = "moscow", I = 1, J = 2, Name = "АВТОСАЛОН САДОВОЕ", Sub = "НОВЫЕ И С ПРОБЕГОМ", Hex = "#C8202E", Seller = "Irina", Woman = true, Say = "Heated everything. Seats, wheel, mirrors. Conversation, no.", Cars = "niva g63 lx600 s580 lc300 octavia m3g80 rangerover duster logan ghost stinger yaris" },
            new CityDealer { Land = "kyiv", I = 1, J = 2, Name = "АВТОСАЛОН ДНІПРО", Sub = "НОВІ ТА З ПРОБІГОМ", Hex = "#F2C21E", Seller = "Oksana", Woman = true, Say = "We never closed. Not one day. Which color?", Cars = "octavia duster golfr yaris model3 lc300 m3e46 niva clio rs6 hilux modely g63" },
            new CityDealer { Land = "rio", I = 1, J = 2, Name = "GUANABARA VEÍCULOS", Sub = "NOVOS E SEMINOVOS", Hex = "#18A85A", Seller = "Thiago", Woman = false, Say = "Windows down, music up. The air conditioning is for Paulistas.", Cars = "beetle sandero hilux duster strada fiat500 clio jimny golfr civicr m3g80 wrangler4 defender110 urus" },
            new CityDealer { Land = "cancun", I = 1, J = 2, Name = "AUTOS CARIBE", Sub = "NUEVOS Y SEMINUEVOS", Hex = "#18B8A8", Seller = "Ximena", Woman = true, Say = "It's been to Tulum more often than I have.", Cars = "beetle tacoma silverado wrangler4 hilux tahoe ranger jimny mustang f150 frontier golfr cj7" },
            new CityDealer { Land = "bangkok", I = 0, J = 2, Name = "KRUNG THEP AUTO", Sub = "NEW AND USED PICKUPS", Hex = "#8E3AC8", Seller = "Somchai", Woman = false, Say = "In the traffic here, you'll want to like the seats.", Cars = "hilux ranger civicr yaris landcruiser lc300 grcorolla s580 jimny brz alphard hilux85 m3g80 gtr35" },
            new CityDealer { Land = "sydney", I = 1, J = 1, Name = "HARBOUR CITY MOTORS", Sub = "NEW AND USED UTES", Hex = "#E07A1E", Seller = "Kylie", Woman = true, Say = "She'll be right, mate. She's got a bull bar.", Cars = "hilux ranger landcruiser lc300 xc90 raptorr lc80 defender110 modely jimny patrol grcorolla wrangler4 mustang" },
        };
    }

    /// Puts a dealership up in any land, also in Rome, Stockholm and Kiruna, which have makers of their own.
    public static class CityLots
    {
        /// Keeps the houses, the benches and the parked cars off its plot, until Raise.
        public static void Clear(CarLot c) { var clear = c.Area; Town.SellPlot = (c.R(-c.Wide / 2, 0, c.Wide / 2, c.Deep), Rect.MinMaxRect(clear.xMin - 0.3f, clear.yMin - 0.5f, clear.xMax + 0.3f, clear.yMax + 0.5f), c.Yaw); }
        /// A courtyard's lawn without the piece the dealership stands on: no grass right under its floor.
        public static List<Rect> Beside(Rect sheet) => Town.SellPlot is (Rect plot, Rect _, float _) ? Basement.Without(new List<Rect> { sheet }, plot) : new List<Rect> { sheet };
        /// Block (i, j) of a city: the dealership in the middle of its south side, or null when this isn't the block.
        public static CarLot Take(Abroad.Land L, string land, int i, int j, Rect inner, bool curb = true)
        {
            var who = CityDealer.Of(land); if (who == null || who.I != i || who.J != j) return null;
            var c = new CarLot(who, L.W(inner.center.x, 0, inner.yMin), 0, Mathf.Min(42, inner.width), Mathf.Min(33, inner.height - 14)) { Curb = curb }; Clear(c); return c;
        }
        public static void Raise(Abroad.Land L, Kit k, CarLot c, string look, int floors, Action<Vector3, float, string, string, float, float> letters, int seed)
        {
            c.SolidsFrom = L.Solids.Count; var o = c.Middle;
            Town.CarLotShell(k, c, look, r => L.Solid(r), letters, p => L.Tile(p)); foreach (var r in Town.CarLotSolids(c)) L.Solid(r, c.O.y - 1, c.O.y + 1.2f);
            letters(c.W(0, 3.35f, c.Deep - 0.47f), c.Yaw + 180, c.Who.Name, "#FFF6E6", 9, 0.9f); letters(c.W(0, 2.2f, c.Deep - 0.47f), c.Yaw + 180, c.Who.Sub, c.Who.Hex, 9, 0.5f);
            Town.EuroThing(L, o, 24, 8, null, (q, p) => Town.CarLotInside(q, c));
            // The city's own kind of house on top: offices and homes over the hall.
            var h = c.Hall; Town.EuroOver(L, new Rect(h.x - L.Origin.x, h.y - L.Origin.y, h.width, h.height), c.O.y + CarLot.Slab, look, floors, seed);
            c.SolidsTo = L.Solids.Count; L.Dealers.Add(c); L.Spots.Add((c.Who.Name, c.W(0, 0, -1.4f), c.Yaw)); var pin = c.W(0, 0, c.Fore); L.Pins.Add((new Vector2(pin.x, pin.z), Shapes.Hex(c.Who.Hex), c.Who.Name)); L.Parking.Add(c.R(-c.Wide / 2, 0, c.Wide / 2, c.Fore));
            Town.SellPlot = null;
        }
        /// For the makers that hang letters on the land itself.
        public static Action<Vector3, float, string, string, float, float> Letters(Abroad.Land L) => (at, yaw, text, hex, wide, high) => { var t = L.Tile(at); at += Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.06f; Jet.Letters(t, t.InverseTransformPoint(at), yaw, text, hex, wide, high); };      // well off the board: far from the middle of the world it would sink in
    }

    public abstract partial class EuroCity
    {
        /// The city's dealership, once it's built.
        public CarLot Lot;

        /// Its piece of block (i, j): the middle of the side on the wider street, up to 33 m deep, with houses left and right of it and behind.
        bool PlanLot(int i, int j, Rect inner)
        {
            var who = CityDealer.Of(Id); if (who == null || who.I != i || who.J != j) return false;
            float wide = Mathf.Min(42, inner.width); if (inner.width - wide < 9) wide = inner.width; float deep = Mathf.Min(33, inner.height - 18); bool north = across[j + 1].wide > across[j].wide;
            LotAt(new CarLot(who, P(inner.center.x, north ? inner.yMax : inner.yMin), north ? 180 : 0, wide, deep)); return true;
        }
        /// A dealership on a plot of its own: (x, z) is the middle of its front on the sidewalk line, yaw the way you walk in.
        protected void LotOn(float x, float z, float yaw, float wide, float deep, string look, int floors) { var who = CityDealer.Of(Id); if (who == null) return; LotAt(new CarLot(who, P(x, z), yaw, wide, deep) { Curb = false }); BuildLot(look, floors); }
        /// Keeps the houses, the benches and the parked cars off it.
        void LotAt(CarLot c) { Lot = c; CityLots.Clear(c); }

        void BuildLot(string look, int floors) { var o = Lot.Middle; CityLots.Raise(L, K(o.x - L.Origin.x, o.z - L.Origin.y), Lot, look, floors, Letters, 4711 + Id.Length * 13); }

        /// For the preview tool: every house block nobody needs, as "i,j x0 z0 x1 z1 wide? distance".
        public IEnumerable<string> FreeBlocks()
        {
            var busy = new List<Vector2>(); foreach (var d in Doors.Values) busy.Add(new Vector2(d.Door.x - L.Origin.x, d.Door.z - L.Origin.y)); foreach (var c in Counters) busy.Add(new Vector2(c.at.Door.x - L.Origin.x, c.at.Door.z - L.Origin.y));
            int last = -1, lj = -1; var list = new List<(float cost, string s, int i, int j)>();
            for (int i = 0; i + 1 < up.Count; i++) for (int j = 0; j + 1 < across.Count; j++)
            {
                float x0 = up[i].at + up[i].wide / 2, x1 = up[i + 1].at - up[i + 1].wide / 2, z0 = across[j].at + across[j].wide / 2, z1 = across[j + 1].at - across[j + 1].wide / 2; var b = Rect.MinMaxRect(x0, z0, x1, z1); if (b.width < 14 || b.height < 14 || Taken(b) || IsWet(b)) continue; last = i; lj = j;
                bool free = b.width > 24 && b.height > 24; var near = Rect.MinMaxRect(x0 - 2, z0 - 2, x1 + 2, z1 + 2); foreach (var q in busy) if (near.Contains(q)) free = false;
                foreach (var a in Basement.All) if (a.Far && a.OnMap(Rect.MinMaxRect(a.RampX - a.Wall - 1, a.Street - 1, a.RampX + a.Wall + 1, a.Roof + 1)).Overlaps(L.R(near.xMin, near.yMin, near.xMax, near.yMax))) free = false;
                float lo = 1e9f, hi = -1e9f; for (float x = x0 - 3; x <= x1 + 3; x += 3) for (float z = z0 - 3; z <= z1 + 3; z += 3) { float h = Height(x, z); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } if (hi - lo > 0.02f) free = false; if (!free) continue;
                float cost = (b.center - City.center).magnitude; if (across[j].wide < 14) cost += 120; if (b.height < 34) cost += 60; if (b.width < 38) cost += 60; list.Add((cost, $"{i},{j}  {x0:0.#},{z0:0.#} to {x1:0.#},{z1:0.#}  {b.width:0} x {b.height:0}  streets S {across[j].wide} N {across[j + 1].wide} W {up[i].wide} E {up[i + 1].wide}  look {LookAt(b.center.x, b.center.y)} {DistrictIn(b.center)} y{lo:0.0}", i, j));
            }
            list.Sort((a, b) => a.cost.CompareTo(b.cost)); foreach (var (c, s, i, j) in list) yield return (i == last && j == lj ? "LAST " : "") + s;
        }
        string DistrictIn(Vector2 c) { foreach (var (r, n) in L.Districts) if (r.Contains(c + L.Origin)) return n; return ""; }
    }
}
