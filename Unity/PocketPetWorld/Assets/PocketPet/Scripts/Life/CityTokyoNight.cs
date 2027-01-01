using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Tokyo after dark: the walls of light, the dog who leans out of his screen over the crossing, and the houses behind the
    /// red gate you walk into: karaoke, the arcade, the club, the robot show, the little bars. What moves is in LifeTokyoNight.cs.
    public partial class Tokyo
    {
        static readonly string[] Ink = { "#FF2E88", "#19D8FF", "#8A4DFF", "#FFD21F", "#2BFF9A", "#FF6A1A", "#FF2A3A", "#FFE9CF" };
        protected static Material Lit(int n) => Shapes.Glow(Shapes.Hex(Ink[((n % 8) + 8) % 8]));

        /// The light walls: eight endless strips on one sheet (Tools/signs/led.py). Their pictures run because the sheet slides.
        static Material led, ticker; public static Material Led => led != null ? led : led = Strip("Neon led"); public static Material Ticker => ticker != null ? ticker : ticker = Strip("Neon ticker");
        static Material Strip(string name) { var t = Resources.Load<Texture2D>("PocketPet/Tex/led"); if (t != null) t.wrapMode = TextureWrapMode.Repeat; var m = new Material(Shapes.Glow(Color.white)) { name = name, mainTexture = t }; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t); return m; }
        enum Strips { Welcome, Night, Beat, Wave, Pixel, Fish, Arrow, Fuji }

        /// Light on the ground (Pool) and in the air (Halo). Only there after dark.
        static readonly Dictionary<int, Material> pools = new Dictionary<int, Material>(), halos = new Dictionary<int, Material>(); static Shader haloShader;
        static Material Spill(int n) { n = ((n % 8) + 8) % 8; if (pools.TryGetValue(n, out var m) && m != null) return m; var t = Resources.Load<Material>("PocketPet/Pool"); if (t == null) return pools[n] = Lit(n); m = new Material(t) { name = "Neon pool" }; Shapes.SetColor(m, Shapes.Hex(Ink[n])); m.SetFloat("_Strength", 2.6f); return pools[n] = m; }
        public static Material Halo(string hex, float strong, bool ghost) { if (haloShader == null) haloShader = Resources.Load<Shader>("PocketPet/Halo"); if (haloShader == null) return Shapes.Glow(Shapes.Hex(hex)); var m = new Material(haloShader) { name = ghost ? "Neon ghost" : "Neon halo" }; m.SetColor("_BaseColor", Shapes.Hex(hex)); m.SetFloat("_Strength", strong); m.SetFloat("_Flat", ghost ? 1 : 0); return m; }
        static Material Shine(int n) { n = ((n % 8) + 8) % 8; return halos.TryGetValue(n, out var m) && m != null ? m : halos[n] = Halo(Ink[n], 0.34f, false); }

        readonly Dictionary<Vector2Int, Kit> dusk = new Dictionary<Vector2Int, Kit>(); public static readonly List<Renderer> NightOnly = new List<Renderer>();
        Kit N(Vector3 at) { var key = new Vector2Int(Mathf.FloorToInt(at.x / 90), Mathf.FloorToInt(at.z / 90)); if (!dusk.TryGetValue(key, out var k)) dusk[key] = k = new Kit(); return k; }
        readonly List<Vector3> spilled = new List<Vector3>();
        void Dusk() { NightOnly.Clear(); foreach (var k in dusk.Values) foreach (var r in k.Build(L.Root, "Night light", false, true).GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; NightOnly.Add(r); } dusk.Clear(); }

        /// Colored light on the walk in front of a wall, and the shine round a sign on it.
        void Glowing(Site s, float u, float y, float wide, float high, int ink, bool air = true)
        {
            var c = s.W(u, 0, -3); var k = N(c); float w = wide * 0.5f + 1.6f; Vector3 A(float a, float b) { var p = s.W(u + a * w, 0, b); p.y = s.O.y - 0 + 0.05f; return p; }
            // One pool to a spot: light falling on light turns a narrow lane white.
            var mid = A(0, -4); bool taken = false; foreach (var q in spilled) taken |= (q - mid).sqrMagnitude < 5.5f * 5.5f; if (!taken) { spilled.Add(mid); k.Quad(Spill(ink), A(-1, -8.5f), A(-1, 0.6f), A(1, 0.6f), A(1, -8.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            if (!air) return; float h = high * 0.85f + 1; w = wide * 0.85f + 1; k.Quad(Shine(ink), s.W(u - w, y - h, -0.55f), s.W(u - w, y + h, -0.55f), s.W(u + w, y + h, -0.55f), s.W(u + w, y - h, -0.55f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
        }

        /// A piece of a strip on a wall, its picture running along u, or upward.
        void Run(Kit k, Site s, float u0, float u1, float y0, float y1, float v, Strips row, float from = 0, bool up = false)
        {
            float a = 1 - ((int)row + 1) / 8f + 0.004f, b = a + 0.117f, len = up ? (y1 - y0) / (8 * (u1 - u0)) : (u1 - u0) / (8 * (y1 - y0)); var m = row <= Strips.Night || row == Strips.Arrow ? Ticker : Led;
            if (up) k.Quad(m, s.W(u0, y0, v), s.W(u0, y1, v), s.W(u1, y1, v), s.W(u1, y0, v), new Vector2(from, a), new Vector2(from + len, a), new Vector2(from + len, b), new Vector2(from, b));
            else k.Quad(m, s.W(u0, y0, v), s.W(u0, y1, v), s.W(u1, y1, v), s.W(u1, y0, v), new Vector2(from, a), new Vector2(from, b), new Vector2(from + len, b), new Vector2(from + len, a));
        }
        /// The same with a dark frame round it.
        void Wall(Kit k, Site s, float u0, float u1, float y0, float y1, Strips row, float from = 0, bool up = false, int ink = -1) { s.Box(k, tar, u0 - 0.2f, u1 + 0.2f, y0 - 0.2f, y1 + 0.2f, -0.4f, 0); Run(k, s, u0, u1, y0, y1, -0.46f, row, from, up); if (ink >= 0) Glowing(s, (u0 + u1) / 2, (y0 + y1) / 2, u1 - u0, y1 - y0, ink); }

        // ---------- Fronts of light ----------

        /// A run of house fronts after the sign makers have been: tubes, light walls, signs on every floor, rings, waves.
        void Bright(float x, float z, float yaw, float len, float y0, float y1, int seed)
        {
            var s = At(x, z, yaw); int n = seed; for (float u = 0.8f; u < len - 5; n += 7)
            {
                int kind = Mathf.Abs(n * 31 + n / 3) % 8; float w = Mathf.Min(len - u - 0.8f, 6.4f + n % 4 * 1.7f); if (w < 5) break; var c = s.W(u + w / 2, 0, 0); var k = K(c.x - L.Origin.x, c.z - L.Origin.y); int a = n % 8, b = (n / 2 + 3) % 8; if (a == b) b = (b + 1) % 8; float top = y1 - n % 3 * 1.7f, m = u + w / 2;
                switch (kind)
                {
                    case 0: { int t = Mathf.RoundToInt(w / 0.85f); for (int i = 0; i <= t; i++) { float q = u + i * w / t, lo = y0 + i * 5 % 3 * 1.1f; s.Box(k, Lit(i % 3 == 0 ? a : b), q - 0.05f, q + 0.05f, lo, top - i * 7 % 4 * 0.9f, -0.34f, -0.24f); } Glowing(s, m, (y0 + top) / 2, w, top - y0, a); break; }
                    case 1: { float h = Mathf.Min(w * 0.72f, top - y0 - 1); Wall(k, s, u + 0.3f, u + w - 0.3f, top - h, top, (Strips)(2 + n % 6 == 6 ? 7 : 2 + n % 4), n * 0.13f, false, new[] { 4, 0, 1, 1 }[n % 4]); for (float y = y0 + 0.4f; y < top - h - 1.9f; y += 1.9f) Board(k, s.In(m, y, -0.3f), n + (int)(y * 3), Mathf.Min(w - 1, 6), 1.5f); break; }
                    case 2: for (float y = y0 + 0.5f; y < top - 1.6f; y += 1.72f) { float wide = Mathf.Min(w - 0.8f, 5.9f); s.Box(k, tar, m - wide / 2 - 0.1f, m + wide / 2 + 0.1f, y - 0.1f, y + 1.55f, -0.34f, 0); Board(k, s.In(m, y, -0.38f), n + (int)(y * 5), wide, 1.45f); } Glowing(s, m, y0 + 3, w, 6, a); break;
                    case 3: for (float y = y0 + 0.9f; y < top; y += 1.7f) { float i = (y - y0) / 1.7f % 4 * 0.35f; s.Box(k, Lit(y * 10 % 3 < 1 ? b : a), u + i, u + w - i, y - 0.06f, y + 0.06f, -0.32f, -0.2f); } foreach (float q in new[] { u, u + w }) s.Box(k, Lit(a), q - 0.06f, q + 0.06f, y0, top, -0.32f, -0.2f); Glowing(s, m, (y0 + top) / 2, w, top - y0, a); break;
                    case 4: { var mid = s.In(m, top - 3.2f, -0.35f); for (int r = 0; r < 3; r++) for (int i = 0; i < 20; i++) { float g = i * Mathf.PI / 10, h = g + Mathf.PI / 10, rad = 2.6f - r * 0.35f; k.Tube(Lit(r == 1 ? b : a), mid.W(Mathf.Cos(g) * rad, Mathf.Sin(g) * rad, 0), mid.W(Mathf.Cos(h) * rad, Mathf.Sin(h) * rad, 0), 0.055f, 4, false); } Letters(mid.W(0, 0, -0.1f), s.Yaw + 180, new[] { "酒", "夢", "光", "星", "鬼", "龍", "恋" }[n % 7], Ink[b], 2.8f, 2.8f); for (float y = y0 + 0.5f; y < top - 7.5f; y += 1.72f) { s.Box(k, tar, m - 2.7f, m + 2.7f, y - 0.1f, y + 1.45f, -0.34f, 0); Board(k, s.In(m, y, -0.38f), n + (int)(y * 5), 5.2f, 1.35f); } Glowing(s, m, top - 3.2f, 6, 6, a); break; }
                    case 5: for (float y = y0 + 1.6f; y < top; y += 1.15f) { var q = Lit((int)((y - y0) / 1.15f) % 3 == 0 ? b : a); foreach (int e in new[] { -1, 1 }) k.Tube(q, s.W(m, y - 1.3f, -0.34f), s.W(m + e * w * 0.42f, y, -0.3f), 0.06f, 4, false); } Glowing(s, m, (y0 + top) / 2, w, top - y0, b); break;
                    case 6: for (int j = 0; j < 6; j++) for (int i = 0; i < 12; i++) { float F(int q) => y0 + 1.6f + j * (top - y0 - 3) / 5 + Mathf.Sin(q * 0.72f + j * 0.8f) * 0.75f; k.Tube(Lit(j % 2 == 0 ? a : b), s.W(u + i * w / 12, F(i), -0.32f), s.W(u + (i + 1) * w / 12, F(i + 1), -0.32f), 0.055f, 4, false); } Glowing(s, m, (y0 + top) / 2, w, top - y0, b); break;
                    default: { float h = top - y0; foreach (int e in new[] { -1, 1 }) Wall(k, s, m + e * (w / 2 - 0.8f) - 0.55f, m + e * (w / 2 - 0.8f) + 0.55f, y0 + 0.3f, top, n % 2 == 0 ? Strips.Wave : Strips.Beat, e * 0.2f + n * 0.1f, true); for (float y = y0 + 0.8f; y < top - 3; y += 3.4f) { s.Box(k, tar, m - w / 2 + 1.9f, m + w / 2 - 1.9f, y, y + 1.1f, -0.3f, 0); Board(k, s.In(m, y + 0.05f, -0.35f), n + (int)(y * 3), w - 4, (w - 4) / 4); } Glowing(s, m, y0 + h / 2, w, h, a); break; }
                }
                u += w + 0.9f + n % 3 * 0.5f;
            }
        }

        void BrightAll()
        {
            foreach (var (x0, z0, x1, z1, sides) in new[] { (-233f, -26f, -172f, 53.5f, 15), (-126f, -26f, -31f, 53.5f, 14), (-233f, -113f, -168f, -40f, 10), (-233f, 62.5f, -170f, 144f, 15), (-233f, 158f, -140f, 243.5f, 9), (-126f, 158f, -31f, 243.5f, 5), (-126f, 62.5f, -31f, 144f, 10), (235f, -113f, 345.5f, -40f, 11), (354.5f, -113f, 466f, -40f, 7), (235f, -201.5f, 345.5f, -127f, 10), (354.5f, -201.5f, 466f, -127f, 6) })
            {
                float a = x0 + 2.55f, b = z0 + 2.55f, c = x1 - 2.55f, d = z1 - 2.55f; int n = Mathf.Abs((int)(x0 * 5 + z0 * 11));
                if ((sides & 1) != 0) Bright(a, b, 0, c - a, 5.4f, 20.6f, n); if ((sides & 2) != 0) Bright(c, d, 180, c - a, 5.4f, 20.6f, n + 11); if ((sides & 4) != 0) Bright(a, d, 90, d - b, 5.4f, 20.6f, n + 23); if ((sides & 8) != 0) Bright(c, b, -90, d - b, 5.4f, 20.6f, n + 37);
            }
            // The side of the discount palace's block that looks at the crossing road, and the north side of the coffee shop's.
            Bright(-142.6f, -94, -90, 27, 5.4f, 20.6f, 91); Bright(-142.6f, 12, -90, 38, 5.4f, 20.6f, 57); Bright(-160, 50.95f, 180, 17, 5.4f, 20.6f, 73);
            // Big boards on the roofs round the crossing and in the electric town, on their steel legs.
            foreach (var (x, z, yaw, wide, high, at, row, n) in new[] { (-80.7f, -23.2f, 0f, 24f, 8f, 29f, Strips.Fuji, 3), (-188f, -23.2f, 0f, 22f, 7f, 32.4f, Strips.Pixel, 0), (-106f, -88.2f, 180f, 22f, 7f, 29f, Strips.Wave, 0), (-155f, -94.2f, -90f, 1f, 1f, 0f, Strips.Wave, 0), (-178f, -42.8f, 180f, 15f, 5f, 25.6f, Strips.Fish, 1), (290f, -42.8f, 180f, 26f, 8f, 26f, Strips.Pixel, 2), (410f, -42.8f, 180f, 26f, 8f, 26f, Strips.Beat, 4), (290f, -129.8f, 180f, 26f, 8f, 26f, Strips.Arrow, 0), (410f, -129.8f, 180f, 26f, 8f, 26f, Strips.Fish, 1) })
            {
                if (at == 0) continue; var s = At(x, z, yaw); var k = K(x, z + (yaw == 0 ? 3 : -3)); for (float u = -wide / 2; u <= wide / 2 + 0.1f; u += wide / 4) { s.Box(k, steel, u - 0.12f, u + 0.12f, at - 4, at + high, 0.9f, 1.15f); k.Tube(steel, s.W(u, at + high * 0.7f, 1.1f), s.W(u, at - 4, 4.4f), 0.09f, 5, false); } s.Box(k, tar, -wide / 2 - 0.25f, wide / 2 + 0.25f, at - 0.25f, at + high + 0.25f, 0.5f, 0.9f); Run(k, s.In(0, 0, 0.9f), -wide / 2, wide / 2, at, at + high, -0.47f, row, x * 0.01f); foreach (float y in new[] { at - 0.3f, at + high + 0.3f }) s.Box(k, Lit(n), -wide / 2 - 0.3f, wide / 2 + 0.3f, y - 0.06f, y + 0.06f, 0.4f, 0.55f);
            }
            Yatai(); Little(); Dusk();
        }

        // ---------- The corner screen ----------

        /// The corner of the coffee shop's building is one big screen bent round it, and in it lives a dog who leans out over the crossing.
        public static Vector3 DogAt; public const float DogYaw = 132, Box0 = 13, Box1 = 30, BoxW = 11;
        void CoffeeCorner()
        {
            const float x0 = -172, x1 = -142.6f, z0 = -23.4f, z1 = 4, H = 44; var k = K(-157, -10); float xi = x1 - BoxW, zi = z0 + BoxW;
            void Full(Material m, float y0, float y1, float o) { foreach (var (a, b) in new[] { (y0, Mathf.Min(y1, Box0)), (Mathf.Max(y0, Box1), y1) }) if (b - a > 0.01f) B(k, m, x0 - o, x1 + o, a, b, z0 - o, z1 + o); float c = Mathf.Max(y0, Box0), d = Mathf.Min(y1, Box1); if (d - c > 0.01f) { B(k, m, x0 - o, xi, c, d, z0 - o, z1 + o); B(k, m, xi, x1 + o, c, d, zi, z1 + o); } }
            Full(pane, 0, H, 0); for (float y = 5.4f; y < H; y += 4.3f) Full(silver, y, y + 0.9f, 0.15f);
            for (float x = x0; x <= x1 + 0.1f; x += 2.94f) foreach (var (a, b) in x > xi + 0.1f ? new[] { (0f, Box0), (Box1, H) } : new[] { (0f, H) }) B(k, steel, x - 0.07f, x + 0.07f, a, b, z0 - 0.2f, z0);
            for (float z = z0; z <= z1 + 0.1f; z += 3.04f) { B(k, steel, x0 - 0.2f, x0, 0, H, z - 0.07f, z + 0.07f); foreach (var (a, b) in z < zi - 0.1f ? new[] { (0f, Box0), (Box1, H) } : new[] { (0f, H) }) B(k, steel, x1, x1 + 0.2f, a, b, z - 0.07f, z + 0.07f); } Solid(x0, z0, x1, z1);
            // The room behind the glass: sunrise on both walls, a white floor that runs out past the edge, a frame of light.
            var back = At(xi, zi, 0); Run(k, back, 0, BoxW, Box0, Box1, -0.05f, Strips.Fuji, 0.25f - BoxW / (16 * (Box1 - Box0))); var side = At(xi, zi, -90); Run(k, At(xi, z0, -90), 0, BoxW, Box0, Box1, -0.05f, Strips.Wave, 0.1f); var snow = Shapes.Glow(Shapes.Hex("#F6E8EE")); B(k, snow, xi, x1 + 0.9f, Box0 - 0.5f, Box0, z0 - 0.9f, zi); B(k, tar, xi, x1 + 0.5f, Box1, Box1 + 0.5f, z0 - 0.5f, zi);
            foreach (float y in new[] { Box0 - 0.62f, Box1 + 0.55f }) { B(k, Lit(1), xi, x1 + 1, y - 0.1f, y + 0.1f, z0 - 1, z0 - 0.8f); B(k, Lit(1), x1 + 0.8f, x1 + 1, y - 0.1f, y + 0.1f, z0 - 1, zi); } B(k, Lit(0), xi - 0.3f, xi, Box0 - 0.7f, Box1 + 0.6f, z0 - 0.4f, z0 - 0.1f); B(k, Lit(0), x1 + 0.1f, x1 + 0.4f, Box0 - 0.7f, Box1 + 0.6f, zi, zi + 0.3f); DogAt = P(x1 - 5.2f, Box0, z0 + 5.2f);
            var f = At(x0, z0, 0); var e = At(x1, z0, -90); Screen(k, f, 9.1f, 14, 16.4f, 15); Screen(k, e, 19.3f, 14, 14.6f, 15); Glowing(f, 9, 21, 17, 15, 1); Glowing(e, 19, 21, 15, 15, 0); Glowing(e, 5, 20, 12, 15, 7); Glowing(f, 24, 20, 12, 15, 7);
            // The coffee shop and the record shop downstairs, all lit up.
            foreach (var (q, len, n) in new[] { (f, x1 - x0, 10), (e, z1 - z0, 9) }) for (int i = 0; i < n; i++) { float u = (i + 0.5f) * len / n, h = len / n / 2 - 0.2f; if (i == n / 2) { q.Box(k, tar, u - h, u + h, 0.1f, 2.9f, -0.1f, 0); q.Box(k, Lit(7), u - h + 0.1f, u - 0.05f, 0.2f, 2.7f, -0.16f, -0.1f); q.Box(k, Lit(7), u + 0.05f, u + h - 0.1f, 0.2f, 2.7f, -0.16f, -0.1f); continue; } q.Box(k, warm, u - h, u + h, 0.5f, 3.6f, -0.1f, 0); q.Box(k, i % 3 == 0 ? Lit(i) : dark, u - h * 0.6f, u + h * 0.6f, 0.5f, 1.2f + i % 3 * 0.5f, -0.16f, -0.1f); q.Box(k, M(new[] { "#C8452F", "#2F6FA8", "#F0B03C", "#4E7A5E" }[i % 4], 0.3f), u - 0.4f, u + 0.4f, 2.1f, 3.1f, -0.16f, -0.1f); }
            // News running round the house, and columns of light up to the roof.
            foreach (var (q, len) in new[] { (f, x1 - x0), (e, z1 - z0) }) { q.Box(k, tar, 0, len, 9.7f, 11.9f, -0.5f, 0); Run(k, q, 0, len, 9.9f, 11.7f, -0.56f, Strips.Welcome, q.Yaw == 0 ? 0 : (x1 - x0) / (8 * 1.8f)); for (int i = 0; i < 12; i++) { float u = (i + 0.5f) * len / 12; q.Box(k, Lit(i % 3 == 0 ? 0 : i % 3 == 1 ? 2 : 1), u - 0.07f, u + 0.07f, 32, 42.6f - Mathf.Abs(i - 5.5f) * 0.9f, -0.45f, -0.3f); } }
            { var s = f; s.Box(k, warm, 1, 28.4f, 5.6f, 8.8f, -0.12f, 0); for (int i = 0; i < 9; i++) { s.Box(k, dark, 2.2f + i * 3, 2.7f + i * 3, 6, 7.3f, -0.18f, -0.1f); k.Dome(skin, s.W(2.45f + i * 3, 7.3f, -0.16f), 0.2f, 0.4f, 7, 3); } s.Box(k, tar, 0, 29.4f, 4.2f, 5.4f, -1.6f, 0); Letters(s.W(14.7f, 4.8f, -1.65f), 180, "STARLING COFFEE · 本とコーヒー", "#F6EBD2", 20, 0.8f); }
            var top = High(x0, z0, x1, z1, H + 0.05f, 1.1f); B(k, silver, x0, x1, H, H + 0.04f, z0, z1); foreach (var (x, z) in new[] { (-164f, -4f), (-152f, -4f) }) { B(k, steel, x - 3, x + 3, H, H + 2.6f, z - 2, z + 2); Rooftops.Block(top, x + L.Origin.x, z + L.Origin.y, 6, 4); } Ladder(-160, z1, 180, H + 0.05f, top);
        }

        /// A tank of fish bent round the silver drum, and light running under the signs of the other two corners.
        void CornerLights()
        {
            const float x = -111.5f, z = -11.5f, r = 11.95f; var k = K(x, z); const int n = 36; for (int i = 0; i < n; i++) { float a = -i * Mathf.PI * 2 / n, b = -(i + 1) * Mathf.PI * 2 / n; Vector3 A(float t, float y) => P(x + Mathf.Cos(t) * r, y, z + Mathf.Sin(t) * r); float v0 = 1 - 6 / 8f + 0.004f, v1 = v0 + 0.117f, u0 = -i / (float)n, u1 = -(i + 1) / (float)n; k.Quad(Led, A(b, 18), A(b, 27.3f), A(a, 27.3f), A(a, 18), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1), new Vector2(u0, v0)); foreach (float y in new[] { 17.7f, 27.6f }) k.Tube(Lit(1), A(a, y), A(b, y), 0.1f, 4, false); foreach (float y in new[] { 33f, 35f, 37f }) k.Tube(Lit(y == 35 ? 0 : 2), A(a, y), A(b, y), 0.08f, 4, false); }
            for (int i = 0; i < 16; i++) { float a = (i + 0.5f) * Mathf.PI / 8; var q = new Site(L, P(x + Mathf.Cos(a) * 11.28f, 0, z + Mathf.Sin(a) * 11.28f), -a * Mathf.Rad2Deg - 90); q.Box(k, i % 4 == 1 ? Lit(0) : i % 4 == 3 ? Lit(1) : warm, -1.9f, 1.9f, 0.5f, 4.4f, -0.14f, 0); q.Box(k, M(new[] { "#1B1C22", "#F2F0EA", "#D41F6E", "#2A2F4A" }[i % 4], 0.3f), -1.1f, 1.1f, 0.6f, 3.6f, -0.2f, -0.13f); q.Box(k, Lit(i + 2), -0.8f, 0.8f, 2.6f, 2.75f, -0.26f, -0.19f); Run(k, q, -1, 1, 0.9f, 2.4f, -0.26f, (Strips)new[] { 4, 7, 5, 3 }[i % 4], i * 0.125f); }
            Glowing(At(x, z - r, 0), 0, 22, 18, 10, 1); Glowing(At(x - r, z, 90), 0, 22, 18, 10, 1);
            { var s = At(-142.6f, -42.6f, 180); var q = K(-155, -42); s.Box(q, tar, 1.6f, 23.8f, 12, 14, -0.7f, 0); Run(q, s, 1.7f, 23.7f, 12.1f, 13.9f, -0.76f, Strips.Arrow); Glowing(s, 12.7f, 12, 22, 12, 3); var e = At(-142.6f, -66, -90); e.Box(q, tar, 1.4f, 22, 11.6f, 13.4f, -0.7f, 0); Run(q, e, 1.5f, 21.9f, 11.7f, 13.3f, -0.76f, Strips.Arrow); Wall(q, e, 2, 21.4f, 15, 27, Strips.Pixel, 0.1f, false, 2); Glowing(e, 11.7f, 9, 20, 10, 3); }
            { var s = At(-86, -42.6f, 90); var q = K(-87, -54); Wall(q, s, 2, 21.4f, 6.6f, 11.8f, Strips.Beat, 0, false, 4); Glowing(s, 11.7f, 17, 16, 10, 0); }
        }

        // ---------- Behind the red gate ----------

        /// A house with a hall you walk into and floors of light above. Gives back the site of its front, u from its middle, v going in.
        Site Hall(float x0, float x1, string hex, string wallHex, string floorHex, float doorHalf, int ink, out Kit ki, out float W)
        {
            const float Z0 = 65.1f, Z1 = 83, G = 6.4f, H = 27; float m = (x0 + x1) / 2; W = (x1 - x0) / 2; var s = At(m, Z0, 0); var k = K(m, 74); ki = K(m, 74); var skinM = M(hex, 0.45f);
            Shell(k, ki, s, W, Z1 - Z0, G, doorHalf, 3.4f, skinM, M(wallHex, 0.25f), M(floorHex, 0.75f), false, M("#0B0B12", 0.3f)); s.Box(k, skinM, -W, W, G, H, 0, Z1 - Z0);
            foreach (var (q, half) in new[] { (s, W), (s.In(0, 0, Z1 - Z0, 180), W), (s.In(-W, 0, (Z1 - Z0) / 2, 90), (Z1 - Z0) / 2), (s.In(W, 0, (Z1 - Z0) / 2, -90), (Z1 - Z0) / 2) }) for (float y = G + 0.7f; y < H - 1.5f; y += 3.4f) { q.Box(k, pane, -half + 0.4f, half - 0.4f, y, y + 1.9f, -0.06f, 0); for (float u = -half + 0.4f; u <= half - 0.3f; u += 1.9f) q.Box(k, steel, u - 0.04f, u + 0.04f, y, y + 1.9f, -0.12f, 0); q.Box(k, Lit(ink), -half, half, y - 0.34f, y - 0.24f, -0.14f, -0.02f); }
            Sidewall(k, s.In(W, 0, 8.95f, -90), 8.9f, ink + 1); Sidewall(k, s.In(-W, 0, 8.95f, 90), 8.9f, ink + 2);
            // The doorway: a frame of light, a lit mat, a canopy. Posters and light boxes on both sides of it.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float u = e * (doorHalf + 1.3f + i * 2.1f); if (Mathf.Abs(u) > W - 1) continue; s.Box(k, tar, u - 0.85f, u + 0.85f, 0.6f, 3.2f, -0.16f, 0); s.Box(k, Lit(ink + i * 2 + (e > 0 ? 1 : 0)), u - 0.76f, u + 0.76f, 0.7f, 3.1f, -0.22f, -0.15f); s.Box(k, M(new[] { "#1B1C22", "#2A1A3E", "#F4EFE6" }[i], 0.3f), u - 0.62f, u + 0.62f, 0.85f, 2.5f, -0.28f, -0.21f); Run(k, s, u - 0.58f, u + 0.58f, 1.2f, 2.36f, -0.34f, (Strips)new[] { 4, 5, 7, 3 }[(i + ink + (e > 0 ? 1 : 0)) % 4], i * 0.125f + 0.01f); s.Box(k, Lit(ink + i), u - 0.5f, u + 0.5f, 0.92f, 1.06f, -0.33f, -0.27f); }
            foreach (int e in new[] { -1, 1 }) s.Box(k, Lit(ink), e * (doorHalf + 0.12f) - 0.07f, e * (doorHalf + 0.12f) + 0.07f, 0.05f, 3.5f, -0.2f, 0); s.Box(k, Lit(ink), -doorHalf - 0.19f, doorHalf + 0.19f, 3.42f, 3.56f, -0.2f, 0); s.Box(k, tar, -doorHalf - 1, doorHalf + 1, 3.7f, 3.95f, -1.6f, 0); for (int i = 0; i < 8; i++) k.Dome(warm, s.W(-doorHalf - 0.7f + i * (doorHalf * 2 + 1.4f) / 7, 3.62f, -1.4f), 0.07f, 0.1f, 6, 2); Glowing(s, 0, 5, 8, 8, ink);
            return s;
        }
        void Lamp(Vector3 at, string hex, float range, float power) => RoomLights.Add((at, hex, range, power)); public static readonly List<(Vector3 at, string hex, float range, float power)> RoomLights = new List<(Vector3, string, float, float)>();
        /// Somebody who is only there while you're near: what they do comes from LifeTokyoNight.cs. kind: dance, sip, chat, sing, play, serve, drum, stand, watch.
        public static readonly List<(Vector3 at, float yaw, string kind, bool sit)> Cast = new List<(Vector3, float, string, bool)>();
        void Act(Site s, float u, float v, float turn, string kind, bool sit = false, float y = 0.06f) => Cast.Add((s.W(u, sit ? y + 0.41f : y, v), s.Yaw + turn, kind, sit));
        /// A fitting drawn into the room, facing `turn` from the front of the house, and solid.
        void Fitted(Kit k, Site s, string what, float u, float v, float turn, float w, float h, float d, int seed = 0, bool block = true, float y = 0.05f) { Town.Fit.Into(k, what, s.W(u, y, v), s.Yaw + turn, new Vector3(w, h, d), seed); if (!block) return; bool q = Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad)) > 0.7f; float a = (q ? d : w) / 2, b = (q ? w : d) / 2; s.Solid(u - a, u + a, v - b, v + b); }

        void Kabukicho()
        {
            RoomLights.Clear(); Cast.Clear(); Karaoke(); Arcade(); Club(); Robots();
            // One roof over each pair, a ladder up the back of it, and the light walls on the fronts.
            foreach (var (x0, x1, lx) in new[] { (-123.4f, -81.4f, -84.5f), (-74.6f, -33.6f, -71.5f) }) { var k = K((x0 + x1) / 2, 74); var top = High(x0, 65.1f, x1, 83, 27.05f, 1); foreach (float z in new[] { 65.2f, 82.9f }) B(k, tar, x0, x1, 27, 28, z - 0.12f, z + 0.12f); foreach (float x in new[] { x0 + 0.1f, x1 - 0.1f }) B(k, tar, x - 0.12f, x + 0.12f, 27, 28, 65.1f, 83); foreach (float x in new[] { x0 + 8, x1 - 9 }) { B(k, steel, x - 1.5f, x + 1.5f, 27, 28.8f, 72, 75); Rooftops.Block(top, x + L.Origin.x, 73.5f + L.Origin.y, 3, 3); k.Cyl(tar, P(x, 28.8f, 73.5f), 1.1f, 0.15f, 18); } Ladder(lx, 83, 180, 27.05f, top); }
        }

        /// A bare side wall gets what such walls have here: posters, light boxes, pipes, meters, a run of tubes.
        void Sidewall(Kit k, Site s, float half, int seed) { for (int i = 0; i * 1.9f < half * 2 - 1.6f; i++) { float u = -half + 1.2f + i * 1.9f; int n = i * 7 + seed; if (n % 5 == 0) { s.Box(k, tar, u - 0.55f, u + 0.55f, 0.7f, 2.3f, -0.16f, 0); s.Box(k, Lit(n), u - 0.48f, u + 0.48f, 0.78f, 2.22f, -0.22f, -0.15f); Letters(s.W(u, 1.5f, -0.27f), s.Yaw + 180, new[] { "歌", "遊", "踊", "飲" }[n % 4], "#15131E", 0.9f, 0.9f); } else if (n % 5 == 1) { for (int j = 0; j < 4; j++) s.Box(k, M(new[] { "#E8D9B8", "#C8452F", "#2F6FA8", "#F0B03C", "#FF8AC0" }[(n + j) % 5], 0.2f), u - 0.62f + j % 2 * 0.64f, u - 0.04f + j % 2 * 0.64f, 0.8f + j / 2 * 0.85f, 1.58f + j / 2 * 0.85f, -0.05f, 0); } else if (n % 5 == 2) { k.Tube(steel, s.W(u, 0, -0.12f), s.W(u, 6.2f, -0.12f), 0.06f, 6, false); s.Box(k, silver, u + 0.2f, u + 0.75f, 1.1f, 1.8f, -0.25f, 0); } else if (n % 5 == 3) { s.Box(k, tar, u - 0.9f, u + 0.9f, 2.7f, 3.3f, -0.2f, 0); Board(k, s.In(u, 2.75f, -0.26f), n, 1.7f, 0.46f); } else Small(k, s.In(u, 1.9f, -0.35f), n); } s.Box(k, Lit(seed), -half + 0.3f, half - 0.3f, 4.1f, 4.2f, -0.16f, -0.04f); s.Box(k, Lit(seed + 1), -half + 0.3f, half - 0.3f, 4.5f, 4.6f, -0.16f, -0.04f); Glowing(s, seed % 2 == 0 ? -half / 2 : half / 2, 2, half, 2, seed, false); }

        void Karaoke()
        {
            var s = Hall(-123.4f, -102, "#1A1030", "#5A2E6E", "#2A1A36", 1.6f, 0, out var ki, out float W); var k = ki; var soft = M("#B8327A", 0.3f); var wall = M("#3E2160", 0.3f); Town.Fit.Look = new Town.Decor { Wood = "#3A2448", Front = "#5A2E6E", Accent = "#FF3FA0", Top = "#1A1224", Seat = "#B8327A", Leg = "#2A2F35" };
            // Outside: a microphone two floors high.
            { var c = s.In(-6.4f, 12, -0.5f); k.Tube(Lit(7), c.W(0, 0, 0), c.W(0, 6, 0), 0.5f, 10, true, 0.85f); k.Dome(Lit(0), c.W(0, 6.2f, 0), 1.7f, 1.9f, 14, 5); for (int i = 0; i < 5; i++) for (int j = 0; j < 12; j++) { float a = j * Mathf.PI / 6, b = a + Mathf.PI / 6, r = 2.4f + i * 0.5f; if (Mathf.Sin(a) < -0.3f) continue; k.Tube(Lit(i % 2 == 0 ? 0 : 2), c.W(Mathf.Cos(a) * r, 7 + Mathf.Sin(a) * r, 0), c.W(Mathf.Cos(b) * r, 7 + Mathf.Sin(b) * r, 0), 0.06f, 4, false); } s.Box(k, tar, -2, 9.6f, 15.4f, 19.6f, -0.6f, 0); Letters(s.W(3.8f, 18.1f, -0.65f), 180, "カラオケ", "#FF4FB0", 10.5f, 2.2f); Letters(s.W(3.8f, 16.2f, -0.65f), 180, "ROYAL 24H", "#4CF0FF", 9, 1.2f); Wall(k, s, -2, 9.6f, 8.4f, 14.4f, Strips.Wave, 0, false, 2); Glowing(s, 3.8f, 17, 11, 6, 0); }
            // The lobby: a desk, a drinks wall, a sofa to wait on.
            s.Box(k, wall, -W + 1.2f, -W + 5.4f, 0.05f, 1.1f, 3.2f, 3.9f); s.Box(k, M("#F0E6F6", 0.7f), -W + 1.1f, -W + 5.5f, 1.1f, 1.16f, 3.1f, 4); s.Box(k, Lit(0), -W + 1.2f, -W + 5.4f, 0.16f, 0.24f, 3.16f, 3.2f); s.Solid(-W + 1.2f, -W + 5.4f, 3.2f, 3.9f); Act(s, -W + 3.2f, 4.7f, 180, "serve"); Fitted(k, s, "computerScreen", -W + 2, 3.5f, 0, 0.45f, 0.38f, 0.16f, 1, false, 1.16f); Board(k, s.In(-W + 0.75f, 3.1f, 3, 90), 1, 4, 1); Fitted(k, s, "loungeSofaLong", W - 1.3f, 2.9f, 90, 2.6f, 0.8f, 0.95f, 2); Fitted(k, s, "tableCoffee", W - 2.9f, 2.9f, 90, 1, 0.42f, 0.6f, 1); Act(s, W - 1.4f, 2.4f, -90, "chat", true); for (int i = 0; i < 3; i++) { var l = s.W(-3 + i * 3, 5, 2.6f); k.Tube(iron, l, l + Vector3.up * 1.3f, 0.02f, 4, false); k.Dome(Lit(i == 1 ? 1 : 0), l, 0.3f, 0.42f, 12, 4); }
            Lamp(s.W(0, 4.4f, 3), "#FFB0D8", 11, 3.2f); Lamp(s.W(0, 2.7f, 8.4f), "#9A6BFF", 9, 2.4f); Lamp(s.W(0, 2.7f, 14), "#4CD8FF", 9, 2.4f);
            // Six rooms along a hallway, each in its own color, with a low ceiling full of stars.
            s.Box(k, M("#120C1E", 0.3f), -W + 0.7f, W - 0.7f, 3.2f, 3.4f, 6, 17.1f); s.Box(k, wall, -W + 0.7f, W - 0.7f, 3.4f, 6.2f, 6, 6.15f); Run(k, s, -W + 0.9f, W - 0.9f, 3.9f, 5.6f, 5.94f, Strips.Night, 0);
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) { float u = e * (2.5f + i * 2.1f); s.Box(k, tar, u - 0.85f, u + 0.85f, 0.9f, 2.8f, 5.84f, 5.95f); Run(k, s, u - 0.78f, u + 0.78f, 1.22f, 2.72f, 5.8f, (Strips)new[] { 7, 4, 3, 5 }[i], i * 0.13f); s.Box(k, Lit(i * 2 + 1 + e), u - 0.78f, u + 0.78f, 1, 1.12f, 5.78f, 5.84f); } s.Box(k, Lit(0), Mathf.Min(e * 1.2f, e * (W - 0.8f)), Mathf.Max(e * 1.2f, e * (W - 0.8f)), 3.02f, 3.1f, 5.86f, 5.95f); s.Box(k, Lit(1), Mathf.Min(e * 1.2f, e * (W - 0.8f)), Mathf.Max(e * 1.2f, e * (W - 0.8f)), 0.3f, 0.38f, 5.86f, 5.95f); s.Box(k, Lit(1), e * 1.2f - 0.05f, e * 1.2f + 0.05f, 0.05f, 3.15f, 5.86f, 5.95f); }
            for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++)
            {
                float v0 = 6 + i * 3.7f, v1 = v0 + 3.7f; int ink = (i * 2 + (e > 0 ? 1 : 0) + 4) % 7; float ui = e * 1.15f, uo = e * (W - 0.72f); void Bx(Material m, float a, float b, float y0, float y1, float c, float d) => s.Box(k, m, Mathf.Min(a, b), Mathf.Max(a, b), y0, y1, c, d); void So(float a, float b, float c, float d) => s.Solid(Mathf.Min(a, b), Mathf.Max(a, b), c, d);
                Bx(wall, ui, uo, 0.05f, 3.2f, v0 - 0.06f, v0 + 0.06f); So(ui, uo, v0 - 0.06f, v0 + 0.06f); Bx(wall, ui, ui + e * 0.12f, 0.05f, 3.2f, v0, v0 + 0.5f); Bx(wall, ui, ui + e * 0.12f, 0.05f, 3.2f, v0 + 1.8f, v1); Bx(wall, ui, ui + e * 0.12f, 2.3f, 3.2f, v0 + 0.5f, v0 + 1.8f); So(ui, ui + e * 0.12f, v0 + 0.06f, v0 + 0.5f); So(ui, ui + e * 0.12f, v0 + 1.8f, v1);
                Bx(Lit(ink), ui - e * 0.03f, ui, 2.3f, 2.38f, v0 + 0.5f, v0 + 1.8f); Bx(Lit(ink), ui - e * 0.03f, ui, 0.1f, 2.3f, v0 + 1.8f, v0 + 1.86f); Letters(s.W(ui - e * 0.06f, 2.72f, v0 + 1.15f), s.Yaw + e * 90, (101 + i * 2 + (e > 0 ? 1 : 0)).ToString(), Ink[ink], 0.7f, 0.36f);
                // The screen on the near wall, a bench round the far corner, a table with songbook, drinks and a tambourine.
                { float a = ui + e * 2.3f, b = uo - e * 1.4f; Bx(tar, a, b, 0.95f, 2.75f, v0 + 0.06f, v0 + 0.14f); var back = s.In(0, 0, v0 + 0.16f, 180); float ba = -Mathf.Max(a, b), bb = -Mathf.Min(a, b); Run(k, back, ba + 0.08f, bb - 0.08f, 1.03f, 2.67f, 0, (Strips)(3 + (i + (e > 0 ? 2 : 0)) % 5 == 6 ? 7 : 3 + (i + (e > 0 ? 1 : 0)) % 3), i * 0.3f); }
                Bx(soft, ui + e * 1.9f, uo, 0.05f, 0.45f, v1 - 0.75f, v1 - 0.06f); Bx(soft, ui + e * 1.9f, uo, 0.45f, 0.95f, v1 - 0.25f, v1 - 0.06f); So(ui + e * 1.9f, uo, v1 - 0.75f, v1); Bx(soft, uo - e * 0.7f, uo, 0.05f, 0.45f, v0 + 1, v1 - 0.75f); Bx(soft, uo - e * 0.2f, uo, 0.45f, 0.95f, v0 + 1, v1 - 0.75f); So(uo - e * 0.7f, uo, v0 + 1, v1 - 0.75f);
                { float tu = ui + e * 5.2f, tv = v0 + 2; Bx(M("#17121E", 0.8f), tu - 0.9f, tu + 0.9f, 0.42f, 0.48f, tv - 0.3f, tv + 0.3f); Bx(steel, tu - 0.06f, tu + 0.06f, 0.05f, 0.42f, tv - 0.06f, tv + 0.06f); So(tu - 0.85f, tu + 0.85f, tv - 0.28f, tv + 0.28f); Bx(Lit(ink), tu - 0.9f, tu + 0.9f, 0.4f, 0.42f, tv - 0.31f, tv + 0.31f); for (int j = 0; j < 3; j++) k.Cyl(M(new[] { "#E8A93A", "#7CE0B0", "#FF6A8E" }[j], 0.8f), s.W(tu - 0.6f + j * 0.4f, 0.48f, tv + (j % 2 - 0.5f) * 0.24f), 0.045f, 0.15f, 8); k.Cyl(M("#F2D23A", 0.5f), s.W(tu + 0.6f, 0.48f, tv), 0.13f, 0.05f, 12); }
                for (int j = 0; j < 14; j++) k.Dome(Lit(j % 3 == 0 ? 1 : 7), s.W(ui + e * (0.6f + j * 37 % 80 * 0.1f), 3.17f, v0 + 0.4f + j * 23 % 30 * 0.1f), 0.022f, 0.03f, 5, 2); Bx(Lit(ink), uo - e * 0.03f, uo, 2.9f, 2.98f, v0 + 0.1f, v1 - 0.1f); Bx(Lit(ink), ui + e * 0.2f, uo, 2.9f, 2.98f, v1 - 0.1f, v1 - 0.07f);
                if ((i + e) % 2 == 0 || i == 1) { Act(s, ui + e * 3.3f, v0 + 1.3f, e > 0 ? 90 : -90, "sing"); Act(s, ui + e * 4, v1 - 0.5f, 180, "cheer", true); Act(s, ui + e * 5.4f, v1 - 0.5f, 180, i % 2 == 0 ? "sip" : "cheer", true); }
            }
        }

        public static readonly List<(Vector3 stand, float yaw)> Machines = new List<(Vector3, float)>();
        void Arcade()
        {
            Machines.Clear(); var s = Hall(-102, -81.4f, "#D8DCE4", "#23204A", "#1B1A2E", 2.6f, 1, out var ki, out float W); var k = ki; Town.Fit.Look = new Town.Decor { Wood = "#2A2440", Front = "#3A2A6B", Accent = "#5FE0C8", Top = "#1D1A2E", Seat = "#8E5CC4", Leg = "#2A2F35" };
            // Outside: pixel monsters marching across four floors.
            Wall(k, s, -W + 0.8f, W - 0.8f, 8.3f, 17.8f, Strips.Pixel, 0, false, 1); s.Box(k, tar, -W + 0.4f, W - 0.4f, 19, 23.4f, -0.6f, 0); Letters(s.W(0, 21.8f, -0.66f), 180, "ゲームセンター", "#FFE24A", 17, 2.2f); Letters(s.W(0, 19.9f, -0.66f), 180, "PIXEL PALACE", "#FF3FA0", 14, 1.3f); Glowing(s, 0, 21, 18, 5, 0); { var q = s.In(W, 0, 8.95f, -90); Wall(k, q, -8, 8, 7.4f, 11.4f, Strips.Arrow, 0, false, 5); Wall(k, q, -8, 8, 13, 21, Strips.Fish, 0, false, 1); }
            // Claw machines by the door, rows of cabinets, a dance floor of light, drums, a photo booth, a desk for change.
            void Game(string what, float u, float v, float turn, float w, float h, float d, int seed) { Fitted(k, s, what, u, v, turn, w, h, d, seed); var f = s.In(u, 0, v, turn); Machines.Add((f.W(0, 0, -d / 2 - 0.55f), f.Yaw)); }
            for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { Game("clawGame", e * (4.2f + i * 1.45f), 1.5f, 180, 1.25f, 2.2f, 1.2f, i + (e > 0 ? 3 : 0)); if (i % 2 == 0) Act(s, e * (4.2f + i * 1.45f), 2.95f, 180, "play"); }
            for (int i = 0; i < 9; i++) { foreach (int e in new[] { -1, 1 }) Game("arcade", e * (W - 1.25f), 4.6f + i * 1.15f, e * 90, 0.85f, 1.85f, 0.95f, i + (e > 0 ? 4 : 0)); if (i % 3 == 1) Act(s, W - 2.4f, 4.6f + i * 1.15f, 90, "play"); if (i % 4 == 2) Act(s, -W + 2.4f, 4.6f + i * 1.15f, -90, "play"); }
            for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { Game("arcade", e * 4.2f + f * 0.5f, 5.6f + i * 1.15f, f * -90, 0.85f, 1.85f, 0.95f, i * 2 + f + 5); if ((i * 3 + e + f) % 5 == 0) Act(s, e * 4.2f + f * 1.7f, 5.6f + i * 1.15f, f * -90, "play"); }
            { for (int a = 0; a < 4; a++) for (int b = 0; b < 3; b++) s.Box(k, (a + b) % 2 == 0 ? Lit(a * 2 + b) : M("#14141E", 0.8f), -2 + a, -1 + a, 0.05f, 0.16f, 13 + b, 13.98f + b); s.Box(k, steel, -2.1f, 2.1f, 0.05f, 0.14f, 12.9f, 16.1f); s.Box(k, tar, -2.2f, 2.2f, 0.16f, 3.6f, 16.3f, 16.9f); s.Solid(-2.2f, 2.2f, 16.3f, 16.9f); Run(k, s, -2, 2, 1.4f, 3.4f, 16.28f, Strips.Beat, 0); Act(s, -1, 14.4f, 0, "dance", false, 0.16f); Act(s, 1, 14.4f, 0, "dance", false, 0.16f); foreach (int e in new[] { -1, 1 }) for (float y = 0.3f; y < 3.5f; y += 0.4f) s.Box(k, Lit((int)(y * 5)), e * 2.3f - 0.06f, e * 2.3f + 0.06f, y, y + 0.25f, 16.2f, 16.3f); }
            foreach (int e in new[] { -1, 1 }) { var d = s.In(e * 4.6f, 0, 15.6f); k.Tube(M("#C8322E", 0.4f), d.W(-0.3f, 1, 0.2f), d.W(0.3f, 1, 0.2f), 0.5f, 16); k.Tube(white, d.W(-0.32f, 1, 0.2f), d.W(0.32f, 1, 0.2f), 0.44f, 16); d.Box(k, wood, -0.35f, 0.35f, 0.05f, 0.55f, -0.1f, 0.5f); d.Box(k, tar, -0.9f, 0.9f, 1.6f, 2.8f, 0.7f, 0.9f); Run(k, d, -0.82f, 0.82f, 1.68f, 2.72f, 0.68f, Strips.Fish, e * 0.2f); d.Solid(-0.9f, 0.9f, -0.1f, 0.9f); } Act(s, 4.6f, 14.9f, 0, "drum");
            { var b = s.In(W - 2.3f, 0, 15.9f); b.Box(k, M("#FF8AC0", 0.4f), -1.4f, 1.4f, 0.05f, 2.4f, 0, 1); b.Solid(-1.4f, 1.4f, 0, 1); Letters(b.W(0, 1.8f, -0.06f), 180, "プリクラ", "#FFFFFF", 2.2f, 0.6f); b.Box(k, Lit(7), -1, 0.9f, 0.5f, 1.4f, -0.03f, 0); } Fitted(k, s, "kitchenBar", -W + 2.6f, 16, 180, 2.6f, 1.05f, 0.6f, 1); Act(s, -W + 2.6f, 16.7f, 180, "serve");
            // Carpet with stars, tubes along the walls, prizes on the shelf.
            for (int n = 0; n < 90; n++) { float u = -W + 1 + n * 37 % 190 * 0.1f, v = 1 + n * 53 % 155 * 0.1f; if (Mathf.Abs(u) < 2.2f && v > 12.8f) continue; k.Box(Lit(n % 4), s.W(u, 0.062f, v), new Vector3(0.07f + n % 3 * 0.05f, 0.006f, 0.04f), n * 31, 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) foreach (var (y, i) in new[] { (2.9f, 0), (3.2f, 1), (3.5f, 2) }) s.Box(k, Lit(i), e * (W - 0.76f) - 0.03f, e * (W - 0.76f) + 0.03f, y - 0.04f, y + 0.04f, 0.9f, 17); for (int i = 0; i < 5; i++) { float v = 2.4f + i * 3; s.Box(k, Lit(i % 2 == 0 ? 1 : 0), -W + 1, W - 1, 5.5f, 5.58f, v - 0.05f, v + 0.05f); }
            Lamp(s.W(-4.5f, 4.6f, 4), "#7CD8FF", 12, 3.4f); Lamp(s.W(4.5f, 4.6f, 10), "#FF8AD0", 12, 3.4f); Lamp(s.W(-3, 4.6f, 14), "#B79AFF", 11, 3);
        }

        void Club()
        {
            var s = Hall(-74.6f, -54, "#0C0C12", "#15131E", "#101018", 1.5f, 2, out var ki, out float W); var k = ki; Town.Fit.Look = new Town.Decor { Wood = "#1A1620", Front = "#221C2E", Accent = "#8A4DFF", Top = "#0E0E14", Seat = "#4A1E6E", Leg = "#2A2F35" };
            // Outside: a monster's eye, teeth of light under it.
            { var c = s.In(0, 17.4f, -0.5f); for (int r = 0; r < 4; r++) for (int i = 0; i < 24; i++) { float g = i * Mathf.PI / 12, h = g + Mathf.PI / 12, a = 7.4f - r * 0.7f, b = 3.6f - r * 0.35f; k.Tube(Lit(r % 2 == 0 ? 2 : 1), c.W(Mathf.Cos(g) * a, Mathf.Sin(g) * b, 0), c.W(Mathf.Cos(h) * a, Mathf.Sin(h) * b, 0), 0.08f, 4, false); } s.Box(k, tar, -7.4f, 7.4f, 13.8f, 21, -0.3f, 0); k.Tube(Lit(4), c.W(0, 0, 0.2f), c.W(0, 0, -0.1f), 2.7f, 26); k.Tube(Lit(3), c.W(0, 0, 0), c.W(0, 0, -0.15f), 1.9f, 24); k.Box(tar, c.W(0, 0, -0.2f), new Vector3(0.7f, 4.6f, 0.1f), s.Yaw, 1, true, true); for (int i = 0; i < 9; i++) { float u = -7.2f + i * 1.8f; k.Tri(Lit(7), s.W(u - 0.8f, 12.9f, -0.3f), s.W(u + 0.8f, 12.9f, -0.3f), s.W(u, 10.9f, -0.3f), Vector2.zero, Vector2.right, Vector2.up); k.Tri(Lit(7), s.W(u + 0.8f, 12.9f, -0.3f), s.W(u - 0.8f, 12.9f, -0.3f), s.W(u, 10.9f, -0.3f), Vector2.zero, Vector2.right, Vector2.up); } s.Box(k, tar, -7.6f, 7.6f, 7.1f, 10.2f, -0.6f, 0); Letters(s.W(0, 8.7f, -0.66f), 180, "CLUB KAIJU", "#C58BFF", 13.6f, 2.2f); Glowing(s, 0, 17, 16, 8, 4); Glowing(s, 0, 9, 14, 4, 2); var q = s.In(-W, 0, 8.95f, 90); Wall(k, q, -8, 8, 8, 20, Strips.Wave, 0.3f, false, 2); }
            // The floor lights up in squares; the booth on its stage, stacks at both sides, light walls behind.
            for (int a = 0; a < 9; a++) for (int b = 0; b < 6; b++) s.Box(k, (a * 5 + b * 3) % 7 < 3 ? Lit((a + b * 2) % 3) : M((a + b) % 2 == 0 ? "#1E1A2E" : "#16141F", 0.85f), -5.4f + a * 1.2f + 0.04f, -4.2f + a * 1.2f - 0.04f, 0.05f, 0.075f, 5.2f + b * 1.2f + 0.04f, 6.4f + b * 1.2f - 0.04f);
            s.Box(k, M("#121218", 0.5f), -4, 4, 0.05f, 0.9f, 13.6f, 17.1f); s.Solid(-4, 4, 13.6f, 17.1f); s.Box(k, Lit(1), -4, 4, 0.78f, 0.84f, 13.55f, 13.6f); s.Box(k, tar, -1.5f, 1.5f, 0.9f, 1.95f, 14, 14.8f); Run(k, s, -1.45f, 1.45f, 0.98f, 1.88f, 13.98f, Strips.Beat, 0); foreach (float u in new[] { -0.9f, 0.9f }) k.Cyl(steel, s.W(u, 1.95f, 14.4f), 0.3f, 0.05f, 18); s.Box(k, M("#3A3D42"), -0.3f, 0.3f, 1.95f, 2.03f, 14.1f, 14.7f); foreach (int e in new[] { -1, 1 }) { Fitted(k, s, "speakerStack", e * 5.1f, 15.2f, 180, 1.3f, 3.2f, 1.1f); Fitted(k, s, "speakerStack", e * 6.6f, 15.5f, 180, 1.3f, 2.6f, 1.1f, 1); } s.Box(k, tar, -W + 0.8f, W - 0.8f, 1.5f, 5.9f, 17, 17.15f); Run(k, s, -W + 1, W - 1, 1.7f, 5.7f, 16.98f, Strips.Wave, 0);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { float v = 1.2f + i * 1.35f; s.Box(k, Lit(i % 3 == 0 ? 1 : 2), e * (W - 0.78f) - 0.04f, e * (W - 0.78f) + 0.04f, 0.4f, 2 + Mathf.Abs(Mathf.Sin(i * 1.3f)) * 3.2f, v - 0.05f, v + 0.05f); }
            // The bar on the left, standing tables on the right, a ball of mirrors.
            s.Box(k, M("#2A1E3A", 0.5f), -W + 2, -W + 2.7f, 0.05f, 1.1f, 2, 11); s.Box(k, M("#0E0E14", 0.9f), -W + 1.9f, -W + 2.85f, 1.1f, 1.17f, 1.9f, 11.1f); s.Box(k, Lit(0), -W + 2.7f, -W + 2.74f, 0.2f, 0.28f, 2, 11); s.Solid(-W + 1.95f, -W + 2.8f, 1.95f, 11.05f); s.Box(k, Lit(2), -W + 0.72f, -W + 0.78f, 1.1f, 2.9f, 2.2f, 10.8f); for (int j = 0; j < 3; j++) { s.Box(k, tar, -W + 0.72f, -W + 1.06f, 1.15f + j * 0.6f, 1.19f + j * 0.6f, 2.2f, 10.8f); for (int i = 0; i < 24; i++) k.Cyl(M(new[] { "#7A1F24", "#C9A24A", "#214A2E", "#C9CED6", "#3A6EA8" }[(i * 3 + j) % 5], 0.8f), s.W(-W + 0.92f, 1.19f + j * 0.6f, 2.4f + i * 0.35f), 0.045f, 0.32f, 6, true, 0.5f, 0.02f); } Act(s, -W + 1.45f, 4.6f, -90, "serve"); Act(s, -W + 1.45f, 8.2f, -90, "serve"); for (int i = 0; i < 6; i++) { float v = 2.8f + i * 1.45f; Fitted(k, s, "stoolBar", -W + 3.3f, v, 90, 0.42f, 0.75f, 0.42f, i); if (i % 2 == 0) Act(s, -W + 4, v + 0.6f, 90, "sip"); }
            for (int i = 0; i < 4; i++) { float v = 3 + i * 2.6f; Fitted(k, s, "highTable", W - 2.2f, v, 0, 0.8f, 1.1f, 0.8f, i); Act(s, W - 3, v, -90 + 180, i % 2 == 0 ? "sip" : "chat"); if (i % 2 == 0) Act(s, W - 1.4f, v, -90, "chat"); } { var b = s.W(0, 4.7f, 8.8f); k.Tube(steel, b, b + Vector3.up * 1.5f, 0.02f, 4, false); k.Dome(M("#E8ECF2", 0.95f), b - Vector3.up * 0.0f, 0.5f, 0.5f, 14, 5); k.Tube(M("#C8CED8", 0.95f), b, b - Vector3.up * 0.42f, 0.5f, 14, true, 0.2f); }
            foreach (float v in new[] { 4.6f, 8.4f, 12 }) { foreach (float d in new[] { -0.3f, 0.3f }) k.Tube(steel, s.W(-W + 0.8f, 5.6f, v + d), s.W(W - 0.8f, 5.6f, v + d), 0.045f, 5, false); for (int i = 0; i < 6; i++) { s.Box(k, tar, -6.6f + i * 2.5f, -6.1f + i * 2.5f, 5.1f, 5.6f, v - 0.2f, v + 0.2f); k.Dome(Lit(i), s.W(-6.35f + i * 2.5f, 5.06f, v), 0.14f, 0.06f, 8, 2); } }
            Lamp(s.W(-W + 2.6f, 3, 6), "#B07CFF", 9, 2.6f); Lamp(s.W(3, 4, 3), "#FF5FB0", 9, 2); Lamp(s.W(0, 3.4f, 16), "#4CD8FF", 9, 2.4f); KaijuMid = s.W(0, 0.07f, 8.8f); KaijuStage = s.W(0, 0.9f, 15.5f); KaijuWalls = L.R(-74.6f, 65.1f, -54, 83);
            // The man at the door, and the rope.
            Act(s, 2.6f, -1.2f, 180, "guard"); for (int i = 0; i < 4; i++) { var a = s.W(-2.2f, 0, -0.5f - i * 0.6f); k.Cyl(gold, a, 0.045f, 0.95f, 8); if (i > 0) k.Tube(M("#8E1F4A", 0.3f), a + Vector3.up * 0.85f, s.W(-2.2f, 0.85f, 0.1f - i * 0.6f), 0.03f, 5, false); } s.Solid(-2.28f, -2.12f, -2.4f, -0.4f);
        }
        Vector3 KaijuMid, KaijuStage, ShowMid, ShowStage; Rect KaijuWalls, ShowWalls; readonly List<(Vector3 at, float yaw)> showSeats = new List<(Vector3, float)>(); public static readonly List<(Vector3 at, float yaw)> ShowBots = new List<(Vector3, float)>();

        void Robots()
        {
            showSeats.Clear(); ShowBots.Clear(); var s = Hall(-54, -33.6f, "#B98A2E", "#3A2A12", "#1C1612", 1.8f, 3, out var ki, out float W); var k = ki; var chrome = M("#D9DEE4", 0.95f); var goldM = M("#D9A93A", 0.85f);
            // Outside: the head of a robot, four floors of it, with a mouth that reads the news.
            { var c = s.In(0, 0, -0.9f); c.Box(k, chrome, -5.4f, 5.4f, 11.4f, 22.4f, 0, 0.9f); c.Box(k, goldM, -4.4f, 4.4f, 22.4f, 23.6f, 0.1f, 0.9f); c.Box(k, tar, -4.6f, 4.6f, 16.6f, 20.8f, -0.12f, 0); foreach (int e in new[] { -1, 1 }) { k.Tube(Lit(1), c.W(e * 2.3f, 18.7f, -0.1f), c.W(e * 2.3f, 18.7f, -0.3f), 1.5f, 24); k.Tube(Lit(7), c.W(e * 2.3f, 18.7f, -0.3f), c.W(e * 2.3f, 18.7f, -0.36f), 0.7f, 18); k.Tube(goldM, c.W(e * 5.4f, 17.5f, 0.45f), c.W(e * 6.5f, 17.5f, 0.45f), 1.3f, 18); k.Dome(Lit(6), c.W(e * 7, 23.2f, 0.4f), 0.5f, 0.6f, 12, 4); k.Tube(chrome, c.W(e * 5.9f, 18.6f, 0.45f), c.W(e * 7, 23.2f, 0.4f), 0.14f, 8); } Wall(k, c, -3.8f, 3.8f, 12.6f, 14.6f, Strips.Arrow, 0); for (int i = 0; i < 10; i++) foreach (float y in new[] { 11.9f, 21.8f }) k.Dome(goldM, c.W(-4.9f + i * 1.09f, y, 0), 0.16f, 0.1f, 8, 2); s.Box(k, tar, -8.8f, 8.8f, 7, 10.6f, -0.6f, 0); Letters(s.W(0, 9.4f, -0.66f), 180, "ロボット劇場", "#FFE24A", 15, 1.9f); Letters(s.W(0, 7.8f, -0.66f), 180, "ROBOT SHOW", "#FF5A36", 11, 1.1f); Glowing(s, 0, 17, 13, 12, 1); Glowing(s, 0, 9, 17, 4, 3); }
            // Inside: a runway of light down the middle, three rows of seats on each side, drums at the far end, mirrors and gold all over.
            s.Box(k, tar, -3.2f, 3.2f, 0.05f, 0.14f, 3.4f, 13.4f); for (int i = 0; i < 10; i++) for (int j = 0; j < 6; j++) s.Box(k, (i + j) % 2 == 0 ? Lit((i + j / 2) % 7) : M("#2A2018", 0.9f), -3.1f + j * 1.035f, -2.12f + j * 1.035f, 0.14f, 0.16f, 3.5f + i, 4.46f + i); foreach (int e in new[] { -1, 1 }) { s.Box(k, Lit(3), e * 3.3f - 0.06f, e * 3.3f + 0.06f, 0.05f, 0.2f, 3.4f, 13.4f); for (int r = 0; r < 3; r++) { float u = e * (4.9f + r * 1.6f), y = r * 0.28f; if (r > 0) s.Box(k, M("#2A2018", 0.4f), Mathf.Min(u - 0.8f, u + 0.8f), Mathf.Max(u - 0.8f, u + 0.8f), 0.05f, 0.05f + y, 3.4f, 12.6f); for (int i = 0; i < 9; i++) { float v = 3.9f + i * 1; s.Box(k, M(i % 2 == 0 ? "#C8322E" : "#B0262A", 0.3f), u - 0.28f, u + 0.28f, 0.05f + y, 0.47f + y, v - 0.36f, v + 0.36f); s.Box(k, goldM, e > 0 ? u + 0.24f : u - 0.34f, e > 0 ? u + 0.34f : u - 0.24f, 0.05f + y, 0.98f + y, v - 0.36f, v + 0.36f); if ((i * 5 + r * 3 + e) % 3 != 0) showSeats.Add((s.W(u, 0.47f + y, v), e > 0 ? -90 : 90)); } s.Solid(u - 0.34f, u + 0.34f, 3.5f, 12.3f); } Run(k, s.In(e * (W - 0.74f), 0, 8.95f, e > 0 ? 90 : -90), -7.6f, 7.6f, 2.6f, 5.6f, 0, e > 0 ? Strips.Pixel : Strips.Wave, 0); }
            s.Box(k, M("#5A3A1A", 0.6f), -5, 5, 0.05f, 0.7f, 14, 17.1f); s.Solid(-5, 5, 14, 17.1f); s.Box(k, Lit(5), -5, 5, 0.6f, 0.66f, 13.95f, 14); foreach (float u in new[] { -3.4f, 3.4f }) { var d = s.In(u, 0.7f, 15.6f); k.Tube(M("#8E1F1A", 0.5f), d.W(0, 1.3f, 0.6f), d.W(0, 1.3f, -0.4f), 1, 22); k.Tube(white, d.W(0, 1.3f, -0.4f), d.W(0, 1.3f, -0.44f), 0.9f, 22); k.Tube(tar, d.W(0, 1.3f, -0.44f), d.W(0, 1.3f, -0.46f), 0.3f, 16); foreach (int e in new[] { -1, 1 }) k.Tube(wood, d.W(e * 0.9f, 0, 0.1f), d.W(e * 0.5f, 0.7f, 0.1f), 0.07f, 6); } Act(s, -3.4f, 14.5f, 0, "drum", false, 0.7f); Act(s, 3.4f, 14.5f, 0, "drum", false, 0.7f); s.Box(k, tar, -W + 0.8f, W - 0.8f, 2.9f, 5.9f, 17, 17.15f); Run(k, s, -W + 1, W - 1, 3.1f, 5.7f, 16.98f, Strips.Fuji, 0);
            for (int i = 0; i < 7; i++) for (int j = 0; j < 3; j++) { var o = s.W(-7.5f + i * 2.5f, 5.3f - (i + j) % 2 * 0.3f, 3 + j * 5); k.Tube(goldM, o, o + Vector3.up * 0.9f, 0.015f, 4, false); k.Dome(Lit(i + j), o, 0.16f, 0.26f, 8, 3); } ShowMid = s.W(0, 0.16f, 8.4f); ShowStage = s.W(0, 0.7f, 15.4f); ShowWalls = L.R(-54, 65.1f, -33.6f, 83); ShowBots.Add((s.W(0, 0.16f, 5.6f), 0)); ShowBots.Add((s.W(0, 0.16f, 11), 180)); Lamp(s.W(0, 4.4f, 5), "#FFC46A", 12, 3.2f); Lamp(s.W(0, 4.4f, 12), "#FF7CC0", 12, 3.2f);
        }

        /// The middle of the great crossing, where the dancer of light hangs, where the drones draw; the ways of the couriers and of whoever is out late.
        public static Vector3 Cross, HoloAt, DroneAt; public static readonly List<(Vector3 a, Vector3 b)> BotWalks = new List<(Vector3, Vector3)>(), NightWalks = new List<(Vector3, Vector3)>();
        void NightSpots()
        {
            Cross = P(CX, 0, CZ); HoloAt = P(350, 9, -120); DroneAt = P(-60, 92, 30); BotWalks.Clear(); NightWalks.Clear();
            foreach (var (x0, z0, x1, z1) in new[] { (344.4f, -108f, 344.4f, -45f), (355.7f, -196f, 355.7f, -132f), (-124.8f, -20f, -124.8f, 48f), (-141.2f, 48f, -141.2f, -20f), (-36f, 61.4f, -122f, 61.4f) }) BotWalks.Add((P(x0, z0), P(x1, z1)));
            foreach (var (x0, z0, x1, z1) in new[] { (-78f, 60f, -78f, 142f), (-122f, 103f, -34f, 103f), (-122f, 121f, -34f, 121f), (-124f, 60.6f, -34f, 60.6f), (-124.6f, -20f, -124.6f, 50f), (344.2f, -110f, 344.2f, -42f), (355.9f, -110f, 355.9f, -42f), (344.2f, -198f, 344.2f, -130f) }) NightWalks.Add((P(x0, z0), P(x1, z1)));
            Parties.Add(new PartyPlace { Name = "Club Kaiju", Mid = KaijuMid, Stage = KaijuStage, W = 5, D = 3.4f, Walls = KaijuWalls, People = 24, Tempo = 128, Lasers = true, High = 5.2f, Energy = 1.15f, Colors = new[] { "#FF2E88", "#19D8FF", "#8A4DFF", "#2BFF9A" }, Open = (d, h) => h >= 18 || h < 6 });
            Parties.Add(new PartyPlace { Name = "Robot show", Mid = ShowMid, Stage = ShowStage, W = 2.6f, D = 4.4f, Walls = ShowWalls, People = 4, Tempo = 144, Seats = true, High = 5, Energy = 1.3f, Colors = new[] { "#FFD21F", "#FF2A3A", "#19D8FF" }, Chairs = showSeats, Open = (d, h) => h >= 17 || h < 2 });
        }

        // ---------- The little bars and the carts ----------

        static readonly (float x, string name, string ink)[] Tiny = { (-117.06f, "バー 月", "#C58BFF"), (-99.24f, "BAR TORI", "#FFC24A"), (-68.66f, "夜の猫", "#FF4FA0"), (-50.84f, "酒場 7", "#4CF0FF") };
        /// Four of them stand open: a counter, six stools, a wall of bottles and somebody who listens.
        void Little()
        {
            int n = 0; foreach (var (x0, name, ink) in Tiny)
            {
                const float Z = 105, D = 6.98f, W = 2.96f; var s = At(x0 + W, Z, 0); var k = K(x0 + W, Z + 3); var boards = PocketPet.Look.Wood(new[] { "#3A2418", "#4A2E22", "#2A2028", "#52382A" }[n]); Shell(k, k, s, W, D, 3, 0.75f, 2.3f, boards, M(new[] { "#6E2A2A", "#2E4A3E", "#4A2A5E", "#1E3A56" }[n], 0.2f), PocketPet.Look.Wood("#5A3E2A"), false, M("#1A1210", 0.2f));
                s.Box(k, boards, -W, W, 3, 5.6f, 0.3f, D); s.Box(k, tar, -W - 0.05f, W + 0.05f, 2.95f, 3.1f, -0.7f, 0.4f); for (int i = -1; i <= 1; i += 2) { s.Box(k, warm, i * 1.3f - 0.85f, i * 1.3f + 0.85f, 3.6f, 4.9f, 0.24f, 0.3f); for (int j = -2; j <= 2; j++) s.Box(k, timber, i * 1.3f + j * 0.42f - 0.025f, i * 1.3f + j * 0.42f + 0.025f, 3.6f, 4.9f, 0.18f, 0.25f); } k.Gable(tile, boards, s.W(0, 5.6f, D / 2), W * 2, D + 0.6f, 1.5f, 0, 0.3f);
                s.Box(k, tar, -2.7f, 2.7f, 2.42f, 2.9f, -0.78f, -0.7f); Letters(s.W(0, 2.66f, -0.82f), 180, name, ink, 3.4f, 0.42f); Lantern(k, s.W(1.35f, 1.9f, -0.5f), n % 2 == 0 ? "#D8301F" : "#F4EBD8", 0.24f, 0.56f); Small(k, s.In(-2.4f, 3.2f, -0.3f), n * 3 + 9); Glowing(s, 0, 2.6f, 5, 2, n == 1 ? 3 : n == 2 ? 0 : n == 3 ? 1 : 2, false);
                // Inside.
                s.Box(k, PocketPet.Look.Wood("#7A4A2A"), 0.35f, 0.9f, 0.05f, 1.02f, 1.3f, 5.6f); s.Box(k, M("#2A1810", 0.8f), 0.25f, 1, 1.02f, 1.08f, 1.2f, 5.7f); s.Solid(0.3f, 0.95f, 1.2f, 5.7f); for (int j = 0; j < 3; j++) { s.Box(k, timber, W - 1.05f, W - 0.72f, 1.1f + j * 0.5f, 1.14f + j * 0.5f, 1.2f, 5.9f); for (int i = 0; i < 15; i++) k.Cyl(M(new[] { "#7A1F24", "#C9A24A", "#214A2E", "#E8ECEE", "#2A4A7A" }[(i * 2 + j + n) % 5], 0.8f), s.W(W - 0.88f, 1.14f + j * 0.5f, 1.4f + i * 0.3f), 0.042f, 0.28f, 6, true, 0.5f, 0.02f); } s.Box(k, Lit(n == 1 ? 3 : n == 2 ? 0 : n == 3 ? 1 : 2), W - 0.74f, W - 0.71f, 1, 2.6f, 1.3f, 5.8f);
                for (int i = 0; i < 5; i++) { float v = 1.7f + i * 0.85f; k.Cyl(iron, s.W(-0.25f, 0.05f, v), 0.03f, 0.66f, 6); k.Cyl(M("#8E2A22", 0.4f), s.W(-0.25f, 0.7f, v), 0.19f, 0.07f, 12); s.Solid(-0.4f, -0.1f, v - 0.15f, v + 0.15f); k.Cyl(M("#E8B45A", 0.8f), s.W(0.5f, 1.08f, v), 0.035f, 0.1f, 8); if ((i + n) % 2 == 0) Act(s, -0.95f, v, 90, i % 4 == 0 ? "sip" : "chat"); } Act(s, 1.45f, 3.4f, -90, "serve"); for (int i = 0; i < 4; i++) Lantern(k, s.W(0.6f, 2.35f, 1.6f + i * 1.15f), "#FFC27A", 0.11f, 0.24f); for (int i = 0; i < 6; i++) k.Box(M(new[] { "#E8D9B8", "#C8452F", "#2F6FA8", "#F0B03C" }[(i + n) % 4], 0.2f), s.W(-W + 0.73f, 1.3f + i % 2 * 0.62f, 1.4f + i * 0.8f), new Vector3(0.02f, 0.5f, 0.38f)); Lamp(s.W(0, 2.4f, 3.4f), "#FFB870", 6.5f, 2.2f); n++;
            }
        }
        static bool IsTiny(float x, float z) { if (z != 105) return false; foreach (var t in Tiny) if (Mathf.Abs(t.x - x) < 0.5f) return true; return false; }

        /// Food carts with cloth flaps and a red lantern, where the last trains leave people hungry.
        void Yatai()
        {
            int n = 0; foreach (var (x, z, yaw, word) in new[] { (-101f, 17f, 180f, "ラーメン"), (-176f, -70f, 0f, "たこ焼き"), (-196f, -66f, 0f, "おでん"), (-189f, 118f, 180f, "焼き鳥") })
            {
                var s = At(x, z, yaw); var k = K(x, z); s.Box(k, wood, -1.5f, 1.5f, 0.3f, 1, 0, 1); s.Box(k, PocketPet.Look.Wood("#8E5A34"), -1.65f, 1.65f, 1, 1.07f, -0.35f, 1.1f); foreach (int e in new[] { -1, 1 }) foreach (float v in new[] { -0.1f, 1.05f }) s.Box(k, wood, e * 1.45f - 0.04f, e * 1.45f + 0.04f, 0, 2.4f, v - 0.04f, v + 0.04f); k.Gable(M("#8E1F1A", 0.2f), wood, s.W(0, 2.4f, 0.4f), 3.5f, 2.2f, 0.6f, s.Yaw, 0.15f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; k.Tube(tar, s.W(e * 1.55f, 0.36f + Mathf.Sin(a) * 0.34f, 0.5f + Mathf.Cos(a) * 0.34f), s.W(e * 1.55f, 0.36f + Mathf.Sin(b) * 0.34f, 0.5f + Mathf.Cos(b) * 0.34f), 0.03f, 4, false); }
                for (int i = 0; i < 4; i++) { var a = s.In(-1.1f + i * 0.72f, 0, -0.12f); a.Box(k, M(i % 2 == 0 ? "#C8322E" : "#B82A28", 0.1f), -0.34f, 0.34f, 1.75f, 2.35f, -0.02f, 0); if (i < word.Length) Letters(a.W(0, 2.05f, -0.06f), s.Yaw + 180, word[i].ToString(), "#FFF3D8", 0.5f, 0.46f); } Lantern(k, s.W(-1.75f, 1.9f, -0.2f), "#D8301F", 0.2f, 0.46f); Lantern(k, s.W(1.75f, 1.9f, -0.2f), "#F4EBD8", 0.2f, 0.46f); s.Box(k, warm, -1.2f, 1.2f, 2.3f, 2.34f, 0.4f, 0.5f); k.Cyl(steel, s.W(-0.6f, 1.07f, 0.6f), 0.28f, 0.24f, 14); k.Cyl(steel, s.W(0.3f, 1.07f, 0.6f), 0.28f, 0.24f, 14); s.Solid(-1.65f, 1.65f, -0.3f, 1.1f);
                for (int i = 0; i < 3; i++) { k.Cyl(wood, s.W(-0.9f + i * 0.9f, 0, -0.85f), 0.17f, 0.45f, 10); s.Solid(-1.05f + i * 0.9f, -0.75f + i * 0.9f, -1, -0.7f); } Act(s, 0, 1.6f, 180, "serve", false, 0.02f); Act(s, 0.45f, -1.15f, 0, "sip", false, 0.02f); Act(s, -0.5f, -1.2f, 0, "chat", false, 0.02f); Glowing(s, 0, 2, 3.4f, 2, 5, false); n++;
            }
        }
    }
}
