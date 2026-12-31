using UnityEngine;

namespace PocketPet
{
    /// The four nobody sells: you win them at the Eastgate air show. A Mustang, a Pitts, an Extra and a Gee Bee. One seat, a tail
    /// wheel, and a glass bubble with the pilot sitting up in it.
    public partial class AirSpec
    {
        /// One seat under glass: where the glass begins and ends, how high it stands over the body, and where the pilot's eyes are.
        public bool Bubble; public float GlassD0, GlassD1, GlassHigh, EyeD;
        /// A round engine in a barrel of a cowl; a radiator slung under the belly; squares painted round the nose.
        public bool Radial, Scoop, Checks;
        /// The lower wing of a biplane: its height, where its front is, and how far it reaches.
        public Vector3 Under;

        public static readonly AirSpec Mustang = new AirSpec
        {
            Id = "p51", Name = "P-51 Mustang", Cowl = true, SlimTail = true, Bubble = true, Scoop = true, Checks = true, Power = Drive.Nose, Piston = true, PropR = 1.70f, Blades = 4, Sit = 11.5f,
            Length = 9.83f, Half = 0.47f, Belly = 1.14f, Tall = 1.40f, NoseD = 2.95f, NoseLen = 3.7f, TailLen = 4.5f, GlassD0 = 3.55f, GlassD1 = 5.95f, GlassHigh = 0.46f, EyeD = 4.62f,
            WindowsFrom = 5.2f, WindowsTo = 5.2f, Pitch = 0.8f, WinTop = 0.47f, WinLow = 0.10f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 4.9f },
            WingD = 2.85f, WingY = 1.42f, Sweep = 3.5f, Rise = 5, Span = 5.64f, Root = 2.62f, KinkX = 2.6f, Kink = 2.05f, Tip = 1.25f, Winglet = 0,
            FinD = 7.85f, FinRoot = 1.55f, FinTip = 0.80f, FinTop = 3.25f, FinSweep = 20, TailD = 7.75f, TailRoot = 1.35f, TailTip = 0.78f, TailSpan = 2.01f, TailY = 2.12f, TailBack = 0.10f, TailRise = 0,
            GearX = 1.78f, WheelR = 0.34f, NoseGear = -5.75f, NoseR = 0.16f, LegWheels = 1, TitleD = 6.55f, TitleWide = 1.5f, TitleTall = 0.42f, TitleAt = 82,
        };

        public static readonly AirSpec Pitts = new AirSpec
        {
            Id = "pitts", Name = "Pitts Special", Cowl = true, SlimTail = true, Bubble = true, HighWing = true, Under = new Vector3(0.74f, 1.98f, 2.86f), Power = Drive.Nose, Piston = true, PropR = 0.97f, Blades = 3, Sit = 12,
            Length = 5.71f, Half = 0.42f, Belly = 0.60f, Tall = 1.12f, NoseD = 1.52f, NoseLen = 2.0f, TailLen = 2.75f, GlassD0 = 2.42f, GlassD1 = 3.85f, GlassHigh = 0.40f, EyeD = 3.06f,
            WindowsFrom = 3.2f, WindowsTo = 3.2f, Pitch = 0.7f, WinTop = 0.38f, WinLow = 0.08f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.1f },
            WingD = 1.42f, WingY = 2.14f, Sweep = 5, Rise = 0, Span = 3.05f, Root = 1.02f, KinkX = 1.6f, Kink = 1.02f, Tip = 0.98f, Winglet = 0,
            FinD = 4.62f, FinRoot = 1.02f, FinTip = 0.55f, FinTop = 2.10f, FinSweep = 26, TailD = 4.60f, TailRoot = 0.92f, TailTip = 0.58f, TailSpan = 1.26f, TailY = 1.36f, TailBack = 0.22f, TailRise = 0,
            GearX = 0.80f, WheelR = 0.20f, HingeY = 0.72f, NoseGear = -3.72f, NoseR = 0.09f, LegWheels = 1, FixedLegs = true, Spats = true, TitleD = 3.95f, TitleWide = 0.9f, TitleTall = 0.30f, TitleAt = 84,
        };

        public static readonly AirSpec Extra = new AirSpec
        {
            Id = "extra", Name = "Extra 330", Cowl = true, SlimTail = true, Bubble = true, Power = Drive.Nose, Piston = true, PropR = 1.00f, Blades = 3, Sit = 10.5f,
            Length = 6.71f, Half = 0.41f, Belly = 0.66f, Tall = 1.10f, NoseD = 1.95f, NoseLen = 2.35f, TailLen = 3.3f, GlassD0 = 2.55f, GlassD1 = 4.35f, GlassHigh = 0.42f, EyeD = 3.36f,
            WindowsFrom = 3.4f, WindowsTo = 3.4f, Pitch = 0.7f, WinTop = 0.37f, WinLow = 0.08f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.5f },
            WingD = 1.92f, WingY = 1.14f, Sweep = 3, Rise = 0, Span = 3.75f, Root = 1.72f, KinkX = 2.0f, Kink = 1.28f, Tip = 0.78f, Winglet = 0,
            FinD = 5.42f, FinRoot = 1.16f, FinTip = 0.62f, FinTop = 2.32f, FinSweep = 13, TailD = 5.35f, TailRoot = 0.98f, TailTip = 0.60f, TailSpan = 1.60f, TailY = 1.42f, TailBack = 0.10f, TailRise = 0,
            GearX = 0.88f, WheelR = 0.19f, HingeY = 0.80f, NoseGear = -4.45f, NoseR = 0.09f, LegWheels = 1, FixedLegs = true, Spats = true, TitleD = 4.55f, TitleWide = 1.1f, TitleTall = 0.32f, TitleAt = 82,
        };

        public static readonly AirSpec GeeBee = new AirSpec
        {
            Id = "geebee", Name = "Gee Bee Racer", Cowl = true, SlimTail = true, Bubble = true, Radial = true, Checks = true, Power = Drive.Nose, Piston = true, PropR = 1.24f, Blades = 2, Sit = 12,
            Length = 5.41f, Half = 0.77f, Belly = 0.62f, Tall = 1.62f, NoseD = 1.70f, NoseLen = 1.5f, TailLen = 3.45f, GlassD0 = 3.02f, GlassD1 = 4.45f, GlassHigh = 0.56f, EyeD = 3.78f,
            WindowsFrom = 3.7f, WindowsTo = 3.7f, Pitch = 0.6f, WinTop = 0.54f, WinLow = 0.10f, Doors = new float[0], Exits = new float[0], Holds = new float[0], SideDoors = new[] { 3.8f },
            WingD = 1.42f, WingY = 1.02f, Sweep = 4, Rise = 4, Span = 3.81f, Root = 1.62f, KinkX = 2.1f, Kink = 1.36f, Tip = 0.72f, Winglet = 0,
            FinD = 4.32f, FinRoot = 1.02f, FinTip = 0.60f, FinTop = 2.42f, FinSweep = 24, TailD = 4.40f, TailRoot = 0.92f, TailTip = 0.55f, TailSpan = 1.45f, TailY = 1.70f, TailBack = 0.16f, TailRise = 0,
            GearX = 1.02f, WheelR = 0.27f, HingeY = 0.98f, NoseGear = -3.45f, NoseR = 0.10f, LegWheels = 1, FixedLegs = true, Spats = true, TitleD = 2.75f, TitleWide = 1.1f, TitleTall = 0.62f, TitleAt = 86,
        };

        /// What you can win and nobody sells.
        public static AirSpec[] Prizes => prizes ??= new[] { Mustang, Pitts, GeeBee, Extra }; static AirSpec[] prizes;
    }

    public partial class Airframe
    {
        /// Set while Parked makes one that somebody is flying: a helmet and shoulders under the glass.
        public static bool Flown;

        // The nose of one with the glass standing on top of the body instead of being part of it, and a barrel with a round engine in it.
        static readonly float[,] SportShape = { { 0, 0.655f, 0.315f, 0.36f }, { 0.02f, 0.690f, 0.275f, 0.45f }, { 0.06f, 0.735f, 0.215f, 0.55f }, { 0.16f, 0.795f, 0.135f, 0.68f }, { 0.32f, 0.865f, 0.070f, 0.80f }, { 0.55f, 0.935f, 0.030f, 0.91f }, { 0.80f, 0.985f, 0.006f, 0.98f }, { 1, 1, 0, 1 } };
        static readonly float[,] BarrelShape = { { 0, 0.880f, 0.120f, 0.76f }, { 0.02f, 0.925f, 0.075f, 0.85f }, { 0.07f, 0.965f, 0.035f, 0.93f }, { 0.18f, 0.990f, 0.010f, 0.98f }, { 0.40f, 1, 0, 1 }, { 1, 1, 0, 1 } };

        /// The line the glass stands on, as an angle round the body, and how high it is here.
        float SillA => AngleAt(S.Mid + S.WinTop);
        Vector3 Sill(float d, int s) => Skin(d, s * SillA);
        /// Inside the hole the pilot climbs in by.
        bool Open(float mid, float a0, float a1) => S.Bubble && mid > S.GlassD0 && mid < S.GlassD1 && Mathf.Abs((a0 + a1) / 2) < SillA;
        const float Arch = 0.30f;
        /// A spot on the glass: t from front to back, a from -90 on the left sill over the top to 90.
        Vector3 Glassy(float t, float a, float lift = 0)
        {
            float d = Mathf.Lerp(S.GlassD0, S.GlassD1, t), r = a * Mathf.Deg2Rad; var p = Sill(d, 1); float up = t < Arch ? Mathf.Pow(t / Arch, 0.72f) : 1 - Mathf.Pow((t - Arch) / (1 - Arch), 2.1f), h = TopAt(d) - p.y + S.GlassHigh * up;
            return V((p.x + lift) * Mathf.Sin(r) * (1 + 0.05f * up * Mathf.Cos(r)), p.y + (h + lift) * Mathf.Cos(r), S.Z(d));
        }

        static Material clear;
        /// The glass on its frame, and what you see through it: the tub, the seat with its straps, the stick, and whoever is flying.
        void Canopy(Kit k)
        {
            if (clear == null) clear = Town.SeeThrough(new Color(0.62f, 0.78f, 0.88f, 0.20f)); float A = SillA, d0 = S.GlassD0, d1 = S.GlassD1; int N = coarse ? 8 : 18, M = coarse ? 8 : 16; var g = new Vector3[N + 1, M + 1];
            for (int i = 0; i <= N; i++) for (int j = 0; j <= M; j++) g[i, j] = Glassy(i / (float)N, -90 + 180f * j / M); var one = new Kit(); one.Sheet(g, (i, j) => clear); one.Build(Root, "Glass", false);
            void Hoop(float t, float r) { int n = coarse ? 6 : 12; for (int j = 0; j < n; j++) k.Tube(stripe, Glassy(t, -90 + 180f * j / n), Glassy(t, -90 + 180f * (j + 1) / n), r, coarse ? 4 : 6, false); } Hoop(Arch, 0.014f);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) k.Tube(stripe, Glassy(i / 6f, s * 90), Glassy((i + 1) / 6f, s * 90), 0.012f, coarse ? 4 : 6, false);
            // The tub, seen from above: dark walls, a floor, and the ends closed.
            float e = S.EyeD, sill = Sill(e, 1).y, half = Sill(e, 1).x; Material tub = Shapes.Mat(Shapes.Hex("#4E5A4C"), 0.15f), leather = Shapes.Mat(Shapes.Hex("#5A3B26"), 0.3f), strap = Shapes.Mat(Shapes.Hex("#C9BFA0"), 0.1f), black = Shapes.Mat(Shapes.Hex("#17191C"), 0.25f); if (S.Id is "pitts" or "extra") tub = Shapes.Mat(Shapes.Hex("#5A5F66"), 0.2f);
            foreach (int s in new[] { -1, 1 }) Patch(k, tub, new Vector2(d0, s * A), new Vector2(d0, s * 128), new Vector2(d1, s * 128), new Vector2(d1, s * A), -0.015f, 4, coarse ? 3 : 8, true);
            float floor = Skin(e, 128).y + 0.02f, wide = Skin(e, 128).x * 2; k.Box(tub, V(0, floor, S.Z((d0 + d1) / 2)), V(wide + 0.1f, 0.02f, d1 - d0), 0, 0.5f); foreach (float d in new[] { d0 + 0.02f, d1 - 0.02f }) { float x = Sill(d, 1).x * 0.94f, y = Sill(d, 1).y; Both(k, tub, V(-x, floor, S.Z(d)), V(-x, y + 0.02f, S.Z(d)), V(x, y + 0.02f, S.Z(d)), V(x, floor, S.Z(d))); for (int i = 0; i < 6; i++) { Vector3 a = Skin(d, -A + A * i / 3f), b = Skin(d, -A + A * (i + 1) / 3f); a.y -= 0.01f; b.y -= 0.01f; Both(k, tub, V(a.x * 0.98f, y - 0.05f, S.Z(d)), V(a.x * 0.98f, a.y, S.Z(d)), V(b.x * 0.98f, b.y, S.Z(d)), V(b.x * 0.98f, y - 0.05f, S.Z(d))); } }
            // Behind the pilot the body's top carries on under the glass; in front, a dark shelf over the dials.
            float back = e + 0.34f; if (back < d1 - 0.1f) { int n = 4; for (int i = 0; i < n; i++) { float a = Mathf.Lerp(back, d1, i / (float)n), b = Mathf.Lerp(back, d1, (i + 1f) / n); Both(k, black, Sill(a, -1), Sill(a, 1), Sill(b, 1), Sill(b, -1)); } }
            if (!S.Radial) { float a = d0 + 0.01f, b = e - 0.52f; var sh = new Vector3[3, 7]; for (int i = 0; i < 3; i++) { float d = Mathf.Lerp(a, b, i / 2f); for (int j = 0; j < 7; j++) { float u = j / 3f - 1; sh[i, j] = V(Sill(d, 1).x * 0.98f * u, Sill(d, 1).y + (TopAt(d0) - Sill(d0, 1).y) * (1 - u * u) * 0.9f, S.Z(d)); } } k.Sheet(sh, (i, j) => black); k.Sheet(Flip(sh), (i, j) => black); }
            float seat = sill - 0.60f; k.Box(leather, V(0, seat, S.Z(e + 0.02f)), V(Mathf.Min(0.44f, wide + 0.1f), 0.09f, 0.42f), 0, 0.5f, true, true); k.Box(leather, V(0, seat + 0.36f, S.Z(e + 0.26f)), V(0.42f, 0.72f, 0.07f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); k.Box(black, V(0, sill + 0.17f, S.Z(e + 0.33f)), V(0.22f, 0.18f, 0.07f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true);
            foreach (int s in new[] { -1, 1 }) k.Box(strap, V(s * 0.11f, seat + 0.42f, S.Z(e + 0.215f)), V(0.045f, 0.62f, 0.012f), Quaternion.Euler(-9, 0, s * -4), Vector2.one, true, true);
            if (S.Id == "p51" || S.Id == "geebee") k.Tube(black, V(0, sill + 0.02f, S.Z(back + 0.12f)), V(0, sill + 0.30f, S.Z(back + 0.10f)), 0.025f, 6);
            if (!Flown) return; var suit = Shapes.Mat(Shapes.Hex(paint.Tail), 0.2f); var lid = Shapes.Mat(Shapes.Hex("#F4F5F7"), 0.8f); k.Cyl(suit, V(0, seat + 0.05f, S.Z(e + 0.06f)), 0.19f, 0.52f, 8, true, 0.5f, 0.15f); if (S.Radial) sill += 0.14f; k.Dome(lid, V(0, sill + 0.10f, S.Z(e)), 0.135f, 0.19f, 10, 5); k.Cyl(lid, V(0, sill, S.Z(e)), 0.11f, 0.11f, 10, false, 0.5f, 0.135f); k.Box(black, V(0, sill + 0.12f, S.Z(e) + 0.10f), V(0.17f, 0.07f, 0.09f), 0, 0.5f, true, true);
        }

        /// The front of one of these: a pointed nose with its pipes, or a barrel with nine cylinders in it.
        void SportNose(Kit k)
        {
            Section(0.02f, out float top, out float low, out float half); float mid = (top + low) / 2, r = (top - low) / 2; var pipe = Shapes.Mat(Shapes.Hex("#6B5A4C"), 0.5f);
            if (S.Radial)
            {
                // Look in past the propeller: the engine, close behind it.
                k.Tube(dark, V(0, mid, S.Z(0.30f)), V(0, mid, S.Z(0.31f)), r * 0.93f, coarse ? 14 : 28); k.Tube(metal, V(0, mid, S.Z(0.28f)), V(0, mid, S.Z(0.06f)), r * 0.30f, 14); for (int i = 0; i < 9; i++) { var q = Quaternion.Euler(0, 0, i * 40); k.Tube(dark, V(0, mid, S.Z(0.17f)) + q * V(0, r * 0.28f, 0), V(0, mid, S.Z(0.17f)) + q * V(0, r * 0.80f, 0), r * 0.125f, coarse ? 6 : 10); if (!coarse) for (int f = 0; f < 5; f++) k.Tube(metal, V(0, mid, S.Z(0.17f)) + q * V(0, r * (0.36f + f * 0.09f), 0), V(0, mid, S.Z(0.17f)) + q * V(0, r * (0.385f + f * 0.09f), 0), r * 0.142f, 10); }
                Prop("Fan L", V(0, mid, S.Z(0) + 0.05f), 0.17f);
            }
            else if (S.Scoop)
            {
                // Six pipes down each side, a mouth under the chin, and the radiator under the belly.
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float d = S.NoseLen * (0.20f + i * 0.072f); var p = Skin(d, s * 66); k.Tube(pipe, p - V(s * 0.03f, 0, 0), p + V(s * 0.07f, 0.0f, -0.13f), 0.036f, coarse ? 5 : 8, true, 0.030f); }
                Section(0.14f, out _, out float l1, out _); k.Tube(dark, V(0, l1 + 0.10f, S.Z(0.045f)), V(0, l1 + 0.10f, S.Z(0.05f)), 0.10f, 12); Lathe(k, i => skin, V(0, l1 + 0.10f, S.Z(0.05f)), new (float, float)[] { (0.0f, 0.095f), (0.01f, 0.115f), (-0.12f, 0.135f), (-0.55f, 0.14f), (-1.1f, 0.05f) }, coarse ? 8 : 16);
                int R = coarse ? 8 : 16, C = coarse ? 8 : 14; float a = 4.35f, b = 7.6f; var g = new Vector3[R + 1, C + 1]; for (int i = 0; i <= R; i++) { float u = i / (float)R, d = Mathf.Lerp(a, b, u); Section(d, out _, out float lo, out float h2); float deep = 0.36f * (u < 0.30f ? Mathf.Lerp(0.80f, 1, Mathf.SmoothStep(0, 1, u / 0.30f)) : 1 - Mathf.SmoothStep(0, 1, (u - 0.30f) / 0.70f)), w = Mathf.Lerp(0.30f, 0.20f, u); for (int j = 0; j <= C; j++) { float t = Mathf.Lerp(90, 270, j / (float)C) * Mathf.Deg2Rad; float Sq(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.62f); g[i, j] = V(Sq(Mathf.Sin(t)) * w, lo + 0.10f + Sq(Mathf.Cos(t)) * (deep + 0.10f), S.Z(d)); } } k.Sheet(g, (i, j) => skin); k.Sheet(Flip(g), (i, j) => dark);
                Section(a + 0.12f, out _, out float mouth, out _); Both(k, dark, V(-0.27f, mouth + 0.05f, S.Z(a + 0.12f)), V(0.27f, mouth + 0.05f, S.Z(a + 0.12f)), V(0.24f, mouth - 0.24f, S.Z(a + 0.12f)), V(-0.24f, mouth - 0.24f, S.Z(a + 0.12f)));
                Prop("Fan L", V(0, mid, S.Z(0) + 0.02f), r * 0.96f);
            }
            else
            {
                // Two round eyes either side of the spinner, and a fat pipe each side underneath.
                foreach (int s in new[] { -1, 1 }) { var c = V(s * half * 1.02f, mid + r * 0.10f, S.Z(0.01f)); Lathe(k, i => i < 1 ? dark : i < 3 ? metal : skin, c, new (float, float)[] { (-0.05f, 0.004f), (-0.05f, r * 0.42f), (0.012f, r * 0.46f), (0, r * 0.53f), (-0.14f, r * 0.60f), (-0.45f, r * 0.40f) }, coarse ? 8 : 16); Section(S.NoseLen * 0.35f, out _, out float l2, out float h2); k.Tube(pipe, V(s * h2 * 0.36f, l2 + 0.04f, S.Z(S.NoseLen * 0.24f)), V(s * h2 * 0.36f, l2 - 0.07f, S.Z(S.NoseLen * 0.40f)), 0.045f, 8); }
                Prop("Fan L", V(0, mid, S.Z(0) + 0.02f), r * 0.80f);
            }
        }

        /// The second pair of wings, the struts between them, and the wires that hold it all square.
        void Biplane(Kit k)
        {
            var steel = Shapes.Mat(Shapes.Hex("#8A9097"), 0.7f); float y = S.Under.x, span = S.Under.z; Foil Lo(float x) => new Foil { Le = V(x, y + x * 0.035f, S.Z(S.Under.y + x * 0.02f)), Up = Vector3.up, C = S.Root * 0.97f * (x > span * 0.94f ? 0.90f : 1), T = 0.12f };
            { var c = WingAt(S.Half * 0.82f); Wing(k, new[] { Left(c), WingAt(0.001f), c }, i => wing, under, chrome, null); }
            foreach (int s in new[] { -1, 1 })
            {
                Foil Of(Foil f) => s < 0 ? Left(f) : f; Wing(k, new[] { Of(Lo(S.Half * 0.4f)), Of(Lo(S.Half)), Of(Lo(span * 0.6f)), Of(Lo(span * 0.95f)), Of(Lo(span)) }, i => i >= 2 ? tailM : wing, under, chrome, null);
                // One strut shaped like an I, out where the wings are longest, and four short ones over the nose.
                Foil u = Of(WingAt(span * 0.74f)), w = Of(Lo(span * 0.74f)); foreach (float c in new[] { 0.22f, 0.62f }) k.Tube(stripe, On(w, c, 1), On(u, c, -1), 0.026f, 6, false); k.Tube(stripe, Vector3.Lerp(On(w, 0.22f, 1), On(u, 0.22f, -1), 0.5f), Vector3.Lerp(On(w, 0.62f, 1), On(u, 0.62f, -1), 0.5f), 0.02f, 6, false);
                foreach (var (d, c) in new[] { (1.62f, 0.20f), (2.30f, 0.66f) }) k.Tube(stripe, Skin(d, s * 34), On(Of(WingAt(S.Half * 0.78f)), c, -1), 0.020f, 6, false);
                if (coarse) continue; var foot = V(s * S.Half * 0.9f, y + 0.10f, S.Z(S.Under.y + 0.3f)); var high = Skin(1.9f, s * 40); foreach (float c in new[] { 0.24f, 0.32f }) { k.Tube(steel, foot, On(u, c, -1), 0.006f, 4, false); k.Tube(steel, high, On(w, c, 1), 0.006f, 4, false); }
                k.Tube(steel, V(0.02f * s, S.FinTop - 0.3f, S.Z(S.FinD + 0.55f)), V(s * S.TailSpan * 0.72f, S.TailY + 0.02f, S.Z(S.TailD + 0.5f)), 0.006f, 4, false); k.Tube(steel, V(0.05f * s, S.TailY - 0.34f, S.Z(S.TailD + 0.35f)), V(s * S.TailSpan * 0.72f, S.TailY - 0.02f, S.Z(S.TailD + 0.5f)), 0.006f, 4, false);
            }
        }

        /// The Gee Bee's wings hang on wires from the top of the body to the wing and on to the wheels.
        void Rigging(Kit k)
        {
            var steel = Shapes.Mat(Shapes.Hex("#8A9097"), 0.7f); foreach (int s in new[] { -1, 1 }) foreach (float c in new[] { 0.20f, 0.58f }) { var o = WingAt(S.Span * 0.62f); if (s < 0) o = Left(o); k.Tube(steel, Skin(2.0f + c, s * 24), On(o, c, 1), 0.008f, 4, false); k.Tube(steel, V(s * S.GearX, S.WheelR * 1.5f, 0.06f - c * 0.3f), On(o, c, -1), 0.008f, 4, false); }
        }

        /// What's in front of the one seat: a black panel of round dials, the horizon in the middle, a stick between your knees and a lever by your left hand.
        (Transform cabin, Renderer map) BubbleDeck(Transform on, Material sky)
        {
            var cab = new GameObject("Cockpit").transform; cab.SetParent(on, false); var k = new Kit(); Material M(string hex, float smooth) => Shapes.Mat(Shapes.Hex(hex), smooth); Material G(string hex) => Shapes.Glow(Shapes.Hex(hex)); Material black = M("#17191C", 0.25f), face = M("#0B0C0E", 0.5f), rimm = M("#3A3E44", 0.5f), pale = M("#D8D2BE", 0.35f), knob = M("#24272B", 0.4f), redM = M("#B3261E", 0.5f), white1 = G("#E9E4D2"), amber = G("#FFB02E"), green = G("#3DE08A"), redG = G("#FF4A3D");
            var e = Eye; float sill = Sill(S.EyeD, 1).y, half = Sill(S.EyeD, 1).x * 0.92f, pz = e.z + Mathf.Min(0.56f, S.EyeD - S.GlassD0 - 0.08f), py = sill - 0.17f; var tilt = Quaternion.Euler(10, 0, 0); Vector3 At(float x, float y, float off) => V(0, py, pz) + tilt * V(x, y, -off);
            k.Box(black, V(0, py, pz), V(half * 2, 0.40f, 0.03f), tilt, Vector2.one, true, true);
            void Dial(float x, float y, float r, float value, Material hand, int ticks)
            {
                k.Tube(rimm, At(x, y, 0.010f), At(x, y, 0.026f), r, 24, true); k.Tube(face, At(x, y, 0.026f), At(x, y, 0.028f), r * 0.90f, 24, true); for (int i = 0; i < ticks; i++) { float a = (-135 + 270f * i / (ticks - 1)) * Mathf.Deg2Rad; k.Box(white1, At(x + Mathf.Sin(a) * r * 0.74f, y + Mathf.Cos(a) * r * 0.74f, 0.030f), V(r * 0.05f, r * (i % 3 == 0 ? 0.24f : 0.13f), 0.002f), tilt * Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), Vector2.one, true, true); }
                if (hand != null) { float a = (-135 + 270 * value) * Mathf.Deg2Rad; k.Box(hand, At(x + Mathf.Sin(a) * r * 0.34f, y + Mathf.Cos(a) * r * 0.34f, 0.033f), V(r * 0.07f, r * 0.78f, 0.002f), tilt * Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), Vector2.one, true, true); k.Tube(knob, At(x, y, 0.030f), At(x, y, 0.036f), r * 0.12f, 10, true); }
            }
            float big = Mathf.Min(0.078f, half * 0.21f), step = big * 2.12f; Dial(-step, 0.055f, big, 0, null, 13); Dial(0, 0.055f, big * 1.02f, 0, null, 2); Dial(step, 0.055f, big, 0, null, 13); float small = big * 0.72f; for (int i = 0; i < 4; i++) if (i != 2) Dial(-step * 1.12f + i * step * 0.75f, -0.095f, small, new[] { 0.42f, 0.66f, 0, 0.55f }[i], i == 1 ? redM : pale, 10);
            // The compass on top, three lamps, a row of switches with their red guards.
            k.Box(knob, V(0, sill + 0.075f, pz + 0.02f), V(0.075f, 0.06f, 0.07f), 0, 0.5f, true, true); k.Box(white1, V(0, sill + 0.078f, pz - 0.0165f), V(0.05f, 0.022f, 0.002f), 0, 0.5f, true, true); for (int i = 0; i < 3; i++) k.Tube(i == 0 ? green : i == 1 ? amber : redG, At(-0.05f + i * 0.05f, 0.155f, 0.012f), At(-0.05f + i * 0.05f, 0.155f, 0.022f), 0.009f, 10, true); for (int i = 0; i < 6; i++) { float x = -half * 0.7f + i * half * 0.28f; k.Tube(pale, At(x, -0.178f, 0.012f), At(x, -0.166f, 0.040f), 0.005f, 6); if (i % 3 == 0) k.Box(redM, At(x, -0.164f, 0.028f), V(0.020f, 0.012f, 0.03f), tilt, Vector2.one, true, true); }
            // Boxes along both sides, rudder pedals down in the dark, and a photograph tucked into the edge of the panel.
            foreach (int s in new[] { -1, 1 }) { k.Box(knob, V(s * (half - 0.03f), sill - 0.30f, e.z + 0.12f), V(0.07f, 0.10f, 0.46f), 0, 0.5f, true, true); for (int i = 0; i < 3; i++) k.Tube(i == 1 ? amber : pale, V(s * (half - 0.03f), sill - 0.25f, e.z + i * 0.10f), V(s * (half - 0.03f), sill - 0.232f, e.z + i * 0.10f), 0.013f, 10); k.Box(rimm, V(s * 0.12f, sill - 0.62f, pz + 0.10f), V(0.09f, 0.13f, 0.02f), Quaternion.Euler(-30, 0, 0), Vector2.one, true, true); }
            k.Box(pale, At(half * 0.80f, 0.15f, 0.020f), V(0.05f, 0.065f, 0.002f), tilt * Quaternion.Euler(0, 0, -7), Vector2.one, true, true); k.Box(M("#5B8DEF", 0.3f), At(half * 0.80f, 0.155f, 0.022f), V(0.042f, 0.045f, 0.002f), tilt * Quaternion.Euler(0, 0, -7), Vector2.one, true, true); k.Build(cab, "Flight deck", false);
            // The stick, the throttle, and a small one for the flaps.
            float floor = Skin(S.EyeD, 128).y + 0.02f; column = new GameObject("Columns").transform; column.SetParent(cab, false); column.localPosition = V(0, floor, e.z + 0.20f); wheelL = wheelR = new GameObject("Stick").transform; wheelL.SetParent(column, false); wheelAt = Vector3.zero; k = new Kit(); float tall = sill - 0.42f - floor; k.Tube(rimm, Vector3.zero, V(0, tall, -0.03f), 0.014f, 8); k.Tube(knob, V(0, tall - 0.02f, -0.03f), V(0, tall + 0.10f, -0.015f), 0.022f, 10, true, 0.018f); k.Tube(redM, V(0, tall + 0.10f, -0.015f), V(0, tall + 0.112f, -0.013f), 0.010f, 8); k.Build(wheelL, "Stick", false);
            levers = new GameObject("Levers").transform; levers.SetParent(cab, false); levers.localPosition = V(-half + 0.06f, sill - 0.33f, e.z + 0.20f); k = new Kit(); k.Tube(rimm, Vector3.zero, V(0, 0.17f, 0), 0.008f, 6); k.Tube(knob, V(-0.012f, 0.18f, 0), V(0.05f, 0.18f, 0), 0.020f, 10); k.Build(levers, "Thrust", false); flapLever = new GameObject("Flap lever").transform; flapLever.SetParent(cab, false); flapLever.localPosition = V(half - 0.06f, sill - 0.33f, e.z + 0.16f); k = new Kit(); k.Tube(rimm, Vector3.zero, V(0, 0.12f, 0), 0.006f, 6); k.Tube(redM, V(0, 0.12f, 0), V(0, 0.15f, 0), 0.013f, 8); k.Build(flapLever, "Lever", false);
            // The horizon, with a round frame over its corners.
            float hh = big * 0.80f; horizon = new Mesh { name = "Horizon" }; horizon.MarkDynamic(); { var x = V(hh, 0, 0); var y = tilt * Vector3.up * hh; horizon.vertices = new[] { -x - y, -x + y, x + y, x - y }; horizon.triangles = new[] { 0, 1, 2, 0, 2, 3 }; horizon.uv = level; horizon.RecalculateNormals(); horizon.RecalculateBounds(); }
            attitude = new GameObject("Horizon").transform; attitude.SetParent(cab, false); attitude.localPosition = At(0, 0.055f, 0.031f); attitude.gameObject.AddComponent<MeshFilter>().sharedMesh = horizon; attitude.gameObject.AddComponent<MeshRenderer>().sharedMaterial = sky;
            k = new Kit(); for (int i = 0; i < 24; i++) { float a0 = i * 15 * Mathf.Deg2Rad, a1 = (i + 1) * 15 * Mathf.Deg2Rad, r0 = hh * 0.98f, r1 = hh * 1.46f; Vector3 C(float a, float r) => At(Mathf.Sin(a) * r, 0.055f + Mathf.Cos(a) * r, 0.034f); Both(k, rimm, C(a0, r0), C(a0, r1), C(a1, r1), C(a1, r0)); } k.Box(amber, At(0, 0.055f, 0.037f), V(hh * 0.9f, 0.004f, 0.002f), tilt, Vector2.one, true, true); k.Build(cab, "Marks", false);
            UnityEngine.UI.Text Words(float x, float y, float w, string hex) { var t = Jet.Letters(cab, At(x, y, 0.036f), 180, "0", hex, 1, 0.4f); t.localRotation = tilt; t.localScale = Vector3.one * (w / 100); return t.GetComponentInChildren<UnityEngine.UI.Text>(); }
            speedText = Words(-step, 0.050f, big * 0.95f, "#FFFFFF"); heightText = Words(step, 0.050f, big * 1.05f, "#FFFFFF"); powerText = Words(-step * 1.12f, -0.105f, small * 0.8f, "#FFD27A");
            k = new Kit(); var look = new Material(Shapes.Glow(Color.white)) { name = "Jet screen" }; { Vector3 c = At(-step * 1.12f + step * 1.5f, -0.095f, 0.031f), wx = V(small * 0.92f, 0, 0), wy = tilt * Vector3.up * small * 0.92f; k.Quad(look, c - wx - wy, c - wx + wy, c + wx + wy, c + wx - wy, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)); } return (cab, k.Build(cab, "Map", false).GetComponentInChildren<Renderer>());
        }
    }
}
