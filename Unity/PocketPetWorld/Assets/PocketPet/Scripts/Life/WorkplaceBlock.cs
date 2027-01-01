using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 5, the Buried Block: a street with five buildings that were put up wrong, roofed over and forgotten, still
    /// lit. The street and the fronts are here all the time; each building is furnished as you walk up to it, behind
    /// drawn blinds and shut doors, and both open once the inside is there.
    public partial class Workplace
    {
        public const float BlockW = 92, BlockD = 68, StreetS = 28, StreetN = 40;

        /// One building's street wall. u runs along the street with world x, o is how far out from the wall.
        public class BlockSide { public float X0, X1, Z; public int S; public float Yaw => S < 0 ? 180 : 0; }

        /// One of the five: its place on the street, its front door, and its inside, which comes and goes.
        public class BlockHouse
        {
            public string Id, Name; public BlockSide F; public float DoorX; public int Rooms0, Rooms1, Doors0, Doors1;
            public Transform Inside, Old, Left, Right, Blind; public float Open, Raised; public bool Shut = true, Ready, Wired;
            public GameObject ForSale, Yours; public IEnumerator Steps; public Town.Decor Look; public Vector3 Door; public Rect Area; public bool AlongX; public int[] Bare;
        }
        public readonly List<BlockHouse> Houses = new List<BlockHouse>();
        public BlockHouse House(string id) => Houses.Find(h => h.Id == id);

        /// How far away a building starts being furnished, and how far away it's put out of sight again.
        public const float HouseNear = 27, HouseFar = 36, HouseOpens = 4.6f;

        public Vector3 F(BlockSide f, float u, float y, float o) => P(u, y, f.Z + f.S * o);
        void FB(Kit k, Material m, BlockSide f, float u, float y, float o, float w, float h, float d) => k.Box(m, F(f, u, y, o), V(w, h, d), 0, 0.5f, true, true);

        /// A strip of street wall with holes in it. Each hole is (from, to, bottom, top); depth goes inward from o0.
        void FrontBand(Kit k, Material m, BlockSide f, float a, float b, float y0, float y1, float depth, List<Vector4> holes, float o0 = 0)
        {
            float at = a, mid = o0 - depth / 2; void Solid(float u0, float u1, float v0, float v1) { if (u1 - u0 > 0.01f && v1 - v0 > 0.01f) FB(k, m, f, (u0 + u1) / 2, (v0 + v1) / 2, mid, u1 - u0, v1 - v0, depth); }
            if (holes != null) foreach (var h in holes) { Solid(at, h.x, y0, y1); Solid(h.x, h.y, y0, h.z); Solid(h.x, h.y, h.w, y1); at = h.y; }
            Solid(at, b, y0, y1);
        }

        // ---------- Neon ----------

        /// Every letter as strokes on a grid two wide and four high.
        static readonly Dictionary<char, string> strokes = new Dictionary<char, string>
        {
            ['A'] = "00 03 14 23 20/02 22", ['B'] = "00 04 14 23 12 02/12 21 10 00", ['C'] = "23 14 03 01 10 21", ['D'] = "00 04 14 23 21 10 00", ['E'] = "24 04 00 20/02 12", ['F'] = "24 04 00/02 12", ['G'] = "23 14 03 01 10 21 22 12",
            ['H'] = "00 04/20 24/02 22", ['I'] = "10 14", ['J'] = "24 21 10 01", ['K'] = "00 04/24 02 20", ['L'] = "04 00 20", ['M'] = "00 04 12 24 20", ['N'] = "00 04 20 24", ['O'] = "10 01 03 14 23 21 10", ['P'] = "00 04 14 23 12 02",
            ['R'] = "00 04 14 23 12 02/12 20", ['S'] = "23 14 03 21 10 01", ['T'] = "10 14/04 24", ['U'] = "04 01 10 21 24", ['V'] = "04 10 24", ['W'] = "04 00 12 20 24", ['X'] = "00 24/04 20", ['Y'] = "04 12 24/12 10", ['Z'] = "04 24 00 20", ['\''] = "14 13", ['1'] = "03 14 10/00 20", ['9'] = "10 21 23 14 03 02 12 22", ['5'] = "24 04 02 12 21 10 01",
        };

        /// Glass letters, h meters high, starting at 'at' and running along right. gap is the step from one letter to the next.
        static float Neon(Kit k, Material glow, Vector3 at, Vector3 right, Vector3 up, string text, float h, float r, float gap = 0.72f)
        {
            float x = 0;
            foreach (var c in text)
            {
                if (strokes.TryGetValue(c, out var lines))
                    foreach (var line in lines.Split('/'))
                    {
                        var p = line.Split(' '); for (int i = 0; i + 1 < p.Length; i++)
                        {
                            Vector3 Q(string s) => at + right * (x + (s[0] - '0') * h * 0.25f) + up * ((s[1] - '0') * h * 0.25f);
                            k.Tube(glow, Q(p[i]), Q(p[i + 1]), r, 6);
                        }
                    }
                x += h * gap;
            }
            return x;
        }

        /// The way letters run on a front, for somebody standing in the street.
        Vector3 Along(BlockSide f) => f.S < 0 ? Vector3.right : Vector3.left;

        // ---------- The plan ----------

        CutLook NoLook => new CutLook { Floor = Surf.Get("concrete", "#6A6E76", 1), Wall = Surf.Get("concrete", "#6A6E76", 1) };

        BlockHouse Building(string id, string name, float x0, float x1, bool north, float door, System.Action rooms)
        {
            var h = new BlockHouse { Id = id, Name = name, DoorX = door, F = new BlockSide { X0 = x0, X1 = x1, Z = north ? StreetN : StreetS, S = north ? -1 : 1 }, Rooms0 = cutRooms.Count, Doors0 = cutDoors.Count };
            rooms(); h.Rooms1 = cutRooms.Count; h.Doors1 = cutDoors.Count; h.Door = P(door, 0, h.F.Z);
            // The way in, through a meter of wall.
            float z0 = north ? StreetN : StreetS - 1; CutCells(door - 1, z0, door + 1, z0 + 1); cutZones.Add((Rect.MinMaxRect(door - 1, z0 - 0.9f, door + 1, z0 + 1.9f), 2.6f));
            Houses.Add(h); return h;
        }

        void BlockPlan()
        {
            CutLook L(Material floor, Material wall, Material dado, Material trim, Material ceil, float dh, bool panels = false) => new CutLook { Floor = floor, Wall = wall, Dado = dado, Trim = trim, Ceiling = ceil, DadoH = dh, Panels = panels };
            var walnut = Look.Wood("#5A3823", 1); var dark = Look.Wood("#33201A", 1); var cream = Look.Paint("#D8CBAE"); var white = Look.Paint("#E4DED0"); var steel = Surf.Get("brushed", "#A9B0B6", 1);
            // The hotel: a lobby two floors high, and a corridor of rooms behind it.
            Building("hotel", "The Hollow Hotel", 5, 29, true, 17, () =>
            {
                var lobby = L(Surf.Get("marble", "#B9A98C", 1), Look.Paint("#C7A67C"), walnut, dark, Look.Paint("#CDBE9E"), 1.3f, true); var hall = L(Surf.Get("carpet", "#6E2430", 1), Look.Paint("#B99C6E"), walnut, dark, cream, 1.05f, true); var room = L(Surf.Get("carpet", "#3F5A4E", 1), Look.Paint("#B7C0A2"), walnut, dark, cream, 0.9f);
                Cut(5, 41, 29, 52, 4.4f, lobby); Cut(5, 53, 29, 56, 2.9f, hall); Cut(6, 57, 14, 65, 2.9f, room); Cut(16, 57, 24, 65, 2.9f, room); CutGap(true, 41, 5, 29, 4.4f);
                CutDoor(true, 52, 16, 18, 2.6f); CutDoor(true, 56, 9, 10); CutDoor(true, 56, 19, 20);
            });
            Building("movie", "The Lantern", 31, 49, true, 40, () =>
            {
                var foyer = L(Surf.Get("carpet", "#7A1F2A", 1), Look.Paint("#A8503C"), dark, Shapes.Mat(Shapes.Hex("#C9A24A"), 0.7f), Look.Paint("#E0C893"), 1.1f, true); var hall = L(Surf.Get("carpet", "#4A161D", 1), Look.Paint("#5E2A2C"), Look.Wood("#2A1712", 1), Shapes.Mat(Shapes.Hex("#A8843C"), 0.6f), Look.Paint("#3A2223"), 1.5f, true);
                Cut(31, 41, 49, 48, 3.8f, foyer); Cut(31, 49, 49, 66, 6.2f, hall); CutGap(true, 41, 31, 49, 3.8f); CutDoor(true, 48, 33, 34); CutDoor(true, 48, 46, 47);
            });
            Building("bank", "First Underground Bank", 60, 87, true, 74, () =>
            {
                var hall = L(Surf.Get("marble", "#CFC8B8", 1), Surf.Get("ashlar", "#C9BFA9", 1), Surf.Get("marble", "#46574D", 1), Shapes.Mat(Shapes.Hex("#B08D45"), 0.7f), Look.Paint("#D9CFB8"), 1.2f); var vault = L(Surf.Get("slabs", "#8B8F93", 1), steel, null, Shapes.Mat(Shapes.Hex("#5C636A"), 0.7f), steel, 1);
                Cut(60, 41, 87, 54, 5.4f, hall); Cut(67, 55, 81, 64, 3.1f, vault); CutGap(true, 41, 60, 87, 5.4f); CutDoor(true, 54, 73, 75, 2.6f, false);
            });
            Building("diner", "Dot's Diner", 6, 28, false, 17, () =>
            {
                var room = L(Look.Tile("#E9E4D6", "#B9463C", 0.5f), Look.Paint("#E9DDBE"), Look.Tile("#C4473D", "#E9DDBE", 1), steel, white, 1.1f); var kitchen = L(Look.Tile("#B9B4A6", "#8E897C", 1), Look.Tile("#E4E2DA", "#BDB9AC", 1), null, steel, white, 1);
                Cut(6, 16, 28, 27, 3.3f, room); Cut(6, 8, 28, 15, 2.9f, kitchen); CutGap(true, 27, 6, 28, 3.3f); CutDoor(true, 15, 24, 25, 2.2f);
            });
            Building("office", "Strata House", 52, 84, false, 68, () =>
            {
                var open = L(Surf.Get("carpet", "#6B6A5C", 1), Look.Paint("#C9BFA2"), null, Look.Wood("#7A5B3C", 1), Look.Tile("#D8D4C6", "#A9A596", 0.6f), 1); var board = L(Surf.Get("carpet", "#46505A", 1), Look.Paint("#B9AE93"), walnut, dark, Look.Paint("#CFC8B4"), 1.1f, true); var store = L(Surf.Get("concrete", "#8D8A82", 1), Look.Paint("#A9A692"), null, dark, Surf.Get("concrete", "#7A7870", 1), 1);
                Cut(52, 15, 84, 27, 3.0f, open); Cut(52, 6, 67, 14, 3.0f, board); Cut(69, 6, 84, 14, 3.0f, store); CutGap(true, 27, 52, 84, 3.0f); CutDoor(true, 14, 59, 60); CutDoor(true, 14, 76, 77);
            });
            // Outdoors, if you can call it that: the street, the market yard across from the elevator, and the elevator's own arch.
            CutCells(0, StreetS, BlockW, StreetN); cutZones.Add((Rect.MinMaxRect(0, StreetS, BlockW, StreetN), 10.4f));
            CutCells(30, 4, 50, StreetS); cutZones.Add((Rect.MinMaxRect(30, 4, 50, StreetS + 0.5f), 8.6f));
            CutCells(51, StreetN, 58, 45); cutZones.Add((Rect.MinMaxRect(51, StreetN - 0.5f, 58, 45), 4));
            CutTheRest(); foreach (var h in Houses) DoorCells(h, true);
        }

        void DoorCells(BlockHouse h, bool shut)
        {
            float z = h.F.S < 0 ? StreetN + 0.5f : StreetS - 0.5f; foreach (var dx in new[] { -0.5f, 0.5f }) Grid.Block(HouseGrid.ToCell(P(h.DoorX + dx, 0, z)), shut); h.Shut = shut;
        }

        // ---------- The insides ----------

        IEnumerator HouseSteps(BlockHouse h) => h.Id switch { "hotel" => HollowHotel(h), "movie" => LanternHouse(h), "bank" => DeepBank(h), "diner" => DotsDiner(h), "farm" => ArkFarm(h), "stage" => ArkStage(h), "pool" => ArkPool(h), "suite" => ArkSuite(h), _ => StrataHouse(h) };

        /// Puts up one more piece of a building. Everything it makes hangs under the building's own inside.
        void HouseSome(BlockHouse h)
        {
            if (h.Ready) return; if (h.Inside == null) { h.Inside = new GameObject("Inside " + h.Id).transform; h.Inside.SetParent(root, false); if (h.Old != null) h.Inside.gameObject.SetActive(false); h.Steps = HouseSteps(h); }
            var was = root; var keep = Town.Fit.Look; if (h.Look != null) Town.Fit.Look = h.Look; root = h.Inside; var clock = System.Diagnostics.Stopwatch.StartNew();
            try { if (!h.Steps.MoveNext()) { h.Steps = null; h.Ready = true; if (h.Old != null) { h.Inside.gameObject.SetActive(true); Object.Destroy(h.Old.gameObject); h.Old = null; } FitSpots(); } }
            catch { h.Steps = null; h.Ready = true; throw; }
            finally { root = was; h.Look = Town.Fit.Look; Town.Fit.Look = keep; LongestPiece = System.Math.Max(LongestPiece, clock.Elapsed.TotalMilliseconds); }
        }

        float HouseGap(BlockHouse h, Vector3 p) { float x = p.x - O.x, z = p.z - O.z; if (h.Area.width > 0) return Mathf.Sqrt(Mathf.Pow(PocketPet.Num.Max(h.Area.xMin - x, x - h.Area.xMax, 0), 2) + Mathf.Pow(PocketPet.Num.Max(h.Area.yMin - z, z - h.Area.yMax, 0), 2)); float dx = PocketPet.Num.Max(h.F.X0 - x, x - h.F.X1, 0), dz = h.F.S < 0 ? Mathf.Max(h.F.Z - z, 0) : Mathf.Max(z - h.F.Z, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
        public bool InHouse(BlockHouse h, Vector3 p) { float z = p.z - O.z; return HouseGap(h, p) < 0.01f && (h.Area.width > 0 || (h.F.S < 0 ? z > StreetN : z < StreetS)); }

        /// The building you're in, or null out on the street.
        public BlockHouse HouseAt(Vector3 p) => Houses.Find(h => InHouse(h, p));

        /// Furnishes what you're walking up to, nearest first, and works the blinds and the doors. room is how long it may take this frame.
        public void BlockTick(Vector3 me, float dt, double room, System.Action<BlockHouse> wire)
        {
            BlockHouse next = null; float best = HouseNear;
            foreach (var h in Houses)
            {
                float gap = HouseGap(h, me); if (!h.Ready && gap < best) { best = gap; next = h; }
                if (h.Ready && !h.Wired) { h.Wired = true; wire(h); }
                if (h.Ready && h.Inside != null) { bool show = gap < (h.Inside.gameObject.activeSelf ? HouseFar : HouseFar - 3); if (h.Inside.gameObject.activeSelf != show && (show || h.Open <= 0)) h.Inside.gameObject.SetActive(show); }
                bool seen = h.Ready && h.Inside.gameObject.activeSelf; float raise = seen && gap < HouseNear ? 1 : 0;
                if (h.Blind != null && h.Raised != raise) { h.Raised = Mathf.MoveTowards(h.Raised, raise, dt * 0.9f); h.Blind.localScale = V(1, Mathf.Lerp(1, 0.07f, Mathf.SmoothStep(0, 1, h.Raised)), 1); }
                bool want = seen && (new Vector2(me.x - h.Door.x, me.z - h.Door.z)).sqrMagnitude < HouseOpens * HouseOpens; if (want == h.Open >= 1 && (want || h.Open <= 0)) continue;
                h.Open = Mathf.MoveTowards(h.Open, want ? 1 : 0, dt * 1.7f); float a = 92 * Mathf.SmoothStep(0, 1, h.Open) * -h.F.S; h.Left.localRotation = Quaternion.Euler(0, -a, 0); h.Right.localRotation = Quaternion.Euler(0, a, 0);
                bool shut = h.Open < 0.35f; if (shut != h.Shut) DoorCells(h, shut);
            }
            if (next == null) return; var clock = System.Diagnostics.Stopwatch.StartNew(); do HouseSome(next); while (!next.Ready && clock.Elapsed.TotalMilliseconds < room);
        }

        // ---------- The street ----------

        IEnumerator BuriedBlockSteps()
        {
            entryAt = P(54.5f, 0, 43.5f); chaseAt = clockAt = 0; centerAt = P(46, 0, 34);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this); Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            BlockPlan(); yield return null;
            var parts = new[] { Street(), Cavern(), HotelFront(), MovieFront(), BankFront(), DinerFront(), OfficeFront(), LiftArch(), BlockMarket(), CartEnd(), MetroStairs(), StreetLife(), DeedPlates() };
            foreach (var p in parts) { while (p.MoveNext()) yield return null; yield return null; }
            HidePhoto(5, V(49.93f, 1.6f, 24.6f), 270, V(48.9f, 0, 24.6f), 90);
        }

        IEnumerator Street()
        {
            var asphalt = Surf.Get("asphalt", "#7C7A76", 1); var paving = Surf.Get("paving", "#8F8878", 1); var curb = Surf.Get("concrete", "#A8A296", 1); var cobble = Surf.Get("cobble", "#8A8074", 1); var line = Shapes.Mat(Shapes.Hex("#C9A93F"), 0.1f); var iron = Shapes.Mat(Shapes.Hex("#23262A"), 0.5f); var dirt = Surf.Get("dirt", "#6E5A44", 1); var stone = Surf.Get("ashlar", "#6E6459", 1);
            Look.Ground(root, new Rect(O.x, O.z + 31, BlockW, 6), 0, asphalt, "Road"); Look.Ground(root, new Rect(O.x + 30, O.z + 4, 20, 24), 0, cobble, "Yard"); yield return null;
            var k = new Kit();
            // Sidewalks stand a hand's width proud of the road in the real world; here they only look it.
            foreach (var (z0, z1) in new[] { (28f, 31f), (37f, 40f) }) { Look.Ground(root, new Rect(O.x, O.z + z0, BlockW, 3), 0.012f, paving, "Sidewalk"); k.Box(curb, P(46, 0.02f, z0 > 30 ? z0 + 0.09f : z1 - 0.09f), V(BlockW, 0.045f, 0.18f), 0, 0.5f); }
            Look.Ground(root, new Rect(O.x + 51, O.z + 40, 7, 5), 0.012f, Look.Tile("#B9B4A6", "#7E7A6E", 1), "Arch floor"); yield return null;
            for (float x = 7; x < 86; x += 3.2f) k.Box(line, P(x, 0.008f, 34), V(1.7f, 0.008f, 0.12f), 0, 0.5f);
            // The crossing from the elevator to the market.
            for (int i = 0; i < 6; i++) k.Box(Shapes.Mat(Shapes.Hex("#CFC9BB"), 0.1f), P(52.2f + i * 0.95f, 0.009f, 34), V(0.5f, 0.009f, 5.4f), 0, 0.5f);
            foreach (var (x, z) in new[] { (14f, 32.6f), (47f, 35.6f), (72f, 32.4f) }) { k.Cyl(iron, P(x, 0, z), 0.38f, 0.014f, 24); k.Ring(curb, P(x, 0, z), 0.41f, 0.012f, 24); for (int i = -2; i <= 2; i++) k.Box(curb, P(x, 0.0145f, z + i * 0.13f), V(0.5f, 0.004f, 0.03f), 0, 0.5f); }
            foreach (var (x, z) in new[] { (30.5f, 31.3f), (66f, 36.7f) }) { k.Box(iron, P(x, 0.007f, z), V(0.9f, 0.014f, 0.4f), 0, 0.5f); for (int i = 0; i < 7; i++) k.Box(curb, P(x - 0.36f + i * 0.12f, 0.016f, z), V(0.05f, 0.006f, 0.34f), 0, 0.5f); }
            yield return null;
            // Lamp posts: iron, one globe each, still burning after all these years.
            var globe = Shapes.Glow(Shapes.Hex("#FFDFA0"));
            foreach (var (x, z) in BlockLamps)
            {
                k.Cyl(iron, P(x, 0, z), 0.2f, 0.2f, 12); k.Cyl(iron, P(x, 0.2f, z), 0.13f, 0.55f, 12, true, 0.5f, 0.08f); k.Tube(iron, P(x, 0.7f, z), P(x, 3.5f, z), 0.05f, 10, true, 0.04f); k.Cyl(iron, P(x, 2.3f, z), 0.075f, 0.06f, 12); k.Cyl(iron, P(x, 3.5f, z), 0.06f, 0.12f, 12, true, 0.5f, 0.15f);
                Ball(k, globe, P(x, 3.82f, z), 0.23f, 16); k.Cyl(iron, P(x, 4.03f, z), 0.1f, 0.05f, 10); k.Tube(iron, P(x, 4.06f, z), P(x, 4.24f, z), 0.02f, 6, true, 0.004f); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); UnderLamp(x, 3.8f, z + (z > 34 ? -0.5f : 0.5f), "#FFD798", 13, 6.5f);
            }
            yield return null;
            // Rubble where the street stops: this is as far as they dug.
            var rng = new System.Random(5);
            for (int i = 0; i < 74; i++)
            {
                float t = (float)rng.NextDouble(), z = 28.2f + (float)rng.NextDouble() * 11.6f, x = 91.8f - t * t * 6, r = Mathf.Lerp(1.3f, 0.18f, t) * (0.6f + (float)rng.NextDouble() * 0.7f); Rock(k, i % 4 == 0 ? stone : dirt, P(x, (1 - t) * (1 - t) * 3.4f, z), r, rng.Next(999));
            }
            for (int x = 86; x < 92; x++) for (int z = 28; z < 40; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            yield return null;
            OldCar(k, P(22.5f, 0, 32.15f), 90, "#3E7C86"); OldCar(k, P(68.5f, 0, 35.9f), 270, "#A23B35"); OldCar(k, P(80.2f, 0, 33.2f), 116, "#D9CFAE"); foreach (var (x, z, yaw) in new[] { (22.5f, 32.15f, 90f), (68.5f, 35.9f, 270f), (80.2f, 33.2f, 116f) }) Block(V(x, 0, z), yaw, V(1.8f, 1.5f, 4.7f)); yield return null;
            // A newsstand that never got tomorrow's paper, a mailbox, hydrants, benches, bins.
            NewsStand(k, V(61.2f, 0, 38.9f)); Mailbox(k, P(33.2f, 0, 37.6f), "#2F4C7A"); Mailbox(k, P(66.2f, 0, 30.4f), "#2F4C7A"); foreach (var (x, z) in new[] { (30.3f, 37.6f), (51.2f, 30.4f) }) Hydrant5(k, P(x, 0, z)); foreach (var (x, z) in new[] { (33.2f, 37.6f), (66.2f, 30.4f), (30.3f, 37.6f), (51.2f, 30.4f) }) Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
            yield return null; var b = k.BuildSteps(root, "Street", true, true); while (b.MoveNext()) yield return null;
            foreach (var (x, z, yaw) in new[] { (9.5f, 39.3f, 180f), (24.5f, 39.3f, 180f), (57.6f, 28.7f, 0f) }) { Put(new[] { "bench" }, V(x, 0, z), yaw, V(1.6f, 0.85f, 0.55f)); yield return null; }
            Put(new[] { "trashcan" }, V(26.2f, 0, 39.4f), 0, V(0.5f, 0.8f, 0.5f)); yield return null; Put(new[] { "trashcan" }, V(59.3f, 0, 28.6f), 0, V(0.5f, 0.8f, 0.5f)); yield return null;
            // Lost Avenue, says the sign, and nobody has ever asked why.
            Sign(P(50.6f, 2.95f, 37.4f), 180, "LOST AVE", "#2F5D50", 1.3f, 0.3f); Sign(P(50.6f, 2.95f, 37.55f), 0, "LOST AVE", "#2F5D50", 1.3f, 0.3f);
        }

        static readonly (float x, float z)[] BlockLamps = { (11.5f, 37.6f), (30.5f, 30.4f), (43.5f, 37.6f), (50.6f, 37.5f), (62.5f, 30.4f), (76.5f, 37.6f), (12.5f, 30.4f), (82.5f, 30.4f) };

        /// A whole round ball.
        static void Ball(Kit k, Material m, Vector3 c, float r, int n)
        {
            int h = n / 2; var g = new Vector3[n + 1, h + 1]; for (int i = 0; i <= n; i++) for (int j = 0; j <= h; j++) { float a = i * Mathf.PI * 2 / n, b = (j / (float)h - 0.5f) * Mathf.PI; g[i, j] = c + new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * r; }
            k.Sheet(g, (i, j) => m);
        }

        /// A lump of rock: a squashed ball with its corners knocked about.
        static void Rock(Kit k, Material m, Vector3 at, float r, int seed)
        {
            const int n = 7, h = 5; var g = new Vector3[n + 1, h]; var rng = new System.Random(seed); var o = new float[n, h]; for (int i = 0; i < n; i++) for (int j = 0; j < h; j++) o[i, j] = 0.74f + (float)rng.NextDouble() * 0.42f; float turn = seed % 7, flat = 0.62f + seed % 5 * 0.09f;
            for (int i = 0; i <= n; i++) for (int j = 0; j < h; j++) { float a = turn + i * Mathf.PI * 2 / n, b = Mathf.Lerp(-1.2f, 1.571f, j / (h - 1f)), q = j == h - 1 ? 0.9f : o[i % n, j]; g[i, j] = at + new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b) * flat, Mathf.Sin(a) * Mathf.Cos(b)) * r * q; }
            k.Sheet(g, (i, j) => m);
        }

        /// A big round-shouldered car from 1956, dusty, on flat tires. It points along yaw.
        void OldCar(Kit k, Vector3 at, float yaw, string hex)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var paint = Shapes.Mat(Shapes.Hex(hex), 0.45f); var cream = Shapes.Mat(Shapes.Hex("#DDD5C0"), 0.4f); var chrome = Shapes.Mat(Shapes.Hex("#BFC4C8"), 0.85f); var glass = Shapes.Mat(Shapes.Hex("#1D272B"), 0.9f); var tire = Shapes.Mat(Shapes.Hex("#191919"), 0.1f); var red = Shapes.Mat(Shapes.Hex("#9E2A22"), 0.6f); var lamp = Shapes.Mat(Shapes.Hex("#E6E2D2"), 0.9f);
            // Lofted from the tail to the nose: where, half width, underside, shoulder, top of the body.
            var ring = new[] { (-2.42f, 0.7f, 0.4f, 0.66f, 0.84f), (-2.3f, 0.84f, 0.3f, 0.72f, 1.0f), (-1.7f, 0.9f, 0.26f, 0.74f, 1.02f), (-0.9f, 0.91f, 0.24f, 0.72f, 0.98f), (0.4f, 0.91f, 0.24f, 0.7f, 0.96f), (1.1f, 0.9f, 0.25f, 0.7f, 0.98f), (1.9f, 0.87f, 0.28f, 0.7f, 0.94f), (2.28f, 0.8f, 0.34f, 0.66f, 0.86f), (2.4f, 0.66f, 0.42f, 0.6f, 0.74f) };
            const int c = 9; var g = new Vector3[ring.Length, c]; for (int i = 0; i < ring.Length; i++) { var (z, w, lo, sh, hi) = ring[i]; var p = new[] { (-w * 0.9f, lo), (-w, Mathf.Lerp(lo, sh, 0.5f)), (-w * 0.985f, sh), (-w * 0.86f, hi - 0.03f), (0f, hi + 0.03f), (w * 0.86f, hi - 0.03f), (w * 0.985f, sh), (w, Mathf.Lerp(lo, sh, 0.5f)), (w * 0.9f, lo) }; for (int j = 0; j < c; j++) g[i, j] = A(-p[j].Item1, p[j].Item2, z); }
            k.Sheet(g, (i, j) => j == 1 || j == 6 ? cream : paint); void Cap(int i, Material m) { var mid = A(0, (ring[i].Item3 + ring[i].Item5) / 2, ring[i].Item1); for (int j = 0; j < c; j++) { var a = g[i, j]; var b = g[i, (j + 1) % c]; k.Tri(m, mid, a, b, Vector2.zero, Vector2.up, Vector2.one); k.Tri(m, mid, b, a, Vector2.zero, Vector2.one, Vector2.up); } } Cap(0, paint); Cap(ring.Length - 1, chrome);
            // The cabin: glass all round under a cream roof.
            var top = new[] { (-1.55f, 0.76f, 1.0f), (-1.05f, 0.67f, 1.42f), (-0.4f, 0.66f, 1.5f), (0.3f, 0.65f, 1.46f), (0.95f, 0.76f, 0.99f) }; var t2 = new Vector3[top.Length, 6]; for (int i = 0; i < top.Length; i++) { var (z, w, y) = top[i]; float b = 0.98f; var p = new[] { (-0.8f, b), (-Mathf.Lerp(0.8f, w, 0.85f), Mathf.Lerp(b, y, 0.86f)), (-w * 0.8f, y), (w * 0.8f, y), (Mathf.Lerp(0.8f, w, 0.85f), Mathf.Lerp(b, y, 0.86f)), (0.8f, b) }; for (int j = 0; j < 6; j++) t2[i, j] = A(-p[j].Item1, p[j].Item2, z); }
            k.Sheet(t2, (i, j) => (i == 1 || i == 2) && j >= 1 && j <= 3 ? cream : glass); foreach (var s in new[] { -1, 1 }) { k.Tube(chrome, A(s * 0.72f, 1.34f, -0.36f), A(s * 0.81f, 0.98f, -0.36f), 0.022f, 6); k.Tube(chrome, A(s * 0.82f, 0.985f, -1.5f), A(s * 0.82f, 0.985f, 0.94f), 0.014f, 6); k.Tube(chrome, A(s * 0.925f, 0.56f, -2.1f), A(s * 0.915f, 0.56f, 1.8f), 0.02f, 6); }
            // Fins, lights, bumpers.
            foreach (var s in new[] { -1, 1 })
            {
                k.Box(paint, A(s * 0.8f, 1.08f, -2.0f), V(0.09f, 0.2f, 0.8f), q * Quaternion.Euler(8, 0, 0), Vector2.one, true, true); k.Tube(red, A(s * 0.76f, 0.86f, -2.36f), A(s * 0.76f, 0.86f, -2.46f), 0.08f, 12); k.Tube(chrome, A(s * 0.62f, 0.7f, 2.34f), A(s * 0.62f, 0.7f, 2.43f), 0.135f, 14); k.Tube(lamp, A(s * 0.62f, 0.7f, 2.42f), A(s * 0.62f, 0.7f, 2.455f), 0.11f, 14);
                foreach (var z in new[] { -1.45f, 1.45f }) { k.Tube(tire, A(s * 0.7f, 0.31f, z), A(s * 0.925f, 0.31f, z), 0.33f, 18); k.Tube(cream, A(s * 0.92f, 0.31f, z), A(s * 0.932f, 0.31f, z), 0.25f, 18); k.Tube(chrome, A(s * 0.93f, 0.31f, z), A(s * 0.945f, 0.31f, z), 0.17f, 16); }
            }
            foreach (var z in new[] { -2.5f, 2.5f }) { k.Tube(chrome, A(-0.84f, 0.42f, z), A(0.84f, 0.42f, z), 0.075f, 10); foreach (var s in new[] { -0.4f, 0.4f }) k.Dome(chrome, A(s, 0.42f, z), 0.09f, 0.16f, 10, 4); } for (int i = 0; i < 5; i++) k.Box(chrome, A(0, 0.54f + i * 0.055f, 2.42f), V(0.92f, 0.018f, 0.05f), q, Vector2.one, true, true);
        }

        void Mailbox(Kit k, Vector3 at, string hex)
        {
            var m = Shapes.Mat(Shapes.Hex(hex), 0.45f); var dark = Shapes.Mat(Shapes.Hex("#15181C"), 0.4f); var white = Shapes.Mat(Shapes.Hex("#E4E0D4"), 0.3f); foreach (var x in new[] { -0.2f, 0.2f }) foreach (var z in new[] { -0.18f, 0.18f }) k.Box(dark, at + V(x, 0.1f, z), V(0.05f, 0.2f, 0.05f), 0, 0.5f);
            k.Box(m, at + V(0, 0.62f, 0), V(0.54f, 0.86f, 0.5f), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) { float a = (i * 20 + 10) * Mathf.Deg2Rad; k.Box(m, at + V(0, 1.05f + Mathf.Sin(a) * 0.235f, Mathf.Cos(a) * 0.235f), V(0.54f, 0.03f, 0.1f), Quaternion.Euler(90 - i * 20 - 10, 0, 0), Vector2.one, true, true); } foreach (var x in new[] { -0.255f, 0.255f }) k.Tube(m, at + V(x - 0.012f, 1.05f, 0), at + V(x + 0.012f, 1.05f, 0), 0.24f, 18);
            foreach (var s in new[] { -1, 1 }) { k.Box(dark, at + V(0, 1.1f, s * 0.243f), V(0.4f, 0.03f, 0.03f), 0, 0.5f, true, true); k.Box(white, at + V(0, 0.78f, s * 0.253f), V(0.3f, 0.16f, 0.008f), 0, 0.5f, true, true); }
        }

        void Hydrant5(Kit k, Vector3 at)
        {
            var red = Shapes.Mat(Shapes.Hex("#A8322A"), 0.35f); var cap = Shapes.Mat(Shapes.Hex("#C9B27A"), 0.6f); k.Cyl(red, at, 0.17f, 0.06f, 16); k.Cyl(red, at + V(0, 0.06f, 0), 0.11f, 0.46f, 16); k.Cyl(red, at + V(0, 0.5f, 0), 0.145f, 0.05f, 16); k.Dome(red, at + V(0, 0.55f, 0), 0.12f, 0.13f, 16, 5); k.Cyl(cap, at + V(0, 0.66f, 0), 0.03f, 0.06f, 5);
            k.Tube(cap, at + V(-0.2f, 0.38f, 0), at + V(0.2f, 0.38f, 0), 0.05f, 10); foreach (var s in new[] { -1, 1 }) k.Tube(cap, at + V(0, 0.36f, 0), at + V(0, 0.36f, s * 0.2f), 0.07f, 12);
        }

        void NewsStand(Kit k, Vector3 at)
        {
            var green = Shapes.Mat(Shapes.Hex("#2E5A46"), 0.35f); var wood = Look.Wood("#7A5238", 1); var paper = Shapes.Mat(Shapes.Hex("#DCD5C2"), 0.1f); var ink = Shapes.Mat(Shapes.Hex("#2A2A2C"), 0.1f); var c = O + at; string[] cover = { "#B5452F", "#3F6E8C", "#D9A441", "#5C7A4B", "#7A4B7C" };
            k.Box(green, c + V(0, 1.15f, 0.42f), V(2.4f, 2.3f, 0.08f), 0, 0.5f, true, true); foreach (var x in new[] { -1.18f, 1.18f }) k.Box(green, c + V(x, 1.15f, 0.12f), V(0.06f, 2.3f, 0.66f), 0, 0.5f, true, true); k.Box(green, c + V(0, 2.36f, 0.0f), V(2.7f, 0.08f, 1.3f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true);
            k.Box(wood, c + V(0, 0.42f, 0.05f), V(2.3f, 0.84f, 0.6f), 0, 0.5f, true, true);
            for (int i = 0; i < 4; i++) { float x = -0.85f + i * 0.56f; for (int j = 0; j < 5; j++) k.Box(paper, c + V(x + j % 2 * 0.012f, 0.86f + j * 0.022f, -0.02f), V(0.42f, 0.02f, 0.34f), 0, 0.5f, true, true); k.Box(ink, c + V(x, 0.962f, 0.08f), V(0.34f, 0.004f, 0.05f), 0, 0.5f, true, true); k.Box(ink, c + V(x - 0.08f, 0.962f, -0.05f), V(0.18f, 0.004f, 0.14f), 0, 0.5f, true, true); }
            for (int r = 0; r < 3; r++) { k.Box(wood, c + V(0, 1.22f + r * 0.36f, 0.32f), V(2.28f, 0.03f, 0.12f), 0, 0.5f, true, true); for (int i = 0; i < 8; i++) { var m = Shapes.Mat(Shapes.Hex(cover[(i * 3 + r) % 5]), 0.35f); k.Box(m, c + V(-0.98f + i * 0.28f, 1.38f + r * 0.36f, 0.33f), V(0.21f, 0.28f, 0.012f), Quaternion.Euler(10, 0, 0), Vector2.one, true, true); k.Box(paper, c + V(-0.98f + i * 0.28f, 1.46f + r * 0.36f, 0.335f), V(0.17f, 0.05f, 0.012f), Quaternion.Euler(10, 0, 0), Vector2.one, true, true); } }
            Block(at, 0, V(2.6f, 1, 1.0f)); var s = Station(BoxAt("News", at + V(0, 1.1f, 0), V(2.5f, 2.1f, 1.0f)), "news", "Newsstand", at + V(0, 0, -1.4f), 0); s.Dynamic = false; Sign(c + V(0, 2.62f, -0.42f), 180, "NEWS  ·  TODAY'S, SORT OF", "#2E5A46", 2.2f, 0.24f);
        }

        // ---------- For sale ----------

        /// A brass plate by each front door: for sale, until it's yours.
        IEnumerator DeedPlates()
        {
            foreach (var h in Houses)
            {
                var f = h.F; float u = h.DoorX + 1.45f; var k = new Kit(); FB(k, Shapes.Mat(Shapes.Hex("#B08D45"), 0.8f), f, u, 1.3f, 0.055f, 0.42f, 0.52f, 0.03f); k.Build(root, "Plate", false); h.ForSale = Group("For sale", Vector3.zero); h.Yours = Group("Yours", Vector3.zero);
                Town.Sign(F(f, u, 1.42f, 0.076f), f.Yaw, "FOR SALE", "#8E2A2A", 0.38f, 0.16f, h.ForSale.transform); Town.Sign(F(f, u, 1.2f, 0.076f), f.Yaw, "ASK INSIDE", "#6B5A3C", 0.38f, 0.1f, h.ForSale.transform); Town.Sign(F(f, u, 1.42f, 0.076f), f.Yaw, "OWNER", "#2C4A40", 0.38f, 0.16f, h.Yours.transform); Town.Sign(F(f, u, 1.2f, 0.076f), f.Yaw, string.IsNullOrEmpty(DoorName) ? "YOU" : DoorName.ToUpper(), "#2C4A40", 0.38f, 0.12f, h.Yours.transform); h.Yours.SetActive(false);
                var at = F(f, u, 1.3f, 0.1f) - O; var stand = F(f, Mathf.Floor(u) + 0.5f, 0, 1.5f) - O; Station(BoxAt("Deed", at, V(0.5f, 0.7f, 0.2f)), "deed_" + h.Id, h.Name, stand, f.S < 0 ? 0 : 180); yield return null;
            }
            Station(BoxAt("Clock", V(73.5f, 7.7f, 38.9f), V(1.8f, 1.8f, 0.3f)), "wrong_bank", "The bank's clock", V(73.5f, 0, 36.5f), 0); Station(BoxAt("Sign", V(17, 5.5f, 28.1f), V(6.2f, 1.9f, 0.4f)), "wrong_diner", "The diner's sign", V(17.5f, 0, 31.5f), 180);
        }

        // ---------- The rock overhead ----------

        /// How high the rock hangs over a spot of street.
        static float RockY(float x, float z)
        {
            float n = 1.7f + Mathf.Sin(x * 0.41f + z * 0.23f) * 0.8f + Mathf.Sin(x * 0.19f - z * 0.61f + 2) * 0.7f + Mathf.Sin(x * 1.37f + z * 0.9f) * Mathf.Sin(z * 1.71f - x * 0.5f) * 0.5f, y = 9.2f + n; float end = Mathf.Min(x + 1, 93 - x); if (end < 9) y -= (9 - end) * (9 - end) * 0.085f; if (z < StreetS) y -= Mathf.Min(1.6f, (StreetS - z) * 0.12f); return y;
        }

        IEnumerator Cavern()
        {
            var rock = Surf.Get("dirt", "#6E6254", 0.35f); var timber = Surf.Get("timber", "#6B4E33", 1); var iron = Shapes.Mat(Shapes.Hex("#3C3A38"), 0.45f); var root5 = Shapes.Mat(Shapes.Hex("#4A3A28"), 0.05f); var bulb = Shapes.Glow(Shapes.Hex("#FFD08A")); var wire = Shapes.Mat(Shapes.Hex("#141414"), 0.2f); var k = new Kit();
            void Roof(float x0, float x1, float z0, float z1)
            {
                int nx = Mathf.RoundToInt((x1 - x0) / 1.6f), nz = Mathf.RoundToInt((z1 - z0) / 1.6f);
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                {
                    float a = Mathf.Lerp(x0, x1, i / (float)nx), b = Mathf.Lerp(x0, x1, (i + 1f) / nx), c = Mathf.Lerp(z0, z1, j / (float)nz), d = Mathf.Lerp(z0, z1, (j + 1f) / nz); Vector3 Q(float x, float z) => P(x, RockY(x, z), z); Vector2 U(float x, float z) => new Vector2(x, z) * 0.5f;
                    k.Quad(rock, Q(a, c), Q(b, c), Q(b, d), Q(a, d), U(a, c), U(b, c), U(b, d), U(a, d));
                }
            }
            Roof(-1, 47, 27, 41); yield return null; Roof(47, 93, 27, 41); yield return null; Roof(29, 51, 3, 27); yield return null;
            // The west end is cut rock with the cart tunnel in it; the east end is where the dirt came down.
            k.Box(rock, P(-0.4f, 5, 30.1f), V(0.8f, 10, 5.0f), 0, 0.5f); k.Box(rock, P(-0.4f, 5, 38.2f), V(0.8f, 10, 4.8f), 0, 0.5f); k.Box(rock, P(-0.4f, 6.6f, 34.2f), V(0.8f, 7.2f, 3.4f), 0, 0.5f, true, true); k.Box(rock, P(92.3f, 5, 34), V(0.8f, 10, 14), 0, 0.5f);
            k.Box(Surf.Get("brick", "#5C4438", 1), P(40, 6.5f, 3.6f), V(21, 13, 0.8f), 0, 0.5f); foreach (var x in new[] { 29.5f, 50.5f }) k.Box(rock, P(x, 10, 15.6f), V(0.8f, 7, 25), 0, 0.5f, false, true);
            // Bracing: the men who roofed this over didn't trust it either.
            foreach (var x in new[] { 4.5f, 29.6f, 58.8f, 85.4f })
            {
                foreach (var z in new[] { 28.35f, 39.65f }) { float h = 8.4f; k.Box(timber, P(x, h / 2, z), V(0.34f, h, 0.34f), 0, 0.5f); k.Box(iron, P(x, 0.2f, z), V(0.42f, 0.4f, 0.42f), 0, 0.5f); k.Box(timber, P(x, h - 1.0f, z + (z < 34 ? 0.9f : -0.9f)), V(0.24f, 0.24f, 2.6f), Quaternion.Euler(z < 34 ? -45 : 45, 0, 0), Vector2.one * 0.5f, true, true); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
                k.Box(timber, P(x, 8.5f, 34), V(0.4f, 0.46f, 12), 0, 0.5f, true, true); k.Box(iron, P(x, 8.2f, 34), V(0.5f, 0.14f, 0.5f), 0, 0.5f, true, true); yield return null;
            }
            // Roots, pipes and a sag of bulbs from one side to the other.
            var rng = new System.Random(8);
            for (int i = 0; i < 26; i++) { float x = 5 + (float)rng.NextDouble() * 82, z = 29 + (float)rng.NextDouble() * 10, y = RockY(x, z) + 0.2f; var p = P(x, y, z); float w = 0.05f; for (int j = 0; j < 4; j++) { var q = p + V((float)rng.NextDouble() * 0.5f - 0.25f, -0.35f - (float)rng.NextDouble() * 0.3f, (float)rng.NextDouble() * 0.5f - 0.25f); k.Tube(root5, p, q, w, 5, false, w * 0.62f); p = q; w *= 0.62f; } }
            k.Tube(iron, P(0, 8.0f, 29.2f), P(92, 8.0f, 29.2f), 0.13f, 10, false); k.Tube(Shapes.Mat(Shapes.Hex("#6E4630"), 0.3f), P(0, 7.6f, 38.9f), P(92, 7.6f, 38.9f), 0.1f, 10, false); yield return null;
            foreach (var (x0, x1) in new[] { (9f, 13f), (33f, 30f), (44f, 48f), (64f, 60f), (79f, 83f) }) Bulbs5(k, P(x0, 7.0f, 28.4f), P(x1, 7.2f, 39.6f), 1.3f, 11, wire, bulb);
            foreach (var z in new[] { 26.5f, 20f, 13.5f, 7.5f }) Bulbs5(k, P(30.3f, 5.6f, z), P(49.7f, 5.8f, z - 1.5f), 1.0f, 15, wire, bulb);
            foreach (var (x, z) in new[] { (15f, 34f), (45f, 33f), (79f, 34f) }) UnderLamp(x, 7.4f, z, "#C9B08A", 15, 9);
            yield return null; var b = k.BuildSteps(root, "Rock", false, true); while (b.MoveNext()) yield return null;
        }

        void Bulbs5(Kit k, Vector3 a, Vector3 b, float sag, int n, Material wire, Material bulb)
        {
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t); for (int i = 0; i < n; i++) { k.Tube(wire, At(i / (float)n), At((i + 1f) / n), 0.012f, 4, false); if (i == 0) continue; var p = At(i / (float)n); k.Cyl(wire, p + V(0, -0.09f, 0), 0.022f, 0.08f, 6); k.Dome(bulb, p + V(0, -0.13f, 0), 0.045f, 0.05f, 8, 3); k.Dome(bulb, p + V(0, -0.13f, 0), 0.045f, -0.06f, 8, 3); }
        }

        // ---------- The elevator's arch ----------

        IEnumerator LiftArch()
        {
            var stone = Surf.Get("ashlar", "#8C8172", 1); var tile = Look.Tile("#DAD3BE", "#8E897C", 0.6f); var green = Look.Tile("#2F5D50", "#1E3F36", 0.6f); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var k = new Kit();
            // An old station entrance: a round arch in the street wall, tiled inside.
            foreach (var x in new[] { 50.95f, 58.05f }) { k.Box(tile, P(x, 1.9f, 42.5f), V(0.1f, 3.8f, 5), 0, 0.5f); k.Box(green, P(x + (x < 54 ? 0.012f : -0.012f), 0.6f, 42.5f), V(0.1f, 1.2f, 5), 0, 0.5f); }
            foreach (var (x0, x1) in new[] { (51f, 53.4f), (55.6f, 58f) }) { k.Box(tile, P((x0 + x1) / 2, 1.9f, 45.05f), V(x1 - x0, 3.8f, 0.1f), 0, 0.5f); k.Box(green, P((x0 + x1) / 2, 0.6f, 45.038f), V(x1 - x0, 1.2f, 0.1f), 0, 0.5f); } k.Box(tile, P(54.5f, 3.35f, 45.05f), V(2.4f, 0.9f, 0.1f), 0, 0.5f, true, true);
            const int n = 14; for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI / n, b = (i + 1) * Mathf.PI / n; Vector3 Q(float t, float r, float z) => P(54.5f - Mathf.Cos(t) * r, 2.0f + Mathf.Sin(t) * r * 0.62f, z); float R = 3.5f;
                k.Quad(tile, Q(b, R, 40.4f), Q(b, R, 45), Q(a, R, 45), Q(a, R, 40.4f), new Vector2(0, i * 0.4f), new Vector2(2.3f, i * 0.4f), new Vector2(2.3f, i * 0.4f + 0.4f), new Vector2(0, i * 0.4f + 0.4f));
                k.Quad(stone, Q(a, R + 0.8f, 40.41f), Q(b, R + 0.8f, 40.41f), Q(b, R - 0.02f, 40.41f), Q(a, R - 0.02f, 40.41f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(tile, Q(b, R, 45.0f), Q(b, 0, 45.0f), Q(a, 0, 45.0f), Q(a, R, 45.0f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); float m = (a + b) / 2; var c = Q(m, R + 0.28f, 39.92f); k.Box(stone, c, V(0.86f, 0.66f, 0.3f), Quaternion.Euler(0, 0, Mathf.Atan2(Mathf.Cos(m) * 0.62f, Mathf.Sin(m)) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true);
            }
            // The wall the arch is cut in, up to the rock.
            var f = new BlockSide { X0 = 50, X1 = 59.5f, Z = 40, S = -1 }; var brick = Surf.Get("brick", "#6E5748", 1); for (int i = 0; i < 16; i++) { float x0 = 50 + i * 0.594f, x1 = x0 + 0.594f, m = (x0 + x1) / 2, d = (m - 54.5f) / 3.5f, y = Mathf.Abs(d) < 1 ? 2 + Mathf.Sqrt(1 - d * d) * 3.5f * 0.62f : 0; FB(k, brick, f, m, (y + 13) / 2, -0.2f, x1 - x0, 13 - y, 0.4f); }
            foreach (var x in new[] { 50.98f, 58.02f }) k.Box(stone, P(x, 1.0f, 39.92f), V(0.5f, 2.0f, 0.3f), 0, 0.5f);
            Neon(k, Shapes.Glow(Shapes.Hex("#59E0B0")), P(52.35f, 5.15f, 39.62f), Vector3.right, Vector3.up, "GOING UP", 0.7f, 0.025f); foreach (var x in new[] { 52.0f, 57.0f }) k.Tube(brass, P(x, 3.6f, 40), P(x, 3.2f, 39.4f), 0.03f, 8);
            LevelLift(k, 54.5f, 45, "5", "#2F5D50"); yield return null;
            var bs = k.BuildSteps(root, "Elevator arch", true, true); while (bs.MoveNext()) yield return null; UnderLamp(54.5f, 3.2f, 42.6f, "#FFE7BE", 9, 4.5f);
        }

        // ---------- The cart tunnel ----------

        /// The cart you ride in, seen from its own middle, floor at 0.3.
        public static void MineCart(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); var iron = Surf.Get("brushed", "#6B5B4C", 1); var rim = Shapes.Mat(Shapes.Hex("#3A3632"), 0.55f); var wood = Surf.Get("planks", "#7A5A3A", 1); var lamp = Shapes.Glow(Shapes.Hex("#FFD98A")); var red = Surf.Get("leather", "#8A2F2A", 1);
            foreach (var s in new[] { -1, 1 }) { k.Box(iron, A(s * 0.56f, 0.72f, 0), new Vector3(0.05f, 0.78f, 1.7f), q * Quaternion.Euler(0, 0, -s * 8), Vector2.one * 0.5f, true, true); k.Box(iron, A(0, 0.72f, s * 0.86f), new Vector3(1.12f, 0.78f, 0.05f), q * Quaternion.Euler(s * 8, 0, 0), Vector2.one * 0.5f, true, true); k.Tube(rim, A(s * 0.62f, 1.11f, -0.93f), A(s * 0.62f, 1.11f, 0.93f), 0.03f, 8); k.Tube(rim, A(-0.62f, 1.11f, s * 0.93f), A(0.62f, 1.11f, s * 0.93f), 0.03f, 8); for (int i = 0; i < 5; i++) k.Dome(rim, A(s * 0.6f, 0.5f, -0.7f + i * 0.35f), 0.025f, 0.02f, 6, 2); }
            k.Box(wood, A(0, 0.33f, 0), new Vector3(1.04f, 0.06f, 1.66f), yaw, 0.5f, true, true); k.Box(red, A(0, 0.55f, -0.42f), new Vector3(0.9f, 0.12f, 0.5f), yaw, 0.5f, true, true); k.Box(red, A(0, 0.86f, -0.72f), new Vector3(0.9f, 0.5f, 0.1f), yaw, 0.5f, true, true);
            foreach (var s in new[] { -0.5f, 0.5f }) foreach (var z in new[] { -0.55f, 0.55f }) { k.Tube(rim, A(s - 0.04f, 0.19f, z), A(s + 0.04f, 0.19f, z), 0.19f, 16); k.Tube(iron, A(s - 0.05f, 0.19f, z), A(s + 0.05f, 0.19f, z), 0.06f, 8); } k.Tube(rim, A(0, 1.12f, 0.95f), A(0, 1.3f, 0.95f), 0.025f, 8); k.Tube(rim, A(0, 1.36f, 0.88f), A(0, 1.36f, 1.06f), 0.1f, 14); k.Tube(lamp, A(0, 1.36f, 1.05f), A(0, 1.36f, 1.075f), 0.08f, 14);
        }

        /// The cart standing on this level's rails, where it stops and where the tunnel swallows it.
        public Transform LevelCart { get; private set; }
        Vector3 cartStop, cartDark;
        void PutCart(Vector3 stop, Vector3 dark) { cartStop = stop; cartDark = dark; var k = new Kit(); MineCart(k, Vector3.zero, 0); LevelCart = new GameObject("Cart").transform; LevelCart.SetParent(root, false); k.Build(LevelCart, "Cart").transform.localPosition = Vector3.zero; MoveCart(0, Mathf.Atan2(dark.x - stop.x, dark.z - stop.z) * Mathf.Rad2Deg); }
        /// t: 0 at the platform, 1 inside the dark. yaw is the way it points.
        public void MoveCart(float t, float yaw) => LevelCart.SetPositionAndRotation(Vector3.Lerp(cartStop, cartDark, t), Quaternion.Euler(0, yaw, 0));
        /// Where you sit in it.
        public Vector3 CartSeat => LevelCart.position + LevelCart.rotation * new Vector3(0, 0.62f, -0.4f);

        /// The first few meters of the tunnel, lined with brick, and then black. dir is the way it goes along x.
        void TunnelStub(Kit k, Vector3 at, int dir)
        {
            var brick = Surf.Get("brick", "#5C4438", 1); float x = at.x + dir * 2, z = at.z; k.Box(brick, P(x, 1.5f, z - 1.6f), V(4, 3, 0.1f), 0, 0.5f); k.Box(brick, P(x, 1.5f, z + 1.6f), V(4, 3, 0.1f), 0, 0.5f); k.Box(brick, P(x, 2.95f, z), V(4, 0.1f, 3.3f), 0, 0.5f, true, true); k.Box(Surf.Get("dirt", "#5A4A3A", 1), P(x, -0.02f, z), V(4, 0.04f, 3.3f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#050505"), 0.05f), P(at.x + dir * 4, 1.5f, z), V(0.06f, 3.2f, 3.4f), 0, 0.5f);
        }

        // ---------- The platform on level 4, behind the iron door ----------

        Transform ironLeaf; bool ironShut;   // the grid counts its blocks, so only a change may be passed on
        /// 0 shut, 1 wide open. The key marked 5 fits it.
        public void IronDoor(float open) { if (ironLeaf == null) return; ironLeaf.localRotation = Quaternion.Euler(0, 98 * Mathf.SmoothStep(0, 1, open), 0); bool shut = open < 0.5f; if (shut == ironShut) return; ironShut = shut; Grid.Block(HouseGrid.ToCell(P(47.5f, 0, 40.5f)), shut); }

        IEnumerator CartRoom(Material stone, Material steel)
        {
            var rust = Surf.Get("brushed", "#7A5A44", 1); var iron = Shapes.Mat(Shapes.Hex("#33302D"), 0.55f); var timber = Surf.Get("timber", "#5A4230", 1); var brick = Surf.Get("brick", "#6B4A3A", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.8f); var k = new Kit();
            MineTrack(k, P(49.2f, 0, 41.6f), P(61.4f, 0, 41.6f)); TunnelStub(k, V(57.1f, 0, 41.6f), 1); PutCart(P(53, 0.09f, 41.6f), P(60, 0.09f, 41.6f)); foreach (var z in new[] { 40.0f, 43.2f }) k.Box(brick, P(56.95f, 1.35f, z), V(0.3f, 2.7f, 0.4f), 0, 0.5f); k.Box(timber, P(56.9f, 2.62f, 41.6f), V(0.34f, 0.3f, 3.6f), 0, 0.5f, true, true); foreach (var z in new[] { 41.1f, 42.1f }) k.Box(timber, P(49.0f, 0.45f, z), V(0.24f, 0.9f, 0.24f), 0, 0.5f); k.Box(timber, P(49.15f, 0.78f, 41.6f), V(0.2f, 0.3f, 1.7f), 0, 0.5f, true, true);
            foreach (var x in new[] { 50.4f, 54.6f }) { foreach (var z in new[] { 37.2f, 42.85f }) k.Box(timber, P(x, 1.35f, z), V(0.24f, 2.7f, 0.24f), 0, 0.5f); k.Box(timber, P(x, 2.62f, 40), V(0.26f, 0.26f, 5.9f), 0, 0.5f, true, true); } k.Box(Shapes.Mat(Shapes.Hex("#D8B23C"), 0.2f), P(52.5f, 0.004f, 40.35f), V(8.6f, 0.006f, 0.1f), 0, 0.5f); for (int i = 0; i < 4; i++) k.Box(Surf.Get("planks", "#957348", 1), P(55.9f - i % 2 * 0.1f, 0.3f + i / 2 * 0.6f, 37.7f + i % 2 * 0.75f), V(0.8f, 0.58f, 0.7f), i * 7, 0.5f, true, true);
            for (int x = 48; x < 57; x++) for (int z = 41; z < 43; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); foreach (var z in new[] { 37.7f, 38.4f }) Grid.Block(HouseGrid.ToCell(P(55.9f, 0, z))); var bs = Built(k, "Cart platform"); while (bs.MoveNext()) yield return null;
            Sign(P(52.5f, 1.9f, 37.06f), 0, "LEVEL 5  ·  PLEASE REMAIN SEATED", "#5A3A22", 3.0f, 0.32f); Station(BoxAt("Cart", V(53, 0.75f, 41.6f), V(2.1f, 1.5f, 1.5f)), "cart", "Cart to level 5", V(53, 0, 39.8f), 0); UnderLamp(51, 2.3f, 39.6f, "#FFC98A", 7, 3.4f); UnderLamp(55.4f, 2.3f, 40.4f, "#FFC98A", 7, 3);
            // The door: iron plate, rivets, one keyhole, and a 5 somebody scratched in it.
            k = new Kit(); k.Box(rust, V(0, 1.05f, 0.5f), V(0.08f, 2.1f, 0.98f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) { foreach (var y in new[] { 0.12f, 1.05f, 1.98f }) k.Box(iron, V(s * 0.045f, y, 0.5f), V(0.02f, 0.12f, 0.96f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) foreach (var y in new[] { 0.12f, 1.05f, 1.98f }) k.Tube(iron, V(s * 0.05f, y, 0.1f + i * 0.2f), V(s * 0.075f, y, 0.1f + i * 0.2f), 0.022f, 8); k.Tube(brass, V(s * 0.04f, 0.92f, 0.82f), V(s * 0.062f, 0.92f, 0.82f), 0.07f, 16); k.Tube(iron, V(s * 0.04f, 0.92f, 0.82f), V(s * 0.068f, 0.92f, 0.82f), 0.02f, 8); k.Tube(iron, V(s * 0.12f, 1.12f, 0.84f), V(s * 0.12f, 1.42f, 0.84f), 0.016f, 8); foreach (var y in new[] { 1.14f, 1.4f }) k.Tube(iron, V(0, y, 0.84f), V(s * 0.12f, y, 0.84f), 0.012f, 6); }
            Neon(k, Shapes.Mat(Shapes.Hex("#D8D2C4"), 0.2f), V(-0.052f, 1.42f, 0.62f), Vector3.back, Vector3.up, "5", 0.34f, 0.012f); ironLeaf = new GameObject("Iron door").transform; ironLeaf.SetParent(root, false); ironLeaf.position = P(47.12f, 0, 40.0f); k.Build(ironLeaf, "Leaf").transform.localPosition = Vector3.zero; IronDoor(0); Station(BoxAt("Iron door", V(47.05f, 1.1f, 40.5f), V(0.5f, 2.2f, 1.1f)), "irondoor", "An iron door marked 5", V(46.5f, 0, 40.5f), 90); yield return null;
        }

        /// Rails on ties, from a to b.
        static void MineTrack(Kit k, Vector3 a, Vector3 b)
        {
            var rail = Shapes.Mat(Shapes.Hex("#8D8175"), 0.75f); var tie = Surf.Get("timber", "#5A4230", 1); var d = b - a; float len = d.magnitude; d /= len; var s = Vector3.Cross(Vector3.up, d); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; foreach (var e in new[] { -0.5f, 0.5f }) { k.Box(rail, (a + b) / 2 + s * e + Vector3.up * 0.075f, new Vector3(0.06f, 0.05f, len), yaw, 0.5f); k.Box(rail, (a + b) / 2 + s * e + Vector3.up * 0.05f, new Vector3(0.12f, 0.02f, len), yaw, 0.5f); }
            for (float t = 0.3f; t < len; t += 0.7f) k.Box(tie, a + d * t + Vector3.up * 0.02f, new Vector3(1.5f, 0.045f, 0.2f), yaw, 0.5f);
        }

        IEnumerator CartEnd()
        {
            var timber = Surf.Get("timber", "#6B4E33", 1); var brick = Surf.Get("brick", "#6B4A3A", 1); var k = new Kit(); MineTrack(k, P(-4.6f, 0, 34.2f), P(5.2f, 0, 34.2f)); PutCart(P(3.3f, 0.09f, 34.2f), P(-3.4f, 0.09f, 34.2f)); TunnelStub(k, V(-0.8f, 0, 34.2f), -1);
            // A brick mouth, black past the first bend, and a buffer made of railway ties.
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 8; k.Box(brick, P(0.1f, 1.7f + Mathf.Sin(a) * 1.35f, 34.2f - Mathf.Cos(a) * 1.55f), V(0.5f, 0.62f, 0.4f), Quaternion.Euler((i * 22.5f - 90), 0, 0), Vector2.one * 0.5f, true, true); } foreach (var z in new[] { 32.65f, 35.75f }) k.Box(brick, P(0.1f, 0.85f, z), V(0.5f, 1.7f, 0.4f), 0, 0.5f);
            foreach (var z in new[] { 33.7f, 34.7f }) { k.Box(timber, P(5.5f, 0.45f, z), V(0.24f, 0.9f, 0.24f), 0, 0.5f); k.Box(timber, P(5.8f, 0.36f, z), V(0.9f, 0.2f, 0.2f), Quaternion.Euler(0, 0, -42), Vector2.one, true, true); } k.Box(timber, P(5.36f, 0.78f, 34.2f), V(0.2f, 0.3f, 1.7f), 0, 0.5f, true, true);
            var b = k.BuildSteps(root, "Cart tunnel", true, true); while (b.MoveNext()) yield return null; for (int x = 0; x < 6; x++) for (int z = 33; z < 36; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            Station(BoxAt("Cart", V(3.3f, 0.75f, 34.2f), V(2.1f, 1.5f, 1.5f)), "cart", "Cart to the Commission", V(3.3f, 0, 32.4f), 0); Sign(P(0.42f, 3.45f, 34.2f), 90, "CARTS  ·  MIND YOUR HAT", "#5A3A22", 2.0f, 0.3f); UnderLamp(2.2f, 3.0f, 33.2f, "#FFC98A", 8, 4);
        }

        /// The tunnel between: brick, two rails, a lamp every so often. It slides past; you and the cart stay put.
        IEnumerator CartShaftSteps()
        {
            entryAt = P(4, 0, 40); const float every = 8; float half = 40; var tilt = new GameObject("Cart").transform; tilt.SetParent(root, false); tilt.position = P(4, 0.55f, 40); ChuteTilt = tilt;
            var k = new Kit(); MineCart(k, V(0, -0.62f, 0.2f), 0); var cart = k.Build(tilt, "Cart", false); cart.transform.localPosition = Vector3.zero; yield return null;
            var brick = Surf.Get("brick", "#7A5846", 1); var dark = Surf.Get("dirt", "#5A4A3A", 1); var iron = Shapes.Mat(Shapes.Hex("#3A3632"), 0.5f); var lamp = Shapes.Glow(Shapes.Hex("#FFC36B")); var timber = Surf.Get("timber", "#5A4230", 1); var chalk = Shapes.Mat(Shapes.Hex("#6FBF8A"), 0.1f); k = new Kit(); const int n = 9; const float R = 1.75f, y0 = -0.72f;
            for (float z = -half; z < half; z += every)
            {
                Vector3 Q(int i, float q) { float a = Mathf.Lerp(-0.42f, Mathf.PI + 0.42f, i / (float)n); return V(-Mathf.Cos(a) * R, y0 + 1.1f + Mathf.Sin(a) * R, q); }
                for (int i = 0; i < n; i++) k.Quad(brick, Q(i + 1, z), Q(i + 1, z + every), Q(i, z + every), Q(i, z), new Vector2(0, i * 0.35f), new Vector2(every / 2, i * 0.35f), new Vector2(every / 2, i * 0.35f + 0.35f), new Vector2(0, i * 0.35f + 0.35f));
                k.Box(dark, V(0, y0 - 0.03f, z + every / 2), V(3.4f, 0.06f, every), 0, 0.5f); foreach (var s in new[] { -1, 1 }) k.Box(dark, V(s * 1.62f, y0 + 0.2f, z + every / 2), V(0.24f, 0.46f, every), 0, 0.5f); MineTrack(k, V(0, y0, z), V(0, y0, z + every)); foreach (var s in new[] { -1, 1 }) k.Box(timber, V(s * 1.45f, y0 + 0.95f, z + 6), V(0.2f, 1.9f, 0.24f), 0, 0.5f); k.Box(timber, V(0, y0 + 2.0f, z + 6), V(3.1f, 0.24f, 0.26f), 0, 0.5f, true, true);
                k.Box(iron, V(-1.42f, y0 + 1.75f, z + 2), V(0.14f, 0.24f, 0.2f), 0, 0.5f, true, true); k.Box(lamp, V(-1.33f, y0 + 1.75f, z + 2), V(0.06f, 0.16f, 0.13f), 0, 0.5f, true, true); k.Tube(iron, V(-1.5f, y0 + 1.95f, z), V(-1.5f, y0 + 1.95f, z + every), 0.02f, 5, false); Lizard(k, chalk, V(1.6f, y0 + 1.05f, z + 3.4f), Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, 90), 0.7f); yield return null;
            }
            foreach (var s in new[] { -1, 1 }) k.Box(Shapes.Mat(Shapes.Hex("#050505"), 0.05f), V(0, y0 + 1.4f, s * half), V(3.8f, 3.2f, 0.1f), 0, 0.5f); var go = k.Build(tilt, "Tunnel", false); go.transform.localPosition = Vector3.zero; ShaftBand = go.transform; BandEvery = every; bandHome = Vector3.zero; bandDir = Vector3.back; yield return null; UnderLamp(3.4f, 1.9f, 38.6f, "#FFCE8C", 7, 2.2f); UnderLamp(4, 1.6f, 44.5f, "#FFCE8C", 9, 2.6f);
        }
    }
}
