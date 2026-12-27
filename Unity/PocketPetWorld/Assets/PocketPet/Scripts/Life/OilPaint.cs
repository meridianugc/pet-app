using System;
using UnityEngine;

namespace PocketPet
{
    /// The pictures on the walls of the Palazzo Fontana, painted here stroke by stroke: a few thousand dabs of a brush, big ones first,
    /// each the color of the scene underneath it and lying along whatever it's painting. Every picture is made once and kept.
    public static class OilPaint
    {
        public static readonly string[] Titles = { "La Sognatrice", "Vele al Tramonto", "Girasoli", "Colline d'Oro", "Il Ponte di Sera", "Il Duca", "Limoni" };
        static readonly Texture2D[] done = new Texture2D[7]; static readonly Material[] mats = new Material[7];

        static Color C(string hex) => Shapes.Hex(hex);
        static float N(float x, float y) => Mathf.PerlinNoise(x + 31.7f, y + 17.3f);
        static float In(float u, float v, float cx, float cy, float rx, float ry, float turn = 0) { float x = u - cx, y = v - cy, c = Mathf.Cos(turn), s = Mathf.Sin(turn); float a = (x * c + y * s) / rx, b = (y * c - x * s) / ry; return a * a + b * b; }
        static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));
        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        /// What's there at (u, v), from the bottom left, and which way the brush goes over it.
        static Color Scene(int n, float u, float v, out float way)
        {
            way = 0; Color c;
            switch (n)
            {
                case 0:
                {
                    // A woman asleep, her hair running up into a turning sky full of stars.
                    float sx = u - 0.68f, sy = v - 0.76f, r = Mathf.Sqrt(sx * sx + sy * sy); way = Mathf.Atan2(sy, sx) + Mathf.PI / 2 + r; c = Mix(C("#0E1F4D"), C("#2F62A8"), 0.5f + 0.5f * Mathf.Sin(r * 34 + Mathf.Atan2(sy, sx) * 2)); c = Mix(c, C("#7FB2D9"), (N(u * 9, v * 9) - 0.55f) * 2);
                    c = Mix(c, C("#F9E7A0"), 1.15f - r / 0.10f); if (r < 0.075f) c = C("#FFF3C4");
                    foreach (var (x, y, s) in new[] { (0.14f, 0.88f, 0.032f), (0.36f, 0.93f, 0.026f), (0.9f, 0.55f, 0.03f), (0.92f, 0.94f, 0.024f), (0.22f, 0.7f, 0.022f), (0.48f, 0.8f, 0.02f) }) { float q = Mathf.Sqrt(In(u, v, x, y, s, s)); if (q < 2.2f) { way = Mathf.Atan2(v - y, u - x) + Mathf.PI / 2; c = Mix(C("#FFE98A"), c, q - 0.7f); } }
                    // Shoulder and gown.
                    float gown = In(u, v, 0.42f, 0.02f, 0.62f, 0.26f, 0.12f); if (gown < 1) { way = 0.5f + u; c = Mix(C("#B4402E"), C("#5A1620"), N(u * 7 + v * 12, v * 3) * 1.3f); c = Mix(c, C("#E58A5E"), Step(0.86f, 1, gown) * 0.8f); }
                    // Neck, face, closed eyes, a small mouth.
                    float neck = In(u, v, 0.45f, 0.29f, 0.085f, 0.13f, -0.35f); if (neck < 1) { way = 1.2f; c = Mix(C("#D59A72"), C("#A8644C"), (0.48f - u) * 6 + 0.3f); }
                    // Hair, from the crown out into the sky.
                    float hx = u - 0.36f, hy = v - 0.5f, flow = Mathf.Sin(u * 15 + v * 4) * 0.045f; bool hair = In(u, v, 0.34f, 0.5f, 0.2f, 0.19f, 0.5f) < 1 || u < 0.36f && Mathf.Abs(v - 0.5f - (0.36f - u) * 0.75f - flow) < 0.15f - (0.36f - u) * 0.18f; if (hair) { way = 2.5f + hx * 2; c = Mix(C("#3A1B12"), C("#B4622B"), Mathf.Abs(Mathf.Sin(hx * 42 + hy * 60 + N(u * 5, v * 5) * 5)) * 0.85f); }
                    float face = In(u, v, 0.45f, 0.46f, 0.125f, 0.165f, 0.42f); if (face < 1) { float lx = u - 0.45f, ly = v - 0.46f; float fx = lx * 0.913f + ly * 0.408f, fy = ly * 0.913f - lx * 0.408f; way = 1.2f + fx * 6; c = Mix(C("#F3CFA4"), C("#C07F5C"), 0.25f - fx * 5 - fy * 1.2f + face * 0.35f); foreach (float e in new[] { -0.047f, 0.05f }) { float lid = fy - 0.014f + (fx - e) * (fx - e) * 9; if (Mathf.Abs(fx - e) < 0.031f && Mathf.Abs(lid) < 0.0055f) c = C("#3A1C14"); float brow = fy - 0.05f + (fx - e) * (fx - e) * 6; if (Mathf.Abs(fx - e) < 0.035f && Mathf.Abs(brow) < 0.005f) c = C("#6A3520"); if (In(fx, fy, e, -0.03f, 0.03f, 0.02f) < 1) c = Mix(c, C("#E58A70"), 0.45f); } if (Mathf.Abs(fx - 0.008f) < 0.006f && fy < 0.02f && fy > -0.04f) c = Mix(c, C("#A8644C"), 0.7f); if (In(fx, fy, 0.004f, -0.078f, 0.03f, 0.011f) < 1) c = fy > -0.078f ? C("#A53A34") : C("#CE5F52"); }
                    // A hand under her cheek.
                    if (In(u, v, 0.55f, 0.325f, 0.095f, 0.035f, 0.35f) < 1) { way = 0.35f; c = Mix(C("#EFC59A"), C("#B9785A"), Mathf.Abs(Mathf.Sin(v * 180 - u * 60)) * 0.55f); }
                    return c;
                }
                case 1:
                {
                    float hor = 0.42f; way = 0; if (v > hor) { c = Mix(C("#F7C15E"), C("#D7605A"), (v - hor) * 2.2f); c = Mix(c, C("#4B4478"), (v - 0.72f) * 3); c = Mix(c, C("#FBE2A6"), (N(u * 3, v * 14) - 0.55f) * 2.4f); float s = Mathf.Sqrt(In(u, v, 0.62f, 0.5f, 0.055f, 0.07f)); if (s < 1) c = C("#FFF0B8"); }
                    else { c = Mix(C("#2F5F7E"), C("#16304E"), (hor - v) * 2.4f); c = Mix(c, C("#F5A95E"), Mathf.Abs(u - 0.62f) < 0.05f + (hor - v) * 0.35f ? (N(u * 4, v * 60) - 0.42f) * 3.2f : (N(u * 6, v * 46) - 0.68f) * 2); }
                    foreach (var (x, y, s) in new[] { (0.3f, 0.36f, 1f), (0.8f, 0.41f, 0.5f), (0.52f, 0.405f, 0.36f) }) { float dx = (u - x) / s, dy = (v - y) / s; if (dy > 0 && dy < 0.34f && dx > -0.14f * (1 - dy / 0.34f) && dx < 0.012f) { way = 1.35f; c = Mix(C("#F8E8C8"), C("#C9674A"), dx * -5); } if (dy > 0.02f && dy < 0.27f && dx > 0.02f && dx < 0.1f * (1 - dy / 0.27f) + 0.02f) { way = 1.8f; c = C("#E9B98C"); } if (dy > -0.035f && dy < 0 && Mathf.Abs(dx + 0.01f) < 0.13f + dy) { way = 0; c = C("#3A2018"); } if (dy < -0.035f && dy > -0.2f && Mathf.Abs(dx + 0.03f) < 0.08f) c = Mix(c, C("#D9B090"), (N(u * 5, v * 70) - 0.4f) * 1.8f); }
                    return c;
                }
                case 2:
                {
                    way = 0.8f + N(u * 3, v * 3) * 2; c = v < 0.27f ? Mix(C("#B9792F"), C("#8A5220"), N(u * 4, v * 20)) : Mix(C("#7FA8A0"), C("#A9C6A4"), N(u * 5, v * 5)); if (v < 0.27f) way = 0;
                    if (v > 0.12f && v < 0.44f && Mathf.Abs(u - 0.5f) < 0.115f + 0.045f * Mathf.Sin((v - 0.12f) * 9.8f)) { way = 1.57f; c = Mix(C("#E9E2CF"), C("#6F8FA8"), (0.52f - u) * 4 + 0.4f); if (v > 0.24f && v < 0.3f) c = C("#2F5F8E"); }
                    foreach (var (x, y) in new[] { (0.5f, 0.78f), (0.28f, 0.7f), (0.73f, 0.68f), (0.4f, 0.55f), (0.63f, 0.53f), (0.18f, 0.5f), (0.83f, 0.47f) }) { float d = Mathf.Abs((u - 0.5f) * (y - 0.42f) - (x - 0.5f) * (v - 0.42f)) / 0.3f; if (d < 0.012f && v > 0.42f && v < y) { way = 1.4f; c = C("#4E6B2B"); } }
                    foreach (var (x, y, s, h) in new[] { (0.18f, 0.5f, 0.1f, 1), (0.83f, 0.47f, 0.1f, 2), (0.4f, 0.55f, 0.115f, 3), (0.63f, 0.53f, 0.12f, 4), (0.28f, 0.7f, 0.13f, 5), (0.73f, 0.68f, 0.125f, 6), (0.5f, 0.78f, 0.14f, 7) }) { float dx = u - x, dy = v - y, r = Mathf.Sqrt(dx * dx + dy * dy) / s, a = Mathf.Atan2(dy, dx); if (r > 1.02f + 0.16f * Mathf.Sin(a * 11 + h)) continue; way = a; c = Mix(C("#F6C52E"), C("#D07A14"), Mathf.Abs(Mathf.Sin(a * 11 + h * 2)) * 0.6f + r * 0.35f - 0.2f); if (r < 0.46f) { way = a + 1.57f; c = Mix(C("#4A2A12"), C("#8E5A20"), r * 1.6f + N(u * 50, v * 50) - 0.6f); } }
                    return c;
                }
                case 3:
                {
                    way = 0; c = Mix(C("#F4E3B4"), C("#7FB0CE"), (v - 0.5f) * 2); c = Mix(c, C("#FBF4E2"), (N(u * 3.4f, v * 8) - 0.52f) * 3);
                    for (int i = 0; i < 5; i++) { float top = 0.62f - i * 0.115f + 0.055f * Mathf.Sin(u * (5 + i) + i * 2.1f) + 0.02f * Mathf.Sin(u * 13 + i); if (v < top) { way = Mathf.Cos(u * (5 + i) + i * 2.1f) * 0.35f; c = Mix(new[] { C("#8FA8B4"), C("#A9B07A"), C("#D3B254"), C("#9AA045"), C("#C98F34") }[i], new[] { C("#7A97A8"), C("#7F9058"), C("#B98A32"), C("#5F7430"), C("#8E5E22") }[i], (top - v) * 7 + N(u * 20, v * 6) * 0.6f - 0.2f); if (i > 1 && Mathf.Abs(Mathf.Repeat((u - 0.5f) / (1.4f - v) * 22 + i, 1) - 0.5f) < 0.12f) c = Mix(c, C("#5A4A20"), 0.4f); } }
                    foreach (var (x, y, s) in new[] { (0.2f, 0.3f, 1f), (0.27f, 0.32f, 0.86f), (0.33f, 0.335f, 0.72f), (0.385f, 0.35f, 0.6f), (0.86f, 0.24f, 1.15f) }) if (In(u, v, x, y + 0.13f * s, 0.024f * s, 0.15f * s) < 1) { way = 1.57f; c = Mix(C("#1E3A24"), C("#4E7038"), (u - x) * 24 + 0.3f); }
                    if (u > 0.55f && u < 0.7f && v > 0.41f && v < 0.49f) { way = 0; c = u > 0.655f ? C("#B98A62") : C("#EBCFA0"); if (Mathf.Abs(Mathf.Repeat(u * 24, 1) - 0.5f) < 0.16f && v > 0.44f && v < 0.468f) c = C("#5A3A28"); } if (v >= 0.49f && v < 0.52f && Mathf.Abs(u - 0.625f) < 0.09f - (v - 0.49f) * 1.3f) c = C("#B4502E");
                    return c;
                }
                case 4:
                {
                    // A humpbacked bridge at blue hour, and everything again in the canal.
                    bool wet = v < 0.4f; float y = wet ? 0.8f - v : v; float ripple = wet ? 0.012f * Mathf.Sin(v * 150 + u * 9) : 0; float x = u + ripple; way = wet ? 0 : 1.57f; c = Mix(C("#F0A56B"), C("#28406E"), (y - 0.5f) * 2.3f); if (!wet) way = 0;
                    if (x < 0.3f - (y - 0.4f) * 0.05f && y < 0.95f) { way = wet ? 0 : 1.57f; c = Mix(C("#A85238"), C("#6E3230"), N(x * 9, y * 14)); if (Mathf.Repeat(x * 11, 1) > 0.45f && Mathf.Repeat(y * 7, 1) > 0.42f) c = N(Mathf.Floor(x * 11) * 3.3f, Mathf.Floor(y * 7) * 5.1f) > 0.45f ? C("#FFD479") : C("#2A2A40"); } if (x > 0.74f && y < 0.86f) { way = wet ? 0 : 1.57f; c = Mix(C("#D9A860"), C("#94643E"), N(x * 9, y * 14)); if (Mathf.Repeat(x * 12, 1) > 0.5f && Mathf.Repeat(y * 7.6f, 1) > 0.42f) c = N(Mathf.Floor(x * 12) * 2.3f, Mathf.Floor(y * 7.6f) * 4.1f) > 0.5f ? C("#FFE09A") : C("#33364E"); }
                    float arch = 0.60f - (x - 0.52f) * (x - 0.52f) * 1.7f, under = In(x, y, 0.52f, 0.4f, 0.155f, 0.13f); if (x > 0.2f && x < 0.84f && y < arch && under > 1) { way = 0.2f - (x - 0.52f); c = Mix(C("#CDB48C"), C("#7F6A5A"), N(x * 16, y * 26) + (arch - y < 0.02f ? -0.6f : 0)); }
                    if (wet) { c = Mix(c, C("#142A48"), 0.35f); c = Mix(c, C("#FFC979"), (N(u * 5, v * 80) - 0.72f) * 2.5f); }
                    if (v > 0.2f && v < 0.235f + (u - 0.55f) * (u - 0.55f) * 1.4f && Mathf.Abs(u - 0.55f) < 0.2f) { way = 0; c = C("#0E1016"); } if (In(u, v, 0.67f, 0.305f, 0.014f, 0.055f) < 1) { way = 1.57f; c = C("#1D2130"); } if (In(u, v, 0.67f, 0.37f, 0.012f, 0.015f) < 1) c = C("#D59A72");
                    return c;
                }
                case 5:
                {
                    way = 0.9f; c = Mix(C("#33231A"), C("#120C0A"), Mathf.Sqrt(In(u, v, 0.55f, 0.6f, 0.62f, 0.62f))); float robe = In(u, v, 0.5f, 0.02f, 0.46f, 0.46f); if (robe < 1) { way = 1.57f + (u - 0.5f); c = Mix(C("#1A1218"), C("#5E1A24"), N(u * 14, v * 3) * 1.4f - 0.3f); if (Mathf.Abs(u - 0.5f) < 0.022f && v < 0.4f) c = Mathf.Repeat(v * 13, 1) < 0.45f ? C("#E9C25A") : C("#3A1218"); float chain = v - 0.2f - (u - 0.5f) * (u - 0.5f) * 3; if (Mathf.Abs(chain) < 0.011f && Mathf.Abs(u - 0.5f) < 0.24f) c = Mathf.Repeat(u * 36, 1) < 0.6f ? C("#F2D277") : C("#7A5420"); }
                    float ruff = In(u, v, 0.5f, 0.455f, 0.2f, 0.07f); if (ruff < 1) { way = Mathf.Atan2(v - 0.455f, u - 0.5f); c = Mix(C("#F4EFE2"), C("#8E8A84"), Mathf.Abs(Mathf.Sin(way * 13)) * 0.8f + ruff * 0.2f); }
                    if (In(u, v, 0.5f, 0.69f, 0.145f, 0.17f) < 1) { way = 1.57f; c = C("#2A1A12"); } float f = In(u, v, 0.5f, 0.615f, 0.112f, 0.16f); if (f < 1) { float fx = u - 0.5f, fy = v - 0.615f; way = 1.4f + fx * 6; c = Mix(C("#EBC094"), C("#6E3A26"), 0.22f - fx * 4.6f + f * 0.3f); foreach (float e in new[] { -0.043f, 0.043f }) { if (In(fx, fy, e, 0.03f, 0.022f, 0.0095f) < 1) c = C("#E9DFD0"); if (In(fx, fy, e + 0.004f, 0.03f, 0.009f, 0.0095f) < 1) c = C("#1C1410"); if (Mathf.Abs(fx - e) < 0.03f && Mathf.Abs(fy - 0.058f + Mathf.Abs(fx - e) * 0.25f) < 0.006f) c = C("#2A1A12"); } if (Mathf.Abs(fx - 0.01f) < 0.008f && fy < 0.03f && fy > -0.035f) c = Mix(c, C("#8E5236"), 0.7f); if (Mathf.Abs(fy + 0.052f + Mathf.Abs(fx) * -0.25f) < 0.009f && Mathf.Abs(fx) < 0.05f) c = C("#2A1A12"); if (In(fx, fy, 0, -0.075f, 0.024f, 0.007f) < 1) c = C("#A54A40"); if (In(fx, fy, 0, -0.125f, 0.026f, 0.04f) < 1) { way = 1.57f; c = C("#3A2416"); } }
                    if (In(u, v, 0.49f, 0.8f, 0.2f, 0.055f, 0.12f) < 1) { way = 0.12f; c = Mix(C("#7A1F28"), C("#2E0C12"), (0.82f - v) * 9); } if (v > 0.8f && In(u, v, 0.67f, 0.86f, 0.1f, 0.035f, 0.75f) < 1) { way = 0.75f; c = Mix(C("#F2EBDC"), C("#A9A298"), N(u * 40, v * 12)); }
                    return c;
                }
                default:
                {
                    way = 0.2f; c = v > 0.44f ? Mix(C("#3E5560"), C("#22323C"), N(u * 4, v * 5) + (v - 0.6f)) : Mix(C("#E4DCC8"), C("#A99C86"), Mathf.Abs(Mathf.Sin(u * 9 + v * 14)) * 0.6f); float shade = In(u, v, 0.55f, 0.2f, 0.42f, 0.09f); if (shade < 1) c = Mix(c, C("#5E5648"), 0.6f);
                    float plate = In(u, v, 0.5f, 0.27f, 0.39f, 0.105f); if (plate < 1) { way = Mathf.Atan2(v - 0.27f, u - 0.5f) + 1.57f; c = plate > 0.9f ? C("#F4F1E6") : plate > 0.62f ? Mathf.Sin(way * 14) > 0 ? C("#2F63A8") : C("#DCE6EC") : C("#C9D6DC"); }
                    foreach (var (x, y, s, t) in new[] { (0.34f, 0.37f, 0.12f, 0.5f), (0.66f, 0.36f, 0.125f, -0.4f), (0.5f, 0.33f, 0.13f, 0.1f), (0.5f, 0.52f, 0.12f, 1.0f) }) { float d = In(u, v, x, y, s * 1.18f, s * 0.92f, t); float nub = In(u, v, x + Mathf.Cos(t) * s * 1.2f, y + Mathf.Sin(t) * s * 1.2f, s * 0.22f, s * 0.2f); if (d > 1 && nub > 1) continue; way = t + 1.4f + (u - x) * 5; c = Mix(C("#FCE35A"), C("#B9821A"), 0.35f - (v - y) / s * 0.4f + (u - x) / s * 0.42f + N(u * 60, v * 60) * 0.25f - 0.1f); if (In(u, v, x - s * 0.35f, y + s * 0.38f, s * 0.2f, s * 0.13f, 0.4f) < 1) c = C("#FFF8CE"); }
                    foreach (var (x, y, t) in new[] { (0.4f, 0.68f, 2.3f), (0.62f, 0.66f, 0.7f), (0.52f, 0.72f, 1.4f) }) { float l = In(u, v, x, y, 0.105f, 0.034f, t); if (l < 1) { way = t; c = Mix(C("#6E9A3E"), C("#23451F"), 0.35f + l * 0.4f); } } if (u > 0.76f && u < 0.94f && Mathf.Abs(v - 0.16f - (u - 0.85f) * 0.5f) < 0.012f) { way = 0.46f; c = u > 0.86f ? C("#3A2418") : C("#D7DDE0"); }
                    return c;
                }
            }
        }

        /// The picture as a material. The first time, it gets painted: about a tenth of a second on a phone, so ask for one a frame.
        public static Material Get(int n)
        {
            if (mats[n] != null && done[n] != null) return mats[n]; bool wide = n == 1 || n == 3 || n == 4 || n == 6; int W = wide ? 320 : 256, H = wide ? 256 : 320; var px = new Color[W * H]; var rng = new System.Random(n * 7919 + 5); float R() => (float)rng.NextDouble();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = Scene(n, (x + 0.5f) / W, (y + 0.5f) / H, out _) * 0.82f;
            // Three passes: a broad brush, a middling one, and a small one for the last word.
            foreach (var (count, half, thick) in new[] { (900, 13f, 4.2f), (3200, 7.5f, 2.3f), (7500, 4f, 1.15f) })
                for (int i = 0; i < count; i++)
                {
                    float cx = R() * W, cy = R() * H; var c = Scene(n, cx / W, cy / H, out float way); float light = 0.9f + R() * 0.2f; c = new Color(c.r * light, c.g * (light + R() * 0.03f), c.b * light); float l = half * (0.7f + R() * 0.6f), t = thick * (0.75f + R() * 0.5f); way += (R() - 0.5f) * 0.35f; float ca = Mathf.Cos(way), sa = Mathf.Sin(way); int reach = Mathf.CeilToInt(l + 1);
                    for (int y = Mathf.Max(0, (int)cy - reach); y <= Mathf.Min(H - 1, (int)cy + reach); y++) for (int x = Mathf.Max(0, (int)cx - reach); x <= Mathf.Min(W - 1, (int)cx + reach); x++)
                    {
                        float dx = x - cx, dy = y - cy, a = dx * ca + dy * sa, b = dy * ca - dx * sa; if (a < -l || a > l) continue; float w = t * (1 - 0.35f * a * a / (l * l)); if (b < -w || b > w) continue;
                        // Bristles, and a ridge of paint along one edge.
                        float hair = 0.93f + 0.14f * Mathf.PerlinNoise(b * 1.9f + i * 3.1f, a * 0.12f), ridge = b > w * 0.55f ? 1.1f : b < -w * 0.6f ? 0.9f : 1; px[y * W + x] = Color.Lerp(px[y * W + x], c * hair * ridge, 0.86f);
                    }
                }
            for (int i = 0; i < px.Length; i++) px[i].a = 1; var tex = new Texture2D(W, H, TextureFormat.RGB24, true) { name = Titles[n], wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; tex.SetPixels(px); tex.Apply(true, true); done[n] = tex;
            var m = new Material(Surf.Get("plaster", "#FFFFFF") ?? Shapes.Mat(Color.white, 0.3f)) { name = Titles[n] }; m.SetTexture("_BaseMap", tex); m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); m.color = Color.white; m.SetTextureScale("_BaseMap", Vector2.one); m.SetFloat("_Smoothness", 0.35f); return mats[n] = m;
        }
    }
}
