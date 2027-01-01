using System.Collections.Generic;
using System.Threading.Tasks;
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
        struct Item { public Bounds B; public Renderer[] R; public byte Hidden; public UnityEngine.Rendering.ShadowCastingMode[] Casts; public object Of; }
        struct Wall { public Rect Foot; public float Top, Far; }
        readonly List<Item> items = new List<Item>();
        readonly List<Wall> walls = new List<Wall>();
        readonly float[] rise = new float[Turns];
        readonly List<(float d, int i)> near = new List<(float, int)>(), order = new List<(float, int)>();
        Vector3 last = new Vector3(1e6f, 0, 0);
        public int Hidden { get; private set; }
        public int Count => items.Count;

        /// Everything drawn under go, switched as one piece.
        public void Add(GameObject go, object of = null)
        {
            Finish();
            var r = go.GetComponentsInChildren<MeshRenderer>(true);
            // Trees that are drawn all together (Grove.cs) look after themselves: shown again here, they'd be drawn twice.
            var groves = go.GetComponentsInChildren<Grove>(true);
            if (groves.Length > 0) { var theirs = new HashSet<MeshRenderer>(); foreach (var g in groves) theirs.UnionWith(g.GetComponentsInChildren<MeshRenderer>(true)); r = System.Array.FindAll(r, x => !theirs.Contains(x)); }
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
            if (any) { var casts = new UnityEngine.Rendering.ShadowCastingMode[r.Length]; for (int i = 0; i < r.Length; i++) casts[i] = r[i].shadowCastingMode; items.Add(new Item { B = b, R = r, Casts = casts, Of = of }); stale = true; }
        }

        /// Hidden pieces near enough to throw a shadow into the street still throw it: a tall building's shade reaches past the one in front.
        public bool KeepShade;

        /// 0 drawn, 1 not drawn at all, 2 only its shadow.
        static void Show(Item it, byte how)
        {
            for (int i = 0; i < it.R.Length; i++)
            {
                var r = it.R[i]; if (r == null) continue; var cast = it.Casts[i]; bool off = how == 1 || how == 2 && cast == UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r.forceRenderingOff != off) r.forceRenderingOff = off;
                var want = how == 2 && !off ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : cast; if (r.shadowCastingMode != want) r.shadowCastingMode = want;
            }
        }

        bool stale;     // something was added or taken away since the last look

        /// Forgets what was added for something, and lets it be drawn again.
        public void Drop(object of)
        {
            Finish();
            for (int i = items.Count - 1; i >= 0; i--) if (ReferenceEquals(items[i].Of, of)) { if (items[i].Hidden != 0) Show(items[i], 0); items.RemoveAt(i); stale = true; }
        }

        /// Lets go of what's been taken down.
        public void Forget() { Finish(); items.RemoveAll(it => System.Array.TrueForAll(it.R, r => r == null)); last = new Vector3(1e6f, 0, 0); }

        static readonly System.Comparison<(float d, int i)> ByDistance = (a, b) => a.d.CompareTo(b.d);

        public void Walls(List<(Rect foot, float top)> roofs)
        {
            Finish(); walls.Clear(); stale = true;
            // Parking garages are left out: you can see through their open levels.
            foreach (var (foot, top) in roofs) if (top > 8 && foot.width > 5 && foot.height > 5 && !ParkingGarage.InKeep(new Vector3(foot.center.x, 0, foot.center.y), 0)) walls.Add(new Wall { Foot = foot, Top = top });
        }

        static float Gap(Rect r, float x, float z)
        {
            float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// Is a small thing at p (r wide, its top at top) wholly behind one building, seen from where the last look was made and from some meters round it?
        public bool Behind(Vector3 p, float r, float top)
        {
            if (Off || last.x > 1e5f) return false; float dx = p.x - last.x, dz = p.z - last.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 14) return false; float up = (top - last.y + 0.5f) / Mathf.Max(d - r - Slack, 1), at = Mathf.Atan2(dx, dz), wide = (r + 1) / d;
            foreach (var w in walls)
            {
                // It has to stand wholly in front, and reach past the thing on both sides even from a few steps away.
                float mx = w.Foot.center.x - last.x, mz = w.Foot.center.y - last.z; if (mx * dx + mz * dz < 0 || mx * mx + mz * mz > d * d) continue; float cx = Mathf.Max(Mathf.Abs(w.Foot.xMin - last.x), Mathf.Abs(w.Foot.xMax - last.x)), cz = Mathf.Max(Mathf.Abs(w.Foot.yMin - last.z), Mathf.Abs(w.Foot.yMax - last.z)), far = Mathf.Sqrt(cx * cx + cz * cz); if (far > d - r || (w.Top - last.y - 0.5f) / (far + Slack) < up) continue;
                float gap = Gap(w.Foot, last.x, last.z); if (gap < 1) continue; Span(w.Foot, last.x, last.z, out float mid, out float half); float off = Mathf.Abs(at - mid); if (off > Mathf.PI) off = 2 * Mathf.PI - off; if (off + wide < half - Slack / Mathf.Max(gap, 2)) return true;
            }
            return false;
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

        // Working it out goes to another core: driving asks for it nearly every frame, and it sorts the whole map.
        // The answer is good for Slack meters around the eye it was made for. If the camera gets further than
        // that before the answer is in (a cut, or a very fast plane), it's worked out on the spot instead.
        const float Step = 1.5f, Reuse = 4.5f;
        byte[] hide = new byte[0];
        Task work;
        Vector3 asked = new Vector3(1e6f, 0, 0);

        public void Look(Vector3 eye, bool force = false)
        {
            if (Off)
            {
                if (work != null) { work.Wait(); work = null; }
                if (Hidden > 0) for (int i = 0; i < items.Count; i++) { var it = items[i]; if (it.Hidden == 0) continue; it.Hidden = 0; items[i] = it; Show(it, 0); }
                Hidden = 0; last = new Vector3(1e6f, 0, 0); return;
            }
            if (work != null && work.IsCompleted) Finish();
            if (!force && !stale && (eye - last).sqrMagnitude < Step * Step) return;
            if (work != null)
            {
                if (!force && (eye - last).sqrMagnitude < Reuse * Reuse) return;
                Finish();
                if (!force && !stale && (eye - last).sqrMagnitude < Step * Step) return;
            }
            stale = false;
            if (hide.Length < items.Count) hide = new byte[items.Count + 256];
            asked = eye;
            if (force || (eye - last).sqrMagnitude > Reuse * Reuse) { Judge(eye); Apply(); return; }
            work = Task.Run(() => Judge(eye));
        }

        /// Waits for the other core, if it's still at it, and switches what it decided.
        void Finish()
        {
            if (work == null) return;
            var done = work; work = null;       // let go of it first, or a mistake in there would come back every frame
            done.Wait();
            Apply();
        }

        void Apply()
        {
            last = asked; Hidden = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (hide[i] != 0) Hidden++;
                var it = items[i];
                if (hide[i] == it.Hidden) continue;
                it.Hidden = hide[i]; items[i] = it;
                Show(it, it.Hidden);
            }
        }

        /// Numbers only, nothing of Unity's, so any core can do it.
        void Judge(Vector3 eye)
        {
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
                var b = items[i].B; hide[i] = 0;
                float d = Gap(new Rect(b.min.x, b.min.z, b.size.x, b.size.z), eye.x, eye.z);
                if (d > Near && eye.y < 60) order.Add((d, i));      // anything closer is always drawn
            }
            near.Sort(ByDistance); order.Sort(ByDistance);
            int next = 0;
            foreach (var (d, i) in order)
            {
                // Raise the line with every building that stands wholly in front of this one.
                while (next < near.Count && near[next].d <= d) Raise(walls[near[next++].i], eye);
                var B = items[i].B; bool under = true;
                float up = (B.max.y - eye.y + 1) / Mathf.Max(d - Slack, 1);
                Span(new Rect(B.min.x, B.min.z, B.size.x, B.size.z), eye.x, eye.z, out float mid, out float half);
                half += Slack / d;
                int a = Mathf.FloorToInt((mid - half) / (2 * Mathf.PI) * Turns), z = Mathf.CeilToInt((mid + half) / (2 * Mathf.PI) * Turns);
                for (int t = a; t <= z; t++) if (rise[(t % Turns + Turns) % Turns] < up) { under = false; break; }
                hide[i] = (byte)(!under ? 0 : KeepShade && d < 130 + Mathf.Min(B.size.y, 80) ? 2 : 1);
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
    /// round you, redone on another core as the sun moves or you do.
    public class FarShade
    {
        const int N = 256; const float Cell = 4;
        readonly float[] tall = new float[N * N];
        readonly ushort[] shade = new ushort[N * N];
        Texture2D map;
        Vector2 at = new Vector2(1e6f, 0), wanted;      // the corner of the map that's showing, and of the one being made
        Vector3 sun;
        Task work;
        float due;
        (Rect foot, float top)[] around = new (Rect, float)[0]; int count;

        public void Tick(Vector3 eye, List<(Rect foot, float top)> roofs)
        {
            bool first = map == null;
            if (first)
            {
                map = new Texture2D(N, N, TextureFormat.RHalf, false, true) { name = "Far shade", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                Shader.SetGlobalTexture("_CityShade", map);
            }
            if (work != null)
            {
                if (!work.IsCompleted) return;
                Show();
            }
            var want = new Vector2(Mathf.Round(eye.x / 128) * 128 - N * Cell / 2, Mathf.Round(eye.z / 128) * 128 - N * Cell / 2);
            bool moved = (want - at).sqrMagnitude > 160 * 160;
            var now = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : Vector3.up;
            // The sun has to have moved a tenth of a degree to change anything you could see.
            if (!moved && (now - sun).sqrMagnitude < 0.0017f * 0.0017f && Time.unscaledTime < due) return;
            due = Time.unscaledTime + 5; sun = now;
            if (moved)
            {
                wanted = want; count = roofs.Count;
                if (around.Length < count) around = new (Rect, float)[count + 256];
                roofs.CopyTo(around);
            }
            else wanted = at;
            work = Task.Run(() => { if (moved) Heights(); Shade(); });
            if (first) Show();
        }

        void Show()
        {
            var done = work; work = null;
            done.Wait();       // finished already; this is where a mistake in it would surface
            at = wanted;
            map.SetPixelData(shade, 0); map.Apply(false);
            Shader.SetGlobalVector("_CityShadeAt", new Vector4(at.x, at.y, 1 / (N * Cell), 1));
        }

        void Shade()
        {
            float flat = Mathf.Max(new Vector2(sun.x, sun.z).magnitude, 0.001f), fall = Mathf.Max(sun.y, 0.03f) / flat * Cell, dx = sun.x / flat, dz = sun.z / flat;
            int steps = Mathf.Min(46, Mathf.CeilToInt(130 / fall));
            for (int row = 0; row < N; row++)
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
        }

        void Heights()
        {
            System.Array.Clear(tall, 0, tall.Length);
            for (int i = 0; i < count; i++)
            {
                var (foot, top) = around[i];
                int x0 = Mathf.Max(0, Mathf.RoundToInt((foot.xMin - wanted.x) / Cell)), x1 = Mathf.Min(N, Mathf.RoundToInt((foot.xMax - wanted.x) / Cell));
                int z0 = Mathf.Max(0, Mathf.RoundToInt((foot.yMin - wanted.y) / Cell)), z1 = Mathf.Min(N, Mathf.RoundToInt((foot.yMax - wanted.y) / Cell));
                for (int z = z0; z < z1; z++) for (int x = x0; x < x1; x++) if (tall[z * N + x] < top) tall[z * N + x] = top;
            }
        }
    }
}
