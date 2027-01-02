using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Pump & Go stations of the West: beside the highway at the pier and at Will Rogers Beach, on Santa Monica's
    /// and Venice's boulevards, in the Palisades, down the Malibu coast, all over Los Angeles, in the desert, in Texas
    /// and in the mountains. A station in a city takes the place of the shops that stood there: West.PlotOf leaves its
    /// lot open. The stations themselves are the ones from home (TownGasLook.cs, TownGasShop.cs).
    public static partial class West
    {
        public class Gas
        {
            public string Name; public float X, Z, Y, Yaw, Walk; public bool Full; public int Look; public Cell In; public CityDealer Deal;   // Deal: a car dealership instead (WestDealers.cs). Walk: from the lot to the edge of the asphalt
            public Rect Pad, Front;                    // the lot; the lot with the sidewalk and the curb lane before it
            public Vector3 At(float x, float z) => new Vector3(X, Y, Z) + Quaternion.Euler(0, Yaw, 0) * new Vector3(x, 0, z);
            public Vector2 Size => Deal != null ? new Vector2(42, 33) : Full ? new Vector2(31, 23) : new Vector2(26, 15);
        }
        public static readonly List<Gas> GasSites = new List<Gas>();
        public static readonly List<string> GasMissed = new List<string>();

        const int LookCity = 0, LookDesert = 1, LookPine = 2, LookBeach = 3, LookBay = 4, LookMesa = 6;

        /// Is this on a station's lot, or on the sidewalk and curb before it? Nothing else may stand there.
        public static bool AtGas(float x, float z, float pad = 0)
        {
            foreach (var g in GasSites) if (x > g.Front.xMin - pad && x < g.Front.xMax + pad && z > g.Front.yMin - pad && z < g.Front.yMax + pad) return true; return AtRamp(x, z, pad);
        }

        static Gas GasAt(string name, float x, float z, float y, float yaw, bool full, int look, float walk, Cell cell = null, CityDealer deal = null)
        {
            var g = new Gas { Name = name, X = x, Z = z, Y = y, Yaw = yaw, Full = full, Look = look, Walk = walk, In = cell, Deal = deal }; bool turned = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; float w = (turned ? g.Size.y : g.Size.x) / 2, d = (turned ? g.Size.x : g.Size.y) / 2; const float Lane = 2.6f;
            g.Pad = Rect.MinMaxRect(x - w, z - d, x + w, z + d); int q = Mathf.RoundToInt(yaw / 90) % 4;
            g.Front = Rect.MinMaxRect(g.Pad.xMin - (q == 1 ? walk + Lane : 0), g.Pad.yMin - (q == 0 ? walk + Lane : 0), g.Pad.xMax + (q == 3 ? walk + Lane : 0), g.Pad.yMax + (q == 2 ? walk + Lane : 0)); GasSites.Add(g); return g;
        }

        /// Called once the blocks are known: the ones on the coast stand where the lots were cut for them, the others on the nearest block with room.
        static void PlanGas()
        {
            GasSites.Clear(); GasMissed.Clear(); float K = C(-4000), rogers = C(-941);
            GasAt("Santa Monica Pier", -112, -28.5f, 0, 180, true, LookBeach, 6); GasAt("Will Rogers Beach", -941, rogers - 28.5f, 0, 180, true, LookBeach, 6);
            GasAt("Venice", 875, 162.5f, 0, 0, false, LookBeach, 4); var v = VillageX(2); GasAt("Pacific Palisades", v.x1 - 14, 323.1f, BluffY, 180, false, LookBeach, 2.4f);
            GasAt("Las Flores", -3788, K + 25.5f, 0, 0, false, LookBeach, 7); GasAt("Zuma Beach", -5699, K - 28.5f, 0, 180, true, LookBeach, 6);
            foreach (var (name, x, z, look) in new[]
            {
                ("Lincoln Blvd", -50f, 465f, LookBeach), ("Wilshire Blvd", -430, 450, LookCity), ("Washington Ave", -640, 430, LookBeach),
                ("West Los Angeles", -250, 760, LookCity), ("Hollywood", -1130, 2400, LookCity), ("Fairfax", -600, 2150, LookBay), ("Koreatown", -250, 2790, LookBay), ("South Los Angeles", 380, 2500, LookCity), ("Arts District", 150, 3730, LookCity),
                ("Palmdale", -3500, 1600, LookDesert), ("Lancaster", -5470, 1600, LookDesert), ("Cedar Gap", -1260, 5550, LookMesa), ("Fort Worth", -430, 6500, LookMesa), ("Fort Worth South", 80, 6700, LookCity), ("Dallas", -300, 8010, LookCity), ("Deep Ellum", -350, 9000, LookMesa),
                ("Steamboat Springs", -5000, 5400, LookPine), ("Breckenridge", -4170, 8100, LookPine), ("Van Nuys", -2120, 1600, LookBay), ("Burbank", -2120, 2640, LookCity), ("Sunland", -2665, 2240, LookMesa), ("Studio City", -1720, 1700, LookBeach), ("Arlington", -430, 7130, LookCity),
            })
                if (!FindGas(name, x, z, look)) GasMissed.Add(name);
            foreach (var (name, x, z) in new[] { ("Ocean Park", 215f, 450f), ("Marina del Rey", 980, 470), ("Inglewood", 700, 1700), ("LAX", 990, 1240) }) if (!FindGas(name, x, z, LookBeach, null, true)) GasMissed.Add(name);
            PlanDeals();
        }

        static bool FindGas(string name, float tx, float tz, int look, CityDealer deal = null, bool south = false)
        {
            Cell best = null; float cost = 1e9f, bx = 0, bz = 0, yaw = 0, walk = 0; bool full = false;
            foreach (var c in Cells)
            {
                if (c.N >= marinaCells != south) continue; if (c.Kind != Lot.Shops && c.Kind != Lot.Mid && c.Kind != Lot.Arts && c.Kind != Lot.Vic && !(c.Kind == Lot.Flats && c.Busy)) continue; var r = c.R; float away = (r.center - new Vector2(tx, tz)).magnitude; if (away > 420) continue;
                bool used = false; foreach (var g in GasSites) used |= g.In == c; if (used) continue; var plot = MakePlot(c);
                foreach (bool big in deal != null ? new[] { true } : new[] { true, false }) for (int side = 0; side < 4; side++)
                {
                    float w = side == 0 ? c.X0 : side == 1 ? c.X1 : side == 2 ? c.Z0 : c.Z1; bool bare = c.X0 + c.X1 + c.Z0 + c.Z1 <= 0; if (w < 2 && !bare) continue; bool alongZ = side < 2; float len = deal != null ? 42 : big ? 31 : 26, deep = deal != null ? 33 : big ? 23 : 15, a0 = alongZ ? r.yMin : r.xMin, a1 = alongZ ? r.yMax : r.xMax;
                    if (a1 - a0 < len + 1 || (alongZ ? r.width : r.height) < deep + 14) continue; var starts = new List<float> { a0 + 0.2f, a1 - len - 0.2f, (a0 + a1 - len) / 2 }; foreach (var s in plot.Shells) { float e = alongZ ? s.Foot.yMin : s.Foot.xMin; if (e > a0 && e + len < a1) starts.Add(e + 0.2f); }
                    foreach (float s in starts)
                    {
                        var pad = side == 0 ? new Rect(r.xMin, s, deep, len) : side == 1 ? new Rect(r.xMax - deep, s, deep, len) : side == 2 ? new Rect(s, r.yMin, len, deep) : new Rect(s, r.yMax - deep, len, deep); var way = side == 0 ? Vector2.left : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.up;
                        if (bare) for (w = 0; w < 6; w += 0.25f) { var e = pad.center + way * (deep / 2 + w); if (StreetAt(e.x, e.y, 0)) break; }      // no sidewalk out here: the lot ends at the shoulder
                        var road = pad.center + way * (deep / 2 + w + 3);
                        if (!LaFree(Rect.MinMaxRect(pad.xMin - 2, pad.yMin - 2, pad.xMax + 2, pad.yMax + 2)) || LaOnSlope(pad, c.Y) || !StreetAt(road.x, road.y, 0) || deal != null && !DealFree(pad)) continue; int gone = 0; foreach (var q in plot.Shells) if (q.Foot.Overlaps(pad)) gone++;
                        float now = (pad.center - new Vector2(tx, tz)).magnitude + gone * 7 + (big ? 0 : 25) + (s < a0 + 1 || s > a1 - len - 1 ? 0 : 12); if (now >= cost) continue;
                        cost = now; best = c; bx = pad.center.x; bz = pad.center.y; yaw = side == 0 ? 90 : side == 1 ? 270 : side == 2 ? 0 : 180; walk = w; full = big;
                    }
                }
            }
            if (best == null) return false; GasAt(name, bx, bz, best.Y, yaw, full, look, walk, best, deal); return true;
        }
        static bool LaOnSlope(Rect r, float y) => Mathf.Abs(Ground(r.xMin, r.yMin) - y) > 0.4f || Mathf.Abs(Ground(r.xMax, r.yMax) - y) > 0.4f;

        /// A block with a station on it: the shops where it stands make way, the parking behind them ends at its lot.
        static void ClearForGas(Cell c, Plot p)
        {
            foreach (var g in GasSites)
            {
                if (g.In != c) continue; var gone = p.Shells.FindAll(s => s.Foot.Overlaps(g.Pad)); p.Shells.RemoveAll(s => s.Foot.Overlaps(g.Pad));
                for (int i = 0; i < p.Shells.Count; i++)
                {
                    // Next door the wall that leaned on a shop stands free now.
                    var s = p.Shells[i]; foreach (var o in gone) { var a = s.Foot; var b = o.Foot; bool inX = a.xMax > b.xMin + 0.5f && a.xMin < b.xMax - 0.5f, inZ = a.yMax > b.yMin + 0.5f && a.yMin < b.yMax - 0.5f; int bit = inX && Mathf.Abs(a.yMin - b.yMax) < 0.3f ? 1 : inX && Mathf.Abs(a.yMax - b.yMin) < 0.3f ? 2 : inZ && Mathf.Abs(a.xMin - b.xMax) < 0.3f ? 4 : inZ && Mathf.Abs(a.xMax - b.xMin) < 0.3f ? 8 : 0; s.Joined &= ~bit; } p.Shells[i] = s;
                }
                var room = Rect.MinMaxRect(g.Pad.xMin - 0.6f, g.Pad.yMin - 0.6f, g.Pad.xMax + 0.6f, g.Pad.yMax + 0.6f); var cars = new List<Rect>(); foreach (var q in p.Cars) foreach (var l in Around(q, room)) if (l.width >= 14 && l.height >= 9) cars.Add(l); p.Cars.Clear(); p.Cars.AddRange(cars);
                var open = new List<(Rect, bool)>(); foreach (var (q, lawn) in p.Open) foreach (var l in Around(q, g.Pad)) if (l.width > 1 && l.height > 1) open.Add((l, lawn)); p.Open.Clear(); p.Open.AddRange(open);
            }
        }
        /// What's left of a rectangle round a hole in it, in as few pieces as it takes.
        static IEnumerable<Rect> Around(Rect r, Rect hole)
        {
            if (!r.Overlaps(hole)) { yield return r; yield break; } float x0 = Mathf.Max(r.xMin, hole.xMin), x1 = Mathf.Min(r.xMax, hole.xMax);
            if (hole.yMin > r.yMin) yield return Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, hole.yMin); if (hole.yMax < r.yMax) yield return Rect.MinMaxRect(r.xMin, hole.yMax, r.xMax, r.yMax);
            float z0 = Mathf.Max(r.yMin, hole.yMin), z1 = Mathf.Min(r.yMax, hole.yMax); if (x0 > r.xMin) yield return Rect.MinMaxRect(r.xMin, z0, x0, z1); if (x1 < r.xMax) yield return Rect.MinMaxRect(x1, z0, r.xMax, z1);
        }
    }

    public partial class Town
    {
        void PlanWestGas()
        {
            int n = 100; foreach (var site in West.GasSites)
            {
                var g = site; if (g.Deal != null) { float e = g.Walk + 1; var c = new CarLot(g.Deal, g.At(0, -g.Size.y / 2), g.Yaw, g.Size.x, g.Size.y) { Curb = false }; c.O.y = 0.012f; LotTwin(Put("Cars " + g.Name, g.Pad.xMin - e, g.Pad.yMin - e, g.Pad.xMax + e, g.Pad.yMax + e, 440, g.Y, t => t.LoneLotSteps(c, c.Who.Look, g.Walk, 0.036f)), g.Name); continue; } int seed = n++; float m = g.Walk + 1; var p = Put("Gas " + g.Name, g.Pad.xMin - m, g.Pad.yMin - m, g.Pad.xMax + m, g.Pad.yMax + m, 440, g.Y, t => t.WestGasSteps(g, seed)); LotTwin(p, g.Name); if (g.Y < 3) p.Hi = 1e5f;
            }
        }

        IEnumerator WestGasSteps(West.Gas g, int seed)
        {
            // A little over the ground round it, so neither shows through the other.
            var at = g.At(0, 0); at.y = 0.012f; yield return StationSteps(at, g.Yaw, g.Full ? GasLayout.Full : GasLayout.Compact, g.Look, g.Name, null, seed);
            // Two ways in over the sidewalk, concrete, sloping down to the street and to the lot.
            var hold = new GameObject("Driveways").transform; hold.SetParent(root, false); hold.SetPositionAndRotation(at, Quaternion.Euler(0, g.Yaw, 0)); var k = new Kit { Chart = true }; var conc = Surf.Get("concrete", "#C2BCAF"); var joint = Pt("#8E8A80", 0.1f); float edge = -g.Size.y / 2; const float Top = 0.104f;
            foreach (float mid in g.Full ? new[] { -8f, 8 } : new[] { -8.4f, 5.2f })
            {
                float x0 = mid - 4, x1 = mid + 4; void Strip(float za, float ya, float zb, float yb) => k.Quad(conc, V(x0, ya, za), V(x0, yb, zb), V(x1, yb, zb), V(x1, ya, za), new Vector2(x0, za) / 2, new Vector2(x0, zb) / 2, new Vector2(x1, zb) / 2, new Vector2(x1, za) / 2);
                Strip(edge - g.Walk - 0.9f, 0.036f, edge - g.Walk + 0.05f, Top); Strip(edge - g.Walk + 0.05f, Top, edge, Top); Strip(edge, Top, edge + 0.9f, 0.03f); Slab(k, conc, x0, x1, 0, Top - 0.004f, edge - g.Walk + 0.05f, edge);
                for (float z = edge - g.Walk + 1.5f; z < edge - 0.5f; z += 1.5f) k.Ground(joint, Rect.MinMaxRect(x0, z, x1, z + 0.02f), Top + 0.002f);
            }
            var steps = k.BuildSteps(hold, "Driveways", true, true); while (steps.MoveNext()) yield return null;
        }

        /// From far off: the roof over the pumps and the shop, as plain shapes.
        static void FarGas(Kit k, West.Gas g, float y)
        {
            if (g.Deal != null) { FarLot(k, new CarLot(g.Deal, g.At(0, -g.Size.y / 2), g.Yaw, g.Size.x, g.Size.y), g.Deal.Look, y); return; }
            var l = GasLooks[g.Look]; var p = g.Full ? GasLayout.Full : GasLayout.Compact; Vector3 O(Vector2 q, float h) { var v = g.At(q.x, q.y); v.y = y + h; return v; }
            k.Block(Pt(l.Band, 0.5f), O(p.Canopy, p.High + 0.3f), V(p.Size.x - 1, 0.5f, p.Size.y * 0.4f), g.Yaw); foreach (int e in new[] { -1, 1 }) k.Block(Pt(l.Post, 0.4f), O(p.Canopy + new Vector2(e * p.Gap / 2, 0), 0.4f), V(0.3f, p.High, 0.3f), g.Yaw);
            k.Block(Pt(l.WallHex, 0.2f), O(p.Shop + new Vector2(0, p.Hall.y / 2), 0), V(p.Hall.x * 2 - 0.8f, 3.6f, p.Hall.y - 0.8f), g.Yaw);
        }
    }

    public partial class Life
    {
        /// Every station out there on the phone's map, where a car can stop at the pumps.
        static void GasSpots(System.Action<string, float, float, float, float> spot)
        {
            foreach (var c in West.Lots) { var s = West.S(c.O.x, c.O.z); var o = c.W(0, 0, -1.4f); var q = West.S(o.x, o.z); spot(c.Who.Name, q.x, c.O.y, q.y, c.Yaw - West.Yaw); }
            foreach (var g in West.GasSites) { if (g.Deal != null) continue; var p = g.At(g.Full ? 0 : -5.4f, g.Full ? -5.2f : -1); spot("Pump & Go, " + g.Name, p.x, g.Y, p.z, g.Yaw); }
        }
    }
}
