using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Wooden stairs from Santa Monica Pier down to the sand: one on each side where the pier begins, and one more on the south side
    /// past the carousel. And the way between town, pier and beach for the blue arrow, which would otherwise point through the rail.
    public static partial class West
    {
        public const float PierStairHalf = 1.5f;
        /// Each from the pier's edge down to the sand: level, flight, landing, flight.
        static List<Vector3[]> pierStairs;
        public static List<Vector3[]> PierStairs
        {
            get
            {
                if (pierStairs != null) return pierStairs; var l = new List<Vector3[]>(); const float Z = -39.5f, X = 12.5f;
                foreach (int e in new[] { -1, 1 }) { float g = Ground(e * 27, Z), m = (PierY + g) / 2; l.Add(new[] { new Vector3(e * 10, PierY, Z), new Vector3(e * 13, PierY, Z), new Vector3(e * 19.2f, m, Z), new Vector3(e * 20.8f, m, Z), new Vector3(e * 27, g, Z) }); }
                { float g = Ground(X, -115), m = (PierY + g) / 2; l.Add(new[] { new Vector3(X, PierY, -99.6f), new Vector3(X, PierY, -101), new Vector3(X, m, -107.2f), new Vector3(X, m, -108.8f), new Vector3(X, g, -115) }); }
                return pierStairs = l;
            }
        }
        /// The level square outside the rail where the third stair turns along the pier.
        public static readonly Rect StairTurn = Rect.MinMaxRect(PierHalf, -101, 14, -98);

        /// Where the pier's rail is open for a stair.
        static bool StairMouth(float x, float z) => Mathf.Abs(x) > PierHalf && Mathf.Abs(x) < PierHalf + 1 && (z > -41 && z < -38 || x > 0 && z > -101 && z < -98);

        static void PlanPierStairs(Abroad.Land l)
        {
            foreach (var s in PierStairs) l.Decks.Add(Deck("Pier stairs", PierStairHalf, 0, s));
            l.Decks.Add(Deck("Pier stairs", PierStairHalf, 0, new[] { new Vector3(PierHalf - 1, PierY, StairTurn.center.y), new Vector3(StairTurn.xMax, PierY, StairTurn.center.y) }));
        }

        // ---------- On foot between town, pier and sand ----------

        enum Floor { None, Sand, Pier, Town }
        static Floor FloorAt(float x, float z, float y)
        {
            if (x < -800 || x > 400) return Floor.None; if (y > 5 && y < 10 && OnDecks(x, z)) return Floor.Pier;
            return z > 30 ? Floor.Town : z < -18 && y < 4 ? Floor.Sand : Floor.None;
        }

        /// The next turn on foot from one floor to another, in shore metres. false: nothing in between, go straight.
        public static bool FootWay(Vector3 me, Vector3 goal, bool goalUp, out Vector3 next, out float left)
        {
            next = goal; left = 0; var ways = new List<(Vector3[] p, Floor top, Floor low)> { (new[] { new Vector3(0, TownY, 52), new Vector3(0, PierY, PierFoot - 3) }, Floor.Town, Floor.Pier), (FootBridge, Floor.Town, Floor.Sand) };
            foreach (var s in PierStairs) { var p = (Vector3[])s.Clone(); p[0] = Mathf.Abs(s[0].z - s[1].z) > 1 ? new Vector3(8.5f, PierY, StairTurn.center.y) : p[0]; /* and out between the posts at the bottom before you turn */ var e = p[p.Length - 1]; var on = e - p[p.Length - 2]; on.y = 0; Array.Resize(ref p, p.Length + 1); p[p.Length - 1] = e + on.normalized * 1.6f; ways.Add((p, Floor.Pier, Floor.Sand)); }
            float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude; float Long(Vector3[] p, int from) { float d = 0; for (int i = from; i + 1 < p.Length; i++) d += Flat(p[i], p[i + 1]); return d; }
            var end = FloorAt(goal.x, goal.z, goalUp ? PierY : goal.z > 30 ? TownY : 0); if (end == Floor.None) return false; float best = 1e9f; var aim = goal;
            // What's left from a spot on a floor: straight, or over one or two of the ways.
            float From(Vector3 at, Floor f, int deep, out Vector3 to)
            {
                to = goal; if (f == end) return Flat(at, goal); float min = 1e9f; if (deep == 0) return min;
                foreach (var (p, top, low) in ways)
                {
                    if (top != f && low != f) continue; bool down = top == f; var q = down ? p : Turned(p); float d = Flat(at, q[0]) + Long(q, 0) + From(q[q.Length - 1], down ? low : top, deep - 1, out _);
                    if (d < min) { min = d; to = Flat(at, q[0]) < (down ? 2.2f : 0.8f) ? q[1] : q[0]; }
                }
                return min;
            }
            // Part of the way along one of them already?
            bool amid = false;
            foreach (var (p, top, low) in ways)
                for (int i = 0; i + 1 < p.Length; i++)
                {
                    Vector3 a = p[i], b = p[i + 1]; float len = Flat(a, b), t = ((me.x - a.x) * (b.x - a.x) + (me.z - a.z) * (b.z - a.z)) / (len * len); if (t < 0 || t > 1) continue; var on = Vector3.Lerp(a, b, t);
                    if (Flat(on, me) > (p[0].x == 0 ? 6 : PierStairHalf + 0.15f) || Mathf.Abs(on.y - me.y) > (p[0].x == 0 ? 2.5f : 0.8f)) continue; amid |= Flat(on, p[0]) > (p[0].x == 0 ? 9 : 2.2f) && Flat(on, p[p.Length - 1]) > (top == Floor.Pier ? 1.4f : 0.3f);
                    float d0 = Flat(me, a) + Long(Turned(p), p.Length - 1 - i) + From(p[0], top, 2, out var then), d1 = Flat(me, b) + Long(p, i + 1) + From(p[p.Length - 1], low, 2, out var after);
                    if (d0 < best) { best = d0; aim = Flat(me, a) < (i > 0 ? 1.2f : 0.35f) ? i > 0 ? p[i - 1] : then : a; } if (d1 < best) { best = d1; aim = Flat(me, b) < (i + 2 < p.Length ? 1.2f : 0.35f) ? i + 2 < p.Length ? p[i + 2] : after : b; }
                }
            // On a floor, the shorter of the two counts; in the middle of a flight only the flight.
            var f = amid ? Floor.None : FloorAt(me.x, me.z, me.y); if (f != Floor.None) { float d = From(me, f, 2, out var first); if (d <= best) { if (f == end) return false; best = d; aim = first; } } if (best > 1e8f) return false;
            next = aim; left = best; return true;
        }
        static Vector3[] Turned(Vector3[] p) { var q = (Vector3[])p.Clone(); Array.Reverse(q); return q; }
    }

    public partial class Town
    {
        void PlanPierStairs()
        {
            Put("Pier stairs north", -30, -43, -10.5f, -36, 320, 0, t => t.PierStairSteps(0)); Put("Pier stairs south", 10.5f, -43, 30, -36, 320, 0, t => t.PierStairSteps(1)); Put("Pier stairs wheel", 10.5f, -119, 16, -97, 320, 0, t => t.PierStairSteps(2));
        }

        /// Wooden flights and landings through the points p, with rails, posts and boarded sides where they come down to the ground.
        IEnumerator FlightSteps(Kit k, Vector3[] p, float H, int from)
        {
            const float Shut = 2.1f; var plank = Sf("planks", "#8C7A64", 0.8f); var beam = Sf("timber", "#6E5A45"); var pile = Sf("timber", "#5E4C3B"); var cap = Sf("timber", "#B79A72"); var white = Pt("#F1EDE2", 0.3f);
            // A rail on posts from a to b, three bars and a cap, like the pier's own.
            void Rail(Vector3 a, Vector3 b)
            {
                var d = b - a; float len = d.magnitude; if (len < 0.3f) return; var rot = Quaternion.LookRotation(d); int m = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f)); for (int j = 0; j <= m; j++) k.Box(white, Vector3.Lerp(a, b, j / (float)m) + V(0, 0.55f, 0), V(0.11f, 1.14f, 0.11f));
                k.Box(cap, (a + b) / 2 + V(0, 1.14f, 0), V(0.2f, 0.07f, len + 0.1f), rot, Vector2.one / 2, true, true); foreach (float h in new[] { 0.35f, 0.62f, 0.89f }) k.Box(white, (a + b) / 2 + V(0, h, 0), V(0.045f, 0.08f, len), rot, Vector2.one / 2, true, true);
            }
            void Posts(Vector3 c, Vector3 side) { foreach (int e in new[] { -1, 1 }) { var q = c + side * (e * (H - 0.2f)); float foot = West.Ground(q.x, q.z) - 0.6f; k.Tube(pile, V(q.x, foot, q.z), V(q.x, c.y - 0.1f, q.z), 0.16f, 8, false, 0.14f); } var x = side * (H - 0.2f); k.Tube(beam, c - x + V(0, -0.35f, 0), c + x + V(0, -0.35f, 0), 0.1f, 6); float up = c.y - West.Ground(c.x, c.z); if (up > 3) k.Tube(beam, c - x - V(0, 0.5f, 0), c + x - V(0, up * 0.75f, 0), 0.06f, 5, false); }
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], b = p[i + 1]; if (i < from) continue; float low = Mathf.Min(West.Ground(b.x, b.z), b.y);
                var d = b - a; float len = d.magnitude; var flat = V(d.x, 0, d.z).normalized; var side = V(flat.z, 0, -flat.x); var rot = Quaternion.LookRotation(d); float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(d.y) < 0.05f) { k.Box(plank, (a + b) / 2 - V(0, 0.05f, 0), V(H * 2, 0.14f, len), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(beam, (a + b) / 2 + side * (e * (H - 0.1f)) - V(0, 0.27f, 0), V(0.16f, 0.32f, len), yaw, 0.5f, true, true); Posts(i == 0 ? b - flat * 0.25f : a + flat * 0.25f, side); if (i > 0) Posts(b - flat * 0.25f, side); }
                else
                {
                    int m = Mathf.RoundToInt(-d.y / 0.184f); float run = V(d.x, 0, d.z).magnitude / m, rise = -d.y / m; for (int j = 0; j < m; j++) { var t = Vector3.Lerp(a, b, (j + 0.5f) / m); k.Box(plank, t - V(0, 0.035f, 0), V(H * 2 - 0.16f, 0.07f, run + 0.05f), yaw, 0.5f, true, true); k.Box(white, t + flat * (run / 2 - 0.02f) - V(0, 0.07f + rise / 2, 0), V(H * 2 - 0.2f, rise, 0.03f), yaw, 0.5f, true, true); if (j % 6 == 5 && Pace.Long) yield return null; }
                    foreach (int e in new[] { -1, 1 }) k.Box(beam, (a + b) / 2 + side * (e * (H - 0.06f)) - V(0, 0.16f, 0), V(0.12f, 0.42f, len), rot, Vector2.one / 2, true, true);
                }
                yield return null; foreach (int e in new[] { -1, 1 }) Rail(a + side * (e * (H - 0.06f)), b + side * (e * (H - 0.06f)));
                // Near the ground the sides are boarded up and the rail stops you from both sides; higher up you walk under it.
                if (d.y < -0.05f && b.y - low < Shut)
                {
                    var c = Vector3.Lerp(a, b, Mathf.Clamp01((a.y - low - Shut) / (a.y - b.y))); foreach (int e in new[] { -1, 1 })
                    {
                        var o = side * (e * (H - 0.05f)); Vector3 c0 = V(c.x, West.Ground(c.x, c.z) - 0.1f, c.z) + o, b0 = V(b.x, c0.y, b.z) + o; k.Tri(white, c0, c + o, b0, Vector2.zero, Vector2.up, Vector2.right); k.Tri(white, b0, c + o, c0, Vector2.right, Vector2.up, Vector2.zero);
                        Solids.Add(Rect.MinMaxRect(Mathf.Min(c.x, b.x) + o.x - 0.08f, Mathf.Min(c.z, b.z) + o.z - 0.08f, Mathf.Max(c.x, b.x) + o.x + 0.08f, Mathf.Max(c.z, b.z) + o.z + 0.08f));
                    }
                    var back = Vector3.Lerp(a, b, Mathf.Clamp01((a.y - low - 1.45f) / (a.y - b.y))); k.Box(white, V(back.x, (back.y + low) / 2 - 0.1f, back.z), V(H * 2 - 0.1f, back.y - low, 0.08f), yaw, 0.5f, true, true);
                }
                yield return null;
            }
        }

        IEnumerator PierStairSteps(int n)
        {
            var k = new Kit { Chart = true }; var p = West.PierStairs[n]; const float H = West.PierStairHalf; var plank = Sf("planks", "#8C7A64", 0.8f); var beam = Sf("timber", "#6E5A45"); var pile = Sf("timber", "#5E4C3B"); var cap = Sf("timber", "#B79A72"); var white = Pt("#F1EDE2", 0.3f); float edge = West.PierHalf;
            // A rail on posts from a to b, three bars and a cap, like the pier's own.
            void Rail(Vector3 a, Vector3 b)
            {
                var d = b - a; float len = d.magnitude; if (len < 0.3f) return; var rot = Quaternion.LookRotation(d); int m = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f)); for (int j = 0; j <= m; j++) k.Box(white, Vector3.Lerp(a, b, j / (float)m) + V(0, 0.55f, 0), V(0.11f, 1.14f, 0.11f));
                k.Box(cap, (a + b) / 2 + V(0, 1.14f, 0), V(0.2f, 0.07f, len + 0.1f), rot, Vector2.one / 2, true, true); foreach (float h in new[] { 0.35f, 0.62f, 0.89f }) k.Box(white, (a + b) / 2 + V(0, h, 0), V(0.045f, 0.08f, len), rot, Vector2.one / 2, true, true);
            }
            void Posts(Vector3 c, Vector3 side) { foreach (int e in new[] { -1, 1 }) { var q = c + side * (e * (H - 0.2f)); float foot = West.Ground(q.x, q.z) - 0.6f; k.Tube(pile, V(q.x, foot, q.z), V(q.x, c.y - 0.1f, q.z), 0.16f, 8, false, 0.14f); } var x = side * (H - 0.2f); k.Tube(beam, c - x + V(0, -0.35f, 0), c + x + V(0, -0.35f, 0), 0.1f, 6); float up = c.y - West.Ground(c.x, c.z); if (up > 3) k.Tube(beam, c - x - V(0, 0.5f, 0), c + x - V(0, up * 0.75f, 0), 0.06f, 5, false); }
            // From the pier's edge on: the first level bit starts there.
            { var q = (Vector3[])p.Clone(); if (n == 2) q[0] = V(q[0].x, q[0].y, West.StairTurn.yMin); else q[0].x = Mathf.Sign(q[0].x) * edge; var fly = FlightSteps(k, q, H, (q[1] - q[0]).sqrMagnitude < 0.01f ? 1 : 0); while (fly.MoveNext()) yield return null; }
            if (n == 2)
            {
                // The square outside the rail where you turn.
                var r = West.StairTurn; var c = V(r.center.x, West.PierY, r.center.y); k.Box(plank, c - V(0, 0.05f, 0), V(r.width, 0.14f, r.height), 0, 0.5f, true, true); foreach (float z in new[] { r.yMin + 0.1f, r.yMax - 0.1f }) k.Box(beam, V(c.x, c.y - 0.27f, z), V(r.width, 0.32f, 0.16f), 0, 0.5f, true, true); Posts(c, V(0, 0, 1)); Posts(V(r.xMax - 0.25f, c.y, c.z), V(0, 0, 1)); Rail(V(r.xMin, c.y, r.yMax - 0.06f), V(r.xMax - 0.06f, c.y, r.yMax - 0.06f)); Rail(V(r.xMax - 0.06f, c.y, r.yMax - 0.06f), V(r.xMax - 0.06f, c.y, r.yMin));
            }
            // A board over the top step that says where it goes, one at the bottom for the way back.
            float s = n == 0 ? -1 : 1, mz = n == 2 ? West.StairTurn.center.y : p[0].z; foreach (int e in new[] { -1, 1 }) k.Box(white, V(s * (edge + 0.05f), West.PierY + 1.5f, mz + e * 1.44f), V(0.16f, 3, 0.16f)); k.Box(beam, V(s * (edge + 0.05f), West.PierY + 2.78f, mz), V(0.1f, 0.6f, 3.1f), 0, 0.5f, true, true); Sign(V(s * (edge - 0.03f), West.PierY + 2.78f, mz), s < 0 ? 90 : 270, n == 2 ? "STAIRS TO THE SAND" : "TO THE BEACH", "#1F5FA8", 2.9f, 0.5f, root);
            var end = p[p.Length - 1]; var run_ = end - p[p.Length - 2]; run_.y = 0; run_.Normalize(); var wide = V(run_.z, 0, -run_.x); foreach (int e in new[] { -1, 1 }) k.Box(white, end + wide * (e * 1.44f) + V(0, 1.45f, 0), V(0.16f, 3.1f, 0.16f)); float face = Mathf.Atan2(run_.x, run_.z) * Mathf.Rad2Deg; k.Box(beam, end + V(0, 2.72f, 0), V(3.1f, 0.6f, 0.1f), face, 0.5f, true, true); Sign(end + run_ * 0.08f + V(0, 2.72f, 0), face, "SANTA MONICA PIER", "#1F5FA8", 2.9f, 0.5f, root); GlobeLamp(k, end + wide * 2.5f + run_ * 0.4f, 3.9f);
            var steps = k.BuildSteps(root, "Pier stairs", true, true); while (steps.MoveNext()) yield return null;
        }
    }

    public partial class Life
    {
        /// Out west on foot the way to the sand or up to the pier isn't a straight line: where to walk next, and how far it is in all.
        bool FootTurn(Vector3 me, Vector3 goal, out Vector3 to, out float left)
        {
            to = goal; left = 0; if (InCar || LandHere != Abroad.Coast || Abroad.Coast == null) return false; var a = West.S(me.x, me.z); var b = West.S(goal.x, goal.z); bool up = false; foreach (var r in West.PierDecks) if (r.Contains(b)) up = true;
            // Under the deck and looking for something down here too? The goal itself knows its height.
            if (up && goalAt != null && Flat(goalAt.Value - goal).sqrMagnitude < 1 && goalAt.Value.y < 4) up = false;
            if (!West.FootWay(new Vector3(a.x, Abroad.Feet, a.y), new Vector3(b.x, 0, b.y), up, out var n, out left)) return false; to = West.W(n); return true;
        }

        /// Tour "westpierstairs" (pictures 3700 on): down and up each stair on foot, then the blue arrow's way from Kai to Josie's bag and back.
        IEnumerator PierStairsTour(Func<string, float, IEnumerator> snap, Action<string> note)
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            var land = Abroad.Coast; westSteps.Clear(); westSteps.Push(BuildWest(land)); while (!westWhole && Advance(westSteps)) { } Abroad.Here = land; Save.abroad = "west"; land.Root.gameObject.SetActive(true); You.ResetAll(); You.Grid = null; if (InCar) { MyCar.Stop(); ExitCar(); } Save.minute = 13 * 60; Hud.CloseModal();
            Vector2 here = default; void Put(Vector2 s) { var w = West.W(s.x, 0, s.y); You.transform.position = new Vector3(w.x, 0, w.z); here = s; }
            IEnumerator At(float x, float y, float z) { var w = West.W(x, y, z); Abroad.Feet = y; You.Place(w, 0); here = new Vector2(x, z); Rig.Bounds = Town.CamBounds; WestRush(w, 200); Town.FrontsNow(w); for (int i = 0; i < 40; i++) yield return null; }
            yield return At(0, West.PierY, -60); foreach (var r in You.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; int pic = 3700;
            IEnumerator Look(string name, Vector3 eye, Vector3 target, float fov = 74) { Rig.Mode = CameraRig.View.Scope; Rig.FollowTarget = null; var e = West.W(eye); var to = West.W(target); Rig.Focus = to; Rig.Cam.fieldOfView = fov; Rig.Cam.nearClipPlane = 0.3f; Rig.Cam.transform.SetPositionAndRotation(e, Quaternion.LookRotation(to - e)); for (int i = 0; i < 20; i++) yield return null; yield return snap(pic++ + "-" + name, 1); note($"{name}: draws {draws.LastValue}, triangles {tris.LastValue}"); }
            bool Step(Vector2 to, out bool there) { var d = to - here; there = d.magnitude < 0.13f; var n = there ? to : here + d.normalized * 0.12f; Vector3 a = West.W(here.x, 0, here.y), b = West.W(n.x, 0, n.y); a.y = b.y = 0; if (!Town.Walkable(b) || !Abroad.StepsTo(a, b, Abroad.Feet)) return false; Put(n); return true; }
            yield return Look("north-stair-from-the-pier", new Vector3(-5, 8.7f, -36), new Vector3(-14, 7.4f, -40)); yield return Look("south-stair-from-the-pier", new Vector3(5, 8.7f, -36), new Vector3(14, 7.4f, -40)); yield return Look("south-stair-from-the-top-step", new Vector3(11.6f, 8.7f, -39.5f), new Vector3(27, 0.5f, -41)); yield return Look("south-stair-from-the-sand", new Vector3(36, 1.7f, -48), new Vector3(18, 4, -39)); yield return Look("south-stair-foot", new Vector3(32, 1.7f, -39.5f), new Vector3(20, 3.4f, -39.5f)); yield return Look("north-stair-from-the-sand", new Vector3(-36, 1.7f, -48), new Vector3(-18, 4, -39)); yield return Look("third-stair-from-the-pier", new Vector3(4, 8.7f, -95), new Vector3(13, 7.4f, -101)); yield return Look("third-stair-from-the-sand", new Vector3(24, 1.7f, -124), new Vector3(11, 4.4f, -106)); yield return Look("under-the-south-stair", new Vector3(16, 1.7f, -33), new Vector3(20, 1.6f, -44));
            for (int n = 0; n < West.PierStairs.Count; n++)
            {
                var p = West.PierStairs[n]; string name = n == 0 ? "north stair" : n == 1 ? "south stair" : "third stair"; var line = new List<Vector2> { new Vector2(p[0].x < 0 ? -7 : 7, n == 2 ? West.StairTurn.center.y : p[0].z) }; if (n == 2) line.Add(new Vector2(12.5f, West.StairTurn.center.y)); for (int i = 1; i < p.Length; i++) line.Add(new Vector2(p[i].x, p[i].z)); var e = p[p.Length - 1] - p[p.Length - 2]; e.y = 0; line.Add(new Vector2(p[p.Length - 1].x, p[p.Length - 1].z) + new Vector2(e.normalized.x, e.normalized.z) * 4); yield return At(line[0].x, West.PierY, line[0].y);
                foreach (bool down in new[] { true, false })
                {
                    if (!down) line.Reverse(); bool ok = true; foreach (var to in line) { bool there = false; for (int i = 0; i < 900 && !there && ok; i++) { ok = Step(to, out there); if (i % 4 == 0) yield return null; } ok &= there; if (!ok) break; } note($"{(ok && Mathf.Abs(Abroad.Feet - (down ? West.Ground(here.x, here.y) : West.PierY)) < 0.3f ? "PASS" : "FAIL")}  {name} {(down ? "down" : "up")}: ends at {here.x:0.0},{here.y:0.0}, feet at {Abroad.Feet:0.00}");
                   
                }
            }
            // Nobody steps off the side: from everywhere on the stairs, straight out.
            int fell = 0, tried = 0; foreach (var p in West.PierStairs) for (int i = 1; i + 1 < p.Length; i++) for (float t = 0; t <= 1; t += 0.1f) { var c = Vector3.Lerp(p[i], p[i + 1], t); var d = p[i + 1] - p[i]; var side = new Vector2(d.z, -d.x).normalized; if (c.y < 0.5f) continue; foreach (int e in new[] { -1, 1 }) { tried++; here = new Vector2(c.x, c.z); Put(here); Abroad.Feet = c.y; bool on = true; for (int j = 0; j < 30 && on; j++) on = Step(here + side * e, out _); if (on || Abroad.Feet < c.y - 0.6f) fell++; } } note($"{(fell == 0 ? "PASS" : "FAIL")}  off the side of the stairs: {fell} of {tried} ways go over the edge");
            // The blue arrow, from Kai to the bag, from Ocean Avenue to the bag, and back up to Kai.
            var kai = new Vector3(3, West.PierY, -118); var bag = new Vector3(74, 0, -84); foreach (var (what, a, b) in new[] { ("Kai to the bag", kai, bag), ("the bag to Kai", bag, kai), ("Ocean Avenue to the bag", new Vector3(-14, West.TownY, 57), bag), ("the bag to Ocean Avenue", bag, new Vector3(-14, West.TownY, 57)), ("the beach at Arizona Avenue to Kai", new Vector3(-300, 0, -60), kai) })
            {
                yield return At(a.x, a.y, a.z); goalAt = West.W(b); var goal = West.W(b); goal.y = 0; float went = 0; bool there = false; string stuck = ""; var turns = new List<string>(); var hits = new List<string>(); Vector3 last = default;
                for (int i = 0; i < 9000 && !there; i++)
                {
                    var me = West.W(here.x, 0, here.y); me.y = 0; if (!FootTurn(me, goal, out var to, out _)) to = goal; var s = West.S(to.x, to.z); if ((Flat(to) - Flat(last)).sqrMagnitude > 1) { last = to; turns.Add($"{s.x:0},{s.y:0} (at {here.x:0.0},{here.y:0.0} feet {Abroad.Feet:0.0})"); } there = (here - new Vector2(b.x, b.z)).magnitude < 2; if (there) break;
                    if (!Step(s, out _)) { var d = (s - here).normalized; if (hits.Count < 12) { var q = West.W(here.x + d.x * 0.12f, 0, here.y + d.y * 0.12f); q.y = 0; hits.Add($"{here.x:0.0},{here.y:0.0} feet {Abroad.Feet:0.0} {(Town.Walkable(q) ? "too steep" : land.Hit(new Vector2(q.x, q.z), Abroad.Feet) ? "wall" : "shop or ramp")}"); } bool round = false; foreach (float turn in new[] { 35f, -35, 70, -70, 100, -100 }) { var q = Quaternion.Euler(0, 0, turn) * d; if (Step(here + (Vector2)q, out _)) { round = true; for (int j = 0; j < 6; j++) Step(here + (Vector2)q, out _); break; } } if (!round) { stuck = $", stuck at {here.x:0.0},{here.y:0.0}"; break; } } went += 0.12f; if (i % 12 == 0) yield return null;
                }
                note($"{(there && Mathf.Abs(Abroad.Feet - b.y) < 1 ? "PASS" : "FAIL")}  following the arrow, {what}: {went:0} m{stuck}, turns {string.Join("  ", turns.Count > 16 ? turns.GetRange(0, 16) : turns)}, blocked at: {string.Join("; ", hits)}, feet at {Abroad.Feet:0.0}");
            }
            goalAt = null; Rig.Mode = CameraRig.View.Overview;
        }
    }
}
