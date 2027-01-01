using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities of Portugal share: painted tiles, black and white paving, iron kiosks, tuk-tuks, arcades, a house that holds on to a hill.
    public abstract class LusoCity : IberCity
    {
        protected Material azulejo, lioz, pretaP, granite, asph, straw, telha, slate; protected Abroad.Way bridgeWay;
        protected Material cal2 => lime2;

        // ---------- Blue pictures ----------

        const int TileW = 512, TileH = 256, TilePx = 16;
        static float N(float x, float y) => Mathf.PerlinNoise(x + 31.7f, y + 12.3f);
        /// A picture in cobalt on white tiles, sixteen high and thirty-two wide: hills, a castle, a river with boats, people on the bank, in a scrolled frame.
        public static Material TilePicture(int seed) => PocketPet.Look.Tex("azulejo-picture" + seed, () =>
        {
            var v = new float[TileW * TileH]; var r = new System.Random(seed * 77 + 5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); float o = seed * 13.7f;
            void Put(int x, int y, float d) { if (x >= 0 && y >= 0 && x < TileW && y < TileH) v[y * TileW + x] = Mathf.Max(v[y * TileW + x], d); }
            void Set(int x, int y, float d) { if (x >= 0 && y >= 0 && x < TileW && y < TileH) v[y * TileW + x] = d; }
            void Rect2(float x0, float y0, float x1, float y1, float d) { for (int y = (int)y0; y < y1; y++) for (int x = (int)x0; x < x1; x++) Set(x, y, d + (x - x0 < 1.5f ? 0.35f : x1 - x < 3 ? 0.18f : 0)); }
            void Blob(float cx, float cy, float rx, float ry, float d) { for (int y = (int)(cy - ry); y <= cy + ry; y++) for (int x = (int)(cx - rx); x <= cx + rx; x++) { float a = (x - cx) / rx, b = (y - cy) / ry; if (a * a + b * b < 1) Set(x, y, d * (1.05f - 0.45f * b - 0.2f * a)); } }
            // Sky and clouds, three rows of hills, each darker than the one behind.
            for (int y = 0; y < TileH; y++) for (int x = 0; x < TileW; x++) { float c = N(x * 0.012f + o, y * 0.03f), f = y / (float)TileH; v[y * TileW + x] = Mathf.Clamp01((c - 0.52f) * 1.1f) * Mathf.InverseLerp(0.4f, 0.8f, f) + 0.05f * f; }
            for (int i = 0; i < 3; i++) for (int x = 0; x < TileW; x++) { float h = 150 - i * 26 + 40 * (N(x * (0.006f + i * 0.004f) + o + i * 9, i * 3.1f) - 0.5f) * 2; for (int y = 60; y < h; y++) Set(x, y, 0.16f + i * 0.13f + 0.12f * N(x * 0.09f, y * 0.16f + i) + (h - y < 2 ? 0.3f : 0)); }
            // A castle on one of them, a village on another.
            float cx0 = R(90, 200); for (int i = 0; i < 5; i++) { float x = cx0 + i * 17, h = i % 2 == 0 ? 44 : 28; Rect2(x, 118, x + 17, 118 + h, 0.34f); for (int j = 0; j < 4; j++) Rect2(x + j * 4.4f, 118 + h, x + j * 4.4f + 2.4f, 122 + h, 0.6f); Rect2(x + 7, 128, x + 10, 136, 0.85f); }
            float vx = R(300, 400); for (int i = 0; i < 6; i++) { float x = vx + i * 14, h = 14 + r.Next(12); Rect2(x, 104, x + 12, 104 + h, 0.12f); for (int j = 0; j < 7; j++) Rect2(x + j, 104 + h + j, x + 12 - j, 105 + h + j, 0.62f); Rect2(x + 4, 108, x + 7, 113, 0.8f); }
            // The river, and a boat with a square sail coming down it.
            for (int y = 34; y < 92; y++) for (int x = 0; x < TileW; x++) { float w = Mathf.Sin(y * 1.3f + N(x * 0.03f, y * 0.1f) * 9); Set(x, y, 0.09f + (w > 0.7f ? 0.24f : 0)); }
            foreach (float bx in new[] { R(70, 150), R(330, 420) }) { for (int x = -34; x <= 34; x++) { float up = Mathf.Pow(Mathf.Abs(x) / 34f, 3) * 14; for (int y = 0; y < 8; y++) Set((int)(bx + x), (int)(58 + up + y), 0.8f - y * 0.05f); } Rect2(bx - 1, 66, bx + 1, 112, 0.85f); for (int y = 74; y < 108; y++) for (int x = -20; x <= 20; x++) Set((int)(bx + x + Mathf.Sin((y - 74) * 0.09f) * 5), y, 0.14f + (x % 9 == 0 ? 0.2f : 0) + Mathf.Clamp01((x + 20) / 60f) * 0.2f); for (int i = 0; i < 4; i++) Blob(bx - 20 + i * 11, 69, 5, 4, 0.6f); Blob(bx + 28, 80, 3, 3.4f, 0.75f); Rect2(bx + 26, 68, bx + 31, 77, 0.7f); }
            // The bank in front, with everybody on it.
            for (int x = 0; x < TileW; x++) { float h = 32 + 12 * N(x * 0.02f + o, 8); for (int y = 0; y < h; y++) Set(x, y, 0.34f + 0.3f * N(x * 0.16f, y * 0.22f) + (h - y < 2 ? 0.25f : 0)); }
            for (int i = 0; i < 9; i++) { float x = 40 + i * 51 + R(-12, 12), y = 24 + R(0, 8), d = R(0.62f, 0.9f); if (i % 4 == 2) { Blob(x, y + 16, 15, 8, d); Blob(x + 17, y + 26, 5, 5, d); for (int j = 0; j < 4; j++) Rect2(x - 11 + j * 7, y, x - 8.5f + j * 7, y + 12, d); Rect2(x - 4, y + 22, x + 3, y + 36, d * 0.6f); Blob(x, y + 40, 3.4f, 4, d * 0.5f); Rect2(x + 4, y + 26, x + 5.4f, y + 56, 0.9f); } else { for (int j = 0; j < 20; j++) Rect2(x - 7 + j * 0.24f, y + j, x + 7 - j * 0.24f, y + j + 1, d * (0.8f + j * 0.012f)); Rect2(x - 3.6f, y + 18, x + 3.6f, y + 29, d * 0.75f); Blob(x, y + 34, 3.6f, 4.4f, 0.34f); Blob(x, y + 37.6f, 4.2f, 2.4f, 0.9f); if (i % 3 == 0) Blob(x + 1, y + 43, 7, 4, 0.7f); } }
            foreach (float tx in new[] { R(16, 40), R(470, 490) }) { Rect2(tx - 3, 30, tx + 3, 120, 0.72f); for (int i = 0; i < 26; i++) Blob(tx + R(-26, 26), 120 + R(-16, 46), R(8, 15), R(6, 11), R(0.35f, 0.85f)); }
            // The frame: two lines and a scroll that never ends.
            for (int y = 0; y < TileH; y++) for (int x = 0; x < TileW; x++) { float e = Mathf.Min(Mathf.Min(x, TileW - 1 - x), Mathf.Min(y, TileH - 1 - y)); if (e >= 17) continue; float s = (y < 17 || y > TileH - 18) ? x : y, w = Mathf.Sin(s * 0.196f) * 4.2f + 8.5f; bool on = Mathf.Abs(e - w) < 1.7f || (s % 32 - 16) * (s % 32 - 16) + (e - (16 - w)) * (e - (16 - w)) < 9; v[y * TileW + x] = e > 14.5f || e < 1.5f ? 0.9f : on ? 0.72f : 0.07f; }
            var t = new Texture2D(TileW, TileH, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; var px = new Color32[TileW * TileH]; var white = new Color(0.955f, 0.95f, 0.925f); var mid = new Color(0.36f, 0.52f, 0.76f); var deep = new Color(0.07f, 0.16f, 0.42f);
            for (int y = 0; y < TileH; y++) for (int x = 0; x < TileW; x++) { float d = Mathf.Clamp01(v[y * TileW + x]); var c = d < 0.5f ? Color.Lerp(white, mid, d * 2) : Color.Lerp(mid, deep, d * 2 - 1); int tx = x / TilePx, ty = y / TilePx; float tone = 0.96f + ((tx * 37 + ty * 91 + seed * 17) % 11) * 0.007f; if (x % TilePx == 0 || y % TilePx == 0) tone *= 0.84f; c *= tone; c.a = 1; px[y * TileW + x] = c; } t.SetPixels32(px); t.Apply(true, true); return t;
        }, 1, 0.6f);

        /// One tile that repeats: 0 blue stars, 1 blue and yellow quatrefoils, 2 green diamonds, 3 blue checks, 4 mustard flowers.
        public static Material TilePattern(int kind) => PocketPet.Look.Tex("azulejo-pattern" + kind, () =>
        {
            const int S = 128; var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; var px = new Color32[S * S]; var white = new Color(0.94f, 0.935f, 0.905f); var blue = new Color(0.16f, 0.32f, 0.62f); var pale = new Color(0.55f, 0.7f, 0.86f); var gold = new Color(0.88f, 0.68f, 0.2f); var leaf = new Color(0.16f, 0.44f, 0.36f);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                int lx = x % 32, ly = y % 32; float a = lx - 15.5f, b = ly - 15.5f, r = Mathf.Sqrt(a * a + b * b), g = Mathf.Atan2(b, a), q = Mathf.Abs(a) + Mathf.Abs(b), far = 31 - q; var c = white;
                switch (kind) { case 0: { float s = 8.5f + 4.5f * Mathf.Cos(g * 8); if (r < s) c = blue; if (r < 4) c = white; if (r < 2) c = gold; if (far < 7) c = pale; if (far < 3) c = blue; break; } case 1: { float s = 6 + 6.5f * Mathf.Abs(Mathf.Cos(g * 2)); if (r < s + 1.6f) c = blue; if (r < s) c = pale; if (r < 3.4f) c = gold; if (far < 8) c = gold; if (far < 4) c = blue; break; } case 2: { if (q < 15) c = leaf; if (q < 11) c = white; if (q < 7) c = leaf; if (q < 3) c = gold; break; } case 3: { bool on = (x / 16 + y / 16) % 2 == 0; c = on ? blue : white; if (Mathf.Abs(x % 16 - 7.5f) + Mathf.Abs(y % 16 - 7.5f) < 4) c = on ? white : blue; break; } default: { float s = 7 + 5 * Mathf.Cos(g * 5); if (r < s) c = gold; if (r < 3) c = leaf; if (far < 6) c = leaf; break; } }
                float tone = 0.95f + ((x / 32 * 5 + y / 32 * 3) % 4) * 0.02f; if (lx == 0 || ly == 0) tone *= 0.8f; c *= tone; c.a = 1; px[y * S + x] = c;
            }
            t.SetPixels32(px); t.Apply(true, true); return t;
        }, 1, 0.6f);

        /// A tile picture on a wall of its own Site: v 0 is the wall, and it hangs a finger's width in front of it.
        protected void Panel(Kit k, Site s, float u0, float u1, float y0, float y1, int seed, float off = 0.05f) => k.Quad(TilePicture(seed), s.W(u0, y0, -off), s.W(u0, y1, -off), s.W(u1, y1, -off), s.W(u1, y0, -off), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        /// A wall covered in one pattern, four tiles to 56 centimeters.
        protected void Tiled(Kit k, Site s, float u0, float u1, float y0, float y1, int kind, float off = 0.03f) { const float U = 0.9f; k.Quad(TilePattern(kind), s.W(u0, y0, -off), s.W(u0, y1, -off), s.W(u1, y1, -off), s.W(u1, y0, -off), new Vector2(u0, y0) * U, new Vector2(u0, y1) * U, new Vector2(u1, y1) * U, new Vector2(u1, y0) * U); }

        // ---------- What stands in the streets ----------

        /// The black and white waves underfoot: laid by hand by men sitting on tiny stools, and lethal in the rain.
        protected void Waves(float x0, float z0, float x1, float z1, float y, float each = 5.4f)
        {
            K((x0 + x1) / 2, (z0 + z1) / 2).Ground(lioz, L.R(x0, z0, x1, z1), y, 0.6f); for (float z = z0 + each * 0.7f; z < z1 - each * 0.6f; z += each) for (float x = x0; x < x1 - 0.05f; x += 1.6f) { float e = Mathf.Min(x1, x + 1.6f); float S(float q) => z + Mathf.Sin(q * 0.62f) * 1.25f; var k = K((x + e) / 2, z); k.Face(pretaP, P(x, y + 0.014f, S(x) - 0.85f), P(x, y + 0.014f, S(x) + 0.85f), P(e, y + 0.014f, S(e) + 0.85f), P(e, y + 0.014f, S(e) - 0.85f), Vector2.one * 0.6f); }
        }
        /// A green cast-iron kiosk with a pointed hat: coffee, ginjinha, gossip.
        protected override void YardKiosk(float x, float z, float yaw, string hex, string name) { if (telha == null) base.YardKiosk(x, z, yaw, hex, name); else Quiosque(x, z, yaw, hex, name); }
        protected void Quiosque(float x, float z, float yaw, string hex, string name)
        {
            var k = K(x, z); var m = M(hex, 0.5f); k.Cyl(m, P(x, 0, z), 1.5f, 1.05f, 8, false); k.Cyl(lioz, P(x, 1.05f, z), 1.72f, 0.07f, 8); for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4; k.Tube(m, P(x + Mathf.Cos(a) * 1.42f, 1.1f, z + Mathf.Sin(a) * 1.42f), P(x + Mathf.Cos(a) * 1.42f, 2.7f, z + Mathf.Sin(a) * 1.42f), 0.05f, 5); } k.Cyl(warm, P(x, 1.12f, z), 0.7f, 1.5f, 8); Eave(k, m, P(x, 2.7f, z), 1.4f, 2.3f, 8, 0.3f); k.Cyl(m, P(x, 2.7f, z), 2.3f, 0.5f, 8, true, 0.5f, 1.2f); k.Cyl(m, P(x, 3.2f, z), 1.2f, 1.4f, 8, true, 0.5f, 0.1f); Ball(k, gilt, P(x, 4.7f, z), 0.13f, 8, 4); SolidPoly(x, z, 1.6f, 8, 0); var s = At(x, z, yaw); On(s, 0, 2.95f, -2.1f, name, "#F6E8C8", 2.4f, 0.34f);
            foreach (int e in new[] { -1, 1 }) { var o = s.W(e * 2.6f, 0, -3) - P(0, 0, 0); k.Cyl(iron, P(o.x, 0, o.z), 0.05f, 0.72f, 6); k.Cyl(m, P(o.x, 0.72f, o.z), 0.4f, 0.03f, 12); foreach (int f in new[] { -1, 1 }) { k.Cyl(iron, P(o.x + f * 0.75f, 0, o.z), 0.03f, 0.45f, 5); k.Cyl(m, P(o.x + f * 0.75f, 0.45f, o.z), 0.2f, 0.04f, 8); } SolidPoly(o.x, o.z, 0.4f, 6, 0); } Someone(x + 0.1f, 0.02f, z + 0.1f, yaw + 180);
        }
        /// A wing with a walk-through arcade under it: s stands on its left front corner, u along it, v into it.
        protected void ArcadeWing(Site s, float len, float deep, float H, Material wall, Material trim, float bay = 4.6f, float walk = 4.6f)
        {
            const float Up0 = 6.2f; int n = Mathf.Max(1, Mathf.RoundToInt(len / bay)); float b = len / n; Kit Kk(float u) { var c = s.W(u, 0, 2) - P(0, 0, 0); return K(c.x, c.z); }
            for (int i = 0; i <= n; i++) { float u = i * b, a0 = Mathf.Max(0, u - 0.75f), a1 = Mathf.Min(len, u + 0.75f); var k = Kk(u); s.Box(k, lioz, a0, a1, 0, Up0, 0, 1.1f); s.Solid(a0, a1, 0, 1.1f); if (i == n) break; ArchCut(k, s, u + b / 2, 3.5f, b / 2 - 0.75f, Up0, 0, 1.1f, trim, 0.9f); s.Box(k, whiteL, u, u + b, Up0 - 0.3f, Up0, 0, walk); s.Box(k, wall, u, u + b, 0, Up0, walk, deep); if (i % 2 == 0) { Opening(k, s.In(0, 0, walk), u + b / 2, 0.04f, 1.9f, 3.4f, true, lioz, i % 4 == 0 ? oak : shade, 0.3f); } else { Opening(k, s.In(0, 0, walk), u + b / 2, 0.9f, 1.7f, 2.4f, false, lioz, warm, 0.3f); } if (i % 3 == 1) { k.Tube(iron, s.W(u + b / 2, Up0 - 0.3f, walk / 2), s.W(u + b / 2, 4.7f, walk / 2), 0.02f, 4); k.Cyl(warm, s.W(u + b / 2, 4.2f, walk / 2), 0.2f, 0.5f, 6, true, 0.5f, 0.28f); } }
            for (float u = 0; u < len - 0.1f; u += 24) { float e = Mathf.Min(len, u + 24); var k = Kk((u + e) / 2); var q = s.In(0, Up0, 0); q.Box(k, wall, u, e, 0, H - Up0, 0, deep); Rows(k, q, u, e, H - Up0, wall, trim, H > 13 ? 2 : 1, b); Town.EuroLedge(k, lioz, s.W(u, Up0 - 0.2f, 0), s.W(e, Up0 - 0.2f, 0), 0.4f, 0.35f); Town.EuroLedge(k, lioz, s.W(u, H - 0.4f, 0), s.W(e, H - 0.4f, 0), 0.5f, 0.6f); k.Ground(slabG, Bounds(s, u, e, 0, walk), 0.024f, 0.4f); }
            s.Solid(0, len, walk, deep);
        }
        protected Rect Bounds(Site s, float u0, float u1, float v0, float v1) { var a = s.W(u0, 0, v0) - P(0, 0, 0); var b = s.W(u1, 0, v1) - P(0, 0, 0); return L.R(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }
        protected Material whiteL => lime2;
        /// Three wheels, a canopy and an engine with opinions.
        protected void TukTuk(float x, float z, float yaw, string hex) => Town.EuroThing(L, G(x, z), 2.4f, 2.4f, (k, p) => DrawTuk(k, p, yaw, hex));
        public static void DrawTuk(Kit k, Vector3 p, float yaw, string hex)
        {
            var q = Quaternion.Euler(0, yaw, 0); var m = Shapes.Mat(Shapes.Hex(hex), 0.6f); var dk = Shapes.Mat(Shapes.Hex("#22262A"), 0.3f); var cr = Shapes.Mat(Shapes.Hex("#F4F1E8"), 0.2f); void Bx(Material w, float u, float y, float v, float su, float sy, float sv) => k.Box(w, p + q * new Vector3(u, y, v), new Vector3(su, sy, sv), q, Vector2.one, true, true);
            Bx(m, 0, 0.55f, -0.35f, 1.35f, 0.5f, 1.7f); Bx(m, 0, 0.75f, 0.95f, 0.8f, 0.8f, 0.7f); Bx(cr, 0, 0.92f, -0.75f, 1.15f, 0.26f, 0.5f); Bx(cr, 0, 1.25f, -1.05f, 1.15f, 0.5f, 0.12f); Bx(cr, 0, 0.92f, 0.15f, 0.7f, 0.2f, 0.4f); Bx(m, 0, 1.92f, -0.1f, 1.45f, 0.08f, 2.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(dk, p + q * new Vector3(e * 0.62f, 0.8f, -1.1f), p + q * new Vector3(e * 0.62f, 1.9f, -1.1f), 0.03f, 5); k.Tube(dk, p + q * new Vector3(e * 0.36f, 1.1f, 1.05f), p + q * new Vector3(e * 0.6f, 1.9f, 0.85f), 0.03f, 5); k.Tube(dk, p + q * new Vector3(e * 0.55f, 0.26f, -0.8f), p + q * new Vector3(e * 0.75f, 0.26f, -0.8f), 0.27f, 12); } k.Tube(dk, p + q * new Vector3(-0.07f, 0.26f, 1.15f), p + q * new Vector3(0.07f, 0.26f, 1.15f), 0.27f, 12); k.Tube(cr, p + q * new Vector3(0, 0.85f, 1.3f), p + q * new Vector3(0, 0.85f, 1.36f), 0.13f, 10); k.Tube(dk, p + q * new Vector3(-0.35f, 1.2f, 0.75f), p + q * new Vector3(0.35f, 1.2f, 0.75f), 0.03f, 5);
        }
        protected readonly List<Rect> built = new List<Rect>(); protected bool Built(float x, float z) { foreach (var r in built) if (x > r.xMin - 5 && x < r.xMax + 5 && z > r.yMin - 5 && z < r.yMax + 5) return true; return false; }
        /// A solid building that stands at a height of its own, with windows on the sides you ask for and a roof to walk on.
        protected Rooftops.Deck Mass(float x0, float z0, float x1, float z1, float Y, float H, Material wall, Material trim, int floors, int sides, float step = 4.6f, bool pointed = false, bool rail = true, Material foot = null)
        {
            var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, wall, x0, x1, Y, Y + H, z0, z1); if (foot != null) B(k, foot, x0 - 0.15f, x1 + 0.15f, Y - 5, Y + 0.6f, z0 - 0.15f, z1 + 0.15f); if (foot != null || P(0, Y, 0).y - G((x0 + x1) / 2, (z0 + z1) / 2).y < 3) Solid(x0, z0, x1, z1); built.Add(Rect.MinMaxRect(x0, z0, x1, z1)); foreach (var (bit, x, z, yaw, len) in new[] { (1, x0, z0, 0f, x1 - x0), (2, x1, z1, 180f, x1 - x0), (4, x0, z1, 90f, z1 - z0), (8, x1, z0, -90f, z1 - z0) }) { var s = new Site(L, P(x, Y, z), yaw); if (rail) Town.EuroBalusters(k, trim, s.W(0, H, 0.3f), s.W(len, H, 0.3f), 0.95f); if ((sides & bit) != 0) Rows(k, s, 0, len, H, wall, trim, floors, step, pointed); else s.Box(k, trim, 0, len, H - 1, H - 0.4f, -0.3f, 0); } return High(x0, z0, x1, z1, Y + H, 0.9f);
        }
        /// A bridge deck that runs north and south, with its rails, its road and its place on the map.
        protected void DeckNS(string name, float x, float z0, float z1, float half)
        {
            Crossings().Add(Rect.MinMaxRect(x - half, z0, x + half, z1)); var w = L.R(x - half, z0, x + half, z1); L.Dry.Add(w); L.Roads.Add(w); L.Map.Add((w, Shapes.Hex("#D8604A"), 3)); bridgeWay = Road(name, Town.WayStreet, 8, true, x, z0 - 7, x, z1 + 7);
        }
        /// Little houses holding on to a slope wherever a road isn't, the lower ones up to their windows in the hill.
        protected IEnumerator Hillside(float x0, float z0, float x1, float z1, string look, int seed, float each = 15)
        {
            int n = 0, made = 0; for (float x = x0; x < x1; x += each) for (float z = z0; z < z1; z += each) { n++; float cx = x + (n * 7 % 5 - 2) * 0.6f, cz = z + (n * 11 % 5 - 2) * 0.6f; if (NearWay(cx, cz, 11.6f) || OnPad(cx, cz, 9) || Built(cx, cz)) continue; float a = Height(cx - 6, cz - 6), b = Height(cx + 6, cz - 6), c = Height(cx - 6, cz + 6), d = Height(cx + 6, cz + 6), lo = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)), hi = Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)); if (hi - lo > 6.4f) continue; float w = 5.4f + n % 3 * 0.5f, dd = 5.2f + n % 4 * 0.5f; House(cx - w, cz - dd, cx + w, cz + dd, look, 2 + (n * 5 + seed) % 5 / 2, seed + n, 15, -1, false); built.Add(Rect.MinMaxRect(cx - w, cz - dd, cx + w, cz + dd)); if (++made % 5 == 0) yield return null; }
        }
        /// Trees scattered in a ring, as Grove does, but never in a house, on a path or on a hilltop square.
        protected void Woods(float x, float z, float from, float to, int n, int seed, System.Func<float, float, bool> open, params Town.EuroPlant[] kinds)
        {
            var r = new System.Random(seed); for (int i = 0; i < n; i++) { float a = (float)r.NextDouble() * Mathf.PI * 2, d = Mathf.Lerp(from, to, Mathf.Sqrt((float)r.NextDouble())), tx = x + Mathf.Cos(a) * d, tz = z + Mathf.Sin(a) * d; var g = Ground; if (tx < g.xMin + 6 || tx > g.xMax - 6 || tz < g.yMin + 6 || tz > g.yMax - 6 || City.Contains(new Vector2(tx, tz)) || IsWet(Rect.MinMaxRect(tx - 3, tz - 3, tx + 3, tz + 3)) || NearWay(tx, tz, 7) || open != null && !open(tx, tz)) continue; bool house = false; foreach (var b in built) if (tx > b.xMin - 3.5f && tx < b.xMax + 3.5f && tz > b.yMin - 3.5f && tz < b.yMax + 3.5f) { house = true; break; } if (!house) Trees(kinds[i % kinds.Length], 8 + i % 4, tx, tz); }
        }
        /// A temple: three steps, a ring of columns, beams with their stripes, gables, and as much of it left as `stands` says (side 0 front, 1 back, 2 left, 3 right).
        protected void Temple(Site s, float W, float D, float H, float r, int nf, int ns, float step, Material m, bool roofed, bool leafy, System.Func<int, int, bool> stands = null, Material tiles = null, Material stripes = null)
        {
            Kit At1(float u, float v) { var c = s.W(u, 0, v) - P(0, 0, 0); return K(c.x, c.z); } bool Up2(int side, int i) => stands == null || stands(side, i); float e2 = r * 1.5f;
            for (int i = 0; i < 3; i++) { float o = (2 - i) * step * 0.9f; for (float v = -o; v < D + o - 0.01f; v += 24) s.Box(At1(0, v + 12), m, -W - o, W + o, 0, step * (i + 1) / 3, v, Mathf.Min(D + o, v + 24)); }
            { var d = new Abroad.Deck { Name = "Temple steps", Half = W + 0.2f, Fill = true }; float o = step * 2.4f; d.P.Add(s.W(0, 0, -o)); d.P.Add(s.W(0, step, 0)); d.P.Add(s.W(0, step, D)); d.P.Add(s.W(0, 0, D + o)); L.Decks.Add(d.Close()); }
            void Col(float u, float v) { Town.EuroColumn(At1(u, v), m, s.W(u, step, v), r, H, leafy, 12); var c = s.W(u, 0, v) - P(0, 0, 0); SolidPoly(c.x, c.z, r * 1.1f, 8, 0); }
            float gu = (W - e2) * 2 / (nf - 1), gv = (D - e2 * 2) / (ns - 1), y = step + H, a = H * 0.13f;
            for (int side = 0; side < 2; side++) for (int i = 0; i < nf; i++) if (Up2(side, i)) Col(-W + e2 + i * gu, side == 0 ? e2 : D - e2); for (int side = 2; side < 4; side++) for (int i = 1; i < ns - 1; i++) if (Up2(side, i)) Col(side == 2 ? -W + e2 : W - e2, e2 + i * gv);
            // Beams only where there are two columns to carry them.
            void Beam(float u0, float u1, float v0, float v1, bool along) { var k = At1((u0 + u1) / 2, (v0 + v1) / 2); s.Box(k, m, u0, u1, y, y + a, v0, v1); s.Box(k, m, u0 + 0.05f, u1 - 0.05f, y + a, y + a * 1.9f, v0 + 0.05f, v1 - 0.05f); s.Box(k, m, u0 - (along ? a * 0.4f : 0), u1 + (along ? a * 0.4f : 0), y + a * 1.9f, y + a * 2.3f, v0 - (along ? 0 : a * 0.4f), v1 + (along ? 0 : a * 0.4f)); float len = along ? v1 - v0 : u1 - u0; int n = Mathf.Max(1, Mathf.RoundToInt(len / (a * 1.7f))); for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; if (along) { float v = Mathf.Lerp(v0, v1, t); s.Box(k, (stripes ?? m), u0 - 0.03f, u1 + 0.03f, y + a, y + a * 1.85f, v - a * 0.28f, v + a * 0.28f); } else { float u = Mathf.Lerp(u0, u1, t); s.Box(k, (stripes ?? m), u - a * 0.28f, u + a * 0.28f, y + a, y + a * 1.85f, v0 - 0.03f, v1 + 0.03f); } } }
            for (int side = 0; side < 2; side++) for (int i = 0; i < nf - 1; i++) if (Up2(side, i) && Up2(side, i + 1)) { float u = -W + e2 + i * gu, v = side == 0 ? e2 : D - e2; Beam(u - (i == 0 ? r : 0), u + gu + (i == nf - 2 ? r : 0), v - r, v + r, false); }
            for (int side = 2; side < 4; side++) for (int i = 0; i < ns - 1; i++) { bool A(int j) => j == 0 ? Up2(0, side == 2 ? 0 : nf - 1) : j == ns - 1 ? Up2(1, side == 2 ? 0 : nf - 1) : Up2(side, j); if (A(i) && A(i + 1)) { float v = e2 + i * gv, u = side == 2 ? -W + e2 : W - e2; Beam(u - r, u + r, v, v + gv, true); } }
            if (!roofed) return; float top = y + a * 2.3f, rise = W * 0.27f; Town.EuroPediment(At1(0, 0), m, m, s.W(-W, top, 0), s.W(W, top, 0), rise, 1.2f); Town.EuroPediment(At1(0, D), m, m, s.W(W, top, D), s.W(-W, top, D), rise, 1.2f); At1(0, D / 2).Gable(tiles ?? tileR, m, s.W(0, top, D / 2), D - 1, W * 2, rise, s.Yaw + 90, 0.3f);
        }
        /// A stone stair up the outside of a hill, with landings where it turns: half its width, then x, height, z for every corner. Both ends stand on the ground.
        protected void Stairway(Material m, float half, params float[] xyz)
        {
            var way = new List<Vector3>(); for (int i = 0; i + 2 < xyz.Length; i += 3) way.Add(P(xyz[i], xyz[i + 1], xyz[i + 2])); var zero = P(0, 0, 0); for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector3 a = way[i], b = way[i + 1], f = b - a; float up = f.y; f.y = 0; float len = f.magnitude; f /= len; var o = new Vector3(f.z, 0, -f.x) * half; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(up) / 0.21f)); for (int j = 0; j < n; j++) { var c = a + f * (len * (j + 0.5f) / n); var k = K(c.x - zero.x, c.z - zero.z); k.Box(m, new Vector3(c.x, a.y + up * (j + 1) / n - 0.5f, c.z), new Vector3(half * 2, 1, len / n + 0.02f), yaw, 0.5f, true, true); }
                for (int j = 0; j < 6; j++) { Vector3 p = Vector3.Lerp(a, b, j / 6f), q = Vector3.Lerp(a, b, (j + 1) / 6f), c = (p + q) / 2; var k = K(c.x - zero.x, c.z - zero.z); foreach (int e in new[] { -1, 1 }) { foreach (float h in new[] { 0.55f, 1.05f }) k.Tube(iron, p + o * e + Vector3.up * h, q + o * e + Vector3.up * h, 0.03f, 5, false); for (int g = 0; g < 3; g++) { var t = Vector3.Lerp(p, q, g / 3f) + o * e; k.Tube(iron, t, t + Vector3.up * 1.05f, 0.022f, 4); } } float gy = Height(p.x - zero.x, p.z - zero.z); if (p.y - gy > 2) k.Box(m, new Vector3(p.x, (p.y + gy) / 2 - 1, p.z), new Vector3(half * 1.5f, p.y - gy, 0.7f), yaw, 0.5f, true, true); }
                if (i > 0) { var k = K(a.x - zero.x, a.z - zero.z); k.Box(m, a - Vector3.up * 0.18f, new Vector3(half * 2.5f, 0.36f, half * 2.5f), 0, 0.5f, true, true); }
            }
            var mid = way[way.Count / 2]; Rooftops.Flights(way, null, null, L.Tile(mid).gameObject);
        }
        /// A beach on a coast that looks west, from the quay down into the water, with a rope between posts where the waves start and rocks at both ends.
        protected void Strand(float z0, float z1, float coast, float low, string name)
        {
            { var d = new Abroad.Deck { Name = name, Beach = true, Fill = true, Half = (z1 - z0) / 2 }; d.P.Add(P(coast + 1, 0, (z0 + z1) / 2)); d.P.Add(P(coast - 14, low + 0.1f, (z0 + z1) / 2)); L.Decks.Add(d.Close()); }
            for (float z = z0; z < z1 - 0.1f; z += 17) { float e = Mathf.Min(z1, z + 17); var k = K(coast - 7, z + 8); k.Face(sand, P(coast, 0, z), P(coast - 9, low * 0.6f, z), P(coast - 9, low * 0.6f, e), P(coast, 0, e), Vector2.one * 0.2f); k.Face(wet, P(coast - 9, low * 0.6f, z), P(coast - 24, low - 1, z), P(coast - 24, low - 1, e), P(coast - 9, low * 0.6f, e), Vector2.one * 0.2f); }
            for (float z = z0; z < z1 - 0.1f; z += 4) { float e = Mathf.Min(z1, z + 4), y = low + 0.05f, x = coast - 13; var k = K(x, z + 2); k.Cyl(white, P(x, y - 0.6f, z), 0.07f, 2, 6); k.Cyl(M("#C8322E"), P(x, y + 1.1f, z), 0.075f, 0.16f, 6); foreach (float h in new[] { 0.5f, 1.25f }) { k.Tube(cream, P(x, y + h, z), P(x, y + h - 0.07f, (z + e) / 2), 0.03f, 4, false); k.Tube(cream, P(x, y + h - 0.07f, (z + e) / 2), P(x, y + h, e), 0.03f, 4, false); } Solid(x - 0.15f, z, x + 0.15f, e); }
            foreach (float z in new[] { z0 - 1, z1 + 1 }) { for (int i = 0; i < 26; i++) { float x = coast - i * 0.6f; K(coast - 7, z).Dome(slate, P(x, Mathf.Lerp(-0.4f, low - 0.5f, i / 25f), z + (z < z0 ? 0.45f : -0.45f) + Mathf.Sin(i * 2.1f) * 0.3f), 1.7f + i % 3 * 0.25f, 2.7f + i % 4 * 0.4f, 9, 4); } Solid(coast - 16, z - 1.2f, coast + 0.6f, z + 1.2f); }
        }
        /// Paper flags and paper balloons with a candle in them, on a string from one side of a square to the other.
        protected void Garlands(float x0, float z0, float x1, float z1, float y, int seed)
        {
            string[] hue = { "#F2C230", "#2E9AA0", "#C8322E", "#4AA06A", "#E0508A", "#F4F1E8" }; float len = new Vector2(x1 - x0, z1 - z0).magnitude; int n = Mathf.RoundToInt(len / 1.6f); var dir = new Vector3(x1 - x0, 0, z1 - z0).normalized; for (int j = 0; j < n; j++) { float t = j / (float)n, t1 = (j + 1f) / n; Vector3 V(float q) => P(Mathf.Lerp(x0, x1, q), y - Mathf.Sin(q * Mathf.PI) * len * 0.028f, Mathf.Lerp(z0, z1, q)); var o = V(t); var k = K(o.x - P(0, 0, 0).x, o.z - P(0, 0, 0).z); k.Tube(iron, o, V(t1), 0.012f, 3, false); var m = M(hue[(j + seed) % 6], 0.05f); if (j % 4 == 2) { k.Dome(warm, o + Vector3.down * 0.4f, 0.12f, 0.16f, 6, 3); k.Cyl(m, o + Vector3.down * 0.72f, 0.2f, 0.5f, 8, false, 0.5f, 0.32f); } else { k.Face(m, o - dir * 0.3f + Vector3.down * 0.05f, o + Vector3.down * 0.75f, o + Vector3.down * 0.75f, o + dir * 0.3f + Vector3.down * 0.05f, Vector2.one); k.Face(m, o + dir * 0.3f + Vector3.down * 0.05f, o + Vector3.down * 0.75f, o + Vector3.down * 0.75f, o - dir * 0.3f + Vector3.down * 0.05f, Vector2.one); } }
        }
        protected void s_Slit(Kit k, Site q, float y) { q.Box(k, dark, -0.16f, 0.16f, y, y + 1.6f, -0.03f, 0.02f); q.Box(k, dark, -0.5f, 0.5f, y + 0.7f, y + 0.95f, -0.03f, 0.02f); }
    }
}
