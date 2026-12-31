using UnityEngine;

namespace PocketPet
{
    /// What stands and lies about in the desert and on its coast: date palms, camels, wooden dhows, little abras, wind towers, black goat-hair
    /// tents and long white yachts.
    public partial class Town
    {
        /// A date palm: the trunk with the stumps of old leaves on it, a crown of feathers, dates hanging in bunches.
        static void DatePalm(Kit k, Vector3 at, float h, int seed, bool near)
        {
            var bark = Pt("#8A6E50", 0.05f); var dark = Pt("#6E563E", 0.05f); var lean = V(Mathf.Sin(seed) * 0.05f, 0, Mathf.Cos(seed * 1.3f) * 0.05f) * h; Vector3 T(float t) => at + Vector3.up * h * t + lean * t * t; var top = T(1);
            if (!near) k.Tube(bark, at, top, 0.24f, 6, false, 0.2f); else for (int i = 0; i < 12; i++) { float a = i / 12f, b = (i + 1) / 12f; k.Tube(i % 2 == 0 ? bark : dark, T(a), T(b), 0.21f, 9, true, 0.29f); }
            int n = near ? 22 : 11, parts = near ? 5 : 3; for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + seed, rise = 0.25f + i % 4 * 0.33f, len = 2.7f + i % 3 * 0.35f; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = V(-o.z, 0, o.x); var leaf = Pt(i % 3 == 0 ? "#6E8A3E" : i % 3 == 1 ? "#5A7A38" : "#4E6E34", 0.12f); Vector3 At(float t) => top + o * len * t * (1 - 0.12f * t) + Vector3.up * (rise * len * t - (0.55f + rise * 0.7f) * len * t * t);
                for (int j = 0; j < parts; j++)
                {
                    float t0 = j / (float)parts, t1 = (j + 1f) / parts, w0 = 0.46f * Mathf.Sin(Mathf.PI * (0.15f + t0 * 0.8f)), w1 = 0.46f * Mathf.Sin(Mathf.PI * (0.15f + t1 * 0.8f)); var p0 = At(t0); var p1 = At(t1); var down = Vector3.down * 0.2f;
                    foreach (int e in new[] { -1, 1 }) { var q0 = p0 + side * e * w0 + down * w0 * 2; var q1 = p1 + side * e * w1 + down * w1 * 2; k.Quad(leaf, p0, p1, q1, q0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(leaf, q0, q1, p1, p0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    if (near) k.Tube(Pt("#A8A050", 0.1f), p0, p1, 0.025f, 3, false);
                }
            }
            if (near) for (int i = 0; i < 5; i++) { float a = i * 1.257f + seed; var c = top + V(Mathf.Cos(a) * 0.55f, -0.5f, Mathf.Sin(a) * 0.55f); k.Tube(Pt("#C98A2E", 0.1f), top, c, 0.03f, 3, false); k.Dome(Pt("#8E4A1E", 0.4f), c - Vector3.up * 0.4f, 0.2f, 0.5f, 7, 3); }
        }

        /// A camel, standing or folded up on the sand. saddle: with a rug and a wooden seat.
        public static void EuroCamel(Kit k, Vector3 at, float yaw, bool lies = false, bool saddle = true, string hex = "#C49A64")
        {
            var q = Quaternion.Euler(0, yaw, 0); float d = lies ? -1.05f : 0; Vector3 A(float x, float y, float z) => at + q * V(x, y + d, z); var fur = Pt(hex, 0.04f); var dark = Pt("#8E6A40", 0.04f); var eye = Pt("#17191C", 0.6f);
            // Body, hump, the neck that goes down before it goes up.
            k.Tube(fur, A(0, 1.62f, -0.8f), A(0, 1.68f, -0.2f), 0.36f, 10, true, 0.47f); k.Tube(fur, A(0, 1.68f, -0.2f), A(0, 1.62f, 0.55f), 0.47f, 10, false, 0.38f); k.Tube(fur, A(0, 1.62f, 0.55f), A(0, 1.5f, 0.92f), 0.38f, 10, true, 0.2f); k.Dome(dark, A(0, 1.95f, -0.15f), 0.36f, 0.55f, 10, 4);
            k.Tube(fur, A(0, 1.56f, 0.8f), A(0, 1.4f, 1.22f), 0.21f, 8, true, 0.17f); k.Tube(fur, A(0, 1.4f, 1.22f), A(0, 1.75f, 1.52f), 0.17f, 8, true, 0.14f); k.Tube(fur, A(0, 1.75f, 1.52f), A(0, 2.26f, 1.56f), 0.14f, 8, true, 0.12f); k.Tube(fur, A(0, 2.28f, 1.46f), A(0, 2.24f, 1.82f), 0.16f, 8, true, 0.12f); k.Tube(dark, A(0, 2.22f, 1.8f), A(0, 2.16f, 2.02f), 0.12f, 8, true, 0.08f);
            foreach (int e in new[] { -1, 1 }) { k.Tube(dark, A(e * 0.11f, 2.36f, 1.48f), A(e * 0.18f, 2.5f, 1.44f), 0.04f, 5, true, 0.02f); k.Dome(eye, A(e * 0.12f, 2.31f, 1.66f), 0.035f, 0.05f, 6, 2); }
            k.Tube(dark, A(0, 1.6f, -1.12f), A(0, 1.05f, -1.22f), 0.04f, 5, true, 0.03f);
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 })
            {
                float z = f * 0.62f; if (lies) { k.Tube(fur, A(e * 0.3f, 1.4f, z), A(e * 0.42f, 1.16f, z + 0.42f), 0.13f, 7, true, 0.1f); k.Tube(fur, A(e * 0.42f, 1.14f, z + 0.42f), A(e * 0.42f, 1.13f, z - 0.35f), 0.09f, 7, true, 0.08f); continue; }
                k.Tube(fur, A(e * 0.24f, 1.5f, z), A(e * 0.24f, 0.82f, z + f * 0.03f), 0.16f, 7, true, 0.09f); k.Tube(fur, A(e * 0.24f, 0.82f, z + f * 0.03f), A(e * 0.24f, 0.08f, z), 0.075f, 7, true, 0.055f); k.Dome(dark, A(e * 0.24f, 0, z + 0.03f), 0.12f, 0.1f, 8, 2);
            }
            if (!saddle) return; var rug = Pt("#A8242E", 0.05f); var gold = Pt("#E0B23A", 0.2f); foreach (int e in new[] { -1, 1 }) { k.Quad(rug, A(e * 0.5f, 1.35f, e * 0.42f - 0.12f), A(e * 0.42f, 1.96f, e * 0.42f - 0.12f), A(e * 0.42f, 1.96f, -e * 0.42f - 0.12f), A(e * 0.5f, 1.35f, -e * 0.42f - 0.12f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Box(gold, A(e * 0.5f, 1.38f, -0.12f), V(0.02f, 0.06f, 0.84f), q, Vector2.one, true); }
            k.Tube(rug, A(-0.42f, 1.98f, -0.55f), A(0.42f, 1.98f, -0.55f), 0.12f, 7); k.Tube(rug, A(-0.42f, 1.98f, 0.3f), A(0.42f, 1.98f, 0.3f), 0.12f, 7); k.Tube(Pt("#6A4A2E", 0.2f), A(0, 2.05f, 0.42f), A(0, 2.5f, 0.42f), 0.03f, 5); k.Tube(rug, A(0, 2.24f, 1.6f), A(0, 2.24f, 1.72f), 0.165f, 8, false, 0.15f);
        }

        /// A trading dhow: a deep wooden hull with a high painted stern, a stubby mast, and everything the crew owns on deck. at: on the waterline.
        public static void EuroDhow(Kit k, Vector3 at, float yaw, float len, string trim, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); float half = len / 2, w = len * 0.14f; Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var hull = PocketPet.Look.Wood("#6E4528"); var deck = PocketPet.Look.Wood("#A8845A"); var paint = Pt(trim, 0.3f); var white = Pt("#F1ECDD", 0.2f); const int N = 12;
            float W(float t) => w * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.12f + t * 0.88f))), 0.6f); float Y(float t) => 1.5f + 2.2f * Mathf.Pow(Mathf.Abs(t - 0.45f) * 1.9f, 2.4f); float Z(float t) => -half + t * len;
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 }) { Vector3 S(float t, float f) => A(e * W(t) * (f < 0 ? 0.55f : 1), f < 0 ? -1.4f : Y(t) * f, Z(t) + (f < 0 ? (0.5f - t) * len * 0.16f : 0)); void F(Material m, float f0, float f1) { if (e > 0) k.Face(m, S(a, f0), S(a, f1), S(b, f1), S(b, f0), Vector2.one * 0.5f); else k.Face(m, S(b, f0), S(b, f1), S(a, f1), S(a, f0), Vector2.one * 0.5f); } F(hull, -1, 0); F(hull, 0, 0.8f); F(paint, 0.8f, 1); k.Tube(white, S(a, 1), S(b, 1), 0.07f, 4, false); if (e < 0) F(hull, 1, 0.75f); else F(hull, 1, 0.75f); } k.Quad(deck, A(-W(a), 1.15f, Z(a)), A(-W(b), 1.15f, Z(b)), A(W(b), 1.15f, Z(b)), A(W(a), 1.15f, Z(a)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Box(hull, A(0, 1.8f, -half + 0.1f), V(W(0) * 2, 4.6f, 0.2f), q, Vector2.one, true, true); k.Box(paint, A(0, 3.3f, -half - 0.02f), V(W(0) * 1.7f, 0.9f, 0.06f), q, Vector2.one, true, true); k.Tube(hull, A(0, 0.2f, half - 0.3f), A(0, 5, half + 2.4f), 0.2f, 6, true, 0.1f);
            // The cabin at the back, a roof of canvas, the mast and its yard.
            k.Box(white, A(0, 2.4f, -half * 0.62f), V(w * 1.5f, 2.5f, len * 0.2f), q, Vector2.one, true); k.Box(paint, A(0, 3.72f, -half * 0.62f), V(w * 1.7f, 0.14f, len * 0.23f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Box(Pt("#2B3A44", 0.7f), A(e * w * 0.755f, 2.7f, -half * 0.62f + (i - 1) * len * 0.055f), V(0.05f, 0.7f, len * 0.035f), q, Vector2.one, true);
            k.Tube(hull, A(0, 1.1f, half * 0.12f), A(0, len * 0.36f, half * 0.2f), 0.16f, 7, true, 0.09f); k.Tube(hull, A(0, len * 0.2f, -half * 0.35f), A(0, len * 0.42f, half * 0.62f), 0.1f, 6, true, 0.05f); k.Tube(white, A(0, len * 0.215f, -half * 0.3f), A(0, len * 0.41f, half * 0.58f), 0.2f, 6, true, 0.1f);
            var r = new System.Random(seed); string[] c = { "#B4643F", "#3E6E9A", "#C9A878", "#5E8E5A", "#D9D2C0", "#8E3A2E" }; for (int i = 0; i < 12; i++) { float z = Mathf.Lerp(-half * 0.32f, half * 0.7f, (float)r.NextDouble()), x = ((float)r.NextDouble() - 0.5f) * w * 1.1f, s = 0.6f + (float)r.NextDouble() * 0.6f; if (i % 4 == 0) k.Cyl(Pt(c[i % 6], 0.3f), A(x, 1.15f, z), 0.32f, 0.9f, 9); else k.Box(i % 3 == 0 ? deck : Pt(c[i % 6], 0.1f), A(x, 1.15f + s * 0.4f, z), V(s, s * 0.8f, s), q * Quaternion.Euler(0, i * 17, 0), Vector2.one); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Tube(Pt("#17191C", 0.1f), A(e * W(0.3f + i * 0.2f), 0.7f, Z(0.3f + i * 0.2f)), A(e * (W(0.3f + i * 0.2f) + 0.3f), 0.7f, Z(0.3f + i * 0.2f)), 0.42f, 9);
        }

        /// The tower on the roof that catches the wind and drops it into the room below. at: on the ground; blades on all four sides near the top.
        public static void EuroWindTower(Kit k, Vector3 at, float wide, float high, Material wall)
        {
            var dark = Pt("#4A3826", 0.05f); var wood = PocketPet.Look.Wood("#6E4E30"); float r = wide / 2; k.Block(wall, at, V(wide, high * 0.62f, wide)); float y0 = high * 0.62f, y1 = high * 0.93f;
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(wall, at + V(a * (r - 0.17f), (y0 + y1) / 2, b * (r - 0.17f)), V(0.34f, y1 - y0, 0.34f)); k.Box(dark, at + V(0, (y0 + y1) / 2, 0), V(wide - 0.5f, y1 - y0, 0.06f), 45); k.Box(dark, at + V(0, (y0 + y1) / 2, 0), V(wide - 0.5f, y1 - y0, 0.06f), -45);
            for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); for (int i = 1; i < 4; i++) k.Box(wall, at + q * V(-r + i * wide / 4, (y0 + y1) / 2, -r + 0.12f), V(0.14f, y1 - y0, 0.2f), q, Vector2.one); foreach (float y in new[] { 0.3f, 0.72f }) for (int i = 0; i < 4; i++) k.Tube(wood, at + q * V(-r + (i + 0.5f) * wide / 4, Mathf.Lerp(y0, y1, y), -r + 0.2f), at + q * V(-r + (i + 0.5f) * wide / 4, Mathf.Lerp(y0, y1, y), -r - 0.55f), 0.05f, 5); }
            k.Box(wall, at + V(0, (y1 + high) / 2, 0), V(wide + 0.24f, high - y1, wide + 0.24f), 0, 1, true, true); k.Box(wall, at + V(0, y0 - 0.1f, 0), V(wide + 0.2f, 0.2f, wide + 0.2f), 0, 1, true, true);
        }

        /// A long low tent of dark goat hair, open to the south, with rugs and cushions inside. Half its width and its depth.
        public static void EuroTent(Kit k, Vector3 at, float yaw, float half, float deep, string hex)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var cloth = PocketPet.Surf.Get("weave", hex, 1) ?? Pt(hex, 0.02f); var pole = PocketPet.Look.Wood("#7A5A3A"); var rug = Pt("#8E1F2A", 0.03f); var gold = Pt("#D9A83A", 0.1f); int n = Mathf.RoundToInt(half / 2.2f); float w = half * 2 / n;
            void Two(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { k.Face(cloth, a, b, c, d, Vector2.one * 0.5f); k.Face(cloth, d, c, b, a, Vector2.one * 0.5f); }
            for (int i = 0; i < n; i++) { float x0 = -half + i * w, x1 = x0 + w, s0 = 0.25f; Two(A(x0, 2.3f, 0), A((x0 + x1) / 2, 2.95f, deep * 0.5f), A(x1, 2.3f, 0), A((x0 + x1) / 2, 2.3f - s0, -0.4f)); Two(A(x0, 2.3f, 0), A(x0, 2.6f, deep * 0.5f), A((x0 + x1) / 2, 2.95f, deep * 0.5f), A(x0, 2.3f, 0)); Two(A(x1, 2.3f, 0), A((x0 + x1) / 2, 2.95f, deep * 0.5f), A(x1, 2.6f, deep * 0.5f), A(x1, 2.3f, 0)); Two(A(x0, 2.6f, deep * 0.5f), A(x0, 1.5f, deep), A(x1, 1.5f, deep), A(x1, 2.6f, deep * 0.5f)); Two(A(x0, 2.6f, deep * 0.5f), A((x0 + x1) / 2, 2.95f, deep * 0.5f), A(x1, 2.6f, deep * 0.5f), A(x0, 2.6f, deep * 0.5f)); Two(A(x0, 0, deep), A(x0, 1.5f, deep), A(x1, 1.5f, deep), A(x1, 0, deep)); k.Tube(pole, A((x0 + x1) / 2, 0, deep * 0.5f), A((x0 + x1) / 2, 2.95f, deep * 0.5f), 0.05f, 6); }
            for (int i = 0; i <= n; i++) { float x = -half + i * w; k.Tube(pole, A(x, 0, 0), A(x, 2.3f, 0), 0.05f, 6); k.Tube(pole, A(x, 2.3f, 0), A(x, 0, -1.9f), 0.015f, 3, false); } foreach (int e in new[] { -1, 1 }) { Two(A(e * half, 0, 0.8f), A(e * half, 2.4f, 0.4f), A(e * half, 2.6f, deep * 0.5f), A(e * half, 0, deep * 0.5f)); Two(A(e * half, 0, deep * 0.5f), A(e * half, 2.6f, deep * 0.5f), A(e * half, 1.5f, deep), A(e * half, 0, deep)); }
            k.Box(rug, A(0, 0.025f, deep * 0.5f), V(half * 2 - 0.4f, 0.03f, deep - 0.4f), q, Vector2.one, true); k.Box(gold, A(0, 0.044f, deep * 0.5f), V(half * 2 - 1, 0.012f, deep - 1), q, Vector2.one, true); k.Box(rug, A(0, 0.054f, deep * 0.5f), V(half * 2 - 1.3f, 0.012f, deep - 1.3f), q, Vector2.one, true);
            string[] c = { "#C8322E", "#E0A83A", "#2E6E7A", "#7A2A6E", "#E8DCC0" }; int m2 = Mathf.RoundToInt(half * 2 / 1.1f); for (int i = 0; i < m2; i++) { k.Box(Pt(c[i % 5], 0.05f), A(-half + 0.8f + i * 1.05f, 0.26f, deep - 0.6f), V(0.95f, 0.36f, 0.7f), q, Vector2.one); k.Box(Pt(c[(i + 2) % 5], 0.05f), A(-half + 0.8f + i * 1.05f, 0.55f, deep - 0.28f), V(0.9f, 0.55f, 0.2f), q * Quaternion.Euler(-14, 0, 0), Vector2.one, true); }
        }

        /// A long white motor yacht, three decks, black glass. at: on the waterline.
        public static void EuroMotorYacht(Kit k, Vector3 at, float yaw, float len, string hex = "#F4F6F7")
        {
            var q = Quaternion.Euler(0, yaw, 0); float h = len / 2, w = len * 0.12f; Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var hull = Pt(hex, 0.7f); var glass = Pt("#1C262E", 0.92f); var teak = PocketPet.Look.Wood("#B48A5A"); const int N = 10; float high = len * 0.085f;
            float W(float t) => w * (t < 0.6f ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((t - 0.6f) / 0.4f, 2)))); float Z(float t) => -h + t * len; float Y(float t) => high * (1 + 0.35f * t * t);
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 }) { Vector3 S(float t, bool up) => up ? A(e * W(t), Y(t), Z(t)) : A(e * W(t) * 0.8f, -1, Z(t) - t * len * 0.05f); if (e > 0) k.Face(hull, S(a, false), S(a, true), S(b, true), S(b, false), Vector2.one); else k.Face(hull, S(b, false), S(b, true), S(a, true), S(a, false), Vector2.one); if (i > 1 && i < 8) { Vector3 G(float t, float y) => A(e * (Mathf.Lerp(W(t) * 0.8f, W(t), (y + 1) / (Y(t) + 1)) + 0.03f), y, Z(t) - (1 - (y + 1) / (Y(t) + 1)) * t * len * 0.05f); if (e > 0) k.Face(glass, G(a, high * 0.45f), G(a, high * 0.72f), G(b, high * 0.72f), G(b, high * 0.45f), Vector2.one); else k.Face(glass, G(b, high * 0.45f), G(b, high * 0.72f), G(a, high * 0.72f), G(a, high * 0.45f), Vector2.one); } } k.Quad(teak, A(-W(a), Y(a) - 0.05f, Z(a)), A(-W(b), Y(b) - 0.05f, Z(b)), A(W(b), Y(b) - 0.05f, Z(b)), A(W(a), Y(a) - 0.05f, Z(a)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Box(hull, A(0, high * 0.4f, -h), V(w * 1.9f, high * 1.2f, 0.1f), q, Vector2.one, true, true); k.Box(teak, A(0, 0.35f, -h - len * 0.03f), V(w * 1.7f, 0.2f, len * 0.06f), q, Vector2.one, true, true);
            float y0 = high; foreach (var (z0, z1, wide) in new[] { (-0.3f, 0.24f, 0.86f), (-0.22f, 0.12f, 0.72f), (-0.1f, 0.03f, 0.5f) }) { float f = len * 0.052f, zc = (z0 + z1) / 2 * len, d = (z1 - z0) * len; k.Box(hull, A(0, y0 + f * 0.12f, zc), V(w * 2 * wide, f * 0.24f, d), q, Vector2.one, true); k.Box(glass, A(0, y0 + f * 0.5f, zc - d * 0.02f), V(w * 2 * wide - 0.3f, f * 0.55f, d * 0.94f), q, Vector2.one, true); k.Box(hull, A(0, y0 + f * 0.88f, zc - d * 0.06f), V(w * 2 * wide + 0.1f, f * 0.24f, d * 1.14f), q, Vector2.one, true, true); y0 += f; }
            k.Tube(hull, A(0, y0, -len * 0.04f), A(0, y0 + len * 0.07f, -len * 0.09f), len * 0.012f, 6, true, len * 0.004f); k.Dome(hull, A(0, y0 + len * 0.03f, -len * 0.1f), len * 0.014f, len * 0.022f, 10, 4);
        }

        /// The little open boat everybody crosses the creek in: a bench down the middle, a canvas roof, the engine under your feet. Its middle at zero, bow to +x.
        public static void EuroAbra(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * V(x, y, z); var wood = PocketPet.Look.Wood("#7E5532"); var deck = PocketPet.Look.Wood("#B08E62"); var blue = Pt("#2E6E9A", 0.3f); var cloth = PocketPet.Surf.Get("weave", "#E9DEC4", 1) ?? Pt("#E9DEC4", 0.02f); const float H = 5; const int N = 10;
            float W(float t) => 1.75f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.06f, 0.94f)), 0.45f); float X(float t) => -H - 0.7f + t * (H + 0.7f) * 2; float Y(float t) => 0.34f + 1.1f * Mathf.Pow(Mathf.Abs(t - 0.5f) * 2, 5);
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 }) { Vector3 S(float t, float y, float n) => A(X(t), y, e * W(t) * n); void F(Material m, float ya, float yb, float na, float nb) { var p0 = S(a, ya, na); var p1 = S(a, yb < 0 ? Y(a) : yb, nb); var p2 = S(b, yb < 0 ? Y(b) : yb, nb); var p3 = S(b, ya, na); k.Face(m, p0, p1, p2, p3, Vector2.one); k.Face(m, p3, p2, p1, p0, Vector2.one); } F(wood, -0.7f, 0.12f, 0.6f, 1); F(blue, 0.12f, -1, 1, 1.02f); k.Tube(deck, S(a, Y(a), 1.02f), S(b, Y(b), 1.02f), 0.06f, 5, false); } k.Quad(deck, A(X(a), 0.02f, W(a)), A(X(b), 0.02f, W(b)), A(X(b), 0.02f, -W(b)), A(X(a), 0.02f, -W(a)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Box(wood, A(0, 0.24f, 0), V(5.6f, 0.44f, 0.9f), q, Vector2.one, true); k.Box(deck, A(0, 0.48f, 0), V(5.8f, 0.05f, 1.1f), q, Vector2.one, true, true); foreach (int a in new[] { -1, 0, 1 }) foreach (int e in new[] { -1, 1 }) k.Tube(wood, A(a * 2.7f, 0.2f, e * 1.62f), A(a * 2.7f, 2.3f, e * 1.62f), 0.04f, 6);
            for (int i = 0; i < 6; i++) { float x0 = -3.2f + i * 1.067f, x1 = x0 + 1.067f; foreach (int e in new[] { -1, 1 }) { var p0 = A(x0, 2.28f, e * 1.8f); var p1 = A(x0, 2.62f, 0); var p2 = A(x1, 2.62f, 0); var p3 = A(x1, 2.28f, e * 1.8f); k.Face(cloth, p0, p1, p2, p3, Vector2.one * 0.5f); k.Face(cloth, p3, p2, p1, p0, Vector2.one * 0.5f); } } foreach (int e in new[] { -1, 1 }) k.Box(blue, A(0, 2.2f, e * 1.8f), V(6.4f, 0.16f, 0.03f), q, Vector2.one, true, true);
        }
    }
}
