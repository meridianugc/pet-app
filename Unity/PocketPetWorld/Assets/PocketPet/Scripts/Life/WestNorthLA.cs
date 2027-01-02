using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// North of Chavez: Echo Park with its lake, its lotus and the skyline behind the fountains, bungalow streets, Elysian Park. Its blocks and
    /// houses are the very last, so nobody else's number changes.
    public static partial class West
    {
        public const float NoZ0 = 3210, NoZ1 = 3670, NoX0 = -1050, NoX1 = -660; public static readonly Rect NorthFlat = Rect.MinMaxRect(-1064, 3196, -672, 3684);
        static void PlanNorthRoads()
        {
            const float T = TownY; void Join(Road a, Road b) { if (a == null) return; a.Next = b; b.Prev = a; } float[] zs = { NoZ0, 3330, 3440, 3550, NoZ1 }, xs = { NoX1, -780, -910, NoX0 };
            Road Old(float z) => LaRoads.Find(r => r.P.Count > 1 && Mathf.Abs(r.P[0].z - z) < 1 && Mathf.Abs(r.P[1].z - z) < 1 && Mathf.Abs(r.P[r.P.Count - 1].x - NoX1) < 1);
            foreach (var (name, z, half, walk, main, to) in new[] { ("Echo Park Ave", 3330f, 7f, 3f, false, NoX0), ("N Broadway", 3440f, 7f, 3f, false, NoX0), ("N Main St", 3550f, 6f, 3f, false, -910f), ("N Spring St", NoZ1, 7f, 3f, false, NoX0) }) { var old = Old(z); Join(old, FlatStreet(name, half, walk, main, false, z, NoX1, to, T, xs)); }
            FlatStreet("Glendale Blvd", 7, 3, false, false, NoZ0, -780, NoX0, T, xs); FlatStreet("College St", 6, 3, false, true, -780, NoZ0, NoZ1, T, zs); FlatStreet("Academy Rd", 6, 3, false, true, -910, 3330, NoZ1, T, zs); FlatStreet("Baxter St", 6, 3, false, true, NoX0, NoZ0, NoZ1, T, zs);
        }
        static void PlanNorthCells(System.Action<float, float, float, float> block)
        {
            int from = Cells.Count; void Is(Lot k, int least, int most, bool busy, string name = null) { var c = Cells[Cells.Count - 1]; c.Kind = k; c.Least = least; c.Most = most; c.Busy = busy; c.Name = name; }
            block(NoX0, NoZ0, -780, 3330); Is(Lot.Keep, 1, 1, true, "Echo Park Lake"); block(NoX0, 3440, -910, NoZ1); Is(Lot.Keep, 1, 1, false, "Elysian Park");
            Cells.Add(new Cell { N = Cells.Count, R = Rect.MinMaxRect(-768, 3228, -672, 3320), X0 = 3, X1 = 4, Z1 = 3 }); Is(Lot.Shops, 1, 2, true); block(-780, 3330, NoX1, 3440); Is(Lot.Flats, 2, 3, true); block(-910, 3330, -780, 3440); Is(Lot.Homes, 1, 2, false); block(NoX0, 3330, -910, 3440); Is(Lot.Homes, 1, 1, false);
            block(-780, 3440, NoX1, 3550); Is(Lot.Shops, 1, 2, true); block(-780, 3550, NoX1, NoZ1); Is(Lot.Arts, 1, 2, true); block(-910, 3440, -780, 3550); Is(Lot.Homes, 1, 2, false); block(-910, 3550, -780, NoZ1); Is(Lot.Homes, 1, 1, false);
            for (int i = from; i < Cells.Count; i++) Cells[i].Late = true;
        }
        static void PlanNorthMap(System.Action<string, int, float, float, float, float> M) { M("#D9D3C6", 1, -1064, 3196, -672, 3684); M("#9BB77C", 2, -1041, 3220, -789, 3320); M("#6FB3C8", 3, -1010, 3244, -820, 3296); M("#9BB77C", 2, -1041, 3450, -919, 3660); }
        static void NorthDistricts(System.Action<string, float, float, float, float> D) { D("Elysian Park", -1064, 3440, -910, 3684); D("Echo Park", -1064, 3196, -780, 3440); D("Lincoln Heights", -780, 3440, -706, 3684); D("Echo Park", -780, 3224, -706, 3440); D("Solano Canyon", -910, 3440, -780, 3684); }
    }

    public static partial class SouthSights
    {
        /// A lotus: a round leaf on the water, or a pink flower over it.
        static void Lotus(Kit k, Vector3 at, float r, int n)
        {
            k.Disc(P(n % 3 == 0 ? "#5E8F4A" : "#4F7F42", 0.35f), at + Vector3.up * (0.03f + n % 5 * 0.006f), r, 10); if (n % 4 != 0) return; var s = at + V(r * 0.4f, 0, 0); k.Tube(P("#5E8F4A", 0.2f), s, s + Vector3.up * 0.55f, 0.025f, 5, false); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(P(i % 2 == 0 ? "#F2A6C0" : "#F8CBDA", 0.3f), s + Vector3.up * 0.55f, s + Vector3.up * (i % 2 == 0 ? 0.82f : 0.92f) + o * (i % 2 == 0 ? 0.28f : 0.14f), 0.075f, 6, true, 0.015f); } k.Dome(P("#F0C84A", 0.3f), s + Vector3.up * 0.58f, 0.07f, 0.1f, 7, 2);
        }
        /// The water of Echo Park, its bank and the walk round it. Its long way runs along x; half its width at a spot:
        public const float EchoLong = 104; public static float EchoHalf(float u) { float t = Mathf.Abs(u) / EchoLong; return t >= 1 ? 0 : (31 - 5 * Mathf.Sin(u * 0.04f)) * Mathf.Sqrt(1 - Mathf.Pow(t, 3.2f)); } public static float EchoBend(float u) => 3 * Mathf.Sin(u * 0.03f + 0.6f);
        public static IEnumerable<int> EchoLake(Kit k, Material water, Vector3 c)
        {
            var rim = Skin("concrete", "#CFC8BA"); var path = Skin("slabs", "#DCD2BE"); const int N = 84; for (int i = 0; i < N; i++)
            {
                float p = Mathf.Lerp(-EchoLong, EchoLong, i / (float)N), q = Mathf.Lerp(-EchoLong, EchoLong, (i + 1f) / N); Vector3 E(float u, int e, float o, float y) => c + V(u, y, EchoBend(u) + e * (EchoHalf(u) + o)); Lay(k, water, E(p, -1, 0, 0.2f), E(q, -1, 0, 0.2f), E(q, 1, 0, 0.2f), E(p, 1, 0, 0.2f));
                foreach (int e in new[] { -1, 1 }) { Lay(k, rim, E(p, e, 0, 0.42f), E(q, e, 0, 0.42f), E(q, e, 0.5f, 0.42f), E(p, e, 0.5f, 0.42f)); Facing(k, rim, E(p, e, 0.5f, 0), E(q, e, 0.5f, 0), E(q, e, 0.5f, 0.42f), E(p, e, 0.5f, 0.42f), V(0, 0, e)); Facing(k, rim, E(p, e, 0, 0.1f), E(q, e, 0, 0.1f), E(q, e, 0, 0.42f), E(p, e, 0, 0.42f), V(0, 0, -e)); Lay(k, path, E(p, e, 2, 0.045f), E(q, e, 2, 0.045f), E(q, e, 5, 0.045f), E(p, e, 5, 0.045f)); }
                float w = Mathf.Min(EchoHalf(p), EchoHalf(q)) + 0.45f, mid = c.z + (EchoBend(p) + EchoBend(q)) / 2; if (w > 0.6f) Solid(c.x + p, mid - w, c.x + q, mid + w); if (i % 10 == 0) yield return 1;
            }
            // Lotus along the north end, reeds at the edge, the island with its palms and the little red bridge to it.
            var rng = new System.Random(41); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); for (int i = 0; i < 150; i++) { float u = R(-99, -62), h = EchoHalf(u) - 1.2f; if (h < 1) continue; Lotus(k, c + V(u, 0.2f, EchoBend(u) + R(-h, h)), R(0.35f, 0.75f), i); if (i % 30 == 29) yield return 1; } for (int i = 0; i < 60; i++) { float u = R(-96, 96); int e = i % 2 * 2 - 1; var b = c + V(u, 0.15f, EchoBend(u) + e * (EchoHalf(u) - R(0.3f, 1))); for (int j = 0; j < 4; j++) k.Tube(P(j % 2 == 0 ? "#6F8F4A" : "#8E9A4E", 0.1f), b + V(R(-0.3f, 0.3f), 0, R(-0.2f, 0.2f)), b + V(R(-0.5f, 0.5f), R(0.7f, 1.5f), R(-0.3f, 0.3f)), 0.025f, 4, false, 0.006f); } yield return 1;
            var g = c + V(-44, 0, EchoBend(-44)); k.Cyl(P("#7F8F56", 0.1f), g + Vector3.up * 0.1f, 8.4f, 0.5f, 28, true, 0.5f, 7.2f); k.Dome(Skin("grass", "#6F9A45"), g + Vector3.up * 0.58f, 7.2f, 0.9f, 28, 4); float side = EchoHalf(-44) + 0.6f; var red = P("#B8382A", 0.45f); var deck = Skin("timber", "#9A7A54"); for (int i = 0; i < 12; i++) { Vector3 D(float t, float o) => g + V(o, 0.5f + 1.5f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(6.6f, side, t)); float a = i / 12f, b = (i + 1) / 12f; Lay(k, deck, D(a, -1.1f), D(b, -1.1f), D(b, 1.1f), D(a, 1.1f)); Facing(k, deck, D(a, -1.1f) - V(0, 0.15f, 0), D(b, -1.1f) - V(0, 0.15f, 0), D(b, 1.1f) - V(0, 0.15f, 0), D(a, 1.1f) - V(0, 0.15f, 0), Vector3.down); foreach (int e in new[] { -1, 1 }) { var up = Vector3.up * 0.95f; k.Tube(red, D(a, e * 1.1f) + up, D(b, e * 1.1f) + up, 0.06f, 6); k.Tube(red, D(a, e * 1.1f) + up * 0.5f, D(b, e * 1.1f) + up * 0.5f, 0.035f, 5); k.Tube(red, D(a, e * 1.1f) - V(0, 0.2f, 0), D(a, e * 1.1f) + up * 1.08f, 0.05f, 6); Facing(k, red, D(a, e * 1.14f) - V(0, 0.3f, 0), D(b, e * 1.14f) - V(0, 0.3f, 0), D(b, e * 1.14f), D(a, e * 1.14f), V(e, 0, 0)); } }
            // Its gate on the bank is shut: the birds have the island.
            foreach (int e in new[] { -1, 1 }) k.Cyl(red, g + V(e * 1.1f, 0, side + 0.3f), 0.09f, 1.9f, 8); for (int i = 0; i < 9; i++) k.Tube(red, g + V(-1 + i * 0.25f, 0.5f, side + 0.3f), g + V(-1 + i * 0.25f, 1.6f, side + 0.3f), 0.025f, 5); foreach (float y in new[] { 0.6f, 1.55f }) k.Tube(red, g + V(-1.1f, y, side + 0.3f), g + V(1.1f, y, side + 0.3f), 0.04f, 6); Solid(g.x - 1.2f, g.z + side - 0.3f, g.x + 1.2f, g.z + side + 0.75f); yield return 1;
        }
    }

    public partial class Town
    {
        bool PlanNorth(West.Cell c)
        {
            var r = c.R; const float T = West.TownY; switch (c.Name)
            {
                case "Echo Park Lake": Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, 800, T, t => t.EchoSteps(r)); return true;
                case "Elysian Park": Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, 380, T, t => t.VillageParkSteps(r, "ELYSIAN PARK")); Put("Avenue of the Palms", r.xMin, r.yMin, r.xMax, r.yMax, 800, T, t => t.ElysianSteps(r)); return true;
            }
            return false;
        }
        IEnumerator ElysianSteps(Rect r) { var k = new Kit { Chart = true }; for (int i = 0; i < 15; i++) foreach (float x in new[] { r.xMin + 1.8f, r.xMax - 1.8f }) { Palm(V(x, 0, r.yMin + 6 + i * (r.height - 12) / 14), 17 + (i * 3 + (int)x) % 4); if (Pace.Long) yield return null; } var up = Steps(k, root, "Elysian palms"); while (up.MoveNext()) yield return null; }

        IEnumerator EchoSteps(Rect r)
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = BoylePick; var c = V(r.center.x, 0, r.center.y); k.Ground(Sf("grass", "#6F9A45"), r, 0.02f); foreach (int _ in SouthSights.EchoLake(k, WestPool, c)) yield return null; Map.Add((new Rect(c.x - 96, c.z - 24, 192, 48), Shapes.Hex("#6FB3C8"), 3)); float Bank(float u, int e) => c.z + SouthSights.EchoBend(u) + e * SouthSights.EchoHalf(u);
            // The tall fountains in the south half, where the skyline stands behind them.
            foreach (var (u, high, w) in new[] { (28f, 16f, 2.6f), (46, 11, 2), (10, 11, 2) }) VaJets(k, c + V(u, 0.2f, SouthSights.EchoBend(u)), w, high, 14); foreach (float a in new[] { 0.4f, 1.7f, 3, 4.4f, 5.6f }) Palm(c + V(-44 + Mathf.Cos(a) * 4, 0.9f, SouthSights.EchoBend(-44) + Mathf.Sin(a) * 4), 11 + (int)(a * 3) % 4); yield return null;
            // The boathouse: white with a red roof and a little lighthouse, its dock on the water. The lady of the lake in stone, at the point.
            { float u = 72; var b = V(c.x + u, 0, Bank(u, -1) - 3.6f); var white = Sf("stucco", "#F4EEDF"); var tile = Sf("rooftile", "#B8563A"); var glass = Pt("#33444C", 0.85f); var wood = Sf("timber", "#9A7A54"); Mass(k, white, b.x - 9, b.z - 4, b.x + 9, b.z + 3, 0, 3.8f); k.Hip(tile, b + V(0, 3.8f, -0.5f), 18, 7, 2, 0, 0.7f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float x = b.x - 7 + i * 3.5f, z = e < 0 ? b.z - 4 : b.z + 3; k.Box(Pt("#2A4A7A", 0.4f), V(x, 1.9f, z + e * 0.05f), V(2, 2.4f, 0.12f), 0, 0.5f, true, true); k.Box(glass, V(x, 1.9f, z + e * 0.12f), V(1.7f, 2.1f, 0.08f), 0, 0.5f, true, true); HillHouses.After(lit).Box(HillHouses.Lamp(), V(x, 1.9f, z + e * 0.3f), V(1.6f, 2, 0.02f), 0, 0.5f, true, true); } k.Cyl(white, b + V(9.5f, 0, 1.5f), 1.7f, 7.4f, 16, true, 0.5f, 1.4f); k.Cyl(Pt("#2A4A7A", 0.4f), b + V(9.5f, 7.4f, 1.5f), 1.8f, 0.2f, 16); k.Cyl(glass, b + V(9.5f, 7.6f, 1.5f), 1.1f, 1.3f, 12); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE2A0")), b + V(9.5f, 7.9f, 1.5f), 0.4f, 0.7f, 8); k.Cyl(tile, b + V(9.5f, 8.9f, 1.5f), 1.6f, 1.3f, 16, true, 0.5f, 0.05f); Solids.Add(new Rect(b.x + 7.8f, b.z - 0.2f, 3.4f, 3.4f)); k.Box(wood, V(b.x, 0.5f, b.z + 6.6f), V(16, 0.14f, 5), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) foreach (float z in new[] { 4.4f, 9 }) k.Cyl(wood, b + V(-7.6f + i * 3.8f, 0, z), 0.13f, 1.4f, 8); Sign(b + V(0, 3.45f, -4.16f), 180, "ECHO PARK BOATHOUSE", "#2A4A7A", 11, 0.6f, root); Sign(b + V(0, 3.45f, 3.16f), 0, "PEDAL BOATS", "#2A4A7A", 6, 0.6f, root); for (int i = 0; i < 4; i++) SwanBoat(k, b + V(-6 + i * 4, 0.15f, 11.4f)); foreach (var (x, y) in new[] { (-5f, 170f), (-3.6f, 200), (4, 180) }) SeatAt(b + V(x, 0.04f, -6.4f), y, Rest.Stand); }
            { float u = 98; var b = V(c.x + 109, 0, c.z + SouthSights.EchoBend(u)); var stone = Sf("ashlar", "#E4DCC8"); k.Cyl(stone, b, 1.5f, 0.5f, 16); k.Block(stone, b + Vector3.up * 0.5f, V(1.3f, 1.7f, 1.3f)); Firm(b, 0.9f); EuroStatue(k, stone, b + Vector3.up * 2.2f, 3.2f, 270, 1); for (int i = 0; i < 3; i++) FlowerRound(k, fronts, b + V(-2 + i * 2, 0, i % 2 == 0 ? 4.6f : -4.6f), 1.3f, i + 3); } yield return null;
            // Swan boats going round, one behind the other, never near the fountains.
            for (int i = 0; i < 3; i++) { var go = new GameObject("Swan boat").transform; go.SetParent(root, false); var q = new Kit(); SwanBoat(q, Vector3.zero); q.Build(go, "Swan", true, true); float off = i * 2.1f; void Row(float t) { if (go == null) return; Vector3 At(float a) => c + V(-4 + Mathf.Cos(a) * 30 - 2, 0.15f, SouthSights.EchoBend(-4) + Mathf.Sin(a) * 17.5f); float a0 = t * 0.045f + off; var p = At(a0); if (Mathf.Abs(p.x - c.x - 10) < 6 && Mathf.Abs(p.z - c.z) < 5) p.z += 5; go.localPosition = p + Vector3.up * Mathf.Sin(t * 1.3f + off) * 0.03f; go.localRotation = Quaternion.LookRotation(At(a0 + 0.02f) - At(a0)); } Row(0); parcel.Ticks.Add(Row); } yield return null;
            // Palms and trees round the water, lamps, benches that look at it, blankets, carts, a band.
            for (int i = 0; i < 30; i++) { float u = -112 + i * 7.7f; foreach (int e in new[] { -1, 1 }) { float uu = Mathf.Clamp(u, -103, 103); var p = V(c.x + u, 0, Mathf.Abs(u) > 103 ? c.z + e * 9 : Bank(uu, e) + e * 7); if (p.z < r.yMin + 1.2f || p.z > r.yMax - 1.2f || e < 0 && Mathf.Abs(u - 74) < 16 || u > 100) continue; if (i % 2 == 0) Palm(p, 14 + i % 5); else if (i % 4 == 1) StreetTree(p, i * 5 + e); else { GlobeLamp(k, V(p.x, 0, p.z - e * 1.2f), 3.9f); Spot(V(p.x, 0, p.z - e * 1.2f), 0.2f); } if (i % 2 == 0) Spot(p, 0.4f); if (Pace.Long) yield return null; } }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 13; i++) foreach (int e in new[] { -1, 1 }) { float u = -84 + i * 14; if (e < 0 && Mathf.Abs(u - 74) < 15 || e > 0 && Mathf.Abs(u + 44) < 4) continue; Bench(p, c.x + u, Bank(u, e) + e * 5.9f, e > 0 ? 180 : 0); if (i % 2 == 0) Shrub(p, c.x + u + 3, Bank(u, e) + e * 1.4f, 0.45f, "6F8F4A", i % 4 == 0 ? "#F2D23A" : "#E07FA0", i); } }); StreetCart(k, fronts, V(r.xMax - 7, 0, r.yMin + 12), 250, 0); StreetCart(k, fronts, V(r.xMax - 7, 0, r.yMax - 12), 290, 1); StreetCart(k, fronts, V(c.x - 20, 0, r.yMax - 5), 0, 2); StreetBand(k, fronts, V(r.xMax - 9, 0, r.yMax - 26), 270); yield return null;
            foreach (var (u, e, y) in new[] { (60f, 1, 180f), (52, 1, 200), (20, 1, 170), (-10, -1, 0), (0, -1, 20), (-70, 1, 160), (-60, -1, 10), (88, 1, 220) }) SeatAt(V(c.x + u, 0.05f, Bank(u, e) + e * 3.4f), y, Rest.Stand); Sign(V(r.xMax - 1.5f, 1.5f, c.z + 14), 90, "ECHO PARK LAKE", "#2F6B5A", 5, 0.8f, root); foreach (int e in new[] { -1, 1 }) k.Block(Sf("timber", "#7E5B3B"), V(r.xMax - 1.6f, 0, c.z + 14 + e * 2.3f), V(0.18f, 2, 0.18f));
            { var fill = Dress(k, lit, fronts, Rect.MinMaxRect(r.xMin + 1, r.yMin + 1, r.xMax - 1, r.yMax - 1), Fill.Garden, 61, "#2F6B5A", 11, 2.2f, p => { float u = p.x - c.x; return Mathf.Abs(u) < 108 && Mathf.Abs(p.z - c.z - SouthSights.EchoBend(u)) < SouthSights.EchoHalf(u) + 7 || Mathf.Abs(u - 74) < 17 && p.z < c.z || u > 104 && Mathf.Abs(p.z - c.z) < 8; }); while (fill.MoveNext()) yield return null; } LitAfterDark(HillHouses.After(lit), root, "Boathouse after dark"); var done = Done(k, lit, fronts, "Echo Park Lake"); while (done.MoveNext()) yield return null;
        }
    }
}
