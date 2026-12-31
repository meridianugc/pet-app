using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The cliff: fifty meters of what the mountain threw out, in stripes, with houses dug into the top of it, two harbors at the foot, donkey steps
    /// and a cable car between.
    public partial class Santorini
    {
        // ---------- Where the edge is open ----------

        static readonly (float at, float half)[] Openings = { (24, 1.3f), (460, 1.3f), (-52, 1.9f), (724, 1.9f), (300, 1.5f), (-212, 3) };
        static bool Gap(float z, float more = 0) { foreach (var (a, h) in Openings) if (Mathf.Abs(z - a) < h + more) return true; return false; }
        /// Rows of cave houses: from, to, how many.
        static readonly (float a, float b, int n)[] Rowed = { (-24, 176, 3), (440, 600, 4) };

        /// How far the cliff leans out from the edge, so deep down.
        static float Lean(float s, float deep)
        {
            float w = Mathf.Lerp(58, 41, Mathf.Max(Soft(-262, -240, s) * Soft(-24, -36, s), Soft(600, 612, s) * Soft(760, 736, s))), t = Mathf.Clamp01(deep / 48), o = w * Mathf.Pow(t, 1.55f), ledge = 1.6f * Mathf.Sin(deep * 0.9f + Mathf.Sin(s * 0.05f) * 2), rough = 2.4f * Mathf.Sin(s * 0.19f + deep * 0.2f) + 1.5f * Mathf.Sin(s * 0.47f - deep * 0.6f) + 2.6f * Mathf.Sin(s * 0.061f + deep * 0.05f);
            foreach (var (a, b, n) in Rowed) if (s > a - 0.1f && s < b + 0.1f) { if (deep < n * 5 - 0.1f) return -1; float f = (deep - n * 5) / (50 - n * 5); return Mathf.Lerp(8.4f * n - 0.6f, 62, Mathf.Pow(f, 1.1f)) + (ledge + rough * 0.6f) * Soft(0, 0.2f, f) * 0.7f; }
            return Mathf.Max(o * 0.5f, o + (ledge + rough) * Soft(0, 10, deep) * Soft(52, 40, deep));
        }
        Material Band(float s, float deep)
        {
            float d = deep + 1.6f * Mathf.Sin(s * 0.021f) + 0.9f * Mathf.Sin(s * 0.063f + 1); return d < 4.5f ? pumice : d < 7 ? ashG : d < 9 ? pumice : d < 13 ? lavaR : d < 16 ? ashD : d < 18.5f ? rock : d < 24 ? ashD : d < 27 ? lavaR : d < 29 ? ashG : d < 36 ? lava : d < 39 ? lavaR : lava;
        }
        /// A stack of rock standing in the sea: half as wide as it's long at the top, and how much wider at the foot.
        void Crag(float x, float z, float rx, float rz, float top, float foot, float seed)
        {
            const int N = 22; int m = Mathf.Max(3, Mathf.CeilToInt((top - Low + 2) / 2.5f)); Vector3 V(int i, int j) { float a = i % N * 2 * Mathf.PI / N, t = j / (float)m, w = foot * Mathf.Pow(t, 1.2f) + (1.1f * Mathf.Sin(a * 3 + seed + t * 4) + 0.8f * Mathf.Sin(a * 7 + t * 9 + seed) + 0.7f * Mathf.Sin(t * 26 + seed)) * Soft(0, 0.15f, t) * Mathf.Min(1, foot * 0.16f); return P(x + Mathf.Cos(a) * (rx + w), Mathf.Lerp(top, Low - 2, t), z + Mathf.Sin(a) * (rz + w)); }
            var k = K(x, z); for (int j = 0; j < m; j++) for (int i = 0; i < N; i++) k.Face(Band(seed * 9 + i * 1.5f, 8 + (top - Mathf.Lerp(top, Low - 2, (j + 0.5f) / m))), V(i, j + 1), V(i, j), V(i + 1, j), V(i + 1, j + 1), Vector2.one * 0.12f);
        }
        /// The inside of the caldera, seen from the water: along the west edge of the island and round the south end.
        IEnumerator Cliffs()
        {
            foreach (var r in sea) Sea(r, Low); yield return null;
            Vector3 V(bool west, float s, float d) { float o = west ? Lean(s, d) : Mathf.Lerp(0, 40, Mathf.Pow(d / 50, 1.3f)) + 2 * Mathf.Sin(s * 0.17f + d * 0.3f) * Soft(0, 10, d); return west ? P(Rim - o, -d, s) : P(s, -d, -888 + o); }
            foreach (bool west in new[] { true, false }) { float a = west ? -888 : -1000, b = west ? 792 : Rim; int n = 0; for (float s = a; s < b - 0.1f; s += 8) { float e = s + 8; for (float d = 0; d < 49.9f; d += 2.5f) { float t = d + 2.5f; var c = V(west, s + 4, d); var k = K(c.x - OX, c.z - OZ); k.Face(Band(west ? s : s + 1000, d + 1.2f), V(west, e, t), V(west, e, d), V(west, s, d), V(west, s, t), Vector2.one * 0.12f); } if (++n % 24 == 0) yield return null; } }
            // The wall along the edge: knee high, whitewashed every spring, warm until midnight.
            for (float z = -888; z < 791; z += 8) { bool town = z >= -232 && z < 740; var m = town ? whiteA : stone; float from = z; var k = K(Rim + 1, z + 4); foreach (var (at, half) in Openings) if (at + half > from && at - half < z + 8) { if (at - half > from + 0.05f) Low1(k, m, from, at - half); from = at + half; } if (from < z + 7.95f) Low1(k, m, from, z + 8); if (z % 160 == 0) yield return null; }
            for (float x = -1000; x < Rim - 1; x += 8) { B(K(x + 4, -889), stone, x, x + 8, -0.4f, 0.8f, -888.4f, -887.95f); Solid(x, -888.4f, x + 8, -888); }
            void Low1(Kit k, Material m, float a, float b) { B(k, m, Rim - 0.05f, Rim + 0.42f, -0.6f, 0.86f, a, b); Solid(Rim, a, Rim + 0.42f, b); }
        }

        // ---------- Cave houses ----------

        /// Rows of houses dug into the cliff, each one's terrace the roof of the one below: white fronts with a round top, blue doors, rooms like loaves of
        /// bread, plunge pools the size of a car. The numbers at the end say where the stair to each row comes down.
        IEnumerator Terraces(float z0, float z1, int rows, int seed, params float[] stairs)
        {
            const float D = 8.4f; string[] doors = { "#2B6FB4", "#8FB8D0", "#5E8A6E", "#8E3A32", "#2B6FB4", "#6E5A3E" };
            for (int j = 1; j <= rows; j++)
            {
                float xb = Rim - D * (j - 1), xo = xb - D, y = -5 * j, m = stairs[j - 1], next = j < rows ? stairs[j] : -9999; { var d = new Abroad.Deck { Name = "Cave houses", Half = D / 2 - 0.05f, Fill = true }; d.P.Add(P(xb - D / 2, y, z0 + 0.4f)); d.P.Add(P(xb - D / 2, y, z1 - 0.4f)); L.Decks.Add(d.Close()); }
                int c = 0; for (float z = z0; z < z1 - 0.1f; z += 8, c++)
                {
                    var k = K(xb - 4, z + 4); B(k, whiteA, xo, xb + 0.3f, y - 0.6f, y, z, z + 8, true); k.Ground(flag, L.R(xo, z, xb, z + 8), y + 0.012f, 0.4f); B(k, whiteA, xb - 0.02f, xb + 0.4f, y, y + 5 - 0.6f, z, z + 8);
                    // The edge, with its wall; under the last row the wall goes on down to the rock.
                    void Edge(float a, float b) { if (b - a < 0.05f) return; B(k, whiteA, xo - 0.02f, xo + 0.36f, y, y + 0.92f, a, b); Solid(xo, a, xo + 0.36f, b); } if (next > z - 2 && next < z + 10) { Edge(z, Mathf.Clamp(next - 1.3f, z, z + 8)); Edge(Mathf.Clamp(next + 1.3f, z, z + 8), z + 8); } else Edge(z, z + 8); if (j == rows) B(k, whiteA, xo, xo + 0.4f, y - 8, y, z, z + 8);
                    int h = seed + j * 31 + c * 7; var paint = M(doors[h % 6], 0.35f); var s = SiteAt(xb, y, z + 4, 90); bool stair = z + 8 > m - 1.6f && z < m + 10.6f, mouth = z + 8 > next - 2 && z < next + 2; if (stair) continue;
                    if (c % 2 == 1)
                    {
                        // A room that sticks out of the rock.
                        float w = 2.9f, f = 3.7f, hh = 2.9f; s.Box(k, whiteA, -w, w, 0, hh, -f, 0); s.Solid(-w, w, -f, 0); var fr = s.In(0, 0, -f); if (h % 5 == 0) { k.Cyl(whiteA, s.W(0, hh, -f / 2), 1.7f, 0.5f, 16); k.Dome(blueA, s.W(0, hh + 0.5f, -f / 2), 1.76f, 1.5f, 18, 7); s.Box(k, white, -0.04f, 0.04f, hh + 1.95f, hh + 2.6f, -f / 2 - 0.04f, -f / 2 + 0.04f); s.Box(k, white, -0.2f, 0.2f, hh + 2.25f, hh + 2.33f, -f / 2 - 0.04f, -f / 2 + 0.04f); } else Vault(k, whiteA, s, -w, w, hh, 1.1f, -f, 0, 10);
                        Opening(k, fr, -0.8f, 0.02f, 0.95f, 2.05f, true, whiteA, paint, 0.12f); Opening(k, fr, 1.2f, 1, 0.8f, 1, true, whiteA, glass, 0.12f); s.Box(k, warm, -2.4f, -2.2f, 1.9f, 2.15f, -f - 0.12f, -f); if (h % 3 == 0) Bougainvillea(k, s.W(2.6f, 0, -f - 0.3f), 2.8f, h); k.Cyl(terra, s.W(2, 0, -f - 0.5f), 0.22f, 0.4f, 9, true, 0.5f, 0.3f); k.Dome(h % 2 == 0 ? boug : pine, s.W(2, 0.4f, -f - 0.5f), 0.36f, 0.45f, 8, 3);
                    }
                    else
                    {
                        Opening(k, s, 0, 0.02f, 1.3f, 2.5f, true, blueA == paint ? white : whiteA, paint, 0.14f); foreach (int e in new[] { -1, 1 }) { Opening(k, s, e * 1.7f, 0.9f, 0.8f, 1.2f, true, whiteA, glass, 0.12f); } s.Box(k, whiteA, -3.4f, -2.8f, 0, 0.45f, -0.6f, 0); if (h % 2 == 0) Bougainvillea(k, s.W(3.3f, 0, -0.3f), 3.4f, h);
                        if (mouth) continue; if (h % 3 == 1) { var a = SiteAt(xo + 2.6f, y, z + 4, 90); foreach (var (u0, u1, v0, v1) in new[] { (-2.6f, 2.6f, -1.6f, -1.3f), (-2.6f, 2.6f, 1.3f, 1.6f), (-2.6f, -2.3f, -1.3f, 1.3f), (2.3f, 2.6f, -1.3f, 1.3f) }) a.Box(k, whiteA, u0, u1, 0, 0.5f, v0, v1); k.Ground(M("#48C0D8", 0.9f), L.R(xo + 1.3f, z + 1.7f, xo + 3.9f, z + 6.3f), y + 0.4f, 0.3f); a.Solid(-2.6f, 2.6f, -1.6f, 1.6f); }
                        else { var a = SiteAt(xo + 2.4f, y, z + 4, 90); foreach (int e in new[] { -1, 1 }) { a.Box(k, teak, e * 1.3f - 0.35f, e * 1.3f + 0.35f, 0.24f, 0.32f, -0.9f, 0.9f); a.Box(k, cream, e * 1.3f - 0.32f, e * 1.3f + 0.32f, 0.32f, 0.42f, -0.88f, 0.4f); k.Box(cream, a.W(e * 1.3f, 0.6f, 0.75f), new Vector3(0.64f, 0.62f, 0.1f), Quaternion.Euler(24, 90, 0), Vector2.one, true, true); a.Solid(e * 1.3f - 0.35f, e * 1.3f + 0.35f, -0.9f, 0.9f); } k.Cyl(oak, a.W(0, 0, 0), 0.05f, 2.3f, 6); k.Cyl(h % 2 == 0 ? cream : straw2, a.W(0, 2, 0), 1.5f, 0.5f, 12, false, 0.5f, 0.06f); if (h % 4 == 0) Someone(xo + 1, y + 0.02f, z + 7, 270); }
                    }
                    if (c % 7 == 3) Cat(xo + 0.18f, y + 0.94f, z + 2, h * 40, h);
                }
                foreach (float z in new[] { z0, z1 }) { float a = z == z0 ? z : z - 0.4f; B(K(xb - 4, z), whiteA, xo, xb, y - 7, y + 1, a, a + 0.4f); Solid(xo, a, xb, a + 0.4f); }
                yield return null;
            }
            for (int j = 1; j <= rows; j++) { float xb = Rim - D * (j - 1), m = stairs[j - 1], y = -5 * j; Steps("Cave steps", 1, flag, 5, xb + 0.6f, y + 5, m, xb - 1.15f, y + 5, m, xb - 1.15f, y, m + 8.4f); }
        }

        /// Stairs built up solid from below with a white wall down both sides: x, height, z for every corner. The way must turn by right angles.
        protected void Steps(string name, float half, Material tread, float deep, params float[] xyz)
        {
            var way = new List<Vector3>(); for (int i = 0; i + 2 < xyz.Length; i += 3) way.Add(new Vector3(xyz[i], xyz[i + 1], xyz[i + 2])); var dk = new Abroad.Deck { Name = name, Half = half - 0.12f, Fill = true }; foreach (var p in way) dk.P.Add(P(p.x, p.y, p.z)); L.Decks.Add(dk.Close());
            for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector3 a = way[i], b = way[i + 1], f = b - a; float up = f.y; f.y = 0; float len = f.magnitude; f /= len; var o = new Vector3(f.z, 0, -f.x); bool first = i == 0, last = i + 2 == way.Count; float from = first ? 0 : half, to = last ? len : len - half; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(up) / 0.2f)); if (n == 1) n = Mathf.Max(1, Mathf.RoundToInt(len / 4)); float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                for (int j = 0; j < n; j++) { float t = (j + 0.5f) / n; var c = a + f * (len * t); float top = a.y + up * (up < 0 ? t - 0.5f / n : t + 0.5f / n) - (up < 0 ? 0.08f : 0.12f); if (Mathf.Abs(up) < 0.01f) top = a.y; K(c.x, c.z).Box(tread, P(c.x, top - deep / 2, c.z), new Vector3(half * 2 - 0.02f, deep, len / n + 0.02f), yaw, 0.4f, true, true); }
                int m = Mathf.Max(1, Mathf.CeilToInt((to - from) / 2.4f)); for (int j = 0; j < m; j++) foreach (int e in new[] { -1, 1 })
                {
                    float s0 = Mathf.Lerp(from, to, j / (float)m), s1 = Mathf.Lerp(from, to, (j + 1f) / m); Vector3 p = a + f * s0 + o * e * half, q = a + f * s1 + o * e * half; float yp = a.y + up * s0 / len, yq = a.y + up * s1 / len, w = 0.14f; var k = K((p.x + q.x) / 2, (p.z + q.z) / 2); var g = o * w; Vector3 A(Vector3 at, float h, int side) => P(at.x + g.x * side, h, at.z + g.z * side);
                    k.Face(whiteA, A(p, yp + 0.95f, -1), A(q, yq + 0.95f, -1), A(q, yq + 0.95f, 1), A(p, yp + 0.95f, 1), Vector2.one * 0.5f); k.Face(whiteA, A(p, yp - 0.5f - deep * 0.5f, 1), A(p, yp + 0.95f, 1), A(q, yq + 0.95f, 1), A(q, yq - 0.5f - deep * 0.5f, 1), Vector2.one * 0.5f); k.Face(whiteA, A(q, yq - 0.5f - deep * 0.5f, -1), A(q, yq + 0.95f, -1), A(p, yp + 0.95f, -1), A(p, yp - 0.5f - deep * 0.5f, -1), Vector2.one * 0.5f);
                    foreach (var (at, h, t) in new[] { (p, yp, 1), (q, yq, -1) }) { if (t > 0 && j > 0 || t < 0 && j + 1 < m) continue; Vector3 l = A(at, h - 0.5f, t), r = A(at, h - 0.5f, -t); k.Face(whiteA, l, l + Vector3.up * 1.45f, r + Vector3.up * 1.45f, r, Vector2.one * 0.5f); }
                    var u = P(0, 0, 0); Vector3 x0 = A(p, 0, -1) - u, x1 = A(q, 0, 1) - u; Solid(Mathf.Min(x0.x, x1.x), Mathf.Min(x0.z, x1.z), Mathf.Max(x0.x, x1.x), Mathf.Max(x0.z, x1.z));
                }
                if (last) continue; var c2 = b; var next = way[i + 2] - b; next.y = 0; next.Normalize(); { var k = K(c2.x, c2.z); B(k, tread, c2.x - half, c2.x + half, c2.y - deep, c2.y, c2.z - half, c2.z + half, true); foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { if (Vector3.Dot(d, next) > 0.9f || Vector3.Dot(d, -f) > 0.9f) continue; float w = half + 0.14f; bool ew = Mathf.Abs(d.x) > 0.5f; float px = c2.x + d.x * half, pz = c2.z + d.z * half; float ax = ew ? px - 0.14f : px - w, bx = ew ? px + 0.14f : px + w, az = ew ? pz - w : pz - 0.14f, bz = ew ? pz + w : pz + 0.14f; B(k, whiteA, ax, bx, c2.y - deep, c2.y + 0.95f, az, bz, true); Solid(ax, az, bx, bz); } }
            }
        }

        // ---------- The old port ----------

        /// The edge of a quay down at the water: big stones, a kerb, rings to tie up to.
        void Kerb(float x0, float z0, float x1, float z1)
        {
            bool ew = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = ew ? x1 - x0 : z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / 8)); for (int i = 0; i < n; i++) { float a = i * len / n, b = (i + 1) * len / n, x = x0 + (ew ? (a + b) / 2 : 0), z = z0 + (ew ? 0 : (a + b) / 2); var k = K(x, z); if (ew) B(k, stone, x0 + a, x0 + b, Low - 1.4f - Raise, Quay + 0.14f - Raise, z - 0.35f, z + 0.35f, false); else B(k, stone, x - 0.35f, x + 0.35f, Low - 1.4f - Raise, Quay + 0.14f - Raise, z0 + a, z0 + b, false); if (i % 2 == 0) k.Cyl(iron, P(x, Quay + 0.14f - Raise, z), 0.14f, 0.36f, 8, true, 0.5f, 0.18f); }
        }
        void Houses(float x0, float x1, float z0, float z1, int seed) { int i = seed; for (float z = z0; z < z1 - 6; z += 10, i++) if (!(z > -222 && z < -202)) House(x0, z, x1, z + 9.6f, "santorini", 1 + i * 3 % 3, 9700 + i, 4 | (i % 2 == 0 ? 1 : 2), i % 5, true); }
        IEnumerator OldPort()
        {
            foreach (var (a, b) in new[] { (Old.yMin, Old.yMin + 96), (Old.yMin + 96, Old.yMax) }) K(-472, (a + b) / 2).Ground(flag, L.R(Old.xMin, a, Old.xMax, b), Quay + 0.014f, 0.4f);
            Raise = Quay; try
            {
                Kerb(Old.xMin, Old.yMin, Old.xMin, Old.yMax); Kerb(Old.xMin, Old.yMin, Old.xMax, Old.yMin); Kerb(Old.xMin, Old.yMax, Old.xMax, Old.yMax); Houses(-458, -448, -196, -84, 0); yield return null;
                Cafes(-466, -186, -466, -110, 6, "#2B6FB4"); for (int i = 0; i < 6; i++) Town.EuroLamp(L, P(-500, 0, -222 + i * 34), 1, 90); foreach (var (z, c) in new[] { (-140f, "#F4F1E8"), (-126, "#F2C230"), (-196, "#2B6FB4") }) Stand(-478, z, 90, c, (int)-z);
                // Donkeys. They know the way, the price, and exactly what you weigh.
                { var k = K(-476, -62); for (int i = 0; i < 5; i++) { float x = -484 + i * 3.6f; Town.Horse(k, P(x, 0, -58), i * 13 % 40 - 20, new[] { "#6E5A4A", "#8E8478", "#4E4038" }[i % 3], i % 2 == 0, i); Solid(x - 0.5f, -59.2f, x + 0.5f, -56.8f); } B(k, oak, -487, -466, 0.9f, 1.02f, -55.4f, -55.2f, true); for (int i = 0; i < 8; i++) k.Cyl(oak, P(-487 + i * 3, 0, -55.3f), 0.07f, 1.1f, 6); Solid(-487, -55.5f, -466, -55.1f); Someone(-479, 0.03f, -63, 30); B(k, stone, -488, -486, 0, 0.7f, -62, -58); K(-487, -60).Ground(water, L.R(-487.8f, -61.8f, -486.2f, -58.2f), Quay + 0.72f, 0.3f); Solid(-488, -62, -486, -58); }
                foreach (var (x, z, y) in new[] { (-486f, -120f, 270f), (-492, -160, 270), (-480, -200, 90), (-496, -90, 250) }) Someone(x, 0.03f, z, y); for (int i = 0; i < 4; i++) Cat(-470 - i * 5, 0.03f, -100 + i * 9, i * 80, i); Stroll(-494, -220, -494, -70); Stroll(-486, -80, -486, -196); Trees(Town.EuroPlant.Pine, 7, -444.6f, -78, -444.6f, -70);
            }
            finally { Raise = 0; }
            yield return null; foreach (var (z, h) in new[] { (-60f, "#2B6FB4"), (-76, "#F2C230"), (-188, "#C8462E"), (-204, "#F4F1E8") }) Smack(-510, Low, z, 4 + z % 7, h, "#F4F6F7"); { var k = K(-512, -224); Town.EuroYacht(k, P(-514, Low, -224), 90, false); Town.EuroRowboat(k, P(-508.4f, Low, -170), 8, "#F4F1E8"); }
            // The way up: six hundred steps and the donkeys use them too.
            Steps("Donkey steps", 1.9f, cobble, 6, -398.6f, 0, -52, -407, 0, -52, -407, -7.7f, -96, -415, -7.7f, -96, -415, -15.4f, -52, -423, -15.4f, -52, -423, -23.1f, -96, -431, -23.1f, -96, -431, -30.8f, -52, -439, -30.8f, -52, -439, -38.6f, -96, -447, -38.6f, -96, -447, Quay, -48, -452, Quay, -48); { var k = K(-407, -52); Town.Horse(k, P(-406.6f, 0, -51.6f), 100, "#6E5A4A", false, 9); }
            yield return null;
            // The cable car, on stilts over the drop.
            SlopeLine(cable, blueA, oak); for (float s = 14; s < cable.Len - 8; s += 9) { float x = -470 + s, y = cable.Rise(s), g = x < -441 ? Quay : -48 * Mathf.Pow(Mathf.Clamp01((Rim - x) / 41), 0.645f) - 1; if (y - g < 1) continue; var k = K(x, -212); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(x, g, -212 + e * 2.6f), P(x, y, -212 + e * 1.6f), 0.18f, 7); } k.Tube(steel, P(x, y - 0.2f, -214), P(x, y - 0.2f, -210), 0.16f, 6); k.Tube(steel, P(x, g, -214.6f), P(x, y - 0.4f, -210.6f), 0.07f, 5); }
            { var k = K(-452, -212); for (float s = 13; s < 29; s += 4) { float x = -470 + s, y = cable.Rise(s) - 0.05f; B(k, stone, x, x + 4.05f, Quay, y, -213.9f, -210.1f); } Solid(-457, -214, -440, -210); } { var s = SiteAt(-393, 0, -204.6f, 0); }
            On(SiteAt(-384.6f, 0, -212, 90), 0, 3.4f, -0.1f, "ΤΕΛΕΦΕΡΙΚ", "#2B6FB4", 5, 0.7f); { var k = K(-383, -212); B(k, whiteA, -384.5f, -376, 0, 4.4f, -217, -207); Solid(-384.5f, -217, -376, -207); var d = High(-384.5f, -217, -376, -207, 4.4f, 0.5f); Ladder(-380, -206.98f, 0, 4.4f, d); var s = SiteAt(-384.5f, 0, -212, 90); Opening(k, s, -2.4f, 1, 1.6f, 1.2f, true, whiteA, glass, 0.12f); Opening(k, s, 2.4f, 0.05f, 1.2f, 2.2f, true, whiteA, blueA, 0.12f); built.Add(Rect.MinMaxRect(-400, -222, -374, -202)); }
        }

        // ---------- Ammoudi ----------

        public static readonly Vector3 DiveTop = S3(-509.4f, Low + 9, 668), DiveFoot = S3(-503, Quay, 668);
        IEnumerator Ammoudi()
        {
            K(-472, 672).Ground(flag, L.R(Ammo.xMin, Ammo.yMin, Ammo.xMax, Ammo.yMax), Quay + 0.014f, 0.4f);
            Raise = Quay; try
            {
                Kerb(Ammo.xMin, Ammo.yMin, Ammo.xMin, 661); Kerb(Ammo.xMin, 675, Ammo.xMin, Ammo.yMax); Kerb(Ammo.xMin, Ammo.yMin, Ammo.xMax, Ammo.yMin); Kerb(Ammo.xMin, Ammo.yMax, Ammo.xMax, Ammo.yMax); Houses(-458, -448, 620, 676, 20); Cafes(-470, 624, -470, 668, 5, "#F4F1E8"); Cafes(-484, 628, -484, 652, 3, "#C8462E"); yield return null;
                // Octopus on a line, nets in heaps, lobster pots.
                var k = K(-490, 690); foreach (float z in new[] { 684f, 694 }) { k.Cyl(oak, P(-490, 0, z), 0.07f, 2.2f, 6); SolidPoly(-490, z, 0.12f, 5, 0); } k.Tube(iron, P(-490, 2.1f, 684), P(-490, 2.1f, 694), 0.02f, 4); for (int i = 0; i < 8; i++) { var a = P(-490, 2.1f, 685 + i * 1.1f); k.Tube(rose, a, a + Vector3.down * 0.4f, 0.07f, 5); for (int t = 0; t < 4; t++) k.Tube(rose, a + Vector3.down * 0.4f, a + new Vector3(Mathf.Cos(t * 1.6f) * 0.13f, -1, Mathf.Sin(t * 1.6f) * 0.13f), 0.03f, 4, true, 0.01f); } for (int i = 0; i < 5; i++) { k.Dome(M(i % 2 == 0 ? "#F2C230" : "#C97A3E", 0.1f), P(-497 + i * 3.2f, 0, 702), 1.1f, 0.5f, 9, 3); SolidPoly(-497 + i * 3.2f, 702, 0.9f, 7, 0); }
                for (int i = 0; i < 4; i++) Town.EuroLamp(L, P(-500, 0, 624 + i * 30), 1, 90); foreach (var (x, z, y) in new[] { (-488f, 688f, 90f), (-496, 640, 270), (-478, 700, 180) }) Someone(x, 0.03f, z, y); for (int i = 0; i < 5; i++) Cat(-487 + i % 2 * 3, 0.03f, 684 + i * 2.6f, i * 70, i); Stroll(-494, 624, -494, 656); Stroll(-478, 716, -478, 680);
            }
            finally { Raise = 0; }
            // The rock everyone jumps off, with steps somebody cut before there were lawyers.
            { var k = K(-509, 668); Crag(-509.6f, 668, 3, 2.4f, Low + 8.97f, 3, 60); B(k, lava, -512.6f, -506.6f, Low - 2, Low + 8.9f, 665.6f, 670.4f, true); k.Ground(lavaR, L.R(-512.6f, 665.6f, -506.6f, 670.4f), Low + 9, 0.2f); Steps("The jumping rock", 1.1f, ashD, 5, -501.6f, Quay, 672, -505.4f, Quay, 672, -505.4f, Low + 9, 662.6f, -509, Low + 9, 662.6f, -509, Low + 9, 666); var dk = new Abroad.Deck { Name = "The jumping rock", Half = 2.2f, Fill = true }; dk.P.Add(P(-512.4f, Low + 9, 668)); dk.P.Add(P(-506.8f, Low + 9, 668)); L.Decks.Add(dk.Close()); }
            foreach (var (z, h) in new[] { (630f, "#C8462E"), (646, "#2B6FB4"), (694, "#F4F1E8"), (712, "#4E9E78") }) Smack(-510, Low, z, 3 + z % 5, h, "#F4F6F7"); yield return null;
            Steps("Three hundred steps", 1.9f, cobble, 6, -398.6f, 0, 724, -407, 0, 724, -407, -7.7f, 680, -415, -7.7f, 680, -415, -15.4f, 724, -423, -15.4f, 724, -423, -23.1f, 680, -431, -23.1f, 680, -431, -30.8f, 724, -439, -30.8f, 724, -439, -38.6f, 680, -447, -38.6f, 680, -447, Quay, 722, -452, Quay, 722);
        }
    }
}
