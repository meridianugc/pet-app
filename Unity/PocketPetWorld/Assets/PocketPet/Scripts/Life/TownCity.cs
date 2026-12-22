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
            Roads.Add(new Road { Name = "Harbor Boulevard", Horizontal = true, At = -330, From = 290, To = LoopE, Width = 10, City = true });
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
                        if (f1 - f0 < 0.5f) continue;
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
            var spots = new List<(Vector3 at, Vector3 front, float size)>();
            float qx = inner.width / 4, qz = inner.height / 4;
            var tl = V(inner.xMin + qx, 0, inner.yMax - qz); var tr = V(inner.xMax - qx, 0, inner.yMax - qz);
            var bl = V(inner.xMin + qx, 0, inner.yMin + qz); var br = V(inner.xMax - qx, 0, inner.yMin + qz);
            float big = Mathf.Min(inner.width / 2, inner.height / 2) - 2.5f;
            switch (kind)
            {
                case 0: case 1: case 4:   // four towers
                    spots.Add((tl, Vector3.forward, big)); spots.Add((tr, Vector3.forward, big * 0.9f));
                    spots.Add((bl, Vector3.back, big * 0.85f)); spots.Add((br, Vector3.back, big));
                    break;
                case 2:   // two towers and a pocket park
                    spots.Add((tl, Vector3.forward, big)); spots.Add((br, Vector3.back, big));
                    Plaza(near.transform, Rect.MinMaxRect(inner.center.x + 2, inner.center.y + 2, inner.xMax - 2, inner.yMax - 2), false);
                    break;
                case 3:   // shop rows on both streets
                    ShopRow(near.transform, inner, true, k);
                    ShopRow(near.transform, inner, false, k + 3);
                    break;
                case 5:   // a tower and a parking lot
                    spots.Add((tl, Vector3.forward, big)); spots.Add((tr, Vector3.forward, big * 0.85f));
                    ParkingLotIn(near.transform, Rect.MinMaxRect(inner.xMin + 2, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2));
                    break;
            }
            int n = 0;
            foreach (var (at, front, size) in spots)
            {
                float yaw = Quaternion.LookRotation(front).eulerAngles.y + FrontYaw;
                var s = V(size, 0, size);
                var b = Catalog.Spawn(near.transform, new[] { Towers[(k + n) % Towers.Length], "building-skyscraper-a" }, at, yaw, s, true, "Tower");
                var bounds = Catalog.LocalBounds(root, b.transform);
                var rr = new Rect(bounds.min.x + 0.3f, bounds.min.z + 0.3f, bounds.size.x - 0.6f, bounds.size.z - 0.6f);
                Solids.Add(rr);
                Map.Add((rr, MapBlock, 3));
                Roofs.Add((new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z), bounds.max.y));
                Catalog.Spawn(far.transform, new[] { LowTowers[(k + n) % LowTowers.Length], "low-detail-building-a" }, at, yaw, s, true, "Tower far");
                // Street-level name on some towers.
                if ((k + n) % 3 == 0)
                {
                    var (name, color) = CitySigns[(k * 2 + n) % CitySigns.Length];
                    Sign(at + front * (size / 2 + 0.15f) + Vector3.up * 4.2f, Quaternion.LookRotation(front).eulerAngles.y, name, color, 6.0f, 1.0f, near.transform);
                }
                n++;
            }
            far.SetActive(false);
        }

        // ---------- Maple Police HQ ----------

        public Vector3 HQDoor { get; private set; }
        public Vector3 HQGate { get; private set; }
        public readonly List<Vector3> HQBays = new List<Vector3>();

        void PoliceHQ(Transform parent, Rect inner)
        {
            var wall = Shapes.Mat(Shapes.Hex("#D9DDE4"), 0.3f);
            var navy = Shapes.Mat(Shapes.Hex("#1E2A50"), 0.45f);
            var glass = Shapes.Mat(Shapes.Hex("#6F93C4"), 0.9f);
            var stone = Shapes.Mat(Shapes.Hex("#B9B4AA"), 0.2f);
            float bx = inner.center.x, bz = inner.yMin + 10;
            // The station: three stories, glass bands, a navy roof line, facing the lot to the north.
            Shapes.Box(parent, V(bx, 6, bz), V(40, 12, 18), wall, "Police HQ");
            Shapes.Box(parent, V(bx, 12.2f, bz), V(40.6f, 0.5f, 18.6f), navy, "Roof line");
            for (int f = 0; f < 3; f++)
                Shapes.Box(parent, V(bx, 2.2f + f * 3.7f, bz + 9.02f), V(37, 1.6f, 0.06f), glass, "Windows");
            Shapes.Box(parent, V(bx, 1.5f, bz + 9.3f), V(5, 3, 0.4f), glass, "Doors");
            Shapes.Box(parent, V(bx, 3.3f, bz + 10.4f), V(7, 0.3f, 2.8f), navy, "Canopy");
            Shapes.Box(parent, V(bx, 0.12f, bz + 10.5f), V(9, 0.24f, 3), stone, "Steps");
            Sign(V(bx, 8.6f, bz + 9.2f), 0, "MAPLE POLICE", "#1E2A50", 10, 1.5f, parent);
            // Badge over the door.
            var badge = Shapes.Cylinder(parent, V(bx, 5.2f, bz + 9.25f), V(1.4f, 0.05f, 1.4f), Shapes.Mat(Shapes.Hex("#E3B341"), 0.8f), "Badge");
            badge.transform.rotation = Quaternion.Euler(90, 0, 0);
            // Flag pole.
            Shapes.Cylinder(parent, V(bx + 16, 5, bz + 11.5f), V(0.15f, 5, 0.15f), Pole, "Flag pole");
            Shapes.Box(parent, V(bx + 16.9f, 9.1f, bz + 11.5f), V(1.8f, 1.1f, 0.04f), Shapes.Mat(Shapes.Hex("#2D4C8F"), 0.2f), "Flag");
            var foot = new Rect(bx - 20.2f, bz - 9.2f, 40.4f, 18.4f);
            Solids.Add(foot);
            Roofs.Add((foot, 12.5f));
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
                    Catalog.Spawn(parent, new[] { "police", "sedan" }, V(x, 0, bayZ), 180, V(2.0f, 0, 4.3f), true, "Parked cruiser");
            }
            HQGate = V(inner.center.x, 0, inner.yMax + 1);
            Town.Sign(V(inner.xMax - 3, 2.2f, inner.yMax - 1), 0, "POLICE ONLY", "#1E2A50", 2.6f, 0.6f, parent);
            Pins.Add((new Vector2(bx, bz), Shapes.Hex("#2D4C8F"), "Police HQ"));
        }

        void ShopRow(Transform parent, Rect inner, bool north, int k)
        {
            float z = north ? inner.yMax - 5.5f : inner.yMin + 5.5f;
            var front = north ? Vector3.forward : Vector3.back;
            int count = Mathf.Max(1, Mathf.FloorToInt(inner.width / 11.5f));
            float step = inner.width / count;
            for (int i = 0; i < count; i++)
            {
                var at = V(inner.xMin + step * (i + 0.5f), 0, z);
                float yaw = Quaternion.LookRotation(front).eulerAngles.y + FrontYaw;
                var b = Catalog.Spawn(parent, new[] { CityShops[(k + i) % CityShops.Length], "building-a" }, at, yaw, V(10, 0, 10), true, "City shop");
                var bounds = Catalog.LocalBounds(root, b.transform);
                var rr = new Rect(bounds.min.x + 0.3f, bounds.min.z + 0.3f, bounds.size.x - 0.6f, bounds.size.z - 0.6f);
                Solids.Add(rr);
                Map.Add((rr, MapBlock, 3));
                Roofs.Add((new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z), bounds.max.y));
                var (name, color) = CitySigns[(k + i) % CitySigns.Length];
                Sign(at + front * 5.15f + Vector3.up * 3.6f, Quaternion.LookRotation(front).eulerAngles.y, name, color, 6.2f, 1.0f, parent);
                // A canvas awning over the shop window, in the shop's color with a cream stripe.
                var aw = Shapes.Mat(Shapes.Hex(color), 0.15f);
                var awning = Shapes.Box(parent, at + front * 5.85f + Vector3.up * 2.85f, V(8.2f, 0.08f, 1.4f), aw, "Awning");
                awning.transform.rotation = Quaternion.Euler(north ? 14 : -14, 0, 0);
                Shapes.Box(parent, at + front * 6.55f + Vector3.up * 2.55f, V(8.2f, 0.3f, 0.04f), Shapes.Mat(Shapes.Hex("#F1E9D8"), 0.15f), "Awning valance");
            }
        }

        void Plaza(Transform parent, Rect r, bool cityHall)
        {
            Look.Ground(parent, r, 0.03f, Look.Lawn(0.4f), "Plaza lawn");
            Map.Add((r, MapPark, 2));
            var stone = Shapes.Mat(Shapes.Hex("#D9D4CA"), 0.3f);
            var water = Shapes.Mat(Shapes.Hex("#4FA3D6"), 0.9f);
            var c = r.center;
            float rad = Mathf.Min(r.width, r.height) * (cityHall ? 0.16f : 0.2f);
            Shapes.Cylinder(parent, V(c.x, 0.3f, c.y), V(rad, 0.3f, rad), stone, "Fountain rim");
            Shapes.Cylinder(parent, V(c.x, 0.5f, c.y), V(rad * 0.86f, 0.05f, rad * 0.86f), water, "Water");
            Shapes.Cylinder(parent, V(c.x, 1.4f, c.y), V(0.5f, 1.4f, 0.5f), stone, "Spout");
            Solids.Add(new Rect(c.x - rad / 2, c.y - rad / 2, rad, rad));
            foreach (var (dx, dz) in new[] { (-0.38f, -0.38f), (0.38f, -0.38f), (-0.38f, 0.38f), (0.38f, 0.38f) })
            {
                var at = V(c.x + dx * r.width, 0, c.y + dz * r.height);
                Catalog.Spawn(parent, new[] { "CommonTree_2", "tree-large" }, at, at.x * 31, V(3, 6, 3), true, "Tree");
                Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
            }
            if (cityHall)
            {
                // City Hall: a wide classic building with columns at the north edge of the plaza.
                var hall = new GameObject("City Hall").transform;
                hall.SetParent(parent, false);
                hall.position = V(c.x, 0, r.yMax - 7);
                var wall = Shapes.Mat(Shapes.Hex("#EDE6D6"), 0.25f);
                Shapes.Box(hall, V(0, 0.4f, 0), V(30, 0.8f, 12), stone, "Steps");
                Shapes.Box(hall, V(0, 5.2f, 1.5f), V(28, 9, 9), wall, "Hall");
                for (int i = 0; i < 8; i++) Shapes.Cylinder(hall, V(-12.25f + i * 3.5f, 4.8f, -3.6f), V(0.9f, 4, 0.9f), wall, "Column");
                Shapes.Box(hall, V(0, 9.4f, -1.5f), V(29, 0.8f, 6), stone, "Roof");
                var dome = Shapes.Ball(hall, V(0, 11.8f, 1.5f), 7f, Shapes.Mat(Shapes.Hex("#6F9C8A"), 0.5f), "Dome");
                dome.transform.localScale = V(7, 5, 7);
                Sign(hall.position + V(0, 8.6f, -4.9f), 0, "CITY HALL", "#6B4E2E", 6.4f, 1.0f, parent);
                Solids.Add(new Rect(c.x - 14.5f, r.yMax - 13, 29, 12));
                Map.Add((new Rect(c.x - 14.5f, r.yMax - 13, 29, 12), MapBlock, 3));
            }
        }

        void ParkingLotIn(Transform parent, Rect r)
        {
            Look.Ground(parent, r, 0.03f, Look.Asphalt(), "City lot");
            Map.Add((r, MapLot, 2));
            for (float x = r.xMin + 2.6f; x < r.xMax - 1; x += 2.8f)
                Shapes.Box(parent, V(x, 0.045f, r.center.y), V(0.12f, 0.01f, r.height - 4), White, "Bay");
        }

        /// Shows close blocks in full and far ones as simple shapes.
        public void CityLod(Vector3 cam)
        {
            StreetLod(cam);
            CrowdTick(cam);
            foreach (var b in CityBlocks)
            {
                float d = (new Vector2(b.Center.x - cam.x, b.Center.z - cam.z)).magnitude;
                bool close = d < 190;
                if (b.Near.activeSelf != close) b.Near.SetActive(close);
                if (b.Far.transform.childCount > 0 && b.Far.activeSelf == close) b.Far.SetActive(!close);
            }
        }
    }
}
