using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Highway plan build 4: I-410, the beltway round the whole map, 12 m up all the way.
    ///
    /// It runs clockwise (the Inner Loop) and anticlockwise (the Outer Loop): up the foot of the
    /// mountains at x -497 (jogging east to x -460 past Pinecrest Pass, west of the drag strip),
    /// swinging out to x -360 and along z 2400 north of both airports' long runways, down the east side over Eastgate Blvd,
    /// along z -600 under the Silver Bay cliffs, over the river and Coast Highway, and along
    /// z -440 behind Palm Shores. The world grows north to z 2480 for it.
    ///
    /// On the east side the carriageways split apart (southbound x 1795, northbound x 1856) and
    /// I-10 and I-25 each meet the beltway in a four-level stack:
    ///   ground   Eastgate Blvd, and I-10 / I-25 coming down to it
    ///   8 m      the southbound beltway (it dips to pass under the ramps)
    ///   14.5 m   northbound beltway to the interstate westbound, over the southbound beltway
    ///   21 m     interstate eastbound to the northbound beltway, over everything
    /// plus the two right-hand ramps at 12-14 m. Exit 75 is a diamond onto Palm Freeway.
    public partial class Town
    {
        public Way BeltIn1, BeltIn2, BeltOut1, BeltOut2;
        public readonly List<Way> BeltRamps = new List<Way>();
        int beltFirst, beltLast;
        public const float BeltH = 12, BeltDip = 8, BeltL3 = 14.5f, BeltL4 = 21, BeltSB = 1795, BeltNB = 1856, BeltNorthZ = 2400, BeltJogX = -360, BeltGapX = (BeltSB + BeltNB) / 2;
        public const float Exit75N = -424, Exit75S = -456, BeltSouthZ = -440;
        // Exit 72 (north side) comes down onto North Field Road, which runs down between the two long runways
        // to Cargo Road. That runs east to Circuit Road, down between the F1 circuit and Eastgate Field to Airfield Road. Exit 84 (northbound only: Eastgate Field's
        // fence is right inside the southbound side) comes off onto Eastgate Blvd, carried on north.
        public const float Exit72X = 1130, CargoN = 1000, NorthFieldS = 1420, NorthFieldN = 2270, CargoZ = 1290, CircuitRdX = 1571, Exit84Z = 800;
        // Exit 80 (south side, westbound only: the cliff homes are right outside the eastbound side)
        // comes down onto Seaside Drive, which meets the Coast Highway where I-45 ends.
        public const float Exit80X = 1310, SeasideZ = -520;
        readonly List<Rect> beltRoadAreas = new List<Rect>();
        readonly List<Vector2> beltDots = new List<Vector2>();

        void BeltwayRoads()
        {
            // Exit 75: two short streets across Palm Freeway where the ramps come down.
            Roads.Add(new Road { Name = "Exit 75", Horizontal = true, At = Exit75N, From = FreewayX - 18, To = FreewayX + 18, Width = 8 });
            Roads.Add(new Road { Name = "Exit 75", Horizontal = true, At = Exit75S, From = FreewayX - 18, To = FreewayX + 18, Width = 8 });

            // Exits 72 and 84 and the roads they come down on, out past the old north wall.
            int first = Roads.Count;
            Roads.Add(new Road { Name = "Cargo Road", Horizontal = true, At = CargoZ, From = AirE + 20, To = CircuitRdX, Width = 9 });
            Roads.Add(new Road { Name = "Cargo Road", Horizontal = false, At = CargoN, From = CargoZ, To = NorthFieldS, Width = 9 });
            Roads.Add(new Road { Name = "North Field Road", Horizontal = true, At = NorthFieldS, From = CargoN, To = CircuitRdX, Width = 9 });
            Roads.Add(new Road { Name = "North Field Road", Horizontal = false, At = CircuitRdX, From = NorthFieldS, To = NorthFieldN, Width = 9 });
            Roads.Add(new Road { Name = "North Field Road", Horizontal = true, At = NorthFieldN, From = Exit72X, To = CircuitRdX, Width = 9 });
            Roads.Add(new Road { Name = "North Field Road", Horizontal = false, At = Exit72X, From = NorthFieldN, To = BeltNorthZ + DiagOff + 16, Width = 9 });
            Roads.Add(new Road { Name = "Exit 72", Horizontal = true, At = BeltNorthZ - DiagOff - 10.4f, From = Exit72X - 18, To = Exit72X + 18, Width = 8 });
            Roads.Add(new Road { Name = "Exit 72", Horizontal = true, At = BeltNorthZ + DiagOff + 10.4f, From = Exit72X - 18, To = Exit72X + 18, Width = 8 });
            Roads.Add(new Road { Name = "Circuit Road", Horizontal = false, At = CircuitRdX, From = FieldRoadZ, To = CargoZ, Width = 9 });
            Roads.Add(new Road { Name = "Exit 84", Horizontal = true, At = Exit84Z, From = EastgateX, To = BeltNB + 20, Width = 9 });
            Roads.Add(new Road { Name = "Exit 84", Horizontal = false, At = BeltNB + 10.4f, From = Exit84Z - 18, To = Exit84Z + 18, Width = 8 });
            Roads.Add(new Road { Name = "Seaside Drive", Horizontal = true, At = SeasideZ, From = 1250, To = Exit80X, Width = 9 });
            Roads.Add(new Road { Name = "Seaside Drive", Horizontal = false, At = Exit80X, From = -600 + DiagOff + 10.4f, To = SeasideZ, Width = 9 });
            Roads.Add(new Road { Name = "Exit 80", Horizontal = true, At = -600 + DiagOff + 10.4f, From = Exit80X - 18, To = Exit80X + 18, Width = 8 });
            for (int i = first; i < Roads.Count; i++) { var a = Roads[i].Area; beltRoadAreas.Add(new Rect(a.x - 1, a.y - 1, a.width + 2, a.height + 2)); }
            // Airfield Road's west end and Eastgate Boulevard's north end (FieldRoads makes the roads), with their corners cut round.
            beltRoadAreas.Add(Rect.MinMaxRect(CircuitRdX - 6, FieldRoadZ - 6, 1601, FieldRoadZ + 6)); beltRoadAreas.Add(Rect.MinMaxRect(CircuitRdX, FieldRoadZ, 1586, FieldZ0 - 0.5f));
            beltRoadAreas.Add(Rect.MinMaxRect(EastgateX - 7, FieldRoadZ - 11, EastgateX + 7, Exit84Z + 1)); beltRoadAreas.Add(Rect.MinMaxRect(EastgateX - 17, FieldRoadZ, EastgateX, FieldRoadZ + 17));
        }

        /// Out past the old north wall the land is a no-go area for cars: open it up along the new roads.
        void OpenBeltRoads()
        {
            // Only the big no-go areas are cut, but every piece left of one is cut by the next road too.
            var pieces = new List<Rect>(); var open = new List<Rect>(beltRoadAreas); open.AddRange(NorthfieldOpen);
            for (int i = Solids.Count - 1; i >= 0; i--)
                if (Solids[i].width * Solids[i].height >= 6000 && open.Exists(h => h.Overlaps(Solids[i]))) { pieces.Add(Solids[i]); limits.Remove(Solids[i]); Solids.RemoveAt(i); }
            foreach (var h in open)
            {
                var next = new List<Rect>();
                foreach (var s in pieces)
                {
                    if (!s.Overlaps(h)) { next.Add(s); continue; }
                    float x0 = Mathf.Max(s.xMin, h.xMin), x1 = Mathf.Min(s.xMax, h.xMax);
                    if (h.xMin > s.xMin) next.Add(Rect.MinMaxRect(s.xMin, s.yMin, h.xMin, s.yMax));
                    if (h.xMax < s.xMax) next.Add(Rect.MinMaxRect(h.xMax, s.yMin, s.xMax, s.yMax));
                    if (h.yMin > s.yMin) next.Add(Rect.MinMaxRect(x0, s.yMin, x1, h.yMin));
                    if (h.yMax < s.yMax) next.Add(Rect.MinMaxRect(x0, h.yMax, x1, s.yMax));
                }
                pieces = next;
            }
            foreach (var s in pieces) Limit(s);
        }

        public bool NearBeltRoad(float x, float z, float pad)
        {
            foreach (var r in beltRoadAreas) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            return false;
        }

        /// One carriageway's half of a diamond exit: an off-ramp that peels right and comes down
        /// beside the beltway to a short street across the crossing road, and an on-ramp from that
        /// street's far end back up. cc = the carriageway's middle at the crossing, a = which way it runs.
        void HalfDiamond(string exit, string loop, Way parent, Vector2 cc, Vector2 a, float h, float len, float hOn = -1)
        {
            var r = new Vector2(a.y, -a.x);
            float yaw = Mathf.Atan2(a.x, a.y) * Mathf.Rad2Deg, sh = 10.4f - 1.5f;
            Vector2 P(float u, float v) => cc + a * u + r * v;
            var s0 = P(-(len + 60), 1.5f);
            var off = new WayPen(exit, 3.5f, 1, s0.x, s0.y, yaw).Go(3).Shift(sh, 45).Go(len).Done();
            Vector2 k1 = P(-(len + 12), 10.4f), k2 = P(-30, 10.4f);
            Prof(off, h, 0, (k1.x, k1.y, h), (k2.x, k2.y, 0));
            Follow(off, parent, 45, false); BeltRamps.Add(AddWay(Refit(off)));
            var s1 = P(12, 10.4f);
            var on = new WayPen(loop, 3.5f, 1, s1.x, s1.y, yaw).Go(len - 40).Shift(-sh, 45).Go(20).Done();
            Vector2 k3 = P(30, 10.4f), k4 = P(len - 28, 10.4f);
            if (hOn < 0) hOn = h;
            Prof(on, 0, hOn, (k3.x, k3.y, 0), (k4.x, k4.y, hOn));
            Follow(on, parent, 45, true); BeltRamps.Add(AddWay(Refit(on)));
            // Out past the old wall the ground is a no-go area: open it under the low ends of both ramps.
            foreach (var w in new[] { off, on })
            {
                float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
                foreach (var q in w.P) if (q.y < 7) { x0 = Mathf.Min(x0, q.x); z0 = Mathf.Min(z0, q.z); x1 = Mathf.Max(x1, q.x); z1 = Mathf.Max(z1, q.z); }
                if (x1 > x0 || z1 > z0) beltRoadAreas.Add(Rect.MinMaxRect(x0 - 6, z0 - 6, x1 + 6, z1 + 6));
            }
        }

        /// The ring's middle line, clockwise from the west side at z -200; e = its east side's x.
        static List<Vector3> BeltMid(float e, float rNE, float rSE) => FilletLine(new[] {
                new Vector2(-497, -200), new Vector2(-497, 380), new Vector2(-460, 470), new Vector2(-460, 1340), new Vector2(BeltJogX, 1700), new Vector2(BeltJogX, BeltNorthZ), new Vector2(e, BeltNorthZ),
                new Vector2(e, -600), new Vector2(930, -600), new Vector2(790, BeltSouthZ), new Vector2(-497, BeltSouthZ), new Vector2(-497, -200) },
            new[] { 200f, 200f, 400f, 400f, 300f, rNE, rSE, 150f, 150f, 120f });

        /// Ring height: 12 m, 15 m from the river to past the cliff tunnels, and on the southbound
        /// side a dip to 8 m where the stack ramps cross over it.
        static float BeltY(Vector3 p, bool inner)
        {
            float y = BeltH;
            if (p.z < -380 && p.x > 660 && p.x < 1350) y += 3 * Mathf.Min(Ease((p.x - 660) / 100, 0.25f), Ease((1350 - p.x) / 100, 0.25f));
            // Both sides dip on the west side too, where I-10 West flies over at 16 m.
            if (p.x < -480 && Mathf.Abs(p.z - I10WZ) < 125)
            {
                float d = Mathf.Abs(p.z - I10WZ);
                y = Mathf.Min(y, BeltDip + (BeltH - BeltDip) * (d > 20 ? Ease((d - 20) / 105, 0.25f) : 0));
            }
            // And down the north-west side where Exit 74 (US 287) comes off, so its ramps stay gentle.
            if (p.x < -440 && p.z > 460 && Mathf.Abs(p.z - Exit74Z) < 335)
            {
                float d = Mathf.Abs(p.z - Exit74Z);
                y = Mathf.Min(y, BeltDip + (BeltH - BeltDip) * (d > 230 ? Ease((d - 230) / 105, 0.25f) : 0));
            }
            if (inner && Mathf.Abs(p.x - (BeltSB + DiagOff)) < 1)
                foreach (float zc in new[] { -148f, 371.6f })
                {
                    float d = Mathf.Abs(p.z - zc);
                    if (d < 125) y = Mathf.Min(y, BeltDip + (BeltH - BeltDip) * (d > 20 ? Ease((d - 20) / 105, 0.25f) : 0));
                }
            return y;
        }

        void PlanBeltway()
        {
            beltFirst = Ways.Count;
            // Kept clear of piers: the Coast Highway bridge and the river walls, the cliff tunnels and
            // lookouts under the south side, the pass and the logging road at the mountain foot.
            PierKeepOut.Add(Rect.MinMaxRect(757, -567, 881, -553));
            PierKeepOut.Add(Rect.MinMaxRect(756.5f, -700, 759.5f, -380));
            PierKeepOut.Add(Rect.MinMaxRect(878.5f, -700, 881.5f, -380));
            foreach (var (a, b) in new[] { (955f, 1005f), (1125f, 1175f), (1040f, 1080f), (1190f, 1230f) }) PierKeepOut.Add(Rect.MinMaxRect(a, -616, b, -578));
            PierKeepOut.Add(Rect.MinMaxRect(-520, 390, -440, 410));
            PierKeepOut.Add(Rect.MinMaxRect(-520, -168, -480, -148));

            // ----- The ring: one middle line per carriageway, since the east side splits them apart.
            var mi = BeltMid(BeltSB + DiagOff, 270, 150);
            var mo = BeltMid(BeltNB - DiagOff, 320, 200);
            for (int i = 0; i < mi.Count; i++) { var p = mi[i]; p.y = BeltY(p, true); mi[i] = p; }
            for (int i = 0; i < mo.Count; i++) { var p = mo[i]; p.y = BeltY(p, false); mo[i] = p; }
            var inner = Carriage("I-410 Inner Loop", mi, DiagOff, false);
            var outer = Carriage("I-410 Outer Loop", mo, -DiagOff, true);
            for (int i = 0; i < inner.P.Count; i += 10) beltDots.Add(new Vector2(inner.P[i].x, inner.P[i].z));
            for (int i = 0; i < outer.P.Count; i += 10) beltDots.Add(new Vector2(outer.P[i].x, outer.P[i].z));
            // Each loop in two halves (a Way needs two ends), split on the north side.
            int ci = NearIndex(inner, 600, BeltNorthZ), co = NearIndex(outer, 600, BeltNorthZ);
            BeltIn1 = AddWay(Part(inner, 0, ci)); BeltIn2 = AddWay(Part(inner, ci, inner.P.Count - 1));
            BeltOut1 = AddWay(Part(outer, 0, co)); BeltOut2 = AddWay(Part(outer, co, outer.P.Count - 1));
            var SB = BeltIn2; var NB = BeltOut1;

            // ----- The two stacks.
            BeltStack("I-10", I10E3, I10W1, -146, -134, 1556, 1560, 1, SB, NB);   // ends before I-10 West slides in under the top deck
            BeltStack("I-25", I25N, I25S, I25EastZ - DiagOff, I25EastZ + DiagOff, 1556, 1560, 25, SB, NB);

            // ----- Exit 75, Palm Freeway: off and on both ways, beside the beltway.
            float zi = BeltSouthZ + DiagOff, zo = BeltSouthZ - DiagOff;
            {
                var w = new WayPen("Exit 75", 3.5f, 1, 640, zi + 1.5f, 270).Go(3).Shift(Exit75N - (zi + 1.5f), 45).Go(280).Done();
                Prof(w, BeltH, 0, (592, Exit75N, BeltH), (330, Exit75N, 0));
                Follow(w, SB, 45, false); BeltRamps.Add(AddWay(Refit(w)));
            }
            {
                var w = new WayPen("I-410 Inner Loop", 3.5f, 1, FreewayX - 12, Exit75N, 270).Go(240).Shift(-(Exit75N - (zi + 1.5f)), 45).Go(20).Done();
                Prof(w, 0, BeltH, (270, Exit75N, 0), (48, Exit75N, BeltH));
                Follow(w, SB, 45, true); BeltRamps.Add(AddWay(Refit(w)));
            }
            {
                var w = new WayPen("Exit 75", 3.5f, 1, -40, zo - 1.5f, 90).Go(3).Shift(-(Exit75S - (zo - 1.5f)), 45).Go(280).Done();
                Prof(w, BeltH, 0, (8, Exit75S, BeltH), (270, Exit75S, 0));
                Follow(w, NB, 45, false); BeltRamps.Add(AddWay(Refit(w)));
            }
            {
                var w = new WayPen("I-410 Outer Loop", 3.5f, 1, FreewayX + 12, Exit75S, 90).Go(240).Shift(Exit75S - (zo - 1.5f), 45).Go(20).Done();
                Prof(w, 0, BeltH, (330, Exit75S, 0), (552, Exit75S, BeltH));
                Follow(w, NB, 45, true); BeltRamps.Add(AddWay(Refit(w)));
            }
            // ----- Exit 72, Cargo Road (north side), and Exit 84, Circuit Road (east side).
            HalfDiamond("Exit 72", "I-410 Inner Loop", SB, new Vector2(Exit72X, BeltNorthZ - DiagOff), new Vector2(1, 0), BeltH, 280);
            HalfDiamond("Exit 72", "I-410 Outer Loop", NB, new Vector2(Exit72X, BeltNorthZ + DiagOff), new Vector2(-1, 0), BeltH, 280);
            HalfDiamond("Exit 84", "I-410 Outer Loop", NB, new Vector2(BeltNB, Exit84Z), new Vector2(0, 1), BeltH, 215);
            HalfDiamond("Exit 80", "I-410 Inner Loop", SB, new Vector2(Exit80X, -600 + DiagOff), new Vector2(-1, 0), BeltH, 280, BeltH + 3);
            foreach (var w in Ways.GetRange(beltFirst, Ways.Count - beltFirst)) w.OwnPiers = true;
            beltLast = Ways.Count;
        }

        /// A four-level stack where an interstate from the west (eastbound at ze, westbound at zw)
        /// meets the east side of the beltway. xdiv: where the ramps leave it; xm: where they rejoin it.
        void BeltStack(string I, Way EB, Way WB, float ze, float zw, float xdiv, float xm, float goEnd, Way SB, Way NB)
        {
            float gx = BeltGapX;
            float yE = EB.At(EB.Near(xdiv, ze)).y;
            // Eastbound to northbound: off to the right, up to 21 m, left over the southbound beltway
            // into the gap, down, and into the northbound beltway from the left.
            float zr = ze - 1.5f - 16;
            // Start in the right lane of the interstate where it really is at xdiv (I-10 East is still sliding 6 m south there).
            float z0 = Mathf.Max(ze - 1.5f, EB.At(EB.Near(xdiv, ze)).z - 2.5f);
            var m2 = new WayPen(I + " to I-410 North", 3.5f, 1, xdiv, z0, 90).Go(2).Shift(16 + z0 - (ze - 1.5f), 60).Go(gx - 100 - (xdiv + 62)).Turn(100, -90)
                .Go(40).Shift(1853.5f - gx, 140).Go(30).Done();
            float zN = zr + 100;
            Prof(m2, yE, BeltH, (xdiv + 63, zr, yE), (1784, ze + 7, BeltL4), (1800, zr + 30, BeltL4), (gx + 5, zN + 125, BeltH));
            Follow(m2, EB, 65, false); Follow(m2, NB, 40, true);
            // Eastbound to southbound: splits off it to the right and swings down onto the southbound beltway.
            int si = NearIndex(m2, xdiv + 63, zr); var a = m2.P[si];
            float ya = a.y, yb = m2.At(m2.Near(a.x + 42, zr)).y;
            var m1 = new WayPen(I + " to I-410 South", 3.5f, 1, a.x, a.z, 90).Go(3).Shift(8, 40).Go(1786.5f - 120 - (a.x + 43)).Turn(120, 90).Shift(-7, 50).Go(15).Done();
            Prof(m1, ya, BeltH, (a.x + 42, zr - 8, yb));
            Follow(m1, m2, 45, false); Follow(m1, SB, 40, true);
            // Northbound to westbound: off to the left into the gap, up to 14.5 m, left over the
            // southbound beltway, and into the westbound interstate from the right.
            float zt = zw + 14 - 100;
            float wz = WB.At(WB.Near(xm + 25, zw)).z + 1.5f;
            var m4 = new WayPen("I-410 to " + I + " West", 3.5f, 1, 1854.5f, zt - 150, 0).Go(5).Shift(-(1854.5f - gx), 110).Go(35).Turn(100, -90)
                .Go(gx - 100 - (xm + 85)).Shift(-(zw + 14 - wz), 60).Go(goEnd).Done();
            float yW = WB.At(WB.Near(xm, zw)).y;
            Prof(m4, BeltH, yW, (1854, zt - 125, BeltH), (gx, zt, BeltL3), (1790, zw - 12, BeltL3), (xm + 75, zw, yW));
            Follow(m4, NB, 40, false); Follow(m4, WB, 60, true);
            // Southbound to westbound: off to the right, round to the west, and into that ramp from the right.
            float zs = zw + 101;
            var m3 = new WayPen("I-410 to " + I + " West", 3.5f, 1, 1793.5f, zs + 50, 180).Go(5).Shift(8, 45).Turn(80, 90).Go(5).Shift(-7, 45).Go(10).Done();
            var e3 = m3.P[m3.P.Count - 1];
            Prof(m3, BeltH, m4.At(m4.Near(e3.x, e3.z)).y, (1793.5f, zs, BeltH));
            Follow(m3, SB, 40, false); Follow(m3, m4, 120, true);
            foreach (var w in new[] { m2, m1, m4, m3 }) BeltRamps.Add(AddWay(Refit(w)));
        }

        // ---------- Helpers ----------

        static int NearIndex(Way w, float x, float z)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < w.P.Count; i++) { float d = (w.P[i].x - x) * (w.P[i].x - x) + (w.P[i].z - z) * (w.P[i].z - z); if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// Points a..b of a way as a way of its own.
        static Way Part(Way w, int a, int b)
        {
            var o = new Way { Name = w.Name, Half = w.Half, Lanes = w.Lanes };
            for (int i = a; i <= b; i++) o.P.Add(w.P[i]);
            return Refit(o);
        }

        /// Distances along and the route-graph stand-in again, after the heights change.
        static Way Refit(Way w)
        {
            w.S.Clear(); w.S.Add(0);
            for (int i = 1; i < w.P.Count; i++) w.S.Add(w.S[i - 1] + (w.P[i] - w.P[i - 1]).magnitude);
            w.Finish();
            return w;
        }

        /// Heights from y0 at the start through keys (each at the point nearest it, in order) to y1
        /// at the end, eased between keys so the grade never jumps.
        static void Prof(Way w, float y0, float y1, params (float x, float z, float y)[] keys)
        {
            var S = new float[w.P.Count];
            for (int i = 1; i < S.Length; i++) S[i] = S[i - 1] + new Vector2(w.P[i].x - w.P[i - 1].x, w.P[i].z - w.P[i - 1].z).magnitude;
            var k = new List<(float s, float y)> { (0, y0) };
            int last = 0;
            foreach (var (x, z, y) in keys)
            {
                int best = last; float bd = float.MaxValue;
                for (int i = last; i < w.P.Count; i++) { float d = (w.P[i].x - x) * (w.P[i].x - x) + (w.P[i].z - z) * (w.P[i].z - z); if (d < bd) { bd = d; best = i; } }
                last = best; k.Add((S[best], y));
            }
            k.Add((S[S.Length - 1], y1));
            for (int i = 0; i < w.P.Count; i++)
            {
                float s = S[i], y = k[k.Count - 1].y;
                for (int j = 0; j + 1 < k.Count; j++)
                    if (s <= k[j + 1].s) { y = Mathf.Lerp(k[j].y, k[j + 1].y, Ease((s - k[j].s) / Mathf.Max(k[j + 1].s - k[j].s, 0.01f), 0.25f)); break; }
                var p = w.P[i]; p.y = y < 0.03f ? 0 : y; w.P[i] = p;
            }
        }

        /// The first (or last) 'len' metres take the height of the road they leave (or join), so the
        /// two surfaces agree wherever they overlap.
        static void Follow(Way w, Way parent, float len, bool atEnd)
        {
            float total = 0; var S = new float[w.P.Count];
            for (int i = 1; i < S.Length; i++) S[i] = total += new Vector2(w.P[i].x - w.P[i - 1].x, w.P[i].z - w.P[i - 1].z).magnitude;
            for (int i = 0; i < w.P.Count; i++)
            {
                float d = atEnd ? total - S[i] : S[i];
                if (d > len) continue;
                var p = w.P[i];
                float py = parent.At(parent.Near(p.x, p.z)).y;
                float t = d < len * 0.6f ? 1 : 1 - Ease((d - len * 0.6f) / (len * 0.4f), 0.25f);
                p.y = Mathf.Lerp(p.y, py, t); w.P[i] = p;
            }
        }

        /// Close to the beltway (for keeping the far hills and trees out from under it).
        public bool NearBelt(float x, float z, float pad)
        {
            var q = new Vector2(x, z);
            foreach (var d in beltDots) if ((d - q).sqrMagnitude < (pad + 16) * (pad + 16)) return true;
            return false;
        }

        // ---------- Building it ----------

        void BeltwayDressing()
        {
            var holder = new GameObject("I-410").transform;
            holder.SetParent(root, false);
            OpenBeltRoads();
            DrawWays(holder, beltFirst, beltLast);
            for (int i = beltFirst; i < beltLast; i++) BeltPiers(holder, Ways[i]);

            const string Green = "#1F6B45";
            WayPanel Pn(string text, float lat = 0, float? arrow = 0, float width = 9) => new WayPanel { Lat = lat, Width = width, Text = text, Color = Green, Arrow = arrow };
            float N(Way w, float x, float z) => w.Near(x, z);
            // Leaving I-10 and I-25 eastbound.
            WayGantry(holder, I10E2, N(I10E2, 1470, I10BayZ), Pn("I-10 EAST\nEASTGATE BLVD", -2.5f, 0, 7), Pn("EXIT 22  ·  I-410\nNORTH  ·  SOUTH", 3.2f, 45, 7));
            WayGantry(holder, I25N, N(I25N, 1470, I25EastZ - DiagOff), Pn("I-25 EAST\nEASTGATE BLVD", -2.5f, 0, 7), Pn("EXIT 99  ·  I-410\nNORTH  ·  SOUTH", 3.2f, 45, 7));
            // On the beltway.
            WayGantry(holder, BeltIn2, N(BeltIn2, BeltSB, 120), Pn("EXIT 82  ·  I-10 WEST\nSILVER BAY  ·  MAPLE CITY", 3.2f, 45, 7), Pn("I-410 SOUTH\nPALM SHORES", -2.5f, 0, 7));
            WayGantry(holder, BeltIn2, N(BeltIn2, BeltSB, 640), Pn("EXIT 84  ·  I-25 SOUTH\nDOWNTOWN  ·  WILLOW", 3.2f, 45, 7), Pn("I-410 SOUTH\nI-10", -2.5f, 0, 7));
            WayGantry(holder, BeltOut1, N(BeltOut1, BeltNB, -420), Pn("EXIT 82  ·  I-10 WEST\nSILVER BAY  ·  MAPLE CITY", -3.2f, -45, 7), Pn("I-410 NORTH\nI-25  ·  AIRPORT", 2.5f, 0, 7));
            WayGantry(holder, BeltOut1, N(BeltOut1, BeltNB, 100), Pn("EXIT 84  ·  I-25 SOUTH\nDOWNTOWN  ·  WILLOW", -3.2f, -45, 7), Pn("I-410 NORTH\nAIRPORT  ·  PINECREST", 2.5f, 0, 7));
            WayGantry(holder, BeltIn2, N(BeltIn2, 900, BeltSouthZ + DiagOff), Pn("EXIT 75  ·  PALM FREEWAY\nPALM SHORES  ·  I-35", 3.2f, 45, 7), Pn("I-410 WEST\nPINECREST", -2.5f, 0, 7));
            WayGantry(holder, BeltOut1, N(BeltOut1, -200, BeltSouthZ - DiagOff), Pn("EXIT 75  ·  PALM FREEWAY\nPALM SHORES  ·  I-35", 3.2f, 45, 7), Pn("I-410 EAST\nSILVER BAY", -2.5f, 0, 7));
            WayGantry(holder, BeltIn1, N(BeltIn1, 200, BeltNorthZ - DiagOff), Pn("I-410 EAST\nSILVER BAY  ·  I-10  ·  I-25"));
            WayGantry(holder, BeltOut2, N(BeltOut2, 1000, BeltNorthZ + DiagOff), Pn("I-410 WEST\nPINECREST  ·  PALM SHORES"));
            WayGantry(holder, BeltIn1, N(BeltIn1, 650, BeltNorthZ - DiagOff), Pn("EXIT 72  ·  NORTH FIELD RD\nBOTH AIRPORTS", 3.2f, 45, 7), Pn("I-410 EAST\nSILVER BAY", -2.5f, 0, 7));
            WayGantry(holder, BeltOut1, N(BeltOut1, 1520, BeltNorthZ + DiagOff), Pn("EXIT 72  ·  NORTH FIELD RD\nBOTH AIRPORTS", 3.2f, 45, 7), Pn("I-410 WEST\nPINECREST", -2.5f, 0, 7));

            // Lamps, but none high where planes come in over it: west of Maple International's runways, and at both far ends of the long ones.
            foreach (var w in new[] { BeltIn1, BeltIn2, BeltOut1, BeltOut2 })
            {
                float from = -1;
                for (float s = 40; s < w.Len - 40; s += 6)
                {
                    var p = w.At(s); bool ok = !(p.x < -150 && p.z > 1150 && p.z < 1700) && !(p.x > 1700 && Mathf.Abs(p.z - LongZ) < 150) && !(p.z > 2200 && Mathf.Abs(p.x - FieldRunX) < 170);
                    if (ok && from < 0) from = s;
                    if ((!ok || s + 6 >= w.Len - 40) && from >= 0) { WayLamps(holder, w, from, s, 72, -1); from = -1; }
                }
            }

            Color c = Shapes.Hex("#7D4CC2");
            Pins.Add((new Vector2(FreewayX + 14, Exit75N + 8), c, "I-410 Exit 75 (Palm Freeway)"));
            Pins.Add((new Vector2(Exit72X + 14, NorthFieldN + 8), c, "I-410 Exit 72 (North Field Road)"));
            Pins.Add((new Vector2(BeltNB + 14, Exit84Z + 8), c, "I-410 Exit 84 (Eastgate Blvd, northbound)"));
            Pins.Add((new Vector2(Exit80X + 14, SeasideZ - 8), c, "I-410 Exit 80 (Seaside Dr, westbound)"));
            Pins.Add((new Vector2(BeltGapX, -140), c, "I-10 / I-410 stack"));
            Pins.Add((new Vector2(BeltGapX, I25EastZ), c, "I-25 / I-410 stack"));
            foreach (var (x, z) in new[] { (-497f, 0f), (-460f, 900f), (BeltJogX, 1950f), (300f, BeltNorthZ), (1200f, BeltNorthZ), (BeltNB, 1700f), (BeltNB, 800f), (1300f, -600f), (-100f, BeltSouthZ) })
                WayShields.Add(("I-410", new Vector2(x, z)));
        }

        /// Piers under the beltway and its ramps: like WayPiers, but standing on the open land
        /// outside the walls too (the big no-go areas out there are only for driving).
        void BeltPiers(Transform holder, Way w)
        {
            var k = new Kit();
            float last = -99;
            for (float s = 2; s < w.Len; s += 2)
            {
                if (s - last < 22) continue;
                var p = w.At(s);
                if (p.y < 4.2f || Covered(w, p, p.y, 0, true)) continue;
                bool busy = false;
                foreach (var h in WaysAt(p.x, p.z, 1.6f, hitsA)) if (h.H < p.y - 1) busy = true;
                var q = new Vector2(p.x, p.z);
                foreach (var r in Roads) if (new Rect(r.Area.x - 1.4f, r.Area.y - 1.4f, r.Area.width + 2.8f, r.Area.height + 2.8f).Contains(q) && DeckOn(r, S(r, p)) < p.y - 1) { busy = true; break; }
                if (!busy) foreach (var r in Solids) if (r.width * r.height < 6000 && r.Contains(q)) { busy = true; break; }
                if (!busy) foreach (var r in PierKeepOut) if (r.Contains(q)) { busy = true; break; }
                if (busy) continue;
                last = s;
                var foot = new Vector3(p.x, 0, p.z);
                float top = p.y - 1.15f, yaw = Quaternion.LookRotation(w.Dir(s)).eulerAngles.y;
                k.Cyl(DeckSide, foot, 0.85f, top - 0.9f, 14, false);
                k.Cyl(Footing, foot, 1.5f, 0.22f, 14);
                k.Box(DeckSide, foot + Vector3.up * (top - 0.45f), new Vector3(w.Half * 1.6f, 0.9f, 1.5f), yaw, 0.5f, true, true);
                pierRects.Add(new Rect(p.x - 0.95f, p.z - 0.95f, 1.9f, 1.9f));
            }
            k.Build(holder, "Piers", true, true);
        }
    }
}
