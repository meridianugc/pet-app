using System;
using UnityEngine;

namespace PocketPet
{
    /// Motor yachts, from a 9 m cruiser with an open cockpit to a 45 m one with three decks: a flared hull with a boot stripe and windows,
    /// raked and rounded deckhouses with dark glass between white posts, overhanging decks, rails, a radar arch, cushions and a tender.
    public static class Yachts
    {
        /// Where the colors come from: color, gloss. The teak is its own.
        public static Func<string, float, Material> Paint; public static Func<Material> Teak;

        /// Middle of the boat at `at` on the water, its bow to +z turned by yaw.
        public static void Motor(Kit k, Vector3 at, float yaw, float len, string hex)
        {
            var q = Quaternion.Euler(0, yaw, 0); bool big = len > 20; float h = len / 2, w = big ? len * 0.115f : len * 0.155f, high = big ? len * 0.075f : len * 0.1f; Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z);
            var hull = Paint(hex, 0.7f); var white = Paint("#F4F6F7", 0.6f); var glass = Paint("#18222B", 0.92f); var boot = Paint(hex[1] > '9' ? "#22303C" : "#C8CDD1", 0.5f); var steel = Paint("#C9CFD4", 0.85f); var soft = Paint("#E8DDC8", 0.05f); var blue = Paint("#2B4A6B", 0.05f); var teak = Teak();
            // ---------- The hull ----------
            int N = big ? 20 : 11; float W(float t) => w * (t < 0.5f ? Mathf.Lerp(0.93f, 1, t * 2) : Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow((t - 0.5f) / 0.5f, 2.3f)), 0.75f)); float Y(float t) => high * (1 + 0.5f * Mathf.Pow(t, 2.2f)); float Z(float t) => -h + t * len;
            // y from the water (0) to the rail (1): the bow leans forward and the sides flare toward it.
            Vector3 S(float t, float v, int e, float off = 0) { float flare = Mathf.Lerp(0.94f, 0.5f, Mathf.Clamp01((t - 0.45f) / 0.55f)); float back = Mathf.Pow(t, 3) * len * 0.085f; return A(e * (W(t) * Mathf.Lerp(flare, 1, Mathf.Pow(v, 0.8f)) + off), v * Y(t), Z(t) - back * (1 - v)); }
            void Side(Material m, float a, float b, float v0, float v1, int e, float off = 0) { if (e > 0) k.Face(m, S(a, v0, e, off), S(a, v1, e, off), S(b, v1, e, off), S(b, v0, e, off), Vector2.one); else k.Face(m, S(b, v0, e, off), S(b, v1, e, off), S(a, v1, e, off), S(a, v0, e, off), Vector2.one); }
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1f) / N; foreach (int e in new[] { -1, 1 })
                {
                    foreach (int e2 in new[] { 0 }) { Vector3 Low(float t) => A(e * W(t) * 0.5f * Mathf.Lerp(1, 0.3f, t), -0.9f, Z(t) - Mathf.Pow(t, 3) * len * 0.11f); if (e > 0) k.Face(boot, Low(a), S(a, 0, e), S(b, 0, e), Low(b), Vector2.one); else k.Face(boot, Low(b), S(b, 0, e), S(a, 0, e), Low(a), Vector2.one); }
                    Side(boot, a, b, 0, 0.12f, e); Side(hull, a, b, 0.12f, 0.6f, e); Side(hull, a, b, 0.6f, 1, e);
                    // The rail on top, and the inside of the bulwark down to the deck.
                    k.Quad(white, e > 0 ? S(a, 1, 1, -0.1f) : S(a, 1, -1), e > 0 ? S(b, 1, 1, -0.1f) : S(b, 1, -1), e > 0 ? S(b, 1, 1) : S(b, 1, -1, -0.1f), e > 0 ? S(a, 1, 1) : S(a, 1, -1, -0.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
                float drop = 0.12f; k.Quad(teak, A(-W(a) + 0.08f, Y(a) - drop, Z(a)), A(-W(b) + 0.08f, Y(b) - drop, Z(b)), A(W(b) - 0.08f, Y(b) - drop, Z(b)), A(W(a) - 0.08f, Y(a) - drop, Z(a)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            // Long windows in the sides amidships, portholes ahead of them.
            foreach (int e in new[] { -1, 1 })
            {
                int panes = big ? 5 : 2; for (int i = 0; i < panes; i++) { float a = 0.24f + i * (big ? 0.066f : 0.13f), b = a + (big ? 0.056f : 0.1f); Side(glass, a, b, 0.42f, big ? 0.72f : 0.66f, e, 0.025f); }
                if (big) for (int i = 0; i < 4; i++) { float a = 0.6f + i * 0.05f; Side(glass, a, a + 0.016f, 0.5f, 0.66f, e, 0.03f); }
            }
            // The stern: its wall, steps down both sides, the bathing platform.
            k.Box(hull, A(0, high * 0.5f, -h + 0.05f), new Vector3(W(0) * 1.96f, high, 0.1f), q, Vector2.one, true, true); k.Box(teak, A(0, 0.32f, -h - len * 0.03f), new Vector3(W(0) * 1.84f, 0.12f, len * 0.07f), q, Vector2.one, true, true); k.Box(white, A(0, 0.16f, -h - len * 0.028f), new Vector3(W(0) * 1.8f, 0.24f, len * 0.064f), q, Vector2.one, false, true);
            if (big) { k.Box(glass, A(0, high * 0.52f, -h - 0.02f), new Vector3(W(0) * 0.9f, high * 0.5f, 0.06f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) k.Box(white, A(e * W(0) * 0.78f, 0.38f + (high - 0.3f) * (i + 0.5f) / 4, -h - 0.9f + i * 0.24f), new Vector3(W(0) * 0.3f, (high - 0.3f) / 4, 0.26f), q, Vector2.one, true, true); }
            // ---------- Deckhouses ----------
            int R = big ? 6 : 4;
            // The outline from the stern's right corner round the front to its left one.
            Vector3[] Ring(float back, float front, float half, float y, float nose) { var p = new Vector3[R * 2 + 3]; int n = p.Length; p[0] = A(half, y, back); p[n - 1] = A(-half, y, back); for (int i = 0; i <= R; i++) { float f = i / (float)R * Mathf.PI / 2, x = half * Mathf.Pow(Mathf.Cos(f), 0.55f), z = front - nose + nose * Mathf.Pow(Mathf.Sin(f), 0.9f); if (i == R) x = 0; p[1 + i] = A(x, y, z); p[n - 2 - i] = A(-x, y, z); } return p; }
            void Wall(Material m, Vector3[] lo, Vector3[] hi) { for (int i = 0; i + 1 < lo.Length; i++) k.Face(m, lo[i], hi[i], hi[i + 1], lo[i + 1], Vector2.one); int z = lo.Length - 1; k.Face(m, lo[z], hi[z], hi[0], lo[0], Vector2.one); }
            void Lid(Material m, Vector3[] p, bool up) { int n = p.Length; for (int i = 0; i < n / 2; i++) { Vector3 a = p[n - 1 - i], b = p[n - 2 - i], c = p[i + 1], d = p[i]; if (up) k.Quad(m, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(m, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            void Rail(Vector3[] p, int from, int to, float tall) { var up = Vector3.up; for (int i = from; i < to; i++) { k.Tube(steel, p[i] + up * tall, p[i + 1] + up * tall, 0.022f, 4, false); if (big) k.Tube(steel, p[i] + up * tall * 0.5f, p[i + 1] + up * tall * 0.5f, 0.012f, 3, false); int c = Mathf.Max(1, Mathf.RoundToInt((p[i + 1] - p[i]).magnitude / 1.8f)); for (int j = 0; j < c; j++) { var f = Vector3.Lerp(p[i], p[i + 1], j / (float)c); k.Tube(steel, f, f + up * tall, 0.018f, 4, false); } } }
            void Couch(float x, float y, float z, float wide, float deep, float turn) { var t = q * Quaternion.Euler(0, turn, 0); Vector3 C(float a, float b, float c) => A(x, y, z) + t * new Vector3(a, b, c); k.Box(white, C(0, 0.14f, 0), new Vector3(wide, 0.28f, deep), t, Vector2.one, true); k.Box(soft, C(0, 0.36f, 0), new Vector3(wide - 0.06f, 0.16f, deep - 0.06f), t, Vector2.one, true); k.Box(soft, C(0, 0.62f, -deep / 2 + 0.12f), new Vector3(wide - 0.06f, 0.42f, 0.18f), t, Vector2.one, true, true); }
            float y0 = high + 0.02f;
            if (!big)
            {
                // One low cabin with a raked windshield, a hardtop on two arches, the cockpit open behind it.
                float f = 0.62f, half = w * 0.74f; Wall(white, Ring(-h * 0.1f, h * 0.62f, half, y0 - 0.15f, len * 0.16f), Ring(-h * 0.1f, h * 0.56f, half * 0.95f, y0 + f, len * 0.15f)); Lid(white, Ring(-h * 0.1f, h * 0.56f, half * 0.95f, y0 + f, len * 0.15f), true);
                float y1 = y0 + f; var lo = Ring(-h * 0.1f, h * 0.3f, half * 0.95f, y1, len * 0.1f); var hi = Ring(-h * 0.1f, h * 0.06f, half * 0.86f, y1 + 0.82f, len * 0.08f); Wall(glass, lo, hi); for (int i = 1; i < lo.Length - 1; i += 2) k.Tube(white, lo[i], hi[i], 0.035f, 4, false);
                var eave = Ring(-h * 0.5f, h * 0.12f, half * 0.95f, y1 + 0.82f, len * 0.09f); var top = Ring(-h * 0.5f, h * 0.08f, half * 0.9f, y1 + 0.95f, len * 0.08f); Lid(white, eave, false); Wall(white, eave, top); Lid(white, top, true);
                foreach (int e in new[] { -1, 1 }) { k.Tube(white, A(e * half, y0, -h * 0.62f), A(e * half * 0.88f, y1 + 0.85f, -h * 0.42f), 0.07f, 6); k.Tube(steel, A(e * half * 0.5f, y1 + 0.9f, -h * 0.3f), A(e * half * 0.6f, y1 + 2.5f, -h * 0.55f), 0.012f, 3, false); }
                k.Dome(white, A(0, y1 + 0.95f, -h * 0.25f), 0.24f, 0.22f, 10, 4); Couch(0, y0 - 0.14f, -h * 0.86f, w * 1.3f, 0.7f, 0); k.Box(soft, A(0, y0 + f + 0.05f, h * 0.43f), new Vector3(half * 0.9f, 0.08f, len * 0.08f), q, Vector2.one, true);
                Bow(0.56f, 0.55f); return;
            }
            float deck = len * 0.058f; (float back, float front, float wide)[] tiers = len > 27 ? new[] { (-0.27f, 0.25f, 0.83f), (-0.17f, 0.13f, 0.74f), (-0.07f, 0.035f, 0.56f) } : new[] { (-0.25f, 0.22f, 0.82f), (-0.12f, 0.07f, 0.66f) };
            for (int n = 0; n < tiers.Length; n++)
            {
                var (back, front, wide) = tiers[n]; float half = w * wide, zb = back * len, zf = front * len, nose = len * 0.085f, rake = deck * 0.75f; float yA = y0 + deck * 0.3f, yB = y0 + deck * 0.8f, yC = y0 + deck;
                // White below the glass, glass leaning back, and the next deck reaching out over both.
                var r0 = Ring(zb, zf, half, y0 - 0.12f, nose); var r1 = Ring(zb, zf - rake * 0.2f, half * 0.99f, yA, nose); var r2 = Ring(zb, zf - rake, half * 0.95f, yB, nose); Wall(white, r0, r1); Wall(glass, r1, r2);
                // Posts between the panes, all the way round.
                for (int i = 1; i < r1.Length - 1; i++) k.Tube(white, r1[i], r2[i], 0.045f, 4, false); int bays = Mathf.Max(3, Mathf.RoundToInt((zf - nose - zb) / 1.9f)); foreach (int e in new[] { 0, 1 }) for (int i = 0; i < bays; i++) { int a = e == 0 ? 0 : r1.Length - 1, b = e == 0 ? 1 : r1.Length - 2; float t = i / (float)bays; var p = Vector3.Lerp(r1[a], r1[b], t); var u = Vector3.Lerp(r2[a], r2[b], t); k.Tube(white, p, Vector3.Lerp(r2[a], r2[b], Mathf.Min(1, t + 0.25f / bays)), i % 3 == 0 ? 0.09f : 0.04f, 4, false); }
                float over = len * (n == tiers.Length - 1 ? 0.045f : 0.1f); var e0 = Ring(zb - over, zf - rake * 0.55f, half * 1.03f, yB, nose * 1.05f); var e1 = Ring(zb - over, zf - rake * 0.75f, half * 1.05f, (yB + yC) / 2, nose * 1.05f); var e2 = Ring(zb - over, zf - rake * 1.15f, half * 0.99f, yC, nose); Lid(white, e0, false); Wall(white, e0, e1); Wall(white, e1, e2); Lid(n == tiers.Length - 1 ? white : teak, e2, true);
                // The deck behind this house: posts that carry the one above, a rail round it, somewhere to sit.
                foreach (int e in new[] { -1, 1 }) k.Tube(white, A(e * half * 0.93f, y0 - 0.1f, zb - over * 0.86f), A(e * half * 0.93f, yB, zb - over * 0.8f), 0.07f, 6, false);
                if (n < tiers.Length - 1) { int m = e2.Length; var loop = new[] { e2[1], e2[0], e2[m - 1], e2[m - 2] }; for (int i = 0; i < loop.Length; i++) loop[i] = Vector3.Lerp(loop[i], A(0, yC, (zb + zf) / 2), 0.025f); Rail(loop, 0, 3, 0.9f); Couch(0, yC, zb - over * 0.6f, half * 1.2f, 0.85f, 180); k.Box(teak, A(0, yC + 0.42f, zb - over * 0.6f + 1.1f), new Vector3(half * 0.8f, 0.06f, 0.6f), q, Vector2.one, true, true); k.Cyl(steel, A(0, yC, zb - over * 0.6f + 1.1f), 0.06f, 0.42f, 8); }
                y0 = yC;
            }
            // The main deck aft and the sun bed on the bow.
            float mz = -h + len * 0.075f; Couch(0, high - 0.08f, mz, w * 1.35f, 0.9f, 0); foreach (int e in new[] { -1, 1 }) k.Box(blue, A(e * w * 0.4f, high + 0.5f, mz + 0.06f), new Vector3(0.45f, 0.3f, 0.14f), q * Quaternion.Euler(-15, 0, 0), Vector2.one, true, true);
            float bz = len * 0.3f, by = Y(0.8f) - 0.1f; k.Box(white, A(0, by + 0.14f, bz), new Vector3(w * 0.95f, 0.3f, len * 0.07f), q, Vector2.one, true); k.Box(soft, A(0, by + 0.35f, bz), new Vector3(w * 0.9f, 0.14f, len * 0.066f), q, Vector2.one, true); foreach (int e in new[] { -1, 1 }) k.Box(blue, A(e * w * 0.2f, by + 0.47f, bz - len * 0.025f), new Vector3(w * 0.26f, 0.12f, 0.4f), q, Vector2.one, true);
            // Radar arch, domes, aerials, and a tender in its cradle on the top deck.
            float tz = tiers[tiers.Length - 1].back * len - len * 0.005f, tw = w * tiers[tiers.Length - 1].wide * 0.8f, ty = y0 + len * 0.045f; foreach (int e in new[] { -1, 1 }) { k.Tube(white, A(e * tw, y0 - 0.05f, tz + len * 0.05f), A(e * tw * 0.75f, ty, tz), len * 0.008f, 7, false); k.Dome(white, A(e * tw * 0.55f, ty + 0.05f, tz), len * 0.016f, len * 0.02f, 12, 5); k.Tube(steel, A(e * tw * 0.7f, ty, tz), A(e * tw * 0.75f, ty + len * 0.07f, tz - len * 0.01f), 0.015f, 3, false); }
            k.Box(white, A(0, ty, tz), new Vector3(tw * 1.6f, len * 0.01f, len * 0.03f), q, Vector2.one, true, true); k.Tube(white, A(0, ty, tz), A(0, ty + len * 0.045f, tz - len * 0.008f), 0.07f, 6); k.Box(white, A(0, ty + len * 0.035f, tz + 0.1f), new Vector3(len * 0.045f, 0.1f, 0.14f), q * Quaternion.Euler(0, 25, 0), Vector2.one, true, true);
            Bow(0.5f, 0.95f);

            // The rail round the bow, standing on the hull's edge, an anchor and a flag at the stern.
            void Bow(float from, float tall)
            {
                int c = big ? 11 : 6; Vector3 E(int i, int e) { float t = Mathf.Lerp(from, 0.985f, i / (float)c); return A(e * Mathf.Max(0, W(t) - 0.06f), Y(t), Z(t) - 0.05f); } foreach (int e in new[] { -1, 1 }) { var p = new Vector3[c + 1]; for (int i = 0; i <= c; i++) p[i] = E(i, e); Rail(p, 0, c, tall); k.Tube(steel, p[0], p[0] + Vector3.up * tall, 0.018f, 4, false); }
                k.Tube(steel, E(c, -1) + Vector3.up * tall, E(c, 1) + Vector3.up * tall, 0.022f, 4, false); k.Box(steel, A(0, Y(1) * 0.94f, h - len * 0.006f), new Vector3(0.16f, 0.2f, 0.5f), q, Vector2.one, true, true);
                float pole = big ? 1.9f : 1; k.Tube(steel, A(0, high, -h + 0.15f), A(0, high + pole, -h - pole * 0.3f), 0.02f, 4, false); var red = Paint("#B3263A", 0.05f); Vector3 f0 = A(0, high + pole * 0.95f, -h - pole * 0.29f), f1 = A(0.12f, high + pole * 0.85f, -h - pole * 0.8f), d = Vector3.up * -pole * 0.32f; k.Face(red, f0 + d, f0, f1, f1 + d, Vector2.one); k.Face(red, f1 + d, f1, f0, f0 + d, Vector2.one);
            }
        }
    }
}
