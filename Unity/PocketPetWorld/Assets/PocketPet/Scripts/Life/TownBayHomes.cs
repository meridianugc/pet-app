using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Hills: streets of homes, six kinds of them, each on its own lot with a garden, a drive and
    /// a garage. The houses always stand; porch furniture, plants and fences come out when you're near.
    public partial class Town
    {
        static readonly Dictionary<string, TowerStyle> bayHomeWalls = new Dictionary<string, TowerStyle>();
        /// Home walls: smaller windows than a tower's, with curtains and a warm light at night.
        static TowerStyle BayHomeWall(string set, string hex, string trim, string frame, float bay, Vector4 win, Vector4 bars)
        {
            string id = set + hex + trim + bay; if (bayHomeWalls.TryGetValue(id, out var s)) return s;
            float zoom = set == "brick" ? 1.6f : set == "siding" ? 1.4f : 1;
            s = new TowerStyle { Set = set, Hex = hex, Zoom = zoom, Trim = trim, Frame = frame, Glass = "#C6D4D8", Cell = new Vector4(bay, 3.0f, 1, 4), Win = win, Bars = bars, Life = new Vector4(0.42f, 0.75f, 0.12f, 0), Top = Crown.Homes };
            s.Wall = TowerWall("home" + id, set, hex, zoom, trim, frame, s.Glass, s.Cell, s.Win, s.Bars, s.Life); s.Plain = Surf.Get(set, hex, zoom); s.Stone = set == "stucco" || set == "brick" ? Surf.Get("ashlar", trim) : Pt(trim, 0.3f); return bayHomeWalls[id] = s;
        }

        void HillsBlock(Rect inner, int k, Transform near, Transform far)
        {
            var kit = new Kit { Chart = true }; var f = OpenBay(inner); var lawn = Look.Lawn(0.4f);
            int per = Mathf.Max(2, Mathf.FloorToInt(inner.width / 17.5f)); float wide = inner.width / per; int last = -1;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < per; i++)
                {
                    int seed = k * 7 + side * 3 + i * 5, style = seed * 5 % 6; if (style == last) style = (style + 1) % 6; last = style;
                    var lot = new Rect(inner.xMin + wide * i, side == 1 ? inner.center.y : inner.yMin, wide, inner.height / 2);
                    BayHome(new BayLot(lot, side == 1, 7) { K = kit, F = f }, style, seed);
                }
            CloseFronts(f, kit, "Hills homes " + k);
        }

        void BayHome(BayLot b, int style, int seed)
        {
            var k = b.K; var p = b.Pen(k); float half = Mathf.Min(5.2f, (b.X1 - b.X0) / 2 - 3.4f); float cx = b.X0 + half + 0.9f; const float deep = 9.5f; float gx = b.X1 - 2.6f; bool garage = b.X1 - (cx + half) > 4.2f; var white = Pt("#F3F0E8", 0.35f); var dark = Pt("#2B2E33", 0.4f);
            string Pick(params string[] a) => a[(seed / 3) % a.Length]; Pen H(Kit kit, float x = 0, float z = 0, float yaw = 0, float y = 0) => b.Pen(kit, cx + x, z, yaw, y);
            var foot = b.R(cx - half, cx + half, 0, deep); var h = H(k); float roofTop; Material wall; string doorHex = Pick("#8E2A2A", "#23504A", "#2D4A78", "#B8792E", "#3A2A20"); Material driveMat = Sf("concrete", "#B9B4A8"); const float baseY = 0.45f;
            void Base(Material m) { for (int i = 0; i < 4; i++) b.Side(foot, i).Box(k, m, -0.05f, b.Side(foot, i).Wide + 0.05f, 0, baseY + 0.05f, 0.06f); }
            switch (style)
            {
                case 0:   // Craftsman: deep porch on tapered posts, wide gables, brackets.
                {
                    var s = BayHomeWall("siding", Pick("#6F8468", "#5E7183", "#A08A68", "#7A4F42"), "#F0EBDD", "#F0EBDD", 2.6f, new Vector4(0.62f, 0.75f, 2.35f, 0.1f), new Vector4(2, 2, 0.05f, 0.12f)); wall = s.Plain; Base(Sf("ashlar", "#8E877A", 2)); Shaft(k, s, foot, baseY, 2, seed); roofTop = baseY + 6;
                    var roof = Sf("shingle", Pick("#54504A", "#5F4A3E", "#46525A")); k.Gable(roof, wall, h.P(0, roofTop, deep / 2), half * 2, deep, 3.4f, b.Yaw, 0.8f); h.Box(white, 0, roofTop - 0.02f, -0.05f, half * 2 + 0.2f, 0.28f, 0.16f, true);
                    var porch = h.P(0, 3.15f, -1.4f); k.Gable(roof, null, porch + b.Turn * V(0, 0, 0.1f), half * 2, 3.4f, 0.75f, b.Yaw, 0.35f); h.Box(white, 0, 2.98f, -2.75f, half * 2 + 0.2f, 0.34f, 0.24f, true); h.Box(Sf("planks", "#8A7258"), 0, 0.36f, -1.45f, half * 2, 0.18f, 2.9f); h.Box(Sf("ashlar", "#8E877A", 2), 0, 0.14f, -1.45f, half * 2 - 0.1f, 0.28f, 2.8f);
                    foreach (float x in new[] { -half + 0.45f, -1.5f, 1.5f, half - 0.45f }) { h.Box(Sf("ashlar", "#8E877A", 2), x, 0.75f, -2.65f, 0.6f, 1.5f, 0.6f); k.Tube(white, h.P(x, 1.5f, -2.65f), h.P(x, 2.85f, -2.65f), 0.24f, 4, true, 0.16f); }
                    // A shed dormer with three windows, brackets under the gable ends.
                    var dorm = h.P(0, roofTop + 0.6f, 1.5f); k.Box(wall, dorm + Vector3.up * 0.9f, V(4.2f, 1.8f, 2.6f), b.Yaw); for (int i = 0; i < 3; i++) { h.Box(white, -1.3f + i * 1.3f, roofTop + 1.55f, 0.17f, 1.05f, 1.1f, 0.06f); h.Box(Pt("#3A4C55", 0.9f), -1.3f + i * 1.3f, roofTop + 1.55f, 0.13f, 0.85f, 0.9f, 0.04f); } k.Face(roof, h.P(-2.5f, roofTop + 2.35f, -0.3f), h.P(-2.5f, roofTop + 3.0f, 3.9f), h.P(2.5f, roofTop + 3.0f, 3.9f), h.P(2.5f, roofTop + 2.35f, -0.3f), Vector2.one * 0.5f); h.Box(white, 0, roofTop + 2.34f, -0.28f, 5, 0.12f, 0.1f, true);
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) h.Box(white, e * (half + 0.4f), roofTop + 0.3f + (i == 1 ? 2.6f : 0), deep * (0.08f + i * 0.42f), 0.8f, 0.14f, 0.14f, true); break;
                }
                case 1:   // Painted lady: steep gable, round tower with a witch's hat, spindled porch.
                {
                    var s = BayHomeWall("siding", Pick("#B9C9D6", "#E3C3BE", "#D9CE9C", "#A9C2AC"), "#FFFFFF", "#FFFFFF", 2.1f, new Vector4(0.52f, 0.55f, 2.5f, 0.1f), new Vector4(1, 2, 0.05f, 0.14f)); wall = s.Plain; Base(Sf("brick", "#8C4A38", 2)); Shaft(k, s, foot, baseY, 2, seed); roofTop = baseY + 6; var roof = Sf("shingle", Pick("#4A4E5C", "#5A3E3A", "#3E4E4A")); var accent = Pt(Pick("#7A3B52", "#2F5D73", "#6B4F8A"), 0.4f);
                    k.Gable(roof, Sf("shingle", Pick("#D9A7A0", "#8FB0BE", "#C9A0B4"), 2), h.P(0, roofTop, deep / 2), deep, half * 2, 5.2f, b.Yaw + 90, 0.5f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float t = i / 9f; k.Tube(white, h.P(e * (half + 0.4f) * (1 - t), roofTop - 0.35f + 5.5f * t, -0.5f), h.P(e * (half + 0.4f) * (1 - t - 0.11f), roofTop - 0.35f + 5.5f * (t + 0.11f), -0.5f), 0.09f, 5, false); if (i < 8) k.Dome(accent, h.P(e * (half + 0.4f) * (1 - t - 0.06f), roofTop - 0.55f + 5.5f * (t + 0.05f), -0.5f), 0.12f, 0.16f, 6, 2); }
                    h.Box(white, 0, roofTop + 1.6f, -0.05f, 1.5f, 1.8f, 0.1f); h.Box(Pt("#3A4C55", 0.9f), 0, roofTop + 1.6f, -0.1f, 1.2f, 1.5f, 0.04f); h.Box(white, 0, roofTop + 1.6f, -0.13f, 0.06f, 1.5f, 0.03f);
                    var tc = h.P(-half + 0.4f, 0, 0.6f); k.Cyl(Sf("brick", "#8C4A38", 2), tc, 1.85f, baseY, 20); k.Cyl(wall, tc + Vector3.up * baseY, 1.75f, 7.6f, 20); for (int f = 0; f < 3; f++) { k.Ring(white, tc + Vector3.up * (baseY + 0.05f + f * 2.6f), 1.8f, 0.2f, 20); if (f < 3) for (int i = 0; i < 5; i++) { float a = (-150 + i * 30 - b.Yaw) * Mathf.Deg2Rad; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var at = tc + o * 1.76f + Vector3.up * (baseY + 1.5f + f * 2.6f); if (f == 2) at.y -= 0.3f; var q = Quaternion.LookRotation(-o); k.Box(white, at, V(0.72f, 1.6f, 0.08f), q, Vector2.one, true, true); k.Box(Pt("#3A4C55", 0.9f), at + o * 0.03f, V(0.55f, 1.4f, 0.05f), q, Vector2.one); } } k.Cyl(white, tc + Vector3.up * (baseY + 7.55f), 2.05f, 0.25f, 20); k.Cyl(roof, tc + Vector3.up * (baseY + 7.8f), 2.2f, 4.2f, 20, false, 0.5f, 0.05f); k.Tube(accent, tc + Vector3.up * (baseY + 11.9f), tc + Vector3.up * (baseY + 13), 0.05f, 6); k.Dome(accent, tc + Vector3.up * (baseY + 12.2f), 0.16f, 0.2f, 8, 3);
                    h.Box(Sf("planks", "#B9B4A6"), 1.2f, 0.36f, -1.2f, half * 2 - 2.4f, 0.16f, 2.4f); h.Box(roof, 1.2f, 3.35f, -1.25f, half * 2 - 2.0f, 0.12f, 2.9f, true); h.Box(white, 1.2f, 3.2f, -2.5f, half * 2 - 2.2f, 0.22f, 0.14f, true); int n = 4; for (int i = 0; i <= n; i++) { float x = -half + 2.5f + i * (half * 2 - 2.7f) / n; h.Cyl(white, x, 0.4f, -2.4f, 0.08f, 2.75f, 8); if (i < n && i != 1) { float w = (half * 2 - 2.7f) / n; h.Box(white, x + w / 2, 1.2f, -2.4f, w, 0.07f, 0.09f, true); for (int q = 1; q < 6; q++) h.Box(white, x + w * q / 6, 0.82f, -2.4f, 0.045f, 0.74f, 0.045f); } } for (float x = -half + 2.6f; x < half; x += 0.28f) h.Box(accent, x, 3.0f, -2.42f, 0.05f, 0.22f, 0.05f); break;
                }
                case 2:   // Spanish: stucco, clay tiles, arches, an iron balcony.
                {
                    var s = BayHomeWall("stucco", Pick("#EFE3CC", "#E8CFAE", "#F3ECDF", "#DDB594"), "#CDB893", "#4A3222", 2.9f, new Vector4(0.8f, 0.8f, 2.3f, 0.24f), new Vector4(2, 2, 0.05f, 0)); wall = s.Plain; Base(wall); Shaft(k, s, foot, baseY, 2, seed); roofTop = baseY + 6; var tile = Sf("rooftile", "#B0593A"); k.Hip(tile, h.P(0, roofTop, deep / 2), half * 2, deep, 2.3f, b.Yaw, 0.7f); var wood = Sf("timber", "#5A3A24"); for (float x = -half; x <= half; x += 0.6f) h.Box(wood, x, roofTop - 0.12f, -0.4f, 0.12f, 0.16f, 0.7f, true);
                    // A loggia of three arches with a tiled roof.
                    float w = (half * 2 - 0.4f) / 3; for (int i = 0; i <= 3; i++) { float x = -half + 0.2f + i * w; h.Box(wall, x, 1.5f, -2.3f, 0.5f, 3.0f, 0.5f); h.Box(Sf("ashlar", "#CDB893"), x, 2.0f, -2.3f, 0.6f, 0.14f, 0.6f, true); if (i < 3) for (int q = 0; q < 8; q++) { float a = q * Mathf.PI / 8, c = a + Mathf.PI / 8, r = w / 2 - 0.25f; var pa = h.P(x + w / 2 - Mathf.Cos(a) * r, 2.07f + Mathf.Sin(a) * 0.8f, -2.53f); var pb = h.P(x + w / 2 - Mathf.Cos(c) * r, 2.07f + Mathf.Sin(c) * 0.8f, -2.53f); var ta = pa; var tb = pb; ta.y = tb.y = 3.25f; k.Quad(wall, pa, ta, tb, pb, new Vector2(q * 0.1f, 1), new Vector2(q * 0.1f, 1.6f), new Vector2(q * 0.1f + 0.1f, 1.6f), new Vector2(q * 0.1f + 0.1f, 1)); var into = b.Turn * V(0, 0, 0.46f); k.Quad(wall, pb + into, tb + into, ta + into, pa + into, Vector2.zero, Vector2.up * 0.4f, new Vector2(0.1f, 0.4f), Vector2.right * 0.1f); k.Quad(wall, pa, pb, pb + into, pa + into, Vector2.zero, Vector2.up * 0.2f, new Vector2(0.2f, 0.2f), Vector2.right * 0.2f); } }
                    k.Face(tile, h.P(-half - 0.3f, 3.2f, -2.9f), h.P(-half - 0.3f, 4.1f, 0), h.P(half + 0.3f, 4.1f, 0), h.P(half + 0.3f, 3.2f, -2.9f), Vector2.one * 0.5f); h.Box(wall, 0, 3.3f, -1.2f, half * 2 + 0.2f, 0.12f, 2.3f, true); h.Box(Sf("tile", "#B8694A"), 0, 0.2f, -1.3f, half * 2, 0.4f, 2.6f);
                    var iron = Pt("#1E2022", 0.5f); h.Box(wood, half - 2.4f, 4.35f, -0.1f, 2.6f, 0.14f, 0.3f, true); var tw = b.R(cx + half - 3.0f, cx + half, deep - 3.4f, deep); for (int i = 0; i < 4; i++) { var e = b.Side(tw, i); e.Wall(k, wall, 0, e.Wide, roofTop, roofTop + 3.6f); for (int q = 0; q < 2; q++) { e.Box(k, dark, 0.55f + q * 1.1f, 1.15f + q * 1.1f, roofTop + 2.0f, roofTop + 3.2f, 0.02f); } } k.Hip(tile, V(tw.center.x, roofTop + 3.6f, tw.center.y), 3, 3.4f, 1.3f, 0, 0.4f); break;
                }
                case 3:   // Modern: white boxes and cedar, glass to the floor, flat roofs.
                {
                    var s = BayHomeWall("stucco", "#EDEBE5", "#2B2E33", "#1E2124", 3.4f, new Vector4(0.3f, 0.12f, 2.6f, 0.12f), new Vector4(2, 1, 0.05f, 0)); wall = s.Plain; var cedar = Sf("boards", Pick("#A8713F", "#8E5E38", "#B98A56")); Shaft(k, s, foot, 0.15f, 1, seed); var up = b.R(cx - half - 0.6f, cx + half * 0.55f, -1.6f, deep - 1); Shaft(k, s, up, 3.4f, 1, seed + 1); k.Box(wall, V(up.center.x, 3.27f, up.center.y), V(up.width, 0.28f, up.height), 0, 0.5f, true, true); roofTop = 6.4f; Belt(k, wall, up, 6.4f, 6.85f, 0.35f); k.Ground(Sf("gravel", "#A9A59B"), up, 6.87f); Belt(k, dark, foot, 3.15f, 3.42f, 0.15f); k.Ground(Sf("gravel", "#A9A59B"), foot, 3.43f);
                    var e = b.Side(up, 0); e.Box(k, cedar, e.Wide * 0.58f, e.Wide, 3.4f, 6.4f, 0.1f); for (float x = e.Wide * 0.6f; x < e.Wide; x += 0.28f) e.Box(k, cedar, x, x + 0.09f, 3.4f, 6.4f, 0.2f); e.Box(k, Pt("#3A4C55", 0.9f), e.Wide * 0.68f, e.Wide * 0.9f, 4.1f, 5.7f, 0.22f); foreach (float x in new[] { -half + 0.2f, half * 0.4f }) h.Cyl(Pt("#2B2E33"), x, 0, -1.4f, 0.07f, 3.15f, 8); h.Box(Sf("slabs", "#B4B0A7"), 0, 0.09f, -1.0f, half * 2 + 0.6f, 0.18f, 3.2f);
                    for (float x = half * 0.6f; x < half; x += 0.5f) h.Box(Nickel, x, 3.95f, 0.15f, 0.03f, 1.0f, 0.03f); h.Box(Nickel, half * 0.8f, 4.45f, 0.15f, half * 0.45f, 0.05f, 0.05f, true); for (int i = 0; i < 6; i++) { var pan = h.P(-half + 1.4f + i % 3 * 1.9f, 7.05f, 3.4f + i / 3 * 2.4f); k.Box(Pt("#16243E", 0.85f), pan, V(1.7f, 0.06f, 1.1f), b.Turn * Quaternion.Euler(-18, 0, 0), Vector2.one, true, true); } break;
                }
                case 4:   // Brick Georgian: everything in its place, shutters, columns, two chimneys.
                {
                    var s = BayHomeWall("brick", Pick("#8E4A3A", "#A05A44", "#7A4238"), "#F3EFE4", "#F3EFE4", 2.1f, new Vector4(0.5f, 0.75f, 2.45f, 0.14f), new Vector4(3, 4, 0.03f, 0.12f)); wall = s.Plain; Base(Sf("ashlar", "#B9B2A2")); Shaft(k, s, foot, baseY, 2, seed); roofTop = baseY + 6; Belt(k, white, foot, roofTop - 0.05f, roofTop + 0.3f, 0.3f); for (float x = -half; x <= half; x += 0.36f) h.Box(white, x, roofTop - 0.15f, -0.16f, 0.16f, 0.16f, 0.2f, true); k.Hip(Sf("shingle", "#4C4F54"), h.P(0, roofTop + 0.3f, deep / 2), half * 2, deep, 2.6f, b.Yaw, 0.35f); foreach (int e in new[] { -1, 1 }) { h.Box(wall, e * (half - 0.5f), roofTop + 1.6f, deep / 2, 0.9f, 4.4f, 1.3f); h.Box(Sf("ashlar", "#B9B2A2"), e * (half - 0.5f), roofTop + 3.85f, deep / 2, 1.1f, 0.2f, 1.5f, true); }
                    // The portico.
                    h.Box(Sf("slabs", "#C9C2B2"), 0, 0.22f, -1.2f, 4.2f, 0.44f, 2.4f); foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { 1.1f, 1.7f }) { h.Cyl(white, e * x, 0.44f, -2.0f, 0.17f, 2.75f, 14, 0.13f); h.Box(white, e * x, 0.5f, -2.0f, 0.42f, 0.12f, 0.42f); h.Box(white, e * x, 3.18f, -2.0f, 0.4f, 0.12f, 0.4f, true); } h.Box(white, 0, 3.4f, -1.1f, 4.4f, 0.36f, 2.4f, true); k.Gable(Sf("shingle", "#4C4F54"), white, h.P(0, 3.58f, -1.1f), 2.4f, 4.4f, 1.1f, b.Yaw + 90, 0.15f); int n; float pier; Bays(s, half * 2, out n, out pier); for (int f = 0; f < 2; f++) for (int i = 0; i < n; i++) { float x = -half + pier + i * 2.1f; if (f == 0 && Mathf.Abs(x + 1.05f) < 1.9f) continue; foreach (int e in new[] { 0, 1 }) h.Box(Pt(Pick("#23382E", "#1E2B3E", "#2B2622"), 0.35f), x + (e == 0 ? 0.27f : 1.83f), baseY + 1.6f + f * 3, -0.04f, 0.4f, 1.75f, 0.06f, true); } break;
                }
                default:   // Shingled coast house: cross gable, white trim, a deck on the roof.
                {
                    var s = BayHomeWall("shingle", Pick("#9A8F80", "#8798A0", "#A89474"), "#FFFFFF", "#FFFFFF", 2.4f, new Vector4(0.5f, 0.6f, 2.45f, 0.1f), new Vector4(2, 2, 0.04f, 0.13f)); wall = s.Plain; Base(Sf("cobble", "#8B8A84")); Shaft(k, s, foot, baseY, 2, seed); roofTop = baseY + 6; var roof = Sf("shingle", "#6A6A66"); k.Gable(roof, wall, h.P(0, roofTop, deep / 2), half * 2, deep, 3.6f, b.Yaw, 0.5f); k.Gable(roof, wall, h.P(-half * 0.45f, roofTop, deep * 0.25f - 0.5f), deep * 0.5f + 2, half * 0.95f, 2.9f, b.Yaw + 90, 0.35f); var fr = b.R(cx - half * 0.925f, cx + half * 0.025f, -1.4f, 0); for (int i = 0; i < 4; i++) if (i != 1) { var e = b.Side(fr, i); e.Wall(k, i == 0 ? s.Wall : wall, 0, e.Wide, baseY, roofTop, 0, i == 0 ? 120 : 0, 60); e.Box(k, white, 0, e.Wide, 0, baseY, 0.05f); }
                    h.Box(white, -half * 0.45f, roofTop + 1.4f, -1.5f, 0.95f, 0.95f, 0.08f); h.Box(Pt("#3A4C55", 0.9f), -half * 0.45f, roofTop + 1.4f, -1.55f, 0.72f, 0.72f, 0.04f); h.Box(Sf("planks", "#A9A496"), half * 0.5f, 0.3f, -1.1f, half * 0.96f, 0.22f, 2.4f); h.Box(roof, half * 0.52f, 3.2f, -1.1f, half * 1.0f, 0.12f, 2.6f, true); foreach (float x in new[] { half * 0.1f, half * 0.55f, half * 0.95f }) h.Box(white, x, 1.75f, -2.15f, 0.2f, 2.8f, 0.2f); var wd = h.P(half * 0.35f, roofTop + 3.3f, deep / 2); k.Box(white, wd, V(3.2f, 0.7f, 2.4f), b.Yaw); foreach (int e in new[] { -1, 1 }) { k.Box(white, wd + b.Turn * V(0, 1.2f, e * 1.2f), V(3.2f, 0.06f, 0.06f), b.Yaw); k.Box(white, wd + b.Turn * V(e * 1.6f, 1.2f, 0), V(0.06f, 0.06f, 2.4f), b.Yaw); for (int i = 0; i < 9; i++) k.Box(white, wd + b.Turn * V(-1.6f + i * 0.4f, 0.8f, e * 1.2f), V(0.04f, 0.9f, 0.04f), b.Yaw); }
                    h.Box(Sf("cobble", "#8B8A84"), half + 0.35f, (roofTop + 4.4f) / 2, deep * 0.6f, 0.9f, roofTop + 4.4f, 1.5f); break;
                }
            }
            float floor = style == 3 ? 0.18f : baseY, dx = style == 1 ? half * 0.35f : style == 5 ? half * 0.5f : 0; if (style == 0 || style == 1 || style == 2) h.Box(Sf("brick", "#8C4A38", 1.6f), half * 0.7f, roofTop + 1.6f, deep * 0.72f, 1.0f, 4.6f, 0.8f);
            // The front door, with glass beside it, a lamp, steps down to the path.
            var door = H(k, dx, 0, 0, floor); door.Box(white, 0, 1.25f, -0.05f, 2.1f, 2.5f, 0.14f); door.Box(Pt(doorHex, 0.55f), 0, 1.08f, -0.13f, 0.98f, 2.12f, 0.08f); foreach (int e in new[] { -1, 1 }) { door.Box(Pt("#3A4C55", 0.9f), e * 0.74f, 1.2f, -0.13f, 0.3f, 1.8f, 0.03f); for (int i = 0; i < 2; i++) door.Box(Pt(doorHex, 0.3f), e * 0.23f, 0.6f + i * 0.95f, -0.18f, 0.32f, 0.72f, 0.03f, true); } door.Box(Pt("#3A4C55", 0.9f), 0, 2.28f, -0.13f, 1.7f, 0.22f, 0.03f); k.Dome(Pt("#D9B24A", 0.9f), door.P(0.4f, 1.02f, -0.2f), 0.045f, 0.05f, 7, 2); door.Box(dark, 1.25f, 1.9f, -0.12f, 0.16f, 0.3f, 0.16f, true); door.Box(Shapes.Glow(Shapes.Hex("#FFDFA0")), 1.25f, 1.88f, -0.2f, 0.09f, 0.18f, 0.02f, true);
            float pz = style == 3 ? -2.6f : style == 4 ? -2.4f : style == 0 ? -2.9f : style == 2 ? -2.6f : -2.4f; for (int i = 0; i < 2; i++) h.Box(Sf("slabs", "#B9B2A4"), dx, floor * (0.62f - i * 0.36f) / 1, pz - 0.18f - i * 0.32f, 1.9f, floor * 0.36f, 0.36f);
            BayFile(foot, roofTop + 2.6f); ShadeFoot(k, foot); if (style != 3) Solids.Add(b.R(cx - half, cx + half, pz, 0));
            // Garage beside the house, set back, with a paneled door; or a carport for the modern one.
            var g = new Kit(); var path = Sf(style == 2 ? "tile" : style == 4 ? "brick" : "slabs", style == 2 ? "#B8694A" : style == 4 ? "#9A5A46" : "#C2BBAC");
            g.Ground(path, b.R(cx + dx - 0.8f, cx + dx + 0.8f, -7, pz), 0.034f);
            if (garage)
            {
                float gw = Mathf.Min(2.3f, (b.X1 - cx - half) / 2 - 0.25f); float gc = b.X1 - gw - 0.3f; var gar = b.R(gc - gw, gc + gw, 2.4f, 8.6f); for (int i = 0; i < 4; i++) { var e = b.Side(gar, i); e.Wall(k, wall, 0, e.Wide, 0, 3.0f); } if (style == 3) { Belt(k, dark, gar, 3.0f, 3.25f, 0.3f); } else if (style == 2 || style == 4) k.Hip(style == 2 ? Sf("rooftile", "#B0593A") : Sf("shingle", "#4C4F54"), V(gar.center.x, 3, gar.center.y), gar.height, gar.width, 1.5f, 90, 0.35f); else k.Gable(Sf("shingle", "#5A5650"), wall, b.W(gc, 3.0f, 5.5f), 6.2f, gw * 2, 1.7f, b.Yaw + 90, 0.35f);
                var q = b.Pen(k, gc, 2.4f); float dw = gw - 0.3f; q.Box(white, 0, 1.3f, -0.03f, dw * 2 + 0.3f, 2.6f, 0.08f); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) { float x = -dw + (c + 0.5f) * dw / 2; q.Box(r == 3 ? Pt("#3A4C55", 0.9f) : style == 3 ? Sf("boards", "#A8713F") : Pt("#E4E0D6", 0.3f), x, 0.33f + r * 0.6f, -0.09f, dw / 2 - 0.09f, 0.5f, 0.05f, true); } BayFile(gar, 4); g.Ground(driveMat, b.R(gc - gw + 0.1f, gc + gw - 0.1f, -7, 2.4f), 0.032f); gx = gc;
                if (seed % 5 < 3) { int sd = seed; var at = b.W(gc, 0.034f, -1.6f); float yaw = b.Yaw + (sd % 2 == 0 ? 0 : 180); b.F.Details.Add(d => BayCar(d, at, yaw, sd)); Solids.Add(b.R(gc - 0.9f, gc + 0.9f, -3.9f, 0.7f)); }
            }
            bool pool = seed % 3 == 0; float back = b.Deep; if (back - deep > 7) { g.Ground(Sf(style == 3 ? "slabs" : "planks", style == 3 ? "#B4B0A7" : "#A9825A"), b.R(cx - half + 0.5f, cx + 1.5f, deep, deep + 3), 0.05f); if (pool) { g.Ground(Sf("slabs", "#D3CCBC"), b.R(cx - 3.2f, cx + 4.2f, deep + 3.4f, back - 1.4f), 0.045f); g.Ground(Surf.Water("#3FA7C4", 0.7f), b.R(cx - 2.4f, cx + 3.4f, deep + 4.1f, back - 2.1f), 0.06f); } }
            g.Build(root, "Home ground", false, true);
            // The front tree, and what comes out when you're near.
            var tree = b.W(b.X0 + 2.0f, 0, -4.4f); Plant(tree, 3.4f, 6.4f + seed % 3, seed); Solids.Add(new Rect(tree.x - 0.3f, tree.z - 0.3f, 0.6f, 0.6f));
            float fcx = cx, fdx = dx, fgx = gx; b.F.Details.Add(d =>
            {
                var q = b.Pen(d); var m = Pt("#F3F0E8", 0.3f); var iron = Pt("#2B2E33", 0.4f); Vector3 A(float x, float z) => b.W(x, 0, z); float edge = garage ? fgx - 2.4f : b.X1 - 0.3f, pathL = fcx + fdx - 1.0f, pathR = fcx + fdx + 1.0f;
                void Border(float x0, float x1) { if (x1 - x0 < 0.6f) return; switch (style) { case 3: BayHedge(d, A(x0, -6.7f), A(x1, -6.7f), 0.7f, 0.6f, seed); break; case 2: d.Box(Sf("stucco", "#EFE3CC"), b.W((x0 + x1) / 2, 0.4f, -6.7f), V(x1 - x0, 0.8f, 0.3f), b.Yaw); d.Box(Sf("rooftile", "#B0593A"), b.W((x0 + x1) / 2, 0.84f, -6.7f), V(x1 - x0 + 0.1f, 0.08f, 0.42f), b.Yaw, 0.5f, true, true); break; case 4: BayFence(d, A(x0, -6.7f), A(x1, -6.7f), 0.95f, "#1E2022", 0.15f); break; default: for (float x = x0; x <= x1; x += 0.17f) { d.Box(m, b.W(x, 0.45f, -6.7f), V(0.08f, 0.86f, 0.03f), b.Yaw); } foreach (float y in new[] { 0.28f, 0.66f }) d.Box(m, b.W((x0 + x1) / 2, y, -6.67f), V(x1 - x0, 0.07f, 0.04f), b.Yaw, 0.5f, true, true); break; } }
                Border(b.X0 + 0.3f, pathL); Border(pathR, edge); for (int i = 0; i < 8; i++) { float x = fcx - half + 0.5f + i * (half * 2 - 1) / 7; if (Mathf.Abs(x - fcx - fdx) > 1.3f) BayShrub(d, b.W(x, 0, pz - 0.55f), 0.38f + i % 3 * 0.06f, seed + i); }
                // Mailbox, bins, a lamp by the path.
                q.Box(Pt("#8A6A48"), pathR + 0.3f, 0.5f, -6.95f, 0.09f, 1.0f, 0.09f); q.Box(iron, pathR + 0.3f, 1.12f, -6.95f, 0.2f, 0.22f, 0.44f, true); q.Box(Pt("#C8322E"), pathR + 0.42f, 1.22f, -6.95f, 0.02f, 0.16f, 0.06f); foreach (float z in new[] { -5.6f, pz - 1.4f }) { q.Cyl(iron, pathL - 0.1f, 0, z, 0.03f, 0.55f, 6); d.Dome(Shapes.Glow(Shapes.Hex("#FFE2A6")), b.W(pathL - 0.1f, 0.55f, z), 0.07f, 0.09f, 8, 2); } if (garage) for (int i = 0; i < 2; i++) { q.Box(Pt(i == 0 ? "#2F6B3F" : "#2D5FA8", 0.3f), fgx - 1.4f + i * 0.7f + 0.6f, 0.5f, 9.2f, 0.55f, 1.0f, 0.6f); }
                // On the porch: a swing seat or two chairs. Behind: table, grill, pool chairs, a wooden fence.
                if (style == 0 || style == 1 || style == 5) { var c = b.Pen(d, fcx + (style == 5 ? half * 0.8f : half * 0.65f), -0.9f, 0, 0.45f); var wood = Sf("timber", "#A67A4E"); foreach (float x in new[] { -0.42f, 0.42f }) { c.Box(wood, x, 0.4f, 0, 0.6f, 0.05f, 0.5f, true); c.Box(wood, x, 0.72f, 0.24f, 0.6f, 0.6f, 0.05f); foreach (int e in new[] { -1, 1 }) c.Box(wood, x + e * 0.27f, 0.2f, 0, 0.05f, 0.4f, 0.46f); } }
                if (back - deep > 7)
                {
                    BayTable(d, b.W(fcx - half + 2.4f, 0.05f, deep + 1.6f), seed * 9, seed % 2 == 0 ? "#3F6F64" : null, "#8A6A48", false); q.Box(iron, fcx + 0.8f, 0.75f, deep + 0.7f, 1.1f, 0.5f, 0.55f, true); foreach (int e in new[] { -1, 1 }) q.Box(iron, fcx + 0.8f + e * 0.45f, 0.25f, deep + 0.7f, 0.06f, 0.5f, 0.45f); d.Tube(iron, b.W(fcx + 0.25f, 1.0f, deep + 0.7f), b.W(fcx + 1.35f, 1.0f, deep + 0.7f), 0.27f, 10); if (pool) for (int i = 0; i < 2; i++) { var c = b.Pen(d, fcx + 4.4f, deep + 5 + i * 1.5f, 90); c.Box(m, 0, 0.32f, 0, 0.62f, 0.07f, 1.3f, true); d.Box(m, c.P(0, 0.56f, 0.9f), V(0.62f, 0.07f, 0.75f), c.Turn * Quaternion.Euler(-40, 0, 0), Vector2.one, true, true); c.Box(Sf("weave", "#3F8FB0"), 0, 0.38f, 0, 0.56f, 0.05f, 1.25f); } else { for (int i = 0; i < 3; i++) { q.Box(Sf("timber", "#8A6142"), fcx - 2 + i * 2, 0.2f, back - 3, 1.5f, 0.4f, 2.4f); q.Box(Pt("#4A3A2C"), fcx - 2 + i * 2, 0.41f, back - 3, 1.35f, 0.03f, 2.25f); for (int n = 0; n < 6; n++) BayShrub(d, b.W(fcx - 2.35f + i * 2 + n % 2 * 0.7f, 0.4f, back - 3.8f + n / 2 * 0.8f), 0.24f, seed + n * 3 + i); } }
                    var fence = Sf("timber", "#9A7A58"); d.Box(fence, b.W((b.X0 + b.X1) / 2, 0.85f, back - 0.12f), V(b.X1 - b.X0, 1.7f, 0.06f), b.Yaw); d.Box(fence, b.W(b.X1 - 0.08f, 0.85f, (deep + back) / 2), V(0.06f, 1.7f, back - deep), b.Yaw); for (float x = b.X0; x < b.X1; x += 2.1f) d.Box(fence, b.W(x, 0.92f, back - 0.18f), V(0.12f, 1.84f, 0.12f), b.Yaw);
                }
            });
        }
    }
}
