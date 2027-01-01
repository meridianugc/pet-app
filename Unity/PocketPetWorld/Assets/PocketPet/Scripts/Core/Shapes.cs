using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Small helpers to build soft, toy-like objects from simple shapes and to
    /// make materials from the template materials the build script saves in Resources.
    public static class Shapes
    {
        static Material litTemplate;
        static Material glowTemplate;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Material LitTemplate
        {
            get
            {
                if (litTemplate == null) litTemplate = Resources.Load<Material>("PocketPet/Lit");
                if (litTemplate == null) litTemplate = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                return litTemplate;
            }
        }

        static Material GlowTemplate
        {
            get
            {
                if (glowTemplate == null) glowTemplate = Resources.Load<Material>("PocketPet/Glow");
                if (glowTemplate == null) glowTemplate = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
                return glowTemplate;
            }
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var color);
            return color;
        }

        /// A soft plastic or fabric look. Smoothness 0 is matte felt, 0.8 is glossy candy.
        public static Material Mat(Color color, float smoothness = 0.35f)
        {
            string key = "L" + ColorUtility.ToHtmlStringRGBA(color) + smoothness.ToString("0.00");
            if (cache.TryGetValue(key, out var found)) return found;
            var material = new Material(LitTemplate);
            SetColor(material, color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            cache[key] = material;
            plain[material] = (color, smoothness);
            return material;
        }

        static readonly Dictionary<Material, (Color color, float smooth)> plain = new Dictionary<Material, (Color, float)>();

        /// True for an untouched material from Mat (just a color and a shine).
        public static bool IsPlain(Material m, out Color color, out float smooth)
        {
            bool yes = plain.TryGetValue(m, out var v) && (!m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null);
            color = v.color; smooth = v.smooth;
            return yes;
        }

        /// Ignores lighting, for glowing things like stars, the night light and highlights.
        public static Material Glow(Color color)
        {
            string key = "G" + ColorUtility.ToHtmlStringRGBA(color);
            if (cache.TryGetValue(key, out var found)) return found;
            var material = new Material(GlowTemplate);
            SetColor(material, color);
            cache[key] = material;
            glows[material] = color;
            return material;
        }

        static readonly Dictionary<Material, Color> glows = new Dictionary<Material, Color>();
        public static bool IsGlow(Material m, out Color color) => glows.TryGetValue(m, out color);

        public static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, string name = null, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            go.name = name ?? type.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        public static GameObject Ball(Transform parent, Vector3 position, float size, Material material, string name = null, bool collider = false)
            => Make(PrimitiveType.Sphere, parent, position, Vector3.one * size, material, name, collider);

        public static GameObject Box(Transform parent, Vector3 position, Vector3 size, Material material, string name = null, bool collider = false)
            => RoundedBox(parent, position, size, material, name, collider);

        /// A box with its edges just eased, the way real furniture, curbs and trim are.
        public static GameObject RoundedBox(Transform parent, Vector3 position, Vector3 size, Material material, string name = null, bool collider = false, float radius = -1)
        {
            if (radius < 0) radius = Mathf.Min(Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.18f, 0.03f);
            long had = Launch.Held; var go = new GameObject(name ?? "Box");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position; Launch.Grew("box object", had); had = Launch.Held;
            go.AddComponent<MeshFilter>().sharedMesh = RoundedBoxMesh(size, radius); Launch.Grew("box shape", had); had = Launch.Held;
            go.AddComponent<MeshRenderer>().sharedMaterial = Surf.OnBox(material); Launch.Grew("box surface", had);
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        public static GameObject Pill(Transform parent, Vector3 position, Vector3 scale, Material material, string name = null)
            => Make(PrimitiveType.Capsule, parent, position, scale, material, name);

        public static GameObject Cylinder(Transform parent, Vector3 position, Vector3 scale, Material material, string name = null)
            => Make(PrimitiveType.Cylinder, parent, position, scale, material, name);

        static readonly Dictionary<BoxKey, Mesh> meshCache = new Dictionary<BoxKey, Mesh>();

        /// A box's size in millimeters. Numbers, not text: 29,000 boxes a launch each wrote their key out in letters.
        readonly struct BoxKey : System.IEquatable<BoxKey>
        {
            readonly int x, y, z, r; public readonly bool Bottom, Keep;
            public BoxKey(Vector3 s, float radius, bool bottom, bool keep) { x = Mathf.RoundToInt(s.x * 1000); y = Mathf.RoundToInt(s.y * 1000); z = Mathf.RoundToInt(s.z * 1000); r = Mathf.RoundToInt(radius * 1000); Bottom = bottom; Keep = keep; }
            public bool Equals(BoxKey o) => x == o.x && y == o.y && z == o.z && r == o.r && Bottom == o.Bottom && Keep == o.Keep;
            public override bool Equals(object o) => o is BoxKey k && Equals(k);
            public override int GetHashCode() { unchecked { return ((((x * 397) ^ y) * 397 ^ z) * 397 ^ r) * 4 + (Bottom ? 1 : 0) + (Keep ? 2 : 0); } }
        }

        /// The lists a box is worked out in, used again for the next one: the engine takes its own copy of them.
        /// Making new ones for each box had the phone stop to clean script memory a hundred times while the roads went up.
        class BoxRoom { public Vector3[] At, Facing; public Vector4[] Along; public Vector2[] Picture; public int[] Corners; }
        static readonly BoxRoom[] boxRooms = new BoxRoom[24];
        static readonly float[] rimStrip = { 1f }, rimWide = { 1f, 0.66f, 0.41f, 0.2f, 0f }, rimMid = { 1f, 0.41f, 0f }, rimSmall = { 1f, 0f };

        /// Builds a box with rounded edges: flat faces with a tight curve only at the rim, so light
        /// catches the edge and the face stays flat. Texture coordinates run at half a repeat per
        /// meter with u along the ground, except on thin posts and legs, where u runs up them.
        /// A stripe or strip no thicker than a centimeter gets square edges: its curve would be 2 mm wide,
        /// and nine times the points.
        public static Mesh RoundedBoxMesh(Vector3 size, float radius, bool bottom = true, bool keep = false)
        {
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));     // a side under zero grew a slab metres high
            var key = new BoxKey(size, radius, bottom, keep);
            if (meshCache.TryGetValue(key, out var cached) && cached != null && !ShapeShelf.Shelved(cached)) return cached;
            var asked = (size, radius);
            bool strip = radius <= 0.0025f && Mathf.Min(size.x, Mathf.Min(size.y, size.z)) <= 0.0121f;
            if (strip) radius = 0;
            Vector3 half = size * 0.5f;
            radius = Mathf.Clamp(radius, 0, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.99f);
            Vector3 inner = half - Vector3.one * radius;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            // Where the grid lines sit across a rim, from the outer edge in: more of them on bigger curves.
            float[] rim = strip ? rimStrip : radius > 0.06f ? rimWide : longest > 0.25f ? rimMid : rimSmall;
            int n = rim.Length * 2, faces = bottom ? 6 : 5;
            ref var room = ref boxRooms[n * 2 + (bottom ? 1 : 0)];
            bool first = room == null; int points = faces * n * n;
            if (first) room = new BoxRoom { At = new Vector3[points], Facing = new Vector3[points], Along = new Vector4[points], Picture = new Vector2[points], Corners = new int[faces * (n - 1) * (n - 1) * 6] };
            var vertices = room.At; var normals = room.Facing; var tangents = room.Along; var uvs = room.Picture; var triangles = room.Corners;
            int vi = 0, ti = 0;
            for (int f = 0; f < 6; f++)
            {
                if (f == 3 && !bottom) continue;
                Vector3 face = f == 0 ? Vector3.right : f == 1 ? Vector3.left : f == 2 ? Vector3.up : f == 3 ? Vector3.down : f == 4 ? Vector3.forward : Vector3.back;
                bool flat = f == 2 || f == 3;
                // a runs to the right seen from outside, b up.
                Vector3 b = flat ? Vector3.forward : Vector3.up;
                Vector3 a = Vector3.Cross(face, b);
                float ha = Mathf.Abs(Vector3.Dot(half, a)), hb = Mathf.Abs(Vector3.Dot(half, b)), hf = Mathf.Abs(Vector3.Dot(half, face));
                bool turn = flat ? hb > ha * 1.5f : hb > ha * 4 && ha < 0.18f;
                int start = vi;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float x = Stop(rim, i, ha - radius, radius), y = Stop(rim, j, hb - radius, radius);
                        Vector3 point = face * hf + a * x + b * y;
                        var clamped = new Vector3(Mathf.Clamp(point.x, -inner.x, inner.x), Mathf.Clamp(point.y, -inner.y, inner.y), Mathf.Clamp(point.z, -inner.z, inner.z));
                        Vector3 normal = point - clamped;
                        normal = normal.sqrMagnitude < 1e-10f ? face : normal.normalized;
                        vertices[vi] = clamped + normal * radius;
                        normals[vi] = normal;
                        uvs[vi] = turn ? new Vector2(y, -x) * 0.5f : new Vector2(x, y) * 0.5f;
                        Vector3 along = turn ? b : a;
                        along = (along - normal * Vector3.Dot(along, normal)).normalized;
                        tangents[vi] = new Vector4(along.x, along.y, along.z, -1);
                        vi++;
                    }
                if (first) for (int j = 0; j < n - 1; j++)      // the same corners for every box of this kind
                    for (int i = 0; i < n - 1; i++)
                    {
                        int p = start + j * n + i;
                        triangles[ti++] = p; triangles[ti++] = p + n; triangles[ti++] = p + n + 1;
                        triangles[ti++] = p; triangles[ti++] = p + n + 1; triangles[ti++] = p + 1;
                    }
            }
            var mesh = new Mesh { name = "RoundedBox", vertices = vertices, normals = normals, tangents = tangents, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            meshCache[key] = mesh;
            if (bottom) { boxOf[mesh] = asked; if (!keep) MeshPack.Early(mesh); }
            return mesh;
        }
        static readonly Dictionary<Mesh, (Vector3 size, float radius)> boxOf = new Dictionary<Mesh, (Vector3, float)>();

        /// The same box without its underside, for one that lies on the ground for good.
        public static Mesh Bottomless(Mesh box) => boxOf.TryGetValue(box, out var b) ? RoundedBoxMesh(b.size, b.radius, false) : box;

        /// A box whose corner points can be read, for joining it with others: boxes in the world only have their graphics copy.
        public static bool IsBox(Mesh box) => boxOf.ContainsKey(box);
        public static Mesh Readable(Mesh box) => !box.isReadable && boxOf.TryGetValue(box, out var b) ? RoundedBoxMesh(b.size, b.radius, true, true) : box;

        /// Once the streets are joined, their loose boxes are done with.
        public static void DropLoose()
        {
            var gone = new List<BoxKey>();
            foreach (var kv in meshCache) if (!kv.Key.Bottom || kv.Key.Keep) gone.Add(kv.Key);
            foreach (var k in gone) { if (meshCache[k] != null) { boxOf.Remove(meshCache[k]); Object.DestroyImmediate(meshCache[k]); } meshCache.Remove(k); }
        }

        static float Stop(float[] rim, int i, float inner, float radius)
            => i < rim.Length ? -(inner + rim[i] * radius) : inner + rim[rim.Length * 2 - 1 - i] * radius;
    }
}
