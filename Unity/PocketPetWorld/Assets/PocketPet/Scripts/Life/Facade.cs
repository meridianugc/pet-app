using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Glass-and-concrete tower facades with real window rows: one mesh for many boxes, with
    /// UVs in meters so every window is 3 m wide and one floor (4 m) tall. By day the glass
    /// reflects the sky; at night random offices stay lit. Unlit, so it costs almost nothing
    /// to draw a whole skyline of them (used by the downtown towers and the view from inside).
    public static class Facade
    {
        public const float Bay = 3, Storey = 4;
        static Texture2D dayTex, nightTex;
        static readonly List<(Material m, float shade)> sides = new List<(Material, float)>();
        static Material roof;
        static float lastDark = -1;

        static Texture2D Make(bool night)
        {
            // 4 bays by 4 floors, 64 px each.
            const int N = 256, T = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            var px = new Color[N * N];
            var rng = new System.Random(night ? 77 : 11);
            var frame = night ? Shapes.Hex("#151B29") : Shapes.Hex("#C9D2DC");
            var slab = night ? Shapes.Hex("#0E121C") : Shapes.Hex("#AEB8C4");
            for (int ty = 0; ty < 4; ty++)
                for (int tx = 0; tx < 4; tx++)
                {
                    bool lit = rng.NextDouble() < 0.55;
                    var warm = Color.Lerp(Shapes.Hex("#FFE2A8"), Shapes.Hex("#CFE4FF"), (float)rng.NextDouble() * 0.6f);
                    var dim = Shapes.Hex("#253048");
                    float shade = (float)rng.NextDouble();
                    for (int y = 0; y < T; y++)
                        for (int x = 0; x < T; x++)
                        {
                            Color c;
                            bool slabRow = y < 9;
                            bool mullion = x < 3 || x > T - 4;
                            if (slabRow) c = slab;
                            else if (mullion) c = frame;
                            else if (night)
                            {
                                c = lit ? Color.Lerp(warm, warm * 0.75f, (y - 9) / (float)T) : dim;
                                if (lit && x % 21 == 0) c = frame;   // blinds and desks breaking the light up
                            }
                            else
                            {
                                // Sky reflected in the glass: lighter at the top, a diagonal glint.
                                float t = (y - 9) / (float)(T - 9);
                                c = Color.Lerp(Shapes.Hex("#4E6E92"), Shapes.Hex("#9CC0DE"), t * 0.8f + shade * 0.2f);
                                if (Mathf.Abs((x + y) % 48 - 8) < 3) c = Color.Lerp(c, Color.white, 0.35f);
                            }
                            px[(ty * T + y) * N + tx * T + x] = c;
                        }
                }
            tex.SetPixels(px);
            tex.Apply(true, true);
            return tex;
        }

        static Material Side(float shade)
        {
            foreach (var (m, s) in sides) if (Mathf.Abs(s - shade) < 0.001f) return m;
            if (dayTex == null) { dayTex = Make(false); nightTex = Make(true); }
            var mat = new Material(Shapes.Glow(Color.white));
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", dayTex);
            mat.mainTexture = dayTex;
            Shapes.SetColor(mat, new Color(shade, shade, shade));
            sides.Add((mat, shade));
            lastDark = -1;
            return mat;
        }

        static Material Roof => roof != null ? roof : roof = new Material(Shapes.Glow(Shapes.Hex("#5C6474")));

        public static bool Night { get; private set; }

        /// Day or night for every facade (0 = noon, 1 = night).
        public static void SetDark(float dark)
        {
            bool night = dark > 0.55f;
            Night = night;
            if (Mathf.Abs(dark - lastDark) < 0.02f && (lastDark > 0.55f) == night) return;
            lastDark = dark;
            foreach (var (m, s) in sides)
            {
                if (m == null) continue;
                var tex = night ? nightTex : dayTex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
                float k = night ? Mathf.Lerp(0.8f, 1f, dark) : Mathf.Lerp(1f, 0.55f, dark / 0.55f);
                Shapes.SetColor(m, new Color(s * k, s * k, s * k));
            }
            if (roof != null) Shapes.SetColor(roof, Color.Lerp(Shapes.Hex("#5C6474"), Shapes.Hex("#1A1F2B"), dark));
        }

        /// One renderer for many boxes (center at the box's middle). Front/back faces are brighter
        /// than the sides so the unlit towers still read as solid.
        public static GameObject Build(Transform parent, string name, List<(Vector3 c, Vector3 s)> boxes, Vector3 offset = default)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var zf = new List<int>(); var xf = new List<int>(); var top = new List<int>();
            void Quad(List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            const float U = Bay * 4, Vv = Storey * 4;
            foreach (var (c0, s) in boxes)
            {
                var c = c0 + offset;
                float x0 = c.x - s.x / 2, x1 = c.x + s.x / 2, y0 = c.y - s.y / 2, y1 = c.y + s.y / 2, z0 = c.z - s.z / 2, z1 = c.z + s.z / 2;
                float vb = y0 / Vv, vt = y1 / Vv;
                // South face (-z), seen from the south: left is x0.
                Quad(zf, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), new Vector2(x0 / U, vb), new Vector2(x0 / U, vt), new Vector2(x1 / U, vt), new Vector2(x1 / U, vb));
                Quad(zf, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), new Vector2(x1 / U, vb), new Vector2(x1 / U, vt), new Vector2(x0 / U, vt), new Vector2(x0 / U, vb));
                Quad(xf, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), new Vector2(z1 / U, vb), new Vector2(z1 / U, vt), new Vector2(z0 / U, vt), new Vector2(z0 / U, vb));
                Quad(xf, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), new Vector2(z0 / U, vb), new Vector2(z0 / U, vt), new Vector2(z1 / U, vt), new Vector2(z1 / U, vb));
                Quad(top, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(zf, 0); mesh.SetTriangles(xf, 1); mesh.SetTriangles(top, 2);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); MeshPack.Early(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { Side(1f), Side(0.78f), Roof };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
