using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// I-35, highway plan build 2: a divided freeway on a high deck from Loop 1 South (where Palm
    /// Freeway runs on to Palm Shores) up over the empty block, onto Route 9, over I-10 at the
    /// Grand Crossing (19.6 m, above I-10's 13.5 m top deck), round the east side of the Stack, over
    /// I-30 and I-20 where they come down to the I-5, and west to Airport Boulevard at Ridge Road.
    ///
    /// Both carriageways come from one middle line (drawn south to north), set 5.6 m either side,
    /// so curves stay parallel. Heights are a smoothed straight-line profile (steepest about 8%).
    /// Over Route 9 the street is under the deck, so the deck stands on bents with a column on each
    /// sidewalk; elsewhere each carriageway has its own round piers.
    public partial class Town
    {
        public const float I35X = HighwayX, I35NorthX = 232, I35Top = 19.6f, I35Mid = 15.8f, I35SouthZ = -378, I35WestZ = 440, I35Off = 5.6f;
        public const float I35EndX = BlvdX, I35EndZ = RidgeZ - 6;
        public Way I35N, I35S;
        int i35First;
        readonly List<Vector3> i35Mid = new List<Vector3>();
        readonly List<float> i35MidS = new List<float>();

        void I35Roads()
        {
            // Palm Freeway runs on 12 m north across Loop 1, so I-35 starts on pavement.
            var palm = Roads.Find(r => r.Name == "Palm Freeway");
            if (palm != null) palm.To = I35SouthZ;
        }

        void PlanI35()
        {
            i35First = Ways.Count;
            // The middle line, south to north.
            float th = Mathf.Acos(1 - (FreewayX - I35X) / (2 * 135f)) * Mathf.Rad2Deg;
            float th2 = Mathf.Acos(1 - (I35NorthX - I35X) / (2 * 150f)) * Mathf.Rad2Deg;
            float zS = I35SouthZ + 2 * 135 * Mathf.Sin(th * Mathf.Deg2Rad), zN = 20 + 2 * 150 * Mathf.Sin(th2 * Mathf.Deg2Rad), r2 = I35EndZ - I35WestZ;
            var mid = new WayPen("mid", 5, 2, FreewayX, I35SouthZ, 0).Turn(135, -th).Turn(135, th).Go(20 - zS).Turn(150, th2).Turn(150, -th2)
                .Go(I35WestZ - 100 - zN).Turn(100, -90).Go(I35NorthX - 100 - (I35EndX + r2)).Turn(r2, 90).Done();
            i35Mid.Clear(); i35Mid.AddRange(mid.P);
            i35MidS.Clear(); i35MidS.AddRange(mid.S);
            float Near(float px, float pz) => mid.Near(px, pz);
            float end = mid.Len;
            var keys = new List<(float s, float y)>
            {
                (0, 0), (14, 0),
                (Near(I35X, -134), I35Top), (Near(I35X, 20), I35Top),
                (Near(I35NorthX, 240), I35Mid), (Near(I35NorthX, I35WestZ - 106), I35Mid),
                (Near(74, I35WestZ), I35Mid),
                (end - 14, 0), (end, 0),
            };
            // A straight-line profile, smoothed twice over 40 m so the grade changes gently.
            float Lin(float s)
            {
                if (s <= keys[0].s) return keys[0].y;
                for (int i = 0; i + 1 < keys.Count; i++)
                    if (s <= keys[i + 1].s) return Mathf.Lerp(keys[i].y, keys[i + 1].y, (s - keys[i].s) / Mathf.Max(keys[i + 1].s - keys[i].s, 0.01f));
                return keys[keys.Count - 1].y;
            }
            float[] Box(System.Func<float, float> f)
            {
                var o = new float[i35Mid.Count];
                for (int i = 0; i < o.Length; i++)
                {
                    float sum = 0; int n = 0;
                    for (int d = -20; d <= 20; d++) { sum += f(Mathf.Clamp(i35MidS[i] + d, 0, end)); n++; }
                    o[i] = sum / n;
                }
                return o;
            }
            var once = Box(Lin);
            float Once(float s)
            {
                int i = 0; while (i + 2 < i35MidS.Count && i35MidS[i + 1] < s) i++;
                return Mathf.Lerp(once[i], once[i + 1], (s - i35MidS[i]) / Mathf.Max(i35MidS[i + 1] - i35MidS[i], 0.01f));
            }
            var ys = Box(Once);
            ys[0] = 0; ys[ys.Length - 1] = 0;
            for (int i = 0; i < i35Mid.Count; i++) { var p = i35Mid[i]; p.y = ys[i] < 0.03f ? 0 : ys[i]; i35Mid[i] = p; }

            I35N = AddWay(Carriageway("I-35 North", I35Off, false));
            I35S = AddWay(Carriageway("I-35 South", -I35Off, true));
        }

        /// One carriageway: the middle line moved 'off' to the right (as drawn, south to north).
        Way Carriageway(string name, float off, bool reverse)
        {
            var w = new Way { Name = name, Half = 5, Lanes = 2 };
            var pts = new List<Vector3>();
            for (int i = 0; i < i35Mid.Count; i++)
            {
                var d = i35Mid[Mathf.Min(i + 1, i35Mid.Count - 1)] - i35Mid[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize();
                pts.Add(i35Mid[i] + Way.Right(d) * off);
            }
            if (reverse) pts.Reverse();
            w.P.AddRange(pts);
            w.S.Add(0);
            for (int i = 1; i < w.P.Count; i++) w.S.Add(w.S[i - 1] + (w.P[i] - w.P[i - 1]).magnitude);
            w.Finish();
            return w;
        }

        void I35Dressing()
        {
            var holder = new GameObject("I-35").transform;
            holder.SetParent(root, false);
            DrawWays(holder, i35First, i35First + 2);
            I35Bents(holder);

            const string Green = "#1F6B45";
            WayPanel Pn(float lat, float w, string text, float? arrow = null) => new WayPanel { Lat = lat, Width = w, Text = text, Color = Green, Arrow = arrow };
            float N(Way w, float px, float pz) => w.Near(px, pz);
            // Northbound, from Loop 1 South.
            WayGantry(holder, I35N, 70, Pn(0, 9, "I-35 NORTH  ·  DOWNTOWN  ·  AIRPORT"));
            WayGantry(holder, I35N, N(I35N, I35X + I35Off, -40), Pn(0, 9, "I-35 NORTH\nTHE STACK  ·  AIRPORT", 0));
            WayGantry(holder, I35N, N(I35N, I35NorthX + I35Off, 300), Pn(0, 9, "EXIT 40  ·  AIRPORT BLVD  ·  RIDGE RD\nI-35 ENDS 1/2 MILE", 0));
            WayGantry(holder, I35N, N(I35N, 0, I35WestZ + I35Off), Pn(0, 9, "AIRPORT  ·  RIDGE RD\n30 MPH CURVE", 0));
            // Southbound, from Airport Boulevard.
            WayGantry(holder, I35S, 40, Pn(0, 9, "I-35 SOUTH  ·  DOWNTOWN  ·  PALM SHORES"));
            WayGantry(holder, I35S, N(I35S, I35NorthX - I35Off, 300), Pn(0, 9, "I-35 SOUTH\nMAPLE CITY  ·  PALM SHORES", 0));
            WayGantry(holder, I35S, N(I35S, I35X - I35Off, -40), Pn(0, 9, "EXIT 52  ·  LOOP 1  ·  PALM SHORES\nI-35 ENDS 1/2 MILE", 0));
            // Ground signs where you get on.
            GroundSign(V(FreewayX + 11, 0, -440), 180, "I-35 NORTH\nSTRAIGHT AHEAD");
            GroundSign(V(I35EndX - 16, 0, RidgeZ + 14), 0, "I-35 SOUTH\nSTRAIGHT AHEAD");

            WayLamps(holder, I35N, 40, I35N.Len - 30, 46, 1);
            WayLamps(holder, I35S, 30, I35S.Len - 40, 46, 1);

            Pins.Add((new Vector2(FreewayX, LoopS - 20), Shapes.Hex("#2C5FB8"), "I-35 North on-ramp (Loop 1 South)"));
            Pins.Add((new Vector2(I35EndX, RidgeZ + 6), Shapes.Hex("#2C5FB8"), "I-35 South on-ramp (Airport Blvd)"));
            foreach (var (px, pz) in new[] { (I35X, -40f), (I35NorthX, 300f), (-20f, I35WestZ), (236f, -280f) })
            {
                var w = I35N; var p = w.At(w.Near(px, pz));
                WayShields.Add(("I-35", new Vector2(p.x - I35Off * (px == -20f ? 0 : 1), p.z)));
            }
        }

        /// Over Route 9 the street runs under the deck: a column on each sidewalk and a cap beam
        /// across under both carriageways.
        void I35Bents(Transform holder)
        {
            var k = new Kit();
            const float Lat = 9.6f;
            float last = -99;
            for (int i = 1; i + 1 < i35Mid.Count; i++)
            {
                var p = i35Mid[i];
                if (Mathf.Abs(p.x - I35X) > 1.5f || p.y < 6 || i35MidS[i] - last < 28) continue;
                var d = i35Mid[i + 1] - i35Mid[i - 1]; d.y = 0; d.Normalize(); var r = Way.Right(d);
                bool ok = true;
                foreach (int side in new[] { -1, 1 })
                {
                    var f = p + r * side * Lat; var q = new Vector2(f.x, f.z);
                    foreach (var rd in Roads)
                    {
                        if (rd.Mountain || rd.Name == "Route 9") continue;
                        var a = rd.Area;
                        if (new Rect(a.x - 3, a.y - 3, a.width + 6, a.height + 6).Contains(q)) { ok = false; break; }
                    }
                    if (ok) foreach (var so in Solids) if (so.Contains(q)) { ok = false; break; }
                    if (ok) foreach (var pr in pierRects) if (pr.Overlaps(new Rect(q.x - 2, q.y - 2, 4, 4))) { ok = false; break; }
                    if (ok && WaysAt(f.x, f.z, 1.5f, hitsA).Exists(h => h.W != I35N && h.W != I35S)) ok = false;
                    if (!ok) break;
                }
                if (!ok) continue;
                last = i35MidS[i];
                float yaw = Quaternion.LookRotation(d).eulerAngles.y, cap = p.y - 1.15f - 0.5f;
                foreach (int side in new[] { -1, 1 })
                {
                    var f = p + r * side * Lat; f.y = 0;
                    k.Box(DeckSide, new Vector3(f.x, cap / 2, f.z), new Vector3(1.1f, cap, 1.1f), yaw, 0.5f, false);
                    k.Box(Footing, f + Vector3.up * 0.1f, new Vector3(1.7f, 0.2f, 1.7f), yaw);
                    var rect = new Rect(f.x - 0.65f, f.z - 0.65f, 1.3f, 1.3f);
                    pierRects.Add(rect); Solids.Add(rect);
                }
                k.Box(DeckSide, new Vector3(p.x, cap, p.z), new Vector3(Lat * 2 + 1.1f, 1.0f, 1.6f), yaw, 0.5f, true, true);
            }
            k.Build(holder, "I-35 bents", true, true);
        }
    }
}
