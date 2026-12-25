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
