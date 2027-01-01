using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Surfaces with real detail: plank floors with grain, tiles with grout, soft carpet,
    /// painted walls, lawn, asphalt and concrete. The baked surfaces (Surf) are used when they're
    /// there; the versions drawn in code are the fallback.
    public static class Look
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material Textured(string key, Texture2D tex, Vector2 tiling, float smooth, Color tint)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Shapes.Mat(Color.white, smooth));
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
            Shapes.SetColor(m, tint);
            cache[key] = m;
            return m;
        }

        static float Noise(float x, float y) => Mathf.PerlinNoise(x, y);

        /// A lit material from a texture drawn in code (kept by key, so each is made once).
        public static Material Tex(string key, System.Func<Texture2D> draw, float tiles = 1, float smooth = 0.15f, Color? tint = null)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            return Textured(key, draw(), Vector2.one * tiles, smooth, tint ?? Color.white);
        }

        public static bool Has(string key) => cache.ContainsKey(key);

        public static Material Wood(string hex, float tiles = 1)
        {
            var real = Surf.Ready ? Surf.Get("planks", Shapes.Hex(hex), tiles) : null;
            if (real != null) return real;
            // Look in the cache first: drawing the planks before checking made a new 256 px
            // texture on every call and leaked it (1.5 GB over the Laguna island's rooftop decks).
            string key = "wood" + hex + tiles;
            if (cache.TryGetValue(key, out var found)) return found;
            return Textured(key, WoodTex(Shapes.Hex(hex)), Vector2.one * tiles, 0.45f, Color.white);
        }

        static Texture2D WoodTex(Color baseColor)
        {
            const int S = 256;
            var tex = New(S);
            var rng = new System.Random(7);
            int planks = 8; // 8 planks across 2 m
            float[] shade = new float[planks * 3];
            for (int i = 0; i < shade.Length; i++) shade[i] = 0.88f + (float)rng.NextDouble() * 0.22f;
            for (int y = 0; y < S; y++)
            {
                int plank = y * planks / S;
                float inPlank = (y * planks % S) / (float)S;
                for (int x = 0; x < S; x++)
                {
                    // Each plank row has a staggered end joint.
                    float offset = (plank % 3) * 0.33f;
                    float u = (x / (float)S + offset) % 1f;
                    int seg = u < 0.5f ? 0 : 1;
                    float s = shade[(plank * 2 + seg) % shade.Length];
                    float grain = Noise(x * 0.02f + plank * 13, y * 0.6f) * 0.5f + Noise(x * 0.12f, y * 1.4f + plank) * 0.25f;
                    float k = s * (0.86f + grain * 0.22f);
                    bool gap = inPlank < 0.035f || Mathf.Abs(u - 0.5f) < 0.004f;
                    if (gap) k *= 0.55f;
                    tex.SetPixel(x, y, new Color(baseColor.r * k, baseColor.g * k, baseColor.b * k, 1));
                }
            }
            tex.Apply(true, true);
            return tex;
        }

        public static Material Tile(string hex, string grout, float tiles)
        {
            // Eight tiles to a baked repeat against two in the drawn one, so tiles keep their size.
            var real = Surf.Ready ? Surf.Get("tile", Shapes.Hex(hex), tiles * 0.25f * 1.2f / 2f) : null;
            if (real != null) return real;
            string key = "tile" + hex + grout + tiles;
            if (cache.TryGetValue(key, out var found)) return found;
            const int S = 128;
            var tex = New(S);
            var c = Shapes.Hex(hex);
            var g = Shapes.Hex(grout);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool line = x % 64 < 3 || y % 64 < 3;
                    float n = 0.95f + Noise(x * 0.08f, y * 0.08f) * 0.08f;
                    tex.SetPixel(x, y, line ? g : new Color(c.r * n, c.g * n, c.b * n, 1));
                }
            tex.Apply(true, true);
            return Textured(key, tex, Vector2.one * tiles, 0.75f, Color.white);
        }

        public static Material Carpet(string hex)
        {
            var real = Surf.Ready ? Surf.Get("carpet", Shapes.Hex(hex)) : null;
            if (real != null) return real;
            string key = "carpet" + hex;
            if (cache.TryGetValue(key, out var found)) return found;
            const int S = 128;
            var tex = New(S);
            var c = Shapes.Hex(hex);
            var rng = new System.Random(3);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = 0.9f + Noise(x * 0.3f, y * 0.3f) * 0.12f + (float)rng.NextDouble() * 0.05f;
                    tex.SetPixel(x, y, new Color(c.r * n, c.g * n, c.b * n, 1));
                }
            tex.Apply(true, true);
            return Textured(key, tex, Vector2.one * 2, 0.02f, Color.white);
        }

        public static Material Paint(string hex) => (Surf.Ready ? Surf.Get("plaster", Shapes.Hex(hex)) : null) ?? Shapes.Mat(Shapes.Hex(hex), 0.12f);

        public static Material Lawn(float tiles)
        {
            var real = Surf.Ready ? Surf.Get("grass", Shapes.Hex("#6B8842"), 1, true) : null;
            if (real != null) return real;
            var tex = Resources.Load<Texture2D>("PocketPet/Tex/Lawn");
            if (tex == null) return Shapes.Mat(Shapes.Hex("#86C060"), 0.1f);
            return Textured("lawn" + tiles, tex, Vector2.one * tiles, 0.08f, Shapes.Hex("#D8F0C0"));
        }

        public static Material Dirt(float tiles)
        {
            var real = Surf.Ready ? Surf.Get("dirt", (Color?)null, 1, true) : null;
            if (real != null) return real;
            var tex = Resources.Load<Texture2D>("PocketPet/Tex/Dirt");
            if (tex == null) return Shapes.Mat(Shapes.Hex("#B49C80"), 0.1f);
            return Textured("dirt" + tiles, tex, Vector2.one * tiles, 0.1f, Color.white);
        }

        public static Material Asphalt()
        {
            var real = Surf.Ready ? Surf.Get("asphalt", Shapes.Hex("#56565A"), 1, true) : null;
            if (real != null) return real;
            string key = "asphalt";
            if (cache.TryGetValue(key, out var found)) return found;
            const int S = 128;
            var tex = New(S);
            var rng = new System.Random(11);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = 0.32f + Noise(x * 0.2f, y * 0.2f) * 0.05f + (float)rng.NextDouble() * 0.06f;
                    tex.SetPixel(x, y, new Color(n, n, n * 1.05f, 1));
                }
            tex.Apply(true, true);
            return Textured(key, tex, Vector2.one * 6, 0.25f, Color.white);
        }

        public static Material Concrete(float tiles)
        {
            var real = Surf.Ready ? Surf.Get("paving", (Color?)null, 1, true) : null;
            if (real != null) return real;
            string key = "concrete" + tiles;
            if (cache.TryGetValue(key, out var found)) return found;
            const int S = 128;
            var tex = New(S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool joint = x % 128 < 2 || y % 128 < 2;
                    float n = 0.8f + Noise(x * 0.1f, y * 0.1f) * 0.08f;
                    if (joint) n *= 0.75f;
                    tex.SetPixel(x, y, new Color(n, n * 0.98f, n * 0.95f, 1));
                }
            tex.Apply(true, true);
            return Textured(key, tex, Vector2.one * tiles, 0.2f, Color.white);
        }

        static Texture2D New(int size) => new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };

        /// Ground with a rectangular hole cut out of it (four strips around the hole).
        public static GameObject GroundHole(Transform parent, Rect area, Rect hole, float y, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Ground(go.transform, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, hole.yMin), y, m, name);
            Ground(go.transform, Rect.MinMaxRect(area.xMin, hole.yMax, area.xMax, area.yMax), y, m, name);
            Ground(go.transform, Rect.MinMaxRect(area.xMin, hole.yMin, hole.xMin, hole.yMax), y, m, name);
            Ground(go.transform, Rect.MinMaxRect(hole.xMax, hole.yMin, area.xMax, hole.yMax), y, m, name);
            return go;
        }

        /// A flat quad lying on the ground, with UVs in meters so textures tile evenly.
        public static GameObject Ground(Transform parent, Rect area, float y, Material m, string name)
        {
            // A ramp down to a garage is a hole in every sheet laid over it.
            if (Basement.All.Count > 0 && y > -0.2f && y < 0.2f && parent != null && parent.rotation == Quaternion.identity && Mathf.Abs(parent.position.y) < 0.2f)
            {
                var off = new Vector2(parent.position.x, parent.position.z); var left = new List<Rect> { area };
                foreach (var b in Basement.All) { var cut = b.Cut; cut.position -= off; if (cut.Overlaps(area)) left = Basement.Without(left, cut); }
                if (left.Count != 1 || left[0] != area) { var all = new GameObject(name); all.transform.SetParent(parent, false); foreach (var r in left) if (r.width > 0.005f && r.height > 0.005f) Sheet(all.transform, r, y, m, name); return all; }
            }
            long had = Launch.Held; var sheet = Sheet(parent, area, y, m, name); Launch.Grew("sheet", had); return sheet;
        }

        static readonly Vector3[] sheetAt = new Vector3[4], sheetUp = { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        static readonly Vector2[] sheetUv = new Vector2[4]; static readonly int[] sheetCorners = { 0, 1, 2, 0, 2, 3 };

        static GameObject Sheet(Transform parent, Rect area, float y, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh();
            sheetAt[0] = new Vector3(area.xMin, y, area.yMin); sheetAt[1] = new Vector3(area.xMin, y, area.yMax); sheetAt[2] = new Vector3(area.xMax, y, area.yMax); sheetAt[3] = new Vector3(area.xMax, y, area.yMin);
            mesh.vertices = sheetAt; for (int i = 0; i < 4; i++) sheetUv[i] = new Vector2(sheetAt[i].x, sheetAt[i].z) / 2;
            mesh.uv = sheetUv;
            mesh.triangles = sheetCorners;
            mesh.normals = sheetUp;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); MeshPack.Early(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
    }
}
