using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Aurelia, the Italy-inspired capital (an original city in the spirit of Rome). Built in
    /// code the first time you fly in: a 2.6 km old town of courtyard blocks, each lot its own
    /// palazzo (ochre, terracotta, salmon, cream plaster; louvered shutters; shop fronts with
    /// awnings; tile roofs, terraces), cobbled lanes and wide avenues, the Fiume Aureo running
    /// through it under stone bridges, and the big sights: the Arena (a ruined amphitheater you
    /// can walk into), the Foro ruins, La Rotonda, Piazza Lunga with its three fountains, the
    /// Fontana dei Sogni, the Scalinata, San Aurelio's dome and colonnade, Villa Borghi park
    /// and Stazione Centrale. Aurelia International airport sits west of town in the
    /// countryside of cypress roads, umbrella pines, vineyards and farmhouses.
    /// Everything is cut into 200 m tiles (Abroad streams them).
    public static partial class Aurelia
    {
        const float X0 = -1300, X1 = 1300, Z0 = -1300, Z1 = 1100;   // the city (local)
        const float RiverW = 361, RiverE = 439;
        static Abroad.Land L;
        static System.Random rnd;
        static readonly Dictionary<Vector2Int, Kit> kits = new Dictionary<Vector2Int, Kit>();
        static readonly List<Rect> reserved = new List<Rect>();
        static readonly List<float> xs = new List<float>(), zs = new List<float>();

        static readonly string[] Walls = { "#D9A55B", "#C9744A", "#E3B98A", "#D88C64", "#E9D3A9", "#B8664A", "#E2C27A", "#CF9A7A" };
        static readonly string[] Shutters = { "#3E5E3A", "#6B4A32", "#4C6B4E" };
        static readonly string[] Awnings = { "#7A2E2A", "#2F5D50", "#C9A227", "#3A4A6B", "#E3DCCB", "#A8452F" };

        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        static int RI(int a, int b) => rnd.Next(a, b);
        static Vector3 P(float x, float y, float z) => L.W(x, y, z);
        static Vector3 P(float x, float z) => L.W(x, 0, z);

        static Kit K(float x, float z)
        {
            var w = P(x, z);
            var key = new Vector2Int(Mathf.FloorToInt(w.x / Abroad.TileSize), Mathf.FloorToInt(w.z / Abroad.TileSize));
            if (!kits.TryGetValue(key, out var k)) { k = new Kit(); kits[key] = k; }
            return k;
        }

        static void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));
        static bool Reserved(Rect r) { foreach (var q in reserved) if (q.Overlaps(r)) return true; return false; }

        // Materials.
        static Material cobble, slabs, asphalt, lawn, grass, stone, travertine, brick, roof, water, white, dark, glass, steel, lamp, bark, pine, cypress, vine, sand, concrete, marble, lead, gravel;

        public static IEnumerator Build(Abroad.Land land)
        {
            L = land;
            rnd = new System.Random(1953);
            kits.Clear(); reserved.Clear();
            cobble = EuroTex.Cobble(); slabs = EuroTex.Slabs(); asphalt = Look.Asphalt(); lawn = Look.Lawn(1);
            grass = Shapes.Mat(Shapes.Hex("#9FA05A"), 0.05f);
            stone = EuroTex.Stone(); travertine = EuroTex.Stone("#DCCFB4"); brick = EuroTex.Brick(); roof = EuroTex.RoofTile(); water = EuroTex.Water("#3F7E7C");
            white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f); dark = Shapes.Mat(Shapes.Hex("#2B2723"), 0.3f);
            glass = Shapes.Mat(Shapes.Hex("#8FB4C8"), 0.92f); steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.7f);
            lamp = Shapes.Glow(Shapes.Hex("#FFD99A")); bark = Shapes.Mat(Shapes.Hex("#6B5443"), 0.1f);
            pine = Shapes.Mat(Shapes.Hex("#4E6B3A"), 0.08f); cypress = Shapes.Mat(Shapes.Hex("#2F4A2C"), 0.08f); vine = Shapes.Mat(Shapes.Hex("#5F7F3A"), 0.08f);
            sand = Shapes.Mat(Shapes.Hex("#D9C29A"), 0.05f); concrete = Look.Concrete(1); marble = Shapes.Mat(Shapes.Hex("#EEEAE2"), 0.45f);
            lead = Shapes.Mat(Shapes.Hex("#7F8C93"), 0.35f); gravel = Look.Dirt(1);
            yield return null;

            Layout();
            yield return null;
            Ground();
            yield return null;
            Streets();
            yield return null;
            River();
            yield return null;
            int n = 0;
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < zs.Count; j++)
                {
                    Block(i, j);
                    if (++n % 40 == 0) yield return null;
                }
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            Arena(); yield return null;
            Foro(); yield return null;
            Rotonda(); yield return null;
            PiazzaLunga(); yield return null;
            Fontana(); yield return null;
            Scalinata(); yield return null;
            Basilica(); yield return null;
            Villa(); yield return null;
            Station(); yield return null;
            Airport(); yield return null;
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            Country(); yield return null;
            yield return Coast();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            yield return Hills();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            yield return Laguna();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            LifeSpots(); yield return null;
            People(); yield return null;

            // Meshes, a few tiles a frame.
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            foreach (var t in L.Tiles.Values) t.gameObject.SetActive(false);
        }

        // ---------- Plan ----------

        static void Layout()
        {
            xs.Clear(); zs.Clear();
            for (float x = X0; x <= X1; x += 100) { if (x == 400) { xs.Add(355); xs.Add(445); } else xs.Add(x); }
            for (float z = Z0; z <= Z1; z += 100) zs.Add(z);
            // Sights that take whole blocks.
            reserved.Add(Rect.MinMaxRect(-600, 0, -400, 400));     // Arena + Foro
            reserved.Add(Rect.MinMaxRect(-200, 0, -100, 200));     // La Rotonda + its piazza
            reserved.Add(Rect.MinMaxRect(-100, -400, 0, -100));    // Piazza Lunga
            reserved.Add(Rect.MinMaxRect(-300, 400, -200, 500));   // Fontana dei Sogni
            reserved.Add(Rect.MinMaxRect(-100, 500, 0, 700));      // Scalinata
            reserved.Add(Rect.MinMaxRect(500, 100, 800, 500));     // San Aurelio
            reserved.Add(Rect.MinMaxRect(0, 800, 355, 1100));      // Villa Borghi
            reserved.Add(Rect.MinMaxRect(700, -800, 1100, -600));  // Stazione Centrale
            for (int i = 0; i < reserved.Count; i++) { var r = reserved[i]; reserved[i] = Rect.MinMaxRect(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3); }

            L.Districts.Add((L.R(-2900, -1450, -1600, -800), "Aurelia International"));
            L.Districts.Add((L.R(-700, -500, 355, 700), "Centro Storico"));
            L.Districts.Add((L.R(445, -1300, 1300, 1100), "Oltrefiume"));
            L.Districts.Add((L.R(-1300, 700, 355, 1100), "Monti"));
            L.Districts.Add((L.R(-1300, -1300, 355, -500), "Testaccio"));
            L.Districts.Add((L.R(-1300, -500, -700, 700), "Esquilino"));
            L.Districts.Add((L.R(-3000, -1500, 3000, 1500), "Campagna Aurelia"));

            L.Height = Height;
            L.RunwayA = P(-2700, -1250); L.RunwayB = P(-1700, -1250);
            L.Door = P(-2150, -1019.8f); L.DoorStand = P(-2150, -1018.4f);
            L.Arrive = P(-2150, -1011); L.ArriveYaw = 0;
            L.Taxi = P(-2100, -1001.5f); L.Rental = P(-2205, -1013);
            L.Hours = 9 + 40 / 60f;
            L.Spots.Add(("Aurelia International", P(-2150, -1011), 0));
            L.Spots.Add(("The Arena", P(-500, 196), 0));
            L.Spots.Add(("Foro Aurelio", P(-396, 100), 270));
            L.Spots.Add(("La Rotonda", P(-150, 128), 180));
            L.Spots.Add(("Piazza Lunga", P(-50, -210), 180));
            L.Spots.Add(("Fontana dei Sogni", P(-250, 410), 0));
            L.Spots.Add(("The Scalinata", P(-50, 498), 0));
            L.Spots.Add(("San Aurelio", P(650, 120), 0));
            L.Spots.Add(("Villa Borghi", P(180, 796), 0));
            L.Spots.Add(("Stazione Centrale", P(900, -596), 180));
        }

        static float StreetW(float line) => line == 355 || line == 445 ? 12 : (Mathf.Abs(line) % 400 < 0.5f ? 18 : 9);

        // ---------- Ground, streets, river ----------

        static void Ground()
        {
            // The whole country in 200 m tiles: city floor is cobble, the rest dry grass.
            var a = L.Area;
            for (float lx = -3000; lx < 3000; lx += Abroad.TileSize)
                for (float lz = -1600; lz < 1600; lz += Abroad.TileSize)
                {
                    if (OwnGround(lx + 100, lz + 100)) continue;   // hills, cliffs and the lagoon lay their own
                    float x = lx + L.Origin.x, z = Mathf.Max(lz, -1500) + L.Origin.y;
                    var r = Rect.MinMaxRect(x, z, x + Abroad.TileSize, Mathf.Min(lz + Abroad.TileSize, 1500) + L.Origin.y);
                    var city = L.R(X0 - 20, Z0 - 20, X1 + 20, Z1 + 20);
                    var k = K(x + 100 - L.Origin.x, z + 100 - L.Origin.y);
                    if (city.Overlaps(r))
                    {
                        var inner = Rect.MinMaxRect(Mathf.Max(r.xMin, city.xMin), Mathf.Max(r.yMin, city.yMin), Mathf.Min(r.xMax, city.xMax), Mathf.Min(r.yMax, city.yMax));
                        k.Ground(cobble, inner, 0, 0.5f);
                        // The grass around the city's edge in the same tile.
                        if (inner.xMin > r.xMin) k.Ground(grass, Rect.MinMaxRect(r.xMin, r.yMin, inner.xMin, r.yMax), 0, 0.1f);
                        if (inner.xMax < r.xMax) k.Ground(grass, Rect.MinMaxRect(inner.xMax, r.yMin, r.xMax, r.yMax), 0, 0.1f);
                        if (inner.yMin > r.yMin) k.Ground(grass, Rect.MinMaxRect(inner.xMin, r.yMin, inner.xMax, inner.yMin), 0, 0.1f);
                        if (inner.yMax < r.yMax) k.Ground(grass, Rect.MinMaxRect(inner.xMin, inner.yMax, inner.xMax, r.yMax), 0, 0.1f);
                    }
                    else k.Ground(grass, r, 0, 0.1f);
                }
            // A low wall all the way around the country (the edge of the world).
            Solid(-3000, -1500, 3000, -1494); Solid(-3000, 1494, 3000, 1500); Solid(-3000, -1500, -2994, 1500); Solid(2994, -1500, 3000, 1500);
        }

        static void Streets()
        {
            // Avenues get asphalt with a dashed line; every street gets lamps; parked cars on the narrow ones.
            foreach (var x in xs)
            {
                float w = StreetW(x);
                L.Roads.Add(L.R(x - w / 2, Z0, x + w / 2, Z1));
                if (w >= 12) Strip(L.R(x - w / 2 + 1.5f, Z0, x + w / 2 - 1.5f, Z1), true);
            }
            foreach (var z in zs)
            {
                float w = StreetW(z);
                L.Roads.Add(L.R(X0, z - w / 2, X1, z + w / 2));
                if (w >= 12) Strip(L.R(X0, z - w / 2 + 1.5f, X1, z + w / 2 - 1.5f), false);
            }
        }

        /// An asphalt avenue strip (world rect) with a dashed center line and pines along it.
        static void Strip(Rect r, bool vertical)
        {
            float len = vertical ? r.height : r.width;
            for (float s = 0; s < len; s += 100)
            {
                float e = Mathf.Min(len, s + 100);
                var piece = vertical ? Rect.MinMaxRect(r.xMin, r.yMin + s, r.xMax, r.yMin + e) : Rect.MinMaxRect(r.xMin + s, r.yMin, r.xMin + e, r.yMax);
                var lc = piece.center - L.Origin;
                if (lc.x > RiverW && lc.x < RiverE && !vertical) continue;   // bridges carry it over the river
                var k = K(lc.x, lc.y);
                k.Ground(asphalt, piece, 0.012f, 0.25f);
                for (float d = 3; d < e - s; d += 12)
                {
                    var c = vertical ? new Vector3(piece.center.x, 0.02f, piece.yMin + d) : new Vector3(piece.xMin + d, 0.02f, piece.center.y);
                    k.Box(white, c, vertical ? new Vector3(0.18f, 0.01f, 4) : new Vector3(4, 0.01f, 0.18f), 0, 0.5f, true);
                }
            }
        }

        static void River()
        {
            // Water below the stone embankments, cut by a bridge at every street.
            for (int j = 0; j + 1 < zs.Count; j++)
            {
                float za = zs[j] + StreetW(zs[j]) / 2, zb = zs[j + 1] - StreetW(zs[j + 1]) / 2;
                L.Water.Add(L.R(RiverW, za, RiverE, zb));
                var k = K(400, (za + zb) / 2);
                k.Ground(water, L.R(RiverW, za, RiverE, zb), -3.2f, 0.25f);
                k.Box(stone, P(RiverW - 0.6f, -1.6f, (za + zb) / 2), new Vector3(1.2f, 3.4f, zb - za), 0, 0.5f);
                k.Box(stone, P(RiverE + 0.6f, -1.6f, (za + zb) / 2), new Vector3(1.2f, 3.4f, zb - za), 0, 0.5f);
                // Parapets with plane trees along the Lungofiume.
                k.Box(travertine, P(RiverW - 0.4f, 0.5f, (za + zb) / 2), new Vector3(0.5f, 1.0f, zb - za), 0, 0.5f);
                k.Box(travertine, P(RiverE + 0.4f, 0.5f, (za + zb) / 2), new Vector3(0.5f, 1.0f, zb - za), 0, 0.5f);
                for (float z = za + 8; z < zb - 4; z += 16) { Plane(K(347.7f, z), P(347.7f, z)); Plane(K(452.3f, z), P(452.3f, z)); }
            }
            for (int j = 0; j < zs.Count; j++)
            {
                float z = zs[j], w = StreetW(z) + 2;
                var k = K(400, z);
                // Deck, parapets and the arches underneath.
                k.Box(travertine, P(400, -0.35f, z), new Vector3(RiverE - RiverW + 2, 0.7f, w), 0, 0.5f);
                k.Ground(cobble, L.R(RiverW - 1, z - w / 2 + 0.6f, RiverE + 1, z + w / 2 - 0.6f), 0.005f, 0.5f);
                k.Box(travertine, P(400, 0.55f, z - w / 2 + 0.3f), new Vector3(RiverE - RiverW + 2, 1.1f, 0.6f), 0, 0.5f);
                k.Box(travertine, P(400, 0.55f, z + w / 2 - 0.3f), new Vector3(RiverE - RiverW + 2, 1.1f, 0.6f), 0, 0.5f);
                Solid(RiverW - 1, z - w / 2, RiverE + 1, z - w / 2 + 0.6f); Solid(RiverW - 1, z + w / 2 - 0.6f, RiverE + 1, z + w / 2);
                foreach (var px in new[] { 380f, 400f, 420f }) k.Block(stone, P(px, -3.3f, z), new Vector3(3, 3.0f, w - 1), 0, 0.5f);
                for (int s = 0; s < 6; s++) { float lx = RiverW + 6 + s * 13; Lamp(k, P(lx, z - w / 2 + 0.3f)); }
            }
        }

        // ---------- City blocks ----------

        static void Block(int i, int j)
        {
            float x0 = xs[i] + StreetW(xs[i]) / 2, x1 = xs[i + 1] - StreetW(xs[i + 1]) / 2;
            float z0 = zs[j] + StreetW(zs[j]) / 2, z1 = zs[j + 1] - StreetW(zs[j + 1]) / 2;
            if (x0 < RiverE && x1 > RiverW) return;
            var block = Rect.MinMaxRect(x0, z0, x1, z1);
            if (Reserved(block)) return;
            var k = K((x0 + x1) / 2, (z0 + z1) / 2);
            // Sidewalks around the block, a little raised.
            const float Walk = 2.6f;
            k.Box(slabs, P((x0 + x1) / 2, 0.04f, z0 + Walk / 2), new Vector3(x1 - x0, 0.08f, Walk), 0, 0.5f);
            k.Box(slabs, P((x0 + x1) / 2, 0.04f, z1 - Walk / 2), new Vector3(x1 - x0, 0.08f, Walk), 0, 0.5f);
            k.Box(slabs, P(x0 + Walk / 2, 0.04f, (z0 + z1) / 2), new Vector3(Walk, 0.08f, z1 - z0 - 2 * Walk), 0, 0.5f);
            k.Box(slabs, P(x1 - Walk / 2, 0.04f, (z0 + z1) / 2), new Vector3(Walk, 0.08f, z1 - z0 - 2 * Walk), 0, 0.5f);
            x0 += Walk; x1 -= Walk; z0 += Walk; z1 -= Walk;
            float dist = new Vector2((x0 + x1) / 2 + 150, (z0 + z1) / 2 - 100).magnitude;
            int fMin = dist < 700 ? 4 : 3, fMax = dist < 700 ? 7 : 6;
            float d = R(13, 17);
            k.Ground(lawn, Rect.MinMaxRect(P(x0, z0).x, P(x0, z0).z, P(x1, z1).x, P(x1, z1).z), 0.01f, 0.1f);   // courtyard gardens
            // South and north rows run the whole width; the sides fill in between.
            Row(x0, x1, z0, z0 + d, true, 2, fMin, fMax);
            Row(x0, x1, z1 - d, z1, true, 0, fMin, fMax);
            if (z1 - z0 > 2 * d + 4)
            {
                Row(z0 + d, z1 - d, x0, x0 + d, false, 3, fMin, fMax);
                Row(z0 + d, z1 - d, x1 - d, x1, false, 1, fMin, fMax);
            }
            // Parked cars along the curb and a lamp now and then.
            for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (rnd.NextDouble() < 0.3f) ParkedCar(K(x, z0 - Walk - 1.4f), P(x, z0 - Walk - 1.3f), 90);
            for (float x = x0 + 6; x < x1; x += 28) Lamp(k, P(x, z0 - Walk + 0.4f));
            for (float z = z0 + 10; z < z1; z += 28) Lamp(k, P(x0 - Walk + 0.4f, z));
        }

        /// A row of palazzi along one side of a block. a..b runs along the row; c..e is its depth.
        /// face: which side is the street (0 north, 1 east, 2 south, 3 west).
        static void Row(float a, float b, float c, float e, bool alongX, int face, int fMin, int fMax)
        {
            float s = a;
            while (s < b - 4)
            {
                float w = 3 * RI(3, 8);
                if (b - (s + w) < 9) w = b - s;
                float t = s + w;
                var lot = alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t);
                Palazzo(lot, RI(fMin, fMax + 1), face);
                s = t;
            }
        }

        /// One house front: plaster bays above a shop floor, a cornice, a tile roof or a terrace.
        static void Palazzo(Rect r, int floors, int face)
        {
            var k = K(r.center.x, r.center.y);
            string wall = Walls[RI(0, Walls.Length)];
            var bay = EuroTex.ItalyBay(wall, Shutters[RI(0, Shutters.Length)], RI(0, 3));
            var shop = EuroTex.ShopBay(wall, "#3A2E28");
            var plain = EuroTex.Stucco(wall);
            const float Storey = 3.5f;
            float h = floors * Storey;
            Solid(r.xMin, r.yMin, r.xMax, r.yMax);
            // The four walls (corners in local space, going around clockwise from outside).
            var c = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            // Sides: south (c0->c1), east (c1->c2), north (c2->c3), west (c3->c0); facing 2, 1, 0, 3.
            int[] faceOf = { 2, 1, 0, 3 };
            for (int i = 0; i < 4; i++)
            {
                var p0 = c[i]; var p1 = c[(i + 1) % 4];
                float len = (p1 - p0).magnitude;
                int bays = Mathf.Max(1, Mathf.RoundToInt(len / 3));
                var sc = new Vector2(bays / len, 1 / Storey);
                bool street = faceOf[i] == face;
                Wall(k, street ? shop : bay, p0, p1, 0, Storey, sc);
                Wall(k, bay, p0, p1, Storey, h, sc);
                if (street && rnd.NextDouble() < 0.45f)
                {
                    // A canvas awning over the shop.
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    var mid = (p0 + p1) / 2 + outN * 0.7f;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90;
                    k.Box(Shapes.Mat(Shapes.Hex(Awnings[RI(0, Awnings.Length)]), 0.1f), P(mid.x, 3.0f, mid.y), new Vector3(len - 1.2f, 0.12f, 1.4f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-18, 0, 0), Vector2.one * 0.5f);
                }
                if (street && floors >= 4 && rnd.NextDouble() < 0.35f)
                {
                    // A stone balcony on the piano nobile with an iron railing.
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    var mid = (p0 + p1) / 2 + outN * 0.55f;
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - 90;
                    float bw = Mathf.Min(len - 2, 7.5f);
                    k.Box(travertine, P(mid.x, Storey + 0.1f, mid.y), new Vector3(bw, 0.2f, 1.1f), yaw, 0.5f);
                    var rail = mid + outN * 0.5f;
                    k.Box(dark, P(rail.x, Storey + 0.65f, rail.y), new Vector3(bw, 0.9f, 0.05f), yaw, 0.5f);
                }
                if (street && rnd.NextDouble() < 0.25f)
                {
                    var dir = (p1 - p0).normalized; var outN = new Vector2(dir.y, -dir.x);
                    var at = p0 + dir * Mathf.Min(1.4f, len / 2) + outN * 0.25f;
                    k.Box(lamp, P(at.x, 3.9f, at.y), new Vector3(0.3f, 0.45f, 0.3f), 0, 0.5f);
                }
            }
            // A stone band under the roof and the cornice.
            k.Box(travertine, P(r.center.x, h + 0.2f, r.center.y), new Vector3(r.width + 0.5f, 0.4f, r.height + 0.5f), 0, 0.5f);
            double kind = rnd.NextDouble();
            if (kind < 0.55f) k.Hip(roof, P(r.center.x, h + 0.4f, r.center.y), r.width, r.height, Mathf.Min(r.width, r.height) * 0.16f, 0, 0.4f, 1f);
            else if (kind < 0.8f)
            {
                bool ridgeX = r.width >= r.height;
                k.Gable(roof, plain, P(r.center.x, h + 0.4f, r.center.y), ridgeX ? r.width : r.height, ridgeX ? r.height : r.width, Mathf.Min(r.width, r.height) * 0.18f, ridgeX ? 0 : 90, 0.35f, 1f);
            }
            else
            {
                // A roof terrace: parapet, a pergola and pots.
                k.Box(plain, P(r.center.x, h + 0.9f, r.yMin + 0.15f), new Vector3(r.width, 1.0f, 0.3f), 0, 0.5f);
                k.Box(plain, P(r.center.x, h + 0.9f, r.yMax - 0.15f), new Vector3(r.width, 1.0f, 0.3f), 0, 0.5f);
                k.Box(plain, P(r.xMin + 0.15f, h + 0.9f, r.center.y), new Vector3(0.3f, 1.0f, r.height), 0, 0.5f);
                k.Box(plain, P(r.xMax - 0.15f, h + 0.9f, r.center.y), new Vector3(0.3f, 1.0f, r.height), 0, 0.5f);
                var pc = new Vector2(r.center.x, r.center.y);
                for (int q = 0; q < 4; q++) { var o = new Vector2(q % 2 == 0 ? -1.6f : 1.6f, q < 2 ? -1.6f : 1.6f); k.Box(bark, P(pc.x + o.x, h + 1.6f, pc.y + o.y), new Vector3(0.12f, 2.4f, 0.12f), 0, 0.5f); }
                k.Box(vine, P(pc.x, h + 2.85f, pc.y), new Vector3(3.8f, 0.12f, 3.8f), 0, 0.5f);
                k.Cyl(Shapes.Mat(Shapes.Hex("#B4573A"), 0.1f), P(r.xMin + 1, h + 0.4f, r.yMin + 1), 0.35f, 0.5f, 8);
                k.Dome(vine, P(r.xMin + 1, h + 0.9f, r.yMin + 1), 0.5f, 0.6f, 8, 2);
            }
        }

        /// A wall face from p0 to p1 (local, outside on the left as you walk p0 -> p1... the
        /// rect corners go around so the outside is always the front) between heights y0 and y1.
        static void Wall(Kit k, Material m, Vector2 p0, Vector2 p1, float y0, float y1, Vector2 scale)
        {
            var a = P(p0.x, y0, p0.y); var b = P(p0.x, y1, p0.y); var c = P(p1.x, y1, p1.y); var d = P(p1.x, y0, p1.y);
            k.Face(m, a, b, c, d, scale, new Vector2(0, y0 * scale.y));
        }

        // ---------- Street props ----------

        static void Lamp(Kit k, Vector3 at)
        {
            k.Cyl(dark, at, 0.08f, 4.2f, 6, false);
            k.Box(dark, at + new Vector3(0, 4.25f, 0), new Vector3(0.46f, 0.1f, 0.46f), 0, 0.5f);
            k.Box(lamp, at + new Vector3(0, 4.55f, 0), new Vector3(0.36f, 0.5f, 0.36f), 0, 0.5f);
            k.Cyl(dark, at + new Vector3(0, 4.8f, 0), 0.26f, 0.22f, 4, true, 0.5f, 0.02f);
        }

        static void Plane(Kit k, Vector3 at)
        {
            k.Cyl(bark, at, 0.3f, 5.5f, 7, false);
            k.Dome(pine, at + Vector3.up * 4.6f, 3.6f, 4.2f, 9, 3);
            k.Cyl(pine, at + Vector3.up * 3.9f, 2.2f, 0.7f, 9, false, 0.5f, 3.6f);
        }

        static void UmbrellaPine(Kit k, Vector3 at, float s = 1)
        {
            k.Cyl(bark, at, 0.32f * s, 8.5f * s, 7, false, 0.5f, 0.24f * s);
            k.Cyl(pine, at + Vector3.up * 8.2f * s, 6.2f * s, 1.2f * s, 10, true, 0.5f, 4.6f * s);
            k.Cyl(pine, at + Vector3.up * 7.4f * s, 3.4f * s, 0.8f * s, 10, false, 0.5f, 6.2f * s);
        }

        static void Cypress(Kit k, Vector3 at, float s = 1)
        {
            k.Cyl(bark, at, 0.2f * s, 1.2f * s, 6, false);
            k.Cyl(cypress, at + Vector3.up * 0.9f * s, 1.25f * s, 10.5f * s, 8, true, 0.5f, 0.12f * s);
        }

        static void ParkedCar(Kit k, Vector3 at, float yaw)
        {
            var body = Shapes.Mat(Shapes.Hex(new[] { "#E8E4DC", "#B8342B", "#2C3E5C", "#6E7B5A", "#D9A441", "#1E1E24", "#8FA3B3" }[RI(0, 7)]), 0.55f);
            var q = Quaternion.Euler(0, yaw, 0);
            k.Box(body, at + new Vector3(0, 0.55f, 0), new Vector3(1.6f, 0.6f, 3.6f), q, Vector2.one * 0.5f);
            k.Box(body, at + q * new Vector3(0, 1.1f, -0.2f), new Vector3(1.45f, 0.55f, 2.0f), q, Vector2.one * 0.5f);
            k.Box(glass, at + q * new Vector3(0, 1.1f, -0.2f), new Vector3(1.47f, 0.4f, 1.8f), q, Vector2.one * 0.5f, false);
            foreach (var w in new[] { new Vector3(-0.72f, 0.3f, 1.15f), new Vector3(0.72f, 0.3f, 1.15f), new Vector3(-0.72f, 0.3f, -1.15f), new Vector3(0.72f, 0.3f, -1.15f) })
                k.Box(dark, at + q * w, new Vector3(0.22f, 0.6f, 0.6f), q, Vector2.one * 0.5f);
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            var fw = q * Vector3.forward; var rt = q * Vector3.right;
            var p0 = new Vector2(c.x, c.z); float hx = Mathf.Abs(fw.x) * 1.8f + Mathf.Abs(rt.x) * 0.8f, hz = Mathf.Abs(fw.z) * 1.8f + Mathf.Abs(rt.z) * 0.8f;
            Solid(p0.x - hx, p0.y - hz, p0.x + hx, p0.y + hz);
        }

        static void Cafe(Kit k, Vector3 at)
        {
            var cloth = Shapes.Mat(Shapes.Hex(new[] { "#F2EEE6", "#7A2E2A", "#2F5D50" }[RI(0, 3)]), 0.1f);
            k.Cyl(dark, at, 0.05f, 0.74f, 5, false);
            k.Cyl(white, at + Vector3.up * 0.72f, 0.42f, 0.04f, 10);
            for (int s = 0; s < 2; s++)
            {
                var o = new Vector3(s == 0 ? -0.65f : 0.65f, 0, 0);
                k.Block(dark, at + o, new Vector3(0.42f, 0.45f, 0.42f), 0, 0.5f);
                k.Block(dark, at + o * 1.3f + Vector3.up * 0.45f, new Vector3(0.06f, 0.45f, 0.42f), 0, 0.5f);
            }
            k.Cyl(white, at, 0.03f, 2.3f, 5, false);
            k.Cyl(cloth, at + Vector3.up * 2.1f, 1.5f, 0.35f, 8, true, 0.5f, 0.05f);
        }

        static void Fountain(Kit k, Vector3 at, float radius, bool obelisk)
        {
            k.Cyl(travertine, at, radius, 0.75f, 20, false);
            k.Ring(travertine, at, radius - 0.35f, 0.75f, 20, 0, 360, true);
            k.Cyl(travertine, at + Vector3.up * 0.72f, radius + 0.1f, 0.1f, 20, false, 0.5f, radius - 0.35f);
            k.Disc(water, at + Vector3.up * 0.55f, radius - 0.35f, 20, 0.25f);
            if (obelisk)
            {
                k.Block(travertine, at + Vector3.up * 0.55f, new Vector3(2.4f, 2.6f, 2.4f), 0, 0.5f);
                k.Block(Shapes.Mat(Shapes.Hex("#C9A98A"), 0.2f), at + Vector3.up * 3.1f, new Vector3(1.3f, 13, 1.3f), 0, 0.5f);
                k.Cyl(Shapes.Mat(Shapes.Hex("#C9A98A"), 0.2f), at + Vector3.up * 16.1f, 0.92f, 1.3f, 4, true, 0.5f, 0.01f);
            }
            else
            {
                k.Cyl(marble, at + Vector3.up * 0.55f, 0.7f, 1.4f, 10);
                k.Cyl(marble, at + Vector3.up * 1.9f, 1.8f, 0.25f, 14, true, 0.5f, 1.2f);
                k.Cyl(marble, at + Vector3.up * 2.1f, 0.35f, 1.6f, 8);
                k.Dome(marble, at + Vector3.up * 3.7f, 0.5f, 0.8f, 8, 3);
            }
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            Solid(c.x - radius, c.z - radius, c.x + radius, c.z + radius);
        }

        // ---------- The sights ----------

        static void Arena()
        {
            float cx = -500, cz = 300, rx = 92, rz = 76;
            var k = K(cx, cz);
            var arc = EuroTex.Arcade();
            k.Ground(slabs, L.R(-597, 203, -403, 397), 0.01f, 0.5f);
            const int N = 72;
            float Ang(int i) => i * Mathf.PI * 2 / N;
            Vector3 E(float a, float sx, float sz, float y) => P(cx + Mathf.Cos(a) * sx, y, cz + Mathf.Sin(a) * sz);
            bool Gap(int i) { float deg = i * 360f / N; return deg > 262 && deg < 278; }
            for (int i = 0; i < N; i++)
            {
                if (Gap(i)) continue;
                float a0 = Ang(i), a1 = Ang(i + 1);
                float deg = i * 360f / N;
                // Three arcade tiers outside, the solid attic only on the north side (the south fell long ago).
                int tiers = deg < 200 ? 4 : (deg < 240 || deg > 330 ? 3 : 2);
                for (int t = 0; t < tiers; t++)
                {
                    float y0 = t * 9, y1 = y0 + 9;
                    var m = t == 3 ? travertine : arc;
                    float u0 = i * 1f, u1 = i + 1f;
                    k.Quad(m, E(a0, rx, rz, y0), E(a0, rx, rz, y1), E(a1, rx, rz, y1), E(a1, rx, rz, y0), new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0));
                    float ix = rx - 11, iz = rz - 11;
                    if (t < 3) k.Quad(m, E(a1, ix, iz, y0), E(a1, ix, iz, y1), E(a0, ix, iz, y1), E(a0, ix, iz, y0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1), new Vector2(u0, 0));
                    else
                    {
                        // The attic is a single wall: its inside face and its top.
                        k.Quad(m, E(a1, rx - 1.2f, rz - 1.2f, y0), E(a1, rx - 1.2f, rz - 1.2f, y1), E(a0, rx - 1.2f, rz - 1.2f, y1), E(a0, rx - 1.2f, rz - 1.2f, y0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1), new Vector2(u0, 0));
                        k.Quad(m, E(a0, rx - 1.2f, rz - 1.2f, y1), E(a1, rx - 1.2f, rz - 1.2f, y1), E(a1, rx, rz, y1), E(a0, rx, rz, y1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                }
                float top = tiers * 9;
                // Top of the wall between the outer and inner rings.
                k.Quad(travertine, E(a0, rx - 11, rz - 11, Mathf.Min(top, 27)), E(a1, rx - 11, rz - 11, Mathf.Min(top, 27)), E(a1, rx, rz, Mathf.Min(top, 27)), E(a0, rx, rz, Mathf.Min(top, 27)), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                // The seating bowl stepping down to the floor.
                for (int s = 0; s < 7; s++)
                {
                    float f0 = rx - 11 - s * 4, f1 = f0 - 4, g0 = rz - 11 - s * 4, g1 = g0 - 4;
                    float y = 24 - s * 3.3f;
                    k.Quad(stone, E(a0, f1, g1, y), E(a1, f1, g1, y), E(a1, f0, g0, y), E(a0, f0, g0, y), new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 2), new Vector2(0, 2));
                    float yb = s == 6 ? 0 : y - 3.3f;
                    k.Quad(brick, E(a1, f1, g1, yb), E(a1, f1, g1, y), E(a0, f1, g1, y), E(a0, f1, g1, yb), new Vector2(0, 0), new Vector2(0, 3), new Vector2(3, 3), new Vector2(3, 0));
                }
                // Walls you can't walk through (the floor and the way in stay open).
                for (float rr = 0; rr <= 1.001f; rr += 0.25f)
                {
                    float sx = Mathf.Lerp(rx, rx - 39, rr), sz = Mathf.Lerp(rz, rz - 39, rr);
                    var mp = E((a0 + a1) / 2, sx, sz, 0) - new Vector3(L.Origin.x, 0, L.Origin.y);
                    Solid(mp.x - 4, mp.z - 4, mp.x + 4, mp.z + 4);
                }
            }
            // Sand floor with the exposed underground walls on one half.
            float fx = rx - 39, fz = rz - 39;
            for (int i = 0; i < N; i++) k.Tri(sand, P(cx, 0.03f, cz), E(Ang(i + 1), fx, fz, 0.03f), E(Ang(i), fx, fz, 0.03f), Vector2.zero, Vector2.right, Vector2.up);
            for (int w = 0; w < 7; w++) k.Block(brick, P(cx - 30 + w * 6, -0.4f, cz + 6), new Vector3(0.8f, 1.6f, 26), 0, 1);
            k.Block(Look.Wood("#8A6A4A"), P(cx + 14, 0, cz), new Vector3(30, 0.6f, 40), 0, 0.5f);
            // The way in, through the gap on the south side.
            k.Block(travertine, P(cx - 7, 0, cz - rz + 2), new Vector3(1.4f, 9, 12), 0, 0.5f);
            k.Block(travertine, P(cx + 7, 0, cz - rz + 2), new Vector3(1.4f, 9, 12), 0, 0.5f);
            for (int t = 0; t < 8; t++) { float a = Mathf.PI * 2 * t / 8 + 0.2f; UmbrellaPine(K(cx, cz), P(cx + Mathf.Cos(a) * 106, cz + Mathf.Sin(a) * 90), 1.1f); }
        }

        static void Foro()
        {
            var k = K(-500, 100);
            k.Ground(slabs, L.R(-597, 3, -403, 197), 0.01f, 0.5f);
            for (int g = 0; g < 9; g++) k.Ground(grass, L.R(-590 + g * 21, 20 + (g % 3) * 50, -578 + g * 21, 48 + (g % 3) * 50), 0.02f, 0.1f);
            // Three tall columns still holding their beam.
            for (int c = 0; c < 3; c++) { k.Cyl(travertine, P(-560 + c * 4.6f, 0, 150), 0.85f, 14, 12); Solid(-561 + c * 4.6f, 149, -559 + c * 4.6f, 151); }
            k.Box(travertine, P(-555.4f, 14.8f, 150), new Vector3(12, 1.6f, 2.2f), 0, 0.5f);
            // A temple podium with a row of columns and a broken pediment.
            k.Block(travertine, P(-470, 0, 160), new Vector3(30, 3.2f, 22), 0, 0.5f);
            Solid(-485, 149, -455, 171);
            for (int c = 0; c < 6; c++) k.Cyl(marble, P(-482 + c * 4.8f, 3.2f, 151), 0.7f, 11, 12);
            k.Box(marble, P(-470, 15, 151), new Vector3(28, 1.6f, 2), 0, 0.5f);
            // Column stubs and broken brick walls.
            for (int c = 0; c < 12; c++) { float x = -585 + c * 8, h = R(1.2f, 5.5f); k.Cyl(travertine, P(x, 0, 92), 0.7f, h, 10); Solid(x - 0.8f, 91.2f, x + 0.8f, 92.8f); }
            for (int w = 0; w < 6; w++) { float x = -580 + w * 26, h = R(2, 8); k.Block(brick, P(x, 0, 55), new Vector3(14, h, 1.4f), R(-6, 6), 1); Solid(x - 7, 54, x + 7, 56); }
            // A triumphal arch on the old road.
            k.Block(travertine, P(-420, 0, 40), new Vector3(8, 16, 10), 0, 0.5f);
            k.Block(travertine, P(-420, 0, 70), new Vector3(8, 16, 10), 0, 0.5f);
            k.Block(travertine, P(-420, 16, 55), new Vector3(8, 6, 40), 0, 0.5f);
            k.Block(marble, P(-420, 22, 55), new Vector3(7, 1, 30), 0, 0.5f);
            Solid(-424, 35, -416, 45); Solid(-424, 65, -416, 75);
            for (int t = 0; t < 5; t++) Cypress(k, P(-590 + t * 40, 185));
        }

        static void Rotonda()
        {
            float cx = -150, cz = 42;
            var k = K(cx, cz);
            k.Ground(slabs, L.R(-197, 3, -103, 197), 0.01f, 0.5f);
            var drum = EuroTex.Stucco("#BFAE8F");
            k.Cyl(drum, P(cx, 0, cz), 21, 22, 32, false, 0.5f);
            k.Cyl(travertine, P(cx, 21.5f, cz), 21.4f, 1.2f, 32, false);
            k.Dome(lead, P(cx, 22.6f, cz), 21, 13, 32, 6);
            k.Cyl(lead, P(cx, 34.5f, cz), 4.2f, 1.2f, 16, true);
            Solid(cx - 21, cz - 21, cx + 21, cz + 21);
            // Portico: eight columns, a deep porch and the pediment facing the piazza.
            k.Block(travertine, P(cx, 0, cz + 28), new Vector3(34, 0.5f, 18), 0, 0.5f);
            for (int c = 0; c < 8; c++) k.Cyl(Shapes.Mat(Shapes.Hex("#B9B2A6"), 0.25f), P(cx - 14 + c * 4, 0.5f, cz + 35.5f), 0.8f, 12.5f, 12);
            for (int c = 0; c < 4; c++) k.Cyl(Shapes.Mat(Shapes.Hex("#B9B2A6"), 0.25f), P(cx - 6 + c * 4, 0.5f, cz + 29), 0.8f, 12.5f, 12);
            k.Block(travertine, P(cx, 13, cz + 28), new Vector3(34, 2, 18), 0, 0.5f);
            k.Gable(travertine, travertine, P(cx, 15, cz + 28), 18, 34, 6, 90, 0.3f, 0.5f);
            Solid(cx - 17, cz + 19, cx + 17, cz + 22);
            for (int c = 0; c < 8; c++) Solid(cx - 14.8f + c * 4, cz + 34.7f, cx - 13.2f + c * 4, cz + 36.3f);
            Fountain(K(cx, 165), P(cx, 165), 5.5f, true);
            for (int t = 0; t < 10; t++) Cafe(K(-190, 120), P(-190 + (t % 2) * 2.6f, 110 + (t / 2) * 6));
            for (int t = 0; t < 10; t++) Cafe(K(-110, 120), P(-112 - (t % 2) * 2.6f, 110 + (t / 2) * 6));
        }

        static void PiazzaLunga()
        {
            var k = K(-50, -250);
            k.Ground(slabs, L.R(-97, -397, -3, -103), 0.015f, 0.5f);
            Fountain(K(-50, -170), P(-50, -170), 7, false);
            Fountain(K(-50, -250), P(-50, -250), 10, true);
            Fountain(K(-50, -330), P(-50, -330), 7, false);
            for (int t = 0; t < 22; t++) { float z = -385 + t * 13; Cafe(K(-86, z), P(-86, z)); Cafe(K(-14, z + 6), P(-14, z + 6)); }
            for (int t = 0; t < 12; t++) Lamp(k, P(t % 2 == 0 ? -94 : -6, -390 + t * 25));
            // A church front on the long side, with a small dome.
            k.Block(travertine, P(-99, 0, -250), new Vector3(4, 22, 30), 0, 0.5f);
            k.Gable(travertine, travertine, P(-99, 22, -250), 4, 30, 5, 90, 0.2f, 0.5f);
            k.Cyl(drum2, P(-120, 22, -250), 7, 6, 16, false);
            k.Dome(lead, P(-120, 28, -250), 7, 7, 16, 5);
        }

        static Material drum2 => EuroTex.Stucco("#D9C6A5");

        static void Fontana()
        {
            var k = K(-250, 450);
            k.Ground(slabs, L.R(-297, 403, -203, 497), 0.012f, 0.5f);
            // The palazzo the fountain is carved into.
            var bay = EuroTex.ItalyBay("#E6D7B8", "#6B4A32", 0);
            var pal = Rect.MinMaxRect(-297, 455, -203, 497);
            Solid(pal.xMin, pal.yMin, pal.xMax, pal.yMax);
            var c = new[] { new Vector2(pal.xMin, pal.yMin), new Vector2(pal.xMax, pal.yMin), new Vector2(pal.xMax, pal.yMax), new Vector2(pal.xMin, pal.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; float len = (p1 - p0).magnitude; Wall(k, bay, p0, p1, 0, 24.5f, new Vector2(Mathf.Round(len / 3) / len, 1 / 3.5f)); }
            k.Box(travertine, P(-250, 25, 476), new Vector3(95, 1.2f, 43), 0, 0.5f);
            k.Hip(roof, P(-250, 25.6f, 476), 94, 42, 5, 0, 0.4f, 1);
            // The center: a triumphal-arch front with columns, the god in his shell, rocks and pools.
            k.Block(marble, P(-250, 0, 454), new Vector3(30, 28, 2), 0, 0.5f);
            for (int col = 0; col < 4; col++) k.Cyl(marble, P(-262 + col * 8, 0, 452.6f), 0.9f, 22, 12);
            k.Block(Shapes.Mat(Shapes.Hex("#3D3A36"), 0.2f), P(-250, 3, 452.9f), new Vector3(8, 13, 0.3f), 0, 0.5f);
            k.Cyl(marble, P(-250, 3, 451.5f), 0.9f, 3.2f, 10);
            k.Dome(marble, P(-250, 6.2f, 451.5f), 0.8f, 1.2f, 10, 3);
            k.Cyl(marble, P(-250, 2.2f, 450.5f), 3.6f, 0.9f, 14, true, 0.5f, 2.2f);
            for (int r2 = 0; r2 < 26; r2++) k.Box(Shapes.Mat(Shapes.Hex("#D8D2C4"), 0.2f), P(-268 + r2 * 1.4f, R(0.2f, 1.6f), R(446, 452)), new Vector3(R(1.5f, 3.2f), R(0.8f, 2.4f), R(1.2f, 2.6f)), R(0, 90), 0.5f);
            // The pool, half round, with its low rim. Coins on the bottom, people at the edge.
            const int N = 24;
            for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1) / N;
                var d0 = new Vector3(Mathf.Cos(a0) * 26, 0, -Mathf.Sin(a0) * 16); var d1 = new Vector3(Mathf.Cos(a1) * 26, 0, -Mathf.Sin(a1) * 16);
                var o = P(-250, 0.25f, 452);
                k.Tri(water, o, o + d0, o + d1, Vector2.zero, new Vector2(d0.x, d0.z) * 0.25f, new Vector2(d1.x, d1.z) * 0.25f);
                k.Box(travertine, o + (d0 + d1) / 2 + Vector3.up * 0.15f, new Vector3((d1 - d0).magnitude + 0.2f, 0.8f, 0.7f), Mathf.Atan2(d1.x - d0.x, d1.z - d0.z) * Mathf.Rad2Deg - 90, 0.5f);
            }
            Solid(-276, 436, -224, 455);
            for (int t = 0; t < 6; t++) Lamp(k, P(-292 + t * 17, 406));
        }

        static void Scalinata()
        {
            var k = K(-50, 600);
            k.Ground(slabs, L.R(-97, 503, -3, 697), 0.012f, 0.5f);
            // Wide steps climbing to the church terrace, splitting around landings.
            for (int s = 0; s < 36; s++)
            {
                float z = 520 + s * 2.2f, y = s * 0.42f, w = s < 12 ? 60 : s < 24 ? 48 : 40;
                k.Block(travertine, P(-50, 0, z), new Vector3(w, y + 0.42f, 2.3f), 0, 0.5f);
            }
            k.Block(travertine, P(-50, 0, 615), new Vector3(70, 15.5f, 30), 0, 0.5f);
            Solid(-85, 518, -15, 630);
            // The church at the top with its two bell towers.
            var front = EuroTex.Stucco("#EADFCB");
            k.Block(front, P(-50, 15.5f, 660), new Vector3(34, 20, 22), 0, 0.5f);
            k.Gable(front, front, P(-50, 35.5f, 660), 22, 34, 6, 90, 0.3f, 0.5f);
            foreach (var tx in new[] { -72f, -28f }) { k.Block(front, P(tx, 15.5f, 652), new Vector3(9, 30, 9), 0, 0.5f); k.Cyl(lead, P(tx, 45.5f, 652), 5.2f, 6, 4, true, 0.5f, 0.2f); k.Block(dark, P(tx, 38, 647.4f), new Vector3(3, 4.5f, 0.2f), 0, 0.5f); }
            Solid(-80, 645, -20, 675);
            k.Block(Shapes.Mat(Shapes.Hex("#C9A98A"), 0.2f), P(-50, 15.5f, 628), new Vector3(1.2f, 14, 1.2f), 0, 0.5f);
            // The little boat fountain at the foot of the steps.
            k.Cyl(travertine, P(-50, 0, 510), 6, 0.7f, 16, false);
            k.Disc(water, P(-50, 0.55f, 510), 5.6f, 16, 0.25f);
            k.Box(travertine, P(-50, 0.9f, 510), new Vector3(7, 1.4f, 2.6f), 0, 0.5f);
            Solid(-56, 504, -44, 516);
            for (int f = 0; f < 18; f++) k.Box(Shapes.Mat(Shapes.Hex(f % 3 == 0 ? "#E05A8A" : f % 3 == 1 ? "#F2C14E" : "#E8E4F0"), 0.1f), P(-78 + f * 1.6f + (f > 8 ? 25 : 0), 4.6f + (f % 4) * 0.42f, 530 + (f % 4) * 2.2f), new Vector3(1.2f, 0.5f, 0.8f), 0, 0.5f);
        }

        static void Basilica()
        {
            float cx = 650, cz = 245;
            var k = K(cx, cz);
            k.Ground(slabs, L.R(503, 103, 797, 497), 0.012f, 0.5f);
            // The oval piazza's two arms of columns, four deep, open to the south.
            float rx = 118, rz = 92;
            foreach (var (a0, a1) in new[] { (100f, 250f), (-70f, 80f) })
                for (float a = a0; a <= a1; a += 2.6f)
                {
                    float r = a * Mathf.Deg2Rad;
                    for (int row = 0; row < 3; row++)
                    {
                        float sx = rx + row * 4, sz = rz + row * 4;
                        var at = P(cx + Mathf.Cos(r) * sx, 0, cz + Mathf.Sin(r) * sz);
                        var kk = K(cx + Mathf.Cos(r) * sx, cz + Mathf.Sin(r) * sz);
                        kk.Cyl(travertine, at, 0.75f, 12, 10, false);
                        var lp = at - new Vector3(L.Origin.x, 0, L.Origin.y);
                        Solid(lp.x - 0.8f, lp.z - 0.8f, lp.x + 0.8f, lp.z + 0.8f);
                    }
                    if (((int)(a * 10)) % 3 == 0)
                    {
                        var st = P(cx + Mathf.Cos(r) * (rx + 4), 14.2f, cz + Mathf.Sin(r) * (rz + 4));
                        K(cx + Mathf.Cos(r) * rx, cz + Mathf.Sin(r) * rz).Cyl(marble, st, 0.4f, 2.2f, 8);
                    }
                }
            // The roof beam over the columns (in segments, around each arm).
            foreach (var (a0, a1) in new[] { (100f, 250f), (-70f, 80f) })
                for (float a = a0; a < a1; a += 5)
                {
                    float r0 = a * Mathf.Deg2Rad, r1 = Mathf.Min(a + 5, a1) * Mathf.Deg2Rad;
                    var p0 = new Vector2(cx + Mathf.Cos(r0) * (rx + 4), cz + Mathf.Sin(r0) * (rz + 4)); var p1 = new Vector2(cx + Mathf.Cos(r1) * (rx + 4), cz + Mathf.Sin(r1) * (rz + 4));
                    var mid = (p0 + p1) / 2; float len = (p1 - p0).magnitude;
                    K(mid.x, mid.y).Box(travertine, P(mid.x, 13.1f, mid.y), new Vector3(len + 0.4f, 2.2f, 10.5f), Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg - 90, 0.5f);
                }
            Fountain(K(cx, cz), P(cx, cz), 3.5f, true);
            Fountain(K(cx - 55, cz), P(cx - 55, cz), 6, false);
            Fountain(K(cx + 55, cz), P(cx + 55, cz), 6, false);
            // The basilica: a giant column front, the long nave and the great dome.
            var face = EuroTex.Stone("#E2D6BE");
            k.Block(travertine, P(cx, 0, 368), new Vector3(120, 1.6f, 14), 0, 0.5f);
            k.Block(face, P(cx, 0, 385), new Vector3(118, 44, 10), 0, 0.5f);
            for (int c = 0; c < 8; c++) k.Cyl(face, P(cx - 49 + c * 14, 1.6f, 379), 1.5f, 33, 14);
            k.Block(face, P(cx, 34.6f, 379), new Vector3(118, 4, 3), 0, 0.5f);
            k.Gable(face, face, P(cx, 44, 385), 10, 40, 7, 90, 0.3f, 0.5f);
            for (int s = 0; s < 13; s++) k.Cyl(marble, P(cx - 54 + s * 9, 44, 380.5f), 0.5f, 4.2f, 8);
            k.Block(EuroTex.Stucco("#D8CDB6"), P(cx, 0, 438), new Vector3(100, 38, 96), 0, 0.5f);
            Solid(cx - 60, 361, cx + 60, 490);
            var dp = P(cx, 38, 445);
            k.Cyl(face, dp, 26, 16, 32, false);
            for (int c = 0; c < 16; c++) { float a = Mathf.PI * 2 * c / 16; k.Cyl(face, dp + new Vector3(Mathf.Cos(a) * 26.6f, 0, Mathf.Sin(a) * 26.6f), 0.9f, 16, 8); }
            k.Cyl(face, dp + Vector3.up * 16, 27, 2.2f, 32, false);
            k.Dome(Shapes.Mat(Shapes.Hex("#7C8E95"), 0.35f), dp + Vector3.up * 18, 26, 30, 32, 8);
            for (int rib = 0; rib < 16; rib++)
            {
                float a = Mathf.PI * 2 * rib / 16;
                for (int j = 0; j < 7; j++)
                {
                    float p0 = j * Mathf.PI / 2 / 8, p1 = (j + 1) * Mathf.PI / 2 / 8;
                    var dA = dp + Vector3.up * 18 + new Vector3(Mathf.Cos(a) * Mathf.Cos(p0) * 26.2f, Mathf.Sin(p0) * 30.2f, Mathf.Sin(a) * Mathf.Cos(p0) * 26.2f);
                    var dB = dp + Vector3.up * 18 + new Vector3(Mathf.Cos(a) * Mathf.Cos(p1) * 26.2f, Mathf.Sin(p1) * 30.2f, Mathf.Sin(a) * Mathf.Cos(p1) * 26.2f);
                    k.Tube(travertine, dA, dB, 0.45f, 5, false);
                }
            }
            k.Cyl(face, dp + Vector3.up * 47, 4, 8, 16, true);
            k.Dome(lead, dp + Vector3.up * 55, 4, 4, 12, 3);
            k.Box(Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f), dp + Vector3.up * 61, new Vector3(0.4f, 3.2f, 0.4f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f), dp + Vector3.up * 61.8f, new Vector3(1.8f, 0.4f, 0.4f), 0, 0.5f);
            for (int t = 0; t < 8; t++) Lamp(k, P(cx - 80 + t * 23, 130));
        }

        static void Villa()
        {
            var k = K(180, 950);
            k.Ground(lawn, L.R(3, 803, 352, 1097), 0.012f, 0.08f);
            k.Ground(gravel, L.R(170, 803, 190, 1097), 0.02f, 0.2f);
            k.Ground(gravel, L.R(3, 940, 352, 956), 0.02f, 0.2f);
            // The lake with its little temple.
            L.Water.Add(L.R(240, 980, 330, 1060));
            k.Ground(water, L.R(240, 980, 330, 1060), -0.4f, 0.25f);
            k.Box(travertine, P(285, -0.1f, 979.6f), new Vector3(91, 0.6f, 0.8f), 0, 0.5f);
            k.Box(travertine, P(285, -0.1f, 1060.4f), new Vector3(91, 0.6f, 0.8f), 0, 0.5f);
            k.Box(travertine, P(239.6f, -0.1f, 1020), new Vector3(0.8f, 0.6f, 81), 0, 0.5f);
            k.Box(travertine, P(330.4f, -0.1f, 1020), new Vector3(0.8f, 0.6f, 81), 0, 0.5f);
            var tp = P(285, 0.2f, 1020);
            k.Cyl(travertine, tp - Vector3.up * 0.6f, 8, 1.0f, 20);
            for (int c = 0; c < 10; c++) { float a = Mathf.PI * 2 * c / 10; k.Cyl(marble, tp + new Vector3(Mathf.Cos(a) * 6.5f, 0.4f, Mathf.Sin(a) * 6.5f), 0.4f, 6, 8); }
            k.Cyl(marble, tp + Vector3.up * 6.4f, 7.2f, 0.8f, 20);
            k.Dome(lead, tp + Vector3.up * 7.2f, 7, 3.6f, 20, 4);
            for (int t = 0; t < 70; t++)
            {
                float x = R(10, 345), z = R(810, 1090);
                if (x > 232 && x < 338 && z > 972 && z < 1068) continue;
                if (Mathf.Abs(x - 180) < 12 || Mathf.Abs(z - 948) < 10) continue;
                UmbrellaPine(K(x, z), P(x, z), R(0.85f, 1.25f));
                Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f);
            }
            for (int t = 0; t < 16; t++) Lamp(k, P(166, 810 + t * 18));
            for (int b = 0; b < 8; b++) { var at = P(196, 830 + b * 30); k.Block(Look.Wood("#7A5A3C"), at, new Vector3(0.5f, 0.45f, 1.8f), 0, 0.5f); }
        }

        static void Station()
        {
            var k = K(900, -700);
            k.Ground(concrete, L.R(703, -797, 1097, -603), 0.012f, 0.2f);
            var face = EuroTex.Stone("#D6CFC2");
            k.Block(face, P(900, 0, -622), new Vector3(300, 15, 30), 0, 0.5f);
            k.Box(glass, P(900, 7.5f, -606.9f), new Vector3(296, 4, 0.2f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#2B313A"), 0.4f), P(900, 15.4f, -606), new Vector3(304, 0.8f, 6), 0, 0.5f);
            Solid(750, -637, 1050, -607);
            Jet.Letters(L.Root, P(900, 12.4f, -606.6f), 0, "STAZIONE CENTRALE", "#1C2A44", 60, 3.2f);
            // Platforms, rails and a long train waiting.
            for (int p = 0; p < 4; p++)
            {
                float z = -660 - p * 34;
                k.Block(concrete, P(900, 0, z), new Vector3(300, 0.9f, 8), 0, 0.2f);
                k.Box(steel, P(900, 6, z), new Vector3(300, 0.3f, 10), 0, 0.5f);
                for (int c = 0; c < 10; c++) k.Cyl(steel, P(760 + c * 32, 0.9f, z), 0.2f, 5.2f, 6);
                foreach (var dz in new[] { -9f, -20f })
                {
                    k.Box(steel, P(900, 0.1f, z + dz - 0.75f), new Vector3(300, 0.16f, 0.1f), 0, 0.5f);
                    k.Box(steel, P(900, 0.1f, z + dz + 0.75f), new Vector3(300, 0.16f, 0.1f), 0, 0.5f);
                }
            }
            Solid(703, -797, 1097, -640);
            var trainBody = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.6f); var trainStripe = Shapes.Mat(Shapes.Hex("#0F6E66"), 0.4f);
            for (int car = 0; car < 9; car++)
            {
                var at = P(780 + car * 26.5f, 0.5f, -669);
                k.Block(trainBody, at, new Vector3(26, 3.6f, 3), 0, 0.5f);
                k.Box(trainStripe, at + new Vector3(0, 1.2f, 0), new Vector3(26.05f, 0.5f, 3.05f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#9FC3D6")), at + new Vector3(0, 2.4f, 0), new Vector3(25, 0.8f, 3.06f), 0, 0.5f);
            }
            for (int t = 0; t < 12; t++) Lamp(k, P(760 + t * 26, -598));
        }

        // ---------- Aurelia International ----------

        static void Airport()
        {
            var k = K(-2150, -1100);
            var tarmac = Look.Asphalt();
            // Runway with numbers, threshold bars and a center line; the taxiway and apron.
            k.Ground(tarmac, L.R(-2760, -1272.5f, -1640, -1227.5f), 0.015f, 0.25f);
            for (float x = -2690; x < -1710; x += 30) k.Box(white, P(x, 0.03f, -1250), new Vector3(15, 0.01f, 0.6f), 0, 0.5f, true);
            for (int b = 0; b < 8; b++) { k.Box(white, P(-2740, 0.03f, -1268 + b * 4.6f + 2), new Vector3(16, 0.01f, 1.8f), 0, 0.5f, true); k.Box(white, P(-1660, 0.03f, -1268 + b * 4.6f + 2), new Vector3(16, 0.01f, 1.8f), 0, 0.5f, true); }
            for (float x = -2750; x <= -1650; x += 30) { k.Box(lamp, P(x, 0.2f, -1273.5f), new Vector3(0.3f, 0.3f, 0.3f), 0, 0.5f); k.Box(lamp, P(x, 0.2f, -1226.5f), new Vector3(0.3f, 0.3f, 0.3f), 0, 0.5f); }
            k.Ground(tarmac, L.R(-2700, -1212, -1700, -1194), 0.014f, 0.25f);
            for (float x = -2690; x < -1710; x += 8) k.Box(Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f), P(x, 0.025f, -1203), new Vector3(4, 0.01f, 0.3f), 0, 0.5f, true);
            k.Ground(concrete, L.R(-2380, -1194, -1920, -1086), 0.013f, 0.1f);
            // The terminal: a long glass hall under a wave roof, gates on the airside.
            float tx0 = -2300, tx1 = -2000, tz0 = -1086, tz1 = -1020;
            k.Block(EuroTex.Stone("#E6DCCB"), P(-2150, 0, (tz0 + tz1) / 2), new Vector3(tx1 - tx0, 1.2f, tz1 - tz0), 0, 0.5f);
            k.Box(glass, P(-2150, 7.2f, tz1 - 0.2f), new Vector3(tx1 - tx0, 12, 0.2f), 0, 0.2f);
            k.Box(glass, P(-2150, 7.2f, tz0 + 0.2f), new Vector3(tx1 - tx0, 12, 0.2f), 0, 0.2f);
            k.Box(EuroTex.Stone("#E6DCCB"), P(tx0, 7, (tz0 + tz1) / 2), new Vector3(1, 14, tz1 - tz0), 0, 0.5f);
            k.Box(EuroTex.Stone("#E6DCCB"), P(tx1, 7, (tz0 + tz1) / 2), new Vector3(1, 14, tz1 - tz0), 0, 0.5f);
            for (float x = tx0; x <= tx1; x += 5) { k.Box(steel, P(x, 7.2f, tz1 - 0.1f), new Vector3(0.22f, 12, 0.3f), 0, 0.5f); k.Box(steel, P(x, 7.2f, tz0 + 0.1f), new Vector3(0.22f, 12, 0.3f), 0, 0.5f); }
            for (int seg = 0; seg < 10; seg++)
            {
                float x = tx0 + 15 + seg * 30;
                k.Gable(Shapes.Mat(Shapes.Hex("#E9EBEE"), 0.5f), null, P(x, 13.2f, (tz0 + tz1) / 2), 30, tz1 - tz0 + 8, 2.4f, 0, 1.2f, 0.2f);
            }
            k.Box(Shapes.Mat(Shapes.Hex("#E9EBEE"), 0.5f), P(-2150, 13.2f, (tz0 + tz1) / 2), new Vector3(tx1 - tx0, 0.4f, tz1 - tz0), 0, 0.5f);
            Solid(tx0 - 0.5f, tz0, tx1 + 0.5f, tz1);
            Jet.Letters(L.Root, P(-2150, 15.6f, tz1 + 0.6f), 0, "AURELIA INTERNATIONAL", "#0F6E66", 90, 4);
            Jet.Letters(L.Root, P(-2150, 10.6f, tz1 + 0.3f), 0, "PARTENZE · ARRIVI", "#1C2A44", 40, 1.6f);
            // The doors and the canopy over the curb.
            k.Box(Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), P(-2150, 1.6f, tz1 + 0.05f), new Vector3(5, 3, 0.1f), 0, 0.5f);
            k.Box(steel, P(-2150, 5.6f, tz1 + 5), new Vector3(tx1 - tx0 - 20, 0.35f, 10), 0, 0.5f);
            for (float x = tx0 + 15; x < tx1 - 10; x += 22) k.Cyl(steel, P(x, 0, tz1 + 9.4f), 0.22f, 5.6f, 8);
            // Sidewalk, curb road, parking.
            k.Box(slabs, P(-2150, 0.05f, -1013), new Vector3(tx1 - tx0 + 60, 0.1f, 14), 0, 0.5f);
            k.Ground(tarmac, L.R(-2420, -1006, -1880, -994), 0.014f, 0.25f);
            L.Roads.Add(L.R(-2420, -1006, -1880, -994));
            k.Ground(tarmac, L.R(-2400, -990, -1900, -930), 0.013f, 0.25f);
            L.Parking.Add(L.R(-2400, -990, -1900, -930));
            for (float x = -2395; x < -1905; x += 3.2f) { k.Box(white, P(x, 0.03f, -976), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); k.Box(white, P(x, 0.03f, -944), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); }
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.6f) ParkedCar(K(-2394 + c * 7, -976), P(-2393.4f + c * 7, -976.2f), 0);
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.5f) ParkedCar(K(-2394 + c * 7, -944), P(-2393.4f + c * 7, -944.2f), 180);
            for (int t = 0; t < 3; t++) TaxiCar(k, P(-2100 + t * 7, -1001.5f));
            // The rental kiosk.
            k.Block(Shapes.Mat(Shapes.Hex("#0F6E66"), 0.4f), P(-2205, 0.1f, -1014.4f), new Vector3(3, 1.1f, 0.9f), 0, 0.5f);
            k.Box(Shapes.Glow(Shapes.Hex("#F2C230")), P(-2205, 2.4f, -1014.4f), new Vector3(2.8f, 0.6f, 0.2f), 0, 0.5f);
            k.Cyl(steel, P(-2205, 0.1f, -1014.4f), 0.06f, 2.1f, 6, false);
            Jet.Letters(L.Root, P(-2205, 2.4f, -1014.25f), 0, "AUTONOLEGGIO · CAR RENTAL", "#1C2A44", 2.8f, 0.4f);
            // Airside fence, control tower, hangars, the jets at the gates.
            Solid(-2420, -1090, tx0, -1086); Solid(tx1, -1090, -1880, -1086);
            for (float x = -2420; x < -1880; x += 3) { if (x > tx0 && x < tx1) continue; k.Box(steel, P(x, 1.2f, -1088), new Vector3(0.08f, 2.4f, 0.08f), 0, 0.5f); }
            k.Box(Shapes.Mat(Shapes.Hex("#AAB3BC"), 0.4f), P(-2420 + 270, 1.2f, -1088), new Vector3(540, 2.2f, 0.03f), 0, 0.5f);
            var tw = P(-1880, 0, -1120);
            k.Cyl(EuroTex.Stone("#E6DCCB"), tw, 4, 34, 16);
            k.Cyl(glass, tw + Vector3.up * 34, 6.5f, 5, 16, false, 0.5f, 7.2f);
            k.Cyl(Shapes.Mat(Shapes.Hex("#2B313A"), 0.4f), tw + Vector3.up * 39, 7.4f, 1.2f, 16, true);
            Solid(-1885, -1125, -1875, -1115);
            for (int h = 0; h < 2; h++)
            {
                float hx = -2560 + h * 90;
                k.Block(Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.5f), P(hx, 0, -1150), new Vector3(70, 18, 50), 0, 0.5f);
                k.Box(Shapes.Mat(Shapes.Hex("#5E6670"), 0.5f), P(hx, 8, -1175.1f), new Vector3(60, 16, 0.2f), 0, 0.5f);
            }
            var lv = new[] { Jet.AureliaAir, Jet.MapleAir, Jet.AureliaAir, Jet.Nordvind, Jet.Skyline };
            for (int g = 0; g < 5; g++)
            {
                var jet = Jet.Build(L.Tile(P(-2270 + g * 60, -1130)), lv[g], P(-2270 + g * 60, -1132), 0);
                jet.GearDown(true);
            }
            // Cypress rows down the airport road into town.
            k.Ground(tarmac, L.R(-2157, -994, -2143, -600), 0.014f, 0.25f);
            k.Ground(tarmac, L.R(-2157, -607, X0, -593), 0.014f, 0.25f);
            L.Roads.Add(L.R(-2157, -994, -2143, -600)); L.Roads.Add(L.R(-2157, -607, X0, -593));
            for (float z = -980; z < -610; z += 14) { Cypress(K(-2163, z), P(-2163, z)); Cypress(K(-2137, z), P(-2137, z)); }
            for (float x = -2130; x < X0 - 10; x += 14) { Cypress(K(x, -613), P(x, -613)); Cypress(K(x, -587), P(x, -587)); }
            for (float z = -980; z < -610; z += 3.5f) for (float x = -2163; x <= -2137; x += 26) Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
        }

        static void TaxiCar(Kit k, Vector3 at)
        {
            var body = Shapes.Mat(Shapes.Hex("#F4F5F7"), 0.6f);
            k.Box(body, at + new Vector3(0, 0.6f, 0), new Vector3(4.4f, 0.7f, 1.8f), 0, 0.5f);
            k.Box(body, at + new Vector3(-0.2f, 1.2f, 0), new Vector3(2.4f, 0.6f, 1.6f), 0, 0.5f);
            k.Box(glass, at + new Vector3(-0.2f, 1.2f, 0), new Vector3(2.2f, 0.45f, 1.62f), 0, 0.5f, false);
            k.Box(Shapes.Glow(Shapes.Hex("#F2C230")), at + new Vector3(-0.2f, 1.6f, 0), new Vector3(0.6f, 0.2f, 0.3f), 0, 0.5f);
            foreach (var w in new[] { new Vector3(1.4f, 0.32f, 0.85f), new Vector3(1.4f, 0.32f, -0.85f), new Vector3(-1.4f, 0.32f, 0.85f), new Vector3(-1.4f, 0.32f, -0.85f) })
                k.Box(dark, at + w, new Vector3(0.64f, 0.64f, 0.24f), 0, 0.5f);
        }

        // ---------- Countryside ----------

        static void Country()
        {
            // Vineyards, umbrella pine clumps, farmhouses with tile roofs.
            for (int f = 0; f < 38; f++)
            {
                float x = R(-2900, 2900), z = R(-1450, 1450);
                if (x > X0 - 60 && x < X1 + 60 && z > Z0 - 60 && z < Z1 + 60) continue;
                if (x < -1600 && z < -880) continue;   // the airport
                if (Mathf.Abs(x + 2150) < 30 && z < -580) continue;
                if (Mathf.Abs(z + 600) < 30 && x < X0) continue;
                if (OwnGround(x, z) || OwnGround(x - 70, z - 70) || OwnGround(x + 70, z + 70)) continue;
                int kind = f % 3;
                if (kind == 0)
                {
                    float w = R(60, 140), d = R(40, 90);
                    var kk = K(x, z);
                    kk.Ground(Look.Dirt(1), L.R(x - w / 2, z - d / 2, x + w / 2, z + d / 2), 0.01f, 0.15f);
                    for (float r = z - d / 2 + 2; r < z + d / 2; r += 3) kk.Block(vine, P(x, 0, r), new Vector3(w - 4, 1.4f, 0.7f), 0, 0.5f);
                }
                else if (kind == 1)
                {
                    for (int t = 0; t < 9; t++) { float px = x + R(-30, 30), pz = z + R(-30, 30); UmbrellaPine(K(px, pz), P(px, pz), R(0.9f, 1.3f)); Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f); }
                }
                else
                {
                    var kk = K(x, z);
                    var wall = EuroTex.Stucco(new[] { "#D9A55B", "#E3B98A", "#CFA27A" }[RI(0, 3)]);
                    kk.Block(wall, P(x, 0, z), new Vector3(16, 7, 10), 0, 0.5f);
                    kk.Hip(roof, P(x, 7, z), 16, 10, 2.4f, 0, 0.6f, 1);
                    kk.Block(wall, P(x + 9, 0, z + 2), new Vector3(6, 10, 6), 0, 0.5f);
                    kk.Hip(roof, P(x + 9, 10, z + 2), 6, 6, 1.6f, 0, 0.5f, 1);
                    Solid(x - 8, z - 5, x + 12, z + 5);
                    for (int t = 0; t < 7; t++) Cypress(kk, P(x - 18 + t * 6, z + 14));
                }
            }
        }

        // ---------- People ----------

        static void People()
        {
            string[] models = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" };
            void Put(float x, float z, float yaw, bool sit)
            {
                var at = P(x, z);
                var a = Avatar.Spawn(L.Tile(at), models[RI(0, models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person");
                a.transform.position = sit ? at + Vector3.up * (0.45f + Sim.SitLift) : at;
                a.transform.rotation = Quaternion.Euler(0, yaw, 0);
                if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
            }
            // Coffee at the cafés, tourists at the fountains and the Arena.
            for (int t = 0; t < 8; t++) Put(-86.65f, -385 + t * 26, 90, true);
            for (int t = 0; t < 6; t++) Put(-13.35f, -379 + t * 39, 270, true);
            for (int t = 0; t < 5; t++) Put(-190.65f, 110 + t * 6, 90, true);
            for (int t = 0; t < 8; t++) Put(-264 + t * 4, 433, 0, false);
            for (int t = 0; t < 4; t++) Put(-50 + R(-8, 8), -250 + R(-14, -11), R(0, 360), false);
            for (int t = 0; t < 5; t++) Put(-500 + R(-6, 6), 214 + R(0, 6), R(0, 360), false);
            for (int t = 0; t < 5; t++) Put(650 + R(-40, 40), 200 + R(-20, 20), R(0, 360), false);
            for (int t = 0; t < 4; t++) Put(-2170 + t * 6, -1010, 180, false);
            // People out walking: up and down the avenues, the piazzas and the fondamenta.
            foreach (var (pa, pb) in Strolls)
            {
                int count = Mathf.Clamp(Mathf.RoundToInt((pb - pa).magnitude / 70), 2, 9);
                for (int c = 0; c < count; c++)
                {
                    float f = (c + (float)rnd.NextDouble() * 0.6f) / count;
                    var at = Vector3.Lerp(pa, pb, f);
                    var a = Avatar.Spawn(L.Tile(at), models[RI(0, models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person");
                    var w = a.gameObject.AddComponent<Stroller>();
                    float off = R(-1.2f, 1.2f);
                    var side = Vector3.Cross(Vector3.up, (pb - pa).normalized) * off;
                    w.Set(a, pa + side, pb + side, f, rnd.NextDouble() < 0.5, R(1.05f, 1.45f));
                }
            }
        }
    }
}
