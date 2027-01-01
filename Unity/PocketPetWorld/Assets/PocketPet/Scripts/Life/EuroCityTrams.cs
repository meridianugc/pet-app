using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities with trams share (Zurich, Vienna, Prague, Budapest and on): the cars, their rails, the wire and the stops.
    /// And the vineyards that run down to so many of them.
    public abstract partial class EuroCity
    {
        /// A tram standing on level ground, its nose toward yaw; x, z is its middle. Low: a new one with big windows; otherwise an old one with round lamps.
        protected void Tram(float x, float z, float yaw, string body, string band, int cars, bool low, string line, string to)
        {
            var q = Quaternion.Euler(0, yaw, 0); var at = P(x, 0, z); float each = low ? 7.4f : 10.4f, len = cars * each; var m = M(body, 0.55f); var b = M(band, 0.5f); var k = K(x, z);
            for (int c = 0; c < cars; c++)
            {
                float mid = -len / 2 + (c + 0.5f) * each, half = each / 2 - 0.22f; Vector3 A(float u, float y, float v) => at + q * new Vector3(u, y, mid + v); void Bx(Material w, float u, float y, float v, float su, float sy, float sv) => k.Box(w, A(u, y, v), new Vector3(su, sy, sv), q, Vector2.one * 0.5f, true, true);
                Bx(m, 0, 0.86f, 0, 2.3f, 1.1f, half * 2); Bx(b, 0, 0.42f, 0, 2.24f, 0.3f, half * 2 - 0.1f); Bx(Paned, 0, 2.06f, 0, 2.22f, 1.3f, half * 2 - 0.06f); Bx(m, 0, 2.9f, 0, 2.3f, 0.42f, half * 2); Bx(white, 0, 3.16f, 0, 1.9f, 0.12f, half * 2 - 0.4f); Bx(steel, 0, 3.36f, 0, 1.3f, 0.3f, half);
                int n = Mathf.Max(3, Mathf.RoundToInt(half * 2 / 1.45f)); for (int i = 0; i <= n; i++) foreach (int e in new[] { -1, 1 }) Bx(m, e * 1.12f, 2.06f, -half + i * half * 2 / n, 0.09f, 1.34f, 0.12f);
                foreach (int e in new[] { -1, 1 }) { Bx(b, e * 1.156f, 1.28f, 0, 0.02f, 0.1f, half * 2); Bx(dark, e * 1.15f, 1.6f, half * 0.42f, 0.03f, 2.3f, 1.3f); Bx(glass, e * 1.165f, 1.75f, half * 0.42f, 0.02f, 1.8f, 1.1f); foreach (float w in new[] { -half * 0.62f, half * 0.62f }) k.Tube(iron, A(e * 0.95f, 0.36f, w), A(e * 0.62f, 0.36f, w), 0.34f, 12); }
                if (c + 1 < cars) Bx(dark, 0, 1.75f, half + 0.22f, 1.9f, 2.4f, 0.5f);
            }
            foreach (int f in new[] { -1, 1 })
            {
                Vector3 N(float u, float y, float v) => at + q * new Vector3(u, y, f * (len / 2 - 0.22f + v)); void Nx(Material w, float u, float y, float v, float su, float sy, float sv) => k.Box(w, N(u, y, v), new Vector3(su, sy, sv), q, Vector2.one, true, true);
                Nx(m, 0, 0.85f, 0.2f, 2, 1.05f, 0.42f); Nx(glass, 0, 2.04f, 0.13f, 1.94f, 1.26f, 0.26f); Nx(m, 0, 2.86f, 0.16f, 2.06f, 0.44f, 0.36f); Nx(dark, 0, 2.86f, 0.35f, 1.5f, 0.32f, 0.02f); Letters(N(0, 2.86f, 0.37f), yaw + (f > 0 ? 0 : 180), line + "  " + to, "#FFB23A", 1.46f, 0.26f);
                if (low) foreach (int e in new[] { -1, 1 }) Nx(warm, e * 0.72f, 0.72f, 0.42f, 0.34f, 0.14f, 0.04f); else k.Tube(warm, N(0, 0.95f, 0.4f), N(0, 0.95f, 0.47f), 0.16f, 12); Nx(iron, 0, 0.36f, 0.3f, 1.7f, 0.22f, 0.5f);
            }
            { Vector3 R(float u, float y, float v) => at + q * new Vector3(u, y, v); foreach (int e in new[] { -1, 1 }) { k.Tube(iron, R(e * 0.5f, 3.5f, -0.9f), R(e * 0.5f, 4.3f, 0.3f), 0.03f, 4, false); k.Tube(iron, R(e * 0.5f, 4.3f, 0.3f), R(e * 0.5f, 5.36f, -0.7f), 0.03f, 4, false); } k.Tube(iron, R(-0.8f, 5.38f, -0.7f), R(0.8f, 5.38f, -0.7f), 0.04f, 4); }
            for (float v = -len / 2; v < len / 2 - 0.05f; v += 1.6f) { var o = q * new Vector3(0, 0, v + 0.8f); if (Mathf.Abs(Mathf.Sin(yaw * 2 * Mathf.Deg2Rad)) < 0.05f) { bool ns = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad)) > 0.7f; if (ns) Solid(x - 1.2f, z - len / 2, x + 1.2f, z + len / 2); else Solid(x - len / 2, z - 1.2f, x + len / 2, z + 1.2f); break; } Solid(x + o.x - 1.1f, z + o.z - 1.1f, x + o.x + 1.1f, z + o.z + 1.1f); }
        }

        /// Two tracks in the street and the wire over them, along x or along z.
        protected void TramLine(float x0, float z0, float x1, float z1, float poles = 0)
        { rails.Add((new Vector2(x0, z0), new Vector2(x1, z1)));
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float a0 = alongX ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1), a1 = alongX ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1), c = alongX ? z0 : x0; var rail = M("#8E949A", 0.75f);
            for (float a = a0; a < a1 - 0.1f; a += 40)
            {
                float b = Mathf.Min(a1, a + 40), m = (a + b) / 2; var k = alongX ? K(m, c) : K(c, m); foreach (int t in new[] { -1, 1 }) { foreach (int e in new[] { -1, 1 }) { float o = c + t * 1.75f + e * 0.52f; k.Ground(rail, alongX ? L.R(a, o - 0.045f, b, o + 0.045f) : L.R(o - 0.045f, a, o + 0.045f, b), 0.07f, 1); } float w = c + t * 1.75f; k.Tube(iron, alongX ? P(a, 5.4f, w) : P(w, 5.4f, a), alongX ? P(b, 5.4f, w) : P(w, 5.4f, b), 0.018f, 3, false); }
                if (poles > 0) { foreach (int e in new[] { -1, 1 }) { float o = c + e * poles; k.Cyl(iron, alongX ? P(m, 0, o) : P(o, 0, m), 0.1f, 6.2f, 8, true, 0.5f, 0.07f); if (alongX) Solid(m - 0.1f, o - 0.1f, m + 0.1f, o + 0.1f); else Solid(o - 0.1f, m - 0.1f, o + 0.1f, m + 0.1f); } k.Tube(iron, alongX ? P(m, 5.9f, c - poles) : P(c - poles, 5.9f, m), alongX ? P(m, 5.9f, c + poles) : P(c + poles, 5.9f, m), 0.02f, 3, false); }
            }
        }

        /// A stop: a glass roof, a bench, and the line's sign.
        protected void TramStop(float x, float z, float yaw, string name, string hex)
        {
            var s = At(x, z, yaw); var k = K(x, z); foreach (int e in new[] { -1, 1 }) s.Box(k, steel, e * 2.4f - 0.05f, e * 2.4f + 0.05f, 0, 2.5f, 1.2f, 1.3f); s.Box(k, glass, -2.4f, 2.4f, 0.3f, 2.2f, 1.23f, 1.27f); s.Box(k, glass, -2.7f, 2.7f, 2.5f, 2.58f, -0.2f, 1.5f); s.Box(k, M(hex, 0.4f), -2.7f, 2.7f, 2.36f, 2.66f, -0.26f, -0.18f); Letters(s.W(0, 2.51f, -0.28f), yaw + 180, name, "#FFFFFF", 4.6f, 0.24f); s.Box(k, wood, -1.6f, 1.6f, 0.42f, 0.5f, 0.75f, 1.15f); foreach (int e in new[] { -1, 1 }) s.Box(k, steel, e * 1.3f - 0.03f, e * 1.3f + 0.03f, 0, 0.42f, 0.8f, 1.1f); s.Solid(-2.45f, 2.45f, 0.75f, 1.3f);
        }

        /// Rows of vines on their stakes up a slope, along x.
        protected void Vines(float x0, float z0, float x1, float z1, float row = 3.2f)
        {
            var leaf = M("#5E8A3A", 0.05f); var grape = M("#4A2A4E", 0.3f); for (float z = z0; z < z1; z += row) for (float x = x0; x < x1 - 1; x += 6)
            {
                float e = Mathf.Min(x1, x + 6); if (NearWay((x + e) / 2, z, 4)) continue; var a = G(x, z); var b = G(e, z); var k = K((x + e) / 2, z); k.Cyl(wood, a, 0.05f, 1.7f, 4); foreach (float y in new[] { 0.7f, 1.1f, 1.45f }) k.Tube(leaf, a + Vector3.up * y, b + Vector3.up * y, 0.2f + (1.5f - y) * 0.1f, 5, false); for (int i = 0; i < 3; i++) k.Dome(grape, Vector3.Lerp(a, b, 0.2f + i * 0.3f) + new Vector3(0, 0.62f, -0.24f), 0.07f, 0.16f, 5, 2);
            }
        }
    }
}
