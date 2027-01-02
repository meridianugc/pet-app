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
            if (!kits.TryGetValue(key, out var k)) { k = new Kit { Chart = true }; kits[key] = k; }
            return k;
        }

        static void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));
        static bool Reserved(Rect r) { foreach (var q in reserved) if (q.Overlaps(r)) return true; return false; }

        // Materials.
        static Material cobble, slabs, asphalt, lawn, grass, stone, travertine, brick, roof, water, white, dark, glass, steel, lamp, bark, pine, cypress, vine, sand, concrete, marble, lead, gravel;

        public static IEnumerator Build(Abroad.Land land)
        {
            L = land; Kit.Laid = EuroCity.AutoYards ? new List<(Material, Rect, float)>() : null;
            rnd = new System.Random(1953);
            kits.Clear(); reserved.Clear();
            cobble = EuroTex.Cobble(); slabs = EuroTex.Slabs(); asphalt = Look.Asphalt(); lawn = Look.Lawn(1);
            grass = Surf.Get("grass", "#9FA05A", 1, true);
            stone = EuroTex.Stone(); travertine = EuroTex.Stone("#DCCFB4"); brick = EuroTex.Brick(); roof = EuroTex.RoofTile(); water = EuroTex.Water("#3F7E7C");
            white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f); dark = Shapes.Mat(Shapes.Hex("#2B2723"), 0.3f);
            glass = Shapes.Mat(Shapes.Hex("#8FB4C8"), 0.92f); steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.7f);
            lamp = Shapes.Glow(Shapes.Hex("#FFD99A")); bark = Shapes.Mat(Shapes.Hex("#6B5443"), 0.1f);
            pine = Shapes.Mat(Shapes.Hex("#4E6B3A"), 0.08f); cypress = Shapes.Mat(Shapes.Hex("#2F4A2C"), 0.08f); vine = Shapes.Mat(Shapes.Hex("#5F7F3A"), 0.08f);
            sand = Surf.Get("sand", "#D9C29A", 1, true); concrete = Look.Concrete(1); marble = Surf.Get("marble", "#EEEAE2", 1, false);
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
            yield return Coast();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            yield return Hills();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            yield return Laguna();
            SantaLucia(); yield return Railway();
            yield return Town.EuroRoads(L, K, Height, RoadLook());
            yield return Country(); RoadSigns();
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            LifeSpots(); yield return null;
            yield return new Roma().Work(L);     // dresses the squares; what's behind the big doors
            People(); yield return null;
            Town.FenceLand(L, K, 0); yield return null;

            // Meshes, a few tiles a frame.
            yield return Abroad.FlushKits(L, kits, "Aurelia");
            yield return AbroadFar.Build(L, (x, z) =>
            {
                float h = Height(x, z);
                if (x > RiverW && x < RiverE && z > Z0 - 20 && z < Z1 + 20) return (water, -3.2f);
                if (L.OnWater(new Vector2(L.Origin.x + x, L.Origin.y + z))) return (water, Mathf.Min(h, Town.OceanY));
                return (x > X0 - 20 && x < X1 + 20 && z > Z0 - 20 && z < Z1 + 20 ? cobble : grass, h);
            });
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
            reserved.Add(Rect.MinMaxRect(700, -800, 1100, -600));  // Roma Termini
            for (int i = 0; i < reserved.Count; i++) { var r = reserved[i]; reserved[i] = Rect.MinMaxRect(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3); }

            L.Districts.Add((L.R(-2990, -1450, -1400, -800), "Rome International"));
            L.Districts.Add((L.R(-700, -500, 355, 700), "Centro Storico"));
            L.Districts.Add((L.R(445, -1300, 1300, 1100), "Oltrefiume"));
            L.Districts.Add((L.R(-1300, 700, 355, 1100), "Monti"));
            L.Districts.Add((L.R(-1300, -1300, 355, -500), "Testaccio"));
            L.Districts.Add((L.R(-1300, -500, -700, 700), "Esquilino"));
            L.Districts.Add((L.R(-3000, -1500, 3000, 1500), "Campagna Romana"));

            PlanRail();
            Color town = Shapes.Hex("#EADFCB"), yard = Shapes.Hex("#CFD3D9"), park = Shapes.Hex("#93BC74"), sand = Shapes.Hex("#EBDDB4");
            L.Map.Add((L.R(X0 - 20, Z0 - 20, X1 + 20, Z1 + 20), town, 1)); L.Map.Add((L.R(3, 803, 350, 1097), park, 2)); L.Map.Add((L.R(-2700, 200, -2570, 1000), sand, 1));
            L.Map.Add((L.R(-2380, -1194, -1920, -1086), yard, 2)); L.Map.Add((L.R(Town.EuroRun0 + 80, -1212, Town.EuroRun1 - 80, -1194), yard, 2));
            L.Height = Height;
            L.RunwayA = P(Town.EuroRun0 + 80, -1250); L.RunwayB = P(Town.EuroRun1 - 80, -1250);
            L.Door = P(-2150, -1019.8f); L.DoorStand = P(-2150, -1018.4f);
            L.Arrive = P(-2150, -1011); L.ArriveYaw = 0;
            L.Taxi = P(-2100, -1001.5f); L.Rental = P(-2205, -1013);
            L.Hours = 9 + 40 / 60f;
            L.Spots.Add(("Rome International", P(-2150, -1011), 0));
            L.Spots.Add(("The Arena", P(-500, 196), 0));
            L.Spots.Add(("Foro Aurelio", P(-396, 100), 270));
            L.Spots.Add(("La Rotonda", P(-150, 128), 180));
            L.Spots.Add(("Piazza Lunga", P(-50, -210), 180));
            L.Spots.Add(("Fontana dei Sogni", P(-250, 410), 0));
            L.Spots.Add(("The Scalinata", P(-50, 498), 0));
            L.Spots.Add(("San Aurelio", P(650, 120), 0));
            L.Spots.Add(("Villa Borghi", P(180, 796), 0));
            L.Spots.Add(("Roma Termini", P(900, -596), 180));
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
                        // The river is left open; it runs well below the streets.
                        var bed = L.R(RiverW, zs[0], RiverE, zs[zs.Count - 1]);
                        if (!bed.Overlaps(inner)) k.Ground(cobble, inner, 0, 0.5f);
                        else
                        {
                            float b0 = Mathf.Max(inner.yMin, bed.yMin), b1 = Mathf.Min(inner.yMax, bed.yMax);
                            if (inner.xMin < bed.xMin) k.Ground(cobble, Rect.MinMaxRect(inner.xMin, inner.yMin, bed.xMin, inner.yMax), 0, 0.5f);
                            if (inner.xMax > bed.xMax) k.Ground(cobble, Rect.MinMaxRect(bed.xMax, inner.yMin, inner.xMax, inner.yMax), 0, 0.5f);
                            float m0 = Mathf.Max(inner.xMin, bed.xMin), m1 = Mathf.Min(inner.xMax, bed.xMax);
                            if (b0 > inner.yMin) k.Ground(cobble, Rect.MinMaxRect(m0, inner.yMin, m1, b0), 0, 0.5f);
                            if (b1 < inner.yMax) k.Ground(cobble, Rect.MinMaxRect(m0, b1, m1, inner.yMax), 0, 0.5f);
                        }
                        // The grass around the city's edge in the same tile.
                        if (inner.xMin > r.xMin) k.Ground(grass, Rect.MinMaxRect(r.xMin, r.yMin, inner.xMin, r.yMax), 0, 0.1f);
                        if (inner.xMax < r.xMax) k.Ground(grass, Rect.MinMaxRect(inner.xMax, r.yMin, r.xMax, r.yMax), 0, 0.1f);
                        if (inner.yMin > r.yMin) k.Ground(grass, Rect.MinMaxRect(inner.xMin, r.yMin, inner.xMax, inner.yMin), 0, 0.1f);
                        if (inner.yMax < r.yMax) k.Ground(grass, Rect.MinMaxRect(inner.xMin, inner.yMax, inner.xMax, r.yMax), 0, 0.1f);
                    }
                    else k.Ground(grass, r, 0, 0.1f);
                }
            // A dry stone wall all the way around the country (the edge of the world).
            L.Edges();
        }

        static void Streets()
        {
            // Avenues get asphalt with a dashed line; every street gets lamps; parked cars on the narrow ones.
            for (int i = 0; i < xs.Count; i++)
            {
                float x = xs[i], w = StreetW(x);
                L.Roads.Add(L.R(x - w / 2, Z0, x + w / 2, Z1));
                if (w >= 12) Strip(L.R(x - w / 2 + 1.5f, Z0, x + w / 2 - 1.5f, Z1), true);
                Town.EuroStreet(L, ViaUp[i % ViaUp.Length], w >= 12 ? w - 3 : 5.8f, w > 12, new Vector2(x, Z0), new Vector2(x, Z1), reserved);
            }
            for (int i = 0; i < zs.Count; i++)
            {
                float z = zs[i], w = StreetW(z);
                L.Roads.Add(L.R(X0, z - w / 2, X1, z + w / 2));
                if (w >= 12) Strip(L.R(X0, z - w / 2 + 1.5f, X1, z + w / 2 - 1.5f), false);
                Town.EuroStreet(L, ViaAcross[i % ViaAcross.Length], w >= 12 ? w - 3 : 5.8f, w > 12, new Vector2(X0, z), new Vector2(X1, z), reserved);
            }
            CountryRoads();
        }

        static readonly string[] ViaUp = { "Via dei Cedri", "Via Labica", "Via Merula", "Via Cavalli", "Viale Esquilino", "Via Panisperna", "Via dei Serpenti", "Via Baccina", "Via dell'Arena", "Via Cavour", "Via Condotta", "Via del Corso", "Via della Rotonda", "Corso Aurelio", "Via Giulia", "Via dei Coronari", "Via Margutta", "Lungofiume Ovest", "Lungofiume Est", "Via della Lungara", "Via Garibaldi", "Via San Aurelio", "Viale Oltrefiume", "Via dei Conciatori", "Via Ottavia", "Via Cola", "Via Lepanto", "Via Fabio", "Via Marcello" };
        static readonly string[] ViaAcross = { "Via Ostiense", "Viale Testaccio", "Via Marmorata", "Via Galvani", "Via Zabaglia", "Viale Aventino", "Via dei Cerchi", "Via Appia", "Via del Circo", "Corso Vittoria", "Via dei Giubbonari", "Via Arenula", "Via dei Fori", "Via Nazionale", "Via del Tritone", "Via dei Condotti", "Via della Croce", "Viale Borghi", "Via Flaminia", "Via Pinciana", "Via Salaria", "Viale Regina", "Via Nomentana", "Via dei Monti", "Via Aniene" };

        /// The roads out of town: to the airport, the coast, the hills and the lagoon.
        static void CountryRoads()
        {
            Abroad.Way Road(string name, int kind, float w, bool main, params float[] xz)
            {
                var p = new Vector2[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
                return Town.EuroRoad(L, name, kind, w, main, p);
            }
            const int C = Town.WayCountry, G = Town.WayGravel;
            Road("Via Aurelia Nuova", C, 12, true, -2150, -1000, -2150, -600, X0, -600);
            Road("Viale dell'Aeroporto", Town.WayStreet, 12, false, -2410, -1000, -1890, -1000);
            Road("Via dei Parcheggi", C, 7.4f, false, -2410, -1000, -2410, -918, -1890, -918, -1890, -1000);
            Road("Strada Costiera", C, 9, true, X0, 300, CliffTop + 20, 300);
            Road("Strada dei Limoni", C, 7, false, -1720, 300, -1715, 700, -1722, 1100, X0, 1100);
            Road("Strada del Vino", C, 9, true, X1, 600, 2300, 600); Road("Salita di Montecielo", C, 8, false, 2300, 600, 2300, 926);
            Road("Ponte della Laguna", C, 9, true, X1, -300, 1400, -300); Road("Ponte della Laguna", Town.WayStreet, 9, true, 1399, -300, 1798, -300).Lift = 0.12f;
            Road("Via dei Pini", C, 7.4f, false, -1700, -600, -1700, -1080, -1660, -1120, X0, -1120);
            Road("Strada Bianca", G, 5, false, X0, -200, -1560, -210, -1700, -420, -1700, -600);
        }

        static Town.EuroRoadLook RoadLook() => new Town.EuroRoadLook
        {
            Asphalt = asphalt, Shoulder = Surf.Get("gravel", "#B5A585", 1, true) ?? gravel, Line = white, Gravel = Surf.Get("gravel", "#D2C19B", 1, true) ?? gravel, Snow = gravel,
            Post = white, Glint = Shapes.Mat(Shapes.Hex("#B8342B"), 0.6f), Pole = Look.Wood("#7A6650"), Wire = dark, Sign = steel, Board = "#1F5FA8", Ink = "#F6F7F9",
        };

        /// An asphalt avenue strip (world rect) (EuroRoads paints its lines).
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
            }
        }

        static void River()
        {
            // Water below the stone embankments, cut by a bridge at every street.
            foreach (var (z, e) in new[] { (zs[0], -1), (zs[zs.Count - 1], 1) }) K(400, z).Box(stone, P(400, -1.65f, z + e * 0.6f), new Vector3(RiverE - RiverW, 3.3f, 1.2f), 0, 0.5f);
            for (int j = 0; j + 1 < zs.Count; j++)
            {
                float za = zs[j] + StreetW(zs[j]) / 2, zb = zs[j + 1] - StreetW(zs[j + 1]) / 2;
                L.Water.Add(L.R(RiverW, za, RiverE, zb));
                var k = K(400, (za + zb) / 2);
                k.Ground(water, L.R(RiverW, zs[j], RiverE, zs[j + 1]), -3.2f, 0.25f);   // on under the bridges
                foreach (var (x, s) in new[] { (RiverW, 1), (RiverE, -1) })
                {
                    // The embankment leans back, with a towpath at its foot, a band of stone and a balustrade.
                    k.Box(stone, P(x - s * 0.6f, -1.6f, (za + zb) / 2), new Vector3(1.2f, 3.4f, zb - za), 0, 0.5f);
                    k.Box(travertine, P(x + s * 0.12f, -0.3f, (za + zb) / 2), new Vector3(0.3f, 0.34f, zb - za), 0, 0.5f, true, true);
                    k.Box(stone, P(x + s * 1.2f, -2.95f, (za + zb) / 2), new Vector3(2.4f, 0.7f, zb - za), 0, 0.5f);
                    for (float z = za + 5; z < zb; z += 11) k.Box(travertine, P(x + s * 0.1f, -1.7f, z), new Vector3(0.35f, 3.0f, 1.1f), 0, 0.5f);
                    Town.EuroRailing(L, travertine, P(x - s * 0.4f, za + 0.2f), P(x - s * 0.4f, zb - 0.2f), 1.0f);
                }
                for (float z = za + 8; z < zb - 4; z += 16) { Plane(K(347.7f, z), P(347.7f, z)); Plane(K(452.3f, z), P(452.3f, z)); }
                for (float z = za + 16; z < zb - 4; z += 32) { Town.EuroBenchAt(L, P(349.6f, z), 90, false); Town.EuroBenchAt(L, P(450.4f, z), 270, false); }
            }
            for (int j = 0; j < zs.Count; j++)
            {
                float z = zs[j], w = StreetW(z) + 2;
                var k = K(400, z);
                // The deck, its stone rails, and four real arches on both sides.
                k.Ground(cobble, L.R(RiverW - 1, z - w / 2 + 0.6f, RiverE + 1, z + w / 2 - 0.6f), 0.005f, 0.5f);
                if (w > 11)
                {
                    // Flagstone walks behind a curb on both sides, and the lane line of the street it carries.
                    foreach (int e in new[] { -1, 1 }) { float o = z + e * (w / 2 - 1.6f); k.Box(slabs, P(400, 0.07f, o), new Vector3(RiverE - RiverW + 2, 0.14f, 2), 0, 0.5f); k.Box(travertine, P(400, 0.075f, o - e * 1.1f), new Vector3(RiverE - RiverW + 2, 0.15f, 0.24f), 0, 0.5f); }
                    foreach (float x in new[] { RiverW + 12, 400f, RiverE - 12 }) k.Cyl(dark, P(x, 0.006f, z + 1.9f), 0.34f, 0.012f, 16);
                }
                Solid(RiverW - 1, z - w / 2, RiverE + 1, z - w / 2 + 0.6f); Solid(RiverW - 1, z + w / 2 - 0.6f, RiverE + 1, z + w / 2);
                Vector3 a = P(RiverW, -3.3f, z - w / 2), b = P(RiverE, -3.3f, z - w / 2), c = P(RiverW, -3.3f, z + w / 2), d = P(RiverE, -3.3f, z + w / 2);
                Town.EuroArches(k, travertine, a, b, 3.35f, 4, 0.86f, -5.4f, 1, w / 2, null, stone); Town.EuroArches(k, travertine, d, c, 3.35f, 4, 0.86f, -5.4f, 1, w / 2, null, stone);
                for (int p = 1; p < 4; p++) { float px = RiverW + p * (RiverE - RiverW) / 4; foreach (int e in new[] { -1, 1 }) { k.Cyl(travertine, P(px, -3.3f, z + e * (w / 2 + 0.2f)), 1.7f, 2.1f, 10); k.Cyl(travertine, P(px, -1.2f, z + e * (w / 2 + 0.2f)), 1.8f, 0.7f, 10, false, 0.5f, 0.6f); } }
                foreach (int e in new[] { -1, 1 })
                {
                    Town.EuroLedge(k, travertine, e < 0 ? P(RiverW, -0.18f, z - w / 2) : P(RiverE, -0.18f, z + w / 2), e < 0 ? P(RiverE, -0.18f, z - w / 2) : P(RiverW, -0.18f, z + w / 2), 0.2f, 0.25f);
                    Town.EuroRailing(L, travertine, P(RiverW - 1, z + e * (w / 2 - 0.3f)), P(RiverE + 1, z + e * (w / 2 - 0.3f)), 1.05f);
                }
                for (int s = 0; s < 6; s++) { float lx = RiverW + 6 + s * 13; Lamp(k, P(lx, z - w / 2 + 0.3f)); }
                // Statues guard the wide bridges.
                if (w > 15) foreach (float x in new[] { RiverW + 1, RiverE - 1 }) foreach (int e in new[] { -1, 1 }) { var at = P(x, z + e * (w / 2 - 0.3f)); k.Block(travertine, at, new Vector3(0.95f, 1.5f, 0.95f)); Town.EuroStatue(k, marble, at + Vector3.up * 1.5f, 2.4f, e < 0 ? 0 : 180, (int)x + j); }
            }
        }

        // ---------- City blocks ----------

        /// The two blocks the railway took, just east of the station.
        static readonly Rect RailBlocks = Rect.MinMaxRect(1110, -690, 1290, -610);
        static bool Vacant;

        /// Throws the dice a block's houses, trees and parked cars would have thrown.
        static void BlockDice(float x0, float x1, float z0, float z1)
        {
            float d = R(13, 17); Row(x0, x1, z0, z0 + d, true, 1, 3, 5); Row(x0, x1, z1 - d, z1, true, 1, 3, 5);
            if (z1 - z0 > 2 * d + 4) { Row(z0 + d, z1 - d, x0, x0 + d, false, 1, 3, 5); Row(z0 + d, z1 - d, x1 - d, x1, false, 1, 3, 5); for (int t = 0; t < 9; t++) R(0, 1); }
            for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (rnd.NextDouble() < 0.3f) RI(0, 4);
        }

        static void Block(int i, int j)
        {
            float x0 = xs[i] + StreetW(xs[i]) / 2, x1 = xs[i + 1] - StreetW(xs[i + 1]) / 2;
            float z0 = zs[j] + StreetW(zs[j]) / 2, z1 = zs[j + 1] - StreetW(zs[j + 1]) / 2;
            if (x0 < RiverE && x1 > RiverW) return;
            var block = Rect.MinMaxRect(x0, z0, x1, z1);
            if (Reserved(block)) return;
            bool rail = block.Overlaps(RailBlocks); if (rail) Vacant = true;      // no houses here, but the dice are thrown all the same, so the rest of the city stays as it was
            if (rail) { BlockDice(x0 + 2.6f, x1 - 2.6f, z0 + 2.6f, z1 - 2.6f); Vacant = false; return; }
            var k = K((x0 + x1) / 2, (z0 + z1) / 2);
            const float Walk = 2.6f; int seed = i * 101 + j * 13 + 7;
            x0 += Walk; x1 -= Walk; z0 += Walk; z1 -= Walk;
            Town.EuroBegin(L, Rect.MinMaxRect(x0, z0, x1, z1), 0.06f);
            var lot = CityLots.Take(L, "italy", i, j, Rect.MinMaxRect(x0, z0, x1, z1));      // the car dealership (the dice are thrown all the same)
            Town.EuroWalk(L, block, Walk, 0, false, seed);
            float dist = new Vector2((x0 + x1) / 2 + 150, (z0 + z1) / 2 - 100).magnitude;
            int fMin = dist < 700 ? 4 : 3, fMax = dist < 700 ? 6 : 5;
            float d = R(13, 17);
            foreach (var r in CityLots.Beside(L.R(x0, z0, x1, z1))) k.Ground(lawn, r, 0.01f, 0.1f);   // courtyard gardens
            // South and north rows run the whole width; the sides fill in between. The grand ones stand on the avenues.
            float Grand(float line) => StreetW(line) > 15 ? 0.5f : dist < 500 ? 0.22f : 0.1f;
            Row(x0, x1, z0, z0 + d, true, Grand(zs[j]), fMin, fMax);
            Row(x0, x1, z1 - d, z1, true, Grand(zs[j + 1]), fMin, fMax);
            if (z1 - z0 > 2 * d + 4)
            {
                Row(z0 + d, z1 - d, x0, x0 + d, false, Grand(xs[i]), fMin, fMax);
                Row(z0 + d, z1 - d, x1 - d, x1, false, Grand(xs[i + 1]), fMin, fMax);
                for (int t = 0; t < 3; t++) { var at = P(R(x0 + d + 4, x1 - d - 4), R(z0 + d + 4, z1 - d - 4)); float high = t == 0 ? R(8, 11) : R(3, 4.5f); if (!Town.OnLot(at.x, at.z, 1.5f)) Town.EuroTree(L, at, t == 0 ? Town.EuroPlant.Plane : t == 1 ? Town.EuroPlant.Lemon : Town.EuroPlant.Olive, high); }
            }
            // Parked cars along the curb and a lamp now and then; two-armed ones on the avenues.
            for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (rnd.NextDouble() < 0.3f) ParkedCar(K(x, z0 - Walk - 1.4f), P(x, z0 - Walk - 1.3f), 90);
            bool wideZ = StreetW(zs[j]) > 15, wideX = StreetW(xs[i]) > 15;
            for (float x = x0 + 6; x < x1; x += 28) { var at = P(x, 0.09f, z0 - Walk + 0.4f); if (!Town.OnLot(at.x, at.z, 0.2f)) Town.EuroLamp(L, at, wideZ ? 1 : 0, 90); }
            for (float z = z0 + 10; z < z1; z += 28) Town.EuroLamp(L, P(x0 - Walk + 0.4f, 0.09f, z), wideX ? 1 : 0, 0);
            // Pines down the avenues.
            if (wideX) for (float z = z0 + 24; z < z1 - 8; z += 28) UmbrellaPine(k, P(x0 - Walk + 0.5f, z), 0.95f);
            if (wideZ) for (float x = x0 + 20; x < x1 - 8; x += 28) { var at = P(x, z0 - Walk + 0.5f); if (!Town.OnLot(at.x, at.z, 1)) UmbrellaPine(k, at, 0.95f); }
            if (lot != null) CityLots.Raise(L, k, lot, "roman", 3, CityLots.Letters(L), 4711);
        }

        /// A wall face from p0 to p1 (local, outside on the left as you walk p0 -> p1... the
        /// rect corners go around so the outside is always the front) between heights y0 and y1.
        static void Wall(Kit k, Material m, Vector2 p0, Vector2 p1, float y0, float y1, Vector2 scale)
        {
            var a = P(p0.x, y0, p0.y); var b = P(p0.x, y1, p0.y); var c = P(p1.x, y1, p1.y); var d = P(p1.x, y0, p1.y);
            k.Face(m, a, b, c, d, scale, new Vector2(0, y0 * scale.y));
        }

        // ---------- Street props ----------

        static void Lamp(Kit k, Vector3 at) => Town.EuroLamp(L, at, 0);

        static void Plane(Kit k, Vector3 at) => Town.EuroTree(L, at, Town.EuroPlant.Plane, 9.4f + Mathf.Abs(at.z * 3) % 2);

        static void UmbrellaPine(Kit k, Vector3 at, float s = 1) => Town.EuroTree(L, at, Town.EuroPlant.Umbrella, 10.4f * s);

        static void Cypress(Kit k, Vector3 at, float s = 1) => Town.EuroTree(L, at, Town.EuroPlant.Cypress, 10.5f * s + Mathf.Abs(at.x * 7 + at.z * 3) % 2);

        static void ParkedCar(Kit k, Vector3 at, float yaw)
        {
            int kind = RI(0, 4) == 0 ? 1 : 0; if (Basement.Driveway(at.x, at.z) || Town.OnLot(at.x, at.z, 3)) return;
            Town.EuroCar(L, at, yaw, kind);
            var q = Quaternion.Euler(0, yaw, 0);
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            var fw = q * Vector3.forward; var rt = q * Vector3.right;
            var p0 = new Vector2(c.x, c.z); float hx = Mathf.Abs(fw.x) * 1.8f + Mathf.Abs(rt.x) * 0.8f, hz = Mathf.Abs(fw.z) * 1.8f + Mathf.Abs(rt.z) * 0.8f;
            Solid(p0.x - hx, p0.y - hz, p0.x + hx, p0.y + hz);
        }

        static void Cafe(Kit k, Vector3 at) => Town.EuroCafe(L, at, 0, new[] { "#F2EEE6", "#8E3A32", "#3F6A55" }[RI(0, 3)], false);

        static void Fountain(Kit k, Vector3 at, float radius, bool obelisk)
        {
            Town.EuroFountain(k, travertine, marble, water, at, radius, obelisk ? 1 : 0);
            var c = at - new Vector3(L.Origin.x, 0, L.Origin.y);
            Solid(c.x - radius, c.z - radius, c.x + radius, c.z + radius);
        }

        // ---------- The sights ----------

        static void Arena()
        {
            float cx = -500, cz = 300, rx = 92, rz = 76;
            var k = K(cx, cz);
            k.Ground(slabs, L.R(-597, 203, -403, 397), 0.01f, 0.5f);
            var shade = Shapes.Mat(Shapes.Hex("#4A3E30"), 0.05f); var worn = EuroTex.Stone("#C7B288"); var pale = EuroTex.Stone("#D9CAA6");
            const int N = 72;
            float Ang(int i) => i * Mathf.PI * 2 / N;
            Vector3 E(float a, float sx, float sz, float y) => P(cx + Mathf.Cos(a) * sx, y, cz + Mathf.Sin(a) * sz);
            bool Gap(int i) { float deg = i * 360f / N; return deg > 262 && deg < 278; }
            int Tiers(int i) { float deg = (i + N) % N * 360f / N; return deg < 200 ? 4 : (deg < 240 || deg > 330 ? 3 : 2); }
            for (int i = 0; i < N; i++)
            {
                if (Gap(i)) continue;
                float a0 = Ang(i), a1 = Ang(i + 1);
                // Where the ring was broken you see its thickness: a ragged wall of rubble.
                foreach (int e in new[] { -1, 1 })
                {
                    if (!Gap((i + e + N) % N)) continue; int mine = Mathf.Min(3, Tiers(i)); float a = e < 0 ? a0 : a1;
                    for (int t = 0; t < mine; t++) for (int q = 0; q < 6; q++) { var o = E(a, rx - 1 - q * 1.85f, rz - 1 - q * 1.85f, t * 9 + 4.4f - (q * 5 + t * 3) % 4 * 0.12f); k.Box((q + t) % 3 == 0 ? pale : worn, o, new Vector3(2, 9.1f - (q * 3 + i) % 3 * 0.35f, 1 + (q * 7 + t) % 3 * 0.3f), -a * Mathf.Rad2Deg, 0.5f); }
                }
                // Three tiers of real arches between half columns, the solid attic only on the north side (the south fell long ago).
                int tiers = Tiers(i);
                for (int t = 0; t < tiers; t++)
                {
                    float y0 = t * 9, y1 = y0 + 9; float ix = rx - 11, iz = rz - 11;
                    if (t < 3)
                    {
                        Town.EuroArches(k, (i + t) % 5 == 0 ? pale : worn, E(a0, rx, rz, y0), E(a1, rx, rz, y0), 9, 1, 0.56f, 3.7f, 1, 3.2f, t == 0 ? shade : null, pale);
                        k.Quad(worn, E(a1, ix, iz, y0), E(a1, ix, iz, y1), E(a0, ix, iz, y1), E(a0, ix, iz, y0), new Vector2(3, y0 / 2), new Vector2(3, y1 / 2), new Vector2(0, y1 / 2), new Vector2(0, y0 / 2));
                        // The gallery behind the arches: its floor, its back wall in shade.
                        if (t > 0) { k.Quad(shade, E(a0, rx - 5, rz - 5, y0), E(a0, rx - 5, rz - 5, y1), E(a1, rx - 5, rz - 5, y1), E(a1, rx - 5, rz - 5, y0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(worn, E(a0, rx - 5, rz - 5, y0 + 0.05f), E(a1, rx - 5, rz - 5, y0 + 0.05f), E(a1, rx, rz, y0 + 0.05f), E(a0, rx, rz, y0 + 0.05f), Vector2.zero, Vector2.right * 3, new Vector2(3, 2), Vector2.up * 2); }
                        k.Cyl(pale, E(a0, rx + 0.1f, rz + 0.1f, y0 + 0.4f), 0.62f, 7.1f, 8, false, 0.5f, 0.52f); k.Block(pale, E(a0, rx + 0.1f, rz + 0.1f, y0), new Vector3(1.7f, 0.5f, 1.7f), -a0 * Mathf.Rad2Deg); k.Block(pale, E(a0, rx + 0.1f, rz + 0.1f, y0 + 7.4f), new Vector3(1.6f, 0.55f, 1.6f), -a0 * Mathf.Rad2Deg);
                        Town.EuroLedge(k, pale, E(a0, rx, rz, y0 + 8), E(a1, rx, rz, y0 + 8), 1, 0.7f);
                    }
                    else
                    {
                        // The attic is a single wall with little square windows and a cornice.
                        void W(Material m, Vector3 a, Vector3 b) => k.Quad(m, a, a + Vector3.up * 9, b + Vector3.up * 9, b, new Vector2(0, 0), new Vector2(0, 4.5f), new Vector2(3.6f, 4.5f), new Vector2(3.6f, 0));
                        W(worn, E(a0, rx, rz, y0), E(a1, rx, rz, y0)); W(worn, E(a1, rx - 1.2f, rz - 1.2f, y0), E(a0, rx - 1.2f, rz - 1.2f, y0));
                        k.Quad(worn, E(a0, rx - 1.2f, rz - 1.2f, y1), E(a1, rx - 1.2f, rz - 1.2f, y1), E(a1, rx, rz, y1), E(a0, rx, rz, y1), Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        var mid = (E(a0, rx, rz, y0) + E(a1, rx, rz, y0)) / 2; var along = (E(a1, rx, rz, 0) - E(a0, rx, rz, 0)).normalized; var face = Quaternion.LookRotation(-Vector3.Cross(Vector3.up, along));
                        if (i % 2 == 0) { k.Box(pale, mid + Vector3.up * 3.6f, new Vector3(1.9f, 2.1f, 0.24f), face, Vector2.one * 0.5f, true, true); k.Box(shade, mid + Vector3.up * 3.6f, new Vector3(1.3f, 1.5f, 0.3f), face, Vector2.one * 0.5f); }
                        k.Box(pale, E(a0, rx + 0.1f, rz + 0.1f, y0 + 3.8f), new Vector3(1.0f, 7.4f, 0.4f), Quaternion.Euler(0, -a0 * Mathf.Rad2Deg + 90, 0), Vector2.one * 0.5f); for (int q = 0; q < 3; q++) k.Box(pale, Vector3.Lerp(E(a0, rx + 0.3f, rz + 0.3f, y0 + 6.4f), E(a1, rx + 0.3f, rz + 0.3f, y0 + 6.4f), (q + 0.5f) / 3), new Vector3(0.5f, 0.6f, 0.8f), face, Vector2.one * 0.5f, true, true);
                        Town.EuroLedge(k, pale, E(a0, rx, rz, y1 - 0.9f), E(a1, rx, rz, y1 - 0.9f), 1, 0.9f);
                    }
                }
                float top = Mathf.Min(tiers * 9, 27);
                // Where one side stands higher than the next: the broken end of the wall, stepping down in brick.
                foreach (var (o, a, s) in new[] { (Tiers(i + 1), a1, -1), (Tiers(i - 1), a0, 1) }) for (int t = o; t < Mathf.Min(tiers, 3) && o < tiers; t++) for (int q = 0; q < 6; q++) { float f = rx - 1 - q * 1.9f, g = rz - 1 - q * 1.9f; k.Block(q % 2 == 0 ? brick : worn, E(a + s * 0.012f * (1 + q % 3), f, g, t * 9), new Vector3(2.4f, 9 - (q * 5 % 7) * 0.9f, 1.9f), -a * Mathf.Rad2Deg, 0.5f); }
                k.Quad(travertine, E(a0, rx - 11, rz - 11, top), E(a1, rx - 11, rz - 11, top), E(a1, rx, rz, top), E(a0, rx, rz, top), Vector2.zero, Vector2.right * 3.5f, new Vector2(3.5f, 5.5f), Vector2.up * 5.5f);
                // The seating bowl in finer steps down to the floor, with stairs cut through.
                for (int s = 0; s < 14; s++)
                {
                    float f0 = rx - 11 - s * 2, f1 = f0 - 2, g0 = rz - 11 - s * 2, g1 = g0 - 2, y = 24 - s * 1.65f - (i * 7 + s * 3) % 11 * 0.03f; bool ruin = (i * 5 + s * 11) % 13 == 0;
                    var m = ruin ? brick : s % 5 == 4 ? pale : stone; if (ruin) y -= 0.5f; float yb = s == 13 ? 0 : y - 1.65f - 0.6f;
                    k.Quad(m, E(a0, f1, g1, y), E(a1, f1, g1, y), E(a1, f0, g0, y), E(a0, f0, g0, y), new Vector2(0, 0), new Vector2(3, 0), new Vector2(3, 1), new Vector2(0, 1));
                    k.Quad(ruin || s == 13 ? brick : m, E(a1, f1, g1, yb), E(a1, f1, g1, y), E(a0, f1, g1, y), E(a0, f1, g1, yb), new Vector2(0, 0), new Vector2(0, (y - yb) / 2), new Vector2(3, (y - yb) / 2), new Vector2(3, 0));
                    if (i % 6 == 0) k.Block(pale, E(a0, f1 + 1, g1 + 1, y - 0.8f), new Vector3(1.1f, 0.85f, 1.2f), -a0 * Mathf.Rad2Deg);
                }
            }
            // The broken ends of the stands: under the seats the wall goes on, in brick, as far in as they reach.
            foreach (var (a, e) in new[] { (Ang(53), 1), (Ang(56), -1) })
                for (int s = 0; s < 14; s++)
                {
                    float f0 = rx - 11 - s * 2, f1 = f0 - 2, g0 = rz - 11 - s * 2, g1 = g0 - 2, y = 24 - s * 1.65f - 0.35f; var m = s % 4 == 1 ? brick : worn;
                    Vector3 a0 = E(a, f0, g0, 0), a1 = E(a, f0, g0, y), b0 = E(a, f1, g1, 0), b1 = E(a, f1, g1, y); Vector2 u0 = new Vector2(s, 0), u1 = new Vector2(s, y / 2), w0 = new Vector2(s + 1, 0), w1 = new Vector2(s + 1, y / 2);
                    k.Quad(m, a0, a1, b1, b0, u0, u1, w1, w0); k.Quad(m, b0, b1, a1, a0, w0, w1, u1, u0);
                }
            // Iron gates in the arches at street level.
            var iron = Shapes.Mat(Shapes.Hex("#2E2C2A"), 0.45f);
            for (int i = 0; i < N; i++)
            {
                if (Gap(i)) continue; Vector3 a = E(Ang(i), rx - 0.5f, rz - 0.5f, 0), b = E(Ang(i + 1), rx - 0.5f, rz - 0.5f, 0), up = Vector3.up; Vector3 l = Vector3.Lerp(a, b, 0.2f), r = Vector3.Lerp(a, b, 0.8f); int bars = Mathf.CeilToInt((r - l).magnitude / 0.17f);
                foreach (float y in new[] { 0.15f, 1.3f, 2.5f }) k.Tube(iron, l + up * y, r + up * y, 0.03f, 4, false);
                for (int q = 0; q <= bars; q++) { var p = Vector3.Lerp(l, r, q / (float)bars); k.Tube(iron, p, p + up * (2.75f + 0.12f * (q % 2)), 0.014f, 3, false); }
            }
            // Walls you can't walk through: the stands, in strips half a metre deep that follow the oval, so you stop
            // where you see stone. The floor and the way in stay open.
            float in0 = Mathf.Cos(Ang(N * 53 / 72)), in1 = Mathf.Cos(Ang(N * 56 / 72)), si = Mathf.Abs(Mathf.Sin(Ang(N * 53 / 72)));
            for (float dz = -rz + 0.25f; dz < rz; dz += 0.5f)
            {
                float ox = rx * Mathf.Sqrt(1 - dz * dz / (rz * rz)), iz2 = rz - 39, ix2 = Mathf.Abs(dz) < iz2 ? (rx - 39) * Mathf.Sqrt(1 - dz * dz / (iz2 * iz2)) : 0, west = -ix2, east = ix2;
                if (dz < -iz2 * 0.98f)
                {
                    // Where the ring is broken: from the broken end of one side to the other.
                    float deep = rx - Mathf.Max(0, rz - Mathf.Abs(dz) / si); west = Mathf.Min(west, in0 * deep); east = Mathf.Max(east, in1 * deep);
                }
                if (west > -ox) Solid(cx - ox, cz + dz - 0.25f, cx + west, cz + dz + 0.25f);
                if (east < ox) Solid(cx + east, cz + dz - 0.25f, cx + ox, cz + dz + 0.25f);
            }
            // The floor: sand on one half, and the walls of the cellars showing on the other.
            float fx = rx - 39, fz = rz - 39;
            for (int i = 0; i < N; i++) k.Tri(sand, P(cx, 0.03f, cz), E(Ang(i + 1), fx, fz, 0.03f), E(Ang(i), fx, fz, 0.03f), Vector2.zero, new Vector2(Mathf.Cos(Ang(i + 1)) * fx, Mathf.Sin(Ang(i + 1)) * fz) / 2, new Vector2(Mathf.Cos(Ang(i)) * fx, Mathf.Sin(Ang(i)) * fz) / 2);
            for (int w = 0; w < 7; w++) for (int q = 0; q < 5; q++) k.Block((w + q) % 3 == 0 ? worn : brick, P(cx - 30 + w * 6, -0.4f, cz - 4 + q * 5.4f), new Vector3(0.8f, 1.2f + (w * 3 + q * 5) % 4 * 0.25f, 4.2f), 0, 0.5f);
            var plank = Look.Wood("#8A6A4A"); for (int b = 0; b < 30; b++) k.Block(plank, P(cx - 0.5f + b, 0, cz), new Vector3(0.94f, 0.58f + b % 3 * 0.01f, 40), 0, 0.5f);
            foreach (int e in new[] { -1, 1 }) { for (int p = 0; p <= 10; p++) k.Cyl(bark, P(cx - 1 + p * 3, 0.6f, cz + e * 19.7f), 0.05f, 1.0f, 6); k.Box(bark, P(cx + 14, 1.55f, cz + e * 19.7f), new Vector3(30, 0.08f, 0.08f)); }
            // The way in, through the gap on the south side.
            k.Block(worn, P(cx - 7, 0, cz - rz + 2), new Vector3(1.4f, 9, 12), 0, 0.5f); k.Block(worn, P(cx + 7, 0, cz - rz + 2), new Vector3(1.4f, 9, 12), 0, 0.5f);
            for (int r = 0; r < 12; r++) { float a = 4.45f + r * 0.045f; k.Box(r % 2 == 0 ? pale : worn, E(a, rx + 3 + r % 3 * 1.4f, rz + 3 + r % 3 * 1.4f, 0.35f), new Vector3(1.4f, 0.8f, 1.0f), Quaternion.Euler(r * 9 % 14, r * 53, r * 7 % 12), Vector2.one * 0.5f, true, true); }
            for (int t = 0; t < 8; t++) { float a = Mathf.PI * 2 * t / 8 + 0.2f; UmbrellaPine(K(cx, cz), P(cx + Mathf.Cos(a) * 106, cz + Mathf.Sin(a) * 90), 1.1f); }
        }

        static void Foro()
        {
            var k = K(-500, 100);
            k.Ground(slabs, L.R(-597, 3, -403, 197), 0.01f, 0.5f);
            for (int g = 0; g < 9; g++) k.Ground(grass, L.R(-590 + g * 21, 20 + (g % 3) * 50, -578 + g * 21, 48 + (g % 3) * 50), 0.02f, 0.1f);
            var pale = EuroTex.Stone("#DDD0B2");
            // Three tall columns still holding their beam.
            for (int c = 0; c < 3; c++) { Town.EuroColumn(k, travertine, P(-560 + c * 4.6f, 0.9f, 150), 0.8f, 13.1f); k.Block(travertine, P(-560 + c * 4.6f, 0, 150), new Vector3(2.6f, 0.9f, 2.6f)); Solid(-561 + c * 4.6f, 149, -559 + c * 4.6f, 151); }
            k.Box(travertine, P(-555.4f, 14.7f, 150), new Vector3(11.6f, 1.4f, 1.9f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Town.EuroLedge(k, travertine, P(-555.4f - e * -5.8f * -1, 15.2f, 150 + e * 0.95f), P(-555.4f + e * -5.8f * -1, 15.2f, 150 + e * 0.95f), 0.6f, 0.5f);
            // A temple on its steps with a row of columns and half its pediment.
            for (int s = 0; s < 8; s++) k.Block(travertine, P(-470, s * 0.4f, 160 + s * 0.35f), new Vector3(31 - s * 0.12f, 0.4f, 23.4f - s * 0.7f), 0, 0.5f);
            Solid(-485, 149, -455, 171);
            for (int c = 0; c < 6; c++) Town.EuroColumn(k, marble, P(-482 + c * 4.8f, 3.2f, 151.5f), 0.68f, 11); for (int c = 0; c < 3; c++) { Town.EuroColumn(k, marble, P(-482, 3.2f, 156 + c * 5), 0.68f, c == 2 ? 6.5f : 11); Town.EuroColumn(k, marble, P(-458, 3.2f, 156 + c * 5), 0.68f, c == 1 ? 8 : 11); }
            k.Box(marble, P(-470, 15, 151.5f), new Vector3(26.5f, 1.5f, 1.8f), 0, 0.5f, true, true); Town.EuroLedge(k, marble, P(-483.2f, 15.7f, 150.6f), P(-456.8f, 15.7f, 150.6f), 0.5f, 0.6f);
            k.Tri(marble, P(-483, 16.2f, 151), P(-474, 20.4f, 151), P(-471.5f, 16.2f, 151), Vector2.zero, new Vector2(4, 2), Vector2.right * 6); k.Tri(marble, P(-471.5f, 16.2f, 151.6f), P(-474, 20.4f, 151.6f), P(-483, 16.2f, 151.6f), Vector2.zero, new Vector2(4, 2), Vector2.right * 6);
            k.Block(brick, P(-470, 3.2f, 167), new Vector3(20, 6, 1.2f), 0, 0.5f); k.Block(brick, P(-476, 9.2f, 167), new Vector3(7, 2.4f, 1.2f), 0, 0.5f);
            // Column stubs, broken brick walls with their arches, stones where they fell.
            for (int c = 0; c < 12; c++) { float x = -585 + c * 8, h = R(1.2f, 5.5f); if (h > 4.4f) Town.EuroColumn(k, travertine, P(x, 0, 92), 0.66f, h + 1); else { k.Block(travertine, P(x, 0, 92), new Vector3(1.8f, 0.4f, 1.8f)); k.Cyl(travertine, P(x, 0.4f, 92), 0.85f, 0.25f, 12); k.Cyl(travertine, P(x, 0.65f, 92), 0.66f, h, 12); } Solid(x - 0.8f, 91.2f, x + 0.8f, 92.8f); }
            for (int w = 0; w < 6; w++)
            {
                float x = -580 + w * 26, h = R(5, 9);
                Town.EuroArches(k, brick, P(x - 7, 0, 54.3f), P(x + 7, 0, 54.3f), h, 2, 0.5f, h * 0.35f, 1, 1.4f, null, pale, true); for (int q = 0; q < 7; q++) k.Block(brick, P(x - 6 + q * 2, h, 55), new Vector3(2, (q * 5 + w * 3) % 7 * 0.35f + 0.05f, 1.4f), 0, 0.5f);
                Solid(x - 7, 54, x + 7, 56);
            }
            for (int r = 0; r < 34; r++) { float x = R(-592, -432), z = R(10, 180); k.Box(r % 3 == 0 ? marble : pale, P(x, 0.25f, z), new Vector3(R(0.6f, 1.7f), R(0.4f, 0.8f), R(0.5f, 1)), Quaternion.Euler(R(-8, 8), R(0, 180), R(-6, 6)), Vector2.one * 0.5f, true, true); }
            // A triumphal arch on the old road: one great arch, two small ones, columns, carved panels, an attic.
            foreach (int e in new[] { -1, 1 })
            {
                float x = -420 + e * 4; Vector3 a = e < 0 ? P(x, 0, 75) : P(x, 0, 35), b = e < 0 ? P(x, 0, 35) : P(x, 0, 75); Vector3 M(float t, float y, float o) => Vector3.Lerp(a, b, t) + Vector3.up * y + Vector3.right * e * o;
                Town.EuroArches(k, travertine, a, M(0.25f, 0, 0), 15, 1, 0.42f, 5, 1, 4, null, marble); Town.EuroArches(k, travertine, M(0.25f, 0, 0), M(0.75f, 0, 0), 15, 1, 0.56f, 8, 1, 4, null, marble); Town.EuroArches(k, travertine, M(0.75f, 0, 0), b, 15, 1, 0.42f, 5, 1, 4, null, marble);
                foreach (float t in new[] { 0.02f, 0.25f, 0.75f, 0.98f }) { k.Block(travertine, M(t, 0, 0.9f), new Vector3(2, 2.4f, 2)); Town.EuroColumn(k, marble, M(t, 2.4f, 0.9f), 0.62f, 11.4f); k.Block(travertine, M(t, 13.8f, 0.7f), new Vector3(1.9f, 1.6f, 1.9f)); Town.EuroStatue(k, marble, M(t, 15.4f, 0.8f), 3, e * 90, (int)(t * 10)); }
                Town.EuroLedge(k, travertine, M(0, 14.6f, 0), M(1, 14.6f, 0), 0.8f, 1.0f); k.Box(marble, M(0.5f, 18.6f, 0.05f), new Vector3(0.2f, 3.4f, 17)); foreach (float t in new[] { 0.13f, 0.87f }) { k.Cyl(marble, M(t, 9.2f, 0), 0.01f, 0.01f, 3); k.Tube(marble, M(t, 10.6f, -0.1f), M(t, 10.6f, 0.15f), 1.5f, 18); k.Tube(travertine, M(t, 10.6f, 0), M(t, 10.6f, 0.2f), 1.2f, 18); }
                Town.EuroLedge(k, travertine, M(0, 21.4f, 0), M(1, 21.4f, 0), 0.8f, 0.8f);
            }
            k.Block(travertine, P(-420, 15, 55), new Vector3(8, 7, 40), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(travertine, P(-420, 7.5f, 55 + e * 20), new Vector3(8, 15, 0.04f));
            Solid(-424, 35, -416, 45); Solid(-424, 65, -416, 75);
            for (int t = 0; t < 5; t++) Cypress(k, P(-590 + t * 40, 185));
        }

        static void Rotonda()
        {
            float cx = -150, cz = 42;
            var k = K(cx, cz);
            Piazza(k, Rect.MinMaxRect(-197, 3, -103, 197), 9.4f);
            var drum = EuroTex.Brick("#A98468"); var gray = EuroTex.Stone("#B9B2A6"); var shade = Shapes.Mat(Shapes.Hex("#2A2420"), 0.1f);
            // The drum: old brick with blind arches in two rows and three stone belts.
            for (int i = 0; i < 24; i++) { float a0 = i * Mathf.PI / 12, a1 = (i + 1) * Mathf.PI / 12; Vector3 E(float a, float y) => P(cx + Mathf.Cos(a) * 21, y, cz + Mathf.Sin(a) * 21); foreach (float y in new[] { 0f, 11f }) if (y > 0 || i != 5 && i != 6) Town.EuroArches(k, drum, E(a0, y), E(a1, y), y == 0 ? 11 : 10.6f, 1, 0.55f, 5.4f, 1, 0.45f, drum, brick); }
            foreach (var (y, w) in new[] { (0f, 0.5f), (10.6f, 0.45f), (21.2f, 0.9f) }) { float from = y == 0 ? 98 : 0, to = y == 0 ? 442 : 360; k.Ring(travertine, P(cx, y, cz), 21 + w, 0.5f, 40, from, to); k.Ring(travertine, P(cx, y + 0.5f, cz), 21 + w * 1.6f, 0.4f, 40, from, to); if (y > 0) k.Flat(travertine, P(cx, y + 0.9f, cz), 20.4f, 21 + w * 1.6f, 40); else for (int i = 0; i < 40; i++) { float a = (98 + i * 8.6f) * Mathf.Deg2Rad, b = a + 8.6f * Mathf.Deg2Rad; Vector3 E(float g, float q) => P(cx + Mathf.Cos(g) * q, 0.9f, cz + Mathf.Sin(g) * q); k.Face(travertine, E(a, 20.6f), E(b, 20.6f), E(b, 21.8f), E(a, 21.8f), Vector2.one * 0.5f); } }
            for (int s = 0; s < 5; s++) { k.Cyl(lead, P(cx, 22.1f + s * 0.9f, cz), 21.3f - s * 1.1f, 0.9f, 40, false); k.Flat(lead, P(cx, 23 + s * 0.9f, cz), 16.4f, 21.3f - s * 1.1f, 40); } Town.EuroDome(k, lead, lead, P(cx, 25.5f, cz), 17.2f, 9.6f, 0, 0, 40, 7); k.Cyl(lead, P(cx, 34.4f, cz), 4.6f, 0.8f, 20, false); k.Disc(shade, P(cx, 35.1f, cz), 4.2f, 20);
            // Portico: eight gray columns, a deep porch and the pediment facing the piazza.
            for (int s = 0; s < 3; s++) k.Block(travertine, P(cx, s * 0.17f, cz + 28 - s * 0.2f), new Vector3(35 - s * 0.7f, 0.17f, 19 - s * 0.7f), 0, 0.5f);
            for (int c = 0; c < 8; c++) Town.EuroColumn(k, gray, P(cx - 14 + c * 4, 0.5f, cz + 35.5f), 0.74f, 12.5f, true, 16);
            foreach (float z in new[] { 25f, 30f }) foreach (float x in new[] { -14f, -6f, 6f, 14f }) Town.EuroColumn(k, gray, P(cx + x, 0.5f, cz + z), 0.74f, 12.5f);
            k.Block(travertine, P(cx, 13, cz + 28), new Vector3(33.5f, 2, 17.6f), 0, 0.5f); k.Box(shade, P(cx, 12.99f, cz + 28), new Vector3(33, 0.03f, 17), 0, 0.5f, false, true);
            // Behind the bronze doors: AureliaRoma.cs.
            Town.EuroPediment(k, travertine, lead, P(cx + 16.8f, 15.4f, cz + 36.8f), P(cx - 16.8f, 15.4f, cz + 36.8f), 6, 17);
            for (int c = 0; c < 8; c++) Solid(cx - 14.8f + c * 4, cz + 34.7f, cx - 13.2f + c * 4, cz + 36.3f);
            Fountain(K(cx, 165), P(cx, 165), 5.5f, true);
            for (int t = 0; t < 10; t++) Cafe(K(-190, 120), P(-190 + (t % 2) * 2.6f, 110 + (t / 2) * 6));
            for (int t = 0; t < 10; t++) Cafe(K(-110, 120), P(-112 - (t % 2) * 2.6f, 110 + (t / 2) * 6));
        }

        static void PiazzaLunga()
        {
            var k = K(-50, -250);
            Piazza(k, Rect.MinMaxRect(-97, -397, -3, -103), 11.75f);
            var path = EuroTex.Slabs("#EFE8D8"); foreach (float x in new[] { -72f, -28f }) k.Ground(path, L.R(x - 0.6f, -390, x + 0.6f, -110), 0.022f, 0.5f); for (float z = -380; z < -110; z += 20) k.Ground(path, L.R(-72, z - 0.4f, -28, z + 0.4f), 0.02f, 0.5f);
            Fountain(K(-50, -170), P(-50, -170), 7, false);
            Fountain(K(-50, -250), P(-50, -250), 10, true);
            Fountain(K(-50, -330), P(-50, -330), 7, false);
            for (int t = 0; t < 22; t++) { float z = -385 + t * 13; Cafe(K(-86, z), P(-86, z)); Cafe(K(-14, z + 6), P(-14, z + 6)); }
            for (int t = 0; t < 12; t++) Lamp(k, P(t % 2 == 0 ? -94 : -6, -390 + t * 25));
            for (int t = 0; t < 14; t++) Town.EuroBenchAt(L, P(t % 2 == 0 ? -76 : -24, -375 + t * 19), t % 2 == 0 ? 90 : 270, false);
            // A church front on the long side, with two bell towers and a small dome.
            ChurchFront(k, P(-97, 0, -265), P(-97, 0, -235), travertine, 22, 6);
            k.Block(EuroTex.Stucco("#D9C6A5"), P(-120, 22, -250), new Vector3(14, 3, 14)); k.Cyl(drum2, P(-120, 24, -250), 6.4f, 5, 24, false); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Block(travertine, P(-120 + Mathf.Cos(a) * 6.5f, 24, -250 + Mathf.Sin(a) * 6.5f), new Vector3(0.6f, 5, 0.6f), -a * Mathf.Rad2Deg); k.Box(dark, P(-120 + Mathf.Cos(a + 0.26f) * 6.35f, 26.6f, -250 + Mathf.Sin(a + 0.26f) * 6.35f), new Vector3(0.2f, 2.8f, 1.2f), -(a + 0.26f) * Mathf.Rad2Deg); }
            k.Cyl(travertine, P(-120, 29, -250), 7, 0.6f, 24); Town.EuroDome(k, lead, travertine, P(-120, 29.6f, -250), 6.6f, 7, 12, 1.1f, 24, 6);
        }

        /// Roman paving: dark cobbles in panels between bands of pale stone, a gutter round the edge.
        static void Piazza(Kit k, Rect r, float panel)
        {
            var band = EuroTex.Slabs("#E9DFCB"); k.Ground(EuroTex.Cobble("#857D73"), L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.012f, 0.5f);
            for (float x = r.xMin; x <= r.xMax + 0.1f; x += panel) { float c = Mathf.Clamp(x, r.xMin + 0.45f, r.xMax - 0.45f); k.Ground(band, L.R(c - 0.45f, r.yMin, c + 0.45f, r.yMax), 0.018f, 0.5f); }
            for (float z = r.yMin; z <= r.yMax + 0.1f; z += panel) { float c = Mathf.Clamp(z, r.yMin + 0.45f, r.yMax - 0.45f); k.Ground(band, L.R(r.xMin, c - 0.45f, r.xMax, c + 0.45f), 0.02f, 0.5f); }
            for (float x = r.xMin + panel; x < r.xMax - 1; x += panel) for (float z = r.yMin + panel; z < r.yMax - 1; z += panel) k.Disc(band, P(x, 0.024f, z), 1.25f, 12);
        }

        static Material drum2 => EuroTex.Stucco("#D9C6A5");

        static void Fontana()
        {
            var k = K(-250, 450);
            Piazza(k, Rect.MinMaxRect(-297, 403, -203, 497), 9.4f);
            // The palazzo the fountain is carved into.
            foreach (var (x0, x1) in new[] { (-297f, -265f), (-235f, -203f) }) Town.EuroAlone(L, Rect.MinMaxRect(x0, 455, x1, 497), 0, "noble", 5, 41, 1 | (x0 < -270 ? 4 : 8) | 2, 9, 5, null, 0.6f, false);
            Town.EuroAlone(L, Rect.MinMaxRect(-265, 456.5f, -235, 497), 0, "noble", 6, 41, 2, 9, 5);
            // The center: a triumphal-arch front with columns, the god in his shell, rocks and pools.
            var face = EuroTex.Stone("#DDD0B6");
            Vector3 A(float x, float y, float o) => P(-250 + x, y, 455 - o);
            Town.EuroArches(k, face, A(-15, 0, 0), A(-5, 0, 0), 23, 1, 0.42f, 12.5f, 1, 1.2f, EuroTex.Stone("#CFC3AA"), travertine); Town.EuroArches(k, face, A(-5, 0, 0), A(5, 0, 0), 23, 1, 0.72f, 12, 1, 1.3f, EuroTex.Stone("#BDB095"), travertine); Town.EuroArches(k, face, A(5, 0, 0), A(15, 0, 0), 23, 1, 0.42f, 12.5f, 1, 1.2f, EuroTex.Stone("#CFC3AA"), travertine);
            foreach (float x in new[] { -14f, -5f, 5f, 14f }) { k.Block(marble, A(x, 0, 1.3f), new Vector3(2.5f, 4.5f, 2.6f)); Town.EuroColumn(k, marble, A(x, 4.5f, 1.4f), 0.85f, 17.4f, true, 16); k.Block(marble, A(x, 21.9f, 1.2f), new Vector3(2.4f, 1.3f, 2.4f)); Town.EuroStatue(k, marble, A(x, 24, 1.1f), 3.8f, 180, (int)x + 20); }
            Town.EuroLedge(k, travertine, A(-15.4f, 22.6f, 0), A(15.4f, 22.6f, 0), 1.2f, 1.6f); k.Block(face, P(-250, 23.4f, 456), new Vector3(28, 5.5f, 2)); k.Box(EuroTex.Stone("#CFC3AA"), A(0, 26.2f, 0.05f), new Vector3(16, 3, 0.2f)); Town.EuroLedge(k, travertine, A(-14.4f, 28.6f, 0), A(14.4f, 28.6f, 0), 0.7f, 0.7f);
            // The god on his shell, two horses' men beside him.
            var rock = EuroTex.Stone("#CEC3AC", 0.7f); for (int i = 0; i < 11; i++) { float a = i * Mathf.PI / 10; k.Tube(marble, A(0, 4.3f, 2), A(Mathf.Cos(a) * 3.4f, 4.4f + Mathf.Sin(a) * 1.5f, 3.6f), 0.32f, 6, true, 0.5f); }
            Town.EuroStatue(k, marble, A(0, 5, 2.2f), 6.2f, 180, 0); foreach (int e in new[] { -1, 1 }) { Town.EuroStatue(k, marble, A(e * 7.5f, 2.6f, 5), 3.8f, 180 + e * 30, e + 2); Town.EuroStatue(k, marble, A(e * 9.6f, 7, 0.8f), 4, 180, e + 1); }
            for (int r2 = 0; r2 < 46; r2++) { float x = -18 + r2 * 0.8f; float near = R(1.5f, 8.5f); k.Box(r2 % 4 == 0 ? travertine : rock, A(x, R(0.2f, 1.0f) + (8.5f - near) * 0.28f, near), new Vector3(R(1.4f, 3.0f), R(0.8f, 2.2f), R(1.2f, 2.6f)), Quaternion.Euler(R(-14, 14), R(0, 90), R(-12, 12)), Vector2.one * 0.5f, true, true); }
            var foam = Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f); foreach (var (x, y) in new[] { (0f, 4.2f), (-5f, 3.1f), (5f, 3.1f), (-9f, 2.4f), (9f, 2.4f), (-2.4f, 3.7f), (2.4f, 3.7f) }) for (int w = 0; w < (x == 0 ? 15 : 7); w++) { float o = (w - (x == 0 ? 7 : 3)) * 0.17f, late = (w * 5 % 7) * 0.04f; Vector3 J(float t) => A(x + o * (1 + t * 0.3f), Mathf.Lerp(y, 0.4f, t * t), 5.2f + late * 3 + t * (2.4f + late * 4)); for (int j = 0; j < 6; j++) k.Tube(foam, J(j / 6f), J((j + 1) / 6f), 0.035f + j * 0.008f, 4, false, 0.043f + j * 0.008f); }
            // The pool, half round, with its low rim. Coins on the bottom, people at the edge.
            const int N = 24; var basin = Shapes.Mat(Shapes.Hex("#8CC4CE"), 0.92f);
            for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.PI * i / N, a1 = Mathf.PI * (i + 1) / N;
                var d0 = new Vector3(Mathf.Cos(a0) * 26, 0, -Mathf.Sin(a0) * 16); var d1 = new Vector3(Mathf.Cos(a1) * 26, 0, -Mathf.Sin(a1) * 16);
                var o = P(-250, 0.38f, 452); float yaw = Mathf.Atan2(d1.x - d0.x, d1.z - d0.z) * Mathf.Rad2Deg - 90, len = (d1 - d0).magnitude;
                k.Tri(basin, o, o + d0, o + d1, Vector2.zero, new Vector2(d0.x, d0.z) * 0.25f, new Vector2(d1.x, d1.z) * 0.25f);
                k.Box(travertine, o + (d0 + d1) / 2 + Vector3.up * 0.02f, new Vector3(len + 0.2f, 0.8f, 0.6f), yaw, 0.5f); k.Box(marble, o + (d0 + d1) / 2 + Vector3.up * 0.46f, new Vector3(len + 0.3f, 0.12f, 0.95f), yaw, 0.5f, true, true); k.Box(travertine, o + (d0 + d1) / 2 * 1.05f - Vector3.up * 0.3f, new Vector3(len * 1.05f + 0.2f, 0.16f, 1.4f), yaw, 0.5f);
            }
            Solid(-276, 436, -224, 455);
            for (int t = 0; t < 6; t++) Lamp(k, P(-292 + t * 17, 406));
            GalaPorch();
        }

        static void Scalinata()
        {
            var k = K(-50, 600);
            k.Ground(slabs, L.R(-97, 503, -3, 697), 0.012f, 0.5f);
            // Wide steps climbing to the church terrace, splitting around landings, two treads to each block.
            for (int s = 0; s < 36; s++)
            {
                float z = 520 + s * 2.2f, y = s * 0.42f, w = s < 12 ? 60 : s < 24 ? 48 : 40;
                for (int h = 0; h < 2; h++) { k.Block(travertine, P(-50, 0, z - 0.55f + h * 1.1f), new Vector3(w, y + 0.21f * (h + 1), 1.12f), 0, 0.5f); k.Box(marble, P(-50, y + 0.21f * (h + 1) - 0.02f, z - 1.08f + h * 1.1f), new Vector3(w + 0.06f, 0.05f, 0.08f)); }
                if (s % 12 == 11 || s % 12 == 0) foreach (int e in new[] { -1, 1 }) { k.Block(travertine, P(-50 + e * (w / 2 + 0.6f), 0, z), new Vector3(1.4f, y + 1.7f, 2.4f)); k.Cyl(Shapes.Mat(Shapes.Hex("#B4623F"), 0.15f), P(-50 + e * (w / 2 + 0.6f), y + 1.7f, z), 0.4f, 0.7f, 12, true, 0.5f, 0.62f); Town.EuroTree(L, P(-50 + e * (w / 2 + 0.6f), y + 2.2f, z), Town.EuroPlant.Oleander, 1.1f); }
                else if (s % 3 == 0) foreach (int e in new[] { -1, 1 }) k.Block(travertine, P(-50 + e * (w / 2 + 0.4f), 0, z), new Vector3(0.9f, y + 1.1f, 6.7f));
            }
            k.Block(travertine, P(-50, 0, 615), new Vector3(70, 15.5f, 30), 0, 0.5f); Town.EuroArches(k, travertine, P(-85, 0, 599.9f), P(-70.5f, 0, 599.9f), 15.5f, 3, 0.5f, 8, 1, 0.8f, stone, marble); Town.EuroArches(k, travertine, P(-29.5f, 0, 599.9f), P(-15, 0, 599.9f), 15.5f, 3, 0.5f, 8, 1, 0.8f, stone, marble);
            foreach (var (x0, x1) in new[] { (-85f, -70.5f), (-29.5f, -15f) }) Town.EuroBalusters(k, travertine, P(x0, 15.5f, 600.5f), P(x1, 15.5f, 600.5f), 1.1f);
            // The church at the top with its two bell towers.
            var front = EuroTex.Stucco("#EADFCB");
            k.Block(front, P(-50, 15.5f, 664), new Vector3(33, 18, 20), 0, 0.5f); k.Gable(roof, front, P(-50, 33.5f, 664), 20, 34, 5, 90, 0.3f, 0.5f); ChurchFront(k, P(-67, 15.5f, 649), P(-33, 15.5f, 649), front, 19, 5);
            foreach (var tx in new[] { -72f, -28f })
            {
                k.Block(front, P(tx, 15.5f, 652), new Vector3(8, 17, 8), 0, 0.5f); foreach (float y in new[] { 15.5f, 24f, 31.6f, 40.6f }) for (int i = 0; i < 4; i++) { var c0 = new[] { new Vector2(-4, -4), new Vector2(4, -4), new Vector2(4, 4), new Vector2(-4, 4) }; var u = c0[i]; var v = c0[(i + 1) % 4]; Town.EuroLedge(k, travertine, P(tx + u.x, y, 652 + u.y), P(tx + v.x, y, 652 + v.y), 0.7f, 0.5f); if (y == 31.6f) Town.EuroArches(k, front, P(tx + u.x, 32.3f, 652 + u.y), P(tx + v.x, 32.3f, 652 + v.y), 8.6f, 1, 0.44f, 5, 1, 1.1f, null, travertine, true); }
                k.Block(front, P(tx, 41.2f, 652), new Vector3(7.4f, 1.5f, 7.4f)); k.Cyl(front, P(tx, 42.7f, 652), 3, 2.4f, 8, false); Town.EuroDome(k, lead, travertine, P(tx, 45, 652), 3.2f, 4.4f, 8, 0.6f, 16, 5); k.Cyl(Shapes.Mat(Shapes.Hex("#7A6236"), 0.6f), P(tx, 35.4f, 652), 1.1f, 1.5f, 12, true, 0.5f, 0.45f);
            }
            // The hill it stands on, faced in stone.
            k.Block(travertine, P(-50, 0, 652.5f), new Vector3(68, 15.5f, 45), 0, 0.5f, true);
            k.Block(marble, P(-50, 15.5f, 628), new Vector3(3, 2.6f, 3)); k.Cyl(Surf.Get("concrete", "#B98E74", 2) ?? stone, P(-50, 18.1f, 628), 0.95f, 12, 4, false, 0.5f, 0.66f); k.Cyl(Surf.Get("concrete", "#B98E74", 2) ?? stone, P(-50, 30.1f, 628), 0.66f, 1, 4, true, 0.5f, 0.01f);
            // The little boat fountain at the foot of the steps.
            k.Cyl(travertine, P(-50, 0, 510), 6.4f, 0.16f, 24); k.Cyl(travertine, P(-50, 0.16f, 510), 6, 0.5f, 24, false); k.Cyl(marble, P(-50, 0.62f, 510), 6.1f, 0.14f, 24, false); k.Ring(travertine, P(-50, 0.1f, 510), 5.6f, 0.65f, 24, 0, 360, true); k.Cyl(marble, P(-50, 0.76f, 510), 6.1f, 0.01f, 24, false, 0.5f, 5.6f); k.Disc(water, P(-50, 0.55f, 510), 5.6f, 24, 0.25f);
            Town.EuroHull(k, P(-50, 0.8f, 510), Quaternion.Euler(0, 90, 0), travertine, marble, 7.6f, 2.8f, 0.9f, 0.5f, 0.5f, 0.12f); k.Cyl(marble, P(-50, 1.2f, 510), 0.5f, 0.8f, 10, true, 0.5f, 0.35f); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 5; j++) { Vector3 J(float t) => P(-50 + e * (3.6f + t * 1.6f), 1.5f - t * t * 0.9f + t * 0.2f, 510); k.Tube(Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f), J(j / 5f), J((j + 1) / 5f), 0.05f, 5, false); }
            Solid(-56, 504, -44, 516);
            for (int f = 0; f < 18; f++) Town.EuroTree(L, P(-78 + f * 1.6f + (f > 8 ? 25 : 0), 4.3f + (f % 4) * 0.42f, 530 + (f % 4) * 2.2f), Town.EuroPlant.Flowers, 0.9f);
        }

        static void Basilica()
        {
            float cx = 650, cz = 245;
            var k = K(cx, cz);
            k.Ground(slabs, L.R(503, 103, 797, 497), 0.012f, 0.5f);
            var way = EuroTex.Cobble("#9A9186"); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { float x = cx + e * (14 + i * 24); k.Ground(way, L.R(x - 10, 106, x + 10, 164), 0.0135f, 0.5f); }
            // An oval of dark cobbles, ringed twice in pale stone.
            var cob = EuroTex.Cobble("#857D73"); Vector3 E(float a, float m, float y) => P(cx + Mathf.Cos(a) * 100 * m, y, cz + Mathf.Sin(a) * 76 * m); Vector2 U(Vector3 p) => new Vector2(p.x, p.z) * 0.5f;
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI / 24, b = a + Mathf.PI / 24;
                void Wedge(Material m, float r0, float r1, float y) { var p = E(b, r0, y); var q = E(b, r1, y); var r = E(a, r1, y); var s = E(a, r0, y); k.Quad(m, p, q, r, s, U(p), U(q), U(r), U(s)); }
                Wedge(cob, 0.05f, 1, 0.014f); Wedge(EuroTex.Slabs("#F0E9DA"), 0.98f, 1.012f, 0.018f); Wedge(EuroTex.Slabs("#F0E9DA"), 0.5f, 0.525f, 0.018f);
            }
            // Pale lines of stone run in from the arms to the obelisk.
            var line = EuroTex.Slabs("#F0E9DA"); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(a) * 104, 0, Mathf.Sin(a) * 80); k.Box(line, P(cx, 0.02f, cz) + d * 0.52f, new Vector3(d.magnitude * 0.92f, 0.014f, 1.2f), Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90, 0.5f); }
            // The oval piazza's two arms of columns, three deep, open to the south.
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
                        Town.EuroColumn(kk, travertine, at, 0.68f, 12.1f, false, row == 1 ? 8 : 12);
                        var lp = at - new Vector3(L.Origin.x, 0, L.Origin.y);
                        Solid(lp.x - 0.8f, lp.z - 0.8f, lp.x + 0.8f, lp.z + 0.8f);
                    }
                    if (((int)(a * 10)) % 2 == 0) Town.EuroStatue(K(cx + Mathf.Cos(r) * rx, cz + Mathf.Sin(r) * rz), marble, P(cx + Mathf.Cos(r) * (rx - 0.6f), 15.4f, cz + Mathf.Sin(r) * (rz - 0.6f)), 2.9f, 270 - a, (int)a);
                }
            // The roof over the columns (in segments, around each arm), with its ledges.
            foreach (var (a0, a1) in new[] { (100f, 250f), (-70f, 80f) })
                for (float a = a0; a < a1; a += 5)
                {
                    float r0 = a * Mathf.Deg2Rad, r1 = Mathf.Min(a + 5, a1) * Mathf.Deg2Rad;
                    var p0 = new Vector2(cx + Mathf.Cos(r0) * (rx + 4), cz + Mathf.Sin(r0) * (rz + 4)); var p1 = new Vector2(cx + Mathf.Cos(r1) * (rx + 4), cz + Mathf.Sin(r1) * (rz + 4));
                    var mid = (p0 + p1) / 2; float len = (p1 - p0).magnitude, yaw = Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg - 90; var kk = K(mid.x, mid.y);
                    kk.Box(travertine, P(mid.x, 12.75f, mid.y), new Vector3(len + 0.4f, 1.3f, 10.5f), yaw, 0.5f, true, true); kk.Box(travertine, P(mid.x, 13.6f, mid.y), new Vector3(len + 0.6f, 0.4f, 11.5f), yaw, 0.5f, true, true); kk.Box(travertine, P(mid.x, 14.6f, mid.y), new Vector3(len + 0.4f, 1.6f, 9.8f), yaw, 0.5f);
                }
            Fountain(K(cx, cz), P(cx, cz), 3.5f, true);
            Fountain(K(cx - 55, cz), P(cx - 55, cz), 6, false);
            Fountain(K(cx + 55, cz), P(cx + 55, cz), 6, false);
            // The basilica: a giant column front, the long nave and the great dome.
            var face = EuroTex.Stone("#E2D6BE"); var shade = Shapes.Mat(Shapes.Hex("#33281F"), 0.2f); var glassy = Shapes.Mat(Shapes.Hex("#2C3A46"), 0.85f);
            for (int s = 0; s < 8; s++) k.Block(travertine, P(cx, s * 0.2f, 369 + s * 0.6f), new Vector3(122 - s * 0.8f, 0.2f, 18 - s * 1.2f), 0, 0.5f);
            foreach (int e in new[] { -1, 1 }) k.Block(face, P(cx + e * 30.8f, 0, 385), new Vector3(56.4f, 44, 10), 0, 0.5f); k.Box(face, P(cx, 27, 385), new Vector3(5.2f, 34, 10), 0, 0.5f, true, true);
            for (int c = 0; c < 8; c++) { float x = cx - 49 + c * 14; if (c == 2 || c == 3 || c == 4 || c == 5) Town.EuroColumn(k, face, P(x, 1.6f, 378.6f), 1.5f, 33, true, 20); else Town.EuroColumn(k, face, P(x, 1.6f, 379.2f), 1.5f, 33, true, 16); }
            // Between the columns: doors below, balcony windows above, an attic of square ones.
            for (int c = 0; c < 9; c++)
            {
                float x = cx - 56 + c * 14; if (c == 0) x += 2; if (c == 8) x -= 2; bool main = c == 4; float w = main ? 6 : 4.4f;
                if (main) { foreach (int e in new[] { -1, 1 }) k.Box(travertine, P(x + e * 3.1f, 6.8f, 379.8f), new Vector3(1, 10.6f, 0.7f)); k.Box(travertine, P(x, 11.5f, 379.8f), new Vector3(7.2f, 3, 0.7f), 0, 0.5f, true, true); } else { k.Box(travertine, P(x, 7, 379.9f), new Vector3(w + 1.4f, 13, 0.5f)); k.Box(shade, P(x, 6.6f, 379.7f), new Vector3(w, 11, 0.6f)); } Town.EuroPediment(k, travertine, travertine, P(x - w / 2 - 0.6f, 14, 379.7f), P(x + w / 2 + 0.6f, 14, 379.7f), 1.6f, 0.4f);
                k.Box(travertine, P(x, 24, 379.9f), new Vector3(w + 0.8f, 9, 0.4f)); k.Box(glassy, P(x, 24, 379.75f), new Vector3(w - 0.8f, 7.6f, 0.5f)); for (int q = 1; q < 4; q++) k.Box(travertine, P(x, 20.2f + q * 1.9f, 379.6f), new Vector3(w - 0.8f, 0.14f, 0.4f)); k.Box(travertine, P(x, 24, 379.6f), new Vector3(0.16f, 7.6f, 0.4f)); k.Box(travertine, P(x, 19.3f, 379.1f), new Vector3(w + 1.6f, 0.4f, 1.8f), 0, 0.5f, true, true); Town.EuroBalusters(k, travertine, P(x - w / 2 - 0.6f, 19.5f, 378.4f), P(x + w / 2 + 0.6f, 19.5f, 378.4f), 1.1f);
                k.Box(travertine, P(x, 40, 379.9f), new Vector3(4.6f, 3.6f, 0.4f)); k.Box(glassy, P(x, 40, 379.75f), new Vector3(3.6f, 2.6f, 0.4f));
            }
            k.Block(face, P(cx, 34.6f, 379), new Vector3(118, 2, 3), 0, 0.5f); Town.EuroLedge(k, travertine, P(cx - 59, 36.4f, 377.6f), P(cx + 59, 36.4f, 377.6f), 1.6f, 1.4f); Town.EuroPediment(k, travertine, lead, P(cx - 22, 38.4f, 377.6f), P(cx + 22, 38.4f, 377.6f), 6.5f, 3); Town.EuroLedge(k, travertine, P(cx - 59, 43.2f, 380), P(cx + 59, 43.2f, 380), 1, 1.0f);
            Town.EuroBalusters(k, travertine, P(cx - 59, 44.2f, 380.5f), P(cx + 59, 44.2f, 380.5f), 1.3f); for (int s = 0; s < 13; s++) { k.Block(travertine, P(cx - 54 + s * 9, 44, 380.5f), new Vector3(1.4f, 1.6f, 1.4f)); Town.EuroStatue(k, marble, P(cx - 54 + s * 9, 45.6f, 380.5f), 4.6f, 180, s); }
            foreach (int e in new[] { -1, 1 }) { var at = P(cx + e * 54, 49, 384); k.Block(face, P(cx + e * 54, 44, 385), new Vector3(9, 5, 8)); k.Tube(travertine, P(cx + e * 54, 47, 380.9f), P(cx + e * 54, 47, 380.4f), 2, 24); k.Tube(white, P(cx + e * 54, 47, 380.8f), P(cx + e * 54, 47, 380.3f), 1.6f, 24); k.Box(dark, P(cx + e * 54, 47.5f, 380.25f), new Vector3(0.14f, 1.1f, 0.05f)); k.Box(dark, P(cx + e * 54 + 0.4f, 47, 380.25f), new Vector3(0.8f, 0.14f, 0.05f)); }
            { var body = EuroTex.Stucco("#D8CDB6"); foreach (int e in new[] { -1, 1 }) k.Block(body, P(cx + e * 35, 0, 438), new Vector3(30, 38, 96), 0, 0.5f); k.Block(body, P(cx, 0, 482), new Vector3(40, 38, 8), 0, 0.5f); foreach (var (z0, z1) in new[] { (390f, 441.5f), (468.5f, 478f) }) k.Box(body, P(cx, 35.6f, (z0 + z1) / 2), new Vector3(40, 4.8f, z1 - z0), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(body, P(cx + e * 17, 35.6f, 455), new Vector3(6, 4.8f, 27), 0, 0.5f, true, true); } k.Gable(lead, face, P(cx, 38, 415), 50, 34, 7, 90, 0.4f, 0.5f);
            // The nave's flanks: flat columns, niches and windows.
            foreach (int e in new[] { -1, 1 }) { for (int b = 0; b < 9; b++) { float z = 394 + b * 11; k.Box(face, P(cx + e * 50, 19, z), new Vector3(1.2f, 38, 2.2f)); if (b == 8) break; k.Box(travertine, P(cx + e * 50, 11, z + 5.5f), new Vector3(0.6f, 9, 5)); k.Box(glassy, P(cx + e * 50.2f, 11, z + 5.5f), new Vector3(0.6f, 7.4f, 3.4f)); k.Box(travertine, P(cx + e * 50, 27, z + 5.5f), new Vector3(0.6f, 7, 4.4f)); k.Box(glassy, P(cx + e * 50.2f, 27, z + 5.5f), new Vector3(0.6f, 5.4f, 3)); } Vector3 l0 = P(cx + e * 50, 34, 390), l1 = P(cx + e * 50, 34, 486); Town.EuroLedge(k, travertine, e > 0 ? l0 : l1, e > 0 ? l1 : l0, 1.6f, 1.6f); }
            var dp = P(cx, 38, 445);
            k.Cyl(face, dp, 28, 3, 32, false); k.Flat(face, dp + Vector3.up * 3, 24.6f, 28, 32); k.Cyl(face, dp + Vector3.up * 3, 25, 13, 32, false); var blue = Shapes.Mat(Shapes.Hex("#7C8E95"), 0.35f);
            for (int c = 0; c < 16; c++) { float a = Mathf.PI * 2 * c / 16, a2 = a + Mathf.PI / 16; foreach (float da in new[] { -0.045f, 0.045f }) Town.EuroColumn(k, face, dp + new Vector3(Mathf.Cos(a + da) * 26.7f, 3, Mathf.Sin(a + da) * 26.7f), 0.7f, 12.6f, true, 9); k.Box(travertine, dp + new Vector3(Mathf.Cos(a2) * 24.9f, 8.6f, Mathf.Sin(a2) * 24.9f), new Vector3(0.6f, 9.4f, 5), -a2 * Mathf.Rad2Deg); k.Box(glassy, dp + new Vector3(Mathf.Cos(a2) * 25.1f, 8.4f, Mathf.Sin(a2) * 25.1f), new Vector3(0.6f, 7.6f, 3.4f), -a2 * Mathf.Rad2Deg); }
            k.Cyl(face, dp + Vector3.up * 15.6f, 27.8f, 1.3f, 32); k.Cyl(face, dp + Vector3.up * 16.9f, 26.6f, 2.4f, 32); k.Cyl(travertine, dp + Vector3.up * 19.3f, 27, 0.5f, 32);
            Town.EuroDome(k, blue, travertine, dp + Vector3.up * 19.6f, 26, 29, 16, 3.6f, 48, 10);
            for (int row = 0; row < 3; row++) for (int c = 0; c < 16; c++) { float a = Mathf.PI * (c + 0.5f) / 8, f = 0.3f + row * 0.34f; var n = new Vector3(Mathf.Cos(a) * Mathf.Cos(f), Mathf.Sin(f), Mathf.Sin(a) * Mathf.Cos(f)); var at = dp + Vector3.up * 19.6f + new Vector3(n.x * 26, n.y * 29, n.z * 26); float s = 1.5f - row * 0.35f; k.Tube(travertine, at - n * 0.3f, at + n * 0.45f, s * 0.8f, 10); k.Tube(shade, at, at + n * 0.5f, s * 0.5f, 10); }
            // Two little domes on the shoulders.
            foreach (int e in new[] { -1, 1 }) { var at = P(cx + e * 36, 38, 412); k.Cyl(face, at, 7, 6, 8, true); for (int c = 0; c < 8; c++) { float a = c * Mathf.PI / 4 + 0.39f; k.Box(glassy, at + new Vector3(Mathf.Cos(a) * 6.55f, 3.2f, Mathf.Sin(a) * 6.55f), new Vector3(0.4f, 3.8f, 2.2f), -a * Mathf.Rad2Deg); } Town.EuroDome(k, blue, travertine, at + Vector3.up * 6, 6.8f, 8, 8, 1.2f, 24, 6); }
            for (int t = 0; t < 8; t++) Lamp(k, P(cx - 80 + t * 23, 130));
        }

        static void Villa()
        {
            var k = K(180, 950);
            k.Ground(lawn, L.R(3, 803, 352, 1097), 0.012f, 0.08f);
            var fine = Surf.Get("gravel", "#D9C8A6") ?? gravel; k.Ground(fine, L.R(170, 803, 190, 1097), 0.02f, 0.5f); k.Ground(fine, L.R(3, 940, 352, 956), 0.022f, 0.5f);
            foreach (float x in new[] { 169.9f, 190.1f }) foreach (var (z0, z1) in new[] { (803f, 940f), (956f, 1097f) }) k.Box(travertine, P(x, 0.06f, (z0 + z1) / 2), new Vector3(0.25f, 0.14f, z1 - z0), 0, 0.5f); foreach (float z in new[] { 939.9f, 956.1f }) foreach (var (x0, x1) in new[] { (3f, 170f), (190f, 352f) }) k.Box(travertine, P((x0 + x1) / 2, 0.06f, z), new Vector3(x1 - x0, 0.14f, 0.25f), 0, 0.5f);
            // A fountain where the walks cross, and clipped beds of flowers down the middle.
            Town.EuroFountain(k, travertine, marble, water, P(180, 948), 6, 0); Solid(174, 942, 186, 954);
            var hedge = Shapes.Mat(Shapes.Hex("#3F5F33"), 0.05f);
            for (int i = 0; i < 10; i++)
            {
                float z = (i < 5 ? 822 : 850) + i * 24; Solid(177, z - 8, 183, z + 8);
                Town.EuroSwap(L, P(180, z), 8.5f, 2, (q, p) => { q.Block(hedge, p, new Vector3(6, 0.45f, 16), 0, 0.5f); }, (q, p) =>
                {
                    foreach (int e in new[] { -1, 1 }) { q.Block(hedge, p + new Vector3(e * 2.8f, 0, 0), new Vector3(0.45f, 0.5f, 16), 0, 0.5f); q.Block(hedge, p + new Vector3(0, 0, e * 7.8f), new Vector3(5.2f, 0.5f, 0.45f), 0, 0.5f); foreach (int f in new[] { -1, 1 }) q.Dome(hedge, p + new Vector3(e * 2.8f, 0.45f, f * 7.8f), 0.42f, 0.5f, 10, 4); }
                    q.Block(hedge, p, new Vector3(0.35f, 0.4f, 8), 34, 0.5f); q.Block(hedge, p, new Vector3(0.35f, 0.38f, 8), -34, 0.5f); q.Block(Shapes.Mat(Shapes.Hex("#5A4331"), 0.05f), p, new Vector3(5.4f, 0.06f, 15.4f), 0, 0.5f);
                });
                for (int j = 0; j < 8; j++) Town.EuroTree(L, P(180 + (j % 2 * 2 - 1) * 1.6f, z - 6 + j / 2 * 4), Town.EuroPlant.Flowers, 0.8f);
            }
            // The lake with its little temple.
            L.Water.Add(L.R(240, 980, 330, 1060));
            k.Ground(water, L.R(240, 980, 330, 1060), 0.05f, 0.25f);
            foreach (var (a, b) in new[] { (P(239.6f, 979.6f), P(330.4f, 979.6f)), (P(330.4f, 979.6f), P(330.4f, 1060.4f)), (P(330.4f, 1060.4f), P(239.6f, 1060.4f)), (P(239.6f, 1060.4f), P(239.6f, 979.6f)) }) Town.EuroLedge(k, travertine, a, b, 0.24f, 0.4f);
            var tp = P(285, 0.2f, 1020); var rock = EuroTex.Stone("#A79A84", 0.8f);
            for (int i = 0; i < 26; i++) { float a = i * 0.2417f; k.Box(rock, tp + new Vector3(Mathf.Cos(a) * 8.4f, -0.5f, Mathf.Sin(a) * 8.4f), new Vector3(2 + i % 3 * 0.5f, 1.2f + i % 4 * 0.2f, 1.6f), Quaternion.Euler(i * 7 % 16 - 8, i * 41, i * 5 % 14 - 7), Vector2.one * 0.5f, true, true); }
            for (int s = 0; s < 4; s++) k.Cyl(travertine, tp + Vector3.up * (-0.5f + s * 0.22f), 8 - s * 0.35f, 0.22f, 24);
            for (int c = 0; c < 10; c++) { float a = Mathf.PI * 2 * c / 10; Town.EuroColumn(k, marble, tp + new Vector3(Mathf.Cos(a) * 5.9f, 0.38f, Mathf.Sin(a) * 5.9f), 0.36f, 6); }
            k.Cyl(marble, tp + Vector3.up * 6.4f, 6.5f, 0.6f, 24); k.Cyl(marble, tp + Vector3.up * 7.0f, 6.9f, 0.3f, 24); Town.EuroDome(k, lead, lead, tp + Vector3.up * 7.3f, 6.4f, 3.8f, 10, 0.5f, 24, 5); Town.EuroStatue(k, marble, tp + Vector3.up * 0.38f, 3.2f, 180, 1);
            for (int b = 0; b < 4; b++) Town.EuroRowboat(k, P(250 + b * 6, 0.1f, 984 + b % 2 * 2), 90 + b * 12, new[] { "#E8E4DC", "#3E6F86", "#A8322A", "#4C6B45" }[b], 4);
            for (int t = 0; t < 70; t++)
            {
                float x = R(10, 345), z = R(810, 1090);
                if (x > 232 && x < 338 && z > 972 && z < 1068) continue;
                if (Mathf.Abs(x - 180) < 12 || Mathf.Abs(z - 948) < 10) continue;
                if (t % 4 == 3) Plane(k, P(x, z)); else UmbrellaPine(K(x, z), P(x, z), R(0.85f, 1.25f));
                Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f);
            }
            for (int t = 0; t < 60; t++) Town.EuroTree(L, P(t % 2 == 0 ? 168.6f : 191.4f, 806 + t / 2 * 9.6f), t % 6 < 2 ? Town.EuroPlant.Oleander : Town.EuroPlant.Bush, 1.1f);
            for (int t = 0; t < 16; t++) Lamp(k, P(166, 810 + t * 18));
            for (int b = 0; b < 8; b++) Town.EuroBenchAt(L, P(193, 830 + b * 30), 270, false);
            for (int s = 0; s < 6; s++) foreach (float x in new[] { 172f, 188f }) { var at = P(x, 860 + s * 40); k.Block(travertine, at, new Vector3(0.9f, 1.4f, 0.9f)); Town.EuroStatue(k, marble, at + Vector3.up * 1.4f, 1.9f, x < 180 ? 90 : 270, s); }
        }

        static void Station()
        {
            var k = K(900, -700);
            k.Ground(concrete, L.R(703, -797, 1097, -603), 0.012f, 0.2f);
            // The long stone front: an arcade below, tall windows above, a middle that steps forward.
            var face = EuroTex.Stone("#D6CFC2"); var shade = Shapes.Mat(Shapes.Hex("#2A2D30"), 0.5f);
            foreach (var (a, b, n) in new[] { (1050f, 918f, 22), (918f, 882f, 6), (882f, 750f, 22) }) Town.EuroArches(k, face, P(a, 0, -607), P(b, 0, -607), 7.6f, n, 0.66f, 4, 1, 3, n == 6 ? null : shade, travertine, n == 6); TerminiHall(k, face, shade); k.Box(face, P(900, 11.4f, -608.2f), new Vector3(300, 7.6f, 2.4f), 0, 0.5f);
            for (int i = 0; i < 50; i++) { float x = 753 + i * 6; k.Box(travertine, P(x, 11.2f, -606.95f), new Vector3(3.4f, 5.4f, 0.2f)); k.Box(shade, P(x, 11.2f, -606.9f), new Vector3(2.8f, 4.8f, 0.24f)); k.Box(travertine, P(x, 11.2f, -606.85f), new Vector3(0.12f, 4.8f, 0.24f)); k.Box(travertine, P(x, 12.2f, -606.85f), new Vector3(2.8f, 0.12f, 0.24f)); k.Box(travertine, P(x + 3, 11.2f, -606.8f), new Vector3(0.7f, 7, 0.4f)); }
            Town.EuroLedge(k, travertine, P(1050, 7.5f, -607), P(750, 7.5f, -607), 0.6f, 0.4f); Town.EuroLedge(k, travertine, P(1050, 14.7f, -607), P(750, 14.7f, -607), 1, 1); Town.EuroBalusters(k, travertine, P(1050, 15.6f, -607.2f), P(750, 15.6f, -607.2f), 1.1f);
            // The canopy: glass between green iron ribs, a fringed edge, lamps under it.
            var iron = Shapes.Mat(Shapes.Hex("#2E4A42"), 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#A9C2C6"), 0.9f), P(900, 5.3f, -601.6f), new Vector3(80, 0.06f, 10.4f), 0, 0.5f, true, true); foreach (float z in new[] { -606.6f, -601.6f, -596.5f }) k.Box(iron, P(900, 5.2f, z), new Vector3(80.4f, 0.32f, 0.2f), 0, 0.5f, true, true); for (int i = 0; i <= 40; i++) k.Box(iron, P(860 + i * 2, 5.24f, -601.6f), new Vector3(0.1f, 0.18f, 10.2f), 0, 0.5f, true, true);
            for (int i = 0; i < 80; i++) k.Tri(iron, P(860.5f + i + 0.5f, 5.06f, -596.38f), P(860.5f + i, 4.7f, -596.38f), P(860.5f + i - 0.5f, 5.06f, -596.38f), Vector2.zero, Vector2.one, Vector2.right); for (int i = 0; i < 10; i++) { k.Tube(iron, P(864 + i * 8, 5.1f, -600), P(864 + i * 8, 4.7f, -600), 0.03f, 5); k.Dome(Shapes.Glow(Shapes.Hex("#FFE2B0")), P(864 + i * 8, 4.5f, -600), 0.24f, 0.24f, 9, 3); }
            for (int i = 0; i < 9; i++) k.Tube(dark, P(864 + i * 9, 8.4f, -606.8f), P(864 + i * 9, 5.4f, -597), 0.06f, 5); k.Block(face, P(900, 15, -610), new Vector3(66, 7, 6)); Town.EuroLedge(k, travertine, P(933, 21.4f, -607), P(867, 21.4f, -607), 1, 0.9f);
            k.Block(face, P(900, 22, -610), new Vector3(8, 5, 5)); k.Tube(travertine, P(900, 24.6f, -607.6f), P(900, 24.6f, -607.2f), 2, 24); k.Tube(white, P(900, 24.6f, -607.6f), P(900, 24.6f, -607.1f), 1.7f, 24); k.Box(dark, P(900, 25.1f, -607.05f), new Vector3(0.14f, 1.2f, 0.05f)); k.Box(dark, P(900.4f, 24.6f, -607.05f), new Vector3(0.8f, 0.14f, 0.05f));
            // Behind the arches: oak doors with glass in the middle, waiting rooms and shops lit up along the rest.
            var oak = Look.Wood("#5E3B24"); var pane = Shapes.Mat(Shapes.Hex("#3E5563"), 0.9f); var warm = Shapes.Glow(Shapes.Hex("#FFE2B0")); var brass = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f); var signs = new[] { "#7A2A2E", "#0F6E66", "#1C2A44", "#8A5A2B" };
            for (int i = 0; i < 50; i++)
            {
                float x = 753 + i * 6, z = -609.86f; bool way = i > 17 && i < 32; if (i > 21 && i < 28) { k.Tube(dark, P(x + 3, 6.2f, -606.7f), P(x + 3, 5.9f, -606.2f), 0.04f, 5); k.Cyl(warm, P(x + 3, 5.2f, -606.2f), 0.13f, 0.5f, 8, true, 0.5f, 0.2f); continue; } k.Box(way ? oak : travertine, P(x, 2, z), new Vector3(3.9f, 4, 0.1f), 0, 0.5f); k.Box(warm, P(x, 4.9f, z), new Vector3(2.4f, 0.9f, 0.08f)); k.Box(way ? oak : travertine, P(x, 4.9f, z + 0.05f), new Vector3(0.1f, 1, 0.08f));
                foreach (int e in new[] { -1, 1 }) { k.Box(pane, P(x + e * 0.92f, way ? 2.2f : 2, z + 0.06f), new Vector3(way ? 1.3f : 1.6f, way ? 2.5f : 2.8f, 0.08f)); if (way) { k.Box(brass, P(x + e * 0.92f, 0.45f, z + 0.07f), new Vector3(1.4f, 0.5f, 0.05f)); k.Tube(brass, P(x + e * 0.16f, 1.2f, z + 0.16f), P(x + e * 0.16f, 2, z + 0.16f), 0.03f, 5); } }
                if (!way) k.Box(Shapes.Mat(Shapes.Hex(signs[i / 3 % 4]), 0.3f), P(x, 3.8f, z + 0.12f), new Vector3(3.6f, 0.6f, 0.14f)); if (i % 2 == 0) { k.Tube(dark, P(x + 3, 6.2f, -606.7f), P(x + 3, 5.9f, -606.2f), 0.04f, 5); k.Cyl(warm, P(x + 3, 5.2f, -606.2f), 0.13f, 0.5f, 8, true, 0.5f, 0.2f); }
            }
            Jet.Letters(L.Root, P(900, 18.4f, -606.8f), 0, "ROMA TERMINI", "#1C2A44", 46, 3);
            // Platforms under steel canopies, tracks and trains waiting.
            var canopy = Shapes.Mat(Shapes.Hex("#5E6A70"), 0.4f);
            for (int p = 0; p < 4; p++) Platform(k, -660 - p * 34, p + 1, concrete, canopy);
            TerminiYard(k, face, shade);
            for (int t = 0; t < 12; t++) Lamp(k, P(760 + t * 26, -598));
        }

        // ---------- Aurelia International ----------

        static void Airport()
        {
            var k = K(-2150, -1100);
            var tarmac = Look.Asphalt();
            Town.EuroAirfield(L, K, tarmac, concrete, grass, white);
            // The terminal, the tower, the hangars and everything round the jets.
            float tx0 = -2300, tx1 = -2000, tz0 = -1086, tz1 = -1020; Town.EuroAirport(L, K, false);
            Solid(tx0 - 0.5f, tz0, tx1 + 0.5f, tz1);
            Town.EuroRoofSign(L, K(-2150, tz1), P(-2150, 18.6f, tz1 + 11.2f), "ROMA INTERNAZIONALE", "#F6F1E4", "#0F6E66", 90, 3.6f, true);
            Jet.Letters(L.Root, P(-2150, 5.95f, tz1 + 2.4f), 0, "PARTENZE · ARRIVI", "#0F6E66", 14, 0.9f);
            for (float x = -2420; x < -1880; x += 180) K(x + 90, -1000).Ground(tarmac, L.R(x, -1006, x + 180, -994), 0.022f, 0.25f);
            L.Roads.Add(L.R(-2420, -1006, -1880, -994));
            for (float x = -2400; x < -1900; x += 125) K(x + 62, -960).Ground(tarmac, L.R(x, -990, x + 125, -930), 0.02f, 0.25f);
            L.Parking.Add(L.R(-2400, -990, -1900, -930));
            for (float x = -2395; x < -1905; x += 3.2f) if (Mathf.Abs(x + 2150) > 9) { K(x, -976).Box(white, P(x, 0.032f, -976), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); K(x, -944).Box(white, P(x, 0.032f, -944), new Vector3(0.12f, 0.01f, 5), 0, 0.5f, true); }
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.6f && Mathf.Abs(-2393.4f + c * 7 + 2150) > 9) ParkedCar(K(-2394 + c * 7, -976), P(-2393.4f + c * 7, -976.2f), 0);
            for (int c = 0; c < 70; c++) if (rnd.NextDouble() < 0.5f && Mathf.Abs(-2393.4f + c * 7 + 2150) > 9) ParkedCar(K(-2394 + c * 7, -944), P(-2393.4f + c * 7, -944.2f), 180);
            for (int t = 0; t < 3; t++) TaxiCar(k, P(-2100 + t * 7, -1001.5f));
            // The rental kiosk.
            k.Block(Shapes.Mat(Shapes.Hex("#0F6E66"), 0.4f), P(-2205, 0.1f, -1014.4f), new Vector3(3, 1.1f, 0.9f), 0, 0.5f);
            k.Box(Shapes.Glow(Shapes.Hex("#F2C230")), P(-2205, 2.4f, -1014.4f), new Vector3(2.8f, 0.6f, 0.2f), 0, 0.5f);
            k.Cyl(steel, P(-2205, 0.1f, -1014.4f), 0.06f, 2.1f, 6, false);
            Jet.Letters(L.Root, P(-2205, 2.4f, -1014.25f), 0, "AUTONOLEGGIO · CAR RENTAL", "#1C2A44", 2.8f, 0.4f);
            // Airside fence, control tower, hangars, the jets at the gates.
            Solid(-2420, -1090, tx0, -1086); Solid(tx1, -1090, -1880, -1086);
            for (int h = 0; h < 2; h++) Solid(-2595 + h * 90, -1175, -2525 + h * 90, -1125);
            var lv = new[] { Jet.AureliaAir, Jet.MapleAir, Jet.AureliaAir, Jet.Nordvind, Jet.Skyline };
            for (int g = 0; g < 5; g++)
            {
                var jet = Jet.Build(L.Tile(P(-2270 + g * 60, -1130)), lv[g], P(-2270 + g * 60, -1132), 0);
                jet.GearDown(true);
            }
            // Cypress rows down the airport road into town, round the bend and all.
            Cypresses("Via Aurelia Nuova", 22, 14, 7);
        }

        /// Two rows of cypresses along a road, wherever no other road needs the room.
        static void Cypresses(string name, float from, float gap, float off)
        {
            var w = L.Ways.Find(q => q.Name == name);
            for (float s = from; s < w.Len - 8; s += gap)
            {
                var c = w.At(s, out var d); var n = new Vector2(d.y, -d.x) * (w.Width / 2 + off);
                foreach (int e in new[] { -1, 1 }) { var q = c + n * e; if (L.NearWay(q, 3) != null || L.Hit(q) || L.OnWater(q)) continue; float x = q.x - L.Origin.x, z = q.y - L.Origin.y; Cypress(K(x, z), P(x, Height(x, z), z)); Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f); }
            }
        }

        static void TaxiCar(Kit k, Vector3 at)
        {
            ParkedCars.Put("bl-taxi", at, 90, "#F2B83A", L.Root);
        }

        // ---------- Countryside ----------

        static IEnumerator Country()
        {
            // Vineyards, umbrella pine clumps, farmhouses with tile roofs.
            farmland.Clear();
            for (int f = 0; f < 80; f++)
            {
                float x = R(-2900, 2900), z = R(-1450, 1450);
                if (x > X0 - 60 && x < X1 + 60 && z > Z0 - 60 && z < Z1 + 60) continue;
                if (x < -1600 && z < -880) continue;   // the airport
                if (OwnGround(x, z) || OwnGround(x - 70, z - 70) || OwnGround(x + 70, z + 70)) continue;
                int kind = f % 3; float w = kind == 0 ? R(60, 140) : 44, d = kind == 0 ? R(40, 90) : 70; var spot = Rect.MinMaxRect(x - w / 2 - 3, z - d / 2 - 3, x + w / 2 + 3, z + d / 2 + 3);
                if (!Clear(spot)) continue;
                farmland.Add(spot);
                if (kind == 0)
                {
                    K(x, z).Ground(Look.Dirt(1), L.R(x - w / 2, z - d / 2, x + w / 2, z + d / 2), 0.01f, 0.15f);
                    for (float r = z - d / 2 + 2; r < z + d / 2; r += 3) for (float s = x - w / 2 + 2; s < x + w / 2 - 2; s += 16) { float e = Mathf.Min(s + 16, x + w / 2 - 2); VineRow(P(s, 0, r), P(e, 0, r)); }
                }
                else if (kind == 1)
                {
                    for (int t = 0; t < 9; t++) { float px = x + R(-30, 30), pz = z + R(-30, 30); UmbrellaPine(K(px, pz), P(px, pz), R(0.9f, 1.3f)); Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f); }
                }
                else Farm(x, z + 20);
                if (f % 10 == 9) yield return null;
            }
            // Oaks, broom and wildflowers on the open land between.
            foreach (var r in farmland.ToArray()) if (r.width < 48) farmland.Remove(r);
            farmland.Add(Rect.MinMaxRect(X0 - 30, Z0 - 30, X1 + 30, Z1 + 30)); farmland.Add(Rect.MinMaxRect(Town.EuroRun0 - 15, -1300, Town.EuroRun1 + 15, -1180)); farmland.Add(Rect.MinMaxRect(-2790, -1180, -1610, -905)); farmland.Add(LineStrip); farmland.Add(LineSquare); farmland.Add(Rect.MinMaxRect(CoastR.xMin, CoastR.yMin, CliffTop + 60, CoastR.yMax));
            foreach (var (r, _) in fields) farmland.Add(r); farmland.Add(Rect.MinMaxRect(Monte.x - MonteR - 20, Monte.y - MonteR - 20, Monte.x + MonteR + 20, Monte.y + MonteR + 20));
            yield return Town.EuroForest(L, Rect.MinMaxRect(-2990, -1490, X0 - 30, 1490), Height, (x, z) => 0.5f, farmland, Town.EuroWoods.South, 31);
            yield return Town.EuroForest(L, Rect.MinMaxRect(X1 + 30, -1490, 2990, 1490), Height, (x, z) => 0.5f, farmland, Town.EuroWoods.South, 32);
        }

        /// Blue boards where roads part, speeds, deer, and wires on poles.
        static void RoadSigns()
        {
            var look = RoadLook();
            void Post(string road, float along, bool right, int kind, string text)
            {
                var w = L.Ways.Find(o => o.Name == road); if (w == null) return; if (along < 0) along += w.Len; var c = w.At(along, out var d); var side = new Vector2(d.y, -d.x) * (right ? 1 : -1); var q = c + side * (w.Width / 2 + (kind == 3 ? 3.8f : 2.1f));
                if (L.OnWater(q) || L.Hit(q) || L.NearWay(q, 0.3f) != null) return;
                Town.EuroSignPost(L, new Vector3(q.x, Height(q.x - L.Origin.x, q.y - L.Origin.y), q.y), right ? d : -d, kind, text, look);
            }
            Post("Via Aurelia Nuova", 60, true, 3, "ROMA 9"); Post("Via Aurelia Nuova", 90, true, 1, "90"); Post("Via Aurelia Nuova", 700, true, 3, "CENTRO"); Post("Via Aurelia Nuova", 860, true, 1, "50"); Post("Via Aurelia Nuova", 330, false, 3, "AEROPORTO"); Post("Via Aurelia Nuova", -40, false, 3, "AEROPORTO 10");
            Post("Strada Costiera", 40, true, 3, "POSITINA 11"); Post("Strada Costiera", 90, true, 1, "70"); Post("Strada Costiera", 260, true, 3, "COSTA LIMONE"); Post("Strada Costiera", -60, false, 3, "ROMA 12");
            Post("Strada del Vino", 40, true, 3, "MONTECIELO 9"); Post("Strada del Vino", 90, true, 1, "70"); Post("Strada del Vino", 420, true, 2, ""); Post("Strada del Vino", 700, true, 3, "VAL D'ORO"); Post("Strada del Vino", -50, false, 3, "ROMA 10"); Post("Salita di Montecielo", 40, true, 3, "MONTECIELO 1");
            Post("Ponte della Laguna", 20, true, 3, "VENEZIA 4"); Post("Via dei Pini", 40, true, 1, "70"); Post("Via dei Pini", 300, true, 2, ""); Post("Strada dei Limoni", 60, true, 1, "50"); Post("Strada dei Limoni", 400, true, 2, "");
            foreach (var (road, off) in new[] { ("Strada Costiera", 8f), ("Strada dei Limoni", 6.5f), ("Via dei Pini", -7f), ("Strada Bianca", 5f), ("Strada del Vino", 9f) }) { var w = L.Ways.Find(o => o.Name == road); if (w != null) Town.EuroWires(L, w, off, 16, w.Len - 15, K, Height, look); }
        }

        /// Land out in the country with something on it already, so nothing else is put there.
        static readonly List<Rect> farmland = new List<Rect>();

        static bool Clear(Rect r)
        {
            foreach (var o in farmland) if (o.Overlaps(r)) return false;
            for (float x = r.xMin; x <= r.xMax; x += 6) for (float z = r.yMin; z <= r.yMax; z += 6) { var q = new Vector2(L.Origin.x + x, L.Origin.y + z); if (L.Hit(q) || L.OnWater(q) || L.NearWay(q, 2) != null) return false; }
            return true;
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

        /// A row of palazzi along one side of a block. a..b runs along the row; c..e is its depth;
        /// grand: the share of them with cut stone, big windows and pediments.
        static void Row(float a, float b, float c, float e, bool alongX, float grand, int fMin, int fMax)
        {
            float s = a;
            while (s < b - 4)
            {
                float w = 3 * RI(3, 8);
                if (b - (s + w) < 9) w = b - s;
                float t = s + w;
                var lot = alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t);
                bool noble = w > 11 && rnd.NextDouble() < grand;
                int floors = RI(fMin, fMax + 1) - (noble ? 1 : 0), seed = RI(0, 100000);
                if (!Vacant) Town.EuroBuilding(lot, noble ? "noble" : "roman", floors, seed);
                s = t;
            }
        }

        /// A tall church front between a and b: two orders of flat columns, three doors, a round window, a pediment.
        static void ChurchFront(Kit k, Vector3 a, Vector3 b, Material m, float high, float back)
        {
            var dir = (b - a).normalized; float len = (b - a).magnitude; var o = Vector3.Cross(Vector3.up, dir); var q = Quaternion.LookRotation(-o); float low = high * 0.56f; var shade = Shapes.Mat(Shapes.Hex("#3A2A1E"), 0.3f); var glassy = Shapes.Mat(Shapes.Hex("#2C3A46"), 0.85f);
            Vector3 A(float t, float y, float d) => a + dir * (t * len) + Vector3.up * y + o * d;
            void B(Material mm, float t0, float t1, float y0, float y1, float d0, float d1) => k.Box(mm, A((t0 + t1) / 2, (y0 + y1) / 2, (d0 + d1) / 2), new Vector3((t1 - t0) * len, y1 - y0, d1 - d0), q, Vector2.one * 0.5f, true, true);
            B(m, 0, 1, 0, low, -back, 0); B(m, 0.2f, 0.8f, low, high, -back, 0);
            foreach (float t in new[] { 0.03f, 0.2f, 0.36f, 0.64f, 0.8f, 0.97f }) { B(m, t - 0.025f, t + 0.025f, 0, 1.2f, 0, 0.55f); B(m, t - 0.02f, t + 0.02f, 1.2f, low - 1.6f, 0, 0.4f); B(m, t - 0.028f, t + 0.028f, low - 1.6f, low - 0.9f, 0, 0.6f); if (t > 0.1f && t < 0.9f) { B(m, t - 0.018f, t + 0.018f, low + 1, high - 1, 0, 0.35f); B(m, t - 0.026f, t + 0.026f, high - 1.4f, high - 0.8f, 0, 0.55f); } }
            Town.EuroLedge(k, m, A(0, low - 0.6f, 0), A(1, low - 0.6f, 0), 1.0f, 0.9f); Town.EuroPediment(k, m, roof, A(0.2f, high + 0.35f, 0), A(0.8f, high + 0.35f, 0), high * 0.17f, back);
            // Doors with their hoods, niches with saints, the round window.
            foreach (var (t, w, h) in new[] { (0.5f, 0.09f, low * 0.62f), (0.28f, 0.055f, low * 0.42f), (0.72f, 0.055f, low * 0.42f) }) { B(m, t - w - 0.015f, t + w + 0.015f, 0, h + 0.5f, 0, 0.35f); B(shade, t - w, t + w, 0.3f, h, 0, 0.4f); for (int e = -1; e <= 1; e += 2) for (int p = 0; p < 3; p++) B(Shapes.Mat(Shapes.Hex("#5A3E28"), 0.35f), t + e * w * 0.5f - w * 0.36f, t + e * w * 0.5f + w * 0.36f, 0.5f + p * h * 0.31f, 0.5f + p * h * 0.31f + h * 0.26f, 0.38f, 0.46f); Town.EuroPediment(k, m, m, A(t - w - 0.01f, h + 0.85f, 0.4f), A(t + w + 0.01f, h + 0.85f, 0.4f), h * 0.18f, 0.5f); }
            foreach (float t in new[] { 0.115f, 0.885f }) { B(shade, t - 0.03f, t + 0.03f, low * 0.3f, low * 0.62f, -0.05f, 0.05f); Town.EuroStatue(k, marble, A(t, low * 0.3f, 0.3f), low * 0.27f, Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg, (int)(t * 7)); Town.EuroPediment(k, m, m, A(t - 0.045f, low * 0.65f, 0.1f), A(t + 0.045f, low * 0.65f, 0.1f), 0.8f, 0.3f); }
            var c = A(0.5f, (low + high) / 2, 0); k.Tube(m, c - o * 0.1f, c + o * 0.35f, high * 0.115f, 20); k.Tube(glassy, c, c + o * 0.38f, high * 0.088f, 20); for (int i = 0; i < 6; i++) { float g = i * Mathf.PI / 6; k.Box(m, c + o * 0.39f, new Vector3(high * 0.175f, 0.12f, 0.06f), q * Quaternion.Euler(0, 0, g * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); }
            foreach (int e in new[] { 0, 1 }) { float t = e == 0 ? 0.1f : 0.9f; for (int s = 0; s < 6; s++) { float w = 0.09f * (1 - s / 6f); float y = low + s * (high - low) * 0.12f; float c0 = e == 0 ? 0.2f - w : 0.8f; B(m, c0, c0 + w, y, y + (high - low) * 0.12f, -back * 0.6f, 0); } k.Block(m, A(t * 0.98f, low + 0.4f, -0.8f), new Vector3(1, 0.9f, 1)); k.Dome(m, A(t * 0.98f, low + 1.3f, -0.8f), 0.5f, 1.2f, 9, 4); }
            for (int s = 0; s < 3; s++) k.Box(m, A(0.5f, 0.24f - s * 0.08f, 1.2f + s * 0.45f), new Vector3(len * 0.9f + s * 0.9f, 0.16f, 2.6f), q, Vector2.one * 0.5f);
        }

        /// A stone farmhouse with its tower, a yard, cypresses and pots.
        static void Farm(float x, float z)
        {
            int s = RI(0, 1000); if (!Clear(Rect.MinMaxRect(x - 14, z - 48, x + 18, z + 11))) return;
            House(Rect.MinMaxRect(x - 8, z - 5, x + 8, z + 5), "tuscan", 2, s, true); House(Rect.MinMaxRect(x + 8, z - 3, x + 13, z + 3), "tuscan", 3, s, false);
            for (int t = 0; t < 6; t++) { float tz = z - 10 - t * 7; Cypress(K(x - 3, tz), G(x - 3, tz)); Cypress(K(x + 3, tz), G(x + 3, tz)); }
            Town.EuroTree(L, G(x - 12, z - 6), Town.EuroPlant.Olive, 4.5f); Town.EuroTree(L, G(x + 16, z + 6), Town.EuroPlant.Olive, 4); Town.EuroTree(L, G(x - 6, z + 9), Town.EuroPlant.Oleander, 1.6f); Town.EuroCafe(L, G(x - 11, z + 1), 20, null, false);
        }

        /// A run of vines on their wires: leafy humps from afar; posts, wires, leaves and grapes close up.
        static void VineRow(Vector3 a, Vector3 b)
        {
            for (int i = 0; i < 4; i++) { var q = Vector3.Lerp(a, b, i / 3f); if (L.NearWay(new Vector2(q.x, q.z), 2) != null) return; }      // a road runs through the vineyard
            var mid = (a + b) / 2; var d = b - a; float len = d.magnitude; var turn = Quaternion.LookRotation(d); int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f));
            var g1 = Shapes.Mat(Shapes.Hex("#5F7F3A"), 0.08f); var g2 = Shapes.Mat(Shapes.Hex("#6E8F42"), 0.08f); var grape = Shapes.Mat(Shapes.Hex("#4A2A4E"), 0.5f); var post = Shapes.Mat(Shapes.Hex("#8A7258"), 0.1f);
            Town.EuroSwap(L, mid, len / 2, 1.8f, (k, p) => { k.Box(g1, p + Vector3.up * 1.05f, new Vector3(0.6f, 0.9f, len), turn, Vector2.one * 0.5f); k.Box(g2, p + Vector3.up * 1.52f, new Vector3(0.4f, 0.24f, len), turn, Vector2.one * 0.5f); },
                (k, p) =>
                {
                    var s = p - d / 2; for (int i = 0; i <= n; i++) { var c = s + d * (i / (float)n); if (i % 3 == 0) k.Box(post, c + Vector3.up * 0.85f, new Vector3(0.07f, 1.7f, 0.07f), turn, Vector2.one * 0.5f); k.Tube(bark, c, c + Vector3.up * 0.75f + turn * new Vector3(0.05f, 0, 0.15f), 0.035f, 5, false, 0.02f); }
                    foreach (float y in new[] { 0.75f, 1.2f, 1.6f }) k.Tube(steel, s + Vector3.up * y, s + d + Vector3.up * y, 0.004f, 3, false);
                    for (int i = 0; i < n * 5; i++) { int h = i * 37 % 97; var c = s + d * ((i + 0.5f) / (n * 5)) + Vector3.up * (0.85f + h % 7 * 0.13f) + turn * new Vector3((h % 5 - 2) * 0.1f, 0, 0); k.Dome(h % 2 == 0 ? g1 : g2, c, 0.24f, 0.2f, 6, 2); if (h % 4 == 0) { var q = c + turn * new Vector3(h % 8 < 4 ? 0.2f : -0.2f, -0.08f, 0); k.Dome(grape, q, 0.06f, -0.17f, 6, 3); k.Dome(grape, q, 0.06f, 0.03f, 6, 1); } }
                });
        }
    }
}
