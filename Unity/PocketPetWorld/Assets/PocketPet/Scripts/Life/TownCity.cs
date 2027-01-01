using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple City, the big downtown east of the Flats: seven avenues and seven cross streets,
    /// blocks of towers, shop rows, plazas and parking, and Loop 1, a divided highway ring
    /// around the whole map with numbered exits. Far blocks swap to low-detail models so the
    /// phone stays quick.
    public partial class Town
    {
        public const float LoopN = 70, LoopS = -390, LoopW = -170, LoopE = 740;
        public static readonly Rect CityArea = new Rect(300, -340, 425, 335);
        static readonly float[] Avenues = { 350, 410, 470, 530, 590, 650, 710 };
        static readonly string[] AvenueNames = { "Grand Avenue", "Pine Avenue", "Market Avenue", "Liberty Avenue", "Union Avenue", "Harbor Avenue", "Bay Avenue" };
        static readonly float[] CityStreets = { -12.1f, -60, -112, -160, -206, -260, -330 };

        /// The middle of every crossing downtown.
        public static IEnumerable<Vector3> CityCrossings() { foreach (float x in Avenues) foreach (float z in CityStreets) yield return new Vector3(x, 0, z); }

        public class CityBlock { public GameObject Near, Far; public Vector3 Center; }
        public readonly List<CityBlock> CityBlocks = new List<CityBlock>();

        static readonly string[] Towers = { "building-skyscraper-a", "building-skyscraper-b", "building-skyscraper-c", "building-skyscraper-d", "building-skyscraper-e" };
        static readonly string[] LowTowers = { "low-detail-building-a", "low-detail-building-c", "low-detail-building-e", "low-detail-building-g", "low-detail-building-i", "low-detail-building-k", "low-detail-building-wide-a" };
        static readonly string[] CityShops = { "building-a", "building-b", "building-c", "building-d", "building-e", "building-f", "building-g", "building-h", "building-i", "building-j", "building-k", "building-l", "building-m", "building-n" };
        static readonly (string name, string color)[] CitySigns =
        {
            ("Northline Bank", "#1E3A5F"), ("Copper Kettle", "#9A5B2E"), ("Neon Noodle", "#C2366B"), ("Grand Hotel", "#6B4E2E"),
            ("Vista Tower", "#2D6CDF"), ("Metro Mart", "#3E9E5C"), ("Skyline Fitness", "#E5484D"), ("Harbor News", "#3A3F4C"),
            ("Ruby Diner", "#B23A48"), ("Atlas Insurance", "#355C7D"), ("Bloom Florist", "#D46A92"), ("Iron & Ink", "#2F3542"),
        };

        /// The new roads: Loop 1, the city avenues and cross streets. Called before the
        /// crossing nodes are built, so everything links up.
        void CityRoads()
        {
            Roads.Add(new Road { Name = "Loop 1", Horizontal = true, At = LoopN, From = LoopW, To = LoopE, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Loop 1", Horizontal = true, At = LoopS, From = LoopW, To = LoopE, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Loop 1", Horizontal = false, At = LoopW, From = LoopS, To = LoopN, Width = 16, Highway = true });
            Roads.Add(new Road { Name = "Loop 1", Horizontal = false, At = LoopE, From = LoopS, To = LoopN, Width = 16, Highway = true });
            for (int i = 0; i < Avenues.Length; i++)
                Roads.Add(new Road { Name = AvenueNames[i], Horizontal = false, At = Avenues[i], From = LoopS, To = Avenues[i] > RingW && Avenues[i] < RingE ? RingN : LoopN, Width = 10, City = true });   // most run on north through Skyline Downtown
            Roads.Add(new Road { Name = "1st Street", Horizontal = true, At = -60, From = 290, To = LoopE, Width = 9, City = true });
            Roads.Add(new Road { Name = "4th Street", Horizontal = true, At = -260, From = 290, To = LoopE, Width = 9, City = true });
            // Starts clear of I-35, which comes down to 2.3 m over x 291..303 (cars ran into its side).
            Roads.Add(new Road { Name = "Harbor Boulevard", Horizontal = true, At = -330, From = 306, To = LoopE, Width = 10, City = true });
        }

        // ---------- Loop 1 ----------

        void LoopHighway()
        {
            int exitNo = 10;
            var deckLanes = new List<Rect>();
            foreach (var r in Roads)
            {
                if (!r.Highway || r.Wide) continue;
                var along = Nodes.FindAll(n => (r.Horizontal ? n.H : n.V) == r);
                along.Sort((a, b) => (r.Horizontal ? a.P.x : a.P.z).CompareTo(r.Horizontal ? b.P.x : b.P.z));
                // Concrete divider between exits.
                for (int i = 0; i + 1 < along.Count; i++)
                {
                    float s0 = (r.Horizontal ? along[i].P.x : along[i].P.z) + (IsOverpass(along[i]) ? 0 : 10), s1 = (r.Horizontal ? along[i + 1].P.x : along[i + 1].P.z) - (IsOverpass(along[i + 1]) ? 0 : 10);
                    if (s1 - s0 < 2) continue;
                    foreach (var (f0, f1) in FlatParts(r, s0, s1))
                    {
                        if (f1 - f0 < 0.5f || r.Mountain) continue;     // up there the road is on the mountainside, and has no divider
                        var c = r.Horizontal ? V((f0 + f1) / 2, 0.4f, r.At) : V(r.At, 0.4f, (f0 + f1) / 2);
                        Shapes.Box(root, c, r.Horizontal ? V(f1 - f0, 0.8f, 0.5f) : V(0.5f, 0.8f, f1 - f0), Jersey, "Divider");
                        AddGroundMedian(r, f0, f1, 0.25f, r.Horizontal ? new Rect(f0, r.At - 0.3f, f1 - f0, 0.6f) : new Rect(r.At - 0.3f, f0, 0.6f, f1 - f0));
                    }
                    // White lane lines either side of the divider (on an overpass they follow the deck).
                    for (float s = s0; s < s1 - 3; s += 9)
                        foreach (int side in new[] { -1, 1 })
                        {
                            float off = r.At + side * r.Width / 4;
                            if (Elevated(r, s) || Elevated(r, s + 3)) { deckLanes.Add(r.Horizontal ? new Rect(s, off - 0.07f, 3, 0.14f) : new Rect(off - 0.07f, s, 0.14f, 3)); continue; }
                            Shapes.Box(root, r.Horizontal ? V(s + 1.5f, 0.021f, off) : V(off, 0.023f, s + 1.5f), r.Horizontal ? V(3, 0.01f, 0.14f) : V(0.14f, 0.01f, 3), White, "Lane");
                        }
                }
                // Exit gantries before every crossing that isn't a loop corner.
                foreach (var n in along)
                {
                    var cross = r.Horizontal ? n.V : n.H;
                    if (cross.Highway) continue;
                    if (IsOverpass(n)) { exitNo++; continue; }     // flies over: no exit here
                    foreach (int dir in new[] { -1, 1 })
                    {
                        float s = (r.Horizontal ? n.P.x : n.P.z) + dir * 26;
                        if (s < r.From + 12 || s > r.To - 12) continue;
                        // Not with a post in a road that runs close by.
                        float off = r.Width / 2 + 0.6f; int tries = 0;
                        while (tries < 12 && DeckOn(r, s) <= 0.05f && (r.Horizontal ? PostOnRoad(s, r.At - off) || PostOnRoad(s, r.At + off) : PostOnRoad(r.At - off, s) || PostOnRoad(r.At + off, s))) { s += dir * 2; tries++; }
                        if (tries == 12 || s < r.From + 12 || s > r.To - 12) continue;
                        float lift = DeckOn(r, s);
                        var g = new GameObject("Exit gantry").transform;
                        g.SetParent(root, false);
                        g.position = r.Horizontal ? V(s, lift, r.At) : V(r.At, lift, s);
                        g.rotation = Quaternion.Euler(0, r.Horizontal ? 90 : 0, 0);
                        float half = lift > 0.05f ? r.Width / 2 - 0.15f : r.Width / 2 + 0.6f;
                        Shapes.Box(g, V(-half, 3.4f, 0), V(0.3f, 6.8f, 0.3f), Pole, "Post");
                        Shapes.Box(g, V(half, 3.4f, 0), V(0.3f, 6.8f, 0.3f), Pole, "Post");
                        Shapes.Box(g, V(0, 6.6f, 0), V(half * 2 + 0.4f, 0.35f, 0.35f), Pole, "Beam");
                        // Over the lanes coming toward the exit, facing the drivers.
                        float yaw = r.Horizontal ? (dir < 0 ? 270 : 90) : (dir < 0 ? 180 : 0);
                        var signAt = (r.Horizontal ? V(s, 5.5f + lift, r.At + (dir < 0 ? -3.6f : 3.6f)) : V(r.At + (dir < 0 ? 3.6f : -3.6f), 5.5f + lift, s));
                        Sign(signAt, yaw, "EXIT " + exitNo + "  " + cross.Name, "#1F6B45", 7.2f, 1.3f);
                        if (lift > 0.05f) continue;
                        var p0 = g.position - g.right * half; var p1 = g.position + g.right * half;
                        Solids.Add(new Rect(p0.x - 0.2f, p0.z - 0.2f, 0.4f, 0.4f));
                        Solids.Add(new Rect(p1.x - 0.2f, p1.z - 0.2f, 0.4f, 0.4f));
                    }
                    exitNo++;
                }
            }
            Stripes(deckLanes, 0.021f, White, "Loop 1 deck lanes");
            Sign(V(LoopE - 12, 2.6f, -40), 90, "LOOP 1", "#2D6CDF", 3.4f, 1.2f);
            Pins.Add((new Vector2(LoopE, -160), Shapes.Hex("#2D6CDF"), "Loop 1"));
        }

        // ---------- Maple City ----------

        void City()
        {
            Map.Add((CityArea, Shapes.Hex("#6E7486"), 1));
            int k = 0;
            for (int i = 0; i + 1 < Avenues.Length; i++)
                for (int j = 0; j + 1 < CityStreets.Length; j++)
                {
                    float ax = Avenues[i], bx = Avenues[i + 1];
                    float top = CityStreets[j], bottom = CityStreets[j + 1];
                    var topRoad = Roads.Find(r => r.Horizontal && Mathf.Abs(r.At - top) < 0.2f && r.From <= ax && r.To >= bx);
                    var botRoad = Roads.Find(r => r.Horizontal && Mathf.Abs(r.At - bottom) < 0.2f && r.From <= ax && r.To >= bx);
                    float tw = topRoad != null ? topRoad.Width / 2 : 4.5f, bw = botRoad != null ? botRoad.Width / 2 : 4.5f;
                    var inner = Rect.MinMaxRect(ax + 5 + Sidewalk + 0.4f, bottom + bw + Sidewalk + 0.4f, bx - 5 - Sidewalk - 0.4f, top - tw - Sidewalk - 0.4f);
                    Block(inner, k++, i, j);
                }
            // A gateway sign where Maple Lane comes in from the Flats.
            Sign(V(318, 3.2f, -6.5f), 180, "MAPLE CITY", "#1E3A5F", 4.6f, 1.2f);
            Pins.Add((new Vector2(560, -136), Shapes.Hex("#1E3A5F"), "Maple City"));
        }

        void Block(Rect inner, int k, int col, int row)
        {
            if (col == 3 && row == 4) { AddGarage(2, "Maple City Garage", inner, new Vector2(inner.center.x - ParkingGarage.W / 2, inner.yMin + 1), 4, "#1FA37A"); return; }
            var near = new GameObject("City block " + k);
            near.transform.SetParent(root, false);
            var far = new GameObject("City block far " + k);
            far.transform.SetParent(root, false);
            Look.Ground(near.transform, inner, 0.02f, Look.Concrete(0.35f), "Block paving");
            var blk = new CityBlock { Near = near, Far = far, Center = V(inner.center.x, 0, inner.center.y) };
            CityBlocks.Add(blk);

            // City Hall Plaza in the middle of downtown; other blocks mix towers, shops, plazas and parking.
            bool hall = col == 3 && row == 2;
            int kind = hall ? 9 : (k * 7 + row * 3) % 6;
            if (col == 0 && row == 1) { PoliceHQ(near.transform, inner); far.SetActive(false); return; }
            if (col == 2 && row == 3) { NightlifeBlock(near.transform, far.transform, inner); far.SetActive(false); return; }
            if (col == 3 && row == 3) { LoungeBlock(near.transform, far.transform, inner); far.SetActive(false); return; }
            if (col == 1 && row == 3) { BowlBlock(near.transform, far.transform, inner); far.SetActive(false); return; }
            if (hall) { Plaza(near.transform, inner, true); Pins.Add((inner.center, Shapes.Hex("#C9A227"), "City Hall")); far.SetActive(false); return; }
            float tall = col >= 100 ? 1.45f : 1;      // Skyline Downtown goes higher
            switch (kind)
            {
                case 2:   // towers round a pocket park
                    TowersOn(inner, k, kind, tall);
                    Plaza(near.transform, Rect.MinMaxRect(inner.center.x + 2, inner.center.y + 2, inner.xMax - 2, inner.yMax - 2), false);
                    break;
                case 3:   // shop rows on both streets
                    var shell = new Kit { Chart = true }; var fronts = OpenFronts(inner);
                    RowOn(shell, fronts, inner, true, k); RowOn(shell, fronts, inner, false, k + 3);
                    CloseFronts(fronts, shell, "City row " + k);
                    break;
                case 5:   // towers and a parking lot
                    TowersOn(inner, k, kind, tall);
                    ParkingLotIn(near.transform, Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2));
                    break;
                default:
                    TowersOn(inner, k, kind, tall);
                    break;
            }
            far.SetActive(false);
        }

        // ---------- Maple Police HQ ----------

        public Vector3 HQDoor { get; private set; }
        public Vector3 HQGate { get; private set; }
        public readonly List<Vector3> HQBays = new List<Vector3>();

        void PoliceHQ(Transform parent, Rect inner)
        {
            float bx = inner.center.x, bz = inner.yMin + 10;
            var foot = new Rect(bx - 20, bz - 9, 40, 18);
            var kit = new Kit { Chart = true }; var fronts = OpenFronts(inner);
            CityBuilding(kit, fronts, foot, CivicLook, 3, 2, 0, 4, false, "Maple Police", false);
            Belt(kit, Pt("#1E2A50", 0.45f), foot, 4.62f, 4.85f, 0.1f);
            // Blue lamps either side of the doors.
            foreach (int e in new[] { -1, 1 })
            {
                var at = V(bx + e * 5.4f, 0, bz + 10.2f);
                kit.Cyl(Pt("#20242C", 0.5f), at, 0.14f, 0.3f, 10); kit.Cyl(Pt("#20242C", 0.5f), at, 0.06f, 2.5f, 8); kit.Dome(Shapes.Glow(Shapes.Hex("#5B8CFF")), at + V(0, 2.65f, 0), 0.22f, 0.24f, 12, 4); kit.Dome(Shapes.Glow(Shapes.Hex("#5B8CFF")), at + V(0, 2.65f, 0), 0.22f, -0.2f, 12, 3);
            }
            ShadeFoot(kit, foot);
            CloseFronts(fronts, kit, "Police HQ");
            Sign(V(bx, 10.3f, bz + 9.12f), 0, "MAPLE POLICE", "#1E2A50", 9, 1.3f, parent);
            // Badge over the door.
            var badge = Shapes.Cylinder(parent, V(bx, 12.3f, bz + 9.14f), V(1.7f, 0.06f, 1.7f), Shapes.Mat(Shapes.Hex("#E3B341"), 0.8f), "Badge");
            badge.transform.rotation = Quaternion.Euler(90, 0, 0);
            // Flag pole.
            Shapes.Cylinder(parent, V(bx + 16, 5, bz + 11.5f), V(0.15f, 5, 0.15f), Pole, "Flag pole");
            Shapes.Box(parent, V(bx + 16.9f, 9.1f, bz + 11.5f), V(1.8f, 1.1f, 0.04f), Shapes.Mat(Shapes.Hex("#2D4C8F"), 0.2f), "Flag");
            Map.Add((foot, Shapes.Hex("#2D4C8F"), 3));
            HQDoor = V(bx, 0, bz + 10.8f);
            // The lot between the station and 1st Street, with nose-in bays.
            var lot = Rect.MinMaxRect(inner.xMin + 1, bz + 12.5f, inner.xMax - 1, inner.yMax - 0.5f);
            Look.Ground(parent, lot, 0.035f, Look.Asphalt(), "HQ lot");
            Map.Add((lot, MapLot, 2));
            int bays = Mathf.FloorToInt((lot.width - 4) / 3.2f);
            float bayZ = lot.yMin + 3.2f;
            for (int i = 0; i < bays; i++)
            {
                float x = lot.xMin + 2 + 1.6f + i * 3.2f;
                Shapes.Box(parent, V(x - 1.6f, 0.045f, bayZ), V(0.12f, 0.01f, 5), White, "Bay line");
                HQBays.Add(V(x, 0, bayZ));
                // Parked cruisers in some bays.
                if (i % 3 == 1)
                    ParkedCars.Put("bl-police", V(x, 0.03f, bayZ), 180, "#1E2A50");
            }
            HQGate = V(inner.center.x, 0, inner.yMax + 1);
            Town.Sign(V(inner.xMax - 3, 2.2f, inner.yMax - 1), 0, "POLICE ONLY", "#1E2A50", 2.6f, 0.6f, parent);
            Pins.Add((new Vector2(bx, bz), Shapes.Hex("#2D4C8F"), "Police HQ"));
        }

        /// A three-tier stone fountain in a paved ring, with paths out to the four sidewalks and benches round it.
        void Fountain(Transform parent, Vector3 c, float rad, Rect lawn)
        {
            var k = new Kit { Chart = true }; var stone = Sf("ashlar", "#D3CABA"); var smooth = Sf("marble", "#DCD5C8"); var pave = Sf("slabs", "#C2BAAB"); var up = Vector3.up; const int n = 36;
            var water = Surf.Water("#2C7C96", 0.7f); var fall = Shapes.Mat(new Color(0.86f, 0.93f, 0.96f), 0.95f);
            k.Disc(pave, c + up * 0.03f, rad + 3.2f, n);
            foreach (var (x, z, w, d) in new[] { (lawn.center.x, (lawn.yMin + c.z - rad) / 2, 2.6f, c.z - rad - lawn.yMin), ((lawn.xMin + c.x - rad) / 2, c.z, c.x - rad - lawn.xMin, 2.6f), ((lawn.xMax + c.x + rad) / 2, c.z, lawn.xMax - c.x - rad, 2.6f) })
                k.Box(pave, V(x, c.y + 0.005f, z), V(w, 0.03f, d));
            void Bowl(Vector3 at, float r, float high, float lip, float foot)
            {
                k.Cyl(smooth, at, foot, high, n, false, 0.5f, r); k.Ring(smooth, at + up * high, r, lip, n); k.Ring(smooth, at + up * high, r - 0.12f, lip, n, 0, 360, true);
                for (int i = 0; i < n; i++) { float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n; Vector3 O(float a, float g) => at + V(Mathf.Cos(a) * g, high + lip, Mathf.Sin(a) * g); k.Quad(smooth, O(a0, r), O(a0, r - 0.12f), O(a1, r - 0.12f), O(a1, r), Vector2.zero, Vector2.up * 0.1f, Vector2.one * 0.1f, Vector2.right * 0.1f); }
                k.Disc(water, at + up * (high + lip * 0.75f), r - 0.1f, n);
            }
            // The basin, with a step round it, then two bowls and a finial.
            k.Cyl(stone, c, rad + 0.35f, 0.14f, n); k.Ring(stone, c, rad, 0.62f, n); k.Ring(stone, c, rad - 0.4f, 0.62f, n, 0, 360, true);
            k.Ring(smooth, c + up * 0.55f, rad + 0.06f, 0.12f, n);
            for (int i = 0; i < n; i++) { float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n; Vector3 O(float a, float g) => c + V(Mathf.Cos(a) * g, 0.67f, Mathf.Sin(a) * g); k.Quad(smooth, O(a0, rad + 0.06f), O(a0, rad - 0.42f), O(a1, rad - 0.42f), O(a1, rad + 0.06f), Vector2.zero, Vector2.up * 0.24f, new Vector2(0.3f, 0.24f), new Vector2(0.3f, 0)); }
            k.Disc(water, c + up * 0.5f, rad - 0.38f, n);
            k.Cyl(stone, c, 0.6f, 1.0f, 8, true, 0.5f, 0.45f); k.Cyl(smooth, c + up, 0.3f, 0.5f, 14, true, 0.5f, 0.2f);
            Bowl(c + up * 1.45f, rad * 0.5f, 0.3f, 0.14f, 0.22f); k.Cyl(smooth, c + up * 1.75f, 0.24f, 0.85f, 14, true, 0.5f, 0.14f);
            Bowl(c + up * 2.55f, rad * 0.27f, 0.22f, 0.1f, 0.15f); k.Cyl(smooth, c + up * 2.75f, 0.13f, 0.35f, 12, true, 0.5f, 0.07f); k.Dome(smooth, c + up * 3.1f, 0.13f, 0.24f, 12, 4);
            // Water running over the lips.
            var wet = new Kit();
            void Spill(float r, float from, float to, int streams)
            {
                for (int i = 0; i < streams; i++)
                {
                    float a = i * Mathf.PI * 2 / streams; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 At(float t) => c + o * (r + 0.16f * t) + up * Mathf.Lerp(from, to, t * t);
                    for (int s = 0; s < 3; s++) wet.Tube(fall, At(s / 3f), At((s + 1) / 3f), 0.017f - s * 0.004f, 5, false);
                }
            }
            Spill(rad * 0.5f + 0.02f, 1.88f, 0.5f, 30); Spill(rad * 0.27f + 0.02f, 2.86f, 1.85f, 18);

            // Benches looking in.
            var wood = Sf("timber", "#8A6142"); var iron = Pt("#25292C", 0.5f);
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, 45 + i * 90, 0); var at = c + turn * V(0, 0.03f, rad + 2.5f);
                for (int s = 0; s < 4; s++) k.Box(wood, at + turn * V(0, 0.45f, -0.2f + s * 0.13f), V(1.9f, 0.035f, 0.1f), turn, Vector2.one * 0.5f, true, true);
                for (int s = 0; s < 3; s++) k.Box(wood, at + turn * V(0, 0.6f + s * 0.14f, 0.3f + s * 0.03f), V(1.9f, 0.1f, 0.03f), turn, Vector2.one * 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(iron, at + turn * V(e * 0.8f, 0.22f, 0), V(0.05f, 0.44f, 0.5f), turn, Vector2.one * 0.5f); k.Box(iron, at + turn * V(e * 0.8f, 0.68f, 0.35f), V(0.05f, 0.5f, 0.05f), turn, Vector2.one * 0.5f); }
            }
            k.Build(parent, "Fountain", true, true); wet.Build(parent, "Fountain water", false, true);
        }

        void Plaza(Transform parent, Rect r, bool cityHall)
        {
            Look.Ground(parent, r, 0.03f, Look.Lawn(0.4f), "Plaza lawn");
            Map.Add((r, MapPark, 2));
            var c = r.center;
            float rad = Mathf.Min(r.width, r.height) * (cityHall ? 0.16f : 0.2f);
            Fountain(parent, V(c.x, 0.03f, c.y), rad / 2, r);
            Solids.Add(new Rect(c.x - rad / 2, c.y - rad / 2, rad, rad));
            foreach (var (dx, dz) in new[] { (-0.38f, -0.38f), (0.38f, -0.38f), (-0.38f, 0.38f), (0.38f, 0.38f) })
            {
                var at = V(c.x + dx * r.width, 0, c.y + dz * r.height);
                Catalog.Spawn(parent, new[] { "CommonTree_2", "tree-large" }, at, at.x * 31, V(3, 6, 3), true, "Tree");
                Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
            }
            if (cityHall)
            {
                CityHall(c.x, r.yMax - 7, parent); HallFront = V(c.x, 0, r.yMax - 7);
            }
        }

        /// The middle of City Hall. Its steps go down toward -z.
        public static Vector3 HallFront;

        /// City Hall: steps up to a row of columns under a pediment, two wings of tall windows, and a
        /// green copper dome on a ring of smaller columns.
        void CityHall(float cx, float cz, Transform parent)
        {
            var k = new Kit { Chart = true }; var s = LookOf(CivicLook);
            var stone = Sf("ashlar", "#E9E3D5"); var smooth = Sf("concrete", "#E6E0D2"); var copper = Sf("brushed", "#6F9C8A"); var gold = Pt("#D8B04A", 0.65f); var bronze = Pt("#4A3A26", 0.55f);
            Vector3 P(float x, float y, float z) => V(cx + x, y, cz + z);
            const float ground = 1.2f, high = 8.0f;     // the main floor, and the height of the columns
            // Body and wings, up on a stone base.
            var body = new Rect(cx - 14, cz - 2.5f, 28, 8.5f);
            Belt(k, stone, body, 0, ground, 0.3f); Belt(k, smooth, body, ground, ground + 0.18f, 0.4f);
            Shaft(k, s, body, ground + 0.18f, 2, 5);
            float roof = ground + 0.18f + 2 * s.Cell.y;
            Belt(k, smooth, body, roof, roof + 0.35f, 0.15f); Belt(k, smooth, body, roof + 0.35f, roof + 0.6f, 0.55f);
            RoofTop(k, s, body, roof + 0.58f, 0.7f, 3, false);
            for (int i = 0; i < 4; i++) { var e = new Side(body, i); for (float x = 0.2f; x < e.Wide - 0.2f; x += 0.7f) e.Box(k, smooth, x, x + 0.3f, roof + 0.12f, roof + 0.35f, 0.45f); }
            // The steps, with a cheek wall and a lamp at each end.
            const int treads = 8;
            for (int t = 0; t < treads; t++) k.Box(smooth, P(0, ground * (t + 1) / treads / 2, -5.9f + t * 0.17f - 0.1f + 1.0f), V(17, ground * (t + 1) / treads, 2.2f), 0, 0.5f);
            k.Box(stone, P(0, ground / 2, -3.4f), V(18, ground, 2.6f));
            foreach (int e in new[] { -1, 1 })
            {
                k.Block(stone, P(e * 9.0f, 0, -5.0f), V(1.0f, ground + 0.25f, 3.6f)); k.Cyl(bronze, P(e * 9, ground + 0.25f, -6.2f), 0.2f, 0.3f, 10); k.Cyl(bronze, P(e * 9, ground + 0.5f, -6.2f), 0.06f, 2.1f, 8);
                foreach (var (dx, dy) in new[] { (0f, 2.75f), (-0.35f, 2.45f), (0.35f, 2.45f) }) { var at = P(e * 9 + dx, ground + dy, -6.2f); k.Dome(Shapes.Glow(Shapes.Hex("#FFE9C4")), at, 0.17f, 0.19f, 10, 4); k.Dome(Shapes.Glow(Shapes.Hex("#FFE9C4")), at, 0.17f, -0.14f, 10, 3); if (dx != 0) k.Tube(bronze, P(e * 9, ground + 2.2f, -6.2f), at + V(0, -0.12f, 0), 0.03f, 6); }
            }
            // Fluted columns: a square foot, a rounded base, a shaft that narrows, a carved head.
            for (int i = 0; i < 6; i++)
            {
                var at = P(-7.5f + i * 3f, ground, -4.0f); float shaft = high - ground - 1.35f;
                k.Block(smooth, at, V(1.2f, 0.2f, 1.2f)); k.Cyl(smooth, at + V(0, 0.2f, 0), 0.56f, 0.12f, 20); k.Cyl(smooth, at + V(0, 0.32f, 0), 0.5f, 0.12f, 20);
                k.Cyl(smooth, at + V(0, 0.44f, 0), 0.42f, shaft, 20, false, 0.5f, 0.35f);
                for (int f = 0; f < 16; f++) { float a = (f + 0.5f) * Mathf.PI / 8; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(smooth, at + V(0, 0.5f, 0) + d * 0.425f, at + V(0, 0.4f + shaft, 0) + d * 0.355f, 0.035f, 4, false); }
                k.Cyl(smooth, at + V(0, 0.44f + shaft, 0), 0.36f, 0.55f, 16, false, 0.5f, 0.58f); for (int f = 0; f < 8; f++) { float a = f * Mathf.PI / 4; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Dome(smooth, at + V(0, 0.6f + shaft, 0) + d * 0.42f, 0.13f, 0.32f, 6, 3); }
                k.Block(smooth, at + V(0, 0.99f + shaft, 0), V(1.15f, 0.16f, 1.15f));
            }
            // What they carry: beam, frieze with the name, pediment.
            float top = high - 0.2f;
            k.Box(smooth, P(0, top + 0.3f, -3.35f), V(17.4f, 0.6f, 2.6f), 0, 0.5f, true, true); k.Box(stone, P(0, top + 0.95f, -3.35f), V(17.2f, 0.7f, 2.5f)); k.Box(smooth, P(0, top + 1.4f, -3.5f), V(18.4f, 0.22f, 3.3f), 0, 0.5f, true, true);
            Vector3 L = P(-9.2f, top + 1.5f, -5.1f), R = P(9.2f, top + 1.5f, -5.1f), M = P(0, top + 4.2f, -5.1f); var back = V(0, 0, 4.6f); var set = V(0, 0, 0.35f);
            k.Tri(stone, L + set, M + set, R + set, Vector2.zero, new Vector2(4.6f, 1.3f), new Vector2(9.2f, 0));
            foreach (var (a, b) in new[] { (L, M), (M, R) }) { k.Face(copper, a + V(0, 0.3f, 0), a + back + V(0, 0.3f, 0), b + back + V(0, 0.3f, 0), b + V(0, 0.3f, 0), Vector2.one * 0.5f); k.Face(smooth, a, a + V(0, 0.3f, 0), b + V(0, 0.3f, 0), b, Vector2.one * 0.5f); k.Face(smooth, a, b, b + set, a + set, Vector2.one * 0.5f); }
            k.Cyl(gold, P(0, top + 2.6f, -4.72f), 0.02f, 0.01f, 6); k.Tube(gold, P(0, top + 2.55f, -4.85f), P(0, top + 2.55f, -4.72f), 0.75f, 24); k.Tube(Pt("#1E3A5F", 0.4f), P(0, top + 2.55f, -4.88f), P(0, top + 2.55f, -4.84f), 0.6f, 24); k.Tube(gold, P(0, top + 2.55f, -4.9f), P(0, top + 2.55f, -4.87f), 0.32f, 5);
            // Three bronze doors behind the columns, with light over them.
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 3f;
                k.Box(smooth, P(x, ground + 1.75f, -2.56f), V(2.3f, 3.5f, 0.2f)); foreach (int e in new[] { -1, 1 }) { k.Box(bronze, P(x + e * 0.45f, ground + 1.4f, -2.68f), V(0.86f, 2.8f, 0.08f)); for (int q = 0; q < 3; q++) k.Box(Pt("#5E4A30", 0.6f), P(x + e * 0.45f, ground + 0.55f + q * 0.85f, -2.73f), V(0.6f, 0.62f, 0.04f)); k.Tube(gold, P(x + e * 0.1f, ground + 1.1f, -2.76f), P(x + e * 0.1f, ground + 1.7f, -2.76f), 0.02f, 6); }
                k.Box(Shapes.Glow(Shapes.Hex("#FFDFA8")), P(x, ground + 3.1f, -2.69f), V(1.7f, 0.4f, 0.04f));
            }
            // The drum, its ring of columns, the ribbed dome, the lantern and the flag.
            var mid = P(0, roof + 0.6f, 1.6f);
            k.Block(stone, mid, V(8.2f, 1.2f, 8.0f)); mid.y += 1.2f;
            k.Cyl(stone, mid, 3.0f, 3.2f, 28);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8, b = a + Mathf.PI / 16; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                k.Cyl(smooth, mid + d * 3.55f, 0.19f, 2.9f, 9, false, 0.5f, 0.16f); k.Box(smooth, mid + d * 3.55f + V(0, 2.95f, 0), V(0.5f, 0.12f, 0.5f), -i * 22.5f);
                var w = V(Mathf.Cos(b), 0, Mathf.Sin(b)); k.Box(Shapes.Glow(Shapes.Hex("#6E5A3C")), mid + w * 2.99f + V(0, 1.5f, 0), V(0.06f, 1.7f, 0.6f), -(i + 0.5f) * 22.5f);
            }
            k.Cyl(smooth, mid + V(0, 3.0f, 0), 3.9f, 0.3f, 32); k.Ring(smooth, mid, 3.85f, 0.2f, 32); mid.y += 3.3f; k.Cyl(smooth, mid, 3.4f, 0.5f, 32); mid.y += 0.5f;
            k.Dome(copper, mid, 3.3f, 3.6f, 32, 9);
            for (int i = 0; i < 16; i++) for (int q = 0; q < 8; q++) { float a = i * Mathf.PI / 8, p0 = q * Mathf.PI / 18, p1 = (q + 1) * Mathf.PI / 18; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(copper, mid + d * (3.32f * Mathf.Cos(p0)) + V(0, 3.62f * Mathf.Sin(p0), 0), mid + d * (3.32f * Mathf.Cos(p1)) + V(0, 3.62f * Mathf.Sin(p1), 0), 0.07f, 4, false); }
            mid.y += 3.45f; k.Cyl(smooth, mid, 0.85f, 0.2f, 14); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(smooth, mid + V(Mathf.Cos(a) * 0.62f, 0.2f, Mathf.Sin(a) * 0.62f), 0.07f, 1.2f, 6); }
            k.Cyl(Shapes.Glow(Shapes.Hex("#FFE2A8")), mid + V(0, 0.2f, 0), 0.35f, 1.2f, 10); k.Cyl(smooth, mid + V(0, 1.4f, 0), 0.85f, 0.14f, 14); k.Dome(gold, mid + V(0, 1.54f, 0), 0.75f, 0.8f, 14, 5); k.Tube(gold, mid + V(0, 2.3f, 0), mid + V(0, 5.2f, 0), 0.05f, 6, true, 0.03f);
            k.Box(Pt("#2D4C8F", 0.2f), mid + V(0.85f, 4.6f, 0), V(1.6f, 0.95f, 0.03f), 0, 0.5f, true, true);
            var foot = new Rect(cx - 14.5f, cz - 6, 29, 12.2f);
            ShadeFoot(k, new Rect(cx - 14.3f, cz - 2.8f, 28.6f, 9.1f));
            var go = k.Build(parent, "City Hall", true, true);
            var name = new GameObject("City Hall name").transform; name.SetParent(go.transform, false); name.position = P(0, top + 0.95f, -4.62f);
            Letters(name, Vector3.zero, "MAPLE CITY HALL", Shapes.Hex("#5B4A2E"), 9, 0.52f);
            Solids.Add(foot); Map.Add((foot, MapBlock, 3)); Roofs.Add((new Rect(cx - 14, cz - 2.5f, 28, 8.5f), roof + 0.6f));
        }

        void ParkingLotIn(Transform parent, Rect r)
        {
            Look.Ground(parent, r, 0.03f, Look.Asphalt(), "City lot");
            Map.Add((r, MapLot, 2));
            for (float x = r.xMin + 2.6f; x < r.xMax - 1; x += 2.8f)
                Shapes.Box(parent, V(x, 0.045f, r.center.y), V(0.12f, 0.01f, r.height - 4), White, "Bay");
        }

        const float BlockShown = 190;

        /// Shows close blocks in full and far ones as simple shapes.
        public void CityLod(Vector3 cam)
        {
            jumped = !PocketPet.Place.Gentle && (cam - lodAt).sqrMagnitude > 45 * 45; lodAt = cam;
            StreetLod(cam);
            foreach (var b in CityBlocks)
            {
                float d = (new Vector2(b.Center.x - cam.x, b.Center.z - cam.z)).magnitude;
                bool close = d < BlockShown;
                SwapNear(b.Near, b.Far.transform.childCount > 0 ? b.Far : null, close);
            }
            if (jumped) TurnAll();
        }
    }
}
