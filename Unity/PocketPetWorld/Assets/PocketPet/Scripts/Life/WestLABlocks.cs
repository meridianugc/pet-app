using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Builds Los Angeles: every block as one piece that goes up as you come near, its simple twin that you see from further off
    /// (a quarter of about 280 metres at a time), the trees and lamps on its sidewalks and the signals at its corners.
    public partial class Town
    {
        static readonly int[] LaPick = { 824, 825, 826, 827, 828, 829, 830, 831, 832, 833 }, HollywoodPick = { 834, 835, 836, 837, 838, 839, 830, 825 }, BeverlyPick = { 840, 841, 842, 843, 844, 840, 842 }, KoreaPick = { 845, 846, 847, 848, 849, 831, 827 }, DowntownPick = { 850, 851, 852, 853, 832, 829, 827 }, DesertPick = { 856, 857, 858, 859, 860, 861, 862, 824, 826, 827 }, TokyoPick = { 854, 855, 846, 850, 853 };
        static int[] LaShops(Vector2 at) => West.InMountains(at.x, at.y) ? at.y < 7000 ? SteamPick : BreckPick : at.y > West.TxFrom ? TexasShops(at) : at.x < West.DzFrom ? DesertPick : InTheValley(at) ? VaPick(at) : West.InEastLA(at.x, at.y) ? BoylePick : at.y > 3550 ? at.y < 3670 && at.x < 0 ? TokyoPick : DowntownPick : at.y > 3210 ? DowntownPick : at.y > 2570 && at.y < 2920 && at.x > -660 && at.x < 0 ? KoreaPick : at.y > 2080 && at.y < 2640 && at.x < -920 ? HollywoodPick : at.y > 1430 && at.y < 1870 && at.x > -660 && at.x < -265 ? BeverlyPick : at.y < 760 ? WestPick : LaPick;

        const float LaQuarter = 280;
        static Vector2Int LaKey(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / LaQuarter), Mathf.FloorToInt(z / LaQuarter));
        readonly Dictionary<Vector2Int, int> laAll = new Dictionary<Vector2Int, int>(), laUp = new Dictionary<Vector2Int, int>(); readonly Dictionary<Vector2Int, GameObject> laFar = new Dictionary<Vector2Int, GameObject>();

        /// The simple shapes of a quarter go once everything in it stands for real.
        void LaTwin(Parcel p, float x, float z)
        {
            var key = LaKey(x, z); laAll.TryGetValue(key, out int n); laAll[key] = n + 1; if (!laUp.ContainsKey(key)) laUp[key] = 0; bool was = false; p.Shown = (q, up) => { if (up == was) return; was = up; laUp[key] += up ? 1 : -1; LaShow(key); };
        }
        readonly Dictionary<Vector2Int, GameObject> laSoil = new Dictionary<Vector2Int, GameObject>();
        void LaShow(Vector2Int key) { if (laSoil.TryGetValue(key, out var soil) && soil != null) soil.SetActive(!(laWide.TryGetValue(WideOf(key), out var all9) && all9 != null && all9.activeSelf)); if (laFar.TryGetValue(key, out var g) && g != null) g.SetActive(!(laWide.TryGetValue(WideOf(key), out var w) && w != null && w.activeSelf) && (!laAll.TryGetValue(key, out int all) || laUp[key] < all)); }

        readonly Dictionary<string, GameObject> farLots = new Dictionary<string, GameObject>(); readonly HashSet<string> lotsUp = new HashSet<string>();
        void LotTwin(Parcel p, string name) => p.Shown += (q, up) => { if (up) lotsUp.Add(name); else lotsUp.Remove(name); if (farLots.TryGetValue(name, out var g) && g != null) g.SetActive(!up); };

        /// Nine quarters in one piece, for looking at a city from the next one: a tenth of the draws. The quarters take over as you come closer.
        const float LaWideSize = LaQuarter * 3; readonly Dictionary<Vector2Int, GameObject> laWide = new Dictionary<Vector2Int, GameObject>(); readonly Dictionary<Vector2Int, List<Vector2Int>> laNine = new Dictionary<Vector2Int, List<Vector2Int>>();
        static Vector2Int WideOf(Vector2Int k) => new Vector2Int(Mathf.FloorToInt(k.x / 3f), Mathf.FloorToInt(k.y / 3f));
        void WideTick(Vector3 cam)
        {
            var s = West.S(cam.x, cam.z);
            foreach (var kv in laWide)
            {
                var g = kv.Value; if (g == null) continue; float x = kv.Key.x * LaWideSize, z = kv.Key.y * LaWideSize, dx = Mathf.Max(0, Mathf.Max(x - s.x, s.x - x - LaWideSize)), dz = Mathf.Max(0, Mathf.Max(z - s.y, s.y - z - LaWideSize)), d = Mathf.Sqrt(dx * dx + dz * dz); bool on = g.activeSelf ? d > 480 : d > 540;
                if (!on && g.activeSelf) foreach (var k in laNine[kv.Key]) if (!laFar.TryGetValue(k, out var q) || q == null) { on = true; break; }
                if (on == g.activeSelf) continue; g.SetActive(on); foreach (var k in laNine[kv.Key]) LaShow(k);
            }
        }

        IEnumerator PlanWestLASteps()
        {
            laAll.Clear(); laUp.Clear(); laFar.Clear(); laSoil.Clear(); laWide.Clear(); laNine.Clear(); farLots.Clear(); lotsUp.Clear(); float T = West.TownY; var quarters = new HashSet<Vector2Int>();
            foreach (var c in West.Cells)
            {
                if (Pace.Long) yield return null;
                if (c.Kind == West.Lot.Range) { var open = c; quarters.Add(LaKey(c.R.center.x, c.R.center.y)); var p = Put("Range " + c.N, c.R.xMin, c.R.yMin, c.R.xMax, c.R.yMax, 330, T, t => t.RangeSteps(open)); p.Lo = -30; p.Hi = 1e5f; LaTwin(p, c.R.center.x, c.R.center.y); continue; }
                if (c.Kind == West.Lot.Alpine) { var open = c; quarters.Add(LaKey(c.R.center.x, c.R.center.y)); var p = Put("Valley " + c.N, c.R.xMin, c.R.yMin, c.R.xMax, c.R.yMax, 260, T, t => t.AlpineSteps(open)); p.Lo = -30; p.Hi = 1e5f; LaTwin(p, c.R.center.x, c.R.center.y); continue; }
                if (c.Kind == West.Lot.Desert) { var open = c; quarters.Add(LaKey(c.R.center.x, c.R.center.y)); LaTwin(Put("Desert " + c.N, c.R.xMin, c.R.yMin, c.R.xMax, c.R.yMax, 330, T, t => t.DesertSquareSteps(open)), c.R.center.x, c.R.center.y); continue; }
                var cell = c; var r = c.R; quarters.Add(LaKey(r.center.x, r.center.y)); if (c.Kind == West.Lot.Keep) { if (c.Valley) PlanVaKeep(c); else if (West.InMountains(r.center.x, r.center.y)) PlanMtKeep(c); else if (r.yMin > West.TxFrom) PlanTxKeep(c); else PlanLaKeep(c); }
                bool tall = c.Kind == West.Lot.Tall; LaTwin(Put("LA block " + c.N, r.xMin - c.X0, r.yMin - c.Z0, r.xMax + c.X1, r.yMax + c.Z1, tall ? 300 : 230, c.Y, t => t.LaBlockSteps(cell)).AllHigh(c.Y < 3), r.center.x, r.center.y);
            }
            foreach (var h in West.Homes) if (h.City) quarters.Add(LaKey(h.At.x, h.At.z));
            foreach (var key in quarters) { if (Pace.Long) yield return null; var k = key; var p = Put("LA far " + k.x + " " + k.y, k.x * LaQuarter, k.y * LaQuarter, (k.x + 1) * LaQuarter, (k.y + 1) * LaQuarter, 1400, T, t => t.LaFarSteps(k, null)); p.First = -140; p.Shown = (q, up) => { if (!up) { laFar.Remove(k); laSoil.Remove(k); } }; if (!laNine.TryGetValue(WideOf(k), out var nine)) laNine[WideOf(k)] = nine = new List<Vector2Int>(); nine.Add(k); }
            foreach (var key in laNine.Keys) { if (Pace.Long) yield return null; var k = key; var p = Put("LA far wide " + k.x + " " + k.y, k.x * LaWideSize, k.y * LaWideSize, (k.x + 1) * LaWideSize, (k.y + 1) * LaWideSize, 3400, T, t => t.LaFarSteps(k, laNine[k])); p.First = -100; p.Shown = (q, up) => { if (!up) { laWide.Remove(k); foreach (var m in laNine[k]) LaShow(m); } }; }
            PlanLaSights(); PlanMarinaSights(); PlanRiverSights(); PlanVilla(); PlanPasadenaSights(); PlanTerrace(); PlanLaLife(); PlanVeniceLife(); PlanPlazaLife(); if (Pace.Long) yield return null; PlanWestFreeways(); if (Pace.Long) yield return null; PlanDesertSights(); if (Pace.Long) yield return null; PlanTexasSights(); if (Pace.Long) yield return null; PlanMountainSights(); if (Pace.Long) yield return null; PlanWestGas(); if (Pace.Long) yield return null;
            // The corners where two streets cross and both go on.
            foreach (var a in West.LaRoads)
            {
                if (a == West.SunsetSlant || a == West.MonicaSlant || !LaInland(a)) continue; if (Pace.Long) yield return null;
                foreach (var b in West.LaRoads)
                {
                    if (b == West.SunsetSlant || b == West.MonicaSlant || LaInland(b) || a.Half + b.Half < 14 || a.Country && b.Country) continue; float x = a.P[0].x, z = b.P[0].z; if (z < a.Box.yMin + 1 || z > a.Box.yMax - 1 || x < b.Box.xMin + 1 || x > b.Box.xMax - 1) continue;
                    var one = a; var two = b; Put("LA corner", x - 16, z - 16, x + 16, z + 16, 230, a.P[0].y, t => t.LaCornerSteps(one, two)).AllHigh(a.P[0].y < 3);
                }
            }
        }
        static bool LaInland(West.Road r) => Mathf.Abs(r.P[0].x - r.P[r.P.Count - 1].x) < 0.1f;

        // ---------- Seen from afar ----------

        IEnumerator LaFarSteps(Vector2Int one, List<Vector2Int> nine)
        {
            var houses = new Kit { Chart = true, Far = true }; var ground = nine != null ? houses : new Kit { Chart = true }; string[] wall = { "#EFE9DD", "#D9CDB9", "#C9D3D6", "#E9D3B4", "#D9B79A" }, tile = { "#8A4F3A", "#5E6468", "#6B5F52", "#A8603F" }; var lawn = Sf("grass", "#7F9B4F"); var pave = Sf("concrete", "#C9C2B4");
            var lots = new List<GameObject>();       // stations and dealerships you can look into: each goes by itself, the moment the real one stands
            foreach (var key in nine ?? new List<Vector2Int> { one })
            {
            float Base = key.y * LaQuarter + 140 > West.TxFrom || West.InDesert(key.x * LaQuarter + 140, key.y * LaQuarter + 140, 200) ? -0.03f : -0.12f;
            foreach (var c in West.Cells)
            {
                if (LaKey(c.R.center.x, c.R.center.y) != key) continue; float up = c.Y - West.TownY, Low = Base + up; if (c.Kind == West.Lot.Range) { FarFarm(houses, c); if (Pace.Long) yield return null; foreach (var o in West.OaksOf(c)) { FarOak(houses, o); if (Pace.Long) yield return null; } foreach (var o in West.BrushOf(c)) { if (o.High > 1.5f) houses.Dome(o.Seed % 2 == 0 ? FarOakLeaf : FarOakLeaf2, o.At + Vector3.up * o.High * 0.15f, o.High * 0.5f, o.High * 0.75f, 5, 2); if (Pace.Long) yield return null; } yield return null; continue; } if (c.Kind == West.Lot.Alpine) { foreach (var o in West.FirsOf(c)) { if (o.Seed % 2 == 1) FarAspen(houses, o.At, o.High); else FarPine(houses, o.At, o.High, o.Seed); if (Pace.Long) yield return null; } yield return null; continue; } bool snowy = West.InMountains(c.R.center.x, c.R.center.y); if (c.Kind == West.Lot.Desert) { foreach (var j in West.JoshuasOf(c)) { FarJoshua(houses, j); if (Pace.Long) yield return null; } yield return null; continue; } bool green = c.Green; var all = Rect.MinMaxRect(c.R.xMin - c.X0, c.R.yMin - c.Z0, c.R.xMax + c.X1, c.R.yMax + c.Z1);
                // Where a street cuts through at a slant the ground is laid in squares that keep out of its way.
                if (LaCut(all)) { for (float x = all.xMin; x < all.xMax - 0.5f; x += 8) for (float z = all.yMin; z < all.yMax - 0.5f; z += 8) { if (Pace.Long) yield return null; var q = Rect.MinMaxRect(x, z, Mathf.Min(x + 8, all.xMax), Mathf.Min(z + 8, all.yMax)); if (!LaOnSlant(q.center, 4)) ground.Ground(green ? lawn : pave, q, Low); } } else { foreach (var q in LaDryOf(all)) ground.Ground(snowy ? PineSnow : green ? lawn : pave, q, Low); if (all.Overlaps(West.Basin)) ground.Ground(WestCanal, West.Basin, up - 1.1f); }
                foreach (var g in West.GasSites) if (g.In == c) { if (nine != null) { FarGas(houses, g, up - 0.05f); continue; } var own = new Kit { Chart = true, Far = true }; FarGas(own, g, up - 0.05f); var rise = own.BuildSteps(root, "LA far lot", false, true); while (rise.MoveNext()) yield return null; if (own.Built != null) { lots.Add(own.Built); farLots[g.Name] = own.Built; own.Built.SetActive(!lotsUp.Contains(g.Name)); } } int n = 0; if (Pace.Long) yield return null; foreach (var s in West.PlotOf(c).Shells) { FarHouse(houses, Rect.MinMaxRect(s.Foot.xMin + 0.4f, s.Foot.yMin + 0.4f, s.Foot.xMax - 0.4f, s.Foot.yMax - 0.4f), s.Look, s.Floors, s.Joined, s.Seed, up - 0.3f); if (++n % 6 == 0 || Pace.Long) yield return null; }
                yield return null;
            }
            int m = 0; foreach (var h in West.Homes)
            {
                if (!h.City || LaKey(h.At.x, h.At.z) != key) continue; bool court = WestEstate.CourtAt(h.At) != null; if (West.InMountains(h.At.x, h.At.z)) { if (!court) FarCabin(houses, h); if (++m % 12 == 0) yield return null; continue; } var turn = Quaternion.Euler(0, h.Turn, 0); float up = h.At.y - West.TownY, Low = Base + up; float deep = FarSetBack(h) ? 15 - FarBehind : 10; var c = h.At + turn * V(0, 0, deep / 2 - 15); c.y = up; bool side = Mathf.Abs(Mathf.Sin(h.Turn * Mathf.Deg2Rad)) > 0.5f; float high = 3.3f + h.N % 3 * 0.3f, w = side ? deep : 12.4f, d = side ? 12.4f : deep;
                if (!court && TexasHome(h)) FarTexasHouse(houses, h); else if (!court && Bungalow(h)) FarBungalow(houses, h); else if (!court && Mansion(h)) FarMansion(houses, h); else if (!court) { houses.Block(Pt(wall[h.N % 5], 0.2f), c + Vector3.up * -0.2f, V(w, high, d), 0, 0.5f, false); houses.Block(Pt(tile[h.N % 4], 0.15f), c + Vector3.up * high, V(w + 0.8f, 0.45f, d + 0.8f)); } var a = h.At + turn * V(-11.7f, 0, 4.4f); var b = h.At + turn * V(11.7f, 0, -27); ground.Ground(lawn, Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)), Low + 0.02f); if (++m % 12 == 0) yield return null;
            }
            }
            IEnumerator steps; if (nine == null) { steps = ground.BuildSteps(root, "LA ground", false, true); while (steps.MoveNext()) yield return null; laSoil[one] = ground.Built; } steps = houses.BuildSteps(root, "LA far", false, true); while (steps.MoveNext()) yield return null;
            if (nine != null) { if (houses.Built != null) { houses.Built.SetActive(false); laWide[one] = houses.Built; } }
            else if (houses.Built != null) { foreach (var o in lots) o.transform.SetParent(houses.Built.transform, true); laFar[one] = houses.Built; LaShow(one); }
        }
        static bool LaCut(Rect r) { foreach (var o in new[] { West.SunsetSlant, West.MonicaSlant }) if (r.xMax > o.Box.xMin - 12 && r.xMin < o.Box.xMax + 12 && r.yMax > o.Box.yMin - 12 && r.yMin < o.Box.yMax + 12) return true; return false; }
        static bool LaOnSlant(Vector2 q, float pad) { foreach (var o in new[] { West.SunsetSlant, West.MonicaSlant }) if (q.x > o.Box.xMin - 20 && q.x < o.Box.xMax + 20 && q.y > o.Box.yMin - 20 && q.y < o.Box.yMax + 20 && o.Off(q.x, q.y, out _, out _) < o.Half + pad) return true; return false; }
        /// The yacht basin stays open water: whatever paves the block round it is laid in the four strips beside it.
        static IEnumerable<Rect> LaDryOf(Rect r)
        {
            var b = West.Basin; if (!r.Overlaps(b)) { yield return r; yield break; }
            if (r.yMin < b.yMin) yield return Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, b.yMin); if (r.yMax > b.yMax) yield return Rect.MinMaxRect(r.xMin, b.yMax, r.xMax, r.yMax); float z0 = Mathf.Max(r.yMin, b.yMin), z1 = Mathf.Min(r.yMax, b.yMax);
            if (r.xMin < b.xMin) yield return Rect.MinMaxRect(r.xMin, z0, b.xMin, z1); if (r.xMax > b.xMax) yield return Rect.MinMaxRect(b.xMax, z0, r.xMax, z1);
        }
        /// Ground laid in squares wherever a slanting street runs through, in one piece everywhere else.
        IEnumerator LaFloorSteps(Kit k, Material m, Rect r, float y)
        {
            if (!LaCut(r)) { foreach (var q in LaDryOf(r)) k.Ground(m, q, y); yield break; }
            const float U = 2.5f; for (float x = r.xMin; x < r.xMax - 0.05f; x += U) { if (Pace.Long) yield return null; float from = float.NaN; for (float z = r.yMin; ; z += U) { bool end = z > r.yMax - 0.05f, shut = end || LaOnSlant(new Vector2(Mathf.Min(x + U / 2, r.xMax), z + U / 2), 3.2f); if (!shut && float.IsNaN(from)) from = z; if (shut && !float.IsNaN(from)) { k.Ground(m, Rect.MinMaxRect(x, from, Mathf.Min(x + U, r.xMax), Mathf.Min(z, r.yMax)), y); from = float.NaN; } if (end) break; } }
        }

        // ---------- A block ----------

        IEnumerator LaBlockSteps(West.Cell c)
        {
            var r = c.R; var plot = West.PlotOf(c); if (Pace.Long) yield return null; var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(r.xMin - c.X0, r.yMin - c.Z0, r.xMax + c.X1, r.yMax + c.Z1)); fronts.Pick = LaShops(r.center); fronts.Plaza = c.Kind == West.Lot.Tall; var lawn = Sf("grass", "#7B9E4B"); var slabs = Sf("slabs", c.Kind == West.Lot.Tall ? "#D6CFC2" : "#C6BFB2"); var gravel = Sf("gravel", "#A79C88"); if (Pace.Long) yield return null; bool snowy = West.InMountains(r.center.x, r.center.y); var snow = new SnowPile();
            var floor = LaFloorSteps(kit, snowy ? PineSnow : c.Kind == West.Lot.Under ? gravel : c.Green ? lawn : Sf("concrete", "#C9C2B4"), Rect.MinMaxRect(r.xMin - 0.05f, r.yMin - 0.05f, r.xMax + 0.05f, r.yMax + 0.05f), 0.004f); while (floor.MoveNext()) yield return null;
            foreach (var (q, green) in plot.Open) { if (snowy) { if (c.Kind != West.Lot.Homes) SnowGap(kit, snow, fronts, q, c.N); if (Pace.Long) yield return null; continue; } if (c.Kind == West.Lot.Homes || c.Kind == West.Lot.Under) continue; floor = LaFloorSteps(kit, green ? lawn : slabs, q, green ? 0.03f : c.Kind == West.Lot.Tall ? 0.016f : 0.025f); while (floor.MoveNext()) yield return null; } yield return null;
            foreach (var s in plot.Shells) { CityBuilding(kit, fronts, s.Foot, s.Look, s.Floors, s.Streets, s.Joined, s.Seed); if (Pace.Long) yield return null; ShadeFoot(kit, s.Foot); yield return null; }
            if (!snowy) ShopsPutOut(fronts); if (Pace.Long) yield return null;
            foreach (var q in plot.Cars) { if (snowy) SnowLot(kit, snow, q); else CoastLot(kit, lit, fronts, q); yield return null; }
            // A lot between the shops: a few cars' room, open to the sidewalk.
            foreach (var (q, green) in plot.Open)
            {
                if (green && c.Kind == West.Lot.Flats && r.xMax > West.DzFrom) { int i = 0; for (float x = q.xMin + 2; x < q.xMax - 1; x += 13.5f) { if (Pace.Long) yield return null; bool low = q.center.y < r.center.y; var at = V(x, 0, low ? q.yMin + 1.8f : q.yMax - 1.8f); if (Pace.Long) yield return null; if (West.Cells.Count > 0 && !LaOnSlant(new Vector2(at.x, at.z), 6) && !West.Roofed(at.x, at.z, 3)) { if (r.yMin < West.TxFrom && (c.N + i++) % 3 == 0) Palm(at, 9 + (c.N + i) % 4); else StreetTree(at, c.N * 3 + i); } } }
                if (c.Kind == West.Lot.Tall && !snowy) LaPlaza(kit, lit, fronts, q, plot, c.N); if (Pace.Long) yield return null;
            }
            if (c.Kind == West.Lot.Tall && !snowy) TowerYards(kit, fronts, c, plot); if (Pace.Long) yield return null;
            if (!snowy) { var life = BlockLifeSteps(kit, fronts, c, plot); while (life.MoveNext()) yield return null; }
            // The square between the towers: paving in two colors, and something to sit on, look at or walk round wherever there's room.
            if (c.Kind == West.Lot.Tall && !snowy)
            {
                var mid = r.center; var fill = Dress(kit, lit, fronts, Rect.MinMaxRect(r.xMin + 5, r.yMin + 5, r.xMax - 5, r.yMax - 5), Fill.Plaza, c.N + 3, c.N % 2 == 0 ? "#C8322E" : "#2F6B46", 11.5f, 2.6f, p => (new Vector2(p.x, p.z) - mid).sqrMagnitude < 121 || West.Roofed(p.x, p.z, 4) || LaOnSlant(new Vector2(p.x, p.z), 6)); while (fill.MoveNext()) yield return null;
            }
            yield return null; if (snowy) { var walks = MountainSidewalks(kit, snow, fronts, c); while (walks.MoveNext()) yield return null; yield return null; snow.Build(root, PineSnow, "Street snow"); yield return null; } else { var walks = r.yMin > West.TxFrom ? TexasSidewalks(kit, fronts, c) : r.xMax < West.DzFrom ? DesertSidewalks(kit, fronts, c) : LaSidewalks(kit, lit, fronts, c); if (Pace.Long) yield return null; while (walks.MoveNext()) yield return null; } yield return null;
            var close = CloseFrontsSteps(fronts, kit, lit, "LA block"); while (close.MoveNext()) yield return null;
        }

        /// The open middle of a block of towers: a pool or a planted square, trees and benches.
        void LaPlaza(Kit k, Kit lit, CityFronts fronts, Rect r, West.Plot plot, int n)
        {
            var c = V(r.center.x, 0, r.center.y); bool Free(float x, float z, float pad) { foreach (var s in plot.Shells) if (x > s.Foot.xMin - pad && x < s.Foot.xMax + pad && z > s.Foot.yMin - pad && z < s.Foot.yMax + pad) return false; return !West.AtGas(x, z, pad) && !LaOnSlant(new Vector2(x, z), 5) && !West.Roofed(x, z, 4); }
            var stone = Sf("concrete", "#E2DACB"); if (Free(c.x, c.z, 5)) { if (n % 2 == 0) WestFountain(k, c); else { k.Ring(stone, c, 4, 0.5f, 28); k.Disc(Sf("grass", "#6F9A45"), c + Vector3.up * 0.44f, 3.9f, 28); StreetTree(c + Vector3.up * 0.3f, n); Solids.Add(new Rect(c.x - 3.4f, c.z - 3.4f, 6.8f, 6.8f)); } }
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, x = c.x + Mathf.Cos(a) * Mathf.Min(r.width * 0.42f, 12 + i % 3 * 9), z = c.z + Mathf.Sin(a) * Mathf.Min(r.height * 0.42f, 12 + i % 2 * 12); if (!Free(x, z, 2.5f)) continue; if (i % 3 == 0) GlobeLamp(k, V(x, 0, z), 4.2f); else if (i % 3 == 1 && r.yMin < West.TxFrom) Palm(V(x, 0, z), 10 + (n + i) % 4); else StreetTree(V(x, 0, z), n + i); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.2f, x = c.x + Mathf.Cos(a) * 8, z = c.z + Mathf.Sin(a) * 8; if (!Free(x, z, 1.2f)) continue; Bench(p, x, z, 90 - a * Mathf.Rad2Deg + 180); if (i % 2 == 0) Bin(d, V(x + 1.6f, 0, z)); } });
        }

        /// What stands on the sidewalks round a block: tall palms and lamps along the boulevards, shade trees on the avenues, benches, meters.
        IEnumerator LaSidewalks(Kit k, Kit lit, CityFronts fronts, West.Cell c)
        {
            var r = c.R; bool homes = c.Kind == West.Lot.Homes; bool Ok(Vector3 q) => !West.AtGas(q.x, q.z, 0.3f) && !LaOnSlant(new Vector2(q.x, q.z), 0.5f) && !West.Roofed(q.x, q.z, 2.4f); var benches = new List<(Vector3 at, float turn)>(); var posts = new List<Vector3>(); var gaps = new List<(Vector3 at, float turn)>(); int step = 0;
            foreach (bool north in new[] { true, false })
            {
                float walk = north ? c.X0 : c.X1; if (walk <= 0) continue; float x = north ? r.xMin - walk + 0.85f : r.xMax + walk - 0.85f; var over = V(north ? -1 : 1, 0, 0);
                for (float z = r.yMin + 7; z < r.yMax - 4; z += 12, step++) { if (Pace.Long) yield return null; var at = V(x, 0.1f, z); if (!Ok(at)) continue; if (step % 4 == 2) RoadLamp(k, at, over, 8.6f); else if (c.Valley && r.xMax < -2400 && r.yMin > 3000) StreetOak(k, at, c.N + step); else if (c.Valley && r.xMax < -2400 && step % 2 == 0) StreetTree(at, c.N * 3 + step); else Palm(at, (c.N + step) % 3 == 0 ? 15 : 12 + (c.N + step) % 4); if (c.Busy) { if (step % 3 == 0) benches.Add((V(x, 0.12f, z + 4), north ? 90 : 270)); if (!West.AtGas(x, z + 6)) posts.Add(V(x, 0.12f, z + 6)); var g = V(x, 0.12f, z + 8.7f); if (z + 8.7f < r.yMax - 5 && Ok(g)) gaps.Add((g, north ? 90 : 270)); } }
            }
            foreach (bool near in new[] { true, false })
            {
                float walk = near ? c.Z0 : c.Z1; if (walk <= 0) continue; float z = near ? r.yMin - walk + 0.85f : r.yMax + walk - 0.85f; var over = V(0, 0, near ? -1 : 1);
                for (float x = r.xMin + 8; x < r.xMax - 5; x += 13, step++) { if (Pace.Long) yield return null; var at = V(x, 0.1f, z); if (!Ok(at)) continue; if (step % 4 == 1) RoadLamp(k, at, over, 7.6f); else if (homes && InBeverly(r.center.x, r.center.y)) Palm(at, 15 + (c.N + step) % 3); else if ((c.N + step) % 5 == 0) Palm(at, 11); else StreetTree(at, c.N * 5 + step); if (!homes && step % 4 == 2) benches.Add((V(x + 5, 0.12f, z), near ? 0 : 180)); var g = V(x + 9, 0.12f, z); if (!homes && x + 9 < r.xMax - 5 && (c.Busy || step % 2 == 0) && Ok(g)) gaps.Add((g, near ? 0 : 180)); }
            }
            CurbLife(fronts, gaps, CityCurb, c.N, c.Busy);
            fronts.Details.Add(d =>
            {
                var steel = Pt("#6E767B", 0.6f); var head = Pt("#30363B", 0.5f); foreach (var q in posts) { d.Cyl(steel, q, 0.03f, 1.05f, 7); d.Box(head, q + V(0, 1.2f, 0), V(0.17f, 0.32f, 0.13f), 0, 0.5f, true, true); d.Dome(head, q + V(0, 1.35f, 0), 0.085f, 0.08f, 8, 2); }
                foreach (var (q, turn) in benches) { if (!Ok(q)) continue; var p = PenAt(d, V(0, q.y, 0)); Bench(p, q.x, q.z, turn); Bin(d, q + Quaternion.Euler(0, turn, 0) * V(1.7f, 0, 0)); }
                foreach (var q in new[] { V(r.xMin - c.X0 + 0.7f, 0.13f, r.yMin + 2), V(r.xMax + c.X1 - 0.7f, 0.13f, r.yMax - 2) }) if (Ok(q)) Hydrant(d, q, 1);
            });
        }

        // ---------- Corners ----------

        /// Signals over all four ways in: the boulevard has the green. Each arm carries the name of the street you're about to cross.
        IEnumerator LaCornerSteps(West.Road a, West.Road b)
        {
            var k = new Kit { Chart = true }; var at = V(a.P[0].x, 0, b.P[0].z); var steel = Pt("#8E959A", 0.55f); var dark = Pt("#23262A", 0.4f);
            foreach (var (f, road, cross) in new[] { (V(0, 0, 1), a, b), (V(0, 0, -1), a, b), (V(1, 0, 0), b, a), (V(-1, 0, 0), b, a) })
            {
                // f is the way the cars go; the post stands past the crossing on their right.
                var right = V(f.z, 0, -f.x); var foot = at + f * (cross.Half + 1.1f) + right * (road.Half + 1.1f) + Vector3.up * 0.1f; float len = road.Half + 0.6f, yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; k.Cyl(steel, foot, 0.15f, 6.2f, 10, true, 0.5f, 0.1f); Vector3 s0 = foot + Vector3.up * 5.9f, s1 = s0 - right * len + Vector3.up * 0.45f; k.Tube(steel, s0, s1, 0.085f, 8, true, 0.05f);
                foreach (float u in road.Half > 7.5f ? new[] { 0.45f, 0.95f } : new[] { 0.8f }) { var c = Vector3.Lerp(s0, s1, u) - f * 0.14f + Vector3.down * 0.12f; k.Box(dark, c, V(0.36f, 1.05f, 0.24f), yaw, 0.5f, true, true); for (int j = 0; j < 3; j++) { bool on = road == a ? j == 2 : j == 0; k.Box(on ? Shapes.Glow(Shapes.Hex(j == 2 ? "#4BE38A" : "#FF4A3C")) : Pt(j == 0 ? "#5A1C1C" : j == 1 ? "#5A4A1A" : "#1C4A2C", 0.5f), c - f * 0.13f + Vector3.up * (0.32f - j * 0.32f), V(0.22f, 0.22f, 0.03f), yaw, 0.5f, true, true); } }
                Sign(Vector3.Lerp(s0, s1, 0.68f) - f * 0.12f + Vector3.up * 0.15f, yaw + 180, cross.Name.ToUpper(), "#1F6B45", 2.7f, 0.5f, root);
                // The button on the post and the little man.
                k.Box(dark, foot + V(0, 1.1f, 0) - f * 0.17f, V(0.14f, 0.24f, 0.08f), yaw, 0.5f, true, true); k.Box(dark, foot + V(0, 2.7f, 0) - right * 0.24f, V(0.3f, 0.4f, 0.24f), yaw, 0.5f, true, true);
            }
            var steps = k.BuildSteps(root, "LA corner", true, true); while (steps.MoveNext()) yield return null;
        }
    }
}
