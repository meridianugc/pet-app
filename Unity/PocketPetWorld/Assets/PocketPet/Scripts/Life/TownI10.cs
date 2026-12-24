using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// I-10 across Maple City and Silver Bay. Downtown's streets are only 9 m wide with towers on
    /// both sides, so through the two downtowns it's a double-deck viaduct that stays inside the
    /// street: westbound on the lower deck at 7 m, eastbound on top at 13.5 m, both on bents
    /// standing on the sidewalks, the way old downtown freeways were built. Out of the canyons the
    /// decks unzip side by side, and that's where the ramps are:
    ///
    ///   Exit 10  Loop 1 West / Maple Park: I-10 starts and ends here for now (it goes on west later).
    ///   Exit 15  Loop 1 East (westbound), down the west bank of the river.
    ///   Exit 18  Bay Loop: eastbound sweeps off over the river to the port side, westbound drops
    ///            into the open lot by Bay Loop West for Old Town.
    ///   Exit 21  Eastgate Boulevard, a new road east of Silver Bay where I-10 ends for now.
    ///
    /// It crosses the Silver River on an S-curve, from Downtown Avenue (z -112) to Foundry Street
    /// (z -140). Built with Ways (TownWays.cs).
    public partial class Town
    {
        public const float I10Z = -112, I10BayZ = -140, I10Low = 7, I10High = 13.5f, I10Half = 5;
        public const float EastgateX = 1850;
        const float I10West = -41, I10East = 1552, I10RampOn = -300, I10OnStubZ = -290;
        public Way I10E1, I10E2, I10E3, I10W1, I10W2, I10W3, I10X15, I10X18E, I10X18W;
        int i10First, i10Last;

        static Vector3 YawDir(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        /// With the street grid: Eastgate Boulevard and the two short pieces that give the GPS a
        /// place to join I-10's ends (one hidden inside Loop 1 West).
        void I10Roads()
        {
            Roads.Add(new Road { Name = "Eastgate Boulevard", Horizontal = false, At = EastgateX, From = BayStreetZ[0], To = BayStreetZ[4], Width = 12 });
            Roads.Add(new Road { Name = "I-10", Horizontal = true, At = I10BayZ, From = EastgateX - 18, To = EastgateX, Width = 22 });
            Roads.Add(new Road { Name = "Loop 1", Horizontal = true, At = I10OnStubZ, From = LoopW, To = LoopW + 5, Width = 4, Highway = true });
        }

        /// Lays the roads (before anything else is built, so trees and posts keep off them).
        void PlanI10()
        {
            i10First = Ways.Count;
            float H = I10High, L = I10Low, W = I10Half;

            // ----- Eastbound, on top.
            // From Loop 1 West northbound: up beside the loop, round to the east and onto the upper deck.
            I10E1 = AddWay(new WayPen("I-10 East", W, 2, -156, I10RampOn, 0).Go(-160 - I10RampOn).Turn(37, 90).Go(13).Shift(-11, 60).Go(5)
                .High(-156, I10RampOn + 10, 0).High(-78, -118.5f, H).Done());
            I10E2 = AddWay(new WayPen("I-10 East", W, 2, I10West, I10Z, 90).Go(705 - I10West).Shift(I10Z - I10BayZ, 200).Go(I10East - 905)
                .High(0, I10Z, H).Done());
            I10E2.OwnPiers = true;
            // Past Bay Loop East it slides out from over the westbound deck and comes down to Eastgate.
            I10E3 = AddWay(new WayPen("I-10 East", W, 2, I10East, I10BayZ, 90).Shift(6, 50).Go(EastgateX - 12 - I10East - 50)
                .High(1610, I10BayZ - 6, H).High(EastgateX - 30, I10BayZ - 6, 0).Done());   // level to x 1610 so the beltway ramp can peel off before it drops

            // ----- Westbound, below.
            I10W1 = AddWay(new WayPen("I-10 West", W, 2, EastgateX - 12, I10BayZ + 6, 270).Go(EastgateX - 12 - I10East - 50).Shift(-6, 50)
                .High(EastgateX - 30, I10BayZ + 6, 0).High(1680, I10BayZ + 6, L).Done());   // level from x 1680, where the beltway ramps join it
            I10W2 = AddWay(new WayPen("I-10 West", W, 2, I10East, I10BayZ, 270).Go(I10East - 905).Shift(I10Z - I10BayZ, 200).Go(705 - I10West)
                .High(0, I10Z, L).Done());
            I10W2.OwnPiers = true;
            // West of downtown it slides out north, then curves up beside Loop 1 to its corner with Loop 1 North.
            I10W3 = AddWay(new WayPen("I-10 West", W, 2, I10West, I10Z, 270).Go(5).Shift(11, 60).Go(13).Turn(37, 90).Go(LoopN - 7 + 64)
                .High(-62, -110.5f, L).High(-125, -100, L).High(-156, LoopN - 15, 0).Done());   // level to x -125, where I-10 West carries straight on

            // ----- Exit 18 eastbound: off the top deck, a long sweep over the river down to Bay Loop West.
            {
                float s0 = I10E2.Near(720, I10Z - 1);
                var p0 = I10E2.At(s0); var d0 = I10E2.Dir(s0); float yaw = YawOf(d0);
                var st = p0 + Way.Right(d0) * (W - 3.5f);
                var p1 = st + YawDir(yaw) * 45 + Way.Right(YawDir(yaw)) * 10;
                float deg = 180 - yaw, r = TurnRadius(p1, yaw, deg, RiverE + 7, true);
                var end = TurnEnd(p1, yaw, deg, r);
                const float footZ = BridgeZ + 13;
                I10X18E = AddWay(new WayPen("Exit 18", 3.5f, 1, st.x, st.z, yaw).Go(5).Shift(10, 40).Turn(r, deg).Go(Mathf.Max(1, end.z - footZ))
                    .High(st.x, st.z, H).High(p1.x, p1.z, H).High(RiverE + 7, footZ + 6, 0).Done());
            }
            // ----- Exit 15 westbound: off the lower deck over the river, round to the north and down the west bank to Loop 1 East.
            {
                float s0 = I10W2.Near(840, -133);
                var p0 = I10W2.At(s0); var d0 = I10W2.Dir(s0); float yaw = YawOf(d0); if (yaw < 0) yaw += 360;
                var st = p0 + Way.Right(d0) * (W - 3.5f);
                var p1 = st + YawDir(yaw) * 40 + Way.Right(YawDir(yaw)) * 9;
                float deg = 360 - yaw, r = TurnRadius(p1, yaw, deg, (LoopE + 8 + RiverW) / 2, true);
                var end = TurnEnd(p1, yaw, deg, r);
                const float footZ = -48;
                I10X15 = AddWay(new WayPen("Exit 15", 3.5f, 1, st.x, st.z, yaw).Go(5).Shift(9, 35).Turn(r, deg).Go(Mathf.Max(1, footZ - end.z))
                    .High(st.x, st.z, L).High(p1.x, p1.z, L - 0.4f).High(end.x, footZ - 4, 0).Done());
            }
            // ----- Exit 18 westbound: into the empty corner lot north of Foundry Street, down to Bay Loop West at Old Town Row.
            {
                float x0 = BayAves[0] - 9;
                var st = new Vector3(x0, 0, I10BayZ + (W - 3.5f));
                var p1 = st + YawDir(270) * 28 + Way.Right(YawDir(270)) * 8;
                float r = TurnRadius(p1, 270, 90, BayW + 14, true);
                var end = TurnEnd(p1, 270, 90, r);
                float footZ = BayStreetZ[2] - 8;
                I10X18W = AddWay(new WayPen("Exit 18", 3.5f, 1, st.x, st.z, 270).Go(3).Shift(8, 25).Turn(r, 90).Go(Mathf.Max(1, footZ - end.z))
                    .High(st.x, st.z, L).High(x0 - 14, st.z + 3, L - 0.5f).High(end.x, footZ - 3, 0).Done());
            }
            i10Last = Ways.Count;
        }

        /// The radius of a turn from 'at' heading 'yaw' by 'deg' (right +) that ends at x = target (or z).
        static float TurnRadius(Vector3 at, float yaw, float deg, float target, bool alongX)
        {
            float g = Mathf.Sign(deg);
            var k = (Way.Right(YawDir(yaw)) - Way.Right(YawDir(yaw + deg))) * g;
            float r = (target - (alongX ? at.x : at.z)) / (alongX ? k.x : k.z);
            return Mathf.Clamp(r, 18, 400);
        }

        static Vector3 TurnEnd(Vector3 at, float yaw, float deg, float r)
        {
            float g = Mathf.Sign(deg);
            return at + (Way.Right(YawDir(yaw)) - Way.Right(YawDir(yaw + deg))) * g * r;
        }

        // ---------- Building it ----------

        void I10Dressing()
        {
            var holder = new GameObject("I-10").transform;
            holder.SetParent(root, false);
            DrawWays(holder, i10First, i10Last);
            // Only I-10's own Ways (the airport adds more after).
            Bents(holder);
            UnderLights(holder);

            const string Green = "#1F6B45";
            WayPanel Pn(float lat, float w, string text, float? arrow = null) => new WayPanel { Lat = lat, Width = w, Text = text, Color = Green, Arrow = arrow };
            // Eastbound (open sky on top): gantries.
            WayGantry(holder, I10E1, I10E1.Near(-156, -200), Pn(0, 9, "I-10 EAST  ·  DOWNTOWN  ·  SILVER BAY"));
            WayGantry(holder, I10E2, I10E2.Near(560, I10Z), Pn(-2.6f, 4.6f, "I-10 EAST\nSILVER BAY", 0), Pn(2.6f, 4.6f, "EXIT 18\nBAY LOOP · PORT", 45));
            WayGantry(holder, I10E2, I10E2.Near(712, I10Z), Pn(-2.6f, 4.6f, "I-10 EAST", 0), Pn(2.6f, 4.6f, "EXIT 18\nRIGHT LANE", 45));
            WayGantry(holder, I10E2, I10E2.Near(1380, I10BayZ), Pn(0, 9, "EXIT 21  ·  EASTGATE BLVD\nI-10 ENDS 1/4 MILE", 0));
            // Westbound: from Eastgate up onto the lower deck, then signs hung from the deck above.
            WayGantry(holder, I10W1, I10W1.Near(EastgateX - 40, I10BayZ + 6), Pn(0, 9, "I-10 WEST  ·  SILVER BAY  ·  MAPLE CITY"));
            UnderSign(holder, I10W2, I10W2.Near(1110, I10BayZ), -2.4f, 4.4f, "I-10 WEST\nMAPLE CITY");
            UnderSign(holder, I10W2, I10W2.Near(1110, I10BayZ), 2.4f, 4.4f, "EXIT 18\nBAY LOOP · OLD TOWN");
            UnderSign(holder, I10W2, I10W2.Near(990, I10BayZ), 2.4f, 4.4f, "EXIT 18\n25 MPH");
            UnderSign(holder, I10W2, I10W2.Near(930, I10BayZ), -2.4f, 4.4f, "I-10 WEST\nDOWNTOWN");
            UnderSign(holder, I10W2, I10W2.Near(930, I10BayZ), 2.4f, 4.4f, "EXIT 15\nLOOP 1 EAST");
            UnderSign(holder, I10W2, I10W2.Near(140, I10Z), 0, 9, "EXIT 10  ·  LOOP 1  ·  MAPLE PARK\nI-10 ENDS 1/2 MILE");
            WayGantry(holder, I10W3, I10W3.Near(-140, -95), Pn(0, 9, "LOOP 1 NORTH  ·  MAPLE PARK  ·  SKYLINE", 0));
            // Ground signs where you get on.
            GroundSign(V(LoopW + 12, 0, I10RampOn - 57), 180, "I-10 EAST\nDOWNTOWN · SILVER BAY");
            GroundSign(V(EastgateX - 9, 0, I10BayZ + 30), 0, "I-10 WEST\nTURN RIGHT");
            GroundSign(V(EastgateX + 9, 0, I10BayZ - 30), 180, "I-10 WEST\nTURN LEFT");

            // Lamps on the open-air decks and ramps.
            WayLamps(holder, I10E2, 20, I10E2.Len - 10, 48, 1);
            WayLamps(holder, I10E1, 60, I10E1.Len, 44, 1);
            WayLamps(holder, I10E3, 30, I10E3.Len - 20, 44, 1);
            WayLamps(holder, I10W1, 30, I10W1.Len - 40, 44, 1);
            WayLamps(holder, I10W3, 70, I10W3.Len - 20, 44, 1);
            WayLamps(holder, I10X18E, 50, I10X18E.Len - 10, 40, 1);
            WayLamps(holder, I10X15, 40, I10X15.Len - 10, 40, 1);

            // Eastgate's place on the map.
            Pins.Add((new Vector2(EastgateX - 20, I10BayZ - 14), Shapes.Hex("#C23A2C"), "I-10 West on-ramp (Eastgate)"));
            Pins.Add((new Vector2(LoopW + 14, I10RampOn), Shapes.Hex("#C23A2C"), "I-10 East on-ramp (Loop 1 West)"));
            foreach (var x in new[] { 60f, 470f, 1000f, 1400f }) WayShields.Add(("I-10", new Vector2(x, x < 800 ? I10Z : I10BayZ)));
            WayShields.Add(("I-10", new Vector2(-156, -230)));
            // A big sign over Loop 1 West before the on-ramp, so it's easy to find.
            LoopGantry(holder, I10RampOn - 70, "I-10 EAST  ·  DOWNTOWN  ·  SILVER BAY\nNEXT RIGHT");
            LoopGantry(holder, I10RampOn - 22, "I-10 EAST\nEXIT HERE, KEEP RIGHT");
        }

        /// The double-deck bents: a column on each sidewalk all the way up to the top deck, with a
        /// cap beam under each deck. Skipped where a cross street passes between the columns.
        void Bents(Transform holder)
        {
            var k = new Kit();
            var w = I10W2; float last = -99;
            const float Lat = 5.75f;
            float lowCap = I10Low - 1.15f - 0.45f, highCap = I10High - 1.15f - 0.45f, top = I10High - 1.15f;
            for (float s = 6; s < w.Len - 6; s += 2)
            {
                if (s - last < 26) continue;
                var p = w.At(s); var d = w.Dir(s); var r = Way.Right(d);
                bool ok = true;
                foreach (int side in new[] { -1, 1 })
                {
                    var f = p + r * side * Lat; var q = new Vector2(f.x, f.z);
                    bool river = f.x > RiverW - 1 && f.x < RiverE + 1;
                    foreach (var rd in Roads)
                    {
                        if (rd.Mountain) continue;
                        var a = rd.Area;
                        if (new Rect(a.x - 3, a.y - 3, a.width + 6, a.height + 6).Contains(q) && !(rd.Horizontal ? Mathf.Abs(rd.At - p.z) < 1 && Mathf.Abs(d.x) > 0.95f : false)) { ok = false; break; }
                    }
                    if (!ok) break;
                    if (!river) foreach (var so in Solids) if (so.Contains(q)) { ok = false; break; }
                    if (!ok) break;
                    // Not right in front of a door you walk into.
                    if (Mathf.Abs(f.x - 2) < 4 && Mathf.Abs(f.z + 106) < 3) { ok = false; break; }
                }
                if (!ok) continue;
                last = s;
                float yaw = Quaternion.LookRotation(d).eulerAngles.y;
                foreach (int side in new[] { -1, 1 })
                {
                    var f = p + r * side * Lat; f.y = 0;
                    bool river = f.x > RiverW - 1 && f.x < RiverE + 1;
                    float y0 = river ? RiverY - 1.4f : 0;
                    k.Box(DeckSide, new Vector3(f.x, (y0 + top) / 2, f.z), new Vector3(0.9f, top - y0, 0.9f), yaw, 0.5f, false);
                    if (!river) k.Box(Footing, f + Vector3.up * 0.1f, new Vector3(1.5f, 0.2f, 1.5f), yaw);
                    var rect = new Rect(f.x - 0.55f, f.z - 0.55f, 1.1f, 1.1f);
                    pierRects.Add(rect);
                    if (!river) Solids.Add(rect);
                }
                foreach (float y in new[] { lowCap, highCap })
                    k.Box(DeckSide, new Vector3(p.x, y, p.z), new Vector3(Lat * 2 + 0.9f, 0.9f, 1.3f), yaw, 0.5f, true, true);
            }
            k.Build(holder, "Bents", true, true);
        }

        /// Lights under the decks: for the lower deck (hung under the top one) and for the street below.
        void UnderLights(Transform holder)
        {
            var w = I10W2;
            var glow = Shapes.Glow(Shapes.Hex("#FFE2A8"));
            for (float s = 10; s < w.Len - 10; s += 18)
            {
                var p = w.At(s); var d = w.Dir(s);
                float yaw = Quaternion.LookRotation(d).eulerAngles.y;
                foreach (float y in new[] { I10High - 1.2f, I10Low - 1.2f })
                {
                    var g = Shapes.Box(holder, new Vector3(p.x, y, p.z), new Vector3(1.4f, 0.08f, 0.5f), glow, "Deck light");
                    g.transform.rotation = Quaternion.Euler(0, yaw, 0);
                    LampGlows.Add(g.GetComponent<Renderer>());
                }
            }
        }

        /// A green sign hung from the top deck over the lower deck's lanes (no room for a gantry).
        void UnderSign(Transform holder, Way w, float s, float lat, float width, string text)
        {
            var p = w.At(s); var d = w.Dir(s); var r = Way.Right(d);
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            const float High = 1.6f;
            var c = p + r * lat - d * 0.4f; c.y = I10High - 2.1f;
            Shapes.Box(holder, c + d * 0.08f, new Vector3(width + 0.16f, High + 0.16f, 0.08f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.3f), "Sign edge").transform.rotation = Quaternion.Euler(0, yaw, 0);
            Sign(c, yaw + 180, text, "#1F6B45", width, High, holder);
            foreach (int e in new[] { -1, 1 })
            {
                var h = c + r * e * (width / 2 - 0.4f) + Vector3.up * (High / 2 + 0.3f);
                Shapes.Box(holder, h, new Vector3(0.08f, 0.6f, 0.08f), Pole, "Hanger").transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
        }

        /// A green sign on a gantry over Loop 1 West's northbound lanes at z.
        void LoopGantry(Transform holder, float z, string text)
        {
            // One post off the east edge with an arm out over the northbound lanes.
            var k = new Kit();
            float post = LoopW + 9.6f, tip = LoopW - 0.5f;
            k.Tube(Pole, V(post, 0, z), V(post, 8.4f, z), 0.28f, 10);
            Solids.Add(new Rect(post - 0.4f, z - 0.4f, 0.8f, 0.8f));
            foreach (float y in new[] { 7.0f, 8.0f }) k.Tube(Pole, V(post, y, z), V(tip, y, z), 0.13f, 8);
            k.Build(holder, "Loop gantry", true, true);
            Sign(V((post + tip) / 2, 7.3f, z - 0.3f), 180, text, "#1F6B45", 8.6f, 2.2f, holder);
        }

        void GroundSign(Vector3 at, float yaw, string text)
        {
            Sign(at + V(0, 3.4f, 0), yaw, text, "#1F6B45", 4.6f, 1.4f);
            foreach (int e in new[] { -1, 1 })
            {
                var post = at + Quaternion.Euler(0, yaw, 0) * V(e * 1.8f, 0, 0);
                Shapes.Cylinder(root, post + V(0, 1.6f, 0), V(0.12f, 1.6f, 0.12f), Pole, "Sign post");
                Solids.Add(new Rect(post.x - 0.2f, post.z - 0.2f, 0.4f, 0.4f));
            }
        }
    }
}
