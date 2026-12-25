using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sidewinder Drift Park: across Pinecrest Pass from the dragway. A flowing one-kilometer loop with
    /// five judged corners, clipping posts on the inside, painted zones on the outside, tire walls,
    /// a pit row, a judges' tower, a grandstand, shipping containers and floodlights.
    public partial class Town
    {
        public static readonly Rect DriftArea = Rect.MinMaxRect(-484, 96, -190, 384);
        public static readonly Rect DriftPits = Rect.MinMaxRect(-404, 353, -196, 383);
        public const float DriftGateX = -250, DriftHalf = 6.5f;
        public const int DriftGo = 95, DriftEnd = 785;                 // the judged part of the lap

        /// Judged corners: from, to, and which way they turn (1 right, -1 left).
        public static readonly (int from, int to, int turn)[] DriftCorners = { (165, 280, 1), (315, 410, -1), (430, 590, 1), (618, 680, -1), (697, 765, 1) };
        /// What the line judge looks for, in order. A post to kiss (from == to) or an outside zone to fill; side is 1 right, -1 left.
        public static readonly (int from, int to, int side)[] DriftMarks = { (172, 215, -1), (262, 262, 1), (355, 355, -1), (440, 492, -1), (575, 575, 1), (645, 645, -1), (703, 747, -1) };

        // The loop, as control points of a smooth curve, sampled about every meter.
        static readonly float[] DriftShape =
        {
            -216, 318, -216, 280, -216, 240, -217, 200, -219, 166, -226, 132, -258, 116, -292, 130, -302, 164, -306, 204, -336, 226, -366, 204, -370, 164, -384, 128,
            -420, 116, -454, 134, -460, 172, -440, 206, -416, 234, -424, 266, -456, 288, -454, 322, -420, 338, -380, 330, -344, 312, -306, 300, -276, 322, -242, 344,
        };
        static Vector3[] driftP; static float[] driftH, driftK;

        public static int DriftLength { get { DriftLay(); return driftP.Length; } }
        static int Wrap(int i) { int n = driftP.Length; return ((i % n) + n) % n; }
        /// A point on the course: meters round the lap, meters right of the middle.
        public static Vector3 DriftAt(float s, float right = 0)
        {
            DriftLay();
            int i = Mathf.FloorToInt(s); float f = s - i;
            var p = Vector3.Lerp(driftP[Wrap(i)], driftP[Wrap(i + 1)], f);
            return right == 0 ? p : p + Quaternion.Euler(0, DriftHeading(s), 0) * Vector3.right * right;
        }
        public static float DriftHeading(float s) { DriftLay(); int i = Mathf.FloorToInt(s); return Mathf.LerpAngle(driftH[Wrap(i)], driftH[Wrap(i + 1)], s - i); }
        /// Degrees of turn per meter, right is positive.
        public static float DriftBend(int s) { DriftLay(); return driftK[Wrap(s)]; }

        /// Where on the lap a point is, looking near the last place (or everywhere when from is negative).
        public static int DriftNear(Vector3 p, int from, out float right)
        {
            DriftLay();
            int best = 0; float bd = float.MaxValue;
            int a = from < 0 ? 0 : from - 6, b = from < 0 ? driftP.Length - 1 : from + 16;
            for (int i = a; i <= b; i++) { var d = driftP[Wrap(i)] - p; d.y = 0; if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = Wrap(i); } }
            right = Vector3.Dot(p - driftP[best], Quaternion.Euler(0, driftH[best], 0) * Vector3.right);
            return best;
        }

        static void DriftLay()
        {
            if (driftP != null) return;
            int n = DriftShape.Length / 2;
            Vector3 C(int i) { i = ((i % n) + n) % n; return new Vector3(DriftShape[i * 2], 0, DriftShape[i * 2 + 1]); }
            var fine = new List<Vector3>();
            for (int i = 0; i < n; i++)
                for (int j = 0; j < 40; j++)
                {
                    float t = j / 40f, u = 1 - t;
                    fine.Add((u * u * u * C(i - 1) + (3 * t * t * t - 6 * t * t + 4) * C(i) + (-3 * t * t * t + 3 * t * t + 3 * t + 1) * C(i + 1) + t * t * t * C(i + 2)) / 6);
                }
            fine.Add(fine[0]);
            var at = new float[fine.Count];
            for (int i = 1; i < fine.Count; i++) at[i] = at[i - 1] + (fine[i] - fine[i - 1]).magnitude;
            float len = at[at.Length - 1]; int m = Mathf.RoundToInt(len);
            var p = new Vector3[m];
            for (int i = 0, k = 0; i < m; i++)
            {
                float s = i * len / m;
                while (at[k + 1] < s) k++;
                p[i] = Vector3.Lerp(fine[k], fine[k + 1], (s - at[k]) / (at[k + 1] - at[k]));
            }
            var h = new float[m]; var bend = new float[m];
            for (int i = 0; i < m; i++) { var d = p[(i + 1) % m] - p[(i + m - 1) % m]; h[i] = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
            for (int i = 0; i < m; i++) bend[i] = Mathf.DeltaAngle(h[(i + m - 3) % m], h[(i + 3) % m]) / 6;
            driftH = h; driftK = bend; driftP = p;
        }

        /// Pit spots for the regulars' cars, nose out toward the aisle.
        public static Vector3 DriftPit(int i) => new Vector3(-392 + i * 14, 0, 374);

        void DriftRoads()
        {
            Roads.Add(new Road { Name = "Sidewinder Way", Horizontal = false, At = DriftGateX, From = 372, To = 400, Width = 12 });
        }

        public readonly Renderer[] DriftPosts = new Renderer[7];       // the clipping posts' lamps, by mark
        public readonly Renderer[] DriftZones = new Renderer[7];       // the painted zones, by mark
        static Material postIdle, postHit, zoneIdle, zoneHit;

        /// Lights a mark up once you've hit it.
        public void SetDriftMark(int i, bool hit)
        {
            if (DriftPosts[i] != null) DriftPosts[i].sharedMaterial = hit ? postHit : postIdle;
            if (DriftZones[i] != null) DriftZones[i].sharedMaterial = hit ? zoneHit : zoneIdle;
        }

        void DriftPark()
        {
            var holder = new GameObject("Sidewinder Drift Park").transform;
            holder.SetParent(root, false);
            var tar = Look.Asphalt();
            var pad = Look.Concrete(0.25f);
            var white = Shapes.Mat(Shapes.Hex("#F4F3EF"), 0.35f);
            var red = Shapes.Mat(Shapes.Hex("#E5484D"), 0.4f);
            var black = Shapes.Mat(Shapes.Hex("#16181D"), 0.5f);
            var rubber = Shapes.Mat(Shapes.Hex("#1C1D20"), 0.45f);
            var steel = Shapes.Mat(Shapes.Hex("#5A616D"), 0.55f);
            var glass = Shapes.Mat(Shapes.Hex("#8FB4CC"), 0.92f);
            var teal = Shapes.Mat(Shapes.Hex("#12B5A6"), 0.4f);
            var violet = Shapes.Mat(Shapes.Hex("#6B4DE6"), 0.4f);
            var lamp = Shapes.Glow(Shapes.Hex("#FFF4D6"));
            postIdle = Shapes.Glow(Shapes.Hex("#FF8A1E")); postHit = Shapes.Glow(Shapes.Hex("#35F08A"));
            zoneIdle = Shapes.Mat(Shapes.Hex("#C04CFF"), 0.3f); zoneHit = Shapes.Glow(Shapes.Hex("#35F08A"));
            var A = DriftArea;
            int len = DriftLength;

            Map.Add((A, Shapes.Hex("#7E9A6C"), 1));
            for (int s = 0; s < len; s += 9) { var c = DriftAt(s); Map.Add((new Rect(c.x - 6, c.z - 6, 12, 12), Shapes.Hex("#555A63"), 2)); }
            Map.Add((DriftPits, MapLot, 2));
            Pins.Add((new Vector2(DriftGateX, 372), Shapes.Hex("#C04CFF"), "Sidewinder Drift Park"));
            Parking.Add(A);                                             // no tickets, and no gas station dropped in the infield

            var k = new Kit();
            void Flush(string name, bool shadows = true) { k.Build(holder, name, shadows); k = new Kit(); }
            // A piece of road surface between two offsets, following the course.
            void Band(Material m, float s0, float s1, float l, float r, float y, float uv = 0.5f, float step = 3)
            {
                for (float s = s0; s < s1 - 0.01f; s += step)
                {
                    float e = Mathf.Min(s + step, s1);
                    Vector3 a = DriftAt(s, l), b = DriftAt(e, l), c = DriftAt(e, r), d = DriftAt(s, r);
                    a.y = b.y = c.y = d.y = y;
                    Vector2 U(Vector3 v) => new Vector2(v.x, v.z) * uv;
                    k.Quad(m, a, b, c, d, U(a), U(b), U(c), U(d));
                }
            }

            // ----- The track, in sections so what's behind you isn't drawn.
            for (int s = 0; s < len; s += 90)
            {
                float e = Mathf.Min(s + 90, len);
                Band(tar, s, e, -DriftHalf, DriftHalf, 0.02f);
                Band(white, s, e, -DriftHalf + 0.15f, -DriftHalf + 0.33f, 0.036f);
                Band(white, s, e, DriftHalf - 0.33f, DriftHalf - 0.15f, 0.036f);
                Flush("Drift track", false);
            }
            k.Ground(tar, DriftPits, 0.018f, 0.5f);
            k.Ground(tar, Rect.MinMaxRect(DriftGateX - 22, 341, DriftGateX + 22, 353), 0.017f, 0.5f);   // the way on and off the track
            Flush("Pit lane", false);

            foreach (var (from, to, turn) in DriftCorners)
            {
                // Paved run-off on the outside, curbs on the inside, and years of rubber down the middle.
                float o0 = turn > 0 ? -DriftHalf - 3.5f : DriftHalf, o1 = turn > 0 ? -DriftHalf : DriftHalf + 3.5f;
                Band(pad, from, to, o0, o1, 0.015f);
                for (int s = from; s < to; s += 2)
                    Band((s / 2) % 2 == 0 ? red : white, s, s + 2, turn > 0 ? DriftHalf : -DriftHalf - 0.9f, turn > 0 ? DriftHalf + 0.9f : -DriftHalf, 0.04f, 0.5f, 2);
                for (int j = 0; j < 4; j++)
                {
                    float mid = (from + to) / 2f, reach = (to - from) * (0.52f - j * 0.05f), lane = -turn * (2.6f - j * 1.5f);
                    Band(rubber, mid - reach, mid + reach, lane - 0.16f, lane + 0.16f, 0.027f);
                    Band(rubber, mid - reach + 5, mid + reach - 3, lane + 0.9f, lane + 1.2f, 0.027f);
                }
                Flush("Corner", false);
                // Tires stacked along the outside.
                for (float s = from + 4; s < to - 2; s += 2.6f)
                {
                    var p = DriftAt(s, -turn * (DriftHalf + 5.2f));
                    if (!Shrink(A, 3).Contains(new Vector2(p.x, p.z)) || DriftPits.Contains(new Vector2(p.x, p.z)) || (Mathf.Abs(p.x - DriftGateX) < 24 && p.z > 335)) continue;
                    for (int j = 0; j < 3; j++) k.Cyl(j == 1 ? white : (int)(s / 2.6f) % 6 < 3 ? black : violet, p + V(0, j * 0.32f, 0), 0.62f, 0.31f, 10, j == 2);
                    Solids.Add(new Rect(p.x - 0.62f, p.z - 0.62f, 1.24f, 1.24f));
                }
                Flush("Tire wall");
            }

            // ----- What the judges look at: posts to kiss with the nose, zones to fill with the tail.
            for (int i = 0; i < DriftMarks.Length; i++)
            {
                var (from, to, side) = DriftMarks[i];
                if (from == to)
                {
                    var p = DriftAt(from, side * (DriftHalf + 0.25f));
                    k.Cyl(black, p, 0.3f, 0.12f, 12);
                    k.Cyl(white, p + V(0, 0.12f, 0), 0.13f, 1.0f, 10, true, 0.5f, 0.1f);
                    Flush("Clip post");
                    DriftPosts[i] = Shapes.Ball(holder, p + V(0, 1.3f, 0), 0.42f, postIdle, "Clip lamp").GetComponent<Renderer>();
                }
                else
                {
                    float a = side > 0 ? 3.2f : -DriftHalf + 0.5f, b = side > 0 ? DriftHalf - 0.5f : -3.2f;
                    // Diagonal stripes inside a painted outline.
                    Band(zoneIdle, from, to, a, a + 0.22f, 0.034f); Band(zoneIdle, from, to, b - 0.22f, b, 0.034f);
                    for (float s = from; s <= to; s += 3.2f)
                    {
                        Vector3 p = DriftAt(s, a), q = DriftAt(s + 1.1f, a), r = DriftAt(s + 2.8f, b), t = DriftAt(s + 1.7f, b);
                        p.y = q.y = r.y = t.y = 0.034f;
                        k.Quad(zoneIdle, p, q, r, t, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    }
                    var g = k.Build(holder, "Zone", false); k = new Kit();
                    DriftZones[i] = g.GetComponentInChildren<Renderer>();
                }
            }
            // Start line and finish line.
            foreach (int line in new[] { 38, DriftEnd })
            {
                for (int i = 0; i < 16; i++) for (int j = 0; j < 2; j++)
                        k.Box((i + j) % 2 == 0 ? white : black, DriftAt(line + j * 0.8f, -6 + i * 0.8f) + V(0, 0.036f, 0), V(0.8f, 0.01f, 0.8f), DriftHeading(line), 0.5f);
                Flush("Line", false);
            }

            // ----- The fence.
            void Fence(Vector3 a, Vector3 b)
            {
                var d = b - a; bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z); float n = d.magnitude;
                k.Block(steel, (a + b) / 2, alongX ? V(n, 2.2f, 0.16f) : V(0.16f, 2.2f, n), 0, 0.5f);
                k.Box(teal, (a + b) / 2 + V(0, 2.25f, 0), alongX ? V(n, 0.14f, 0.24f) : V(0.24f, 0.14f, n), 0, 0.5f);
                Flush("Park fence");
                Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.5f, Mathf.Min(a.z, b.z) - 0.5f, Mathf.Max(a.x, b.x) + 0.5f, Mathf.Max(a.z, b.z) + 0.5f));
            }
            Fence(V(A.xMin, 0, A.yMax), V(DriftGateX - 9, 0, A.yMax));
            Fence(V(DriftGateX + 9, 0, A.yMax), V(A.xMax, 0, A.yMax));
            Fence(V(A.xMin, 0, A.yMin), V(A.xMin, 0, A.yMax));
            Fence(V(A.xMax, 0, A.yMin), V(A.xMax, 0, A.yMax));
            Fence(V(A.xMin, 0, A.yMin), V(A.xMax, 0, A.yMin));

            // ----- The gate, facing the Pass.
            foreach (int s in new[] { -1, 1 })
            {
                k.Block(violet, V(DriftGateX + s * 9, 0, A.yMax), V(1.4f, 8.4f, 1.4f), 0, 0.5f);
                Solids.Add(new Rect(DriftGateX + s * 9 - 0.7f, A.yMax - 0.7f, 1.4f, 1.4f));
            }
            k.Box(black, V(DriftGateX, 7.4f, A.yMax), V(19.4f, 2.1f, 0.8f), 0, 0.5f, true, true);
            Sign(V(DriftGateX, 7.4f, A.yMax + 0.5f), 0, "SIDEWINDER DRIFT PARK", "#6B4DE6", 16f, 1.6f, holder);
            Sign(V(DriftGateX, 7.4f, A.yMax - 0.5f), 180, "KEEP IT SIDEWAYS", "#16181D", 13f, 1.3f, holder);
            Flush("Park gate");

            // ----- Pit row.
            string[] tents = { "#12B5A6", "#6B4DE6", "#F2C14E", "#E5484D", "#2D6CDF", "#22242B" };
            for (int i = 0; i < tents.Length; i++)
            {
                var p = DriftPit(i);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    {
                        var c = p + V(sx * 2.8f, 0, sz * 3.4f);
                        k.Block(white, c, V(0.1f, 2.7f, 0.1f), 0, 0.5f);
                        Solids.Add(new Rect(c.x - 0.12f, c.z - 0.12f, 0.24f, 0.24f));
                    }
                k.Hip(Shapes.Mat(Shapes.Hex(tents[i]), 0.2f), p + V(0, 2.7f, 0), 5.8f, 7, 1.1f, 90, 0.2f);
                k.Block(teal, p + V(-1.9f, 0, 4.4f), V(1.1f, 1.0f, 0.5f), 0, 0.5f);
                for (int j = 0; j < 4; j++) k.Cyl(black, p + V(1.7f, j * 0.28f, 4.5f), 0.36f, 0.26f, 12);
                Solids.Add(Rect.MinMaxRect(p.x - 2.5f, p.z + 4.1f, p.x + 2.1f, p.z + 4.9f));
            }
            Flush("Pit row");

            // ----- The judges' tower in the infield, with a view of every corner.
            var jt = V(-262, 0, 232);
            k.Block(white, jt, V(6, 6.5f, 6), 0, 0.5f);
            k.Box(violet, jt + V(0, 6.6f, 0), V(8.6f, 0.3f, 8.6f), 0, 0.5f, true, true);
            k.Box(glass, jt + V(0, 8.1f, 0), V(8, 2.7f, 8), 0, 0.5f);
            k.Box(black, jt + V(0, 9.7f, 0), V(9.2f, 0.4f, 9.2f), 0, 0.5f, true, true);
            Sign(jt + V(3.06f, 4.6f, 0), 90, "JUDGES", "#6B4DE6", 4.6f, 1.1f, holder);
            Sign(jt + V(-3.06f, 4.6f, 0), 270, "JUDGES", "#6B4DE6", 4.6f, 1.1f, holder);
            Solids.Add(new Rect(jt.x - 3, jt.z - 3, 6, 6));
            Flush("Judges' tower");

            // ----- Shipping containers: stacked in the infield and inside the hairpin.
            string[] boxes = { "#C8502E", "#1F6F8B", "#D9A72E", "#3E7D4E", "#6B4DE6", "#B5B9C1" };
            void Crate(float x, float z, float yaw, int up, int hue)
            {
                var paint = Shapes.Mat(Shapes.Hex(boxes[hue % boxes.Length]), 0.3f); var rib = Shapes.Mat(Shapes.Hex(boxes[hue % boxes.Length]) * 0.8f, 0.3f);
                var c = V(x, up * 2.6f, z); var r = Quaternion.Euler(0, yaw, 0);
                k.Block(paint, c, V(12.2f, 2.58f, 2.44f), yaw, 0.5f);
                for (float d = -5.6f; d <= 5.7f; d += 0.8f) foreach (int s in new[] { -1, 1 }) k.Block(rib, c + r * V(d, 0.12f, s * 1.24f), V(0.3f, 2.3f, 0.06f), yaw, 0.5f, false);
                if (up == 0) Solids.Add(yaw == 0 ? new Rect(x - 6.1f, z - 1.22f, 12.2f, 2.44f) : new Rect(x - 1.22f, z - 6.1f, 2.44f, 12.2f));
            }
            Crate(-248, 188, 90, 0, 0); Crate(-248, 188, 90, 1, 1); Crate(-251, 188, 90, 0, 2); Crate(-248, 201, 90, 0, 3);
            Crate(-336, 158, 0, 0, 1); Crate(-336, 158, 0, 1, 4); Crate(-336, 161, 0, 0, 2); Crate(-336, 146, 90, 0, 0);
            Crate(-360, 268, 0, 0, 5); Crate(-347, 268, 0, 0, 0); Crate(-354, 268, 0, 1, 3);
            Sign(V(-246.7f, 3.9f, 188), 90, "SIDEWINDER", "#0F1116", 11.5f, 2.2f, holder);
            Sign(V(-336, 3.9f, 162.3f), 0, "PUMP & GO  ·  ROW MOTORS", "#0F1116", 11.5f, 1.8f, holder);
            Flush("Containers");

            // ----- The grandstand along the first corner's run-up.
            Grandstand(k, -204.5f, 160, 262, 1);
            Flush("Drift grandstand");

            // ----- Floodlight poles round the lap.
            for (int s = 20; s < len; s += 66)
            {
                float side = DriftBend(s) > 0 ? -1 : 1;
                var p = DriftAt(s, side * (DriftHalf + 7.4f));
                if (!Shrink(A, 1.5f).Contains(new Vector2(p.x, p.z)) || (p.x > -207 && p.z > 156 && p.z < 266) || DriftPits.Contains(new Vector2(p.x, p.z)) || (Mathf.Abs(p.x - DriftGateX) < 24 && p.z > 335)) continue;
                var yaw = Quaternion.Euler(0, DriftHeading(s), 0);
                k.Beside(t => PocketPet.Pole.Stand(t, "drift" + side, p, yaw, 11.2f, Vector3.forward, LampGlows, (post, bulb, glare) =>
                {
                    post.Cyl(steel, Vector3.zero, 0.16f, 11, 8, true, 0.5f, 0.1f); post.Box(steel, V(0, 11, 0), V(0.3f, 0.9f, 2.6f), 0, 0.5f, true, true);
                    bulb.Box(lamp, V(-side * 0.2f, 10.95f, 0), V(0.1f, 0.7f, 2.4f), 0, 0.5f, true, true);
                }));
                Solids.Add(new Rect(p.x - 0.2f, p.z - 0.2f, 0.4f, 0.4f));
            }
            Flush("Park light poles");
        }
    }
}
