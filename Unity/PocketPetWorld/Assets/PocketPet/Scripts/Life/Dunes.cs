using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sandline Dunes, out past Loop 1 on the west side: rolling sand ridges with gentle
    /// faces and steep backs (crest one fast and you fly), whip flags, rocks and scrub.
    /// The ground height lives here so cars, people and the camera all agree on it.
    public static class Dunes
    {
        /// The sand (x -480..-235, z -340..-60). Everything outside is flat town ground.
        public static readonly Rect Area = new Rect(-480, -340, 245, 280);
        public const float RoadZ = -200;
        public static readonly Vector3 Rentals = new Vector3(-214, 0, -186);   // Sandline Rentals, by the lot

        public static bool OnSand(Vector3 p) => Area.Contains(new Vector2(p.x, p.z));

        public static float H(float x, float z)
        {
            if (x <= Area.xMin || x >= Area.xMax || z <= Area.yMin || z >= Area.yMax) return 0;
            float edge = Mathf.Min(Mathf.Min(x - Area.xMin, Area.xMax - x), Mathf.Min(z - Area.yMin, Area.yMax - z));
            float fall = Mathf.SmoothStep(0, 1, Mathf.Clamp01((edge - 3) / 32f));
            // A flat sandy staging strip where Dune Road runs in.
            float lane = Mathf.Abs(z - RoadZ);
            if (x > Area.xMax - 60) fall *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((lane - 6) / 14f));
            // Long ridges running across the wind, wobbling along their length.
            float u = x * 0.8f + z * 0.6f, w = -x * 0.6f + z * 0.8f;
            float big = Ridge(u / 36f + 0.35f * Mathf.Sin(w / 41f)) * (4.6f + 2.0f * Mathf.Sin(w / 57f + 1.3f));
            float small = Ridge(u / 15f + 0.6f * Mathf.Sin(w / 23f + 2f)) * 0.9f;
            float swell = (Mathf.Sin(x / 47f) * Mathf.Cos(z / 39f) + 1) * 1.1f;
            return 0.03f + fall * (big + small + swell);
        }

        /// One dune profile: a long gentle climb, then a short steep drop off the crest.
        static float Ridge(float t)
        {
            float f = t - Mathf.Floor(t);
            return f < 0.78f ? Mathf.SmoothStep(0, 1, f / 0.78f) : Mathf.SmoothStep(1, 0, (f - 0.78f) / 0.22f);
        }

        public static Material Sand()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var rng = new System.Random(5);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // Wind ripples plus grain.
                    float ripple = Mathf.Sin((x + Mathf.Sin(y * 0.09f) * 6) * 0.42f) * 0.035f;
                    float n = 0.93f + ripple + (float)rng.NextDouble() * 0.05f + Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.05f;
                    tex.SetPixel(x, y, new Color(n * 0.9f, n * 0.76f, n * 0.56f, 1));
                }
            tex.Apply(true);
            var m = Shapes.Mat(Shapes.Hex("#FFF4E6"), 0.05f);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTextureScale = Vector2.one;
            return m;
        }

        /// The sand surface as one mesh, in chunks so each stays small.
        public static void BuildGround(Transform parent)
        {
            var mat = Sand();
            const float step = 2f;
            const float chunk = 70f;
            for (float cx = Area.xMin; cx < Area.xMax - 0.1f; cx += chunk)
                for (float cz = Area.yMin; cz < Area.yMax - 0.1f; cz += chunk)
                {
                    float x1 = Mathf.Min(cx + chunk, Area.xMax), z1 = Mathf.Min(cz + chunk, Area.yMax);
                    int nx = Mathf.CeilToInt((x1 - cx) / step) + 1, nz = Mathf.CeilToInt((z1 - cz) / step) + 1;
                    var verts = new Vector3[nx * nz];
                    var uv = new Vector2[nx * nz];
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            float x = Mathf.Min(cx + i * step, x1), z = Mathf.Min(cz + j * step, z1);
                            verts[i * nz + j] = new Vector3(x, H(x, z) + 0.015f, z);
                            uv[i * nz + j] = new Vector2(x, z) / 6f;
                        }
                    var tris = new List<int>();
                    for (int i = 0; i + 1 < nx; i++)
                        for (int j = 0; j + 1 < nz; j++)
                        {
                            int a = i * nz + j, b = a + 1, c = a + nz, d = c + 1;
                            tris.Add(a); tris.Add(b); tris.Add(c);
                            tris.Add(b); tris.Add(d); tris.Add(c);
                        }
                    var mesh = new Mesh { name = "Dunes" };
                    mesh.vertices = verts; mesh.uv = uv; mesh.SetTriangles(tris, 0);
                    mesh.RecalculateNormals(); mesh.RecalculateBounds();
                    var go = new GameObject("Sand");
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
        }
    }

    /// Keeps a walker's model on top of the sand. The walker itself stays at y 0, so
    /// paths and arrival checks work exactly as in town; only the visible body rises.
    public class SandFeet : MonoBehaviour
    {
        public Dog Pet;
        bool lifted;

        void LateUpdate()
        {
            var p = transform.position;
            bool on = Dunes.OnSand(p) && (Pet == null || !Pet.Riding) && p.y < 0.05f;
            if (!on && !lifted) return;
            float h = on ? Dunes.H(p.x, p.z) : 0;
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                var l = c.localPosition; l.y = h; c.localPosition = l;
            }
            lifted = on;
        }
    }
}
