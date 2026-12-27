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
        public class Place { public string City, Station, Sign, Land, Country; public Vector2 Map; }
        public class Hop { public string A, B; public float Minutes; public int Fare; public string[] Looks; }

        public static readonly List<Place> Places = new List<Place>();
        static readonly List<Hop> hops = new List<Hop>();

        static void City(string city, string station, string sign, string land, string country, float lon, float lat)
            => Places.Add(new Place { City = city, Station = station, Sign = sign, Land = land, Country = country, Map = new Vector2((lon - 12.5f) * 80.5f, (lat - 41.9f) * 111.2f) });
        static void Run(string a, string b, float minutes, int fare, params string[] looks) => hops.Add(new Hop { A = a, B = b, Minutes = minutes, Fare = fare, Looks = looks });

        static EuroNet()
        {
            City("Rome", "Roma Termini", "ROMA TERMINI", "italy", "Italy", 12.50f, 41.90f);
            City("Venice", "Venezia Santa Lucia", "VENEZIA S. LUCIA", "italy", "Italy", 12.32f, 45.44f);
            City("Florence", "Firenze Santa Maria Novella", "FIRENZE S.M.N.", "florence", "Italy", 11.25f, 43.78f);
            City("Milan", "Milano Centrale", "MILANO CENTRALE", "milan", "Italy", 9.20f, 45.48f);
            City("Naples", "Napoli Centrale", "NAPOLI CENTRALE", "naples", "Italy", 14.27f, 40.85f);
            City("Stockholm", "Stockholm Centralen", "STOCKHOLM C", "sweden", "Sweden", 18.06f, 59.33f);
            City("Gothenburg", "Göteborg Central", "GÖTEBORG C", "gothenburg", "Sweden", 11.97f, 57.71f);
            City("Malmö", "Malmö Central", "MALMÖ C", "malmo", "Sweden", 13.00f, 55.61f);
            City("Copenhagen", "København H", "KØBENHAVN H", "copenhagen", "Denmark", 12.57f, 55.67f);
            City("Kiruna", "Kiruna station", "KIRUNA", "norrland", "Sweden", 20.23f, 67.86f);
            // The looks are named from A to B.
            Run("Rome", "Venice", 192, 54, "hills", "plain");
            Run("Rome", "Florence", 76, 39, "hills");
            Run("Rome", "Milan", 172, 64, "hills", "plain");
            Run("Rome", "Naples", 70, 36, "hills", "coast");
            Run("Florence", "Milan", 100, 42, "peaks", "plain");
            Run("Florence", "Venice", 125, 44, "peaks", "plain");
            Run("Florence", "Naples", 177, 58, "hills", "coast");
            Run("Milan", "Venice", 138, 39, "plain");
            Run("Milan", "Naples", 270, 79, "plain", "hills", "coast");
            Run("Venice", "Naples", 315, 82, "plain", "hills", "coast");
            Run("Stockholm", "Gothenburg", 181, 52, "woods", "plain");
            Run("Stockholm", "Malmö", 268, 64, "woods", "plain");
            Run("Stockholm", "Copenhagen", 315, 78, "woods", "plain", "sound");
            Run("Gothenburg", "Malmö", 150, 34, "coast", "plain");
            Run("Gothenburg", "Copenhagen", 210, 42, "coast", "sound");
            Run("Malmö", "Copenhagen", 38, 14, "sound");
            Run("Stockholm", "Kiruna", 910, 118, "woods", "fells");      // the night train
        }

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

        /// A city you only get to by rail: its airport is the one of this land.
        public static string Hub(string land) => land == "norrland" ? "sweden" : land == "florence" || land == "milan" || land == "naples" ? "italy" : land == "gothenburg" || land == "malmo" || land == "copenhagen" ? "sweden" : land;
        public static bool RailOnly(string land) => Hub(land) != land;
    }
}
