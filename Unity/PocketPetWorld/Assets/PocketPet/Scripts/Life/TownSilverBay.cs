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
            if (site != null) { BizBlock(site, inner, near.transform, far.transform, row == 0); far.SetActive(false); return; }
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

        /// Glass towers on a stone podium. Facade towers are one cheap mesh, so they stay up
        /// from anywhere in the city: that's the skyline you see from the bridge.
        void FinBlock(Rect inner, int k, Transform near)
        {
            var boxes = new List<(Vector3, Vector3)>();
            int n = 2 + k % 2;
            float w = inner.width, d = inner.height;
            var stone = Shapes.Mat(Shapes.Hex("#CFC8BB"), 0.25f);
            var lobbyGlass = Shapes.Mat(Shapes.Hex("#2E3B4E"), 0.92f);
            for (int i = 0; i < n; i++)
            {
                float tw = n == 2 ? w * 0.42f : w * 0.3f, td = d * (i % 2 == 0 ? 0.55f : 0.46f);
                float cx = inner.xMin + w * (n == 2 ? 0.26f + i * 0.48f : 0.18f + i * 0.32f), cz = inner.center.y + (i % 2 == 0 ? d * 0.12f : -d * 0.1f);
                float h = 64 + ((k * 37 + i * 53) % 9) * 13;      // 64 to 168 m, like a real downtown
                tw = Mathf.Round(tw / Facade.Bay) * Facade.Bay; td = Mathf.Round(td / Facade.Bay) * Facade.Bay;
                boxes.Add((V(cx, 6 + h / 2, cz), V(tw, h, td)));
                if (h > 120) boxes.Add((V(cx, 6 + h + 8, cz), V(tw * 0.6f, 16, td * 0.6f)));   // a setback crown
                // Podium with a glass lobby on the street.
                Shapes.Box(root, V(cx, 3, cz), V(tw + 3, 6, td + 3), stone, "Podium");
                Shapes.Box(near, V(cx, 2.4f, cz - (td + 3) / 2 - 0.05f), V(tw * 0.7f, 3.8f, 0.1f), lobbyGlass, "Lobby glass");
                var foot = new Rect(cx - (tw + 3) / 2, cz - (td + 3) / 2, tw + 3, td + 3);
                Solid(foot, 6 + h, MapBlock);
                if ((k + i) % 2 == 0)
                {
                    var (name, color) = BaySigns[(k * 3 + i) % BaySigns.Length];
                    Sign(V(cx, 5.2f, foot.yMin - 0.1f), 180, (name + " TOWER").ToUpper(), color, 7f, 0.9f, near);
                }
            }
            Facade.Build(root, "Bay towers", boxes);
            // A strip of trees and benches along the south sidewalk.
            for (float x = inner.xMin + 6; x < inner.xMax - 4; x += 14) Tree(V(x, 0, inner.yMin + 1.4f), 2.2f, 5f);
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

        /// Old brick shops with awnings, two stories, facing the street.
        void BrickRow(Transform near, Transform far, Rect inner, bool north, int k)
        {
            float z = north ? inner.yMax - 6 : inner.yMin + 6;
            var front = north ? Vector3.forward : Vector3.back;
            int count = Mathf.Max(1, Mathf.FloorToInt(inner.width / 11.5f));
            float step = inner.width / count;
            string[] bricks = { "#8E4B3A", "#9C5A43", "#7A3F33", "#A8664B", "#6E4B3A", "#B07050" };
            for (int i = 0; i < count; i++)
            {
                var at = V(inner.xMin + step * (i + 0.5f), 0, z);
                float h = 7 + ((k + i) % 3) * 1.6f;
                var brick = Shapes.Mat(Shapes.Hex(bricks[(k + i) % bricks.Length]), 0.12f);
                Shapes.Box(root, at + V(0, h / 2, 0), V(step - 0.6f, h, 11), brick, "Brick shop");
                Shapes.Box(far, at + V(0, h / 2, 0), V(0.1f, 0.1f, 0.1f), brick, "Far");
                var glass = Shapes.Mat(Shapes.Hex("#2A3442"), 0.92f);
                Shapes.Box(near, at + front * 5.52f + V(0, 1.6f, 0), V(step - 3, 2.6f, 0.06f), glass, "Shop window");
                // Upstairs windows.
                for (float wx = -step / 2 + 2; wx < step / 2 - 1.5f; wx += 2.6f)
                    Shapes.Box(near, at + front * 5.52f + V(wx + 0.6f, h - 2.2f, 0), V(1.2f, 1.6f, 0.06f), glass, "Window");
                Shapes.Box(near, at + front * 5.6f + V(0, h + 0.15f, 0), V(step - 0.4f, 0.3f, 0.5f), Shapes.Mat(Shapes.Hex("#E9E1D0"), 0.2f), "Cornice");
                var (name, color) = BaySigns[(k + i) % BaySigns.Length];
                var awning = Shapes.Mat(Shapes.Hex(color), 0.3f);
                var aw = Shapes.Box(near, at + front * 6.3f + V(0, 3.25f, 0), V(step - 2.2f, 0.12f, 1.6f), awning, "Awning");
                aw.transform.rotation = Quaternion.Euler(north ? -12 : 12, 0, 0);
                Sign(at + front * 5.58f + V(0, 3.9f, 0), Quaternion.LookRotation(front).eulerAngles.y, name, color, Mathf.Min(6f, step - 3), 0.8f, near);
                Solid(new Rect(at.x - step / 2 + 0.3f, at.z - 5.5f, step - 0.6f, 11), h, MapBlock);
            }
        }

        void PortBlock(Rect inner, int k, Transform near)
        {
            // A big warehouse and a container yard.
            var tin = Shapes.Mat(Shapes.Hex(k % 2 == 0 ? "#6F7F8C" : "#8A7D6B"), 0.2f);
            var whRect = Rect.MinMaxRect(inner.xMin + 3, inner.center.y + 2, inner.xMax - 3, inner.yMax - 3);
            Shapes.Box(root, V(whRect.center.x, 6, whRect.center.y), V(whRect.width, 12, whRect.height), tin, "Warehouse");
            Shapes.Box(root, V(whRect.center.x, 12.3f, whRect.center.y), V(whRect.width + 0.6f, 0.6f, whRect.height + 0.6f), Shapes.Mat(Shapes.Hex("#4A525C"), 0.3f), "Roof");
            for (float x = whRect.xMin + 5; x < whRect.xMax - 4; x += 9)
                Shapes.Box(near, V(x, 2.4f, whRect.yMin - 0.05f), V(4.2f, 4.6f, 0.12f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.4f), "Roll-up door");
            Solid(whRect, 12.6f, MapBlock);
            Containers(near, Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 3, inner.xMax - 3, inner.center.y - 3), k);
        }

        void Containers(Transform parent, Rect yard, int seed)
        {
            string[] colors = { "#C2362F", "#2D6CDF", "#E0A32E", "#3E9E5C", "#6B7280", "#E06A2B", "#1E3A5F" };
            Look.Ground(parent, yard, 0.03f, Look.Asphalt(), "Yard");
            int n = 0;
            for (float x = yard.xMin + 1.6f; x < yard.xMax - 1.6f; x += 3.2f)
                for (float z = yard.yMin + 3.6f; z < yard.yMax - 3.4f; z += 7)
                {
                    if ((n++ + seed) % 5 == 0) continue;     // gaps between stacks
                    int stack = 1 + (n + seed) % 3;
                    for (int s = 0; s < stack; s++)
                        Shapes.Box(root, V(x, 1.3f + s * 2.62f, z), V(2.44f, 2.6f, 6.06f), Shapes.Mat(Shapes.Hex(colors[(n * 3 + s + seed) % colors.Length]), 0.25f), "Container");
                    Solid(new Rect(x - 1.25f, z - 3.05f, 2.5f, 6.1f), stack * 2.62f, Shapes.Hex("#8A6A45"));
                }
        }

        void HillsBlock(Rect inner, int k, Transform near, Transform far)
        {
            string[] types = { "building-type-a", "building-type-b", "building-type-c", "building-type-d", "building-type-f", "building-type-h", "building-type-k", "building-type-o" };
            // Bigger homes on wide lots, front lawns, trees and driveways.
            int per = Mathf.Max(2, Mathf.FloorToInt(inner.width / 18));
            float step = inner.width / per;
            for (int side = 0; side < 2; side++)
            {
                bool north = side == 1;
                float z = north ? inner.yMax - 9 : inner.yMin + 9;
                for (int i = 0; i < per; i++)
                {
                    var at = V(inner.xMin + step * (i + 0.5f), 0, z);
                    var b = Catalog.Spawn(near, new[] { types[(k + i + side * 3) % types.Length], "building-type-a" }, at, Quaternion.LookRotation(north ? Vector3.forward : Vector3.back).eulerAngles.y + FrontYaw, V(10, 11, 10), true, "Hills home");
                    var bounds = Catalog.LocalBounds(root, b.transform);
                    var rr = new Rect(bounds.min.x + 0.3f, bounds.min.z + 0.3f, bounds.size.x - 0.6f, bounds.size.z - 0.6f);
                    Solid(rr, bounds.max.y, MapBlock);
                    Shapes.Box(far, at + V(0, 3.5f, 0), V(9, 7, 9), Shapes.Mat(Shapes.Hex("#D8CFC0"), 0.2f), "Far home");
                    var drive = north ? new Rect(at.x + 3.4f, rr.yMax, 3, inner.yMax - rr.yMax) : new Rect(at.x + 3.4f, inner.yMin, 3, rr.yMin - inner.yMin);
                    Look.Ground(near, drive, 0.025f, Look.Concrete(0.5f), "Driveway");
                    Tree(at + V(-step / 2 + 2.5f, 0, north ? 6 : -6), 2.8f, 6.2f);
                }
            }
        }

        void MidBlock(Rect inner, int k, Transform near, Transform far)
        {
            // A mix of mid-rise towers, a shop row and parking, like Maple City.
            float qx = inner.width / 4, qz = inner.height / 4;
            float big = Mathf.Min(inner.width / 2, inner.height / 2) - 3;
            var spots = new List<(Vector3, Vector3, float)>();
            if (k % 3 == 0)
            {
                spots.Add((V(inner.xMin + qx, 0, inner.yMax - qz), Vector3.forward, big));
                spots.Add((V(inner.xMax - qx, 0, inner.yMax - qz), Vector3.forward, big * 0.85f));
                ParkingBlock(Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2), near, null);
            }
            else
            {
                BrickRow(near, far, inner, false, k);
                spots.Add((V(inner.center.x, 0, inner.yMax - qz), Vector3.forward, big));
            }
            int n = 0;
            foreach (var (at, front, size) in spots)
            {
                float yaw = Quaternion.LookRotation(front).eulerAngles.y + FrontYaw;
                var b = Catalog.Spawn(near, new[] { Towers[(k + n) % Towers.Length], "building-skyscraper-a" }, at, yaw, V(size, 0, size), true, "Tower");
                var bounds = Catalog.LocalBounds(root, b.transform);
                Solid(new Rect(bounds.min.x + 0.3f, bounds.min.z + 0.3f, bounds.size.x - 0.6f, bounds.size.z - 0.6f), bounds.max.y, MapBlock);
                Catalog.Spawn(far, new[] { LowTowers[(k + n) % LowTowers.Length], "low-detail-building-a" }, at, yaw, V(size, 0, size), true, "Tower far");
                n++;
            }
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
            var water = Shapes.Mat(Shapes.Hex("#3E86B5"), 0.92f);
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

        static readonly Material BridgeConcrete = Shapes.Mat(Shapes.Hex("#A9A49A"), 0.2f);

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
            var sand = Shapes.Mat(Shapes.Hex("#E8D9A8"), 0.05f);
            var green = Shapes.Mat(Shapes.Hex("#9BE07F"), 0.12f);
            var water = Shapes.Mat(Shapes.Hex("#4FA3D6"), 0.9f);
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

        void BizBlock(BizSite s, Rect inner, Transform near, Transform far, bool faceNorth)
        {
            var color = Shapes.Hex(s.Color);
            var accent = Shapes.Mat(color, 0.35f);
            float frontZ = faceNorth ? inner.yMax - 4 : inner.yMin + 4;
            float yaw = faceNorth ? 180 : 0;              // door yaw: which way you face to walk in
            float sgn = faceNorth ? 1 : -1;                // toward the street
            float cx = inner.center.x;
            Rect foot; float top;
            var glass = Shapes.Mat(Shapes.Hex("#2A3442"), 0.92f);
            switch (s.Style)
            {
                case "tower": case "bank": case "news":
                {
                    float tw = Mathf.Round(inner.width * 0.52f / 3) * 3, td = Mathf.Round(inner.height * 0.5f / 3) * 3;
                    float cz = faceNorth ? frontZ - td / 2 - 3 : frontZ + td / 2 + 3;
                    float h = s.Style == "bank" ? 132 : s.Style == "news" ? 76 : 96;
                    Facade.Build(root, s.Name + " tower", new List<(Vector3, Vector3)> { (V(cx, 8 + h / 2, cz), V(tw, h, td)) });
                    var baseMat = s.Style == "bank" ? Shapes.Mat(Shapes.Hex("#E6DFCF"), 0.25f) : Shapes.Mat(Shapes.Hex("#D9DDE4"), 0.3f);
                    Shapes.Box(root, V(cx, 4, cz), V(tw + 6, 8, td + 6), baseMat, "Base");
                    Shapes.Box(near, V(cx, 3, cz + sgn * ((td + 6) / 2 + 0.03f)), V(tw - 2, 4.6f, 0.08f), glass, "Lobby glass");
                    if (s.Style == "bank")
                        for (int i = 0; i < 6; i++) Shapes.Cylinder(near, V(cx - 10 + i * 4, 3.6f, cz + sgn * ((td + 6) / 2 + 1.4f)), V(0.9f, 3.6f, 0.9f), baseMat, "Column");
                    if (s.Style == "news")
                    {
                        foreach (var dx in new[] { -5f, 3f })
                        {
                            var dish = Shapes.Cylinder(root, V(cx + dx, 8 + h + 2.4f, cz), V(4, 0.25f, 4), Shapes.Mat(Shapes.Hex("#E9ECF2"), 0.4f), "Satellite dish");
                            dish.transform.rotation = Quaternion.Euler(-35, 20, 0);
                        }
                        Shapes.Box(root, V(cx + 9, 8 + h + 9, cz), V(0.5f, 18, 0.5f), Pole, "Mast");
                        Shapes.Ball(root, V(cx + 9, 8 + h + 18.3f, cz), 0.5f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Mast light");
                    }
                    foot = new Rect(cx - (tw + 6) / 2, cz - (td + 6) / 2, tw + 6, td + 6); top = 8 + h;
                    frontZ = cz + sgn * (td + 6) / 2;
                    Sign(V(cx, 6.6f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, s.Name.ToUpper(), s.Color, Mathf.Min(14, tw), 1.3f, near);
                    PlazaStrip(near, inner, faceNorth, foot);
                    break;
                }
                case "warehouse":
                {
                    float w = inner.width - 8, d = inner.height * 0.55f;
                    float cz = faceNorth ? frontZ - d / 2 : frontZ + d / 2;
                    var tin = Shapes.Mat(Shapes.Hex(s.Id == "brewery" ? "#7A4A2E" : "#E9E4DA"), 0.2f);
                    Shapes.Box(root, V(cx, 6, cz), V(w, 12, d), tin, "Warehouse");
                    Shapes.Box(root, V(cx, 12.3f, cz), V(w + 0.6f, 0.6f, d + 0.6f), accent, "Roof trim");
                    Shapes.Box(near, V(cx, 10.6f, cz + sgn * (d / 2 + 0.05f)), V(w, 1.4f, 0.1f), accent, "Stripe");
                    for (float x = cx - w / 2 + 14; x < cx + w / 2 - 4; x += 8)
                        Shapes.Box(near, V(x, 2.4f, cz + sgn * (d / 2 + 0.05f)), V(4.4f, 4.8f, 0.12f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.4f), "Dock door");
                    if (s.Id == "brewery")
                    {
                        // Copper tanks out front and a taproom patio.
                        for (int i = 0; i < 3; i++) Shapes.Cylinder(near, V(cx + w / 2 - 6 - i * 4.2f, 4.2f, cz + sgn * (d / 2 + 3)), V(3.2f, 4.2f, 3.2f), Shapes.Mat(Shapes.Hex("#B87333"), 0.8f), "Brew tank");
                        for (int i = 0; i < 3; i++) Catalog.Spawn(near, new[] { "tableRound" }, V(cx - w / 2 + 8 + i * 4, 0, cz + sgn * (d / 2 + 4)), 0, V(1.4f, 0.8f, 1.4f), true, "Patio table");
                    }
                    else
                        for (int i = 0; i < 3; i++) Catalog.Spawn(near, new[] { "truck", "delivery" }, V(cx - w / 2 + 18 + i * 8, 0, cz + sgn * (d / 2 + 5)), faceNorth ? 0 : 180, V(2.6f, 0, 7), true, "Truck");
                    foot = new Rect(cx - w / 2, cz - d / 2, w, d); top = 12.6f;
                    frontZ = cz + sgn * d / 2;
                    Sign(V(cx - w / 2 + 7, 8.4f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, s.Name.ToUpper(), s.Color, 11, 1.4f, near);
                    ParkingBlock(faceNorth ? Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, foot.yMin - 3) : Rect.MinMaxRect(inner.xMin + 2, foot.yMax + 3, inner.xMax - 2, inner.yMax - 2), near, null);
                    // Door on the front, left of the docks.
                    FrontDoor(s, V(cx - w / 2 + 5, 0, frontZ), yaw, accent);
                    Solid(foot, top, MapBlock);
                    s.Foot = foot;
                    Pins.Add((new Vector2(cx, cz), color, s.Name));
                    return;
                }
                case "yard":
                {
                    // A fenced construction yard with a site office, a tower crane and equipment.
                    var fence = Shapes.Mat(Shapes.Hex("#8C9199"), 0.4f);
                    var yard = Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.yMax - 2);
                    Look.Ground(near, yard, 0.03f, Look.Dirt(0.4f), "Yard dirt");
                    float w = 22, d = 10;
                    float cz = faceNorth ? frontZ - d / 2 : frontZ + d / 2;
                    Shapes.Box(root, V(cx - 10, 3, cz), V(w, 6, d), Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.2f), "Site office");
                    Shapes.Box(near, V(cx - 10, 4.9f, cz + sgn * (d / 2 + 0.05f)), V(w, 1.0f, 0.08f), accent, "Stripe");
                    foot = new Rect(cx - 10 - w / 2, cz - d / 2, w, d); top = 6;
                    frontZ = cz + sgn * d / 2;
                    // Tower crane.
                    var crane = Shapes.Mat(color, 0.35f);
                    var cAt = V(cx + 18, 0, inner.center.y);
                    Shapes.Box(root, cAt + V(0, 20, 0), V(1.8f, 40, 1.8f), crane, "Crane mast");
                    Shapes.Box(root, cAt + V(-8, 40.6f, 0), V(44, 1.2f, 1.2f), crane, "Jib");
                    Shapes.Box(root, cAt + V(9, 39.2f, 0), V(5, 3, 3), Shapes.Mat(Shapes.Hex("#555B66"), 0.3f), "Counterweight");
                    Shapes.Cylinder(root, cAt + V(-24, 30, 0), V(0.04f, 10, 0.04f), Pole, "Hook line");
                    Solids.Add(new Rect(cAt.x - 1.2f, cAt.z - 1.2f, 2.4f, 2.4f));
                    Catalog.Spawn(near, new[] { "tractor-shovel", "tractor" }, V(cx + 6, 0, inner.center.y - sgn * 8), 90, V(2.6f, 0, 5), true, "Excavator");
                    Catalog.Spawn(near, new[] { "truck-flat", "truck" }, V(cx - 14, 0, inner.center.y - sgn * 10), 90, V(2.6f, 0, 7), true, "Flatbed");
                    for (int i = 0; i < 4; i++) Shapes.Box(near, V(cx - 4 + i * 2.4f, 0.4f + (i % 2) * 0.4f, inner.center.y + sgn * 12), V(2.2f, 0.8f + (i % 2) * 0.8f, 6), Shapes.Mat(Shapes.Hex("#C9A57A"), 0.1f), "Lumber");
                    foreach (int side in new[] { -1, 1 }) Shapes.Box(near, V(side < 0 ? yard.xMin : yard.xMax, 1.1f, yard.center.y), V(0.08f, 2.2f, yard.height), fence, "Fence");
                    Shapes.Box(near, V(yard.center.x, 1.1f, faceNorth ? yard.yMin : yard.yMax), V(yard.width, 2.2f, 0.08f), fence, "Fence");
                    Sign(V(cx - 10, 7.4f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, "KEYSTONE CONSTRUCTION", s.Color, 10, 1.2f, near);
                    break;
                }
                case "storage":
                {
                    // Rows of roll-up units and a small office.
                    var unitWall = Shapes.Mat(Shapes.Hex("#E4E1DA"), 0.15f);
                    var doorMat = Shapes.Mat(color, 0.4f);
                    for (int r = 0; r < 3; r++)
                    {
                        float z = inner.yMin + 14 + r * 16;
                        if (z > inner.yMax - 6) break;
                        Shapes.Box(root, V(cx + 5, 1.6f, z), V(inner.width - 18, 3.2f, 6), unitWall, "Units");
                        for (float x = cx + 5 - (inner.width - 18) / 2 + 2; x < cx + 5 + (inner.width - 18) / 2 - 1; x += 3.4f)
                            foreach (int side in new[] { -1, 1 }) Shapes.Box(near, V(x, 1.2f, z + side * 3.03f), V(2.6f, 2.4f, 0.06f), doorMat, "Unit door");
                        Solid(new Rect(cx + 5 - (inner.width - 18) / 2, z - 3, inner.width - 18, 6), 3.2f, MapBlock);
                    }
                    float w = 10, d = 8;
                    float ox = inner.xMin + 7, cz = faceNorth ? frontZ - d / 2 : frontZ + d / 2;
                    Shapes.Box(root, V(ox, 2.5f, cz), V(w, 5, d), Shapes.Mat(Shapes.Hex("#F1EADB"), 0.2f), "Office");
                    foot = new Rect(ox - w / 2, cz - d / 2, w, d); top = 5;
                    frontZ = cz + sgn * d / 2;
                    cx = ox;
                    Sign(V(ox, 4.2f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, "LOCKBOX", s.Color, 6, 1.0f, near);
                    break;
                }
                case "arena":
                {
                    // Hawks Arena: a big oval bowl with a glass ring, a red roof and a giant screen.
                    float rx = inner.width / 2 - 4, rz = inner.height / 2 - 6;
                    var c = V(cx, 0, inner.center.y + (faceNorth ? -2 : 2));
                    var shell = Shapes.Cylinder(root, c + V(0, 9, 0), V(rx * 2, 9, rz * 2), Shapes.Mat(Shapes.Hex("#D9DDE4"), 0.35f), "Arena");
                    Shapes.Cylinder(root, c + V(0, 12, 0), V(rx * 2 + 0.6f, 2.2f, rz * 2 + 0.6f), Shapes.Mat(Shapes.Hex("#2A3442"), 0.92f), "Glass ring");
                    var dome = Shapes.Ball(root, c + V(0, 18, 0), 1, Shapes.Mat(color, 0.4f), "Roof");
                    dome.transform.localScale = V(rx * 2 - 2, 9, rz * 2 - 2);
                    var screen = Shapes.Box(near, c + V(0, 13, sgn * (rz + 0.5f)), V(18, 6, 0.4f), Shapes.Glow(Shapes.Hex("#FF4D5E")), "Big screen");
                    foot = new Rect(c.x - rx, c.z - rz, rx * 2, rz * 2); top = 27;
                    frontZ = c.z + sgn * rz;
                    Sign(V(cx, 6.5f, frontZ + sgn * 0.6f), faceNorth ? 0 : 180, "HAWKS ARENA", s.Color, 14, 1.6f, near);
                    // Solid: an inner box (roughly the oval).
                    Solids.Add(new Rect(c.x - rx * 0.92f, c.z - rz * 0.92f, rx * 1.84f, rz * 1.84f));
                    Roofs.Add((foot, top));
                    Map.Add((foot, color, 3));
                    FrontDoor(s, V(cx, 0, frontZ + sgn * 0.2f), yaw, accent);
                    s.Foot = foot;
                    Pins.Add((new Vector2(cx, c.z), color, s.Name));
                    return;
                }
                case "track":
                {
                    // Thunder Alley: an oval kart track with tire walls, a pit lane and a ticket hut.
                    var track = Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 14, inner.xMax - 3, inner.yMax - 3);
                    if (faceNorth) track = Rect.MinMaxRect(inner.xMin + 3, inner.yMin + 3, inner.xMax - 3, inner.yMax - 14);
                    Look.Ground(near, track, 0.03f, Look.Asphalt(), "Kart track");
                    var infield = Rect.MinMaxRect(track.xMin + 9, track.yMin + 9, track.xMax - 9, track.yMax - 9);
                    Look.Ground(near, infield, 0.04f, Look.Lawn(0.5f), "Infield");
                    var tire = Shapes.Mat(Shapes.Hex("#1B1B22"), 0.2f);
                    var red = Shapes.Mat(Shapes.Hex("#E5484D"), 0.3f);
                    int t = 0;
                    void TireWall(Rect r)
                    {
                        for (float x = r.xMin; x <= r.xMax; x += 1.4f) foreach (var z in new[] { r.yMin, r.yMax }) Shapes.Cylinder(near, V(x, 0.3f, z), V(0.7f, 0.3f, 0.7f), (t++ % 4 == 0) ? red : tire, "Tire");
                        for (float z = r.yMin + 1.4f; z < r.yMax; z += 1.4f) foreach (var x in new[] { r.xMin, r.xMax }) Shapes.Cylinder(near, V(x, 0.3f, z), V(0.7f, 0.3f, 0.7f), (t++ % 4 == 0) ? red : tire, "Tire");
                    }
                    TireWall(track); TireWall(infield);
                    Solids.Add(infield);
                    string[] karts = { "kart-oobi", "kart-oodi", "kart-ooli", "kart-oopi", "kart-oozi" };
                    for (int i = 0; i < 5; i++) Catalog.Spawn(near, new[] { karts[i] }, V(track.xMin + 6 + i * 3.2f, 0, track.yMin + 4.5f), 90, V(1.3f, 0, 2.2f), true, "Kart");
                    float w = 12, d = 7;
                    float cz = faceNorth ? frontZ - d / 2 : frontZ + d / 2;
                    Shapes.Box(root, V(cx, 2.5f, cz), V(w, 5, d), Shapes.Mat(Shapes.Hex("#1B1B22"), 0.2f), "Ticket hut");
                    Shapes.Box(near, V(cx, 4.4f, cz + sgn * (d / 2 + 0.05f)), V(w, 0.8f, 0.08f), accent, "Stripe");
                    foot = new Rect(cx - w / 2, cz - d / 2, w, d); top = 5;
                    frontZ = cz + sgn * d / 2;
                    // Checkered banner.
                    for (int i = 0; i < 10; i++) Shapes.Box(near, V(track.xMin + 4 + i * 0.6f, 4.2f, track.yMin + 0.4f), V(0.6f, 0.6f, 0.05f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#111111" : "#F4F4F0"), 0.2f), "Check");
                    Sign(V(cx, 6.0f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, "THUNDER ALLEY", s.Color, 8, 1.1f, near);
                    break;
                }
                default:   // store, drive, gym: a modern storefront
                {
                    float w = s.Style == "gym" ? inner.width - 10 : s.Style == "drive" ? 26 : Mathf.Min(30, inner.width - 14);
                    float d = s.Style == "gym" ? 26 : 16, h = s.Style == "gym" ? 10 : 7;
                    float cz = faceNorth ? frontZ - d / 2 : frontZ + d / 2;
                    if (s.Style == "drive") cx = inner.xMin + w / 2 + 6;
                    var wallMat = Shapes.Mat(Shapes.Hex(StoreWall(s.Id)), 0.18f);
                    Shapes.Box(root, V(cx, h / 2, cz), V(w, h, d), wallMat, "Shop");
                    Shapes.Box(root, V(cx, h + 0.25f, cz), V(w + 0.4f, 0.5f, d + 0.4f), accent, "Parapet");
                    Shapes.Box(near, V(cx, 2.0f, cz + sgn * (d / 2 + 0.04f)), V(w - 4, 3.2f, 0.08f), glass, "Storefront");
                    var aw = Shapes.Box(near, V(cx, 3.9f, cz + sgn * (d / 2 + 0.8f)), V(w - 2, 0.14f, 1.8f), accent, "Awning");
                    aw.transform.rotation = Quaternion.Euler(faceNorth ? -10 : 10, 0, 0);
                    foot = new Rect(cx - w / 2, cz - d / 2, w, d); top = h + 0.5f;
                    frontZ = cz + sgn * d / 2;
                    Sign(V(cx, h - 1.6f, frontZ + sgn * 0.12f), faceNorth ? 0 : 180, s.Name.ToUpper(), s.Color, Mathf.Min(w - 4, 12), 1.2f, near);
                    if (s.Style == "drive")
                    {
                        // The drive-thru lane wraps the building, with a menu board and a window.
                        var lane = Rect.MinMaxRect(foot.xMax + 0.5f, inner.yMin + 2, foot.xMax + 5, inner.yMax - 2);
                        Look.Ground(near, lane, 0.032f, Look.Asphalt(), "Drive-thru lane");
                        for (float z = lane.yMin + 3; z < lane.yMax - 2; z += 4) Shapes.Box(near, V(lane.center.x, 0.05f, z), V(0.14f, 0.01f, 2), Yellow, "Arrow");
                        Shapes.Box(near, V(lane.xMax + 1.2f, 1.3f, inner.center.y + 6), V(0.3f, 2.4f, 3), Shapes.Glow(Shapes.Hex("#FFE08A")), "Menu board");
                        Shapes.Box(near, V(foot.xMax + 0.05f, 1.6f, cz), V(0.08f, 1.4f, 2), glass, "Window");
                        Sign(V(lane.center.x, 3.4f, lane.yMin + 0.5f), 180, "DRIVE THRU", s.Color, 4, 0.8f, near);
                        var post = Shapes.Box(near, V(inner.xMax - 6, 7, inner.yMin + 6), V(0.6f, 14, 0.6f), Pole, "Sign post");
                        Shapes.Ball(near, V(inner.xMax - 6, 15.5f, inner.yMin + 6), 3, accent, "Burger ball");
                        Sign(V(inner.xMax - 6, 13.6f, inner.yMin + 6 - 3.1f), 180, "BOLT", "#1B1B22", 5, 1.2f, near);
                        Solids.Add(new Rect(inner.xMax - 6.4f, inner.yMin + 5.6f, 0.8f, 0.8f));
                    }
                    if (s.Id == "coffee" || s.Id == "pizza" || s.Id == "flowers")
                        for (int i = 0; i < 3; i++) Catalog.Spawn(near, new[] { "tableRound" }, V(cx - 6 + i * 6, 0, frontZ + sgn * 3.6f), 0, V(1.2f, 0.8f, 1.2f), true, "Cafe table");
                    if (s.Id == "flowers")
                        for (int i = 0; i < 6; i++) Catalog.Spawn(near, new[] { "Flower_3_Group", "Flower_4_Group" }, V(cx - w / 2 + 2 + i * (w - 4) / 5f, 0, frontZ + sgn * 1.2f), i * 60, V(1.2f, 0.8f, 1.2f), true, "Flowers");
                    ParkingBlock(faceNorth ? Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, foot.yMin - 3) : Rect.MinMaxRect(inner.xMin + 2, foot.yMax + 3, s.Style == "drive" ? foot.xMax : inner.xMax - 2, inner.yMax - 2), near, null);
                    break;
                }
            }
            Solid(foot, top, MapBlock);
            FrontDoor(s, V(cx, 0, frontZ), yaw, accent);
            s.Foot = foot;
            Pins.Add((new Vector2(cx, foot.center.y), color, s.Name));
        }

        static string StoreWall(string id) => id switch
        {
            "records" => "#2A1F3D", "greenleaf" => "#E8F1E4", "pawn" => "#3A2E1E", "pizza" => "#F1E4D0", "flowers" => "#FBEFF3",
            "spa" => "#EEF5F2", "pets" => "#EAF3FB", "coffee" => "#E9DCCB", "bolt" => "#FFF4D6", "gym" => "#2B2F38", _ => "#ECE7DE",
        };

        void PlazaStrip(Transform near, Rect inner, bool faceNorth, Rect foot)
        {
            var strip = faceNorth ? Rect.MinMaxRect(inner.xMin + 1, foot.yMax + 1, inner.xMax - 1, inner.yMax - 1) : Rect.MinMaxRect(inner.xMin + 1, inner.yMin + 1, inner.xMax - 1, foot.yMin - 1);
            if (strip.height < 2) return;
            for (float x = strip.xMin + 4; x < strip.xMax - 2; x += 12) if (Mathf.Abs(x - inner.center.x) > 5) Tree(V(x, 0, strip.center.y), 2.2f, 5);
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
