using UnityEngine;

namespace PocketPet
{
    /// The two bikes you can call from your phone: a hardtail mountain bike (shares the cruiser's wheelbase,
    /// saddle and pedals, see BeachBike) and a motocross bike. Everything is drawn into small meshes with Kit.
    public partial class Town
    {
        static void BikeQuad(Pen p, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 A = p.P(a.x, a.y, a.z), B = p.P(b.x, b.y, b.z), C = p.P(c.x, c.y, c.z), D = p.P(d.x, d.y, d.z);
            p.K.Quad(m, A, B, C, D, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            p.K.Quad(m, A, D, C, B, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
        }

        /// A curved strip of plastic or foam: follows the spine (x is ignored), w wide to each side and t thick,
        /// with its middle raised by crown.
        static void BikeSkin(Pen p, Material m, Vector3[] spine, float[] w, float t, float crown)
        {
            const int across = 6;
            Vector3 At(int i, int j, bool top)
            {
                var a = spine[Mathf.Max(0, i - 1)]; var b = spine[Mathf.Min(spine.Length - 1, i + 1)];
                var along = (b - a).normalized; var up = new Vector3(0, along.z, -along.y); if (up.y < 0) up = -up;
                float s = j * 2f / across - 1;
                return spine[i] + V(s * w[i], 0, 0) + up * (crown * (1 - s * s) + (top ? 0 : -t));
            }
            for (int i = 0; i + 1 < spine.Length; i++)
            {
                for (int j = 0; j < across; j++)
                {
                    BikeQuad(p, m, At(i, j, true), At(i + 1, j, true), At(i + 1, j + 1, true), At(i, j + 1, true));
                    BikeQuad(p, m, At(i, j, false), At(i + 1, j, false), At(i + 1, j + 1, false), At(i, j + 1, false));
                }
                foreach (int j in new[] { 0, across }) BikeQuad(p, m, At(i, j, true), At(i + 1, j, true), At(i + 1, j, false), At(i, j, false));
            }
            foreach (int i in new[] { 0, spine.Length - 1 })
                for (int j = 0; j < across; j++) BikeQuad(p, m, At(i, j, true), At(i, j + 1, true), At(i, j + 1, false), At(i, j, false));
        }

        /// A flat side panel, outline given as (x out, y, z) going round, mirrored to side e.
        static void BikePanel(Pen p, Material m, int e, float thick, params Vector3[] o)
        {
            Vector3 mid = Vector3.zero; foreach (var q in o) mid += q; mid /= o.Length;
            Vector3 S(Vector3 q, float dx) => V(e * (q.x + dx), q.y, q.z);
            for (int i = 0; i < o.Length; i++)
            {
                var a = o[i]; var b = o[(i + 1) % o.Length];
                BikeQuad(p, m, S(mid, 0.008f), S(a, 0), S(b, 0), S(mid, 0.008f));
                BikeQuad(p, m, S(a, 0), S(b, 0), S(b, -thick), S(a, -thick));
            }
        }

        /// A tire you can see the knobs on, a rim, spokes and a brake disc, round its own middle.
        static void KnobWheel(Pen p, float r, float fat, float disc, int knobs, bool spokesBlack)
        {
            var rubber = Pt("#1B1C1F", 0.2f); var rim = Pt(spokesBlack ? "#202226" : "#C9CDD2", 0.7f); var steel = Pt("#B9BEC4", 0.8f);
            const int n = 32;
            Vector3 On(float a, float q, float x = 0) => V(x, Mathf.Sin(a) * q, Mathf.Cos(a) * q);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                p.Tube(rubber, On(a, r - fat), On(b, r - fat), fat * 0.9f, 8);
                p.Tube(rim, On(a, r - fat * 1.95f), On(b, r - fat * 1.95f), fat * 0.42f, 6);
                float s = a + (i % 2 == 0 ? 0.35f : -0.35f);
                p.Tube(steel, On(s, 0.03f, i % 4 < 2 ? 0.035f : -0.035f), On(a, r - fat * 2f), 0.0022f, 3);
            }
            for (int i = 0; i < knobs; i++)
            {
                float a = i * Mathf.PI * 2 / knobs, half = Mathf.PI / knobs * 0.55f;
                foreach (var (x, w, off) in new[] { (0f, 0.34f, 0f), (0.62f, 0.24f, 0.5f), (-0.62f, 0.24f, 0.5f) })
                {
                    float c = a + off * 2 * Mathf.PI / knobs, top = r + 0.004f - Mathf.Abs(x) * fat * 0.42f, low = top - fat * 0.45f;
                    Vector3 C(float da, float q, float dx) => On(c + da, q, (x + dx) * fat);
                    BikeQuad(p, rubber, C(-half, top, -w), C(half, top, -w), C(half, top, w), C(-half, top, w));
                    foreach (int e in new[] { -1, 1 })
                    {
                        BikeQuad(p, rubber, C(e * half, top, -w), C(e * half, top, w), C(e * half, low, w), C(e * half, low, -w));
                        BikeQuad(p, rubber, C(-half, top, e * w), C(half, top, e * w), C(half, low, e * w), C(-half, low, e * w));
                    }
                }
            }
            p.Tube(rim, V(-0.05f, 0, 0), V(0.05f, 0, 0), 0.026f, 12);
            // Brake disc on the left: a ring on six arms.
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                Vector3 I(float q, float ang) => On(ang, q, -0.052f);
                BikeQuad(p, steel, I(disc * 0.8f, a), I(disc * 0.8f, b), I(disc, b), I(disc, a));
                if (i % 4 == 0) p.Tube(steel, On(a, 0.02f, -0.05f), On(a + 0.3f, disc * 0.82f, -0.052f), 0.004f, 5);
            }
        }

        // ---------- Mountain bike ----------

        static void TrailFrame(Pen p, string paint)
        {
            var c = Pt(paint, 0.75f); var dark = Pt("#1B1D21", 0.4f); var chrome = Pt("#C9CDD2", 0.8f); var accent = Pt("#F4F1EA", 0.5f);
            Vector3 rear = V(0, BikeWheel, -BikeBase), crank = BikeCrank, post = V(0, 0.71f, -0.17f), top = V(0, 0.87f, 0.33f), low = V(0, 0.74f, 0.37f);
            p.Tube(c, low - V(0, 0.03f, -0.01f), top + V(0, 0.02f, 0), 0.03f, 14);
            p.Tube(c, crank, low, 0.031f, 14); p.Tube(c, post, top - V(0, 0.035f, 0), 0.024f, 14); p.Tube(c, crank, post + V(0, 0.03f, -0.01f), 0.022f, 12);
            p.Tube(accent, Vector3.Lerp(crank, low, 0.35f), Vector3.Lerp(crank, low, 0.8f), 0.0318f, 14);      // the band of white on the down tube
            p.Tube(c, V(-0.045f, 0.31f, 0.04f), V(0.045f, 0.31f, 0.04f), 0.03f, 12);
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(c, crank + V(e * 0.035f, 0, -0.02f), rear + V(e * 0.066f, 0, 0), 0.012f, 8); p.Tube(c, post + V(e * 0.02f, -0.05f, 0), rear + V(e * 0.066f, 0, 0), 0.0105f, 8);
                p.Box(c, e * 0.066f, BikeWheel, -BikeBase, 0.012f, 0.05f, 0.05f, true);
            }
            // Seat post, clamp, and a slim saddle.
            p.Tube(dark, post, V(0, 0.885f, -0.215f), 0.014f, 10); p.Tube(dark, post + V(0, 0.015f, -0.005f), post + V(0, 0.045f, -0.012f), 0.026f, 12);
            BikeSkin(p, dark, new[] { V(0, 0.93f, -0.36f), V(0, 0.925f, -0.31f), V(0, 0.918f, -0.24f), V(0, 0.92f, -0.16f), V(0, 0.915f, -0.08f) }, new[] { 0.05f, 0.07f, 0.055f, 0.026f, 0.016f }, 0.028f, 0.012f);
            foreach (int e in new[] { -1, 1 }) p.Tube(chrome, V(e * 0.022f, 0.888f, -0.32f), V(e * 0.022f, 0.888f, -0.12f), 0.0035f, 5);
            // Drivetrain: cassette, derailleur and the chain.
            for (int i = 0; i < 6; i++) p.Tube(chrome, V(0.032f + i * 0.005f, BikeWheel, -BikeBase), V(0.034f + i * 0.005f, BikeWheel, -BikeBase), 0.082f - i * 0.009f, 20);
            p.Tube(dark, V(0.06f, 0.3f, -BikeBase - 0.02f), V(0.055f, 0.2f, -BikeBase + 0.02f), 0.012f, 8);
            foreach (var y in new[] { 0.262f, 0.19f }) p.Tube(dark, V(0.042f, y, -BikeBase + 0.02f), V(0.05f, y, -BikeBase + 0.02f), 0.024f, 12);
            p.Tube(dark, V(0.044f, 0.392f, 0.04f), V(0.044f, 0.40f, -BikeBase), 0.0045f, 5); p.Tube(dark, V(0.044f, 0.228f, 0.04f), V(0.044f, 0.19f, -BikeBase + 0.03f), 0.0045f, 5);
            // Water bottle in its cage, a pump, the caliper and a red tail light.
            var at = Vector3.Lerp(crank, low, 0.3f) + V(0, 0.055f, -0.03f); var to = Vector3.Lerp(crank, low, 0.68f) + V(0, 0.055f, -0.03f);
            p.Tube(Pt("#E9F1F4", 0.6f), at, to, 0.033f, 14); p.Tube(Pt("#E5484D", 0.4f), to, to + (to - at).normalized * 0.035f, 0.02f, 12);
            foreach (var k in new[] { 0.1f, 0.5f }) { var q = Vector3.Lerp(at, to, k); p.Tube(dark, q, q + (to - at).normalized * 0.012f, 0.036f, 14); }
            p.Box(dark, -0.058f, BikeWheel + 0.06f, -BikeBase + 0.055f, 0.025f, 0.05f, 0.035f, true);
            p.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), 0, 0.82f, -0.226f, 0.03f, 0.045f, 0.018f, true);
        }

        public static readonly Vector3 TrailGrip = new Vector3(0.33f, 0.155f, 0.03f);

        /// Suspension fork, stem, wide flat bars with grips and levers, and a headlight.
        static void TrailFork(Pen p, string paint)
        {
            var dark = Pt("#1B1D21", 0.45f); var gold = Pt("#C9A24A", 0.8f); var c = Pt(paint, 0.75f); var chrome = Pt("#C9CDD2", 0.8f);
            var hub = V(0, BikeWheel, BikeBase) - BikeHead;
            Vector3 Leg(int e, float t) => Vector3.Lerp(V(e * 0.062f, -0.1f, 0.03f), hub + V(e * 0.062f, 0, -0.012f), t);
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(gold, Leg(e, 0), Leg(e, 0.5f), 0.016f, 12); p.Tube(dark, Leg(e, 0.4f), Leg(e, 1), 0.022f, 12);
                p.Tube(c, Leg(e, 0.52f), Leg(e, 0.72f), 0.0226f, 12);
                p.Tube(dark, V(0, 0.115f, 0.03f), V(e * 0.13f, 0.15f, 0.045f), 0.0135f, 10); p.Tube(dark, V(e * 0.13f, 0.15f, 0.045f), V(e * 0.37f, 0.155f, 0.025f), 0.0125f, 10);
                p.Tube(Pt("#2A2D33", 0.1f), V(e * 0.265f, 0.1545f, 0.034f), V(e * 0.385f, 0.155f, 0.024f), 0.0175f, 12); p.Tube(c, V(e * 0.383f, 0.155f, 0.024f), V(e * 0.391f, 0.155f, 0.0235f), 0.019f, 12);
                p.Tube(chrome, V(e * 0.225f, 0.145f, 0.05f), V(e * 0.34f, 0.128f, 0.085f), 0.0045f, 6); p.Box(dark, e * 0.225f, 0.15f, 0.045f, 0.035f, 0.022f, 0.035f, true);
                // Cables, down to the frame.
                p.Tube(dark, V(e * 0.215f, 0.145f, 0.06f), V(e * 0.1f, 0.07f, 0.13f), 0.003f, 4); p.Tube(dark, V(e * 0.1f, 0.07f, 0.13f), V(e * 0.03f, -0.06f, 0.06f), 0.003f, 4);
            }
            p.Tube(dark, V(-0.075f, -0.1f, 0.025f), V(0.075f, -0.1f, 0.025f), 0.026f, 12);
            p.Tube(dark, Leg(-1, 0.5f) + V(0, 0, 0.022f), Leg(1, 0.5f) + V(0, 0, 0.022f), 0.012f, 8);
            p.Tube(dark, V(0, -0.02f, -0.03f), V(0, 0.115f, -0.02f), 0.024f, 12); p.Tube(dark, V(0, 0.1f, -0.02f), V(0, 0.115f, 0.035f), 0.02f, 10);
            p.Tube(dark, V(0.05f, 0.175f, 0.03f), V(0.05f, 0.175f, 0.09f), 0.02f, 12); p.Tube(Shapes.Glow(Shapes.Hex("#FFF6DA")), V(0.05f, 0.175f, 0.09f), V(0.05f, 0.175f, 0.093f), 0.017f, 12);
            p.Box(dark, -0.058f, hub.y + 0.075f, hub.z - 0.05f, 0.025f, 0.05f, 0.035f, true);
        }

        public static void BuildTrailBike(Transform root, string paint, out Transform fork, out Transform front, out Transform back, out Transform crank, out Transform left, out Transform right)
        {
            Piece(root, "Frame", Vector3.zero, p => TrailFrame(p, paint));
            back = Piece(root, "Back wheel", V(0, BikeWheel, -BikeBase), p => KnobWheel(p, BikeWheel - 0.004f, 0.029f, 0.085f, 30, true));
            fork = Piece(root, "Fork", BikeHead, p => TrailFork(p, paint));
            front = Piece(fork, "Front wheel", V(0, BikeWheel, BikeBase) - BikeHead, p => KnobWheel(p, BikeWheel - 0.004f, 0.029f, 0.09f, 30, true));
            crank = Piece(root, "Crank", BikeCrank, CruiserCrank);
            left = Piece(root, "Left pedal", BikeCrank, CruiserPedal);
            right = Piece(root, "Right pedal", BikeCrank, CruiserPedal);
        }

        // ---------- Dirt bike ----------

        public const float MotoFront = 0.348f, MotoBack = 0.335f, MotoRake = 27;
        public static readonly Vector3 MotoHead = new Vector3(0, 0.95f, 0.45f), MotoFrontHub = new Vector3(0, MotoFront, 0.757f), MotoBackHub = new Vector3(0, MotoBack, -0.72f);
        public static readonly Vector3 MotoSeat = new Vector3(0, 0.95f, -0.17f), MotoPeg = new Vector3(0.2f, 0.42f, -0.1f), MotoGrip = new Vector3(0.36f, 0.235f, -0.035f);

        /// A spot given on the parked bike, seen from the tilted fork.
        static Vector3 InFork(Vector3 v)
        {
            v -= MotoHead; float a = MotoRake * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return V(v.x, v.y * c - v.z * s, v.y * s + v.z * c);
        }

        static void MotoFrame(Pen p, string paint)
        {
            var c = Pt(paint, 0.6f); var white = Pt("#F2F1EC", 0.55f); var alloy = Pt("#B4B9BF", 0.7f); var dark = Pt("#1D1F23", 0.35f); var engine = Pt("#6E7278", 0.6f); var steel = Pt("#D3D7DB", 0.85f); var seat = Pt("#25272C", 0.12f);
            var spring = Pt("#F2B705", 0.6f);
            // Twin spars, down tube, cradle and subframe.
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(alloy, V(e * 0.03f, 0.9f, 0.4f), V(e * 0.1f, 0.74f, 0.08f), 0.027f, 10); p.Tube(alloy, V(e * 0.1f, 0.74f, 0.08f), V(e * 0.105f, 0.56f, -0.14f), 0.026f, 10); p.Tube(alloy, V(e * 0.105f, 0.56f, -0.14f), V(e * 0.095f, 0.36f, -0.17f), 0.025f, 10);
                p.Tube(alloy, V(e * 0.025f, 0.6f, 0.36f), V(e * 0.07f, 0.31f, 0.2f), 0.017f, 8); p.Tube(alloy, V(e * 0.07f, 0.31f, 0.2f), V(e * 0.09f, 0.3f, -0.14f), 0.017f, 8);
                p.Tube(alloy, V(e * 0.09f, 0.74f, -0.02f), V(e * 0.075f, 0.88f, -0.6f), 0.013f, 8); p.Tube(alloy, V(e * 0.1f, 0.56f, -0.15f), V(e * 0.075f, 0.86f, -0.55f), 0.012f, 8);
                // Swingarm, chain adjuster and foot peg.
                p.Tube(alloy, V(e * 0.085f, 0.41f, -0.17f), V(e * 0.105f, 0.365f, -0.42f), 0.029f, 10); p.Tube(alloy, V(e * 0.105f, 0.365f, -0.42f), V(e * 0.105f, MotoBack, -0.76f), 0.023f, 10);
                p.Tube(steel, V(e * 0.11f, MotoBack, -0.72f), V(e * 0.135f, MotoBack, -0.72f), 0.02f, 8);
                p.Box(steel, e * 0.2f, 0.4f, -0.1f, 0.11f, 0.02f, 0.05f, true); p.Tube(dark, V(e * 0.09f, 0.39f, -0.12f), V(e * 0.15f, 0.395f, -0.1f), 0.012f, 6);
                for (int i = 0; i < 4; i++) foreach (var z in new[] { -0.12f, -0.08f }) p.Box(steel, e * (0.16f + i * 0.026f), 0.415f, z, 0.008f, 0.012f, 0.01f);
                // Radiator behind each shroud.
                p.Box(dark, e * 0.115f, 0.77f, 0.3f, 0.1f, 0.25f, 0.035f, true); for (int i = 0; i < 9; i++) p.Box(alloy, e * 0.115f, 0.66f + i * 0.027f, 0.32f, 0.095f, 0.006f, 0.004f, true);
            }
            p.Tube(alloy, V(0, 0.86f, 0.5f), V(0, 1.0f, 0.425f), 0.035f, 14); p.Tube(alloy, V(0, 0.84f, 0.48f), V(0, 0.6f, 0.36f), 0.022f, 10);
            // The engine: cases, covers, a finned barrel leaning forward, the head, and the kick starter.
            p.Tube(engine, V(-0.105f, 0.42f, 0.05f), V(0.105f, 0.42f, 0.05f), 0.135f, 20); p.Tube(engine, V(-0.1f, 0.43f, -0.1f), V(0.1f, 0.43f, -0.1f), 0.105f, 18);
            p.Tube(dark, V(0.1f, 0.42f, 0.05f), V(0.135f, 0.42f, 0.05f), 0.108f, 20); p.Tube(alloy, V(0.133f, 0.42f, 0.05f), V(0.14f, 0.42f, 0.05f), 0.07f, 16);
            p.Tube(alloy, V(-0.1f, 0.42f, 0.05f), V(-0.13f, 0.42f, 0.05f), 0.09f, 18); p.Tube(dark, V(-0.128f, 0.42f, 0.05f), V(-0.134f, 0.42f, 0.05f), 0.05f, 14);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; p.Tube(steel, V(0.133f, 0.42f + Mathf.Sin(a) * 0.092f, 0.05f + Mathf.Cos(a) * 0.092f), V(0.141f, 0.42f + Mathf.Sin(a) * 0.092f, 0.05f + Mathf.Cos(a) * 0.092f), 0.008f, 6); }
            Vector3 b0 = V(0, 0.52f, 0.075f), b1 = V(0, 0.75f, 0.125f);
            p.Tube(engine, b0, b1, 0.075f, 16); for (int i = 0; i < 7; i++) { var q = Vector3.Lerp(b0, b1, 0.18f + i * 0.09f); p.Tube(alloy, q, q + V(0, 0.007f, 0.0015f), 0.098f, 18); }
            p.Box(alloy, 0, 0.765f, 0.13f, 0.15f, 0.07f, 0.16f, true); p.Box(c, 0, 0.807f, 0.13f, 0.12f, 0.018f, 0.13f);
            p.Tube(steel, V(0.14f, 0.45f, -0.1f), V(0.165f, 0.56f, -0.2f), 0.009f, 8); p.Tube(steel, V(0.16f, 0.56f, -0.2f), V(0.215f, 0.565f, -0.2f), 0.009f, 8);
            p.Tube(steel, V(-0.13f, 0.36f, 0.0f), V(-0.155f, 0.35f, 0.13f), 0.008f, 6);      // gear lever
            p.Box(dark, 0, 0.275f, 0.04f, 0.2f, 0.02f, 0.34f, true);                          // skid plate
            // The exhaust: a titanium header sweeping round to a fat can by the seat.
            var ti = Pt("#A58F7A", 0.75f); var blue = Pt("#6C7FA0", 0.75f);
            var pipe = new[] { V(0.02f, 0.72f, 0.21f), V(0.05f, 0.64f, 0.27f), V(0.105f, 0.56f, 0.26f), V(0.14f, 0.54f, 0.17f), V(0.145f, 0.57f, 0.02f), V(0.14f, 0.63f, -0.14f), V(0.135f, 0.71f, -0.3f), V(0.135f, 0.75f, -0.38f) };
            for (int i = 0; i + 1 < pipe.Length; i++) { p.Tube(i == 1 || i == 3 ? blue : ti, pipe[i], pipe[i + 1], 0.021f, 12); p.Ball(ti, pipe[i].x, pipe[i].y, pipe[i].z, 0.021f, 10); }
            Vector3 m0 = pipe[7], m1 = V(0.135f, 0.86f, -0.76f);
            p.Tube(ti, m0, Vector3.Lerp(m0, m1, 0.12f), 0.035f, 14); p.Tube(alloy, Vector3.Lerp(m0, m1, 0.1f), Vector3.Lerp(m0, m1, 0.9f), 0.052f, 16);
            p.Tube(dark, Vector3.Lerp(m0, m1, 0.88f), m1, 0.053f, 16); p.Tube(steel, m1, m1 + (m1 - m0).normalized * 0.025f, 0.025f, 12); p.Tube(dark, m1 + (m1 - m0).normalized * 0.0251f, m1 + (m1 - m0).normalized * 0.026f, 0.02f, 12);
            p.Tube(c, Vector3.Lerp(m0, m1, 0.35f), Vector3.Lerp(m0, m1, 0.62f), 0.0525f, 16);
            // Shock with a bright spring; chain and sprockets.
            Vector3 s0 = V(0, 0.4f, -0.27f), s1 = V(0, 0.72f, -0.18f);
            p.Tube(steel, s0, s1, 0.014f, 10); p.Tube(dark, Vector3.Lerp(s0, s1, 0.7f), s1, 0.03f, 12);
            for (int i = 0; i < 56; i++) { Vector3 Q(int k) { float a = k * Mathf.PI / 4; return Vector3.Lerp(s0, s1, 0.1f + k * 0.0125f) + V(Mathf.Cos(a) * 0.04f, 0, Mathf.Sin(a) * 0.04f); } p.Tube(spring, Q(i), Q(i + 1), 0.0065f, 5); }
            p.Tube(dark, V(-0.075f, 0.475f, -0.13f), V(-0.075f, MotoBack + 0.095f, -0.72f), 0.008f, 5); p.Tube(dark, V(-0.075f, 0.385f, -0.13f), V(-0.075f, MotoBack - 0.095f, -0.72f), 0.008f, 5);
            p.Box(dark, -0.075f, 0.3f, -0.5f, 0.035f, 0.07f, 0.11f, true);
            // Plastics: tank, shrouds, seat, side plates and the rear fender.
            BikeSkin(p, white, new[] { V(0, 0.94f, 0.4f), V(0, 0.985f, 0.33f), V(0, 1.0f, 0.24f), V(0, 0.985f, 0.14f) }, new[] { 0.055f, 0.1f, 0.115f, 0.1f }, 0.16f, 0.02f);
            p.Tube(dark, V(0, 1.0f, 0.27f), V(0, 1.035f, 0.275f), 0.032f, 14);
            BikeSkin(p, seat, new[] { V(0, 1.0f, 0.26f), V(0, 0.985f, 0.14f), V(0, 0.965f, 0f), V(0, 0.955f, -0.15f), V(0, 0.955f, -0.32f), V(0, 0.965f, -0.5f), V(0, 0.975f, -0.6f) }, new[] { 0.045f, 0.065f, 0.078f, 0.088f, 0.092f, 0.085f, 0.06f }, 0.075f, 0.014f);
            BikeSkin(p, c, new[] { V(0, 0.93f, -0.42f), V(0, 0.935f, -0.56f), V(0, 0.965f, -0.7f), V(0, 1.0f, -0.84f), V(0, 1.03f, -0.99f), V(0, 1.035f, -1.05f) }, new[] { 0.09f, 0.098f, 0.1f, 0.092f, 0.07f, 0.045f }, 0.012f, 0.022f);
            p.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), 0, 0.985f, -0.95f, 0.07f, 0.025f, 0.02f, true);
            foreach (int e in new[] { -1, 1 })
            {
                BikePanel(p, c, e, 0.008f, V(0.115f, 0.975f, 0.2f), V(0.15f, 0.96f, 0.4f), V(0.185f, 0.86f, 0.47f), V(0.185f, 0.7f, 0.4f), V(0.165f, 0.62f, 0.3f), V(0.135f, 0.74f, 0.16f), V(0.112f, 0.88f, 0.06f));
                BikePanel(p, white, e, 0.004f, V(0.158f, 0.91f, 0.24f), V(0.18f, 0.88f, 0.4f), V(0.194f, 0.8f, 0.41f), V(0.18f, 0.72f, 0.33f), V(0.158f, 0.8f, 0.2f));
                BikePanel(p, dark, e, 0.004f, V(0.166f, 0.9f, 0.27f), V(0.186f, 0.865f, 0.39f), V(0.194f, 0.83f, 0.4f), V(0.172f, 0.85f, 0.23f));
                BikePanel(p, white, e, 0.008f, V(0.1f, 0.9f, -0.1f), V(0.115f, 0.905f, -0.3f), V(0.1f, 0.93f, -0.58f), V(0.112f, 0.82f, -0.52f), V(0.125f, 0.68f, -0.32f), V(0.12f, 0.66f, -0.18f), V(0.108f, 0.76f, -0.08f));
                BikePanel(p, c, e, 0.004f, V(0.122f, 0.885f, -0.32f), V(0.111f, 0.915f, -0.55f), V(0.118f, 0.845f, -0.51f), V(0.126f, 0.8f, -0.36f));
            }
        }

        /// Fork, clamps, bars, front fender and the headlight mask: everything that turns.
        static void MotoFork(Pen p, string paint)
        {
            var c = Pt(paint, 0.6f); var white = Pt("#F2F1EC", 0.55f); var alloy = Pt("#B4B9BF", 0.7f); var dark = Pt("#1D1F23", 0.35f); var gold = Pt("#C9A24A", 0.8f); var steel = Pt("#D3D7DB", 0.85f);
            var hub = InFork(MotoFrontHub);
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * 0.098f;
                p.Tube(gold, V(x, 0.1f, hub.z), V(x, -0.36f, hub.z), 0.0285f, 16); p.Tube(steel, V(x, -0.36f, hub.z), V(x, hub.y + 0.02f, hub.z), 0.0235f, 14);
                p.Tube(dark, V(x, 0.095f, hub.z), V(x, 0.108f, hub.z), 0.026f, 14); p.Box(dark, x, hub.y + 0.01f, hub.z, 0.05f, 0.09f, 0.06f, true);
                BikePanel(p, white, e, 0.01f, V(0.112f, hub.y + 0.31f, hub.z + 0.04f), V(0.118f, hub.y + 0.28f, hub.z + 0.055f), V(0.12f, hub.y + 0.02f, hub.z + 0.05f), V(0.12f, hub.y, hub.z - 0.03f), V(0.112f, hub.y + 0.3f, hub.z - 0.025f));
                foreach (var y in new[] { -0.09f, 0.055f }) p.Box(alloy, x * 0.55f, y, hub.z * 0.6f, 0.13f, 0.035f, 0.075f, true);
                // Bars: up from the clamp, out and back a touch, with a grip, guard and lever.
                p.Tube(dark, V(e * 0.045f, 0.08f, 0), V(e * 0.045f, 0.13f, 0.005f), 0.016f, 10);
                p.Tube(alloy, V(0, 0.14f, 0.005f), V(e * 0.1f, 0.14f, 0.005f), 0.0135f, 10); p.Tube(alloy, V(e * 0.1f, 0.14f, 0.005f), V(e * 0.2f, 0.225f, 0.0f), 0.013f, 10); p.Tube(alloy, V(e * 0.2f, 0.225f, 0), V(e * 0.41f, 0.24f, -0.05f), 0.0125f, 10);
                p.Tube(Pt("#2A2D33", 0.1f), V(e * 0.3f, 0.232f, -0.024f), V(e * 0.415f, 0.24f, -0.051f), 0.0185f, 12);
                p.Tube(steel, V(e * 0.27f, 0.225f, 0.0f), V(e * 0.38f, 0.225f, 0.035f), 0.005f, 6); p.Box(dark, e * 0.265f, 0.225f, -0.01f, 0.03f, 0.03f, 0.03f, true);
                BikeQuad(p, c, V(e * 0.27f, 0.275f, 0.08f), V(e * 0.4f, 0.28f, 0.065f), V(e * 0.415f, 0.19f, 0.02f), V(e * 0.29f, 0.18f, 0.04f));      // hand guards
                p.Tube(dark, V(e * 0.29f, 0.22f, 0.045f), V(e * 0.25f, 0.215f, 0.0f), 0.008f, 6);
            }
            p.Tube(c, V(-0.11f, 0.2f, 0.0f), V(0.11f, 0.2f, 0.0f), 0.024f, 12);              // crossbar pad
            // Front fender: a long beak over the wheel, dipping at the tip.
            Vector3 F(float y, float z) => InFork(V(0, y, z));
            BikeSkin(p, c, new[] { F(0.79f, 0.44f), F(0.815f, 0.55f), F(0.83f, 0.67f), F(0.835f, 0.8f), F(0.825f, 0.92f), F(0.8f, 1.03f), F(0.785f, 1.075f) }, new[] { 0.062f, 0.088f, 0.092f, 0.085f, 0.074f, 0.055f, 0.03f }, 0.01f, 0.024f);
            // Headlight mask.
            BikeSkin(p, white, new[] { F(1.17f, 0.44f), F(1.12f, 0.505f), F(1.03f, 0.56f), F(0.93f, 0.595f), F(0.87f, 0.6f) }, new[] { 0.06f, 0.1f, 0.118f, 0.1f, 0.07f }, 0.02f, 0.028f);
            BikeSkin(p, dark, new[] { F(1.09f, 0.55f), F(1.03f, 0.583f), F(0.95f, 0.611f) }, new[] { 0.066f, 0.08f, 0.066f }, 0.02f, 0.026f);
            BikeSkin(p, Shapes.Glow(Shapes.Hex("#FFF6DA")), new[] { F(1.07f, 0.569f), F(1.03f, 0.591f), F(0.97f, 0.612f) }, new[] { 0.05f, 0.062f, 0.05f }, 0.01f, 0.026f);
            p.Box(dark, -0.062f, hub.y + 0.1f, hub.z - 0.045f, 0.03f, 0.08f, 0.04f, true);
        }

        public static void BuildDirtBike(Transform root, string paint, out Transform fork, out Transform front, out Transform back)
        {
            Piece(root, "Frame", Vector3.zero, p => MotoFrame(p, paint));
            back = Piece(root, "Back wheel", MotoBackHub, p => { KnobWheel(p, MotoBack, 0.056f, 0.12f, 26, true); var gold = Pt("#C9A24A", 0.8f); p.Tube(gold, V(-0.079f, 0, 0), V(-0.072f, 0, 0), 0.098f, 26); });
            fork = Piece(root, "Fork", MotoHead, p => MotoFork(p, paint));
            fork.localRotation = Quaternion.Euler(-MotoRake, 0, 0);
            front = Piece(fork, "Front wheel", InFork(MotoFrontHub), p => KnobWheel(p, MotoFront, 0.045f, 0.13f, 30, true));
        }

        /// A motocross helmet, round the middle of a head, facing +Z.
        public static Transform MotoHelmet(Transform parent, string paint)
        {
            return Piece(parent, "Helmet", Vector3.zero, p =>
            {
                var c = Pt(paint, 0.75f); var white = Pt("#F2F1EC", 0.75f); var dark = Pt("#15171B", 0.4f);
                const int round = 24, up = 14;
                // The shell: an egg with an eye opening left out at the front.
                Vector3 S(int i, int j, float k = 1)
                {
                    float a = i * Mathf.PI * 2 / round, b = Mathf.Lerp(-0.95f, Mathf.PI / 2, j / (float)up);
                    return V(Mathf.Sin(a) * Mathf.Cos(b) * 0.128f * k, Mathf.Sin(b) * 0.155f * k, Mathf.Cos(a) * Mathf.Cos(b) * 0.158f * k - 0.008f);
                }
                for (int i = 0; i < round; i++)
                    for (int j = 0; j < up; j++)
                    {
                        float a = (i + 0.5f) * 360f / round; a = a > 180 ? 360 - a : a; float h = Mathf.Lerp(-54, 90, (j + 0.5f) / up);
                        bool eyes = a < 62 && h > -12 && h < 30;
                        var m = eyes ? dark : a > 62 && a < 112 && h < 52 ? white : c;
                        float k = eyes ? 0.93f : 1;
                        BikeQuad(p, m, S(i, j, k), S(i + 1, j, k), S(i + 1, j + 1, k), S(i, j + 1, k));
                    }
                // Goggles across the opening, a chin bar with vents, and the peak.
                for (int i = -5; i < 5; i++)
                {
                    Vector3 G(int q, float y) { float a = q * 0.19f; return V(Mathf.Sin(a) * 0.128f, y, Mathf.Cos(a) * 0.158f - 0.002f); }
                    BikeQuad(p, Pt("#E8873A", 0.88f), G(i, -0.022f), G(i + 1, -0.022f), G(i + 1, 0.055f), G(i, 0.055f));
                    foreach (var y in new[] { -0.026f, 0.058f }) p.Tube(dark, G(i, y), G(i + 1, y), 0.008f, 6);
                }
                var chin = new[] { V(-0.12f, -0.075f, 0.05f), V(-0.085f, -0.085f, 0.13f), V(-0.035f, -0.09f, 0.185f), V(0.035f, -0.09f, 0.185f), V(0.085f, -0.085f, 0.13f), V(0.12f, -0.075f, 0.05f) };
                for (int i = 0; i + 1 < chin.Length; i++) { p.Tube(i == 2 ? dark : c, chin[i], chin[i + 1], 0.03f, 12); p.Ball(c, chin[i].x, chin[i].y - 0.01f, chin[i].z, 0.03f, 10); }
                BikeSkin(p, c, new[] { V(0, 0.115f, 0.08f), V(0, 0.125f, 0.15f), V(0, 0.12f, 0.22f), V(0, 0.105f, 0.27f) }, new[] { 0.1f, 0.098f, 0.085f, 0.06f }, 0.007f, 0.018f);
            });
        }
    }
}
