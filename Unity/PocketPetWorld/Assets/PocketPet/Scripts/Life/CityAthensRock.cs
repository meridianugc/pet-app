using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Athens on its hills: the Acropolis and the theatres leaning on it, the white village somebody from the islands put up in one night,
    /// the marble stadium, and Lycabettus with its red cable car.
    public partial class Athens
    {
        void OuterRoads()
        {
            Graded(Road("Attiki Odos", Town.WayCountry, 9, true, Smooth(2, 93, -456.2f, 93, -560, 110, -700, 190, -850, 212, -930, 212, -996)), 0, 0);
            Graded(Road("Leoforos Syngrou", Town.WayCountry, 9, true, Smooth(3, -201, -456.2f, -201, -520, -230, -570, -300, -588, -420, -588, -560, -588, -660, -590, -700, -560)), 0, 0);
            Graded(Road("Leoforos Poseidonos", Town.WayCountry, 8, true, Smooth(2, -226, -574, -160, -584, -60, -584, 40, -590, 95, -600)), 0, 0);
            { var w = rockWay = Road("Dionysiou Areopagitou", Town.WayCountry, 7, true, Smooth(3, -400.2f, -180, -450, -186, -560, -196, -680, -192, -770, -160, -812, -100, -810, -40, -770, 0, -730, 2, -690, 1)); Graded(w, s => Up1(s, w.Len, 200, 16, Rock)); }
            { var w = capeWay = Road("Sounion road", Town.WayCountry, 7, true, Smooth(3, -700, -560, -720, -520, -720, -440, -760, -390, -840, -380, -880, -420, -870, -470, -850, -494)); Graded(w, s => Up1(s, w.Len, 40, 14, Cape)); }
            { var w = lykaWay = Road("Sarantapichou", Town.WayCountry, 7, true, Smooth(3, 472.2f, 264, 540, 280, 600, 340, 690, 350, 790, 330, 860, 250, 862, 150, 810, 70, 740, 40, 690, 50, 672, 80, 670, 108)); Graded(w, s => Up1(s, w.Len, 60, 14, Lyka)); }
            Graded(Road("Archimidous", Town.WayCountry, 9, true, 472.2f, -180, 512, -180, 526, -200, 526, -300), 0, 0); Graded(Road("Leoforos Mesogeion", Town.WayCountry, 9, true, 472.2f, -90, 990, -90), 0, 0);
            teleferik = SlopeCut(500, 150, 616, 150, 0, Lyka, 5); Paint("#E2D9C4", -684, -50, -506, 52, 2); Paint("#F4F1E8", 526, -290, 730, -210, 2); Paint("#F4F1E8", 642, 118, 702, 184, 2); Paint("#F6F4EE", -452, -86, -406, 88, 1);
        }
        void OuterSights()
        {
            Sight("The Acropolis", -690, 1, 90); Sight("The Parthenon", -500, -12, -90); Sight("Theatre of Herodes Atticus", -610, -182, 0); Sight("Theatre of Dionysus", -540, -178, 0); Sight("Anafiotika", -403, 10, -90); Sight("Kallimarmaro", 530, -250, 90); Sight("The cable car", 490, 158, 90); Sight("Lycabettus", 672, 118, 0); Sight("Piraeus", -470, -621, 180); Sight("The ferry gate", -560, -620, 180); Sight("Zea marina", -350, -604, 180); Sight("The Riviera", -170, -600, 180); Sight("Sounion", -845, -498, 180);
        }
        bool Free(float x, float z)
        {
            bool In(float x0, float z0, float x1, float z1) => x > x0 && x < x1 && z > z0 && z < z1; return !(x > -416 && x < 490 && z > -470 && z < 384 || NearWay(x, z, 9) || OnPad(x, z, 6) || Built(x, z) || IsWet(Rect.MinMaxRect(x - 6, z - 6, x + 6, z + 6)) || In(80, 360, 240, 800) || In(500, -310, 760, -190) || In(-660, -172, -490, -100) || In(-660, -650, -40, -560) || In(488, 138, 640, 162) || In(-462, -96, -400, 96) || In(-516, -26, -426, -14));
        }

        IEnumerator Outer()
        {
            yield return Acropolis(); yield return Theatres(); yield return Island(); yield return Stadium(); yield return Lycabettus(); yield return Piraeus(); yield return Riviera(); yield return Sounion();
            foreach (var w in new[] { rockWay, lykaWay, capeWay }) yield return GuardRails(w, 1.1f, steel, 9, w == lykaWay);
            yield return Suburbs(); yield return Shores(new[] { SeaW, SeaE }, Low, (x, z) => false, Harbor, Rect.MinMaxRect(-296, -640, -40, -620)); CanalWalls(Low, granite, pent, Rect.MinMaxRect(-648, -888, -632, -648), Rect.MinMaxRect(-304, -888, -288, -648)); yield return null;
            var r = new System.Random(151); int n = 0; for (int i = 0; i < 1700 && n < 300; i++) { float x = Mathf.Lerp(-985, 985, (float)r.NextDouble()), z = Mathf.Lerp(-620, 780, (float)r.NextDouble()); if (!Free(x, z)) continue; n++; bool hill = x > 480 && x < 880 && z > 0 && z < 340; Town.EuroTree(L, G(x, z), hill ? (n % 4 == 0 ? Town.EuroPlant.Cypress : Town.EuroPlant.Pine) : n % 5 == 0 ? Town.EuroPlant.Cypress : n % 5 == 1 ? Town.EuroPlant.Umbrella : Town.EuroPlant.Olive, (hill ? 8 : 5) + n % 4); if (n % 40 == 0) yield return null; }
            for (int i = 0; i < 6; i++) Town.EuroSheep(L, G(-900 + i * 31 % 130, 240 + i * 23 % 90), i * 71, i);
            // Bare gray mountains all round, islands lying in the haze to the south.
            Beyond("Hymettus and Parnitha", 1900, 80, (x, z) => { if (z < -760 && x < 40 || z < -600 && x < -960) { float a = Rough(x * 0.7f + 300, z * 0.9f); return a > 0.35f && z < -1700 ? (a - 0.35f) * 260 : -6; } float f = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z + 300)); return 3 + 4 * (0.5f + 0.5f * Rough(x, z)) + Soft(1050, 1800, f) * (150 + 90 * Rough(x * 0.6f, z * 0.6f)); }, (x, z, y, sl) => y < -2 && sl < 0.1f ? water : sl > 0.7f || y > 120 ? rock : Rough(x * 4, z * 4) > 0.1f ? pine : straw);
        }
        /// White boxes with awnings, in every direction, up to where the mountain says no.
        IEnumerator Suburbs()
        {
            int n = 0; foreach (var (x0, z0, x1, z1) in new[] { (-960f, 180f, -430f, 700f), (-420f, 420f, 60f, 760f), (260f, 420f, 960f, 760f), (780f, -70f, 960f, 380f), (500f, -560f, 960f, -330f), (240f, -640f, 480f, -480f), (-180f, -550f, 70f, -480f) }) for (float x = x0; x < x1; x += 34) for (float z = z0; z < z1; z += 32)
            {
                n++; if ((n * 7) % 9 == 0) continue; float cx = x + (n * 13 % 7 - 3), cz = z + (n * 5 % 7 - 3); if (!Free(cx, cz) || !Free(cx - 9, cz - 9) || !Free(cx + 9, cz + 9) || !Free(cx + 9, cz - 9) || !Free(cx - 9, cz + 9)) continue; float a = Height(cx - 9, cz - 9), b = Height(cx + 9, cz + 9), c = Height(cx - 9, cz + 9), d = Height(cx + 9, cz - 9); if (Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, d)) - Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d)) > 3) continue; float w = 7 + n % 3, dd = 6.5f + n % 4 * 0.7f; House(cx - w, cz - dd, cx + w, cz + dd, "athens", 2 + n * 5 % 4, 9000 + n, 15, -1, false); built.Add(Rect.MinMaxRect(cx - w - 1, cz - dd - 1, cx + w + 1, cz + dd + 1)); if (n % 6 == 0) yield return null;
            }
        }

        // ---------- The rock ----------

        public static readonly Vector3 PromaSpot = A3(-648, Rock, 14);
        /// Finished in 438 BC in nine years, with a budget row. Church, mosque, gunpowder store, ruin, building site. Still the best thing in any town it's a copy in.
        IEnumerator Acropolis()
        {
            Raise = Rock; try
            {
                K(-640, 1).Ground(pentD, L.R(-684, -50, -595, 52), Raise + 0.012f, 0.2f); K(-550, 1).Ground(pentD, L.R(-595, -50, -506, 52), Raise + 0.012f, 0.2f); K(-600, 14).Ground(pent, L.R(-650, 7, -512, 14), Raise + 0.028f, 0.5f); K(-692, 3).Ground(pentD, L.R(-699, -30, -684, 34), Raise + 0.012f, 0.2f); void Edge(float x0, float z0, float x1, float z1) { var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, pentD, x0, x1, -1.5f, 1.3f, z0, z1); B(k, pent, x0 - 0.12f, x1 + 0.12f, 1.3f, 1.5f, z0 - 0.12f, z1 + 0.12f, true); Solid(x0, z0, x1, z1); } for (float x = -684; x < -507; x += 22) { float e = Mathf.Min(-506, x + 22); Edge(x, -50.6f, e, -49.6f); Edge(x, 51.6f, e, 52.6f); } foreach (var (a, b) in new[] { (-50f, -28f), (-28, -4), (6, 28), (28, 52) }) Edge(-684.6f, a, -683.6f, b); yield return null;
                foreach (var (a, b) in new[] { (-49f, -23f), (-17, 51) }) Town.EuroRailing(L, steel, P(-507, 0, a), P(-507, 0, b), 1.1f);
                Temple(At(-670, 1, 90), 10.6f, 14, 8.6f, 0.78f, 6, 4, 0.9f, pent, false, false, (side, i) => side < 2 || i == 1, stripes: pentD); yield return null;
                // The Parthenon.
                {
                    var s = At(-636, -14, 90); const float W = 15.4f, D = 69.4f, H = 10.4f, S = 1.5f; Temple(s, W, D, H, 0.95f, 8, 17, S, pent, false, false, (side, i) => side != 3 || i < 8 || i > 10, stripes: pentD); yield return null; Kit At1(float v) { var c = s.W(0, 0, v) - P(0, 0, 0); return K(c.x, c.z); }
                    float top = S + H + H * 0.13f * 2.3f; Town.EuroPediment(At1(0), pent, pent, s.W(-W, top, 0), s.W(W, top, 0), 4.2f, 1.4f); for (int i = 0; i < 5; i++) if (i != 1) Town.EuroStatue(At1(0), pentD, s.W(-6 + i * 3, top + 0.2f, -0.5f), i == 2 ? 3 : 1.8f, s.Yaw + 180, i); { var k = At1(D); foreach (int e in new[] { -1, 1 }) { Vector3 a = s.W(e * W, top, D), b = s.W(e * (W - 7), top, D), c = s.W(e * (W - 7), top + 1.9f, D), o = s.W(0, 0, 1.4f) - s.W(0, 0, 0); foreach (var (p, q, t) in new[] { (a, b, c), (b, a, c) }) { k.Tri(pent, p, t, q, Vector2.zero, Vector2.one, Vector2.right); k.Tri(pent, p - o, t - o, q - o, Vector2.zero, Vector2.one, Vector2.right); } k.Face(pent, a, c, c - o, a - o, Vector2.one * 0.3f); k.Face(pent, a - o, c - o, c, a, Vector2.one * 0.3f); k.Face(pent, b, b - o, c - o, c, Vector2.one * 0.3f); k.Face(pent, c, c - o, b - o, b, Vector2.one * 0.3f); } }
                    // Inside: the long walls, half as high as they were, and a yellow crane that's been here longer than some countries.
                    foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float v = 9 + i * 6.4f, h = 3.4f + (i * 5 + e + 2) % 5 * 1.5f; if (e > 0 && i is 3 or 4) h = 1.1f; float a = e < 0 ? -9.8f : 8.8f; s.Box(At1(v), pentD, a, a + 1, S, S + h, v, v + 6.4f); s.Solid(a, a + 1, v, v + 6.4f); } foreach (float v in new[] { 9f, 59.2f }) foreach (int e in new[] { -1, 1 }) { s.Box(At1(v), pentD, e < 0 ? -9.8f : 2.4f, e < 0 ? -2.4f : 9.8f, S, S + 6.4f, v, v + 1); s.Solid(e < 0 ? -9.8f : 2.4f, e < 0 ? -2.4f : 9.8f, v, v + 1); }
                    { var k = At1(34); var y = M("#F2B81E", 0.4f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(y, s.W(a * 0.8f + 4, S, 34 + b * 0.8f), s.W(a * 0.8f + 4, 24, 34 + b * 0.8f), 0.09f, 4); for (int i = 0; i < 11; i++) for (int f = 0; f < 4; f++) { float a = f * Mathf.PI / 2 + Mathf.PI / 4, c = a + Mathf.PI / 2; k.Tube(y, s.W(4 + Mathf.Cos(a) * 1.13f, S + i * 2, 34 + Mathf.Sin(a) * 1.13f), s.W(4 + Mathf.Cos(c) * 1.13f, S + i * 2 + 2, 34 + Mathf.Sin(c) * 1.13f), 0.05f, 4, false); } s.Solid(3, 5, 33, 35); k.Tube(y, s.W(4, 24, 34), s.W(-7, 24.6f, 52), 0.24f, 4); k.Tube(y, s.W(4, 24, 34), s.W(7, 24, 28), 0.3f, 4); s.Box(k, pentD, 6, 8, 23, 24.2f, 27, 29); k.Tube(iron, s.W(-5, 24.4f, 48.6f), s.W(-5, 9, 48.6f), 0.03f, 3); s.Box(k, pent, -5.8f, -4.2f, 7.8f, 9, 47.8f, 49.4f); }
                    for (int i = 0; i < 12; i++) { float v = 14 + i * 3.6f, u = i % 2 == 0 ? -6.8f : 6.6f; if (Mathf.Abs(v - 34) < 3) continue; s.Box(At1(v), i % 3 == 0 ? pent : pentD, u - 0.8f, u + 0.8f, S, S + 0.9f, v, v + 1.1f); s.Solid(u - 0.8f, u + 0.8f, v, v + 1.1f); }
                }
                yield return null;
                // The Erechtheion: a temple on two levels for three gods, and six women holding up a porch.
                {
                    var s = At(-574, 34, -90); var k = K(-580, 34); Temple(s, 5.6f, 22, 6.6f, 0.36f, 6, 4, 0.9f, pent, false, true, (side, i) => side == 0, stripes: pentD); foreach (int e in new[] { -1, 1 }) { s.Box(k, pent, e < 0 ? -5.4f : 4.7f, e < 0 ? -4.7f : 5.4f, 0.9f, 7.5f, 3.4f, 21.6f); s.Solid(e < 0 ? -5.4f : 4.7f, e < 0 ? -4.7f : 5.4f, 3.4f, 21.6f); s.Box(k, pentD, e < 0 ? -5.5f : 4.6f, e < 0 ? -4.6f : 5.5f, 7.5f, 9, 0.2f, 21.8f); } s.Box(k, pent, -4.7f, 4.7f, 0.9f, 7.5f, 20.9f, 21.6f); s.Solid(-4.7f, 4.7f, 20.9f, 21.6f); for (int i = 0; i < 3; i++) Opening(k, s.In(0, 0, 21.6f, 180), -3 + i * 3, 3.4f, 1.2f, 3, false, pentD, dark, 0.15f); Town.EuroPediment(k, pent, pent, s.W(-5.6f, 9.4f, 0.1f), s.W(5.6f, 9.4f, 0.1f), 1.7f, 1);
                    float px = -591, pz = 28.6f; B(k, pent, px - 3.4f, px + 3.4f, 0, 1.9f, pz - 4, pz); Solid(px - 3.4f, pz - 4, px + 3.4f, pz); foreach (var (x, z) in new[] { (px - 2.8f, pz - 3.5f), (px - 0.95f, pz - 3.5f), (px + 0.95f, pz - 3.5f), (px + 2.8f, pz - 3.5f), (px - 2.8f, pz - 1.4f), (px + 2.8f, pz - 1.4f) }) { Town.EuroStatue(k, pent, P(x, 1.9f, z), 2.7f, 180, 0); k.Cyl(pent, P(x, 4.5f, z), 0.2f, 0.4f, 8, true, 0.5f, 0.42f); } B(k, pent, px - 3.5f, px + 3.5f, 4.9f, 5.7f, pz - 4.1f, pz, true); B(k, pentD, px - 3.7f, px + 3.7f, 5.7f, 5.9f, pz - 4.3f, pz, true); Trees(Town.EuroPlant.Olive, 6, -604, 34);
                }
                Temple(At(-656, -38, -90), 2.9f, 8.4f, 4, 0.27f, 4, 4, 0.6f, pent, true, true, (side, i) => side < 2, pent, stripes: pentD); { var k = K(-660, -38); var s = At(-656, -38, -90); s.Box(k, pent, -2.4f, 2.4f, 0.6f, 4.6f, 2, 6.4f); s.Solid(-2.4f, 2.4f, 2, 6.4f); Opening(k, s.In(0, 0, 2), 0, 0.6f, 1.2f, 2.8f, false, pentD, dark, 0.1f); } yield return null;
                // Athena who fights first: nine meters of bronze. Sailors steered by her spear.
                { var k = K(-648, 24); B(k, pentD, -650, -646, 0, 1.6f, 22, 26); Solid(-650, 22, -646, 26); Town.EuroStatue(k, bronze, P(-648, 1.6f, 24), 8.6f, 270, 1); k.Tube(gilt, P(-649.8f, 1.6f, 22.6f), P(-649.8f, 12.4f, 22.6f), 0.08f, 6); k.Cyl(gilt, P(-649.8f, 12.4f, 22.6f), 0.2f, 0.9f, 6, false, 0.5f, 0.01f); k.Tube(bronze, P(-647, 4, 25.7f), P(-647.3f, 4, 25.9f), 1.5f, 16); }
                { var k = K(-514, 1); k.Disc(pent, P(-514, 0.045f, 20), 4, 20); FlagPole(-512, 20, 14, 90); for (int i = 0; i < 3; i++) { k.Cyl(steel, P(-509, 0, -8 + i * 6), 0.06f, 1.1f, 6); k.Box(steel, P(-509, 1.3f, -8 + i * 6), new Vector3(0.6f, 0.34f, 0.4f), 0, 1, true, true); SolidPoly(-509, -8 + i * 6, 0.2f, 6, 0); } } for (int i = 0; i < 34; i++) { float x = -676 + i * 47 % 166, z = i % 2 == 0 ? 40 + i % 5 * 2 : -46 + i % 4 * 3; if (x < -648 && z < -26 || x > -600 && x < -570 && z > 22) continue; var k = K(x, z); if (i % 4 == 0) { k.Cyl(pent, P(x, 0, z), 0.8f, 0.9f, 12); SolidPoly(x, z, 0.85f, 8, 0); } else { k.Box(i % 2 == 0 ? pent : pentD, P(x, 0.4f, z), new Vector3(1.7f, 0.8f, 1), i * 40, 0.4f, true, true); SolidPoly(x, z, 0.8f, 6, i); } }
                foreach (var (x, z, y) in new[] { (-642f, 8f, 100f), (-630, 11, 180), (-600, 10, 200), (-560, 9, 210), (-520, 8, 90), (-516, -20, 90), (-552, -14, 270), (-655, 10, 80), (-584, 16, 0), (-511, 16, 80) }) Someone(x, 0.05f, z, y); Benches(-540, 20, -524, 20, 2, 180); Cat(-618, 0.03f, 18, 70, 3); Cat(-646, 1.63f, 21.6f, 200, 0);
            }
            finally { Raise = 0; }
            Stairway(pent, 1.7f, -430, 0, -20, -466, 19, -20, -471, 19, -20, -508.4f, Rock, -20); yield return null;
        }

        // ---------- Stone seats ----------

        /// Rows of seats behind a line that runs anticlockwise round the middle, each point with the way out: treads, risers, stairs up the marked pieces, and a walk round the top.
        IEnumerator Tiers(List<(Vector2 p, Vector2 n)> way, int rows, float deep, float y0, float high, Material seat, Material wall, string name, params int[] stairs)
        {
            float Ro = rows * deep, rim = 3.4f, y1 = y0 + high; Vector3 V(int i, float o, float y) { var q = way[i].p + way[i].n * o; return P(q.x, y, q.y); } Vector2 E(int i, float t, float o) => Vector2.Lerp(way[i].p + way[i].n * o, way[i + 1].p + way[i + 1].n * o, t);
            for (int i = 0; i + 1 < way.Count; i++)
            {
                var c = E(i, 0.5f, Ro / 2); var k = K(c.x, c.y); bool stair = System.Array.IndexOf(stairs, i) >= 0; k.Face(wall, V(i + 1, 0, 0), V(i + 1, 0, y0), V(i, 0, y0), V(i, 0, 0), Vector2.one * 0.4f);
                for (int r = 0; r < rows; r++) { float a = r * deep, b = a + deep, y = y0 + r * high / rows, z = y + high / rows; k.Face(seat, V(i + 1, a, y), V(i + 1, b, y), V(i, b, y), V(i, a, y), Vector2.one * 0.4f); k.Face(seat, V(i + 1, b, y), V(i + 1, b, z), V(i, b, z), V(i, b, y), Vector2.one * 0.4f); }
                k.Face(wall, V(i + 1, Ro, y1), V(i + 1, Ro + rim, y1), V(i, Ro + rim, y1), V(i, Ro, y1), Vector2.one * 0.4f); k.Face(wall, V(i, Ro + rim, 0), V(i, Ro + rim, y1), V(i + 1, Ro + rim, y1), V(i + 1, Ro + rim, 0), Vector2.one * 0.3f);
                SolidShape(new[] { E(i, 0, Ro - 0.7f), E(i, 1, Ro - 0.7f), E(i, 1, Ro + rim - 0.3f), E(i, 0, Ro + rim - 0.3f) }, 0.25f, y1 - 0.6f); float len = (way[i + 1].p - way[i].p).magnitude + 0.01f; if (!stair) { SolidShape(new[] { E(i, 0, 0), E(i, 1, 0), E(i, 1, Ro + 0.12f), E(i, 0, Ro + 0.12f) }, 0.25f); Town.EuroRailing(L, steel, V(i, Ro + 0.1f, y1), V(i + 1, Ro + 0.1f, y1), 1); }
                else
                {
                    float w = 1.55f / len; SolidShape(new[] { E(i, 0, 0), E(i, 0.5f - w, 0), E(i, 0.5f - w, Ro - 0.2f), E(i, 0, Ro - 0.2f) }, 0.5f); SolidShape(new[] { E(i, 0.5f + w, 0), E(i, 1, 0), E(i, 1, Ro - 0.2f), E(i, 0.5f + w, Ro - 0.2f) }, 0.5f); foreach (int e in new[] { -1, 1 }) { var g0 = E(i, e < 0 ? 0 : 0.5f + w, Ro + 0.1f); var g1 = E(i, e < 0 ? 0.5f - w : 1, Ro + 0.1f); Town.EuroRailing(L, steel, P(g0.x, y1, g0.y), P(g1.x, y1, g1.y), 1); }
                    var n = ((way[i].n + way[i + 1].n) / 2).normalized; float yaw = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg; int m = rows * 2 + 3; for (int j = 0; j < m; j++) { float t = (j + 0.5f) / m, o = -1.4f + t * (Ro + 1.4f), h = y1 * (j + 1) / m; var q = E(i, 0.5f, 0) + n * o; k.Box(wall, P(q.x, h / 2, q.y), new Vector3(3, h, (Ro + 1.4f) / m + 0.02f), yaw, 0.4f, true, false); }
                    var foot = E(i, 0.5f, 0) - n * 1.5f; var head = E(i, 0.5f, 0) + n * Ro; var end = head + n * (rim * 0.6f); var d = new Abroad.Deck { Name = name, Half = 1.5f, Fill = true }; d.P.Add(P(foot.x, 0, foot.y)); d.P.Add(P(head.x, y1, head.y)); d.P.Add(P(end.x, y1, end.y)); L.Decks.Add(d.Close()); for (float o = 0.8f; o < Ro; o += 1.2f) { float o2 = Mathf.Min(o + 1.3f, Ro); SolidShape(new[] { E(i, 0, o), E(i, 1, o), E(i, 1, o2), E(i, 0, o2) }, 0.5f, y1 * (o + 1.5f) / (Ro + 1.5f) - 0.7f); }
                }
                Town.EuroRailing(L, steel, V(i, Ro + rim - 0.1f, y1), V(i + 1, Ro + rim - 0.1f, y1), 1); if (i % 6 == 5) yield return null;
            }
            foreach (int e in new[] { 0, way.Count - 1 }) { var c = way[e].p + way[e].n * Ro / 2; var k = K(c.x, c.y); for (int r = 0; r < rows; r++) { float a = r * deep, b = a + deep, y = y0 + r * high / rows; k.Face(wall, V(e, a, 0), V(e, a, y), V(e, b, y), V(e, b, 0), Vector2.one * 0.4f); k.Face(wall, V(e, b, 0), V(e, b, y), V(e, a, y), V(e, a, 0), Vector2.one * 0.4f); } k.Face(wall, V(e, Ro, 0), V(e, Ro, y1), V(e, Ro + rim, y1), V(e, Ro + rim, 0), Vector2.one * 0.4f); k.Face(wall, V(e, Ro + rim, 0), V(e, Ro + rim, y1), V(e, Ro, y1), V(e, Ro, 0), Vector2.one * 0.4f); Town.EuroRailing(L, steel, V(e, Ro + 0.1f, y1), V(e, Ro + rim - 0.1f, y1), 1); }
            for (int i = 1; i + 2 < way.Count; i++) if (System.Array.IndexOf(stairs, i) < 0 && Mathf.Abs(way[i].n.x * way[i].n.y) > 0.01f) for (int j = 1; j < 8; j++) { var q = E(i, j / 8f, Ro - 0.3f); Solid(q.x - 0.4f, q.y - 0.4f, q.x + 0.4f, q.y + 0.4f); } { var d = new Abroad.Deck { Name = name, Half = rim / 2, Fill = true }; for (int i = 0; i < way.Count; i++) d.P.Add(V(i, Ro + rim / 2, y1)); L.Decks.Add(d.Close()); }
        }

        public static readonly Vector3 OdeonStage = A3(-610, 0.05f, -152);
        IEnumerator Theatres()
        {
            // Herodes Atticus built it for his dead wife in 161. Three storeys of arches with the sky in them.
            {
                const float X = -610, Z = -150; var way = new List<(Vector2, Vector2)>(); for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14; var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); way.Add((new Vector2(X, Z) + n * 9.6f, n)); } yield return Tiers(way, 10, 1.7f, 0.9f, 8, pent, pentD, "The Odeon's seats", 3, 10);
                var k = K(X, Z); k.Ground(marble, L.R(X - 9.6f, Z - 1, X + 9.6f, Z), 0.03f, 0.3f); { var ring = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14; ring.Add(new Vector2(X + Mathf.Cos(a) * 9.6f, Z + Mathf.Sin(a) * 9.6f)); } Lid(k, marble, ring, 0.03f); for (int i = 0; i < 9; i++) for (int j = 0; j < 5; j++) if ((i + j) % 2 == 0) { float x = X - 8 + i * 1.8f, z = Z + j * 1.8f; if (new Vector2(x + 0.9f - X, z + 0.9f - Z).magnitude < 8.4f) k.Ground(pentD, L.R(x, z, x + 1.8f, z + 1.8f), 0.042f, 0.3f); } } k.Ground(slabG, L.R(X - 32, Z - 8, X + 32, Z - 1), 0.02f, 0.3f);
                var s = At(X, Z - 12, 0); var ks = K(X, Z - 10); float[] tops = { 9, 14, 20, 24, 24, 24, 24, 24, 22, 15, 10 }; for (int b = 0; b < 11; b++) { float u0 = -33 + b * 6, u1 = u0 + 6, top = tops[b]; bool door = b is 1 or 5 or 9; for (int f = 0; f * 8 < top - 1; f++) { float y = f * 8, y2 = Mathf.Min(top, y + 8); if (y2 - y < 7) { s.Box(ks, pentD, u0, u1, y, y2, 0, 2.2f); continue; } if (f == 0 && !door) { s.Box(ks, pentD, u0, u1, y, y2, 0, 2.2f); Opening(ks, s, (u0 + u1) / 2, 2, 2.2f, 4, true, pent, dark, 0.2f); Opening(ks, s.In(0, 0, 2.2f, 180), -(u0 + u1) / 2, 2, 2.2f, 4, true, pent, dark, 0.2f); continue; } s.Box(ks, pentD, u0, u0 + 1.8f, y, y2, 0, 2.2f); s.Box(ks, pentD, u1 - 1.8f, u1, y, y2, 0, 2.2f); ArchCut(ks, s, (u0 + u1) / 2, y + 4.4f, 1.2f, y2, 0, 2.2f, pentD, 1); if (f > 0) s.Box(ks, pentD, u0 + 1.8f, u1 - 1.8f, y, y + 1, 0, 2.2f); } if (door) { s.Solid(u0, u0 + 1.8f, 0, 2.2f); s.Solid(u1 - 1.8f, u1, 0, 2.2f); } else s.Solid(u0, u1, 0, 2.2f); if (b % 4 == 1) yield return null; }
                On(s, 0, 6.6f, -0.06f, "ΩΔΕΙΟ ΗΡΩΔΟΥ", "#6E5A3A", 9, 0.8f); Lamps(X - 26, -178, X + 26, -178, 6); foreach (var (x, y, z, yaw) in new[] { (X - 3f, 0.05f, Z + 3f, 180f), (X + 14, 0.05f, -174, 0), (X - 12, 0.05f, -176, 20) }) Someone(x, y, z, yaw); K(X, -174).Ground(slabG, L.R(X - 36, -186, X + 36, -162), 0.014f, 0.4f); Stroll(X - 30, -170, X + 30, -170); built.Add(Rect.MinMaxRect(X - 40, -186, X + 40, -108));
            }
            // Dionysus: where they invented the play, the actor, the critic and the interval.
            {
                const float X = -530, Z = -146; var k = K(X, Z); var s = At(X, Z - 6, 0); for (int r = 0; r < 9; r++) for (int i = 0; i < 16; i++) { if (i % 4 == 0 && r > 0 || (i * 7 + r * 3) % 11 == 0 && r > 3) continue; float a0 = (i + 0.05f) * Mathf.PI / 16, a1 = (i + 0.95f) * Mathf.PI / 16, R0 = 11 + r * 1.9f; var poly = new[] { new Vector2(X + Mathf.Cos(a0) * R0, Z + Mathf.Sin(a0) * R0), new Vector2(X + Mathf.Cos(a0) * (R0 + 1.7f), Z + Mathf.Sin(a0) * (R0 + 1.7f)), new Vector2(X + Mathf.Cos(a1) * (R0 + 1.7f), Z + Mathf.Sin(a1) * (R0 + 1.7f)), new Vector2(X + Mathf.Cos(a1) * R0, Z + Mathf.Sin(a1) * R0) }; float h = 0.45f + r * 0.4f; Outline(k, pentD, poly, 0, h); Lid(k, pent, poly, h); SolidShape(poly, 0.5f); if (r == 0) { var m = (poly[0] + poly[1] + poly[2] + poly[3]) / 4; k.Box(pent, P(m.x, h + 0.35f, m.y) + new Vector3(Mathf.Cos((a0 + a1) / 2), 0, Mathf.Sin((a0 + a1) / 2)) * 0.6f, new Vector3(0.2f, 0.8f, 1.6f), -(a0 + a1) / 2 * Mathf.Rad2Deg, 0.5f, true, true); } } k.Disc(marble, P(X, 0.03f, Z), 9.6f, 32); K(X, Z - 8).Ground(pentD, L.R(X - 22, Z - 12, X + 22, Z - 7), 0.026f, 0.3f); for (int i = 0; i < 7; i++) { float x = X - 18 + i * 6, h = i % 3 == 0 ? 3.4f : 1.2f; var kc = K(x, Z - 10); kc.Cyl(marble, P(x, 0, Z - 10), 0.4f, h, 10); SolidPoly(x, Z - 10, 0.45f, 6, 0); } Trees(Town.EuroPlant.Pine, 9, X - 30, -164, X + 28, -166, X + 32, -140); Someone(X, 0.05f, Z, 0); Someone(X + 4, 0.05f, Z - 9, 340); Benches(X - 16, -164, X + 16, -164, 3, 0); built.Add(Rect.MinMaxRect(X - 32, -166, X + 32, -112));
            } yield return null;
        }

        // ---------- Anafiotika ----------

        /// Builders from Anafi were homesick, and there was an old law: a house that's up between dusk and dawn is yours. So they were quick, and it looks like home.
        IEnumerator Island()
        {
            K(-426, 0).Ground(pretaP, L.R(-446, -84, -404, 86), 0.014f, 0.4f); int n = 0; for (int r = 0; r < 12; r++) for (int c = 0; c < 3; c++)
            {
                float x = -440 + c * 13.4f + r % 2 * 1.6f, z = -76 + r * 13.6f + c % 2 * 1.6f; n++; if (Mathf.Abs(z + 20) < 9 && c < 3 || c == 1 && r is 5 or 8) continue; float w = 3.9f + n % 3 * 0.35f, d = 3.9f + n * 5 % 3 * 0.4f, h = 3.1f + n * 7 % 4 * 0.6f; if (c == 2) x -= 0.8f; var k = K(x, z); B(k, whiteA, x - w, x + w, 0, h, z - d, z + d); Solid(x - w, z - d, x + w, z + d); B(k, whiteA, x - w, x + w, h, h + 0.35f, z - d, z - d + 0.25f); B(k, whiteA, x - w, x + w, h, h + 0.35f, z + d - 0.25f, z + d); foreach (int e in new[] { -1, 1 }) B(k, whiteA, x + e * (w - 0.12f) - 0.12f, x + e * (w - 0.12f) + 0.12f, h, h + 0.35f, z - d, z + d); if (n % 3 == 0) { B(k, whiteA, x - w + 0.6f, x + 0.6f, h, h + 2.5f, z - d + 0.8f, z + d - 1.4f); k.Dome(blueA, P(x - w / 2 + 0.6f, h + 2.5f, z), 0.5f, 0.3f, 8, 3); } else if (n % 3 == 1) { k.Gable(tileR, whiteA, P(x, h, z), w * 2, d * 2, 1, 0, 0.25f); }
                foreach (var (side, q) in new[] { (0, At(x, z - d, 0)), (1, At(x + w, z, -90)), (2, At(x, z + d, 180)), (3, At(x - w, z, 90)) }) { var col = (n + side) % 3 == 0 ? oak : (n + side) % 3 == 1 ? blueA : green; if (side == (n % 2 == 0 ? 1 : 0)) { Opening(k, q, 0, 0.05f, 1, 2.1f, false, col, col, 0.1f); q.Box(k, pent, -0.8f, 0.8f, 0, 0.16f, -0.5f, 0); foreach (int e in new[] { -1, 1 }) { k.Cyl(e < 0 ? blueA : M("#C9562E", 0.2f), q.W(e * 1.2f, 0, -0.35f), 0.2f, 0.34f, 8, true, 0.5f, 0.26f); k.Dome(e < 0 ? boug : pine, q.W(e * 1.2f, 0.34f, -0.35f), 0.3f, 0.4f, 7, 3); } } else { Opening(k, q, -1.4f, 1.2f, 0.8f, 1.1f, false, col, glass, 0.1f); Opening(k, q, 1.5f, 1.3f, 0.7f, 0.9f, false, col, glass, 0.1f); } if (side == n % 4 && n % 2 == 0) Bougainvillea(k, q.W(2.4f, 0, -0.3f), h + 0.6f, n); }
                if (n % 4 == 1) k.Tube(iron, P(x + w, h - 0.6f, z), P(x + w + 4, h - 0.5f, z + 1), 0.012f, 3); if (n % 3 == 2) Cat(x + w + 0.8f, 0.03f, z + d - 0.6f, n * 50, n); if (n % 9 == 0) yield return null; built.Add(Rect.MinMaxRect(x - w, z - d, x + w, z + d));
            } Lamps(-405.6f, -70, -405.6f, 70, 6); Someone(-406.4f, 0.03f, 20, 270); Someone(-407, 0.03f, -48, 0); Stroll(-405.4f, -74, -405.4f, 74); yield return null;
        }

        // ---------- The marble stadium ----------

        /// Fifty thousand seats of one marble. The first modern games were here in 1896, and a water carrier from Marousi won the marathon and asked for a cart.
        IEnumerator Stadium()
        {
            const float X0 = 552, X1 = 690, Z = -250, R = 17; var way = new List<(Vector2, Vector2)>(); for (int i = 0; i < 9; i++) way.Add((new Vector2(X0 + (X1 - X0) * i / 9, Z - R), Vector2.down)); for (int i = 0; i <= 14; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 14; var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); way.Add((new Vector2(X1, Z) + n * R, n)); } for (int i = 1; i <= 9; i++) way.Add((new Vector2(X1 - (X1 - X0) * i / 9, Z + R), Vector2.up)); yield return Tiers(way, 13, 1.6f, 1.1f, 10, pent, marble, "Kallimarmaro", 3, 15, 27);
            K(620, Z).Ground(M("#3A3C40", 0.05f), L.R(X0 - 4, Z - R, X1, Z + R), 0.03f, 0.3f); { var ring = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 14; ring.Add(new Vector2(X1 + Mathf.Cos(a) * R, Z + Mathf.Sin(a) * R)); } Lid(K(X1, Z), M("#3A3C40", 0.05f), ring, 0.03f); } K(620, Z).Ground(M("#A8583A", 0.05f), L.R(X0 + 14, Z - 8, X1, Z + 8), 0.055f, 0.3f); K(X1, Z).Disc(M("#A8583A", 0.05f), P(X1, 0.055f, Z), 8, 28);
            for (int l = 0; l < 4; l++) { float o = 9 + l * 2; foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 3; j++) { float a = X0 + j * 46; K(a + 23, Z + e * o).Ground(white, L.R(a, Z + e * o - 0.05f, a + 46, Z + e * o + 0.05f), 0.07f, 1); } for (int i = 0; i < 18; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 18, b = a + Mathf.PI / 18; K(X1 + 6, Z).Tube(white, P(X1 + Mathf.Cos(a) * o, 0.035f, Z + Mathf.Sin(a) * o), P(X1 + Mathf.Cos(b) * o, 0.035f, Z + Mathf.Sin(b) * o), 0.05f, 4, false); } } K(X0 + 8, Z).Ground(white, L.R(X0 + 8, Z - 16, X0 + 8.4f, Z - 8), 0.075f, 1);
            // The two-faced herms by the track, the winners' steps, the names on the wall by the way in.
            foreach (float x in new[] { 590f, 672 }) { var k = K(x, Z + 7.2f); B(k, marble, x - 0.4f, x + 0.4f, 0, 2, Z + 6.8f, Z + 7.6f); k.Dome(marble, P(x, 2, Z + 7.2f), 0.4f, 0.8f, 9, 5); SolidPoly(x, Z + 7.2f, 0.5f, 6, 0); } { var k = K(566, Z); foreach (var (z, h) in new[] { (Z - 1.6f, 0.5f), (Z, 0.8f), (Z + 1.6f, 0.3f) }) { B(k, white, 565.2f, 566.8f, 0, h, z - 0.8f, z + 0.8f); Letters(P(565.17f, h / 2, z), 270, h > 0.7f ? "1" : h > 0.4f ? "2" : "3", "#1F5FA8", 0.4f, 0.3f); } Solid(565.2f, Z - 2.4f, 566.8f, Z + 2.4f); }
            K(541, Z).Ground(slabG, L.R(530.6f, Z - 42, 548, Z + 42), 0.013f, 0.4f); foreach (int e in new[] { -1, 1 }) { float z = Z + e * 28; var k = K(544, z); B(k, marble, 543.4f, 544.4f, 0, 3.4f, z - 6, z + 6); Solid(543.4f, z - 6, 544.4f, z + 6); var s = new Site(L, P(543.4f, 0, z), 90); On(s, 0, 2.6f, -0.05f, e < 0 ? "ΑΘΗΝΑΙ 1896" : "ΚΑΛΛΙΜΑΡΜΑΡΟ", "#8E6A2A", 8, 0.7f); for (int i = 0; i < 3; i++) On(s, 0, 1.8f - i * 0.5f, -0.05f, new[] { "Σ. ΛΟΥΗΣ  2:58:50", "ΜΑΡΑΘΩΝ - ΑΘΗΝΑΙ", "40 ΧΛΜ" }[i], "#8E6A2A", 5, 0.34f); FlagPole(540, Z + e * 19, 11, 90); } Trees(Town.EuroPlant.Cypress, 14, 536, Z - 38, 536, Z + 38); for (int i = 0; i < 5; i++) Trees(Town.EuroPlant.Pine, 10, 570 + i * 32, Z - 47, 580 + i * 32, Z + 47); Lamps(534, Z - 30, 534, Z + 30, 5); foreach (var (x, y, z, yaw) in new[] { (572f, 0.03f, Z - 12f, 90f), (600, 0.03f, Z + 11, 90), (540, 0.03f, Z - 6, 90), (538, 0.03f, Z + 8, 60), (690, 0.04f, Z, 270) }) Someone(x, y, z, yaw); Periptero(534, Z - 48, 90, 8); Stroll(560, Z - 12, 684, Z - 12); Stroll(684, Z + 12, 560, Z + 12); built.Add(Rect.MinMaxRect(528, Z - 48, 740, Z + 48));
        }

        // ---------- Lycabettus ----------

        /// Round the black track: t 0..1 from the start line up one side, round the end and back.
        public static Vector3 Track(float t, float off) { const float X0 = 560, X1 = 690, Z = -250, S = X1 - X0; float r = 12 + off, arc = Mathf.PI * 12, d = Mathf.Clamp01(t) * TrackLong; if (d < S) return A3(X0 + d, 0.04f, Z - r); if (d < S + arc) { float a = -Mathf.PI / 2 + (d - S) / 12; return A3(X1 + Mathf.Cos(a) * r, 0.04f, Z + Mathf.Sin(a) * r); } return A3(X1 - (d - S - arc), 0.04f, Z + r); }
        public const float TrackLong = 260 + 37.7f;
        public static readonly Vector3 LykaView = A3(646, Lyka, 128);
        /// A white chapel on the highest point in town, and at Easter a line of candles coming down from it all the way to the bottom.
        IEnumerator Lycabettus()
        {
            SlopeLine(teleferik, maroon, oak); { var k = K(490, 150); K(490, 158).Ground(slabG, L.R(478, 140, 500, 168), 0.03f, 0.4f); foreach (int e in new[] { -1, 1 }) { B(k, whiteA, 488.4f, 490.4f, 0, 6.6f, 150 + e * 5 - 1, 150 + e * 5 + 1); Solid(488.4f, 150 + e * 5 - 1, 490.4f, 150 + e * 5 + 1); } B(k, whiteA, 488.4f, 490.4f, 5, 7.6f, 144, 156, true); var f = new Site(L, P(488.4f, 0, 150), 90); On(f, 0, 6.3f, -0.05f, "ΤΕΛΕΦΕΡΙΚ", "#7A1F2A", 7, 1); Someone(484, 0.05f, 158, 90); } yield return null;
            Raise = Lyka; try
            {
                K(672, 150).Ground(slabG, L.R(640, 116, 704, 186), Raise + 0.014f, 0.4f); K(632, 150).Ground(slabG, L.R(625, 140, 640, 160), Raise + 0.012f, 0.4f); K(670, 110).Ground(slabG, L.R(656, 103, 684, 116), Raise + 0.012f, 0.4f); foreach (var (a, b) in new[] { (P(641, 0, 117), P(664, 0, 117)), (P(676, 0, 117), P(703, 0, 117)), (P(703, 0, 117), P(703, 0, 185)), (P(703, 0, 185), P(641, 0, 185)), (P(641, 0, 185), P(641, 0, 156)), (P(641, 0, 144), P(641, 0, 117)) }) Town.EuroRailing(L, whiteA, a, b, 1.05f);
                { var s = At(680, 152, 90); var k = K(684, 152); var ki = K(688, 152); Shell(k, ki, s, 4.6f, 13, 5, 1, 2.6f, whiteA, whiteA, marble, false, oak); k.Gable(tileR, whiteA, s.W(0, 5, 6.5f), 13, 9.2f, 1.9f, s.Yaw + 90, 0.3f); k.Cyl(whiteA, s.W(0, 6, 8), 1.9f, 2.4f, 12); k.Dome(tileR, s.W(0, 8.4f, 8), 2.1f, 1.5f, 14, 5); s.Box(k, whiteA, -4.6f, -2.2f, 5, 6.2f, -0.2f, 0.8f); foreach (float u in new[] { -4.2f, -2.6f }) s.Box(k, whiteA, u - 0.4f, u + 0.4f, 6.2f, 8.4f, -0.2f, 0.8f); s.Box(k, whiteA, -4.8f, -2, 8.4f, 8.8f, -0.3f, 0.9f); k.Cyl(gilt, s.W(-3.4f, 6.9f, 0.3f), 0.42f, 0.7f, 10, true, 0.5f, 0.2f); s.Box(k, whiteA, -3.5f, -3.3f, 8.8f, 9.8f, 0.2f, 0.4f); s.Box(k, whiteA, -3.75f, -3.05f, 9.3f, 9.5f, 0.2f, 0.4f); foreach (var q in new[] { s.In(-4.6f, 0, 13, 90), s.In(4.6f, 0, 0, -90) }) for (int i = 0; i < 3; i++) Opening(k, q, 3 + i * 3.5f, 1.8f, 0.9f, 1.8f, true, pent, glass, 0.12f); for (int i = 0; i < 4; i++) { float u = -2.7f + i * 1.8f; s.Box(ki, gilt, u - 0.7f, u + 0.7f, 1, 3, 11.3f, 11.4f); s.Box(ki, i % 2 == 0 ? maroon : blueA, u - 0.55f, u + 0.55f, 1.15f, 2.85f, 11.27f, 11.3f); ki.Dome(M("#C98A5A", 0.2f), s.W(u, 2.2f, 11.26f), 0.18f, 0.36f, 8, 4); } s.Box(ki, oak, -3.9f, 3.9f, 0.05f, 3.4f, 11.4f, 11.6f); s.Solid(-3.9f, 3.9f, 11.2f, 11.6f); ki.Cyl(gilt, s.W(-2.4f, 0.05f, 4), 0.4f, 0.9f, 12, true, 0.5f, 0.5f); for (int i = 0; i < 9; i++) { float a = i * 0.7f, g = i % 3 * 0.12f; ki.Cyl(warm, s.W(-2.4f + Mathf.Cos(a) * g, 0.95f, 4 + Mathf.Sin(a) * g), 0.015f, 0.3f, 4); } { var c = s.W(-2.4f, 0, 4) - P(0, 0, 0); SolidPoly(c.x, c.z, 0.5f, 8, 0); } }
                { var d = MassAt(690, 122, 702, 138); var s = new Site(L, P(690, 0, 130), 90); On(s, 0, 3.6f, -0.12f, "ΕΣΤΙΑΤΟΡΙΟ ΛΥΚΑΒΗΤΤΟΣ", "#7A1F2A", 9, 0.7f); } for (int i = 0; i < 8; i++) { float x = 660 + i % 4 * 6, z = 124 + i / 4 * 7; var k = K(x, z); k.Cyl(iron, P(x, 0, z), 0.05f, 0.72f, 6); k.Cyl(whiteA, P(x, 0.72f, z), 0.6f, 0.05f, 14); SolidPoly(x, z, 0.6f, 8, 0); foreach (int e in new[] { -1, 1 }) { B(k, blueA, x + e * 1.05f - 0.22f, x + e * 1.05f + 0.22f, 0.4f, 0.46f, z - 0.22f, z + 0.22f, true); B(k, blueA, x + e * 1.24f - 0.03f, x + e * 1.24f + 0.03f, 0, 0.95f, z - 0.22f, z + 0.22f); B(k, blueA, x + e * 0.86f - 0.03f, x + e * 0.86f + 0.03f, 0, 0.4f, z - 0.22f, z + 0.22f); } if (i % 3 == 0) Someone(x + 1.05f, 0.02f, z, 270, true); }
                FlagPole(650, 176, 12, 0); foreach (float z in new[] { 124f, 132, 166 }) { var k = K(643, z); k.Cyl(steel, P(643, 0, z), 0.06f, 1.1f, 6); k.Box(steel, P(643, 1.3f, z), new Vector3(0.4f, 0.34f, 0.6f), 0, 1, true, true); SolidPoly(643, z, 0.2f, 6, 0); } Benches(646, 168, 646, 180, 2, -90); foreach (var (x, z, y) in new[] { (644f, 128f, 270f), (644.4f, 134, 260), (674, 152, 90), (660, 178, 200) }) Someone(x, 0.03f, z, y); Cat(677, 0.03f, 146, 40, 0); Garlands(656, 120, 684, 134, 4, 9);
            }
            finally { Raise = 0; }
            yield return null;
        }
        Rooftops.Deck MassAt(float x0, float z0, float x1, float z1) { float was = Raise; Raise = 0; var d = Mass(x0, z0, x1, z1, was, 5, whiteA, pent, 1, 15, 4, false, true, pentD); Ladder(x1 - 4, z1 + 0.02f, 0, 5, d, 1.6f, was); Raise = was; return d; }
    }
}
