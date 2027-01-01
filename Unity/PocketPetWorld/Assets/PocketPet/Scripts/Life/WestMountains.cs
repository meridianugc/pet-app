using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The mountains, north of Texas and east of the desert: US 40 climbs out of the Antelope Valley to Steamboat Springs, goes on over
    /// Rabbit Ears Pass to Breckenridge, and Highway 9 comes down from there to Fort Worth. Both towns lie on level valley floors at the
    /// height of everything else; their ski hills, the snow slopes behind them and the ranges round them rise from there.
    /// This file says where everything goes; WestMountainsBuild.cs and WestMountainsSights.cs make it.
    public static partial class West
    {
        public const float LincolnX = -5000, BreckZ = 8000, YampaX = -4880, BlueZ = 7840, MtHalf = 7, MtRim = 11, MtWater = TownY - 1.9f, HowelsenZ = 5570, WernerZ = 6480;
        /// The two valleys you can walk and ski all over.
        public static readonly Rect SteamboatBox = Rect.MinMaxRect(-5940, 5120, -4100, 6860), BreckBox = Rect.MinMaxRect(-4860, 6960, -3300, 8900);
        public static readonly float[] SteamX = { -4930, LincolnX, -5082, -5164 }, SteamZ = { 5200, 5290, 5380, 5470, 5560, 5650, 5740, 5830, 5920, 6010, 6100 };
        public static readonly float[] BreckX = { -3620, -3720, -3820, -3920, -4020, -4120, -4220, -4320, -4420, -4520, -4620, -4720 }, BreckZs = { 7910, BreckZ, 8080, 8160, 8240 };
        public static readonly Rect SteamTown = Rect.MinMaxRect(-5212, 5180, -4918, 6120), BreckTown = Rect.MinMaxRect(-4742, 7896, -3598, 8252);
        /// Places with something of their own on them, at the height the ground is levelled to.
        public static readonly (string name, Rect r, float y)[] MtPlaces =
        {
            ("Howelsen Hill", Rect.MinMaxRect(-4844, 5470, -4786, 5670), TownY), ("Gondola Square", Rect.MinMaxRect(-4846, 6396, -4782, 6564), TownY), ("The old barn", Rect.MinMaxRect(-5130, 6590, -5040, 6680), TownY),
            ("Strawberry Park Hot Springs", Rect.MinMaxRect(-5800, 5530, -5730, 5610), TownY + 36), ("Fish Creek Falls", Rect.MinMaxRect(-5640, 6440, -5548, 6540), TownY + 26),
            ("Peak 8", Rect.MinMaxRect(-4610, 7702, -4430, 7796), TownY), ("Peak 9", Rect.MinMaxRect(-3820, 7702, -3640, 7796), TownY), ("Maggie Pond", Rect.MinMaxRect(-3600, 7706, -3480, 7796), TownY), ("Boreas Pass", Rect.MinMaxRect(-3500, 8790, -3420, 8880), TownY + 65),
            ("High Lonesome", LonesomeAt, TownY + LonesomeUp),
        };
        /// Crane's lodge, on a shelf cut out of the slope between Peaks 8 and 9, at the top of a ski run and higher than any tree grows.
        public static Rect LonesomeAt => Rect.MinMaxRect(-4124, 7026, -4020, 7086); public const float LonesomeUp = 205;
        /// Deep snow underfoot? Off the plowed roads and streets of the mountains.
        public static bool SnowAt(Vector3 p) { if (p.z > -5000 || Abroad.Here != Abroad.Coast) return false; var s = S(p.x, p.z); return InMountains(s.x, s.y); }
        public static Rect MtPlace(string name) { foreach (var (n, r, _) in MtPlaces) if (n == name) return r; return default; }
        /// Its level roads, and those that climb.
        public static readonly List<Road> MtRoads = new List<Road>(), MtPass = new List<Road>();
        public static Road RabbitEars, UsForty, HoosierPass;
        static readonly float[] MtCrossX = { -4930, LincolnX, -5082, -5164, -3620, -3720, -3820, -3920, -4020, -4120, -4220, -4320, -4420, -4520, -4620, -4720 }, MtCrossZ = { 5200, 5290, 5380, 5470, 5560, 5650, 5740, 5830, 5920, 6010, 6100, WernerZ, 7910, BreckZ, 8080, 8160, 8240 };

        public static bool InMountains(float x, float z) => z > TxFrom && x < -2600;
        static float RectAway(Rect r, float x, float z) { float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
        public static bool InValley(float x, float z, float pad = 0) => RectAway(SteamboatBox, x, z) <= pad || RectAway(BreckBox, x, z) <= pad;

        // ---------- The land ----------

        /// How far a slope has climbed u metres in from its foot, bending in over the first `soft` metres.
        static float Climb(float u, float soft) => u <= 0 ? 0 : u < soft ? u * u / (2 * soft) : u - soft / 2;
        /// The ski hills and the valley sides, on top of the level floor.
        static float MtHills(float x, float z)
        {
            if (x > -2900 || z < 4900) return 0; float h = 0;
            if (z < 7300)
            {
                // Howelsen Hill across the river from town, Mount Werner behind the gondola, the slope up to the hot springs and the falls.
                float bell = 1 - Smooth(90, 330, Mathf.Abs(z - HowelsenZ)); h += 118 * Smooth(-4776, -4500, x) * (1 - Smooth(-4440, -4180, x)) * bell;
                h += 0.4f * Climb(x + 4766, 60) * (1 - Smooth(150, 430, Mathf.Abs(z - WernerZ))) * (1 - Smooth(-4100, -3700, x)); h += 38 * Smooth(-5230, -5760, x) * (1 - Smooth(6860, 7260, z)) * Smooth(4900, 5120, z);
            }
            if (z > 6500)
            {
                // Peaks 6 to 10 side by side west of Breckenridge, and the way up to Boreas Pass on the other side of town.
                float side = 1 - Smooth(0, 260, PocketPet.Num.Max(BreckBox.xMin - x, x - BreckBox.xMax, 0)); if (z < 7690) side *= Smooth(6560, 7000, z); if (z < 7690) h += 0.42f * Climb(7690 - Mathf.Max(z, 6800), 70) * (0.9f + 0.1f * Mathf.Cos((x + 4320) * Mathf.PI * 2 / 312)) * side; h += 66 * Smooth(8262, 8800, z) * side;
            }
            return h;
        }
        /// The mountains round the valleys. h is what the land would be without roads or towns in it.
        static float MtWild(float x, float z, float h)
        {
            // As far as Highway 9 reaches into Texas, and the breadth of its verge past that.
            if (x > -1670) return h; float level = 1e3f, best = 1e3f, y = TownY, dip = 0;
            foreach (var r in MtRoads) { if (x < r.Box.xMin - 230 || x > r.Box.xMax + 230 || z < r.Box.yMin - 230 || z > r.Box.yMax + 230) continue; level = Mathf.Min(level, r.Off(x, z, out _, out _) - r.Half); }
            level = PocketPet.Num.Min(level, RectAway(SteamTown, x, z), RectAway(BreckTown, x, z)); h = Mathf.Lerp(TownY, h, Smooth(66, 210, level)) + MtHills(x, z) * Smooth(40, 170, level);
            float place = 1e3f; foreach (var (_, r, at) in MtPlaces) { float d = RectAway(r, x, z); place = Mathf.Min(place, d); if (d < 110) h = Mathf.Lerp(at, h, Smooth(42, 110, d)); }
            // A road over the mountains runs along the bottom of its own valley.
            foreach (var r in MtPass) { if (x < r.Box.xMin - 400 || x > r.Box.xMax + 400 || z < r.Box.yMin - 400 || z > r.Box.yMax + 400) continue; float d = r.Off(x, z, out float at, out _); if (d < best) { best = d; y = at; dip = 1.5f * Mathf.Clamp01((at - TownY) / 0.8f) * Smooth(0, 40, place); } }
            if (best < 380) h = Mathf.Lerp(y - dip, h, Smooth(58, InValley(x, z) ? 170 : 380, best));
            // Two rivers, each along one row of the net.
            float a = Mathf.Abs(x - YampaX), run = Smooth(5060, 5140, z) * (1 - Smooth(6880, 6960, z)); if (a < Net) h = Mathf.Lerp(h, Mathf.Lerp(TownY - 3.6f, Mathf.Min(h, TownY), a / Net), run);
            a = Mathf.Abs(z - BlueZ); run = Smooth(-4980, -4880, x) * (1 - Smooth(-3290, -3200, x)); if (a < Net) h = Mathf.Lerp(h, Mathf.Lerp(TownY - 3.6f, Mathf.Min(h, TownY), a / Net), run); return h;
        }
        /// Beside a road that climbs: its shoulder comes down to the land over nine metres, the way it's drawn (MtBankSteps).
        public const float MtBank = 9;
        static float MtRoadside(float x, float z, float h)
        {
            if (x > -2250) return h; float best = 1e3f, y = 0; Road on = null; foreach (var r in MtPass) { float reach = r.Half + 1.4f + MtBank; if (x < r.Box.xMin - reach || x > r.Box.xMax + reach || z < r.Box.yMin - reach || z > r.Box.yMax + reach) continue; float d = r.Off(x, z, out float at, out _); if (d < best) { best = d; y = at; on = r; } }
            if (on == null) return h; float edge = best - on.Half - 1.4f; return edge <= 0 ? y : edge < MtBank ? Mathf.Lerp(y - 0.12f, h, edge / MtBank) : h;
        }

        // ---------- Roads ----------

        static void PlanMountainRoads()
        {
            ForgetCountry(); const float T = TownY; Vector3 P(float x, float y, float z) => new Vector3(x, T + y, z);
            Road Go(string name, float half, bool main, bool country, float x0, float z0, float x1, float z1) { var r = LaStreet(name, half, country ? 1.4f : 3, half >= 8 ? 4 : 2, main, Mathf.Abs(x0 - x1) < 0.1f, new Vector3(x0, T, z0), new Vector3(x1, T, z1)); r.Country = country; MtRoads.Add(r); return r; }
            Road Up(string name, float half, bool main, params Vector3[] p) { var r = Lay(name, half, 1.4f, 2, main, p); r.City = r.Country = true; r.Rise = 0.024f; MtPass.Add(r); return r; }
            void Join(Road a, Road b) { a.Next = b; b.Prev = a; }
            // US 40 from the desert, down Lincoln Avenue, over Rabbit Ears Pass, into Main Street; Highway 9 on to Texas.
            var from = Go("US 40", MtHalf, true, true, -4150, 3300, -4150, 4230);
            UsForty = Up("US 40", MtHalf, true, P(-4150, 0, 4230), P(-4152, 1.5f, 4290), P(-4190, 16, 4440), P(-4320, 34, 4640), P(-4550, 42, 4780), P(-4780, 32, 4880), P(-4930, 13, 4990), P(-4994, 1.2f, 5080), P(LincolnX, 0, 5120));
            var lincoln = Go("Lincoln Ave", 8, true, false, LincolnX, 5120, LincolnX, 6180); var out_ = Go("US 40", MtHalf, true, true, LincolnX, 6180, LincolnX, 6860);
            RabbitEars = Up("Rabbit Ears Pass", MtHalf, true, P(LincolnX, 0, 6860), P(-5014, 5, 6950), P(-5110, 27, 7130), P(-5270, 48, 7330), P(-5340, 55, 7520), P(-5300, 46, 7700), P(-5170, 26, 7870), P(-5010, 6, 7974), P(-4920, 0.3f, 7999), P(-4860, 0, BreckZ));
            var main = Go("Main St", 8, true, false, -4860, BreckZ, -3560, BreckZ); var south = Go("State Hwy 9", MtHalf, true, true, -3560, BreckZ, -3300, BreckZ);
            HoosierPass = Up("Hoosier Pass", MtHalf, true, P(-3300, 0, BreckZ), P(-3190, 5, 7992), P(-2990, 26, 7900), P(-2790, 36, 7700), P(-2600, 25, 7490), P(-2430, 7, 7355), P(-2340, 0.5f, 7306), P(-2290, 0, 7300)); var last = Go("State Hwy 9", MtHalf, true, true, -2290, 7300, -1900, 7300);
            Join(from, UsForty); Join(UsForty, lincoln); Join(lincoln, out_); Join(out_, RabbitEars); Join(RabbitEars, main); Join(main, south); Join(south, HoosierPass); Join(HoosierPass, last);
            // Steamboat.
            Go("Oak St", 7, false, false, -5082, 5200, -5082, 6100); Go("Pine St", 6, false, false, -5164, 5200, -5164, 6100); Go("Yampa St", 6, false, false, -4930, 5200, -4930, 6100); string[] st = { "13th St", "12th St", "11th St", "10th St", "9th St", "8th St", "7th St", "6th St", "5th St", "4th St", "3rd St" };
            for (int i = 0; i < st.Length; i++) Go(st[i], 6, false, false, -4930, SteamZ[i], -5164, SteamZ[i]); Go("Howelsen Pkwy", 6, false, true, -4814, HowelsenZ - 10, -4930, HowelsenZ - 10); Go("Mt Werner Rd", MtHalf, false, true, -4830, WernerZ, LincolnX, WernerZ);
            Up("Strawberry Park Rd", 6, false, P(-5164, 0, 5560), P(-5240, 1, 5562), P(-5400, 8.5f, 5580), P(-5560, 26, 5600), P(-5680, 35, 5590), P(-5745, 36, 5570)); Up("Fish Creek Falls Rd", 6, false, P(-5164, 0, 6100), P(-5240, 1, 6150), P(-5360, 6.5f, 6270), P(-5480, 17, 6390), P(-5560, 25.5f, 6470), P(-5580, 26, 6490));
            // Breckenridge.
            Go("Park Ave", MtHalf, false, false, -3620, 7910, -4720, 7910); Go("Ridge St", 6, false, false, -3620, 8080, -4720, 8080); Go("French St", 6, false, false, -3620, 8160, -4720, 8160); Go("High St", 6, false, false, -3620, 8240, -4720, 8240); string[] br = { "Boreas Pass Rd", "S Park Ave", "Madison Ave", "Monroe St", "Jefferson Ave", "Adams Ave", "Washington Ave", "Lincoln Ave", "Wellington Rd", "Ski Hill Rd", "Watson Ave", "French Gulch Rd" };
            for (int i = 0; i < br.Length; i++) Go(br[i], 6, false, false, BreckX[i], 7910, BreckX[i], 8240); Go("Ski Hill Rd", 6, false, true, -4520, 7776, -4520, 7910); Go("S Park Ave", 6, false, true, -3720, 7776, -3720, 7910);
            Up("Boreas Pass Rd", 6, false, P(-3620, 0, 8240), P(-3610, 0.4f, 8300), P(-3560, 9, 8420), P(-3480, 28, 8560), P(-3430, 49, 8690), P(-3450, 62, 8790), P(-3458, 65, 8830));
        }

        // ---------- Blocks ----------

        static readonly (string name, float x0, float z0, float x1, float z1)[] MtKeeps = { ("Routt County Courthouse", -5082, 5830, LincolnX, 5920), ("Blue River Plaza", -4320, 7910, -4220, BreckZ) };
        static void PlanMountainCells(System.Action<float, float, float, float> block)
        {
            void Grid(float[] xs, float[] zs) { for (int j = 0; j + 1 < zs.Length; j++) for (int i = 0; i + 1 < xs.Length; i++) { block(xs[i + 1], zs[j], xs[i], zs[j + 1]); foreach (var q in MtKeeps) { var c = Cells[Cells.Count - 1]; if (c.R.center.x > q.x0 && c.R.center.x < q.x1 && c.R.center.y > q.z0 && c.R.center.y < q.z1) { c.Kind = Lot.Keep; c.Name = q.name; } } } }
            Grid(SteamX, SteamZ); Grid(BreckX, BreckZs); const float U = 160;
            foreach (var box in new[] { SteamboatBox, BreckBox }) for (float x = box.xMin; x < box.xMax - 1; x += U) for (float z = box.yMin; z < box.yMax - 1; z += U) { var r = Rect.MinMaxRect(x, z, Mathf.Min(x + U, box.xMax), Mathf.Min(z + U, box.yMax)); Cells.Add(new Cell { N = Cells.Count, R = r, Kind = Lot.Alpine }); }
        }
        static void MtKind(Cell c, float x, float z)
        {
            void Is(Lot k, int least, int most, bool busy) { c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; } int dice = (c.N * 7 + 3) % 5;
            if (z < 7000) { if (x > -5082) Is(Lot.Vic, 1, 2, true); else Is(dice == 1 && z < 5900 ? Lot.Vic : Lot.Homes, 1, 2, false); return; }
            if (z < 8080) Is(Lot.Vic, 1, 2, true); else if (z < 8160) Is(dice < 3 ? Lot.Vic : Lot.Homes, 1, 2, dice < 3); else Is(Lot.Homes, 1, 1, false);
        }
        /// The mountain houses of a block: shops shoulder to shoulder on the busy streets, a snowy yard with parked cars behind.
        static void VicPlot(Cell c, Plot p)
        {
            var r = c.R; int s = c.N * 13 + 7; const float Deep = 14; bool breck = r.yMin > 7000; float yard0, yard1;
            void Row(int side, float a, float b, int k)
            {
                bool acrossX = side < 4; float len = b - a; int n = Mathf.Max(1, Mathf.FloorToInt(len / 11.4f)); float u = len / n; int gap = n > 4 ? 1 + (s + k) % (n - 2) : -1; int lo = acrossX ? 4 : 1, hi = acrossX ? 8 : 2;
                for (int j = 0; j < n; j++)
                {
                    var f = acrossX ? new Rect(a + j * u, side == 1 ? r.yMin : r.yMax - Deep, u, Deep) : new Rect(side == 4 ? r.xMin : r.xMax - Deep, a + j * u, Deep, u); if (j == gap) { p.Open.Add((f, false)); continue; }
                    p.Shells.Add(new Shell { Foot = f, Look = VicLook + ((s + k * 3 + j * 5) % VicLooks + VicLooks) % VicLooks, Floors = c.Least + (s + k + j * 3) % (c.Most - c.Least + 1), Streets = side | (j == 0 ? lo : 0) | (j == n - 1 ? hi : 0), Joined = (j == 0 || j == gap + 1 ? 0 : lo) | (j == n - 1 || j == gap - 1 ? 0 : hi), Seed = s + k + j * 5 });
                }
            }
            if (breck) { Row(1, r.xMin, r.xMax, 0); Row(2, r.xMin, r.xMax, 31); yard0 = r.yMin + Deep + 1; yard1 = r.yMax - Deep - 1; if (yard1 - yard0 > 10) p.Cars.Add(Rect.MinMaxRect(r.xMin + 6, yard0 + 0.5f, r.xMax - 6, yard1 - 0.5f)); }
            else { Row(4, r.yMin, r.yMax, 0); Row(8, r.yMin, r.yMax, 31); yard0 = r.xMin + Deep + 1; yard1 = r.xMax - Deep - 1; if (yard1 - yard0 > 14) for (float z = r.yMin + 4; z + 18 < r.yMax; z += 21) p.Cars.Add(Rect.MinMaxRect(yard0, z, yard1, z + 18)); }
        }
        public const int VicLook = 13, VicLooks = 12;

        static void PlanMountainHomes(System.Action<float, float, bool, float, float, float[]> rows) => rows(-5164, 10, false, 5214, 6086, new[] { 5290f, 5380, 5470, 5560, 5650, 5740, 5830, 5920, 6010 });

        /// Where the snow is kept open for skiing: Howelsen's face, Mount Werner's three runs, the runs of Peaks 6 to 10.
        public static bool OnRun(float x, float z, float pad = 0)
        {
            if (z < 6000) return x > -4800 && x < -4470 && Mathf.Abs(z - HowelsenZ) < 74 - pad;
            if (z < 6900) { if (x < -4790) return false; float at = z - WernerZ + 16 * Mathf.Sin(x * 0.013f); return Mathf.Abs(Mathf.Abs(at) - 92) < 26 - pad || Mathf.Abs(at) < 24 - pad; }
            return z < 7712 && x > BreckBox.xMin && x < BreckBox.xMax && Mathf.Abs(Mathf.Repeat(x + 4320 + 14 * Mathf.Sin(z * 0.012f) + 62, 124) - 62) < 27 - pad;
        }
        /// Room for a tree or a rock in the valleys?
        public static bool MtOpen(float x, float z, float r)
        {
            if (!Holds(SteamboatBox, x, z, -4 - r) && !Holds(BreckBox, x, z, -4 - r)) return false; if (Mathf.Abs(x - YampaX) < 38 + r && z < 6900 || Mathf.Abs(z - BlueZ) < 38 + r && z > 7000) return false;
            foreach (var t in new[] { SteamTown, BreckTown }) if (Holds(t, x, z, r)) return false; foreach (var (_, q, _) in MtPlaces) if (Holds(q, x, z, r + 2)) return false; return !OnRun(x, z, -r) && !NearLift(x, z, 5 + r) && !AtStop(x, z, r - 2) && RoadAt(x, z, 6 + r) == null;
        }
        /// The lifts: a foot and a top each, straight up the slope. Gondolas carry cabins.
        public static readonly (string name, Vector2 a, Vector2 b, bool cabins)[] Lifts =
        {
            ("STEAMBOAT GONDOLA", new Vector2(-4776, 6434), new Vector2(-4160, 6434), true), ("CHRISTIE PEAK", new Vector2(-4776, 6530), new Vector2(-4420, 6530), false), ("HOWELSEN CHAIR", new Vector2(-4778, 5642), new Vector2(-4486, 5642), false),
            ("PEAK 8 SUPERCONNECT", new Vector2(-4566, 7696), new Vector2(-4566, 7060), false), ("COLORADO SUPERCHAIR", new Vector2(-4474, 7696), new Vector2(-4474, 7180), false), ("QUICKSILVER", new Vector2(-3790, 7696), new Vector2(-3790, 7160), false), ("PEAK 10 FALCON", new Vector2(-3666, 7696), new Vector2(-3666, 7050), false),
        };
        public static bool NearLift(float x, float z, float pad) { foreach (var (_, a, b, _) in Lifts) if (x > Mathf.Min(a.x, b.x) - pad && x < Mathf.Max(a.x, b.x) + pad && z > Mathf.Min(a.y, b.y) - pad && z < Mathf.Max(a.y, b.y) + pad) return true; return false; }

        /// The firs and bare aspens of a square of valley. Seed carries which.
        public static List<Joshua> FirsOf(Cell c)
        {
            var l = new List<Joshua>(); var rng = new System.Random(c.N * 37 + 5); float R() => (float)rng.NextDouble(); bool slope = c.R.center.y > 6960 && c.R.center.y < 7700 || c.R.center.x > -4740 && c.R.center.y < 6860; int groves = slope ? 7 : 3 + rng.Next(2);
            for (int k = 0; k < groves; k++) { float cx = c.R.xMin + R() * c.R.width, cz = c.R.yMin + R() * c.R.height; bool aspen = rng.Next(4) == 0; int n = 4 + rng.Next(6); for (int i = 0; i < n; i++) { float x = cx + (R() - 0.5f) * 30, z = cz + (R() - 0.5f) * 30, h = aspen ? 7 + R() * 4 : 7 + R() * 9; int seed = rng.Next(500) * 2 + (aspen ? 1 : 0); if (x > c.R.xMin && x < c.R.xMax && z > c.R.yMin && z < c.R.yMax && MtOpen(x, z, 2.2f) && East(x, z) - TownY < 150 + seed % 45) l.Add(new Joshua { At = new Vector3(x, East(x, z) - TownY, z), High = h, Seed = seed }); } }
            return l;
        }

        // ---------- Limits, bridges, names, map ----------

        /// A road's two fences from s0 to s1, their ends put where they meet the fences they join.
        static Vector2[] MtSide(Road r, int e, Vector2 first, Vector2 last) { var l = new List<Vector2> { first }; for (float s = 24; s < r.Len - 14; s += 24) { var p = r.At(s, out var d); d.y = 0; d.Normalize(); l.Add(new Vector2(p.x + d.z * e * MtRim, p.z - d.x * e * MtRim)); } l.Add(last); return l.ToArray(); }
        static void PlanMountainEdges(EdgeAdd add)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); const float O = MtRim; var s = SteamboatBox; var b = BreckBox;
            foreach (int e in new[] { -1, 1 })
            {
                add(Rim.Fence, null, V(-4150 + e * O, DzZ1), V(-4150 + e * O, 4230)); add(Rim.Fence, null, MtSide(UsForty, e, V(-4150 + e * O, 4230), V(LincolnX + e * O, s.yMin))); add(Rim.Fence, null, MtSide(RabbitEars, e, V(LincolnX + e * O, s.yMax), V(b.xMin, BreckZ - e * O))); add(Rim.Fence, null, MtSide(HoosierPass, e, V(b.xMax, BreckZ - e * O), V(TxX0, 7300 - e * O)));
                float x = e < 0 ? s.xMin : s.xMax; add(Rim.Fence, null, V(LincolnX + e * O, s.yMin), V(x, s.yMin), V(x, s.yMax), V(LincolnX + e * O, s.yMax)); float z = e < 0 ? b.yMin : b.yMax; add(Rim.Fence, null, V(b.xMin, BreckZ + e * O), V(b.xMin, z), V(b.xMax, z), V(b.xMax, BreckZ + e * O));
            }
        }
        /// The bridges over both rivers: across, how wide, along x or along z.
        public static readonly (string name, float at, float half, bool alongX, float a, float b)[] MtBridges = { ("Howelsen bridge", HowelsenZ - 10, 8.4f, true, -4918, -4842), ("Mt Werner bridge", WernerZ, 9.4f, true, -4918, -4842), ("Ski Hill bridge", -4520, 8.4f, false, 7802, 7878), ("Park Avenue bridge", -3720, 8.4f, false, 7802, 7878) };
        static System.Collections.IEnumerator PlanMountains(Abroad.Land l)
        {
            var yampa = Rect.MinMaxRect(YampaX - 17.5f, 5130, YampaX + 17.5f, 6880); var blue = Rect.MinMaxRect(-4880, BlueZ - 17.5f, -3290, BlueZ + 17.5f); 
            // As wide as the water lies between its banks there.
            System.Collections.IEnumerator Wet(bool along, float from, float to) { for (float s = from; s < to; s += 5) { if (Pace.Long) yield return null; float mid = s + 2.5f, a = float.NaN, b = 0; for (float t = -20; t <= 20; t += 0.5f) if ((along ? East(YampaX + t, mid) : East(mid, BlueZ + t)) < MtWater - 0.12f) { if (float.IsNaN(a)) a = t; b = t; } if (!float.IsNaN(a) && b - a > 1) l.Water.Add(W(along ? Rect.MinMaxRect(YampaX + a, s, YampaX + b, s + 5) : Rect.MinMaxRect(s, BlueZ + a, s + 5, BlueZ + b))); } }
            foreach (var wet in new[] { Wet(true, yampa.yMin, yampa.yMax), Wet(false, blue.xMin, blue.xMax) }) while (wet.MoveNext()) yield return null;
            foreach (var (name, at, half, x, a, b) in MtBridges)
            {
                l.Decks.Add(Deck(name, half, 0, x ? new[] { new Vector3(a, TownY, at), new Vector3(b, TownY, at) } : new[] { new Vector3(at, TownY, a), new Vector3(at, TownY, b) })); l.Dry.Add(W(x ? Rect.MinMaxRect(a, at - half, b, at + half) : Rect.MinMaxRect(at - half, a, at + half, b)));
                foreach (int e in new[] { -1, 1 }) { float c = at + e * half; l.Solid(W(x ? Rect.MinMaxRect(a + 1, c - 0.3f, b - 1, c + 0.3f) : Rect.MinMaxRect(c - 0.3f, a + 1, c + 0.3f, b - 1)), TownY - 1.2f, TownY + 30); }
            }
        }
        static void MountainDistricts(System.Action<string, float, float, float, float> D)
        {
            foreach (var (name, r, _) in MtPlaces) D(name, r.xMin, r.yMin, r.xMax, r.yMax); foreach (var (name, x0, z0, x1, z1) in MtKeeps) D(name, x0, z0, x1, z1); D("Howelsen Hill", -4844, 5380, -4400, 5780); D("Mount Werner", -4780, 6180, -4100, 6860); D("Lincoln Avenue", -5012, 5180, -4988, 6120); D("Yampa Street", -4938, 5180, -4900, 6120);
            D("Steamboat Springs", SteamTown.xMin, SteamTown.yMin, SteamTown.xMax, SteamTown.yMax); D("Strawberry Park", -5940, 5120, -5212, 6100); D("Yampa Valley", SteamboatBox.xMin, SteamboatBox.yMin, SteamboatBox.xMax, SteamboatBox.yMax); D("Breckenridge", BreckTown.xMin, BreckTown.yMin, BreckTown.xMax, BreckTown.yMax); for (int i = 0; i < 5; i++) D("Peak " + (6 + i), -4860 + i * 312, 6960, -4548 + i * 312, 7702); D("Boreas Pass", -3700, 8262, -3300, 8900); D("Summit County", BreckBox.xMin, BreckBox.yMin, BreckBox.xMax, BreckBox.yMax);
            D("Rabbit Ears Pass", -5600, 6860, -4860, 8200); D("Hoosier Pass", -3300, 7100, -2300, 8200); D("US 40", -5200, 4110, -4000, 5120);
        }
        static void PlanMountainMap(System.Action<string, int, float, float, float, float> M)
        {
            M("#E6ECF2", 0, NetX0, 4400, -2500, 9880); foreach (var b in new[] { SteamboatBox, BreckBox }) M("#F4F7FA", 0, b.xMin, b.yMin, b.xMax, b.yMax); foreach (var t in new[] { SteamTown, BreckTown }) M("#D9D3C6", 1, t.xMin, t.yMin, t.xMax, t.yMax); M("#6FA8BC", 1, YampaX - 18, 5130, YampaX + 18, 6880); M("#6FA8BC", 1, -4880, BlueZ - 18, -3290, BlueZ + 18);
            foreach (var (n, r, _) in MtPlaces) M(n == "Maggie Pond" || n.Contains("Hot Springs") ? "#8FC3D6" : "#C9B79C", 1, r.xMin, r.yMin, r.xMax, r.yMax); foreach (var (_, a, b, _) in Lifts) M("#B5382E", 2, Mathf.Min(a.x, b.x) - 3, Mathf.Min(a.y, b.y) - 3, Mathf.Max(a.x, b.x) + 3, Mathf.Max(a.y, b.y) + 3);
        }
    }
}
