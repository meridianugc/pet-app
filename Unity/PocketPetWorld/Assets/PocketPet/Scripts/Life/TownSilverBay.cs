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
        };

        public static BizSite Site(string id) => System.Array.Find(BaySites, s => s.Id == id);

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
            if (col == 0 && (row == 3 || row == 4)) return "ridge";
            if (col <= 2 && row <= 1 || col == 0 && row == 2) return "port";
            if (col >= 5 && row <= 1) return "arena";
            if (col >= 1 && col <= 2 && row >= 2 && row <= 5 || col == 0 && row == 5) return "oldtown";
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
                case "arena": ParkingBlock(inner, near.transform, "ARENA PARKING"); break;
                default: MidBlock(inner, k, near.transform, far.transform); break;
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
            if (kind == 2) Plaza(near, Rect.MinMaxRect(inner.center.x + 1.6f, inner.center.y + 1.6f, inner.xMax - 1.5f, inner.yMax - 1.5f), k);
        }

        /// A paved corner between towers: trees in stone beds you can sit on, and a low round fountain.
        void Plaza(Transform parent, Rect r, int seed)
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
            for (float x = court.xMin + 5; x < court.xMax - 3; x += 12) Tree(V(x, 0, court.center.y), 2.6f, 5.5f);
        }

        /// A wall-to-wall row of old brick shops with flats upstairs, facing the street.
        void BrickRow(Transform near, Transform far, Rect inner, bool north, int k)
        {
            var kit = new Kit { Chart = true }; var fronts = OpenBay(inner);
            RowOn(kit, fronts, inner, north, k + 17);
            CloseFronts(fronts, kit, "Bay row " + k);
        }

        void PortBlock(Rect inner, int k, Transform near)
        {
            // A big warehouse and a container yard.
            var whRect = Rect.MinMaxRect(inner.xMin + 3, inner.center.y + 2, inner.xMax - 3, inner.yMax - 3);
            HallBody(root, whRect, 12, "corrugated", k % 2 == 0 ? "#6F7F8C" : "#8A7D6B", "#4A525C", k, "Warehouse");
            for (float x = whRect.xMin + 5; x < whRect.xMax - 4; x += 9)
                Shapes.Box(near, V(x, 2.4f, whRect.yMin - 0.12f), V(4.2f, 4.6f, 0.3f), Surf.Get("corrugated", "#C9CED8"), "Roll-up door");
            Solid(whRect, 12.6f, MapBlock);
            Containers(near, Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 3, inner.xMax - 3, inner.center.y - 3), k);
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
                ParkingBlock(Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2), near, null);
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

        // ---------- The river and its crossings ----------

        void River()
        {
            var water = Surf.Water("#2B6478", 0.35f);
            var deep = Shapes.Mat(Shapes.Hex("#2B5F84"), 0.2f);
            Look.Ground(root, Rect.MinMaxRect(RiverW, SandEdge, RiverE, World.yMax + 140), RiverY, water, "River");
            Look.Ground(root, Rect.MinMaxRect(RiverW, SandEdge, RiverE, World.yMax + 140), RiverY - 1.2f, deep, "River bed");
            Map.Add((Rect.MinMaxRect(RiverW, SandEdge, RiverE, World.yMax), MapWater, 2));
            var wall = Shapes.Mat(Shapes.Hex("#B7B0A2"), 0.15f);
            var cap = Shapes.Mat(Shapes.Hex("#D9D4CA"), 0.2f);
            foreach (var x in new[] { RiverW, RiverE })
            {
                float len = World.yMax + 140 - SandEdge, mid = (World.yMax + 140 + SandEdge) / 2;
                Shapes.Box(root, V(x, (RiverY - 1.4f) / 2, mid), V(0.8f, -RiverY + 1.4f, len), wall, "River wall");
                Shapes.Box(root, V(x, 0.08f, mid), V(1.1f, 0.16f, len), cap, "River wall cap");
                // A railing along the riverwalk.
                float rx = x + (x == RiverW ? -0.3f : 0.3f);
                Shapes.Box(root, V(rx, 1.0f, mid), V(0.07f, 0.07f, len), Pole, "Rail");
                for (float z = SandEdge + 2; z < World.yMax; z += 3)
                {
                    if (Mathf.Abs(z - BridgeZ) < 9 || Mathf.Abs(z - TunnelZ) < 8 || Mathf.Abs(z - CoastZ) < 8) continue;
                    Shapes.Box(root, V(rx, 0.5f, z), V(0.06f, 1.0f, 0.06f), Pole, "Rail post");
                }
            }
            // The water itself can't be walked or driven on, except over the bridges.
            float bh = 6 + Sidewalk + 0.3f, th = 5 + Sidewalk + 0.3f;
            float ch = 4.5f + Sidewalk + 0.3f;
            Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, SandEdge - 900, RiverE + 0.5f, CoastZ - ch));
            Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, CoastZ + ch, RiverE + 0.5f, BridgeZ - bh));
            Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, BridgeZ + bh, RiverE + 0.5f, TunnelZ - th));
            Solids.Add(Rect.MinMaxRect(RiverW - 0.5f, TunnelZ + th, RiverE + 0.5f, World.yMax));
            // Piers and cranes of the port on the east bank, south of the bridge.
            var pierMat = Shapes.Mat(Shapes.Hex("#8C857A"), 0.15f);
            for (float z = BayS + 6; z < BridgeZ - 22; z += 30)
            {
                Shapes.Box(root, V(RiverE - 14, -0.35f, z), V(26, 0.9f, 12), pierMat, "Pier");
                for (float px = RiverE - 25; px < RiverE; px += 6) Shapes.Cylinder(root, V(px, RiverY - 0.5f, z + 5), V(0.5f, 1.4f, 0.5f), pierMat, "Piling");
                Crane(V(RiverE - 16, 0.1f, z), (int)z);
            }
            Pins.Add((new Vector2((RiverW + RiverE) / 2, 160), MapWater, "Silver River"));
        }

        void Crane(Vector3 at, int seed)
        {
            var steel = Shapes.Mat(Shapes.Hex(seed % 2 == 0 ? "#D9443A" : "#E0A32E"), 0.3f);
            var g = new GameObject("Port crane").transform;
            g.SetParent(root, false);
            g.position = at;
            foreach (var (x, z) in new[] { (-4f, -4f), (4f, -4f), (-4f, 4f), (4f, 4f) }) Shapes.Box(g, V(x, 11, z), V(0.9f, 22, 0.9f), steel, "Leg");
            Shapes.Box(g, V(0, 22.4f, 0), V(9.5f, 1.4f, 9.5f), steel, "Frame");
            Shapes.Box(g, V(-10, 25, 0), V(46, 1.6f, 2.2f), steel, "Boom");
            Shapes.Box(g, V(6, 24.4f, 0), V(5, 3.6f, 4), Shapes.Mat(Shapes.Hex("#E9ECF2"), 0.3f), "Cab");
            Shapes.Cylinder(g, V(-24, 16, 0), V(0.05f, 8.4f, 0.05f), Pole, "Cable");
            Shapes.Box(g, V(-24, 7.4f, 0), V(2.5f, 0.6f, 6), Pole, "Spreader");
        }

        static readonly Material BridgeConcrete = Surf.Get("concrete", "#A9A49A");

        void Deck(float z, float half, Transform parent)
        {
            float x0 = RiverW - 1, x1 = RiverE + 1;
            Shapes.Box(parent, V((x0 + x1) / 2, -0.6f, z), V(x1 - x0, 1.2f, half * 2 + 0.8f), BridgeConcrete, "Deck");
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 0.25f);
                Shapes.Box(parent, V((x0 + x1) / 2, 0.45f, zz), V(x1 - x0, 0.9f, 0.3f), BridgeConcrete, "Parapet");
                Shapes.Box(parent, V((x0 + x1) / 2, 1.1f, zz), V(x1 - x0, 0.08f, 0.12f), Pole, "Top rail");
                Solids.Add(Rect.MinMaxRect(x0, zz - 0.2f, x1, zz + 0.2f));
            }
        }

        void Seg(Transform parent, Vector3 a, Vector3 b, float thick, Material m, string name)
        {
            var d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            var s = Shapes.Box(parent, (a + b) / 2, V(thick, thick, d.magnitude), m, name);
            s.transform.rotation = Quaternion.LookRotation(d);
        }

        /// The Bay Bridge: a real suspension bridge with two towers, main cables and hangers.
        void BayBridge()
        {
            var g = new GameObject("Bay Bridge").transform;
            g.SetParent(root, false);
            float half = 6 + Sidewalk, z = BridgeZ;
            Deck(z, half, g);
            var tower = Shapes.Mat(Shapes.Hex("#C0392B"), 0.35f);       // a classic red bridge
            var cable = Shapes.Mat(Shapes.Hex("#9E2F24"), 0.4f);
            float tw = RiverW + 30, te = RiverE - 30, top = 46, mid = (tw + te) / 2, sag = 9;
            foreach (var tx in new[] { tw, te })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float zz = z + side * (half + 1.3f);
                    Shapes.Box(g, V(tx, (top + RiverY) / 2, zz), V(2.0f, top - RiverY, 2.4f), tower, "Tower leg");
                }
                foreach (var y in new[] { 12f, 30f, top - 1 })
                    Shapes.Box(g, V(tx, y, z), V(1.8f, 1.8f, (half + 1.3f) * 2 + 2.4f), tower, "Tower beam");
                Shapes.Box(g, V(tx, RiverY + 0.2f, z), V(7, 2.2f, half * 2 + 8), BridgeConcrete, "Tower base");
                foreach (int side in new[] { -1, 1 }) Shapes.Ball(g, V(tx, top + 0.4f, z + side * (half + 1.3f)), 0.5f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Air light");
            }
            float CableY(float x)
            {
                if (x >= tw && x <= te) { float t = (x - mid) / (te - tw) * 2; return sag + (top - sag) * t * t; }
                if (x < tw) return Mathf.Lerp(1.4f, top, (x - (RiverW - 5)) / (tw - (RiverW - 5)));
                return Mathf.Lerp(top, 1.4f, (x - te) / ((RiverE + 5) - te));
            }
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 0.9f);
                Vector3 last = V(RiverW - 5, CableY(RiverW - 5), zz);
                for (float x = RiverW - 2; x <= RiverE + 5.01f; x += 3)
                {
                    var p = V(x, CableY(x), zz);
                    Seg(g, last, p, 0.45f, cable, "Main cable");
                    last = p;
                    if (x > RiverW + 1 && x < RiverE - 1 && Mathf.Abs(x - tw) > 1.5f && Mathf.Abs(x - te) > 1.5f && p.y > 1.6f)
                        Shapes.Cylinder(g, V(x, (p.y + 1.1f) / 2, zz), V(0.08f, (p.y - 1.1f) / 2, 0.08f), cable, "Hanger");
                }
                // Anchors on both banks.
                foreach (var ax in new[] { RiverW - 5, RiverE + 5 })
                    Shapes.Box(g, V(ax, 0.9f, zz + side * 0.6f), V(3.4f, 1.8f, 2.2f), BridgeConcrete, "Anchor");
            }
            Sign(V(RiverW - 4, 3.2f, z - half - 2.6f), 270, "BAY BRIDGE", "#9E2F24", 4.6f, 1.0f);
            Sign(V(RiverE + 12, 3.2f, z + half + 2.6f), 90, "WELCOME TO SILVER BAY", "#1F5F8F", 6.4f, 1.0f);
            Map.Add((Rect.MinMaxRect(RiverW, z - half, RiverE, z + half), Shapes.Hex("#C0392B"), 3));
            Pins.Add((new Vector2(mid, z - 14), Shapes.Hex("#C0392B"), "Bay Bridge"));
        }

        /// Tunnel Road's crossing: a green steel truss bridge.
        void TunnelBridge()
        {
            var g = new GameObject("Truss bridge").transform;
            g.SetParent(root, false);
            float half = 5 + Sidewalk, z = TunnelZ;
            Deck(z, half, g);
            var steel = Shapes.Mat(Shapes.Hex("#3F6E5A"), 0.35f);
            float x0 = RiverW + 1, x1 = RiverE - 1, h = 6.2f;
            foreach (int side in new[] { -1, 1 })
            {
                float zz = z + side * (half + 0.6f);
                Shapes.Box(g, V((x0 + x1) / 2, h, zz), V(x1 - x0 - 6, 0.5f, 0.5f), steel, "Top chord");
                Shapes.Box(g, V((x0 + x1) / 2, 0.3f, zz), V(x1 - x0, 0.5f, 0.5f), steel, "Bottom chord");
                int bays = Mathf.RoundToInt((x1 - x0) / 7.5f);
                float step = (x1 - x0) / bays;
                for (int i = 0; i <= bays; i++)
                {
                    float x = x0 + i * step;
                    float yTop = i == 0 || i == bays ? 0.3f : h;
                    if (i > 0 && i < bays) Shapes.Box(g, V(x, (h + 0.3f) / 2, zz), V(0.4f, h, 0.4f), steel, "Vertical");
                    if (i < bays)
                    {
                        float xn = x + step;
                        float yn = i + 1 == bays ? 0.3f : h;
                        Seg(g, V(x, i == 0 ? 0.3f : 0.3f, zz), V(xn, yn, zz), 0.35f, steel, "Diagonal");
                        if (i > 0) Seg(g, V(x, yTop, zz), V(xn, 0.3f, zz), 0.35f, steel, "Diagonal");
                    }
                }
            }
            for (float x = x0 + 9; x < x1 - 6; x += 12) Shapes.Box(g, V(x, h + 0.1f, z), V(0.4f, 0.4f, half * 2 + 1.2f), steel, "Top brace");
            Shapes.Box(g, V((RiverW + RiverE) / 2, RiverY - 0.4f, z), V(5, 2.4f, half * 2 + 4), BridgeConcrete, "Pier");
            Map.Add((Rect.MinMaxRect(RiverW, z - half, RiverE, z + half), Shapes.Hex("#3F6E5A"), 3));
        }

        /// Cliff Ridge, the rocky hill east of the river, and the Ridge Tunnel through it.
        /// The roof and the rock over the road hide while you're inside, so you can see your car.
        void CliffRidge()
        {
            var rock = Shapes.Mat(Shapes.Hex("#857A69"), 0.08f);
            var rock2 = Shapes.Mat(Shapes.Hex("#6F6657"), 0.08f);
            var green = Shapes.Mat(Shapes.Hex("#5F8F4E"), 0.05f);
            float x0 = BayW + 8.5f, x1 = BayAves[0] - 5 - Sidewalk - 0.4f;
            float zS = BayStreetZ[2] + 4.5f + Sidewalk + 0.4f, zN = BayStreetZ[3] - 4.5f - Sidewalk - 0.4f;
            float roadHalf = 5 + Sidewalk + 0.4f;
            var g = new GameObject("Cliff Ridge").transform;
            g.SetParent(root, false);
            // Two big rock masses either side of the road, with grass on their shoulders.
            foreach (var (zc, rz) in new[] { ((zS + TunnelZ - roadHalf) / 2, (TunnelZ - roadHalf - zS) / 2), ((TunnelZ + roadHalf + zN) / 2, (zN - TunnelZ - roadHalf) / 2) })
            {
                var b = Shapes.Ball(g, V((x0 + x1) / 2, 0, zc), 1, rock, "Ridge");
                b.transform.localScale = V(x1 - x0, 48, rz * 2);
                var t = Shapes.Ball(g, V((x0 + x1) / 2 + 3, 10, zc), 1, green, "Ridge top");
                t.transform.localScale = V((x1 - x0) * 0.8f, 30, rz * 1.6f);
                Solids.Add(Rect.MinMaxRect(x0, zc - rz, x1, zc + rz));
                Map.Add((Rect.MinMaxRect(x0, zc - rz, x1, zc + rz), Shapes.Hex("#7A8F5E"), 3));
                for (int i = 0; i < 5; i++)
                    Catalog.Spawn(g, new[] { "Rock_Medium_" + (1 + i % 3), "Rock_Medium_1" }, V(x0 + 6 + i * 11, 0, zc + (i % 2 == 0 ? rz - 2 : -rz + 2)), i * 70, V(5, 4, 5), true, "Boulder");
                for (int i = 0; i < 4; i++)
                    Catalog.Spawn(g, new[] { "Pine_" + (1 + i % 5), "Pine_1" }, V(x0 + 10 + i * 13, 17, zc + (i % 2 == 0 ? 3 : -4)), i * 40, V(4, 9, 4), true, "Pine");
            }
            // The tunnel: walls with lights, a roof, and portals at both ends.
            var wall = Shapes.Mat(Shapes.Hex("#C9C3B6"), 0.2f);
            float tx0 = TunnelBox.xMin, tx1 = TunnelBox.xMax, wallZ = 5 + Sidewalk + 0.15f;
            foreach (int side in new[] { -1, 1 })
            {
                Shapes.Box(g, V((tx0 + tx1) / 2, 3.2f, TunnelZ + side * wallZ), V(tx1 - tx0, 6.4f, 0.3f), wall, "Tunnel wall");
                Shapes.Box(g, V((tx0 + tx1) / 2, 5.4f, TunnelZ + side * (wallZ - 0.2f)), V(tx1 - tx0, 0.12f, 0.1f), Shapes.Glow(Shapes.Hex("#FFD9A0")), "Tunnel light");
                Solids.Add(Rect.MinMaxRect(tx0, TunnelZ + side * wallZ - 0.2f, tx1, TunnelZ + side * wallZ + 0.2f));
            }
            var cap = new GameObject("Tunnel roof").transform;
            cap.SetParent(g, false);
            Shapes.Box(cap, V((tx0 + tx1) / 2, 6.7f, TunnelZ), V(tx1 - tx0, 0.6f, wallZ * 2 + 0.6f), wall, "Roof");
            var over = Shapes.Ball(cap, V((tx0 + tx1) / 2, 7.0f, TunnelZ), 1, rock2, "Rock over the tunnel");
            over.transform.localScale = V(tx1 - tx0 + 6, 26, (roadHalf + 6) * 2);
            tunnelCap = cap.gameObject;
            foreach (var px in new[] { tx0, tx1 })
            {
                Shapes.Box(g, V(px, 7.6f, TunnelZ), V(1.4f, 2.4f, wallZ * 2 + 3), BridgeConcrete, "Portal");
                foreach (int side in new[] { -1, 1 }) Shapes.Box(g, V(px, 3.2f, TunnelZ + side * (wallZ + 0.9f)), V(1.4f, 6.4f, 1.6f), BridgeConcrete, "Portal side");
                Sign(V(px + (px == tx0 ? -0.75f : 0.75f), 7.6f, TunnelZ), px == tx0 ? 270 : 90, "RIDGE TUNNEL", "#3A3F4C", 5.4f, 0.9f, g);
            }
            Pins.Add((new Vector2((x0 + x1) / 2, TunnelZ), Shapes.Hex("#857A69"), "Ridge Tunnel"));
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

        // ---------- Fairway Country Club ----------

        void Golf()
        {
            var area = Rect.MinMaxRect(BayW + 4, BayN + 8 + 4, BayE - 4, NorthZ - 6);
            var fair = Shapes.Mat(Shapes.Hex("#7CC36B"), 0.1f);
            var rough = Shapes.Mat(Shapes.Hex("#5E9E50"), 0.08f);
            var sand = Surf.Get("sand", "#E8D9A8", 1, true);
            var green = Shapes.Mat(Shapes.Hex("#9BE07F"), 0.12f);
            var water = Surf.Water("#2C7C96", 0.4f);
            Look.Ground(root, area, 0.01f, Look.Lawn(0.25f), "Club rough");
            Map.Add((area, MapPark, 2));
            var rng = new System.Random(5);
            // Nine holes in a row on both sides of Exchange Avenue.
            for (int h = 0; h < 9; h++)
            {
                bool west = h < 5;
                float x = west ? area.xMin + 30 + h * 62 : GolfAve + 40 + (h - 5) * 70;
                if (!west && x > area.xMax - 25) continue;
                var fw = Shapes.Ball(root, V(x, 0.0f, area.center.y), 1, fair, "Fairway");
                fw.transform.localScale = V(26, 0.1f, area.height * 0.78f);
                var gr = Shapes.Ball(root, V(x + 4, 0.03f, area.yMax - 22), 1, green, "Green");
                gr.transform.localScale = V(18, 0.1f, 14);
                Shapes.Cylinder(root, V(x + 4, 1.4f, area.yMax - 22), V(0.04f, 1.4f, 0.04f), Pole, "Flag pole");
                Shapes.Box(root, V(x + 4.45f, 2.5f, area.yMax - 22), V(0.8f, 0.5f, 0.03f), Shapes.Mat(Shapes.Hex(h % 2 == 0 ? "#E5484D" : "#F2C14E"), 0.2f), "Flag");
                var bunker = Shapes.Ball(root, V(x - 10, 0.02f, area.yMax - 34 - (float)rng.NextDouble() * 10), 1, sand, "Bunker");
                bunker.transform.localScale = V(9, 0.1f, 6);
                if (h % 3 == 1)
                {
                    var pond = Shapes.Ball(root, V(x + 14, 0.03f, area.center.y - 8), 1, water, "Pond");
                    pond.transform.localScale = V(16, 0.1f, 22);
                }
                Shapes.Box(root, V(x, 0.05f, area.yMin + 14), V(5, 0.1f, 4), rough, "Tee box");
                for (int t = 0; t < 3; t++) Tree(V(x + (t % 2 == 0 ? -20 : 20), 0, area.yMin + 30 + t * 45 + (float)rng.NextDouble() * 10), 3.2f, 7.5f);
            }
            // The clubhouse on Exchange Avenue.
            var site = Site("golf");
            var cream = Shapes.Mat(Shapes.Hex("#F1EADB"), 0.2f);
            var roof = Shapes.Mat(Shapes.Hex("#2F4A3A"), 0.25f);
            var foot = Rect.MinMaxRect(GolfAve + 5 + Sidewalk + 0.6f, BayN + 30, GolfAve + 50, BayN + 62);
            Shapes.Box(root, V(foot.center.x, 3.6f, foot.center.y), V(foot.width, 7.2f, foot.height), cream, "Clubhouse");
            var rf = Shapes.Box(root, V(foot.center.x, 8.4f, foot.center.y), V(foot.width + 1.6f, 2.4f, foot.height + 1.6f), roof, "Clubhouse roof");
            for (float z = foot.yMin + 3; z < foot.yMax - 2; z += 4)
                Shapes.Box(root, V(foot.xMin - 0.05f, 3.2f, z), V(0.1f, 2.6f, 2.2f), Shapes.Mat(Shapes.Hex("#2A3442"), 0.9f), "Window");
            Solid(foot, 9.6f, MapBlock);
            FrontDoor(site, V(foot.xMin, 0, foot.center.y), 90, Shapes.Mat(Shapes.Hex("#2F4A3A"), 0.4f));
            Sign(V(foot.xMin - 0.1f, 6.2f, foot.center.y), 270, "FAIRWAY COUNTRY CLUB", site.Color, 9, 1.1f);
            site.Foot = foot;
            ParkingBlock(Rect.MinMaxRect(foot.xMin, foot.yMax + 4, foot.xMax, foot.yMax + 28), root, null);
            for (int i = 0; i < 4; i++) Catalog.Spawn(root, new[] { "kart-oobi", "sedan" }, V(foot.xMax - 6 - i * 3, 0, foot.yMin - 3), 0, V(1.4f, 0, 2.4f), true, "Golf cart");
            Pins.Add((new Vector2(GolfAve + 120, area.center.y), MapPark, "Fairway CC"));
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
            Billboard(V(BayE + 8 + 5, 0, 100), 270, 5);
        }

        public string BayDistrict(Vector3 p)
        {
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
