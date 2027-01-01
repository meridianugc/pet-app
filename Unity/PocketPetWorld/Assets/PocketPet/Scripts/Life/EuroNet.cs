using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Europe's railways: which cities have trains, where they lie on the map, and which run straight through to
    /// which, with the real time, the fare and what you see out of the window on the way (EuroCross.cs). A pair that
    /// shares one country's line (Rome and Venice) runs on real rails from one station to the other; every other
    /// train goes dark in a tunnel, crosses the country outside and comes up at the other end.
    public static class EuroNet
    {
        /// City: its name on boards and tickets. Land: where it's built. Map: kilometers east and north of Rome.
        public class Place { public string City, Station, Sign, Land, Country; public Vector2 Map, LonLat; }
        public class Hop { public string A, B; public float Minutes; public int Fare; public string[] Looks; }

        public static readonly List<Place> Places = new List<Place>();
        static readonly List<Hop> hops = new List<Hop>();
        public static IReadOnlyList<Hop> Runs => hops;

        static void City(string city, string station, string sign, string land, string country, float lon, float lat)
            => Places.Add(new Place { City = city, Station = station, Sign = sign, Land = land, Country = country, LonLat = new Vector2(lon, lat), Map = new Vector2((lon - 12.5f) * 80.5f, (lat - 41.9f) * 111.2f) });
        static void Run(string a, string b, float minutes, int fare, params string[] looks) => hops.Add(new Hop { A = a, B = b, Minutes = minutes, Fare = fare, Looks = looks });

        static EuroNet()
        {
            City("Rome", "Roma Termini", "ROMA TERMINI", "italy", "Italy", 12.50f, 41.90f);
            City("Venice", "Venezia Santa Lucia", "VENEZIA S. LUCIA", "italy", "Italy", 12.32f, 45.44f);
            City("Florence", "Firenze Santa Maria Novella", "FIRENZE S.M.N.", "florence", "Italy", 11.25f, 43.78f);
            City("Milan", "Milano Centrale", "MILANO CENTRALE", "milan", "Italy", 9.20f, 45.48f);
            City("Naples", "Napoli Centrale", "NAPOLI CENTRALE", "naples", "Italy", 14.27f, 40.85f);
            City("Pompeii", "Pompei Scavi", "POMPEI SCAVI", "vesuvius", "Italy", 14.50f, 40.75f);
            City("Modena", "Modena", "MODENA", "modena", "Italy", 10.93f, 44.65f);
            City("Stockholm", "Stockholm Centralen", "STOCKHOLM C", "sweden", "Sweden", 18.06f, 59.33f);
            City("Gothenburg", "Göteborg Central", "GÖTEBORG C", "gothenburg", "Sweden", 11.97f, 57.71f);
            City("Malmö", "Malmö Central", "MALMÖ C", "malmo", "Sweden", 13.00f, 55.61f);
            City("Copenhagen", "København H", "KØBENHAVN H", "copenhagen", "Denmark", 12.57f, 55.67f);
            City("Kiruna", "Kiruna station", "KIRUNA", "norrland", "Sweden", 20.23f, 67.86f);
            City("Paris", "Paris Gare de Lyon", "PARIS", "paris", "France", 2.35f, 48.86f);
            City("Nice", "Nice-Ville", "NICE VILLE", "riviera", "France", 7.26f, 43.70f);
            City("Chamonix", "Chamonix-Mont-Blanc", "CHAMONIX", "chamonix", "France", 6.87f, 45.92f);
            City("London", "London St Pancras", "ST PANCRAS", "london", "UK", -0.13f, 51.51f);
            City("Edinburgh", "Edinburgh Waverley", "EDINBURGH", "edinburgh", "UK", -3.19f, 55.95f);
            City("Inverness", "Inverness", "INVERNESS", "inverness", "UK", -4.22f, 57.48f);
            City("Dublin", "Dublin Connolly", "DUBLIN", "dublin", "Ireland", -6.25f, 53.35f);
            City("Tokyo", "東京 Tokyo Station", "東京 TOKYO", "tokyo", "Japan", 139.77f, 35.68f);
            City("Hakone", "小田原 Odawara", "小田原 ODAWARA", "hakone", "Japan", 139.16f, 35.26f);
            City("Amsterdam", "Amsterdam Centraal", "AMSTERDAM C", "amsterdam", "Netherlands", 4.90f, 52.37f);
            City("Brussels", "Bruxelles-Midi", "BRUXELLES MIDI", "brussels", "Belgium", 4.35f, 50.85f);
            City("Bruges", "Brugge", "BRUGGE", "bruges", "Belgium", 3.22f, 51.21f);
            City("Antwerp", "Antwerpen-Centraal", "ANTWERPEN C", "antwerp", "Belgium", 4.42f, 51.22f);
            City("Munich", "München Hauptbahnhof", "MÜNCHEN HBF", "munich", "Germany", 11.56f, 48.14f);
            City("Garmisch", "Garmisch-Partenkirchen", "GARMISCH", "garmisch", "Germany", 11.10f, 47.49f);
            City("Hamburg", "Hamburg Hauptbahnhof", "HAMBURG HBF", "hamburg", "Germany", 10.01f, 53.55f);
            City("Berlin", "Berlin Hauptbahnhof", "BERLIN HBF", "berlin", "Germany", 13.37f, 52.52f);
            City("Zermatt", "Zermatt", "ZERMATT", "zermatt", "Switzerland", 7.75f, 46.02f);
            City("Zurich", "Zürich Hauptbahnhof", "ZÜRICH HB", "zurich", "Switzerland", 8.54f, 47.38f);
            City("Vienna", "Wien Hauptbahnhof", "WIEN HBF", "vienna", "Austria", 16.37f, 48.21f);
            City("Salzburg", "Salzburg Hauptbahnhof", "SALZBURG HBF", "salzburg", "Austria", 13.05f, 47.80f);
            City("Prague", "Praha hlavní nádraží", "PRAHA HL. N.", "prague", "Czechia", 14.42f, 50.08f);
            City("Budapest", "Budapest-Keleti", "BUDAPEST KELETI", "budapest", "Hungary", 19.04f, 47.50f);
            City("Warsaw", "Warszawa Centralna", "WARSZAWA CENTRALNA", "warsaw", "Poland", 21.00f, 52.23f);
            City("Krakow", "Kraków Główny", "KRAKÓW GŁÓWNY", "krakow", "Poland", 19.95f, 50.07f);
            City("Barcelona", "Barcelona Sants", "BARCELONA SANTS", "barcelona", "Spain", 2.17f, 41.38f);
            City("Madrid", "Madrid Chamartín", "MADRID CHAMARTÍN", "madrid", "Spain", -3.70f, 40.42f); City("Seville", "Sevilla Santa Justa", "SEVILLA SANTA JUSTA", "seville", "Spain", -5.98f, 37.39f); City("Ibiza", "Ibiza", "IBIZA", "ibiza", "Spain", 1.43f, 38.91f);
            City("Lisbon", "Lisboa Santa Apolónia", "LISBOA SANTA APOLÓNIA", "lisbon", "Portugal", -9.14f, 38.72f);
            City("Porto", "Porto São Bento", "PORTO SÃO BENTO", "porto", "Portugal", -8.61f, 41.15f);
            City("Oslo", "Oslo Sentralstasjon", "OSLO S", "oslo", "Norway", 10.75f, 59.91f);
            City("Bergen", "Bergen stasjon", "BERGEN", "bergen", "Norway", 5.33f, 60.39f);
            City("Helsinki", "Helsingin päärautatieasema", "HELSINKI", "helsinki", "Finland", 24.94f, 60.17f);
            City("Reykjavik", "Reykjavík", "REYKJAVÍK", "reykjavik", "Iceland", -21.94f, 64.15f);      // no trains in the whole country: by air
            City("Athens", "Athens Larissa", "ΑΘΗΝΑ", "athens", "Greece", 23.72f, 37.98f);
            City("Santorini", "Santorini", "ΣΑΝΤΟΡΙΝΗ", "santorini", "Greece", 25.43f, 36.42f);      // by air, or by sea from Piraeus
            City("Dubrovnik", "Dubrovnik", "DUBROVNIK", "dubrovnik", "Croatia", 18.09f, 42.65f);      // the railway was closed in 1976: by air
            City("Belgrade", "Belgrade Centar", "BELGRADE CENTAR", "belgrade", "Serbia", 20.46f, 44.80f);
            City("Bucharest", "București Nord", "BUCUREȘTI NORD", "bucharest", "Romania", 26.10f, 44.43f);
            City("Istanbul", "Halkalı", "HALKALI GARI", "istanbul", "Turkey", 28.98f, 41.01f);
            City("Tallinn", "Tallinn Balti jaam", "BALTI JAAM", "tallinn", "Estonia", 24.75f, 59.44f);
            City("Riga", "Rīgas Centrālā stacija", "RĪGA PASAŽIERU", "riga", "Latvia", 24.11f, 56.95f);
            City("Vilnius", "Vilniaus geležinkelio stotis", "VILNIUS", "vilnius", "Lithuania", 25.28f, 54.69f);
            City("Luxembourg", "Lëtzebuerg Gare", "LËTZEBUERG", "luxembourg", "Luxembourg", 6.13f, 49.61f);
            City("Bern", "Bern Hauptbahnhof", "BERN", "bern", "Switzerland", 7.44f, 46.95f);
            City("Vaduz", "Bahnhof Schaan-Vaduz", "SCHAAN-VADUZ", "vaduz", "Liechtenstein", 9.52f, 47.14f);
            City("Bratislava", "Bratislava hlavná stanica", "BRATISLAVA HL. ST.", "bratislava", "Slovakia", 17.11f, 48.15f);
            City("Ljubljana", "Železniška postaja Ljubljana", "LJUBLJANA", "ljubljana", "Slovenia", 14.51f, 46.05f);
            City("Zagreb", "Zagreb Glavni kolodvor", "ZAGREB GL. KOL.", "zagreb", "Croatia", 15.98f, 45.81f);
            City("Sarajevo", "Željeznička stanica Sarajevo", "SARAJEVO", "sarajevo", "Bosnia", 18.41f, 43.86f);
            City("Podgorica", "Željeznička stanica Podgorica", "PODGORICA", "podgorica", "Montenegro", 19.26f, 42.44f);
            City("Tirana", "Stacioni i Trenit Tiranë", "TIRANË", "tirana", "Albania", 19.82f, 41.33f);
            City("Skopje", "Železnička stanica Skopje", "SKOPJE", "skopje", "North Macedonia", 21.43f, 42.0f);
            City("Pristina", "Stacioni i Trenit Prishtinë", "PRISHTINË", "pristina", "Kosovo", 21.16f, 42.66f);
            City("Sofia", "Tsentralna gara Sofia", "СОФИЯ", "sofia", "Bulgaria", 23.32f, 42.7f);
            City("Chișinău", "Gara Chișinău", "CHIȘINĂU", "chisinau", "Moldova", 28.83f, 47.02f);
            City("Valletta", "Valletta", "VALLETTA", "valletta", "Malta", 14.51f, 35.9f);
            City("Nicosia", "Nicosia", "ΛΕΥΚΩΣΙΑ", "nicosia", "Cyprus", 33.37f, 35.17f);
            City("Andorra la Vella", "Andorra la Vella", "ANDORRA", "andorra", "Andorra", 1.52f, 42.51f);
            City("San Marino", "San Marino", "SAN MARINO", "sanmarino", "San Marino", 12.45f, 43.94f);
            City("Minsk", "Minsk-Pasažyrski", "МІНСК", "minsk", "Belarus", 27.56f, 53.9f);
            City("Moscow", "Belorussky vokzal", "МОСКВА", "moscow", "Russia", 37.62f, 55.75f);
            City("Kyiv", "Kyiv-Pasazhyrskyi", "КИЇВ", "kyiv", "Ukraine", 30.52f, 50.45f);
            City("Rio de Janeiro", "Rio de Janeiro", "RIO DE JANEIRO", "rio", "Brazil", -43.19f, -22.91f);
            City("Las Vegas", "Las Vegas", "LAS VEGAS", "vegas", "USA", -115.14f, 36.17f);
            City("Cancún", "Cancún", "CANCÚN", "cancun", "Mexico", -86.85f, 21.16f);
            City("Bangkok", "Bangkok", "BANGKOK", "bangkok", "Thailand", 100.5f, 13.75f);
            City("Sydney", "Sydney", "SYDNEY", "sydney", "Australia", 151.2f, -33.9f);
            City("Dubai", "Dubai", "DUBAI", "dubai", "Emirates", 55.27f, 25.2f);
            City("New York", "New York", "NEW YORK", "newyork", "USA", -73.98f, 40.75f);      // no trains to anywhere else: the rides are all underneath
            // The looks are named from A to B.
            Run("Rome", "Venice", 192, 54, "hills", "plain");
            Run("Rome", "Florence", 76, 39, "hills");
            Run("Rome", "Milan", 172, 64, "hills", "plain");
            Run("Rome", "Naples", 70, 36, "hills", "coast");
            Run("Florence", "Milan", 100, 42, "peaks", "plain");
            Run("Florence", "Venice", 125, 44, "peaks", "plain");
            Run("Milan", "Modena", 105, 24, "plain");
            Run("Florence", "Modena", 75, 21, "peaks", "hills");
            Run("Naples", "Pompeii", 36, 4, "coast");      // the little gray train round the mountain
            Run("Florence", "Naples", 177, 58, "hills", "coast");
            Run("Milan", "Venice", 138, 39, "plain");
            Run("Milan", "Naples", 270, 79, "plain", "hills", "coast");
            Run("Venice", "Naples", 315, 82, "plain", "hills", "coast");
            Run("Stockholm", "Gothenburg", 181, 52, "woods", "plain");
            Run("Stockholm", "Malmö", 268, 64, "woods", "plain");
            Run("Stockholm", "Copenhagen", 315, 78, "woods", "plain", "sound");
            Run("Gothenburg", "Oslo", 215, 38, "coast", "woods", "woods");         // about 3 h 35 along the coast and through the forest
            Run("Stockholm", "Oslo", 330, 58, "woods", "plain", "woods");          // about 5 h 30, lakes the whole way
            Run("Oslo", "Bergen", 400, 42, "woods", "peaks", "peaks");           // about 6 h 40 over the roof of Norway, snow in June
            Run("Gothenburg", "Malmö", 150, 34, "coast", "plain");
            Run("Gothenburg", "Copenhagen", 210, 42, "coast", "sound");
            Run("Malmö", "Copenhagen", 38, 14, "sound");
            Run("Paris", "Milan", 420, 45, "plain", "peaks", "plain");      // seat61.com: about 7 h over the Alps
            Run("Paris", "Nice", 340, 62, "plain", "hills", "coast");       // seat61.com: 5 h 40
            Run("Paris", "Chamonix", 332, 88, "plain", "peaks");            // raileurope.com: 5 h 32 with a change
            Run("Nice", "Chamonix", 520, 74, "coast", "hills", "peaks");
            Run("Nice", "Milan", 290, 38, "coast", "hills", "plain");
            Run("Paris", "Barcelona", 410, 92, "plain", "hills", "coast");       // sncf-connect.com: about 6 h 50 straight through
            Run("Barcelona", "Madrid", 150, 64, "hills", "plain", "hills");       // about 2 h 30 on the fast line
            Run("Madrid", "Seville", 150, 64, "plain", "hills", "plain");           // about 2 h 30, the first fast line in Spain
            Run("Madrid", "Lisbon", 500, 88, "plain", "hills", "coast");           // two changes and most of a day, along the border hills
            Run("Lisbon", "Porto", 180, 34, "coast", "plain", "hills");            // the Alfa Pendular, and the last bridge is the best part
            Run("London", "Paris", 135, 78, "hills", "undersea", "plain", "plain");       // 2 h 15, a good 20 minutes of it under the sea
            Run("London", "Edinburgh", 260, 72, "plain", "hills", "coast");     // seat61.com: about 4 h 20 up the east coast
            Run("London", "Inverness", 485, 96, "plain", "hills", "peaks");     // the long way up
            Run("Edinburgh", "Inverness", 212, 34, "hills", "peaks");           // lner.co.uk: 3 h 32
            Run("Tokyo", "Hakone", 35, 24, "plain", "coast");           // the bullet train to Odawara
            Run("London", "Dublin", 480, 58, "plain", "peaks", "ferry");        // train to Holyhead, then the boat
            Run("Paris", "Amsterdam", 205, 74, "plain", "plain", "polder");    // eurostar.com: about 3 h 20
            Run("London", "Amsterdam", 247, 86, "hills", "undersea", "plain", "polder");
            Run("Paris", "Brussels", 85, 58, "plain", "plain");
            Run("London", "Brussels", 120, 74, "hills", "undersea", "plain");
            Run("Brussels", "Amsterdam", 113, 44, "plain", "polder");
            Run("Brussels", "Bruges", 60, 17, "plain", "polder");
            Run("Brussels", "Antwerp", 45, 10, "plain");
            Run("Bruges", "Antwerp", 85, 18, "polder", "plain");
            Run("Antwerp", "Amsterdam", 72, 38, "plain", "polder");
            Run("Paris", "Berlin", 480, 92, "plain", "plain", "woods");       // the straight-through fast train, about 8 h
            Run("Amsterdam", "Berlin", 355, 58, "polder", "plain", "woods");
            Run("Brussels", "Berlin", 405, 74, "plain", "hills", "woods");
            Run("Berlin", "Munich", 230, 84, "plain", "woods", "hills");
            Run("Hamburg", "Munich", 340, 88, "plain", "hills", "woods");
            Run("Paris", "Munich", 345, 86, "plain", "hills", "plain");
            Run("Munich", "Venice", 400, 72, "peaks", "tunnel", "peaks");
            Run("Munich", "Garmisch", 82, 26, "plain", "hills", "peaks");      // the red regional train up the Loisach
            Run("Paris", "Zurich", 244, 82, "plain", "plain", "hills");          // 4 h 04 through Basel
            Run("Zurich", "Milan", 200, 74, "peaks", "tunnel", "plain");         // under the Gotthard, the longest railway tunnel there is
            Run("Zurich", "Zermatt", 195, 88, "hills", "peaks", "peaks");        // the slow one with the glass roof
            Run("Zermatt", "Milan", 200, 72, "peaks", "tunnel", "plain");        // through the Simplon
            Run("Chamonix", "Zermatt", 205, 58, "peaks", "hills", "peaks");      // two valleys and a change in Martigny
            Run("Munich", "Vienna", 240, 78, "plain", "hills", "hills");       // through Salzburg, past the lakes
            Run("Munich", "Salzburg", 98, 38, "plain", "hills", "peaks");     // along the edge of the Alps
            Run("Vienna", "Salzburg", 145, 54, "hills", "plain", "hills");    // the fast one, 2 h 25
            Run("Zurich", "Salzburg", 325, 78, "hills", "tunnel", "peaks");   // over the Arlberg and through Innsbruck
            Run("Venice", "Salzburg", 390, 66, "plain", "peaks", "tunnel", "peaks");   // the Tauern line
            Run("Zurich", "Vienna", 470, 104, "hills", "tunnel", "peaks", "hills");   // over the Arlberg
            Run("Venice", "Vienna", 660, 96, "plain", "tunnel", "peaks");      // the night train through the Semmering
            Run("Berlin", "Warsaw", 310, 58, "woods", "plain", "plain");      // over the Oder, 5 h 10
            Run("Warsaw", "Krakow", 140, 52, "plain", "plain", "hills");       // the fast line south, 2 h 20
            Run("Vienna", "Krakow", 390, 64, "plain", "hills", "hills");       // the Moravian Gate, 6 h 30
            Run("Prague", "Krakow", 420, 66, "hills", "woods", "hills");       // by way of Ostrava, 7 h
            Run("Vienna", "Warsaw", 435, 66, "plain", "hills", "plain");       // through the Moravian Gate, 7 h 15
            Run("Vienna", "Budapest", 157, 54, "plain", "plain", "hills");      // down the Danube, 2 h 37
            Run("Budapest", "Athens", 1380, 118, "plain", "hills", "peaks", "coast");   // a night, a day and a lot of bridges down through the Balkans
            Run("Budapest", "Belgrade", 175, 58, "plain", "plain", "hills");      // the new fast line by way of Novi Sad, 2 h 55
            Run("Belgrade", "Athens", 1090, 96, "hills", "peaks", "coast");       // Niš, Skopje, Thessaloniki: a night and a morning
            Run("Budapest", "Bucharest", 930, 94, "plain", "peaks", "hills");     // the night one, over the Carpathians by Sighișoara and Brașov
            Run("Bucharest", "Istanbul", 800, 92, "plain", "hills", "coast");     // the last leg of the old Orient Express, through Bulgaria by night
            Run("Belgrade", "Istanbul", 950, 94, "hills", "peaks", "plain");     // Niš, Sofia, Edirne
            Run("Helsinki", "Tallinn", 150, 42, "coast", "ferry", "coast");     // the boat over the gulf, two hours and a buffet
            Run("Tallinn", "Riga", 345, 36, "woods", "plain", "coast");     // change at Valga, where the border runs through the town
            Run("Riga", "Vilnius", 255, 32, "plain", "woods");     // the new through train
            Run("Vilnius", "Warsaw", 530, 44, "woods", "plain", "plain");     // by Mockava, where the tracks change width
            Run("Paris", "Luxembourg", 130, 68, "plain", "hills");     // the fast line east, 2 h 10
            Run("Brussels", "Luxembourg", 195, 30, "plain", "hills", "woods");     // slowly, through the Ardennes
            Run("Zurich", "Bern", 125, 56, "hills", "plain");     // the Intercity, every half hour, on the dot
            Run("Bern", "Zermatt", 120, 58, "hills", "tunnel", "peaks");     // through the Lötschberg
            Run("Zurich", "Vaduz", 115, 62, "coast", "peaks");     // along the lake to Sargans and over the Rhine
            Run("Vienna", "Bratislava", 65, 14, "plain", "plain");     // the shortest ride between two capitals
            Run("Bratislava", "Budapest", 200, 28, "plain", "coast");     // down the Danube
            Run("Vienna", "Ljubljana", 365, 40, "hills", "peaks", "tunnel");     // over the Semmering
            Run("Salzburg", "Ljubljana", 255, 44, "peaks", "tunnel", "peaks");     // under the Tauern
            Run("Ljubljana", "Zagreb", 140, 46, "hills", "woods");     // down the Sava gorge
            Run("Zagreb", "Budapest", 390, 40, "plain", "coast");     // past the Balaton
            Run("Zagreb", "Sarajevo", 540, 34, "plain", "hills", "woods");     // over the Una and up the Bosna
            Run("Belgrade", "Podgorica", 660, 34, "hills", "tunnel", "peaks");     // over the Mala Rijeka viaduct, two hundred meters up
            Run("Podgorica", "Tirana", 210, 36, "coast", "hills");     // along Lake Skadar
            Run("Belgrade", "Skopje", 520, 36, "plain", "hills", "coast");     // down the Morava and the Vardar
            Run("Skopje", "Pristina", 160, 34, "hills", "tunnel");     // through the Kačanik gorge
            Run("Belgrade", "Sofia", 480, 36, "plain", "hills", "tunnel");     // the old Orient Express line
            Run("Sofia", "Istanbul", 660, 40, "hills", "plain");     // the night train to the Bosphorus
            Run("Skopje", "Athens", 560, 42, "coast", "peaks", "plain");     // past Olympus
            Run("Bucharest", "Chișinău", 780, 32, "plain", "plain", "hills");     // they change the wheels at the border, with you on board
            Run("Warsaw", "Minsk", 540, 42, "plain", "woods", "plain");     // the night train with the wheels changed at Brest
            Run("Vilnius", "Minsk", 150, 18, "woods", "plain");     // two and a half hours of birches
            Run("Minsk", "Moscow", 460, 48, "plain", "woods", "woods");     // past Smolensk, tea in a metal holder
            Run("Warsaw", "Kyiv", 990, 58, "plain", "woods", "plain");     // the night train: curtains down after the border
            Run("Chișinău", "Kyiv", 820, 40, "plain", "hills", "plain");     // by way of the Dniester
            Run("Prague", "Budapest", 405, 64, "hills", "plain", "plain");     // by way of Bratislava
            Run("Berlin", "Prague", 255, 62, "plain", "woods", "hills");         // down the Elbe through the sandstone rocks
            Run("Vienna", "Prague", 240, 58, "plain", "hills", "plain");       // by way of Brno
            Run("Munich", "Prague", 340, 60, "plain", "woods", "hills");       // slowly, through the Bohemian Forest
            Run("Munich", "Zurich", 213, 56, "plain", "hills", "coast");         // along the lake at Bregenz
            Run("Berlin", "Hamburg", 105, 62, "plain", "woods", "plain");
            Run("Copenhagen", "Hamburg", 280, 78, "sound", "plain", "coast");
            Run("Amsterdam", "Hamburg", 325, 66, "polder", "plain", "woods");
            Run("Copenhagen", "Berlin", 430, 66, "sound", "plain", "woods");
            Run("Stockholm", "Kiruna", 910, 118, "woods", "fells");      // the night train
            Run("Kiruna", "Helsinki", 1010, 96, "fells", "woods", "coast");      // by Haparanda, where the tracks get wider: about 17 h with the night train down through Finland
        }

        /// Europe's rail map has no room for Japan: it gets a card of its own.
        public static bool InEurope(Place p) => p.LonLat.x < 45 && p.LonLat.x > -30;

        public static Place Of(string city) => Places.Find(p => p.City == city);
        /// The first city on a land, null if no trains run there.
        public static Place On(string land) => Places.Find(p => p.Land == land);
        public static Hop Between(string a, string b) => hops.Find(h => h.A == a && h.B == b || h.A == b && h.B == a);

        /// What passes the window on the way from a to b, in that order.
        public static string[] Looks(string a, string b)
        {
            var h = Between(a, b); if (h == null) return new[] { "hills" }; if (h.A == a) return h.Looks;
            var back = (string[])h.Looks.Clone(); System.Array.Reverse(back); return back;
        }

        /// Every city you can reach from here without changing.
        public static List<string> From(string city) { var l = new List<string>(); foreach (var h in hops) if (h.A == city) l.Add(h.B); else if (h.B == city) l.Add(h.A); return l; }

        /// The train that runs straight from one land to another, null if there's none.
        public static Hop Direct(string a, string b)
        {
            Hop best = null; if (a == b) return null;
            foreach (var h in hops) { string x = Of(h.A).Land, y = Of(h.B).Land; if ((x == a && y == b || x == b && y == a) && (best == null || h.Minutes < best.Minutes)) best = h; }
            return best;
        }

        /// The quickest way by rail from one land to another: the lands you come through, the last one included, and how
        /// long it takes with a quarter of an hour at each change. Null if the rails don't go there.
        public static List<string> Way(string a, string b, out float minutes)
        {
            minutes = 0; if (a == b || On(a) == null || On(b) == null) return null;
            var far = new Dictionary<string, float> { [a] = 0 }; var from = new Dictionary<string, string>(); var done = new HashSet<string>();
            while (true)
            {
                string at = null; foreach (var f in far) if (!done.Contains(f.Key) && (at == null || f.Value < far[at])) at = f.Key;
                if (at == null) return null; if (at == b) break; done.Add(at);
                foreach (var h in hops)
                {
                    string x = Of(h.A).Land, y = Of(h.B).Land, to = x == at ? y : y == at ? x : null; if (to == null || to == at || done.Contains(to)) continue;
                    float t = far[at] + h.Minutes + (at == a ? 0 : 15); if (!far.TryGetValue(to, out var had) || t < had) { far[to] = t; from[to] = at; }
                }
            }
            minutes = far[b]; var way = new List<string>(); for (var l = b; l != a; l = from[l]) way.Insert(0, l); return way;
        }

        /// A city you only get to by rail: its airport is the one of this land.
        public static string Hub(string land) => Nations.Hub(land);
        public static bool RailOnly(string land) => Hub(land) != land;
    }
}
