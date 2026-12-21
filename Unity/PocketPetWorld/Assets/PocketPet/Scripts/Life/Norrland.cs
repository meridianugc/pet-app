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
            if (!kits.TryGetValue(key, out var k)) { k = new Kit(); kits[key] = k; }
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
            snow = Shapes.Mat(Shapes.Hex("#EEF2F7"), 0.25f); rock = EuroTex.Stone("#7E848C"); ice = Shapes.Mat(Shapes.Hex("#CFE3EE"), 0.85f);
            packed = Shapes.Mat(Shapes.Hex("#C9CFD6"), 0.2f); wood = Shapes.Mat(Shapes.Hex("#8A6A4A"), 0.2f); bark = Shapes.Mat(Shapes.Hex("#4E3F33"), 0.1f);
            spruce = Shapes.Mat(Shapes.Hex("#263F2C"), 0.08f); snowTop = Shapes.Mat(Shapes.Hex("#F4F7FA"), 0.2f); birch = Shapes.Mat(Shapes.Hex("#E8E4DA"), 0.15f);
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
            L.Spots.Add(("Kiruvik church", P(600, 60), 0));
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
                    K(x + 10, z + 10).Quad(m, P(x, h00, z), P(x, h01, z + 20), P(x + 20, h11, z + 20), P(x + 20, h10, z), new Vector2(x, z) * 0.05f, new Vector2(x, z + 20) * 0.05f, new Vector2(x + 20, z + 20) * 0.05f, new Vector2(x + 20, z) * 0.05f);
                }
                if (++n % 10 == 0) yield return null;
            }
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
            yield return Forest();
            Doors.Clear();
            Doors["home5"] = Abroad.FrontDoor(L, K, Height, 410, -216, "Fjällstugan", "#F2F0EA", "#5B3A2A");
            Doors["cafe"] = Abroad.FrontDoor(L, K, Height, 690, -216, "Kaffe & Bulle", "#F6EBD9", "#8E2A20");
            People(); yield return null;

            n = 0;
            foreach (var kv in kits)
            {
                var c = new Vector3((kv.Key.x + 0.5f) * Abroad.TileSize, 0, (kv.Key.y + 0.5f) * Abroad.TileSize);
                kv.Value.Build(L.Tile(c), "Norrland " + kv.Key, true);
                if (++n % 6 == 0) yield return null;
            }
            kits.Clear();
            foreach (var t in L.Tiles.Values) t.gameObject.SetActive(false);

            // The northern lights hang over everything (not part of any tile).
            var sky = new GameObject("Northern lights");
            sky.transform.SetParent(L.Root, false);
            Sky = sky.AddComponent<Aurora>(); Sky.Build(P(200, 0, 0));
        }

        // ---------- The town ----------

        static void Railway()
        {
            for (float x = -2990; x < 2990; x += 40)
            {
                var k = K(x + 20, TrackZ);
                k.Box(Shapes.Mat(Shapes.Hex("#8E8A84"), 0.1f), P(x + 20, 0.15f, TrackZ), new Vector3(40, 0.3f, 4.2f), 0, 0.5f);
                for (float s = 0; s < 40; s += 1.2f) k.Box(wood, P(x + s, 0.32f, TrackZ), new Vector3(0.25f, 0.1f, 2.6f), 0, 0.5f);
                k.Box(rail, P(x + 20, 0.42f, TrackZ - 0.72f), new Vector3(40, 0.12f, 0.08f), 0, 0.5f);
                k.Box(rail, P(x + 20, 0.42f, TrackZ + 0.72f), new Vector3(40, 0.12f, 0.08f), 0, 0.5f);
                if (((int)(x / 40)) % 2 == 0) { k.Cyl(dark, P(x + 20, TrackZ - 3.2f), 0.1f, 6.5f, 5, false); k.Box(dark, P(x + 20, 6.3f, TrackZ - 1.6f), new Vector3(0.08f, 0.08f, 3.4f), 0, 0.5f); }
            }
            L.Solid(L.R(-3000, TrackZ - 2.2f, 520, TrackZ - 1.6f));
            L.Solid(L.R(680, TrackZ - 2.2f, 3000, TrackZ - 1.6f));
        }

        static readonly string[] HouseWalls = { "#8E2A20", "#D9A441", "#E8C468", "#8FA58A", "#E7D7B8", "#5D7FA6", "#B5533C" };

        static void TownStreets()
        {
            // Packed-snow streets on a grid; wooden houses with snowy roofs, lamps and parked cars.
            var xs = new List<float>(); for (float x = Town.xMin; x <= Town.xMax; x += 70) xs.Add(x);
            var zs = new List<float>(); for (float z = Town.yMin; z <= Town.yMax; z += 60) zs.Add(z);
            foreach (var x in xs) { K(x, 0).Ground(packed, L.R(x - 4, Town.yMin, x + 4, Town.yMax), 0.03f, 0.2f); L.Roads.Add(L.R(x - 4, Town.yMin, x + 4, Town.yMax)); }
            foreach (var z in zs) { K(600, z).Ground(packed, L.R(Town.xMin, z - 4, Town.xMax, z + 4), 0.035f, 0.2f); L.Roads.Add(L.R(Town.xMin, z - 4, Town.xMax, z + 4)); }
            K(600, -310).Ground(packed, L.R(Town.xMin, -330, Town.xMax, Town.yMin), 0.03f, 0.2f);
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < zs.Count; j++)
                {
                    float x0 = xs[i] + 6, x1 = xs[i + 1] - 6, z0 = zs[j] + 6, z1 = zs[j + 1] - 6;
                    var cell = Rect.MinMaxRect(x0, z0, x1, z1);
                    if (cell.Overlaps(Rect.MinMaxRect(560, 20, 660, 110))) continue;   // the church
                    for (float hx = x0 + 2; hx < x1 - 9; hx += R(14, 18))
                    {
                        House(Rect.MinMaxRect(hx, z0 + 2, hx + R(9, 12), z0 + R(9, 11)), HouseWalls[RI(0, HouseWalls.Length)]);
                        House(Rect.MinMaxRect(hx, z1 - R(9, 11), hx + R(9, 12), z1 - 2), HouseWalls[RI(0, HouseWalls.Length)]);
                    }
                    for (float lx = x0; lx < x1; lx += 24) Lamp(K(lx, z0 - 4.6f), P(lx, z0 - 4.6f));
                }
        }

        static void House(Rect r, string wallHex)
        {
            var k = K(r.center.x, r.center.y);
            var wall = EuroTex.Siding(wallHex);
            float h = 5.8f;
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4];
                var a = P(p0.x, -0.3f, p0.y); var b = P(p0.x, h, p0.y); var cc = P(p1.x, h, p1.y); var d = P(p1.x, -0.3f, p1.y);
                k.Face(wall, a, b, cc, d, new Vector2(1 / 2f, 1 / 3.2f));
            }
            bool ridgeX = r.width >= r.height;
            k.Gable(snowTop, wall, P(r.center.x, h, r.center.y), ridgeX ? r.width : r.height, ridgeX ? r.height : r.width, Mathf.Min(r.width, r.height) * 0.45f, ridgeX ? 0 : 90, 0.5f, 1f);
            var win = Shapes.Glow(Shapes.Hex("#FFD48A"));
            foreach (var (z, o) in new[] { (r.yMin, -1f), (r.yMax, 1f) })
                for (float x = r.xMin + 2; x < r.xMax - 1.5f; x += 3)
                {
                    k.Box(white, P(x, 1.8f, z + o * 0.04f), new Vector3(1.1f, 1.2f, 0.05f), 0, 0.5f);
                    k.Box(win, P(x, 1.8f, z + o * 0.07f), new Vector3(0.85f, 0.95f, 0.04f), 0, 0.5f);
                    k.Box(white, P(x, 4.4f, z + o * 0.04f), new Vector3(1.0f, 1.0f, 0.05f), 0, 0.5f);
                }
            k.Block(EuroTex.Brick("#7A3A2C"), P(r.center.x, h + 1.5f, r.center.y), new Vector3(0.7f, 2.4f, 0.7f), 0, 0.5f);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
        }

        static void Lamp(Kit k, Vector3 at)
        {
            k.Cyl(dark, at, 0.08f, 4.6f, 6, false);
            k.Box(lamp, at + new Vector3(0, 4.7f, 0), new Vector3(0.36f, 0.4f, 0.36f), 0, 0.5f);
            k.Cyl(snowTop, at + new Vector3(0, 4.9f, 0), 0.3f, 0.18f, 6, true, 0.5f, 0.05f);
        }

        static void Church()
        {
            // The big red wooden church: a huge steep roof almost to the ground, and a bell tower.
            var c = new Vector2(610, 70);
            var k = K(c.x, c.y);
            var r = Rect.MinMaxRect(c.x - 22, c.y - 16, c.x + 22, c.y + 16);
            var cs = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = cs[i]; var p1 = cs[(i + 1) % 4]; var a = P(p0.x, -0.3f, p0.y); var b = P(p0.x, 4, p0.y); var cc = P(p1.x, 4, p1.y); var d = P(p1.x, -0.3f, p1.y); k.Face(falu, a, b, cc, d, new Vector2(1 / 2f, 1 / 3.2f)); }
            k.Gable(Shapes.Mat(Shapes.Hex("#6B2A22"), 0.3f), falu, P(c.x, 4, c.y), r.width, r.height, 24, 0, 1.2f, 1f);
            k.Gable(snowTop, null, P(c.x, 4.35f, c.y), r.width - 4, r.height - 2, 23.2f, 0, 0.2f, 1f);
            k.Box(Shapes.Glow(Shapes.Hex("#FFD48A")), P(c.x, 9, r.yMin - 0.1f), new Vector3(3, 6, 0.1f), 0, 0.5f);
            k.Box(dark, P(c.x, 1.6f, r.yMin - 0.08f), new Vector3(2.6f, 3.2f, 0.1f), 0, 0.5f);
            ChurchDoor = P(c.x, r.yMin - 1.4f);
            var t = new Vector2(c.x + 36, c.y - 10);
            k.Block(falu, P(t.x, -0.3f, t.y), new Vector3(6, 16, 6), 0, 0.5f);
            k.Cyl(Shapes.Mat(Shapes.Hex("#6B2A22"), 0.3f), P(t.x, 15.7f, t.y), 4.6f, 10, 4, true, 0.5f, 0.05f);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax); Solid(t.x - 3, t.y - 3, t.x + 3, t.y + 3);
            Jet.Letters(L.Root, P(c.x, 4.6f, r.yMin - 0.4f), 180, "KIRUVIKS KYRKA", "#F2F0EA", 8, 0.7f);
        }

        static void StationAndTrain()
        {
            // The station: a long yellow wooden building with a clock, on the platform.
            var s = new Vector2(600, -318);
            Station = P(600, -322);
            var k = K(s.x, s.y);
            var r = Rect.MinMaxRect(s.x - 26, -332, s.x + 26, -316);
            r = Rect.MinMaxRect(s.x - 26, -312, s.x + 26, -298);
            var wall = EuroTex.Siding("#E8C468");
            var cs = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = cs[i]; var p1 = cs[(i + 1) % 4]; var a = P(p0.x, -0.3f, p0.y); var b = P(p0.x, 7, p0.y); var cc = P(p1.x, 7, p1.y); var d = P(p1.x, -0.3f, p1.y); k.Face(wall, a, b, cc, d, new Vector2(1 / 2f, 1 / 3.2f)); }
            k.Hip(snowTop, P(s.x, 7, (r.yMin + r.yMax) / 2), r.width, r.height, 4, 0, 0.8f, 1f);
            k.Box(Shapes.Glow(Shapes.Hex("#FFD48A")), P(s.x, 2.4f, r.yMin - 0.06f), new Vector3(16, 2.6f, 0.06f), 0, 0.5f);
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            // The platform along the tracks and its canopy.
            k.Box(Shapes.Mat(Shapes.Hex("#A9A49A"), 0.1f), P(s.x, 0.4f, -336), new Vector3(160, 0.8f, 8), 0, 0.5f);
            k.Box(dark, P(s.x, 4.2f, -335), new Vector3(80, 0.25f, 6), 0, 0.5f);
            k.Box(snowTop, P(s.x, 4.4f, -335), new Vector3(80, 0.2f, 6), 0, 0.5f);
            for (float x = s.x - 38; x <= s.x + 38; x += 12) k.Cyl(dark, P(x, 0.8f, -337), 0.15f, 3.4f, 6, false);
            Jet.Letters(L.Root, P(s.x, 5.6f, r.yMin - 0.2f), 180, "KIRUVIK", "#1E3A5F", 14, 1.4f);
            // The night train: a red electric locomotive and six blue sleeper coaches.
            var loco = Shapes.Mat(Shapes.Hex("#B8342B"), 0.5f); var coach = Shapes.Mat(Shapes.Hex("#24406E"), 0.5f);
            float x0 = s.x - 110;
            for (int c = 0; c < 7; c++)
            {
                float cx = x0 + c * 27;
                var at = P(cx, 0.5f, TrackZ);
                k = K(cx, TrackZ);
                k.Box(c == 6 ? loco : coach, at + Vector3.up * 2.1f, new Vector3(25.5f, 3.6f, 3.0f), 0, 0.5f);
                k.Box(snowTop, at + Vector3.up * 4.05f, new Vector3(25.5f, 0.3f, 2.8f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#FFE3A8")), at + new Vector3(0, 2.7f, 1.52f), new Vector3(22, 0.9f, 0.04f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#FFE3A8")), at + new Vector3(0, 2.7f, -1.52f), new Vector3(22, 0.9f, 0.04f), 0, 0.5f);
                k.Box(dark, at + Vector3.up * 0.2f, new Vector3(22, 0.6f, 2.4f), 0, 0.5f);
            }
            L.Solid(L.R(x0 - 13, TrackZ - 1.6f, x0 + 6 * 27 + 13, TrackZ + 1.6f));
        }

        static void IceHotelBuild()
        {
            // Ishotellet: long vaulted halls of snow and ice on the lake shore, a glowing blue entrance.
            var c = new Vector2(-200, -330);
            IceHotel = P(c.x, -306);
            var k = K(c.x, c.y);
            for (int hall = 0; hall < 5; hall++)
            {
                float x = c.x - 40 + hall * 20;
                k.Box(snow, P(x, 0.0f, -336), new Vector3(11, 0.4f, 48), 0, 0.5f);
                // A half-cylinder vault: rings stacked into a tunnel.
                for (int s = 0; s < 12; s++)
                {
                    float a = s * Mathf.PI / 12, b = (s + 1) * Mathf.PI / 12;
                    var p0 = P(x + Mathf.Cos(a) * 5.5f, Mathf.Sin(a) * 5.5f, -360); var p1 = P(x + Mathf.Cos(b) * 5.5f, Mathf.Sin(b) * 5.5f, -360);
                    var p2 = P(x + Mathf.Cos(b) * 5.5f, Mathf.Sin(b) * 5.5f, -312); var p3 = P(x + Mathf.Cos(a) * 5.5f, Mathf.Sin(a) * 5.5f, -312);
                    k.Quad(snow, p1, p2, p3, p0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
                Solid(x - 5.5f, -360, x + 5.5f, -312);
            }
            // The entrance hall with antler-like ice doors glowing blue.
            k.Box(iceBlue, P(c.x, 2.4f, -311.8f), new Vector3(3.2f, 4.2f, 0.2f), 0, 0.5f);
            k.Box(ice, P(c.x - 2.4f, 2.6f, -311.6f), new Vector3(0.6f, 5.2f, 0.6f), 0, 0.5f);
            k.Box(ice, P(c.x + 2.4f, 2.6f, -311.6f), new Vector3(0.6f, 5.2f, 0.6f), 0, 0.5f);
            // Ice sculptures out front.
            for (int s = 0; s < 4; s++)
            {
                var at = P(c.x - 30 + s * 20, -300);
                k.Block(ice, at, new Vector3(1.4f, 1.0f, 1.4f), 0, 0.5f);
                k.Dome(ice, at + Vector3.up * 1.0f, 0.8f, 2.2f, 8, 3);
            }
            Jet.Letters(L.Root, P(c.x, 6.4f, -311.4f), 180, "ISHOTELLET", "#7FC8F0", 12, 1.2f);
        }

        static void KennelAndSnowmobiles()
        {
            Kennel = P(1100, -160);
            var k = K(1100, -160);
            // Dog houses in two rows with huskies lying out front, a sled ready to go.
            var fur = Shapes.Mat(Shapes.Hex("#8C8C8E"), 0.1f); var furW = Shapes.Mat(Shapes.Hex("#EDEDED"), 0.1f);
            for (int i = 0; i < 10; i++)
            {
                var at = P(1080 + (i % 5) * 9, -175 + (i / 5) * 20);
                k.Block(wood, at, new Vector3(1.4f, 1.1f, 1.6f), 0, 0.5f);
                k.Gable(snowTop, wood, at + Vector3.up * 1.1f, 1.6f, 1.4f, 0.6f, 90, 0.15f, 1f);
                var dog = at + new Vector3(0, 0, 1.6f);
                k.Box(i % 3 == 0 ? furW : fur, dog + Vector3.up * 0.3f, new Vector3(0.4f, 0.4f, 0.9f), 0, 0.5f);
                k.Box(furW, dog + new Vector3(0, 0.55f, 0.5f), new Vector3(0.3f, 0.3f, 0.35f), 0, 0.5f);
                k.Tri(fur, dog + new Vector3(-0.12f, 0.7f, 0.5f), dog + new Vector3(-0.08f, 0.9f, 0.5f), dog + new Vector3(-0.02f, 0.7f, 0.5f), Vector2.zero, Vector2.up, Vector2.right);
                k.Tri(fur, dog + new Vector3(0.02f, 0.7f, 0.5f), dog + new Vector3(0.08f, 0.9f, 0.5f), dog + new Vector3(0.12f, 0.7f, 0.5f), Vector2.zero, Vector2.up, Vector2.right);
                Solid(1080 + (i % 5) * 9 - 0.8f, -175 + (i / 5) * 20 - 0.9f, 1080 + (i % 5) * 9 + 0.8f, -175 + (i / 5) * 20 + 0.9f);
            }
            var sled = P(1100, -140);
            k.Box(wood, sled + Vector3.up * 0.4f, new Vector3(0.9f, 0.08f, 3), 0, 0.5f);
            k.Box(dark, sled + new Vector3(-0.45f, 0.1f, 0), new Vector3(0.05f, 0.05f, 3.4f), 0, 0.5f);
            k.Box(dark, sled + new Vector3(0.45f, 0.1f, 0), new Vector3(0.05f, 0.05f, 3.4f), 0, 0.5f);
            k.Box(wood, sled + new Vector3(0, 1.0f, -1.4f), new Vector3(0.9f, 0.9f, 0.06f), 0, 0.5f);
            Jet.Letters(L.Root, P(1100, 3.2f, -186), 180, "HUSKY TOURS", "#1E3A5F", 8, 0.7f);
            // Snowmobile hut and a row of snowmobiles.
            SnowmobileHut = P(980, -200);
            House(Rect.MinMaxRect(970, -214, 990, -204), "#5D7FA6");
            for (int i = 0; i < 5; i++)
            {
                var at = P(966 + i * 4, -198);
                var body = Shapes.Mat(Shapes.Hex(new[] { "#C8322E", "#E0B330", "#1E1E24", "#2D5DA8", "#3E9E5C" }[i]), 0.6f);
                k.Box(body, at + Vector3.up * 0.6f, new Vector3(1.1f, 0.6f, 2.6f), 0, 0.5f);
                k.Box(dark, at + new Vector3(0, 0.9f, -0.2f), new Vector3(0.6f, 0.25f, 0.9f), 0, 0.5f);
                k.Box(glass, at + new Vector3(0, 1.1f, 0.6f), new Vector3(0.8f, 0.4f, 0.05f), 0, 0.5f);
                k.Box(dark, at + new Vector3(-0.4f, 0.12f, 1.2f), new Vector3(0.12f, 0.06f, 0.9f), 0, 0.5f);
                k.Box(dark, at + new Vector3(0.4f, 0.12f, 1.2f), new Vector3(0.12f, 0.06f, 0.9f), 0, 0.5f);
                k.Box(dark, at + new Vector3(0, 0.25f, -0.6f), new Vector3(0.7f, 0.3f, 1.6f), 0, 0.5f);
            }
        }

        static void Reindeer()
        {
            ReindeerPen = P(1050, 250);
            var fur = Shapes.Mat(Shapes.Hex("#6B5A4C"), 0.1f); var pale = Shapes.Mat(Shapes.Hex("#D8D0C4"), 0.1f); var antler = Shapes.Mat(Shapes.Hex("#B9A890"), 0.2f);
            // A wooden fence around the meadow.
            var k = K(1050, 250);
            var pen = Rect.MinMaxRect(980, 200, 1120, 300);
            for (float x = pen.xMin; x <= pen.xMax; x += 4) { k.Box(wood, P(x, 0.6f, pen.yMin), new Vector3(0.12f, 1.2f, 0.12f), 0, 0.5f); k.Box(wood, P(x, 0.6f, pen.yMax), new Vector3(0.12f, 1.2f, 0.12f), 0, 0.5f); }
            for (float z = pen.yMin; z <= pen.yMax; z += 4) { k.Box(wood, P(pen.xMin, 0.6f, z), new Vector3(0.12f, 1.2f, 0.12f), 0, 0.5f); k.Box(wood, P(pen.xMax, 0.6f, z), new Vector3(0.12f, 1.2f, 0.12f), 0, 0.5f); }
            k.Box(wood, P(pen.center.x, 0.9f, pen.yMin), new Vector3(pen.width, 0.08f, 0.06f), 0, 0.5f); k.Box(wood, P(pen.center.x, 0.9f, pen.yMax), new Vector3(pen.width, 0.08f, 0.06f), 0, 0.5f);
            k.Box(wood, P(pen.xMin, 0.9f, pen.center.y), new Vector3(0.06f, 0.08f, pen.height), 0, 0.5f); k.Box(wood, P(pen.xMax, 0.9f, pen.center.y), new Vector3(0.06f, 0.08f, pen.height), 0, 0.5f);
            Solid(pen.xMin - 0.2f, pen.yMin - 0.2f, pen.xMax + 0.2f, pen.yMin + 0.2f); Solid(pen.xMin - 0.2f, pen.yMax - 0.2f, pen.xMax + 0.2f, pen.yMax + 0.2f);
            Solid(pen.xMin - 0.2f, pen.yMin, pen.xMin + 0.2f, pen.yMax - 6); Solid(pen.xMax - 0.2f, pen.yMin, pen.xMax + 0.2f, pen.yMax);
            void Deer(Kit kk, Vector3 at, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                kk.Box(fur, at + q * new Vector3(0, 1.05f, 0), new Vector3(0.6f, 0.6f, 1.5f), q, Vector2.one * 0.5f);
                kk.Box(pale, at + q * new Vector3(0, 1.0f, 0.72f), new Vector3(0.55f, 0.55f, 0.1f), q, Vector2.one * 0.5f);
                kk.Box(fur, at + q * new Vector3(0, 1.45f, 0.85f), new Vector3(0.28f, 0.6f, 0.28f), q * Quaternion.Euler(30, 0, 0), Vector2.one * 0.5f);
                kk.Box(fur, at + q * new Vector3(0, 1.75f, 1.12f), new Vector3(0.26f, 0.26f, 0.5f), q, Vector2.one * 0.5f);
                foreach (var (lx, lz) in new[] { (-0.2f, 0.55f), (0.2f, 0.55f), (-0.2f, -0.55f), (0.2f, -0.55f) }) kk.Box(fur, at + q * new Vector3(lx, 0.4f, lz), new Vector3(0.12f, 0.8f, 0.12f), q, Vector2.one * 0.5f);
                foreach (var s in new[] { -1f, 1f })
                {
                    var b0 = at + q * new Vector3(s * 0.1f, 1.9f, 1.0f);
                    var b1 = at + q * new Vector3(s * 0.45f, 2.6f, 0.8f);
                    var b2 = at + q * new Vector3(s * 0.35f, 3.0f, 1.2f);
                    kk.Tube(antler, b0, b1, 0.04f, 4, false); kk.Tube(antler, b1, b2, 0.035f, 4, false);
                    kk.Tube(antler, b1, at + q * new Vector3(s * 0.7f, 2.9f, 0.6f), 0.03f, 4, false);
                }
            }
            for (int d = 0; d < 16; d++) { float x = R(pen.xMin + 6, pen.xMax - 6), z = R(pen.yMin + 6, pen.yMax - 6); Deer(K(x, z), P(x, z), R(0, 360)); }
            // A wild herd out on the fells.
            for (int d = 0; d < 18; d++) { float x = R(-600, 200), z = R(250, 420); Deer(K(x, z), G(x, z), R(0, 360)); }
        }

        static IEnumerator Forest()
        {
            int n = 0;
            for (float x = -2980; x < 2980; x += 18)
                for (float z = -1480; z < 1480; z += 18)
                {
                    float px = x + R(-7, 7), pz = z + R(-7, 7);
                    if (Town.Contains(new Vector2(px, pz)) || Lake.Contains(new Vector2(px, pz))) continue;
                    if (Mathf.Abs(pz - TrackZ) < 10) continue;
                    if (px > -280 && px < -100 && pz > -380 && pz < -280) continue;   // Ishotellet
                    if (px > 950 && px < 1130 && pz > -230 && pz < 310) continue;     // kennel and reindeer
                    float h = Height(px, pz);
                    if (h > 170) continue;                                            // above the tree line
                    if (rnd.NextDouble() < 0.35f) continue;
                    var k = K(px, pz);
                    var at = P(px, h, pz);
                    if (rnd.NextDouble() < 0.78f)
                    {
                        float s = R(0.8f, 1.4f) * (h > 110 ? 0.6f : 1);
                        k.Cyl(bark, at, 0.2f * s, 1.2f * s, 5, false);
                        k.Cyl(spruce, at + Vector3.up * 0.9f * s, 2.0f * s, 4.4f * s, 7, true, 0.5f, 0.8f * s);
                        k.Cyl(snowTop, at + Vector3.up * 3.6f * s, 1.3f * s, 1.0f * s, 7, true, 0.5f, 0.7f * s);
                        k.Cyl(spruce, at + Vector3.up * 4.4f * s, 1.3f * s, 3.8f * s, 7, true, 0.5f, 0.05f * s);
                        k.Cyl(snowTop, at + Vector3.up * 7.2f * s, 0.5f * s, 1.0f * s, 6, true, 0.5f, 0.02f * s);
                    }
                    else
                    {
                        // Bare winter birch.
                        k.Cyl(birch, at, 0.14f, 6.5f, 5, false, 0.5f, 0.06f);
                        for (int b = 0; b < 4; b++) { float a = b * 1.6f; k.Tube(Shapes.Mat(Shapes.Hex("#5E4F44"), 0.1f), at + Vector3.up * (3 + b), at + Vector3.up * (4.6f + b) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.4f, 0.04f, 4, false); }
                    }
                    Solid(px - 0.35f, pz - 0.35f, px + 0.35f, pz + 0.35f);
                    if (++n % 500 == 0) yield return null;
                }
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
