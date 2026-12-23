using UnityEngine;

namespace PocketPet
{
    /// Pieces for Camp Ironwood. Same rules as Fittings: the front faces -z, the foot is at the origin.
    public partial class Town
    {
        public static partial class Fit
        {
            /// A steel bunk for two, made up tight: wool blankets, a white fold and a pillow at the back (+z).
            static void ArmyBunk(Pen p, float w, float h, float d, int seed)
            {
                var steel = Pt("#5A625C", 0.55f); var wool = Cloth("#4E5B3A"); var sheet = Cloth("#EEE9DF"); var tick = Cloth("#C9C6B8");
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(steel, V(e * (w / 2 - 0.03f), 0, f * (d / 2 - 0.03f)), V(e * (w / 2 - 0.03f), h, f * (d / 2 - 0.03f)), 0.022f, 10);
                foreach (var y in new[] { 0.36f, h * 0.68f })
                {
                    foreach (int e in new[] { -1, 1 }) { p.Box(steel, e * (w / 2 - 0.03f), y, 0, 0.03f, 0.05f, d - 0.06f, true); p.Tube(steel, V(-w / 2 + 0.03f, y + 0.34f, e * (d / 2 - 0.03f)), V(w / 2 - 0.03f, y + 0.34f, e * (d / 2 - 0.03f)), 0.014f, 8); }
                    for (int i = 0; i < 9; i++) p.Box(steel, 0, y, -d / 2 + 0.12f + i * (d - 0.24f) / 8, w - 0.08f, 0.012f, 0.03f);
                    Soft(p, tick, 0, y + 0.1f, 0, w - 0.1f, 0.15f, d - 0.12f, 0.045f); Soft(p, wool, 0, y + 0.115f, -d * 0.13f, w - 0.07f, 0.15f, d * 0.66f, 0.04f);
                    Soft(p, sheet, 0, y + 0.18f, d * 0.18f, w - 0.075f, 0.03f, 0.24f, 0.012f); Soft(p, sheet, 0, y + 0.235f, d / 2 - 0.27f, w * 0.62f, 0.11f, 0.34f, 0.05f);
                    foreach (int e in new[] { -1, 1 }) p.Box(Pt("#EEE9DF", 0.2f), e * 0.09f, y + 0.192f, -d * 0.2f, 0.02f, 0.002f, 0.34f);
                }
                // A towel over the foot rail and the ladder up.
                Soft(p, sheet, -w * 0.16f, h * 0.68f + 0.2f, -d / 2 + 0.025f, 0.34f, 0.3f, 0.02f, 0.008f);
                foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(w / 2 + 0.03f, 0, -d * 0.12f + e * 0.17f), V(w / 2 + 0.03f, h * 0.68f + 0.3f, -d * 0.12f + e * 0.17f), 0.014f, 8);
                for (int i = 0; i < 4; i++) p.Tube(steel, V(w / 2 + 0.03f, 0.28f + i * 0.28f, -d * 0.12f - 0.17f), V(w / 2 + 0.03f, 0.28f + i * 0.28f, -d * 0.12f + 0.17f), 0.012f, 8);
            }

            static void Footlocker(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#46532F", 0.3f); Soft(p, m, 0, h * 0.4f, 0, w, h * 0.74f, d, 0.012f); Soft(p, m, 0, h * 0.89f, 0, w + 0.015f, h * 0.2f, d + 0.015f, 0.015f); p.Box(Dark, 0, h * 0.78f, 0, w + 0.004f, 0.008f, d + 0.004f);
                foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) foreach (var y in new[] { 0.04f, h * 0.94f }) p.Box(Brass, e * (w / 2 - 0.02f), y, f * (d / 2 - 0.015f), 0.06f, 0.07f, 0.05f); p.Box(Brass, e * w * 0.3f, h * 0.76f, -d / 2 - 0.012f, 0.05f, 0.1f, 0.012f, true); p.Tube(Dark, V(e * (w / 2 + 0.03f), h * 0.55f, -0.07f), V(e * (w / 2 + 0.03f), h * 0.55f, 0.07f), 0.012f, 8); }
                p.Box(Brass, 0, h * 0.75f, -d / 2 - 0.014f, 0.08f, 0.12f, 0.016f, true); p.Box(White, 0, h * 0.5f, -d / 2 - 0.002f, 0.26f, 0.06f, 0.003f);
                foreach (int e in new[] { -1, 1 }) { Soft(p, Pt("#1D1A18", 0.55f), w * 0.2f + e * 0.055f, h + 0.05f, -0.02f, 0.085f, 0.09f, 0.26f, 0.035f); p.Tube(Pt("#1D1A18", 0.55f), V(w * 0.2f + e * 0.055f, h + 0.05f, 0.05f), V(w * 0.2f + e * 0.055f, h + 0.23f, 0.06f), 0.045f, 12); }
            }

            /// A long table with the benches bolted on, set with trays.
            static void MessTable(Pen p, float w, float h, float d, int seed)
            {
                var top = Pt("#C6C2B2", 0.55f); var edge = Pt("#4E5B3A", 0.4f); var leg = Pt("#33383C", 0.5f);
                p.Box(top, 0, h - 0.018f, 0, w, 0.036f, d * 0.52f, true); foreach (int e in new[] { -1, 1 }) p.Box(edge, 0, h - 0.02f, e * d * 0.262f, w, 0.045f, 0.014f, true);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(edge, 0, 0.44f, e * (d / 2 - 0.15f), w, 0.04f, 0.3f, true);
                    foreach (int f in new[] { -1, 1 }) { p.Tube(leg, V(f * w * 0.36f, 0.05f, e * (d / 2 - 0.05f)), V(f * w * 0.36f, h - 0.05f, e * 0.12f), 0.02f, 8); p.Box(leg, f * w * 0.36f, 0.41f, e * d * 0.28f, 0.04f, 0.03f, d * 0.34f); p.Box(leg, f * w * 0.36f, 0.025f, e * d * 0.24f, 0.05f, 0.05f, d * 0.5f); }
                    for (int i = 0; i < 2; i++)
                    {
                        float x = (i - 0.5f) * w * 0.5f + e * 0.12f, z = e * d * 0.13f; Soft(p, Steel, x, h + 0.008f, z, 0.4f, 0.016f, 0.28f, 0.006f);
                        p.Box(Pt("#C98A4A", 0.2f), x - 0.1f, h + 0.024f, z + 0.05f, 0.11f, 0.02f, 0.08f, true); Globe(p.K, Pt("#E9DFC2", 0.2f), p.P(x + 0.04f, h + 0.025f, z + 0.05f), 0.04f); p.Box(Pt("#6A9A4C", 0.2f), x + 0.13f, h + 0.02f, z + 0.05f, 0.07f, 0.012f, 0.08f);
                        p.Tube(White, V(x + 0.13f, h + 0.016f, z - 0.06f), V(x + 0.13f, h + 0.1f, z - 0.06f), 0.03f, 12); p.Box(Steel, x - 0.09f, h + 0.02f, z - 0.08f, 0.15f, 0.005f, 0.018f);
                    }
                }
                foreach (var (x, c) in new[] { (-0.05f, "#B3322A"), (0.03f, "#E0B030") }) p.Tube(Pt(c, 0.5f), V(x, h, 0), V(x, h + 0.16f, 0), 0.024f, 10); p.Box(Steel, 0.13f, h + 0.05f, 0, 0.1f, 0.1f, 0.12f, true);
            }

            static void BarberChair(Pen p, float w, float h, float d, int seed)
            {
                var red = Sf("weave", "#8E2A24");
                p.Tube(Nickel, V(0, 0, 0), V(0, 0.05f, 0), 0.31f, 28); p.Tube(Nickel, V(0, 0.05f, 0), V(0, 0.42f, 0), 0.07f, 16); Soft(p, red, 0, 0.53f, -0.02f, w - 0.14f, 0.15f, 0.56f, 0.05f);
                var b = new Pen(p.K, 0, 0) { At = p.P(0, 0.58f, d / 2 - 0.14f), Turn = p.Turn * Quaternion.Euler(9, 0, 0) }; Soft(b, red, 0, 0.32f, 0, w - 0.16f, 0.62f, 0.13f, 0.045f); Soft(b, red, 0, 0.74f, 0, 0.27f, 0.16f, 0.1f, 0.04f); p.Box(Nickel, 0, 1.22f, d / 2 - 0.05f, 0.05f, 0.14f, 0.02f);
                foreach (int e in new[] { -1, 1 }) { Soft(p, red, e * (w / 2 - 0.05f), 0.8f, -0.03f, 0.09f, 0.06f, 0.46f, 0.025f); foreach (var z in new[] { -0.18f, 0.15f }) p.Tube(Nickel, V(e * (w / 2 - 0.05f), 0.5f, z), V(e * (w / 2 - 0.05f), 0.78f, z), 0.016f, 8); }
                p.Box(Nickel, 0, 0.2f, -d / 2 - 0.02f, 0.36f, 0.025f, 0.2f, true); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * 0.13f, 0.45f, -0.22f), V(e * 0.13f, 0.21f, -d / 2), 0.014f, 8);
            }

            /// A simulator: a hooded cockpit with a seat, a stick, and the view on a wide screen.
            static void SimPod(Pen p, float w, float h, float d, int seed)
            {
                var shell = Pt("#3E4A2E", 0.45f); var dark = Pt("#1E2226", 0.5f); string glow = seed % 3 == 0 ? "#6FA36A" : seed % 3 == 1 ? "#6FB6FF" : "#5FC0D0";
                p.Box(dark, 0, 0.06f, 0, w, 0.12f, d, true); foreach (int e in new[] { -1, 1 }) Soft(p, shell, e * (w / 2 - 0.05f), h * 0.5f, d * 0.1f, 0.1f, h * 0.88f, d * 0.8f, 0.04f);
                Soft(p, shell, 0, h - 0.08f, d * 0.05f, w, 0.16f, d * 0.9f, 0.06f); Soft(p, shell, 0, h * 0.5f, d / 2 - 0.06f, w, h * 0.9f, 0.12f, 0.04f);
                p.Box(dark, 0, h * 0.66f, d / 2 - 0.14f, w - 0.22f, 0.68f, 0.05f); p.Box(Glow(glow), 0, h * 0.7f, d / 2 - 0.168f, w - 0.28f, 0.34f, 0.003f); p.Box(Glow(seed % 3 == 0 ? "#4C5A34" : seed % 3 == 1 ? "#C9B07A" : "#1F5A74"), 0, h * 0.56f, d / 2 - 0.169f, w - 0.28f, 0.2f, 0.003f);
                p.Box(Glow("#D9FFB0"), 0, h * 0.67f, d / 2 - 0.172f, 0.16f, 0.006f, 0.002f); p.Box(Glow("#D9FFB0"), 0, h * 0.67f, d / 2 - 0.172f, 0.006f, 0.16f, 0.002f);
                Soft(p, dark, 0, 0.78f, d * 0.2f, w - 0.22f, 0.12f, 0.34f, 0.03f); for (int i = 0; i < 9; i++) p.Box(Glow(new[] { "#FFB25A", "#7FE0B0", "#FF6A5A" }[(i + seed) % 3]), -w * 0.32f + i * w * 0.08f, 0.845f, d * 0.14f + (i % 2) * 0.07f, 0.035f, 0.008f, 0.025f);
                p.Tube(dark, V(0, 0.12f, -0.05f), V(0, 0.74f, 0.02f), 0.018f, 8); Soft(p, dark, 0, 0.78f, 0.02f, 0.05f, 0.13f, 0.05f, 0.018f);
                Soft(p, Cloth("#2F352B"), 0, 0.42f, -0.3f, 0.5f, 0.13f, 0.48f, 0.045f); Soft(p, Cloth("#2F352B"), 0, 0.78f, -d / 2 + 0.16f, 0.5f, 0.66f, 0.12f, 0.045f); p.Box(dark, 0, 0.24f, -0.3f, 0.3f, 0.26f, 0.34f, true);
            }
        }
    }
}
