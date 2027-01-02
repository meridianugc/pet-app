using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What Japanese places are put together from: tiled roofs with turned-up corners, torii, castle keeps on sloping
    /// walls, paper lanterns, stone lamps, lit signs, vending machines, wires. Tokyo and Hakone both build with it.
    public abstract class Japan : EuroCity
    {
        protected override bool Lived => false;
        public override string Language => "Japanese"; public override string Hello => "いらっしゃいませ!"; public override string Thanks => "ありがとうございます!";
        protected override string Paving => "#6B6A6A"; protected override string Grass => "#6E9A48"; protected override string Awning => "#1E3A6E";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Cherry;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Pine, Town.EuroPlant.Cherry, Town.EuroPlant.Bush);
        protected override Material Street => Surf.Get("asphalt", "#7C7E80", 1) ?? base.Street;
        protected Material redbrick, cream, slate, copper, tar, silver, pane, skin, timber, tile, vermilion, paper, thatch; static Material neon;

        protected override void Prepare()
        {
            redbrick = Surf.Get("brick", "#A4503A") ?? EuroTex.Brick(); cream = EuroTex.Stone("#EDE6D6"); slate = Surf.Get("shingle", "#444A52", 1) ?? M("#444A52", 0.2f); copper = M("#6FA892", 0.35f); tar = M("#15171B", 0.45f); silver = M("#C9CED4", 0.75f); pane = M("#5E7C8E", 0.92f); skin = M("#E0B898", 0.2f);
            timber = PocketPet.Look.Wood("#4A3020"); tile = Surf.Get("shingle", "#565E68", 0.8f) ?? M("#565E68", 0.3f); vermilion = M("#D2391F", 0.35f); paper = M("#F6F1E2", 0.1f); thatch = M("#7A6640", 0.05f); stone = EuroTex.Stone("#A9A69E", 0.9f); roof = tile; water = EuroTex.Water("#3E6B70");
        }

        protected void Walk(float x0, float z0, float x1, float z1) { var r = Rect.MinMaxRect(x0, z0, x1, z1); Town.EuroBegin(L, Rect.MinMaxRect(x0 + 2.6f, z0 + 2.6f, x1 - 2.6f, z1 - 2.6f), 0.06f); Town.EuroWalk(L, r, 2.6f, 0, false, Mathf.Abs((int)(x0 * 3 + z0))); }

        // ---------- Roofs ----------

        /// Eaves that reach out over the walls and turn up at the corners, then climb in a curve to an inner rectangle. Boards and rafters underneath.
        protected void Eave(Kit k, Site s, float hw, float hd, float over, float up, float iw, float id, Material skin2, float lift = 0.9f)
        {
            const int n = 8; float ow = hw + over, od = hd + over; Vector3 R(int side, int i, float t)
            {
                // t 0 is the edge, 1 the inner rectangle; the slope starts shallow and gets steep.
                float a = i * 2f / n - 1, w = Mathf.Lerp(ow, iw, t), d = Mathf.Lerp(od, id, t), y = up * (0.45f * t + 0.55f * t * t) + lift * Mathf.Pow(Mathf.Abs(a), 5) * (1 - t) * (1 - t); return side switch { 0 => s.W(a * w, y, -d), 1 => s.W(w, y, a * d), 2 => s.W(-a * w, y, d), _ => s.W(-w, y, -a * d) };
            }
            const float thick = 0.28f; for (int side = 0; side < 4; side++) for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < 3; j++) k.Face(skin2, R(side, i, j / 3f), R(side, i, (j + 1) / 3f), R(side, i + 1, (j + 1) / 3f), R(side, i + 1, j / 3f), Vector2.one * 0.5f); Vector3 dn = Vector3.down * thick, a = R(side, i, 0), b = R(side, i + 1, 0); k.Face(tar, a + dn, a, b, b + dn, Vector2.one);
                Vector3 In(int q) { float g = q * 2f / n - 1; return side switch { 0 => s.W(g * hw, -0.05f, -hd), 1 => s.W(hw, -0.05f, g * hd), 2 => s.W(-g * hw, -0.05f, hd), _ => s.W(-hw, -0.05f, -g * hd) }; }
                k.Face(timber, In(i), a + dn, b + dn, In(i + 1), Vector2.one * 0.5f); foreach (float g in new[] { 0.25f, 0.75f }) { var p = Vector3.Lerp(In(i), In(i + 1), g); var q = Vector3.Lerp(a, b, g) + dn * 1.25f; k.Tube(vermilion == null ? timber : timber, p + Vector3.down * 0.14f, Vector3.Lerp(p, q, 0.94f), 0.075f, 4, true); }
            }
            for (int c = 0; c < 4; c++) for (int j = 0; j < 3; j++) k.Tube(tar, R(c, n, j / 3f) + Vector3.up * 0.05f, R(c, n, (j + 1) / 3f) + Vector3.up * 0.05f, 0.17f, 6);
        }

        /// The great hall roof: turned-up eaves below, a gable with white plaster ends above, a heavy ridge with horns of gold or tile. s stands at the middle of the walls' top.
        protected void Irimoya(Kit k, Site s, float hw, float hd, float over, float rise, Material skin2, Material ends, bool horns)
        {
            float iw = hw * 0.8f, id = hd * 0.62f, low = rise * 0.42f; Eave(k, s, hw, hd, over, low, iw, id, skin2); var g = s.In(0, low, 0); float high = rise - low;
            foreach (int e in new[] { -1, 1 })
            {
                for (int j = 0; j < 4; j++) { float t0 = j / 4f, t1 = (j + 1) / 4f; float Y(float t) => high * (0.75f * t + 0.25f * t * t); Vector3 A(float u, float t) => g.W(u, Y(t), e * id * 1.06f * (1 - t)); var a = A(-iw - 0.7f, t0); var b = A(-iw - 0.7f, t1); var c = A(iw + 0.7f, t1); var d = A(iw + 0.7f, t0); if (e < 0) k.Face(skin2, a, b, c, d, Vector2.one * 0.5f); else k.Face(skin2, d, c, b, a, Vector2.one * 0.5f); if (e < 0) k.Face(timber, d, c, b, a, Vector2.one * 0.5f); else k.Face(timber, a, b, c, d, Vector2.one * 0.5f); foreach (int o in new[] { -1, 1 }) k.Tube(tar, A(o * (iw + 0.7f), t0) + Vector3.up * 0.05f, A(o * (iw + 0.7f), t1) + Vector3.up * 0.05f, 0.16f, 5); }
                Vector3 l = g.W(e * iw, 0, -id), r = g.W(e * iw, 0, id), top = g.W(e * iw, high * 0.96f, 0); if (e < 0) k.Tri(ends, r, top, l, Vector2.zero, Vector2.up, Vector2.one); else k.Tri(ends, l, top, r, Vector2.zero, Vector2.up, Vector2.one); k.Dome(gold, g.W(e * (iw + 0.68f), high * 0.72f, 0), 0.35f, 0.5f, 8, 3);
            }
            k.Box(tar, g.W(0, high + 0.2f, 0), new Vector3(iw * 2 + 1.6f, 0.7f, 0.6f), Quaternion.Euler(0, s.Yaw, 0), Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) if (horns) { k.Tube(gold, g.W(e * iw, high + 0.5f, 0), g.W(e * (iw + 0.5f), high + 1.5f, 0), 0.3f, 7, true, 0.2f); k.Tube(gold, g.W(e * (iw + 0.5f), high + 1.5f, 0), g.W(e * (iw - 0.1f), high + 2.2f, 0), 0.22f, 7, true, 0.05f); } else k.Block(tar, g.W(e * (iw + 0.7f), high - 0.3f, 0), new Vector3(0.5f, 1.4f, 0.9f), s.Yaw);
        }

        /// A sliding screen: paper behind a wooden lattice, at v = 0 of its own spot.
        protected void Shoji(Kit k, Site s, float wide, float high) { s.Box(k, paper, -wide / 2, wide / 2, 0, high, -0.06f, 0); for (int i = 0; i <= 4; i++) s.Box(k, timber, -wide / 2 + i * wide / 4 - 0.03f, -wide / 2 + i * wide / 4 + 0.03f, 0, high, -0.12f, -0.05f); for (int i = 0; i <= 5; i++) s.Box(k, timber, -wide / 2, wide / 2, i * high / 5 - 0.03f, i * high / 5 + 0.03f, -0.115f, -0.05f); }

        /// Signs that read from the top down, one letter under the other.
        protected void Down(Vector3 at, float yaw, string text, string hex, float size) { for (int i = 0; i < text.Length; i++) Letters(at + Vector3.up * ((text.Length - 1) / 2f - i) * size, yaw, text[i].ToString(), hex, size, size); }

        /// A long block of flats, the kind every suburb here is made of: a balcony to every flat, stairs behind, its number on the end wall. A ladder goes up to the water tank.
        protected void Flats(float x, float z, float yaw, int floors, int number)
        {
            const float len = 46, deep = 10.5f, each = 2.9f; var k = K(x, z); var s = At(x, z, yaw); var wall = Surf.Get("concrete", new[] { "#D9D4C8", "#CFC6B8", "#DADDDC" }[number % 3], 1); var rail = M(new[] { "#E9E6DE", "#B9C4C2", "#D8C6A8" }[number % 3], 0.2f); float H = floors * each + 0.6f;
            s.Box(k, wall, -len / 2, len / 2, 0, H, 0, deep); s.Box(k, wall, -len / 2 - 0.1f, len / 2 + 0.1f, H, H + 0.9f, -0.1f, 0.15f); s.Box(k, wall, -len / 2 - 0.1f, len / 2 + 0.1f, H, H + 0.9f, deep - 0.15f, deep + 0.1f); foreach (int e in new[] { -1, 1 }) s.Box(k, wall, e * len / 2 - 0.12f, e * len / 2 + 0.12f, H, H + 0.9f, 0, deep);
            for (int f = 0; f < floors; f++)
            {
                float y = 0.5f + f * each; s.Box(k, wall, -len / 2, len / 2, y - 0.18f, y, -1.4f, 0); s.Box(k, rail, -len / 2, len / 2, y, y + 1.05f, -1.42f, -1.3f); for (int i = 0; i < 8; i++) { float u = -len / 2 + i * len / 8; s.Box(k, wall, u - 0.07f, u + 0.07f, y, y + each - 0.18f, -1.4f, 0); s.Box(k, pane, u + 0.5f, u + 5.2f, y + 0.05f, y + 2.1f, -0.06f, 0); s.Box(k, silver, u + 2.8f, u + 2.9f, y, y + 2.1f, -0.1f, 0); int what = (i * 7 + f * 5 + number * 3) % 6; if (what < 3) for (int j = 0; j < 4; j++) s.Box(k, M(new[] { "#F1EDE4", "#C94A3C", "#4A78A8", "#E3C25A", "#6E9A74" }[(i + f + j) % 5], 0.05f), u + 0.7f + j * 0.75f, u + 1.3f + j * 0.75f, y + 1.1f + j % 2 * 0.2f, y + 2.05f, -1.12f, -1.09f); else if (what == 3) s.Box(k, white, u + 0.3f, u + 1.1f, y, y + 0.6f, -0.9f, -0.5f); }
                for (int i = 0; i < 4; i++) { float u = -len / 2 + (i + 0.5f) * len / 4; s.Box(k, pane, u - 4.6f, u - 2.4f, y + 0.9f, y + 1.9f, deep, deep + 0.06f); s.Box(k, pane, u + 2.4f, u + 4.6f, y + 0.9f, y + 1.9f, deep, deep + 0.06f); s.Box(k, dark, u - 1.1f, u + 1.1f, y + 0.8f, y + 2.2f, deep, deep + 0.05f); }
            }
            for (int i = 0; i < 4; i++) { float u = -len / 2 + (i + 0.5f) * len / 4; s.Box(k, wall, u - 1.5f, u + 1.5f, 2.9f, 3.1f, deep, deep + 1.6f); s.Box(k, M("#3E6A5A", 0.4f), u - 0.6f, u + 0.6f, 0, 2.3f, deep, deep + 0.09f); }
            foreach (int e in new[] { -1, 1 }) { var side = s.In(e * len / 2, 0, deep / 2, e < 0 ? 90 : -90); Letters(side.W(0, H - 2.6f, -0.12f), side.Yaw + 180, number.ToString(), "#3E5A6E", 3.4f, 2.6f); } k.Cyl(silver, s.W(len / 2 - 6, H + 1.4f, deep / 2), 1.5f, 2.2f, 14); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl(steel, s.W(len / 2 - 6 + a, H, deep / 2 + b), 0.08f, 1.4f, 5);
            s.Solid(-len / 2, len / 2, -1.45f, deep); var p0 = s.W(-len / 2, 0, 0) - new Vector3(L.Origin.x, 0, L.Origin.y); var p1 = s.W(len / 2, 0, deep) - new Vector3(L.Origin.x, 0, L.Origin.y); var deck = High(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.z, p1.z), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.z, p1.z), H + 0.05f, 0.9f); var l = s.In(-len / 2, 0, deep / 2, 90).W(0, 0, -0.1f) - new Vector3(L.Origin.x, 0, L.Origin.y); Ladder(l.x, l.z, yaw + 90, H + 0.05f, deck);
        }

        /// The city that goes on past the edge of the map, small gray boxes to the horizon.
        protected void Sprawl(string name, int n, int seed, Rect r, float tall)
        {
            var k = new Kit { Chart = true }; var rnd = new System.Random(seed); string[] hs = { "#C9C6BE", "#A9A8A2", "#D6D0C2", "#8E9296", "#B8ADA0", "#9AA3A8" }; var win = M("#5E7280", 0.6f);
            for (int i = 0; i < n; i++) { float x = Mathf.Lerp(r.xMin, r.xMax, (float)rnd.NextDouble()), z = Mathf.Lerp(r.yMin, r.yMax, (float)rnd.NextDouble()), w = 10 + rnd.Next(14), d = 10 + rnd.Next(14), h = 6 + (float)rnd.NextDouble() * (float)rnd.NextDouble() * tall; k.Block(M(hs[rnd.Next(6)], 0.15f), P(x, 0, z), new Vector3(w, h, d)); for (float y = 1.6f; y < h - 1.4f; y += 3.2f) k.Box(win, P(x, y + 0.7f, z), new Vector3(w + 0.1f, 1.3f, d + 0.1f)); }
            k.Build(L.Root, name, false, true);
        }

        // ---------- Castles ----------

        /// A slope of fitted stone blocks, wider at the foot.
        protected void Batter(Kit k, float x, float z, float hx, float hz, float high, float lean)
        {
            var m = EuroTex.Stone("#8B8880", 1.6f); float g = Height(x, z); Vector3 A(int c, float t) { float sx = c == 0 || c == 3 ? -1 : 1, sz = c < 2 ? -1 : 1, o = lean * (1 - t) * (1 - t); return P(x + sx * (hx + o), g + t * high, z + sz * (hz + o)); }
            for (int c = 0; c < 4; c++) for (int j = 0; j < 4; j++) { int d = (c + 1) % 4; k.Face(m, A(c, j / 4f), A(c, (j + 1) / 4f), A(d, (j + 1) / 4f), A(d, j / 4f), Vector2.one * 0.35f); } k.Face(stone, A(0, 1), A(3, 1), A(2, 1), A(1, 1), Vector2.one * 0.5f); Solid(x - hx - lean * 0.6f, z - hz - lean * 0.6f, x + hx + lean * 0.6f, z + hz + lean * 0.6f);
        }

        /// A keep of so many floors on a stone base: white plaster, dark boards at each foot, a roof between every two floors. A ladder up the back to the top gallery.
        protected void Keep(float x, float z, float half, int floors, float foot)
        {
            var k = K(x, z); Batter(k, x, z, half, half * 0.86f, foot, foot * 0.32f); float y = Height(x, z) + foot, w = half * 0.92f, d = half * 0.8f; for (int f = 0; f < floors; f++)
            {
                float h = 4.2f; var s = new Site(L, P(x, y, z), 0); s.Box(k, white, -w, w, 0, h, -d, d); s.Box(k, timber, -w - 0.08f, w + 0.08f, 0, 1.3f, -d - 0.08f, d + 0.08f); for (int q = 0; q < 4; q++) { float len = q % 2 == 0 ? w : d, off = q % 2 == 0 ? d : w; var t = new Site(L, P(x, y, z) + Quaternion.Euler(0, q * 90, 0) * new Vector3(0, 0, -off), q * 90); int n = Mathf.Max(2, Mathf.RoundToInt(len / 1.6f)); for (int i = 0; i < n; i++) { float u = -len + (i + 0.5f) * 2 * len / n; t.Box(k, tar, u - 0.45f, u + 0.45f, 1.7f, 3.1f, -0.05f, 0.02f); for (int b = -1; b <= 1; b++) t.Box(k, white, u + b * 0.24f - 0.06f, u + b * 0.24f + 0.06f, 1.7f, 3.1f, -0.1f, -0.03f); } }
                float nw = w * 0.8f, nd = d * 0.8f; if (f == floors - 1) Irimoya(k, new Site(L, P(x, y + h, z), 0), w, d, 1.5f, half * 0.75f, tile, white, floors > 2); else { Eave(k, new Site(L, P(x, y + h - 0.2f, z), 0), w, d, 1.4f, 1.3f, nw - 0.02f, nd - 0.02f, tile, 0.6f); if (floors > 2 && f == 0) foreach (int e in new[] { -1, 1 }) k.Gable(tile, white, P(x, y + h + 0.3f, z + e * (d - 0.2f)), 2.4f, w * 0.9f, 2.2f, 90, 0.3f); }
                y += h + 0.9f; w = nw; d = nd;
            }
        }

        /// A castle wall: sloping stone, white plaster on top with loopholes, a little tiled roof the whole way. Along x or z.
        protected void Rampart(float ax, float az, float bx, float bz)
        {
            bool alongX = Mathf.Abs(bx - ax) > 1; float len = alongX ? bx - ax : bz - az; for (float a = 0; a < len - 0.1f; a += 38)
            {
                float e = Mathf.Min(len, a + 38), m = (a + e) / 2, h = (e - a) / 2, cx = alongX ? ax + m : ax, cz = alongX ? az : az + m; var k = K(cx, cz); Batter(k, cx, cz, alongX ? h : 1.3f, alongX ? 1.3f : h, 3, 0.7f); var s = At(cx, cz, alongX ? 0 : 90); s.Box(k, white, -h, h, 3, 5.2f, -0.35f, 0.35f); for (float u = -h + 2; u < h - 1; u += 4) foreach (int f in new[] { -1, 1 }) s.Box(k, tar, u - 0.2f, u + 0.2f, 3.9f, 4.5f, f < 0 ? -0.38f : 0.34f, f < 0 ? -0.34f : 0.38f); k.Gable(tile, white, s.W(0, 5.2f, 0), h * 2, 1.4f, 0.75f, s.Yaw, 0.1f);
            }
        }

        /// A gate through a castle wall: stone shoulders, thick doors standing open, a long room with its own roof across the top.
        protected void Gatehouse(float x, float z)
        {
            var k = K(x, z); var s = At(x, z, 0); foreach (int e in new[] { -1, 1 }) { Batter(k, x + e * 9.4f, z, 4.2f, 3.4f, 5.2f, 0.7f); s.Box(k, timber, e * 4.6f - 0.4f, e * 4.6f + 0.4f, 0, 5.2f, -0.6f, 0.6f); s.Solid(e * 4.6f - 0.5f, e * 4.6f + 0.5f, -3.2f, 0.6f); s.Box(k, timber, e * 4.1f - 0.12f, e * 4.1f + 0.12f, 0.1f, 4.9f, 0.4f, 3.6f); for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) k.Dome(iron, s.W(e * 3.9f, 1 + i, 1 + j), 0.09f, 0.1f, 6, 2); }
            s.Box(k, timber, -13, 13, 5.2f, 5.8f, -3, 3); s.Box(k, white, -12.6f, 12.6f, 5.8f, 8.8f, -2.7f, 2.7f); foreach (int f in new[] { 0, 1 }) { var t = s.In(0, 0, 0, f * 180); for (int i = 0; i < 9; i++) { float u = -10.4f + i * 2.6f; t.Box(k, tar, u - 0.6f, u + 0.6f, 6.6f, 8.1f, -2.76f, -2.68f); for (int b = -1; b <= 1; b++) t.Box(k, white, u + b * 0.32f - 0.07f, u + b * 0.32f + 0.07f, 6.6f, 8.1f, -2.82f, -2.74f); } } Irimoya(k, s.In(0, 8.8f, 0), 12.6f, 2.7f, 1.4f, 3.4f, tile, white, false);
        }

        // ---------- Gates, lanterns, lamps ----------

        /// A shrine gate you walk through: two leaning posts, a tie beam, a top beam that lifts at its ends.
        protected void Torii(Kit k, Site s, float wide, float high, Material m)
        {
            float r = wide * 0.055f; foreach (int e in new[] { -1, 1 }) { k.Tube(m, s.W(e * (wide / 2 + 0.05f * wide), -0.4f, 0), s.W(e * wide / 2, high * 0.94f, 0), r, 14, true, r * 0.86f); k.Cyl(tar, s.W(e * (wide / 2 + 0.047f * wide), -0.4f, 0), r * 1.25f, 0.9f, 14); s.Solid(e * wide * 0.545f - r * 1.2f, e * wide * 0.545f + r * 1.2f, -r * 1.2f, r * 1.2f); }
            s.Box(k, m, -wide * 0.62f, wide * 0.62f, high * 0.76f, high * 0.76f + r * 1.7f, -r * 0.5f, r * 0.5f); s.Box(k, m, -r * 0.5f, r * 0.5f, high * 0.8f, high * 0.95f, -r * 0.5f, r * 0.5f); const int n = 10; float len = wide * 1.5f; for (int i = 0; i < n; i++) { Vector3 A(int j) { float t = j * 2f / n - 1; return s.W(t * len / 2, high * 0.95f + Mathf.Pow(Mathf.Abs(t), 2.6f) * high * 0.07f, 0); } var a = A(i); var b = A(i + 1); var q = Quaternion.LookRotation(b - a); k.Box(m, (a + b) / 2, new Vector3(r * 1.9f, r * 1.5f, (b - a).magnitude + 0.05f), q, Vector2.one, true, true); k.Box(tar, (a + b) / 2 + Vector3.up * r * 1.05f, new Vector3(r * 2.5f, r * 0.65f, (b - a).magnitude + 0.06f), q, Vector2.one, true, true); }
        }

        /// A paper lantern hanging with its middle at `at`.
        protected void Lantern(Kit k, Vector3 at, string hex, float r, float high)
        {
            var m = Shapes.Glow(Shapes.Hex(hex)); const int n = 5; float Rad(float t) => r * Mathf.Sqrt(Mathf.Max(0.12f, 1 - Mathf.Pow(Mathf.Abs(t), 2.6f) * 0.9f)); for (int i = 0; i < n; i++) { float a = i * 2f / n - 1, b = (i + 1) * 2f / n - 1; k.Cyl(m, at + Vector3.up * a * high / 2, Rad(a), high / n, r > 0.5f ? 20 : 10, false, 0.5f, Rad(b)); } if (r > 0.5f) for (int i = 1; i < 12; i++) { float t = i / 6f - 1; k.Cyl(tar, at + Vector3.up * t * high / 2, Rad(t) + 0.012f, 0.03f, 20, false); }
            foreach (int e in new[] { -1, 1 }) k.Cyl(tar, at + Vector3.up * (e * high / 2 - (e < 0 ? high * 0.06f : 0)), Rad(1) * 1.05f, high * 0.06f, r > 0.5f ? 20 : 8);
        }

        /// A wire or a string of lamps that sags between two points.
        protected void Wire(Kit k, Vector3 a, Vector3 b, float sag, float r = 0.015f) { const int n = 6; for (int i = 0; i < n; i++) { Vector3 S(int j) { float t = j / (float)n; return Vector3.Lerp(a, b, t) + Vector3.down * sag * 4 * t * (1 - t); } k.Tube(tar, S(i), S(i + 1), r, 3, false); } }

        /// A stone lamp as tall as you, a light in its little house.
        protected void StoneLamp(float x, float z)
        {
            var k = K(x, z); var p = G(x, z); k.Cyl(stone, p, 0.5f, 0.25f, 6); k.Cyl(stone, p + Vector3.up * 0.25f, 0.2f, 1.1f, 10); k.Cyl(stone, p + Vector3.up * 1.35f, 0.22f, 0.25f, 6, true, 0.5f, 0.46f); k.Cyl(warm, p + Vector3.up * 1.62f, 0.22f, 0.36f, 6); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Box(stone, p + new Vector3(Mathf.Cos(a) * 0.26f, 1.8f, Mathf.Sin(a) * 0.26f), new Vector3(0.1f, 0.4f, 0.1f)); } k.Cyl(stone, p + Vector3.up * 1.98f, 0.66f, 0.32f, 6, true, 0.5f, 0.16f); k.Dome(stone, p + Vector3.up * 2.3f, 0.12f, 0.24f, 8, 3); Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f);
        }

        /// A high-backed red garden bridge from the middle, along x (yaw 90) or z (0).
        protected void Arc(Kit k, float x, float z, float yaw, float half, float high, Material m)
        {
            var s = At(x, z, yaw); const int n = 10; Vector3 A(float u, float t, float y) => s.W(u, high * (1 - t * t) + y, t * half); for (int i = 0; i < n; i++) { float a = i * 2f / n - 1, b = (i + 1) * 2f / n - 1; var q = Quaternion.LookRotation(A(0, b, 0) - A(0, a, 0)); k.Box(m, A(0, (a + b) / 2, -0.08f), new Vector3(2, 0.16f, (A(0, b, 0) - A(0, a, 0)).magnitude + 0.04f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(m, A(e, a, 0.95f), A(e, b, 0.95f), 0.06f, 6); k.Tube(m, A(e, a, 0.5f), A(e, b, 0.5f), 0.04f, 5); if (i % 2 == 0) { k.Cyl(m, A(e, a, 0), 0.08f, 1.1f, 8); k.Dome(gold, A(e, a, 1.1f), 0.1f, 0.2f, 7, 3); } } }
            var d = new Abroad.Deck { Name = "Bridge", Half = 0.95f }; for (int i = 0; i <= n; i++) d.P.Add(A(0, i * 2f / n - 1, 0)); L.Decks.Add(d.Close());
        }

        // ---------- Signs, machines, wheels ----------

        /// All the lit signs come off one sheet (Tools/signs/tokyo.py): sixteen tall ones on its left half, sixteen wide ones on its right.
        protected static Material Neon { get { if (neon == null) { var t = Resources.Load<Texture2D>("PocketPet/Tex/neon"); neon = new Material(Shapes.Glow(Color.white)) { name = "Neon signs", mainTexture = t }; if (neon.HasProperty("_BaseMap")) neon.SetTexture("_BaseMap", t); } return neon; } }
        void Pane(Kit k, Site s, float wide, float high, float u0, float v0, float du, float dv, float v) => k.Quad(Neon, s.W(-wide / 2, 0, v), s.W(-wide / 2, high, v), s.W(wide / 2, high, v), s.W(wide / 2, 0, v), new Vector2(u0, v0), new Vector2(u0, v0 + dv), new Vector2(u0 + du, v0 + dv), new Vector2(u0 + du, v0));
        /// A wide sign flat on a wall: s is the middle of its lower edge.
        protected void Board(Kit k, Site s, int n, float wide, float high) => Pane(k, s, wide, high, 0.5f + n % 2 * 0.25f, 1 - (n / 2 % 8 + 1) * 0.125f, 0.25f, 0.125f, -0.02f);
        /// A tall sign that sticks out over the walk, readable from both ways along the street.
        protected void Tall(Kit k, Site s, int n, float wide, float high) { s.Box(k, tar, -wide / 2 - 0.08f, wide / 2 + 0.08f, -0.08f, high + 0.08f, -0.18f, 0.18f); for (int f = 0; f < 2; f++) Pane(k, s.In(0, 0, 0, f * 180), wide, high, n % 8 / 16f, 0.5f - n / 8 % 2 * 0.5f, 1 / 16f, 0.5f, -0.2f); }
        protected void Small(Kit k, Site s, int n) => Tall(k, s.In(0, 0, 0, 90), n % 16, 0.42f, 1.68f);

        /// Signs over the walks along the sides of a block (1 south, 2 north, 4 west, 8 east), low ones and high ones in turn, wide ones flat between them.
        protected void Signs(float x0, float z0, float x1, float z1, int sides, float from)
        {
            foreach (var (bit, x, z, yaw, len) in new[] { (1, x0, z0, 0f, x1 - x0), (2, x1, z1, 180f, x1 - x0), (4, x0, z1, 90f, z1 - z0), (8, x1, z0, -90f, z1 - z0) })
            {
                if ((sides & bit) == 0) continue; var s = At(x, z, yaw); int n = Mathf.Abs((int)(x0 * 3 + z0 * 7)) + bit; for (float u = 3; u < len - 2; u += 5.2f + n % 3 * 1.3f, n += 5)
                {
                    var c = s.W(u, 0, 0); var k = K(c.x - L.Origin.x, c.z - L.Origin.y); float high = 4.4f + n % 4 * 0.9f, wide = high / 4, y = from + (n % 3 == 2 ? 5.6f : n % 2 * 0.7f); Tall(k, s.In(u, y, -wide / 2 - 0.3f, 90), n % 16, wide, high); foreach (float h in new[] { 0.5f, high - 0.5f }) s.Box(k, iron, u - 0.05f, u + 0.05f, y + h - 0.05f, y + h + 0.05f, -0.4f, 0.1f);
                    if (n % 4 == 1 && u + 9 < len) { var b = s.In(u + 3.4f, y + 1.6f, -0.24f); b.Box(k, tar, -2.7f, 2.7f, -0.1f, 1.45f, 0, 0.24f); Board(k, b, n % 16, 5.2f, 1.3f); }
                }
            }
        }

        /// A drinks machine, lit day and night.
        protected void Vend(float x, float z, float yaw, int n)
        {
            var at = G(x, z); string body = new[] { "#D3171E", "#1E4FA3", "#F2F2F0", "#0E8A5A" }[Mathf.Abs(n) % 4]; var s = At(x, z, yaw); s.Solid(-0.55f, 0.55f, -0.8f, 0); Town.EuroThing(L, at, 0.9f, 2, (k, p) =>
            {
                var t = new Site(L, p, yaw); t.Box(k, M(body, 0.5f), -0.52f, 0.52f, 0.05f, 1.9f, -0.72f, 0); t.Box(k, glow, -0.45f, 0.45f, 0.95f, 1.8f, -0.74f, -0.7f); string[] cans = { "#D3171E", "#F2C230", "#1E4FA3", "#2F8A4E", "#F4F4F0", "#7A3B1E", "#FF7A1A" }; for (int r = 0; r < 3; r++) for (int i = 0; i < 7; i++) k.Cyl(M(cans[(i * 3 + r * 2 + Mathf.Abs(n)) % 7], 0.6f), t.W(-0.38f + i * 0.127f, 1 + r * 0.27f, -0.77f), 0.042f, 0.17f, 7); t.Box(k, dark, -0.4f, 0.4f, 0.2f, 0.42f, -0.74f, -0.6f); t.Box(k, steel, 0.24f, 0.42f, 0.6f, 0.86f, -0.74f, -0.7f);
            });
        }

        protected void Bikes(float x, float z) { var k = K(x, z); for (int i = 0; i < 7; i++) { float u = x + i * 0.7f; var m = M(new[] { "#C8372D", "#E8ECEE", "#2F5FA0", "#3A3D42" }[i % 4], 0.5f); foreach (float d in new[] { -0.5f, 0.52f }) for (int j = 0; j < 10; j++) { float a = j * Mathf.PI / 5, b = (j + 1) * Mathf.PI / 5; k.Tube(tar, P(u, 0.34f + Mathf.Sin(a) * 0.32f, z + d + Mathf.Cos(a) * 0.32f), P(u, 0.34f + Mathf.Sin(b) * 0.32f, z + d + Mathf.Cos(b) * 0.32f), 0.022f, 4, false); } k.Tube(m, P(u, 0.34f, z - 0.5f), P(u, 0.8f, z - 0.2f), 0.022f, 5); k.Tube(m, P(u, 0.8f, z - 0.2f), P(u, 0.36f, z), 0.022f, 5); k.Tube(m, P(u, 0.36f, z), P(u, 0.8f, z + 0.36f), 0.022f, 5); k.Tube(m, P(u, 0.34f, z + 0.52f), P(u, 0.98f, z + 0.34f), 0.022f, 5); k.Tube(steel, P(u - 0.26f, 1, z + 0.3f), P(u + 0.26f, 1, z + 0.3f), 0.018f, 5); k.Box(tar, P(u, 0.88f, z - 0.24f), new Vector3(0.14f, 0.05f, 0.24f)); k.Box(steel, P(u, 0.86f, z + 0.56f), new Vector3(0.3f, 0.2f, 0.24f), 0, 1, true, true); } Solid(x - 0.3f, z - 0.8f, x + 4.5f, z + 0.85f); }

        /// Bays with small cars, side by side.
        protected void Parking(float x, float z, int n) { var k = K(x, z); for (int i = 0; i <= n; i++) k.Ground(white, L.R(x + i * 6.4f - 3.2f - 0.06f, z - 1.2f, x + i * 6.4f - 3.2f + 0.06f, z + 1.2f), 0.045f); for (int i = 0; i < n; i++) if (i != 1) { float c = x + i * 6.4f; Town.EuroCar(L, P(c, z), 90, i == 0 ? 1 : 0); Solid(c - 1.9f, z - 0.85f, c + 1.9f, z + 0.85f); } }

        /// A sitting dog with pricked ears and a curled tail.
        protected static void Dog(Kit k, Vector3 at, float yaw, Material m)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, -z); k.Tube(m, A(0, 0.3f, -0.42f), A(0, 0.98f, 0.22f), 0.32f, 12, true, 0.24f); foreach (int e in new[] { -1, 1 }) { k.Tube(m, A(e * 0.16f, 0, 0.42f), A(e * 0.14f, 0.8f, 0.26f), 0.09f, 8, true, 0.11f); k.Tube(m, A(e * 0.26f, 0.1f, 0.06f), A(e * 0.24f, 0.32f, -0.36f), 0.14f, 8, true, 0.2f); k.Tube(m, A(e * 0.13f, 1.52f, 0.2f), A(e * 0.18f, e < 0 ? 1.66f : 1.78f, 0.22f), 0.09f, 5, true, 0.02f); }
            k.Tube(m, A(0, 0.95f, 0.18f), A(0, 1.3f, 0.28f), 0.22f, 10, true, 0.19f); k.Dome(m, A(0, 1.14f, 0.3f), 0.24f, 0.44f, 12, 5); k.Tube(m, A(0, 1.3f, 0.42f), A(0, 1.25f, 0.68f), 0.13f, 9, true, 0.08f); k.Tube(m, A(0, 0.24f, -0.6f), A(0, 0.62f, -0.78f), 0.12f, 8, true, 0.14f); k.Tube(m, A(0, 0.62f, -0.78f), A(0, 0.82f, -0.52f), 0.13f, 8, true, 0.05f);
        }
    }
}
