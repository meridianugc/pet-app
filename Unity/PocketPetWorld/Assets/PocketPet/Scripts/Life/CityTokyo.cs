using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Tokyo: the scramble crossing under its screens, the neon lanes behind the red gate, glass towers in the west, the
    /// palace behind its moat, the old temple with the giant lantern, the orange tower and the bridge over the bay.
    /// What it's put together from (roofs, gates, signs, lanterns) is in CityJapan.cs, the east and the woods in CityTokyoEast.cs.
    public partial class Tokyo : Japan
    {
        public override string Id => "tokyo"; public override string Name => "Tokyo";
        public override Vector2 Origin => new Vector2(-14000, -15800);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-480, -448, 480, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "レンタカー RENT-A-CAR"; protected override string AirPaint => "#1E3F8A";
        protected override string Look => "tokyo"; protected override string Grand => "tokyo glass";
        /// Glass towers in the west, dressed shop fronts in Ginza, signs on every floor round the crossing and in the electric town, wood and tile in the old quarter.
        protected override string LookAt(float x, float z) => x > 228 && z > 55 ? "minka" : x < -240 && z > 250 ? "tokyo tower" : x > -31 && x < 228 && z < -27 && z > -290 ? "tokyo glass" : x > 228 && z < -27 && z > -290 || x > -240 && x < -24 && z > -120 && z < 250 ? "tokyo neon" : Look;
        protected override (int, int) Floors(float x, float z) => LookAt(x, z) switch { "minka" => (2, 3), "tokyo tower" => (18, 38), "tokyo glass" => (7, 12), "tokyo neon" => (6, 9), _ => (5, 10) };
        const float Low = -3, SeaX = 744, RivS = -336, RivN = -296; protected override float WaterY(float x, float z) => Low;

        protected override string[] UpNames => new[] { "Koshu Road", "Yoyogi Street", "Meiji Avenue", "Center Street", "Sakurada Avenue", "Chuo Avenue", "Showa Avenue", "Kappabashi Street", "Sumida Avenue" };
        protected override string[] AcrossNames => new[] { "Meguro Avenue", "Riverside South", "Riverside North", "Shiba Street", "Ginza Avenue", "Dogenzaka", "Neon Lane", "Yasukuni Avenue", "Kagurazaka", "Yanaka Street", "Kasuga Avenue" };

        /// The screens round the crossing, for LifeTokyo.cs.
        public static readonly List<(Vector3 at, float yaw, float wide, float high)> Screens = new List<(Vector3, float, float, float)>();

        protected override void Plan()
        {
            Up(-473, 14, -353, 9, -240, 14, -133, 14, -24, 14, 92, 14, 228, 14, 350, 9, 473, 14); Across(-441, 14, -347, 14, -285, 14, -206, 9, -120, 14, -33, 14, 58, 9, 151, 14, 248, 9, 344, 9, 441, 14);
            Wet(-1000, RivS, SeaX, RivN); Wet(SeaX, -800, 1000, -200); Wet(SeaX, -200, 944, -40); Wet(SeaX, -40, 1000, 640);
            Wet(-456, -184, -256, -160); Wet(-456, 16, -256, 40); Wet(-456, -160, -432, 16); Wet(-280, -160, -256, 16); Wet(-400, 88, -320, 120);
            Take(-466, -201.5f, -247, 53.5f); Take(-466, 62.5f, -247, 144); foreach (var (a, b) in new[] { (-233f, -140f), (-126f, -31f) }) foreach (var (c, d) in new[] { (-113f, -40f), (-26f, 53.5f), (62.5f, 144f) }) Take(a, c, b, d);
            Take(-126, -278, -31, -127); Take(235, 62.5f, 345.5f, 243.5f); Take(354.5f, 62.5f, 466, 144); Take(-348.5f, 348.5f, -247, 434);
            District("Shibuya", -233, -113, -31, 53); District("Kabukicho", -233, 58, -31, 248); District("Shinjuku", -480, 248, -240, 448); District("Imperial Palace", -466, -201, -247, 53); District("Ueno Park", -466, 58, -247, 151); District("Shiba", -126, -285, -31, -120); District("Ginza", -31, -285, 228, -27); District("Akihabara", 228, -285, 480, -27); District("Asakusa", 228, 58, 354, 248); District("Ryogoku", 354, 58, 480, 151); District("Yanaka", 228, 248, 480, 448); District("Meguro", -480, -448, 480, -347); District("Marunouchi", -31, -27, 228, 151); District("Harajuku woods", -1000, -200, -480, 400); District("Toyosu", 480, 0, SeaX, 300); District("Odaiba", 944, -200, 1000, -40); District("Tokyo Bay", SeaX, -800, 1000, 640);
            Sight("Shibuya crossing", -133, -52, 0); Sight("Kabukicho gate", -78, 57, 0); Sight("The little bars", -78, 98, 0); Sight("Capsule tower", -140, 60, -40); Sight("Imperial Palace", -344, -198, 0); Sight("Ueno Park", -360, 68, 0); Sight("Tokyo Tower", -36, -272, -40); Sight("Ginza", 34, -120, 90); Sight("Akihabara", 345, -120, -90); Sight("The lantern gate", 290, 60, 0); Sight("The old temple", 290, 172, 0); Sight("Sumo hall", 410, 60, 0); Sight("Shinjuku towers", -240, 262, -50); Sight("City Hall", -298, 344, 0); Sight("The great shrine", -690, -33, -90); Sight("Fish market", 566, 37, 25); Sight("Rainbow Bridge", 720, -70, 130); Sight("Odaiba giant", 952, -100, 60);
            Road("Shuto Expressway", Town.WayCountry, 8, true, 92, -444, 92, -700, 60, -860, 50, -996); Road("Koshu Kaido", Town.WayCountry, 8, true, -476, 151, -560, 156, -760, 190, -994, 200); Road("Harumi Road", Town.WayCountry, 8, true, 476, 58, 540, 40, 600, 20, 700, -10, 732, -60); Road("Omotesando", Town.WayCountry, 6, false, -476, -33, -492, -33, -510, -33);
            L.Map.Add((L.R(SeaX, -800, 1000, 640), Shapes.Hex("#A9CFE4"), 3)); L.Map.Add((L.R(944, -200, 1000, -40), Shapes.Hex("#E4DCCB"), 4)); foreach (var (a, b, c, d) in new[] { (-432f, -160f, -280f, 16f), (-466f, 62.5f, -247f, 144f), (-1000f, -200f, -490f, 140f) }) Paint("#BFD3A2", a, b, c, d, 4);
        }

        protected override IEnumerator Sights()
        {
            var spans = new List<Rect>(); foreach (var (name, x, wide) in new (string, float, float)[] { (null, -473, 14), (null, -353, 9), ("Shin Bridge", -240, 14), (null, -133, 14), ("Eitai Bridge", -24, 14), (null, 92, 14), ("Azuma Bridge", 228, 14), (null, 350, 9), (null, 473, 14) }) spans.Add(Bridge(name, x, wide, RivS, RivN, Low, 3, x == 228 ? "#B8382C" : x == -24 ? "#5F7F9A" : "#B9B4AA")); River(-1000, SeaX, RivS, RivN, Low, spans, true); yield return null;
            Riverside(); yield return null; Scramble(); yield return null; Corners(); yield return null; Neons(); yield return null; Lanes(); yield return null; Capsules(); yield return null; Orange(); yield return null; Palace(); yield return null; Blossoms(); yield return null; CityHall(); yield return null;
            Temple(); yield return null; Sumo(); yield return null; Streetside(); yield return null; Shrine(); yield return null; yield return Market(); BayBridge(); yield return null; yield return Suburbs(); Giant(); yield return null;
        }

        protected override string TicketSign => "きっぷ TICKETS"; protected override string CafeSign => "お弁当 BENTO"; protected override float HallHigh => 15; protected override Material HallWall => redbrick; protected override Material HallTrim => cream;
        protected override string[] Posters => new[] { "HAKONE", "KYOTO", "OSAKA", "NARA", "HOKKAIDO", "OKINAWA", "NIKKO", "FUJI" };

        /// The old red-brick station: white stone bands, windows in three rows, a dark gable in the middle and a dome at each end.
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var s = At(x0, z, 0); float wide = x1 - x0; for (int i = 0; i < 24; i++) { float u = (i + 0.5f) * wide / 24; if (Mathf.Abs(u - wide / 2) < 9 || u < 13 || u > wide - 13) continue; Opening(k, s, u, 10, 1.7f, 3.6f, false, cream, dark, 0.3f); }
            foreach (float y in new[] { 9f, 9.7f, 14f, H }) s.Box(k, cream, 0, wide, y, y + 0.32f, -0.22f, 0); Town.EuroLedge(k, cream, s.W(0, H, 0), s.W(wide, H, 0), 0.9f, 0.8f); Town.EuroBalusters(k, cream, s.W(0, H + 0.9f, -0.2f), s.W(wide, H + 0.9f, -0.2f), 1);
            foreach (var (u, half) in new[] { (10f, 9.4f), (wide - 10f, 9.4f) })
            {
                s.Box(k, redbrick, u - half, u + half, 9, 20, -0.7f, half * 2 - 0.7f); foreach (float y in new[] { 9f, 11.5f, 15, 19 }) s.Box(k, cream, u - half - 0.15f, u + half + 0.15f, y, y + 0.4f, -0.9f, half * 2 - 0.5f); for (int i = -1; i <= 1; i++) { Opening(k, s.In(0, 0, -0.7f), u + i * 5, 12, 2.2f, 5.6f, false, cream, dark, 0.3f); } foreach (int e in new[] { -1, 1 }) foreach (float v in new[] { 0f, half * 2 - 1.4f }) { k.Cyl(redbrick, s.W(u + e * (half - 0.8f), 20, v), 1.1f, 2.6f, 8); k.Dome(slate, s.W(u + e * (half - 0.8f), 22.6f, v), 1.3f, 1.8f, 8, 4); }
                var c = s.W(u, 20, half - 0.7f); k.Cyl(redbrick, c, half * 0.86f, 3.4f, 8, false); for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4; k.Dome(cream, c + new Vector3(Mathf.Cos(a) * half * 0.8f, 1.7f, Mathf.Sin(a) * half * 0.8f), 1, 1, 8, 3); } k.Cyl(cream, c + Vector3.up * 3.4f, half * 0.92f, 0.5f, 8); Town.EuroDome(k, slate, copper, c + Vector3.up * 3.9f, half * 0.86f, half * 0.8f, 8, 1.6f, 16, 6);
            }
            s.Box(k, redbrick, wide / 2 - 8, wide / 2 + 8, 9, 20, -0.7f, 12); foreach (float y in new[] { 9f, 12, 16, 20 }) s.Box(k, cream, wide / 2 - 8.2f, wide / 2 + 8.2f, y, y + 0.4f, -0.9f, 12); for (int i = -1; i <= 1; i++) Opening(k, s.In(0, 0, -0.7f), wide / 2 + i * 5, 12.6f, 2.4f, 6, false, cream, dark, 0.3f); k.Gable(slate, redbrick, s.W(wide / 2, 20.4f, 5.6f), 12.6f, 16.4f, 6.4f, 90, 0.4f); { var c = s.In(wide / 2, 0, -0.72f); k.Tube(cream, c.W(0, 23.4f, 0), c.W(0, 23.4f, -0.2f), 1.5f, 24); k.Tube(dark, c.W(0, 23.4f, -0.2f), c.W(0, 24.4f, -0.24f), 0.07f, 4); k.Tube(dark, c.W(0, 23.4f, -0.2f), c.W(0.7f, 23, -0.24f), 0.07f, 4); }
            Letters(P(SX, 11.1f, z - 0.95f), 180, "東京駅 TOKYO STATION", "#FFF6E0", 15, 0.8f);
        }

        // ---------- The crossing ----------

        const float CX = -133, CZ = -33;
        /// White bars from every corner to every other, all six ways over.
        void Scramble()
        {
            var k = K(CX, CZ); var line = M("#ECEEF0", 0.3f); k.Ground(asphalt, L.R(CX - 7, CZ - 7, CX + 7, CZ + 7), 0.016f, 0.25f);
            void Way(Vector2 a, Vector2 b, float wide, float y) { var d = b - a; float len = d.magnitude; d /= len; var side = new Vector2(-d.y, d.x) * wide / 2; for (float t = 0.25f; t < len - 0.4f; t += 0.95f) { var p = a + d * t; var q = p + d * 0.48f; k.Quad(line, P(p.x + side.x, y, p.y + side.y), P(q.x + side.x, y, q.y + side.y), P(q.x - side.x, y, q.y - side.y), P(p.x - side.x, y, p.y - side.y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            foreach (int e in new[] { -1, 1 }) { Way(new Vector2(CX - 5.6f, CZ + e * 9), new Vector2(CX + 5.6f, CZ + e * 9), 4, 0.1f - 0.07f); Way(new Vector2(CX + e * 9, CZ - 5.6f), new Vector2(CX + e * 9, CZ + 5.6f), 4, 0.1f - 0.07f); } Way(new Vector2(CX - 6.4f, CZ - 6.4f), new Vector2(CX + 6.4f, CZ + 6.4f), 3.4f, 0.034f); Way(new Vector2(CX - 6.4f, CZ + 6.4f), new Vector2(CX + 6.4f, CZ - 6.4f), 3.4f, 0.038f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                // Lights on every corner: cars, walkers, a street sign and a clock.
                float x = CX + a * 7.6f, z = CZ + b * 7.6f; k.Cyl(steel, P(x, 0, z), 0.09f, 6.2f, 8); k.Tube(steel, P(x, 5.9f, z), P(x - a * 3.6f, 5.9f, z), 0.06f, 6); k.Box(M("#E8ECEE", 0.4f), P(x - a * 2.7f, 5.9f, z), new Vector3(1.3f, 0.42f, 0.3f), 0, 1, true, true); for (int i = 0; i < 3; i++) foreach (int o in new[] { -1, 1 }) k.Tube(i == 0 ? Shapes.Glow(Shapes.Hex("#29C7A0")) : i == 1 ? M("#6E5A1E") : M("#5E1F1C"), P(x - a * (2.3f + i * 0.4f), 5.9f, z), P(x - a * (2.3f + i * 0.4f), 5.9f, z + o * 0.18f), 0.14f, 10);
                foreach (int o in new[] { 0, 1 }) { var c = o == 0 ? P(x - a * 0.2f, 2.7f, z) : P(x, 2.7f, z - b * 0.2f); k.Box(M("#D9DDE0", 0.4f), c, new Vector3(0.34f, 0.7f, 0.34f), 0, 1, true, true); k.Box(Shapes.Glow(Shapes.Hex("#2FD08A")), c + new Vector3(0, -0.15f, 0), new Vector3(0.36f, 0.24f, 0.36f)); k.Box(Shapes.Glow(Shapes.Hex("#6A1A1A")), c + new Vector3(0, 0.17f, 0), new Vector3(0.36f, 0.22f, 0.36f)); } Solid(x - 0.12f, z - 0.12f, x + 0.12f, z + 0.12f);
            }
            for (int i = 0; i < 6; i++) { float a = i * 1.047f; Stroll(CX - Mathf.Cos(a) * 26, CZ - Mathf.Sin(a) * 9, CX + Mathf.Cos(a) * 26, CZ + Mathf.Sin(a) * 9); } Stroll(CX - 9, CZ - 8.8f, CX + 9, CZ - 8.8f); Stroll(CX - 9, CZ + 8.8f, CX + 9, CZ + 8.8f); Stroll(CX - 8.8f, CZ - 60, CX - 8.8f, CZ + 60); Stroll(CX + 8.8f, CZ - 60, CX + 8.8f, CZ + 60);
        }

        /// A screen on a wall: its frame here, the pictures come from LifeTokyo.cs.
        void Screen(Kit k, Site s, float u, float y, float wide, float high) { s.Box(k, tar, u - wide / 2 - 0.4f, u + wide / 2 + 0.4f, y - 0.4f, y + high + 0.4f, -0.9f, 0); s.Box(k, tar, u - wide / 2, u + wide / 2, y, y + high, -1, -0.8f); Screens.Add((s.W(u, y + high / 2, -1.02f), s.Yaw + 180, wide, high)); }

        /// The four corners of the crossing: the silver drum, the glass front with its screens, the square with the faithful dog, and the discount palace.
        void Corners()
        {
            Screens.Clear(); foreach (var (a, b) in new[] { (-233f, -140f), (-126f, -31f) }) foreach (var (c, d) in new[] { (-113f, -40f), (-26f, 53.5f) }) Walk(a, c, b, d);
            // Northeast: the silver drum.
            {
                const float x = -111.5f, z = -11.5f, r = 11.6f, H = 40; var k = K(x, z); k.Cyl(pane, P(x, 0, z), r - 0.3f, 5.6f, 32, false); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Tube(steel, P(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r), P(x + Mathf.Cos(a) * r, 5.6f, z + Mathf.Sin(a) * r), 0.16f, 6, false); } k.Cyl(silver, P(x, 5.4f, z), r, H - 5.4f, 40); for (float y = 5.4f; y <= H; y += 2.9f) k.Cyl(steel, P(x, y, z), r + 0.12f, 0.14f, 40); for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16; k.Tube(steel, P(x + Mathf.Cos(a) * (r + 0.02f), 5.4f, z + Mathf.Sin(a) * (r + 0.02f)), P(x + Mathf.Cos(a) * (r + 0.02f), H, z + Mathf.Sin(a) * (r + 0.02f)), 0.05f, 4, false); }
                k.Cyl(M("#D41F6E", 0.4f), P(x, H, z), r * 0.72f, 5.5f, 32); k.Cyl(steel, P(x, H + 5.5f, z), r * 0.75f, 0.4f, 32); Solid(x - r, z - 5, x + r, z + 5); Solid(x - 5, z - r, x + 5, z + r); Solid(x - 8.4f, z - 8.4f, x + 8.4f, z + 8.4f);
                var s = new Site(L, P(x, 0, z), 45); s.Box(k, tar, -2.8f, 2.8f, 9, 33, -r - 0.7f, -r + 0.6f); foreach (var (t, y) in new[] { ("シ", 27f), ("ブ", 19.5f), ("ヤ", 12f) }) Letters(s.W(0, y + 1, -r - 0.75f), s.Yaw + 180, t, "#FF4FA0", 5, 6); s.Box(k, Shapes.Glow(Shapes.Hex("#FF4FA0")), -3, 3, 8.6f, 8.9f, -r - 0.8f, -r + 0.5f); s.Box(k, Shapes.Glow(Shapes.Hex("#FF4FA0")), -3, 3, 33.1f, 33.4f, -r - 0.8f, -r + 0.5f);
                var top = High(x - 7.6f, z - 7.6f, x + 7.6f, z + 7.6f, H + 0.05f, 1); Rooftops.Block(top, x + L.Origin.x, z + L.Origin.y, 10, 10); House(-97.4f, -23.4f, -64, -6, "tokyo neon", 8, 301, 15); House(-64, -23.4f, -33.6f, -6, "tokyo glass", 10, 302, 15); House(-123.4f, 6, -108, 50.9f, "tokyo neon", 7, 303, 15); House(-108, 32, -70, 50.9f, "tokyo neon", 9, 304, 15); House(-70, 32, -33.6f, 50.9f, "tokyo", 8, 305, 15); House(-52, 0, -33.6f, 28, "tokyo", 6, 306, 15); K(-80, 15).Ground(slabs, L.R(-107, -5, -53, 31), 0.03f, 0.5f); Trees(Town.EuroPlant.Cherry, 6, -96, 4, -80, 14, -64, 22, -96, 24); Benches(-90, 10, -66, 10, 3, 0); foreach (float bx in new[] { -90f, -74f }) Bikes(bx, 26);
            }
            // Northwest: eight floors of glass, three screens one over the other and the coffee shop you watch the crossing from.
            {
                const float x0 = -172, x1 = -142.6f, z0 = -23.4f, z1 = 4, H = 44; var k = K(-157, -10); B(k, pane, x0, x1, 0, H, z0, z1); for (float y = 5.4f; y < H; y += 4.3f) B(k, silver, x0 - 0.15f, x1 + 0.15f, y, y + 0.9f, z0 - 0.15f, z1 + 0.15f); for (float x = x0; x <= x1 + 0.1f; x += 2.94f) B(k, steel, x - 0.07f, x + 0.07f, 0, H, z0 - 0.2f, z0); for (float z = z0; z <= z1 + 0.1f; z += 3.04f) foreach (float x in new[] { x0 - 0.1f, x1 + 0.1f }) B(k, steel, x - 0.1f, x + 0.1f, 0, H, z - 0.07f, z + 0.07f); Solid(x0, z0, x1, z1);
                Screen(k, At(x0, z0, 0), 14.7f, 12, 20, 11); Screen(k, At(x1, z0, -90), 13.7f, 12, 19, 11); Screen(k, At(x0, z0, 0), 14.7f, 28, 22, 12); { var s = At(x0, z0, 0); s.Box(k, warm, 1, 28.4f, 5.6f, 8.8f, -0.12f, 0); for (int i = 0; i < 9; i++) { s.Box(k, dark, 2.2f + i * 3, 2.7f + i * 3, 6, 7.3f, -0.18f, -0.1f); k.Dome(skin, s.W(2.45f + i * 3, 7.3f, -0.16f), 0.2f, 0.4f, 7, 3); } s.Box(k, tar, 0, 29.4f, 4.2f, 5.4f, -1.6f, 0); Letters(s.W(14.7f, 4.8f, -1.65f), 180, "STARLING COFFEE · 本とコーヒー", "#F6EBD2", 20, 0.8f); }
                var top = High(x0, z0, x1, z1, H + 0.05f, 1.1f); B(k, silver, x0, x1, H, H + 0.04f, z0, z1); foreach (var (x, z) in new[] { (-164f, -4f), (-152f, -4f) }) { B(k, steel, x - 3, x + 3, H, H + 2.6f, z - 2, z + 2); Rooftops.Block(top, x + L.Origin.x, z + L.Origin.y, 6, 4); } Ladder(-160, z1, 180, H + 0.05f, top); House(-204, -23.4f, -172.2f, -7, "tokyo neon", 9, 311, 15); House(-230.4f, -23.4f, -204, -7, "tokyo glass", 11, 312, 15); House(-160, 12, -142.6f, 50.9f, "tokyo neon", 8, 313, 15); House(-198, 34, -160.2f, 50.9f, "tokyo neon", 7, 314, 15); House(-230.4f, 34, -198, 50.9f, "tokyo", 9, 315, 15); House(-230.4f, -6, -214, 33, "tokyo", 7, 316, 15); K(-190, 15).Ground(asphalt, L.R(-213, -6, -161, 33), 0.03f, 0.25f); Parking(-205, 2, 4); Parking(-205, 20, 4);
            }
            // Southeast: the square with the dog who waited, an old green train car to sit in, trees and the way into the station shops.
            {
                Piazza(-126, -84, -88, -40, 6, "#A7A29A", "#D8D3C8"); var k = K(-107, -62); var bronze = M("#6E5638", 0.6f); k.Block(stone, P(-107, 0, -60), new Vector3(1.7f, 1.6f, 2.3f)); Dog(k, P(-107, 1.6f, -60), 0, bronze); Solid(-107.9f, -61.2f, -106.1f, -58.8f); Letters(P(-107, 0.9f, -61.2f), 180, "忠犬", "#F2E3B0", 1.4f, 0.6f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Town.EuroTree(L, P(-107 + Mathf.Cos(a) * 3, -60 + Mathf.Sin(a) * 3), Town.EuroPlant.Flowers, 0.5f); }
                var gr = M("#3E8E4E", 0.5f); { var s = At(-122, -48, 0); s.Box(k, gr, 0, 11, 0.7f, 1.7f, 0, 2.6f); s.Box(k, gr, 0, 11, 2.7f, 3.3f, 0, 2.6f); s.Box(k, pane, 0.2f, 10.8f, 1.7f, 2.7f, 0.05f, 2.55f); for (int i = 0; i <= 8; i++) s.Box(k, gr, i * 1.35f, i * 1.35f + 0.2f, 1.7f, 2.7f, -0.02f, 2.62f); s.Box(k, silver, -0.1f, 11.1f, 3.3f, 3.6f, -0.1f, 2.7f); s.Box(k, tar, 0.4f, 10.6f, 0, 0.7f, 0.3f, 2.3f); s.Box(k, dark, 2.6f, 3.7f, 0.7f, 2.7f, -0.05f, 0); s.Box(k, dark, 7.3f, 8.4f, 0.7f, 2.7f, -0.05f, 0); s.Solid(0, 11, 0, 2.6f); }
                Trees(Town.EuroPlant.Cherry, 7, -121, -76, -95, -76, -94, -48, -112, -78); Benches(-118, -66, -118, -54, 2, 90); Benches(-97, -66, -97, -54, 2, -90); for (int i = 0; i < 5; i++) Someone(-104 + i * 1.6f, 0.02f, -51 - i % 2 * 1.4f, i * 70); Lamps(-124, -82, -90, -82, 3);
                House(-86, -66, -33.6f, -42.6f, "tokyo glass", 9, 321, 15); House(-123.4f, -110.4f, -88, -88, "tokyo neon", 8, 322, 15); House(-88, -110.4f, -56, -92, "tokyo", 9, 323, 15); House(-56, -110.4f, -33.6f, -70, "tokyo glass", 12, 324, 15); K(-72, -79).Ground(slabs, L.R(-88, -92, -56, -66), 0.03f, 0.5f); Trees(Town.EuroPlant.Birch, 6, -80, -80, -66, -80); var w = At(-86, -42.6f, 90); w.Box(K(-87, -54), tar, 1, 22.4f, 4.4f, 5.8f, -1.2f, 0); Letters(w.W(11.7f, 5.1f, -1.25f), -90, "渋谷駅 SHIBUYA STATION", "#FFFFFF", 17, 0.9f); Screen(K(-87, -54), w, 11.7f, 13, 16, 9.5f);
            }
            // Southwest: the yellow discount palace with a tank of fish in the window and a wheel of lights on the roof.
            {
                House(-168, -66, -142.6f, -42.6f, "tokyo neon", 9, 331, 15); var s = At(-168, -42.6f, 180); var k = K(-155, -42); var n = At(-142.6f, -42.6f, 180); n.Box(k, tar, 1.6f, 23.8f, 5.4f, 11.6f, -0.7f, 0); Board(k, n.In(12.7f, 5.8f, -0.72f), 0, 21.6f, 5.4f); var e = At(-142.6f, -66, -90); e.Box(k, tar, 1.4f, 22, 5.4f, 11.2f, -0.7f, 0); Board(k, e.In(11.7f, 5.7f, -0.72f), 0, 20, 5); Screen(k, n, 12.7f, 15, 18, 10.5f);
                { float y = 9 * 3.4f + 2; var c = P(-155, y + 9, -54); var rim = M("#E8ECEE", 0.5f); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; Vector3 E(float t, float r) => c + new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, 0); foreach (float o in new[] { -0.6f, 0.6f }) k.Tube(rim, E(a, 9) + Vector3.forward * o, E(b, 9) + Vector3.forward * o, 0.12f, 5, false); if (i % 2 == 0) { k.Tube(rim, c, E(a, 9), 0.05f, 4, false); k.Dome(Shapes.Glow(Shapes.Hex(i % 4 == 0 ? "#FFE24A" : "#FF4FA0")), E(a, 9.2f), 0.5f, 0.9f, 8, 4); } } foreach (int o in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(rim, c + new Vector3(0, 0, o * 0.8f), c + new Vector3(b * 5, -9, o * 1.4f), 0.2f, 6); }
                House(-204, -58, -168.2f, -42.6f, "tokyo neon", 7, 332, 15); House(-230.4f, -58, -204, -42.6f, "tokyo", 8, 333, 15); House(-230.4f, -110.4f, -196, -94, "tokyo", 9, 334, 15); House(-196, -110.4f, -142.6f, -94, "tokyo neon", 8, 335, 15); House(-230.4f, -94, -214, -58, "tokyo", 6, 336, 15); House(-160, -94, -142.6f, -66.2f, "tokyo neon", 7, 337, 15); K(-187, -76).Ground(slabs, L.R(-214, -94, -160, -58), 0.03f, 0.5f); Trees(Town.EuroPlant.Cherry, 6, -204, -86, -188, -76, -172, -68); Benches(-200, -72, -176, -72, 3, 0); Bikes(-180, -90);
            }
        }

        /// Signs that stick out over the walks, floor over floor, wherever the houses carry them.
        void Neons()
        {
            foreach (var (x0, z0, x1, z1, sides, from) in new[] {
                (-233f, -26f, -140f, 53.5f, 15, 4.6f), (-126f, -26f, -31f, 53.5f, 15, 4.6f), (-233f, -113f, -140f, -40f, 15, 4.6f), (-126f, -113f, -88f, -88f, 1, 4.6f), (-233f, 62.5f, -140f, 144f, 15, 4.6f), (-126f, 62.5f, -31f, 144f, 15, 4.6f), (-233f, 158f, -140f, 243.5f, 15, 4.6f), (-126f, 158f, -31f, 243.5f, 7, 4.6f),
                (235f, -113f, 345.5f, -40f, 15, 4.6f), (354.5f, -113f, 466f, -40f, 7, 4.6f), (235f, -201.5f, 345.5f, -127f, 15, 4.6f), (354.5f, -201.5f, 466f, -127f, 7, 4.6f), (-17f, -113f, 85f, -40f, 1, 5f), (99f, -113f, 221f, -40f, 1, 5f), (-233f, -201.5f, -140f, -127f, 8, 4.6f), (-17f, 62.5f, 85f, 144f, 4, 4.6f) })
                Signs(x0 + 2.6f, z0 + 2.6f, x1 - 2.6f, z1 - 2.6f, sides, from);
        }

        // ---------- Behind the red gate ----------

        void Lanes()
        {
            foreach (var (a, b) in new[] { (-126f, -31f), (-233f, -140f) }) Walk(a, 62.5f, b, 144); var k = K(-78, 64);
            // The gate over the way in: red letters in a ring of bulbs.
            { var s = At(-78, 63.4f, 0); var red = M("#B3140F", 0.4f); foreach (int e in new[] { -1, 1 }) { s.Box(k, red, e * 4.4f - 0.45f, e * 4.4f + 0.45f, 0, 8.6f, -0.45f, 0.45f); s.Solid(e * 4.4f - 0.45f, e * 4.4f + 0.45f, -0.45f, 0.45f); } s.Box(k, red, -5.2f, 5.2f, 6, 9.4f, -0.5f, 0.5f); s.Box(k, tar, -4.8f, 4.8f, 6.3f, 9.1f, -0.56f, 0.56f); foreach (int f in new[] { 0, 1 }) { var g = s.In(0, 0, 0, f * 180); Letters(g.W(0, 7.7f, -0.62f), g.Yaw + 180, "歌舞伎町一番街", "#FF5A36", 9, 1.5f); for (int i = 0; i <= 22; i++) foreach (float y in new[] { 6.15f, 9.25f }) k.Dome(warm, g.W(-5 + i * 0.4545f, y, -0.6f), 0.09f, 0.14f, 6, 2); } }
            K(-78, 103).Ground(slabs, L.R(-81, 62, -75, 144.5f), 0.03f, 0.5f); foreach (float z in new[] { 103f, 121f }) K(-78, z).Ground(slabs, L.R(-123.4f, z - 1.8f, -33.6f, z + 1.8f), 0.034f, 0.5f);
            foreach (var (x0, x1, sd) in new[] { (-123.4f, -102f, 401), (-102f, -81.4f, 402), (-74.6f, -54f, 403), (-54f, -33.6f, 404) }) { House(x0, 65.1f, x1, 83, "tokyo neon", 6 + sd % 3, sd, 15); House(x0, 126, x1, 141.4f, "tokyo neon", 7 + sd % 2, sd + 10, 15); }
            // The little bars: two floors, one room each, a lantern and a stool out front.
            int n = 0; foreach (var (z0, z1) in new[] { (84.4f, 93f), (93f, 101f), (105f, 112f), (112f, 119f), (123f, 126f) }) { if (z1 - z0 < 5) continue; bool north = z0 is 93f or 112f; foreach (var (a, b) in new[] { (-123f, -81.4f), (-74.6f, -33.8f) }) for (float x = a; x < b - 3; x += 5.94f) { float e = Mathf.Min(b, x + 5.94f); House(x, z0, e - 0.02f, z1, "minka", 2, 420 + n, 15, n % 8, false); if (north) { var s = At(e, z1, 180); Lantern(K(x, z1), s.W(1.1f, 2.4f, -0.5f), n % 3 == 0 ? "#F4EBD8" : "#D8301F", 0.26f, 0.62f); if (n % 2 == 0) Small(K(x, z1), s.In(3.6f, 2.5f, -0.7f), n); if (n % 4 == 1) { var g = K(x, z1 + 1); g.Cyl(wood, s.W(4.6f, 0, -0.8f), 0.2f, 0.6f, 8); s.Solid(4.4f, 4.8f, -1, -0.6f); } } else if (z0 is 105f) { var s = At(x, z0, 0); Lantern(K(x, z0), s.W(1.1f, 2.4f, -0.5f), n % 3 == 1 ? "#F4EBD8" : "#D8301F", 0.26f, 0.62f); if (n % 2 == 1) Small(K(x, z0), s.In(3.6f, 2.5f, -0.7f), n + 5); } n++; } }
            for (int i = 0; i < 9; i++) { float z = 67 + i * 8.6f; Wire(k, P(-81.2f, 5.2f, z), P(-74.8f, 5.2f, z), 0.4f); for (int j = 0; j < 4; j++) Lantern(k, P(-80 + j * 1.4f, 4.95f - (j is 1 or 2 ? 0.32f : 0.1f), z), "#D8301F", 0.2f, 0.42f); }
            Stroll(-78, 52, -78, 143); Stroll(-122, 103, -34, 103); Stroll(-122, 121, -34, 121); foreach (var (x, z, yaw) in new[] { (-81.2f, 90f, 90f), (-74.8f, 112f, -90f), (-60f, 66f, 0f) }) Vend(x, z, yaw, (int)x);
        }

        /// The tower of rooms like washing machines: two shafts hung with white boxes, each with one round window.
        void Capsules()
        {
            var k = K(-156, 78); var box = M("#E9E8E2", 0.35f); var rim = M("#B9B8B2", 0.4f); var core = PocketPet.Look.Concrete(1); int n = 0;
            foreach (var (cx, cz, floors) in new[] { (-151.5f, 74f, 13), (-162.6f, 82f, 11) })
            {
                B(k, core, cx - 2.6f, cx + 2.6f, 0, 5.4f + floors * 2.75f + 3, cz - 2.6f, cz + 2.6f); k.Cyl(rim, P(cx, 5.4f + floors * 2.75f + 3, cz), 1.6f, 2.4f, 14); for (int f = 0; f < floors; f++) for (int side = 0; side < 4; side++) for (int j = 0; j < 2; j++)
                {
                    if ((n++ * 7 + side) % 13 == 0) continue; var s = new Site(L, P(cx, 5.4f + f * 2.75f + (side % 2) * 0.35f, cz), side * 90); float u = (j - 0.5f) * 2.75f, reach = 5.3f + (n % 3) * 0.28f; s.Box(k, box, u - 1.3f, u + 1.3f, 0, 2.5f, -reach, -2.6f); k.Tube(rim, s.W(u, 1.3f, -reach), s.W(u, 1.3f, -reach - 0.12f), 0.82f, 18); k.Tube(n % 5 == 0 ? warm : Paned, s.W(u, 1.3f, -reach - 0.1f), s.W(u, 1.3f, -reach - 0.15f), 0.68f, 18);
                }
                Solid(cx - 5.6f, cz - 5.6f, cx + 5.6f, cz + 5.6f);
            }
            House(-168.6f, 65.1f, -142.6f, 87.8f, "tokyo", 1, 451, 15); Letters(P(-157, 4.55f, 64.4f), 180, "カプセル HOTEL COCOON", "#0A2A3A", 11, 0.8f); { var top = High(-154.1f, 71.4f, -148.9f, 76.6f, 5.4f + 13 * 2.75f + 3.05f, 0.9f); Rooftops.Block(top, -151.5f + L.Origin.x, 74 + L.Origin.y, 3.2f, 3.2f); }
            House(-200, 65.1f, -168.8f, 82, "tokyo neon", 8, 452, 15); House(-230.4f, 65.1f, -200, 82, "tokyo neon", 7, 453, 15); House(-230.4f, 82, -214, 124, "tokyo", 8, 454, 15); House(-230.4f, 124, -196, 141.4f, "tokyo neon", 9, 455, 15); House(-196, 124, -160, 141.4f, "tokyo neon", 7, 456, 15); House(-160, 94, -142.6f, 141.4f, "tokyo neon", 8, 457, 15); K(-187, 105).Ground(asphalt, L.R(-214, 82, -160, 124), 0.03f, 0.25f); Parking(-206, 90, 5); Parking(-206, 112, 5); Vend(-172, 93, 90, 5);
        }

        // ---------- The orange tower ----------

        const float TX = -78, TZ = -202; public const float TowerDeck = 88;
        public static Vector3 TowerFoot => new Vector3(-14000 + TX, 0, -15800 + TZ);
        static float Wide(float y) => y < 88 ? Mathf.Lerp(29, 7.4f, Mathf.Pow(y / 88, 0.62f)) : Mathf.Lerp(7.4f, 1.1f, Mathf.Pow((y - 88) / 112, 0.8f));

        void Orange()
        {
            Piazza(-126, -278, -31, -127, 9, "#9C978E", "#CFC9BD"); var o = M("#E8481C", 0.4f); var w = M("#F4F2EC", 0.4f); var k = new Kit { Chart = true }; var c = P(TX, TZ); Vector3 A(float x, float y, float z) => c + new Vector3(x, y, z); float y0 = 0; int band = 0;
            for (int i = 0; i < 26; i++)
            {
                float y1 = y0 < 88 ? Mathf.Min(88, y0 + 8.8f) : y0 + 7; var m = (y0 < 88 ? band / 3 : band / 2) % 2 == 0 ? o : w; band++; float a = Wide(y0), b = Wide(y1), r = Mathf.Lerp(0.75f, 0.2f, y0 / 200); if (y0 > 198) break;
                for (int f = 0; f < 4; f++)
                {
                    var q = Quaternion.Euler(0, f * 90, 0); Vector3 E(float u, float y, float h) => c + q * new Vector3(u * h, y, -h); k.Tube(m, E(-1, y0, a), E(-1, y1, b), r, 5, false); k.Tube(m, E(-1, y1, b), E(1, y1, b), r * 0.55f, 4, false);
                    // Legs apart at the foot, joined higher up: each is a lattice of its own.
                    if (y0 < 26) { float leg = Mathf.Lerp(0.42f, 0.7f, y0 / 26), leg1 = Mathf.Lerp(0.42f, 0.7f, y1 / 26); foreach (int e in new[] { -1, 1 }) { k.Tube(m, E(e * (1 - leg), y0, a), E(e * (1 - leg1), y1, b), r * 0.7f, 4, false); k.Tube(m, E(e, y0, a), E(e * (1 - leg1), y1, b), r * 0.4f, 4, false); k.Tube(m, E(e * (1 - leg), y0, a), E(e, y1, b), r * 0.4f, 4, false); } }
                    else { k.Tube(m, E(-1, y0, a), E(0, y1, b), r * 0.45f, 4, false); k.Tube(m, E(1, y0, a), E(0, y1, b), r * 0.45f, 4, false); k.Tube(m, E(0, y0, a), E(-1, y1, b), r * 0.35f, 4, false); k.Tube(m, E(0, y0, a), E(1, y1, b), r * 0.35f, 4, false); }
                }
                y0 = y1;
            }
            k.Tube(w, A(0, 196, 0), A(0, 214, 0), 0.5f, 8, true, 0.3f); k.Tube(o, A(0, 214, 0), A(0, 228, 0), 0.28f, 6, true, 0.08f); k.Dome(Shapes.Glow(Shapes.Hex("#FF3A2A")), A(0, 228, 0), 0.5f, 0.9f, 8, 3);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Block(stone, A(a * 29, 0, b * 29), new Vector3(7, 1.6f, 7)); Solid(TX + a * 29 - 3.5f, TZ + b * 29 - 3.5f, TX + a * 29 + 3.5f, TZ + b * 29 + 3.5f); }
            // The big deck: two floors of windows round the tower, the lift through the middle. Higher up the little round one.
            { float D = TowerDeck, h = 11.4f; k.Box(w, A(0, D - 1.2f, 0), new Vector3(h * 2 + 1, 1.8f, h * 2 + 1), 0, 0.5f, false, true); foreach (var r in Without(Rect.MinMaxRect(-h, -h, h, h), new List<Rect> { Rect.MinMaxRect(-1.6f, -1.6f, 1.6f, 1.6f) })) k.Box(PocketPet.Look.Wood("#8A6A48"), A(r.center.x, D - 0.15f, r.center.y), new Vector3(r.width, 0.3f, r.height), 0, 0.5f, true, true); for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); Vector3 E(float u, float y, float v) => c + q * new Vector3(u, y, v); k.Box(w, E(0, D + 0.35f, -h), new Vector3(h * 2 + 0.3f, 0.7f, 0.3f), q, Vector2.one, true, true); k.Box(Town.Fit.HouseGlass, E(0, D + 1.9f, -h), new Vector3(h * 2, 2.4f, 0.05f), q, Vector2.one, true, true); for (int i = 0; i <= 8; i++) k.Box(w, E(-h + i * h / 4, D + 2, -h), new Vector3(0.14f, 2.6f, 0.2f), q, Vector2.one, true, true); k.Tube(steel, E(-h, D + 1.05f, -h + 0.5f), E(h, D + 1.05f, -h + 0.5f), 0.04f, 5); k.Box(warm, E(0, D + 3.36f, -h + 3), new Vector3(h * 2 - 6, 0.06f, 0.3f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { k.Cyl(steel, E(e * 6, D, -h + 1.4f), 0.06f, 1.2f, 6); k.Tube(steel, E(e * 6, D + 1.3f, -h + 1.1f), E(e * 6, D + 1.45f, -h + 1.75f), 0.13f, 8); } } k.Box(w, A(0, D + 3.9f, 0), new Vector3(h * 2 + 1, 0.9f, h * 2 + 1), 0, 0.5f, true, true); k.Box(pane, A(0, D + 6, 0), new Vector3(h * 1.7f, 3.4f, h * 1.7f)); k.Box(w, A(0, D + 8, 0), new Vector3(h * 1.8f, 0.7f, h * 1.8f), 0, 0.5f, true, true); }
            { k.Cyl(w, A(0, 146, 0), 5, 1, 20); k.Cyl(pane, A(0, 147, 0), 5.4f, 2.8f, 20, false); k.Cyl(w, A(0, 149.8f, 0), 5.8f, 0.8f, 20); }
            // The lift's glass shaft, open to the south at the foot; the little museum round it with a roof you can stand on.
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(w, A(a * 1.6f, 0, b * 1.6f), A(a * 1.6f, TowerDeck, b * 1.6f), 0.14f, 5, false); for (float y = 4; y < TowerDeck - 1; y += 4) for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); k.Tube(w, c + q * new Vector3(-1.6f, y, -1.6f), c + q * new Vector3(1.6f, y, -1.6f), 0.07f, 4, false); } foreach (int e in new[] { -1, 1 }) { k.Box(Town.Fit.HouseGlass, A(e * 1.62f, 2, 0), new Vector3(0.05f, 4, 3.2f)); Solid(TX + e * 1.65f - 0.1f, TZ - 1.6f, TX + e * 1.65f + 0.1f, TZ + 1.6f); } Solid(TX - 1.7f, TZ + 1.6f, TX + 1.7f, TZ + 1.8f);
            k.Box(o, A(0, 3.7f, -1.8f), new Vector3(3.4f, 0.8f, 0.2f)); Letters(A(0, 3.7f, -1.95f), 180, "展望台 OBSERVATORY", "#FFFFFF", 3.2f, 0.5f); k.Build(L.Root, "Tokyo Tower", true, true);
            var deck = High(TX - 10.8f, TZ - 10.8f, TX + 10.8f, TZ + 10.8f, TowerDeck, 1); Rooftops.Block(deck, c.x, c.z, 3.4f, 3.4f); TowerTop = deck;
            foreach (int e in new[] { -1, 1 }) { House(TX + (e < 0 ? -20 : 6), TZ + 4, TX + (e < 0 ? -6 : 20), TZ + 16, "tokyo", 2, 460 + e, 15, -1, false); Booth(TX + e * 9, TZ - 14, 180, e < 0 ? "#E8481C" : "#1E4FA3"); }
            Trees(Town.EuroPlant.Cherry, 7, -120, -270, -104, -270, -52, -270, -120, -135, -100, -135, -56, -135, -120, -240, -120, -166, -37, -240, -37, -166); Lamps(-122, -250, -122, -150, 5); Lamps(-35, -250, -35, -150, 5); Benches(-100, -262, -56, -262, 4, 0); Stroll(-118, -262, -38, -262); Stroll(TX, -272, TX, -216); Stroll(-118, -142, -38, -142); Vend(-33.6f, -258, -90, 2); Vend(-33.6f, -256.6f, -90, 3);
            // Little stone children in red caps along the temple wall, pinwheels beside them.
            { var g = K(-110, -150); for (int i = 0; i < 14; i++) { var p = P(-119 + i * 1.5f, 0, -152); g.Block(stone, p, new Vector3(0.6f, 0.3f, 0.6f)); g.Cyl(stone, p + Vector3.up * 0.3f, 0.2f, 0.5f, 9, true, 0.5f, 0.16f); g.Dome(stone, p + Vector3.up * 0.78f, 0.17f, 0.32f, 9, 4); g.Dome(M("#C3201F", 0.1f), p + Vector3.up * 0.93f, 0.19f, 0.2f, 9, 3); g.Tube(steel, p + new Vector3(0.45f, 0, 0), p + new Vector3(0.45f, 0.8f, 0), 0.015f, 4, false); for (int j = 0; j < 4; j++) { float a = j * Mathf.PI / 2 + i; g.Tube(M(new[] { "#FF5FA8", "#FFE24A", "#53C8FF", "#7AD86A" }[(i + j) % 4]), p + new Vector3(0.45f, 0.8f, -0.03f), p + new Vector3(0.45f + Mathf.Cos(a) * 0.16f, 0.8f + Mathf.Sin(a) * 0.16f, -0.03f), 0.05f, 4, false); } } Solid(-119.6f, -152.4f, -98.6f, -151.6f); }
        }
        public static Rooftops.Deck TowerTop;

        // ---------- The palace ----------

        void Palace()
        {
            var r = Rect.MinMaxRect(-456, -184, -256, 40); var isle = Rect.MinMaxRect(-432, -160, -280, 16); Moat(r, isle, Low, "#7E7B74", (-349, -339)); Bridge("Nijubashi", -344, 8, -184, -160, Low, 2, "#A9A499"); K(-356, -190).Ground(gravel, L.R(-466, -201.5f, -247, -184.6f), 0.02f, 0.3f); K(-356, 46).Ground(lawn, L.R(-466, 40.6f, -247, 53.5f), 0.02f, 0.1f); foreach (float x in new[] { -461f, -251.5f }) K(x, -70).Ground(lawn, L.R(x - 4.4f, -184, x + 4.4f, 40), 0.02f, 0.1f);
            for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Pine, 6, -461, -170 + i * 25, -251.5f, -160 + i * 24); for (int i = 0; i < 9; i++) Trees(Town.EuroPlant.Cherry, 6.5f, -450 + i * 24, 47);
            // Inside: great sloping walls, a gatehouse, turrets at the corners, the keep, and the low copper-roofed hall behind its gravel court.
            foreach (var (x, z) in new[] { (-424f, -152f), (-288f, -152f), (-424f, 8f), (-288f, 8f) }) Keep(x, z, 6, 2, 5);
            Rampart(-417, -152, -357, -152); Rampart(-331, -152, -295, -152); Rampart(-424, -145, -424, 1); Rampart(-288, -145, -288, 1); Rampart(-417, 8, -295, 8); Gatehouse(-344, -150);
            K(-344, -100).Ground(gravel, L.R(-400, -146, -304, -62), 0.024f, 0.3f); K(-344, -40).Ground(lawn, L.R(-418, -62, -294, 2), 0.016f, 0.1f); K(-411, -100).Ground(lawn, L.R(-418, -146, -400, -62), 0.016f, 0.1f); K(-299, -100).Ground(lawn, L.R(-304, -146, -294, -62), 0.016f, 0.1f);
            { var s = At(-344, -88, 0); var k = K(-344, -80); s.Box(k, stone, -31, 31, 0, 1.4f, -1.5f, 21); for (int i = 0; i < 4; i++) s.Box(k, stone, -6, 6, 0, 1.4f - i * 0.35f, -2 - i * 0.5f, -1.4f); s.Box(k, white, -28, 28, 1.4f, 7, 3, 18); for (int i = 0; i <= 14; i++) { float u = -28 + i * 4; s.Box(k, timber, u - 0.25f, u + 0.25f, 1.4f, 7, 0.4f, 0.9f); s.Box(k, timber, u - 0.2f, u + 0.2f, 1.4f, 7, 2.8f, 3); if (i < 14) Shoji(k, s.In(u + 2, 1.4f, 2.96f), 3.2f, 3.6f); } s.Box(k, timber, -28.4f, 28.4f, 6.6f, 7.2f, 0.2f, 18.4f); Irimoya(k, s.In(0, 7.2f, 9.4f), 29, 9.4f, 2.8f, 8, copper, white, false); s.Solid(-31, 31, -1.5f, 21); }
            Keep(-386, -30, 11, 4, 9); { var k = K(-330, -30); foreach (var (x, z, d) in new[] { (-340f, -30f, 9f), (-328f, -34f, 7f), (-316f, -28f, 6f) }) k.Disc(water, P(x, 0.05f, z), d, 24); foreach (var (x, z, h) in new[] { (-349f, -34f, 1.1f), (-334f, -24f, 0.8f), (-321f, -37f, 1.3f), (-310f, -30f, 0.9f), (-326f, -24f, 0.7f) }) k.Dome(stone, P(x, -0.1f, z), h * 1.2f, h, 7, 3); Arc(k, -330, -31, 90, 5, 1.6f, M("#B3281E", 0.4f)); StoneLamp(-346, -20); StoneLamp(-312, -20); }
            Trees(Town.EuroPlant.Pine, 5, -408, -136, -408, -110, -408, -84, -299, -130, -299, -104, -299, -78, -360, -12, -300, -8, -312, -52); Trees(Town.EuroPlant.Cherry, 6, -350, -10, -336, -8, -322, -12, -354, -50, -300, -44); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) StoneLamp(-344 + e * 12, -138 + i * 18); Stroll(-344, -200, -344, -96); Stroll(-396, -114, -306, -114); Stroll(-460, -194, -252, -194);
        }

        // ---------- The park with the cherry trees ----------

        void Blossoms()
        {
            K(-356, 103).Ground(lawn, L.R(-466, 62.5f, -400, 144), 0.02f, 0.1f); K(-356, 74).Ground(lawn, L.R(-400, 62.5f, -320, 88), 0.02f, 0.1f); K(-356, 132).Ground(lawn, L.R(-400, 120, -320, 144), 0.02f, 0.1f); K(-280, 103).Ground(lawn, L.R(-320, 62.5f, -247, 144), 0.02f, 0.1f); Moat(Rect.MinMaxRect(-400, 88, -320, 120), new Rect(0, 0, 0, 0), Low + 2, "#8E8A80"); foreach (float z in new[] { 80f, 128f }) K(-356, z).Ground(gravel, L.R(-466, z - 2.4f, -247, z + 2.4f), 0.03f, 0.3f); foreach (float x in new[] { -410f, -310f }) K(x, 103).Ground(gravel, L.R(x - 2.2f, 62.5f, x + 2.2f, 144), 0.034f, 0.3f);
            for (int i = 0; i < 17; i++) { float x = -460 + i * 13; if (Mathf.Abs(x + 410) > 4 && Mathf.Abs(x + 310) > 4) Trees(Town.EuroPlant.Cherry, 7, x, 74.5f, x + 3, 133.5f); } foreach (var (x, z) in new[] { (-440f, 100f), (-425f, 112f), (-452f, 114f), (-290f, 98f), (-268f, 108f), (-280f, 118f), (-256f, 94f) }) Trees(Town.EuroPlant.Cherry, 8, x, z);
            // Picnics on blue sheets, paper lanterns down the path, stalls, swan boats on the pond.
            int n = 0; foreach (var (x, z) in new[] { (-446f, 107f), (-432f, 104f), (-436f, 119f), (-284f, 107f), (-274f, 98f), (-262f, 115f), (-262f, 101f) }) { var k = K(x, z); k.Box(M("#2F6FD0", 0.3f), P(x, 0.04f, z), new Vector3(4, 0.03f, 3), n * 25, 0.5f); k.Box(wood, P(x, 0.15f, z), new Vector3(0.9f, 0.2f, 0.5f), n * 25); for (int i = 0; i < 3; i++) k.Cyl(M(new[] { "#E84A3C", "#F2C230", "#3FAE6A" }[i]), P(x - 0.3f + i * 0.3f, 0.25f, z), 0.07f, 0.14f, 8); Someone(x - 1, 0.05f, z + 0.6f, 120 + n * 30, true); Someone(x + 1, 0.05f, z - 0.4f, 280 + n * 20, true); n++; }
            for (int i = 0; i < 16; i++) { float x = -462 + i * 13.4f; var k = K(x, 83); k.Cyl(wood, P(x, 0, 83.2f), 0.06f, 3.6f, 6); if (i < 15) { Wire(k, P(x, 3.5f, 83.2f), P(x + 13.4f, 3.5f, 83.2f), 0.5f); for (int j = 1; j < 6; j++) Lantern(k, P(x + j * 2.23f, 3.3f - (j is 1 or 5 ? 0.25f : j is 3 ? 0.5f : 0.42f), 83.2f), j % 2 == 0 ? "#F6D9E0" : "#E8567A", 0.2f, 0.45f); } }
            for (int i = 0; i < 5; i++) { float x = -388 + i * 15, z = 98 + i % 2 * 12; var y = Low + 2; Town.EuroThing(L, P(x, y, z), 2, 2, (k, p) => { var q = Quaternion.Euler(0, x * 7, 0); Vector3 A(float a, float b, float c) => p + q * new Vector3(a, b, c); k.Tube(white, A(0, 0.2f, -1.4f), A(0, 0.3f, 1.2f), 0.75f, 12, true, 0.6f); k.Tube(white, A(0, 0.5f, 1.2f), A(0, 1.9f, 1.6f), 0.2f, 8, true, 0.13f); k.Tube(white, A(0, 1.85f, 1.5f), A(0, 1.8f, 1.95f), 0.17f, 8); k.Tube(M("#F28C28"), A(0, 1.78f, 1.95f), A(0, 1.7f, 2.2f), 0.08f, 6, true, 0.02f); k.Box(M("#F6D9E0"), A(0, 1.9f, -0.3f), new Vector3(1.4f, 0.08f, 1.6f), q, Vector2.one, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(steel, A(a * 0.6f, 0.7f, -0.3f + b * 0.7f), A(a * 0.6f, 1.9f, -0.3f + b * 0.7f), 0.03f, 4); }); }
            foreach (var (x, c) in new[] { (-340f, "#E84A3C"), (-332f, "#F2C230"), (-324f, "#3F7FD0") }) Booth(x, 139, 180, c); Benches(-440, 83 + 3, -416, 86, 2, 180); Benches(-300, 124, -256, 124, 3, 0); Stroll(-462, 80, -250, 80); Stroll(-462, 128, -250, 128); Stroll(-410, 66, -410, 142); Stroll(-310, 66, -310, 142);
        }

        // ---------- The west ----------

        /// The twin-towered city hall over its half-round plaza.
        void CityHall()
        {
            Piazza(-348.5f, 348.5f, -247, 434, 9, "#A9A7A2", "#D6D3CB"); const string look = "tokyo tower"; House(-330, 392, -266, 424, look, 24, 471, 15, 1, false); House(-326, 396, -308, 420, look, 44, 472, 15, 1, false); House(-288, 396, -270, 420, look, 44, 473, 15, 1, false);
            var k = K(-298, 370); for (int i = 0; i < 18; i++) { float a = Mathf.PI * (i + 0.5f) / 18; var p = P(-298 + Mathf.Cos(a) * 40, 0, 386 - Mathf.Sin(a) * 30); k.Cyl(stone, p, 0.6f, 6, 10); if (i < 17) { float b = Mathf.PI * (i + 1.5f) / 18; var q = P(-298 + Mathf.Cos(b) * 40, 0, 386 - Mathf.Sin(b) * 30); k.Box(stone, (p + q) / 2 + Vector3.up * 6.4f, new Vector3(1.6f, 0.9f, (q - p).magnitude + 0.4f), Quaternion.LookRotation(q - p), Vector2.one * 0.5f, true, true); } float x = p.x - L.Origin.x, z = p.z - L.Origin.y; Solid(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f); }
            Letters(P(-298, 5.6f, 391.3f), 180, "東京都庁 CITY HALL", "#2A3038", 22, 1.6f); Trees(Town.EuroPlant.Linden, 7, -340, 356, -340, 372, -256, 356, -256, 372); Benches(-316, 366, -280, 366, 4, 0); Lamps(-320, 354, -276, 354, 4); Stroll(-298, 352, -298, 388); Stroll(-344, 380, -252, 380); { var g = K(-298, 374); g.Tube(M("#C8372D", 0.5f), P(-301, 0, 374), P(-298, 5, 374), 0.35f, 10); g.Tube(M("#C8372D", 0.5f), P(-295, 0, 374), P(-298, 5, 374), 0.35f, 10); g.Dome(M("#C8372D", 0.5f), P(-298, 4.6f, 374), 1.1f, 2, 14, 6); Solid(-301.4f, 373.5f, -294.6f, 374.5f); }
        }
    }
}
