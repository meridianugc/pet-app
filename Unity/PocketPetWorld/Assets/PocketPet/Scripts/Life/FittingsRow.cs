using UnityEngine;

namespace PocketPet
{
    /// What the six Summit Street shops are fitted with: the wash line, coin washers and dryers, steam
    /// presses, diner booths, barber stations and tattoo beds. Fronts face -z, like every other piece.
    public partial class Town
    {
        public static partial class Fit
        {
            static readonly string[] Laundry = { "#C8452F", "#2F6F9F", "#E8DFCB", "#4C8F4A", "#E2A32B", "#7A3F6E", "#F2F0EA", "#3E4C5E" };

            // ---------- The car wash ----------

            /// A tall bristle roller that spins around its post. The bristles sit in slanted rows, so you see it turn.
            static void WashBrush(Pen p, float w, float h, float d, int seed)
            {
                p.Tube(Chrome, V(0, 0, 0), V(0, h + 0.25f, 0), 0.05f, 10); p.Cyl(Dark, 0, 0.12f, 0, w * 0.2f, 0.06f, 16); p.Cyl(Dark, 0, h - 0.02f, 0, w * 0.2f, 0.06f, 16);
                string[] c = seed % 2 == 0 ? new[] { "#1F62C9", "#2F7BE0", "#174C9E" } : new[] { "#D8303C", "#EE4A54", "#A91F2B" };
                p.Cyl(Pt(c[2], 0.12f), 0, 0.2f, 0, w * 0.3f, h - 0.24f, 14);
                int rows = Mathf.RoundToInt(h / 0.13f);
                for (int y = 0; y < rows; y++) for (int i = 0; i < 9; i++)
                {
                    float a = i * 40 * Mathf.Deg2Rad + y * 0.16f, yy = 0.22f + (h - 0.3f) * y / rows; var dir = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Taper(p, Pt(c[(i + y / 4) % 2], 0.12f), dir * w * 0.26f + V(0, yy, 0), dir * w * 0.5f + V(0, yy - 0.05f, 0), 0.05f, 5, 0.075f);
                }
            }

            /// The soft roller that lies across the roof of the car. Turns around its own length (x).
            static void WashRoller(Pen p, float w, float h, float d, int seed)
            {
                p.Tube(Chrome, V(-w / 2 - 0.25f, 0, 0), V(w / 2 + 0.25f, 0, 0), 0.05f, 10); p.Tube(Pt("#174C9E", 0.12f), V(-w / 2, 0, 0), V(w / 2, 0, 0), h * 0.28f, 14);
                int rows = Mathf.RoundToInt(w / 0.14f);
                for (int x = 0; x < rows; x++) for (int i = 0; i < 8; i++)
                {
                    float a = i * 45 * Mathf.Deg2Rad + x * 0.18f; var dir = V(0, Mathf.Cos(a), Mathf.Sin(a)); var at = V(-w / 2 + w * (x + 0.5f) / rows, 0, 0);
                    Taper(p, Pt((i + x / 3) % 2 == 0 ? "#2F7BE0" : "#F2C230", 0.12f), at + dir * h * 0.24f, at + dir * h * 0.5f, 0.05f, 5, 0.075f);
                }
            }

            /// A lit arch over the track, with spray heads all the way round.
            static void WashArch(Pen p, float w, float h, float d, int seed)
            {
                var glow = Glow(seed % 3 == 0 ? "#2EC5FF" : seed % 3 == 1 ? "#FF5FB0" : "#8CF06A");
                foreach (int e in new[] { -1, 1 })
                {
                    p.Box(Chrome, e * w / 2, h / 2, 0, 0.16f, h, 0.24f, true); p.Box(glow, e * (w / 2 - 0.085f), h / 2, 0, 0.012f, h - 0.3f, 0.07f, true); p.Box(Dark, e * w / 2, 0.06f, 0, 0.3f, 0.12f, 0.38f);
                    for (int i = 0; i < 6; i++) p.Tube(Brass, V(e * (w / 2 - 0.08f), 0.4f + i * h * 0.13f, 0.08f), V(e * (w / 2 - 0.16f), 0.4f + i * h * 0.13f, 0.08f), 0.02f, 7);
                }
                p.Box(Chrome, 0, h, 0, w + 0.16f, 0.18f, 0.24f, true); p.Box(glow, 0, h - 0.095f, 0, w - 0.3f, 0.012f, 0.07f, true);
                for (int i = 0; i < 7; i++) p.Tube(Brass, V(-w * 0.4f + i * w * 0.133f, h - 0.09f, 0.08f), V(-w * 0.4f + i * w * 0.133f, h - 0.17f, 0.08f), 0.02f, 7);
            }

            /// The doorway at each end of the tunnel: dark behind, with heavy strips hanging in it. Hangs on a wall.
            static void StripCurtain(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Pt("#15191D", 0.2f), 0, h / 2, -0.012f, w, h, 0.02f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(Pt("#E8B021", 0.4f), e * (w / 2 + 0.07f), h / 2, -0.06f, 0.14f, h + 0.14f, 0.14f, true);
                p.Box(Pt("#E8B021", 0.4f), 0, h + 0.07f, -0.06f, w + 0.28f, 0.16f, 0.14f, true);
                int n = Mathf.RoundToInt(w / 0.2f); for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n; p.Box(Pt(i % 2 == 0 ? "#2A6FD0" : "#D5E6F4", 0.45f), x, h / 2 + 0.05f, -0.05f - (i * 7 % 3) * 0.012f, 0.185f, h - 0.1f, 0.012f, true); }
            }

            /// Suds that sit on a car: heaps of white bubbles over the hood, roof and trunk. w wide, d long, h to the roof.
            static void Suds(Pen p, float w, float h, float d, int seed)
            {
                Material[] m = { Pt("#FFFFFF", 0.5f), Pt("#EAF6FC", 0.6f), Pt("#F7EAF6", 0.6f) }; var rng = new System.Random(seed * 17 + 5); float R() => (float)rng.NextDouble();
                for (int i = 0; i < 90; i++)
                {
                    float z = (R() - 0.5f) * d * 0.94f, x = (R() - 0.5f) * w, t = Mathf.Abs(z + d * 0.04f) / (d / 2), y = t < 0.42f ? h * 0.97f : t < 0.62f ? Mathf.Lerp(h * 0.97f, h * 0.66f, (t - 0.42f) / 0.2f) : h * 0.64f;
                    if (Mathf.Abs(x) > w * 0.4f) y -= h * (0.1f + R() * 0.3f);
                    float r = 0.07f + R() * 0.13f; Globe(p.K, m[i % 3], p.P(x, y, z), r);
                }
            }

            /// The control box beside the track: a screen, big buttons and an emergency stop.
            static void WashPanel(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Pt("#2B3036", 0.5f), 0, h / 2, 0, w, h, d, 0.03f); float f = -d / 2; p.Box(Chrome, 0, h * 0.62f, f - 0.006f, w - 0.1f, h * 0.62f, 0.012f, true);
                p.Box(Glow("#123A52"), 0, h * 0.8f, f - 0.016f, w - 0.22f, h * 0.2f, 0.006f, true); for (int i = 0; i < 4; i++) p.Box(Glow(i == 1 ? "#8CF06A" : "#2EC5FF"), -w * 0.06f - i * 0.02f, h * 0.86f - i * h * 0.04f, f - 0.021f, w * 0.5f - i * 0.05f, 0.012f, 0.002f, true);
                string[] b = { "#3DDC97", "#2EC5FF", "#FF5FB0", "#F2C230" }; for (int i = 0; i < 4; i++) Disc(p, Glow(b[i]), -w * 0.27f + i * w * 0.18f, h * 0.57f, f - 0.035f, 0.045f, 0.03f, 18);
                Disc(p, Pt("#F2C230", 0.4f), 0, h * 0.41f, f - 0.02f, 0.085f, 0.01f, 24); Disc(p, Pt("#D8202A", 0.6f), 0, h * 0.41f, f - 0.06f, 0.055f, 0.045f, 22);
            }

            // ---------- The laundromat ----------

            /// A big coin washer. The drum behind the round door is empty: "washLoad" turns in it.
            static void CoinWasher(Pen p, float w, float h, float d, int seed)
            {
                float f = -d / 2; Soft(p, Chrome, 0, h / 2, 0, w - 0.02f, h, d, 0.02f); p.Box(Dark, 0, 0.05f, f - 0.002f, w - 0.06f, 0.09f, 0.01f, true);
                p.Box(Pt(Look.Accent, 0.55f), 0, h - 0.12f, f - 0.006f, w - 0.05f, 0.19f, 0.014f, true); p.Box(Glow("#0F2430"), -w * 0.22f, h - 0.12f, f - 0.016f, 0.17f, 0.08f, 0.004f, true); p.Box(Glow(seed % 2 == 0 ? "#8CF06A" : "#FFC04A"), -w * 0.22f, h - 0.12f, f - 0.02f, 0.11f, 0.035f, 0.002f, true);
                for (int i = 0; i < 3; i++) Disc(p, i == 2 ? Glow("#3DDC97") : White, 0.01f + i * 0.08f, h - 0.12f, f - 0.03f, 0.024f, 0.02f, 14);
                p.Box(Dark, w * 0.38f, h - 0.12f, f - 0.018f, 0.05f, 0.11f, 0.012f, true); p.Box(Brass, w * 0.38f, h - 0.1f, f - 0.026f, 0.006f, 0.04f, 0.004f, true);
                float y = h * 0.47f; p.Tube(Chrome, V(0, y, f + 0.01f), V(0, y, f - 0.035f), 0.29f, 32); p.Tube(Dark, V(0, y, f), V(0, y, f - 0.037f), 0.235f, 30);
                for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad, b = a + 15 * Mathf.Deg2Rad; p.Tube(Chrome, V(Mathf.Cos(a) * 0.262f, y + Mathf.Sin(a) * 0.262f, f - 0.05f), V(Mathf.Cos(b) * 0.262f, y + Mathf.Sin(b) * 0.262f, f - 0.05f), 0.03f, 7); }
                p.Box(Chrome, 0.275f, y, f - 0.07f, 0.05f, 0.15f, 0.035f, true); p.Box(Dark, -0.29f, y, f - 0.03f, 0.05f, 0.18f, 0.05f, true);
                p.Box(White, -w * 0.3f, 0.2f, f - 0.004f, 0.13f, 0.09f, 0.004f, true); p.Box(Glow("#D8303C"), -w * 0.3f, 0.215f, f - 0.007f, 0.09f, 0.02f, 0.002f, true);
            }

            /// Clothes going round in a drum: turns around z, middle at the origin.
            static void WashLoad(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2; Disc(p, Pt("#8FA6B2", 0.6f), 0, 0, 0, r, 0.004f, 28);
                for (int i = 0; i < 11; i++)
                {
                    float a = (i * 53 + seed * 31) % 230 * Mathf.Deg2Rad + 2.6f, q = r * (0.35f + (i * 7 % 5) * 0.1f); var c = V(Mathf.Cos(a) * q, Mathf.Sin(a) * q, -0.012f);
                    var g = new Pen(p.K, 0, 0) { At = p.P(c.x, c.y, c.z), Turn = p.Turn * Quaternion.Euler(0, 0, i * 47) }; Soft(g, Cloth(Laundry[(i + seed * 3) % Laundry.Length]), 0, 0, 0, r * 0.75f, r * 0.42f, 0.03f, 0.014f);
                }
                for (int i = 0; i < 6; i++) { float a = (i * 61 + 20) * Mathf.Deg2Rad; Disc(p, White, Mathf.Cos(a) * r * 0.8f, Mathf.Sin(a) * r * 0.8f, -0.03f, 0.016f + i % 3 * 0.006f, 0.004f, 12); }
            }

            /// Two dryers, one on top of the other, each with a wide glass door.
            static void DryerStack(Pen p, float w, float h, float d, int seed)
            {
                float f = -d / 2; Soft(p, White, 0, h / 2, 0, w - 0.02f, h, d, 0.02f); p.Box(Pt(Look.Accent, 0.55f), 0, h - 0.07f, f - 0.005f, w - 0.05f, 0.1f, 0.012f, true);
                for (int k = 0; k < 2; k++)
                {
                    float y = h * (0.25f + k * 0.45f); p.Box(Chrome, 0, y, f - 0.006f, w - 0.08f, h * 0.41f, 0.012f, true); p.Tube(Chrome, V(0, y - 0.02f, f), V(0, y - 0.02f, f - 0.04f), w * 0.36f, 32); p.Tube(Glow("#4A3A28"), V(0, y - 0.02f, f), V(0, y - 0.02f, f - 0.043f), w * 0.31f, 30);
                    for (int i = 0; i < 12; i++)
                    {
                        // A heap at the bottom of the drum: wide at the foot, a few pieces on top, every one lying its own way.
                        int row = i < 6 ? 0 : i < 10 ? 1 : 2; float at = row == 0 ? i - 2.5f : row == 1 ? i - 7.5f : i - 10.5f; var g = new Pen(p.K, 0, 0) { At = p.P(at * w * 0.075f, y - w * (0.225f - row * 0.065f) + Mathf.Abs(at) * 0.008f, f - 0.05f - i % 3 * 0.004f), Turn = p.Turn * Quaternion.Euler(0, 0, at * 17 + (i * 37 + seed * 11 + k * 23) % 40 - 20) };
                        Soft(g, Cloth(Laundry[(i * 3 + k + seed) % Laundry.Length]), 0, -0.035f, 0, 0.13f, 0.085f, 0.03f, 0.014f);
                    }
                    p.Box(Dark, w * 0.33f, y + h * 0.16f, f - 0.016f, 0.13f, 0.06f, 0.008f, true); p.Box(Glow("#FFC04A"), w * 0.33f, y + h * 0.16f, f - 0.021f, 0.08f, 0.026f, 0.002f, true); p.Box(Chrome, -w * 0.34f, y, f - 0.07f, 0.03f, 0.16f, 0.03f, true);
                }
            }

            /// A wire cart with a bar over it: clothes in the basket and a few on hangers.
            static void LaundryCart(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 }) { foreach (int g in new[] { -1, 1 }) { Caster(p, e * (w / 2 - 0.05f), g * (d / 2 - 0.05f)); p.Tube(Chrome, V(e * (w / 2 - 0.05f), 0.08f, g * (d / 2 - 0.05f)), V(e * w / 2, 0.8f, g * d / 2), 0.01f, 7); } p.Tube(Chrome, V(e * w / 2, 0.8f, 0), V(e * w / 2, h, 0), 0.012f, 8); }
                p.Tube(Chrome, V(-w / 2, h, 0), V(w / 2, h, 0), 0.012f, 8);
                foreach (var y in new[] { 0.42f, 0.55f, 0.68f, 0.8f }) { foreach (int g in new[] { -1, 1 }) p.Tube(Chrome, V(-w / 2, y, g * d / 2), V(w / 2, y, g * d / 2), 0.006f, 6); foreach (int e in new[] { -1, 1 }) p.Tube(Chrome, V(e * w / 2, y, -d / 2), V(e * w / 2, y, d / 2), 0.006f, 6); }
                int n = Mathf.RoundToInt(w / 0.09f); for (int i = 0; i <= n; i++) foreach (int g in new[] { -1, 1 }) p.Tube(Chrome, V(-w / 2 + w * i / n, 0.42f, g * d / 2), V(-w / 2 + w * i / n, 0.8f, g * d / 2), 0.004f, 5);
                p.Box(Chrome, 0, 0.42f, 0, w, 0.01f, d, true);
                for (int i = 0; i < 9; i++) Soft(p, Cloth(Laundry[(i * 3 + seed) % Laundry.Length]), -w * 0.3f + i % 3 * w * 0.3f, 0.52f + i / 3 * 0.11f, (i * 5 % 3 - 1) * d * 0.16f, w * 0.36f, 0.12f, d * 0.6f, 0.045f, (i % 3 - 1) * 9);
                for (int i = 0; i < 2; i++) HangingShirt(p, -w * 0.25f + i * w * 0.4f, h - 0.03f, 0, Laundry[(seed + i * 2 + 1) % Laundry.Length], 78);
            }

            /// A shirt on a hanger, from the bar down. yaw turns it on the bar.
            static void HangingShirt(Pen p, float x, float y, float z, string hex, float yaw, float len = 0.7f)
            {
                var q = At(p, x, y, z, yaw); q.Tube(Chrome, V(0, 0.03f, 0), V(0, -0.07f, 0), 0.004f, 5); foreach (int e in new[] { -1, 1 }) q.Tube(Sf("timber", "#A87C50"), V(0, -0.07f, 0), V(e * 0.2f, -0.14f, 0), 0.011f, 6);
                var c = Cloth(hex); Soft(q, c, 0, -0.14f - len * 0.42f, 0, 0.4f, len * 0.86f, 0.07f, 0.03f); Soft(q, c, 0, -0.13f, 0, 0.26f, 0.09f, 0.07f, 0.03f);
                foreach (int e in new[] { -1, 1 }) { var s = new Pen(p.K, 0, 0) { At = q.P(e * 0.21f, -0.17f, 0), Turn = q.Turn * Quaternion.Euler(0, 0, e * 9) }; Soft(s, c, e * 0.03f, -0.24f, 0, 0.12f, 0.5f, 0.06f, 0.028f); }
                for (int i = 0; i < 4; i++) Disc(q, White, 0, -0.24f - i * len * 0.15f, -0.039f, 0.008f, 0.004f, 8);
            }

            /// Clean laundry, folded in a stack.
            static void LaundryPile(Pen p, float w, float h, float d, int seed)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(h / 0.055f)); for (int i = 0; i < n; i++) Soft(p, Cloth(Laundry[(i * 3 + seed * 2) % Laundry.Length]), (i % 3 - 1) * 0.008f, 0.027f + i * 0.053f, (i % 2) * 0.01f, w * (0.94f - i % 2 * 0.05f), 0.054f, d * 0.95f, 0.022f, (i % 3 - 1) * 2);
            }

            // ---------- The dry cleaners ----------

            /// A sewing machine: a curved black arm over the needle plate, a hand wheel, gold lines, a shirt under the needle.
            static void SewingMachine(Pen p, float w, float h, float d, int seed)
            {
                var iron = Pt("#17181B", 0.75f); Soft(p, Sf("timber", "#7A4B2C"), 0, 0.025f, 0, w, 0.05f, d, 0.012f); p.Box(Chrome, -w * 0.3f, 0.054f, 0, w * 0.3f, 0.008f, d * 0.5f, true); Soft(p, iron, w * 0.28f, h * 0.45f, 0, w * 0.18f, h * 0.75f, d * 0.42f, 0.03f);
                Soft(p, iron, -w * 0.04f, h * 0.82f, 0, w * 0.76f, h * 0.24f, d * 0.4f, 0.035f); Soft(p, iron, -w * 0.33f, h * 0.62f, 0, w * 0.13f, h * 0.5f, d * 0.36f, 0.025f); p.Tube(Chrome, V(-w * 0.33f, h * 0.4f, 0), V(-w * 0.33f, 0.06f, 0), 0.004f, 6);
                p.Tube(Chrome, V(w * 0.38f, h * 0.8f, 0), V(w * 0.45f, h * 0.8f, 0), h * 0.2f, 22); p.Box(Brass, -w * 0.04f, h * 0.82f, -d * 0.205f, w * 0.5f, 0.012f, 0.003f, true); p.Cyl(Pt("#C22A30", 0.4f), w * 0.1f, h * 0.94f, 0, 0.016f, 0.05f, 12); Soft(p, Cloth("#2F6F9F"), -w * 0.3f, 0.068f, -d * 0.35f, w * 0.7f, 0.016f, d * 1.3f, 0.007f);
            }

            /// A steam press: a padded buck to lay the clothes on and a hot head on an arm that comes down.
            static void SteamPress(Pen p, float w, float h, float d, int seed)
            {
                var body = Pt("#5E7A86", 0.5f); Soft(p, body, w * 0.12f, 0.3f, d * 0.12f, w * 0.5f, 0.6f, d * 0.6f, 0.03f); p.Box(Dark, w * 0.12f, 0.03f, 0, w * 0.6f, 0.06f, d * 0.9f);
                Soft(p, Cloth("#E9E2D2"), -w * 0.04f, 0.83f, -d * 0.1f, w * 0.9f, 0.1f, d * 0.5f, 0.05f); p.Box(Chrome, -w * 0.04f, 0.76f, -d * 0.1f, w * 0.86f, 0.05f, d * 0.44f, true); p.Tube(Chrome, V(w * 0.1f, 0.55f, 0), V(w * 0.05f, 0.76f, -d * 0.08f), 0.06f, 12);
                var top = new Pen(p.K, 0, 0) { At = p.P(-w * 0.04f, 1.18f, d * 0.08f), Turn = p.Turn * Quaternion.Euler(-26, 0, 0) }; Soft(top, Chrome, 0, 0, 0, w * 0.88f, 0.12f, d * 0.5f, 0.05f); Soft(top, Cloth("#D8CFBC"), 0, -0.07f, 0, w * 0.84f, 0.04f, d * 0.46f, 0.018f); top.Tube(Dark, V(-w * 0.2f, 0.05f, -d * 0.33f), V(w * 0.2f, 0.05f, -d * 0.33f), 0.017f, 9);
                foreach (int e in new[] { -1, 1 }) top.Tube(Dark, V(e * w * 0.2f, 0.05f, -d * 0.33f), V(e * w * 0.2f, 0.05f, -d * 0.2f), 0.012f, 7);
                p.Tube(body, V(w * 0.3f, 0.6f, d * 0.32f), V(w * 0.3f, h, d * 0.3f), 0.05f, 12); p.Tube(body, V(w * 0.3f, h, d * 0.3f), V(-w * 0.04f, 1.27f, d * 0.08f), 0.04f, 10);
                foreach (int e in new[] { -1, 1 }) p.Box(Chrome, e * 0.14f + w * 0.05f, 0.06f, -d * 0.52f, 0.18f, 0.03f, 0.2f, true); p.Tube(Copper, V(w * 0.42f, 0.3f, d * 0.2f), V(w * 0.42f, 0.3f, d * 0.45f), 0.018f, 8); p.Tube(Copper, V(w * 0.42f, 0.3f, d * 0.45f), V(w * 0.42f, h + 0.9f, d * 0.45f), 0.018f, 8);
                Disc(p, White, w * 0.16f, 0.48f, -d * 0.2f, 0.05f, 0.02f, 18); p.Box(Pt("#D8303C", 0.4f), w * 0.16f, 0.49f, -d * 0.225f, 0.006f, 0.05f, 0.003f, true);
                Soft(p, Cloth(Laundry[(seed * 2 + 1) % Laundry.Length]), -w * 0.12f, 0.895f, -d * 0.12f, w * 0.5f, 0.025f, d * 0.48f, 0.01f);
            }

            /// The overhead rail the finished clothes ride on: a long oval, hung from the ceiling. The bags go round it.
            static void GarmentRail(Pen p, float w, float h, float d, int seed)
            {
                float r = d / 2, s = w / 2 - r; const int n = 14; Vector3 last = V(-s, h, -r);
                void To(Vector3 q) { p.Tube(Chrome, last, q, 0.028f, 9); last = q; }
                To(V(s, h, -r)); for (int i = 1; i <= n; i++) { float a = (-90 + i * 180f / n) * Mathf.Deg2Rad; To(V(s + Mathf.Cos(a) * r, h, Mathf.Sin(a) * r)); }
                To(V(-s, h, r)); for (int i = 1; i <= n; i++) { float a = (90 + i * 180f / n) * Mathf.Deg2Rad; To(V(-s + Mathf.Cos(a) * r, h, Mathf.Sin(a) * r)); }
                for (float x = -s; x <= s + 0.01f; x += s) { p.Tube(Dark, V(x, h + 0.06f, -r), V(x, h + 0.06f, r), 0.018f, 8); foreach (int e in new[] { -1, 1 }) p.Tube(Dark, V(x, h, e * r), V(x, h + 1.4f, e * r), 0.014f, 7); }
                Soft(p, Pt("#D88A2E", 0.5f), s, h + 0.2f, 0, 0.36f, 0.24f, 0.3f, 0.04f); p.Box(Dark, s, h + 0.2f, -0.16f, 0.2f, 0.08f, 0.02f, true);
            }

            /// Something clean on a hanger in a clear bag, with its ticket. Hangs down from the origin.
            static void BaggedClothes(Pen p, float w, float h, float d, int seed)
            {
                string[] c = { "#26324A", "#E9E4DA", "#7A2E3A", "#4A4F57", "#8FA88C", "#C9A35A", "#EFC7CE", "#1E1F24" }; HangingShirt(p, 0, 0, 0, c[(seed * 3 + (w > 0.45f ? 4 : 0)) % 8], 0, h * 0.86f);
                if (seed % 2 == 0) { p.Box(White, 0, -0.27f, -0.04f, 0.09f, 0.24f, 0.004f, true); p.Box(Pt("#B23A48", 0.5f), 0, -0.3f, -0.044f, 0.035f, 0.26f, 0.003f, true); }
                foreach (int e in new[] { -1, 1 }) p.Box(Pane, 0, -h * 0.52f, e * 0.055f, w, h * 0.92f, 0.002f, true); p.Box(Pt("#F2C94C", 0.3f), 0.06f, -0.08f, -0.05f, 0.05f, 0.08f, 0.003f, true);
            }

            // ---------- The diner ----------

            /// Bright metal for these rooms. Brushed steel turns almost black indoors, where there's no sky for it to mirror.
            static Material Chrome => Pt("#CDD4D8", 0.86f);
            static Material Red => Sf("leather", "#C22A30") ?? Pt("#C22A30", 0.6f);

            /// A booth bench: a high back in padded red panels, a cream stripe and chrome on every edge.
            static void DinerBench(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Dark, 0, 0.06f, 0.03f, w - 0.06f, 0.12f, d - 0.12f); p.Box(Pt("#EFE6D2", 0.5f), 0, 0.22f, 0.02f, w, 0.22f, d - 0.06f, true); p.Box(Chrome, 0, 0.14f, 0.0f, w + 0.01f, 0.025f, d - 0.03f, true);
                Soft(p, Red, 0, 0.41f, -0.04f, w, 0.15f, d - 0.08f, 0.05f); int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.2f)); float cw = w / n;
                for (int i = 0; i < n; i++) Soft(p, i % 2 == 0 ? Red : Sf("leather", "#EFE6D2") ?? White, -w / 2 + cw * (i + 0.5f), 0.47f + (h - 0.53f) / 2, d / 2 - 0.12f, cw - 0.004f, h - 0.5f, 0.14f, 0.045f, 6);
                p.Box(Red, 0, h * 0.55f, d / 2 - 0.02f, w, h * 0.86f, 0.05f, true); p.Tube(Chrome, V(-w / 2, h, d / 2 - 0.06f), V(w / 2, h, d / 2 - 0.06f), 0.035f, 12); foreach (int e in new[] { -1, 1 }) p.Box(Chrome, e * w / 2, h * 0.52f, d / 2 - 0.07f, 0.02f, h * 0.94f, 0.12f, true);
            }

            /// A booth table: a boomerang-print top in a ribbed chrome band, on one post, laid with sauce, sugar and napkins.
            static void DinerTable(Pen p, float w, float h, float d, int seed)
            {
                p.Cyl(Chrome, 0, 0, 0, 0.24f, 0.03f, 26, 0.2f); p.Cyl(Chrome, 0, 0.03f, 0, 0.045f, h - 0.07f, 14); p.Box(Pt("#EFEDE4", 0.65f), 0, h - 0.02f, 0, w, 0.04f, d, true);
                foreach (var y in new[] { h - 0.035f, h - 0.018f, h - 0.004f }) { foreach (int e in new[] { -1, 1 }) { p.Box(Chrome, 0, y, e * d / 2, w + 0.02f, 0.01f, 0.014f, true); p.Box(Chrome, e * w / 2, y, 0, 0.014f, 0.01f, d + 0.02f, true); } }
                for (int i = 0; i < 12; i++) { var q = At(p, (i * 37 % 100 / 100f - 0.5f) * (w - 0.16f), h + 0.001f, (i * 61 % 100 / 100f - 0.5f) * (d - 0.14f), i * 50); q.Box(Pt(i % 2 == 0 ? "#D8505A" : "#5FB7B4", 0.6f), 0, 0, 0, 0.07f, 0.0015f, 0.014f, true); }
                float z = d / 2 - 0.12f; p.Box(Chrome, 0, h + 0.07f, z, 0.1f, 0.13f, 0.12f, true); p.Box(White, 0, h + 0.08f, z - 0.062f, 0.075f, 0.09f, 0.004f, true);
                p.Cyl(Pt("#C8202A", 0.6f), 0.13f, h, z, 0.028f, 0.15f, 14, 0.022f); p.Cyl(White, 0.13f, h + 0.15f, z, 0.016f, 0.03f, 10, 0.004f); p.Cyl(Pt("#E9B52A", 0.6f), 0.2f, h, z, 0.028f, 0.15f, 14, 0.022f); p.Cyl(Pt("#E9B52A", 0.6f), 0.2f, h + 0.15f, z, 0.016f, 0.03f, 10, 0.004f);
                foreach (var x in new[] { -0.11f, -0.17f }) { p.Cyl(Pane, x, h, z, 0.022f, 0.07f, 12); p.Cyl(x < -0.15f ? Dark : White, x, h + 0.004f, z, 0.018f, 0.045f, 12); p.K.Dome(Chrome, p.P(x, h + 0.07f, z), 0.022f, 0.018f, 12, 3); }
                foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#F4F0E4", 0.3f), e * w * 0.3f, h + 0.004f, -d * 0.12f, 0.24f, 0.004f, 0.33f, true); p.Box(Pt("#C22A30", 0.4f), e * w * 0.3f, h + 0.0065f, -d * 0.02f, 0.2f, 0.002f, 0.05f, true); }
            }

            /// A counter stool: a chrome post on a wide foot and a red seat with a ribbed band.
            static void DinerStool(Pen p, float w, float h, float d, int seed)
            {
                p.Cyl(Chrome, 0, 0, 0, 0.21f, 0.025f, 26, 0.18f); p.Cyl(Chrome, 0, 0.025f, 0, 0.034f, h - 0.13f, 14); p.K.Ring(Chrome, p.P(0, 0.24f, 0), 0.17f, 0.022f, 24); p.K.Ring(Chrome, p.P(0, 0.24f, 0), 0.155f, 0.022f, 24, 0, 360, true); foreach (int e in new[] { 0, 1 }) { var a = e == 0 ? V(0.16f, 0.25f, 0) : V(0, 0.25f, 0.16f); p.Tube(Chrome, -V(a.x, -a.y, a.z), a, 0.009f, 6); }
                for (int i = 0; i < 3; i++) p.Cyl(Chrome, 0, h - 0.115f + i * 0.02f, 0, i == 1 ? 0.19f : 0.183f, 0.018f, 28); p.Cyl(Red, 0, h - 0.055f, 0, 0.186f, 0.035f, 28); p.K.Dome(Red, p.P(0, h - 0.02f, 0), 0.186f, 0.03f, 28, 4);
            }

            /// The jukebox: a rounded cabinet with bubbling color tubes, a lit song list and a chrome grille.
            static void Jukebox(Pen p, float w, float h, float d, int seed)
            {
                var wood = Sf("timber", "#6B2F1E"); float f = -d / 2, r = w / 2; p.Box(wood, 0, (h - r) / 2, 0, w, h - r, d, true); p.K.Tube(wood, p.P(0, h - r, -d / 2), p.P(0, h - r, d / 2), r, 36);
                string[] c = { "#FF5A3C", "#FFC23C", "#5CE08A", "#4FB8FF" };
                for (int k = 0; k < 2; k++)
                {
                    float q = r - 0.055f - k * 0.075f; Vector3 last = V(-q, 0.12f, f - 0.02f); void To(Vector3 a, string hex) { p.Tube(Glow(hex), last, a, 0.027f, 9); last = a; }
                    To(V(-q, (h - r) * 0.55f, f - 0.02f), c[k]); To(V(-q, h - r, f - 0.02f), c[k + 1]); for (int i = 1; i <= 16; i++) { float a = Mathf.PI * (1 - i / 16f); To(V(Mathf.Cos(a) * q, h - r + Mathf.Sin(a) * q, f - 0.02f), c[(k + 1 + i / 6) % 4]); } To(V(q, (h - r) * 0.55f, f - 0.02f), c[k + 1]); To(V(q, 0.12f, f - 0.02f), c[k]);
                }
                float iw = w - 0.36f; p.Box(Glow("#FFE9B8"), 0, h * 0.66f, f - 0.006f, iw, h * 0.26f, 0.012f, true); for (int y = 0; y < 5; y++) for (int x = 0; x < 2; x++) { float cx = (x - 0.5f) * iw * 0.5f, cy = h * 0.75f - y * h * 0.045f; p.Box(White, cx, cy, f - 0.014f, iw * 0.44f, h * 0.036f, 0.003f, true); p.Box(Pt(y % 2 == 0 ? "#C22A30" : "#2A5FA8", 0.3f), cx, cy, f - 0.0165f, iw * 0.38f, 0.006f, 0.002f, true); }
                p.Box(Chrome, 0, h * 0.5f, f - 0.05f, iw + 0.04f, 0.05f, 0.1f, true); for (int i = 0; i < 9; i++) p.Box(i % 3 == 0 ? Glow("#FF5A3C") : White, -iw * 0.42f + i * iw * 0.105f, h * 0.515f, f - 0.075f, 0.026f, 0.03f, 0.03f, true);
                p.Box(Pt("#2A1C14", 0.2f), 0, h * 0.27f, f - 0.004f, iw, h * 0.36f, 0.01f, true); for (int i = 0; i < 7; i++) p.Box(Chrome, -iw * 0.42f + i * iw * 0.14f, h * 0.27f, f - 0.016f, 0.016f, h * 0.35f, 0.016f, true); for (int i = 0; i < 3; i++) p.Box(Brass, 0, h * 0.16f + i * h * 0.11f, f - 0.026f, iw * (0.5f + i % 2 * 0.3f), 0.016f, 0.012f, true);
                p.Box(Chrome, 0, 0.05f, f, w + 0.02f, 0.07f, 0.06f, true);
            }

            /// A glass case of pies and cakes, two shelves, lit from the top.
            static void PieCase(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Chrome, 0, 0.02f, 0, w, 0.04f, d, true); p.Box(Chrome, 0, h - 0.02f, 0, w, 0.04f, d, true); p.Box(Glow("#FFF1D2"), 0, h - 0.045f, 0, w - 0.1f, 0.008f, 0.05f, true); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) p.Box(Chrome, e * (w / 2 - 0.01f), h / 2, g * (d / 2 - 0.01f), 0.018f, h, 0.018f, true);
                p.Box(Pane, 0, h * 0.5f, 0, w - 0.06f, 0.008f, d - 0.05f, true); foreach (int g in new[] { -1, 1 }) p.Box(Pane, 0, h / 2, g * (d / 2 - 0.008f), w - 0.03f, h - 0.07f, 0.003f, true); foreach (int e in new[] { -1, 1 }) p.Box(Pane, e * (w / 2 - 0.008f), h / 2, 0, 0.003f, h - 0.07f, d - 0.03f, true);
                string[] fill = { "#A3202E", "#E0A54A", "#4A2A5E", "#F0D9A0", "#6B3A24", "#E88AA0" }; int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.32f));
                for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f) / n, y = k == 0 ? 0.045f : h * 0.5f + 0.006f; int c = (i + k * n + seed) % 6; p.Cyl(White, x, y, 0, 0.13f, 0.008f, 24, 0.14f);
                    p.Cyl(Pt("#C98F4E", 0.25f), x, y + 0.008f, 0, 0.105f, 0.045f, 24, 0.13f); p.Cyl(Pt(fill[c], 0.6f), x, y + 0.045f, 0, 0.118f, 0.012f, 24);
                    if (c % 2 == 0) for (int s = -2; s <= 2; s++) { float len = Mathf.Sqrt(0.0145f - s * s * 0.0024f); p.Box(Pt("#D8A05A", 0.25f), x + s * 0.049f, y + 0.06f, 0, 0.018f, 0.008f, len * 2, true); p.Box(Pt("#D8A05A", 0.25f), x, y + 0.063f, s * 0.049f, len * 2, 0.008f, 0.018f, true); }
                    else for (int s = 0; s < 8; s++) { float a = s * Mathf.PI / 4; p.K.Dome(White, p.P(x + Mathf.Cos(a) * 0.09f, y + 0.057f, Mathf.Sin(a) * 0.09f), 0.022f, 0.022f, 9, 3); }
                }
            }

            /// Black and white squares over a pale floor.
            static void Checker(Pen p, float w, float h, float d, int seed)
            {
                const float s = 0.5f; var a = Pt(Look.Leg, 0.7f); int nx = Mathf.RoundToInt(w / s), nz = Mathf.RoundToInt(d / s);
                for (int x = 0; x < nx; x++) for (int z = 0; z < nz; z++) if ((x + z) % 2 == 0) { float x0 = -w / 2 + x * s, z0 = -d / 2 + z * s; Face4(p.K, a, p.P(x0, 0, z0), p.P(x0, 0, z0 + s), p.P(x0 + s, 0, z0 + s), p.P(x0 + s, 0, z0), Vector3.up); }
            }

            /// A plate of diner food: burger and fries, or a stack of pancakes with butter.
            static void DinerPlate(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2; p.Cyl(White, 0, 0, 0, r * 0.7f, 0.012f, 26, r); p.Cyl(Pt("#C22A30", 0.5f), 0, 0.0122f, 0, r * 0.97f, 0.001f, 26); p.Cyl(White, 0, 0.0124f, 0, r * 0.9f, 0.0015f, 26);
                if (seed % 2 == 0) { for (int i = 0; i < 4; i++) p.Cyl(Pt(i % 2 == 0 ? "#C98A45" : "#D9A25C", 0.25f), (i % 2) * 0.006f, 0.014f + i * 0.014f, 0, r * 0.62f, 0.013f, 24); Soft(p, Pt("#F6E08A", 0.5f), 0, 0.077f, 0, 0.03f, 0.014f, 0.03f, 0.005f, 12); p.Cyl(Pt("#8A4A1C", 0.85f), 0, 0.0705f, 0, r * 0.4f, 0.002f, 18); return; }
                float x = -r * 0.32f; p.Cyl(Pt("#C98A45", 0.35f), x, 0.014f, 0, 0.045f, 0.016f, 20); p.Cyl(Pt("#5FA33C", 0.4f), x, 0.03f, 0, 0.052f, 0.005f, 14); p.Cyl(Pt("#4A2A1C", 0.3f), x, 0.035f, 0, 0.047f, 0.014f, 20); p.Cyl(Pt("#F2B72A", 0.45f), x, 0.049f, 0, 0.05f, 0.004f, 4); p.Cyl(Pt("#C8322B", 0.5f), x, 0.053f, 0, 0.044f, 0.006f, 18); p.K.Dome(Pt("#CF8F48", 0.45f), p.P(x, 0.059f, 0), 0.048f, 0.032f, 20, 5);
                for (int i = 0; i < 16; i++) { float a = i * 67 * Mathf.Deg2Rad; var c = V(r * 0.42f + Mathf.Cos(a) * 0.022f, 0.02f + i / 5 * 0.009f, Mathf.Sin(a) * 0.045f); var e = V(Mathf.Cos(a * 2.3f) * 0.028f, 0.004f, Mathf.Sin(a * 2.3f) * 0.028f); p.Tube(Pt("#EDBB4E", 0.3f), c - e, c + e, 0.0045f, 4); }
            }

            /// A milkshake in a tall glass with cream, a cherry and a striped straw.
            static void Milkshake(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2; string[] c = { "#F2A9B8", "#7A4A30", "#F4E6C4", "#A9D8B0" }; p.Cyl(Pane, 0, 0, 0, r * 0.75f, 0.012f, 18); p.Cyl(Pt(c[seed % 4], 0.55f), 0, 0.012f, 0, r * 0.6f, h * 0.62f, 18, r * 0.9f); p.K.Dome(White, p.P(0, h * 0.67f, 0), r * 0.92f, h * 0.17f, 18, 5); Globe(p.K, Pt("#C8202A", 0.8f), p.P(0, h * 0.86f, 0), 0.011f); p.Tube(Pt("#C22A30", 0.5f), V(r * 0.3f, h * 0.5f, 0), V(r * 0.7f, h, 0), 0.004f, 7);
            }

            // ---------- The barbers ----------

            /// Bottles, tins and jars set out in two rows.
            static void BarberBottles(Pen p, float w, float h, float d, int seed)
            {
                string[] c = { "#7A3B1E", "#1E1E22", "#2F5A45", "#C9A35A", "#E8E1D0", "#8E2A24" }; int n = Mathf.RoundToInt(w / 0.11f);
                for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n, z = (k == 0 ? 0.25f : -0.2f) * d; int q = (i / 2 + k * 2 + seed) % 6; if (k == 1) { p.Cyl(Pt(c[q], 0.6f), x, 0, z, 0.036f, 0.035f, 18); p.Cyl(Brass, x, 0.035f, z, 0.037f, 0.012f, 18); continue; } p.Cyl(Pt(c[q], 0.75f), x, 0, z, 0.028f, h * 0.66f, 14); p.Cyl(Pt(c[q], 0.75f), x, h * 0.66f, z, 0.028f, h * 0.1f, 14, 0.012f); p.Cyl(q % 2 == 0 ? Brass : Dark, x, h * 0.76f, z, 0.013f, h * 0.2f, 10); p.Box(White, x, h * 0.33f, z - 0.0285f, 0.03f, h * 0.24f, 0.002f, true); }
            }

            static Material silver;
            /// Real mirror glass: it shows whatever the room's own reflection picture holds (Life.RowReflect).
            static Material Silver
            {
                get
                {
                    if (silver != null) return silver;
                    silver = new Material(Pt("#CFDDE2", 0.96f)) { name = "Mirror" }; Shapes.SetColor(silver, new Color(0.8f, 0.84f, 0.86f)); silver.SetFloat("_Metallic", 1); silver.SetFloat("_Smoothness", 0.97f); return silver;
                }
            }

            /// A barber's station: a big mirror ringed with bulbs, a marble shelf, jars, bottles, brushes and clippers.
            static void BarberStation(Pen p, float w, float h, float d, int seed)
            {
                var wood = Paintish(Look.Front); p.Box(wood, 0, 0.42f, -d / 2, w, 0.78f, d, true); foreach (int e in new[] { -1, 0, 1 }) { p.Box(Paintish(Look.Wood), e * w * 0.32f, 0.44f, -d - 0.008f, w * 0.29f, 0.62f, 0.018f, true); p.Box(Brass, e * w * 0.32f, 0.68f, -d - 0.03f, 0.1f, 0.014f, 0.02f, true); }
                p.Box(Sf("marble", "#EDEBE6"), 0, 0.84f, -d / 2 - 0.02f, w + 0.05f, 0.05f, d + 0.06f, true); float y0 = 1.02f, mh = h - y0 - 0.06f, mw = w - 0.26f, cy = y0 + mh / 2;
                p.Box(wood, 0, cy, -0.03f, mw + 0.24f, mh + 0.16f, 0.06f, true); p.Box(Silver, 0, cy, -0.064f, mw, mh, 0.006f, true);
                int n = 6; for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) { p.Tube(Brass, V(e * (mw / 2 + 0.06f), y0 + mh * (i + 0.5f) / n, -0.06f), V(e * (mw / 2 + 0.06f), y0 + mh * (i + 0.5f) / n, -0.08f), 0.03f, 12); Globe(p.K, Glow("#FFEFC8"), p.P(e * (mw / 2 + 0.06f), y0 + mh * (i + 0.5f) / n, -0.105f), 0.034f); }
                float z = -d * 0.42f, t = 0.866f; p.Cyl(Pane, -w * 0.38f, t, z, 0.045f, 0.2f, 16); p.Cyl(Pt("#2A8FD0", 0.8f), -w * 0.38f, t + 0.003f, z, 0.04f, 0.15f, 16); for (int i = 0; i < 3; i++) p.Box(Dark, -w * 0.38f + (i - 1) * 0.018f, t + 0.17f, z, 0.012f, 0.16f, 0.004f, true); p.Cyl(Chrome, -w * 0.38f, t + 0.2f, z, 0.047f, 0.012f, 16);
                string[] c = { "#7A3B1E", "#2F5A45", "#E8E1D0", "#C9A35A", "#8E2A24" }; for (int i = 0; i < 5; i++) { float x = -w * 0.24f + i * 0.075f, bh = 0.11f + (i * 3 + seed) % 4 * 0.02f; p.Cyl(Pt(c[(i + seed) % 5], 0.75f), x, t, z + 0.06f, 0.025f, bh, 12); p.Cyl(i % 2 == 0 ? Dark : Brass, x, t + bh, z + 0.06f, 0.012f, 0.035f, 9); }
                p.Cyl(White, w * 0.12f, t, z, 0.05f, 0.06f, 18, 0.06f); p.Tube(Sf("timber", "#6B4730"), V(w * 0.12f, t + 0.05f, z), V(w * 0.12f + 0.05f, t + 0.15f, z - 0.02f), 0.012f, 8); p.Cyl(Pt("#EADFC6", 0.2f), w * 0.12f, t + 0.055f, z, 0.03f, 0.04f, 12, 0.02f);
                foreach (var x in new[] { 0.25f, 0.33f }) { var q = At(p, w * x, t, z - 0.02f, 20); Soft(q, x < 0.3f ? Dark : Pt("#B3322A", 0.6f), 0, 0.025f, 0, 0.05f, 0.045f, 0.17f, 0.018f); q.Box(Chrome, 0, 0.026f, -0.095f, 0.044f, 0.014f, 0.03f, true); }
                Soft(p, Cloth("#F2F0EA"), w * 0.42f, t + 0.05f, z, 0.14f, 0.1f, 0.2f, 0.03f); Soft(p, Cloth("#8E2A24"), w * 0.42f, t + 0.12f, z, 0.13f, 0.04f, 0.19f, 0.018f);
            }

            /// The glass tube and brass caps of the pole. "poleStripe" turns inside. Hangs on a wall.
            static void BarberPole(Pen p, float w, float h, float d, int seed)
            {
                float z = -0.2f, r = w * 0.36f; foreach (var y in new[] { 0.06f, h - 0.06f }) p.Box(Brass, 0, y, z / 2, 0.07f, 0.05f, 0.2f, true);
                p.Cyl(Brass, 0, 0.02f, z, r * 1.25f, 0.1f, 22); p.K.Dome(Brass, p.P(0, h - 0.02f, z), r * 1.2f, r * 1.1f, 22, 5); p.Cyl(Brass, 0, h - 0.12f, z, r * 1.25f, 0.1f, 22); Globe(p.K, Glow("#FFF1D2"), p.P(0, h + r * 1.5f, z), r * 0.9f); p.K.Ring(Pane, p.P(0, 0.12f, z), r * 1.12f, h - 0.24f, 24);
            }

            /// Red, white and blue going round the pole.
            static void PoleStripe(Pen p, float w, float h, float d, int seed)
            {
                float r = w / 2; p.Cyl(Pt("#F6F4EE", 0.6f), 0, 0, 0, r, h, 24); const int n = 40; float turn = h / (w * 2.6f) * Mathf.PI * 2, wide = w * 0.42f;
                for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++)
                {
                    float y0 = h * i / n, y1 = h * (i + 1) / n, a = turn * i / n + k * Mathf.PI, b = turn * (i + 1) / n + k * Mathf.PI; Vector3 Q(float an, float y) => p.P(Mathf.Cos(an) * r * 1.07f, Mathf.Min(y, h), Mathf.Sin(an) * r * 1.07f); float m = (a + b) / 2;
                    Face4(p.K, Pt(k == 0 ? "#D0202C" : "#1F4FA8", 0.6f), Q(a, y0), Q(a, y0 + wide), Q(b, y1 + wide), Q(b, y1), p.Turn * V(Mathf.Cos(m), 0, Mathf.Sin(m)));
                }
            }

            // ---------- The tattoo studio ----------

            /// A tattoo bed: black padding in three parts with the back raised, an arm rest, chrome underneath. Head at +z.
            static void InkBed(Pen p, float w, float h, float d, int seed)
            {
                var pad = Sf("leather", "#1C1D21") ?? Dark; p.Cyl(Chrome, 0, 0, 0, 0.32f, 0.04f, 28, 0.28f); p.Cyl(Chrome, 0, 0.04f, 0, 0.09f, h - 0.24f, 18); p.Box(Chrome, 0, h - 0.18f, -0.1f, w * 0.6f, 0.05f, d * 0.7f, true);
                Soft(p, pad, 0, h - 0.07f, -0.05f, w, 0.14f, d * 0.34f, 0.045f); var leg = new Pen(p.K, 0, 0) { At = p.P(0, h - 0.07f, -d * 0.22f), Turn = p.Turn * Quaternion.Euler(-9, 0, 0) }; Soft(leg, pad, 0, 0, -d * 0.14f, w * 0.94f, 0.13f, d * 0.3f, 0.045f);
                var back = new Pen(p.K, 0, 0) { At = p.P(0, h - 0.06f, d * 0.12f), Turn = p.Turn * Quaternion.Euler(-32, 0, 0) }; Soft(back, pad, 0, 0, d * 0.2f, w, 0.14f, d * 0.42f, 0.045f); Soft(back, pad, 0, 0.05f, d * 0.39f, w * 0.5f, 0.12f, 0.18f, 0.045f); back.Box(Chrome, 0, -0.09f, d * 0.2f, w * 0.5f, 0.03f, d * 0.36f, true);
                p.Tube(Chrome, V(w / 2 - 0.04f, h - 0.2f, 0), V(w / 2 + 0.17f, h - 0.05f, -0.02f), 0.018f, 9); Soft(p, pad, w / 2 + 0.19f, h + 0.02f, -0.02f, 0.17f, 0.08f, 0.52f, 0.035f);
            }

            /// The artist's cart: ink bottles in every color, two machines on their cords, the power box, gloves and a lamp.
            static void InkCart(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) { Caster(p, e * (w / 2 - 0.04f), g * (d / 2 - 0.04f)); p.Tube(Chrome, V(e * (w / 2 - 0.04f), 0.08f, g * (d / 2 - 0.04f)), V(e * (w / 2 - 0.04f), h, g * (d / 2 - 0.04f)), 0.012f, 8); }
                foreach (var y in new[] { 0.22f, h * 0.55f, h }) { p.Box(Chrome, 0, y, 0, w, 0.02f, d, true); foreach (int g in new[] { -1, 1 }) p.Box(Chrome, 0, y + 0.025f, g * d / 2, w, 0.04f, 0.008f, true); }
                string[] c = { "#D8202A", "#F08A24", "#F2C230", "#3FA24A", "#1F8FA8", "#2A4FB8", "#7A3FA0", "#E86AA0", "#F2F0EA", "#14151A" };
                for (int i = 0; i < 20; i++) { float x = -w / 2 + 0.05f + i % 10 * (w - 0.1f) / 9, z = d / 2 - 0.05f - i / 10 * 0.05f; p.Cyl(Pt(c[i % 10], 0.6f), x, h + 0.01f, z, 0.019f, 0.075f, 10); p.Cyl(White, x, h + 0.085f, z, 0.008f, 0.03f, 8, 0.003f); }
                p.Box(Dark, -w * 0.3f, h + 0.05f, -d * 0.12f, 0.15f, 0.08f, 0.12f, true); p.Box(Glow("#FF4A3C"), -w * 0.3f, h + 0.06f, -d * 0.12f - 0.062f, 0.07f, 0.028f, 0.003f, true);
                for (int i = 0; i < 2; i++) { var q = At(p, w * 0.02f + i * 0.13f, h + 0.02f, -d * 0.22f, 25 + i * 30); q.Tube(i == 0 ? Brass : Pt("#B3202A", 0.7f), V(0, 0.02f, 0.05f), V(0, 0.02f, -0.02f), 0.016f, 12); q.Tube(Chrome, V(0, 0.02f, -0.02f), V(0, 0.015f, -0.1f), 0.011f, 10); q.Tube(Chrome, V(0, 0.015f, -0.1f), V(0, 0.012f, -0.13f), 0.004f, 6); q.Tube(Dark, V(0, 0.02f, 0.05f), V(0.03f, 0.005f, 0.12f), 0.005f, 6); }
                p.Box(Pt("#2A5FA8", 0.3f), w * 0.3f, h * 0.55f + 0.06f, 0, 0.22f, 0.09f, 0.12f, true); p.Box(White, w * 0.3f, h * 0.55f + 0.07f, -0.062f, 0.12f, 0.03f, 0.003f, true); Soft(p, White, -w * 0.2f, h * 0.55f + 0.06f, 0, 0.2f, 0.09f, 0.22f, 0.02f); for (int i = 0; i < 3; i++) p.Cyl(Pt(c[(i * 3 + seed) % 10], 0.5f), -w * 0.3f + i * 0.15f, 0.23f, 0, 0.05f, 0.17f, 14);
                p.Tube(Dark, V(w / 2 - 0.05f, h, d / 2 - 0.02f), V(w / 2 + 0.02f, h + 0.5f, d * 0.4f), 0.01f, 7); p.Tube(Dark, V(w / 2 + 0.02f, h + 0.5f, d * 0.4f), V(w * 0.2f, h + 0.72f, -d * 0.4f), 0.01f, 7); p.Tube(Dark, V(w * 0.2f, h + 0.74f, -d * 0.4f), V(w * 0.2f, h + 0.69f, -d * 0.4f), 0.075f, 20); p.Tube(Glow("#F4F8FF"), V(w * 0.2f, h + 0.692f, -d * 0.4f), V(w * 0.2f, h + 0.686f, -d * 0.4f), 0.06f, 20);
            }

            static Material flash;
            /// The sheet of eight tattoo designs (Resources/PocketPet/flash), black ink on cream paper, four by two.
            static Material Flash
            {
                get { if (flash == null) { flash = new Material(Shapes.Mat(Color.white, 0.12f)) { name = "Flash sheet" }; flash.SetTexture("_BaseMap", Avatar.FlashSheet); } return flash; }
            }
            static void FlashPic(Pen p, int i, float x, float y, float z, float s)
            {
                float u = i % 4 / 4f, v = 1 - (i / 4 + 1) / 2f; Vector3 Q(float a, float b) => p.P(x + a * s / 2, y + b * s / 2, z); p.K.Quad(Flash, Q(-1, -1), Q(-1, 1), Q(1, 1), Q(1, -1), new Vector2(u, v), new Vector2(u, v + 0.5f), new Vector2(u + 0.25f, v + 0.5f), new Vector2(u + 0.25f, v));
            }

            /// What you see through the front window of a tattoo shop on any street: flash on the back wall and two beds.
            public static void InkWindow(Kit k, float half, float deep, float beds, int seed)
            {
                FlashWall(new Pen(k, 0, 0) { At = V(0, 1.15f, deep - 0.03f) }, 2 * half - 1.2f, 1.45f, 0.05f, seed);
                foreach (int e in new[] { -1, 1 }) InkBed(new Pen(k, e * half * 0.42f, beds, 90), 0.72f, 0.64f, 1.95f, seed);
            }

            /// Framed flash sheets covering a wall. Back at z = 0.
            static void FlashWall(Pen p, float w, float h, float d, int seed)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt(w / 0.62f)), ny = Mathf.Max(1, Mathf.RoundToInt(h / 0.68f)); float cw = w / nx, ch = h / ny; string[] fr = { "#15161A", "#5A2A20", "#15161A", "#8A6A3A" };
                for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
                {
                    float cx = -w / 2 + cw * (x + 0.5f), cy = ch * (y + 0.5f), s = Mathf.Min(cw, ch) - 0.09f; int i = x * 3 + y * 5 + seed; p.Box(Pt(fr[i % 4], 0.5f), cx, cy, -0.018f, s + 0.06f, s + 0.06f, 0.036f, true);
                    if (i % 3 != 0) FlashPic(p, i % 8, cx, cy, -0.046f, s); else for (int q = 0; q < 4; q++) FlashPic(p, (i + q * 3) % 8, cx + (q % 2 - 0.5f) * s / 2, cy + (q / 2 - 0.5f) * s / 2, -0.046f, s / 2);
                }
            }

            /// A neon swallow-tail heart and dagger on the wall. Back at z = 0.
            static void NeonHeart(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Dark, 0, h / 2, -0.015f, w * 1.05f, h * 1.02f, 0.03f, true); Vector3 At0(float t) { float a = t * Mathf.PI * 2, x = 16 * Mathf.Pow(Mathf.Sin(a), 3), y = 13 * Mathf.Cos(a) - 5 * Mathf.Cos(2 * a) - 2 * Mathf.Cos(3 * a) - Mathf.Cos(4 * a); return V(x / 34 * w * 0.9f, h * 0.52f + y / 34 * h * 0.8f, -0.07f); }
                for (int i = 0; i < 40; i++) p.Tube(Glow("#FF3B5C"), At0(i / 40f), At0((i + 1) / 40f), 0.014f, 8); var c = Glow("#7FE6FF");
                // An arrow shot through it: feathers up on the left, the point down on the right, hidden where it's inside the heart.
                Vector3 tail = V(-0.47f * w, 0.83f * h, -0.08f), tip = V(0.47f * w, 0.22f * h, -0.08f), go = (tip - tail).normalized, over = V(-go.y, go.x, 0); float all = (tip - tail).magnitude;
                p.Tube(c, tail, tail + go * all * 0.27f, 0.012f, 8); p.Tube(c, tail + go * all * 0.71f, tip, 0.012f, 8);
                foreach (int e in new[] { -1, 1 }) { p.Tube(c, tip, tip - go * 0.13f + over * e * 0.085f, 0.012f, 8); for (int i = 0; i < 3; i++) p.Tube(c, tail + go * (0.05f + i * 0.06f), tail + go * (i * 0.06f - 0.03f) + over * e * 0.075f, 0.009f, 7); }
            }
        }
    }
}
