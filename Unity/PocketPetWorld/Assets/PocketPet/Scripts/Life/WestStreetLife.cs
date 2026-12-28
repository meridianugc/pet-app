using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What makes a street in the West look lived in: small fronts between the shops (a stair door, a coffee window, a news
    /// stand, a show window, bank machines, a painted wall), what shops put out on the sidewalk, cars along the curb, meters,
    /// news boxes and bus stops, drains and patches in the road, and awnings and balconies upstairs.
    public partial class Town
    {
        // ---------- Between the shops ----------

        static readonly string[] SlimPaint = { "#1F4E57", "#7A2E2A", "#2F4A3C", "#C98A2B", "#26324F", "#8A4B24", "#4C6B7A", "#A8425A" };

        /// Fills a stretch of ground floor that has no shop, a few metres at a time.
        void SlimFronts(CityFronts fronts, Side e, float a, float b, Material stone, int seed)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt((b - a) / 3.1f)); float w = (b - a) / n;
            for (int i = 0; i < n; i++) { float x0 = a + i * w, x1 = x0 + w; int s = Mathf.Abs(seed * 5 + i * 3 + (int)(a * 2)); fronts.Details.Add(d => SlimFront(fronts, d, e, x0, x1, stone, s)); }
        }

        void SlimFront(CityFronts fronts, Kit d, Side e, float x0, float x1, Material stone, int seed)
        {
            const float high = 3.2f; int kind = seed % 6; float mid = (x0 + x1) / 2, w = x1 - x0, deep = kind == 5 ? 0.12f : kind == 0 ? 0.55f : 0.85f; string hex = SlimPaint[seed / 6 % SlimPaint.Length];
            var paint = Pt(hex, 0.45f); var wall = kind == 4 ? Sf("tile", "#D9DEE0") : kind == 5 ? Sf("stucco", "#F0C9A0") : Sf("plaster", "#EFE6D3"); var dark = Pt("#1B1D20", 0.4f); var warm = Shapes.Glow(Shapes.Hex("#FFE3B4")); var brass = Pt("#C9A45C", 0.7f); var wood = Sf("timber", "#8A6038");
            var turn = e.Turn; void Box(Material m, float x, float y, float o, float sx, float sy, float sz, bool under = true) => d.Box(m, e.P(x, y, o), V(sx, sy, sz), turn, Vector2.one * 0.5f, true, under);
            // The opening: its back, its sides, its lintel and its floor.
            e.Wall(d, wall, x0, x1, 0, high, -deep); foreach (float x in new[] { x0 + 0.09f, x1 - 0.09f }) Box(stone, x, high / 2, -deep / 2 + 0.02f, 0.18f, high, deep + 0.08f, false); Box(paint, mid, high - 0.06f, -deep / 2, w, 0.12f, deep, true); Box(stone, mid, 0.03f, -deep / 2 + 0.05f, w, 0.06f, deep + 0.1f, false);
            float half = w / 2 - 0.2f; void Name(string text, float y = 3.62f) { var t = new GameObject("Small sign").transform; t.SetParent(fronts.Near.transform, false); t.SetPositionAndRotation(e.P(mid, y, 0.085f), turn); Letters(t, Vector3.zero, text, Shapes.Hex("#FBF3E0"), half * 1.8f, 0.42f); }
            void Shade(string cloth, float reach) { var ma = Sf("weave", cloth); var mb = Sf("weave", "#F4ECDB"); int n = 8; for (int i = 0; i < n; i++) { float a = x0 + w * i / n, b = x0 + w * (i + 1) / n; var m = i % 2 == 0 ? ma : mb; Vector3 p = e.P(a, 3.1f, 0.06f), q = e.P(b, 3.1f, 0.06f), r = e.P(b, 2.55f, reach), s = e.P(a, 2.55f, reach), v = Vector3.down * 0.2f; d.Quad(m, s, p, q, r, Vector2.zero, Vector2.up * 0.5f, new Vector2(0.2f, 0.5f), Vector2.right * 0.2f); d.Quad(m, r, q, p, s, Vector2.zero, Vector2.up * 0.5f, new Vector2(0.2f, 0.5f), Vector2.right * 0.2f); d.Quad(m, s + v, s, r, r + v, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.2f, 0.1f), Vector2.right * 0.2f); d.Quad(m, r + v, r, s, s + v, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.2f, 0.1f), Vector2.right * 0.2f); } }
            switch (kind)
            {
                case 0:
                {
                    // The door to the apartments upstairs: paneled, glass over it, bells, mail slots and a lamp each side.
                    float dx = mid; Box(paint, dx, 1.1f, -deep + 0.05f, 1.02f, 2.14f, 0.07f); foreach (float y in new[] { 0.5f, 1.05f }) foreach (int s in new[] { -1, 1 }) Box(Pt(hex, 0.7f), dx + s * 0.24f, y, -deep + 0.09f, 0.36f, 0.42f, 0.02f); Box(FarPane, dx, 1.72f, -deep + 0.09f, 0.7f, 0.62f, 0.015f); Box(warm, dx, 2.44f, -deep + 0.06f, 1.02f, 0.36f, 0.02f); Box(brass, dx + 0.4f, 1.02f, -deep + 0.12f, 0.05f, 0.2f, 0.06f);
                    foreach (int s in new[] { -1, 1 }) { Box(stone, dx + s * 0.62f, 1.35f, -deep + 0.08f, 0.2f, 2.7f, 0.16f); float lx = dx + s * 0.9f; if (half > 1.05f) { Box(dark, lx, 2.05f, -deep + 0.1f, 0.12f, 0.1f, 0.18f); d.Cyl(warm, e.P(lx, 1.78f, -deep + 0.16f), 0.07f, 0.24f, 10); d.Cyl(dark, e.P(lx, 2.0f, -deep + 0.16f), 0.1f, 0.06f, 10, true, 0.5f, 0.04f); } } Box(stone, dx, 2.75f, -deep + 0.1f, 1.5f, 0.16f, 0.24f);
                    if (half > 1.1f) { float bx = dx - half + 0.14f; Box(brass, bx, 1.4f, -deep + 0.03f, 0.24f, 0.46f, 0.04f); for (int i = 0; i < 8; i++) Box(dark, bx - 0.05f + i % 2 * 0.1f, 1.25f + i / 2 * 0.09f, -deep + 0.055f, 0.045f, 0.03f, 0.01f); for (int i = 0; i < 6; i++) Box(Pt("#8D9399", 0.7f), dx + half - 0.24f + i % 2 * 0.17f - 0.08f, 1.05f + i / 2 * 0.17f, -deep + 0.05f, 0.16f, 0.15f, 0.08f); }
                    d.Box(Sf("weave", "#4A3B30"), e.P(dx, 0.075f, 0.1f), V(1.0f, 0.02f, 0.6f), turn, Vector2.one * 0.5f); Box(paint, dx, 3.62f, 0.06f, 0.9f, 0.5f, 0.03f); { var t = new GameObject("House number").transform; t.SetParent(fronts.Near.transform, false); t.SetPositionAndRotation(e.P(dx, 3.62f, 0.09f), turn); Letters(t, Vector3.zero, (1200 + seed * 7 % 390).ToString(), Shapes.Hex("#FBF3E0"), 0.8f, 0.36f); }
                    break;
                }
                case 1:
                {
                    // A window to order at: a counter, the machine, cups, a lit menu, two stools.
                    bool taco = seed / 6 % 2 == 1; Box(paint, mid, 0.5f, -0.06f, w - 0.36f, 1.0f, 0.12f); Box(wood, mid, 1.04f, 0.1f, w - 0.3f, 0.07f, 0.6f); Box(Pt("#2A2420", 0.2f), mid, 2.3f, -deep + 0.05f, half * 1.8f, 0.7f, 0.04f); for (int i = 0; i < 3; i++) { Box(Shapes.Glow(Shapes.Hex("#F7EBCB")), mid + (i - 1) * half * 0.6f, 2.3f, -deep + 0.08f, half * 0.52f, 0.58f, 0.02f); for (int j = 0; j < 4; j++) Box(Pt(j == 0 ? hex : "#5B5248", 0.2f), mid + (i - 1) * half * 0.6f, 2.5f - j * 0.12f, -deep + 0.095f, half * (0.4f - j % 2 * 0.1f), 0.035f, 0.006f); }
                    Box(Pt("#C9CDD0", 0.8f), mid - half * 0.55f, 1.28f, -0.5f, 0.55f, 0.42f, 0.4f); Box(dark, mid - half * 0.55f, 1.22f, -0.29f, 0.4f, 0.16f, 0.03f); foreach (int s in new[] { -1, 1 }) Box(dark, mid - half * 0.55f + s * 0.12f, 1.33f, -0.24f, 0.05f, 0.04f, 0.14f); for (int i = 0; i < 8; i++) d.Cyl(Pt(i % 3 == 0 ? hex : "#F4EFE4", 0.4f), e.P(mid + half * 0.12f + i % 4 * 0.13f, 1.08f, -0.42f + i / 4 * 0.16f), 0.035f, 0.11f, 9, true, 0.5f, 0.045f); d.Dome(Pt("#F4F1E8", 0.8f), e.P(mid + half * 0.75f, 1.08f, 0.05f), 0.13f, 0.12f, 12, 4);
                    for (int i = 0; i < 2; i++) { float x = mid + (i * 2 - 1) * half * 0.45f; d.Cyl(dark, e.P(x, 0, 0.72f), 0.17f, 0.03f, 14); d.Cyl(dark, e.P(x, 0.03f, 0.72f), 0.025f, 0.66f, 8); d.Cyl(Pt(hex, 0.5f), e.P(x, 0.69f, 0.72f), 0.17f, 0.06f, 14); } Shade(hex, 1.05f); Box(paint, mid, 3.62f, 0.06f, half * 1.9f, 0.56f, 0.03f); Name(taco ? "TACOS  TO  GO" : "COFFEE  WINDOW"); Box(warm, mid, 3.05f, -0.3f, half, 0.03f, 0.1f); break;
                }
                case 2:
                {
                    // The news stand: covers up the steps, papers in front, sweets on the shelf.
                    string[] cover = { "#C8322E", "#E8C36A", "#2F6FA8", "#F1EFE8", "#4C8B3B", "#E07FA0", "#26324F", "#E0762B", "#8E6CC8" };
                    for (int r = 0; r < 5; r++) { float y = 0.62f + r * 0.44f, o = -deep + 0.36f - r * 0.06f; Box(wood, mid, y - 0.2f, o, half * 1.96f, 0.04f, 0.2f); int n = Mathf.FloorToInt(half * 2 / 0.3f); for (int i = 0; i < n; i++) { float x = mid - half + 0.16f + i * (half * 2 - 0.3f) / Mathf.Max(1, n - 1); var c = Pt(cover[(i * 5 + r * 3 + seed) % 9], 0.5f); Box(c, x, y, o + 0.02f, 0.24f, 0.33f, 0.02f); Box(Pt(cover[(i * 2 + r + seed + 4) % 9], 0.5f), x, y - 0.03f, o + 0.034f, 0.16f, 0.17f, 0.006f); Box(Pt("#FBF8F0", 0.4f), x, y + 0.12f, o + 0.034f, 0.2f, 0.045f, 0.006f); } }
                    for (int i = 0; i < 3; i++) { float x = mid + (i - 1) * half * 0.6f; Box(wood, x, 0.2f, 0.12f, half * 0.5f, 0.36f, 0.34f); for (int j = 0; j < 3; j++) Box(Pt("#E9E3D2", 0.1f), x, 0.4f + j * 0.03f, 0.12f, half * 0.44f, 0.026f, 0.28f); Box(Pt("#4A4640", 0.1f), x, 0.482f, 0.02f, half * 0.4f, 0.004f, 0.05f); }
                    Shade("#2F6B4A", 0.9f); Box(Pt("#2F6B4A", 0.4f), mid, 3.62f, 0.06f, half * 1.9f, 0.56f, 0.03f); Name("NEWS"); Box(warm, mid, 3.02f, -0.35f, half * 1.2f, 0.04f, 0.1f); break;
                }
                case 3:
                {
                    // A show window: a stage behind glass with a lamp, chairs, vases and pictures.
                    Box(paint, mid, 0.3f, -0.04f, w - 0.36f, 0.6f, 0.14f); Box(wood, mid, 0.6f, -deep / 2, w - 0.36f, 0.05f, deep - 0.1f); Box(brass, mid, 0.66f, 0.03f, w - 0.36f, 0.05f, 0.05f); Box(brass, mid, 2.96f, 0.03f, w - 0.36f, 0.05f, 0.05f); int n = w > 3.6f ? 3 : 2; for (int i = 0; i <= n; i++) Box(paint, Mathf.Lerp(x0 + 0.2f, x1 - 0.2f, i / (float)n), 1.8f, 0.02f, 0.06f, 2.4f, 0.08f);
                    for (int i = 0; i < 3; i++) { float x = mid + (i - 1) * half * 0.62f; Box(Pt(SlimPaint[(seed + i * 3) % 8], 0.4f), x, 2.25f, -deep + 0.04f, half * 0.46f, 0.72f, 0.03f); Box(Pt("#F4E6C6", 0.4f), x, 2.2f, -deep + 0.06f, half * 0.3f, 0.36f, 0.01f); d.Cyl(Sf("ashlar", "#E9E1D2"), e.P(x, 0.62f, -deep * 0.55f), 0.16f, 0.36f + i % 2 * 0.24f, 14); float top = 0.98f + i % 2 * 0.24f; d.Dome(Pt(SlimPaint[(seed * 2 + i) % 8], 0.75f), e.P(x, top, -deep * 0.55f), 0.13f, 0.2f, 14, 5); d.Cyl(Pt(SlimPaint[(seed * 2 + i) % 8], 0.75f), e.P(x, top + 0.16f, -deep * 0.55f), 0.05f, 0.14f, 12, true, 0.5f, 0.07f); for (int j = 0; j < 4; j++) d.Tube(Pt("#7E9A56", 0.2f), e.P(x, top + 0.28f, -deep * 0.55f), e.P(x + (j - 1.5f) * 0.09f, top + 0.62f + j % 2 * 0.1f, -deep * 0.55f), 0.008f, 4, false); }
                    for (int i = 0; i < 4; i++) d.Dome(warm, e.P(mid + (i - 1.5f) * half * 0.45f, 3.04f, -deep * 0.4f), 0.05f, -0.05f, 8, 2); Box(paint, mid, 3.62f, 0.06f, half * 1.9f, 0.56f, 0.03f); Name(new[] { "GALLERY", "HOME & CLAY", "ANTIQUES", "FRAMES" }[seed / 6 % 4]); break;
                }
                case 4:
                {
                    // Bank machines in a tiled corner.
                    int n = w > 3.4f ? 2 : 1; for (int i = 0; i < n; i++) { float x = n == 1 ? mid : mid + (i * 2 - 1) * 0.75f; Box(Pt("#2A3C56", 0.6f), x, 1.15f, -deep + 0.2f, 0.9f, 2.0f, 0.36f); Box(Shapes.Glow(Shapes.Hex("#7FC4F2")), x, 1.52f, -deep + 0.39f, 0.52f, 0.36f, 0.02f); Box(Pt("#C9CDD0", 0.8f), x, 1.18f, -deep + 0.45f, 0.6f, 0.05f, 0.18f); for (int j = 0; j < 12; j++) Box(dark, x - 0.09f + j % 3 * 0.09f, 1.215f, -deep + 0.4f + j / 3 * 0.035f, 0.06f, 0.012f, 0.024f); Box(dark, x, 0.98f, -deep + 0.39f, 0.4f, 0.05f, 0.03f); Box(Shapes.Glow(Shapes.Hex("#4BE38A")), x + 0.28f, 1.36f, -deep + 0.39f, 0.08f, 0.03f, 0.02f); Box(Shapes.Glow(Shapes.Hex("#DCEBFA")), x, 2.02f, -deep + 0.39f, 0.7f, 0.2f, 0.02f); }
                    d.Cyl(Pt("#30343A", 0.5f), e.P(x1 - 0.5f, 0.06f, -deep + 0.35f), 0.16f, 0.6f, 14); Box(Shapes.Glow(Shapes.Hex("#EAF2FF")), mid, 3.1f, -deep / 2, half * 1.2f, 0.03f, 0.2f); Box(Pt("#2A3C56", 0.5f), mid, 3.62f, 0.06f, half * 1.9f, 0.56f, 0.03f); Name("BANK OF THE BAY"); break;
                }
                default:
                {
                    // A painted wall: the sun going down behind a palm and the waves. A planter bench under it.
                    string[] band = { "#F2A65A", "#EE7F5C", "#D95A66", "#8C4A78" }; for (int i = 0; i < 4; i++) Box(Pt(band[i], 0.2f), mid, 3.0f - i * 0.42f, -deep + 0.012f, half * 2, 0.42f, 0.012f); d.Tube(Pt("#FFE08A", 0.3f), e.P(mid + half * 0.25f, 1.75f, -deep + 0.01f), e.P(mid + half * 0.25f, 1.75f, -deep + 0.03f), 0.46f, 28); for (int i = 0; i < 4; i++) Box(Pt(i % 2 == 0 ? "#2F7F86" : "#4FB3BF", 0.3f), mid, 1.3f - i * 0.22f, -deep + 0.036f, half * 2, 0.22f, 0.012f);
                    float px = mid - half * 0.45f; for (int i = 0; i < 6; i++) d.Tube(Pt("#26324F", 0.2f), e.P(px + i * i * 0.012f, 0.9f + i * 0.28f, -deep + 0.05f), e.P(px + (i + 1) * (i + 1) * 0.012f, 1.18f + i * 0.28f, -deep + 0.05f), 0.035f, 5, false); for (int i = 0; i < 7; i++) { float a = (20 + i * 23) * Mathf.Deg2Rad; Vector3 top = e.P(px + 0.43f, 2.6f, -deep + 0.055f), m1 = top + e.Right * Mathf.Cos(a) * 0.36f + Vector3.up * (Mathf.Sin(a) * 0.3f), tip = top + e.Right * Mathf.Cos(a) * 0.66f + Vector3.up * (Mathf.Sin(a) * 0.36f - 0.2f); d.Tube(Pt("#26324F", 0.2f), top, m1, 0.03f, 4, false, 0.045f); d.Tube(Pt("#26324F", 0.2f), m1, tip, 0.045f, 4, false, 0.008f); }
                    Box(Sf("concrete", "#C9C1B1"), mid, 0.24f, 0.26f, half * 1.8f, 0.48f, 0.5f); Box(Sf("dirt", "#5A4634"), mid, 0.485f, 0.26f, half * 1.7f, 0.02f, 0.4f); var p = new Pen(d, e.P(mid, 0, 0.26f).x, e.P(mid, 0, 0.26f).z, turn.eulerAngles.y); for (int i = 0; i < 5; i++) if (i % 2 == 0) Agave(p, -half * 0.75f + i * half * 0.38f, 0, 0.42f, seed + i, 0.48f); else Shrub(p, -half * 0.75f + i * half * 0.38f, 0, 0.24f, "5B8B45", i == 1 ? "#E07FA0" : "#F0B03C", seed + i, 0.46f); break;
                }
            }
        }

        /// Upstairs in the West: striped awnings over some windows, shutters by others, small balconies with plants.
        static void CoastWall(Kit k, TowerStyle s, Side e, int floors, int seed)
        {
            Bays(s, e.Wide, out int n, out float pier); float bay = s.Cell.x, fh = s.Cell.y, l = s.Win.x; int h = Mathf.Abs(seed), way = h % 4; if (bay - l * 2 > 3.4f) return; var cloth = Sf("weave", SlimPaint[h / 4 % 8]); var pale = Sf("weave", "#F4ECDB"); var shut = Pt(SlimPaint[h / 3 % 8], 0.35f); var iron = Pt("#23272B", 0.5f); bool escape = EscapeAt(s, e, seed, out _, out _);
            for (int f = 0; f < Mathf.Min(floors, 5); f++) for (int b = 0; b < n; b++)
            {
                if (escape && b >= EscapeBay && b < EscapeBay + 2) continue; float x0 = pier + b * bay + l, x1 = pier + (b + 1) * bay - l, y = ShopTall + f * fh, top = y + s.Win.z, sill = y + s.Win.y, mid = (x0 + x1) / 2; int r = (h * 13 + f * 7 + b * 5) % 17; if (r == 3 || r == 9 || r == 6) continue;
                if (way == 0 || way == 2 && r % 3 == 0)
                {
                    const int N = 4; for (int i = 0; i < N; i++) { float a = Mathf.Lerp(x0 - 0.08f, x1 + 0.08f, i / (float)N), c = Mathf.Lerp(x0 - 0.08f, x1 + 0.08f, (i + 1f) / N); var m = i % 2 == 0 ? cloth : pale; Vector3 p0 = e.P(a, top + 0.12f, 0.06f), p1 = e.P(c, top + 0.12f, 0.06f), q0 = e.P(a, top - 0.42f, 0.62f), q1 = e.P(c, top - 0.42f, 0.62f), v = Vector3.down * 0.14f; k.Quad(m, q0, p0, p1, q1, Vector2.zero, Vector2.up * 0.4f, new Vector2(0.2f, 0.4f), Vector2.right * 0.2f); k.Quad(m, q1, p1, p0, q0, Vector2.zero, Vector2.up * 0.4f, new Vector2(0.2f, 0.4f), Vector2.right * 0.2f); k.Quad(m, q0 + v, q0, q1, q1 + v, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.2f, 0.1f), Vector2.right * 0.2f); }
                }
                else if (way == 1 && l > 0.42f) foreach (int g in new[] { -1, 1 }) { float x = g < 0 ? x0 - 0.21f : x1 + 0.21f; k.Box(shut, e.P(x, (top + sill) / 2, 0.035f), V(0.34f, top - sill, 0.06f), e.Turn, Vector2.one * 0.5f, true, true); for (float q = sill + 0.12f; q < top - 0.06f; q += 0.16f) k.Box(shut, e.P(x, q, 0.075f), V(0.26f, 0.05f, 0.03f), e.Turn * Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f, true, true); }
                else if (way == 3 && (b + f) % 3 == 0)
                {
                    float by = sill - 0.16f; k.Box(s.Stone, e.P(mid, by, 0.36f), V(x1 - x0 + 0.4f, 0.12f, 0.72f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float q in new[] { 0.12f, 0.92f }) { k.Box(iron, e.P(mid, by + q, 0.69f), V(x1 - x0 + 0.38f, 0.035f, 0.035f), e.Turn, Vector2.one * 0.5f, true, true); foreach (int g in new[] { -1, 1 }) k.Box(iron, e.P(mid + g * ((x1 - x0) / 2 + 0.17f), by + q, 0.36f), V(0.035f, 0.035f, 0.68f), e.Turn, Vector2.one * 0.5f, true, true); }
                    for (float x = x0 - 0.17f; x < x1 + 0.2f; x += 0.14f) k.Box(iron, e.P(x, by + 0.5f, 0.69f), V(0.014f, 0.82f, 0.014f), e.Turn, Vector2.one * 0.5f, false); k.Cyl(Sf("rooftile", "#B8633F"), e.P(x1 - 0.1f, by + 0.06f, 0.42f), 0.12f, 0.24f, 10, true, 0.5f, 0.16f); k.Dome(LeafMat("4C7D3A"), e.P(x1 - 0.1f, by + 0.28f, 0.42f), 0.24f, 0.42f, 9, 4);
                }
            }
        }

        // ---------- Out on the sidewalk ----------

        /// What each shop of a block puts out by its door: tables, racks, buckets, bikes and a board with today's news.
        void ShopsPutOut(CityFronts fronts, int most = 1)
        {
            foreach (var (unit, at, turn) in fronts.Shops)
            {
                if (unit >= LobbyUnit && unit < LobbyUnit + 100) continue; var s = ShopOf(unit); float door = UnitDoor(unit), yaw = turn.eulerAngles.y; int id = unit; var spot = at; var face = turn;
                fronts.Details.Add(d =>
                {
                    // A pen that writes with -z toward the street, x along the front.
                    var p = new Pen(d, spot.x, spot.z, yaw); var iron = Pt("#2A2C30", 0.5f); var wood = Sf("timber", "#7E5938"); string[] hue = { "#C8452F", "#2F7F86", "#E8C36A", "#4C6B7A", "#E07FA0", "#4C8B3B" };
                    float a = door > 1 ? -2.6f : door < -1 ? 2.6f : -3.0f, b = door > 1 ? -0.4f : door < -1 ? 0.4f : 3.0f;      // two clear places beside the door
                    switch (s.Kind)
                    {
                        case "bakery": case "deli": case "diner":
                            foreach (float x in new[] { a, b }) { RoundTable(new Pen(d, p.P(x, 0, -0.95f).x, p.P(x, 0, -0.95f).z, yaw), "#8A5E3A", 0.3f); foreach (int g in new[] { -1, 1 }) { var c = p.P(x + g * 0.6f, 0, -0.95f); Chair(new Pen(d, c.x, c.z, yaw + (g < 0 ? 90 : 270)), g < 0 ? s.Awning ?? "#8A5E3A" : "#8A5E3A", iron); } var t = p.P(x, 0, -0.95f); Cup(new Pen(d, t.x, t.z, yaw), 0.05f, 0.755f, 0.06f); d.Cyl(Pt("#EFEDE6", 0.6f), p.P(x - 0.1f, 0.75f, -1.0f), 0.09f, 0.012f, 12); } break;
                        case "flowers": for (int i = 0; i < 9; i++) { var q = p.P(a - 1.1f + i % 5 * 0.46f, 0, -0.5f - i / 5 * 0.45f); Bucket(new Pen(d, q.x, q.z, yaw + i * 20), i); } break;
                        case "clothes": p.Tube(Nickel, V(a - 0.8f, 1.5f, -0.8f), V(a + 0.8f, 1.5f, -0.8f), 0.018f); foreach (int g in new[] { -1, 1 }) { p.Tube(Nickel, V(a + g * 0.8f, 0.06f, -0.8f), V(a + g * 0.8f, 1.5f, -0.8f), 0.018f); p.Tube(Nickel, V(a + g * 0.8f, 0.06f, -1.05f), V(a + g * 0.8f, 0.06f, -0.55f), 0.018f); } for (int i = 0; i < 14; i++) p.Box(Sf("weave", hue[(i * 5 + id) % 6]), a - 0.68f + i * 0.105f, 1.05f - i % 3 * 0.04f, -0.8f, 0.045f, 0.78f + i % 3 * 0.08f, 0.42f, true); break;
                        case "books": p.Box(wood, a, 0.42f, -0.75f, 1.5f, 0.08f, 0.62f, true); foreach (int g in new[] { -1, 1 }) foreach (int h in new[] { -1, 1 }) p.Box(wood, a + g * 0.68f, 0.38f, -0.75f + h * 0.26f, 0.06f, 0.76f, 0.06f); p.Box(wood, a, 0.78f, -0.75f, 1.5f, 0.05f, 0.62f, true); for (int i = 0; i < 40; i++) p.Box(Pt(hue[(i * 7 + id) % 6], 0.3f), a - 0.68f + i % 20 * 0.071f, 0.93f - i % 4 * 0.012f, -0.6f - i / 20 * 0.28f, 0.055f, 0.25f - i % 4 * 0.024f, 0.18f); break;
                        case "parts": { var q0 = p.P(a, 0, -0.9f); for (int i = 0; i < 3; i++) { var q = p.P(a - 0.7f + i * 0.7f, 0, -0.85f); Bike(d, q, yaw + 14, hue[(i + id) % 6]); } } break;
                        case "toys": p.Box(Pt("#5B5FC7", 0.4f), a, 0.32f, -0.7f, 1.0f, 0.6f, 0.7f); for (int i = 0; i < 16; i++) p.Ball(Pt(hue[i % 6], 0.6f), a - 0.36f + i % 4 * 0.24f, 0.58f + i % 3 * 0.03f, -0.95f + i / 4 * 0.17f, 0.12f, 9); break;
                        default: foreach (float x in new[] { door - 1.5f, door + 1.5f }) { if (Mathf.Abs(x) > 4.2f) continue; p.Cyl(Sf("concrete", "#A39A8B", 2), x, 0, -0.55f, 0.2f, 0.46f, 16, 0.27f); for (int i = 0; i < 3; i++) p.Ball(LeafMat(i == 1 ? "4F7F3F" : "3E6A34"), x, 0.44f + i * 0.24f, -0.55f, 0.26f - i * 0.055f, 11); } break;
                    }
                    // A small sign hung out over the walk, so you can read the street along it.
                    float sx = door > 1 ? -4.1f : 4.1f; p.Tube(iron, V(sx, 3.1f, 0), V(sx, 3.1f, -0.95f), 0.018f); foreach (float z in new[] { -0.3f, -0.85f }) p.Tube(iron, V(sx, 3.1f, z), V(sx, 2.98f, z), 0.01f, 4); p.Box(Pt(s.Color, 0.45f), sx, 2.72f, -0.575f, 0.06f, 0.52f, 0.72f, true); p.Box(Pt("#F4ECDB", 0.4f), sx, 2.72f, -0.575f, 0.07f, 0.4f, 0.6f, true); p.Tube(Pt(s.Color, 0.45f), V(sx - 0.04f, 2.72f, -0.575f), V(sx + 0.04f, 2.72f, -0.575f), 0.15f, 16);
                });
            }
        }

        /// The strip along a curb: meters, news boxes, a mailbox, a power box with a picture on it, tree grates, a drain.
        /// z is the curb, side the way from the road to the houses (1 or -1).
        void CurbKit(Kit d, CityFronts fronts, float x0, float x1, float z, int side, int seed, bool bus)
        {
            var steel = Pt("#6E767B", 0.6f); var head = Pt("#30363B", 0.5f); float at = z + side * 0.62f, y = 0.13f; var iron = Pt("#2A2C30", 0.5f); var hole = Pt("#050506", 0.05f);
            for (float x = x0 + 12; x < x1 - 10; x += 6.2f) { d.Cyl(steel, V(x, y, at), 0.028f, 1.05f, 7); d.Box(head, V(x, y + 1.2f, at), V(0.17f, 0.32f, 0.13f), 0, 0.5f, true, true); d.Dome(head, V(x, y + 1.35f, at), 0.085f, 0.08f, 8, 2); d.Box(Pt("#BFE3D0", 0.8f), V(x, y + 1.26f, at - side * 0.068f), V(0.11f, 0.1f, 0.006f)); }
            // News boxes in a row, then the mailbox.
            float nx = x0 + 17 + seed % 3 * 9; string[] c = { "#C8322E", "#E0B330", "#2D5DA8", "#2F6B4A" }; for (int i = 0; i < 4; i++) { var q = V(nx + i * 0.48f, y, at + side * 0.1f); var m = Pt(c[(i + seed) % 4], 0.45f); d.Box(m, q + V(0, 0.68f, 0), V(0.42f, 0.78f, 0.4f), 0, 0.5f, true, true); d.Box(iron, q + V(0, 0.15f, 0), V(0.12f, 0.3f, 0.12f)); foreach (int e in new[] { -1, 1 }) { d.Box(Pt("#EDE7D8", 0.15f), q + V(0, 0.8f, e * 0.205f), V(0.31f, 0.34f, 0.006f)); d.Box(Pt("#3A3632", 0.15f), q + V(0, 0.91f, e * 0.21f), V(0.27f, 0.05f, 0.004f)); } }
            {
                var blue = Pt("#1F4FA0", 0.5f); var m = V(nx + 2.7f, y, at + side * 0.1f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) d.Box(blue, m + V(e * 0.2f, 0.08f, f * 0.18f), V(0.05f, 0.16f, 0.05f)); d.Box(blue, m + V(0, 0.6f, 0), V(0.5f, 0.9f, 0.46f)); d.Tube(blue, m + V(-0.25f, 1.05f, 0), m + V(0.25f, 1.05f, 0), 0.23f, 18); d.Box(Pt("#EDEFF2", 0.4f), m + V(0, 0.75f, side * 0.232f), V(0.34f, 0.12f, 0.006f)); d.Box(iron, m + V(0, 1.12f, side * 0.21f), V(0.36f, 0.04f, 0.04f));
            }
            // The signal box on the corner, painted by the neighborhood.
            { var q = V(x1 - 7.5f, y, at + side * 0.2f); string[] art = { "#4FB3BF", "#F2A65A", "#E07FA0", "#F4E6C6" }; d.Box(Pt(art[seed % 4], 0.35f), q + V(0, 0.72f, 0), V(0.75f, 1.44f, 0.55f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) d.Box(Pt(art[(seed + i + 1) % 4], 0.35f), q + V(0, 0.3f + i * 0.2f, e * 0.278f), V(0.75f, 0.1f, 0.006f), 0, 0.5f, true, true); d.Tube(Pt("#E8C36A", 0.4f), q + V(0.1f, 1.12f, e * 0.27f), q + V(0.1f, 1.12f, e * 0.285f), 0.18f, 20); } }
            // Drains in the gutter with the slot behind.
            for (float x = x0 + 15; x < x1 - 8; x += 31) { float g = z - side * 0.26f; d.Ground(hole, new Rect(x - 0.42f, g - 0.2f, 0.84f, 0.4f), 0.05f); for (int i = 0; i < 9; i++) d.Box(iron, V(x - 0.4f + i * 0.1f, 0.055f, g), V(0.035f, 0.012f, 0.4f)); foreach (int e in new[] { -1, 1 }) d.Box(iron, V(x, 0.055f, g + e * 0.2f), V(0.9f, 0.014f, 0.04f)); d.Box(hole, V(x, 0.09f, z - side * 0.005f), V(0.8f, 0.055f, 0.02f)); }
            if (bus) BusStop(d, fronts, V((x0 + x1) / 2 + 9, y, z + side * 1.5f), side);
        }

        /// A bus shelter: glass on three sides, a bench, a map, its number on a pole.
        void BusStop(Kit d, CityFronts fronts, Vector3 at, int side)
        {
            var steel = Pt("#4A5359", 0.6f); var blue = Pt("#1F5FA8", 0.5f); var p = PenAt(d, at, side > 0 ? 0 : 180); foreach (float x in new[] { -1.9f, 0, 1.9f }) p.Box(steel, x, 1.25f, 0.55f, 0.08f, 2.5f, 0.08f); foreach (float x in new[] { -1.9f, 1.9f }) p.Box(steel, x, 1.25f, -0.55f, 0.08f, 2.5f, 0.08f); p.Box(steel, 0, 2.55f, 0, 4.2f, 0.1f, 1.6f, true); p.Box(blue, 0, 2.55f, -0.82f, 4.2f, 0.24f, 0.05f, true);
            var glass = Pt("#A9C6CF", 0.9f); p.Box(glass, -0.95f, 1.3f, 0.55f, 1.8f, 1.9f, 0.02f); p.Box(glass, 1.95f, 1.3f, 0, 0.02f, 1.9f, 0.95f); p.Box(Shapes.Glow(Shapes.Hex("#F4F1E8")), -1.95f, 1.35f, 0, 0.09f, 1.75f, 1.0f); p.Box(Pt("#E8A23A", 0.4f), -1.95f, 1.6f, 0, 0.1f, 0.8f, 0.8f); p.Box(Pt("#2F7F86", 0.4f), -1.95f, 1.05f, 0, 0.1f, 0.3f, 0.8f);
            for (int i = 0; i < 3; i++) p.Box(Sf("timber", "#A8794C"), 0.3f, 0.46f, 0.1f + i * 0.14f, 2.4f, 0.04f, 0.11f, true); foreach (float x in new[] { -0.7f, 1.3f }) p.Box(steel, x, 0.22f, 0.25f, 0.06f, 0.44f, 0.36f); p.Box(Pt("#F4F1E8", 0.4f), 0.95f, 1.5f, 0.53f, 0.9f, 0.7f, 0.03f); for (int i = 0; i < 5; i++) p.Box(Pt(i % 2 == 0 ? "#C8452F" : "#1F5FA8", 0.4f), 0.95f + (i - 2) * 0.05f, 1.28f + i * 0.11f, 0.51f, 0.7f - i * 0.08f, 0.025f, 0.01f);
            p.Tube(steel, V(2.9f, 0, -0.9f), V(2.9f, 3, -0.9f), 0.04f, 8); var t = new GameObject("Bus sign").transform; t.SetParent(fronts.Near.transform, false); p.Box(blue, 2.9f, 2.7f, -0.9f, 0.05f, 0.62f, 0.5f, true); foreach (int e in new[] { -1, 1 }) Letters(t, p.P(2.9f + e * 0.032f, 2.7f, -0.9f), "BUS\n1  10", Shapes.Hex("#FBF8F0"), 0.46f, 0.5f, (side > 0 ? 0 : 180) - e * 90);
        }

        // ---------- Along the curb ----------

        /// The cars parked round one block, facing the way the lane beside them goes.
        IEnumerator WestCurbCarSteps(int i, int row)
        {
            var k = new Kit { Chart = true }; float x0 = West.StreetX(i + 1) + 10, x1 = West.StreetX(i) - 10; var (z0, z1) = WestRowZ[row]; bool mall = i == 0, strip = i >= 1 && i <= 3; int n = 0;
            float south = new[] { 72f, 144, 220, 299, 376 }[row], north = new[] { 132f, 208, 285, 364, 0 }[row]; bool s = row != 2 || !(strip || mall), t = row < 4 && !(row == 1 && (strip || mall));
            for (float x = x0 + 12.5f; x < x1 - 11; x += 6.2f)
            {
                n++; bool stop = Mathf.Abs(x - (x0 + x1) / 2 - 9) < 8; if (s && !(stop && (row == 0 || row == 3)) && Pick(n)) Car(x, south - 1.1f, 270); if (row == 0 && Pick(n + 31) && Mathf.Abs(x + 300) > 5) Car(x, 57.1f, 90); if (t && Pick(n + 13)) Car(x, north + 1.1f, 90); if (n % 5 == 4) yield return null;
            }
            // The cross streets, clear of the corners.
            float lo = West.StreetX(i + 1) + (i + 1 == 4 || i + 1 == 2 ? 7 : 6), hi = West.StreetX(i) - (i == 4 || i == 2 ? 7 : 6); float a = Mathf.Max(z0, south) + 11, b = Mathf.Min(z1, row < 4 ? north : 397) - 9;
            for (float z = a; z < b; z += 6.2f) { n++; if (Pick(n + 5) && i < 7) Car(lo - 1.1f, z, 0); if (Pick(n + 23) && i >= 0) Car(hi + 1.1f, z, 180); if (n % 5 == 4) yield return null; }
            var steps = k.BuildSteps(root, "Parked cars", true, true); while (steps.MoveNext()) yield return null;
            bool Pick(int q) => (q * 7 + i * 5 + row * 11 + 40) % 11 < 6;
            void Car(float x, float z, float yaw) { BayCar(k, V(x, 0.04f, z), yaw, n * 3 + i * 7 + row + 60); bool along = yaw == 90 || yaw == 270; Solids.Add(along ? new Rect(x - 2.15f, z - 0.85f, 4.3f, 1.7f) : new Rect(x - 0.85f, z - 2.15f, 1.7f, 4.3f)); }
        }

        /// The road itself, worn: manhole lids, tar in the cracks, squares where someone dug, oil where cars wait.
        IEnumerator WestWearSteps(Rect r, bool along, int seed)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); var tar = Pt("#0E0E10", 0.45f); var iron = Surf.Get("brushed", "#3B3A38") ?? Pt("#3B3A38", 0.5f); var hole = Pt("#050506", 0.05f); var patch = Surf.Get("asphalt", "#26262A", 1.2f) ?? tar; const float y = 0.047f;
            for (int i = 0; i < 3; i++) { var c = V(R(r.xMin + 2, r.xMax - 2), y, R(r.yMin + 2, r.yMax - 2)); k.Disc(hole, c, 0.4f, 24); k.Disc(iron, c + Vector3.up * 0.002f, 0.37f, 24); for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (a * a + b * b < 7) k.Box(iron, c + V(a * 0.125f, 0.005f, b * 0.125f), V(0.07f, 0.007f, 0.07f), 45); }
            for (int i = 0; i < 5; i++) { float w = R(1.0f, 2.8f), h = R(0.8f, 1.7f); k.Ground(patch, new Rect(R(r.xMin + 1, r.xMax - w - 1), R(r.yMin + 1, r.yMax - h - 1), w, h), 0.0462f); }
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector2(R(r.xMin + 1, r.xMax - 1), R(r.yMin + 1, r.yMax - 1)); var d = rng.Next(3) == 0 == along ? new Vector2(0.15f, 1) : new Vector2(1, R(-0.25f, 0.25f)); d.Normalize(); int n = rng.Next(5, 12);
                for (int s = 0; s < n; s++) { var q = p + d * R(0.3f, 0.75f); q += new Vector2(-d.y, d.x) * R(-0.14f, 0.14f); if (!r.Contains(q)) break; var o = new Vector2(-(q - p).y, (q - p).x).normalized * R(0.018f, 0.035f); Vector3 a0 = V(p.x - o.x, y, p.y - o.y), a1 = V(q.x - o.x, y, q.y - o.y), b1 = V(q.x + o.x, y, q.y + o.y), b0 = V(p.x + o.x, y, p.y + o.y); k.Quad(tar, a0, a1, b1, b0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(tar, b0, b1, a1, a0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); p = q; }
            }
            var steps = k.BuildSteps(root, "Road wear", false, true); while (steps.MoveNext()) yield return null;
        }

        /// Lists the cars, the wear and the signals of downtown Santa Monica.
        void PlanWestStreetLife()
        {
            for (int i = -1; i < 8; i++) for (int row = 0; row < WestRowZ.Length; row++)
            {
                int n = i, w = row; float x0 = West.StreetX(i + 1), x1 = West.StreetX(i); var (z0, z1) = WestRowZ[w]; if (i < 7) Put("Curb cars " + n + " row " + w, x0, z0 - 18, x1, z1 + 6, 210, West.TownY, t => t.WestCurbCarSteps(n, w));
                if (i == 7) continue; float mid = new[] { 64f, 138, 214, 292, 370 }[w], half = new[] { 7.6f, 5.6f, 5.6f, 6.6f, 5.6f }[w]; bool paved = w == 2 && i >= 0 && i < 4; int seed = n * 17 + w * 5 + 90;
                if (!paved) Put("Road wear", x0 + 12, mid - half, x1 - 12, mid + half, 70, West.TownY, t => t.WestWearSteps(Rect.MinMaxRect(x0 + 12, mid - half, x1 - 12, mid + half), true, seed)); Put("Road wear", x0 - 5.6f, z0 + 4, x0 + 5.6f, z1 - 2, 70, West.TownY, t => t.WestWearSteps(Rect.MinMaxRect(x0 - 5.6f, z0 + 4, x0 + 5.6f, z1 - 2), false, seed + 3));
            }
            foreach (var a in West.Roads)
            {
                if (a.P[0].x > 1 || a.P[0].x < -701 || Mathf.Abs(a.P[0].x - a.P[a.P.Count - 1].x) > 0.1f || Mathf.Abs(a.P[0].z - 64) > 0.1f) continue;
                foreach (var b in new[] { West.Ocean, West.Second, West.Fourth, West.Fifth }) { var one = a; var two = b; float x = a.P[0].x, z = b.P[0].z; Put("Santa Monica corner", x - 14, z - 14, x + 14, z + 14, 230, West.TownY, t => t.LaCornerSteps(one, two)); }
            }
        }
    }
}
