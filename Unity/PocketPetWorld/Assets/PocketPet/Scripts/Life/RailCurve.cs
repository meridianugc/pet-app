using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A coaster's track as one smooth closed curve. The line, its slope and its bend all change
    /// gradually (a cubic B-spline), the track leans into its turns, and how fast the train is going at
    /// every meter is worked out ahead of time, so a ride looks the same at any frame rate.
    public class RailCurve
    {
        Vector3[] at, fwd, up;
        float[] speed;              // by meters from the station
        int station;
        float step;

        float length, lift;
        public float Length { get { Make(); return length; } }
        /// How far round the ride the top of the lift hill is.
        public float Lift { get { Make(); return lift; } }

        const float G = 9.81f;
        readonly Vector3[] Points;
        readonly Vector3 start;
        readonly float Chain, most, brake;

        /// points: a smooth closed curve near them, in riding order. start: where the train waits. chain: how fast the
        /// lift hill pulls it up. most: how far it may lean into a turn. brake: how hard it slows for the station.
        public RailCurve(Vector3[] points, Vector3 start, float chain, float most = 58, float brake = 4.2f) { Points = points; this.start = start; Chain = chain; this.most = most; this.brake = brake; }

        void Make()
        {
            if (at != null) return;
            // Walk the curve finely, then lay down evenly spaced samples half a meter apart.
            const int fine = 40;
            int n = Points.Length;
            var raw = new Vector3[n * fine + 1]; var sum = new float[n * fine + 1];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < fine; j++)
                {
                    float t = j / (float)fine, u = 1 - t;
                    raw[i * fine + j] = (Points[(i + n - 1) % n] * (u * u * u) + Points[i] * (3 * t * t * t - 6 * t * t + 4)
                        + Points[(i + 1) % n] * (-3 * t * t * t + 3 * t * t + 3 * t + 1) + Points[(i + 2) % n] * (t * t * t)) / 6;
                }
            raw[n * fine] = raw[0];
            for (int i = 1; i < raw.Length; i++) sum[i] = sum[i - 1] + (raw[i] - raw[i - 1]).magnitude;
            length = sum[raw.Length - 1];
            int m = Mathf.RoundToInt(length / 0.5f);
            step = length / m;
            var a = new Vector3[m]; var f = new Vector3[m]; var bank = new float[m]; var v = new float[m];
            for (int i = 0, k = 0; i < m; i++)
            {
                float s = i * step;
                while (k < raw.Length - 2 && sum[k + 1] < s) k++;
                a[i] = Vector3.Lerp(raw[k], raw[k + 1], (s - sum[k]) / Mathf.Max(1e-5f, sum[k + 1] - sum[k]));
            }
            int top = 0; float near = 1e9f;
            for (int i = 0; i < m; i++)
            {
                f[i] = (a[(i + 1) % m] - a[(i + m - 1) % m]).normalized;
                if (a[i].y > a[top].y) top = i;
                float d = (a[i] - start).sqrMagnitude;
                if (d < near) { near = d; station = i; }
            }
            lift = (top - station + m) % m * step;
            // Speed: pulled up by the chain, then gravity, a little drag, and smooth brakes into the station.
            float x = 0.7f;
            for (int k = 0; k < m; k++)
            {
                int i = (station + k) % m;
                float run = k * step, left = length - run;
                if (run < lift) x = Mathf.Min(Chain, Mathf.Sqrt(x * x + 2 * 1.3f * step));
                else x = Mathf.Sqrt(Mathf.Max(9, x * x - 2 * step * (G * f[i].y + 0.0011f * x * x + 0.08f)));
                x = Mathf.Min(x, Mathf.Sqrt(0.5f + 2 * brake * Mathf.Max(0, left - 0.5f)));
                v[k] = x;
            }
            // Lean into the turns the way the speed asks for, eased in and out.
            for (int i = 0; i < m; i++)
            {
                var bend = (f[(i + 1) % m] - f[(i + m - 1) % m]) / (2 * step);
                var side = Vector3.Cross(Vector3.up, f[i]).normalized;
                float w = v[(i - station + m) % m];
                bank[i] = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(bend, side) * w * w, G) * Mathf.Rad2Deg * 0.85f, -most, most);
            }
            for (int pass = 0; pass < 3; pass++)
            {
                const int half = 9;
                var b = new float[m];
                for (int i = 0; i < m; i++) { float t = 0; for (int j = -half; j <= half; j++) t += bank[(i + j + m) % m]; b[i] = t / (half * 2 + 1); }
                bank = b;
            }
            up = new Vector3[m];
            for (int i = 0; i < m; i++)
            {
                var side = Vector3.Cross(Vector3.up, f[i]).normalized;
                var straight = Vector3.Cross(f[i], side);
                float r = bank[i] * Mathf.Deg2Rad;
                up[i] = straight * Mathf.Cos(r) + side * Mathf.Sin(r);
            }
            fwd = f; speed = v; at = a;
        }

        /// Where the track is s meters round from the station, which way it runs and which way is up on it.
        public void Pose(float s, out Vector3 pos, out Vector3 forward, out Vector3 upward)
        {
            Make();
            int m = at.Length;
            float k = Mathf.Repeat(s / step + station, m);
            int i = Mathf.FloorToInt(k); float t = k - i; i %= m;
            int h = (i + m - 1) % m, j = (i + 1) % m, l = (i + 2) % m;
            // A curve through the four nearest samples, so nothing kinks from one to the next.
            pos = 0.5f * (2 * at[i] + (at[j] - at[h]) * t + (2 * at[h] - 5 * at[i] + 4 * at[j] - at[l]) * (t * t) + (3 * at[i] - at[h] - 3 * at[j] + at[l]) * (t * t * t));
            forward = Vector3.Lerp(fwd[i], fwd[j], t).normalized;
            upward = Vector3.Lerp(up[i], up[j], t);
            upward = (upward - forward * Vector3.Dot(upward, forward)).normalized;
        }

        public Vector3 At(float s) { Pose(s, out var p, out _, out _); return p; }

        /// How fast the train goes, run meters into the ride.
        public float Speed(float run)
        {
            Make();
            float k = Mathf.Clamp(run / step, 0, speed.Length - 1.001f);
            int i = (int)k;
            return Mathf.Lerp(speed[i], speed[Mathf.Min(i + 1, speed.Length - 1)], k - i);
        }

        /// How far into the ride you are dt seconds after being run meters in.
        public float Advance(float run, float dt)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f));
            float h = dt / n;
            for (int i = 0; i < n; i++) run += Speed(run + Speed(run) * h * 0.5f) * h;
            return run;
        }

        /// The ride camera: on the same rails a little behind the front car, looking down the track ahead.
        public void Eye(float s, out Vector3 eye, out Vector3 look, out Vector3 head, float back = 4.4f, float high = 2.5f)
        {
            Pose(s - back, out var p, out _, out var u);
            Pose(s + 7f, out var q, out _, out var w);
            // Half the lean of the track: you feel the banking without the horizon rolling right over.
            var lean = Vector3.Lerp(Vector3.up, u, 0.55f).normalized;
            eye = p + u * high;
            look = q + w * 0.9f;
            head = lean;
        }

        /// Samples about every gap meters, for building the track.
        public IEnumerable<(float s, Vector3 p, Vector3 f, Vector3 u)> Every(float gap)
        {
            Make();
            int n = Mathf.RoundToInt(Length / gap);
            for (int i = 0; i < n; i++) { float s = Length * i / n; Pose(s, out var p, out var f, out var u); yield return (s, p, f, u); }
        }

        /// Is there more track under this spot (so no post can stand here)?
        public bool TrackBelow(Vector3 p, float s, float room)
        {
            Make();
            for (int i = 0; i < at.Length; i++)
            {
                float apart = Mathf.Abs(Mathf.Repeat((i - station) * step - s + Length / 2, Length) - Length / 2);
                if (apart < 8 || at[i].y > p.y) continue;
                float dx = at[i].x - p.x, dz = at[i].z - p.z;
                if (dx * dx + dz * dz < room * room) return true;
            }
            return false;
        }
    }
}
