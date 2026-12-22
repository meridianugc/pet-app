using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The shape of Silver Bay International Circuit: a 3.2 km lap, 18 corners, run counter-clockwise.
    /// The center line is straights joined by arcs, sampled every 2 m. From it come the walls, the
    /// racing line and the fastest speed an F1 car can carry at every point (what the rivals and
    /// the braking hints go by). No scene objects in here, so laps can be simulated outside the game.
    public static class Circuit
    {
        public const float Half = 7f, Kerb = 1.3f;                 // half the tarmac, then the kerb
        public const float LineX = 1190, StraightZ = 632;          // the start/finish line crosses the main straight here
        public const float PitOff = -18f, PitX0 = 985, PitX1 = 1040, PitX2 = 1385, PitX3 = 1450;   // pit lane: beside the straight, on the right
        public static readonly Rect Area = Rect.MinMaxRect(890, 501, 1562, 1252);
        public const float PaddockN = 606;                         // the pit building's south side: people and street cars stay below it

        // Corner points of the lap and the radius each one is rounded with.
        static readonly Vector3[] Plan =
        {
            new Vector3(918, 632, 46), new Vector3(1530, 632, 42), new Vector3(1524, 802, 26), new Vector3(1384, 760, 20), new Vector3(1398, 905, 75),
            new Vector3(1532, 985, 60), new Vector3(1532, 1214, 58), new Vector3(1238, 1206, 24), new Vector3(1262, 1040, 60), new Vector3(1200, 872, 34),
            new Vector3(1098, 884, 42), new Vector3(1128, 1080, 130), new Vector3(1090, 1212, 38), new Vector3(920, 1206, 48), new Vector3(930, 1052, 26),
            new Vector3(1030, 1000, 24), new Vector3(1000, 860, 80), new Vector3(920, 800, 50),
        };

        public static int N { get; private set; }
        public static float Length { get; private set; }
        public static float Step { get; private set; }
        public static Vector2[] C, T;                              // center point and direction (x, z)
        public static float[] K;                                   // curvature, + turns left
        public static float[] WallL, WallR;                        // how far out the barriers are
        public static float[] Line, LineK, Pace;                   // racing line offset (+ left), its curvature, top speed there
        /// Zones where the rear wing may open: from, to (meters round the lap).
        public static readonly List<Vector2> Drs = new List<Vector2>();
        public class Bend { public float At, Apex, End, Speed; public bool Left; public float Entry; }
        public static readonly List<Bend> Bends = new List<Bend>();

        static Circuit() { Lay(); }

        static Vector2 Left(Vector2 d) => new Vector2(-d.y, d.x);
        public static int Idx(float s) { int i = Mathf.FloorToInt(s / Step) % N; return i < 0 ? i + N : i; }
        public static float Wrap(float s) { s %= Length; return s < 0 ? s + Length : s; }
        /// How far b is ahead of a, the short way round.
        public static float Ahead(float a, float b) { float d = Wrap(b - a); return d > Length / 2 ? d - Length : d; }

        public static float At(float[] f, float s) { float x = Wrap(s) / Step; int i = (int)x % N; return Mathf.Lerp(f[i], f[(i + 1) % N], x - Mathf.Floor(x)); }
        public static Vector2 Dir(float s) { float x = Wrap(s) / Step; int i = (int)x % N; return Vector2.Lerp(T[i], T[(i + 1) % N], x - Mathf.Floor(x)).normalized; }
        public static Vector2 Point(float s, float off)
        {
            float x = Wrap(s) / Step; int i = (int)x % N; float f = x - Mathf.Floor(x);
            return Vector2.Lerp(C[i], C[(i + 1) % N], f) + Left(Vector2.Lerp(T[i], T[(i + 1) % N], f).normalized) * off;
        }
        public static Vector3 P3(float s, float off, float y = 0) { var p = Point(s, off); return new Vector3(p.x, y, p.y); }
        public static float Yaw(float s) { var d = Dir(s); return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }

        /// Where a point is on the lap: distance round and offset from the center (+ left). near: last known sample, or -1.
        public static (float s, float off) Find(Vector2 p, int near = -1)
        {
            int best = 0; float bd = float.MaxValue;
            if (near >= 0)
                for (int j = -25; j <= 25; j++) { int i = ((near + j) % N + N) % N; float d = (C[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (near < 0 || bd > 45 * 45)
            {
                bd = float.MaxValue;
                for (int i = 0; i < N; i++) { float d = (C[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            }
            var r = p - C[best];
            return (Wrap(best * Step + Vector2.Dot(r, T[best])), Vector2.Dot(r, Left(T[best])));
        }

        /// On the racing side of the pit building (where the barriers count).
        public static bool Inside(Vector2 p) => p.y > PaddockN + 1 && Area.Contains(p);

        /// The pit lane's offset at a point on the main straight (0 where there's no lane).
        public static float PitLane(float x)
        {
            if (x <= PitX0 || x >= PitX3) return 0;
            float t = x < PitX1 ? Mathf.InverseLerp(PitX0, PitX1, x) : Mathf.InverseLerp(PitX3, PitX2, x);
            return PitOff * Mathf.SmoothStep(0, 1, t);
        }

        /// Would a street car at p be through a barrier? (Track days in your own car.)
        public static bool Blocks(Vector2 p)
        {
            if (!Inside(p)) return false;
            var (s, off) = Find(p);
            return off > At(WallL, s) - 0.4f || off < -At(WallR, s) + 0.4f;
        }

        // ---------- Working it all out ----------

        static void Lay()
        {
            var raw = new List<Vector2>(); int n = Plan.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Plan[(i + n - 1) % n], b = Plan[i], c = Plan[(i + 1) % n]; float r = Plan[i].z;
                var u = (a - b).normalized; var w = (c - b).normalized;
                float th = Mathf.Acos(Mathf.Clamp(Vector2.Dot(u, w), -1, 1)), t = r / Mathf.Tan(th / 2);
                var o = b + (u + w).normalized * (r / Mathf.Sin(th / 2));
                var p0 = b + u * t - o; var p1 = b + w * t - o;
                float a0 = Mathf.Atan2(p0.y, p0.x), da = Mathf.Atan2(p1.y, p1.x) - a0;
                while (da > Mathf.PI) da -= 2 * Mathf.PI; while (da < -Mathf.PI) da += 2 * Mathf.PI;
                for (int k = 0; k <= 23; k++) { float g = a0 + da * k / 23f; raw.Add(o + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * r); }
            }
            Even(raw);
            for (int k = 0; k < 14; k++)     // ease the straights into the arcs
            {
                var q = new Vector2[N];
                for (int i = 0; i < N; i++) q[i] = C[(i + N - 1) % N] * 0.25f + C[i] * 0.5f + C[(i + 1) % N] * 0.25f;
                C = q;
            }
            Even(new List<Vector2>(C));
            // Start counting from the start/finish line.
            int zero = 0; float zd = float.MaxValue;
            for (int i = 0; i < N; i++) { float d = (C[i] - new Vector2(LineX, StraightZ)).sqrMagnitude; if (d < zd) { zd = d; zero = i; } }
            var turned = new Vector2[N]; for (int i = 0; i < N; i++) turned[i] = C[(i + zero) % N]; C = turned;
            T = new Vector2[N];
            for (int i = 0; i < N; i++) T[i] = (C[(i + 1) % N] - C[(i + N - 1) % N]).normalized;
            K = Bendy(C);
            Walls(); Raceline(); Speeds(); FindBends();
        }

        static void Even(List<Vector2> pts)
        {
            var d = new float[pts.Count + 1];
            for (int i = 0; i < pts.Count; i++) d[i + 1] = d[i] + (pts[(i + 1) % pts.Count] - pts[i]).magnitude;
            Length = d[pts.Count]; N = Mathf.RoundToInt(Length / 2); Step = Length / N;
            C = new Vector2[N]; int j = 0;
            for (int i = 0; i < N; i++)
            {
                float s = i * Step; while (j < pts.Count - 1 && d[j + 1] < s) j++;
                C[i] = Vector2.Lerp(pts[j], pts[(j + 1) % pts.Count], (s - d[j]) / Mathf.Max(1e-5f, d[j + 1] - d[j]));
            }
        }

        static float[] Bendy(Vector2[] p)
        {
            var k = new float[N];
            for (int i = 0; i < N; i++)
            {
                var a = p[(i + 2) % N] - p[i]; var b = p[i] - p[(i + N - 2) % N];
                k[i] = Mathf.Asin(Mathf.Clamp((b.x * a.y - b.y * a.x) / Mathf.Max(1e-4f, a.magnitude * b.magnitude), -1, 1)) / Mathf.Max(0.1f, (a.magnitude + b.magnitude) / 2);
            }
            return k;
        }

        static void Walls()
        {
            WallL = new float[N]; WallR = new float[N];
            for (int i = 0; i < N; i++)
                foreach (int side in new[] { 1, -1 })
                {
                    // More room on the outside of a corner; never past the inside of a tight one or into another stretch of track.
                    float outside = 0, inside = 0;
                    for (int j = -20; j <= 34; j++) { float k = K[((i - j) % N + N) % N] * side; outside = Mathf.Max(outside, -k); inside = Mathf.Max(inside, k); }
                    float w = 11.5f + Mathf.Clamp01(outside * 40) * 6.5f;
                    if (inside > 0.012f) w = Mathf.Min(w, Mathf.Max(10.2f, 0.62f / inside));
                    for (int j = 0; j < N; j += 2)
                    {
                        int gap = Mathf.Abs(j - i); gap = Mathf.Min(gap, N - gap); if (gap * Step < 90) continue;
                        w = Mathf.Min(w, Mathf.Max(9.5f, (C[j] - C[i]).magnitude / 2 - 3));
                    }
                    if (C[i].y < StraightZ + 3 && C[i].x > PitX0 - 25 && C[i].x < PitX3 + 25) w = 11f;   // the main straight: pit wall on the right, catch fence on the left
                    (side > 0 ? WallL : WallR)[i] = w;
                }
            WallL = Soft(WallL, 10); WallR = Soft(WallR, 10);
        }

        static float[] Soft(float[] f, int passes)
        {
            for (int k = 0; k < passes; k++) { var g = new float[N]; for (int i = 0; i < N; i++) g[i] = f[(i + N - 1) % N] * 0.25f + f[i] * 0.5f + f[(i + 1) % N] * 0.25f; f = g; }
            return f;
        }

        /// The racing line: the smoothest path that stays on the tarmac (wide in, clip the apex, wide out).
        static void Raceline()
        {
            const int Skip = 4; int m = N / Skip; const float Room = Half - 1.35f;
            var o = new float[m];
            Vector2 P(int i) { i = (i % m + m) % m; return C[i * Skip] + Left(T[i * Skip]) * o[i]; }
            for (int k = 0; k < 900; k++)
                for (int i = 0; i < m; i++)
                {
                    // Move this point so the bend here matches its neighbors' (least total bending).
                    var want = (4 * (P(i - 1) + P(i + 1)) - P(i - 2) - P(i + 2)) / 6;
                    int c = i * Skip;
                    o[i] = Mathf.Clamp(o[i] + Vector2.Dot(want - P(i), Left(T[c])) * 0.9f, -Room, Room);
                }
            Line = new float[N];
            for (int i = 0; i < N; i++)
            {
                float x = i / (float)Skip; int a = Mathf.Min((int)x, m - 1); float f = Mathf.Clamp01(x - a);
                Line[i] = Mathf.Lerp(o[a], o[(a + 1) % m], f);
            }
            Line = Soft(Line, 12);
            var p = new Vector2[N]; for (int i = 0; i < N; i++) p[i] = C[i] + Left(T[i]) * Line[i];
            LineK = Soft(Bendy(p), 3);
        }

        static void Speeds()
        {
            Pace = new float[N];
            for (int i = 0; i < N; i++) Pace[i] = FormulaSim.CornerSpeed(LineK[i]);
            for (int r = 0; r < 2; r++)
            {
                for (int i = 0; i < N; i++) { float v = Pace[i], a = FormulaSim.Push(v) - FormulaSim.DragAt(v); Pace[(i + 1) % N] = Mathf.Min(Pace[(i + 1) % N], Mathf.Sqrt(Mathf.Max(4, v * v + 2 * a * Step))); }
                for (int i = N - 1; i >= 0; i--) { float v = Pace[(i + 1) % N], a = FormulaSim.Stop(v) * 0.94f + FormulaSim.DragAt(v); Pace[i] = Mathf.Min(Pace[i], Mathf.Sqrt(v * v + 2 * a * Step)); }
            }
        }

        static void FindBends()
        {
            Bends.Clear(); Drs.Clear();
            for (int i = 0; i < N; i++)
            {
                // A corner is a dip in the speed the car can carry.
                bool low = true;
                for (int j = 1; j <= 14 && low; j++) low = Pace[i] < Pace[(i + j) % N] + 0.001f && Pace[i] <= Pace[(i + N - j) % N];
                if (!low || Pace[i] > 72) continue;
                int e = i, x = i;
                while (Mathf.Abs(K[(e + N) % N]) > 0.004f && i - e < 60) e--;
                while (Mathf.Abs(K[x % N]) > 0.004f && x - i < 60) x++;
                int b = i; while (Pace[((b - 1) % N + N) % N] > Pace[(b % N + N) % N] && i - b < 150) b--;
                Bends.Add(new Bend { At = Wrap(e * Step), Apex = i * Step, End = Wrap(x * Step), Speed = Pace[i], Left = K[i] > 0, Entry = Wrap(b * Step) });
            }
            // The longest flat-out runs get a DRS zone.
            var runs = new List<Vector2>();
            for (int i = 0; i < Bends.Count; i++)
            {
                var a = Bends[i]; var b = Bends[(i + 1) % Bends.Count];
                runs.Add(new Vector2(Wrap(a.End + 25), Wrap(b.Entry)));
            }
            runs.Sort((p, q) => Wrap(q.y - q.x).CompareTo(Wrap(p.y - p.x)));
            for (int i = 0; i < 3 && i < runs.Count; i++) if (Wrap(runs[i].y - runs[i].x) is float l && l > 90 && l < Length / 2) Drs.Add(runs[i]);
        }

        public static bool InDrs(float s) { foreach (var z in Drs) if (Wrap(s - z.x) < Wrap(z.y - z.x)) return true; return false; }

        /// The next corner from s, and how far to its braking point (negative once you're past it).
        public static Bend NextBend(float s, out float toBrake)
        {
            Bend best = null; float bd = float.MaxValue;
            foreach (var b in Bends) { float d = Wrap(b.Apex - s); if (d < bd) { bd = d; best = b; } }
            toBrake = best == null ? 999 : bd - Wrap(best.Apex - best.Entry);
            return best;
        }
    }
}
