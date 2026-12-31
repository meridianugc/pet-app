using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The outside of a real airport, piece by piece: hangars you can walk into, a fire station, stands with a plane being
    /// turned round, a fuel farm, the terminal's front hall behind clear glass, jet bridges, the control tower, the gear
    /// beside a runway. Whoever builds with it says what blocks you (Solid), what planes hit (Top), and how signs go up.
    /// Everything goes up in sections, so what's far off or behind you isn't drawn.
    public partial class AirYard
    {
        public Transform Root;
        public Action<float, float, float, float> Solid = (a, b, c, d) => { };                      // x0, z0, x1, z1
        public Action<float, float, float, float, float, float> Top = (a, b, c, d, e, f) => { };    // the same, then low and high
        public Action<Vector3, float, string, string, float, float> Sign = (a, b, c, d, e, f) => { };
        /// A lamp mast that can be knocked down, its light facing along the yaw.
        public Action<Vector3, float> Mast = (a, b) => { };
        public Material Clear;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine);
        static Material G(string hex) => Shapes.Glow(Shapes.Hex(hex));
        static Material T(string kind, string hex) => Surf.Get(kind, hex, 1);

        static readonly string[] Boxes = { "#B08A5B", "#8E9CA8", "#A47B4F", "#C9CED3", "#2D5F8A", "#B8322A" };
        Kit New(bool chart = false) => new Kit { Chart = chart };
        void Up(Kit k, string name, bool shadows = true) => k.Build(Root, name, shadows, true);

        // ---------- Small helpers ----------

        /// A flat patch of paint or pavement.
        static void Flat(Kit k, Material m, float x0, float z0, float x1, float z1, float y) => k.Ground(m, Rect.MinMaxRect(x0, z0, x1, z1), y);
        /// A wall face seen from both sides.
        static void Both(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Face(m, a, b, c, d, Vector2.one * 0.5f); k.Face(m, d, c, b, a, Vector2.one * 0.5f); }

        /// What blocks you where a machine stands: its half width and its length along the yaw (a multiple of 90).
        void Block(Vector3 at, float yaw, float half, float back, float front, float high)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 a = at + q * V(-half, 0, back), b = at + q * V(half, 0, front); float x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), z0 = Mathf.Min(a.z, b.z), z1 = Mathf.Max(a.z, b.z);
            Solid(x0, z0, x1, z1); Top(x0, z0, x1, z1, 0, high);
        }

        /// A plane that stands here: you walk under its wings, and bump into its body, engines and wheels.
        public Transform Plane(string name, Vector3 at, float yaw, AirSpec s, Jet.Livery paint)
        {
            float body = 0.58f * s.Half, nose = s.Z(1.5f), tail = s.Z(s.Length - s.TailLen * 0.68f), lead = s.EngineFront(s.EngineX); var q = Quaternion.Euler(0, yaw, 0);
            Block(at, yaw, body, tail, nose, s.Belly + s.Tall); foreach (int e in new[] { -1, 1 }) { Block(at + q * V(e * s.EngineX, 0, 0), yaw, s.EngineR, lead - s.EngineLong, lead, s.EngineY + s.EngineR); Block(at + q * V(e * s.GearX, 0, 0), yaw, 0.55f, -0.55f, 0.55f, 2); }
            void Air(float half, float back, float front, float low, float high) { Vector3 a = at + q * V(-half, 0, back), b = at + q * V(half, 0, front); Top(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z), low, high); }
            Air(s.Span, -6, 4, 1.8f, 4); Air(s.TailSpan, s.Z(s.Length), s.Z(s.TailD), 4, 6); Air(0.4f, s.Z(s.Length), s.Z(s.FinD), 4, s.FinTop);
            return Airframe.Parked(Root, name, at, yaw, s, paint);
        }

        static Material flood;
        /// Three floodlights on a tall mast. They come on after dark.
        public static void Flood(Transform root, Vector3 at, float yaw, List<Renderer> glows)
        {
            if (flood == null) { flood = new Material(Resources.Load<Material>("PocketPet/Particle")); var c = Shapes.Hex("#FFE2B0"); c.a = 0.34f; Shapes.SetColor(flood, c); }
            PocketPet.Pole.Stand(root, "field mast", at, Quaternion.Euler(0, yaw, 0), 16.4f, Vector3.forward, glows, (post, bulb, glare) =>
            {
                var steel = M("#8E969E", 0.55f); var dark = M("#2E3338", 0.4f); post.Cyl(steel, Vector3.zero, 0.26f, 16, 10, true, 0.5f, 0.13f); post.Cyl(dark, Vector3.zero, 0.4f, 0.35f, 10); post.Box(dark, V(0, 15.9f, 0.2f), V(3.6f, 0.14f, 0.14f), 0, 0.5f, true, true); post.Box(steel, V(0, 1.4f, -0.3f), V(0.4f, 0.7f, 0.25f), 0, 0.5f, true, true);
                foreach (float x in new[] { -1.4f, 0, 1.4f }) { var q = Quaternion.Euler(40, 0, 0); post.Box(dark, V(x, 16.1f, 0.4f), V(0.95f, 0.75f, 0.3f), q, Vector2.one, true, true); bulb.Box(G("#FFF3D6"), V(x, 16.1f, 0.4f) + q * V(0, 0, 0.16f), V(0.82f, 0.62f, 0.03f), q, Vector2.one, true, true); }
                const float r = 21; var p = V(0, 0.1f, 17); glare.Quad(flood, p + V(-r, 0, -r), p + V(-r, 0, r), p + V(r, 0, r), p + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            });
        }

        // ---------- The ramp ----------

        /// Concrete in big slabs, with the joints between them, oil and rubber on it.
        public void Ramp(float x0, float z0, float x1, float z1, int seed, float y = 0.013f)
        {
            var rng = new System.Random(seed); var joint = M("#8D8A82", 0.1f); var oil = M("#6F6C66", 0.45f); var pale = M("#D6D2C8", 0.1f); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (float a = z0; a < z1 - 0.1f; a += 90)
            {
                float b = Mathf.Min(a + 90, z1); var k = New(); Flat(k, Look.Concrete(0.35f), x0, a, x1, b, y);
                for (float z = Mathf.Ceil(a / 7.5f) * 7.5f; z < b; z += 7.5f) Flat(k, joint, x0, z - 0.03f, x1, z + 0.03f, y + 0.003f);
                for (float x = Mathf.Ceil(x0 / 7.5f) * 7.5f; x < x1; x += 7.5f) Flat(k, joint, x - 0.03f, a, x + 0.03f, b, y + 0.003f);
                // Mended slabs a shade lighter, and dark drips.
                for (int i = 0; i < (x1 - x0) * (b - a) / 900; i++) { float x = Mathf.Floor(R(x0, x1 - 8) / 7.5f + 1) * 7.5f, z = Mathf.Floor(R(a, b - 8) / 7.5f + 1) * 7.5f; if (x + 7.5f < x1 && z + 7.5f < b) Flat(k, pale, x + 0.05f, z + 0.05f, x + 7.45f, z + 7.45f, y + 0.002f); }
                for (int i = 0; i < (x1 - x0) * (b - a) / 260; i++) k.Disc(oil, V(R(x0 + 1, x1 - 1), y + 0.005f, R(a + 1, b - 1)), R(0.12f, 0.55f), 9);
                Up(k, "Ramp", false);
            }
        }

        /// The paint of one stand: the yellow line you follow in, where to stop, the red box vehicles keep out of, the number.
        /// nose is where the plane's nose stops; it faces west.
        public void StandPaint(Kit k, float nose, float z, float into, string number)
        {
            var yellow = M("#E8B931", 0.3f); var red = M("#B8322A", 0.3f); var white = M("#F2F2EC", 0.3f); const float y = 0.021f;
            Flat(k, yellow, nose - 1, z - 0.13f, into, z + 0.13f, y); foreach (float x in new[] { nose + 4, nose + 6.2f }) Flat(k, yellow, x - 0.12f, z - 2.4f, x + 0.12f, z + 2.4f, y);
            foreach (int e in new[] { -1, 1 }) { Flat(k, red, nose - 2.5f, z + e * 18.6f - 0.09f, nose + 41, z + e * 18.6f + 0.09f, y); for (float x = nose + 10; x < nose + 36; x += 3) Flat(k, white, x, z + e * 17.7f - 0.07f, x + 1.5f, z + e * 17.7f + 0.07f, y); }
            Flat(k, red, nose - 2.6f, z - 18.7f, nose - 2.4f, z + 18.7f, y); for (float q = -17; q < 17.5f; q += 1.6f) { if (Mathf.Abs(q) < 2.6f) continue; Vector3 a = V(nose - 2.5f, y, z + q), b = a + V(-1.3f, 0, 1.2f); var o = V(0, 0, 0.12f); k.Quad(red, a, b, b + o, a + o, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); }
            // A little board on a post says which stand it is.
            var dark = M("#2E3338", 0.5f); var at = V(nose - 3.2f, 0, z + 3.2f); k.Cyl(dark, at, 0.06f, 2.0f, 8); k.Box(dark, at + V(0, 2.3f, 0), V(0.12f, 0.9f, 1.2f), 0, 0.5f, true, true); Sign(at + V(0.08f, 2.3f, 0), 90, number, "#15171A", 1.05f, 0.75f); Solid(at.x - 0.1f, at.z - 0.6f, at.x + 0.1f, at.z + 0.6f);
        }

        /// Everything round a plane that's being got ready: tug, stairs, bags, fuel, food, power. Nose at 'nose', facing west.
        /// bridge: it's at a jet bridge, so no stairs.
        public void Turnround(float nose, float z, int seed, string color, bool bridge, bool fuel = true, bool food = true, AirSpec s = null, bool moving = false)
        {
            // Another plane than the narrow one everything was measured on: further out beside a wider body, along to its own doors and wheels.
            var k = New(true); s ??= AirSpec.Medium; float wheels = nose + s.NoseD, wide = Mathf.Max(0, s.Half - 1.98f), hold = s.Holds.Length > 0 ? s.Holds[0] : 9.6f, aft = s.Doors.Length > 1 ? s.Doors[s.Doors.Length - 1] : 0; if (aft < s.WingD + s.Root) food = false;
            void P(float x, float dz, float yaw, float half, float back, float front, float high, Action<Vector3> put) { var at = V(x, 0, z + dz); put(at); Block(at, yaw, half, back, front, high); }
            // Loading bags on its right side.
            P(nose + hold, 5.7f + wide, 180, 1.0f, -3.4f, 2.8f, 1.8f, at => RampGear.BeltLoader(k, at, 180, s.Belly + 0.45f, !moving)); P(nose + hold - 2.2f, 11.6f + wide, 270, 0.75f, -7.9f, 1.4f, 2, at => RampGear.BagTrain(k, at, 270, 2, seed));
            if (food) P(nose + aft, 5.6f + wide, 180, 1.25f, -4.1f, 3.7f, 4.8f, at => RampGear.Catering(k, at, 180, color, s.Floor - 1.155f));
            if (!bridge) P(nose + 5.35f, -5.0f, 0, 1.0f, -3.5f, 2.1f, 3.6f, at => RampGear.Stairs(k, at, 0, 2.6f, color));
            if (fuel) P(nose + s.WingD - 0.5f + (s.Span * 0.74f - 13.2f) * 0.35f, -s.Span * 0.74f, 0, 1.3f, -5.2f, 5.0f, 3.3f, at => RampGear.Fuel(k, at, 0, "#C4291F", "JET A", Root));
            P(nose + 1.6f, 5.2f + wide, 0, 0.8f, -1.4f, 1.4f, 1.7f, at => RampGear.Power(k, at, 0, V(nose + 3.0f, 1.45f, z + 0.5f)));
            if (!bridge) P(nose - 3.6f, 0, 90, 1.35f, -3.2f, 3.2f, 2.2f, at => RampGear.Pushback(k, at, 90)); 
            foreach (int e in new[] { -1, 1 }) { RampGear.Chocks(k, V(wheels, 0, z + e * s.GearX), 90, s.WheelR); RampGear.Cone(k, V(wheels + 4.2f, 0, z + e * (s.Span - 0.3f))); RampGear.Cone(k, V(wheels - 5.6f, 0, z + e * 6.6f)); } RampGear.Chocks(k, V(nose + 4, 0, z), 90, 0.34f); RampGear.Cone(k, V(nose + s.Length + 1.5f, 0, z));
            Up(k, "Turnround");
        }

        // ---------- Hangars ----------

        /// A big arched hangar, open to the east so you walk or taxi straight in. x0 is its back wall.
        public void Hangar(float x0, float z0, float x1, float z1, string name, string hex, bool line)
        {
            float half = (z1 - z0) / 2, cz = (z0 + z1) / 2, w = x1 - x0; const float Eave = 10, Rise = 9, Door = 14; const int N = 16; float side = 4;
            var skin = T("corrugated", "#C9CED3"); var roof = T("corrugated", "#AEB4BA"); var lining = M("#E3E6E8", 0.2f); var steel = M("#7E8890", 0.45f); var dark = M("#2A2F35", 0.4f); var trim = M(hex, 0.4f); var yellow = M("#E3B01F", 0.35f); var red = M("#B8322A", 0.45f); var white = M("#EEF0F2", 0.4f); var lamp = G("#FFF6E2"); var plinth = T("concrete", "#A9A59C");
            Vector2 Arc(float t, float off = 0) { float a = t * Mathf.PI; return new Vector2(cz - Mathf.Cos(a) * (half + off), Eave + Mathf.Sin(a) * (Rise + off)); }
            // The shell: arched roof, lined inside, ribs outside, straight walls below it.
            var k = New(); float run = 0; for (int i = 0; i < N; i++)
            {
                Vector2 a = Arc(i / (float)N), b = Arc((i + 1f) / N), c = Arc(i / (float)N, -0.4f), d = Arc((i + 1f) / N, -0.4f); float l = (b - a).magnitude, e0 = x0 - 0.5f, e1 = x1 + 1.2f; Vector2 U(float x, float s) => new Vector2(s, x) * 0.5f;
                k.Quad(roof, V(e0, a.y, a.x), V(e0, b.y, b.x), V(e1, b.y, b.x), V(e1, a.y, a.x), U(e0, run), U(e0, run + l), U(e1, run + l), U(e1, run)); k.Quad(lining, V(e0, c.y, c.x), V(e1, c.y, c.x), V(e1, d.y, d.x), V(e0, d.y, d.x), U(e0, 0), U(e1, 0), U(e1, l), U(e0, l));
                foreach (float x in new[] { e0, e1 }) Both(k, trim, V(x, c.y, c.x), V(x, a.y, a.x), V(x, b.y, b.x), V(x, d.y, d.x)); run += l;
                // The ends under the arch: the back wall whole, the front one over the doors and beside them.
                Both(k, skin, V(x0, Eave, a.x), V(x0, a.y, a.x), V(x0, b.y, b.x), V(x0, Eave, b.x)); if (Mathf.Max(a.y, b.y) > Door) Both(k, skin, V(x1, Door, a.x), V(x1, Mathf.Max(a.y, Door), a.x), V(x1, Mathf.Max(b.y, Door), b.x), V(x1, Door, b.x));
            }
            k.Box(skin, V(x0, Eave / 2, cz), V(0.3f, Eave, half * 2)); foreach (int e in new[] { -1, 1 }) { float z = cz + e * half; k.Box(skin, V((x0 + x1) / 2, Eave / 2, z), V(w, Eave, 0.3f)); k.Box(plinth, V((x0 + x1) / 2, 0.4f, z), V(w + 0.2f, 0.8f, 0.44f)); k.Box(trim, V((x0 + x1) / 2, Eave - 0.2f, z + e * 0.3f), V(w + 1.4f, 0.4f, 0.5f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) k.Cyl(dark, V(x0 + w * (i + 0.5f) / 5, 0, z + e * 0.26f), 0.09f, Eave - 0.3f, 8, false); }
            k.Box(plinth, V(x0, 0.4f, cz), V(0.44f, 0.8f, half * 2 + 0.2f)); k.Box(dark, V(x1, Door + 0.1f, cz), V(0.9f, 0.7f, half * 1.8f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(lining, V((x0 + x1) / 2, Eave + 0.1f, cz + e * (half - 0.3f)), V(w, 0.9f, 0.5f), 0, 0.5f, true, true);
            // The doors, rolled back: three tall leaves each side, one behind the other, a strip of windows in each.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float z = cz + e * (half - side / 2 - 0.2f), x = x1 - 0.35f + i * 0.32f, h = i == 2 ? 11.2f : 11.6f; k.Box(i == 1 ? skin : white, V(x, h / 2 + 0.1f, z), V(0.2f, h, side - 0.2f)); if (i < 2) continue; k.Box(M("#33475A", 0.9f), V(x + 0.11f, 4.2f, z), V(0.03f, 1.3f, side - 0.9f)); for (float y = 1.4f; y < 11; y += 1.9f) k.Box(steel, V(x + 0.12f, y, z), V(0.06f, 0.1f, side - 0.3f)); k.Box(trim, V(x + 0.12f, 9.8f, z), V(0.05f, 1.5f, side - 0.3f)); }
            Up(k, "Hangar shell");
            Sign(V(x1 + 0.5f, 16.1f, cz), 90, name, hex, 17, 2.2f); 
            Solid(x0 - 0.2f, z0 - 0.2f, x0 + 0.2f, z1 + 0.2f); Solid(x0, z0 - 0.2f, x1, z0 + 0.2f); Solid(x0, z1 - 0.2f, x1, z1 + 0.2f); foreach (int e in new[] { -1, 1 }) Solid(x1 - 0.5f, e < 0 ? z0 : z1 - side - 0.1f, x1 + 0.45f, e < 0 ? z0 + side + 0.1f : z1);
            Top(x0 - 0.4f, z0, x0 + 0.4f, z1, 0, Eave); Top(x0, z0 - 0.4f, x1, z0 + 0.4f, 0, Eave); Top(x0, z1 - 0.4f, x1, z1 + 0.4f, 0, Eave); Top(x0, cz - half * 0.85f, x1 + 1, cz + half * 0.85f, 14.5f, Eave + Rise); foreach (int e in new[] { -1, 1 }) Top(x0, e < 0 ? z0 : z1 - side, x1, e < 0 ? z0 + side : z1, 11.5f, 16);

            // Inside: arched steel trusses, rows of lamps, a yellow crane that runs along the roof.
            k = New(true); for (int i = 0; i <= 6; i++)
            {
                float x = Mathf.Lerp(x0 + 0.5f, x1 - 0.8f, i / 6f); Vector3 Q(int n, float off) { var p = Arc(n / 12f, off); return V(x, p.y, p.x); }
                for (int n = 0; n < 12; n++) { k.Tube(steel, Q(n, -0.55f), Q(n + 1, -0.55f), 0.09f, 5, false); k.Tube(steel, Q(n, -1.5f), Q(n + 1, -1.5f), 0.09f, 5, false); k.Tube(steel, Q(n, n % 2 == 0 ? -0.55f : -1.5f), Q(n + 1, n % 2 == 0 ? -1.5f : -0.55f), 0.05f, 4, false); }
                foreach (int e in new[] { -1, 1 }) k.Box(steel, V(x, Eave / 2, cz + e * (half - 0.5f)), V(0.3f, Eave, 0.55f));
            }
            for (int i = 0; i < 5; i++) foreach (float t in new[] { 0.3f, 0.5f, 0.7f }) { var p = Arc(t, -1.9f); var at = V(x0 + w * (i + 0.6f) / 5.2f, p.y, p.x); k.Box(dark, at, V(1.5f, 0.16f, 0.6f)); k.Box(lamp, at - V(0, 0.1f, 0), V(1.4f, 0.05f, 0.5f), 0, 0.5f, false, true); }
            { float y = 14.9f, x = x0 + 9; k.Box(yellow, V(x, y, cz), V(0.6f, 0.8f, half * 1.5f), 0, 0.5f, true, true); k.Box(dark, V(x, y - 0.6f, cz + 7), V(0.9f, 0.5f, 1.3f), 0, 0.5f, true, true); k.Tube(dark, V(x, y - 0.8f, cz + 7), V(x, 8.4f, cz + 7), 0.03f, 5, false); k.Box(yellow, V(x, 8.2f, cz + 7), V(0.4f, 0.5f, 0.4f), 0, 0.5f, true, true); }
            Up(k, "Hangar frame", false);

            // The floor: sealed and shiny, a green walkway round the edge, the plane's yellow line.
            k = New(); Flat(k, M("#B4BDBE", 0.72f), x0, z0, x1 + 0.6f, z1, 0.02f); var green = M("#3E8E5A", 0.5f); foreach (int e in new[] { -1, 1 }) { float z = cz + e * (half - 5); Flat(k, green, x0 + 4, z - 0.6f, x1, z + 0.6f, 0.024f); foreach (float o in new[] { -0.68f, 0.68f }) Flat(k, white, x0 + 4, z + o - 0.05f, x1, z + o + 0.05f, 0.025f); } Flat(k, green, x0 + 4, z0 + 5.6f, x0 + 5.2f, z1 - 5.6f, 0.024f); Flat(k, yellow, x0 + 6, cz - 0.09f, x1 + 0.6f, cz + 0.09f, 0.026f); Up(k, "Hangar floor", false);

            // The back wall: racks of parts, benches, red tool chests, a glass office for the shift lead.
            k = New(true); var rng = new System.Random((int)z0); var wood = M("#A47B4F", 0.2f); float bx = x0 + 1.2f;
            for (int r = 0; r < 4; r++)
            {
                float z = z0 + 9 + r * 5.6f; foreach (float dz in new[] { -2.6f, 2.6f }) foreach (float dx in new[] { -0.5f, 0.5f }) k.Box(M("#2D5F8A", 0.4f), V(bx + dx, 2.6f, z + dz), V(0.1f, 5.2f, 0.1f)); for (int l = 0; l < 4; l++) { float y = 0.3f + l * 1.5f; foreach (float dx in new[] { -0.5f, 0.5f }) k.Box(M("#E0702A", 0.4f), V(bx + dx, y, z), V(0.07f, 0.14f, 5.2f), 0, 0.5f, true, true); k.Box(steel, V(bx, y + 0.08f, z), V(1.0f, 0.03f, 5.1f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) { if (rng.Next(6) == 0) continue; float h = 0.45f + (float)rng.NextDouble() * 0.75f; k.Box(M(Boxes[rng.Next(Boxes.Length)], 0.15f), V(bx, y + 0.1f + h / 2, z - 1.95f + i * 1.3f), V(0.85f, h, 1.05f)); } }
                Solid(x0, z - 2.7f, bx + 0.6f, z + 2.7f);
            }
            {
                // Benches with a peg wall, and the tool chests.
                float z = z1 - 14; k.Box(wood, V(bx, 0.95f, z), V(1.0f, 0.1f, 8)); for (int i = 0; i < 5; i++) foreach (float dx in new[] { -0.4f, 0.4f }) k.Box(dark, V(bx + dx, 0.46f, z - 3.8f + i * 1.9f), V(0.08f, 0.9f, 0.08f)); k.Box(M("#C9A877", 0.15f), V(x0 + 0.24f, 2.1f, z), V(0.06f, 1.7f, 7.8f)); for (int i = 0; i < 24; i++) { float l = 0.22f + (float)rng.NextDouble() * 0.5f; k.Box(i % 3 == 0 ? red : i % 3 == 1 ? yellow : dark, V(x0 + 0.31f, 2.7f - l / 2, z - 3.6f + i * 0.31f), V(0.05f, l, 0.07f)); } k.Box(lamp, V(x0 + 0.5f, 3.2f, z), V(0.12f, 0.08f, 7), 0, 0.5f, true, true);
                k.Box(dark, V(bx + 0.2f, 1.12f, z + 3), V(0.4f, 0.24f, 0.24f)); k.Box(red, V(bx, 1.1f, z), V(0.35f, 0.2f, 0.6f)); k.Box(white, V(bx, 1.14f, z - 2.4f), V(0.5f, 0.28f, 0.7f)); Solid(x0, z - 4, bx + 0.55f, z + 4);
                for (int i = 0; i < 3; i++) { var at = V(x0 + 7.4f + i * 9, 0, z1 - 1.2f); k.Box(red, at + V(0, 0.75f, 0), V(1.7f, 1.2f, 0.75f)); k.Box(dark, at + V(0, 0.08f, 0), V(1.6f, 0.14f, 0.65f)); for (int d = 0; d < 6; d++) k.Box(steel, at + V(0, 0.28f + d * 0.19f, -0.385f), V(1.5f, 0.03f, 0.03f)); Solid(at.x - 0.9f, at.z - 0.42f, at.x + 0.9f, z1); }
            }
            {
                // The office: half wall, windows, a desk with two screens, a board with the week's jobs.
                float ox = x0 + 0.2f, oz = z1 - 8.6f; k.Box(white, V(ox + 3, 0.55f, oz), V(6, 1.1f, 0.14f)); k.Box(white, V(ox + 6, 0.55f, oz + 2.0f), V(0.14f, 1.1f, 4)); k.Box(white, V(ox + 3, 3.05f, oz + 4), V(6.4f, 0.2f, 8.4f), 0, 0.5f, true, true); foreach (float dx in new[] { 0.1f, 3, 6 }) k.Box(dark, V(ox + dx, 2.0f, oz), V(0.08f, 1.9f, 0.1f)); foreach (float dz in new[] { 2, 4 }) k.Box(dark, V(ox + 6, 2.0f, oz + dz), V(0.1f, 1.9f, 0.08f));
                k.Box(wood, V(ox + 2.6f, 0.75f, oz + 1.2f), V(2.4f, 0.06f, 1.0f)); foreach (float dx in new[] { -1.1f, 1.1f }) k.Box(dark, V(ox + 2.6f + dx, 0.36f, oz + 1.2f), V(0.06f, 0.72f, 0.9f)); foreach (float dx in new[] { -0.45f, 0.45f }) { k.Box(dark, V(ox + 2.6f + dx, 1.12f, oz + 0.95f), V(0.8f, 0.48f, 0.05f)); k.Box(G("#5FA8E8"), V(ox + 2.6f + dx, 1.12f, oz + 0.98f), V(0.74f, 0.42f, 0.02f)); } k.Box(lamp, V(ox + 3, 2.93f, oz + 3), V(1.4f, 0.03f, 0.5f), 0, 0.5f, false, true); k.Box(white, V(x0 + 0.25f, 1.9f, oz + 4.4f), V(0.06f, 1.4f, 3)); for (int r = 0; r < 5; r++) for (int c = 0; c < 6; c++) if (rng.Next(3) > 0) k.Box(c == 0 ? dark : c % 3 == 0 ? red : c % 3 == 1 ? green : yellow, V(x0 + 0.29f, 2.45f - r * 0.25f, oz + 3.2f + c * 0.46f), V(0.02f, 0.14f, 0.34f));
                Solid(ox, oz - 0.1f, ox + 6.1f, oz + 0.1f); Solid(ox + 5.9f, oz, ox + 6.1f, oz + 4); Solid(ox + 1.4f, oz + 0.7f, ox + 3.8f, oz + 1.7f);
            }
            {
                // A jet engine on its yellow stand, a rack of wheels, jacks, a ladder on wheels.
                var at = V(x0 + 12, 0, z0 + 3); foreach (float dx in new[] { -1.3f, 1.3f }) { foreach (int e in new[] { -1, 1 }) { k.Tube(yellow, at + V(dx, 0.12f, e * 1.2f), at + V(dx, 1.5f, e * 0.9f), 0.07f, 6); k.Tube(dark, at + V(dx - 0.08f, 0.14f, e * 1.2f), at + V(dx + 0.08f, 0.14f, e * 1.2f), 0.14f, 10); } k.Tube(yellow, at + V(dx, 0.3f, -1.2f), at + V(dx, 0.3f, 1.2f), 0.06f, 6); } foreach (int e in new[] { -1, 1 }) k.Tube(yellow, at + V(-1.3f, 0.3f, e * 1.2f), at + V(1.3f, 0.3f, e * 1.2f), 0.06f, 6);
                var chrome = M("#C9CED4", 0.8f); var ey = V(0, 1.75f, 0); k.Tube(chrome, at + ey + V(-1.9f, 0, 0), at + ey + V(-0.9f, 0, 0), 0.98f, 20, false); k.Tube(dark, at + ey + V(-1.7f, 0, 0), at + ey + V(-1.6f, 0, 0), 0.94f, 20); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Tube(steel, at + ey + V(-1.75f, 0, 0), at + ey + V(-1.75f, Mathf.Sin(a) * 0.9f, Mathf.Cos(a) * 0.9f), 0.05f, 4, false); } k.Tube(steel, at + ey + V(-0.9f, 0, 0), at + ey + V(0.8f, 0, 0), 0.62f, 16, true, 0.5f); k.Tube(chrome, at + ey + V(0.8f, 0, 0), at + ey + V(1.9f, 0, 0), 0.5f, 16, true, 0.36f); for (int i = 0; i < 9; i++) { float a = i * 0.7f; k.Tube(i % 2 == 0 ? red : yellow, at + ey + V(-0.8f, Mathf.Sin(a) * 0.64f, Mathf.Cos(a) * 0.64f), at + ey + V(0.7f, Mathf.Sin(a + 0.4f) * 0.56f, Mathf.Cos(a + 0.4f) * 0.56f), 0.03f, 5, false); } Solid(at.x - 1.9f, at.z - 1.3f, at.x + 1.9f, at.z + 1.3f);
                for (int i = 0; i < 5; i++) { float x = x0 + 18 + i * 0.95f; k.Tube(M("#17181A", 0.2f), V(x, 0.58f, z0 + 1.0f), V(x, 0.58f, z0 + 1.4f), 0.56f, 18); k.Tube(chrome, V(x, 0.58f, z0 + 0.98f), V(x, 0.58f, z0 + 1.42f), 0.28f, 14); } Solid(x0 + 17.4f, z0, x0 + 22.4f, z0 + 1.45f);
                foreach (float x in new[] { x0 + 26, x0 + 28.4f }) { var j = V(x, 0, z0 + 2.0f); for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2 / 3; k.Tube(yellow, j + V(Mathf.Sin(a) * 0.8f, 0.08f, Mathf.Cos(a) * 0.8f), j + V(0, 1.4f, 0), 0.05f, 6); } k.Cyl(chrome, j, 0.12f, 1.9f, 10); k.Cyl(yellow, j, 0.2f, 1.3f, 10); Solid(x - 0.7f, z0 + 1.3f, x + 0.7f, z0 + 2.7f); }
                for (int i = 0; i < 6; i++) { var d = V(x0 + 33 + i % 3 * 0.75f, 0, z0 + 0.95f + i / 3 * 0.75f); k.Cyl(i % 3 == 0 ? yellow : i % 3 == 1 ? M("#2D5F8A", 0.4f) : red, d, 0.3f, 0.9f, 14); foreach (float y in new[] { 0.28f, 0.6f }) k.Cyl(dark, d + V(0, y, 0), 0.31f, 0.03f, 14, false); } Solid(x0 + 32.6f, z0, x0 + 34.9f, z0 + 2.1f);
            }
            Up(k, "Hangar workshop"); Sign(V(x0 + 0.3f, 9.4f, cz), 90, line ? "EASTGATE LINE MAINTENANCE" : "YOUR FLEET STARTS HERE", hex, 22, 1.3f);
            if (line)
            {
                // Work platforms round the plane that's in.
                k = New(true); foreach (var (x, z, yaw, h) in new[] { (x0 + 17.0f, cz - 8.2f, 0f, 1.6f), (x0 + 38.0f, cz + 4.4f, 180f, 4.2f), (x0 + 8.6f, cz + 4.3f, 180f, 2.6f) }) { RampGear.WorkStand(k, V(x, 0, z), yaw, h); Block(V(x, 0, z), yaw, 1.15f, -0.85f - h * 0.7f, 0.85f, h + 1); } RampGear.Power(k, V(x0 + 9, 0, cz - 5.5f), 0, V(x0 + 9, 1.4f, cz - 0.6f)); Block(V(x0 + 9, 0, cz - 5.5f), 0, 0.8f, -1.4f, 1.4f, 1.7f); Up(k, "Work platforms");
            }
            foreach (int e in new[] { -1, 1 }) Sign(V(x1 - w / 2, 7.4f, cz + e * (half + 0.2f)), e > 0 ? 0 : 180, name, hex, 14, 1.8f);
        }

        // ---------- The fire station ----------

        public void FireStation(float x0, float z0, float x1, float z1)
        {
            var brick = T("brick", "#A8553F"); var white = M("#EEF0F2", 0.35f); var dark = M("#2A2F35", 0.4f); var red = M("#B8322A", 0.5f); var glass = M("#33475A", 0.9f); var lamp = G("#FFF6E2"); var conc = T("concrete", "#C9C5BA"); float cz = (z0 + z1) / 2, d = z1 - z0, mid = x0 + 12, bay = d / 3; const float H = 7.2f;
            var k = New(); k.Box(brick, V((x0 + mid) / 2, H / 2, cz), V(mid - x0, H, d)); foreach (int e in new[] { -1, 1 }) k.Box(brick, V((mid + x1) / 2, H / 2, cz + e * (d / 2 - 0.2f)), V(x1 - mid, H, 0.4f)); k.Box(white, V((x0 + x1) / 2, H + 0.2f, cz), V(x1 - x0 + 0.8f, 0.5f, d + 0.8f), 0, 0.5f, true, true); k.Box(red, V(x1 + 0.1f, 6.4f, cz), V(0.5f, 1.4f, d), 0, 0.5f, true, true);
            Flat(k, M("#A7ACAE", 0.6f), mid, z0, x1, z1, 0.02f); Flat(k, conc, x1, z0, 1684, z1, 0.0135f);
            for (int i = 0; i <= 3; i++) { float z = z0 + bay * i; if (i > 0 && i < 3) { k.Box(brick, V(x1 - 0.3f, 2.9f, z), V(0.7f, 5.8f, 1.0f)); Solid(x1 - 0.7f, z - 0.5f, x1 + 0.1f, z + 0.5f); } }
            for (int i = 0; i < 3; i++)
            {
                // The door rolled up over each bay, tail pipes and lockers behind, a red number, a lane out.
                float z = z0 + bay * (i + 0.5f); k.Tube(white, V(x1 - 0.6f, 5.5f, z - bay / 2 + 0.7f), V(x1 - 0.6f, 5.5f, z + bay / 2 - 0.7f), 0.35f, 12); k.Box(lamp, V(x1 - 7, 6.85f, z), V(8, 0.05f, 0.4f), 0, 0.5f, false, true); Sign(V(x1 + 0.4f, 6.4f, z), 90, "BAY " + (i + 1), "#B8322A", 2.6f, 0.8f);
                for (int j = 0; j < 7; j++) { k.Box(j % 2 == 0 ? red : dark, V(mid + 0.3f, 1.0f, z - 3 + j * 1.0f), V(0.5f, 1.9f, 0.9f)); k.Box(M("#D8C27A", 0.2f), V(mid + 0.58f, 1.2f, z - 3 + j * 1.0f), V(0.08f, 0.9f, 0.5f)); } foreach (int e in new[] { -1, 1 }) Flat(k, M("#E3B01F"), mid + 2, z + e * 2.4f - 0.08f, x1 + 14, z + e * 2.4f + 0.08f, 0.023f);
            }
            // The crew's end: two rows of windows, a door, the drying tower for hoses, a flagpole and a bench.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) foreach (float y in new[] { 1.9f, 5.0f }) { var at = V(x0 + 2.2f + i * 3.7f, y, cz + e * (d / 2 + 0.02f)); k.Box(white, at, V(2.1f, 1.6f, 0.08f)); k.Box(glass, at + V(0, 0, e * 0.03f), V(1.8f, 1.3f, 0.07f)); }
            k.Box(brick, V(x0 + 3, 7.5f, z1 - 3), V(4, 15, 4)); k.Box(white, V(x0 + 3, 15.2f, z1 - 3), V(4.6f, 0.4f, 4.6f), 0, 0.5f, true, true); foreach (float y in new[] { 9.5f, 12.5f }) k.Box(glass, V(x0 + 5.02f, y, z1 - 3), V(0.08f, 1.8f, 1.6f)); 
            Up(k, "Fire station"); Sign(V(x1 + 0.6f, 8.6f, cz), 90, "AIRPORT FIRE RESCUE", "#B8322A", 15, 1.2f); k = New(true); k.Box(dark, V(x1 + 0.3f, 8.1f, cz), V(0.1f, 0.6f, 12)); 
            for (int i = 0; i < 3; i++) { var at = V(x1 - 6.4f, 0, z0 + bay * (i + 0.5f)); if (i == 1) at.x += 13; RampGear.FireEngine(k, at, 90); Block(at, 90, 1.5f, -5.7f, 5.8f, 3.6f); } Up(k, "Fire engines");
            Solid(x0, z0, mid + 0.6f, z1); Solid(mid, z0, x1, z0 + 0.4f); Solid(mid, z1 - 0.4f, x1, z1); Top(x0, z0, mid, z1, 0, H); Top(mid, z0, x1, z1, 5.8f, H + 0.5f); Top(x0 + 1, z1 - 5, x0 + 5, z1 - 1, 0, 15.5f); Top(mid, z0, x1, z0 + 0.6f, 0, H); Top(mid, z1 - 0.6f, x1, z1, 0, H);
        }

        // ---------- The headquarters going up ----------

        /// A steel frame, a tower crane, cabins and stacks of material behind a painted fence.
        public void Works(float x0, float z0, float x1, float z1, string hex)
        {
            var steel = M("#A34A32", 0.35f); var deck = T("concrete", "#BDB9AF"); var yellow = M("#E8B021", 0.4f); var dark = M("#2A2F35", 0.4f); var white = M("#EEF0F2", 0.35f); var trim = M(hex, 0.4f); var dirt = T("dirt", "#9A7E5E"); var rng = new System.Random(5);
            var k = New(); Flat(k, dirt, x0, z0, x1, z1, 0.014f); float bx0 = x0 + 6, bx1 = bx0 + 24, bz0 = z0 + 14, bz1 = z1 - 6; const float F = 4.2f;
            for (int f = 0; f <= 4; f++)
            {
                float y = f * F; if (f < 4) for (int i = 0; i <= 3; i++) for (int j = 0; j <= 4; j++) { float x = Mathf.Lerp(bx0, bx1, i / 3f), z = Mathf.Lerp(bz0, bz1, j / 4f); if (f == 3 && i + j > 4) continue; k.Box(steel, V(x, y + F / 2, z), V(0.36f, F, 0.36f)); }
                if (f == 0) continue; float end = f == 4 ? Mathf.Lerp(bz0, bz1, 0.5f) : bz1; for (int i = 0; i <= 3; i++) k.Box(steel, V(Mathf.Lerp(bx0, bx1, i / 3f), y - 0.2f, (bz0 + end) / 2), V(0.24f, 0.4f, end - bz0), 0, 0.5f, true, true); for (int j = 0; j <= 4; j++) { float z = Mathf.Lerp(bz0, bz1, j / 4f); if (z <= end + 0.1f) k.Box(steel, V((bx0 + bx1) / 2, y - 0.2f, z), V(bx1 - bx0, 0.4f, 0.24f), 0, 0.5f, true, true); }
                if (f < 4) k.Box(deck, V((bx0 + bx1) / 2, y + 0.12f, (bz0 + bz1) / 2), V(bx1 - bx0 + 0.6f, 0.24f, bz1 - bz0 + 0.6f), 0, 0.5f, true, true); if (f < 4) { for (float x = bx0; x <= bx1; x += 3) foreach (float z in new[] { bz0, bz1 }) k.Box(yellow, V(x, y + 0.8f, z), V(0.05f, 1.1f, 0.05f)); foreach (float z in new[] { bz0, bz1 }) k.Box(yellow, V((bx0 + bx1) / 2, y + 1.3f, z), V(bx1 - bx0, 0.05f, 0.05f)); foreach (float x in new[] { bx0, bx1 }) k.Box(yellow, V(x, y + 1.3f, (bz0 + bz1) / 2), V(0.05f, 0.05f, bz1 - bz0)); }
            }
            // One side already has its glass, two floors up.
            for (int f = 0; f < 2; f++) for (int j = 0; j < 10; j++) { float z = Mathf.Lerp(bz0, bz1, (j + 0.5f) / 10), l = (bz1 - bz0) / 10; k.Box(M("#4B6C86", 0.92f), V(bx1 + 0.35f, f * F + 2.2f, z), V(0.08f, 3.7f, l - 0.1f)); k.Box(white, V(bx1 + 0.4f, f * F + 2.2f, z - l / 2), V(0.12f, 4, 0.1f)); }
            // Fence, sheeted in the company's color.
            foreach (var (ax, az, bx, bz) in new[] { (x0, z0, x1, z0), (x0, z1, x1, z1), (x1, z0, x1, z1), (x0, z0, x0, z1) }) { float l = Mathf.Max(bx - ax, bz - az); bool alongX = bx > ax; k.Box(trim, V((ax + bx) / 2, 1.2f, (az + bz) / 2), alongX ? V(l, 2.2f, 0.07f) : V(0.07f, 2.2f, l)); k.Box(white, V((ax + bx) / 2, 1.9f, (az + bz) / 2), alongX ? V(l, 0.2f, 0.09f) : V(0.09f, 0.2f, l)); for (float t = 0; t <= l + 0.1f; t += 3.1f) k.Box(dark, V(alongX ? ax + t : ax, 1.2f, alongX ? az : az + t), V(0.12f, 2.4f, 0.12f)); }
            Up(k, "Headquarters going up"); Sign(V(x1 + 0.1f, 1.15f, (z0 + z1) / 2), 90, "AIRLINE HEADQUARTERS · OPENING SOON", hex, 26, 1.0f);
            // The crane: a lattice mast, the long jib with its trolley and hook, blocks behind.
            k = New(true); var c = V(x1 - 6, 0, z0 + 7); const float High = 34; void Lattice(Vector3 a, Vector3 b, Vector3 u, Vector3 v, float step) { float l = (b - a).magnitude; int n = Mathf.RoundToInt(l / step); foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) k.Tube(yellow, a + u * s + v * t, b + u * s + v * t, 0.08f, 4, false); for (int i = 0; i < n; i++) { Vector3 p = Vector3.Lerp(a, b, i / (float)n), q = Vector3.Lerp(a, b, (i + 1f) / n); int s = i % 2 == 0 ? 1 : -1; foreach (int t in new[] { -1, 1 }) { k.Tube(yellow, p + u * s + v * t, q - u * s + v * t, 0.04f, 3, false); k.Tube(yellow, p + u * t + v * s, q + u * t - v * s, 0.04f, 3, false); } } }
            k.Box(deck, c + V(0, 0.4f, 0), V(4, 0.8f, 4)); Lattice(c, c + V(0, High, 0), V(0.7f, 0, 0), V(0, 0, 0.7f), 1.9f); k.Box(white, c + V(0.2f, High - 0.6f, 1.6f), V(1.5f, 2.0f, 1.6f), 0, 0.5f, true, true); k.Box(M("#33475A", 0.9f), c + V(-0.2f, High - 0.3f, 2.42f), V(1.4f, 1.1f, 0.05f)); var far = c + V(-24, High + 1, 26); var dir = (far - c - V(0, High + 1, 0)).normalized; var across = V(dir.z, 0, -dir.x); var hub = c + V(0, High + 1, 0);
            Lattice(hub, hub + dir * 34, across * 0.6f, V(0, 0.55f, 0), 2.1f); Lattice(hub - dir * 11, hub, across * 0.6f, V(0, 0.4f, 0), 2.1f); k.Box(M("#8D8A82"), hub - dir * 10 - V(0, 1.4f, 0), V(1.6f, 2.8f, 2.6f), Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0.5f, true, true); k.Tube(yellow, hub, hub + V(0, 6, 0), 0.2f, 6); foreach (float t in new[] { 30f, -10.5f, 16f }) k.Tube(dark, hub + V(0, 6, 0), hub + dir * t + V(0, 0.5f, 0), 0.035f, 4, false); var hook = hub + dir * 21; k.Box(dark, hook - V(0, 0.8f, 0), V(1.2f, 0.4f, 1.2f), 0, 0.5f, true, true); k.Tube(dark, hook, hook - V(0, 14, 0), 0.04f, 4, false); k.Box(steel, hook - V(0, 14.6f, 0), V(0.4f, 0.4f, 7), 40, 0.5f, true, true); k.Dome(G("#FF3B30"), hub + V(0, 6, 0), 0.3f, 0.3f, 8, 3); Up(k, "Crane");
            // On the ground: site cabins, beams, pipes, sand.
            k = New(true); for (int i = 0; i < 2; i++) { var at = V(x0 + 6 + i * 9, 0, z0 + 4); k.Box(i == 0 ? white : M("#2D6CDF"), at + V(0, 1.6f, 0), V(7.5f, 2.8f, 3)); k.Box(M("#33475A", 0.9f), at + V(1.4f, 1.9f, 1.52f), V(2, 1, 0.05f)); k.Box(dark, at + V(-2, 1.25f, 1.52f), V(0.95f, 2.0f, 0.05f)); } for (int l = 0; l < 3; l++) for (int i = 0; i < 6 - l; i++) k.Tube(M("#7D8791", 0.5f), V(x0 + 33, 0.3f + l * 0.5f, z0 + 20 + l * 0.29f + i * 0.58f), V(x0 + 41, 0.3f + l * 0.5f, z0 + 20 + l * 0.29f + i * 0.58f), 0.28f, 8); for (int i = 0; i < 8; i++) k.Box(steel, V(x0 + 37, 0.25f + i / 4 * 0.4f, z0 + 30 + i % 4 * 0.6f), V(9, 0.36f, 0.4f)); k.Dome(M("#D9C08C", 0.1f), V(x0 + 37, 0, z0 + 40), 3.6f, 1.9f, 14, 5); Up(k, "Building site");
            Solid(x0, z0, x1, z1); Top(x0, z0, x1, z1, 0, 3); Top(bx0, bz0, bx1, bz1, 0, 17); Top(c.x - 1.5f, c.z - 1.5f, c.x + 1.5f, c.z + 1.5f, 0, High + 7); Top(c.x - 25, c.z, c.x + 1, c.z + 27, High - 1, High + 3);
        }

        // ---------- Cargo ----------

        /// The cargo shed: four high doors with lit bays and rubber round them, a canopy, an office upstairs, cans waiting.
        public void Cargo(float x0, float z0, float x1, float z1, string hex, string trimHex)
        {
            var skin = T("corrugated", "#C9CED3"); var plinth = T("concrete", "#A9A59C"); var navy = M(hex, 0.4f); var trim = M(trimHex, 0.45f); var dark = M("#2A2F35", 0.4f); var glass = M("#33475A", 0.9f); var yellow = M("#E3B01F", 0.4f); var glow = G("#FFF6E2"); var steel = M("#9BA3AB", 0.55f); var roof = M("#AEB4BA", 0.3f); float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0, inner = x1 - 5; const float H = 11, Door = 5.4f;
            var k = New(); k.Box(skin, V((x0 + inner) / 2, H / 2, cz), V(inner - x0, H, d)); k.Box(skin, V((inner + x1) / 2, (Door + H) / 2, cz), V(x1 - inner, H - Door, d), 0, 0.5f, true, true); k.Box(plinth, V((x0 + inner) / 2, 0.5f, cz), V(inner - x0 + 0.16f, 1.0f, d + 0.16f)); k.Box(navy, V(cx, H + 0.25f, cz), V(w + 0.5f, 0.6f, d + 0.5f), 0, 0.5f, true, true); k.Box(roof, V(cx, H + 0.6f, cz), V(w - 1.2f, 0.12f, d - 1.2f)); k.Box(trim, V(cx, 7.0f, cz), V(w + 0.08f, 0.5f, d + 0.08f)); Flat(k, plinth, inner, z0, x1, z1, 0.02f); k.Box(trim, V(x1 + 1.6f, Door + 0.7f, cz), V(3.4f, 0.22f, d - 2), 0, 0.5f, true, true); Up(k, "Cargo shed");
            k = New(true); float bay = d / 4; for (int i = 0; i <= 4; i++) { float z = Mathf.Clamp(z0 + i * bay, z0 + 1.6f, z1 - 1.6f); k.Box(steel, V((inner + x1) / 2, Door / 2, z), V(5, Door, 3.2f)); k.Box(yellow, V(x1 + 0.04f, 0.6f, z), V(0.12f, 1.2f, 3.2f)); for (int s = 0; s < 4; s++) k.Box(dark, V(x1 + 0.11f, 0.6f, z - 1.2f + s * 0.8f), V(0.03f, 1.2f, 0.36f)); Solid(inner, z - 1.6f, x1 + 0.1f, z + 1.6f); k.Tube(steel, V(x1 + 3.1f, Door + 0.7f, z), V(x1, Door + 3.4f, z), 0.05f, 5, false); }
            for (int i = 0; i < 4; i++)
            {
                // In every bay: shelves of cans and pallets up against the back, a lamp over them, the shutter's box, its number.
                float z = z0 + bay * (i + 0.5f); k.Box(glow, V(x1 - 2.4f, Door - 0.06f, z), V(0.4f, 0.05f, bay - 6), 0, 0.5f, false, true); k.Box(dark, V(x1 - 0.25f, Door - 0.3f, z), V(0.5f, 0.6f, bay - 3.3f)); for (int j = 0; j < 5; j++) for (int l = 0; l < 2; l++) { if ((i * 5 + j * 3 + l * 7) % 6 == 0) continue; float y = 0.12f + l * 2.1f; k.Box(M("#A47B4F", 0.15f), V(inner + 0.9f, y, z - 5.4f + j * 2.7f), V(1.5f, 0.14f, 2.3f)); k.Box(M(Boxes[(i * 3 + j + l) % 6], 0.25f), V(inner + 0.9f, y + 0.95f, z - 5.4f + j * 2.7f), V(1.3f, 1.7f, 2.1f)); } Solid(inner, z - 6.7f, inner + 1.7f, z + 6.7f); Sign(V(x1 + 0.1f, 6.95f, z), 90, "" + (i + 1), hex, 1.4f, 1.2f);
            }
            for (int i = 0; i < 9; i++) { k.Box(glass, V(x1 + 0.03f, 9.7f, z0 + 5 + i * (d - 10) / 8), V(0.08f, 1.1f, 5.2f)); if (i < 8) foreach (int e in new[] { -1, 1 }) k.Box(glass, V(x0 + 4 + i * (w - 12) / 7, 9.0f, cz + e * (d / 2 + 0.03f)), V(4, 1.2f, 0.08f)); } for (int i = 0; i < 5; i++) { k.Box(steel, V(x0 + 9 + i * 11, H + 1.2f, cz - 12), V(3, 1.4f, 3)); k.Cyl(dark, V(x0 + 9 + i * 11, H + 1.9f, cz - 12), 1.0f, 0.3f, 12); k.Dome(M("#DDE6EA", 0.6f), V(x0 + 9 + i * 11, H + 0.6f, cz + 14), 1.3f, 0.7f, 12, 4); } Up(k, "Cargo bays");
            Sign(V(x1 + 0.2f, 8.35f, cz), 90, "EASTGATE CARGO", hex, 20, 1.4f); Solid(x0, z0, inner, z1); Top(x0, z0, x1, z1, 0, H + 1); 
            // Out front: a train of cans for the freighter, a forklift.
            k = New(true); RampGear.Dollies(k, V(x1 + 6, 0, z1 - 8), 0, 5, "#E8742A"); Block(V(x1 + 6, 0, z1 - 8), 0, 0.85f, -12, 1.8f, 2.2f); RampGear.Dollies(k, V(x1 + 9.5f, 0, z1 - 14), 0, 3, "#2D6CDF"); Block(V(x1 + 9.5f, 0, z1 - 14), 0, 0.85f, -6.6f, 1.8f, 2.2f);
            { var at = V(x1 + 8, 0, z0 + 14); k.Box(yellow, at + V(0, 0.75f, -0.4f), V(1.2f, 0.9f, 2.0f), 0, 0.5f, true, true); foreach (float dx in new[] { -0.62f, 0.62f }) foreach (float dz in new[] { -1.1f, 0.6f }) k.Tube(dark, at + V(dx - 0.1f, 0.33f, dz), at + V(dx + 0.1f, 0.33f, dz), 0.33f, 12); foreach (float dx in new[] { -0.45f, 0.45f }) { k.Box(dark, at + V(dx, 1.7f, 0.85f), V(0.1f, 3.0f, 0.14f)); k.Box(steel, at + V(dx * 0.7f, 0.18f, 1.6f), V(0.12f, 0.06f, 1.4f)); k.Box(dark, at + V(dx * 1.2f, 1.7f, -1.2f), V(0.07f, 1.1f, 0.07f)); k.Box(dark, at + V(dx * 1.2f, 1.7f, 0.3f), V(0.07f, 1.1f, 0.07f)); } k.Box(dark, at + V(0, 2.26f, -0.45f), V(1.25f, 0.07f, 1.7f), 0, 0.5f, true, true); k.Box(dark, at + V(0, 1.3f, -0.7f), V(0.6f, 0.14f, 0.6f)); k.Box(M("#A47B4F", 0.15f), at + V(0, 0.28f, 1.7f), V(1.2f, 0.12f, 1.1f)); k.Box(M("#B08A5B", 0.1f), at + V(0, 0.8f, 1.7f), V(1.0f, 0.9f, 0.9f)); Block(at, 0, 0.72f, -1.5f, 2.3f, 2.3f); }
            Up(k, "Cargo ramp");
        }

        // ---------- Fuel, wash, the runway's side ----------

        public void FuelFarm(float x0, float z0, float x1, float z1)
        {
            var white = M("#EEF0F2", 0.5f); var steel = M("#9BA3AB", 0.6f); var red = M("#B8322A", 0.4f); var yellow = M("#E3B01F", 0.4f); var conc = T("concrete", "#B9B5AA"); var dark = M("#2A2F35"); var k = New(); Flat(k, conc, x0, z0, x1, z1, 0.014f);
            foreach (float z in new[] { z0, z1 }) k.Box(conc, V((x0 + x1) / 2, 0.6f, z), V(x1 - x0 + 0.3f, 1.2f, 0.3f)); foreach (float x in new[] { x0, x1 }) k.Box(conc, V(x, 0.6f, (z0 + z1) / 2), V(0.3f, 1.2f, z1 - z0)); Up(k, "Fuel farm"); k = New(true);
            for (int i = 0; i < 3; i++)
            {
                var at = V(x0 + 7, 0, z0 + 7 + i * 13); k.Cyl(white, at, 5, 9.5f, 26, false); k.Cyl(white, at + V(0, 9.5f, 0), 5, 0.9f, 26, true, 0.5f, 0.6f); foreach (float y in new[] { 0.3f, 3.2f, 6.3f, 9.3f }) k.Cyl(steel, at + V(0, y, 0), 5.03f, 0.08f, 26, false); k.Cyl(i == 1 ? yellow : red, at + V(0, 7.4f, 0), 5.02f, 0.9f, 26, false); Sign(at + V(5.1f, 5.2f, 0), 90, i == 1 ? "AVGAS" : "JET A", "#1C2A44", 4.4f, 1.1f); Top(at.x - 5, at.z - 5, at.x + 5, at.z + 5, 0, 10.5f);
                // A stair winding up it, and a rail round the top.
                for (int s = 0; s < 30; s++) { float a = 0.5f + s * 0.09f; var p = V(Mathf.Sin(a) * 5.45f, 0.3f + s * 0.31f, Mathf.Cos(a) * 5.45f); k.Box(steel, at + p, V(0.9f, 0.05f, 0.45f), a * Mathf.Rad2Deg + 90, 0.5f, true, true); if (s % 3 == 0) k.Tube(yellow, at + p + p.normalized * 0.4f, at + p + p.normalized * 0.4f + V(0, 1.0f, 0), 0.025f, 4, false); } for (int s = 0; s < 18; s++) { float a = s * Mathf.PI / 9, b = a + Mathf.PI / 9; Vector3 p = at + V(Mathf.Sin(a) * 4.9f, 10.5f, Mathf.Cos(a) * 4.9f), q = at + V(Mathf.Sin(b) * 4.9f, 10.5f, Mathf.Cos(b) * 4.9f); k.Tube(yellow, p, q, 0.03f, 4, false); k.Tube(yellow, p - V(0, 1.0f, 0), p, 0.025f, 4, false); }
                k.Tube(steel, at + V(5, 0.7f, 0), V(x1 - 9, 0.7f, at.z), 0.16f, 8); k.Tube(red, V(x0 + 14.5f, 1.0f, at.z - 0.3f), V(x0 + 14.5f, 1.0f, at.z + 0.3f), 0.24f, 12);
            }
            k.Tube(steel, V(x1 - 9, 0.7f, z0 + 6), V(x1 - 9, 0.7f, z1 - 5), 0.2f, 8); foreach (float dz in new[] { -8f, 8 }) { var at = V(x1 - 5, 0, (z0 + z1) / 2 + dz); k.Box(white, at + V(0, 1.4f, 0), V(4, 2.8f, 5)); k.Box(red, at + V(0, 2.95f, 0), V(4.5f, 0.3f, 5.5f), 0, 0.5f, true, true); k.Box(dark, at + V(2.02f, 1.1f, 0), V(0.05f, 2.1f, 1.1f)); k.Box(yellow, at + V(2.02f, 2.4f, 1.6f), V(0.05f, 0.5f, 0.5f)); k.Tube(steel, at + V(-2, 0.7f, 0), V(x1 - 9, 0.7f, at.z), 0.16f, 8); }
            Up(k, "Fuel tanks"); Sign(V(x1 + 0.2f, 0.65f, (z0 + z1) / 2), 90, "NO SMOKING · FUEL", "#B3261E", 12, 0.7f); Solid(x0, z0, x1, z1); Top(x0, z0, x1, z1, 0, 3.2f);
            k = New(true); foreach (float z in new[] { z0 + 8, z0 + 20 }) { RampGear.Fuel(k, V(x1 + 8, 0, z), 90, "#C4291F", "JET A", Root); Block(V(x1 + 8, 0, z), 90, 1.3f, -5.2f, 5, 3.3f); } Up(k, "Fuel trucks waiting");
        }

        /// Where engines are run up after repair: a curved steel fence that throws the blast upward, and a wash rig.
        public void RunUp(float x0, float z0, float x1, float z1)
        {
            var steel = M("#A9B0B7", 0.55f); var red = M("#B8322A", 0.4f); var white = M("#EEF0F2", 0.4f); var yellow = M("#E3B01F"); var dark = M("#2A2F35"); var k = New(true); int n = Mathf.RoundToInt((z1 - z0) / 4);
            for (int i = 0; i < n; i++) { float a = z0 + i * 4, b = a + 3.9f; for (int s = 0; s < 6; s++) { float u = s / 6f, v = (s + 0.8f) / 6; Vector3 P(float t, float z) => V(x0 + 2.6f - Mathf.Sqrt(Mathf.Max(0, 1 - (1 - t) * (1 - t))) * 2.4f + 0, 0.2f + t * 5.4f, z); Both(k, s == 5 ? (i % 2 == 0 ? red : white) : steel, P(u, a), P(v, a), P(v, b), P(u, b)); } k.Tube(dark, V(x0, 5.5f, a), V(x0 - 2.2f, 0, a), 0.09f, 5); k.Tube(dark, V(x0 + 0.2f, 0, a), V(x0 + 0.1f, 5.4f, a), 0.1f, 5); }
            foreach (var z in new[] { z0 + 4, z1 - 4 }) { k.Cyl(yellow, V(x0 + 6, 0, z), 0.12f, 5.2f, 8); k.Tube(yellow, V(x0 + 6, 5.2f, z), V(x0 + 12, 6.4f, z), 0.09f, 6); for (int i = 0; i < 4; i++) k.Tube(steel, V(x0 + 7.5f + i * 1.3f, 5.5f + i * 0.26f, z), V(x0 + 7.5f + i * 1.3f, 5.0f + i * 0.26f, z), 0.05f, 5); k.Tube(M("#2D6CDF"), V(x0 + 6.3f, 0.5f, z - 0.25f), V(x0 + 6.3f, 0.5f, z + 0.25f), 0.45f, 14); Solid(x0 + 5.6f, z - 0.35f, x0 + 6.8f, z + 0.35f); }
            Up(k, "Blast fence"); k = New(); Flat(k, yellow, x0 + 8, (z0 + z1) / 2 - 0.13f, x1, (z0 + z1) / 2 + 0.13f, 0.021f); k.Ring(red, V(x0 + 24, 0.02f, (z0 + z1) / 2), 9, 0.02f, 40); Up(k, "Run-up paint", false); Solid(x0 - 0.2f, z0, x0 + 2.4f, z1); Top(x0 - 1, z0, x0 + 2.6f, z1, 0, 5.8f); Sign(V(x0 - 0.3f, 3, (z0 + z1) / 2), 270, "ENGINE RUN-UP · KEEP CLEAR", "#B3261E", 16, 1.1f);
        }

        /// Everything that stands along a big runway's far side: the road for the inspection car, the lights that tell a pilot
        /// he's too low, the landing beams' aerials, the weather garden, a radar. run is the runway's middle, half its half width.
        public Transform RunwaySide(float run, float half, float z0, float z1, float aim0, float aim1, float fence)
        {
            var asphalt = Look.Asphalt(); var white = M("#F2F2EC", 0.4f); var red = M("#C4332A", 0.4f); var orange = M("#E8642A", 0.4f); var steel = M("#9BA3AB", 0.6f); var dark = M("#2E3338", 0.4f); float edge = run + half, road = fence - 13;
            for (float a = z0; a < z1; a += 250) { float b = Mathf.Min(z1, a + 250); var r = New(); Flat(r, asphalt, road - 3, a, road + 3, b, 0.010f); for (float z = a + 2; z < b; z += 9) Flat(r, white, road - 0.06f, z, road + 0.06f, z + 3, 0.018f); Up(r, "Airfield road", false); }
            foreach (var (z, s) in new[] { (aim0, -1), (aim1, 1) })
            {
                // Four lamps in a row: how many are red says how low you are.
                var k = New(true); for (int i = 0; i < 4; i++) { var at = V(edge + 6 + i * 2.6f, 0, z); foreach (float dx in new[] { -0.4f, 0.4f }) k.Cyl(dark, at + V(dx, 0, 0), 0.04f, 0.5f, 6); k.Box(orange, at + V(0, 0.72f, 0), V(1.2f, 0.45f, 0.9f), 0, 0.5f, true, true); foreach (float dx in new[] { -0.34f, 0, 0.34f }) k.Box(G(i < 2 ? "#FF3B30" : "#FFF7E6"), at + V(dx, 0.74f, s * 0.47f), V(0.24f, 0.24f, 0.03f), 0, 0.5f, true, true); }
                Solid(edge + 5.3f, z - 0.5f, edge + 14.5f, z + 0.5f);
                // The glide beam's mast with its three panels, and its hut.
                var g = V(edge + 13, 0, z + s * 26); for (int i = 0; i < 12; i++) k.Tube(i % 2 == 0 ? red : white, g + V(0, i, 0), g + V(0, i + 1, 0), 0.14f, 6, false); foreach (float y in new[] { 4.5f, 8, 11.4f }) { k.Box(white, g + V(0, y, s * 0.35f), V(2.2f, 0.7f, 0.12f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(dark, g + V(-0.8f + i * 0.53f, y, s * 0.43f), V(0.06f, 0.5f, 0.04f)); } k.Dome(G("#FF3B30"), g + V(0, 12, 0), 0.18f, 0.22f, 8, 3);
                k.Box(white, g + V(0, 1.2f, -s * 4), V(2.6f, 2.4f, 3)); k.Box(orange, g + V(0, 2.5f, -s * 4), V(3, 0.2f, 3.4f), 0, 0.5f, true, true); k.Box(dark, g + V(-1.32f, 1, -s * 4), V(0.04f, 1.9f, 0.9f)); Up(k, "Landing aids"); Solid(g.x - 0.3f, g.z - 0.3f, g.x + 0.3f, g.z + 0.3f); Solid(g.x - 1.3f, g.z - s * 4 - 1.5f, g.x + 1.3f, g.z - s * 4 + 1.5f); Top(g.x - 1, g.z - 0.5f, g.x + 1, g.z + 0.5f, 0, 12); Top(g.x - 1.3f, g.z - s * 4 - 1.5f, g.x + 1.3f, g.z - s * 4 + 1.5f, 0, 2.6f);
            }
            {
                // The localizer: a comb of orange aerials across the far end.
                var k = New(true); float z = z1 + 6; for (int i = -5; i <= 5; i++) { var at = V(run + i * 2.2f, 0, z); k.Cyl(orange, at, 0.05f, 2.0f, 6); k.Tube(orange, at + V(0, 2.0f, -1), at + V(0, 2.0f, 1), 0.045f, 5); for (int j = 0; j < 5; j++) k.Tube(orange, at + V(-0.5f + j * 0.04f, 2.0f, -0.9f + j * 0.45f), at + V(0.5f - j * 0.04f, 2.0f, -0.9f + j * 0.45f), 0.02f, 4, false); } k.Box(orange, V(run, 0.9f, z), V(22.6f, 0.12f, 0.12f), 0, 0.5f, true, true); Up(k, "Localizer"); Solid(run - 11.4f, z - 0.3f, run + 11.4f, z + 0.3f); Top(run - 11.4f, z - 0.3f, run + 11.4f, z + 0.3f, 0, 2.1f);
            }
            {
                // The weather garden behind a low white fence: a screen box, a rain gauge, a mast with a wind vane, a cloud-height lamp.
                var c = V(edge + 9.5f, 0, (z0 + z1) / 2 - 90); var k = New(true); for (int i = 0; i <= 4; i++) foreach (int e in new[] { -1, 1 }) { k.Box(white, c + V(-4 + i * 2, 0.5f, e * 4), V(0.1f, 1, 0.1f)); k.Box(white, c + V(e * 4, 0.5f, -4 + i * 2), V(0.1f, 1, 0.1f)); } foreach (float y in new[] { 0.45f, 0.9f }) foreach (int e in new[] { -1, 1 }) { k.Box(white, c + V(0, y, e * 4), V(8, 0.09f, 0.05f), 0, 0.5f, true, true); k.Box(white, c + V(e * 4, y, 0), V(0.05f, 0.09f, 8), 0, 0.5f, true, true); }
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(white, c + V(-2 + a * 0.3f, 0, b * 0.3f), c + V(-2 + a * 0.3f, 1.2f, b * 0.3f), 0.03f, 4, false); for (int i = 0; i < 6; i++) k.Box(white, c + V(-2, 1.26f + i * 0.12f, 0), V(0.8f, 0.07f, 0.8f), 0, 0.5f, true, true); k.Box(white, c + V(-2, 2.02f, 0), V(1, 0.08f, 1), 0, 0.5f, true, true); k.Cyl(steel, c + V(0.6f, 0, -2), 0.12f, 0.9f, 12); k.Cyl(steel, c + V(2, 0, 1), 0.06f, 10, 8); k.Box(steel, c + V(2, 9.6f, 1), V(1.6f, 0.05f, 0.05f), 0, 0.5f, true, true); k.Cyl(dark, c + V(1.3f, 9.65f, 1), 0.12f, 0.2f, 8); k.Box(dark, c + V(2.7f, 9.85f, 1), V(0.6f, 0.2f, 0.03f), 0, 0.5f, true, true); k.Cyl(white, c + V(-0.5f, 0, 2.4f), 0.4f, 1.1f, 12, true, 0.5f, 0.3f); Up(k, "Weather garden"); Solid(c.x - 4.1f, c.z - 4.1f, c.x + 4.1f, c.z + 4.1f); Top(c.x + 1, c.z, c.x + 3, c.z + 2, 0, 10);
            }
            {
                // The radar: a lattice tower with a hut at its foot and the dish that turns.
                var c = V(fence - 5, 0, (z0 + z1) / 2 + 130); var k = New(true); const float H = 13; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(red, c + V(a * 1.7f, 0, b * 1.7f), c + V(a * 1.2f, H, b * 1.2f), 0.11f, 6, false); for (int l = 0; l < 5; l++) { float y0 = l * H / 5, y1 = (l + 1) * H / 5, r0 = 1.7f - l * 0.1f, r1 = 1.6f - l * 0.1f; foreach (int e in new[] { -1, 1 }) { k.Tube(white, c + V(-r0, y0, e * r0), c + V(r1, y1, e * r1), 0.05f, 4, false); k.Tube(white, c + V(r0, y0, e * r0), c + V(-r1, y1, e * r1), 0.05f, 4, false); k.Tube(white, c + V(e * r0, y0, -r0), c + V(e * r1, y1, r1), 0.05f, 4, false); k.Tube(white, c + V(e * r0, y0, r0), c + V(e * r1, y1, -r1), 0.05f, 4, false); } }
                k.Box(steel, c + V(0, H, 0), V(3.4f, 0.2f, 3.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (float y in new[] { 0.6f, 1.1f }) { k.Box(M("#E3B01F"), c + V(0, H + y, e * 1.65f), V(3.3f, 0.05f, 0.05f)); k.Box(M("#E3B01F"), c + V(e * 1.65f, H + y, 0), V(0.05f, 0.05f, 3.3f)); } k.Cyl(white, c + V(0, H + 0.1f, 0), 0.4f, 1.2f, 12); Up(k, "Radar tower"); Solid(c.x - 1.9f, c.z - 1.9f, c.x + 1.9f, c.z + 1.9f); Top(c.x - 2, c.z - 2, c.x + 2, c.z + 2, 0, H + 4);
                return Dish(c + V(0, H + 1.3f, 0), 5.2f, 2.0f);
            }
        }

        /// A radar dish, curved in both directions, made to be turned. Middle of its foot at 'at'.
        public Transform Dish(Vector3 at, float wide, float tall)
        {
            var k = New(true); var red = M("#C4332A", 0.4f); var dark = M("#2E3338", 0.4f); var g = new Vector3[7, 13]; for (int i = 0; i <= 6; i++) for (int j = 0; j <= 12; j++) { float x = (j / 6f - 1) * wide / 2, y = (i / 3f - 1) * tall / 2; g[i, j] = V(x, y + tall / 2 + 0.3f, 0.2f + x * x * 0.11f + y * y * 0.3f); }
            var f = new Vector3[7, 13]; for (int i = 0; i <= 6; i++) for (int j = 0; j <= 12; j++) f[i, 12 - j] = g[i, j]; k.Sheet(g, (i, j) => red); k.Sheet(f, (i, j) => red); foreach (int e in new[] { -1, 1 }) k.Tube(dark, V(e * wide * 0.3f, 0.2f, 0), V(e * wide * 0.3f, tall + 0.2f, 0.5f), 0.06f, 5); k.Box(dark, V(0, 0.15f, 0), V(wide * 0.7f, 0.2f, 0.3f), 0, 0.5f, true, true); k.Tube(dark, V(0, 0.2f, 0.1f), V(0, 0.5f, 2.2f), 0.06f, 5); k.Box(dark, V(0, 0.75f, 2.2f), V(1.2f, 0.4f, 0.3f), 0, 0.5f, true, true); var t = k.Build(Root, "Radar dish", false, true).transform; t.localPosition = at; return t;
        }

        // ---------- The terminal ----------

        /// A long hall under a wing roof. Behind its clear front stand the check-in desks, lit, with people's bags and plants.
        public void Terminal(float x0, float z0, float x1, float z1, float door, string name, string hex, string trimHex, AirHouse house = null)
        {
            var white = T("stucco", "#F4F5F6"); var frame = M("#2E3640", 0.5f); var navy = M(hex, 0.4f); var trim = M(trimHex, 0.5f); var steel = M("#C9CED3", 0.7f); var glow = G("#FFF6E2"); var wood = T("timber", "#B98A5A"); var stone = T("concrete", "#D9D5CB"); float cx = (x0 + x1) / 2, w = x1 - x0, core = z0 + (house != null ? HallDeep : 8), back = house != null ? HallDeep - 8 : 0; const float H = 13; bool open = house != null;
            var k = New(); if (!open) k.Box(white, V(cx, H / 2, (core + z1) / 2), V(w, H, z1 - core)); Flat(k, M("#D8D3C8", 0.8f), x0, z0, x1, core, 0.02f); k.Box(M("#F1F2F3", 0.2f), V(cx, H - 0.3f, (z0 + core) / 2), V(w, 0.2f, core - z0), 0, 0.5f, false, true); foreach (float x in new[] { x0 + 0.15f, x1 - 0.15f }) k.Box(white, V(x, H / 2, (z0 + core) / 2), V(0.3f, H, core - z0));
            // The hall's back wall: wood below, a glass balcony with a rail halfway, slats above.
            if (open) Core(k, x0, z0, x1, z1, door, hex, trimHex, house);
            else { k.Box(wood, V(cx, 2.2f, core - 0.06f), V(w - 0.8f, 4.4f, 0.1f)); k.Box(white, V(cx, 6.0f, core - 1.3f), V(w - 0.6f, 0.45f, 2.6f), 0, 0.5f, true, true); for (float x = x0 + 2; x < x1 - 1; x += 2.6f) k.Box(trim, V(x, 9.4f, core - 0.12f), V(0.5f, 5.6f, 0.2f)); k.Box(steel, V(cx, 7.3f, core - 2.5f), V(w - 1, 0.07f, 0.07f), 0, 0.5f, true, true); }
            // Mullions, rails, and the glass itself.
            for (float x = x0 + 3; x <= x1 - 3 + 0.1f; x += 4) { float low = open && AtDoor(x, door, 0.3f) ? DoorHigh : 0; k.Box(frame, V(x, (low + 12.6f) / 2, z0), V(0.14f, 12.6f - low, 0.26f)); } foreach (float y in new[] { 0.12f, 3.6f, 6.2f, 9.4f, 12.5f }) { if (open && y < 1) { FrontSills(k, frame, x0, x1, z0, door); continue; } k.Box(frame, V(cx, y, z0), V(w, y < 1 ? 0.24f : 0.13f, 0.22f), 0, 0.5f, true, true); }
            // The wing roof: it rises toward the road and gets thin at its edge.
            {
                float rx0 = x0 - 4, rx1 = x1 + 4, a = z0 - 9, b = z1 + 3; Vector3 T0(float x, float t) { float z = Mathf.Lerp(b, a, t), y = 13.1f + 0.9f * t * t * 2.4f; return V(x, y + 0.9f - 0.6f * t, z); } Vector3 U0(float x, float t) { var p = T0(x, t); p.y -= 0.9f - 0.62f * t; return p; }
                for (int i = 0; i < 8; i++) { float t = i / 8f, u = (i + 1) / 8f; Both(k, navy, T0(rx0, t), T0(rx1, t), T0(rx1, u), T0(rx0, u)); Both(k, i > 4 ? T("timber", "#C99C6A") : white, U0(rx0, t), U0(rx1, t), U0(rx1, u), U0(rx0, u)); foreach (float x in new[] { rx0, rx1 }) Both(k, trim, U0(x, t), T0(x, t), T0(x, u), U0(x, u)); } Both(k, trim, U0(rx0, 1), T0(rx0, 1), T0(rx1, 1), U0(rx1, 1)); Both(k, trim, U0(rx0, 0), T0(rx0, 0), T0(rx1, 0), U0(rx1, 0));
                // Steel trees hold it up, clear of the curb.
                for (int i = 0; i < 6; i++) { float x = x0 + 8 + i * 18; if (Mathf.Abs(x - door) < 3) x += 5; var foot = V(x, 0, z0 - 6.2f); k.Cyl(steel, foot, 0.28f, 6.4f, 14); k.Cyl(stone, foot, 0.55f, 0.5f, 14); foreach (var (dx, dz) in new[] { (-4f, -1.6f), (4f, -1.6f), (-4f, 3.4f), (4f, 3.4f) }) k.Tube(steel, foot + V(0, 6.3f, 0), V(x + dx, 13.9f - dz * 0.12f, foot.z + dz), 0.15f, 8); Solid(x - 0.5f, foot.z - 0.5f, x + 0.5f, foot.z + 0.5f); }
            }
            Up(k, "Terminal"); if (Clear != null) { k = New(); if (open) FrontGlass(k, x0, x1, z0, H, door); else k.Quad(Clear, V(x0, 0, z0 - 0.02f), V(x0, H, z0 - 0.02f), V(x1, H, z0 - 0.02f), V(x1, 0, z0 - 0.02f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); Up(k, "Terminal glass", false); }

            // In the hall: desks with their screens, bag belts, queue tapes, benches, plants, the big board.
            k = New(true); var rng = new System.Random(8); var dark = M("#2A2F35", 0.4f); var leaf = M("#3F7D46", 0.15f); var leaf2 = M("#5A9A4E", 0.15f);
            for (int i = 0; i < 16; i++)
            {
                float x = x0 + 5 + i * 6.3f; if (Mathf.Abs(x - door) < (open ? 8 : 4.5f) || x > x1 - 3) continue; k.Box(M("#EDEFF1", 0.6f), V(x, 0.55f, back + z0 + 5.4f), V(2.6f, 1.1f, 0.7f)); k.Box(trim, V(x, 0.62f, back + z0 + 5.03f), V(2.5f, 0.5f, 0.05f)); k.Box(dark, V(x, 1.13f, back + z0 + 5.4f), V(2.7f, 0.06f, 0.8f)); k.Box(dark, V(x + 0.6f, 1.4f, back + z0 + 5.5f), V(0.55f, 0.4f, 0.05f)); k.Box(dark, V(x, 3.1f, back + z0 + 6.2f), V(2.7f, 0.9f, 0.12f), 0, 0.5f, true, true); k.Box(G(i % 3 == 0 ? "#2D6CDF" : i % 3 == 1 ? "#1F9E8A" : "#C4453A"), V(x, 3.1f, back + z0 + 6.13f), V(2.55f, 0.76f, 0.02f)); k.Box(glow, V(x - 0.5f, 3.18f, back + z0 + 6.11f), V(1.2f, 0.16f, 0.02f)); k.Box(glow, V(x - 0.7f, 2.92f, back + z0 + 6.11f), V(0.8f, 0.09f, 0.02f));
                k.Box(dark, V(x + 1.95f, 0.3f, back + z0 + 5.6f), V(0.95f, 0.36f, 1.8f)); if (i % 2 == 0) k.Box(M(Boxes[i % 6], 0.3f), V(x + 1.95f, 0.8f, back + z0 + 5.5f), V(0.5f, 0.64f, 0.3f), 8); foreach (float dx in new[] { -1.2f, 1.2f }) { k.Cyl(steel, V(x + dx, 0, back + z0 + 3.2f), 0.035f, 0.98f, 6); k.Cyl(steel, V(x + dx, 0, back + z0 + 3.2f), 0.17f, 0.04f, 10); } k.Box(trim, V(x, 0.92f, back + z0 + 3.2f), V(2.4f, 0.06f, 0.02f), 0, 0.5f, true, true);
            }
            foreach (float x in new[] { x0 + 9, door - 8, door + 8, x1 - 9 }) { k.Cyl(M("#E9EAEB", 0.5f), V(x, 0, z0 + 1.4f), 0.55f, 0.7f, 14, true, 0.5f, 0.7f); for (int i = 0; i < 12; i++) { float a = i * 2.4f, r = 0.25f + i % 4 * 0.2f; var p = V(x + Mathf.Sin(a) * r, 0.7f, z0 + 1.4f + Mathf.Cos(a) * r); var tip = p + V(Mathf.Sin(a) * 0.5f, 1.0f + i % 3 * 0.45f, Mathf.Cos(a) * 0.5f); Both(k, i % 2 == 0 ? leaf : leaf2, p, tip + V(Mathf.Cos(a) * 0.16f, -0.3f, -Mathf.Sin(a) * 0.16f), tip, tip - V(Mathf.Cos(a) * 0.16f, 0.3f, -Mathf.Sin(a) * 0.16f)); } }
            for (float x = x0 + 14; x < x1 - 6; x += 13) { if (Mathf.Abs(x - door) < 6) continue; for (int i = 0; i < 4; i++) { k.Box(M("#3A4048", 0.3f), V(x - 1.2f + i * 0.8f, 0.45f, z0 + 1.5f), V(0.66f, 0.1f, 0.6f), 0, 0.5f, true, true); k.Box(M("#3A4048", 0.3f), V(x - 1.2f + i * 0.8f, 0.8f, z0 + 1.82f), V(0.66f, 0.62f, 0.08f)); } k.Box(steel, V(x, 0.36f, z0 + 1.5f), V(3.4f, 0.07f, 0.1f), 0, 0.5f, true, true); foreach (float dx in new[] { -1.4f, 1.4f }) k.Box(steel, V(x + dx, 0.18f, z0 + 1.5f), V(0.07f, 0.36f, 0.6f)); }
            k.Box(dark, V(door, 8.8f, back + z0 + 6.6f), V(13, 3.6f, 0.2f), 0, 0.5f, true, true); for (int r = 0; r < 8; r++) foreach (float s in new[] { -3.2f, 3.2f }) { float y = 10.1f - r * 0.4f; k.Box(G("#FFC93A"), V(door + s - 2.4f, y, back + z0 + 6.48f), V(0.8f, 0.2f, 0.02f)); k.Box(glow, V(door + s - 0.7f + rng.Next(3) * 0.1f, y, back + z0 + 6.48f), V(1.7f + rng.Next(4) * 0.2f, 0.2f, 0.02f)); k.Box(G(r % 4 == 2 ? "#FF6A4A" : "#5FE08A"), V(door + s + 2.0f, y, back + z0 + 6.48f), V(1.1f, 0.2f, 0.02f)); }
            for (float x = x0 + 6; x < x1 - 2; x += 8) { k.Box(glow, V(x, H - 0.45f, z0 + 4), V(5.4f, 0.05f, 0.3f), 0, 0.5f, false, true); k.Tube(steel, V(x, H - 0.5f, z0 + 2.4f), V(x, 8.9f, z0 + 2.4f), 0.015f, 3, false); k.Cyl(glow, V(x, 8.5f, z0 + 2.4f), 0.34f, 0.4f, 10, true, 0.5f, 0.1f); } Up(k, "Check-in hall", false);

            // Along the curb: bollards, planters, bag carts, benches, flags; and on the roof what keeps a big building going.
            k = New(true); for (float x = x0 + 14; x < x1 - 12; x += 2.4f) if (Mathf.Abs(x - door) > 2.6f && x < 1682) k.Cyl(steel, V(x, 0, z0 - 8.3f), 0.09f, 0.95f, 8); foreach (float x in new[] { door - 14, door + 14, door + 27 }) { k.Box(M("#BDB8AC", 0.2f), V(x, 0.4f, z0 - 2.4f), V(3.6f, 0.8f, 1.3f)); for (int i = 0; i < 9; i++) k.Dome(i % 2 == 0 ? leaf : leaf2, V(x - 1.5f + i * 0.37f, 0.72f, z0 - 2.4f + (i % 3 - 1) * 0.25f), 0.42f, 0.55f + i % 3 * 0.15f, 7, 3); Solid(x - 1.8f, z0 - 3.05f, x + 1.8f, z0 - 1.75f); }
            for (int i = 0; i < 7; i++) { var at = V(door + 5.2f + i * 0.32f, 0, z0 - 1.6f); k.Box(steel, at + V(0, 0.28f, 0), V(0.05f, 0.05f, 1.0f)); k.Box(steel, at + V(0, 0.72f, 0.4f), V(0.05f, 0.9f, 0.05f)); k.Box(trim, at + V(0, 1.05f, 0.45f), V(0.3f, 0.06f, 0.06f)); } Solid(door + 5.0f, z0 - 2.2f, door + 7.3f, z0 - 1.0f);
            for (int i = 0; i < 4; i++) { float x = x0 + 14 + i * 26; k.Box(steel, V(x, 15.2f, z1 - 12), V(7, 2.6f, 5)); for (int f = 0; f < 2; f++) { k.Cyl(dark, V(x - 1.8f + f * 3.6f, 16.5f, z1 - 12), 1.3f, 0.4f, 14); } for (int s = 0; s < 6; s++) k.Box(dark, V(x, 14.3f + s * 0.34f, z1 - 14.55f), V(6.4f, 0.1f, 0.06f)); k.Tube(steel, V(x + 3.5f, 14.7f, z1 - 12), V(x + 16, 14.7f, z1 - 12), 0.4f, 8); }
            Up(k, "Curb and roof"); Sign(V(cx, 17.0f, z0 - 8.6f), 180, name, hex, 36, 2.3f); k = New(true); foreach (float dx in new[] { -14f, 0, 14 }) k.Tube(steel, V(cx + dx, 14.9f, z0 - 7.6f), V(cx + dx, 16.4f, z0 - 8.4f), 0.1f, 6); Up(k, "Sign posts", false);
            foreach (var (x, s) in new[] { (door - 20f, "DEPARTURES"), (door + 20f, "ARRIVALS") }) Sign(V(x, 4.0f, z0 - 0.3f), 180, s, hex, 7, 0.8f);
            // Airside: bag doors with rubber strips, windows upstairs, a crew door.
            k = New(true); for (int i = 0; i < 8; i++) { float x = x0 + 30 + i * 9; k.Box(dark, V(x, open ? 1.6f : 2.2f, z1 + 0.06f), V(5, open ? 3.2f : 4.4f, 0.14f)); for (int s = 0; s < 9; s++) k.Box(M(s % 2 == 0 ? "#3A3F45" : "#23272C", 0.2f), V(x - 2.1f + s * 0.52f, open ? 1.5f : 2.0f, z1 + 0.15f), V(0.48f, open ? 2.9f : 3.9f, 0.03f)); k.Box(M("#E3B01F"), V(x - 2.8f, 0.6f, z1 + 0.5f), V(0.16f, 1.2f, 0.16f)); if (!open) k.Box(M("#33475A", 0.9f), V(x, 8.6f, z1 + 0.06f), V(6.4f, 2.6f, 0.1f)); k.Box(glow, V(x, open ? 3.3f : 4.9f, z1 + 0.4f), V(1.2f, 0.1f, 0.4f), 0, 0.5f, false, true); } k.Box(trim, V(cx, open ? 8.3f : 5.8f, z1 + 0.08f), V(w, 0.5f, 0.14f), 0, 0.5f, true, true); Up(k, "Bag doors"); Sign(V(x0 + 66, 11.6f, z1 + 0.2f), 0, name, hex, 26, 1.5f);
            if (open) CarSolid(x0, z0, x1, z1); else Solid(x0, z0, x1, z1); Top(x0 - 4, z0 - 9, x1 + 4, z1 + 3, 0, 17);
        }

        /// A pier: a glass gallery upstairs where people wait, vans and bag rooms underneath. Its gates face east.
        public void Pier(float x0, float z0, float x1, float z1, string hex, string trimHex, AirHouse house = null, float[] gates = null)
        {
            var white = T("stucco", "#F4F5F6"); var navy = M(hex, 0.4f); var trim = M(trimHex, 0.5f); var frame = M("#2E3640", 0.5f); var steel = M("#C9CED3", 0.7f); var glow = G("#FFF6E2"); var dark = M("#2A2F35", 0.4f); float cx = (x0 + x1) / 2, back = x1 - 5; const float Up0 = 3.5f, H = 9;
            for (float a = z0; a < z1 - 0.1f; a += 74)
            {
                float b = Mathf.Min(a + 74, z1), cz = (a + b) / 2, l = b - a; if (z1 - b < 20) { b = z1; cz = (a + b) / 2; l = b - a; } var k = New();
                if (house != null) Gallery(k, x0, x1, a, b, Up0, H); else { k.Box(white, V((x0 + back) / 2, H / 2, cz), V(back - x0, H, l)); k.Box(white, V((back + x1) / 2, Up0 / 2, cz), V(x1 - back, Up0, l)); k.Box(M("#5C6C7E", 0.15f), V((back + x1) / 2, Up0 + 0.02f, cz), V(x1 - back, 0.05f, l)); k.Box(M("#F1F2F3", 0.2f), V((back + x1) / 2, H - 0.05f, cz), V(x1 - back, 0.1f, l), 0, 0.5f, false, true); k.Box(T("timber", "#B98A5A"), V(back + 0.05f, Up0 + 1.4f, cz), V(0.1f, 2.8f, l)); } k.Box(navy, V(cx, H + 0.3f, cz), V(x1 - x0 + 1.6f, 0.6f, l), 0, 0.5f, true, true); k.Box(trim, V(x1 + 0.82f, H + 0.3f, cz), V(0.06f, 0.36f, l));
                for (float z = a; z < b - 0.1f; z += 4) k.Box(frame, V(x1, (Up0 + H) / 2, z), V(0.2f, H - Up0, 0.12f)); foreach (float y in new[] { Up0 + 0.1f, Up0 + 3.4f }) k.Box(frame, V(x1, y, cz), V(0.2f, 0.12f, l), 0, 0.5f, true, true); if (b >= z1) { k.Box(white, V((house != null ? x0 + x1 : back + x1) / 2, (Up0 + H) / 2, z1 - 0.1f), V(x1 - (house != null ? x0 : back), H - Up0, 0.2f)); }
                Up(k, "Pier"); if (Clear != null) { k = New(); k.Quad(Clear, V(x1 + 0.03f, Up0, b), V(x1 + 0.03f, H, b), V(x1 + 0.03f, H, a), V(x1 + 0.03f, Up0, a), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(Clear, V(x1 + 0.03f, Up0, a), V(x1 + 0.03f, H, a), V(x1 + 0.03f, H, b), V(x1 + 0.03f, Up0, b), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); Up(k, "Pier glass", false); }
                k = New(true); for (float z = a + 3; z < b - 2; z += 5.4f)
                {
                    // Upstairs: seats in rows, lamps, a plant now and then, somebody's suitcase.
                    if (AtGate(gates, z)) k.Box(glow, V(x1 - 2.4f, H - 0.14f, z), V(0.3f, 0.04f, 3.6f), 0, 0.5f, false, true); else {
                    house?.Solid(x1 - 2.1f, z - 1.9f, x1 - 1.2f, z + 1.9f, Up0, Up0 + 1.1f);
                    for (int i = 0; i < 5; i++) { k.Box(M("#34506E", 0.25f), V(x1 - 1.6f, Up0 + 0.46f, z - 1.4f + i * 0.7f), V(0.56f, 0.1f, 0.6f), 0, 0.5f, true, true); k.Box(M("#34506E", 0.25f), V(x1 - 1.92f, Up0 + 0.8f, z - 1.4f + i * 0.7f), V(0.08f, 0.6f, 0.6f)); } k.Box(steel, V(x1 - 1.6f, Up0 + 0.2f, z), V(0.1f, 0.4f, 3.2f)); k.Box(glow, V(x1 - 2.4f, H - 0.14f, z), V(0.3f, 0.04f, 3.6f), 0, 0.5f, false, true); if (((int)z & 3) == 1) { k.Box(M(Boxes[(int)z % 6], 0.3f), V(x1 - 0.9f, Up0 + 0.4f, z + 1), V(0.3f, 0.62f, 0.44f)); } }
                    // Downstairs: doors, pipes, lamps, a dark window.
                    int n = Mathf.RoundToInt(z / 5.4f) % 4; if (n == 0) { k.Box(dark, V(x1 + 0.05f, 1.6f, z), V(0.12f, 3.0f, 3.4f)); for (int s = 0; s < 6; s++) k.Box(frame, V(x1 + 0.12f, 0.4f + s * 0.5f, z), V(0.04f, 0.04f, 3.3f)); } else if (n == 2) { k.Box(trim, V(x1 + 0.05f, 1.1f, z), V(0.1f, 2.1f, 1.0f)); k.Box(dark, V(x1 + 0.09f, 2.45f, z), V(0.2f, 0.12f, 0.6f)); k.Box(M("#33475A", 0.9f), V(x1 + 0.04f, 1.9f, z + 1.6f), V(0.08f, 1.0f, 1.4f)); } else { k.Box(steel, V(x1 + 0.3f, 1.0f, z), V(0.55f, 1.6f, 1.1f)); k.Tube(steel, V(x1 + 0.18f, 1.8f, z), V(x1 + 0.18f, Up0, z), 0.07f, 6); Solid(x1, z - 0.6f, x1 + 0.6f, z + 0.6f); } k.Box(glow, V(x1 + 0.25f, 3.15f, z + 2.2f), V(0.4f, 0.1f, 0.24f), 0, 0.5f, false, true);
                }
                for (float z = a + 8; z < b; z += 18) { k.Box(steel, V(cx - 3, H + 1.2f, z), V(5, 1.4f, 3.4f)); k.Cyl(dark, V(cx - 3, H + 1.9f, z), 1.1f, 0.3f, 12); } Up(k, "Pier gallery", false); if (b >= z1) break;
            }
            if (house != null)
            {
                house.Areas.Add(Rect.MinMaxRect(x0, z0 - 0.01f, x1, z1)); house.Floor(x0, z0 - 0.02f, x1, z1, Up0); house.Solid(x0, z0, x0 + 0.3f, z1, Up0, H); house.Solid(x1 - 0.15f, z0, x1, z1, Up0, H); house.Solid(x0, z1 - 0.2f, x1, z1, Up0, H); house.Solid(x0, z0, x0 + 2.4f, z0 + 0.2f, Up0, H); house.Solid(x1 - 0.3f, z0, x1, z0 + 0.2f, Up0, H); CarSolid(x0, z0, x1, z1);
            }
            else Solid(x0, z0, x1, z1); Top(x0, z0, x1, z1, 0, 10.6f);
        }

        /// Where a bridge turns on its column, and the door it reaches: a narrow plane's when nobody says which.
        public static (Vector3 hub, Vector3 door) BridgeEnds(float wall, float z, float nose, bool docked, AirSpec s)
        {
            float half = s?.Half ?? 1.88f, wide = Mathf.Max(0, half - 1.98f); return (V(wall + 3.4f, 4.0f, z - 11 - wide), docked ? V(nose + (s?.Entry ?? 5.35f), s != null && s.Floor > 1.9f ? s.Floor : 2.75f, z - half - 1.72f) : V(nose + 1.6f, 3.0f, z - 9.4f - wide));
        }
        /// How far along the bridge its legs and its steps are. The legs stand under the cab, so the way to the steps stays clear.
        const float LegsAt = 0.94f, StepsAt = 0.8f;
        /// The foot of the steps that go up to it, and the way you face to climb them.
        public static (Vector3 at, Vector3 up) BridgeFoot(float wall, float z, float nose, AirSpec s)
        {
            var (hub, door) = BridgeEnds(wall, z, nose, true, s); Vector3 a = hub + V(0, 1.3f, 0), b = door + V(0, 1.25f, 0), d = b - a; var q = Quaternion.LookRotation(d); var p = Vector3.Lerp(a, b, StepsAt) + q * V(-1.7f, 0, 0); var turn = Quaternion.Euler(0, q.eulerAngles.y, 0); p += turn * V(0, 0, -3.9f); p.y = 0; return (p, turn * Vector3.forward);
        }

        /// A jet bridge from the pier's wall to the plane's front left door. The plane faces west, its nose at 'nose'.
        public void Bridge(float wall, float z, float nose, string number, string hex, bool docked = true, AirSpec who = null)
        {
            var white = M("#E6E9EC", 0.45f); var steel = M("#8E969E", 0.55f); var dark = M("#2A2F35", 0.4f); var glass = M("#33475A", 0.88f); var trim = M(hex, 0.45f); var yellow = M("#E3B01F", 0.4f); var k = New(true); var (hub, door) = BridgeEnds(wall, z, nose, docked, who);
            k.Box(white, V(wall + 1.0f, 5.2f, hub.z), V(2.4f, 2.6f, 2.4f), 0, 0.5f, true, true); k.Cyl(steel, V(hub.x, 0, hub.z), 0.45f, 3.7f, 14, false); k.Cyl(white, V(hub.x, 3.7f, hub.z), 1.9f, 2.9f, 18); k.Cyl(trim, V(hub.x, 6.4f, hub.z), 1.95f, 0.3f, 18); k.Disc(white, V(hub.x, 3.7f, hub.z), 1.9f, 18);
            // Two tunnels, one sliding in the other, with ribs, windows and a rail on top.
            Vector3 a = hub + V(0, 1.3f, 0), b = door + V(0, 1.25f, 0); var d = b - a; float len = d.magnitude; var q = Quaternion.LookRotation(d); var mid = Vector3.Lerp(a, b, 0.55f); void Tunnel(Vector3 p, Vector3 r, float s) { var c = (p + r) / 2; float l = (r - p).magnitude; k.Box(white, c, V(2.0f * s, 2.5f * s, l), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(trim, c + q * V(e * 1.005f * s, -0.95f * s, 0), V(0.03f, 0.35f, l), q, Vector2.one, true, true); int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.7f)); for (int i = 0; i < n; i++) { k.Box(glass, c + q * V(e * 1.005f * s, 0.25f, (i + 0.5f - n / 2f) * l / n), V(0.03f, 0.85f, 0.9f), q, Vector2.one, true, true); k.Box(steel, c + q * V(e * 1.02f * s, 0, (i - n / 2f) * l / n), V(0.05f, 2.5f * s, 0.08f), q, Vector2.one, true, true); } } }
            Tunnel(a, Vector3.Lerp(a, b, 0.62f), 1.12f); Tunnel(mid, b, 1);
            // The cab turns to meet the door, with a black folding hood; the wheels it drives on; steps down to the ramp.
            var cab = door + V(0, 1.25f, 0.2f); k.Box(white, cab, V(3.0f, 2.8f, 2.4f), 0, 0.5f, true, true); k.Box(glass, cab + V(1.52f, 0.35f, 0), V(0.04f, 1.1f, 1.6f)); if (docked) for (int i = 0; i < 4; i++) k.Box(dark, cab + V(0, 0.05f, 1.2f + i * 0.12f), V(2.9f - i * 0.1f, 2.7f - i * 0.1f, 0.09f), 0, 0.5f, true, true); else k.Box(dark, cab + V(0, 0, 1.25f), V(2.2f, 2.4f, 0.1f));
            var leg = Vector3.Lerp(a, b, LegsAt); foreach (int e in new[] { -1, 1 }) { var p = leg + q * V(e * 1.25f, 0, 0); p.y = 0; k.Box(steel, p + V(0, 1.9f, 0), V(0.32f, 3.2f, 0.32f), q.eulerAngles.y); k.Tube(dark, p + V(0, 0.42f, 0) - q * V(0.2f, 0, 0), p + V(0, 0.42f, 0) + q * V(0.2f, 0, 0), 0.42f, 14); k.Box(yellow, p + V(0, 0.95f, 0), V(0.5f, 0.25f, 0.9f), q.eulerAngles.y, 0.5f, true, true); } k.Box(steel, V(leg.x, leg.y - 1.55f, leg.z), V(2.9f, 0.3f, 0.4f), q.eulerAngles.y, 0.5f, true, true); float yaw = q.eulerAngles.y;
            { var s = Vector3.Lerp(a, b, StepsAt) + q * V(-1.7f, 0, 0); float y = s.y - 1.2f; k.Box(steel, V(s.x, y, s.z), V(1.2f, 0.08f, 1.2f), yaw, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(steel, V(s.x, y - (i + 1) * y / 10, s.z) + Quaternion.Euler(0, yaw, 0) * V(0, 0, -0.75f - i * 0.28f), V(0.9f, 0.05f, 0.28f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var o = Quaternion.Euler(0, yaw, 0) * V(e * 0.46f, 0, 0); k.Tube(yellow, V(s.x, y + 1, s.z) + o, V(s.x, 1.1f, s.z) + o + Quaternion.Euler(0, yaw, 0) * V(0, 0, -3.1f), 0.03f, 5); } }
            Up(k, "Jet bridge"); Sign(V(wall + 0.12f, 7.8f, z), 90, number, hex, 1.8f, 1.5f); Solid(hub.x - 0.5f, hub.z - 0.5f, hub.x + 0.5f, hub.z + 0.5f); foreach (int e in new[] { -1, 1 }) { var p = leg + q * V(e * 1.25f, 0, 0); Solid(p.x - 0.5f, p.z - 0.5f, p.x + 0.5f, p.z + 0.5f); } Top(wall, Mathf.Min(hub.z, door.z) - 2, Mathf.Max(hub.x, door.x) + 1.5f, Mathf.Max(hub.z, door.z) + 1.5f, 2.4f, 6.8f);
        }

        /// What's on a screen up in the cab: the radar in the middle, who's coming and going on the left, wind and weather on the right.
        static void CabScreen(Kit k, Vector3 c, Vector3 into, Vector3 right, float wide, int which, int seed)
        {
            float yaw = Quaternion.LookRotation(into).eulerAngles.y; Vector3 P(float x, float y) => c + right * (x * wide) + V(0, y * 0.36f, 0);
            void Bar(string hex, float x, float y, float w, float h) => k.Box(G(hex), P(x, y), V(w * wide, h * 0.36f, 0.006f), yaw, 0.5f, true, true);
            if (which == 0)
            {
                foreach (float r in new[] { 0.2f, 0.44f }) for (int i = 0; i < 18; i++) { float a = i * 20 * Mathf.Deg2Rad, b = a + 20 * Mathf.Deg2Rad; k.Tube(G("#1F6B47"), c + right * (Mathf.Sin(a) * r * 0.36f) + V(0, Mathf.Cos(a) * r * 0.36f, 0), c + right * (Mathf.Sin(b) * r * 0.36f) + V(0, Mathf.Cos(b) * r * 0.36f, 0), 0.0025f, 3, false); }
                float turn = (seed * 67 % 360) * Mathf.Deg2Rad; k.Tube(G("#3DDC97"), c, c + right * (Mathf.Sin(turn) * 0.16f) + V(0, Mathf.Cos(turn) * 0.16f, 0), 0.003f, 3, false); Bar("#8FE8C0", 0, 0, 0.012f, 0.34f);
                for (int i = 0; i < 7; i++) Bar(i == 2 ? "#F2C230" : "#3DDC97", -0.4f + (i * 37 + seed * 13) % 80 / 100f, -0.38f + (i * 23 + seed * 29) % 76 / 100f, 0.03f, 0.045f);
            }
            else if (which < 0) for (int i = 0; i < 7; i++) { float y = 0.38f - i * 0.125f; Bar(i == 0 ? "#F2C230" : "#CFE3FF", -0.27f, y, 0.3f, 0.05f); if (i > 0) { Bar("#7FA8D8", 0.08f, y, 0.24f - (i * 5 + seed) % 3 * 0.05f, 0.05f); Bar((i + seed) % 3 == 0 ? "#F2C230" : "#3DDC97", 0.37f, y, 0.12f, 0.05f); } }
            else { Bar("#F2C230", -0.2f, 0.38f, 0.44f, 0.05f); for (int i = 0; i < 12; i++) { float h = 0.14f + (i * 31 + seed * 17) % 37 / 100f; Bar(i > 8 ? "#F2B93A" : "#4FA3E8", -0.4f + i * 0.072f, -0.4f + h / 2, 0.05f, h); } Bar("#CFE3FF", 0.3f, 0.3f, 0.2f, 0.12f); Bar("#7FA8D8", -0.2f, 0.27f, 0.44f, 0.03f); Bar("#7FA8D8", -0.24f, 0.21f, 0.36f, 0.03f); }
        }

        // ---------- The tower ----------

        /// A control tower: a base building, a ribbed shaft that narrows and flares, and a glass cab with the desks in it.
        /// The dish on its roof is made to be turned.
        public Transform Tower(Vector3 at, float high, float r, string hex, string name, AirHouse house = null)
        {
            var conc = T("concrete", "#DEDBD3"); var rib = M("#EEF0F2", 0.35f); var frame = M("#2E3640", 0.5f); var trim = M(hex, 0.45f); var steel = M("#9BA3AB", 0.6f); var glass = M("#33475A", 0.9f); var glow = G("#FFF6E2"); var dark = M("#22262B", 0.4f); var k = New(); const int N = 12;
            // The base: rooms for the approach radar, with a door and a line of windows.
            float bw = r * 1.25f, bd = r * 1.05f; if (house == null) { k.Box(conc, at + V(0, 2.1f, 0), V(bw * 2, 4.2f, bd * 2)); k.Box(trim, at + V(0, 4.3f, 0), V(bw * 2 + 0.6f, 0.4f, bd * 2 + 0.6f), 0, 0.5f, true, true); } else { TowerRules(house, at, bw, bd, r * 0.506f, high + 0.45f, r * 0.9f); TowerCore(k, at, bw, bd, r * 0.506f, high, high + 0.45f, r * 0.9f, hex); foreach (int e in new[] { -1, 1 }) { k.Box(trim, at + V(0, 4.3f, e * (bd + 0.15f)), V(bw * 2 + 0.6f, 0.4f, 0.3f), 0, 0.5f, true, true); k.Box(trim, at + V(e * (bw + 0.15f), 4.3f, 0), V(0.3f, 0.4f, bd * 2), 0, 0.5f, true, true); } } foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) k.Box(glass, at + V(bw * (i - 1) * 0.6f, 2.6f, e * (bd + 0.02f)), V(bw * 0.42f, 1.1f, 0.06f)); } if (house == null) k.Box(frame, at + V(bw + 0.03f, 1.15f, 0), V(0.08f, 2.3f, 1.5f)); k.Box(glow, at + V(bw + 0.5f, 2.9f, 0), V(0.9f, 0.12f, 2.2f), 0, 0.5f, false, true); k.Box(rib, at + V(bw + 0.55f, 3.02f, 0), V(1.2f, 0.14f, 2.6f), 0, 0.5f, true, true);
            // The shaft.
            float rs = r * 0.44f; k.Cyl(conc, at + V(0, 4.2f, 0), rs * 1.15f, high - 6.4f, N * 2, false, 0.5f, rs); k.Cyl(conc, at + V(0, high - 2.2f, 0), rs, 2.2f, N * 2, false, 0.5f, r * 0.98f); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; Vector3 o = V(Mathf.Sin(a), 0, Mathf.Cos(a)); k.Tube(rib, at + o * rs * 1.18f + V(0, 4.3f, 0), at + o * rs * 1.03f + V(0, high - 2.2f, 0), 0.1f, 5, false); k.Tube(rib, at + o * rs * 1.03f + V(0, high - 2.2f, 0), at + o * r + V(0, high, 0), 0.1f, 5, false); }
            for (float y = 8; y < high - 4; y += 4.4f) k.Box(glass, at + V(rs * 1.08f, y, 0), V(0.3f, 2.2f, 0.7f));
            // The balcony round the cab, its rail, the cab's floor.
            if (house == null) k.Cyl(trim, at + V(0, high, 0), r * 1.16f, 0.45f, N * 2); else { k.Cyl(trim, at + V(0, high, 0), r * 1.16f, 0.45f, N * 2, false); Slice(k, trim, at + V(0, high + 0.45f, 0), r * 0.9f, r * 1.16f, 0, 360, true); } if (house == null) k.Disc(trim, at + V(0, high, 0), r * 1.16f, N * 2); for (int i = 0; i < N * 2; i++) { float a = i * Mathf.PI / N, b = a + Mathf.PI / N; Vector3 p = at + V(Mathf.Sin(a) * r * 1.12f, high + 0.45f, Mathf.Cos(a) * r * 1.12f), q = at + V(Mathf.Sin(b) * r * 1.12f, high + 0.45f, Mathf.Cos(b) * r * 1.12f); k.Tube(steel, p, p + V(0, 1.05f, 0), 0.03f, 4, false); foreach (float y in new[] { 0.55f, 1.05f }) k.Tube(steel, p + V(0, y, 0), q + V(0, y, 0), 0.025f, 4, false); }
            // Glass leaning outward, eight-sided like the real ones, so the screens don't mirror in it.
            const int S = 8; float y0 = high + 0.45f, y1 = y0 + 0.95f, y2 = y0 + 3.9f, r0 = r * 0.90f, r1 = r * 1.06f; Vector3 C(int i, float q, float y) { float a = (i + 0.5f) * Mathf.PI * 2 / S; return at + V(Mathf.Sin(a) * q, y, Mathf.Cos(a) * q); }
            for (int i = 0; i < S; i++) { Both(k, rib, C(i, r0, y0), C(i, r0, y1), C(i + 1, r0, y1), C(i + 1, r0, y0)); k.Tube(frame, C(i, r0, y1), C(i, r1, y2), 0.09f, 6); k.Tube(frame, C(i, r0, y1), C(i + 1, r0, y1), 0.07f, 5); }
            k.Cyl(rib, at + V(0, y2, 0), r1 * 1.1f, 0.3f, N * 2); k.Disc(rib, at + V(0, y2, 0), r1 * 1.1f, N * 2); if (house != null) { var quiet = M("#39414B", 0.1f); Slice(k, quiet, at + V(0, y2 - 0.01f, 0), 0, r1 * 1.12f, 0, 360, false); foreach (float q in new[] { 0.42f, 0.8f }) k.Ring(G("#8FC1E8"), at + V(0, y2 - 0.08f, 0), r1 * q, 0.05f, 40, 0, 360, true); for (int i = 0; i < 16; i++) { var a = Quaternion.Euler(0, i * 22.5f, 0); k.Box(M("#4A535E", 0.2f), at + a * V(0, 0, r1 * 0.6f) + V(0, y2 - 0.05f, 0), V(0.08f, 0.08f, r1 * 0.72f), i * 22.5f, 0.5f, false, true); } } k.Cyl(trim, at + V(0, y2 + 0.3f, 0), r1 * 1.12f, 0.5f, N * 2); k.Cyl(conc, at + V(0, y2 + 0.8f, 0), r * 0.5f, 1.4f, N); Up(k, "Control tower");
            // Inside the cab: a ring of desks with screens that glow, chairs, two lamps; on the roof aerials and a red light.
            k = New(true); if (house == null) k.Disc(M("#4A5260", 0.2f), at + V(0, y0 + 0.03f, 0), r0, N * 2); for (int i = 0; i < S; i++) { float a = (i + 1) * Mathf.PI * 2 / S, yaw = a * Mathf.Rad2Deg; var o = V(Mathf.Sin(a), 0, Mathf.Cos(a)); var side = V(o.z, 0, -o.x); if (i == 4 || house != null && i == 0) continue; float dr = r0 * (house != null ? 0.82f : 0.72f), w = r0 * 0.56f; k.Box(M("#8A8F96", 0.3f), at + o * dr + V(0, y0 + 0.42f, 0), V(w, 0.84f, 0.75f), yaw, 0.5f); for (int s = -1; s <= 1; s++) { var p = at + o * (dr + 0.12f) + side * s * w * 0.3f + V(0, y0 + 1.12f, 0); k.Box(dark, p, V(w * 0.28f, 0.42f, 0.06f), yaw, 0.5f, true, true); k.Box(G(house != null ? s == 0 ? "#0C2A1C" : "#10233A" : s == 0 ? "#2FBF7A" : "#3E8FD8"), p - o * 0.04f, V(w * 0.25f, 0.36f, 0.02f), yaw, 0.5f, true, true); if (house != null) CabScreen(k, p - o * 0.052f, o, side, w * 0.25f, s, i); } if (house == null && i % 2 == 0) { var c = at + o * (dr - 0.95f) + V(0, y0, 0); k.Cyl(dark, c, 0.05f, 0.5f, 6); k.Box(M("#2D4A6A", 0.2f), c + V(0, 0.52f, 0), V(0.5f, 0.1f, 0.5f), yaw, 0.5f, true, true); k.Box(M("#2D4A6A", 0.2f), c - o * 0.24f + V(0, 0.88f, 0), V(0.48f, 0.6f, 0.08f), yaw, 0.5f, true, true); } }
            k.Cyl(glow, at + V(0, y2 - 0.12f, 0), 0.5f, 0.08f, 12); for (int i = 0; i < 5; i++) { float a = i * 1.26f + 0.4f; var p = at + V(Mathf.Sin(a) * r * 0.85f, y2 + 0.8f, Mathf.Cos(a) * r * 0.85f); k.Tube(i % 2 == 0 ? rib : steel, p, p + V(0, 2.2f + i % 3 * 1.3f, 0), 0.045f, 5); if (i % 2 == 1) for (int s = 0; s < 3; s++) k.Tube(steel, p + V(-0.4f, 1.2f + s * 0.5f, 0), p + V(0.4f, 1.2f + s * 0.5f, 0), 0.02f, 4, false); } k.Tube(steel, at + V(r * 0.7f, y2 + 0.8f, 0), at + V(r * 0.7f, y2 + 7.4f, 0), 0.07f, 6); k.Dome(G("#FF3B30"), at + V(r * 0.7f, y2 + 7.4f, 0), 0.3f, 0.34f, 10, 3); Up(k, "Tower cab", false);
            if (Clear != null) { k = New(); for (int i = 0; i < S; i++) { Vector3 a = C(i, r0, y1), b = C(i, r1, y2), c = C(i + 1, r1, y2), d = C(i + 1, r0, y1); k.Quad(Clear, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(Clear, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } Up(k, "Tower glass", false); }
            Sign(at + V(bw + 0.06f, 3.75f, 0), 90, name, hex, bw * 1.3f, 0.6f); if (house != null) CarSolid(at.x - bw, at.z - bd, at.x + bw, at.z + bd); else Solid(at.x - bw, at.z - bd, at.x + bw, at.z + bd); Top(at.x - bw, at.z - bd, at.x + bw, at.z + bd, 0, 4.6f); Top(at.x - rs * 1.1f, at.z - rs * 1.1f, at.x + rs * 1.1f, at.z + rs * 1.1f, 0, high); Top(at.x - r, at.z - r, at.x + r, at.z + r, high - 1, high + 8);
            return Dish(at + V(0, y2 + 2.2f, 0), r * 0.8f, r * 0.22f);
        }
    }
}
