using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Griffith Park: Vermont Avenue goes on past Franklin up its canyon, by the Greek Theatre and in long bends round the hill, to the
    /// Griffith Observatory on its lawn over the whole city. Runs after every other road, so that all of those keep their places.
    public static partial class West
    {
        /// The way in to the Greek Theatre from the road: no tree and no pole stands there.
        public static bool AtGreekGate(float x, float z) => x > -1454 && x < -1434 && z > 2844.5f && z < 2869.5f;
        public static Road VermontCanyon; public static readonly Rect Griffith = Rect.MinMaxRect(-1662, 2800, -1576, 2900), Greek = Rect.MinMaxRect(-1436, 2802, -1380, 2868); public const float GriffithY = TownY + 76, GreekY = TownY + 14;
        static readonly Rect griffithBox = Rect.MinMaxRect(-1700, 2600, LaTop, 3060);

        /// The hill is broader and lower than it was: a road can climb this one.
        static float GriffithHill(float x, float z, float h)
        {
            if (x > LaTop || x < -1812 || z < 2540 || z > 3120 || h < TownY) return h; return TownY + (h - TownY) * Mathf.Lerp(1, 0.56f, Smooth(2540, 2680, z) * (1 - Smooth(3000, 3120, z)) * Smooth(-1812, -1740, x));
        }

        static void PlanGriffith()
        {
            const float T = TownY; Vector3 P(float x, float y, float z) => new Vector3(x, T + y, z);
            VermontCanyon = Lay("Vermont Canyon Rd", 5.5f, 1.4f, 2, true, P(-1290, 0, 2920), P(-1344, 0.6f, 2920), P(-1395, 5.5f, 2917), P(-1436, 11, 2900), P(-1452, 13.4f, 2868), P(-1452, 15, 2840), P(-1458, 20, 2790), P(-1468, 26, 2740), P(-1490, 31, 2700), P(-1518, 35, 2690), P(-1538, 39, 2714), P(-1536, 44, 2760), P(-1527, 49, 2805), P(-1525, 54, 2850), P(-1530, 59, 2895),
                P(-1552, 64, 2930), P(-1588, 69, 2940), P(-1620, 73, 2930), P(-1636, 75.6f, 2908), P(-1640, 76, 2893));
            Even(VermontCanyon, (-1290, T, 2920), (-1344, T + 0.4f, 2920), (-1452, T + 13.6f, 2868), (-1452, T + 14.6f, 2846), (-1636, T + 76, 2904), (-1640, T + 76, 2893)); Hill(VermontCanyon, LaTop - 1, -1e4f, 0, 40); VermontCanyon.Bank = 80;
            fits.Add(new Fit(new[] { VermontCanyon }, griffithBox, (x, z) => Mathf.Min(LaTop - x, x + 1700)));
            Shelves.Add(new Shelf { R = Griffith, Y = GriffithY, Place = "Griffith Observatory", N = Shelves.Count }); Shelves.Add(new Shelf { R = Greek, Y = GreekY, Place = "Greek Theatre", N = Shelves.Count }); Shelves.Add(new Shelf { R = Rect.MinMaxRect(-1444, 2846, Greek.xMin + 1, Greek.yMax), Y = GreekY, Place = "Greek gate", N = Shelves.Count });
        }
    }

    /// The observatory and the theatre below it. Zero is the corner of the level ground to the north and west; x runs south to the city.
    public static class Stars
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z); public static System.Action<Kit, Material, Vector3, float, float, int> Statue; public static System.Func<string, Material> Lamp;
        static Material white, trim, copper, rib, glass, bronze; static List<Rect> stop; static System.Action<Vector2, float> round; static void Solid(float x0, float x1, float z0, float z1) => stop.Add(Rect.MinMaxRect(x0, z0, x1, z1));

        /// A copper dome on its drum, its ribs, the slit a telescope looks out of.
        static void Dome(Kit k, Kit lit, float x, float z, float r, float y0, float y1, float rise, bool slit)
        {
            var c = V(x, 0, z); int n = r > 8 ? 48 : 32; k.Cyl(white, c + Vector3.up * y0, r, y1 - y0, n); foreach (var (y, o, h) in new[] { (y1 - 0.9f, 0.25f, 0.22f), (y1 - 0.25f, 0.45f, 0.4f) }) { k.Cyl(white, c + Vector3.up * y, r + o, h, n); } k.Cyl(trim, c + Vector3.up * (y1 - 1.5f), r + 0.04f, 0.5f, n, false);
            k.Dome(copper, c + Vector3.up * (y1 + 0.1f), r * 0.97f, rise, n, 10); Vector3 On(float a, float t) { float u = t * Mathf.PI / 2; return c + V(Mathf.Cos(a) * Mathf.Cos(u) * r * 0.975f, y1 + 0.1f + Mathf.Sin(u) * rise * 1.004f, Mathf.Sin(a) * Mathf.Cos(u) * r * 0.975f); }
            for (int i = 0; i < n / 2; i++) { float a = i * Mathf.PI * 4 / n; for (int j = 0; j < 6; j++) k.Tube(rib, On(a, j / 6.4f), On(a, (j + 1) / 6.4f), 0.05f, 4, false); } k.Cyl(copper, c + Vector3.up * (y1 + rise), 0.5f, 0.7f, 12); k.Dome(copper, c + Vector3.up * (y1 + rise + 0.7f), 0.5f, 0.4f, 12, 3);
            if (slit) for (int j = 0; j < 8; j++) { float t0 = 0.1f + j * 0.11f, t1 = t0 + 0.11f; Vector3 a0 = On(Mathf.PI - 0.13f, t0), a1 = On(Mathf.PI - 0.13f, t1), b0 = On(Mathf.PI + 0.13f, t0), b1 = On(Mathf.PI + 0.13f, t1); var o = V(-0.06f, 0.05f, 0); k.Quad(glass, b0 + o, b1 + o, a1 + o, a0 + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, a0 + o, a1 + o, b1 + o, b0 + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            int cut = Mathf.Max(8, Mathf.RoundToInt(r * 1.5f)); for (int i = 0; i < cut; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / cut; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); float h = (y1 - y0) * 0.5f, y = y0 + (y1 - y0) * 0.22f; k.Box(trim, c + o * r + Vector3.up * (y + h / 2), V(0.18f, h + 0.3f, 1.5f), -a * Mathf.Rad2Deg, 0.5f, true, true); k.Box(glass, c + o * (r + 0.05f) + Vector3.up * (y + h / 2), V(0.16f, h, 1.2f), -a * Mathf.Rad2Deg); HillHouses.After(lit).Box(HillHouses.Lamp(), c + o * (r + 0.19f) + Vector3.up * (y + h / 2), V(0.006f, h - 0.05f, 1.15f), -a * Mathf.Rad2Deg); k.Box(bronze, c + o * (r + 0.1f) + Vector3.up * (y + h / 2), V(0.1f, h, 0.06f), -a * Mathf.Rad2Deg); }
            round(new Vector2(x, z), r + 0.1f);
        }

        /// A tall window in a stepped stone frame, on a wall that looks along x. e: which way.
        static void Tall(Kit k, Kit lit, float x, float z, int e, float y, float w, float h)
        {
            k.Box(trim, V(x + e * 0.04f, y + h / 2, z), V(0.16f, h + 0.5f, w + 0.5f), 0, 0.5f, true, true); k.Box(glass, V(x + e * 0.08f, y + h / 2, z), V(0.14f, h, w)); HillHouses.After(lit).Box(HillHouses.Lamp(), V(x + e * 0.21f, y + h / 2, z), V(0.006f, h - 0.05f, w - 0.05f)); foreach (float q in new[] { -w / 6, w / 6 }) k.Box(bronze, V(x + e * 0.13f, y + h / 2, z + q), V(0.08f, h, 0.05f)); for (int i = 1; i < 4; i++) k.Box(bronze, V(x + e * 0.13f, y + h * i / 4, z), V(0.08f, 0.05f, w));
        }
        /// A band of Greek key along a wall that looks along x.
        static void Key(Kit k, float x, float z0, float z1, int e, float y)
        {
            k.Box(trim, V(x + e * 0.02f, y, (z0 + z1) / 2), V(0.06f, 0.62f, z1 - z0), 0, 0.5f, false); int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 0.9f)); float s = (z1 - z0) / n; var ink = HillHouses.Paint("#B8AE98", 0.1f); for (int i = 0; i < n; i++) { float z = z0 + (i + 0.5f) * s; void B(float a, float b, float h, float w) => k.Box(ink, V(x + e * 0.055f, y + b, z + a), V(0.02f, h, w), 0, 0.5f, false); B(-0.3f, 0, 0.4f, 0.06f); B(0, 0.2f, 0.06f, 0.66f); B(0.3f, 0.06f, 0.3f, 0.06f); B(0.13f, -0.09f, 0.06f, 0.36f); B(-0.03f, 0, 0.2f, 0.06f); }
        }

        public static IEnumerable<int> Observatory(Kit k, Kit lit, List<Rect> solids, System.Action<Vector2, float> ring)
        {
            stop = solids; round = ring; var P = HillHouses.Paint; var S = HillHouses.Skin; white = S("stucco", "#F3EFE4") ?? P("#F3EFE4", 0.15f); trim = P("#E0D8C6", 0.15f); copper = P("#4F7A6C", 0.5f); rib = P("#3E6458", 0.5f); glass = P("#26343E", 0.9f); bronze = P("#6A4A2A", 0.6f); const float C = 50; var up = Vector3.up;
            var grass = S("grass", "#6F9C46") ?? P("#6F9C46", 0); var walk = S("slabs", "#DDD3BF") ?? trim; var tar = S("asphalt", "#5C5F60") ?? P("#5C5F60", 0); var line = P("#F4F4F0", 0.2f);
            // The drive along the north edge and the lot by the road, the lawn with its walk, the terrace round the building.
            k.Ground(tar, Rect.MinMaxRect(0.3f, 76, 44, 99.7f), 0.03f); k.Ground(tar, Rect.MinMaxRect(0.3f, 0.3f, 13, 76), 0.03f); k.Ground(grass, Rect.MinMaxRect(14.5f, 20, 46, 74), 0.025f); k.Ground(walk, Rect.MinMaxRect(13, 0.3f, 46, 20), 0.03f); k.Ground(walk, Rect.MinMaxRect(13, 74, 46, 76), 0.032f); k.Ground(walk, Rect.MinMaxRect(13, 20, 14.5f, 74), 0.032f); k.Ground(walk, Rect.MinMaxRect(46, 0.3f, 85.7f, 76), 0.03f); k.Ground(walk, Rect.MinMaxRect(44, 76, 85.7f, 99.7f), 0.03f); k.Ground(walk, Rect.MinMaxRect(14.5f, C - 2.4f, 46, C + 2.4f), 0.04f); k.Disc(walk, V(28, 0.045f, C), 6.4f, 36);
            for (int i = 0; i < 12; i++) k.Ground(line, Rect.MinMaxRect(0.6f, 6 + i * 3 - 0.06f, 5.4f, 6 + i * 3 + 0.06f), 0.042f); for (int i = 0; i < 9; i++) k.Ground(line, Rect.MinMaxRect(3 + i * 3 - 0.06f, 77, 3 + i * 3 + 0.06f, 81.8f), 0.042f); yield return 0;
            for (float z = 21; z < 74; z += 2) { k.Cyl(bronze, V(13.5f, 0, z), 0.07f, 0.85f, 8); round(new Vector2(13.5f, z), 0.1f); } for (float x = 46; x < 47; x += 2) { } for (float z = 77; z < 99; z += 2) { k.Cyl(bronze, V(44.4f, 0, z), 0.07f, 0.85f, 8); round(new Vector2(44.4f, z), 0.1f); } for (float x = 15; x < 45; x += 2) { k.Cyl(bronze, V(x, 0, 75.6f), 0.07f, 0.85f, 8); round(new Vector2(x, 75.6f), 0.1f); }
            // The monument to the astronomers: six of them round a tall white shaft, a sphere of bronze rings on top.
            { var m = V(28, 0, C); k.Cyl(white, m, 3.1f, 0.5f, 6); k.Cyl(white, m + up * 0.5f, 2.5f, 0.5f, 6); k.Cyl(white, m + up, 1.5f, 3.2f, 6); k.Cyl(trim, m + up * 4.2f, 1.7f, 0.25f, 6); k.Cyl(white, m + up * 4.45f, 1.15f, 7, 6, true, 0.5f, 0.45f); for (int i = 0; i < 6; i++) { float a = (i + 0.5f) * Mathf.PI / 3; Statue?.Invoke(k, white, m + V(Mathf.Cos(a) * 1.75f, 1, Mathf.Sin(a) * 1.75f), 2.5f, 90 - a * Mathf.Rad2Deg, i % 3); } var ball = m + up * 12.4f; for (int q = 0; q < 3; q++) for (int i = 0; i < 16; i++) { Vector3 R(int j) { float a = j * Mathf.PI / 8; var v = V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.8f; return ball + Quaternion.Euler(q == 2 ? 90 : 20, q * 90, 0) * v; } k.Tube(P("#B8903E", 0.7f), R(i), R(i + 1), 0.05f, 5, false); } k.Tube(P("#B8903E", 0.7f), ball - up * 1, ball + up * 1, 0.03f, 5); round(new Vector2(28, C), 3.15f); } yield return 0;

            // The entrance: a tall front with bronze letters, a door always open, the round hall behind it with the pendulum.
            const float X0 = 50, X1 = 63, H = 9; float d0 = C - 1.7f, d1 = C + 1.7f; foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? C - 9 : d1, b = e < 0 ? d0 : C + 9; k.Block(white, V(X0 + 0.5f, 0, (a + b) / 2), V(1, H, b - a)); Solid(X0, X0 + 1, a, b); k.Block(white, V((X0 + X1) / 2, 0, C + e * 8.5f), V(X1 - X0, H, 1)); Solid(X0, X1, C + e * 8.5f - 0.5f, C + e * 8.5f + 0.5f); k.Box(trim, V(X0 - 0.1f, H * 0.5f, C + e * 2.3f), V(0.5f, H, 1.1f)); Tall(k, lit, X0, C + e * 5.8f, -1, 1.4f, 2.4f, 5); } k.Box(white, V(X0 + 0.5f, (4.2f + H) / 2, C), V(1, H - 4.2f, 3.5f), 0, 0.5f, true, true); k.Box(bronze, V(X0 - 0.05f, 4.75f, C), V(0.2f, 1, 3.4f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(P("#B8903E", 0.7f), V(X0 - 0.17f, 4.75f, C - 1.4f + i * 0.56f), V(0.05f, 0.8f, 0.06f));
            k.Block(trim, V(X0 - 1.1f, 0, C), V(2, 0.05f, 6)); k.Box(white, V((X0 + X1) / 2, H + 0.3f, C), V(X1 - X0 + 0.8f, 0.6f, 18.8f), 0, 0.5f, true, true); k.Box(white, V((X0 + X1) / 2 + 0.6f, H + 1.2f, C), V(X1 - X0 - 2.4f, 1.3f, 14)); Key(k, X0, C - 9, C + 9, -1, H - 0.7f); k.Block(white, V(X1 - 0.4f, 0, C), V(0.8f, H, 16)); Solid(X1 - 0.8f, X1, C - 8, C + 8); yield return 0;
            {   // Inside: marble, a painted sky, the brass ball over its pit.
                var c = V(56.5f, 0, C); k.Ground(S("marble", "#E8E0D0") ?? trim, Rect.MinMaxRect(X0 - 0.1f, C - 8, X1 - 0.8f, C + 8), 0.05f); var wall = P("#E8DCC0", 0.1f); foreach (int e in new[] { -1, 1 }) { k.Box(wall, V(c.x + 0.1f, H / 2, C + e * 7.98f), V(11, H, 0.04f)); k.Box(P("#7A5A3A", 0.35f), V(c.x + 0.1f, 0.6f, C + e * 7.94f), V(11, 1.2f, 0.05f)); } k.Box(wall, V(X1 - 0.83f, H / 2, C), V(0.04f, H, 16)); k.Box(P("#26406E", 0.1f), V(c.x, H - 0.05f, C), V(11.8f, 0.08f, 16), 0, 0.5f, false, true); k.Ring(P("#B8903E", 0.6f), c + up * (H - 0.5f), 5.2f, 0.45f, 40, 0, 360, true); k.Ring(P("#B8903E", 0.6f), c + up * (H - 0.5f), 5.35f, 0.45f, 40);
                for (int i = 0; i < 40; i++) { float a = i * 2.4f, r = 0.6f + Mathf.Sqrt(i) * 0.72f; lit.Box(HillHouses.Glow(), c + V(Mathf.Cos(a) * r, H - 0.11f, Mathf.Sin(a) * r), Vector3.one * (i % 5 == 0 ? 0.13f : 0.07f), 0, 0.5f, false, true); } k.Cyl(S("marble", "#CFC2A8") ?? trim, c, 2.5f, 0.9f, 32, false); k.Ring(trim, c, 2.2f, 0.9f, 32, 0, 360, true); k.Flat(trim, c + up * 0.9f, 2.2f, 2.56f, 32); k.Disc(P("#3A3026", 0.3f), c + up * 0.07f, 2.2f, 32); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Cyl(P("#D8B45A", 0.7f), c + V(Mathf.Cos(a) * 1.7f, 0.07f, Mathf.Sin(a) * 1.7f), 0.025f, 0.22f, 6); } k.Tube(bronze, c + up * (H - 0.1f), c + V(0.7f, 0.75f, 0.3f), 0.012f, 4, false); k.Dome(P("#D8B45A", 0.85f), c + V(0.7f, 0.5f, 0.3f), 0.26f, 0.26f, 16, 6); k.Cyl(P("#D8B45A", 0.85f), c + V(0.7f, 0.24f, 0.3f), 0.04f, 0.27f, 14, false, 0.5f, 0.26f); round(new Vector2(c.x, c.z), 2.6f);
                string[] ball = { "#C88A4A", "#E0C890", "#3E7AB0", "#C05A3A", "#D8A878", "#E8D09A", "#9AD0D8", "#4A68C0" }; float[] big = { 0.1f, 0.15f, 0.16f, 0.12f, 0.42f, 0.36f, 0.24f, 0.23f }; for (int i = 0; i < 8; i++) { int e = i < 4 ? -1 : 1; var q = V(52.2f + i % 4 * 2.5f, 3.2f, C + e * 7.55f); k.Box(P("#151A2A", 0.3f), V(q.x, 3.2f, C + e * 7.94f), V(2, 2, 0.05f), 0, 0.5f, true, true); var m = P(ball[i], 0.35f); float r = big[i] * 1.5f; k.Dome(m, q, r, r, 16, 6); k.Box(m, q, Vector3.one * 0.01f); for (int j = 0; j < 4; j++) { float u0 = j * Mathf.PI / 8, u1 = (j + 1) * Mathf.PI / 8; k.Cyl(m, q - up * Mathf.Sin(u1) * r, Mathf.Max(0.005f, Mathf.Cos(u1) * r), (Mathf.Sin(u1) - Mathf.Sin(u0)) * r, 16, false, 0.5f, Mathf.Cos(u0) * r); } if (i == 5) k.Flat(P("#D8C090", 0.2f), q, r * 1.3f, r * 1.9f, 24); k.Box(P("#F4F1E8", 0.2f), V(q.x, 1.75f, C + e * 7.93f), V(1, 0.3f, 0.05f), 0, 0.5f, true, true); }
                // The wall at the far end: a night sky with the Moon in front of it, in a bronze frame, lamps along its top.
                const float W0 = X1 - 0.85f, My = 4.3f; k.Box(bronze, V(W0 - 0.04f, My, C), V(0.1f, 5.3f, 13.4f), 0, 0.5f, true, true); k.Box(P("#10162A", 0.3f), V(W0 - 0.1f, My, C), V(0.04f, 5, 13.1f), 0, 0.5f, true, true); lit.Box(HillHouses.Glow(), V(W0 - 0.12f, My + 2.75f, C), V(0.16f, 0.08f, 13), 0, 0.5f, true, true);
                float Any(float n) { float v = Mathf.Sin(n * 12.9898f + 2.7f) * 43758.547f; return v - Mathf.Floor(v); } void Round(Material m, float y, float z, float r, float off, int n = 24) { var q = V(W0 - 0.122f - off, y, z); for (int i = 0; i < n; i++) { Vector3 E(int j) => q + V(0, Mathf.Sin(j * Mathf.PI * 2 / n) * r, Mathf.Cos(j * Mathf.PI * 2 / n) * r); Vector3 a = E(i), b = E(i + 1); if (Vector3.Cross(a - q, b - q).x > 0) (a, b) = (b, a); k.Tri(m, q, a, b, Vector2.zero, Vector2.up, Vector2.right); } }
                // A band of faint stars across it, brighter ones all over.
                for (int i = 0; i < 260; i++) { float z = (Any(i) - 0.5f) * 12.6f, y = i < 170 ? z * 0.22f + (Any(i + 300) + Any(i + 600) - 1) * 1.1f : (Any(i + 900) - 0.5f) * 4.7f; if (Mathf.Abs(y) > 2.35f || (z - 2.6f) * (z - 2.6f) + y * y < 4.1f) continue; Round(P(i % 7 == 0 ? "#F4D8A8" : i % 3 == 0 ? "#A8C0F0" : "#E8ECF8", 0.1f), My + y, C + z, 0.014f + Any(i + 50) * (i < 170 ? 0.018f : 0.035f), 0.002f, 6); }
                Round(P("#3A4468", 0.1f), My, C + 2.6f, 2.0f, 0.004f, 40); Round(P("#D8D4C8", 0.1f), My, C + 2.6f, 1.9f, 0.01f, 40); foreach (var (y, z, r) in new[] { (0.7f, 0.5f, 0.55f), (0.15f, 0.85f, 0.42f), (0.9f, -0.35f, 0.4f), (-0.2f, 0.25f, 0.5f), (0.35f, -0.9f, 0.34f), (-0.65f, 0.7f, 0.3f) }) Round(P("#A8A69E", 0.1f), My + y, C + 2.6f + z, r, 0.016f, 18); for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = Mathf.Sqrt((i + 0.5f) / 26) * 1.7f, s = 0.05f + Any(i + 20) * 0.11f; float y = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r; Round(P("#F0EDE2", 0.1f), My + y, C + 2.6f + z, s * 1.35f, 0.022f, 10); Round(P("#8E8C86", 0.1f), My + y, C + 2.6f + z, s, 0.028f, 10); }
                // A comet, and a small brass plate below.
                for (int i = 0; i < 12; i++) Round(P(i < 2 ? "#FFFFFF" : i < 6 ? "#B8D0F4" : "#5E78B0", 0.1f), My + 0.6f + i * 0.09f, C - 3.2f - i * 0.2f, 0.13f - i * 0.009f, 0.03f - i * 0.002f, 12); k.Box(P("#D8B45A", 0.7f), V(W0 - 0.03f, 1.35f, C), V(0.05f, 0.25f, 1.1f), 0, 0.5f, true, true); } yield return 0;
            // The planetarium behind it, and the long wings with their walks on the roof, a telescope in each end.
            Dome(k, lit, 73, C, 10.6f, 0, 10.4f, 9.4f, false); yield return 0;
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? 17 : C + 9, b = e < 0 ? C - 9 : 83, m = (a + b) / 2; k.Block(white, V(58, 0, m), V(11, 6.4f, b - a)); Solid(52.5f, 63.5f, a, b); k.Box(white, V(58, 6.5f, m), V(11.5f, 0.3f, b - a), 0, 0.5f, true, true); foreach (float x in new[] { 52.7f, 63.3f }) k.Box(white, V(x, 7.15f, m), V(0.3f, 1, b - a)); foreach (int f in new[] { -1, 1 }) { Key(k, 58 + f * 5.5f, a, b, f, 5.7f); for (int i = 0; i < 5; i++) Tall(k, lit, 58 + f * 5.5f, a + (b - a) * (i + 0.5f) / 5, f, 1.3f, 2, 3.4f); }
                // Lamps in the flower beds wash the wall with light.
                k.Ground(S("dirt", "#6A5240") ?? bronze, Rect.MinMaxRect(50.9f, a + 0.4f, 52.4f, b - 0.4f), 0.05f); for (int i = 0; i < 6; i++) lit.Box(HillHouses.Glow(), V(52.1f, 0.14f, a + (b - a) * i / 5.01f), V(0.2f, 0.12f, 0.5f), 0, 0.5f, true, true); yield return 0; Dome(k, lit, 58, e < 0 ? 17 : 83, 5.8f, 0, 8.8f, 5.2f, true); yield return 0;
            }
            // Stairs up to the roof on both sides of the front, closed by a chain. The high white wall the terrace stands on, over the city.
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 12; i++) k.Block(white, V(51.6f, 0, C + e * (9.6f + i * 0.5f)), V(1.5f, 6.4f - i * 0.5f, 0.5f)); Solid(50.8f, 52.5f, Mathf.Min(C + e * 9, C + e * 15.6f), Mathf.Max(C + e * 9, C + e * 15.6f)); }
            k.Block(white, V(85.6f, -15, 50), V(0.9f, 14.95f, 99.6f)); for (int i = 0; i < 16; i++) k.Block(trim, V(86.2f, -15, 3 + i * 6.27f), V(0.7f, 14.6f, 1.1f)); k.Box(trim, V(86.1f, -0.5f, 50), V(0.5f, 0.4f, 99.6f), 0, 0.5f, true, true); yield return 0;
            foreach (float z in new[] { 8f, 22, 34, 66, 78, 92 }) { var q = V(83.6f, 0, z); k.Cyl(trim, q, 0.3f, 0.14f, 14); k.Cyl(bronze, q, 0.07f, 1.25f, 10); k.Box(P("#4F6E7A", 0.6f), q + up * 1.42f, V(0.5f, 0.26f, 0.34f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(glass, q + V(0.2f, 1.44f, e * 0.09f), q + V(0.34f, 1.45f, e * 0.09f), 0.07f, 10); round(new Vector2(q.x, q.z), 0.3f); }
            k.Block(white, V(18, 0, 71.6f), V(7.4f, 1.3f, 0.5f)); k.Block(trim, V(18, 1.3f, 71.6f), V(7.6f, 0.1f, 0.7f)); Solid(14.2f, 21.8f, 71.3f, 71.9f); yield return 0;
        }

        /// The Greek Theatre: a stage behind a front of columns, rows of red seats before it, a bank of more behind, under the trees of the canyon.
        public static IEnumerable<int> Theatre(Kit k, Kit lit, List<Rect> solids, System.Action<Vector2, float> ring)
        {
            stop = solids; round = ring; var P = HillHouses.Paint; var S = HillHouses.Skin; var stone = S("ashlar", "#D8C8A8") ?? P("#D8C8A8", 0.1f); var roof = S("rooftile", "#B8633F") ?? P("#B8633F", 0.1f); var gold = P("#B8903E", 0.7f); var dark = P("#1E2024", 0.3f); var red = P("#9A2A2E", 0.25f); var steel = P("#8C9398", 0.6f); const float C = 30; var up = Vector3.up; trim = P("#E8DFC8", 0.15f); glass = P("#26343E", 0.9f); bronze = P("#6A4A2A", 0.6f); white = trim;
            k.Ground(S("slabs", "#CFC2A8") ?? trim, Rect.MinMaxRect(-7.5f, 44.2f, 55.7f, 65.7f), 0.03f); k.Ground(S("concrete", "#B8B2A4") ?? trim, Rect.MinMaxRect(0.3f, 0.3f, 55.7f, 44.2f), 0.03f); yield return 0;
            // The stage house, a temple front of six columns over the stage, its truss of lamps, towers of speakers.
            k.Block(stone, V(51.4f, 0, C - 4), V(8, 11, 42)); Solid(47.4f, 55.4f, C - 25, C + 17); k.Box(trim, V(51.4f, 11.2f, C - 4), V(8.8f, 0.5f, 42.8f), 0, 0.5f, true, true); k.Block(dark, V(43.4f, 0, C - 4), V(8, 1.3f, 26)); k.Block(S("boards", "#8A6A48") ?? bronze, V(43.4f, 1.3f, C - 4), V(8, 0.06f, 26)); Solid(39.4f, 47.4f, C - 17, C + 9);
            for (int i = 0; i < 6; i++) { float z = C - 14 + i * 4; k.Cyl(trim, V(46.6f, 1.36f, z), 0.55f, 0.3f, 18); k.Cyl(trim, V(46.6f, 1.66f, z), 0.44f, 7, 18, false, 0.5f, 0.36f); for (int j = 0; j < 10; j++) { float a = j * Mathf.PI / 5; k.Tube(stone, V(46.6f + Mathf.Cos(a) * 0.43f, 1.7f, z + Mathf.Sin(a) * 0.43f), V(46.6f + Mathf.Cos(a) * 0.355f, 8.6f, z + Mathf.Sin(a) * 0.355f), 0.03f, 4, false); } k.Box(trim, V(46.6f, 8.8f, z), V(1.1f, 0.35f, 1.1f), 0, 0.5f, true, true); } k.Box(trim, V(46.5f, 9.4f, C - 4), V(1.5f, 0.9f, 23), 0, 0.5f, true, true); { Vector3 a = V(45.8f, 9.85f, C - 15.5f), b = V(45.8f, 9.85f, C + 7.5f), c = V(45.8f, 13.6f, C - 4), o = V(1.6f, 0, 0); k.Tri(trim, b, c, a, Vector2.zero, Vector2.up, Vector2.right); k.Tri(trim, a + o, c + o, b + o, Vector2.zero, Vector2.up, Vector2.right); var w = Vector2.one * 0.5f; k.Face(roof, a - o * 0.2f, c - o * 0.2f, c + o * 2, a + o * 2, w); k.Face(roof, a + o * 2, c + o * 2, c - o * 0.2f, a - o * 0.2f, w); k.Face(roof, b + o * 2, c + o * 2, c - o * 0.2f, b - o * 0.2f, w); k.Face(roof, b - o * 0.2f, c - o * 0.2f, c + o * 2, b + o * 2, w); k.Disc(gold, V(45.7f, 11.2f, C - 4), 0.01f, 4); } yield return 0;
            k.Box(P("#5A1A22", 0.1f), V(47.3f, 5, C - 4), V(0.1f, 7, 20)); for (int i = 0; i < 24; i++) k.Cyl(P(i % 2 == 0 ? "#6A1E28" : "#7E2630", 0.1f), V(47.2f, 1.4f, C - 13.6f + i * 0.83f), 0.3f, 7, 7, false);
            foreach (int e in new[] { -1, 1 }) { float z = C - 4 + e * 14.6f; foreach (float x in new[] { 40f, 42f }) foreach (float q in new[] { -0.8f, 0.8f }) k.Tube(steel, V(x, 0, z + q), V(x, 10, z + q), 0.05f, 6); for (float y = 0.5f; y < 10; y += 1.6f) foreach (float q in new[] { -0.8f, 0.8f }) k.Tube(steel, V(40, y, z + q), V(42, y + 1.5f, z + q), 0.03f, 4, false); Solid(39.9f, 42.1f, z - 0.9f, z + 0.9f); for (int i = 0; i < 6; i++) k.Box(dark, V(39.6f - i * i * 0.02f, 8.6f - i * 0.72f, z), V(1, 0.68f, 1.5f), Quaternion.Euler(0, 0, i * 4), Vector2.one, true, true); } foreach (float y in new[] { 9.6f, 10.2f }) foreach (float x in new[] { 40.4f, 41.4f }) k.Tube(steel, V(x, y, C - 18.6f), V(x, y, C + 10.6f), 0.05f, 5); for (int i = 0; i < 14; i++) { var q = V(40.9f, 9.3f, C - 17 + i * 2); k.Cyl(dark, q - up * 0.3f, 0.2f, 0.5f, 10); lit.Cyl(Lamp(i % 3 == 0 ? "#FFD890" : i % 3 == 1 ? "#90B8FF" : "#FF9ACD"), q - up * 0.33f, 0.17f, 0.04f, 10); k.Tube(steel, V(40.4f, 9.6f + i % 2 * 0.6f, q.z), V(40.4f, 10.2f - i % 2 * 0.6f, q.z + 2), 0.025f, 4, false); } yield return 0;
            // A drum kit, amps, a microphone: tonight there's a show.
            { var d = V(44.4f, 1.36f, C - 4); var chrome = P("#C9CED2", 0.8f); var shell = P("#1F4E8E", 0.5f); k.Tube(shell, d + V(-0.5f, 0.35f, 0), d + V(0.1f, 0.35f, 0), 0.34f, 18); foreach (var (x, y, z, r) in new[] { (0.1f, 0.75f, -0.35f, 0.18f), (0.1f, 0.75f, 0.35f, 0.18f), (0.5f, 0.45f, 0.7f, 0.25f) }) k.Cyl(shell, d + V(x, y, z), r, 0.25f, 14); foreach (float z in new[] { -0.95f, 0.95f }) { k.Tube(chrome, d + V(0, 0, z), d + V(0, 1.25f, z), 0.015f, 5); k.Cyl(P("#D8B45A", 0.8f), d + V(0, 1.25f, z), 0.3f, 0.02f, 16); } k.Tube(chrome, V(41, 1.36f, C - 4), V(41, 2.85f, C - 4), 0.015f, 6); k.Dome(dark, V(41, 2.83f, C - 4), 0.05f, 0.08f, 8, 3); foreach (float z in new[] { -4.2f, -2.8f, 2.8f, 4.2f }) { k.Block(dark, d + V(0.6f, 0, z), V(0.5f, 1.1f, 1.1f)); k.Box(P("#4A4640", 0.1f), d + V(0.34f, 0.5f, z), V(0.03f, 0.8f, 0.95f)); } } yield return 0;
            // Seats: three blocks of twelve rows with aisles between, then the bank behind them in steps of stone.
            foreach (var (z0, z1) in new[] { (C - 22, C - 14.5f), (C - 12, C + 4), (C + 6.5f, C + 13.5f) }) for (int i = 0; i < 9; i++) { float x = 35 - i * 1.9f; int n = Mathf.FloorToInt((z1 - z0) / 0.6f); k.Box(red, V(x, 0.45f, (z0 + z1) / 2), V(0.45f, 0.09f, z1 - z0), 0, 0.5f, true, true); for (int j = 0; j < n; j++) { float z = z0 + 0.3f + j * 0.6f; k.Box(red, V(x - 0.28f, 0.74f, z), V(0.07f, 0.55f, 0.52f), 0, 0.5f, true, true); } for (int j = 0; j <= n; j += 4) k.Box(dark, V(x - 0.1f, 0.3f, Mathf.Min(z1 - 0.03f, z0 + j * 0.6f)), V(0.45f, 0.6f, 0.05f)); Solid(x - 0.33f, x + 0.24f, z0, z1); } yield return 0;
            for (int i = 0; i < 9; i++) { float x = 15.6f - i * 1.4f, h = 0.5f + i * 0.5f; k.Block(stone, V(x, 0, C - 4.3f), V(1.4f, h, 36)); k.Box(red, V(x - 0.1f, h + 0.2f, C - 4.3f), V(0.5f, 0.08f, 35), 0, 0.5f, true, true); for (int j = 0; j < 8; j++) k.Box(dark, V(x - 0.1f, h + 0.1f, C - 21.5f + j * 4.9f), V(0.4f, 0.2f, 0.06f)); } Solid(3.7f, 16.3f, C - 22.3f, C + 13.7f); k.Block(stone, V(3.2f, 0, C - 4.3f), V(1, 6.2f, 36.4f)); Solid(2.7f, 3.7f, C - 22.5f, C + 13.9f); foreach (float z in new[] { C - 18, C - 4, C + 10 }) { k.Cyl(steel, V(3.2f, 6.2f, z), 0.1f, 4, 8); k.Box(dark, V(3.5f, 10, z), V(0.4f, 0.8f, 2.4f), 0, 0.5f, true, true); lit.Box(HillHouses.Glow(), V(3.72f, 10, z), V(0.02f, 0.6f, 2.2f), 0, 0.5f, true, true); } yield return 0;
            // The gate by the road: two stone piers and the name between, the box office, a tall case with who's playing.
            foreach (float z in new[] { 46f, 64f }) { k.Block(stone, V(-5, 0, z), V(1.4f, 5, 1.4f)); k.Box(trim, V(-5, 5.1f, z), V(1.7f, 0.25f, 1.7f), 0, 0.5f, true, true); Solid(-5.7f, -4.3f, z - 0.7f, z + 0.7f); } k.Box(dark, V(-5, 5.6f, 55), V(0.35f, 1.5f, 18), 0, 0.5f, true, true); k.Box(gold, V(-5, 6.4f, 55), V(0.4f, 0.1f, 18.1f), 0, 0.5f, true, true); k.Box(gold, V(-5, 4.82f, 55), V(0.4f, 0.1f, 18.1f), 0, 0.5f, true, true);
            k.Block(stone, V(20, 0, 61.5f), V(9, 3.4f, 5)); k.Hip(roof, V(20, 3.4f, 61.5f), 9.4f, 5.4f, 1.6f, 0, 0.5f); Solid(15.5f, 24.5f, 59, 64); for (int i = 0; i < 3; i++) { float x = 17.2f + i * 2.8f; k.Box(trim, V(x, 1.75f, 58.97f), V(1.8f, 1.5f, 0.1f), 0, 0.5f, true, true); k.Box(glass, V(x, 1.75f, 58.93f), V(1.5f, 1.2f, 0.1f)); HillHouses.After(lit).Box(HillHouses.Lamp(), V(x, 1.75f, 58.83f), V(1.45f, 1.15f, 0.005f)); k.Box(trim, V(x, 1, 58.8f), V(1.8f, 0.07f, 0.4f), 0, 0.5f, true, true); } yield return 0;
        }
    }

    public partial class Town
    {
        void PlanGriffithParcels()
        {
            // The observatory shows from all over the city, as it always has.
            var r = West.Griffith; Put("Observatory", r.xMin, r.yMin, r.xMax, r.yMax, 4600, West.GriffithY, t => t.ObservatorySteps(), r.xMin, r.yMin).Hi = 1e5f; Put("Observatory lawn", r.xMin, r.yMin, r.xMax, r.yMax, 240, West.GriffithY, t => t.ObservatoryLifeSteps(), r.xMin, r.yMin);
            var g = West.Greek; Put("Greek Theatre", g.xMin - 8, g.yMin, g.xMax, g.yMax, 620, West.GreekY, t => t.GreekSteps(), g.xMin, g.yMin);
        }

        IEnumerator ObservatorySteps()
        {
            HillHousePaints(); Stars.Statue = EuroStatue; var k = new Kit { Chart = true }; var lit = new Kit(); foreach (int _ in Stars.Observatory(k, lit, Solids, (c, r) => SolidRound(c, r, r))) yield return null;
            void M(float x0, float z0, float x1, float z1, string hex, int layer) => Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), Shapes.Hex(hex), layer)); M(0, 0, 86, 100, "#DDD3BF", 1); M(14, 20, 46, 74, "#8FB45F", 2); M(50, 12, 64, 88, "#F4F1E8", 3); M(63, 40, 83, 60, "#4F7A6C", 3);
            Sign(V(49.9f, 7.15f, 50), 270, "GRIFFITH OBSERVATORY", "#E0D8C6", 9, 0.7f, root); Sign(V(18, 0.72f, 71.91f), 0, "GRIFFITH OBSERVATORY", "#6A4A2A", 6.6f, 0.7f, root); yield return null;
            lit.Build(root, "Observatory lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Windows after dark"); var up = Steps(k, root, "Observatory"); while (up.MoveNext()) yield return null;
        }

        /// Cars in the lot, trees, people on the grass and at the rail.
        IEnumerator ObservatoryLifeSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(0, 0, 86, 100)); fronts.Pick = WestPick; string[] paint = { "#C9CED2", "#1F2226", "#7A1B1F", "#23426B", "#E9E8E4", "#8C8F92", "#3E5E4A" };
            for (int i = 0; i < 11; i++) { if (i % 4 == 2) continue; float z = 7.5f + i * 3; ParkedCars.Put(ParkedCars.Any(i * 7 + 1), V(3, 0.04f, z), 90, paint[i % 7]); Solids.Add(new Rect(0.7f, z - 0.95f, 4.6f, 1.9f)); } for (int i = 0; i < 8; i++) { if (i % 3 == 1) continue; float x = 4.5f + i * 3; ParkedCars.Put(ParkedCars.Any(i * 3 + 4), V(x, 0.04f, 79.4f), 0, paint[(i + 3) % 7]); Solids.Add(new Rect(x - 0.95f, 77.1f, 1.9f, 4.6f)); } yield return null;
            foreach (var (x, z) in new[] { (18f, 24f), (30, 23), (42, 24), (42, 71), (30, 71), (20, 6), (34, 6), (48, 5), (48, 94), (60, 95), (74, 95), (74, 5) }) StreetTree(V(x, 0, z), (int)(x * 5 + z)); foreach (var (x, z) in new[] { (17f, 46f), (17, 54), (38, 46), (38, 54), (47, 26), (47, 74), (80, 26), (80, 74), (70, 12), (70, 88) }) GlobeLamp(k, V(x, 0, z), 3.9f); yield return null;
            foreach (var (x, z, yaw) in new[] { (82.6f, 12f, 90f), (82.6f, 28, 90), (82.6f, 72, 90), (82.6f, 88, 90), (36, 36, 140), (22, 62, 60), (47.6f, 47, 90) }) SeatAt(V(x, 0, z), yaw, Rest.Stand); foreach (var (x, z) in new[] { (79f, 18f), (79, 82) }) SeatAt(V(x, 0, z), 90, Rest.Chair);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); foreach (var (x, z, yaw) in new[] { (79f, 18f, 90f), (79, 82, 90), (22, 46.6f, 0), (36, 46.6f, 0), (22, 53.4f, 180), (36, 53.4f, 180) }) Bench(p, x, z, yaw); for (int i = 0; i < 22; i++) { float z = i < 11 ? 18.4f + i * 2 : 60 + (i - 11) * 2; if (Mathf.Abs(z - 50) < 16) continue; Shrub(p, 51.6f, z, 0.42f, "5B8B45", i % 2 == 0 ? "#F0B03C" : "#C2347A", i, 0.05f); } for (int i = 0; i < 6; i++) Agave(p, 46.8f + i * 1.3f, 98, 0.8f, i); Bin(d, V(48, 0, 46)); Bin(d, V(81, 0, 40)); });
            var done = Done(k, lit, fronts, "Observatory lawn"); while (done.MoveNext()) yield return null;
        }

        IEnumerator GreekSteps()
        {
            HillHousePaints(); Stars.Lamp = h => Shapes.Glow(Shapes.Hex(h)); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-8, 0, 56, 66)); fronts.Pick = WestPick; foreach (int _ in Stars.Theatre(k, lit, Solids, (c, r) => SolidRound(c, r, r))) yield return null; Map.Add((Rect.MinMaxRect(0, 0, 56, 66), Shapes.Hex("#CFC2A8"), 1)); Map.Add((Rect.MinMaxRect(39, 5, 55, 47), Shapes.Hex("#F4F1E8"), 3));
            foreach (int yaw in new[] { 90, 270 }) Sign(V(-5 + (yaw == 90 ? 0.19f : -0.19f), 5.6f, 55), yaw, "GREEK THEATRE", "#1E2024", 12, 1.2f, root); Sign(V(20, 3, 58.9f), 180, "BOX OFFICE", "#9A2A2E", 4, 0.5f, root); yield return null;
            foreach (var (x, z) in new[] { (4f, 63f), (12, 63), (30, 62), (40, 62), (50, 62), (30, 47.5f), (50, 50) }) { StreetTree(V(x, 0, z), (int)(x * 3 + z)); } yield return null; for (int i = 0; i < 6; i++) { Gum(k, V(i < 3 ? 1.2f : 28 + (i - 3) * 9, 0, i < 3 ? 4 + i * 18 : 3.2f), 15 + i % 3 * 2, i + 40); yield return null; } foreach (float x in new[] { 2f, 27, 46 }) GlobeLamp(k, V(x, 0, 50), 3.9f);
            foreach (var (x, z, yaw) in new[] { (18f, 57f, 0f), (21, 57.4f, 10), (8, 52, 240), (9.2f, 51.4f, 60), (36.6f, 45.6f, 120) }) SeatAt(V(x, 0, z), yaw, Rest.Stand);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); foreach (float x in new[] { 8f, 34, 44 }) Bench(p, x, 64.4f, 180); for (int i = 0; i < 8; i++) Shrub(p, -6.6f + i * 0.2f, 47.6f + i % 2, 0.4f, "5B8B45", "#D9472F", i); Bin(d, V(26, 0, 57)); });
            LitAfterDark(HillHouses.After(lit), root, "Windows after dark"); var done = Done(k, lit, fronts, "Greek Theatre"); while (done.MoveNext()) yield return null;
        }
    }
}
