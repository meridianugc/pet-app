using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Redline Dragway: a full quarter mile, north off Pinecrest Pass just west of the Stack.
    /// A paddock with pit tents, two concrete-walled lanes with a water box, the Christmas tree
    /// between them, grandstands both sides, a timing tower, a checkered finish arch, LED
    /// scoreboards, a long shutdown area with a sand trap, and a return road back to the pits.
    public partial class Town
    {
        public static readonly Rect StripArea = Rect.MinMaxRect(-404, 412, -232, 1222);
        public const float StripX = -310, StripLane = 4.5f, StripBoxZ = 524, StripStart = 545, StripMile = 402.34f;
        public const float StripFinish = StripStart + StripMile, StripStop = 1168, StripEndZ = 1190, StripRoadX = -336, StripReturnX = -344;
        public static readonly Vector3 StripDesk = new Vector3(-318, 0, 427);

        /// Pit spots for the regulars' cars (they face the aisle).
        public static Vector3 StripPit(int i) => new Vector3(i < 4 ? -392 + i * 12 : -284 + (i - 4) * 12, 0, 468);

        /// Is this point on one of the two lanes (or the shutdown area)?
        public static bool OnStrip(Vector3 p) => p.z > 495 && p.z < StripEndZ && Mathf.Abs(p.x - StripX) < 9.6f;

        public readonly List<Light> StripLights = new List<Light>();

        class TreeSide { public Renderer Pre, Stage, Green, Red; public Renderer[] Amber; }
        readonly TreeSide[] tree = new TreeSide[2];   // 0 left lane, 1 right lane
        readonly Text[] stripBoards = new Text[2];
        static Material treeOff, treeWhite, treeAmber, treeGreen, treeRed;

        static bool NearStrip(float x, float z, float pad) =>
            x > StripArea.xMin - pad && x < StripArea.xMax + pad && z > StripArea.yMin - pad && z < StripArea.yMax + pad;

        void StripRoads()
        {
            Roads.Add(new Road { Name = "Dragway Road", Horizontal = false, At = StripRoadX, From = 400, To = 452, Width = 12 });
        }

        void DragStrip()
        {
            var holder = new GameObject("Redline Dragway").transform;
            holder.SetParent(root, false);
            var tar = Look.Asphalt();
            var pad = Look.Concrete(0.25f);
            var rubber = Shapes.Mat(Shapes.Hex("#1C1D20"), 0.45f);
            var wet = Shapes.Mat(Shapes.Hex("#2C3138"), 0.95f);
            var paint = Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f);
            var gold = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f);
            var wall = Shapes.Mat(Shapes.Hex("#D9D6CF"), 0.2f);
            var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.4f);
            var black = Shapes.Mat(Shapes.Hex("#16181D"), 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#5A616D"), 0.55f);
            var sand = Shapes.Mat(Shapes.Hex("#D8BF8C"), 0.05f);
            var glass = Shapes.Mat(Shapes.Hex("#8FB4CC"), 0.92f);
            var white = Shapes.Mat(Shapes.Hex("#F4F3EF"), 0.35f);
            var lamp = Shapes.Glow(Shapes.Hex("#FFF4D6"));
            var A = StripArea;
            float left = StripX - StripLane, right = StripX + StripLane;

            Map.Add((A, Shapes.Hex("#7E9A6C"), 1));
            Map.Add((Rect.MinMaxRect(A.xMin + 4, A.yMin + 2, A.xMax - 4, 486), MapLot, 2));
            Map.Add((Rect.MinMaxRect(StripX - 9, 486, StripX + 9, StripEndZ), Shapes.Hex("#555A63"), 2));
            Map.Add((Rect.MinMaxRect(StripReturnX - 4, 486, StripReturnX + 4, StripEndZ), MapRoad, 2));
            Pins.Add((new Vector2(StripRoadX, 440), Shapes.Hex("#E5484D"), "Redline Dragway"));
            Parking.Add(Rect.MinMaxRect(A.xMin + 2, 404, A.xMax - 2, StripEndZ));   // no street-parking tickets in here

            // ----- Ground, in sections so what's behind you isn't drawn.
            var k = new Kit();
            void Flush(string name, bool shadows = true) { k.Build(holder, name, shadows); }
            k.Ground(tar, Rect.MinMaxRect(A.xMin + 2, A.yMin + 1, A.xMax - 2, 486), 0.018f, 0.25f);
            k.Ground(tar, Rect.MinMaxRect(StripRoadX - 10, 486, StripX + 9.2f, 500), 0.018f, 0.25f);
            // Painted arrows and lane numbers lead from the gate to the staging lanes.
            for (int i = 0; i < 4; i++) k.Box(gold, V(StripRoadX + i * 7f, 0.03f, 459 + i * 9f), V(0.5f, 0.01f, 4.5f), 38, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                var p = StripPit(i);
                foreach (int s in new[] { -1, 1 }) k.Box(paint, p + V(s * 3.4f, 0.03f, 0), V(0.14f, 0.01f, 8), 0, 0.5f);
            }
            Flush("Paddock ground", false);

            for (float z = 486; z < StripEndZ; z += 88)
            {
                float z1 = Mathf.Min(z + 88, StripEndZ);
                k.Ground(tar, Rect.MinMaxRect(StripReturnX - 4, z, StripReturnX + 4, z1), 0.018f, 0.25f);
                float a = Mathf.Max(z, 500);
                // The first stretch is sticky concrete, asphalt after that.
                if (a < z1)
                {
                    float c1 = Mathf.Min(z1, 640);
                    if (a < c1) k.Ground(pad, Rect.MinMaxRect(StripX - 9.2f, a, StripX + 9.2f, c1), 0.02f, 0.25f);
                    if (Mathf.Max(a, 640) < z1) k.Ground(tar, Rect.MinMaxRect(StripX - 9.2f, Mathf.Max(a, 640), StripX + 9.2f, z1), 0.02f, 0.25f);
                    foreach (float x in new[] { StripX - 8.7f, StripX + 8.7f }) k.Box(paint, V(x, 0.034f, (a + z1) / 2), V(0.18f, 0.01f, z1 - a), 0, 0.5f);
                    for (float s = Mathf.Max(a, StripStart); s + 3 < Mathf.Min(z1, StripFinish); s += 7.5f) k.Box(gold, V(StripX, 0.034f, s + 1.5f), V(0.22f, 0.01f, 3.4f), 0, 0.5f);
                    // Two dark grooves of laid-down rubber in each lane, fading out down track.
                    if (a < 860) foreach (float x in new[] { left, right })
                        foreach (int s in new[] { -1, 1 })
                        {
                            float from = Mathf.Max(a, StripBoxZ + 3), to = Mathf.Min(z1, 860);
                            if (to > from) k.Box(rubber, V(x + s * 0.78f, 0.027f, (from + to) / 2), V(Mathf.Lerp(0.55f, 0.2f, Mathf.InverseLerp(520, 860, from)), 0.008f, to - from), 0, 0.5f);
                        }
                }
                for (float s = z + 2; s + 3 < z1; s += 9) k.Box(gold, V(StripReturnX, 0.03f, s + 1.5f), V(0.14f, 0.01f, 3), 0, 0.5f);
                Flush("Track", false);
            }
            // Water box, staging beams, start line, finish checkers, sand trap.
            foreach (float x in new[] { left, right })
            {
                k.Box(wet, V(x, 0.03f, StripBoxZ), V(4.6f, 0.012f, 5.5f), 0, 0.5f);
                k.Box(paint, V(x, 0.036f, StripStart), V(7.4f, 0.01f, 0.35f), 0, 0.5f);
                k.Box(paint, V(x, 0.036f, StripStart - 0.9f), V(7.4f, 0.01f, 0.1f), 0, 0.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(black, V(x + s * 3.75f, 0.12f, StripStart), V(0.18f, 0.24f, 0.3f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#FF5A3C")), V(x + s * 3.65f, 0.13f, StripStart), V(0.02f, 0.06f, 0.06f), 0, 0.5f);
                }
            }
            for (int i = 0; i < 22; i++)
                for (int j = 0; j < 3; j++)
                    k.Box((i + j) % 2 == 0 ? white : black, V(StripX - 8.4f + i * 0.8f, 0.036f, StripFinish + 0.4f + j * 0.8f), V(0.8f, 0.01f, 0.8f), 0, 0.5f);
            k.Ground(sand, Rect.MinMaxRect(StripX - 12, StripEndZ, StripX + 12, 1212), 0.03f, 0.25f);
            Flush("Track markings", false);

            // ----- Concrete walls down both sides of the track (the left one opens at the turnoff).
            const float Turn0 = 1164, Turn1 = 1188;
            void Barrier(float x, float z0, float z1, int outward)
            {
                for (float z = z0; z < z1 - 0.1f; z += 88)
                {
                    float e = Mathf.Min(z + 88, z1);
                    k.Block(wall, V(x + outward * 0.25f, 0, (z + e) / 2), V(0.5f, 1.0f, e - z), 0, 0.5f);
                    k.Box(red, V(x + outward * 0.25f, 0.88f, (z + e) / 2), V(0.52f, 0.16f, e - z), 0, 0.5f);
                    Flush("Track wall");
                }
                // Thicker than it looks, on the outside, so a fast car can't skip through it.
                float inner = x, outer = x + outward * 1.3f;
                Solids.Add(Rect.MinMaxRect(Mathf.Min(inner, outer), z0, Mathf.Max(inner, outer), z1));
            }
            Barrier(StripX + 9.4f, 500, 1212, 1);
            Barrier(StripX - 9.4f, 500, Turn0, -1);
            Barrier(StripX - 9.4f, Turn1, 1212, -1);
            k.Ground(tar, Rect.MinMaxRect(StripReturnX + 4, Turn0, StripX - 9.2f, Turn1), 0.018f, 0.25f);
            Flush("Turnoff", false);
            Solids.Add(Rect.MinMaxRect(StripX - 14, 1211, StripX + 14, 1215));
            // Stacks of tires at the very end.
            for (int i = 0; i < 16; i++)
                for (int j = 0; j < 3; j++) k.Cyl(j == 1 ? white : black, V(StripX - 9 + i * 1.2f, j * 0.34f, 1211.6f), 0.55f, 0.33f, 10, true);
            Flush("Tire wall");

            // ----- The fence round the grounds, with sponsor banners.
            void Fence(Vector3 a, Vector3 b)
            {
                var d = b - a; bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z); float len = d.magnitude;
                for (float s = 0; s < len - 0.1f; s += 90)
                {
                    float n = Mathf.Min(90, len - s); var c = a + d.normalized * (s + n / 2);
                    k.Block(steel, c, alongX ? V(n, 2.4f, 0.16f) : V(0.16f, 2.4f, n), 0, 0.5f);
                    k.Box(red, c + V(0, 2.45f, 0), alongX ? V(n, 0.14f, 0.24f) : V(0.24f, 0.14f, n), 0, 0.5f);
                    Flush("Dragway fence");
                }
                Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.5f, Mathf.Min(a.z, b.z) - 0.5f, Mathf.Max(a.x, b.x) + 0.5f, Mathf.Max(a.z, b.z) + 0.5f));
            }
            Fence(V(A.xMin, 0, A.yMin), V(StripRoadX - 9, 0, A.yMin));
            Fence(V(StripRoadX + 9, 0, A.yMin), V(A.xMax, 0, A.yMin));
            Fence(V(A.xMin, 0, A.yMin), V(A.xMin, 0, A.yMax));
            Fence(V(A.xMax, 0, A.yMin), V(A.xMax, 0, A.yMax));
            Fence(V(A.xMin, 0, A.yMax), V(A.xMax, 0, A.yMax));

            // The gate: an arch over the way in.
            foreach (int s in new[] { -1, 1 })
            {
                k.Block(black, V(StripRoadX + s * 9, 0, A.yMin), V(1.2f, 8.2f, 1.2f), 0, 0.5f);
                k.Box(red, V(StripRoadX + s * 9, 5.2f, A.yMin), V(1.26f, 0.5f, 1.26f), 0, 0.5f);
                Solids.Add(new Rect(StripRoadX + s * 9 - 0.6f, A.yMin - 0.6f, 1.2f, 1.2f));
            }
            k.Box(black, V(StripRoadX, 7.4f, A.yMin), V(19.2f, 1.9f, 0.8f), 0, 0.5f, true, true);
            Sign(V(StripRoadX, 7.4f, A.yMin - 0.5f), 180, "REDLINE DRAGWAY", "#C8322B", 15f, 1.5f, holder);
            Sign(V(StripRoadX, 7.4f, A.yMin + 0.5f), 0, "DRIVE SAFE  ·  SEE YOU NEXT WEEK", "#16181D", 15f, 1.2f, holder);

            // ----- Pit tents for the regulars.
            string[] tents = { "#C8322B", "#2D6CDF", "#F2C14E", "#3E9E5C", "#8E6CDE", "#E07A1F", "#1F9EA8", "#22242B" };
            for (int i = 0; i < 8; i++)
            {
                var p = StripPit(i);
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                    {
                        var c = p + V(sx * 2.6f, 0, sz * 3.4f);
                        k.Block(white, c, V(0.1f, 2.7f, 0.1f), 0, 0.5f);
                        Solids.Add(new Rect(c.x - 0.12f, c.z - 0.12f, 0.24f, 0.24f));
                    }
                k.Hip(Shapes.Mat(Shapes.Hex(tents[i]), 0.2f), p + V(0, 2.7f, 0), 5.4f, 7, 1.1f, 90, 0.2f);
                // A tool chest and a couple of spare slicks at the back.
                k.Block(red, p + V(-1.7f, 0, 3.9f), V(1.1f, 1.0f, 0.5f), 0, 0.5f);
                k.Box(steel, p + V(-1.7f, 1.02f, 3.9f), V(1.14f, 0.05f, 0.54f), 0, 0.5f);
                for (int j = 0; j < 3; j++) k.Cyl(black, p + V(1.6f, j * 0.3f, 4.0f), 0.38f, 0.28f, 12);
                Solids.Add(Rect.MinMaxRect(p.x - 2.3f, p.z + 3.55f, p.x + 2.05f, p.z + 4.4f));
            }
            // The race office by the gate, and a food trailer.
            k.Block(white, StripDesk + V(0, 0, 3.2f), V(6, 3, 3.6f), 0, 0.5f);
            k.Box(red, StripDesk + V(0, 3.1f, 3.0f), V(6.6f, 0.25f, 4.6f), 0, 0.5f, true, true);
            k.Box(glass, StripDesk + V(0, 1.75f, 1.38f), V(4.2f, 1.1f, 0.06f), 0, 0.5f);
            k.Block(black, StripDesk + V(0, 0, 1.2f), V(4.6f, 1.05f, 0.5f), 0, 0.5f);
            Sign(StripDesk + V(0, 2.65f, 1.3f), 180, "RACE OFFICE", "#C8322B", 4.2f, 0.6f, holder);
            Solids.Add(Rect.MinMaxRect(StripDesk.x - 3, StripDesk.z + 0.95f, StripDesk.x + 3, StripDesk.z + 5));
            var food = V(-256, 0, 432);
            k.Block(gold, food + V(0, 0.45f, 0), V(7.5f, 2.5f, 2.6f), 0, 0.5f);
            k.Box(black, food + V(0, 1.95f, -1.32f), V(4.6f, 1.0f, 0.05f), 0, 0.5f);
            k.Box(red, food + V(0, 2.62f, -1.95f), new Vector3(5, 0.08f, 1.3f), Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true);
            foreach (float x in new[] { -2.2f, 2.2f }) k.Tube(black, food + V(x, 0.42f, -1.35f), food + V(x, 0.42f, -1.05f), 0.4f, 12);
            Sign(food + V(0, 3.4f, -1.2f), 180, "BURNOUT BBQ", "#16181D", 5, 0.8f, holder);
            Solids.Add(new Rect(food.x - 3.8f, food.z - 1.4f, 7.6f, 2.8f));
            Flush("Paddock");

            // ----- Grandstands with a crowd.
            Grandstand(k, StripX + 13, 532, 632, 1); Flush("Grandstand east");
            Grandstand(k, StripReturnX - 7, 536, 616, -1); Flush("Grandstand west");
            Sign(V(StripX + 11.2f, 2.0f, 582), 270, "REDLINE DRAGWAY   ·   PUMP & GO RACE FUEL   ·   ROW MOTORS", "#16181D", 60, 1.1f, holder);

            // ----- Timing tower beside the start line.
            var t = V(StripX - 16.5f, 0, StripStart + 3);
            k.Block(white, t, V(7, 7.5f, 9), 0, 0.5f);
            k.Box(glass, t + V(0, 9.0f, 0), V(7.6f, 2.8f, 9.6f), 0, 0.5f);
            k.Box(red, t + V(0, 7.55f, 0), V(8, 0.3f, 10), 0, 0.5f, true, true);
            k.Box(black, t + V(0, 10.6f, 0), V(8.6f, 0.4f, 10.6f), 0, 0.5f, true, true);
            k.Cyl(steel, t + V(2, 10.8f, 2), 0.06f, 4, 6);
            foreach (float y in new[] { 2.2f, 5.2f }) for (float z = -3; z <= 3; z += 2) k.Box(glass, t + V(3.52f, y, z), V(0.05f, 1.3f, 1.2f), 0, 0.5f);
            Sign(t + V(0, 6.3f, -4.6f), 180, "TIMING", "#C8322B", 4.5f, 1.0f, holder);
            Solids.Add(new Rect(t.x - 3.5f, t.z - 4.5f, 7, 9));
            Flush("Timing tower");

            // ----- The finish arch.
            foreach (int s in new[] { -1, 1 }) k.Block(black, V(StripX + s * 10.6f, 0, StripFinish), V(0.8f, 8, 0.8f), 0, 0.5f);
            for (int i = 0; i < 28; i++) for (int j = 0; j < 2; j++)
                    k.Box((i + j) % 2 == 0 ? white : black, V(StripX - 10.8f + i * 0.8f, 7.2f + j * 0.8f, StripFinish), V(0.8f, 0.8f, 0.5f), 0, 0.5f, true, true);
            Flush("Finish arch");
            // Distance boards on the wall, and light towers down both sides.
            foreach (var (ft, text) in new[] { (60f, "60 FT"), (330f, "330 FT"), (660f, "1/8 MILE"), (1000f, "1000 FT"), (1320f, "1/4 MILE") })
                foreach (int s in new[] { -1, 1 })
                {
                    var p = V(StripX + s * 10.9f, 0, StripStart + ft * 0.3048f);
                    if (ft < 1320) k.Block(steel, p, V(0.12f, 2.2f, 0.12f), 0, 0.5f);
                    Sign(p + V(0, ft < 1320 ? 2.5f : 5.2f, -0.45f), 180, text, "#1E5FBF", 2.2f, 0.8f, holder);
                }
            for (float z = 512; z < 1190; z += 62)
                foreach (int s in new[] { -1, 1 })
                {
                    if (s < 0 && Mathf.Abs(z - t.z) < 8) continue;
                    var p = V(StripX + s * 11.8f, 0, z);
                    k.Beside(h => PocketPet.Pole.Stand(h, "strip" + s, p, Quaternion.identity, 12.2f, Vector3.forward, LampGlows, (post, bulb, glare) =>
                    {
                        post.Cyl(steel, Vector3.zero, 0.16f, 12, 8, true, 0.5f, 0.1f); post.Box(steel, V(-s * 0.4f, 12, 0), V(0.2f, 0.9f, 2.6f), 0, 0.5f, true, true);
                        bulb.Box(lamp, V(-s * 0.55f, 11.95f, 0), V(0.1f, 0.7f, 2.4f), 0, 0.5f, true, true);
                    }));
                    Solids.Add(new Rect(p.x - 0.2f, p.z - 0.2f, 0.4f, 0.4f));
                }
            Flush("Light towers");
            // Floodlights: the pits, the start, the finish. Brighter than street lamps, so night racing reads.
            foreach (var at in new[] { V(-374, 9, 452), V(-266, 9, 452), V(StripX, 9, 516), V(StripX, 9, 560), V(StripX, 9, 625), V(StripX, 9, StripFinish - 6), V(StripX, 9, StripFinish + 45) })
            {
                var l = new GameObject("Strip light").AddComponent<Light>();
                l.transform.SetParent(holder, false); l.transform.position = at;
                l.type = LightType.Point; l.range = 48; l.intensity = 0; l.color = Shapes.Hex("#FFF1D6"); l.shadows = LightShadows.None;
                l.enabled = false;
                StripLights.Add(l);
            }

            // ----- LED scoreboards past the finish, one for each lane.
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                var h = new GameObject("Scoreboard").transform; h.SetParent(holder, false);
                var p = V(StripX + s * 14.2f, 0, StripFinish + 26);
                foreach (int e in new[] { -1, 1 }) Shapes.Box(h, p + V(e * 2, 2, 0.3f), V(0.3f, 4, 0.3f), steel, "Leg");
                Shapes.Box(h, p + V(0, 5.8f, 0.25f), V(6.4f, 3.9f, 0.4f), black, "Case");
                Sign(p + V(0, 5.8f, 0), 180, "0.000\n0 MPH", "#0B0C10", 6, 3.5f, h);
                stripBoards[i] = h.GetComponentInChildren<Text>();
                if (stripBoards[i] != null) stripBoards[i].color = Shapes.Hex("#FF9F2E");
                Solids.Add(new Rect(p.x - 2.3f, p.z, 4.6f, 0.6f));
            }

            StripTreeLights(holder, black);
        }

        /// Rows of benches rising away from the track, a roof, and people in the seats.
        void Grandstand(Kit k, float front, float z0, float z1, int side)
        {
            var steel = Shapes.Mat(Shapes.Hex("#6A717D"), 0.5f);
            var bench = Shapes.Mat(Shapes.Hex("#C3C8CF"), 0.6f);
            var roof = Shapes.Mat(Shapes.Hex("#C8322B"), 0.35f);
            var shirts = new[] { "#D9443A", "#2D6CDF", "#F2C14E", "#F4F3EF", "#22242B", "#3E9E5C", "#E07A1F" };
            var skins = new[] { "#F0C9A6", "#C68E63", "#8A5A3A", "#5C3B28" };
            var rng = new System.Random(41 + side);
            const int Rows = 8;
            float zc = (z0 + z1) / 2, len = z1 - z0;
            for (int r = 0; r < Rows; r++)
            {
                float x = front + side * (r + 0.5f) * 0.95f, y = 0.5f + r * 0.45f;
                k.Block(steel, V(x, 0, zc), V(0.95f, y, len), 0, 0.5f);
                k.Box(bench, V(x + side * 0.22f, y + 0.4f, zc), V(0.4f, 0.08f, len - 1), 0, 0.5f, true, true);
                for (float z = z0 + 1; z < z1 - 1; z += 0.8f)
                {
                    if (rng.NextDouble() > 0.42) continue;
                    var shirt = Shapes.Mat(Shapes.Hex(shirts[rng.Next(shirts.Length)]), 0.1f);
                    var skin = Shapes.Mat(Shapes.Hex(skins[rng.Next(skins.Length)]), 0.2f);
                    var p = V(x + side * 0.2f, y + 0.42f, z + (float)rng.NextDouble() * 0.2f);
                    k.Cyl(shirt, p, 0.17f, 0.56f, 7, true, 0.5f, 0.2f);
                    k.Cyl(skin, p + V(0, 0.56f, 0), 0.06f, 0.08f, 5, false);
                    k.Dome(skin, p + V(0, 0.62f, 0), 0.115f, 0.24f, 7, 3);
                    k.Box(Shapes.Mat(Shapes.Hex("#2B3550"), 0.1f), p + V(-side * 0.3f, 0.02f, 0), V(0.5f, 0.15f, 0.32f), 0, 0.5f);
                }
            }
            float depth = Rows * 0.95f, back = front + side * depth;
            for (float z = z0 + 1; z <= z1 - 1 + 0.01f; z += (len - 2) / 5) k.Block(steel, V(back + side * 0.2f, 0, z), V(0.25f, 8, 0.25f), 0, 0.5f);
            k.Box(roof, V(front + side * depth * 0.55f, 7.9f, zc), new Vector3(depth + 2.4f, 0.22f, len + 1), Quaternion.Euler(0, 0, side * 5), Vector2.one * 0.5f, true, true);
            Solids.Add(Rect.MinMaxRect(Mathf.Min(front, back) - 0.1f, z0, Mathf.Max(front, back) + 0.4f, z1));
            Map.Add((Rect.MinMaxRect(Mathf.Min(front, back), z0, Mathf.Max(front, back), z1), MapBlock, 3));
        }

        // ---------- The Christmas tree ----------

        void StripTreeLights(Transform holder, Material black)
        {
            treeOff = Shapes.Mat(Shapes.Hex("#2B2E36"), 0.8f);
            treeWhite = Shapes.Glow(Shapes.Hex("#FFF3C4")); treeAmber = Shapes.Glow(Shapes.Hex("#FFAA1E"));
            treeGreen = Shapes.Glow(Shapes.Hex("#2BF06A")); treeRed = Shapes.Glow(Shapes.Hex("#FF2F2F"));
            var g = new GameObject("Christmas tree").transform;
            g.SetParent(holder, false);
            g.position = V(StripX, 0, StripStart + 9);
            Shapes.Box(g, V(0, 0.25f, 0.1f), V(0.9f, 0.5f, 0.6f), black, "Base");
            Shapes.Box(g, V(0, 1.7f, 0.1f), V(0.34f, 2.6f, 0.22f), black, "Mast");
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                Renderer Bulb(float x, float y, float d) => Shapes.Ball(g, V(s * x, y, -0.06f), d, treeOff, "Bulb").GetComponent<Renderer>();
                tree[i] = new TreeSide
                {
                    Pre = Bulb(0.3f, 2.95f, 0.13f), Stage = Bulb(0.3f, 2.72f, 0.13f),
                    Amber = new[] { Bulb(0.32f, 2.35f, 0.27f), Bulb(0.32f, 2.0f, 0.27f), Bulb(0.32f, 1.65f, 0.27f) },
                    Green = Bulb(0.32f, 1.28f, 0.27f), Red = Bulb(0.32f, 0.92f, 0.27f),
                };
            }
            Solids.Add(new Rect(StripX - 0.5f, StripStart + 8.7f, 1, 0.8f));
        }

        /// Lights one lane's side of the tree: amber 0 none, 1..3 which one is lit, 4 all three (the pro tree).
        public void SetTree(int lane, bool pre, bool stage, int amber, bool green, bool red)
        {
            var t = tree[lane];
            if (t == null) return;
            void Set(Renderer r, bool on, Material m) { var want = on ? m : treeOff; if (r.sharedMaterial != want) r.sharedMaterial = want; }
            Set(t.Pre, pre, treeWhite); Set(t.Stage, stage, treeWhite);
            for (int i = 0; i < 3; i++) Set(t.Amber[i], amber == i + 1 || amber == 4, treeAmber);
            Set(t.Green, green, treeGreen); Set(t.Red, red, treeRed);
        }

        public void SetStripBoard(int lane, string text)
        {
            if (stripBoards[lane] != null) stripBoards[lane].text = text;
        }
    }
}
