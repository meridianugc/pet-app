using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay International Circuit, at the north end of Exchange Avenue: the tarmac, kerbs,
    /// gravel and barriers follow the lap in Circuit. South of the main straight are the pit wall,
    /// ten garages you can see into, and the paddock you drive in through. The start gantry has five
    /// red lights; grandstands, big screens, sponsor bridges and light towers go round the lap.
    public partial class Town
    {
        public static readonly Vector3 PaddockSpot = new Vector3(1230, 0, 548);       // where your own car waits
        public static readonly Vector3 PodiumAt = new Vector3(1066, 0, 600);
        public readonly List<Light> CircuitLights = new List<Light>();
        readonly Renderer[] startLamps = new Renderer[10];
        Transform circuitRoot;
        static Material f1Red, f1Dark, f1Green;

        static bool NearCircuit(float x, float z, float pad) =>
            x > Circuit.Area.xMin - pad && x < Circuit.Area.xMax + pad && z > Circuit.Area.yMin - pad && z < Circuit.Area.yMax + pad;

        /// A team's garage slot: where the car stands (nose out, toward the pit lane).
        public static Vector3 Garage(int team, bool second) => new Vector3(FormulaRace.BoxX(team, second), 0, 598);

        void F1Circuit()
        {
            circuitRoot = new GameObject("Silver Bay International Circuit").transform;
            circuitRoot.SetParent(root, false);
            var holder = circuitRoot;
            var tar = Shapes.Mat(Shapes.Hex("#3C3F46"), 0.22f);
            var rubber = Shapes.Mat(Shapes.Hex("#2F3137"), 0.35f);
            var white = Shapes.Mat(Shapes.Hex("#F4F4F1"), 0.35f);
            var red = Shapes.Mat(Shapes.Hex("#D42B2B"), 0.4f);
            var blue = Shapes.Mat(Shapes.Hex("#1F55B5"), 0.4f);
            var teal = Shapes.Mat(Shapes.Hex("#1E8E9E"), 0.3f);
            var gravel = Shapes.Mat(Shapes.Hex("#CDB68A"), 0.04f);
            var mown = Shapes.Mat(Shapes.Hex("#6FA557"), 0.06f);
            var wall = Shapes.Mat(Shapes.Hex("#D8D7D2"), 0.2f);
            var black = Shapes.Mat(Shapes.Hex("#15171C"), 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#7C8492"), 0.6f);
            var glass = Shapes.Mat(Shapes.Hex("#7FA6C0"), 0.93f);
            var paper = Shapes.Mat(Shapes.Hex("#F6F5F1"), 0.35f);
            var gold = Shapes.Mat(Shapes.Hex("#F0C531"), 0.35f);
            var lamp = Shapes.Glow(Shapes.Hex("#FFF6E0"));
            var A = Circuit.Area;
            int N = Circuit.N; float step = Circuit.Step;
            var k = new Kit();
            GameObject Flush(string name, bool shadows = true) => k.Build(holder, name, shadows);

            // ----- The map: the lap in small overlapping squares.
            Map.Add((A, Shapes.Hex("#7E9A6C"), 1));
            for (int i = 0; i < N; i += 5) Map.Add((new Rect(Circuit.C[i].x - 7, Circuit.C[i].y - 7, 14, 14), Shapes.Hex("#454A55"), 3));
            Map.Add((Rect.MinMaxRect(1086, 512, 1398, 582), MapLot, 2));
            Map.Add((Rect.MinMaxRect(1100, 586, 1362, 606), MapBlock, 3));
            Pins.Add((new Vector2(PaddockSpot.x, 540), Shapes.Hex("#E5484D"), "Silver Bay Circuit"));
            Parking.Add(Rect.MinMaxRect(1086, 505, 1398, 584));

            // ----- Ribbons that follow the lap.
            Vector3 At(int i, float off, float y) { i = (i % N + N) % N; var t = Circuit.T[i]; return new Vector3(Circuit.C[i].x - t.y * off, y, Circuit.C[i].y + t.x * off); }
            void Strip(Material m, int i, int n, float l0, float r0, float l1, float r1, float y, float uv = 0.5f)
            {
                Vector3 a = At(i, l0, y), b = At(i + n, l1, y), c = At(i + n, r1, y), d = At(i, r0, y);
                k.Quad(m, a, b, c, d, new Vector2(a.x, a.z) * uv, new Vector2(b.x, b.z) * uv, new Vector2(c.x, c.z) * uv, new Vector2(d.x, d.z) * uv);
            }
            // A wall face along the lap, seen from the track. side: 1 left, -1 right.
            void Face(Material m, int i, int n, int side, float w0, float w1, float y0, float y1)
            {
                Vector3 a = At(i, side * w0, y0), b = At(i, side * w0, y1), c = At(i + n, side * w1, y1), d = At(i + n, side * w1, y0);
                if (side > 0) k.Face(m, a, b, c, d, Vector2.one * 0.5f); else k.Face(m, d, c, b, a, Vector2.one * 0.5f);
            }
            // How bent the track is around here (kerbs and gravel go by it): + left.
            var bend = new float[N];
            for (int i = 0; i < N; i++) { float s = 0; for (int j = -6; j <= 6; j++) s += Circuit.K[((i + j) % N + N) % N]; bend[i] = s / 13; }
            bool InPits(int i) { var c = Circuit.C[i % N]; return c.y < Circuit.StraightZ + 4 && c.x > 960 && c.x < 1475; }
            bool WallGap(int i) { var c = Circuit.C[i % N]; return InPits(i) && (c.x < 1028 || c.x > 1404); }

            const int Chunk = 60;
            for (int from = 0; from < N; from += Chunk)
            {
                int to = Mathf.Min(from + Chunk, N);
                for (int i = from; i < to; i += 2)
                {
                    int n = Mathf.Min(2, to - i);
                    float H = Circuit.Half;
                    Strip(tar, i, n, H, -H, H, -H, 0.02f);
                    // The dark line everybody drives: where the rubber goes down.
                    float o0 = Circuit.Line[i], o1 = Circuit.Line[(i + n) % N];
                    foreach (float g in new[] { -0.72f, 0.72f }) Strip(rubber, i, n, o0 + g + 0.42f, o0 + g - 0.42f, o1 + g + 0.42f, o1 + g - 0.42f, 0.028f);
                    foreach (int s in new[] { 1, -1 })
                    {
                        float e = s * (H - 0.12f);
                        Strip(white, i, n, e + 0.1f, e - 0.1f, e + 0.1f, e - 0.1f, 0.036f);
                        float ww0 = (s > 0 ? Circuit.WallL : Circuit.WallR)[i], ww1 = (s > 0 ? Circuit.WallL : Circuit.WallR)[(i + n) % N];
                        // Kerbs both sides of every corner, red and white.
                        if (Mathf.Abs(bend[i]) > 0.0035f)
                        {
                            var km = (i / 2) % 2 == 0 ? red : white;
                            float a = H, b = H + Circuit.Kerb;
                            Vector3 p0 = At(i, s * a, 0.03f), p1 = At(i + n, s * a, 0.03f), q0 = At(i, s * b, 0.075f), q1 = At(i + n, s * b, 0.075f);
                            if (s > 0) k.Quad(km, q0, q1, p1, p0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                            else k.Quad(km, p0, p1, q1, q0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        }
                        bool outside = bend[i] * s < -0.0035f;
                        float edge = H + Circuit.Kerb;
                        if (s < 0 && InPits(i)) { Strip(tar, i, n, -H, -11.2f, -H, -11.2f, 0.018f); continue; }
                        if (outside && ww0 > 13)
                        {
                            // Painted run-off, then gravel up to the wall.
                            float m0 = edge + 2.4f;
                            var paint = (i / 4) % 2 == 0 ? teal : blue;
                            if (s > 0) { Strip(paint, i, n, m0, edge, m0, edge, 0.024f); Strip(gravel, i, n, ww0, m0, ww1, m0, 0.022f); }
                            else { Strip(paint, i, n, -edge, -m0, -edge, -m0, 0.024f); Strip(gravel, i, n, -m0, -ww0, -m0, -ww1, 0.022f); }
                        }
                        else if (s > 0) Strip(mown, i, n, ww0, H, ww1, H, 0.012f); else Strip(mown, i, n, -H, -ww0, -H, -ww1, 0.012f);
                    }
                }
                Flush("Lap tarmac", false);

                for (int i = from; i < to; i += 2)
                {
                    int n = Mathf.Min(2, to - i);
                    foreach (int s in new[] { 1, -1 })
                    {
                        if (s < 0 && WallGap(i)) continue;
                        var w = s > 0 ? Circuit.WallL : Circuit.WallR;
                        float w0 = w[i], w1 = w[(i + n) % N];
                        bool tires = bend[i] * s < -0.006f;
                        if (tires)
                        {
                            // Bands of tires, black and white, in front of the wall.
                            var tm = (i / 2) % 3 == 0 ? white : (i / 2) % 3 == 1 ? black : red;
                            Face(tm, i, n, s, w0, w1, 0, 1.05f);
                            Strip(black, i, n, s > 0 ? w0 + 0.7f : -w0, s > 0 ? w0 : -w0 - 0.7f, s > 0 ? w1 + 0.7f : -w1, s > 0 ? w1 : -w1 - 0.7f, 1.05f);
                            Face(wall, i, n, s, w0 + 0.7f, w1 + 0.7f, 1.0f, 1.5f);
                        }
                        else
                        {
                            Face(wall, i, n, s, w0, w1, 0, 0.78f);
                            Face((i / 6) % 2 == 0 ? red : blue, i, n, s, w0, w1, 0.78f, 1.05f);
                            Strip(wall, i, n, s > 0 ? w0 + 0.4f : -w0, s > 0 ? w0 : -w0 - 0.4f, s > 0 ? w1 + 0.4f : -w1, s > 0 ? w1 : -w1 - 0.4f, 1.05f);
                        }
                        // The back of it, for people looking from outside.
                        float back = tires ? 0.75f : 0.4f, top = tires ? 1.5f : 1.05f;
                        Vector3 a = At(i, s * (w0 + back), 0), b = At(i, s * (w0 + back), top), c = At(i + n, s * (w1 + back), top), d = At(i + n, s * (w1 + back), 0);
                        if (s > 0) k.Face(wall, d, c, b, a, Vector2.one * 0.5f); else k.Face(wall, a, b, c, d, Vector2.one * 0.5f);
                        // Catch fence: posts leaning in, cables between them.
                        if (i % 4 == 0 && !(s < 0 && InPits(i)))
                        {
                            var p0 = At(i, s * (w0 + back), 1); var p1 = At(i, s * (w0 + back), 3.3f); var p2 = At(i, s * (w0 + back - 0.6f), 3.9f);
                            k.Tube(steel, p0, p1, 0.05f, 4, false); k.Tube(steel, p1, p2, 0.05f, 4, false);
                            int j = (i + 4) % N; float wj = w[j];
                            if (!(s < 0 && InPits(j))) foreach (float y in new[] { 1.6f, 2.3f, 3.0f }) k.Tube(steel, At(i, s * (w0 + back), y), At(j, s * (wj + back), y), 0.014f, 3, false);
                        }
                    }
                }
                Flush("Barriers", false);
            }

            // ----- Start: grid boxes, the checkered line, the gantry with its five red lights.
            for (int g = 0; g < 10; g++)
            {
                float s = FormulaRace.GridS(g), off = FormulaRace.GridOff(g);
                var p = Circuit.P3(s + 3.0f, off, 0.04f);
                k.Box(white, p, V(0.14f, 0.01f, 2.7f), 0, 0.5f);
                foreach (int e in new[] { -1, 1 }) k.Box(white, p + V(-0.7f, 0, e * 1.3f), V(1.4f, 0.01f, 0.14f), 0, 0.5f);
            }
            for (int i = 0; i < 18; i++) for (int j = 0; j < 3; j++)
                    k.Box((i + j) % 2 == 0 ? white : black, V(Circuit.LineX - 0.8f + j * 0.78f, 0.042f, Circuit.StraightZ - 6.6f + i * 0.78f), V(0.78f, 0.01f, 0.78f), 0, 0.5f);
            float gx = Circuit.LineX + 9;
            foreach (int e in new[] { -1, 1 }) { k.Block(black, V(gx, 0, Circuit.StraightZ + e * 11.8f), V(0.9f, 9.4f, 0.9f), 0, 0.5f); k.Box(red, V(gx, 4, Circuit.StraightZ + e * 11.8f), V(0.94f, 0.7f, 0.94f), 0, 0.5f); }
            k.Box(black, V(gx, 8.6f, Circuit.StraightZ), V(0.9f, 1.7f, 24.4f), 0, 0.5f, true, true);
            Flush("Start line");
            Sign(V(gx - 0.52f, 8.95f, Circuit.StraightZ), 270, "SILVER BAY GRAND PRIX", "#C8232B", 19, 0.95f, holder);
            Sign(V(gx + 0.52f, 8.7f, Circuit.StraightZ), 90, "SILVER BAY GRAND PRIX", "#C8232B", 19, 1.3f, holder);
            f1Red = Shapes.Glow(Shapes.Hex("#FF1F1F")); f1Dark = Shapes.Mat(Shapes.Hex("#2A1214"), 0.7f); f1Green = Shapes.Glow(Shapes.Hex("#2BF06A"));
            var box = new GameObject("Start lights").transform; box.SetParent(holder, false);
            for (int i = 0; i < 5; i++)
            {
                float z = Circuit.StraightZ + (2 - i) * 1.5f;
                Shapes.Box(box, V(gx - 0.35f, 6.75f, z), V(0.35f, 2.0f, 1.15f), black, "Case");
                for (int j = 0; j < 2; j++) startLamps[i * 2 + j] = Shapes.Ball(box, V(gx - 0.52f, 7.2f - j * 0.9f, z), 0.74f, f1Dark, "Lamp").GetComponent<Renderer>();
            }

            // ----- The pit lane, and the wall south of it.
            float zPit = Circuit.StraightZ + Circuit.PitOff, zEdge = Circuit.PaddockN;
            k.Ground(tar, Rect.MinMaxRect(958, zEdge, 1477, Circuit.StraightZ - 11), 0.016f, 0.5f);
            for (float x = 1030; x < 1400; x += 1) if ((int)x % 3 != 0) k.Box(white, V(x, 0.036f, zPit + 4.6f), V(0.9f, 0.01f, 0.13f), 0, 0.5f);
            foreach (float x in new[] { 1044f, 1384f }) k.Box(red, V(x, 0.037f, zPit + 0.5f), V(0.5f, 0.01f, 8.4f), 0, 0.5f);
            for (int i = 0; i < 11; i++) foreach (float x0 in new[] { 990f, 1408f }) k.Box(gold, V(x0 + i * 3.4f, 0.037f, Circuit.StraightZ - 13 - (x0 < 1200 ? i : 10 - i) * 0.35f), V(2.6f, 0.01f, 0.3f), x0 < 1200 ? 35 : -35, 0.5f);
            void Low(float x0, float x1)
            {
                k.Block(wall, V((x0 + x1) / 2, 0, zEdge - 0.25f), V(x1 - x0, 1.05f, 0.5f), 0, 0.5f);
                k.Box(red, V((x0 + x1) / 2, 0.9f, zEdge - 0.25f), V(x1 - x0, 0.2f, 0.54f), 0, 0.5f);
            }
            Low(958, 1040); Low(1092, 1100); Low(1362, 1477);
            // Team stands on the pit wall.
            for (int t = 0; t < F1Teams.All.Length; t++)
            {
                var team = F1Teams.All[t]; var pm = Shapes.Mat(Shapes.Hex(team.Paint), 0.55f);
                var c = V(FormulaRace.BoxX(t, false) + 10, 0, Circuit.StraightZ - 12.6f);
                k.Block(black, c, V(6, 0.25f, 1.8f), 0, 0.5f);
                foreach (int e in new[] { -1, 1 }) k.Block(steel, c + V(e * 2.8f, 0, -0.7f), V(0.12f, 2.7f, 0.12f), 0, 0.5f);
                k.Box(pm, c + V(0, 2.75f, 0), V(6.4f, 0.16f, 2.2f), 0, 0.5f, true, true);
                k.Box(black, c + V(0, 1.5f, 0.6f), V(5.4f, 0.8f, 0.12f), 0, 0.5f);
                for (int j = 0; j < 4; j++) { k.Cyl(steel, c + V(-2.1f + j * 1.4f, 0.25f, -0.35f), 0.04f, 0.75f, 6); k.Cyl(black, c + V(-2.1f + j * 1.4f, 1.0f, -0.35f), 0.19f, 0.08f, 10); }
                // The team's marks on the pit lane where the car stops.
                foreach (bool two in new[] { false, true }) { var q = V(FormulaRace.BoxX(t, two), 0.038f, zPit - 3.2f); k.Box(pm, q + V(2.9f, 0, 0), V(0.3f, 0.01f, 2.6f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) k.Box(pm, q + V(0.4f, 0, e * 1.3f), V(5, 0.01f, 0.18f), 0, 0.5f); }
            }
            Flush("Pit lane");

            // ----- The pit building: ten open garages, a glass floor above, a terrace on top.
            const float B0 = 1100, B1 = 1362, Deep = 586;
            var floor = Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.75f);
            k.Ground(floor, Rect.MinMaxRect(B0, Deep, B1, zEdge), 0.03f, 0.25f);
            k.Block(paper, V((B0 + B1) / 2, 0, Deep + 0.3f), V(B1 - B0, 4.6f, 0.6f), 0, 0.5f);
            k.Box(paper, V((B0 + B1) / 2, 4.75f, (Deep + zEdge) / 2), V(B1 - B0, 0.5f, zEdge - Deep), 0, 0.5f, true, true);
            float last = B0;
            for (int t = 0; t < 5; t++)
            {
                var team = F1Teams.All[t]; var pm = Shapes.Mat(Shapes.Hex(team.Paint), 0.5f); var am = Shapes.Mat(Shapes.Hex(team.Stripe), 0.5f);
                foreach (bool two in new[] { false, true })
                {
                    float x = FormulaRace.BoxX(t, two), l = x - 8, r = x + 8;
                    if (l > last + 0.1f) k.Block(paper, V((last + l) / 2, 0, (Deep + zEdge) / 2 + 0.3f), V(l - last, 4.6f, zEdge - Deep - 0.6f), 0, 0.5f);
                    last = r;
                    // Back wall in team colors, a strip light, tool cabinets, spare tires and screens.
                    k.Box(pm, V(x, 2.2f, Deep + 0.66f), V(15.8f, 4.4f, 0.1f), 0, 0.5f);
                    k.Box(am, V(x, 1.35f, Deep + 0.73f), V(15.8f, 0.22f, 0.08f), 0, 0.5f);
                    k.Box(black, V(x, 2.9f, Deep + 0.74f), V(5.2f, 1.5f, 0.1f), 0, 0.5f);
                    foreach (float z in new[] { 592f, 600f }) k.Box(lamp, V(x, 4.45f, z), V(10, 0.06f, 0.35f), 0, 0.5f, false, true);
                    foreach (int e in new[] { -1, 1 })
                    {
                        k.Block(black, V(x + e * 7.2f, 0, 592), V(1.0f, 1.0f, 6), 0, 0.5f);
                        k.Box(pm, V(x + e * 7.2f, 1.04f, 592), V(1.06f, 0.08f, 6.1f), 0, 0.5f);
                        for (int j = 0; j < 3; j++) for (int h = 0; h < 2; h++) { k.Cyl(black, V(x + e * 6.6f, h * 0.42f, 598.4f + j * 0.8f), 0.36f, 0.38f, 14); k.Cyl(j == 0 ? red : j == 1 ? gold : white, V(x + e * 6.6f, h * 0.42f + 0.381f, 598.4f + j * 0.8f), 0.27f, 0.004f, 14); }
                    }
                    // A painted box on the floor round the car.
                    foreach (int e in new[] { -1, 1 }) k.Box(pm, V(x + e * 1.7f, 0.036f, 598), V(0.14f, 0.01f, 7), 0, 0.5f);
                    k.Box(pm, V(x, 5.35f, zEdge + 0.03f), V(16, 0.7f, 0.12f), 0, 0.5f);
                    if (!two) Sign(V(x + 10, 5.35f, zEdge + 0.16f), 0, team.Name.ToUpperInvariant(), team.Paint, 15, 0.95f, holder);
                }
                Flush("Garages");
            }
            if (last < B1) k.Block(paper, V((last + B1) / 2, 0, (Deep + zEdge) / 2 + 0.3f), V(B1 - last, 4.6f, zEdge - Deep - 0.6f), 0, 0.5f);
            k.Box(glass, V((B0 + B1) / 2, 7.1f, (Deep + zEdge) / 2), V(B1 - B0 - 2, 3.6f, zEdge - Deep - 3), 0, 0.5f);
            for (float x = B0 + 1; x <= B1 - 1; x += 6.5f) foreach (float z in new[] { Deep + 1.4f, zEdge - 1.4f }) k.Box(paper, V(x, 7.1f, z), V(0.28f, 3.6f, 0.28f), 0, 0.5f);
            k.Box(paper, V((B0 + B1) / 2, 9.15f, (Deep + zEdge) / 2 + 1), V(B1 - B0 + 3, 0.5f, zEdge - Deep + 5), 0, 0.5f, true, true);
            k.Box(red, V((B0 + B1) / 2, 9.15f, zEdge + 3.53f), V(B1 - B0 + 3, 0.52f, 0.08f), 0, 0.5f);
            foreach (float y in new[] { 9.9f, 10.4f }) k.Box(steel, V((B0 + B1) / 2, y, zEdge + 3.2f), V(B1 - B0 + 2, 0.05f, 0.05f), 0, 0.5f);
            // Race control tower at the start line end.
            k.Block(paper, V(1238, 9.4f, 594), V(18, 8, 12), 0, 0.5f); k.Box(glass, V(1238, 19.4f, 595), V(22, 4, 15), 0, 0.5f); k.Box(red, V(1238, 21.7f, 595), V(23, 0.6f, 16), 0, 0.5f, true, true);
            Flush("Pit building");
            Sign(V(1238, 14.6f, 600.15f), 0, "SILVER BAY CIRCUIT", "#C8232B", 15, 2.2f, holder);
            Sign(V(1238, 14.6f, 587.85f), 180, "SILVER BAY CIRCUIT", "#C8232B", 15, 2.2f, holder);
            Sign(V((B0 + B1) / 2, 6.9f, Deep + 1.2f), 180, "SILVER BAY INTERNATIONAL CIRCUIT", "#1B2A4A", 44, 2.2f, holder);

            // ----- The podium, at the start of the pit lane.
            {
                var c = PodiumAt;
                k.Block(black, c + V(0, 0, -1), V(22, 1.1f, 7), 0, 0.5f);
                k.Box(red, c + V(0, 1.12f, -1), V(21.6f, 0.05f, 6.8f), 0, 0.5f);
                float[] h = { 1.0f, 0.62f, 0.38f }; float[] px = { 0, 3, -3 };
                for (int i = 0; i < 3; i++) k.Block(paper, c + V(px[i], 1.12f, -1), V(2.6f, h[i], 2.4f), 0, 0.5f);
                k.Block(blue, c + V(0, 1.1f, -4.2f), V(20, 6.4f, 0.4f), 0, 0.5f);
                foreach (int e in new[] { -1, 1 }) k.Block(steel, c + V(e * 10.4f, 0, -4.2f), V(0.5f, 8.2f, 0.5f), 0, 0.5f);
                k.Box(steel, c + V(0, 8.1f, -3.2f), V(21.4f, 0.4f, 2.6f), 0, 0.5f, true, true);
                Flush("Podium");
                for (int i = 0; i < 3; i++) Sign(c + V(px[i], 1.12f + h[i] / 2, 0.26f), 0, (i + 1).ToString(), i == 0 ? "#C99B1F" : i == 1 ? "#8E969F" : "#A2683A", 0.8f, h[i] * 0.8f, holder);
                Sign(c + V(0, 6.2f, -3.96f), 0, "SILVER BAY GRAND PRIX", "#C8232B", 14, 1.5f, holder);
                foreach (int e in new[] { -1, 1 }) Sign(c + V(e * 7.4f, 3.6f, -3.96f), 0, e < 0 ? "ROW MOTORS" : "PUMP & GO", e < 0 ? "#22242B" : "#3E9E5C", 4, 1.1f, holder);
            }

            // ----- The paddock: a big apron, motorhomes, trucks, and the gate on Exchange Avenue.
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(1086, 512, 1398, Deep), 0.014f, 0.5f);
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(GolfAve - 8, 498, GolfAve + 8, 514), 0.015f, 0.5f);
            for (float x = 1096; x < 1392; x += 3.2f) if (Mathf.Abs(x - 1230) > 14) k.Box(white, V(x, 0.03f, 518), V(0.12f, 0.01f, 5.2f), 0, 0.5f);
            Flush("Paddock ground", false);
            for (int t = 0; t < 5; t++)
            {
                var team = F1Teams.All[t]; var pm = Shapes.Mat(Shapes.Hex(team.Paint), 0.55f); var am = Shapes.Mat(Shapes.Hex(team.Stripe), 0.5f);
                float x = new[] { 1112f, 1160f, 1282f, 1330f, 1378f }[t];
                var c = V(x, 0, 566);
                k.Block(pm, c, V(24, 3.4f, 9), 0, 0.5f); k.Box(glass, c + V(0, 1.7f, -4.52f), V(18, 2.4f, 0.1f), 0, 0.5f);
                k.Box(glass, c + V(0, 5.0f, 0), V(22, 3.0f, 8), 0, 0.5f); k.Box(am, c + V(0, 6.7f, -0.6f), V(25, 0.4f, 11.4f), 0, 0.5f, true, true);
                k.Box(paper, c + V(0, 3.5f, -1.2f), V(25, 0.25f, 12), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) k.Block(steel, c + V(e * 11.8f, 0, -7), V(0.16f, 3.4f, 0.16f), 0, 0.5f);
                for (int j = 0; j < 4; j++) { var q = c + V(-7.5f + j * 5, 0, -7); k.Cyl(paper, q, 0.5f, 0.75f, 12); foreach (int e in new[] { -1, 1 }) k.Cyl(am, q + V(e * 0.95f, 0, 0), 0.24f, 0.46f, 8); }
                Solids.Add(Rect.MinMaxRect(x - 12, 561.5f, x + 12, 570.5f));
                Flush("Motorhome");
                Sign(c + V(0, 4.0f, -7.28f), 180, team.Name.ToUpperInvariant(), team.Paint, 13, 0.8f, holder);
            }
            // The gate.
            foreach (int e in new[] { -1, 1 })
            {
                k.Block(black, V(GolfAve + e * 9.4f, 0, 502), V(1.4f, 8.6f, 1.4f), 0, 0.5f); k.Box(red, V(GolfAve + e * 9.4f, 5.4f, 502), V(1.46f, 0.5f, 1.46f), 0, 0.5f);
                Solids.Add(new Rect(GolfAve + e * 9.4f - 0.7f, 501.3f, 1.4f, 1.4f));
            }
            k.Box(black, V(GolfAve, 7.8f, 502), V(20.2f, 2, 0.9f), 0, 0.5f, true, true);
            Flush("Circuit gate");
            Sign(V(GolfAve, 7.8f, 501.4f), 180, "SILVER BAY CIRCUIT", "#C8232B", 16, 1.6f, holder);
            Sign(V(GolfAve, 7.8f, 502.6f), 0, "SEE YOU NEXT RACE", "#15171C", 16, 1.3f, holder);
            // Fence round the paddock, so people and street cars stay in it.
            void Fence(float x0, float z0, float x1, float z1)
            {
                bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = alongX ? x1 - x0 : z1 - z0;
                for (float s = 0; s < len - 0.1f; s += 60)
                {
                    float n = Mathf.Min(60, len - s); var c = alongX ? V(x0 + s + n / 2, 0, z0) : V(x0, 0, z0 + s + n / 2);
                    k.Block(steel, c, alongX ? V(n, 2.2f, 0.12f) : V(0.12f, 2.2f, n), 0, 0.5f);
                    k.Box(red, c + V(0, 2.25f, 0), alongX ? V(n, 0.14f, 0.2f) : V(0.2f, 0.14f, n), 0, 0.5f);
                }
                Solids.Add(alongX ? Rect.MinMaxRect(x0, z0 - 0.6f, x1, z0 + 0.6f) : Rect.MinMaxRect(x0 - 0.6f, z0, x0 + 0.6f, z1));
            }
            Fence(1086, 502, 1086, Deep); Fence(1398, 502, 1398, Deep); Fence(1086, Deep, B0, Deep); Fence(B1, Deep, 1398, Deep);
            Solids.Add(Rect.MinMaxRect(B0, Deep, B1, zEdge));
            Flush("Paddock fence");

            // ----- Grandstands, big screens, bridges.
            Stand(k, V(1190, 0, 647), 0, 150, 11, 71); Flush("Main grandstand");
            Stand(k, V(1070, 0, 647), 0, 70, 8, 72); Flush("Grandstand");
            Stand(k, V(1320, 0, 647), 0, 90, 8, 73); Flush("Grandstand");
            foreach (float s in new[] { 0.31f, 0.52f, 0.74f })
            {
                // On the outside of a corner, looking in.
                int i = Mathf.RoundToInt(s * N); int best = i; for (int j = -60; j < 60; j++) { int q = (i + j + N) % N; if (Mathf.Abs(bend[q]) > Mathf.Abs(bend[best])) best = q; }
                int side = bend[best] > 0 ? -1 : 1; float w = (side > 0 ? Circuit.WallL : Circuit.WallR)[best];
                var foot = At(best, side * (w + 3.2f), 0);
                if (!Clear(foot, 26)) continue;
                var outward = At(best, side * (w + 10), 0) - foot;
                Stand(k, foot, Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg, 44, 8, 80 + best); Flush("Corner grandstand");
            }
            bool Clear(Vector3 p, float r)
            {
                var q = new Vector2(p.x, p.z);
                if (q.x < A.xMin + 14 || q.x > A.xMax - 14 || q.y > A.yMax - 14) return false;
                int near = 0; for (int i = 0; i < N; i += 3) { var o = Circuit.C[i] - q; if (o.magnitude < r) near++; }
                return near < 26;
            }
            foreach (var (x, z, yaw) in new[] { (1105f, 660f, 180f), (1270f, 660f, 180f) })
            {
                foreach (int e in new[] { -1, 1 }) k.Block(steel, V(x + e * 5, 0, z + 0.6f), V(0.5f, 14, 0.5f), 0, 0.5f);
                k.Box(black, V(x, 15.5f, z + 0.5f), V(14, 8, 0.7f), 0, 0.5f, true, true);
                Sign(V(x, 15.5f, z), yaw, x < 1200 ? "LAP RECORD\n1:05.4" : "SILVER BAY\nGRAND PRIX", "#0E2A66", 13, 7, holder);
            }
            Flush("Big screens");
            string[] ads = { "ROW MOTORS", "PUMP & GO", "VANTAGE TOWER", "BEAN & BLOOM", "BRIGHTSIDE CO." }; string[] adc = { "#C8322B", "#2F8F52", "#1B2A4A", "#7A4E33", "#2D6CDF" };
            int ad = 0;
            for (int z = 0; z < Circuit.Drs.Count + 1; z++)
            {
                float s = z < Circuit.Drs.Count ? Circuit.Wrap(Circuit.Drs[z].x + Circuit.Wrap(Circuit.Drs[z].y - Circuit.Drs[z].x) * (z == 0 ? 0.3f : 0.55f)) : Circuit.Length * 0.63f;
                int i = Circuit.Idx(s); if (InPits(i)) { i = Circuit.Idx(Circuit.Length * 0.42f); }
                float yaw = Circuit.Yaw(i * step), wl = Circuit.WallL[i] + 1.4f, wr = Circuit.WallR[i] + 1.4f;
                var mid = At(i, (wl - wr) / 2, 0);
                foreach (float o in new[] { wl, -wr }) k.Block(black, At(i, o, 0), V(1, 8.4f, 1), yaw, 0.5f);
                k.Box(black, mid + V(0, 8.1f, 0), V(wl + wr + 1, 2.2f, 1.6f), yaw, 0.5f, true, true);
                var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Sign(mid + V(0, 8.1f, 0) - f * 0.86f, yaw + 180, ads[ad % 5], adc[ad % 5], 18, 1.7f, holder); Sign(mid + V(0, 8.1f, 0) + f * 0.86f, yaw, ads[ad % 5], adc[ad % 5], 18, 1.7f, holder); ad++;
            }
            Flush("Bridges");
            // Distance boards before the big stops, and DRS boards.
            foreach (var b in Circuit.Bends)
            {
                float room = Circuit.Wrap(b.Apex - b.Entry); if (room < 45 || b.Speed > 52) continue;
                int side = b.Left ? -1 : 1;
                for (int j = 1; j <= 3; j++)
                {
                    float s = b.Entry - (j - 1) * 45; float w = Circuit.At(side > 0 ? Circuit.WallL : Circuit.WallR, s) - 0.5f;
                    var p = Circuit.P3(s, side * w);
                    k.Block(steel, p, V(0.1f, 1.5f, 0.1f), 0, 0.5f);
                    Sign(p + V(0, 1.9f, 0), Circuit.Yaw(s) + 180, j == 1 ? "50" : j == 2 ? "100" : "150", j == 1 ? "#C8232B" : "#15171C", 1.5f, 1.1f, holder);
                }
            }
            foreach (var z in Circuit.Drs)
            {
                float w = Circuit.At(Circuit.WallL, z.x) - 0.5f; var p = Circuit.P3(z.x, w);
                k.Block(steel, p, V(0.12f, 2.2f, 0.12f), 0, 0.5f); Sign(p + V(0, 2.7f, 0), Circuit.Yaw(z.x) + 180, "DRS", "#1F9E4B", 2.2f, 1.2f, holder);
            }
            Flush("Boards");
            // Light towers, and floodlights where the cameras spend their time.
            for (int i = 0; i < N; i += 48)
            {
                int side = bend[i] > 0 ? -1 : 1; if (InPits(i)) side = 1;
                float w = (side > 0 ? Circuit.WallL : Circuit.WallR)[i] + 2.2f; var p = At(i, side * w, 0);
                if (InPits(i)) continue;
                k.Cyl(steel, p, 0.2f, 16, 8, true, 0.5f, 0.11f);
                float yaw = Circuit.Yaw(i * step); var inn = (At(i, 0, 0) - p).normalized;
                k.Box(steel, p + inn * 0.4f + V(0, 16, 0), V(0.2f, 1.3f, 3.4f), yaw, 0.5f, true, true);
                var g = Shapes.Box(holder, p + inn * 0.55f + V(0, 15.95f, 0), V(0.1f, 1.1f, 3.1f), lamp, "Circuit lamp"); g.transform.rotation = Quaternion.Euler(0, yaw, 0);
                LampGlows.Add(g.GetComponent<Renderer>());
            }
            Flush("Light towers");
            foreach (var at in new[] { V(1190, 11, 628), V(1130, 11, 628), V(1250, 11, 628), V(1066, 7, 606), V(1230, 9, 545) })
            {
                var l = new GameObject("Circuit light").AddComponent<Light>();
                l.transform.SetParent(holder, false); l.transform.position = at;
                l.type = LightType.Point; l.range = 60; l.intensity = 0; l.color = Shapes.Hex("#FFF4DE"); l.shadows = LightShadows.None; l.enabled = false;
                CircuitLights.Add(l);
            }

            // ----- Trees between the stretches of track and round the outside.
            var rng = new System.Random(77); int planted = 0;
            for (int tries = 0; tries < 2600 && planted < 210; tries++)
            {
                var p = new Vector2(Mathf.Lerp(A.xMin + 2, A.xMax - 2, (float)rng.NextDouble()), Mathf.Lerp(A.yMin + 6, A.yMax - 2, (float)rng.NextDouble()));
                if (p.y < 672 && p.x > 940 && p.x < 1490) continue;   // the straight, pits, stands, paddock and podium
                var (s, off) = Circuit.Find(p); float need = off > 0 ? Circuit.At(Circuit.WallL, s) : Circuit.At(Circuit.WallR, s);
                if (Mathf.Abs(off) < need + 6 || Mathf.Abs(off) < 30 && rng.NextDouble() < 0.5) continue;
                Tree(V(p.x, 0, p.y), 3.2f + (float)rng.NextDouble(), 6.5f + (float)rng.NextDouble() * 3.5f); planted++;
            }
            for (float z = 510; z < 1250; z += 9) { var t = V(A.xMax + 1 + (float)rng.NextDouble() * 5, 0, z); if (!NearBeltRoad(t.x, t.z, 2)) Tree(t, 3.6f, 8.5f); }
            var hill = Shapes.Mat(Shapes.Hex("#6E9F58"), 0.05f);
            for (float x = A.xMin; x < A.xMax + 30; x += 44)
            {
                float hz = 1300 + (float)rng.NextDouble() * 24, hy = 34 + (float)rng.NextDouble() * 18;
                if (NearBeltRoad(x, hz, 30) || NearBelt(x, hz, 20)) continue;   // Cargo Road and the beltway's Exit 72 run through here now
                var b = Shapes.Ball(root, V(x, -4, hz), 1, hill, "Far hill"); b.transform.localScale = V(74, hy, 56);
            }
            for (float x = A.xMin; x < A.xMax; x += 13) Tree(V(x, 0, 1256 + (float)rng.NextDouble() * 6), 3.4f, 8);
        }

        /// A grandstand: foot is the middle of its front edge, yaw points away from the track (the way it climbs).
        void Stand(Kit k, Vector3 foot, float yaw, float len, int rows, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z);
            var steel = Shapes.Mat(Shapes.Hex("#6A717D"), 0.5f); var roof = Shapes.Mat(Shapes.Hex("#F4F3EF"), 0.4f); var trim = Shapes.Mat(Shapes.Hex("#D42B2B"), 0.4f);
            var seats = new[] { Shapes.Mat(Shapes.Hex("#2D5FB8"), 0.4f), Shapes.Mat(Shapes.Hex("#D7DBE1"), 0.4f) };
            var shirts = new List<Material>(); foreach (var h in new[] { "#D9443A", "#2D6CDF", "#F2C14E", "#F4F3EF", "#22242B", "#1FA35B", "#F07A1F" }) shirts.Add(Shapes.Mat(Shapes.Hex(h), 0.1f));
            var skins = new List<Material>(); foreach (var h in new[] { "#F0C9A6", "#C68E63", "#8A5A3A", "#5C3B28" }) skins.Add(Shapes.Mat(Shapes.Hex(h), 0.2f));
            var rng = new System.Random(seed);
            for (int r = 0; r < rows; r++)
            {
                float z = (r + 0.5f) * 0.95f, y = 1.3f + r * 0.5f;
                k.Block(steel, P(0, 0, z), V(len, y, 0.95f), yaw, 0.5f);
                k.Box(seats[(r / 2) % 2], P(0, y + 0.4f, z + 0.2f), V(len - 1, 0.08f, 0.42f), yaw, 0.5f, true, true);
                for (float x = -len / 2 + 1; x < len / 2 - 1; x += 0.74f)
                {
                    if (rng.NextDouble() > 0.62) continue;
                    var p = P(x + (float)rng.NextDouble() * 0.15f, y + 0.42f, z + 0.18f);
                    k.Cyl(shirts[rng.Next(shirts.Count)], p, 0.2f, 0.58f, 5, true, 0.5f, 0.15f);
                    k.Dome(skins[rng.Next(skins.Count)], p + V(0, 0.6f, 0), 0.12f, 0.25f, 5, 2);
                }
            }
            float depth = rows * 0.95f, top = 1.3f + rows * 0.5f;
            for (float x = -len / 2 + 1; x <= len / 2 - 0.9f; x += (len - 2) / Mathf.Max(2, Mathf.Round(len / 14))) k.Block(steel, P(x, 0, depth + 0.3f), V(0.3f, top + 4.4f, 0.3f), yaw, 0.5f);
            k.Block(steel, P(0, 0, depth + 0.1f), V(len, top + 1.2f, 0.14f), yaw, 0.5f);
            k.Box(roof, P(0, top + 4.0f, depth * 0.5f), V(len + 1.5f, 0.24f, depth + 2.6f), Quaternion.Euler(-5, yaw, 0) , Vector2.one * 0.5f, true, true);
            k.Box(trim, P(0, 1.0f, -0.06f), V(len, 0.5f, 0.1f), yaw, 0.5f);
        }

        /// Only drawn when you're near enough to see it.
        public void ShowCircuit(bool on) { if (circuitRoot != null && circuitRoot.gameObject.activeSelf != on) circuitRoot.gameObject.SetActive(on); }

        /// The gantry: how many of the five red columns are lit.
        public void SetStartLights(int lit)
        {
            for (int i = 0; i < 10; i++) { var want = i / 2 < lit ? f1Red : f1Dark; if (startLamps[i] != null && startLamps[i].sharedMaterial != want) startLamps[i].sharedMaterial = want; }
        }
    }

    /// The five teams. Each car is good at something, so which one you sign for matters.
    public static class F1Teams
    {
        public class Team
        {
            public string Name, Code, Paint, Stripe, Accent; public float Power, Grip, Calm;
            public string[] Drivers, Codes, Helmets;
        }
        public static readonly Team[] All =
        {
            new Team { Name = "Corsa Nova", Code = "COR", Paint = "#C9141E", Stripe = "#F4F3EF", Accent = "#15171C", Power = 1.022f, Grip = 0.998f, Calm = 0.95f, Drivers = new[] { "Luca Moretti", "Ines Duval" }, Codes = new[] { "MOR", "DUV" }, Helmets = new[] { "#F2C14E", "#2D6CDF" } },
            new Team { Name = "Silverline", Code = "SLV", Paint = "#B9C0C8", Stripe = "#12B5A6", Accent = "#15171C", Power = 1.008f, Grip = 1.008f, Calm = 1.0f, Drivers = new[] { "Oskar Lind", "Priya Nair" }, Codes = new[] { "LIN", "NAI" }, Helmets = new[] { "#12B5A6", "#F4F3EF" } },
            new Team { Name = "Sunbeam GP", Code = "SUN", Paint = "#F47A12", Stripe = "#2F9BE8", Accent = "#15171C", Power = 0.992f, Grip = 1.02f, Calm = 1.0f, Drivers = new[] { "Mateo Cruz", "Freya Holt" }, Codes = new[] { "CRU", "HOL" }, Helmets = new[] { "#22242B", "#F2C14E" } },
            new Team { Name = "Northwind", Code = "NWD", Paint = "#14234F", Stripe = "#F2C22E", Accent = "#C9141E", Power = 1.0f, Grip = 1.014f, Calm = 0.9f, Drivers = new[] { "Jonas Vael", "Kenji Mori" }, Codes = new[] { "VAE", "MRI" }, Helmets = new[] { "#C9141E", "#F4F3EF" } },
            new Team { Name = "Verdant", Code = "VER", Paint = "#0B5D47", Stripe = "#C9E34B", Accent = "#15171C", Power = 0.99f, Grip = 1.0f, Calm = 1.35f, Drivers = new[] { "Tom Ashby", "Nia Okoro" }, Codes = new[] { "ASH", "OKO" }, Helmets = new[] { "#C9E34B", "#E86FA8" } },
        };
    }
}
