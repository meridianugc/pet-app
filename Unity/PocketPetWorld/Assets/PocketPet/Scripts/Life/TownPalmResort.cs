using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Shoreline Resort: a curved white tower that steps up toward the middle, every room with its own
    /// balcony to the sea, over a podium with the lobby and a lagoon pool with a thatched bar.
    public partial class Town
    {
        /// A thatched roof in shaggy layers, on a rectangle or (deep = 0) round.
        static void Thatch(Kit k, Vector3 at, float wide, float deep, float rise, int layers = 4)
        {
            var dark = Sf("weave", "#A8824C"); var pale = Sf("weave", "#C9A668"); var pole = Sf("timber", "#8A6638");
            for (int i = 0; deep <= 0 && i < layers; i++)
            {
                float t = i / (float)layers, y = rise * t, s = 1 - t * 0.9f, h = rise / layers + 0.26f; var c = at + Vector3.up * (y - 0.12f); var m = i % 2 == 0 ? pale : dark;
                { k.Cyl(m, c, wide / 2 * s, h, 18, false, 0.5f, wide / 2 * Mathf.Max(0.02f, s - 1.05f / layers)); Under(k, dark, c + Vector3.up * 0.01f, wide / 2 * s, 0.02f, 18, 1); }
            }
            if (deep > 0)
            {
                // One hipped roof, with a thick rolled course of straw at every layer.
                k.Hip(pale, at, wide, deep, rise, 0, 0);
                for (int i = 0; i < layers + 1; i++) { float t = i / (layers + 1f), hx = (wide - deep * t) / 2, hz = deep * (1 - t) / 2, y = rise * t + 0.02f, r = i == 0 ? 0.17f : 0.13f; var m = i % 2 == 0 ? dark : Sf("weave", "#BC9458"); foreach (int e in new[] { -1, 1 }) { k.Tube(m, at + V(-hx, y, e * hz), at + V(hx, y, e * hz), r, 8); k.Tube(m, at + V(e * hx, y, -hz), at + V(e * hx, y, hz), r, 8); } }
            }
            if (deep <= 0) k.Cyl(pole, at + Vector3.up * (rise - 0.1f), 0.12f, 0.34f, 8, true, 0.5f, 0.04f); else k.Tube(pole, at + V(-(wide - deep) / 2 - 0.3f, rise * 0.98f, 0), at + V((wide - deep) / 2 + 0.3f, rise * 0.98f, 0), 0.13f, 8);
        }

        /// Straw hanging down round the edge of a thatched roof.
        static void Fringe(Kit d, Vector3 at, float wide, float deep, int seed)
        {
            var m = Sf("weave", "#B8925A"); var rng = new System.Random(seed); var o = Vector2.zero; float round = deep <= 0 ? Mathf.PI * wide : 2 * (wide + deep); int n = Mathf.RoundToInt(round / 0.16f);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n; Vector3 p, r;
                if (deep <= 0) { float g = a * Mathf.PI * 2; p = V(Mathf.Cos(g), 0, Mathf.Sin(g)) * wide / 2; r = V(-Mathf.Sin(g), 0, Mathf.Cos(g)); }
                else { float s = a * round; if (s < wide) { p = V(s - wide / 2, 0, -deep / 2); r = Vector3.right; } else if (s < wide + deep) { p = V(wide / 2, 0, s - wide - deep / 2); r = Vector3.forward; } else if (s < wide * 2 + deep) { p = V(wide * 1.5f + deep - s, 0, deep / 2); r = Vector3.left; } else { p = V(-wide / 2, 0, wide * 2 + deep * 1.5f - s); r = Vector3.back; } }
                float drop = 0.2f + (float)rng.NextDouble() * 0.2f; r *= 0.09f; var b = at + p + V(0, -0.1f - drop, 0) + p.normalized * 0.05f; var t = at + p; d.Quad(m, b - r * 0.6f, t - r, t + r, b + r * 0.6f, o, Vector2.up, Vector2.one, Vector2.right); d.Quad(m, b + r * 0.6f, t + r, t - r, b - r * 0.6f, o, Vector2.up, Vector2.one, Vector2.right);
            }
        }

        /// A tiki torch: bamboo with a basket on top, burning after dark.
        static void TikiTorch(Kit k, Kit lit, Vector3 at)
        {
            var cane = Pt("#B58A4C", 0.35f); k.Tube(cane, at, at + Vector3.up * 1.75f, 0.035f, 7); foreach (float y in new[] { 0.5f, 1.0f, 1.5f }) k.Tube(Pt("#8A6638"), at + Vector3.up * y, at + Vector3.up * (y + 0.03f), 0.042f, 7); k.Cyl(Sf("weave", "#A8824C"), at + Vector3.up * 1.7f, 0.05f, 0.24f, 9, true, 0.5f, 0.1f);
            lit.Cyl(Shapes.Glow(Shapes.Hex("#FF9A3C")), at + Vector3.up * 1.93f, 0.09f, 0.3f, 8, false, 0.5f, 0.005f); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE08A")), at + Vector3.up * 1.93f, 0.05f, 0.2f, 6, false, 0.5f, 0.005f);
            var g = at + Vector3.up * 0.09f; lit.Quad(LampPool, g + V(-2.2f, 0, -2.2f), g + V(-2.2f, 0, 2.2f), g + V(2.2f, 0, 2.2f), g + V(2.2f, 0, -2.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }

        /// A poolside cabana: four posts, a cloth roof, curtains tied back, a daybed.
        static void Cabana(Pen s, Pen n, float x, float z, float yaw, string cloth, float y = 0)
        {
            var white = Pt("#FBF8F0", 0.35f); var fabric = Sf("weave", cloth); if (s != null) { var q = PenOn(s, x, y, z, yaw); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) Bit(q, white, e * 1.35f - 0.06f, e * 1.35f + 0.06f, 0, 2.4f, g * 1.2f - 0.06f, g * 1.2f + 0.06f); s.K.Hip(fabric, q.P(0, 2.4f, 0), 2.8f, 2.5f, 0.75f, yaw, 0.2f); Bit(q, fabric, -1.55f, 1.55f, 2.2f, 2.42f, -1.42f, -1.38f); Bit(q, fabric, -1.55f, 1.55f, 2.2f, 2.42f, 1.38f, 1.42f); foreach (int e in new[] { -1, 1 }) Bit(q, fabric, e * 1.55f - 0.02f, e * 1.55f + 0.02f, 2.2f, 2.42f, -1.4f, 1.4f); }
            if (n == null) return;
            var p = PenOn(n, x, y, z, yaw); var linen = Sf("weave", "#F7F3E8"); foreach (int e in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) { p.Tube(linen, V(e * 1.32f, 1.1f, g * 1.12f), V(e * 1.3f, 2.3f, g * 1.0f), 0.07f, 8); p.Tube(linen, V(e * 1.32f, 1.1f, g * 1.12f), V(e * 1.32f, 0.1f, g * 1.06f), 0.06f, 8); p.Tube(Pt("#D9B24A", 0.6f), V(e * 1.32f, 1.07f, g * 1.12f), V(e * 1.32f, 1.13f, g * 1.12f), 0.08f, 8); }
            Bit(p, Sf("timber", "#8E6A44"), -1.05f, 1.05f, 0.08f, 0.3f, -0.8f, 0.95f); Bit(p, linen, -1.0f, 1.0f, 0.3f, 0.5f, -0.76f, 0.92f); foreach (float px in new[] { -0.55f, 0, 0.55f }) p.K.Box(Sf("weave", px == 0 ? "#E8A03C" : cloth), p.P(px, 0.66f, 0.72f), V(0.44f, 0.36f, 0.15f), p.Turn * Quaternion.Euler(14, 0, 0), Vector2.one * 0.5f, true, true);
            p.Tube(Sf("timber", "#8E6A44"), V(1.0f, 0.08f, -1.2f), V(1.0f, 0.5f, -1.2f), 0.2f, 10); Cup(p, 1.0f, 0.5f, -1.2f, "#F2A23A");
        }

        void Resort(Rect inner, int k0)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(inner); fronts.Pick = new[] { 208, 210, 215, 219, 221, 204 };
            var white = Pt("#FBFAF5", 0.35f); var teal = Pt("#1F8F9E", 0.5f); var glass = Pt("#A9D3DA", 0.92f); var plaster = Sf("plaster", "#F7F4EC"); var stone = Sf("slabs", "#E9DFCB");
            var style = new TowerStyle { Set = "plaster", Hex = "#F7F4EC", Trim = "#FFFFFF", Frame = "#E9EEF0", Glass = "#B8DDE4", Cell = new Vector4(3.6f, 3.4f, 1, 3.6f), Win = new Vector4(0.3f, 0.12f, 2.85f, 0.2f), Bars = new Vector4(3, 1, 0.05f, 0), Life = new Vector4(0.6f, 0.65f, 0.08f, 0) };
            style.Wall = TowerWall("shoreline", style.Set, style.Hex, 1, style.Trim, style.Frame, style.Glass, style.Cell, style.Win, style.Bars, style.Life); style.Plain = plaster; style.Stone = Surf.Get("ashlar", "#D9CDB4");
            float cx = inner.center.x, zc = inner.center.y + 54.5f; const float R = 60, B = 47, Bay = 3.6f, Fh = 3.4f; const int N = 18;
            // ---- the podium: shops to both sides, a pavilion for the lobby in the middle of the sea side
            var foot = Rect.MinMaxRect(cx - 36, inner.yMin + 20, cx + 36, inner.yMax - 9); StreetLevel(k, fronts, style, foot, 3, 47, 2, null); Shaft(k, style, foot, ShopTall, 1, 47, 0, false); float deck = ShopTall + Fh; Belt(k, white, foot, deck - 0.05f, deck + 0.3f, 0.5f); Belt(k, teal, foot, ShopTall - 0.1f, ShopTall + 0.12f, 0.12f); RoofTop(k, style, foot, deck + 0.3f, 0.9f, 5, false); ShadeFoot(k, foot); Solid(foot, deck + 1, MapBlock);
            var hall = Rect.MinMaxRect(cx - 6, foot.yMin - 4, cx + 6, foot.yMin + 0.2f); for (int i = 0; i < 4; i++) if (i != 1) new Side(hall, i).Wall(k, plaster, 0, new Side(hall, i).Wide, 0, 5.6f); Belt(k, white, hall, 5.5f, 5.9f, 0.9f); Belt(k, teal, hall, 5.2f, 5.36f, 0.05f); Solid(hall, 5.9f, MapBlock);
            var front = new Side(hall, 0); foreach (float x in new[] { 1.0f, 8.2f }) { front.Box(k, white, x - 0.1f, x + 2.9f, 0.3f, 4.2f, 0.07f); front.Box(k, FarPane, x, x + 2.8f, 0.4f, 4.1f, 0.09f); foreach (float g in new[] { 0.93f, 1.86f }) front.Box(k, white, x + g - 0.03f, x + g + 0.03f, 0.4f, 4.1f, 0.12f); front.Box(k, white, x, x + 2.8f, 2.7f, 2.78f, 0.12f); }
            foreach (float x in new[] { 0.35f, 4.35f, 7.65f, 11.65f }) k.Cyl(style.Stone, front.P(x, 0, 0.75f), 0.24f, 5.5f, 14); foreach (float x in new[] { 2.4f, 9.6f }) { front.Box(k, style.Stone, x - 1.3f, x + 1.3f, 0, 0.5f, 1.3f, -0.7f); }
            var site = Site("resort"); if (site != null && site.Door == Vector3.zero) FrontDoor(site, V(cx, 0, hall.yMin), 0, Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f));
            // ---- the tower
            float step = 2 * Mathf.Asin(Bay / 2 / R); int[] tall = { 10, 12, 14, 16, 15, 13 }; Vector3 F(int i, float y, float o = 0) { float a = (i - N / 2f) * step; return V(cx + Mathf.Sin(a) * (R + o), y, zc - Mathf.Cos(a) * (R + o)); } Vector3 K(int i, float y) { float a = (i - N / 2f) * step; return V(cx + Mathf.Sin(a) * B, y, zc - Mathf.Cos(a) * B); }
            Vector2 U(float u, float v) => new Vector2(u, v) / 2; void Q(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => k.Quad(m, a, b, c, d, U(0, 0), U(0, (b - a).magnitude), U((d - a).magnitude, (b - a).magnitude), U((d - a).magnitude, 0));
            float y0 = deck + 0.3f; const float Out = 1.5f;
            for (int i = 0; i < N; i++)
            {
                int fl = tall[i / 3], left = i == 0 ? 0 : tall[(i - 1) / 3], right = i == N - 1 ? 0 : tall[(i + 1) / 3]; float top = y0 + fl * Fh, u = (120 + i) * Bay;
                k.Quad(style.Wall, F(i, y0), F(i, top), F(i + 1, top), F(i + 1, y0), U(u, 0), U(u, top - y0), U(u + Bay, top - y0), U(u + Bay, 0)); k.Quad(style.Wall, K(i + 1, y0), K(i + 1, top), K(i, top), K(i, y0), U(u + 600, 34), U(u + 600, 34 + top - y0), U(u + 600 + Bay, 34 + top - y0), U(u + 600 + Bay, 34));
                if (left < fl) { float b = y0 + left * Fh; Q(plaster, K(i, b), K(i, top), F(i, top), F(i, b)); } if (right < fl) { float b = y0 + right * Fh; Q(plaster, F(i + 1, b), F(i + 1, top), K(i + 1, top), K(i + 1, b)); }
                // The two ends get a stack of stair windows down the middle.
                if (left == 0 || right == 0) { bool l = left == 0; Vector3 a = l ? K(i, y0) : F(i + 1, y0), b = l ? F(i, y0) : K(i + 1, y0), d = (b - a).normalized, o = Vector3.Cross(Vector3.up, d).normalized * -0.05f, m = (a + b) / 2, h = Vector3.up * (top - y0); if (Vector3.Dot(o, l ? Vector3.left : Vector3.right) < 0) o = -o; k.Quad(style.Wall, m - d * 1.8f + o, m - d * 1.8f + o + h, m + d * 1.8f + o + h, m + d * 1.8f + o, U(720, 0), U(720, top - y0), U(723.6f, top - y0), U(723.6f, 0)); foreach (int e in new[] { -1, 1 }) k.Tube(teal, m + d * e * 1.85f + o, m + d * e * 1.85f + o + h, 0.12f, 6); }
                // Balconies: a slab, a glass rail, a wall between neighbors.
                for (int f = 0; f < fl; f++)
                {
                    float y = y0 + f * Fh; float o = Out + (f % 4 == 3 ? 0.35f : 0); Q(white, F(i, y, 0), F(i + 1, y, 0), F(i + 1, y, o), F(i, y, o)); Q(white, F(i, y - 0.22f, o), F(i + 1, y - 0.22f, o), F(i + 1, y - 0.22f, 0), F(i, y - 0.22f, 0)); Q(f % 4 == 3 ? teal : white, F(i, y - 0.22f, o), F(i, y, o), F(i + 1, y, o), F(i + 1, y - 0.22f, o));
                    Q(glass, F(i, y + 0.08f, o - 0.05f), F(i, y + 1.0f, o - 0.05f), F(i + 1, y + 1.0f, o - 0.05f), F(i + 1, y + 0.08f, o - 0.05f)); Q(glass, F(i + 1, y + 0.08f, o - 0.08f), F(i + 1, y + 1.0f, o - 0.08f), F(i, y + 1.0f, o - 0.08f), F(i, y + 0.08f, o - 0.08f)); k.Tube(white, F(i, y + 1.04f, o - 0.05f), F(i + 1, y + 1.04f, o - 0.05f), 0.04f, 4, false);
                    void Fin(int j, bool l) { Vector3 a = F(j, y, 0), b = F(j, y, o), h = Vector3.up * (Fh - 0.22f); Q(white, l ? b : a, (l ? b : a) + h, (l ? a : b) + h, l ? a : b); } if (i % 2 == 0 || left <= f) { Fin(i, true); Fin(i, false); } if (right <= f) { Fin(i + 1, true); Fin(i + 1, false); }
                }
                // The roof: a slab that oversails, its garden, its wall.
                Q(white, F(i, top + 0.25f, 1.9f), K(i, top + 0.25f), K(i + 1, top + 0.25f), F(i + 1, top + 0.25f, 1.9f)); Q(white, F(i, top - 0.12f, 1.9f), F(i, top + 0.25f, 1.9f), F(i + 1, top + 0.25f, 1.9f), F(i + 1, top - 0.12f, 1.9f)); Q(white, F(i + 1, top - 0.12f, 1.9f), F(i + 1, top - 0.12f), F(i, top - 0.12f), F(i, top - 0.12f, 1.9f)); Q(white, K(i + 1, top - 0.1f), K(i + 1, top + 1.1f), K(i, top + 1.1f), K(i, top - 0.1f)); Q(white, K(i, top), K(i, top + 1.1f), K(i + 1, top + 1.1f), K(i + 1, top)); Neon(k, lit, "#7FE6F2", F(i, top + 0.3f, 1.86f), F(i + 1, top + 0.3f, 1.86f), 0.05f);
                if (i % 3 == 1) { var m = (F(i, top + 0.25f) + F(i + 1, top + 0.25f) + K(i, top + 0.25f) + K(i + 1, top + 0.25f)) / 4; float yaw = -(i + 0.5f - N / 2f) * step * Mathf.Rad2Deg; k.Block(plaster, m + V(0, 0, 1.5f), V(5.2f, 2.6f, 4), yaw); k.Box(white, m + V(0, 2.7f, 1.5f), V(5.6f, 0.2f, 4.4f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var a = m + Quaternion.Euler(0, yaw, 0) * V(e * 3.9f, 0, 1.4f); k.Block(Pt("#C9CDD0", 0.4f), a, V(1.5f, 1.2f, 2), yaw); k.Cyl(Pt("#6E757C"), a + Vector3.up * 1.2f, 0.5f, 0.08f, 12); } }
                if (i % 3 == 0) { var a = F(i, 0); var b = F(i + 3, 0); var c = K(i, 0); var d = K(i + 3, 0); float z0 = Mathf.Max(a.z, b.z), z1 = Mathf.Min(c.z, d.z); Roofs.Add((Rect.MinMaxRect(Mathf.Max(a.x, c.x), z0, Mathf.Min(b.x, d.x), z1), top)); }
            }
            // The name in letters on the roof, facing the sea and the town.
            float peak = y0 + 16 * Fh;
            // ---- the lagoon pool
            var court = Rect.MinMaxRect(inner.xMin + 1, inner.yMin + 1.2f, inner.xMax - 1, foot.yMin); k.Ground(stone, court, 0.034f); Map.Add((court, Shapes.Hex("#E9DFCB"), 3)); var mid = V(cx, 0, inner.yMin + 8.6f);
            void Pool(Vector3 c, float rx, float rz, float wob, float ph) { const int S = 40; Vector3 P(int i, float o, float y) { float a = i * Mathf.PI * 2 / S, r = 1 + wob * Mathf.Sin(a * 3 + ph) + wob * 0.6f * Mathf.Sin(a * 2 + ph * 2); return c + V(Mathf.Cos(a) * (rx * r + o), y, Mathf.Sin(a) * (rz * r + o)); } for (int i = 0; i < S; i++) { k.Tri(PoolWater, c + Vector3.up * 0.1f, P(i + 1, 0, 0.1f), P(i, 0, 0.1f), U(0, 0), U(P(i + 1, 0, 0).x - c.x, P(i + 1, 0, 0).z - c.z), U(P(i, 0, 0).x - c.x, P(i, 0, 0).z - c.z)); k.Quad(white, P(i, 0, 0.15f), P(i + 1, 0, 0.15f), P(i + 1, 0.4f, 0.15f), P(i, 0.4f, 0.15f), U(0, 0), U(0, 1), U(1, 1), U(1, 0)); k.Quad(white, P(i + 1, 0.4f, 0.03f), P(i, 0.4f, 0.03f), P(i, 0.4f, 0.15f), P(i + 1, 0.4f, 0.15f), U(0, 0), U(1, 0), U(1, 1), U(0, 1)); } }
            Pool(mid + V(-23, 0, 0), 14, 4.6f, 0.07f, 0.6f); Pool(mid + V(23, 0, 0), 14, 4.6f, 0.07f, 2.4f); foreach (int e in new[] { -1, 1 }) Solids.Add(new Rect(mid.x + e * 23 - 13.4f, mid.z - 4, 26.8f, 8));
            // The thatched bar between the two halves.
            foreach (float a in new[] { 0, 60, 120, 180, 240, 300f }) { var p = mid + Quaternion.Euler(0, a, 0) * V(0, 0, 2.7f); k.Tube(Sf("timber", "#8A6638"), p, p + Vector3.up * 2.75f, 0.09f, 8); } Thatch(k, mid + Vector3.up * 2.7f, 8.2f, 0, 2.5f, 5); k.Cyl(Sf("planks", "#8E6A44"), mid, 2.1f, 1.02f, 20); k.Cyl(Sf("slabs", "#F2EEE4"), mid + Vector3.up * 1.02f, 2.35f, 0.07f, 20); k.Cyl(plaster, mid + Vector3.up * 1.09f, 0.5f, 1.7f, 10); Solids.Add(new Rect(mid.x - 2.2f, mid.z - 2.2f, 4.4f, 4.4f));
            fronts.Details.Add(d =>
            {
                Fringe(d, mid + Vector3.up * 2.68f, 8.2f, 0, 9); var n = PenAt(d, V(0, 0, 0)); string[] juice = { "#F2A23A", "#E8567A", "#7FE0D0", "#F4E36A" };
                for (int i = 0; i < 9; i++) { float a = i * 40 * Mathf.Deg2Rad; var p = mid + V(Mathf.Cos(a) * 3.0f, 0, Mathf.Sin(a) * 3.0f); d.Tube(Nickel, p, p + Vector3.up * 0.72f, 0.035f, 7); d.Cyl(Nickel, p, 0.2f, 0.03f, 12); d.Cyl(Sf("weave", "#C9A668"), p + Vector3.up * 0.72f, 0.21f, 0.09f, 12); Cup(n, mid.x + Mathf.Cos(a + 0.2f) * 1.95f, 1.09f, mid.z + Mathf.Sin(a + 0.2f) * 1.95f, juice[i % 4]); }
                for (int i = 0; i < 16; i++) { float a = i * 22.5f * Mathf.Deg2Rad; var b = mid + V(Mathf.Cos(a) * 0.62f, 1.5f + i % 2 * 0.45f, Mathf.Sin(a) * 0.62f); d.Tube(Pt(i % 3 == 0 ? "#3F7A4A" : i % 3 == 1 ? "#B8702E" : "#DCE6EA", 0.8f), b, b + Vector3.up * 0.2f, 0.04f, 7); d.Tube(Pt("#2B2B2B"), b + Vector3.up * 0.2f, b + Vector3.up * 0.28f, 0.014f, 5); } foreach (float y in new[] { 1.48f, 1.93f }) d.Cyl(Sf("timber", "#8E6A44"), mid + Vector3.up * y, 0.72f, 0.03f, 14);
            });
            // Loungers under parasols all round, cabanas at both ends, palms, torches.
            string[] cloth = { "#2FA3A8", "#F2C14E", "#E8694F" };
            fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float x = mid.x + e * (12.5f + i * 3.1f); foreach (int g in new[] { -1, 1 }) { float z = mid.z + g * 6.4f; Lounger(n, x - 0.5f, z, g > 0 ? 0 : 180, "#F7F3E8", (i + g) % 3 == 0, 0.034f); Lounger(n, x + 0.6f, z, g > 0 ? 0 : 180, cloth[(i + 1) % 3], i % 3 == 0, 0.034f); if (g > 0 || i % 2 == 0) Parasol(n, x + 1.55f, z, 2.35f, 1.2f, cloth[i % 3], "#FBF8F0", 0.034f); } } foreach (int e in new[] { -1, 1 }) { d.Ring(Pt("#FF8FB0", 0.6f), mid + V(e * 19, 0.11f, 0.9f), 0.5f, 0.17f, 20); d.Ring(Pt("#7FE0D0", 0.6f), mid + V(e * 28, 0.11f, -1.2f), 0.45f, 0.16f, 20); foreach (float x in new[] { 0f, 0.55f }) d.Tube(Nickel, mid + V(e * 23 + x, 0.1f, 4.5f), mid + V(e * 23 + x, 0.95f, 4.1f), 0.025f, 6); } });
            { var s = PenAt(k, V(0, 0, 0)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { float x = mid.x + e * (43.5f + i * 5), z = mid.z + (i == 0 ? 0 : 3.2f); int c = i; if (Mathf.Abs(x - cx) > inner.width / 2 - 2.4f) continue; Cabana(s, null, x, z, e * -90, cloth[c], 0.034f); Solids.Add(new Rect(x - 1.3f, z - 1.4f, 2.6f, 2.8f)); fronts.Details.Add(d => Cabana(null, PenAt(d, V(0, 0, 0)), x, z, e * -90, cloth[c], 0.034f)); } }
            foreach (int e in new[] { -1, 1 }) { foreach (float x in new[] { 9.6f, 22.5f, 38.6f, 50.5f }) Palm(V(cx + e * x, 0, inner.yMin + 1.9f), 8.5f + x % 3); foreach (float x in new[] { 8.6f, 38.8f }) foreach (float z in new[] { -5.4f, 5.6f }) TikiTorch(k, lit, mid + V(e * x, 0.03f, z)); Palm(V(cx + e * 44, 0, foot.center.y - 4), 10); Palm(V(cx + e * 48, 0, foot.center.y + 6), 9); }
            // A clipped hedge along the boulevard with gaps to walk through.
            var hedge = LeafMat("4F7F42"); for (float x = court.xMin; x < court.xMax - 3; x += 13) { float w = 9.4f; k.Box(hedge, V(x + w / 2, 0.5f, inner.yMin + 0.6f), V(w, 1.0f, 0.8f)); Solids.Add(new Rect(x, inner.yMin + 0.2f, w, 0.8f)); }
            // ---- the drive on the town side: brick turnaround, flags, a fountain
            var drive = Rect.MinMaxRect(inner.xMin + 1, foot.yMax, inner.xMax - 1, inner.yMax); k.Ground(Sf("paving", "#C98F6E"), drive, 0.034f); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { var a = V(cx + e * (12 + i * 2.2f), 0, inner.yMax - 1.4f); k.Cyl(white, a, 0.14f, 0.3f, 10); k.Tube(white, a, a + Vector3.up * 8, 0.055f, 7); int ii = i; fronts.Details.Add(d => FlagOn(d, a + Vector3.up * 7.8f, Vector3.right, ii == 0 ? "#1F8F9E" : ii == 1 ? "#F2C14E" : "#E8694F")); } GlobeLamp(k, lit, V(cx + e * 30, 0, inner.yMax - 1.2f), 4.4f); }
            { var c = V(cx, 0, inner.yMax - 4.2f); k.Cyl(style.Stone, c, 2.6f, 0.5f, 28); k.Disc(PoolWater, c + Vector3.up * 0.52f, 2.3f, 28); k.Cyl(style.Stone, c, 0.3f, 1.7f, 12, true, 0.5f, 0.2f); k.Cyl(style.Stone, c + Vector3.up * 1.5f, 0.2f, 0.25f, 18, true, 0.5f, 1.0f); k.Disc(PoolWater, c + Vector3.up * 1.76f, 0.9f, 18); Solids.Add(new Rect(c.x - 2.6f, c.z - 2.6f, 5.2f, 5.2f)); }
            foreach (int e in new[] { -1, 1 }) { var bed = Rect.MinMaxRect(e < 0 ? inner.xMin + 1 : cx + 38, foot.yMin, e < 0 ? cx - 38 : inner.xMax - 1, foot.yMax); k.Ground(Sf("grass", "#86A852"), bed, 0.05f); fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); for (int i = 0; i < 16; i++) Shrub(n, bed.xMin + 1.5f + i % 4 * 3.6f, bed.yMin + 3 + i / 4 * 5.6f, 0.55f + i % 3 * 0.12f, i % 2 == 0 ? "5B8B45" : "4F7F42", i % 3 == 0 ? "#E8567A" : i % 3 == 1 ? "#F2A23A" : "#F4F1EA", i, 0.05f); for (int i = 0; i < 6; i++) Agave(n, bed.xMin + 3 + i % 3 * 4.2f, bed.yMin + 6 + i / 3 * 10, 0.9f, i); }); }
            var go = CloseFronts(fronts, k, "Shoreline Resort"); LitAfterDark(lit, go.transform, "Shoreline Resort lights");
            Letters(go.transform, V(cx, 6.75f, hall.yMin - 0.4f), "SHORELINE RESORT", Shapes.Hex("#1F6FB2"), 11, 1.2f); foreach (int e in new[] { 0, 1 }) Letters(go.transform, V(cx + 4.6f, peak + 2.6f, e == 0 ? zc - R + 0.6f : zc - B + 0.4f), "SHORELINE", Shapes.Hex("#1F8F9E"), 19, 3.4f, e * 180);
        }
    }
}
