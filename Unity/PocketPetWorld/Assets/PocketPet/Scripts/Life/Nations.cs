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
            new Nation { Id = "france", Name = "France", Own = "France", Main = "paris", Air = "paris", Flag = "v:#1F3F8F,#FFFFFF,#E1343F", Fly = "HX", Hello = "Bienvenue !", Paint = Jet.Hexagone },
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
                default: return (x, y) =>          // the Nordic cross; a third color runs down its middle
                {
                    float d = Mathf.Min(Mathf.Abs(x - 0.36f) * 1.5f, Mathf.Abs(y - 0.5f));
                    return c.Count > 2 && d < 0.055f ? c[2] : d < 0.105f ? c[1] : c[0];
                };
            }
        }
    }
}
