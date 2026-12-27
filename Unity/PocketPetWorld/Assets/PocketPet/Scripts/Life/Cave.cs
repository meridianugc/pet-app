using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A cave made of round hollows and tunnels run together. It's worked out once as two maps, how deep inside the rock's
    /// edge every half meter is and how high the roof is there, and the walls, the floor, the roof and where you can walk are
    /// all read off those, so they always agree. Everything is in meters from the level's corner.
    public class Cave
    {
        public const float Step = 0.5f;
        const float Blend = 1.1f, Low = 2.35f;
        readonly int nx, nz; readonly float[,] deep, high, dip, brow;
        readonly List<(Vector2 a, Vector2 b, float r, float h)> hollows = new List<(Vector2, Vector2, float, float)>();
        readonly List<(Vector2 at, float r)> pillars = new List<(Vector2, float)>();
        readonly List<(Vector2 a, Vector2 b, float r)> pools = new List<(Vector2, Vector2, float)>();
        public Vector3 O;

        public Cave(float wide, float long_, Vector3 origin) { nx = Mathf.RoundToInt(wide / Step); nz = Mathf.RoundToInt(long_ / Step); deep = new float[nx + 1, nz + 1]; high = new float[nx + 1, nz + 1]; dip = new float[nx + 1, nz + 1]; brow = new float[nx + 1, nz + 1]; O = origin; }

        public void Hollow(float x, float z, float r, float h) => Tunnel(x, z, x, z, r, h);
        public void Tunnel(float x0, float z0, float x1, float z1, float r, float h) => hollows.Add((new Vector2(x0, z0), new Vector2(x1, z1), r, h));
        public void Pillar(float x, float z, float r) => pillars.Add((new Vector2(x, z), r));
        public void Pool(float x0, float z0, float x1, float z1, float r) => pools.Add((new Vector2(x0, z0), new Vector2(x1, z1), r));

        // ---------- Rough edges ----------

        static float Dot(int x, int y, int z) { unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }

        /// Smooth unevenness from -1 to 1.
        public static float Rough(float x, float y, float z)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z); float a = x - i, b = y - j, c = z - k; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); c = c * c * (3 - 2 * c);
            float L(int u, int v) => Mathf.Lerp(Dot(i, j + u, k + v), Dot(i + 1, j + u, k + v), a);
            return Mathf.Lerp(Mathf.Lerp(L(0, 0), L(1, 0), b), Mathf.Lerp(L(0, 1), L(1, 1), b), c) * 2 - 1;
        }

        static float Away(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = d.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude); return (p - a - d * t).magnitude; }

        // ---------- The maps ----------

        public IEnumerator Work()
        {
            for (int i = 0; i <= nx; i++)
            {
                for (int j = 0; j <= nz; j++)
                {
                    var p = new Vector2(i, j) * Step; float sum = 0, h = 0, r = 0, best = -99;
                    foreach (var q in hollows) { float d = q.r - Away(p, q.a, q.b); if (d > best) best = d; if (d < -7) continue; float w = Mathf.Exp(d * Blend); sum += w; h += w * q.h; r += w * q.r; }
                    if (sum <= 0) { deep[i, j] = best; high[i, j] = 0; continue; }
                    h /= sum; r /= sum; float e = Mathf.Log(sum) / Blend + Rough(p.x * 0.24f, 3, p.y * 0.24f) * 0.75f + Rough(p.x * 0.8f, 7, p.y * 0.8f) * 0.28f;
                    foreach (var (at, pr) in pillars) { float d = (p - at).magnitude - pr + Rough(p.x * 1.1f, 11, p.y * 1.1f) * 0.18f, m = Mathf.Clamp01(0.5f + (e - d) / 1.6f); e = Mathf.Lerp(e, d, m) - 0.8f * m * (1 - m); }
                    deep[i, j] = e; float t = Mathf.Clamp01(e / r), low = brow[i, j] = Low + Rough(p.x * 0.28f, 51, p.y * 0.28f) * 1.0f + Rough(p.x * 0.9f, 53, p.y * 0.9f) * 0.2f;
                    high[i, j] = e < 0 ? low + e * 1.5f : low + Mathf.Max(0.6f, h - low) * Mathf.Sqrt(1 - (1 - t) * (1 - t)) * (1 + Rough(p.x * 0.3f, 17, p.y * 0.3f) * 0.16f) + Rough(p.x * 0.75f, 23, p.y * 0.75f) * 0.3f * Mathf.Min(1, e) + Rough(p.x * 1.5f, 29, p.y * 1.5f) * 0.2f * Mathf.Clamp01((e - 0.6f) / 1.5f);
                    float pool = -99; foreach (var q in pools) pool = Mathf.Max(pool, q.r - Away(p, q.a, q.b)); dip[i, j] = pool + Rough(p.x * 0.5f, 31, p.y * 0.5f) * 0.5f;
                }
                if (i % 5 == 4) yield return null;
            }
        }

        float Read(float[,] m, float x, float z)
        {
            float u = Mathf.Clamp(x / Step, 0, nx - 0.001f), v = Mathf.Clamp(z / Step, 0, nz - 0.001f); int i = (int)u, j = (int)v; u -= i; v -= j;
            return Mathf.Lerp(Mathf.Lerp(m[i, j], m[i + 1, j], u), Mathf.Lerp(m[i, j + 1], m[i + 1, j + 1], u), v);
        }

        /// How far inside the cave a spot is; under zero is rock.
        public float Depth(float x, float z) => Read(deep, x, z);
        public float Roof(float x, float z) => Read(high, x, z);
        /// How far inside a pool; under zero is dry.
        public float Wet(float x, float z) => pools.Count == 0 ? -99 : Read(dip, x, z);
        public float Floor(float x, float z) => FloorOf(Depth(x, z), Wet(x, z), x, z);
        public bool Dry(float x, float z) => Depth(x, z) > 0.8f && Wet(x, z) < -0.25f;

        static float FloorOf(float d, float wet, float x, float z)
        {
            float up = d < 0.8f ? (0.8f - d) * (0.8f - d) * 0.34f : 0, w = Mathf.Clamp01((wet + 0.55f) / 2.4f); return up - 0.012f + Rough(x * 1.3f, 41, z * 1.3f) * 0.01f - 0.85f * w * w * (3 - 2 * w);
        }

        /// Which way is out of the rock, on the flat.
        public Vector3 Inward(float x, float z) { var g = new Vector3(Depth(x + 0.4f, z) - Depth(x - 0.4f, z), 0, Depth(x, z + 0.4f) - Depth(x, z - 0.4f)); return g.sqrMagnitude < 1e-6f ? Vector3.forward : g.normalized; }

        /// The box round somebody with no rock in it, for the camera to stay in.
        public Rect Room(float x, float z)
        {
            float x0 = x - 0.3f, x1 = x + 0.3f, z0 = z - 0.3f, z1 = z + 0.3f; bool a = true, b = true, c = true, d = true; const float s = 0.5f;
            bool Free(float ax, float az, float bx, float bz) { int n = Mathf.Max(1, Mathf.CeilToInt((Mathf.Abs(bx - ax) + Mathf.Abs(bz - az)) / 0.7f)); for (int i = 0; i <= n; i++) if (Depth(Mathf.Lerp(ax, bx, i / (float)n), Mathf.Lerp(az, bz, i / (float)n)) < 0.35f) return false; return true; }
            for (int i = 0; i < 14 && (a || b || c || d); i++)
            {
                if (a) { if (Free(x0 - s, z0, x0 - s, z1)) x0 -= s; else a = false; } if (b) { if (Free(x1 + s, z0, x1 + s, z1)) x1 += s; else b = false; }
                if (c) { if (Free(x0, z0 - s, x1, z0 - s)) z0 -= s; else c = false; } if (d) { if (Free(x0, z1 + s, x1, z1 + s)) z1 += s; else d = false; }
            }
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }

        // ---------- The rock ----------

        static readonly float[] RowUp = { -0.35f, 0.02f, 0.4f, 0.85f, 1.35f, 1.85f, 2.35f, 2.9f }, RowIn = { 0.30f, 0.16f, 0.02f, -0.12f, -0.10f, 0.02f, -0.14f, -0.6f };

        /// The walls: the line where the rock starts, followed all the way round and drawn upward in bulging rows.
        public IEnumerator Walls(Kit k, Material rock)
        {
            // Where the line crosses each side of each half-meter square, and which crossing it goes to next, with the rock on the left.
            var next = new Dictionary<long, long>(); var spot = new Dictionary<long, Vector2>();
            long Key(int i, int j, bool up) => ((long)i * 100000 + j) * 2 + (up ? 1 : 0);
            long Cross(int i, int j, bool up) { long q = Key(i, j, up); if (!spot.ContainsKey(q)) { float a = deep[i, j], b = up ? deep[i, j + 1] : deep[i + 1, j], t = a / (a - b); spot[q] = (new Vector2(i, j) + (up ? new Vector2(0, t) : new Vector2(t, 0))) * Step; } return q; }
            for (int i = 0; i < nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    int c = (deep[i, j] > 0 ? 1 : 0) | (deep[i + 1, j] > 0 ? 2 : 0) | (deep[i + 1, j + 1] > 0 ? 4 : 0) | (deep[i, j + 1] > 0 ? 8 : 0); if (c == 0 || c == 15) continue;
                    // Sides: 0 bottom, 1 right, 2 top, 3 left.
                    long Side(int s) => s == 0 ? Cross(i, j, false) : s == 1 ? Cross(i + 1, j, true) : s == 2 ? Cross(i, j + 1, false) : Cross(i, j, true);
                    void Go(int from, int to) => next[Side(from)] = Side(to);
                    switch (c)
                    {
                        case 1: Go(3, 0); break; case 2: Go(0, 1); break; case 3: Go(3, 1); break; case 4: Go(1, 2); break; case 6: Go(0, 2); break; case 7: Go(3, 2); break; case 8: Go(2, 3); break;
                        case 9: Go(2, 0); break; case 11: Go(2, 1); break; case 12: Go(1, 3); break; case 13: Go(1, 0); break; case 14: Go(0, 3); break; case 5: Go(3, 0); Go(1, 2); break; case 10: Go(0, 1); Go(2, 3); break;
                    }
                }
                if (i % 12 == 11) yield return null;
            }
            var left = new HashSet<long>(next.Keys);
            while (left.Count > 0)
            {
                long first = 0; foreach (var q in left) { first = q; break; }
                var line = new List<Vector2>(); long on = first; while (left.Remove(on)) { line.Add(spot[on]); on = next[on]; }
                if (line.Count < 6) continue; bool loop = on == first;
                if (loop) line.Add(line[0]); int w = line.Count, h = RowUp.Length; var g = new Vector3[w, h]; var n = new Vector3[w, h]; var u = new Vector2[w, h]; float run = 0;
                for (int i = 0; i < w; i++)
                {
                    var p = line[i]; if (i > 0) run += (p - line[i - 1]).magnitude; var inward = Inward(p.x, p.y);
                    for (int j = 0; j < h; j++) { float y = j < 2 ? RowUp[j] : RowUp[j] * (Read(brow, p.x, p.y) + 0.55f) / 2.9f, bulge = RowIn[j] + (j == 0 ? 0 : Rough(p.x * 0.9f, y * 1.1f, p.y * 0.9f) * 0.2f + Rough(p.x * 2.3f, y * 2.3f, p.y * 2.3f) * 0.07f); g[i, j] = O + new Vector3(p.x, y, p.y) + inward * bulge; u[i, j] = new Vector2(run, y) * 0.5f; }
                    if (i % 60 == 59) yield return null;
                }
                for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) { int a = i > 0 ? i - 1 : loop ? w - 2 : 0, b = i < w - 1 ? i + 1 : loop ? 1 : w - 1; n[i, j] = Vector3.Cross(g[i, Mathf.Min(j + 1, h - 1)] - g[i, Mathf.Max(j - 1, 0)], g[b, j] - g[a, j]).normalized; }
                for (int i = 0; i + 1 < w; i += 48) { k.Skin(rock, g, n, u, i, Mathf.Min(i + 48, w - 1), 0, h - 1); yield return null; }
            }
        }

        /// The floor or the roof, wherever there's cave above or below it.
        IEnumerator Level(Kit k, Material m, bool roof, float past, System.Func<int, int, bool> also = null)
        {
            const int part = 24; var g = new Vector3[nx + 1, nz + 1]; var n = new Vector3[nx + 1, nz + 1]; var u = new Vector2[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            {
                for (int j = 0; j <= nz; j++) { if (deep[i, j] < past - 1.2f) continue; float x = i * Step, z = j * Step; g[i, j] = O + new Vector3(x, roof ? high[i, j] : FloorOf(deep[i, j], pools.Count == 0 ? -99 : dip[i, j], x, z), z); u[i, j] = new Vector2(x, z) * 0.5f; }
                if (i % 16 == 15) yield return null;
            }
            float Y(int i, int j) => deep[i, j] < past - 1.2f ? 0 : g[i, j].y;
            for (int i = 0; i <= nx; i++) { for (int j = 0; j <= nz; j++) { if (deep[i, j] < past - 0.7f) continue; int a = Mathf.Max(0, i - 1), b = Mathf.Min(nx, i + 1), c = Mathf.Max(0, j - 1), d = Mathf.Min(nz, j + 1); var up = new Vector3((Y(a, j) - Y(b, j)) / ((b - a) * Step), 1, (Y(i, c) - Y(i, d)) / ((d - c) * Step)).normalized; n[i, j] = roof ? -up : up; } if (i % 16 == 15) yield return null; }
            bool Want(int i, int j) => (deep[i, j] > past || deep[i + 1, j] > past || deep[i, j + 1] > past || deep[i + 1, j + 1] > past) && (also == null || also(i, j));
            if (roof) { var g2 = Turned(g); var n2 = Turned(n); var u2 = Turned(u); yield return null; for (int j = 0; j < nz; j += part) for (int i = 0; i < nx; i += part) { k.Skin(m, g2, n2, u2, j, Mathf.Min(j + part, nz), i, Mathf.Min(i + part, nx), (a, b) => Want(b, a)); yield return null; } }
            else for (int i = 0; i < nx; i += part) for (int j = 0; j < nz; j += part) { k.Skin(m, g, n, u, i, Mathf.Min(i + part, nx), j, Mathf.Min(j + part, nz), Want); yield return null; }
        }

        static T[,] Turned<T>(T[,] a) { int w = a.GetLength(0), h = a.GetLength(1); var b = new T[h, w]; for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) b[j, i] = a[i, j]; return b; }

        public IEnumerator Ground(Kit k, Material m) => Level(k, m, false, -0.35f);
        public IEnumerator Ceiling(Kit k, Material m) => Level(k, m, true, -0.9f);

        /// The water in the pools, a hand under the floor.
        public void Water(Kit k, Material m, float y = -0.09f)
        {
            var g = new Vector3[nx + 1, nz + 1]; var n = new Vector3[nx + 1, nz + 1]; var u = new Vector2[nx + 1, nz + 1]; int i0 = nx, i1 = 0, j0 = nz, j1 = 0;
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) { if (dip[i, j] < -1.2f || deep[i, j] < -1) continue; g[i, j] = O + new Vector3(i * Step, y, j * Step); n[i, j] = Vector3.up; u[i, j] = new Vector2(i, j) * Step * 0.25f; i0 = Mathf.Min(i0, i); i1 = Mathf.Max(i1, i); j0 = Mathf.Min(j0, j); j1 = Mathf.Max(j1, j); }
            bool In(int i, int j) => dip[i, j] >= -1.2f && deep[i, j] >= -1; if (i1 > i0) k.Skin(m, g, n, u, i0, i1, j0, j1, (i, j) => In(i, j) && In(i + 1, j) && In(i, j + 1) && In(i + 1, j + 1) && (dip[i, j] > -0.3f || dip[i + 1, j] > -0.3f || dip[i, j + 1] > -0.3f || dip[i + 1, j + 1] > -0.3f));
        }
    }
}
