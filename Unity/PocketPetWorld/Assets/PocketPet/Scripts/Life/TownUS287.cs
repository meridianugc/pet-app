using System.Collections.Generic;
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
        public static readonly Rect PrairieBasin = Rect.MinMaxRect(-1540, 770, -1215, 1130);
        public static readonly Rect PineLakeBasin = Rect.MinMaxRect(-1185, 885, -885, 1165);
        public static readonly Rect WillowBasin = Rect.MinMaxRect(-870, 770, -625, 1010);
        public const float US287X = -1270, US287Z = 820, Exit74Z = 820, Exit74StubX = -460 - DiagOff - 10.4f;
        public static readonly Vector2 PineLakeC = new Vector2(-1035, 1065), PineLakeR = new Vector2(78, 50);

        public Way US287N, US287S;   // northbound/eastbound (away from Pinecrest) and back
        Way us287Mid;
        float elkA, elkB, gapA, gapB;
        int usFirst, usLast;

        void US287Roads()
        {
            Mtn.AddBasin("Prairie Ranch", PrairieBasin, 0, 95);
            Mtn.AddBasin("Pine Lake", PineLakeBasin, 0, 95);
            Mtn.AddBasin("Willow Creek", WillowBasin, 0, 90);
            // Elk Street carries on north between the A-frames to where the divided highway starts.
            Roads.Add(new Road { Name = "US 287", Horizontal = false, At = US287X, From = PineNorthZ, To = 486, Width = 10 });
            // Exit 74's stub beside the southbound beltway, and US 287 meeting it.
            int first = Roads.Count;
            Roads.Add(new Road { Name = "Exit 74", Horizontal = false, At = Exit74StubX, From = Exit74Z - 18, To = Exit74Z + 18, Width = 8 });
            Roads.Add(new Road { Name = "US 287", Horizontal = true, At = US287Z, From = -500, To = Exit74StubX, Width = 10 });
            for (int i = first; i < Roads.Count; i++) { var a = Roads[i].Area; beltRoadAreas.Add(new Rect(a.x - 1, a.y - 1, a.width + 2, a.height + 2)); }
        }

        void PlanUS287()
        {
            usFirst = Ways.Count;
            // North out of town, a wide right-hander into the valley, east along it, then a gentle S down to Exit 74.
            float drop = (950 - US287Z) - 2 * 200 * (1 - Mathf.Cos(40 * Mathf.Deg2Rad));
            float l3 = drop / Mathf.Sin(40 * Mathf.Deg2Rad);
            float xS = -830 + 2 * 200 * Mathf.Sin(40 * Mathf.Deg2Rad) + l3 * Mathf.Cos(40 * Mathf.Deg2Rad);
            var mid = new WayPen("US 287", 5, 2, US287X, 486, 0).Go(750 - 486).Turn(200, 90).Go(240).Turn(200, 40).Go(l3).Turn(200, -40).Go(Mathf.Max(0.5f, -500 - xS)).Done();
            for (int i = 0; i < mid.P.Count; i++) { var p = mid.P[i]; p.y = 0; mid.P[i] = p; }
            mid.Finish();
            us287Mid = mid;
            elkA = mid.Near(US287X, 506); elkB = mid.Near(US287X, 742);
            gapA = mid.Near(-612, US287Z + 6); gapB = mid.Near(-540, US287Z);
            US287N = AddWay(Carriage("US 287", mid.P, DiagOff, false));
            US287S = AddWay(Carriage("US 287", mid.P, -DiagOff, true));
            Mtn.AddCut("US 287 Elk Ridge", mid.P, 11.5f, elkA, elkB, TubeHalf);
            Mtn.AddCut("US 287 Eagle Gap", mid.P, 11.5f, gapA, gapB, TubeHalf);
            // Exit 74: off and on the southbound (outer) beltway down the west side.
            HalfDiamond("Exit 74", "I-410 Outer Loop", BeltOut2, new Vector2(-460 - DiagOff, Exit74Z), new Vector2(0, -1), BeltH, 150);
            usLast = Ways.Count;
            for (int i = usFirst; i < usLast; i++) Ways[i].OwnPiers = true;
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
            WayGantry(holder, BeltOut2, BeltOut2.Near(-460 - DiagOff, Exit74Z + 205), Pn("EXIT 74  ·  US 287\nWILLOW CREEK  ·  PINE LAKE", 3.2f, 45, 7.4f), Pn("I-410 SOUTH\nPINECREST  ·  PALM SHORES", -2.5f, 0, 7));
            WayGantry(holder, US287N, US287N.Near(US287X + DiagOff, 600), Pn("US 287 NORTH\nPRAIRIE RANCH  ·  PINE LAKE  ·  WILLOW CREEK", 0, 0, 9.6f));
            WayGantry(holder, US287S, US287S.Near(-700, US287Z - 20), Pn("US 287 SOUTH\nPINECREST  ·  ELK RIDGE TUNNEL", 0, 0, 9));
            GroundSign(V(US287X + 9, 0, PineNorthZ + 20), 0, "US 287 NORTH\nPINE LAKE");
            foreach (var w in new[] { US287N, US287S })
            {
                // Lamps on the open stretches, none in the tunnels (they have their own lights).
                float a1 = w.Near(US287X, 506), b1 = w.Near(US287X, 742), a2 = w.Near(-612, US287Z), b2 = w.Near(-540, US287Z);
                var cuts = new List<float> { a1, b1, a2, b2 }; cuts.Sort();
                WayLamps(holder, w, 10, cuts[0] - 25, 66, 1);
                WayLamps(holder, w, cuts[1] + 25, cuts[2] - 25, 66, 1);
                WayLamps(holder, w, cuts[3] + 25, w.Len - 8, 66, 1);
            }
            Color brown = Shapes.Hex("#8C5E3C");
            Pins.Add((new Vector2(Exit74StubX + 14, Exit74Z + 26), Shapes.Hex("#7D4CC2"), "I-410 Exit 74 (US 287)"));
            Pins.Add((new Vector2(US287X + 20, 620), brown, "Elk Ridge Tunnel"));
            Pins.Add((new Vector2(-575, US287Z + 22), brown, "Eagle Gap Tunnel"));
            WayShields.Add(("US 287", new Vector2(-980, 930)));
            Map.Add((Rect.MinMaxRect(PrairieBasin.xMin + 20, PrairieBasin.yMin + 20, PrairieBasin.xMax, PrairieBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
            Map.Add((Rect.MinMaxRect(PineLakeBasin.xMin, PineLakeBasin.yMin + 10, PineLakeBasin.xMax, PineLakeBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
            Map.Add((Rect.MinMaxRect(WillowBasin.xMin, WillowBasin.yMin + 20, WillowBasin.xMax - 20, WillowBasin.yMax - 20), Shapes.Hex("#E8EDE4"), 1));
        }
    }
}
