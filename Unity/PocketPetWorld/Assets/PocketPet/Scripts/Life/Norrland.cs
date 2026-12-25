using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 6, the far north: Kiruvik, a snowy mining-and-railway town a night train's ride
    /// north of Norrhamn. Painted wooden houses with snow on the roofs, the big red wooden
    /// church and its bell tower, the station and the night train, Ishotellet (a hotel carved
    /// from river ice), a frozen lake, reindeer, a husky kennel, snowmobiles, snowy spruce
    /// and birch, fells rising to bare mountains in the north, and the northern lights
    /// rippling over it all at night.
    public static class Norrland
    {
        static Abroad.Land L;
        static System.Random rnd;
        static readonly Dictionary<Vector2Int, Kit> kits = new Dictionary<Vector2Int, Kit>();
        static Material snow, rock, ice, packed, wood, bark, spruce, snowTop, birch, white, dark, glass, lamp, falu, iceBlue, rail;

        public static readonly Rect Valley = Rect.MinMaxRect(-1250, -900, 1450, 420);
        public static readonly Rect Lake = Rect.MinMaxRect(-900, -620, -260, -110);
        public static readonly Rect Town = Rect.MinMaxRect(250, -280, 950, 320);
        public const float TrackZ = -345;
        public static Vector3 Station, IceHotel, Kennel, ReindeerPen, SnowmobileHut, ChurchDoor;
        public static Aurora Sky;
        public static readonly Dictionary<string, Aurelia.DoorSpot> Doors = new Dictionary<string, Aurelia.DoorSpot>();

        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static int RI(int a, int b) => rnd.Next(a, b);
        static Vector3 P(float x, float y, float z) => L.W(x, y, z);
        static Vector3 P(float x, float z) => L.W(x, 0, z);
        static Vector3 G(float x, float z) => P(x, Height(x, z), z);
        static float S01(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));
        static void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));

        static Kit K(float x, float z)
        {
            var w = P(x, z);
            var key = new Vector2Int(Mathf.FloorToInt(w.x / Abroad.TileSize), Mathf.FloorToInt(w.z / Abroad.TileSize));
            if (!kits.TryGetValue(key, out var k)) { k = new Kit { Chart = true }; kits[key] = k; }
            return k;
        }

        /// Ground height: a flat valley floor for the town, the lake and the railway, rolling
        /// snowy fells around it and real mountains to the north.
        public static float Height(float x, float z)
        {
            if (Mathf.Abs(z - TrackZ) < 14) return 0;
            float dx = Mathf.Max(Valley.xMin - x, 0, x - Valley.xMax), dz = Mathf.Max(Valley.yMin - z, 0, z - Valley.yMax);
            float outside = Mathf.Sqrt(dx * dx + dz * dz);
            float hills = 26 + 18 * Mathf.Sin(x / 230f) * Mathf.Cos(z / 190f) + 8 * Mathf.Sin(x / 77f + z / 93f);
            float north = 320 * S01((z - 700) / 700f) * (0.75f + 0.25f * Mathf.Sin(x / 380f));
            float trackFade = S01((Mathf.Abs(z - TrackZ) - 14) / 120f);
            return (hills * S01(outside / 260f) + north) * trackFade;
        }

        public static IEnumerator Build(Abroad.Land land)
        {
            L = land;
            rnd = new System.Random(6767);
            kits.Clear();
            snow = Surf.Get("snow", "#EEF2F7", 1, true); rock = EuroTex.Stone("#7E848C"); ice = Shapes.Mat(Shapes.Hex("#CFE3EE"), 0.85f);
            packed = Surf.Get("snow", "#9AA5B2", 0.6f, true) ?? Shapes.Mat(Shapes.Hex("#C9CFD6"), 0.2f); wood = Look.Wood("#8A6A4A"); bark = Shapes.Mat(Shapes.Hex("#4E3F33"), 0.1f);
            spruce = Shapes.Mat(Shapes.Hex("#263F2C"), 0.08f); snowTop = Surf.Get("snow", "#F4F7FA", 1, false); birch = Shapes.Mat(Shapes.Hex("#E8E4DA"), 0.15f);
            white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f); dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.3f); glass = Shapes.Mat(Shapes.Hex("#8FB4C8"), 0.92f);
            lamp = Shapes.Glow(Shapes.Hex("#FFD99A")); falu = EuroTex.Siding("#8E2A20"); iceBlue = Shapes.Glow(Shapes.Hex("#7FC8F0")); rail = Shapes.Mat(Shapes.Hex("#6E6E70"), 0.6f);
            yield return null;

            L.Height = Height;
            L.Arrive = P(600, -322); L.ArriveYaw = 0;
            L.Door = P(600, -330); L.DoorStand = P(600, -328.6f);
            L.Taxi = P(640, -318); L.Rental = P(560, -322);
            L.Hours = 0;
            L.Districts.Add((L.R(Town.xMin, Town.yMin, Town.xMax, Town.yMax), "Kiruvik"));
            L.Districts.Add((L.R(-3000, -1500, 3000, 1500), "Norrland"));
            L.Spots.Add(("Kiruvik station", P(600, -322), 0));
            L.Spots.Add(("Kiruvik church", P(610, 45), 0));
            L.Spots.Add(("Ishotellet", P(-200, -300), 180));
            L.Spots.Add(("The frozen lake", P(-580, -100), 180));
            L.Spots.Add(("Husky kennel", P(1100, -150), 0));
            L.Spots.Add(("Reindeer meadow", P(1050, 250), 0));
            L.Solid(L.R(-3000, -1500, 3000, -1494)); L.Solid(L.R(-3000, 1494, 3000, 1500)); L.Solid(L.R(-3000, -1500, -2994, 1500)); L.Solid(L.R(2994, -1500, 3000, 1500));

            // The snowy ground, cut in tiles.
            int n = 0;
            for (float x = -3000; x < 3000; x += 20)
            {
                for (float z = -1500; z < 1500; z += 20)
                {
                    float h00 = Height(x, z), h01 = Height(x, z + 20), h11 = Height(x + 20, z + 20), h10 = Height(x + 20, z);
                    float slope = Mathf.Max(Mathf.Abs(h00 - h11), Mathf.Abs(h01 - h10)) / 28f;
                    var m = slope > 0.7f ? rock : snow;
                    K(x + 10, z + 10).Hill(m, P(x, h00, z), P(x, h01, z + 20), P(x + 20, h11, z + 20), P(x + 20, h10, z), new Vector2(x, z) * 0.05f, new Vector2(x, z + 20) * 0.05f, new Vector2(x + 20, z + 20) * 0.05f, new Vector2(x + 20, z) * 0.05f);
                }
                if (++n % 10 == 0) yield return null;
            }
            yield return Abroad.FlushKits(L, kits, "Norrland");
            // The frozen lake: blue-white ice you can walk on, with snowdrifts.
            for (float x = Lake.xMin; x < Lake.xMax; x += 200)
                for (float z = Lake.yMin; z < Lake.yMax; z += 200)
                    K(x + 100, z + 100).Ground(ice, L.R(x, z, Mathf.Min(x + 200, Lake.xMax), Mathf.Min(z + 200, Lake.yMax)), 0.04f, 0.05f);
            for (int d = 0; d < 40; d++) { float x = R(Lake.xMin, Lake.xMax), z = R(Lake.yMin, Lake.yMax); K(x, z).Dome(snow, P(x, 0, z), R(2, 6), R(0.3f, 0.8f), 8, 2); }
            yield return null;

            Railway(); yield return null;
            TownStreets(); yield return null;
            Church(); yield return null;
            StationAndTrain(); yield return null;
            IceHotelBuild(); yield return null;
            KennelAndSnowmobiles(); yield return null;
            Reindeer(); yield return null;
            yield return Abroad.FlushKits(L, kits, "Norrland");
            yield return PocketPet.Town.EuroRoads(L, K, Height, new PocketPet.Town.EuroRoadLook { Asphalt = packed, Shoulder = snow, Line = snow, Gravel = packed, Snow = packed, Tracks = Shapes.Mat(Shapes.Hex("#6F7A87"), 0.6f), Post = Shapes.Mat(Shapes.Hex("#E2762E"), 0.4f), Glint = white, Pole = Look.Wood("#6E5B48"), Wire = dark, Sign = white, Yellow = true });
            yield return Forest();
            Doors.Clear();
            Doors["home5"] = Abroad.FrontDoor(L, K, Height, 410, -216, "Fjällstugan", "#F2F0EA", "#5B3A2A", true);
            Doors["cafe"] = Abroad.FrontDoor(L, K, Height, 690, -216, "Kaffe & Bulle", "#F6EBD9", "#8E2A20");
            People(); yield return null;

            yield return Abroad.FlushKits(L, kits, "Norrland");
            yield return AbroadFar.Build(L, (x, z) => (Lake.Contains(new Vector2(x, z)) ? ice : snow, Height(x, z)));
            foreach (var t in L.Tiles.Values) t.gameObject.SetActive(false);

            // The northern lights hang over everything (not part of any tile).
            var sky = new GameObject("Northern lights");
            sky.transform.SetParent(L.Root, false);
            Sky = sky.AddComponent<Aurora>(); Sky.Build(P(200, 0, 0));
        }

        // ---------- The town ----------

        static void Railway()
        {
            var bedM = Surf.Get("gravel", "#8E8A84") ?? Shapes.Mat(Shapes.Hex("#8E8A84"), 0.1f);
            for (float x = -2990; x < 2990; x += 40)
            {
                var k = K(x + 20, TrackZ); float xx = x;
                k.Box(bedM, P(x + 20, 0.15f, TrackZ), new Vector3(40, 0.3f, 4.2f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) { k.Box(rail, P(x + 20, 0.44f, TrackZ + e * 0.72f), new Vector3(40, 0.14f, 0.07f), 0, 0.5f); k.Box(snow, P(x + 20, 0.12f, TrackZ + e * 2.4f), new Vector3(40, 0.36f, 1), 0, 0.5f); }
                PocketPet.Town.EuroSwap(L, P(x + 20, 0.3f, TrackZ), 20, 0.4f, null, (kk, p) => { for (float s = -19.7f; s < 20; s += 0.62f) kk.Box(wood, p + new Vector3(s, 0.02f, 0), new Vector3(0.24f, 0.12f, 2.6f), 0, 0.5f); });
                if (((int)(x / 40)) % 2 == 0)
                {
                    // Masts with their arms and insulators, the wire sagging between them.
                    var m = P(x + 20, TrackZ - 3.2f); k.Cyl(dark, m, 0.13f, 7.2f, 7, true, 0.5f, 0.09f); k.Tube(dark, m + Vector3.up * 6.6f, m + new Vector3(0, 6.9f, 3.4f), 0.05f, 5); k.Tube(dark, m + Vector3.up * 5.6f, m + new Vector3(0, 6.1f, 3.3f), 0.04f, 5); k.Tube(Shapes.Mat(Shapes.Hex("#6B3A2A"), 0.5f), m + new Vector3(0, 6.62f, 0.3f), m + new Vector3(0, 6.68f, 0.8f), 0.09f, 7); for (int s = 0; s < 8; s++) { Vector3 W(float t) => m + new Vector3(t * 80, 6.9f - 2.6f * t * (1 - t), 3.3f); k.Tube(dark, W(s / 8f), W((s + 1) / 8f), 0.014f, 3, false); k.Tube(dark, m + new Vector3(s * 10, 5.95f, 3.3f), m + new Vector3(s * 10 + 10, 5.95f, 3.3f), 0.012f, 3, false); k.Tube(dark, W(s / 8f), m + new Vector3(s * 10, 5.95f, 3.3f), 0.007f, 3, false); }
                }
            }
            L.Solid(L.R(-3000, TrackZ - 2.2f, 520, TrackZ - 1.6f));
            L.Solid(L.R(680, TrackZ - 2.2f, 3000, TrackZ - 1.6f));
        }

        static readonly string[] HouseWalls = { "#8E2A20", "#D9A441", "#E8C468", "#8FA58A", "#E7D7B8", "#5D7FA6", "#B5533C" };

        static void TownStreets()
        {
            // Packed-snow streets on a grid; wooden houses with snowy roofs, fences, lamps and parked cars.
            var xs = new List<float>(); for (float x = Town.xMin; x <= Town.xMax; x += 70) xs.Add(x);
            var zs = new List<float>(); for (float z = Town.yMin; z <= Town.yMax; z += 60) zs.Add(z);
            foreach (var x in xs) { for (float z = Town.yMin; z < Town.yMax; z += 100) K(x, z + 50).Ground(packed, L.R(x - 4, z, x + 4, z + 100), 0.03f, 0.5f); L.Roads.Add(L.R(x - 4, Town.yMin, x + 4, Town.yMax)); }
            // Names for the map, and the plowed roads out to the ice hotel, the lake, the dogs and the fells.
            string[] up = { "Gruvvägen", "Stationsgatan", "Geologgatan", "Kyrkogatan", "Föreningsgatan", "Skolgatan", "Bergmästaregatan", "Renstigen", "Fjällvägen", "Norrskensgatan" }, across = { "Järnvägsgatan", "Köpmangatan", "Snögatan", "Vintervägen", "Samegatan", "Lappgatan", "Polargatan", "Midnattsgatan", "Toppvägen", "Nordgatan", "Högalid" };
            for (int i = 0; i < xs.Count; i++) PocketPet.Town.EuroRoad(L, up[i % up.Length], PocketPet.Town.WayStreet, 6.2f, i == 5, new Vector2(xs[i], Town.yMin), new Vector2(xs[i], Town.yMax));
            for (int i = 0; i < zs.Count; i++) PocketPet.Town.EuroRoad(L, across[i % across.Length], PocketPet.Town.WayStreet, 6.2f, i == 0, new Vector2(Town.xMin, zs[i]), new Vector2(Town.xMax, zs[i]));
            void Road(string name, float w, bool main, params Vector2[] p) => PocketPet.Town.EuroRoad(L, name, PocketPet.Town.WaySnow, w, main, p);
            Vector2 V(float x, float z) => new Vector2(x, z);
            Road("Isvägen", 7.2f, true, V(250, -220), V(120, -224), V(-40, -262), V(-190, -270), V(-232, -240));
            Road("Sjövägen", 6, false, V(250, 20), V(80, 10), V(-120, -10), V(-420, -78), V(-640, -84));
            Road("Hundspannsvägen", 6.6f, true, V(950, -160), V(1010, -156), V(1068, -128), V(1160, -120), V(1300, -60), V(1310, 120), V(1160, 176), V(1010, 176), V(950, 140));
            Road("Fjällvägen norrut", 6.4f, false, V(600, 320), V(604, 430), V(520, 560), V(300, 640), V(40, 600), V(-220, 520), V(-520, 380), V(-760, 180), V(-960, -100), V(-960, -262), V(-640, -84));
            L.Map.Add((L.R(Lake.xMin, Lake.yMin, Lake.xMax, Lake.yMax), Shapes.Hex("#B8DDF0"), 1)); L.Map.Add((L.R(Town.xMin, Town.yMin, Town.xMax, Town.yMax), Shapes.Hex("#F1EDE6"), 1)); L.Map.Add((L.R(-3000, TrackZ - 2, 3000, TrackZ + 2), Shapes.Hex("#8A93A3"), 3));
            foreach (var z in zs) { for (float x = Town.xMin; x < Town.xMax; x += 100) K(x + 50, z).Ground(packed, L.R(x, z - 4, x + 100, z + 4), 0.035f, 0.5f); L.Roads.Add(L.R(Town.xMin, z - 4, Town.xMax, z + 4)); }
            K(600, -310).Ground(packed, L.R(Town.xMin, -330, Town.xMax, Town.yMin), 0.03f, 0.5f);
            int n = 0;
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < zs.Count; j++)
                {
                    float x0 = xs[i] + 6, x1 = xs[i + 1] - 6, z0 = zs[j] + 6, z1 = zs[j + 1] - 6;
                    var cell = Rect.MinMaxRect(x0, z0, x1, z1);
                    // Banks the plow threw up along the streets, with gaps at the houses' paths.
                    void Bank(float bx, float bz, bool alongX)
                    {
                        if (Basement.Driveway(L.Origin.x + bx, L.Origin.y + bz)) return;      // the way down to a garage is kept clear
                        int seed = n; Vector3 Along(float t) => alongX ? new Vector3(t, 0, 0) : new Vector3(0, 0, t);
                        PocketPet.Town.EuroSwap(L, P(bx, bz), 3.4f, 1, (k, p) => k.Tube(snow, p + Along(-3.4f) + Vector3.up * 0.05f, p + Along(3.4f) + Vector3.up * 0.05f, 0.6f, 6),
                            (k, p) => { for (int q = 0; q < 4; q++) k.Dome(snow, p + Along(q * 1.8f - 2.7f) + new Vector3(0, -0.08f, 0) + (alongX ? Vector3.forward : Vector3.right) * (q % 2 * 0.3f), 1.1f + (q * 7 + seed) % 3 * 0.25f, 0.5f + (q * 5 + seed) % 4 * 0.12f, 9, 3); });
                    }
                    for (float bx = x0 + 3; bx < x1; bx += 7) { Bank(bx, z0 - 1.6f, true); Bank(bx, z1 + 1.6f, true); } for (float bz = z0 + 3; bz < z1; bz += 7) { Bank(x0 - 1.6f, bz, false); Bank(x1 + 1.6f, bz, false); }
                    if (cell.Overlaps(Rect.MinMaxRect(560, 20, 660, 110))) continue;   // the church
                    for (float hx = x0 + 2; hx < x1 - 9; hx += R(14, 18))
                    {
                        House(Rect.MinMaxRect(hx, z0 + 2.4f, hx + R(9, 12), z0 + R(9.6f, 11)), HouseWalls[RI(0, HouseWalls.Length)], 0, n++);
                        House(Rect.MinMaxRect(hx, z1 - R(9.6f, 11), hx + R(9, 12), z1 - 2.4f), HouseWalls[RI(0, HouseWalls.Length)], 1, n++);
                        float mid = (z0 + z1) / 2; PocketPet.Town.EuroTree(L, P(hx + 12.6f, z0 + 7), n % 4 < 2 ? PocketPet.Town.EuroPlant.BareBirch : PocketPet.Town.EuroPlant.SnowSpruce, R(6, 9)); if (n % 3 == 0) PocketPet.Town.EuroTree(L, P(hx + 5, mid), PocketPet.Town.EuroPlant.SnowSpruce, R(7, 10)); PocketPet.Town.EuroFence(L, P(hx - 1, mid), P(hx + 11, mid), n % 4 == 0 ? "#8E2A20" : "#E9E5DB", true);
                    }
                    if (n % 3 != 0) { float cx = x0 + 9 + n % 5 * 7; PocketPet.Town.EuroCar(L, P(cx, z0 - 3.4f), 90, 1); Solid(cx - 2.3f, z0 - 4.4f, cx + 2.3f, z0 - 2.4f); }
                    for (float lx = x0; lx < x1; lx += 24) Lamp(K(lx, z0 - 0.5f), P(lx, z0 - 0.5f));
                }
        }

        static void Lamp(Kit k, Vector3 at)
        {
            PocketPet.Town.EuroLamp(L, at, 2);
            k.Dome(snow, at - Vector3.up * 0.05f, 0.7f, 0.3f, 9, 2);
        }

        static void Church()
        {
            // The big red wooden church: a steep shingled roof almost to the ground under snow, gables on
            // every side, a crowd of gilded figures along the eaves, and a bell tower on its own.
            var c = new Vector2(610, 70); var up = Vector3.up;
            var k = K(c.x, c.y); var shingle = Surf.Get("shingle", "#6B2A22") ?? falu; var redT = Shapes.Mat(Shapes.Hex("#7A241C"), 0.25f); var gild = Shapes.Mat(Shapes.Hex("#D9B24A"), 0.8f); var lit = Shapes.Glow(Shapes.Hex("#FFD48A"));
            var r = Rect.MinMaxRect(c.x - 22, c.y - 16, c.x + 22, c.y + 16);
            k.Block(falu, P(c.x, -0.3f, c.y), new Vector3(44, 5.3f, 32), 0, 0.5f); k.Block(Surf.Get("ashlar", "#7E848C") ?? rock, P(c.x, -0.3f, c.y), new Vector3(44.6f, 1, 32.6f), 0, 0.5f);
            // A tent of two tiers: broad skirts, a band of windows, then the high roof with a lantern and spire.
            k.Gable(shingle, falu, P(c.x, 5, c.y), 44, 32, 17, 0, 1.8f, 0.5f); k.Gable(shingle, falu, P(c.x, 5, c.y), 32, 44, 17, 90, 1.8f, 0.5f);
            // Snow lies on the slopes in broad patches; the ridges and edges stay red.
            for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); float hw = q % 2 == 0 ? 22 : 16, hd = q % 2 == 0 ? 16 : 22; float sl = 17 / hd; for (int i = 0; i < 7; i++) for (int e = -1; e <= 1; e += 2) { float d0 = 0.8f + i * 2.2f, d1 = d0 + 1.9f; Vector3 S(float x, float d) => P(c.x, 5.3f + (hd - d) * sl, c.y) + t * new Vector3(x, 0, -d); if (d1 > hd) break; float a0 = d0 * hw / hd, a1 = d1 * hw / hd; float o0 = a0 + 0.6f, o1 = a1 + 0.6f, end = hw + 1.4f; if (o1 > end - 1) break; if (e < 0) k.Quad(snowTop, S(-end, d1), S(-end, d0), S(-o0, d0), S(-o1, d1), Vector2.zero, Vector2.up, new Vector2((end - o0) / 2, 1), new Vector2((end - o1) / 2, 0)); else k.Quad(snowTop, S(o1, d1), S(o0, d0), S(end, d0), S(end, d1), Vector2.zero, Vector2.up, new Vector2((end - o0) / 2, 1), new Vector2((end - o1) / 2, 0)); } }
            k.Block(falu, P(c.x, 18, c.y), new Vector3(9, 6.4f, 9), 0, 0.5f); for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); for (int i = -1; i <= 1; i++) { k.Box(redT, P(c.x, 21.6f, c.y) + t * new Vector3(i * 2.6f, 0, -4.5f), new Vector3(2, 3.4f, 0.3f), t, Vector2.one * 0.5f, true, true); k.Box(lit, P(c.x, 21.6f, c.y) + t * new Vector3(i * 2.6f, 0, -4.6f), new Vector3(1.5f, 2.9f, 0.2f), t, Vector2.one * 0.5f); foreach (float x in new[] { -0.25f, 0.25f }) k.Box(redT, P(c.x, 21.6f, c.y) + t * new Vector3(i * 2.6f + x, 0, -4.72f), new Vector3(0.07f, 2.9f, 0.05f), t, Vector2.one * 0.5f); k.Box(redT, P(c.x, 21.6f, c.y) + t * new Vector3(i * 2.6f, 0.4f, -4.72f), new Vector3(1.5f, 0.07f, 0.05f), t, Vector2.one * 0.5f); } }
            k.Cyl(shingle, P(c.x, 24.4f, c.y), 7.6f, 8.6f, 4, false, 0.5f, 0.5f); k.Cyl(snowTop, P(c.x, 25.6f, c.y), 6.2f, 4.4f, 4, false, 0.5f, 2.6f); k.Tube(gild, P(c.x, 32.4f, c.y), P(c.x, 37, c.y), 0.16f, 6, true, 0.05f); k.Dome(gild, P(c.x, 33.4f, c.y), 0.5f, 0.6f, 9, 3); k.Box(gild, P(c.x, 36, c.y), new Vector3(1.5f, 0.12f, 0.12f), 0, 0.5f, true, true);
            // Each gable: braces, boards, a tall window of many panes; the south one has the porch.
            for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); float d = q % 2 == 0 ? 16 : 22, half = q % 2 == 0 ? 22 : 16; Vector3 A(float x, float y, float o) => P(c.x, y, c.y) + t * new Vector3(x, 0, -d - o); k.Box(redT, A(0, 10.4f, 0.1f), new Vector3(5.4f, 8.6f, 0.3f), t, Vector2.one * 0.5f, true, true); k.Box(lit, A(0, 10.4f, 0.2f), new Vector3(4.6f, 7.8f, 0.2f), t, Vector2.one * 0.5f); for (int i = -2; i <= 2; i++) k.Box(redT, A(i * 0.92f, 10.4f, 0.32f), new Vector3(0.11f, 7.8f, 0.06f), t, Vector2.one * 0.5f); for (int i = 0; i < 7; i++) k.Box(redT, A(0, 7 + i * 1.12f, 0.32f), new Vector3(4.6f, 0.1f, 0.06f), t, Vector2.one * 0.5f); for (int i = -4; i <= 4; i++) if (Mathf.Abs(i) > 1) { k.Box(redT, A(i * half / 5, 3, 0.1f), new Vector3(1.6f, 2.2f, 0.24f), t, Vector2.one * 0.5f, true, true); k.Box(lit, A(i * half / 5, 3, 0.16f), new Vector3(1.2f, 1.8f, 0.2f), t, Vector2.one * 0.5f); k.Box(redT, A(i * half / 5, 3, 0.28f), new Vector3(0.09f, 1.8f, 0.05f), t, Vector2.one * 0.5f); k.Box(redT, A(i * half / 5, 3.2f, 0.28f), new Vector3(1.2f, 0.08f, 0.05f), t, Vector2.one * 0.5f); } foreach (int e in new[] { -1, 1 }) PocketPet.Town.EuroStatue(k, gild, A(e * half * 0.62f, 5.2f + 17 * 0.38f - 0.1f, 0.9f), 2.1f, q * 90 + 180, q + e + 1); }
            for (int e = -1; e <= 1; e += 2) k.Tube(wood, P(c.x + e * 3, 0, r.yMin - 3.6f), P(c.x + e * 3, 3.9f, r.yMin - 3.6f), 0.22f, 8); k.Gable(shingle, falu, P(c.x, 3.9f, r.yMin - 1.6f), 5, 7, 3.2f, 90, 0.5f, 0.5f); k.Gable(snowTop, null, P(c.x, 4.1f, r.yMin - 1.6f), 4.4f, 5.4f, 2.6f, 90, 0.2f, 0.5f); for (int s = 0; s < 3; s++) k.Block(rock, P(c.x, 0, r.yMin - 2.4f - s * 0.4f), new Vector3(6, 0.36f - s * 0.12f, 4.6f)); foreach (int e in new[] { -1, 1 }) { k.Box(wood, P(c.x + e * 0.75f, 1.9f, r.yMin - 0.1f), new Vector3(1.4f, 3.1f, 0.14f)); for (int i = 0; i < 4; i++) k.Box(dark, P(c.x + e * 0.75f, 0.8f + i * 0.75f, r.yMin - 0.19f), new Vector3(1.3f, 0.07f, 0.04f)); }
            ChurchDoor = P(c.x, r.yMin - 1.4f);
            // The bell tower: open timber legs, a boarded chamber, a shingled spire.
            var b = new Vector2(c.x + 36, c.y - 10); Vector3 T(float x, float y, float z) => P(b.x + x, y, b.y + z);
            k.Block(rock, T(0, -0.2f, 0), new Vector3(8.4f, 0.8f, 8.4f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Tube(redT, T(e * 3.7f, 0.5f, f * 3.7f), T(e * 1.9f, 11, f * 1.9f), 0.3f, 8, true, 0.24f); foreach (var (y0, y1) in new[] { (1.5f, 6f), (6f, 10.4f) }) { float w0 = Mathf.Lerp(3.7f, 1.9f, y0 / 11), w1 = Mathf.Lerp(3.7f, 1.9f, y1 / 11); k.Tube(redT, T(e * w0, y0, f * w0), T(-e * w1, y1, f * w1), 0.12f, 6); k.Tube(redT, T(e * w0, y0, f * w0), T(e * w1, y1, -f * w1), 0.12f, 6); } }
            k.Block(falu, T(0, 5.6f, 0), new Vector3(1.6f, 6, 1.6f)); k.Block(falu, T(0, 11, 0), new Vector3(6.4f, 1.4f, 6.4f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Block(redT, T(e * 3, 12.4f, f * 3), new Vector3(0.36f, 3, 0.36f)); k.Cyl(gild, T(0, 12.7f, 0), 1.25f, 1.6f, 16, true, 0.5f, 0.55f); k.Box(falu, T(0, 15.5f, 0), new Vector3(6.8f, 0.4f, 6.8f)); k.Cyl(shingle, T(0, 15.6f, 0), 5.6f, 2.4f, 4, false, 0.5f, 3); k.Cyl(shingle, T(0, 18, 0), 3, 9, 4, true, 0.5f, 0.08f); k.Cyl(snowTop, T(0, 16, 0), 5.1f, 1.8f, 4, false, 0.5f, 3); k.Tube(gild, T(0, 26.6f, 0), T(0, 29, 0), 0.08f, 6); k.Dome(gild, T(0, 27.2f, 0), 0.3f, 0.4f, 8, 3);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax); Solid(b.x - 4, b.y - 4, b.x + 4, b.y + 4);
            for (int i = 0; i < 26; i++) { float x = i < 13 ? r.xMin + i * 3.6f : r.xMin + (i - 13) * 3.6f, z = i < 13 ? r.yMin - 0.5f : r.yMax + 0.5f; if (Mathf.Abs(x - c.x) < 5 && i < 13) continue; k.Dome(snow, P(x, -0.1f, z), 1.6f + i % 3 * 0.4f, 0.8f + i % 4 * 0.16f, 9, 3); }
            for (int i = 0; i < 8; i++) { PocketPet.Town.EuroTree(L, P(572 + i * 10, 98 + i % 2 * 6), PocketPet.Town.EuroPlant.SnowSpruce, 8 + i % 3 * 2); if (i % 2 == 0) { Lamp(k, P(c.x - 6, r.yMin - 8 - i * 3)); Lamp(k, P(c.x + 6, r.yMin - 8 - i * 3)); } }
            Jet.Letters(L.Root, P(c.x, 4.6f, r.yMin - 5.7f), 180, "KIRUVIKS KYRKA", "#D9B24A", 4.4f, 0.4f);
        }

        static void StationAndTrain()
        {
            // The station: a long yellow wooden building with a clock tower, on the platform.
            var s = new Vector2(600, -318); var up = Vector3.up;
            Station = P(600, -322);
            var k = K(s.x, s.y); var wall = EuroTex.Siding("#E8C468"); var lit = Shapes.Glow(Shapes.Hex("#FFD48A")); var stoneM = Surf.Get("ashlar", "#8E8A84") ?? rock; var green = Shapes.Mat(Shapes.Hex("#2F4F3E"), 0.3f);
            var r = Rect.MinMaxRect(s.x - 26, -312, s.x + 26, -298); float mz = (r.yMin + r.yMax) / 2;
            k.Block(wall, P(s.x, -0.3f, mz), new Vector3(52, 7.3f, 14), 0, 0.5f); k.Block(stoneM, P(s.x, -0.3f, mz), new Vector3(52.4f, 1.1f, 14.4f), 0, 0.5f); foreach (float y in new[] { 3.9f, 6.8f }) k.Box(white, P(s.x, y, mz), new Vector3(52.16f, 0.24f, 14.16f), 0, 0.5f, true, true);
            k.Hip(snowTop, P(s.x, 7, mz), r.width, r.height, 4.4f, 0, 0.9f, 0.5f); k.Box(white, P(s.x, 6.95f, mz), new Vector3(53.7f, 0.16f, 15.7f), 0, 0.5f, false, true);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 17; i++)
                {
                    // Windows with crosses and little hoods, doors in threes in the middle, pilasters between.
                    float x = r.xMin + 2 + i * 3, z = e < 0 ? r.yMin : r.yMax; bool door = i >= 7 && i <= 9; k.Box(white, P(x, door ? 1.7f : 2.2f, z + e * 0.05f), new Vector3(1.7f, door ? 3 : 2.3f, 0.14f)); k.Box(door ? green : lit, P(x, door ? 1.6f : 2.2f, z + e * 0.1f), new Vector3(1.4f, door ? 2.7f : 2, 0.12f)); if (door) k.Box(lit, P(x, 2.2f, z + e * 0.13f), new Vector3(1.0f, 1.2f, 0.12f)); foreach (float q in new[] { 0f }) k.Box(white, P(x + q, 2.2f, z + e * 0.18f), new Vector3(0.09f, door ? 1.2f : 2, 0.06f)); k.Box(white, P(x, 2.5f, z + e * 0.18f), new Vector3(1.3f, 0.09f, 0.06f)); k.Box(white, P(x, 3.45f, z + e * 0.16f), new Vector3(2.1f, 0.13f, 0.34f), 0, 0.5f, true, true);
                    k.Box(white, P(x, 5.3f, z + e * 0.05f), new Vector3(1.5f, 1.8f, 0.14f)); k.Box(i % 3 == 0 ? Shapes.Mat(Shapes.Hex("#33444F"), 0.9f) : lit, P(x, 5.3f, z + e * 0.1f), new Vector3(1.2f, 1.5f, 0.12f)); k.Box(white, P(x, 5.3f, z + e * 0.18f), new Vector3(0.08f, 1.5f, 0.06f)); k.Box(white, P(x, 5.5f, z + e * 0.18f), new Vector3(1.2f, 0.08f, 0.06f)); if (i < 16) k.Box(white, P(x + 1.5f, 3.6f, z + e * 0.04f), new Vector3(0.16f, 6.4f, 0.1f));
                }
            // The clock tower over the middle.
            k.Block(wall, P(s.x, 7, r.yMin + 4), new Vector3(6, 7.5f, 6), 0, 0.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Block(white, P(s.x + e * 2.95f, 7, r.yMin + 4 + f * 2.95f), new Vector3(0.24f, 7.5f, 0.24f)); k.Box(white, P(s.x, 14.5f, r.yMin + 4), new Vector3(7, 0.3f, 7), 0, 0.5f, true, true); k.Cyl(snowTop, P(s.x, 14.7f, r.yMin + 4), 5, 5.4f, 4, true, 0.5f, 0.06f); k.Tube(dark, P(s.x, 19.8f, r.yMin + 4), P(s.x, 22, r.yMin + 4), 0.05f, 5); for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); Vector3 A(float x, float y, float o) => P(s.x, y, r.yMin + 4) + t * new Vector3(x, 0, -3 - o); k.Tube(dark, A(0, 12.3f, 0), A(0, 12.3f, 0.12f), 1.3f, 22); k.Tube(Shapes.Glow(Shapes.Hex("#FFF4DC")), A(0, 12.3f, 0), A(0, 12.3f, 0.15f), 1.14f, 22); for (int i = 0; i < 12; i++) { float g = i * Mathf.PI / 6; k.Box(dark, A(Mathf.Sin(g) * 0.96f, 12.3f + Mathf.Cos(g) * 0.96f, 0.17f), new Vector3(0.07f, 0.2f, 0.03f), t * Quaternion.Euler(0, 0, -g * Mathf.Rad2Deg), Vector2.one * 0.5f); } k.Box(dark, A(0, 12.65f, 0.18f), new Vector3(0.08f, 0.8f, 0.03f), t, Vector2.one * 0.5f); k.Box(dark, A(0.24f, 12.3f, 0.18f), new Vector3(0.55f, 0.09f, 0.03f), t, Vector2.one * 0.5f); }
            foreach (float x in new[] { -17f, 17f }) { k.Block(EuroTex.Brick("#7A3A2C"), P(s.x + x, 8, mz), new Vector3(1, 5, 1), 0, 0.5f); k.Box(snowTop, P(s.x + x, 13.1f, mz), new Vector3(1.1f, 0.2f, 1.1f)); }
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            // The platform along the tracks, its edge in white, a canopy on iron columns with brackets.
            k.Box(Surf.Get("slabs", "#A9A49A") ?? rock, P(s.x, 0.4f, -336), new Vector3(160, 0.8f, 8), 0, 0.5f); k.Box(white, P(s.x, 0.81f, -339.4f), new Vector3(160, 0.02f, 0.3f), 0, 0.5f, true); k.Box(green, P(s.x, 4.75f, -335), new Vector3(80, 0.2f, 6.4f), 0, 0.5f, true, true); k.Box(green, P(s.x, 4.55f, -338.2f), new Vector3(80, 0.5f, 0.08f)); k.Box(green, P(s.x, 4.55f, -331.8f), new Vector3(80, 0.5f, 0.08f)); k.Box(snowTop, P(s.x, 5.0f, -335), new Vector3(80, 0.34f, 6.2f), 0, 0.5f); for (int i = 0; i < 100; i++) foreach (float z in new[] { -338.2f, -331.8f }) k.Tri(green, P(s.x - 40 + i * 0.8f, 4.3f, z - 0.04f), P(s.x - 39.6f + i * 0.8f, 4.3f, z - 0.04f), P(s.x - 39.8f + i * 0.8f, 4.08f, z - 0.04f), Vector2.zero, Vector2.right, Vector2.one);
            for (float x = s.x - 38; x <= s.x + 38.1f; x += 9.5f) { var p = P(x, 0.8f, -335); k.Cyl(green, p, 0.24f, 0.5f, 8); k.Cyl(green, p + up * 0.5f, 0.12f, 3.4f, 8, false); foreach (int e in new[] { -1, 1 }) { k.Tube(green, p + up * 2.7f, p + new Vector3(0, 3.8f, e * 1.6f), 0.06f, 5); k.Tube(green, p + up * 2.7f, p + new Vector3(e * 1.6f, 3.8f, 0), 0.06f, 5); } k.Box(lit, p + new Vector3(0, 3.5f, 0.9f), new Vector3(0.24f, 0.3f, 0.24f)); if ((int)((x - s.x + 38) / 9.5f) % 2 == 0) PocketPet.Town.EuroBenchAt(L, p + new Vector3(3, 0, 1), 180, true); }
            Jet.Letters(L.Root, P(s.x, 4.5f, -331.7f), 0, "KIRUVIK", "#F2F0EA", 5, 0.4f); Jet.Letters(L.Root, P(s.x, 8.8f, r.yMin + 0.9f), 180, "KIRUVIK", "#1E3A5F", 5, 0.9f);
            // The night train: a red electric locomotive and six blue sleeper coaches, snow on their roofs.
            float x0 = s.x - 110;
            for (int c = 0; c < 7; c++)
            {
                float cx = x0 + c * 27; var kk = K(cx, TrackZ);
                PocketPet.Town.EuroCoach(kk, P(cx, 0.45f, TrackZ), 26.3f, c == 6 ? "#B8342B" : "#24406E", c == 6 ? "#F2F0EA" : "#E0B330", c == 0 ? -1 : c == 6 ? 1 : 0);
                kk.Box(snowTop, P(cx, 4.55f, TrackZ), new Vector3(24, 0.16f, 1.7f), 0, 0.5f);
            }
            L.Solid(L.R(x0 - 13, TrackZ - 1.6f, x0 + 6 * 27 + 13, TrackZ + 1.6f));
        }

        static void IceHotelBuild()
        {
            // Ishotellet: long vaulted halls of snow and ice on the lake shore, a glowing blue entrance.
            var c = new Vector2(-200, -330); var up = Vector3.up; var clear = Shapes.Mat(Shapes.Hex("#BFE0F0"), 0.95f); var block = Shapes.Mat(Shapes.Hex("#DCEBF4"), 0.75f);
            IceHotel = P(c.x, -306);
            var k = K(c.x, c.y);
            for (int hall = 0; hall < 5; hall++)
            {
                float x = c.x - 40 + hall * 20; bool mid = hall == 2; float w = mid ? 7 : 5.6f, h = mid ? 7.4f : 5.4f, front = mid ? -310 : -312;
                Vector3 A(float a, float g, float z) => P(x + Mathf.Cos(a) * w * g, Mathf.Sin(a) * h * g, z); const int n = 14, len = 8;
                // The vault, pressed in rings by the steel forms, with a ridge at every joint.
                for (int s = 0; s < n; s++)
                {
                    float a = s * Mathf.PI / n, b = (s + 1) * Mathf.PI / n; for (int j = 0; j < len; j++) { float z0 = Mathf.Lerp(-360, front, j / (float)len), z1 = Mathf.Lerp(-360, front, (j + 1) / (float)len); k.Quad(snow, A(b, 1, z0), A(b, 1, z1), A(a, 1, z1), A(a, 1, z0), new Vector2(b * w / 2, z0 / 2), new Vector2(b * w / 2, z1 / 2), new Vector2(a * w / 2, z1 / 2), new Vector2(a * w / 2, z0 / 2)); k.Tube(snowTop, A(a, 1.005f, z1 - 0.2f), A(b, 1.005f, z1 - 0.2f), 0.17f, 5, false); }
                    k.Quad(block, A(a, 0.72f, front), A(b, 0.72f, front), A(b, 1.04f, front), A(a, 1.04f, front), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(block, A(a, 1.04f, front), A(b, 1.04f, front), A(b, 0.72f, front), A(a, 0.72f, front), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(clear, A(a, 1.04f, front), A(b, 1.04f, front), 0.24f, 6, false); k.Tri(iceBlue, A(b, 0.72f, front + 0.5f - 0.7f), A(a, 0.72f, front - 0.2f), P(x, 0, front - 0.2f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(iceBlue, A(a, 0.72f, front - 0.2f), A(b, 0.72f, front - 0.2f), P(x, 0, front - 0.2f), Vector2.zero, Vector2.up, Vector2.right);
                }
                // Ice blocks across the opening, clear as glass, with a door in the middle.
                for (int row = 0; row < 6; row++) for (int i = -4; i <= 4; i++) { float bx = (i + row % 2 * 0.5f) * 0.95f, by = 0.32f + row * 0.62f; if (Mathf.Abs(bx) < 0.95f && row < 4 || new Vector2(bx / w, by / h).magnitude > 0.66f) continue; k.Box((i + row) % 3 == 0 ? clear : ice, P(x + bx, by, front + 0.06f), new Vector3(0.9f, 0.57f, 0.5f), 0, 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) { k.Box(clear, P(x + e * 0.42f, 1.25f, front + 0.05f), new Vector3(0.78f, 2.3f, 0.12f)); k.Tube(wood, P(x + e * 0.12f, 0.9f, front + 0.16f), P(x + e * 0.16f, 1.6f, front + 0.2f), 0.03f, 5); k.Tube(wood, P(x + e * 0.16f, 1.6f, front + 0.2f), P(x + e * 0.34f, 1.95f, front + 0.22f), 0.024f, 4); }
                for (int i = 0; i < 9; i++) foreach (int e in new[] { -1, 1 }) k.Dome(snow, P(x + e * (w + 0.2f), -0.2f, -358 + i * 5.6f), 1.8f, 1.2f + i % 3 * 0.3f, 9, 3);
                Solid(x - w, -360, x + w, front);
            }
            // Pillars of ice down the way in, lit from below; a throne, a bear, a swan and a crystal.
            for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) { var p = P(c.x + e * 3.4f, 0, -307 + i * 3.4f); k.Block(snow, p, new Vector3(1.1f, 0.4f, 1.1f)); k.Block(iceBlue, p + up * 0.4f, new Vector3(0.62f, 0.1f, 0.62f)); k.Cyl(clear, p + up * 0.5f, 0.32f, 2.2f, 6, true, 0.5f, 0.24f); k.Dome(clear, p + up * 2.7f, 0.34f, 0.6f, 6, 3); Solid(c.x + e * 3.4f - 0.5f, -307.5f + i * 3.4f, c.x + e * 3.4f + 0.5f, -306.5f + i * 3.4f); }
            Vector3 Q(float x, float y, float z) => P(c.x + x, y, -300 + z); foreach (float x in new[] { -30f, -12f, 12f, 30f }) { k.Block(snow, Q(x, 0, 0), new Vector3(3, 0.6f, 3), 0, 0.5f); k.Block(block, Q(x, 0.6f, 0), new Vector3(2, 0.5f, 2)); Solid(c.x + x - 1.5f, -301.5f, c.x + x + 1.5f, -298.5f); }
            k.Block(clear, Q(-30, 1.1f, 0), new Vector3(1.2f, 0.55f, 1)); k.Box(clear, Q(-30, 2.3f, -0.45f), new Vector3(1.3f, 2.6f, 0.2f)); for (int i = 0; i < 5; i++) k.Cyl(clear, Q(-30.6f + i * 0.3f, 3.5f, -0.45f), 0.12f, 0.5f + (2 - Mathf.Abs(i - 2)) * 0.25f, 5, true, 0.5f, 0.01f); foreach (int e in new[] { -1, 1 }) k.Box(clear, Q(-30 + e * 0.62f, 1.85f, 0), new Vector3(0.16f, 0.14f, 0.95f));
            k.Tube(ice, Q(-12, 1.2f, 0), Q(-12, 2.5f, 0.1f), 0.62f, 12, true, 0.42f); k.Dome(ice, Q(-12, 2.7f, 0.15f), 0.42f, 0.42f, 11, 4); k.Dome(ice, Q(-12, 2.7f, 0.15f), 0.42f, -0.35f, 11, 3); k.Tube(ice, Q(-12, 2.72f, 0.4f), Q(-12, 2.64f, 0.75f), 0.2f, 8, true, 0.12f); foreach (int e in new[] { -1, 1 }) { k.Dome(ice, Q(-12 + e * 0.3f, 3.0f, 0.1f), 0.13f, 0.16f, 7, 2); k.Tube(ice, Q(-12 + e * 0.45f, 2.2f, 0.2f), Q(-12 + e * 0.6f, 1.5f, 0.6f), 0.18f, 8, true, 0.12f); k.Tube(ice, Q(-12 + e * 0.36f, 1.3f, 0.2f), Q(-12 + e * 0.5f, 1.2f, 0.85f), 0.22f, 8, true, 0.16f); }
            k.Tube(clear, Q(12, 1.5f, -0.5f), Q(12, 1.6f, 0.5f), 0.5f, 12, true, 0.34f); var neck = new[] { new Vector3(12, 1.7f, 0.5f), new Vector3(12, 2.2f, 0.85f), new Vector3(12, 2.8f, 0.75f), new Vector3(12, 3.2f, 0.85f), new Vector3(12, 3.15f, 1.2f) }; for (int i = 0; i < 4; i++) k.Tube(clear, Q(neck[i].x, neck[i].y, neck[i].z), Q(neck[i + 1].x, neck[i + 1].y, neck[i + 1].z), 0.2f - i * 0.03f, 8, true, 0.17f - i * 0.03f); foreach (int e in new[] { -1, 1 }) for (int f = 0; f < 5; f++) k.Tube(clear, Q(12 + e * 0.4f, 1.6f, 0.3f - f * 0.1f), Q(12 + e * (0.65f + f * 0.05f), 2.6f - f * 0.22f, -0.4f - f * 0.2f), 0.13f, 6, true, 0.03f);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = i * 0.07f; var b = Q(30 + Mathf.Cos(a) * d, 1.1f, Mathf.Sin(a) * d); k.Tube(i % 2 == 0 ? clear : ice, b, b + new Vector3(Mathf.Cos(a) * i * 0.12f, 2.9f - i * 0.22f, Mathf.Sin(a) * i * 0.12f), 0.24f, 6, true, 0.05f); }
            Jet.Letters(L.Root, P(c.x, 8.2f, -311.4f), 180, "ISHOTELLET", "#4FA8DC", 12, 1.2f);
            for (int i = 0; i < 10; i++) PocketPet.Town.EuroTree(L, P(c.x - 62 + i * 14, -368 - i % 3 * 5), PocketPet.Town.EuroPlant.SnowSpruce, 8 + i % 4 * 1.5f); foreach (float x in new[] { -52f, -20f, 20f, 52f }) Lamp(k, P(c.x + x, -296));
        }

        static void KennelAndSnowmobiles()
        {
            Kennel = P(1100, -160);
            var k = K(1100, -160); var up = Vector3.up;
            // Dog houses in two rows with huskies out front on straw, a sled ready to go.
            var straw = Shapes.Mat(Shapes.Hex("#D9BC72"), 0.05f);
            for (int i = 0; i < 10; i++)
            {
                float x = 1080 + (i % 5) * 9, z = -175 + (i / 5) * 20; var at = P(x, z); var skin = EuroTex.Siding(new[] { "#8E2A20", "#5D7FA6", "#D9A441", "#4E6B52" }[i % 4]);
                k.Block(skin, at, new Vector3(1.4f, 1.1f, 1.6f), 0, 0.5f); k.Gable(wood, skin, at + up * 1.1f, 1.6f, 1.4f, 0.6f, 90, 0.18f, 0.5f); k.Gable(snowTop, null, at + up * 1.2f, 1.5f, 1.4f, 0.6f, 90, 0.1f, 0.5f); k.Cyl(dark, at + new Vector3(0, 0, 0.795f), 0.01f, 0.01f, 3); k.Box(dark, at + new Vector3(0, 0.4f, 0.8f), new Vector3(0.62f, 0.72f, 0.04f)); k.Tube(dark, at + new Vector3(0, 0.76f, 0.78f), at + new Vector3(0, 0.76f, 0.825f), 0.31f, 14); foreach (int e in new[] { -1, 1 }) k.Box(white, at + new Vector3(e * 0.7f, 0.55f, 0.8f), new Vector3(0.08f, 1.1f, 0.06f)); k.Dome(straw, at + new Vector3(0, -0.02f, 1.5f), 0.95f, 0.13f, 10, 2);
                Husky(at + new Vector3(0, 0.08f, 1.65f), i * 47 % 80 - 40, i); PocketPet.Town.EuroThing(L, at + new Vector3(1.1f, 0, 1.4f), 0.3f, 0.3f, null, (kk, p) => { kk.Cyl(Shapes.Mat(Shapes.Hex("#B9C0C8"), 0.7f), p, 0.17f, 0.12f, 12, false, 0.5f, 0.2f); kk.Disc(ice, p + up * 0.1f, 0.17f, 12); });
                Solid(x - 0.8f, z - 0.9f, x + 0.8f, z + 0.9f);
            }
            var sled = P(1100, -140); foreach (int e in new[] { -1, 1 }) { k.Tube(wood, sled + new Vector3(e * 0.32f, 0.06f, -1.8f), sled + new Vector3(e * 0.32f, 0.06f, 1.2f), 0.035f, 6); k.Tube(wood, sled + new Vector3(e * 0.32f, 0.06f, 1.2f), sled + new Vector3(e * 0.3f, 0.5f, 1.7f), 0.035f, 6); for (int i = 0; i < 4; i++) k.Tube(wood, sled + new Vector3(e * 0.32f, 0.06f, -0.9f + i * 0.65f), sled + new Vector3(e * 0.28f, 0.42f, -0.9f + i * 0.65f), 0.028f, 5); k.Tube(wood, sled + new Vector3(e * 0.32f, 0.1f, -0.9f), sled + new Vector3(e * 0.26f, 1.15f, -1.3f), 0.03f, 6); k.Tube(wood, sled + new Vector3(e * 0.28f, 0.9f, -1.2f), sled + new Vector3(e * 0.28f, 0.45f, 1.6f), 0.022f, 5); }
            for (int i = 0; i < 6; i++) k.Box(wood, sled + new Vector3(-0.24f + i * 0.096f, 0.44f, 0.3f), new Vector3(0.07f, 0.025f, 2.5f), 0, 0.5f, true, true); k.Tube(dark, sled + new Vector3(-0.27f, 1.15f, -1.3f), sled + new Vector3(0.27f, 1.15f, -1.3f), 0.035f, 6); for (int i = 0; i < 4; i++) k.Dome(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#B9A890" : "#9A8468"), 0.05f), sled + new Vector3(0, 0.44f, -0.5f + i * 0.5f), 0.3f, 0.12f, 8, 2); for (int i = 0; i < 6; i++) Husky(sled + new Vector3(i % 2 == 0 ? -0.5f : 0.5f, 0, 3.4f + i / 2 * 1.9f), 0, i + 3); k.Tube(Shapes.Mat(Shapes.Hex("#C8322E"), 0.2f), sled + new Vector3(0, 0.45f, 1.6f), sled + new Vector3(0, 0.45f, 8), 0.018f, 4);
            foreach (int e in new[] { -1, 1 }) k.Block(wood, P(1100 + e * 4.6f, -186), new Vector3(0.3f, 4, 0.3f)); k.Box(EuroTex.Siding("#E8C468"), P(1100, 3.2f, -185.9f), new Vector3(9.4f, 1.2f, 0.12f), 0, 0.5f, true, true); k.Box(snowTop, P(1100, 3.9f, -185.9f), new Vector3(9.6f, 0.2f, 0.4f)); Jet.Letters(L.Root, P(1100, 3.2f, -186), 180, "HUSKY TOURS", "#1E3A5F", 8, 0.7f);
            for (int i = 0; i < 8; i++) PocketPet.Town.EuroFence(L, P(1072 + i * 7, -148), P(1079 + i * 7, -148), "#8A6A4A", true);
            // Snowmobile hut and a row of snowmobiles.
            SnowmobileHut = P(980, -200);
            House(Rect.MinMaxRect(970, -214, 990, -204), "#5D7FA6", 1, 3);
            for (int i = 0; i < 5; i++)
            {
                string hex = new[] { "#C8322E", "#E0B330", "#1E1E24", "#2D5DA8", "#3E9E5C" }[i]; PocketPet.Town.EuroThing(L, P(966 + i * 4, -198), 1.8f, 1.5f, (kk, p) => Snowmobile(kk, p, hex)); Solid(965.4f + i * 4, -199.5f, 966.6f + i * 4, -196.5f);
            }
        }

        static void Reindeer()
        {
            ReindeerPen = P(1050, 250);
            var pen = Rect.MinMaxRect(980, 200, 1120, 300);
            // Rails and posts round the meadow, a gate, hay in a rack.
            void Rails(Vector3 a, Vector3 b) { var d = b - a; int n = Mathf.RoundToInt(d.magnitude / 10); for (int i = 0; i < n; i++) { var p0 = a + d * (i / (float)n); var p1 = a + d * ((i + 1) / (float)n); var t = Quaternion.LookRotation(d); PocketPet.Town.EuroSwap(L, (p0 + p1) / 2, 5, 1.4f, (k, p) => { foreach (float y in new[] { 0.5f, 1.0f }) k.Box(wood, p + Vector3.up * y, new Vector3(0.08f, 0.12f, 10), t, Vector2.one * 0.5f, true, true); }, (k, p) => { for (int j = 0; j < 4; j++) { var c = p + t * new Vector3(0, 0, -5 + j * 2.5f); k.Cyl(bark, c, 0.085f, 1.3f, 8, true, 0.5f, 0.075f); k.Dome(snow, c + Vector3.up * 1.3f, 0.1f, 0.08f, 7, 2); } for (int j = 0; j < 3; j++) { float y = 0.35f + j * 0.36f; k.Tube(wood, p + t * new Vector3(0.09f, y, -5.1f), p + t * new Vector3(0.09f, y + 0.03f, 5.1f), 0.05f, 6, true, 0.04f); if (j == 2) k.Box(snow, p + t * new Vector3(0.09f, y + 0.07f, 0), new Vector3(0.07f, 0.04f, 10), t, Vector2.one * 0.5f); } }); } }
            Vector3 sw = P(pen.xMin, pen.yMin), se = P(pen.xMax, pen.yMin), ne = P(pen.xMax, pen.yMax), nw = P(pen.xMin, pen.yMax); Rails(sw, se); Rails(se, ne); Rails(ne, nw); Rails(P(pen.xMin, pen.yMax - 6), sw);
            Solid(pen.xMin - 0.2f, pen.yMin - 0.2f, pen.xMax + 0.2f, pen.yMin + 0.2f); Solid(pen.xMin - 0.2f, pen.yMax - 0.2f, pen.xMax + 0.2f, pen.yMax + 0.2f);
            Solid(pen.xMin - 0.2f, pen.yMin, pen.xMin + 0.2f, pen.yMax - 6); Solid(pen.xMax - 0.2f, pen.yMin, pen.xMax + 0.2f, pen.yMax);
            for (int h = 0; h < 3; h++) { var at = P(1010 + h * 38, 256); Solid(1008.5f + h * 38, 255, 1011.5f + h * 38, 257); PocketPet.Town.EuroThing(L, at, 2, 1.8f, (k, p) => { var hay = Shapes.Mat(Shapes.Hex("#C9A95E"), 0.05f); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 7; i++) k.Tube(wood, p + new Vector3(-1.4f + i * 0.47f, 0.5f, 0), p + new Vector3(-1.4f + i * 0.47f, 1.4f, e * 0.5f), 0.03f, 5); k.Tube(wood, p + new Vector3(-1.5f, 1.4f, e * 0.5f), p + new Vector3(1.5f, 1.4f, e * 0.5f), 0.045f, 6); foreach (int f in new[] { -1, 1 }) k.Tube(wood, p + new Vector3(e * 1.45f, 0, f * 0.45f), p + new Vector3(e * 1.45f, 1.4f, f * 0.5f), 0.05f, 6); } for (int i = 0; i < 7; i++) k.Dome(hay, p + new Vector3(-1.2f + i * 0.4f, 1.0f, 0), 0.38f, 0.6f, 8, 3); }); }
            for (int d = 0; d < 16; d++) { float x = R(pen.xMin + 6, pen.xMax - 6), z = R(pen.yMin + 6, pen.yMax - 6); Deer(P(x, z), R(0, 360), d); }
            // A wild herd out on the fells.
            for (int d = 0; d < 18; d++) { float x = R(-600, 200), z = R(250, 420); Deer(G(x, z), R(0, 360), d + 5); }
        }

        static IEnumerator Forest()
        {
            var keep = new List<Rect> { Rect.MinMaxRect(Town.xMin - 6, Town.yMin - 6, Town.xMax + 6, Town.yMax + 6), Rect.MinMaxRect(Lake.xMin - 3, Lake.yMin - 3, Lake.xMax + 3, Lake.yMax + 3), Rect.MinMaxRect(-3000, TrackZ - 9, 3000, TrackZ + 9),
                Rect.MinMaxRect(-285, -385, -95, -270), Rect.MinMaxRect(950, -235, 1135, 310),      // Ishotellet, the kennel and the reindeer
                Rect.MinMaxRect(512, -342, 688, -290) };      // the station, its platform and the way in
            // Bare birches here and there along the roads, black and white against the snow.
            foreach (var w in L.Ways)
                if (w.Kind == PocketPet.Town.WaySnow)
                    for (float s = 20; s < w.Len - 10; s += 23)
                    {
                        var c = w.At(s, out var d); var q = c + new Vector2(d.y, -d.x) * (rnd.NextDouble() < 0.5f ? 1 : -1) * (w.Width / 2 + R(3, 7)); float x = q.x - L.Origin.x, z = q.y - L.Origin.y; bool kept = L.NearWay(q, 2) != null || L.Hit(q);
                        foreach (var r in keep) if (r.Contains(new Vector2(x, z))) kept = true; if (kept) continue;
                        PocketPet.Town.EuroTree(L, G(x, z), PocketPet.Town.EuroPlant.BareBirch, R(5.5f, 8)); Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
                    }
            // Spruces bowed under snow, thinning out toward the tree line.
            for (float x = -2990; x < 2900; x += 1495) yield return PocketPet.Town.EuroForest(L, Rect.MinMaxRect(x, -1480, x + 1495, 1480), Height, (px, pz) => { float h = Height(px, pz); return h > 170 ? 0 : h > 110 ? 0.45f : 0.72f; }, keep, PocketPet.Town.EuroWoods.Snow, 21 + (int)(x / 1000));
        }

        static void People()
        {
            string[] models = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Casual2_Male", "OldClassy_Female", "Casual_Bald" };
            var walks = new List<(Vector3, Vector3)> { (P(260, -300), P(940, -300)), (P(600, -270), P(600, 310)), (P(320, 0), P(940, 0)), (P(-700, -200), P(-400, -500)), (P(-280, -298), P(-120, -298)) };
            foreach (var (pa, pb) in walks)
                for (int c = 0; c < 4; c++)
                {
                    float f = (c + (float)rnd.NextDouble() * 0.6f) / 4;
                    var at = Vector3.Lerp(pa, pb, f);
                    var a = Avatar.Spawn(L.Tile(at), models[RI(0, models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person");
                    a.gameObject.AddComponent<Stroller>().Set(a, pa, pb, f, rnd.NextDouble() < 0.5, R(1.0f, 1.3f));
                }
        }

        static void House(Rect r, string wallHex, int front, int seed) => PocketPet.Town.EuroCottage(L, r, 0, front, wallHex, 1 + (seed % 3 == 0 ? 0 : 1), seed % 5 == 4 ? 2 : 1, seed, true);

        static void Snowmobile(Kit k, Vector3 at, string hex)
        {
            var body = Shapes.Mat(Shapes.Hex(hex), 0.6f); var seat = Shapes.Mat(Shapes.Hex("#1C1E21"), 0.3f); Vector3 A(float x, float y, float z) => at + new Vector3(x, y, z);
            // The track on its wheels, a stepped seat, the cowl with its lights and screen, bars, two skis on arms.
            k.Box(dark, A(0, 0.26f, -0.55f), new Vector3(0.44f, 0.3f, 1.9f), 0, 0.5f, true, true); foreach (float z in new[] { -1.5f, 0.4f }) k.Tube(dark, A(-0.22f, 0.26f, z), A(0.22f, 0.26f, z), 0.15f, 12); for (int i = 0; i < 9; i++) k.Box(seat, A(0, 0.1f, -1.4f + i * 0.21f), new Vector3(0.46f, 0.05f, 0.05f)); k.Box(body, A(0, 0.5f, -0.5f), new Vector3(0.7f, 0.16f, 1.9f), 0, 0.5f, true, true);
            k.Box(seat, A(0, 0.76f, -0.75f), new Vector3(0.42f, 0.34f, 1.3f), Quaternion.Euler(-4, 0, 0), Vector2.one * 0.5f, true, true); k.Box(seat, A(0, 1.0f, -1.35f), new Vector3(0.36f, 0.3f, 0.12f)); k.Tube(body, A(0, 0.6f, 0), A(0, 0.55f, 1.0f), 0.42f, 10, true, 0.22f); k.Tube(body, A(0, 0.82f, 0.05f), A(0, 0.66f, 0.85f), 0.28f, 10, true, 0.14f); foreach (int e in new[] { -1, 1 }) { k.Dome(Shapes.Glow(Shapes.Hex("#FFF3D0")), A(e * 0.14f, 0.72f, 0.84f), 0.07f, 0.06f, 8, 2); k.Tube(dark, A(e * 0.12f, 1.08f, 0.05f), A(e * 0.42f, 1.14f, -0.08f), 0.024f, 6); k.Tube(seat, A(e * 0.3f, 1.115f, -0.03f), A(e * 0.45f, 1.145f, -0.09f), 0.035f, 6); k.Box(dark, A(e * 0.48f, 0.07f, 0.85f), new Vector3(0.14f, 0.03f, 1.15f)); k.Tube(dark, A(e * 0.48f, 0.07f, 1.4f), A(e * 0.48f, 0.3f, 1.62f), 0.05f, 5); k.Tube(dark, A(e * 0.48f, 0.08f, 0.8f), A(e * 0.48f, 0.42f, 0.7f), 0.03f, 6); foreach (float z in new[] { 0.55f, 0.8f }) k.Tube(dark, A(e * 0.48f, 0.36f, 0.72f), A(e * 0.2f, 0.46f, z), 0.022f, 5); k.Box(dark, A(e * 0.42f, 0.42f, -0.45f), new Vector3(0.16f, 0.04f, 1.3f), 0, 0.5f, true, true); }
            k.Quad(glass, A(-0.24f, 0.98f, 0.3f), A(-0.18f, 1.36f, 0.02f), A(0.18f, 1.36f, 0.02f), A(0.24f, 0.98f, 0.3f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, A(0.24f, 0.98f, 0.3f), A(0.18f, 1.36f, 0.02f), A(-0.18f, 1.36f, 0.02f), A(-0.24f, 0.98f, 0.3f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(dark, A(-0.2f, 0.95f, -1.6f), A(0.2f, 0.95f, -1.6f), 0.025f, 5); k.Box(Shapes.Glow(Shapes.Hex("#D9322E")), A(0, 0.72f, -1.52f), new Vector3(0.3f, 0.07f, 0.04f));
        }

        /// A husky: gray or red over cream, pricked ears, curled tail; every third one lies down.
        static void Husky(Vector3 at, float yaw, int s)
        {
            var back = Shapes.Mat(Shapes.Hex(new[] { "#5E6166", "#33363B", "#8A5F42", "#8C8C8E" }[s % 4]), 0.1f); var pale = Shapes.Mat(Shapes.Hex("#EFECE6"), 0.1f); bool lie = s % 3 == 0;
            PocketPet.Town.EuroSwap(L, at, 0.8f, 0.9f, null, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); float drop = lie ? -0.26f : 0; Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y + drop, z);
                k.Tube(back, A(0, 0.47f, -0.34f), A(0, 0.49f, 0.02f), 0.145f, 10, true, 0.16f); k.Tube(back, A(0, 0.49f, 0.02f), A(0, 0.5f, 0.3f), 0.16f, 10, true, 0.15f); k.Tube(pale, A(0, 0.42f, -0.25f), A(0, 0.42f, 0.33f), 0.125f, 9, true, 0.135f); k.Tube(back, A(0, 0.55f, 0.26f), A(0, 0.74f, 0.42f), 0.135f, 9, true, 0.105f); k.Tube(pale, A(0, 0.48f, 0.34f), A(0, 0.66f, 0.47f), 0.105f, 8, true, 0.085f);
                k.Dome(back, A(0, 0.78f, 0.46f), 0.12f, 0.1f, 10, 3); k.Dome(pale, A(0, 0.78f, 0.47f), 0.118f, -0.09f, 10, 3); k.Tube(pale, A(0, 0.755f, 0.52f), A(0, 0.73f, 0.67f), 0.068f, 8, true, 0.042f); k.Dome(dark, A(0, 0.735f, 0.675f), 0.024f, 0.022f, 6, 2);
                foreach (int e in new[] { -1, 1 })
                {
                    k.Tube(back, A(e * 0.065f, 0.84f, 0.43f), A(e * 0.08f, 0.99f, 0.43f), 0.05f, 5, true, 0.006f); k.Dome(Shapes.Mat(Shapes.Hex("#7FC4E8"), 0.9f), A(e * 0.052f, 0.79f, 0.57f), 0.015f, 0.014f, 6, 2); k.Dome(pale, A(e * 0.05f, 0.82f, 0.55f), 0.026f, 0.014f, 6, 2);
                    foreach (float z in new[] { 0.25f, -0.3f }) { if (lie) { k.Tube(pale, A(e * 0.12f, 0.33f, z), A(e * 0.13f, 0.3f, z + 0.32f), 0.045f, 7, true, 0.036f); continue; } var knee = A(e * 0.1f, 0.24f, z + (z > 0 ? 0.01f : -0.05f)); k.Tube(back, A(e * 0.1f, 0.46f, z), knee, 0.068f, 7, true, 0.042f); k.Tube(pale, knee, A(e * 0.1f, 0.04f, z), 0.04f, 7, true, 0.032f); k.Dome(pale, A(e * 0.1f, 0, z + 0.025f), 0.048f, 0.05f, 7, 2); }
                }
                for (int i = 0; i < 6; i++) { float a = i * 0.62f, b = a + 0.62f; Vector3 C(float g) => A(0, 0.62f + Mathf.Sin(g - 0.9f) * 0.13f, -0.4f - Mathf.Cos(g - 0.9f) * 0.11f + 0.06f); k.Tube(i < 4 ? back : pale, C(a), C(b), 0.05f, 7, true, 0.05f); } k.Tube(Shapes.Mat(Shapes.Hex("#C8322E"), 0.3f), A(0, 0.6f, 0.3f), A(0, 0.625f, 0.325f), 0.142f, 10);
            });
        }

        /// A reindeer in its winter coat: brown back, pale neck and mane, wide antlers; some graze.
        static void Deer(Vector3 at, float yaw, int s)
        {
            var fur = Shapes.Mat(Shapes.Hex(new[] { "#6B5A4C", "#7A6858", "#5A4A3E", "#C9BFB2" }[s % 4]), 0.1f); var pale = Shapes.Mat(Shapes.Hex("#DDD5C9"), 0.1f); var antler = Shapes.Mat(Shapes.Hex("#B9A890"), 0.2f); var legs = Shapes.Mat(Shapes.Hex("#4A3D33"), 0.1f); bool graze = s % 3 == 0;
            void Body(Kit k, Vector3 p, int n, bool fine)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z);
                k.Tube(fur, A(0, 1.0f, -0.62f), A(0, 1.02f, 0), 0.29f, n, true, 0.33f); k.Tube(fur, A(0, 1.02f, 0), A(0, 1.06f, 0.55f), 0.33f, n, true, 0.28f); k.Dome(pale, A(0, 1.02f, -0.84f), 0.12f, 0.2f, 6, 2);
                var nk = graze ? A(0, 0.72f, 1.05f) : A(0, 1.52f, 0.92f); var hd = graze ? A(0, 0.3f, 1.3f) : A(0, 1.5f, 1.3f); k.Tube(pale, A(0, 1.08f, 0.45f), nk, 0.25f, n, true, 0.16f); if (fine) k.Tube(pale, Vector3.Lerp(A(0, 1.08f, 0.45f), nk, 0.3f) - Vector3.up * 0.14f, nk - Vector3.up * 0.16f, 0.13f, 7, true, 0.09f); k.Tube(fur, nk + (hd - nk).normalized * -0.08f, hd, 0.15f, n, true, 0.085f); k.Dome(legs, hd, 0.075f, 0.05f, 7, 2);
                foreach (int e in new[] { -1, 1 })
                {
                    foreach (float z in new[] { 0.45f, -0.55f }) { var hip = A(e * 0.17f, 0.95f, z); var knee = A(e * 0.16f, 0.5f, z + (z > 0 ? 0.03f : -0.09f)); k.Tube(fur, hip, knee, 0.12f, n / 2 + 2, true, 0.06f); k.Tube(legs, knee, A(e * 0.16f, 0.06f, z), 0.05f, n / 2 + 2, true, 0.04f); if (fine) k.Cyl(dark, A(e * 0.16f, 0, z + 0.02f), 0.065f, 0.08f, 7, true, 0.5f, 0.05f); }
                    var up = graze ? q * new Vector3(0, 0.62f, 0.78f) : Vector3.up; var fw = graze ? q * new Vector3(0, -0.78f, 0.62f) : q * Vector3.forward; var rt = q * Vector3.right * e; if (fine) { k.Tube(fur, nk + rt * 0.1f + up * 0.06f, nk + rt * 0.27f + up * 0.12f, 0.05f, 6, true, 0.01f); k.Dome(dark, nk + rt * 0.115f + fw * 0.12f + up * 0.04f, 0.022f, 0.02f, 5, 2); }
                    var a0 = nk + rt * 0.06f + up * 0.12f; var a1 = a0 + rt * 0.28f + up * 0.34f - fw * 0.24f; var a2 = a1 + rt * 0.16f + up * 0.42f + fw * 0.06f; var a3 = a2 - rt * 0.08f + up * 0.26f + fw * 0.26f; k.Tube(antler, a0, a1, 0.032f, 5, false, 0.028f); k.Tube(antler, a1, a2, 0.028f, 5, false, 0.024f); k.Tube(antler, a2, a3, 0.024f, 5, true, 0.01f);
                    if (fine) { k.Tube(antler, a0 + (a1 - a0) * 0.2f, a0 + fw * 0.3f + up * 0.16f - rt * 0.03f, 0.022f, 5, true, 0.01f); for (int i = 0; i < 4; i++) k.Tube(antler, Vector3.Lerp(a1, a2, 0.3f + i * 0.22f), Vector3.Lerp(a1, a2, 0.3f + i * 0.22f) - fw * 0.2f + up * 0.14f + rt * 0.05f, 0.017f, 4, true, 0.006f); for (int i = 0; i < 3; i++) k.Tube(antler, Vector3.Lerp(a2, a3, 0.35f + i * 0.3f), Vector3.Lerp(a2, a3, 0.35f + i * 0.3f) + up * 0.17f, 0.015f, 4, true, 0.005f); }
                }
            }
            PocketPet.Town.EuroSwap(L, at, 1.4f, 2.6f, (k, p) => Body(k, p, 5, false), (k, p) => Body(k, p, 11, true));
        }
    }

    /// The northern lights: tall ribbons of green and violet light over the far north that
    /// sway and shimmer. Only out at night (Life switches them on and fades them).
    public class Aurora : MonoBehaviour
    {
        Material mat;
        readonly List<Transform> bands = new List<Transform>();
        float t;
        public float Strength;   // 0 hidden .. 1 full

        public void Build(Vector3 center)
        {
            transform.position = center;
            var tex = new Texture2D(128, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[128 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 128; x++)
                {
                    float v = y / 63f;
                    float rays = 0.55f + 0.45f * Mathf.Sin(x * 0.29f) * Mathf.Sin(x * 0.071f + 1.3f);
                    float a = Mathf.Clamp01(Mathf.Sin(v * Mathf.PI) * 1.2f) * Mathf.Pow(1 - v, 0.6f) * rays;
                    var c = Color.Lerp(new Color(0.35f, 1f, 0.55f), new Color(0.75f, 0.35f, 1f), Mathf.SmoothStep(0.45f, 1f, v));
                    px[y * 128 + x] = new Color(c.r, c.g, c.b, a);
                }
            tex.SetPixels32(px); tex.Apply();
            mat = new Material(Shapes.Glow(Color.white));
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1); mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0);
            mat.renderQueue = 3100;
            // Five wavy curtains, 1-2 km long, 120-240 m tall, 250-500 m up, north of town.
            var rnd = new System.Random(11);
            for (int b = 0; b < 5; b++)
            {
                var go = new GameObject("Aurora band " + b);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(-300 + b * 160, 240 + b * 40, 500 + b * 180);
                go.transform.localRotation = Quaternion.Euler(0, -15 + b * 9, 0);
                var mesh = new Mesh();
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                int seg = 48; float len = 1400 + b * 200, height = 140 + b * 25;
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg;
                    float x = (s - 0.5f) * len;
                    float zz = Mathf.Sin(s * 6.3f + b) * 120 + Mathf.Sin(s * 17f + b * 2) * 30;
                    verts.Add(new Vector3(x, 0, zz)); verts.Add(new Vector3(x, height, zz + 40));
                    uvs.Add(new Vector2(s * 6, 0)); uvs.Add(new Vector2(s * 6, 1));
                    if (i < seg) { int k = i * 2; tris.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); }
                }
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                bands.Add(go.transform);
            }
            Strength = 0;
            Apply();
        }

        void Apply()
        {
            var c = new Color(1, 1, 1, Strength);
            Shapes.SetColor(mat, c);
            foreach (var b in bands) if (b.gameObject.activeSelf != Strength > 0.01f) b.gameObject.SetActive(Strength > 0.01f);
        }

        void Update()
        {
            if (mat == null) return;
            t += Time.deltaTime;
            var off = new Vector2(t * 0.02f, 0);
            if (mat.HasProperty("_BaseMap")) mat.SetTextureOffset("_BaseMap", off);
            for (int i = 0; i < bands.Count; i++)
            {
                var b = bands[i];
                b.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.13f + i) * 4, -15 + i * 9 + Mathf.Sin(t * 0.07f + i * 2) * 6, 0);
                b.localScale = new Vector3(1, 0.85f + 0.15f * Mathf.Sin(t * 0.21f + i * 1.7f), 1);
            }
            Apply();
        }
    }
}
