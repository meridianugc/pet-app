using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// An airliner's numbers, in meters: how long and wide the body is, where the wing, the engines and the tail sit.
    /// Airframe builds any of them the same way, so a new type is a new set of numbers.
    /// Distances called D run back from the tip of the nose; heights are from the ground with the plane on its wheels.
    public partial class AirSpec
    {
        public string Name = "737-800", Id = "737";
        // The body.
        public float Length = 39.47f, Half = 1.88f, Belly = 1.30f, Tall = 4.01f, NoseD = 19.6f, NoseLen = 6, TailLen = 14;
        /// The windows: from where to where, how far apart, how high up the side they begin and end (from the body's middle), and how much of its cell each one fills.
        public float WindowsFrom = 6.7f, WindowsTo = 31, Pitch = 0.508f, WinTop = 0.66f, WinLow = 0.22f, WinWide = 0.29f, WinTall = 0.45f; public bool RoundWindows;
        public float[] Doors = { 5.35f, 31.9f }, Exits = { 16.35f, 17.35f }, Holds = { 9.6f, 26.2f }; public bool LeftDoorOnly;
        /// Doors like a car's, with the window in them; and a wide cargo door on the left.
        public float[] SideDoors = { }; public float BigDoor;
        /// The nose: where the glass begins and ends as parts of it (a jet with a long thin nose has it further back), a cowling with a
        /// propeller on it instead, or an upper deck (how much taller the body is there, and where that ends).
        public float GlassFrom = 0.318f, GlassTo = 0.622f, Upper, UpperTo; public bool Cowl;
        /// The tail narrows from above as well, the way small planes do.
        public bool SlimTail;
        // The wing: where its front edge leaves the body, how far it sweeps back, how wide it is along the way.
        public float WingD = 15.2f, WingY = 1.98f, Sweep = 27.5f, Rise = 5.6f, Span = 17.1f, Root = 7.1f, KinkX = 5.8f, Kink = 4.85f, Tip = 1.62f, Winglet = 2.4f, WingThick = 1; public bool HighWing, Strut;
        // Engines: how many, and where. Under the wing, on the sides of the tail, or with propellers. EngineD is only for those on the tail.
        public enum Drive { Wing, Tail, Props, Nose, Push }
        public Drive Power = Drive.Wing; public float EngineX = 4.83f, EngineY = 1.6f, EngineR = 1.04f, EngineLong = 4.3f, EngineAhead = 3.7f, EngineD, Engine2X, Engine2Y, PropR = 1; public int Blades = 3; public bool Piston, Chevrons;
        // Fin and tailplane. HighTail: it sits on top of the fin.
        public float FinD = 31.6f, FinRoot = 6.0f, FinTip = 2.1f, FinTop = 12.5f, FinSweep = 35.5f, TailD = 33.9f, TailRoot = 4.0f, TailTip = 1.25f, TailSpan = 7.17f, TailY = 4.62f, TailBack = 0.60f, TailRise = 0.115f; public bool HighTail;
        // Wheels: the main legs (x, z), how many wheels each has, and whether they fold away.
        public float GearX = 2.86f, WheelR = 0.56f, NoseGear = 15.6f, NoseR = 0.34f, HingeY; public Vector2[] MoreLegs = { }; public int LegWheels = 2; public bool FixedLegs, Spats;
        // The airline's name on its side.
        public float TitleD = 10.4f, TitleWide = 8, TitleTall = 0.95f, TitleAt = 47;

        public static readonly AirSpec Medium = new AirSpec();
        public float Z(float d) => NoseD - d;
        public float Mid => Belly + Tall / 2;
        /// How big it is beside a 737, for what grows with the body and for what grows with the length.
        /// The floor you walk on, from the ground: about a meter under the middle of the windows (less where nobody can stand up).
        public float Floor => Mid + (WinTop + WinLow) / 2 - (U < 0.55f ? U < 0.36f ? 0.72f : 0.90f : 0.99f);
        /// The door you go in by, from the nose, always on the left.
        public float Entry => Doors.Length > 0 ? Doors[0] : SideDoors[0];
        /// Too small to walk about in: you climb straight into the front seat.
        public bool SitOnly => U < 0.36f || Bubble;
        public float U => Tall / 4.01f; public float L => Length / 39.47f;
        public bool Props => Power == Drive.Props || Power == Drive.Nose || Power == Drive.Push;
    }

    /// A real-size airliner made in code. Its skin is one smooth surface with the windows cut into it, the wings have the
    /// section of a real wing, and what moves on a real one moves here: flaps, ailerons, spoilers, elevators, rudder, fans,
    /// wheels and the legs they fold up on. The origin is on the ground between the main wheels, nose +z.
    public partial class Airframe
    {
        public readonly AirSpec S; public Transform Root { get; private set; }
        /// Everything that moves, turning about its own hinge.
        class Mover { public Transform T; public Vector3 At, Axis; public Quaternion Rest; public float Gain; public string Kind; }
        readonly List<Mover> movers = new List<Mover>(); readonly Jet.Livery paint;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// Set while Parked makes a plane you only see from outside: the same shape from far fewer pieces, nothing on it moves,
        /// and all of it goes into one kit (host), so a ramp full of them costs little.
        static bool coarse; static Kit host;
        /// Built with the front left door standing open, for a jet bridge or a real way in.
        public static bool DoorOpen; readonly bool ajar = DoorOpen && !coarse;
        /// Set to -1 or 1 while making a plane whose engine on that side is opened up; whoever opens it draws what is under the cowls.
        public static int Bare;
        static Kit NewKit() => new Kit { Chart = coarse };

        // ---------- The body's shape ----------

        // How the nose and the tail narrow: how far along, then the top, the bottom and the half width as parts of the full body.
        static readonly float[,] NoseShape =
        {
            { 0, 0.352f, 0.331f, 0.02f }, { 0.012f, 0.400f, 0.283f, 0.13f }, { 0.04f, 0.450f, 0.232f, 0.27f }, { 0.083f, 0.499f, 0.184f, 0.40f }, { 0.167f, 0.563f, 0.126f, 0.56f }, { 0.267f, 0.630f, 0.080f, 0.695f }, { 0.33f, 0.688f, 0.060f, 0.76f },
            { 0.40f, 0.782f, 0.046f, 0.82f }, { 0.48f, 0.882f, 0.033f, 0.876f }, { 0.6f, 0.943f, 0.019f, 0.93f }, { 0.767f, 0.981f, 0.007f, 0.979f }, { 1, 1, 0, 1 },
        };
        static readonly float[,] TailShape =
        {
            { 0, 1, 0, 1 }, { 0.143f, 1, 0.028f, 0.99f }, { 0.32f, 0.996f, 0.135f, 0.915f }, { 0.5f, 0.977f, 0.295f, 0.775f }, { 0.68f, 0.948f, 0.470f, 0.575f }, { 0.82f, 0.915f, 0.615f, 0.385f }, { 0.93f, 0.880f, 0.712f, 0.235f }, { 0.985f, 0.850f, 0.752f, 0.13f }, { 1, 0.825f, 0.777f, 0.06f },
        };

        static float Along(float[,] t, float u, int c)
        {
            int n = t.GetLength(0); u = Mathf.Clamp(u, t[0, 0], t[n - 1, 0]); int i = 0; while (i < n - 2 && u > t[i + 1, 0]) i++;
            float Slope(int k) => k <= 0 ? (t[1, c] - t[0, c]) / (t[1, 0] - t[0, 0]) : k >= n - 1 ? (t[n - 1, c] - t[n - 2, c]) / (t[n - 1, 0] - t[n - 2, 0]) : ((t[k, c] - t[k - 1, c]) / (t[k, 0] - t[k - 1, 0]) + (t[k + 1, c] - t[k, c]) / (t[k + 1, 0] - t[k, 0])) / 2;
            float h = t[i + 1, 0] - t[i, 0], x = (u - t[i, 0]) / h, x2 = x * x, x3 = x2 * x;
            return (2 * x3 - 3 * x2 + 1) * t[i, c] + (x3 - 2 * x2 + x) * h * Slope(i) + (-2 * x3 + 3 * x2) * t[i + 1, c] + (x3 - x2) * h * Slope(i + 1);
        }

        void Section(float d, out float top, out float low, out float half)
        {
            float tail = S.Length - S.TailLen; var t = d < S.NoseLen ? NoseShape : TailShape; float u = d < S.NoseLen ? d / S.NoseLen : Mathf.Max(0, (d - tail) / S.TailLen);
            if (t == NoseShape) { if (S.Bubble) t = S.Radial ? BarrelShape : SportShape; else if (S.Cowl) t = CowlShape; else if (S.Delta) t = NeedleShape; if (!S.Cowl) u = u < S.GlassFrom ? u / S.GlassFrom * 0.318f : u < S.GlassTo ? Mathf.Lerp(0.318f, 0.622f, (u - S.GlassFrom) / (S.GlassTo - S.GlassFrom)) : Mathf.Lerp(0.622f, 1, (u - S.GlassTo) / (1 - S.GlassTo)); } else if (S.SlimTail) t = SlimShape;
            float a = Along(t, u, 1); if (S.Upper > 0) a += S.Upper * (d < S.NoseLen ? Mathf.SmoothStep(0, 1, u / 0.62f) : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(S.UpperTo * 0.72f, S.UpperTo * 1.12f, d)));
            top = S.Belly + S.Tall * a; low = S.Belly + S.Tall * Along(t, u, 2); half = S.Half * Along(t, u, 3);
        }
        // A cowling with an engine in it, the glass behind it, a round cabin; and a tail that ends thin and halfway up.
        static readonly float[,] CowlShape =
        {
            { 0, 0.545f, 0.235f, 0.30f }, { 0.02f, 0.60f, 0.175f, 0.46f }, { 0.06f, 0.635f, 0.125f, 0.58f }, { 0.16f, 0.665f, 0.075f, 0.68f }, { 0.32f, 0.695f, 0.04f, 0.77f }, { 0.48f, 0.725f, 0.02f, 0.85f }, { 0.56f, 0.755f, 0.012f, 0.89f }, { 0.68f, 0.865f, 0.006f, 0.93f }, { 0.80f, 0.955f, 0.002f, 0.97f }, { 0.9f, 0.99f, 0, 0.99f }, { 1, 1, 0, 1 },
        };
        static readonly float[,] SlimShape =
        {
            { 0, 1, 0, 1 }, { 0.12f, 0.985f, 0.02f, 0.97f }, { 0.28f, 0.90f, 0.085f, 0.84f }, { 0.45f, 0.80f, 0.185f, 0.65f }, { 0.65f, 0.72f, 0.31f, 0.43f }, { 0.85f, 0.665f, 0.425f, 0.25f }, { 0.96f, 0.64f, 0.485f, 0.13f }, { 1, 0.61f, 0.52f, 0.05f },
        };

        /// Concorde's: a long point first, and the pilots' glass far back up the slope.
        static readonly float[,] NeedleShape =
        {
            { 0, 0.365f, 0.335f, 0.015f }, { 0.012f, 0.385f, 0.315f, 0.045f }, { 0.05f, 0.425f, 0.275f, 0.12f }, { 0.12f, 0.480f, 0.225f, 0.23f }, { 0.20f, 0.530f, 0.185f, 0.335f }, { 0.267f, 0.570f, 0.158f, 0.41f }, { 0.318f, 0.605f, 0.138f, 0.47f },
            { 0.40f, 0.705f, 0.110f, 0.57f }, { 0.48f, 0.805f, 0.085f, 0.66f }, { 0.6f, 0.895f, 0.054f, 0.79f }, { 0.767f, 0.962f, 0.022f, 0.92f }, { 1, 1, 0, 1 },
        };

        /// A point on the skin: d back from the nose, a degrees round from the top (right side positive).
        public Vector3 Skin(float d, float a)
        {
            Section(d, out float top, out float low, out float half); float mid = (top + low) / 2, r = a * Mathf.Deg2Rad, c = Mathf.Cos(r), x = half * Mathf.Sin(r); if (S.Upper > 0 && c > 0) x *= 1 - 0.30f * c * c * Mathf.Clamp01(((top - low) / S.Tall - 0.98f) / S.Upper); return V(x, mid + (top - low) / 2 * c, S.Z(d));
        }

        public Vector3 Out(float d, float a)
        {
            float e = 0.02f, d0 = Mathf.Max(d - e, 0.0005f), d1 = Mathf.Min(d + e, S.Length); var n = Vector3.Cross(Skin(d, a + 1) - Skin(d, a - 1), Skin(d1, a) - Skin(d0, a)); return (n * 1000).normalized;
        }

        /// The angle where the side of the full body is this high.
        float AngleAt(float y) => Mathf.Acos(Mathf.Clamp((y - S.Mid) / (S.Tall / 2), -1, 1)) * Mathf.Rad2Deg;
        /// The top of the body here.
        float TopAt(float d) { Section(d, out float top, out _, out _); return top; }

        // ---------- Putting pieces on it ----------

        /// The cockpit is built round the pilot's eye and squeezed to the body it sits in, so what comes from the skin is measured that way too.
        Vector3 roomAt, roomBy = Vector3.one; Vector3 Local(Vector3 p) => V((p.x - roomAt.x) / roomBy.x, (p.y - roomAt.y) / roomBy.y, (p.z - roomAt.z) / roomBy.z);

        /// A piece of skin between four spots on it (d, a), lifted a little. inner: seen from inside.
        void Patch(Kit k, Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 e, float lift, int nu = 4, int nv = 4, bool inner = false)
        {
            // a, b go round; e, c the same, further back.
            var g = new Vector3[nv + 1, nu + 1];
            for (int i = 0; i <= nv; i++) for (int j = 0; j <= nu; j++)
            {
                float u = j / (float)nu, v = i / (float)nv; var p = Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(e, c, u), v); g[i, inner ? nu - j : j] = Local(Skin(p.x, p.y) + Out(p.x, p.y) * lift);
            }
            if (Vector3.Dot(Vector3.Cross(g[0, 1] - g[0, 0], g[1, 0] - g[0, 0]), Out(a.x, a.y)) * (inner ? -1 : 1) < 0) { int w = nu + 1; for (int i = 0; i <= nv; i++) for (int j = 0; j < w / 2; j++) (g[i, j], g[i, w - 1 - j]) = (g[i, w - 1 - j], g[i, j]); }
            k.Sheet(g, (i, j) => m);
        }

        /// A thin line on the skin through these spots: the edge of a door, a seam.
        void Line(Kit k, Material m, float wide, bool closed, params Vector2[] p)
        {
            int n = closed ? p.Length : p.Length - 1;
            for (int q = 0; q < n; q++)
            {
                var a = p[q]; var b = p[(q + 1) % p.Length]; int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(a.y - b.y) / (coarse ? 24 : 9)));
                for (int i = 0; i < steps; i++)
                {
                    var s = Vector2.Lerp(a, b, i / (float)steps); var e = Vector2.Lerp(a, b, (i + 1f) / steps); Vector3 ps = Skin(s.x, s.y), pe = Skin(e.x, e.y), ns = Out(s.x, s.y), ne = Out(e.x, e.y); var side = Vector3.Cross((pe - ps).normalized, ns) * wide / 2;
                    ps += ns * 0.006f; pe += ne * 0.006f; Vector2 o = Vector2.zero; k.Quad(m, ps - side, pe - side, pe + side, ps + side, o, o, o, o); k.Quad(m, ps + side, pe + side, pe - side, ps - side, o, o, o, o);
                }
            }
        }

        static Vector2[] Rounded(float d0, float d1, float a0, float a1, float rd, float ra) => new[] { new Vector2(d0 + rd, a0), new Vector2(d1 - rd, a0), new Vector2(d1, a0 + ra), new Vector2(d1, a1 - ra), new Vector2(d1 - rd, a1), new Vector2(d0 + rd, a1), new Vector2(d0, a1 - ra), new Vector2(d0, a0 + ra) };

        /// A surface that goes round the z axis at c: (z, radius) pairs from the inside of the front to the back. flat squeezes the underside.
        static void Lathe(Kit k, System.Func<int, Material> m, Vector3 c, (float z, float r)[] p, int sides, System.Func<float, float> flat = null)
        {
            if (coarse) sides = Mathf.Max(8, sides * 9 / 20); var g = new Vector3[p.Length, sides + 1];
            for (int i = 0; i < p.Length; i++) for (int j = 0; j <= sides; j++) { float a = j * Mathf.PI * 2 / sides, y = Mathf.Cos(a); g[i, j] = c + V(Mathf.Sin(a) * p[i].r, (y < 0 && flat != null ? y * flat(p[i].z) : y) * p[i].r, p[i].z); }
            k.Sheet(g, (i, j) => m(i));
        }

        // ---------- Wings ----------

        /// One cut through a wing: where its front edge is, how far back it goes, how thick, which way its top faces.
        struct Foil { public Vector3 Le, Up; public float C, T; }
        static Foil Mix(Foil a, Foil b, float t) => new Foil { Le = Vector3.Lerp(a.Le, b.Le, t), Up = Vector3.Lerp(a.Up, b.Up, t).normalized, C = Mathf.Lerp(a.C, b.C, t), T = Mathf.Lerp(a.T, b.T, t) };
        static float Thick(float c) => 5 * (0.2969f * Mathf.Sqrt(c) - 0.1260f * c - 0.3516f * c * c + 0.2843f * c * c * c - 0.1015f * c * c * c * c);
        /// side 1 is the top, -1 the underside.
        static Vector3 On(Foil f, float c, float side, float camber = 0.018f) => f.Le + V(0, 0, -c * f.C) + f.Up * (f.C * (side * Thick(c) * f.T + camber * 4 * c * (1 - c)));

        static readonly float[] FineBack = { 1, 0.86f, 0.72f, 0.55f, 0.38f, 0.23f, 0.12f, 0.05f, 0.015f, 0 }, CoarseBack = { 1, 0.55f, 0.2f, 0.04f, 0 };
        static float[] Back => coarse ? CoarseBack : FineBack;

        /// A wing through these cuts. rear: from this cut on, the back part (past c 0.72) is left out, because it's a flap of its own.
        static void Wing(Kit k, Foil[] f, System.Func<int, Material> top, Material low, Material edge, System.Func<int, bool> cut, float camber = 0.018f, float hinge = 0.72f)
        {
            var Back = Airframe.Back; if (coarse) cut = null; int n = Back.Length, w = n * 2 - 1, lip = coarse ? 2 : 4; var g = new Vector3[f.Length, w]; float C(int j) { float c = Back[j]; return Mathf.Abs(c - 0.72f) < 0.001f ? hinge : hinge > 0.8f && c > 0.72f && c < 1 ? (1 + hinge) / 2 : c; }
            bool flip = Vector3.Dot(Vector3.Cross(Vector3.forward, f[1].Le - f[0].Le), f[0].Up) < 0;
            for (int i = 0; i < f.Length; i++) for (int j = 0; j < w; j++) { int q = j < n ? j : w - 1 - j; g[i, flip ? w - 1 - j : j] = On(f[i], C(q), j < n ? 1 : -1, camber); }
            k.Sheet(g, (i, j) => { if (flip) j = w - 2 - j; int q = j < n - 1 ? j : w - 2 - j; if (q < 2 && cut != null && cut(i)) return null; return q >= n - lip ? edge : j < n - 1 ? top(i) : low; });
            // The wall behind which the flaps hide.
            if (cut != null) for (int i = 0; i + 1 < f.Length; i++) if (cut(i)) { Vector3 a = On(f[i], hinge, 1, camber), b = On(f[i + 1], hinge, 1, camber), c = On(f[i + 1], hinge, -1, camber), d = On(f[i], hinge, -1, camber); Both(k, low, a, b, c, d); foreach (int e in new[] { i, i + 1 }) { bool open = e == 0 || e == f.Length - 1 ? false : cut(e) != cut(e - 1); if (open) Both(k, low, On(f[e], hinge, 1, camber), On(f[e], 1, 1, camber), On(f[e], 1, -1, camber), On(f[e], hinge, -1, camber)); } }
            // The end.
            var t = f[f.Length - 1]; for (int j = 0; j + 1 < n; j++) Both(k, edge, On(t, C(j), 1, camber), On(t, C(j + 1), 1, camber), On(t, C(j + 1), -1, camber), On(t, C(j), -1, camber));
        }

        static void Both(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var o = Vector2.zero; k.Quad(m, a, b, c, d, o, o, o, o); k.Quad(m, d, c, b, a, o, o, o, o); }

        /// The back part of a wing between two cuts, as a piece of its own that turns about its hinge.
        void Flap(string name, string kind, float gain, Foil a, Foil b, Material top, Material low, float camber = 0.018f, float hinge = 0.72f, float gap = 0.012f)
        {
            if (coarse) return; var k = new Kit(); var ins = Mix(a, b, gap); var outs = Mix(a, b, 1 - gap); a = ins; b = outs; float h = hinge + 0.004f;
            Vector3 H(Foil f) => (On(f, h, 1, camber) + On(f, h, -1, camber)) / 2; Vector3 pa = H(a), pb = H(b), at = (pa + pb) / 2; bool flip = Vector3.Dot(Vector3.Cross(Vector3.forward, b.Le - a.Le), a.Up) < 0;
            float[] c = { 1, (1 + h) / 2, h + 0.02f }; var g = new Vector3[2, 7];
            for (int i = 0; i < 2; i++) { var f = i == 0 ? a : b; for (int j = 0; j < 7; j++) { var p = j < 3 ? On(f, c[j], 1, camber) : j > 3 ? On(f, c[6 - j], -1, camber) : H(f) + V(0, 0, f.C * 0.012f); g[i, flip ? 6 - j : j] = p - at; } }
            k.Sheet(g, (i, j) => { if (flip) j = 5 - j; return j < 3 ? top : low; });
            foreach (var f in new[] { a, b }) for (int j = 0; j < 2; j++) Both(k, low, On(f, c[j], 1, camber) - at, On(f, c[j + 1], 1, camber) - at, On(f, c[j + 1], -1, camber) - at, On(f, c[j], -1, camber) - at);
            Move(name, kind, k, at, (pb - pa).x + (pb - pa).y > 0 ? (pb - pa).normalized : (pa - pb).normalized, gain);
        }

        Mover Move(string name, string kind, Kit k, Vector3 at, Vector3 axis, float gain, bool shadow = true)
        {
            if (coarse) { host.Add(k, at); return new Mover { At = at }; }
            var t = k.Build(Root, name, shadow).transform; t.localPosition = at; var m = new Mover { T = t, At = at, Axis = axis, Rest = Quaternion.identity, Gain = gain, Kind = kind }; movers.Add(m); return m;
        }

        /// Wheels that go up and down with their leg.
        void Ride(Mover leg, string name, string kind, Kit k, Vector3 at)
        {
            if (coarse) { host.Add(k, leg.At + at); return; }
            var m = Move(name, kind, k, at, Vector3.right, 1); m.T.SetParent(leg.T, false); m.T.localPosition = at;
        }

        // ---------- Making one ----------

        Material skin, belly, tailM, stripe, engine, wing, under, metal, chrome, seam, glass, dark, tire, rim, red, white;

        Airframe(AirSpec s, Jet.Livery l) { S = s; paint = l; }

        public static Airframe Make(Transform on, AirSpec spec, Jet.Livery livery)
        {
            var a = new Airframe(spec, livery); a.Root = new GameObject("Model").transform; a.Root.SetParent(on, false); a.Colors();
            var k = new Kit(); a.Body(k); a.Doors(k); a.Windscreen(k); a.Fairing(k); a.Wings(k); a.Tail(k); a.Engines(k); a.Bits(k); a.Scars(k); k.Build(a.Root, "Airframe"); a.Gear(); a.Titles(); return a;
        }

        /// The same plane standing at a gate or taxiing by: about a tenth of the triangles, drawn in a handful of calls.
        /// The same without lamps, in a few steps, for one that goes up while you're around.
        public static System.Collections.IEnumerator ParkedSteps(Transform on, string name, AirSpec spec, Jet.Livery livery)
        {
            var a = new Airframe(spec, livery); a.Root = new GameObject(name).transform; a.Root.SetParent(on, false); a.Root.localRotation = Quaternion.Euler(-spec.Sit, 0, 0); var k = NewKit();
            for (int part = 0; part < 4; part++)
            {
                coarse = true; host = k;
                try { if (part == 0) { a.Colors(); a.Body(k); } else if (part == 1) { a.Doors(k); a.Windscreen(k); a.Fairing(k); } else if (part == 2) { a.Wings(k); a.Tail(k); } else { a.Engines(k); a.Scars(k); a.Gear(); } } finally { coarse = false; host = null; }
                yield return null;
            }
            var steps = k.BuildSteps(a.Root, "Airframe", true, true); while (steps.MoveNext()) yield return null; a.Titles();
        }

        public static Transform Parked(Transform on, string name, Vector3 at, float yaw, AirSpec spec, Jet.Livery livery, bool lamps = false, bool legs = false)
        {
            var a = new Airframe(spec, livery); a.Root = new GameObject(name).transform; a.Root.SetParent(on, false); a.Root.localPosition = at; a.Root.localRotation = Quaternion.Euler(-spec.Sit, yaw, 0);
            coarse = true; host = NewKit(); var k = host;
            try
            {
                a.Colors(); a.Body(k); a.Doors(k); a.Windscreen(k); a.Fairing(k); a.Wings(k); a.Tail(k); a.Engines(k); a.Scars(k); if (legs) { host = NewKit(); a.Gear(); host.Build(a.Root, "Legs", true, true); host = k; } else a.Gear();
                if (lamps) { var red = Shapes.Glow(Shapes.Hex("#FF3B30")); k.Dome(red, a.Skin(spec.Length * 0.37f, 0), 0.16f, 0.2f, 8, 3); k.Box(red, V(0, spec.Belly - 0.06f, 1), V(0.25f, 0.14f, 0.25f), 0, 0.5f, true, true); }
                k.Build(a.Root, "Airframe", true, true);
            }
            finally { coarse = false; host = null; }
            a.Titles(); return a.Root;
        }

        void Colors()
        {
            var livery = paint; Material M(string hex, float smooth) => Shapes.Mat(Shapes.Hex(hex), smooth);
            skin = M(livery.Body, 0.78f); belly = M(livery.Belly, 0.62f); tailM = M(livery.Tail, 0.78f); stripe = M(livery.Stripe, 0.78f); engine = M(livery.Engine, 0.78f); wing = M(S.Id == "c130" || S.Bubble ? livery.Body : "#C3C8CE", S.Bubble ? 0.75f : 0.5f); under = M(S.Id == "c130" || S.Bubble ? livery.Belly : "#AEB4BB", 0.5f); metal = M("#A9AFB6", 0.72f); chrome = M("#DDE1E6", 0.94f); seam = M("#7E858E", 0.35f);
            glass = M("#141C26", 0.95f); dark = M("#1C1F24", 0.4f); tire = M("#17181A", 0.2f); rim = M("#D3D7DC", 0.7f); red = M("#B3261E", 0.6f); white = M("#F4F5F7", 0.7f);
            if (coarse) { glass = M("#141C26", 0.8f); chrome = M("#DDE1E6", 0.8f); }     // on the chart with the rest
        }

        static int Belt => coarse ? 4 : 8;                 // which strip round the body has the windows in it
        float[] ring; float beltLow, beltHigh;

        const float UpperRow = 1.0f;                       // how high the windows upstairs sit
        void Body(Kit k)
        {
            // Round the body, right side: the window strip has two lines of its own, so has the edge of the grey belly.
            beltHigh = AngleAt(S.Mid + S.WinTop); beltLow = AngleAt(S.Mid + S.WinLow); float B(float p) => beltHigh * p; float D2(float p) => Mathf.Lerp(beltLow, 117, p); float U = S.U, L = S.L;
            var half = coarse ? new List<float> { 0, B(0.28f), B(0.55f), B(0.78f), beltHigh, beltLow, D2(0.6f), 117, 138, 160, 180 } : new List<float> { 0, B(0.125f), B(0.25f), B(0.375f), B(0.5f), B(0.64f), B(0.78f), B(0.89f), beltHigh, beltLow, D2(0.25f), D2(0.5f), D2(0.75f), 117, 127, 138, 150, 162, 174, 180 };
            int h = half.Count; ring = new float[h * 2 - 1]; for (int i = 0; i < h; i++) { ring[h - 1 + i] = half[i]; ring[h - 1 - i] = -half[i]; }
            var rows = new List<float>(); foreach (float u in coarse ? new[] { 0.0005f, 0.03f, 0.1f, 0.22f, 0.36f, 0.5f, 0.7f } : new[] { 0.0005f, 0.004f, 0.012f, 0.026f, 0.046f, 0.075f, 0.11f, 0.15f, 0.2f, 0.25f, 0.3f, 0.34f, 0.38f, 0.42f, 0.46f, 0.51f, 0.57f, 0.65f, 0.74f, 0.85f }) rows.Add(u * S.NoseLen); if (S.WindowsFrom > S.NoseLen * 1.06f) { int more = Mathf.CeilToInt((S.WindowsFrom - S.NoseLen) / (coarse ? 3f : 0.8f)); for (int i = 0; i < more; i++) rows.Add(Mathf.Lerp(S.NoseLen, S.WindowsFrom, i / (float)more)); }
            int first = rows.Count; float d = S.WindowsFrom; rows.Add(d); while (d < S.WindowsTo - 0.01f) { d = coarse ? Mathf.Min(d + S.Pitch * 12, S.WindowsTo) : d + S.Pitch; rows.Add(d); } int last = rows.Count - 1;
            while (d < S.Length - 1.4f * U) { d += (coarse ? 2.2f : 0.8f) * Mathf.Min(L, 1); rows.Add(Mathf.Min(d, S.Length - 1.2f * U)); } foreach (float u in new[] { 0.8f, 0.45f, 0.2f, 0.06f, 0f }) rows.Add(S.Length - u * U);
            // An open door has its own edges in the skin.
            float doorA = S.Entry - DoorHalf, doorB = S.Entry + DoorHalf; if (ajar) { rows.RemoveAll(q => q > doorA + 0.001f && q < doorB - 0.001f); first = rows.FindIndex(q => q >= S.WindowsFrom - 0.0001f); foreach (float cut in new[] { doorA, doorB }) { int at = rows.FindIndex(q => q > cut); if (at < 0) at = rows.Count; rows.Insert(at, cut); if (at <= first) first++; } last = rows.FindLastIndex(q => q <= S.WindowsTo + 0.0001f); }
            // The tail's color runs down the body as a slanted band that follows the front of the fin.
            float paintAt = S.FinD - 1.6f * U, lean = S.Tall * 0.38f; int band = 0; if (S.Bubble) { rows.RemoveAll(q => Mathf.Abs(q - S.GlassD0) < 0.08f || Mathf.Abs(q - S.GlassD1) < 0.08f); rows.Add(S.GlassD0); rows.Add(S.GlassD1); rows.Sort(); first = last = 0; } if (coarse) { rows.Add(paintAt - 0.02f); rows.Add(paintAt + 0.42f * U); rows.Sort(); } for (int i = 0; i < rows.Count; i++) if (rows[i] < paintAt) band = i;
            float Lean(float at) => lean * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(paintAt - 3.4f * U, paintAt - 0.4f * U, at)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(paintAt + 1.2f * U, S.Length - 1.2f * U, at)));
            float Tip(float a) { float b = Mathf.Abs(a); if (b > beltHigh && b < beltLow + 0.01f) b = beltHigh; return Mathf.Cos(b * Mathf.Deg2Rad); }
            var g = new Vector3[rows.Count, ring.Length]; for (int i = 0; i < rows.Count; i++) for (int j = 0; j < ring.Length; j++) g[i, j] = Skin(rows[i] + Lean(rows[i]) * Tip(ring[j]), ring[j]);
            Material Paint(int i, int j) { if (S.Checks && rows[i] < S.NoseLen * 0.36f) return ((coarse ? i : i / 2) + (coarse ? j : j / 2)) % 2 == 0 ? tailM : skin; int q = j >= h - 1 ? j - (h - 1) : h - 2 - j; if (i >= band + 1) return tailM; if (i == band) return stripe; return coarse ? q >= 7 ? belly : q == 6 ? stripe : skin : q >= 13 ? belly : q == 12 ? stripe : skin; }
            bool Door(float at) { foreach (float o in S.Doors) if (Mathf.Abs(at - o) < DoorHalf + S.Pitch * 0.83f) return true; return false; }
            float openTop = AngleAt(DoorTop), openLow = AngleAt(DoorFoot); bool Gone(int i, int j) { if (!ajar) return false; float mid = (rows[i] + rows[i + 1]) / 2; return mid > doorA && mid < doorB && ring[j + 1] > -openLow && ring[j] < -openTop; }
            if (ajar) for (int i = 0; i + 1 < rows.Count; i++) for (int j = 0; j + 1 < ring.Length; j++) if (Gone(i, j))
            {
                if (ring[j] < -openLow - 0.01f) Patch(k, Paint(i, j), new Vector2(rows[i], ring[j]), new Vector2(rows[i], -openLow), new Vector2(rows[i + 1], -openLow), new Vector2(rows[i + 1], ring[j]), 0, 1, 1); if (ring[j + 1] > -openTop + 0.01f) Patch(k, Paint(i, j), new Vector2(rows[i], -openTop), new Vector2(rows[i], ring[j + 1]), new Vector2(rows[i + 1], ring[j + 1]), new Vector2(rows[i + 1], -openTop), 0, 1, 1);
            }
            int bow = 0; if (S.Delta && !coarse) while (rows[bow + 1] < S.NoseLen * S.GlassFrom * 0.90f) bow++; if (bow > 0) Bow(g, bow);
            k.Sheet(g, (i, j) => { if (Gone(i, j) || i < bow || Open((rows[i] + rows[i + 1]) / 2, ring[j], ring[j + 1])) return null; int q = j >= h - 1 ? j - (h - 1) : h - 2 - j; return !coarse && q == Belt && i >= first && i < last && !Door((rows[i] + rows[i + 1]) / 2) ? null : Paint(i, j); });
            // The upper deck has its own row.
            if (S.Upper > 0) for (float at = S.NoseLen * 1.0f; at < S.UpperTo * 0.80f; at += S.Pitch) foreach (int s in new[] { -1, 1 })
            {
                Section(at, out float t, out float l, out _); float c = (S.Belly + S.Tall * UpperRow - (t + l) / 2) / ((t - l) / 2), a = Mathf.Acos(Mathf.Clamp(c, -1, 1)) * Mathf.Rad2Deg, w = S.Pitch * 0.2f; Patch(k, glass, new Vector2(at - w, s * (a - 3.0f)), new Vector2(at - w, s * (a + 3.0f)), new Vector2(at + w, s * (a + 3.0f)), new Vector2(at + w, s * (a - 3.0f)), 0.014f, 1, 1);
            }
            if (coarse)
            {
                // Each window is one dark pane on the skin.
                for (float at = S.WindowsFrom + S.Pitch / 2; at < S.WindowsTo; at += S.Pitch) if (!Door(at)) { float e = Lean(at) * Mathf.Cos(beltHigh * Mathf.Deg2Rad), w = S.Pitch * S.WinWide * 0.8f; foreach (int s in new[] { -1, 1 }) Patch(k, glass, new Vector2(at + e - w, s * beltHigh), new Vector2(at + e - w, s * beltLow), new Vector2(at + e + w, s * beltLow), new Vector2(at + e + w, s * beltHigh), 0.014f, 1, 1); }
                return;
            }
            // Every window: a pane, a thin rim, and the skin round it.
            for (int i = first; i < last; i++) if (!Door((rows[i] + rows[i + 1]) / 2)) foreach (int s in new[] { -1, 1 })
            {
                int j = s > 0 ? h - 1 + Belt : h - 2 - Belt; Pane(k, Paint(i, j), g[i, j], g[i, j + 1], g[i + 1, j + 1], g[i + 1, j]);
            }
        }

        /// Concorde's nose: a piece of its own on a hinge, that bows when the wheels are down so the pilots can see the runway.
        void Bow(Vector3[,] g, int n)
        {
            int m = g.GetLength(1); var at = V(0, g[n, m - 1].y, g[n, 0].z); var p = new Vector3[n + 1, m]; for (int i = 0; i <= n; i++) for (int j = 0; j < m; j++) p[i, j] = g[i, j] - at; var k = NewKit(); k.Sheet(p, (i, j) => skin); k.Tube(metal, V(0, g[0, 0].y, g[0, 0].z) - at, V(0, g[0, 0].y, g[0, 0].z + 1.1f) - at, 0.03f, 6, true, 0.008f);
            for (int j = 0; j + 1 < m; j++) { var o = Vector2.zero; k.Tri(dark, p[n, j], p[n, j + 1], V(0, 0.5f, -0.02f), o, o, o); } Move("Nose", "bow", k, at, Vector3.right, 11);
        }

        /// One cell of the window strip: corners clockwise from outside.
        void Pane(Kit k, Material around, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 P(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, v), Vector3.Lerp(d, c, v), u); var o = Vector2.zero; const int N = 12; var frame = new Vector3[N]; var edge = new Vector3[N]; var pane = new Vector3[N]; var n = Vector3.Cross(b - a, d - a).normalized;
            for (int i = 0; i < N; i++)
            {
                // Twelve spots round a tall rounded window, and the same directions on the edge of its cell.
                float t = (i + 0.5f) * Mathf.PI * 2 / N, x = Mathf.Cos(t), y = Mathf.Sin(t); float Soft(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), S.RoundWindows ? 1 : 0.62f); float ex = Soft(x), ey = Soft(y), far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                frame[i] = P(0.5f + x / far * 0.5f, 0.5f + y / far * 0.5f); edge[i] = P(0.5f + ex * S.WinWide, 0.5f + ey * S.WinTall); pane[i] = P(0.5f + ex * S.WinWide * 0.83f, 0.5f + ey * S.WinTall * 0.87f) - n * 0.012f;
            }
            var mid = P(0.5f, 0.5f) - n * 0.012f; bool turn = Vector3.Dot(Vector3.Cross(edge[1] - edge[0], mid - edge[0]), n) < 0;
            for (int i = 0; i < N; i++)
            {
                int q = (i + 1) % N; Vector3 f0 = frame[i], f1 = frame[q], e0 = edge[i], e1 = edge[q], p0 = pane[i], p1 = pane[q]; if (turn) { (f0, f1) = (f1, f0); (e0, e1) = (e1, e0); (p0, p1) = (p1, p0); }
                k.Quad(around, f0, f1, e1, e0, o, o, o, o); k.Quad(rim, e0, e1, p1, p0, o, o, o, o); k.Tri(glass, p0, p1, mid, o, o, o);
            }
            // The corners of the cell, which the twelve directions cut off.
            foreach (var (u, v) in new[] { (0f, 0f), (0f, 1f), (1f, 1f), (1f, 0f) })
            {
                var c0 = P(u, v); int n0 = 0; float best = 9e9f; for (int i = 0; i < N; i++) { float w = (frame[i] - c0).sqrMagnitude + (frame[(i + 1) % N] - c0).sqrMagnitude; if (w < best) { best = w; n0 = i; } }
                Vector3 f0 = frame[n0], f1 = frame[(n0 + 1) % N]; if (Vector3.Dot(Vector3.Cross(f1 - f0, c0 - f0), n) < 0) k.Tri(around, f0, c0, f1, o, o, o); else k.Tri(around, f1, c0, f0, o, o, o);
            }
        }

        /// The airline's name over the front windows, leaning in with the body.
        void Titles()
        {
            if (string.IsNullOrEmpty(paint.Name)) return; float A = S.TitleAt; foreach (int s in new[] { -1, 1 }) { float d = S.TitleD; var t = Jet.Letters(Root, Skin(d, s * A) + Out(d, s * A) * 0.05f, -s * 90, paint.Name, paint.Text, S.TitleWide, S.TitleTall); t.localRotation = Quaternion.AngleAxis(s * (90 - A), Vector3.forward) * t.localRotation; }
        }

        /// The wide door freight goes in by, on the left ahead of the wing: its frame, two hinges at the top, and what it's for.
        void CargoDoor(Kit k)
        {
            float half = Mathf.Clamp(S.U * 1.7f, 0.8f, 2.1f), d = Mathf.Max(S.BigDoor, S.NoseLen * 1.05f + half); foreach (float o in S.Doors) if (Mathf.Abs(d - o) < half + DoorHalf + 0.25f && o < S.WingD) d = o + half + DoorHalf + 0.3f; float up = AngleAt(S.Mid + S.Tall * 0.30f), low = AngleAt(S.Mid - S.Tall * 0.20f);
            Vector2[] Side(Vector2[] p) { for (int i = 0; i < p.Length; i++) p[i].y = -p[i].y; return p; } Line(k, dark, 0.05f, true, Side(Rounded(d - half, d + half, up, low, 0.16f, 6))); Line(k, chrome, 0.02f, true, Side(Rounded(d - half + 0.07f, d + half - 0.07f, up + 1.6f, low - 1.6f, 0.14f, 6)));
            foreach (float z in new[] { -0.6f, -0.2f, 0.2f, 0.6f }) { var p = Skin(d + z * half, -up + 1); k.Box(metal, p + Out(d + z * half, -up) * 0.02f, V(0.10f, 0.08f, 0.22f), 0, 0.5f, true, true); } for (int i = 0; i < 3; i++) Patch(k, stripe, new Vector2(d - half * 0.7f + i * half * 0.5f, -(up + low) / 2 + 3), new Vector2(d - half * 0.7f + i * half * 0.5f, -(up + low) / 2 - 3), new Vector2(d - half * 0.45f + i * half * 0.5f, -(up + low) / 2 - 3), new Vector2(d - half * 0.45f + i * half * 0.5f, -(up + low) / 2 + 3), 0.012f, 1, 1);
        }

        float DoorHalf => S.U < 0.55f ? 0.36f : 0.43f; float DoorTop => S.Mid + (ajar ? Mathf.Min(CabinFloor - S.Mid + 1.92f, S.Tall * 0.36f) : Mathf.Min(S.Tall * 0.279f, 1.12f)); float DoorFoot => S.Mid - Mathf.Min(S.Tall * (S.U < 0.55f ? 0.3f : 0.18f), 0.9f);
        void Doors(Kit k)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Vector2[] Side(Vector2[] p) { for (int i = 0; i < p.Length; i++) p[i].y *= s; return p; }
                // Passenger doors, with a handle and a little window; the exits over the wing; the holds on the right.
                if (s < 0 || !S.LeftDoorOnly) foreach (float d in S.Doors) { float a0 = AngleAt(DoorTop), a1 = AngleAt(DoorFoot), dh = DoorHalf; Line(k, seam, 0.028f, true, Side(Rounded(d - dh, d + dh, a0, a1, 0.12f, 4))); if (coarse) continue; if (ajar && s < 0 && d == S.Entry) { Leaf(k, d, dh, a0, a1); continue; } Patch(k, glass, new Vector2(d - 0.09f, s * (beltHigh + 1)), new Vector2(d + 0.09f, s * (beltHigh + 1)), new Vector2(d + 0.09f, s * (beltLow - 2)), new Vector2(d - 0.09f, s * (beltLow - 2)), 0.008f, 2, 2); var at = Skin(d + 0.26f, s * 88) + Out(d + 0.26f, s * 88) * 0.02f; k.Box(metal, at, V(0.03f, 0.05f, 0.2f), 0, 0.5f, true, true); }
                if (!S.Bubble) foreach (float d in S.SideDoors) Line(k, seam, 0.018f, true, Side(Rounded(d - S.Pitch * 0.62f, d + S.Pitch * 0.62f, AngleAt(S.Mid + S.WinTop + 0.05f), AngleAt(S.Mid - S.Tall * 0.36f), 0.07f, 4)));
                if (s < 0 && S.Fit != null && S.Fit.Freight && S.U > 0.4f) CargoDoor(k); else if (s < 0 && S.BigDoor > 0) Line(k, seam, 0.022f, true, Side(Rounded(S.BigDoor - 0.62f, S.BigDoor + 0.62f, AngleAt(S.Mid + S.WinTop + 0.06f), AngleAt(S.Mid - S.Tall * 0.33f), 0.07f, 4)));
                if (coarse) continue;
                foreach (float d in S.Exits) Line(k, seam, 0.022f, true, Side(Rounded(d - 0.25f, d + 0.25f, AngleAt(S.Mid + S.WinTop + 0.12f * S.U), AngleAt(S.Mid - 0.2f * S.U), 0.08f, 3)));
                if (s > 0) foreach (float d in S.Holds) Line(k, seam, 0.028f, true, Rounded(d - 0.62f * S.U, d + 0.62f * S.U, AngleAt(S.Mid - 0.72f * S.U), AngleAt(S.Mid - 1.6f * S.U), 0.1f, 3));
            }
            if (coarse) return;
            // Where the radome ends.
            if (S.Cowl) return;
            var round = new Vector2[41]; for (int i = 0; i <= 40; i++) round[i] = new Vector2(S.NoseLen * 0.17f, i * 9 - 180); Line(k, seam, 0.014f, false, round);
        }

        /// The front door swung out and forward, flat along the body: its skin, its padded back's edge, the little window, and the two arms it hangs from.
        void Leaf(Kit k, float d, float dh, float top, float low)
        {
            float m = d - dh * 2 - 0.16f; Patch(k, skin, new Vector2(m - dh, -top), new Vector2(m - dh, -low), new Vector2(m + dh, -low), new Vector2(m + dh, -top), 0.20f, 6, 2); Line(k, metal, 0.03f, true, new[] { new Vector2(m - dh, -top), new Vector2(m + dh, -top), new Vector2(m + dh, -low), new Vector2(m - dh, -low) });
            Patch(k, glass, new Vector2(m - 0.09f, -(beltHigh + 1)), new Vector2(m - 0.09f, -(beltLow - 2)), new Vector2(m + 0.09f, -(beltLow - 2)), new Vector2(m + 0.09f, -(beltHigh + 1)), 0.21f, 2, 2);
            foreach (float a in new[] { Mathf.Lerp(top, low, 0.3f), Mathf.Lerp(top, low, 0.7f) }) k.Tube(metal, Skin(d - dh, -a), Skin(m + dh * 0.4f, -a) + Out(m + dh * 0.4f, -a) * 0.17f, 0.035f, 6);
        }

        /// On a small body the same panes reach further round, so the pilots see out as well.
        (Vector2 low, Vector2 high) PaneAt(int i) { var (l, h) = Panes[i]; if (S.U < 0.55f) { l.y *= 1.08f; h.y *= 0.86f; } return (l, h); }

        // The six panes in front: (d, a) of the lower and upper edge at each side of a pane, from the middle out.
        static readonly (Vector2 low, Vector2 high)[] Panes =
        {
            (new Vector2(0.318f, 2.6f), new Vector2(0.474f, 3.0f)), (new Vector2(0.352f, 49), new Vector2(0.482f, 40)),
            (new Vector2(0.364f, 53), new Vector2(0.490f, 44)), (new Vector2(0.462f, 75), new Vector2(0.540f, 57)),
            (new Vector2(0.480f, 77), new Vector2(0.556f, 59)), (new Vector2(0.600f, 79), new Vector2(0.622f, 63)),
        };

        /// How far back a spot of the airliner's glass is on this nose.
        float GlassD(float u) => S.NoseLen * (S.Cowl ? Mathf.LerpUnclamped(0.535f, 0.90f, (u - 0.318f) / 0.304f) : Mathf.LerpUnclamped(S.GlassFrom, S.GlassTo, (u - 0.318f) / 0.304f));

        void Windscreen(Kit k)
        {
            if (S.Bubble) { Canopy(k); return; } float n = S.NoseLen; Vector2 D(Vector2 p, int s) => new Vector2(GlassD(p.x), p.y * s);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i += 2)
            {
                var (l0, h0) = PaneAt(i); var (l1, h1) = PaneAt(i + 1); Patch(k, glass, D(l0, s), D(l1, s), D(h1, s), D(h0, s), coarse ? 0.035f : 0.014f, coarse ? 4 : 6, coarse ? 3 : 4); Line(k, rim, 0.035f, true, D(l0, s), D(l1, s), D(h1, s), D(h0, s));
            }
            if (coarse || S.Cowl) return;
            // Wipers.
            foreach (int s in new[] { -1, 1 }) { Vector2 a = new Vector2(GlassD(0.318f), s * 7), b = new Vector2(GlassD(0.352f), s * 40); k.Tube(dark, Skin(a.x, a.y) + Out(a.x, a.y) * 0.04f, Skin(b.x, b.y) + Out(b.x, b.y) * 0.04f, 0.014f, 5); }
        }

        /// The smooth bulge under the body where the wings meet.
        void Fairing(Kit k)
        {
            if (S.Bubble) { if (S.Under.z > 0) Biplane(k); if (S.Radial) Rigging(k); return; } if (S.Delta) return; if (S.Hull) Keel(k);
            float U = S.U, front = S.WingD - (S.Strut ? 0.5f : 2.0f) * U, back = S.WingD + S.Root + (S.Strut ? 0.6f : 2.6f) * U; if (S.Power == AirSpec.Drive.Nose && !S.HighWing) { front += U; back -= U; } int R = coarse ? 8 : 18, C = coarse ? 10 : 20; var g = new Vector3[R + 1, C + 1];
            for (int i = 0; i <= R; i++)
            {
                float u = i / (float)R, d = Mathf.Lerp(front, back, u), f = Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 0.55f);
                for (int j = 0; j <= C; j++) { float t = Mathf.PI * (j / (float)C) + Mathf.PI / 2, x = Mathf.Sin(t), y = Mathf.Cos(t); float Sq(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.7f); g[i, j] = S.HighWing ? V(-Sq(x) * S.Half * (0.5f + 0.42f * f), S.Belly + S.Tall * 0.86f - Sq(y) * S.Tall * (0.03f + (S.Strut ? 0.15f : 0.20f) * f), S.Z(d)) : V(Sq(x) * (S.Half * (0.5f + 0.56f * f)), S.Belly + 0.86f * U + Sq(y) * (0.16f + 0.90f * f) * U, S.Z(d)); }
            }
            k.Sheet(g, (i, j) => Buried(g[i, j], g[i + 1, j + 1]) ? null : S.HighWing ? skin : belly);
            // With the wing on top, the main wheels fold into bulges at the foot of the body.
            if (S.HighWing && !S.FixedLegs && !S.Hull && S.GearX < S.Half * 1.7f) { var b = new Vector3[R + 1, C + 1]; for (int i = 0; i <= R; i++) { float u = i / (float)R, f = Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 0.6f); for (int j = 0; j <= C; j++) { float t = Mathf.PI * (j / (float)C) + Mathf.PI / 2, x = Mathf.Sin(t), y = Mathf.Cos(t); float Sq(float q) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.62f); b[i, j] = V(Sq(x) * S.Half * (0.45f + 0.93f * f), S.Belly + S.Tall * 0.14f + Sq(y) * S.Tall * 0.22f * f, Mathf.Lerp(3.2f, -3.4f, u)); } } k.Sheet(b, (i, j) => Buried(b[i, j], b[i + 1, j + 1]) ? null : belly); }
        }

        /// A boat's bottom: a sharp keel that stops short in a step, and a stub wing on each side that keeps her upright on the water.
        void Keel(Kit k)
        {
            float a = 0.25f, b = S.NoseD + 0.55f; const int N = 8; var o = Vector2.zero; Vector3 Edge(float d, int s) { Section(d, out float top, out float low, out float half); return V(s * half * 0.86f, low + (top - low) * 0.25f, S.Z(d)); } Vector3 Low(float d) { Section(d, out _, out float low, out _); return V(0, low - 0.13f * Mathf.Sin(Mathf.InverseLerp(0, b * 0.8f, d) * Mathf.PI / 2), S.Z(d)); }
            for (int i = 0; i < N; i++) { float d0 = Mathf.Lerp(a, b, i / (float)N), d1 = Mathf.Lerp(a, b, (i + 1f) / N); foreach (int s in new[] { -1, 1 }) Both(k, belly, Edge(d0, s), Edge(d1, s), Low(d1), Low(d0)); } k.Tri(belly, Edge(b, -1), Edge(b, 1), Low(b), o, o, o); k.Tri(belly, Edge(b, 1), Edge(b, -1), Low(b), o, o, o);
            foreach (int s in new[] { -1, 1 }) { Foil F(float x, float y, float c, float t) { var f = new Foil { Le = V(x, y, 0.95f - (x - 0.4f) * 0.25f), Up = Vector3.up, C = c, T = t }; return s < 0 ? Left(f) : f; } Wing(k, new[] { F(S.Half * 0.7f, 0.70f, 1.9f, 0.20f), F(S.Half + 0.34f, 0.62f, 1.75f, 0.20f), F(S.Half + 0.62f, 0.60f, 1.4f, 0.16f) }, i => skin, belly, skin, null, 0.03f); }
        }

        /// Well inside the body, where it would only show up in the cabin.
        bool Buried(Vector3 a, Vector3 b) { bool In(Vector3 p) { Section(S.NoseD - p.z, out float top, out float low, out float half); float x = p.x / (half * 0.955f), y = (p.y - (top + low) / 2) / ((top - low) / 2 * 0.955f); return x * x + y * y < 1; } return In(a) && In(b); }

        static float On2(Vector2[] t, float x) { for (int i = 1; i < t.Length; i++) if (x <= t[i].x || i == t.Length - 1) return Mathf.LerpUnclamped(t[i - 1].y, t[i].y, (x - t[i - 1].x) / (t[i].x - t[i - 1].x)); return 0; }
        float WingY(float x) => S.WingY + (x - S.Half) * Mathf.Tan(S.Rise * Mathf.Deg2Rad);
        Foil WingAt(float x)
        {
            if (S.Delta) { float a = On2(AirSpec.Ogive, x), b = Mathf.Lerp(54.8f, 53.4f, x / S.Span); return new Foil { Le = V(x, WingY(x), S.Z(a)), Up = Vector3.up, C = b - a, T = Mathf.Lerp(0.024f, 0.045f, x / S.Span) }; }
            float le = S.WingD + (x - S.Half) * Mathf.Tan(S.Sweep * Mathf.Deg2Rad), c = x < S.KinkX ? Mathf.LerpUnclamped(S.Root, S.Kink, (x - S.Half) / (S.KinkX - S.Half)) : Mathf.Lerp(S.Kink, S.Tip, (x - S.KinkX) / (S.Span - S.KinkX));
            return new Foil { Le = V(x, WingY(x), S.Z(le)), Up = Vector3.up, C = c, T = Mathf.Lerp(0.145f, 0.105f, x / S.Span) * S.WingThick };
        }
        static Foil Left(Foil f) { f.Le.x = -f.Le.x; f.Up.x = -f.Up.x; return f; }

        void Wings(Kit k)
        {
            float U = S.U, W = (S.Span - S.KinkX) / 11.3f, s0 = S.Half + 0.3f * U, s1 = S.KinkX - 0.15f * U, s2 = S.KinkX + 0.2f * U, s3 = S.Span * 0.72f, s4 = S.Span * 0.735f, s5 = S.Span * 0.955f; if (S.Delta) { s0 = 2.6f; s1 = 6.1f; s2 = 6.3f; s3 = 9.3f; s4 = 9.4f; s5 = 12.4f; } var xs = new[] { S.Half * 0.80f, S.Half, s0, (s0 + s1) / 2, s1, s2, (s2 + s3) / 2, s3, s4, (s4 + s5) / 2, s5, S.Span };
            foreach (int s in new[] { -1, 1 })
            {
                Foil Of(Foil f) => s < 0 ? Left(f) : f; var f = new List<Foil>(); foreach (float x in xs) f.Add(Of(WingAt(x))); int flat = f.Count;
                // The winglet: the tip bends up and keeps on narrowing.
                if (S.Winglet > 0)
                {
                    var tip = WingAt(S.Span); float r = Mathf.Min(0.75f, S.Winglet * 0.32f), x0 = tip.Le.x, y0 = tip.Le.y; const float Cant = 78;
                    for (int i = 1; i <= 5; i++) { float a = Cant * i / 5 * Mathf.Deg2Rad; f.Add(Of(new Foil { Le = V(x0 + Mathf.Sin(a) * r, y0 + (1 - Mathf.Cos(a)) * r, tip.Le.z - 0.62f * r / 0.75f * i / 5), Up = V(-Mathf.Sin(a), Mathf.Cos(a), 0), C = Mathf.Lerp(tip.C, tip.C * 0.86f, i / 5f), T = 0.1f })); }
                    float c = Cant * Mathf.Deg2Rad; var end = f[f.Count - 1]; f.Add(new Foil { Le = end.Le + V(s * Mathf.Cos(c) * S.Winglet, Mathf.Sin(c) * S.Winglet, -S.Winglet * 0.72f), Up = end.Up, C = S.Tip * 0.32f, T = 0.09f });
                }
                // The second set splits at the tip: a smaller blade points down and out under the big one.
                if (S.Split || S.Fit != null && S.Fit.tips > 1) { var tip = WingAt(S.Span); float w = S.Winglet * 0.42f; Wing(k, new[] { Of(new Foil { Le = tip.Le + V(-0.05f, 0, -tip.C * 0.22f), Up = V(0.55f, 0.83f, 0), C = tip.C * 0.70f, T = 0.1f }), Of(new Foil { Le = tip.Le + V(w * 0.45f, -w * 0.34f, -tip.C * 0.22f - w * 0.42f), Up = V(0.72f, 0.69f, 0), C = tip.C * 0.46f, T = 0.09f }), Of(new Foil { Le = tip.Le + V(w * 0.80f, -w * 0.82f, -tip.C * 0.22f - w * 1.05f), Up = V(0.80f, 0.6f, 0), C = tip.C * 0.16f, T = 0.08f }) }, i => tailM, tailM, chrome, null); }
                var cuts = f.ToArray(); string tag = s < 0 ? "L" : "R";
                Wing(k, cuts, i => i >= flat || S.Bubble && i >= 7 ? tailM : wing, under, chrome, i => i >= 2 && i < 4 || i >= 5 && i < 7 || i >= 8 && i < 10, 0.018f, S.Delta ? 0.90f : 0.72f);
                if (S.Delta) { Flap("Elevon in " + tag, "elevon", s, cuts[2], cuts[4], wing, under, 0.018f, 0.90f, 0.004f); Flap("Elevon out " + tag, "elevon", s, cuts[5], cuts[7], wing, under, 0.018f, 0.90f, 0.004f); Flap("Aileron " + tag, "elevon", s, cuts[8], cuts[10], wing, under, 0.018f, 0.90f, 0.004f); BoxEngine(k, s); } else Flap("Flap in " + tag, "flap", 1, cuts[2], cuts[4], wing, under); Flap("Flap out " + tag, "flap", 1, cuts[5], cuts[7], wing, under); Flap("Aileron " + tag, "aileron", s, cuts[8], cuts[10], wing, under);
                // Spoilers lie flat on top until the wheels are down.
                if (S.U > 0.42f && !S.Strut && !S.Delta) foreach (var (x0, x1) in new[] { (s2 + 0.3f * W, s2 + 1.9f * W), (s2 + 2.0f * W, s2 + 3.6f * W), (s2 + 3.7f * W, s2 + 5.3f * W) }) Spoiler(tag, Of(WingAt(x0)), Of(WingAt(x1)));
                // The canoes the flaps run on.
                if (S.U > 0.5f && !S.Delta) foreach (float x in new[] { S.KinkX * 0.68f, S.KinkX + 2.2f * W, S.KinkX + 5.0f * W })
                {
                    var a = Of(WingAt(x)); float C = Mathf.Min(1.5f, S.Root / 7.1f), len = (2.5f - x / Mathf.Max(W, 0.4f) * 0.05f) * C; var c = On(a, 0.70f, -1) + V(0, -0.07f * C, 0); var p = new (float, float)[9]; for (int i = 0; i < 9; i++) { float u = i / 8f; p[i] = (len * (0.42f - u), 0.20f * C * Mathf.Pow(Mathf.Sin(Mathf.Clamp(u * 0.98f + 0.01f, 0, 1) * Mathf.PI), 0.65f)); } Lathe(k, i => under, c, p, 10);
                }
                // Lamps: in the root of the wing, and at the tip.
                var root = Of(WingAt(S.Half + 0.55f * U)); k.Box(Shapes.Glow(new Color(1.2f, 1.18f, 1.05f)), root.Le + V(0, 0.02f * U, 0.0f), V(0.42f, 0.12f, 0.05f) * Mathf.Clamp(U, 0.4f, 1.3f), -s * S.Sweep, 0.5f, true, true);
                var last = cuts[flat - 1]; k.Box(s < 0 ? Shapes.Glow(Shapes.Hex("#FF3B30")) : Shapes.Glow(Shapes.Hex("#35E07C")), last.Le + V(0, 0.02f, -0.02f), V(0.22f, 0.07f, 0.1f) * Mathf.Clamp(U, 0.5f, 1.3f), -s * S.Sweep, 0.5f, true, true);
                // The strut from the foot of the body out to the wing.
                if (S.Strut) { var o = Of(WingAt(S.Span * 0.42f)); Vector3 a = V(s * S.Half * 0.86f, S.Belly + S.Tall * 0.14f, o.Le.z - o.C * 0.34f), b = On(o, 0.34f, -1); foreach (float z in new[] { -0.07f, 0, 0.07f }) k.Tube(skin, a + V(0, 0, z), b + V(0, 0, z), 0.045f, 8, false); }
                if (coarse || S.Bubble) continue;
                // Wicks that bleed static off the back edge.
                foreach (float x in new[] { S.Span * 0.8f, S.Span * 0.87f, S.Span * 0.94f, S.Span * 0.99f }) { var a = On(Of(WingAt(x)), 1, 1); k.Tube(dark, a, a + V(0, 0, -0.2f), 0.006f, 3, false); }
            }
        }

        void Spoiler(string tag, Foil a, Foil b)
        {
            if (coarse) return; var k = new Kit(); Vector3 a0 = On(a, 0.565f, 1), a1 = On(a, 0.70f, 1), b0 = On(b, 0.565f, 1), b1 = On(b, 0.70f, 1), at = (a0 + b0) / 2, up = V(0, 0.022f, 0), o = V(0, 0.008f, 0); Vector2 z = Vector2.zero;
            Both(k, wing, a0 - at + up, a1 - at + up, b1 - at + up, b0 - at + up); foreach (var (p, q) in new[] { (a0, a1), (a1, b1), (b1, b0), (b0, a0) }) k.Tube(seam, p - at + o, q - at + o, 0.012f, 4, false);
            Move("Spoiler " + tag, "spoiler", k, at, b.Le.x > a.Le.x ? (b0 - a0).normalized : (a0 - b0).normalized, 1);
        }

        void Tail(Kit k)
        {
            if (S.VTail) { Vee(k); return; } float U = S.U, top = S.FinTop, foot = S.SlimTail ? TopAt(S.FinD + S.FinRoot * 0.5f) - 0.03f * S.Tall : S.Belly + S.Tall * 0.955f, tall = (top - foot) / 7.37f, back = Mathf.Tan(S.FinSweep * Mathf.Deg2Rad);
            Foil Fin(float y) { float t = Mathf.InverseLerp(foot, top, y); return new Foil { Le = V(0, y, S.Z(S.FinD + (y - foot) * back)), Up = Vector3.right, C = Mathf.Lerp(S.FinRoot, S.FinTip, t), T = 0.11f }; }
            var root = Fin(foot); { float more = 2.5f * S.FinRoot / 6; root.Le.z += more; root.C += more; } root.T = 0.075f; var low = Fin(foot + 1.0f * tall); float r0 = foot + 0.75f * tall, r1 = top - 0.25f * tall; var f = new[] { root, Mix(root, low, 0.45f), Fin(r0 + 0.32f * tall), Fin((r0 + r1) / 2), Fin(r1), Fin(top) }; f[1].Le.z -= 0.55f * S.FinRoot / 6; f[1].C -= 0.5f * S.FinRoot / 6;
            Wing(k, f, i => tailM, tailM, tailM, i => i >= 2 && i < 4, 0, 0.70f); Flap("Rudder", "rudder", 1, f[2], f[4], tailM, tailM, 0, 0.70f, 0.004f);
            // A maple leaf, or a band in the second color across the fin.
            if (paint.Leaf) Leaf(k, Fin, Mathf.Lerp(foot, top, 0.56f)); else foreach (int s in new[] { -1, 1 })
            {
                Vector3 P(float y, float c) => On(Fin(y), c, s, 0) + V(s * 0.012f, 0, 0); float y0 = Mathf.Lerp(foot, top, 0.40f), y1 = y0 + 0.55f * tall, y2 = y1 + 0.2f * tall, y3 = y2 + 0.16f * tall; foreach (var (lo, hi) in new[] { (y0, y1), (y2, y3) }) { var g = new Vector3[2, 6]; for (int j = 0; j < 6; j++) { float c = 0.05f + j * 0.128f, w = j * 0.13f * tall; g[0, s > 0 ? j : 5 - j] = P(lo + w, c); g[1, s > 0 ? j : 5 - j] = P(hi + w, c); } k.Sheet(g, (i, j) => stripe); }
            }
            if (S.Third) Third(k, Fin(foot + 0.4f)); if (S.Delta) return;
            foreach (int s in new[] { -1, 1 })
            {
                Foil Tp(float x) { float t = x / S.TailSpan; var q = new Foil { Le = V(x, S.TailY + x * S.TailRise, S.Z(S.TailD + x * S.TailBack)), Up = Vector3.up, C = Mathf.Lerp(S.TailRoot, S.TailTip, t), T = 0.1f }; return s < 0 ? Left(q) : q; }
                float Q = S.TailSpan; var t0 = new[] { Tp(0.014f * Q), Tp((S.HighTail ? 0.06f : 0.16f) * Q), Tp(0.544f * Q), Tp(0.958f * Q), Tp(Q) }; Wing(k, t0, i => wing, under, chrome, i => i >= 1 && i < 3, 0, 0.70f); Flap("Elevator " + (s < 0 ? "L" : "R"), "elevator", 1, t0[1], t0[3], wing, under, 0, 0.70f, 0.004f);
            }
            // The bullet where the tailplane crosses the top of the fin.
            if (S.HighTail) { var p = new (float, float)[8]; float len = S.TailRoot * 1.5f; for (int i = 0; i < 8; i++) { float u = i / 7f; p[i] = (len * (0.42f - u), S.TailRoot * 0.085f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(u, 0.01f, 0.99f) * Mathf.PI), 0.6f)); } Lathe(k, i => tailM, V(0, S.TailY, S.Z(S.TailD + S.TailRoot * 0.4f)), p, 12); }
        }

        /// Two halves that lean out: each is fin and tailplane at once. And two small blades under the tail.
        void Vee(Kit k)
        {
            float lean = Mathf.Atan(S.TailRise), Q = S.TailSpan; foreach (int s in new[] { -1, 1 })
            {
                Foil Tp(float x) { var q = new Foil { Le = V(x, S.TailY + x * S.TailRise, S.Z(S.TailD + x * S.TailBack)), Up = V(-Mathf.Sin(lean), Mathf.Cos(lean), 0), C = Mathf.Lerp(S.TailRoot, S.TailTip, x / Q), T = 0.1f }; return s < 0 ? Left(q) : q; }
                var t0 = new[] { Tp(0.04f * Q), Tp(0.20f * Q), Tp(0.56f * Q), Tp(0.94f * Q), Tp(Q) }; Wing(k, t0, i => tailM, tailM, i0, i => i >= 1 && i < 3, 0, 0.70f); Flap("Elevator " + (s < 0 ? "L" : "R"), "elevator", 1, t0[1], t0[3], tailM, tailM, 0, 0.70f, 0.004f);
                float d = S.Length - S.TailLen * 0.30f; Section(d, out float top, out float low, out _); Vector3 r = V(s * 0.05f, low + (top - low) * 0.12f, S.Z(d)), e = r + V(s * 0.30f, -0.34f, -0.30f); Both(k, tailM, r, r + V(0, 0, -0.62f), e + V(0, 0, -0.34f), e);
            }
        }
        Material i0 => chrome;

        /// The third engine: it breathes in through a mouth at the foot of the fin and out through the end of the tail.
        void Third(Kit k, Foil fin)
        {
            float r = S.EngineR * 0.92f, zf = S.Z(S.FinD - 0.2f), len = S.FinRoot * 0.95f; float y = TopAt(S.FinD + 0.4f) + r * 0.62f; Lathe(k, i => i < 2 ? dark : i < 4 ? chrome : skin, V(0, y, zf), new (float, float)[] { (-0.9f, 0.02f), (-0.55f, 0.76f * r), (-0.03f, 0.86f * r), (0.03f, 0.92f * r), (-0.10f, 1.0f * r), (-0.6f, 1.06f * r), (-len * 0.45f, 0.96f * r), (-len * 0.8f, 0.60f * r), (-len, 0.12f * r) }, 22);
            Section(S.Length - 0.75f, out float top, out float low, out _); var c = V(0, (top + low) / 2, S.Z(S.Length - 0.75f)); Lathe(k, i => i < 5 ? metal : dark, c, new (float, float)[] { (0.9f, 0.50f * r), (0.4f, 0.80f * r), (-0.2f, 0.92f * r), (-0.75f, 0.86f * r), (-1.05f, 0.74f * r), (-1.06f, 0.70f * r), (-0.6f, 0.66f * r), (-0.6f, 0.02f) }, 20);
        }

        // Half a leaf, from the top point round to the stem.
        static readonly Vector2[] LeafHalf = { new Vector2(0, 1), new Vector2(0.17f, 0.66f), new Vector2(0.38f, 0.76f), new Vector2(0.29f, 0.30f), new Vector2(0.53f, 0.53f), new Vector2(0.60f, 0.38f), new Vector2(0.88f, 0.43f), new Vector2(0.78f, 0.17f), new Vector2(0.93f, 0.08f), new Vector2(0.46f, -0.29f), new Vector2(0.52f, -0.46f), new Vector2(0.045f, -0.38f), new Vector2(0.045f, -0.86f) };

        void Leaf(Kit k, System.Func<float, Foil> fin, float y)
        {
            var o = Vector2.zero; var m = fin(y); float z0 = m.Le.z - m.C * 0.44f, size = m.C * 0.30f; int n = LeafHalf.Length; var p = new Vector2[n * 2 - 1]; for (int i = 0; i < n; i++) { p[i] = LeafHalf[i]; if (i > 0) p[p.Length - i] = new Vector2(-LeafHalf[i].x, LeafHalf[i].y); }
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 At(Vector2 q) { var f = fin(y + q.y * size); float c = (f.Le.z - (z0 + q.x * size)) / f.C; return On(f, Mathf.Clamp01(c), s, 0) + V(s * 0.014f, 0, 0); }
                for (int i = 0; i < p.Length; i++) for (int e = 0; e < 4; e++)
                {
                    Vector2 a = p[i], b = p[(i + 1) % p.Length]; float u = e / 4f, v = (e + 1) / 4f; Vector3 a0 = At(a * u), a1 = At(a * v), b1 = At(b * v), b0 = At(b * u); if (s < 0) { (a0, b0) = (b0, a0); (a1, b1) = (b1, a1); }
                    if (e > 0) k.Quad(white, a0, a1, b1, b0, o, o, o, o); else k.Tri(white, a0, a1, b1, o, o, o);
                }
            }
        }

        void Engines(Kit k)
        {
            if (S.Power == AirSpec.Drive.Nose) { NoseEngine(k); return; } if (S.Delta) return; if (S.Power == AirSpec.Drive.Push) { PushEngine(k); return; } if (S.TopEngine) { if (Bare == 0) TurboFan(k, 1, 0, S.EngineY, ""); return; }
            foreach (int s in new[] { -1, 1 })
            {
                if (s == Bare) continue; if (S.Power == AirSpec.Drive.Props) { PropEngine(k, s, S.EngineX, S.EngineY, ""); if (S.Engine2X > 0) PropEngine(k, s, S.Engine2X, S.Engine2Y, " 2"); continue; }
                TurboFan(k, s, S.EngineX, S.EngineY, ""); if (S.Engine2X > 0) TurboFan(k, s, S.Engine2X, S.Engine2Y, " 2");
            }
        }

        void TurboFan(Kit k, int s, float across, float up, string tag)
        {
            {
                bool tail = S.Power == AirSpec.Drive.Tail; var w = WingAt(across); float r = S.EngineR, l = S.EngineLong, Q = l / 4.3f, front = tail ? S.Z(S.EngineD) : w.Le.z + S.EngineAhead; var c = V(s * across, up, front);
                // The nacelle: down the inlet's throat, round the lip and back along the outside. It's flatter underneath, for the ground.
                var p = new (float, float)[] { (-0.95f * Q, 0.80f * r), (-0.55f * Q, 0.79f * r), (-0.22f * Q, 0.80f * r), (-0.07f * Q, 0.835f * r), (-0.012f * Q, 0.87f * r), (0, 0.895f * r), (-0.03f * Q, 0.925f * r), (-0.12f * Q, 0.955f * r), (-0.32f * Q, 0.985f * r), (-0.8f * Q, 1.02f * r), (-1.5f * Q, 1.03f * r), (-2.3f * Q, 1.0f * r), (-3.0f * Q, 0.93f * r), (-l * 0.84f, 0.84f * r) };
                Lathe(k, i => i < 2 ? dark : i < 8 ? chrome : engine, c, p, 32, z => Mathf.Lerp(0.93f, 1, Mathf.InverseLerp(-0.3f * Q, -2.2f * Q, z)));
                // Behind the fan: the dark slot, the hot core and its cone.
                float b = -l * 0.84f; Lathe(k, i => dark, c, new (float, float)[] { (b + 0.5f * Q, 0.60f * r), (b + 0.5f * Q, 0.78f * r), (b, 0.832f * r), (b, 0.84f * r) }, 28); Lathe(k, i => metal, c, new (float, float)[] { (b + 0.55f * Q, 0.66f * r), (b, 0.62f * r), (b - 0.5f * Q, 0.52f * r), (b - 0.95f * Q, 0.41f * r), (b - 0.96f * Q, 0.39f * r) }, 24); Lathe(k, i => dark, c, new (float, float)[] { (b - 0.7f * Q, 0.2f * r), (b - 0.7f * Q, 0.39f * r), (b - 0.955f * Q, 0.39f * r) }, 20); Lathe(k, i => metal, c, new (float, float)[] { (b - 0.72f * Q, 0.25f * r), (b - 1.05f * Q, 0.2f * r), (b - 1.45f * Q, 0.03f * r) }, 16);
                // A serrated edge on the newest ones keeps them quiet.
                if (S.Chevrons) for (int i = 0; i < 16; i++) { float a0 = i * Mathf.PI / 8, a1 = a0 + Mathf.PI / 8, am = a0 + Mathf.PI / 16; Vector3 O(float a, float q, float z) => c + V(Mathf.Sin(a) * q, Mathf.Cos(a) * q, z); var no = Vector2.zero; Vector3 p0 = O(a0, 0.84f * r, b), p1 = O(a1, 0.84f * r, b), p2 = O(am, 0.80f * r, b - 0.30f * r); k.Tri(engine, p0, p1, p2, no, no, no); k.Tri(engine, p0, p2, p1, no, no, no); }
                // Reversers: a dark grid round the back of the engine, and a sleeve that slides off it when you're down.
                if (S.Fit != null && S.Fit.stops > 1)
                {
                    float za = -1.75f * Q, zb = -2.72f * Q; Lathe(k, i => i % 2 == 0 ? dark : metal, c, new (float, float)[] { (za, 1.034f * r), (za - 0.16f * Q, 1.036f * r), (za - 0.20f * Q, 1.036f * r), (za - 0.36f * Q, 1.034f * r), (za - 0.40f * Q, 1.032f * r), (za - 0.56f * Q, 1.026f * r), (za - 0.60f * Q, 1.024f * r), (za - 0.76f * Q, 1.012f * r) }, 28); if (!coarse) { var sleeve = NewKit(); Lathe(sleeve, i => i == 0 || i == 3 ? chrome : engine, Vector3.zero, new (float, float)[] { (za, 1.03f * r), (za - 0.03f * Q, 1.055f * r), ((za + zb) / 2, 1.05f * r), (zb, 1.0f * r), (zb - 0.03f * Q, 0.97f * r) }, 28); Move("Reverser " + (s < 0 ? "L" : "R") + tag, "reverse", sleeve, c, Vector3.forward, 0.92f * Q); }
                }
                // Where the reverser opens, and the strake on the inner side.
                if (!coarse) foreach (float z in new[] { -1.75f * Q, -2.75f * Q }) { float rz = (z > -2 * Q ? 1.025f : 0.96f) * r + 0.004f; for (int i = 0; i < 28; i++) { float a0 = i * Mathf.PI / 14, a1 = (i + 1) * Mathf.PI / 14; k.Tube(seam, c + V(Mathf.Sin(a0) * rz, Mathf.Cos(a0) * rz * (Mathf.Cos(a0) < 0 ? Mathf.Lerp(0.93f, 1, Mathf.InverseLerp(-0.3f * Q, -2.2f * Q, z)) : 1), z), c + V(Mathf.Sin(a1) * rz, Mathf.Cos(a1) * rz * (Mathf.Cos(a1) < 0 ? Mathf.Lerp(0.93f, 1, Mathf.InverseLerp(-0.3f * Q, -2.2f * Q, z)) : 1), z), 0.008f, 3, false); } }
                if (!tail) { float a = -s * 48 * Mathf.Deg2Rad; var o = V(Mathf.Sin(a), Mathf.Cos(a), 0); Both(k, engine, c + o * r * 1.01f + V(0, 0, -0.75f * Q), c + o * r * 1.26f + V(0, 0, -1.15f * Q), c + o * r * 1.24f + V(0, 0, -1.75f * Q), c + o * r * 1.01f + V(0, 0, -1.8f * Q)); }
                // The pylon that carries it: a stub out of the side of the tail, or down from the wing.
                if (S.TopEngine) { float roof = TopAt(S.EngineD + l * 0.45f) - 0.08f; Wing(k, new[] { new Foil { Le = V(0, roof, front - l * 0.10f), Up = Vector3.right, C = l * 0.86f, T = 0.20f }, new Foil { Le = V(0, up - r * 0.8f, front - l * 0.18f), Up = Vector3.right, C = l * 0.66f, T = 0.22f } }, i => skin, skin, skin, null, 0); }
                else if (tail) { Section(S.EngineD + l * 0.45f, out _, out _, out float side); Wing(k, new[] { new Foil { Le = V(s * side * 0.8f, up, front - l * 0.24f), Up = Vector3.up, C = l * 0.56f, T = 0.13f }, new Foil { Le = V(s * (across - r * 0.8f), up, front - l * 0.24f), Up = Vector3.up, C = l * 0.52f, T = 0.12f } }, i => engine, engine, engine, null, 0); }
                var y = new[] { (z: c.z - 0.95f * Q, lo: c.y + r * 0.9f, hi: c.y + r * 1.04f), (z: c.z - 1.9f * Q, lo: c.y + r * 0.8f, hi: c.y + r * 1.22f), (z: w.Le.z + 0.05f * Q, lo: c.y + r * 0.5f, hi: w.Le.y + 0.10f * r), (z: w.Le.z - w.C * 0.3f, lo: c.y + r * 0.22f, hi: w.Le.y - 0.05f * r), (z: w.Le.z - w.C * 0.62f, lo: w.Le.y - 0.46f * r, hi: w.Le.y - 0.05f * r) }; float[] wide = { 0.02f * r, 0.15f * r, 0.19f * r, 0.17f * r, 0.03f * r };
                if (!tail) foreach (int e in new[] { -1, 1 }) { var g = new Vector3[y.Length, 2]; for (int i = 0; i < y.Length; i++) { g[i, e > 0 ? 0 : 1] = V(c.x + e * wide[i], y[i].hi, y[i].z); g[i, e > 0 ? 1 : 0] = V(c.x + e * wide[i], y[i].lo, y[i].z); } k.Sheet(g, (i, j) => i < 2 ? engine : under); }
                if (!tail) for (int i = 0; i + 1 < y.Length; i++) { Both(k, i < 2 ? engine : under, V(c.x - wide[i], y[i].hi, y[i].z), V(c.x - wide[i + 1], y[i + 1].hi, y[i + 1].z), V(c.x + wide[i + 1], y[i + 1].hi, y[i + 1].z), V(c.x + wide[i], y[i].hi, y[i].z)); }
                // The fan, 24 twisted blades round a spinner with a swirl painted on it.
                var fan = NewKit(); int B = coarse ? 12 : 24; for (int i = 0; i < B; i++)
                {
                    float a0 = i * Mathf.PI * 2 / B, a1 = a0 + 0.10f, a2 = a0 + (coarse ? 0.46f : 0.30f); Vector3 At(float a, float q, float z) => V(Mathf.Sin(a) * q, Mathf.Cos(a) * q, z); Both(fan, metal, At(a0, 0.26f * r, 0.05f * r), At(a0 - 0.04f, 0.785f * r, 0.10f * r), At(a2 - 0.04f, 0.785f * r, -0.08f * r), At(a1 + 0.16f, 0.26f * r, -0.10f * r));
                }
                Lathe(fan, i => dark, Vector3.zero, new (float, float)[] { (0.44f * r, 0.005f), (0.40f * r, 0.07f * r), (0.28f * r, 0.16f * r), (0.10f * r, 0.25f * r), (-0.05f * r, 0.275f * r) }, 20); for (int i = 0; i < (coarse ? 0 : 7); i++) { float a0 = i * 0.42f, a1 = a0 + 0.46f, q0 = (0.05f + i * 0.026f) * r, q1 = q0 + 0.026f * r; float Z(float q) => (0.435f - Mathf.Pow(q / (0.26f * r), 1.7f) * 0.33f + 0.012f) * r; Both(fan, white, V(Mathf.Sin(a0) * q0, Mathf.Cos(a0) * q0, Z(q0)), V(Mathf.Sin(a0) * (q0 + 0.035f * r), Mathf.Cos(a0) * (q0 + 0.035f * r), Z(q0 + 0.035f * r)), V(Mathf.Sin(a1) * (q1 + 0.035f * r), Mathf.Cos(a1) * (q1 + 0.035f * r), Z(q1 + 0.035f * r)), V(Mathf.Sin(a1) * q1, Mathf.Cos(a1) * q1, Z(q1))); }
                Move("Fan " + (s < 0 ? "L" : "R") + tag, "fan", fan, c + V(0, 0, -0.74f * Q), Vector3.forward, -1, false); var back = NewKit(); Lathe(back, i => dark, c, new (float, float)[] { (-0.93f * Q, 0.01f), (-0.93f * Q, 0.81f * r) }, 24); if (coarse) host.Add(back, Vector3.zero); else back.Build(Root, "Fan case", false);
            }
        }

        /// An engine on the wing with a propeller: a long nacelle faired into it, the air scoop under the spinner, exhausts at the sides.
        void PropEngine(Kit k, int s, float across, float up, string tag)
        {
            var w = WingAt(across); float r = S.EngineR, l = S.EngineLong; var c = V(s * across, up, w.Le.z + S.EngineAhead);
            Lathe(k, i => engine, c, new (float, float)[] { (-0.012f * l, 0.30f * r), (0, 0.44f * r), (-0.03f * l, 0.60f * r), (-0.12f * l, 0.80f * r), (-0.28f * l, 0.96f * r), (-0.5f * l, r), (-0.7f * l, 0.92f * r), (-0.86f * l, 0.66f * r), (-0.97f * l, 0.30f * r), (-l, 0.02f) }, 24);
            if (S.Piston) foreach (int e in new[] { -1, 1 }) { Lathe(k, i => i < 1 ? dark : engine, c + V(e * 0.46f * r, -0.02f * r, 0), new (float, float)[] { (-0.02f * l, 0.01f), (-0.02f * l, 0.24f * r), (0.0f, 0.27f * r), (-0.03f * l, 0.33f * r), (-0.16f * l, 0.38f * r) }, 14); k.Tube(metal, c + V(e * 0.4f * r, -0.8f * r, -0.45f * l), c + V(e * 0.45f * r, -1.02f * r, -0.58f * l), 0.07f * r, 8, false); }
            else
            {
                Lathe(k, i => i < 1 ? dark : engine, c + V(0, -0.60f * r, 0.0f), new (float, float)[] { (-0.05f * l, 0.01f), (-0.05f * l, 0.30f * r), (0.01f * l, 0.33f * r), (-0.03f * l, 0.39f * r), (-0.2f * l, 0.44f * r), (-0.42f * l, 0.38f * r) }, 16, z => 0.75f);
                foreach (int e in new[] { -1, 1 }) { var a = c + V(e * 0.78f * r, 0.12f * r, -0.2f * l); k.Tube(metal, a, a + V(e * 0.34f * r, 0.04f * r, -0.07f * l), 0.17f * r, 12, false); k.Tube(dark, a + V(e * 0.30f * r, 0.035f * r, -0.062f * l), a + V(e * 0.342f * r, 0.041f * r, -0.0702f * l), 0.14f * r, 12); }
            }
            Prop("Fan " + (s < 0 ? "L" : "R") + tag, c + V(0, 0, 0.02f * l), 0.40f * r);
        }

        /// An engine on the roof that pushes: a pod on a short neck behind your head, cooling slots in its sides, the propeller at its back.
        void PushEngine(Kit k)
        {
            float r = S.EngineR, l = S.EngineLong; var c = V(0, S.EngineY, S.Z(S.EngineD)); Lathe(k, i => skin, c, new (float, float)[] { (0.02f, 0.02f), (-0.05f, 0.45f * r), (-0.16f * l, 0.80f * r), (-0.4f * l, r), (-0.7f * l, 0.96f * r), (-0.92f * l, 0.72f * r), (-l, 0.50f * r) }, 20);
            float roof = TopAt(S.EngineD + l * 0.4f) - 0.06f; Wing(k, new[] { new Foil { Le = V(0, roof, c.z + 0.10f), Up = Vector3.right, C = l * 1.0f, T = 0.34f }, new Foil { Le = V(0, c.y - r * 0.55f, c.z - 0.12f * l), Up = Vector3.right, C = l * 0.80f, T = 0.32f } }, i => skin, skin, skin, null, 0);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) k.Box(dark, c + V(s * r * 0.985f, 0.10f * r - i * 0.13f * r, -0.52f * l), V(0.012f, 0.035f * r / 0.3f, 0.30f * l), 0, 0.5f, true, true); k.Tube(metal, c + V(s * 0.5f * r, -0.72f * r, -0.74f * l), c + V(s * 0.62f * r, -0.86f * r, -0.98f * l), 0.035f, 8); }
            Prop("Fan L", c + V(0, 0, -l - 0.06f), 0.46f * r); if (!coarse) { var m = movers[movers.Count - 1]; m.Rest = Quaternion.Euler(0, 180, 0); m.T.localRotation = m.Rest; }
        }

        /// Two engines side by side in one long box under the wing, open in front, with two round pipes at the back.
        void BoxEngine(Kit k, int s)
        {
            float x = S.EngineX, w = 1.86f, y1 = S.WingY - 0.02f, y0 = S.EngineY - 0.88f, za = S.Z(40.6f), zb = S.Z(52.6f), zc = S.Z(55.2f); Vector3 P(float e, float y, float z) => V(s * x + e * w, y, z); foreach (float e in new[] { -1f, 1f }) { Both(k, under, P(e, y0, za - 1.0f), P(e, y1, za + 0.4f), P(e, y1, zb), P(e, y0, zb)); Both(k, metal, P(e, y0, zb), P(e, y1 + 0.05f, zb), P(e * 0.96f, y1 + 0.05f, zc), P(e * 0.96f, y0 + 0.35f, zc)); } Both(k, under, P(-1, y0, za - 1.0f), P(1, y0, za - 1.0f), P(1, y0, zb), P(-1, y0, zb)); Both(k, metal, P(-1, y0, zb), P(1, y0, zb), P(0.96f, y0 + 0.35f, zc), P(-0.96f, y0 + 0.35f, zc));
            // The mouths: a thin lip, a ramp inside that swallows the light, and the wall between the two.
            foreach (float e in new[] { -1f, 1f }) k.Tube(chrome, P(e, y0, za - 1.0f), P(e, y1, za + 0.4f), 0.035f, 6); k.Tube(chrome, P(-1, y0, za - 1.0f), P(1, y0, za - 1.0f), 0.035f, 6); Both(k, chrome, P(0, y0, za - 1.0f), P(0, y1, za + 0.2f), P(0, y1, za - 2), P(0, y0, za - 2)); Both(k, dark, P(-0.98f, y1 - 0.05f, za - 0.3f), P(0.98f, y1 - 0.05f, za - 0.3f), P(0.98f, y0 + 0.2f, za - 3.6f), P(-0.98f, y0 + 0.2f, za - 3.6f));
            for (int i = 0; i < 5; i++) Both(k, seam, P(-1, y0 - 0.006f, zb + 1.2f + i * 1.9f), P(1, y0 - 0.006f, zb + 1.2f + i * 1.9f), P(1, y0 - 0.006f, zb + 1.24f + i * 1.9f), P(-1, y0 - 0.006f, zb + 1.24f + i * 1.9f));
            foreach (float e in new[] { -0.5f, 0.5f }) { var c = P(e, (y0 + y1) / 2 + 0.12f, zc); Lathe(k, i => i < 3 ? metal : dark, c, new (float, float)[] { (0.6f, 0.80f), (0, 0.80f), (-0.55f, 0.70f), (-0.56f, 0.66f), (0.2f, 0.62f), (0.2f, 0.02f) }, 20); }
            Both(k, dark, P(-0.95f, y1 + 0.05f, zc + 0.02f), P(0.95f, y1 + 0.05f, zc + 0.02f), P(0.95f, y0 + 0.36f, zc + 0.02f), P(-0.95f, y0 + 0.36f, zc + 0.02f));
        }

        /// The engine in the nose: its propeller, two air inlets either side of the spinner, and the exhausts.
        void NoseEngine(Kit k)
        {
            if (S.Bubble) { SportNose(k); return; } Section(0.02f, out float top, out float low, out float half); var c = V(0, (top + low) / 2, S.Z(0)); float r = (top - low) / 2;
            foreach (int s in new[] { -1, 1 }) Lathe(k, i => i < 1 ? dark : i < 3 ? metal : skin, c + V(s * half * 1.02f, -r * 0.05f, 0.0f), new (float, float)[] { (-0.05f, 0.004f), (-0.05f, r * 0.30f), (0.012f, r * 0.33f), (0.0f, r * 0.38f), (-0.12f, r * 0.42f), (-0.4f, r * 0.30f) }, 14, z => 0.8f);
            Section(S.NoseLen * 0.2f, out float t2, out float l2, out float h2);
            if (S.Piston) foreach (int s in new[] { -1, 1 }) k.Tube(metal, V(s * h2 * 0.35f, l2 + 0.05f, S.Z(S.NoseLen * 0.30f)), V(s * h2 * 0.35f, l2 - 0.07f, S.Z(S.NoseLen * 0.37f)), 0.032f, 8, false);
            else
            {
                // A turbine breathes out of one fat pipe low on the right, and in through a scoop under the chin.
                var a = V(h2 * 0.8f, (t2 + l2) / 2 - r * 0.45f, S.Z(S.NoseLen * 0.17f)); k.Tube(metal, a, a + V(0.20f, -0.05f, -0.42f), 0.125f, 14, false); k.Tube(dark, a + V(0.18f, -0.045f, -0.38f), a + V(0.2002f, -0.0501f, -0.4205f), 0.105f, 14);
                Lathe(k, i => i < 1 ? dark : skin, V(0, l2 + r * 0.34f, S.Z(S.NoseLen * 0.03f)), new (float, float)[] { (-0.08f, 0.004f), (-0.08f, r * 0.50f), (0, r * 0.54f), (-0.05f, r * 0.60f), (-0.7f, r * 0.62f), (-1.5f, r * 0.42f) }, 16, z => 0.9f);
            }
            Prop("Fan L", c + V(0, 0, 0.03f), r * 0.52f);
        }

        /// A propeller: twisted blades with bright tips, round a polished spinner.
        void Prop(string name, Vector3 at, float hub)
        {
            var k = NewKit(); Lathe(k, i => i > 3 ? dark : chrome, Vector3.zero, new (float, float)[] { (hub * 1.55f, 0.004f), (hub * 1.42f, hub * 0.32f), (hub * 1.05f, hub * 0.66f), (hub * 0.5f, hub * 0.92f), (0, hub), (-0.02f, hub * 0.6f) }, 18); var tip = Shapes.Mat(Shapes.Hex("#F2C230"), 0.5f); float R = S.PropR, wide = R * (S.Blades > 4 ? 0.115f : 0.10f);
            float[] at0 = { 0.10f, 0.28f, 0.55f, 0.82f, 0.93f, 1 }, w0 = { 0.45f, 0.85f, 1, 0.86f, 0.70f, 0.34f }, tw = { 62, 48, 33, 24, 21, 19 };
            for (int b = 0; b < (stripped ? 0 : S.Blades); b++)
            {
                var q = Quaternion.Euler(0, 0, -b * 360f / S.Blades); var g = new Vector3[2, 2];
                Vector3 P(int i, float e, float lift) { float t = tw[i] * Mathf.Deg2Rad, x = e * w0[i] * wide / 2; return q * V(x * Mathf.Cos(t), at0[i] * R, hub * 0.35f - x * Mathf.Sin(t) + lift); }
                for (int i = 0; i + 1 < at0.Length; i++) { var m = i == 3 ? tip : dark; if (coarse && i == 1) continue; int n = coarse && i == 0 ? 2 : i + 1; Both(k, m, P(i, -1, 0), P(n, -1, 0), P(n, 1, 0), P(i, 1, 0)); }
            }
            Move(name, "fan", k, at, Vector3.forward, -1, true);
        }

        /// Antennas, probes, the hole the tail generator blows out of.
        void Bits(Kit k)
        {
            void Blade(float d, float a, float tall, float len) { var p = Skin(d, a); var n = Out(d, a); Both(k, white, p, p + n * tall + V(0, 0, -len * 0.5f), p + n * tall + V(0, 0, -len * 0.9f), p + V(0, 0, -len)); var x = V(0.02f, 0, 0); Both(k, white, p + x, p + n * tall + V(0, 0, -len * 0.5f) + x, p + n * tall + V(0, 0, -len * 0.9f) + x, p + V(0, 0, -len) + x); }
            float N = S.Length, b = Mathf.Clamp(S.U, 0.55f, 1.2f); if (S.Bubble) return; Blade(0.2154f * N, 0, 0.36f * b, 0.5f * b); Blade(0.5447f * N, 0, 0.36f * b, 0.5f * b); Blade(0.304f * N, 180, 0.3f * b, 0.45f * b); if (S.U > 0.5f) Blade(0.669f * N, 180, 0.3f, 0.45f);
            // The dome for the wifi.
            if (S.Fit != null ? S.Fit.Has(AirFit.Wifi) : S.Length > 25 && S.Upper == 0) { float w = Mathf.Clamp(S.U, 0.45f, 1); var c = Skin(0.6334f * N, 0); var g = new (float, float)[7]; for (int i = 0; i < 7; i++) { float u = i / 6f; g[i] = ((1.5f - u * 3.0f) * w, 0.42f * w * Mathf.Pow(Mathf.Sin(Mathf.Clamp(u, 0.01f, 0.99f) * Mathf.PI), 0.6f)); } Lathe(k, i => white, c + V(0, -0.12f * w, 0), g, 14); }
            if (!S.Cowl) foreach (int s in new[] { -1, 1 }) foreach (float a in new[] { 100f, 107f }) { float pd = S.NoseLen * 0.29f; var p = Skin(pd, s * a); var n = Out(pd, s * a); k.Tube(metal, p, p + n * 0.09f, 0.014f, 6); k.Tube(metal, p + n * 0.09f + V(0, 0, 0.12f), p + n * 0.09f + V(0, 0, -0.03f), 0.014f, 6); }
            var tail = Skin(S.Length, 0); tail.y -= S.Tall * 0.024f; if (S.U > 0.5f) k.Tube(dark, tail + V(0, 0, -0.03f), tail + V(0, 0, 0.1f), 0.11f * S.U, 12); k.Dome(Shapes.Glow(Shapes.Hex("#FF3B30")), Skin(0.367f * N, 0), 0.09f, 0.1f, 10, 3);
        }

        void Gear()
        {
            void Wheel(Kit k, float x, float r, float w)
            {
                int n = coarse ? 12 : 24; k.Tube(tire, V(x - w, 0, 0), V(x + w, 0, 0), r * 0.93f, n, false); foreach (int e in new[] { -1, 1 }) { k.Tube(tire, V(x + e * w * 0.72f, 0, 0), V(x + e * w * 0.2f, 0, 0), r, n, true); k.Tube(rim, V(x + e * w * 0.7f, 0, 0), V(x + e * (w + 0.012f), 0, 0), r * 0.52f, coarse ? 10 : 18, true); k.Tube(dark, V(x + e * w, 0, 0), V(x + e * (w + 0.02f), 0, 0), r * 0.2f, 10, true); if (S.Fit != null && S.Fit.stops > 0) { var gold = Shapes.Mat(Shapes.Hex(S.Fit.stops > 1 ? "#E0A81C" : "#B9772E"), 0.8f); k.Tube(gold, V(x + e * (w + 0.004f), 0, 0), V(x + e * (w + 0.026f), 0, 0), r * 0.60f, coarse ? 10 : 20, true, r * 0.57f); k.Tube(dark, V(x + e * (w + 0.010f), 0, 0), V(x + e * (w + 0.030f), 0, 0), r * 0.46f, coarse ? 10 : 20, true); k.Tube(gold, V(x + e * (w + 0.014f), 0, 0), V(x + e * (w + 0.036f), 0, 0), r * 0.26f, 10, true); } for (int i = 0; i < (coarse ? 0 : 8); i++) { float a = i * Mathf.PI / 4; k.Tube(dark, V(x + e * w, Mathf.Sin(a) * r * 0.36f, Mathf.Cos(a) * r * 0.36f), V(x + e * (w + 0.016f), Mathf.Sin(a) * r * 0.36f, Mathf.Cos(a) * r * 0.36f), r * 0.07f, 6, true); } }
            }
            // The main legs swing in under the body; the wheels turn on them. A big jet has more of them, with four wheels on each.
            float y0 = S.HingeY > 0 ? S.HingeY : S.WingY - 0.1f, G = S.WheelR / 0.56f;
            void Leg(int s, float x, float z, string tag)
            {
                var hinge = V(s * x, y0, z); float axle = S.WheelR - hinge.y; var k = NewKit(); string side = (s < 0 ? "L" : "R") + tag; int wheels = S.LegWheels; float wide = wheels == 1 ? 0 : 0.4f * G, thick = wheels == 1 ? S.WheelR * 0.34f : 0.2f * G;
                if (S.FixedLegs)
                {
                    // One springy blade out from the belly, and maybe a fairing over the wheel.
                    Vector3 a = V(-s * (x - S.Half * 0.25f), 0, 0), b = V(-s * 0.05f, axle * 0.86f, 0); k.Tube(skin, a, Vector3.Lerp(a, b, 0.55f) + V(0, 0.03f, 0), 0.055f, 8); k.Tube(skin, Vector3.Lerp(a, b, 0.55f) + V(0, 0.03f, 0), b, 0.045f, 8); k.Tube(metal, V(-s * 0.08f, axle, 0), V(s * 0.08f, axle, 0), 0.03f, 8);
                    if (S.Spats) Spat(k, V(0, axle, 0), S.WheelR, thick);
                    var own = Move("Leg " + side, "still", k, hinge, Vector3.forward, 0); var one = NewKit(); Wheel(one, 0, S.WheelR, thick * (S.Spats ? 0.8f : 1)); Ride(own, "Wheels " + side, "wheel", one, V(0, axle, 0)); return;
                }
                float up = -axle, T = Mathf.Min(1, up / 1.32f) * Mathf.Max(G, 0.45f); k.Tube(white, V(0, 0.1f * T, 0), V(0, axle + 0.55f * T, 0), 0.13f * G, 14); k.Tube(chrome, V(0, axle + 0.6f * T, 0), V(0, axle, 0), 0.085f * G, 12); k.Tube(white, V(0, axle + 0.75f * T, 0), V(-s * 0.95f * T, 0.05f * T, 0), 0.05f * G, 8); k.Tube(white, V(0, axle + 0.7f * T, -0.1f * G), V(0, axle + 0.32f * T, -0.34f * G), 0.035f * G, 6); k.Tube(white, V(0, axle + 0.32f * T, -0.34f * G), V(0, axle + 0.05f * T, -0.08f * G), 0.035f * G, 6); k.Box(belly, V(s * 0.2f * G, axle + 0.95f * T, 0), V(0.03f, 0.95f * T, 0.75f * G), 0, 0.5f, true, true);
                float half = wheels == 6 ? S.WheelR * 2.16f : wheels == 4 ? S.WheelR * 1.12f : 0; var rowsOf = wheels == 6 ? new[] { half, 0, -half } : half > 0 ? new[] { half, -half } : new[] { 0f }; if (half > 0) k.Tube(white, V(0, axle, -half), V(0, axle, half), 0.09f * G, 10); foreach (float o in rowsOf) k.Tube(white, V(-Mathf.Max(wide, 0.12f) - 0.1f * G, axle, o), V(Mathf.Max(wide, 0.12f) + 0.1f * G, axle, o), 0.07f * G, 10);
                var leg = Move("Leg " + side, "leg", k, hinge, Vector3.forward, -s * 84); int n = 0;
                foreach (float o in rowsOf) { var w = NewKit(); if (wheels == 1) Wheel(w, 0, S.WheelR, thick); else { Wheel(w, -wide, S.WheelR, thick); Wheel(w, wide, S.WheelR, thick); } Ride(leg, "Wheels " + side + (n++ > 0 ? " back" + (n > 2 ? "2" : "") : ""), "wheel", w, V(0, axle, o)); }
            }
            foreach (int s in new[] { -1, 1 }) { Leg(s, S.GearX, 0, ""); for (int i = 0; i < S.MoreLegs.Length; i++) Leg(s, S.MoreLegs[i].x, S.MoreLegs[i].y, " " + (i + 2)); }
            {
                float N = S.NoseR / 0.34f; Section(S.NoseD - S.NoseGear, out _, out float under0, out _); var hinge = V(0, under0 + 0.30f * S.U, S.NoseGear); float axle = S.NoseR - hinge.y + (S.Sit > 0 ? -S.NoseGear * Mathf.Tan(S.Sit * Mathf.Deg2Rad) : 0), T = Mathf.Min(1, -axle / 1.28f); var k = NewKit(); k.Tube(white, V(0, 0.1f * T, 0), V(0, axle + 0.42f * T, 0), 0.085f * N, 12); k.Tube(chrome, V(0, axle + 0.5f * T, 0), V(0, axle, 0), 0.055f * N, 10); bool one = S.LegWheels == 1 && S.NoseR < 0.26f;
                if (one) { foreach (int e in new[] { -1, 1 }) k.Tube(chrome, V(0, axle + 0.4f * T, 0), V(e * 0.09f, axle, 0), 0.022f, 6); if (S.Spats) Spat(k, V(0, axle, 0), S.NoseR, S.NoseR * 0.34f); }
                if (!S.FixedLegs && S.Sit == 0) { k.Tube(white, V(0, axle + 0.6f * T, 0), V(0, 0.05f * T, 0.75f * T), 0.035f * N, 6); foreach (int e in new[] { -1, 1 }) k.Box(belly, V(e * 0.36f * N * Mathf.Min(1, S.U * 1.3f), -0.42f * Mathf.Min(T, S.U), 0.2f * T), V(0.03f, 0.5f * Mathf.Min(T, S.U), 1.5f * Mathf.Min(T, S.U)), Quaternion.Euler(0, 0, e * 9), Vector2.one, true, true); }
                if (!S.Cowl && S.Sit == 0) k.Box(Shapes.Glow(new Color(1.2f, 1.18f, 1.05f)), V(0, axle + 0.62f * T, 0.12f * N), V(0.16f, 0.16f, 0.05f) * Mathf.Max(N, 0.6f), 0, 0.5f, true, true);
                var leg = Move("Leg N", S.FixedLegs || S.Sit > 0 ? "stillnose" : "noseleg", k, hinge, Vector3.right, -92); var w = NewKit(); if (one) Wheel(w, 0, S.NoseR, S.NoseR * (S.Spats ? 0.27f : 0.34f)); else { Wheel(w, -0.17f * N, S.NoseR, 0.1f * N); Wheel(w, 0.17f * N, S.NoseR, 0.1f * N); k = w; k.Tube(white, V(-0.2f * N, 0, 0), V(0.2f * N, 0, 0), 0.05f * N, 8); } Ride(leg, "Wheels N", "nosewheel", w, V(0, axle, 0));
            }
        }

        /// A teardrop over a wheel, open underneath.
        void Spat(Kit k, Vector3 at, float r, float half)
        {
            int R = coarse ? 6 : 10; var g = new Vector3[R + 1, 9]; for (int i = 0; i <= R; i++) { float u = i / (float)R, z = Mathf.Lerp(r * 1.35f, -r * 2.3f, u), f = Mathf.Pow(Mathf.Sin(Mathf.Clamp(Mathf.Pow(u, 0.62f), 0.004f, 0.985f) * Mathf.PI), 0.62f); for (int j = 0; j < 9; j++) { float a = Mathf.Lerp(-128, 128, j / 8f) * Mathf.Deg2Rad; g[i, j] = at + V(Mathf.Sin(a) * half * 1.75f * f, r * 0.12f + Mathf.Cos(a) * r * 1.02f * f, z); } }
            k.Sheet(g, (i, j) => skin); k.Sheet(Flip(g), (i, j) => dark);
        }
        static Vector3[,] Flip(Vector3[,] g) { int n = g.GetLength(0), m = g.GetLength(1); var o = new Vector3[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) o[i, j] = g[i, m - 1 - j]; return o; }

        // ---------- The cockpit ----------

        /// Where the captain looks from.
        public Vector3 Eye { get { if (S.Bubble) return V(0, Sill(S.EyeD, 1).y + (S.Radial ? 0.40f : 0.235f), S.Z(S.EyeD)); float d = GlassD(0.575f); Section(d, out float top, out _, out _); return V((S.Tandem ? 0 : S.U < 0.55f ? -0.42f : -0.5f) * Room.x, Mathf.Min(S.Belly + S.Tall * (S.Upper > 0 ? 0.985f : S.U < 0.55f ? 0.765f : 0.752f), top - 0.17f), S.Z(d)); } }
        /// How much narrower, lower and shorter than an airliner's the cockpit is.
        Vector3 Room { get { float w = S.Tandem ? 0.40f : Mathf.Clamp(S.Half / 1.88f, 0.56f, 1); return V(w, Mathf.Clamp(S.U, 0.78f, 1), Mathf.Clamp(S.U, 0.72f, 1)); } }
        Transform wheelL, wheelR, column, levers, flapLever, attitude; Vector3 wheelAt; UnityEngine.UI.Text speedText, heightText, powerText; Mesh horizon; float textWait;

        /// What's round you in the left seat. Made when somebody sits down, drawn only for them.
        public (Transform cabin, Renderer map) Cockpit(Transform on, Material sky)
        {
            if (S.Bubble) return BubbleDeck(on, sky); var cab = new GameObject("Cockpit").transform; cab.SetParent(on, false); roomAt = V(0, Eye.y, Eye.z); roomBy = Room; cab.localPosition = roomAt; cab.localScale = roomBy; bool light = S.U < 0.55f; var k = new Kit(); Material M(string hex, float smooth) => Shapes.Mat(Shapes.Hex(hex), smooth); Material G(string hex) => Shapes.Glow(Shapes.Hex(hex));
            Material wall = M("#8B8F93", 0.12f), shade = M("#5A5E63", 0.15f), panel = M("#6F757B", 0.2f), black = M("#15171A", 0.2f), knob = M("#26292D", 0.4f), pale = M("#C9CCCF", 0.35f), sheep = M("#B9A98C", 0.05f), blue = M("#3A4A63", 0.08f), scr = M("#07090C", 0.85f), green = G("#3DE08A"), amber = G("#FFB02E"), cyan = G("#4FD2FF"), redG = G("#FF4A3D"), whiteG = G("#D8DDE2"), magenta = G("#E05CFF");
            const float ey = 0, ez = 0; float Zl(float u) => (S.Z(GlassD(u)) - roomAt.z) / roomBy.z; Vector2 D(float u, float a, int s) => new Vector2(GlassD(u), a * s); Vector3 Sk(Vector2 p, float lift) => Local(Skin(p.x, p.y) + Out(p.x, p.y) * lift);
            // The shell: the same nose seen from inside, open where the panes are.
            const float In = -0.045f;
            foreach (int s in new[] { -1, 1 })
            {
                Vector2 L(int i) => D(PaneAt(i).low.x, PaneAt(i).low.y, s); Vector2 H(int i) => D(PaneAt(i).high.x, PaneAt(i).high.y, s); Vector2 T(int i) => D(0.94f, new[] { 0f, 30, 36, 52, 54, 66 }[i], s);
                foreach (int i in new[] { 1, 3 }) Patch(k, shade, L(i), L(i + 1), H(i + 1), H(i), In, 2, 4, true); for (int i = 0; i < 5; i++) Patch(k, i % 2 == 0 ? wall : shade, H(i), H(i + 1), T(i + 1), T(i), In, 4, 6, true);
                Patch(k, wall, H(0), D(PaneAt(0).high.x, 0, s), D(0.94f, 0, s), T(0), In, 1, 6, true); Patch(k, wall, H(5), L(5), D(0.94f, 80, s), T(5), In, 3, 4, true); Patch(k, wall, L(2), D(0.38f, 118, s), D(0.48f, 118, s), L(3), In, 4, 3, true); Patch(k, wall, L(3), D(0.48f, 118, s), D(0.62f, 118, s), L(5), In, 4, 3, true); Patch(k, wall, L(5), D(0.62f, 118, s), D(0.94f, 118, s), D(0.94f, 80, s), In, 4, 4, true);
                // Padded edges round the panes.
                foreach (int i in new[] { 0, 2, 4 }) { var q = new[] { L(i), L(i + 1), H(i + 1), H(i) }; for (int e = 0; e < 4; e++) for (int v = 0; v < 3; v++) { var a = Vector2.Lerp(q[e], q[(e + 1) % 4], v / 3f); var b = Vector2.Lerp(q[e], q[(e + 1) % 4], (v + 1) / 3f); k.Tube(black, Sk(a, In), Sk(b, In), 0.013f, 6, false); } }
            }
            { var a = PaneAt(0).low; var b = PaneAt(0).high; k.Tube(shade, Sk(D(a.x, 0, 1), -0.05f), Sk(D(b.x, 0, 1), -0.05f), 0.05f, 8); }
            // The floor, the wall behind with its door.
            float floor = ey - 1.22f, back = (S.Z(BackD) - roomAt.z) / roomBy.z + 0.02f; k.Box(shade, V(0, floor - 0.03f, (back + 2.3f) / 2), V(3.2f, 0.06f, 2.3f - back), 0, 0.5f);
            if (!light) { foreach (int s in new[] { -1, 1 }) k.Box(wall, V(s * 1.07f, ey - 0.1f, back), V(1.46f, 2.6f, 0.05f), 0, 0.5f); k.Box(wall, V(0, ey + 0.93f, back), V(0.7f, 0.5f, 0.05f), 0, 0.5f); }
            // The shelf under the glass, dark so it doesn't mirror in it, and the row of dials for the autopilot in its edge.
            float sy = ey - 0.30f; { float[] sd = { 0.316f, 0.345f, 0.38f, 0.465f }, sx = { 0.62f, 0.98f, 1.16f, 1.24f }, up = { -0.035f, 0, 0, 0 }; var g = new Vector3[4, 7]; for (int i = 0; i < 4; i++) for (int j = 0; j < 7; j++) { float x = (j / 3f - 1); g[i, j] = V(x * sx[i], sy + up[i] - 0.05f * x * x, Zl(sd[i])); } k.Sheet(g, (i, j) => black); }
            float lip = Zl(0.465f); k.Box(black, V(0, sy - 0.05f, lip), V(2.3f, 0.09f, 0.05f), 0, 0.5f, true, true); k.Box(panel, V(0, sy - 0.055f, lip - 0.035f), V(0.94f, 0.105f, 0.05f), 0, 0.5f, true, true);
            for (int i = 0; i < 5; i++) { float x = -0.38f + i * 0.19f; k.Box(scr, V(x, sy - 0.032f, lip - 0.062f), V(0.09f, 0.03f, 0.004f), 0, 0.5f, true, true); for (int e = 0; e < 3; e++) k.Box(amber, V(x - 0.024f + e * 0.024f, sy - 0.032f, lip - 0.066f), V(0.012f, 0.018f, 0.002f), 0, 0.5f, true, true); k.Tube(knob, V(x, sy - 0.08f, lip - 0.06f), V(x, sy - 0.08f, lip - 0.088f), 0.014f, 12); k.Box(i % 2 == 0 ? green : knob, V(x + 0.05f, sy - 0.08f, lip - 0.063f), V(0.024f, 0.016f, 0.006f), 0, 0.5f, true, true); }
            foreach (int s in new[] { -1, 1 }) { k.Box(redG, V(s * 0.56f, sy - 0.05f, lip - 0.03f), V(0.05f, 0.03f, 0.012f), 0, 0.5f, true, true); k.Box(amber, V(s * 0.63f, sy - 0.05f, lip - 0.03f), V(0.05f, 0.03f, 0.012f), 0, 0.5f, true, true); }
            // The box that lands her: a second row under the first, with a big green light either side.
            if ((S.Fit?.deck ?? 0) >= 2) { k.Box(panel, V(0, sy + 0.012f, lip - 0.005f), V(0.94f, 0.05f, 0.09f), 0, 0.5f, true, true); for (int i = 0; i < 7; i++) k.Box(i == 3 ? green : scr, V(-0.33f + i * 0.11f, sy + 0.012f, lip - 0.052f), V(0.085f, 0.030f, 0.006f), 0, 0.5f, true, true); for (int i = 0; i < 7; i++) if (i != 3) k.Box(cyan, V(-0.33f + i * 0.11f, sy + 0.012f, lip - 0.056f), V(0.05f, 0.008f, 0.002f), 0, 0.5f, true, true); }
            // The glass in front of your eyes, on its arm from the ceiling.
            if ((S.Fit?.deck ?? 0) >= 3) { float gx = -0.53f, gz = ez + 0.40f, gy = ey + 0.01f, gw = 0.17f, gh = 0.115f; foreach (int s in new[] { -1, 1 }) { k.Tube(black, V(gx + s * gw, gy - gh, gz), V(gx + s * gw, gy + gh, gz - 0.02f), 0.0035f, 6); k.Tube(black, V(gx + s * gw, gy + gh, gz - 0.02f), V(gx + s * 0.07f, gy + 0.21f, gz - 0.06f), 0.006f, 6); } k.Tube(black, V(gx - gw, gy - gh, gz), V(gx + gw, gy - gh, gz), 0.0035f, 6); k.Tube(black, V(gx - gw, gy + gh, gz - 0.02f), V(gx + gw, gy + gh, gz - 0.02f), 0.0035f, 6); k.Box(black, V(gx, gy + 0.235f, gz - 0.10f), V(0.20f, 0.07f, 0.16f), 0, 0.5f, true, true); k.Tube(amber, V(gx, gy + 0.21f, gz - 0.04f), V(gx, gy + 0.20f, gz - 0.02f), 0.012f, 8); }
            // The panel with its screens, leaning back a little.
            var tilt = Quaternion.Euler(12, 0, 0); var pc = V(0, sy - 0.36f, lip + 0.04f); Vector3 On1(float x, float y, float off) => pc + tilt * V(x, y, -off); k.Box(panel, pc, V(2.36f, 0.56f, 0.05f), tilt, Vector2.one, true, true); Vector3 up1 = tilt * Vector3.up;
            void Plate(Material m, float x, float y, float w, float h, float off, float deep = 0.004f) => k.Box(m, On1(x, y, off), V(w, h, deep), tilt, Vector2.one, true, true);
            float[] at = { -0.76f, -0.50f, 0, 0.50f, 0.76f }; int deck = S.Fit?.deck ?? 0; float hx = 0.062f, hy = 0.075f, tape = 0.085f, mapBig = 0.1f, high = 0.17f;
            if (deck == 0) for (int i = 0; i < 5; i++) { Plate(knob, at[i], 0.09f, 0.245f, 0.245f, 0.03f, 0.02f); Plate(scr, at[i], 0.09f, 0.215f, 0.215f, 0.042f); }
            else
            {
                // The new glass: one long screen in front of each of you and a wide one between, edge to edge with a thin bright rim.
                hx = 0.088f; hy = 0.108f; tape = 0.118f; mapBig = 0.122f; high = 0.23f; at[0] = -0.80f; at[1] = -0.475f; at[3] = 0.475f; at[4] = 0.80f; foreach (int s in new[] { -1, 1 }) { Plate(pale, s * 0.635f, 0.09f, 0.644f, 0.286f, 0.030f, 0.012f); Plate(scr, s * 0.635f, 0.09f, 0.632f, 0.274f, 0.040f); Plate(cyan, s * 0.605f, 0.09f, 0.002f, 0.24f, 0.0435f, 0.001f); } Plate(pale, 0, 0.09f, 0.352f, 0.286f, 0.030f, 0.012f); Plate(scr, 0, 0.09f, 0.340f, 0.274f, 0.040f);
                foreach (int s in new[] { -1, 1 }) { Plate(cyan, s * 0.128f, 0.20f, 0.06f, 0.005f, 0.0435f, 0.001f); for (int i = 0; i < 6; i++) Plate(i == 4 ? amber : green, s * 0.128f, 0.175f - i * 0.026f, 0.05f - i % 3 * 0.012f, 0.007f, 0.0435f, 0.001f); Plate(cyan, s * 0.05f, -0.028f, 0.06f, 0.004f, 0.0435f, 0.001f); }
            }
            // Speed and height run beside the horizon on both pilots' screens.
            foreach (float x in new[] { at[0], at[4] }) { Plate(shade, x - tape, 0.095f, 0.036f, high, 0.045f, 0.002f); Plate(shade, x + tape, 0.095f, 0.036f, high, 0.045f, 0.002f); float over = 0.105f + high / 2; Plate(magenta, x, over, 0.09f, 0.006f, 0.045f, 0.002f); Plate(green, x - 0.045f, over - 0.004f, 0.03f, 0.004f, 0.047f, 0.002f); }
            // The engines: two arcs, a column of numbers, the lights when all is well.
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 14; i++) { float a = (-40 + i * 16) * Mathf.Deg2Rad; k.Box(i > 12 ? redG : whiteG, On1(s * 0.05f + Mathf.Sin(a) * 0.036f, 0.135f + Mathf.Cos(a) * 0.036f, 0.046f), V(0.008f, 0.003f, 0.002f), tilt * Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), Vector2.one, true, true); } for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Plate(i == 3 ? cyan : green, s * 0.05f, 0.065f - i * 0.02f, 0.03f, 0.005f, 0.046f, 0.002f);
            // Gear lever with its three green lights, the standby horizon, the plates between.
            Plate(knob, 0.235f, 0.02f, 0.05f, 0.2f, 0.028f, 0.01f); k.Tube(pale, On1(0.235f, 0.0f, 0.03f), On1(0.235f, -0.05f, 0.11f), 0.008f, 8); k.Tube(knob, On1(0.215f, -0.05f, 0.11f), On1(0.255f, -0.05f, 0.11f), 0.024f, 14); for (int i = 0; i < 3; i++) Plate(green, 0.235f + (i - 1) * 0.026f, i == 1 ? 0.175f : 0.15f, 0.018f, 0.014f, 0.032f, 0.004f); if (deck == 0) Plate(knob, -0.235f, 0.12f, 0.09f, 0.09f, 0.03f, 0.02f); if (deck == 0) { Plate(cyan, -0.235f, 0.137f, 0.066f, 0.03f, 0.043f, 0.002f); Plate(amber, -0.235f, 0.104f, 0.066f, 0.03f, 0.043f, 0.002f); } for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) { k.Tube(i % 3 == 1 ? pale : knob, On1(s * (0.42f + i * 0.055f), -0.10f, 0.025f), On1(s * (0.42f + i * 0.055f), -0.10f, 0.045f), 0.011f, 8); Plate(seam, s * (0.42f + i * 0.055f), -0.135f, 0.03f, 0.004f, 0.026f, 0.002f); }
            // Between the seats: the two computers, levers, radios.
            float px = 0.24f, py = ey - 0.80f, pz = lip - 0.10f; if (!S.Tandem) k.Box(panel, V(0, (py + floor) / 2, pz - 0.62f), V(px * 2, py - floor, 1.15f), 0, 0.5f); k.Box(panel, V(0, py + 0.085f, pz + 0.02f), V(px * 2, 0.05f, 0.34f), Quaternion.Euler(-34, 0, 0), Vector2.one, true, true); var cq = Quaternion.Euler(-34, 0, 0);
            foreach (int s in new[] { -1, 1 }) { var cc = V(s * 0.12f, py + 0.112f, pz + 0.03f); k.Box(knob, cc, V(0.19f, 0.02f, 0.27f), cq, Vector2.one, true, true); k.Box(scr, cc + cq * V(0, 0.012f, 0.075f), V(0.13f, 0.004f, 0.095f), cq, Vector2.one, true, true); for (int i = 0; i < 5; i++) k.Box(i == 0 ? cyan : green, cc + cq * V(i % 2 * -0.02f, 0.015f, 0.11f - i * 0.018f), V(0.09f - i % 2 * 0.03f, 0.002f, 0.006f), cq, Vector2.one, true, true); for (int i = 0; i < 24; i++) k.Box(pale, cc + cq * V((i % 6 - 2.5f) * 0.027f, 0.013f, 0.012f - i / 6 * 0.032f), V(0.017f, 0.008f, 0.02f), cq, Vector2.one, true, true); }
            if (!S.Tandem) for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) { float z = pz - 0.72f - i * 0.13f; k.Box(knob, V(s * 0.12f, py + 0.006f, z), V(0.2f, 0.014f, 0.11f), 0, 0.5f); k.Box(scr, V(s * 0.12f, py + 0.015f, z + 0.03f), V(0.13f, 0.006f, 0.026f), 0, 0.5f); k.Box(i == 1 ? green : amber, V(s * 0.12f, py + 0.0195f, z + 0.03f), V(0.07f, 0.003f, 0.011f), 0, 0.5f); foreach (int e in new[] { -1, 0, 1 }) k.Tube(pale, V(s * 0.12f + e * 0.055f, py + 0.01f, z - 0.02f), V(s * 0.12f + e * 0.055f, py + 0.034f, z - 0.02f), 0.011f, 10); }
            if (!S.Tandem) foreach (int s in new[] { -1, 1 }) { k.Tube(knob, V(s * (px + 0.004f), py - 0.08f, pz - 0.36f), V(s * (px + 0.034f), py - 0.08f, pz - 0.36f), 0.135f, 24); k.Tube(pale, V(s * (px + 0.034f), py - 0.08f, pz - 0.36f), V(s * (px + 0.038f), py - 0.08f, pz - 0.36f), 0.06f, 16); }
            // Overhead: rows of switches, lights and guards.
            if (!light) { var oq = Quaternion.Euler(-14, 0, 0); var oc = V(0, ey + 0.50f, ez + 0.05f); k.Box(panel, oc, V(0.86f, 0.04f, 0.95f), oq, Vector2.one, true, true); for (int r = 0; r < 9; r++) for (int c = 0; c < 9; c++) { int h = (r * 7 + c * 5) % 11; var q = oc + oq * V((c - 4) * 0.09f, -0.022f, 0.42f - r * 0.105f); if (h < 5) { k.Tube(pale, q, q + oq * V(0, -0.026f, h % 2 == 0 ? 0.012f : -0.012f), 0.0055f, 6); k.Tube(knob, q, q + oq * V(0, -0.006f, 0), 0.013f, 8); } else if (h < 7) k.Tube(knob, q, q + oq * V(0, -0.024f, 0), 0.017f, 10); else if (h < 9) k.Box(h == 7 ? green : amber, q, V(0.03f, 0.006f, 0.014f), oq, Vector2.one, true, true); else k.Box(h == 9 ? red : black, q, V(0.026f, 0.03f, 0.04f), oq, Vector2.one, true, true); if (c < 8) k.Box(shade, q + oq * V(0.045f, 0, 0), V(0.002f, 0.003f, 0.09f), oq, Vector2.one, true, true); } }
            // Seats with fleece on them, side shelves, the tiller, a paper cup.
            foreach (int s in new[] { -1, 1 })
            {
                float x = S.Tandem ? 0 : s * 0.53f, z = ez - 0.16f; if (!S.Tandem || s < 0) { k.Box(blue, V(x, ey - 0.78f, z + 0.12f), V(0.48f, 0.12f, 0.5f), 0, 0.5f, true, true); k.Box(sheep, V(x, ey - 0.71f, z + 0.12f), V(0.42f, 0.03f, 0.46f), 0, 0.5f); k.Box(shade, V(x, (ey - 0.84f + floor) / 2, z + 0.1f), V(0.3f, ey - 0.84f - floor, 0.34f), 0, 0.5f); if (s > 0) { k.Box(blue, V(x, ey - 0.36f, z - 0.16f), V(0.48f, 0.78f, 0.12f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); k.Box(sheep, V(x, ey - 0.36f, z - 0.09f), V(0.42f, 0.70f, 0.03f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); k.Box(blue, V(x, ey + 0.10f, z - 0.21f), V(0.3f, 0.2f, 0.09f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); } }
                k.Box(panel, V(s * 1.27f, (sy - 0.52f + floor) / 2, ez + 0.05f), V(0.42f, sy - 0.52f - floor, 1.6f), 0, 0.5f); k.Tube(knob, V(s * 1.12f, sy - 0.52f, ez + 0.42f), V(s * 1.12f, sy - 0.46f, ez + 0.42f), 0.02f, 8); k.Tube(knob, V(s * 1.05f, sy - 0.45f, ez + 0.42f), V(s * 1.19f, sy - 0.45f, ez + 0.42f), 0.018f, 8);
            }
            k.Cyl(white, V(1.24f, sy - 0.52f, ez + 0.12f), 0.034f, 0.1f, 14, true, 0.5f, 0.042f); k.Build(cab, "Flight deck", false);
            // The columns: they come back with the stick and the wheels turn with it.
            column = new GameObject("Columns").transform; column.SetParent(cab, false); column.localPosition = V(0, floor, lip - 0.02f); wheelAt = V(0, sy - 0.40f - floor, -0.20f); foreach (int s in new[] { -1, 1 })
            {
                float cx = S.Tandem ? 0 : s * 0.53f; if (S.Tandem && s > 0) { wheelR = wheelL; break; } k = new Kit(); k.Tube(knob, V(cx, 0, 0), wheelAt + V(cx, 0, 0), 0.028f, 10); k.Build(column, "Column", false); k = new Kit(); k.Box(knob, V(0, 0, -0.03f), V(0.12f, 0.08f, 0.05f), 0, 0.5f, true, true); k.Box(pale, V(0, 0, -0.058f), V(0.07f, 0.045f, 0.004f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Tube(knob, V(e * 0.05f, 0, -0.03f), V(e * 0.155f, -0.02f, -0.03f), 0.016f, 8); k.Tube(knob, V(e * 0.155f, -0.02f, -0.03f), V(e * 0.175f, 0.055f, -0.035f), 0.018f, 8); k.Tube(black, V(e * 0.175f, 0.055f, -0.035f), V(e * 0.165f, 0.135f, -0.04f), 0.02f, 8); } k.Box(redG, V(-0.168f, 0.145f, -0.055f), V(0.014f, 0.014f, 0.006f), 0, 0.5f, true, true);
                var w = k.Build(column, "Wheel", false).transform; w.localPosition = wheelAt + V(cx, 0, 0); if (s < 0) wheelL = w; else wheelR = w;
            }
            levers = new GameObject("Levers").transform; levers.SetParent(cab, false); levers.localPosition = V(S.Tandem ? -0.80f : 0, py - 0.10f, pz - 0.36f); k = new Kit(); foreach (int s in new[] { -1, 1 }) { k.Tube(pale, V(s * 0.045f, 0.08f, 0), V(s * 0.045f, 0.235f, 0), 0.011f, 8); k.Box(white, V(s * 0.045f, 0.25f, 0), V(0.07f, 0.035f, 0.045f), 0, 0.5f, true, true); k.Box(knob, V(s * 0.045f, 0.19f, 0.03f), V(0.03f, 0.05f, 0.03f), 0, 0.5f, true, true); } k.Build(levers, "Thrust", false);
            flapLever = new GameObject("Flap lever").transform; flapLever.SetParent(cab, false); flapLever.localPosition = V(S.Tandem ? 0.80f : 0.165f, py - 0.10f, pz - 0.38f); k = new Kit(); k.Tube(pale, V(0, 0.08f, 0), V(0, 0.2f, 0), 0.008f, 6); k.Box(white, V(0, 0.21f, 0), V(0.05f, 0.022f, 0.03f), 0, 0.5f, true, true); k.Build(flapLever, "Lever", false);
            // The horizon turns inside its square; your little wings stay put.
            horizon = new Mesh { name = "Horizon" }; horizon.MarkDynamic(); { var x = V(hx, 0, 0); var y = up1 * hy; horizon.vertices = new[] { -x - y, -x + y, x + y, x - y }; horizon.triangles = new[] { 0, 1, 2, 0, 2, 3 }; horizon.uv = level; horizon.RecalculateNormals(); horizon.RecalculateBounds(); }
            foreach (float x in new[] { at[0], at[4] }) { attitude = new GameObject("Horizon").transform; attitude.SetParent(cab, false); attitude.localPosition = On1(x, 0.095f, 0.046f); attitude.gameObject.AddComponent<MeshFilter>().sharedMesh = horizon; attitude.gameObject.AddComponent<MeshRenderer>().sharedMaterial = sky; }
            k = new Kit(); foreach (float x in new[] { at[0], at[4] }) { foreach (int s in new[] { -1, 1 }) Plate(amber, x + s * 0.032f, 0.095f, 0.026f, 0.004f, 0.049f, 0.002f); Plate(amber, x, 0.095f, 0.006f, 0.006f, 0.049f, 0.002f); } k.Build(cab, "Marks", false);
            UnityEngine.UI.Text Words(float x, float y, string hex, float w) { var t = Jet.Letters(cab, On1(x, y, 0.05f), 180, "0", hex, 1, 0.4f); t.localRotation = tilt; t.localScale = Vector3.one * (w / 100); var l = t.GetComponentInChildren<UnityEngine.UI.Text>(); return l; }
            speedText = Words(at[0] - tape, 0.095f, "#FFFFFF", 0.036f); heightText = Words(at[0] + tape, 0.095f, "#FFFFFF", 0.042f); powerText = Words(0, 0.135f, "#3DE08A", 0.05f);
            // The map on your second screen, and on the other pilot's.
            k = new Kit(); var look = new Material(Shapes.Glow(Color.white)) { name = "Jet screen" }; foreach (float x in new[] { at[1], at[3] }) { Vector3 c = On1(x, 0.09f, 0.047f), wx = V(mapBig, 0, 0), wy = up1 * mapBig; k.Quad(look, c - wx - wy, c - wx + wy, c + wx + wy, c + wx - wy, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)); }
            roomAt = Vector3.zero; roomBy = Vector3.one; var map = k.Build(cab, "Map", false).GetComponentInChildren<Renderer>(); return (cab, map);
        }
        static readonly Vector2[] level = { new Vector2(0, 0.35f), new Vector2(0, 0.65f), new Vector2(1, 0.65f), new Vector2(1, 0.35f) }; readonly Vector2[] leaning = new Vector2[4];

        /// The hands and screens in front of you.
        public void CockpitTick(float dt, float aileron, float elevator, float throttle, float flaps, float pitch, float bank, float knots, float feet, float power)
        {
            if (column == null) return; column.localRotation = Quaternion.Euler(elevator * -7, 0, 0); wheelL.localRotation = wheelR.localRotation = Quaternion.Euler(0, 0, -aileron * (S.Bubble ? 13 : 62)); levers.localRotation = Quaternion.Euler(Mathf.Lerp(-34, 30, throttle), 0, 0); flapLever.localRotation = Quaternion.Euler(Mathf.Lerp(32, -34, flaps / 30), 0, 0);
            float sn = Mathf.Sin(bank * Mathf.Deg2Rad), cs = Mathf.Cos(bank * Mathf.Deg2Rad), mid = 0.5f + Mathf.Clamp(pitch, -60, 60) / 180; for (int i = 0; i < 4; i++) { float x = i < 2 ? -1 : 1, y = i == 0 || i == 3 ? -1.2f : 1.2f; leaning[i] = new Vector2(0.5f + (x * cs + y * sn) * 0.3f, mid + (-x * sn + y * cs) * 21 / 180); } horizon.uv = leaning;
            if ((textWait -= dt) > 0) return; textWait = 0.12f; if (speedText != null) speedText.text = Mathf.RoundToInt(knots).ToString(); if (heightText != null) heightText.text = (Mathf.RoundToInt(feet / 20) * 20).ToString(); if (powerText != null) powerText.text = Mathf.RoundToInt(21 + power * 77).ToString();
        }
        public void Drop() { if (horizon != null) Object.Destroy(horizon); }

        /// What touches the world: nose, belly, tail, wing tips, engines, fin, tailplane.
        public Vector3[] Edges()
        {
            var tip = WingAt(S.Span).Le; float back = S.Z(S.Length) + 0.3f, e = S.Power == AirSpec.Drive.Nose ? S.Half : S.EngineX, ez = S.Power == AirSpec.Drive.Tail || S.Power == AirSpec.Drive.Push ? S.Z(S.EngineD) : S.Power == AirSpec.Drive.Nose ? S.NoseD * 0.5f : WingAt(e).Le.z + S.EngineAhead - 0.3f, ey = S.Power == AirSpec.Drive.Nose ? S.Belly + 0.1f : S.EngineY - S.EngineR * 0.9f, fin = S.Z(S.FinD + (S.FinTop - S.Belly - S.Tall) * Mathf.Tan(S.FinSweep * Mathf.Deg2Rad));
            return new[] { V(0, S.Belly + S.Tall * 0.34f, S.NoseD - 0.2f), V(0, S.Belly + 0.1f, S.NoseD - S.NoseLen), V(0, S.Belly, 4 * S.L), V(0, S.Belly + 0.3f, -9 * S.L), V(0, S.Belly + S.Tall * 0.8f, back), V(-S.Span - 0.4f, tip.y + 0.4f, tip.z - 0.6f), V(S.Span + 0.4f, tip.y + 0.4f, tip.z - 0.6f), V(-S.Span * 0.6f, WingY(S.Span * 0.6f), WingAt(S.Span * 0.6f).Le.z), V(S.Span * 0.6f, WingY(S.Span * 0.6f), WingAt(S.Span * 0.6f).Le.z), V(-e, ey, ez), V(e, ey, ez), V(0, S.FinTop, fin - 0.6f), V(-S.TailSpan, S.TailY + 0.8f, S.Z(S.TailD + S.TailSpan * 0.6f)), V(S.TailSpan, S.TailY + 0.8f, S.Z(S.TailD + S.TailSpan * 0.6f)) };
        }

        /// The pieces that come off when it breaks, by the names the small planes use for theirs.
        public IEnumerable<(string name, Transform part)> Pieces()
        {
            var names = new Dictionary<string, string> { { "Fan L", "PropL" }, { "Fan R", "PropR" }, { "Flap out L", "FlapL" }, { "Flap out R", "FlapR" }, { "Aileron L", "AileronL" }, { "Aileron R", "AileronR" }, { "Elevator L", "Elevator" }, { "Rudder", "Rudder" }, { "Wheels L", "WheelL" }, { "Wheels R", "WheelR" }, { "Wheels N", "WheelN" } };
            foreach (var m in movers) if (names.TryGetValue(m.T.name, out var n)) yield return (n, m.T);
        }

        // ---------- Every frame ----------

        float legs = 1, wheel, fan, brakes; public bool LegsUp => legs < 0.02f;

        /// flaps 0 to 30 degrees, stick -1 to 1, down: legs out, brake: spoilers up on the runway.
        public void Tick(float dt, float flaps, float aileron, float elevator, float rudder, float power, float rolling, float steer, bool down, bool brake)
        {
            legs = Mathf.MoveTowards(legs, down ? 1 : 0, dt * 0.28f); brakes = Mathf.MoveTowards(brakes, brake ? 1 : 0, dt * 2.5f); fan = Mathf.Repeat(fan + dt * Mathf.Lerp(0, 1500, power), 360); wheel = Mathf.Repeat(wheel + rolling / S.WheelR * Mathf.Rad2Deg * dt, 360); float up = 1 - Mathf.SmoothStep(0, 1, legs); bool see = legs > 0.02f;
            foreach (var m in movers)
            {
                float turn = 0; var rest = m.Rest;
                switch (m.Kind)
                {
                    case "flap": turn = -flaps * 1.15f; m.T.localPosition = m.At + V(0, -0.006f, -0.022f) * flaps; break;
                    case "aileron": turn = aileron * 18 * m.Gain - flaps * 0.12f; break;
                    case "spoiler": turn = Mathf.Max(brakes * 48, 0); if (m.T.gameObject.name.EndsWith("L") ? aileron < -0.3f : aileron > 0.3f) turn = Mathf.Max(turn, (Mathf.Abs(aileron) - 0.3f) * 26); break;
                    case "elevator": turn = elevator * 18; break;
                    case "rudder": turn = -rudder * 20; break;
                    case "fan": turn = -fan; break;
                    case "reverse": m.T.localPosition = m.At + V(0, 0, -m.Gain * brakes); break;
                    case "leg": turn = m.Gain * up; break;
                    case "noseleg": turn = m.Gain * up; rest = Quaternion.Euler(0, steer, 0); break;
                    case "stillnose": rest = Quaternion.Euler(0, steer, 0); break;
                    case "bow": turn = m.Gain * (1 - up); break;
                    case "elevon": turn = Mathf.Clamp(elevator * 14 + aileron * 12 * m.Gain, -20, 20); break;
                    case "wheel": turn = wheel; break;
                    case "nosewheel": turn = Mathf.Repeat(wheel * S.WheelR / S.NoseR, 360); break;
                }
                m.T.localRotation = Quaternion.AngleAxis(turn, m.Axis) * rest; if (m.Kind == "leg" || m.Kind == "noseleg") { if (m.T.gameObject.activeSelf != see) m.T.gameObject.SetActive(see); }
            }
        }
    }
}
