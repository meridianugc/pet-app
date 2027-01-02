using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Santa Monica Canyon past its last old homes: Entrada Drive with the canyon school and Rustic Canyon Park, up to Sunset Boulevard, which
    /// winds on from the Palisades past the polo field into Los Angeles. And on the town's edge Adelaide Drive, with the long stairs down.
    public static partial class West
    {
        public static Road Entrada, SunsetOn, Adelaide;
        public const float LongHalf = 1.3f;
        public static readonly Vector3[] LongStairs = { new Vector3(-804, TownY, 294), new Vector3(-807.2f, TownY, 294), new Vector3(-813.8f, 14.4f, 294), new Vector3(-815.6f, 14.4f, 294), new Vector3(-822.6f, 10.5f, 294), new Vector3(-826, 10.45f, 294) };
        /// Level places beside the two roads: name, from, to, how high.
        static readonly (string name, float x0, float z0, float x1, float z1, float y)[] CanyonPlaces = { ("Canyon School", -841.5f, 404, -797, 446, 18), ("Rustic Canyon Park", -888, 496, -798, 588, 26), ("Polo Field", -1158, 590, -1021, 694, 33) };

        /// The rest of a road that was shut, under a name of its own.
        static Road Rest(Road r, string name, int from, params Vector3[] on)
        {
            var n = new Road { Name = name, Half = r.Half, Walk = 1.4f, Lanes = r.Lanes, Main = true }; var line = new List<Vector3>(); Curve(line, on); n.P.AddRange(line); r.P.RemoveRange(from + 1, r.P.Count - from - 1); r.L.RemoveRange(from + 1, r.L.Count - from - 1);
            float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var p in r.P) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z); } r.Box = Rect.MinMaxRect(x0, z0, x1, z1); r.Next = n; n.Prev = r; return n;
        }

        static void PlanSplits()
        {
            // The road up the canyon and Sunset go on under the same line where they used to be shut.
            int a = Canyon.P.FindLastIndex(p => p.z <= 386), b = Sunset.P.FindIndex(p => p.x >= -1121.5f && p.z > 300); var c = Canyon.P[a]; var d = Sunset.P[b];
            canyonOn = () => Close(Rest(Canyon, "Entrada Dr", a, c, new Vector3(-850.6f, 18, 404), new Vector3(-853, 18, 426), new Vector3(-861, 18.6f, 450), new Vector3(-880, 22, 482), new Vector3(-896, 25, 516), new Vector3(-900, 26, 548), new Vector3(-899, 27, 592), new Vector3(-905, 29, 640), new Vector3(-922, 31, 690), new Vector3(-952, 32, 735), new Vector3(-990, 32, 757), new Vector3(-1037, 31, 764)));
            sunsetOn = () => Close(Rest(Sunset, "Sunset Blvd", b, d, new Vector3(-1096, 36, 341), new Vector3(-1066, 36, 352), new Vector3(-1042, 36, 380), new Vector3(-1040, 36, 424), new Vector3(-1060, 35, 474), new Vector3(-1058, 34, 528), new Vector3(-1028, 33, 576), new Vector3(-1008, 33, 630), new Vector3(-1012, 32, 690), new Vector3(-1036, 31, 750), new Vector3(-1036, 30, 806), new Vector3(-1006, 27, 860), new Vector3(-1000, 24, 912), new Vector3(-1026, 21, 962), new Vector3(-1049, 18.4f, 1000), new Vector3(-1050, 18, LaZ0)));
        }
        static System.Func<Road> canyonOn, sunsetOn;

        /// After every other road, so that all of those keep their places.
        static void PlanCanyon()
        {
            Entrada = canyonOn(); SunsetOn = sunsetOn(); SunsetOn.Half = 7.5f; Entrada.Onto = new[] { SunsetOn };
            Even(Entrada, (-850, Entrada.P[0].y, 385), (-850.6f, 18, 404), (-861, 18.4f, 450), (-896, 25.6f, 500), (-899, 26.6f, 592), (-952, 31, 735), (-1037, 31, 764)); Even(SunsetOn, (-1121, BluffY, 340), (-1040, BluffY, 424), (-1028, 33, 576), (-1012, 32.6f, 690), (-1036, 31, 764), (-1050, TownY, 1004), (-1050, TownY, LaZ0));
            var la = Roads.Find(r => r.City && r.Name == "Sunset Blvd" && Mathf.Abs(r.P[0].x + 1050) < 1 && Mathf.Abs(r.P[0].z - LaZ0) < 1); if (la != null) { SunsetOn.Next = la; la.Prev = SunsetOn; }
            foreach (var r in new[] { Entrada, SunsetOn }) { Hill(r, 1e4f, -1e4f, 0, 40); var h = HillRoads[HillRoads.Count - 1]; h.Z0 = 404; h.Z1 = r == SunsetOn ? 1006 : 1e4f; }
            fits.Add(new Fit(new[] { Entrada, SunsetOn }, Rect.MinMaxRect(-1290, 384, -740, 1034), (x, z) => PocketPet.Num.Min(-756 - x, 1024 - z, z - 388, z - 404 + Mathf.Max(0, x + 1110) * 1.5f)));
            // Along the edge of the town's bluff, from Ocean Avenue past the ends of its streets.
            Adelaide = Lay("Adelaide Dr", 4.2f, 1.7f, 2, false, new Vector3(-800, 13.6f, 66), new Vector3(-800, 14.4f, 80), new Vector3(-800, 17, 108), new Vector3(-800, TownY, 130), new Vector3(-800, TownY, 180), new Vector3(-800, TownY, 300), new Vector3(-800, TownY, 375)); Adelaide.Onto = new[] { Ocean }; Adelaide.Verge = true;
            PlanTopanga();
        }

        /// The bank lies under the stairs, not over them.
        static float UnderSteps(float x, float z, float h)
        {
            float lat = Mathf.Abs(z - 294) - LongHalf - 0.25f; if (x > LongStairs[0].x - 1.5f) return h; var p = LongStairs; float y = p[p.Length - 1].y; /* the land's squares are four metres wide: it has to be down before the steps are */ x -= 3.2f; for (int i = 0; i + 1 < p.Length; i++) if (x <= p[i].x && x >= p[i + 1].x) y = Mathf.Lerp(p[i].y, p[i + 1].y, (p[i].x - x) / (p[i].x - p[i + 1].x));
            return lat > 8 ? h : Mathf.Min(h, y - 0.14f + Mathf.Max(0, lat) * 1.3f);
        }
        public static bool AtLongStairs(float x, float z, float pad) => x < -800 && x > -856 && Mathf.Abs(z - 294) < LongHalf + pad;

        static void PlanCanyonEdges(EdgeAdd add, Vector2 can0, Vector2 can1, Vector2 sun0, Vector2 sun1)
        {
            Vector2 V(float x, float z) => new Vector2(x, z); var on = new[] { Entrada, SunsetOn };
            Vector2 From(Road r, int e) { var p = r.At(0, out _); var d = r.Dir(-1.5f) + r.Dir(1.5f); d.y = 0; d.Normalize(); return V(p.x + d.z * e * (r.Half + 4), p.z - d.x * e * (r.Half + 4)); }
            Vector2 a = From(Entrada, 1), b = From(Entrada, -1), c = From(SunsetOn, 1), d = From(SunsetOn, -1); if (a.x < b.x) (a, b) = (b, a); if (c.y > d.y) (c, d) = (d, c);
            // Behind Adelaide Drive's end and the last gardens of the canyon's south side; the north side's and the bluff's; Sunset's other side.
            add(Rim.Fence, null, V(-792, 381), V(-812, 381), V(-812, 372), can0, a); add(Rim.Fence, null, b, can1, V(-898, 366), V(-901, 330), V(-919, 260), V(-942, 215), V(-957, 186), V(-1000, 186), V(-1040, 184), V(-1085, 180), V(-1121, 180), sun0, c); add(Rim.Fence, null, d, sun1);
            Rims(add, on, Shelves.FindAll(s => s.R.xMin > -1180 && s.R.yMax < 1000), q => 1017.5f - q.y);
        }
    }

    public partial class Town
    {
        void PlanWestCanyon()
        {
            foreach (var s in West.Shelves)
            {
                var one = s; var r = s.R; if (s.View) { Put("Overlook " + s.N, r.xMin, r.yMin, r.xMax, r.yMax, 420, s.Y, t => t.OverlookSteps(one)); continue; }
                if (s.Place == "Getty Center") PlanGettyParcels(r);
                if (s.Place == "Canyon School") Put(s.Place, r.xMin, r.yMin, r.xMax, r.yMax, 420, s.Y, t => t.CanyonSchoolSteps(r)); if (s.Place == "Polo Field") Put(s.Place, r.xMin, r.yMin, r.xMax, r.yMax, 560, s.Y, t => t.PoloSteps(r));
                if (s.Place == "Rustic Canyon Park") { float m = r.xMax - 47; Put("Rustic Canyon Park", m, r.yMin, r.xMax, r.yMax, 420, s.Y, t => t.VillageParkSteps(Rect.MinMaxRect(m, r.yMin, r.xMax, r.yMax), "RUSTIC CANYON PARK")); Put("Rustic Canyon pool", r.xMin, r.yMin, m, r.yMax, 420, s.Y, t => t.RusticSteps(Rect.MinMaxRect(r.xMin, r.yMin, m, r.yMax))); }
            }
            Put("Santa Monica Stairs", -857, 290.5f, -802, 297.5f, 320, 0, t => t.LongStairSteps()).Hi = 1e5f;
        }

        /// A wide spot on the crest: gravel, stone parapet, benches, two coin viewers, the board with the road's name.
        IEnumerator OverlookSteps(West.Shelf s)
        {
            var r = s.R; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = WestPick; var c = V(r.center.x, 0, r.center.y); var o = V(s.Out.x, 0, s.Out.y); var a = V(o.z, 0, -o.x); float yaw = Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg; Vector3 P(float along, float deep) => c + a * along + o * deep; var stone = Sf("stone", "#B7A68A"); var wood = Sf("timber", "#7E5B3B"); var steel = Pt("#4F6E7A", 0.6f);
            k.Ground(Sf("gravel", "#D4C4A4"), r, 0.03f); { Vector3 u = P(-11, -2), v = P(11, 15); k.Ground(Sf("slabs", "#CFC6B4"), Rect.MinMaxRect(Mathf.Min(u.x, v.x), Mathf.Min(u.z, v.z), Mathf.Max(u.x, v.x), Mathf.Max(u.z, v.z)), 0.05f); }
            // Where cars stop: logs to roll up to.
            for (int i = 0; i < 5; i++) { var q = P(-9 + i * 4.5f, -4.2f); k.Tube(wood, q - a * 1.2f + V(0, 0.16f, 0), q + a * 1.2f + V(0, 0.16f, 0), 0.16f, 9); }
            foreach (int e in new[] { -1, 1 })
            {
                var q = P(e * 4, 14.6f); k.Cyl(Sf("concrete", "#B9B3A6"), q, 0.32f, 0.16f, 14); k.Cyl(steel, q, 0.07f, 1.25f, 12); foreach (int f in new[] { -1, 1 }) k.Tube(steel, q + a * f * 0.12f + o * 0.3f + V(0, 1.45f, 0), q + a * f * 0.12f - o * 0.26f + V(0, 1.42f, 0), 0.1f, 12); k.Box(steel, q + V(0, 1.42f, 0), V(0.42f, 0.2f, 0.3f), yaw); SolidRound(V2(q.x, q.z), 0.3f, 0.3f);
            }
            { var q = P(0, 1); foreach (int e in new[] { -1, 1 }) { k.Block(stone, q + a * e * 2.5f, V(0.6f, 2.2f, 0.6f), yaw); } k.Box(wood, q + V(0, 1.55f, 0), V(4.6f, 1.1f, 0.14f), yaw, 0.5f, true, true); foreach (int f in new[] { 0, 180 }) { var n = Quaternion.Euler(0, yaw + f, 0) * Vector3.forward; Sign(q + n * 0.08f + V(0, 1.72f, 0), yaw + f, "MULHOLLAND DRIVE", "#4A3524", 4.3f, 0.55f, root); Sign(q + n * 0.08f + V(0, 1.24f, 0), yaw + f, "SCENIC OVERLOOK", "#4A3524", 3.4f, 0.32f, root); } Vector3 u = q - a * 2.8f, v = q + a * 2.8f; Solids.Add(Rect.MinMaxRect(Mathf.Min(u.x, v.x) - 0.28f, Mathf.Min(u.z, v.z) - 0.28f, Mathf.Max(u.x, v.x) + 0.28f, Mathf.Max(u.z, v.z) + 0.28f)); }
            foreach (int e in new[] { -1, 1 }) { var q = P(e * 9.6f, 3); StreetTree(q, s.N * 3 + e); GlobeLamp(k, P(e * 6.4f, 1), 3.9f); var b = P(e * 8, 12.4f); SeatAt(b, yaw, Rest.Chair); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); foreach (int e in new[] { -1, 1 }) { var q = P(e * 8, 12.4f); Bench(p, q.x, q.z, yaw); var g = P(e * 10.6f, 8); Agave(p, g.x, g.z, 0.9f, s.N + e); g = P(e * 10.6f, 10); Shrub(p, g.x, g.z, 0.5f, "6F8F4A", "#F0B03C", s.N); g = P(e * 10.8f, 14); Shrub(p, g.x, g.z, 0.45f, "7E9A56", "#8E6CC8", s.N + 3); } var bin = P(1.6f, 12.6f); Bin(d, bin); });
            var done = Done(k, lit, fronts, "Overlook"); while (done.MoveNext()) yield return null;
        }

        /// The stairs joggers run: wooden flights down the bank from Adelaide Drive, and the path between two gardens to the canyon road.
        IEnumerator LongStairSteps()
        {
            var k = new Kit { Chart = true }; var p = West.LongStairs; var fly = FlightSteps(k, p, West.LongHalf, 1); while (fly.MoveNext()) yield return null; var slabs = Sf("slabs", "#CFC6B4"); var steel = Pt("#4A5257", 0.5f); float G(float x) => West.Ground(x, 294) + 0.05f;
            for (float x = p[p.Length - 1].x + 0.4f; x > -853.4f; x -= 1.5f) { float b = Mathf.Max(x - 1.5f, -853.6f); k.Quad(slabs, V(b, G(b), 292.9f), V(b, G(b), 295.1f), V(x, G(x), 295.1f), V(x, G(x), 292.9f), V2(b, 0), V2(b, 1), V2(x, 1), V2(x, 0)); }
            // Two posts at the top, so that nobody drives down them.
            foreach (int e in new[] { -1, 1 }) { k.Cyl(steel, V(-805.9f, West.TownY, 294 + e * 0.75f), 0.08f, 0.95f, 10); SolidRound(V2(-805.9f, 294 + e * 0.75f), 0.1f, 0.1f); foreach (float y in new[] { 0f, 2.2f }) { } }
            foreach (int e in new[] { -1, 1 }) k.Box(Pt("#F1EDE2", 0.3f), V(-806.6f, West.TownY + 1.4f, 294 + e * 1.34f), V(0.14f, 2.9f, 0.14f)); k.Box(Sf("timber", "#6E5A45"), V(-806.6f, West.TownY + 2.66f, 294), V(0.1f, 0.5f, 2.9f), 0, 0.5f, true, true); Sign(V(-806.53f, West.TownY + 2.66f, 294), 90, "SANTA MONICA STAIRS", "#1F5FA8", 2.7f, 0.42f, root); Sign(V(-806.67f, West.TownY + 2.66f, 294), 270, "ADELAIDE DRIVE", "#1F5FA8", 2.7f, 0.42f, root);
            foreach (float x in new[] { -829f, -846 }) GlobeLamp(k, V(x, G(x) - 0.05f, 296), 3.4f); var steps = k.BuildSteps(root, "Long stairs", true, true); while (steps.MoveNext()) yield return null;
        }

        /// A wall with its doors and tall windows, for the little halls of the canyon.
        void Hall(Kit k, Kit lit, Vector3 at, float w, float h, float deep, Material wall, Material roof, int windows)
        {
            var white = Pt("#F4F1E8", 0.4f); var glass = Pt("#33505F", 0.9f); k.Block(wall, at, V(w, h, deep)); k.Gable(roof, wall, at + V(0, h, 0), w + 0.3f, deep + 0.2f, deep * 0.32f, 0, 0.5f); Solids.Add(new Rect(at.x - w / 2, at.z - deep / 2, w, deep));
            for (int i = 0; i < windows; i++) { float x = at.x - w / 2 + (i + 0.5f) * w / windows; foreach (int e in new[] { -1, 1 }) { float z = at.z + e * (deep / 2 + 0.03f); k.Box(white, V(x, at.y + 1.75f, z), V(1.5f, 1.9f, 0.08f)); k.Box(glass, V(x, at.y + 1.75f, z + e * 0.03f), V(1.26f, 1.66f, 0.06f)); k.Box(white, V(x, at.y + 1.75f, z + e * 0.07f), V(0.06f, 1.66f, 0.03f)); k.Box(white, V(x, at.y + 1.85f, z + e * 0.07f), V(1.26f, 0.06f, 0.03f)); lit.Box(Shapes.Glow(Shapes.Hex("#FFDFA6")), V(x, at.y + 1.75f, z + e * 0.062f), V(1.24f, 1.64f, 0.01f)); } }
        }

        /// The canyon's school: the old one-room schoolhouse with its bell, the classrooms, a playground, the flag.
        IEnumerator CanyonSchoolSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = WestPick; var wood = Sf("boards", "#B4452F"); var tile = Sf("shingle", "#6B5A4A") ?? Sf("rooftile", "#7A5040"); var cream = Sf("stucco", "#F0E4CC"); var white = Pt("#F4F1E8", 0.4f); k.Ground(Sf("grass", "#739F48"), r, 0.02f); k.Ground(Sf("slabs", "#D6CDBB"), Rect.MinMaxRect(r.xMin, r.center.y - 2, r.xMax - 3, r.center.y + 2), 0.045f); k.Ground(Sf("asphalt", "#5C5F60") ?? Sf("concrete", "#6E7072"), Rect.MinMaxRect(r.xMin + 15, r.yMin + 2, r.xMax - 2, r.yMin + 17), 0.04f);
            // The red schoolhouse of 1894 with its bell tower over the door.
            var s = V(r.xMin + 9.5f, 0, r.yMax - 8.5f); Hall(k, lit, s, 11, 3.9f, 8.4f, wood, tile, 3); { var t = s + V(-5.5f, 0, 0); k.Block(wood, t, V(2.3f, 6.1f, 2.3f)); k.Block(white, t + V(0, 6.1f, 0), V(2.6f, 0.16f, 2.6f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Block(white, t + V(a * 1, 6.2f, b * 1), V(0.18f, 1.5f, 0.18f)); k.Dome(Pt("#B8893A", 0.85f), t + V(0, 6.7f, 0), 0.42f, 0.55f, 14, 5); k.Cyl(tile, t + V(0, 7.7f, 0), 1.9f, 1.5f, 4, true, 0.5f, 0.05f); k.Box(Pt("#3E5B46", 0.4f), t + V(-1.17f, 1.15f, 0), V(0.06f, 2.3f, 1.2f)); k.Box(white, t + V(-1.16f, 2.4f, 0), V(0.08f, 0.14f, 1.5f)); k.Block(Sf("concrete", "#CFC8BA"), t + V(-1.7f, 0, 0), V(1, 0.18f, 1.8f)); Solids.Add(new Rect(t.x - 1.15f, t.z - 1.15f, 2.3f, 2.3f)); Sign(t + V(-1.18f, 3.2f, 0), 270, "1894", "#3A2418", 1.3f, 0.5f, root); }
            yield return null; Hall(k, lit, V(r.xMax - 12, 0, r.yMax - 7), 20, 3.6f, 9, cream, Sf("rooftile", "#B8633F"), 7); Sign(V(r.xMax - 12, 3.15f, r.yMax - 11.56f), 180, "CANYON SCHOOL", "#2B4F3A", 5, 0.6f, root); yield return null;
            Playground(k, V(r.xMax - 14, 0, r.yMin + 29 - 11)); yield return null; HoopCourt(k, fronts, V(r.xMin + 22, 0, r.yMin + 9.5f)); yield return null;
            { var f = V(r.xMin + 5, 0, r.center.y - 4.4f); k.Cyl(Pt("#D8DCDE", 0.7f), f, 0.07f, 8.6f, 10, true, 0.5f, 0.04f); k.Dome(Pt("#C9A24E", 0.8f), f + V(0, 8.6f, 0), 0.1f, 0.12f, 8, 4); SolidRound(V2(f.x, f.z), 0.12f, 0.12f); for (int i = 0; i < 7; i++) k.Box(Pt(i % 2 == 0 ? "#B22234" : "#F7F5EF", 0.2f), f + V(1.05f, 8.35f - i * 0.17f, 0), V(1.95f, 0.17f, 0.03f), 0, 0.5f, true, true); k.Box(Pt("#2B3A67", 0.2f), f + V(0.5f, 8.1f, 0), V(0.84f, 0.68f, 0.045f), 0, 0.5f, true, true); }
            foreach (var (x, z) in new[] { (r.xMin + 3, r.yMin + 4f), (r.xMin + 3, r.yMax - 17), (r.center.x - 2, r.center.y + 4.6f), (r.xMax - 3, r.center.y + 3) }) StreetTree(V(x, 0, z), (int)(x * 3 + z)); foreach (float x in new[] { r.xMin + 12, r.xMin + 28 }) GlobeLamp(k, V(x, 0, r.center.y + 2.8f), 3.9f);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 4; i++) Bench(p, r.xMin + 9 + i * 7, r.center.y - 3, 0); for (int i = 0; i < 9; i++) Shrub(p, r.xMax - 21 + i * 2.2f, r.yMax - 12.4f, 0.36f, i % 2 == 0 ? "5B8B45" : "6F8F4A", i % 3 == 0 ? "#E07FA0" : i % 3 == 1 ? "#F0B03C" : null, i); for (int i = 0; i < 5; i++) Shrub(p, r.xMin + 6 + i * 2, r.yMax - 13.4f, 0.34f, "4C7D3A", "#D9472F", i + 20); Bin(d, V(r.xMin + 14, 0, r.center.y - 3)); });
            for (int i = 0; i < 4; i++) SeatAt(V(r.xMin + 16 + i * 2.2f, 0, r.center.y + 0.6f - i % 2 * 1.4f), 40 + i * 90, Rest.Stand); var done = Done(k, lit, fronts, "Canyon School"); while (done.MoveNext()) yield return null;
        }

        /// The clubhouse of Rustic Canyon among its eucalyptus trees, the pool, a tennis court.
        IEnumerator RusticSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = WestPick; var white = Pt("#F4F1E8", 0.4f); var steel = Pt("#9AA3A8", 0.6f); float cx = r.center.x; k.Ground(Sf("grass", "#7E9C4C"), r, 0.02f); k.Ground(Sf("slabs", "#D6CDBB"), Rect.MinMaxRect(r.xMin, r.yMin + 41, r.xMax, r.yMin + 44), 0.04f);
            Hall(k, lit, V(cx + 4, 0, r.yMin + 35), 22, 3.8f, 10, Sf("boards", "#7A5B40"), Sf("shingle", "#5E5046") ?? Sf("rooftile", "#7A5040"), 7); k.Block(Sf("stone", "#A8977C"), V(cx + 11, 0, r.yMin + 36), V(1.8f, 8.4f, 1.8f)); Sign(V(cx + 4, 3.35f, r.yMin + 40.06f), 0, "RUSTIC CANYON CLUBHOUSE", "#3A2418", 6.4f, 0.55f, root); yield return null;
            {   // The pool: a white edge round blue water, lanes, a ladder, chairs.
                float x0 = cx - 11, x1 = cx + 11, z0 = r.yMin + 9, z1 = r.yMin + 21; k.Ground(Sf("slabs", "#E6DFD0"), Rect.MinMaxRect(x0 - 5, z0 - 5, x1 + 5, z1 + 5), 0.04f); k.Ground(Pt("#3FA7C8", 0.95f), Rect.MinMaxRect(x0, z0, x1, z1), 0.06f); foreach (float z in new[] { z0, z1 }) k.Block(white, V(cx, 0, z), V(x1 - x0 + 0.5f, 0.2f, 0.4f)); foreach (float x in new[] { x0, x1 }) k.Block(white, V(x, 0, (z0 + z1) / 2), V(0.4f, 0.2f, z1 - z0)); for (int i = 1; i < 4; i++) for (float x = x0 + 0.6f; x < x1; x += 0.9f) k.Box(Pt(i % 2 == 0 ? "#F7F5EF" : "#D9472F", 0.5f), V(x, 0.1f, z0 + i * 3), V(0.5f, 0.1f, 0.12f)); Solids.Add(Rect.MinMaxRect(x0 - 0.2f, z0 - 0.2f, x1 + 0.2f, z1 + 0.2f));
                // A steel rail all round the water: that's what stops you.
                var bar = Pt("#C9CED2", 0.7f); var ring = new[] { V(x0, 0, z0), V(x1, 0, z0), V(x1, 0, z1), V(x0, 0, z1) }; for (int i = 0; i < 4; i++) { Vector3 a = ring[i], b = ring[(i + 1) % 4]; int n = Mathf.RoundToInt((b - a).magnitude / 1.6f); foreach (float y in new[] { 0.55f, 1.05f }) k.Tube(bar, a + V(0, y, 0), b + V(0, y, 0), 0.035f, 6, false); for (int j = 0; j < n; j++) k.Tube(bar, Vector3.Lerp(a, b, j / (float)n), Vector3.Lerp(a, b, j / (float)n) + V(0, 1.07f, 0), 0.035f, 6); }
                foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(x0 + 1 + e * 0.25f, 0.1f, z1 - 0.1f), V(x0 + 1 + e * 0.25f, 1, z1 + 0.2f), 0.03f, 7); for (int i = 0; i < 5; i++) { var c = V(x0 + 2 + i * 4.4f, 0, z1 + 2.8f); k.Box(white, c + V(0, 0.34f, 0), V(0.7f, 0.08f, 1.5f)); k.Box(white, c + V(0, 0.6f, 0.82f), V(0.7f, 0.08f, 0.7f), Quaternion.Euler(-50, 0, 0), Vector2.one, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl(steel, c + V(a * 0.3f, 0, b * 0.6f), 0.025f, 0.34f, 6); }
            }
            yield return null;
            {   // One court, green and blue, inside its tall fence.
                float cz = r.yMin + 67; var line = Pt("#F4F4F0", 0.2f); var mesh = Pt("#22402F", 0.3f); k.Ground(Sf("concrete", "#3F7A58"), Rect.MinMaxRect(cx - 9.3f, cz - 18, cx + 9.3f, cz + 18), 0.035f); k.Ground(Sf("concrete", "#2F6A96"), Rect.MinMaxRect(cx - 5.5f, cz - 11.9f, cx + 5.5f, cz + 11.9f), 0.04f);
                foreach (float o in new[] { -5.48f, -4.11f, 4.11f, 5.48f }) k.Ground(line, Rect.MinMaxRect(cx + o - 0.04f, cz - 11.9f, cx + o + 0.04f, cz + 11.9f), 0.046f); foreach (float o in new[] { -11.88f, -6.4f, 6.4f, 11.88f }) { float w = Mathf.Abs(o) > 8 ? 5.5f : 4.11f; k.Ground(line, Rect.MinMaxRect(cx - w, cz + o - 0.04f, cx + w, cz + o + 0.04f), 0.047f); } k.Ground(line, Rect.MinMaxRect(cx - 0.04f, cz - 6.4f, cx + 0.04f, cz + 6.4f), 0.047f);
                foreach (int e in new[] { -1, 1 }) k.Cyl(mesh, V(cx + e * 6.4f, 0, cz), 0.05f, 1.1f, 8); for (int i = 0; i <= 5; i++) k.Tube(i == 5 ? line : mesh, V(cx - 6.4f, 0.12f + i * 0.17f, cz), V(cx + 6.4f, 0.12f + i * 0.17f, cz), i == 5 ? 0.03f : 0.008f, 4, false); for (float x = -6.2f; x < 6.3f; x += 0.4f) k.Tube(mesh, V(cx + x, 0.05f, cz), V(cx + x, 0.98f, cz), 0.006f, 3, false); Solids.Add(new Rect(cx - 6.4f, cz - 0.1f, 12.8f, 0.2f)); yield return null;
                void Fence(float ax, float az, float bx, float bz) { float len = Mathf.Abs(bx - ax) + Mathf.Abs(bz - az); int n = Mathf.Max(1, Mathf.RoundToInt(len / 3)); for (int i = 0; i <= n; i++) k.Cyl(mesh, V(Mathf.Lerp(ax, bx, i / (float)n), 0, Mathf.Lerp(az, bz, i / (float)n)), 0.045f, 3.1f, 7); for (int i = 0; i <= 10; i++) k.Tube(mesh, V(ax, 0.08f + i * 0.3f, az), V(bx, 0.08f + i * 0.3f, bz), i % 10 == 0 ? 0.035f : 0.012f, 4, false); int m = Mathf.RoundToInt(len / 0.5f); for (int i = 0; i <= m; i++) { float t = i / (float)m; k.Tube(mesh, V(Mathf.Lerp(ax, bx, t), 0.08f, Mathf.Lerp(az, bz, t)), V(Mathf.Lerp(ax, bx, t), 3.08f, Mathf.Lerp(az, bz, t)), 0.01f, 3, false); } Solids.Add(Rect.MinMaxRect(Mathf.Min(ax, bx) - 0.08f, Mathf.Min(az, bz) - 0.08f, Mathf.Max(ax, bx) + 0.08f, Mathf.Max(az, bz) + 0.08f)); }
                Fence(cx - 9.3f, cz - 18, cx - 2, cz - 18); Fence(cx + 2, cz - 18, cx + 9.3f, cz - 18); Fence(cx - 9.3f, cz + 18, cx + 9.3f, cz + 18); Fence(cx - 9.3f, cz - 18, cx - 9.3f, cz + 18); Fence(cx + 9.3f, cz - 18, cx + 9.3f, cz + 18);
            }
            yield return null; for (int i = 0; i < 12; i++) { float e = i % 2 == 0 ? r.xMin + 3.5f : r.xMax - 3, z = r.yMin + 30 + i / 2 * 11.3f; if (Mathf.Abs(z - r.yMin - 42.5f) < 3) continue; Gum(k, V(e, 0, z), 15 + i * 7 % 6, i); if (i % 3 == 2) yield return null; } foreach (float x in new[] { r.xMin + 8, r.xMax - 8 }) GlobeLamp(k, V(x, 0, r.yMin + 45), 3.9f);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); foreach (float x in new[] { -14f, -7, 12, 17 }) Bench(p, cx + x, r.yMin + 45.4f, 0); for (int i = 0; i < 8; i++) Shrub(p, cx - 6 + i * 2.6f, r.yMin + 29.2f, 0.38f, "5B8B45", i % 2 == 0 ? "#F4F1E8" : "#8E6CC8", i); Bin(d, V(cx - 10, 0, r.yMin + 45.4f)); }); var done = Done(k, lit, fronts, "Rustic Canyon"); while (done.MoveNext()) yield return null;
        }

        /// A tall blue gum: a pale trunk peeling in strips, its crown high up in separate clouds.
        static void Gum(Kit k, Vector3 at, float high, int seed)
        {
            var rng = new System.Random(seed * 31 + 7); float R() => (float)rng.NextDouble(); var bark = Surf.Get("bark", "#CFC2AC", 1) ?? Pt("#CFC2AC", 0.1f); var leaf = LeafMat(seed % 2 == 0 ? "6E8A62" : "7B9468"); var lean = V(R() - 0.5f, 0, R() - 0.5f) * high * 0.12f; Vector3 T(float t) => at + lean * t * t + V(0, high * t - 0.3f, 0); for (int i = 0; i < 5; i++) k.Tube(bark, T(i * 0.17f), T((i + 1) * 0.17f), 0.42f - i * 0.065f, 10, false, 0.42f - (i + 1) * 0.065f);
            for (int i = 0; i < 7; i++) { float t = 0.52f + i * 0.07f, a = i * 2.4f + R(); var from = T(Mathf.Min(t, 0.85f)); var tip = from + V(Mathf.Cos(a), 0.9f + R() * 0.5f, Mathf.Sin(a)) * (1.5f + R() * 1.3f); k.Tube(bark, from, tip, 0.1f, 6, false, 0.04f); float s = 1.3f + R() * 0.9f; k.Dome(leaf, tip - V(0, s * 0.35f, 0), s, s * 0.95f, 9, 4); k.Dome(leaf, tip + V(s * 0.6f, s * 0.1f, -s * 0.3f), s * 0.7f, s * 0.7f, 8, 3); }
        }

        /// Will Rogers' old ranch: the polo field with its white boards and goals, the ranch house, horses at the rail.
        IEnumerator PoloSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = WestPick; var white = Pt("#F4F1E8", 0.4f); var wood = Sf("timber", "#8A6B4A"); k.Ground(Sf("grass", "#7E9C4C"), r, 0.02f); var f = Rect.MinMaxRect(r.xMin + 6, r.yMin + 5, r.xMax - 24, r.yMax - 32);
            for (int i = 0; i < 11; i++) k.Ground(Sf("grass", i % 2 == 0 ? "#6DA043" : "#79AC4C"), Rect.MinMaxRect(Mathf.Lerp(f.xMin, f.xMax, i / 11f), f.yMin, Mathf.Lerp(f.xMin, f.xMax, (i + 1) / 11f), f.yMax), 0.035f); foreach (float z in new[] { f.yMin, f.yMax }) k.Block(white, V(f.center.x, 0, z), V(f.width, 0.28f, 0.06f)); foreach (float t in new[] { 0.25f, 0.5f, 0.75f }) k.Ground(white, Rect.MinMaxRect(Mathf.Lerp(f.xMin, f.xMax, t) - 0.07f, f.yMin, Mathf.Lerp(f.xMin, f.xMax, t) + 0.07f, f.yMax), 0.042f);
            foreach (float x in new[] { f.xMin + 1, f.xMax - 1 }) foreach (int e in new[] { -1, 1 }) { var q = V(x, 0, f.center.y + e * 3.66f); k.Cyl(white, q, 0.13f, 4.6f, 12); k.Cyl(Pt("#C8202F", 0.4f), q + V(0, 1.2f, 0), 0.135f, 0.6f, 12, false); k.Dome(white, q + V(0, 4.6f, 0), 0.13f, 0.12f, 10, 3); SolidRound(V2(q.x, q.z), 0.15f, 0.15f); } yield return null;
            // The long low house with its porch, over the field.
            var h = V(r.center.x - 8, 0, r.yMax - 12); Hall(k, lit, h, 30, 3.3f, 9, Sf("boards", "#5E4B3A"), Sf("shingle", "#6B5A4A") ?? Sf("rooftile", "#7A5040"), 9); k.Ground(Sf("boards", "#9A7A54"), Rect.MinMaxRect(h.x - 15, h.z - 8, h.x + 15, h.z - 4.5f), 0.1f); for (int i = 0; i < 8; i++) { var q = V(h.x - 14.6f + i * 4.17f, 0, h.z - 7.8f); k.Tube(wood, q, q + V(0, 2.9f, 0), 0.1f, 8); SolidRound(V2(q.x, q.z), 0.1f, 0.1f); } Sheet(k, Sf("shingle", "#6B5A4A") ?? Sf("rooftile", "#7A5040"), V(h.x - 15.5f, 2.8f, h.z - 8.5f), V(h.x - 15.5f, 3.5f, h.z - 4.4f), V(h.x + 15.5f, 3.5f, h.z - 4.4f), V(h.x + 15.5f, 2.8f, h.z - 8.5f)); k.Block(Sf("stone", "#A8977C"), h + V(9, 0, 4.9f), V(2, 7.4f, 1.5f)); yield return null;
            // The corral beside it, with horses.
            { var c = Rect.MinMaxRect(r.xMax - 42, r.yMax - 24, r.xMax - 20, r.yMax - 4); k.Ground(Sf("sand", "#C9AE84"), c, 0.04f); void Rail(Vector3 a, Vector3 b) { int n = Mathf.CeilToInt((b - a).magnitude / 2.4f); for (int i = 0; i <= n; i++) k.Cyl(white, Vector3.Lerp(a, b, i / (float)n), 0.07f, 1.35f, 8); foreach (float y in new[] { 0.5f, 0.9f, 1.28f }) k.Tube(white, a + V(0, y, 0), b + V(0, y, 0), 0.045f, 6, false); Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.1f, Mathf.Min(a.z, b.z) - 0.1f, Mathf.Max(a.x, b.x) + 0.1f, Mathf.Max(a.z, b.z) + 0.1f)); }
              Rail(V(c.xMin, 0, c.yMin), V(c.xMax, 0, c.yMin)); Rail(V(c.xMax, 0, c.yMin), V(c.xMax, 0, c.yMax)); Rail(V(c.xMax, 0, c.yMax), V(c.xMin, 0, c.yMax)); Rail(V(c.xMin, 0, c.yMax), V(c.xMin, 0, c.yMin)); string[] coat = { "#7A4A2A", "#3B2A20", "#B98A5A", "#D9CDBA" }; for (int i = 0; i < 4; i++) { Horse(k, V(c.xMin + 4 + i * 4.6f, 0, c.yMin + 6 + i % 2 * 7), 30 + i * 80, coat[i], i % 2 == 0, i * 3 + 2); yield return null; } }
            // The gate on Sunset, a gravel drive, trees.
            { float z = r.yMax - 28, x = r.xMax - 1.6f; k.Ground(Sf("gravel", "#D4C4A4"), Rect.MinMaxRect(h.x - 4, z - 2.4f, r.xMax, z + 2.4f), 0.045f); foreach (int e in new[] { -1, 1 }) { k.Tube(wood, V(x, 0, z + e * 3.2f), V(x, 4.4f, z + e * 3.2f), 0.2f, 10); SolidRound(V2(x, z + e * 3.2f), 0.22f, 0.22f); } k.Box(wood, V(x, 4.1f, z), V(0.16f, 0.9f, 7), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign(V(x + e * 0.09f, 4.1f, z), e > 0 ? 90 : 270, "WILL ROGERS RANCH", "#4A3524", 6, 0.7f, root); }
            for (int i = 0; i < 9; i++) { var q = V(r.xMax - 12, 0, r.yMin + 7 + i * 7.4f); if (q.z < r.yMax - 32) { if (i % 2 == 0) Gum(k, q, 16 + i % 4, i + 20); else StreetTree(q + V(4, 0, 0), i * 5); } if (i % 3 == 2) yield return null; } foreach (float x in new[] { h.x - 20, h.x + 21 }) StreetTree(V(x, 0, h.z - 2), (int)x);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 5; i++) Bench(p, f.xMin + 14 + i * 20, f.yMax + 1.6f, 180); for (int i = 0; i < 12; i++) Shrub(p, h.x - 14 + i * 2.5f, h.z - 8.9f, 0.34f, "6F8F4A", i % 2 == 0 ? "#E07FA0" : "#F0B03C", i); }); var done = Done(k, lit, fronts, "Polo field"); while (done.MoveNext()) yield return null;
        }
    }
}
