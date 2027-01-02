using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The parts the sights abroad are carved from: columns with capitals, arcades with real arches,
    /// pediments, balustrades, statues, fountains, ribbed domes, café tables, boats and trains.
    public partial class Town
    {
        /// A column on its foot: plinth, rings, a shaft that swells and tapers, and a capital. leafy gives it carved corners.
        public static void EuroColumn(Kit k, Material m, Vector3 at, float r, float h, bool leafy = true, int sides = 14)
        {
            var up = Vector3.up; float w = r * 2.7f;
            k.Block(m, at, new Vector3(w, r * 0.45f, w)); k.Cyl(m, at + up * r * 0.45f, r * 1.28f, r * 0.24f, sides, true, 0.5f, r * 1.22f); k.Cyl(m, at + up * r * 0.69f, r * 1.12f, r * 0.2f, sides, true, 0.5f, r * 1.05f);
            float y0 = r * 0.89f, cap = r * (leafy ? 2.1f : 1.1f), y1 = h - cap;
            k.Cyl(m, at + up * y0, r, (y1 - y0) * 0.35f, sides, false, 0.5f, r); k.Cyl(m, at + up * (y0 + (y1 - y0) * 0.35f), r, (y1 - y0) * 0.65f, sides, false, 0.5f, r * 0.84f);
            k.Cyl(m, at + up * y1, r * 0.98f, r * 0.16f, sides, true);
            if (leafy)
            {
                k.Cyl(m, at + up * (y1 + r * 0.16f), r * 0.86f, cap - r * 0.52f, sides, false, 0.5f, r * 1.25f);
                for (int row = 0; row < 2; row++) for (int i = 0; i < 8; i++)
                    { float a = (i + row * 0.5f) * Mathf.PI / 4, b = 0.24f; float y = y1 + r * (0.16f + row * 0.62f); Vector3 D(float g, float rr, float yy) => at + new Vector3(Mathf.Cos(g) * rr, yy, Mathf.Sin(g) * rr); k.Quad(m, D(a + b, r * 0.92f, y), D(a + b * 0.6f, r * (1.24f + row * 0.1f), y + r * 0.72f), D(a - b * 0.6f, r * (1.24f + row * 0.1f), y + r * 0.72f), D(a - b, r * 0.92f, y), Vector2.zero, Vector2.up * 0.3f, new Vector2(0.2f, 0.3f), Vector2.right * 0.2f); }
            }
            else k.Cyl(m, at + up * (y1 + r * 0.16f), r * 0.86f, cap - r * 0.52f, sides, false, 0.5f, r * 1.3f);
            k.Block(m, at + up * (h - r * 0.36f), new Vector3(w, r * 0.36f, w));
        }

        /// A wall from a to b (left to right as you look at it) with n arched openings: each `open` of its bay wide,
        /// springing at `spring` over the wall's foot. kind 1 round, 2 pointed. deep: how thick the wall is; back: what closes the arches.
        public static void EuroArches(Kit k, Material m, Vector3 a, Vector3 b, float high, int n, float open, float spring, int kind, float deep, Material back = null, Material edge = null, bool inside = false)
        {
            var dir = b - a; dir.y = 0; float len = dir.magnitude; dir /= len; var o = Vector3.Cross(Vector3.up, dir); float bay = len / n, half = bay * open / 2; const int cut = 6; edge = edge != null ? edge : m;
            Vector3 W(float x, float y, float d) => a + dir * x + Vector3.up * y - o * d;
            void F(Material mm, float x0, float x1, float y0a, float y0b, float y1, float d) => k.Quad(mm, W(x0, y0a, d), W(x0, y1, d), W(x1, y1, d), W(x1, y0b, d), new Vector2(x0, y0a) / 2, new Vector2(x0, y1) / 2, new Vector2(x1, y1) / 2, new Vector2(x1, y0b) / 2);
            void B(Material mm, float x0, float x1, float y0a, float y0b, float y1, float d) => k.Quad(mm, W(x1, y0b, d), W(x1, y1, d), W(x0, y1, d), W(x0, y0a, d), new Vector2(x1, y0b) / 2, new Vector2(x1, y1) / 2, new Vector2(x0, y1) / 2, new Vector2(x0, y0a) / 2);
            float rise = Mathf.Max(0.2f, Mathf.Min(kind == 2 ? half * 1.65f : half, high - spring - 0.25f));   // wide low openings get a flat arch
            for (int i = 0; i < n; i++)
            {
                float x0 = i * bay, mid = x0 + bay / 2, l = mid - half, r = mid + half, x1 = x0 + bay;
                F(m, x0, l, 0, 0, high, 0); F(m, r, x1, 0, 0, high, 0); if (inside) { B(m, x0, l, 0, 0, high, deep); B(m, r, x1, 0, 0, high, deep); }
                k.Quad(m, W(l, 0, 0), W(l, spring, 0), W(l, spring, deep), W(l, 0, deep), Vector2.zero, new Vector2(0, spring) / 2, new Vector2(deep, spring) / 2, new Vector2(deep, 0) / 2);
                k.Quad(m, W(r, 0, deep), W(r, spring, deep), W(r, spring, 0), W(r, 0, 0), Vector2.zero, new Vector2(0, spring) / 2, new Vector2(deep, spring) / 2, new Vector2(deep, 0) / 2);
                if (back != null) k.Quad(back, W(l, 0, deep), W(l, spring + rise, deep), W(r, spring + rise, deep), W(r, 0, deep), Vector2.zero, new Vector2(0, spring) / 2, new Vector2(half, spring) / 2, new Vector2(half, 0) / 2);
                float Y(float t) => spring + (kind == 2 ? rise * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(t), 1.7f))) : rise * Mathf.Sqrt(Mathf.Max(0, 1 - t * t)));
                for (int j = 0; j < cut; j++)
                {
                    float t0 = -Mathf.Cos(j * Mathf.PI / cut), t1 = -Mathf.Cos((j + 1) * Mathf.PI / cut), xa = mid + t0 * half, xb = mid + t1 * half, ya = Y(t0), yb = Y(t1);
                    F(m, xa, xb, ya, yb, high, 0); if (inside) B(m, xa, xb, ya, yb, high, deep);
                    k.Quad(m, W(xb, yb, 0), W(xb, yb, deep), W(xa, ya, deep), W(xa, ya, 0), Vector2.zero, new Vector2(0, deep) / 2, new Vector2(xb - xa, deep) / 2, new Vector2(xb - xa, 0) / 2);
                    // The ring of stones round the arch.
                    float g = bay * 0.045f; var pa = W(xa, ya, -0.07f); var pb = W(xb, yb, -0.07f); Vector3 Of(float t, float y) { var v = dir * t + Vector3.up * Mathf.Max(0.05f, (y - spring) / Mathf.Max(0.01f, rise)); return v.normalized * g * 1.6f; }
                    k.Quad(edge, pa, pa + Of(t0, ya), pb + Of(t1, yb), pb, Vector2.zero, Vector2.up * 0.2f, new Vector2(0.4f, 0.2f), Vector2.right * 0.4f); k.Quad(edge, pb, W(xb, yb, 0), W(xa, ya, 0), pa, Vector2.zero, Vector2.up * 0.1f, new Vector2(0.4f, 0.1f), Vector2.right * 0.4f);
                    k.Quad(edge, pa + Of(t0, ya), W(xa, ya, 0) + Of(t0, ya), W(xb, yb, 0) + Of(t1, yb), pb + Of(t1, yb), Vector2.zero, Vector2.up * 0.1f, new Vector2(0.4f, 0.1f), Vector2.right * 0.4f);
                }
                // The block each arch springs from.
                foreach (var (p, q) in new[] { (x0, l), (r, x1) }) if (q - p > 0.05f) k.Box(edge, W((p + q) / 2, spring - 0.12f, deep / 2 - 0.05f), new Vector3(q - p + 0.14f, 0.24f, deep + 0.18f), Quaternion.LookRotation(-o), Vector2.one * 0.5f, true, true);
            }
        }

        /// A stone band run along a wall from a to b, in three steps, sticking out `reach`.
        public static void EuroLedge(Kit k, Material m, Vector3 a, Vector3 b, float high, float reach)
        {
            var dir = b - a; float len = dir.magnitude; dir /= len; var o = Vector3.Cross(Vector3.up, dir).normalized; var q = Quaternion.LookRotation(-o); var mid = (a + b) / 2;
            for (int i = 0; i < 3; i++) { float r = reach * (i + 1) / 3; k.Box(m, mid + o * (r / 2 - 0.05f) + Vector3.up * (high * (i + 0.5f) / 3), new Vector3(len + r * 2, high / 3, r + 0.1f), q, Vector2.one * 0.5f, true, true); }
        }

        /// A triangle front between a and b with its ledges, on a block `deep` thick with a roof.
        public static void EuroPediment(Kit k, Material m, Material roof, Vector3 a, Vector3 b, float rise, float deep)
        {
            var dir = b - a; float len = dir.magnitude; dir /= len; var o = Vector3.Cross(Vector3.up, dir).normalized; var top = (a + b) / 2 + Vector3.up * rise; var back = -o * deep;
            k.Tri(m, a, top, b, Vector2.zero, new Vector2(len / 4, rise / 2), new Vector2(len / 2, 0)); k.Tri(m, b + back, top + back, a + back, Vector2.zero, new Vector2(len / 4, rise / 2), new Vector2(len / 2, 0));
            var f = o * 0.7f; var e = dir * 0.7f; Lay(k, roof, a - e + f, a - e + back, top + back + Vector3.up * 0.3f, top + f + Vector3.up * 0.3f); Lay(k, roof, b + e + back, b + e + f, top + f + Vector3.up * 0.3f, top + back + Vector3.up * 0.3f);
            foreach (var p in new[] { a - e, b + e }) { var d = top + Vector3.up * 0.25f - p; k.Box(m, (p + top + Vector3.up * 0.25f) / 2 + o * 0.35f, new Vector3(0.8f, 0.45f, d.magnitude), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true); k.Box(m, (p + top) / 2 + o * 0.15f - Vector3.up * 0.25f, new Vector3(0.4f, 0.3f, d.magnitude * 0.97f), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true); }
            EuroLedge(k, m, a - e * 0.6f - Vector3.up * 0.35f, b + e * 0.6f - Vector3.up * 0.35f, 0.45f, 0.7f);
        }

        /// A stone railing from a to b: posts, turned balusters, a rail.
        public static void EuroBalusters(Kit k, Material m, Vector3 a, Vector3 b, float high = 1, bool plain = false)
        {
            var d = b - a; float len = d.magnitude; var q = Quaternion.LookRotation(d); int posts = Mathf.Max(1, Mathf.RoundToInt(len / 3.2f)); var mid = (a + b) / 2;
            k.Box(m, mid + Vector3.up * 0.09f, new Vector3(0.42f, 0.18f, len), q, Vector2.one * 0.5f); k.Box(m, mid + Vector3.up * (high - 0.07f), new Vector3(0.4f, 0.14f, len + 0.1f), q, Vector2.one * 0.5f, true, true);
            if (plain) k.Box(m, mid + Vector3.up * high / 2, new Vector3(0.12f, high - 0.2f, len), q, Vector2.one * 0.5f);
            for (int i = 0; i <= posts; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)posts); k.Box(m, p + Vector3.up * high / 2, new Vector3(0.44f, high + 0.06f, 0.44f), q, Vector2.one * 0.5f);
                if (i == posts || plain) continue; var e = Vector3.Lerp(a, b, (i + 1f) / posts); int balls = Mathf.Max(1, Mathf.RoundToInt((e - p).magnitude / 0.36f));
                for (int j = 1; j < balls; j++) { var c = Vector3.Lerp(p, e, j / (float)balls) + Vector3.up * 0.18f; float h = high - 0.32f; k.Cyl(m, c, 0.05f, h * 0.35f, 6, false, 0.5f, 0.1f); k.Cyl(m, c + Vector3.up * h * 0.35f, 0.1f, h * 0.65f, 6, false, 0.5f, 0.045f); }
            }
        }

        /// A long balustrade out of doors: turned balusters close up, plain panels from afar.
        public static void EuroRailing(Abroad.Land l, Material m, Vector3 a, Vector3 b, float high = 1)
        {
            int parts = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 19));
            for (int i = 0; i < parts; i++)
            {
                var h = (b - a) / parts / 2; var c = a + h * (i * 2 + 1);
                EuroSwap(l, c, h.magnitude, high, (k, p) => EuroBalusters(k, m, p - h, p + h, high, true), (k, p) => EuroBalusters(k, m, p - h, p + h, high));
            }
        }

        /// A robed figure, h tall with its base.
        public static void EuroStatue(Kit k, Material m, Vector3 at, float h, float yaw, int pose)
        {
            var q = Quaternion.Euler(0, yaw, 0); float s = h / 2.1f; Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z) * s; k.Block(m, at, new Vector3(0.62f, 0.22f, 0.62f) * s, yaw);
            k.Cyl(m, A(0, 0.22f, 0), 0.27f * s, 0.75f * s, 9, false, 0.5f, 0.2f * s); for (int i = 0; i < 5; i++) { float a = i * 1.26f + pose; k.Tube(m, A(Mathf.Cos(a) * 0.23f, 0.24f, Mathf.Sin(a) * 0.23f), A(Mathf.Cos(a + 0.4f) * 0.15f, 1.05f, Mathf.Sin(a + 0.4f) * 0.13f), 0.05f * s, 5, false); }
            k.Cyl(m, A(0, 0.96f, 0), 0.2f * s, 0.5f * s, 9, true, 0.5f, 0.24f * s); k.Dome(m, A(0, 1.45f, 0), 0.24f * s, 0.12f * s, 9, 2); k.Cyl(m, A(0, 1.52f, 0), 0.07f * s, 0.14f * s, 7); k.Dome(m, A(0, 1.76f, 0.02f), 0.115f * s, 0.15f * s, 9, 3); k.Cyl(m, A(0, 1.63f, 0.02f), 0.06f * s, 0.13f * s, 9, false, 0.5f, 0.115f * s);
            var hand = pose % 3 == 0 ? A(0.42f, 1.95f, 0.18f) : pose % 3 == 1 ? A(0.2f, 1.15f, 0.36f) : A(0.44f, 1.0f, 0.14f); var elbow = pose % 3 == 0 ? A(0.42f, 1.5f, 0.05f) : A(0.36f, 1.12f, 0); k.Tube(m, A(0.2f, 1.42f, 0), elbow, 0.075f * s, 6); k.Tube(m, elbow, hand, 0.06f * s, 6);
            k.Tube(m, A(-0.2f, 1.42f, 0), A(-0.34f, 1.12f, 0.02f), 0.075f * s, 6); k.Tube(m, A(-0.34f, 1.12f, 0.02f), A(-0.12f, 1.02f, 0.28f), 0.06f * s, 6);
        }

        /// A dome on its drum line with ribs, and a lantern on top.
        public static void EuroDome(Kit k, Material skin, Material rib, Vector3 at, float r, float h, int ribs, float lantern, int sides = 28, int rings = 8)
        {
            k.Dome(skin, at, r, h, sides, rings);
            for (int i = 0; i < ribs; i++) { float a = Mathf.PI * 2 * i / ribs; Vector3 D(float f) => at + new Vector3(Mathf.Cos(a) * Mathf.Cos(f) * (r + 0.05f), Mathf.Sin(f) * (h + 0.05f), Mathf.Sin(a) * Mathf.Cos(f) * (r + 0.05f)); for (int j = 0; j < rings; j++) k.Tube(rib, D(j * Mathf.PI / 2 / (rings + 0.6f)), D((j + 1) * Mathf.PI / 2 / (rings + 0.6f)), r * 0.016f, 4, false); }
            if (lantern <= 0) return; var t = at + Vector3.up * h * 0.985f; var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f);
            k.Cyl(rib, t, lantern * 1.25f, lantern * 0.3f, 14); k.Cyl(Shapes.Mat(Shapes.Hex("#2A3238"), 0.6f), t + Vector3.up * lantern * 0.3f, lantern * 0.68f, lantern * 1.5f, 12, false);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(rib, t + new Vector3(Mathf.Cos(a) * lantern * 0.85f, lantern * 0.3f, Mathf.Sin(a) * lantern * 0.85f), lantern * 0.12f, lantern * 1.5f, 6, false); }
            k.Cyl(rib, t + Vector3.up * lantern * 1.8f, lantern * 1.1f, lantern * 0.22f, 14); k.Dome(skin, t + Vector3.up * lantern * 2.02f, lantern, lantern * 0.95f, 12, 4); k.Dome(gold, t + Vector3.up * lantern * 2.95f, lantern * 0.2f, lantern * 0.3f, 8, 3);
            k.Box(gold, t + Vector3.up * lantern * 3.6f, new Vector3(0.1f, 1.0f, 0.1f) * lantern, 0, 0.5f, true, true); k.Box(gold, t + Vector3.up * lantern * 3.75f, new Vector3(0.6f, 0.1f, 0.1f) * lantern, 0, 0.5f, true, true);
        }

        /// kind 0: two bowls and a figure. 1: an obelisk on rocks with four river gods.
        public static void EuroFountain(Kit k, Material stone, Material marble, Material water, Vector3 at, float r, int kind)
        {
            var up = Vector3.up; k.Cyl(stone, at, r + 0.9f, 0.16f, 28); k.Cyl(stone, at + up * 0.16f, r + 0.45f, 0.16f, 28);
            k.Cyl(stone, at + up * 0.3f, r - 0.05f, 0.45f, 28, false, 0.5f, r + 0.08f); k.Cyl(stone, at + up * 0.75f, r + 0.14f, 0.12f, 28, false); k.Cyl(stone, at + up * 0.87f, r + 0.14f, 0.02f, 28, false, 0.5f, r - 0.32f); k.Ring(stone, at + up * 0.3f, r - 0.32f, 0.58f, 28, 0, 360, true); k.Disc(water, at + up * 0.68f, r - 0.3f, 28, 0.25f);
            var foam = Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f);
            // Water leaves the spout as a thin thread, breaks into drops on the way down and rings the basin where it lands.
            void Jet(Vector3 a, Vector3 b, float arc, float w)
            {
                Vector3 J(float t) => Vector3.Lerp(a, b, t) + up * arc * 4 * t * (1 - t); for (int i = 0; i < 6; i++) k.Tube(foam, J(i / 6f), J((i + 1) / 6f), w * (1.15f - i * 0.13f), 5, false);
                for (int i = 0; i < 9; i++) { float t = 0.3f + i * 0.078f, o = w * (1.2f + i * 0.35f), g = i * 2.4f; k.Dome(foam, J(t) + new Vector3(Mathf.Cos(g), Mathf.Sin(g * 1.7f), Mathf.Sin(g)) * o, w * (0.55f + i % 3 * 0.25f), w * (1.1f + i % 2 * 0.7f), 4, 2); }
                float y = at.y + 0.705f; var land = new Vector3(b.x, y, b.z); k.Flat(foam, land, w * 3, w * 4.6f, 14); k.Flat(foam, land, w * 7.5f, w * 8.5f, 16); for (int i = 0; i < 6; i++) { float g = i * 1.047f; k.Cyl(foam, land + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * w * 2.2f, w * 0.5f, w * (3 + i % 3), 4, false, 0.5f, 0.002f); }
            }
            // Spouts in the rim, and a bronze cup under each.
            { var bronze = Shapes.Mat(Shapes.Hex("#6E5A3A"), 0.6f); int n = Mathf.Clamp(Mathf.RoundToInt(r * 3), 8, 20); for (int i = 0; i < n; i++) { float a = (i + 0.5f) * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Box(marble, at + d * (r + 0.06f) + up * 0.53f, new Vector3(0.62f, 0.3f, 0.12f), 90 - a * Mathf.Rad2Deg, 0.5f, true, true); k.Dome(bronze, at + d * (r + 0.13f) + up * 0.47f, 0.08f, 0.12f, 8, 3); } }
            if (kind == 1)
            {
                var rock = Surf.Get("ashlar", "#B7AB95", 0.7f); for (int i = 0; i < 12; i++) { float a = i * 0.5236f; float d = r * (0.2f + i % 3 * 0.05f); k.Box(rock, at + new Vector3(Mathf.Cos(a) * d, 0.95f + i % 4 * 0.35f, Mathf.Sin(a) * d), new Vector3(r * 0.24f, 1.3f + i % 3 * 0.6f, r * 0.2f), Quaternion.Euler(i * 11 % 24 - 12, i * 47, i * 17 % 20 - 10), Vector2.one * 0.5f, true, true); }
                k.Block(rock, at + up * 0.6f, new Vector3(r * 0.4f, 2.2f, r * 0.4f)); k.Block(marble, at + up * 2.8f, new Vector3(2.3f, 0.3f, 2.3f)); k.Block(marble, at + up * 3.1f, new Vector3(1.8f, 1.7f, 1.8f)); k.Block(marble, at + up * 4.8f, new Vector3(2.1f, 0.25f, 2.1f));
                var gran = Surf.Get("concrete", "#B98E74", 2); k.Cyl(gran, at + up * 5.05f, 1.02f, 11.5f, 4, false, 0.5f, 0.72f); k.Cyl(gran, at + up * 16.55f, 0.72f, 1.1f, 4, false, 0.5f, 0.01f); k.Dome(Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f), at + up * 17.6f, 0.2f, 0.4f, 8, 3);
                for (int i = 0; i < 4; i++) { float a = i * 1.571f + 0.785f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); EuroStatue(k, marble, at + d * r * 0.34f + up * 1.2f, 2.6f, 90 - a * Mathf.Rad2Deg, i); Jet(at + d * r * 0.36f + up * 1.6f, at + d * r * 0.8f + up * 0.7f, 0.5f, 0.05f); }
            }
            else
            {
                k.Cyl(marble, at + up * 0.5f, 0.75f, 0.4f, 12); k.Cyl(marble, at + up * 0.9f, 0.34f, 1.0f, 12, false, 0.5f, 0.26f); k.Cyl(marble, at + up * 1.9f, 0.35f, 0.45f, 18, false, 0.5f, r * 0.36f); k.Cyl(marble, at + up * 2.35f, r * 0.36f, 0.08f, 18, false); k.Disc(water, at + up * 2.4f, r * 0.34f, 18, 0.25f);
                k.Cyl(marble, at + up * 2.35f, 0.24f, 0.8f, 10, false, 0.5f, 0.18f); k.Cyl(marble, at + up * 3.15f, 0.22f, 0.3f, 14, false, 0.5f, r * 0.18f); k.Cyl(marble, at + up * 3.45f, r * 0.18f, 0.06f, 14); EuroStatue(k, marble, at + up * 3.5f, 1.7f, 0, 0);
                for (int i = 0; i < 12; i++) { float a = i * 0.5236f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Jet(at + d * r * 0.36f + up * 2.36f, at + d * r * 0.5f + up * 0.7f, 0.12f, 0.022f); if (i % 3 == 0) Jet(at + d * r * 0.92f + up * 0.85f, at + d * r * 0.45f + up * 0.7f, 1.0f, 0.03f); }
            }
        }

        /// A café table with two chairs, laid, under its parasol. canopy null: no parasol.
        public static void EuroCafe(Abroad.Land l, Vector3 at, float yaw, string canopy, bool north)
        {
            var cloth = canopy == null ? null : Pt(canopy, 0.1f); var q = Quaternion.Euler(0, yaw, 0);
            void Shade(Kit k, Vector3 p, int sides) { if (cloth == null) return; k.Cyl(Pt("#D9CDB4", 0.3f), p, 0.028f, 2.5f, 6, false); k.Cyl(cloth, p + V(0, 2.05f, 0), 1.45f, 0.5f, sides, false, 0.5f, 0.04f); k.Cyl(cloth, p + V(0, 1.88f, 0), 1.46f, 0.18f, sides, false, 0.5f, 1.45f); }
            EuroSwap(l, at, 1.6f, 2.8f, (k, p) => { var m = Pt("#5A4636"); k.Cyl(m, p, 0.05f, 0.72f, 4, false); k.Cyl(Pt("#EFE9DC"), p + V(0, 0.72f, 0), 0.38f, 0.04f, 8); foreach (int e in new[] { -1, 1 }) { k.Block(m, p + q * V(e * 0.66f, 0, 0), V(0.4f, 0.45f, 0.4f), yaw); k.Block(m, p + q * V(e * 0.84f, 0.45f, 0), V(0.05f, 0.42f, 0.4f), yaw); } Shade(k, p, 8); },
                (k, p) =>
                {
                    var pen = new Pen(k, p.x, p.z, yaw, p.y); RoundTable(pen, north ? "#C9B08A" : "#EFE9DC", 0.38f); var iron = Pt("#2A2A2C", 0.45f);
                    foreach (int e in new[] { -1, 1 }) { var c = p + q * V(e * 0.66f, 0, 0); Chair(new Pen(k, c.x, c.z, yaw + e * -90, p.y), north ? "#D9C6A0" : "#8A5F3A", iron); }
                    Cup(pen, 0.14f, 0.76f, 0.1f); Cup(pen, -0.16f, 0.76f, -0.06f); k.Cyl(Pt("#F2EDE2"), pen.P(0.05f, 0.755f, -0.18f), 0.09f, 0.012f, 12); k.Cyl(Pt("#C98F4E"), pen.P(0.05f, 0.767f, -0.18f), 0.05f, 0.03f, 8); k.Block(Pt("#F6F2E8"), pen.P(-0.02f, 0.755f, 0.2f), V(0.08f, 0.09f, 0.05f), yaw);
                    Shade(k, p, 8); if (cloth != null) { for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Tube(Pt("#B99A6A", 0.3f), p + V(0, 2.5f, 0), p + V(Mathf.Cos(a) * 1.44f, 2.04f, Mathf.Sin(a) * 1.44f), 0.01f, 4, false); } k.Cyl(Pt("#6A665E"), p, 0.24f, 0.09f, 12); }
                });
        }

        // ---------- Boats ----------

        /// A hull from its waterline at `at`, bow toward +z. rise: how far bow and stern sweep up.
        public static void EuroHull(Kit k, Vector3 at, Quaternion q, Material hull, Material deck, float len, float wide, float high, float bow, float stern, float sharp = 0.02f)
        {
            const int n = 12; Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z);
            float W(float t) => wide / 2 * Mathf.Max(sharp, Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t * 0.94f + 0.03f, 0, 1)), 0.62f)); float Y(float t) => high + bow * Mathf.Pow(Mathf.Clamp01((t - 0.55f) / 0.45f), 2.4f) + stern * Mathf.Pow(Mathf.Clamp01((0.45f - t) / 0.45f), 2.4f);
            // The stem: the sides run on until they meet. The stern: a flat board.
            {
                float w = W(1), y = Y(1), z = len / 2, g = 0.55f, p = w * 0.95f; Vector3 foot = A(0, -0.25f, z * 0.94f + p * g), tip = A(0, y, z + p); k.Quad(hull, A(w * g, -0.25f, z * 0.94f), A(w, y, z), tip, foot, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(hull, foot, tip, A(-w, y, z), A(-w * g, -0.25f, z * 0.94f), Vector2.right, Vector2.one, Vector2.up, Vector2.zero);
                k.Tri(deck, A(-w * 0.94f, y - high * 0.22f, z), A(0, y - high * 0.22f, z + p * 0.94f), A(w * 0.94f, y - high * 0.22f, z), Vector2.zero, Vector2.up, Vector2.right); foreach (int e in new[] { -1, 1 }) k.Tube(deck, A(e * w, y, z), tip, wide * 0.02f + 0.012f, 4, false); w = W(0); y = Y(0); k.Quad(hull, A(-w * g, -0.25f, -z * 0.94f), A(-w, y, -z), A(w, y, -z), A(w * g, -0.25f, -z * 0.94f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(deck, A(-w, y, -z), A(w, y, -z), wide * 0.02f + 0.012f, 4, false);
            }
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n, z0 = (t0 - 0.5f) * len, z1 = (t1 - 0.5f) * len, w0 = W(t0), w1 = W(t1), y0 = Y(t0), y1 = Y(t1), f = 0.55f;
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3 a = A(e * w0 * f, -0.25f, z0 * 0.94f), b = A(e * w0, y0, z0), c = A(e * w1, y1, z1), d = A(e * w1 * f, -0.25f, z1 * 0.94f);
                    if (e < 0) k.Quad(hull, d, c, b, a, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); else k.Quad(hull, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    k.Tube(deck, b, c, wide * 0.02f + 0.012f, 4, false);
                }
                k.Quad(deck, A(-w0 * 0.94f, y0 - high * 0.22f, z0), A(-w1 * 0.94f, y1 - high * 0.22f, z1), A(w1 * 0.94f, y1 - high * 0.22f, z1), A(w0 * 0.94f, y0 - high * 0.22f, z0), new Vector2(-w0, z0) / 2, new Vector2(-w1, z1) / 2, new Vector2(w1, z1) / 2, new Vector2(w0, z0) / 2);
            }
        }

        public static void EuroGondola(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); var black = Shapes.Mat(Shapes.Hex("#141518"), 0.7f); var trim = Shapes.Mat(Shapes.Hex("#3A2A20"), 0.4f); var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.75f); var red = Shapes.Mat(Shapes.Hex("#A8232B"), 0.2f); var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.8f);
            Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); EuroHull(k, at, q, black, trim, 10.8f, 1.42f, 0.5f, 0.55f, 0.7f, 0.05f);
            // The comb on the bow, the curl at the stern.
            var c0 = A(0, 0.95f, 5.3f); k.Tube(steel, c0, A(0, 1.55f, 5.55f), 0.05f, 6, true, 0.09f); k.Tube(steel, A(0, 1.55f, 5.55f), A(0, 1.72f, 5.3f), 0.09f, 6, true, 0.03f); for (int i = 0; i < 6; i++) k.Box(steel, A(0, 0.95f + i * 0.09f, 5.52f), new Vector3(0.025f, 0.05f, 0.24f), q, Vector2.one * 0.5f, true, true); k.Tube(black, A(0, 1.1f, -5.3f), A(0, 1.5f, -5.2f), 0.05f, 6, true, 0.02f);
            k.Box(red, A(0, 0.62f, -0.75f), new Vector3(0.95f, 0.16f, 0.6f), q, Vector2.one * 0.5f, true, true); k.Box(red, A(0, 0.9f, -1.08f), new Vector3(0.98f, 0.6f, 0.12f), q, Vector2.one * 0.5f, true, true); k.Box(gold, A(0, 1.22f, -1.08f), new Vector3(1.0f, 0.05f, 0.14f), q, Vector2.one * 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { k.Box(red, A(e * 0.42f, 0.62f, 0.5f), new Vector3(0.24f, 0.14f, 0.8f), q, Vector2.one * 0.5f, true, true); k.Dome(gold, A(e * 0.6f, 0.62f, 0.1f), 0.07f, 0.16f, 8, 3); }
            k.Tube(trim, A(0.62f, 0.55f, -3.0f), A(0.66f, 0.95f, -3.0f), 0.05f, 6); k.Tube(trim, A(0.55f, 0.75f, -4.4f), A(0.75f, 0.72f, 0.2f), 0.022f, 5); k.Box(trim, A(0.76f, 0.71f, 0.6f), new Vector3(0.03f, 0.14f, 0.9f), q, Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#4A3A2C"), 0.2f), A(0, 0.72f, -3.6f), new Vector3(0.8f, 0.05f, 1.2f), q, Vector2.one * 0.5f, true, true);
        }

        /// An open fishing boat with its thwarts, nets and buoys.
        public static void EuroRowboat(Kit k, Vector3 at, float yaw, string hex, float len = 5.2f)
        {
            var q = Quaternion.Euler(0, yaw, 0); var hull = Shapes.Mat(Shapes.Hex(hex), 0.5f); var wood = Shapes.Mat(Shapes.Hex("#9A7650"), 0.25f); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); EuroHull(k, at, q, hull, wood, len, len * 0.36f, 0.62f, 0.28f, 0.1f, 0.12f);
            var white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.4f); foreach (int e in new[] { -1, 1 }) k.Tube(white, A(e * len * 0.176f, 0.5f, -len * 0.2f), A(e * len * 0.176f, 0.5f, len * 0.14f), 0.035f, 5);
            foreach (float z in new[] { -0.26f, 0.0f, 0.22f }) k.Box(wood, A(0, 0.6f, z * len), new Vector3(len * 0.32f, 0.05f, 0.26f), q, Vector2.one * 0.5f, true, true); k.Tube(wood, A(-0.3f, 0.68f, -len * 0.3f), A(-0.45f, 0.7f, len * 0.3f), 0.025f, 5); k.Tube(wood, A(-0.1f, 0.68f, -len * 0.32f), A(0.3f, 0.7f, len * 0.28f), 0.025f, 5);
            var net = Shapes.Mat(Shapes.Hex("#4F6E78"), 0.1f); k.Dome(net, A(0.1f, 0.5f, len * 0.33f), 0.38f, 0.3f, 7, 2); for (int i = 0; i < 4; i++) k.Dome(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E0702A" : "#F2F0EA"), 0.4f), A(-0.2f + i * 0.14f, 0.68f, len * (0.3f + i % 2 * 0.05f)), 0.08f, 0.1f, 7, 2);
        }

        /// A little sailing yacht under way (heading +z).
        public static void EuroYacht(Kit k, Vector3 at, float yaw, bool sails)
        {
            var q = Quaternion.Euler(0, yaw, 0); var white = Shapes.Mat(Shapes.Hex("#F4F3EE"), 0.55f); var teak = Shapes.Mat(Shapes.Hex("#A67E50"), 0.25f); var alu = Shapes.Mat(Shapes.Hex("#D5D8DA"), 0.7f); var glass = Shapes.Mat(Shapes.Hex("#24323C"), 0.85f); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); EuroHull(k, at, q, white, teak, 8.4f, 2.6f, 0.95f, 0.25f, 0.05f, 0.3f);
            k.Box(white, A(0, 1.05f, 0.7f), new Vector3(1.4f, 0.5f, 2.9f), q, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(glass, A(e * 0.705f, 1.1f, 0.7f), new Vector3(0.02f, 0.2f, 2.2f), q, Vector2.one * 0.5f); k.Tube(alu, A(0, 0.9f, 1.1f), A(0, 11.2f, 0.9f), 0.06f, 7, true, 0.04f); k.Tube(alu, A(0, 2.1f, 1.0f), A(0, 2.0f, -2.9f), 0.05f, 6); k.Tube(alu, A(0, 11.1f, 0.9f), A(0, 1.2f, 4.1f), 0.01f, 3, false); k.Tube(alu, A(0, 11.1f, 0.9f), A(0, 1.0f, -4.0f), 0.01f, 3, false);
            foreach (int e in new[] { -1, 1 }) { k.Tube(alu, A(e * 0.05f, 7.5f, 0.95f), A(e * 1.15f, 0.95f, 0.6f), 0.008f, 3, false); for (int i = 0; i < 4; i++) k.Tube(alu, A(e * (1.2f - i * 0.12f), 0.95f, -2.4f + i * 1.7f), A(e * (1.2f - i * 0.12f), 1.5f, -2.4f + i * 1.7f), 0.014f, 4, false); k.Tube(alu, A(e * 1.2f, 1.5f, -2.4f), A(e * 0.84f, 1.5f, 2.7f), 0.008f, 3, false); }
            var cloth = Shapes.Mat(Shapes.Hex("#F6F4EE"), 0.1f); if (!sails) { k.Tube(cloth, A(0, 2.2f, 0.8f), A(0, 2.12f, -2.7f), 0.12f, 7); return; }
            void Sail(Vector3 foot0, Vector3 foot1, Vector3 head) { const int n = 6; Vector3 S(float u, float v) { var p = Vector3.Lerp(Vector3.Lerp(foot0, foot1, u), head, v); return p + q * Vector3.right * (0.55f * Mathf.Sin(u * Mathf.PI) * (1 - v) * Mathf.Sin(Mathf.Clamp01(v + 0.25f) * Mathf.PI)); } for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) { Vector3 a = S(j / 3f, i / (float)n), b = S(j / 3f, (i + 1) / (float)n), c = S((j + 1) / 3f, (i + 1) / (float)n), d = S((j + 1) / 3f, i / (float)n); k.Quad(cloth, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(cloth, d, c, b, a, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); } }
            Sail(A(0, 2.3f, 0.85f), A(0, 2.2f, -2.8f), A(0, 10.8f, 0.85f)); Sail(A(0, 1.4f, 3.95f), A(0, 1.5f, 0.5f), A(0, 9.6f, 1.2f));
        }

        // ---------- Trains ----------

        /// A railway coach along x, its foot on the rails at `at`. nose: 1 a pointed cab at +x, -1 at -x.
        public static void EuroCoach(Kit k, Vector3 at, float len, string body, string stripe, int nose)
        {
            var paint = Shapes.Mat(Shapes.Hex(body), 0.6f); var band = Shapes.Mat(Shapes.Hex(stripe), 0.5f); var glass = Shapes.Mat(Shapes.Hex("#26323A"), 0.85f); var dark = Shapes.Mat(Shapes.Hex("#232528"), 0.25f); var steel = Shapes.Mat(Shapes.Hex("#8E959B"), 0.7f); float x0 = -len / 2 + 0.3f, x1 = len / 2 - 0.3f;
            // Body, tumblehome and roof, drawn as one bent sheet.
            var pr = new[] { (1.42f, 0.75f), (1.48f, 1.3f), (1.46f, 2.9f), (1.2f, 3.62f), (0.6f, 3.9f), (0f, 3.96f) };
            for (int i = 0; i + 1 < pr.Length; i++) { var (w0, y0) = pr[i]; var (w1, y1) = pr[i + 1]; var m = i < 2 ? paint : i == 2 ? paint : steel; foreach (int e in new[] { -1, 1 }) { Vector3 a = at + V(x0, y0, e * w0), b = at + V(x0, y1, e * w1), c = at + V(x1, y1, e * w1), d = at + V(x1, y0, e * w0); if (e < 0) k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(m, d, c, b, a, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); } }
            foreach (int e in new[] { -1, 1 })
            {
                if (nose == e) { Vector3 t0 = at + V(e * len / 2, 3.96f, 0), tip = at + V(e * (len / 2 + 3.2f), 1.1f, 0); foreach (int s in new[] { -1, 1 }) { Vector3 a = at + V(e * (len / 2 - 0.3f), 0.75f, s * 1.42f), b = at + V(e * (len / 2 - 0.3f), 2.9f, s * 1.46f), c = at + V(e * (len / 2 + 3.0f), 1.5f, s * 0.7f), d = at + V(e * (len / 2 + 3.0f), 0.6f, s * 0.8f); Lay2(k, paint, a, b, c, d, V(0, 0, s)); } Lay2(k, paint, at + V(e * (len / 2 - 0.3f), 2.9f, -1.46f), at + V(e * (len / 2 - 0.3f), 2.9f, 1.46f), at + V(e * (len / 2 + 3.0f), 1.5f, 0.7f), at + V(e * (len / 2 + 3.0f), 1.5f, -0.7f), V(e, 1, 0)); Lay2(k, glass, at + V(e * (len / 2 + 0.1f), 2.86f, -1.1f), at + V(e * (len / 2 + 0.1f), 2.86f, 1.1f), at + V(e * (len / 2 + 1.7f), 2.16f, 0.8f), at + V(e * (len / 2 + 1.7f), 2.16f, -0.8f), V(e, 1, 0)); Lay2(k, dark, at + V(e * (len / 2 + 3.0f), 0.6f, -0.8f), at + V(e * (len / 2 + 3.0f), 1.5f, -0.7f), at + V(e * (len / 2 + 3.0f), 1.5f, 0.7f), at + V(e * (len / 2 + 3.0f), 0.6f, 0.8f), V(e, 0, 0)); Lay2(k, steel, at + V(e * (len / 2 - 0.3f), 3.9f, -0.6f), at + V(e * (len / 2 - 0.3f), 3.9f, 0.6f), at + V(e * (len / 2 + 0.1f), 2.9f, 1.3f), at + V(e * (len / 2 + 0.1f), 2.9f, -1.3f), V(e, 1, 0)); }
                else { k.Box(dark, at + V(e * (len / 2 - 0.15f), 2.1f, 0), V(0.3f, 2.7f, 2.5f)); Lay2(k, dark, at + V(e * (len / 2 - 0.3f), 0.75f, -1.42f), at + V(e * (len / 2 - 0.3f), 3.6f, -1.2f), at + V(e * (len / 2 - 0.3f), 3.6f, 1.2f), at + V(e * (len / 2 - 0.3f), 0.75f, 1.42f), V(e, 0, 0)); }
                float z = e * 1.485f; k.Box(glass, at + V(0, 2.28f, z), V(len - 4.2f, 0.95f, 0.02f)); k.Box(band, at + V(0, 1.35f, z), V(len - 0.6f, 0.34f, 0.025f)); for (float x = x0 + 3; x < x1 - 2; x += 1.9f) k.Box(paint, at + V(x, 2.28f, z), V(0.22f, 0.97f, 0.045f));
                foreach (float x in new[] { x0 + 1.0f, x1 - 1.0f }) { k.Box(band, at + V(x, 1.95f, z), V(0.95f, 2.2f, 0.035f)); k.Box(glass, at + V(x, 2.4f, z), V(0.6f, 0.9f, 0.05f)); k.Box(steel, at + V(x, 0.62f, z), V(1.0f, 0.06f, 0.25f), 0, 0.5f, true, true); }
                foreach (float w in new[] { -1.3f, 1.3f }) k.Tube(steel, at + V(e * (len / 2 - 3.6f) + w, 0.46f, -0.82f), at + V(e * (len / 2 - 3.6f) + w, 0.46f, 0.82f), 0.46f, 12); k.Box(dark, at + V(e * (len / 2 - 3.6f), 0.55f, 0), V(3.6f, 0.4f, 1.9f), 0, 0.5f, true, true);
            }
            k.Box(dark, at + V(0, 0.55f, 0), V(len - 10, 0.5f, 2.2f), 0, 0.5f, true, true);
        }
        static void Lay2(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) { if (Vector3.Dot(Vector3.Cross(b - a, d - a), outward) < 0) { var t = b; b = d; d = t; } k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }

        /// Track along x or z: sleepers, ballast, two rails.
        public static void EuroTrack(Kit k, Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude; var q = Quaternion.LookRotation(d); var mid = (a + b) / 2; var right = q * Vector3.right; k.Box(Surf.Get("gravel", "#8A8078"), mid + Vector3.up * 0.04f, new Vector3(3.2f, 0.12f, len), q, Vector2.one * 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#A9AEB3"), 0.8f); foreach (int e in new[] { -1, 1 }) k.Box(steel, mid + right * e * 0.75f + Vector3.up * 0.24f, new Vector3(0.08f, 0.14f, len), q, Vector2.one * 0.5f); var wood = Shapes.Mat(Shapes.Hex("#6B5A4A"), 0.1f); for (float s = 0.4f; s < len; s += 0.9f) k.Box(wood, a + d * (s / len) + Vector3.up * 0.13f, new Vector3(2.5f, 0.1f, 0.26f), q, Vector2.one * 0.5f);
        }
    }
}
