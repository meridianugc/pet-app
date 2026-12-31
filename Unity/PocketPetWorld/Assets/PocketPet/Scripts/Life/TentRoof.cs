using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Stretched white fabric held up by tall masts, like a row of snowy peaks: the airport
    /// terminal's roof, outside and in. Each mast pulls the cloth into a sharp cone that eases out
    /// into the valleys between. The shape is one smooth mesh, with the sewn seams drawn on it.
    public static class TentRoof
    {
        /// The masts of a tent over 'r': rows along z at the given x positions, 'n' to a row.
        public static List<Vector3> Rows(Rect r, float[] xs, int n, float peak, float endPeak)
        {
            var masts = new List<Vector3>();
            float gap = r.height / n;
            for (int i = 0; i < n; i++)
                foreach (var x in xs) masts.Add(new Vector3(x, i == 0 || i == n - 1 ? endPeak : peak, r.yMin + gap * (i + 0.5f)));
            return masts;
        }

        public static float Height(float x, float z, List<Vector3> masts, float low, float reach)
        {
            float sum = 0;
            foreach (var m in masts)
            {
                float d = Mathf.Sqrt((m.x - x) * (m.x - x) + (m.z - z) * (m.z - z));
                if (d >= reach) continue;
                float w = Mathf.Pow(1 - d / reach, 1.9f) * (m.y - low);
                sum += w * w * w;
            }
            return low + Mathf.Pow(sum, 1 / 3f);
        }

        /// The cloth, seen from above (up) or from inside the hall (!up).
        public static GameObject Cloth(Transform parent, string name, Rect r, List<Vector3> masts, float low, float reach, float step, bool up, bool lit)
        {
            int nx = Mathf.Max(2, Mathf.CeilToInt(r.width / step)), nz = Mathf.Max(2, Mathf.CeilToInt(r.height / step));
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            float top = low; foreach (var m in masts) top = Mathf.Max(top, m.y);
            float H(float x, float z) => Height(x, z, masts, low, reach);
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(r.xMin, r.xMax, i / (float)nx), z = Mathf.Lerp(r.yMin, r.yMax, j / (float)nz), y = H(x, z);
                    v.Add(new Vector3(x, y, z));
                    var nor = new Vector3(H(x - 0.4f, z) - H(x + 0.4f, z), 0.8f, H(x, z - 0.4f) - H(x, z + 0.4f)).normalized;
                    n.Add(up ? nor : -nor);
                    // Across: the seams. Up the picture: how high on the cone, which shades the cloth.
                    u.Add(new Vector2((lit ? x + z : x) / 4f, Mathf.Clamp01((y - low) / Mathf.Max(top - low, 0.1f)) * 0.96f + 0.02f));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + nx + 1;
                    if (up) { t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1); }
                    else { t.Add(a); t.Add(b + 1); t.Add(b); t.Add(a); t.Add(a + 1); t.Add(b + 1); }
                }
            var mesh = new Mesh { name = Kit.KitMesh };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds(); mesh.UploadMeshData(!MeshDiet.Off);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = lit ? Lit() : Fabric();
            mr.shadowCastingMode = up && !lit ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// The masts' steel tips poking through, with a ring where the cloth is clamped.
        public static void Tips(Kit k, Material steel, List<Vector3> masts, float rise = 2.6f)
        {
            foreach (var m in masts)
            {
                k.Cyl(steel, new Vector3(m.x, m.y - 1.1f, m.z), 1.15f, 0.5f, 14, true, 0.5f, 0.8f);
                k.Cyl(steel, new Vector3(m.x, m.y - 0.6f, m.z), 0.22f, rise, 8, true, 0.5f, 0.06f);
            }
        }

        static Material Fabric() => Look.Tex("tentcloth", () => Draw(false), 1, 0.18f);

        static Material litCloth;
        /// Cloth with light coming through it: bright by day, warm and lantern-like at night.
        static Material Lit()
        {
            if (litCloth != null) return litCloth;
            litCloth = new Material(Shapes.Glow(Color.white));
            var tex = Draw(true);
            if (litCloth.HasProperty("_BaseMap")) litCloth.SetTexture("_BaseMap", tex);
            if (litCloth.HasProperty("_MainTex")) litCloth.SetTexture("_MainTex", tex);
            return litCloth;
        }

        /// dark: 0 by day, 1 at night.
        public static void SetNight(float dark)
        {
            if (litCloth != null) Shapes.SetColor(litCloth, Color.Lerp(Shapes.Hex("#F7F8F6"), Shapes.Hex("#F2CF97"), dark));
        }

        static Texture2D Draw(bool lit)
        {
            const int W = 128, H = 256;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var px = new Color32[W * H];
            var low = Shapes.Hex(lit ? "#E3E0D6" : "#EFEEE8"); var high = Shapes.Hex(lit ? "#B9B4A6" : "#FBFBF8");
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float f = y / (float)H;
                    var c = Color.Lerp(low, high, f * f);
                    if (lit) c = Color.Lerp(c, Color.white, Mathf.Clamp01(1 - Mathf.Abs(f - 0.3f) * 2.4f) * 0.6f);
                    float k = 0.985f + Mathf.PerlinNoise(x * 0.05f, y * 0.03f) * 0.03f;
                    int seam = x % 64;
                    if (seam < 2) k *= 0.88f; else if (seam < 4) k *= 0.95f;          // sewn panels, 2 m wide
                    if (y > H - 14) k *= 0.8f;                                          // the clamp ring's shadow
                    c *= k; c.a = 1;
                    px[y * W + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }
    }
}
