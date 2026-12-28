using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Who stands at which gate at Maple International. Outside and inside read the same list, so the plane you see through the
    /// glass is the one you see from the taxiway. A gate you rent wears your airline's colors and waits for the plane you give it.
    public static class MapleGates
    {
        public const int Count = 24;      // A1 to A8, B1 to B8, C1 to C8

        /// The model at each gate, "" for one nobody uses.
        static readonly string[] Planes =
        {
            "737", "a320", "e175", "", "", "max8", "a220", "crj7",
            "a321", "737", "e175", "crj7", "max8", "a320", "e175", "a220",
            "737", "777", "e175", "", "a321", "", "737", "787",
        };
        static readonly int[] Lines = { 0, 1, 0, 0, 0, 2, 3, 1, 3, 0, 1, 0, 2, 1, 3, 0, 1, 2, 0, 0, 0, 0, 3, 0 };
        public static readonly Jet.Livery[] Wear = { Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.Nordvind };

        public static string Name(int g) => "ABC"[g / 8 % 3].ToString() + (g % 8 + 1);
        /// The two long stands at the ends of Concourse C, for the big ones.
        public static bool Wide(int g) => g == 17 || g == 23;
        /// Gates the airport lets out: all of B, the two empty ones at A, and the two wide ones at C.
        public static bool ForRent(int g) => g >= 8 && g < 16 || g == 3 || g == 4 || Wide(g);
        /// What one costs a day, out of the airline's purse.
        public static int Rent(int g) => Airline.GateRent(g);

        // ---------- Yours ----------

        public static readonly bool[] Mine = new bool[Count]; public static readonly OwnedPlane[] Home = new OwnedPlane[Count];
        public static string Brand = "", Hex = "#12315E", Trim = "#2D6CDF";
        public static bool AllOf(int concourse) { for (int i = 0; i < 8; i++) if (ForRent(concourse * 8 + i) && !Mine[concourse * 8 + i] || !ForRent(concourse * 8 + i)) return false; return true; }

        /// The plane here, and its colors; null when the stand's empty. Your own planes are drawn by whoever looks after them.
        public static AirSpec Spec(int g) => Mine[g] ? Home[g]?.Spec : Planes[g] == "" ? null : Plain(Planes[g]);
        public static Jet.Livery Paint(int g) => Mine[g] ? Home[g]?.Paint : Wear[Lines[g]];
        /// Changes when anything you'd see here does.
        public static string Key(int g) => Mine[g] ? Brand + Hex + Trim + (Home[g] == null ? "" : Home[g].tail + Home[g].id + Home[g].fin + Home[g].body + Home[g].stripe + Home[g].engine + Home[g].name) : "";

        static readonly Dictionary<string, AirSpec> plain = new Dictionary<string, AirSpec>();
        public static AirSpec Plain(string id) { if (!plain.TryGetValue(id, out var s)) plain[id] = s = AirSpec.Fitted(id, new AirFit()); return s; }

        /// Does a plane work at a gate? It needs a front door high enough for a bridge, and wings that fit.
        public static string NoFit(AirSpec s, int g)
        {
            if (s.Doors.Length == 0 || s.Doors[0] > s.WingD || s.Floor < 1.9f) return "Her door's too low for a jet bridge."; if (Airline.Freight(s)) return "Freighters load out on the ramp.";
            return s.Span * 2 <= (Wide(g) ? 66 : 36.5f) ? null : "Her wings are too wide for this gate.";
        }

        // ---------- Outside ----------

        /// One stand out on the ramp: where the wall is, the way out from it, and which gate it is (or -1 past number 8).
        public class Stand
        {
            public int Gate = -1; public string Label, Hex; public Vector3 Wall; public float Yaw; public string Model = ""; public int Line; public Transform Root, Far, Near; public string Shown; public bool Free;
            public bool Wide => Gate >= 0 && MapleGates.Wide(Gate);
            public AirSpec S => Gate >= 0 ? Spec(Gate) : Model == "" ? null : Plain(Model);
            public Jet.Livery Paint => Gate >= 0 ? MapleGates.Paint(Gate) : Wear[Line];
            /// Where a plane's own middle goes: its nose stops four meters from the glass.
            public Vector3 Spot(AirSpec s) => Wall + Quaternion.Euler(0, Yaw, 0) * new Vector3(0, 0, -(Nose + s.NoseD)); public const float Nose = 4;
            /// The foot of the steps down from the bridge, and the way up them.
            public (Vector3 at, Vector3 up) Steps { get { var q = Quaternion.Euler(0, Yaw - 270, 0); var (at, up) = AirYard.BridgeFoot(0, 0, Nose, S ?? Plain("737")); return (Wall + q * at, q * up); } }
        }
        public static readonly List<Stand> Stands = new List<Stand>();
        public static Stand Of(int g) { foreach (var s in Stands) if (s.Gate == g) return s; return null; }
        /// Every stand past number 8 keeps the same plane.
        public static (string model, int line) Extra(int n) => (new[] { "737", "crj7", "a320", "max8" }[n % 4], (n * 3 + 1) % 4);

        /// A plane for a stand across the field: the right size, shape and colors in a few hundred triangles.
        public static void FarPlane(Kit k, AirSpec s, Jet.Livery l)
        {
            Material M(string hex, float g) => Shapes.Mat(Shapes.Hex(hex), g); Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var body = M(l.Body, 0.6f); var belly = M(l.Belly, 0.5f); var tail = M(l.Tail, 0.5f); var stripe = M(l.Stripe, 0.5f); var engine = M(l.Engine, 0.5f); var dark = M("#1B2430", 0.8f); var steel = M("#4A515C", 0.6f);
            float r = s.Half, y = s.Belly + s.Tall / 2, high = s.Tall / s.Half / 2, nose = s.NoseLen, end = s.Length - s.TailLen; const int N = 12; float Z(float d) => s.NoseD - d;
            // The body: rings from nose to tail.
            var ring = new (float d, float r, float up)[] { (0.05f, 0.05f, -0.32f), (nose * 0.12f, 0.42f, -0.22f), (nose * 0.4f, 0.76f, -0.1f), (nose, 1, 0), (end, 1, 0), (Mathf.Lerp(end, s.Length, 0.5f), 0.72f, 0.20f), (s.Length, 0.12f, 0.62f) }; var g = new Vector3[ring.Length, N + 1];
            for (int i = 0; i < ring.Length; i++) for (int j = 0; j <= N; j++) { float a = j * Mathf.PI * 2 / N; g[i, N - j] = V(Mathf.Sin(a) * r * ring[i].r, y + (Mathf.Cos(a) * ring[i].r + ring[i].up) * r * high, Z(ring[i].d)); } k.Sheet(g, (i, j) => i >= ring.Length - 2 ? tail : j >= 5 && j <= 6 ? belly : body);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(dark, V(e * r * 0.985f, y + 0.45f * s.U, Z((nose + end) / 2 + 1)), V(0.06f, 0.36f * s.U, end - nose - 0.6f), 0, 0.5f); k.Box(stripe, V(e * r * 0.985f, y - 0.35f * s.U, Z((nose + end) / 2)), V(0.08f, 0.24f * s.U, end - nose + 1), 0, 0.5f);
                float back = Mathf.Tan(s.Sweep * Mathf.Deg2Rad) * (s.Span - r), lift = Mathf.Tan(s.Rise * Mathf.Deg2Rad) * (s.Span - r), tz = Mathf.Tan(s.Sweep * Mathf.Deg2Rad) * (s.TailSpan - 0.3f);
                foreach (bool up in new[] { true, false })
                {
                    void Slab(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { if (up == e > 0) k.Face(belly, a, d, c, b, Vector2.one * 0.3f); else k.Face(belly, a, b, c, d, Vector2.one * 0.3f); }
                    float h = s.WingY + (up ? 0.16f : -0.14f) * s.U; Slab(V(e * r * 0.8f, h, Z(s.WingD)), V(e * s.Span, h + lift, Z(s.WingD + back)), V(e * s.Span, h + lift, Z(s.WingD + back + s.Tip)), V(e * r * 0.8f, h, Z(s.WingD + s.Root))); h = s.TailY + (up ? 0.08f : -0.07f) * s.U; Slab(V(e * 0.2f, h, Z(s.TailD)), V(e * s.TailSpan, h + 0.3f, Z(s.TailD + tz)), V(e * s.TailSpan, h + 0.3f, Z(s.TailD + tz + s.TailTip)), V(e * 0.2f, h, Z(s.TailD + s.TailRoot)));
                }
                if (s.Winglet > 0) k.Box(tail, V(e * s.Span, s.WingY + lift + s.Winglet / 2, Z(s.WingD + back + s.Tip / 2)), V(0.1f, s.Winglet, s.Tip * 0.9f), 0, 0.5f);
                foreach (float x in s.Engine2X > 0 ? new[] { s.EngineX, s.EngineX * 1.79f } : new[] { s.EngineX }) { float lead = Z(s.WingD + (x - r) * Mathf.Tan(s.Sweep * Mathf.Deg2Rad)) + s.EngineAhead, ey = s.EngineY + (x - s.EngineX) * 0.1f; k.Tube(engine, V(e * x, ey, lead), V(e * x, ey, lead - s.EngineLong * 0.8f), s.EngineR, 12, false, s.EngineR * 0.72f); k.Tube(dark, V(e * x, ey, lead - 0.12f), V(e * x, ey, lead - 0.2f), s.EngineR * 0.9f, 12); }
                k.Tube(dark, V(e * s.GearX - 0.3f, s.WheelR, -0.2f), V(e * s.GearX + 0.3f, s.WheelR, -0.2f), s.WheelR, 10); k.Box(steel, V(e * s.GearX, s.Belly * 0.8f, -0.2f), V(0.22f, s.Belly * 1.2f, 0.22f), 0, 0.5f);
                float f = s.Belly + s.Tall * 0.9f, sw = Mathf.Tan(s.FinSweep * Mathf.Deg2Rad) * (s.FinTop - f); Vector3 f0 = V(e * 0.18f * s.U, f, Z(s.FinD)), f1 = V(e * 0.1f, s.FinTop, Z(s.FinD + sw)), f2 = V(e * 0.1f, s.FinTop, Z(s.FinD + sw + s.FinTip)), f3 = V(e * 0.18f * s.U, f, Z(s.FinD + s.FinRoot)); if (e > 0) k.Face(tail, f0, f1, f2, f3, Vector2.one * 0.3f); else k.Face(tail, f0, f3, f2, f1, Vector2.one * 0.3f);
            }
            k.Box(dark, V(0, y + s.Tall * 0.2f, Z(nose * 0.36f)), V(r * 1.15f, 0.5f * s.U, 0.9f), 0, 0.5f); k.Tube(dark, V(-0.3f, s.NoseR, Z(s.NoseGear)), V(0.3f, s.NoseR, Z(s.NoseGear)), s.NoseR, 10); k.Box(steel, V(0, s.Belly * 0.7f, Z(s.NoseGear)), V(0.18f, s.Belly * 1.2f, 0.18f), 0, 0.5f);
        }
    }

    /// The jet bridge you walk down, in the plane's own space: a sloping glass tunnel from the hall to a cab that hugs the front
    /// left door, and a side door with steps down to the ramp.
    public class JetWay
    {
        public AirSpec S; public float X, Wall, Door, Low, Top, Turn; public const float Half = 0.98f, High = 2.36f, Deep = 1.05f;
        public JetWay(AirSpec s, float gap, float top, float shift) { S = s; X = -(s.Half + 3.4f + shift); Wall = s.NoseD + gap; Door = s.Z(s.Entry); Low = s.Floor; Top = top; Turn = Door + 1.1f; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        float Y(float z) => Mathf.Lerp(Low, Top, Mathf.InverseLerp(Turn, Wall, z));
        const float Out = 1.15f, Rise = 0.72f;      // the cab's far wall past the tunnel's middle; how steep the steps are
        public Vector3 Side => V(X - Out - 0.7f, Low, Door - 0.1f); float Run => Low / Rise; public Vector3 Foot => V(X - Out - 0.7f, 0, Door + 0.45f + Run + 0.5f);

        /// Where you can walk.
        public void Strips(AirCabin c)
        {
            void Add(float x0, float x1, float z0, float z1, float y0, float y1) => c.Strips.Add(new AirCabin.Strip { X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Y0 = y0, Y1 = y1 }); float w = Half - 0.32f;
            Add(X - w, X + w, Wall - 0.01f, Wall + 1.9f, Top, Top); Add(X - w, X + w, Turn - 0.01f, Wall, Low, Top); Add(X - Out + 0.3f, X + w, Door - Deep + 0.3f, Turn, Low, Low); Add(X, -(S.Half - 0.62f), Door - 0.28f, Door + 0.28f, Low, Low);
            Add(X - Out - 1.2f, X - Out + 0.4f, Door - 0.36f, Door + 0.2f, Low, Low); Add(X - Out - 1.2f, X - Out - 0.2f, Door - 0.36f, Door + 0.46f, Low, Low); Add(X - Out - 1.02f, X - Out - 0.38f, Door + 0.45f, Door + 0.45f + Run, Low, 0); Add(X - Out - 1.5f, X - Out + 0.2f, Door + 0.44f + Run, Door + 1.6f + Run, 0, 0);
            c.Spots.RemoveAll(s => s.Kind == "out"); c.Spots.Add(new AirCabin.Spot { Kind = "hall", At = V(X, Top, Wall + 0.9f), Near = 0.1f, Yaw = 0 }); c.Spots.Add(new AirCabin.Spot { Kind = "ramp", At = Foot, Near = 0.1f, Yaw = 0 });
        }
        /// Past the plane's own door.
        public bool Aboard(Vector3 me) => me.x > -(S.Half - 0.1f);

        /// The whole thing, drawn from the inside and out. clear: glass you see through.
        public void Draw(Kit k, Kit pane, Vector3 at, float yaw, string hex, Material clear)
        {
            Material M(string h, float g = 0.4f) => Shapes.Mat(Shapes.Hex(h), g); var white = M("#E9ECEE", 0.45f); var panel = M("#D5DADE", 0.4f); var steel = M("#8E969E", 0.6f); var dark = M("#2A2F35", 0.35f); var rubber = M("#3A4048", 0.12f); var trim = M(hex, 0.45f); var yellow = M("#E3B01F", 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFF6E6"));
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, P(x, y, z), V(sx, sy, sz), yaw, 0.5f, true, true);
            void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { if (clear == null) return; a = at + q * a; b = at + q * b; c = at + q * c; d = at + q * d; pane.Quad(clear, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); pane.Quad(clear, d, c, b, a, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); }
            // The tunnel: two lengths, the lower one sliding inside the upper, with a step in between.
            float joint = Mathf.Lerp(Turn, Wall, 0.46f), tilt = -Mathf.Atan2(Top - Low, Wall - Turn) * Mathf.Rad2Deg;
            foreach (var (z0, z1, h, inner) in new[] { (Turn - 0.02f, joint + 0.4f, Half, true), (joint, Wall + 0.05f, Half + 0.10f, false) })
            {
                float len = z1 - z0, mid = (z0 + z1) / 2, L = len / Mathf.Cos(tilt * Mathf.Deg2Rad), up = inner ? 0 : 0.08f; var slope = q * Quaternion.Euler(tilt, 0, 0); void T(Material m, float x, float y, float sx, float sy, float over = 0) => k.Box(m, P(x, Y(mid) + y, mid), V(sx, sy, L + over), slope, Vector2.one * 0.5f, true, true);
                T(dark, X, -0.09f - (inner ? 0 : 0.06f), h * 2 + 0.1f, 0.14f); T(rubber, X, -0.012f, h * 2 - 0.1f, 0.03f); T(yellow, X - h + 0.16f, 0.006f, 0.05f, 0.012f); T(yellow, X + h - 0.16f, 0.006f, 0.05f, 0.012f); T(white, X, High + up + 0.05f, h * 2 + 0.12f, 0.10f); foreach (int e in new[] { -1, 1 }) T(glow, X + e * (h - 0.22f), High + up - 0.012f, 0.16f, 0.02f, -0.5f);
                foreach (int e in new[] { -1, 1 })
                {
                    float x = X + e * h; T(panel, x, 0.45f, 0.08f, 0.94f); T(trim, x + e * 0.045f, 0.18f, 0.02f, 0.3f); T(trim, x - e * 0.045f, 0.90f, 0.02f, 0.06f); T(white, x, (1.86f + High + up) / 2, 0.08f, High + up - 1.86f); T(steel, x - e * 0.10f, 0.98f, 0.045f, 0.045f); T(steel, x, 1.84f, 0.10f, 0.05f);
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f)); for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(z0 + 0.05f, z1 - 0.05f, i / (float)n), y = Y(z); B(steel, x, y + High / 2, z, 0.11f, High + up, 0.07f); if (i < n) { float zb = Mathf.Lerp(z0 + 0.05f, z1 - 0.05f, (i + 1) / (float)n), yb = Y(zb); Pane(V(x, y + 0.92f, z), V(x, y + 1.84f, z), V(x, yb + 1.84f, zb), V(x, yb + 0.92f, zb)); } }
                }
            }
            { float y = Y(joint); foreach (int e in new[] { -1, 1 }) B(dark, X + e * (Half + 0.05f), y + High / 2, joint + 0.02f, 0.12f, High + 0.1f, 0.10f); B(dark, X, y + High + 0.05f, joint + 0.02f, Half * 2 + 0.2f, 0.10f, 0.10f); B(yellow, X, y + 0.012f, joint + 0.02f, Half * 2, 0.03f, 0.12f); }
            // The cab: floor, roof, glass front, the console it's driven from, and the side door left on the latch.
            float cx0 = X - Out, cx1 = -(S.Half + 0.42f), cm = (cx0 + cx1) / 2, cw = cx1 - cx0, z2 = Door - Deep, z3 = Turn, cz = (z2 + z3) / 2, cd = z3 - z2;
            B(dark, cm, Low - 0.10f, cz, cw, 0.16f, cd); B(rubber, cm, Low - 0.012f, cz, cw - 0.06f, 0.03f, cd); B(white, cm, Low + High + 0.05f, cz, cw + 0.1f, 0.10f, cd + 0.1f); B(glow, cm, Low + High - 0.012f, cz, cw - 0.8f, 0.02f, 0.2f);
            void WallX(float xa, float xb, float z) { float m = (xa + xb) / 2, w = xb - xa; if (w < 0.05f) return; B(panel, m, Low + 0.45f, z, w, 0.94f, 0.08f); B(white, m, Low + 2.1f, z, w, 0.52f, 0.08f); foreach (float x in new[] { xa + 0.04f, xb - 0.04f }) B(steel, x, Low + High / 2, z, 0.08f, High, 0.10f); Pane(V(xa, Low + 0.92f, z), V(xa, Low + 1.84f, z), V(xb, Low + 1.84f, z), V(xb, Low + 0.92f, z)); }
            WallX(cx0, cx1, z2); WallX(X + Half, cx1, z3); WallX(cx0, X - Half, z3); foreach (var (a, b) in new[] { (z2, Door - 0.52f), (Door + 0.36f, z3) }) { B(panel, cx0, Low + High / 2, (a + b) / 2, 0.08f, High, b - a); } B(white, cx0, Low + 2.2f, Door - 0.08f, 0.08f, 0.32f, 0.9f); foreach (float z in new[] { Door - 0.52f, Door + 0.36f }) B(yellow, cx0, Low + 1.03f, z, 0.10f, 2.06f, 0.05f);
            k.Box(trim, P(cx0 - 0.42f, Low + 1.02f, Door - 0.55f), V(0.84f, 2.02f, 0.05f), yaw, 0.5f, true, true); B(steel, cx0 - 0.72f, Low + 1.0f, Door - 0.50f, 0.12f, 0.04f, 0.05f);
            { float z = z2 + 0.30f, x = Mathf.Lerp(X, cx1, 0.42f); B(dark, x, Low + 0.5f, z, 0.9f, 1.0f, 0.42f); k.Box(steel, P(x, Low + 1.04f, z + 0.02f), V(0.92f, 0.05f, 0.46f), q * Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); k.Tube(dark, P(x + 0.2f, Low + 1.05f, z), P(x + 0.2f, Low + 1.22f, z + 0.03f), 0.02f, 6); for (int i = 0; i < 6; i++) k.Box(Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#3DDC97" : i % 3 == 1 ? "#F2C230" : "#FF5A4E")), P(x - 0.34f + i % 3 * 0.13f, Low + 1.075f + i / 3 * 0.02f, z - 0.08f + i / 3 * 0.12f), V(0.05f, 0.02f, 0.05f), yaw, 0.5f, true, true); B(Shapes.Glow(Shapes.Hex("#24567E")), x - 0.02f, Low + 1.5f, z2 + 0.07f, 0.5f, 0.32f, 0.03f); }
            // The black folds that close round the plane's door.
            for (int i = 0; i < 4; i++) { float x = cx1 + 0.05f + i * 0.14f, t = 0.10f - i * 0.012f, h = 2.16f - i * 0.02f, w = 0.74f - i * 0.03f; foreach (int e in new[] { -1, 1 }) B(dark, x, Low + h / 2 - 0.05f, Door + e * w, 0.12f, h, t); B(dark, x, Low + h, Door, 0.12f, t, w * 2 + t); B(dark, x, Low - 0.07f, Door, 0.12f, 0.10f, w * 2 + t); } foreach (int e in new[] { -1, 1 }) B(panel, cx1, Low + High / 2, Door + e * ((e < 0 ? Deep : z3 - Door) + 0.72f) / 2, 0.08f, High, (e < 0 ? Deep : z3 - Door) - 0.72f); B(white, cx1, Low + 2.26f, Door, 0.08f, 0.22f, 1.5f);
            // The steps to the ramp, the wheels it drives on, the column at the hall.
            float sx = cx0 - 0.7f; B(steel, sx, Low - 0.05f, Door, 1.32f, 0.07f, 0.96f); int steps = Mathf.RoundToInt(Low / 0.19f); for (int i = 0; i < steps; i++) { float t = (i + 0.5f) / steps; B(steel, sx, Low * (1 - t) - 0.04f, Door + 0.45f + Run * t, 0.82f, 0.05f, 0.29f); } var down = Quaternion.LookRotation(V(0, -Low, Run)); foreach (int e in new[] { -1, 1 }) { k.Box(steel, P(sx + e * 0.45f, Low / 2 - 0.08f, Door + 0.45f + Run / 2), V(0.05f, 0.24f, Mathf.Sqrt(Low * Low + Run * Run)), q * down, Vector2.one, true, true); k.Tube(yellow, P(sx + e * 0.45f, Low + 1, Door + 0.45f), P(sx + e * 0.45f, 1, Door + 0.45f + Run), 0.025f, 6); foreach (float t in new[] { 0f, 0.33f, 0.66f, 1f }) k.Tube(yellow, P(sx + e * 0.45f, Low * (1 - t), Door + 0.45f + Run * t), P(sx + e * 0.45f, Low * (1 - t) + 1, Door + 0.45f + Run * t), 0.02f, 5, false); } k.Tube(yellow, P(sx - 0.62f, Low + 1, Door - 0.46f), P(sx - 0.62f, Low + 1, Door + 0.45f), 0.025f, 6); foreach (float z in new[] { Door - 0.46f, Door + 0.45f }) k.Tube(yellow, P(sx - 0.62f, Low, z), P(sx - 0.62f, Low + 1, z), 0.02f, 5, false); k.Tube(yellow, P(sx - 0.62f, Low + 1, Door + 0.45f), P(sx - 0.45f, Low + 1, Door + 0.45f), 0.02f, 5);
            { float z = Mathf.Lerp(Turn, Wall, 0.3f), y = Y(z) - 0.2f; foreach (int e in new[] { -1, 1 }) { float x = X + e * 1.3f; B(steel, x, y / 2 + 0.35f, z, 0.32f, y - 0.4f, 0.32f); B(yellow, x, 0.95f, z, 0.42f, 0.24f, 1.0f); foreach (float w in new[] { -0.42f, 0.42f }) k.Tube(dark, P(x - 0.2f, 0.44f, z + w), P(x + 0.2f, 0.44f, z + w), 0.43f, 14); } B(steel, X, y - 0.06f, z, 3.0f, 0.3f, 0.42f); } k.Cyl(steel, P(X, 0, Wall - 0.9f), 0.5f, Top - 0.25f, 14, false);
        }
    }
}
