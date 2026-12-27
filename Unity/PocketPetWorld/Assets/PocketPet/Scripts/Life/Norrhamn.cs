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
        const float NX0 = -1300, NX1 = 1300, NZ0 = 150, NZ1 = 1050;   // Norrmalm's grid
        const float QuayZ = 141.5f;      // the quay in front of it: Norr's first street runs along the water, all of it on land
        static readonly Rect Quay = Rect.MinMaxRect(NX0 - 20, QuayZ, NX1 + 20, NZ0);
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
            if (!kits.TryGetValue(key, out var k)) { k = new Kit { Chart = true }; kits[key] = k; }
            return k;
        }

        static void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));
        static bool Reserved(Rect r) { foreach (var q in reserved) if (q.Overlaps(r)) return true; return false; }

        static Material cobble, slabs, asphalt, grass, lawn, stone, granite, brick, copper, tin, water, white, dark, glass, steel, lamp, bark, birch, spruce, leaf, sand, concrete, gold, falu, wood;

        /// Ground height at a local point: Söder sits up on an 18 m plateau over the water.
        public static float Height(float x, float z)
        {
            if (z > 860) return Mathf.Abs(x - 100) < 200 && z < 1500 ? Central.Height(x, z) : 0;      // the station's platforms and the hill its trains go into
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
            grass = Surf.Get("grass", "#6F9A4E", 1, true); lawn = Look.Lawn(1);
            stone = EuroTex.Stone("#A9A49A"); granite = EuroTex.Stone("#8E8A86"); brick = EuroTex.Brick("#9A4A34");
            copper = Surf.Get("brushed", "#6E9C8A", 0.5f) ?? Shapes.Mat(Shapes.Hex("#6E9C8A"), 0.35f); tin = Surf.Get("brushed", "#4A5058", 0.5f) ?? Shapes.Mat(Shapes.Hex("#4A5058"), 0.45f);
            water = EuroTex.Water("#2F5F74");
            white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f); dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.3f);
            glass = Shapes.Mat(Shapes.Hex("#8FB4C8"), 0.92f); steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.7f);
            lamp = Shapes.Glow(Shapes.Hex("#FFE0A8")); bark = Shapes.Mat(Shapes.Hex("#5E4B3C"), 0.1f);
            birch = Shapes.Mat(Shapes.Hex("#E8E4DA"), 0.15f); spruce = Shapes.Mat(Shapes.Hex("#2F4A33"), 0.08f); leaf = Shapes.Mat(Shapes.Hex("#6E9440"), 0.08f);
            sand = Surf.Get("sand", "#D8CBA8", 1, true); concrete = Look.Concrete(1); gold = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.85f);
            falu = EuroTex.Siding("#8E2A20"); wood = Look.Wood("#8A6A4A");
            yield return null;

            Central.PlanInto(L); Layout(); yield return null;
            Ground(); yield return null;
            Bridges(); yield return null;
            Streets(); yield return null;
            int n = 0;
            for (int i = 0; i + 1 < nxs.Count; i++)
                for (int j = 0; j + 1 < nzs.Count; j++) { Block(nxs, nzs, i, j, 0); if (++n % 40 == 0) yield return null; }
            for (int i = 0; i + 1 < sxs.Count; i++)
                for (int j = 0; j + 1 < szs.Count; j++) { Block(sxs, szs, i, j, SoderH); if (++n % 40 == 0) yield return null; }
            yield return Abroad.FlushKits(L, kits, "Norrhamn");
            GamlaOya(); yield return null;
            Slottet(); yield return null;
            Storkyrkan(); yield return null;
            RiddaroChurch(); yield return null;
            Stadshuset(); yield return null;
            Varuhuset(); yield return null;
            yield return Central.BuildInto(); yield return null;
            Kungsparken(); yield return null;
            Torget(); yield return null;
            Glastorget(); yield return null;
            SkeppsIsland(); yield return null;
            DjuroPark(); yield return null;
            SoderSights(); yield return null;
            Quays(); yield return null;
            Airport(); yield return null;
            yield return Town.EuroRoads(L, K, Height, RoadLook());
            yield return Abroad.FlushKits(L, kits, "Norrhamn");
            yield return Wilds();
            yield return Abroad.FlushKits(L, kits, "Norrhamn");
            LifeSpots(); yield return null;
            People(); yield return null;
            Town.FenceLand(L, K, 1); yield return null;

            yield return Abroad.FlushKits(L, kits, "Norrhamn");
            yield return AbroadFar.Build(L, (x, z) =>
            {
                var q = new Vector2(x, z); float h = Height(x, z);
                if (South.Contains(q)) return (x > SX0 && z < -400 ? cobble : grass, h);
                if (Norrmalm.Contains(q)) return (x > NX0 - 20 && x < NX1 + 20 && z < NZ1 + 20 ? cobble : grass, h);
                if (Djuro.Contains(q)) return (grass, h);
                foreach (var r in new[] { StadsTip, Gamla, Riddaro, Skepps }) if (r.Contains(q)) return (cobble, h);
                return (water, Town.OceanY);
            }, kits => { for (int i = 0; i < Islets.Count; i++) IsletTop(kits(Islets[i].center.x, Islets[i].center.y), Islets[i], i); });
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
            reserved.Add(Rect.MinMaxRect(0, 250, 200, 350));       // Nordiska Varuhuset
            reserved.Add(Rect.MinMaxRect(200, 150, 300, 450));     // Kungsparken
            reserved.Add(Rect.MinMaxRect(-200, 350, -100, 450));   // Torget and Konserthuset
            reserved.Add(Rect.MinMaxRect(100, 450, 200, 550));     // Glastorget
            reserved.Add(Rect.MinMaxRect(375, -1008, 625, -812));  // Södra Arenan
            reserved.Add(Rect.MinMaxRect(-375, -518, -250, -420)); // Utsikten
            for (int i = 0; i < reserved.Count; i++) { var r = reserved[i]; reserved[i] = Rect.MinMaxRect(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3); }

            // Water everywhere; land and bridges are dry.
            L.Water.Add(L.R(-3000, -1500, 3000, 1500));
            foreach (var r in new[] { Norrmalm, Quay, StadsTip, Gamla, Riddaro, Skepps, Djuro, South }) L.Dry.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax));

            L.Districts.Add((L.R(-2990, -1450, -1400, -800), "Stockholm Airport"));
            L.Districts.Add((L.R(Gamla.xMin, Gamla.yMin, Gamla.xMax, Gamla.yMax), "Gamla Öya"));
            L.Districts.Add((L.R(Riddaro.xMin, Riddaro.yMin, Riddaro.xMax, Riddaro.yMax), "Riddarö"));
            L.Districts.Add((L.R(Skepps.xMin, Skepps.yMin, Skepps.xMax, Skepps.yMax), "Skeppsö"));
            L.Districts.Add((L.R(Djuro.xMin, Djuro.yMin, Djuro.xMax, Djuro.yMax), "Djurö"));
            L.Districts.Add((L.R(-1400, -1500, 1400, -260), "Söder"));
            L.Districts.Add((L.R(-1400, 150, 1400, 1150), "Norrmalm"));
            L.Districts.Add((L.R(-3000, -1500, 3000, 1500), "Stockholm"));

            Color town = Shapes.Hex("#E7DFD0"), park = Shapes.Hex("#86B874"), yard = Shapes.Hex("#CFD3D9");
            L.Map.Add((L.R(NX0 - 20, NZ0, NX1 + 20, NZ1 + 20), town, 1)); L.Map.Add((L.R(-1250, -1500, 1250, -400), town, 1));
            foreach (var r in new[] { StadsTip, Gamla, Riddaro, Skepps }) L.Map.Add((L.R(r.xMin, r.yMin, r.xMax, r.yMax), town, 1));
            L.Map.Add((L.R(203, 153, 297, 447), park, 2)); L.Map.Add((L.R(-2380, -1194, -1920, -1086), yard, 2)); L.Map.Add((L.R(Town.EuroRun0 + 80, -1212, Town.EuroRun1 - 80, -1194), yard, 2));
            L.Height = Height;
            L.RunwayA = P(Town.EuroRun0 + 80, -1250); L.RunwayB = P(Town.EuroRun1 - 80, -1250);
            L.Door = P(-2150, -1019.8f); L.DoorStand = P(-2150, -1018.4f);
            L.Arrive = P(-2150, -1011); L.ArriveYaw = 0;
            L.Taxi = P(-2100, -1001.5f); L.Rental = P(-2205, -1013);
            L.Hours = 8 + 50 / 60f;
            L.Spots.Add(("Stockholm Airport", P(-2150, -1011), 0));
            L.Spots.Add(("Stortorget, Gamla Öya", P(-10, -86), 0));
            L.Spots.Add(("Slottet", P(-100, -6), 0));
            L.Spots.Add(("Stadshuset", P(-700, 160), 180));
            L.Spots.Add(("Nordiska Varuhuset", P(100, 244), 0));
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
                for (float z = -1600; z < 1500; z += 200)      // on the same squares the country is switched on and off by
                    K(x + 100, z + 100).Ground(water, L.R(x, Mathf.Max(z, -1500), x + 200, Mathf.Min(z + 200, 1500)), Town.OceanY, 0.2f);
            // Land: city stone downtown, grass in the parks and forests, Söder's plateau and slope.
            void Lay(Rect r, Material m, float y, float uv)
            {
                for (float x = Mathf.Floor(r.xMin / 200) * 200; x < r.xMax; x += 200)
                    for (float z = Mathf.Floor(r.yMin / 200) * 200; z < r.yMax; z += 200)
                    {
                        var q = Rect.MinMaxRect(Mathf.Max(x, r.xMin), Mathf.Max(z, r.yMin), Mathf.Min(x + 200, r.xMax), Mathf.Min(z + 200, r.yMax));
                        if (q.width <= 0 || q.height <= 0) continue;
                        foreach (var p in Central.Round(q)) K(q.center.x, q.center.y).Ground(m, L.R(p.xMin, p.yMin, p.xMax, p.yMax), y, uv);      // the station lays its own
                    }
            }
            Lay(Rect.MinMaxRect(NX0 - 20, NZ0, NX1 + 20, NZ1 + 20), cobble, 0, 0.5f);
            Lay(Rect.MinMaxRect(Norrmalm.xMin, NZ1 + 20, Norrmalm.xMax, Norrmalm.yMax), grass, 0, 0.1f);
            Lay(Rect.MinMaxRect(Norrmalm.xMin, NZ0, NX0 - 20, NZ1 + 20), grass, 0, 0.1f);
            Lay(Rect.MinMaxRect(NX1 + 20, NZ0, Norrmalm.xMax, NZ1 + 20), grass, 0, 0.1f);
            Lay(Quay, cobble, 0, 0.5f);
            Lay(Rect.MinMaxRect(StadsTip.xMin, StadsTip.yMin, StadsTip.xMax, QuayZ), cobble, 0, 0.5f);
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
            L.Edges();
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
                    K((x + x1) / 2, (z + z1) / 2).Hill(m, P(x, h00, z), P(x, h01, z1), P(x1, h11, z1), P(x1, h10, z), new Vector2(x, z) * 0.1f, new Vector2(x, z1) * 0.1f, new Vector2(x1, z1) * 0.1f, new Vector2(x1, z) * 0.1f);
                }
        }

        // ---------- Bridges and quays ----------

        static readonly List<Rect> bridgeRects = new List<Rect>();

        static void Bridges()
        {
            bridgeRects.Clear(); float bed = Town.OceanY - 2;
            void B(float x0, float z0, float x1, float z1, bool alongZ, bool road)
            {
                var r = Rect.MinMaxRect(x0, z0, x1, z1);
                bridgeRects.Add(r);
                L.Dry.Add(L.R(x0, z0, x1, z1));
                if (road) L.Roads.Add(L.R(x0, z0, x1, z1));
                float len = alongZ ? r.height : r.width, wid = alongZ ? r.width : r.height; int parts = Mathf.Max(1, Mathf.RoundToInt(len / 100));
                // Long bridges are cut in stretches so each belongs to the ground under it.
                for (int q = 0; q < parts; q++)
                {
                    float t0 = len * q / parts, t1 = len * (q + 1) / parts; var c = alongZ ? new Vector2(r.center.x, z0 + (t0 + t1) / 2) : new Vector2(x0 + (t0 + t1) / 2, r.center.y); var k = K(c.x, c.y);
                    Vector3 A(float t, float side, float y) => alongZ ? P(r.center.x + side, y, z0 + t) : P(x0 + t, y, r.center.y + side);
                    void Lay(Material m, float half, float y, float uv) => k.Ground(m, alongZ ? L.R(r.center.x - half, z0 + t0, r.center.x + half, z0 + t1) : L.R(x0 + t0, r.center.y - half, x0 + t1, r.center.y + half), y, uv);
                    Lay(slabs, wid / 2, 0.06f, 0.5f); if (road) { Lay(asphalt, wid / 2 - 2.1f, 0.08f, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(granite, A((t0 + t1) / 2, e * (wid / 2 - 2.1f), 0.1f), alongZ ? new Vector3(0.24f, 0.12f, t1 - t0) : new Vector3(t1 - t0, 0.12f, 0.24f), 0, 0.5f); for (float t = t0 + 2; t < t1 - 2; t += 7) k.Box(white, A(t + 1.5f, 0, 0.085f), alongZ ? new Vector3(0.12f, 0.01f, 3) : new Vector3(3, 0.01f, 0.12f), 0, 0.5f, true); }
                    k.Box(granite, A((t0 + t1) / 2, 0, -0.3f), alongZ ? new Vector3(wid - 0.5f, 0.5f, t1 - t0) : new Vector3(t1 - t0, 0.5f, wid - 0.5f), 0, 0.5f, false, true);
                    int n = Mathf.Max(1, Mathf.RoundToInt((t1 - t0) / 17));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Granite arches down each side, a ledge, and an iron rail between stone posts with the lamps on them.
                        bool turn = alongZ ? s < 0 : s > 0; Vector3 a = A(turn ? t1 : t0, s * wid / 2, 0), b = A(turn ? t0 : t1, s * wid / 2, 0);
                        Town.EuroArches(k, granite, a + Vector3.up * bed, b + Vector3.up * bed, -bed - 0.05f, n, 0.84f, (-bed) * 0.36f, 1, 0.9f, null, stone); Town.EuroLedge(k, stone, a - Vector3.up * 0.1f, b - Vector3.up * 0.1f, 0.24f, 0.22f);
                        for (int i = 0; i <= n; i++) { float t = Mathf.Lerp(t0, t1, i / (float)n); k.Block(granite, A(t, s * (wid / 2 - 0.25f), 0.05f), new Vector3(0.62f, 1.18f, 0.62f), 0, 0.5f); k.Box(stone, A(t, s * (wid / 2 - 0.25f), 1.27f), new Vector3(0.74f, 0.12f, 0.74f), 0, 0.5f, true, true); if (i < n || q == parts - 1) Town.EuroLamp(L, A(t, s * (wid / 2 - 0.25f), 1.33f), 2); }
                        for (int i = 0; i < n; i++) IronRail(A(Mathf.Lerp(t0, t1, i / (float)n), s * (wid / 2 - 0.25f), 0.06f), A(Mathf.Lerp(t0, t1, (i + 1) / (float)n), s * (wid / 2 - 0.25f), 0.06f), 1.05f);
                    }
                    for (int i = 1; i < n; i++) k.Block(granite, A(Mathf.Lerp(t0, t1, i / (float)n), 0, bed), alongZ ? new Vector3(wid + 1.2f, -bed - 0.6f, 1.7f) : new Vector3(1.7f, -bed - 0.6f, wid + 1.2f), 0, 0.5f);
                }
                foreach (int s in new[] { -1, 1 }) { var c = alongZ ? new Vector2(s < 0 ? x0 + 0.25f : x1 - 0.25f, r.center.y) : new Vector2(r.center.x, s < 0 ? z0 + 0.25f : z1 - 0.25f); if (alongZ) Solid(c.x - 0.25f, z0, c.x + 0.25f, z1); else Solid(x0, c.y - 0.25f, x1, c.y + 0.25f); }
            }
            B(-157, 90, -143, QuayZ, true, true);
            B(-8, 90, 8, QuayZ, true, true);
            B(144, 90, 156, QuayZ, true, false);
            B(-108, -260, -92, -170, true, true);
            B(144, -260, 156, -170, true, false);
            B(-300, -45, -260, -35, false, false);
            B(-365, 40, -355, QuayZ, true, false);
            B(345, 60, 355, QuayZ, true, false);
            B(400, -55, 450, -45, false, false);
            B(793, 100, 807, QuayZ, true, true);
            B(-1007, -260, -993, QuayZ, true, true);
            B(994, -260, 1006, -200, true, false);
        }

        /// The wall round an island: rough granite with a smooth curb, rings to moor at, ladders and bollards.
        static void Quays()
        {
            float low = Town.OceanY - 1.2f;
            void Edge(Vector2 a, Vector2 b, float ox, float oz)
            {
                float len = (b - a).magnitude; int parts = Mathf.Max(1, Mathf.RoundToInt(len / 60));
                for (int q = 0; q < parts; q++)
                {
                    var p0 = Vector2.Lerp(a, b, q / (float)parts); var p1 = Vector2.Lerp(a, b, (q + 1) / (float)parts); var mid = (p0 + p1) / 2; float l = (p1 - p0).magnitude; bool alongX = oz != 0; var k = K(mid.x, mid.y);
                    k.Box(granite, P(mid.x, (low + 0.02f) / 2, mid.y), alongX ? new Vector3(l, 0.02f - low, 1.0f) : new Vector3(1.0f, 0.02f - low, l), 0, 0.5f); k.Box(stone, P(mid.x, 0.1f, mid.y), alongX ? new Vector3(l, 0.2f, 1.16f) : new Vector3(1.16f, 0.2f, l), 0, 0.5f, true, true);
                    var iron = Shapes.Mat(Shapes.Hex("#2A2C2E"), 0.4f); var d = (p1 - p0) / l;
                    // Every third mooring has a ladder down to the water.
                    for (float t = 4; t < l - 2; t += 9)
                    {
                        if ((int)(t / 9) % 3 != 1) continue;
                        var o = new Vector3(ox, 0, oz); var h = P(mid.x, mid.y) + new Vector3(d.x, 0, d.y) * (t - l / 2 + 2); h.y = 0;
                        Rooftops.Add(new Rooftops.Climb { A = h + o * 0.95f + Vector3.up * (Town.OceanY - 0.2f), B = h + o * 0.95f, Foot = h - o * 0.45f, Land = h - o * 0.45f, Yaw = Quaternion.LookRotation(-o).eulerAngles.y, Dip = true });
                    }
                    Town.EuroSwap(L, P(mid.x, mid.y), l / 2, 1, null, (kk, c) =>
                    {
                        for (float t = 4; t < l - 2; t += 9)
                        {
                            var s = c + new Vector3(d.x, 0, d.y) * (t - l / 2); var o = new Vector3(ox, 0, oz); var u = new Vector3(d.x, 0, d.y); kk.Cyl(iron, s + Vector3.up * 0.2f, 0.17f, 0.36f, 10, true, 0.5f, 0.12f); kk.Cyl(iron, s + Vector3.up * 0.56f, 0.2f, 0.1f, 10, true, 0.5f, 0.17f);
                            var g = s + u * 4 + o * 0.6f - Vector3.up * 0.25f; for (int i = 0; i < 9; i++) { float x = i * 0.698f, y = x + 0.698f; kk.Tube(iron, g + (u * Mathf.Cos(x) + Vector3.up * Mathf.Sin(x)) * 0.14f, g + (u * Mathf.Cos(y) + Vector3.up * Mathf.Sin(y)) * 0.14f, 0.018f, 4, false); }
                            if ((int)(t / 9) % 3 == 1) { var h = s + u * 2 + o * 0.66f; foreach (int e in new[] { -1, 1 }) kk.Tube(iron, h + u * e * 0.2f + Vector3.up * 0.7f, h + u * e * 0.2f + Vector3.up * low, 0.02f, 5); for (int i = 0; i < 6; i++) kk.Tube(iron, h - u * 0.2f - Vector3.up * i * 0.28f, h + u * 0.2f - Vector3.up * i * 0.28f, 0.014f, 4, false); }
                        }
                    });
                }
            }
            foreach (var r in new[] { StadsTip, Gamla, Riddaro, Skepps, Djuro })
            {
                Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), 0, -1); if (r != StadsTip) Edge(new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), 0, 1);
                float to = Mathf.Min(r.yMax, QuayZ); Edge(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, to), -1, 0); Edge(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, to), 1, 0);
            }
            Edge(new Vector2(-3000, NZ0), new Vector2(Quay.xMin, NZ0), 0, -1); Edge(new Vector2(Quay.xMin, QuayZ), new Vector2(Quay.xMin, NZ0), -1, 0); Edge(new Vector2(Quay.xMin, QuayZ), new Vector2(-800, QuayZ), 0, -1);
            Edge(new Vector2(-600, QuayZ), new Vector2(Quay.xMax, QuayZ), 0, -1); Edge(new Vector2(Quay.xMax, QuayZ), new Vector2(Quay.xMax, NZ0), 1, 0); Edge(new Vector2(Quay.xMax, NZ0), new Vector2(3000, NZ0), 0, -1);
            Edge(new Vector2(-3000, -260), new Vector2(1400, -260), 0, 1);
            Edge(new Vector2(1400, -1500), new Vector2(1400, -260), 1, 0);
            // Ferries and boats at the quays.
            foreach (var (x, z) in new[] { (-60f, 97f), (60f, 97f), (-220f, 134.5f), (500f, 134.5f), (650f, 134.5f), (-230f, -177f), (20f, -177f), (1100f, 107f) }) Ferry(x, z, 90);
            for (int b = 0; b < 26; b++)
            {
                float x = R(-2800, 2800), z = R(-1450, 1450);
                if (OnLand(x, z, 20)) continue;
                float yaw = R(0, 360); bool sails = b % 4 != 0; Town.EuroThing(L, P(x, Town.OceanY, z), 6, 13, (k, p) => Town.EuroYacht(k, p, yaw, sails));
            }
            // Wooden boats along the old town.
            for (int b = 0; b < 12; b++) { int i = b; Town.EuroThing(L, P(-190 + b * 7 + (b > 5 ? 180 : 0), Town.OceanY + 0.12f, -172.6f), 3.4f, 1.4f, (k, p) => Town.EuroRowboat(k, p, 90, new[] { "#7A4A2A", "#F2F0EA", "#24405E", "#8E2A20" }[i % 4], 5.6f)); }
        }

        static bool OnLand(float x, float z, float pad)
        {
            foreach (var r in new[] { Norrmalm, Quay, StadsTip, Gamla, Riddaro, Skepps, Djuro, South })
                if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            return false;
        }

        // ---------- Streets and blocks ----------

        static void Streets()
        {
            var V = new System.Func<float, float, Vector2>((x, z) => new Vector2(x, z)); var gaps = new List<Rect>(reserved) { StationBlocks };
            for (int i = 0; i < nxs.Count; i++)
            {
                float x = nxs[i], w = StreetW(x, false);
                float end = x > StationBlocks.xMin && x < StationBlocks.xMax ? StationBlocks.yMin : NZ1;      // Vasagatan ends at the station
                L.Roads.Add(L.R(x - w / 2, NZ0, x + w / 2, end));
                for (float z = NZ0; z < end; z += 200) K(x, z + 50).Ground(asphalt, L.R(x - w / 2 + 1.6f, z, x + w / 2 - 1.6f, Mathf.Min(end, z + 200)), 0.012f, 0.25f);
                Town.EuroStreet(L, NorrUp[i % NorrUp.Length], w - 3.2f, w > 12, V(x, NZ0), V(x, NZ1), gaps);
            }
            for (int i = 0; i < nzs.Count; i++)
            {
                float z = nzs[i], w = StreetW(z, false);
                bool cut = z > StationBlocks.yMin && z < StationBlocks.yMax;
                foreach (var (a, b) in cut ? new[] { (NX0, StationBlocks.xMin - 3), (StationBlocks.xMax + 3, NX1) } : new[] { (NX0, NX1) })
                {
                    L.Roads.Add(L.R(a, z - w / 2, b, z + w / 2));
                    for (float x = a; x < b - 0.1f; x += 200) K(x + 100, z).Ground(asphalt, L.R(x, z - w / 2 + 1.6f, Mathf.Min(b, x + 200), z + w / 2 - 1.6f), 0.013f, 0.25f);
                }
                Town.EuroStreet(L, NorrAcross[i % NorrAcross.Length], w - 3.2f, w > 12, V(NX0, z), V(NX1, z), gaps);
            }
            for (int i = 0; i < sxs.Count; i++)
            {
                float x = sxs[i], w = StreetW(x, true);
                L.Roads.Add(L.R(x - w / 2, SZ0, x + w / 2, SZ1));
                for (float z = SZ0; z < SZ1; z += 200) K(x, z + 100).Ground(asphalt, L.R(x - w / 2 + 1.4f, z, x + w / 2 - 1.4f, Mathf.Min(SZ1, z + 200)), SoderH + 0.012f, 0.25f);
                Town.EuroStreet(L, SoderUp[i % SoderUp.Length], w - 2.8f, w > 12, V(x, SZ0), V(x, SZ1), reserved);
            }
            for (int i = 0; i < szs.Count; i++)
            {
                float z = szs[i], w = StreetW(z, true);
                L.Roads.Add(L.R(SX0, z - w / 2, SX1, z + w / 2));
                for (float x = SX0; x < SX1; x += 200) K(x + 100, z).Ground(asphalt, L.R(x, z - w / 2 + 1.4f, Mathf.Min(SX1, x + 200), z + w / 2 - 1.4f), SoderH + 0.013f, 0.25f);
                Town.EuroStreet(L, SoderAcross[i % SoderAcross.Length], w - 2.8f, false, V(SX0, z), V(SX1, z), reserved);
            }
            // The back of a corner house on Söder, seen from the yard behind it.
            K(-148, -637).Box(EuroTex.Stone("#C9A66B"), P(-147.8f, SoderH + 6, -636.8f), new Vector3(4.6f, 12, 0.24f), 0, 0.5f);
            // The bridges, and the lanes of the old town.
            void Bridge(string name, float x, float z0, float z1, float w) => Town.EuroRoad(L, name, Town.WayStreet, w, true, V(x, z0), V(x, z1)).Lift = 0.07f;
            Bridge("Vasabron", -150, 90, 150, 9.8f); Bridge("Norrbro", 0, 90, 150, 11.8f); Bridge("Slussbron", -100, -262, -170, 11.8f); Bridge("Djuröbron", 800, 100, 150, 9.8f); Bridge("Sjöbron", -1000, -262, 150, 9.8f);
            string[] lanes = { "Västerlånggatan", "Köpmangränd", "Svartmangatan", "Prästgränd", "Österlånggatan", "Trångsund", "Kindstugränd", "Skeppsgränd", "Slottskajen" };
            for (int i = 0; i < GXs.Length; i++) Town.EuroRoad(L, lanes[i], Town.WayStreet, Lane, false, V(GXs[i], GZs[0]), V(GXs[i], GZs[GZs.Length - 1]));
            for (int j = 0; j < GZs.Length; j++) Town.EuroRoad(L, new[] { "Kornhamn", "Kåkgränd", "Storkyrkogatan", "Myntgatan", "Norra kajen" }[j], Town.WayStreet, Lane, false, V(GXs[0], GZs[j]), V(GXs[GXs.Length - 1], GZs[j]));
            Town.EuroRoad(L, "", Town.WayStreet, Lane, false, V(-150, 78), V(-150, 92)); Town.EuroRoad(L, "", Town.WayStreet, Lane, false, V(0, 78), V(0, 92)); Town.EuroRoad(L, "", Town.WayStreet, Lane, false, V(-100, -172), V(-100, -158));
            CountryRoads();
            // A road out to Djurö's park and along Gamla's quay.
            L.Roads.Add(L.R(-260, -170, 240, -160)); L.Roads.Add(L.R(-260, 80, 240, 90));
        }

        static readonly string[] NorrUp = { "Fiskargatan", "Lindgatan", "Björkgatan", "Älggatan", "Rörsgatan", "Klippgatan", "Hovslagaregatan", "Smedjegatan", "Kungsvägen", "Vintergatan", "Klaragatan", "Rosengatan", "Hamngatan", "Sveavallen", "Norrbrogatan", "Trädgårdsgatan", "Kungsparksgatan", "Biblioteksgatan", "Sturevägen", "Nybrogatan", "Artillerigränd", "Skeppargatan", "Grevgatan", "Strandvägen", "Banérvägen", "Narvagatan", "Oxgatan" };
        static readonly string[] NorrAcross = { "Norra Kajen", "Hamnesplanaden", "Mäster Jons gata", "Kammakargatan", "Tegnérsgatan", "Rådmansvägen", "Kungstensgatan", "Odenvägen", "Frejgatan", "Norrtullsgatan" };
        static readonly string[] SoderUp = { "Ansgarievägen", "Heleneborgsgatan", "Varvsgatan", "Hornsgränd", "Torkelsgatan", "Ringvägen", "Rosenlundsgatan", "Swedenborgsvägen", "Mariagatan", "Timmermansgatan", "Götgatsbacken", "Östgötavägen", "Södermannavägen", "Nytorgsgatan", "Renstiernas väg", "Erstagatan", "Bondegatan", "Klippvägen", "Folkungavägen", "Barnängsgatan", "Vitabergsgatan" };
        static readonly string[] SoderAcross = { "Hammarbybacken", "Gotlandsgatan", "Blekingegatan", "Skånegatan", "Bondesongatan", "Åsögatan", "Kocksgatan", "Högbergsgatan", "Brännkyrkagatan", "Sankt Paulsgatan", "Fjällgatan" };

        /// The roads out of the city: along the shore, to the airport, round the lakes and through the woods.
        static void CountryRoads()
        {
            Abroad.Way Road(string name, int kind, float w, bool main, params float[] xz)
            {
                var p = new Vector2[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
                return Town.EuroRoad(L, name, kind, w, main, p);
            }
            const int C = Town.WayCountry, G = Town.WayGravel;
            Road("Flygplatsvägen", C, 11, true, -2150, -1000, -2150, -278, -1000, -278);
            Road("Söder Strandväg", C, 9, true, -1000, -278, 1000, -278);
            Road("Slussbacken", C, 11, true, -100, -262, -100, SZ1); Road("Katarinabacken", C, 8.6f, false, 150, -278, 150, SZ1);
            Road("Sjöbacken", C, 11, true, -1000, -262, -1000, SZ1); Road("Danviksbacken", C, 9.4f, false, 1000, -278, 1000, SZ1);
            Road("Terminalvägen", Town.WayStreet, 12, false, -2410, -1000, -1890, -1000);
            Road("Parkeringsvägen", C, 7.4f, false, -2410, -1000, -2410, -918, -1890, -918, -1890, -1000);
            // Sjöskogen: round both lakes.
            Road("Storsjövägen", C, 7.4f, false, -2150, -880, -2510, -866, -2700, -884, -2944, -872, -2946, -600, -2936, -344, -2700, -330, -2400, -352, -2150, -338);
            Road("Lillsjövägen", C, 7.4f, false, -2150, -850, -1900, -846, -1720, -862, -1566, -850, -1572, -600, -1556, -278);
            Road("Skogsstigen", G, 4.6f, false, -2150, -600, -2300, -610, -2440, -640); Road("Bastuvägen", G, 4.6f, false, -2700, -884, -2660, -840);
            // The mainland: the lakes in the west, the ring road north of the city, the farms in the east.
            Road("Mälsåkersvägen", C, 8, true, NX0, 650, -1750, 646, -2060, 860, -2320, 900, -2680, 886, -2946, 780, -2940, 330, -2700, 222, -2200, 252, -1800, 236, NX0, 250);
            Road("Norra Ringen", C, 9, true, -1700, 647, -1690, 900, -1712, 1290, -1200, 1296, -600, 1270, 0, 1296, 60, 1305, 100, 1310, 150, 1306, 220, 1291, 700, 1274, 1560, 1296, 1548, 1000, 1562, 650);
            foreach (float x in new[] { -400f, 0f, 400f }) Road(x == 0 ? "Norrtull" : x < 0 ? "Hagavägen" : "Roslagsvägen", C, 9, false, x, NZ1, x, 1160, x + 12, 1283);
            Road("Östra Landsvägen", C, 8, true, NX1, 650, 1562, 650, 2000, 636, 2410, 652, 2850, 640, 2862, 420, 2846, 226, 2300, 250, 1800, 232, NX1, 250);
            Road("Granviksvägen", C, 7.4f, false, 2410, 652, 2402, 900, 2412, 1214, 2000, 1200, 1553, 1214);
            Road("Kyrkvägen", G, 4.8f, false, 2000, 1200, 2010, 1330, 1960, 1420); Road("Ekbacksvägen", G, 4.8f, false, 2100, 242, 2080, 400, 2140, 520);
            Road("Tallbacken", G, 4.8f, false, -2200, 252, -2180, 420, -2060, 560, -2040, 850);
        }

        static Town.EuroRoadLook RoadLook() => new Town.EuroRoadLook
        {
            Asphalt = asphalt, Shoulder = Surf.Get("gravel", "#9A9284", 1, true) ?? concrete, Line = Shapes.Mat(Shapes.Hex("#ECECE8"), 0.15f), Gravel = Surf.Get("gravel", "#B9A98A", 1, true) ?? concrete, Snow = concrete,
            Post = white, Glint = dark, Pole = Look.Wood("#6E5B48"), Wire = dark, Sign = steel, Board = "#1F5FA8", Ink = "#F6F7F9", Yellow = true,
        };

        static void Block(List<float> xs, List<float> zs, int i, int j, float y0)
        {
            bool south = y0 > 0;
            float x0 = xs[i] + StreetW(xs[i], south) / 2, x1 = xs[i + 1] - StreetW(xs[i + 1], south) / 2;
            float z0 = zs[j] + StreetW(zs[j], south) / 2, z1 = zs[j + 1] - StreetW(zs[j + 1], south) / 2;
            var block = Rect.MinMaxRect(x0, z0, x1, z1);
            if (Reserved(block)) return;
            // The station's ground: nothing is built here, but the dice are thrown all the same, so the rest of the city stays as it was.
            bool vacant = !south && StationBlocks.Overlaps(block);
            var k = K((x0 + x1) / 2, (z0 + z1) / 2);
            const float Walk = 2.4f; int seed = i * 97 + j * 31 + (south ? 500 : 0);
            x0 += Walk; x1 -= Walk; z0 += Walk; z1 -= Walk;
            if (!vacant) { Town.EuroBegin(L, Rect.MinMaxRect(x0, z0, x1, z1), y0 + 0.06f); Town.EuroWalk(L, block, Walk, y0, true, seed); }
            float dist = new Vector2((x0 + x1) / 2, (z0 + z1) / 2 - (south ? -700 : 300)).magnitude;
            int fMin = dist < 600 ? 5 : 4, fMax = dist < 600 ? 7 : 6;
            float d = R(12, 15);
            if (!vacant) k.Ground(lawn, L.R(x0, z0, x1, z1), y0 + 0.01f, 0.1f);   // the courtyard
            Row(x0, x1, z0, z0 + d, true, fMin, fMax, vacant);
            Row(x0, x1, z1 - d, z1, true, fMin, fMax, vacant);
            if (z1 - z0 > 2 * d + 4)
            {
                Row(z0 + d, z1 - d, x0, x0 + d, false, fMin, fMax, vacant);
                Row(z0 + d, z1 - d, x1 - d, x1, false, fMin, fMax, vacant);
                for (int t = 0; t < 3; t++) { var at = P(R(x0 + d + 4, x1 - d - 4), y0, R(z0 + d + 4, z1 - d - 4)); float high = t == 0 ? R(9, 12) : t == 1 ? R(8, 11) : 1.4f; if (!vacant) Town.EuroTree(L, at, t == 0 ? Town.EuroPlant.Linden : t == 1 ? Town.EuroPlant.Birch : Town.EuroPlant.Bush, high); }
            }
            for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (rnd.NextDouble() < 0.25f) { if (vacant) RI(0, 3); else ParkedCar(K(x, z0 - Walk - 1.4f), P(x, y0, z0 - Walk - 1.3f), 90); }
            if (vacant) return;
            for (float x = x0 + 6; x < x1; x += 30) Town.EuroLamp(L, P(x, y0 + 0.09f, z0 - Walk + 0.4f), 2);
            for (float z = z0 + 10; z < z1; z += 30) Town.EuroLamp(L, P(x0 - Walk + 0.4f, y0 + 0.09f, z), 2);
            // Linden trees along the wide avenues.
            if (StreetW(xs[i], south) >= 14) for (float z = z0 + 6; z < z1; z += 12) Linden(k, P(x0 - Walk - 0.6f, y0, z));
        }

        static void Row(float a, float b, float c, float e, bool alongX, int fMin, int fMax, bool vacant = false)
        {
            float s = a;
            while (s < b - 4)
            {
                float w = 3 * RI(4, 9);
                if (b - (s + w) < 10) w = b - s;
                float t = s + w;
                var lot = alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t);
                bool palace = w > 14 && rnd.NextDouble() < 0.14f;
                int floors = RI(fMin, fMax + 1) - (palace ? 1 : 0), its = RI(0, 100000); string top = palace ? null : rnd.NextDouble() < 0.45f ? "copper|#6E9C8A" : rnd.NextDouble() < 0.5f ? "copper|#4A5058" : "rooftile|#8E4A36";
                if (!vacant) Town.EuroBuilding(lot, palace ? "palace" : "stone town", floors, its, -1, -1, top);
                s = t;
            }
        }

        // ---------- Props ----------

        static void Lamp(Kit k, Vector3 at, bool hanging) => Town.EuroLamp(L, at, hanging ? 0 : 2);

        static void Linden(Kit k, Vector3 at) => Town.EuroTree(L, at, Town.EuroPlant.Linden, 8.4f + Mathf.Abs(at.z * 3 + at.x) % 2);

        static void Birch(Kit k, Vector3 at, float s = 1) => Town.EuroTree(L, at, Town.EuroPlant.Birch, 9.4f * s);

        static void Spruce(Kit k, Vector3 at, float s = 1) => Town.EuroTree(L, at, (int)Mathf.Abs(at.x + at.z) % 4 == 0 ? Town.EuroPlant.Pine : Town.EuroPlant.Spruce, 10.5f * s);

        static void ParkedCar(Kit k, Vector3 at, float yaw)
        {
            int kind = RI(0, 3) == 0 ? 0 : 1; if (Basement.Driveway(at.x, at.z)) return;
            Town.EuroCar(L, at, yaw, kind);
            var q = Quaternion.Euler(0, yaw, 0);
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            var fw = q * Vector3.forward; var rt = q * Vector3.right;
            float hx = Mathf.Abs(fw.x) * 2.2f + Mathf.Abs(rt.x) * 0.9f, hz = Mathf.Abs(fw.z) * 2.2f + Mathf.Abs(rt.z) * 0.9f;
            Solid(c.x - hx, c.z - hz, c.x + hx, c.z + hz);
        }

        static void Bench(Kit k, Vector3 at, float yaw) => Town.EuroBenchAt(L, at, yaw, true);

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

        /// An iron railing: a plain band from afar, bars, rings and a handrail close up.
        static void IronRail(Vector3 a, Vector3 b, float high)
        {
            var d = b - a; float len = d.magnitude; var turn = Quaternion.LookRotation(d); var up = Vector3.up; var iron = Shapes.Mat(Shapes.Hex("#1F2A26"), 0.45f);
            Town.EuroSwap(L, (a + b) / 2, len / 2, high, (k, p) => { k.Box(iron, p + up * high, new Vector3(0.08f, 0.07f, len), turn, Vector2.one * 0.5f, true, true); k.Box(iron, p + up * 0.15f, new Vector3(0.05f, 0.05f, len), turn, Vector2.one * 0.5f); for (float t = 0.5f; t < len; t += 1) k.Box(iron, p + d * (t / len - 0.5f) + up * high / 2, new Vector3(0.04f, high, 0.04f), turn, Vector2.one * 0.5f, false); },
                (k, p) =>
                {
                    k.Box(iron, p + up * high, new Vector3(0.09f, 0.05f, len), turn, Vector2.one * 0.5f, true, true); foreach (float y in new[] { 0.12f, high - 0.24f }) k.Box(iron, p + up * y, new Vector3(0.04f, 0.035f, len), turn, Vector2.one * 0.5f, true, true);
                    for (float t = 0.08f; t < len; t += 0.15f) k.Box(iron, p + d * (t / len - 0.5f) + up * (high + 0.0f) / 2, new Vector3(0.018f, high, 0.018f), turn, Vector2.one * 0.5f, false);
                    for (float t = 0.155f; t < len - 0.1f; t += 0.3f) { var c = p + d * (t / len - 0.5f) + up * (high - 0.12f); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4, h = g + Mathf.PI / 4; k.Tube(iron, c + turn * new Vector3(0, Mathf.Sin(g), Mathf.Cos(g)) * 0.07f, c + turn * new Vector3(0, Mathf.Sin(h), Mathf.Cos(h)) * 0.07f, 0.009f, 3, false); } }
                });
        }

        /// A white archipelago boat: two decks of windows, wheelhouse, yellow funnel, lifebuoys and flags.
        static void Ferry(float x, float z, float yaw)
        {
            var hullW = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.45f); var hullB = Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.45f); var funnel = Shapes.Mat(Shapes.Hex("#E0B330"), 0.45f); var teak = Look.Wood("#8A5E3A"); var pane = Shapes.Mat(Shapes.Hex("#2C3E4C"), 0.92f); var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.4f);
            Town.EuroThing(L, P(x, Town.OceanY, z), 14, 10, (k, at) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => at + q * new Vector3(a, b, c); void B(Material m, float a, float b, float c, float sx, float sy, float sz) => k.Box(m, A(a, b, c), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true);
                Town.EuroHull(k, at - Vector3.up * 0.5f, q, hullB, teak, 27, 6, 1.5f, 0.7f, 0.1f); Town.EuroHull(k, at + Vector3.up * 1.0f, q, hullW, teak, 27.2f, 6.1f, 0.75f, 0.7f, 0.1f);
                foreach (var (y, w, z0, z1) in new[] { (1.75f, 4.7f, -10.5f, 7f), (4.05f, 4.2f, -8f, 4f) })
                {
                    B(hullW, 0, y + 0.4f, (z0 + z1) / 2, w, 0.8f, z1 - z0); B(pane, 0, y + 1.25f, (z0 + z1) / 2, w - 0.06f, 0.95f, z1 - z0 - 0.06f); B(hullW, 0, y + 1.95f, (z0 + z1) / 2, w, 0.5f, z1 - z0); for (float c = z0; c <= z1 + 0.01f; c += (z1 - z0) / 11) foreach (int e in new[] { -1, 1 }) B(hullW, e * (w / 2 - 0.02f), y + 1.25f, c, 0.08f, 0.98f, 0.24f); foreach (float c in new[] { z0, z1 }) for (int i = -2; i <= 2; i++) B(hullW, i * w / 4.2f, y + 1.25f, c, 0.2f, 0.98f, 0.06f);
                    B(teak, 0, y + 2.24f, (z0 + z1) / 2 - 0.4f, 5.6f, 0.1f, z1 - z0 + 2);
                    foreach (int e in new[] { -1, 1 }) { foreach (float h in new[] { 0.45f, 0.95f }) k.Tube(hullW, A(e * 2.75f, y + 2.25f + h, z0 - 1.3f), A(e * 2.75f, y + 2.25f + h, z1 + 0.5f), 0.025f, 4, false); for (float c = z0 - 1.3f; c <= z1 + 0.5f; c += 1.5f) k.Tube(hullW, A(e * 2.75f, y + 2.25f, c), A(e * 2.75f, y + 3.2f, c), 0.025f, 4, false); }
                }
                B(hullW, 0, 6.8f, 1.6f, 3, 1, 2.6f); B(pane, 0, 7.6f, 1.6f, 2.94f, 0.75f, 2.54f); B(hullW, 0, 8.05f, 1.6f, 3.4f, 0.16f, 3.1f); foreach (int e in new[] { -1, 1 }) foreach (float c in new[] { 0.35f, 2.85f }) B(hullW, e * 1.45f, 7.6f, c, 0.12f, 0.8f, 0.12f);
                k.Cyl(funnel, A(0, 6.3f, -3), 0.85f, 1.9f, 14, false, 0.5f, 0.75f); k.Cyl(hullB, A(0, 7.4f, -3), 0.81f, 0.3f, 14, false); k.Cyl(dark, A(0, 8.2f, -3), 0.77f, 0.3f, 14); k.Tube(white, A(0, 8.1f, 1), A(0, 10.4f, 0.6f), 0.05f, 6); k.Tube(white, A(0, 1.8f, -13), A(0, 4.4f, -13.8f), 0.04f, 5); B(hullB, 0, 4, -14.2f, 0.02f, 0.6f, 0.95f); B(funnel, 0, 4, -14.2f, 0.03f, 0.13f, 0.95f); B(funnel, 0, 4, -13.95f, 0.03f, 0.6f, 0.13f);
                for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) k.Tube(i % 2 == 0 ? red : funnel, A(e * 2.36f, 2.2f, -9 + i * 5), A(e * 2.44f, 2.2f, -9 + i * 5), 0.36f, 12); for (int i = 0; i < 4; i++) B(teak, i % 2 == 0 ? -1.1f : 1.1f, 6.7f, -7 + i / 2 * 1.6f, 1.5f, 0.08f, 0.45f);
                for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) k.Tube(dark, A(e * 3.05f, 0.9f, -9 + i * 3), A(e * 3.25f, 0.9f, -9 + i * 3), 0.3f, 10);
            });
        }

        /// The four sides of a rectangle, each from its left end to its right as you look at it.
        static IEnumerable<(Vector3 a, Vector3 b)> Around(Rect r)
        {
            Vector3 sw = P(r.xMin, r.yMin), se = P(r.xMax, r.yMin), ne = P(r.xMax, r.yMax), nw = P(r.xMin, r.yMax);
            yield return (sw, se); yield return (se, ne); yield return (ne, nw); yield return (nw, sw);
        }

        static void Ledges(Kit k, Material m, Rect r, float y, float high, float reach) { foreach (var (a, b) in Around(r)) Town.EuroLedge(k, m, a + Vector3.up * y, b + Vector3.up * y, high, reach); }

        /// n tall windows with real frames in a wall that is already there. kind 1 round, 2 pointed; w how much of its bay each takes.
        static void Lancets(Kit k, Material frame, Vector3 a, Vector3 b, float y, float high, int n, float w, int kind)
        {
            var pane = Shapes.Mat(Shapes.Hex("#2C3946"), 0.88f); var d = (b - a) / n; var o = Vector3.Cross(Vector3.up, d.normalized); var turn = Quaternion.LookRotation(-o); float wide = d.magnitude * w;
            for (int i = 0; i < n; i++)
            {
                var c = a + d * (i + 0.5f) + Vector3.up * y + o * 0.16f; var h = d * w * 0.62f;
                Town.EuroArches(k, frame, c - h, c + h, high + 0.3f, 1, 0.8f, high - wide * (kind == 2 ? 0.8f : 0.5f), kind, 0.12f, pane, frame);
                k.Box(frame, c + Vector3.up * high * 0.46f - o * 0.04f, new Vector3(0.09f, high * 0.92f, 0.08f), turn, Vector2.one * 0.5f); for (int j = 1; j < 4; j++) k.Box(frame, c + Vector3.up * high * 0.22f * j - o * 0.04f, new Vector3(wide, 0.07f, 0.06f), turn, Vector2.one * 0.5f);
                k.Box(frame, c + o * 0.05f, new Vector3(wide * 1.35f, 0.16f, 0.36f), turn, Vector2.one * 0.5f, true, true);
            }
        }
    }
}
