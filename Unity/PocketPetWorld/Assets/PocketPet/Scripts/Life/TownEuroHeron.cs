using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Night Heron: an old luxury sleeper you own and restore car by car. Same shell as the fast train, navy with gold
    /// lines, and five cars of its own: a salon with a piano, two sleepers, the dining car and, at the back, yours. A car
    /// nobody has worked on yet is gray, dusty and full of sheets. Same space as TownEuroTrain.cs: z along the train.
    public partial class Town
    {
        /// Read while a car is made: it's one of hers, and how she's been done up (0 not at all, 1 midnight, 2 emerald, 3 bordeaux).
        public static bool Heron; public static int HeronStyle;
        public static readonly int[] HeronKinds = { 3, 4, 5, 4, 6 };
        /// Has a driver's cab at its front end.
        public static bool TrainCab(int kind) => kind is 0 or 3 or 6;
        public static bool TrainBar(int kind) => kind is 2 or 5;

        static readonly string[] HeronCloth = { "#77736A", "#34498F", "#1F6E54", "#84203A" }, HeronRug = { "#6A665E", "#27346B", "#195243", "#64182E" };

        const float BunkLong = 4.02f;
        static float Bunk(int i) => -10.05f + i * BunkLong;
        /// Where along the car you walk into a sleeping room.
        public static float HeronBunkDoor(int i) => Bunk(i) + 2.75f;

        /// The salon: sofas along the left, armchairs by the right windows, the piano at the far end.
        static TrainCarPlan LoungePlan()
        {
            var p = new TrainCarPlan(); Ends(p);
            for (int i = 0; i < 4; i++) { float z = -8.3f + i * 3.5f; p.In.Add(new Rect(-1.4f, z - 1.05f, 0.8f, 2.1f)); foreach (float o in new[] { -0.5f, 0.5f }) p.Seats.Add(new TrainSeat { At = new Vector3(-0.98f, TrainF + SeatHigh, z + o), Yaw = 90 }); }
            for (int i = 0; i < 5; i++) { float z = -8.3f + i * 3.5f; p.In.Add(new Rect(0.82f, z - 0.4f, 0.6f, 0.8f)); p.Seats.Add(new TrainSeat { At = new Vector3(1.06f, TrainF + SeatHigh, z), Yaw = 270 }); }
            p.In.Add(new Rect(-1.4f, 5.2f, 0.62f, 1.6f)); p.In.Add(new Rect(-1.4f, 7.4f, 0.75f, 2.2f)); return p;
        }

        /// Five rooms with a bed, a basin and a chair, and a corridor past them along the right windows.
        static TrainCarPlan SleeperPlan()
        {
            var p = new TrainCarPlan(); Ends(p);
            for (int i = 0; i < 5; i++)
            {
                float z = Bunk(i); p.In.Add(new Rect(-1.4f, z - 0.03f, 1.3f, 0.06f)); p.In.Add(new Rect(-1.4f, z + 0.1f, 0.82f, 2)); p.In.Add(new Rect(-0.14f, z, 0.05f, 2.25f)); p.In.Add(new Rect(-0.14f, z + 3.25f, 0.05f, BunkLong - 3.25f)); p.In.Add(new Rect(-1.4f, z + 3.3f, 0.66f, 0.66f));
                p.Seats.Add(new TrainSeat { At = new Vector3(-0.82f, TrainF + 0.5f, z + 1.15f), Yaw = 90, Bed = true }); p.Seats.Add(new TrainSeat { At = new Vector3(-1.05f, TrainF + SeatHigh, z + 3.55f), Yaw = 180 });
            }
            p.In.Add(new Rect(-1.4f, 10.02f, 1.3f, 0.06f)); return p;
        }

        /// Yours: a double bed behind a screen, a copper bath, a desk, a sofa, and the map table up by the cab.
        static TrainCarPlan OwnPlan()
        {
            var p = new TrainCarPlan(); Ends(p); p.In.Add(new Rect(-1.4f, -9.9f, 1.18f, 2.1f)); p.In.Add(new Rect(-1.4f, -7.55f, 1.18f, 0.07f)); p.In.Add(new Rect(-1.4f, -6.9f, 0.84f, 1.8f)); p.In.Add(new Rect(-1.4f, -4.6f, 1.18f, 0.07f)); p.In.Add(new Rect(-1.4f, -3.9f, 0.7f, 1.7f)); p.In.Add(new Rect(-1.4f, -0.9f, 0.8f, 3));
            p.In.Add(new Rect(-1.4f, 4.3f, 0.95f, 1.9f)); p.In.Add(new Rect(-1.4f, 7.6f, 0.5f, 2.2f)); foreach (float z in new[] { -2.6f, 0.4f }) p.In.Add(new Rect(0.82f, z - 0.4f, 0.6f, 0.8f)); p.In.Add(new Rect(0.95f, 4.4f, 0.45f, 2.4f));
            p.Seats.Add(new TrainSeat { At = new Vector3(-0.55f, TrainF + 0.5f, -8.8f), Yaw = 90, Bed = true }); foreach (float z in new[] { -0.3f, 0.6f, 1.5f }) p.Seats.Add(new TrainSeat { At = new Vector3(-0.98f, TrainF + SeatHigh, z), Yaw = 90 }); foreach (float z in new[] { -2.6f, 0.4f }) p.Seats.Add(new TrainSeat { At = new Vector3(1.06f, TrainF + SeatHigh, z), Yaw = 270 }); return p;
        }

        /// What stands in her cars. style 0 is how you found her.
        static void HeronInside(Kit k, int kind, int style)
        {
            const float F = TrainF; bool old = style == 0; var one = Vector2.one * 0.5f; var cloth = Surf.Get("weave", HeronCloth[style]) ?? Pt(HeronCloth[style], 0.15f); var velvet = Pt(HeronCloth[style], 0.3f); var wood = Look.Wood(old ? "#6E6558" : "#5A2C18", 1); var pale = Look.Wood(old ? "#8A8172" : "#8E5430", 1); var gold = old ? Pt("#7E7868", 0.25f) : Pt("#D2A24C", 0.9f); var ivory = Pt(old ? "#A39C8D" : "#F3EBDA", 0.25f); var linen = Pt(old ? "#B2AC9E" : "#FBF8F0", 0.1f); var glow = old ? Pt("#9A9484", 0.1f) : Shapes.Glow(Shapes.Hex("#FFE2AC")); var black = Pt("#121316", 0.95f); var glass = Fit.HouseGlass; var mirror = Pt("#C9D2D8", 0.98f); var green = Pt(old ? "#6F6C5A" : "#3F7A3E", 0.1f); var sheet = Pt("#C9C4B6", 0.05f);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, one, true, true);
            void Turned(Material m, Vector3 c, Vector3 size, float pitch, float yaw = 0) => k.Box(m, c, size, Quaternion.Euler(pitch, yaw, 0), one, true, true);
            void Lamp(float x, float y, float z) { k.Cyl(gold, V(x, y, z), 0.05f, 0.015f, 12); k.Cyl(gold, V(x, y + 0.01f, z), 0.011f, 0.17f, 6, false); k.Cyl(glow, V(x, y + 0.16f, z), 0.085f, 0.11f, 12, true, 0.5f, 0.05f); }
            void Chandelier(float z)
            {
                k.Tube(gold, V(0.3f, 2.98f, z), V(0.3f, 2.72f, z), 0.014f, 6); k.Dome(gold, V(0.3f, 2.94f, z), 0.09f, 0.04f, 12, 2); k.Cyl(gold, V(0.3f, 2.68f, z), 0.05f, 0.05f, 10);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var c = V(0.3f, 2.7f, z); k.Tube(gold, c, c + d * 0.17f - V(0, 0.03f, 0), 0.009f, 5); k.Tube(gold, c + d * 0.17f - V(0, 0.03f, 0), c + d * 0.2f, 0.009f, 5); k.Cyl(glow, c + d * 0.2f, 0.03f, 0.06f, 8, true, 0.5f, 0.018f); if (!old) k.Cyl(mirror, c + d * 0.1f - V(0, 0.09f, 0), 0.006f, 0.07f, 5, true, 0.5f, 0.014f); }
            }
            void Chair(float x, float z, float yaw)
            {
                if (old) { k.Dome(sheet, V(x, F, z), 0.42f, 0.95f, 10, 4); return; }
                var q = Quaternion.Euler(0, yaw, 0); var o = V(x, F, z); void P(Material m, float a, float y, float c, float w, float h, float d, float lean = 0) => k.Box(m, o + q * V(a, y, c), V(w, h, d), q * Quaternion.Euler(lean, 0, 0), one, true, true);
                P(velvet, 0, 0.37f, 0, 0.52f, 0.16f, 0.5f); P(velvet, 0, 0.72f, -0.24f, 0.54f, 0.66f, 0.12f, -8); foreach (int e in new[] { -1, 1 }) { P(velvet, e * 0.29f, 0.5f, 0, 0.1f, 0.26f, 0.5f); foreach (int f in new[] { -1, 1 }) k.Cyl(gold, o + q * V(e * 0.25f, 0, f * 0.2f), 0.018f, 0.29f, 6); } P(gold, 0, 1.06f, -0.29f, 0.56f, 0.025f, 0.05f, -8);
            }
            void Sofa(float z, float len)
            {
                if (old) { B(sheet, -1.36f, -0.66f, F, F + 0.5f, z - len / 2, z + len / 2); B(sheet, -1.36f, -1.12f, F + 0.5f, F + 0.95f, z - len / 2, z + len / 2); return; }
                B(wood, -1.34f, -0.7f, F + 0.06f, F + 0.14f, z - len / 2 + 0.05f, z + len / 2 - 0.05f); int n = Mathf.RoundToInt(len / 0.95f); for (int i = 0; i < n; i++) { float a = z - len / 2 + 0.1f + i * (len - 0.2f) / n, b = a + (len - 0.2f) / n - 0.015f; B(velvet, -1.24f, -0.68f, F + 0.14f, F + 0.45f, a, b); k.Box(velvet, V(-1.24f, F + 0.72f, (a + b) / 2), V(0.14f, 0.56f, b - a), Quaternion.Euler(0, 0, 8), one, true, true); for (int j = 0; j < 3; j++) k.Dome(gold, V(-1.155f, F + 0.6f + j % 2 * 0.16f, a + (b - a) * (0.25f + j * 0.25f)), 0.012f, 0.01f, 6, 2); }
                foreach (int e in new[] { -1, 1 }) { k.Tube(velvet, V(-1.3f, F + 0.6f, z + e * (len / 2 - 0.06f)), V(-0.7f, F + 0.6f, z + e * (len / 2 - 0.06f)), 0.075f, 12); B(velvet, -1.3f, -0.72f, F + 0.14f, F + 0.58f, z + e * (len / 2 - 0.06f) - 0.06f, z + e * (len / 2 - 0.06f) + 0.06f); k.Tube(gold, V(-0.7f, F + 0.6f, z + e * (len / 2 - 0.06f)), V(-0.69f, F + 0.6f, z + e * (len / 2 - 0.06f)), 0.045f, 12); }
            }
            void Curtains(int side, float z0, float z1)
            {
                // A rail over the windows, and the cloth tied back at every post.
                k.Tube(gold, V(side * 1.33f, F + 1.78f, z0), V(side * 1.33f, F + 1.78f, z1), 0.012f, 6); int n = Mathf.RoundToInt((z1 - z0) / BayDeep); for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(z0, z1, i / (float)n); for (int j = -2; j <= 2; j++) { if (z + j * 0.06f < z0 - 0.02f || z + j * 0.06f > z1 + 0.02f || old && (i * 3 + j + 9) % 4 == 0) continue; k.Tube(cloth, V(side * 1.335f, F + 1.78f, z + j * 0.065f), V(side * 1.335f, F + 1.1f, z + j * 0.03f), 0.034f, 6); k.Tube(cloth, V(side * 1.335f, F + 1.1f, z + j * 0.03f), V(side * 1.335f, F + 0.72f, z + j * 0.055f), 0.03f, 6); } if (!old) k.Tube(gold, V(side * 1.3f, F + 1.1f, z - 0.1f), V(side * 1.3f, F + 1.1f, z + 0.1f), 0.014f, 6); }
            }
            void Panel(float x, float z0, float z1, int face)
            {
                // Polished wood with an inlay of brass: a heron standing in reeds on every second one.
                B(wood, x - 0.02f, x + 0.02f, F, 2.98f, z0, z1); for (int s = -1; s <= 1; s += 2) { if (face != 0 && s != face) continue; float q = x + s * 0.022f, m = (z0 + z1) / 2, w = (z1 - z0) / 2 - 0.1f; if (w < 0.12f) continue; B(pale, Mathf.Min(x, q + s * 0.004f), Mathf.Max(x, q + s * 0.004f), F + 0.9f, F + 1.9f, m - w, m + w); foreach (var (a, b, c, d) in new[] { (F + 0.9f, F + 0.915f, -w, w), (F + 1.885f, F + 1.9f, -w, w), (F + 0.9f, F + 1.9f, -w, -w + 0.015f), (F + 0.9f, F + 1.9f, w - 0.015f, w) }) B(gold, q - 0.007f, q + 0.007f, a, b, m + c, m + d); if (w > 0.28f) Bird(q + s * 0.009f, F + 1.08f, m, s); }
            }
            void Bird(float x, float y, float z, int s)
            {
                Vector3 A(float a, float b) => V(x, y + b, z + a * s); k.Tube(gold, A(0, 0), A(0.01f, 0.26f), 0.006f, 4); k.Tube(gold, A(0.05f, 0.02f), A(0.03f, 0.26f), 0.006f, 4); k.Tube(gold, A(-0.13f, 0.27f), A(0.07f, 0.33f), 0.012f, 6, true, 0.045f); k.Tube(gold, A(0.07f, 0.34f), A(0.05f, 0.46f), 0.018f, 6, true, 0.01f); k.Tube(gold, A(0.05f, 0.46f), A(0.1f, 0.55f), 0.01f, 6); k.Tube(gold, A(0.1f, 0.55f), A(0.22f, 0.53f), 0.014f, 6, true, 0.002f); for (int i = 0; i < 5; i++) k.Tube(gold, A(-0.2f + i * 0.045f, 0), A(-0.23f + i * 0.06f, 0.3f + i * 7 % 3 * 0.08f), 0.004f, 4);
            }
            void Bed(float x0, float x1, float z0, float z1)
            {
                B(wood, x0, x1, F + 0.1f, F + 0.32f, z0, z1); B(wood, x0, x1, F, F + 1.05f, z0, z0 + 0.06f); B(linen, x0 + 0.02f, x1 - 0.02f, F + 0.32f, F + 0.48f, z0 + 0.06f, z1 - 0.02f); if (old) { Turned(sheet, V((x0 + x1) / 2, F + 0.5f, (z0 + z1) / 2 + 0.1f), V(x1 - x0, 0.05f, 1.2f), 2, 9); return; }
                B(velvet, x0, x1 + 0.015f, F + 0.3f, F + 0.52f, z0 + 0.85f, z1); B(linen, x0, x1 + 0.016f, F + 0.47f, F + 0.53f, z0 + 0.7f, z0 + 0.9f); B(gold, x0, x1 + 0.018f, F + 0.515f, F + 0.525f, z1 - 0.34f, z1 - 0.3f); int pillows = x1 - x0 > 1 ? 2 : 1; for (int i = 0; i < pillows; i++) Turned(linen, V(Mathf.Lerp(x0, x1, (i + 0.5f) / pillows), F + 0.57f, z0 + 0.34f), V(0.5f, 0.14f, 0.36f), -14);
            }
            void Dust(float z0, float z1) { for (int i = 0; i < 9; i++) { float a = Mathf.Repeat(i * 0.618f, 1), b = Mathf.Repeat(i * 0.377f, 1); Turned(i % 3 == 0 ? pale : sheet, V(-0.1f + a * 0.9f, F + 0.025f, Mathf.Lerp(z0, z1, b)), V(0.16f + a * 0.2f, 0.012f, 0.1f + b * 0.16f), 0, a * 180); } }

            if (old) Dust(-9, 9); for (float z = -8; z < 9; z += 4) Chandelier(z);
            if (kind == 5)
            {
                // The tables themselves are the bar car's (TownEuroTrain.cs); here's the silver on them.
                foreach (int e in new[] { -1, 1 }) Curtains(e, -9.9f, 9.9f);
                foreach (var s in TrainPlans[5].Seats) { if (s.Yaw > 90 || Mathf.Abs(s.At.x + 0.48f) > 0.01f) continue; float z = s.At.z + 0.74f; foreach (float x in new[] { -1.08f, -0.48f, 1.07f }) { if (old) continue; k.Cyl(ivory, V(x, F + 0.737f, z - 0.16f), 0.1f, 0.012f, 16); k.Cyl(ivory, V(x, F + 0.737f, z + 0.16f), 0.1f, 0.012f, 16); foreach (int e in new[] { -1, 1 }) { B(gold, x - 0.135f, x - 0.125f, F + 0.737f, F + 0.742f, z + e * 0.16f - 0.08f, z + e * 0.16f + 0.08f); k.Cyl(glass, V(x + 0.13f, F + 0.737f, z + e * 0.07f), 0.008f, 0.09f, 6, false); k.Cyl(glass, V(x + 0.13f, F + 0.82f, z + e * 0.07f), 0.016f, 0.08f, 10, false, 0.5f, 0.034f); } } if (!old) { k.Cyl(mirror, V(-0.78f, F + 0.735f, z), 0.035f, 0.12f, 10, true, 0.5f, 0.02f); for (int i = 0; i < 5; i++) k.Dome(Pt(i % 2 == 0 ? "#F4E6E8" : "#D9566E"), V(-0.78f + Mathf.Cos(i * 1.26f) * 0.035f, F + 0.87f + i % 2 * 0.03f, z + Mathf.Sin(i * 1.26f) * 0.035f), 0.028f, 0.04f, 7, 3); } } return;
            }
            if (kind == 3)
            {
                foreach (int e in new[] { -1, 1 }) Curtains(e, -9.9f, 9.9f);
                for (int i = 0; i < 4; i++) { float z = -8.3f + i * 3.5f; Sofa(z, 2.1f); k.Cyl(gold, V(-0.98f, F, z + 1.75f), 0.13f, 0.02f, 14); k.Cyl(gold, V(-0.98f, F, z + 1.75f), 0.022f, 0.52f, 8); k.Cyl(wood, V(-0.98f, F + 0.52f, z + 1.75f), 0.24f, 0.03f, 18); if (!old) { Lamp(-0.98f, F + 0.55f, z + 1.75f); k.Cyl(glass, V(-0.86f, F + 0.55f, z + 1.66f), 0.03f, 0.08f, 10); } }
                for (int i = 0; i < 5; i++) { float z = -8.3f + i * 3.5f; Chair(1.06f, z, 270); if (i < 4) { k.Cyl(gold, V(1.12f, F, z + 1.75f), 0.1f, 0.02f, 12); k.Cyl(gold, V(1.12f, F, z + 1.75f), 0.018f, 0.55f, 8); k.Cyl(wood, V(1.12f, F + 0.55f, z + 1.75f), 0.19f, 0.025f, 16); if (!old) for (int j = 0; j < 7; j++) { float a = j * 0.9f; k.Tube(green, V(1.12f, F + 0.58f, z + 1.75f), V(1.12f + Mathf.Cos(a) * 0.13f, F + 0.85f + j % 3 * 0.07f, z + 1.75f + Mathf.Sin(a) * 0.15f), 0.012f, 5, true, 0.022f); } } }
                // The upright piano, its stool, and the little bar cart at the end.
                var body = old ? wood : black; B(body, -1.36f, -0.96f, F, F + 1.2f, 7.5f, 9.1f); B(body, -0.96f, -0.68f, F + 0.62f, F + 0.72f, 7.5f, 9.1f); foreach (float z in new[] { 7.55f, 9.05f }) B(body, -0.76f, -0.69f, F, F + 0.62f, z - 0.04f, z + 0.04f); B(ivory, -0.94f, -0.71f, F + 0.72f, F + 0.737f, 7.62f, 8.98f); for (int i = 0; i < 46; i++) { int o = i % 7; if (o == 2 || o == 6) continue; B(black, -0.94f, -0.8f, F + 0.737f, F + 0.752f, 7.645f + i * 0.0296f, 7.66f + i * 0.0296f); } B(gold, -0.958f, -0.95f, F + 0.95f, F + 0.97f, 7.9f, 8.7f); Turned(linen, V(-0.93f, F + 0.9f, 8.3f), V(0.012f, 0.26f, 0.42f), 0); foreach (float z in new[] { 7.62f, 8.98f }) { k.Tube(gold, V(-0.96f, F + 1.0f, z), V(-0.86f, F + 1.0f, z), 0.01f, 5); k.Cyl(glow, V(-0.86f, F + 1.0f, z), 0.014f, 0.09f, 8); }
                B(gold, -1.34f, -0.82f, F + 0.3f, F + 0.32f, 5.3f, 6.7f); B(gold, -1.34f, -0.82f, F + 0.8f, F + 0.82f, 5.3f, 6.7f); foreach (float x in new[] { -1.33f, -0.83f }) foreach (float z in new[] { 5.32f, 6.68f }) k.Cyl(gold, V(x, F, z), 0.014f, 0.95f, 6); string[] wine = { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD" }; for (int i = 0; i < 9; i++) { var c = old ? pale : Pt(wine[i * 3 % 5], 0.9f); var at = V(-1.22f + i % 2 * 0.15f, F + 0.82f, 5.45f + i * 0.13f); k.Cyl(c, at, 0.038f, 0.2f, 10); k.Cyl(c, at + V(0, 0.2f, 0), 0.038f, 0.09f, 10, true, 0.5f, 0.014f); }
                return;
            }
            if (kind == 4)
            {
                Curtains(1, -9.9f, 9.9f); k.Tube(gold, V(1.29f, F + 0.98f, -9.9f), V(1.29f, F + 0.98f, 9.9f), 0.018f, 8); B(wood, -TrainInner, -0.08f, F, 2.98f, 10.02f, 10.08f);
                for (int i = 0; i < 5; i++)
                {
                    float z = Bunk(i); B(wood, -TrainInner, -0.08f, F, 2.98f, z - 0.03f, z + 0.03f); Panel(-0.11f, z, z + 2.25f, 0); Panel(-0.11f, z + 3.25f, z + BunkLong, 0); B(wood, -0.13f, -0.09f, F + 2.02f, 2.98f, z + 2.25f, z + 3.25f); foreach (float d in new[] { z + 2.25f, z + 3.25f }) B(gold, -0.14f, -0.08f, F, F + 2.02f, d - 0.012f, d + 0.012f); B(gold, -0.14f, -0.08f, F + 2.0f, F + 2.03f, z + 2.24f, z + 3.26f);
                    k.Cyl(glow, V(-0.03f, F + 1.9f, z + 2.12f), 0.05f, 0.1f, 10, true, 0.5f, 0.03f); k.Tube(gold, V(-0.09f, F + 1.88f, z + 2.12f), V(-0.03f, F + 1.9f, z + 2.12f), 0.01f, 5); for (int j = 0; j <= i; j++) B(gold, -0.088f, -0.08f, F + 1.5f, F + 1.62f, z + 3.4f + j * 0.05f, z + 3.42f + j * 0.05f);
                    Bed(-1.36f, -0.6f, z + 0.1f, z + 2.1f); Chair(-1.05f, z + 3.6f, 180); Curtains(-1, z + 0.25f, z + 2.45f); if (i < 4) Curtains(-1, z + 2.7f, z + 3.8f);
                    // The basin in the corner, its mirror, a shelf with a lamp for reading.
                    B(wood, -1.36f, -1.06f, F, F + 0.78f, z + 2.3f, z + 2.75f); B(ivory, -1.37f, -1.04f, F + 0.78f, F + 0.82f, z + 2.28f, z + 2.77f); k.Ring(gold, V(-1.2f, F + 0.82f, z + 2.52f), 0.12f, 0.02f, 18); k.Flat(ivory, V(-1.2f, F + 0.823f, z + 2.52f), 0, 0.12f, 18); k.Tube(gold, V(-1.33f, F + 0.82f, z + 2.52f), V(-1.33f, F + 0.96f, z + 2.52f), 0.01f, 6); k.Tube(gold, V(-1.33f, F + 0.96f, z + 2.52f), V(-1.24f, F + 0.93f, z + 2.52f), 0.01f, 6); if (!old) Lamp(-1.3f, F + 1.05f, z + 0.13f); B(gold, -0.34f, -0.3f, F + 1.62f, F + 1.65f, z + 0.03f, z + 0.1f); if (!old) { B(linen, -0.5f, -0.2f, F + 0.95f, F + 1.62f, z + 0.04f, z + 0.075f); }
                }
                return;
            }
            // ---------- Yours ----------
            Curtains(1, -9.9f, 9.9f); Curtains(-1, -9.7f, -7.7f); Curtains(-1, -2.1f, 9.9f); Bed(-1.36f, -0.24f, -9.85f, -7.8f); if (!old) { B(pale, -1.2f, -0.4f, F + 1.05f, F + 1.5f, -9.93f, -9.86f); Lamp(-1.3f, F + 1.05f, -9.8f); Lamp(-0.3f, F + 1.05f, -9.8f); }
            foreach (float z in new[] { -7.515f, -4.565f }) { B(wood, -TrainInner, -0.22f, F, 2.98f, z - 0.035f, z + 0.035f); foreach (int e in new[] { -1, 1 }) { float q = z + e * 0.038f; B(pale, -1.25f, -0.35f, F + 0.9f, F + 1.95f, q - 0.005f, q + 0.005f); foreach (float y in new[] { F + 0.9f, F + 1.935f }) B(gold, -1.25f, -0.35f, y, y + 0.015f, q - 0.009f, q + 0.009f); } B(gold, -0.235f, -0.205f, F, 2.98f, z - 0.045f, z + 0.045f); }
            // A copper bath with a view.
            var copper = old ? Pt("#6F7A6A", 0.3f) : Pt("#C8743C", 0.95f); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 R(float t, float r, float y) => V(-0.98f + Mathf.Cos(t) * 0.37f * r, F + y, -6 + Mathf.Sin(t) * 0.85f * r); k.Quad(copper, R(a, 0.72f, 0.08f), R(a, 1, 0.62f), R(b, 1, 0.62f), R(b, 0.72f, 0.08f), one, one, one, one); k.Quad(copper, R(b, 0.68f, 0.14f), R(b, 0.93f, 0.62f), R(a, 0.93f, 0.62f), R(a, 0.68f, 0.14f), one, one, one, one); k.Tube(copper, R(a, 0.97f, 0.62f), R(b, 0.97f, 0.62f), 0.022f, 6, false); k.Tri(old ? copper : Pt("#CFEAF2", 0.95f), V(-0.98f, F + (old ? 0.14f : 0.46f), -6), R(b, 0.85f, old ? 0.14f : 0.46f), R(a, 0.85f, old ? 0.14f : 0.46f), one, one, one); } foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Dome(gold, V(-0.98f + e * 0.17f, F, -6 + f * 0.5f), 0.05f, 0.1f, 8, 3);
            k.Tube(gold, V(-1.33f, F, -5.1f), V(-1.33f, F + 0.95f, -5.1f), 0.018f, 8); k.Tube(gold, V(-1.33f, F + 0.95f, -5.1f), V(-1.15f, F + 0.85f, -5.3f), 0.018f, 8); if (!old) { for (int i = 0; i < 9; i++) k.Dome(linen, V(-1.15f + i % 3 * 0.13f, F + 0.44f, -6.6f + i * 0.09f), 0.07f + i % 2 * 0.03f, 0.08f, 8, 3); B(linen, -0.3f, -0.26f, F + 0.7f, F + 1.3f, -6.9f, -6.5f); k.Tube(gold, V(-0.28f, F + 1.3f, -7.0f), V(-0.28f, F + 1.3f, -6.4f), 0.012f, 6); k.Cyl(gold, V(-0.28f, F, -7.0f), 0.014f, 1.3f, 6); k.Cyl(gold, V(-0.28f, F, -6.4f), 0.014f, 1.3f, 6); }
            // The wardrobe of bottles, the sofa, the two chairs.
            B(wood, -1.36f, -0.78f, F, F + 2.1f, -3.85f, -2.25f); B(black, -0.785f, -0.775f, F + 0.9f, F + 2.0f, -3.78f, -2.32f); foreach (float y in new[] { F + 0.95f, F + 1.3f, F + 1.65f }) { B(gold, -0.79f, -0.68f, y, y + 0.015f, -3.75f, -2.35f); for (int i = 0; i < 8; i++) { if (old && i % 3 != 0) continue; var c = Pt(new[] { "#3E1420", "#214A2E", "#C9A24A", "#7A1F24", "#E9DFCD" }[(i * 3 + (int)(y * 10)) % 5], 0.9f); var at = V(-0.73f, y + 0.015f, -3.66f + i * 0.175f); k.Cyl(c, at, 0.036f, 0.17f, 9); k.Cyl(c, at + V(0, 0.17f, 0), 0.036f, 0.08f, 9, true, 0.5f, 0.013f); } } Sofa(0.6f, 2.9f); foreach (float z in new[] { -2.6f, 0.4f }) Chair(1.06f, z, 270); k.Cyl(gold, V(1.12f, F, -1.1f), 0.1f, 0.02f, 12); k.Cyl(gold, V(1.12f, F, -1.1f), 0.02f, 0.55f, 8); k.Cyl(wood, V(1.12f, F + 0.55f, -1.1f), 0.24f, 0.03f, 18); if (!old) { Lamp(1.12f, F + 0.58f, -1.1f); B(Surf.Get("weave", HeronRug[style]) ?? cloth, -0.58f, 0.8f, F + 0.013f, F + 0.03f, -2.2f, 3.2f); foreach (float z in new[] { -2.05f, 3.05f }) B(gold, -0.5f, 0.72f, F + 0.03f, F + 0.034f, z - 0.03f, z + 0.03f); }
            // The map table: every line in Europe under glass, and a little train of brass on it.
            foreach (float z in new[] { 4.45f, 6.05f }) foreach (float x in new[] { -1.3f, -0.54f }) k.Cyl(gold, V(x, F, z), 0.03f, 0.86f, 8, true, 0.5f, 0.02f); B(wood, -1.36f, -0.47f, F + 0.86f, F + 0.92f, 4.35f, 6.15f); B(Pt(old ? "#8E8876" : "#E8D9B0", 0.2f), -1.32f, -0.51f, F + 0.92f, F + 0.925f, 4.4f, 6.1f); if (!old) { var line = Pt("#A8322A", 0.3f); var dots = new[] { V(-1.2f, 0, 4.6f), V(-0.98f, 0, 4.78f), V(-0.72f, 0, 4.7f), V(-0.62f, 0, 5), V(-0.86f, 0, 5.15f), V(-1.12f, 0, 5.1f), V(-1.22f, 0, 5.42f), V(-0.94f, 0, 5.5f), V(-0.66f, 0, 5.46f), V(-0.6f, 0, 5.8f), V(-0.88f, 0, 5.9f), V(-1.18f, 0, 5.84f) }; for (int i = 0; i < dots.Length; i++) { var a = dots[i] + V(0, F + 0.929f, 0); k.Cyl(gold, a, 0.018f, 0.008f, 10); foreach (int j in new[] { 1, 4, 5 }) if ((i * j + j) % 3 != 1 && i + j < dots.Length) k.Tube(line, a, dots[i + j] + V(0, F + 0.929f, 0), 0.004f, 4, false); } for (int i = 0; i < 3; i++) B(Pt("#14203C", 0.8f), -0.88f, -0.84f, F + 0.935f, F + 0.97f, 5.1f + i * 0.085f, 5.175f + i * 0.085f); Lamp(-1.28f, F + 0.925f, 6.02f); }
            // Across from it a cabinet with the things people have left aboard, and books by the cab door.
            B(wood, 1.0f, 1.36f, F, F + 0.92f, 4.45f, 6.75f); B(gold, 0.99f, 1.37f, F + 0.92f, F + 0.935f, 4.44f, 6.76f); if (!old) { k.Cyl(mirror, V(1.18f, F + 0.935f, 4.8f), 0.05f, 0.2f, 12, true, 0.5f, 0.07f); k.Tube(gold, V(1.18f, F + 0.95f, 5.5f), V(1.18f, F + 1.06f, 5.5f), 0.09f, 20); k.Tube(ivory, V(1.1f, F + 1.05f, 6.2f), V(1.26f, F + 1.05f, 6.2f), 0.11f, 20); B(Pt("#7A1F24", 0.5f), 1.05f, 1.3f, F + 0.935f, F + 1.05f, 6.42f, 6.7f); }
            B(wood, -1.36f, -0.92f, F, F + 2, 7.65f, 9.75f); string[] spines = { "#7A1F24", "#1F3E6B", "#3B5D3A", "#C8A46A", "#4A2E5A", "#26282B" }; for (int r = 0; r < 5; r++) for (int i = 0; i < 30; i++) { float h = 0.2f + (i * 7 + r * 3) % 5 * 0.022f, z = 7.72f + i * 0.066f; if (old && (i + r) % 4 != 0) continue; B(Pt(spines[(i * 5 + r * 2) % 6], 0.35f), -0.925f, -0.9f, F + 0.14f + r * 0.36f, F + 0.14f + r * 0.36f + h, z, z + 0.055f); }
        }
    }
}
