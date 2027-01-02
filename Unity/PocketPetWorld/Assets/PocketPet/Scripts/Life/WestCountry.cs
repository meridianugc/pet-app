using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stands out in the country of the West, between its towns: ranches, barns, old mines and road crews' sheds along the mountain roads,
    /// farms, ponds and crops on the Texas range, power lines and boards beside the highways. This part says where; the part below makes it.
    public static partial class West
    {
        /// A place beside a mountain road. At is on the ground; -z of its own frame looks at the road.
        public struct Stop { public Vector3 At; public float Turn; public int Kind, N; public bool Walk; }
        public const int StopKinds = 9; public const float StopR = 19;
        static List<Stop> mtStops;
        public static List<Stop> MtStops { get { if (mtStops == null) { mtStops = new List<Stop>(); PlanStops(); } return mtStops; } }
        /// Highest and lowest ground within r of a spot.
        static void LieOf(float x, float z, float r, out float low, out float high) { low = high = East(x, z); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, q = i % 2 == 0 ? r : r * 0.6f, y = East(x + Mathf.Cos(a) * q, z + Mathf.Sin(a) * q); low = Mathf.Min(low, y); high = Mathf.Max(high, y); } }
        static void PlanStops()
        {
            var roads = new List<Road> { UsForty }; foreach (var r in MtRoads) if (r.Country && r.Main && r.P[0].z > 5000 && r.P[0].x < -3000) roads.Add(r); roads.Add(RabbitEars); roads.Add(HoosierPass); int n = 0;
            foreach (var r in roads) for (float s = 46; s < r.Len - 30; s += 62) for (int turn = 0; turn < 2; turn++)
                    {
                        int side = (n + turn) % 2 == 0 ? 1 : -1; bool done = false; for (float d = r.Half + 26; d < r.Half + 46 && !done; d += 5)
                        {
                            var p = r.At(s, out _); var f = r.Dir(s); f.y = 0; f.Normalize(); var right = new Vector3(f.z, 0, -f.x) * side; float x = p.x + right.x * d, z = p.z + right.z * d; if (x > -2980 || z < 4660) continue; bool walk = InValley(x, z); if (walk ? !MtOpen(x, z, 15) : InValley(x, z, StopR + 2)) continue;
                            if (RoadAt(x, z, StopR - 3) != null || RectAway(SteamTown, x, z) < 30 || RectAway(BreckTown, x, z) < 30) continue; bool near = false; foreach (var o in mtStops) near |= (o.At.x - x) * (o.At.x - x) + (o.At.z - z) * (o.At.z - z) < 56 * 56; if (near) continue;
                            LieOf(x, z, 14, out float low, out float high); if (high - low > (walk ? 0.5f : 3.4f)) continue; mtStops.Add(new Stop { At = new Vector3(x, walk ? East(x, z) : high - 0.15f, z), Turn = Mathf.Atan2(right.x, right.z) * Mathf.Rad2Deg, Kind = n % StopKinds, N = n, Walk = walk }); n++; done = true;
                        }
                        if (done) break;
                    }
        }
        public static bool AtStop(float x, float z, float pad) { foreach (var o in MtStops) if (Mathf.Abs(o.At.x - x) < StopR + pad && Mathf.Abs(o.At.z - z) < StopR + pad) return true; return false; }

        /// How thickly the firs grow here, 0 to 1: dark woods with open snow between them.
        public static float Wooded(float x, float z) => Smooth(0.42f, 0.56f, N(x * 0.0052f + 31, z * 0.0052f + 7) * 0.8f + N(x * 0.021f + 3, z * 0.021f + 12) * 0.2f);

        /// What a square of Texas range is worked for: 0 a farm, 1 a pond, 2 cotton, 3 grain bins, 4 a horse pen, 5 sunflowers; -1 open range. Everything lies within FarmR of its middle.
        public const float FarmR = 30; static readonly Dictionary<int, (int kind, float turn)> farms = new Dictionary<int, (int, float)>();
        public static int FarmOf(Cell c, out float turn)
        {
            if (farms.TryGetValue(c.N, out var was)) { turn = was.turn; return was.kind; } int kind = -1; turn = 0; float x = c.R.center.x, z = c.R.center.y;
            if (TxOpen(x, z, FarmR - 4) && c.N % 7 != 6) { LieOf(x, z, FarmR - 4, out float low, out float high); float rough = high - low; int dice = (c.N * 11 + (int)(c.R.xMin / 160)) % 8; if (rough < 0.7f) kind = dice < 6 ? dice : -1; else if (rough < 6 && dice < 4) kind = dice % 2 == 0 ? 2 : 5; }
            if (kind >= 0) { float best = 1e3f; for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(0, i * 90, 0) * Vector3.back; for (float s = 30; s < 130; s += 10) if (s < best && RoadAt(x + d.x * s, z + d.z * s, 0) != null) { best = s; turn = i * 90; } } }
            farms[c.N] = (kind, turn); return kind;
        }
        static void ForgetCountry() { mtStops = null; dzStops = null; farms.Clear(); }
        /// Is this spot of a square taken up by what the square is worked for?
        public static bool OnFarm(Cell c, float x, float z, float pad) => Mathf.Abs(x - c.R.center.x) < FarmR + pad && Mathf.Abs(z - c.R.center.y) < FarmR + pad && FarmOf(c, out _) >= 0;

        /// The steel towers that carry the lines across North Texas.
        public static List<Vector3> TxPylons() { var l = new List<Vector3>(); for (float z = 5470; z < 7560; z += 190) for (int i = 0; i < 4; i++) { float x = -1610, q = z + i * 14; if (!TxOpen(x, q, 7)) continue; l.Add(new Vector3(x, East(x, q) - TownY, q)); break; } return l; }
    }

    public partial class Town
    {
        static readonly Material MtWoodFloor = Surf.Get("snow", "#CBD5DA", 0.35f, true) ?? PineSnow, FirMidA = Pt("#284A35", 0.05f), FirMidB = Pt("#33593F", 0.05f), FirMidC = Pt("#213F2E", 0.05f), FirUnder = Pt("#1A3024", 0.02f), WoodPole = Surf.Get("timber", "#6E5A46", 0.7f), Wire = Pt("#3A3D42", 0.3f), SageTwig = Pt("#7C6A55", 0.05f), WinterGrass = Pt("#B99F68", 0.05f), WillowRed = Pt("#8C4A34", 0.1f);

        // ---------- Trees and brush, near and far ----------

        /// A fir from far off: two four-sided skirts, one white shoulder.
        static void WildFir(Kit k, Vector3 at, float h, int seed)
        {
            var m = seed % 3 == 0 ? FirFarB : FirFarA; float w = h * 0.2f; at.y -= 0.4f; for (int t = 0; t < 2; t++) { float y0 = h * (0.06f + t * 0.36f), y1 = h * (0.7f + t * 0.3f), r = w * (1 - t * 0.36f); for (int i = 0; i < 4; i++) { float a = seed + t * 0.8f + i * 1.5708f, b = a + 1.5708f; Vector3 p = at + V(Mathf.Cos(a) * r, y0, Mathf.Sin(a) * r), q = at + V(Mathf.Cos(b) * r, y0, Mathf.Sin(b) * r); k.Tri((i + t + seed) % 4 == 0 ? FirFarSnow : m, q, at + Vector3.up * y1, p, Vector2.zero, Vector2.up, Vector2.right); } }
        }
        /// The same fir as you drive by it: five ragged skirts of boughs, dark underneath, snow lying on them, a trunk.
        static void MidFir(Kit k, Vector3 at, float h, int seed)
        {
            at.y -= 0.35f; float w = h * 0.215f; k.Tube(SageTwig, at, at + Vector3.up * h * 0.3f, h * 0.016f, 4, false); const int T = 5; for (int t = 0; t < T; t++)
            {
                float u = t / (float)T, y0 = h * (0.1f + u * 0.78f), y1 = Mathf.Min(h, y0 + h * 0.36f), r = w * Mathf.Pow(1 - u, 0.8f) * (0.94f + 0.12f * ((seed + t * 3) % 4) / 3f); var m = (seed + t) % 3 == 0 ? FirMidA : (seed + t) % 3 == 1 ? FirMidB : FirMidC; const int N = 12; var top = at + Vector3.up * y1; var mid = at + Vector3.up * (y0 + h * 0.05f);
                Vector3 On(int i) { i %= N; float a = i * Mathf.PI * 2 / N + seed * 0.7f + t * 0.5f, q = r * (i % 2 == 0 ? 0.95f + 0.16f * ((i * 5 + seed + t) % 5) / 4f : 0.66f); return at + V(Mathf.Cos(a) * q, y0 - (i % 2 == 0 ? r * 0.2f : -r * 0.06f), Mathf.Sin(a) * q); }
                for (int i = 0; i < N; i++) { var p = On(i); var q = On(i + 1); k.Tri(m, q, top, p, Vector2.zero, Vector2.up, Vector2.right); if (i % 2 == 0) k.Tri(FirUnder, On(i + N - 1), p, q, Vector2.zero, Vector2.up, Vector2.right); if (i % 2 == 0 && (i * 3 + seed + t) % 5 < 4) { var up = Vector3.up * 0.09f + (p - at - Vector3.up * y0) * 0.03f; var l = Vector3.Lerp(On(i + N - 1), top, 0.34f); var n = Vector3.Lerp(q, top, 0.34f); var o = Vector3.Lerp(p, top, 0.14f); k.Tri(FirFarSnow, n + up, Vector3.Lerp(p, top, 0.78f) + up, o + up, Vector2.zero, Vector2.up, Vector2.right); k.Tri(FirFarSnow, o + up, Vector3.Lerp(p, top, 0.78f) + up, l + up, Vector2.zero, Vector2.up, Vector2.right); } }
            }
        }
        /// Dry grass and twigs that stick up out of the snow; every third one is a red willow.
        static void SnowBrush(Kit k, Vector3 at, float h, int seed)
        {
            bool willow = seed % 3 == 0; int n = willow ? 9 : 7; var m = willow ? WillowRed : seed % 3 == 1 ? WinterGrass : SageTwig; at.y -= 0.08f; if (willow) h *= 2.1f; for (int i = 0; i < n; i++) { float a = i * 2.4f + seed; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x) * (willow ? 0.022f : 0.035f) * (0.7f + h); Vector3 b = at + o * h * 0.1f, t = at + o * h * (0.3f + 0.12f * (i % 3)) + Vector3.up * h * (0.75f + 0.12f * (i % 3)); k.Tri(m, b - s, t, b + s, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, b + s, t, b - s, Vector2.right, Vector2.up, Vector2.zero); }
        }
        /// A juniper of the dry foothills, or a scrub oak.
        static void FootTree(Kit k, Vector3 at, float h, int seed) { var leaf = seed % 3 == 0 ? FarOakLeaf2 : seed % 3 == 1 ? FarOakLeaf : FirFarB; at.y -= 0.3f; k.Dome(leaf, at + Vector3.up * h * 0.12f, h * 0.42f, h * 0.88f, 6, 3); if (seed % 2 == 0) k.Dome(leaf, at + V(h * 0.34f, h * 0.06f, h * 0.1f), h * 0.3f, h * 0.55f, 5, 2); }

        /// Every tree of a square of wild woods, the same ones near and far. Kind 0 a fir, 1 a juniper of the foothills.
        static IEnumerable<(Vector3 at, float h, int seed, int kind)> WoodsOf(float x0, float z0, int n)
        {
            var rng = new System.Random(n * 71 + 3); float R() => (float)rng.NextDouble(); const float U = 13.5f; int many = Mathf.FloorToInt(WoodSize / U);
            for (int i = 0; i < many; i++) for (int j = 0; j < many; j++)
                {
                    float x = x0 + (i + R()) * U, z = z0 + (j + R()) * U, dice = R(), h = 9 + R() * 9; int seed = rng.Next(900); float w = West.Wooded(x, z); bool may = dice < 0.035f + w * 0.66f; yield return (Vector3.zero, 0, 0, -1); if (!may) continue;
                    if (West.InValley(x, z, 6) || West.InTexas(x, z, 34) || x < West.NetX0 || z < West.TxFrom || West.RoadAt(x, z, 11) != null || West.OnRun(x, z)) continue; float y = West.East(x, z); if (y > West.TownY + 390 - (seed % 80)) continue; if (West.AtStop(x, z, 2)) continue;
                    bool snow = MtLand(V(x, y, z), Vector3.up) != null; if (!snow && x < -3200) continue; if (!snow && dice > 0.03f + w * 0.4f) continue; yield return (V(x, y - West.TownY, z), snow ? h : 3.5f + h * 0.22f, seed, snow ? 0 : 1);
                }
        }
        IEnumerator WildFarSteps(float x0, float z0, int seed)
        {
            var k = new Kit(); int n = 0; foreach (var (at, h, s, kind) in WoodsOf(x0, z0, seed)) { if (Pace.Long) yield return null; if (kind < 0) continue; if (kind == 0) WildFir(k, at, h, s); else FootTree(k, at, h, s); n++; } if (n == 0) yield break; var up = Steps(k, root, "Woods", false); while (up.MoveNext()) yield return null;
        }
        IEnumerator WildNearSteps(float x0, float z0, int seed)
        {
            var k = new Kit(); int n = 0; foreach (var (at, h, s, kind) in WoodsOf(x0, z0, seed)) { if (Pace.Long) yield return null; if (kind < 0) continue; if (kind == 0) MidFir(k, at, h, s); else FootTree(k, at, h, s); n++; }
            // Rock that breaks through the slopes, drifts in its lee, brush in the open.
            var rocks = new SnowPile(); var snow = new SnowPile(); var rng = new System.Random(seed * 17 + 5); float R() => (float)rng.NextDouble(); for (int i = 0; i < 260; i++)
            {
                if (Pace.Long) yield return null; float x = x0 + R() * WoodSize, z = z0 + R() * WoodSize, big = R(); if (West.InValley(x, z, 8) || West.InTexas(x, z, 8) || x < West.NetX0 || West.RoadAt(x, z, 13) != null || West.OnRun(x, z) || West.AtStop(x, z, 3)) continue; float y = West.East(x, z); var at = V(x, y - West.TownY, z); bool white = MtLand(V(x, y, z), Vector3.up) != null; float steep = Mathf.Abs(West.East(x + 8, z) - y) + Mathf.Abs(West.East(x, z + 8) - y);
                if (i < 46) { if (steep < 1.6f && i > 12) continue; float r = 1.1f + big * big * 4.2f; Crag(rocks, at - Vector3.up * r * 0.3f, r, r * (0.9f + R() * 0.5f), rng.Next(200), r > 3 ? 11 : 9, r > 3 ? 6 : 5); if (white) snow.Heap(at + Vector3.up * r * 0.62f, r * 0.62f, r * 0.17f + 0.08f, 1, 0, 9, 4); n++; }
                else if (white) SnowBrush(k, at, 0.5f + big * 0.6f, rng.Next(900)); else RangeTuft(k, at, 0.4f + big * 0.5f, rng.Next(900));
            }
            if (n == 0) yield break; rocks.Build(root, PineRock, "Outcrops"); yield return null; snow.Build(root, PineSnow, "Snow on them"); yield return null; var up = Steps(k, root, "Woods", false); while (up.MoveNext()) yield return null;
        }
        /// Both looks of the wild woods; the far one steps aside while the near one is up.
        void PlanWildWoods()
        {
            int s = 0; for (float x = West.NetX0; x < -2300; x += WoodSize) for (float z = West.TxFrom; z < West.NetZ1; z += WoodSize)
                {
                    float a = x, b = z; int n = s++; var far = Put("Woods " + n, x, z, x + WoodSize, z + WoodSize, 2300, West.TownY, t => t.WildFarSteps(a, b, n)); far.Hi = 1e5f; var near = Put("Woods close " + n, x, z, x + WoodSize, z + WoodSize, 110, West.TownY, t => t.WildNearSteps(a, b, n)); near.Hi = 1e5f;
                    void Swap(Parcel p, bool up) { if (p == near && far.Root != null && far.Ready) far.Root.gameObject.SetActive(!up); if (p == far && up && near.Ready && far.Root != null) far.Root.gameObject.SetActive(false); } far.Shown = Swap; near.Shown = Swap;
                }
        }

        // ---------- Beside the mountain roads ----------

        void PlanCountry()
        {
            PlanDesertLife(); PlanSnowLife(); PlanPeakLife(); const float T = West.TownY; foreach (var q in West.MtStops) { var stop = q; Put("Mountain stop " + q.Kind, q.At.x - 20, q.At.z - 20, q.At.x + 20, q.At.z + 20, 560, T, t => t.MtStopSteps(stop)).Hi = 1e5f; }
            // Power lines: along every road over the mountains and every country road of Texas.
            void Lines(West.Road r, int side, bool snowy) { for (float d = 0; d < r.Len - 1; d += 176) { var road = r; float a = d; var m = r.At(Mathf.Min(d + 88, r.Len), out _); Put("Power line", m.x - 100, m.z - 100, m.x + 100, m.z + 100, 340, T, t => t.PowerLineSteps(road, a, a + 176, side, snowy)).Hi = 1e5f; } }
            foreach (var r in West.MtPass) if (r.Half >= West.MtHalf) Lines(r, r == West.RabbitEars ? 1 : -1, true); foreach (var r in West.MtRoads) if (r.Country && r.Main && r.P[0].x < -3000 && r.P[0].z > 5000) Lines(r, 1, true);
            foreach (var r in West.TxRoads) if (r.Country && r.Len > 300 && r.Half <= 8) Lines(r, 1, false);
            var py = West.TxPylons(); for (int i = 0; i < py.Count; i++) { var at = py[i]; var next = i + 1 < py.Count && (py[i + 1] - at).magnitude < 420 ? py[i + 1] : at; Put("Steel tower", at.x - 9, at.z - 9, at.x + 9, at.z + 9, 1100, T, t => t.PylonSteps(at, next)).Hi = 1e5f; }
            // Boards for the drivers.
            foreach (var (name, s, side, top, under, hex) in new[] {
                ("I-20 East", 260f, 1, "BIG BUCK'S HONKY-TONK", "FORT WORTH STOCKYARDS", "#B5281E"), ("I-20 East", 620, -1, "BUBBA'S BRISKET", "SMOKED 14 HOURS  ·  EXIT NOW", "#7A2E1E"), ("I-20 East", 980, 1, "LAZY T RANCH", "RIDE WITH US", "#5A3526"), ("I-20 East", 1320, -1, "LONE STAR STADIUM", "SUNDAY NIGHT LIGHTS", "#1F3E7A"), ("I-20 East", 1760, 1, "ROW MOTORS TEXAS", "TRUCKS. BIG ONES.", "#22262C"),
                ("I-30", 160, -1, "STATE FAIR OF TEXAS", "HOWDY, FOLKS!", "#B5281E"), ("I-30", 420, 1, "REUNION TOWER", "SEE IT ALL FROM 560 FEET", "#1F6B6B"), ("State Hwy 114", 420, 1, "CEDAR GAP DINER", "PIE SINCE 1948", "#2F6B4A"), ("State Hwy 114", 1500, -1, "FRIDAY NIGHT FOOTBALL", "GO GAPPERS", "#3A2A7A"), ("State Hwy 114", 2500, 1, "THE HIGH FIVE", "5 LEVELS  ·  STAY CALM", "#22262C"), ("US 287", 500, 1, "LAKE WORTH", "BOATS  ·  BAIT  ·  BEER", "#1F5E8A") })
            {
                var r = West.TxRoads.Find(o => o.Name == name && o.Len > s + 20); if (r == null) continue; var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); var right = V(d.z, 0, -d.x) * side; bool ok = false; Vector3 at = p; for (float o = r.Half + 19; o < r.Half + 40 && !ok; o += 5) { at = p + right * o; ok = West.TxOpen(at.x, at.z, 8); } if (!ok) continue; at.y = West.East(at.x, at.z) - T; var spot = at; float yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg - side * 14; string a = top, b = under, c = hex; Put("Roadside board", at.x - 8, at.z - 8, at.x + 8, at.z + 8, 520, T, t => t.BigBoardSteps(spot, yaw, a, b, c)).Hi = 1e5f;
            }
        }

        /// Wooden poles with a crossarm, three wires hanging from one to the next.
        IEnumerator PowerLineSteps(West.Road r, float s0, float s1, int side, bool snowy)
        {
            var k = new Kit(); const float U = 44, High = 9.6f; float lat = r.Half + r.Walk + (snowy ? 8 : 10.5f);
            bool At(int i, out Vector3 at, out Quaternion q) { float s = i * U + 12; at = Vector3.zero; q = Quaternion.identity; if (s > r.Len - 6) return false; var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); at = p + V(d.z, 0, -d.x) * lat * side; q = Quaternion.LookRotation(d); if (snowy ? West.RoadAt(at.x, at.z, 4) != null || West.InValley(at.x, at.z) && !West.MtOpen(at.x, at.z, 0.8f) || MtLand(at, Vector3.up) == null : !West.TxOpen(at.x, at.z, 1) || West.TxGate(at.x, at.z)) return false; at.y = West.East(at.x, at.z) - West.TownY; return true; }
            for (int i = Mathf.CeilToInt((s0 - 12) / U); i * U + 12 < s1; i++)
            {
                if (i < 0 || !At(i, out var at, out var q)) continue; var spot = at; var turn = q; k.Beside(t => PocketPet.Pole.Stand(t, snowy ? "power-snow" : "power", spot - Vector3.up * 0.2f, turn, High + 0.6f, Vector3.forward, null, (post, bulb, glare) =>
                {
                    post.Cyl(WoodPole, -Vector3.up, 0.17f, High + 1.6f, 9, true, 0.5f, 0.12f); post.Box(WoodPole, V(0, High, 0.13f), V(2.5f, 0.14f, 0.11f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) post.Tube(PineIron, V(e * 0.75f, High, 0.13f), V(0, High - 0.75f, 0.1f), 0.022f, 4, false); foreach (float x in new[] { -1.12f, 0.35f, 1.12f }) post.Cyl(Pt("#7C95A0", 0.7f), V(x, High + 0.07f, 0.13f), 0.055f, 0.17f, 6);
                    if (snowy) { post.Box(PineSnow, V(0, High + 0.09f, 0.13f), V(2.4f, 0.05f, 0.1f), 0, 0.5f, true, true); post.Dome(PineSnow, V(0, High + 0.58f, 0), 0.14f, 0.1f, 7, 2); } post.Cyl(Pt("#8E959A", 0.5f), V(0.3f, High - 2.1f, 0), 0.2f, 0.85f, 9);
                }));
                for (int j = i + 1; j <= i + 3; j++) { if (!At(j, out var to, out var q2)) continue; foreach (float x in new[] { -1.12f, 0.35f, 1.12f }) { Vector3 a = at + q * V(x, High + 0.05f, 0.13f), b = to + q2 * V(x, High + 0.05f, 0.13f); var last = a; const int N = 7; float sag = (b - a).magnitude * 0.022f; for (int n = 1; n <= N; n++) { float u = n / (float)N; var p = Vector3.Lerp(a, b, u) - Vector3.up * (4 * u * (1 - u) * sag); k.Tube(Wire, last, p, 0.022f, 3, false); last = p; } } break; }
                if (Pace.Long) yield return null;
            }
            var up = Steps(k, root, "Lines", false); while (up.MoveNext()) yield return null;
        }

        /// A lattice tower of the big lines, 30 metres, its six wires running on to the next.
        IEnumerator PylonSteps(Vector3 at, Vector3 next)
        {
            var k = new Kit(); var steel = Pt("#A3AAAE", 0.5f); const float H = 30; float Wide(float y) => y < 19 ? Mathf.Lerp(3.4f, 0.85f, y / 19) : 0.85f - (y - 19) * 0.05f; Vector3 C(int i, float y) { float w = Wide(y); return at + V(i == 0 || i == 3 ? -w : w, y, i < 2 ? -w : w); }
            for (int i = 0; i < 4; i++) { k.Block(Sf("concrete", "#B9B3A6"), C(i, 0) - Vector3.up * 0.6f, V(0.8f, 0.9f, 0.8f)); Solids.Add(new Rect(C(i, 0).x - 0.4f, C(i, 0).z - 0.4f, 0.8f, 0.8f)); float y = 0; while (y < H - 0.5f) { float t = Mathf.Min(H, y + Mathf.Max(2.1f, Wide(y) * 1.7f)); k.Tube(steel, C(i, y), C(i, t), 0.09f, 4, false); k.Tube(steel, C(i, y), C((i + 1) % 4, t), 0.045f, 3, false); k.Tube(steel, C((i + 1) % 4, y), C(i, t), 0.045f, 3, false); k.Tube(steel, C(i, t), C((i + 1) % 4, t), 0.045f, 3, false); y = t; } } yield return null;
            var hangs = new List<Vector3>(); foreach (var (y, reach) in new[] { (20f, 5.4f), (24.2f, 4.4f), (28.4f, 3.4f) }) foreach (int e in new[] { -1, 1 }) { var tip = V(e * reach, y, 0); foreach (int f in new[] { -1, 1 }) { k.Tube(steel, at + V(e * Wide(y), y, f * Wide(y)), at + tip, 0.06f, 4, false); k.Tube(steel, at + V(e * Wide(y), y + 1.5f, f * Wide(y)), at + tip, 0.045f, 3, false); } var low = tip - Vector3.up * 1.5f; k.Tube(Pt("#6E8790", 0.7f), at + tip, at + low, 0.09f, 6); hangs.Add(low); }
            if (next != at) foreach (var h in hangs) { Vector3 a = at + h, b = next + h, last = a; const int N = 12; float sag = (b - a).magnitude * 0.03f; for (int n = 1; n <= N; n++) { float u = n / (float)N; var p = Vector3.Lerp(a, b, u) - Vector3.up * (4 * u * (1 - u) * sag); k.Tube(Wire, last, p, 0.035f, 3, false); last = p; } if (Pace.Long) yield return null; }
            var up = Steps(k, root, "Tower"); while (up.MoveNext()) yield return null;
        }

        /// A painted board on steel legs with lamps along its foot.
        IEnumerator BigBoardSteps(Vector3 at, float yaw, string top, string under, string hex)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var steel = Pt("#5E656B", 0.45f); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(e * 3.4f, -0.8f, -0.4f), P(e * 3.4f, 9.6f, -0.4f), 0.2f, 10); k.Tube(steel, P(e * 3.4f, 5, -0.4f), P(e * 3.4f, -0.4f, -3), 0.09f, 6, false); var s = P(e * 3.4f, 0, -0.4f); Solids.Add(new Rect(s.x - 0.25f, s.z - 0.25f, 0.5f, 0.5f)); }
            k.Box(Sf("timber", "#8A7A66"), P(0, 7.2f, -0.18f), V(12.4f, 5, 0.16f), yaw, 0.5f, true, true); k.Box(Pt(hex, 0.3f), P(0, 7.2f, -0.05f), V(12, 4.6f, 0.12f), yaw, 0.5f, true, true); k.Box(Pt("#F2E6C8", 0.3f), P(0, 5.55f, 0.03f), V(12, 0.14f, 0.04f), yaw, 0.5f, true, true); k.Box(steel, P(0, 4.6f, 0.6f), V(12, 0.06f, 1), yaw, 0.5f, true, true);
            for (int i = 0; i < 4; i++) { float x = -4.5f + i * 3; k.Tube(steel, P(x, 4.6f, 0.9f), P(x, 4.9f, 1.6f), 0.03f, 5); lit.Box(Shapes.Glow(Shapes.Hex("#FFF0C8")), P(x, 4.98f, 1.55f), V(0.5f, 0.1f, 0.2f), yaw, 0.5f, true, true); } Sign(P(0, 7.8f, 0.06f), yaw, top, hex, 11.2f, 1.9f, root); Sign(P(0, 6.2f, 0.06f), yaw, under, hex, 10.6f, 0.9f, root);
            lit.Build(root, "Lamps", false, true); var up = Steps(k, root, "Board"); while (up.MoveNext()) yield return null;
        }

        /// Whatever is made round zero goes to a spot, turned: its shapes and what's solid of it.
        void SetDown(Vector3 at, float yaw, System.Action<Transform> make)
        {
            int s = Solids.Count, m = Map.Count, c = Rooftops.Climbs.Count; var g = new GameObject("Farm building").transform; g.SetParent(root, false); make(g); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); Rooftops.Climbs.RemoveRange(c, Rooftops.Climbs.Count - c);
            Rect Turn(Rect r) { float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f; foreach (float x in new[] { r.xMin, r.xMax }) foreach (float z in new[] { r.yMin, r.yMax }) { var p = at + g.localRotation * V(x, 0, z); x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); } return Rect.MinMaxRect(x0, z0, x1, z1); }
            for (int i = s; i < Solids.Count; i++) Solids[i] = Turn(Solids[i]); for (int i = m; i < Map.Count; i++) Map[i] = (Turn(Map[i].area), Map[i].color, Map[i].layer);
        }

        /// An elk: tan body, dark neck, pale rump; the bulls carry antlers.
        static void Elk(Kit k, Vector3 at, float yaw, int seed, bool grazing)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var fur = Pt(seed % 2 == 0 ? "#A3835C" : "#957650", 0.1f); var dark = Pt("#4E3A2A", 0.1f); var pale = Pt("#DCCBA6", 0.1f); var horn = Pt("#B79F7C", 0.25f); bool bull = seed % 4 == 0;
            k.Tube(fur, P(0, 1.2f, -0.8f), P(0, 1.22f, 0), 0.34f, 10, true, 0.38f); k.Tube(fur, P(0, 1.22f, 0), P(0, 1.27f, 0.7f), 0.38f, 10, true, 0.34f); k.Dome(pale, P(0, 1.08f, -0.98f), 0.24f, 0.34f, 8, 3); Vector3 neck = P(0, 1.36f, 0.62f), poll = grazing ? P(0, 0.72f, 1.36f) : P(0, 1.98f, 1.12f), nose = grazing ? P(0, 0.2f, 1.56f) : P(0, 1.84f, 1.56f); k.Tube(dark, neck, poll, 0.29f, 9, true, 0.17f); k.Tube(dark, poll, nose, 0.15f, 8, true, 0.08f);
            foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -0.72f, 0.58f }) { k.Tube(fur, P(e * 0.2f, 1.15f, z), P(e * 0.18f, 0.6f, z + (z < 0 ? -0.09f : 0.03f)), 0.14f, 7, false, 0.065f); k.Tube(dark, P(e * 0.18f, 0.6f, z + (z < 0 ? -0.09f : 0.03f)), P(e * 0.18f, -0.1f, z), 0.055f, 6, false, 0.045f); } var side = q * V(e, 0, 0); var up = grazing ? q * V(0, 0.6f, 0.75f) : Vector3.up; k.Tube(fur, poll + side * 0.1f + up * 0.05f, poll + side * 0.3f + up * 0.14f, 0.05f, 5, true, 0.01f); if (!bull) continue; var b0 = poll + side * 0.08f + up * 0.12f; var b1 = b0 + side * 0.36f + up * 0.42f - q * V(0, 0, 0.35f); var b2 = b1 + side * 0.1f + up * 0.6f; k.Tube(horn, b0, b1, 0.035f, 5, false, 0.03f); k.Tube(horn, b1, b2, 0.03f, 5, true, 0.01f); for (int i = 0; i < 4; i++) { var p = i < 2 ? Vector3.Lerp(b0, b1, 0.2f + i * 0.5f) : Vector3.Lerp(b1, b2, 0.1f + (i - 2) * 0.4f); k.Tube(horn, p, p + q * V(0, 0, 0.34f) + up * 0.24f, 0.022f, 4, true, 0.006f); } }
        }
        static void SnowHay(Kit k, SnowPile snow, Vector3 at, float yaw) { HayRoll(k, at, yaw); snow.Heap(at + Vector3.up * 1.56f, 0.72f, 0.26f, 0.9f, -yaw, 10, 4); }
        /// A fence of split rails laid in crossed pairs, no post in the ground: the kind in every mountain pasture.
        static void BuckRail(Kit k, SnowPile snow, Vector3 a, Vector3 b)
        {
            var wood = Surf.Get("timber", "#7A6650", 0.7f); float len = (b - a).magnitude; var d = (b - a) / len; var s = V(d.z, 0, -d.x); int n = Mathf.Max(1, Mathf.RoundToInt(len / 3.4f)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); foreach (int e in new[] { -1, 1 }) k.Tube(wood, p + s * e * 0.75f - Vector3.up * 0.2f, p - s * e * 0.18f + Vector3.up * 1.35f, 0.06f, 6); if (i == n) break; var q = Vector3.Lerp(a, b, (i + 1) / (float)n); foreach (var (o, y) in new[] { (0f, 1.2f), (0.26f, 0.8f), (0.48f, 0.38f) }) k.Tube(wood, p + s * o + Vector3.up * y, q + s * o + Vector3.up * y, 0.05f, 5); k.Box(PineSnow, (p + q) / 2 + Vector3.up * 1.27f, V(0.09f, 0.06f, (q - p).magnitude), Quaternion.LookRotation(d), Vector2.one, true, true); }
        }

        /// One place beside a mountain road.
        IEnumerator MtStopSteps(West.Stop o)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var snow = new SnowPile(); var rocks = new SnowPile(); var at = V(o.At.x, o.At.y - West.TownY, o.At.z); float yaw = o.Turn; var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); int n = o.N; var log = Surf.Get("timber", "#7A5A3E", 0.6f); var grey = Surf.Get("boards", "#83776A", 1); var tin = Sf("corrugated", "#8C6E5C", 2); if (Pace.Long) yield return null; if (Pace.Long) yield return null;
            void Solid(float x, float z, float hx, float hz) { var u = q * V(hx, 0, 0); var v = q * V(0, 0, hz); var c = P(x, 0, z); float w = Mathf.Abs(u.x) + Mathf.Abs(v.x), d = Mathf.Abs(u.z) + Mathf.Abs(v.z); Solids.Add(new Rect(c.x - w, c.z - d, w * 2, d * 2)); } void B(Material m, float x, float y, float z, float sx, float sy, float sz, float turn = 0) => k.Box(m, P(x, y, z), V(sx, sy, sz), yaw + turn, 0.5f, true, true); if (Pace.Long) yield return null; if (Pace.Long) yield return null;
            void Tree(float x, float z, float h) { var c = P(x, -0.25f, z); Fir(k, k, c, h, h * 0.24f, n * 7 + (int)(x * 3), 9, 0.75f, true); Solids.Add(new Rect(c.x - 0.35f, c.z - 0.35f, 0.7f, 0.7f)); }
            // Off the valley floor the ground is made level with a bank of snow.
            if (!o.Walk) { k.Cyl(PineSnow, at - Vector3.up * 4, 25, 4, 30, true, 0.5f, 17); for (int i = 0; i < 14; i++) { float a = i * 0.45f; if (Pace.Long) yield return null; if (Pace.Long) yield return null; snow.Heap(P(Mathf.Cos(a) * 16.4f, -0.3f, Mathf.Sin(a) * 16.4f), 2.2f, 0.5f + i % 3 * 0.25f, 0.7f, i * 40); } }
            yield return null;
            switch (o.Kind)
            {
                case 0:     // a homestead with its smoke, its wood and its gate
                    InPine(() => Cabin(P(0, 0, -1), yaw, 11 + n % 3, 8, 3.6f, "#8C5E3C", MtHomeRoof[n % 4], null, null)); yield return null; LogPile(k, P(-11, 0, 3), yaw, 4, false, 7); if (Pace.Long) yield return null; snow.Heap(P(-11, 1.7f, 3), 2.6f, 0.3f, 0.7f, -yaw); if (Pace.Long) yield return null; Solid(-11, 3, 3.4f, 2.4f); Tree(-13, 11, 13); Tree(11.5f, 9, 11); Tree(14, -2, 9); SnowMan(k, P(7, 0, -9), yaw + 180, n); BuckRail(k, snow, P(-15, 0, -13), P(-3, 0, -13)); BuckRail(k, snow, P(3, 0, -13), P(15, 0, -13)); break;
                case 1:     // the red barn and its silo
                    SetDown(P(3, 0, -4), yaw, g => Barn(g, Vector3.zero, 11, 17)); yield return null; SetDown(P(12.5f, 0, 6), yaw, g => Silo(g, Vector3.zero, 2.6f, 13)); if (Pace.Long) yield return null; if (Pace.Long) yield return null; for (int i = 0; i < 6; i++) { SnowHay(k, snow, P(-7 - i % 3 * 2.1f, 0, 6 + i / 3 * 2.6f), yaw + 90); } Solid(-9.1f, 7.3f, 3, 2.3f); BuckRail(k, snow, P(-15, 0, -12), P(-5, 0, -12)); BuckRail(k, snow, P(-15, 0, -12), P(-15, 0, 2)); foreach (var (x, z, c) in new[] { (-10f, -6f, "#6B3E22"), (-7.5f, -3, "#1E1A18") }) { Horse(k, P(x, 0, z), yaw + x * 40, c, x < -8, n); var h = P(x, 0, z); if (Pace.Long) yield return null; Solids.Add(new Rect(h.x - 0.6f, h.z - 0.6f, 1.2f, 1.2f)); } break; if (Pace.Long) yield return null;
                case 2:     // hay put up for the winter, and who comes to steal it
                    SetDown(P(4, 0, 4), yaw, g => HayBarn(g, Vector3.zero, 16, 9)); yield return null; for (int i = 0; i < 6; i++) { if (Pace.Long) yield return null; var e = P(-13 + i * 4.3f, 0, -5 - i * 7 % 5); Elk(k, e, i * 77 + n * 30, i, i % 3 != 0); if (Pace.Long) yield return null; Solids.Add(new Rect(e.x - 0.5f, e.z - 0.5f, 1, 1)); } Tree(-13, 10, 12); Tree(-9, 13, 9); break; if (Pace.Long) yield return null;
                case 3:     // an A-frame somebody comes up to on weekends
                    InPine(() => AFrame(P(1, 0, -1), yaw, MtHomeWall[n % 6])); yield return null; FirePit(k, P(-8.5f, 0, -7)); for (int i = 0; i < 3; i++) { float a = i * 100 + 40; Adirondack(k, P(-8.5f, 0, -7) + q * Quaternion.Euler(0, a, 0) * V(0, 0, 2.6f), yaw + a + 180, i % 2 == 0 ? "#2F5D8A" : "#B3342B", i == 1); } Solid(-8.5f, -7, 0.9f, 0.9f); if (Pace.Long) yield return null; if (Pace.Long) yield return null; Tree(11, -4, 12); Tree(-11.5f, 5, 14); Tree(9.5f, 9, 10); break;
                case 4:     // what is left of a gold mine: the headframe over the shaft, the ore bin, the waste it left
                {
                    foreach (int e in new[] { -1, 1 }) { k.Tube(grey, P(e * 2.4f, -0.5f, 1.6f), P(e * 1.1f, 13, 3), 0.24f, 6); k.Tube(grey, P(e * 2.4f, -0.5f, 5.4f), P(e * 1.1f, 13, 4.2f), 0.24f, 6); k.Tube(grey, P(e * 2.7f, -0.5f, 13), P(e * 1.1f, 12.4f, 4.4f), 0.22f, 6); for (int i = 0; i < 4; i++) { float y = 0.6f + i * 3, t = y / 13.5f, u = (y + 3) / 13.5f; k.Tube(grey, P(e * Mathf.Lerp(2.4f, 1.1f, t), y, Mathf.Lerp(1.6f, 3, t)), P(e * Mathf.Lerp(2.4f, 1.1f, u), y + 3, Mathf.Lerp(5.4f, 4.2f, u)), 0.1f, 5); k.Tube(grey, P(-e * Mathf.Lerp(2.4f, 1.1f, t), y, Mathf.Lerp(1.6f, 3, t)), P(e * Mathf.Lerp(2.4f, 1.1f, u), y + 3, Mathf.Lerp(1.6f, 3, u)), 0.1f, 5); } }
                    B(grey, 0, 13.1f, 3.6f, 3.2f, 0.3f, 2.4f); k.Tube(PineIron, P(-0.14f, 14.3f, 3.6f), P(0.14f, 14.3f, 3.6f), 1.1f, 20, false); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6; k.Tube(PineIron, P(0, 14.3f + Mathf.Sin(a) * 1.05f, 3.6f + Mathf.Cos(a) * 1.05f), P(0, 14.3f - Mathf.Sin(a) * 1.05f, 3.6f - Mathf.Cos(a) * 1.05f), 0.05f, 4); } snow.Heap(P(0, 13.25f, 3.6f), 1.5f, 0.3f, 0.7f, -yaw); Solid(0, 3.5f, 2.7f, 2.4f); yield return null;
                    B(grey, 9, 3.2f, 5, 6, 6.4f, 7); foreach (int e in new[] { -1, 1 }) { Vector3 a = P(9 + e * 3.6f, 6.3f, 1.1f), b = P(9 + e * 3.6f, 6.3f, 8.9f), c = P(9, 8.9f, 8.9f), d = P(9, 8.9f, 1.1f); Sheet(k, tin, a, b, c, d); if (e > 0) Sheet(k, PineSnow, a + Vector3.up * 0.2f, b + Vector3.up * 0.2f, c + Vector3.up * 0.2f, d + Vector3.up * 0.2f); } foreach (float z in new[] { 1.5f, 8.5f }) k.Tri(grey, P(6, 6.4f, z), P(9, 8.8f, z), P(12, 6.4f, z), Vector2.zero, Vector2.up, Vector2.right); foreach (float z in new[] { 1.5f, 8.5f }) k.Tri(grey, P(12, 6.4f, z), P(9, 8.8f, z), P(6, 6.4f, z), Vector2.zero, Vector2.up, Vector2.right); B(Pt("#1D1916"), 9, 1.4f, 1.46f, 2.2f, 2.8f, 0.08f); Solid(9, 5, 3.1f, 3.6f); for (int i = 0; i < 9; i++) B(grey, 5.9f, 0.6f + i * 0.7f, 2.4f + i * 0.6f, 0.05f, 0.09f, 1.4f);
                    foreach (int e in new[] { -1, 1 }) k.Tube(PineIron, P(-14, 0.12f, -4 + e * 0.35f), P(6, 0.12f, -4 + e * 0.35f), 0.04f, 4); for (int i = 0; i < 24; i++) B(log, -13.6f + i * 0.85f, 0.04f, -4, 0.2f, 0.12f, 1.3f); foreach (float x in new[] { -7.5f, -5.4f, -3.3f }) { B(PineIron, x, 0.85f, -4, 1.6f, 0.9f, 0.95f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(PineIron, P(x + f * 0.5f, 0.32f, -4 + e * 0.3f), P(x + f * 0.5f, 0.32f, -4 + e * 0.42f), 0.2f, 10); Crag(rocks, P(x, 1.15f, -4), 0.62f, 0.5f, n + (int)x, 8, 4); } Solid(-5.4f, -4, 3, 0.6f); for (int i = 0; i < 6; i++) { Crag(rocks, P(-11 + i % 3 * 3.4f, -0.5f, 5 + i / 3 * 4), 3.2f, 2.4f + i % 2, i + n, 10, 5); snow.Heap(P(-11 + i % 3 * 3.4f, 1.6f + i % 2 * 0.8f, 5 + i / 3 * 4), 1.7f, 0.4f, 1, i * 40); } Solid(-7.6f, 7, 5.4f, 4.4f); Sign(P(0, 2.4f, -10), yaw + 180, "GLORY HOLE MINE  ·  1887", "#5A3E2B", 4.6f, 0.8f, root); foreach (int e in new[] { -1, 1 }) k.Tube(log, P(e * 2, -0.3f, -9.9f), P(e * 2, 2.9f, -9.9f), 0.09f, 7); break;
                }
                case 5:     // the road crew: a dome of sand, a plow ready to go out
                {
                    var cap = Pt("#C9CFD4", 0.4f); k.Cyl(Sf("concrete", "#B4AFA5"), P(4, 0, 5), 7, 1.8f, 28, false); k.Dome(cap, P(4, 1.8f, 5), 7.2f, 6.2f, 28, 7); snow.Heap(P(4, 5.2f, 5), 5.2f, 3.1f, 1, 0, 20, 6, 0.04f); B(Pt("#1B1714"), 4, 2.1f, -1.9f, 4.4f, 4.2f, 0.7f); B(PineRubble, 4, 4.3f, -2, 5, 0.3f, 0.9f); for (int i = 0; i < 3; i++) snow.Heap(P(2.4f + i * 1.6f, 0, -3.4f), 1.1f, 0.5f, 0.7f, i * 60); Solid(4, 5, 6, 6); yield return null;
                    var orange = Pt("#E8792B", 0.55f); var black = Pt("#1D1F22", 0.35f); float px = -8, pz = -4; B(black, px, 0.95f, pz, 1.1f, 0.35f, 7.2f); B(orange, px, 2.1f, pz - 1.9f, 2.4f, 1.7f, 2); B(Pt("#26333B", 0.9f), px, 2.6f, pz - 1.95f, 2.46f, 0.75f, 1.5f); B(orange, px, 1.7f, pz - 3.2f, 2, 1.1f, 1.1f); B(orange, px, 2, pz + 1.5f, 2.5f, 1.6f, 4.2f); snow.Heap(P(px, 2.7f, pz + 1.5f), 1.4f, 0.7f, 1.5f, -yaw); B(Shapes.Glow(Shapes.Hex("#FFB43C")), px, 3.1f, pz - 1.9f, 0.9f, 0.18f, 0.3f); foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -2.6f, 1.2f, 2.7f }) k.Tube(black, P(px + e * 1.02f, 0.55f, pz + z), P(px + e * 1.28f, 0.55f, pz + z), 0.55f, 16); B(Shapes.Glow(Shapes.Hex("#FFF3D0")), px + e * 0.75f, 1.6f, pz - 3.78f, 0.3f, 0.22f, 0.05f); }
                    for (int i = 0; i < 5; i++) { float a0 = i * 18, a1 = a0 + 18; Vector3 E(float a, float x) => P(px + x, 0.15f + Mathf.Sin(a * Mathf.Deg2Rad) * 1.15f, pz - 4.9f - x * 0.22f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.55f); Sheet(k, i == 0 ? black : Pt("#E3B52E", 0.5f), E(a0, -1.9f), E(a0, 1.9f), E(a1, 1.9f), E(a1, -1.9f)); } Solid(px, pz - 0.6f, 1.9f, 4.6f); Sign(P(-8, 2.6f, 9), yaw + 180, "ROAD CREW  ·  KEEP CLEAR", "#C8641E", 4.2f, 0.8f, root); foreach (int e in new[] { -1, 1 }) k.Tube(log, P(-8 + e * 1.8f, -0.3f, 9.1f), P(-8 + e * 1.8f, 3.1f, 9.1f), 0.08f, 7); break;
                }
                case 6:     // the gate of a big ranch, elk in its meadow
                    foreach (int e in new[] { -1, 1 }) { k.Tube(log, P(e * 4.4f, -0.5f, -9), P(e * 4.4f, 5.6f, -9), 0.26f, 10); if (Pace.Long) yield return null; if (Pace.Long) yield return null; k.Tube(log, P(e * 5.4f, -0.5f, -9), P(e * 4.6f, 2.6f, -9), 0.16f, 8); Solid(e * 4.4f, -9, 0.3f, 0.3f); snow.Heap(P(e * 4.4f, 5.6f, -9), 0.32f, 0.2f); BuckRail(k, snow, P(e * 5.8f, 0, -9), P(e * 17, 0, -9)); } k.Tube(log, P(-6, 5.2f, -9), P(6, 5.2f, -9), 0.24f, 10); B(PineSnow, 0, 5.47f, -9, 11.6f, 0.12f, 0.3f); Sign(P(0, 4.3f, -9.05f), yaw + 180, n % 2 == 0 ? "RIVER BEND RANCH" : "TWIN PINES RANCH", "#4A3222", 5.4f, 0.8f, root); if (Pace.Long) yield return null; if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) k.Tube(PineIron, P(e * 2.2f, 5.1f, -9), P(e * 2.2f, 4.7f, -9), 0.02f, 4);
                    for (int i = 0; i < 9; i++) { var e = P(-13 + i * 3.3f, 0, 1 + i * 5 % 11); Elk(k, e, i * 61 + n * 20, i + 1, i % 3 != 1); Solids.Add(new Rect(e.x - 0.5f, e.z - 0.5f, 1, 1)); if (Pace.Long) yield return null; } break;
                case 7:     // a trailhead: the map under its little roof, sleds on a rack, a bench
                    foreach (int e in new[] { -1, 1 }) k.Tube(log, P(e * 1.7f, -0.3f, -5), P(e * 1.7f, 2.9f, -5), 0.12f, 8); if (Pace.Long) yield return null; if (Pace.Long) yield return null; B(Pt("#3E5A44"), 0, 1.7f, -5, 3.2f, 1.6f, 0.12f); B(Pt("#E9E0C4"), -0.7f, 1.75f, -5.08f, 1.4f, 1.2f, 0.03f); for (int i = 0; i < 4; i++) B(Pt(new[] { "#2E7D46", "#2F6FB8", "#23262A", "#C8372D" }[i]), -1.1f + i * 0.28f, 1.5f + i % 2 * 0.4f, -5.1f, 0.1f, 0.5f, 0.02f, 0); B(Pt("#E9E0C4"), 0.85f, 1.75f, -5.08f, 1.2f, 1.2f, 0.03f); foreach (int e in new[] { -1, 1 }) { Vector3 a = P(-2.2f, 2.8f, -5 + e * 0.95f), b = P(2.2f, 2.8f, -5 + e * 0.95f), c = P(2.2f, 3.5f, -5), d = P(-2.2f, 3.5f, -5); if (Pace.Long) yield return null; if (Pace.Long) yield return null; Sheet(k, log, a, b, c, d); var u = Vector3.up * 0.16f; Sheet(k, PineSnow, a + u, b + u, c + u, d + u); } Solid(0, -5, 1.8f, 0.2f); Sign(P(0, 4.1f, -5), yaw + 180, n % 2 == 0 ? "WALTON CREEK TRAIL" : "QUANDARY TRAIL", "#5A3E2B", 4, 0.6f, root);
                    B(grey, 9, 1.2f, 4, 2, 2.6f, 2); foreach (int e in new[] { -1, 1 }) Sheet(k, tin, P(9 + e * 1.3f, 2.4f, 2.7f), P(9 + e * 1.3f, 2.4f, 5.3f), P(9, 3.2f, 5.3f), P(9, 3.2f, 2.7f)); if (Pace.Long) yield return null; if (Pace.Long) yield return null; snow.Heap(P(9, 2.75f, 4), 1.2f, 0.5f, 1, 0); B(Pt("#3A2A20"), 9, 1.1f, 2.97f, 0.9f, 2, 0.05f); Solid(9, 4, 1.1f, 1.1f); for (int i = 0; i < 3; i++) { Sleigh(k, P(-11 + i * 3, 0, 4), yaw + 20); } Solid(-8, 4, 4.2f, 1.6f); Tree(-13, -5, 11); Tree(13, -5, 13); Tree(2, 10, 15); Tree(-4, 12, 12); break;
                default:    // an old cabin nobody has lived in for a hundred years, its roof half in
                    for (int i = 0; i < 9; i++) { float y = 0.18f + i * 0.33f, gap = i < 6 ? 1 : 0; if (Pace.Long) yield return null; if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) { k.Tube(grey, P(e * 3.4f, y + 0.16f, -2.9f), P(e * 3.4f, y + 0.16f, 3 - (i > 6 && e > 0 ? 3 : 0)), 0.17f, 7); if (e > 0 || gap == 0) k.Tube(grey, P(-3.7f, y, e * 2.6f), P(3.7f, y, e * 2.6f), 0.17f, 7); else { k.Tube(grey, P(-3.7f, y, -2.6f), P(-0.6f, y, -2.6f), 0.17f, 7); k.Tube(grey, P(0.6f, y, -2.6f), P(3.7f, y, -2.6f), 0.17f, 7); } } } foreach (var (x, z) in new[] { (-3.4f, 0f), (3.4f, 0), (0, 2.6f), (-2, -2.6f), (2, -2.6f) }) Solid(x, z, Mathf.Abs(x) > 3 ? 0.2f : 1.5f, Mathf.Abs(x) > 3 ? 2.8f : 0.2f); if (Pace.Long) yield return null; if (Pace.Long) yield return null;
                    for (int i = 0; i < 7; i++) { float z = -2.8f + i * 0.95f; k.Tube(grey, P(-3.9f, 3, z), P(0, 4.9f, z), 0.08f, 5); if (i < 3) k.Tube(grey, P(3.9f, 3, z), P(0, 4.9f, z), 0.08f, 5); else if (i < 6) k.Tube(grey, P(2.6f, 0.3f, z), P(0.4f, 3.4f, z + 0.3f), 0.08f, 5); } k.Tube(grey, P(0, 4.9f, -3), P(0, 4.9f, 3), 0.13f, 7); Sheet(k, grey, P(-3.9f, 3.1f, -3), P(-3.9f, 3.1f, 3), P(0, 5, 3), P(0, 5, -3)); if (Pace.Long) yield return null; Sheet(k, PineSnow, P(-3.9f, 3.3f, -3), P(-3.9f, 3.3f, 3), P(0, 5.2f, 3), P(0, 5.2f, -3)); if (Pace.Long) yield return null; snow.Heap(P(1.6f, 0, 1), 1.7f, 1.2f); snow.Heap(P(-4.4f, 0, 1), 2, 0.9f, 1.4f, -yaw); BuckRail(k, snow, P(-14, 0, -8), P(-3, 0, -8)); BuckRail(k, snow, P(5, 0, -8), P(11, 0, -7)); k.Tube(PineIron, P(6.9f, 0.7f, 0.3f), P(7.1f, 0.7f, 0.3f), 0.75f, 18, false); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI / 5; if (Pace.Long) yield return null; k.Tube(grey, P(7, 0.7f + Mathf.Sin(a) * 0.72f, 0.3f + Mathf.Cos(a) * 0.72f), P(7, 0.7f - Mathf.Sin(a) * 0.72f, 0.3f - Mathf.Cos(a) * 0.72f), 0.035f, 4); } Tree(-10, 7, 14); if (Pace.Long) yield return null; Tree(9, 9, 12); Tree(12, 5, 9); break;
            }
            yield return null; for (int i = 0; i < 26; i++) { if (Pace.Long) yield return null; float a = i * 2.4f + n, d = 6 + i * 0.4f; SnowBrush(k, P(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d - 1), 0.45f + i % 4 * 0.12f, i + n); }
            var pines = PinesUp(); if (Pace.Long) yield return null; while (pines.MoveNext()) yield return null; rocks.Build(root, PineRock, "Rock"); yield return null; snow.Build(root, PineSnow, "Snow"); yield return null; lit.Build(root, "Lit", false, true); yield return null; var up = Steps(k, root, "Stop"); while (up.MoveNext()) yield return null;
        }

        // ---------- On the Texas range ----------

        /// A white farmhouse with a deep porch. -z of its frame is the front.
        void FarmHouse(Kit k, Kit lit, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, P(x, y, z), V(sx, sy, sz), yaw, 0.5f, true, true); var wall = Surf.Get("siding", new[] { "#F1EDE2", "#E9DDB8", "#C9D6D4", "#D9C3A6" }[seed % 4]) ?? Pt("#F1EDE2"); var trim = Pt("#F7F4EC", 0.3f); var tin = Sf("corrugated", seed % 2 == 0 ? "#8E949A" : "#7A3A30"); var glass = Pt("#3A4A55", 0.9f); var plank = Surf.Get("planks", "#9A8468"); const float W = 13, D = 8.4f, H = 3.4f;
            B(Sf("stone", "#B9AB92") ?? plank, 0, 0.2f, D / 2, W + 0.1f, 0.8f, D + 0.1f); B(wall, 0, 0.5f + H / 2, D / 2, W, H, D); k.Gable(tin, wall, P(0, 0.5f + H, D / 2), W, D, 3, yaw, 0.6f); B(wall, 0, 0.5f + H + 1, 1.2f, 3, 2, 2.6f); k.Gable(tin, wall, P(0, 0.5f + H + 2, 1.2f), 2.8f, 3, 1.1f, yaw + 90, 0.3f); B(trim, 0, 5, -0.12f, 1.3f, 1.4f, 0.06f); B(glass, 0, 5, -0.16f, 1, 1.1f, 0.04f);
            B(plank, 0, 0.42f, -1.4f, W, 0.16f, 2.8f); Sheet(k, tin, P(-W / 2 - 0.3f, 3.1f, -3), P(W / 2 + 0.3f, 3.1f, -3), P(W / 2 + 0.3f, 3.95f, 0), P(-W / 2 - 0.3f, 3.95f, 0)); for (int i = 0; i < 6; i++) { float x = -W / 2 + 0.3f + i * (W - 0.6f) / 5; k.Box(trim, P(x, 1.75f, -2.65f), V(0.16f, 2.6f, 0.16f), yaw); if (i == 5 || i == 2) continue; foreach (float y in new[] { 0.72f, 1.25f }) B(trim, x + (W - 0.6f) / 10, y, -2.65f, (W - 0.6f) / 5, 0.07f, 0.07f); for (int j = 1; j < 8; j++) B(trim, x + j * (W - 0.6f) / 40, 0.98f, -2.65f, 0.04f, 0.5f, 0.04f); } for (int i = 0; i < 2; i++) B(plank, 0, 0.12f + i * 0.16f, -3.4f + i * 0.35f, 2.2f, 0.16f, 0.4f);
            B(Pt(new[] { "#A6332B", "#2F6B5A", "#2F4F7A", "#C9912E" }[seed % 4], 0.4f), 0, 1.55f, -0.04f, 1, 2.1f, 0.08f); foreach (float x in new[] { -4.6f, -2.3f, 2.3f, 4.6f }) { B(trim, x, 1.95f, -0.03f, 1.35f, 1.75f, 0.08f); B(glass, x, 1.95f, -0.08f, 1.1f, 1.5f, 0.04f); B(trim, x, 1.95f, -0.11f, 1.1f, 0.05f, 0.03f); foreach (int e in new[] { -1, 1 }) B(Pt("#3E5A50", 0.2f), x + e * 0.88f, 1.95f, -0.04f, 0.36f, 1.7f, 0.06f); } foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { 2.4f, 6 }) { B(trim, e * (W / 2 + 0.03f), 1.95f, z, 0.08f, 1.7f, 1.3f); B(glass, e * (W / 2 + 0.07f), 1.95f, z, 0.04f, 1.45f, 1.05f); } foreach (float x in new[] { -3.6f, 0, 3.6f }) { B(trim, x, 1.95f, D + 0.03f, 1.3f, 1.7f, 0.08f); B(glass, x, 1.95f, D + 0.07f, 1.05f, 1.45f, 0.04f); }
            k.Block(Sf("brick", "#8E4A38"), P(W / 2 - 1.6f, 3.4f, D * 0.62f), V(0.9f, 4.6f, 0.9f), yaw); lit.Box(Shapes.Glow(Shapes.Hex("#FFE0A0")), P(1.1f, 2.75f, -0.1f), V(0.2f, 0.3f, 0.16f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { B(plank, e * 5.2f, 0.85f, -1.4f, 0.6f, 0.08f, 0.55f); B(plank, e * 5.2f, 1.25f, -1.12f, 0.6f, 0.8f, 0.06f); }
            var a = P(-W / 2 - 0.1f, 0, -2.8f); var b = P(W / 2 + 0.1f, 0, D + 0.1f); var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); Solids.Add(r); Map.Add((r, MapBlock, 3));
        }
        static void Tractor(Kit k, Vector3 at, float yaw, string hex)
        {
            var q = Quaternion.Euler(0, yaw, 0); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, at + q * V(x, y, z), V(sx, sy, sz), yaw, 0.5f, true, true); var c = Pt(hex, 0.55f); var tyre = Pt("#1C1D1F", 0.1f); var hub = Pt("#E3C24A", 0.4f); B(c, 0, 1.25f, 1.1f, 0.8f, 0.8f, 1.9f); B(Pt("#1A1B1D", 0.3f), 0, 1.25f, 2.07f, 0.6f, 0.55f, 0.04f); B(Pt("#26333B", 0.9f), 0, 2.05f, -0.5f, 1.35f, 1.15f, 1.4f); B(c, 0, 2.7f, -0.5f, 1.55f, 0.14f, 1.65f); B(c, 0, 1.2f, -0.6f, 1.3f, 0.6f, 1.5f); k.Tube(Pt("#1A1B1D", 0.3f), at + q * V(0.28f, 1.6f, 1.2f), at + q * V(0.28f, 2.7f, 1.2f), 0.05f, 7);
            foreach (int e in new[] { -1, 1 }) { void Wheel(float z, float r, float w) { k.Tube(tyre, at + q * V(e * 0.72f, r, z), at + q * V(e * (0.72f + w), r, z), r, 20); k.Tube(hub, at + q * V(e * 0.74f, r, z), at + q * V(e * (0.74f + w), r, z), r * 0.52f, 14); } Wheel(-0.75f, 0.88f, 0.5f); Wheel(1.5f, 0.52f, 0.32f); B(c, e * 0.96f, 1.86f, -0.75f, 0.55f, 0.07f, 1.5f); foreach (float y in new[] { 1.5f }) B(Shapes.Glow(Shapes.Hex("#FFF3C4")), e * 0.28f, y, 2.09f, 0.18f, 0.12f, 0.03f); }
        }

        /// What a square of range is worked for.
        IEnumerator FarmSteps(Kit k, Kit small, West.Cell c)
        {
            int kind = West.FarmOf(c, out float yaw); if (kind < 0) yield break; var q = Quaternion.Euler(0, yaw, 0); float cx = c.R.center.x, cz = c.R.center.y; int n = c.N; Vector3 P(float x, float z, float up = 0) { var p = q * V(x, 0, z); p.x += cx; p.z += cz; p.y = West.East(p.x, p.z) - West.TownY + up; return p; } void Solid(Vector3 a, float r) => Solids.Add(new Rect(a.x - r, a.z - r, r * 2, r * 2)); var tin = Sf("corrugated", "#A3A9AD"); var steel = Pt("#8E959A", 0.5f);
            if (kind == 0)
            {
                var lit = new Kit(); FarmHouse(k, lit, P(-11, -10), yaw, n); lit.Build(root, "Porch lamp", false, true); yield return null; SetDown(P(13, 2), yaw, g => Barn(g, Vector3.zero, 11, 17, false)); yield return null; var s = P(23.5f, 10); k.Cyl(tin, s - Vector3.up * 0.4f, 2.4f, 12.4f, 22, false); for (float y = 1; y < 12; y += 1.2f) k.Ring(steel, s + Vector3.up * y, 2.42f, 0.07f, 22); k.Dome(Pt("#A9AFB2", 0.55f), s + Vector3.up * 12, 2.5f, 1.6f, 22, 4); SolidRound(new Vector2(s.x, s.z), 2.4f, 2.4f); Tractor(k, P(3, 4), yaw + 160, n % 2 == 0 ? "#2F7A3A" : "#B5382E"); Solid(P(3, 4), 1.5f); yield return null;
                LiveOak(k, P(-22, -14), 9, n); yield return null; LiveOak(k, P(-14, 12), 8, n + 3); yield return null; var f = P(-2, -19); k.Tube(Pt("#EDEDE8", 0.5f), f, f + Vector3.up * 8, 0.05f, 7); var fl = f + Vector3.up * 7.9f; var o = q * Vector3.right; Sheet(k, Pt("#23407E", 0.2f), fl, fl - Vector3.up * 1.2f, fl - Vector3.up * 1.2f + o * 0.7f, fl + o * 0.7f); Sheet(k, Pt("#F4F2EA", 0.2f), fl + o * 0.7f, fl - Vector3.up * 0.6f + o * 0.7f, fl - Vector3.up * 0.6f + o * 2, fl + o * 2); Sheet(k, Pt("#B5281E", 0.2f), fl - Vector3.up * 0.6f + o * 0.7f, fl - Vector3.up * 1.2f + o * 0.7f, fl - Vector3.up * 1.2f + o * 2, fl - Vector3.up * 0.6f + o * 2);
                var tank = P(-22, 3, 0.8f); k.Tube(Pt("#F1F2F0", 0.5f), tank - o * 1.5f, tank + o * 1.5f, 0.55f, 14); foreach (int e in new[] { -1, 1 }) k.Box(steel, tank + o * e - Vector3.up * 0.5f, V(0.2f, 0.7f, 0.8f), yaw); Solid(tank, 0.9f); for (int i = 0; i < 6; i++) { var h = P(3 + i % 3 * 2.2f, 21 + i / 3 * 2); HayRoll(k, h, yaw); } { var a = P(5.2f, 22); Solids.Add(new Rect(a.x - (yaw % 180 == 0 ? 3 : 1.8f), a.z - (yaw % 180 == 0 ? 1.8f : 3), yaw % 180 == 0 ? 6 : 3.6f, yaw % 180 == 0 ? 3.6f : 6)); } for (int i = 0; i < 14; i++) { float x = -18 + i * 1.1f; if (Mathf.Abs(x + 11) > 1.6f) SunPlant(small, P(x, -14.5f), 0.7f, i, 2); }
            }
            else if (kind == 1)
            {
                // A stock pond behind its bank of earth, cattails round it, a dead tree in it, cows come down to drink.
                float up = 0; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; up = Mathf.Max(up, P(Mathf.Cos(a) * 16, Mathf.Sin(a) * 12).y); } up = Mathf.Max(up, P(0, 0).y) + 0.35f; const int N = 28; Vector3 E(int i, float s, float y) { float a = i * Mathf.PI * 2 / N, w = 1 + 0.12f * Mathf.Sin(a * 3 + n); var p = P(Mathf.Cos(a) * 16 * s * w, Mathf.Sin(a) * 12 * s * w); p.y = y; return p; }
                for (int i = 0; i < N; i++) { Vector3 G(int j) { var p = E(j, 1.34f, 0); p.y = West.East(p.x, p.z) - West.TownY - 0.1f; return p; } Vector2 U(Vector3 v) => new Vector2(v.x, v.z) / 2; void F(Material m, Vector3 a, Vector3 b, Vector3 d, Vector3 e) => k.Quad(m, a, b, d, e, U(a), U(b), U(d), U(e)); F(TxGreen, G(i), E(i, 1.1f, up + 0.45f), E(i + 1, 1.1f, up + 0.45f), G(i + 1)); F(TxEarth, E(i, 1.1f, up + 0.45f), E(i, 0.96f, up - 0.1f), E(i + 1, 0.96f, up - 0.1f), E(i + 1, 1.1f, up + 0.45f)); var c0 = E(0, 0, up); k.Tri(TxWater, c0, E(i + 1, 1, up), E(i, 1, up), U(c0), U(E(i + 1, 1, up)), U(E(i, 1, up))); }
                { bool flat = yaw % 180 == 0; SolidRound(new Vector2(cx, cz), flat ? 18.4f : 13.8f, flat ? 13.8f : 18.4f); } yield return null; var reed = LeafMat("8FA25A"); var brown = Pt("#6B4A2E", 0.1f); for (int i = 0; i < 150; i++) { float a = i * 0.618f * Mathf.PI * 2; if (Mathf.Sin(a * 2 + n) < -0.2f) continue; var p = E(0, 0, up); float s = 0.9f + i % 5 * 0.03f; var d = P(Mathf.Cos(a) * 16 * s, Mathf.Sin(a) * 12 * s); d.y = up - 0.1f; float h = 1.2f + i % 4 * 0.25f; var w = V(0.03f, 0, 0.02f); small.Tri(reed, d - w, d + V(0.1f, h, 0.05f), d + w, Vector2.zero, Vector2.up, Vector2.right); small.Tri(reed, d + w, d + V(0.1f, h, 0.05f), d - w, Vector2.right, Vector2.up, Vector2.zero); if (i % 3 == 0) small.Tube(brown, d + V(0.08f, h * 0.8f, 0.04f), d + V(0.1f, h * 0.8f + 0.2f, 0.05f), 0.03f, 5); if (Pace.Long) yield return null; }
                var snag = E(3, 0.4f, up); k.Tube(OakBark, snag - Vector3.up, snag + V(0.4f, 4.4f, 0.2f), 0.2f, 7, false, 0.08f); for (int i = 0; i < 4; i++) k.Tube(OakBark, snag + V(0.1f * i, 1.8f + i * 0.7f, 0.05f * i), snag + V(Mathf.Cos(i * 1.7f) * 1.5f, 3 + i * 0.7f, Mathf.Sin(i * 1.7f) * 1.5f), 0.07f, 5, false, 0.02f); for (int i = 0; i < 4; i++) { var w = P(-24 + i * 1.5f, -14 + i * 9); Cow(k, w, i * 80 + n * 10, n + i, i % 2 == 0); Solid(w, 0.6f); yield return null; } StreetOak(k, P(24, 16), n); yield return null;
            }
            else if (kind == 2 || kind == 5)
            {
                // Fifteen rows that follow the ground: cotton ready to pick, or sunflowers all looking one way.
                for (int row = 0; row < 15; row++) { float x = -27 + row * 3.85f; Vector3 last = P(x, -28); for (float z = -26; z <= 28; z += 2) { var p = P(x, z); var w = q * V(0.62f, 0, 0); var lift = Vector3.up * 0.16f; k.Quad(TxEarth, last - w - lift, last + lift, p + lift, p - w - lift, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(TxEarth, last + lift, last + w - lift, p + w - lift, p + lift, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); foreach (float u in kind == 2 ? new[] { 0f, 1 } : new[] { 0.5f }) SunPlant(small, Vector3.Lerp(last, p, u / 2 + 0.2f) + lift * 0.8f, kind == 2 ? 0.75f : 1.7f, row * 31 + (int)(z * 3), kind == 2 ? 0 : 1, yaw); last = p; } if (Pace.Long) yield return null; }
                if (n % 2 == 0) { var t = P(29.8f, -18); Tractor(k, t, yaw, "#2F7A3A"); Solid(t, 1.4f); }
            }
            else if (kind == 3)
            {
                // Steel bins with an auger leaning on them, a grain truck's worth of spill, a shed.
                for (int i = 0; i < 4; i++) { float r = i == 1 ? 5 : 4, h = i == 1 ? 9 : 6.6f; var b = P(-15 + i * 10, 4 + i % 2 * 3); k.Cyl(tin, b - Vector3.up * 0.4f, r, h + 0.4f, 28, false); for (float y = 1; y < h; y += 1.1f) k.Ring(steel, b + Vector3.up * y, r + 0.03f, 0.06f, 28); k.Cyl(Pt("#B4BABD", 0.55f), b + Vector3.up * h, r + 0.15f, 1.9f, 28, true, 0.5f, 0.7f); k.Cyl(steel, b + Vector3.up * (h + 1.9f), 0.7f, 0.4f, 12); for (float y = 0.4f; y < h; y += 0.4f) k.Box(steel, b + q * V(0, y, -r - 0.16f), V(0.5f, 0.04f, 0.04f), yaw); SolidRound(new Vector2(b.x, b.z), r, r); if (Pace.Long) yield return null; }
                var foot = P(-5, -12, 0.6f); var top = P(-5, 6, 11); k.Tube(Pt("#C8502E", 0.4f), foot, top, 0.22f, 10); k.Tube(steel, P(-6.4f, -5), Vector3.Lerp(foot, top, 0.55f), 0.07f, 6); k.Tube(steel, P(-3.6f, -5), Vector3.Lerp(foot, top, 0.55f), 0.07f, 6); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#1C1D1F"), P(-5 + e * 1.4f, -5, 0.45f) - q * V(0.12f, 0, 0), P(-5 + e * 1.4f, -5, 0.45f) + q * V(0.12f, 0, 0), 0.45f, 14); k.Cyl(Surf.Get("weave", "#D9B86A", 1.5f), P(-5, -13), 2.2f, 0.7f, 16, false, 0.5f, 0.1f); Solid(P(-5, -5), 1.5f); Tractor(k, P(9, -12), yaw + 100, "#B5382E"); Solid(P(9, -12), 1.5f); yield return null; SetDown(P(-20, -15), yaw, g => HayBarn(g, Vector3.zero, 12, 8, false)); StreetOak(k, P(24, -14), n + 1);
            }
            else
            {
                // A round pen and a paddock with horses, a run-in shed, a line of trees against the wind.
                var wood = Surf.Get("timber", "#8A7660", 0.7f); float y0 = P(0, 0).y; var a = P(-26, -4); var b = P(8, 24); var pen = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); RailPen(k, pen, 4, 1, true, land: true); string[] coats = { "#6B3E22", "#8A4B24", "#1E1A18", "#B7B1A8", "#9A6236" }; for (int i = 0; i < 5; i++) { var h = V(Mathf.Lerp(pen.xMin + 4, pen.xMax - 4, i * 0.24f), 0, Mathf.Lerp(pen.yMin + 4, pen.yMax - 4, i * 3 % 5 * 0.24f)); h.y = West.East(h.x, h.z) - West.TownY; Horse(k, h, i * 77 + n, coats[(i + n) % 5], i % 2 == 0, i * 2); Solid(h, 0.6f); yield return null; }
                SetDown(P(19, 8), yaw, g => Stable(g, Vector3.zero, 13, 6, false)); var o = P(17, -14); for (int i = 0; i < 20; i++) { float t = i * Mathf.PI / 10, u = t + Mathf.PI / 10; Vector3 R(float w, float y) => o + V(Mathf.Cos(w) * 7, y, Mathf.Sin(w) * 7); if (i == 15) continue; k.Tube(wood, R(t, -0.2f), R(t, 1.6f), 0.06f, 6); foreach (float y in new[] { 0.5f, 1, 1.5f }) k.Tube(wood, R(t, y), R(u, y), 0.04f, 5, false); for (int j = 0; j < 4; j++) { var p = Vector3.Lerp(R(t, 0), R(u, 0), j / 3f); SolidRound(new Vector2(p.x, p.z), 0.16f, 0.16f); } } for (int i = 0; i < 5; i++) { StreetOak(k, P(-28 + i * 7, -14 - i % 2), n + i); yield return null; }
            }
        }
        void StreetOak(Kit k, Vector3 at, int seed) => LiveOak(k, at, 6.5f + seed % 3, seed);
        /// 0 cotton, 1 a sunflower, 2 a garden flower.
        static void SunPlant(Kit k, Vector3 at, float h, int seed, int kind, float yaw = 0)
        {
            var leaf = LeafMat(kind == 0 ? "7C6B45" : "6E8F3E"); for (int i = 0; i < 4; i++) { float a = i * 1.57f + seed; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x) * h * 0.13f; Vector3 b = at + Vector3.up * h * (0.12f + 0.16f * i), t = b + o * h * 0.42f + Vector3.up * h * 0.2f; k.Tri(leaf, b - s, t, b + s, Vector2.zero, Vector2.up, Vector2.right); k.Tri(leaf, b + s, t, b - s, Vector2.right, Vector2.up, Vector2.zero); if (kind == 0) { var w = Pt("#F6F3EA", 0.05f); var u = Vector3.up * 0.16f; var c = t - u * 0.4f; k.Tri(w, c - s * 0.9f, c + u, c + s * 0.9f, Vector2.zero, Vector2.up, Vector2.right); k.Tri(w, c + s * 0.9f, c + u, c - s * 0.9f, Vector2.right, Vector2.up, Vector2.zero); } }
            if (kind == 0) return; var head = at + Vector3.up * h; k.Tube(leaf, at, head, 0.025f, 3, false); if (kind == 2) { k.Dome(Pt(new[] { "#D2503A", "#E2A83A", "#B85AA0", "#F1ECE0" }[seed & 3], 0.1f), head, 0.12f, 0.12f, 6, 2); return; } var f = Quaternion.Euler(-12, yaw + 180, 0); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4, b = a + 0.3f, d = a - 0.3f; k.Tri(Pt("#F0B92B", 0.1f), head + f * V(Mathf.Cos(d) * 0.1f, Mathf.Sin(d) * 0.1f, 0), head + f * V(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, 0), head + f * V(Mathf.Cos(b) * 0.1f, Mathf.Sin(b) * 0.1f, 0), Vector2.zero, Vector2.up, Vector2.right); k.Tri(Pt("#F0B92B", 0.1f), head + f * V(Mathf.Cos(b) * 0.1f, Mathf.Sin(b) * 0.1f, 0), head + f * V(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, 0), head + f * V(Mathf.Cos(d) * 0.1f, Mathf.Sin(d) * 0.1f, 0), Vector2.right, Vector2.up, Vector2.zero); } k.Box(Pt("#4A3018", 0.1f), head, V(0.22f, 0.22f, 0.06f), f, Vector2.one, true, true);
        }
        /// The farm as you see it from the next road over.
        static void FarFarm(Kit k, West.Cell c)
        {
            int kind = West.FarmOf(c, out float yaw); if (kind != 0 && kind != 3 && kind != 4) return; var q = Quaternion.Euler(0, yaw, 0); bool turned = yaw % 180 != 0; float y = West.East(c.R.center.x, c.R.center.y) - West.TownY; void House(float x, float z, float w, float d, float h, string wall, string roof, bool ridgeZ) { var m = V(c.R.center.x, y, c.R.center.y) + q * V(x, 0, z); if (turned) { (w, d) = (d, w); ridgeZ = !ridgeZ; } var r = new Rect(m.x - w / 2, m.z - d / 2, w, d); var a = Pt(wall, 0.15f); k.Block(a, m - Vector3.up * 0.3f, V(w, h + 0.3f, d), 0, 0.5f, false); FarGable(k, a, Pt(roof, 0.3f), r, y + h, ridgeZ, 0.42f); }
            if (kind == 0) { House(-11, -5.8f, 13, 8.4f, 3.9f, "#F1EDE2", "#8E949A", false); House(13, 10.5f, 11, 17, 6, "#9E3B2F", "#4A4E54", true); k.Cyl(Pt("#A3A9AD", 0.5f), V(c.R.center.x, y, c.R.center.y) + q * V(23.5f, 0, 10), 2.4f, 13, 8); } else if (kind == 3) for (int i = 0; i < 4; i++) k.Cyl(Pt("#A3A9AD", 0.5f), V(c.R.center.x, y, c.R.center.y) + q * V(-15 + i * 10, 0, 4 + i % 2 * 3), i == 1 ? 5 : 4, i == 1 ? 10 : 7.6f, 8); else House(19, 11, 13, 6, 3.8f, "#7A5236", "#2F4F3E", false);
        }
    }
}
