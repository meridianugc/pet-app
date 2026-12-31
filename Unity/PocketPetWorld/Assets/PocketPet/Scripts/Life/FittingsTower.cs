using UnityEngine;

namespace PocketPet
{
    /// What stands on the floors of the office and apartment towers: columns, planters, turnstiles,
    /// mailboxes, camera walls, gym machines, a grand piano, the machinery on the roof.
    public partial class Town
    {
        public static partial class Fit
        {
            /// A clad column from floor to ceiling, with a stone foot, brass lines and a lit collar.
            static void Column(Pen p, float w, float h, float d, int seed)
            {
                var face = Sf("marble", Look.Top); var stone = Sf("marble", "#6E6A64"); p.Box(stone, 0, 0.09f, 0, w + 0.06f, 0.18f, d + 0.06f); p.Box(face, 0, h / 2, 0, w, h, d);
                foreach (var y in new[] { 0.2f, 1.1f, 2.6f }) p.Box(Brass, 0, y, 0, w + 0.012f, 0.018f, d + 0.012f, true); p.Box(Glow("#FFE3B0"), 0, 2.72f, 0, w + 0.05f, 0.05f, d + 0.05f, true); p.Box(stone, 0, 2.79f, 0, w + 0.09f, 0.08f, d + 0.09f, true);
                foreach (int e in new[] { -1, 1 }) { p.Box(Dark, e * w * 0.25f, h / 2, 0, 0.006f, h, d + 0.004f); p.Box(Dark, 0, h / 2, e * d * 0.25f, w + 0.004f, h, 0.006f); }
            }

            /// A long planter full of leaves.
            static void PlanterBox(Pen p, float w, float h, float d, int seed)
            {
                float b = h * 0.48f; var g = new[] { Pt("#3F6B3A", 0.2f), Pt("#5A8A48", 0.22f), Pt("#7BA35A", 0.22f) }; var box = Paintish(Look.Front);
                p.Box(Dark, 0, 0.03f, 0, w - 0.06f, 0.06f, d - 0.06f); foreach (int e in new[] { -1, 1 }) { p.Box(box, 0, 0.06f + b / 2, e * (d / 2 - 0.015f), w, b, 0.03f); p.Box(box, e * (w / 2 - 0.015f), 0.06f + b / 2, 0, 0.03f, b, d - 0.06f); }
                p.Box(Pt("#35261B", 0.05f), 0, b, 0, w - 0.06f, 0.02f, d - 0.06f); int n = Mathf.RoundToInt(w / 0.13f); var rng = new System.Random(seed * 17 + 3); float R() => (float)rng.NextDouble();
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + 0.08f + (w - 0.16f) * (i + 0.5f) / n, z = (R() - 0.5f) * (d - 0.16f), up = (h - b) * (0.55f + R() * 0.5f); var m = g[(i + seed) % 3];
                    if ((i / 4 + seed) % 2 == 0) for (int q = 0; q < 6; q++) Leaf(p, m, V(x, b, z), R() * 360, 0.1f + R() * 0.12f, 0.045f, up, 0.03f);
                    else for (int q = 0; q < 9; q++) Leaf(p, g[(i + q) % 3], V(x, b + up * q / 12f, z), q * 137.5f + i * 40, 0.17f, 0.11f, 0.07f, 0.04f);
                }
            }

            /// A speed gate: a steel body with a glass wing, a card reader and a green arrow light.
            static void Turnstile(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Steel, 0, h / 2, 0, w, h, d, 0.05f); p.Box(Dark, 0, h + 0.004f, 0, w * 0.86f, 0.012f, d * 0.9f); p.Box(Glow("#3DDC97"), 0, h + 0.012f, d * 0.12f, w * 0.3f, 0.004f, d * 0.4f); p.Box(Glow("#8FD6FF"), 0, h + 0.014f, -d * 0.32f, w * 0.44f, 0.006f, 0.12f);
                p.Box(Pt("#2A2E33", 0.5f), 0, 0.03f, 0, w + 0.02f, 0.06f, d + 0.02f); foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#2A2E33", 0.5f), 0, h * 0.55f, e * (d / 2 + 0.001f), w * 0.6f, h * 0.5f, 0.004f); p.Box(Glow("#3DDC97"), 0, h * 0.7f, e * (d / 2 + 0.004f), w * 0.2f, 0.05f, 0.004f); }
                p.Box(Pane, w / 2 + 0.2f, h * 0.62f, 0, 0.4f, h * 0.62f, 0.012f, true); p.Box(Steel, w / 2 + 0.01f, h * 0.62f, 0, 0.03f, h * 0.66f, 0.05f);
            }

            /// Rows of brass mailboxes with numbers, slots and keyholes. Back at z = 0.
            static void MailWall(Pen p, float w, float h, float d, int seed)
            {
                int nx = Mathf.RoundToInt(w / 0.42f), ny = Mathf.RoundToInt((h - 0.5f) / 0.3f); float bw = w / nx, bh = (h - 0.5f) / ny; var wood = Paintish(Look.Wood); p.Box(wood, 0, h / 2, -d / 2, w + 0.12f, h, d); p.Box(wood, 0, h + 0.03f, -d / 2 - 0.02f, w + 0.2f, 0.06f, d + 0.06f, true);
                for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++)
                {
                    float cx = -w / 2 + bw * (x + 0.5f), cy = 0.4f + bh * (y + 0.5f); p.Box(Brass, cx, cy, -d - 0.006f, bw - 0.02f, bh - 0.02f, 0.014f, true); p.Box(Pt("#9A7838", 0.7f), cx, cy, -d - 0.014f, bw - 0.07f, bh - 0.07f, 0.004f, true);
                    p.Box(Dark, cx, cy + bh * 0.22f, -d - 0.0175f, bw * 0.5f, 0.016f, 0.003f); p.Box(White, cx, cy + bh * 0.02f, -d - 0.0175f, 0.09f, 0.04f, 0.003f); p.Box(Dark, cx, cy + bh * 0.02f, -d - 0.0195f, 0.05f, 0.018f, 0.002f); Disc(p, Nickel, cx + bw * 0.28f, cy - bh * 0.2f, -d - 0.022f, 0.013f, 0.008f, 10);
                    if ((x * 5 + y * 3 + seed) % 11 == 0) p.Box(White, cx, cy + bh * 0.25f, -d - 0.03f, bw * 0.4f, 0.006f, 0.05f, true);
                }
            }

            /// A wall of camera pictures: corridors, garages, lifts and doors, each with its own light and clock. Back at z = 0.
            static void CctvWall(Pen p, float w, float h, float d, int seed)
            {
                const int nx = 6, ny = 3; float sw = w / nx, sh = h / ny; p.Box(Dark, 0, h / 2, -0.03f, w + 0.1f, h + 0.1f, 0.06f, true);
                for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++)
                {
                    int s = x * 7 + y * 5 + seed; float cx = -w / 2 + sw * (x + 0.5f), cy = sh * (y + 0.5f), iw = sw - 0.06f, ih = sh - 0.06f; float tint = 0.75f + (s % 5) * 0.09f; int layer = 0;
                    void Q(string hex, float qx, float qy, float qw, float qh) { var c = Shapes.Hex(hex) * tint; p.Box(Glow("#" + ColorUtility.ToHtmlStringRGB(c)), cx + qx * iw, cy + qy * ih, -0.062f - 0.0012f * layer++, qw * iw, qh * ih, 0.001f, true); }
                    Q("#5E6C70", 0, 0, 1, 1);
                    switch (s % 4)
                    {
                        case 0: Q("#46545A", 0, -0.32f, 1, 0.36f); Q("#7E8C8E", 0, 0.06f, 0.36f, 0.4f); Q("#2E383C", 0, 0.0f, 0.12f, 0.28f); Q("#D8E4E0", 0, 0.38f, 0.5f, 0.05f); Q("#34424A", -0.36f, -0.02f, 0.12f, 0.5f); Q("#34424A", 0.36f, -0.02f, 0.12f, 0.5f); break;   // a corridor
                        case 1: Q("#3E4A4E", 0, -0.25f, 1, 0.5f); for (int i = 0; i < 4; i++) { Q("#C9D2CC", -0.36f + i * 0.24f, -0.3f, 0.015f, 0.3f); if ((s + i) % 3 != 0) { Q("#6E7F86", -0.24f + i * 0.24f, -0.2f, 0.17f, 0.2f); Q("#20282C", -0.24f + i * 0.24f, -0.13f, 0.12f, 0.07f); } } break;   // the garage
                        case 2: Q("#99A5A4", -0.13f, -0.06f, 0.25f, 0.74f); Q("#A6B2B0", 0.13f, -0.06f, 0.25f, 0.74f); Q("#E9C27A", 0, 0.39f, 0.12f, 0.06f); Q("#3A464A", 0, -0.46f, 1, 0.08f); break;   // a lift
                        default: Q("#4C5A5E", 0, -0.3f, 1, 0.4f); Q("#9FC0C8", 0, 0.12f, 0.6f, 0.46f); Q("#2F3A3E", 0, 0.12f, 0.02f, 0.46f); Q("#2A3236", 0.12f, -0.14f, 0.07f, 0.3f); Q("#C7B09A", 0.12f, 0.04f, 0.05f, 0.08f); break;   // the front door
                    }
                    Q("#F2F6F2", -0.36f, 0.42f, 0.2f, 0.035f); Q("#E5483A", 0.44f, 0.42f, 0.03f, 0.045f);
                }
            }

            /// Flowers in a brass bowl.
            static void Bouquet(Pen p, float w, float h, float d, int seed)
            {
                float r = w * 0.2f, b = h * 0.32f; p.Cyl(Brass, 0, 0, 0, r * 0.6f, 0.03f, 24); p.K.Cyl(Brass, p.P(0, 0.03f, 0), r * 0.35f, b - 0.03f, 24, true, 0.5f, r); string[] c = { "#F1E9E2", "#E3A4B2", "#C9546A", "#F0D9A8", "#B79AD0" }; var g1 = Pt("#4B7A3F", 0.2f); var g2 = Pt("#77A05A", 0.2f);
                for (int i = 0; i < 44; i++)
                {
                    float t = i * 2.4f, q = Mathf.Sqrt((i + 0.5f) / 44), y = b + (h - b) * (1 - q * q * 0.62f) * (0.92f - (i % 3) * 0.06f); var head = V(Mathf.Cos(t) * q * w * 0.46f, y, Mathf.Sin(t) * q * w * 0.46f); p.Tube(g1, V(Mathf.Cos(t) * r * 0.5f, b - 0.02f, Mathf.Sin(t) * r * 0.5f), head, 0.004f, 4);
                    if (i % 4 == 3) { for (int k = 0; k < 5; k++) Leaf(p, k % 2 == 0 ? g1 : g2, head, k * 72 + i * 30, w * 0.16f, w * 0.07f, 0.03f, 0.05f); continue; }
                    var m = Pt(c[(i / 5 + i + seed) % 5], 0.25f); float s = w * 0.055f; Globe(p.K, m, p.P(head.x, head.y, head.z), s * 0.62f, w > 0.6f ? 14 : 9, w > 0.6f ? 5 : 3); for (int k = 0; k < 7; k++) Leaf(p, m, head - V(0, s * 0.3f, 0), k * 51.4f + i * 17, s * 1.5f, s * 1.1f, s * 0.7f, s * 0.25f);
                }
            }

            /// A grand piano with its lid up. The player sits at -z.
            static void GrandPiano(Pen p, float w, float h, float d, int seed)
            {
                var k = Pt("#101114", 0.86f); float y = 0.64f, t = 0.32f, hw = w / 2; const int n = 22; var rim = new Vector3[n + 1];
                // Straight along the left, round at the tail, a waist on the right.
                for (int i = 0; i <= n; i++) { float a = i / (float)n; float z = d * (0.5f - 0.0f) * Mathf.Sin(Mathf.Clamp01(a / 0.62f) * Mathf.PI / 2) ; float x = Mathf.Lerp(-hw, hw, Mathf.SmoothStep(0, 1, a)); float back = a < 0.12f ? Mathf.Lerp(0.3f, 1, a / 0.12f) : a < 0.4f ? 1 : Mathf.Lerp(1, 0.3f, Mathf.SmoothStep(0, 1, (a - 0.4f) / 0.6f)); rim[i] = V(x, 0, -d / 2 + 0.36f + (d - 0.36f) * back); }
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = rim[i], b = rim[i + 1], fa = V(a.x, 0, -d / 2 + 0.3f), fb = V(b.x, 0, -d / 2 + 0.3f); Vector3 U(Vector3 q, float up) => p.P(q.x, y + up, q.z); var o = p.Turn * V(b.z - a.z > 0 ? -1 : 1, 0, 1).normalized;
                    Face4(p.K, k, U(a, 0), U(a, t), U(b, t), U(b, 0), p.Turn * new Vector3(-(b.z - a.z), 0, b.x - a.x).normalized); Face4(p.K, k, U(fa, 0), U(a, 0), U(b, 0), U(fb, 0), Vector3.down); Face4(p.K, Brass, U(fa, t - 0.1f), U(a, t - 0.1f), U(b, t - 0.1f), U(fb, t - 0.1f), Vector3.up);
                    // The lid, propped open to the right.
                    Vector3 L(Vector3 q) => p.P(-hw + (q.x + hw) * 0.82f, y + t + 0.02f + (q.x + hw) * 0.57f, q.z); foreach (var side in new[] { Vector3.up, Vector3.down }) Face4(p.K, k, L(fa), L(a), L(b), L(fb), side);
                }
                p.Tube(Brass, V(hw * 0.7f, y + t - 0.08f, -0.05f), V(hw * 0.42f, y + t + hw * 1.42f * 0.57f, -0.05f), 0.01f, 6); for (int i = 0; i < 26; i++) { float x = -hw * 0.86f + i * hw * 1.6f / 26; p.Box(Nickel, x, y + t - 0.09f, -d * 0.12f + i * -0.008f, 0.004f, 0.004f, d * (0.5f - i * 0.009f)); }
                p.Box(k, 0, y + t / 2, -d / 2 + 0.32f, w, t, 0.05f); foreach (int e in new[] { -1, 1 }) p.Box(k, e * (hw - 0.05f), y + 0.11f, -d / 2 + 0.15f, 0.1f, 0.24f, 0.3f); p.Box(k, 0, y + 0.02f, -d / 2 + 0.15f, w, 0.05f, 0.3f);
                int keys = 36; float kw = (w - 0.2f) / keys; for (int i = 0; i < keys; i++) { float x = -hw + 0.1f + kw * (i + 0.5f); p.Box(Pt("#F4F1E8", 0.6f), x, y + 0.075f, -d / 2 + 0.1f, kw - 0.0015f, 0.02f, 0.15f); int q = i % 7; if (q != 2 && q != 6) p.Box(Dark, x + kw / 2, y + 0.09f, -d / 2 + 0.13f, kw * 0.55f, 0.022f, 0.09f); }
                var s = Lean(p, 0, y + t + 0.13f, -d / 2 + 0.42f, 0, 14); s.Box(k, 0, 0, 0, w * 0.5f, 0.24f, 0.014f, true); s.Box(White, -0.11f, 0, -0.011f, 0.2f, 0.26f, 0.004f, true); s.Box(White, 0.11f, 0, -0.011f, 0.2f, 0.26f, 0.004f, true); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) s.Box(Dark, e * 0.11f, -0.09f + i * 0.036f, -0.014f, 0.16f, 0.005f, 0.001f);
                foreach (var at in new[] { V(-hw + 0.16f, 0, -d / 2 + 0.42f), V(hw - 0.16f, 0, -d / 2 + 0.42f), V(-hw * 0.3f, 0, d / 2 - 0.4f) }) { p.Cyl(k, at.x, 0.05f, at.z, 0.045f, y - 0.05f, 14, 0.07f); p.Cyl(Brass, at.x, 0, at.z, 0.04f, 0.06f, 12); } p.Box(k, 0, 0.36f, -d / 2 + 0.5f, 0.07f, 0.6f, 0.05f); for (int i = -1; i <= 1; i++) p.Box(Brass, i * 0.08f, 0.07f, -d / 2 + 0.42f, 0.03f, 0.012f, 0.14f);
                // The bench.
                float bz = -d / 2 - 0.38f; Soft(p, Sf("leather", "#1D1C1E"), 0, 0.47f, bz, 0.8f, 0.08f, 0.34f, 0.03f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Cyl(k, e * 0.34f, 0, bz + f * 0.13f, 0.018f, 0.44f, 8, 0.026f);
            }

            /// A cable machine: two weight stacks, a crossbar, pulleys and handles. Front at -z.
            static void CableTower(Pen p, float w, float h, float d, int seed)
            {
                var f = Pt("#2B2E33", 0.55f); foreach (int e in new[] { -1, 1 })
                {
                    float x = e * (w / 2 - 0.22f); p.Box(f, x, 0.04f, 0, 0.4f, 0.08f, d); foreach (int s in new[] { -1, 1 }) { p.Box(f, x + s * 0.17f, h / 2, 0.08f, 0.06f, h, 0.09f); p.Tube(Nickel, V(x + s * 0.08f, 0.08f, 0.08f), V(x + s * 0.08f, h - 0.05f, 0.08f), 0.011f, 8); }
                    for (int i = 0; i < 13; i++) { p.Box(Pt(i > 7 ? "#4A4E55" : "#1C1E21", 0.5f), x, 0.14f + i * 0.066f, 0.08f, 0.26f, 0.058f, 0.13f, true); p.Box(White, x, 0.14f + i * 0.066f, 0.013f, 0.05f, 0.018f, 0.002f); } p.Box(Pt("#D9452F", 0.5f), x + 0.05f, 0.14f + 6 * 0.066f, 0.005f, 0.04f, 0.016f, 0.03f, true);
                    p.Tube(Dark, V(x, 0.98f, 0.08f), V(x, h - 0.12f, 0.08f), 0.005f, 5); foreach (var py in new[] { h - 0.12f, 1.15f }) { p.Tube(Dark, V(x - 0.015f, py, -0.06f), V(x + 0.015f, py, -0.06f), 0.055f, 16); p.Box(f, x, py, 0.0f, 0.07f, 0.1f, 0.12f); } p.Tube(Dark, V(x, 1.1f, -0.1f), V(x, 0.92f, -0.14f), 0.005f, 5); p.Tube(Pt("#D9452F", 0.4f), V(x - 0.065f, 0.86f, -0.14f), V(x + 0.065f, 0.86f, -0.14f), 0.016f, 8); foreach (int s in new[] { -1, 1 }) p.Tube(Dark, V(x, 0.95f, -0.14f), V(x + s * 0.065f, 0.86f, -0.14f), 0.006f, 5);
                }
                foreach (var y in new[] { h - 0.04f, h - 0.22f }) p.Box(f, 0, y, 0.08f, w, 0.07f, 0.07f, true); p.Tube(Nickel, V(-0.5f, h - 0.32f, -0.02f), V(0.5f, h - 0.32f, -0.02f), 0.016f, 10); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * 0.5f, h - 0.32f, -0.02f), V(e * 0.5f, h - 0.22f, 0.06f), 0.014f, 8); p.Box(Paintish(Look.Accent), 0, h - 0.13f, 0.04f, 0.7f, 0.13f, 0.02f, true); Word(p, 0, h - 0.13f, 0.028f, 0.46f, "#F2F2EE");
            }

            /// An indoor bike. The rider looks toward +z.
            static void SpinBike(Pen p, float w, float h, float d, int seed)
            {
                var f = Pt("#2B2E33", 0.6f); var acc = Pt(Look.Accent, 0.5f); foreach (int e in new[] { -1, 1 }) { p.Tube(f, V(-w * 0.45f, 0.05f, e * d * 0.42f), V(w * 0.45f, 0.05f, e * d * 0.42f), 0.032f, 10); p.Box(Dark, e * w * 0.45f, 0.03f, d * 0.42f, 0.05f, 0.06f, 0.08f); }
                p.Tube(f, V(0, 0.05f, -d * 0.42f), V(0, 0.34f, 0), 0.035f, 10); p.Tube(f, V(0, 0.05f, d * 0.42f), V(0, 0.34f, 0), 0.035f, 10); p.Tube(f, V(0, 0.3f, -0.02f), V(0, 0.8f, -d * 0.24f), 0.03f, 10); p.Tube(Nickel, V(0, 0.78f, -d * 0.235f), V(0, 0.95f, -d * 0.285f), 0.02f, 10); p.Tube(f, V(0, 0.32f, 0.08f), V(0, 0.86f, d * 0.3f), 0.032f, 10); p.Tube(Nickel, V(0, 0.84f, d * 0.29f), V(0, h - 0.12f, d * 0.33f), 0.02f, 10);
                p.Tube(Steel, V(-0.022f, 0.33f, d * 0.26f), V(0.022f, 0.33f, d * 0.26f), 0.235f, 30); p.Tube(acc, V(-0.026f, 0.33f, d * 0.26f), V(0.026f, 0.33f, d * 0.26f), 0.13f, 24); Soft(p, Dark, 0, 0.98f, -d * 0.29f, 0.17f, 0.06f, 0.26f, 0.028f); Soft(p, f, 0.05f, 0.36f, 0.08f, 0.05f, 0.16f, 0.46f, 0.02f);
                foreach (int e in new[] { -1, 1 }) { p.Tube(Nickel, V(e * 0.08f, 0.36f, -0.02f), V(e * 0.1f, 0.36f - e * 0.15f, 0.03f), 0.012f, 8); p.Box(Dark, e * 0.16f, 0.36f - e * 0.15f, 0.03f, 0.1f, 0.025f, 0.08f, true); p.Tube(Dark, V(e * 0.2f, h - 0.1f, d * 0.3f), V(e * 0.2f, h - 0.06f, d * 0.46f), 0.016f, 8); } p.Tube(Dark, V(-0.2f, h - 0.1f, d * 0.3f), V(0.2f, h - 0.1f, d * 0.3f), 0.016f, 8);
                var s = Lean(p, 0, h, d * 0.42f, 0, 35); s.Box(Dark, 0, 0, 0, 0.26f, 0.16f, 0.02f, true); s.Box(Glow("#24506E"), 0, 0, -0.012f, 0.23f, 0.13f, 0.003f, true); s.Box(Glow("#7FE0B0"), -0.04f, 0.015f, -0.0145f, 0.1f, 0.03f, 0.002f, true);
            }

            /// An air handler on its feet: louvers on the sides, two fans on top, a pipe down to the roof.
            static void AcUnit(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#B4B8BA", 0.35f); var dk = Pt("#4A4F54", 0.4f); foreach (int e in new[] { -1, 1 }) p.Box(dk, e * w * 0.38f, 0.08f, 0, 0.12f, 0.16f, d + 0.06f); float b = h - 0.2f; p.Box(m, 0, 0.16f + b / 2, 0, w, b, d);
                foreach (int e in new[] { -1, 1 }) { for (float y = 0.32f; y < h - 0.22f; y += 0.085f) { p.Box(dk, -w * 0.14f, y, e * (d / 2 + 0.006f), w * 0.56f, 0.03f, 0.014f, true); p.Box(dk, e * (w / 2 + 0.006f), y, 0, 0.014f, 0.03f, d * 0.7f, true); } p.Box(Pt("#A3A8AB", 0.35f), w * 0.33f, h * 0.5f, e * (d / 2 + 0.006f), w * 0.24f, h * 0.6f, 0.014f, true); p.Box(dk, w * 0.42f, h * 0.5f, e * (d / 2 + 0.018f), 0.02f, 0.14f, 0.02f, true); }
                p.Box(Pt("#F2C14E", 0.3f), w * 0.33f, h * 0.68f, -d / 2 - 0.0145f, 0.16f, 0.1f, 0.002f, true); int n = w > 1.8f ? 2 : 1; for (int i = 0; i < n; i++)
                {
                    float x = n == 1 ? 0 : (i - 0.5f) * w * 0.48f, r = Mathf.Min(w / n, d) * 0.4f; p.K.Ring(dk, p.P(x, h - 0.04f, 0), r, 0.12f, 28); p.K.Ring(dk, p.P(x, h - 0.04f, 0), r * 0.96f, 0.12f, 28, 0, 360, true); p.Cyl(Dark, x, h - 0.035f, 0, r * 0.95f, 0.006f, 28); p.Cyl(dk, x, h - 0.03f, 0, r * 0.2f, 0.09f, 16);
                    for (int q = 0; q < 5; q++) { var bl = new Pen(p.K, 0, 0) { At = p.P(x, h + 0.02f, 0), Turn = p.Turn * Quaternion.Euler(0, q * 72 + seed * 20, 0) * Quaternion.Euler(18, 0, 0) }; bl.Box(m, r * 0.55f, 0, 0, r * 0.74f, 0.008f, r * 0.3f, true); } for (int q = 1; q < 5; q++) p.K.Ring(dk, p.P(x, h + 0.075f, 0), r * q * 0.24f, 0.008f, 24); for (int q = 0; q < 4; q++) { float a = q * Mathf.PI / 4; p.Tube(dk, V(x - Mathf.Cos(a) * r, h + 0.08f, -Mathf.Sin(a) * r), V(x + Mathf.Cos(a) * r, h + 0.08f, Mathf.Sin(a) * r), 0.006f, 4); }
                }
                p.Tube(Copper, V(w / 2 + 0.1f, 0.02f, d * 0.3f), V(w / 2 + 0.1f, h * 0.5f, d * 0.3f), 0.028f, 10); p.Tube(Copper, V(w / 2 + 0.1f, h * 0.5f, d * 0.3f), V(w / 2 - 0.02f, h * 0.5f, d * 0.3f), 0.028f, 10);
            }

            /// A snack machine with a lit window, rows of packets, a keypad and a drawer. Front at -z.
            static void Vending(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt(seed % 2 == 0 ? "#A8322B" : "#24507E", 0.5f); float f = -d / 2; Soft(p, m, 0, h / 2, 0, w, h, d, 0.03f); p.Box(Dark, -w * 0.12f, h * 0.58f, f - 0.004f, w * 0.7f, h * 0.68f, 0.02f, true); p.Box(Glow("#EAF2F4"), -w * 0.12f, h * 0.915f, f - 0.016f, w * 0.66f, 0.03f, 0.004f); string[] c = { "#E4B23A", "#C8412F", "#3E86C4", "#5BA45E", "#8A4FA0", "#EDE6D6" };
                for (int y = 0; y < 5; y++) { float yy = h * 0.27f + y * h * 0.125f; p.Box(Pt("#5E646A", 0.4f), -w * 0.12f, yy, f - 0.018f, w * 0.66f, 0.014f, 0.01f); for (int x = 0; x < 5; x++) { int i = (x * 3 + y * 5 + seed) % 6; float cx = -w * 0.12f - w * 0.27f + x * w * 0.135f, ph = h * (0.065f + (i % 3) * 0.012f); p.Box(Pt(c[i], 0.45f), cx, yy + ph / 2 + 0.008f, f - 0.02f, w * 0.105f, ph, 0.014f); p.Box(White, cx, yy + ph * 0.55f, f - 0.028f, w * 0.07f, ph * 0.25f, 0.002f); } }
                p.Box(Pane, -w * 0.12f, h * 0.58f, f - 0.034f, w * 0.68f, h * 0.66f, 0.004f, true); p.Box(Dark, -w * 0.12f, h * 0.13f, f - 0.006f, w * 0.6f, h * 0.1f, 0.02f, true); p.Box(Dark, w * 0.36f, h * 0.6f, f - 0.006f, w * 0.17f, h * 0.3f, 0.016f, true); p.Box(Glow("#7FE0B0"), w * 0.36f, h * 0.7f, f - 0.016f, w * 0.12f, 0.05f, 0.003f, true); for (int i = 0; i < 9; i++) p.Box(Steel, w * 0.325f + i % 3 * w * 0.035f, h * 0.64f - i / 3 * 0.035f, f - 0.017f, w * 0.027f, 0.025f, 0.006f, true);
            }

            /// A tray return: a cabinet with two swing flaps and a stack of trays on top. Front at -z.
            static void BinStation(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Paintish(Look.Wood), 0, h * 0.5f, 0, w, h, d); p.Box(Topping, 0, h + 0.015f, 0, w + 0.04f, 0.03f, d + 0.04f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Dark, e * w * 0.25f, h * 0.76f, -d / 2 - 0.004f, w * 0.34f, 0.2f, 0.016f, true); p.Box(Steel, e * w * 0.25f, h * 0.75f, -d / 2 - 0.014f, w * 0.31f, 0.17f, 0.01f, true); p.Box(Pt(e < 0 ? "#3E8A52" : "#4A4F55", 0.3f), e * w * 0.25f, h * 0.38f, -d / 2 - 0.006f, w * 0.34f, h * 0.36f, 0.012f, true); Word(p, e * w * 0.25f, h * 0.5f, -d / 2 - 0.014f, w * 0.2f, "#F2F2EE"); }
                string[] c = { "#B5482F", "#D9A441", "#5E6C70" }; for (int i = 0; i < 7; i++) p.Box(Pt(c[i % 3], 0.35f), -w * 0.2f + (i % 2) * 0.01f, h + 0.045f + i * 0.02f, 0, 0.42f, 0.014f, 0.3f, true);
            }

            /// A bronze sculpture of turning rings on a stone block.
            static void Sculpture(Pen p, float w, float h, float d, int seed)
            {
                float b = h * 0.3f; p.Box(Sf("marble", "#4A4844"), 0, b / 2, 0, w * 0.7f, b, d * 0.7f); p.Box(Brass, 0, b * 0.55f, -d * 0.35f - 0.004f, w * 0.26f, 0.09f, 0.008f, true); var m = Surf.Get("brushed", "#A07A48") ?? Brass; var c = V(0, b + (h - b) * 0.5f, 0);
                for (int q = 0; q < 4; q++) { float r = (h - b) * (0.47f - q * 0.09f); var turn = Quaternion.Euler(q * 24, q * 47 + seed * 10, q * 31); for (int i = 0; i < 40; i++) { Vector3 On(int k) { float a = k * Mathf.PI / 20; return c + turn * V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0); } p.Tube(m, On(i), On(i + 1), 0.034f - q * 0.004f, 10); } } p.Cyl(m, 0, b, 0, 0.05f, (h - b) * 0.05f, 14); Globe(p.K, Brass, p.P(c.x, c.y, c.z), (h - b) * 0.09f);
            }

            /// Building materials on a pallet: a stack of boards, buckets, a roll of wire.
            static void BuildStack(Pen p, float w, float h, float d, int seed)
            {
                var pine = Sf("timber", "#B98F5E"); for (int i = 0; i < 6; i++) p.Box(pine, 0, 0.13f, -d / 2 + 0.05f + i * (d - 0.1f) / 5, w, 0.022f, 0.09f, true); for (int i = -1; i <= 1; i++) p.Box(pine, i * (w / 2 - 0.05f), 0.06f, 0, 0.09f, 0.12f, d);
                int n = Mathf.RoundToInt((h - 0.3f) / 0.016f); for (int i = 0; i < n; i++) p.Box(i % 2 == 0 ? Pt("#D9D6CE", 0.1f) : Pt("#B9AE98", 0.1f), (i * 7 % 5) * 0.004f, 0.15f + i * 0.016f, (i * 3 % 5) * 0.004f, w - 0.08f, 0.0145f, d - 0.12f, true); float t = 0.15f + n * 0.016f;
                foreach (var x in new[] { -w * 0.25f, w * 0.25f }) p.Box(Pt("#2B5FA8", 0.4f), x, 0.14f + (t - 0.14f) / 2, 0, 0.02f, t - 0.13f, d - 0.1f); p.Cyl(White, -w * 0.3f, t, d * 0.1f, 0.13f, 0.28f, 20, 0.15f); p.K.Ring(Pt("#D9682E", 0.4f), p.P(w * 0.12f, t, 0), 0.17f, 0.12f, 24); p.K.Ring(Pt("#D9682E", 0.4f), p.P(w * 0.12f, t, 0), 0.09f, 0.12f, 24, 0, 360, true);
            }

            /// Glass dance tiles in a steel frame, lit from below.
            static void DanceTiles(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Dark, 0, h / 2, 0, w, h, d); int nx = Mathf.RoundToInt(w / 0.75f), nz = Mathf.RoundToInt(d / 0.75f); string[] c = { "#5A2E9A", "#2E3C9A", "#8A2E86", "#2A6E9A", "#3A1E66" };
                for (int x = 0; x < nx; x++) for (int z = 0; z < nz; z++) p.Box(Glow(c[(x * 3 + z * 2 + x * z) % 5]), -w / 2 + w * (x + 0.5f) / nx, h, -d / 2 + d * (z + 0.5f) / nz, w / nx - 0.05f, 0.008f, d / nz - 0.05f);
            }
        }
    }
}
