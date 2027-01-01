using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A railway line in a country abroad, two tracks from one station to the next: where the rails lie at every
    /// meter, how fast a train may go there, and the clock both trains run by. Drawing it is TownEuroRail.cs, riding
    /// it is LifeEuroTrain.cs. A country lays its own line (AureliaRail.cs) and hands it over in Abroad.Land.Line.
    public class EuroRail
    {
        /// Where a train stands at the end of the line: the city, the station, and which side of each track its platform is on (-1 left, 1 right of the way the line runs). Front is where you stand in the street, Track where the platforms begin, Places where you wait for each track, Boards the departure boards.
        public class Stop { public string City, Name, Sign; public float Middle; public readonly int[] Side = new int[2]; public Vector3 Front, Track; public float FrontYaw; public readonly List<(Vector3 at, float yaw, float size)> Boards = new List<(Vector3, float, float)>(); public readonly List<Vector3> Places = new List<Vector3>(); }

        public const float Step = 4, CarLength = 26.4f, FloorY = 0.75f, PlatformY = 0.55f, Dwell = 42;
        public const int Cars = 5;
        public const float TrainLength = CarLength * Cars;

        public readonly Stop[] Stops = new Stop[2];
        /// Where the line leaves a station's yard: a gate over each track that opens for its train.
        public readonly List<(Vector3 at, float yaw, int track, float s)> Gates = new List<(Vector3, float, int, float)>();
        /// The fare, and how long the real train takes in minutes, from one stop to the other.
        public int Fare; public float RealMinutes;
        /// The line has one station here and runs into a tunnel: its trains come from other cities (EuroNet.cs).
        public readonly bool Tunnel;
        /// Where a through train goes dark on its way to another city: the tunnel's mouth, or a gallery over the line.
        public float Veil = -1;
        /// The cities the board of each stop shows, in turn. Empty: the other stop of the line.
        public readonly List<string>[] Goes = { new List<string>(), new List<string>() };
        /// How long a train is away in its tunnel before it comes back.
        const float Away = 38;
        public int Count => Open ? 0 : Tunnel ? 1 : 2;
        /// A stretch of open line with no station on it (EuroCross.cs).
        public bool Open;

        readonly List<Vector3> mid = new List<Vector3>();
        Func<float, float> half;
        Func<float, float> most;
        float[] clock;      // seconds after leaving, by meters gone
        float from, to;

        public float Length => (mid.Count - 1) * Step;
        /// Half the distance between the two tracks.
        public float Half(float s) => half(s);
        /// How fast a train may go there.
        public float Limit(float s) => Mathf.Min(64, Mathf.Max(8, most(Mathf.Clamp(s, from, to))));
        /// From one station to the other.
        public float Ride => clock[clock.Length - 1];
        /// There and back, with both stops.
        public float Round => Tunnel ? 2 * Ride + Dwell + Away : 2 * (Ride + Dwell);

        /// points: the middle of the line in the world, y the height of the rails' bed, any distance apart. half: half the
        /// gap between the tracks. most: the speed limit. Both by meters from the start.
        public EuroRail(List<Vector3> points, Func<float, float> half, Func<float, float> most, float firstStop, float lastStop, bool tunnel = false)
        {
            Tunnel = tunnel; this.half = half; this.most = most; from = firstStop; to = lastStop;
            float left = 0; mid.Add(points[0]);
            for (int i = 0; i + 1 < points.Count; i++)
            {
                var a = points[i]; var b = points[i + 1]; float len = new Vector2(b.x - a.x, b.z - a.z).magnitude, at = Step - left;
                for (; at <= len; at += Step) mid.Add(Vector3.Lerp(a, b, at / len));
                left = len - (at - Step);
            }
            Timetable();
        }

        /// How fast it goes at every meter: no faster than the line allows, up to speed and back down as a train does it.
        void Timetable()
        {
            const float up = 2.3f, down = 2.0f; int n = Mathf.RoundToInt((to - from) / 2); float d = (to - from) / n; var v = new float[n + 1];
            for (int i = 0; i <= n; i++) v[i] = most(from + i * d);
            v[0] = 0; if (!Tunnel) v[n] = 0;
            for (int i = 1; i <= n; i++) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i - 1] * v[i - 1] + 2 * up * d));
            for (int i = n - 1; i >= 0; i--) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i + 1] * v[i + 1] + 2 * down * d));
            clock = new float[n + 1]; for (int i = 1; i <= n; i++) clock[i] = clock[i - 1] + 2 * d / Mathf.Max(0.05f, v[i - 1] + v[i]);
        }

        /// Where the middle of a train is `t` seconds after it left the first stop, and its speed.
        public float Along(float t, out float speed)
        {
            t = Mathf.Clamp(t, 0, Ride); int lo = 0, hi = clock.Length - 2; while (lo < hi) { int m = (lo + hi + 1) / 2; if (clock[m] <= t) lo = m; else hi = m - 1; }
            float d = (to - from) / (clock.Length - 1), span = clock[lo + 1] - clock[lo], k = (t - clock[lo]) / span;
            // Between two marks the speed changes evenly, so a train eases off and stops instead of stepping.
            float v0 = lo == 0 ? 0 : (clock[lo + 1] - clock[lo - 1]) > 0 ? 2 * d / (clock[lo + 1] - clock[lo - 1]) : 0, v1 = lo + 2 >= clock.Length ? Tunnel ? v0 : 0 : 2 * d / (clock[lo + 2] - clock[lo]);
            speed = Mathf.Lerp(v0, v1, k); float eased = lo == 0 ? k * k : lo + 2 >= clock.Length && !Tunnel ? 1 - (1 - k) * (1 - k) : k;
            return from + (lo + eased) * d;
        }

        /// The middle of the line, `s` meters along.
        public Vector3 Mid(float s, out Vector3 ahead)
        {
            float f = Mathf.Clamp(s / Step, 0, mid.Count - 1.001f); int i = (int)f; ahead = Tangent(i) * (1 - (f - i)) + Tangent(i + 1) * (f - i); ahead.Normalize(); return Vector3.Lerp(mid[i], mid[i + 1], f - i);
        }
        Vector3 Tangent(int i) { var d = mid[Mathf.Min(i + 1, mid.Count - 1)] - mid[Mathf.Max(i - 1, 0)]; return d.normalized; }

        /// A point on a track (0 the left one, 1 the right one, seen the way the line runs).
        public Vector3 At(int track, float s)
        {
            var p = Mid(s, out var d); var right = new Vector3(d.z, 0, -d.x).normalized; return p + right * ((track == 0 ? -1 : 1) * half(s));
        }

        /// How far q is from the middle of the line, and where along it that is.
        public float Off(Vector2 q, out float s)
        {
            float best = 1e12f; s = 0;
            for (int i = 0; i < mid.Count; i += 8) { float dx = mid[i].x - q.x, dz = mid[i].z - q.y, d = dx * dx + dz * dz; if (d < best) { best = d; s = i; } }
            int a = Mathf.Max(0, (int)s - 8), b = Mathf.Min(mid.Count - 1, (int)s + 8);
            for (int i = a; i <= b; i++) { float dx = mid[i].x - q.x, dz = mid[i].z - q.y, d = dx * dx + dz * dz; if (d < best) { best = d; s = i; } }
            s *= Step; return Mathf.Sqrt(best);
        }

        // ---------- The timetable ----------

        /// What a train is doing: where its middle is, how fast and which way (1 out, -1 back, 0 standing), at which stop it
        /// stands (or -1), and how long until it leaves (standing) or gets there (running).
        public struct Doing { public float S, V, Left; public int Way, Stop; public bool Gone; }

        /// Two trains, half a round apart: whenever one leaves the first stop, the other leaves the last.
        public Doing Train(int train, float time)
        {
            float t = Mathf.Repeat(time + train * Round / 2, Round), leg = Ride + Dwell;
            if (Tunnel)
            {
                if (t < Dwell) return new Doing { S = from, Stop = 0, Left = Dwell - t }; t -= Dwell; float v0;
                if (t < Ride) return new Doing { S = Along(t, out v0), V = v0, Way = 1, Stop = -1, Left = Ride - t }; t -= Ride;
                if (t < Away) return new Doing { S = to, Way = -1, Stop = -1, Left = Away - t + Ride, Gone = true }; t -= Away;
                return new Doing { S = Along(Ride - t, out v0), V = v0, Way = -1, Stop = -1, Left = Ride - t };
            }
            bool back = t >= leg; if (back) t -= leg; int here = back ? 1 : 0;
            if (t < Dwell) return new Doing { S = back ? to : from, Stop = here, Left = Dwell - t };
            float s = Along(back ? Ride - (t - Dwell) : t - Dwell, out float v);      // the way back is the way out, run the other way
            return new Doing { S = s, V = v, Way = back ? -1 : 1, Stop = -1, Left = Ride - (t - Dwell) };
        }

        /// The time at which this train is `s` meters along, running that way (1 out, -1 back).
        public float When(int train, float s, int way)
        {
            float a = Takes(s); float t = way > 0 ? Dwell + a : Tunnel ? Dwell + Ride + Away + Ride - a : Ride + Dwell + Dwell + Ride - a; return Mathf.Repeat(t - train * Round / 2, Round);
        }

        /// Seconds from the first stop to `s` meters along.
        public float Takes(float s) { float a = 0, b = Ride; for (int i = 0; i < 40; i++) { float m = (a + b) / 2; if (Along(m, out _) < s) a = m; else b = m; } return a; }

        /// Seconds until this train next leaves this stop.
        public float LeavesIn(int train, int stop, float time) { float t = Mathf.Repeat(time + train * Round / 2, Round), goes = stop * (Ride + Dwell) + Dwell, left = goes - t; return left <= 0 ? left + Round : left; }
    }
}
