using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Summit Ski Resort: the mountain on the west side of the valley, shaped by hand so it
    /// skis well. It rises from the base area at the west end of Main Street (gentle at the
    /// bottom) to a flat summit 92 m up, steepening toward the top the way real ski hills do.
    /// Three runs are benched into it (level across, smooth along), the chairlift climbs
    /// straight up the middle on the Main Street line, and the groomed snowmobile trail loops
    /// through the hills south of the base.
    public static partial class Mtn
    {
        public const float SkiBaseX = -1500, SkiTopX = -1685, Top = 92, LiftZ = 300;
        /// The flat base area between the bottom of the runs and Lodge Road.
        public static readonly Rect SkiBase = Rect.MinMaxRect(-1500, 232, -1446, 372);

        public class Run
        {
            public string Name, Grade, Color;
            public float Half, Cap, Glide;    // half the width, top speed in m/s, the pace it never lets you drop far below
            public Vector2[] P; public float[] Len, Prof;
            public float Total;
            public Rect Box;                   // bounds, padded, for quick rejects
        }

        public static readonly List<Run> Runs = new List<Run>();
        /// The groomed snowmobile trail: out from the base, a loop through the hills, and back.
        public static Run Sled;

        static void AddRuns()
        {
            Runs.Add(MakeRun("Cub Run", "Green", "#2E9E5B", 10, 16, true,
                (-1680, 312), (-1665, 368), (-1645, 426), (-1615, 446), (-1591, 416), (-1572, 376), (-1549, 362), (-1528, 396), (-1511, 408), (-1497, 378), (-1487, 348)));
            Runs.Add(MakeRun("Timberline", "Blue", "#2D6CDF", 11, 19, true,
                (-1680, 288), (-1657, 250), (-1632, 207), (-1603, 187), (-1577, 212), (-1556, 251), (-1531, 243), (-1512, 210), (-1496, 228), (-1487, 262)));
            // The Widowmaker snakes down the fall line beside the lift, so the steepest run still lasts.
            Runs.Add(MakeRun("Widowmaker", "Black", "#1C1D22", 9, 21, true,
                (-1682, 323), (-1652, 348), (-1620, 319), (-1588, 347), (-1556, 319), (-1524, 336), (-1487, 322)));
            Runs[0].Glide = 14; Runs[1].Glide = 14; Runs[2].Glide = 10;
            Sled = MakeRun("Ridge Run Sled Trail", "Sled", "#F28C28", 3.5f, 30, false,
                (-1478, 222), (-1478, 160), (-1522, 112), (-1552, 46), (-1538, -28), (-1494, -58), (-1466, -2), (-1468, 96), (-1478, 160), (-1478, 222));
        }

        /// A run on another mountain, in world meters, over whatever ground it's given.
        public static Run RunOver(System.Func<float, float, float> ground, string name, string grade, string color, float half, float cap, float glide, params (float x, float z)[] ctl) { over = ground; var r = MakeRun(name, grade, color, half, cap, true, ctl); over = null; r.Glide = glide; return r; }
        static System.Func<float, float, float> over;

        static Run MakeRun(string name, string grade, string color, float half, float cap, bool downhill, params (float x, float z)[] ctl)
        {
            var pts = new List<Vector2>();
            var c = new Vector2[ctl.Length];
            for (int i = 0; i < ctl.Length; i++) c[i] = new Vector2(ctl[i].x, ctl[i].z);
            // Catmull-Rom through the control points, a sample about every 2.5 m.
            for (int i = 0; i + 1 < c.Length; i++)
            {
                Vector2 p0 = c[Mathf.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(i + 2, c.Length - 1)];
                int n = Mathf.Max(2, Mathf.CeilToInt((p2 - p1).magnitude / 2.5f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3));
                }
            }
            pts.Add(c[c.Length - 1]);
            var r = new Run { Name = name, Grade = grade, Color = color, Half = half, Cap = cap, P = pts.ToArray(), Len = new float[pts.Count] };
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) r.Len[i] = r.Len[i - 1] + (pts[i] - pts[i - 1]).magnitude;
                x0 = Mathf.Min(x0, pts[i].x); x1 = Mathf.Max(x1, pts[i].x); z0 = Mathf.Min(z0, pts[i].y); z1 = Mathf.Max(z1, pts[i].y);
            }
            r.Total = r.Len[pts.Count - 1];
            float pad = half + 18;
            r.Box = Rect.MinMaxRect(x0 - pad, z0 - pad, x1 + pad, z1 + pad);
            // The groomed height every metre: the shaped hill (or the wild hillside for the
            // sled trail), smoothed so the pitch eases in and out, never climbing on a ski run.
            int m = Mathf.CeilToInt(r.Total) + 1;
            var raw = new float[m];
            for (int i = 0; i < m; i++)
            {
                var q = PointAt(r, i, out _);
                raw[i] = over != null ? over(q.x, q.y) : downhill ? SkiSurface(q.x, q.y) : Peaks(q.x, q.y);
            }
            var prof = Smooth(Smooth(raw, downhill ? 8 : 14), downhill ? 8 : 14);
            if (downhill)
            {
                for (int i = 1; i < m; i++) prof[i] = Mathf.Min(prof[i], prof[i - 1]);
                prof = Smooth(prof, 3);
            }
            r.Prof = prof;
            return r;
        }

        /// The point a distance s along a run, and which way it heads there.
        public static Vector2 PointAt(Run r, float s, out Vector2 dir)
        {
            s = Mathf.Clamp(s, 0, r.Total);
            int lo = 0, hi = r.Len.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (r.Len[mid] <= s) lo = mid; else hi = mid; }
            var a = r.P[lo]; var b = r.P[hi];
            float seg = r.Len[hi] - r.Len[lo];
            dir = seg > 1e-4f ? (b - a) / seg : Vector2.up;
            return a + dir * (s - r.Len[lo]);
        }

        public static float ProfAt(Run r, float s)
        {
            s = Mathf.Clamp(s, 0, r.Prof.Length - 1);
            int i = Mathf.Min((int)s, r.Prof.Length - 2);
            return Mathf.Lerp(r.Prof[i], r.Prof[i + 1], s - i);
        }

        public static void Project(Run r, float x, float z, out float d, out float s)
        {
            d = float.MaxValue; s = 0;
            var q = new Vector2(x, z);
            for (int i = 0; i + 1 < r.P.Length; i++)
            {
                var a = r.P[i]; var ab = r.P[i + 1] - a;
                float len2 = ab.sqrMagnitude;
                if (len2 < 1e-6f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / len2);
                float dd = (q - (a + ab * t)).sqrMagnitude;
                if (dd < d) { d = dd; s = r.Len[i] + t * Mathf.Sqrt(len2); }
            }
            d = Mathf.Sqrt(d);
        }

        static float SkiSurface(float x, float z)
        {
            float u = Mathf.Clamp01((SkiBaseX - x) / (SkiBaseX - SkiTopX));
            float roll = (Mathf.PerlinNoise(x / 55f + 2.3f, z / 55f + 8.1f) - 0.5f) * 6 * 4 * u * (1 - u);
            return Top * (0.45f * u + 0.55f * u * u) + roll;
        }

        static float SkiMask(float x, float z)
        {
            if (x > SkiBaseX + 40 || x < -1800 || z < 100 || z > 510) return 0;
            float mz = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(100, 150, z)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(510, 462, z));
            float mx = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1800, -1722, x)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(SkiBaseX + 40, SkiBaseX, x));
            return mz * mx;
        }

        /// The ski hill replaces the wild peaks inside its bowl.
        static float Ski(float x, float z, float peaks)
        {
            float m = SkiMask(x, z);
            return m <= 0 ? peaks : Mathf.Lerp(peaks, SkiSurface(x, z), m);
        }

        /// Cut the runs and the sled trail into the hillside: level across, eased out over 16 m.
        static float Bench(float x, float z, float y)
        {
            if (Runs.Count == 0) return y;
            var q = new Vector2(x, z);
            float best = float.MaxValue, bh = 0;
            foreach (var r in Runs)
            {
                if (!r.Box.Contains(q)) continue;
                Project(r, x, z, out float d, out float s);
                if (d - r.Half < best) { best = d - r.Half; bh = ProfAt(r, s); }
            }
            if (Sled != null && Sled.Box.Contains(q))
            {
                Project(Sled, x, z, out float d, out float s);
                if (d - Sled.Half < best) { best = d - Sled.Half; bh = ProfAt(Sled, s); }
            }
            if (best == float.MaxValue) return y;
            float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01((best + 1f) / 16f));
            return Mathf.Lerp(bh, y, w);
        }

        /// Which ski run (if any) is at (x, z), with a margin.
        public static Run OnRun(float x, float z, float pad = 0)
        {
            var q = new Vector2(x, z);
            foreach (var r in Runs)
            {
                if (!r.Box.Contains(q)) continue;
                Project(r, x, z, out float d, out _);
                if (d <= r.Half + pad) return r;
            }
            return null;
        }

        public static bool OnSled(float x, float z, float pad = 0)
        {
            if (Sled == null || !Sled.Box.Contains(new Vector2(x, z))) return false;
            Project(Sled, x, z, out float d, out _);
            return d <= Sled.Half + pad;
        }

        /// Under the chairlift (kept clear of trees).
        public static bool OnLift(float x, float z, float pad = 0) => x < -1486 && x > -1705 && Mathf.Abs(z - LiftZ) < 6 + pad;

        /// The groomed slopes, the base area and the lift line: no trees, bright corduroy.
        public static bool Groomed(float x, float z, float pad = 0) =>
            OnRun(x, z, pad) != null || OnLift(x, z, pad) || (x < -1440 && SkiBase.Contains(new Vector2(x, z))) || (x < SkiTopX + 4 && x > -1712 && z > 270 && z < 340);
    }
}
