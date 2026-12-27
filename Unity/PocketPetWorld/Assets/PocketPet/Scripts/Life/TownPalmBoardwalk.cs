using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The block behind the pier: beach shops with giant treats on their roofs, the pier plaza with its
    /// fountain, a mini golf course, and a row of low Deco shops up on Sunset Boulevard.
    public partial class Town
    {
        static readonly (int unit, string wall, string trim, string set)[] WalkShops =
        {
            (216, "#F7C9D4", "#FFFFFF", "siding"), (218, "#7FC3DE", "#FFFFFF", "boards"), (217, "#FBE3A4", "#D9668A", "stucco"), (219, "#E8604C", "#FFF1CF", "siding"),
            (221, "#57B8AE", "#FFF1CF", "stucco"), (220, "#F6B545", "#2B3A4A", "boards"), (222, "#EFE7D8", "#B8402E", "siding"), (223, "#BBA5E6", "#FFFFFF", "stucco"),
        };

        void BoardwalkBlock(Rect inner, int k)
        {
            var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(inner); fronts.Pick = StripPick;
            // Eight shops face the pier and the sea, then the plaza on the corner.
            const float wide = 10.4f, deep = 11; float z0 = inner.yMin + 1.2f;
            for (int i = 0; i < WalkShops.Length; i++) WalkShop(kit, fronts, lit, new Rect(inner.xMin + i * (wide + 0.35f), z0, wide, deep), i, i == 0);
            var plaza = Rect.MinMaxRect(inner.xMin + 8 * (wide + 0.35f) + 1, inner.yMin, inner.xMax, inner.yMin + 25); PierPlaza(kit, lit, fronts, plaza);
            // Deco shops on Sunset Boulevard.
            const int n = 4; const float gap = 0.6f; float unit = (inner.width - gap * (n - 1)) / n;
            for (int i = 0; i < n; i++) DecoHotel(kit, fronts, lit, new Rect(inner.xMin + i * (unit + gap), inner.yMax - 0.6f - 13, unit, 13), DecoHouses[new[] { 2, 0, 6, 7 }[i]], 1 + i % 2, 2 | (i == 0 ? 4 : 0) | (i == n - 1 ? 8 : 0), 0, 61 + i * 3, -1);
            float a = z0 + deep + 1.8f, b = inner.yMax - 0.6f - 13 - 1.8f;
            PalmLot(kit, lit, fronts, Rect.MinMaxRect(inner.xMin + 1, b - 16.5f, inner.xMax - 1, b));
            MiniGolf(kit, lit, fronts, Rect.MinMaxRect(inner.xMin + 1, a, plaza.xMin - 1.5f, b - 18.5f));
            var go = CloseFronts(fronts, kit, "Boardwalk shops"); LitAfterDark(lit, go.transform, "Boardwalk lights");
        }

        /// A beach shop with a false front, a porch roof and something enormous on top.
        void WalkShop(Kit k, CityFronts fronts, Kit lit, Rect foot, int i, bool corner)
        {
            var (unit, wall, trim, set) = WalkShops[i]; var w = Sf(set, wall); var t = Pt(trim, 0.35f); float high = ShopTall + (i % 3 == 1 ? 1.0f : 0.4f), face = high + (i % 2 == 0 ? 1.5f : 1.1f), mid = foot.width / 2;
            var s = new TowerStyle { Set = "plaster", Hex = wall, Trim = trim, Plain = w, Stone = Surf.Get("boards", trim) };
            LowStreet(k, fronts, s, foot, 1, i, new[] { unit });
            for (int j = 0; j < 4; j++) { var e = new Side(foot, j); e.Wall(k, w, 0, e.Wide, ShopTall, high); }
            var f = new Side(foot, 0); ShadeFoot(k, foot); Solid(foot, face, MapBlock);
            RoofTop(k, s, foot, high, 0.3f, i, false);
            // The false front: stepped, round or gabled.
            if (i % 3 == 0) { f.Box(k, w, 0, foot.width, high, face - 0.5f, 0.02f, 0.2f); f.Box(k, w, mid - 3.2f, mid + 3.2f, face - 0.5f, face + 0.4f, 0.02f, 0.2f); f.Box(k, t, -0.08f, mid - 3.2f, face - 0.5f, face - 0.36f, 0.1f, 0.26f); f.Box(k, t, mid + 3.2f, foot.width + 0.08f, face - 0.5f, face - 0.36f, 0.1f, 0.26f); f.Box(k, t, mid - 3.3f, mid + 3.3f, face + 0.4f, face + 0.54f, 0.1f, 0.26f); }
            else if (i % 3 == 1)
            {
                f.Box(k, w, 0, foot.width, high, face - 0.6f, 0.02f, 0.2f); const int N = 16; var o = Vector2.zero;
                for (int a = 0; a < N; a++)
                {
                    float x0 = foot.width * a / N, x1 = foot.width * (a + 1) / N, y0 = face - 0.6f + Mathf.Sin(a * Mathf.PI / N) * 1.5f, y1 = face - 0.6f + Mathf.Sin((a + 1) * Mathf.PI / N) * 1.5f, b = face - 0.6f;
                    k.Quad(w, f.P(x0, b, 0.02f), f.P(x0, y0, 0.02f), f.P(x1, y1, 0.02f), f.P(x1, b, 0.02f), new Vector2(x0, b) / 2, new Vector2(x0, y0) / 2, new Vector2(x1, y1) / 2, new Vector2(x1, b) / 2); k.Quad(w, f.P(x1, b, -0.2f), f.P(x1, y1, -0.2f), f.P(x0, y0, -0.2f), f.P(x0, b, -0.2f), o, o, o, o);
                    k.Tube(t, f.P(x0, y0, -0.08f), f.P(x1, y1, -0.08f), 0.14f, 8);
                }
            }
            else { f.Box(k, w, 0, foot.width, high, face, 0.02f, 0.2f); f.Box(k, t, -0.1f, foot.width + 0.1f, face, face + 0.16f, 0.16f, 0.3f); for (float x = 0.25f; x < foot.width; x += 0.5f) f.Box(k, t, x, x + 0.2f, face - 0.3f, face, 0.1f); }
            foreach (float x in new[] { 0.12f, foot.width - 0.12f }) f.Box(k, t, x - 0.14f, x + 0.14f, 0, high, 0.1f);
            // Bulbs all along the front, bright after dark.
            for (float x = 0.4f; x < foot.width; x += 0.55f) { var p = f.P(x, high + 0.05f, 0.1f); k.Cyl(Pt("#FFF3DC", 0.6f), p, 0.05f, 0.1f, 6); lit.Cyl(Shapes.Glow(Shapes.Hex(x % 1.1f < 0.55f ? "#FFE2A0" : trim == "#FFFFFF" ? "#FF9EC4" : "#9EF0E4")), p - Vector3.up * 0.01f, 0.062f, 0.12f, 6); }
            var up = f.P(mid, face - 0.15f, -1.0f); var iron = Pt("#4A5056", 0.5f); foreach (int g in new[] { -1, 1 }) { k.Tube(iron, up + V(g * 1.1f, high - face, 0), up + V(g * 1.1f, 0.1f, 0), 0.07f, 6); k.Tube(iron, up + V(g * 1.1f, high - face, 2.2f), up + V(g * 1.1f, 0.05f, 0), 0.05f, 6); } k.Box(iron, up, V(2.6f, 0.12f, 1.0f));
            Topper(k, lit, up, i);
            if (i == 0) Mural(k, new Side(foot, 2), high, 0); if (i == WalkShops.Length - 1) Mural(k, new Side(foot, 3), high, 1);
            // The back: a painted band and wave, high windows, a fan and a duct up to the roof.
            var bk = new Side(foot, 1); float bw = bk.Wide; bk.Box(k, t, 0, bw, 0, 0.55f, 0.03f); bk.Box(k, t, 0, bw, high - 0.28f, high, 0.1f);
            for (int j = 0; j < 26; j++) { float xa = bw * j / 26, xb = bw * (j + 1) / 26, ya = 0.95f + 0.16f * Mathf.Sin(xa * 2.4f), yb = 0.95f + 0.16f * Mathf.Sin(xb * 2.4f); var o = Vector2.zero; k.Quad(t, bk.P(xa, 0.55f, 0.025f), bk.P(xa, ya, 0.025f), bk.P(xb, yb, 0.025f), bk.P(xb, 0.55f, 0.025f), o, o, o, o); }
            for (int j = 0; j < 3; j++) { float x = 1.0f + j * 1.75f; bk.Box(k, Pt("#FBF8F0", 0.35f), x - 0.08f, x + 1.28f, 2.72f, 3.52f, 0.06f); bk.Box(k, Pt("#33454F", 0.85f), x, x + 1.2f, 2.8f, 3.44f, 0.075f); bk.Box(k, Pt("#FBF8F0", 0.35f), x + 0.57f, x + 0.63f, 2.8f, 3.44f, 0.09f); bk.Box(k, t, x - 0.14f, x + 1.34f, 2.62f, 2.72f, 0.16f); }
            bk.Box(k, iron, bw - 1.9f, bw - 1.1f, 2.6f, 3.4f, 0.14f); for (int j = 0; j < 6; j++) bk.Box(k, Pt("#23282D", 0.4f), bw - 1.84f, bw - 1.16f, 2.68f + j * 0.12f, 2.72f + j * 0.12f, 0.17f); bk.Box(k, Pt("#A9B0B5", 0.6f), bw - 0.85f, bw - 0.4f, 1.9f, high + 0.5f, 0.45f, 0);
        }

        /// A painted wall: a low sun with rays over rolling waves, palms, gulls, and a whale (0) or a surfer's board and a hibiscus (1).
        void Mural(Kit k, Side e, float high, int kind)
        {
            float w = e.Wide, y0 = 0.5f, top = high - 0.35f, sx = w * (kind == 0 ? 0.62f : 0.36f), sy = Mathf.Lerp(y0, top, 0.45f); var o = Vector2.zero; const int N = 28; e.Box(k, Pt("#FBF8F0", 0.3f), 0, w, y0 - 0.1f, y0, 0.08f); e.Box(k, Pt("#FBF8F0", 0.3f), 0, w, top, top + 0.1f, 0.08f);
            void Q(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float by) => k.Quad(m, e.P(a.x, a.y, by), e.P(b.x, b.y, by), e.P(c.x, c.y, by), e.P(d.x, d.y, by), o, o, o, o);
            void Blob(Material m, float x, float y, float rx, float ry, float by, int n = 20) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; k.Tri(m, e.P(x, y, by), e.P(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry, by), e.P(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry, by), o, o, o); } }
            var sky = kind == 0 ? new[] { "#FFD58A", "#FFB37C", "#FF8F86", "#E8739B", "#9A62A8" } : new[] { "#FFF0B8", "#FFD7A0", "#A8E0D8", "#6CC6D4", "#3F9FC4" };
            for (int i = 0; i < 5; i++) { float a = Mathf.Lerp(sy - 0.4f, top, i / 5f), b = Mathf.Lerp(sy - 0.4f, top, (i + 1) / 5f); e.Wall(k, Pt(sky[i], 0.2f), 0, w, a, b, 0.02f); }
            // Rays, clipped to the wall by keeping them short, then the sun itself.
            var ray = Pt(kind == 0 ? "#FFE9B0" : "#FFF8DC", 0.2f); float far = Mathf.Min(top - sy - 0.05f, Mathf.Min(sx, w - sx) - 0.1f);
            for (int i = 0; i < 9; i++) { float a = Mathf.PI * (i + 0.5f) / 9, h = 0.075f; k.Tri(ray, e.P(sx, sy, 0.035f), e.P(sx + Mathf.Cos(a - h) * far, sy + Mathf.Sin(a - h) * far, 0.035f), e.P(sx + Mathf.Cos(a + h) * far, sy + Mathf.Sin(a + h) * far, 0.035f), o, o, o); k.Tri(ray, e.P(sx, sy, 0.035f), e.P(sx + Mathf.Cos(a + h) * far, sy + Mathf.Sin(a + h) * far, 0.035f), e.P(sx + Mathf.Cos(a - h) * far, sy + Mathf.Sin(a - h) * far, 0.035f), o, o, o); }
            Blob(Pt("#FFF3C4", 0.2f), sx, sy, 1.0f, 1.0f, 0.05f, 28); Blob(Pt(kind == 0 ? "#FF7A5C" : "#FFC24A", 0.2f), sx, sy, 0.84f, 0.84f, 0.065f, 28);
            var sea = new[] { "#5FC3CF", "#2F9FB8", "#1F7796", "#174F74" };
            for (int l = 0; l < 4; l++)
            {
                float Y(float x) => Mathf.Lerp(sy - 0.15f, y0 + 0.35f, l / 3.4f) + 0.13f * Mathf.Sin(x * (1.7f + l * 0.35f) + l * 2.1f + kind); var foam = Pt("#F4FBF9", 0.25f);
                for (int i = 0; i < N; i++) { float a = w * i / N, b = w * (i + 1) / N; Q(Pt(sea[l], 0.3f), new Vector2(a, y0), new Vector2(a, Y(a)), new Vector2(b, Y(b)), new Vector2(b, y0), 0.08f + l * 0.015f); Q(foam, new Vector2(a, Y(a) - 0.05f), new Vector2(a, Y(a) + 0.02f), new Vector2(b, Y(b) + 0.02f), new Vector2(b, Y(b) - 0.05f), 0.086f + l * 0.015f); }
            }
            // Palms leaning in from the edge.
            var dark = Pt("#1F4A4F", 0.25f); foreach (var (px, tall, lean) in new[] { (kind == 0 ? 0.9f : w - 0.9f, 2.9f, kind == 0 ? 0.7f : -0.7f), (kind == 0 ? 1.9f : w - 1.9f, 2.1f, kind == 0 ? 0.5f : -0.5f) })
            {
                Vector2 T(float t) => new Vector2(px + lean * t * t, y0 + tall * t); for (int i = 0; i < 6; i++) k.Tube(dark, e.P(T(i / 6f).x, T(i / 6f).y, 0.15f), e.P(T((i + 1) / 6f).x, T((i + 1) / 6f).y, 0.15f), 0.07f - i * 0.006f, 5, false);
                var c = T(1); for (int f = 0; f < 8; f++) { float a = f * Mathf.PI * 2 / 8 + 0.2f; Vector2 F(float t) => c + new Vector2(Mathf.Cos(a) * 0.85f * t, Mathf.Sin(a) * 0.5f * t - 0.55f * t * t + 0.12f * t); for (int i = 0; i < 4; i++) { float ta = i / 4f, tb = (i + 1) / 4f, wa = 0.09f * Mathf.Sin(Mathf.Clamp01(ta * 0.85f + 0.15f) * Mathf.PI), wb = 0.09f * Mathf.Sin(Mathf.Clamp01(tb * 0.85f + 0.15f) * Mathf.PI); k.Tube(dark, e.P(F(ta).x, F(ta).y, 0.16f), e.P(F(tb).x, F(tb).y, 0.16f), wa, 4, false, wb); } }
            }
            for (int i = 0; i < 4; i++) { float x = w * (0.4f + i * 0.13f), y = top - 0.5f - i % 2 * 0.35f; foreach (int g in new[] { -1, 1 }) k.Tube(Pt("#FBF8F0", 0.2f), e.P(x, y, 0.06f), e.P(x + g * 0.24f, y + 0.12f, 0.06f), 0.025f, 4, false, 0.008f); }
            if (kind == 0) { var skin = Pt("#2B4C6B", 0.3f); Blob(skin, w * 0.45f, y0 + 0.75f, 1.35f, 0.42f, 0.15f, 26); Blob(Pt("#D8E6EA", 0.3f), w * 0.45f - 0.15f, y0 + 0.6f, 1.0f, 0.2f, 0.165f, 22); Blob(Pt("#FFFFFF", 0.3f), w * 0.45f - 0.95f, y0 + 0.86f, 0.05f, 0.05f, 0.175f, 10); foreach (int g in new[] { -1, 1 }) k.Tube(skin, e.P(w * 0.45f + 1.25f, y0 + 0.85f, 0.15f), e.P(w * 0.45f + 1.8f + g * 0.12f, y0 + 1.25f + g * 0.16f, 0.15f), 0.12f, 6, true, 0.04f); }
            else { foreach (var (x, y, r) in new[] { (w * 0.62f, y0 + 1.0f, 0.55f), (w * 0.74f, y0 + 0.5f, 0.38f), (w * 0.16f, y0 + 0.6f, 0.45f) }) { for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5 + 0.3f; Blob(Pt(i % 2 == 0 ? "#F0567E" : "#F4789A", 0.25f), x + Mathf.Cos(a) * r * 0.55f, y + Mathf.Sin(a) * r * 0.55f, r * 0.5f, r * 0.5f, 0.15f + i * 0.006f, 16); } Blob(Pt("#B8284E", 0.25f), x, y, r * 0.24f, r * 0.24f, 0.19f, 12); k.Tube(Pt("#FFD24A", 0.3f), e.P(x, y, 0.19f), e.P(x + r * 0.45f, y + r * 0.45f, 0.21f), 0.03f, 5); } }
        }

        /// The ground floor of a one- or two-storey shop: no tall drainpipes round the back, just meters and bins.
        void LowStreet(Kit k, CityFronts fronts, TowerStyle s, Rect foot, int streets, int seed, int[] named = null)
        {
            int had = fronts.Details.Count; StreetLevel(k, fronts, s, foot, streets, seed, 1, null, true, named, false, false); fronts.Details.RemoveRange(had, fronts.Details.Count - had);
            var back = new Side(foot, (streets & 1) != 0 ? 1 : 0); if (((streets >> ((streets & 1) != 0 ? 1 : 0)) & 1) != 0) return;
            fronts.Details.Add(d =>
            {
                float x = back.Wide * 0.62f; var box = Pt("#8C9298", 0.4f); for (int i = 0; i < 3; i++) back.Box(d, box, x + i * 0.45f, x + i * 0.45f + 0.32f, 1.1f, 1.6f, 0.16f, 0); d.Tube(box, back.P(x + 0.16f, 1.6f, 0.08f), back.P(x + 0.16f, 4.0f, 0.08f), 0.025f, 5); d.Tube(box, back.P(back.Wide - 0.3f, 0.1f, 0.1f), back.P(back.Wide - 0.3f, ShopTall, 0.1f), 0.05f, 7);
                for (int i = 0; i < 2; i++) { float b = 0.8f + i * 0.8f; back.Box(d, Pt(i == 0 ? "#2F5F8A" : "#3F7A4C", 0.35f), b, b + 0.6f, 0.05f, 1.0f, 0.9f, -0.25f); back.Box(d, Pt("#2E3338", 0.35f), b - 0.03f, b + 0.63f, 1.0f, 1.08f, 0.95f, -0.2f); }
                back.Box(d, Sf("timber", "#9A7A54"), 2.8f, 3.6f, 0, 0.5f, 0.9f, -0.2f); back.Box(d, Sf("timber", "#A98A60"), 2.9f, 3.5f, 0.5f, 0.9f, 0.8f, -0.3f); d.Tube(Shapes.Glow(Shapes.Hex("#FFE3B0")), back.P(back.Wide * 0.3f + 0.5f, 2.55f, 0.18f), back.P(back.Wide * 0.3f + 0.5f, 2.4f, 0.18f), 0.09f, 8);
            });
        }

        // ---------- The giants on the roofs ----------

        static void Blob(Kit k, Material m, Vector3 c, float r, float up = 1, float down = 1, int sides = 18) { k.Dome(m, c, r, r * up, sides, 6); Under(k, m, c, r, r * down, sides, 5); }

        /// A round shape standing upright and facing the street: a ring of tube.
        static void Hoop(Kit k, Material m, Vector3 c, Vector3 right, float big, float small, float a0 = 0, float a1 = 360, int n = 28)
        {
            Vector3 P(int i) { float a = (a0 + (a1 - a0) * i / n) * Mathf.Deg2Rad; return c + right * Mathf.Cos(a) * big + Vector3.up * Mathf.Sin(a) * big; }
            for (int i = 0; i < n; i++) k.Tube(m, P(i), P(i + 1), small, 12, a1 - a0 < 359);
        }

        void Topper(Kit k, Kit lit, Vector3 at, int kind)
        {
            var steel = Pt("#4A5056", 0.5f); void Legs(float spread, float high) { foreach (int e in new[] { -1, 1 }) { k.Tube(steel, at + V(e * spread, 0, 0), at + V(e * spread, high, 0), 0.06f, 6); k.Tube(steel, at + V(e * spread, 0, 1.3f), at + V(e * spread, high * 0.8f, 0), 0.045f, 5); } }
            Vector3 U(float y) => at + Vector3.up * y;
            switch (kind)
            {
                case 0:     // Ice cream: a waffle cone, three scoops, a cherry.
                {
                    var cone = Sf("weave", "#D9A05A", 0.12f); k.Cyl(cone, U(0.1f), 0.18f, 2.5f, 18, true, 0.5f, 0.95f); k.Ring(Pt("#C98A44", 0.3f), U(2.45f), 1.02f, 0.22f, 20); foreach (float a in new[] { -0.3f, 0.3f }) k.Tube(steel, U(0) + V(a, 0, 0.5f), U(1.6f), 0.05f, 5);
                    Blob(k, Pt("#F7A6BC", 0.4f), U(3.0f), 1.12f, 0.9f, 0.45f); Blob(k, Pt("#FFF4DC", 0.4f), U(3.95f), 0.95f, 0.9f, 0.4f); Blob(k, Pt("#9ADBC4", 0.4f), U(4.75f), 0.78f, 0.95f, 0.4f); Blob(k, Pt("#D32A3C", 0.75f), U(5.6f), 0.24f);
                    k.Tube(Pt("#4E7A38"), U(5.8f), U(6.2f) + V(0.18f, 0, 0), 0.03f, 5); k.Tube(Sf("weave", "#C98A44", 0.2f), U(3.7f) + V(0.5f, 0, 0), U(5.6f) + V(1.3f, 0, 0), 0.13f, 10);
                    for (int i = 0; i < 14; i++) { float a = i * 2.4f, h = 0.35f + i % 4 * 0.12f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = U(3.0f) + d * 1.04f * Mathf.Sqrt(1 - h * h) + Vector3.up * h; k.Tube(Pt(BoardPaints[i % 8], 0.4f), p, p + V(d.z, 0.4f, -d.x) * 0.17f, 0.035f, 5); }
                    break;
                }
                case 1:     // Three surfboards fanned out.
                    Legs(1.2f, 1.2f); for (int i = -1; i <= 1; i++) { var p = PenAt(k, at + V(i * 0.75f, 0.35f, -0.1f - Mathf.Abs(i) * 0.05f)); BigBoard(p, i * -16, 4.4f - Mathf.Abs(i) * 0.7f, i + 4); }
                    break;
                case 2:     // A pink doughnut with sprinkles.
                {
                    Legs(0.9f, 1.0f); var c = U(2.35f); Hoop(k, Pt("#D89A54", 0.25f), c, Vector3.right, 1.3f, 0.66f); Hoop(k, Pt("#F06CA0", 0.65f), c + V(0, 0, -0.17f), Vector3.right, 1.3f, 0.6f);
                    for (int i = 0; i < 40; i++) { float a = i * 2.39996f, r = 1.0f + (i * 7 % 10) * 0.065f; var p = c + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.17f - Mathf.Sqrt(Mathf.Max(0, 0.36f - (r - 1.3f) * (r - 1.3f)))); var d = V(Mathf.Cos(i * 1.3f), Mathf.Sin(i * 1.3f), 0) * 0.11f; k.Tube(Pt(BoardPaints[i % 8], 0.4f), p - d, p + d, 0.038f, 5); }
                    break;
                }
                case 3:     // A hot dog with a wave of mustard.
                {
                    Legs(1.5f, 0.9f); var bun = Pt("#DFA35A", 0.3f); foreach (float z in new[] { -0.42f, 0.42f }) { k.Tube(bun, U(1.35f) + V(-2, 0, z), U(1.35f) + V(2, 0, z), 0.52f, 14); foreach (int e in new[] { -1, 1 }) Blob(k, bun, U(1.35f) + V(e * 2, 0, z), 0.52f); }
                    var dog = Pt("#B5472E", 0.6f); k.Tube(dog, U(1.8f) + V(-2.45f, 0, 0), U(1.8f) + V(2.45f, 0, 0), 0.44f, 16); foreach (int e in new[] { -1, 1 }) Blob(k, dog, U(1.8f) + V(e * 2.45f, 0, 0), 0.44f);
                    for (int i = 0; i < 36; i++) { Vector3 M(int j) { float z = Mathf.Sin(j * 0.75f) * 0.24f; return U(1.8f) + V(-2.2f + j * 0.122f, Mathf.Sqrt(0.2f - z * z) + 0.03f, z); } k.Tube(Pt("#F6C22C", 0.5f), M(i), M(i + 1), 0.085f, 8); }
                    break;
                }
                case 4:     // A taco.
                {
                    var shell = Pt("#EDB64E", 0.25f); Legs(1.0f, 0.5f); const int N = 16; var o = Vector2.zero;
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < N; i++)
                    {
                        float a = i * Mathf.PI / N, b = (i + 1) * Mathf.PI / N; Vector3 S(float t, float s) => U(0.5f) + V(Mathf.Cos(t) * 2.1f, Mathf.Sin(t) * 2.1f * s, e * (0.25f + 0.55f * Mathf.Sin(t) * s));
                        foreach (var (s0, s1) in new[] { (0f, 0.5f), (0.5f, 1f) }) { k.Quad(shell, S(a, s0), S(a, s1), S(b, s1), S(b, s0), o, o, o, o); k.Quad(shell, S(b, s0), S(b, s1), S(a, s1), S(a, s0), o, o, o, o); }
                        k.Tube(Pt("#D99A38", 0.3f), S(a, 1), S(b, 1), 0.06f, 6);
                    }
                    for (int i = 0; i < 26; i++) { float a = 0.35f + i * 0.095f; var p = U(0.5f) + V(Mathf.Cos(a) * 1.95f, Mathf.Sin(a) * 1.95f, (i % 3 - 1) * 0.3f); Blob(k, Pt(i % 4 == 0 ? "#D8382A" : i % 4 == 1 ? "#6FAE3C" : i % 4 == 2 ? "#8CC455" : "#F6D25A", 0.3f), p, 0.24f + i % 3 * 0.05f, 0.8f, 0.8f, 8); }
                    break;
                }
                case 5:     // Sunglasses.
                {
                    Legs(1.9f, 1.0f); var frame = Pt("#1B1D22", 0.75f); foreach (int e in new[] { -1, 1 }) { var c = U(1.9f) + V(e * 1.3f, 0, 0); Hoop(k, frame, c, Vector3.right, 1.0f, 0.13f); k.Tube(Pt("#3B2A6B", 0.9f), c + V(0, 0, -0.03f), c + V(0, 0, 0.03f), 0.95f, 28); k.Tube(Pt("#8F7CE0", 0.9f), c + V(-0.35f, 0.3f, -0.035f), c + V(-0.35f, 0.3f, -0.04f), 0.3f, 16); k.Tube(frame, c + V(e * 0.95f, 0.35f, 0), c + V(e * 1.05f, 0.35f, 2.2f), 0.1f, 8); }
                    Hoop(k, frame, U(1.95f), Vector3.right, 0.34f, 0.11f, 20, 160, 10);
                    break;
                }
                case 6:     // A crab, claws up.
                {
                    var red = Pt("#D9432E", 0.5f); var pale = Pt("#F08A62", 0.4f); k.Tube(steel, U(0), U(0.8f), 0.2f, 8); Blob(k, red, U(1.2f), 1.35f, 0.55f, 0.35f); foreach (int e in new[] { -1, 1 })
                    {
                        k.Tube(red, U(1.6f) + V(e * 0.4f, 0, -0.7f), U(2.3f) + V(e * 0.45f, 0, -0.85f), 0.07f, 6); Blob(k, White, U(2.4f) + V(e * 0.45f, 0, -0.85f), 0.22f); Blob(k, Pt("#17181A", 0.8f), U(2.42f) + V(e * 0.45f, 0, -1.02f), 0.1f);
                        for (int j = 0; j < 3; j++) { var a = U(1.1f) + V(e * 1.1f, 0, -0.35f + j * 0.5f); var b = U(1.55f) + V(e * 2.0f, 0, -0.5f + j * 0.65f); k.Tube(red, a, b, 0.11f, 7); k.Tube(red, b, U(0.1f) + V(e * 2.5f, 0, -0.6f + j * 0.8f), 0.09f, 7, true, 0.03f); }
                        var s0 = U(1.35f) + V(e * 1.0f, 0, -0.7f); var s1 = U(2.0f) + V(e * 2.0f, 0, -0.95f); k.Tube(red, s0, s1, 0.16f, 8); Blob(k, red, U(2.6f) + V(e * 2.05f, 0, -0.95f), 0.52f, 0.9f, 1.1f); foreach (int c in new[] { -1, 1 }) k.Tube(pale, U(2.85f) + V(e * 2.05f + c * 0.3f, 0, -0.95f), U(3.75f) + V(e * 2.05f + c * 0.1f, 0, -0.95f), 0.2f, 8, true, 0.03f);
                    }
                    k.Tube(Pt("#5A1A14"), U(1.35f) + V(-0.4f, 0, -1.27f), U(1.35f) + V(0.4f, 0, -1.27f), 0.04f, 5);
                    break;
                }
                default:    // A wrapped taffy.
                {
                    Legs(0.8f, 1.0f); for (int i = 0; i < 8; i++) { float x = -1.05f + i * 0.3f; k.Tube(Pt(i % 2 == 0 ? "#F2A0B5" : "#FFFFFF", 0.6f), U(1.9f) + V(x - 0.15f, 0, 0), U(1.9f) + V(x + 0.15f, 0, 0), Mathf.Sqrt(1 - Mathf.Pow((x) / 1.6f, 2)) * 0.95f, 18, true, Mathf.Sqrt(1 - Mathf.Pow((x + 0.3f) / 1.6f, 2)) * 0.95f); }
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; k.Tube(Pt(i % 2 == 0 ? "#8E6CDE" : "#FFFFFF", 0.6f), U(1.9f) + V(e * 1.15f, 0, 0), U(1.9f) + V(e * 2.1f, Mathf.Cos(a) * 0.85f, Mathf.Sin(a) * 0.5f), 0.1f, 5, true, 0.2f); }
                    break;
                }
            }
        }

        static void BigBoard(Pen p, float lean, float len, int seed)
        {
            var deck = Pt(BoardPaints[seed % 8], 0.62f); var stripe = Pt("#FFFFFF", 0.62f); var turn = Quaternion.Euler(0, 0, lean); var o = Vector2.zero; const int N = 14;
            float Half(float u) => 0.52f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.05f + u * 0.95f) * Mathf.PI)), 0.55f); Vector3 At(float x, float u, float z) => p.P(0, 0, 0) + turn * V(x, u * len, z);
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1) / (float)N, ha = Half(a), hb = Half(b);
                p.K.Quad(deck, At(-ha, a, 0), At(-hb, b, 0), At(hb, b, 0), At(ha, a, 0), o, o, o, o); p.K.Quad(deck, At(ha, a, 0.1f), At(hb, b, 0.1f), At(-hb, b, 0.1f), At(-ha, a, 0.1f), o, o, o, o); p.K.Quad(stripe, At(-0.07f, a, -0.01f), At(-0.07f, b, -0.01f), At(0.07f, b, -0.01f), At(0.07f, a, -0.01f), o, o, o, o);
                p.K.Quad(stripe, At(-ha, a, 0.1f), At(-hb, b, 0.1f), At(-hb, b, 0), At(-ha, a, 0), o, o, o, o); p.K.Quad(stripe, At(ha, a, 0), At(hb, b, 0), At(hb, b, 0.1f), At(ha, a, 0.1f), o, o, o, o);
            }
        }

        // ---------- The plaza and the mini golf ----------

        void PierPlaza(Kit k, Kit lit, CityFronts fronts, Rect r)
        {
            var c = V(r.center.x, 0, r.yMin + 10.5f); k.Ground(Sf("tile", "#E9DFC9", 0.6f), r, 0.04f); Map.Add((r, Shapes.Hex("#E9DFC9"), 3)); var stone = Sf("ashlar", "#D9CDB4"); var aqua = Pt("#2F9FB8", 0.4f); var sand = Pt("#F2C98A", 0.35f);
            // A sunburst in the paving round a three-tier fountain with leaping dolphins.
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 0.5f) * Mathf.PI / 12; var o = Vector2.zero; k.Tri(i % 2 == 0 ? aqua : sand, c + V(Mathf.Cos(a) * 4.0f, 0.046f, Mathf.Sin(a) * 4.0f), c + V(Mathf.Cos((a + b) / 2) * 7.2f, 0.046f, Mathf.Sin((a + b) / 2) * 7.2f), c + V(Mathf.Cos(b) * 4.0f, 0.046f, Mathf.Sin(b) * 4.0f), o, o, o); k.Tri(i % 2 == 0 ? aqua : sand, c + V(Mathf.Cos(b) * 4.0f, 0.046f, Mathf.Sin(b) * 4.0f), c + V(Mathf.Cos((a + b) / 2) * 7.2f, 0.046f, Mathf.Sin((a + b) / 2) * 7.2f), c + V(Mathf.Cos(a) * 4.0f, 0.046f, Mathf.Sin(a) * 4.0f), o, o, o); }
            Rim(k, stone, c, 2.95f, 3.45f, 0.04f, 0.62f, 36); k.Ring(stone, c, 2.95f, 0.62f, 36, 0, 360, true); k.Disc(PoolWater, c + Vector3.up * 0.48f, 2.96f, 36); k.Cyl(stone, c, 0.5f, 1.5f, 16, true, 0.5f, 0.34f); Rim(k, stone, c, 0.2f, 1.5f, 1.5f, 1.68f, 28); k.Disc(PoolWater, c + Vector3.up * 1.7f, 1.4f, 28); k.Cyl(stone, c + Vector3.up * 1.68f, 0.26f, 0.9f, 14, true, 0.5f, 0.2f); Rim(k, stone, c, 0.1f, 0.75f, 2.55f, 2.68f, 24); k.Disc(PoolWater, c + Vector3.up * 2.7f, 0.68f, 24);
            var spray = Pt("#DDF3F8", 0.7f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 J(float t) => c + d * (0.72f + t * 0.62f) + Vector3.up * (2.72f + 0.5f * t - 1.5f * t * t); for (int j = 0; j < 4; j++) k.Tube(spray, J(j / 4f), J((j + 1) / 4f), 0.022f, 4, false); Vector3 Q(float t) => c + d * (1.46f + t * 1.0f) + Vector3.up * (1.72f + 0.4f * t - 1.62f * t * t); for (int j = 0; j < 4; j++) k.Tube(spray, Q(j / 4f), Q((j + 1) / 4f), 0.026f, 4, false); }
            var grey = Pt("#7F97A8", 0.6f); for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3 + 0.4f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = V(-d.z, 0, d.x); Vector3 D(float u) => c + d * 2.25f + t * (u - 0.5f) * 1.9f + Vector3.up * (0.45f + Mathf.Sin(u * Mathf.PI) * 0.95f); for (int j = 0; j < 9; j++) { float R(float u) => 0.21f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(u * 0.9f + 0.08f) * Mathf.PI)), 0.6f); k.Tube(grey, D(j / 9f), D((j + 1) / 9f), R(j / 9f), 9, true, R((j + 1) / 9f)); } k.Tube(grey, D(0.5f), D(0.42f) + Vector3.up * 0.4f, 0.1f, 5, true, 0.02f); foreach (int e in new[] { -1, 1 }) k.Tube(grey, D(0.02f), D(0.02f) - t * 0.25f + d * e * 0.3f, 0.07f, 5, true, 0.02f); }
            Solids.Add(new Rect(c.x - 3.3f, c.z - 3.3f, 6.6f, 6.6f));
            foreach (var p in new[] { V(-8.2f, 0, -7.5f), V(8.2f, 0, -7.5f), V(-8.2f, 0, 8.5f), V(8.2f, 0, 8.5f) }) { var at = c + p; if (!r.Contains(new Vector2(at.x, at.z))) continue; Rim(k, stone, at, 0, 1.0f, 0.04f, 0.5f, 20); Palm(at, 8.5f); fronts.Details.Add(d => { var n = PenAt(d, at); for (int i = 0; i < 6; i++) Shrub(n, Mathf.Cos(i * 1.05f) * 0.66f, Mathf.Sin(i * 1.05f) * 0.66f, 0.2f, "5B8B45", BoardPaints[i], i, 0.48f); }); }
            foreach (var p in new[] { V(-6, 0, 0), V(6, 0, 0) }) GlobeLamp(k, c + p + V(0, 0, 6), 3.9f);
            fronts.Details.Add(d => { var n = PenAt(d, c); Bench(n, -5.6f, -4.5f, 230); Bench(n, 5.6f, -4.5f, 130); Bench(n, -5.6f, 4.5f, 310); Bench(n, 5.6f, 4.5f, 50); TrashCan(d, c + V(-7, 0.04f, -3)); TrashCan(d, c + V(7, 0.04f, 3)); PlazaCart(PenAt(d, c + V(5.8f, 0.04f, 9.2f))); });
        }

        /// A striped lemonade cart on two big wheels.
        static void PlazaCart(Pen n)
        {
            var body = Pt("#F6D04E", 0.4f); var white = Pt("#FFFFFF", 0.4f); Bit(n, body, -0.8f, 0.8f, 0.55f, 1.15f, -0.4f, 0.4f); Bit(n, white, -0.9f, 0.9f, 1.15f, 1.2f, -0.5f, 0.5f); for (int i = 0; i < 5; i++) Bit(n, white, -0.72f + i * 0.32f, -0.56f + i * 0.32f, 0.56f, 1.14f, -0.41f, 0.41f);
            foreach (int e in new[] { -1, 1 }) { Hoop(n.K, Pt("#B8402E", 0.4f), n.P(0, 0.42f, e * 0.48f), n.Turn * Vector3.right, 0.4f, 0.035f, 0, 360, 20); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; n.Tube(Pt("#B8402E", 0.4f), V(0, 0.42f, e * 0.48f), V(Mathf.Cos(a) * 0.4f, 0.42f + Mathf.Sin(a) * 0.4f, e * 0.48f), 0.014f, 4); } }
            Parasol(n, 0, 0, 2.6f, 1.4f, "#F6D04E", "#FFFFFF"); for (int i = 0; i < 6; i++) n.Ball(Pt("#F2D02C", 0.4f), -0.6f + i % 3 * 0.12f, 1.27f + i / 3 * 0.09f, -0.1f + i % 2 * 0.1f, 0.06f, 8); n.Cyl(Pane, 0.35f, 1.2f, 0, 0.16f, 0.4f, 12); n.Cyl(Pt("#F6E27A", 0.6f), 0.35f, 1.21f, 0, 0.145f, 0.28f, 12);
        }

        /// Castaway Mini Golf: greens round a volcano, a windmill, a ship and a lighthouse.
        void MiniGolf(Kit k, Kit lit, CityFronts fronts, Rect r)
        {
            var c = V(r.center.x, 0, r.center.y); var s = PenAt(k, c); float hw = r.width / 2, hd = r.height / 2; k.Ground(Sf("grass", "#86A852"), r, 0.032f); Map.Add((r, Shapes.Hex("#6FBF73"), 3)); var green = Sf("carpet", "#3FA05A"); var brick = Sf("brick", "#B5654A", 2); var white = Pt("#FBF8F0", 0.3f);
            int n = Mathf.Max(3, Mathf.FloorToInt((r.width - 6) / 9.2f)); float pitch = (r.width - 4) / n;
            for (int i = 0; i < n * 2; i++)
            {
                float x = -hw + 2 + pitch * (i % n + 0.5f), z = i < n ? -hd + 2.9f : hd - 2.9f, w = pitch / 2 - 0.9f, d = 1.45f; bool bend = i % 3 == 1;
                Bit(s, green, x - w, x + w, 0.03f, 0.07f, z - d, z + d); foreach (int e in new[] { -1, 1 }) { Bit(s, brick, x - w - 0.14f, x + w + 0.14f, 0.03f, 0.2f, z + e * d - 0.07f, z + e * d + 0.07f); Bit(s, brick, x + e * w - 0.07f, x + e * w + 0.07f, 0.03f, 0.2f, z - d, z + d); }
                if (bend) Bit(s, brick, x - 0.1f, x + 0.1f, 0.05f, 0.2f, z - d, z + 0.2f); k.Disc(Pt("#16181A"), s.P(x + w - 0.7f, 0.075f, z), 0.08f, 12); float fx = x + w - 0.7f, fz = z; int hole = i;
                fronts.Details.Add(kd => { var q = PenAt(kd, c); q.Tube(white, V(fx, 0.07f, fz), V(fx, 1.5f, fz), 0.012f, 5); FlagOn(q.K, q.P(fx, 1.48f, fz), Vector3.left * 0.3f, BoardPaints[hole % 8]); q.Ball(White, fx - 1.1f - hole % 3 * 0.4f, 0.1f, fz + 0.3f, 0.035f, 8); Bit(q, Pt("#2F6F86", 0.3f), x - w, x - w + 0.3f, 0.5f, 0.75f, fz - d - 0.4f, fz - d - 0.36f); q.Tube(white, V(x - w + 0.15f, 0, fz - d - 0.38f), V(x - w + 0.15f, 0.5f, fz - d - 0.38f), 0.02f, 5); for (int f = 0; f < 3; f++) Shrub(q, x - w + f * w, fz + d + 0.65f, 0.28f + f % 2 * 0.1f, "4F8A3C", BoardPaints[(hole + f) % 8], f + hole); });
            }
            // Stone paths between the greens, a lagoon round the volcano with two bridges, palms and boulders.
            var path = Sf("slabs", "#CFC2A6"); foreach (int e in new[] { -1, 1 }) Bit(s, path, -hw + 1, hw - 1, 0.03f, 0.045f, e * (hd - 5.7f) - 0.8f, e * (hd - 5.7f) + 0.8f); k.Cyl(Sf("ashlar", "#A99A82"), s.P(0, 0.03f, 0), 5.2f, 0.12f, 30); k.Disc(PoolWater, s.P(0, 0.16f, 0), 4.9f, 30);
            foreach (int e in new[] { -1, 1 }) { float lag = e * hw * 0.31f; k.Cyl(Sf("grass", "#6FA24A"), s.P(lag, 0.03f, 0), 2.4f, 0.1f, 22); Palm(s.P(lag, 0, 0.4f), 7.5f); Palm(s.P(lag + e * 1.2f, 0, -1.0f), 6.2f); Palm(s.P(e * (hw - 3.2f), 0, 1.6f), 7); }
            var boulder = Sf("ashlar", "#8E7F6E", 0.6f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8 + 0.2f; k.Dome(boulder, s.P(Mathf.Cos(a) * 5.05f, 0.05f, Mathf.Sin(a) * 5.05f), 0.38f + i * 7 % 4 * 0.09f, 0.32f + i * 5 % 3 * 0.12f, 6, 2); }
            // A stream winds from a waterfall at one end, past everything, to a stranded pirate ship.
            {
                float Bend(float x) => 3.1f * Mathf.Sin(x * 0.17f); float Wide(float x) => 1.7f + 0.5f * Mathf.Sin(x * 0.41f); float a0 = -hw * 0.84f, a1 = hw * 0.84f; const int M = 48; var shore = Sf("sand", "#E3CD9C"); var o = Vector2.zero;
                for (int i = 0; i < M; i++)
                {
                    float xa = Mathf.Lerp(a0, a1, i / (float)M), xb = Mathf.Lerp(a0, a1, (i + 1) / (float)M), za = Bend(xa), zb = Bend(xb), wa = Wide(xa), wb = Wide(xb); Vector2 U(float x, float z) => new Vector2(x, z) / 2;
                    k.Quad(shore, s.P(xa, 0.04f, za - wa - 1.1f), s.P(xa, 0.04f, za + wa + 1.1f), s.P(xb, 0.04f, zb + wb + 1.1f), s.P(xb, 0.04f, zb - wb - 1.1f), U(xa, za - wa - 1.1f), U(xa, za + wa + 1.1f), U(xb, zb + wb + 1.1f), U(xb, zb - wb - 1.1f));
                    k.Quad(PoolWater, s.P(xa, 0.055f, za - wa), s.P(xa, 0.055f, za + wa), s.P(xb, 0.055f, zb + wb), s.P(xb, 0.055f, zb - wb), U(xa, za - wa), U(xa, za + wa), U(xb, zb + wb), U(xb, zb - wb));
                    if (Mathf.Abs(xa) > 6) foreach (int e in new[] { -1, 1 }) if ((i * 5 + e) % 3 != 0) Boulder(k, s.P(xa, 0.02f, za + e * (wa + 0.15f)), 0.3f + i % 4 * 0.08f, 0.26f + i % 3 * 0.1f, i * 3 + e, "#A99A82");
                }
                for (int i = 0; i < 9; i++) Boulder(k, s.P(a0 - 1.2f + i % 3 * 1.0f - i / 3 * 0.5f, i / 3 * 1.0f - 0.1f, Bend(a0) - 2.2f + i % 3 * 2.1f), 1.7f - i / 3 * 0.35f, 1.5f, i + 40, i % 2 == 0 ? "#8E7F6E" : "#A08E76");
                for (int i = 0; i < 4; i++) { float x = a0 + 0.5f + i * 0.32f, y = 2.9f - i * i * 0.31f, y1 = i == 3 ? 0.06f : 2.9f - (i + 1) * (i + 1) * 0.31f; float z = Bend(a0); k.Quad(Pt("#DDF1F5", 0.8f), s.P(x + 0.32f, y1, z - 0.8f), s.P(x, y, z - 0.7f), s.P(x, y, z + 0.7f), s.P(x + 0.32f, y1, z + 0.8f), o, o, o, o); }
                // Little arched bridges over the stream.
                foreach (float x in new[] { -hw * 0.46f, hw * 0.46f }) { float z = Bend(x), w = Wide(x) + 0.9f; var wood2 = Sf("timber", "#A5713F"); for (int i = 0; i < 12; i++) { float t = (i + 0.5f) / 12, y = 0.1f + 0.55f * Mathf.Sin(t * Mathf.PI); k.Box(wood2, s.P(x, y, z - w + 2 * w * t), V(1.5f, 0.07f, 2 * w / 12 - 0.03f), Quaternion.Euler(-Mathf.Cos(t * Mathf.PI) * 24, 0, 0), Vector2.one * 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float t = i / 6f, u = (i + 1) / 6f; Vector3 H(float q) => V(x + e * 0.72f, 0.95f + 0.55f * Mathf.Sin(q * Mathf.PI), z - w + 2 * w * q); s.Tube(wood2, H(t), H(u), 0.04f, 6); s.Tube(wood2, H(t), H(t) - Vector3.up * 0.88f, 0.035f, 6); } }
                // The ship, heeled over in the sand, with patched sails.
                float px = hw * 0.8f; k.Cyl(shore, s.P(px, 0.03f, Bend(a1)), 5.6f, 0.05f, 26); var ship = PenAt(k, s.P(px, 0.55f, Bend(a1)), 90); Boat(ship, 3, 10.5f, "#6B4A30", 3); var spar = Sf("timber", "#7A5434"); var cloth = Sf("weave", "#EFE6D0"); Bit(ship, Sf("timber", "#7A4E2C"), -1.4f, 1.4f, 0.7f, 1.6f, -5.1f, -3.2f); Bit(ship, Pt("#D9B24A", 0.6f), -1.45f, 1.45f, 1.55f, 1.68f, -5.15f, -3.15f);
                foreach (var (mz, tall) in new[] { (-1.6f, 6.2f), (1.7f, 5.2f) })
                {
                    ship.Tube(spar, V(0, 0.4f, mz), V(0, tall, mz), 0.12f, 8); foreach (float y in new[] { tall * 0.42f, tall * 0.88f }) ship.Tube(spar, V(-1.9f, y, mz), V(1.9f, y, mz), 0.06f, 7);
                    for (int i = 0; i < 6; i++) { float ya = Mathf.Lerp(tall * 0.42f, tall * 0.88f, i / 6f), yb = Mathf.Lerp(tall * 0.42f, tall * 0.88f, (i + 1) / 6f), ba = 0.5f * Mathf.Sin(i / 6f * Mathf.PI), bb = 0.5f * Mathf.Sin((i + 1) / 6f * Mathf.PI); Vector3 A = ship.P(-1.75f, ya, mz + ba), B = ship.P(-1.75f, yb, mz + bb), C = ship.P(1.75f, yb, mz + bb), D = ship.P(1.75f, ya, mz + ba); var u0 = new Vector2(0, ya); var u1 = new Vector2(0, yb); var u2 = new Vector2(3.5f, yb); var u3 = new Vector2(3.5f, ya); k.Quad(cloth, A, B, C, D, u0, u1, u2, u3); k.Quad(cloth, D, C, B, A, u3, u2, u1, u0); }
                    FlagOn(k, ship.P(0, tall, mz), Vector3.right, "#23272C");
                }
                Solids.Add(new Rect(c.x + px - 5.2f, c.z + Bend(a1) - 1.8f, 10.4f, 3.6f)); Solids.Add(new Rect(c.x + a0 - 2.8f, c.z + Bend(a0) - 3, 3.6f, 6));
                fronts.Details.Add(d => { var q = PenAt(d, c); for (int i = 0; i < 34; i++) { float x = -hw + 3 + i * (hw * 2 - 6) / 34, z = Bend(x) + (i % 2 == 0 ? 1 : -1) * (Wide(x) + 1.6f + i % 3 * 0.5f); if (Mathf.Abs(x) < 6.5f || Mathf.Abs(z) > hd - 7) continue; if (i % 4 == 3) Agave(q, x, z, 0.7f, i); else Shrub(q, x, z, 0.4f + i % 3 * 0.12f, i % 2 == 0 ? "4F8A3C" : "6A9A4A", BoardPaints[i % 8], i); } });
                // Palms, boulders and flower beds on the lawns between the stream and the paths.
                for (int i = 0; i < 10; i++)
                {
                    float x = -hw + 6 + (i + 0.5f) * (hw * 2 - 12) / 10; int e = i % 2 == 0 ? 1 : -1; float z = e * (hd - 9.2f + i % 3 * 0.8f); if (Mathf.Abs(z - Bend(x)) < Wide(x) + 2.6f) z = -z; if (Mathf.Abs(z - Bend(x)) < Wide(x) + 2.6f) continue;
                    k.Cyl(Sf("dirt", "#7A5A42"), s.P(x, 0.03f, z), 2.0f, 0.07f, 20); Rim(k, Sf("cobble", "#C9BDA4"), s.P(x, 0, z), 1.95f, 2.15f, 0.03f, 0.2f, 22); if (i % 3 != 2) Palm(s.P(x, 0, z), 6.4f + i % 3); else Boulder(k, s.P(x, 0.02f, z), 0.8f, 0.9f, i + 70, "#A99A82"); float bx = x, bz = z; int n0 = i;
                    fronts.Details.Add(d => { var q = PenAt(d, c); for (int j = 0; j < 9; j++) { float a = j * Mathf.PI * 2 / 9; Shrub(q, bx + Mathf.Cos(a) * 1.35f, bz + Mathf.Sin(a) * 1.35f, 0.26f + j % 3 * 0.05f, j % 2 == 0 ? "4F8A3C" : "6A9A4A", BoardPaints[(n0 + j % 2 * 3) % 8], j + n0); } });
                }
            }
            void Block(float x, float z, float half) => Solids.Add(new Rect(c.x + x - half, c.z + z - half, half * 2, half * 2));
            // The volcano in the middle, glowing at the top.
            var rock = Sf("ashlar", "#7B6A5C", 0.5f); float vx = 0; k.Cyl(rock, s.P(vx, 0, 0), 3.0f, 2.2f, 11, false, 0.5f, 1.9f); k.Cyl(rock, s.P(vx, 2.2f, 0), 1.9f, 2.6f, 11, false, 0.5f, 0.85f); k.Disc(Pt("#E8642E", 0.4f), s.P(vx, 4.72f, 0), 0.82f, 11); lit.Disc(Shapes.Glow(Shapes.Hex("#FF7A2A")), s.P(vx, 4.75f, 0), 0.82f, 11); Block(vx, 0, 4.4f);
            for (int i = 0; i < 4; i++) { float a = i * 1.7f; Vector3 L(float t) { float rr = Mathf.Lerp(0.88f, 3.05f, t); return s.P(vx + Mathf.Cos(a + t * 0.4f) * rr, Mathf.Lerp(4.78f, 0.1f, Mathf.Pow(t, 0.8f)), Mathf.Sin(a + t * 0.4f) * rr); } for (int j = 0; j < 7; j++) { k.Tube(Pt("#E8642E", 0.4f), L(j / 7f), L((j + 1) / 7f), 0.16f, 6); lit.Tube(Shapes.Glow(Shapes.Hex("#FF8A3A")), L(j / 7f), L((j + 1) / 7f), 0.17f, 6); } }
            // The windmill.
            float wx = -hw * 0.62f; var wood = Sf("siding", "#F4F1E8"); k.Cyl(wood, s.P(wx, 0, 0), 1.35f, 3.6f, 8, true, 0.5f, 0.95f); k.Cyl(Sf("shingle", "#B8402E"), s.P(wx, 3.6f, 0), 1.2f, 1.1f, 8, false, 0.5f, 0.05f); Bit(s, Pt("#2F6F86", 0.4f), wx - 0.35f, wx + 0.35f, 0, 1.3f, -1.36f, -1.0f, false); Block(wx, 0, 1.2f);
            var hub = s.P(wx, 3.3f, -1.2f); k.Tube(Pt("#7A5236", 0.3f), hub + V(0, 0, 0.3f), hub + V(0, 0, -0.12f), 0.16f, 10); for (int i = 0; i < 4; i++) { var t = Quaternion.Euler(0, 0, 20 + i * 90); k.Box(Pt("#7A5236", 0.3f), hub + t * V(0, 1.15f, 0), V(0.09f, 2.3f, 0.06f), t, Vector2.one, true, true); k.Box(Pt("#FBF8F0", 0.3f), hub + t * V(0.27f, 1.35f, 0), V(0.42f, 1.7f, 0.03f), t, Vector2.one, true, true); for (int j = 0; j < 5; j++) k.Box(Pt("#E8694F", 0.3f), hub + t * V(0.27f, 0.6f + j * 0.37f, -0.02f), V(0.44f, 0.05f, 0.03f), t, Vector2.one, true, true); }
            // The lighthouse.
            float lx = hw * 0.62f; for (int i = 0; i < 5; i++) { float r0 = 1.05f - i * 0.09f; k.Cyl(i % 2 == 0 ? Pt("#FBF8F0", 0.4f) : Pt("#D9432E", 0.4f), s.P(lx, i * 0.95f, 0), r0, 0.95f, 20, false, 0.5f, r0 - 0.09f); } Rim(k, Pt("#2B2F34", 0.5f), s.P(lx, 0, 0), 0, 0.85f, 4.75f, 4.87f, 20); k.Cyl(Pt("#FFF3C8", 0.7f), s.P(lx, 4.87f, 0), 0.4f, 0.75f, 14); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE9A8")), s.P(lx, 4.87f, 0), 0.42f, 0.74f, 14); k.Cyl(Pt("#D9432E", 0.4f), s.P(lx, 5.62f, 0), 0.6f, 0.55f, 16, false, 0.5f, 0.04f); Block(lx, 0, 1.0f);
            // A low rope fence, a kiosk and the name.
            var post = Sf("timber", "#8A6242"); for (float x = -hw; x <= hw; x += 2.6f) foreach (int e in new[] { -1, 1 }) { s.Tube(post, V(x, 0, e * hd), V(x, 0.85f, e * hd), 0.07f, 7); if (x + 2.6f <= hw) { s.Tube(Pt("#D9C59A"), V(x, 0.78f, e * hd), V(x + 1.3f, 0.6f, e * hd), 0.025f, 5); s.Tube(Pt("#D9C59A"), V(x + 1.3f, 0.6f, e * hd), V(x + 2.6f, 0.78f, e * hd), 0.025f, 5); } }
            foreach (float x in new[] { -hw + 1, hw - 1 }) GlobeLamp(k, s.P(x, 0, 0), 3.6f);
            fronts.Details.Add(d => { var t = new GameObject("Mini golf name").transform; t.SetParent(fronts.Near.transform, false); t.position = c + V(0, 0, 0); var q = PenAt(d, c); Bit(q, Pt("#2F6F86", 0.35f), hw - 5.8f, hw - 0.6f, 1.6f, 2.5f, -hd - 0.12f, -hd - 0.04f); foreach (float x in new[] { hw - 5.5f, hw - 0.9f }) q.Tube(post, V(x, 0, -hd), V(x, 2.6f, -hd), 0.07f, 7); Letters(t, V(hw - 3.2f, 2.05f, -hd - 0.13f), "CASTAWAY MINI GOLF", Color.white, 4.9f, 0.6f); });
        }
    }
}
