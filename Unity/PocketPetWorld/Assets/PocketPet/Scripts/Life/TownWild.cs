using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The open country between the cities: groves, thickets and lone trees on every stretch of lawn
    /// nothing was built on, hills past the edge of the map, and the reeds and rocks around the pond.
    /// You can ride straight through all of it.
    public partial class Town
    {
        const float WildCell = 6;
        static Mesh[][] groves;
        public int WildCount { get; private set; }

        /// Seven sorts of growth, each drawn as one thing: three leafy groves, a pine wood, a pair of
        /// trees with bushes, a thicket and a lone old oak.
        internal static Mesh[][] GroveSets() => Groves();
        static Mesh[][] Groves()
        {
            if (groves != null && groves[0][0] != null) return groves;
            GrowAhead(); var all = growing; growing = null;
            long t = Launch.Now; all.Wait(); Launch.Job("waiting for groves", t);
            var made = new Mesh[all.Result.Length][];
            for (int g = 0; g < made.Length; g++) made[g] = Trees.Clump("Grove " + g, all.Result[g]);
            return groves = made;
        }

        static System.Threading.Tasks.Task<Trees.Mix[][]> growing;

        /// Starts growing the groves on the other cores, so they're ready by the time the first one is planted.
        public static void GrowAhead()
        {
            if (growing != null || (groves != null && groves[0][0] != null)) return;
            var spots = GroveSpots();
            growing = System.Threading.Tasks.Task.Run(() =>
            {
                var all = new Trees.Mix[spots.Count][];
                System.Threading.Tasks.Parallel.For(0, all.Length, g => all[g] = Trees.Blend(spots[g], 4));
                return all;
            });
        }

        static List<List<Trees.Spot>> GroveSpots()
        {
            var rng = new System.Random(77); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var made = new List<List<Trees.Spot>>();
            for (int g = 0; g < 7; g++)
            {
                var s = new List<Trees.Spot>(); int trees = g < 3 ? 6 : g == 3 ? 7 : g == 4 ? 2 : g == 5 ? 0 : 1, low = g < 3 ? 6 : g == 3 ? 3 : g == 4 ? 4 : g == 5 ? 9 : 2;
                for (int i = 0; i < trees; i++)
                {
                    float a = i * 2.4f + g, far = trees == 1 ? 0 : 1.6f + 3.4f * Mathf.Sqrt(i) + R(-0.6f, 0.6f);
                    var kind = g == 3 ? (i % 3 == 2 ? Trees.Kind.Pine : Trees.Kind.Spruce) : g == 6 ? Trees.Kind.Oak : ((i + g) % 4 == 0 ? Trees.Kind.Birch : (i + g) % 4 == 2 ? Trees.Kind.Linden : Trees.Kind.Oak);
                    s.Add(new Trees.Spot { Kind = kind, Which = i + g, At = V(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far), Yaw = R(0, 360), Size = g == 6 ? 1.15f : R(0.62f, 1.05f) });
                }
                for (int i = 0; i < low; i++)
                {
                    float a = R(0, 6.28f), far = g == 5 ? R(0, 4.5f) : R(2.5f, 9);
                    s.Add(new Trees.Spot { Kind = i % 5 == 4 ? Trees.Kind.Bloom : Trees.Kind.Shrub, Which = i, At = V(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far), Yaw = R(0, 360), Size = R(0.8f, 1.7f) });
                }
                made.Add(s);
            }
            return made;
        }

        /// Fills the empty land. Called once everything else stands.
        public void Wild()
        {
            if (Trees.Material == null) return;
            var area = Rect.MinMaxRect(Mtn.East + 8, ShoreZ + 70, World.xMax - 4, NorthZ - 4);
            int w = Mathf.CeilToInt(area.width / WildCell), d = Mathf.CeilToInt(area.height / WildCell);
            var taken = new bool[w, d];
            void Take(Rect r, float pad)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - pad - area.xMin) / WildCell)), x1 = Mathf.Min(w - 1, Mathf.FloorToInt((r.xMax + pad - area.xMin) / WildCell));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - pad - area.yMin) / WildCell)), z1 = Mathf.Min(d - 1, Mathf.FloorToInt((r.yMax + pad - area.yMin) / WildCell));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) taken[x, z] = true;
            }
            foreach (var r in Solids) if (r.width < 400 && r.height < 400) Take(r, r.width < 1.2f && r.height < 1.2f ? 2 : 5);
            foreach (var r in CarOnly) if (r.width < 400 && r.height < 400) Take(r, 4);
            foreach (var r in Parking) Take(r, 4);
            foreach (var (r, _, layer) in Map) if (layer > 0) Take(r, layer == 1 ? 1 : 5);
            foreach (var (foot, _) in Roofs) Take(foot, 5);
            foreach (var r in Roads) Take(r.Horizontal ? Rect.MinMaxRect(r.From, r.At - r.Width / 2, r.To, r.At + r.Width / 2) : Rect.MinMaxRect(r.At - r.Width / 2, r.From, r.At + r.Width / 2, r.To), 6);
            foreach (var way in Ways)
                for (int i = 0; i < way.P.Count; i++)
                {
                    var p = way.P[i]; float h = way.Half;
                    Take(new Rect(p.x - h, p.z - h, h * 2, h * 2), 8);
                }
            Take(new Rect(-60, -20, 130, 90), 0);       // home, and the lots that can be bought next door
            Take(AirportArea, 10); Take(Rect.MinMaxRect(RiverW, area.yMin, RiverE, area.yMax), 6);

            bool Free(int x, int z, int reach)
            {
                for (int i = -reach; i <= reach; i++) for (int k = -reach; k <= reach; k++)
                    if (x + i < 0 || z + k < 0 || x + i >= w || z + k >= d || taken[x + i, z + k]) return false;
                return true;
            }
            var sets = Groves(); var holder = new GameObject("Wild").transform; holder.SetParent(root, false);
            var rng = new System.Random(41); WildCount = 0;
            for (int x = 1; x < w - 1; x++)
                for (int z = 1; z < d - 1; z++)
                {
                    if (taken[x, z]) continue;
                    // Woods come in drifts with meadow between them.
                    float wood = Mathf.PerlinNoise(x * 0.055f + 9, z * 0.055f + 4) * 0.7f + Mathf.PerlinNoise(x * 0.17f, z * 0.17f + 30) * 0.3f; double dice = rng.NextDouble();
                    int kind = -1;
                    if (wood > 0.52f && Free(x, z, 2) && dice < 0.30) kind = wood > 0.66f ? 3 : rng.Next(3);
                    else if (wood > 0.42f && Free(x, z, 1) && dice < 0.10) kind = 4 + rng.Next(3);
                    else if (Free(x, z, 1) && dice < 0.012) kind = 5 + rng.Next(2);
                    if (kind < 0 || WildCount >= 420) continue;
                    var at = V(area.xMin + (x + 0.5f + (float)(rng.NextDouble() - 0.5) * 0.7f) * WildCell, 0, area.yMin + (z + 0.5f + (float)(rng.NextDouble() - 0.5) * 0.7f) * WildCell);
                    Trees.Stand(holder, sets[kind], at, (float)rng.NextDouble() * 360, 0.85f + (float)rng.NextDouble() * 0.4f, "Grove", kind < 4 ? 0.42f : 0.3f, kind < 4 ? 0.16f : 0.1f);
                    WildCount++;
                    int room = kind < 4 ? 2 : 1;
                    for (int i = -room; i <= room; i++) for (int k = -room; k <= room; k++) taken[x + i, z + k] = true;
                }
            Debug.Log("[PocketPet] Groves on open land: " + WildCount);
        }

        static readonly HashSet<string> Flat = new HashSet<string> { "Sidewalk", "Curb", "Crosswalk", "Line", "Lane", "Stop line", "Stall" };

        /// Street paint, curbs and sidewalks are laid one by one; this joins them into one piece per
        /// material for every patch of town, so a street costs a handful of draws instead of hundreds.
        public void Bundle()
        {
            const float Patch = 90;
            var piles = new Dictionary<(Material, int, int), List<CombineInstance>>(); var done = new List<GameObject>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!Flat.Contains(r.name) || r.transform.childCount > 0 || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || (!KitLater.Readable(f.sharedMesh) && !Shapes.IsBox(f.sharedMesh)) || f.sharedMesh.subMeshCount != 1) continue;
                var up = r.transform.parent; bool ours = false;        // blocks that come and go keep their own
                while (up != null) { if (up == root) { ours = true; break; } if (up.name.EndsWith("near", System.StringComparison.OrdinalIgnoreCase)) break; up = up.parent; }
                if (!ours) continue;
                var at = r.bounds.center; var key = (r.sharedMaterial, Mathf.FloorToInt(at.x / Patch), Mathf.FloorToInt(at.z / Patch));
                if (!piles.TryGetValue(key, out var pile)) piles[key] = pile = new List<CombineInstance>();
                pile.Add(new CombineInstance { mesh = r.transform.up.y > 0.999f ? Shapes.Bottomless(f.sharedMesh) : Shapes.Readable(f.sharedMesh), transform = r.localToWorldMatrix }); done.Add(r.gameObject);
            }
            var holder = new GameObject("Street paint").transform; holder.SetParent(root, false);
            foreach (var kv in piles)
            {
                var mesh = new Mesh { name = "Street paint", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true); MeshPack.Finish(mesh);
                var go = new GameObject("Paint"); go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key.Item1; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var go in done) Object.DestroyImmediate(go);
            Shapes.DropLoose();
            Debug.Log("[PocketPet] Street paint: " + done.Count + " pieces into " + piles.Count);
        }

        /// A grassy hill with trees on it, out past where you can go.
        void Hill(float x, float z, float rx, float high, float rz, int seed)
        {
            const int Rings = 9, Around = 26;
            float Rise(float far, float a) => high * Mathf.Pow(Mathf.Max(0, Mathf.Cos(Mathf.Min(far, 1) * Mathf.PI / 2)), 1.6f) * (1 + 0.22f * Mathf.Sin(a * 3 + seed) * far + 0.13f * Mathf.Sin(a * 7 - seed) * far) - 0.05f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int r = 0; r <= Rings; r++)
                for (int k = 0; k <= Around; k++)
                {
                    float a = k * Mathf.PI * 2 / Around, far = r / (float)Rings; var p = V(x + Mathf.Cos(a) * rx * far, Rise(far, a), z + Mathf.Sin(a) * rz * far);
                    v.Add(p); uv.Add(new Vector2(p.x, p.z) / 2);
                }
            for (int r = 0; r < Rings; r++)
                for (int k = 0; k < Around; k++)
                {
                    int i = r * (Around + 1) + k, o = i + Around + 1;
                    t.Add(i); t.Add(o + 1); t.Add(o); t.Add(i); t.Add(i + 1); t.Add(o + 1);
                }
            var mesh = new Mesh { name = "Hill" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(!MeshDiet.Off);
            var go = new GameObject("Far hill"); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = Look.Lawn(0.35f);
            if (Trees.Material == null) return;
            var rng = new System.Random(seed); var sets = Groves();
            for (int i = 0; i < 4; i++)
            {
                float a = (float)rng.NextDouble() * 6.28f, far = 0.15f + 0.7f * (float)rng.NextDouble();
                Trees.Stand(root, sets[rng.Next(4)], V(x + Mathf.Cos(a) * rx * far, Rise(far, a) - 1.1f, z + Mathf.Sin(a) * rz * far), (float)rng.NextDouble() * 360, 1.1f, "Hill trees", 0.42f, 0.16f);
            }
        }

        /// Reeds and stones where the pond meets the bank.
        void PondEdge()
        {
            var rng = new System.Random(8); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var reeds = new List<Trees.Spot>();
            for (int i = 0; i < 90; i++)
            {
                float a = R(0, 6.283f); if (Mathf.Sin(a * 3 + 1) < -0.25f) continue;       // a few open spots to reach the water
                float far = R(-0.5f, 0.75f);
                reeds.Add(new Trees.Spot { Kind = Trees.Kind.Meadow, Which = i, At = V(Mathf.Cos(a) * (PondSize.x + far), 0, Mathf.Sin(a) * (PondSize.y + far)), Yaw = R(0, 360), Size = R(0.7f, 1.35f) });
            }
            if (Trees.Material != null) Trees.Stand(root, Trees.Clump("Reeds", reeds), V(PondCenter.x, 0, PondCenter.y), 0, 1, "Reeds", 0.5f, 0.2f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 0.2417f + R(-0.08f, 0.08f), s = R(0.35f, 1.1f), far = R(0.1f, 0.6f);
                Catalog.Spawn(root, new[] { "Rock_Medium_" + (1 + i % 3), "Rock_Medium_1" }, V(PondCenter.x + Mathf.Cos(a) * (PondSize.x + far), -0.12f * s, PondCenter.y + Mathf.Sin(a) * (PondSize.y + far)), R(0, 360), V(s, s * 0.7f, s), true, "Bank stone");
            }
        }
    }
}
