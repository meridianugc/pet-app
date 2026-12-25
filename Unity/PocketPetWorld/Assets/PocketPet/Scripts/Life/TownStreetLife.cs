using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 8, the detail pass at home: every city street (Maple City, Skyline Downtown,
    /// Silver Bay, Palm Shores) gets street trees in iron grates, benches, trash cans, fire
    /// hydrants, newspaper boxes, bus shelters with ad panels, bike racks and planters, all
    /// batched into one mesh per 120 m patch and only switched on near the camera; and
    /// people out walking the sidewalks (a pool of walkers that follows you around town).
    public partial class Town
    {
        const float StreetCell = 120;
        readonly Dictionary<Vector2Int, Kit> streetKits = new Dictionary<Vector2Int, Kit>();
        readonly List<(GameObject go, Vector3 c)> streetPatches = new List<(GameObject, Vector3)>();
        /// Sidewalk stretches between crossings (walk lines for the townsfolk).
        public readonly List<(Vector3 a, Vector3 b)> Walks = new List<(Vector3, Vector3)>();
        readonly Dictionary<Vector2Int, List<Rect>> solidGrid = new Dictionary<Vector2Int, List<Rect>>();

        Kit StreetKit(Vector3 p)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / StreetCell), Mathf.FloorToInt(p.z / StreetCell));
            if (!streetKits.TryGetValue(key, out var k)) { k = new Kit { Chart = true }; streetKits[key] = k; }
            return k;
        }

        /// Where the lamps of a patch go. They're put up the first time you come near, each on its own, so it can be knocked down.
        readonly Dictionary<Vector2Int, List<(Vector3 at, Vector3 toRoad)>> lampSpots = new Dictionary<Vector2Int, List<(Vector3, Vector3)>>();

        void PutUpLamps(Transform patch, Vector3 c)
        {
            var key = new Vector2Int(Mathf.FloorToInt(c.x / StreetCell), Mathf.FloorToInt(c.z / StreetCell));
            if (!lampSpots.TryGetValue(key, out var spots)) return;
            lampSpots.Remove(key);
            var holder = new GameObject("City lamps"); holder.transform.SetParent(patch, false);
            foreach (var (at, toRoad) in spots) PocketPet.Pole.Stand(holder.transform, "city", at, Quaternion.LookRotation(toRoad), 7.2f, Vector3.forward, LampGlows, CityLamp, null, false);
            Sightline.Add(holder);      // not drawn while buildings hide them
        }

        /// A cast-iron post: stepped foot, fluted shaft, an arm over the road (z) and a lantern over the sidewalk.
        static void CityLamp(Kit k, Kit lit, Kit glare)
        {
            var iron = Pt("#20262A", 0.5f); var up = Vector3.up; var glass = Shapes.Glow(Shapes.Hex("#FFE2A8")); var dim = Pt("#E9E2CF", 0.5f); Vector3 c = Vector3.zero, toRoad = Vector3.forward, along = Vector3.right;
            k.Cyl(iron, c, 0.2f, 0.22f, 10); k.Cyl(iron, c + up * 0.22f, 0.15f, 0.5f, 10, true, 0.5f, 0.1f); k.Cyl(iron, c + up * 0.72f, 0.12f, 0.06f, 10);
            k.Cyl(iron, c + up * 0.78f, 0.085f, 6.4f, 8, true, 0.5f, 0.055f); k.Dome(iron, c + up * 7.18f, 0.08f, 0.12f, 8, 2);
            // Out over the road in a curve.
            Vector3 A(float f) => c + up * (6.5f + 0.75f * Mathf.Sin(f * Mathf.PI / 2)) + toRoad * (1.9f * f);
            for (int i = 0; i < 4; i++) k.Tube(iron, A(i / 4f), A((i + 1) / 4f), 0.04f, 6, false);
            k.Tube(iron, c + up * 6.0f, A(0.35f), 0.02f, 5, false);
            var head = A(1); var face = Quaternion.LookRotation(toRoad);
            k.Box(iron, head + toRoad * 0.25f, V(0.26f, 0.12f, 0.72f), face, Vector2.one * 0.5f, true, true);
            k.Box(dim, head + toRoad * 0.25f - up * 0.065f, V(0.2f, 0.02f, 0.6f), face, Vector2.one * 0.5f, false, true); lit.Box(glass, head + toRoad * 0.25f - up * 0.075f, V(0.21f, 0.025f, 0.61f), face, Vector2.one * 0.5f, false, true);
            // The lantern on the sidewalk side.
            var hang = c + up * 3.55f - toRoad * 0.55f;
            k.Tube(iron, c + up * 3.9f, hang + up * 0.35f, 0.025f, 5, false); k.Tube(iron, c + up * 3.45f, hang + up * 0.32f + toRoad * 0.1f, 0.016f, 5, false);
            k.Cyl(iron, hang + up * 0.18f, 0.17f, 0.16f, 8, true, 0.5f, 0.05f); k.Cyl(dim, hang - up * 0.16f, 0.09f, 0.34f, 8, true, 0.5f, 0.14f); lit.Cyl(glass, hang - up * 0.165f, 0.095f, 0.345f, 8, false, 0.5f, 0.145f);
            // Light on the ground.
            void Pool(Vector3 at, float wide, float deep) { var a = along * wide; var b = toRoad * deep; Vector3 p0 = at - a - b, p1 = at - a + b, p2 = at + a + b, p3 = at + a - b; if (Vector3.Cross(p1 - p0, p3 - p0).y < 0) { var t = p1; p1 = p3; p3 = t; } glare.Quad(LampPool, p0, p1, p2, p3, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            Pool(c + toRoad * 2.6f + up * 0.05f, 7.5f, 5.2f); Pool(c - toRoad * 0.9f + up * 0.15f, 3.2f, 1.9f);
        }
        static Material lampPool;
        static Material LampPool
        {
            get
            {
                if (lampPool != null) return lampPool;
                lampPool = new Material(Resources.Load<Material>("PocketPet/Pool")) { name = "City lamp light" };
                Shapes.SetColor(lampPool, new Color(1f, 0.82f, 0.56f, 1)); lampPool.SetFloat("_Strength", 10);
                return lampPool;
            }
        }

        /// A city with trees of its own plants them here: given the spot and a seed, true when it has.
        /// Set it (add to what's there) before StreetLife runs.
        System.Func<Vector3, int, bool> CityTree;

        void IndexSolids()
        {
            solidGrid.Clear();
            foreach (var r in Solids)
            {
                if (r.width > 400 || r.height > 400) continue;
                for (int x = Mathf.FloorToInt(r.xMin / 10); x <= Mathf.FloorToInt(r.xMax / 10); x++)
                    for (int z = Mathf.FloorToInt(r.yMin / 10); z <= Mathf.FloorToInt(r.yMax / 10); z++)
                    {
                        var key = new Vector2Int(x, z);
                        if (!solidGrid.TryGetValue(key, out var l)) { l = new List<Rect>(); solidGrid[key] = l; }
                        l.Add(r);
                    }
            }
        }

        /// Is there anything solid within pad of p?
        bool Crowded(Vector3 p, float pad)
        {
            if (ParkingGarage.InKeep(p, pad)) return true;
            var q = new Rect(p.x - pad, p.z - pad, pad * 2, pad * 2);
            for (int x = Mathf.FloorToInt(q.xMin / 10); x <= Mathf.FloorToInt(q.xMax / 10); x++)
                for (int z = Mathf.FloorToInt(q.yMin / 10); z <= Mathf.FloorToInt(q.yMax / 10); z++)
                    if (solidGrid.TryGetValue(new Vector2Int(x, z), out var l))
                        foreach (var r in l) if (r.Overlaps(q)) return true;
            return false;
        }

        static bool StreetLifeRoad(Road r) => r.City && !r.Highway && !r.Sky && !r.Mountain && r.Name != "Bay Bridge" && r.Name != "Tunnel Road" && r.Name != "Coast Highway";

        void StreetLife()
        {
            IndexSolids();
            var grate = Shapes.Mat(Shapes.Hex("#2A2C30"), 0.5f);
            var gap = Shapes.Mat(Shapes.Hex("#0C0D0E"), 0.1f);
            var wood = Shapes.Mat(Shapes.Hex("#8A6142"), 0.25f);
            var iron = Shapes.Mat(Shapes.Hex("#33363C"), 0.6f);
            var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f);
            var yellow = Shapes.Mat(Shapes.Hex("#E0B330"), 0.5f);
            var blue = Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#BFC5CC"), 0.75f);
            var glassM = Shapes.Mat(Shapes.Hex("#9FC3D6"), 0.92f);
            var adGlow = new[] { Shapes.Glow(Shapes.Hex("#FFB347")), Shapes.Glow(Shapes.Hex("#7FD1F7")), Shapes.Glow(Shapes.Hex("#F78FB3")), Shapes.Glow(Shapes.Hex("#B5F28F")) };
            var planterM = Shapes.Mat(Shapes.Hex("#9C9488"), 0.2f);
            var flowers = new[] { Shapes.Mat(Shapes.Hex("#E0607E"), 0.1f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.1f), Shapes.Mat(Shapes.Hex("#B07CD8"), 0.1f) };
            int n = 0;

            foreach (var r in Roads)
            {
                if (!StreetLifeRoad(r)) continue;
                var along = Nodes.FindAll(nd => nd.H == r || nd.V == r);
                along.Sort((a, b) => (r.Horizontal ? a.P.x : a.P.z).CompareTo(r.Horizontal ? b.P.x : b.P.z));
                var stops = new List<float> { r.From - 6 };
                foreach (var nd in along) stops.Add(r.Horizontal ? nd.P.x : nd.P.z);
                stops.Add(r.To + 6);
                foreach (int side in new[] { -1, 1 })
                {
                    var toRoad = r.Horizontal ? new Vector3(0, 0, -side) : new Vector3(-side, 0, 0);
                    float yawToRoad = Quaternion.LookRotation(toRoad).eulerAngles.y;
                    var sideOf = Vector3.Cross(Vector3.up, toRoad);
                    Vector3 At(float s, float off) => r.Horizontal ? V(s, 0, r.At + side * off) : V(r.At + side * off, 0, s);
                    float curb = r.Width / 2 + 0.42f, mid = r.Width / 2 + Sidewalk * 0.55f, outer = r.Width / 2 + Sidewalk - 0.3f;
                    for (int i = 0; i + 1 < stops.Count; i++)
                    {
                        float s0 = stops[i] + 11, s1 = stops[i + 1] - 11;
                        if (s1 - s0 < 6) continue;
                        // Somewhere to walk.
                        var wa = At(s0 - 4, mid); var wb = At(s1 + 4, mid);
                        if (RawDeck(wa.x, wa.z, 2) <= 0 && RawDeck(wb.x, wb.z, 2) <= 0) Walks.Add((wa, wb));
                        float len = s1 - s0;
                        int slot = 0;
                        for (float s = s0 + 3; s < s1; s += 8, slot++)
                        {
                            var c = At(s, curb);
                            if (RawDeck(c.x, c.z, 3) > 0) continue;
                            if (Nodes.Exists(nd => (nd.P - c).magnitude < 10)) continue;
                            var k = StreetKit(c);
                            int h = (int)(Mathf.Abs(c.x * 7 + c.z * 13)) + slot;
                            if (c.x < CliffEast && c.z < -455 && c.z > -660)
                            {
                                // Cliffside keeps its views: a tall palm now and then, none in front of the manor.
                                if (slot % 4 == 0 && !(c.z < -640 && c.x > -200) && !Crowded(c, 0.9f))
                                {
                                    k.Box(grate, c + Vector3.up * 0.02f, new Vector3(1.5f, 0.04f, 1.5f), 0, 0.5f);
                                    Tree(c.x, c.z, 0, h, false);
                                }
                                continue;
                            }
                            if (slot % 2 == 0)
                            {
                                // A street tree in an iron grate.
                                if (Crowded(c, 0.9f)) continue;
                                k.Box(grate, c + Vector3.up * 0.02f, new Vector3(1.5f, 0.04f, 1.5f), 0, 0.5f);
                                for (int bar = -5; bar <= 5; bar++) k.Box(gap, c + sideOf * (bar * 0.13f) + Vector3.up * 0.042f, new Vector3(0.045f, 0.006f, 1.3f), yawToRoad, 0.5f);
                                foreach (int e in new[] { -1, 1 }) k.Tube(iron, c + sideOf * (e * 0.42f), c + sideOf * (e * 0.42f) + Vector3.up * 1.5f, 0.025f, 5);
                                if (CityTree == null || !CityTree(c, h)) Plant(c, 2.8f + h % 3 * 0.25f, 6.6f + h % 4 * 0.6f, h);
                                n++;
                            }
                            else if (slot % 6 == 1)
                            {
                                // Fire hydrant.
                                if (Crowded(c, 0.4f)) continue;
                                Hydrant(k, c, side);
                            }
                            else if (slot % 6 == 3)
                            {
                                // Newspaper boxes or a bike rack.
                                if (Crowded(c, 0.7f)) continue;
                                if (h % 2 == 0)
                                {
                                    var sideV = Vector3.Cross(Vector3.up, toRoad);
                                    for (int b = 0; b < 3; b++) PaperBox(k, c + sideV * (b * 0.46f - 0.46f), yawToRoad, b == 0 ? red : b == 1 ? yellow : blue);
                                }
                                else
                                {
                                    var sideV = Vector3.Cross(Vector3.up, toRoad);
                                    for (int b = 0; b < 3; b++)
                                    {
                                        var p = c + sideV * (-0.8f + b * 0.8f);
                                        k.Tube(steel, p - toRoad * 0.3f, p - toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                        k.Tube(steel, p + toRoad * 0.3f, p + toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                        k.Tube(steel, p - toRoad * 0.3f + Vector3.up * 0.75f, p + toRoad * 0.3f + Vector3.up * 0.75f, 0.03f, 5, false);
                                    }
                                    Bike(k, c + sideV * 0.12f, yawToRoad + 4, h % 3 == 0 ? "#2F6F6A" : h % 3 == 1 ? "#C2452D" : "#33507A");
                                }
                            }
                        }
                        // Street lamps, staggered from one side to the other.
                        for (float s = s0 + (side > 0 ? 7 : 19); s < s1; s += 24)
                        {
                            var c = At(s, curb);
                            if (RawDeck(c.x, c.z, 3) > 0 || Crowded(c, 0.35f)) continue;
                            StreetKit(c);       // the patch they'll stand on
                            var key = new Vector2Int(Mathf.FloorToInt(c.x / StreetCell), Mathf.FloorToInt(c.z / StreetCell));
                            if (!lampSpots.TryGetValue(key, out var spots)) lampSpots[key] = spots = new List<(Vector3, Vector3)>();
                            spots.Add((c, toRoad));
                        }
                        // Benches, trash cans and planters on the building side.
                        for (float s = s0 + 7; s < s1 - 2; s += 22)
                        {
                            var c = At(s, outer);
                            if (RawDeck(c.x, c.z, 3) > 0 || Crowded(c, 1.1f)) continue;
                            var k = StreetKit(c);
                            int h = (int)(Mathf.Abs(c.x * 11 + c.z * 5));
                            var sideV = Vector3.Cross(Vector3.up, toRoad);
                            if (h % 3 != 2)
                            {
                                // Bench facing the street, cast-iron ends and wooden slats.
                                for (int e = -1; e <= 1; e += 2) k.Box(iron, c + sideV * (e * 0.8f) + Vector3.up * 0.3f, new Vector3(0.06f, 0.6f, 0.5f), yawToRoad, 0.5f);
                                for (int sl = 0; sl < 3; sl++) k.Box(wood, c + Vector3.up * 0.45f + toRoad * (0.15f - sl * 0.14f), new Vector3(1.8f, 0.04f, 0.11f), yawToRoad + 90 + 90, 0.5f);
                                for (int sl = 0; sl < 2; sl++) k.Box(wood, c + Vector3.up * (0.62f + sl * 0.16f) - toRoad * 0.25f, new Vector3(1.8f, 0.1f, 0.04f), yawToRoad + 90 + 90, 0.5f);
                                // Trash can at the end of every other bench.
                                if (h % 2 == 0) { TrashCan(k, c + sideV * 1.4f); }
                            }
                            else
                            {
                                // A planter of flowers.
                                k.Box(planterM, c + Vector3.up * 0.3f, new Vector3(1.8f, 0.6f, 0.8f), yawToRoad + 90 + 90, 0.5f);
                                k.Box(Shapes.Mat(Shapes.Hex("#4A3A2C"), 0.05f), c + Vector3.up * 0.61f, new Vector3(1.6f, 0.02f, 0.6f), yawToRoad + 90 + 90, 0.5f);
                                for (int f = 0; f < 6; f++) k.Dome(flowers[(h + f) % 3], c + Vector3.up * 0.6f + sideV * (-0.65f + f * 0.26f) + toRoad * ((f % 2) * 0.2f - 0.1f), 0.16f, 0.22f, 6, 2);
                            }
                        }
                        // A bus shelter on long stretches, set back behind the sidewalk.
                        if (len > 70 && (i + side) % 2 == 0)
                        {
                            float s = (s0 + s1) / 2;
                            var c = At(s, r.Width / 2 + Sidewalk + 0.95f);
                            if (RawDeck(c.x, c.z, 3) <= 0 && !Crowded(c, 2.0f))
                            {
                                var k = StreetKit(c);
                                var sideV = Vector3.Cross(Vector3.up, toRoad);
                                var back = c - toRoad * 0.75f;
                                k.Box(glassM, back + Vector3.up * 1.25f, new Vector3(3.8f, 2.1f, 0.04f), yawToRoad, 0.5f);
                                for (int e = -1; e <= 1; e += 2) k.Box(glassM, c + sideV * (e * 1.9f) + Vector3.up * 1.25f, new Vector3(0.04f, 2.1f, 1.4f), yawToRoad, 0.5f);
                                for (int e = -1; e <= 1; e += 2) k.Box(iron, back + sideV * (e * 1.92f) + Vector3.up * 1.25f, new Vector3(0.08f, 2.5f, 0.08f), yawToRoad, 0.5f);
                                k.Box(iron, c + Vector3.up * 2.5f, new Vector3(4.0f, 0.1f, 1.7f), yawToRoad, 0.5f);
                                k.Box(wood, back + toRoad * 0.3f + Vector3.up * 0.48f, new Vector3(3.0f, 0.06f, 0.36f), yawToRoad, 0.5f);
                                // Lit ad panel at the downstream end and the stop sign on a pole.
                                k.Box(adGlow[(int)Mathf.Abs(c.x + c.z) % adGlow.Length], c + sideV * 1.93f + Vector3.up * 1.25f, new Vector3(0.05f, 1.7f, 1.1f), yawToRoad, 0.5f);
                                var pole = c + toRoad * 1.0f - sideV * 2.4f;
                                if (!Crowded(pole, 0.3f)) { k.Cyl(steel, pole, 0.04f, 2.6f, 6, false); k.Box(blue, pole + Vector3.up * 2.45f, new Vector3(0.5f, 0.5f, 0.03f), yawToRoad, 0.5f); }
                                Solids.Add(new Rect(c.x - (r.Horizontal ? 1.95f : 0.8f), c.z - (r.Horizontal ? 0.8f : 1.95f), r.Horizontal ? 3.9f : 1.6f, r.Horizontal ? 1.6f : 3.9f));
                            }
                        }
                    }
                }
            }
            Launch.Did("street things");
            StreetNames(iron);
            Launch.Did("street names");
            foreach (var kv in streetKits)
            {
                var c = new Vector3((kv.Key.x + 0.5f) * StreetCell, 0, (kv.Key.y + 0.5f) * StreetCell);
                var go = kv.Value.Build(root, "Street life " + kv.Key, false);
                if (go == null) continue;
                streetPatches.Add((go, c));
                go.SetActive(false);
            }
            streetKits.Clear();
            solidGrid.Clear();
        }

        readonly List<(Vector3 at, float w, float h, int seed)> plants = new List<(Vector3, float, float, int)>();
        static readonly string[] StreetTrees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };

        /// A street tree. The trees of a patch are planted the first time you come near it.
        void Plant(Vector3 at, float w, float h, int seed) => plants.Add((at, w, h, seed));

        void PlantPatch(GameObject patch, Vector3 c)
        {
            for (int i = plants.Count - 1; i >= 0; i--)
            {
                var (at, w, h, seed) = plants[i];
                if (Mathf.Abs(at.x - c.x) > StreetCell / 2 || Mathf.Abs(at.z - c.z) > StreetCell / 2) continue;
                Catalog.Spawn(patch.transform, new[] { StreetTrees[seed % 5], "tree-large" }, at, seed * 37 % 360, V(w, h, w), true, "Street tree");
                plants.RemoveAt(i);
            }
            Reach.Sort(patch.transform);
        }

        static void PaperBox(Kit k, Vector3 at, float yaw, Material color)
        {
            var turn = Quaternion.Euler(0, yaw, 0); var dark = Pt("#1A1C1F", 0.7f);
            void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, at + turn * V(x, y, z), V(sx, sy, sz), turn, Vector2.one * 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) B(dark, e * 0.15f, 0.14f, 0, 0.04f, 0.28f, 0.3f);
            B(color, 0, 0.68f, 0, 0.42f, 0.8f, 0.38f); B(dark, 0, 0.82f, -0.192f, 0.32f, 0.34f, 0.01f); B(Pt("#E9E4DA", 0.1f), 0, 0.78f, -0.198f, 0.26f, 0.22f, 0.004f);
            B(Nickel, 0, 1.02f, -0.2f, 0.2f, 0.03f, 0.03f); B(Nickel, 0.13f, 1.13f, -0.08f, 0.08f, 0.1f, 0.12f);
        }

        readonly List<(GameObject go, Vector3 c)> nameBlades = new List<(GameObject, Vector3)>();

        /// Green street-name blades on a pole at the corner of every signalled city crossing.
        void StreetNames(Material iron)
        {
            var bladeM = Shapes.Mat(Shapes.Hex("#1F6B45"), 0.45f);
            var white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.4f);
            foreach (var n in Nodes)
            {
                if (!n.Signal || n.H == null || n.V == null || !StreetLifeRoad(n.H) || !StreetLifeRoad(n.V)) continue;
                if (string.IsNullOrEmpty(n.H.Name) || string.IsNullOrEmpty(n.V.Name)) continue;
                var c = n.P + new Vector3(n.V.Width / 2 + Sidewalk * 0.35f, 0, n.H.Width / 2 + Sidewalk * 0.35f);
                if (RawDeck(c.x, c.z, 3) > 0 || Crowded(c, 0.3f)) continue;
                var k = StreetKit(c);
                k.Cyl(iron, c, 0.06f, 3.6f, 6, true);
                var holder = new GameObject("Street names").transform;
                holder.SetParent(root, false);
                holder.position = c;
                // The blade naming the east-west street runs along it; the other one sits above, along the north-south street.
                foreach (var (name, alongX, y) in new[] { (n.H.Name, true, 3.25f), (n.V.Name, false, 3.62f) })
                {
                    string text = name.ToUpperInvariant();
                    float w = Mathf.Clamp(text.Length * 0.17f + 0.4f, 1.2f, 3.0f);
                    var mid = c + (alongX ? new Vector3(-w / 2 + 0.1f, y, 0) : new Vector3(0, y, -w / 2 + 0.1f));
                    k.Box(bladeM, mid, alongX ? new Vector3(w, 0.3f, 0.04f) : new Vector3(0.04f, 0.3f, w), 0, 0.5f);
                    k.Box(white, mid, alongX ? new Vector3(w - 0.06f, 0.26f, 0.045f) : new Vector3(0.045f, 0.26f, w - 0.06f), 0, 0.5f);
                    k.Box(bladeM, mid, alongX ? new Vector3(w - 0.1f, 0.22f, 0.05f) : new Vector3(0.05f, 0.22f, w - 0.1f), 0, 0.5f);
                    var local = mid - c;
                    var off = alongX ? new Vector3(0, 0, 0.03f) : new Vector3(0.03f, 0, 0);
                    Jet.Letters(holder, local + off, alongX ? 0 : 90, text, "#F2F0EA", w - 0.2f, 0.17f);
                    Jet.Letters(holder, local - off, alongX ? 180 : 270, text, "#F2F0EA", w - 0.2f, 0.17f);
                }
                holder.gameObject.SetActive(false);
                nameBlades.Add((holder.gameObject, c));
            }
        }

        const float StreetShown = 230;

        /// What CityLod and StreetLod switch on by distance, and the farthest from the camera, along the ground, that
        /// any part of it is ever on. ShapeShelf needn't hold it beyond that.
        public Dictionary<Transform, float> ShownWithin()
        {
            var d = new Dictionary<Transform, float>();
            foreach (var (go, _) in streetPatches) d[go.transform] = (StreetShown + StreetCell / 2) * 1.415f;
            foreach (var b in CityBlocks) d[b.Near.transform] = BlockShown + 70;
            return d;
        }

        /// Street furniture near the camera only.
        void StreetLod(Vector3 cam)
        {
            MainLod(cam);
            FrontsLod(cam);
            foreach (var (go, c) in nameBlades)
            {
                bool on = Mathf.Abs(c.x - cam.x) < 90 && Mathf.Abs(c.z - cam.z) < 90;
                if (go.activeSelf != on) go.SetActive(on);
            }
            foreach (var (go, c) in streetPatches)
            {
                bool on = Mathf.Abs(c.x - cam.x) < StreetShown && Mathf.Abs(c.z - cam.z) < StreetShown;
                if (on && plants.Count > 0 && !go.activeSelf) PlantPatch(go, c);
                if (on && !go.activeSelf && lampSpots.Count > 0) PutUpLamps(go.transform, c);
                if (go.activeSelf != on) go.SetActive(on);
            }
        }

        // ---------- People out walking ----------

        static readonly string[] WalkerModels = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" };
        readonly List<Stroller> walkers = new List<Stroller>();
        const int WalkerPool = 34;

        /// Keeps a pool of walkers on the sidewalks near you (called twice a second).
        void CrowdTick(Vector3 cam)
        {
            if (Walks.Count == 0) return;
            bool inTown = cam.z > -5000 && cam.y < 220;
            if (walkers.Count < WalkerPool && inTown)
            {
                // Build the pool a few at a time.
                for (int i = 0; i < 2 && walkers.Count < WalkerPool; i++)
                {
                    var a = Avatar.Spawn(root, WalkerModels[walkers.Count % WalkerModels.Length], 1 + walkers.Count % 4, walkers.Count % 6, walkers.Count % 8, walkers.Count % 5, "Townsperson");
                    if (a == null) { walkers.Add(null); continue; }
                    var w = a.gameObject.AddComponent<Stroller>();
                    a.gameObject.SetActive(false);
                    walkers.Add(w);
                }
            }
            var me = new Vector2(cam.x, cam.z);
            for (int i = 0; i < walkers.Count; i++)
            {
                var w = walkers[i];
                if (w == null) continue;
                var p = w.transform.position;
                bool far = !inTown || (new Vector2(p.x, p.z) - me).magnitude > 175 || !w.gameObject.activeSelf;
                if (!far) continue;
                if (!inTown) { if (w.gameObject.activeSelf) w.gameObject.SetActive(false); continue; }
                // Find a sidewalk near you that isn't right in front of the camera.
                bool placed = false;
                for (int tries = 0; tries < 12 && !placed; tries++)
                {
                    var (a, b) = Walks[Random.Range(0, Walks.Count)];
                    var mid = (a + b) / 2;
                    float d = (new Vector2(mid.x, mid.z) - me).magnitude;
                    if (d > 150 || d < 30) continue;
                    var look = w.GetComponent<Avatar>();
                    w.gameObject.SetActive(true);
                    w.Set(look, a, b, Random.value, Random.value < 0.5f, Random.Range(1.1f, 1.5f));
                    placed = true;
                }
                if (!placed && w.gameObject.activeSelf && (new Vector2(p.x, p.z) - me).magnitude > 175) w.gameObject.SetActive(false);
            }
        }
    }
}
