using UnityEngine;

namespace PocketPet
{
    /// Rooftop furniture (parasols, pergolas, the fire pit and its bench, strings of lights, the viewer), parcel shelves and the lectern.
    public partial class Town
    {
        public static partial class Fit
        {
            /// A canvas parasol on a teak pole, with ribs under the canopy and a stone foot.
            static void Parasol(Pen p, float w, float h, float d, int seed)
            {
                var teak = Sf("timber", "#A9764A"); var canvas = Cloth(seed % 2 == 0 ? "#F1ECE0" : Look.Accent); var hem = Cloth("#D9CFBC"); float r = w / 2, rim = h * 0.8f, crown = h - 0.08f; const int n = 8;
                p.K.Cyl(Sf("concrete", "#B9B3A8"), p.P(0, 0, 0), 0.27f, 0.08f, 28, true, 0.5f, 0.25f); p.Tube(Steel, V(0, 0.08f, 0), V(0, 0.34f, 0), 0.032f, 14); p.Tube(teak, V(0, 0.1f, 0), V(0, h - 0.04f, 0), 0.024f, 14); Globe(p.K, teak, p.P(0, h, 0), 0.034f);
                Vector3 At(int i, float t) { float a = (i + 0.5f) * Mathf.PI * 2 / n; return V(Mathf.Cos(a) * r * t, Mathf.Lerp(crown, rim, t) + Mathf.Sin(t * Mathf.PI) * 0.05f, Mathf.Sin(a) * r * t); }
                for (int i = 0; i < n; i++)
                {
                    for (int s = 0; s < 4; s++)
                    {
                        float t0 = s / 4f, t1 = (s + 1) / 4f; Vector3 a = At(i, t0), b = At(i, t1), c = At(i + 1, t1), e = At(i + 1, t0);
                        p.K.Quad(canvas, p.P(a.x, a.y, a.z), p.P(e.x, e.y, e.z), p.P(c.x, c.y, c.z), p.P(b.x, b.y, b.z), V(0, 0, 0), V(0.4f, 0, 0), V(0.4f, 0.3f, 0), V(0, 0.3f, 0));
                        p.K.Quad(hem, p.P(a.x, a.y - 0.006f, a.z), p.P(b.x, b.y - 0.006f, b.z), p.P(c.x, c.y - 0.006f, c.z), p.P(e.x, e.y - 0.006f, e.z), V(0, 0, 0), V(0.4f, 0, 0), V(0.4f, 0.3f, 0), V(0, 0.3f, 0));
                        p.Tube(teak, At(i, t0) - V(0, 0.016f, 0), At(i, t1) - V(0, 0.016f, 0), 0.009f, 6);
                    }
                    Vector3 f = At(i, 1), g = At(i + 1, 1); var down = V(0, 0.13f, 0);
                    p.K.Quad(canvas, p.P(f.x, f.y, f.z), p.P(g.x, g.y, g.z), p.P(g.x, g.y - down.y, g.z), p.P(f.x, f.y - down.y, f.z), V(0, 0, 0), V(0.4f, 0, 0), V(0.4f, 0.1f, 0), V(0, 0.1f, 0)); p.K.Quad(canvas, p.P(g.x, g.y, g.z), p.P(f.x, f.y, f.z), p.P(f.x, f.y - down.y, f.z), p.P(g.x, g.y - down.y, g.z), V(0, 0, 0), V(0.4f, 0, 0), V(0.4f, 0.1f, 0), V(0, 0.1f, 0));
                    p.Tube(teak, V(0, h * 0.66f, 0), At(i, 0.55f) - V(0, 0.02f, 0), 0.008f, 6);
                }
                p.Cyl(teak, 0, h * 0.64f, 0, 0.045f, 0.06f, 16);
            }

            /// A timber pergola: four posts on steel shoes, twin beams, slats across the top and strips of light under them.
            static void Pergola(Pen p, float w, float h, float d, int seed)
            {
                var wood = Sf("timber", "#7A5536"); var lit = Glow("#FFE2B4"); const float s = 0.13f;
                foreach (int e in new[] { -1, 1 })
                {
                    foreach (int f in new[] { -1, 1 })
                    {
                        float x = e * (w / 2 - 0.16f), z = f * (d / 2 - 0.16f); p.Box(Dark, x, 0.05f, z, s + 0.03f, 0.1f, s + 0.03f); p.Box(wood, x, h / 2, z, s, h - 0.1f, s);
                        p.Tube(wood, V(x, h - 0.62f, z), V(x - e * 0.42f, h - 0.2f, z), 0.034f, 8);
                    }
                    foreach (int g in new[] { -1, 1 }) p.Box(wood, 0, h - 0.13f, e * (d / 2 - 0.16f) + g * 0.085f, w, 0.18f, 0.045f, true);
                    p.Box(lit, 0, h - 0.232f, e * (d / 2 - 0.16f), w - 0.5f, 0.012f, 0.03f, true);
                }
                int n = Mathf.RoundToInt(w / 0.2f); for (int i = 0; i <= n; i++) p.Box(wood, -w / 2 + 0.03f + (w - 0.06f) * i / n, h + 0.02f, 0, 0.04f, 0.13f, d + 0.2f, true);
            }

            /// A round fire bowl of dark stone: lava rock, a ring burner and flames.
            static void FirePit(Pen p, float w, float h, float d, int seed)
            {
                var stone = Sf("concrete", "#4B4A4C"); var cap = Sf("slabs", "#8D8780"); var lava = Pt("#241F1E", 0.15f); float r = w / 2, inner = r * 0.62f; const int n = 28;
                p.K.Cyl(stone, p.P(0, 0.05f, 0), r * 0.9f, h - 0.1f, 40, false, 0.5f, r * 0.96f); p.Cyl(Dark, 0, 0, 0, r * 0.84f, 0.05f, 36);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, b = (i + 0.94f) * Mathf.PI * 2 / n; Vector3 C(float t, float q, float y) => p.P(Mathf.Cos(t) * q, y, Mathf.Sin(t) * q);
                    p.K.Quad(cap, C(a, inner, h), C(b, inner, h), C(b, r, h), C(a, r, h), V(0, 0, 0), V(0.2f, 0, 0), V(0.2f, 0.2f, 0), V(0, 0.2f, 0)); p.K.Quad(cap, C(a, r, h), C(b, r, h), C(b, r, h - 0.06f), C(a, r, h - 0.06f), V(0, 0, 0), V(0.2f, 0, 0), V(0.2f, 0.05f, 0), V(0, 0.05f, 0));
                    p.K.Quad(stone, C(b, inner, h), C(a, inner, h), C(a, inner, h - 0.12f), C(b, inner, h - 0.12f), V(0, 0, 0), V(0.2f, 0, 0), V(0.2f, 0.05f, 0), V(0, 0.05f, 0));
                }
                p.Cyl(lava, 0, h - 0.13f, 0, inner, 0.02f, 32);
                for (int i = 0; i < 46; i++) { float a = i * 2.4f + seed, q = inner * 0.93f * Mathf.Sqrt((i + 0.5f) / 46f); Globe(p.K, i % 5 == 0 ? Glow("#C2381A") : lava, p.P(Mathf.Cos(a) * q, h - 0.1f, Mathf.Sin(a) * q), 0.032f + i % 4 * 0.007f); }
                for (int i = 0; i < 17; i++)
                {
                    float a = i * 2.4f, q = inner * 0.66f * Mathf.Sqrt(i / 17f), t = 0.17f + 0.23f * (1 - q / inner) + i % 3 * 0.04f, x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; var lean = V(Mathf.Sin(i * 1.7f) * 0.05f, 0, Mathf.Cos(i * 2.3f) * 0.05f);
                    Flame(p, i % 3 == 0 ? "#FFC24A" : i % 3 == 1 ? "#FF8A2B" : "#FF6A1C", V(x, h - 0.09f, z), lean, 0.045f, t);
                }
            }

            /// One tongue of fire: narrow at the foot, full a third of the way up, drawn out to a point.
            static void Flame(Pen p, string hex, Vector3 foot, Vector3 lean, float r, float h)
            {
                var m = Glow(hex); float[] at = { 0, 0.16f, 0.34f, 0.56f, 0.78f, 1 }, wide = { 0.45f, 0.95f, 1, 0.62f, 0.26f, 0.01f };
                for (int i = 0; i < 5; i++) for (int s = 0; s < 6; s++)
                {
                    Vector3 C(int k, int q) { float a = q * Mathf.PI / 3; var c = foot + lean * at[k] * at[k] + V(Mathf.Cos(a) * r * wide[k], h * at[k], Mathf.Sin(a) * r * wide[k]); return p.P(c.x, c.y, c.z); }
                    p.K.Quad(m, C(i, s), C(i + 1, s), C(i + 1, s + 1), C(i, s + 1), V(0, 0, 0), V(0, 1, 0), V(1, 1, 0), V(1, 0, 0));
                }
            }

            /// A curved stone bench with cushions that goes part of the way round the fire. w is across the outside; the opening is at the front.
            static void FireBench(Pen p, float w, float h, float d, int seed)
            {
                var stone = Sf("concrete", "#8D8780"); var pad = Cloth("#E9E1D2"); var back = Cloth(Look.Accent); float outer = w / 2, inner = outer - d; const int n = 24; const float from = 15, to = 165;
                Vector3 C(float deg, float q, float y) { float a = deg * Mathf.Deg2Rad; return p.P(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); }
                void Ring(Material m, float a, float b, float q0, float q1, float y0, float y1)
                {
                    Vector3 u0 = V(0, 0, 0), u1 = V(0.2f, 0, 0), u2 = V(0.2f, 0.2f, 0), u3 = V(0, 0.2f, 0);
                    p.K.Quad(m, C(a, q0, y1), C(b, q0, y1), C(b, q1, y1), C(a, q1, y1), u0, u1, u2, u3); p.K.Quad(m, C(a, q1, y1), C(b, q1, y1), C(b, q1, y0), C(a, q1, y0), u0, u1, u2, u3); p.K.Quad(m, C(b, q0, y1), C(a, q0, y1), C(a, q0, y0), C(b, q0, y0), u0, u1, u2, u3);
                }
                void End(Material m, float a, bool first, float q0, float q1, float y0, float y1) { Vector3 a0 = C(a, q0, y0), a1 = C(a, q0, y1), b1 = C(a, q1, y1), b0 = C(a, q1, y0); if (first) p.K.Quad(m, a0, a1, b1, b0, V(0, 0, 0), V(0, 0.2f, 0), V(0.2f, 0.2f, 0), V(0.2f, 0, 0)); else p.K.Quad(m, b0, b1, a1, a0, V(0, 0, 0), V(0, 0.2f, 0), V(0.2f, 0.2f, 0), V(0.2f, 0, 0)); }
                float step = (to - from) / n; for (int i = 0; i < n; i++) { float a = from + i * step; Ring(stone, a, a + step, inner, outer, 0, h * 0.45f); Ring(stone, a, a + step, outer - 0.12f, outer, 0, h); }
                foreach (bool f in new[] { true, false }) { End(stone, f ? from : to, f, inner, outer, 0, h * 0.45f); End(stone, f ? from : to, f, outer - 0.12f, outer, 0, h); }
                const int pads = 5; for (int i = 0; i < pads; i++)
                {
                    float a = from + (to - from) * i / pads + 0.7f, b = from + (to - from) * (i + 1) / pads - 0.7f; for (int s = 0; s < 6; s++) { float q = a + (b - a) * s / 6, t = a + (b - a) * (s + 1) / 6; Ring(pad, q, t, inner + 0.02f, outer - 0.14f, h * 0.45f, h * 0.45f + 0.09f); }
                    End(pad, a, true, inner + 0.02f, outer - 0.14f, h * 0.45f, h * 0.45f + 0.09f); End(pad, b, false, inner + 0.02f, outer - 0.14f, h * 0.45f, h * 0.45f + 0.09f);
                    float mid = (i % 2 == 0 ? a + 7 : b - 7) * Mathf.Deg2Rad, rr = outer - 0.22f; var g = new Pen(p.K, 0, 0) { At = p.P(Mathf.Cos(mid) * rr, h * 0.45f + 0.28f, Mathf.Sin(mid) * rr), Turn = p.Turn * Quaternion.Euler(0, 90 - mid * Mathf.Rad2Deg, 0) * Quaternion.Euler(14, 0, 0) }; Soft(g, i % 2 == 0 ? back : pad, 0, 0, 0, 0.42f, 0.36f, 0.12f, 0.05f);
                }
            }

            /// Two posts and a line of bulbs hanging between them.
            static void StringLights(Pen p, float w, float h, float d, int seed)
            {
                var bulb = Glow("#FFE0A6"); foreach (int e in new[] { -1, 1 }) { p.Cyl(Dark, e * w / 2, 0, 0, 0.13f, 0.03f, 22); p.Tube(Dark, V(e * w / 2, 0.02f, 0), V(e * w / 2, h, 0), 0.026f, 12); Globe(p.K, Dark, p.P(e * w / 2, h + 0.02f, 0), 0.036f); }
                int n = Mathf.RoundToInt(w / 0.55f); Vector3 At(float t) => V((t - 0.5f) * w, h - 0.03f - (1 - (2 * t - 1) * (2 * t - 1)) * w * 0.055f, 0);
                for (int i = 0; i < n; i++) { p.Tube(Dark, At(i / (float)n), At((i + 1f) / n), 0.006f, 5); if (i == 0) continue; var b = At(i / (float)n); p.Tube(Dark, b, b - V(0, 0.06f, 0), 0.014f, 8); Globe(p.K, bulb, p.P(b.x, b.y - 0.09f, b.z), 0.036f); }
            }

            /// The heavy viewer on a post that you look at the city through. You look out of the back.
            static void ViewScope(Pen p, float w, float h, float d, int seed)
            {
                var g = Pt("#5F6B70", 0.55f); p.K.Cyl(g, p.P(0, 0, 0), 0.19f, 0.05f, 26, true, 0.5f, 0.17f); p.K.Cyl(g, p.P(0, 0.05f, 0), 0.075f, h * 0.68f, 20, false, 0.5f, 0.055f); p.Tube(Nickel, V(-0.07f, h * 0.74f, 0), V(0.07f, h * 0.74f, 0), 0.05f, 18);
                var head = Lean(p, 0, h * 0.87f, 0, 0, -4); Soft(head, g, 0, 0, 0, w * 0.86f, 0.23f, d * 0.62f, 0.06f);
                foreach (int e in new[] { -1, 1 }) { head.Tube(g, V(e * 0.085f, 0.01f, d * 0.2f), V(e * 0.085f, 0.01f, d * 0.5f), 0.07f, 20); head.Tube(Pt("#1A2A38", 0.95f), V(e * 0.085f, 0.01f, d * 0.4f), V(e * 0.085f, 0.01f, d * 0.502f), 0.055f, 18); head.Tube(Dark, V(e * 0.045f, 0.03f, -d * 0.25f), V(e * 0.045f, 0.03f, -d * 0.44f), 0.026f, 14); head.Tube(Nickel, V(e * w * 0.42f, -0.04f, 0), V(e * w * 0.5f, -0.04f, -0.06f), 0.014f, 8); }
                head.Box(Brass, 0, -0.07f, -d * 0.315f, 0.1f, 0.05f, 0.012f);
            }

            /// A white plastic laundry basket, slotted sides, heaped with folded and crumpled clothes.
            static void ClothesBasket(Pen p, float w, float h, float d, int seed)
            {
                var m = Pt("#DDE3E6", 0.4f); foreach (float y in new[] { 0.03f, h * 0.4f, h * 0.72f }) { float o = y / h * 0.03f; foreach (int e in new[] { -1, 1 }) { p.Box(m, 0, y, e * (d / 2 - 0.04f + o), w - 0.06f + o * 2, 0.05f, 0.014f); p.Box(m, e * (w / 2 - 0.04f + o), y, 0, 0.014f, 0.05f, d - 0.06f + o * 2); } }
                p.Box(m, 0, 0.012f, 0, w - 0.09f, 0.024f, d - 0.09f); foreach (int e in new[] { -1, 1 }) for (int i = -3; i <= 3; i++) { p.Box(m, i * (w - 0.1f) / 6, h * 0.38f, e * (d / 2 - 0.03f), 0.022f, h * 0.72f, 0.012f); p.Box(m, e * (w / 2 - 0.03f), h * 0.38f, i * (d - 0.1f) / 6, 0.012f, h * 0.72f, 0.022f); }
                string[] dye = { "#3E5C86", "#C9534A", "#E4DFD3", "#6E8F72", "#D8A648", "#7B6A93" }; Soft(p, Cloth(dye[seed % 6]), 0, h * 0.36f, 0, w - 0.12f, h * 0.62f, d - 0.12f, 0.05f);
                for (int i = 0; i < 7; i++) { float a = i * 2.4f + seed, r = Mathf.Sqrt(i / 7f) * 0.3f; Soft(p, Cloth(dye[(i + seed + 1) % 6]), Mathf.Cos(a) * w * r, h * (0.7f + 0.045f * (6 - i)), Mathf.Sin(a) * d * r, w * 0.36f, 0.07f, d * 0.32f, 0.03f); }
            }

            /// Steel shelving loaded with parcels, padded mailers and a few plastic crates.
            static void ParcelShelf(Pen p, float w, float h, float d, int seed)
            {
                var steel = Pt("#4F6478", 0.5f); var deck = Sf("timber", "#B99468"); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(steel, e * (w / 2 - 0.02f), h / 2, f * (d / 2 - 0.02f), 0.04f, h, 0.04f);
                string[] card = { "#C99A63", "#B98A55", "#D6AE7A", "#E9E4D8", "#3E6FA3" }; const int rows = 4; for (int r = 0; r < rows; r++)
                {
                    float y = 0.12f + r * (h - 0.2f) / rows; p.Box(deck, 0, y, 0, w - 0.05f, 0.025f, d - 0.03f, true); foreach (int f in new[] { -1, 1 }) p.Box(steel, 0, y - 0.02f, f * (d / 2 - 0.015f), w - 0.06f, 0.06f, 0.025f, true);
                    float x = -w / 2 + 0.07f; for (int i = 0; x < w / 2 - 0.2f; i++)
                    {
                        int k = Mathf.Abs(seed * 7 + r * 11 + i * 5); float bw = 0.2f + k % 4 * 0.06f, bh = 0.14f + k % 5 * 0.045f, bd = d * (0.55f + k % 3 * 0.12f); if (x + bw > w / 2 - 0.05f) break; if (k % 9 == 4) { x += bw * 0.6f; continue; }
                        var m = Pt(card[k % 5], 0.1f); float c = x + bw / 2, z = -d / 2 + 0.05f + bd / 2 + k % 3 * 0.02f, y0 = y + 0.0125f; p.Box(m, c, y0 + bh / 2, z, bw - 0.01f, bh, bd);
                        if (k % 5 < 3) p.Box(Pt("#E7D3A8", 0.4f), c, y0 + bh / 2, z, 0.045f, bh + 0.003f, bd + 0.003f); p.Box(Pt("#FBFAF5", 0.15f), c + bw * 0.2f, y0 + bh * 0.52f, z - bd / 2 - 0.003f, bw * 0.38f, bh * 0.42f, 0.003f); p.Box(Dark, c + bw * 0.2f, y0 + bh * 0.44f, z - bd / 2 - 0.005f, bw * 0.28f, bh * 0.1f, 0.002f);
                        if (k % 4 == 1 && bh < 0.24f) p.Box(Pt(card[(k + 2) % 5], 0.1f), c, y0 + bh + 0.055f, z, bw * 0.8f, 0.11f, bd * 0.8f); x += bw + 0.012f;
                    }
                }
            }

            /// A lectern with a sloped top, a reading lamp and a microphone. The speaker stands behind it.
            static void Lectern(Pen p, float w, float h, float d, int seed)
            {
                var wood = Sf("timber", "#6B4A33"); var dark = Sf("timber", "#3E2B20"); p.Box(dark, 0, 0.04f, 0, w, 0.08f, d); p.Box(wood, 0, h * 0.45f, 0, w * 0.82f, h * 0.82f, d * 0.7f); for (int i = 0; i < 7; i++) p.Box(dark, (i - 3) * w * 0.115f, h * 0.45f, -d * 0.36f, 0.03f, h * 0.76f, 0.02f);
                p.Box(Brass, 0, h * 0.66f, -d * 0.385f, 0.24f, 0.24f, 0.012f); var top = Lean(p, 0, h * 0.92f, 0, 0, -14); top.Box(wood, 0, 0, 0, w, 0.04f, d, true); top.Box(dark, 0, 0.03f, d * 0.46f, w * 0.9f, 0.03f, 0.03f); foreach (int e in new[] { -1, 1 }) top.Box(White, e * 0.12f, 0.024f, 0.02f, 0.21f, 0.005f, 0.29f);
                p.Tube(Dark, V(w * 0.3f, h * 0.9f, -d * 0.3f), V(w * 0.2f, h * 1.18f, -d * 0.1f), 0.008f, 7); p.Tube(Dark, V(w * 0.2f, h * 1.18f, -d * 0.1f), V(w * 0.16f, h * 1.2f, 0.02f), 0.02f, 12);
            }
        }
    }
}
