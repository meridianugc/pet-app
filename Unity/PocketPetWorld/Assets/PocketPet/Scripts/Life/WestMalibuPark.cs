using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// What fills Legacy Park in Malibu besides its oaks: a pond with reeds and a boardwalk out over it, a ring of stone seats
    /// round a stage, animals made of tile, beds of wildflowers. And the two huts at the end of Malibu Pier, dressed.
    public partial class Town
    {
        static Vector3 LegacyPond(Rect r) => V(r.xMin + 36, 0, r.center.y + 22);
        static Vector3 LegacyStage(Rect r) => V(r.xMax - 34, 0, r.center.y - 30);
        const float PondA = 21, PondB = 30;

        /// The places in the park that are spoken for, so no oak stands in them.
        static bool LegacyTaken(Rect r, float x, float z)
        {
            var p = LegacyPond(r); var s = LegacyStage(r); float a = (x - p.x) / (PondA + 5), b = (z - p.z) / (PondB + 5); if (a * a + b * b < 1) return true;
            if ((x - s.x) * (x - s.x) + (z - s.z) * (z - s.z) < 17 * 17) return true; foreach (var (q, _) in LegacyBeasts(r)) if ((q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < 30) return true; return false;
        }
        static (Vector3 at, int kind)[] LegacyBeasts(Rect r) => new[] { (V(r.xMax - 26, 0, r.yMax - 34), 0), (V(r.xMin + 24, 0, r.yMin + 26), 1), (V(r.xMax - 48, 0, r.yMax - 62), 2), (V(r.xMin + 48, 0, r.yMin + 48), 3) };

        IEnumerator LegacyParkSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var stone = Sf("ashlar", "#CDBE9F"); var wood = Sf("timber", "#8A6A48"); var plank = Sf("planks", "#94806A", 0.8f); var sand = Sf("gravel", "#CDBB97"); var rng = new System.Random(31); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            // The pond: a bank of gravel, the water, boulders round it and reeds in its shallow end.
            var c = LegacyPond(r); const int N = 48; Vector3 On(int i, float s, float y) { float a = i * Mathf.PI * 2 / N, w = 1 + 0.07f * Mathf.Sin(a * 3 + 1) + 0.05f * Mathf.Sin(a * 5); return V(c.x + Mathf.Cos(a) * PondA * w * s, y, c.z + Mathf.Sin(a) * PondB * w * s); }
            for (int i = 0; i < N; i++) { Vector3 a = On(i, 1.1f, 0.02f), b = On(i + 1, 1.1f, 0.02f), p = On(i, 0.97f, 0.05f), q = On(i + 1, 0.97f, 0.05f); k.Quad(sand, a, p, q, b, Uv2(a.x, a.z), Uv2(p.x, p.z), Uv2(q.x, q.z), Uv2(b.x, b.z)); k.Quad(WestPool, V(c.x, 0.045f, c.z), q, p, V(c.x, 0.045f, c.z), Uv2(c.x, c.z), Uv2(q.x, q.z), Uv2(p.x, p.z), Uv2(c.x, c.z)); }
            for (float z = -PondB * 0.8f; z < PondB * 0.8f; z += 3) for (float u = z; u < z + 2.9f; u += 1) { float far = Mathf.Min(Mathf.Max(Mathf.Abs(u), Mathf.Abs(u + 1)), PondB * 0.97f), half = PondA * 0.93f * Mathf.Sqrt(1 - far * far / (PondB * PondB)); Solids.Add(Rect.MinMaxRect(c.x - half, c.z + u, c.x + (z > -4.6f && z < 1.6f ? Mathf.Min(1.8f, half) : half), c.z + u + 1)); }
            for (int i = 0; i < N; i += 1) if (rng.Next(3) == 0 && !(i < 3 || i > N - 4)) Boulder(k, On(i, 1.02f, -0.08f), R(0.35f, 0.9f), R(0.3f, 0.7f), i, i % 2 == 0 ? "#A8977C" : "#8F8672"); yield return null;
            var reed = LeafMat("6F8A3E"); var tip = Pt("#6B4326", 0.2f); for (int i = 0; i < 150; i++) { var q = On(rng.Next(14, 36), R(0.8f, 0.98f), 0); float h = R(1.1f, 2), lean = R(-0.16f, 0.16f); var t = q + V(lean, h, lean * 0.6f); k.Tri(reed, q + V(-0.03f, 0, 0), t, q + V(0.03f, 0, 0), Vector2.zero, Vector2.up, Vector2.right); k.Tri(reed, q + V(0.03f, 0, 0), t, q + V(-0.03f, 0, 0), Vector2.zero, Vector2.up, Vector2.right); if (i % 3 == 0) k.Tube(tip, t - Vector3.up * 0.2f, t, 0.028f, 5); }
            for (int i = 0; i < 26; i++) { var q = On(rng.Next(12, 38), R(0.45f, 0.78f), 0.055f); k.Disc(LeafMat("4F7F3F"), q, R(0.2f, 0.36f), 10); if (i % 4 == 0) { k.Dome(Pt("#F5D8E6", 0.3f), q, 0.1f, 0.1f, 7, 2); } } yield return null;
            // The boardwalk out to the middle, with a rail.
            float bx0 = c.x + 1.2f, bx1 = c.x + PondA * 1.14f, bz = c.z - 1.5f; k.Box(plank, V((bx0 + bx1) / 2, 0.16f, bz), V(bx1 - bx0, 0.1f, 2.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (float x = bx0 + 0.1f; x < bx1 - 1.5f; x += 1.9f) k.Box(wood, V(x, 0.6f, bz + e * 1.24f), V(0.1f, 1.15f, 0.1f)); foreach (float y in new[] { 0.62f, 1.14f }) k.Box(wood, V((bx0 + bx1) / 2 - 0.8f, y, bz + e * 1.24f), V(bx1 - bx0 - 1.6f, 0.07f, 0.09f), 0, 0.5f, true, true); Solids.Add(new Rect(bx0, bz + e * 1.24f - 0.08f, bx1 - bx0 - 1.6f, 0.16f)); }
            k.Box(wood, V(bx0, 0.6f, bz), V(0.1f, 1.15f, 2.5f), 0, 0.5f, true, true); Solids.Add(new Rect(bx0 - 0.1f, bz - 1.3f, 0.2f, 2.6f)); yield return null;
            // Three rings of stone seats round a stage of planks under a sail.
            var s0 = LegacyStage(r); k.Tube(stone, s0 - Vector3.up * 0.1f, s0 + Vector3.up * 0.07f, 4.6f, 32); k.Disc(plank, s0 + Vector3.up * 0.075f, 4.3f, 32); for (int ring = 0; ring < 3; ring++)
            {
                float rad = 7.5f + ring * 2.6f, high = 0.42f + ring * 0.2f; int n = 14 + ring * 5; for (int i = 0; i < n; i++) { if (i == n / 2) continue; float a = Mathf.Lerp(-70, 110, (i + 0.5f) / n); var q = s0 + Quaternion.Euler(0, a, 0) * V(0, 0, rad); k.Box(stone, q + Vector3.up * high / 2, V(rad * Mathf.PI / n * 0.97f, high, 0.62f), a, 0.5f, true, true); SolidRound(new Vector2(q.x, q.z), 0.55f, 0.55f); } yield return null;
            }
            var post = Pt("#4A4640", 0.5f); var sail = Sf("weave", "#F1E7D0"); var top = new[] { V(-4.4f, 3.4f, -3), V(4.4f, 4.6f, -3), V(4.4f, 3.4f, 3.4f), V(-4.4f, 4.6f, 3.4f) }; foreach (var t in top) { k.Tube(post, s0 + V(t.x * 1.06f, 0, t.z * 1.06f), s0 + t, 0.07f, 8); SolidRound(new Vector2(s0.x + t.x * 1.06f, s0.z + t.z * 1.06f), 0.12f, 0.12f); }
            const int S = 6; Vector3 Sail(float u, float v) => s0 + Vector3.Lerp(Vector3.Lerp(top[0], top[1], u), Vector3.Lerp(top[3], top[2], u), v) - Vector3.up * (u * (1 - u) + v * (1 - v)) * 0.5f; for (int i = 0; i < S; i++) for (int j = 0; j < S; j++) { float u0 = i / (float)S, u1 = (i + 1f) / S, v0 = j / (float)S, v1 = (j + 1f) / S; Vector3 a = Sail(u0, v0), b = Sail(u0, v1), d = Sail(u1, v1), e = Sail(u1, v0); k.Quad(sail, a, b, d, e, new Vector2(u0, v0) * 4, new Vector2(u0, v1) * 4, new Vector2(u1, v1) * 4, new Vector2(u1, v0) * 4); k.Quad(sail, e, d, b, a, new Vector2(u1, v0) * 4, new Vector2(u1, v1) * 4, new Vector2(u0, v1) * 4, new Vector2(u0, v0) * 4); } yield return null;
            // The animals: a bear, a coyote, a whale's tail and a pelican, in broken tile, each on its own round of stone.
            foreach (var (at, kind) in LegacyBeasts(r)) { TileBeast(k, at, kind); yield return null; }
            // Wildflowers in drifts: poppies, lupines, yarrow.
            string[] hue = { "#F08A2C", "#6A5FC0", "#F4EFE2", "#E8C33A" }; for (int bed = 0; bed < 14; bed++)
            {
                float x = R(r.xMin + 8, r.xMax - 8), z = R(r.yMin + 8, r.yMax - 8); if (Mathf.Abs(x - r.center.x) < 27 || LegacyTaken(r, x, z)) continue; var m = Pt(hue[bed % 4], 0.15f); var stem = LeafMat("6F9444");
                for (int i = 0; i < 90; i++) { float a = R(0, 6.28f), d = Mathf.Sqrt(R(0, 1)) * 3.4f, h = R(0.22f, 0.5f); var q = V(x + Mathf.Cos(a) * d * 1.5f, 0, z + Mathf.Sin(a) * d); k.Tri(stem, q + V(-0.05f, 0, 0.02f), q + Vector3.up * h, q + V(0.05f, 0, -0.02f), Vector2.zero, Vector2.up, Vector2.right); k.Dome(m, q + Vector3.up * (h - 0.02f), 0.055f, 0.05f, 5, 1); } yield return null;
            }
            var steps = k.BuildSteps(root, "Legacy Park", true, true); while (steps.MoveNext()) yield return null;
        }

        static void TileBeast(Kit k, Vector3 at, int kind)
        {
            var stone = Sf("ashlar", "#CDBE9F"); var skin = Sf("tile", new[] { "#8A5A34", "#C08A4C", "#2F6F8C", "#D9D2C2" }[kind], 2.5f); var dark = Pt("#1C1A18", 0.6f); var gold = Sf("tile", "#E0A62E", 2.5f); k.Cyl(stone, at, 2.3f, 0.4f, 28); at += Vector3.up * 0.4f; Vector3 P(float x, float y, float z) => at + V(x, y, z);
            void Limb(Material m, Vector3 a, Vector3 b, float r0, float r1) { k.Tube(m, a, b, r0, 12, true, r1); k.Dome(m, b, r1, r1, 10, 3); k.Dome(m, a, r0, r0 * 0.8f, 10, 3); }
            switch (kind)
            {
                case 0: Limb(skin, P(0, 1.1f, -0.75f), P(0, 1.25f, 0.6f), 0.62f, 0.55f); Limb(skin, P(0, 1.35f, 0.7f), P(0, 1.45f, 1.25f), 0.4f, 0.34f); Limb(gold, P(0, 1.38f, 1.4f), P(0, 1.32f, 1.68f), 0.2f, 0.15f); k.Dome(dark, P(0, 1.38f, 1.78f), 0.07f, 0.06f, 8, 2); foreach (int e in new[] { -1, 1 }) { k.Dome(skin, P(e * 0.25f, 1.7f, 1.15f), 0.13f, 0.15f, 8, 3); k.Dome(dark, P(e * 0.15f, 1.6f, 1.46f), 0.045f, 0.05f, 6, 2); Limb(skin, P(e * 0.36f, 0.9f, -0.75f), P(e * 0.38f, 0.1f, -0.72f), 0.27f, 0.2f); Limb(skin, P(e * 0.36f, 0.95f, 0.6f), P(e * 0.38f, 0.1f, 0.72f), 0.25f, 0.19f); } break;
                case 1: Limb(skin, P(0, 0.95f, -0.6f), P(0, 1.05f, 0.45f), 0.29f, 0.33f); Limb(skin, P(0, 1.2f, 0.55f), P(0, 1.85f, 0.85f), 0.2f, 0.17f); Limb(gold, P(0, 1.9f, 0.9f), P(0, 2.2f, 1.25f), 0.13f, 0.06f); Limb(skin, P(0, 0.95f, -0.75f), P(0, 0.4f, -1.3f), 0.1f, 0.15f); foreach (int e in new[] { -1, 1 }) { k.Cyl(skin, P(e * 0.11f, 1.95f, 0.78f), 0.07f, 0.26f, 8, true, 0.5f, 0.01f); Limb(skin, P(e * 0.17f, 0.8f, -0.6f), P(e * 0.18f, 0.06f, -0.6f), 0.13f, 0.07f); Limb(skin, P(e * 0.17f, 0.85f, 0.45f), P(e * 0.18f, 0.06f, 0.5f), 0.12f, 0.07f); } break;
                case 2: Limb(skin, P(0, 0, 0), P(0, 1.7f, 0.25f), 0.55f, 0.2f); foreach (int e in new[] { -1, 1 }) { Limb(skin, P(0, 1.75f, 0.25f), P(e * 0.85f, 2.35f, 0.2f), 0.2f, 0.16f); Limb(gold, P(e * 0.85f, 2.35f, 0.2f), P(e * 1.4f, 2.3f, 0.05f), 0.15f, 0.04f); } break;
                default: k.Tube(Sf("timber", "#6E5A45"), at, P(0, 1.1f, 0), 0.24f, 12); Limb(skin, P(0, 1.45f, -0.4f), P(0, 1.6f, 0.25f), 0.3f, 0.32f); Limb(skin, P(0, 1.7f, 0.35f), P(0, 2.4f, 0.4f), 0.12f, 0.15f); Limb(gold, P(0, 2.42f, 0.5f), P(0, 1.95f, 1.15f), 0.09f, 0.03f); foreach (int e in new[] { -1, 1 }) { Limb(skin, P(e * 0.3f, 1.6f, 0.1f), P(e * 0.36f, 1.4f, -0.7f), 0.17f, 0.06f); k.Dome(dark, P(e * 0.12f, 2.48f, 0.47f), 0.03f, 0.04f, 6, 2); } break;
            }
        }

        /// A hut at the head of Malibu Pier: a counter to order at under a striped awning, a door, shutters, crab pots or cups, a fish or a mug over it.
        void PierHut(Kit k, CityFronts fronts, Rect r, Vector3 o, bool bait, int face = 0)
        {
            float side = face != 0 ? face : bait ? 1 : -1, x = side > 0 ? r.xMax : r.xMin, y = o.y; var blue = Pt("#2C6CA8", 0.45f); var red = Pt("#C8452F", 0.45f); var wood = Sf("timber", "#A98A64"); var dark = Pt("#191B1E", 0.4f); var steel = Pt("#C9CDD0", 0.8f); var warm = Shapes.Glow(Shapes.Hex("#FFE3B4")); float z = o.z + r.center.y; Vector3 P(float a, float h, float b) => V(x + side * a, y + h, z + b);
            // The serving window toward the middle of the pier, and the door beside it.
            k.Box(dark, P(0.05f, 1.65f, 2.4f), V(0.05f, 1.25f, 3.1f), 0, 0.5f, true, true); k.Box(warm, P(0.075f, 2.2f, 2.4f), V(0.02f, 0.08f, 2.6f), 0, 0.5f, true, true); k.Box(wood, P(0.3f, 1.0f, 2.4f), V(0.55f, 0.07f, 3.4f), 0, 0.5f, true, true); foreach (float b in new[] { 0.9f, 3.9f }) k.Tube(wood, P(0.05f, 0.55f, b), P(0.5f, 0.97f, b), 0.04f, 6);
            k.Box(bait ? red : blue, P(0.05f, 1.05f, -3.4f), V(0.08f, 2.1f, 1.0f), 0, 0.5f, true, true); k.Box(Pt("#7FA6B8", 0.85f), P(0.1f, 1.55f, -3.4f), V(0.02f, 0.7f, 0.66f), 0, 0.5f, true, true); k.Dome(steel, P(0.12f, 1.02f, -3.05f), 0.04f, 0.04f, 8, 2);
            var ma = Sf("weave", bait ? "#2C6CA8" : "#C8452F"); var mb = Sf("weave", "#F4ECDB"); for (int i = 0; i < 9; i++) { float b0 = 0.6f + i * 0.4f, b1 = b0 + 0.4f; var m = i % 2 == 0 ? ma : mb; Vector3 p = P(0.05f, 2.75f, b0), q = P(0.05f, 2.75f, b1), u = P(1.35f, 2.3f, b1), v = P(1.35f, 2.3f, b0); k.Quad(m, p, q, u, v, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(m, v, u, q, p, Vector2.up, Vector2.one, Vector2.right, Vector2.zero); k.Box(m, P(1.35f, 2.2f, (b0 + b1) / 2), V(0.02f, 0.2f, 0.4f), 0, 0.5f, true, true); }
            fronts.Details.Add(d =>
            {
                if (bait)
                {
                    for (int i = 0; i < 5; i++) { var a = P(0.45f, 0.2f + i / 3 * 0.42f, -1.9f + i % 3 * 0.75f + i / 3 * 0.35f); d.Box(wood, a, V(0.6f, 0.05f, 0.62f)); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) d.Box(wood, a + V(e * 0.27f, 0.17f, f * 0.28f), V(0.04f, 0.34f, 0.04f)); for (int j = 0; j < 4; j++) d.Box(Pt("#3F6B4A", 0.3f), a + V(0, 0.08f + j * 0.08f, 0), V(0.58f, 0.012f, 0.6f)); }
                    for (int i = 0; i < 6; i++) { var a = P(0.2f, 0, 4.3f + i * 0.17f); d.Tube(Pt("#2B2E33", 0.6f), a, a + V(-side * 0.1f, 2.3f, 0), 0.016f, 5, true, 0.006f); d.Tube(steel, a + V(side * 0.05f, 0.7f, -0.03f), a + V(side * 0.05f, 0.7f, 0.03f), 0.05f, 10); }
                    d.Tube(steel, P(0.4f, 1.05f, 1.2f), P(0.4f, 1.1f, 1.2f), 0.2f, 16); for (int i = 0; i < 5; i++) d.Cyl(Pt(i % 2 == 0 ? "#F0B03C" : "#F4F1E8", 0.4f), P(0.35f, 1.04f, 1.9f + i * 0.35f), 0.1f, 0.16f, 12);
                }
                else
                {
                    d.Box(steel, P(-0.05f, 1.27f, 1.5f), V(0.3f, 0.45f, 0.7f)); for (int i = 0; i < 9; i++) d.Cyl(Pt("#F7F3EA", 0.5f), P(0.4f, 1.04f + i / 3 * 0.11f, 2.4f + i % 3 * 0.12f), 0.045f, 0.1f, 10); d.Dome(Pt("#CFE3E8", 0.9f), P(0.32f, 1.04f, 3.4f), 0.22f, 0.24f, 14, 4); for (int i = 0; i < 4; i++) d.Dome(Sf("timber", "#C98F4A"), P(0.32f + (i % 2 - 0.5f) * 0.14f, 1.05f, 3.35f + i / 2 * 0.12f), 0.06f, 0.06f, 8, 2);
                    for (int i = 0; i < 3; i++) { var a = P(0.95f, 0, 1.3f + i * 1.0f); d.Cyl(dark, a, 0.17f, 0.03f, 14); d.Cyl(dark, a, 0.025f, 0.7f, 8); d.Cyl(red, a + Vector3.up * 0.7f, 0.17f, 0.06f, 14); }
                }
                d.Box(Pt("#2A2420", 0.2f), P(0.12f, 1.6f, -1.5f), V(0.04f, 1.1f, 0.8f)); for (int i = 0; i < 6; i++) d.Box(Pt("#F1EADA", 0.2f), P(0.145f, 1.95f - i * 0.14f, -1.5f + (i % 2) * 0.04f), V(0.008f, 0.035f, i == 0 ? 0.5f : 0.62f)); foreach (int e in new[] { -1, 1 }) { var box = P(0.25f, 0.24f, -3.4f + e * 0.95f); d.Box(wood, box, V(0.4f, 0.48f, 0.5f)); for (int i = 0; i < 4; i++) d.Dome(LeafMat(i % 2 == 0 ? "5F8F45" : "7DA653"), box + V((i % 2 - 0.5f) * 0.16f, 0.22f, (i / 2 - 0.5f) * 0.22f), 0.14f, 0.2f, 7, 2); d.Dome(red, box + Vector3.up * 0.42f, 0.07f, 0.06f, 7, 2); }
            });
        }
    }
}
