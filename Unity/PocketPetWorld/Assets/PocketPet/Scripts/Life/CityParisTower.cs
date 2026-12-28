using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The iron tower, 280 m of it: four legs of lattice on stone feet, two platforms you reach by the stairs in the south
    /// legs or the lift in the northeast one, and a cabin up the middle to the little platform on top. It's one shape that
    /// is never put away, so you see it from everywhere in the city. The lifts move in LifeParis.cs.
    public partial class Paris
    {
        const float TX = -440, TZ = -215; public const float Deck1 = 48.5f, Deck2 = 98, Deck3 = 235;
        /// How far out the tower's edge is at a height, and how thick each leg.
        static readonly (float y, float half, float leg)[] profile = { (0, 53, 21), (12, 46.4f, 18.6f), (24, 40.4f, 16.6f), (36, 35, 14.8f), (48.5f, 30, 13), (60, 26.2f, 12), (72, 22.8f, 11), (85, 19.6f, 10.2f), (98, 16.8f, 9.5f), (112, 14.6f, 8.9f), (130, 12.2f, 8.4f), (150, 10.2f, 8), (175, 8.2f, 8), (205, 6.3f, 8), (235, 4.8f, 8), (262, 3, 8) };
        static (float half, float leg) Shape(float y) { for (int i = 1; i < profile.Length; i++) if (y <= profile[i].y) { var a = profile[i - 1]; var b = profile[i]; float t = Mathf.Clamp01((y - a.y) / (b.y - a.y)); return (Mathf.Lerp(a.half, b.half, t), Mathf.Min(Mathf.Lerp(a.leg, b.leg, t), Mathf.Lerp(a.half, b.half, t))); } return (3, 3); }
        /// The middle of a leg at a height, out from the tower's own middle.
        static float LegAt(float y) { var (h, l) = Shape(y); return h - l / 2; }

        /// The lift in the northeast leg (0) or the one in the middle (1): its floor at height y, the platforms it runs between, and where you get off.
        public static Vector3 LiftAt(int which, float y) => Middle + (which == 0 ? new Vector3(LegAt(y), y, LegAt(y)) : new Vector3(0, y, 0));
        static Vector3 Middle => new Vector3(-6000 + TX, 0, -12600 + TZ);
        public static readonly Rooftops.Deck[] Platforms = new Rooftops.Deck[3];
        public static Vector3 LiftOut(int which, bool up) => Middle + (which == 0 ? up ? new Vector3(4.6f, Deck2, 12) : new Vector3(LegAt(0) - 5, 0, LegAt(0)) : up ? new Vector3(0, Deck3, -2.9f) : new Vector3(0, Deck2, -3.4f));

        IEnumerator Tower()
        {
            var c = P(TX, TZ); var paint = M("#6E5642", 0.35f); var k = new Kit { Chart = true }; var fine = new Kit { Chart = true }; Vector3 A(float x, float y, float z) => c + new Vector3(x, y, z);
            K(TX, TZ).Ground(slabs, L.R(TX - 58, TZ - 58, TX + 58, TZ + 58), 0.02f, 0.5f); foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) K(TX + ex * 20, TZ + ez * 20).Ground(gravel, L.R(TX + Mathf.Min(ex * 4, ex * 30), TZ + Mathf.Min(ez * 4, ez * 30), TX + Mathf.Max(ex * 4, ex * 30), TZ + Mathf.Max(ez * 4, ez * 30)), 0.026f, 0.3f);
            // The legs: four posts each, crossed on every side, a frame at every step up.
            var steps = new List<float> { 3 }; for (float y = 9.5f; y < Deck1; y += 7.8f) steps.Add(y); steps.Add(Deck1); for (int i = 1; i <= 7; i++) steps.Add(Mathf.Lerp(Deck1, Deck2, i / 7f)); for (int i = 1; i <= 8; i++) steps.Add(Mathf.Lerp(Deck2, 150, i / 8f)); int mast = steps.Count - 1; for (int i = 1; i <= 15; i++) steps.Add(Mathf.Lerp(150, 262, i / 15f));
            void Bar(Kit q, Vector3 a, Vector3 b, float r) => q.Tube(paint, a, b, r, 4, false);
            void Cross(Vector3 a, Vector3 b, Vector3 a2, Vector3 b2, float r) { Bar(k, a, b2, r); Bar(k, b, a2, r); Vector3 m = (a + b + a2 + b2) / 4; Bar(fine, (a + a2) / 2, (a + b) / 2, r * 0.6f); Bar(fine, (a + b) / 2, (b + b2) / 2, r * 0.6f); Bar(fine, (b + b2) / 2, (a2 + b2) / 2, r * 0.6f); Bar(fine, (a2 + b2) / 2, (a + a2) / 2, r * 0.6f); Bar(fine, (a + a2) / 2, m, r * 0.5f); Bar(fine, (b + b2) / 2, m, r * 0.5f); }
            for (int i = 0; i + 1 < steps.Count; i++)
            {
                float y0 = steps[i], y1 = steps[i + 1]; var (h0, l0) = Shape(y0); var (h1, l1) = Shape(y1); float r = Mathf.Lerp(0.62f, 0.2f, Mathf.Clamp01(y0 / 250));
                if (i < mast) foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 })
                {
                    var lo = new Vector3[4]; var hi = new Vector3[4]; for (int n = 0; n < 4; n++) { bool ox = n == 0 || n == 3, oz = n < 2; lo[n] = A(ex * (ox ? h0 : h0 - l0), y0, ez * (oz ? h0 : h0 - l0)); hi[n] = A(ex * (ox ? h1 : h1 - l1), y1, ez * (oz ? h1 : h1 - l1)); }
                    for (int n = 0; n < 4; n++) { int m = (n + 1) % 4; Bar(k, lo[n], hi[n], r); Bar(k, hi[n], hi[m], r * 0.7f); if (!(n == 1 && ex > 0 && ez > 0 && (y0 == Deck2 || y0 < 4))) Cross(lo[n], lo[m], hi[n], hi[m], r * 0.42f); }
                }
                else { var lo = new[] { A(-h0, y0, -h0), A(h0, y0, -h0), A(h0, y0, h0), A(-h0, y0, h0) }; var hi = new[] { A(-h1, y1, -h1), A(h1, y1, -h1), A(h1, y1, h1), A(-h1, y1, h1) }; for (int n = 0; n < 4; n++) { int m = (n + 1) % 4; Bar(k, lo[n], hi[n], r * 1.3f); Bar(k, hi[n], hi[m], r); Bar(k, (lo[n] + lo[m]) / 2, (hi[n] + hi[m]) / 2, r * 0.7f); Cross(lo[n], (lo[n] + lo[m]) / 2, hi[n], (hi[n] + hi[m]) / 2, r * 0.6f); Cross((lo[n] + lo[m]) / 2, lo[m], (hi[n] + hi[m]) / 2, hi[m], r * 0.6f); } }
                if (i % 8 == 7) yield return null;
            }
            // The stone feet: a block under every post, wide enough apart to walk in between them.
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) for (int n = 0; n < 4; n++)
            {
                bool ox = n == 0 || n == 3, oz = n < 2; float x = ex * (ox ? 53 : 32), z = ez * (oz ? 53 : 32), sx = ex * (ox ? -1 : 1), sz = ez * (oz ? -1 : 1); k.Block(sand, A(x, 0, z), new Vector3(6.4f, 2.2f, 6.4f)); k.Block(ash, A(x, 2.2f, z), new Vector3(5.6f, 0.6f, 5.6f)); k.Cyl(paint, A(x, 2.6f, z), 1.5f, 1.4f, 4, true, 0.5f, 1); Solid(TX + x - 3.2f, TZ + z - 3.2f, TX + x + 3.2f, TZ + z + 3.2f);
            }
            // The great arches between the legs, two rings with a trellis in between.
            for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); const int n = 22; Vector3 R(int i, float more, float out2) { float t = Mathf.PI * i / n; float x = -Mathf.Cos(t) * (31.4f + more), y = 9 + Mathf.Sin(t) * (29.5f + more); return c + q * new Vector3(x, y, -(Shape(y).half - 0.6f) + out2); } for (int i = 0; i < n; i++) { Bar(k, R(i, 0, 0), R(i + 1, 0, 0), 0.34f); Bar(k, R(i, 2.6f, 0), R(i + 1, 2.6f, 0), 0.3f); Bar(k, R(i, 0, 0), R(i + 1, 2.6f, 0), 0.12f); Bar(k, R(i + 1, 0, 0), R(i, 2.6f, 0), 0.12f); Bar(fine, R(i, 0, 0), R(i, 0, 3), 0.12f); Bar(fine, R(i, 0, 3), R(i + 1, 0, 3), 0.2f); } } yield return null;
            // A platform: floor, edge with an arcade under it, rail and glass.
            void Platform(float y, float outer, float hole, float deep, params Rect[] ways)
            {
                var plank = PocketPet.Look.Concrete(1); void Slab(float x0, float x1, float z0, float z1) { k.Box(plank, A((x0 + x1) / 2, y - 0.25f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.5f, z1 - z0), 0, 0.3f, true, true); }
                // Open in the middle, and where a stair or a lift comes through.
                var open = new List<Rect>(ways) { Rect.MinMaxRect(-hole, -hole, hole, hole) }; foreach (var r in Without(Rect.MinMaxRect(-outer, -outer, outer, outer), open)) Slab(r.xMin, r.xMax, r.yMin, r.yMax);
                for (int f = 0; f < 4; f++)
                {
                    var q = Quaternion.Euler(0, f * 90, 0); Vector3 E(float u, float v, float o) => c + q * new Vector3(u, v, -outer + o); k.Box(paint, E(0, y - deep / 2, 0.15f), new Vector3(outer * 2, deep, 0.3f), q, Vector2.one * 0.3f, true, true); k.Box(paint, E(0, y - deep - 0.2f, 0), new Vector3(outer * 2 + 0.6f, 0.4f, 0.7f), q, Vector2.one * 0.3f, true, true); int n = Mathf.RoundToInt(outer * 2 / 2.4f); for (int i = 0; i < n; i++) { float u = Mathf.Lerp(-outer, outer, (i + 0.5f) / n); k.Box(M("#8A7058", 0.35f), E(u, y - deep * 0.55f, -0.05f), new Vector3(1.6f, deep * 0.5f, 0.14f), q, Vector2.one, true, true); Bar(k, E(u - 1.2f, y, 0.15f), E(u - 1.2f, y + 1.25f, 0.15f), 0.05f); }
                    Bar(k, E(-outer, y + 1.25f, 0.15f), E(outer, y + 1.25f, 0.15f), 0.07f); Bar(k, E(-outer, y + 0.15f, 0.15f), E(outer, y + 0.15f, 0.15f), 0.05f); k.Box(Town.Fit.HouseGlass, E(0, y + 0.7f, 0.15f), new Vector3(outer * 2, 1, 0.02f), q, Vector2.one, true, true);
                    if (hole > 3) { k.Box(paint, c + q * new Vector3(0, y - 0.3f, -hole), new Vector3(hole * 2, 0.8f, 0.24f), q, Vector2.one * 0.3f, true, true); Bar(k, c + q * new Vector3(-hole, y + 1.2f, -hole), c + q * new Vector3(hole, y + 1.2f, -hole), 0.06f); for (int i = 0; i <= 10; i++) Bar(k, c + q * new Vector3(Mathf.Lerp(-hole, hole, i / 10f), y, -hole), c + q * new Vector3(Mathf.Lerp(-hole, hole, i / 10f), y + 1.2f, -hole), 0.04f); k.Box(Town.Fit.HouseGlass, c + q * new Vector3(0, y + 0.65f, -hole), new Vector3(hole * 2, 1, 0.02f), q, Vector2.one, true, true); }
                }
            }
            Rooftops.Deck Stage(int i, float y, float outer) { var d = High(TX - outer + 0.55f, TZ - outer + 0.55f, TX + outer - 0.55f, TZ + outer - 0.55f, y, 1.25f); Platforms[i] = d; return d; }
            float la = LegAt(Deck1), lb = LegAt(Deck2); Platform(Deck1, 33.5f, 12, 3.4f, Rect.MinMaxRect(-30, -30, -17, -17), Rect.MinMaxRect(la - 1.7f, la - 1.7f, la + 1.7f, la + 1.7f)); var one = Stage(0, Deck1, 33.5f); Rooftops.Block(one, c.x, c.z, 24, 24); Platform(Deck2, 20, 1.7f, 2.4f, Rect.MinMaxRect(7.3f, -16.8f, 16.8f, -7.3f), Rect.MinMaxRect(lb - 1.7f, lb - 1.7f, lb + 1.7f, lb + 1.7f)); var two = Stage(1, Deck2, 20); Rooftops.Block(two, c.x, c.z, 3, 3); Platform(Deck3, 6.6f, 1.7f, 1.6f); var three = Stage(2, Deck3, 6.6f); Rooftops.Block(three, c.x, c.z, 3, 3);
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) { Rooftops.Block(one, c.x + ex * 23.5f, c.z + ez * 23.5f, 13, 13); Rooftops.Block(two, c.x + ex * 12.05f, c.z + ez * 12.05f, 9.5f, 9.5f); }
            // First platform: the restaurant and the shop between the legs. Second: a kiosk. Top: the little office, the beacon, the mast.
            foreach (int e in new[] { -1, 1 }) { float z = e * 23.6f; k.Box(M("#8E1F24", 0.3f), A(0, Deck1 + 1.6f, z), new Vector3(24, 3.2f, 8), 0, 0.5f, true, true); k.Box(warm, A(0, Deck1 + 1.7f, z), new Vector3(23, 2, 8.06f), 0, 0.5f, true, true); for (int i = 0; i <= 10; i++) foreach (int s in new[] { -1, 1 }) k.Box(paint, A(-12 + i * 2.4f, Deck1 + 1.6f, z + s * 4.05f), new Vector3(0.14f, 3.2f, 0.14f)); k.Box(paint, A(0, Deck1 + 3.4f, z), new Vector3(25, 0.4f, 9), 0, 0.5f, true, true); Rooftops.Block(one, c.x, c.z + z, 24, 8); Jet.Letters(L.Root, L.Root.InverseTransformPoint(A(0, Deck1 + 3, z - e * 4.12f)), e < 0 ? 0 : 180, e < 0 ? "RESTAURANT 48" : "SOUVENIRS", "#F6EBD2", 9, 0.7f); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) { var p = A(e * 31.8f, Deck1, -10 + i * 5); if (s > 0) continue; k.Cyl(steel, p, 0.05f, 1.3f, 6); k.Tube(steel, p + new Vector3(-e * 0.3f, 1.35f, 0), p + new Vector3(e * 0.3f, 1.55f, 0), 0.12f, 10, true, 0.16f); Rooftops.Block(one, p.x, p.z, 0.3f, 0.3f); }
            foreach (var (x, z, w, d) in new[] { (-1.6f, 0f, 0.12f, 3.3f), (1.6f, 0f, 0.12f, 3.3f), (0f, 1.6f, 3.3f, 0.12f) }) { k.Box(paint, A(x, Deck3 + 1.6f, z), new Vector3(w, 3.2f, d), 0, 0.5f, true, true); k.Box(warm, A(x, Deck3 + 1.9f, z), new Vector3(w + 0.04f, 1.1f, d * 0.8f), 0, 0.5f, true, true); } foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) Bar(k, A(ex * 5.6f, Deck3, ez * 5.6f), A(ex * 5.6f, Deck3 + 3.4f, ez * 5.6f), 0.12f); k.Box(paint, A(0, Deck3 + 3.5f, 0), new Vector3(12, 0.3f, 12), 0, 0.5f, true, true); k.Dome(paint, A(0, 258, 0), 3.6f, 3.4f, 12, 4); k.Cyl(paint, A(0, 256.6f, 0), 4.4f, 1.4f, 12); k.Cyl(steel, A(0, 261, 0), 0.8f, 19, 8, false, 0.5f, 0.12f); k.Dome(Shapes.Glow(Shapes.Hex("#FF4B3E")), A(0, 280, 0), 0.35f, 0.5f, 8, 3); foreach (float a in new[] { 0f, 90f, 45f, 135f }) k.Box(steel, A(0, 266 + a * 0.05f, 0), new Vector3(3.4f, 0.12f, 0.12f), a, 1, true, true);
            yield return null;
            // The stairs: southwest leg to the first platform, southeast leg on to the second.
            var g = k.Build(L.Root, "Tour Eiffel", true, true); fine.Build(g.transform, "Fine iron", false, true); yield return null;
            var st = new Kit { Chart = true }; Stairs(st, c, -1, 0.02f, Deck1, 7, null, one, g); Stairs(st, c, 1, Deck1, Deck2, 8, one, two, g); st.Build(g.transform, "Stairs", true, true); yield return null;
            // Glass shafts, signs, ticket booths, queues.
            foreach (var (x, z, text) in new[] { (-LegAt(0), -LegAt(0) + 14, "ESCALIER"), (LegAt(0), LegAt(0) - 14, "ASCENSEUR") }) { var q = K(TX + x, TZ + z); q.Box(M("#1B2F63"), A(x, 3.4f, z), new Vector3(5, 0.9f, 0.16f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) q.Cyl(iron, A(x + e * 2.3f, 0, z), 0.06f, 3.9f, 6); foreach (int e in new[] { 0, 180 }) Letters(A(x, 3.4f, z + (e == 0 ? 0.1f : -0.1f)), e, text, "#F6F7F9", 4, 0.5f); }
            foreach (int e in new[] { -1, 1 }) { Booth(TX + e * 62, TZ + 44, e * -90, e < 0 ? "#1B2F63" : "#8E1F24"); Lamps(TX + e * 58, TZ - 60, TX + e * 58, TZ + 56, 5); } Stroll(TX - 26, TZ - 56, TX - 26, TZ + 56); Stroll(TX + 26, TZ + 56, TX + 26, TZ - 56); Stroll(TX - 56, TZ, TX + 56, TZ);
        }

        /// Flights back and forth inside a south leg (sx: -1 the west one, 1 the east one), with a landing at every turn.
        void Stairs(Kit k, Vector3 c, int sx, float y0, float y1, int n, Rooftops.Deck low, Rooftops.Deck high, GameObject owner)
        {
            var way = new List<Vector3>(); float dy = (y1 - y0) / n; var tread = M("#7D6A57", 0.3f); var rail = M("#5E4A3A", 0.4f); Vector3 A(float x, float y, float z) => c + new Vector3(x, y, z); float In(float y) { var (h, l) = Shape(y); return h - l; }
            if (low != null) way.Add(A(sx * (In(y0) - 1.5f), y0, -LegAt(y0) + 1));
            for (int i = 0; i < n; i++)
            {
                float a = y0 + i * dy, b = a + dy, run = Mathf.Min(Shape(b).leg - 4.4f, dy * 0.95f) / 2; int d = i % 2 == 0 ? 1 : -1; var from = A(sx * LegAt(a) - d * run, a, -LegAt(a) + d * 1); var to = A(sx * LegAt(b) + d * run, b, -LegAt(b) + d * 1); way.Add(from); way.Add(to);
                // Treads, stringers and handrails of one flight, then the landing you turn on.
                int m = Mathf.RoundToInt(dy / 0.24f); var dir = to - from; dir.y = 0; var q = Quaternion.LookRotation(dir); float deep = dir.magnitude / m; for (int s = 0; s < m; s++) { var p = Vector3.Lerp(from, to, (s + 0.5f) / m); k.Box(tread, new Vector3(p.x, a + (s + 1) * dy / m - 0.03f, p.z), new Vector3(1.3f, 0.05f, deep + 0.05f), q, Vector2.one, true, true); }
                foreach (int e in new[] { -1, 1 }) { var o = q * Vector3.right * (e * 0.68f); k.Tube(rail, from + o, to + o, 0.09f, 4, false); k.Tube(rail, from + o + Vector3.up, to + o + Vector3.up, 0.035f, 6, false); for (int s = 0; s <= 5; s++) { var p = Vector3.Lerp(from, to, s / 5f) + o; k.Tube(rail, p, p + Vector3.up, 0.025f, 4, false); } }
                if (i + 1 < n) { float b2 = -LegAt(b), x2 = to.x - c.x; k.Box(tread, A(x2 + d * 0.8f, b - 0.05f, b2), new Vector3(1.9f, 0.1f, 3.6f), 0, 0.5f, true, true); foreach (float e in new[] { -1.8f, 1.8f }) k.Tube(rail, A(x2 + d * 0.1f, b + 1, b2 + e), A(x2 + d * 1.75f, b + 1, b2 + e), 0.03f, 5, false); k.Tube(rail, A(x2 + d * 1.75f, b + 1, b2 - 1.8f), A(x2 + d * 1.75f, b + 1, b2 + 1.8f), 0.03f, 5, false); k.Tube(rail, A(x2 + d * 1.75f, b, b2 - 1.8f), A(x2 + d * 1.75f, b + 1, b2 - 1.8f), 0.03f, 5, false); k.Tube(rail, A(x2 + d * 1.75f, b, b2 + 1.8f), A(x2 + d * 1.75f, b + 1, b2 + 1.8f), 0.03f, 5, false); way.Add(A(x2 + d * 0.8f, b, b2)); }
            }
            // Out onto the platform, between the legs.
            var last = way[way.Count - 1]; var exit = A(sx * (In(y1) - 1.5f), y1, -LegAt(y1)); way.Add(exit); var mid = (last + exit) / 2; var w = exit - last; w.y = 0; k.Box(tread, mid - Vector3.up * 0.05f, new Vector3(1.5f, 0.1f, w.magnitude + 0.6f), Quaternion.LookRotation(w), Vector2.one, true, true);
            Rooftops.Flights(way, low, high, owner);
        }

        /// A lift cabin round its own middle, floor at zero: red and glass, open on one side.
        public static void Cabin(Transform at, float yaw)
        {
            var k = new Kit(); var red = M("#A8262C", 0.45f); var frame = M("#E8B93A", 0.4f); var q = Quaternion.Euler(0, yaw, 0); void Box(Material m, Vector3 p, Vector3 s) => k.Box(m, q * p, s, q, Vector2.one, true, true); Box(M("#5A5048"), new Vector3(0, -0.06f, 0), new Vector3(2.7f, 0.12f, 2.7f)); Box(red, new Vector3(0, 2.75f, 0), new Vector3(2.8f, 0.3f, 2.8f)); Box(Shapes.Glow(Shapes.Hex("#FFF4DF")), new Vector3(0, 2.58f, 0), new Vector3(1.6f, 0.04f, 1.6f));
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) Box(frame, new Vector3(ex * 1.3f, 1.3f, ez * 1.3f), new Vector3(0.12f, 2.6f, 0.12f)); foreach (var (p, s) in new[] { (new Vector3(0, 0, 1.32f), new Vector3(2.6f, 1, 0.05f)), (new Vector3(1.32f, 0, 0), new Vector3(0.05f, 1, 2.6f)), (new Vector3(-1.32f, 0, 0), new Vector3(0.05f, 1, 2.6f)) }) { Box(red, p + Vector3.up * 0.5f, new Vector3(s.x, 1, s.z)); Box(Town.Fit.HouseGlass, p + Vector3.up * 1.8f, new Vector3(s.x, 1.55f, s.z * 0.6f + 0.01f)); }
            k.Build(at, "Cabin", true, true);
        }

        /// The long lawns from the tower to the city's edge.
        void Mars()
        {
            K(TX, -400).Ground(gravel, L.R(-520, -470, -360, -273), 0.016f, 0.3f); K(TX, -510).Ground(gravel, L.R(-520, -546, -360, -470), 0.016f, 0.3f); for (int i = 0; i < 4; i++) { float z = -284 - i * 62; K(TX, z - 25).Ground(lawn, L.R(-458, z - 52, -422, z), 0.026f, 0.1f); foreach (int e in new[] { -1, 1 }) { K(TX + e * 60, z - 25).Ground(lawn, L.R(TX + Mathf.Min(e * 40, e * 78), z - 50, TX + Mathf.Max(e * 40, e * 78), z - 4), 0.026f, 0.1f); for (int t = 0; t < 4; t++) Trees(Town.EuroPlant.Plane, 10, TX + e * 34, z - 4 - t * 15); for (int t = 0; t < 3; t++) Trees(t % 2 == 0 ? Town.EuroPlant.Linden : Town.EuroPlant.Cherry, 8, TX + e * (48 + t * 11), z - 14 - t * 12); Benches(TX + e * 30.6f, z - 14, TX + e * 30.6f, z - 44, 3, e * -90); Lamps(TX + e * 24, z - 2, TX + e * 24, z - 40, 2); } }
            Carousel(-380, -300, "#1B2F63", "#F6EBD2"); Booth(-500, -300, 90, "#C8322E"); Booth(-500, -312, 90, "#2F6FA8"); for (int i = 0; i < 8; i++) { float x = -452 + i % 4 * 8, z = -300 - i / 4 * 70; var cloth = M(new[] { "#C8322E", "#2F6FA8", "#E8B93A", "#3E8E7A" }[i % 4]); K(x, z).Box(cloth, P(x, 0.034f, z), new Vector3(1.8f, 0.012f, 1.5f), i * 23); Someone(x + 0.4f, 0.04f, z, i * 47, true); }
            Stroll(-416, -276, -416, -540); Stroll(-464, -540, -464, -276); Stroll(-512, -276, -512, -540); Stroll(-368, -540, -368, -276); Lamps(-516, -276, -364, -276, 7);
        }
    }
}
