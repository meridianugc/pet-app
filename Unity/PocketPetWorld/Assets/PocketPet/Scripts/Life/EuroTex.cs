using UnityEngine;

namespace PocketPet
{
    /// Surfaces for the old towns abroad, drawn once in code: cobblestones laid in fans,
    /// worn plaster, terracotta roof tiles, cut stone, brick, painted wood siding, and whole
    /// window bays (frame, glass, shutters, sill) to wrap house fronts with.
    public static class EuroTex
    {
        static Texture2D New(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        static float N(float x, float y) => Mathf.PerlinNoise(x, y);
        static Color32 C(Color c) => c;
        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1);

        static Texture2D Done(Texture2D t, Color32[] px) { t.SetPixels32(px); t.Apply(true, true); return t; }

        static Material Real(string set, string hex, float zoom = 1, bool patches = false) => Surf.Ready ? Surf.Get(set, Shapes.Hex(hex), zoom, patches) : null;

        // ---------- Ground ----------

        /// Sampietrini: small dark basalt cubes laid in overlapping fans. 256 px = 2 m.
        /// What streets and squares are paved with.
        public static readonly System.Collections.Generic.HashSet<Material> Paving = new System.Collections.Generic.HashSet<Material>(); public static readonly System.Collections.Generic.HashSet<Material> Dark = new System.Collections.Generic.HashSet<Material>(); static Material Paved(Material m) { if (m != null) Paving.Add(m); return m; }
        public static Material Cobble(string hex = "#6E6862") { var m = Paved(CobbleOf(hex)); if (m != null) Dark.Add(m); return m; } static Material CobbleOf(string hex) => Real("cobble", hex, 1, true) ?? Look.Tex("cobble" + hex, () =>
        {
            const int S = 256; var t = New(S, S); var px = new Color32[S * S];
            var baseC = Shapes.Hex(hex); var joint = Mul(baseC, 0.45f);
            var rng = new System.Random(5);
            float[] shade = new float[512]; for (int i = 0; i < shade.Length; i++) shade[i] = 0.78f + (float)rng.NextDouble() * 0.42f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // Fans: arcs centered on a grid of points 64 px apart, every other row shifted.
                    int fy = y / 64; float cx = (x + (fy % 2) * 32) % 64 - 32, cy = y % 64 + 6;
                    float r = Mathf.Sqrt(cx * cx + cy * cy), a = Mathf.Atan2(cy, cx);
                    float ring = r / 9.5f; int ri = (int)ring; float fr = ring - ri;
                    float arc = a * r / 9.5f; int ai = Mathf.FloorToInt(arc + (ri % 2) * 0.5f); float fa = arc + (ri % 2) * 0.5f - ai;
                    bool gap = fr < 0.12f || fa < 0.12f;
                    float s = shade[((ri * 37 + ai * 11 + fy * 5 + (x + (fy % 2) * 32) / 64 * 3) & 511)];
                    float n = 0.9f + N(x * 0.15f, y * 0.15f) * 0.2f;
                    px[y * S + x] = C(gap ? joint : Mul(baseC, s * n));
                }
            return Done(t, px);
        }, 1, 0.25f);

        /// Big pale paving slabs (travertine) for piazzas. 256 px = 2 m.
        public static Material Slabs(string hex = "#D8CDB8") => Paved(SlabsOf(hex)); static Material SlabsOf(string hex) => Real("slabs", hex, 1, true) ?? Look.Tex("slabs" + hex, () =>
        {
            const int S = 256; var t = New(S, S); var px = new Color32[S * S];
            var baseC = Shapes.Hex(hex); var rng = new System.Random(9);
            float[] shade = new float[64]; for (int i = 0; i < 64; i++) shade[i] = 0.88f + (float)rng.NextDouble() * 0.16f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int row = y / 64; int sx = (x + (row % 2) * 48) % 256;
                    bool joint = y % 64 < 2 || sx % 96 < 2;
                    float holes = N(x * 0.35f, y * 0.35f) > 0.78f ? 0.82f : 1f;   // travertine pits
                    float n = 0.92f + N(x * 0.05f, y * 0.05f) * 0.12f;
                    px[y * S + x] = C(joint ? Mul(baseC, 0.62f) : Mul(baseC, shade[(row * 3 + sx / 96) & 63] * n * holes));
                }
            return Done(t, px);
        }, 1, 0.2f);

        /// Worn plaster on a wall, in a color. 128 px = 2 m.
        public static Material Stucco(string hex) => Real("stucco", hex) ?? Look.Tex("stucco" + hex, () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float n = 0.9f + N(x * 0.06f, y * 0.06f) * 0.12f + N(x * 0.4f, y * 0.4f) * 0.05f;
                    // Damp streaks toward the bottom of the tile.
                    n -= Mathf.Max(0, N(x * 0.02f + 7, 3) - 0.6f) * (1 - y / (float)S) * 0.25f;
                    px[y * S + x] = C(Mul(c, n));
                }
            return Done(t, px);
        }, 1, 0.08f);

        /// Curved terracotta roof tiles (coppi), rows running down the slope. 128 px = 1 m.
        public static Material RoofTile(string hex = "#B4573A") => Real("rooftile", hex) ?? Look.Tex("rooftile" + hex, () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex); var rng = new System.Random(3);
            float[] shade = new float[256]; for (int i = 0; i < 256; i++) shade[i] = 0.8f + (float)rng.NextDouble() * 0.35f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int col = x / 16, row = y / 32;
                    float u = (x % 16) / 16f, v = (y % 32) / 32f;
                    float curve = Mathf.Sin(u * Mathf.PI);                 // the rounded tile
                    float lap = v > 0.85f ? 0.6f : 1f;                     // shadow under the next row
                    float k = shade[(col * 7 + row * 13) & 255] * (0.62f + curve * 0.45f) * lap;
                    k *= 0.92f + N(x * 0.2f, y * 0.2f) * 0.14f;
                    px[y * S + x] = C(Mul(c, k));
                }
            return Done(t, px);
        }, 1, 0.12f);

        /// Cut stone blocks (travertine, granite). 256 px = 2 m.
        public static Material Stone(string hex = "#CFC2A8", float tiles = 1) => Real("ashlar", hex, tiles) ?? Look.Tex("stone" + hex + tiles, () =>
        {
            const int S = 256; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex); var rng = new System.Random(21);
            float[] shade = new float[128]; for (int i = 0; i < 128; i++) shade[i] = 0.86f + (float)rng.NextDouble() * 0.2f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int row = y / 43; int sx = (x + (row % 2) * 60) % 256;
                    bool joint = y % 43 < 2 || sx % 120 < 2;
                    float n = 0.9f + N(x * 0.08f, y * 0.08f) * 0.14f + N(x * 0.5f, y * 0.5f) * 0.05f;
                    px[y * S + x] = C(joint ? Mul(c, 0.66f) : Mul(c, shade[(row * 5 + sx / 120) & 127] * n));
                }
            return Done(t, px);
        }, tiles, 0.15f);

        /// Old red-orange brick (Roman brick for ruins and arches). 128 px = 1 m.
        public static Material Brick(string hex = "#A65A3E") => Real("brick", hex) ?? Look.Tex("brick" + hex, () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex); var rng = new System.Random(4);
            float[] shade = new float[256]; for (int i = 0; i < 256; i++) shade[i] = 0.8f + (float)rng.NextDouble() * 0.3f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int row = y / 8; int sx = (x + (row % 2) * 16) % 128;
                    bool joint = y % 8 < 2 || sx % 32 < 2;
                    px[y * S + x] = C(joint ? Shapes.Hex("#CFC6B4") : Mul(c, shade[(row * 9 + sx / 32) & 255] * (0.92f + N(x * 0.3f, y * 0.3f) * 0.12f)));
                }
            return Done(t, px);
        }, 1, 0.1f);

        /// Painted wood siding (Falu red cottages, ochre town houses). 128 px = 1 m, boards upright.
        public static Material Siding(string hex) => Real("boards", hex) ?? Look.Tex("siding" + hex, () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    bool batten = x % 21 < 3;
                    float n = (batten ? 0.82f : 0.97f) + N(x * 0.05f, y * 0.4f) * 0.08f;
                    px[y * S + x] = C(Mul(c, n));
                }
            return Done(t, px);
        }, 1, 0.12f);

        /// Water: a deep tint with soft ripples (canals, rivers, the sea). 128 px = 4 m.
        public static Material Water(string hex = "#3F7E8C") => (Surf.Ready ? Surf.Water(hex, 0.45f) : null) ?? Look.Tex("water" + hex, () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var c = Shapes.Hex(hex);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float r = Mathf.Sin(x * 0.2f + N(x * 0.04f, y * 0.04f) * 6) * 0.5f + 0.5f;
                    float k = 0.86f + r * 0.18f + N(x * 0.1f, y * 0.1f) * 0.06f;
                    px[y * S + x] = C(Mul(c, k));
                }
            return Done(t, px);
        }, 0.25f, 0.92f);

        // ---------- Window bays ----------

        /// One bay of an old Italian house front: plaster, a tall window with a stone frame,
        /// green (or brown) louvered shutters folded open or shut, and a sill. 128 x 160 px =
        /// one bay 3 m wide by one 3.5 m storey. Variants: 0 shutters open, 1 shut, 2 one open.
        public static Material ItalyBay(string wall, string shutter, int variant)
            => Look.Tex("itbay" + wall + shutter + variant, () => ItalyBayTex(wall, shutter, variant), 1, 0.08f);

        static Texture2D ItalyBayTex(string wall, string shutter, int variant)
        {
            const int W = 128, H = 160; var t = New(W, H); var px = new Color32[W * H];
            var wc = Shapes.Hex(wall); var sc = Shapes.Hex(shutter);
            var frame = Shapes.Hex("#E9E1D0"); var glass = Shapes.Hex("#2C3440"); var glassHi = Shapes.Hex("#6E8296");
            // Window box in px: 46 wide, 84 tall, sitting 34 px above the bottom.
            int wx0 = 41, wx1 = 87, wy0 = 34, wy1 = 118;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = 0.9f + N(x * 0.07f, y * 0.07f) * 0.12f + N(x * 0.5f, y * 0.5f) * 0.04f;
                    Color c = Mul(wc, n);
                    bool inFrame = x >= wx0 - 5 && x < wx1 + 5 && y >= wy0 - 4 && y < wy1 + 7;
                    bool inWin = x >= wx0 && x < wx1 && y >= wy0 && y < wy1;
                    if (inFrame) c = Mul(frame, 0.95f + N(x * 0.3f, y * 0.3f) * 0.06f);
                    if (y >= wy0 - 8 && y < wy0 - 3 && x >= wx0 - 8 && x < wx1 + 8) c = Mul(frame, 0.86f);   // sill
                    if (y >= wy1 + 7 && y < wy1 + 12 && x >= wx0 - 8 && x < wx1 + 8) c = Mul(frame, 0.9f);   // cornice over the window
                    bool shutL = variant == 1 || variant == 2;
                    bool shutR = variant == 1;
                    if (inWin)
                    {
                        int mid = (wx0 + wx1) / 2;
                        bool left = x < mid;
                        if ((left && shutL) || (!left && shutR))
                        {
                            // Louvers: horizontal slats.
                            float slat = ((y - wy0) % 5) < 2 ? 0.72f : 1f;
                            c = Mul(sc, slat * (0.9f + N(x * 0.2f, y * 0.2f) * 0.1f));
                            if (x == mid - 1 || x == mid) c = Mul(sc, 0.6f);
                        }
                        else
                        {
                            bool bar = (x - wx0) % 23 < 2 || (y - wy0) % 28 < 2;
                            float hi = Mathf.Clamp01(1 - Mathf.Abs((x - wx0) - (y - wy0) * 0.4f - 10) / 14f);
                            c = bar ? Mul(frame, 0.9f) : Color.Lerp(glass, glassHi, hi * 0.6f + (y - wy0) / (float)(wy1 - wy0) * 0.25f);
                        }
                    }
                    // Open shutters folded flat against the wall either side of the frame.
                    bool openL = !shutL, openR = !shutR;
                    if (y >= wy0 && y < wy1)
                    {
                        if (openL && x >= wx0 - 5 - 22 && x < wx0 - 6) c = Mul(sc, ((y - wy0) % 5) < 2 ? 0.72f : 1f);
                        if (openR && x >= wx1 + 6 && x < wx1 + 5 + 22) c = Mul(sc, ((y - wy0) % 5) < 2 ? 0.72f : 1f);
                    }
                    // A thin band under the floor line.
                    if (y < 3) c = Mul(wc, 0.8f);
                    px[y * W + x] = c;
                }
            return Done(t, px);
        }

        /// One bay of a Nordic town house: plaster, a white-framed window with six panes, a
        /// little sill. 128 x 128 px = 2.6 m by one 3.2 m storey (stretched in UV).
        public static Material NordicBay(string wall, bool lit = false)
            => Look.Tex("nobay" + wall + lit, () => NordicBayTex(wall), 1, 0.1f);

        static Texture2D NordicBayTex(string wall)
        {
            const int W = 128, H = 128; var t = New(W, H); var px = new Color32[W * H];
            var wc = Shapes.Hex(wall); var frame = Shapes.Hex("#F4F1EA"); var glass = Shapes.Hex("#29323D"); var hiC = Shapes.Hex("#7D93A6");
            int wx0 = 40, wx1 = 88, wy0 = 30, wy1 = 104;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = Mul(wc, 0.92f + N(x * 0.08f, y * 0.08f) * 0.1f);
                    if (x >= wx0 - 5 && x < wx1 + 5 && y >= wy0 - 5 && y < wy1 + 5) c = frame;
                    if (x >= wx0 && x < wx1 && y >= wy0 && y < wy1)
                    {
                        bool bar = (x - wx0) % 24 < 3 || (y - wy0) % 25 < 3;
                        float hi = Mathf.Clamp01(1 - Mathf.Abs((x - wx0) - (y - wy0) * 0.5f - 8) / 12f);
                        c = bar ? frame : Color.Lerp(glass, hiC, hi * 0.55f);
                    }
                    if (y >= wy0 - 9 && y < wy0 - 4 && x >= wx0 - 9 && x < wx1 + 9) c = Mul(frame, 0.85f);
                    px[y * W + x] = c;
                }
            return Done(t, px);
        }

        /// A shop front for the ground floor: a wide glass window over a low panel, with a
        /// door on one side. 128 x 128 px = one 3 m bay, 3.5 m tall.
        public static Material ShopBay(string wall, string trim) => Look.Tex("shopbay" + wall + trim, () =>
        {
            const int W = 128, H = 128; var t = New(W, H); var px = new Color32[W * H];
            var wc = Shapes.Hex(wall); var tc = Shapes.Hex(trim); var glass = Shapes.Hex("#36414C"); var warm = Shapes.Hex("#E9C98A");
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color c = Mul(wc, 0.9f + N(x * 0.07f, y * 0.07f) * 0.12f);
                    bool opening = x >= 12 && x < 116 && y >= 4 && y < 104;
                    if (opening)
                    {
                        c = tc;
                        bool glassArea = x >= 18 && x < 110 && y >= 26 && y < 98;
                        if (glassArea)
                        {
                            // Goods and warm light behind the glass, a little reflection on top.
                            float shelf = ((y - 26) % 18) < 3 ? 0.5f : 1f;
                            float goods = N(x * 0.3f, y * 0.12f);
                            c = Color.Lerp(glass, warm, Mathf.Clamp01(goods * 0.7f) * shelf * 0.8f);
                            c = Color.Lerp(c, Color.white, Mathf.Clamp01(1 - Mathf.Abs((x - 18) - (y - 26) * 0.7f - 30) / 10f) * 0.25f);
                            if (x >= 64 && x < 67) c = tc;
                        }
                    }
                    if (y >= 106 && y < 112 && x >= 8 && x < 120) c = Mul(tc, 0.8f);   // the fascia ledge
                    px[y * W + x] = c;
                }
            return Done(t, px);
        }, 1, 0.3f);

        /// One bay of a Roman arcade: travertine piers with half columns, a round-topped arch
        /// open to the dark inside, and the entablature band on top. 128 x 192 px = 6 m wide by
        /// one 9 m tier (the arena's outer wall is three of these stacked).
        public static Material Arcade(string hex = "#CDBB98") => Look.Tex("arcade" + hex, () =>
        {
            const int W = 128, H = 192; var t = New(W, H); var px = new Color32[W * H];
            var st = Shapes.Hex(hex); var dark = Shapes.Hex("#3B342D"); var deep = Shapes.Hex("#231F1B");
            float cx = W / 2f, archW = 38, springY = 118, baseY = 10;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = 0.86f + N(x * 0.09f, y * 0.09f) * 0.16f + N(x * 0.6f, y * 0.6f) * 0.05f;
                    // Weathering streaks down the stone.
                    n -= Mathf.Max(0, N(x * 0.35f, 3.1f) - 0.62f) * 0.5f * (y / (float)H);
                    Color c = Mul(st, n);
                    if ((y % 24) < 1) c = Mul(st, n * 0.8f);                 // block courses
                    float dx = x - cx;
                    bool inArch = y > baseY && ((y < springY && Mathf.Abs(dx) < archW) || (y >= springY && dx * dx + (y - springY) * (y - springY) < archW * archW));
                    bool rim = !inArch && y > baseY && ((y < springY && Mathf.Abs(dx) < archW + 4) || (y >= springY && dx * dx + (y - springY) * (y - springY) < (archW + 5) * (archW + 5)));
                    if (rim) c = Mul(st, n * 1.06f);
                    if (inArch) c = Color.Lerp(deep, dark, Mathf.Clamp01((y - baseY) / 140f) * 0.6f + N(x * 0.2f, y * 0.2f) * 0.2f);
                    // Half columns on the piers and the band on top.
                    if (!inArch && (x < 7 || x > W - 8)) c = Mul(st, n * (x < 3 || x > W - 4 ? 0.78f : 1.08f));
                    if (y > H - 22) c = Mul(st, n * ((y > H - 8) ? 1.05f : (y > H - 12 ? 0.82f : 0.97f)));
                    if (y < 4) c = Mul(st, 0.75f);
                    px[y * W + x] = c;
                }
            return Done(t, px);
        }, 1, 0.08f);

        /// One bay of a Venetian palazzo: brick-red, pink or ochre plaster with a white stone
        /// frame around a tall pointed (Gothic) window, a little balcony ledge under it.
        /// 128 x 160 px = 3 m by one 3.5 m storey.
        public static Material VeniceBay(string wall, int variant) => Look.Tex("vebay" + wall + variant, () =>
        {
            const int W = 128, H = 160; var t = New(W, H); var px = new Color32[W * H];
            var wc = Shapes.Hex(wall); var frame = Shapes.Hex("#EDE8DE"); var glass = Shapes.Hex("#2A3038"); var shut = Shapes.Hex(variant == 1 ? "#3E5E3A" : "#5C4632");
            float cx = W / 2f, hw = 21, spring = 100, y0 = 30;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = 0.86f + N(x * 0.08f, y * 0.08f) * 0.16f + N(x * 0.45f, y * 0.45f) * 0.05f;
                    // Patches where the plaster fell off and the brick shows.
                    float patch = N(x * 0.04f + 7, y * 0.05f + variant * 3);
                    Color c = patch > 0.72f ? Mul(Shapes.Hex("#9A4A36"), 0.85f + ((x / 6 + y / 3) % 2) * 0.1f) : Mul(wc, n);
                    float dx = Mathf.Abs(x - cx);
                    // Pointed arch: two circles meeting at the top.
                    float r = hw * 1.6f;
                    bool arch = y >= spring && ((x - (cx + hw - r)) * (x - (cx + hw - r)) + (y - spring) * (y - spring) < r * r) && ((x - (cx - hw + r)) * (x - (cx - hw + r)) + (y - spring) * (y - spring) < r * r);
                    bool win = (y >= y0 && y < spring && dx < hw) || arch;
                    float rr = r + 5;
                    bool archF = y >= spring && ((x - (cx + hw - r)) * (x - (cx + hw - r)) + (y - spring) * (y - spring) < rr * rr) && ((x - (cx - hw + r)) * (x - (cx - hw + r)) + (y - spring) * (y - spring) < rr * rr);
                    bool fr = !win && ((y >= y0 - 4 && y < spring && dx < hw + 5) || archF);
                    if (fr) c = Mul(frame, 0.95f + N(x * 0.3f, y * 0.3f) * 0.06f);
                    if (win) c = variant == 2 && x < cx ? Mul(shut, ((y % 5) < 2) ? 0.75f : 1f) : Color.Lerp(glass, Shapes.Hex("#5E7286"), Mathf.Clamp01(1 - Mathf.Abs((x - cx) - (y - y0) * 0.3f) / 16f) * 0.5f);
                    if (y >= y0 - 10 && y < y0 - 4 && dx < hw + 10) c = Mul(frame, 0.85f);      // ledge
                    if (y < 3) c = Mul(frame, 0.8f);
                    px[y * W + x] = c;
                }
            return Done(t, px);
        }, 1, 0.08f);

        /// The doge's palace style wall: pale pink and white stone laid in a diamond pattern,
        /// with a few big pointed windows. 128 x 128 px = 6 m square.
        public static Material Diamond() => Look.Tex("diamond", () =>
        {
            const int S = 128; var t = New(S, S); var px = new Color32[S * S];
            var pink = Shapes.Hex("#E7C3B5"); var white = Shapes.Hex("#F1ECE4"); var glass = Shapes.Hex("#2C3138");
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int u = (x + y) / 8, v = (x - y + S) / 8;
                    Color c = ((u + v) % 2 == 0) ? pink : white;
                    c = Mul(c, 0.9f + N(x * 0.1f, y * 0.1f) * 0.12f);
                    float dx = Mathf.Abs(x - 64);
                    bool win = (y > 34 && y < 84 && dx < 13) || (y >= 84 && y < 100 && dx < 13 - (y - 84) * 0.8f);
                    if (win) c = glass;
                    else if ((y > 30 && y < 88 && dx < 17) || (y >= 84 && y < 104 && dx < 17 - (y - 84) * 0.8f)) c = Mul(white, 0.96f);
                    px[y * S + x] = c;
                }
            return Done(t, px);
        }, 1, 0.1f);
    }
}
