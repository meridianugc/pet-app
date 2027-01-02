using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Trees, bushes and wild plants, grown in code: a trunk that forks into real branches, and twigs
    /// of leaves cut from one shared picture (Tools/nature/leaves.py). Everything here uses a single
    /// material, so a tree is one thing to draw. Each kind is grown a few times and then repeated, in
    /// three versions: full up close, fewer and bigger twigs down the street, and a handful far away.
    /// Catalog.Spawn sends every old tree and bush here by name.
    public static class Trees
    {
        public enum Kind { Oak, Linden, Birch, Pine, Spruce, Shrub, Bloom, Meadow }

        static readonly Dictionary<string, Kind> names = new Dictionary<string, Kind>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "CommonTree_1", Kind.Linden }, { "CommonTree_2", Kind.Oak }, { "CommonTree_3", Kind.Birch }, { "CommonTree_4", Kind.Linden }, { "CommonTree_5", Kind.Oak }, { "tree-large", Kind.Oak },
            { "Pine_1", Kind.Pine }, { "Pine_2", Kind.Spruce }, { "Pine_3", Kind.Pine }, { "Pine_4", Kind.Spruce }, { "Pine_5", Kind.Spruce },
            { "Bush_Common", Kind.Shrub }, { "Bush_Common_Flowers", Kind.Bloom },
        };

        const int Grown = 3;        // how many different ones of each kind
        static Material material;
        static bool looked;
        static readonly Dictionary<int, Mesh[]> made = new Dictionary<int, Mesh[]>();

        public static Material Material
        {
            get
            {
                if (looked) return material;
                looked = true;
                var template = Resources.Load<Material>("PocketPet/Tree"); var color = Resources.Load<Texture2D>("PocketPet/Nature/tree_c");
                if (template == null || color == null) return null;
                QualitySettings.lodBias = 1;
                material = new Material(template) { name = "Trees" };
                material.SetTexture("_BaseMap", color); material.SetTexture("_BumpMap", Resources.Load<Texture2D>("PocketPet/Nature/tree_n"));
                return material;
            }
        }

        static Material snowy;
        /// The same leaves under a load of snow.
        public static Material Snowy
        {
            get { if (snowy == null && Material != null) { snowy = new Material(Material) { name = "Trees in snow" }; snowy.SetFloat("_Snow", 1); } return snowy; }
        }

        static Material blossom;
        /// The same leaves as cherry blossom.
        public static Material Blossom
        {
            get { if (blossom == null && Material != null) { blossom = new Material(Material) { name = "Trees in blossom" }; blossom.SetColor("_Bloom", new Color(1, 0.72f, 0.80f, 1)); } return blossom; }
        }

        /// A tree by its old model name, at the bottom middle of holder and about this big. False when
        /// the name isn't one of ours.
        public static bool Grow(Transform holder, string name, Vector3 size, int seed)
        {
            if (name == null || !names.TryGetValue(name, out var kind) || Material == null) return false;
            Grow(holder, kind, size, seed);
            return true;
        }

        public static void Grow(Transform holder, Kind kind, Vector3 size, int seed, Material coat = null)
        {
            var set = Set(kind, Mathf.Abs(seed) % Grown);
            var t = new GameObject("Grown").transform; t.SetParent(holder, false);
            t.localScale = Fit(set[0].bounds.size, kind, size);
            Levels(t, set, 0.24f, 0.075f, coat);
        }

        static Vector3 Fit(Vector3 b, Kind kind, Vector3 size)
        {
            float wide = Mathf.Max(b.x, b.z), up = (size.y > 0 ? size.y : size.x * 1.8f) / b.y;
            // Real crowns are wider than the old models': let them be, but never far past the room they were given.
            float side = Mathf.Clamp(Mathf.Max(size.x, size.z) * (kind >= Kind.Shrub ? 1.1f : 1.45f) / wide, up * 0.62f, up * 1.2f);
            return new Vector3(side, up, side);
        }

        /// The lightest versions of many trees in one shape, each just where and as big as Grow would stand it:
        /// what a street or a garden shows until you're near.
        public static Mesh FromAfar(string name, List<(Kind kind, int seed, Vector3 at, float yaw, Vector3 size)> trees)
        {
            var m = new Mix();
            foreach (var (kind, seed, at, yaw, size) in trees)
            {
                int which = Mathf.Abs(seed) % Grown; var by = Fit(Set(kind, which)[0].bounds.size, kind, size);
                Add(m, Of(kind, which, 2), at, Quaternion.Euler(0, yaw, 0), by);
            }
            return Finish(name, m.V, m.N, m.U, m.C, m.T);
        }

        static void Add(Mix m, Plant plant, Vector3 at, Quaternion turn, Vector3 by)
        {
            plant.Read(out var pv, out var pn, out var pu, out var pc, out var pt); int first = m.V.Count;
            for (int i = 0; i < pv.Count; i++) { m.V.Add(at + turn * Vector3.Scale(pv[i], by)); m.N.Add(turn * pn[i]); m.U.Add(pu[i]); m.C.Add(pc[i]); }
            foreach (int i in pt) m.T.Add(first + i);
        }

        /// One plant of a clump: what, which of its kind, where, turned how far, how big.
        public struct Spot { public Kind Kind; public int Which; public Vector3 At; public float Yaw, Size; }

        /// Plants already grown, by kind, which and level: the same ones stand in the clumps and on their own. Any core can grow one.
        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, System.Lazy<Plant>> grown = new System.Collections.Concurrent.ConcurrentDictionary<int, System.Lazy<Plant>>();
        static Plant Of(Kind kind, int which, int level) => grown.GetOrAdd(((int)kind * 16 + which) * 4 + level, _ => new System.Lazy<Plant>(() => new Plant(kind, which, level))).Value;
        /// The world stands: what was grown is in shapes by now.
        public static void Forget() => grown.Clear();

        /// A clump's three versions as lists. Touches nothing of the engine's, so it can be worked out on another core.
        public class Mix
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> T = new List<int>();
        }
        public static Mix[] Blend(List<Spot> spots, int makes = 3)
        {
            var set = new Mix[makes];
            for (int level = 0; level < makes; level++)
            {
                var m = set[level] = new Mix();
                // Room for all of it at once: lists that grow as they fill leave twice their size behind.
                int points = 0, corners = 0; foreach (var s in spots) { Of(s.Kind, s.Which % Grown, level).Read(out var v, out _, out _, out _, out var t); points += v.Count; corners += t.Count; }
                m.V.Capacity = points; m.N.Capacity = points; m.U.Capacity = points; m.C.Capacity = points; m.T.Capacity = corners;
                foreach (var s in spots) Add(m, Of(s.Kind, s.Which % Grown, level), s.At, Quaternion.Euler(0, s.Yaw, 0), Vector3.one * s.Size);
            }
            return set;
        }

        /// Many plants in the lightest version there is, as one list: woods that are only ever seen from far off. Any core can do it.
        public static Mix Joined(List<Spot> spots)
        {
            var m = new Mix();
            foreach (var s in spots)
            {
                Of(s.Kind, s.Which % Grown, 3).Read(out var pv, out var pn, out var pu, out var pc, out var pt);
                var turn = Quaternion.Euler(0, s.Yaw, 0); int first = m.V.Count;
                for (int i = 0; i < pv.Count; i++) { m.V.Add(s.At + turn * (pv[i] * s.Size)); m.N.Add(turn * pn[i]); m.U.Add(pu[i]); m.C.Add(pc[i]); }
                foreach (int i in pt) m.T.Add(first + i);
            }
            return m;
        }
        public static Mesh Whole(string name, Mix mix)
        {
            // The colors only say how a leaf swings, so a byte each is plenty, and the directions go in 16 bits.
            var c = new Color32[mix.C.Count]; for (int i = 0; i < c.Length; i++) c[i] = mix.C[i];
            var m = new Mesh { name = name, indexFormat = mix.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(mix.V); m.SetNormals(mix.N); m.SetUVs(0, mix.U); m.SetColors(c); m.SetTriangles(mix.T, 0); m.RecalculateBounds();
            MeshPack.Pack(m); m.UploadMeshData(!MeshDiet.Off); return m;
        }

        /// Several plants grown into one thing to draw, in the usual three versions.
        public static Mesh[] Clump(string name, List<Spot> spots) => Clump(name, Blend(spots));
        public static Mesh[] Clump(string name, Mix[] mix)
        {
            var set = new Mesh[mix.Length];
            for (int i = 0; i < set.Length; i++) set[i] = Finish(name + " " + i, mix[i].V, mix[i].N, mix[i].U, mix[i].C, mix[i].T);
            return set;
        }

        /// Stands a clump up. near and mid are how much of the screen it fills when it gets simpler.
        public static GameObject Stand(Transform parent, Mesh[] set, Vector3 at, float yaw, float size, string name, float near = 0.55f, float mid = 0.2f, bool snow = false)
        {
            if (Material == null) return null;
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); go.transform.localScale = Vector3.one * size;
            Levels(go.transform, set, near, mid, snow ? Snowy : null);
            return go;
        }

        /// Under this much of the screen (two dozen dots high) a grove is the same few big leaves as the woods on the horizon.
        const float Farthest = 0.018f;
        static void Levels(Transform t, Mesh[] set, float near, float mid, Material coat = null)
        {
            var levels = new LOD[set.Length];
            for (int i = 0; i < set.Length; i++)
            {
                var go = new GameObject(i == 0 ? "Near" : i == 1 ? "Mid" : i == 2 ? "Far" : "Farthest"); go.transform.SetParent(t, false);
                go.AddComponent<MeshFilter>().sharedMesh = set[i];
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = coat != null ? coat : Material;
                r.shadowCastingMode = i < 2 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                levels[i] = new LOD(i == 0 ? near : i == 1 ? mid : i == 2 && set.Length > 3 ? Farthest : 0.008f, new Renderer[] { r });
            }
            var group = t.gameObject.AddComponent<LODGroup>(); group.SetLODs(levels); group.RecalculateBounds();
        }

        static Mesh Finish(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Color> c, List<int> t)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            m.UploadMeshData(!MeshDiet.Off);
            return m;
        }

        static Mesh[] Set(Kind kind, int which)
        {
            int key = (int)kind * 16 + which;
            if (made.TryGetValue(key, out var set) && set[0] != null) return set;
            set = new Mesh[3];
            for (int i = 0; i < 3; i++) set[i] = Of(kind, which, i).Finish(kind + " " + which + " " + i);
            return made[key] = set;
        }

        /// Grows one plant. Vertex colors: red how far it swings in the wind, green its own beat,
        /// blue how much light gets in, alpha 1 for leaves and 0 for bark.
        public class Plant
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
            readonly System.Random rng; readonly int level; readonly Kind kind;
            Vector3 heart; float crown = 1, tall = 1;

            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            public Plant(Kind kind, int which, int level)
            {
                this.kind = kind; this.level = level; rng = new System.Random((int)kind * 101 + which * 17 + 5);
                switch (kind)
                {
                    case Kind.Oak: Broad(8, 0.24f, 0.26f, 3.4f, 0.62f, 11, 0); break;
                    case Kind.Linden: Broad(9, 0.20f, 0.27f, 2.5f, 0.8f, 13, 1); break;
                    case Kind.Birch: Broad(9.5f, 0.13f, 0.3f, 2.0f, 0.9f, 13, 2); break;
                    case Kind.Pine: Conifer(12, 0.2f, 0.32f, 2.7f, 0.75f, 5, 3); break;
                    case Kind.Spruce: Conifer(11, 0.17f, 0.06f, 2.3f, 0.42f, 7, 3); break;
                    case Kind.Meadow: Tuft(); break;
                    default: Bush(); break;
                }
            }

            static Vector3 Round(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));

            /// A limb: a bent, tapering tube with its bark running up it.
            void Limb(Vector3[] p, float[] r, int sides, int bark, float swing)
            {
                float y = R(0, 1); int row = v.Count;
                for (int i = 0; i < p.Length; i++)
                {
                    var d = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    var s = Vector3.Cross(d, Mathf.Abs(d.z) < 0.9f ? Vector3.forward : Vector3.right).normalized; var u = Vector3.Cross(s, d);
                    if (i > 0) y += (p[i] - p[i - 1]).magnitude / 7f;
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = k * Mathf.PI * 2 / sides; var o = s * Mathf.Cos(a) + u * Mathf.Sin(a);
                        v.Add(p[i] + o * r[i]); n.Add(o); uv.Add(new Vector2((bark + 0.01f + 0.98f * k / sides) * 0.125f, y));
                        float f = i / (float)(p.Length - 1); float open = Mathf.Clamp01((p[i] - heart).magnitude / crown);
                        c.Add(new Color(swing * f, 0.5f, p[i].y < heart.y - crown * 0.6f ? 1 : Mathf.Lerp(0.55f, 0.9f, open), 0));
                    }
                }
                for (int i = 0; i + 1 < p.Length; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        int a = row + i * (sides + 1) + k, b = a + sides + 1;
                        t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                    }
            }

            /// A twig of leaves on a card, folded down its middle so it's never quite flat. at is where it
            /// grows from, out where it points, face which way its leaves look.
            void Twig(Vector3 at, Vector3 out_, Vector3 face, float size, int cell, float swing, float fold = 0.18f, float wide = 1)
            {
                out_ = out_.normalized; var side = Vector3.Cross(out_, face).normalized; if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(out_, Vector3.right).normalized;
                face = Vector3.Cross(side, out_).normalized;
                float x0 = 0.5f + (cell % 2) * 0.25f, y0 = 1 - (cell / 2 + 1) * 0.25f; float beat = R(0, 1); int row = v.Count;
                for (int j = 0; j < 2; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        var p = at + out_ * (size * j) + side * (i * size * 0.5f * wide) - face * (Mathf.Abs(i) * size * fold + j * size * 0.12f);
                        v.Add(p);
                        var away = p - heart; away.y *= 0.8f; float open = Mathf.Clamp01(away.magnitude / crown);
                        // Leaves are lit as part of the whole round crown, with a little of their own angle.
                        n.Add((away.normalized * 1.1f + face * 0.45f + Vector3.up * 0.25f).normalized);
                        uv.Add(new Vector2(x0 + (i + 1) * 0.125f, y0 + j * 0.25f));
                        c.Add(new Color(swing * (0.35f + 0.65f * j), beat, Mathf.Lerp(0.34f, 1, open * open) * Mathf.Lerp(0.8f, 1, Mathf.Clamp01((p.y - heart.y) / crown + 0.6f)), 1));
                    }
                for (int i = 0; i < 2; i++) { int a = row + i; t.Add(a); t.Add(a + 3); t.Add(a + 1); t.Add(a + 1); t.Add(a + 3); t.Add(a + 4); }
            }

            /// A tall flat card standing on its bottom middle.
            void Card(Vector3 at, Vector3 side, float high, float wide, int cell, float light)
            {
                float x0 = 0.5f + (cell % 2) * 0.25f, y0 = 1 - (cell / 2 + 1) * 0.25f; int row = v.Count;
                for (int i = 0; i < 4; i++)
                {
                    var q = at + side * ((i % 2 - 0.5f) * wide) + Vector3.up * (i / 2 * high); v.Add(q); var away = q - new Vector3(0, q.y - 0.4f, 0);
                    n.Add(away.normalized); uv.Add(new Vector2(x0 + i % 2 * 0.25f, y0 + i / 2 * 0.25f)); c.Add(new Color(0.12f * (i / 2), 0.5f, light, 1));
                }
                t.Add(row); t.Add(row + 2); t.Add(row + 1); t.Add(row + 1); t.Add(row + 2); t.Add(row + 3);
            }

            /// A spreading tree. bare is how much of the trunk has no branches, wide the crown's reach,
            /// round how tall the crown is for its width.
            void Broad(float high, float thick, float bare, float wide, float round, int limbs, int cell)
            {
                tall = high; float y0 = high * bare; float ch = high - y0; heart = new Vector3(0, y0 + ch * 0.5f, 0); crown = Mathf.Max(wide, ch * 0.5f);
                int bark = cell == 2 ? 2 : cell == 1 ? 1 : 0;
                // The trunk wanders a little, flares at the ground and thins toward the top.
                int seg = level == 0 ? 8 : level == 1 ? 4 : 2; var p = new Vector3[seg + 1]; var r = new float[seg + 1]; float wx = R(0, 6), wz = R(0, 6), lean = R(0.1f, 0.3f);
                Vector3 Trunk(float f) => new Vector3(Mathf.Sin(wx + f * 4.2f) - Mathf.Sin(wx), 0, Mathf.Sin(wz + f * 3.6f) - Mathf.Sin(wz)) * lean * f + Vector3.up * (high * 0.9f * f);
                float Thick(float f) => thick * (Mathf.Lerp(1, 0.16f, Mathf.Pow(f, 0.8f)) + 0.75f * Mathf.Exp(-f * 32));
                for (int i = 0; i <= seg; i++) { float f = Mathf.Pow(i / (float)seg, 1.35f); p[i] = Trunk(f); r[i] = Thick(f); }
                p[0].y = -0.15f; Limb(p, r, level == 0 ? 9 : level == 1 ? 6 : 4, bark, 0.12f);
                float first = bare / 0.9f; float turn = R(0, 6);
                float size = (cell == 2 ? 0.95f : 1.15f) * (level == 0 ? 1 : level == 1 ? 1.45f : level == 2 ? 2.3f : 3.1f);
                int step = level == 0 ? 1 : level == 1 ? 2 : level == 2 ? 4 : 60; int count = 0;
                for (int i = 0; i < limbs; i++)
                {
                    float f = Mathf.Lerp(first, 0.97f, (i + 0.3f) / limbs), k = (f - first) / (1 - first);
                    turn += 2.4f + R(-0.3f, 0.3f);
                    // How far this limb reaches: the outline of the crown at its height.
                    float reach = wide * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(0.2f + k * 0.72f, 0, 1)), 0.7f) * R(0.85f, 1.08f);
                    float rise = Mathf.Lerp(0.35f, 1.5f, k) * round * (cell == 0 ? 0.8f : 1);
                    var a = Trunk(f); var d = Round(turn); var tip = a + d * reach + Vector3.up * (reach * rise); tip.y = Mathf.Min(tip.y, high * 0.96f);
                    var mid = Vector3.Lerp(a, tip, 0.5f) + new Vector3(R(-0.12f, 0.12f), -reach * 0.1f, R(-0.12f, 0.12f)); float thin = Thick(f) * 0.55f;
                    if (level < 2) Limb(new[] { a, mid, tip }, new[] { thin, thin * 0.62f, thin * 0.16f }, level == 0 ? 5 : 3, bark, 0.3f);
                    // Side shoots off the outer part, and twigs of leaves all along them.
                    int shoots = 5;
                    for (int s = 0; s < shoots; s++)
                    {
                        float g = 0.34f + 0.66f * (s + 0.5f) / shoots; var from = g < 0.5f ? Vector3.Lerp(a, mid, g * 2) : Vector3.Lerp(mid, tip, g * 2 - 1);
                        var along = (tip - a).normalized; var off = Quaternion.AngleAxis((s % 2 == 0 ? 1 : -1) * R(35, 80), Vector3.up) * along + Vector3.up * R(-0.25f, 0.55f); float len = reach * 0.34f * R(0.7f, 1.2f);
                        var end = from + off.normalized * len;
                        if (level == 0) Limb(new[] { from, end }, new[] { thin * 0.3f, 0.008f }, 3, bark, 0.45f);
                        for (int q = 0; q < 4; q++)
                        {
                            float l = q < 3 ? (q + 1) / 3f : 0.55f; var at = Vector3.Lerp(from, end, l); var o = (off.normalized + new Vector3(R(-0.9f, 0.9f), R(-0.5f, 0.7f), R(-0.9f, 0.9f))).normalized;
                            var look = ((at - heart).normalized + new Vector3(R(-0.8f, 0.8f), R(0, 0.9f), R(-0.8f, 0.8f))).normalized; float big = size * R(0.85f, 1.2f);
                            if (count++ % step == 0) Twig(at - o * big * 0.2f, o, look, big, cell, 0.75f);
                        }
                    }
                    if (level < 2) for (int q = 0; q < 2; q++) Twig(tip, (tip - mid).normalized + new Vector3(R(-0.6f, 0.6f), R(-0.1f, 0.6f), R(-0.6f, 0.6f)), ((tip - heart).normalized + Vector3.up * 0.4f + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f))).normalized, size, cell, 0.9f);
                }
                // Twigs all round the outside, so the crown closes up into lumps with only a few gaps of sky.
                float lump = R(0, 6), cy = Mathf.Lerp(y0, high, 0.53f); int shell = level == 0 ? 84 : level == 1 ? 34 : level == 2 ? 13 : 9;
                for (int i = 0; i < shell; i++)
                {
                    float h = 1 - 2 * (i + 0.5f) / shell, a = i * 2.4f + R(-0.2f, 0.2f); var d = Round(a) * Mathf.Sqrt(1 - h * h) + Vector3.up * h;
                    float bulge = 0.8f + 0.13f * Mathf.Sin(a * 3 + lump + h * 4) + 0.09f * Mathf.Sin(a * 5 - lump * 2 - h * 7);
                    float narrow = h < 0 ? 1 : 1 - h * h * 0.12f; var at = Vector3.Scale(d, new Vector3(wide * narrow, ch * 0.5f, wide * narrow)) * (bulge * R(0.78f, 1)) + Vector3.up * cy;
                    var o = d * 0.5f + new Vector3(R(-0.7f, 0.7f), R(-0.25f, 0.75f), R(-0.7f, 0.7f)); float big = size * R(0.95f, 1.3f);
                    Twig(at - o.normalized * big * 0.45f, o, d + new Vector3(R(-0.35f, 0.35f), 0.25f, R(-0.35f, 0.35f)), big, cell, 0.8f);
                }
                // The top.
                for (int q = 0; q < (level == 0 ? 7 : 3); q++) { var o = Round(q * 2.4f) * R(0.3f, 0.9f) + Vector3.up; Twig(Trunk(0.93f), o, Round(q * 2.4f + 0.6f) + Vector3.up * 0.7f, size * 1.05f, cell, 0.9f); }
            }

            /// A needle tree: rings of drooping boughs, shorter toward the tip.
            void Conifer(float high, float thick, float bare, float wide, float gap, int around, int bark)
            {
                tall = high; float y0 = high * bare; heart = new Vector3(0, y0 + (high - y0) * 0.35f, 0); crown = Mathf.Max(wide, (high - y0) * 0.5f); bool pine = kind == Kind.Pine; int cell = pine ? 3 : 4;
                int seg = level == 0 ? 6 : level == 1 ? 3 : 1; var p = new Vector3[seg + 1]; var r = new float[seg + 1]; float wx = R(0, 6);
                for (int i = 0; i <= seg; i++) { float f = i / (float)seg; p[i] = new Vector3(Mathf.Sin(wx + f * 3) - Mathf.Sin(wx), 0, 0) * 0.14f * f + Vector3.up * high * 0.97f * f; r[i] = thick * (pine || level == 0 ? 1 : 0.5f) * (Mathf.Lerp(1, 0.08f, f) + (i == 0 ? 0.4f : 0)); }
                p[0].y = -0.15f; Limb(p, r, level == 0 ? 8 : 5, bark, 0.15f);
                float up = level == 0 ? 1 : level == 1 ? 1.6f : level == 2 ? 3 : 12; int spokes = level == 0 ? around : level == 1 ? around - 1 : 4; float turn = R(0, 6);
                for (float y = y0; y < high - 0.5f; y += gap * up * Mathf.Lerp(1, 0.6f, (y - y0) / (high - y0)))
                {
                    float k = (y - y0) / (high - y0); float reach = pine ? wide * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.3f + k * 0.66f)), 0.8f) : wide * Mathf.Pow(1 - k, 0.85f) + 0.35f; turn += 0.7f;
                    for (int s = 0; s < spokes; s++)
                    {
                        float a = turn + s * Mathf.PI * 2 / spokes + R(-0.25f, 0.25f), len = reach * R(0.82f, 1.1f); var d = Round(a);
                        var o = d + Vector3.up * (pine ? Mathf.Lerp(0.1f, 1.0f, k) : Mathf.Lerp(-0.28f, 0.55f, k)) + new Vector3(0, R(-0.08f, 0.08f), 0); var at = new Vector3(0, y + R(-0.15f, 0.15f), 0);
                        if (pine && level < 2) Limb(new[] { at, at + o.normalized * len * 0.55f }, new[] { thick * 0.28f * (1 - k * 0.6f), 0.02f }, 3, bark, 0.3f);
                        float big = pine ? Mathf.Max(1.2f, len * 0.72f) * (level == 2 ? 1.5f : 1.12f) : len * 1.04f; float start = pine ? Mathf.Max(0, len - big * 0.8f) : 0.05f;
                        Twig(at + o.normalized * start, o, Vector3.up, big, cell, 0.55f, 0.13f, pine ? 1.1f : level == 0 ? 0.95f : 1.25f);
                        if (pine && level < 2) Twig(at + o.normalized * start * 0.8f, o + Vector3.up * 0.55f, Round(a + 1.57f) * 0.8f + Vector3.up * 0.5f, big * 0.85f, cell, 0.55f, 0.13f, 1.05f);
                        else if (!pine && level == 0 && k < 0.8f) Twig(at + o.normalized * start, o + Vector3.down * 0.16f, Vector3.up + Round(a + 1.57f) * (s % 2 == 0 ? 0.9f : -0.9f), big * 0.86f, cell, 0.55f, 0.1f, 0.8f);
                    }
                }
                // Upright boughs through the middle fill the gaps between the rings.
                if (!pine) for (int q = 0; q < 3; q++) { var side = Round(q * Mathf.PI / 3 + turn); Card(Vector3.up * (y0 + 0.25f), side, (high - y0) * 0.97f, wide * (level == 2 ? 2.1f : 1.5f), cell, level == 2 ? 0.8f : 0.5f); }
                else for (int q = 0; q < (level == 2 ? 14 : level == 1 ? 14 : 22); q++)
                {
                    float h = (q + 0.5f) / (level == 2 ? 14 : level == 1 ? 14 : 22), a = q * 2.4f; var d = Round(a); float out_ = wide * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.3f + h * 0.66f)), 0.8f) * R(0.35f, 0.75f), big = level == 2 ? 2.3f : level == 1 ? 1.9f : 1.6f;
                    Twig(d * out_ + Vector3.up * (Mathf.Lerp(y0, high, h) - big * 0.45f), d * 0.55f + Vector3.up * 0.7f, d + Vector3.up * 0.4f + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f)), big, cell, 0.55f, 0.15f, 1.15f);
                }
                for (int q = 0; q < 3; q++) Twig(new Vector3(0, high - 0.95f, 0), Vector3.up + Round(q * 2.1f) * 0.14f, Round(q * 2.1f + 1), 1.05f, cell, 0.6f, 0.1f, 0.62f);
            }

            void Bush()
            {
                tall = 1.2f; heart = new Vector3(0, 0.3f, 0); crown = 0.95f; int count = level == 0 ? 46 : level == 1 ? 18 : 7; float size = level == 0 ? 0.66f : level == 1 ? 0.85f : 1.15f; int cell = kind == Kind.Bloom ? 6 : 5;
                for (int i = 0; i < count; i++)
                {
                    float k = (i + 0.5f) / count, a = i * 2.4f + R(-0.3f, 0.3f), lift = Mathf.Sqrt(k); var d = Round(a) * Mathf.Sqrt(1 - lift * lift * 0.92f) + Vector3.up * lift; d.Normalize();
                    var at = Vector3.Scale(d, new Vector3(0.48f, 0.55f, 0.48f)) * R(0.6f, 1) - Vector3.up * 0.1f;
                    Twig(at, d + Vector3.up * 0.55f + new Vector3(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f)), d + new Vector3(R(-0.5f, 0.5f), 0.2f, R(-0.5f, 0.5f)), size * R(0.85f, 1.15f), cell, 0.4f);
                }
            }

            /// Tall grass and wildflowers standing in a clump.
            void Tuft()
            {
                tall = 0.8f; heart = new Vector3(0, -0.4f, 0); crown = 1.3f; int count = level == 0 ? 5 : level == 1 ? 3 : 2;
                for (int i = 0; i < count; i++) { float a = i * Mathf.PI / count + R(-0.2f, 0.2f); var side = Round(a + 1.57f); Twig(side * R(-0.18f, 0.18f) - Vector3.up * 0.03f, Vector3.up + side * R(-0.12f, 0.12f), side, 0.85f, 7, 0.9f, 0.04f, 1.15f); }
            }

            public Mesh Finish(string name) => Trees.Finish(name, v, n, uv, c, t);

            public int Triangles => t.Count / 3;
            public void Read(out List<Vector3> points, out List<Vector3> normals, out List<Vector2> coords, out List<Color> colors, out List<int> triangles) { points = v; normals = n; coords = uv; colors = c; triangles = t; }
        }
    }
}
