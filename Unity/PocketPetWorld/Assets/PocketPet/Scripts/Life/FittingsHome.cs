using UnityEngine;

namespace PocketPet
{
    /// Pieces only a home needs, made the same way as the rest of the furniture (Fittings.cs): front toward -z.
    public partial class Town
    {
        public static partial class Fit
        {
            /// A woven rug with a border and fringe. The color is the seat color.
            static void HomeRug(Pen p, float w, float h, float d, int seed)
            {
                var m = Cloth(Look.Seat); var edge = Cloth(Look.Accent); var pale = Cloth("#EFE7D8");
                p.Box(m, 0, 0.005f, 0, w, 0.012f, d);
                float b = Mathf.Min(w, d) * 0.07f, line = 0.03f;
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(edge, 0, 0.0117f, e * (d / 2 - b), w - b * 2 + line, 0.002f, line); p.Box(edge, e * (w / 2 - b), 0.0117f, 0, line, 0.002f, d - b * 2 + line);
                    p.Box(pale, 0, 0.0117f, e * (d / 2 - b * 1.8f), w - b * 3.6f + line, 0.002f, line * 0.5f); p.Box(pale, e * (w / 2 - b * 1.8f), 0.0117f, 0, line * 0.5f, 0.002f, d - b * 3.6f + line);
                    int n = Mathf.RoundToInt(d / 0.05f); for (int i = 0; i < n; i++) p.Box(pale, e * (w / 2 + 0.025f), 0.004f, -d / 2 + d * (i + 0.5f) / n, 0.05f, 0.005f, 0.014f);
                }
                // Lozenges down the middle.
                int k = Mathf.Max(1, Mathf.RoundToInt((w - b * 4) / 0.55f));
                for (int i = 0; i < k; i++)
                {
                    float x = (i - (k - 1) / 2f) * 0.55f, r = Mathf.Min(0.2f, d * 0.17f);
                    p.K.Quad(edge, p.P(x - r, 0.0125f, 0), p.P(x, 0.0125f, r), p.P(x + r, 0.0125f, 0), p.P(x, 0.0125f, -r), Vector2.zero, Vector2.up * 0.1f, Vector2.one * 0.1f, Vector2.right * 0.1f);
                    r *= 0.55f; p.K.Quad(pale, p.P(x - r, 0.0132f, 0), p.P(x, 0.0132f, r), p.P(x + r, 0.0132f, 0), p.P(x, 0.0132f, -r), Vector2.zero, Vector2.up * 0.1f, Vector2.one * 0.1f, Vector2.right * 0.1f);
                }
            }

            /// Wall cabinets with framed doors and a light strip under them.
            static void HomeUpper(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Front, 0, h / 2, 0.015f, w, h, d - 0.03f, true); p.Box(Front, 0, h + 0.02f, -0.012f, w + 0.03f, 0.045f, d + 0.02f, true);
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.5f)); float cw = w / n;
                for (int i = 0; i < n; i++) { float x = -w / 2 + cw * (i + 0.5f); Panel(p, Front, x, h / 2, -d / 2 + 0.03f, cw - 0.012f, h - 0.02f); Handle(p, x + (i % 2 == 0 ? 1 : -1) * (cw / 2 - 0.05f), 0.14f, -d / 2 + 0.008f, 0.14f, true); }
                p.Box(Glow("#FFE9C4"), 0, -0.004f, -d * 0.2f, w - 0.1f, 0.008f, 0.03f, true);
            }

            /// A walk-in shower: a tray, glass on three sides in a slim frame, a tiled wall and a rain head.
            static void HomeShower(Pen p, float w, float h, float d, int seed)
            {
                var tile = Sf("tile", "#DDE5E6"); var tray = Pt("#F2F3F0", 0.7f); float x = w / 2, z = d / 2;
                Soft(p, tray, 0, 0.05f, 0, w, 0.1f, d, 0.02f); p.Cyl(Steel, 0, 0.1f, 0, 0.05f, 0.004f, 14);
                p.Box(tile, 0, h / 2 + 0.05f, z - 0.012f, w, h - 0.1f, 0.024f);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(Pane, e * (x - 0.01f), h / 2, -0.012f, 0.008f, h - 0.24f, d - 0.06f);
                    p.Box(Steel, e * (x - 0.012f), h / 2 + 0.03f, -z + 0.012f, 0.024f, h - 0.14f, 0.024f); p.Box(Steel, e * (x - 0.012f), h - 0.04f, 0, 0.024f, 0.024f, d);
                }
                p.Box(Steel, 0, h - 0.04f, -z + 0.012f, w, 0.024f, 0.024f, true); p.Box(Steel, 0, h / 2 + 0.03f, -z + 0.012f, 0.02f, h - 0.14f, 0.02f);
                p.Box(Pane, -w / 4, h / 2, -z + 0.012f, w / 2 - 0.05f, h - 0.24f, 0.008f); p.Box(Pane, w / 4, h / 2, -z + 0.012f, w / 2 - 0.05f, h - 0.24f, 0.008f);
                Handle(p, 0.07f, h * 0.48f, -z + 0.008f, 0.4f, true);
                p.Tube(Nickel, V(0, 1.0f, z - 0.05f), V(0, h - 0.1f, z - 0.05f), 0.01f, 8); p.Tube(Nickel, V(0, h - 0.1f, z - 0.05f), V(0, h - 0.1f, z * 0.3f), 0.01f, 8); p.Cyl(Nickel, 0, h - 0.13f, z * 0.3f, 0.12f, 0.018f, 20);
                p.Tube(Nickel, V(-0.09f, 1.08f, z - 0.06f), V(0.09f, 1.08f, z - 0.06f), 0.02f, 10);
                p.Box(Steel, x * 0.6f, 1.22f, z - 0.08f, 0.24f, 0.01f, 0.11f, true); for (int i = 0; i < 3; i++) p.Cyl(InkFor(seed + i * 3), x * 0.6f - 0.07f + i * 0.07f, 1.225f, z - 0.08f, 0.024f, 0.16f - i * 0.02f, 10, 0.018f);
            }

            /// A coat stand with a coat, a scarf and a hat on it.
            static void HomeCoats(Pen p, float w, float h, float d, int seed)
            {
                var m = Paintish(Look.Wood); p.Cyl(m, 0, 0, 0, 0.2f, 0.03f, 18, 0.17f); p.Tube(m, V(0, 0, 0), V(0, h, 0), 0.02f, 10); p.Ball(m, 0, h, 0, 0.032f, 10);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); float y = h - (i % 2 == 0 ? 0.12f : 0.26f); p.Tube(m, V(0, y - 0.05f, 0), o * 0.17f + V(0, y + 0.04f, 0), 0.01f, 7); p.Ball(m, o.x * 0.17f, y + 0.035f, o.z * 0.17f, 0.016f, 8); }
                Soft(p, Cloth("#39465A"), 0.15f, h - 0.62f, -0.02f, 0.2f, 0.92f, 0.34f, 0.08f); Soft(p, Cloth("#39465A"), 0.15f, h - 0.5f, -0.2f, 0.12f, 0.6f, 0.1f, 0.045f); Soft(p, Cloth("#39465A"), 0.15f, h - 0.5f, 0.16f, 0.12f, 0.6f, 0.1f, 0.045f);
                Soft(p, Cloth(Look.Accent), -0.14f, h - 0.55f, 0.03f, 0.05f, 0.75f, 0.14f, 0.02f);
                p.Cyl(Cloth("#7A5C3E"), -0.08f, h - 0.13f, -0.14f, 0.15f, 0.012f, 20); p.Cyl(Cloth("#7A5C3E"), -0.08f, h - 0.12f, -0.14f, 0.085f, 0.1f, 18, 0.07f);
            }

            /// A dryer standing on a washer.
            static void HomeLaundry(Pen p, float w, float h, float d, int seed)
            {
                WashMachine(p, w, h / 2, d, seed); p.At += Vector3.up * 1.0f; WashMachine(p, w, h / 2, d, seed + 1);
            }
        }
    }
}
