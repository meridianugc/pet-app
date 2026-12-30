using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Hakone, half an hour from Tokyo by bullet train: the castle town of Odawara, Lake Ashi with the red gate standing in
    /// the water and pirate ships on it, Mount Fuji over the far shore, hot springs, a hillside that smokes, and the
    /// mountain pass the drift cars come down at night. The races are in LifeTouge.cs, the steam in LifeHakone.cs.
    public class Hakone : Japan
    {
        public override string Id => "hakone"; public override string Name => "Hakone";
        protected override bool Wild => true;
        const float OX = -14000, OZ = -18400; public override Vector2 Origin => new Vector2(OX, OZ);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1000, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-240, -40, 240, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "minka"; protected override string Grand => "minka";
        protected override string LookAt(float x, float z) => x > 92 || z > 344 ? "tokyo" : "minka";
        protected override (int, int) Floors(float x, float z) => LookAt(x, z) == "minka" ? (2, 3) : (3, 5);
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Cherry; protected override Town.EuroPlant YardTree => Town.EuroPlant.Pine;
        protected override float WaterY(float x, float z) => Ashi; public const float Ashi = -2.4f;
        protected override string TicketSign => "きっぷ TICKETS"; protected override string CafeSign => "駅弁 BENTO";
        protected override string[] Posters => new[] { "TOKYO", "KYOTO", "FUJI-SAN", "HAKONE", "ONSEN", "OSAKA", "NARA", "NIKKO" };
        protected override string[] UpNames => new[] { "Castle Moat Street", "Lantern Street", "Kamaboko Street", "Station Street", "East Gate Street" };
        protected override string[] AcrossNames => new[] { "Lakeside Street", "Tea Street", "Old Tokaido", "Plum Street", "Shrine Street", "Hill Street" };

        // The lake, in pieces on the city's 8 m squares.
        static readonly Rect[] Lake = { Rect.MinMaxRect(-560, -360, 320, -120), Rect.MinMaxRect(-640, -328, -560, -152), Rect.MinMaxRect(-704, -280, -640, -184), Rect.MinMaxRect(320, -320, 400, -152), Rect.MinMaxRect(400, -272, 440, -192) };
        public const float Top = 196, Vale = 36;
        static readonly (Rect r, float h)[] Pads = { (Rect.MinMaxRect(-856, 736, -736, 808), Top), (Rect.MinMaxRect(624, 256, 864, 472), Vale) };
        /// The pass, from the edge of town up to the lot at the top (world).
        public static Abroad.Way Pass { get; private set; }
        public static Vector3 PassTop => new Vector3(OX - 790, Top, OZ + 766);
        /// Where the ground breathes: steam rises here.
        public static readonly List<(Vector3 at, float size)> Vents = new List<(Vector3, float)>();
        Material rock, bamboo, sulfur, ash;

        // ---------- The ground ----------

        struct Seg { public Vector2 A, B; public float Ha, Hb; }
        static readonly List<Seg> segs = new List<Seg>(); static readonly Dictionary<Vector2Int, List<int>> near = new Dictionary<Vector2Int, List<int>>(); const float Far = 38, Cell = 40;
        static void Graded(Abroad.Way w, float from, float to)
        {
            float Rise(float s) => Mathf.Lerp(from, to, Mathf.Clamp01((s - 30) / (w.Len - 50))); var o = new Vector2(OX, OZ);
            for (int i = 0; i + 1 < w.P.Count; i++)
            {
                var g = new Seg { A = w.P[i] - o, B = w.P[i + 1] - o, Ha = Rise(w.S[i]), Hb = Rise(w.S[i + 1]) }; int n = segs.Count; segs.Add(g); var lo = Vector2.Min(g.A, g.B); var hi = Vector2.Max(g.A, g.B);
                for (int x = Mathf.FloorToInt((lo.x - Far) / Cell); x <= Mathf.FloorToInt((hi.x + Far) / Cell); x++) for (int z = Mathf.FloorToInt((lo.y - Far) / Cell); z <= Mathf.FloorToInt((hi.y + Far) / Cell); z++) { var c = new Vector2Int(x, z); if (!near.TryGetValue(c, out var l)) near[c] = l = new List<int>(); l.Add(n); }
            }
        }

        static float Soft(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// The mountains without the roads in them.
        static float Hills(float x, float z)
        {
            float n = Mathf.Sin(x * 0.013f + z * 0.006f) * 0.5f + Mathf.Sin(x * 0.027f - z * 0.019f + 1) * 0.3f + Mathf.Sin(z * 0.041f + x * 0.007f) * 0.2f, h = 0;
            if (z > 130) { float west = 1 - Soft(-430, -250, x); h = Mathf.Min(218, Top * (z - 150) / 570) * west; if (h < 0) h = 0; h += h * 0.09f * n; h = Mathf.Max(h, (120 + 14 * n) * Soft(464, 800, z)); }
            if (x > 330 && z > 60) h = Mathf.Max(h, (90 + 16 * n) * Soft(330, 900, x) * Soft(60, 500, z)); if (z < -470) h = Mathf.Max(h, (118 + 26 * n) * Soft(-470, -960, z) * (0.55f + 0.45f * Soft(-900, -300, x)));
            // The railway leaves on level ground until its cutting begins.
            return z > 440 ? h * Mathf.Max(Soft(14, 96, Mathf.Abs(x - 160)), Soft(572, 676, z)) : h;
        }
        protected override float Land(float x, float z)
        {
            float sum = 0, all = 0, close = 99; void Of(float d, float h) { if (d > Far) return; float w = 1 / (d * d * d * d + 1); sum += w * h; all += w; close = Mathf.Min(close, d); }
            foreach (var (r, h) in Pads) { if (r.Contains(new Vector2(x, z))) return h; float dx = Mathf.Max(0, Mathf.Max(r.xMin - x, x - r.xMax)), dz = Mathf.Max(0, Mathf.Max(r.yMin - z, z - r.yMax)); Of(Mathf.Sqrt(dx * dx + dz * dz), h); }
            if (near.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out var list)) { var q = new Vector2(x, z); foreach (int i in list) { var g = segs[i]; var d = g.B - g.A; float t = Mathf.Clamp01(Vector2.Dot(q - g.A, d) / Mathf.Max(0.001f, d.sqrMagnitude)); Of((g.A + d * t - q).magnitude, Mathf.Lerp(g.Ha, g.Hb, t)); } }
            float land = Hills(x, z); return all <= 0 ? land : Mathf.Lerp(land, sum / all, 1 - Soft(16, Far, close));
        }
        protected override Material Cover(float x, float z, float slope) => slope > 1.05f ? rock : Pads[1].r.Contains(new Vector2(x, z)) ? sulfur : grass;

        protected override void Plan()
        {
            segs.Clear(); near.Clear(); Vents.Clear(); rock = Surf.Get("rock", "#6E6A60") ?? EuroTex.Stone("#6E6A60", 2); sulfur = Surf.Get("gravel", "#B9AE8C", 1, true) ?? M("#B9AE8C"); ash = Surf.Get("rock", "#CFC49A") ?? M("#CFC49A"); bamboo = M("#8FA04E", 0.35f);
            Up(-233, 14, -130, 9, -24, 14, 92, 14, 233, 14); Across(-33, 14, 58, 9, 151, 14, 248, 9, 344, 9, 441, 14); foreach (var r in Lake) Wet(r.xMin, r.yMin, r.xMax, r.yMax);
            Take(-226, 158, -31, 243.5f);
            Pass = Road("Hakone Pass", Town.WayCountry, 9, true, -236, 151, -420, 158, -590, 180, -735, 164, -884, 176, -884, 264, -735, 254, -590, 276, -440, 264, -440, 352, -590, 340, -735, 364, -884, 352, -884, 440, -735, 452, -590, 428, -440, 440, -440, 528, -590, 540, -735, 516, -884, 528, -884, 616, -735, 604, -590, 628, -440, 616, -440, 704, -590, 692, -750, 704, -788, 762); Graded(Pass, 0, Top);
            var smoke = Road("Owakudani Road", Town.WayCountry, 7, true, 236, 248, 330, 252, 440, 284, 560, 276, 660, 330); Graded(smoke, 0, Vale);
            Graded(Road("Lake Ashi Road", Town.WayCountry, 8, true, 236, -33, 320, -46, 400, -62, 470, -120, 486, -230, 430, -390, 300, -430, -120, -440, -480, -430, -700, -390, -772, -230, -720, -40, -560, 20, -400, 6, -236, -33), 0, 0); Graded(Road("Tokaido", Town.WayCountry, 8, true, 480, -160, 580, -150, 700, -150, 994, -150), 0, 0);
            District("Lake Ashi", -704, -360, 440, -120); District("Hakone Pass", -1000, 150, -300, 872); District("Owakudani", 560, 200, 900, 520); District("Moto-Hakone", -560, -120, -240, 60);
            Sight("Odawara Castle", -128, 164, 0); Sight("The gate in the lake", -360, -84, 180); Sight("Mount Fuji", 60, -108, 262); Sight("Hakone Shrine", -360, -104, 0); Sight("Hot spring inn", 330, -44, 0); Sight("Owakudani", 672, 322, 60); Sight("Pirate ship pier", 20, -100, 190); Sight("Cedar avenue", -30, -78, 270); Sight("Top of the pass", -776, 772, 190); Sight("First hairpin", -800, 176, 270); Sight("Lantern Street", -24, 100, 180);
            foreach (var r in Lake) L.Map.Add((L.R(r.xMin, r.yMin, r.xMax, r.yMax), Shapes.Hex("#7FA9BC"), 3)); Paint("#A9C48A", -1000, 170, -380, 872, 0); Paint("#D9CF9E", 624, 256, 864, 472);
        }

        protected override IEnumerator Sights()
        {
            Fuji(); yield return null; Beyond(); yield return null; yield return Shores(); Castle(); yield return null; Shrine(); yield return null; Avenue(); yield return null; Inn(); yield return null; Smoking(); yield return null; Harbor(); yield return null; Summit(); yield return null; Houses(); yield return null; yield return Rails(); yield return Forest();
        }

        // ---------- The mountain ----------

        /// The mountain past the west edge: nearly round, steeper toward the top, a hollow crater, snow that runs down in tongues.
        void Fuji()
        {
            const float CX = -1980, CZ = -300, R0 = 960, High = 560; const int n = 64, rings = 22; var k = new Kit { Chart = true }; var forest = M("#4E6848", 0.02f); var scree = M("#6E5A54", 0.02f); var dusk = M("#7E6A62", 0.02f); var snow = M("#F4F7FA", 0.12f); var hollow = M("#C9D2DA", 0.05f);
            float Wob(float a) => Mathf.Sin(a * 5 + 1) * 0.35f + Mathf.Sin(a * 11) * 0.3f + Mathf.Sin(a * 23 + 2) * 0.35f; float Y(float a, float r) { float t = 1 - r; float y = High * (0.22f * t + 0.78f * Mathf.Pow(t, 2.35f)); return y + Wob(a) * 13 * r * (1 - r) * 2.4f - (r < 0.055f ? (0.055f - r) * 620 : 0); }
            Vector3 A(int i, int j) { float a = i % n * Mathf.PI * 2 / n, t = j / (float)rings, r = 0.012f + Mathf.Pow(t, 1.35f) * 0.988f; return P(CX + Mathf.Cos(a) * r * R0, Y(a, r) - (j == rings ? 12 : 0), CZ + Mathf.Sin(a) * r * R0); }
            for (int i = 0; i < n; i++) for (int j = 0; j < rings; j++) { var p = A(i, j); var q = A(i, j + 1); var s = A(i + 1, j + 1); var t = A(i + 1, j); float a = (i + 0.5f) * Mathf.PI * 2 / n, y = (p.y + q.y) / 2, line = High * (0.5f + 0.1f * Wob(a)); var m = j < 2 && y < High * 0.93f ? hollow : y > line ? snow : y > High * (0.24f + 0.04f * Wob(a * 2)) ? (i + j) % 3 == 0 ? dusk : scree : forest; k.Quad(m, p, t, s, q, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Build(L.Root, "Mount Fuji", false, true);
        }

        /// Forested hills past the edges, so the view from the pass never ends in nothing.
        void Beyond()
        {
            var k = new Kit { Chart = true }; var a = M("#58754A", 0.02f); var b = M("#4C6844", 0.02f); var g = Ground; const float step = 125; float Y(float x, float z)
            {
                float cx = Mathf.Clamp(x, g.xMin, g.xMax), cz = Mathf.Clamp(z, g.yMin, g.yMax), d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)), edge = Hills(cx, cz) - 3; if (d < 1) return edge; float to = 70 + 60 * Mathf.Sin(x * 0.0031f + 1) * Mathf.Sin(z * 0.0027f) + 34 * Mathf.Sin(x * 0.009f + z * 0.006f) + d * 0.03f; float f = Mathf.Clamp01(1 - (new Vector2(x + 1980, z + 300).magnitude - 700) / 500); return Mathf.Lerp(Mathf.Lerp(edge, to, Soft(0, 420, d)), -2, f);
            }
            for (float x = g.xMin - 1500; x < g.xMax + 1500; x += step) for (float z = g.yMin - 1500; z < g.yMax + 1500; z += step) { if (x > g.xMin - 1 && x + step < g.xMax + 1 && z > g.yMin - 1 && z + step < g.yMax + 1) continue; Vector3 V(float u, float v) => P(u, Y(u, v), v); k.Quad(((int)(x / step) * 7 + (int)(z / step) * 3) % 3 == 0 ? b : a, V(x, z), V(x, z + step), V(x + step, z + step), V(x + step, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Build(L.Root, "Hills beyond", false, true);
        }

        // ---------- The lake ----------

        IEnumerator Shores()
        {
            foreach (var r in Lake) Sea(r, Ashi); yield return null; var d = new System.Random(77); bool Lakes(float x, float z) { foreach (var r in Lake) if (r.Contains(new Vector2(x, z))) return true; return false; } int made = 0;
            foreach (var r in Lake) for (int side = 0; side < 4; side++)
            {
                bool along = side < 2; float at = side == 0 ? r.yMin : side == 1 ? r.yMax : side == 2 ? r.xMin : r.xMax, a = along ? r.xMin : r.yMin, b = along ? r.xMax : r.yMax, o = side % 2 == 0 ? -1 : 1;
                for (float s = a; s < b - 0.1f; s += 8)
                {
                    float m = s + 4, x = along ? m : at, z = along ? at : m; if (Lakes(x + (along ? 0 : o), z + (along ? o : 0))) continue; var k = K(x, z); if (along) B(k, rock, s, s + 8, Ashi - 1, 0.03f, z - 0.6f, z + 0.6f); else B(k, rock, x - 0.6f, x + 0.6f, Ashi - 1, 0.03f, s, s + 8);
                    for (int i = 0; i < 3; i++) { float u = s + (float)d.NextDouble() * 8, off = -(float)d.NextDouble() * 3, rr = 0.6f + (float)d.NextDouble() * 1.3f, bx = along ? u : at + o * off, bz = along ? at + o * off : u; if (Mathf.Abs(bx + 360) < 6 || Mathf.Abs(bx - 20) < 6 || Mathf.Abs(bx + 130) < 9 || Mathf.Abs(bx + 96) < 6) continue; K(bx, bz).Dome(rock, P(bx, Ashi - rr * 0.3f, bz), rr, rr * (0.8f + (float)d.NextDouble() * 0.5f), 7, 3); } if (++made % 60 == 0) yield return null;
                }
            }
        }

        void Harbor()
        {
            // A long jetty for the ships, a short one for the rowing boats.
            void Jetty(float x, float z0, float z1, float half) { Pier("Pier", P(x, 0.1f, z0), P(x, 0.1f, z1), half); float lo = Mathf.Min(z0, z1), hi = Mathf.Max(z0, z1); for (float z = lo; z < hi; z += 0.5f) K(x, z).Box(wood, P(x, 0.04f, z + 0.25f), new Vector3(half * 2, 0.1f, 0.42f), 0, 1, true, true); for (float z = lo + 1; z < hi; z += 5) foreach (int e in new[] { -1, 1 }) K(x, z).Cyl(wood, P(x + e * half, Ashi - 1, z), 0.15f, 4.4f, 8); }
            Jetty(20, -119, -176, 2.6f); Jetty(-96, -119, -140, 1.5f); Jetty(-130, -361, -340, 1.6f); foreach (int e in new[] { -1, 1 }) for (float z = -174; z < -122; z += 6) K(20, z).Cyl(white, P(20 + e * 2.4f, 0.1f, z), 0.07f, 1, 6);
            TallShip(32, Ashi, -152, 180, "#8E2A22", "#C9A227", 46, 3); TallShip(-260, Ashi, -262, 70, "#1F4A3A", "#E9D9A8", 46, 3); TallShip(210, Ashi, -290, 300, "#22283A", "#C9A227", 40, 2);
            string[] c = { "#F4F4F0", "#D3171E", "#F2C230", "#1E4FA3", "#F0A8C0", "#2F8A6E" }; for (int i = 0; i < 6; i++) { int n = i; float x = -96 + (i % 2 == 0 ? -4 : 4), z = -124 - i / 2 * 6; Town.EuroThing(L, P(x, Ashi + 0.1f, z), 3, 2, (k, p) => Town.EuroRowboat(k, p, n * 9 - 20, c[n])); }
            // Swan boats: a white neck over a pedal boat for two.
            for (int i = 0; i < 4; i++) { float x = -78 + i * 9, z = -130 - i % 2 * 5, yaw = i * 37; Town.EuroThing(L, P(x, Ashi, z), 2.4f, 3, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float u, float y, float v) => p + q * new Vector3(u, y, v); var w = M("#F6F7F5", 0.5f); Town.EuroHull(k, p, q, w, w, 3.4f, 1.9f, 0.8f, 0.2f, 0.4f); k.Tube(w, A(0, 0.7f, 1.3f), A(0, 1.7f, 1.7f), 0.2f, 9, true, 0.15f); k.Tube(w, A(0, 1.7f, 1.7f), A(0, 2.3f, 1.35f), 0.15f, 9, true, 0.13f); k.Dome(w, A(0, 2.2f, 1.42f), 0.22f, 0.3f, 10, 4); k.Tube(M("#F08A1E", 0.4f), A(0, 2.34f, 1.6f), A(0, 2.26f, 1.95f), 0.09f, 7, true, 0.03f); foreach (int e in new[] { -1, 1 }) k.Dome(w, A(e * 0.8f, 0.7f, -0.6f), 0.5f, 0.7f, 9, 4); k.Box(M("#D9E6EC", 0.4f), A(0, 1.95f, -0.3f), new Vector3(1.7f, 0.08f, 1.5f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, A(e * 0.78f, 0.7f, -0.3f), A(e * 0.78f, 1.95f, -0.3f), 0.03f, 5); }); }
            // The ticket house, and the walk along the shore.
            { var s = At(44, -96, 180); var k = K(44, -92); s.Box(k, white, -5, 5, 0, 3.2f, 0, 6); s.Box(k, vermilion, -5.1f, 5.1f, 2.7f, 3.2f, -0.05f, 6.05f); Shoji(k, s.In(-2.6f, 0.9f, 0), 3, 1.6f); Shoji(k, s.In(2.6f, 0.9f, 0), 3, 1.6f); Irimoya(k, s.In(0, 3.2f, 3), 5, 3, 1.3f, 2.4f, tile, white, false); s.Solid(-5, 5, 0, 6); Letters(s.W(0, 2.95f, -0.12f), s.Yaw + 180, "海賊船 PIRATE SHIP", "#F6EBD2", 6, 0.42f); }
            K(0, -106).Ground(gravel, L.R(-340, -112, 240, -106), 0.02f, 0.3f); Lamps(-320, -104, 220, -104, 16); Benches(-300, -103.5f, 210, -103.5f, 14, 180); for (int i = 0; i < 12; i++) Trees(Town.EuroPlant.Cherry, 7, -290 + i * 47, -98 - i % 3 * 3); Stroll(-330, -109, -40, -109); Stroll(-20, -109, 230, -109); Vend(60, -100, 180, 0); Vend(61.4f, -100, 180, 1); Someone(16, 0.1f, -121, 180); Someone(-60, 0, -110, 170); Someone(70, 0, -110, 190);
            foreach (var (x, h) in new[] { (110f, "#D3171E"), (122f, "#1E4FA3"), (134f, "#2F8A4E") }) Booth(x, -98, 180, h);
        }

        // ---------- Town, castle, shrine ----------

        void Castle()
        {
            const float x0 = -222, x1 = -35, z0 = 162, z1 = 239.5f; K(-128, 200).Ground(gravel, L.R(-226, 158, -31, 243.5f), 0.012f, 0.3f); K(-128, 180).Ground(slabs, L.R(-131, 158, -125, 196), 0.026f, 0.5f);
            Rampart(x0, z0 + 1, -144, z0 + 1); Rampart(-112, z0 + 1, x1, z0 + 1); Rampart(x0, z1 - 1, x1, z1 - 1); Rampart(x0, z0 + 6, x0, z1 - 6); Rampart(x1, z0 + 6, x1, z1 - 6); Gatehouse(-128, z0 + 2); Keep(-150, 212, 13, 4, 7); Keep(-122, 220, 6.4f, 2, 5); foreach (var (x, z) in new[] { (x0 + 2, z0 + 3f), (x1 - 2, z0 + 3), (x0 + 2, z1 - 3), (x1 - 2, z1 - 3) }) Keep(x, z, 5, 2, 3.4f);
            for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Cherry, 7.5f, -210 + i * 8, 176 + i % 3 * 5); for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Cherry, 7.5f, -104 + i * 7.4f, 178 + i % 3 * 6); Trees(Town.EuroPlant.Pine, 9, -196, 226, -80, 226, -60, 218, -186, 200); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) StoneLamp(-128 + e * 4.4f, 172 + i * 6); Benches(-200, 190, -176, 190, 3, 0); Benches(-96, 200, -60, 200, 4, 0); Stroll(-128, 168, -128, 194); Stroll(-200, 194, -60, 196);
            // Someone in full armor stands by the gate for pictures.
            { var k = K(-118, 172); var p = P(-118, 0, 172); var arm = M("#8E1F1C", 0.5f); k.Tube(tar, p + new Vector3(-0.16f, 0, 0), p + new Vector3(-0.12f, 0.9f, 0), 0.12f, 8); k.Tube(tar, p + new Vector3(0.16f, 0, 0), p + new Vector3(0.12f, 0.9f, 0), 0.12f, 8); for (int i = 0; i < 5; i++) k.Cyl(i % 2 == 0 ? arm : tar, p + Vector3.up * (0.75f + i * 0.17f), 0.36f - i * 0.02f, 0.17f, 12, false); k.Dome(skin, p + Vector3.up * 1.6f, 0.13f, 0.26f, 9, 4); k.Dome(tar, p + Vector3.up * 1.74f, 0.2f, 0.18f, 12, 4); k.Cyl(tar, p + Vector3.up * 1.66f, 0.3f, 0.1f, 12, false, 0.5f, 0.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(gold, p + new Vector3(e * 0.04f, 1.84f, -0.16f), p + new Vector3(e * 0.24f, 2.16f, -0.18f), 0.03f, 6, true, 0.01f); k.Box(arm, p + new Vector3(e * 0.42f, 1.4f, 0), new Vector3(0.24f, 0.34f, 0.3f), Quaternion.Euler(0, 0, e * 14), Vector2.one, true, true); k.Tube(tar, p + new Vector3(e * 0.4f, 1.4f, 0), p + new Vector3(e * 0.44f, 0.9f, -0.12f), 0.075f, 7); } Solid(-118.4f, 171.7f, -117.6f, 172.3f); }
        }

        void Shrine()
        {
            const float X = -360; K(X, -90).Ground(slabs, L.R(X - 2.6f, -119, X + 2.6f, -66), 0.026f, 0.5f); K(X, -58).Ground(gravel, L.R(X - 24, -70, X + 24, -40), 0.014f, 0.3f);
            // The great gate in the water, on a stone foot, and a landing in front of it.
            { var k = K(X, -138); foreach (int e in new[] { -1, 1 }) { k.Cyl(stone, P(X + e * 6, Ashi - 1, -138), 1.5f, 1.8f, 12); k.Tube(vermilion, P(X + e * 6.02f, Ashi - 0.5f, -138), P(X + e * 6, 0, -138), 0.62f, 14); } Torii(k, At(X, -138, 0), 11, 13, vermilion); Letters(P(X, 11.3f, -138.4f), 180, "平和", "#E8C95A", 2, 0.9f); Letters(P(X, 11.3f, -137.6f), 0, "平和", "#E8C95A", 2, 0.9f); Pier("Landing", P(X, 0.1f, -118), P(X, 0.1f, -131), 2); B(k, stone, X - 2, X + 2, Ashi - 1, 0.1f, -131, -119); }
            Torii(K(X, -108), At(X, -108, 0), 5.4f, 6, vermilion); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) StoneLamp(X + e * 4, -103 + i * 6.4f);
            {
                var k = K(X, -54); var s = At(X, -64, 0); s.Box(k, stone, -11, 11, 0, 1.2f, 0, 16); for (int i = 0; i < 4; i++) s.Box(k, stone, -5, 5, 0, 1.2f - i * 0.3f, -i * 0.45f - 0.45f, -i * 0.45f); var d = new Abroad.Deck { Name = "Steps", Half = 4.8f }; d.P.Add(s.W(0, 0, -2.2f)); d.P.Add(s.W(0, 1.2f, -0.2f)); d.P.Add(s.W(0, 1.2f, 3.4f)); L.Decks.Add(d.Close()); s.Solid(-11, -5, 0, 16); s.Solid(5, 11, 0, 16); s.Solid(-5, 5, 4, 16);
                s.Box(k, vermilion, -9, 9, 0, 5.4f, 4, 15); s.Box(k, white, -8.9f, 8.9f, 1.4f, 4.6f, 3.94f, 4); s.Box(k, stone, -5, 5, 0, 1.18f, 0.3f, 4); for (int i = 0; i <= 6; i++) { float u = -9 + i * 3; k.Cyl(vermilion, s.W(u, 1.2f, 1.6f), 0.28f, 4.6f, 12); k.Cyl(vermilion, s.W(u, 1.2f, 3.9f), 0.28f, 4.6f, 12); if (i < 6) Shoji(k, s.In(u + 1.5f, 1.3f, 3.92f), 2.3f, 3.2f); } s.Box(k, vermilion, -9.6f, 9.6f, 5.3f, 5.8f, 1.3f, 1.9f); Irimoya(k, s.In(0, 5.8f, 8.4f), 9.4f, 7, 2, 5, copper, white, true); s.Box(k, wood, -1.4f, 1.4f, 1.2f, 2, 2.3f, 3.1f); k.Tube(M("#E9DFC4"), s.W(-3.2f, 5, 1.5f), s.W(3.2f, 5, 1.5f), 0.22f, 9); for (int i = 0; i < 5; i++) { float u = -2.4f + i * 1.2f; k.Quad(white, s.W(u - 0.16f, 4.1f, 1.42f), s.W(u - 0.16f, 4.8f, 1.42f), s.W(u + 0.16f, 4.8f, 1.42f), s.W(u + 0.16f, 4.1f, 1.42f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 7; i++) Trees(Town.EuroPlant.Spruce, 17, X + e * (9 + i % 2 * 5), -112 + i * 8); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) Trees(Town.EuroPlant.Spruce, 15, X + e * (28 + i * 6), -52 + i % 2 * 9); Stroll(X, -114, X, -68); Someone(X - 1, 0.1f, -122, 180); Someone(X + 1, 0.1f, -123, 190); { var k = K(X - 16, -62); for (int r = 0; r < 3; r++) { k.Tube(timber, P(X - 20, 0.7f + r * 0.6f, -62), P(X - 12, 0.7f + r * 0.6f, -62), 0.05f, 5); for (int i = 0; i < 15; i++) k.Box(M(i % 4 == 0 ? "#D8B98A" : "#C9A26E", 0.1f), P(X - 19.6f + i * 0.52f, 0.5f + r * 0.6f, -62.08f), new Vector3(0.34f, 0.26f, 0.03f)); } foreach (float x in new[] { X - 20f, X - 16f, X - 12f }) k.Cyl(timber, P(x, 0, -62), 0.08f, 2.2f, 7); Solid(X - 20.2f, -62.3f, X - 11.8f, -61.7f); }
        }

        /// Cedars four hundred years old on both sides of the old highway.
        void Avenue() { K(-190, -78).Ground(gravel, L.R(-344, -81, -20, -75), 0.022f, 0.3f); for (int i = 0; i < 34; i++) foreach (int e in new[] { -1, 1 }) Trees(Town.EuroPlant.Spruce, 19 + i * 7 % 5, -336 + i * 9.4f, -78 + e * 5.6f); Stroll(-330, -78, -30, -78); Stroll(-34, -77, -326, -77); for (int i = 0; i < 6; i++) StoneLamp(-310 + i * 54, -74.4f); }

        // ---------- Hot water ----------

        void Inn()
        {
            const float X = 330, Z = -26; var k = K(X, Z + 8); var s = At(X, Z, 0); var plaster = EuroTex.Stucco("#EDE3CC"); s.Box(k, stone, -16.6f, 16.6f, 0, 0.5f, 0, 15.6f); s.Box(k, plaster, -16, 16, 0, 4.3f, 1.2f, 15); s.Box(k, plaster, -13, 13, 5.2f, 8.4f, 2.6f, 13.4f); K(X, Z - 6).Ground(slabs, L.R(X - 4, -44, X + 4, Z), 0.03f, 0.5f);
            for (int i = 0; i <= 8; i++) { float u = -16 + i * 4; s.Box(k, timber, u - 0.14f, u + 0.14f, 0.5f, 4.3f, 1.05f, 1.25f); k.Cyl(timber, s.W(u, 0.5f, 0.2f), 0.13f, 3.8f, 8); if (i < 8 && i != 3 && i != 4) Shoji(k, s.In(u + 2, 0.6f, 1.2f), 3.4f, 2.8f); } for (int i = 0; i < 6; i++) { float u = -13 + (i + 0.5f) * 26 / 6; Shoji(k, s.In(u, 5.6f, 2.6f), 3.6f, 2.2f); s.Box(k, timber, u - 2.05f, u + 2.05f, 5.3f, 6.2f, 1.9f, 1.98f); s.In(0, 0, 0); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { Shoji(k, s.In(e * 16, 0.6f, 4 + i * 4, e < 0 ? 90 : -90), 3.2f, 2.8f); Shoji(k, s.In(e * 13, 5.6f, 4.6f + i * 3.4f, e < 0 ? 90 : -90), 2.8f, 2.2f); } var bk = s.In(0, 0, 15, 180); for (int i = 0; i < 7; i++) Shoji(k, bk.In(-13.6f + i * 4.5f, 0.6f, 0), 3.6f, 2.8f); bk = s.In(0, 0, 13.4f, 180); for (int i = 0; i < 6; i++) Shoji(k, bk.In(-10.8f + i * 4.3f, 5.6f, 0), 3.4f, 2.2f);
            Eave(k, s.In(0, 4.3f, 8), 16, 6.9f, 1.9f, 1, 13, 5.4f, tile, 0.5f); Irimoya(k, s.In(0, 8.4f, 8), 13, 5.4f, 1.7f, 4.4f, tile, white, false);
            // The way in: a deep blue curtain in three strips with the word for hot water on it.
            s.Box(k, dark, -3.8f, 3.8f, 0.5f, 3.6f, 1.1f, 1.2f); s.Box(k, warm, -3.4f, 3.4f, 0.6f, 3.3f, 1.06f, 1.1f); var blue = M("#1E3A6E", 0.05f); for (int i = 0; i < 3; i++) { s.Box(k, blue, -3.3f + i * 2.25f, -1.2f + i * 2.25f, 1.7f, 3.5f, 0.86f, 0.9f); Letters(s.W(-2.25f + i * 2.25f, 2.6f, 0.82f), s.Yaw + 180, i == 1 ? "ゆ" : i == 0 ? "湯" : "泉", "#F6F1E2", 1.3f, 1.2f); } s.Box(k, timber, -3.6f, 3.6f, 3.5f, 3.62f, 0.8f, 0.95f); foreach (int e in new[] { -1, 1 }) { Lantern(k, s.W(e * 4.6f, 2.9f, 0.1f), "#F4E4B8", 0.36f, 0.9f); Down(s.W(e * 5.6f, 2.5f, 0.98f), s.Yaw + 180, "温泉", "#2B2723", 0.6f); }
            s.Box(k, timber, -6, 6, 4.9f, 5.05f, -1.9f, -1.7f); Letters(s.W(0, 5, -1.6f), s.Yaw + 180, "芦ノ湯 ASHINOYU", "#E8C95A", 7, 0.7f); s.Solid(-16.6f, 16.6f, 0.1f, 15.6f); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) StoneLamp(X + e * 5.2f, -42 + i * 4.4f); Trees(Town.EuroPlant.Pine, 7, X - 13, -34, X + 13, -34, X - 22, -36, X + 22, -36); Trees(Town.EuroPlant.Cherry, 7, X - 9, -39, X + 9, -39);
            // Behind it, inside a bamboo fence: three pools in rock, one of them under a roof.
            void Fence(float ax, float az, float bx, float bz) { bool along = Mathf.Abs(bx - ax) > 1; float len = along ? bx - ax : bz - az; for (float a = 0; a < len; a += 0.16f) { float x = along ? ax + a : ax, z = along ? az : az + a; K(x, z).Cyl(bamboo, P(x, 0, z), 0.075f, 2.3f + (int)(a * 10) % 3 * 0.05f, 5, false); } for (int i = 0; i < 3; i++) K((ax + bx) / 2, (az + bz) / 2).Box(timber, P((ax + bx) / 2, 0.4f + i * 0.8f, (az + bz) / 2), along ? new Vector3(len, 0.08f, 0.22f) : new Vector3(0.22f, 0.08f, len)); if (along) Solid(ax, az - 0.15f, bx, az + 0.15f); else Solid(ax - 0.15f, az, ax + 0.15f, bz); }
            const float Y0 = 44; Fence(X - 40, Y0, X + 40, Y0); Fence(X - 40, -12, X - 40, Y0); Fence(X + 40, -12, X + 40, Y0); Fence(X - 40, -12, X - 22, -12); Fence(X + 22, -12, X + 40, -12); K(X, 16).Ground(gravel, L.R(X - 40, -10.4f, X + 40, Y0), 0.016f, 0.3f); var hot = EuroTex.Water("#7FB8B4");
            foreach (var (px, pz, r, sd) in new[] { (X - 22, 12f, 8.4f, 1), (X + 3, 24f, 9.6f, 2), (X + 25, 10f, 7f, 3) })
            {
                var pk = K(px, pz); pk.Disc(hot, P(px, 0.34f, pz), r - 0.4f, 28); int m = Mathf.RoundToInt(r * 5); for (int i = 0; i < m; i++) { float a = i * Mathf.PI * 2 / m, q = 0.5f + (i * 7 + sd) % 5 * 0.09f; if (i % 11 == 0) continue; pk.Dome(i % 3 == 0 ? stone : rock, P(px + Mathf.Cos(a) * r, -0.12f, pz + Mathf.Sin(a) * r), q + 0.15f, 0.5f + q * 0.5f, 7, 3); } SolidPoly(px, pz, r + 0.3f, 12, 0); Vents.Add((P(px, 0.4f, pz), 1)); for (int i = 0; i < 3; i++) { float a = i * 2.1f + sd; Someone(px + Mathf.Cos(a) * (r - 1.7f), -0.32f, pz + Mathf.Sin(a) * (r - 1.7f), 270 - a * Mathf.Rad2Deg, true); }
            }
            { var pk = K(X + 25, 10); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { pk.Cyl(timber, P(X + 25 + a * 7.6f, 0, 10 + b * 6.4f), 0.2f, 3.6f, 9); Solid(X + 25 + a * 7.6f - 0.25f, 10 + b * 6.4f - 0.25f, X + 25 + a * 7.6f + 0.25f, 10 + b * 6.4f + 0.25f); } Irimoya(pk, At(X + 25, 10, 0).In(0, 3.6f, 0), 7.8f, 6.6f, 1, 3, thatch, wood, false); }
            for (int i = 0; i < 70; i++) { float a = i * 2.4f, x = X - 34 + i * 13 % 70, z = 33 + i * 7 % 9 + Mathf.Sin(a); if (Mathf.Abs(x - X - 3) < 12 && z < 36) continue; float h = 6 + i % 5; var bk2 = K(x, z); bk2.Tube(bamboo, P(x, 0, z), P(x + Mathf.Sin(a) * 0.5f, h, z + Mathf.Cos(a) * 0.5f), 0.07f, 6, true, 0.03f); for (int j = 0; j < 4; j++) { float y = h * (0.55f + j * 0.12f); bk2.Dome(M(j % 2 == 0 ? "#6E9A3E" : "#86AE4C", 0.1f), P(x + Mathf.Sin(a + j * 1.7f) * 0.6f, y, z + Mathf.Cos(a + j * 1.7f) * 0.6f), 0.55f, 0.7f, 6, 2); } }
            StoneLamp(X - 8, 6); StoneLamp(X + 14, 0); House(284, -24, 306, -8, "minka", 2, 5201, 15, 1, false); House(354, -24, 376, -8, "minka", 2, 5202, 15, 4, false);
        }

        /// The valley that smokes: bare yellow ground, holes that hiss, eggs boiled black in them.
        void Smoking()
        {
            const float Y = Vale; var d = new System.Random(12); var yel = M("#D9C24A", 0.1f); var pale2 = M("#E6DFC6", 0.05f); var mud = M("#8E8A80", 0.3f);
            for (int i = 0; i < 26; i++)
            {
                float x = 716 + (float)d.NextDouble() * 136, z = 272 + (float)d.NextDouble() * 188, r = 1.6f + (float)d.NextDouble() * 3.4f; if (Mathf.Abs(z - 366) < 9) continue; var k = K(x, z); k.Dome(ash, P(x, Y - 0.3f, z), r * 1.6f, r * 0.55f, 14, 4); k.Dome(yel, P(x, Y - 0.05f, z), r * 0.95f, r * 0.55f, 12, 3); k.Dome(pale2, P(x, Y + r * 0.2f, z), r * 0.5f, r * 0.34f, 10, 3); k.Cyl(tar, P(x, Y + r * 0.5f, z), r * 0.16f, r * 0.08f, 9); SolidPoly(x, z, r * 1.3f, 10, 0); if (i % 2 == 0) Vents.Add((P(x, Y + r * 0.5f, z), 2.4f)); for (int j = 0; j < 5; j++) { float a = j * 1.3f + i, rr = r * 1.7f + j * 0.5f; k.Dome(j % 2 == 0 ? rock : ash, P(x + Mathf.Cos(a) * rr, Y - 0.1f, z + Mathf.Sin(a) * rr), 0.4f + j * 0.08f, 0.5f, 6, 2); }
            }
            // The boardwalk through it to the pool the eggs go into.
            const float W0 = 700, W1 = 832, WZ = 366; { for (float x = W0; x < W1; x += 0.5f) K(x, WZ).Box(wood, P(x + 0.25f, Y + 0.1f, WZ), new Vector3(0.44f, 0.12f, 3.4f), 0, 1, true, true); for (float x = W0; x <= W1; x += 3) foreach (int e in new[] { -1, 1 }) { var k = K(x, WZ); k.Cyl(timber, P(x, Y, WZ + e * 1.75f), 0.07f, 1.2f, 6); if (x < W1) foreach (float y in new[] { 0.65f, 1.12f }) k.Tube(timber, P(x, Y + y, WZ + e * 1.75f), P(x + 3, Y + y, WZ + e * 1.75f), 0.045f, 5); } foreach (int e in new[] { -1, 1 }) Solid(W0, WZ + e * 1.75f - 0.1f, W1, WZ + e * 1.75f + 0.1f); Pier("Boardwalk", P(W0 - 0.6f, Y + 0.16f, WZ), P(W1 + 2, Y + 0.16f, WZ), 1.65f); }
            { var k = K(844, WZ); k.Disc(mud, P(844, Y + 0.12f, WZ), 7, 24); k.Disc(EuroTex.Water("#8E9A96"), P(844, Y + 0.16f, WZ), 6.2f, 24); for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15; if (Mathf.Abs(Mathf.Cos(a) + 1) < 0.07f) continue; k.Dome(rock, P(844 + Mathf.Cos(a) * 6.9f, Y - 0.1f, WZ + Mathf.Sin(a) * 6.9f), 0.8f, 0.8f, 7, 3); } SolidPoly(844, WZ, 7, 12, 0); Vents.Add((P(843, Y + 0.2f, WZ), 3)); foreach (int e in new[] { -1, 1 }) { k.Block(steel, P(840, Y + 0.1f, WZ + e * 2.4f), new Vector3(1.2f, 0.9f, 1)); for (int i = 0; i < 12; i++) k.Dome(tar, P(839.6f + i % 4 * 0.26f, Y + 1, WZ + e * 2.4f - 0.3f + i / 4 * 0.28f), 0.1f, 0.2f, 7, 3); } }
            // The egg shop, and the egg everybody stands next to.
            House(656, 384, 680, 400, "minka", 2, 5301, 15, 0, true); { var k = K(690, 350); k.Cyl(stone, P(690, Y, 350), 1.5f, 0.6f, 14); k.Dome(tar, P(690, Y + 1.7f, 350), 1.1f, 1.7f, 18, 8); k.Dome(tar, P(690, Y + 1.7f, 350), 1.1f, -1.1f, 18, 6); Solid(688.8f, 348.8f, 691.2f, 351.2f); Letters(P(690, Y + 0.3f, 348.45f), 180, "大涌谷 OWAKUDANI", "#F6EBD2", 2.6f, 0.3f); } Someone(687, Y, 347.6f, 0); Vend(684, 383.6f, 0, 2); Vend(685.4f, 383.6f, 0, 3); K(664, 340).Ground(asphalt, L.R(630, 300, 700, 380), Y + 0.03f, 0.25f); for (int i = 0; i <= 8; i++) K(640 + i * 3, 302).Ground(white, L.R(636 + i * 3 - 0.06f, 301, 636 + i * 3 + 0.06f, 306), Y + 0.045f); foreach (int i in new[] { 1, 4, 6 }) { Town.EuroCar(L, P(634.5f + i * 3, Y, 303.6f), 0, i == 4 ? 1 : 0); Solid(633.6f + i * 3, 301.7f, 635.4f + i * 3, 305.5f); } Stroll(650, 372, 696, 366);
        }

        // ---------- The pass ----------

        void Summit()
        {
            var r = Pads[0].r; K(-796, 772).Ground(asphalt, L.R(r.xMin + 8, r.yMin + 8, r.xMax - 8, r.yMax - 8), Top + 0.03f, 0.25f); for (int i = 0; i <= 12; i++) K(-826 + i * 3.2f, 796).Ground(white, L.R(-832 + i * 3.2f - 0.06f, 790, -832 + i * 3.2f + 0.06f, 795.5f), Top + 0.045f);
            House(-846, 772, -834, 790, "minka", 2, 5401, 15, 2, true); for (int i = 0; i < 4; i++) Vend(-833.2f, 756 + i * 1.4f, -90, i); { var k = K(-760, 742); k.Block(rock, P(-756, Top, 750), new Vector3(1.6f, 2.6f, 0.9f)); Down(P(-756, Top + 1.5f, 749.5f), 180, "箱根峠", "#F6EBD2", 0.6f); Solid(-756.8f, 749.5f, -755.2f, 750.5f); }
            // Lamps, a rail toward the drop, benches turned to the mountain.
            foreach (var (x, z) in new[] { (-840f, 748f), (-800f, 800f), (-752f, 796f), (-744f, 760f) }) Town.EuroLamp(L, P(x, Top, z), 1, 0); for (float x = -846; x < -808; x += 2) { var k = K(x, 744); k.Cyl(white, P(x, Top, 744), 0.08f, 0.9f, 6); k.Box(white, P(x + 1, Top + 0.75f, 744), new Vector3(2, 0.3f, 0.08f)); } Solid(-846, 743.8f, -808, 744.2f); Someone(-801, Top, 787, 200); Someone(-805.6f, Top, 786.4f, 120); Someone(-804.4f, Top, 783.6f, 20); Someone(-816, Top, 788, 160); Someone(-818, Top, 787, 80); Someone(-826, Top, 786.5f, 190); Someone(-808, Top, 750, 240); Benches(-840, 747, -814, 747, 4, 180);
        }

        /// White rails wherever the ground falls away beside the road, arrows round the outside of the bends.
        IEnumerator Rails()
        {
            int made = 0; var red = M("#C8232C", 0.4f); foreach (var w in L.Ways)
            {
                if (w.Name != "Hakone Pass" && w.Name != "Owakudani Road") continue; float off = w.Width / 2 + 1.15f; const float step = 3; float H2(Vector2 q) => Height(q.x - OX, q.y - OZ); var last = new Vector3[2]; var had = new bool[2];
                for (float s = 24; s < w.Len - 24; s += step)
                {
                    var c = w.At(s, out var d); var o = new Vector2(d.y, -d.x); w.At(Mathf.Min(w.Len, s + 12), out var d1); float bend = Vector2.SignedAngle(d, d1); foreach (int e in new[] { -1, 1 })
                    {
                        // o points right; e = 1 is the right side.
                        bool drop = H2(c + o * e * 22) < H2(c) - 2.2f, outer = Mathf.Abs(bend) > 9 && Mathf.Sign(bend) == e; int side = e < 0 ? 0 : 1; if (!drop && !outer) { had[side] = false; continue; } var q = c + o * e * off; var p = new Vector3(q.x, H2(q), q.y); var k = K(q.x - OX, q.y - OZ); k.Cyl(white, p, 0.07f, 0.82f, 6);
                        var was = last[side]; if (had[side]) { var m = (p + was) / 2 + Vector3.up * 0.62f; var len = (p - was).magnitude; k.Box(white, m, new Vector3(0.07f, 0.34f, len + 0.05f), Quaternion.LookRotation(p - was), Vector2.one, true, true); for (int i = 0; i < 3; i++) { var g = Vector3.Lerp(was, p, (i + 0.5f) / 3); L.Solid(new Rect(g.x - 0.5f, g.z - 0.5f, 1, 1)); } }
                        if (outer && Mathf.RoundToInt(s / step) % 3 == 0) { var face = Quaternion.LookRotation(new Vector3(-o.x * e, 0, -o.y * e) - new Vector3(d.x, 0, d.y) * 0.5f); var at = p + Vector3.up * 1.35f - face * Vector3.forward * 0.25f; k.Box(red, at, new Vector3(0.9f, 0.9f, 0.05f), face, Vector2.one, true, true); foreach (int u in new[] { -1, 1 }) k.Box(white, at + face * new Vector3(0, u * 0.17f, 0.035f), new Vector3(0.5f, 0.13f, 0.02f), face * Quaternion.Euler(0, 0, u * e * 45), Vector2.one, true, true); k.Cyl(steel, p - face * Vector3.forward * 0.3f, 0.04f, 1.3f, 5); }
                        last[side] = p; had[side] = true;
                    }
                    if (++made % 60 == 0) yield return null;
                }
            }
            // A gate of lights over the foot of the pass.
            { var k = K(-262, 151); foreach (int e in new[] { -1, 1 }) { k.Cyl(steel, G(-262, 152 + e * 7), 0.2f, 7, 10); Solid(-262.3f, 151.7f + e * 7, -261.7f, 152.3f + e * 7); } B(k, M("#1F5A3E", 0.3f), -262.2f, -261.8f, 5, 7, 145, 159); foreach (int f in new[] { -1, 1 }) Letters(P(-262 + f * 0.24f, 6, 152), f > 0 ? -90 : 90, "箱根峠 HAKONE PASS", "#F6F7F9", 12, 1.1f); }
        }

        // ---------- Houses out of town, trees ----------

        void Houses()
        {
            // The glass house on the south shore, with the lake and the mountain in every window.
            House(-146, -412, -114, -394, "tokyo glass", 2, 5501, 15, 3, false); { var k = K(-130, -380); B(k, wood, -150, -110, 0, 0.09f, -393, -362); foreach (float x in new[] { -146f, -122f }) { Benches(x, -370, x + 8, -370, 2, 0); } Town.EuroCafe(L, P(-130, 0.09f, -382), 20, "#F2F0EA", false); Town.EuroCafe(L, P(-118, 0.09f, -380), 60, "#F2F0EA", false); Town.EuroThing(L, P(-134.5f, Ashi + 0.1f, -346), 3, 2, (kk, p) => Town.EuroRowboat(kk, p, 6, "#8E2A22")); Trees(Town.EuroPlant.Pine, 9, -156, -404, -104, -404, -158, -386, -102, -384); Trees(Town.EuroPlant.Cherry, 7, -154, -372, -106, -370); Parking(-108, -418, 3); }
            // An old farmhouse inn on the Tokaido, and its neighbors.
            House(588, -118, 612, -102, "minka", 2, 5502, 15, 0, false); Trees(Town.EuroPlant.Pine, 8, 580, -122, 620, -122, 578, -100, 624, -98); Trees(Town.EuroPlant.Cherry, 7, 594, -92, 608, -90); StoneLamp(596, -122); StoneLamp(604, -122); foreach (var (x, z, f) in new[] { (660f, -122f, 1), (700f, -190f, 2), (760f, -124f, 1), (820f, -186f, 2), (-420f, 34f, 1), (-480f, 44f, 1), (-300f, 6f, 1), (300f, -478f, 2), (40f, -478f, 2), (-300f, -472f, 2), (540f, -110f, 1) }) House(x, z, x + 15, z + 11, "minka", 2, 5600 + (int)x, 15, -1, false);
            // Tea terraces on the slope east of town.
            { var tea = M("#4F7A34", 0.05f); for (int r = 0; r < 11; r++) for (int i = 0; i < 52; i++) { float x = 350 + i * 3, z = 110 + r * 6.4f; if (NearWay(x, z, 6)) continue; K(x, z).Dome(tea, G(x, z) + Vector3.down * 0.15f, 1.9f, 1.05f, 7, 2); } for (int r = 0; r < 11; r++) for (int i = 0; i < 13; i++) { float x = 350 + i * 12, z = 110 + r * 6.4f; if (!NearWay(x, z, 6) && !NearWay(x + 6, z, 6)) Solid(x - 1.6f, z - 1.3f, x + 7.6f, z + 1.3f); } }
        }

        IEnumerator Forest()
        {
            var d = new System.Random(31); int made = 0; for (int i = 0; i < 2300; i++)
            {
                float x = -985 + (float)d.NextDouble() * 1970, z = -985 + (float)d.NextDouble() * 1840; var q = new Vector2(x, z); if (City.Contains(q) || Mathf.Abs(x - SX) < 100 && z > 400 || IsWet(Rect.MinMaxRect(x - 5, z - 5, x + 5, z + 5)) || z > -122 && z < 62 && x > -440 && x < 420 || z > -120 && z < 60 && Mathf.Abs(x - 600) < 50 || x > 340 && x < 520 && z > 100 && z < 186 || Mathf.Abs(x + 130) < 44 && z > -430 && z < -355 || x > 620 && x < 868 && z > 252 && z < 476 || Pads[0].r.Contains(q) || NearWay(x, z, 7) || L.Hit(new Vector2(OX + x, OZ + z))) continue;
                bool high = Height(x, z) > 60; int pick = d.Next(10); if (z > -430 && z < 100 && pick < 5) continue; var kind = pick < 6 ? Town.EuroPlant.Spruce : pick < 8 ? Town.EuroPlant.Linden : high ? Town.EuroPlant.Birch : Town.EuroPlant.Cherry; Trees(kind, pick < 6 ? 13 + pick : 9, x, z); if (++made % 60 == 0) yield return null;
            }
        }

        protected override void Spots()
        {
            Doors["fujihouse"] = FrontDoor(-130, -414, "富士見 FUJIMI", "#F2F0EA", "#15171B", true); Doors["hakoneryokan"] = FrontDoor(600, -120, "杉の家", "#F2E3B0", "#4A3020", true); Doors["biz-onsen"] = new Aurelia.DoorSpot { Door = P(330, 0.5f, -24.8f), Stand = P(330, 0, -27.4f), Face = 0, Ok = true };
            Counter("ramen", -24, 40, "SOBA & RAMEN 峠", "#F6EBD2", "#B3281E"); Counter("sushi", 60, 151, "SUSHI ODAWARA", "#1E3A6E", "#F2F0EA"); Counter("matcha", -80, 58, "お茶 TEA HOUSE", "#F2E3B0", "#1F5A3E"); Counter("izakaya", -24, 120, "居酒屋 LANTERN", "#F6EBD2", "#7A1F1C"); Counter("konbini", 92, 60, "KONBINI 24", "#F2F0EA", "#0E8A5A"); Counter("eggs", 668, 382, "黒たまご BLACK EGGS", "#F6EBD2", "#1C1D22"); Counter("matcha", -833, 781, "峠の茶屋 PASS TEA HOUSE", "#F2E3B0", "#4A3020");
        }
    }
}
