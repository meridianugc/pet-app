using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Doesn't draw what buildings hide. Standing in a street you see two walls and a strip of what's
    /// beyond; this works out how high the roofs around you reach in every direction and switches off
    /// whole blocks that stay below that line. Things close by are always drawn, so their shadows are too.
    public class Horizon
    {
        const int Turns = 720;
        const float Near = 55, Slack = 5;      // slack: how far you may move before the next look
        struct Item { public Bounds B; public Renderer[] R; public bool Hidden; }
        struct Wall { public Rect Foot; public float Top, Far; }
        readonly List<Item> items = new List<Item>();
        readonly List<Wall> walls = new List<Wall>();
        readonly float[] rise = new float[Turns];
        readonly List<(float d, int i)> near = new List<(float, int)>(), order = new List<(float, int)>();
        Vector3 last = new Vector3(1e6f, 0, 0);
        public int Hidden { get; private set; }
        public int Count => items.Count;

        /// Everything drawn under go, switched as one piece.
        public void Add(GameObject go)
        {
            var r = go.GetComponentsInChildren<MeshRenderer>(true);
            bool any = false; Bounds b = default;
            foreach (var x in r)
            {
                // Measured from the mesh: something switched off doesn't know its place in the world yet.
                var f = x.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                var m = f.sharedMesh.bounds; var t = x.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = t.MultiplyPoint3x4(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (any) items.Add(new Item { B = b, R = r });
        }

        static readonly System.Comparison<(float d, int i)> ByDistance = (a, b) => a.d.CompareTo(b.d);

        public void Walls(List<(Rect foot, float top)> roofs)
        {
            walls.Clear();
            // Parking garages are left out: you can see through their open levels.
            foreach (var (foot, top) in roofs) if (top > 8 && foot.width > 5 && foot.height > 5 && !ParkingGarage.InKeep(new Vector3(foot.center.x, 0, foot.center.y), 0)) walls.Add(new Wall { Foot = foot, Top = top });
        }

        static float Gap(Rect r, float x, float z)
        {
            float dx = Mathf.Max(r.xMin - x, x - r.xMax, 0), dz = Mathf.Max(r.yMin - z, z - r.yMax, 0);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// The directions a footprint covers: middle and half width, in turns of the ring.
        static void Span(Rect r, float x, float z, out float mid, out float half)
        {
            mid = Mathf.Atan2(r.center.x - x, r.center.y - z); half = 0;
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.Atan2((i & 1) == 0 ? r.xMin - x : r.xMax - x, (i & 2) == 0 ? r.yMin - z : r.yMax - z) - mid;
                if (a > Mathf.PI) a -= 2 * Mathf.PI; else if (a < -Mathf.PI) a += 2 * Mathf.PI;
                half = Mathf.Max(half, Mathf.Abs(a));
            }
        }

        /// Up in a plane nothing hides behind the block in front, and the long view (ShapeShelfFar) does the sorting out.
        public static bool Off;

        public void Look(Vector3 eye, bool force = false)
        {
            if (Off)
            {
                if (Hidden > 0) for (int i = 0; i < items.Count; i++) { var it = items[i]; if (!it.Hidden) continue; it.Hidden = false; items[i] = it; foreach (var r in it.R) if (r != null) r.forceRenderingOff = false; }
                Hidden = 0; last = new Vector3(1e6f, 0, 0); return;
            }
            if (!force && (eye - last).sqrMagnitude < 1.5f * 1.5f) return;
            last = eye;
            for (int i = 0; i < Turns; i++) rise[i] = -10;
            near.Clear(); order.Clear();
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                float cx = Mathf.Max(Mathf.Abs(w.Foot.xMin - eye.x), Mathf.Abs(w.Foot.xMax - eye.x)), cz = Mathf.Max(Mathf.Abs(w.Foot.yMin - eye.z), Mathf.Abs(w.Foot.yMax - eye.z));
                float far = Mathf.Sqrt(cx * cx + cz * cz);
                if (far > 420 || w.Top < eye.y + 1 || Gap(w.Foot, eye.x, eye.z) < 1) continue;
                near.Add((far, i));
            }
            for (int i = 0; i < items.Count; i++)
            {
                var b = items[i].B;
                order.Add((Gap(new Rect(b.min.x, b.min.z, b.size.x, b.size.z), eye.x, eye.z), i));
            }
            near.Sort(ByDistance); order.Sort(ByDistance);
            int next = 0; Hidden = 0;
            foreach (var (d, i) in order)
            {
                // Raise the line with every building that stands wholly in front of this one.
                while (next < near.Count && near[next].d <= d) Raise(walls[near[next++].i], eye);
                var it = items[i]; bool hide = false;
                if (d > Near && eye.y < 60)
                {
                    float up = (it.B.max.y - eye.y + 1) / Mathf.Max(d - Slack, 1); hide = true;
                    Span(new Rect(it.B.min.x, it.B.min.z, it.B.size.x, it.B.size.z), eye.x, eye.z, out float mid, out float half);
                    half += Slack / d;
                    int a = Mathf.FloorToInt((mid - half) / (2 * Mathf.PI) * Turns), z = Mathf.CeilToInt((mid + half) / (2 * Mathf.PI) * Turns);
                    for (int t = a; t <= z; t++) if (rise[(t % Turns + Turns) % Turns] < up) { hide = false; break; }
                }
                if (hide) Hidden++;
                if (hide == it.Hidden) continue;
                it.Hidden = hide; items[i] = it;
                foreach (var r in it.R) if (r != null) r.forceRenderingOff = hide;
            }
        }

        void Raise(Wall w, Vector3 eye)
        {
            // The far edge of the roof sets the line, and the ends are drawn in a little, to be safe.
            float cx = Mathf.Max(Mathf.Abs(w.Foot.xMin - eye.x), Mathf.Abs(w.Foot.xMax - eye.x)), cz = Mathf.Max(Mathf.Abs(w.Foot.yMin - eye.z), Mathf.Abs(w.Foot.yMax - eye.z));
            float far = Mathf.Sqrt(cx * cx + cz * cz), up = (w.Top - eye.y - 0.5f) / (far + Slack);
            Span(w.Foot, eye.x, eye.z, out float mid, out float half);
            half -= Slack * 0.5f / Mathf.Max(Gap(w.Foot, eye.x, eye.z), 2);
            if (half <= 0) return;
            int a = Mathf.CeilToInt((mid - half) / (2 * Mathf.PI) * Turns), z = Mathf.FloorToInt((mid + half) / (2 * Mathf.PI) * Turns);
            for (int t = a; t <= z; t++) { int q = (t % Turns + Turns) % Turns; if (rise[q] < up) rise[q] = up; }
        }
    }

    /// Shadows of far buildings, worked out ahead. The live shadows stop 130 m out; past that, towers
    /// look up here how high the shade of the ones around them reaches. It's a small map of the city
    /// round you, redone a few rows a frame as the sun moves.
    public class FarShade
    {
        const int N = 256; const float Cell = 4;
        readonly float[] tall = new float[N * N];
        readonly ushort[] shade = new ushort[N * N];
        Texture2D map;
        Vector2 at = new Vector2(1e6f, 0);
        int row;
        Vector3 sun;

        public void Tick(Vector3 eye, List<(Rect foot, float top)> roofs)
        {
            if (map == null)
            {
                map = new Texture2D(N, N, TextureFormat.RHalf, false, true) { name = "Far shade", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                Shader.SetGlobalTexture("_CityShade", map);
            }
            var want = new Vector2(Mathf.Round(eye.x / 128) * 128 - N * Cell / 2, Mathf.Round(eye.z / 128) * 128 - N * Cell / 2);
            bool moved = (want - at).sqrMagnitude > 160 * 160;
            if (moved) { at = want; Heights(roofs); }
            if (row == 0 || moved) { row = 0; sun = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up; }
            int to = moved ? N : row + 8;
            float flat = Mathf.Max(new Vector2(sun.x, sun.z).magnitude, 0.001f), fall = Mathf.Max(sun.y, 0.03f) / flat * Cell, dx = sun.x / flat, dz = sun.z / flat;
            int steps = Mathf.Min(46, Mathf.CeilToInt(130 / fall));
            for (; row < to; row++)
                for (int x = 0; x < N; x++)
                {
                    float best = 0, px = x, pz = row, drop = 0;
                    for (int s = 0; s < steps; s++)
                    {
                        px += dx; pz += dz; drop += fall;
                        int ix = (int)(px + 0.5f), iz = (int)(pz + 0.5f);
                        if (ix < 0 || iz < 0 || ix >= N || iz >= N) break;
                        float h = tall[iz * N + ix] - drop; if (h > best) best = h;
                    }
                    shade[row * N + x] = Mathf.FloatToHalf(best);
                }
            if (row < N) return;
            row = 0;
            map.SetPixelData(shade, 0); map.Apply(false);
            Shader.SetGlobalVector("_CityShadeAt", new Vector4(at.x, at.y, 1 / (N * Cell), 1));
        }

        void Heights(List<(Rect foot, float top)> roofs)
        {
            System.Array.Clear(tall, 0, tall.Length);
            foreach (var (foot, top) in roofs)
            {
                int x0 = Mathf.Max(0, Mathf.RoundToInt((foot.xMin - at.x) / Cell)), x1 = Mathf.Min(N, Mathf.RoundToInt((foot.xMax - at.x) / Cell));
                int z0 = Mathf.Max(0, Mathf.RoundToInt((foot.yMin - at.y) / Cell)), z1 = Mathf.Min(N, Mathf.RoundToInt((foot.yMax - at.y) / Cell));
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) if (tall[z * N + x] < top) tall[z * N + x] = top;
            }
        }
    }
}
