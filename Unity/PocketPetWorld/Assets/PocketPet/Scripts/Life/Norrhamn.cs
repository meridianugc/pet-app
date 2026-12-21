using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Norrhamn, the Sweden-inspired capital (an original city in the spirit of Stockholm),
    /// built in code the first time you fly in. A city on islands: Norrmalm, the mainland grid
    /// of stone apartment blocks in ochre, cream and rust with copper roofs, Centralen station,
    /// Kungsparken, Torget and the blue Konserthuset; Gamla Öya, the old town island of tall
    /// narrow houses with steep gables, cobbled lanes, Stortorget, the Slottet palace and the
    /// Storkyrkan spire; little Riddarö with its iron-spired church; Stadshuset, the brick
    /// city hall with a golden-crowned tower on the water; Skeppsö with a white tall ship;
    /// Djurö, the park island with Gamlegård's red cottages and windmill, the Regalskeppet
    /// museum and Tivoli Lyckan; and Söder up on its cliffs, with the Utsikten lookout and
    /// the white dome of Södra Arenan. Bridges everywhere, ferries at the quays. Norrhamn
    /// Airport sits in the forest to the southwest. Cut into 200 m tiles like Aurelia.
    public static partial class Norrhamn
    {
        static Abroad.Land L;
        static System.Random rnd;
        static readonly Dictionary<Vector2Int, Kit> kits = new Dictionary<Vector2Int, Kit>();
        static readonly List<Rect> reserved = new List<Rect>();
        static readonly List<float> nxs = new List<float>(), nzs = new List<float>(), sxs = new List<float>(), szs = new List<float>();

        // Land (local rects). Everything else is water.
        static readonly Rect Norrmalm = Rect.MinMaxRect(-3000, 150, 3000, 1500);
        static readonly Rect StadsTip = Rect.MinMaxRect(-800, 60, -600, 150);
        static readonly Rect Gamla = Rect.MinMaxRect(-260, -170, 240, 90);
        static readonly Rect Riddaro = Rect.MinMaxRect(-420, -120, -300, 40);
        static readonly Rect Skepps = Rect.MinMaxRect(300, -140, 400, 60);
        static readonly Rect Djuro = Rect.MinMaxRect(450, -200, 1300, 100);
        static readonly Rect South = Rect.MinMaxRect(-3000, -1500, 1400, -260);
        const float NX0 = -1300, NX1 = 1300, NZ0 = 150, NZ1 = 1100;   // Norrmalm's grid
        const float SX0 = -1250, SX1 = 1250, SZ0 = -1400, SZ1 = -420; // Söder's grid (up on the plateau)
        public const float SoderH = 18;

        static readonly string[] Walls = { "#D9A441", "#B5533C", "#E8C468", "#E7D7B8", "#C98A5B", "#8FA58A", "#D9B48A", "#A9433A", "#E2CDA0" };
        static readonly string[] GamlaWalls = { "#D9A441", "#B5533C", "#E8C468", "#C76B4A", "#7F9F7A", "#E7D7B8", "#D98E5A", "#A84A38" };

        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static int RI(int a, int b) => rnd.Next(a, b);
        static Vector3 P(float x, float y, float z) => L.W(x, y, z);
        static Vector3 P(float x, float z) => L.W(x, 0, z);
        static Vector3 G(float x, float z) => P(x, Height(x, z), z);
        static float S01(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

        static Kit K(float x, float z)
        {
            var w = P(x, z);
            var key = new Vector2Int(Mathf.FloorToInt(w.x / Abroad.TileSize), Mathf.FloorToInt(w.z / Abroad.TileSize));
            if (!kits.TryGetValue(key, out var k)) { k = new Kit(); kits[key] = k; }
            return k;
        }

        static void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));
        static bool Reserved(Rect r) { foreach (var q in reserved) if (q.Overlaps(r)) return true; return false; }

        static Material cobble, slabs, asphalt, grass, lawn, stone, granite, brick, copper, tin, water, white, dark, glass, steel, lamp, bark, birch, spruce, leaf, sand, concrete, gold, falu, wood;

        /// Ground height at a local point: Söder sits up on an 18 m plateau over the water.
        public static float Height(float x, float z)
        {
            if (z > -260 || z < -1500 || x > 1400 || x < -1400) return 0;
            float fz = S01((-262 - z) / 138);
            float fx = S01((1350 - Mathf.Abs(x)) / 100);
            return SoderH * fz * fx;
        }

        public static IEnumerator Build(Abroad.Land land)
        {
            L = land;
            rnd = new System.Random(1252);
            kits.Clear(); reserved.Clear();
            cobble = EuroTex.Cobble("#7A746E"); slabs = EuroTex.Slabs("#C9C4BA"); asphalt = Look.Asphalt();
            grass = Shapes.Mat(Shapes.Hex("#6F9A4E"), 0.05f); lawn = Look.Lawn(1);
            stone = EuroTex.Stone("#A9A49A"); granite = EuroTex.Stone("#8E8A86"); brick = EuroTex.Brick("#9A4A34");
            copper = Shapes.Mat(Shapes.Hex("#6E9C8A"), 0.35f); tin = Shapes.Mat(Shapes.Hex("#4A5058"), 0.45f);
            water = EuroTex.Water("#2F5F74");
            white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f); dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.3f);
            glass = Shapes.Mat(Shapes.Hex("#8FB4C8"), 0.92f); steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.7f);
            lamp = Shapes.Glow(Shapes.Hex("#FFE0A8")); bark = Shapes.Mat(Shapes.Hex("#5E4B3C"), 0.1f);
            birch = Shapes.Mat(Shapes.Hex("#E8E4DA"), 0.15f); spruce = Shapes.Mat(Shapes.Hex("#2F4A33"), 0.08f); leaf = Shapes.Mat(Shapes.Hex("#6E9440"), 0.08f);
            sand = Shapes.Mat(Shapes.Hex("#D8CBA8"), 0.05f); concrete = Look.Concrete(1); gold = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.85f);
            falu = EuroTex.Siding("#8E2A20"); wood = Shapes.Mat(Shapes.Hex("#8A6A4A"), 0.2f);
            yield return null;

            Layout(); yield return null;
            Ground(); yield return null;
            Bridges(); yield return null;
            Streets(); yield return null;
            int n = 0;
            for (int i = 0; i + 1 < nxs.Count; i++)
                for (int j = 0; j + 1 < nzs.Count; j++) { Block(nxs, nzs, i, j, 0); if (++n % 40 == 0) yield return null; }
            for (int i = 0; i + 1 < sxs.Count; i++)
                for (int j = 0; j + 1 < szs.Count; j++) { Block(sxs, szs, i, j, SoderH); if (++n % 40 == 0) yield return null; }
            GamlaOya(); yield return null;
            Slottet(); yield return null;
            Storkyrkan(); yield return null;
            RiddaroChurch(); yield return null;
            Stadshuset(); yield return null;
            Centralen(); yield return null;
            Kungsparken(); yield return null;
            Torget(); yield return null;
            Glastorget(); yield return null;
            SkeppsIsland(); yield return null;
            DjuroPark(); yield return null;
            SoderSights(); yield return null;
            Quays(); yield return null;
            Airport(); yield return null;
            yield return Wilds();
            LifeSpots(); yield return null;
            People(); yield return null;

            n = 0;
            foreach (var kv in kits)
            {
                var c = new Vector3((kv.Key.x + 0.5f) * Abroad.TileSize, 0, (kv.Key.y + 0.5f) * Abroad.TileSize);
                kv.Value.Build(L.Tile(c), "Norrhamn " + kv.Key, true);
                if (++n % 6 == 0) yield return null;
            }
            kits.Clear();
            foreach (var t in L.Tiles.Values) t.gameObject.SetActive(false);
        }

        // ---------- Plan ----------

        static void Layout()
        {
            nxs.Clear(); nzs.Clear(); sxs.Clear(); szs.Clear();
            for (float x = NX0; x <= NX1; x += 100) nxs.Add(x);
            nzs.Add(NZ0); for (float z = 250; z <= NZ1; z += 100) nzs.Add(z);
            for (float x = SX0; x <= SX1; x += 125) sxs.Add(x);
            for (float z = SZ0; z <= SZ1; z += 98) szs.Add(z);
            reserved.Add(Rect.MinMaxRect(0, 250, 200, 350));       // Centralen
            reserved.Add(Rect.MinMaxRect(200, 150, 300, 450));     // Kungsparken
            reserved.Add(Rect.MinMaxRect(-200, 350, -100, 450));   // Torget and Konserthuset
            reserved.Add(Rect.MinMaxRect(100, 450, 200, 550));     // Glastorget
            reserved.Add(Rect.MinMaxRect(375, -1008, 625, -812));  // Södra Arenan
            reserved.Add(Rect.MinMaxRect(-375, -518, -250, -420)); // Utsikten
            for (int i = 0; i < reserved.Count; i++) { var r = reserved[i]; reserved[i] = Rect.MinMaxRect(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3); }

            // Water everywhere; land and bridges are dry.
            L.Water.Add(L.R(-3000, -1500, 3000, 1500));
            foreach (var r in new[] { Norrmalm, StadsTip, Gamla, Riddaro, Skepps, Djuro, South }) L.Dry.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax));

            L.Districts.Add((L.R(-2900, -1450, -1600, -800), "Norrhamn Airport"));
            L.Districts.Add((L.R(Gamla.xMin, Gamla.yMin, Gamla.xMax, Gamla.yMax), "Gamla Öya"));
            L.Districts.Add((L.R(Riddaro.xMin, Riddaro.yMin, Riddaro.xMax, Riddaro.yMax), "Riddarö"));
            L.Districts.Add((L.R(Skepps.xMin, Skepps.yMin, Skepps.xMax, Skepps.yMax), "Skeppsö"));
            L.Districts.Add((L.R(Djuro.xMin, Djuro.yMin, Djuro.xMax, Djuro.yMax), "Djurö"));
            L.Districts.Add((L.R(-1400, -1500, 1400, -260), "Söder"));
            L.Districts.Add((L.R(-1400, 150, 1400, 1150), "Norrmalm"));
            L.Districts.Add((L.R(-3000, -1500, 3000, 1500), "Norrhamn"));

            L.Height = Height;
            L.RunwayA = P(-2700, -1250); L.RunwayB = P(-1700, -1250);
            L.Door = P(-2150, -1019.8f); L.DoorStand = P(-2150, -1018.4f);
            L.Arrive = P(-2150, -1011); L.ArriveYaw = 0;
            L.Taxi = P(-2100, -1001.5f); L.Rental = P(-2205, -1013);
            L.Hours = 8 + 50 / 60f;
            L.Spots.Add(("Norrhamn Airport", P(-2150, -1011), 0));
            L.Spots.Add(("Stortorget, Gamla Öya", P(-10, -86), 0));
            L.Spots.Add(("Slottet", P(-100, -6), 0));
            L.Spots.Add(("Stadshuset", P(-700, 160), 180));
            L.Spots.Add(("Centralen", P(100, 244), 0));
            L.Spots.Add(("Kungsparken", P(250, 160), 0));
            L.Spots.Add(("Torget", P(-150, 344), 0));
            L.Spots.Add(("Djurö: Gamlegård", P(820, -170), 0));
            L.Spots.Add(("Tivoli Lyckan", P(1160, -190), 0));
            L.Spots.Add(("Utsikten, Söder", P(-312, -424), 0));
            L.Spots.Add(("Södra Arenan", P(500, -800), 180));
        }

        static float StreetW(float line, bool south) => south ? (Mathf.Abs(line) < 1 || Mathf.Abs(line - 625) < 1 || Mathf.Abs(line + 625) < 1 ? 14 : 9) : line == NZ0 ? 16 : (Mathf.Abs(line) % 400 < 0.5f ? 16 : 10);

        // ---------- Ground and water ----------

        static void Ground()
        {
            // The water in 200 m tiles, a little under the quays.
            for (float x = -3000; x < 3000; x += 200)
                for (float z = -1500; z < 1500; z += 200)
                    K(x + 100, z + 100).Ground(water, L.R(x, z, x + 200, z + 200), Town.OceanY, 0.2f);
            // Land: city stone downtown, grass in the parks and forests, Söder's plateau and slope.
            void Lay(Rect r, Material m, float y, float uv)
            {
                for (float x = Mathf.Floor(r.xMin / 200) * 200; x < r.xMax; x += 200)
                    for (float z = Mathf.Floor(r.yMin / 200) * 200; z < r.yMax; z += 200)
                    {
                        var q = Rect.MinMaxRect(Mathf.Max(x, r.xMin), Mathf.Max(z, r.yMin), Mathf.Min(x + 200, r.xMax), Mathf.Min(z + 200, r.yMax));
                        if (q.width <= 0 || q.height <= 0) continue;
                        K(q.center.x, q.center.y).Ground(m, L.R(q.xMin, q.yMin, q.xMax, q.yMax), y, uv);
                    }
            }
            Lay(Rect.MinMaxRect(NX0 - 20, NZ0, NX1 + 20, NZ1 + 20), cobble, 0, 0.5f);
            Lay(Rect.MinMaxRect(Norrmalm.xMin, NZ1 + 20, Norrmalm.xMax, Norrmalm.yMax), grass, 0, 0.1f);
            Lay(Rect.MinMaxRect(Norrmalm.xMin, NZ0, NX0 - 20, NZ1 + 20), grass, 0, 0.1f);
            Lay(Rect.MinMaxRect(NX1 + 20, NZ0, Norrmalm.xMax, NZ1 + 20), grass, 0, 0.1f);
            Lay(StadsTip, cobble, 0, 0.5f);
            Lay(Gamla, cobble, 0, 0.5f);
            Lay(Riddaro, cobble, 0, 0.5f);
            Lay(Skepps, cobble, 0, 0.5f);
            Lay(Djuro, grass, 0, 0.1f);
            // The south: forest to the west of Söder, Söder's slope and plateau.
            Lay(Rect.MinMaxRect(-3000, -1500, -1400, -260), grass, 0, 0.1f);
            Lay(Rect.MinMaxRect(-1250, -1500, 1250, -400), cobble, SoderH, 0.5f);
            TerrainMesh(Rect.MinMaxRect(-1400, -400, 1400, -260), 8, (x, z, slope) => slope > 0.5f ? granite : grass);
            TerrainMesh(Rect.MinMaxRect(-1400, -1500, -1250, -400), 8, (x, z, slope) => slope > 0.5f ? granite : grass);
            TerrainMesh(Rect.MinMaxRect(1250, -1500, 1400, -400), 8, (x, z, slope) => slope > 0.5f ? granite : grass);
            // The edge of the world.
            Solid(-3000, -1500, 3000, -1494); Solid(-3000, 1494, 3000, 1500); Solid(-3000, -1500, -2994, 1500); Solid(2994, -1500, 3000, 1500);
        }

        static void TerrainMesh(Rect local, float cell, System.Func<float, float, float, Material> pick)
        {
            for (float x = local.xMin; x < local.xMax - 0.01f; x += cell)
                for (float z = local.yMin; z < local.yMax - 0.01f; z += cell)
                {
                    float x1 = Mathf.Min(x + cell, local.xMax), z1 = Mathf.Min(z + cell, local.yMax);
                    float h00 = Height(x, z), h01 = Height(x, z1), h11 = Height(x1, z1), h10 = Height(x1, z);
                    float slope = Mathf.Max(Mathf.Abs(h00 - h11), Mathf.Abs(h01 - h10)) / (cell * 1.41f);
                    var m = pick((x + x1) / 2, (z + z1) / 2, slope);
                    K((x + x1) / 2, (z + z1) / 2).Quad(m, P(x, h00, z), P(x, h01, z1), P(x1, h11, z1), P(x1, h10, z), new Vector2(x, z) * 0.1f, new Vector2(x, z1) * 0.1f, new Vector2(x1, z1) * 0.1f, new Vector2(x1, z) * 0.1f);
                }
        }

        /// A road strip that follows the ground (local a to b, straight).
        static void DrapedRoad(Vector2 a, Vector2 b, float w)
        {
            var d = (b - a); float len = d.magnitude; d /= len;
            var side = new Vector2(d.y, -d.x) * (w / 2);
            for (float s = 0; s < len - 0.01f; s += 4)
            {
                float e = Mathf.Min(len, s + 4);
                var p0 = a + d * s; var p1 = a + d * e;
                var l0 = p0 - side; var r0 = p0 + side; var l1 = p1 - side; var r1 = p1 + side;
                var k = K((p0.x + p1.x) / 2, (p0.y + p1.y) / 2);
                Vector3 Y(Vector2 q) => P(q.x, Height(q.x, q.y) + 0.06f, q.y);
                if (Vector3.Cross(Y(r0) - Y(l0), Y(l1) - Y(l0)).y > 0) k.Quad(asphalt, Y(l0), Y(r0), Y(r1), Y(l1), l0 * 0.25f, r0 * 0.25f, r1 * 0.25f, l1 * 0.25f);
                else k.Quad(asphalt, Y(l0), Y(l1), Y(r1), Y(r0), l0 * 0.25f, l1 * 0.25f, r1 * 0.25f, r0 * 0.25f);
            }
            var lo = Vector2.Min(a, b) - Vector2.one * (w / 2); var hi = Vector2.Max(a, b) + Vector2.one * (w / 2);
            L.Roads.Add(L.R(lo.x, lo.y, hi.x, hi.y));
        }

        // ---------- Bridges and quays ----------

        static readonly List<Rect> bridgeRects = new List<Rect>();

        static void Bridges()
        {
            bridgeRects.Clear();
            void B(float x0, float z0, float x1, float z1, bool alongZ, bool road)
            {
                var r = Rect.MinMaxRect(x0, z0, x1, z1);
                bridgeRects.Add(r);
                L.Dry.Add(L.R(x0, z0, x1, z1));
                var k = K(r.center.x, r.center.y);
                float len = alongZ ? r.height : r.width, wid = alongZ ? r.width : r.height;
                k.Box(granite, P(r.center.x, -0.35f, r.center.y), new Vector3(r.width, 0.7f, r.height), 0, 0.5f);
                if (road) k.Ground(asphalt, L.R(x0 + (alongZ ? 2.2f : 0), z0 + (alongZ ? 0 : 2.2f), x1 - (alongZ ? 2.2f : 0), z1 - (alongZ ? 0 : 2.2f)), 0.01f, 0.25f);
                else k.Ground(slabs, L.R(x0, z0, x1, z1), 0.01f, 0.5f);
                if (road) L.Roads.Add(L.R(x0, z0, x1, z1));
                // Iron railings with lamps.
                for (int s = -1; s <= 1; s += 2)
                {
                    var c = alongZ ? new Vector2(s < 0 ? x0 + 0.25f : x1 - 0.25f, r.center.y) : new Vector2(r.center.x, s < 0 ? z0 + 0.25f : z1 - 0.25f);
                    k.Box(dark, P(c.x, 0.55f, c.y), alongZ ? new Vector3(0.12f, 1.1f, len) : new Vector3(len, 1.1f, 0.12f), 0, 0.5f);
                    if (alongZ) Solid(c.x - 0.25f, z0, c.x + 0.25f, z1); else Solid(x0, c.y - 0.25f, x1, c.y + 0.25f);
                    for (float t = 6; t < len - 3; t += 18) Lamp(k, alongZ ? P(c.x, z0 + t) : P(x0 + t, c.y), true);
                }
                // Stone piers underneath.
                for (float t = 12; t < len - 6; t += 24) k.Block(granite, alongZ ? P(r.center.x, Town.OceanY - 2, z0 + t) : P(x0 + t, Town.OceanY - 2, r.center.y), alongZ ? new Vector3(wid - 1, 1.6f, 3) : new Vector3(3, 1.6f, wid - 1), 0, 0.5f);
            }
            B(-157, 90, -143, 150, true, true);
            B(-8, 90, 8, 150, true, true);
            B(144, 90, 156, 150, true, false);
            B(-108, -260, -92, -170, true, true);
            B(144, -260, 156, -170, true, false);
            B(-300, -45, -260, -35, false, false);
            B(-365, 40, -355, 150, true, false);
            B(345, 60, 355, 150, true, false);
            B(400, -55, 450, -45, false, false);
            B(793, 100, 807, 150, true, true);
            B(-1007, -260, -993, 150, true, true);
            B(994, -260, 1006, -200, true, false);
        }

        /// Granite quay walls around every island and shore, with mooring rings and ferries.
        static void Quays()
        {
            void Edge(Vector2 a, Vector2 b)
            {
                var d = b - a; float len = d.magnitude; if (len < 1) return;
                var mid = (a + b) / 2;
                var k = K(mid.x, mid.y);
                bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.y);
                k.Box(granite, P(mid.x, (Town.OceanY - 1.2f + 0.2f) / 2, mid.y), alongX ? new Vector3(len, 1.6f, 1.0f) : new Vector3(1.0f, 1.6f, len), 0, 0.5f);
            }
            foreach (var r in new[] { StadsTip, Gamla, Riddaro, Skepps, Djuro })
            {
                Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin)); Edge(new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax));
                Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax)); Edge(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax));
            }
            Edge(new Vector2(-3000, 150), new Vector2(3000, 150));
            Edge(new Vector2(-3000, -260), new Vector2(1400, -260));
            Edge(new Vector2(1400, -1500), new Vector2(1400, -260));
            // Ferries and boats at the quays.
            var hullW = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.4f); var hullB = Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.4f); var funnel = Shapes.Mat(Shapes.Hex("#E0B330"), 0.4f);
            void Ferry(float x, float z, float yaw)
            {
                var k = K(x, z);
                var q = Quaternion.Euler(0, yaw, 0);
                var at = P(x, Town.OceanY, z);
                k.Box(hullB, at + Vector3.up * 0.6f, new Vector3(6, 1.8f, 26), q, Vector2.one * 0.5f);
                k.Box(hullW, at + Vector3.up * 2.2f, new Vector3(5.4f, 1.4f, 20), q, Vector2.one * 0.5f);
                k.Box(glass, at + Vector3.up * 2.3f, new Vector3(5.5f, 0.7f, 18), q, Vector2.one * 0.5f, false);
                k.Box(hullW, at + q * new Vector3(0, 3.4f, 3), new Vector3(4.4f, 1.0f, 8), q, Vector2.one * 0.5f);
                k.Cyl(funnel, at + q * new Vector3(0, 3.9f, -2), 0.8f, 2.4f, 10, true);
                k.Cyl(dark, at + q * new Vector3(0, 6.2f, -2), 0.82f, 0.3f, 10, true);
            }
            Ferry(-60, 56, 90); Ferry(60, 56, 90); Ferry(-220, 120, 90); Ferry(500, 125, 90); Ferry(650, 125, 90);
            Ferry(-230, -205, 90); Ferry(20, -215, 90); Ferry(1100, 130, 90);
            // Little sailboats out on the water.
            for (int b = 0; b < 26; b++)
            {
                float x = R(-2800, 2800), z = R(-1450, 1450);
                if (OnLand(x, z, 20)) continue;
                var k = K(x, z);
                var at = P(x, Town.OceanY, z); float yaw = R(0, 360); var q = Quaternion.Euler(0, yaw, 0);
                k.Box(hullW, at + Vector3.up * 0.35f, new Vector3(2.2f, 0.8f, 7), q, Vector2.one * 0.5f);
                k.Cyl(white, at + Vector3.up * 0.7f, 0.07f, 9, 5, false);
                k.Tri(white, at + Vector3.up * 1.2f + q * new Vector3(0, 0, 0.1f), at + Vector3.up * 9.4f + q * new Vector3(0, 0, 0.1f), at + Vector3.up * 1.2f + q * new Vector3(0, 0, -3.2f), Vector2.zero, Vector2.up, Vector2.right);
                k.Tri(white, at + Vector3.up * 1.2f + q * new Vector3(0, 0, 0.1f), at + Vector3.up * 1.2f + q * new Vector3(0, 0, -3.2f), at + Vector3.up * 9.4f + q * new Vector3(0, 0, 0.1f), Vector2.zero, Vector2.right, Vector2.up);
            }
        }

        static bool OnLand(float x, float z, float pad)
        {
            foreach (var r in new[] { Norrmalm, StadsTip, Gamla, Riddaro, Skepps, Djuro, South })
                if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            return false;
        }

        // ---------- Streets and blocks ----------

        static void Streets()
        {
            foreach (var x in nxs)
            {
                float w = StreetW(x, false);
                L.Roads.Add(L.R(x - w / 2, NZ0, x + w / 2, NZ1));
                K(x, 600).Ground(asphalt, L.R(x - w / 2 + 1.6f, NZ0, x + w / 2 - 1.6f, NZ1), 0.012f, 0.25f);
            }
            foreach (var z in nzs)
            {
                float w = StreetW(z, false);
                L.Roads.Add(L.R(NX0, z - w / 2, NX1, z + w / 2));
                for (float x = NX0; x < NX1; x += 200) K(x + 100, z).Ground(asphalt, L.R(x, z - w / 2 + 1.6f, x + 200, z + w / 2 - 1.6f), 0.013f, 0.25f);
            }
            foreach (var x in sxs)
            {
                float w = StreetW(x, true);
                L.Roads.Add(L.R(x - w / 2, SZ0, x + w / 2, SZ1));
                for (float z = SZ0; z < SZ1; z += 200) K(x, z + 100).Ground(asphalt, L.R(x - w / 2 + 1.4f, z, x + w / 2 - 1.4f, Mathf.Min(SZ1, z + 200)), SoderH + 0.012f, 0.25f);
            }
            foreach (var z in szs)
            {
                float w = StreetW(z, true);
                L.Roads.Add(L.R(SX0, z - w / 2, SX1, z + w / 2));
                for (float x = SX0; x < SX1; x += 200) K(x + 100, z).Ground(asphalt, L.R(x, z - w / 2 + 1.4f, Mathf.Min(SX1, x + 200), z + w / 2 - 1.4f), SoderH + 0.013f, 0.25f);
            }
            // Up the hill to Söder from the old town bridges, and around to the lake bridge.
            DrapedRoad(new Vector2(-100, -262), new Vector2(-100, SZ1), 12);
            DrapedRoad(new Vector2(150, -262), new Vector2(150, SZ1), 9);
            DrapedRoad(new Vector2(1000, -262), new Vector2(1000, SZ1), 10);
            DrapedRoad(new Vector2(-1000, -262), new Vector2(-1000, SZ1), 12);
            // The airport road: north through the forest, then east along the lakeshore.
            DrapedRoad(new Vector2(-2150, -994), new Vector2(-2150, -278), 12);
            DrapedRoad(new Vector2(-2150, -278), new Vector2(-1000, -278), 12);
            // A road out to Djurö's park and along Gamla's quay.
            L.Roads.Add(L.R(-260, -170, 240, -160)); L.Roads.Add(L.R(-260, 80, 240, 90));
        }

        static void Block(List<float> xs, List<float> zs, int i, int j, float y0)
        {
            bool south = y0 > 0;
            float x0 = xs[i] + StreetW(xs[i], south) / 2, x1 = xs[i + 1] - StreetW(xs[i + 1], south) / 2;
            float z0 = zs[j] + StreetW(zs[j], south) / 2, z1 = zs[j + 1] - StreetW(zs[j + 1], south) / 2;
            var block = Rect.MinMaxRect(x0, z0, x1, z1);
            if (Reserved(block)) return;
            if (!south && x0 < -820 && x1 > -820 && z0 < 260) { }   // Stadshuset sits south of the quay street
            var k = K((x0 + x1) / 2, (z0 + z1) / 2);
            const float Walk = 2.4f;
            k.Box(slabs, P((x0 + x1) / 2, y0 + 0.04f, z0 + Walk / 2), new Vector3(x1 - x0, 0.08f, Walk), 0, 0.5f);
            k.Box(slabs, P((x0 + x1) / 2, y0 + 0.04f, z1 - Walk / 2), new Vector3(x1 - x0, 0.08f, Walk), 0, 0.5f);
            k.Box(slabs, P(x0 + Walk / 2, y0 + 0.04f, (z0 + z1) / 2), new Vector3(Walk, 0.08f, z1 - z0 - 2 * Walk), 0, 0.5f);
            k.Box(slabs, P(x1 - Walk / 2, y0 + 0.04f, (z0 + z1) / 2), new Vector3(Walk, 0.08f, z1 - z0 - 2 * Walk), 0, 0.5f);
            x0 += Walk; x1 -= Walk; z0 += Walk; z1 -= Walk;
            float dist = new Vector2((x0 + x1) / 2, (z0 + z1) / 2 - (south ? -700 : 300)).magnitude;
            int fMin = dist < 600 ? 5 : 4, fMax = dist < 600 ? 7 : 6;
            float d = R(12, 15);
            k.Ground(lawn, L.R(x0, z0, x1, z1), y0 + 0.01f, 0.1f);   // the courtyard
            Row(x0, x1, z0, z0 + d, true, 2, fMin, fMax, y0);
            Row(x0, x1, z1 - d, z1, true, 0, fMin, fMax, y0);
            if (z1 - z0 > 2 * d + 4)
            {
                Row(z0 + d, z1 - d, x0, x0 + d, false, 3, fMin, fMax, y0);
                Row(z0 + d, z1 - d, x1 - d, x1, false, 1, fMin, fMax, y0);
            }
            for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (rnd.NextDouble() < 0.25f) ParkedCar(K(x, z0 - Walk - 1.4f), P(x, y0, z0 - Walk - 1.3f), 90);
            for (float x = x0 + 6; x < x1; x += 30) Lamp(k, P(x, y0, z0 - Walk + 0.4f), false);
            for (float z = z0 + 10; z < z1; z += 30) Lamp(k, P(x0 - Walk + 0.4f, y0, z), false);
            // Linden trees along the wide avenues.
            if (StreetW(xs[i], south) >= 14) for (float z = z0 + 6; z < z1; z += 12) Linden(K(x0 - Walk - 0.6f, z), P(x0 - Walk - 0.6f, y0, z));
        }

        static void Row(float a, float b, float c, float e, bool alongX, int face, int fMin, int fMax, float y0)
        {
            float s = a;
            while (s < b - 4)
            {
                float w = 3 * RI(4, 9);
                if (b - (s + w) < 10) w = b - s;
                float t = s + w;
                var lot = alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t);
                Apartment(lot, RI(fMin, fMax + 1), face, y0);
                s = t;
            }
        }

        /// A stone apartment block: shop floor, plaster bays with white window frames, a
        /// cornice, a copper or tin roof with dormers, or a flat roof with a terrace.
        static void Apartment(Rect r, int floors, int face, float y0)
        {
            var k = K(r.center.x, r.center.y);
            string wall = Walls[RI(0, Walls.Length)];
            var bay = EuroTex.NordicBay(wall);
            var shop = EuroTex.ShopBay(wall, "#2B2F36");
            var plain = EuroTex.Stucco(wall);
            const float Storey = 3.3f;
            float h = floors * Storey;
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            int[] faceOf = { 2, 1, 0, 3 };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4];
                float len = (p1 - p0).magnitude;
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 3));
                var sc = new Vector2(bays / len, 1 / Storey);
                bool street = faceOf[i] == face;
                Wall(k, street ? shop : bay, p0, p1, y0 - 0.6f, y0 + Storey, sc);
                Wall(k, bay, p0, p1, y0 + Storey, y0 + h, sc);
                if (street && rnd.NextDouble() < 0.3f)
                {
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    var mid = (p0 + p1) / 2 + outN * 0.6f;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90;
                    k.Box(Shapes.Mat(Shapes.Hex(new[] { "#1E3A5F", "#2F5D46", "#7A2E2A", "#E3DCCB" }[RI(0, 4)]), 0.1f), P(mid.x, y0 + 2.9f, mid.y), new Vector3(len - 1.2f, 0.1f, 1.2f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f);
                }
                if (street && floors >= 5 && rnd.NextDouble() < 0.4f)
                {
                    // Little iron balconies up the front.
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90;
                    for (float t = 1.5f; t < len - 1.5f; t += 6)
                        for (int f = 2; f < floors; f += 1)
                        {
                            var at = p0 + dir * (t + 1.5f) + outN * 0.45f;
                            k.Box(stone, P(at.x, y0 + f * Storey + 0.05f, at.y), new Vector3(2.4f, 0.12f, 0.9f), yaw, 0.5f);
                            var rail = at + outN * 0.42f;
                            k.Box(dark, P(rail.x, y0 + f * Storey + 0.55f, rail.y), new Vector3(2.4f, 0.9f, 0.04f), yaw, 0.5f);
                        }
                }
            }
            k.Box(stone, P(r.center.x, y0 + h + 0.2f, r.center.y), new Vector3(r.width + 0.5f, 0.4f, r.height + 0.5f), 0, 0.5f);
            double kind = rnd.NextDouble();
            var roofM = kind < 0.4f ? copper : tin;
            if (kind < 0.75f)
            {
                // A steep mansard-ish roof with dormers.
                k.Hip(roofM, P(r.center.x, y0 + h + 0.4f, r.center.y), r.width, r.height, Mathf.Min(r.width, r.height) * 0.32f, 0, 0.3f, 1f);
                bool alongX = r.width >= r.height;
                float span = alongX ? r.width : r.height;
                for (float t = 3; t < span - 3; t += 5)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var at = alongX ? new Vector2(r.xMin + t, r.center.y + s * (r.height / 2 - 1.6f)) : new Vector2(r.center.x + s * (r.width / 2 - 1.6f), r.yMin + t);
                        k.Box(white, P(at.x, y0 + h + 1.2f, at.y), new Vector3(1.4f, 1.6f, 1.4f), 0, 0.5f);
                        k.Box(roofM, P(at.x, y0 + h + 2.05f, at.y), new Vector3(1.6f, 0.15f, 1.6f), 0, 0.5f);
                    }
            }
            else
            {
                k.Box(plain, P(r.center.x, y0 + h + 0.9f, r.yMin + 0.15f), new Vector3(r.width, 1.0f, 0.3f), 0, 0.5f);
                k.Box(plain, P(r.center.x, y0 + h + 0.9f, r.yMax - 0.15f), new Vector3(r.width, 1.0f, 0.3f), 0, 0.5f);
                k.Box(plain, P(r.xMin + 0.15f, y0 + h + 0.9f, r.center.y), new Vector3(0.3f, 1.0f, r.height), 0, 0.5f);
                k.Box(plain, P(r.xMax - 0.15f, y0 + h + 0.9f, r.center.y), new Vector3(0.3f, 1.0f, r.height), 0, 0.5f);
                k.Box(wood, P(r.center.x, y0 + h + 0.45f, r.center.y), new Vector3(r.width * 0.5f, 0.1f, r.height * 0.5f), 0, 0.5f);
            }
            // A chimney or two.
            k.Block(brick, P(r.center.x + r.width * 0.2f, y0 + h, r.center.y), new Vector3(0.8f, 3.2f, 0.8f), 0, 0.5f);
        }

        static void Wall(Kit k, Material m, Vector2 p0, Vector2 p1, float y0, float y1, Vector2 scale)
        {
            var a = P(p0.x, y0, p0.y); var b = P(p0.x, y1, p0.y); var c = P(p1.x, y1, p1.y); var d = P(p1.x, y0, p1.y);
            k.Face(m, a, b, c, d, scale, new Vector2(0, y0 * scale.y));
        }

        // ---------- Props ----------

        static void Lamp(Kit k, Vector3 at, bool hanging)
        {
            k.Cyl(dark, at, 0.08f, 4.4f, 6, false);
            if (hanging)
            {
                k.Box(dark, at + new Vector3(0, 4.4f, 0), new Vector3(0.1f, 0.1f, 0.1f), 0, 0.5f);
                k.Cyl(dark, at + new Vector3(0, 4.0f, 0), 0.3f, 0.35f, 8, true, 0.5f, 0.05f);
                k.Box(lamp, at + new Vector3(0, 3.95f, 0), new Vector3(0.3f, 0.12f, 0.3f), 0, 0.5f);
            }
            else
            {
                k.Box(lamp, at + new Vector3(0, 4.6f, 0), new Vector3(0.34f, 0.46f, 0.34f), 0, 0.5f);
                k.Cyl(dark, at + new Vector3(0, 4.83f, 0), 0.28f, 0.2f, 4, true, 0.5f, 0.02f);
            }
        }

        static void Linden(Kit k, Vector3 at)
        {
            k.Cyl(bark, at, 0.25f, 4.2f, 7, false);
            k.Dome(leaf, at + Vector3.up * 3.4f, 2.8f, 5.2f, 9, 3);
        }

        static void Birch(Kit k, Vector3 at, float s = 1)
        {
            k.Cyl(birch, at, 0.16f * s, 7.5f * s, 6, false, 0.5f, 0.1f * s);
            k.Dome(Shapes.Mat(Shapes.Hex("#8DB04F"), 0.08f), at + Vector3.up * 4.6f * s, 1.9f * s, 4.6f * s, 8, 3);
        }

        static void Spruce(Kit k, Vector3 at, float s = 1)
        {
            k.Cyl(bark, at, 0.22f * s, 1.4f * s, 6, false);
            k.Cyl(spruce, at + Vector3.up * 1.0f * s, 2.4f * s, 5.2f * s, 8, true, 0.5f, 0.9f * s);
            k.Cyl(spruce, at + Vector3.up * 4.6f * s, 1.7f * s, 4.6f * s, 8, true, 0.5f, 0.05f * s);
        }

        static void ParkedCar(Kit k, Vector3 at, float yaw)
        {
            var body = Shapes.Mat(Shapes.Hex(new[] { "#E8E4DC", "#1E1E24", "#2C3E5C", "#8FA3B3", "#7A2E2A", "#C9CDD3" }[RI(0, 6)]), 0.55f);
            var q = Quaternion.Euler(0, yaw, 0);
            k.Box(body, at + new Vector3(0, 0.6f, 0), new Vector3(1.75f, 0.65f, 4.4f), q, Vector2.one * 0.5f);
            k.Box(body, at + q * new Vector3(0, 1.2f, -0.4f), new Vector3(1.6f, 0.55f, 2.6f), q, Vector2.one * 0.5f);
            k.Box(glass, at + q * new Vector3(0, 1.2f, -0.4f), new Vector3(1.62f, 0.4f, 2.4f), q, Vector2.one * 0.5f, false);
            foreach (var w in new[] { new Vector3(-0.8f, 0.33f, 1.4f), new Vector3(0.8f, 0.33f, 1.4f), new Vector3(-0.8f, 0.33f, -1.4f), new Vector3(0.8f, 0.33f, -1.4f) })
                k.Box(dark, at + q * w, new Vector3(0.24f, 0.66f, 0.66f), q, Vector2.one * 0.5f);
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            var fw = q * Vector3.forward; var rt = q * Vector3.right;
            float hx = Mathf.Abs(fw.x) * 2.2f + Mathf.Abs(rt.x) * 0.9f, hz = Mathf.Abs(fw.z) * 2.2f + Mathf.Abs(rt.z) * 0.9f;
            Solid(c.x - hx, c.z - hz, c.x + hx, c.z + hz);
        }

        static void Bench(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            k.Box(wood, at + q * new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.06f, 0.45f), q, Vector2.one * 0.5f);
            k.Box(wood, at + q * new Vector3(0, 0.75f, -0.22f), new Vector3(1.8f, 0.35f, 0.05f), q, Vector2.one * 0.5f);
            k.Box(dark, at + q * new Vector3(-0.8f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.45f), q, Vector2.one * 0.5f);
            k.Box(dark, at + q * new Vector3(0.8f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.45f), q, Vector2.one * 0.5f);
        }

        // ---------- People ----------

        static void People()
        {
            string[] models = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" };
            void Put(Vector3 at, float yaw, bool sit)
            {
                var a = Avatar.Spawn(L.Tile(at), models[RI(0, models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person");
                a.transform.position = sit ? at + Vector3.up * (0.45f + Sim.SitLift) : at;
                a.transform.rotation = Quaternion.Euler(0, yaw, 0);
                if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
            }
            for (int t = 0; t < 10; t++) Put(P(-30 + R(0, 60), -80 + R(0, 50)), R(0, 360), false);    // Stortorget
            for (int t = 0; t < 6; t++) Put(P(-160 + R(0, 50), 350 + R(0, 20)), R(0, 360), false);    // Torget market
            for (int t = 0; t < 8; t++) Put(P(-312 + R(-20, 20), SoderH, -428), 180, false);          // Utsikten
            for (int t = 0; t < 6; t++) Put(P(-2170 + t * 6, -1010), 180, false);                     // the airport curb
            // People walking: the old town lanes, the quays, the avenues and the park.
            var strolls = new List<(Vector3, Vector3)>
            {
                (P(-250, -164), P(230, -164)), (P(-250, 84), P(230, 84)), (P(-200, -150), P(-200, 70)), (P(60, -150), P(60, 70)),
                (P(-1300, 154), P(1300, 154)), (P(-1200, 204), P(1200, 204)), (P(5, 160), P(5, 1090)), (P(-395, 160), P(-395, 1090)), (P(405, 160), P(405, 1090)),
                (P(-1200, 497), P(1200, 497)), (P(250, 160), P(250, 440)), (P(-145, 160), P(-145, 1090)),
                (P(470, -190), P(1290, -190)), (P(470, 90), P(1290, 90)), (P(700, -180), P(700, 80)),
                (P(-1200, SoderH, -505), P(1200, SoderH, -505)), (P(-1200, SoderH, -900), P(1200, SoderH, -900)), (P(5, SoderH, -1390), P(5, SoderH, -430)),
            };
            foreach (var (pa, pb) in strolls)
            {
                int count = Mathf.Clamp(Mathf.RoundToInt((pb - pa).magnitude / 70), 2, 10);
                for (int c = 0; c < count; c++)
                {
                    float f = (c + (float)rnd.NextDouble() * 0.6f) / count;
                    var at = Vector3.Lerp(pa, pb, f);
                    var a = Avatar.Spawn(L.Tile(at), models[RI(0, models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person");
                    var w = a.gameObject.AddComponent<Stroller>();
                    var side = Vector3.Cross(Vector3.up, (pb - pa).normalized) * R(-1.2f, 1.2f);
                    w.Set(a, pa + side, pb + side, f, rnd.NextDouble() < 0.5, R(1.05f, 1.45f));
                }
            }
        }
    }
}
