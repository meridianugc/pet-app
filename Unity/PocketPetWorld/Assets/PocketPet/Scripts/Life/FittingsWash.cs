using UnityEngine;

namespace PocketPet
{
    /// Moving parts of the drive-through wash that the shop's own tunnel doesn't have.
    public partial class Town
    {
        public static partial class Fit
        {
            /// A bar with a curtain of soft felt strips. The bar is at 0 and the strips hang h below it, so it swings by turning around x.
            static void WashMitter(Pen p, float w, float h, float d, int seed)
            {
                p.Tube(Chrome, V(-w / 2 - 0.2f, 0, 0), V(w / 2 + 0.2f, 0, 0), 0.05f, 10);
                string[] c = seed % 2 == 0 ? new[] { "#2A6FD0", "#3F86E6", "#1F57AE" } : new[] { "#D8303C", "#F0F2F4", "#EE4A54" };
                int n = Mathf.RoundToInt(w / 0.17f);
                for (int row = 0; row < 2; row++) for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f + row * 0.4f) / n, z = (row - 0.5f) * 0.16f + (i * 5 % 3 - 1) * 0.03f, len = h - (i * 7 + row * 3) % 4 * 0.09f; var m = Pt(c[(i + row) % 3], 0.1f);
                    // Three pieces, each a little further out of line, so the strip hangs like cloth and not like a board.
                    float a = (i * 3 % 5 - 2) * 0.012f;
                    for (int k = 0; k < 3; k++) p.Box(m, x + a * k, -len * (k + 0.5f) / 3, z + a * k * 1.5f, 0.13f, len / 3 + 0.01f, 0.022f, true);
                }
            }

            /// A thick coat of foam for a car w wide, h high and d long, nose toward +z: a billowing blanket over the hood,
            /// cabin, trunk and doors with the paint showing through in places, white with patches of the three colors.
            static void WashFoam(Pen p, float w, float h, float d, int seed)
            {
                Material[] m = { Pt("#FFFFFF", 0.3f), Pt("#FFC4DF", 0.3f), Pt("#BFE2FB", 0.3f), Pt("#FFEBA8", 0.3f) };
                var rng = new System.Random(seed * 31 + 7); float R() => (float)rng.NextDouble(); const int across = 44, along = 96;
                // Bubbles scattered over the unrolled blanket: each spot is as high as the bubble it's on.
                float wide = w + h * 1.3f, bump = h * 0.34f, deep = d + bump * 2; var at = new Vector3[640]; for (int i = 0; i < at.Length; i++) at[i] = V(R() * wide, 0.07f + R() * 0.1f, R() * deep);
                float Lump(float u, float z) { float best = 0; foreach (var b in at) { float dx = u - b.x, dz = z - b.z, q = b.y * b.y - dx * dx - dz * dz; if (q > best) best = q; } return Mathf.Sqrt(best); }
                float Up(float t) => h * (t > 0 ? Mathf.Lerp(0.97f, 0.63f, Mathf.InverseLerp(0.08f, 0.5f, t)) : Mathf.Lerp(0.97f, 0.69f, Mathf.InverseLerp(0.5f, 0.85f, -t)));
                var g = new Vector3[across + 1, along + 1]; var lump = new float[across + 1, along + 1];
                for (int j = 0; j <= along; j++)
                {
                    float a = (j / (float)along - 0.5f) * deep, z = Mathf.Clamp(a, -d / 2, d / 2), t = z / (d / 2), up = Up(t), drop = Mathf.Max(Mathf.Abs(a) - d / 2, 0) / bump, roof = Mathf.InverseLerp(0.64f, 0.95f, up / h);
                    // One rib over the car: up the doors, in at the windows, across the roof and down again.
                    float belt = h * 0.6f, half = Mathf.Lerp(w * 0.46f, w * 0.35f, roof); var rib = new[] { new Vector2(-w * 0.49f, h * 0.3f), new Vector2(-w * 0.505f, h * 0.45f), new Vector2(-w * 0.49f, belt), new Vector2(-half, up - 0.02f), new Vector2(0, up), new Vector2(half, up - 0.02f), new Vector2(w * 0.49f, belt), new Vector2(w * 0.505f, h * 0.45f), new Vector2(w * 0.49f, h * 0.3f) };
                    float all = 0; for (int q = 1; q < rib.Length; q++) all += (rib[q] - rib[q - 1]).magnitude;
                    for (int i = 0; i <= across; i++)
                    {
                        float go = all * i / across; int q = 1; while (q < rib.Length - 1 && go > (rib[q] - rib[q - 1]).magnitude) { go -= (rib[q] - rib[q - 1]).magnitude; q++; }
                        var dir = (rib[q] - rib[q - 1]).normalized; var c = rib[q - 1] + dir * go; float l = lump[i, j] = Lump(wide * i / across, a + deep / 2); c += new Vector2(-dir.y, dir.x) * (l * 0.6f + 0.01f);
                        // The first and last ribs fold down over the bumpers.
                        g[i, j] = drop > 0 ? p.P(c.x * 0.97f, Mathf.Lerp(c.y, Mathf.Min(c.y, h * 0.3f), drop), z + Mathf.Sign(a) * (l * 0.6f + 0.01f)) : p.P(c.x, c.y, z);
                    }
                }
                p.K.Sheet(g, (i, j) =>
                {
                    if (lump[i, j] + lump[i + 1, j + 1] < 0.03f) return null;
                    float s = Mathf.Sin(i * 0.33f + Mathf.Sin(j * 0.21f) * 2.2f) + Mathf.Sin(j * 0.27f + i * 0.08f); return s > 0.75f ? m[1 + (j / 9 + i / 13) % 3] : m[0];
                });
            }

            /// A blower: a drum with a grille on each end and a wide nozzle that blows toward -y.
            static void WashDryer(Pen p, float w, float h, float d, int seed)
            {
                var shell = Pt("#E8B021", 0.5f); var steel = Chrome; float r = h * 0.34f, up = h * 0.62f;
                p.Tube(shell, V(-w * 0.32f, up, 0), V(w * 0.32f, up, 0), r, 20);
                foreach (int e in new[] { -1, 1 })
                {
                    p.Tube(steel, V(e * w * 0.32f, up, 0), V(e * (w * 0.32f + 0.05f), up, 0), r * 1.06f, 20); p.Tube(Dark, V(e * (w * 0.32f + 0.045f), up, 0), V(e * (w * 0.32f + 0.056f), up, 0), r * 0.88f, 20);
                    for (int i = 0; i < 3; i++) { float a = i * 60 * Mathf.Deg2Rad; var o = V(0, Mathf.Cos(a), Mathf.Sin(a)) * r * 0.9f; var at = V(e * (w * 0.32f + 0.062f), up, 0); p.Tube(steel, at - o, at + o, 0.012f, 6); }
                }
                p.Box(shell, 0, up * 0.55f, 0, w * 0.4f, up * 0.7f, d * 0.5f, true); p.Box(steel, 0, up * 0.2f, 0, w, 0.08f, d * 0.62f, true); p.Box(Pt("#2B3036", 0.4f), 0, 0.05f, 0, w * 0.96f, 0.1f, d * 0.44f, true);
                p.Box(Pt("#1D8FC4", 0.6f), 0, up + r * 0.98f, 0, w * 0.3f, 0.03f, 0.2f, true); p.Tube(steel, V(0, up + r, 0), V(0, h + 0.12f, 0), 0.05f, 8);
            }
        }
    }
}
