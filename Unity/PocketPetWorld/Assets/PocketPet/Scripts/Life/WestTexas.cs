using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Texas, east of Los Angeles: the interstate crosses the river on a long bridge and runs through ranch country to Fort Worth,
    /// over the Trinity under its white arch, and into Dallas. The land here (everything past TxFrom) rolls: its heights are measured on
    /// a net of points 40 metres apart, and you walk on exactly the triangles you see. Along every road and in every town it lies level.
    public static partial class West
    {
        public const float TxFrom = 4160, TxX0 = -2300, TxX1 = 900, TxZ0 = 4250, TxZ1 = 9800, NetX0 = -6600, NetX1 = 1400, NetZ1 = 9960, Net = 40, TrinityZ = 7700, TrinityY = TownY - 5.2f, LakeY = TownY - 1.3f, BridgeZ0 = 3794, BridgeZ1 = 3894, BridgeSide = 13;
        public static readonly float[] WorthX = { 120, 0, -120, -240, -360, -500, -640, -780 }, WorthZ = { 6300, 6420, 6560, 6700, 6830, 6960 }, DallasX = { 120, 0, -120, -240, -360, -490, -620, -750 }, DallasZ = { 8000, 8130, 8270, 8410, 8550, 8690, 8830, 8970, 9110, 9250 };
        public static readonly Rect WorthTown = Rect.MinMaxRect(-822, 6255, 162, 7000), DallasTown = Rect.MinMaxRect(-792, 7955, 162, 9262), GapTown = Rect.MinMaxRect(-1420, 5385, -1180, 5620), ArlingtonTown = Rect.MinMaxRect(-822, 6960, 14, 7300);
        /// Places with something of their own on them.
        public static readonly (string name, Rect r)[] TxPlaces =
        {
            ("Reunion Tower", Rect.MinMaxRect(-112, 7868, -16, 7988)), ("Lone Star Stadium", Rect.MinMaxRect(-336, 7322, -34, 7568)), ("Fair Park", Rect.MinMaxRect(-240, 9266, 130, 9640)), ("Lake Worth", Rect.MinMaxRect(-2262, 5180, -1950, 6320)),
            ("Lazy T Ranch", Rect.MinMaxRect(-1280, 4730, -880, 5210)), ("Oil field", Rect.MinMaxRect(-1870, 4730, -1330, 5370)), ("Friday night field", Rect.MinMaxRect(-1278, 5655, -1130, 5815)), ("Longhorn pasture", Rect.MinMaxRect(-620, 5530, -240, 5900)), ("Frontier Flags", Rect.MinMaxRect(-700, 7322, -356, 7568)),
        };
        public static Rect TxPlace(string name) { foreach (var (n, r) in TxPlaces) if (n == name) return r; return default; }
        public static bool InTexas(float x, float z, float pad = 0) => x > TxX0 - pad && x < TxX1 + pad && z > TxZ0 - pad && z < TxZ1 + pad;
        /// Water towers: where, and whose name is on them.
        public static readonly (float x, float z, string name)[] TxTanks = { (-1196, 5440, "CEDAR GAP"), (-846, 6990, "FORT WORTH"), (186, 9000, "BIG D") };
        public static readonly List<Road> TxRoads = new List<Road>();

        // ---------- The land ----------

        static float[,] net;
        /// Metres from a spot to the nearest thing that has to stand level.
        static float TxLevel(float x, float z)
        {
            float best = 1e3f; foreach (var r in TxRoads) { if (x < r.Box.xMin - 260 || x > r.Box.xMax + 260 || z < r.Box.yMin - 260 || z > r.Box.yMax + 260) continue; best = Mathf.Min(best, r.Off(x, z, out _, out _) - r.Half); }
            void Near(Rect r) { float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz)); } foreach (var f in Freeways) { var o = f.Mid; if (o.Box.yMax < TxFrom || x < o.Box.xMin - 260 || x > o.Box.xMax + 260 || z < o.Box.yMin - 260 || z > o.Box.yMax + 260) continue; best = Mathf.Min(best, o.Off(x, z, out _, out _) - o.Half); } Near(FiveBox); Near(WorthTown); Near(DallasTown); Near(GapTown); Near(ArlingtonTown); foreach (var (n, r) in TxPlaces) Near(r); return best;
        }
        static float EastWild(float x, float z)
        {
            float outX = PocketPet.Num.Max(TxX0 - x, x - TxX1, 0), outZ = PocketPet.Num.Max(TxZ0 - z, z - TxZ1, 0), away = PocketPet.Num.Min(Mathf.Sqrt(outX * outX + outZ * outZ), RectAway(SteamboatBox, x, z), RectAway(BreckBox, x, z)), roll = 11 * N(x * 0.0052f, z * 0.0052f) + 5 * N(x * 0.014f + 9, z * 0.014f) - 5;
            // Low hills all round, real mountains to the north.
            float hills = 10 + 60 * N(x * 0.0018f + 3, z * 0.0018f) + 12 * N(x * 0.009f, z * 0.009f), high = Smooth(-3000, -4500, x) * (120 + 420 * N(x * 0.0015f, z * 0.0015f + 5)); float h = TownY + roll + Smooth(0, 700, away) * (hills + high); if (z < 4560) h = Mathf.Lerp(Wild(x, z), h, Smooth(TxFrom, 4560, z));
            float level = TxLevel(x, z); h = MtWild(x, z, Mathf.Lerp(TownY, h, Smooth(66, 210, level)));
            // The Trinity between its levees, and the lake.
            if (z > 7600 && z < 7800) h = Mathf.Lerp(h, z > 7660 && z < 7740 ? TownY - 7.5f : TownY - 4.6f, x > TxX0 - 120 && x < TxX1 + 400 ? 1 : 0); var lake = TxPlace("Lake Worth"); float lx = (x - lake.center.x) / (lake.width / 2 - 24), lz = (z - lake.center.y) / (lake.height / 2 - 30), q = lx * lx * lx * lx + lz * lz * lz * lz; if (q < 1) h = TownY - 4 * (1 - Smooth(0.55f, 1, q)); return VaGround(x, z, h);
        }
        /// The height of one point of the net.
        public static float NetY(int i, int j)
        {
            if (net == null) { net = new float[Mathf.RoundToInt((NetX1 - NetX0) / Net) + 1, Mathf.RoundToInt((NetZ1 - TxFrom) / Net) + 1]; for (int a = 0; a < net.GetLength(0); a++) for (int b = 0; b < net.GetLength(1); b++) net[a, b] = float.NaN; }
            if (float.IsNaN(net[i, j])) net[i, j] = EastWild(NetX0 + i * Net, TxFrom + j * Net); return net[i, j];
        }
        /// The land past TxFrom: on the triangle of the net you stand on, cut the same way as the shape you see (LandSkin).
        public static float East(float x, float z)
        {
            if (x <= NetX0 || x >= NetX1 || z >= NetZ1) return EastWild(x, z); float u = (x - NetX0) / Net, v = Mathf.Max(0, (z - TxFrom) / Net); int i = (int)u, j = (int)v; u -= i; v -= j; float a = NetY(i, j), b = NetY(i, j + 1), c = NetY(i + 1, j + 1), d = NetY(i + 1, j);
            if (Mathf.Abs(a - c) > Mathf.Abs(b - d)) return u + v < 1 ? a + u * (d - a) + v * (b - a) : c + (1 - u) * (b - c) + (1 - v) * (d - c); return v > u ? a + v * (b - a) + u * (c - b) : a + u * (d - a) + v * (c - d);
        }

        // ---------- Streets ----------

        static void PlanTexasRoads()
        {
            const float T = TownY; Road Go(string name, float half, bool main, bool country, float x0, float z0, float x1, float z1) { var r = LaStreet(name, half, country ? 1.4f : 3, half >= 8 ? 4 : 2, main, Mathf.Abs(x0 - x1) < 0.1f, new Vector3(x0, T, z0), new Vector3(x1, T, z1)); r.Country = country; TxRoads.Add(r); return r; }
            void In(string name, float x, float half, float z0, float z1, bool main = false, bool country = false) => Go(name, half, main, country, x, z0, x, z1); void Up(string name, float z, float half, float x0, float x1, bool main = false, bool country = false) => Go(name, half, main, country, x0, z, x1, z);
            In("I-20 East", 0, PassHalf, LaZ1, 6300, true, true); In("Lancaster Ave", 0, 9, 6300, 6960, true); In("I-30", 0, PassHalf, 6960, 8000, true, true); In("Commerce St", 0, 8, 8000, 9250, true);
            foreach (var (name, x, half) in new[] { ("Rosedale St", 120f, 7f), ("7th St", -120, 7), ("3rd St", -240, 7), ("Weatherford St", -360, 8), ("Northside Dr", -500, 8), ("Exchange Ave", -640, 7), ("28th St", -780, 8) }) In(name, x, half, 6300, 6960, half >= 8);
            foreach (var (name, x, half, to) in new[] { ("Young St", 120f, 7f, 9250f), ("Main St", -120, 7, 9250), ("Elm St", -240, 7, 9250), ("Ross Ave", -360, 8, 9250), ("McKinney Ave", -490, 7, 8830), ("Cedar Springs Rd", -620, 7, 8830), ("Lemmon Ave", -750, 8, 8830) }) In(name, x, half, 8000, to, half >= 8);
            foreach (var (name, z, half) in new[] { ("Henderson St", 6300f, 7f), ("Throckmorton St", 6420, 6), ("Houston St", 6560, 7), ("Main St", 6700, 8), ("Commerce St", 6830, 7), ("Jones St", 6960, 6) }) Up(name, z, half, 120, -780, half >= 8);
            foreach (var (name, z, half) in new[] { ("Houston St", 8000f, 7f), ("Market St", 8130, 7), ("Griffin St", 8270, 8), ("Akard St", 8410, 7), ("Ervay St", 8550, 6), ("Harwood St", 8690, 7), ("Cesar Chavez Blvd", 8830, 8) }) Up(name, z, half, 120, -750, half >= 8);
            foreach (var (name, z, half) in new[] { ("Good Latimer Expy", 8970f, 7f), ("Malcolm X Blvd", 9110, 7), ("Hall St", 9250, 6) }) Up(name, z, half, 120, -360);
            In("State Hwy 114", -1300, 7, 4700, 8410, true, true); In("Farm Rd 730", -1900, 6, 4700, 7300, false, true); Up("Farm Rd 5", 4700, 6, 0, -1900, false, true); Up("County Rd 9", 5500, 6, 0, -1900, false, true); Up("US 287", 6700, 8, -780, -1900, true, true); Up("State Hwy 360", 7300, 7, 0, -1900, true, true); Up("Dallas North Tollway", 8410, 7, -750, -1300, true, true);
            Up("N Central Expy", 8690, 7, -750, BushX, true, true); In("Bush Turnpike", BushX, 8, 8690, BushZ, true, true); Up("Bush Turnpike", BushZ, 8, FiveX, BushX, true, true); PlanHighFive();
        }
        /// Every x and z where two of its streets can cross.
        static readonly float[] TxCrossX = { 120, 0, -120, -240, -360, -490, -500, -620, -640, -750, -780, -1300, -1900, BushX }, TxCrossZ = { 4700, 5500, 6300, 6420, 6560, 6700, 6830, 6960, 7075, 7185, 7300, 8000, 8130, 8270, 8410, 8550, 8690, 8830, 8970, 9110, 9250, BushZ };

        // ---------- Blocks ----------

        static readonly (string name, float x0, float z0, float x1, float z1)[] TxKeeps =
        {
            ("Courthouse", -500, 6560, -360, 6700), ("Sundance Square", -240, 6560, -120, 6700), ("Cowtown Coliseum", -780, 6700, -640, 6830), ("Big Buck's Honky-Tonk", -640, 6830, -500, 6960), ("Stock pens", -780, 6830, -640, 6960), ("Woodall Park", -490, 8270, -360, 8410), ("Emerald Tower", -240, 8130, -120, 8270), ("Prism Tower", -360, 8270, -240, 8410), ("Eyeball plaza", -240, 8550, -120, 8690),
        };
        /// Arlington, between Fort Worth and the stadium: six streets that run on from Fort Worth to the highway, two across. Its roads,
        /// blocks and houses are added after everybody else's, so none of those change their numbers.
        static void PlanArlingtonRoads()
        {
            const float T = TownY; foreach (var (name, x, half) in new[] { ("Collins St", -120f, 7f), ("Center St", -240, 7), ("Cooper St", -360, 8), ("Fielder Rd", -500, 8), ("Davis Dr", -640, 7), ("Bowen Rd", -780, 8) }) TxRoads.Add(LaStreet(name, half, 3, half >= 8 ? 4 : 2, half >= 8, true, new Vector3(x, T, 6960), new Vector3(x, T, 7300))); foreach (var (name, z, half) in new[] { ("Abram St", 7075f, 7f), ("Division St", 7185, 8) }) TxRoads.Add(LaStreet(name, half, 3, half >= 8 ? 4 : 2, half >= 8, false, new Vector3(0, T, z), new Vector3(-780, T, z)));
        }
        static void PlanArlingtonCells(System.Action<float, float, float, float> block)
        {
            int from = Cells.Count; float[] xs = { 0, -120, -240, -360, -500, -640, -780 }, zs = { 6960, 7075, 7185, 7300 }; for (int j = 0; j < 3; j++) for (int i = 0; i < 6; i++) block(xs[i + 1], zs[j], xs[i], zs[j + 1]); for (int i = from; i < Cells.Count; i++) Cells[i].Late = true;
        }

        static void PlanTexasCells(System.Action<float, float, float, float> block)
        {
            void Grid(float[] xs, float[] zs, System.Func<float, float, bool> want) { for (int j = 0; j + 1 < zs.Length; j++) for (int i = 0; i + 1 < xs.Length; i++) { float mx = (xs[i] + xs[i + 1]) / 2, mz = (zs[j] + zs[j + 1]) / 2; if (!want(mx, mz)) continue; block(xs[i + 1], zs[j], xs[i], zs[j + 1]); foreach (var q in TxKeeps) if (mx > q.x0 && mx < q.x1 && mz > q.z0 && mz < q.z1) { var c = Cells[Cells.Count - 1]; c.Kind = Lot.Keep; c.Name = q.name; } } }
            Grid(WorthX, WorthZ, (x, z) => true); Grid(DallasX, DallasZ, (x, z) => z < 8830 || x > -360);
            // Cedar Gap: four blocks round the one light where the farm road meets the highway.
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { float x = -1300 + a * 9.5f, z = 5500 + b * 8.5f; Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(Mathf.Min(x, x + a * 78), Mathf.Min(z, z + b * 88), Mathf.Max(x, x + a * 78), Mathf.Max(z, z + b * 88)), Kind = Lot.Shops, Least = 1, Most = 1, Busy = true }); }
            const float U = 160; for (float x = TxX0; x < TxX1 - 1; x += U) for (float z = TxZ0; z < TxZ1 - 1; z += U)
                {
                    var r = Rect.MinMaxRect(x, z, x + U, Mathf.Min(z + U, TxZ1)); bool In(Rect big) => r.xMin >= big.xMin - 1 && r.xMax <= big.xMax + 1 && r.yMin >= big.yMin - 1 && r.yMax <= big.yMax + 1; bool taken = In(WorthTown) || In(DallasTown); foreach (var (n, q) in TxPlaces) taken |= In(q); if (!taken) Cells.Add(new Cell { N = Cells.Count, R = r, Kind = Lot.Range });
                }
        }

        static void TxKind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } int dice = (c.N * 7 + 3) % 5; if (z > 6960 && z < 7300) { if (x > -120) Is(z > 7185 ? Lot.Shops : Lot.Flats, 1, 2, true); else if (x < -360 && x > -500) Is(Lot.Shops, 1, 2, true); else if (x > -240 && z < 7075) Is(Lot.Flats, 1, 2, false); else Is(Lot.Homes, 1, 1, false); return; }   // Arlington
            if (z < 7200)
            {
                // Fort Worth: towers round Sundance Square, the courthouse at the top of Main Street, the Stockyards north of it.
                if (x > 0) { Is(dice < 3 ? Lot.Flats : Lot.Shops, 1, 2, true); return; } if (x > -360) { if (z > 6420 && z < 6830) Is(dice < 2 ? Lot.Tall : Lot.Mid, dice < 2 ? 12 : 4, dice < 2 ? 32 : 11, true); else Is(dice < 3 ? Lot.Shops : Lot.Mid, 2, 5, true); return; }
                if (x > -500) { Is(dice < 3 ? Lot.Flats : Lot.Shops, 1, 3, true); return; } if (z > 6560) { Is(Lot.Arts, 1, 2, true); return; } Is(Lot.Homes, 1, 1, x > -640); return;
            }
            if (z < 8130) { Is(Lot.Arts, 2, 5, true); return; }                                                        // the West End's brick warehouses
            if (z > 8830) { Is(x > 0 ? Lot.Homes : dice < 3 ? Lot.Arts : dice == 3 ? Lot.Shops : Lot.Flats, 1, 3, true); return; }  // Deep Ellum
            if (x > 0) { Is(Lot.Mid, 3, 12, true); return; } if (x > -360) { Is(Lot.Tall, x > -120 ? 14 : 28, x > -120 ? 32 : 58, true); return; } if (x > -490) { Is(Lot.Mid, 3, 14, true); return; } Is(dice < 2 ? Lot.Flats : dice < 4 ? Lot.Mid : Lot.Shops, 2, 7, true);
        }

        static void PlanTexasHomes(System.Action<float, float, bool, float, float, float[]> rows)
        {
            rows(120, 10, true, 6314, 6950, new[] { 6420f, 6560, 6700, 6830 }); rows(-780, 11, false, 6314, 6684, new[] { 6420f, 6560 }); rows(120, 10, true, 8014, 9240, new[] { 8130f, 8270, 8410, 8550, 8690, 8830, 8970, 9110 }); rows(-750, 11, false, 8014, 8394, new[] { 8130f, 8270 }); rows(-750, 11, false, 8426, 8800, new[] { 8550f, 8690 });
        }

        /// Room for a tree or a bale of hay out on the range?
        public static bool TxOpen(float x, float z, float r)
        {
            if (!InTexas(x, z, -4 - r) || z > 7590 && z < 7810) return false; foreach (var t in new[] { WorthTown, DallasTown, GapTown, ArlingtonTown }) if (Holds(t, x, z, r)) return false; foreach (var (_, q) in TxPlaces) if (Holds(q, x, z, r)) return false; foreach (var (tx, tz, _) in TxTanks) if (Mathf.Abs(x - tx) < 9 + r && Mathf.Abs(z - tz) < 9 + r) return false; return RoadAt(x, z, 3 + r) == null && !Roofed(x, z, 2 + r);
        }
        /// Right by the way in to one of its places? No fence there.
        public static bool TxGate(float x, float z) { foreach (var (_, q) in TxPlaces) if (Holds(q, x, z, 16)) return true; return Holds(ArlingtonTown, x, z, 3); }
        static bool Holds(Rect q, float x, float z, float r) => x > q.xMin - r && x < q.xMax + r && z > q.yMin - r && z < q.yMax + r;
        /// The oaks of a square of range: a clump or two, thicker along the river. Seed carries which kind.
        public static List<Joshua> OaksOf(Cell c)
        {
            var l = new List<Joshua>(); var rng = new System.Random(c.N * 29 + 11); float R() => (float)rng.NextDouble(); int clumps = 2 + rng.Next(3) + (Mathf.Abs(c.R.center.y - TrinityZ) < 260 ? 2 : 0);
            for (int k = 0; k < clumps; k++) { float cx = c.R.xMin + 14 + R() * (c.R.width - 28), cz = c.R.yMin + 14 + R() * (c.R.height - 28); int n = 2 + rng.Next(4); for (int i = 0; i < n; i++) { float x = cx + (R() - 0.5f) * 26, z = cz + (R() - 0.5f) * 26, h = 5.5f + R() * 5; if (x > c.R.xMin && x < c.R.xMax && z > c.R.yMin && z < c.R.yMax && !OnFarm(c, x, z, 3) && TxOpen(x, z, 4)) l.Add(new Joshua { At = new Vector3(x, East(x, z) - TownY, z), High = h, Seed = rng.Next(1000) }); } } return l;
        }

        /// The brush of a square of range: a crooked belt of mesquite and cedar along a dry draw, more of it scattered. Nothing here stops anybody.
        public static List<Joshua> BrushOf(Cell c)
        {
            var l = new List<Joshua>(); var rng = new System.Random(c.N * 53 + 19); float R() => (float)rng.NextDouble(); float turn = R() * 3.14f, dx = Mathf.Cos(turn), dz = Mathf.Sin(turn), mx = c.R.center.x + (R() - 0.5f) * 60, mz = c.R.center.y + (R() - 0.5f) * 60, wave = R() * 6;
            for (int i = 0; i < 62; i++)
            {
                float x, z; if (i < 40) { float s = (i - 20) * 5.6f + R() * 5, side = Mathf.Sin(s * 0.045f + wave) * 11 + (R() - 0.5f) * 9; x = mx + dx * s - dz * side; z = mz + dz * s + dx * side; } else { x = c.R.xMin + R() * c.R.width; z = c.R.yMin + R() * c.R.height; }
                float h = i % 3 == 0 ? 2.4f + R() * 1.9f : 0.8f + R() * 1.1f; int seed = rng.Next(1000); if (x > c.R.xMin && x < c.R.xMax && z > c.R.yMin && z < c.R.yMax && !OnFarm(c, x, z, 2) && TxOpen(x, z, h * 0.6f)) l.Add(new Joshua { At = new Vector3(x, East(x, z) - TownY, z), High = h, Seed = seed });
            }
            return l;
        }

        // ---------- Limits, bridges, names, map ----------

        static void PlanTexasEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float Off = PassHalf + 4; foreach (int e in new[] { -1, 1 }) { add(Rim.Fence, null, V(e * BridgeSide, BridgeZ1 - 2), V(e * Off, BridgeZ1 + 8), V(e * Off, TxZ0), V(e < 0 ? TxX0 : TxX1, TxZ0), V(e < 0 ? TxX0 : TxX1, e < 0 ? 7300 - MtRim : TxZ1)); } add(Rim.Fence, null, V(TxX0, 7300 + MtRim), V(TxX0, TxZ1)); add(Rim.Fence, null, V(TxX0, TxZ1), V(TxX1, TxZ1));
        }
        /// The bridges, and the water you can't walk into.
        static void PlanTexas(Abroad.Land l)
        {
            PlanBall(l); PlanCourt(l);
            l.Decks.Add(Deck("River bridge", BridgeSide, 0, new[] { new Vector3(0, TownY, BridgeZ0), new Vector3(0, TownY, BridgeZ1) })); foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(e * BridgeSide - 0.3f, BridgeZ0 + 1.5f, e * BridgeSide + 0.3f, BridgeZ1)), TownY - 1.2f, TownY + 30);
            foreach (var (x, half) in new[] { (0f, BridgeSide), (-1300, 9.4f) }) { l.Decks.Add(Deck("Trinity bridge", half, 0, new[] { new Vector3(x, TownY, 7596), new Vector3(x, TownY, 7804) })); foreach (int e in new[] { -1, 1 }) l.Solid(W(Rect.MinMaxRect(x + e * half - 0.3f, 7597, x + e * half + 0.3f, 7803)), TownY - 1.2f, TownY + 30); }
            foreach (var r in new[] { Rect.MinMaxRect(TxX0, 7668, TxX1, 7732) }) { l.Water.Add(W(r)); foreach (var (x, half) in new[] { (0f, BridgeSide), (-1300, 9.4f) }) l.Dry.Add(W(Rect.MinMaxRect(x - half, r.yMin, x + half, r.yMax))); }
            var k = TxPlace("Lake Worth"); l.Decks.Add(Deck("Lake dock", 1.35f, 0, new[] { new Vector3(k.xMax - 5, TownY + 0.2f, 5600), new Vector3(k.xMax - 60, TownY + 0.2f, 5600) })); l.Dry.Add(W(Rect.MinMaxRect(k.xMax - 60, 5598.7f, k.xMax - 5, 5601.3f))); for (float x = k.xMin; x < k.xMax; x += 10) { float a = float.NaN, b = 0; for (float z = k.yMin; z < k.yMax; z += 5) if (East(x + 5, z) < LakeY - 0.35f) { if (float.IsNaN(a)) a = z; b = z; } if (!float.IsNaN(a)) l.Water.Add(W(Rect.MinMaxRect(x, a, x + 10, b))); }
        }

        static void TexasDistricts(System.Action<string, float, float, float, float> D)
        {
            D("Arlington", ArlingtonTown.xMin, ArlingtonTown.yMin, ArlingtonTown.xMax, ArlingtonTown.yMax); foreach (var (name, r) in TxPlaces) D(name, r.xMin, r.yMin, r.xMax, r.yMax); foreach (var (name, x0, z0, x1, z1) in TxKeeps) D(name, x0, z0, x1, z1);
            D("Fort Worth Stockyards", -790, 6560, -500, 6975); D("Downtown Fort Worth", -360, 6300, 0, 6960); D("Fort Worth", -822, 6255, 162, 7000); D("West End", -490, 7990, 120, 8130); D("Uptown", -790, 7990, -490, 8840); D("Deep Ellum", -375, 8830, 10, 9262); D("Downtown Dallas", -490, 8130, 0, 8830); D("Dallas", -792, 7955, 162, 9700); D("The High Five", FiveBox.xMin, FiveBox.yMin, FiveBox.xMax, FiveBox.yMax); D("Richardson", -2060, 8600, -800, 9640); D("Cedar Gap", GapTown.xMin, GapTown.yMin, GapTown.xMax, GapTown.yMax); D("Trinity River", TxX0, 7580, TxX1, 7820); D("Arlington", -800, 7000, 900, 7580); D("Parker County", TxX0, TxZ0, TxX1, 6255); D("North Texas", TxX0, TxZ0, TxX1, TxZ1); D("I-20", -30, 3880, 30, TxZ0);
        }
        static void PlanTexasMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#C2CC9A", 0, NetX0, 4100, 1190, 9880); M("#D3D6A6", 0, TxX0, TxZ0, TxX1, TxZ1); foreach (var t in new[] { WorthTown, DallasTown, GapTown, ArlingtonTown }) M("#D9D3C6", 1, t.xMin, t.yMin, t.xMax, t.yMax); M("#6FA8BC", 1, TxX0, 7664, TxX1, 7736);
            var k = TxPlace("Lake Worth"); M("#6FA8BC", 1, k.xMin + 40, k.yMin + 40, k.xMax - 40, k.yMax - 40); foreach (var (n, hex) in new[] { ("Lone Star Stadium", "#BFC4C8"), ("Fair Park", "#C9D3A0"), ("Lazy T Ranch", "#B9A06F"), ("Oil field", "#CDB88A"), ("Friday night field", "#7FB05A"), ("Frontier Flags", "#C9D3A0") }) { var r = TxPlace(n); M(hex, 1, r.xMin, r.yMin, r.xMax, r.yMax); }
        }
    }
}
