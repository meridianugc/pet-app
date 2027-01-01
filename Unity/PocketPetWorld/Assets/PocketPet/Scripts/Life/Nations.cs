using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The countries you can go to, and the airports in them. Everything that shows a country (its flag on the phone,
    /// its card in Travel, the flight board, the stamp in your passport, the paint on its planes, its terminal) reads
    /// it from here, so a new one is a line here and its cities in EuroCity.cs and EuroNet.cs.
    public static class Nations
    {
        public class Nation
        {
            public string Id, Name, Own;                // "france", "France", "la France"
            public string Main, Air;                    // the land its map opens on, and the land with its nearest airport
            public string Flag, Fly, Hello;             // how its flag is drawn, its airline's two letters, what the border guard says
            public Jet.Livery Paint;
        }

        /// An airport abroad: which land it stands in and what's written on its walls.
        public class Port { public string Land, Name, Code; public Workplace.AirStyle Style; }

        public static readonly List<Nation> All = new List<Nation>
        {
            new Nation { Id = "italy", Name = "Italy", Own = "Italia", Main = "italy", Air = "italy", Flag = "v:#1E9150,#FFFFFF,#C8313E", Fly = "AU", Hello = "Benvenuti!", Paint = Jet.AureliaAir },
            new Nation { Id = "sweden", Name = "Sweden", Own = "Sverige", Main = "sweden", Air = "sweden", Flag = "x:#1F62A8,#FFCD1F", Fly = "NV", Hello = "Välkommen!", Paint = Jet.Nordvind },
            new Nation { Id = "denmark", Name = "Denmark", Own = "Danmark", Main = "copenhagen", Air = "sweden", Flag = "x:#C8102E,#FFFFFF", Fly = "NV", Hello = "Velkommen!", Paint = Jet.Nordvind },
            new Nation { Id = "norway", Name = "Norway", Own = "Norge", Main = "oslo", Air = "oslo", Flag = "x:#BA0C2F,#F4F4F0", Fly = "NL", Hello = "Velkommen til Norge!", Paint = Jet.Nordlys },
            new Nation { Id = "finland", Name = "Finland", Own = "Suomi", Main = "helsinki", Air = "helsinki", Flag = "x:#F6F6F4,#0B3C8C", Fly = "SN", Hello = "Tervetuloa Suomeen!", Paint = Jet.Sinilintu },
            new Nation { Id = "greece", Name = "Greece", Own = "Ελλάδα", Main = "athens", Air = "athens", Flag = "g:#1F5FA8,#FFFFFF", Fly = "AT", Hello = "Καλώς ήρθατε!", Paint = Jet.Meltemi },
            new Nation { Id = "croatia", Name = "Croatia", Own = "Hrvatska", Main = "dubrovnik", Air = "dubrovnik", Flag = "h:#E0202A,#FFFFFF,#1F3F8E", Fly = "JB", Hello = "Dobro došli!", Paint = Jet.Galeb },
            new Nation { Id = "serbia", Name = "Serbia", Own = "Srbija", Main = "belgrade", Air = "belgrade", Flag = "h:#C8283A,#1F3F8E,#FFFFFF", Fly = "BS", Hello = "Dobro došli, brate!", Paint = Jet.Vrabac },
            new Nation { Id = "romania", Name = "Romania", Own = "România", Main = "bucharest", Air = "bucharest", Flag = "v:#1F3F8E,#F2C230,#C8283A", Fly = "RM", Hello = "Bine ai venit!", Paint = Jet.Lastun },
            new Nation { Id = "turkey", Name = "Turkey", Own = "Türkiye", Main = "istanbul", Air = "istanbul", Flag = "c:#E30A17,#FFFFFF", Fly = "HZ", Hello = "Hoş geldiniz!", Paint = Jet.Hezarfen },
            new Nation { Id = "estonia", Name = "Estonia", Own = "Eesti", Main = "tallinn", Air = "tallinn", Flag = "h:#0072CE,#22262A,#FFFFFF", Fly = "PS", Hello = "Tere tulemast!", Paint = Jet.TallinnAir },
            new Nation { Id = "latvia", Name = "Latvia", Own = "Latvija", Main = "riga", Air = "riga", Flag = "h:#9E3039,#FFFFFF,#9E3039", Fly = "SP", Hello = "Laipni lūdzam!", Paint = Jet.RigaAir },
            new Nation { Id = "lithuania", Name = "Lithuania", Own = "Lietuva", Main = "vilnius", Air = "vilnius", Flag = "h:#FDB913,#006A44,#C1272D", Fly = "GR", Hello = "Sveiki atvykę!", Paint = Jet.VilniusAir },
            new Nation { Id = "luxembourg", Name = "Luxembourg", Own = "Lëtzebuerg", Main = "luxembourg", Air = "luxembourg", Flag = "h:#EF3340,#FFFFFF,#00A3E0", Fly = "MX", Hello = "Wëllkomm!", Paint = Jet.LuxembourgAir },
            new Nation { Id = "liechtenstein", Name = "Liechtenstein", Own = "Liechtenstein", Main = "vaduz", Air = "vaduz", Flag = "h:#002B7F,#CE1126", Fly = "FL", Hello = "Hoi zemma!", Paint = Jet.VaduzAir },
            new Nation { Id = "slovakia", Name = "Slovakia", Own = "Slovensko", Main = "bratislava", Air = "bratislava", Flag = "h:#FFFFFF,#0B4EA2,#EE1C25", Fly = "SK", Hello = "Vitajte!", Paint = Jet.BratislavaAir },
            new Nation { Id = "slovenia", Name = "Slovenia", Own = "Slovenija", Main = "ljubljana", Air = "ljubljana", Flag = "h:#FFFFFF,#005CE5,#ED1C24", Fly = "SI", Hello = "Dobrodošli!", Paint = Jet.LjubljanaAir },
            new Nation { Id = "bosnia", Name = "Bosnia and Herzegovina", Own = "Bosna i Hercegovina", Main = "sarajevo", Air = "sarajevo", Flag = "v:#1F3F8E,#F2C230,#1F3F8E", Fly = "BA", Hello = "Dobro došli!", Paint = Jet.SarajevoAir },
            new Nation { Id = "montenegro", Name = "Montenegro", Own = "Crna Gora", Main = "podgorica", Air = "podgorica", Flag = "h:#C8202A,#D9A82E,#C8202A", Fly = "ME", Hello = "Dobro došli!", Paint = Jet.PodgoricaAir },
            new Nation { Id = "albania", Name = "Albania", Own = "Shqipëria", Main = "tirana", Air = "tirana", Flag = "h:#C8102E,#22262A,#C8102E", Fly = "AB", Hello = "Mirë se vini!", Paint = Jet.TiranaAir },
            new Nation { Id = "north macedonia", Name = "North Macedonia", Own = "Severna Makedonija", Main = "skopje", Air = "skopje", Flag = "h:#D8202A,#F2C230,#D8202A", Fly = "MK", Hello = "Dobredojde!", Paint = Jet.SkopjeAir },
            new Nation { Id = "kosovo", Name = "Kosovo", Own = "Kosova", Main = "pristina", Air = "pristina", Flag = "h:#244AA5,#D0A650,#244AA5", Fly = "KS", Hello = "Mirë se vini!", Paint = Jet.PristinaAir },
            new Nation { Id = "bulgaria", Name = "Bulgaria", Own = "Balgariya", Main = "sofia", Air = "sofia", Flag = "h:#FFFFFF,#00966E,#D62612", Fly = "BG", Hello = "Dobre doshli!", Paint = Jet.SofiaAir },
            new Nation { Id = "moldova", Name = "Moldova", Own = "Moldova", Main = "chisinau", Air = "chisinau", Flag = "v:#0046AE,#FFD200,#CC092F", Fly = "MD", Hello = "Bine ați venit!", Paint = Jet.ChisinauAir },
            new Nation { Id = "malta", Name = "Malta", Own = "Malta", Main = "valletta", Air = "valletta", Flag = "v:#FFFFFF,#CF142B", Fly = "KM", Hello = "Merħba!", Paint = Jet.VallettaAir },
            new Nation { Id = "cyprus", Name = "Cyprus", Own = "Kypros", Main = "nicosia", Air = "nicosia", Flag = "h:#FFFFFF,#D57800,#FFFFFF", Fly = "CY", Hello = "Kalós írthate!", Paint = Jet.NicosiaAir },
            new Nation { Id = "andorra", Name = "Andorra", Own = "Andorra", Main = "andorra", Air = "andorra", Flag = "v:#10069F,#FEDD00,#D50032", Fly = "AN", Hello = "Bon dia!", Paint = Jet.AndorraAir },
            new Nation { Id = "san marino", Name = "San Marino", Own = "San Marino", Main = "sanmarino", Air = "sanmarino", Flag = "h:#FFFFFF,#5EB6E4", Fly = "TT", Hello = "Benvenuti!", Paint = Jet.SanMarinoAir },
            new Nation { Id = "belarus", Name = "Belarus", Own = "Bielaruś", Main = "minsk", Air = "minsk", Flag = "h:#CE1720,#CE1720,#007C30", Fly = "BY", Hello = "Vitajem!", Paint = Jet.MinskAir },
            new Nation { Id = "russia", Name = "Russia", Own = "Rossiya", Main = "moscow", Air = "moscow", Flag = "h:#FFFFFF,#0039A6,#D52B1E", Fly = "RU", Hello = "Dobro pozhalovat!", Paint = Jet.MoscowAir },
            new Nation { Id = "ukraine", Name = "Ukraine", Own = "Ukrayina", Main = "kyiv", Air = "kyiv", Flag = "h:#0057B7,#FFD700", Fly = "UZ", Hello = "Laskavo prosymo!", Paint = Jet.KyivAir },
            new Nation { Id = "brazil", Name = "Brazil", Own = "Brasil", Main = "rio", Air = "rio", Flag = "b:#009C3B,#FFDF00,#1F2E7A", Fly = "LA", Hello = "Bem-vindo ao Rio!", Paint = Jet.RioAir },
            new Nation { Id = "mexico", Name = "Mexico", Own = "México", Main = "cancun", Air = "cancun", Flag = "v:#006847,#FFFFFF,#CE1126", Fly = "BT", Hello = "¡Bienvenidos! The water really is that color.", Paint = Jet.CancunAir },
            new Nation { Id = "thailand", Name = "Thailand", Own = "Prathet Thai", Main = "bangkok", Air = "bangkok", Flag = "h:#A51931,#F4F5F8,#2D2A4A,#2D2A4A,#F4F5F8,#A51931", Fly = "BT", Hello = "Sawasdee! Eaten yet? No? Good.", Paint = Jet.BangkokAir },
            new Nation { Id = "australia", Name = "Australia", Own = "Straya", Main = "sydney", Air = "sydney", Flag = "a:#1B2A6B,#F4F5F8,#C8202E", Fly = "AU", Hello = "G'day! No spiders today. That we know of.", Paint = Jet.SydneyAir },
            new Nation { Id = "iceland", Name = "Iceland", Own = "Ísland", Main = "reykjavik", Air = "reykjavik", Flag = "x:#02529C,#DC1E35", Fly = "LU", Hello = "Velkomin til Íslands!", Paint = Jet.Lundi },
            new Nation { Id = "france", Name = "France", Own = "France", Main = "paris", Air = "paris", Flag = "v:#1F3F8F,#FFFFFF,#E1343F", Fly = "HX", Hello = "Bienvenue !", Paint = Jet.Hexagone },
            new Nation { Id = "uk", Name = "United Kingdom", Own = "United Kingdom", Main = "london", Air = "london", Flag = "u:#1B2F6B,#FFFFFF,#C8102E", Fly = "AL", Hello = "Welcome!", Paint = Jet.Albion },
            new Nation { Id = "ireland", Name = "Ireland", Own = "Éire", Main = "dublin", Air = "dublin", Flag = "v:#169B62,#FFFFFF,#FF883E", Fly = "EM", Hello = "Fáilte!", Paint = Jet.Shamrock },
            new Nation { Id = "japan", Name = "Japan", Own = "日本", Main = "tokyo", Air = "tokyo", Flag = "o:#FFFFFF,#BC002D", Fly = "HN", Hello = "ようこそ! Welcome to Japan!", Paint = Jet.Hinode },
            new Nation { Id = "netherlands", Name = "Netherlands", Own = "Nederland", Main = "amsterdam", Air = "amsterdam", Flag = "h:#AE1C28,#FFFFFF,#21468B", Fly = "TU", Hello = "Welkom!", Paint = Jet.Tulp },
            new Nation { Id = "belgium", Name = "Belgium", Own = "België · Belgique", Main = "brussels", Air = "brussels", Flag = "v:#17191C,#F5D13B,#E0303A", Fly = "ZK", Hello = "Bienvenue! Welkom!", Paint = Jet.Zinneke },
            new Nation { Id = "germany", Name = "Germany", Own = "Deutschland", Main = "berlin", Air = "berlin", Flag = "h:#17191C,#D3202E,#F5C518", Fly = "AW", Hello = "Willkommen!", Paint = Jet.Adler },
            new Nation { Id = "switzerland", Name = "Switzerland", Own = "Schweiz · Suisse · Svizzera", Main = "zurich", Air = "zurich", Flag = "p:#D52B1E,#FFFFFF", Fly = "EZ", Hello = "Grüezi!", Paint = Jet.Enzian },
            new Nation { Id = "czechia", Name = "Czechia", Own = "Česko", Main = "prague", Air = "prague", Flag = "t:#FFFFFF,#D7141A,#11457E", Fly = "KO", Hello = "Dobrý den!", Paint = Jet.Koruna },
            new Nation { Id = "spain", Name = "Spain", Own = "España", Main = "barcelona", Air = "barcelona", Flag = "h:#C8102E,#F5C518,#C8102E", Fly = "TO", Hello = "¡Bienvenidos! Benvinguts!", Paint = Jet.Toro },
            new Nation { Id = "portugal", Name = "Portugal", Own = "Portugal", Main = "lisbon", Air = "lisbon", Flag = "v:#046A38,#DA291C,#DA291C", Fly = "LZ", Hello = "Bem-vindo a Portugal!", Paint = Jet.Luz },
            new Nation { Id = "emirates", Name = "Dubai", Own = "Dubai", Main = "dubai", Air = "dubai", Flag = "h:#1F8E4A,#FFFFFF,#17191C", Fly = "FD", Hello = "Marhaba! Welcome to Dubai.", Paint = Jet.Falcon },
            new Nation { Id = "usa", Name = "United States", Own = "the United States", Main = "newyork", Air = "newyork", Flag = "v:#1F4E9E,#FFFFFF,#F08A24", Fly = "GN", Hello = "Welcome to New York. Keep it moving!", Paint = Jet.Gotham },
            new Nation { Id = "poland", Name = "Poland", Own = "Polska", Main = "warsaw", Air = "warsaw", Flag = "h:#FFFFFF,#DC143C", Fly = "BC", Hello = "Dzień dobry!", Paint = Jet.Bocian },
            new Nation { Id = "hungary", Name = "Hungary", Own = "Magyarország", Main = "budapest", Air = "budapest", Flag = "h:#CE2939,#FFFFFF,#477050", Fly = "PK", Hello = "Jó napot!", Paint = Jet.Paprika },
            new Nation { Id = "austria", Name = "Austria", Own = "Österreich", Main = "vienna", Air = "vienna", Flag = "h:#ED2939,#FFFFFF,#ED2939", Fly = "WZ", Hello = "Servus!", Paint = Jet.Walzer },
        };

        public static readonly List<Port> Ports = new List<Port>
        {
            new Port { Land = "italy", Name = "Rome International", Code = "FCO", Style = new Workplace.AirStyle
            {
                Name = "ROMA INTERNAZIONALE", Code = "FCO", Floor = "#E3D8C6", Accent = "#0F6E66", Accent2 = "#C9A227", Wall = "#EFE7DA",
                Departures = "PARTENZE", Arrivals = "ARRIVI", Gates = "GATE", Security = "CONTROLLI", Passport = "CONTROLLO PASSAPORTI", Baggage = "RITIRO BAGAGLI", Exit = "USCITA",
                Coffee = "Caffè Aurelio", Food = "Trattoria del Volo", Bar = "Bar Spritz", Duty = "Duty Free", Lounge = "Sala Doria",
                OutsideA = Jet.AureliaAir, OutsideB = Jet.MapleAir,
            } },
            new Port { Land = "sweden", Name = "Stockholm Airport", Code = "ARN", Style = new Workplace.AirStyle
            {
                Name = "STOCKHOLM ARLANDA", Code = "ARN", Floor = "#DCDFE0", Accent = "#1D3F8A", Accent2 = "#F2C230", Wall = "#F1F2F0",
                Departures = "AVGÅNGAR", Arrivals = "ANKOMSTER", Gates = "GATE", Security = "SÄKERHET", Passport = "PASSKONTROLL", Baggage = "BAGAGEBAND", Exit = "UTGÅNG",
                Coffee = "Fika Bar", Food = "Smörgås Kök", Bar = "Skål Bar", Duty = "Tax Free", Lounge = "Norrsken Lounge",
                OutsideA = Jet.Nordvind, OutsideB = Jet.MapleAir,
            } },
            new Port { Land = "paris", Name = "Paris Airport", Code = "CDG", Style = new Workplace.AirStyle
            {
                Name = "PARIS CHARLES DE GAULLE", Code = "CDG", Floor = "#DDD9D0", Accent = "#1B2F63", Accent2 = "#E1343F", Wall = "#EFECE4",
                Departures = "DÉPARTS", Arrivals = "ARRIVÉES", Gates = "PORTES", Security = "CONTRÔLES", Passport = "CONTRÔLE DES PASSEPORTS", Baggage = "BAGAGES", Exit = "SORTIE",
                Coffee = "Café Marcel", Food = "Brasserie du Vol", Bar = "Bar à Champagne", Duty = "Duty Free", Lounge = "Salon Étoile",
                OutsideA = Jet.Hexagone, OutsideB = Jet.AureliaAir,
            } },
            new Port { Land = "riviera", Name = "Nice Airport", Code = "NCE", Style = new Workplace.AirStyle
            {
                Name = "NICE CÔTE D'AZUR", Code = "NCE", Floor = "#E3DCCB", Accent = "#1F6FA8", Accent2 = "#E8B93A", Wall = "#F4EFE2",
                Departures = "DÉPARTS", Arrivals = "ARRIVÉES", Gates = "PORTES", Security = "CONTRÔLES", Passport = "CONTRÔLE DES PASSEPORTS", Baggage = "BAGAGES", Exit = "SORTIE",
                Coffee = "Café Azur", Food = "La Socca", Bar = "Bar Rosé", Duty = "Duty Free", Lounge = "Salon Riviera",
                OutsideA = Jet.Hexagone, OutsideB = Jet.AureliaAir,
            } },
            new Port { Land = "london", Name = "London Heathrow", Code = "LHR", Style = new Workplace.AirStyle
            {
                Name = "LONDON HEATHROW", Code = "LHR", Floor = "#D3D5D8", Accent = "#4B2F7E", Accent2 = "#F2C230", Wall = "#EEF0F2",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "UK BORDER", Baggage = "BAGGAGE RECLAIM", Exit = "WAY OUT",
                Coffee = "Brew & Bean", Food = "The Flying Ploughman", Bar = "The Departure Arms", Duty = "Duty Free", Lounge = "Mayfair Lounge",
                OutsideA = Jet.Albion, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "edinburgh", Name = "Edinburgh Airport", Code = "EDI", Style = new Workplace.AirStyle
            {
                Name = "EDINBURGH AIRPORT", Code = "EDI", Floor = "#CFCFCB", Accent = "#1F4E8C", Accent2 = "#8E6EA0", Wall = "#ECEBE6",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "UK BORDER", Baggage = "BAGGAGE RECLAIM", Exit = "WAY OUT",
                Coffee = "Thistle Coffee", Food = "The Flying Haggis", Bar = "The Wee Dram", Duty = "Duty Free", Lounge = "Castle Lounge",
                OutsideA = Jet.Albion, OutsideB = Jet.Shamrock,
            } },
            new Port { Land = "dublin", Name = "Dublin Airport", Code = "DUB", Style = new Workplace.AirStyle
            {
                Name = "DUBLIN · BAILE ÁTHA CLIATH", Code = "DUB", Floor = "#D6D8D2", Accent = "#1F7A52", Accent2 = "#E08A2E", Wall = "#F0F1EC",
                Departures = "IMEACHTAÍ", Arrivals = "TEACHTAÍ", Gates = "GEATAÍ", Security = "SLÁNDÁIL", Passport = "PASPHOIST", Baggage = "BAGÁISTE", Exit = "BEALACH AMACH",
                Coffee = "Soda & Bean", Food = "The Travelling Stew", Bar = "The Last Round", Duty = "Duty Free", Lounge = "Emerald Lounge",
                OutsideA = Jet.Shamrock, OutsideB = Jet.Albion,
            } },
            new Port { Land = "tokyo", Name = "Tokyo Haneda", Code = "HND", Style = new Workplace.AirStyle
            {
                Name = "東京羽田 TOKYO HANEDA", Code = "HND", Floor = "#D9D6CE", Accent = "#1E3F8A", Accent2 = "#D3171E", Wall = "#F3F0E8",
                Departures = "出発 DEPARTURES", Arrivals = "到着 ARRIVALS", Gates = "搭乗口 GATES", Security = "保安検査 SECURITY", Passport = "入国審査 IMMIGRATION", Baggage = "手荷物 BAGGAGE", Exit = "出口 EXIT",
                Coffee = "Kissa Sora", Food = "Runway Ramen", Bar = "Highball Bar", Duty = "Duty Free 免税", Lounge = "Sakura Lounge",
                OutsideA = Jet.Hinode, OutsideB = Jet.MapleAir,
            } },
            new Port { Land = "amsterdam", Name = "Amsterdam Schiphol", Code = "AMS", Style = new Workplace.AirStyle
            {
                Name = "AMSTERDAM SCHIPHOL", Code = "AMS", Floor = "#CFCFCB", Accent = "#1E5FA8", Accent2 = "#F2C230", Wall = "#F1F1EC",
                Departures = "VERTREK DEPARTURES", Arrivals = "AANKOMST ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASPOORTCONTROLE", Baggage = "BAGAGE", Exit = "UITGANG",
                Coffee = "Koffie Molen", Food = "De Vliegende Haring", Bar = "Bruin Café Boarding", Duty = "Tax Free", Lounge = "Tulip Lounge",
                OutsideA = Jet.Tulp, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "brussels", Name = "Brussels Airport", Code = "BRU", Style = new Workplace.AirStyle
            {
                Name = "BRUSSELS AIRPORT", Code = "BRU", Floor = "#C9C4BA", Accent = "#17191C", Accent2 = "#E8B93A", Wall = "#F0EDE4",
                Departures = "DÉPARTS VERTREK", Arrivals = "ARRIVÉES AANKOMST", Gates = "PORTES GATES", Security = "SÉCURITÉ", Passport = "PASSEPORTS PASPOORTEN", Baggage = "BAGAGES", Exit = "SORTIE UITGANG",
                Coffee = "Café Praline", Food = "La Friterie", Bar = "Bar Tripel", Duty = "Duty Free Chocolat", Lounge = "Atom Lounge",
                OutsideA = Jet.Zinneke, OutsideB = Jet.Tulp,
            } },
            new Port { Land = "berlin", Name = "Berlin Airport", Code = "BER", Style = new Workplace.AirStyle
            {
                Name = "BERLIN BRANDENBURG", Code = "BER", Floor = "#C2BEB6", Accent = "#8E1F2A", Accent2 = "#E8B93A", Wall = "#EDE8DE",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "FLUGSTEIGE", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCKAUSGABE", Exit = "AUSGANG",
                Coffee = "Kaffeehaus Spree", Food = "Curry & Co", Bar = "Bar Zwölf Jahre Später", Duty = "Duty Free", Lounge = "Adler Lounge",
                OutsideA = Jet.Adler, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "zurich", Name = "Zurich Airport", Code = "ZRH", Style = new Workplace.AirStyle
            {
                Name = "FLUGHAFEN ZÜRICH", Code = "ZRH", Floor = "#B9BCBE", Accent = "#C8202E", Accent2 = "#26282B", Wall = "#EEF0F0",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "GATES", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCK", Exit = "AUSGANG",
                Coffee = "Café Gipfeli", Food = "Rösti & Co", Bar = "Bar Fünf Vor Zwölf", Duty = "Uhren & Schoggi", Lounge = "Matterhorn Lounge",
                OutsideA = Jet.Enzian, OutsideB = Jet.Adler,
            } },
            new Port { Land = "prague", Name = "Prague Airport", Code = "PRG", Style = new Workplace.AirStyle
            {
                Name = "LETIŠTĚ PRAHA", Code = "PRG", Floor = "#A8A296", Accent = "#1F4E9A", Accent2 = "#D7141A", Wall = "#F0EDE4",
                Departures = "ODLETY", Arrivals = "PŘÍLETY", Gates = "GATES", Security = "BEZPEČNOST", Passport = "PASOVÁ KONTROLA", Baggage = "ZAVAZADLA", Exit = "VÝCHOD",
                Coffee = "Kavárna Orloj", Food = "Guláš & Knedlík", Bar = "Pivnice U Letadla", Duty = "Křišťál & Loutky", Lounge = "Vltava Lounge",
                OutsideA = Jet.Koruna, OutsideB = Jet.Walzer,
            } },
            new Port { Land = "barcelona", Name = "Barcelona El Prat", Code = "BCN", Style = new Workplace.AirStyle
            {
                Name = "AEROPORT DE BARCELONA", Code = "BCN", Floor = "#D9D2C4", Accent = "#E8703A", Accent2 = "#2E7AC8", Wall = "#F6F2EA",
                Departures = "SORTIDES", Arrivals = "ARRIBADES", Gates = "PORTES", Security = "SEGURETAT", Passport = "CONTROL DE PASSAPORTS", Baggage = "RECOLLIDA D'EQUIPATGES", Exit = "SORTIDA",
                Coffee = "Cafès Tallat", Food = "La Paella", Bar = "Bar Vermut", Duty = "Pernil & Cava", Lounge = "Sala Miró",
                OutsideA = Jet.Toro, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "madrid", Name = "Madrid Barajas", Code = "MAD", Style = new Workplace.AirStyle
            {
                Name = "AEROPUERTO DE MADRID", Code = "MAD", Floor = "#CFC6B4", Accent = "#F2B632", Accent2 = "#C8322E", Wall = "#F4EEE0",
                Departures = "SALIDAS", Arrivals = "LLEGADAS", Gates = "PUERTAS", Security = "SEGURIDAD", Passport = "CONTROL DE PASAPORTES", Baggage = "RECOGIDA DE EQUIPAJES", Exit = "SALIDA",
                Coffee = "Café Cortado", Food = "La Tortilla", Bar = "Bar Vermut", Duty = "Jamón & Rioja", Lounge = "Sala Velázquez",
                OutsideA = Jet.Toro, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "seville", Name = "Sevilla San Pablo", Code = "SVQ", Style = new Workplace.AirStyle
            {
                Name = "AEROPUERTO DE SEVILLA", Code = "SVQ", Floor = "#D8C29A", Accent = "#E8A02E", Accent2 = "#1E5E9A", Wall = "#F4EEE0",
                Departures = "SALIDAS", Arrivals = "LLEGADAS", Gates = "PUERTAS", Security = "SEGURIDAD", Passport = "CONTROL DE PASAPORTES", Baggage = "RECOGIDA DE EQUIPAJES", Exit = "SALIDA",
                Coffee = "Café Manchado", Food = "El Pescaíto", Bar = "Bar Manzanilla", Duty = "Aceite & Azulejos", Lounge = "Sala Murillo",
                OutsideA = Jet.Toro, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "ibiza", Name = "Eivissa es Codolar", Code = "IBZ", Style = new Workplace.AirStyle
            {
                Name = "AEROPORT D'EIVISSA", Code = "IBZ", Floor = "#E9E2D2", Accent = "#E0508A", Accent2 = "#2E9AA0", Wall = "#FAF8F3",
                Departures = "SORTIDES", Arrivals = "ARRIBADES", Gates = "PORTES", Security = "SEGURETAT", Passport = "CONTROL DE PASSAPORTS", Baggage = "RECOLLIDA D'EQUIPATGES", Exit = "SORTIDA",
                Coffee = "Cafè Caleta", Food = "Bullit de Peix", Bar = "Bar de Herbes", Duty = "Sal & Espardenyes", Lounge = "Sala Tanit",
                OutsideA = Jet.Toro, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "lisbon", Name = "Lisboa Humberto Delgado", Code = "LIS", Style = new Workplace.AirStyle
            {
                Name = "AEROPORTO DE LISBOA", Code = "LIS", Floor = "#DAD3C2", Accent = "#2E6E4E", Accent2 = "#C8322E", Wall = "#F6F2E6",
                Departures = "PARTIDAS", Arrivals = "CHEGADAS", Gates = "PORTAS", Security = "SEGURANÇA", Passport = "CONTROLO DE PASSAPORTES", Baggage = "RECOLHA DE BAGAGEM", Exit = "SAÍDA",
                Coffee = "Café Bica", Food = "A Bifana", Bar = "Bar Ginjinha", Duty = "Sardinhas & Porto", Lounge = "Sala Tejo",
                OutsideA = Jet.Luz, OutsideB = Jet.Toro,
            } },
            new Port { Land = "porto", Name = "Porto Sá Carneiro", Code = "OPO", Style = new Workplace.AirStyle
            {
                Name = "AEROPORTO DO PORTO", Code = "OPO", Floor = "#CFCBC2", Accent = "#1E4E8E", Accent2 = "#8E1F24", Wall = "#F2F2EE",
                Departures = "PARTIDAS", Arrivals = "CHEGADAS", Gates = "PORTAS", Security = "SEGURANÇA", Passport = "CONTROLO DE PASSAPORTES", Baggage = "RECOLHA DE BAGAGEM", Exit = "SAÍDA",
                Coffee = "Café Cimbalino", Food = "A Francesinha", Bar = "Bar Tawny", Duty = "Porto & Azulejo", Lounge = "Sala Douro",
                OutsideA = Jet.Luz, OutsideB = Jet.Toro,
            } },
            new Port { Land = "oslo", Name = "Oslo Lufthavn", Code = "OSL", Style = new Workplace.AirStyle
            {
                Name = "OSLO LUFTHAVN", Code = "OSL", Floor = "#B99A72", Accent = "#1F3F6E", Accent2 = "#BA0C2F", Wall = "#F2F2EE",
                Departures = "AVGANG", Arrivals = "ANKOMST", Gates = "UTGANGER", Security = "SIKKERHETSKONTROLL", Passport = "PASSKONTROLL", Baggage = "BAGASJE", Exit = "UTGANG",
                Coffee = "Kaffe Fjord", Food = "Pølse & Lompe", Bar = "Bar Akevitt", Duty = "Brunost & Laks", Lounge = "Nordlys Salong",
                OutsideA = Jet.Nordlys, OutsideB = Jet.Nordvind,
            } },
            new Port { Land = "bergen", Name = "Bergen Lufthavn Flesland", Code = "BGO", Style = new Workplace.AirStyle
            {
                Name = "BERGEN LUFTHAVN", Code = "BGO", Floor = "#8E8A84", Accent = "#9A3226", Accent2 = "#1F3F6E", Wall = "#EFEDE6",
                Departures = "AVGANG", Arrivals = "ANKOMST", Gates = "UTGANGER", Security = "SIKKERHETSKONTROLL", Passport = "PASSKONTROLL", Baggage = "BAGASJE", Exit = "UTGANG",
                Coffee = "Kaffe Regn", Food = "Fiskesuppe", Bar = "Bar Bryggen", Duty = "Tørrfisk & Ull", Lounge = "Fjord Salong",
                OutsideA = Jet.Nordlys, OutsideB = Jet.Nordvind,
            } },
            new Port { Land = "helsinki", Name = "Helsinki-Vantaa", Code = "HEL", Style = new Workplace.AirStyle
            {
                Name = "HELSINKI-VANTAA", Code = "HEL", Floor = "#A8A49C", Accent = "#0B3C8C", Accent2 = "#2A2E32", Wall = "#F2F1EC",
                Departures = "LÄHTEVÄT", Arrivals = "SAAPUVAT", Gates = "PORTIT", Security = "TURVATARKASTUS", Passport = "PASSINTARKASTUS", Baggage = "MATKATAVARAT", Exit = "ULOS",
                Coffee = "Kahvila Aalto", Food = "Lohikeitto & Leipä", Bar = "Baari Hiljaisuus", Duty = "Salmiakki & Lasi", Lounge = "Sauna Salonki",
                OutsideA = Jet.Sinilintu, OutsideB = Jet.Nordvind,
            } },
            new Port { Land = "reykjavik", Name = "Keflavík", Code = "KEF", Style = new Workplace.AirStyle
            {
                Name = "KEFLAVÍK", Code = "KEF", Floor = "#7E8084", Accent = "#F2792A", Accent2 = "#22262A", Wall = "#E9EBEA",
                Departures = "BROTTFARIR", Arrivals = "KOMUR", Gates = "HLIÐ", Security = "ÖRYGGISLEIT", Passport = "VEGABRÉF", Baggage = "FARANGUR", Exit = "ÚT",
                Coffee = "Kaffi Hraun", Food = "Súpa & Brauð", Bar = "Bar Miðnætursól", Duty = "Ull & Lakkrís", Lounge = "Salur Norðurljósa",
                OutsideA = Jet.Lundi, OutsideB = Jet.Nordlys,
            } },
            new Port { Land = "athens", Name = "Athens", Code = "ATH", Style = new Workplace.AirStyle
            {
                Name = "ATHENS", Code = "ATH", Floor = "#D9D2C2", Accent = "#1F5FA8", Accent2 = "#F2C230", Wall = "#F4F1E8",
                Departures = "ΑΝΑΧΩΡΗΣΕΙΣ", Arrivals = "ΑΦΙΞΕΙΣ", Gates = "ΠΥΛΕΣ", Security = "ΕΛΕΓΧΟΣ", Passport = "ΔΙΑΒΑΤΗΡΙΑ", Baggage = "ΑΠΟΣΚΕΥΕΣ", Exit = "ΕΞΟΔΟΣ",
                Coffee = "Καφές Φρέντο", Food = "Πίτα & Σία", Bar = "Bar Μελτέμι", Duty = "Λάδι & Ούζο", Lounge = "Αίθουσα Αιγαίο",
                OutsideA = Jet.Meltemi, OutsideB = Jet.Lundi,
            } },
            new Port { Land = "santorini", Name = "Santorini", Code = "JTR", Style = new Workplace.AirStyle
            {
                Name = "SANTORINI", Code = "JTR", Floor = "#E4DFD2", Accent = "#2B6FB4", Accent2 = "#F2C230", Wall = "#F6F4EE",
                Departures = "ΑΝΑΧΩΡΗΣΕΙΣ", Arrivals = "ΑΦΙΞΕΙΣ", Gates = "ΠΥΛΕΣ", Security = "ΕΛΕΓΧΟΣ", Passport = "ΔΙΑΒΑΤΗΡΙΑ", Baggage = "ΑΠΟΣΚΕΥΕΣ", Exit = "ΕΞΟΔΟΣ",
                Coffee = "Καφέ Καλντέρα", Food = "Φάβα & Σία", Bar = "Bar Ηφαίστειο", Duty = "Κρασί & Κάπαρη", Lounge = "Αίθουσα Θήρα",
                OutsideA = Jet.Meltemi, OutsideB = Jet.Lundi,
            } },
            new Port { Land = "dubrovnik", Name = "Dubrovnik", Code = "DBV", Style = new Workplace.AirStyle
            {
                Name = "DUBROVNIK", Code = "DBV", Floor = "#E3DAC6", Accent = "#C8322E", Accent2 = "#E0702A", Wall = "#F4F0E4",
                Departures = "ODLASCI", Arrivals = "DOLASCI", Gates = "IZLAZI", Security = "KONTROLA", Passport = "PUTOVNICE", Baggage = "PRTLJAGA", Exit = "IZLAZ",
                Coffee = "Kava Stradun", Food = "Burek & Sin", Bar = "Bar Bura", Duty = "Vino & Lavanda", Lounge = "Salon Ragusa",
                OutsideA = Jet.Galeb, OutsideB = Jet.Meltemi,
            } },
            new Port { Land = "belgrade", Name = "Belgrade", Code = "BEG", Style = new Workplace.AirStyle
            {
                Name = "BELGRADE", Code = "BEG", Floor = "#D9D4C8", Accent = "#A8283A", Accent2 = "#D9AE4E", Wall = "#F2EEE4",
                Departures = "ODLASCI", Arrivals = "DOLASCI", Gates = "IZLAZI", Security = "KONTROLA", Passport = "PASOŠI", Baggage = "PRTLJAG", Exit = "IZLAZ",
                Coffee = "Kafa Terazije", Food = "Leskovac Grill", Bar = "Bar Sava", Duty = "Rakija & Ajvar", Lounge = "Salon Tesla",
                OutsideA = Jet.Vrabac, OutsideB = Jet.Galeb,
            } },
            new Port { Land = "bucharest", Name = "Bucharest", Code = "OTP", Style = new Workplace.AirStyle
            {
                Name = "BUCHAREST", Code = "OTP", Floor = "#DCD6C8", Accent = "#1F3F8E", Accent2 = "#F2C230", Wall = "#F4F0E6",
                Departures = "PLECĂRI", Arrivals = "SOSIRI", Gates = "PORȚI", Security = "SECURITATE", Passport = "PAȘAPOARTE", Baggage = "BAGAJE", Exit = "IEȘIRE",
                Coffee = "Cafea Capșa", Food = "La Mici", Bar = "Bar Contele", Duty = "Miere & Țuică", Lounge = "Salon Carpați",
                OutsideA = Jet.Lastun, OutsideB = Jet.Vrabac,
            } },
            new Port { Land = "istanbul", Name = "Istanbul", Code = "IST", Style = new Workplace.AirStyle
            {
                Name = "İSTANBUL", Code = "IST", Floor = "#DAD6CC", Accent = "#C8202E", Accent2 = "#1F5E6E", Wall = "#F4F1E8",
                Departures = "GİDİŞ", Arrivals = "GELİŞ", Gates = "KAPILAR", Security = "GÜVENLİK", Passport = "PASAPORT", Baggage = "BAGAJ", Exit = "ÇIKIŞ",
                Coffee = "Kahve Dünyam", Food = "Simit & Çay", Bar = "Boğaz Bar", Duty = "Lokum & Halı", Lounge = "Hezarfen Salonu",
                OutsideA = Jet.Hezarfen, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "tallinn", Name = "Tallinn", Code = "TLL", Style = new Workplace.AirStyle
            {
                Name = "TALLINN", Code = "TLL", Floor = "#D8D4CA", Accent = "#0072CE", Accent2 = "#22262A", Wall = "#F4F1E8",
                Departures = "VÄLJUMISED", Arrivals = "SAABUMISED", Gates = "VÄRAVAD", Security = "TURVAKONTROLL", Passport = "PASSIKONTROLL", Baggage = "PAGAS", Exit = "VÄLJAPÄÄS",
                Coffee = "Kohv & Kaneel", Food = "Kiluleib", Bar = "Baar Hansa", Duty = "Marzipan & Linen", Lounge = "Pääsuke Lounge",
                OutsideA = Jet.TallinnAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "riga", Name = "Riga", Code = "RIX", Style = new Workplace.AirStyle
            {
                Name = "RĪGA", Code = "RIX", Floor = "#D8D4CA", Accent = "#9E3039", Accent2 = "#D9AE4E", Wall = "#F4F1E8",
                Departures = "IZLIDOŠANA", Arrivals = "IELIDOŠANA", Gates = "VĀRTI", Security = "DROŠĪBA", Passport = "PASU KONTROLE", Baggage = "BAGĀŽA", Exit = "IZEJA",
                Coffee = "Kafija Spāre", Food = "Pelmeņi", Bar = "Balzams Bar", Duty = "Amber & Balsam", Lounge = "Spāre Lounge",
                OutsideA = Jet.RigaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "vilnius", Name = "Vilnius", Code = "VNO", Style = new Workplace.AirStyle
            {
                Name = "VILNIUS", Code = "VNO", Floor = "#D8D4CA", Accent = "#006A44", Accent2 = "#FDB913", Wall = "#F4F1E8",
                Departures = "IŠVYKIMAS", Arrivals = "ATVYKIMAS", Gates = "VARTAI", Security = "SAUGUMAS", Passport = "PASŲ KONTROLĖ", Baggage = "BAGAŽAS", Exit = "IŠĖJIMAS",
                Coffee = "Kava Gandras", Food = "Kibinai", Bar = "Baras Gediminas", Duty = "Amber & Linen", Lounge = "Gandras Lounge",
                OutsideA = Jet.VilniusAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "luxembourg", Name = "Luxembourg", Code = "LUX", Style = new Workplace.AirStyle
            {
                Name = "LËTZEBUERG", Code = "LUX", Floor = "#D8D4CA", Accent = "#00A3E0", Accent2 = "#EF3340", Wall = "#F4F1E8",
                Departures = "DEPART", Arrivals = "ARRIVÉE", Gates = "PAARTEN", Security = "SÉCHERHEET", Passport = "PASSKONTROLL", Baggage = "GEPÄCK", Exit = "AUSGANG",
                Coffee = "Kaffi Um Eck", Food = "Kachkéis", Bar = "Bar Melusina", Duty = "Watches & Pralinés", Lounge = "Melusina Lounge",
                OutsideA = Jet.LuxembourgAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "bern", Name = "Bern", Code = "BRN", Style = new Workplace.AirStyle
            {
                Name = "BERN", Code = "BRN", Floor = "#D8D4CA", Accent = "#D8232A", Accent2 = "#F2C230", Wall = "#F4F1E8",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "GATES", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCK", Exit = "AUSGANG",
                Coffee = "Kaffi Bärli", Food = "Rösti Express", Bar = "Aare Bar", Duty = "Schoggi & Uhren", Lounge = "Bärli Lounge",
                OutsideA = Jet.BernAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "vaduz", Name = "Vaduz", Code = "VDZ", Style = new Workplace.AirStyle
            {
                Name = "VADUZ", Code = "VDZ", Floor = "#D8D4CA", Accent = "#002B7F", Accent2 = "#CE1126", Wall = "#F4F1E8",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "GATES", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCK", Exit = "AUSGANG",
                Coffee = "Kaffee Krone", Food = "Käsknöpfle", Bar = "Bar Rheinblick", Duty = "Stamps & Stones", Lounge = "Krone Lounge",
                OutsideA = Jet.VaduzAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "bratislava", Name = "Bratislava", Code = "BTS", Style = new Workplace.AirStyle
            {
                Name = "BRATISLAVA", Code = "BTS", Floor = "#D8D4CA", Accent = "#0B4EA2", Accent2 = "#EE1C25", Wall = "#F4F1E8",
                Departures = "ODLETY", Arrivals = "PRÍLETY", Gates = "BRÁNY", Security = "KONTROLA", Passport = "PASOVÁ KONTROLA", Baggage = "BATOŽINA", Exit = "VÝCHOD",
                Coffee = "Káva Tatran", Food = "Halušky", Bar = "Bar Dunaj", Duty = "Honey & Wine", Lounge = "Tatran Lounge",
                OutsideA = Jet.BratislavaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "ljubljana", Name = "Ljubljana", Code = "LJU", Style = new Workplace.AirStyle
            {
                Name = "LJUBLJANA", Code = "LJU", Floor = "#D8D4CA", Accent = "#2E7A3E", Accent2 = "#005CE5", Wall = "#F4F1E8",
                Departures = "ODHODI", Arrivals = "PRIHODI", Gates = "IZHODI", Security = "VARNOST", Passport = "POTNA KONTROLA", Baggage = "PRTLJAGA", Exit = "IZHOD",
                Coffee = "Kava Zmaj", Food = "Štruklji", Bar = "Bar Emona", Duty = "Honey & Potica", Lounge = "Zmaj Lounge",
                OutsideA = Jet.LjubljanaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "zagreb", Name = "Zagreb", Code = "ZAG", Style = new Workplace.AirStyle
            {
                Name = "ZAGREB", Code = "ZAG", Floor = "#D8D4CA", Accent = "#1F62A8", Accent2 = "#C8202A", Wall = "#F4F1E8",
                Departures = "ODLASCI", Arrivals = "DOLASCI", Gates = "IZLAZI", Security = "SIGURNOST", Passport = "PUTOVNICE", Baggage = "PRTLJAGA", Exit = "IZLAZ",
                Coffee = "Kava Grič", Food = "Štrukli & Co", Bar = "Bar Savica", Duty = "Licitar Gifts", Lounge = "Licitar Lounge",
                OutsideA = Jet.ZagrebAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "sarajevo", Name = "Sarajevo", Code = "SJJ", Style = new Workplace.AirStyle
            {
                Name = "SARAJEVO", Code = "SJJ", Floor = "#D8D4CA", Accent = "#1F3F8E", Accent2 = "#D9A82E", Wall = "#F4F1E8",
                Departures = "ODLASCI", Arrivals = "DOLASCI", Gates = "IZLAZI", Security = "SIGURNOST", Passport = "PASOŠKA KONTROLA", Baggage = "PRTLJAG", Exit = "IZLAZ",
                Coffee = "Kahva Sebilj", Food = "Ćevap Express", Bar = "Bar Miljacka", Duty = "Bakar & Lokum", Lounge = "Vučko Lounge",
                OutsideA = Jet.SarajevoAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "podgorica", Name = "Podgorica", Code = "TGD", Style = new Workplace.AirStyle
            {
                Name = "PODGORICA", Code = "TGD", Floor = "#D8D4CA", Accent = "#C8202A", Accent2 = "#D9A82E", Wall = "#F4F1E8",
                Departures = "ODLASCI", Arrivals = "DOLASCI", Gates = "IZLAZI", Security = "BEZBJEDNOST", Passport = "PASOŠKA KONTROLA", Baggage = "PRTLJAG", Exit = "IZLAZ",
                Coffee = "Kafa Orao", Food = "Pršut & Sir", Bar = "Bar Morača", Duty = "Vranac Cellar", Lounge = "Orao Lounge",
                OutsideA = Jet.PodgoricaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "tirana", Name = "Tirana", Code = "TIA", Style = new Workplace.AirStyle
            {
                Name = "TIRANA", Code = "TIA", Floor = "#D8D4CA", Accent = "#C8102E", Accent2 = "#22262A", Wall = "#F4F1E8",
                Departures = "NISJET", Arrivals = "MBËRRITJET", Gates = "PORTAT", Security = "SIGURIA", Passport = "PASAPORTAT", Baggage = "BAGAZHET", Exit = "DALJA",
                Coffee = "Kafe Shqiponja", Food = "Byrek Express", Bar = "Raki Bar", Duty = "Qilim & Mjaltë", Lounge = "Eagle Lounge",
                OutsideA = Jet.TiranaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "skopje", Name = "Skopje", Code = "SKP", Style = new Workplace.AirStyle
            {
                Name = "SKOPJE", Code = "SKP", Floor = "#D8D4CA", Accent = "#D8202A", Accent2 = "#E8B020", Wall = "#F4F1E8",
                Departures = "ЗАМИНУВАЊА", Arrivals = "ПРИСТИГНУВАЊА", Gates = "ИЗЛЕЗИ", Security = "БЕЗБЕДНОСТ", Passport = "ПАСОШКА КОНТРОЛА", Baggage = "БАГАЖ", Exit = "ИЗЛЕЗ",
                Coffee = "Kafe Sonce", Food = "Kebapi Express", Bar = "Bar Vardar", Duty = "Ajvar & Tikveš", Lounge = "Sonce Lounge",
                OutsideA = Jet.SkopjeAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "pristina", Name = "Pristina", Code = "PRN", Style = new Workplace.AirStyle
            {
                Name = "PRISTINA", Code = "PRN", Floor = "#D8D4CA", Accent = "#244AA5", Accent2 = "#D0A650", Wall = "#F4F1E8",
                Departures = "NISJET", Arrivals = "ARDHJET", Gates = "PORTAT", Security = "SIGURIA", Passport = "PASAPORTAT", Baggage = "BAGAZHET", Exit = "DALJA",
                Coffee = "Makiato Yjet", Food = "Flija Express", Bar = "Bar Dardania", Duty = "Peja & Prizren", Lounge = "Yjet Lounge",
                OutsideA = Jet.PristinaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "sofia", Name = "Sofia", Code = "SOF", Style = new Workplace.AirStyle
            {
                Name = "SOFIA", Code = "SOF", Floor = "#D8D4CA", Accent = "#00805E", Accent2 = "#D8486A", Wall = "#F4F1E8",
                Departures = "ЗАМИНАВАЩИ", Arrivals = "ПРИСТИГАЩИ", Gates = "ИЗХОДИ", Security = "СИГУРНОСТ", Passport = "ПАСПОРТЕН КОНТРОЛ", Baggage = "БАГАЖ", Exit = "ИЗХОД",
                Coffee = "Kafe Roza", Food = "Banitsa Express", Bar = "Bar Vitosha", Duty = "Rose Oil & Co", Lounge = "Roza Lounge",
                OutsideA = Jet.SofiaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "chisinau", Name = "Chișinău", Code = "RMO", Style = new Workplace.AirStyle
            {
                Name = "CHIȘINĂU", Code = "RMO", Floor = "#D8D4CA", Accent = "#0046AE", Accent2 = "#C89A1E", Wall = "#F4F1E8",
                Departures = "PLECĂRI", Arrivals = "SOSIRI", Gates = "PORȚI", Security = "SECURITATE", Passport = "PAȘAPOARTE", Baggage = "BAGAJE", Exit = "IEȘIRE",
                Coffee = "Cafeneaua Barza", Food = "Plăcinte Express", Bar = "Bar Codru", Duty = "Vin & Nuci", Lounge = "Barza Lounge",
                OutsideA = Jet.ChisinauAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "valletta", Name = "Valletta", Code = "MLA", Style = new Workplace.AirStyle
            {
                Name = "MALTA", Code = "MLA", Floor = "#D8D4CA", Accent = "#CF142B", Accent2 = "#D8B878", Wall = "#F4F1E8",
                Departures = "TLUQ", Arrivals = "WASLIET", Gates = "GATES", Security = "SIGURTÀ", Passport = "PASSAPORTI", Baggage = "BAGALJI", Exit = "ĦRUĠ",
                Coffee = "Kafè Falkun", Food = "Pastizzi Express", Bar = "Bar Luzzu", Duty = "Bajtra & Honey", Lounge = "Falkun Lounge",
                OutsideA = Jet.VallettaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "nicosia", Name = "Nicosia", Code = "NIC", Style = new Workplace.AirStyle
            {
                Name = "NICOSIA", Code = "NIC", Floor = "#D8D4CA", Accent = "#D57800", Accent2 = "#2E6E4E", Wall = "#F4F1E8",
                Departures = "ΑΝΑΧΩΡΗΣΕΙΣ", Arrivals = "ΑΦΙΞΕΙΣ", Gates = "ΠΥΛΕΣ", Security = "ΑΣΦΑΛΕΙΑ", Passport = "ΔΙΑΒΑΤΗΡΙΑ", Baggage = "ΑΠΟΣΚΕΥΕΣ", Exit = "ΕΞΟΔΟΣ",
                Coffee = "Kafe Mouflon", Food = "Halloumi Express", Bar = "Bar Afroditi", Duty = "Carob & Rose", Lounge = "Mouflon Lounge",
                OutsideA = Jet.NicosiaAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "andorra", Name = "Andorra la Vella", Code = "ALV", Style = new Workplace.AirStyle
            {
                Name = "ANDORRA", Code = "ALV", Floor = "#D8D4CA", Accent = "#1F3F9E", Accent2 = "#E8B820", Wall = "#F4F1E8",
                Departures = "SORTIDES", Arrivals = "ARRIBADES", Gates = "PORTES", Security = "SEGURETAT", Passport = "PASSAPORTS", Baggage = "EQUIPATGE", Exit = "SORTIDA",
                Coffee = "Cafè Isard", Food = "Trinxat Express", Bar = "Bar Neu", Duty = "Perfums Sense Taxes", Lounge = "Isard Lounge",
                OutsideA = Jet.AndorraAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "sanmarino", Name = "San Marino", Code = "SMR", Style = new Workplace.AirStyle
            {
                Name = "SAN MARINO", Code = "SMR", Floor = "#D8D4CA", Accent = "#3E96CC", Accent2 = "#D8B84E", Wall = "#F4F1E8",
                Departures = "PARTENZE", Arrivals = "ARRIVI", Gates = "USCITE", Security = "SICUREZZA", Passport = "PASSAPORTI", Baggage = "BAGAGLI", Exit = "USCITA",
                Coffee = "Caffè Tre Penne", Food = "Piadina Express", Bar = "Bar Titano", Duty = "Francobolli & Vino", Lounge = "Tre Penne Lounge",
                OutsideA = Jet.SanMarinoAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "minsk", Name = "Minsk", Code = "MSQ", Style = new Workplace.AirStyle
            {
                Name = "МІНСК", Code = "MSQ", Floor = "#D8D4CA", Accent = "#2E7E4E", Accent2 = "#C8322E", Wall = "#F4F1E8",
                Departures = "ВЫЛЕТ", Arrivals = "ПРЫЛЁТ", Gates = "ВЫХАДЫ", Security = "БЯСПЕКА", Passport = "ПАШПАРТНЫ КАНТРОЛЬ", Baggage = "БАГАЖ", Exit = "ВЫХАД",
                Coffee = "Kaviarnia Zubr", Food = "Draniki Express", Bar = "Bar Niamiha", Duty = "Linen & Honey", Lounge = "Zubr Lounge",
                OutsideA = Jet.MinskAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "moscow", Name = "Moscow", Code = "SVO", Style = new Workplace.AirStyle
            {
                Name = "МОСКВА", Code = "SVO", Floor = "#D8D4CA", Accent = "#B4202A", Accent2 = "#D9A82E", Wall = "#F4F1E8",
                Departures = "ВЫЛЕТ", Arrivals = "ПРИЛЁТ", Gates = "ВЫХОДЫ", Security = "БЕЗОПАСНОСТЬ", Passport = "ПАСПОРТНЫЙ КОНТРОЛЬ", Baggage = "БАГАЖ", Exit = "ВЫХОД",
                Coffee = "Kofeynya Zhar-Ptitsa", Food = "Bliny Express", Bar = "Bar Sputnik", Duty = "Matryoshka & Mёd", Lounge = "Zhar-Ptitsa Lounge",
                OutsideA = Jet.MoscowAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "kyiv", Name = "Kyiv", Code = "KBP", Style = new Workplace.AirStyle
            {
                Name = "КИЇВ", Code = "KBP", Floor = "#D8D4CA", Accent = "#1F5EB4", Accent2 = "#E8B820", Wall = "#F4F1E8",
                Departures = "ВИЛІТ", Arrivals = "ПРИЛІТ", Gates = "ВИХОДИ", Security = "БЕЗПЕКА", Passport = "ПАСПОРТНИЙ КОНТРОЛЬ", Baggage = "БАГАЖ", Exit = "ВИХІД",
                Coffee = "Kav'yarnia Leleka", Food = "Varenyky Express", Bar = "Bar Dnipro", Duty = "Honey & Sunflower", Lounge = "Leleka Lounge",
                OutsideA = Jet.KyivAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "rio", Name = "Rio de Janeiro", Code = "GIG", Style = new Workplace.AirStyle
            {
                Name = "GALEÃO", Code = "GIG", Floor = "#D8D4CA", Accent = "#009C3B", Accent2 = "#F2B81E", Wall = "#F4F1E8",
                Departures = "PARTIDAS", Arrivals = "CHEGADAS", Gates = "PORTÕES", Security = "SEGURANÇA", Passport = "CONTROLE DE PASSAPORTES", Baggage = "BAGAGEM", Exit = "SAÍDA",
                Coffee = "Café Tucano", Food = "Pão de Queijo da Vó", Bar = "Bar Garota", Duty = "Havaianas & Cangas", Lounge = "Sala VIP Tucano",
                OutsideA = Jet.RioAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "vegas", Name = "Las Vegas", Code = "LAS", Style = new Workplace.AirStyle
            {
                Name = "LAS VEGAS", Code = "LAS", Floor = "#D8D4CA", Accent = "#8E2E9A", Accent2 = "#F2B81E", Wall = "#F4F1E8",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORT CONTROL", Baggage = "BAGGAGE CLAIM", Exit = "EXIT",
                Coffee = "Last Call Coffee", Food = "Double Down Burgers", Bar = "The Lucky Gate Bar", Duty = "Dice & Snow Globes", Lounge = "High Roller Lounge",
                OutsideA = Jet.VegasAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "cancun", Name = "Cancún", Code = "CUN", Style = new Workplace.AirStyle
            {
                Name = "CANCÚN", Code = "CUN", Floor = "#D8D4CA", Accent = "#D0287A", Accent2 = "#22BCC4", Wall = "#F4F1E8",
                Departures = "SALIDAS", Arrivals = "LLEGADAS", Gates = "PUERTAS", Security = "SEGURIDAD", Passport = "PASAPORTES", Baggage = "EQUIPAJE", Exit = "SALIDA",
                Coffee = "Café de Olla", Food = "Tortas del Vuelo", Bar = "La Última Margarita", Duty = "Vainilla y Plata", Lounge = "Sala Caribe",
                OutsideA = Jet.CancunAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "bangkok", Name = "Bangkok", Code = "BKK", Style = new Workplace.AirStyle
            {
                Name = "BANGKOK", Code = "BKK", Floor = "#D8D4CA", Accent = "#6A2E8E", Accent2 = "#F2C230", Wall = "#F4F1E8",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORTS", Baggage = "BAGGAGE", Exit = "WAY OUT",
                Coffee = "Cha Yen", Food = "Noodles at Gate 9", Bar = "The Last Mai Tai", Duty = "Silk & Orchids", Lounge = "The Lotus Lounge",
                OutsideA = Jet.BangkokAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "sydney", Name = "Sydney", Code = "SYD", Style = new Workplace.AirStyle
            {
                Name = "SYDNEY", Code = "SYD", Floor = "#D8D4CA", Accent = "#C8322E", Accent2 = "#F2C230", Wall = "#F4F1E8",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORTS", Baggage = "BAGGAGE", Exit = "WAY OUT",
                Coffee = "Flat White Flight", Food = "The Pie Gate", Bar = "The Long Haul", Duty = "Boomerang (Returns Accepted)", Lounge = "The Joey Lounge",
                OutsideA = Jet.SydneyAir, OutsideB = Jet.Lastun,
            } },
            new Port { Land = "dubai", Name = "Dubai International", Code = "DXB", Style = new Workplace.AirStyle
            {
                Name = "DUBAI INTERNATIONAL", Code = "DXB", Floor = "#E4DCCB", Accent = "#C8A24A", Accent2 = "#8E1F2A", Wall = "#F6F1E6",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORT CONTROL", Baggage = "BAGGAGE CLAIM", Exit = "EXIT",
                Coffee = "Karak & Co", Food = "Saffron Kitchen", Bar = "The Oasis", Duty = "Gold & Oud", Lounge = "Falcon Lounge",
                OutsideA = Jet.Falcon, OutsideB = Jet.Gotham,
            } },
            new Port { Land = "newyork", Name = "New York JFK", Code = "JFK", Style = new Workplace.AirStyle
            {
                Name = "JOHN F. KENNEDY", Code = "JFK", Floor = "#C9C6BE", Accent = "#F2B21E", Accent2 = "#1C2A44", Wall = "#F2F1EC",
                Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORT CONTROL", Baggage = "BAGGAGE CLAIM", Exit = "EXIT",
                Coffee = "Regular Joe", Food = "Slice & Bagel", Bar = "Last Call", Duty = "Duty Free", Lounge = "Skyline Lounge",
                OutsideA = Jet.Gotham, OutsideB = Jet.MapleAir,
            } },
            new Port { Land = "krakow", Name = "Kraków Balice Airport", Code = "KRK", Style = new Workplace.AirStyle
            {
                Name = "KRAKÓW BALICE", Code = "KRK", Floor = "#B0A898", Accent = "#1F4E9E", Accent2 = "#C9A24A", Wall = "#F2EEE4",
                Departures = "ODLOTY", Arrivals = "PRZYLOTY", Gates = "GATES", Security = "KONTROLA", Passport = "PASZPORTY", Baggage = "BAGAŻ", Exit = "WYJŚCIE",
                Coffee = "Kawa Hejnał", Food = "Obwarzanki & Żurek", Bar = "Smok Bar", Duty = "Sól & Bursztyn", Lounge = "Wawel Lounge",
                OutsideA = Jet.Bocian, OutsideB = Jet.Paprika,
            } },
            new Port { Land = "warsaw", Name = "Warsaw Chopin Airport", Code = "WAW", Style = new Workplace.AirStyle
            {
                Name = "LOTNISKO CHOPINA", Code = "WAW", Floor = "#A8A49C", Accent = "#C8102E", Accent2 = "#1F2F4E", Wall = "#F0F0EC",
                Departures = "ODLOTY", Arrivals = "PRZYLOTY", Gates = "GATES", Security = "KONTROLA", Passport = "PASZPORTY", Baggage = "BAGAŻ", Exit = "WYJŚCIE",
                Coffee = "Kawa Nokturn", Food = "Pierogi & Żurek", Bar = "Żubr Bar", Duty = "Bursztyn & Wódka", Lounge = "Mazurek Lounge",
                OutsideA = Jet.Bocian, OutsideB = Jet.Paprika,
            } },
            new Port { Land = "budapest", Name = "Budapest Airport", Code = "BUD", Style = new Workplace.AirStyle
            {
                Name = "BUDAPEST REPÜLŐTÉR", Code = "BUD", Floor = "#B0A898", Accent = "#CE2939", Accent2 = "#477050", Wall = "#F2EDE2",
                Departures = "INDULÁS", Arrivals = "ÉRKEZÉS", Gates = "GATES", Security = "BIZTONSÁG", Passport = "ÚTLEVÉL", Baggage = "POGGYÁSZ", Exit = "KIJÁRAT",
                Coffee = "Duna Kávé", Food = "Lángos & Gulyás", Bar = "Fröccs Bár", Duty = "Paprika & Tokaji", Lounge = "Lánchíd Lounge",
                OutsideA = Jet.Paprika, OutsideB = Jet.Walzer,
            } },
            new Port { Land = "vienna", Name = "Vienna Airport", Code = "VIE", Style = new Workplace.AirStyle
            {
                Name = "FLUGHAFEN WIEN", Code = "VIE", Floor = "#8E8A84", Accent = "#C8102E", Accent2 = "#D9AE4E", Wall = "#F2EFE6",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "GATES", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCK", Exit = "AUSGANG",
                Coffee = "Café Melange", Food = "Schnitzel & Co", Bar = "Bar Dreivierteltakt", Duty = "Torten & Kristall", Lounge = "Lipizzaner Lounge",
                OutsideA = Jet.Walzer, OutsideB = Jet.Adler,
            } },
            new Port { Land = "munich", Name = "Munich Airport", Code = "MUC", Style = new Workplace.AirStyle
            {
                Name = "FLUGHAFEN MÜNCHEN", Code = "MUC", Floor = "#C2BEB6", Accent = "#1F6EB4", Accent2 = "#E8B93A", Wall = "#EDE8DE",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "FLUGSTEIGE", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCKAUSGABE", Exit = "AUSGANG",
                Coffee = "Kaffeehaus Isar", Food = "Leberkas Sepp", Bar = "Bar Föhn", Duty = "Duty Free", Lounge = "Alpen Lounge",
                OutsideA = Jet.Adler, OutsideB = Jet.Hexagone,
            } },
            new Port { Land = "hamburg", Name = "Hamburg Airport", Code = "HAM", Style = new Workplace.AirStyle
            {
                Name = "HAMBURG FUHLSBÜTTEL", Code = "HAM", Floor = "#C2BEB6", Accent = "#1F3F6E", Accent2 = "#E8B93A", Wall = "#EDE8DE",
                Departures = "ABFLUG", Arrivals = "ANKUNFT", Gates = "FLUGSTEIGE", Security = "SICHERHEIT", Passport = "PASSKONTROLLE", Baggage = "GEPÄCKAUSGABE", Exit = "AUSGANG",
                Coffee = "Rösterei Speicher", Food = "Fisch & Co", Bar = "Bar Steuerbord", Duty = "Duty Free", Lounge = "Alster Lounge",
                OutsideA = Jet.Adler, OutsideB = Jet.Hexagone,
            } },
        };

        public static Nation Of(string id) => All.Find(n => n.Id == id);
        /// The country a land lies in, null for home and the West.
        public static Nation In(string land) => Of(Id(land));
        /// Its id: "" for home, "west" for the coast.
        public static string Id(string land)
        {
            if (string.IsNullOrEmpty(land)) return ""; if (Of(land) != null) return land;
            var p = EuroNet.On(land); return p == null ? land : p.Country.ToLowerInvariant();
        }

        public static Port PortOf(string land) => Ports.Find(p => p.Land == land);

        /// The land you fly to for this one: its own airport, or its country's.
        public static string Hub(string land) => string.IsNullOrEmpty(land) || PortOf(land) != null ? land ?? "" : In(land)?.Air ?? land;

        /// Where you can fly to from here: home and every airport abroad.
        public static List<string> FlightsFrom(string here) { var l = new List<string>(); if (here != "") l.Add(""); foreach (var p in Ports) if (p.Land != here) l.Add(p.Land); return l; }

        // ---------- How far ----------

        /// Maple City lies about where Denver does.
        static Vector2 LonLat(string land) { var p = EuroNet.On(land); return p == null ? new Vector2(-105, 39.7f) : p.LonLat; }

        /// Kilometers between two lands, straight over the ground.
        public static float Km(string a, string b)
        {
            Vector3 On(string l) { var q = LonLat(l) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(q.y) * Mathf.Cos(q.x), Mathf.Sin(q.y), Mathf.Cos(q.y) * Mathf.Sin(q.x)); }
            return 6371 * Vector3.Angle(On(a), On(b)) * Mathf.Deg2Rad;
        }

        // ---------- Flags ----------

        /// The color of a country's flag at a spot, x and y from 0 to 1 from its top left corner. False if it isn't one of these.
        public static System.Func<float, float, Color32> Flag(string nation)
        {
            var n = Of(nation); if (n == null) return null;
            string kind = n.Flag.Substring(0, 1); var c = new List<Color32>(); foreach (var hex in n.Flag.Substring(2).Split(',')) c.Add(Shapes.Hex(hex));
            switch (kind)
            {
                case "v": return (x, y) => c[Mathf.Min(c.Count - 1, (int)(x * c.Count))];
                case "h": return (x, y) => c[Mathf.Min(c.Count - 1, (int)(y * c.Count))];
                case "t": return (x, y) => x * 1.5f < 0.75f - Mathf.Abs(y - 0.5f) * 1.5f ? c[2] : y < 0.5f ? c[0] : c[1];      // a wedge at the pole, two bands
                case "g": return (x, y) => { int band = (int)(y * 9); if (x < 0.37f && y < 5 / 9f) { float u = Mathf.Abs(x - 0.185f) * 1.5f, v = Mathf.Abs(y - 0.278f); return u < 0.056f || v < 0.056f ? c[1] : c[0]; } return band % 2 == 0 ? c[0] : c[1]; };      // nine stripes and a cross in the corner
                case "c": return (x, y) =>          // a crescent and a star beside it
                {
                    float u = (x - 0.36f) * 1.5f, v = y - 0.5f, w = u - 0.0625f; if (u * u + v * v < 0.0625f && w * w + v * v > 0.04f) return c[1];
                    float p = (x - 0.565f) * 1.5f, r = Mathf.Sqrt(p * p + v * v), t = Mathf.Repeat(Mathf.Atan2(v, -p) * Mathf.Rad2Deg, 72); t = Mathf.Min(t, 72 - t); return r < 0.125f * 0.309f / Mathf.Cos((72 - t - 0) * Mathf.Deg2Rad) || r < 0.045f ? c[1] : c[0];
                };
                case "b": return (x, y) =>          // a yellow diamond, a blue sky in it and a white band
                {
                    float u = (x - 0.5f) * 1.5f, v = y - 0.5f; if (u * u + v * v < 0.06f) { float p = u + 0.1f, q = v - 0.42f, r = Mathf.Sqrt(p * p + q * q); return r > 0.4f && r < 0.45f ? new Color32(255, 255, 255, 255) : c[2]; } return Mathf.Abs(u) / 0.63f + Mathf.Abs(v) / 0.41f < 1 ? c[1] : c[0];
                };
                case "o": return (x, y) => { float u = (x - 0.5f) * 1.5f, v = y - 0.5f; return u * u + v * v < 0.09f ? c[1] : c[0]; };
                case "p": return (x, y) => { float u = Mathf.Abs(x - 0.5f) * 1.5f, v = Mathf.Abs(y - 0.5f); return u < 0.1f && v < 0.32f || v < 0.1f && u < 0.32f ? c[1] : c[0]; };      // a plain cross that touches no edge
                case "u": return (x, y) =>          // two crosses over each other: straight in the middle, slanted behind it
                {
                    float u = (x - 0.5f) * 1.5f, v = y - 0.5f, up = Mathf.Min(Mathf.Abs(u), Mathf.Abs(v)); if (up < 0.1f) return c[2]; if (up < 0.165f) return c[1];
                    float a = v * 0.832f - u * 0.555f, b = v * 0.832f + u * 0.555f; if (Mathf.Min(Mathf.Abs(a), Mathf.Abs(b)) > 0.1f) return c[0];
                    bool left = u < 0; return a * (left ? 1 : -1) > 0 && Mathf.Abs(a) < 0.066f || b * (left ? 1 : -1) > 0 && Mathf.Abs(b) < 0.066f ? c[2] : c[1];
                };
                case "a": return (x, y) =>          // the two crosses small in the corner, a big star under them, five more in the fly
                {
                    if (x < 0.5f && y < 0.5f)
                    {
                        float u = (x * 2 - 0.5f) * 1.5f, v = y * 2 - 0.5f, up = Mathf.Min(Mathf.Abs(u), Mathf.Abs(v)); if (up < 0.1f) return c[2]; if (up < 0.165f) return c[1];
                        float a = v * 0.832f - u * 0.555f, b = v * 0.832f + u * 0.555f, d = Mathf.Min(Mathf.Abs(a), Mathf.Abs(b)); return d > 0.1f ? c[0] : d < 0.04f ? c[2] : c[1];
                    }
                    bool Star(float sx, float sy, float r) { float p = (x - sx) * 1.5f, q = y - sy, o = Mathf.Sqrt(p * p + q * q); if (o > r) return false; const float w = 360 / 7f; float t = Mathf.Repeat(Mathf.Atan2(p, -q) * Mathf.Rad2Deg, w); t = Mathf.Min(t, w - t) / (w / 2); return o < Mathf.Lerp(r, r * 0.45f, t); }
                    return Star(0.25f, 0.75f, 0.15f) || Star(0.75f, 0.833f, 0.075f) || Star(0.625f, 0.45f, 0.075f) || Star(0.75f, 0.167f, 0.075f) || Star(0.861f, 0.36f, 0.075f) || Star(0.8f, 0.55f, 0.045f) ? c[1] : c[0];
                };
                default: return (x, y) =>          // the Nordic cross; a third color runs down its middle
                {
                    float d = Mathf.Min(Mathf.Abs(x - 0.36f) * 1.5f, Mathf.Abs(y - 0.5f));
                    return c.Count > 2 && d < 0.055f ? c[2] : d < 0.105f ? c[1] : c[0];
                };
            }
        }
    }
}
