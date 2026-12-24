using UnityEngine;

namespace PocketPet
{
    /// Design life pieces: a paint-chip wall, a rack of hanging rugs, a clothes rail, a mood
    /// board on an easel, and party decor for events (balloon arch, string-light posts, a
    /// flower arch, a cake table). Front toward local -z and they fill their size.
    public partial class Town
    {
        public static partial class Fit
        {
            static readonly string[] Chips = { "#F2E8D8", "#E9D3B4", "#D9A77A", "#B86B4B", "#8C3B2E", "#E8C5C1", "#C98B92", "#7A4A5E", "#DCE6D2", "#9DB59A", "#5E7A5A", "#2F4A3A", "#D6E3EC", "#8FB0C8", "#3E6A8A", "#1F2F45", "#EFE6A8", "#D9B44A", "#9A7A2E", "#E6E6E2", "#B9B9B4", "#6E6E6A", "#3A3A38", "#1E1E1F" };

            /// A wall of paint chips in rows, a ledge of sample pots under them. Back at z = 0.
            static void SwatchWall(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Pt("#F6F3EE", 0.2f), 0, h / 2, -0.015f, w, h, 0.03f, true);
                int cols = Mathf.Max(4, Mathf.RoundToInt(w / 0.16f)), rows = Mathf.Max(3, Mathf.RoundToInt((h - 0.7f) / 0.2f));
                for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++)
                    {
                        var hex = Chips[(i * 5 + j * 7 + seed) % Chips.Length];
                        p.Box(Pt(hex, 0.15f), -w / 2 + 0.1f + i * (w - 0.2f) / (cols - 1), 0.7f + j * 0.2f, -0.034f, 0.11f, 0.15f, 0.004f, true);
                    }
                p.Box(Sf("timber", "#B8885A"), 0, 0.55f, -0.1f, w - 0.1f, 0.03f, 0.18f, true);
                for (int i = 0; i < cols / 2; i++)
                {
                    float x = -w / 2 + 0.2f + i * (w - 0.4f) / Mathf.Max(1, cols / 2 - 1);
                    p.Cyl(Pt("#DADDE0", 0.7f), x, 0.565f, -0.1f, 0.045f, 0.09f, 12);
                    p.Cyl(Pt(Chips[(i * 3 + seed) % Chips.Length], 0.3f), x, 0.655f, -0.1f, 0.046f, 0.012f, 12);
                }
                p.Box(Glow("#FFF6E6"), 0, h - 0.05f, -0.06f, w - 0.1f, 0.04f, 0.04f, true);
            }

            /// Rugs hanging on a wall rack, each a different weave. Back at z = 0.
            static void RugRack(Pen p, float w, float h, float d, int seed)
            {
                string[] rugs = { "#B9793E", "#7A4A5E", "#3E6A8A", "#D9CFBC", "#5E7A5A", "#8C3B2E", "#E8C5C1" };
                p.Tube(Steel, V(-w / 2, h - 0.08f, -0.08f), V(w / 2, h - 0.08f, -0.08f), 0.02f, 8);
                foreach (int e in new[] { -1, 1 }) p.Box(Steel, e * (w / 2 - 0.03f), h - 0.08f, -0.04f, 0.04f, 0.06f, 0.08f, true);
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.55f));
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + (i + 0.5f) * w / n, rh = h - 0.3f - (i % 3) * 0.2f;
                    var c = rugs[(i + seed) % rugs.Length];
                    p.Box(Cloth(c), x, h - 0.1f - rh / 2, -0.1f - i * 0.012f, w / n - 0.06f, rh, 0.012f, true);
                    p.Box(Cloth(rugs[(i + seed + 3) % rugs.Length]), x, h - 0.1f - rh / 2, -0.108f - i * 0.012f, w / n - 0.2f, rh - 0.18f, 0.002f, true);
                    for (int k = 0; k < 5; k++) p.Box(Cloth("#F2E8D8"), x - (w / n - 0.12f) / 2 + k * (w / n - 0.12f) / 4, h - 0.12f - rh - 0.03f, -0.1f - i * 0.012f, 0.012f, 0.06f, 0.006f, true);
                }
            }

            /// A clothes rail with hangers and garments in the room's stock colors.
            static void ClothesRail(Pen p, float w, float h, float d, int seed)
            {
                string[] c = Look.Stock ?? new[] { "#2F3B4A", "#C9B8A6", "#8C3B2E", "#E8E2D4", "#5E7A5A", "#1E1E1F" };
                foreach (int e in new[] { -1, 1 }) { p.Tube(Nickel, V(e * w / 2, 0.02f, 0), V(e * w / 2, h, 0), 0.016f, 8); p.Tube(Nickel, V(e * w / 2, 0.02f, -0.22f), V(e * w / 2, 0.02f, 0.22f), 0.016f, 8); }
                p.Tube(Nickel, V(-w / 2, h, 0), V(w / 2, h, 0), 0.014f, 8);
                int n = Mathf.Max(4, Mathf.RoundToInt(w / 0.09f));
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + 0.08f + i * (w - 0.16f) / (n - 1);
                    var cloth = Cloth(c[(i / 3 + seed) % c.Length]);
                    bool longOne = (i + seed) % 4 == 0;
                    p.Tube(Nickel, V(x, h, 0), V(x, h - 0.07f, 0), 0.004f, 4);
                    p.Box(Pt("#3A2A1E", 0.4f), x, h - 0.08f, 0, 0.012f, 0.02f, 0.4f, true);
                    p.Box(cloth, x, h - 0.08f - (longOne ? 0.55f : 0.36f), 0, 0.03f, longOne ? 1.1f : 0.7f, 0.42f, true);
                }
            }

            /// A mood board on an easel: swatches, a photo, a fabric scrap and a paint chip strip.
            static void MoodBoard(Pen p, float w, float h, float d, int seed)
            {
                Easel(p, w, h, d, seed);
                var b = Lean(p, 0, h * 0.62f, -0.07f, 0, -8);
                b.Box(Pt("#F4F0E8", 0.1f), 0, 0, 0, w * 0.82f, w * 0.62f, 0.015f, true);
                for (int i = 0; i < 6; i++) b.Box(Pt(Chips[(i * 4 + seed * 3) % Chips.Length], 0.15f), -w * 0.33f + (i % 3) * w * 0.12f, w * 0.17f - (i / 3) * w * 0.14f, -0.01f, w * 0.1f, w * 0.12f, 0.002f, true);
                b.Box(Glow("#9FB8C8"), w * 0.17f, w * 0.08f, -0.01f, w * 0.3f, w * 0.22f, 0.002f, true);
                b.Box(Cloth(Look.Accent), w * 0.2f, -w * 0.17f, -0.011f, w * 0.26f, w * 0.12f, 0.003f, true);
            }

            /// A balloon arch for parties, in the room's accent colors.
            static void BalloonArch(Pen p, float w, float h, float d, int seed)
            {
                string[] c = { Look.Accent, "#F4F1EA", Look.Seat, "#E8C5C1" };
                int n = 34;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, a = Mathf.PI * t;
                    float x = -Mathf.Cos(a) * w / 2, y = Mathf.Sin(a) * (h - 0.3f) + 0.15f;
                    for (int k = 0; k < 2; k++) p.Ball(Pt(c[(i + k + seed) % c.Length], 0.75f), x + (k - 0.5f) * 0.12f, y + (k % 2) * 0.08f, (k - 0.5f) * 0.12f, 0.13f + ((i + k) % 3) * 0.02f, 10);
                }
                foreach (int e in new[] { -1, 1 }) p.Cyl(Pt("#3A3D42", 0.4f), e * w / 2, 0, 0, 0.12f, 0.08f, 14);
            }

            /// A post with warm string lights running off it (they run toward local +x).
            static void LightPost(Pen p, float w, float h, float d, int seed)
            {
                var wood = Sf("timber", "#6B4A33");
                p.Box(wood, 0, h / 2, 0, 0.1f, h, 0.1f, true);
                p.Cyl(Pt("#2A2C30", 0.3f), 0, 0, 0, 0.18f, 0.12f, 12);
                var bulb = Glow("#FFD08A");
                int n = Mathf.Max(6, Mathf.RoundToInt(w / 0.4f));
                for (int i = 0; i < n; i++)
                {
                    float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                    float sag = 0.5f;
                    var a = V(t0 * w, h - 0.05f - Mathf.Sin(t0 * Mathf.PI) * sag, 0); var b = V(t1 * w, h - 0.05f - Mathf.Sin(t1 * Mathf.PI) * sag, 0);
                    p.Tube(Pt("#1E1E1F", 0.2f), a, b, 0.004f, 3);
                    p.Ball(bulb, a.x, a.y - 0.05f, 0, 0.035f, 8);
                }
            }

            /// A flower arch for weddings: two posts and a curved top woven with blooms.
            static void FlowerArch(Pen p, float w, float h, float d, int seed)
            {
                var wood = Pt("#F4F1EA", 0.3f);
                string[] bloom = { "#F4F1EA", "#E8C5C1", "#C98B92", "#F2E8D8", "#9DB59A" };
                foreach (int e in new[] { -1, 1 }) p.Box(wood, e * w / 2, (h - 0.4f) / 2, 0, 0.08f, h - 0.4f, 0.08f, true);
                for (int i = 0; i <= 18; i++)
                {
                    float a = Mathf.PI * i / 18f, x = -Mathf.Cos(a) * w / 2, y = h - 0.4f + Mathf.Sin(a) * 0.4f;
                    p.Ball(Pt(bloom[(i + seed) % bloom.Length], 0.2f), x, y, 0, 0.11f, 8);
                    if (i % 2 == 0) p.Ball(Pt("#5E7A5A", 0.2f), x, y - 0.08f, 0.05f, 0.08f, 6);
                }
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) p.Ball(Pt(bloom[(i + seed + 2) % bloom.Length], 0.2f), e * w / 2 + (i % 2 - 0.5f) * 0.08f, 0.4f + i * 0.28f, 0.02f, 0.09f, 7);
            }

            /// A dessert table: cloth to the floor, a tiered cake, cupcakes and a little sign.
            static void CakeTable(Pen p, float w, float h, float d, int seed)
            {
                DressedTable(p, w, h, d, seed);
                float y = h;
                var icing = Pt("#F8F4EC", 0.35f);
                for (int i = 0; i < 3; i++) { float r = 0.2f - i * 0.05f; p.Cyl(icing, 0, y, 0, r, 0.13f, 18); p.Cyl(Pt(Look.Accent, 0.4f), 0, y + 0.1f, 0, r + 0.004f, 0.015f, 18); y += 0.13f; }
                for (int i = 0; i < 8; i++) { float x = -w / 2 + 0.2f + (i % 4) * 0.13f, z = -d / 4 + (i / 4) * 0.13f; p.Cyl(Pt("#C98F5E", 0.3f), x, h, z, 0.03f, 0.04f, 8); p.Ball(Pt(i % 2 == 0 ? Look.Accent : "#F8F4EC", 0.3f), x, h + 0.045f, z, 0.032f, 8); }
                p.Box(Pt("#2A2C30", 0.3f), w / 2 - 0.2f, h + 0.12f, 0, 0.18f, 0.24f, 0.015f, true);
            }
        }
    }
}
