using UnityEngine;

namespace PocketPet
{
    /// The pool deck, the sauna, the showers and the gym on the towers' amenity floors, and the wall
    /// cupboards and showers of the apartments above them.
    public partial class Town
    {
        public static partial class Fit
        {
            static readonly string[] Towels = { "#F3EFE6", "#CFE0DC", "#E9DCC6", "#DDE6EA" };

            /// A towel rolled up tight, its end showing the spiral. It lies along z.
            static void RolledTowel(Pen p, float x, float y, float z, float r, float len, int seed)
            {
                var m = Cloth(Towels[Mathf.Abs(seed) % 4]); p.Tube(m, V(x, y, z - len / 2), V(x, y, z + len / 2), r, 14);
foreach (var (q, up) in new[] { (0.74f, 0.0014f), (0.5f, 0.0026f), (0.28f, 0.0038f) }) p.Tube(q == 0.5f ? m : Pt("#CFC8BA", 0.1f), V(x, y, z - len / 2 - up), V(x, y, z), r * q, 12);
            }

            /// A teak lounger with a cushion, the back tilted up, and a folded towel at the foot. The feet point at the front.
            static void SunLounger(Pen p, float w, float h, float d, int seed)
            {
                var teak = Sf("timber", "#A9764A"); var pad = Cloth("#F1ECE0"); var pipe = Cloth(Look.Accent); const float y = 0.3f; float hinge = d * 0.14f;
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(teak, e * (w / 2 - 0.025f), y, 0, 0.05f, 0.07f, d, true); foreach (var z in new[] { -d * 0.42f, d * 0.3f }) p.Box(teak, e * (w / 2 - 0.03f), y / 2, z, 0.06f, y, 0.07f);
                    p.Tube(Dark, V(e * (w / 2 - 0.02f), 0.07f, d * 0.42f), V(e * (w / 2 + 0.03f), 0.07f, d * 0.42f), 0.07f, 16);
                }
                for (int i = 0; i < 9; i++) p.Box(teak, 0, y + 0.02f, -d / 2 + 0.06f + i * (d / 2 + hinge - 0.08f) / 8, w - 0.1f, 0.022f, 0.08f, true);
                for (int i = 0; i < 3; i++) { float z = -d / 2 + (d / 2 + hinge) * (i + 0.5f) / 3; Soft(p, pad, 0, y + 0.08f, z, w - 0.09f, 0.09f, (d / 2 + hinge) / 3 - 0.012f, 0.035f); p.Box(pipe, 0, y + 0.08f, z + (d / 2 + hinge) / 6, w - 0.1f, 0.03f, 0.008f, true); }
                var b = Lean(p, 0, y + 0.02f, hinge, 0, -42); float len = d * 0.42f; foreach (int e in new[] { -1, 1 }) b.Box(teak, e * (w / 2 - 0.06f), 0, len / 2, 0.045f, 0.045f, len, true);
                for (int i = 0; i < 2; i++) Soft(b, pad, 0, 0.07f, len * (i * 0.5f + 0.25f), w - 0.09f, 0.09f, len / 2 - 0.01f, 0.035f); Soft(b, pipe, 0, 0.14f, len * 0.86f, w * 0.62f, 0.08f, 0.17f, 0.035f);
                p.Box(Cloth(Towels[seed % 4]), 0, y + 0.145f, -d * 0.36f, w * 0.52f, 0.05f, 0.3f); p.Box(pipe, 0, y + 0.172f, -d * 0.4f, w * 0.52f, 0.004f, 0.03f);
            }

            /// Two chrome rails that curl over the edge, with steps going down into the water. The pool is at the front.
            static void PoolLadder(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 })
                {
                    float x = e * w / 2; Vector3 last = V(x, 0, 0.42f); p.Cyl(Nickel, x, 0, 0.42f, 0.05f, 0.02f, 16);
                    for (int i = 0; i <= 9; i++) { float a = Mathf.PI * i / 9; var q = V(x, 0.52f + Mathf.Sin(a) * 0.32f, 0.15f + Mathf.Cos(a) * 0.27f); p.Tube(Nickel, last, q, 0.021f, 9); last = q; }
                    p.Tube(Nickel, last, V(x, -0.95f, -0.12f), 0.021f, 9);
                }
                for (int i = 0; i < 3; i++) { p.Box(Nickel, 0, -0.25f - i * 0.28f, -0.12f, w, 0.03f, 0.1f, true); p.Box(White, 0, -0.233f - i * 0.28f, -0.12f, w * 0.8f, 0.006f, 0.08f); }
            }

            /// A line of floats strung along x.
            static void LaneRope(Pen p, float w, float h, float d, int seed)
            {
                int n = Mathf.RoundToInt(w / 0.3f); float s = w / n; var a = Pt("#D8402F", 0.45f); var b = Pt("#F5F5F1", 0.45f); p.Tube(Dark, V(-w / 2, 0, 0), V(w / 2, 0, 0), 0.008f, 5);
                for (int i = 0; i < n; i++) { float x = -w / 2 + s * (i + 0.5f); p.Tube((i < 5 || i >= n - 5 ? 0 : i / 2) % 2 == 0 ? a : b, V(x - s * 0.44f, 0, 0), V(x + s * 0.44f, 0, 0), 0.052f, 10); }
            }

            /// A racing block with a sloped grippy top and its lane number. The swimmer looks out of the front.
            static void StartBlock(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Steel, 0, h * 0.42f, 0.08f, w * 0.5f, h * 0.84f, d * 0.4f); p.Box(Dark, 0, 0.02f, 0.08f, w * 0.7f, 0.04f, d * 0.6f); var t = Lean(p, 0, h * 0.9f, 0, 0, -8); Soft(t, Pt("#F2F2EE", 0.5f), 0, 0, 0, w, 0.07f, d, 0.02f); t.Box(Sf("concrete", "#3C6E8E"), 0, 0.037f, 0, w * 0.88f, 0.004f, d * 0.88f);
                p.Box(Pt("#20639B", 0.5f), 0, h * 0.5f, 0.08f + d * 0.2f + 0.004f, w * 0.44f, w * 0.44f, 0.006f, true); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * w * 0.38f, h * 0.55f, -d * 0.3f), V(e * w * 0.38f, h * 0.86f, -d * 0.36f), 0.014f, 8); p.Tube(Nickel, V(-w * 0.38f, h * 0.55f, -d * 0.3f), V(w * 0.38f, h * 0.55f, -d * 0.3f), 0.014f, 8);
            }

            /// An oak shelf of rolled and folded towels, with bottles of cream and a plant on top.
            static void TowelShelf(Pen p, float w, float h, float d, int seed)
            {
                var oak = Sf("timber", "#B08A5E"); foreach (int e in new[] { -1, 1 }) p.Box(oak, e * (w / 2 - 0.02f), h / 2, 0, 0.04f, h, d, true); p.Box(oak, 0, h / 2, d / 2 - 0.01f, w, h, 0.02f, true); int rows = Mathf.Max(2, Mathf.RoundToInt(h / 0.42f)); float step = (h - 0.08f) / rows;
                for (int r = 0; r <= rows; r++) p.Box(oak, 0, 0.06f + r * step, 0, w - 0.04f, 0.035f, d, true);
                for (int r = 0; r < rows; r++)
                {
                    float y = 0.08f + r * step;
                    if ((r + seed) % 2 == 0) { int n = Mathf.FloorToInt((w - 0.12f) / 0.17f); for (int i = 0; i < n; i++) { float x = -w / 2 + 0.06f + (w - 0.12f) * (i + 0.5f) / n; RolledTowel(p, x, y + 0.075f, 0, 0.074f, d - 0.05f, seed + r); if (i < n - 1) RolledTowel(p, x + (w - 0.12f) / n / 2, y + 0.2f, 0, 0.074f, d - 0.05f, seed + r + (i % 3 == 0 ? 1 : 0)); } }
                    else { int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.42f)); for (int i = 0; i < n; i++) for (int q = 0; q < 4 - (i + r) % 2; q++) Soft(p, Cloth(Towels[(i + r + seed) % 4]), -w / 2 + 0.06f + (w - 0.12f) * (i + 0.5f) / n, y + 0.035f + q * 0.062f, 0, (w - 0.12f) / n - 0.05f, 0.06f, d - 0.06f, 0.025f); }
                }
                for (int i = 0; i < 3; i++) p.Cyl(Pt(i == 1 ? "#6E8F7C" : "#E9E2D2", 0.5f), -w * 0.3f + i * 0.09f, h + 0.02f, 0, 0.032f, 0.16f + i % 2 * 0.04f, 12);
            }

            /// Bathrobes on brass hooks. Back at z = 0.
            static void RobeHooks(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Sf("timber", "#8A6442"), 0, h - 0.06f, -0.012f, w, 0.12f, 0.024f, true); int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.36f));
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f) / n; p.Tube(Brass, V(x, h - 0.06f, -0.02f), V(x, h - 0.05f, -0.09f), 0.01f, 8); p.Ball(Brass, x, h - 0.05f, -0.09f, 0.016f, 8); if ((i + seed) % 4 == 3) continue;
                    var m = Cloth(Towels[(i + seed) % 4]); for (int f = -2; f <= 2; f++) p.Box(m, x + f * 0.045f, h - 0.62f + Mathf.Abs(f) * 0.012f, -0.05f - (f & 1) * 0.022f, 0.05f, 1.06f - Mathf.Abs(f) * 0.05f, 0.04f, true); Soft(p, m, x, h - 0.14f, -0.07f, 0.22f, 0.12f, 0.08f, 0.03f); p.Box(m, x, h - 0.6f, -0.1f, 0.24f, 0.05f, 0.012f, true);
                }
            }

            /// Two tiers of cedar slats to sit on. The front is the lower one.
            static void SaunaBench(Pen p, float w, float h, float d, int seed)
            {
                var cedar = Sf("timber", "#C2885A"); var dim = Sf("timber", "#8E5E3C");
                for (int t = 0; t < 2; t++)
                {
                    float y = h * (t + 1) / 2, z0 = t == 0 ? -d / 2 : 0, dp = d / 2; int n = 5; for (int i = 0; i < n; i++) p.Box(cedar, 0, y - 0.02f, z0 + dp * (i + 0.5f) / n, w, 0.035f, dp / n - 0.014f, true);
                    p.Box(cedar, 0, y - 0.07f, z0 + 0.02f, w, 0.08f, 0.03f, true); int legs = Mathf.Max(2, Mathf.RoundToInt(w / 0.9f)); for (int i = 0; i <= legs; i++) p.Box(dim, -w / 2 + 0.05f + (w - 0.1f) * i / legs, (y - 0.04f) / 2, z0 + 0.06f, 0.07f, y - 0.04f, 0.05f);
                    for (int i = 0; i < 3; i++) p.Box(dim, 0, y - 0.12f - i * 0.11f, z0 + 0.05f, w, 0.05f, 0.015f, true);
                }
                p.Box(Glow("#FFB56A"), 0, h - 0.1f, 0.04f, w - 0.1f, 0.012f, 0.01f, true); p.K.Cyl(cedar, p.P(w * 0.3f, h / 2, -d * 0.25f), 0.11f, 0.2f, 16, true, 0.5f, 0.13f); p.Tube(dim, V(w * 0.3f, h / 2 + 0.16f, -d * 0.25f), V(w * 0.3f + 0.24f, h / 2 + 0.34f, -d * 0.25f), 0.012f, 7);
            }

            /// A sauna stove heaped with stones behind a cedar guard rail.
            static void SaunaStove(Pen p, float w, float h, float d, int seed)
            {
                float b = h * 0.62f, g = w * 0.36f; Soft(p, Pt("#2A2D31", 0.5f), 0, b / 2 + 0.05f, 0, g * 2, b, g * 2, 0.03f); for (int i = 0; i < 5; i++) p.Box(Dark, 0, 0.16f + i * 0.09f, -g - 0.003f, g * 1.5f, 0.03f, 0.006f, true); p.Box(Glow("#FF7A33"), 0, 0.13f, -g - 0.004f, g * 1.3f, 0.02f, 0.004f, true);
                var rng = new System.Random(seed * 7 + 5); float R() => (float)rng.NextDouble(); for (int i = 0; i < 34; i++) { float a = R() * 6.28f, q = Mathf.Sqrt(R()) * g * 0.95f; p.Ball(Pt(i % 3 == 0 ? "#5E5A57" : i % 3 == 1 ? "#77716B" : "#494645", 0.15f), Mathf.Cos(a) * q, b + 0.03f + (1 - q / g) * R() * 0.14f, Mathf.Sin(a) * q, 0.045f + R() * 0.03f, 7); }
                var cedar = Sf("timber", "#C2885A"); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(cedar, e * (w / 2 - 0.025f), h * 0.42f, f * (d / 2 - 0.025f), 0.05f, h * 0.84f, 0.05f); foreach (var y in new[] { h * 0.45f, h * 0.8f }) foreach (int e in new[] { -1, 1 }) { p.Box(cedar, 0, y, e * (d / 2 - 0.02f), w, 0.06f, 0.03f, true); p.Box(cedar, e * (w / 2 - 0.02f), y, 0, 0.03f, 0.06f, d - 0.08f, true); }
            }

            /// A walk-in shower: a stone tray, a tiled back, a rain head, a hand shower and one glass side. The front is open.
            static void Shower(Pen p, float w, float h, float d, int seed)
            {
                var stone = Sf("slabs", "#6F7472"); p.Box(stone, 0, 0.02f, 0, w, 0.04f, d); p.Box(Dark, 0, 0.042f, 0.05f, 0.3f, 0.004f, 0.05f); p.Box(Nickel, 0, 0.045f, 0.05f, 0.27f, 0.003f, 0.03f); p.Box(Sf("mosaic", "#9DB9B4"), 0, h / 2, d / 2 - 0.012f, w, h, 0.024f, true);
                float z = d / 2 - 0.05f; p.Tube(Nickel, V(0, 1.0f, z), V(0, h - 0.12f, z), 0.012f, 9); p.Tube(Nickel, V(0, h - 0.12f, z), V(0, h - 0.1f, 0.02f), 0.012f, 9); p.Tube(Nickel, V(0, h - 0.1f, 0.02f), V(0, h - 0.17f, 0.02f), 0.01f, 8); p.Cyl(Nickel, 0, h - 0.19f, 0.02f, 0.15f, 0.02f, 26);
                p.Tube(Nickel, V(-0.13f, 1.05f, z - 0.02f), V(0.13f, 1.05f, z - 0.02f), 0.026f, 12); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * 0.13f, 1.05f, z - 0.02f), V(e * 0.17f, 1.05f, z - 0.02f), 0.032f, 12); p.Tube(Nickel, V(0.09f, 1.45f, z), V(0.09f, 1.62f, z - 0.08f), 0.016f, 9); p.Tube(Nickel, V(0.1f, 1.05f, z), V(0.16f, 1.25f, z - 0.03f), 0.006f, 6); p.Tube(Nickel, V(0.16f, 1.25f, z - 0.03f), V(0.09f, 1.46f, z), 0.006f, 6);
                p.Box(Pane, w / 2 - 0.01f, h * 0.45f, 0, 0.012f, h * 0.86f, d * 0.94f, true); p.Tube(Nickel, V(w / 2 - 0.01f, h * 0.885f, -d * 0.47f), V(w / 2 - 0.01f, h * 0.885f, d / 2), 0.012f, 8);
                p.Box(stone, -w * 0.32f, 1.25f, z, 0.26f, 0.02f, 0.1f, true); for (int i = 0; i < 3; i++) p.Cyl(Pt(i == 0 ? "#D9C6A0" : i == 1 ? "#5E7F78" : "#EDEAE2", 0.5f), -w * 0.32f - 0.08f + i * 0.08f, 1.26f, z, 0.026f, 0.15f + i % 2 * 0.03f, 12);
            }

            /// A round hot tub you can see into: a slatted cedar skirt, a stone rim, a seat under the water, jets and foam.
            static void HotTub(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2, q = r - 0.24f; const int n = 40; var rim = Sf("marble", "#CFC8BB"); var shell = Sf("mosaic", "#A9D3D6"); var cedar = Sf("timber", "#9A6A42"); float water = h - 0.13f;
                Vector3 At(int i, float s, float y) { float a = i * Mathf.PI * 2 / n; return p.P(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s); }
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2 / n; var o = p.Turn * V(Mathf.Cos(a), 0, Mathf.Sin(a)); Face4(p.K, Dark, At(i, r - 0.05f, 0), At(i, r - 0.05f, h), At(i + 1, r - 0.05f, h), At(i + 1, r - 0.05f, 0), o);
                    Face4(p.K, rim, At(i, q, h), At(i, r, h), At(i + 1, r, h), At(i + 1, q, h), Vector3.up); Face4(p.K, rim, At(i, r, h - 0.06f), At(i, r, h), At(i + 1, r, h), At(i + 1, r, h - 0.06f), o);
                    Face4(p.K, shell, At(i, q, h - 0.45f), At(i, q, h), At(i + 1, q, h), At(i + 1, q, h - 0.45f), -o); Face4(p.K, shell, At(i, q - 0.42f, h - 0.45f), At(i, q, h - 0.45f), At(i + 1, q, h - 0.45f), At(i + 1, q - 0.42f, h - 0.45f), Vector3.up);
                    Face4(p.K, shell, At(i, q - 0.42f, 0.04f), At(i, q - 0.42f, h - 0.45f), At(i + 1, q - 0.42f, h - 0.45f), At(i + 1, q - 0.42f, 0.04f), -o); p.K.Tri(shell, p.P(0, 0.04f, 0), At(i + 1, q - 0.42f, 0.04f), At(i, q - 0.42f, 0.04f), Vector2.zero, Vector2.up, Vector2.right);
                    p.K.Box(cedar, p.P(Mathf.Cos(a) * (r - 0.03f), (h - 0.06f) / 2, Mathf.Sin(a) * (r - 0.03f)), V(0.04f, h - 0.08f, r * 6.283f / n - 0.02f), p.Turn * Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector2.one * 0.5f);
                    if (i % 5 == 2) p.Tube(Nickel, V(Mathf.Cos(a) * q, h - 0.28f, Mathf.Sin(a) * q), V(Mathf.Cos(a) * (q - 0.02f), h - 0.28f, Mathf.Sin(a) * (q - 0.02f)), 0.035f, 12); if (i % 10 == 5) p.Tube(Glow("#BFF3FF"), V(Mathf.Cos(a) * q, h - 0.36f, Mathf.Sin(a) * q), V(Mathf.Cos(a) * (q - 0.015f), h - 0.36f, Mathf.Sin(a) * (q - 0.015f)), 0.06f, 16);
                }
                var sea = Surf.Water("#3FB4C6", 0.9f, 0.12f, 1); for (int i = 0; i < n; i++) p.K.Tri(sea, p.P(0, water, 0), At(i + 1, q, water), At(i, q, water), Vector2.zero, Vector2.up, Vector2.right);
                var rng = new System.Random(seed + 11); float R() => (float)rng.NextDouble(); for (int i = 0; i < 46; i++) { float a = R() * 6.28f, s = Mathf.Sqrt(R()) * q * 0.93f; p.K.Dome(White, p.P(Mathf.Cos(a) * s, water - 0.004f, Mathf.Sin(a) * s), 0.02f + R() * 0.035f, 0.012f + R() * 0.012f, 8, 2); }
                RolledTowel(p, r * 0.62f, h + 0.06f, r * 0.62f, 0.06f, 0.3f, seed); p.Cyl(Brass, -r * 0.66f, h, r * 0.6f, 0.07f, 0.02f, 18); p.Cyl(Pt("#F6F0E2", 0.35f), -r * 0.66f, h + 0.02f, r * 0.6f, 0.035f, 0.09f, 14); p.Ball(Glow("#FFB84A"), -r * 0.66f, h + 0.125f, r * 0.6f, 0.012f, 7);
            }

            /// A life ring on its hook. Back at z = 0.
            static void LifeRing(Pen p, float w, float h, float d, int seed)
            {
                float r = w * 0.38f; const int n = 24; var a = Pt("#E2572F", 0.45f); var b = Pt("#F4F2EA", 0.45f); for (int i = 0; i < n; i++) { float x = i * Mathf.PI * 2 / n, y = (i + 1.06f) * Mathf.PI * 2 / n; p.Tube(i / 3 % 2 == 0 ? a : b, V(Mathf.Cos(x) * r, h / 2 + Mathf.Sin(x) * r, -0.08f), V(Mathf.Cos(y) * r, h / 2 + Mathf.Sin(y) * r, -0.08f), w * 0.11f, 10); }
                p.Tube(Nickel, V(0, h / 2 + r * 0.8f, 0), V(0, h / 2 + r * 0.8f, -0.1f), 0.012f, 7);
            }

            /// The four-hand pace clock by the lanes. Back at z = 0.
            static void PoolClock(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2, y = h / 2; Disc(p, Pt("#1F4E6E", 0.5f), 0, y, -0.05f, r, 0.05f, 36); Disc(p, White, 0, y, -0.054f, r * 0.92f, 0.004f, 36); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var c = Lean(p, Mathf.Sin(a) * r * 0.8f, y + Mathf.Cos(a) * r * 0.8f, -0.057f, -a * Mathf.Rad2Deg); c.Box(Dark, 0, 0, 0, 0.012f, i % 3 == 0 ? r * 0.18f : r * 0.1f, 0.003f, true); }
                foreach (var (a, hex, l) in new[] { (20f, "#D8402F", 0.72f), (200f, "#20639B", 0.72f), (110f, "#22262B", 0.5f) }) { var c = Lean(p, 0, y, -0.06f, -a); c.Box(Pt(hex, 0.4f), 0, r * l / 2, 0, 0.016f, r * l, 0.003f, true); } Disc(p, Dark, 0, y, -0.068f, 0.025f, 0.01f, 14);
            }

            /// A palm in a woven basket: a ringed trunk and long arching fronds.
            static void PalmPot(Pen p, float w, float h, float d, int seed)
            {
                var pot = Sf("weave", seed % 2 == 0 ? "#B99A6E" : "#D8CDB8"); float ph = Mathf.Min(0.46f, h * 0.24f), pr = Mathf.Min(0.24f, w * 0.3f); p.K.Cyl(pot, p.P(0, 0, 0), pr * 0.82f, ph, 24, false, 0.5f, pr); p.Cyl(Pt("#35261B", 0.05f), 0, ph - 0.05f, 0, pr * 0.96f, 0.02f, 20);
                var bark = Pt("#7A6248", 0.1f); var g = new[] { Pt("#3E6E3C", 0.25f), Pt("#4F8447", 0.25f) }; float top = h * 0.62f; Vector3 At(float t) => V(Mathf.Sin(t * 1.6f + seed) * 0.05f, Mathf.Lerp(ph - 0.05f, top, t), Mathf.Cos(t * 1.3f + seed) * 0.04f);
                for (int i = 0; i < 8; i++) { p.Tube(bark, At(i / 8f), At((i + 1) / 8f), 0.045f - i * 0.0022f, 9); p.Tube(Pt("#5F4B36", 0.1f), At((i + 0.9f) / 8f), At((i + 1) / 8f), 0.05f - i * 0.0022f, 9); }
                var crown = At(1); int fronds = 11; for (int f = 0; f < fronds; f++)
                {
                    float yaw = f * 137.5f + seed * 30, len = w * (0.62f + f % 3 * 0.12f), up = h * (0.3f - f * 0.016f); var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; Vector3 S(float t) => crown + dir * (len * t) + Vector3.up * (up * Mathf.Sin(t * 2.1f) - t * t * h * 0.13f);
                    for (int i = 0; i < 8; i++) { float t = i / 8f; p.Tube(g[0], S(t), S(t + 0.125f), 0.008f - i * 0.0007f, 4); if (i < 1) continue; foreach (int e in new[] { -1, 1 }) Leaf(p, g[(f + i) % 2], S(t), yaw + e * (62 - i * 4), len * (0.42f - Mathf.Abs(t - 0.4f) * 0.34f), 0.035f, 0.02f, 0.07f); }
                    Leaf(p, g[1], S(1), yaw, len * 0.2f, 0.03f, 0.01f, 0.05f);
                }
            }

            /// A rowing machine. You sit facing the front, where the flywheel is.
            static void Rower(Pen p, float w, float h, float d, int seed)
            {
                var g = Pt("#2B2F35", 0.5f); p.Box(Steel, 0, 0.3f, d * 0.12f, 0.09f, 0.07f, d * 0.74f, true); p.Box(g, 0, 0.15f, d * 0.46f, 0.36f, 0.3f, 0.06f); p.Box(g, 0, 0.04f, -d * 0.4f, w, 0.07f, 0.1f); p.Tube(g, V(-0.09f, 0.36f, -d * 0.36f), V(0.09f, 0.36f, -d * 0.36f), 0.27f, 26); foreach (int e in new[] { -1, 1 }) { p.Tube(Steel, V(e * 0.092f, 0.36f, -d * 0.36f), V(e * 0.096f, 0.36f, -d * 0.36f), 0.18f, 22); var s = Lean(p, e * 0.17f, 0.24f, -d * 0.17f, 0, -48); s.Box(g, 0, 0, 0, 0.13f, 0.02f, 0.32f, true); s.Box(Pt(Look.Accent, 0.4f), 0, 0.02f, 0.02f, 0.14f, 0.012f, 0.05f, true); }
                Soft(p, Sf("leather", "#1E2125"), 0, 0.38f, d * 0.16f, 0.3f, 0.06f, 0.24f, 0.025f); p.Tube(Nickel, V(-0.24f, 0.47f, -d * 0.14f), V(0.24f, 0.47f, -d * 0.14f), 0.015f, 9); p.Tube(Dark, V(0, 0.47f, -d * 0.14f), V(0, 0.42f, -d * 0.28f), 0.005f, 5); p.Tube(g, V(0, 0.6f, -d * 0.4f), V(0, h * 0.95f, -d * 0.28f), 0.02f, 8); var c = Lean(p, 0, h * 0.95f, -d * 0.26f, 0, 12); Soft(c, g, 0, 0, 0, 0.24f, 0.17f, 0.04f, 0.015f); c.Box(Glow("#9FD8C8"), 0, 0.01f, 0.022f, 0.18f, 0.1f, 0.002f, true);
            }

            /// Kettlebells by weight on a two-shelf rack, with balls below.
            static void Kettlebells(Pen p, float w, float h, float d, int seed)
            {
                var f = Pt("#34383E", 0.5f); string[] c = { "#D9682E", "#2F6FA8", "#C8A22E", "#4E8A4E", "#8A3B3B" }; foreach (int e in new[] { -1, 1 }) p.Box(f, e * (w / 2 - 0.03f), h / 2, 0, 0.06f, h, d * 0.9f); foreach (var y in new[] { h * 0.12f, h * 0.62f }) { p.Box(f, 0, y, 0, w, 0.04f, d); p.Box(f, 0, y + 0.05f, -d / 2 + 0.01f, w, 0.06f, 0.02f, true); }
                int n = Mathf.FloorToInt(w / 0.26f); for (int i = 0; i < n; i++) { float x = -w / 2 + 0.1f + (w - 0.2f) * (i + 0.5f) / n, r = 0.07f + i * 0.007f, y = h * 0.62f + 0.02f; Globe(p.K, Pt("#26292E", 0.35f), p.P(x, y + r * 0.92f, 0), r); p.Tube(Pt(c[i % 5], 0.45f), V(x - r * 0.55f, y + r * 1.55f, 0), V(x - r * 0.5f, y + r * 2.35f, 0), 0.014f, 8); p.Tube(Pt(c[i % 5], 0.45f), V(x + r * 0.55f, y + r * 1.55f, 0), V(x + r * 0.5f, y + r * 2.35f, 0), 0.014f, 8); p.Tube(Pt("#26292E", 0.35f), V(x - r * 0.52f, y + r * 2.35f, 0), V(x + r * 0.52f, y + r * 2.35f, 0), 0.015f, 8); }
                n = Mathf.FloorToInt(w / 0.34f); for (int i = 0; i < n; i++) Globe(p.K, Sf("leather", c[(i + 1) % 5]), p.P(-w / 2 + 0.1f + (w - 0.2f) * (i + 0.5f) / n, h * 0.12f + 0.15f, 0), 0.13f);
            }

            /// The spa's front desk: curved slats, a lit stone top, a screen, a bell and an orchid. Guests stand at the front.
            static void SpaDesk(Pen p, float w, float h, float d, int seed)
            {
                var wood = Sf("timber", "#A67C52"); var stone = Sf("marble", "#E4DCCD"); p.Box(Dark, 0, 0.04f, 0.04f, w - 0.1f, 0.08f, d - 0.16f); p.Box(Sf("timber", "#7D5937"), 0, h / 2, 0.02f, w - 0.04f, h - 0.1f, d - 0.12f); int n = Mathf.RoundToInt(w / 0.075f); for (int i = 0; i < n; i++) p.Box(wood, -w / 2 + w * (i + 0.5f) / n, h / 2 + 0.02f, -d / 2 + 0.06f, w / n - 0.022f, h - 0.16f, 0.05f, true);
                p.Box(Glow("#FFDFA8"), 0, h - 0.075f, -d / 2 + 0.05f, w - 0.06f, 0.02f, 0.03f, true); p.Box(stone, 0, h - 0.025f, -0.01f, w + 0.06f, 0.05f, d + 0.04f, true); p.Box(stone, 0, h * 0.72f, d / 2 - 0.02f, w - 0.06f, 0.04f, 0.3f, true);
                p.Box(Dark, w * 0.22f, h + 0.18f, 0.1f, 0.42f, 0.27f, 0.025f, true); p.Tube(Dark, V(w * 0.22f, h, 0.12f), V(w * 0.22f, h + 0.08f, 0.12f), 0.02f, 8); p.Box(Glow("#BFE6E0"), w * 0.22f, h + 0.18f, 0.114f, 0.39f, 0.24f, 0.002f, true); p.Cyl(Brass, -w * 0.1f, h, -d * 0.2f, 0.045f, 0.012f, 18); p.K.Dome(Brass, p.P(-w * 0.1f, h + 0.012f, -d * 0.2f), 0.04f, 0.035f, 16, 5);
                p.Cyl(White, -w * 0.36f, h, 0, 0.07f, 0.13f, 18, 0.085f); for (int s = 0; s < 2; s++) { Vector3 a = V(-w * 0.36f, h + 0.12f, 0); for (int i = 0; i < 6; i++) { var b = a + V((s == 0 ? 1 : -1) * 0.012f * i, 0.075f, 0.01f); p.Tube(Pt("#5E7F45", 0.2f), a, b, 0.004f, 5); a = b; if (i > 2) for (int q = 0; q < 5; q++) Leaf(p, Pt("#F2E6F0", 0.3f), a, q * 72 + i * 20, 0.05f, 0.045f, 0.012f, 0.01f); } } for (int q = 0; q < 5; q++) Leaf(p, Pt("#4A7A3E", 0.25f), V(-w * 0.36f, h + 0.12f, 0), q * 72, 0.17f, 0.05f, 0.05f, 0.05f);
                for (int i = 0; i < 3; i++) RolledTowel(p, w * 0.02f + i * 0.15f, h + 0.07f + 0, -d * 0.1f, 0.066f, 0.26f, i);
            }

            /// Cupboards for over a kitchen worktop, with a light strip below. Back at z = 0.
            static void WallCabinet(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Front, 0, h / 2, -d / 2, w, h, d, true); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.45f)); for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n; Panel(p, Front, x, h / 2, -d, w / n - 0.01f, h - 0.012f); Handle(p, x + (i % 2 == 0 ? 1 : -1) * (w / n / 2 - 0.045f), 0.12f, -d - 0.022f, 0.14f, true, Brass); }
                p.Box(Paintish(Look.Front), 0, h + 0.025f, -d / 2 - 0.01f, w + 0.03f, 0.05f, d + 0.03f, true); p.Box(Glow("#FFE8C4"), 0, -0.006f, -d * 0.35f, w - 0.08f, 0.012f, 0.03f, true);
            }

            /// A run of kitchen: tiled splash behind, a shelf with plates, cups and jars. Back at z = 0, over the worktop.
            static void KitchenSplash(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Sf("tile", seed % 3 == 0 ? "#DDE5DC" : seed % 3 == 1 ? "#EFE9DC" : "#CBD8DC", 1.6f), 0, h / 2, -0.008f, w, h, 0.016f, true); var oak = Sf("timber", Look.Wood); p.Box(oak, 0, h * 0.62f, -0.1f, w * 0.8f, 0.03f, 0.18f, true); foreach (int e in new[] { -1, 1 }) p.Box(Brass, e * w * 0.32f, h * 0.62f - 0.05f, -0.08f, 0.012f, 0.08f, 0.13f, true);
                for (int i = 0; i < Mathf.RoundToInt(w * 0.8f / 0.13f); i++) { float x = -w * 0.38f + i * 0.13f, y = h * 0.62f + 0.015f; switch ((i + seed) % 4) { case 0: p.Cyl(White, x, y, -0.1f, 0.045f, 0.09f, 14); break; case 1: p.Cyl(Pt("#C9A46A", 0.5f), x, y, -0.1f, 0.042f, 0.14f, 14); p.Cyl(oak, x, y + 0.14f, -0.1f, 0.044f, 0.02f, 14); break; case 2: for (int q = 0; q < 5; q++) p.Cyl(White, x, y + q * 0.014f, -0.1f, 0.05f, 0.01f, 16, 0.062f); break; default: p.Cyl(Paintish(Look.Accent), x, y, -0.1f, 0.035f, 0.1f, 14, 0.04f); break; } }
            }

            /// A heated towel rail with towels over it. Back at z = 0.
            static void TowelRail(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * w * 0.47f, 0, -0.06f), V(e * w * 0.47f, h, -0.06f), 0.013f, 8); int n = Mathf.RoundToInt(h / 0.12f); for (int i = 0; i <= n; i++) p.Tube(Nickel, V(-w * 0.47f, h * i / n, -0.06f), V(w * 0.47f, h * i / n, -0.06f), 0.009f, 7);
                for (int i = 0; i < 2; i++) { var m = Cloth(Towels[(i + seed) % 4]); float y = h * (0.94f - i * 0.45f); Soft(p, m, 0, y - 0.15f, -0.085f, w * 0.8f, 0.34f, 0.03f, 0.012f); p.Box(Cloth(Look.Accent), 0, y - 0.26f, -0.102f, w * 0.8f, 0.025f, 0.003f, true); }
            }

            /// Coats, a hat and a bag on hooks over a shoe bench. The back is at z = 0.
            static void EntryBench(Pen p, float w, float h, float d, int seed)
            {
                var oak = Sf("timber", Look.Wood); p.Box(oak, 0, 0.45f, -d / 2, w, 0.05f, d, true); foreach (int e in new[] { -1, 1 }) p.Box(oak, e * (w / 2 - 0.02f), 0.22f, -d / 2, 0.04f, 0.44f, d - 0.03f); p.Box(oak, 0, 0.14f, -d / 2, w - 0.08f, 0.025f, d - 0.05f, true); Soft(p, Cloth(Look.Seat), 0, 0.5f, -d / 2, w - 0.04f, 0.07f, d - 0.03f, 0.03f);
                string[] shoe = { "#2B2D31", "#E9E5DC", "#8A5A34", "#B5442E" }; int n = Mathf.FloorToInt((w - 0.14f) / 0.27f); for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) { float x = -w / 2 + 0.07f + (w - 0.14f) * (i + 0.5f) / n + e * 0.055f; var m = Pt(shoe[(i + seed) % 4], 0.3f); Soft(p, m, x, 0.195f, -d / 2 - 0.02f, 0.085f, 0.075f, 0.26f, 0.03f); Soft(p, m, x, 0.24f, -d / 2 + 0.06f, 0.08f, 0.09f, 0.11f, 0.03f); }
                p.Box(oak, 0, h - 0.1f, -0.012f, w, 0.14f, 0.024f, true); n = Mathf.Max(3, Mathf.RoundToInt(w / 0.28f)); string[] coat = { "#38475C", "#8A3F34", "#5E6B4C", "#C7AE84" }; for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n; p.Tube(Brass, V(x, h - 0.1f, -0.02f), V(x, h - 0.08f, -0.08f), 0.009f, 7); if ((i + seed) % 3 == 2) continue; var m = Cloth(coat[(i + seed) % 4]); for (int f = -2; f <= 2; f++) p.Box(m, x + f * 0.05f, h - 0.52f, -0.05f - (f & 1) * 0.025f, 0.056f, 0.76f - Mathf.Abs(f) * 0.04f, 0.045f, true); Soft(p, m, x, h - 0.16f, -0.07f, 0.24f, 0.1f, 0.08f, 0.03f); }
            }
        }
    }
}
