using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Highway plan build 5: I-10 west to the Dunes and Pinecrest.
    ///
    /// Past Loop 1 West, I-10 carries straight on instead of ending: both carriageways sweep north
    /// over the corner of the Dunes into the strip between the Dunes and the drift park (z -30),
    /// climb to 16 m and fly over the I-410 beltway (which dips to 8 m there), cross a short open
    /// cut and dive into the Granite Pass Tunnel. Under the mountains the tunnel bends south past
    /// Pinecrest Pass and the logging road and comes out at the foot of the valley, where I-10
    /// runs on at ground level along Pinecrest's south side to its end at Exit 1.
    ///   Exit 7   Sandline Dunes: off westbound, on eastbound, onto Sandline Parkway (x -440)
    ///   Exit 76  on the beltway: I-410 southbound to I-10 West, and I-10 East to I-410 southbound
    ///   Exit 1   the end of I-10: Pinecrest, Main St, the ski lodge and Crystal Lake
    public partial class Town
    {
        public const float I10WZ = -30, Exit7X = -440, I10WEndX = -1236, I10WEndZ = -110.1f, TunnelEastX = -670, TunnelWestX = -1045;
        const float TubeHalf = 12.6f; public const float WestTubeHalf = TubeHalf;
        public Way I10W4a, I10W4b, I10E0a, I10E0b;
        public readonly List<Way> I10WRamps = new List<Way>();
        Way i10Mid;
        float tubeA, tubeB;
        int i10wFirst, i10wLast;

        void I10WestRoads()
        {
            float zn = I10WZ + DiagOff + 10.4f, zs = I10WZ - DiagOff - 10.4f;
            Roads.Add(new Road { Name = "Sandline Parkway", Horizontal = false, At = Exit7X, From = Dunes.Area.yMax - 4, To = zn + 12, Width = 9 });
            Roads.Add(new Road { Name = "Exit 7", Horizontal = true, At = zn, From = Exit7X - 18, To = Exit7X + 18, Width = 8 });
            Roads.Add(new Road { Name = "Exit 7", Horizontal = true, At = zs, From = Exit7X - 18, To = Exit7X + 18, Width = 8 });
            // Where I-10 ends in Pinecrest: a short wide piece onto the valley road, like the one at Eastgate.
            Roads.Add(new Road { Name = "I-10", Horizontal = true, At = I10WEndZ, From = -1250, To = I10WEndX + 6, Width = 22 });
        }

        void PlanI10West()
        {
            i10wFirst = Ways.Count;
            float sin30 = Mathf.Sin(30 * Mathf.Deg2Rad), cos30 = Mathf.Cos(30 * Mathf.Deg2Rad);
            const float X0 = -380;

            // ----- From Loop 1 West: westbound leaves the Exit 10 ramp before it curls up beside the loop,
            // eastbound joins the Loop 1 on-ramp where it has come round to the east. Both swing north
            // over the corner of the Dunes into the strip at z -30.
            float run = 13 + 400 * sin30 + 46 * cos30;
            var w4a = new WayPen("I-10 West", 5, 2, -106, -101, 270).Go(13).Turn(200, 30).Go(46).Turn(200, -30).Go(-106 - run - X0).Done();
            Prof(w4a, I10Low, 14, (-195, -86, 7.2f));
            Follow(w4a, I10W3, 30, false);
            float l2 = ((I10WZ - DiagOff) - (I10Z - 11) - 400 * (1 - cos30)) / sin30;   // the straight that makes up the rest of the slide south
            float runE = 13 + 400 * sin30 + l2 * cos30;
            var e0a = new WayPen("I-10 East", 5, 2, X0, I10WZ - DiagOff, 90).Go(-106 - runE - X0).Turn(200, 30).Go(l2).Turn(200, -30).Go(13).Done();
            float yJoin = I10E1.At(I10E1.Near(-112, -123)).y;
            Prof(e0a, 14, yJoin);
            Follow(e0a, I10E1, 30, true);

            // ----- West of there one middle line: over the beltway, through the tunnel, into the valley.
            float arcs = 600 * Mathf.Sin(26 * Mathf.Deg2Rad) + 44 * Mathf.Cos(26 * Mathf.Deg2Rad);
            var mid = new WayPen("I-10", 5, 2, X0, I10WZ, 270).Go(300).Turn(300, -26).Go(44).Turn(300, 26).Go(X0 - 300 - arcs - I10WEndX).Done();
            Prof(mid, 14, 0, (-460, I10WZ, 16), (-700, I10WZ - 0.5f, 16), (-1000, I10WEndZ, 1.2f), (-1090, I10WEndZ, 0));
            i10Mid = mid;
            tubeA = mid.Near(TunnelEastX, I10WZ); tubeB = mid.Near(TunnelWestX, I10WEndZ);
            var w4b = Carriage("I-10 West", mid.P, DiagOff, false);
            var e0b = Carriage("I-10 East", mid.P, -DiagOff, true);
            I10W4a = AddWay(Refit(w4a)); I10W4b = AddWay(w4b); I10E0b = AddWay(e0b); I10E0a = AddWay(Refit(e0a));
            Mtn.AddCut("I-10 West", mid.P, 11.5f, tubeA, tubeB, TubeHalf);
            // The tunnel's road needs nothing under it, and the decks over the beltway stand on piers of their own.
            foreach (var w in new[] { I10W4a, I10W4b, I10E0a, I10E0b }) w.OwnPiers = true;

            // ----- Exit 7, Sandline Dunes: westbound off and eastbound on (the other two would have to
            // climb to the beltway crossing in a few hundred metres).
            var w4 = new List<Vector3>(I10W4a.P); w4.AddRange(I10W4b.P.GetRange(1, I10W4b.P.Count - 1));
            var e0 = new List<Vector3>(I10E0b.P); e0.AddRange(I10E0a.P.GetRange(1, I10E0a.P.Count - 1));
            float zn = I10WZ + DiagOff + 10.4f, zs = I10WZ - DiagOff - 10.4f;
            {
                var p = Offset(w4, -165, Exit7X + 12, s => 1.5f + 8.9f * Ease(s / 45, 0.25f));
                var w = new Way { Name = "Exit 7", Half = 3.5f, Lanes = 1 }; w.P.AddRange(p);
                Prof(w, w.P[0].y, 0, (-330, zn, 0));
                Refit(w); Follow(w, I10W4a, 30, false);
                I10WRamps.Add(AddWay(Refit(w)));
            }
            {
                var lineE = Offset(e0, Exit7X + 12, -170, null);
                float total = 0; for (int i = 1; i < lineE.Count; i++) total += FlatLen(lineE[i] - lineE[i - 1]);
                var p = Offset(e0, Exit7X + 12, -170, s => 10.4f - 8.9f * Ease((s - (total - 65)) / 45, 0.25f));
                var w = new Way { Name = "I-10 East", Half = 3.5f, Lanes = 1 }; w.P.AddRange(p);
                // Offset() measured the right of the way it follows, and eastbound's right is south: that's where this goes.
                Prof(w, 0, w.P[w.P.Count - 1].y, (Exit7X + 16, zs, 0));
                Refit(w); Follow(w, I10E0a, 30, true);
                I10WRamps.Add(AddWay(Refit(w)));
            }

            // ----- Exit 76, where I-10 crosses the beltway: southbound I-410 to I-10 West, round the
            // north-west corner, and I-10 East to southbound I-410, round the south-west one.
            var SB = BeltOut2;
            {
                float y0 = SB.At(SB.Near(-497 - DiagOff, 110)).y;
                var a = new WayPen("I-410 to I-10 West", 3.5f, 1, -497 - DiagOff - 1.5f, 110, 180).Go(3).Shift(7.4f, 45).Go(17.5f).Turn(60, 90).Go(10).Shift(-7.4f, 45).Go(20).Done();
                Prof(a, y0, 16);
                Follow(a, SB, 40, false); Follow(a, I10W4b, 45, true);
                I10WRamps.Add(AddWay(Refit(a)));
                Mtn.AddCut("Exit 76 north", a.P, 5);
            }
            {
                // A little wider than the other ramps: it comes out of the tunnel at speed into the tight corner.
                var c = new WayPen("I-10 to I-410 South", 4.2f, 1, -640, I10WZ - DiagOff - 2.2f, 90).Go(3).Shift(7.4f, 65).Go(0.5f).Turn(60, 90).Go(10).Shift(-6.7f, 45).Go(20).Done();
                float y1 = SB.At(SB.Near(-497 - DiagOff, -180)).y;
                Prof(c, 16, y1);
                Follow(c, I10E0b, 45, false); Follow(c, SB, 40, true);
                I10WRamps.Add(AddWay(Refit(c)));
                Mtn.AddCut("Exit 76 south", c.P, 5);
            }
            i10wLast = Ways.Count;
            WestDive.Plan();
            for (int i = i10wFirst; i < i10wLast; i++) Ways[i].OwnPiers = true;
            // Nothing stands in the way of the decks.
            PierKeepOut.Add(Rect.MinMaxRect(-505, I10WZ - 12, -489, I10WZ + 12));
        }

        static float FlatLen(Vector3 d) { d.y = 0; return d.magnitude; }

        /// Where along w it passes x (for ways that run east-west).
        static float NearX(Way w, float x)
        {
            int best = 0;
            for (int i = 0; i < w.P.Count; i++) if (Mathf.Abs(w.P[i].x - x) < Mathf.Abs(w.P[best].x - x)) best = i;
            return w.S[best];
        }

        /// Part of a line from where it is nearest x = xFrom to nearest x = xTo, slid 'off' metres to its right
        /// (off(s), s = metres from the start), or unmoved when off is null.
        static List<Vector3> Offset(List<Vector3> line, float xFrom, float xTo, System.Func<float, float> off)
        {
            int a = 0, b = 0; float ba = float.MaxValue, bb = float.MaxValue;
            for (int i = 0; i < line.Count; i++)
            {
                float da = Mathf.Abs(line[i].x - xFrom), db = Mathf.Abs(line[i].x - xTo);
                if (da < ba) { ba = da; a = i; }
                if (db < bb) { bb = db; b = i; }
            }
            var o = new List<Vector3>(); float s = 0;
            for (int i = a; i <= b; i++)
            {
                if (i > a) s += FlatLen(line[i] - line[i - 1]);
                var d = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize();
                o.Add(line[i] + Way.Right(d) * (off == null ? 0 : off(s)));
            }
            return o;
        }

        /// Hand the beltway's west side, where it dips under I-10, to the mountains' ground as well.
        void I10WestBeltCuts()
        {
            int k = 0;
            foreach (var w in new[] { BeltIn1, BeltIn2, BeltOut1, BeltOut2 })
            {
                var run = new List<Vector3>();
                for (int i = 0; i <= w.P.Count; i++)
                {
                    bool take = i < w.P.Count && w.P[i].x < -470 && w.P[i].z > -200 && w.P[i].z < 140;
                    if (take) { run.Add(w.P[i]); continue; }
                    if (run.Count > 2) Mtn.AddCut("I-410 west " + k++, run, 6);
                    run = new List<Vector3>();
                }
            }
        }

        // ---------- Building it ----------

        void I10WestDressing()
        {
            var holder = new GameObject("I-10 West").transform;
            holder.SetParent(root, false);
            DrawWays(holder, i10wFirst, i10wLast);
            Launch.Did("I-10 West road");
            for (int i = i10wFirst; i < i10wLast; i++) MountainPiers(holder, Ways[i]);
            Launch.Did("I-10 West piers");
            Tunnel(holder, i10Mid, tubeA, tubeB, "GRANITE PASS TUNNEL");
            Launch.Did("I-10 West tunnel");
            WestLink(holder);

            const string Green = "#1F6B45";
            WayPanel Pn(string text, float lat = 0, float? arrow = 0, float width = 9) => new WayPanel { Lat = lat, Width = width, Text = text, Color = Green, Arrow = arrow };
            // Westbound, leaving the city.
            WayGantry(holder, I10W4a, I10W4a.Near(-150, -97), Pn("EXIT 7  ·  SANDLINE DUNES", 2.6f, 45, 7.4f), Pn("I-10 WEST\nPINECREST", -2.6f, 0, 6.4f));
            // On the beltway, southbound down the west side.
            WayGantry(holder, BeltOut2, BeltOut2.Near(-497 - DiagOff, 360), Pn("EXIT 76  ·  I-10 WEST\nPINECREST", 3.2f, 45, 7), Pn("I-410 SOUTH\nPALM SHORES", -2.5f, 0, 7));
            // Eastbound, out of the valley.
            WayGantry(holder, I10E0b, I10E0b.Near(-1150, I10WEndZ - DiagOff), Pn("I-10 EAST\nMAPLE CITY  ·  SILVER BAY", 0, 0, 9));
            // Westbound, the end of the interstate.
            WayGantry(holder, I10W4b, I10W4b.Near(-1120, I10WEndZ + DiagOff), Pn("EXIT 1  ·  END I-10\nPINECREST  ·  MAIN ST  ·  SKI LODGE", 0, 0, 9.6f));
            // In the tunnel, hung from the ceiling.
            TunnelSign(holder, I10E0b, -820, "EXIT 76  ·  I-410 SOUTH  ·  PALM SHORES", 2.6f);
            TunnelSign(holder, I10E0b, -700, "I-410 SOUTH  ·  KEEP RIGHT", 2.6f);
            TunnelSign(holder, I10W4b, -960, "EXIT 1  ·  PINECREST  ·  END I-10", 0);
            GroundSign(V(Exit7X + 8, 0, I10WZ - DiagOff - 18), 0, "I-10 EAST\nMAPLE CITY");
            GroundSign(V(I10WEndX - 4, 0, I10WEndZ - 16), 90, "I-10 EAST\nMAPLE CITY");

            // Lamps on the open stretches (the tunnel has its own lights).
            foreach (var (w, side) in new[] { (I10W4a, 1), (I10E0a, 1) }) WayLamps(holder, w, 40, w.Len - 10, 66, side);
            foreach (var (w, side) in new[] { (I10W4b, 1), (I10E0b, 1) })
            {
                float a = w.Near(TunnelEastX + 40, I10WZ), b = w.Near(TunnelWestX - 30, I10WEndZ);
                WayLamps(holder, w, Mathf.Min(a, b) < 40 ? 0 : 40, Mathf.Min(a, b) - 30, 66, side);
                WayLamps(holder, w, Mathf.Max(a, b) + 30, w.Len - 10, 66, side);
            }

            Color red = Shapes.Hex("#C23A2C");
            Pins.Add((new Vector2(Exit7X + 14, I10WZ - 20), red, "I-10 Exit 7 (Sandline Dunes)"));
            Pins.Add((new Vector2(I10WEndX + 10, I10WEndZ - 18), red, "I-10 Exit 1 (Pinecrest)"));
            Pins.Add((new Vector2(-860, -80), red, "Granite Pass Tunnel"));
            Pins.Add((new Vector2(-520, I10WZ + 30), Shapes.Hex("#7D4CC2"), "I-410 Exit 76 (I-10 West)"));
            WayShields.Add(("I-10", new Vector2(-300, -62)));
            WayShields.Add(("I-10", new Vector2(-1160, I10WEndZ - 20)));
        }

        /// Piers for these roads, standing on whatever ground is under them (sand, the cut, the valley),
        /// none inside the tunnel and none under the beltway's deck.
        void MountainPiers(Transform holder, Way w)
        {
            var k = new Kit();
            float last = -99;
            for (float s = 2; s < w.Len; s += 2)
            {
                if (s - last < 22) continue;
                var p = w.At(s);
                float g = p.x < Mtn.East ? Mtn.Grid(p.x, p.z) : Dunes.H(p.x, p.z);
                if (p.y - g < 4.2f || Covered(w, p, p.y, 0, true) || Mtn.InBore(p.x, p.z, out _, out _, 4)) continue;
                bool busy = false;
                foreach (var h in WaysAt(p.x, p.z, 1.6f, hitsA)) if (h.H < p.y - 1) busy = true;
                var q = new Vector2(p.x, p.z);
                foreach (var r in Roads) if (new Rect(r.Area.x - 1.4f, r.Area.y - 1.4f, r.Area.width + 2.8f, r.Area.height + 2.8f).Contains(q) && DeckOn(r, S(r, p)) < p.y - 1) { busy = true; break; }
                if (!busy) foreach (var r in Solids) if (r.width * r.height < 6000 && r.Contains(q)) { busy = true; break; }
                if (!busy) foreach (var r in PierKeepOut) if (r.Contains(q)) { busy = true; break; }
                if (busy) continue;
                last = s;
                var foot = new Vector3(p.x, g - 0.3f, p.z);
                float top = p.y - 1.15f, yaw = Quaternion.LookRotation(w.Dir(s)).eulerAngles.y;
                k.Cyl(DeckSide, foot, 0.85f, top - 0.9f - foot.y, 14, false);
                k.Cyl(Footing, foot, 1.5f, 0.52f, 14);
                k.Box(DeckSide, new Vector3(p.x, top - 0.45f, p.z), new Vector3(w.Half * 1.6f, 0.9f, 1.5f), yaw, 0.5f, true, true);
                pierRects.Add(new Rect(p.x - 0.95f, p.z - 0.95f, 1.9f, 1.9f));
            }
            k.Build(holder, "Piers", true, true);
        }

        // ---------- The Granite Pass Tunnel ----------

        static readonly Material TubeTile = Shapes.Mat(Shapes.Hex("#D9D6CC"), 0.55f), TubeBand = Shapes.Mat(Shapes.Hex("#3C4A5C"), 0.4f),
            TubeRoof = Shapes.Mat(Shapes.Hex("#4A4C50"), 0.2f), TubeFloorMat = Surf.Get("concrete", "#7E7B74"), Portal = Surf.Get("concrete", "#B8B2A6"),
            TubeLight = Shapes.Glow(Shapes.Hex("#FFF1CF")), FanMat = Shapes.Mat(Shapes.Hex("#8E949C"), 0.6f), Granite = Surf.Get("concrete", "#9C968C");

        void Tunnel(Transform holder, Way mid, float tubeA, float tubeB, string name)
        {
            float T = TubeHalf, C = Mtn.TubeClear;
            var k = new Kit();
            int n = mid.P.Count;
            Vector3 R(int i) => Way.Right(mid.Along(i));
            Vector3 At(int i, float lat, float up) { var p = mid.P[i] + R(i) * lat; p.y += up; return p; }
            // A face from (lat0, up0) to (lat1, up1) between points i and i+1, turned to face the inside.
            void Strip(Material m, int i, float l0, float u0, float l1, float u1, Vector3 towards)
            {
                Vector3 a = At(i, l0, u0), b = At(i, l1, u1), c = At(i + 1, l1, u1), d = At(i + 1, l0, u0);
                var nrm = Vector3.Cross(b - a, d - a);
                var mid4 = (a + b + c + d) / 4;
                if (Vector3.Dot(nrm, towards - mid4) < 0) { var t = b; b = d; d = t; }
                k.Face(m, a, b, c, d, Vector2.one * 0.5f);
            }
            int chunk = 0;
            for (int i = 0; i + 1 < n; i++)
            {
                float s = mid.S[i];
                bool roof = s >= tubeA - 1 && s <= tubeB + 1, apron = !roof && (s > tubeA - 9 && s < tubeA || s > tubeB && s < tubeB + 9);
                if (!roof && !apron) continue;
                var inside = mid.P[i] + Vector3.up * 3;
                // The floor beside the decks, all the way across.
                Strip(TubeFloorMat, i, -T, -0.3f, T, -0.3f, inside + Vector3.up * 5);
                if (apron)
                {
                    // Low retaining walls along the cut where it opens up to the mouth.
                    foreach (int e in new[] { -1, 1 }) Strip(Portal, i, e * T, -0.3f, e * T, 3.2f, inside);
                    continue;
                }
                foreach (int e in new[] { -1, 1 })
                {
                    Strip(TubeBand, i, e * T, -0.3f, e * T, 1.4f, inside);
                    Strip(TubeTile, i, e * T, 1.4f, e * T, 4.8f, inside);
                    Strip(TubeRoof, i, e * T, 4.8f, e * (T - 2.4f), C, inside);
                }
                Strip(TubeRoof, i, -(T - 2.4f), C, T - 2.4f, C, inside);
                // Light strips along both haunches, and a pair of jet fans every 90 m.
                if (i % 2 == 0)
                    foreach (int e in new[] { -1, 1 })
                    {
                        var l = At(i, e * (T - 1.3f), 6.05f); var d = mid.Along(i);
                        k.Box(TubeLight, l, new Vector3(0.25f, 0.1f, 2.4f), Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, e * 27), Vector2.one, true, true);
                    }
                if (Mathf.Floor((s - tubeA) / 90) != Mathf.Floor((mid.S[i + 1] - tubeA) / 90) && s > tubeA + 20 && s < tubeB - 20)
                    foreach (int e in new[] { -1, 1 })
                    {
                        var c = At(i, e * 4.5f, C - 0.9f); var d = mid.Along(i);
                        k.Tube(FanMat, c - d * 2.2f, c + d * 2.2f, 0.55f, 12);
                        k.Box(FanMat, c + Vector3.up * 0.65f, new Vector3(0.2f, 0.5f, 1.2f), Quaternion.LookRotation(d), Vector2.one, true, true);
                    }
                if (++chunk % 40 == 0) { k.Build(holder, "Tunnel", true, true); k = new Kit(); }
            }
            k.Build(holder, "Tunnel", true, true);
            TunnelMouth(holder, mid, tubeA, 1, name);
            TunnelMouth(holder, mid, tubeB, -1, name);
        }

        readonly List<(Vector3 at, Vector3 fwd)> mouths = new List<(Vector3, Vector3)>();

        /// The mountain leaves a hole for each tunnel mouth, all the way up. Under a high hillside that showed as a
        /// strip of sky over the portal, so rock closes it from the back of the headwall up to where the hill goes on.
        void RockOverMouths(Material mat)
        {
            foreach (var (at, fwd) in mouths)
            {
                var right = Way.Right(fwd); float side = TubeHalf + 5; int n = Mathf.CeilToInt(side * 2 / 2.5f), up = 6;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tan = new List<Vector4>(); var t = new List<int>();
                for (int i = 0; i <= n; i++)
                {
                    var foot = at + right * Mathf.Lerp(-side, side, i / (float)n) + fwd * 1.5f; foot.y = at.y + 11.8f;
                    var top = foot + fwd * 9; top.y = Mathf.Max(foot.y, Mtn.Grid(top.x, top.z) + 0.05f);
                    for (int j = 0; j <= up; j++)
                    {
                        var p = Vector3.Lerp(foot, top, j / (float)up);
                        v.Add(p); uv.Add(new Vector2(p.x, p.z) / 2); tan.Add(new Vector4(1, 0, 0, -1));
                    }
                }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < up; j++)
                    {
                        int a = i * (up + 1) + j, b = a + up + 1;
                        t.Add(a); t.Add(a + 1); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(b);
                    }
                var f = Mtn.Field;
                if (mat.name != "Mountain snow") for (int i = 0; i < v.Count; i++) uv[i] = new Vector2((v[i].x - f.xMin) / f.width, (v[i].z - f.yMin) / f.height);
                var mesh = new Mesh { name = "Rock over a tunnel" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTangents(tan); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                MeshPack.Early(mesh);
                var go = new GameObject("Mountains"); go.transform.SetParent(pineRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            mouths.Clear();
        }

        /// A portal: a thick headwall round the opening, with wing walls into the hillside. 'inward' = 1
        /// when the tunnel runs on in the direction the middle line goes, -1 when it's behind.
        void TunnelMouth(Transform holder, Way mid, float s, int inward, string name)
        {
            float T = TubeHalf, C = Mtn.TubeClear;
            var at = mid.At(s); var fwd = mid.Dir(s) * inward; var right = Way.Right(fwd);
            mouths.Add((at, fwd));
            var rot = Quaternion.LookRotation(fwd);
            var k = new Kit();
            float y = at.y;
            // Headwall: two piers beside the opening and a deep lintel over it, set 1 m into the face.
            const float Depth = 6, Wing = 9, Top = 12.6f;
            var c0 = at + fwd * (Depth / 2 - 1);
            foreach (int e in new[] { -1, 1 })
                k.Box(Portal, c0 + right * e * (T + Wing / 2) + Vector3.up * ((Top - 2) / 2), new Vector3(Wing, Top + 2, Depth), rot, Vector2.one * 0.5f, true, false);
            k.Box(Portal, c0 + Vector3.up * ((C + Top) / 2), new Vector3(T * 2, Top - C, Depth), rot, Vector2.one * 0.5f, true, true);
            // Coping along the top, and a dark band framing the mouth.
            k.Box(Granite, c0 - fwd * (Depth / 2 - 0.2f) + Vector3.up * (Top + 0.2f), new Vector3((T + Wing) * 2 + 0.6f, 0.5f, 1.2f), rot, Vector2.one * 0.5f, true, true);
            k.Box(TubeBand, c0 - fwd * (Depth / 2 + 0.05f) + Vector3.up * (C + 0.35f), new Vector3(T * 2, 0.7f, 0.1f), rot, Vector2.one, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(TubeBand, c0 - fwd * (Depth / 2 + 0.05f) + right * e * (T + 0.35f) + Vector3.up * (C / 2), new Vector3(0.7f, C + 0.7f, 0.1f), rot, Vector2.one, true, true);
                // Wing walls stepping down the sides of the cut in front of the portal.
                for (int j = 0; j < 3; j++)
                {
                    float h = Top - 2.5f - j * 3.2f;
                    var w = at - fwd * (2 + j * 4) + right * e * (T + 1 + j * 2.4f) + Vector3.up * (h / 2 - 1);
                    k.Box(Portal, w, new Vector3(1.0f, h + 1, 4.4f), rot * Quaternion.Euler(0, e * 28, 0), Vector2.one * 0.5f, true, false);
                }
                // Amber lamps either side of the mouth.
                var lamp = c0 - fwd * (Depth / 2 + 0.3f) + right * e * (T + 2.2f) + Vector3.up * 5.2f;
                var glow = Shapes.Box(holder, lamp, new Vector3(0.45f, 0.45f, 0.3f), Shapes.Glow(Shapes.Hex("#FFC36B")), "Portal lamp");
                LampGlows.Add(glow.GetComponent<Renderer>());
            }
            k.Build(holder, "Tunnel portal", true, true);
            var face = c0 - fwd * (Depth / 2 + 0.12f) + Vector3.up * ((C + Top) / 2 + 0.3f);
            Sign(face, Quaternion.LookRotation(-fwd).eulerAngles.y, name, "#3C4A5C", 11, 1.3f, holder);
        }

        /// A green sign hung from the tunnel ceiling over one carriageway, facing the drivers coming to it.
        void TunnelSign(Transform holder, Way w, float x, string text, float lat)
        {
            float s = NearX(w, x);
            var p = w.At(s); var d = w.Dir(s);
            var c = p + Way.Right(d) * lat + Vector3.up * (Mtn.TubeClear - 1.5f);
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            var k = new Kit();
            foreach (int e in new[] { -1, 1 }) k.Tube(Pole, c + Way.Right(d) * e * 2.5f + Vector3.up * 0.5f, c + Way.Right(d) * e * 2.5f + Vector3.up * 1.6f, 0.05f, 6);
            k.Build(holder, "Sign hangers", false, true);
            Sign(c, yaw + 180, text, "#1F6B45", 7.6f, 1.0f, holder);
        }
    }
}
