using UnityEngine;

namespace PocketPet
{
    /// Everything that works on an airport ramp, at real size: pushback tugs, baggage tractors and carts, belt loaders,
    /// boarding stairs, fuel and catering trucks, ground power, cargo dollies, the fire engine, the yellow follow-me car,
    /// cones and chocks. Each is drawn into a kit standing at a spot, nose along its yaw.
    public class RampGear
    {
        readonly Kit k; readonly Vector3 o; readonly Quaternion q; readonly float yaw;
        RampGear(Kit kit, Vector3 at, float turn) { k = kit; o = at; yaw = turn; q = Quaternion.Euler(0, turn, 0); }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material M(string hex, float shine = 0.45f) => Shapes.Mat(Shapes.Hex(hex), shine);
        static Material Tire => M("#1A1B1D", 0.2f);
        static Material Hub => M("#C9CDD2", 0.6f);
        static Material Dark => M("#2A2E34", 0.4f);
        static Material Steel => M("#9BA2AA", 0.6f);
        static Material Glass => M("#1D2A36", 0.92f);
        static Material White => M("#F1F2F3", 0.5f);
        static Material Yellow => M("#F0B92B", 0.45f);
        static Material Red => M("#C4291F", 0.6f);
        static Material Amber => Shapes.Glow(Shapes.Hex("#FF9E2C"));
        static Material Lens => Shapes.Glow(Shapes.Hex("#FFF4D6"));
        static Material TailLens => Shapes.Glow(Shapes.Hex("#B3241C"));

        Vector3 P(float x, float y, float z) => o + q * V(x, y, z);
        void Box(Material m, float x, float y, float z, float sx, float sy, float sz, bool bottom = false) => k.Box(m, P(x, y, z), V(sx, sy, sz), yaw, 0.5f, true, bottom);
        void Tilt(Material m, Vector3 at, Vector3 size, float pitch, float turn = 0) => k.Box(m, P(at.x, at.y, at.z), size, q * Quaternion.Euler(pitch, turn, 0), Vector2.one * 0.5f, true, true);
        void Rod(Material m, Vector3 a, Vector3 b, float r, int sides = 8) => k.Tube(m, P(a.x, a.y, a.z), P(b.x, b.y, b.z), r, sides);

        /// A side view drawn as corners (z, y), pushed out to a width: cabs, hoods and bodies with real slopes.
        void Cut(Material side, Material top, float half, float x, params (float z, float y)[] p)
        {
            int n = p.Length; float area = 0; for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.z * b.y - b.z * a.y; }
            // The sides fan out from a spot low down, which every corner can be seen from, also past a dip for a seat.
            var mid = new Vector2(0, 99); foreach (var c in p) mid = new Vector2(mid.x + c.z / n, Mathf.Min(mid.y, c.y)); mid.y += 0.02f;
            for (int i = 0; i < n; i++)
            {
                var a = p[i]; var b = p[(i + 1) % n]; if (area < 0) (a, b) = (b, a);
                k.Face(top, P(x - half, a.y, a.z), P(x + half, a.y, a.z), P(x + half, b.y, b.z), P(x - half, b.y, b.z), Vector2.one * 0.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 c = P(x + s * half, mid.y, mid.x), d = P(x + s * half, a.y, a.z), e = P(x + s * half, b.y, b.z);
                    if (s > 0) k.Tri(side, c, e, d, Vector2.zero, Vector2.up, Vector2.one); else k.Tri(side, c, d, e, Vector2.zero, Vector2.up, Vector2.one);
                }
            }
        }

        void Wheel(float x, float z, float r, float w)
        {
            float s = Mathf.Sign(x); Rod(Tire, V(x - w / 2, r, z), V(x + w / 2, r, z), r, 16); Rod(Hub, V(x, r, z), V(x + s * (w / 2 + 0.015f), r, z), r * 0.55f, 12); Rod(Dark, V(x, r, z), V(x + s * (w / 2 + 0.04f), r, z), r * 0.18f, 8);
        }
        void Wheels(float half, float r, float w, params float[] zs) { foreach (float z in zs) foreach (int s in new[] { -1, 1 }) Wheel(s * half, z, r, w); }
        void Beacon(float x, float y, float z) { k.Cyl(Dark, P(x, y, z), 0.07f, 0.05f, 10); k.Cyl(Amber, P(x, y + 0.05f, z), 0.055f, 0.11f, 10); }
        void Lamps(float half, float y, float front, float back) { foreach (int s in new[] { -1, 1 }) { Box(Lens, s * half, y, front, 0.2f, 0.13f, 0.03f); Box(TailLens, s * half, y, back, 0.16f, 0.12f, 0.03f); } }
        void Mirror(float half, float y, float z) { foreach (int s in new[] { -1, 1 }) { Rod(Dark, V(s * half, y - 0.1f, z), V(s * (half + 0.2f), y, z + 0.06f), 0.02f, 6); Box(Dark, s * (half + 0.24f), y, z + 0.06f, 0.07f, 0.34f, 0.2f, true); } }

        /// A truck cab: sloped windscreen, side windows, doors, grille, mirrors. Front of it at z, floor at y.
        void Cab(Material paint, float half, float y, float z, float deep, float tall)
        {
            Cut(paint, paint, half, 0, (z - deep, y), (z - deep, y + tall), (z - 0.42f, y + tall), (z, y + tall * 0.5f), (z + 0.04f, y));
            Tilt(Glass, V(0, y + tall * 0.745f, z - 0.2f), V(half * 2 - 0.22f, Mathf.Sqrt(0.176f + tall * tall * 0.25f) * 0.82f, 0.03f), -Mathf.Atan2(0.42f, tall * 0.5f) * Mathf.Rad2Deg);
            foreach (int s in new[] { -1, 1 })
            {
                Box(Glass, s * half, y + tall * 0.72f, z - deep * 0.56f, 0.03f, tall * 0.34f, deep * 0.52f); Box(Dark, s * half, y + tall * 0.44f, z - deep * 0.72f, 0.04f, 0.04f, 0.16f);
                Box(Dark, s * half, y + tall * 0.45f, z - deep * 0.26f, 0.012f, tall * 0.84f, 0.018f); Box(Dark, s * half, y + tall * 0.45f, z - deep * 0.86f, 0.012f, tall * 0.84f, 0.018f); Box(Dark, s * (half - 0.12f), y - 0.16f, z - deep * 0.56f, 0.24f, 0.05f, 0.5f);
                Rod(Dark, V(s * 0.1f, y + tall * 0.56f, z - 0.05f), V(s * (half * 0.75f), y + tall * 0.62f, z - 0.1f), 0.012f, 5);
            }
            Box(Dark, 0, y + tall * 0.3f, z + 0.035f, half * 1.3f, tall * 0.2f, 0.03f); for (int i = 0; i < 3; i++) Box(Steel, 0, y + tall * (0.24f + i * 0.06f), z + 0.055f, half * 1.25f, 0.02f, 0.02f);
            Box(Dark, 0, y - 0.02f, z + 0.08f, half * 2 + 0.04f, 0.24f, 0.18f, true); foreach (int s in new[] { -1, 1 }) Box(Lens, s * half * 0.82f, y + tall * 0.17f, z + 0.045f, 0.24f, 0.15f, 0.03f);
            Mirror(half, y + tall * 0.7f, z - 0.36f);
        }

        // ---------- The vehicles ----------

        /// The flat, heavy tractor that pushes an airliner back, with its tow bar out in front.
        public static void Pushback(Kit kit, Vector3 at, float turn, bool bar = true)
        {
            var g = new RampGear(kit, at, turn); var body = White; var trim = Yellow;
            g.Cut(body, body, 1.32f, 0, (-3.1f, 0.42f), (-3.1f, 1.18f), (-1.0f, 1.26f), (2.75f, 1.12f), (3.1f, 0.9f), (3.1f, 0.42f)); g.Box(trim, 0, 0.66f, 0, 2.68f, 0.2f, 6.24f); g.Box(Dark, 0, 0.36f, 0, 2.3f, 0.3f, 5.8f);
            g.Wheels(1.14f, 0.56f, 0.42f, -1.95f, 1.95f); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -1.95f, 1.95f }) g.Box(Dark, s * 1.31f, 1.0f, z, 0.06f, 0.1f, 1.36f);
            // The low glass cab at the back, a seat and a wheel in it.
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -2.7f, -1.2f }) g.Box(Dark, s * 0.86f, 1.6f, z, 0.08f, 0.8f, 0.08f); g.Box(Dark, 0, 2.02f, -1.95f, 1.94f, 0.08f, 1.72f, true); g.Box(Glass, 0, 1.6f, -1.2f, 1.6f, 0.7f, 0.03f); g.Box(Glass, 0, 1.6f, -2.72f, 1.6f, 0.7f, 0.03f);
            g.Box(Dark, 0.1f, 1.38f, -2.2f, 0.55f, 0.16f, 0.5f); g.Box(Dark, 0.1f, 1.7f, -2.45f, 0.55f, 0.6f, 0.12f); g.Rod(Dark, V(0.1f, 1.2f, -1.4f), V(0.1f, 1.62f, -1.62f), 0.03f, 6); g.Rod(Dark, V(0.1f, 1.6f, -1.61f), V(0.1f, 1.63f, -1.63f), 0.19f, 14); g.Beacon(0.6f, 2.06f, -2.4f);
            // Hatches and grilles on the long hood, hazard stripes on both ends.
            for (int i = 0; i < 3; i++) g.Tilt(Dark, V(0, 1.245f - i * 0.04f, -0.2f + i * 1.05f), V(1.5f, 0.015f, 0.8f), 2.1f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 7; i++) g.Box(i % 2 == 0 ? Dark : trim, -1.14f + i * 0.38f, 0.56f, e * 3.12f, 0.38f, 0.22f, 0.03f); g.Lamps(1.02f, 0.92f, 3.02f, -3.12f);
            if (!bar) return; g.Rod(trim, V(0, 0.5f, 3.1f), V(0, 0.42f, 7.3f), 0.075f, 10); g.Rod(Dark, V(-0.34f, 0.42f, 7.3f), V(0.34f, 0.42f, 7.3f), 0.06f, 8); foreach (int s in new[] { -1, 1 }) { g.Wheel(s * 0.3f, 5.1f, 0.17f, 0.1f); g.Rod(Red, V(s * 0.3f, 0.42f, 7.3f), V(s * 0.3f, 0.42f, 7.62f), 0.05f, 8); }
        }

        /// The little tractor that pulls baggage, and as many carts behind it as you like.
        public static void BagTrain(Kit kit, Vector3 at, float turn, int carts, int seed, string color = "#F0B92B")
        {
            var g = new RampGear(kit, at, turn); var body = M(color); var rng = new System.Random(seed);
            g.Cut(body, body, 0.66f, 0, (-1.35f, 0.34f), (-1.35f, 0.92f), (-0.25f, 0.92f), (-0.18f, 0.6f), (0.28f, 0.6f), (0.34f, 1.06f), (1.25f, 0.98f), (1.38f, 0.78f), (1.38f, 0.34f)); g.Box(Dark, 0, 0.32f, 0, 1.1f, 0.2f, 2.5f);
            g.Wheels(0.62f, 0.33f, 0.22f, -0.86f, 0.92f); g.Box(Dark, 0, 0.98f, -0.52f, 0.95f, 0.14f, 0.44f); g.Box(Dark, 0, 1.24f, -0.76f, 0.95f, 0.42f, 0.1f); g.Rod(Dark, V(0.22f, 1.0f, 0.36f), V(0.22f, 1.26f, 0.12f), 0.025f, 6); g.Rod(Dark, V(0.22f, 1.25f, 0.13f), V(0.22f, 1.28f, 0.1f), 0.17f, 14);
            foreach (int s in new[] { -1, 1 }) { g.Rod(Dark, V(s * 0.6f, 0.9f, -1.1f), V(s * 0.6f, 1.98f, -1.1f), 0.03f, 6); g.Rod(Dark, V(s * 0.6f, 1.02f, 0.5f), V(s * 0.6f, 1.98f, 0.3f), 0.03f, 6); } g.Box(White, 0, 2.02f, -0.4f, 1.36f, 0.07f, 1.66f, true); g.Beacon(0, 2.06f, -0.9f); g.Lamps(0.46f, 0.76f, 1.4f, -1.37f); for (int i = 0; i < 4; i++) g.Box(Dark, 0, 0.5f + i * 0.07f, 1.4f, 0.6f, 0.03f, 0.02f);
            string[] bags = { "#26282E", "#7A1F24", "#1F3E6B", "#5E4B8B", "#3B5D3A", "#B98350", "#8E949C", "#2E6E73" };
            for (int c = 0; c < carts; c++)
            {
                float z = -3.35f - c * 3.25f; g.Rod(Dark, V(0, 0.36f, z + 1.2f), V(0, 0.36f, z + 2.05f), 0.035f, 6); g.Box(Steel, 0, 0.46f, z, 1.44f, 0.09f, 2.4f, true); g.Wheels(0.56f, 0.21f, 0.12f, z - 0.82f, z + 0.82f);
                // Four posts, a canopy, a rail along each side, and bags in two layers.
                foreach (int s in new[] { -1, 1 }) { foreach (float e in new[] { -1.15f, 1.15f }) g.Rod(Steel, V(s * 0.69f, 0.5f, z + e), V(s * 0.69f, 1.85f, z + e), 0.028f, 6); g.Rod(Steel, V(s * 0.69f, 0.78f, z - 1.15f), V(s * 0.69f, 0.78f, z + 1.15f), 0.02f, 6); }
                g.Cut(body, body, 0.76f, 0, (z - 1.24f, 1.84f), (z - 1.24f, 1.92f), (z, 2.0f), (z + 1.24f, 1.92f), (z + 1.24f, 1.84f)); foreach (int e in new[] { -1, 1 }) g.Box(Steel, 0, 1.0f, z + e * 1.17f, 1.4f, 1.0f, 0.03f);
                if (c % 3 == 2) continue;
                for (int i = 0; i < 8; i++)
                {
                    float h = 0.28f + (float)rng.NextDouble() * 0.2f, bx = i % 2 == 0 ? -0.33f : 0.33f, bz = z - 0.78f + i / 2 % 2 * 0.78f + (i >= 4 ? 0.36f : 0), by = i < 4 ? 0.51f : 0.94f; var m = M(bags[rng.Next(bags.Length)], 0.3f);
                    g.Tilt(m, V(bx, by + h / 2, bz), V(0.52f, h, 0.68f), 0, rng.Next(-9, 10)); g.Box(Dark, bx, by + h + 0.02f, bz, 0.05f, 0.04f, 0.2f);
                }
            }
        }

        /// A belt loader with its belt up at a hold door ('high' over the ground), a rail along it.
        public static void BeltLoader(Kit kit, Vector3 at, float turn, float high = 2.3f, bool bags = true)
        {
            var g = new RampGear(kit, at, turn); var body = White;
            g.Cut(body, body, 0.98f, 0, (-3.2f, 0.4f), (-3.2f, 0.82f), (2.4f, 0.82f), (2.75f, 0.66f), (2.75f, 0.4f)); g.Box(Yellow, 0, 0.5f, -0.2f, 2.0f, 0.12f, 5.9f); g.Box(Dark, 0, 0.36f, -0.2f, 1.6f, 0.24f, 5.4f); g.Wheels(0.9f, 0.4f, 0.26f, -2.1f, 1.7f);
            g.Box(Dark, 0.66f, 1.02f, 0.9f, 0.5f, 0.16f, 0.5f); g.Box(Dark, 0.66f, 1.3f, 0.66f, 0.5f, 0.5f, 0.1f); g.Rod(Dark, V(0.66f, 0.8f, 1.7f), V(0.66f, 1.3f, 1.44f), 0.025f, 6); g.Rod(Dark, V(0.66f, 1.29f, 1.45f), V(0.66f, 1.32f, 1.42f), 0.18f, 14); g.Lamps(0.78f, 0.7f, 2.72f, -3.22f); g.Beacon(0.86f, 0.82f, -2.9f);
            Vector3 low = V(-0.3f, 0.95f, -4.1f), top = V(-0.3f, high, 3.9f); var d = top - low; float len = d.magnitude, pitch = -Mathf.Atan2(d.y, d.z) * Mathf.Rad2Deg; var mid = (low + top) / 2;
            g.Tilt(Steel, mid, V(1.0f, 0.2f, len), pitch); g.Tilt(Dark, mid + V(0, 0.11f, 0), V(0.74f, 0.03f, len - 0.1f), pitch); for (int i = 0; i < 12; i++) g.Tilt(M("#454B53", 0.3f), Vector3.Lerp(low, top, (i + 0.5f) / 12) + V(0, 0.13f, 0), V(0.72f, 0.02f, 0.05f), pitch);
            foreach (float t in new[] { 0.32f, 0.62f }) foreach (int s in new[] { -1, 1 }) g.Rod(Dark, V(-0.3f + s * 0.4f, 0.8f, Mathf.Lerp(low.z, top.z, t) - 0.5f), Vector3.Lerp(low, top, t) + V(s * 0.4f, -0.05f, 0), 0.05f, 8);
            for (int i = 1; i < 7; i++) { var p = Vector3.Lerp(low, top, i / 7f) + V(-0.52f, 0, 0); g.Rod(Yellow, p, p + V(0, 0.85f, 0), 0.02f, 6); } g.Rod(Yellow, Vector3.Lerp(low, top, 1 / 7f) + V(-0.52f, 0.85f, 0), Vector3.Lerp(low, top, 6 / 7f) + V(-0.52f, 0.85f, 0), 0.025f, 6);
            if (bags) foreach (var (t, c) in new[] { (0.3f, "#7A1F24"), (0.55f, "#1F3E6B"), (0.8f, "#26282E") }) g.Tilt(M(c, 0.3f), Vector3.Lerp(low, top, t) + V(0, 0.33f, 0), V(0.46f, 0.36f, 0.64f), pitch);
        }

        /// A stairs truck: a cab in front, and steps climbing over it to a door 'high' up. The landing points along the yaw.
        public static void Stairs(Kit kit, Vector3 at, float turn, float high, string color)
        {
            var g = new RampGear(kit, at, turn); var paint = M(color, 0.55f); float run = high / 0.62f, z0 = -run / 2 - 1.2f, z1 = z0 + run;
            g.Box(Dark, 0, 0.62f, -0.2f, 1.7f, 0.3f, run + 1.2f); g.Wheels(0.88f, 0.42f, 0.28f, z0 + 1.1f, z1 - 0.6f); g.Cab(paint, 0.98f, 0.5f, z1 + 0.9f, 1.5f, 1.5f); g.Beacon(0.7f, 2.0f, z1 + 0.1f);
            int steps = Mathf.RoundToInt(high / 0.19f); for (int i = 0; i < steps; i++) { float t = (i + 1f) / steps; g.Box(Steel, 0, high * t - 0.02f, Mathf.Lerp(z0, z1, t) - 0.15f, 1.36f, 0.045f, 0.32f, true); g.Box(Yellow, 0, high * t + 0.004f, Mathf.Lerp(z0, z1, t) - 0.29f, 1.36f, 0.012f, 0.04f); }
            foreach (int s in new[] { -1, 1 })
            {
                var a = V(s * 0.74f, 0.12f, z0 - 0.1f); var b = V(s * 0.74f, high - 0.1f, z1); g.Rod(paint, a, b, 0.1f, 8); g.Tilt(paint, (a + b) / 2 + V(0, 0.42f, 0), V(0.04f, 0.62f, (b - a).magnitude), -Mathf.Atan2(b.y - a.y, b.z - a.z) * Mathf.Rad2Deg); g.Rod(Steel, a + V(0, 1.05f, 0), b + V(0, 1.05f, 0), 0.032f, 8);
                for (int i = 0; i <= 6; i++) { var p = Vector3.Lerp(a, b, i / 6f); g.Rod(Steel, p, p + V(0, 1.05f, 0), 0.022f, 6); } g.Rod(Steel, V(s * 0.74f, 0.7f, z1 - 0.5f), b, 0.07f, 8); g.Rod(Steel, V(s * 0.74f, 0.7f, z0 + 1.6f), Vector3.Lerp(a, b, 0.72f), 0.06f, 8);
                g.Rod(Steel, b + V(0, 1.05f, 0), b + V(0, 1.05f, 2.0f), 0.032f, 8); foreach (float e in new[] { 1.0f, 2.0f }) g.Rod(Steel, b + V(0, 0, e), b + V(0, 1.05f, e), 0.022f, 6);
            }
            g.Box(Steel, 0, high - 0.05f, z1 + 1.0f, 1.56f, 0.1f, 2.1f, true); g.Box(Dark, 0, high, z1 + 2.1f, 1.9f, 0.22f, 0.12f, true); for (int s = -1; s <= 1; s += 2) g.Box(Dark, s * 0.92f, 0.22f, z0 + 0.6f, 0.12f, 0.44f, 0.12f);
        }

        /// A fuel tanker: cab, a long oval tank, a hose reel and the pump panel.
        public static void Fuel(Kit kit, Vector3 at, float turn, string band = "#C4291F", string word = null, Transform on = null)
        {
            var g = new RampGear(kit, at, turn); g.Box(Dark, 0, 0.72f, -0.4f, 1.0f, 0.26f, 9.4f, true); g.Cab(White, 1.22f, 0.62f, 4.9f, 2.0f, 2.0f); g.Wheels(1.08f, 0.5f, 0.34f, 3.7f, -2.4f, -3.6f);
            // The tank, a little flatter than round, with bands, a walkway on top and manholes.
            const int n = 18; Vector3 R(float a, float z, float grow = 0) => V(Mathf.Cos(a) * (1.22f + grow), 1.98f + Mathf.Sin(a) * (0.98f + grow), z);
            void Shell(Material m, float za, float zb, float grow) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 p0 = R(a, za, grow), p1 = R(b, za, grow), p2 = R(b, zb, grow), p3 = R(a, zb, grow); kit.Face(m, g.P(p0.x, p0.y, p0.z), g.P(p1.x, p1.y, p1.z), g.P(p2.x, p2.y, p2.z), g.P(p3.x, p3.y, p3.z), Vector2.one * 0.5f); } }
            void End(float z, bool front) { for (int i = 0; i < n; i++) { Vector3 c = V(0, 1.98f, z + (front ? 0.22f : -0.22f)), a = R(i * Mathf.PI * 2 / n, z), b = R((i + 1) * Mathf.PI * 2 / n, z); if (front) (a, b) = (b, a); kit.Tri(White, g.P(c.x, c.y, c.z), g.P(b.x, b.y, b.z), g.P(a.x, a.y, a.z), Vector2.zero, Vector2.up, Vector2.one); } }
            Shell(White, -4.9f, 2.4f, 0); End(2.4f, true); End(-4.9f, false); Shell(M(band), -4.2f, -3.7f, 0.012f); Shell(M(band), 1.3f, 1.8f, 0.012f); foreach (float z in new[] { -2.4f, -0.6f }) Shell(Steel, z, z + 0.05f, 0.02f);
            g.Box(Steel, 0, 2.99f, -1.2f, 0.7f, 0.05f, 6.6f); foreach (float z in new[] { -3.4f, -1.2f, 1.0f }) kit.Cyl(Steel, g.P(0, 2.99f, z), 0.28f, 0.14f, 14); foreach (int s in new[] { -1, 1 }) { g.Rod(Steel, V(s * 0.36f, 3.3f, -4.4f), V(s * 0.36f, 3.3f, 2.0f), 0.02f, 6); for (float z = -4.4f; z <= 2.01f; z += 1.6f) g.Rod(Steel, V(s * 0.36f, 3.0f, z), V(s * 0.36f, 3.3f, z), 0.018f, 6); }
            // The pump box on the left, dials and a coiled hose; steps up the back.
            g.Box(Steel, -1.12f, 0.9f, -0.2f, 0.5f, 0.9f, 1.9f, true); foreach (float z in new[] { -0.7f, -0.2f, 0.3f }) { g.Rod(White, V(-1.36f, 1.1f, z), V(-1.39f, 1.1f, z), 0.13f, 14); g.Tilt(Red, V(-1.4f, 1.13f, z), V(0.01f, 0.1f, 0.014f), 30); } g.Rod(Dark, V(-1.5f, 0.86f, 1.15f), V(-1.1f, 0.86f, 1.15f), 0.36f, 18); g.Rod(Red, V(-1.52f, 0.86f, 1.15f), V(-1.5f, 0.86f, 1.15f), 0.4f, 18); g.Box(Steel, 1.12f, 0.9f, 0.1f, 0.5f, 0.8f, 2.4f, true);
            foreach (int s in new[] { -1, 1 }) g.Rod(Steel, V(s * 0.24f, 0.6f, -5.24f), V(s * 0.24f, 3.1f, -5.1f), 0.022f, 6); for (int i = 0; i < 8; i++) g.Rod(Steel, V(-0.24f, 0.75f + i * 0.3f, -5.23f + i * 0.016f), V(0.24f, 0.75f + i * 0.3f, -5.23f + i * 0.016f), 0.016f, 6);
            g.Box(Dark, 0, 0.62f, -5.0f, 2.3f, 0.16f, 0.14f, true); g.Lamps(0.95f, 0.72f, 4.99f, -5.08f); g.Beacon(0, 2.62f, 3.6f);
            if (word != null && on != null) foreach (int s in new[] { -1, 1 }) Jet.Letters(on, g.P(s * 1.26f, 2.05f, -1.4f), turn + s * 90, word, "#1C2A44", 3.6f, 0.62f);
        }

        /// A catering truck with its box lifted on scissor legs to the galley door.
        public static void Catering(Kit kit, Vector3 at, float turn, string color, float lift = 1.9f)
        {
            var g = new RampGear(kit, at, turn); var paint = M(color, 0.5f); g.Box(Dark, 0, 0.72f, -0.3f, 1.1f, 0.26f, 7.4f, true); g.Cab(White, 1.18f, 0.62f, 3.7f, 1.9f, 1.75f); g.Wheels(1.05f, 0.48f, 0.32f, 2.6f, -2.5f); float y = 0.98f + lift;
            foreach (int s in new[] { -1, 1 }) { g.Rod(Steel, V(s * 0.82f, 0.9f, -3.2f), V(s * 0.82f, y, 0.9f), 0.075f, 8); g.Rod(Steel, V(s * 0.72f, 0.9f, 0.9f), V(s * 0.72f, y, -3.2f), 0.075f, 8); }
            g.Box(White, 0, y + 1.16f, -1.0f, 2.44f, 2.3f, 5.4f, true); g.Box(paint, 0, y + 0.42f, -1.0f, 2.46f, 0.5f, 5.42f, true); foreach (int s in new[] { -1, 1 }) for (float z = -3.4f; z < 1.6f; z += 0.9f) g.Box(Steel, s * 1.225f, y + 1.4f, z, 0.02f, 1.7f, 0.05f);
            for (int i = 0; i < 9; i++) g.Box(Steel, 0, y + 0.3f + i * 0.22f, 1.72f, 2.1f, 0.03f, 0.02f); g.Box(Steel, 0, y + 0.02f, 2.6f, 2.0f, 0.08f, 1.8f, true); foreach (int s in new[] { -1, 1 }) { g.Rod(Yellow, V(s * 0.98f, y + 1.0f, 1.8f), V(s * 0.98f, y + 1.0f, 3.4f), 0.028f, 6); foreach (float z in new[] { 1.9f, 2.6f, 3.4f }) g.Rod(Yellow, V(s * 0.98f, y, z), V(s * 0.98f, y + 1.0f, z), 0.022f, 6); g.Box(Dark, s * 1.25f, 0.3f, -0.6f, 0.16f, 0.6f, 0.16f); }
            g.Lamps(0.92f, 0.74f, 3.79f, -4.02f); g.Beacon(0, 2.38f, 2.6f);
        }

        /// Ground power on a little trailer, its cable running to 'plug' (world).
        public static void Power(Kit kit, Vector3 at, float turn, Vector3? plug = null)
        {
            var g = new RampGear(kit, at, turn); g.Cut(Yellow, Yellow, 0.78f, 0, (-1.35f, 0.5f), (-1.35f, 1.5f), (-1.2f, 1.62f), (1.2f, 1.62f), (1.35f, 1.5f), (1.35f, 0.5f)); g.Box(Dark, 0, 0.42f, 0, 1.3f, 0.18f, 2.8f, true); g.Wheels(0.68f, 0.28f, 0.18f, -0.8f, 0.8f); g.Rod(Dark, V(0, 0.4f, 1.4f), V(0, 0.32f, 2.5f), 0.04f, 6);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) g.Box(Dark, s * 0.785f, 0.8f + i * 0.09f, -0.6f, 0.02f, 0.045f, 0.9f); g.Box(Dark, 0.785f, 1.1f, 0.6f, 0.03f, 0.5f, 0.7f); foreach (float z in new[] { 0.42f, 0.78f }) g.Rod(White, V(0.8f, 1.16f, z), V(0.82f, 1.16f, z), 0.1f, 12); kit.Cyl(Dark, g.P(0.4f, 1.6f, -0.9f), 0.05f, 0.34f, 8);
            if (plug is not Vector3 to) return; Vector3 a = g.P(-0.7f, 0.5f, 0.7f), b = new Vector3(to.x, 0.05f, to.z); var m1 = Vector3.Lerp(a, b, 0.3f); m1.y = 0.05f; kit.Tube(Dark, a, m1, 0.045f, 6); kit.Tube(Dark, m1, b, 0.045f, 6); kit.Tube(Dark, b, to, 0.045f, 6);
        }

        /// Dollies with aluminum cargo cans on them, in a row behind each other.
        public static void Dollies(Kit kit, Vector3 at, float turn, int count, string color)
        {
            var g = new RampGear(kit, at, turn); var alu = M("#C5CAD0", 0.7f);
            for (int i = 0; i < count; i++)
            {
                float z = -i * 2.7f; g.Box(Dark, 0, 0.42f, z, 1.66f, 0.12f, 2.2f, true); g.Wheels(0.7f, 0.19f, 0.12f, z - 0.75f, z + 0.75f); g.Rod(Dark, V(0, 0.4f, z + 1.1f), V(0, 0.34f, z + 1.75f), 0.03f, 6);
                if (i % 4 == 3) continue; var p = g.P(0, 0, z); var c = new RampGear(kit, p, turn + 90);
                // A cargo can has one slanted lower corner, where the belly of the plane curves in.
                c.Cut(alu, alu, 0.98f, 0, (-0.76f, 0.5f), (-0.76f, 2.1f), (0.78f, 2.1f), (0.78f, 1.0f), (0.44f, 0.5f)); foreach (int s in new[] { -1, 1 }) { c.Box(M(color), s * 0.985f, 1.55f, 0, 0.02f, 0.36f, 1.4f); foreach (float e in new[] { -0.7f, 0.72f }) c.Box(Steel, s * 0.99f, 1.5f, e, 0.03f, 1.1f, 0.05f); }
                for (int j = 0; j < 4; j++) c.Box(Steel, -0.72f + j * 0.48f, 1.3f, -0.775f, 0.04f, 1.5f, 0.03f);
            }
        }

        /// The big six-wheeled airport fire engine, with its water cannon on the roof.
        public static void FireEngine(Kit kit, Vector3 at, float turn)
        {
            var g = new RampGear(kit, at, turn); var red = Red; var lime = M("#D8E23A", 0.4f); const float h = 1.5f;
            g.Cut(red, red, h, 0, (-5.6f, 0.95f), (-5.6f, 3.1f), (-5.3f, 3.3f), (3.6f, 3.3f), (4.7f, 3.2f), (5.5f, 2.0f), (5.6f, 0.95f)); g.Box(Dark, 0, 0.8f, 0, 2.7f, 0.4f, 10.6f, true); g.Wheels(1.3f, 0.68f, 0.44f, 3.5f, -1.8f, -3.5f);
            g.Tilt(Glass, V(0, 2.62f, 5.12f), V(2.7f, 1.34f, 0.04f), -34); foreach (int s in new[] { -1, 1 })
            {
                g.Box(Glass, s * h, 2.5f, 4.1f, 0.04f, 0.9f, 1.3f); g.Box(lime, s * h, 1.45f, -0.4f, 0.035f, 0.26f, 10.2f); g.Box(White, s * h, 1.72f, -0.4f, 0.03f, 0.08f, 10.2f); for (int i = 0; i < 4; i++) { g.Box(Steel, s * h, 2.42f, 1.9f - i * 1.75f, 0.04f, 1.1f, 1.5f); for (int j = 0; j < 7; j++) g.Box(Dark, s * (h + 0.02f), 1.98f + j * 0.15f, 1.9f - i * 1.75f, 0.02f, 0.02f, 1.46f); }
                foreach (float z in new[] { 3.5f, -1.8f, -3.5f }) g.Box(Dark, s * 1.49f, 1.3f, z, 0.05f, 0.14f, 1.6f); g.Box(Dark, s * h, 1.9f, 4.95f, 0.05f, 0.05f, 0.3f); for (int i = 0; i < 3; i++) g.Rod(Steel, V(s * 1.42f, 0.5f + i * 0.32f, 4.6f), V(s * 1.42f, 0.5f + i * 0.32f, 4.95f), 0.02f, 6); g.Box(Lens, s * 1.12f, 1.35f, 5.62f, 0.34f, 0.2f, 0.04f); g.Box(TailLens, s * 1.2f, 1.4f, -5.62f, 0.2f, 0.36f, 0.03f);
            }
            g.Mirror(h, 2.6f, 4.7f); g.Box(White, 0, 1.05f, 5.72f, 3.0f, 0.34f, 0.26f, true); for (int i = 0; i < 6; i++) g.Box(i % 2 == 0 ? red : lime, -1.25f + i * 0.5f, 2.1f, -5.62f, 0.5f, 1.3f, 0.03f);
            var blue = Shapes.Glow(Shapes.Hex("#E0352B")); g.Box(Dark, 0, 3.32f, 4.3f, 2.3f, 0.08f, 0.4f); foreach (float x in new[] { -0.9f, -0.45f, 0.45f, 0.9f }) g.Box(blue, x, 3.43f, 4.3f, 0.36f, 0.16f, 0.32f);
            // The cannon, and hose drums and a ladder on the roof.
            kit.Cyl(Steel, g.P(0, 3.3f, 3.2f), 0.24f, 0.3f, 14); g.Rod(Steel, V(0, 3.7f, 2.9f), V(0, 4.0f, 4.6f), 0.11f, 12); g.Rod(Dark, V(0, 4.0f, 4.6f), V(0, 4.06f, 4.95f), 0.15f, 12); g.Rod(Steel, V(-0.5f, 3.6f, -4.4f), V(0.5f, 3.6f, -4.4f), 0.34f, 16); foreach (int s in new[] { -1, 1 }) { g.Rod(Steel, V(0.9f + s * 0.2f, 3.42f, -4.8f), V(0.9f + s * 0.2f, 3.42f, 0.6f), 0.03f, 6); g.Rod(Yellow, V(s * 1.42f, 3.7f, -5.2f), V(s * 1.42f, 3.7f, 2.4f), 0.025f, 6); for (float z = -5.2f; z < 2.5f; z += 1.52f) g.Rod(Yellow, V(s * 1.42f, 3.3f, z), V(s * 1.42f, 3.7f, z), 0.02f, 6); } for (int i = 0; i < 14; i++) g.Rod(Steel, V(0.7f, 3.42f, -4.6f + i * 0.38f), V(1.1f, 3.42f, -4.6f + i * 0.38f), 0.018f, 6);
        }

        /// The yellow and black pickup that leads planes to their stand.
        public static void FollowMe(Kit kit, Vector3 at, float turn, Transform on)
        {
            var g = new RampGear(kit, at, turn); g.Cut(Yellow, Yellow, 0.96f, 0, (-2.75f, 0.42f), (-2.75f, 1.05f), (-0.85f, 1.05f), (-0.75f, 1.78f), (0.75f, 1.78f), (1.35f, 1.12f), (2.6f, 0.98f), (2.75f, 0.8f), (2.75f, 0.42f)); g.Wheels(0.86f, 0.38f, 0.26f, -1.75f, 1.75f);
            g.Tilt(Glass, V(0, 1.46f, 1.075f), V(1.62f, 0.78f, 0.03f), -42); g.Box(Glass, 0, 1.45f, -0.8f, 1.5f, 0.44f, 0.05f); foreach (int s in new[] { -1, 1 }) { g.Box(Glass, s * 0.96f, 1.44f, 0.05f, 0.03f, 0.42f, 1.2f); for (int i = 0; i < 6; i++) g.Box(i % 2 == 0 ? Dark : Yellow, s * 0.965f, 0.78f, -2.1f + i * 0.7f, 0.02f, 0.34f, 0.7f); foreach (float z in new[] { -1.75f, 1.75f }) g.Box(Dark, s * 0.95f, 0.82f, z, 0.05f, 0.08f, 0.92f); }
            g.Box(Dark, 0, 0.95f, -1.8f, 1.6f, 0.08f, 1.7f); g.Box(Dark, 0, 0.5f, 2.8f, 1.9f, 0.2f, 0.12f, true); g.Lamps(0.74f, 0.78f, 2.77f, -2.77f); g.Mirror(0.96f, 1.3f, 0.9f); g.Beacon(-0.5f, 1.78f, 0.3f); g.Beacon(0.5f, 1.78f, 0.3f); foreach (int s in new[] { -1, 1 }) g.Rod(Dark, V(s * 0.6f, 1.0f, -1.3f), V(s * 0.6f, 2.0f, -1.3f), 0.03f, 6); g.Box(Dark, 0, 2.2f, -1.3f, 1.7f, 0.56f, 0.12f, true);
            if (on != null) foreach (int s in new[] { 0, 180 }) Jet.Letters(on, g.P(0, 2.2f, -1.3f + (s == 0 ? 0.07f : -0.07f)), turn + s, "FOLLOW ME", "#FFC93A", 1.6f, 0.42f);
        }

        public static void Cone(Kit kit, Vector3 at)
        {
            kit.Block(Dark, at, V(0.4f, 0.04f, 0.4f)); kit.Cyl(M("#FF6A1F"), at + V(0, 0.04f, 0), 0.16f, 0.68f, 10, true, 0.5f, 0.03f); kit.Cyl(White, at + V(0, 0.34f, 0), 0.108f, 0.14f, 10, false, 0.5f, 0.082f);
        }
        /// A pair of wooden-looking rubber wedges on a rope, front and back of a wheel at 'at'.
        public static void Chocks(Kit kit, Vector3 at, float turn, float r)
        {
            var g = new RampGear(kit, at, turn); foreach (int s in new[] { -1, 1 }) g.Cut(Yellow, Yellow, 0.4f, 0, (s * (r + 0.02f), 0), (s * (r * 0.8f), 0.2f), (s * (r + 0.26f), 0)); g.Rod(White, V(0.48f, 0.03f, -r), V(0.48f, 0.03f, r), 0.012f, 5);
        }
        /// A tall set of steel steps mechanics roll up to a plane, with a deck at 'high'.
        public static void WorkStand(Kit kit, Vector3 at, float turn, float high)
        {
            var g = new RampGear(kit, at, turn); const float w = 1.1f; g.Box(Yellow, 0, high, 0, w * 2, 0.08f, 1.6f, true); foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { -0.75f, 0.75f }) { g.Rod(Yellow, V(s * w, 0.16f, z), V(s * w, high + 1.05f, z), 0.04f, 8); g.Wheel(s * w, z, 0.14f, 0.08f); }
            foreach (int s in new[] { -1, 1 }) { g.Rod(Yellow, V(s * w, 0.3f, -0.75f), V(s * w, high - 0.1f, 0.75f), 0.025f, 6); g.Rod(Yellow, V(s * w, high + 1.05f, -0.75f), V(s * w, high + 1.05f, 0.75f), 0.03f, 6); g.Rod(Yellow, V(s * w, high + 0.55f, -0.75f), V(s * w, high + 0.55f, 0.75f), 0.022f, 6); } g.Rod(Yellow, V(-w, high + 1.05f, 0.75f), V(w, high + 1.05f, 0.75f), 0.03f, 6);
            int n = Mathf.RoundToInt(high / 0.24f); float run = high * 0.7f; for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; g.Box(Steel, 0, high * t, -0.8f - run * (1 - t), 0.8f, 0.04f, 0.24f, true); } foreach (int s in new[] { -1, 1 }) { g.Rod(Yellow, V(s * 0.43f, 0.05f, -0.8f - run), V(s * 0.43f, high, -0.8f), 0.04f, 8); g.Rod(Yellow, V(s * 0.43f, 1.0f, -0.8f - run), V(s * 0.43f, high + 1.0f, -0.8f), 0.026f, 6); }
        }
    }
}
