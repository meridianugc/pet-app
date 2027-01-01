using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Real grass around you. Every so often it draws the ground nearby from above into a small map:
    /// where lawn is the top thing, grass stands; under paving, walls, floors or a parked car it
    /// doesn't. So nobody has to say where grass goes: any ground made of Look.Lawn or Surf "grass"
    /// grows it. The blades are a few fixed sheets that follow you in steps of their own pattern,
    /// which is why they seem to stay put. See Grass.shader.
    public class Meadow : MonoBehaviour
    {
        const float Wide = 128, Deep = 6, Cell = 32, Redraw = 9;
        const int Pixels = 512;

        class Piece { public Renderer R; public Bounds B; public int Seen; public bool Park; }
        /// Ground that's open country wherever it lies. Everything else in a big land (Learn with park) is a lawn, and kept short.
        public static readonly HashSet<Material> Country = new HashSet<Material>();
        static int learned;
        static readonly Dictionary<(int, int), List<Piece>> near = new Dictionary<(int, int), List<Piece>>();
        static readonly List<Piece> wide = new List<Piece>();
        static readonly HashSet<Renderer> known = new HashSet<Renderer>();
        static Meadow I;
        static int stamp;

        RenderTexture map; CommandBuffer cmd; Material blades, far, clumps, none;
        readonly Dictionary<Material, Material> lawns = new Dictionary<Material, Material>(), wilds = new Dictionary<Material, Material>();
        Transform nearSheet, farSheet, clumpSheet;
        Vector3 drawnAt = Vector3.one * 1e6f; float nextDraw; Vector3 before; float speed; bool any; int waiting;
        static readonly int MapAt = Shader.PropertyToID("_GrassMapAt"), At = Shader.PropertyToID("_GrassAt"), Map = Shader.PropertyToID("_GrassMap"), Slope = Shader.PropertyToID("_GrassSlope");
        Vector2 lean;

        /// Files the ground and whatever stands on it. Called with everything Reach sorts.
        public static void Learn(Transform root, bool park = false)
        {
            if (park && ++learned % 80 == 0) { known.RemoveWhere(r => r == null); wide.RemoveAll(p => p.R == null); }      // pieces of a big land come and go
            var trees = Trees.Material; if (wide.Count > 0) wide.RemoveAll(q => q.R == null);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;      // a block's shade holds its own lawn once more: that would count as a lid on it
                if (r.sharedMaterial == trees && trees != null || !known.Add(r)) continue;
                var b = Reach.Bounds(r);
                if (b.size.x < 0.35f && b.size.z < 0.35f) continue;
                var p = new Piece { R = r, B = b, Park = park };
                if (b.size.x > Cell * 3 || b.size.z > Cell * 3) { wide.Add(p); continue; }
                for (int x = Mathf.FloorToInt(b.min.x / Cell); x <= Mathf.FloorToInt(b.max.x / Cell); x++)
                    for (int z = Mathf.FloorToInt(b.min.z / Cell); z <= Mathf.FloorToInt(b.max.z / Cell); z++)
                    {
                        if (!near.TryGetValue((x, z), out var list)) near[(x, z)] = list = new List<Piece>(); else if (list.Count % 24 == 23) list.RemoveAll(q => q.R == null);
                        list.Add(p);
                    }
            }
            if (I != null) I.drawnAt = Vector3.one * 1e6f;
        }

        /// Everything standing within half of here that reaches above floor and is big enough to keep snow off the ground.
        public static void Overhead(Vector3 at, float half, float floor, List<Renderer> into)
        {
            into.Clear(); stamp++;
            void Look(Piece p)
            {
                if (p.Seen == stamp) return; p.Seen = stamp;
                if (p.R == null || p.B.max.y < floor || p.B.size.x < 0.9f && p.B.size.z < 0.9f || p.B.max.x < at.x - half || p.B.min.x > at.x + half || p.B.max.z < at.z - half || p.B.min.z > at.z + half) return;
                if (p.R.gameObject.activeInHierarchy) into.Add(p.R);
            }
            foreach (var p in wide) Look(p);
            for (int x = Mathf.FloorToInt((at.x - half) / Cell); x <= Mathf.FloorToInt((at.x + half) / Cell); x++)
                for (int z = Mathf.FloorToInt((at.z - half) / Cell); z <= Mathf.FloorToInt((at.z + half) / Cell); z++)
                    if (near.TryGetValue((x, z), out var list)) foreach (var p in list) Look(p);
        }

        /// Something moved on the lawn: look at the ground again soon.
        public static void Again() { if (I != null) I.drawnAt = Vector3.one * 1e6f; }

        /// For measuring what the grass costs (ChipTest).
        public static bool Hidden { get => I != null && !I.gameObject.activeSelf; set { if (I != null) I.gameObject.SetActive(!value); } }

        /// Called every frame with where the player is. much 0 puts the grass away.
        public static void Tick(Vector3 at, float much)
        {
            if (I == null)
            {
                I = new GameObject("Meadow").AddComponent<Meadow>();
                I.Make();
            }
            I.Follow(at, much);
        }

        void Make()
        {
            var template = Resources.Load<Material>("PocketPet/Grass");
            if (template == null || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)) return;
            map = new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "Grass map", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            cmd = new CommandBuffer { name = "Grass map" };
            none = new Material(template) { name = "Not grass" };
            blades = new Material(template) { name = "Blades" }; blades.SetFloat("_Kind", 0);
            far = new Material(template) { name = "Far blades" }; far.SetFloat("_Kind", 1);
            clumps = new Material(template) { name = "Clumps" }; clumps.SetFloat("_Kind", 2); clumps.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/Nature/tree_c"));
            nearSheet = Sheet("Near grass", blades, 3, 1, 3, 95, 5);
            farSheet = Sheet("Far grass", far, 6, 3, 1, 9, 3);
            clumpSheet = Sheet("Clumps", clumps, 12, 3, 1, 0.16f, 4);
        }

        /// A square of (2 * half + 1) blocks each way, every block tiles x tiles of the same pattern.
        /// Blocks are drawn on their own, so the ones behind you cost nothing.
        Transform Sheet(string name, Material m, float tile, int tiles, int half, float perMeter, int corners)
        {
            var root = new GameObject(name).transform; root.SetParent(transform, false);
            var rng = new System.Random(name.Length * 31); float N() => (float)rng.NextDouble();
            int count = Mathf.RoundToInt(tile * tile * perMeter); int side = Mathf.CeilToInt(Mathf.Sqrt(count));
            var seeds = new List<(Vector2 at, Color c)>();
            for (int i = 0; i < side * side; i++) seeds.Add((new Vector2((i % side + N()) / side, (i / side + N()) / side) * tile, new Color(N(), N(), N(), N())));
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int a = 0; a < tiles; a++)
                for (int b = 0; b < tiles; b++)
                    foreach (var s in seeds)
                    {
                        int k = v.Count; var p = new Vector3(s.at.x + a * tile, 0, s.at.y + b * tile);
                        for (int i = 0; i < corners; i++) { v.Add(p); c.Add(s.c); }
                        if (corners == 5) { uv.Add(new Vector2(-1, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(-1, 0.5f)); uv.Add(new Vector2(1, 0.5f)); uv.Add(new Vector2(0, 1)); t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3, k + 2, k + 4, k + 3 }); }
                        else if (corners == 3) { uv.Add(new Vector2(-1, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); t.AddRange(new[] { k, k + 2, k + 1 }); }
                        else { uv.Add(new Vector2(-1, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(-1, 1)); uv.Add(new Vector2(1, 1)); t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
                    }
            float w = tile * tiles;
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(new Vector3(w / 2, 0, w / 2), new Vector3(w + 1, 12, w + 1)); mesh.UploadMeshData(true);
            for (int x = -half; x <= half; x++)
                for (int z = -half; z <= half; z++)
                {
                    var go = new GameObject("Block"); go.transform.SetParent(root, false); go.transform.localPosition = new Vector3((x - 0.5f) * w, 0, (z - 0.5f) * w);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            return root;
        }

        void Follow(Vector3 at, float much)
        {
            if (map == null) return;
            float step = Time.unscaledDeltaTime; var move = at - before; before = at; move.y = 0;
            if (step > 0) speed = Mathf.Lerp(speed, Mathf.Min(move.magnitude / step, 90), 1 - Mathf.Exp(-step * 4));
            // At speed the map is drawn farther ahead and less often.
            var off = at - drawnAt; bool high = Mathf.Abs(off.y - off.x * lean.x - off.z * lean.y) > 1.2f; off.y = 0;
            if (much > 0 && (off.magnitude > (speed > 13 ? Redraw * 2 : Redraw) || high || waiting > 0) && Time.unscaledTime > nextDraw) Draw(at + (speed > 8 && step > 0 ? move / step * 0.35f : Vector3.zero));
            bool show = much > 0 && any;
            if (nearSheet.gameObject.activeSelf != (show && speed < 16)) nearSheet.gameObject.SetActive(show && speed < 16);
            if (farSheet.gameObject.activeSelf != (show && much > 0.7f)) farSheet.gameObject.SetActive(show && much > 0.7f);
            if (clumpSheet.gameObject.activeSelf != (show && much > 0.4f)) clumpSheet.gameObject.SetActive(show && much > 0.4f);
            if (!show) return;
            Snap(nearSheet, 3, at); Snap(farSheet, 6, at); Snap(clumpSheet, 12, at);
            Shader.SetGlobalVector(At, new Vector4(at.x, at.y, at.z, 1));
        }

        static void Snap(Transform t, float tile, Vector3 at) => t.position = new Vector3(Mathf.Round(at.x / tile) * tile, at.y, Mathf.Round(at.z / tile) * tile);

        /// On a hillside in the big lands the map leans with the ground, or the grass would stop a few steps uphill. Level ground beside a bank stays level.
        static Vector2 Leans(Vector3 at)
        {
            if (at.z > -5000) return Vector2.zero; const float D = 14; float y = Abroad.Level(at.x, at.z, at.y); if (Mathf.Abs(y - at.y) > 3) return Vector2.zero;
            float One(float dx, float dz) { float a = Abroad.Level(at.x + dx, at.z + dz, at.y + 3) - y, b = y - Abroad.Level(at.x - dx, at.z - dz, at.y + 3); return a * b <= 0 ? 0 : Mathf.Clamp((Mathf.Abs(a) < Mathf.Abs(b) ? a : b) / D, -0.6f, 0.6f); }
            return new Vector2(One(D, 0), One(0, D));
        }

        /// The ground from above. Lawn writes its color and height, everything else writes nothing over it.
        void Draw(Vector3 at)
        {
            nextDraw = Time.unscaledTime + 0.4f; drawnAt = at; lean = Leans(at); stamp++; any = false; waiting = Mathf.Max(0, waiting - 1);
            float bottom = at.y - Deep + 0.8f, half = Wide / 2;
            var area = new Bounds(new Vector3(at.x, at.y + 0.8f - Deep / 2, at.z), new Vector3(Wide, Deep + (Mathf.Abs(lean.x) + Mathf.Abs(lean.y)) * Wide, Wide));
            cmd.Clear(); cmd.SetRenderTarget(map); cmd.ClearRenderTarget(true, true, Color.clear);
            var spot = new Vector4(at.x, at.z, 1 / Wide, bottom);
            cmd.SetGlobalVector(MapAt, spot); cmd.SetGlobalVector(Slope, lean);
            foreach (var p in wide) Add(p, area);
            for (int x = Mathf.FloorToInt((at.x - half) / Cell); x <= Mathf.FloorToInt((at.x + half) / Cell); x++)
                for (int z = Mathf.FloorToInt((at.z - half) / Cell); z <= Mathf.FloorToInt((at.z + half) / Cell); z++)
                    if (near.TryGetValue((x, z), out var list)) foreach (var p in list) Add(p, area);
            if (!any) return;
            Graphics.ExecuteCommandBuffer(cmd);
            Shader.SetGlobalVector(MapAt, spot); Shader.SetGlobalVector(Slope, lean); Shader.SetGlobalTexture(Map, map);
        }

        static readonly List<Material> mats = new List<Material>();
        static readonly Dictionary<Material, bool> grassy = new Dictionary<Material, bool>();

        static readonly Dictionary<Material, bool> paved = new Dictionary<Material, bool>();
        static bool Paved(Material m) { if (!paved.TryGetValue(m, out bool yes)) paved[m] = yes = m.name.StartsWith("Surf asphalt") || m.name.StartsWith("Surf concrete") || m.name.StartsWith("Surf paving") || m.name.StartsWith("Surf slabs"); return yes; }

        /// Where two grounds meet on the big lands the second lies over the first once more, fading out (LandSkin.Blend). It's no lid: the ground under it says what grows.
        static readonly Dictionary<Material, bool> fades = new Dictionary<Material, bool>();
        static bool Fades(Material m) { if (!fades.TryGetValue(m, out bool yes)) fades[m] = yes = m.name.StartsWith("Soil "); return yes; }

        void Add(Piece p, Bounds area)
        {
            if (p.Seen == stamp) return;
            p.Seen = stamp;
            if (p.R == null || !p.B.Intersects(area) || !p.R.gameObject.activeInHierarchy) return;
            p.R.GetSharedMaterials(mats);
            for (int i = 0; i < mats.Count; i++)
            {
                var m = mats[i];
                if (m == null || Fades(m)) continue;
                var with = none;
                if (!grassy.TryGetValue(m, out bool grass)) grassy[m] = grass = m.name.StartsWith("Surf grass");
                if (grass)
                {
                    any = true; bool open = p.Park ? Country.Contains(m) : p.B.size.x * p.B.size.z > 6000; var kept = open ? wilds : lawns;
                    if (!kept.TryGetValue(m, out with))
                    {
                        kept[m] = with = new Material(none) { name = open ? "Wild" : "Lawn" };
                        var c = Surf.GrassColor(m); c.a = open ? 2 : 1; with.SetVector("_Tint", c);
                    }
                }
                cmd.DrawRenderer(p.R, with, i, !grass && Paved(m) ? 3 : 1);
            }
        }
    }
}
