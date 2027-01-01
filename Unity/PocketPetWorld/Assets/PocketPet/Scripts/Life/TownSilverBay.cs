using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay, the second city, across the river east of Maple City. You get there over
    /// the Bay Bridge (a suspension bridge off Loop 1 east) or on Tunnel Road (a steel truss
    /// bridge, then the Ridge Tunnel through Cliff Ridge). It has its own highway ring, the
    /// Bay Loop, and five districts: the Port, Old Town, Midtown, the Financial District,
    /// the Arena District and the Hills, plus Fairway Country Club north of the ring.
    /// The 20 new businesses all have their buildings here.
    public partial class Town
    {
        public const float RiverW = 758, RiverE = 880, RiverY = -1.3f;
        public const float BayW = 902, BayE = 1546, BayN = 300, BayS = -380, BridgeZ = -295, TunnelZ = 40;
        public const float GolfAve = 1230, GolfN = 514;
        public static readonly Rect BayArea = Rect.MinMaxRect(BayW - 8, BayS - 8, BayE + 8, BayN + 8);
        static readonly float[] BayAves = { 975, 1060, 1145, 1230, 1315, 1400, 1480 };
        static readonly string[] BayAveNames = { "Wharf Avenue", "Copper Avenue", "Mint Avenue", "Exchange Avenue", "Arena Way", "Seaview Avenue", "Bluff Avenue" };
        static readonly float[] BayStreetZ = { -225, -140, -50, 150, 230 };
        static readonly string[] BayStreetNames = { "Dock Street", "Foundry Street", "Old Town Row", "Market Street", "Summit Heights" };
        public static readonly Rect TunnelBox = Rect.MinMaxRect(BayW + 9, TunnelZ - 7, BayAves[0] - 6.5f, TunnelZ + 7);

        /// Where one of the new businesses is: its block, its look, and its front door.
        public class BizSite
        {
            public string Id, Name, Color, Style;
            public int Col, Row;
            public Vector3 Door, Stand;
            public float Face;
            public Rect Foot;
        }

        /// Style: store, drive (drive-thru), tower, bank, news, warehouse, yard, storage, arena, track, clubhouse, gym.
        public static readonly BizSite[] BaySites =
        {
            new BizSite { Id = "bank", Name = "Maple Trust Bank", Color = "#1E4D3A", Style = "bank", Col = 4, Row = 6 },
            new BizSite { Id = "logistics", Name = "Brightline Logistics", Color = "#E0702B", Style = "warehouse", Col = 1, Row = 1 },
            new BizSite { Id = "lumen", Name = "Lumen Labs", Color = "#5B5BD6", Style = "tower", Col = 3, Row = 6 },
            new BizSite { Id = "hawks", Name = "Hawks Arena", Color = "#C8102E", Style = "arena", Col = 6, Row = 1 },
            new BizSite { Id = "bolt", Name = "Bolt Burger", Color = "#F2B705", Style = "drive", Col = 3, Row = 2 },
            new BizSite { Id = "keystone", Name = "Keystone Construction", Color = "#F2A900", Style = "yard", Col = 2, Row = 0 },
            new BizSite { Id = "records", Name = "Neon Records", Color = "#D63AF9", Style = "store", Col = 1, Row = 4 },
            new BizSite { Id = "greenleaf", Name = "Greenleaf Dispensary", Color = "#2E9D5B", Style = "store", Col = 2, Row = 4 },
            new BizSite { Id = "brewery", Name = "Two Barrels Brewery", Color = "#8A5A2B", Style = "warehouse", Col = 2, Row = 2 },
            new BizSite { Id = "pawn", Name = "Gold Coast Pawn", Color = "#C9A227", Style = "store", Col = 1, Row = 3 },
            new BizSite { Id = "gym", Name = "Ironworks Gym", Color = "#3A3F4C", Style = "gym", Col = 5, Row = 3 },
            new BizSite { Id = "pizza", Name = "Slice Society Pizza", Color = "#D9443A", Style = "store", Col = 4, Row = 2 },
            new BizSite { Id = "news", Name = "Channel 9 News", Color = "#1F5FBF", Style = "news", Col = 5, Row = 6 },
            new BizSite { Id = "storage", Name = "Lockbox Self-Storage", Color = "#F26B1D", Style = "storage", Col = 0, Row = 1 },
            new BizSite { Id = "flowers", Name = "Bloom & Co.", Color = "#E86A9A", Style = "store", Col = 6, Row = 4 },
            new BizSite { Id = "spa", Name = "Serenity Spa & Salon", Color = "#7FB8A8", Style = "store", Col = 7, Row = 4 },
            new BizSite { Id = "pets", Name = "Paws & Claws", Color = "#4F9BD9", Style = "store", Col = 6, Row = 5 },
            new BizSite { Id = "coffee", Name = "Daily Grind Coffee", Color = "#6B4226", Style = "store", Col = 2, Row = 5 },
            new BizSite { Id = "golf", Name = "Fairway Country Club", Color = "#2F7D4A", Style = "clubhouse", Col = -1, Row = -1 },
            new BizSite { Id = "karts", Name = "Thunder Alley", Color = "#FF4F1F", Style = "track", Col = 7, Row = 1 },
            // Palm Shores: doors are set where each place is built.
            new BizSite { Id = "pier", Name = "Sunset Pier", Color = "#1F6FB2", Style = "pier", Col = -1, Row = -1 },
            new BizSite { Id = "resort", Name = "Shoreline Resort", Color = "#2A9DB5", Style = "resort", Col = -1, Row = -1 },
            new BizSite { Id = "surf", Name = "Swell Surf", Color = "#2EC4B6", Style = "shack", Col = -1, Row = -1 },
            new BizSite { Id = "tiki", Name = "Tiki Tide", Color = "#E07A2E", Style = "shack", Col = -1, Row = -1 },
            new BizSite { Id = "air", Name = "Coastal Air Tours", Color = "#E2463F", Style = "heli", Col = -1, Row = -1 },
            new BizSite { Id = "rideroll", Name = "Ride and Roll", Color = "#F2B705", Style = "kiosk", Col = -1, Row = -1 },
            // Italia: doors are set when the country is built.
            new BizSite { Id = "trattoria", Name = "Trattoria da Nonna Rosa", Color = "#8E2A2A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "gelato", Name = "Gelateria del Ponte", Color = "#E89BB0", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "cantina", Name = "Cantina Val d'Oro", Color = "#6B2737", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "gondole", Name = "Gondole Serena", Color = "#15161A", Style = "kiosk", Col = -1, Row = -1 },
            new BizSite { Id = "hotelf", Name = "Hotel Fontana", Color = "#C9A227", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "moda", Name = "Moda Aurelia", Color = "#1C1C22", Style = "store", Col = -1, Row = -1 },
            // Sverige: doors are set when the country is built.
            new BizSite { Id = "fika", Name = "Fikabaren Kanel", Color = "#7A4A2A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "krogen", Name = "Gamla Krogen", Color = "#2B2723", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "skargard", Name = "Skärgårdsbåtar", Color = "#1E3A5F", Style = "kiosk", Col = -1, Row = -1 },
            new BizSite { Id = "nordstjarna", Name = "Hotell Nordstjärnan", Color = "#1E2A3A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "norrsken", Name = "Norrsken Design", Color = "#1C1C22", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "bryggeri", Name = "Bryggeri Söder", Color = "#3A5A3A", Style = "store", Col = -1, Row = -1 },
            // Pinecrest: doors are set where each place is built.
            new BizSite { Id = "skiresort", Name = "Summit Ski Resort", Color = "#2D6CDF", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "timber", Name = "Timber Lodge", Color = "#2F4F3E", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "outfit", Name = "Pinecrest Outfitters", Color = "#2F6B4F", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "blackbear", Name = "Black Bear Brewing Co.", Color = "#3A2A1E", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "ridgeline", Name = "Ridgeline Lumber Co.", Color = "#B5653A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "glamp", Name = "Glamp Hollow", Color = "#3E7A5A", Style = "store", Col = -1, Row = -1 },
            // Main Street: shop fronts that open into a room of their own.
            new BizSite { Id = "nestnook", Name = "Nest & Nook Interiors", Color = "#5E7A5A", Style = "store", Col = -1, Row = -1, Door = new Vector3(-13, 0, -55.5f), Stand = new Vector3(-13, 0, -56.7f), Face = 0 },
            // The Golden Ace by Hawks Arena.
            new BizSite { Id = "casino", Name = "Golden Ace Casino", Color = "#C9A24A", Style = "casino", Col = 5, Row = 0 },
            new BizSite { Id = "eastgate", Name = "Eastgate Field", Color = "#2D6CDF", Style = "store", Col = -1, Row = -1, Door = new Vector3(1640, 0, 672), Stand = new Vector3(1640, 0, 670.6f), Face = 0 },
            // Cars and rooms: the body shop in the port, and the Starlite on the Flats (its door is room 101).
            new BizSite { Id = "autobody", Name = "Ironside Auto & Body", Color = "#2A3C52", Style = "warehouse", Col = 2, Row = 1 },
            new BizSite { Id = "starlite", Name = "Starlite Motel", Color = "#8E2F4A", Style = "store", Col = -1, Row = -1, Door = new Vector3(266.4f, 0, -176.0f), Stand = new Vector3(266.4f, 0, -174.7f), Face = 180 },
            // Entertainment you own: Pinline Lanes keeps its own door; the cinema is on Pinecrest's Main Street.
            new BizSite { Id = "pinline", Name = "Pinline Lanes", Color = "#1F8A8A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "cinema", Name = "Silver Screen Cinema", Color = "#8E2A2A", Style = "store", Col = -1, Row = -1 },
            // The Harbor in Palm Shores: doors are set when its sheds are built.
            new BizSite { Id = "yachts", Name = "Bayside Yachts", Color = "#1F3A5F", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "harborfish", Name = "Harbor Fish Co.", Color = "#B8564A", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "reeldeal", Name = "Reel Deal Charters", Color = "#2F4A5F", Style = "store", Col = -1, Row = -1 },
            new BizSite { Id = "threadhem", Name = "Thread & Hem", Color = "#365A6E", Style = "store", Col = -1, Row = -1, Door = new Vector3(95, 0, -68.5f), Stand = new Vector3(95, 0, -67.3f), Face = 180 },
        };

        public static BizSite Site(string id) => System.Array.Find(BaySites, s => s.Id == id) ?? System.Array.Find(WestSites, s => s.Id == id);
        /// The businesses out west: their doors are known before the land is laid (WestEstate.cs), and stand with it.
        public static BizSite[] WestSites => WestEstate.Sites;

        /// Extra sidewalk loops for walkers (Silver Bay's blocks), read by Traffic.
        public readonly List<List<Vector3>> ExtraWalks = new List<List<Vector3>>();

        GameObject tunnelCap;
        static readonly (string name, string color)[] BaySigns =
        {
            ("Harbor Light Cafe", "#2F6F8F"), ("Tidewater Books", "#7A4E33"), ("Pier 9 Oysters", "#3A6B8C"), ("Salt & Iron", "#4A4F5C"),
            ("Bayside Deli", "#B5523B"), ("Copper Fox", "#B8652A"), ("Lantern Thai", "#C2366B"), ("Gull Street Goods", "#5B8C5A"),
            ("Wharfside Tailor", "#3B4A63"), ("Ferry Bagels", "#C98F5E"), ("North Star Vinyl", "#6B3FA0"), ("Driftwood Home", "#8C6646"),
        };

        // ---------- Roads ----------

        /// Silver Bay's roads. Called with the other roads, before the crossings are built.
        void SilverBayRoads()
        {
            Roads.Add(new Road { Name = "Bay Bridge", Horizontal = true, At = BridgeZ, From = LoopE, To = BayE, Width = 12, City = true });
            Roads.Add(new Road { Name = "Tunnel Road", Horizontal = true, At = TunnelZ, From = LoopE, To = BayE, Width = 10, City = true });
            for (int i = 0; i < BayStreetZ.Length; i++)
                Roads.Add(new Road { Name = BayStreetNames[i], Horizontal = true, At = BayStreetZ[i], From = BayW, To = i == 0 || i == 4 ? EastgateX : BayE, Width = 9, City = true });   // Dock Street and Summit Heights run on out to Eastgate Boulevard
            for (int i = 0; i < BayAves.Length; i++)
                Roads.Add(new Road { Name = BayAveNames[i], Horizontal = false, At = BayAves[i], From = BayS, To = BayAves[i] == GolfAve ? GolfN : BayN, Width = 10, City = true });
            Roads.Add(new Road { Name = "Bay Loop", Horizontal = true, At = BayN, From = BayW, To = BayE, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Bay Loop", Horizontal = true, At = BayS, From = BayW, To = BayE, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Bay Loop", Horizontal = false, At = BayW, From = BayS, To = BayN, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Bay Loop", Horizontal = false, At = BayE, From = BayS, To = BayN, Width = 16, Highway = true });
        }

        float BayHalf(float at, bool horizontal)
        {
            var r = Roads.Find(o => o.Horizontal == horizontal && Mathf.Abs(o.At - at) < 0.2f && (horizontal ? o.To > BayW + 1 : o.At > RiverE));
            return r != null ? r.Width / 2 : 4.5f;
        }

        // ---------- The city ----------

        void SilverBay()
        {
            MoreUnits[3] = BayUnits;
            var lawn = Look.Lawn(0.35f);
            Look.Ground(root, Rect.MinMaxRect(RiverE, CoastZ - 6, World.xMax, World.yMax), -0.012f, lawn, "Bay lawn");
            River();
            BayBridge();
            TunnelBridge();
            CliffRidge();
            Map.Add((Rect.MinMaxRect(BayW, BayS, BayE, BayN), Shapes.Hex("#6E7486"), 1));

            var xs = new List<float> { BayW }; xs.AddRange(BayAves); xs.Add(BayE);
            var zs = new List<float> { BayS, BridgeZ }; zs.AddRange(new[] { BayStreetZ[0], BayStreetZ[1], BayStreetZ[2], TunnelZ, BayStreetZ[3], BayStreetZ[4] }); zs.Add(BayN);
            int k = 0;
            for (int col = 0; col + 1 < xs.Count; col++)
                for (int row = 0; row + 1 < zs.Count; row++)
                {
                    float hw0 = BayHalf(xs[col], false), hw1 = BayHalf(xs[col + 1], false);
                    float hz0 = BayHalf(zs[row], true), hz1 = BayHalf(zs[row + 1], true);
                    var inner = Rect.MinMaxRect(xs[col] + hw0 + Sidewalk + 0.4f, zs[row] + hz0 + Sidewalk + 0.4f, xs[col + 1] - hw1 - Sidewalk - 0.4f, zs[row + 1] - hz1 - Sidewalk - 0.4f);
                    // Walkers go round every block on its sidewalks.
                    float wx0 = xs[col] + hw0 + 0.8f, wx1 = xs[col + 1] - hw1 - 0.8f, wz0 = zs[row] + hz0 + 0.8f, wz1 = zs[row + 1] - hz1 - 0.8f;
                    if (col > 0 && col < xs.Count - 2 && row > 0 && row < zs.Count - 2)
                        ExtraWalks.Add(new List<Vector3> { V(wx0, 0, wz1), V(wx1, 0, wz1), V(wx1, 0, wz0), V(wx0, 0, wz0) });
                    BayBlock(inner, k++, col, row);
                }
            Golf();
            BayDressing();
        }

        public static string BayKind(int col, int row)
        {
            if (col == 0 && row >= 3 && row <= 5) return "ridge";
            if (col <= 2 && row <= 1 || col == 0 && row == 2) return "port";
            if (col >= 5 && row <= 1) return "arena";
            if (col >= 1 && col <= 2 && row >= 2 && row <= 5) return "oldtown";
            if (col >= 3 && col <= 5 && row >= 5 || col == 2 && row >= 6) return "fin";
            if (col >= 6 && row >= 2 || col <= 1 && row >= 6) return "hills";
            return "mid";
        }

        void BayBlock(Rect inner, int k, int col, int row)
        {
            string kind = BayKind(col, row);
            if (kind == "ridge") return;   // Cliff Ridge sits here
            var near = new GameObject("Bay block " + k);
            near.transform.SetParent(root, false);
            var far = new GameObject("Bay block far " + k);
            far.transform.SetParent(root, false);
            var blk = new CityBlock { Near = near, Far = far, Center = V(inner.center.x, 0, inner.center.y) };
            CityBlocks.Add(blk);
            var paving = kind == "hills" ? Look.Lawn(0.4f) : kind == "port" ? Look.Concrete(0.25f) : Look.Concrete(0.35f);
            Look.Ground(root, inner, 0.02f, paving, "Block paving");

            var site = System.Array.Find(BaySites, s => s.Col == col && s.Row == row);
            if (site != null) { BayPlace(site, inner, row == 0, k); far.SetActive(false); return; }
            switch (kind)
            {
                case "fin": FinBlock(inner, k, near.transform); break;
                case "oldtown": OldTownBlock(inner, k, near.transform, far.transform); break;
                case "port": PortBlock(inner, k, near.transform); break;
                case "hills": HillsBlock(inner, k, near.transform, far.transform); break;
                case "arena": BayArenaLot(inner, k); break;
                default: if (inner.Contains(new Vector2(JewelX + 5, JewelZ + 5))) JewelBlock(inner, k); else MidBlock(inner, k, near.transform, far.transform); break;
            }
            far.SetActive(false);
        }

        void Solid(Rect r, float top, Color map)
        {
            Solids.Add(new Rect(r.xMin + 0.2f, r.yMin + 0.2f, r.width - 0.4f, r.height - 0.4f));
            Roofs.Add((r, top));
            Map.Add((r, map, 3));
        }

        // ---------- District blocks ----------

        /// The financial district: the tallest towers in the state, shops and lobbies at their feet.
        void FinBlock(Rect inner, int k, Transform near)
        {
            int kind = k % 3 == 0 ? 2 : 0;
            TowersOn(inner, k + 31, kind, 1.9f + k * 37 % 5 * 0.16f);
            if (kind == 2) BayPlaza(near, Rect.MinMaxRect(inner.center.x + 1.6f, inner.center.y + 1.6f, inner.xMax - 1.5f, inner.yMax - 1.5f), k);
        }

        /// A paved corner between towers: trees in stone beds you can sit on, and a low round fountain.
        void BayPlaza(Transform parent, Rect r, int seed)
        {
            var k = new Kit { Chart = true }; var stone = Sf("ashlar", "#CFC8BA"); var pave = Sf("slabs", seed % 2 == 0 ? "#C9C2B4" : "#A9ABAA"); var c = V(r.center.x, 0.05f, r.center.y);
            k.Box(pave, V(r.center.x, 0.03f, r.center.y), V(r.width, 0.06f, r.height));
            float rad = Mathf.Min(r.width, r.height) * 0.17f;
            k.Ring(stone, c, rad, 0.5f, 28); k.Ring(stone, c, rad - 0.35f, 0.5f, 28, 0, 360, true); k.Disc(Shapes.Mat(Shapes.Hex("#3E7F95"), 0.95f), c + Vector3.up * 0.38f, rad - 0.3f, 28);
            for (int i = 0; i < 28; i++) { float a0 = i * Mathf.PI / 14, a1 = (i + 1) * Mathf.PI / 14; Vector3 O(float a, float d) => c + V(Mathf.Cos(a) * d, 0.5f, Mathf.Sin(a) * d); k.Quad(stone, O(a0, rad), O(a0, rad - 0.35f), O(a1, rad - 0.35f), O(a1, rad), Vector2.zero, Vector2.up * 0.18f, new Vector2(0.4f, 0.18f), new Vector2(0.4f, 0)); }
            k.Cyl(stone, c, 0.35f, 1.1f, 14, true, 0.5f, 0.22f); k.Cyl(stone, c + Vector3.up * 1.1f, 0.25f, 0.16f, 18, true, 0.5f, 0.8f);
            foreach (int ex in new[] { -1, 1 })
                foreach (int ez in new[] { -1, 1 })
                {
                    var p = c + V(ex * (r.width / 2 - 2.6f), 0, ez * (r.height / 2 - 2.6f));
                    k.Block(stone, p, V(2.8f, 0.48f, 2.8f)); k.Box(Pt("#4A3A2C"), p + Vector3.up * 0.49f, V(2.2f, 0.03f, 2.2f));
                    k.Box(Sf("timber", "#8A6142"), p + V(-ex * 1.2f, 0.52f, 0), V(0.42f, 0.06f, 2.4f)); Plant(p + Vector3.up * 0.45f, 3.6f, 7, seed + ex * 2 + ez + 5);
                }
            k.Build(parent, "Plaza", true, true);
        }

        void OldTownBlock(Rect inner, int k, Transform near, Transform far)
        {
            BrickRow(near, far, inner, true, k);
            BrickRow(near, far, inner, false, k + 5);
            // A little courtyard with trees in the middle.
            var court = Rect.MinMaxRect(inner.xMin + 6, inner.center.y - 8, inner.xMax - 6, inner.center.y + 8);
            Look.Ground(near, court, 0.03f, Look.Lawn(0.5f), "Courtyard");
            int n = 0; for (float x = court.xMin + 5; x < court.xMax - 3; x += 12, n++) { var at = V(x, 0, court.center.y + (n % 2 == 0 ? 2.4f : -2.4f)); Plant(at, 3.2f, 6.5f, k + n); Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f)); }
            BayCourt(court, k);
        }

        /// Behind the shops: brick paths, tables under umbrellas, washing on the line, vegetable beds.
        void BayCourt(Rect r, int seed)
        {
            var f = OpenBay(r); var g = new Kit(); var brick = Sf("brick", "#A0664E"); g.Ground(brick, Rect.MinMaxRect(r.xMin, r.center.y - 0.8f, r.xMax, r.center.y + 0.8f), 0.04f); foreach (float x in new[] { r.xMin + r.width * 0.3f, r.xMin + r.width * 0.72f }) g.Ground(Sf("slabs", "#C2BBAC"), Rect.MinMaxRect(x - 3.4f, r.center.y - 4.6f, x + 3.4f, r.center.y + 4.6f), 0.045f); g.Build(root, "Court paths", false, true);
            f.Details.Add(k =>
            {
                var wood = Sf("timber", "#8A6142"); var iron = Pt("#2B2E33", 0.4f); string[] cloth = { "#E9E4DA", "#5E86A8", "#C4574A", "#E0B04A", "#7A9A6A", "#D9A5B4" }; int t = seed;
                foreach (float x in new[] { r.xMin + r.width * 0.3f, r.xMin + r.width * 0.72f }) foreach (int e in new[] { -1, 1 }) BayTable(k, V(x + e * 1.4f, 0.045f, r.center.y + e * 2.9f), t++ * 23, t % 3 == 0 ? null : t % 2 == 0 ? "#2F6B4A" : "#B8432F", "#8A6A48", t % 2 == 0);
                for (int l = 0; l < 2; l++) { float x0 = r.xMin + r.width * (l == 0 ? 0.42f : 0.82f), z = r.yMin + 2.2f; foreach (float x in new[] { x0, x0 + 6 }) { k.Cyl(iron, V(x, 0, z), 0.04f, 2.2f, 7); k.Box(iron, V(x, 2.15f, z), V(0.05f, 0.05f, 0.9f)); } foreach (float d in new[] { -0.35f, 0.35f }) { k.Tube(Pt("#E9E6DC"), V(x0, 2.17f, z + d), V(x0 + 6, 2.17f, z + d), 0.01f, 4, false); for (int i = 0; i < 5; i++) { float h = 0.6f + (i * 3 + seed + l) % 4 * 0.2f; k.Box(Sf("weave", cloth[(i * 2 + seed + (d > 0 ? 3 : 0)) % 6]), V(x0 + 0.8f + i * 1.1f, 2.15f - h / 2, z + d), V(0.55f + i % 3 * 0.15f, h, 0.02f)); } } }
                for (int i = 0; i < 4; i++) { float x = r.xMin + 2.2f + i * 2.6f, z = r.yMax - 2; k.Box(wood, V(x, 0.2f, z), V(2, 0.4f, 1.1f)); k.Box(Pt("#4A3626"), V(x, 0.405f, z), V(1.8f, 0.02f, 0.9f)); for (int j = 0; j < 5; j++) BayShrub(k, V(x - 0.7f + j * 0.35f, 0.38f, z + j % 2 * 0.3f - 0.15f), 0.18f, seed + i * 5 + j); }
                BayHedge(k, V(r.xMin + 13.5f, 0, r.yMax - 0.6f), V(r.xMax - 1, 0, r.yMax - 0.6f), 0.9f, 0.7f, seed); foreach (float x in new[] { r.xMin + 1, r.xMax - 1 }) BayLamp(k, V(x, 0, r.center.y + 1.6f), 90, false);
            });
            CloseFronts(f, new Kit { Chart = true }, "Bay court " + seed);
        }

        /// A wall-to-wall row of old brick shops with flats upstairs, facing the street.
        void BrickRow(Transform near, Transform far, Rect inner, bool north, int k)
        {
            var kit = new Kit { Chart = true }; var fronts = OpenBay(inner);
            RowOn(kit, fronts, inner, north, k + 17);
            CloseFronts(fronts, kit, "Bay row " + k);
        }

        void Containers(Transform parent, Rect yard, int seed)
        {
            string[] colors = { "#C2362F", "#2D6CDF", "#E0A32E", "#3E9E5C", "#6B7280", "#E06A2B", "#1E3A5F" };
            Look.Ground(parent, yard, 0.03f, Look.Asphalt(), "Yard");
            int n = 0; var kit = new Kit { Chart = true }; var bar = Pt("#C9CED2", 0.6f); var frame = Pt("#2B2F33", 0.4f);
            for (float x = yard.xMin + 1.6f; x < yard.xMax - 1.6f; x += 3.2f)
                for (float z = yard.yMin + 3.6f; z < yard.yMax - 3.4f; z += 7)
                {
                    if ((n++ + seed) % 5 == 0) continue;     // gaps between stacks
                    int stack = 1 + (n + seed) % 3;
                    for (int s = 0; s < stack; s++)
                    {
                        // Ribbed steel sides, a frame with corner castings, and locking bars on the doors.
                        var at = V(x, 1.35f + s * 2.62f, z); string hex = colors[(n * 3 + s + seed) % colors.Length];
                        kit.Box(Surf.Get("corrugated", hex), at, V(2.36f, 2.5f, 5.98f), 0, 0.5f, true, true);
                        foreach (int ex in new[] { -1, 1 })
                            foreach (int ez in new[] { -1, 1 })
                            {
                                kit.Box(Pt(hex, 0.3f), at + V(ex * 1.17f, 0, ez * 2.98f), V(0.12f, 2.6f, 0.12f));
                                foreach (int ey in new[] { -1, 1 }) kit.Box(frame, at + V(ex * 1.15f, ey * 1.24f, ez * 2.96f), V(0.18f, 0.13f, 0.19f), 0, 0.5f, true, true);
                            }
                        for (int b = 0; b < 4; b++) kit.Box(bar, at + V(-0.8f + b * 0.53f, 0, -3.02f), V(0.04f, 2.3f, 0.04f));
                        kit.Box(frame, at + V(0, 0, -3.0f), V(0.03f, 2.4f, 0.02f));
                    }
                    Solid(new Rect(x - 1.25f, z - 3.05f, 2.5f, 6.1f), stack * 2.62f, Shapes.Hex("#8A6A45"));
                }
            Sightline.Add(kit.Build(root, "Containers", true, true));
        }

        void MidBlock(Rect inner, int k, Transform near, Transform far)
        {
            // A mix of mid-rise towers, a shop row and parking, like Maple City.
            if (k % 3 == 0)
            {
                TowersOn(inner, k + 47, 5, 1.1f);
                // On Foundry Street the car dealership stands where the others have only parking.
                float from = inner.xMin + 2; if (Mathf.Abs(inner.xMin - BayAves[2]) < 12 && inner.Contains(new Vector2(inner.center.x, (BayStreetZ[1] + BayStreetZ[2]) / 2))) { PutTownLot("Silver Bay", V(inner.xMin + 21, 0, inner.yMin), 0); from = inner.xMin + 43.5f; }
                var lot = OpenBay(inner); BayParking(lot, Rect.MinMaxRect(from, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2), k); CloseFronts(lot, new Kit { Chart = true }, "Bay lot " + k);
            }
            else if (k % 3 == 1) TowersOn(inner, k + 47, 0, 1.15f);
            else { BrickRow(near, far, inner, false, k); BrickRow(near, far, inner, true, k + 9); }
        }

        void ParkingBlock(Rect r, Transform parent, string sign)
        {
            Look.Ground(parent, r, 0.03f, Look.Asphalt(), "Lot");
            Map.Add((r, MapLot, 2));
            Parking.Add(r);
            for (float x = r.xMin + 2.6f; x < r.xMax - 1; x += 2.8f)
            {
                Shapes.Box(parent, V(x, 0.045f, r.yMin + 3), V(0.12f, 0.01f, 5), White, "Bay");
                Shapes.Box(parent, V(x, 0.045f, r.yMax - 3), V(0.12f, 0.01f, 5), White, "Bay");
            }
            if (sign != null) Sign(V(r.xMin + 4, 2.4f, r.yMin + 0.4f), 180, sign, "#2D6CDF", 4.2f, 0.8f, parent);
        }

        static readonly Material BridgeConcrete = Surf.Get("concrete", "#A9A49A");

        void Deck(float z, float half, Transform parent)
        {
            float x0 = RiverW - 1, x1 = RiverE + 1; var k = new Kit { Chart = true }; var iron = Pt("#2F353B", 0.5f); var steel = Pt("#59626A", 0.45f);
            k.Box(BridgeConcrete, V((x0 + x1) / 2, -0.35f, z), V(x1 - x0, 0.7f, half * 2 + 0.8f), 0, 0.5f, true, true);
            // Girders and cross beams under the road, seen from the water.
            for (float g = -half + 1; g <= half - 0.9f; g += (half * 2 - 2) / 4) k.Box(steel, V((x0 + x1) / 2, -1.0f, z + g), V(x1 - x0, 0.7f, 0.3f), 0, 0.5f, true, true);
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 0.25f);
                k.Box(BridgeConcrete, V((x0 + x1) / 2, 0.22f, zz), V(x1 - x0, 0.44f, 0.4f), 0, 0.5f, true, true); foreach (float y in new[] { 0.62f, 0.86f, 1.12f }) k.Tube(iron, V(x0, y, zz), V(x1, y, zz), y > 1 ? 0.05f : 0.025f, 6, false);
                for (float x = x0 + 0.5f; x < x1; x += 2.2f) k.Box(iron, V(x, 0.78f, zz), V(0.08f, 0.72f, 0.12f));
                for (float x = x0 + 12; x < x1 - 6; x += 24) { k.Box(BridgeConcrete, V(x, 0.7f, zz), V(0.7f, 1.4f, 0.55f)); k.Cyl(iron, V(x, 1.4f, zz), 0.09f, 5.2f, 8, true, 0.5f, 0.06f); k.Tube(iron, V(x, 6.5f, zz), V(x, 6.9f, zz - side * 1.5f), 0.045f, 6); k.Cyl(iron, V(x, 6.62f, zz - side * 1.6f), 0.26f, 0.22f, 12, true, 0.5f, 0.08f); k.Dome(Shapes.Glow(Shapes.Hex("#FFE9BE")), V(x, 6.62f, zz - side * 1.6f), 0.2f, -0.14f, 10, 3); }
                Solids.Add(Rect.MinMaxRect(x0, zz - 0.2f, x1, zz + 0.2f));
            }
            k.Build(parent, "Deck", true, true);
        }

        void Seg(Transform parent, Vector3 a, Vector3 b, float thick, Material m, string name)
        {
            var d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            var s = Shapes.Box(parent, (a + b) / 2, V(thick, thick, d.magnitude), m, name);
            s.transform.rotation = Quaternion.LookRotation(d);
        }

        /// Called every frame: the rock over the tunnel hides while the camera is in or near it.
        void TickTunnel()
        {
            if (tunnelCap == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            var big = Rect.MinMaxRect(TunnelBox.xMin - 22, TunnelBox.yMin - 14, TunnelBox.xMax + 22, TunnelBox.yMax + 14);
            bool inside = big.Contains(new Vector2(p.x, p.z)) && p.y < 40;
            if (tunnelCap.activeSelf == inside) tunnelCap.SetActive(!inside);
        }

        // ---------- The businesses' buildings ----------

        /// A front door with a step and a lamp, and the spot where you stand to use it.
        void FrontDoor(BizSite s, Vector3 at, float yaw, Material frame)
        {
            var g = new GameObject(s.Name + " door").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            var glass = Shapes.Mat(Shapes.Hex("#24303E"), 0.92f);
            Shapes.Box(g, V(-0.5f, 1.2f, -0.06f), V(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(g, V(0.5f, 1.2f, -0.06f), V(0.96f, 2.4f, 0.08f), glass, "Door");
            Shapes.Box(g, V(0, 2.5f, -0.1f), V(2.3f, 0.16f, 0.18f), frame, "Frame");
            foreach (var x in new[] { -1.08f, 1.08f }) Shapes.Box(g, V(x, 1.25f, -0.1f), V(0.12f, 2.5f, 0.18f), frame, "Jamb");
            Shapes.Box(g, V(0, 0.05f, -0.8f), V(2.6f, 0.1f, 1.2f), Shapes.Mat(Shapes.Hex("#CFC9BF"), 0.2f), "Step");
            Shapes.Ball(g, V(1.5f, 2.3f, -0.25f), 0.18f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Lamp");
            s.Door = at;
            s.Stand = at + Quaternion.Euler(0, yaw, 0) * V(0, 0, -1.4f);
            s.Face = yaw;
        }

        // ---------- Dressing ----------

        void BayDressing()
        {
            Sign(V(BayW + 12, 3.4f, BridgeZ - 9), 90, "SILVER BAY", "#1F5F8F", 5, 1.2f);
            Pins.Add((new Vector2((BayW + BayE) / 2, 0), Shapes.Hex("#1F5F8F"), "Silver Bay"));
            Pins.Add((new Vector2(1060, -320), Shapes.Hex("#8A6A45"), "The Port"));
            Pins.Add((new Vector2(1060, 100), Shapes.Hex("#9C5A43"), "Old Town"));
            Pins.Add((new Vector2(1230, 230), Shapes.Hex("#2E3B4E"), "Financial District"));
            Pins.Add((new Vector2(1440, -320), Shapes.Hex("#C8102E"), "Arena District"));
            Pins.Add((new Vector2(1440, 120), Shapes.Hex("#5FAE6A"), "The Hills"));
            // Welcome billboards on the Bay Loop.
            Billboard(V(BayW - 8 - 5, 0, -200), 90, 3);
        }

        public string BayDistrict(Vector3 p)
        {
            if (p.z > NorthZ) return "Airport North";
            if (p.x < RiverE + 1) return Mathf.Abs(p.z - BridgeZ) < 12 ? "Bay Bridge" : Mathf.Abs(p.z - TunnelZ) < 12 ? "Tunnel Road" : "Silver River";
            if (TunnelBox.Contains(new Vector2(p.x, p.z))) return "Ridge Tunnel";
            if (p.z > BayN + 10) return "Fairway Country Club";
            if (Mathf.Abs(p.z - BayN) < 9 || Mathf.Abs(p.z - BayS) < 9 || Mathf.Abs(p.x - BayW) < 9 || Mathf.Abs(p.x - BayE) < 9) return "Bay Loop";
            var xs = new List<float> { BayW }; xs.AddRange(BayAves); xs.Add(BayE);
            var zs = new List<float> { BayS, BridgeZ, BayStreetZ[0], BayStreetZ[1], BayStreetZ[2], TunnelZ, BayStreetZ[3], BayStreetZ[4], BayN };
            int col = 0, row = 0;
            for (int i = 0; i + 1 < xs.Count; i++) if (p.x >= xs[i]) col = i;
            for (int i = 0; i + 1 < zs.Count; i++) if (p.z >= zs[i]) row = i;
            switch (BayKind(col, row))
            {
                case "port": return "Silver Bay · The Port";
                case "oldtown": return "Silver Bay · Old Town";
                case "fin": return "Silver Bay · Financial District";
                case "arena": return "Silver Bay · Arena District";
                case "hills": return "Silver Bay · The Hills";
                case "ridge": return "Cliff Ridge";
                default: return "Silver Bay · Midtown";
            }
        }
    }
}
