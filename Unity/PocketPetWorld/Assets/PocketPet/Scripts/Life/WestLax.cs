using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The airport: World Way goes in from Sepulveda on one side of Century Boulevard, round past the terminals and out on the other. In the
    /// middle stand the letters, the ring of glass pylons, a garage, the tower and the white arches of the Theme Building.
    public static partial class West
    {
        public static Road WorldWay; public const float WayIn = 1090, WayOut = 1170, WayBack = 838, WayR = 40, WayC = 1130;
        static void PlanWorldWay()
        {
            var p = new List<Vector3> { new Vector3(WayIn, TownY, LaZ0), new Vector3(WayIn, TownY, 960), new Vector3(WayIn, TownY, 900) }; for (int i = 0; i <= 8; i++) { float a = i * Mathf.PI / 8; p.Add(new Vector3(WayC - Mathf.Cos(a) * WayR, TownY, WayBack - Mathf.Sin(a) * WayR)); } foreach (float z in new[] { 900f, 960, LaZ0 }) p.Add(new Vector3(WayOut, TownY, z));
            WorldWay = Lay("World Way", 6, 3, 2, true, p.ToArray()); WorldWay.Flat = WorldWay.City = true; WorldWay.Rise = 0.036f; var sep = LaRoads.Find(r => r.Name == "Sepulveda Blvd" && Mathf.Abs(r.P[0].z - LaZ0) < 1 && r.Box.xMax > ManchesterX); WorldWay.Onto = sep != null ? new[] { sep } : WorldWay.Onto; LaRoads.Add(WorldWay);
        }
    }

    /// What stands at the airport and on the blocks round it, piece by piece. Places are shore metres; the floor is zero.
    public static partial class SouthSights
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static System.Func<string, float, Material> Paint; public static System.Func<string, string, Material> Skin; public static System.Func<string, Material> Glow; public static System.Func<Material> Clear;
        public static List<Rect> Stop; public static System.Action<Vector2, float> Round;
        static Material P(string hex, float shine = 0.35f) => Paint(hex, shine);
        static void Solid(float x0, float z0, float x1, float z1) => Stop.Add(Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1)));
        static void B(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), 0, 0.5f, true, y0 > 0.3f);
        /// Four corners in order, seen from the side they face.
        public static void Facing(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to) { if (Vector3.Dot(Vector3.Cross(b - a, c - a), to) < 0) (b, d) = (d, b); k.Face(m, a, b, c, d, Vector2.one * 0.5f); }
        /// A beam from a to b: wide along side, deep across it. It may get thicker on its way.
        public static void Beam(Kit k, Material m, Vector3 a, Vector3 b, Vector3 side, float wide, float deep, float wideB = -1, float deepB = -1)
        {
            if (wideB < 0) wideB = wide; if (deepB < 0) deepB = deep; var f = (b - a).normalized; var s = (side - f * Vector3.Dot(side, f)).normalized; var n = Vector3.Cross(f, s); Vector3 C(bool end, int i, int j) => (end ? b : a) + s * (i * (end ? wideB : wide) / 2) + n * (j * (end ? deepB : deep) / 2);
            Facing(k, m, C(false, 1, -1), C(false, 1, 1), C(true, 1, 1), C(true, 1, -1), s); Facing(k, m, C(false, -1, -1), C(false, -1, 1), C(true, -1, 1), C(true, -1, -1), -s); Facing(k, m, C(false, -1, 1), C(false, 1, 1), C(true, 1, 1), C(true, -1, 1), n); Facing(k, m, C(false, -1, -1), C(false, 1, -1), C(true, 1, -1), C(true, -1, -1), -n); Facing(k, m, C(false, -1, -1), C(false, 1, -1), C(false, 1, 1), C(false, -1, 1), -f); Facing(k, m, C(true, -1, -1), C(true, 1, -1), C(true, 1, 1), C(true, -1, 1), f);
        }

        // ---------- The Theme Building ----------

        /// Two great white arches that cross over a round restaurant held in the air, a screen of pierced blocks round its foot.
        public static IEnumerable<int> Theme(Kit k, Kit lit, Vector3 c)
        {
            var white = P("#F7F5EE", 0.45f); var shade = P("#DAD6CA", 0.35f); var glass = P("#3A5562", 0.9f); const float R = 29, H = 27; const int N = 28;
            for (int e = 0; e < 2; e++)
            {
                var d = V(1, 0, e == 0 ? 1 : -1).normalized; var side = V(-d.z, 0, d.x); Vector3 At(float t) => c + d * (R * t) + Vector3.up * (H * (1 - Mathf.Pow(Mathf.Abs(t), 2.3f)) - 0.3f); float W(float t) => 1.5f + 2.6f * t * t; float D(float t) => 0.9f + 1.1f * t * t;
                for (int i = 0; i < N; i++) { float a = -1 + 2f * i / N, b = -1 + 2f * (i + 1) / N; Beam(k, white, At(a), At(b), side, W(a), D(a), W(b), D(b)); if (HillHouses.Tone != null) Beam(HillHouses.After(lit), HillHouses.Tone(Mathf.Abs(a + b) > 1.1f ? e == 0 ? "#6A3CF0" : "#2E5CF0" : e == 0 ? "#3E2496" : "#1F3C9A"), At(a), At(b), side, W(a) + 0.12f, D(a) + 0.12f, W(b) + 0.12f, D(b) + 0.12f); }   // washed in violet and blue after dark
                // The thin inner arch under the big one, tied to it, as the real ones have.
                Vector3 In(float t) => c + d * (R * 0.8f * t) + Vector3.up * (13.4f * (1 - Mathf.Pow(Mathf.Abs(t), 2.6f)) - 0.2f); for (int i = 0; i < 18; i++) { float a = -1 + 2f * i / 18, b = -1 + 2f * (i + 1) / 18; Beam(k, white, In(a), In(b), side, 1, 0.6f); }
                foreach (int s in new[] { -1, 1 }) { var foot = c + d * (R * s); k.Cyl(shade, foot, 2.9f, 0.5f, 20); Round(new Vector2(foot.x, foot.z), 2.4f); var near = c + d * (R * 0.94f * s); Round(new Vector2(near.x, near.z), 1.3f); var small = c + d * (R * 0.79f * s); Round(new Vector2(small.x, small.z), 0.8f); lit.Dome(Glow(e == 0 ? "#B48CFF" : "#6FD0FF"), c + d * (R * 0.7f * s) + Vector3.up * 0.05f, 0.35f, 0.2f, 10, 3); }
                yield return 0;
            }
            // The core with its lifts, the saucer: a dish below, glass all round, a broad lip, a low dome with a ring of light under its edge.
            k.Cyl(shade, c, 3.6f, 9, 28); k.Cyl(white, c + Vector3.up * 7.6f, 4.2f, 2.6f, 40, false, 0.5f, 11.6f); if (HillHouses.Tone != null) HillHouses.After(lit).Cyl(HillHouses.Tone("#7A4CD8"), c + Vector3.up * 7.52f, 4.3f, 2.6f, 40, false, 0.5f, 11.7f); k.Cyl(white, c + Vector3.up * 10.2f, 12.3f, 0.7f, 48); k.Cyl(glass, c + Vector3.up * 10.9f, 11.2f, 2.3f, 48, false, 0.5f, 11.7f); k.Cyl(white, c + Vector3.up * 13.2f, 13, 0.55f, 48); k.Dome(white, c + Vector3.up * 13.7f, 12.4f, 2.1f, 48, 5); k.Cyl(white, c + Vector3.up * 15.6f, 3, 1.3f, 24);
            // The undersides, seen by whoever stands below.
            { const int M = 40; for (int i = 0; i < M; i++) { float a = i * Mathf.PI * 2 / M, b = a + Mathf.PI * 2 / M; Vector3 O(float q, float r, float y) => c + V(Mathf.Cos(q) * r, y, Mathf.Sin(q) * r); Facing(k, shade, O(a, 11.6f, 10.19f), O(b, 11.6f, 10.19f), O(b, 12.3f, 10.19f), O(a, 12.3f, 10.19f), Vector3.down); Facing(k, white, O(a, 11.6f, 13.19f), O(b, 11.6f, 13.19f), O(b, 13, 13.19f), O(a, 13, 13.19f), Vector3.down); } }
            for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(white, c + o * 11.35f + Vector3.up * 10.9f, c + o * 11.85f + Vector3.up * 13.2f, 0.07f, 5, false); } lit.Ring(Glow("#FFE2A8"), c + Vector3.up * 11.2f, 11.32f, 0.9f, 48); lit.Ring(Glow("#9A7BFF"), c + Vector3.up * 10.35f, 12.34f, 0.3f, 48); lit.Ring(Glow("#6FD0FF"), c + Vector3.up * 13.3f, 13.04f, 0.3f, 48); yield return 0;
            // The screen of blocks round the ground floor, open to the east where you walk in.
            for (int i = 3; i < 69; i++) { float a = (i * 5 + 90) * Mathf.Deg2Rad; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = c + o * 9.4f; float yaw = -a * Mathf.Rad2Deg; for (int j = 0; j < 4; j++) { if ((i + j) % 2 == 0) k.Box(white, p + Vector3.up * (0.4f + j * 0.75f), V(0.35f, 0.74f, 0.82f), yaw, 0.5f, true, true); else k.Box(white, p + Vector3.up * (0.4f + j * 0.75f), V(0.2f, 0.16f, 0.82f), yaw, 0.5f, true, true); } if (i % 3 == 0) Round(new Vector2(p.x, p.z), 0.9f); if (i == 36) yield return 0; }
            Round(new Vector2(c.x, c.z), 3.7f); foreach (int e in new[] { -1, 1 }) { B(k, P("#C9CDD0", 0.7f), c.x + e * 0.06f, c.x + e * 1.2f, 0.1f, 2.4f, c.z + 3.5f, c.z + 3.66f); } B(k, white, c.x - 1.7f, c.x + 1.7f, 2.5f, 2.8f, c.z + 3.3f, c.z + 5.2f); k.Disc(Skin("slabs", "#CFC8BA"), c + Vector3.up * 0.05f, 28, 48); k.Flat(Skin("slabs", "#9FA9A8"), c + Vector3.up * 0.06f, 14, 15, 48); k.Flat(Skin("slabs", "#9FA9A8"), c + Vector3.up * 0.06f, 22, 23.2f, 48); yield return 0;
        }

        // ---------- The tower ----------

        /// The control tower: a slim shaft between two curved fins, decks that fan out under the cab, the cab's leaning glass.
        public static IEnumerable<int> Tower(Kit k, Kit lit, Vector3 c)
        {
            var white = P("#F2F1EC", 0.4f); var grey = P("#B9BEC2", 0.5f); var glass = P("#31525F", 0.9f); var teal = P("#4E8C94", 0.6f); const float H = 44;
            k.Block(grey, c, V(6, H, 6)); for (int i = 0; i < 11; i++) foreach (int e in new[] { -1, 1 }) { k.Box(glass, c + V(e * 3.02f, 4 + i * 3.6f, 0), V(0.08f, 2.2f, 2.4f)); k.Box(glass, c + V(0, 4 + i * 3.6f, e * 3.02f), V(2.4f, 2.2f, 0.08f)); } Solid(c.x - 3.2f, c.z - 3.2f, c.x + 3.2f, c.z + 3.2f);
            foreach (int e in new[] { -1, 1 }) for (int f = 0; f < 2; f++) { float z = f == 0 ? -2.4f : 2.4f; float Out(float y) => 3.6f + 4.2f * Mathf.Pow(y / H, 3) + 1.6f * Mathf.Pow(1 - y / H, 4); for (int i = 0; i < 16; i++) { float a = i * H / 16, b = (i + 1) * H / 16; Beam(k, white, c + V(e * Out(a), a, z), c + V(e * Out(b), b, z), Vector3.forward, 0.55f, 1.1f); } Solid(c.x + e * 3, c.z + z - 0.35f, c.x + e * 5.8f, c.z + z + 0.35f); } yield return 0;
            foreach (var (y, r) in new[] { (H - 7.5f, 5.2f), (H - 4, 6.3f), (H - 0.6f, 7.4f) }) { k.Cyl(white, c + Vector3.up * y, r - 0.7f, 0.5f, 24, false, 0.5f, r); k.Cyl(white, c + Vector3.up * (y + 0.5f), r, 0.3f, 24); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Tube(grey, c + V(Mathf.Cos(a) * (r - 0.15f), y + 0.8f, Mathf.Sin(a) * (r - 0.15f)), c + V(Mathf.Cos(a) * (r - 0.15f), y + 1.9f, Mathf.Sin(a) * (r - 0.15f)), 0.03f, 4, false); } k.Ring(grey, c + Vector3.up * (y + 1.85f), r - 0.13f, 0.06f, 24); }
            k.Cyl(grey, c + Vector3.up * H, 4.6f, 1, 16); k.Cyl(glass, c + Vector3.up * (H + 1), 4.5f, 3.1f, 16, false, 0.5f, 5.6f); lit.Cyl(Glow("#BFE6C8"), c + Vector3.up * (H + 1.2f), 4.62f, 0.5f, 16, false); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Tube(white, c + V(Mathf.Cos(a) * 4.56f, H + 1, Mathf.Sin(a) * 4.56f), c + V(Mathf.Cos(a) * 5.66f, H + 4.1f, Mathf.Sin(a) * 5.66f), 0.07f, 5, false); } k.Cyl(white, c + Vector3.up * (H + 4.1f), 6, 0.6f, 24); k.Cyl(teal, c + Vector3.up * (H + 4.7f), 3.4f, 1.4f, 20); k.Dome(white, c + V(0, H + 6.1f, 0), 1.9f, 1.9f, 18, 5); k.Cyl(grey, c + V(2.4f, H + 6, 0), 0.08f, 5, 6); lit.Dome(Glow("#FF4A3C"), c + V(2.4f, H + 11, 0), 0.24f, 0.3f, 8, 3); yield return 0;
            k.Block(white, c + V(0, 0, 9.2f), V(16, 4.2f, 6)); k.Box(glass, c + V(0, 2.3f, 12.22f), V(14, 2, 0.08f)); k.Box(teal, c + V(0, 4.3f, 9.2f), V(16.8f, 0.35f, 6.8f), 0, 0.5f, true, true); Solid(c.x - 8, c.z + 6.2f, c.x + 8, c.z + 12.2f); yield return 0;
        }

        // ---------- The gate ----------

        /// A big block letter on its base, read from the east.
        public static void Letter(Kit k, char h, Vector3 foot, float high, Material m)
        {
            float w = high * 0.34f, t = high * 0.2f; Vector3 Q(float x, float y) => foot + V(x * w, t * 0.5f + y * (high - t), 0); void S(float x0, float y0, float x1, float y1) { Vector3 a = Q(x0, y0), b = Q(x1, y1); var d = (b - a).normalized * (t * 0.42f); Beam(k, m, a - d, b + d, Vector3.forward, high * 0.22f, t); }
            switch (h) { case 'L': S(1, 0, 1, 1); S(1, 0, -1, 0); break; case 'A': S(1, 0, 0, 1); S(-1, 0, 0, 1); S(0.55f, 0.36f, -0.55f, 0.36f); break; case 'X': S(1, 0, -1, 1); S(-1, 0, 1, 1); break; }
        }

        /// One glass pylon: panes in steel rings. What glows inside is a piece of its own (see GateSteps).
        public static void Pylon(Kit k, Vector3 c, float r, float h)
        {
            var steel = P("#C6CBCE", 0.7f); k.Cyl(Skin("concrete", "#BDB7AA"), c, r + 0.35f, 0.5f, 18); for (float y = 0.5f; y <= h + 0.01f; y += h / 9) k.Cyl(steel, c + Vector3.up * y, r + 0.06f, 0.12f, 18); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; var o = V(Mathf.Cos(a) * (r + 0.03f), 0, Mathf.Sin(a) * (r + 0.03f)); k.Tube(steel, c + o + Vector3.up * 0.5f, c + o + Vector3.up * h, 0.04f, 4, false); } Round(new Vector2(c.x, c.z), r + 0.3f);
        }

        // ---------- A terminal ----------

        /// A hall from z0 to z1 whose glass front looks to the road (face: 1 when that's towards +x), a roof that sweeps out over the curb, its
        /// number in the air. open: you can walk in, along the counters and under the boards to the windows over the apron.
        public static IEnumerable<int> Terminal(Kit k, Kit lit, Kit see, float front, int face, float z0, float z1, bool open, string hue)
        {
            const float Deep = 21, H = 8.4f; var white = P("#F1F0EA", 0.4f); var steel = P("#C4C9CC", 0.65f); var glass = P("#3B5B68", 0.9f); var dark = P("#4A5156", 0.5f); var color = P(hue, 0.5f); float back = front - face * Deep, mid = (z0 + z1) / 2, len = z1 - z0; float X(float d) => front - face * d;   // d metres in from the glass
            void Bx(Kit q, Material m, float d0, float d1, float y0, float y1, float a, float b) { float p = X(d0), r = X(d1); q.Box(m, V((p + r) / 2, (y0 + y1) / 2, (a + b) / 2), V(Mathf.Abs(r - p), y1 - y0, b - a), 0, 0.5f, true, true); }
            // The roof: a long wing that curves up over the curb.
            const int N = 9; for (int i = 0; i < N; i++) { float a = -8 + i * (Deep + 8.6f) / N, b = -8 + (i + 1) * (Deep + 8.6f) / N; float Y(float d) => H + 0.9f + (d < 4 ? (4 - d) * (4 - d) * 0.013f : Mathf.Sin((d - 4) / 18 * Mathf.PI) * 1.1f); Vector3 a0 = V(X(a), Y(a), z0 - 0.6f), a1 = V(X(a), Y(a), z1 + 0.6f), b0 = V(X(b), Y(b), z0 - 0.6f), b1 = V(X(b), Y(b), z1 + 0.6f); var t = Vector3.up * 0.45f; Facing(k, white, a0 + t, a1 + t, b1 + t, b0 + t, Vector3.up); Facing(k, white, a0, a1, b1, b0, Vector3.down); foreach (var (p, q, s) in new[] { (a0, b0, -1f), (a1, b1, 1f) }) Facing(k, steel, p, q, q + t, p + t, V(0, 0, s)); if (i == 0) Facing(k, steel, a0, a1, a1 + t, a0 + t, V(face, 0, 0)); if (i == N - 1) Facing(k, steel, b0, b1, b1 + t, b0 + t, V(-face, 0, 0)); }
            for (float z = z0 + 5; z < z1 - 3; z += 11) { Beam(k, white, V(X(-1.2f), 0, z), V(X(-6.6f), 9.6f, z), Vector3.forward, 0.4f, 0.7f, 0.3f, 0.35f); Solid(X(-0.9f), z - 0.25f, X(-2), z + 0.25f); } yield return 0;
            // Ends, back wall with its windows over the apron, closed gaps under the roof.
            foreach (float z in new[] { z0, z1 - 0.3f }) Bx(k, white, 0, Deep, 0, H + 1, z, z + 0.3f); Solid(X(0), z0, X(Deep), z0 + 0.3f); Solid(X(0), z1 - 0.3f, X(Deep), z1); Bx(k, white, Deep - 0.3f, Deep, 0, 1, z0, z1); Bx(k, white, Deep - 0.3f, Deep, 6.4f, H + 1.2f, z0, z1); Solid(X(Deep - 0.3f), z0, X(Deep), z1); Bx(open ? see : k, open ? Clear() : glass, Deep - 0.2f, Deep - 0.1f, 1, 6.4f, z0 + 0.3f, z1 - 0.3f); for (float z = z0 + 0.3f; z <= z1 - 0.2f; z += (len - 0.6f) / Mathf.Round(len / 3.2f)) Bx(k, steel, Deep - 0.3f, Deep, 1, 6.4f, z - 0.06f, z + 0.06f); Bx(k, steel, Deep - 0.3f, Deep, 3.6f, 3.72f, z0, z1); yield return 0;
            // The front: glass from floor to roof in tall panes, two ways in.
            float[] doors = { mid - len * 0.27f, mid + len * 0.27f }; const float Half = 2.3f; var cut = new List<(float a, float b)> { (z0 + 0.3f, doors[0] - Half), (doors[0] + Half, doors[1] - Half), (doors[1] + Half, z1 - 0.3f) };
            foreach (var (a, b) in cut) { Bx(open ? see : k, open ? Clear() : glass, 0.1f, 0.2f, 0.3f, H + 0.6f, a, b); Bx(k, steel, 0, 0.3f, 0, 0.3f, a, b); int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2.6f)); for (int i = 0; i <= n; i++) { float z = Mathf.Lerp(a, b, (float)i / n); Bx(k, steel, 0, 0.3f, 0, H + 0.6f, z - 0.05f, z + 0.05f); } Bx(k, steel, 0, 0.3f, 3.3f, 3.42f, a, b); Solid(X(0), a, X(0.3f), b); }
            foreach (float d in doors) { Bx(k, color, -2.4f, 0.4f, 3.1f, 3.45f, d - Half - 0.5f, d + Half + 0.5f); Bx(open ? see : k, open ? Clear() : glass, 0.1f, 0.2f, 3.45f, H + 0.6f, d - Half, d + Half); foreach (int e in new[] { -1, 1 }) { Bx(k, color, -0.2f, 0.4f, 0, 3.1f, d + e * (Half + 0.05f) - 0.12f, d + e * (Half + 0.05f) + 0.12f); } if (!open) { Bx(k, P("#2A3A42", 0.85f), 0.16f, 0.24f, 0, 3.1f, d - Half, d + Half); foreach (float e in new[] { -1.15f, 0, 1.15f }) Bx(k, steel, 0.06f, 0.26f, 0, 3.1f, d + e - 0.05f, d + e + 0.05f); Solid(X(0), d - Half, X(0.3f), d + Half); } lit.Box(Glow("#FFF1D0"), V(X(-1), 3.08f, d), V(2.2f, 0.03f, 4)); } yield return 0;
            lit.Box(Glow("#FFF0D2"), V(X(-3.4f), H + 0.82f + 0.3f, mid), V(0.5f, 0.05f, len - 2)); Bx(k, color, -7.7f, -7.5f, H + 2.6f, H + 2.9f, z0, z1); if (!open) { for (float z = z0 + 4; z < z1 - 3; z += 6) HillHouses.After(lit).Box(HillHouses.Lamp(), V(X(-0.05f), 5.4f, z), V(0.06f, 3, 4)); yield break; }
            // Inside.
            k.Ground(Skin("tile", "#D8D4C8"), Rect.MinMaxRect(Mathf.Min(X(0), X(Deep)), z0, Mathf.Max(X(0), X(Deep)), z1), 0.05f); for (float z = z0 + 6; z < z1 - 3; z += 8) k.Ground(Skin("tile", "#8FA3A8"), Rect.MinMaxRect(Mathf.Min(X(0.4f), X(Deep - 0.4f)), z, Mathf.Max(X(0.4f), X(Deep - 0.4f)), z + 0.5f), 0.056f);
            for (float z = z0 + 9; z < z1 - 6; z += 12) { k.Cyl(white, V(X(13), 0, z), 0.42f, H + 1.6f, 16, false); Round(new Vector2(X(13), z), 0.45f); } for (int i = 0; i < 6; i++) { float z = z0 + (i + 0.5f) * len / 6; foreach (float d in new[] { 5f, 10, 16 }) { Bx(k, steel, d - 0.16f, d + 0.16f, H - 0.2f, H, z - 3, z + 3); k.Tube(steel, V(X(d), H, z), V(X(d), H + 1.5f, z), 0.03f, 4, false); lit.Box(Glow("#FFF6E2"), V(X(d), H - 0.22f, z), V(0.24f, 0.04f, 5.8f)); } } yield return 0;
            // Counters in two islands, a scale and a screen at each desk, belts behind; people queue between ropes.
            foreach (float c in new[] { mid - len * 0.14f, mid + len * 0.14f })
            {
                float a = c - 6.5f, b = c + 6.5f; Bx(k, white, 7.2f, 7.9f, 0, 1.1f, a, b); Bx(k, color, 7.1f, 8, 1.1f, 1.18f, a, b); Solid(X(7.1f), a, X(9.9f), b); Bx(k, dark, 9, 9.8f, 0, 0.35f, a, b); Bx(k, white, 9.9f, 10.1f, 0, 3.2f, a, b); Solid(X(9.9f), a, X(10.1f), b); Bx(k, color, 9.8f, 10.2f, 3.2f, 4.1f, a, b); for (int i = 0; i < 5; i++) { float z = a + 1.3f + i * 2.6f; Bx(k, dark, 7.5f, 7.56f, 1.3f, 1.75f, z - 0.35f, z + 0.35f); k.Tube(dark, V(X(7.53f), 1.1f, z), V(X(7.53f), 1.32f, z), 0.03f, 5, false); Bx(k, dark, 9.84f, 9.9f, 2, 2.9f, z - 0.9f, z + 0.9f); lit.Box(Glow(i % 2 == 0 ? "#8FD0FF" : "#FFD27A"), V(X(9.82f), 2.45f, z), V(0.03f, 0.74f, 1.6f)); }
                for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { var p = V(X(3.4f + j * 2), 0, a + 1.4f + i * 3.4f); k.Cyl(dark, p, 0.17f, 0.05f, 12); k.Cyl(steel, p, 0.035f, 0.95f, 7); if (i < 3) k.Tube(color, p + Vector3.up * 0.9f, p + V(0, 0.9f, 3.4f), 0.025f, 4, false); } yield return 0;
            }
            // The board: every flight in amber on black.
            Bx(k, dark, 11.6f, 12, 4.6f, 7.2f, mid - 4.4f, mid + 4.4f); foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(X(11.8f), 7.2f, mid + e * 3), V(X(11.8f), H + 1.6f, mid + e * 3), 0.05f, 5, false); foreach (int f in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float y = 6.9f - i * 0.29f, x = X(11.8f) + f * 0.215f, z = mid - f * face * 0; foreach (var (at, w, hex) in new[] { (-3.6f, 0.9f, "#FFC24A"), (-1.3f, 2.4f + i % 3 * 0.4f, "#FFC24A"), (1.7f, 0.7f, "#F4F1E8"), (3.4f, 1.1f, i % 4 == 2 ? "#FF6A4A" : "#6FE08A") }) lit.Box(Glow(hex), V(x, y, z + at * (f * face > 0 ? -1 : 1)), V(0.02f, 0.13f, w)); }
            // Seats in rows by the windows, plants, a round belt with cases going home.
            for (int s = 0; s < 4; s++) { float z = z0 + 7 + s * (len - 14) / 3; for (int j = 0; j < 2; j++) for (int i = 0; i < 4; i++) { float d = 15.4f + j * 2.7f, at = z - 1.2f + i * 0.8f; Bx(k, dark, d, d + 0.55f, 0.42f, 0.5f, at - 0.35f, at + 0.35f); Bx(k, dark, d + (j == 0 ? 0.52f : 0), d + (j == 0 ? 0.58f : 0.06f), 0.5f, 1, at - 0.35f, at + 0.35f); if (i % 3 == 0) k.Tube(steel, V(X(d + 0.28f), 0, at), V(X(d + 0.28f), 0.42f, at), 0.04f, 5, false); } foreach (float d in new[] { 15.4f, 18.1f }) Solid(X(d), z - 1.6f, X(d + 0.6f), z + 1.6f); }
            { var c = V(X(5.2f), 0, mid); k.Cyl(steel, c, 2.3f, 0.45f, 28); k.Cyl(dark, c + Vector3.up * 0.45f, 2.2f, 0.05f, 28); k.Cyl(white, c, 1.1f, 1.5f, 24); k.Dome(P("#3F7A3E", 0.1f), c + Vector3.up * 1.5f, 1, 0.9f, 12, 4); Round(new Vector2(c.x, c.z), 2.3f); string[] bag = { "#8E2F2A", "#22304A", "#2F6B46", "#C98A4A", "#5A4A8E", "#1F2226", "#D9B24A" }; for (int i = 0; i < 9; i++) { float a = i * 0.7f; k.Box(P(bag[i % 7], 0.4f), c + V(Mathf.Cos(a) * 1.66f, 0.72f, Mathf.Sin(a) * 1.66f), V(0.34f, 0.44f + i % 3 * 0.08f, 0.62f), -a * Mathf.Rad2Deg, 0.5f, true, true); } } yield return 0;
        }

        /// A jet bridge from the wall to a plane's door: a round head on the wall, a ribbed tunnel, its leg on wheels.
        public static void Bridge(Kit k, Vector3 a, Vector3 b)
        {
            var white = P("#E4E3DD", 0.4f); var rib = P("#A9AFB2", 0.5f); var dark = P("#3A4045", 0.5f); a.y = b.y = 3.9f; var f = (b - a).normalized; var side = Vector3.Cross(Vector3.up, f); k.Cyl(white, V(a.x, 2.4f, a.z), 2, 3, 16); k.Cyl(dark, V(a.x, 0, a.z), 0.7f, 2.4f, 12); Round(new Vector2(a.x, a.z), 0.8f);
            Beam(k, white, a + f * 1.4f, b - f * 1.5f, side, 2.3f, 2.6f); float len = (b - a).magnitude; for (float s = 2.4f; s < len - 2; s += 1.5f) Beam(k, rib, a + f * s, a + f * (s + 0.16f), side, 2.42f, 2.72f); k.Cyl(rib, V(b.x, 2.5f, b.z), 1.8f, 2.9f, 14); var leg = a + f * (len * 0.72f); foreach (int e in new[] { -1, 1 }) { k.Tube(dark, V(leg.x, 2.7f, leg.z) + side * (e * 1.2f), V(leg.x, 0.5f, leg.z) + side * (e * 1.2f), 0.14f, 8, false); k.Tube(dark, V(leg.x, 0.45f, leg.z) + side * (e * 1.45f), V(leg.x, 0.45f, leg.z) + side * (e * 0.95f), 0.45f, 12); } Round(new Vector2(leg.x, leg.z), 1.5f);
        }
    }

    public partial class Town
    {
        static void SouthPaints(Town t) { HillHousePaints(); SouthSights.Paint = (h, g) => Pt(h, g); SouthSights.Skin = (q, h) => Sf(q, h) ?? Pt(h, 0.15f); SouthSights.Glow = h => Shapes.Glow(Shapes.Hex(h)); SouthSights.Clear = () => HillGlass; SouthSights.Stop = t.Solids; SouthSights.Round = (c, r) => t.SolidRound(c, r, r); }
        static readonly Jet.Livery[] LaxPaint =
        {
            new Jet.Livery { Name = "PACIFIC WEST", Body = "#F6F5F0", Belly = "#D3D6D8", Tail = "#1F6F86", Stripe = "#1F6F86", Engine = "#E9E7E0", Text = "#22304A" }, new Jet.Livery { Name = "SUNSET", Body = "#F4EFE2", Belly = "#E2D6BA", Tail = "#E8762E", Stripe = "#C8322E", Engine = "#E9E1CC", Text = "#8E2F2A" }, new Jet.Livery { Name = "TRANSCOAST", Body = "#DDE1E4", Belly = "#B9BEC2", Tail = "#22304A", Stripe = "#B8321E", Engine = "#C9CDD0", Text = "#22304A" },
            new Jet.Livery { Name = "ALOHA ISLES", Body = "#F6F5F0", Belly = "#D9DCE0", Tail = "#7A3E9A", Stripe = "#D8437A", Engine = "#E9E7E0", Text = "#5A2E7A" }, new Jet.Livery { Name = "NORDIC", Body = "#F4F6F8", Belly = "#C9CDD0", Tail = "#1F3E7A", Stripe = "#1F3E7A", Engine = "#1F3E7A", Text = "#1F3E7A" }, new Jet.Livery { Name = "EVERGREEN CARGO", Body = "#F2F0E8", Belly = "#D3D6D8", Tail = "#2F6B46", Stripe = "#2F6B46", Engine = "#E9E7E0", Text = "#2F6B46" },
        };
        /// Where the terminals stand: number, the line of their glass, which way it looks, from, to, open, color.
        static readonly (int n, float x, int face, float z0, float z1, bool open, string hue)[] LaxHalls = { (1, 1079, 1, 942, 1004, true, "#1F6F9A"), (2, 1079, 1, 874, 936, false, "#C8562E"), (3, 1079, 1, 806, 868, false, "#2F7A56"), (4, 1181, -1, 806, 868, false, "#7A4E9A"), (5, 1181, -1, 874, 936, false, "#B8902E"), (6, 1181, -1, 942, 1004, true, "#B8324A") };

        void PlanLax(West.Cell c)
        {
            var r = c.R; float T = West.TownY; Put("LAX", 1070, r.yMin, 1190, r.yMax, 1700, T, t => t.LaxMiddleSteps(r)).First = 200; Put("LAX apron", r.xMin, r.yMin, r.xMax, r.yMax, 800, T, t => t.LaxApronSteps(r)); Put("LAX life", 1070, r.yMin, 1190, r.yMax, 230, T, t => t.LaxLifeSteps(r));
            foreach (var h in LaxHalls) { var hall = h; float b = h.x - h.face * 21; Put("LAX Terminal " + h.n, Mathf.Min(h.x + h.face * 8, b), h.z0, Mathf.Max(h.x + h.face * 8, b), h.z1, 950, T, t => t.LaxHallSteps(hall.n, hall.x, hall.face, hall.z0, hall.z1, hall.open, hall.hue)); }
            // Jets with their noses at the windows, more of them out by the hangars.
            int n = 0; void Jet1(AirSpec s, float x, float z, float yaw) { int m = n++; float l = s.Length / 2 + 1; Put("Airliner", x - l, z - s.Span, x + l, z + s.Span, 850, T, t => t.LaxJetSteps(s, m), x, z).Yaw = West.Yaw + yaw; }
            for (int i = 0; i < 5; i++) Jet1(i == 2 ? AirSpec.A320 : AirSpec.Medium, 1030, 818 + i * 44, 90); for (int i = 0; i < 5; i++) Jet1(i == 1 ? AirSpec.A320 : AirSpec.Medium, 1232, 818 + i * 44, 270); Jet1(AirSpec.Dreamliner, 950, 830, 0); Jet1(AirSpec.Medium, 950, 905, 270); Jet1(AirSpec.B757, 950, 965, 270);
            for (int i = 0; i < 4; i++) { float a = West.RunwayFlat.yMin + i * West.RunwayFlat.height / 4, b = a + West.RunwayFlat.height / 4; int m = i; Put("LAX runway " + i, West.RunwayFlat.xMin, a, West.RunwayFlat.xMax, b, 1300, T, t => t.LaxRunwaySteps(a, b, m)); }
            Put("LAX planes", West.RunwayFlat.xMin, 1000, West.RunwayFlat.xMax, 2300, 1300, T, t => t.LaxPlaneSteps()).Hi = 1e5f;
        }

        IEnumerator LaxJetSteps(AirSpec s, int n)
        {
            var plane = Airframe.ParkedSteps(root, "Airliner", s, LaxPaint[n == 11 || n == 12 ? 5 : n % 5]); while (plane.MoveNext()) yield return null; bool big = s.Length > 55; Solids.Add(Rect.MinMaxRect(-s.Half + 0.35f, s.NoseD - s.Length + (big ? 23 : 12), s.Half - 0.35f, s.NoseD - (big ? 7 : 1.5f)));   /* under the raised tail you can walk */ if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) Solids.Add(new Rect(e * s.EngineX - 1.05f, s.Z(s.WingD + s.EngineX * 0.5f) - 1, 2.1f, 4.4f));
        }

        /// What you see from the road: the letters, the ring of light, the garage, the tower, the arches, the foreign airlines' hall at the far end.
        IEnumerator LaxMiddleSteps(Rect r)
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); float cx = West.WayC; var slab = Sf("slabs", "#CFC8BA"); foreach (var (x0, x1) in new[] { (1070f, 1081f), (1179f, 1190f) }) k.Ground(slab, Rect.MinMaxRect(x0, 790, x1, r.yMax), 0.02f); k.Ground(slab, Rect.MinMaxRect(1099, 890, 1161, r.yMax), 0.02f); k.Ground(slab, Rect.MinMaxRect(1070, r.yMin, 1190, 788), 0.02f); yield return null;
            foreach (int _ in SouthSights.Theme(k, lit, V(cx, 0, 862))) yield return null; foreach (int _ in SouthSights.Tower(k, lit, V(cx, 0, 905))) yield return null;
            var white = Pt("#F4F5F2", 0.5f); k.Box(Sf("concrete", "#C9C3B6"), V(cx, 0.3f, 1010), V(35, 0.6f, 3.4f), 0, 0.5f, true, true); Solids.Add(new Rect(cx - 17.5f, 1008.3f, 35, 3.4f)); foreach (var (h, x) in new[] { ('L', 11.3f), ('A', 0f), ('X', -11.3f) }) { SouthSights.Letter(k, h, V(cx + x, 0.6f, 1010), 9, white); SouthSights.Letter(HillHouses.After(lit), h, V(cx + x, 0.6f, 1010.07f), 9, HillHouses.Tone("#C6D2F0")); }
            // A clipped ficus hedge behind them, so the white letters stand out from the white pylons.
            for (int i = 0; i < 9; i++) k.Box(LeafMat(i % 2 == 0 ? "35592C" : "3B6231"), V(cx - 16 + i * 4, 4.1f, 1005.4f), V(4.05f, 8.2f + i % 3 * 0.12f, 1.9f + i % 2 * 0.1f), 0, 0.5f, true, true); Solids.Add(new Rect(cx - 18, 1004.4f, 36, 2)); lit.Box(Shapes.Glow(Shapes.Hex("#DCEBFF")), V(cx, 0.62f, 1011.4f), V(33, 0.06f, 0.2f), 0, 0.5f, true, true); yield return null;
            // Fifteen pylons in a ring. They're white glass by day; after dark each is a color, and the colors go round.
            var glow = new Renderer[5]; for (int g = 0; g < 5; g++) { var q = new Kit(); for (int i = g; i < 15; i += 5) { float a = i * Mathf.PI * 2 / 15; var p = V(cx + Mathf.Cos(a) * 13.5f, 0, 987 + Mathf.Sin(a) * 13.5f); q.Cyl(white, p + Vector3.up * 0.5f, 0.98f, 19.4f, 16); SouthSights.Pylon(k, p, 1.1f, 20); } var go = new GameObject("Pylon light").transform; go.SetParent(root, false); q.Build(go, "Light", false, true); glow[g] = go.GetComponentInChildren<Renderer>(); yield return null; }
            string[] hue = { "#7A4CFF", "#3E7BFF", "#35C8F0", "#3FE0A0", "#F2C23A", "#FF7A3C", "#FF4A8A", "#C24CFF" }; int was = -1; parcel.Ticks.Add(t => { int now = Facade.Night ? (int)(t / 3.5f) % 8 : 99; if (now == was) return; was = now; for (int g = 0; g < 5; g++) if (glow[g] != null) glow[g].sharedMaterial = now == 99 ? white : Shapes.Glow(Shapes.Hex(hue[(now + g) % 8])); });
            k.Disc(Sf("grass", "#6F9A45"), V(cx, 0.04f, 987), 11.6f, 32); k.Cyl(Sf("concrete", "#CFC8BA"), V(cx, 0, 987), 2, 0.5f, 20); SolidRound(new Vector2(cx, 987), 2, 2);
            // The garage: three open decks on posts, their cars behind low walls, a ramp at one end.
            { float x0 = 1105, x1 = 1155, z0 = 924, z1 = 962; var conc = Sf("concrete", "#D6D1C5"); for (int f = 0; f < 4; f++) { float y = f * 3.1f; if (f > 0) { k.Box(conc, V(cx, y, 943), V(x1 - x0, 0.35f, z1 - z0), 0, 0.5f, true, true); } if (f > 0) foreach (int e in new[] { -1, 1 }) { k.Box(conc, V(cx, y + 0.6f, 943 + e * 18.9f), V(50, 1, 0.2f), 0, 0.5f, true, true); k.Box(conc, V(cx + e * 24.9f, y + 0.6f, 943), V(0.2f, 1, 38), 0, 0.5f, true, true); } if (f < 3) for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 0, 1 }) k.Block(conc, V(x0 + 1 + i * 9.6f, y, 943 + e * 18), V(0.6f, 3.1f, 0.6f)); if (Pace.Long) yield return null; }
              foreach (int e in new[] { -1, 1 }) { k.Cyl(conc, V(cx + e * 22, 0, 964.5f), 2.6f, 13.5f, 20); SolidRound(new Vector2(cx + e * 22, 964.5f), 2.6f, 2.6f); k.Cyl(Pt("#1F6F9A", 0.5f), V(cx + e * 22, 13.5f, 964.5f), 2.9f, 0.4f, 20); Sign(V(cx + e * 22, 10.4f, 967.14f), 0, e < 0 ? "P1" : "P2", "#1F6F9A", 2.6f, 1.6f, root); } for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 0, 1 }) Spot(V(x0 + 1 + i * 9.6f, 0, 943 + e * 18), 0.35f); Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), MapBlock, 3)); } yield return null;
            // At the far end, across the top of the loop.
            { float z = 786; Mass(k, Sf("stucco", "#F0EEE6"), 1084, r.yMin + 1, 1176, z, 0, 11); Panes(k, Pt("#3B5B68", 0.9f), Pt("#C4C9CC", 0.65f), false, 1, z, 1086, 1174, 5.6f, 22, 3.5f, 8.6f); for (int i = 0; i < 6; i++) { float a = 1084 + i * 15.34f, b = a + 15.34f; for (int j = 0; j < 6; j++) { float u = j / 6f, w = (j + 1) / 6f; float Y(float q) => 11.2f + Mathf.Sin(q * Mathf.PI) * 2.6f; Sheet(k, Pt("#F7F6F1", 0.5f), V(Mathf.Lerp(a, b, u), Y(u), r.yMin + 0.5f), V(Mathf.Lerp(a, b, w), Y(w), r.yMin + 0.5f), V(Mathf.Lerp(a, b, w), Y(w), z + 3.5f), V(Mathf.Lerp(a, b, u), Y(u), z + 3.5f)); Sheet(k, Pt("#DAD8D0", 0.3f), V(Mathf.Lerp(a, b, u), 10.9f, z + 0.1f), V(Mathf.Lerp(a, b, w), 10.9f, z + 0.1f), V(Mathf.Lerp(a, b, w), Y(w), z + 0.1f), V(Mathf.Lerp(a, b, u), Y(u), z + 0.1f)); } if (Pace.Long) yield return null; } Doors(k, lit, Pt("#1F4E79", 0.5f), false, 1, z, cx, 4.2f); Sign(V(cx, 9.4f, z + 0.5f), 0, "INTERNATIONAL TERMINAL", "#1F4E79", 24, 1.7f, root); } yield return null;
            foreach (var (x0, z0, x1, z1) in new[] { (1099f, 838f, 1161f, 1016f) }) Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), Shapes.Hex("#CFE0B4"), 2)); Map.Add((new Rect(cx - 12, 850, 24, 24), Shapes.Hex("#F7F5EE"), 3));
            lit.Build(root, "LAX lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Lights after dark"); var up = Steps(k, root, "LAX"); while (up.MoveNext()) yield return null;
        }

        IEnumerator LaxHallSteps(int n, float x, int face, float z0, float z1, bool open, string hue)
        {
            SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); var see = new Kit(); foreach (int _ in SouthSights.Terminal(k, lit, see, x, face, z0, z1, open, hue)) yield return null; float yaw = face > 0 ? 90 : 270, mid = (z0 + z1) / 2, back = x - face * 21; Map.Add((Rect.MinMaxRect(Mathf.Min(x, back), z0, Mathf.Max(x, back), z1), MapBlock, 3));
            Sign(V(x + face * 8.1f, 9.9f, mid), yaw, "TERMINAL " + n, hue, 13, 1.5f, root); foreach (int e in new[] { -1, 1 }) Sign(V(x + face * 2.5f, 3.9f, mid + e * (z1 - z0) * 0.27f), yaw, e * face > 0 ? "ARRIVALS" : "DEPARTURES", hue, 4.6f, 0.7f, root); yield return null;
            // Bridges to the planes behind: each gate that has one.
            for (int i = 0; i < 5; i++) { float z = 818 + i * 44; if (z < z0 + 2 || z > z1 - 2) continue; var nose = V(face > 0 ? 1044.5f : 1217.5f, 0, z + face * 3.6f); SouthSights.Bridge(k, V(back - face * 0.6f, 0, Mathf.Clamp(z + face * 9, z0 + 3, z1 - 3)), nose); if (Pace.Long) yield return null; }
            if (open) { var d = face > 0 ? 90f : 270f; foreach (var (a, b, y) in new[] { (3.4f, -0.14f, 180f), (5.4f, -0.2f, 180), (4.2f, 0.1f, 180), (13.6f, 0.05f, 0), (12.2f, -0.3f, 90), (8.5f, 0.2f, 0), (8.5f, 0.1f, 0), (8.5f, -0.1f, 0), (17, 0.38f, 180) }) SeatAt(V(x - face * a, 0.06f, mid + b * (z1 - z0)), d + y, Rest.Stand); }
            lit.Build(root, open ? "Hall lamps" : "Hall lights", false, true); LitAfterDark(HillHouses.After(lit), root, "Windows after dark"); see.Build(root, "Hall glass", false, true); var up = Steps(k, root, "Terminal"); while (up.MoveNext()) yield return null;
        }

        /// The concrete behind the halls with its yellow lines, two hangars, the fence round all of it.
        IEnumerator LaxApronSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var conc = Sf("concrete", "#BDB8AC"); var joint = Sf("concrete", "#9A958A"); var line = Pt("#E8B92E", 0.2f); var white = Pt("#F2F1EC", 0.3f);
            foreach (var (x0, x1) in new[] { (r.xMin, 1070f), (1190, r.xMax) }) { k.Ground(conc, Rect.MinMaxRect(x0, r.yMin, x1, r.yMax), 0.02f); for (float z = r.yMin + 12; z < r.yMax; z += 12) k.Ground(joint, Rect.MinMaxRect(x0, z, x1, z + 0.12f), 0.026f); for (float x = x0 + 12; x < x1; x += 12) k.Ground(joint, Rect.MinMaxRect(x, r.yMin, x + 0.12f, r.yMax), 0.027f); if (Pace.Long) yield return null; }
            for (int i = 0; i < 5; i++) { float z = 818 + i * 44; k.Ground(line, Rect.MinMaxRect(984, z - 0.1f, 1049, z + 0.1f), 0.034f); k.Ground(line, Rect.MinMaxRect(1213, z - 0.1f, 1258, z + 0.1f), 0.034f); foreach (int e in new[] { -1, 1 }) k.Ground(Pt("#C8322E", 0.2f), Rect.MinMaxRect(1008, z + e * 20 - 0.08f, 1054, z + e * 20 + 0.08f), 0.035f); for (int j = 0; j < 3; j++) k.Ground(white, Rect.MinMaxRect(1046 + j * 1.2f, z - 1.4f, 1046.4f + j * 1.2f, z + 1.4f), 0.036f); } k.Ground(line, Rect.MinMaxRect(983.9f, r.yMin + 8, 984.1f, r.yMax - 8), 0.034f); yield return null;
            // The hangars stand along Manchester with their doors to the field.
            for (int h = 0; h < 2; h++)
            {
                float z0 = 790 + h * 112, z1 = z0 + 96, x0 = r.xMin + 6, x1 = x0 + 44, H = 15; var skin = Sf("corrugated", h == 0 ? "#DDE2E4" : "#E6E0D0", 2) ?? white; var roof = Sf("corrugated", "#9FB0B8", 2); string hue = h == 0 ? "#1F6F86" : "#2F6B46"; Mass(k, skin, x0, z0, x1, z1, 0, H); for (int b = 0; b < 2; b++) { float a = z0 + b * 48, m = a + 24; for (int j = 0; j < 10; j++) { float u = -24 + j * 4.8f, v = u + 4.8f; float Y(float q) => H + 6 * (1 - q * q / 576); Sheet(k, roof, V(x0 - 0.5f, Y(u), m + u), V(x0 - 0.5f, Y(v), m + v), V(x1 + 0.8f, Y(v), m + v), V(x1 + 0.8f, Y(u), m + u)); foreach (float x in new[] { x0, x1 }) Sheet(k, skin, V(x, H, m + u), V(x, H, m + v), V(x, Y(v), m + v), V(x, Y(u), m + u)); } for (int j = 0; j < 8; j++) k.Box(Pt(j % 2 == 0 ? "#C9CFD2" : "#B9C0C4", 0.4f), V(x1 + 0.1f + j % 2 * 0.14f, 6.3f, a + 4 + j * 5.7f), V(0.2f, 12.6f, 5.6f), 0, 0.5f, true, true); k.Box(Pt(hue, 0.5f), V(x1 + 0.3f, 13.7f, m), V(0.5f, 1.6f, 47), 0, 0.5f, true, true); if (Pace.Long) yield return null; Sign(V(x1 + 0.6f, 16.8f, m), 90, h == 0 ? "PACIFIC WEST" : "AIR CARGO", hue, 17, 2.4f, root); Sign(V(x0 - 0.1f, 11.5f, m), 270, h == 0 ? "PACIFIC WEST" : "AIR CARGO", hue, 17, 2.4f, root); Panes(k, Pt("#3B5B68", 0.85f), Pt("#8E979C", 0.5f), true, -1, x0, a + 3, a + 45, 6, 8, 3.4f, 1.8f); } yield return null;
            }
            // Light masts, the fences.
            foreach (var (x, z) in new[] { (925f, 782f), (925f, 895f), (925f, 1008f), (1002f, 840f), (1002f, 928f), (1002f, 1010f), (1256f, 840f), (1256f, 928f), (1256f, 1010f) }) { k.Cyl(Pt("#8E979C", 0.5f), V(x, 0, z), 0.3f, 22, 10, true, 0.5f, 0.16f); Spot(V(x, 0, z), 0.4f); foreach (int e in new[] { -1, 1 }) { k.Box(Pt("#3A4045", 0.5f), V(x, 21.8f, z + e * 1.3f), V(0.5f, 0.5f, 1.8f), 0, 0.5f, true, true); lit.Box(Shapes.Glow(Shapes.Hex("#FFF2D0")), V(x, 21.52f, z + e * 1.3f), V(0.4f, 0.04f, 1.6f), 0, 0.5f, true, true); } } yield return null;
            var fence = new List<(Vector3 a, Vector3 b)> { (V(r.xMin + 0.5f, 0, r.yMin + 0.5f), V(r.xMin + 0.5f, 0, r.yMax - 0.5f)), (V(r.xMin + 0.5f, 0, r.yMax - 0.5f), V(1070, 0, r.yMax - 0.5f)), (V(1070, 0, 1004), V(1070, 0, r.yMax - 0.5f)), (V(1070, 0, r.yMin), V(1070, 0, 806)), (V(1190, 0, r.yMin), V(1190, 0, 806)), (V(1190, 0, 1004), V(1190, 0, r.yMax - 0.5f)), (V(1190, 0, r.yMax - 0.5f), V(r.xMax - 0.5f, 0, r.yMax - 0.5f)), (V(r.xMax - 0.5f, 0, r.yMin + 0.5f), V(r.xMax - 0.5f, 0, r.yMax - 0.5f)) }; foreach (float x in new[] { 1070f, 1190 }) { fence.Add((V(x, 0, 868), V(x, 0, 874))); fence.Add((V(x, 0, 936), V(x, 0, 942))); }
            foreach (var (a, b) in fence) { ChainFence(k, a, b, 2.6f); Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.2f, Mathf.Min(a.z, b.z) - 0.2f, Mathf.Max(a.x, b.x) + 0.2f, Mathf.Max(a.z, b.z) + 0.2f)); if (Pace.Long) yield return null; }
            bool Planes(Vector3 p) { foreach (var z in new[] { 818f, 862, 906, 950, 994 }) if (Mathf.Abs(p.z - z) < 18.6f && (p.x > 1005 && p.x < 1056 || p.x > 1206)) return true; return p.x > 918 && p.x < 984; }
            { var fill = Dress(k, lit, fronts, Rect.MinMaxRect(986, r.yMin + 4, 1056, r.yMax - 4), Fill.Apron, 41, "#1F4E79", 11, 2, Planes); while (fill.MoveNext()) yield return null; } { var fill = Dress(k, lit, fronts, Rect.MinMaxRect(1214, r.yMin + 4, r.xMax - 3, r.yMax - 4), Fill.Apron, 43, "#1F4E79", 11, 2, Planes); while (fill.MoveNext()) yield return null; }
            var done = Done(k, lit, fronts, "Apron"); while (done.MoveNext()) yield return null;
        }

        /// Palms in rows, taxis and vans along the curb, people with their cases.
        IEnumerator LaxLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(1070, r.yMin, 1190, r.yMax)); fronts.Pick = WestPick; float cx = West.WayC; void Car(string kind, float x, float z, float yaw, string paint) { ParkedCars.Put(kind, V(x, 0.04f, z), yaw, paint); Solids.Add(new Rect(x - 0.95f, z - 2.3f, 1.9f, 4.6f)); }
            foreach (float x in new[] { 1101.4f, 1158.6f }) foreach (float z in new[] { 894f, 912, 921, 966, 1013 }) Palm(V(x, 0, z), 12 + (int)z % 3); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; Palm(V(cx + Mathf.Cos(a) * 8.4f, 0, 987 + Mathf.Sin(a) * 8.4f), 9 + i % 3); } yield return null;
            string[] kind = { "bl-taxi", "bl-van", "bl-sedan", "bl-taxi", "bl-luxe", "bl-taxi" }, paint = { "#F2B83A", "#E9E8E4", "#1F2226", "#F2B83A", "#7A1B1F", "#F2B83A" }; for (int f = 0; f < 3; f++) for (int i = 0; i < 9; i++) { float x = 1108 + i * 5.4f; if ((i * 5 + f * 3) % 7 < 2) continue; ParkedCars.Put(ParkedCars.Any(i * 5 + f), V(x, 0.04f + f * 3.1f + (f > 0 ? 0.18f : 0), f == 1 ? 930 : 956), f == 1 ? 0 : 180, CarPaints[(i * 3 + f) % CarPaints.Length]); if (f == 0) Solids.Add(new Rect(x - 0.95f, 953.7f, 1.9f, 4.6f)); if (Pace.Long) yield return null; }
            foreach (var h in LaxHalls) for (int i = 0; i < 3; i++) { float z = h.z0 + 8 + i * 21 + h.n % 3, side = h.x + h.face * 4.1f; if (h.z0 < 840 && z < 842) continue; fronts.Details.Add(d => { var q = V(side - h.face * 2.6f, 0.06f, z); for (int j = 0; j < 3; j++) { d.Block(Pt(CarPaints[(j * 3 + h.n + 1) % CarPaints.Length], 0.35f), q + V(0, 0, j * 0.62f), V(0.3f, 0.6f + j % 2 * 0.14f, 0.44f)); d.Tube(Pt("#8E979C", 0.5f), q + V(0, 0.6f, j * 0.62f), q + V(0, 1, j * 0.62f), 0.02f, 4, false); } }); SeatAt(V(side - h.face * 2.7f, 0.04f, z - 0.9f), h.face > 0 ? 90 : 270, Rest.Stand); if (i == 1) SeatAt(V(side - h.face * 2.4f, 0.04f, z + 2.6f), h.face > 0 ? 200 : 20, Rest.Stand); } yield return null;
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 12; i++) Shrub(p, cx - 13.5f + i * 2.45f, 1013.2f, 0.42f, "5B8B45", i % 2 == 0 ? "#D8437A" : "#F0B03C", i); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; Shrub(p, cx + Mathf.Cos(a) * 3.4f, 987 + Mathf.Sin(a) * 3.4f, 0.45f, "6F8F4A", i % 2 == 0 ? "#8E6CC8" : "#F4F1E8", i); } for (int i = 0; i < 4; i++) Bench(p, cx - 18 + i * 12, 920.6f, 180); });
            foreach (var (x, z, y) in new[] { (cx - 5f, 1014.5f, 180f), (cx - 4.2f, 1014.9f, 200f), (cx + 9, 884, 200), (cx + 10, 884.8f, 180), (cx - 12, 895, 60), (cx + 2, 877, 180), (cx - 15, 971, 90) }) SeatAt(V(x, 0.05f, z), y, Rest.Stand); foreach (var (x, z) in new[] { (1102f, 1004f), (1158, 1004), (1102, 972), (1158, 972), (1102, 900), (1158, 900) }) { GlobeLamp(k, V(x, 0, z), 4.4f); Spot(V(x, 0, z), 0.2f); }
            var done = Done(k, lit, fronts, "LAX life"); while (done.MoveNext()) yield return null;
        }

        // ---------- The field ----------

        IEnumerator LaxRunwaySteps(float z0, float z1, int n)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var f = West.RunwayFlat; float X = West.RunwayX, from = West.LaxZ0 + 20, to = f.yMax - 20; var tar = Sf("asphalt", "#5A5C5F"); var white = Pt("#F2F1EC", 0.2f); var yellow = Pt("#E8B92E", 0.2f); float Lo(float a) => Mathf.Max(a, z0); float Hi(float b) => Mathf.Min(b, z1); void G(Material m, float x0, float x1, float a, float b, float y) { a = Lo(a); b = Hi(b); if (b > a) k.Ground(m, Rect.MinMaxRect(x0, a, x1, b), y); }
            for (float z = z0; z < z1 - 1; z += (z1 - z0) / 4) { k.Ground(Sf("grass", (int)(z / 109) % 2 == 0 ? "#8FA05A" : "#869A54"), Rect.MinMaxRect(f.xMin, z, f.xMax, z + (z1 - z0) / 4), 0); if (Pace.Long) yield return null; }
            const float Way = 51, W = 23; G(Sf("concrete", "#A9A598"), X - W - 5, X + W + 5, from, to, 0.03f); G(tar, X - W, X + W, from, to, 0.05f); G(tar, X + Way - 9, X + Way + 9, from, to, 0.05f); foreach (float z in new[] { from + 2, 1250, 1640, 2050, to - 24 }) G(tar, X + W - 1, X + Way, z, z + 22, 0.045f); yield return null;
            foreach (int e in new[] { -1, 1 }) G(white, X + e * (W - 1.4f) - 0.4f, X + e * (W - 1.4f) + 0.4f, from, to, 0.08f); for (float z = from + 90; z < to - 90; z += 50) G(white, X - 0.45f, X + 0.45f, z, z + 30, 0.08f); G(yellow, X + Way - 0.12f, X + Way + 0.12f, from + 12, to - 12, 0.08f); foreach (float z in new[] { from + 13, 1261, 1651, 2061, to - 13 }) G(yellow, X + W, X + Way, z - 0.12f, z + 0.12f, 0.08f); foreach (float z in new[] { 1251f, 1641, 2051 }) for (int i = 0; i < 4; i++) { if (z < z0 || z + 20 > z1) continue; k.Ground(yellow, Rect.MinMaxRect(X + W + 5 + i * 0.7f, z, X + W + 5.3f + i * 0.7f, z + 20), 0.085f); } yield return null;
            // Bars at both ends, the blocks where wheels should touch, the numbers.
            foreach (int e in new[] { 0, 1 }) { float B(float a) => e == 0 ? from + a : to - a; for (int i = 0; i < 12; i++) { float x = X - 17.6f + i * 3.2f; G(white, x - 0.9f, x + 0.9f, Mathf.Min(B(6), B(34)), Mathf.Max(B(6), B(34)), 0.08f); } foreach (int s in new[] { -1, 1 }) { G(white, X + s * 9 - 3, X + s * 9 + 3, Mathf.Min(B(260), B(300)), Mathf.Max(B(260), B(300)), 0.08f); for (int j = 0; j < 3; j++) G(white, X + s * (6 + j * 2.6f) - 0.9f, X + s * (6 + j * 2.6f) + 0.9f, Mathf.Min(B(160), B(182)), Mathf.Max(B(160), B(182)), 0.08f); } }
            { bool west = n == 0; if (west || n == 3) { float z = west ? from + 46 : to - 46; int s = west ? 1 : -1; void Bar(float a, float b, float c, float d) { k.Ground(white, Rect.MinMaxRect(Mathf.Min(X + s * a, X + s * b), Mathf.Min(z + s * c, z + s * d), Mathf.Max(X + s * a, X + s * b), Mathf.Max(z + s * c, z + s * d)), 0.08f); } void Digit(int q, float x) { bool[] on = q == 2 ? new[] { true, false, true, true, true, false, true } : q == 5 ? new[] { true, true, false, true, false, true, true } : q == 0 ? new[] { true, true, true, false, true, true, true } : new[] { true, false, true, false, false, true, false }; if (on[0]) Bar(x - 2, x + 2, 11.2f, 12); if (on[1]) Bar(x - 2, x - 1.2f, 6, 12); if (on[2]) Bar(x + 1.2f, x + 2, 6, 12); if (on[3]) Bar(x - 2, x + 2, 5.6f, 6.4f); if (on[4]) Bar(x - 2, x - 1.2f, 0, 6); if (on[5]) Bar(x + 1.2f, x + 2, 0, 6); if (on[6]) Bar(x - 2, x + 2, 0, 0.8f); } Digit(west ? 0 : 2, -3); Digit(west ? 7 : 5, 3); } } yield return null;
            // Lamps along every edge, signs at the turnings.
            var lamp = Shapes.Glow(Shapes.Hex("#FFF2D0")); var blue = Shapes.Glow(Shapes.Hex("#4A7BFF")); for (float z = Mathf.Ceil(z0 / 20) * 20; z < z1; z += 20) { if (z < from || z > to) continue; foreach (int e in new[] { -1, 1 }) { k.Cyl(white, V(X + e * 25, 0.03f, z), 0.12f, 0.35f, 6); lit.Dome(lamp, V(X + e * 25, 0.38f, z), 0.28f, 0.34f, 6, 2); lit.Dome(blue, V(X + Way + e * 10, 0.05f, z), 0.26f, 0.34f, 6, 2); } } foreach (float z in new[] { 1246f, 1636, 2046 }) if (z > z0 && z < z1) { k.Block(Pt("#1F2226", 0.4f), V(X + W + 7, 0, z), V(3, 1.1f, 0.3f)); foreach (int e in new[] { -1, 1 }) Sign(V(X + W + 7, 0.62f, z + e * 0.17f), e > 0 ? 0 : 180, z < 1300 ? "A3  25L" : z < 1700 ? "A5  25L" : "A7  25L", "#C8322E", 2.8f, 0.8f, root); }
            if (n == 2) { var p = V(f.xMin + 9, 0, 1900); k.Cyl(Pt("#C8322E", 0.4f), p, 0.09f, 6, 7); for (int i = 0; i < 5; i++) k.Tube(Pt(i % 2 == 0 ? "#E8762E" : "#F4F1E8", 0.3f), p + V(0, 5.9f - i * 0.1f, 0.1f + i * 0.7f), p + V(0, 5.8f - i * 0.1f, 0.8f + i * 0.7f), 0.42f - i * 0.05f, 10, false, 0.37f - i * 0.05f); }
            lit.Build(root, "Field lights", false, true); var up = Steps(k, root, "Runway", false); while (up.MoveNext()) yield return null;
        }

        /// Two jets that never stop: in over the city from the east, down, back along the taxiway, and away over the sea.
        IEnumerator LaxPlaneSteps()
        {
            var jets = new Transform[2]; var roar = new AudioSource[2]; for (int i = 0; i < 2; i++) { var g = new GameObject("Jet").transform; g.SetParent(root, false); jets[i] = g; g.localPosition = V(0, -400, 0); var s = i == 0 ? AirSpec.Medium : AirSpec.A320; var plane = Airframe.ParkedSteps(g, "Airliner", s, LaxPaint[i * 2]); while (plane.MoveNext()) yield return null; var hum = roar[i] = g.gameObject.AddComponent<AudioSource>(); hum.clip = AirSounds.Clip("takeoff"); hum.spatialBlend = 1; hum.minDistance = 30; hum.maxDistance = 1200; hum.rolloffMode = AudioRolloffMode.Logarithmic; hum.dopplerLevel = 0.4f; hum.loop = true; hum.volume = 0; if (hum.clip != null) hum.time = i * hum.clip.length * 0.4f; }
            parcel.Ticks.Add(t => { for (int i = 0; i < 2; i++) { if (jets[i] == null) return; bool seen = LaxFlight((t + i * 122) % 244, out var p, out float yaw, out float nose); if (jets[i].gameObject.activeSelf != seen) jets[i].gameObject.SetActive(seen); jets[i].localPosition = p; jets[i].localRotation = Quaternion.Euler(-nose, yaw, 0); var hum = roar[i]; if (!seen || hum.clip == null) continue; if (!hum.isPlaying) hum.Play(); float loud = LaxRoar((t + i * 122) % 244); hum.volume = Mathf.MoveTowards(hum.volume, loud, Time.deltaTime * 0.35f); hum.pitch = 0.62f + 0.42f * hum.volume; } });
        }
        /// How loud a jet's engines are then: easy on the way down, a roar as it brakes, a whistle along the taxiway, everything for the takeoff.
        static float LaxRoar(float t) => t < 21 ? 0.5f : t < 24 ? 0.3f : t < 38 ? 0.85f : t < 50 ? Mathf.Lerp(0.85f, 0.16f, (t - 38) / 12) : t < 172 ? 0.16f : t < 180 ? Mathf.Lerp(0.16f, 1, (t - 172) / 8) : t < 212 ? 1 : 0.8f;
        /// Where a jet is, so many seconds into its round. False: gone over the sea.
        public static bool LaxFlight(float t, out Vector3 at, out float yaw, out float nose)
        {
            const float Way = 51, R = Way / 2, Down = 2250, West0 = 852, East = 2440, V0 = 66; float X = West.RunwayX; yaw = 180; nose = 0;
            if (t < 22) { float z = Down + (22 - t) * V0, u = z - Down; at = V(X, Mathf.Max(0, u * 0.0524f - 3 * (1 - Mathf.Exp(-u / 60))), z); nose = t > 17 ? 4 : 2.5f; return true; }
            t -= 22; if (t < 34) { at = V(X, 0, Down - (V0 * t - (V0 - 12) / 68f * t * t)); nose = Mathf.Max(0, 4 - t * 1.6f); return true; } float end = Down - (V0 * 34 - (V0 - 12) / 68f * 34 * 34);
            t -= 34; float roll = (end - West0) / 12; if (t < roll) { at = V(X, 0, end - 12 * t); return true; }
            t -= roll; const float Turn = 9; if (t < Turn) { float a = t / Turn * Mathf.PI; at = V(X + R - Mathf.Cos(a) * R, 0, West0 - Mathf.Sin(a) * R); yaw = 180 - a * Mathf.Rad2Deg; return true; }
            t -= Turn; float taxi = (East - West0) / 17; if (t < taxi) { at = V(X + Way, 0, West0 + 17 * t); yaw = 0; return true; }
            t -= taxi; if (t < Turn) { float a = t / Turn * Mathf.PI; at = V(X + R + Mathf.Cos(a) * R, 0, East + Mathf.Sin(a) * R); yaw = -a * Mathf.Rad2Deg; return true; }
            t -= Turn; if (t < 5) { at = V(X, 0, East); return true; } t -= 5; if (t < 25) { at = V(X, 0, East - 1.5f * t * t); nose = Mathf.Clamp((t - 23) * 4, 0, 8); return true; }
            t -= 25; if (t < 36) { at = V(X, 75 * t * 0.13f * Mathf.Min(1, t / 8), East - 937.5f - 75 * t); nose = 8 + Mathf.Min(3, t); return true; } at = V(X, -400, 0); return false;
        }
    }
}
