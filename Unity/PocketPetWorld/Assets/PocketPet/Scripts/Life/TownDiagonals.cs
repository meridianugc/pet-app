using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Highway plan build 3: the two diagonal interstates, crossing I-10 and I-35 at the Grand
    /// Crossing (170, -112) with nobody meeting anybody: ground, I-10 at 7 and 13.5 m, I-35 at
    /// 19.6, I-45 at about 26, I-25 at about 32.
    ///
    /// I-25 runs south-west to north-east: from Loop 1 West (z -334) east and up, through the
    /// crossing heading north-north-east, east along z 110 between Loop 1 North and the I-5 ring,
    /// over Loop 1 East and the river, and east along z 380 north of Silver Bay to Eastgate Blvd.
    /// I-45 runs north-west to south-east: from Stack Road (z 240) down the diagonal over Maple
    /// Lane and Auto Row, through the crossing, south over the Flats, east above Loop 1 South on
    /// bents, over the river and along z -420 to Coast Highway.
    ///
    /// Each is drawn as one middle line (corners rounded with fixed radii), with a smoothed height
    /// profile, and both carriageways set 5.6 m either side of it.
    public partial class Town
    {
        public Way I25N, I25S, I45S, I45N;
        int diagFirst;
        public const float I25WestZ = -334, I25EastZ = 380, I25MidZ = 110, I45SouthZ = -420, DiagOff = 5.6f;
        readonly List<Vector3> i45Mid = new List<Vector3>();
        readonly List<float> i45MidS = new List<float>();

        void DiagonalRoads()
        {
            // Stub roads so each end is a real junction on the map and in the GPS.
            Roads.Add(new Road { Name = "I-25", Horizontal = true, At = I25WestZ, From = LoopW, To = LoopW + 18, Width = 20, Highway = true });
            Roads.Add(new Road { Name = "I-25", Horizontal = true, At = I25EastZ, From = EastgateX - 26, To = EastgateX, Width = 22, Highway = true });
            Roads.Add(new Road { Name = "I-45", Horizontal = true, At = I45SouthZ, From = CoastX - 16, To = CoastX, Width = 22, Highway = true });
            var eg = Roads.Find(r => r.Name == "Eastgate Boulevard");
            if (eg != null) eg.To = I25EastZ;
        }

        void PlanDiagonals()
        {
            diagFirst = Ways.Count;
            // Kept clear for the neighborhoods: the villa pool, Willow Green, and two buyer spots in the Flats.
            PierKeepOut.Add(new Rect(75 - 7, -228 - 4.5f, 14, 9));
            PierKeepOut.Add(new Rect(67, -201, 21, 25));
            PierKeepOut.Add(new Rect(186 - 4, -103.8f - 4, 8, 8));
            PierKeepOut.Add(new Rect(252 - 4, -152.8f - 4, 8, 8));
            float t30 = Mathf.Tan(30 * Mathf.Deg2Rad);
            // I-25, drawn west to east.
            float bx = I35X + (I25WestZ + 112) * t30, cx = I35X + (I25MidZ + 112) * t30;
            var m25 = FilletLine(new[] { new Vector2(LoopW + 14, I25WestZ), new Vector2(bx, I25WestZ), new Vector2(cx, I25MidZ), new Vector2(690, I25MidZ), new Vector2(690 + I25EastZ - I25MidZ, I25EastZ), new Vector2(EastgateX - 18, I25EastZ) },
                new[] { 150f, 150f, 200f, 200f });
            SmoothHeights(m25, new[] { (LoopW + 14, I25WestZ, 0f), (I35X, -112f, 33f), (205f, -50f, 33f), (420f, I25MidZ, 14f), (1620f, I25EastZ, 14f), (EastgateX - 18, I25EastZ, 0f) });
            I25N = AddWay(Carriage("I-25 North", m25, DiagOff, false));
            I25S = AddWay(Carriage("I-25 South", m25, -DiagOff, true));

            // I-45, drawn north-west to south-east.
            var m45 = FilletLine(new[] { new Vector2(StackRoadX, 240), new Vector2(StackRoadX, 58 - StackRoadX), new Vector2(260, -202), new Vector2(260, LoopS), new Vector2(780, LoopS), new Vector2(900, I45SouthZ), new Vector2(CoastX - 14, I45SouthZ) },
                new[] { 60f, 150f, 100f, 200f, 200f });
            SmoothHeights(m45, new[] { (StackRoadX, 240f, 0f), (110f, -52f, 26.5f), (I35X, -112f, 26.5f), (250f, -240f, 22f), (420f, LoopS, 14f), (880f, -415f, 14f), (CoastX - 14, I45SouthZ, 0f) });
            i45Mid.Clear(); i45Mid.AddRange(m45);
            i45MidS.Clear(); i45MidS.Add(0);
            for (int i = 1; i < m45.Count; i++) i45MidS.Add(i45MidS[i - 1] + (m45[i] - m45[i - 1]).magnitude);
            I45S = AddWay(Carriage("I-45 South", m45, DiagOff, false));
            I45N = AddWay(Carriage("I-45 North", m45, -DiagOff, true));
        }

        /// A line through the given corners with each inner corner rounded to radius R, a point about every 3 m.
        static List<Vector3> FilletLine(Vector2[] v, float[] r)
        {
            var o = new List<Vector3> { new Vector3(v[0].x, 0, v[0].y) };
            var cur = v[0];
            void Line(Vector2 a, Vector2 b)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 3));
                for (int i = 1; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); o.Add(new Vector3(p.x, 0, p.y)); }
            }
            for (int i = 1; i + 1 < v.Length; i++)
            {
                Vector2 a = v[i - 1], b = v[i], c = v[i + 1];
                var d1 = (b - a).normalized; var d2 = (c - b).normalized;
                float ang = Mathf.Acos(Mathf.Clamp(Vector2.Dot(d1, d2), -1, 1)), R = r[i - 1];
                float t = R * Mathf.Tan(ang / 2);
                var p1 = b - d1 * t; var p2 = b + d2 * t;
                Line(cur, p1);
                float cross = d1.x * d2.y - d1.y * d2.x;
                var nrm = cross > 0 ? new Vector2(-d1.y, d1.x) : new Vector2(d1.y, -d1.x);
                var cen = p1 + nrm * R;
                float a0 = Mathf.Atan2(p1.y - cen.y, p1.x - cen.x), a1 = Mathf.Atan2(p2.y - cen.y, p2.x - cen.x), da = a1 - a0;
                while (da > Mathf.PI) da -= 2 * Mathf.PI;
                while (da < -Mathf.PI) da += 2 * Mathf.PI;
                int k = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(da) * R / 3));
                for (int j = 1; j <= k; j++) { float aa = a0 + da * j / k; o.Add(new Vector3(cen.x + R * Mathf.Cos(aa), 0, cen.y + R * Mathf.Sin(aa))); }
                cur = p2;
            }
            Line(cur, v[v.Length - 1]);
            return o;
        }

        /// Heights along a line: straight between the keys (each at the point nearest it), held flat
        /// for 14 m at both ends, then smoothed twice over 40 m so the grade changes gently.
        static void SmoothHeights(List<Vector3> pts, (float x, float z, float y)[] keys)
        {
            var S = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) S[i] = S[i - 1] + (pts[i] - pts[i - 1]).magnitude;
            float end = S[S.Length - 1];
            float Near(float x, float z) { int best = 0; float bd = float.MaxValue; for (int i = 0; i < pts.Count; i++) { float d = (pts[i].x - x) * (pts[i].x - x) + (pts[i].z - z) * (pts[i].z - z); if (d < bd) { bd = d; best = i; } } return S[best]; }
            var k = new List<(float s, float y)> { (0, keys[0].y), (14, keys[0].y) };
            for (int i = 1; i + 1 < keys.Length; i++) k.Add((Near(keys[i].x, keys[i].z), keys[i].y));
            k.Add((end - 14, keys[keys.Length - 1].y)); k.Add((end, keys[keys.Length - 1].y));
            float Lin(float s)
            {
                if (s <= k[0].s) return k[0].y;
                for (int i = 0; i + 1 < k.Count; i++) if (s <= k[i + 1].s) return Mathf.Lerp(k[i].y, k[i + 1].y, (s - k[i].s) / Mathf.Max(k[i + 1].s - k[i].s, 0.01f));
                return k[k.Count - 1].y;
            }
            float[] Box(System.Func<float, float> f)
            {
                var o = new float[pts.Count];
                for (int i = 0; i < o.Length; i++) { float sum = 0; for (int d = -20; d <= 20; d++) sum += f(Mathf.Clamp(S[i] + d, 0, end)); o[i] = sum / 41; }
                return o;
            }
            var once = Box(Lin);
            float Once(float s)
            {
                int i = 0; while (i + 2 < S.Length && S[i + 1] < s) i++;
                return Mathf.Lerp(once[i], once[i + 1], (s - S[i]) / Mathf.Max(S[i + 1] - S[i], 0.01f));
            }
            var ys = Box(Once);
            ys[0] = keys[0].y; ys[ys.Length - 1] = keys[keys.Length - 1].y;
            for (int i = 0; i < pts.Count; i++) { var p = pts[i]; p.y = ys[i] < 0.03f ? 0 : ys[i]; pts[i] = p; }
        }

        /// One carriageway: the middle line moved 'off' to the right (as drawn), driven the other way if reversed.
        static Way Carriage(string name, List<Vector3> mid, float off, bool reverse)
        {
            var w = new Way { Name = name, Half = 5, Lanes = 2 };
            var pts = new List<Vector3>();
            for (int i = 0; i < mid.Count; i++)
            {
                var d = mid[Mathf.Min(i + 1, mid.Count - 1)] - mid[Mathf.Max(i - 1, 0)]; d.y = 0; d.Normalize();
                pts.Add(mid[i] + Way.Right(d) * off);
            }
            if (reverse) pts.Reverse();
            w.P.AddRange(pts);
            w.S.Add(0);
            for (int i = 1; i < w.P.Count; i++) w.S.Add(w.S[i - 1] + (w.P[i] - w.P[i - 1]).magnitude);
            w.Finish();
            return w;
        }

        void DiagonalDressing()
        {
            var holder = new GameObject("I-25 and I-45").transform;
            holder.SetParent(root, false);
            DrawWays(holder, diagFirst, diagFirst + 4);
            LoopSouthBents(holder);

            const string Green = "#1F6B45";
            WayPanel Pn(string text) => new WayPanel { Lat = 0, Width = 9, Text = text, Color = Green, Arrow = 0 };
            WayPanel P0(string text) => new WayPanel { Lat = 0, Width = 9, Text = text, Color = Green };
            float N(Way w, float x, float z) => w.Near(x, z);
            WayGantry(holder, I25N, 60, P0("I-25 NORTH  ·  DOWNTOWN  ·  SILVER BAY NORTH"));
            WayGantry(holder, I25N, N(I25N, 560, I25MidZ - DiagOff), Pn("I-25 NORTH\nSILVER BAY NORTH  ·  EASTGATE"));
            WayGantry(holder, I25N, N(I25N, 1450, I25EastZ - DiagOff), Pn("EXIT 98  ·  EASTGATE BLVD\nI-25 ENDS 1/2 MILE"));
            WayGantry(holder, I25S, 50, P0("I-25 SOUTH  ·  MAPLE CITY  ·  LOOP 1"));
            WayGantry(holder, I25S, N(I25S, 600, I25MidZ + DiagOff), Pn("I-25 SOUTH\nDOWNTOWN  ·  WILLOW"));
            WayGantry(holder, I25S, N(I25S, 20, I25WestZ + DiagOff), Pn("EXIT 90  ·  LOOP 1 WEST  ·  DUNES\nI-25 ENDS 1/4 MILE"));
            WayGantry(holder, I45S, 50, P0("I-45 SOUTH  ·  DOWNTOWN  ·  COAST HWY"));
            WayGantry(holder, I45S, N(I45S, 560, LoopS - DiagOff), Pn("I-45 SOUTH\nCOAST HWY  ·  BAY LOOP"));
            WayGantry(holder, I45S, N(I45S, 1100, I45SouthZ - DiagOff), Pn("EXIT 96  ·  COAST HIGHWAY\nI-45 ENDS 1/4 MILE"));
            WayGantry(holder, I45N, 50, P0("I-45 NORTH  ·  MAPLE CITY  ·  THE STACK"));
            WayGantry(holder, I45N, N(I45N, 600, LoopS + DiagOff), Pn("I-45 NORTH\nMAPLE CITY  ·  THE STACK"));
            WayGantry(holder, I45N, N(I45N, -60, 118), Pn("EXIT 94  ·  STACK ROAD  ·  PINECREST\nI-45 ENDS 1/4 MILE"));

            foreach (var w in new[] { I25N, I25S, I45S, I45N }) WayLamps(holder, w, 40, w.Len - 40, 48, 1);

            Color c25 = Shapes.Hex("#E07B1A"), c45 = Shapes.Hex("#13897F");
            Pins.Add((new Vector2(LoopW + 12, I25WestZ), c25, "I-25 North on-ramp (Loop 1 West)"));
            Pins.Add((new Vector2(EastgateX - 10, I25EastZ), c25, "I-25 South on-ramp (Eastgate Blvd)"));
            Pins.Add((new Vector2(StackRoadX, 250), c45, "I-45 South on-ramp (Stack Road)"));
            Pins.Add((new Vector2(CoastX - 10, I45SouthZ), c45, "I-45 North on-ramp (Coast Highway)"));
            foreach (var (x, z) in new[] { (-60f, I25WestZ), (500f, I25MidZ), (1200f, I25EastZ) }) WayShields.Add(("I-25", new Vector2(x, z)));
            foreach (var (x, z) in new[] { (30f, 28f), (560f, LoopS), (1100f, I45SouthZ) }) WayShields.Add(("I-45", new Vector2(x, z)));
        }

        /// Above Loop 1 South, I-45's deck stands on bents with a column off each side of the loop.
        void LoopSouthBents(Transform holder)
        {
            var k = new Kit();
            const float Lat = 10.6f;
            float last = -99;
            for (int i = 1; i + 1 < i45Mid.Count; i++)
            {
                var p = i45Mid[i];
                if (Mathf.Abs(p.z - LoopS) > 1.5f || p.x < 330 || p.x > LoopE - 14 || p.y < 6 || i45MidS[i] - last < 30) continue;
                var d = i45Mid[i + 1] - i45Mid[i - 1]; d.y = 0; d.Normalize(); var r = Way.Right(d);
                bool ok = true;
                foreach (int side in new[] { -1, 1 })
                {
                    var f = p + r * side * Lat; var q = new Vector2(f.x, f.z);
                    foreach (var rd in Roads)
                    {
                        if (rd.Mountain || (rd.Name == "Loop 1" && rd.Horizontal)) continue;
                        var a = rd.Area;
                        if (new Rect(a.x - 3, a.y - 3, a.width + 6, a.height + 6).Contains(q)) { ok = false; break; }
                    }
                    if (ok) foreach (var so in Solids) if (so.Overlaps(new Rect(q.x - 1.2f, q.y - 1.2f, 2.4f, 2.4f))) { ok = false; break; }
                    if (ok && WaysAt(f.x, f.z, 1.5f, hitsA).Exists(h => h.W != I45S && h.W != I45N)) ok = false;
                    if (!ok) break;
                }
                if (!ok) continue;
                last = i45MidS[i];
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
            k.Build(holder, "I-45 bents", true, true);
        }
    }
}
