using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The forests abroad. Stands of trees a street wide, grown leaf by leaf like the ones at home, fill the land
    /// between the roads, the lakes and the farms: big ones deep in the woods, small ones and single trees out to
    /// the edges, glades with flowers where the woods open up. Each stand is one thing to draw at three levels of
    /// detail, and only the ones round you are up.
    public partial class Town
    {
        /// Big 0-4 (about 20 m round the middle), medium 5-7 (10 m), small 8-11 (4 m), open ground 12-13; the
        /// south's own: a big oak wood 14, a medium one 15, small ones 16-17.
        const int WoodKinds = 18;
        static readonly float[] woodReach = { 20, 20, 20, 20, 20, 10, 10, 10, 4, 4, 4, 4, 6, 6, 20, 10, 4, 4 };
        public enum EuroWoods { North, Snow, South }
        static int[] WoodsOf(EuroWoods style) => style == EuroWoods.North ? new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 } : style == EuroWoods.Snow ? new[] { 2, 5, 8, 9 } : new[] { 12, 13, 14, 15, 16, 17 };

        struct WoodStand { public Vector3 At; public float Yaw, Size; public int Kind; public GameObject Go; }
        class WoodLand { public bool Snow; public float Far = 1;      // Far: how much sooner than the big stands these go up and down
             public Transform Root; public readonly Dictionary<Vector2Int, List<WoodStand>> Cells = new Dictionary<Vector2Int, List<WoodStand>>(); public readonly HashSet<Vector2Int> Up = new HashSet<Vector2Int>(); }
        const float WoodCell = 120, WoodUp = 480, WoodGone = 560;
        static readonly Dictionary<Abroad.Land, WoodLand[]> euroWoods = new Dictionary<Abroad.Land, WoodLand[]>();
        static readonly Mesh[][] woodSets = new Mesh[WoodKinds][]; static List<List<Trees.Spot>> woodSpots; static System.Threading.Tasks.Task<Trees.Mix[][]> woodGrowing;
        static readonly System.Diagnostics.Stopwatch woodClock = new System.Diagnostics.Stopwatch();

        /// What stands in each kind of stand.
        static List<List<Trees.Spot>> WoodSpots()
        {
            if (woodSpots != null) return woodSpots;
            var rng = new System.Random(515); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var all = new List<List<Trees.Spot>>();
            for (int g = 0; g < WoodKinds; g++)
            {
                var s = new List<Trees.Spot>(); float reach = woodReach[g];
                bool south = g >= 14; int trees = g < 5 ? 23 : g < 8 ? 5 : g < 12 ? 1 + g % 2 : g == 14 ? 13 : g == 15 ? 4 : g == 16 ? 1 : 0, low = g < 5 ? 12 : g < 8 ? 5 : g < 12 ? 2 : g == 14 ? 18 : g == 15 ? 8 : g > 15 ? 5 : 9;
                for (int i = 0; i < trees; i++)
                {
                    float a = i * 2.4f + g * 0.7f, far = trees < 3 ? i * 2.6f : reach * 0.92f * Mathf.Sqrt((i + 0.4f) / trees);
                    // Spruce woods, a pine heath, a birch wood, and the mix of the three.
                    var kind = g == 3 || g == 6 ? (i % 6 == 5 ? Trees.Kind.Spruce : Trees.Kind.Pine) : g == 4 || g == 7 ? (i % 5 == 4 ? Trees.Kind.Spruce : Trees.Kind.Birch) : g == 8 || g == 9 ? Trees.Kind.Spruce : g == 10 ? Trees.Kind.Birch : g == 11 ? Trees.Kind.Pine
                        : g != 2 && (i * 7 + g) % 9 == 0 ? Trees.Kind.Birch : (i + g) % 4 == 3 ? Trees.Kind.Pine : Trees.Kind.Spruce;
                    if (south) kind = i % 4 == 3 ? Trees.Kind.Linden : Trees.Kind.Oak;
                    float size = g >= 8 && !south && i > 0 ? R(0.35f, 0.55f) : i % 7 == 6 ? R(0.4f, 0.6f) : R(0.82f, 1.35f);
                    s.Add(new Trees.Spot { Kind = kind, Which = i + g, At = V(Mathf.Cos(a) * far + R(-1, 1), 0, Mathf.Sin(a) * far + R(-1, 1)), Yaw = R(0, 360), Size = size });
                }
                for (int i = 0; i < low; i++)
                {
                    float a = R(0, 6.28f), far = reach * Mathf.Sqrt(R(0.02f, 1)); bool open = g == 12 || g == 13;
                    s.Add(new Trees.Spot { Kind = open ? (i % 4 == 3 ? Trees.Kind.Bloom : Trees.Kind.Meadow) : i % 6 == 5 ? Trees.Kind.Meadow : south && i % 4 == 2 ? Trees.Kind.Bloom : Trees.Kind.Shrub, Which = i, At = V(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far), Yaw = R(0, 360), Size = open ? R(0.8f, 1.3f) : south ? R(0.8f, 1.7f) : R(0.5f, 1.1f) });
                }
                all.Add(s);
            }
            return woodSpots = all;
        }

        /// Starts growing a country's stands on the other cores while the rest of it goes up.
        public static void GrowWoods(EuroWoods style)
        {
            if (woodGrowing != null) return;
            var spots = WoodSpots(); var kinds = Array.FindAll(WoodsOf(style), g => woodSets[g] == null || woodSets[g][0] == null);
            if (kinds.Length == 0) return;
            woodGrowing = System.Threading.Tasks.Task.Run(() =>
            {
                var all = new Trees.Mix[spots.Count][];
                System.Threading.Tasks.Parallel.ForEach(kinds, g => all[g] = Trees.Blend(spots[g]));
                return all;
            });
        }

        /// The stands as shapes, one a frame. Needed before the first one can go up.
        static IEnumerator WoodShapes(EuroWoods style)
        {
            // Twice at most: another country's may have been growing when we asked.
            for (int go = 0; go < 2; go++)
            {
                GrowWoods(style); if (woodGrowing == null) yield break;
                var task = woodGrowing; while (!task.IsCompleted) yield return null;
                var mix = task.Result; woodGrowing = null;
                for (int g = 0; g < mix.Length; g++) if (mix[g] != null) { woodSets[g] = Trees.Clump("Wood " + g, mix[g]); mix[g] = null; yield return null; }
            }
        }

        /// Fills an area (from the country's middle) with forest, leaving out roads, water, walls and `keep`.
        /// `thick` says how wooded a place is: 0 open, 1 deep forest.
        public static IEnumerator EuroForest(Abroad.Land l, Rect area, Func<float, float, float> Height, Func<float, float, float> thick, List<Rect> keep, EuroWoods style, int seed)
        {
            if (Trees.Material == null) yield break;
            yield return WoodShapes(style); bool snow = style == EuroWoods.Snow;
            if (!euroWoods.TryGetValue(l, out var woods)) euroWoods[l] = woods = new[] { new WoodLand { Snow = snow }, new WoodLand { Snow = snow, Far = 0.5f } };
            const float Cell = 5; int w = Mathf.CeilToInt(area.width / Cell), d = Mathf.CeilToInt(area.height / Cell);
            // How many cells it is to the nearest thing that's in the way.
            var room = new byte[w, d];
            for (int x = 0; x < w; x++) for (int z = 0; z < d; z++) room[x, z] = 255;
            void Take(Rect r, float pad)      // r in the world
            {
                float ox = l.Origin.x + area.xMin, oz = l.Origin.y + area.yMin;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - pad - ox) / Cell)), x1 = Mathf.Min(w - 1, Mathf.FloorToInt((r.xMax + pad - ox) / Cell));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - pad - oz) / Cell)), z1 = Mathf.Min(d - 1, Mathf.FloorToInt((r.yMax + pad - oz) / Cell));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) room[x, z] = 0;
            }
            foreach (var r in l.Solids) Take(r, r.width < 1.2f && r.height < 1.2f ? 1.5f : 4);
            foreach (var r in l.Parking) Take(r, 3);
            foreach (var r in l.Canals) Take(r, 4);
            foreach (var r in l.Roads) Take(r, 2);
            for (int x = 0; x < w; x += 2) for (int z = 0; z < d; z += 2) { var q = new Vector2(l.Origin.x + area.xMin + (x + 1) * Cell, l.Origin.y + area.yMin + (z + 1) * Cell); if (room[x, z] != 0 && l.OnWater(q)) Take(new Rect(q.x - 4.9f, q.y - 4.9f, 9.8f, 9.8f), 0); }
            foreach (var r in keep) Take(l.R(r.xMin, r.yMin, r.xMax, r.yMax), 0);
            // Clear ground either side of a runway, as every airfield keeps it (and the landing is watched from there).
            if (l.RunwayA != l.RunwayB) Take(Rect.MinMaxRect(Mathf.Min(l.RunwayA.x, l.RunwayB.x) - 300, Mathf.Min(l.RunwayA.z, l.RunwayB.z) - 100, Mathf.Max(l.RunwayA.x, l.RunwayB.x) + 200, Mathf.Max(l.RunwayA.z, l.RunwayB.z) + 60), 0);
            foreach (var way in l.Ways)
                for (float s = 0; s <= way.Len; s += 4) { var p = way.At(s, out _); float h = way.Width / 2; Take(new Rect(p.x - h, p.y - h, h * 2, h * 2), 3.5f); }
            for (int x = 0; x < w; x++) { room[x, 0] = 0; room[x, d - 1] = 0; } for (int z = 0; z < d; z++) { room[0, z] = 0; room[w - 1, z] = 0; }
            yield return null;
            void Spread()
            {
                for (int x = 1; x < w - 1; x++) for (int z = 1; z < d - 1; z++) room[x, z] = (byte)PocketPet.Num.Min(room[x, z], 1 + Mathf.Min(Mathf.Min(room[x - 1, z], room[x, z - 1]), Mathf.Min(room[x - 1, z - 1], room[x - 1, z + 1])), 254);
                for (int x = w - 2; x > 0; x--) for (int z = d - 2; z > 0; z--) room[x, z] = (byte)PocketPet.Num.Min(room[x, z], 1 + Mathf.Min(Mathf.Min(room[x + 1, z], room[x, z + 1]), Mathf.Min(room[x + 1, z - 1], room[x + 1, z + 1])), 254);
            }
            Spread(); yield return null;

            var rng = new System.Random(seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); int made = 0, trunks = 0;
            bool Deep(float x, float z, out float t)
            {
                // Woods come in drifts, with glades between them.
                float drift = Mathf.PerlinNoise(x * 0.0075f + seed, z * 0.0075f + 7) * 0.75f + Mathf.PerlinNoise(x * 0.027f, z * 0.027f + seed) * 0.25f;
                t = thick(x, z); return drift < t * 0.95f - 0.08f;
            }
            foreach (int pass in new[] { 0, 1, 2, 3 })
            {
                // Big stands first, then what still fits between them.
                float reach = pass == 0 ? 20 : pass == 1 ? 10 : pass == 2 ? 4 : 6, step = pass == 0 ? 36 : pass == 1 ? 19 : pass == 2 ? 9 : 22; int need = pass == 0 ? 4 : pass == 1 ? 2 : 1;
                for (float gx = area.xMin + step / 2; gx < area.xMax; gx += step)
                {
                    for (float gz = area.yMin + step / 2; gz < area.yMax; gz += step)
                    {
                        float x = gx + R(-0.12f, 0.12f) * step, z = gz + R(-0.12f, 0.12f) * step; int cx = Mathf.FloorToInt((x - area.xMin) / Cell), cz = Mathf.FloorToInt((z - area.yMin) / Cell);
                        if (cx < 0 || cz < 0 || cx >= w || cz >= d || room[cx, cz] < need) continue;
                        bool deep = Deep(x, z, out float t); if (t <= 0) continue;
                        if (pass < 3 && !deep && !(pass == 2 && rng.NextDouble() < 0.1f * t)) continue;
                        if (pass == 3 && (deep || snow || rng.NextDouble() < 0.35f)) continue;
                        float lo = 1e9f, hi = -1e9f;
                        for (int i = 0; i < 5; i++) { float e = reach * 0.8f, h = Height(x + (i == 1 ? e : i == 2 ? -e : 0), z + (i == 3 ? e : i == 4 ? -e : 0)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); }
                        if (hi - lo > (pass == 0 ? 2.4f : pass == 1 ? 2 : 2.6f)) continue;        // too steep for one this wide: smaller ones follow the slope
                        float sort = Mathf.PerlinNoise(x * 0.004f + 40, z * 0.004f + seed);        // spruce here, pine heath there
                        int kind = pass == 3 ? 12 + rng.Next(2) : pass == 0 ? (sort > 0.6f ? 3 : sort < 0.34f ? 4 : rng.Next(3)) : pass == 1 ? (sort > 0.6f ? 6 : sort < 0.36f ? 7 : 5) : (sort > 0.6f ? 11 : sort < 0.36f ? 10 : 8 + rng.Next(2));
                        if (snow) kind = pass == 0 ? 2 : pass == 1 ? 5 : 8 + rng.Next(2); else if (style == EuroWoods.South && pass < 3) kind = 14 + pass + (pass == 2 ? rng.Next(2) : 0);
                        var at = l.W(x, (lo + hi) / 2 - (hi - lo) * 0.3f, z); var wood = new WoodStand { At = at, Kind = kind, Yaw = R(0, 360), Size = R(0.88f, 1.08f) };
                        var key = new Vector2Int(Mathf.FloorToInt(at.x / WoodCell), Mathf.FloorToInt(at.z / WoodCell));
                        var cells = woods[pass < 2 ? 0 : 1].Cells; if (!cells.TryGetValue(key, out var cell)) cells[key] = cell = new List<WoodStand>(); cell.Add(wood); made++;
                        // The trunks are really there: you walk round them.
                        var turn = Quaternion.Euler(0, wood.Yaw, 0);
                        foreach (var s in WoodSpots()[kind]) if (s.Kind <= Trees.Kind.Spruce && s.Size > 0.6f) { var p = at + turn * s.At * wood.Size; l.Solid(new Rect(p.x - 0.32f, p.z - 0.32f, 0.64f, 0.64f)); trunks++; }
                        int fill = Mathf.Max(0, Mathf.RoundToInt(reach * 0.8f / Cell));
                        for (int i = -fill; i <= fill; i++) for (int k = -fill; k <= fill; k++) if (cx + i >= 0 && cz + k >= 0 && cx + i < w && cz + k < d) room[cx + i, cz + k] = 0;
                    }
                    if (made % 5 == 0) yield return null;
                }
                // What's left over, measured again for the smaller ones.
                for (int x = 0; x < w; x++) for (int z = 0; z < d; z++) if (room[x, z] > 0) room[x, z] = 255;
                Spread(); yield return null;
            }
            Debug.Log("[PocketPet] Forest in " + l.Name + ": " + made + " stands, " + trunks + " trunks");
        }

        /// Stands near you go up, the ones you've left come down. A few a frame.
        static void WoodTick(Abroad.Land l, Vector3 me, bool now)
        {
            if (!euroWoods.TryGetValue(l, out var both) || Trees.Material == null) return;
            woodClock.Restart(); float budget = now || EuroRush ? 900 : 1.5f; WoodTick(l, both[1], me, now, budget); WoodTick(l, both[0], me, now, budget * 2);
        }

        static void WoodTick(Abroad.Land l, WoodLand woods, Vector3 me, bool now, float budget)
        {
            if (woods.Root == null) { woods.Root = new GameObject("Woods").transform; woods.Root.SetParent(l.Root, false); woods.Up.Clear(); foreach (var c in woods.Cells.Values) for (int i = 0; i < c.Count; i++) { var w = c[i]; w.Go = null; c[i] = w; } }
            var cam = Camera.main; var at = cam != null && !now ? cam.transform.position : me; float far = Mathf.Max(WoodUp, Abroad.Sight + 60) * woods.Far;
            int cx = Mathf.FloorToInt(at.x / WoodCell), cz = Mathf.FloorToInt(at.z / WoodCell), n = Mathf.CeilToInt(far / WoodCell);
            float Gap(Vector2Int c) { float dx = PocketPet.Num.Max(c.x * WoodCell - at.x, at.x - (c.x + 1) * WoodCell, 0), dz = PocketPet.Num.Max(c.y * WoodCell - at.z, at.z - (c.y + 1) * WoodCell, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
            woodOut.Clear(); foreach (var c in woods.Up) if (Gap(c) > far + WoodGone - WoodUp) woodOut.Add(c);
            foreach (var c in woodOut)
            {
                var cell = woods.Cells[c]; for (int i = 0; i < cell.Count; i++) { var w = cell[i]; if (w.Go != null) UnityEngine.Object.Destroy(w.Go); w.Go = null; cell[i] = w; }
                woods.Up.Remove(c);
            }
            // From where you are outward.
            for (int ring = 0; ring <= n; ring++)
                for (int x = -ring; x <= ring; x++)
                    for (int z = -ring; z <= ring; z += Mathf.Abs(x) == ring ? 1 : Mathf.Max(1, ring * 2))
                    {
                        var c = new Vector2Int(cx + x, cz + z);
                        if (woods.Up.Contains(c) || !woods.Cells.TryGetValue(c, out var cell) || Gap(c) > far) continue;
                        for (int i = 0; i < cell.Count; i++)
                        {
                            var w = cell[i]; if (w.Go != null) continue;
                            float big = woodReach[w.Kind];
                            w.Go = Trees.Stand(woods.Root, woodSets[w.Kind], w.At, w.Yaw, w.Size, "Wood", big > 15 ? 0.95f : big > 8 ? 0.6f : 0.4f, big > 15 ? 0.3f : big > 8 ? 0.2f : 0.13f, woods.Snow); cell[i] = w;
                            if (woodClock.Elapsed.TotalMilliseconds > budget) return;
                        }
                        woods.Up.Add(c);
                    }
        }
        static readonly List<Vector2Int> woodOut = new List<Vector2Int>();

        /// You've left the country for good: its trees go with it.
        static void WoodClear(Abroad.Land l)
        {
            if (!euroWoods.TryGetValue(l, out var woods)) return;
            foreach (var w in woods) if (w.Root != null) UnityEngine.Object.Destroy(w.Root.gameObject);
            euroWoods.Remove(l);
            if (euroWoods.Count > 0) return;
            for (int g = 0; g < WoodKinds; g++) if (woodSets[g] != null) { foreach (var m in woodSets[g]) UnityEngine.Object.Destroy(m); woodSets[g] = null; }
        }
    }
}
