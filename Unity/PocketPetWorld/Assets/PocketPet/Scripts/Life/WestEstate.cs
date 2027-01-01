using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What you can buy out west: a home and a business in every city of California, Texas and Colorado. They are houses and
    /// shop fronts that stand in the city's own streets, known here by where they are (shore metres, WestCoast.cs), so they can be
    /// shown for sale before a stone of the land is laid. The lot beside a home for sale is its garage court (WestCourt.cs).
    public static class WestEstate
    {
        public const string CA = "california", TX = "texas", CO = "colorado";

        public class House
        {
            public int K, Price; public string Name, What, City, State, About, Look, Photo;
            public Vector3 At, Court; public float Turn, DoorX, DoorZ;     // the middle of its front, the lot beside it, the way it faces, and its door from that middle
            public string Key => "west" + K;
            Quaternion Q => Quaternion.Euler(0, Turn, 0);
            /// The way you face going in, in the world.
            public float Face => Mathf.Repeat(West.Yaw + Turn + 180, 360);
            public Vector3 Door => West.W(At + Q * new Vector3(DoorX, 0, DoorZ));
            public Vector3 Stand => West.W(At + Q * new Vector3(DoorX, 0, DoorZ + 1.1f));
            /// Which way the house is, seen from the court: 1 or -1.
            public int Side => (Quaternion.Inverse(Q) * (At - Court)).x > 0 ? 1 : -1;
            public Vector3 InCourt(float x, float z) => West.W(Court + Q * new Vector3(x, 0, z));
            /// The garage stands on the side of the house, its door to the street.
            public Vector3 Garage => InCourt(Side * GarageX, GarageZ);
        }
        public const float GarageX = 5.6f, GarageZ = -6.2f;

        static House H(int k, string name, string what, string city, string state, int price, string look, float x, float y, float z, float turn, float cx, float cz, float door, float deep, string about) =>
            new House { K = k, Name = name, What = what, City = city, State = state, Price = price, Look = look, At = new Vector3(x, y, z), Turn = turn, Court = new Vector3(cx, y, cz), DoorX = door, DoorZ = deep, About = about };

        /// In the order of the save (Save.westHomes; 0 is the cliff house on Point Dume, which is never for sale).
        public static readonly House[] Homes =
        {
            H(1, "Adelaide Overlook", "Three floors of glass", "Santa Monica", CA, 2400000, "modern", -713.4f, 18, 440, 90, -713.4f, 465.33f, -0.05f, 0, "Glass, warm wood and a roof you can see the ocean from, six blocks up from the pier."),
            H(2, "Casa Albright", "Spanish house", "Pacific Palisades", CA, 3200000, "spanish", -1329.88f, 36, 140.6f, 0, -1306.63f, 140.6f, 0.9f, 0, "White stucco, clay tile and an arched front door on a quiet street above the bluffs."),
            H(3, "Carbon Beach House", "House on the sand", "Malibu", CA, 6500000, "beach", -3654.5f, 0, West.C(-4000) - 17, 0, -3674, West.C(-4000) - 17, 0.05f, 0, "The street on one side, the Pacific on the other, and nothing in between but your own deck."),
            H(4, "Crescent Drive Estate", "Mansion under the palms", "Beverly Hills", CA, 5800000, "glam", -754.6f, 18, 1694.4f, 180, -731, 1694.4f, -0.65f, 0, "Clipped hedges, a long cool living room and a pool court next door. The tour buses slow down for it."),
            H(5, "Stone Canyon House", "Estate in the hills", "Bel Air", CA, 7500000, "glam", -1066.4f, 18, 1195.5f, 90, -1066.4f, 1224.5f, -1.1f, 0, "Behind the hedges of Bel Air, with a view down to the city and neighbors you never see."),
            H(6, "Griffith Cottage", "Shingled cottage", "Los Feliz", CA, 1350000, "cottage", -1114.75f, 18, 2904.6f, 0, -1139.92f, 2904.6f, 0.45f, 0, "A cottage under the observatory. Walk up for the sunset, walk down for breakfast."),
            H(7, "Joshua Ridge House", "High desert house", "Palmdale", CA, 420000, "desert", -3316.88f, 18, 1445.6f, 0, -3291.63f, 1445.6f, 0.05f, 0, "Big sky, clean lines and a yard of cactus and gravel. Jets go over from the plant every morning."),
            H(8, "Poppy Lane House", "Desert family house", "Lancaster", CA, 380000, "desert", -5261.67f, 18, 1795.4f, 180, -5287, 1795.4f, -1.35f, 0, "Shingles, a deep porch and orange hills every spring. The cheapest front door in California."),
            H(9, "Cowtown Cottage", "Cottage by the Stockyards", "Fort Worth", TX, 520000, "ranch", -757.1f, 18, 6545.6f, 0, -733.3f, 6545.6f, 0.45f, 0, "Near enough to the Stockyards to hear the evening cattle drive from the porch."),
            H(10, "Turtle Creek Farmhouse", "Modern farmhouse", "Dallas", TX, 1900000, "ranch", -765.4f, 18, 8738.75f, 90, -765.4f, 8714.25f, 0, 0, "Board and batten, black steel windows and a smoker that never quite goes cold."),
            H(11, "Swiss Avenue House", "Town house with a big lawn", "East Dallas", TX, 780000, "ranch", 134.4f, 18, 9204.6f, -90, 134.4f, 9228.2f, -0.65f, 0, "A walk from the music in Deep Ellum, and quiet enough to sleep through it."),
            H(12, "Yampa River Cabin", "Cabin in town", "Steamboat Springs", CO, 1600000, "lodge", -5178.4f, 18, 5621.5f, 90, -5178.4f, 5588.5f, 0, -2.8f, "Two streets from the main drag, with ski racks by the door and snow on the roof until April."),
            H(13, "Ten Mile Lodge", "Mountain lodge", "Breckenridge", CO, 2100000, "lodge", -4170, 18, 8093.4f, 180, -4142.67f, 8093.4f, 0, -2.8f, "Logs, a fire and the whole Ten Mile Range out of the kitchen window."),
            // The San Fernando Valley and the foothills behind it (WestValley.cs).
            H(14, "Dixie Canyon House", "Glass house in the hills", "Sherman Oaks", CA, 2200000, "modern", -1703.6f, 18, 1478.25f, -90, -1703.6f, 1451.75f, -0.65f, 0, "Walnut, glass and a pool under the hills, a minute above the lights of Ventura Boulevard."),
            H(15, "Kester Ranch House", "Classic Valley ranch house", "Van Nuys", CA, 640000, "ranch", -2246.4f, 18, 1374.75f, 90, -2246.4f, 1348.25f, -0.05f, 0, "The house the Valley was built out of: low, wide and sunny, with a yard big enough for the whole block."),
            H(16, "Riverside Cottage", "Storybook cottage", "Burbank", CA, 1250000, "cottage", -1850.6f, 18, 2465.25f, -90, -1850.6f, 2491.75f, 0.45f, 0, "Built for a cartoonist in the thirties, five minutes from every studio gate. Half the street works in the movies."),
            H(17, "Casa Verdugo", "Spanish house with a courtyard", "Glendale", CA, 1750000, "spanish", -1850.6f, 18, 2985.25f, -90, -1850.6f, 3011.75f, 0.9f, 0, "Hand-painted tile, a fountain that still works and the Verdugo Mountains over the roof."),
            H(18, "Big Tujunga Ranch", "Horse property in the foothills", "Sunland", CA, 820000, "ranch", -2681.4f, 18, 2205.25f, 90, -2681.4f, 2231.75f, 0, 0, "The last street before the mountains. Hitching post out front, coyotes at night and room for anything with wheels."),
            H(19, "San Gabriel Terrace", "Villa under the mountains", "La Crescenta", CA, 1950000, "glam", -2531.6f, 18, 2804.75f, -90, -2531.6f, 2778.25f, -1.35f, 0, "White stone and tall windows at the foot of the San Gabriels, with the whole shelf of city lights below."),
        };
        public static House Home(int k) => k >= 1 && k <= Homes.Length ? Homes[k - 1] : null;
        public static House Home(string key) => System.Array.Find(Homes, h => h.Key == key);

        static bool Near(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) < 2 && Mathf.Abs(a.z - b.z) < 2;
        /// Is it the house on this lot that's for sale? Null when somebody else lives there.
        public static House ForSale(Vector3 at) { foreach (var h in Homes) if (Near(h.At, at)) return h; return null; }
        /// The home whose garage court this lot is.
        public static House CourtAt(Vector3 at) { foreach (var h in Homes) if (Near(h.Court, at)) return h; return null; }

        // ---------- Businesses ----------

        public class Front
        {
            public string Id, City, State; public Vector3 At; public Vector2 Out;      // the middle of its shop front, and the way out of its door
            public string Kind, Frame, Awning;                                           // how its window is dressed (TownMainShops.cs)
            public int No;
            /// Every one has its door in the middle (UnitDoor), so its number is a multiple of three.
            public int Unit => Table * 100 + No * 3;
            Vector3 Way => Quaternion.Euler(0, West.Yaw, 0) * new Vector3(Out.x, 0, Out.y);
            public Vector3 Door => West.W(At);
            public Vector3 Stand => Door + Way * 1.2f;
            public float Face => Mathf.Repeat(Mathf.Atan2(-Way.x, -Way.z) * Mathf.Rad2Deg, 360);
        }
        /// The number of their own table of shop fronts (Town.MoreUnits).
        public const int Table = 96;

        static Front F(string id, string city, string state, float x, float y, float z, int ox, int oz, string kind, string frame, string awning = null) => new Front { Id = id, City = city, State = state, At = new Vector3(x, y, z), Out = new Vector2(ox, oz), Kind = kind, Frame = frame, Awning = awning };
        static readonly Front[] fronts =
        {
            F("wsurf", "Santa Monica", CA, -291, 18, 438.5f, -1, 0, "clothes", "#F1EADC", "#19A0A0"),
            F("wgym", "Venice Beach", CA, 538.4f, 0, 0, 0, -1, "tech", "#1D2026", "#F2B705"),
            F("wcoffee", "Abbot Kinney, Venice", CA, 669.2f, 0, 132.3f, 0, 1, "bakery", "#EFE6D3", "#4E7A5E"),
            F("wfish", "Malibu", CA, -3732.5f, 0, West.C(-4000) + 17.6f, 0, -1, "diner", "#F4EFE2", "#2B4F7A"),
            F("wrodeo", "Rodeo Drive, Beverly Hills", CA, -547, 18, 1580, 0, -1, "clothes", "#D8C79A", "#1B1B1D"),
            F("wstudio", "Sunset Strip", CA, -908, 18, 1869, -1, 0, "tech", "#1D1826", "#C8202F"),
            F("wtalent", "Hollywood", CA, -908, 18, 2380.98f, -1, 0, "desk", "#2B2723"),
            F("wspa", "Koreatown", CA, -413, 18, 2748.31f, 1, 0, "salon", "#F2FAFA", "#7FB8A8"),
            F("wbank", "Downtown Los Angeles", CA, -253, 18, 3305.3f, -1, 0, "desk", "#1A2636"),
            F("wbrew", "Arts District, Los Angeles", CA, -125.5f, 18, 3716.3f, -1, 0, "deli", "#26201C", "#B5702E"),
            F("wstore", "Palmdale", CA, -3621, 18, 1690.25f, -1, 0, "parts", "#E9DFC8"),
            F("wdiner", "Lancaster", CA, -5470, 18, 1707.75f, -1, 0, "diner", "#B9BEC3", "#E0762B"),
            F("wbbq", "The Stockyards, Fort Worth", TX, -630, 18, 6481.94f, -1, 0, "diner", "#26201C", "#8A3A22"),
            F("wboots", "Fort Worth", TX, 12, 18, 6629.5f, -1, 0, "clothes", "#2D201A", "#A8552F"),
            F("woil", "Downtown Dallas", TX, -108, 18, 8435.1f, -1, 0, "desk", "#23272C"),
            F("wtap", "Deep Ellum, Dallas", TX, -110, 18, 9022.86f, -1, 0, "diner", "#C9A66B", "#5E2620"),
            F("wski", "Steamboat Springs", CO, -5011, 18, 5611, 1, 0, "parts", "#E9ECEE", "#2D6CDF"),
            F("wspring", "Steamboat Springs", CO, -4989, 18, 5689, -1, 0, "salon", "#F4F0E4", "#4F9BB5"),
            F("wmine", "Breckenridge", CO, -4170, 18, 8011, 0, -1, "diner", "#C9A66B", "#7A2E22"),
            F("wsushi", "Studio City", CA, -1732, 18, 1611.36f, 1, 0, "diner", "#C9A66B", "#1F2226"),
            F("wcustom", "Van Nuys", CA, -2130, 18, 1481.07f, 1, 0, "parts", "#26282B", "#C8452F"),
            F("wdance", "North Hollywood", CA, -2130, 18, 1941.67f, 1, 0, "tech", "#1B1B22", "#8573A8"),
            F("wprops", "Burbank", CA, -2018, 18, 2496.42f, 1, 0, "clothes", "#F1EADC", "#5A3A7A"),
            F("wtailor", "Glendale", CA, -2130, 18, 3253.79f, 1, 0, "clothes", "#D9B24A", "#22304A"),
            F("wpan", "San Fernando", CA, -2554, 18, 1744.86f, 1, 0, "bakery", "#F6E7B8", "#C2567E"),
            F("wcoyote", "Tujunga", CA, -2554, 18, 2229, 1, 0, "diner", "#4A2F1C", "#7A2E22"),
            F("wcandy", "Honolulu Avenue, Montrose", CA, -2554, 18, 3138.64f, 1, 0, "toys", "#FBF6E8", "#D9577F"),
        };
        static Front[] numbered;
        public static Front[] Fronts { get { if (numbered == null) { for (int i = 0; i < fronts.Length; i++) fronts[i].No = i; numbered = fronts; } return numbered; } }
        public static Front Biz(string id) => System.Array.Find(Fronts, f => f.Id == id);

        /// The shop fronts that were really put up so far, by id (tests).
        public static readonly HashSet<string> Seen = new HashSet<string>();
        /// The shop at this spot of the world: the business you can buy there, or the one that was drawn for it.
        public static int UnitAt(Vector3 world, int unit)
        {
            if (world.z > -5000 || world.x < 3500) return unit;
            foreach (var f in Fronts) { var d = f.Door; if (Mathf.Abs(d.x - world.x) < 1.2f && Mathf.Abs(d.z - world.z) < 1.2f) { Seen.Add(f.Id); return f.Unit; } }
            return unit;
        }

        static BizDef B(string id, string name, string kind, string room, int tier, int price, int baseline, int clean, int upkeep, int per, int staff, string rival, string boss, string shift, string move, string pitch, string[] roles, (string, int, float)[] items, (string, int, string)[] ups, int places = 1, int placeCost = 0) =>
            new BizDef { Id = id, Name = name, Kind = kind, Room = room, Tier = tier, Price = price, Base = baseline, Clean = clean, Upkeep = upkeep, PerStaff = per, StartStaff = staff, Rival = rival, Boss = boss, Shift = shift, ShiftMove = move, Pitch = pitch, Roles = roles, Items = items, Ups = ups, MaxLocations = places, LocationCost = placeCost, Sector = Sector(id) };
        /// Which agent can run it for you (AgentData.cs).
        static string Sector(string id)
        {
            switch (id)
            {
                case "wgym": case "wstudio": case "wtalent": case "wdance": return "fun";
                case "wbank": case "wstore": case "woil": return "money";
                case "wcustom": return "wheels";
                case "wsurf": case "wrodeo": case "wspa": case "wboots": case "wski": case "wspring": case "wprops": case "wtailor": case "wcandy": return "shops";
            }
            return "food";
        }

        /// Upgrades one and two bring 15% more customers each, the third 0.4 stars (Life.WestLift, WestStar).
        public static readonly BizDef[] Defs =
        {
            B("wsurf", "Breakline Surf Co.", "Surf shop and school", "shop", 2, 95000, 34, 3200, 260, 15, 2, "Zuma Boards", "Kai Lindqvist", "Give a surf lesson", "Point",
                "Boards, wetsuits and lessons four blocks from the pier. Every kid in Santa Monica starts here.", new[] { "Surf coach", "Shaper", "Clerk", "Shop manager" },
                new[] { ("Lessons", 85, 20f), ("Wetsuits", 160, 85f), ("Wax and leashes", 14, 4f) }, new[] { ("Shaping room", 18000, "+15% customers"), ("Surf camp vans", 22000, "+15% customers"), ("Pro team rider", 30000, "+0.4 stars") }),
            B("wgym", "Boardwalk Iron", "Open-air gym", "gym", 1, 240000, 170, 5200, 700, 62, 4, "Marina Fitness", "Dex Marlow", "Coach on the platform", "Point",
                "The most watched gym in the world, right on the Venice boardwalk. Half the crowd pays just to look.", new[] { "Trainer", "Front desk", "Cleaner", "Gym manager" },
                new[] { ("Day passes", 18, 1f), ("Personal training", 90, 28f), ("Shakes", 11, 3f) }, new[] { ("Outdoor platform", 45000, "+15% members"), ("Film crew deals", 60000, "+15% members"), ("Recovery room", 55000, "+0.4 stars") }, 3, 160000),
            B("wcoffee", "Blackbird Coffee", "Coffee roaster and cafe", "food", 2, 120000, 380, 3600, 320, 95, 3, "Abbot Beans", "Nora Whitlock", "Pull espresso shots", "Pour",
                "A tiny roaster on Abbot Kinney with a line out the door and a dog under every table.", new[] { "Barista", "Roaster", "Baker", "Cafe manager" },
                new[] { ("Oat lattes", 8, 1.6f), ("Pour-overs", 7, 1.1f), ("Pastries", 6, 1.8f) }, new[] { ("Own roastery", 30000, "+15% customers"), ("Sidewalk tables", 18000, "+15% customers"), ("Latte art champion", 25000, "+0.4 stars") }, 4, 90000),
            B("wfish", "Carbon Beach Fish House", "Seafood restaurant", "seafood", 1, 420000, 150, 6500, 900, 45, 4, "The Reef Room", "Marisol Vane", "Work the raw bar", "Wipe",
                "Oysters and grilled fish across the road from the billionaires. They walk over in sandals.", new[] { "Cook", "Server", "Fishmonger", "General manager" },
                new[] { ("Grilled fish", 44, 14f), ("Oysters", 28, 9f), ("Fish tacos", 19, 5f) }, new[] { ("Sunset patio", 60000, "+15% customers"), ("Own fishing boat", 95000, "+15% customers"), ("Star chef", 80000, "+0.4 stars") }),
            B("wrodeo", "Maison Rivelle", "Fashion house", "boutique", 1, 1200000, 16, 14000, 2600, 5, 4, "Bellucci", "Colette Marchetti", "Dress a client", "Point",
                "A corner boutique on Rodeo Drive. One good afternoon pays for the month.", new[] { "Stylist", "Tailor", "Doorman", "Boutique director" },
                new[] { ("Gowns", 1900, 620f), ("Handbags", 1450, 430f), ("Shoes", 780, 240f) }, new[] { ("Private salon", 160000, "+15% customers"), ("Red carpet loans", 140000, "+15% customers"), ("Runway show", 220000, "+0.4 stars") }, 2, 850000),
            B("wstudio", "Strip Sound Studios", "Recording studio", "studio", 1, 520000, 38, 7500, 1100, 11, 3, "Vinewood Audio", "Reggie Stokes", "Produce a session", "Type",
                "Gold records on the wall and a console the size of a car, in the middle of the Sunset Strip.", new[] { "Producer", "Engineer", "A&R scout", "Studio manager" },
                new[] { ("Studio days", 260, 60f), ("Mixes", 180, 45f), ("Merch", 38, 11f) }, new[] { ("Echo chamber", 70000, "+15% bookings"), ("Tour rehearsals", 85000, "+15% bookings"), ("Hit producer", 120000, "+0.4 stars") }),
            B("wtalent", "Marquee Talent", "Talent agency", "office", 1, 680000, 22, 9000, 1500, 7, 4, "Crown Artists", "Sylvia Draper", "Work the phones", "Type",
                "Ten percent of every actor on the Boulevard. Make the calls, take the lunches, sign the next big face.", new[] { "Agent", "Assistant", "Scout", "Head of talent" },
                new[] { ("Film deals", 720, 120f), ("Commercials", 420, 70f), ("Headshots", 150, 40f) }, new[] { ("Casting office", 90000, "+15% clients"), ("Awards campaign", 120000, "+15% clients"), ("A-list client", 180000, "+0.4 stars") }),
            B("wspa", "Moonwater Spa", "Korean spa and sauna", "spa", 1, 310000, 90, 6000, 900, 22, 4, "Jade Baths", "Hana Seo", "Give a scrub", "Wipe",
                "Hot rooms of clay, salt and jade, open all night in Koreatown. People come for an hour and stay till morning.", new[] { "Therapist", "Attendant", "Front desk", "Spa manager" },
                new[] { ("Day passes", 45, 7f), ("Body scrubs", 95, 24f), ("Late-night noodles", 16, 4f) }, new[] { ("Jade room", 55000, "+15% customers"), ("Rooftop pool", 80000, "+15% customers"), ("Overnight suites", 70000, "+0.4 stars") }),
            B("wbank", "Pacific Crest Bank", "Bank", "bank", 1, 1650000, 420, 24000, 3600, 62, 6, "Northline Bank", "Gordon Achebe", "Work the teller window", "Count",
                "The ground floor of a downtown tower: marble, a vault and nobody who asks where a deposit came from.", new[] { "Teller", "Loan officer", "Security guard", "Branch manager" },
                new[] { ("Accounts", 18, 2.5f), ("Wire transfers", 48, 8f), ("Vault boxes", 36, 4f) }, new[] { ("Trading desk", 220000, "+15% customers"), ("Private clients", 260000, "+15% customers"), ("Marble lobby", 180000, "+0.4 stars") }, 3, 900000),
            B("wbrew", "Boxcar Brewing", "Brewery and taproom", "taproom", 1, 280000, 175, 5800, 620, 52, 4, "Golden Rail Ales", "Milo Ferrante", "Pour at the taproom", "Pour",
                "Murals outside, steel tanks inside, food trucks at the curb. The Arts District drinks here.", new[] { "Brewer", "Bartender", "Canner", "Head brewer" },
                new[] { ("Pints", 9, 1.7f), ("Four-packs", 20, 6f), ("Kegs to bars", 185, 58f) }, new[] { ("Beer garden", 50000, "+15% customers"), ("Canning line", 70000, "+15% customers"), ("Barrel program", 60000, "+0.4 stars") }),
            B("wstore", "Desert Star Storage", "Self-storage", "storage", 2, 110000, 290, 5200, 340, 200, 1, "Sun Valley Units", "Wanda Pruitt", "Run a storage auction", "Point",
                "Rows of roll-up doors in the dry desert air. Nothing rusts, and nobody asks what's in unit 114.", new[] { "Clerk", "Security", "Maintenance", "Site manager" },
                new[] { ("Unit rent", 14, 1f), ("Locks and boxes", 9, 3f), ("RV parking", 19, 1.5f) }, new[] { ("Climate units", 28000, "+15% rent"), ("RV and boat lot", 32000, "+15% rent"), ("Camera system", 18000, "+0.4 stars") }, 3, 85000),
            B("wdiner", "Mojave Diner", "Roadside diner", "food", 2, 85000, 165, 3400, 280, 55, 3, "The Dry Lake Grill", "Dottie Karnes", "Work the grill", "Wipe",
                "Chrome, pie and bottomless coffee on Lancaster Boulevard. Test pilots eat here before they fly.", new[] { "Cook", "Server", "Dishwasher", "Diner manager" },
                new[] { ("Burgers", 14, 4f), ("Pie", 7, 1.6f), ("Coffee", 4, 0.5f) }, new[] { ("Neon sign", 12000, "+15% customers"), ("All-night hours", 20000, "+15% customers"), ("Grandma's pie recipe", 15000, "+0.4 stars") }, 3, 60000),
            B("wbbq", "Lonesome Oak Barbecue", "Barbecue joint", "food", 2, 160000, 210, 4600, 420, 55, 4, "Brisket Bros.", "Hank Tolliver", "Slice brisket", "Wipe",
                "Post oak smoke over the Stockyards bricks. The brisket goes on at midnight and is gone by two.", new[] { "Pitmaster", "Cutter", "Cashier", "Pit boss" },
                new[] { ("Brisket plates", 26, 9f), ("Ribs", 24, 8f), ("Sweet tea", 4, 0.4f) }, new[] { ("Second smoker", 28000, "+15% customers"), ("Catering truck", 35000, "+15% customers"), ("Competition trophy", 30000, "+0.4 stars") }, 3, 95000),
            B("wboots", "Saddleback Boot Co.", "Boot maker", "boutique", 1, 230000, 17, 5400, 520, 6, 3, "Trail Boss", "Lupe Arriaga", "Fit a customer", "Point",
                "Handmade boots, forty steps to a pair, and a waiting list of ranchers and rock stars.", new[] { "Boot maker", "Stitcher", "Clerk", "Shop manager" },
                new[] { ("Handmade boots", 480, 170f), ("Hats", 160, 60f), ("Belts", 85, 28f) }, new[] { ("Exotic leathers", 45000, "+15% customers"), ("Rodeo sponsorship", 40000, "+15% customers"), ("Master boot maker", 50000, "+0.4 stars") }),
            B("woil", "Lone Mesa Oil & Land", "Oil and land company", "office", 1, 2400000, 22, 26000, 5200, 8, 5, "Big Tex Petroleum", "Ward Kessler", "Close a lease", "Type",
                "A corner office in downtown Dallas and the rights under ten thousand acres of pumpjacks out west.", new[] { "Landman", "Geologist", "Accountant", "Operations chief" },
                new[] { ("Crude", 1900, 420f), ("Leases", 1250, 160f), ("Gas", 820, 210f) }, new[] { ("New wells", 340000, "+15% output"), ("Pipeline share", 420000, "+15% output"), ("Safety record", 200000, "+0.4 stars") }),
            B("wtap", "Copperhead Honky-Tonk", "Honky-tonk and live music", "taproom", 1, 290000, 190, 7000, 640, 54, 4, "The Tin Star", "Josie Rae Calloway", "Tend the bar", "Pour",
                "Two-step till two in Deep Ellum. A band every night, cold longnecks and boots on the ceiling.", new[] { "Bartender", "Bouncer", "Sound engineer", "Club manager" },
                new[] { ("Longnecks", 7, 1.5f), ("Whiskey", 13, 3f), ("Cover charge", 15, 1f) }, new[] { ("Bigger stage", 55000, "+15% customers"), ("Dance lessons", 25000, "+15% customers"), ("Headline acts", 80000, "+0.4 stars") }),
            B("wski", "Powder Day Outfitters", "Ski rental and gear", "shop", 2, 210000, 40, 4400, 420, 14, 3, "Champagne Powder", "Britta Halloran", "Tune skis", "Wipe",
                "Rentals, wax and warm gloves on the way to the mountain. On a powder morning the line goes round the block.", new[] { "Ski tech", "Boot fitter", "Clerk", "Shop manager" },
                new[] { ("Ski rentals", 65, 9f), ("Jackets and gloves", 190, 95f), ("Tune-ups", 45, 8f) }, new[] { ("Demo fleet", 38000, "+15% customers"), ("Slopeside kiosk", 45000, "+15% customers"), ("Olympic boot fitter", 40000, "+0.4 stars") }, 2, 150000),
            B("wspring", "Old Town Hot Springs Spa", "Hot springs spa", "spa", 1, 460000, 100, 6200, 900, 22, 4, "Strawberry Baths", "Ingrid Solheim", "Give a massage", "Wipe",
                "Water that comes out of the ground at a hundred and two degrees, with snow falling on your hair.", new[] { "Therapist", "Lifeguard", "Front desk", "Spa manager" },
                new[] { ("Soaks", 38, 4f), ("Massages", 130, 36f), ("Robes and oils", 44, 15f) }, new[] { ("Rock pools", 85000, "+15% customers"), ("Night soaks", 40000, "+15% customers"), ("Cedar sauna", 60000, "+0.4 stars") }),
            B("wmine", "Blue Lantern Brewhouse", "Brewery and grill", "taproom", 1, 340000, 180, 5800, 700, 52, 4, "Ten Mile Taps", "Otis Brandvold", "Pour at the bar", "Pour",
                "Ore carts for tables and beer named after every mine on the hill. Skis lean ten deep outside.", new[] { "Brewer", "Bartender", "Cook", "Head brewer" },
                new[] { ("Mountain ales", 9, 1.8f), ("Burgers", 19, 6f), ("Growlers", 26, 7f) }, new[] { ("Heated patio", 55000, "+15% customers"), ("Apres-ski band", 35000, "+15% customers"), ("Festival medal", 50000, "+0.4 stars") }),
            B("wsushi", "Hoshi Omakase", "Sushi bar", "seafood", 1, 380000, 95, 6800, 820, 30, 4, "Sushi Row", "Kenji Morimoto", "Cut for the counter", "Wipe",
                "Twelve seats on Ventura Boulevard, where the studio heads eat. No menu. Sit down and trust the chef.", new[] { "Sushi chef", "Server", "Fish buyer", "General manager" },
                new[] { ("Omakase", 140, 46f), ("Nigiri", 32, 10f), ("Sake", 18, 5f) }, new[] { ("Late seating", 48000, "+15% customers"), ("Tuna auction seat", 75000, "+15% customers"), ("Master chef", 90000, "+0.4 stars") }, 2, 290000),
            B("wcustom", "Cruise Night Customs", "Custom car shop", "autobody", 1, 360000, 34, 8200, 760, 10, 4, "Boulevard Kustoms", "Ray Villalobos", "Lay down a flake job", "Wipe",
                "Lowriders, hot rods and candy paint off Van Nuys Boulevard, where cruising was invented.", new[] { "Painter", "Welder", "Upholsterer", "Shop foreman" },
                new[] { ("Candy paint", 680, 210f), ("Hydraulics", 540, 190f), ("Wheels", 320, 150f) }, new[] { ("Second paint booth", 62000, "+15% customers"), ("Cruise night sponsor", 38000, "+15% customers"), ("Magazine cover", 60000, "+0.4 stars") }, 2, 260000),
            B("wdance", "Lankershim Sound Stage", "Rehearsal and dance studios", "studio", 2, 240000, 44, 4800, 560, 13, 3, "The Black Box", "Tasha Greer", "Run a rehearsal", "Point",
                "Mirrors, a sprung floor and a wall of speakers in the middle of the arts district. Every tour starts in a room like this.", new[] { "Choreographer", "Sound tech", "Front desk", "Studio manager" },
                new[] { ("Studio hours", 120, 18f), ("Dance classes", 24, 4f), ("Demo tapes", 160, 42f) }, new[] { ("Second floor", 42000, "+15% bookings"), ("Casting nights", 30000, "+15% bookings"), ("Tour choreographer", 52000, "+0.4 stars") }, 3, 180000),
            B("wprops", "Backlot Props & Costume", "Movie props and costume hire", "boutique", 1, 450000, 26, 8600, 980, 8, 4, "Magnolia Costume Hire", "Edith Vance", "Dress an actor", "Point",
                "A million movie props and every costume since the silents. If you've seen it on a screen, it came off these racks.", new[] { "Costumer", "Prop master", "Driver", "Shop manager" },
                new[] { ("Costume hire", 280, 52f), ("Props", 340, 70f), ("Movie souvenirs", 48, 15f) }, new[] { ("Sword and armor room", 64000, "+15% bookings"), ("Studio contract", 88000, "+15% bookings"), ("Award-winning designer", 90000, "+0.4 stars") }),
            B("wtailor", "Ararat Bespoke", "Tailor and evening wear", "boutique", 1, 620000, 18, 12500, 1500, 6, 4, "Brand Blvd Formal", "Armen Petrosyan", "Fit a suit", "Point",
                "Three generations of tailors on Broadway in Glendale. Every wedding in the Valley gets dressed here, and half of them pay in cash.", new[] { "Tailor", "Seamstress", "Stylist", "Store manager" },
                new[] { ("Bespoke suits", 1450, 480f), ("Wedding gowns", 2100, 720f), ("Silk shirts", 240, 75f) }, new[] { ("Bridal salon", 95000, "+15% customers"), ("Second workshop", 110000, "+15% customers"), ("Red carpet client", 125000, "+0.4 stars") }, 2, 460000),
            B("wpan", "Panaderia Estrella", "Mexican bakery", "food", 2, 78000, 300, 2900, 230, 90, 3, "La Luna", "Carmen Estrada", "Pull trays from the oven", "Wipe",
                "Conchas at five in the morning and a line down the mall by six. San Fernando wakes up here.", new[] { "Baker", "Cake decorator", "Cashier", "Bakery manager" },
                new[] { ("Conchas", 3, 0.6f), ("Tamales", 5, 1.5f), ("Celebration cakes", 65, 19f) }, new[] { ("Second oven", 14000, "+15% customers"), ("Delivery van", 22000, "+15% customers"), ("Family recipe book", 15000, "+0.4 stars") }, 4, 62000),
            B("wcoyote", "Howling Coyote Saloon", "Biker bar and grill", "taproom", 2, 145000, 165, 5600, 420, 52, 3, "Tujunga Tavern", "Mack Dunleavy", "Tend the bar", "Pour",
                "Thirty bikes at the curb, a jukebox older than you and a back room where nobody asks questions.", new[] { "Bartender", "Bouncer", "Cook", "Bar manager" },
                new[] { ("Draft beer", 7, 1.4f), ("Whiskey", 11, 2.6f), ("Chili burgers", 15, 4.5f) }, new[] { ("Biker patio", 24000, "+15% customers"), ("Live blues", 26000, "+15% customers"), ("Chili champion", 22000, "+0.4 stars") }, 2, 110000),
            B("wcandy", "Oakmont Sweet Shop", "Candy and ice cream shop", "shop", 2, 88000, 190, 2800, 240, 65, 3, "Montrose Sweets", "June Abernathy", "Scoop a sundae", "Wipe",
                "Jars to the ceiling and a marble counter under the oaks of Honolulu Avenue. Saturday mornings are a stampede.", new[] { "Candy maker", "Scooper", "Clerk", "Shop manager" },
                new[] { ("Ice cream", 8, 1.9f), ("Jar candy", 12, 3.5f), ("Gift boxes", 38, 12f) }, new[] { ("Candy kitchen", 18000, "+15% customers"), ("Soda fountain", 21000, "+15% customers"), ("Golden ticket week", 16000, "+0.4 stars") }, 4, 70000),
        };

        static readonly Dictionary<string, string> colors = new Dictionary<string, string>
        {
            ["wsurf"] = "#1F8A8C", ["wgym"] = "#C9921A", ["wcoffee"] = "#2F2A28", ["wfish"] = "#2B4F7A", ["wrodeo"] = "#1B1B1D", ["wstudio"] = "#9E1F2A", ["wtalent"] = "#5B2A3E", ["wspa"] = "#3E7F74", ["wbank"] = "#1E3A5F", ["wbrew"] = "#A8561F",
            ["wstore"] = "#C8641E", ["wdiner"] = "#B5442E", ["wbbq"] = "#6E2A1C", ["wboots"] = "#7A4322", ["woil"] = "#26303A", ["wtap"] = "#8A3A1E", ["wski"] = "#1F5FA8", ["wspring"] = "#2F7F9A", ["wmine"] = "#5E3A22",
            ["wsushi"] = "#22262B", ["wcustom"] = "#A8281E", ["wdance"] = "#4A2F6E", ["wprops"] = "#6E3B7A", ["wtailor"] = "#1E2A50", ["wpan"] = "#C2567E", ["wcoyote"] = "#5B2F1C", ["wcandy"] = "#D9577F",
        };
        public static string Color(string id) => colors[id];

        static Town.BizSite[] sites;
        public static Town.BizSite[] Sites => sites ??= System.Array.ConvertAll(Fronts, f => new Town.BizSite { Id = f.Id, Name = System.Array.Find(Defs, d => d.Id == f.Id).Name, Color = colors[f.Id], Style = "store", Col = -1, Row = -1, Door = f.Door, Stand = f.Stand, Face = f.Face });
    }
}
