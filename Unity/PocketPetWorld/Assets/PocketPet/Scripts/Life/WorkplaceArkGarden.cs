using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Ark's garden: a walled lawn under a vault of painted light, with a pond, fruit trees and a clock that's stopped at four.
    public partial class Workplace
    {
        // ---------- The sky ----------

        readonly List<Transform> skyClouds = new List<Transform>();
        static readonly string[] SkyBands = { "#F3E6CF", "#E9E6DA", "#DCE6E8", "#C7DDEA", "#B0D1EA", "#9AC5E8", "#86B9E4", "#76AEDF", "#6BA5DA" };
        const int SkySteps = 26;
        static Material SkyAt(float y) { float t = Mathf.Clamp((int)(Mathf.InverseLerp(LawnH, SkyTop, y) * SkySteps), 0, SkySteps - 1) / (SkySteps - 1f) * (SkyBands.Length - 1); int i = Mathf.Min((int)t, SkyBands.Length - 2); return Shapes.Glow(Color.Lerp(Shapes.Hex(SkyBands[i]), Shapes.Hex(SkyBands[i + 1]), t - i)); }
        static float SkyY(float z) { float u = (z - LawnZ0) / (LawnZ1 - LawnZ0) * 2 - 1; return LawnH + Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) * (SkyTop - LawnH); }

        IEnumerator SkyVault()
        {
            var k = new Kit(); var seam = Shapes.Glow(Shapes.Hex("#8FB6CF")); var stone = Surf.Get("ashlar", "#B9AB8A", 1); const int n = 44; float mid = (LawnZ0 + LawnZ1) / 2, half = (LawnZ1 - LawnZ0) / 2; float Z(int i) => mid - Mathf.Cos(i * Mathf.PI / n) * half;
            for (int i = 0; i < n; i++)
            {
                float a = Z(i), b = Z(i + 1), ya = SkyY(a), yb = SkyY(b); var m = SkyAt((ya + yb) / 2); k.Quad(m, P(LawnX0, ya, a), P(LawnX1, ya, a), P(LawnX1, yb, b), P(LawnX0, yb, b), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                // It's screens, if you look for the joins.
                if (i % 4 == 0 && i > 0) k.Box(seam, P(54, ya - 0.01f, a), V(56, 0.012f, 0.012f), 0, 0.5f, true, true);
            }
            for (int i = 0; i < 9; i++) { float x = LawnX0 + 2 + i * 6.5f; for (int j = 0; j < n; j++) { var p = P(x, SkyY(Z(j)) - 0.01f, Z(j)); var q = P(x, SkyY(Z(j + 1)) - 0.01f, Z(j + 1)); k.Tube(seam, p, q, 0.006f, 4, false); } } yield return null;
            // Both ends: the same sky, and mountains that aren't there.
            foreach (var (x, s) in new[] { (LawnX0, 1), (LawnX1, -1) })
            {
                for (int i = 0; i < n; i++)
                {
                    float a = Z(i), b = Z(i + 1), top = (SkyY(a) + SkyY(b)) / 2; for (float y = LawnH; y < top - 0.001f;) { float step = (SkyTop - LawnH) / SkySteps, y1 = Mathf.Min(LawnH + (Mathf.Floor((y - LawnH) / step + 0.001f) + 1) * step, top); float q0 = s > 0 ? a : b, q1 = s > 0 ? b : a; float t0 = y1 >= top ? SkyY(q0) : y1, t1 = y1 >= top ? SkyY(q1) : y1; k.Quad(SkyAt((y + y1) / 2), P(x, y, q0), P(x, t0, q0), P(x, t1, q1), P(x, y, q1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); y = y1; }
                }
                void Hill(string hex, float z, float w, float h, float o) { var m = Shapes.Glow(Shapes.Hex(hex)); float f = x + s * o; Vector3 l = P(f, LawnH - 0.02f, z - s * w / 2), t = P(f, LawnH + h, z), r = P(f, LawnH - 0.02f, z + s * w / 2); k.Tri(m, l, t, r, Vector2.zero, Vector2.up, Vector2.one); }
                for (int i = 0; i < 7; i++) Hill("#B7CBD6", 29 + i * 3.4f, 7.5f, 1.7f + i * 29 % 5 * 0.24f, 0.03f); for (int i = 0; i < 7; i++) { float z = 28.8f + i * 3.6f, h = 1.5f + i * 17 % 4 * 0.3f; Hill("#93AFBF", z, 6.4f, h, 0.05f); float w = 6.4f * 0.32f; var snow = Shapes.Glow(Shapes.Hex("#EEF3F5")); k.Tri(snow, P(x + s * 0.06f, LawnH + h * 0.68f, z - s * w / 2), P(x + s * 0.06f, LawnH + h, z), P(x + s * 0.06f, LawnH + h * 0.68f, z + s * w / 2), Vector2.zero, Vector2.up, Vector2.one); } for (int i = 0; i < 9; i++) Hill(i % 2 == 0 ? "#7F9B78" : "#8CA682", 28 + i * 2.9f, 6, 0.7f + i % 3 * 0.18f, 0.08f); yield return null;
            }
            // The sun has been over the west wall for thirty years.
            k.Tube(Shapes.Glow(Shapes.Hex("#FFF3CF")), P(LawnX0 + 0.02f, 9.6f, 44), P(LawnX0 + 0.045f, 9.6f, 44), 0.75f, 36); k.Tube(Shapes.Glow(Shapes.Hex("#FFFBEE")), P(LawnX0 + 0.04f, 9.6f, 44), P(LawnX0 + 0.06f, 9.6f, 44), 0.56f, 36);
            // One panel died, and nobody could agree who should pay for it.
            for (int i = 13; i < 17; i++) { float a = Z(i), b = Z(i + 1); k.Quad(Shapes.Mat(Shapes.Hex("#171B20"), 0.7f), P(67.05f, SkyY(a) - 0.03f, a), P(73.45f, SkyY(a) - 0.03f, a), P(73.45f, SkyY(b) - 0.03f, b), P(67.05f, SkyY(b) - 0.03f, b), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            // A stone lip where the wall ends and the sky begins, hiding its lamps.
            foreach (var (z, s) in new[] { (LawnZ0, 1), (LawnZ1, -1) }) { k.Box(stone, P(54, LawnH + 0.02f, z + s * 0.2f), V(56, 0.2f, 0.4f), 0, 0.5f, true, true); k.Box(stone, P(54, LawnH - 0.16f, z + s * 0.12f), V(56, 0.16f, 0.24f), 0, 0.5f, true, true); } foreach (var (x, s) in new[] { (LawnX0, 1), (LawnX1, -1) }) { k.Box(stone, P(x + s * 0.2f, LawnH + 0.02f, mid), V(0.4f, 0.2f, half * 2), 0, 0.5f, true, true); k.Box(stone, P(x + s * 0.12f, LawnH - 0.16f, mid), V(0.24f, 0.16f, half * 2), 0, 0.5f, true, true); }
            var bs = k.BuildSteps(root, "Sky", false, true); while (bs.MoveNext()) yield return null;
            // Clouds, all the same five, going round.
            var rng = new System.Random(4); var white = Shapes.Glow(Shapes.Hex("#F8FAFB")); var under = Shapes.Glow(Shapes.Hex("#E3EBF0"));
            for (int c = 0; c < 6; c++) { k = new Kit(); float w = 1.4f + (float)rng.NextDouble() * 1.4f; for (int i = 0; i < 7; i++) { float u = (i - 3) / 3f; Ball(k, i % 3 == 1 ? under : white, V(u * w, (float)rng.NextDouble() * 0.12f, ((float)rng.NextDouble() - 0.5f) * 0.7f), 1.0f * (1.1f - Mathf.Abs(u) * 0.62f), 14); } var g = k.Build(root, "Cloud", false); g.transform.localScale = V(1, 0.34f, 1); g.transform.position = P(30 + c * 9, SkyTop - 1.2f - c % 3 * 0.7f, 33 + c * 5 % 13); skyClouds.Add(g.transform); }
            foreach (var x in new[] { 32f, 43f, 54f, 65f, 76f }) foreach (var z in new[] { 33.5f, 46f }) UnderLamp(x, 7.6f, z, "#FFF1D2", 17, 15);
        }

        /// The clouds drift, the fountain falls.
        public void GardenTick(float dt)
        {
            foreach (var c in skyClouds) { var p = c.position; p.x += dt * 0.22f; if (p.x > O.x + LawnX1 - 3) p.x -= LawnX1 - LawnX0 - 6; c.position = p; } if (fountainWater != null) { float t = Time.time * 1.7f; fountainWater.localScale = V(1 + Mathf.Sin(t * 3.1f) * 0.02f, 1 + Mathf.Sin(t * 4.3f) * 0.025f, 1 + Mathf.Cos(t * 2.7f) * 0.02f); fountainWater.localRotation = Quaternion.Euler(0, t * 40, 0); }
        }
        Transform fountainWater;

        // ---------- Leaves ----------

        /// A cloud of leaves on a ball: every one a small diamond facing more or less outward.
        static void Leaves(Kit k, Material[] m, Vector3 c, Vector3 r, int count, float size, System.Random rng)
        {
            float F() => (float)rng.NextDouble();
            for (int i = 0; i < count; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / count, a = i * 2.39996f + F() * 0.5f, q = Mathf.Sqrt(1 - y * y); var n = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); var at = c + Vector3.Scale(n, r) * (0.86f + F() * 0.3f);
                var d = -(n + new Vector3(F() - 0.5f, F() - 0.3f, F() - 0.5f) * 1.1f).normalized; var right = Vector3.Cross(Vector3.up, d); if (right.sqrMagnitude < 0.01f) right = Vector3.right; right.Normalize(); var up = Vector3.Cross(d, right); float t = F() * 6.28f, s = size * (0.7f + F() * 0.6f); var u = right * Mathf.Cos(t) + up * Mathf.Sin(t); var v = -right * Mathf.Sin(t) + up * Mathf.Cos(t);
                k.Quad(m[i % m.Length], at - v * s, at - u * s * 0.55f, at + v * s, at + u * s * 0.55f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
        }
        static Material Leafy(string hex) => Shapes.Mat(Shapes.Hex(hex), 0.22f);

        /// A tree: a trunk that forks, six clumps of leaves, and fruit if it has any.
        void ArkTree(Kit k, float x, float z, float h, int seed, string fruit)
        {
            var rng = new System.Random(seed); float F() => (float)rng.NextDouble(); var bark = Look.Wood("#6B523C", 1); var sets = new[] { new[] { "#5F9146", "#74A653", "#88B860" }, new[] { "#4F8450", "#64995A", "#7AAB68" }, new[] { "#8FA648", "#A6BB57", "#7C9B42" } }[seed % 3]; var m = new[] { Leafy(sets[0]), Leafy(sets[1]), Leafy(sets[2]) }; var core = Leafy(new[] { "#4A7535", "#3E693E", "#6B823A" }[seed % 3]);
            var foot = P(x, 0, z); var fork = foot + V((F() - 0.5f) * 0.3f, h * 0.42f, (F() - 0.5f) * 0.3f); k.Tube(bark, foot, fork, 0.17f, 10, false, 0.12f); for (int i = 0; i < 5; i++) { float a = i * 1.2566f; k.Tube(bark, foot + V(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.3f), foot + V(0, 0.35f, 0), 0.05f, 6, false, 0.09f); }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.2566f + F(), o = i == 5 ? 0 : h * 0.2f; var c = foot + V(Mathf.Cos(a) * o, h * (i == 5 ? 0.86f : 0.62f + F() * 0.14f), Mathf.Sin(a) * o); float r = h * (0.17f + F() * 0.05f); k.Tube(bark, fork, c, 0.07f, 6, false, 0.03f); Rock(k, core, c, r * 0.8f, seed * 7 + i); Leaves(k, m, c, V(r, r * 0.82f, r) * 1.05f, 170, 0.14f, rng);
                if (fruit != null) for (int j = 0; j < 5; j++) { float b = F() * 6.28f; Ball(k, Shapes.Mat(Shapes.Hex(fruit), 0.55f), c + V(Mathf.Cos(b) * r, -r * (0.2f + F() * 0.5f), Mathf.Sin(b) * r), 0.055f, 8); }
            }
            Grid.Block(HouseGrid.ToCell(foot));
        }

        /// A clipped hedge along x or z.
        void ArkHedge(Kit k, float x0, float z0, float x1, float z1, float h, int seed)
        {
            var rng = new System.Random(seed); float F() => (float)rng.NextDouble(); var core = Leafy("#47713C"); var m = new[] { Leafy("#4F7F42"), Leafy("#5F9150"), Leafy("#73A35C") }; float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0; k.Box(core, P(cx, h / 2, cz), V(w, h, d), 0, 0.5f);
            int n = (int)((w * d + (w + d) * 2 * h) * 62); for (int i = 0; i < n; i++)
            {
                float pick = F() * (w * d + 2 * (w + d) * h); Vector3 at, nrm; if (pick < w * d) { at = P(x0 + F() * w, h, z0 + F() * d); nrm = Vector3.up; } else { bool alongX = F() < w / (w + d); float s = F() < 0.5f ? -1 : 1; at = alongX ? P(x0 + F() * w, F() * h, cz + s * d / 2) : P(cx + s * w / 2, F() * h, z0 + F() * d); nrm = alongX ? V(0, 0, s) : V(s, 0, 0); }
                var dd = -(nrm + V(F() - 0.5f, F() - 0.5f, F() - 0.5f)).normalized; var right = Vector3.Cross(Vector3.up, dd); if (right.sqrMagnitude < 0.01f) right = Vector3.right; right.Normalize(); var up = Vector3.Cross(dd, right); float t = F() * 6.28f, z = 0.07f + F() * 0.04f; var u = right * Mathf.Cos(t) + up * Mathf.Sin(t); var v = -right * Mathf.Sin(t) + up * Mathf.Cos(t); at += nrm * 0.03f; k.Quad(m[i % 3], at - v * z, at - u * z * 0.6f, at + v * z, at + u * z * 0.6f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            for (float x = x0 + 0.05f; x < x1; x += 0.45f) for (float z = z0 + 0.05f; z < z1; z += 0.45f) { var c = HouseGrid.ToCell(P(x, 0, z)); if (hedged.Add(c)) Grid.Block(c); }
        }
        readonly HashSet<Vector2Int> hedged = new HashSet<Vector2Int>();

        /// Ivy climbing a wall that faces way.
        void Ivy(Kit k, Vector3 at, Vector3 way, float w, float h, int seed)
        {
            var rng = new System.Random(seed); float F() => (float)rng.NextDouble(); var m = new[] { Leafy("#4C7E46"), Leafy("#5F9450"), Leafy("#3E6B3F"), Leafy("#7DA556") }; var side = Vector3.Cross(Vector3.up, way); int n = (int)(w * h * 62);
            for (int i = 0; i < n; i++) { float u = (F() + F() - 1) * w / 2, top = h * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(u * 2.3f + seed))), y = F() * top; if (F() < y / h * 0.55f) continue; float a = (F() - 0.5f) * 1.5f, s = 0.08f + F() * 0.06f; var p = at + side * u + Vector3.up * y + way * (0.04f + F() * 0.09f); var r = -side * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a) + way * (F() - 0.5f) * 0.8f; var v = side * Mathf.Sin(a) + Vector3.up * Mathf.Cos(a) + way * (F() - 0.3f) * 0.5f; k.Quad(m[i % 4], p - v * s, p - r * s * 0.7f, p + v * s, p + r * s * 0.7f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
        }

        /// A bed of flowers with a stone edge.
        void FlowerBed(Kit k, float x, float z, float w, float d, int seed)
        {
            var rng = new System.Random(seed); float F() => (float)rng.NextDouble(); var edge = Surf.Get("ashlar", "#C4B796", 1); k.Box(Surf.Get("dirt", "#5A4330", 1), P(x, 0.1f, z), V(w, 0.2f, d), 0, 0.5f); foreach (var s in new[] { -1, 1 }) { k.Box(edge, P(x, 0.12f, z + s * d / 2), V(w + 0.16f, 0.26f, 0.16f), 0, 0.5f, true, true); k.Box(edge, P(x + s * w / 2, 0.12f, z), V(0.16f, 0.26f, d), 0, 0.5f, true, true); }
            string[] colors = { "#D9486A", "#F2C14E", "#F4F0E6", "#8E6BC4", "#E8743B", "#5C86D6" }; var green = Leafy("#4F7F42"); var m = new[] { Leafy("#4F7F42"), Leafy("#6A8F48") }; int n = (int)(w * d * 26);
            for (int i = 0; i < n; i++)
            {
                var c = P(x + (F() - 0.5f) * (w - 0.3f), 0.2f, z + (F() - 0.5f) * (d - 0.3f)); float h = 0.14f + F() * 0.24f; var top = c + V((F() - 0.5f) * 0.08f, h, (F() - 0.5f) * 0.08f); k.Tube(green, c, top, 0.008f, 4, false); int hue = (int)((c.x - O.x) * 1.3f) + i % 2; var petal = Shapes.Mat(Shapes.Hex(colors[(hue + seed) % 6]), 0.25f); k.Dome(petal, top, 0.05f + F() * 0.025f, 0.035f, 7, 2); k.Dome(petal, top, 0.05f, -0.02f, 7, 1); k.Dome(Shapes.Mat(Shapes.Hex("#E9C24A"), 0.2f), top + Vector3.up * 0.025f, 0.02f, 0.018f, 6, 1); if (i % 2 == 0) Leaves(k, m, c + V(0, 0.08f, 0), V(0.09f, 0.08f, 0.09f), 6, 0.07f, rng);
            }
            for (float a = x - w / 2 + 0.1f; a < x + w / 2; a += 0.45f) for (float b = z - d / 2 + 0.1f; b < z + d / 2; b += 0.45f) { var c = HouseGrid.ToCell(P(a, 0, b)); if (hedged.Add(c)) Grid.Block(c); }
        }

        // ---------- The garden ----------

        public static readonly Vector2 ArkPond = new Vector2(70.5f, 31.5f);
        const float PondRx = 5.4f, PondRz = 3.3f;

        IEnumerator Garden()
        {
            var k = new Kit(); var walls = CutWalls(k, 0, 1, 0, 0); while (walls.MoveNext()) yield return null; RoundWall(k, arkLawn.Wall, LawnZ0, 50, 58, LawnH, 1);
            var paving = Surf.Get("paving", "#CFC3A6", 1); var edge = Surf.Get("ashlar", "#B9AB8A", 1); var stone = Surf.Get("marble", "#D8CDB6", 1); var bronze = Shapes.Mat(Shapes.Hex("#8E6B3E"), 0.75f); var water = Shapes.Mat(Shapes.Hex("#3E7F8C"), 0.96f); var foam = Shapes.Glow(Shapes.Hex("#DDF1F3"));
            // Paths, a hair proud of the grass. They meet but never lie on each other.
            void Path(float x0, float z0, float x1, float z1) { Look.Ground(root, Rect.MinMaxRect(O.x + x0, O.z + z0, O.x + x1, O.z + z1), 0.014f, paving, "Path"); if (x1 - x0 > z1 - z0) foreach (var z in new[] { z0, z1 }) k.Box(edge, P((x0 + x1) / 2, 0.012f, z), V(x1 - x0, 0.05f, 0.12f), 0, 0.5f); else foreach (var x in new[] { x0, x1 }) k.Box(edge, P(x, 0.012f, (z0 + z1) / 2), V(0.12f, 0.05f, z1 - z0), 0, 0.5f); }
            Path(52, 25, 56, 35.5f); Path(26, 38.5f, 49, 41.5f); Path(59, 38, 82, 41); Path(52, 44.5f, 56, 49.6f); Path(35, 49.6f, 71, 52.4f); Path(66, 52.4f, 69, 54); Path(37, 52.4f, 40, 54); yield return null;
            k.Cyl(edge, P(54, 0, 40), 5.7f, 0.024f, 56); k.Cyl(paving, P(54, 0, 40), 5.5f, 0.032f, 56); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Box(edge, P(54 + Mathf.Sin(a) * 4.2f, 0.034f, 40 + Mathf.Cos(a) * 4.2f), V(0.07f, 0.012f, 2.5f), a * Mathf.Rad2Deg, 0.5f); } k.Ring(edge, P(54, 0.03f, 40), 2.9f, 0.012f, 40);
            // The fountain: a round basin, two bowls, and the founder of the feast on top.
            k.Cyl(stone, P(54, 0, 40), 2.3f, 0.12f, 40); for (int i = 0; i < 32; i++) { float a = (i + 0.5f) * Mathf.PI / 16; k.Box(stone, P(54 + Mathf.Sin(a) * 2.05f, 0.34f, 40 + Mathf.Cos(a) * 2.05f), V(0.42f, 0.5f, 0.24f), a * Mathf.Rad2Deg, 0.5f, true, true); k.Box(edge, P(54 + Mathf.Sin(a) * 2.05f, 0.62f, 40 + Mathf.Cos(a) * 2.05f), V(0.44f, 0.08f, 0.36f), a * Mathf.Rad2Deg, 0.5f, true, true); } k.Cyl(water, P(54, 0.1f, 40), 1.94f, 0.36f, 36);
            k.Cyl(stone, P(54, 0.1f, 40), 0.34f, 0.95f, 20, true, 0.5f, 0.2f); k.Cyl(stone, P(54, 1.05f, 40), 0.24f, 0.22f, 28, false, 0.5f, 1.05f); k.Cyl(water, P(54, 1.24f, 40), 0.98f, 0.02f, 28); k.Cyl(stone, P(54, 1.2f, 40), 0.17f, 0.7f, 16, true, 0.5f, 0.12f); k.Cyl(stone, P(54, 1.9f, 40), 0.14f, 0.15f, 24, false, 0.5f, 0.56f); k.Cyl(water, P(54, 2.02f, 40), 0.52f, 0.02f, 24); k.Cyl(bronze, P(54, 2.0f, 40), 0.1f, 0.35f, 12); Lizard(k, bronze, P(54, 2.78f, 40), Quaternion.Euler(0, 180, 0), 0.95f); Lizard(k, bronze, P(54, 2.78f, 40), Quaternion.identity, 0.95f);
            for (int x = 51; x < 57; x++) for (int z = 37; z < 43; z++) if (new Vector2(x + 0.5f - 54, z + 0.5f - 40).magnitude < 2.6f) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); yield return null;
            // The pond, with a bank of round stones, lilies and reeds.
            const int n = 44; Vector3 Bank(float a, float g, float y) => P(ArkPond.x + Mathf.Cos(a) * (PondRx + g) * (1 + 0.05f * Mathf.Sin(a * 3)), y, ArkPond.y + Mathf.Sin(a) * (PondRz + g) * (1 + 0.06f * Mathf.Cos(a * 2 + 1))); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; k.Tri(water, P(ArkPond.x, 0.03f, ArkPond.y), Bank(b, 0, 0.03f), Bank(a, 0, 0.03f), Vector2.zero, Vector2.up, Vector2.one); }
            var rng = new System.Random(12); var rock = Surf.Get("ashlar", "#9A9484", 1); for (int i = 0; i < 74; i++) { float a = i * Mathf.PI * 2 / 74; Rock(k, rock, Bank(a, 0.12f + (float)rng.NextDouble() * 0.16f, 0.0f), 0.16f + (float)rng.NextDouble() * 0.17f, i * 5); }
            var pad = Leafy("#4C7D45"); for (int i = 0; i < 17; i++) { float a = i * 2.4f, q = 0.35f + i % 5 * 0.12f; var c = P(ArkPond.x + Mathf.Cos(a) * PondRx * q, 0.036f + i % 3 * 0.004f, ArkPond.y + Mathf.Sin(a) * PondRz * q); k.Cyl(pad, c, 0.2f + i % 4 * 0.05f, 0.012f, 12); if (i % 4 == 0) { var pink = Shapes.Mat(Shapes.Hex("#F2B8CC"), 0.3f); for (int j = 0; j < 7; j++) k.Box(pink, c + V(Mathf.Cos(j * 0.9f) * 0.07f, 0.06f, Mathf.Sin(j * 0.9f) * 0.07f), V(0.05f, 0.1f, 0.015f), Quaternion.Euler(28, 90 - j * 51.4f, 0), Vector2.one, true, true); k.Dome(Shapes.Mat(Shapes.Hex("#EBC64F"), 0.3f), c + V(0, 0.03f, 0), 0.04f, 0.06f, 8, 3); } }
            for (int i = 0; i < 60; i++) { float a = (i < 34 ? 0.2f : 2.7f) + (float)rng.NextDouble() * 0.85f; var c = Bank(a, -0.15f + (float)rng.NextDouble() * 0.3f, 0); float h = 0.8f + (float)rng.NextDouble() * 0.8f; var t = c + V(((float)rng.NextDouble() - 0.5f) * 0.3f, h, ((float)rng.NextDouble() - 0.5f) * 0.3f); k.Tube(pad, c, t, 0.012f, 4, false, 0.006f); if (i % 4 == 0) k.Tube(Shapes.Mat(Shapes.Hex("#5B3B22"), 0.1f), t, t + V(0, 0.16f, 0), 0.025f, 7); }
            for (int x = 64; x < 77; x++) for (int z = 27; z < 36; z++) { float dx = (x + 0.5f - ArkPond.x) / (PondRx + 0.2f), dz = (z + 0.5f - ArkPond.y) / (PondRz + 0.2f); if (dx * dx + dz * dz < 1) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); }
            var bs = Built(k, "Garden"); while (bs.MoveNext()) yield return null;
            // Green things: hedges along the paths, an orchard, ivy on every wall, flowers wherever there was room.
            k = new Kit(); foreach (var (x0, z0, x1, z1) in new[] { (50.6f, 27f, 51.4f, 34f), (56.6f, 27f, 57.4f, 34f), (28f, 37f, 34f, 37.8f), (37f, 37f, 47f, 37.8f), (28f, 42.2f, 38f, 43f), (41f, 42.2f, 47f, 43f), (62f, 36.4f, 72f, 37.2f), (62f, 41.8f, 70f, 42.6f), (73f, 41.8f, 80f, 42.6f) }) { ArkHedge(k, x0, z0, x1, z1, 0.95f, (int)(x0 * 3 + z0)); yield return null; } bs = Built(k, "Hedges"); while (bs.MoveNext()) yield return null;
            string red = "#C8392F", orange = "#E88A2A", yellow = "#EBCB3C"; int q2 = 0; foreach (var (x, z, h, fruit) in new[] { (30f, 28.4f, 4.4f, red), (35.5f, 30.6f, 4.8f, orange), (30.5f, 33.6f, 4.3f, orange), (41f, 28.2f, 4.5f, yellow), (46.4f, 30.5f, 4.6f, red), (30f, 46.4f, 4.7f, yellow), (47.5f, 47f, 4.4f, null), (60.5f, 28f, 4.9f, null), (79.4f, 28.4f, 4.6f, null), (79.4f, 35.5f, 4.2f, red), (62.5f, 46.5f, 4.8f, orange), (76.5f, 47.6f, 4.9f, null) }) { k = new Kit(); ArkTree(k, x, z, h, ++q2 * 5 + q2 / 3, fruit); yield return null; bs = Built(k, "Tree"); while (bs.MoveNext()) yield return null; }
            k = new Kit(); int seed = 3; foreach (var (x, w, h) in new[] { (29f, 3.6f, 3.6f), (35f, 4.4f, 4.4f), (43.5f, 5f, 3.9f), (61f, 4f, 4.5f), (70f, 5.4f, 3.6f), (78.6f, 4.2f, 4.4f) }) { Ivy(k, P(x, 0, LawnZ0), Vector3.forward, w, h, seed++); yield return null; } foreach (var (x, w, h) in new[] { (30f, 5f, 4.2f), (46f, 5.2f, 4f), (59f, 5f, 4.4f), (77f, 6f, 4.1f) }) { Ivy(k, P(x, 0, LawnZ1), Vector3.back, w, h, seed++); yield return null; } foreach (var (z, h) in new[] { (31f, 4.2f), (47.5f, 4.4f) }) { Ivy(k, P(LawnX0, 0, z), Vector3.right, 5.6f, h, seed++); Ivy(k, P(LawnX1, 0, z), Vector3.left, 5.2f, h, seed++); yield return null; }
            foreach (var (x, z, w, d) in new[] { (49.2f, 45.6f, 3f, 1.2f), (59f, 45.6f, 3f, 1.2f), (49.4f, 35f, 1.6f, 1.6f), (58.6f, 35f, 1.6f, 1.6f), (43f, 53.2f, 4f, 0.8f), (73.5f, 53.2f, 3.6f, 0.8f), (32.5f, 53.2f, 3.6f, 0.8f) }) { FlowerBed(k, x, z, w, d, seed++); yield return null; } bs = Built(k, "Ivy and flowers"); while (bs.MoveNext()) yield return null;
            // The clock. It's four.
            k = new Kit(); k.Cyl(bronze, P(47.6f, 0, 36), 0.16f, 0.4f, 14); k.Tube(bronze, P(47.6f, 0.3f, 36), P(47.6f, 2.9f, 36), 0.055f, 10); foreach (var s in new[] { -1, 1 }) { k.Tube(bronze, P(47.6f, 3.25f, 36), P(47.6f, 3.25f, 36 + s * 0.12f), 0.42f, 28); k.Tube(Shapes.Glow(Shapes.Hex("#FFF6E0")), P(47.6f, 3.25f, 36 + s * 0.11f), P(47.6f, 3.25f, 36 + s * 0.13f), 0.36f, 28); var ink = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.3f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(ink, P(47.6f + Mathf.Sin(a) * 0.3f, 3.25f + Mathf.Cos(a) * 0.3f, 36 + s * 0.133f), V(0.018f, i % 3 == 0 ? 0.08f : 0.05f, 0.01f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), Vector2.one, true, true); } float four = 120 * Mathf.Deg2Rad * -s; k.Box(ink, P(47.6f, 3.36f, 36 + s * 0.137f), V(0.02f, 0.25f, 0.01f), 0, 0.5f, true, true); k.Box(ink, P(47.6f + Mathf.Sin(four) * 0.09f, 3.25f + Mathf.Cos(four) * 0.09f, 36 + s * 0.137f), V(0.028f, 0.2f, 0.01f), Quaternion.Euler(0, 0, -four * Mathf.Rad2Deg), Vector2.one, true, true); } k.Build(root, "Clock", true); Grid.Block(HouseGrid.ToCell(P(47.6f, 0, 36))); Station(BoxAt("Clock", V(47.6f, 1.6f, 36), V(0.9f, 3.2f, 0.9f)), "clock4", "The clock", V(46.5f, 0, 34.5f), 38);
            // Water, falling the way it has since 1994.
            k = new Kit(); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; for (int j = 0; j < 5; j++) { float u = j / 5f, v = (j + 1) / 5f; Vector3 D(float t, float r0, float r1, float y0, float y1) { float r = Mathf.Lerp(r0, r1, Mathf.Sqrt(t)); return V(Mathf.Sin(a) * r, Mathf.Lerp(y0, y1, t * t), Mathf.Cos(a) * r); } k.Tube(foam, D(u, 1.03f, 1.36f, 1.27f, 0.47f), D(v, 1.03f, 1.36f, 1.27f, 0.47f), 0.012f, 4, false); if (i % 2 == 0) k.Tube(foam, D(u, 0.55f, 0.76f, 2.04f, 1.26f), D(v, 0.55f, 0.76f, 2.04f, 1.26f), 0.01f, 4, false); } } fountainWater = k.Build(root, "Falling water", false).transform; fountainWater.position = P(54, 0, 40);
            Station(BoxAt("Fountain", V(54, 1, 40), V(4.2f, 2.4f, 4.2f)), "fountain", "The fountain", V(54.5f, 0, 36.5f), 0); Station(BoxAt("Pond", V(ArkPond.x, 0.4f, ArkPond.y), V(8, 0.8f, 5)), "arkpond", "The pond", V(64.5f, 0, 30.5f), 80);
        }

        IEnumerator GardenLife()
        {
            for (int i = 0; i < 3; i++) { Capybara.Make(root, P(67.2f + i * 2.6f, 0, 35.9f - i * 0.1f), i == 2 ? 0.6f : 1, new Vector2(O.x + ArkPond.x, O.z + ArkPond.y), new Vector2(PondRx * 1.5f, PondRz * 1.4f)); yield return null; }
            foreach (var (x, z, yaw) in new[] { (58.5f, 43.3f, 225f), (49.4f, 43.3f, 135f), (64.6f, 35.2f, 45f), (33f, 48.6f, 0f) }) { Put(new[] { "bench" }, V(x, 0, z), yaw, V(1.7f, 0.85f, 0.55f)); yield return null; }
            // Tea on the lawn, every day, at four, which is always.
            foreach (var (x, z) in new[] { (36.5f, 46f), (41.8f, 47f), (69.5f, 46.4f) }) { Put(new[] { "parasol" }, V(x, 0, z), 0, V(2.6f, 2.6f, 2.6f), false); yield return null; Put(new[] { "tableRound" }, V(x, 0, z), 0, V(1.0f, 0.74f, 1.0f)); yield return null; foreach (var (dx, yaw) in new[] { (-1.0f, 90f), (1.0f, 270f) }) { Put(new[] { "chairRounded" }, V(x + dx, 0, z), yaw, V(0.6f, 0.9f, 0.6f)); yield return null; } var k = new Kit(); var china = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.7f); var rim = Shapes.Mat(Shapes.Hex("#5A73B8"), 0.6f); k.Cyl(china, P(x, 0.745f, z + 0.1f), 0.07f, 0.13f, 14, true, 0.5f, 0.05f); k.Tube(china, P(x + 0.06f, 0.8f, z + 0.1f), P(x + 0.15f, 0.87f, z + 0.1f), 0.014f, 6); k.Ring(rim, P(x, 0.8f, z + 0.1f), 0.066f, 0.012f, 14); foreach (var s in new[] { -0.26f, 0.26f }) { k.Cyl(china, P(x + s, 0.745f, z - 0.1f), 0.07f, 0.01f, 14); k.Cyl(china, P(x + s, 0.755f, z - 0.1f), 0.025f, 0.05f, 12, true, 0.5f, 0.04f); } for (int i = 0; i < 5; i++) k.Cyl(Shapes.Mat(Shapes.Hex("#D9A35E"), 0.3f), P(x + Mathf.Cos(i * 1.26f) * 0.09f, 0.75f, z - 0.25f + Mathf.Sin(i * 1.26f) * 0.06f), 0.03f, 0.03f, 8); k.Build(root, "Tea", false); yield return null; }
            Person("resident1", "The Crown", "OldClassy_Female", 1, 5, 108, 2, V(35.5f, 0, 46), 90, true, 0.46f); yield return null; Person("resident2", "Oil", "Suit_Male", 0, 1, 107, 0, V(37.5f, 0, 46), 270, true, 0.46f); yield return null; Person("resident3", "Satellites", "Casual_Bald", 2, 0, 109, 3, V(40.8f, 0, 47), 90, true, 0.46f); yield return null; Person("gardener", "Gardener", "Worker_Female", 3, 2, 104, 4, V(60.6f, 0, 44.6f), 200, false); yield return null;
            foreach (var (a, b, m, i) in new[] { (P(27.5f, 0, 40), P(48, 0, 40), "Suit_Male", 3), (P(54, 0, 27), P(53, 0, 35), "Suit_Female", 2), (P(37, 0, 51), P(69, 0, 51), "OldClassy_Female", 6), (P(60, 0, 39.5f), P(80, 0, 39.5f), "Casual3_Male", 9) }) { Motion.Walker(a, b, m, i, i % 4 * 0.25f, false); yield return null; }
        }
    }
}
