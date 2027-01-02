using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Monaco, on the Riviera's east end: the palace and the old town up on the rock, the harbor full of yachts, the casino
    /// on its hill with a hall you walk into, towers up the mountain, and the lap round it all. The race itself is in
    /// LifeMonaco.cs.
    public partial class Riviera
    {
        const float HarW = 640, HarE = 880, HarN = -216;       // the harbor basin, open to the sea
        const float RockX0 = 462, RockX1 = 612, RockZ0 = -424, RockZ1 = -256, RockH = 28;
        public const float LineX = 700, LineZ = -168;          // the start line crosses the straight here, and they go east

        /// The lap, corner by corner, from the line and back to it.
        public static readonly Vector2[] Lap =
        {
            new Vector2(LineX, LineZ), new Vector2(862, -168), new Vector2(935, -128), new Vector2(985, -108), new Vector2(1080, -108), new Vector2(1132, -146), new Vector2(1160, -196), new Vector2(1192, -236), new Vector2(1152, -262), new Vector2(1130, -304), new Vector2(1118, -368), new Vector2(1086, -396),
            new Vector2(912, -396), new Vector2(898, -376), new Vector2(898, -216), new Vector2(882, -198), new Vector2(656, -198), new Vector2(634, -192), new Vector2(634, -174), new Vector2(652, LineZ), new Vector2(LineX, LineZ),
        };
        public static Vector3 LapAt(int i) => new Vector3(-6000 + Lap[i].x, 0, -15400 + Lap[i].y);

        /// The mountain behind, the casino's hill, the rock with a ramp up its town side.
        static float Monaco(float x, float z)
        {
            float mount = 118 * Mathf.Pow(Up01(-150, 560, z), 1.15f) * Up01(230, 420, x), hill = 18 * Up01(886, 978, x) * (1 - Up01(1112, 1290, x)) * Up01(-345, -205, z), h = Mathf.Max(mount, hill); if (x < RockX0 - 14 || x > RockX1 + 14 || z > -222) return h;
            float side = Mathf.Min(Mathf.InverseLerp(RockX0 - 12, RockX0 + 2, x), Mathf.InverseLerp(RockX1 + 12, RockX1 - 2, x)), south = Mathf.InverseLerp(RockZ0, RockZ0 + 12, z), ramp = RockH * Mathf.Clamp01((x - RockX0) / (RockX1 - 14 - RockX0));
            float top = RockH * Mathf.Min(side, south); if (z < RockZ1 - 8) return Mathf.Max(h, top); ramp = Mathf.Min(ramp, RockH * Mathf.InverseLerp(RockX1 + 12, RockX1 - 2, x)); if (z < RockZ1) return Mathf.Max(h, Mathf.Lerp(ramp, top, Mathf.InverseLerp(RockZ1, RockZ1 - 8, z))); return Mathf.Max(h, ramp * Mathf.InverseLerp(-228, -240, z));
        }

        void PlanMonaco()
        {
            District("Monaco-Ville", RockX0, RockZ0, RockX1, RockZ1); District("Port Hercule", 620, -424, 890, -160); District("Monte-Carlo", 890, -424, 1300, -60); District("La Condamine", 440, -222, 890, -60); District("Beausoleil", 440, -60, 1396, 400);
            Sight("Palais princier", 540, -296, 180); Sight("Port Hercule", 760, -206, 180); Sight("Casino de Monte-Carlo", 1030, -109, 180); Sight("Ligne de départ", LineX + 4, LineZ + 9, 90); Sight("Le tunnel", 1094, -385, -110);
            var xz = new float[Lap.Length * 2]; for (int i = 0; i < Lap.Length; i++) { xz[i * 2] = Lap[i].x; xz[i * 2 + 1] = Lap[i].y; } Road("Circuit de Monaco", Town.WayCountry, 12, true, xz);
            Road("Boulevard Charles III", Town.WayCountry, 9, true, 480, -186, 560, -176, 634, -178); Road("Rampe Major", Town.WayCountry, 7, true, 446, -236, 466, -247, 596, -247, 594, -272, 540, -284); Road("Boulevard des Moulins", Town.WayCountry, 9, true, 480, -186, 492, -96, 700, -84, 900, -72, 985, -108); Road("Moyenne Corniche", Town.WayCountry, 8, true, 492, -96, 440, -10, 470, 44, 760, 40, 1060, 30, 1260, -10, 1290, -120, 1250, -210, 1192, -236);
            Paint("#EFE2C6", 440, -222, 1300, 60, 1); Paint("#F3E9D6", 960, -160, 1100, -60); Paint("#E3D3B2", RockX0, RockZ0 + 8, RockX1, RockZ1);
        }

        IEnumerator MonacoBuild() { Harbor(); yield return null; Track(); yield return null; Palace(); yield return null; yield return Casino(); yield return null; Tunnel(); yield return null; yield return Towers(); }

        void Harbor()
        {
            for (int x = 0; x < 3; x++) K(700 + x * 60, -186).Ground(slabs, L.R(650 + x * 80, -191.6f, 730 + x * 80 - (x == 2 ? 20 : 0), -174.6f), 0.02f, 0.5f); K(760, -208).Ground(slabs, L.R(HarW, -215, HarE, -204.6f), 0.02f, 0.5f);
            // The quay where the big ones lie: paving, lamps, benches, planters.
            for (int i = 0; i < 4; i++) { float z = -424 + i * 50; K(634, z + 25).Ground(slabs, L.R(628, z, 639.6f, z + 50), 0.02f, 0.5f); } Lamps(630, -414, 630, -236, 7); Benches(631.4f, -404, 631.4f, -246, 6, 90); Trees(Town.EuroPlant.Date, 9, 629.4f, -398, 629.4f, -340, 629.4f, -282); Stroll(634, -416, 634, -232);
            // Jetties, and yachts stern to the quay all along them.
            var wall = EuroTex.Stone("#A79F8E"); foreach (float x in new[] { 700f, 760, 820 }) { var k = K(x, -260); L.Dry.Add(L.R(x - 3, -320, x + 3, HarN)); L.Map.Add((L.R(x - 3, -320, x + 3, HarN), Shapes.Hex("#EADFCB"), 3)); B(k, wall, x - 3, x + 3, Sea0 - 2, 0, -320, HarN); k.Ground(wood, L.R(x - 3, -320, x + 3, HarN + 1), 0.02f, 0.5f); foreach (int e in new[] { -1, 1 }) for (float z = -314; z < -222; z += 12) { k.Cyl(steel, P(x + e * 2.7f, 0, z), 0.12f, 0.9f, 8); k.Dome(warm, P(x + e * 2.7f, 0.9f, z), 0.12f, 0.16f, 8, 3); } int n = 0; foreach (int e in new[] { -1, 1 }) for (float z = -310; z < -226; z += 10.5f) { Yacht(x + e * 11.6f, Sea0 + 0.2f, z, e * 90, true); } Stroll(x, -318, x, HarN + 4); }
            Superyacht(668, -370, 0, 72, "#F6F7F9", "#2A2F3A"); Superyacht(800, -372, 0, 84, "#FBFBFC", "#1F6FA8"); Superyacht(850, -350, 180, 54, "#20242C", "#C9A227");
            // The pool between the two roads.
            { var k = K(760, -183); const float a = 736, b = 776; B(k, EuroTex.Slabs("#DCD5C6"), a - 4, b + 4, 0, 0.5f, -191, -175); k.Ground(M("#4FB6D0", 0.9f), L.R(a, -188.6f, b, -177.4f), 0.52f, 0.2f); Solid(a - 4, -191, b + 4, -175); foreach (int e in new[] { -1, 1 }) k.Tube(steel, P(a + 1, 0.5f, -183 + e * 1), P(a + 1, 1.5f, -183 + e * 1), 0.04f, 6); Letters(P(756, 1.1f, -174.9f), 0, "STADE NAUTIQUE RAINIER III", "#1F4E8C", 16, 0.7f); B(k, white, a - 4, b + 4, 0.5f, 1.5f, -175.2f, -175); }
            Lamps(652, -207, 872, -207, 9); Benches(664, -213, 864, -213, 9, 180); Cafes(790, -186, 846, -186, 5, "#C8322E"); Stroll(650, -210, 872, -210); Stroll(866, -178, 790, -178);
        }

        /// What makes the streets a race track: the line and the grid, kerbs, tire walls, stands and the boards.
        void Track()
        {
            var red = M("#C8322E", 0.3f); var blue = M("#1F4E8C", 0.3f); var tire = M("#1E1F22", 0.15f); { var k = K(LineX, LineZ); for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) k.Box((i + j) % 2 == 0 ? white : dark, P(LineX + j * 0.8f, 0.045f, LineZ - 4.95f + i * 0.9f), new Vector3(0.8f, 0.01f, 0.9f), 0, 1, true); for (int g = 0; g < 6; g++) { float x = LineX - 7 - g * 7, z = LineZ + (g % 2 == 0 ? 2.6f : -2.6f); foreach (int e in new[] { -1, 1 }) k.Box(white, P(x, 0.045f, z + e * 1.3f), new Vector3(2, 0.01f, 0.1f), 0, 1, true); k.Box(white, P(x + 2.4f, 0.045f, z), new Vector3(0.1f, 0.01f, 2.7f), 0, 1, true); }
                foreach (int e in new[] { -1, 1 }) { k.Block(steel, P(LineX + 1, 0, LineZ + e * 7), new Vector3(0.6f, 7, 0.6f)); Solid(LineX + 0.6f, LineZ + e * 7 - 0.4f, LineX + 1.4f, LineZ + e * 7 + 0.4f); } k.Box(red, P(LineX + 1, 7, LineZ), new Vector3(0.8f, 1.6f, 14.6f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) Letters(P(LineX + 1 + e * 0.44f, 7, LineZ), e * 90, "MONACO", "#FFFFFF", 9, 1.1f); for (int i = 0; i < 5; i++) { k.Box(dark, P(LineX + 0.5f, 5.7f, LineZ - 2.4f + i * 1.2f), new Vector3(0.3f, 0.9f, 0.7f), 0, 1, true, true); k.Tube(red, P(LineX + 0.32f, 5.7f, LineZ - 2.4f + i * 1.2f), P(LineX + 0.4f, 5.7f, LineZ - 2.4f + i * 1.2f), 0.24f, 12); } }
            for (int i = 1; i + 1 < Lap.Length; i++)
            {
                Vector2 a = Lap[i - 1], b = Lap[i], c = Lap[i + 1], u = (a - b).normalized, v = (c - b).normalized; if (Vector2.Dot(u, v) < -0.93f) continue; var into = (u + v).normalized; for (int s = -5; s <= 5; s++) { var p = b + into * 7.6f + (s < 0 ? u : v) * Mathf.Abs(s) * 1.4f; float yaw = Mathf.Atan2((s < 0 ? u : v).x, (s < 0 ? u : v).y) * Mathf.Rad2Deg; K(p.x, p.y).Box((s + 10) % 2 == 0 ? red : white, G(p.x, p.y) + Vector3.up * 0.05f, new Vector3(1.1f, 0.12f, 1.45f), yaw, 1, true, true); }
                var o = b - into * 9.5f; for (int s = -4; s <= 4; s++) { var side = new Vector2(-into.y, into.x); var p = o + side * s * 1.5f - into * -Mathf.Abs(s) * 0.5f; if (L.OnWater(new Vector2(p.x + L.Origin.x, p.y + L.Origin.y)) || Vector2.Distance(p, a) < 8 || NearLap(p, 6.4f)) continue; var g = G(p.x, p.y); var k = K(p.x, p.y); for (int h = 0; h < 3; h++) k.Cyl(h == 1 ? s % 2 == 0 ? red : white : tire, g + Vector3.up * h * 0.32f, 0.5f, 0.3f, 10); Solid(p.x - 0.5f, p.y - 0.5f, p.x + 0.5f, p.y + 0.5f); }
            }
            // Two stands on the harbor side of the straight, and one where they come out of the tunnel.
            void Stand(float x0, float x1, float z, int back) { var k = K((x0 + x1) / 2, z); for (int r = 0; r < 6; r++) { float h = 0.6f + r * 0.55f, zz = z + back * r * 0.9f; B(k, r % 2 == 0 ? blue : steel, x0, x1, 0, h, Mathf.Min(zz, zz + back * 0.9f), Mathf.Max(zz, zz + back * 0.9f)); for (float x = x0 + 1; x < x1 - 1; x += 2.8f) if ((Mathf.RoundToInt(x) + r * 3) % 4 == 0) Someone(x, h + 0.42f - 0.42f, zz + back * 0.4f, back > 0 ? 180 : 0, true); } Solid(x0, Mathf.Min(z, z + back * 5.4f), x1, Mathf.Max(z, z + back * 5.4f)); }
            Stand(664, 690, LineZ + 9.5f, 1); Stand(728, 790, LineZ + 9.5f, 1); for (int i = 0; i < 8; i++) { float x = 660 + i * 26; var k = K(x, LineZ + 7); k.Box(i % 2 == 0 ? red : white, P(x, 0.6f, LineZ + 7.4f), new Vector3(12, 0.7f, 0.12f), 0, 1, true, true); k.Cyl(steel, P(x - 6, 0, LineZ + 7.4f), 0.06f, 1, 6); k.Cyl(steel, P(x + 6, 0, LineZ + 7.4f), 0.06f, 1, 6); Solid(x - 6, LineZ + 7.2f, x + 6, LineZ + 7.6f); }
        }
        static bool NearLap(Vector2 p, float pad) { for (int i = 0; i + 1 < Lap.Length; i++) { Vector2 a = Lap[i], d = Lap[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)); if ((a + d * t - p).magnitude < pad) return true; } return false; }

        /// The prince's palace, pale and crenellated, its square with cannons and guards; the cathedral and the old lanes behind.
        void Palace()
        {
            const float Y = RockH; void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(K((x0 + x1) / 2, (z0 + z1) / 2), m, x0, x1, Y + y0, Y + y1, z0, z1); K(536, -290).Ground(EuroTex.Slabs("#E0CDB4"), L.R(484, -318, 590, -266), Y + 0.02f, 0.5f); var peach = EuroTex.Stucco("#F1DCC0");
            Bx(peach, 490, 568, 0, 15, -348, -320); Solid(490, -348, 568, -320); var s = new Site(L, P(568, Y, -320), 180); var k = K(530, -320); for (int i = 0; i < 13; i++) { float u = 3 + i * 6; if (Mathf.Abs(u - 39) > 6) Opening(k, s, u, 1, 2.2f, 4, false, ash, dark, 0.25f); Opening(k, s, u, 8.4f, 1.9f, 3.6f, false, ash, dark, 0.25f); } Town.EuroLedge(k, ash, s.W(0, 7, 0), s.W(78, 7, 0), 0.6f, 0.5f); s.Box(k, ash, 34, 44, 0, 8, -1, 0); Opening(k, s.In(0, 0, -1), 39, 0.2f, 3.6f, 5, false, ash, wood, 0.3f); foreach (float u in new[] { 35.2f, 42.8f }) Town.EuroColumn(k, ash, s.W(u, 0, -1.5f), 0.4f, 6.8f); Town.EuroLedge(k, ash, s.W(33.8f, 7.2f, -1), s.W(44.2f, 7.2f, -1), 0.8f, 0.7f); Merlons(k, peach, P(490, Y + 15, -320), P(568, Y + 15, -320), true); Merlons(k, peach, P(490, Y + 15, -348), P(568, Y + 15, -348), true);
            foreach (var (x, w, h) in new[] { (486f, 10f, 23f), (510f, 9f, 20f), (572f, 10f, 24f) }) { Bx(sand, x - w / 2, x + w / 2, 0, h, -327, -317); Solid(x - w / 2, -327, x + w / 2, -317); foreach (float z in new[] { -327f, -317f }) Merlons(k, sand, P(x - w / 2, Y + h, z), P(x + w / 2, Y + h, z), true); foreach (int e in new[] { -1, 1 }) Merlons(k, sand, P(x + e * w / 2, Y + h, -327), P(x + e * w / 2, Y + h, -317), true); var t = new Site(L, P(x, Y, -317), 180); Opening(k, t, 0, h - 7, 1.6f, 3, false, ash, dark, 0.25f); }
            k.Cyl(steel, P(572, Y + 24, -322), 0.08f, 9, 6); k.Box(M("#C8322E"), P(574, Y + 32, -322), new Vector3(3.6f, 1, 0.05f), 0, 1, true, true); k.Box(white, P(574, Y + 31, -322), new Vector3(3.6f, 1, 0.05f), 0, 1, true, true);
            foreach (float x in new[] { 520f, 538 }) { k.Block(white, P(x, Y, -316.4f), new Vector3(1.6f, 2.6f, 1.4f)); k.Block(M("#C8322E"), P(x, Y + 2.6f, -316.4f), new Vector3(1.8f, 0.3f, 1.6f)); Solid(x - 0.8f, -317.2f, x + 0.8f, -315.6f); Someone(x, Y, -314.8f, 0); } for (int i = 0; i < 4; i++) { float x = 500 + i * 24, z = -272; k.Tube(iron, P(x, Y + 0.9f, z - 1.2f), P(x, Y + 1.2f, z + 1.4f), 0.22f, 12, true, 0.16f); foreach (int e in new[] { -1, 1 }) k.Tube(wood, P(x + e * 0.38f, Y + 0.45f, z), P(x + e * 0.52f, Y + 0.45f, z), 0.45f, 14); Solid(x - 0.6f, z - 1.4f, x + 0.6f, z + 1.4f); for (int b = 0; b < 6; b++) k.Dome(iron, P(x + 1.4f + b % 3 * 0.32f, Y, z + b / 3 * 0.32f), 0.16f, 0.3f, 8, 4); }
            Lamps(494, -268, 584, -268, 5); Stroll(488, -290, 586, -290); Stroll(586, -306, 490, -306);
            // The white cathedral over the sea, houses in the lanes, the museum on the cliff.
            { var c = new Site(L, P(592, Y, -376), -90); var kk = K(586, -376); c.Box(kk, white, -9, 9, 0, 12, 0, 22); c.Solid(-9, 9, -0.6f, 22); foreach (float u in new[] { -7f, 7f }) { c.Box(kk, white, u - 2, u + 2, 12, 18, 0, 4); kk.Hip(lead, c.W(u, 18, 2), 4.4f, 4.4f, 2, 0); } Rose(kk, c, 0, 9, 2, ash, dark); Opening(kk, c, 0, 0.2f, 3, 5, false, ash, wood, 0.6f); Town.EuroDome(kk, lead, white, c.W(0, 12, 16), 4, 4, 8, 0.8f); }
            var r = new System.Random(3); for (int i = 0; i < 12; i++) { float x = 486 + i % 4 * 17.5f, z = -404 + i / 4 * 17; House(x, z, x + 15, z + 11, "riviera", 3 + r.Next(2), 2400 + i, 15, -1, i % 3 == 0); } Stroll(484, -375, 556, -375); Stroll(556, -391.5f, 484, -391.5f); Trees(Town.EuroPlant.Umbrella, 8, 602, -290, 606, -330, 604, -350); for (float x = 480; x < 602; x += 6) { K(x, -411).Block(sand, P(x, Y - 1, -411), new Vector3(6.1f, 2, 0.5f)); Solid(x - 3, -411.3f, x + 3, -410.7f); }
        }

        // ---------- The casino ----------

        public static readonly Dictionary<string, Aurelia.DoorSpot> Tables = new Dictionary<string, Aurelia.DoorSpot>();
        const float CasY = 18;
        /// Cream and copper, two little towers, a glass canopy; behind the doors a hall with a painted ceiling and the tables.
        IEnumerator Casino()
        {
            float Y = CasY; void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(K((x0 + x1) / 2, (z0 + z1) / 2), m, x0, x1, Y + y0, Y + y1, z0, z1); var copper = M("#5E9A86", 0.4f); var k = K(1030, -160);
            K(1030, -130).Ground(slabs, L.R(988, -152, 1076, -114.6f), Y + 0.02f, 0.5f);
            // The walls stand round the hall: x 1006 to 1054, z -196 to -156.
            const float x0 = 1004, x1 = 1056, z0 = -198, z1 = -154; Bx(cream, x0, x1, 0, 13, z0, z0 + 2); Bx(cream, x0, x0 + 2, 0, 13, z0, z1); Bx(cream, x1 - 2, x1, 0, 13, z0, z1); Bx(cream, x0, 1026, 0, 13, z1 - 2, z1); Bx(cream, 1034, x1, 0, 13, z1 - 2, z1); Bx(cream, 1026, 1034, 5, 13, z1 - 2, z1); Solid(x0, z0, x1, z0 + 2); Solid(x0, z0, x0 + 2, z1); Solid(x1 - 2, z0, x1, z1); Solid(x0, z1 - 2, 1026, z1); Solid(1034, z1 - 2, x1, z1);
            foreach (var (at, yaw, len) in new[] { (P(x0, Y, z0), 0f, x1 - x0), (P(x1, Y, z0), -90f, z1 - z0), (P(x1, Y, z1), 180f, x1 - x0), (P(x0, Y, z1), 90f, z1 - z0) }) { var s = new Site(L, at, yaw); int n = Mathf.RoundToInt(len / 5.2f); float bay = len / n; foreach (float y in new[] { 7f, 12.2f }) Town.EuroLedge(k, white, s.W(0, y, 0), s.W(len, y, 0), 0.8f, 0.7f); Town.EuroBalusters(k, white, s.W(0, 13, 0.2f), s.W(len, 13, 0.2f), 1); for (int i = 0; i < n; i++) { float u = (i + 0.5f) * bay; if (yaw != 180 || Mathf.Abs(u - len / 2) > 5) Opening(k, s, u, 0.8f, 2.2f, 5, false, white, dark, 0.25f); Opening(k, s, u, 8.2f, 1.7f, 3, false, white, dark, 0.25f); Town.EuroColumn(k, white, s.W(i * bay + 0.3f, 7.5f, -0.3f), 0.24f, 4.6f, true); } }
            foreach (float x in new[] { 1010f, 1050 }) { Bx(cream, x - 4, x + 4, 13, 21, z1 - 9, z1 - 1); foreach (int f in new[] { 0, 90, 180, 270 }) { var s = new Site(L, P(x, Y, z1 - 5) + Quaternion.Euler(0, f, 0) * new Vector3(0, 0, -4), f); Opening(k, s, 0, 14, 2.4f, 4.6f, false, white, dark, 0.25f); Town.EuroLedge(k, white, s.W(-4, 20.2f, 0), s.W(4, 20.2f, 0), 0.8f, 0.7f); } k.Cyl(copper, P(x, Y + 21, z1 - 5), 4, 3.4f, 4, false, 0.5f, 2.4f); k.Dome(copper, P(x, Y + 24.4f, z1 - 5), 2.3f, 3, 12, 5); k.Cyl(gold, P(x, Y + 27.2f, z1 - 5), 0.1f, 2.6f, 6); }
            k.Hip(copper, P(1030, Y + 13, -178), 40, 30, 6, 0); k.Tube(white, P(1030, Y + 16, z1 + 0.1f), P(1030, Y + 16, z1 - 1), 2.2f, 24); k.Tube(Shapes.Glow(Shapes.Hex("#F6EBCF")), P(1030, Y + 16, z1 + 0.16f), P(1030, Y + 16, z1), 1.8f, 24); foreach (var (a, len) in new[] { (30f, 1.4f), (150f, 1f) }) k.Box(dark, P(1030, Y + 16, z1 + 0.22f) + Quaternion.Euler(0, 0, a) * Vector3.up * len / 2, new Vector3(0.14f, len, 0.04f), Quaternion.Euler(0, 0, a), Vector2.one, true, true); Letters(P(1030, Y + 11, z1 + 0.5f), 0, "CASINO", "#C9A227", 12, 1.6f);
            k.Box(Town.Fit.HouseGlass, P(1030, Y + 5.4f, z1 + 3), new Vector3(13, 0.1f, 6), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) { k.Cyl(gold, P(1030 + e * 6, Y, z1 + 5.6f), 0.12f, 5.4f, 8); k.Tube(gold, P(1030 + e * 6.4f, Y + 5.4f, z1), P(1030 + e * 6.4f, Y + 5.4f, z1 + 6), 0.08f, 6); Solid(1030 + e * 6 - 0.2f, z1 + 5.4f, 1030 + e * 6 + 0.2f, z1 + 5.8f); } k.Ground(M("#8E1F24", 0.1f), L.R(1027, z1 - 1, 1033, z1 + 9), Y + 0.035f, 0.5f); Someone(1024, Y, z1 + 2, 0); Someone(1036, Y, z1 + 2, 0); yield return null;
            Hall(Y); yield return null;
            // The square: a round garden with a mirror in it, the cars that are always out front, the café.
            { float cx = 1030, cz = -122; k = K(cx, cz); k.Disc(lawn, P(cx, Y + 0.06f, cz), 8, 28, 0.1f); k.Ring(white, P(cx, Y, cz), 8, 0.3f, 28); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; Town.EuroTree(L, P(cx + Mathf.Cos(a) * 6.8f, Y, cz + Mathf.Sin(a) * 6.8f), Town.EuroPlant.Flowers, 0.7f); } k.Cyl(white, P(cx, Y, cz), 3, 0.7f, 20); k.Disc(water, P(cx, Y + 0.72f, cz), 2.7f, 20); k.Dome(M("#DDE6EE", 1), P(cx, Y + 0.9f, cz), 1.9f, 3, 20, 8); Solid(cx - 5.6f, cz - 8, cx + 5.6f, cz + 8); Solid(cx - 8, cz - 5.6f, cx + 8, cz + 5.6f); }
            for (int i = 0; i < 6; i++) { float x = 992 + i * 5.2f, z = -146; if (x > 1016) x += 26; int n = i; string[] c = { "#C8322E", "#F2C230", "#1F4E8C", "#E8762C", "#2A2C2E", "#F2F4F6" }; Solid(x - 1, z - 2.3f, x + 1, z + 2.3f); Town.EuroThing(L, P(x, Y, z), 4, 1.3f, (kk, p) => Supercar(kk, p, 0, c[n])); } House(960, -190, 984, -124, "haussmann", 5, 2501, 15, 1); House(1078, -190, 1102, -128, "haussmann", 5, 2502, 15, 2); Cafes(988, -118, 988, -140, 4, "#1F4E3C"); Letters(P(984.6f, Y + 5.6f, -150), 90, "CAFÉ DE PARIS", "#C9A227", 11, 1); Letters(P(1077.4f, Y + 5.6f, -150), -90, "HÔTEL DE PARIS", "#C9A227", 12, 1); Lamps(1000, -116, 1062, -116, 5); Trees(Town.EuroPlant.Umbrella, 9, 992, -134, 1068, -134); Stroll(992, -150, 1068, -150); Stroll(1010, -150, 1010, -118); Stroll(1050, -118, 1050, -150);
        }

        /// A low, wide car, nose to -z.
        static void Supercar(Kit k, Vector3 at, float yaw, string paint)
        {
            var q = Quaternion.Euler(0, yaw, 0); var p = M(paint, 0.85f); var black = M("#17181A", 0.7f); void Bx(Material m, float x, float y, float z, float sx, float sy, float sz, float tip = 0) => k.Box(m, at + q * new Vector3(x, y, z), new Vector3(sx, sy, sz), q * Quaternion.Euler(tip, 0, 0), Vector2.one, true, true); Bx(p, 0, 0.45f, 0.3f, 1.95f, 0.42f, 3.4f); Bx(p, 0, 0.44f, -1.6f, 1.9f, 0.3f, 1.3f, -6); Bx(black, 0, 0.82f, 0.25f, 1.5f, 0.42f, 1.5f); Bx(black, 0, 0.76f, -0.75f, 1.45f, 0.06f, 1, -28); Bx(p, 0, 1.03f, 0.3f, 1.3f, 0.06f, 1.2f); Bx(p, 0, 0.8f, 1.5f, 1.6f, 0.24f, 1.1f, 7); Bx(black, 0, 0.98f, 2, 1.8f, 0.05f, 0.4f); Bx(black, 0, 0.24f, 0, 1.9f, 0.12f, 4.3f);
            foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -1.35f, 1.35f }) { var c = at + q * new Vector3(e * 0.86f, 0.34f, z); k.Tube(black, c - q * Vector3.right * 0.13f, c + q * Vector3.right * 0.13f, 0.34f, 14); k.Tube(M("#C7CCD3", 0.8f), c + q * Vector3.right * e * 0.1f, c + q * Vector3.right * e * 0.14f, 0.2f, 10); } Bx(M("#F6F8FF", 0.9f), e * 0.68f, 0.56f, -2.12f, 0.36f, 0.08f, 0.1f); Bx(M("#B3151B", 0.6f), e * 0.62f, 0.62f, 2.03f, 0.5f, 0.07f, 0.05f); }
        }

        /// 48 by 40 m of carpet, marble columns, a gilded ceiling and chandeliers. Roulette in the middle, cards at the sides, machines along the wall.
        void Hall(float Y)
        {
            const float x0 = 1006, x1 = 1054, z0 = -196, z1 = -156, H = 11; var k = K(1030, -176); void Bx(Material m, float a, float b, float y0, float y1, float c, float d) => B(k, m, a, b, Y + y0, Y + y1, c, d); var carpet = M("#7A1F2C", 0.08f); var felt = M("#1E6B45", 0.08f); var oak = PocketPet.Look.Wood("#5A3420"); var wallM = M("#E9D9B4", 0.2f); var cloth = M("#8E1F24", 0.15f);
            k.Ground(EuroTex.Slabs("#E6DCC8"), L.R(x0, z0, x1, z1 + 2), Y + 0.03f, 0.4f); k.Ground(carpet, L.R(x0 + 5, z0 + 5, x1 - 5, z1 - 4), Y + 0.045f, 0.4f); foreach (var (a, b, c, d) in new[] { (x0, x0 + 0.12f, z0, z1), (x1 - 0.12f, x1, z0, z1), (x0, x1, z0, z0 + 0.12f), (x0, 1026, z1 - 0.12f, z1), (1034, x1, z1 - 0.12f, z1) }) { Bx(wallM, a, b, 0, H, c, d); Bx(oak, a - 0.05f, b + 0.05f, 0, 1.2f, c - 0.05f, d + 0.05f); Bx(gold, a - 0.08f, b + 0.08f, 8.8f, 9.1f, c - 0.08f, d + 0.08f); } Bx(wallM, 1026, 1034, 5, H, z1 - 0.12f, z1);
            Bx(M("#D9C79A", 0.2f), x0, x1, H, H + 0.2f, z0, z1); for (int i = 0; i < 6; i++) for (int j = 0; j < 5; j++) { float x = x0 + 4 + i * 8, z = z0 + 4 + j * 8; Bx(M((i + j) % 2 == 0 ? "#6E93A8" : "#C9A98A", 0.2f), x - 3, x + 3, H - 0.06f, H, z - 3, z + 3); foreach (int e in new[] { -1, 1 }) { Bx(gold, x - 3.3f, x + 3.3f, H - 0.25f, H, z + e * 3.15f - 0.15f, z + e * 3.15f + 0.15f); Bx(gold, x + e * 3.15f - 0.15f, x + e * 3.15f + 0.15f, H - 0.25f, H, z - 3.3f, z + 3.3f); } }
            foreach (float x in new[] { x0 + 6, x1 - 6 }) foreach (float z in new[] { z0 + 8, z0 + 20, z0 + 32 }) { Town.EuroColumn(k, marble, P(x, Y, z), 0.55f, H - 0.4f, true); Solid(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f); } foreach (var (x, z) in new[] { (1030f, -168f), (1030f, -184f), (1018f, -176f), (1042f, -176f) }) { k.Tube(gold, P(x, Y + H, z), P(x, Y + 7.6f, z), 0.04f, 6, false); foreach (var (r, y) in new[] { (1.8f, 7.4f), (1.1f, 8.1f) }) { k.Ring(gold, P(x, Y + y, z), r, 0.1f, 18); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Dome(warm, P(x + Mathf.Cos(a) * r, Y + y + 0.1f, z + Mathf.Sin(a) * r), 0.09f, 0.3f, 6, 3); k.Tube(M("#EAF4F8", 0.95f), P(x + Mathf.Cos(a) * r, Y + y, z + Mathf.Sin(a) * r), P(x + Mathf.Cos(a) * r, Y + y - 0.4f, z + Mathf.Sin(a) * r), 0.04f, 4, true, 0.01f); } } }
            void Chair(float x, float z, float yaw) { var q = Quaternion.Euler(0, yaw, 0); var p = P(x, Y, z); k.Box(cloth, p + Vector3.up * 0.47f, new Vector3(0.5f, 0.1f, 0.5f), q, Vector2.one, true, true); k.Box(cloth, p + q * new Vector3(0, 0.85f, -0.24f), new Vector3(0.5f, 0.6f, 0.06f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Cyl(gold, p + q * new Vector3(e * 0.2f, 0, f * 0.2f), 0.025f, 0.45f, 5, false); }
            foreach (float z in new[] { -168f, -184f }) { Bx(oak, 1026, 1034, 0, 0.82f, z - 1.3f, z + 1.3f); Bx(felt, 1026.1f, 1033.9f, 0.82f, 0.86f, z - 1.2f, z + 1.2f); Solid(1026, z - 1.3f, 1034, z + 1.3f); var w = P(1027.6f, Y + 0.86f, z); k.Cyl(oak, w, 0.9f, 0.16f, 24); if (z < -170) Turntable(k, w + Vector3.up * 0.16f); for (int i = 0; i < 12; i++) for (int j = 0; j < 3; j++) Bx(M((i + j) % 2 == 0 ? "#B3151B" : "#17181A"), 1029.2f + i * 0.36f, 1029.5f + i * 0.36f, 0.86f, 0.865f, z - 0.6f + j * 0.42f, z - 0.24f + j * 0.42f); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { Chair(1028 + i * 1.7f, z + e * 1.75f, e > 0 ? 180 : 0); if ((i + (e > 0 ? 1 : 0)) % 2 == 0) Someone(1028 + i * 1.7f, Y + 0.5f, z + e * 1.75f, e > 0 ? 180 : 0, true); } Someone(1025.3f, Y, z, 90); }
            foreach (var (x, face) in new[] { (1016f, 90f), (1044f, -90f) }) foreach (float z in new[] { -170f, -182f }) { var c = P(x, Y, z); k.Cyl(oak, c, 0.3f, 0.8f, 10); k.Cyl(oak, c + Vector3.up * 0.78f, 1.5f, 0.1f, 20); k.Disc(felt, c + Vector3.up * 0.89f, 1.38f, 20); Solid(x - 1.3f, z - 1.3f, x + 1.3f, z + 1.3f); Someone(x - Mathf.Sin(face * Mathf.Deg2Rad) * 1.8f, Y, z, face); for (int i = 0; i < 3; i++) { float a = (face + (i - 1) * 50) * Mathf.Deg2Rad; Chair(x + Mathf.Sin(a) * 2, z + Mathf.Cos(a) * 2, a * Mathf.Rad2Deg + 180); } for (int i = 0; i < 5; i++) k.Box(white, c + Quaternion.Euler(0, face, 0) * new Vector3(-0.5f + i * 0.25f, 0.9f, 0.3f), new Vector3(0.14f, 0.01f, 0.2f), face + i * 5, 1, true, true); }
            for (int i = 0; i < 12; i++) { float x = 1011 + i * 3.4f, z = z0 + 0.9f; if (Mathf.Abs(x - 1030) < 0.1f) continue; var tint = Shapes.Glow(Shapes.Hex(new[] { "#E8B93A", "#C8322E", "#2F8FD0", "#8E5AC8" }[i % 4])); Bx(M("#2A2C34", 0.6f), x - 0.45f, x + 0.45f, 0, 2, z - 0.4f, z + 0.4f); Bx(tint, x - 0.38f, x + 0.38f, 1.1f, 1.7f, z + 0.38f, z + 0.43f); Bx(gold, x - 0.45f, x + 0.45f, 2, 2.3f, z - 0.3f, z + 0.3f); Solid(x - 0.45f, z - 0.4f, x + 0.45f, z + 0.4f); }
            Bx(oak, 1046, 1053, 0, 1.1f, -162, -161); Bx(marble, 1045.8f, 1053, 1.1f, 1.18f, -162.2f, -160.8f); Solid(1046, -162, 1053, -161); Someone(1049.5f, Y, -160, 180); for (int i = 0; i < 14; i++) k.Cyl(M(new[] { "#7A1F24", "#C9A24A", "#214A2E" }[i % 3], 0.7f), P(1046.6f + i * 0.45f, Y + 1.18f, -160.95f), 0.05f, 0.34f, 7, true, 0.5f, 0.025f);
            Aurelia.DoorSpot At3(float x, float z, float face) => new Aurelia.DoorSpot { Door = P(x, Y, z), Stand = P(x, Y, z) - Quaternion.Euler(0, face, 0) * Vector3.forward * 2.2f, Face = face, Ok = true }; Tables["cards"] = At3(1016, -170, -90); Tables["wheel"] = At3(1031, -168, 180); Tables["slots"] = At3(1021.2f, z0 + 0.9f, 180);
        }

        /// A roulette wheel's moving part, its foot at the point given.
        static void Turntable(Kit k, Vector3 w)
        {
            k.Cyl(M("#2A1A12", 0.5f), w, 0.78f, 0.03f, 24); for (int i = 0; i < 37; i++) { float a = i * Mathf.PI * 2 / 37; k.Box(M(i == 0 ? "#1E6B45" : i % 2 == 0 ? "#B3151B" : "#17181A", 0.4f), w + new Vector3(Mathf.Cos(a) * 0.62f, 0.04f, Mathf.Sin(a) * 0.62f), new Vector3(0.18f, 0.02f, 0.09f), -a * Mathf.Rad2Deg, 1, true, true); } k.Cyl(M("#C9A227", 0.8f), w + Vector3.up * 0.02f, 0.12f, 0.24f, 10); foreach (int e in new[] { 0, 90 }) k.Box(M("#C9A227", 0.8f), w + Vector3.up * 0.2f, new Vector3(0.5f, 0.03f, 0.04f), e, 1, true, true);
        }
        public static readonly Vector3 WheelAt = new Vector3(-6000 + 1027.6f, CasY + 1.02f, -15400 - 168);
        /// The wheel you bet on, and its ball.
        public static (Transform wheel, Transform ball) SpinningWheel(Transform parent)
        {
            var go = new GameObject("Roulette wheel"); go.transform.SetParent(parent, false); go.transform.position = WheelAt; var k = new Kit(); Turntable(k, Vector3.zero); k.Build(go.transform, "Wheel", true, true); var b = new GameObject("Ball"); b.transform.SetParent(parent, false); b.transform.position = WheelAt + new Vector3(0.6f, 0.05f, 0); var kb = new Kit(); kb.Dome(M("#F4F4F0", 0.8f), Vector3.zero, 0.035f, 0.07f, 10, 5); kb.Build(b.transform, "Ball", false, true); return (go.transform, b.transform);
        }

        /// The tunnel along the water: the road runs through, half open to the sea, with the hotel on top of it.
        void Tunnel()
        {
            const float a = 935, b = 1072, z = -396, H = 6.4f; var con = PocketPet.Look.Concrete(1); for (float x = a; x < b; x += 45.7f) { float e = Mathf.Min(b, x + 45.7f); var k = K(x + 22, z); B(k, con, x, e, 0, H, z + 8, z + 10); B(k, con, x, e, H, H + 1, z - 8, z + 10); for (float g = x + 3; g < e; g += 7.6f) { B(k, con, g - 0.4f, g + 0.4f, 0, H, z - 7.8f, z - 7); Solid(g - 0.4f, z - 7.8f, g + 0.4f, z - 7); k.Box(glow, P(g, H - 0.05f, z + 2.6f), new Vector3(3, 0.08f, 0.35f), 0, 1, true, true); k.Box(glow, P(g, H - 0.05f, z - 2.6f), new Vector3(3, 0.08f, 0.35f), 0, 1, true, true); } B(k, white, x, e, 1.6f, 2.4f, z + 7.95f, z + 8); } Solid(a, z + 8, b, z + 10);
            foreach (var (x, yaw) in new[] { (a, -90f), (b, 90f) }) Letters(P(x + (yaw < 0 ? -0.05f : 0.05f), H + 0.5f, z), yaw, "TUNNEL LOUIS II", "#2A2C2E", 9, 0.6f);
            // The hotel: six floors of balconies stepping back up the slope.
            var k2 = K(1004, -386); for (int f = 0; f < 6; f++) { float y = H + 1 + f * 3.3f, zf = z - 6 + f * 1.8f; B(k2, cream, a + 3, b - 3, y, y + 3.3f, zf, z + 10); B(k2, glass, a + 4, b - 4, y + 0.4f, y + 2.7f, zf - 0.06f, zf); B(k2, white, a + 2.6f, b - 2.6f, y - 0.1f, y + 0.12f, zf - 1.8f, zf); B(k2, Town.Fit.HouseGlass, a + 2.6f, b - 2.6f, y + 0.12f, y + 1, zf - 1.78f, zf - 1.72f); for (float x = a + 3; x < b - 2; x += 5.24f) B(k2, white, x - 0.12f, x + 0.12f, y, y + 3.2f, zf - 1.8f, zf + 0.05f); } Letters(P(1004, H + 22, z + 4.4f), 180, "GRAND HÔTEL DU PORTIER", "#1F4E8C", 40, 2);
        }

        /// The towers and terraces up the mountain, with palms and pools in between.
        IEnumerator Towers()
        {
            var r = new System.Random(44); int seed = 2600; bool Free(float x0, float z0, float x1, float z1) { for (float x = x0; x <= x1 + 0.1f; x += (x1 - x0) / 3) for (float z = z0; z <= z1 + 0.1f; z += (z1 - z0) / 3) if (NearWay(x, z, 2.4f) || NearLap(new Vector2(x, z), 8.4f)) return false; return true; }
            void Row(float x0, float x1, float z, float deep, int low, int high, string look, bool shops) { for (float x = x0; x < x1;) { float w = 12 + r.Next(4) * 3; if (Free(x, z, x + w, z + deep)) Terrace(x, z, x + w, z + deep, look, low + r.Next(high - low + 1), seed, 15, shops); seed++; x += w + (r.Next(4) == 0 ? 6 : 0.02f); } }
            Row(500, 640, -164, 13, 4, 6, "riviera", true); Row(700, 868, -150, 13, 5, 7, "haussmann", true); Row(500, 860, -126, 13, 4, 6, "riviera", false); yield return null; Row(500, 960, -70, 13, 4, 7, "riviera", true); Row(1000, 1250, -66, 14, 5, 7, "haussmann", true); yield return null; Row(480, 1240, -44, 13, 4, 7, "riviera", false); Row(480, 1240, -8, 13, 4, 6, "riviera", true); yield return null; Row(480, 1240, 58, 13, 3, 5, "riviera", true); Row(1210, 1270, -190, 13, 4, 6, "riviera", false);
            // Glass and white: the tall ones.
            foreach (var (x, z, w, d, n, c) in new[] { (560f, 92f, 22f, 16f, 26, "#EFEDE6"), (690f, 96f, 26f, 15f, 21, "#E6DCCB"), (830f, 90f, 20f, 20f, 32, "#F4F4F2"), (960f, 94f, 28f, 15f, 24, "#DDE3E6"), (1110f, 88f, 20f, 18f, 28, "#F1E6D6"), (1212f, 70f, 24f, 16f, 20, "#EAEAEA"), (1330f, -40f, 24f, 18f, 23, "#F2EEE4"), (1330f, -200f, 26f, 18f, 27, "#E4E8EA") })
            {
                float y = Height(x, z), low = Height(x, z - d / 2) - 1; var k = K(x, z); var body = M(c, 0.3f); B(k, body, x - w / 2 + 0.8f, x + w / 2 - 0.8f, low, y + n * 3.1f, z - d / 2 + 0.8f, z + d / 2 - 0.8f); Solid(x - w / 2, z - d / 2, x + w / 2, z + d / 2); for (int f = 0; f < n; f++) { float h = y + 1 + f * 3.1f; B(k, body, x - w / 2, x + w / 2, h - 0.2f, h, z - d / 2, z + d / 2); foreach (int e in new[] { -1, 1 }) { float zz = z + e * (d / 2 - 0.76f); B(k, dark, x - w / 2 + 1.4f, x + w / 2 - 1.4f, h + 0.1f, h + 2.4f, Mathf.Min(zz, zz + e * 0.02f), Mathf.Max(zz, zz + e * 0.02f)); float gz = z + e * (d / 2 - 0.05f); B(k, Town.Fit.HouseGlass, x - w / 2, x + w / 2, h, h + 1, gz - 0.02f, gz + 0.02f); float xx = x + e * (w / 2 - 0.76f); B(k, dark, Mathf.Min(xx, xx + e * 0.02f), Mathf.Max(xx, xx + e * 0.02f), h + 0.1f, h + 2.4f, z - d / 2 + 1.4f, z + d / 2 - 1.4f); } } B(k, body, x - 4, x + 4, y + n * 3.1f, y + n * 3.1f + 3, z - 3, z + 3); yield return null;
            }
            { float x = 830, z = 78; Someone(x, Height(x, z), z, 180); } for (int i = 0; i < 70; i++) { float x = 470 + (float)r.NextDouble() * 800, z = -140 + (float)r.NextDouble() * 330; if (!Free(x - 2, z - 2, x + 2, z + 2) || L.Hit(new Vector2(x + L.Origin.x, z + L.Origin.y))) continue; Trees(i % 3 == 0 ? Town.EuroPlant.Cypress : i % 3 == 1 ? Town.EuroPlant.Umbrella : Town.EuroPlant.Oleander, i % 3 == 2 ? 4 : 8, x, z); } Grove(900, 400, 0, 460, 90, 12, Town.EuroPlant.Umbrella, Town.EuroPlant.Olive, Town.EuroPlant.Cypress);
        }

        void MonacoSpots()
        {
            Counter("bistro", 786, -150, "STARS ET BARS", "#FFFFFF", "#C8322E"); Counter("seafood", 720, -150, "QUAI DES ARTISTES", "#F6EBD2", "#1F4E8C"); Counter("cafe", 984, -140, "CAFÉ DE PARIS", "#F6EBD2", "#1F4E3C"); Counter("crepe", 560, -390, "LA MONTGOLFIÈRE", "#FFFFFF", "#C9643A"); Doors["monacopent"] = FrontDoor(1090, -128, "RÉSIDENCE MIRABEAU", "#F6EBD2", "#2A2C34", true); Stroll(500, -178, 630, -186); Stroll(1010, -74, 1240, -74);
        }
    }
}
