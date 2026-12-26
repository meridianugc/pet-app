using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Highway build 6, part 1: US 287 and the high valleys behind the front peaks north of Pinecrest.
    ///
    ///   Pinecrest (Elk Street, north end) -> north through the Elk Ridge Tunnel under the front wall
    ///   -> Prairie Ranch's valley -> east past Pine Lake -> Willow Creek -> the Eagle Gap Tunnel
    ///   -> Exit 74 on the beltway's west side (southbound off, southbound on).
    ///
    /// The valleys are basins in the mountains' height field with their floors at the plain's height,
    /// so the roads and towns there are on the ground like Pinecrest's. The peaks the city sees stay
    /// in front of them.
    public partial class Town
    {
        public static readonly Rect PrairieBasin = Rect.MinMaxRect(-1540, 760, -1255, 1120);
        public static readonly Rect PineLakeBasin = Rect.MinMaxRect(-1250, 990, -1000, 1170);
        public static readonly Rect WillowBasin = Rect.MinMaxRect(-1000, 830, -775, 1130);
        public const float US287X = -1270, US287Z = 800, US287ValleyZ = 1000, Exit74Z = 800, Exit74StubX = -460 - DiagOff - 10.4f;
        /// Where the towns meet US 287 at a light: Prairie Ranch on the north leg, Pine Lake and Willow Creek on the valley stretch.
        public const float RanchJctZ = 850, PineJctX = -1130, WillowJctX = -900, JctHalf = 11;
        public static readonly Vector2 PineLakeC = new Vector2(-1130, 1100), PineLakeR = new Vector2(78, 46);

        /// US 287 in driving order: away from Pinecrest (north then east to the beltway), and back.
        public readonly List<Way> US287N = new List<Way>(), US287S = new List<Way>();
        Way us287Mid;
        float elkA, elkB, gapA, gapB;
        int usFirst, usLast;

        void US287Roads()
        {
            ValleyClear.Clear();
            Mtn.AddBasin("Prairie Ranch", PrairieBasin, 0, 90);
            Mtn.AddBasin("Pine Lake", PineLakeBasin, 0, 90);
            Mtn.AddBasin("Willow Creek", WillowBasin, 0, 70);
            // Elk Street carries on north between the A-frames to where the divided highway starts.
            Roads.Add(new Road { Name = "US 287", Horizontal = false, At = US287X, From = PineNorthZ, To = 486, Width = 10 });
            // The three junctions: a short full-width piece of US 287 as a town road, with a light.
            Roads.Add(new Road { Name = "US 287", Horizontal = false, At = US287X, From = RanchJctZ - JctHalf, To = RanchJctZ + JctHalf, Width = 22 });
            Roads.Add(new Road { Name = "US 287", Horizontal = true, At = US287ValleyZ, From = PineJctX - JctHalf, To = PineJctX + JctHalf, Width = 22 });
            Roads.Add(new Road { Name = "US 287", Horizontal = true, At = US287ValleyZ, From = WillowJctX - JctHalf, To = WillowJctX + JctHalf, Width = 22 });
            // Exit 74's stub beside the southbound beltway, and US 287 meeting it.
            int first = Roads.Count;
            Roads.Add(new Road { Name = "Exit 74", Horizontal = false, At = Exit74StubX, From = Exit74Z - 18, To = Exit74Z + 18, Width = 8 });
            Roads.Add(new Road { Name = "US 287", Horizontal = true, At = US287Z, From = -500, To = Exit74StubX, Width = 22 });
            for (int i = first; i < Roads.Count; i++) { var a = Roads[i].Area; beltRoadAreas.Add(new Rect(a.x - 1, a.y - 1, a.width + 2, a.height + 2)); }
            ValleyTownRoads();
            PineLakeRoads();
            PrairieRanchRoads();
            WillowCreekRoads();
            RedMesaRoads(); PrisonGround();
            BayviewRoads();
            SaltwaterRoads();
        }

        void PlanUS287()
        {
            usFirst = Ways.Count;
            // North out of town past Prairie Ranch, a right-hander into the valley, east past Pine Lake and
            // through Willow Creek, then a gentle S down through Eagle Gap to Exit 74.
            float sin40 = Mathf.Sin(40 * Mathf.Deg2Rad), cos40 = Mathf.Cos(40 * Mathf.Deg2Rad);
            const float R1 = 120, xS = -860;
            float l3 = ((US287ValleyZ - US287Z) - 2 * 200 * (1 - cos40)) / sin40;
            float xEnd = xS + 2 * 200 * sin40 + l3 * cos40;
            var mid = new WayPen("US 287", 5, 2, US287X, 486, 0).Go(US287ValleyZ - R1 - 486).Turn(R1, 90).Go(xS - (US287X + R1)).Turn(200, 40).Go(l3).Turn(200, -40).Go(Mathf.Max(0.5f, -500 - xEnd)).Done();
            for (int i = 0; i < mid.P.Count; i++) { var p = mid.P[i]; p.y = 0; mid.P[i] = p; }
            Refit(mid);
            us287Mid = mid;
            elkA = mid.Near(US287X, 506); elkB = mid.Near(US287X, 742);
            gapA = mid.Near(-765, 968); gapB = mid.Near(-506, US287Z);
            // Two cuts, each only along its own stretch, so the open cut of one never digs through the other's
            // tunnel (that took the front ridge down to a low mound over the Elk Ridge Tunnel).
            {
                float sAt = 0; int split = 0; float sSplit = 0;
                for (int i = 1; i < mid.P.Count; i++) { sAt += Vector3.Distance(mid.P[i - 1], mid.P[i]); if (split == 0 && sAt > elkB + 30) { split = i; sSplit = sAt; } }
                Mtn.AddCut("US 287 Elk Ridge", mid.P.GetRange(0, split + 1), 11.5f, elkA, elkB, TubeHalf);
                Mtn.AddCut("US 287 Eagle Gap", mid.P.GetRange(split, mid.P.Count - split), 11.5f, gapA - sSplit, gapB - sSplit, TubeHalf);
            }
            // Both carriageways, cut at the three junctions.
            var gaps = new List<(float a, float b)>();
            foreach (var (x, z) in new[] { (US287X, RanchJctZ), (PineJctX, US287ValleyZ), (WillowJctX, US287ValleyZ) }) { float m = mid.Near(x, z); gaps.Add((m - JctHalf, m + JctHalf)); }
            foreach (bool back in new[] { false, true })
            {
                var c = Carriage("US 287", mid.P, back ? -DiagOff : DiagOff, back);
                // Points of c by the distance along the middle line (c may run backwards).
                var cut = new List<int>();
                foreach (var (a, b) in gaps)
                {
                    var pa = mid.At(a); var pb = mid.At(b);
                    int ia = NearestIndex(c, pa), ib = NearestIndex(c, pb);
                    cut.Add(Mathf.Min(ia, ib)); cut.Add(Mathf.Max(ia, ib));
                }
                cut.Sort();
                var list = back ? US287S : US287N;
                int from = 0;
                for (int k = 0; k <= cut.Count; k += 2)
                {
                    int to = k < cut.Count ? cut[k] : c.P.Count - 1;
                    if (to - from >= 1) list.Add(AddWay(Part(c, from, to)));
                    if (k + 1 < cut.Count) from = cut[k + 1];
                }
            }
            // Exit 74: off and on the southbound (outer) beltway down the west side.
            HalfDiamond("Exit 74", "I-410 Outer Loop", BeltOut2, new Vector2(-460 - DiagOff, Exit74Z), new Vector2(0, -1), BeltDip, 180);
            usLast = Ways.Count;
            // North of the old edge the ground is a no-go area for cars: open it along the road and over the valleys.
            for (int i = usFirst; i < usLast; i++)
            {
                var w = Ways[i];
                for (int j = 0; j < w.P.Count - 1; j += 8)
                {
                    float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
                    for (int q = j; q <= Mathf.Min(j + 8, w.P.Count - 1); q++) { x0 = Mathf.Min(x0, w.P[q].x); z0 = Mathf.Min(z0, w.P[q].z); x1 = Mathf.Max(x1, w.P[q].x); z1 = Mathf.Max(z1, w.P[q].z); }
                    beltRoadAreas.Add(Rect.MinMaxRect(x0 - w.Half - 9, z0 - w.Half - 9, x1 + w.Half + 9, z1 + w.Half + 9));
                }
            }
            foreach (var b in new[] { PrairieBasin, PineLakeBasin, WillowBasin }) beltRoadAreas.Add(Rect.MinMaxRect(b.xMin - 20, b.yMin - 20, b.xMax + 20, b.yMax + 20));
            for (int i = usFirst; i < usLast; i++) Ways[i].OwnPiers = true;
        }

        static int NearestIndex(Way w, Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < w.P.Count; i++) { float d = (w.P[i].x - p.x) * (w.P[i].x - p.x) + (w.P[i].z - p.z) * (w.P[i].z - p.z); if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// The towns' own streets off the three junctions (the buildings come with each place).
        void ValleyTownRoads()
        {
            Roads.Add(new Road { Name = "Ranch Road", Horizontal = true, At = RanchJctZ, From = -1470, To = US287X, Width = 8, Mountain = false });
            Roads.Add(new Road { Name = "Lakeshore Road", Horizontal = false, At = PineJctX, From = US287ValleyZ, To = PineLakeC.y - PineLakeR.y - 8, Width = 8 });
            Roads.Add(new Road { Name = "Willow Creek Drive", Horizontal = false, At = WillowJctX, From = 880, To = 1110, Width = 9 });
        }

        void US287Dressing()
        {
            var holder = new GameObject("US 287").transform;
            holder.SetParent(root, false);
            DrawWays(holder, usFirst, usLast);
            for (int i = usFirst; i < usLast; i++) if (Ways[i].Name.StartsWith("Exit") || Ways[i].Name.StartsWith("I-410")) BeltPiers(holder, Ways[i]);
            Tunnel(holder, us287Mid, elkA, elkB, "ELK RIDGE TUNNEL");
            Tunnel(holder, us287Mid, gapA, gapB, "EAGLE GAP TUNNEL");

            const string Green = "#1F6B45";
            WayPanel Pn(string text, float lat = 0, float? arrow = 0, float width = 9) => new WayPanel { Lat = lat, Width = width, Text = text, Color = Green, Arrow = arrow };
            WayGantry(holder, BeltOut2, BeltOut2.Near(-460 - DiagOff, Exit74Z + 245), Pn("EXIT 74  ·  US 287\nWILLOW CREEK  ·  PINE LAKE", 3.2f, 45, 7.4f), Pn("I-410 SOUTH\nPINECREST  ·  PALM SHORES", -2.5f, 0, 7));
            WayGantry(holder, US287N[0], US287N[0].Near(US287X + DiagOff, 600), Pn("US 287 NORTH\nPRAIRIE RANCH  ·  PINE LAKE  ·  WILLOW CREEK", 0, 0, 9.6f));
            WayGantry(holder, US287S[0], US287S[0].Near(-835, 998), Pn("US 287 SOUTH\nPINECREST  ·  ELK RIDGE TUNNEL", 0, 0, 9));
            GroundSign(V(US287X + 9, 0, PineNorthZ + 20), 0, "US 287 NORTH\nPINE LAKE");
            // Lamps on the open stretches, none in the tunnels (they have their own lights).
            foreach (var w in US287N.Concat(US287S))
            {
                float s0 = 8, s1 = w.Len - 8;
                for (float t = s0; t < s1; t += 66)
                {
                    var p = w.At(t);
                    if (Mtn.InBore(p.x, p.z, out _, out _, 25)) continue;
                    WayLamps(holder, w, t, Mathf.Min(t + 1, s1), 66, 1);
                }
            }
            Color brown = Shapes.Hex("#8C5E3C");
            Pins.Add((new Vector2(Exit74StubX + 14, Exit74Z + 26), Shapes.Hex("#7D4CC2"), "I-410 Exit 74 (US 287)"));
            Pins.Add((new Vector2(US287X + 20, 620), brown, "Elk Ridge Tunnel"));
            Pins.Add((new Vector2(-570, US287Z + 22), brown, "Eagle Gap Tunnel"));
            WayShields.Add(("US 287", new Vector2(-1020, 985)));
            Map.Add((Rect.MinMaxRect(PrairieBasin.xMin + 20, PrairieBasin.yMin + 20, PrairieBasin.xMax, PrairieBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
            Map.Add((Rect.MinMaxRect(PineLakeBasin.xMin, PineLakeBasin.yMin + 10, PineLakeBasin.xMax, PineLakeBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
            Map.Add((Rect.MinMaxRect(WillowBasin.xMin, WillowBasin.yMin + 20, WillowBasin.xMax - 20, WillowBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
        }
    }
}
