using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where the finished mile ends, and where its homes stand. Every limit here is one list of lines, and the piece that draws a
    /// line's wall, fence, gate or rocks is also what makes it solid, so there can't be one you don't see.
    public static partial class West
    {
        public enum Rim { Wall, Fence, Rocks, Works, Gate, Low }
        public class Edge { public Rim Kind; public Vector2[] P; public string Sign; }
        public static readonly List<Edge> Edges = new List<Edge>();

        /// A home by the road: the middle of its front, which way that looks (in the shore's frame), metres to the sidewalk.
        public struct Home
        {
            public Vector3 At; public float Turn, Gap; public int N, End; public bool Canyon, Village, City, Hill;     // End: the side (-1 or 1) nobody lives on
            /// Metres from the front to the sidewalk at x along the front: the streets run at a slant to their houses.
            public float GapAt(float x) { var q = At + Quaternion.Euler(0, Turn, 0) * new Vector3(x, 0, 0); return Village || Hill ? Gap : Canyon ? Mathf.Abs(AtZ(Canyon0, q.z).x - At.x) - 7.1f : Mathf.Abs(TopRoad(q.x) - At.z) - 7.2f * Mathf.Sqrt(1 + Mathf.Pow((TopRoad(q.x + 2) - TopRoad(q.x - 2)) / 4, 2)); }
        }
        static Road Canyon0 => Canyon;
        public static readonly List<Home> Homes = new List<Home>();
        public static readonly List<(Rect r, float y)> Pads = new List<(Rect, float)>();

        static float ZAt(Road r, float x) { for (int i = 0; i + 1 < r.P.Count; i++) { var a = r.P[i]; var b = r.P[i + 1]; if (a.x >= x && x >= b.x) return Mathf.Lerp(a.z, b.z, (a.x - x) / Mathf.Max(a.x - b.x, 1e-4f)); } return r.P[r.P.Count - 1].z; }
        static Vector3 AtZ(Road r, float z) { for (int i = 0; i + 1 < r.P.Count; i++) { var a = r.P[i]; var b = r.P[i + 1]; if (a.z <= z && z <= b.z) return Vector3.Lerp(a, b, (z - a.z) / Mathf.Max(b.z - a.z, 1e-4f)); } return r.P[r.P.Count - 1]; }
        /// The middle of Chautauqua and Via De Las Olas at x, on top of the bluff.
        public static float TopRoad(float x) => ZAt(x > -1100 ? Chautauqua : Bluffs, x);

        static void PlanHomes()
        {
            // Two rows on the bluff. The road bends, so each house keeps its distance from the nearest bit of it.
            for (int i = -3; i < 18; i++)
                foreach (bool sea in new[] { true, false })
                {
                    if (i == -3 && !sea || !sea && (i == 3 || i == 8 || i == 13)) continue;      // the corner stays open, and the streets into the village
                    float x = -1170 - i * 22 - (sea ? 0 : 4), lo = 1e9f, hi = -1e9f; for (float q = -10; q <= 10; q += 2) { float z = TopRoad(x + q); lo = Mathf.Min(lo, z); hi = Mathf.Max(hi, z); }
                    float gap = 4 + (i * 7 + 21) % 3 * 0.4f, at = sea ? lo - 7 - gap : hi + 7 + gap; Homes.Add(new Home { At = new Vector3(x, BluffY, at), Turn = sea ? 0 : 180, Gap = Mathf.Abs(TopRoad(x) - at) - 7, N = (i + 3) + (sea ? 0 : 4), End = i == (sea ? -3 : -2) ? sea ? 1 : -1 : i == 17 ? sea ? -1 : 1 : 0 });
                }
            // Up West Channel Road, each on level ground cut into the canyon's side.
            for (int i = 0; i < 7; i++)
                foreach (int e in new[] { 1, -1 })
                {
                    float z = (e > 0 ? 150 : 158) + i * 32; var m = AtZ(Canyon, z); var at = new Vector3(m.x + e * 12.5f, m.y, z); Homes.Add(new Home { At = at, Turn = e > 0 ? -90 : 90, Gap = 5.5f, N = i * 2 + (e > 0 ? 3 : 8), Canyon = true });
                    Pads.Add((Rect.MinMaxRect(e > 0 ? at.x - 2.5f : at.x - 28, z - 11, e > 0 ? at.x + 28 : at.x + 2.5f, z + 11), m.y));
                }
            foreach (var m in Mouth) Pads.Add((m.Pad, m.Y));      // the shops at the canyon's mouth
            PlanVillageHomes(); PlanDumeHomes(); PlanLaHomes(); PlanHillHomes(); PlanMarinaHomes(); PlanHighwayHomes(); PlanSouthHomes(); PlanEdges();
        }

        static void PlanEdges()
        {
            Vector2 V(float x, float z) => new Vector2(x, z); Vector2 S(float x, float d) => new Vector2(x, C(x) + d);
            void Add(Rim kind, string sign, params Vector2[] p) => Edges.Add(new Edge { Kind = kind, Sign = sign, P = p });
            Vector2[] Arc(float r, float a0, float a1, Vector2[] before, Vector2 after) { var l = new List<Vector2>(before); for (int i = 0; i <= 10; i++) { float a = Mathf.Lerp(a0, a1, i / 10f) * Mathf.Deg2Rad; l.Add(V(ArcX + r * Mathf.Cos(a), ArcR + r * Mathf.Sin(a))); } l.Add(after); return l.ToArray(); }
            // A gate across a road stands on its level edges, never up on the banks.
            Vector2 Post(Road r, float side) { var p = r.At(r.Stop, out var d); d.y = 0; d.Normalize(); p += new Vector3(d.z, 0, -d.x) * side * (r.Half + r.Walk + 1.6f); return V(p.x, p.z); }
            Vector2 can0 = Post(Canyon, 1), can1 = Post(Canyon, -1), sun0 = Post(Sunset, 1), sun1 = Post(Sunset, -1); if (can0.x < can1.x) (can0, can1) = (can1, can0); if (sun0.y > sun1.y) (sun0, sun1) = (sun1, sun0);
            // South: a fence along the foot of the banks right up to the tunnel's mouth, on both sides of the highway.
            Add(Rim.Fence, null, Arc(112, -45.6f, 0, new[] { V(478, 15.5f), V(199, 15) }, V(232, 103.9f))); Add(Rim.Fence, null, Arc(78, -90, 0, new[] { V(106, 17) }, V(198, 103.9f)));
            // The town: garden walls, and hoardings where its streets are still being built.
            const float End = InlandEnd + 1;
            Add(Rim.Wall, null, V(106, 17), V(106, 50)); Add(Rim.Wall, null, V(106, 50), V(112, 50.4f)); Add(Rim.Wall, null, V(140, 50.4f), V(164, 50.4f)); Add(Rim.Wall, null, V(106, 78), V(112.2f, 78.8f)); PlanVeniceEdges(Add); PlanMarinaEdges(Add); PlanSouthEdges(Add); PlanEastEdges(Add);
            PlanLaEdges(Add); PlanDesertEdges(Add); PlanValleyEdges(Add); PlanTexasEdges(Add); PlanMountainEdges(Add); Add(Rim.Wall, null, V(-792, 359), V(-792, 304)); Add(Rim.Wall, null, V(-792, 280), V(-792, 225));
            // The canyon and the Palisades: ranch fence behind the last gardens. From its last home on the road runs on between the hills (WestCanyon.cs).
            PlanCanyonEdges(Add, can0, can1, sun0, sun1);
            Add(Rim.Fence, null, sun1, V(-1121, 385), V(-1580, 385), V(-1625, 368), V(-1668, 310), S(-1704, 300), S(-1732, 200), S(-1770, 185), S(-1836, 150)); PlanMalibuEdges(Add, Post);
        }
    }

    public partial class Town
    {
        /// Lists the edges, the homes along the hill roads and what grows and stands beside them.
        void PlanWestEdge()
        {
            int n = 0;
            foreach (var e in West.Edges)
            {
                // Fences in the highway's cut stop at 9 metres: Ocean Avenue's bridge runs over them.
                var run = new List<Vector2> { e.P[0] }; float long0 = 0; void Cut() { if (run.Count < 2) return; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var q in run) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); z0 = Mathf.Min(z0, q.y); z1 = Mathf.Max(z1, q.y); } var line = run.ToArray(); var edge = e; var p = Put("Edge " + n++, x0 - 1, z0 - 1, x1 + 1, z1 + 1, 380, 0, t => t.WestEdgeSteps(edge, line)); p.Hi = z1 < 110 && z0 > 10 && x0 > 105 && x1 < 260 && e.Kind == West.Rim.Fence && West.CutSide((x0 + x1) / 2, (z0 + z1) / 2) < 34 ? 9 : 1e5f; p.First = 60; run = new List<Vector2> { line[line.Length - 1] }; long0 = 0; }
                for (int i = 0; i + 1 < e.P.Length; i++)
                {
                    float len = (e.P[i + 1] - e.P[i]).magnitude; int parts = Mathf.Max(1, Mathf.CeilToInt(len / 60));
                    for (int j = 1; j <= parts; j++) { run.Add(Vector2.Lerp(e.P[i], e.P[i + 1], j / (float)parts)); long0 += len / parts; if (long0 > 55) Cut(); }
                }
                Cut();
            }
            foreach (var h in West.Homes)
            {
                if (WestEstate.CourtAt(h.At) is WestEstate.House own) { PutCourt(own, h.At, h.Gap, 11.4f); n += 2; continue; }
                var home = h; var turn = Quaternion.Euler(0, h.Turn, 0); Vector3 a = h.At + turn * V(-11.5f, 0, -27), b = h.At + turn * V(11.5f, 0, h.Gap);
                var p = Put((h.Hill ? "Hill home " : h.Canyon ? "Canyon home " : h.City ? "LA home " : h.Village ? "Village home " : "Palisades home ") + n++, Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z), h.Canyon || h.Hill ? 420 : h.Village ? 320 : 760, h.At.y, t => t.WestHillHouse(home), h.At.x, h.At.z); p.Yaw = West.Yaw + h.Turn; if (h.City) LaTwin(p, h.At.x, h.At.z); else if (h.Village) VillageTwin(p, h); else if (Hillside(h)) HillTwin(p, h.At);
                // Its garden is made of small things: they're there well before you could make them out.
                Vector3 c = h.At + turn * V(-11.5f, 0, -2); p = Put((h.City ? "LA garden " : "Garden ") + n++, Mathf.Min(c.x, b.x), Mathf.Min(c.z, b.z), Mathf.Max(c.x, b.x), Mathf.Max(c.z, b.z), 260, h.At.y, t => t.WestHillHomeSteps(home), h.At.x, h.At.z); p.Yaw = West.Yaw + h.Turn;
            }
            foreach (var h in West.Hung) { var home = h; var a = h.Out(-12, -19); var b = h.Out(12, -19); var c = h.Out(-12, h.Reach); var d = h.Out(12, h.Reach); var p = Put("Hung home " + h.N, Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)), Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)), Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x)), Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y)), 420, h.At.y, t => t.HungHomeSteps(home), h.At.x, h.At.z); p.Yaw = West.Yaw + h.Turn; HillTwin(p, h.At); }
            foreach (var r in new[] { West.Canyon, West.Chautauqua, West.Bluffs, West.Sunset, West.Ocean, West.Incline, West.Topanga, West.MalibuCanyon, West.Tyler, West.Westward, West.Pass, West.Newhall, West.Cahuenga, West.SunlandRoad, West.VerdugoRoad, West.Mulholland, West.Laurel, West.Coldwater, West.Glen, West.SunsetOn, West.Entrada, West.Adelaide, West.TopangaOn, West.MulHwy, West.GettyDrive, West.VermontCanyon, West.Jefferson, West.VillaDrive, West.ArroyoDrive })
                for (float s = r == West.Ocean ? 850 : 0; s < Mathf.Min(r.Len, r.Stop) - 1; s += 100) { float a = s, b = Mathf.Min(s + 100, Mathf.Min(r.Len, r.Stop)); var road = r; var m = r.At((a + b) / 2, out _); Put("Roadside " + n++, m.x - 54, m.z - 54, m.x + 54, m.z + 54, 380, 0, t => t.WestRoadsideSteps(road, a, b)).Hi = 1e5f; }
            Put("Palisades corner park", -1096, 55, -1035, 118, 380, 0, t => t.WestCornerParkSteps()).Hi = 1e5f;
            for (int i = 0; i < 55; i++) for (int j = 0; j < 4; j++) { float x1 = -780 - i * 100, x0 = x1 - 100, z0 = West.C(x0 + 50) + 60 + j * 100; int seed = i * 4 + j; Put("Hillside " + seed, x0, z0, x1, z0 + 100, 420, 0, t => t.WestHillSteps(x0, z0, seed)).Hi = 1e5f; }
        }

        // ---------- Edges ----------

        /// One stretch of a limit: what you see, and the wall that goes with it.
        IEnumerator WestEdgeSteps(West.Edge e, Vector2[] line)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random((int)(line[0].x * 7 + line[0].y * 13)); float G(Vector2 q) => West.Ground(q.x, q.y); int seed = rng.Next(1000);
            var stucco = Sf("stucco", seed % 3 == 0 ? "#E9DCC4" : seed % 3 == 1 ? "#F1EADB" : "#DCC9A8"); var cap = Sf("rooftile", "#B8633F", 2); var wood = Sf("timber", "#7E6A50"); var steel = Pt("#A9B0B4", 0.6f); var hoard = Pt("#2C6E73", 0.3f); var leaf = LeafMat(seed % 2 == 0 ? "4C7D3A" : "5B8B45");
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], b = line[i + 1]; float len = (b - a).magnitude; if (len < 0.1f) continue; var d = (b - a) / len; var side = new Vector2(-d.y, d.x); float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; Vector3 At(Vector2 q, float y) => V(q.x, y, q.y);
                // What stops you: short boxes right under what's drawn, whichever way the line runs.
                int bits = Mathf.CeilToInt(len / (e.Kind == West.Rim.Fence && Mathf.Min(Mathf.Abs(d.x), Mathf.Abs(d.y)) > 0.1f ? 1 : 1.6f)); float wide = e.Kind == West.Rim.Rocks ? 1.1f : 0.3f;
                for (int j = 0; j < bits; j++) { var p = a + d * (len * j / bits); var q = a + d * (len * (j + 1) / bits); Solids.Add(Rect.MinMaxRect(Mathf.Min(p.x, q.x) - wide, Mathf.Min(p.y, q.y) - wide, Mathf.Max(p.x, q.x) + wide, Mathf.Max(p.y, q.y) + wide)); }
                float step = e.Kind == West.Rim.Wall ? 3 : e.Kind == West.Rim.Rocks ? 1.9f : 2.4f; int parts = Mathf.Max(1, Mathf.RoundToInt(len / step)); step = len / parts;
                if (e.Kind == West.Rim.Gate)
                {
                    // A pair of tall steel field gates between stone posts, with the sign on them.
                    float y = G((a + b) / 2); var stone = Sf("stone", "#B7A68A") ?? Sf("concrete", "#B7A68A");
                    foreach (var q in new[] { a, b }) { k.Block(stone, At(q, G(q) - 0.5f), V(0.9f, 3.1f, 0.9f), yaw); k.Block(Sf("concrete", "#D8D0C0"), At(q, G(q) + 2.6f), V(1.1f, 0.14f, 1.1f), yaw); }
                    for (int j = 0; j < 7; j++) k.Tube(steel, At(a + d * 0.45f, y + 0.25f + j * 0.29f), At(b - d * 0.45f, y + 0.25f + j * 0.29f), 0.035f, 7);
                    for (int j = 0; j <= 8; j++) { var q = Vector2.Lerp(a + d * 0.5f, b - d * 0.5f, j / 8f); k.Tube(steel, At(q, y + 0.05f), At(q, y + 2.02f), j % 4 == 0 ? 0.06f : 0.03f, 7); }
                    var m = (a + b) / 2; Notice(e.Sign, m, y + 1.35f, side, 0.12f); yield return null; continue;
                }
                for (int j = 0; j <= parts; j++)
                {
                    var p = a + d * step * j; float y0 = G(p); bool last = j == parts; var q = last ? p : p + d * step; float y1 = last ? y0 : G(q), lo = Mathf.Min(y0, y1), hi = Mathf.Max(y0, y1); var m = (p + q) / 2;
                    if (e.Kind == West.Rim.Wall)
                    {
                        if (!last) { k.Block(stucco, At(m, lo - 0.5f), V(step + 0.02f, hi - lo + 2.6f, 0.26f), yaw); k.Block(cap, At(m, hi + 2.1f), V(step + 0.06f, 0.09f, 0.4f), yaw); if ((j + seed) % 5 < 3) { var h = m - side * 0.75f * Mathf.Sign(Vector2.Dot(side, m - new Vector2(-340, 100))); k.Block(leaf, At(h, G(h) - 0.2f), V(step * 0.98f, 1.5f + (j * 7 + seed) % 5 * 0.12f, 0.9f), yaw); } }
                        if (j % 4 == 0 || last) { k.Block(stucco, At(p, y0 - 0.5f), V(0.46f, 3, 0.46f), yaw); k.Block(cap, At(p, y0 + 2.5f), V(0.6f, 0.1f, 0.6f), yaw); }
                    }
                    else if (e.Kind == West.Rim.Fence)
                    {
                        if (!last && West.Hung.Count > 0 && HungWall(k, p, q, y0, y1, yaw)) continue; k.Block(wood, At(p, y0 - 0.5f), V(0.17f, 2.55f, 0.17f), yaw); if (last) continue;
                        foreach (float h in new[] { 0.35f, 0.75f, 1.15f, 1.55f, 1.93f }) k.Tube(wood, At(p, y0 + h), At(q, y1 + h), 0.055f, 5, false);
                    }
                    else if (e.Kind == West.Rim.Low)
                    {
                        // A parapet of river stones, low enough to look over.
                        if (!last) { k.Block(Sf("stone", "#B7A68A"), At(m, lo - 0.6f), V(step + 0.03f, hi - lo + 1.5f, 0.42f), yaw); k.Block(Sf("concrete", "#D8D0C0"), At(m, hi + 0.9f), V(step + 0.06f, 0.1f, 0.54f), yaw); }
                        if (j % 4 == 0 || last) { k.Block(Sf("stone", "#A8977C"), At(p, y0 - 0.6f), V(0.7f, 1.75f, 0.7f), yaw); k.Block(Sf("concrete", "#D8D0C0"), At(p, y0 + 1.15f), V(0.82f, 0.11f, 0.82f), yaw); }
                    }
                    else if (e.Kind == West.Rim.Rocks) { for (int t = 0; t < 2; t++) { var r = p + side * ((float)rng.NextDouble() * 1.5f - 0.75f); float size = 1.35f + (float)rng.NextDouble() * 0.8f; Boulder(k, At(r, G(r) - 0.3f + t * 0.5f), size, 1.7f + (float)rng.NextDouble() * 0.7f, rng.Next(99), rng.Next(2) == 0 ? "#A79A86" : "#8F8778"); } }
                    else
                    {
                        // A builder's hoarding: painted boards on posts, a striped rail in front.
                        k.Block(Sf("timber", "#A8865A"), At(p, y0 - 0.3f), V(0.14f, 2.7f, 0.14f), yaw); if (last) continue;
                        k.Block(hoard, At(m, lo - 0.1f), V(step - 0.05f, hi - lo + 2.3f, 0.07f), yaw); k.Block(Pt("#F1EFE8", 0.3f), At(m, hi + 2.2f), V(step, 0.1f, 0.12f), yaw);
                        for (int t = 0; t < 6; t++) foreach (int f in new[] { -1, 1 }) k.Block(Pt(t % 2 == 0 ? "#F08A2E" : "#FBF8F0", 0.4f), At(p + d * step * (t + 0.5f) / 6 + side * f * 0.05f, hi + 0.85f), V(step / 6, 0.26f, 0.03f), yaw);
                    }
                    if (j % 10 == 9) yield return null;
                }
                if (e.Kind == West.Rim.Works) { var m = (a + b) / 2; Notice(e.Sign, m, Mathf.Max(G(a), G(b)) + 1.62f, side, 0.1f); }
            }
            var steps = k.BuildSteps(root, "Edge " + e.Kind, true, true); while (steps.MoveNext()) yield return null;
            void Notice(string text, Vector2 at, float y, Vector2 side, float off) { foreach (int f in new[] { -1, 1 }) { var n = side * f; Sign(V(at.x + n.x * off, y, at.y + n.y * off), Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg, text, "#D9641E", 5.2f, 0.8f, root); } }
        }

        // ---------- Homes on the hill roads ----------

        static readonly string[] HillKinds = { "casa", "seaglass", "cottage", "barn", "overlook", "pacific", "bluff", "sunset", "mid" };
        /// Nine kinds of house in turn, so no two of a kind ever stand side by side or face each other, each time in other colors.
        static HomeLot HillLot(int n)
        {
            string kind = HillKinds[n % 9]; var all = new List<HomeLot>(); foreach (var set in HillLots) foreach (var l in set) if (l.Model == kind) all.Add(l); return all[n / 9 % all.Count];
        }

        IEnumerator WestHillHouse(West.Home h) { if (West.InMountains(h.At.x, h.At.z)) { var cabin = MountainHouseSteps(h); while (cabin.MoveNext()) yield return null; yield break; } if (TexasHome(h)) { var ranch = TexasHouseSteps(h); while (ranch.MoveNext()) yield return null; yield break; } if (Bungalow(h)) { var low = BungalowSteps(h); while (low.MoveNext()) yield return null; yield break; } if (Mansion(h)) { var big = MansionSteps(h); while (big.MoveNext()) yield return null; yield break; } if (Hillside(h)) { var house = HillHouseSteps(h); while (house.MoveNext()) yield return null; yield break; } var garage = WestHouse(HillLot(h.N), "hill", Vector3.zero, 0, WestEstate.ForSale(h.At)); yield return null; if (garage != null) { var inside = FrontGarageSteps(garage, HillLot(h.N).Model); while (inside.MoveNext()) yield return null; } }

        /// A home's front garden. Zero is the middle of its front, +z the street.
        IEnumerator WestHillHomeSteps(West.Home h)
        {
            if (West.InMountains(h.At.x, h.At.z)) { var yard = MountainYardSteps(h); while (yard.MoveNext()) yield return null; yield break; }
            if (TexasHome(h)) { var yard = TexasYardSteps(h); while (yard.MoveNext()) yield return null; yield break; }
            if (Bungalow(h)) { var yard = BungalowYardSteps(h); while (yard.MoveNext()) yield return null; yield break; }
            if (Mansion(h)) { var yard = MansionGardenSteps(h); while (yard.MoveNext()) yield return null; yield break; }
            if (Hillside(h)) { var yard = HillGardenSteps(h); while (yard.MoveNext()) yield return null; yield break; }
            int n = h.N; float gap = h.Gap; var (gs, gw) = Forecourt(h); float Fx(int e) => e == gs ? gw : 6.4f;      // wider on the side of a garage you can drive into
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-11.4f, -2, 11.4f, gap)); fronts.Pick = WestPick;
            var s = PenAt(k, Vector3.zero); string[] paves = { "#D8D2C6", "#C9B79C", "#BFB6A8", "#DDD0BC" }; var pave = Sf("slabs", paves[n % 4]); var edge = Sf("concrete", "#E6E0D2"); int style = n % 4;
            // The forecourt up to the garage and the door, with a border, and a strip of lawn or gravel either side.
            // Tucked a hand under the sidewalk, so no grass shows between the two.
            for (int i = 0; i < (gs == 0 || gw < 6.5f ? 4 : 5); i++) { float a = i < 4 ? -6.4f + i * 3.2f : gs > 0 ? 6.4f : -gw, b = i < 4 ? a + 3.2f : gs > 0 ? gw : -6.4f, za = h.GapAt(a) + 0.35f, zb = h.GapAt(b) + 0.35f; k.Quad(pave, V(a, 0.125f, 0), V(a, 0.125f, za), V(b, 0.125f, zb), V(b, 0.125f, 0), V2(a, 0), V2(a, za), V2(b, zb), V2(b, 0)); } static Vector2 V2(float x, float z) => new Vector2(x, z) / 2;
            foreach (int e in new[] { -1, 1 }) Bit(s, edge, e * (Fx(e) + 0.1f) - 0.1f, e * (Fx(e) + 0.1f) + 0.1f, -0.4f, 0.18f, 0, h.GapAt(e * (Fx(e) + 0.1f)) - 0.1f);
            foreach (int e in new[] { -1, 1 })
            {
                float x0 = e > 0 ? Fx(1) + 0.3f : -10.9f, x1 = e > 0 ? 10.9f : -Fx(-1) - 0.3f, front = Mathf.Min(h.GapAt(x0), h.GapAt(x1)); if (n % 3 == 1) Bit(s, Sf("gravel", "#D9CBAE"), x0, x1, -0.4f, 0.1f, 0, front - 0.2f); FrontFence(s, null, style, x0, x1, front - 0.8f, n + e); int side = e;
                fronts.Details.Add(d =>
                {
                    var p = PenAt(d, Vector3.zero); FrontFence(null, p, style == 0 ? 3 : style, x0, x1, front - 0.8f, n + side); float m = (x0 + x1) / 2; string[] bloom = { "#E07FA0", "#F0B03C", "#8E6CC8", "#F4F1E8", "#D9472F" };
                    for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(x0 + 0.5f, x1 - 0.5f, i / 3f); if ((i + n) % 3 == 0) Agave(p, x, front - 1.55f, 0.75f, n + i, 0.08f); else Shrub(p, x, front - 1.55f, 0.42f + (i + n) % 3 * 0.08f, i % 2 == 0 ? "5B8B45" : "6F8F4A", bloom[(i + n) % 5], n + i, 0.06f); }
                    for (int i = 0; i < 3; i++) Shrub(p, Mathf.Lerp(x0 + 0.7f, Mathf.Min(x0 + 3.3f, x1 - 0.6f), i / 2f), 0.7f, 0.5f, i % 2 == 0 ? "4C7D3A" : "7E9A56", (n + i) % 2 == 0 ? bloom[(i + n + 2) % 5] : null, n * 3 + i, 0.06f);
                });
            }
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); Mailbox(p, Fx(1) + 0.55f, h.GapAt(Fx(1) + 0.55f) - 0.4f, new[] { "#2F6F86", "#C4562F", "#30343A", "#E8E2D2" }[n % 4]);
                // What people leave out: bins, a board, a hoop, a ball, pots by the door.
                foreach (int e in new[] { -1, 1 }) { float pot = e == gs ? e * (gw + 0.65f) : e * 5.9f; d.Cyl(Sf("rooftile", "#B8633F"), V(pot, 0.13f, 0.6f), 0.26f, 0.5f, 12, true, 0.5f, 0.34f); Shrub(p, pot, 0.6f, 0.34f, "4C7D3A", n % 2 == 0 ? "#D9472F" : "#F4F1E8", n, 0.55f); }
                if (n % 3 == 0) for (int i = 0; i < 2; i++) { d.Block(Pt(i == 0 ? "#2B4F7A" : "#3B6B3C", 0.35f), V(-Fx(-1) - 1 - i * 0.75f, 0.1f, gap - 2.6f), V(0.58f, 1.0f, 0.7f)); d.Block(Pt("#26282B", 0.3f), V(-Fx(-1) - 1 - i * 0.75f, 1.1f, gap - 2.6f), V(0.62f, 0.07f, 0.76f)); }
                if (n % 3 == 1) for (int i = 0; i < 2; i++) Surfboard(p, V(Fx(1) + 0.9f + i * 0.7f, 0.1f, 0.35f), Quaternion.Euler(-8, 0, 0), 2.2f + i * 0.4f, n + i * 3);
                if (n % 4 == 2) { float hoop = gs < 0 ? 6 : -6; p.Tube(Pt("#30343A", 0.5f), V(hoop, 0.1f, gap - 2.2f), V(hoop, 3, gap - 2.2f), 0.06f, 8); p.Box(Pt("#F7F5EF", 0.5f), hoop, 3.1f, gap - 2.45f, 1.2f, 0.8f, 0.05f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; p.Tube(Pt("#E0702B", 0.5f), V(hoop + Mathf.Cos(a) * 0.23f, 2.9f, gap - 2.72f + Mathf.Sin(a) * 0.23f), V(hoop + Mathf.Cos(b) * 0.23f, 2.9f, gap - 2.72f + Mathf.Sin(b) * 0.23f), 0.014f, 5); } }
            });
            // Low lamps along the forecourt, a tree in the garden, a hedge or a fence between the lots.
            foreach (int e in new[] { -1, 1 }) for (float z = 1.2f; z < h.GapAt(e * (Fx(e) + 0.45f)) - 0.6f; z += 2.2f) { k.Cyl(Pt("#2B2F33", 0.5f), V(e * (Fx(e) + 0.45f), 0, z), 0.05f, 0.5f, 8); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE0A8")), V(e * (Fx(e) + 0.45f), 0.42f, z), 0.055f, 0.07f, 8); }
            if (n % 2 == 0) StreetTree(V(n % 4 == 0 ? 8.8f : -8.8f, 0, gap * 0.45f), n); else Palm(V(n % 4 == 1 ? 8.9f : -8.9f, 0, gap * 0.45f), 8 + n % 4);
            // The last house of a row shows its side to the road: old trees and a hedge stand along it.
            if (h.End != 0)
            {
                var turn = Quaternion.Euler(0, h.Turn, 0); float Y(float x, float z) { var q = h.At + turn * V(x, 0, z); return West.Ground(q.x, q.z) - h.At.y; } bool Free(float x, float z) { var q = h.At + turn * V(x, 0, z); return West.RoadAt(q.x, q.z, 4.5f) == null; }
                for (int i = 0; i < 4; i++) { float x = h.End * (12.6f + i % 2 * 1.4f), z = -1.5f - i * 6.2f; if (Free(x, z)) StreetTree(V(x, Y(x, z) - 0.1f, z), n + i * 3); }
                for (float z = -24; z < 0; z += 1.6f) if (Free(h.End * 11.6f, z)) k.Block(LeafMat("4C7D3A"), V(h.End * 11.6f, Y(h.End * 11.6f, z) - 0.3f, z), V(1.1f, 2.3f + ((int)(z * 5) & 3) * 0.12f, 1.62f));
            }
            var leaf = LeafMat(n % 2 == 0 ? "3F6E36" : "4F6E3C"); var board = Sf("timber", n % 2 == 0 ? "#9A7A54" : "#C9BBA2");
            foreach (int e in h.Canyon ? new[] { -1, 1 } : new[] { 1 }) if (n % 3 != 2) for (float z = -24; z < gap - 1.6f; z += 2.4f) k.Block(leaf, V(e * 11, -0.5f, z), V(0.7f, 2.2f + ((int)(z * 3) & 3) * 0.08f, 2.38f)); else for (float z = -24; z < gap - 1.6f; z += 2.4f) { k.Block(board, V(e * 11, -0.5f, z), V(0.05f, 2.3f, 2.36f)); k.Block(board, V(e * 11, -0.5f, z - 1.2f), V(0.13f, 2.45f, 0.13f)); }
            yield return null; var close = CloseFrontsSteps(fronts, k, lit, "Garden"); while (close.MoveNext()) yield return null;
        }

        // ---------- Beside the hill roads ----------

        IEnumerator WestRoadsideSteps(West.Road r, float s0, float s1)
        {
            var k = new Kit { Chart = true }; float H = r.Half + r.Walk; bool homes = r == West.Bluffs || r == West.Canyon; var wood = Sf("timber", "#6E5640"); var wire = Pt("#23262A", 0.3f); var steel = Pt("#B4BABD", 0.6f);
            Vector3 P(float s, float lat, out Vector3 right) { var p = r.At(Mathf.Clamp(s, 0, r.Len - 0.01f), out var d); d.y = 0; d.Normalize(); right = V(d.z, 0, -d.x); return p + right * lat; }
            bool Clear(Vector3 q, float pad) { foreach (var o in West.Roads) if (o != r && o != r.Prev && o != r.Next && o.Near(q.x, q.z, o.Half + o.Walk + pad) && o.Off(q.x, q.z, out _, out _) < o.Half + o.Walk + pad) return false; return true; }
            bool Garden(Vector3 q, float pad) { foreach (var h in West.Homes) { var l = Quaternion.Euler(0, -h.Turn, 0) * (q - h.At); if (Mathf.Abs(l.x) < 11.2f + pad && l.z > -27 && l.z < h.Gap + 0.3f) return true; } return West.HungNear(q.x, q.z, 1.5f + pad) != null; }
            // Wooden poles with their wires, on the left going up; never right before the stairs.
            Vector3 Foot(float s, out Vector3 right) { var p = P(s, -H + 0.35f, out right); if (West.AtLongStairs(p.x, p.z, 2.5f)) return P(s + 6, -H + 0.35f, out right); foreach (float d in new[] { 8f, -8, 13, -13 }) { if (!West.AtGreekGate(p.x, p.z)) break; p = P(s + d, -H + 0.35f, out right); } return p; }
            if (r != West.Incline && r != West.Ocean)
                for (float s = Mathf.Ceil(s0 / 32) * 32 + 6; s < s1; s += 32)
                {
                    if (Pace.Long) yield return null; var a = Foot(s, out var ra); if (!Clear(a, 0.5f)) continue; k.Tube(wood, a - Vector3.up * 0.4f, a + Vector3.up * 9.6f, 0.15f, 9, true, 0.1f); foreach (float y in new[] { 8.3f, 9.1f }) k.Tube(wood, a + ra * 1.1f + Vector3.up * y, a - ra * 1.1f + Vector3.up * y, 0.06f, 6); if (((int)s / 32) % 3 == 1) k.Cyl(steel, a + ra * 0.38f + Vector3.up * 6.6f, 0.24f, 0.9f, 12);
                    var b = Foot(s + 32, out var rb); if (s + 32 > Mathf.Min(r.Len, r.Stop) || !Clear(b, 0.5f)) continue;
                    foreach (var (o, y) in new[] { (-1f, 9.2f), (0f, 9.2f), (1f, 9.2f), (0.9f, 8.4f) }) { Vector3 u = a + ra * o + Vector3.up * y, v = b + rb * o + Vector3.up * y, was = u; for (int i = 1; i <= 5; i++) { float t = i / 5f; var q = Vector3.Lerp(u, v, t) - Vector3.up * 4 * 0.55f * t * (1 - t); k.Tube(wire, was, q, 0.014f, 3, false); was = q; } }
                }
            yield return null;
            // Street lights on the right, trees on the grass where nobody's garden is.
            for (float s = Mathf.Ceil(s0 / 48) * 48 + 14; s < s1; s += 48) { if (Pace.Long) yield return null; var a = P(s, H - 0.3f, out var ra); if (Clear(a, 1)) RoadLamp(k, a + Vector3.up * 0.1f, -ra, 7.6f); }
            for (float s = Mathf.Ceil(s0 / 17) * 17 + 4; s < s1; s += 17) foreach (int e in new[] { -1, 1 })
                {
                    if (Pace.Long) yield return null; var a = P(s, e * (H + 1.7f), out _); int seed = (int)(s * 3) + e; if (r == West.Incline || West.Built(a.x, a.z) || a.x < -2100 && West.MalibuBuilt(a.x, a.z) || !Clear(a, 2) || Garden(a, 1) || West.AtGreekGate(a.x, a.z) || West.Ground(a.x, a.z) < a.y - 0.6f || Rail(s, e)) continue; a.y = West.Ground(a.x, a.z) - 0.05f;
                    if (seed % 4 == 0) Palm(a, 9 + Mathf.Abs(seed) % 4); else StreetTree(a, seed);
                }
            yield return null;
            // A steel guard rail wherever the ground falls away.
            bool Rail(float s, int e) { var q = P(s, e * (H + 9), out _); return West.Ground(q.x, q.z) < P(s, 0, out _).y - 2.6f && Clear(P(s, e * (H + 1), out _), 1.5f) && !Garden(P(s, e * (H + 1), out _), 0.5f); }
            foreach (int e in new[] { -1, 1 })
                for (float s = s0; s < s1 - 0.5f; s += 2)
                {
                    if (Pace.Long) yield return null; if (!Rail(s, e) || !Rail(Mathf.Min(s + 2, s1), e)) continue; var a = P(s, e * (H + 0.9f), out var ra); var b = P(Mathf.Min(s + 2, s1), e * (H + 0.9f), out _); var up = Vector3.up;
                    // Open where the long stairs go down.
                    if (West.AtLongStairs(a.x, a.z, 0.15f) && West.AtLongStairs(b.x, b.z, 0.15f)) continue; const float G0 = 294 - West.LongHalf - 0.15f, G1 = 294 + West.LongHalf + 0.15f; if (a.x < -800 && a.x > -856 && a.z < G1 && b.z > G0) { if (a.z < G0) b = Vector3.Lerp(a, b, (G0 - a.z) / (b.z - a.z)); else a = Vector3.Lerp(a, b, (G1 - a.z) / (b.z - a.z)); if ((b - a).magnitude < 0.2f) continue; }
                    k.Block(wood, a - up * 0.4f, V(0.16f, 1.12f, 0.16f)); var f = ra * -e * 0.1f;
                    foreach (var (y0, y1, o0, o1) in new[] { (0.42f, 0.5f, 0f, 0.06f), (0.5f, 0.56f, 0.06f, 0.02f), (0.56f, 0.64f, 0.02f, 0.06f), (0.64f, 0.72f, 0.06f, 0f) })
                    {
                        Vector3 f0 = f + ra * -e * o0, f1 = f + ra * -e * o1; k.Quad(steel, a + f0 + up * y0, b + f0 + up * y0, b + f1 + up * y1, a + f1 + up * y1, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(steel, a + f1 + up * y1, b + f1 + up * y1, b + f0 + up * y0, a + f0 + up * y0, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                    }
                    // In short boxes: on a slant one big one would stop you well beside the rail.
                    int cuts = Mathf.Min(Mathf.Abs(a.x - b.x), Mathf.Abs(a.z - b.z)) < 0.3f ? 1 : Mathf.CeilToInt((b - a).magnitude / 0.7f); for (int i = 0; i < cuts; i++) { Vector3 u = Vector3.Lerp(a, b, i / (float)cuts), v = Vector3.Lerp(a, b, (i + 1f) / cuts); Solids.Add(Rect.MinMaxRect(Mathf.Min(u.x, v.x) - 0.15f, Mathf.Min(u.z, v.z) - 0.15f, Mathf.Max(u.x, v.x) + 0.15f, Mathf.Max(u.z, v.z) + 0.15f)); }
                }
            // Names on the corner posts.
            if (s0 < 1 && r != West.Ocean && r != West.Incline) { var a = P(r == West.Bluffs ? 40 : 16, H - 0.4f, out _); a.y += 0.1f; k.Tube(steel, a, a + Vector3.up * 3, 0.04f, 8); foreach (int e in new[] { 0, 180 }) { var way = r.Dir(16); Sign(a + Vector3.up * 2.85f + Quaternion.Euler(0, e, 0) * V(way.x, 0, way.z) * 0.06f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + e, r.Name.ToUpper(), "#1F5FA8", 2.2f, 0.4f, root); } }
            var steps = k.BuildSteps(root, "Roadside", true, true); while (steps.MoveNext()) yield return null;
        }

        /// The little park where Chautauqua comes up onto the bluff: a path, benches to the sea, old trees and beds of flowers.
        IEnumerator WestCornerParkSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-1096, 55, -1035, 118)); fronts.Pick = WestPick; float Y(float x, float z) => West.Ground(x, z);
            bool Free(float x, float z, float r) { if (West.RoadAt(x, z, r + 2.6f) != null) return false; foreach (var h in West.Homes) if (!h.Canyon && Mathf.Abs(x - h.At.x) < 11.5f + r && z < h.At.z + h.Gap && z > h.At.z - 27) return false; return Mathf.Abs(Y(x + 2, z) - Y(x - 2, z)) < 1.4f && Mathf.Abs(Y(x, z + 2) - Y(x, z - 2)) < 1.4f; }
            var gravel = Sf("gravel", "#D9CBAE"); Vector3 Path(float t) { float x = Mathf.Lerp(-1090, -1040, t); float z = 78 + Mathf.Sin(t * 7) * 6; return V(x, Y(x, z) + 0.05f, z); }
            for (int i = 0; i < 30; i++) { if (Pace.Long) yield return null; var a = Path(i / 30f); var b = Path((i + 1) / 30f); if (!Free(a.x, a.z, 1) || !Free(b.x, b.z, 1)) continue; var w = V(0, 0, 1.1f); k.Quad(gravel, a - w, a + w, b + w, b - w, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            for (int i = 0; i < 9; i++) { if (Pace.Long) yield return null; float x = -1090 + i * 6.3f, z = i % 2 == 0 ? 68 : 90 + i % 3 * 5; if (!Free(x, z, 1.5f)) continue; if (i % 3 == 1) Palm(V(x, Y(x, z), z), 11 + i % 4); else StreetTree(V(x, Y(x, z), z), i * 5); }
            yield return null;
            for (int i = 0; i < 4; i++) { var q = Path(0.12f + i * 0.24f); if (Free(q.x, q.z + 1.8f, 0.4f)) GlobeLamp(k, V(q.x, Y(q.x, q.z + 1.8f), q.z + 1.8f), 3.9f); }
            fronts.Details.Add(d => { for (int i = 0; i < 6; i++) { var q = Path(0.08f + i * 0.17f); if (!Free(q.x, q.z - 2, 1)) continue; var p = PenAt(d, V(q.x, Y(q.x, q.z - 2), q.z - 2)); Bench(p, 0, 0, 0); Shrub(p, 1.9f, 0.2f, 0.5f, "6F8F4A", "#E07FA0", i); Agave(p, -1.8f, 0.2f, 0.9f, i); Shrub(p, 2.7f, 0.5f, 0.4f, "5B8B45", "#F0B03C", i + 4); } });
            var close = CloseFrontsSteps(fronts, k, lit, "Corner park"); while (close.MoveNext()) yield return null;
        }

        /// A hundred metres of hillside: live oaks in the folds, brush and grass between them, a few rocks.
        IEnumerator WestHillSteps(float x0, float z0, int seed)
        {
            if (Trees.Material == null) yield break; var rng = new System.Random(seed * 71 + 13); float R() => (float)rng.NextDouble(); while (scrub.Count < 4) { scrub.Add(Trees.Clump("Scrub " + scrub.Count, ScrubSpots(scrub.Count))); yield return null; } var k = new Kit { Chart = true }; bool any = false;
            for (int i = 0; i < 46; i++)
            {
                if (Pace.Long) yield return null; float x = x0 + R() * 100, z = z0 + R() * 100, y = West.Ground(x, z); bool tree = i < 15; if (West.RoadAt(x, z, tree ? 6.5f : 5.8f) != null || West.AtShelf(x, z, 3) || West.AtLongStairs(x, z, 3) || West.InVillage(x, z) || x < -2100 && West.PadAt(x, z - West.C(x)) > 0.15f || x > -796 && z < West.InlandEnd + 6 || West.InLA(x, z, 8) || West.InArroyo(x, z, 2) || West.AtMouth(x, z, 4) || x < -1000 && x > -1092 && z < 120) continue; bool home = false;
                foreach (var h in West.Homes) { if (Mathf.Abs(h.At.x - x) > 60 || Mathf.Abs(h.At.z - z) > 60) continue; var l = Quaternion.Euler(0, -h.Turn, 0) * (V(x, 0, z) - h.At); if (Mathf.Abs(l.x) < 13 && l.z > -29 && l.z < h.Gap + 2) { home = true; break; } } if (home) continue;
                float ex = West.Ground(x + 2, z) - West.Ground(x - 2, z), ez = West.Ground(x, z + 2) - West.Ground(x, z - 2), steep = Mathf.Sqrt(ex * ex + ez * ez) / 4; if (steep > (tree ? 0.55f : 0.8f)) { if (steep < 1.2f && i % 3 == 0) { Boulder(k, V(x, y - 0.2f, z), 0.5f + R() * 0.7f, 0.5f + R() * 0.5f, rng.Next(99), "#B79A6C"); any = true; } continue; }
                if (tree) { var go = new GameObject("Oak").transform; go.SetParent(root, false); go.localPosition = V(x, y - 0.25f, z); go.localRotation = Quaternion.Euler(0, R() * 360, 0); float size = 5.4f + R() * 3; Trees.Grow(go, i % 4 == 0 ? Trees.Kind.Linden : Trees.Kind.Oak, V(size * 0.9f, size, size * 0.9f), rng.Next(99)); }
                else { var go = Trees.Stand(root, scrub[i % 4], V(x, y - 0.12f, z), 0, 0.8f + R() * 0.6f, "Scrub", 0.3f, 0.1f); go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, V(-ex, 4, -ez).normalized) * Quaternion.Euler(0, R() * 360, 0); }
                if (i % 8 == 7) yield return null;
            }
            if (any) { var steps = k.BuildSteps(root, "Rocks", true, true); while (steps.MoveNext()) yield return null; }
        }
    }
}
