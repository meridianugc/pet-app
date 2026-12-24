using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Skyline Downtown, the big new district north of Loop 1: a grid of towers, shop rows,
    /// plazas, Skyline Tower and Skyline Arena, ringed by the I-5, a ten-lane highway
    /// (five lanes each way) with a center barrier, lane markings, tall median lights and
    /// numbered exit gantries. The city avenues run north from Loop 1, under the I-5 ring
    /// and straight through downtown.
    public partial class Town
    {
        public const float RingS = 150, RingN = 470, RingW = 260, RingE = 680, RingWidth = 31;
        public static readonly Rect SkyArea = Rect.MinMaxRect(RingW - RingWidth / 2, RingS - RingWidth / 2, RingE + RingWidth / 2, RingN + RingWidth / 2);
        static readonly float[] SkyStreets = { 220, 290, 360, 420 };
        static readonly string[] SkyStreetNames = { "Skyline Boulevard", "Summit Street", "Crown Street", "Aurora Way" };
        static readonly Material Stripe = Surf.Get("marks", "#F4F4F0");
        static readonly Material EdgeYellow = Surf.Get("marks", "#F2C94C");

        /// The I-5 ring and the downtown streets. Called before the crossing nodes are built.
        void SkylineRoads()
        {
            Roads.Add(new Road { Name = "I-5", Horizontal = true, At = RingS, From = RingW, To = RingE, Width = RingWidth, Highway = true, Wide = true });
            Roads.Add(new Road { Name = "I-5", Horizontal = true, At = RingN, From = RingW, To = RingE, Width = RingWidth, Highway = true, Wide = true });
            // The west and east sides carry on south past the ring to meet Loop 1: the connectors.
            Roads.Add(new Road { Name = "I-5", Horizontal = false, At = RingW, From = LoopN, To = RingN, Width = RingWidth, Highway = true, Wide = true });
            Roads.Add(new Road { Name = "I-5", Horizontal = false, At = RingE, From = LoopN, To = RingN, Width = RingWidth, Highway = true, Wide = true });
            for (int i = 0; i < SkyStreets.Length; i++)
                Roads.Add(new Road { Name = SkyStreetNames[i], Horizontal = true, At = SkyStreets[i], From = RingW, To = RingE, Width = 10, City = true });
        }

        public bool OnHighway(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            foreach (var r in Roads) if (r.Highway && r.Area.Contains(q)) return true;
            return false;
        }

        // ---------- Downtown ----------

        void Skyline()
        {
            Map.Add((Rect.MinMaxRect(RingW + RingWidth / 2, RingS + RingWidth / 2, RingE - RingWidth / 2, RingN - RingWidth / 2), Shapes.Hex("#6E7486"), 1));
            I5Dressing();

            // Blocks between the avenues (and the ring) and the downtown streets.
            var xs = new List<float> { RingW };
            foreach (var a in Avenues) if (a > RingW && a < RingE) xs.Add(a);
            xs.Add(RingE);
            var zs = new List<float> { RingS };
            zs.AddRange(SkyStreets);
            zs.Add(RingN);
            int k = 200;
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < zs.Count; j++)
                {
                    float wl = HalfWidthAt(xs[i], false), wr = HalfWidthAt(xs[i + 1], false);
                    float wb = HalfWidthAt(zs[j], true), wt = HalfWidthAt(zs[j + 1], true);
                    var inner = Rect.MinMaxRect(xs[i] + wl + Sidewalk + 0.4f, zs[j] + wb + Sidewalk + 0.4f, xs[i + 1] - wr - Sidewalk - 0.4f, zs[j + 1] - wt - Sidewalk - 0.4f);
                    if (inner.width < 12 || inner.height < 12) continue;
                    bool middleX = xs[i] < 500 && xs[i + 1] > 500;
                    if (middleX && j == 2) { SkylineTower(inner); continue; }
                    if (i == xs.Count - 3 && j == 1) { Arena(inner); continue; }
                    if (j == 2 && i == 2) { TowerBlock(inner, true); continue; }    // Halden Tower
                    if (j == 2 && i == 4) { TowerBlock(inner, false); continue; }   // The Vantage
                    if (j == 2 && i == 1) { ServiceRow(inner); continue; }
                    if (j == 1 && i == 2) { TowerBlock(inner, 2); continue; }   // Aurora Financial Center
                    if (j == 3 && i == 2) { TowerBlock(inner, 3); continue; }   // Kestrel Building
                    if (j == 3 && i == 4) { TowerBlock(inner, 4); continue; }   // Northgate Tower
                    if (i == 4 && j == 1)
                    {
                        // Skyline Garage: a strip of paving out front, trees and lawn behind.
                        AddGarage(1, "Skyline Garage", inner, new Vector2(inner.center.x - ParkingGarage.W / 2, inner.yMin + 4), 5, "#2F6BFF");
                        k++; continue;
                    }
                    Block(inner, k++, 100 + i, 100 + j);
                }

            Pins.Add((new Vector2(470, 330), Shapes.Hex("#7C5CFF"), "Skyline Downtown"));
            Pins.Add((new Vector2(RingE, 310), Shapes.Hex("#1F6B45"), "I-5"));
        }

        float HalfWidthAt(float at, bool horizontal)
        {
            var r = Roads.Find(o => o.Horizontal == horizontal && Mathf.Abs(o.At - at) < 0.2f);
            return r != null ? r.Width / 2 : 5;
        }

        void SkylineTower(Rect inner)
        {
            var c = inner.center;
            // A lawn plaza with trees at the corners and the tower in the middle.
            Look.Ground(root, inner, 0.03f, Look.Lawn(0.4f), "Tower plaza");
            Map.Add((inner, MapPark, 2));
            foreach (var (dx, dz) in new[] { (-0.4f, -0.4f), (0.4f, -0.4f), (-0.4f, 0.4f), (0.4f, 0.4f) })
                Tree(V(c.x + dx * inner.width, 0, c.y + dz * inner.height), 3, 6);
            var t = new GameObject("Skyline Tower").transform;
            t.SetParent(root, false);
            t.position = V(c.x, 0, c.y);
            var frame = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.5f);
            var k = new Kit { Chart = true }; var look = Tailored(4, "#2B4A6F", "#A9BCCB", "#A6CDF0", 4);
            var foot0 = Around(0, 0, 24, 24); var white = Sf("marble", "#D8D6D0");
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(foot0, i);
                e.Box(k, white, 0, 24, 7.1f, 8, 0.15f); e.Box(k, white, 0, 1.5f, 0, 7.1f, 0.15f); e.Box(k, white, 22.5f, 24, 0, 7.1f, 0.15f);
                k.Quad(HallGlass, e.P(1.5f, 0), e.P(1.5f, 7.1f), e.P(22.5f, 7.1f), e.P(22.5f, 0), Vector2.zero, new Vector2(0, 7.1f) / 2, new Vector2(21, 7.1f) / 2, new Vector2(21, 0) / 2);
            }
            RoofTop(k, look, foot0, 8, 0.8f, 3, false); ShadeFoot(k, foot0);
            float y = 8;
            foreach (var (w, floors) in new[] { (20f, 15), (16f, 10), (12f, 6) })
            {
                var plan = Around(0, 0, w, w); float h = floors * 4;
                Shaft(k, look, plan, y, floors, (int)w);
                for (float b = y + 20; b < y + h - 2; b += 20)
                {
                    var band = Shapes.Box(t, V(0, b, 0), V(w + 0.4f, 0.3f, w + 0.4f), Shapes.Glow(Shapes.Hex("#9FD4FF")), "Light band");
                    LampGlows.Add(band.GetComponent<Renderer>());
                }
                Belt(k, Pt("#A9BCCB", 0.6f), plan, y + h, y + h + 0.5f, 0.35f); RoofTop(k, look, plan, y + h + 0.45f, 0.9f, 2, false);
                y += h;
            }
            Sightline.Add(k.Build(t, "Tower body", true, true));
            Shapes.Cylinder(t, V(0, y + 11, 0), V(0.7f, 11, 0.7f), frame, "Spire");
            var beacon = Shapes.Ball(t, V(0, y + 22.5f, 0), 1.4f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Beacon");
            LampGlows.Add(beacon.GetComponent<Renderer>());
            Sign(t.position + V(0, 7.2f, 12.3f), 0, "SKYLINE TOWER", "#1B2133", 9, 1.3f);
            var foot = new Rect(t.position.x - 12.2f, t.position.z - 12.2f, 24.4f, 24.4f);
            Solids.Add(foot);
            Roofs.Add((new Rect(t.position.x - 10, t.position.z - 10, 20, 20), 68));
            Map.Add((foot, Shapes.Hex("#7C5CFF"), 3));
            Pins.Add((new Vector2(t.position.x, t.position.z), Shapes.Hex("#7C5CFF"), "Skyline Tower"));
        }

        void Arena(Rect inner)
        {
            var c = inner.center;
            Look.Ground(root, inner, 0.02f, Look.Concrete(0.35f), "Arena plaza");
            var a = new GameObject("Skyline Arena").transform;
            a.SetParent(root, false);
            a.position = V(c.x, 0, c.y);
            float sx = inner.width - 8, sz = inner.height - 10;
            // An oval hall: tall glass behind steel fins, a white shell leaning out over it, a lit band, a ribbed roof.
            var k = new Kit { Chart = true }; const int Seg = 60;
            var white = Surf.Get("brushed", "#E4E6E8"); var roofing = Sf("corrugated", "#C9CED2"); var steel = Surf.Get("brushed", "#8E969D"); var team = Shapes.Glow(Shapes.Hex("#2D6CDF")); var stone = Sf("ashlar", "#CFC8BA");
            Vector3 O(float turn, float grow, float y) { float r = turn * Mathf.PI * 2; return V(c.x + Mathf.Cos(r) * (sx / 2 + grow), y, c.y + Mathf.Sin(r) * (sz / 2 + grow)); }
            float round = Mathf.PI * (sx + sz) / 2;
            void Loop(Material m, float g0, float y0, float g1, float y1, float v0, float v1)
            {
                for (int i = 0; i < Seg; i++)
                {
                    float t0 = i / (float)Seg, t1 = (i + 1f) / Seg, u0 = t0 * Mathf.Round(round / 3) * 1.5f, u1 = t1 * Mathf.Round(round / 3) * 1.5f;
                    k.Quad(m, O(t0, g0, y0), O(t0, g1, y1), O(t1, g1, y1), O(t1, g0, y0), new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
                }
            }
            Loop(stone, -1.2f, 0, -1.2f, 0.5f, 0, 0.25f); Loop(HallGlass, -1.3f, 0.5f, -1.3f, 7, 0.25f, 3.5f);
            Loop(steel, -1.3f, 6.8f, 0, 7, 0, 0.7f); Loop(white, 0, 7, 0.9f, 10.4f, 0, 1.7f); Loop(team, 0.95f, 10.4f, 0.95f, 11, 0, 0.3f); Loop(white, 0.9f, 11, 0.2f, 12.2f, 0, 0.7f);
            float half = Mathf.Min(sx, sz) / 2;
            for (int i = 0; i < 5; i++) { float g0 = 0.2f - half * i / 5f, g1 = 0.2f - half * (i + 1) / 5f; Loop(roofing, g0, 12.2f + 2.6f * Mathf.Sin(i * Mathf.PI / 10), g1, 12.2f + 2.6f * Mathf.Sin((i + 1) * Mathf.PI / 10), i * 2, i * 2 + 2); }
            for (int i = 0; i < Seg; i++)
            {
                float t = i / (float)Seg; k.Tube(steel, O(t, -0.9f, 0), O(t, 0.1f, 7.1f), 0.11f, 6, false);
                if (i % 3 == 0) for (int n = 0; n < 4; n++) k.Tube(white, O(t, 0.2f - half * n / 5f, 12.3f + 2.6f * Mathf.Sin(n * Mathf.PI / 10)), O(t, 0.2f - half * (n + 1) / 5f, 12.3f + 2.6f * Mathf.Sin((n + 1) * Mathf.PI / 10)), 0.12f, 5, false);
            }
            // The way in: a deep canopy on two legs, a row of doors, ticket posts and planters on the plaza.
            float south = c.y - sz / 2;
            k.Box(white, V(c.x, 5, south - 0.6f), V(13, 0.4f, 4.4f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#EAF2FF")), V(c.x, 4.79f, south - 0.6f), V(11, 0.02f, 3)); k.Box(team, V(c.x, 5, south - 2.82f), V(13, 0.12f, 0.04f));
            foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(c.x + e * 5.8f, 0, south - 2.4f), V(c.x + e * 5.8f, 4.8f, south - 2.4f), 0.16f, 12);
            for (int i = 0; i < 6; i++) { float x = c.x - 3.75f + i * 1.5f; k.Box(Shapes.Mat(Shapes.Hex("#22303C"), 0.95f), V(x, 1.3f, south + 0.75f), V(1.36f, 2.6f, 0.08f)); k.Box(steel, V(x + 0.75f, 1.35f, south + 0.72f), V(0.1f, 2.7f, 0.14f)); k.Tube(steel, V(x + 0.5f, 0.8f, south + 0.62f), V(x + 0.5f, 1.7f, south + 0.62f), 0.02f, 6); }
            foreach (int e in new[] { -1, 1 })
                for (int i = 0; i < 2; i++)
                {
                    var p = V(c.x + e * (9 + i * 4.5f), 0, inner.yMin + 1.8f); k.Block(stone, p, V(2.6f, 0.5f, 1.1f)); k.Box(Pt("#4A3A2C"), p + V(0, 0.5f, 0), V(2.3f, 0.04f, 0.8f));
                    for (int n = 0; n < 3; n++) k.Dome(Pt("#3E6A34", 0.12f), p + V(-0.75f + n * 0.75f, 0.5f, 0), 0.4f, 0.45f, 10, 4);
                }
            Sightline.Add(k.Build(root, "Arena body", true, true));     // laid out in world places, so not under a
            foreach (var (dx, dz) in new[] { (-0.45f, -0.45f), (0.45f, -0.45f), (-0.45f, 0.45f), (0.45f, 0.45f) })
            {
                var at = V(dx * sx, 0, dz * sz);
                Shapes.Box(a, at + V(0, 11, 0), V(0.6f, 22, 0.6f), Pole, "Light mast");
                var head = Shapes.Box(a, at + V(0, 22.4f, 0), V(3.2f, 1.6f, 0.5f), Shapes.Glow(Shapes.Hex("#FFF6E0")), "Floodlights");
                head.transform.localRotation = Quaternion.LookRotation(-at.normalized);
                LampGlows.Add(head.GetComponent<Renderer>());
            }
            Sign(V(c.x, 6.1f, c.y - sz / 2 - 2.85f), 180, "SKYLINE ARENA", "#2D6CDF", 10, 1.5f);
            var foot = new Rect(c.x - sx / 2, c.y - sz / 2, sx, sz);
            Solids.Add(foot);
            Roofs.Add((new Rect(c.x - sx * 0.35f, c.y - sz * 0.35f, sx * 0.7f, sz * 0.7f), 12));
            Map.Add((foot, Shapes.Hex("#2D6CDF"), 3));
            Pins.Add((c, Shapes.Hex("#2D6CDF"), "Skyline Arena"));
        }

        // ---------- The I-5 ----------

        void I5Dressing()
        {
            var lanes = new List<Rect>();
            var edges = new List<Rect>();
            var yellows = new List<Rect>();
            int exitNo = 1;
            foreach (var r in Roads)
            {
                if (!r.Wide) continue;
                var along = Nodes.FindAll(n => (r.Horizontal ? n.H : n.V) == r);
                along.Sort((a, b) => S(r, a.P).CompareTo(S(r, b.P)));
                for (int i = 0; i + 1 < along.Count; i++)
                {
                    // Over an overpass the markings carry straight on across the deck.
                    float s0 = S(r, along[i].P) + (IsOverpass(along[i]) ? 0 : CrossHalf(r, along[i]) + 3), s1 = S(r, along[i + 1].P) - (IsOverpass(along[i + 1]) ? 0 : CrossHalf(r, along[i + 1]) + 3);
                    if (s1 - s0 < 4) continue;
                    // Center barrier, solid edge lines and four dashed lane lines each way.
                    foreach (var (f0, f1) in FlatParts(r, s0, s1))
                    {
                        if (f1 - f0 < 0.5f) continue;
                        Shapes.Box(root, P(r, (f0 + f1) / 2, 0, 0.45f), Size(r, f1 - f0, 0.6f, 0.9f), Jersey, "Barrier");
                        AddGroundMedian(r, f0, f1, 0.3f, Strip(r, f0, f1, 0, 0.7f));
                    }
                    foreach (int side in new[] { -1, 1 })
                    {
                        yellows.Add(Strip(r, s0, s1, side * 0.75f, 0.16f));
                        edges.Add(Strip(r, s0, s1, side * (RingWidth / 2 - 0.5f), 0.2f));
                        foreach (var o in new[] { 3.5f, 6.5f, 9.5f, 12.5f })
                            for (float s = s0; s < s1 - 3; s += 12) lanes.Add(Strip(r, s, s + 3, side * o, 0.15f));
                    }
                    // Tall lights on the barrier.
                    for (float s = s0 + 20; s < s1 - 10; s += 48) if (!Elevated(r, s)) MedianLight(r, s);
                }
                // Green exit gantries ahead of every exit, both ways.
                foreach (var n in along)
                {
                    var cross = r.Horizontal ? n.V : n.H;
                    if (cross.Wide) continue;
                    if (IsOverpass(n)) { exitNo++; continue; }     // flies over: no exit here
                    foreach (int dir in new[] { -1, 1 })
                    {
                        var travel = r.Horizontal ? V(dir, 0, 0) : V(0, 0, dir);
                        float s = S(r, n.P) - dir * (cross.Width / 2 + 34);
                        if (s < r.From + 22 || s > r.To - 22) continue;
                        Gantry(r, s, travel, "EXIT " + exitNo + (dir > 0 ? "A" : "B") + "  " + cross.Name);
                    }
                    exitNo++;
                }
            }
            Stripes(lanes, 0.024f, Stripe, "I-5 lanes");
            Stripes(edges, 0.024f, Stripe, "I-5 edges");
            Stripes(yellows, 0.024f, EdgeYellow, "I-5 center lines");

            // Big I-5 shields at the corners and "to I-5" signs on the avenues north of Loop 1.
            foreach (var (x, z, yaw) in new[] { (RingW - 24f, RingS - 24f, 225f), (RingE + 24f, RingS - 24f, 135f), (RingW - 24f, RingN + 12f, 315f), (RingE + 24f, RingN + 12f, 45f) })
            {
                Shapes.Cylinder(root, V(x, 3, z), V(0.3f, 3, 0.3f), Pole, "Shield post");
                Sign(V(x, 6.6f, z), yaw, "I-5", "#1F4FA3", 3.2f, 2.2f);
                Solids.Add(new Rect(x - 0.3f, z - 0.3f, 0.6f, 0.6f));
            }
            foreach (var ax in Avenues)
            {
                if (ax <= RingW || ax >= RingE) continue;
                var at = V(ax + 7.2f, 0, LoopN + 18);
                Shapes.Cylinder(root, at + V(0, 2.2f, 0), V(0.16f, 2.2f, 0.16f), Pole, "Sign post");
                Sign(at + V(0, 4.8f, 0), 180, "I-5  ·  SKYLINE DOWNTOWN", "#1F6B45", 5.6f, 1.0f);
                Solids.Add(new Rect(at.x - 0.25f, at.z - 0.25f, 0.5f, 0.5f));
            }
        }

        static float S(Road r, Vector3 p) => r.Horizontal ? p.x : p.z;
        static float CrossHalf(Road r, Node n) => (r.Horizontal ? n.V : n.H).Width / 2;
        static Vector3 P(Road r, float s, float off, float y) => r.Horizontal ? V(s, y, r.At + off) : V(r.At + off, y, s);
        static Vector3 Size(Road r, float len, float across, float h) => r.Horizontal ? V(len, h, across) : V(across, h, len);
        static Rect Strip(Road r, float s0, float s1, float off, float width) =>
            r.Horizontal ? new Rect(s0, r.At + off - width / 2, s1 - s0, width) : new Rect(r.At + off - width / 2, s0, width, s1 - s0);

        void MedianLight(Road r, float s)
        {
            var at = P(r, s, 0, 0);
            Shapes.Cylinder(root, at + V(0, 5, 0), V(0.22f, 5, 0.22f), Pole, "Highway light");
            var arm = r.Horizontal ? V(0, 0, 1) : V(1, 0, 0);
            foreach (int side in new[] { -1, 1 })
            {
                Shapes.Box(root, at + V(0, 9.9f, 0) + arm * side * 1.6f, r.Horizontal ? V(0.18f, 0.18f, 3.2f) : V(3.2f, 0.18f, 0.18f), Pole, "Arm");
                var glow = Shapes.Box(root, at + V(0, 9.75f, 0) + arm * side * 3.1f, V(0.7f, 0.12f, 0.7f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
        }

        void Gantry(Road r, float s, Vector3 travel, string text)
        {
            var g = new GameObject("I-5 gantry").transform;
            g.SetParent(root, false);
            float lift = DeckOn(r, s);
            g.position = P(r, s, 0, lift);
            var across = V(travel.z, 0, -travel.x);    // to the right of the drivers
            float half = lift > 0.05f ? RingWidth / 2 - 0.15f : RingWidth / 2 + 0.7f;   // on a deck the posts stand on the rails
            foreach (int side in new[] { -1, 1 })
            {
                var post = g.position + across * side * half;
                Shapes.Box(root, post + V(0, 3.8f, 0), V(0.4f, 7.6f, 0.4f), Pole, "Post");
                if (lift <= 0.05f) Solids.Add(new Rect(post.x - 0.3f, post.z - 0.3f, 0.6f, 0.6f));
            }
            Shapes.Box(root, g.position + V(0, 7.4f, 0), r.Horizontal ? V(0.45f, 0.45f, half * 2 + 0.4f) : V(half * 2 + 0.4f, 0.45f, 0.45f), Pole, "Beam");
            // Over the drivers' own five lanes, facing them.
            float yaw = Quaternion.LookRotation(-travel).eulerAngles.y;
            Sign(g.position + across * 7.75f + V(0, 6.2f, 0) - travel * 0.3f, yaw, text, "#1F6B45", 10.5f, 1.6f);
            Sign(g.position - across * 7.75f + V(0, 6.2f, 0) - travel * 0.3f, yaw, "I-5  ·  SKYLINE DOWNTOWN", "#1F6B45", 9f, 1.3f);
        }

        /// Many flat road markings in one mesh, so the phone draws them in one go.
        void Stripes(List<Rect> rects, float y, Material m, string name)
        {
            if (rects.Count == 0) return;
            var v = new List<Vector3>(rects.Count * 4);
            var uv = new List<Vector2>(rects.Count * 4);
            var n = new List<Vector3>(rects.Count * 4);
            var tri = new List<int>(rects.Count * 6);
            void Add(Rect r)
            {
                int b = v.Count;
                // Markings on an overpass ride up on the deck of the road they run along.
                bool along = r.width >= r.height;
                float Y(float x, float z) { float d = Spans.Count > 0 ? DeckAlong(x, z, along) : 0; return y + d + (d > 0 ? 0.025f : 0); }
                v.Add(V(r.xMin, Y(r.xMin, r.yMin), r.yMin)); v.Add(V(r.xMin, Y(r.xMin, r.yMax), r.yMax)); v.Add(V(r.xMax, Y(r.xMax, r.yMax), r.yMax)); v.Add(V(r.xMax, Y(r.xMax, r.yMin), r.yMin));
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                for (int i = 0; i < 4; i++) n.Add(Vector3.up);
                tri.Add(b); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b); tri.Add(b + 2); tri.Add(b + 3);
            }
            foreach (var r in rects)
            {
                bool lifted = false;
                foreach (var sp in Spans)
                {
                    var a = sp.R.Area; float e0 = sp.Lo, e1 = sp.Hi;
                    var zone = sp.R.Horizontal ? Rect.MinMaxRect(e0, a.yMin - 0.5f, e1, a.yMax + 0.5f) : Rect.MinMaxRect(a.xMin - 0.5f, e0, a.xMax + 0.5f, e1);
                    if (zone.Overlaps(r)) { lifted = true; break; }
                }
                if (!lifted) { Add(r); continue; }
                // Chop long lines into 2 m pieces so they follow the ramps.
                bool alongX = r.width >= r.height;
                float len = alongX ? r.width : r.height;
                int pieces = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
                for (int i = 0; i < pieces; i++)
                {
                    float a0 = len * i / pieces, a1 = len * (i + 1) / pieces;
                    Add(alongX ? Rect.MinMaxRect(r.xMin + a0, r.yMin, r.xMin + a1, r.yMax) : Rect.MinMaxRect(r.xMin, r.yMin + a0, r.xMax, r.yMin + a1));
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetNormals(n); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds(); MeshPack.Early(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
