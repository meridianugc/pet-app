using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Trade gear: what a kitchen, a garage, a clinic, a police station or a pharmacy works with.
    /// Same rules as Fittings: front toward local -z, foot at the origin, made to the size it's given.
    public partial class Town
    {
        public static partial class Fit
        {
            static Pen At(Pen p, float x, float y, float z, float yaw = 0) => new Pen(p.K, 0, 0) { At = p.P(x, y, z), Turn = p.Turn * Quaternion.Euler(0, yaw, 0) };
            static Pen Lean(Pen p, float x, float y, float z, float roll, float pitch = 0) => new Pen(p.K, 0, 0) { At = p.P(x, y, z), Turn = p.Turn * Quaternion.Euler(pitch, 0, roll) };
            static void Caster(Pen p, float x, float z, float r = 0.04f) { p.Tube(Dark, V(x - 0.014f, r, z), V(x + 0.014f, r, z), r, 12); p.Box(Nickel, x, r * 1.9f, z, 0.04f, r * 0.7f, 0.04f, true); }
            static void Word(Pen p, float x, float y, float z, float w, string hex) { var m = Pt(hex, 0.3f); p.Box(m, x, y, z, w, w * 0.12f, 0.002f, true); p.Box(m, x - w * 0.1f, y - w * 0.22f, z, w * 0.8f, w * 0.07f, 0.002f, true); }

            // ---------- Kitchens ----------

            /// The pass: a steel gantry over a counter, plates up top and heat lamps hanging over the food.
            static void PassShelf(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(Steel, V(e * (w / 2 - 0.06f), 0, f * (d / 2 - 0.05f)), V(e * (w / 2 - 0.06f), h, f * (d / 2 - 0.05f)), 0.016f, 10);
                p.Box(Steel, 0, h - 0.015f, 0, w, 0.03f, d, true); p.Box(Steel, 0, h - 0.045f, -d / 2 + 0.01f, w, 0.05f, 0.012f, true); p.Box(Steel, 0, h - 0.045f, d / 2 - 0.01f, w, 0.05f, 0.012f, true);
                int n = Mathf.RoundToInt(w / 0.62f); for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n; p.Tube(Dark, V(x, h - 0.03f, 0), V(x, h - 0.2f, 0), 0.006f, 6); p.K.Cyl(Pt("#B8683A", 0.8f), p.P(x, h - 0.33f, 0), 0.085f, 0.14f, 18, false, 0.5f, 0.028f); Under(p.K, Pt("#F2D9B0", 0.5f), p.P(x, h - 0.33f, 0), 0.083f, 0.026f, 0.135f); p.K.Dome(Glow("#FFB25A"), p.P(x, h - 0.32f, 0), 0.035f, 0.05f, 10, 3); }
                for (int s = 0; s < 6; s++) { float x = -w / 2 + 0.3f + s * (w - 0.6f) / 5; int c = 5 + (s * 7 + seed) % 6; if (s % 3 == 2) for (int b = 0; b < 4; b++) p.Cyl(White, x, h + b * 0.03f, 0, 0.055f, 0.055f, 16, 0.095f); else for (int b = 0; b < c; b++) p.Cyl(White, x, h + b * 0.014f, 0, 0.08f, 0.012f, 20, 0.14f); }
                // Tickets clipped along the front edge.
                p.Tube(Nickel, V(-w / 2 + 0.1f, h - 0.075f, -d / 2 - 0.006f), V(w / 2 - 0.1f, h - 0.075f, -d / 2 - 0.006f), 0.006f, 6); for (int i = 0; i < 6; i++) { float x = -w * 0.38f + i * 0.17f + (i > 2 ? w * 0.24f : 0); p.Box(Pt(i % 3 == 1 ? "#F7E9A0" : "#FBFAF5", 0.1f), x, h - 0.16f, -d / 2 - 0.012f, 0.085f, 0.16f + (i % 3) * 0.03f, 0.002f, true); for (int l = 0; l < 4; l++) p.Box(Pt("#5A5A60", 0.1f), x - 0.006f, h - 0.11f - l * 0.024f, -d / 2 - 0.0135f, 0.05f - (l % 2) * 0.014f, 0.006f, 0.001f, true); }
            }

            /// Pots and pans hanging from a rail on two chains.
            static void PotRack(Pen p, float w, float h, float d, int seed)
            {
                foreach (int e in new[] { -1, 1 }) p.Tube(Dark, V(e * w * 0.4f, h, 0), V(e * w * 0.4f, h * 0.55f, 0), 0.006f, 5);
                foreach (int f in new[] { -1, 1 }) p.Tube(Dark, V(-w / 2, h * 0.55f, f * 0.13f), V(w / 2, h * 0.55f, f * 0.13f), 0.011f, 8); foreach (int e in new[] { -1, 0, 1 }) p.Tube(Dark, V(e * w * 0.48f, h * 0.55f, -0.13f), V(e * w * 0.48f, h * 0.55f, 0.13f), 0.009f, 8);
                int n = Mathf.RoundToInt(w / 0.27f); var copper = Pt("#B8683A", 0.85f); var iron = Pt("#2A2B2E", 0.45f);
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f) / n, y = h * 0.55f, z = (i % 2 == 0 ? -1 : 1) * 0.13f, r = 0.085f + ((i * 3 + seed) % 4) * 0.014f; var m = i % 3 == 0 ? copper : i % 3 == 1 ? iron : Steel;
                    p.Tube(Nickel, V(x, y, z), V(x, y - 0.05f, z), 0.004f, 5); p.Box(m, x, y - 0.14f, z, 0.02f, 0.2f, 0.008f, true); float deep = i % 2 == 0 ? 0.045f : 0.1f; p.Tube(m, V(x, y - 0.24f - r, z - deep / 2), V(x, y - 0.24f - r, z + deep / 2), r, 20); p.Tube(i % 3 == 0 ? Steel : Pt("#1B1C1F", 0.3f), V(x, y - 0.24f - r, z - deep / 2 - 0.002f), V(x, y - 0.24f - r, z - deep / 2), r * 0.92f, 20);
                }
            }

            /// Knives on a magnetic strip, ladles and whisks on hooks. Hangs on a wall at z = 0 behind it.
            static void KnifeStrip(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Paintish(Look.Wood), 0, h - 0.03f, -0.012f, w, 0.05f, 0.024f, true); int n = Mathf.RoundToInt(w / 0.105f);
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f) / n, z = -0.03f;
                    if (i < n * 0.55f) { float len = 0.13f + ((i * 5 + seed) % 4) * 0.03f; p.Box(Steel, x, h - 0.05f + len * 0.25f, z, 0.026f + (i % 3) * 0.008f, len, 0.003f, true); p.Box(Dark, x, h - 0.05f - len * 0.25f - 0.05f, z, 0.022f, 0.1f, 0.016f, true); foreach (int e in new[] { -1, 1 }) p.Box(Nickel, x, h - 0.05f - len * 0.25f - 0.05f + e * 0.025f, z - 0.009f, 0.007f, 0.007f, 0.002f); }
                    else { p.Tube(Steel, V(x, h - 0.05f, z), V(x, h - 0.3f, z), 0.005f, 6); if (i % 2 == 0) Globe(p.K, Steel, p.P(x, h - 0.33f, z - 0.01f), 0.035f); else for (int q = 0; q < 3; q++) p.Tube(Steel, V(x - 0.02f + q * 0.02f, h - 0.3f, z), V(x - 0.03f + q * 0.03f, h - 0.4f, z), 0.0025f, 4); }
                }
            }

            /// Someone's halfway through the vegetables.
            static void ChopBoard(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Sf("timber", "#C9A06A"), 0, 0.016f, 0, w, 0.032f, d, 0.01f); var q = At(p, w * 0.28f, 0.034f, 0, 24); q.Box(Steel, 0, 0.004f, 0.04f, 0.036f, 0.003f, 0.2f, true); q.Box(Dark, 0, 0.008f, -0.11f, 0.024f, 0.018f, 0.11f, true);
                var car = Pt("#E07A2A", 0.4f); for (int i = 0; i < 7; i++) p.Tube(car, V(-w * 0.36f + i * 0.026f, 0.05f, 0.05f), V(-w * 0.36f + i * 0.026f + 0.01f, 0.05f, 0.05f), 0.019f - i * 0.0008f, 12); Taper(p, car, V(-w * 0.36f + 0.2f, 0.05f, 0.05f), V(-w * 0.36f + 0.34f, 0.042f, 0.06f), 0.018f, 12, 0.006f);
                var tom = Pt("#C8352A", 0.7f); foreach (int i in new[] { 0, 1, 2 }) { Globe(p.K, tom, p.P(-w * 0.32f + i * 0.075f, 0.066f, -d * 0.28f), 0.034f); p.Box(Pt("#4F7F3A", 0.2f), -w * 0.32f + i * 0.075f, 0.101f, -d * 0.28f, 0.03f, 0.004f, 0.008f, true); }
                for (int i = 0; i < 14; i++) p.K.Dome(Pt(i % 2 == 0 ? "#5E8F3E" : "#7FAE55", 0.15f), p.P(0.02f + (i * 7 % 5) * 0.022f, 0.032f, -0.04f + (i * 3 % 7) * 0.018f), 0.016f, 0.018f, 6, 2);
            }

            static void PlateStack(Pen p, float w, float h, float d, int seed) { int n = Mathf.Max(2, Mathf.RoundToInt(h / 0.014f)); for (int i = 0; i < n; i++) p.Cyl(White, (i * 13 % 5 - 2) * 0.0012f, i * 0.014f, (i * 7 % 5 - 2) * 0.0012f, w * 0.3f, 0.012f, 22, w * 0.5f); }

            /// A deep brick oven with an arched mouth, a fire and pies on the stone.
            static void BrickOven(Pen p, float w, float h, float d, int seed)
            {
                var brick = Sf("brick", "#A2543C"); var stone = Sf("concrete", "#A9A398"); float mw = Mathf.Min(1.3f, w * 0.5f), my = 1.0f, mh = 0.34f;
                p.Box(brick, 0, my / 2 - 0.03f, 0, w, my - 0.06f, d); p.Box(stone, 0, my - 0.03f, -0.03f, w + 0.06f, 0.06f, d + 0.06f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(brick, e * (w / 4 + mw / 4), (my + h) / 2, 0, w / 2 - mw / 2, h - my, d); p.Box(brick, 0, (my + mh + mw / 2 * 0.62f + h) / 2, 0, mw, h - my - mh - mw / 2 * 0.62f, d);
                // The arch: bricks standing round the mouth, and the dark inside with a fire at the back.
                const int n = 13; float rx = mw / 2, ry = mw / 2 * 0.62f; Vector3 Arc(float t, float k) => V(-Mathf.Cos(t) * rx * k, my + mh + Mathf.Sin(t) * ry * k, 0);
                for (int i = 0; i < n; i++) { float a = Mathf.PI * i / n, b = Mathf.PI * (i + 1) / n, m = (a + b) / 2; var c = Arc(m, 1.0f); var q = Lean(p, c.x, c.y, -d / 2 - 0.02f, Mathf.Atan2(c.x, c.y - my - mh + 0.001f) * -Mathf.Rad2Deg); q.Box(Sf("brick", i % 2 == 0 ? "#8A4230" : "#B4664C"), 0, 0.07f, 0, mw * 0.115f, 0.19f, 0.08f, true); Vector3 A = Arc(a, 1), B = Arc(b, 1); Face4(p.K, brick, p.P(A.x, A.y, -d / 2), p.P(B.x, B.y, -d / 2), p.P(B.x, my + mh + ry, -d / 2), p.P(A.x, my + mh + ry, -d / 2), p.Turn * Vector3.back); Face4(p.K, Pt("#3A2A22", 0.1f), p.P(A.x, A.y, -d / 2), p.P(B.x, B.y, -d / 2), p.P(B.x, B.y, d / 2 - 0.1f), p.P(A.x, A.y, d / 2 - 0.1f), p.Turn * -(Arc(m, 1) - V(0, my + mh, 0))); }
                p.Box(Pt("#1C1512", 0.1f), 0, my + mh / 2 + ry / 2, d / 2 - 0.1f, mw, mh + ry, 0.02f); foreach (int e in new[] { -1, 1 }) p.Box(Pt("#3A2A22", 0.1f), e * mw / 2, my + mh / 2, 0, 0.02f, mh, d - 0.2f);
                for (int i = 0; i < 5; i++) p.Tube(Sf("timber", "#4A3222"), V(-mw * 0.34f + i * 0.05f, my + 0.04f + (i % 2) * 0.05f, d * 0.12f), V(-mw * 0.3f + i * 0.04f, my + 0.05f + (i % 2) * 0.05f, d * 0.4f), 0.03f, 8);
                for (int i = 0; i < 9; i++) p.K.Cyl(Glow(i % 3 == 0 ? "#FFD27A" : i % 3 == 1 ? "#FF9A3C" : "#FF6A22"), p.P(-mw * 0.36f + (i * 5 % 9) * 0.035f, my + 0.06f, d * 0.14f + (i % 4) * 0.05f), 0.035f, 0.14f + (i * 7 % 5) * 0.045f, 7, false, 0.5f, 0.002f);
                Pie(p, mw * 0.17f, my + 0.004f, -d * 0.1f, 0.17f, seed); Pie(p, mw * 0.2f, my + 0.004f, d * 0.24f, 0.15f, seed + 1);
                p.Box(stone, 0, h - 0.04f, -0.03f, w + 0.08f, 0.08f, d + 0.08f, true); var peel = Lean(p, w / 2 - 0.16f, 0.0f, -d / 2 - 0.08f, 0, 7); peel.Tube(Sf("timber", "#B58A5A"), V(0, 0.06f, 0), V(0, 1.25f, 0), 0.013f, 8); peel.Box(Steel, 0, 1.42f, 0, 0.28f, 0.34f, 0.006f, true);
            }

            static void Pie(Pen p, float x, float y, float z, float r, int seed) { p.Cyl(Pt("#C98B4A", 0.2f), x, y, z, r, 0.022f, 24, r * 0.97f); p.Cyl(Pt("#B8331F", 0.4f), x, y + 0.021f, z, r * 0.88f, 0.004f, 24); p.Cyl(Pt("#EBC56A", 0.35f), x, y + 0.024f, z, r * 0.8f, 0.003f, 20); for (int i = 0; i < 9; i++) { float a = i * 2.4f + seed, q = r * 0.74f * Mathf.Sqrt((i + 0.5f) / 9); p.Cyl(Pt(i % 4 == 3 ? "#4F8A3C" : "#9C2A1E", 0.4f), x + Mathf.Cos(a) * q, y + 0.026f, z + Mathf.Sin(a) * q, r * 0.1f, 0.004f, 10); } }

            static void PizzaBox(Pen p, float w, float h, float d, int seed) { int n = Mathf.Clamp(Mathf.RoundToInt(h / 0.045f), 1, 5); for (int i = 0; i < n; i++) { var q = At(p, 0, i * 0.046f, 0, i * 7 - 4); q.Box(Pt("#EDE3D0", 0.15f), 0, 0.022f, 0, w, 0.043f, w); q.Box(Pt("#C2362B", 0.2f), 0, 0.0445f, 0, w * 0.6f, 0.001f, w * 0.6f); q.Box(Pt("#EDE3D0", 0.15f), 0, 0.0455f, 0, w * 0.46f, 0.001f, w * 0.46f); } }

            /// A wall menu: three black panels with pictures and prices. Hangs with its back at z = 0.
            static void MenuBoard(Pen p, float w, float h, float d, int seed)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 2.1f)); float pw = w / n;
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2 + pw * (i + 0.5f); p.Box(Dark, x, h / 2, -0.03f, pw - 0.04f, h, 0.06f, true); p.Box(Glow("#2A2624"), x, h / 2, -0.062f, pw - 0.1f, h - 0.06f, 0.002f, true); p.Box(Glow(Look.Accent), x, h - 0.1f, -0.064f, pw - 0.2f, 0.07f, 0.002f, true);
                    for (int r = 0; r < 5; r++) { float y = h - 0.22f - r * (h - 0.3f) / 5; p.Box(Glow("#F4EBDA"), x - pw * 0.24f + (r % 3) * 0.02f, y, -0.064f, pw * 0.28f - (r % 3) * 0.04f, 0.026f, 0.002f, true); p.Box(Glow("#F0B84A"), x - pw * 0.02f, y, -0.064f, 0.1f, 0.026f, 0.002f, true); p.Box(Glow("#8C837A"), x - pw * 0.26f, y - 0.034f, -0.064f, pw * 0.2f, 0.012f, 0.002f, true); }
                    // The picture of the special.
                    float cx = x + pw * 0.28f, cy = h * 0.42f, r0 = Mathf.Min(0.2f, h * 0.24f); Disc(p, Glow("#F4EBDA"), cx, cy, -0.066f, r0, 0.002f); Disc(p, Glow(i % 3 == 0 ? "#C9773A" : i % 3 == 1 ? "#8A5A3A" : "#E0A24A"), cx, cy, -0.068f, r0 * 0.78f, 0.002f); for (int t = 0; t < 7; t++) Disc(p, Glow(t % 3 == 0 ? "#B8331F" : t % 3 == 1 ? "#6E9B45" : "#F2D07A"), cx + Mathf.Cos(t * 2.4f) * r0 * 0.45f, cy + Mathf.Sin(t * 2.4f) * r0 * 0.45f, -0.07f, r0 * 0.14f, 0.002f, 10);
                }
            }

            /// A double fryer with baskets hanging over the oil.
            static void Fryer(Pen p, float w, float h, float d, int seed)
            {
                Soft(p, Steel, 0, h / 2 + 0.03f, 0, w, h - 0.1f, d, 0.015f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Cyl(Dark, e * (w / 2 - 0.07f), 0, f * (d / 2 - 0.07f), 0.022f, 0.08f, 8);
                foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#C98A2A", 0.9f), e * w * 0.24f, h - 0.016f, -0.02f, w * 0.4f, 0.006f, d * 0.62f, true); var q = At(p, e * w * 0.24f, h, -0.02f); foreach (int s in new[] { -1, 1 }) { q.Box(Nickel, s * w * 0.16f, 0.04f, 0, 0.006f, 0.09f, d * 0.46f); q.Box(Nickel, 0, 0.04f, s * d * 0.23f, w * 0.32f, 0.09f, 0.006f); } for (int i = 0; i < 16; i++) q.Box(Pt(i % 2 == 0 ? "#E8B24A" : "#D99A34", 0.3f), (i * 7 % 9 - 4) * w * 0.03f, 0.06f + (i % 3) * 0.012f, (i * 5 % 7 - 3) * d * 0.055f, 0.012f, 0.012f, 0.07f); q.Tube(Dark, V(0, 0.09f, -d * 0.23f), V(0, 0.15f, -d * 0.52f), 0.011f, 7); Handle(p, e * w * 0.24f, h * 0.68f, -d / 2, w * 0.3f); p.Box(Dark, e * w * 0.24f, h * 0.88f, -d / 2 - 0.004f, w * 0.34f, 0.07f, 0.01f, true); p.Tube(Nickel, V(e * w * 0.24f, h * 0.88f, -d / 2), V(e * w * 0.24f, h * 0.88f, -d / 2 - 0.03f), 0.018f, 12); }
                p.Box(Steel, 0, h + 0.13f, d / 2 - 0.02f, w, 0.3f, 0.04f, true);
            }

            // ---------- The garage ----------

            /// A two-post lift: columns with their screw covers, swing arms with rubber pads, cables and the switch box.
            static void CarLift(Pen p, float w, float h, float d, int seed)
            {
                var blue = Pt("#2B5C9E", 0.5f); var yellow = Pt("#E3B52E", 0.45f); float armY = 1.02f;
                foreach (int e in new[] { -1, 1 })
                {
                    float x = e * (w / 2 - 0.16f); p.Box(Steel, x, 0.012f, 0, 0.5f, 0.024f, 0.62f); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) p.Cyl(Dark, x + f * 0.2f, 0.02f, g * 0.26f, 0.018f, 0.03f, 6);
                    p.Box(blue, x + e * 0.12f, h / 2, 0, 0.05f, h, 0.32f); foreach (int g in new[] { -1, 1 }) { p.Box(blue, x, h / 2, g * 0.145f, 0.26f, h, 0.03f); p.Box(blue, x - e * 0.11f, h / 2, g * 0.115f, 0.03f, h, 0.05f); } p.Box(Dark, x + e * 0.085f, h / 2, 0, 0.01f, h - 0.1f, 0.24f); p.Tube(Nickel, V(x, 0.05f, 0), V(x, h - 0.05f, 0), 0.02f, 10); p.Box(blue, x, h + 0.02f, 0, 0.32f, 0.05f, 0.36f, true);
                    p.Box(yellow, x - e * 0.05f, armY, 0, 0.24f, 0.5f, 0.2f, true); for (int s = 0; s < 4; s++) p.Box(s % 2 == 0 ? Dark : yellow, x - e * 0.128f, 0.3f + s * 0.09f, 0, 0.012f, 0.09f, 0.28f);
                    foreach (int g in new[] { -1, 1 }) { Vector3 a = V(x - e * 0.14f, armY - 0.12f, g * 0.1f), b = V(e * 0.62f, armY - 0.12f, g * 0.92f); var mid = (a + b) / 2; var q = At(p, mid.x, mid.y, mid.z, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg); float len = (b - a).magnitude; q.Box(blue, 0, 0, -len * 0.14f, 0.12f, 0.09f, len * 0.72f, true); q.Box(Steel, 0, 0, len * 0.2f, 0.09f, 0.065f, len * 0.6f, true); p.Cyl(Steel, b.x, b.y - 0.03f, b.z, 0.03f, 0.1f, 12); p.Cyl(Dark, b.x, b.y + 0.06f, b.z, 0.065f, 0.035f, 16); }
                }
                p.Box(blue, 0, h + 0.06f, 0, w - 0.1f, 0.08f, 0.14f, true); foreach (int g in new[] { -1, 1 }) p.Tube(Dark, V(-w / 2 + 0.2f, h + 0.11f, g * 0.04f), V(w / 2 - 0.2f, h + 0.11f, g * 0.04f), 0.008f, 6);
                float bx = -(w / 2 - 0.16f); Soft(p, Pt("#D9DBDC", 0.4f), bx, 1.42f, -0.24f, 0.22f, 0.32f, 0.12f, 0.02f); p.Cyl(Pt("#2FA84F", 0.5f), bx - 0.05f, 1.46f, -0.31f, 0.02f, 0.02f, 12); p.Tube(Pt("#2FA84F", 0.5f), V(bx - 0.045f, 1.48f, -0.3f), V(bx - 0.045f, 1.48f, -0.315f), 0.022f, 12); p.Tube(Pt("#C8322B", 0.5f), V(bx + 0.045f, 1.48f, -0.3f), V(bx + 0.045f, 1.48f, -0.32f), 0.026f, 12); p.Tube(Dark, V(bx, 1.35f, -0.3f), V(bx, 1.24f, -0.33f), 0.012f, 7); p.Tube(Dark, V(bx, 1.58f, -0.24f), V(bx, h, -0.1f), 0.01f, 6);
            }

            /// A rolling tool chest: ball-bearing drawers, a top box with its lid up and sockets inside.
            static void ToolChest(Pen p, float w, float h, float d, int seed)
            {
                var red = Pt(Look.Front, 0.65f); float b = h * 0.72f; foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Caster(p, e * (w / 2 - 0.08f), f * (d / 2 - 0.08f), 0.05f);
                Soft(p, red, 0, (b + 0.12f) / 2, 0, w, b - 0.12f, d, 0.015f); int rows = 5, y0 = 0; float dh = (b - 0.2f) / rows;
                for (int r = 0; r < rows; r++) for (int c = 0; c < 2; c++) { float cw = c == 0 ? w * 0.6f : w * 0.34f, x = c == 0 ? -w * 0.18f : w * 0.31f, y = 0.17f + dh * (r + 0.5f) + y0; p.Box(red, x, y, -d / 2 - 0.006f, cw, dh - 0.016f, 0.014f, true); p.Box(Nickel, x, y + dh * 0.32f, -d / 2 - 0.02f, cw - 0.02f, 0.02f, 0.02f, true); }
                p.Box(Dark, 0, b + 0.006f, 0, w, 0.012f, d); p.Tube(Nickel, V(w / 2 + 0.05f, b - 0.12f, -d * 0.36f), V(w / 2 + 0.05f, b - 0.12f, d * 0.36f), 0.014f, 9); foreach (int f in new[] { -1, 1 }) p.Tube(Nickel, V(w / 2, b - 0.12f, f * d * 0.32f), V(w / 2 + 0.05f, b - 0.12f, f * d * 0.32f), 0.01f, 7);
                float t = h - b; Soft(p, red, 0, b + t * 0.42f, d * 0.06f, w * 0.94f, t * 0.8f, d * 0.8f, 0.012f); for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) { float x = (c - 1) * w * 0.3f, y = b + t * 0.18f + r * t * 0.24f; p.Box(red, x, y, -d * 0.345f, w * 0.29f, t * 0.21f, 0.012f, true); p.Box(Nickel, x, y + t * 0.07f, -d * 0.36f, w * 0.27f, 0.014f, 0.016f, true); }
                var lid = Lean(p, 0, b + t * 0.82f, d * 0.44f, 0, 12); lid.Box(red, 0, 0.13f, 0, w * 0.94f, 0.28f, 0.02f, true); for (int i = 0; i < 9; i++) p.Cyl(i % 2 == 0 ? Nickel : Dark, -w * 0.38f + i * 0.085f, b + t * 0.82f, 0, 0.016f + (i % 4) * 0.004f, 0.05f, 10);
                p.Box(Pt("#E3B52E", 0.4f), w * 0.3f, b + t * 0.86f, -d * 0.2f, 0.16f, 0.05f, 0.1f);
            }

            /// Wrenches, hammers and saws on pegboard, each with its painted outline. Back at z = 0.
            static void PegTools(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Paintish("#C9A679"), 0, h / 2, -0.012f, w, h, 0.024f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Dark, e * w / 2, h / 2, -0.016f, 0.03f, h + 0.03f, 0.034f, true); p.Box(Dark, 0, h / 2 + e * h / 2, -0.016f, w, 0.03f, 0.034f, true); }
                var hole = Pt("#6B5236", 0.1f); for (float x = -w / 2 + 0.08f; x < w / 2 - 0.04f; x += 0.1f) for (float y = 0.07f; y < h - 0.04f; y += 0.1f) p.Box(hole, x, y, -0.0246f, 0.008f, 0.008f, 0.001f);
                int n = Mathf.RoundToInt(w / 0.13f); for (int i = 0; i < n; i++) { float x = -w / 2 + w * (i + 0.5f) / n, len = 0.17f + (n - i) % 6 * 0.022f, y = h * 0.76f; p.Box(Steel, x, y, -0.04f, 0.018f, len, 0.01f, true); foreach (int e in new[] { -1, 1 }) { p.Tube(Steel, V(x, y + e * len / 2, -0.034f), V(x, y + e * len / 2, -0.046f), 0.021f, 10); } p.Tube(Nickel, V(x, y + len / 2, -0.02f), V(x, y + len / 2, -0.055f), 0.004f, 5); }
                int k = Mathf.Max(3, Mathf.RoundToInt(w / 0.26f)); for (int i = 0; i < k; i++)
                {
                    float x = -w / 2 + w * (i + 0.5f) / k, y = h * 0.3f; string[] grip = { "#C8322B", "#E3B52E", "#2B5C9E" };
                    switch ((i + seed) % 4)
                    {
                        case 0: p.Tube(Sf("timber", "#B58A5A"), V(x, y - 0.15f, -0.045f), V(x, y + 0.1f, -0.045f), 0.013f, 8); p.Tube(Dark, V(x - 0.06f, y + 0.12f, -0.045f), V(x + 0.05f, y + 0.12f, -0.045f), 0.02f, 10); break;
                        case 1: foreach (int e in new[] { -1, 1 }) { p.Tube(Pt(grip[i % 3], 0.4f), V(x + e * 0.03f, y - 0.14f, -0.042f), V(x + e * 0.008f, y + 0.02f, -0.042f), 0.011f, 8); p.Tube(Dark, V(x + e * 0.008f, y + 0.02f, -0.042f), V(x - e * 0.004f, y + 0.1f, -0.042f), 0.01f, 7); } break;
                        case 2: for (int s = 0; s < 3; s++) { p.Tube(Pt(grip[s], 0.5f), V(x - 0.05f + s * 0.05f, y + 0.02f, -0.045f), V(x - 0.05f + s * 0.05f, y + 0.12f, -0.045f), 0.013f, 8); p.Tube(Nickel, V(x - 0.05f + s * 0.05f, y + 0.02f, -0.045f), V(x - 0.05f + s * 0.05f, y - 0.12f, -0.045f), 0.004f, 6); } break;
                        default: p.Box(Steel, x + 0.02f, y, -0.034f, 0.19f, 0.03f, 0.003f, true); Soft(p, Pt("#E07A2A", 0.4f), x - 0.09f, y + 0.02f, -0.036f, 0.06f, 0.1f, 0.022f, 0.012f); p.Tube(Nickel, V(x + 0.11f, y, -0.036f), V(x + 0.1f, y + 0.07f, -0.036f), 0.005f, 6); p.Tube(Nickel, V(x + 0.1f, y + 0.07f, -0.036f), V(x - 0.07f, y + 0.07f, -0.036f), 0.005f, 6); break;
                    }
                }
            }

            /// A thick wooden bench on steel legs with a vise, a grinder, jars of bolts and a lower shelf.
            static void Workbench(Pen p, float w, float h, float d, int seed)
            {
                var steel = Pt("#4A525C", 0.5f); p.Box(Sf("timber", "#A5794C"), 0, h - 0.035f, 0, w, 0.07f, d, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(steel, e * (w / 2 - 0.06f), (h - 0.07f) / 2, f * (d / 2 - 0.06f), 0.06f, h - 0.07f, 0.06f); p.Box(steel, 0, h - 0.11f, -d / 2 + 0.05f, w - 0.1f, 0.08f, 0.03f, true); p.Box(Sf("timber", "#8A6440"), 0, 0.2f, 0, w - 0.08f, 0.03f, d - 0.08f, true);
                for (int i = 0; i < 4; i++) { float x = -w * 0.36f + i * w * 0.24f; if (i % 2 == 0) Carton(At(p, x, 0.215f, 0), 0.32f, 0.26f, 0.3f, seed + i); else { p.Cyl(Pt(i == 1 ? "#2B5C9E" : "#C8322B", 0.5f), x, 0.215f, 0, 0.1f, 0.28f, 16); p.Tube(Nickel, V(x - 0.08f, 0.52f, 0), V(x + 0.08f, 0.52f, 0), 0.005f, 5); } }
                float vx = -w * 0.32f; p.Cyl(Pt("#2B5C9E", 0.45f), vx, h, -d * 0.2f, 0.07f, 0.06f, 16); foreach (int e in new[] { -1, 1 }) { Soft(p, Pt("#2B5C9E", 0.45f), vx, h + 0.12f, -d * 0.2f + e * 0.05f, 0.15f, 0.12f, 0.05f, 0.012f); p.Box(Steel, vx, h + 0.17f, -d * 0.2f + e * 0.022f, 0.15f, 0.03f, 0.012f); } p.Tube(Nickel, V(vx, h + 0.1f, -d * 0.2f - 0.07f), V(vx, h + 0.1f, -d * 0.2f - 0.19f), 0.013f, 9); p.Tube(Nickel, V(vx - 0.09f, h + 0.1f, -d * 0.2f - 0.18f), V(vx + 0.09f, h + 0.1f, -d * 0.2f - 0.18f), 0.007f, 7);
                float gx = w * 0.3f; p.Box(Dark, gx, h + 0.04f, 0.02f, 0.13f, 0.08f, 0.13f); p.Tube(Pt("#3E8E5A", 0.5f), V(gx - 0.09f, h + 0.14f, 0.02f), V(gx + 0.09f, h + 0.14f, 0.02f), 0.06f, 18); foreach (int e in new[] { -1, 1 }) { p.Tube(Sf("concrete", "#8E9094"), V(gx + e * 0.12f, h + 0.14f, 0.02f), V(gx + e * 0.15f, h + 0.14f, 0.02f), 0.08f, 22); p.Tube(Dark, V(gx + e * 0.115f, h + 0.15f, 0.05f), V(gx + e * 0.155f, h + 0.15f, 0.05f), 0.075f, 16); }
                for (int i = 0; i < 5; i++) { float x = -w * 0.06f + i * 0.09f; p.Cyl(Pt("#B9CBCF", 0.85f), x, h, d * 0.3f, 0.034f, 0.08f, 12); p.Cyl(InkFor(i * 2), x, h + 0.08f, d * 0.3f, 0.036f, 0.016f, 12); } var rag = At(p, w * 0.06f, h + 0.008f, -d * 0.2f, 25); rag.Box(Cloth("#B3322A"), 0, 0.004f, 0, 0.26f, 0.014f, 0.18f, true); rag.Tube(Steel, V(-0.12f, 0.02f, 0), V(0.12f, 0.02f, 0.05f), 0.009f, 8);
            }

            static void OilDrum(Pen p, float w, float h, float d, int seed) { float r = w / 2; var m = Pt(seed % 2 == 0 ? "#2B5C9E" : "#B3322A", 0.5f); p.Cyl(m, 0, 0, 0, r * 0.97f, h, 26); foreach (var y in new[] { 0.01f, h * 0.33f, h * 0.66f, h - 0.03f }) p.Cyl(m, 0, y, 0, r, 0.025f, 26); p.Cyl(Dark, 0, h + 0.001f, 0, r * 0.88f, 0.002f, 26); p.Cyl(Nickel, r * 0.5f, h, 0, 0.035f, 0.02f, 12); p.Box(White, 0, h * 0.5f, -r * 0.975f, r * 0.8f, h * 0.2f, 0.01f, true); Word(p, 0, h * 0.53f, -r * 0.985f, r * 0.55f, "#26282C"); p.Tube(Dark, V(0, h, 0), V(0, h + 0.28f, 0), 0.018f, 10); p.Tube(Dark, V(0, h + 0.26f, 0), V(0, h + 0.3f, -0.2f), 0.014f, 8); }

            static void FloorJack(Pen p, float w, float h, float d, int seed) { var red = Pt("#C8322B", 0.6f); foreach (int e in new[] { -1, 1 }) { p.Box(red, e * w * 0.3f, 0.1f, 0, 0.05f, 0.1f, d * 0.7f); foreach (int f in new[] { -1, 1 }) p.Tube(Dark, V(e * w * 0.42f, 0.05f, f * d * 0.31f), V(e * w * 0.3f, 0.05f, f * d * 0.31f), 0.05f, 14); } p.Box(red, 0, 0.11f, d * 0.2f, w * 0.55f, 0.08f, d * 0.24f); Taper(p, red, V(0, 0.12f, d * 0.12f), V(0, h * 0.85f, -d * 0.3f), 0.05f, 10, 0.035f); p.Cyl(Dark, 0, h * 0.85f, -d * 0.31f, 0.06f, 0.03f, 16); p.Tube(Dark, V(0, 0.14f, d * 0.3f), V(0, 0.85f, d * 0.66f), 0.016f, 9); p.Tube(Pt("#1E2024", 0.2f), V(0, 0.66f, d * 0.57f), V(0, 0.86f, d * 0.665f), 0.021f, 9); }

            static void DrainPan(Pen p, float w, float h, float d, int seed) { p.K.Cyl(Dark, p.P(0, 0, 0), w * 0.42f, 0.13f, 24, false, 0.5f, w * 0.5f); Under(p.K, Dark, p.P(0, 0, 0), w * 0.41f, w * 0.49f, 0.13f); p.Cyl(Pt("#15130F", 0.95f), 0, 0.02f, 0, w * 0.43f, 0.02f, 24); }

            static void Compressor(Pen p, float w, float h, float d, int seed) { var red = Pt("#B3322A", 0.6f); p.Tube(red, V(-w * 0.44f, h * 0.38f, 0), V(w * 0.44f, h * 0.38f, 0), d * 0.38f, 24); foreach (int e in new[] { -1, 1 }) { Globe(p.K, red, p.P(e * w * 0.38f, h * 0.38f, 0), d * 0.37f); p.Box(Dark, e * w * 0.3f, 0.06f, 0, 0.05f, 0.12f, d * 0.7f); } p.Box(Dark, 0, h * 0.68f, 0, w * 0.8f, 0.02f, d * 0.6f); p.Tube(Dark, V(-w * 0.32f, h * 0.8f, 0), V(-w * 0.04f, h * 0.8f, 0), 0.09f, 18); for (int i = 0; i < 5; i++) p.Box(Nickel, w * 0.2f, h * 0.74f + i * 0.045f, 0, 0.17f, 0.014f, 0.17f); p.Tube(Nickel, V(w * 0.2f, h * 0.7f, 0), V(w * 0.2f, h, 0), 0.05f, 14); p.Tube(Brass, V(w * 0.34f, h * 0.7f, -d * 0.1f), V(w * 0.34f, h * 0.38f, -d * 0.2f), 0.01f, 7); Disc(p, White, 0, h * 0.42f, -d * 0.42f, 0.045f, 0.03f); p.Tube(Pt("#E3B52E", 0.3f), V(w * 0.42f, h * 0.3f, -d * 0.2f), V(w * 0.62f, 0.02f, -d * 0.5f), 0.012f, 7); }

            // ---------- The clinic ----------

            /// A padded exam table with paper rolled over it, drawers and a step.
            static void ExamTable(Pen p, float w, float h, float d, int seed)
            {
                // It lies along x, the head at +x.
                var body = Pt("#E9ECE9", 0.5f); var pad = Sf("leather", "#3F7F86"); p.Box(Dark, 0, 0.04f, 0, w - 0.3f, 0.08f, d - 0.24f); p.Box(body, 0, h * 0.42f, 0, w - 0.14f, h * 0.68f, d - 0.12f);
                for (int i = 0; i < 3; i++) { float x = -w * 0.3f + i * w * 0.28f; Panel(p, body, x, h * 0.42f, -d / 2 + 0.06f, w * 0.26f, h * 0.56f, 0.02f); Handle(p, x, h * 0.6f, -d / 2 + 0.035f, 0.14f); } p.Box(Steel, -w * 0.34f, 0.12f, -d / 2 - 0.1f, 0.44f, 0.02f, 0.24f, true);
                Soft(p, pad, -w * 0.14f, h * 0.88f, 0, w * 0.7f, h * 0.2f, d, 0.045f); var head = new Pen(p.K, 0, 0) { At = p.P(w * 0.2f, h * 0.88f, 0), Turn = p.Turn * Quaternion.Euler(0, 0, 24) }; Soft(head, pad, w * 0.15f, 0, 0, w * 0.32f, h * 0.2f, d, 0.045f);
                var paper = Pt("#FBFBF8", 0.15f); p.Box(paper, -w * 0.15f, h * 0.983f, 0, w * 0.68f, 0.004f, d * 0.62f, true); head.Box(paper, w * 0.15f, h * 0.103f, 0, w * 0.3f, 0.004f, d * 0.62f, true); head.Tube(paper, V(w * 0.325f, h * 0.05f, -d * 0.31f), V(w * 0.325f, h * 0.05f, d * 0.31f), 0.045f, 16); Soft(head, Cloth("#EFF1EE"), w * 0.2f, h * 0.16f, 0, 0.3f, 0.09f, d * 0.6f, 0.04f);
            }

            /// A hospital bed: rails, a raised back, blanket and pillow. Lies along x, head at +x.
            static void WardBed(Pen p, float w, float h, float d, int seed)
            {
                var frame = Pt("#D9DDDC", 0.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Caster(p, e * (w / 2 - 0.12f), f * (d / 2 - 0.08f), 0.055f); p.Box(frame, 0, h * 0.4f, 0, w - 0.1f, 0.07f, d - 0.1f, true); foreach (int e in new[] { -1, 1 }) p.Tube(frame, V(e * w * 0.28f, 0.1f, 0), V(0, h * 0.4f, 0), 0.025f, 8);
                Soft(p, Cloth("#F1F2EE"), -w * 0.13f, h * 0.72f, 0, w * 0.7f, h * 0.34f, d - 0.06f, 0.05f); var back = new Pen(p.K, 0, 0) { At = p.P(w * 0.2f, h * 0.7f, 0), Turn = p.Turn * Quaternion.Euler(0, 0, 32) }; Soft(back, Cloth("#F1F2EE"), w * 0.13f, 0, 0, w * 0.32f, h * 0.32f, d - 0.06f, 0.05f); Soft(back, Cloth("#FBFBF8"), w * 0.17f, h * 0.24f, 0, 0.3f, 0.11f, d * 0.66f, 0.05f);
                Soft(p, Cloth("#8FBDB5"), -w * 0.2f, h * 0.77f, 0, w * 0.54f, h * 0.3f, d + 0.01f, 0.05f); Soft(p, Cloth("#F6F6F2"), w * 0.07f, h * 0.78f, 0, 0.12f, h * 0.31f, d + 0.016f, 0.05f);
                foreach (int e in new[] { -1, 1 }) { Soft(p, Pt("#7FA9B8", 0.4f), e * (w / 2 - 0.02f), h * 0.8f + (e > 0 ? 0.12f : 0), 0, 0.04f, e > 0 ? 0.62f : 0.42f, d - 0.02f, 0.02f); foreach (var y in new[] { h * 1.02f, h * 1.24f }) p.Tube(Nickel, V(-w * 0.05f, y, e * (d / 2 + 0.01f)), V(w * 0.3f, y, e * (d / 2 + 0.01f)), 0.012f, 8); foreach (var x in new[] { -0.05f, 0.12f, 0.3f }) p.Tube(Nickel, V(w * x, h * 0.42f, e * (d / 2 + 0.01f)), V(w * x, h * 1.24f, e * (d / 2 + 0.01f)), 0.01f, 7); }
            }

            static void MedCart(Pen p, float w, float h, float d, int seed) { var b = Pt("#EDF0EE", 0.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Caster(p, e * (w / 2 - 0.06f), f * (d / 2 - 0.06f), 0.045f); Soft(p, b, 0, h * 0.53f, 0, w, h * 0.78f, d, 0.02f); for (int i = 0; i < 5; i++) { float y = h * 0.22f + i * h * 0.15f; p.Box(Pt(i == 4 ? "#C8453A" : i % 2 == 0 ? "#3FA8A0" : "#5E8FC6", 0.4f), 0, y, -d / 2 - 0.006f, w - 0.05f, h * 0.135f, 0.012f, true); p.Box(b, 0, y + h * 0.035f, -d / 2 - 0.016f, w * 0.5f, 0.018f, 0.012f, true); p.Box(White, -w * 0.32f, y - 0.01f, -d / 2 - 0.013f, 0.09f, 0.035f, 0.002f, true); } p.Box(Steel, 0, h * 0.935f, 0, w + 0.02f, 0.016f, d + 0.02f, true); foreach (int e in new[] { -1, 1 }) p.Box(Nickel, e * w / 2, h * 0.965f, 0, 0.008f, 0.05f, d); p.Tube(Nickel, V(w / 2 + 0.04f, h * 0.84f, -d * 0.36f), V(w / 2 + 0.04f, h * 0.84f, d * 0.36f), 0.011f, 8); for (int i = 0; i < 4; i++) { p.Cyl(Pt(i % 2 == 0 ? "#EDEFEF" : "#C9773A", 0.6f), -w * 0.34f + i * 0.09f, h * 0.945f, d * 0.2f, 0.03f, 0.1f, 12); p.Cyl(Pt("#3FA8A0", 0.4f), -w * 0.34f + i * 0.09f, h * 0.945f + 0.1f, d * 0.2f, 0.024f, 0.02f, 12); } Soft(p, Pt("#5E8FC6", 0.3f), w * 0.26f, h * 0.99f, 0, 0.2f, 0.1f, 0.12f, 0.01f); p.Box(White, w * 0.26f, h * 0.99f + 0.052f, 0, 0.09f, 0.03f, 0.05f); }

            /// A vitals monitor on a rolling pole, with the heart trace running.
            static void Vitals(Pen p, float w, float h, float d, int seed)
            {
                for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; p.Tube(Dark, V(0, 0.07f, 0), V(Mathf.Cos(a) * w * 0.5f, 0.05f, Mathf.Sin(a) * w * 0.5f), 0.018f, 8); Globe(p.K, Dark, p.P(Mathf.Cos(a) * w * 0.5f, 0.03f, Mathf.Sin(a) * w * 0.5f), 0.03f); } p.Tube(Nickel, V(0, 0.07f, 0), V(0, h - 0.3f, 0), 0.017f, 10); p.Box(Nickel, 0, h * 0.5f, -0.07f, 0.26f, 0.012f, 0.18f, true); foreach (int e in new[] { -1, 1 }) p.Box(Nickel, e * 0.13f, h * 0.5f + 0.05f, -0.07f, 0.006f, 0.1f, 0.18f);
                Soft(p, Pt("#E6E9EA", 0.45f), 0, h - 0.16f, 0, 0.42f, 0.32f, 0.12f, 0.025f); p.Box(Glow("#0C1418"), -0.02f, h - 0.15f, -0.0615f, 0.34f, 0.24f, 0.002f, true); string[] c = { "#4FE08A", "#58C8F0", "#F2D24A" };
                for (int r = 0; r < 3; r++) { float y = h - 0.075f - r * 0.075f; Vector3 last = V(-0.18f, y, -0.064f); for (int i = 1; i <= 26; i++) { int q = i % 9; float up = r == 0 ? (q == 4 ? 0.036f : q == 5 ? -0.014f : 0) : r == 1 ? Mathf.Sin(i * 0.7f) * 0.014f : Mathf.Sin(i * 0.35f) * 0.011f; var at = V(-0.18f + i * 0.0085f, y + up, -0.064f); p.Tube(Glow(c[r]), last, at, 0.0016f, 3); last = at; } p.Box(Glow(c[r]), 0.09f, y, -0.064f, 0.05f, 0.034f, 0.002f, true); }
                for (int i = 0; i < 3; i++) p.Tube(Pt(i == 0 ? "#2B5C9E" : "#D9DCDD", 0.3f), V(0.19f, h - 0.22f + i * 0.03f, 0), V(0.24f + i * 0.02f, h * 0.45f, 0.04f), 0.006f, 5);
            }

            static void DripPole(Pen p, float w, float h, float d, int seed) { for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; p.Tube(Nickel, V(0, 0.08f, 0), V(Mathf.Cos(a) * 0.24f, 0.05f, Mathf.Sin(a) * 0.24f), 0.012f, 7); Globe(p.K, Dark, p.P(Mathf.Cos(a) * 0.24f, 0.028f, Mathf.Sin(a) * 0.24f), 0.028f); } p.Tube(Nickel, V(0, 0.06f, 0), V(0, h, 0), 0.012f, 9); foreach (int e in new[] { -1, 1 }) { p.Tube(Nickel, V(0, h, 0), V(e * 0.12f, h + 0.02f, 0), 0.006f, 6); if (e < 0 || seed % 2 == 0) { Soft(p, Pt("#C9DEE4", 0.9f), e * 0.12f, h - 0.16f, 0, 0.13f, 0.24f, 0.045f, 0.018f); p.Box(White, e * 0.12f, h - 0.15f, -0.025f, 0.09f, 0.1f, 0.002f, true); Word(p, e * 0.12f, h - 0.13f, -0.027f, 0.06f, "#2B5C9E"); p.Tube(Pt("#E4EEF0", 0.8f), V(e * 0.12f, h - 0.28f, 0), V(e * 0.05f, h * 0.45f, -0.04f), 0.004f, 5); } } Soft(p, Pt("#4E8FC0", 0.4f), 0, h * 0.62f, -0.06f, 0.14f, 0.2f, 0.09f, 0.02f); p.Box(Glow("#9FF0D0"), 0, h * 0.655f, -0.107f, 0.09f, 0.05f, 0.002f, true); }

            /// A microscope, a tray of sample tubes and slides, for a bench top.
            static void LabKit(Pen p, float w, float h, float d, int seed)
            {
                float x = -w * 0.3f; var white = Pt("#EDEFEE", 0.6f); Soft(p, white, x, 0.025f, 0, 0.17f, 0.05f, 0.22f, 0.012f); Soft(p, white, x, 0.18f, 0.075f, 0.055f, 0.3f, 0.06f, 0.016f); p.Box(Dark, x, 0.13f, -0.01f, 0.14f, 0.014f, 0.14f, true); p.Box(Pt("#CFE6EE", 0.9f), x, 0.139f, -0.01f, 0.06f, 0.003f, 0.02f, true); var tube = Lean(p, x, 0.3f, 0.02f, 0, -28); tube.Tube(Dark, V(0, -0.02f, 0), V(0, 0.16f, 0), 0.022f, 12); tube.Tube(white, V(0, 0.02f, 0), V(0, 0.1f, 0), 0.028f, 14); foreach (int e in new[] { -1, 0, 1 }) p.Tube(Nickel, V(x + e * 0.018f, 0.3f, -0.005f), V(x + e * 0.026f, 0.2f, -0.012f), 0.011f, 9); foreach (int e in new[] { -1, 1 }) p.Tube(Dark, V(x + e * 0.03f, 0.12f, 0.08f), V(x + e * 0.055f, 0.12f, 0.08f), 0.025f, 14);
                float tx = w * 0.14f; foreach (var y in new[] { 0.03f, 0.085f }) p.Box(white, tx, y, 0.03f, 0.34f, 0.01f, 0.1f, true); foreach (int e in new[] { -1, 1 }) p.Box(white, tx + e * 0.17f, 0.05f, 0.03f, 0.01f, 0.1f, 0.1f); string[] c = { "#B3261E", "#E0A23A", "#7FB6D8", "#8FC48A" }; for (int i = 0; i < 9; i++) for (int j = 0; j < 2; j++) { float q = tx - 0.145f + i * 0.036f, z = 0.005f + j * 0.05f; p.Cyl(Pt("#DCE8EA", 0.9f), q, 0.012f, z, 0.012f, 0.13f, 8); p.Cyl(Pt(c[(i + j * 2) % 4], 0.6f), q, 0.013f, z, 0.0125f, 0.07f, 8); p.Cyl(Pt(c[(i * 3 + j) % 4], 0.4f), q, 0.14f, z, 0.014f, 0.022f, 8); }
                Soft(p, white, w * 0.4f, 0.09f, 0.03f, 0.2f, 0.18f, 0.22f, 0.03f); p.Cyl(Pt("#4E8F92", 0.5f), w * 0.4f, 0.18f, 0.03f, 0.075f, 0.02f, 20); p.Box(Glow("#BFF0D8"), w * 0.4f, 0.08f, -0.082f, 0.09f, 0.035f, 0.002f, true); for (int i = 0; i < 3; i++) p.Box(Pt("#CFE0E6", 0.9f), -w * 0.05f + i * 0.03f, 0.004f, -0.1f + i * 0.01f, 0.025f, 0.003f, 0.075f);
            }

            static void EyeChart(Pen p, float w, float h, float d, int seed) { p.Box(Dark, 0, h / 2, -0.012f, w, h, 0.024f, true); p.Box(Pt("#FAFAF6", 0.2f), 0, h / 2, -0.026f, w - 0.03f, h - 0.03f, 0.003f, true); var ink = Pt("#17181B", 0.2f); float y = h - 0.1f; for (int r = 0; r < 7; r++) { float s = h * 0.13f * Mathf.Pow(0.76f, r); int n = r + 1; for (int i = 0; i < n; i++) { float x = (i - (n - 1) / 2f) * s * 1.7f; p.Box(ink, x - s * 0.4f, y - s / 2, -0.0285f, s * 0.2f, s, 0.001f, true); int k = (r * 3 + i + seed) % 4; if (k != 1) p.Box(ink, x, y - s * 0.1f, -0.0285f, s, s * 0.2f, 0.001f, true); if (k != 2) p.Box(ink, x, y - s * 0.5f, -0.0285f, s * 0.8f, s * 0.2f, 0.001f, true); if (k != 3) p.Box(ink, x, y - s * 0.9f, -0.0285f, s, s * 0.2f, 0.001f, true); } y -= s + h * 0.028f; } p.Box(Pt("#C8322B", 0.3f), 0, h * 0.33f, -0.0285f, w * 0.7f, 0.006f, 0.001f, true); }

            /// A curtain drawn half back on its ceiling track. h is up to the track.
            static void WardCurtain(Pen p, float w, float h, float d, int seed) { p.Box(Nickel, 0, h, 0, w, 0.03f, 0.03f, true); int n = Mathf.RoundToInt(w * 0.55f / 0.075f); var a = Cloth("#A9CFC8"); var b = Cloth("#9CC4BE"); for (int i = 0; i < n; i++) p.Box(i % 2 == 0 ? a : b, -w / 2 + 0.04f + i * 0.075f, h / 2 + 0.12f, i % 2 == 0 ? -0.03f : 0.03f, 0.09f, h - 0.34f, 0.018f); p.Box(Pt("#E4EEEC", 0.2f), -w / 2 + w * 0.275f, h - 0.14f, 0, w * 0.54f, 0.22f, 0.004f, true); foreach (int e in new[] { -1, 1 }) p.Tube(Nickel, V(e * w * 0.45f, h, 0), V(e * w * 0.45f, h + 0.9f, 0), 0.007f, 6); }

            static void Wheelchair(Pen p, float w, float h, float d, int seed) { var blue = Cloth("#2B4F7E"); foreach (int e in new[] { -1, 1 }) { float x = e * w * 0.4f; for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; Vector3 R(float t, float r) => V(x + e * 0.05f, 0.3f + Mathf.Sin(t) * r, 0.06f + Mathf.Cos(t) * r); p.Tube(Dark, R(a, 0.29f), R(b, 0.29f), 0.016f, 6); p.Tube(Nickel, R(a, 0.25f) + V(e * 0.03f, 0, 0), R(b, 0.25f) + V(e * 0.03f, 0, 0), 0.007f, 5); if (i % 2 == 0) p.Tube(Nickel, R(a, 0.28f), R(a, 0.02f), 0.0025f, 3); } p.Tube(Dark, V(x - 0.02f, 0.08f, -0.3f), V(x + 0.02f, 0.08f, -0.3f), 0.08f, 14); p.Tube(Nickel, V(x, 0.1f, -0.3f), V(x, 0.68f, -0.24f), 0.012f, 7); p.Tube(Nickel, V(x, 0.46f, 0.2f), V(x, h, 0.24f), 0.012f, 7); p.Tube(Dark, V(x, h, 0.24f), V(x, h, 0.36f), 0.017f, 8); p.Box(Dark, x, 0.7f, -0.04f, 0.05f, 0.03f, 0.34f, true); p.Tube(Nickel, V(x, 0.3f, -0.3f), V(x * 0.8f, 0.09f, -0.46f), 0.01f, 6); p.Box(Dark, x * 0.7f, 0.08f, -0.5f, 0.15f, 0.014f, 0.14f, true); } Soft(p, blue, 0, 0.48f, -0.04f, w * 0.76f, 0.06f, 0.42f, 0.02f); Soft(p, blue, 0, 0.72f, 0.21f, w * 0.76f, 0.4f, 0.035f, 0.015f, 5); }

            // ---------- The station house and offices ----------

            /// The case: a map, photos with faces, notes, pins and the red string between them. Back at z = 0.
            static void CaseBoard(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Sf("carpet", "#B98A58"), 0, h / 2, -0.012f, w, h, 0.024f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Sf("timber", "#6B4730"), e * w / 2, h / 2, -0.02f, 0.05f, h + 0.05f, 0.04f, true); p.Box(Sf("timber", "#6B4730"), 0, h / 2 + e * h / 2, -0.02f, w, 0.05f, 0.04f, true); }
                // A street map in the middle.
                p.Box(Pt("#E9E4D2", 0.1f), 0, h * 0.5f, -0.026f, w * 0.3f, h * 0.66f, 0.003f, true); for (int i = 0; i < 5; i++) { p.Box(Pt("#FFFFFF", 0.1f), 0, h * (0.26f + i * 0.12f), -0.0285f, w * 0.28f, 0.014f, 0.001f, true); p.Box(Pt("#FFFFFF", 0.1f), w * (-0.12f + i * 0.06f), h * 0.5f, -0.029f, 0.012f, h * 0.62f, 0.001f, true); } p.Box(Pt("#8FBFD0", 0.1f), -w * 0.09f, h * 0.7f, -0.0288f, w * 0.1f, h * 0.16f, 0.001f, true); p.Box(Pt("#A9C48E", 0.1f), w * 0.07f, h * 0.35f, -0.0288f, w * 0.1f, h * 0.14f, 0.001f, true);
                var pins = new List<Vector3>(); string[] skin = { "#E3B48E", "#8A5A3A", "#C98F68", "#F0CBA8" }, hair = { "#2A1E18", "#5A3A22", "#B98A44", "#3A3A40" }, shirt = { "#3A4A6B", "#7A2F2A", "#4A6B4A", "#5A5A60" };
                for (int i = 0; i < 8; i++)
                {
                    float x = (i % 4 < 2 ? -1 : 1) * w * (i % 2 == 0 ? 0.41f : 0.25f), y = h * (i < 4 ? 0.74f : 0.29f) + ((i * 7 + seed) % 3 - 1) * 0.03f; var q = Lean(p, x, y, -0.03f, ((i * 5 + seed) % 7 - 3) * 1.6f);
                    if (i % 3 != 2) { q.Box(Pt("#FBFAF5", 0.2f), 0, 0, 0, 0.24f, 0.28f, 0.003f, true); q.Box(Pt("#8E9CA6", 0.2f), 0, 0.02f, -0.002f, 0.2f, 0.2f, 0.002f, true); Disc(q, Pt(hair[i % 4], 0.1f), 0, 0.055f, -0.0045f, 0.046f, 0.001f, 16); Disc(q, Pt(skin[i % 4], 0.1f), 0, 0.04f, -0.006f, 0.038f, 0.001f, 16); q.Box(Pt(shirt[i % 4], 0.1f), 0, -0.045f, -0.005f, 0.12f, 0.07f, 0.001f, true); q.Box(Pt("#4A4A50", 0.1f), 0, -0.112f, -0.003f, 0.14f, 0.014f, 0.001f, true); }
                    else { q.Box(Pt(i == 2 ? "#F7E9A0" : "#CFE6F2", 0.1f), 0, 0, 0, 0.2f, 0.2f, 0.003f, true); for (int l = 0; l < 5; l++) q.Box(Pt("#4A4A50", 0.1f), -0.01f * (l % 2), 0.065f - l * 0.03f, -0.0025f, 0.15f - (l % 3) * 0.03f, 0.008f, 0.001f, true); }
                    p.Tube(Pt("#C8261D", 0.6f), V(x, y + 0.115f, -0.03f), V(x, y + 0.115f, -0.056f), 0.012f, 10); pins.Add(V(x, y + 0.115f, -0.05f));
                }
                var str = Pt("#C8261D", 0.2f); foreach (var at in new[] { V(-w * 0.06f, h * 0.62f, -0.05f), V(w * 0.05f, h * 0.44f, -0.05f), V(w * 0.02f, h * 0.7f, -0.05f) }) { p.Tube(Pt("#C8261D", 0.6f), at + V(0, 0, 0.02f), at + V(0, 0, -0.005f), 0.012f, 10); pins.Add(at); } for (int i = 0; i < 8; i++) p.Tube(str, pins[i], pins[8 + i % 3], 0.0028f, 4); p.Tube(str, pins[8], pins[9], 0.0028f, 4);
            }

            static void Locker(Pen p, float w, float h, float d, int seed) { var m = Pt("#4F6A8F", 0.5f); p.Box(m, 0, h / 2 + 0.04f, 0.01f, w - 0.004f, h - 0.08f, d - 0.02f); p.Box(Dark, 0, 0.04f, 0.02f, w - 0.02f, 0.08f, d - 0.06f); p.Box(m, 0, h / 2 + 0.04f, -d / 2, w - 0.024f, h - 0.11f, 0.018f, true); for (int i = 0; i < 5; i++) foreach (var y in new[] { h - 0.24f, 0.24f }) p.Box(Dark, 0, y + i * 0.025f, -d / 2 - 0.0095f, w * 0.55f, 0.009f, 0.002f); p.Box(Nickel, w * 0.33f, h * 0.55f, -d / 2 - 0.014f, 0.035f, 0.12f, 0.012f, true); p.Box(Dark, w * 0.33f, h * 0.55f, -d / 2 - 0.022f, 0.014f, 0.06f, 0.01f, true); p.Box(White, 0, h * 0.81f, -d / 2 - 0.0105f, 0.1f, 0.05f, 0.002f, true); if (seed % 2 == 0) { p.Tube(Brass, V(w * 0.33f, h * 0.49f, -d / 2 - 0.018f), V(w * 0.33f, h * 0.49f, -d / 2 - 0.038f), 0.022f, 12); } }

            /// A heavy bag on chains. h is up to the ceiling hook.
            static void PunchBag(Pen p, float w, float h, float d, int seed) { float b0 = 0.62f, b1 = 1.78f, r = w / 2; var m = Sf("leather", "#7A2A22"); p.K.Cyl(m, p.P(0, b0, 0), r * 0.96f, b1 - b0, 26, true, 0.5f, r * 0.96f); foreach (var y in new[] { b0 + 0.02f, b0 + (b1 - b0) * 0.33f, b0 + (b1 - b0) * 0.66f, b1 - 0.08f }) p.Cyl(Sf("leather", "#2A2220"), 0, y, 0, r, 0.05f, 26); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; p.Tube(Nickel, V(Mathf.Cos(a) * r * 0.9f, b1, Mathf.Sin(a) * r * 0.9f), V(0, b1 + 0.36f, 0), 0.008f, 6); } for (float y = b1 + 0.36f; y < h - 0.05f; y += 0.07f) p.Box(Nickel, 0, y + 0.03f, 0, Mathf.RoundToInt(y / 0.07f) % 2 == 0 ? 0.03f : 0.008f, 0.075f, Mathf.RoundToInt(y / 0.07f) % 2 == 0 ? 0.008f : 0.03f); p.Box(Dark, 0, h - 0.03f, 0, 0.18f, 0.06f, 0.18f); p.Box(White, 0, 1.3f, -r * 0.985f, r * 0.7f, 0.14f, 0.01f, true); Word(p, 0, 1.32f, -r * 1.0f, r * 0.5f, "#7A2A22"); }

            static void Filing(Pen p, float w, float h, float d, int seed) { var m = Pt("#8B9299", 0.5f); Soft(p, m, 0, h / 2, 0, w, h, d, 0.012f); int n = Mathf.Max(2, Mathf.RoundToInt(h / 0.33f)); for (int i = 0; i < n; i++) { float y = h * (i + 0.5f) / n; p.Box(m, 0, y, -d / 2 - 0.007f, w - 0.03f, h / n - 0.02f, 0.014f, true); Handle(p, 0, y + 0.03f, -d / 2 - 0.012f, 0.13f); p.Box(White, 0, y + 0.085f, -d / 2 - 0.0155f, 0.09f, 0.035f, 0.002f, true); p.Tube(Nickel, V(w * 0.36f, y + 0.09f, -d / 2), V(w * 0.36f, y + 0.09f, -d / 2 - 0.018f), 0.009f, 8); } Magazines(p, -w * 0.1f, h, 0, seed); }

            /// An office copier with paper trays, a control screen and a page in the feeder.
            static void Copier(Pen p, float w, float h, float d, int seed) { var g = Pt("#DADDDD", 0.45f); var dk = Pt("#3A4048", 0.4f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Caster(p, e * (w / 2 - 0.08f), f * (d / 2 - 0.08f), 0.03f); Soft(p, g, 0, h * 0.34f, 0, w, h * 0.56f, d, 0.02f); for (int i = 0; i < 3; i++) { p.Box(g, 0, h * (0.15f + i * 0.15f), -d / 2 - 0.006f, w - 0.05f, h * 0.135f, 0.014f, true); p.Box(dk, 0, h * (0.19f + i * 0.15f), -d / 2 - 0.0135f, 0.2f, 0.025f, 0.004f, true); } p.Box(dk, 0, h * 0.68f, 0.03f, w - 0.02f, h * 0.1f, d - 0.06f); p.Box(Pt("#FBFBF8", 0.2f), -0.02f, h * 0.655f, -0.03f, w * 0.44f, 0.012f, d * 0.6f, true); Soft(p, g, 0, h * 0.78f, 0, w, h * 0.12f, d, 0.02f); Soft(p, g, -w * 0.05f, h * 0.89f, 0.03f, w * 0.86f, h * 0.1f, d * 0.82f, 0.025f); p.Box(Pt("#FBFBF8", 0.2f), -w * 0.18f, h * 0.955f, 0.02f, 0.22f, 0.014f, 0.3f, true); var s = Lean(p, w * 0.3f, h * 0.86f, -d / 2 - 0.02f, 0, 40); Soft(s, dk, 0, 0, 0, 0.26f, 0.17f, 0.03f, 0.01f); s.Box(Glow("#BFE3F2"), 0, 0, -0.016f, 0.2f, 0.12f, 0.002f, true); s.Box(Glow("#2F9E62"), 0.05f, -0.03f, -0.018f, 0.05f, 0.03f, 0.002f, true); }

            static void WaterCooler(Pen p, float w, float h, float d, int seed) { var g = Pt("#E8EBEA", 0.5f); float b = h * 0.7f, r = w * 0.4f; Soft(p, g, 0, b / 2, 0, w, b, d, 0.03f); p.Box(Dark, 0, b * 0.8f, -d / 2 - 0.002f, w * 0.72f, b * 0.24f, 0.006f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Pt(e < 0 ? "#2D6CDF" : "#D9473B", 0.5f), e * 0.06f, b * 0.86f, -d / 2 - 0.035f, 0.035f, 0.03f, 0.06f, true); p.Tube(Nickel, V(e * 0.06f, b * 0.85f, -d / 2 - 0.045f), V(e * 0.06f, b * 0.8f, -d / 2 - 0.045f), 0.008f, 7); } p.Box(Nickel, 0, b * 0.68f, -d / 2 - 0.04f, w * 0.6f, 0.012f, 0.1f, true); var water = Pt("#9CCBE0", 0.92f); p.Cyl(water, 0, b, 0, r * 0.4f, 0.05f, 16); p.K.Cyl(water, p.P(0, b + 0.05f, 0), r * 0.5f, 0.06f, 24, true, 0.5f, r); p.Cyl(water, 0, b + 0.11f, 0, r, h - b - 0.15f, 24); foreach (var y in new[] { 0.15f, 0.22f }) p.Cyl(water, 0, b + y, 0, r * 1.03f, 0.012f, 24); p.K.Dome(water, p.P(0, h - 0.04f, 0), r, 0.04f, 24, 3); for (int i = 0; i < 6; i++) p.Cyl(White, w / 2 + 0.045f, b * 0.6f + i * 0.02f, -0.02f, 0.026f, 0.07f, 10, 0.034f); }

            static void FlagStand(Pen p, float w, float h, float d, int seed) { p.Cyl(Brass, 0, 0, 0, 0.15f, 0.03f, 24, 0.13f); p.Cyl(Brass, 0, 0.03f, 0, 0.05f, 0.05f, 16, 0.03f); p.Tube(Sf("timber", "#7A4E2E"), V(0, 0.05f, 0), V(0, h - 0.08f, 0), 0.015f, 10); Globe(p.K, Brass, p.P(0, h - 0.04f, 0), 0.04f); var a = Cloth(Look.Front); var b = Cloth(Look.Accent); for (int i = 0; i < 6; i++) { float x = 0.04f + i * 0.06f, drop = i * 0.07f; p.Box(i < 2 ? b : a, x, h - 0.14f - drop * 0.6f - (h * 0.44f) / 2, (i % 2 == 0 ? -1 : 1) * 0.02f, 0.075f, h * 0.44f - drop * 0.35f, 0.012f); } p.Box(Pt("#D8B24A", 0.4f), 0.19f, h * 0.36f, 0, 0.34f, 0.02f, 0.05f); }

            /// A whiteboard someone's been planning on: boxes, arrows, a chart and sticky notes. Back at z = 0.
            static void Whiteboard(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Pt("#FAFBFA", 0.75f), 0, h / 2, -0.012f, w, h, 0.02f, true); foreach (int e in new[] { -1, 1 }) { p.Box(Nickel, e * w / 2, h / 2, -0.016f, 0.03f, h + 0.03f, 0.032f, true); p.Box(Nickel, 0, h / 2 + e * h / 2, -0.016f, w, 0.03f, 0.032f, true); } p.Box(Nickel, 0, -0.01f, -0.05f, w * 0.5f, 0.012f, 0.08f, true); string[] ink = { "#2B5CB8", "#C8322B", "#2F8F56", "#26282C" }; for (int i = 0; i < 4; i++) p.Tube(Pt(ink[i], 0.4f), V(-w * 0.16f + i * 0.13f, 0.006f, -0.05f), V(-w * 0.16f + i * 0.13f + 0.1f, 0.006f, -0.05f), 0.008f, 7);
                void L(string c, float x0, float y0, float x1, float y1) => p.Tube(Pt(c, 0.2f), V(x0 * w, y0 * h, -0.0225f), V(x1 * w, y1 * h, -0.0225f), 0.0045f, 4); void B(string c, float x, float y, float sw, float sh) { L(c, x - sw, y - sh, x + sw, y - sh); L(c, x - sw, y + sh, x + sw, y + sh); L(c, x - sw, y - sh, x - sw, y + sh); L(c, x + sw, y - sh, x + sw, y + sh); for (int i = 0; i < 2; i++) L("#26282C", x - sw * 0.7f, y + sh * (0.35f - i * 0.7f), x + sw * (0.6f - i * 0.3f), y + sh * (0.35f - i * 0.7f)); }
                B(ink[0], -0.36f, 0.72f, 0.08f, 0.1f); B(ink[2], -0.12f, 0.72f, 0.08f, 0.1f); B(ink[1], -0.24f, 0.36f, 0.08f, 0.1f); L("#26282C", -0.28f, 0.72f, -0.21f, 0.72f); L("#26282C", -0.36f, 0.62f, -0.27f, 0.47f); L("#26282C", -0.12f, 0.62f, -0.21f, 0.47f);
                L("#26282C", 0.06f, 0.25f, 0.06f, 0.85f); L("#26282C", 0.06f, 0.25f, 0.3f, 0.25f); float[] y = { 0.32f, 0.42f, 0.38f, 0.56f, 0.6f, 0.78f }; for (int i = 0; i < 5; i++) L(ink[1], 0.07f + i * 0.044f, y[i], 0.114f + i * 0.044f, y[i + 1]); for (int i = 0; i < 6; i++) { var q = Lean(p, w * (0.36f + (i % 2) * 0.075f), h * (0.78f - i / 2 * 0.24f), -0.024f, (i * 5 % 7 - 3) * 2); q.Box(Pt(i % 3 == 0 ? "#F7E48A" : i % 3 == 1 ? "#F4A9B8" : "#A9DCC0", 0.1f), 0, 0, 0, 0.1f, 0.1f, 0.003f, true); q.Box(Pt("#4A4A50", 0.1f), 0, 0.02f, -0.002f, 0.06f, 0.006f, 0.001f, true); q.Box(Pt("#4A4A50", 0.1f), -0.008f, 0, -0.002f, 0.045f, 0.006f, 0.001f, true); }
            }

            // ---------- The pharmacy ----------

            /// A two-sided store aisle: four shelves a side of boxes, bottles and tubes with price strips.
            static void Gondola(Pen p, float w, float h, float d, int seed)
            {
                var white = Pt("#EFF1EE", 0.5f); var trim = Paintish(Look.Front); p.Box(trim, 0, 0.06f, 0, w, 0.12f, d); p.Box(white, 0, h / 2, 0, w, h, 0.03f); foreach (int e in new[] { -1, 1 }) p.Box(white, e * (w / 2 - 0.015f), h / 2, 0, 0.03f, h, d * 0.94f); p.Box(trim, 0, h - 0.05f, 0, w, 0.12f, 0.08f, true); string[] c = Look.Stock ?? Goods;
                foreach (int f in new[] { -1, 1 })
                {
                    var q = At(p, 0, 0, 0, f < 0 ? 0 : 180); int rows = Mathf.Max(3, Mathf.RoundToInt((h - 0.2f) / 0.38f)); float step = (h - 0.22f) / rows;
                    for (int r = 0; r < rows; r++)
                    {
                        float y = 0.13f + r * step; q.Box(white, 0, y, -d / 4, w - 0.03f, 0.02f, d / 2 - 0.02f, true); q.Box(Pt("#F6D85A", 0.3f), 0, y - 0.004f, -d / 2 + 0.008f, w - 0.04f, 0.034f, 0.006f, true); for (float x = -w / 2 + 0.16f; x < w / 2 - 0.1f; x += 0.25f) q.Box(White, x, y - 0.004f, -d / 2 + 0.004f, 0.07f, 0.026f, 0.003f, true);
                        var rng = new System.Random(seed * 31 + r * 7 + f); float px = -w / 2 + 0.06f;
                        while (px < w / 2 - 0.1f)
                        {
                            int kind = rng.Next(4), many = 2 + rng.Next(3); string hex = c[rng.Next(c.Length)], cap = c[rng.Next(c.Length)]; float pw = kind == 1 ? 0.06f : kind == 2 ? 0.045f : 0.085f + rng.Next(3) * 0.015f, ph = Mathf.Min(step - 0.09f, 0.13f + rng.Next(4) * 0.035f); var m = Pt(hex, 0.45f);
                            for (int i = 0; i < many && px + pw < w / 2 - 0.04f; i++, px += pw + 0.006f)
                            {
                                float x = px + pw / 2, z = -d / 4 - 0.02f;
                                if (kind == 1) { q.Cyl(m, x, y + 0.01f, z - 0.03f, pw * 0.46f, ph * 0.78f, 12); q.Cyl(Pt(cap, 0.4f), x, y + 0.01f + ph * 0.78f, z - 0.03f, pw * 0.3f, ph * 0.2f, 10); q.Box(White, x, y + ph * 0.42f, z - 0.03f - pw * 0.45f, pw * 0.7f, ph * 0.3f, 0.006f, true); }
                                else if (kind == 2) { q.Box(m, x, y + 0.01f + ph * 0.45f, z - 0.05f, pw * 0.85f, ph * 0.9f, 0.022f, true); q.Cyl(White, x, y + 0.01f, z - 0.05f, pw * 0.36f, 0.025f, 9); }
                                else { q.Box(m, x, y + 0.01f + ph / 2, z, pw - 0.004f, ph, d / 2 - 0.09f); q.Box(White, x, y + 0.01f + ph * 0.62f, z - (d / 2 - 0.09f) / 2 - 0.002f, pw * 0.76f, ph * 0.28f, 0.002f, true); q.Box(Pt(cap, 0.4f), x, y + 0.01f + ph * 0.25f, z - (d / 2 - 0.09f) / 2 - 0.002f, pw * 0.76f, ph * 0.1f, 0.002f, true); }
                            }
                            px += 0.03f;
                        }
                    }
                }
            }

            /// Wall shelves of amber bottles and white jars, for behind a dispensing bench. Back at z = 0.
            static void PillShelf(Pen p, float w, float h, float d, int seed)
            {
                var wood = Pt("#F1F2EE", 0.5f); p.Box(wood, 0, h / 2, -0.01f, w, h, 0.02f); foreach (int e in new[] { -1, 1 }) p.Box(wood, e * (w / 2 - 0.012f), h / 2, -d / 2, 0.024f, h, d); int cols = Mathf.Max(1, Mathf.RoundToInt(w / 1.2f)); for (int i = 1; i < cols; i++) p.Box(wood, -w / 2 + w * i / cols, h / 2, -d / 2, 0.02f, h, d); int rows = Mathf.Max(2, Mathf.RoundToInt(h / 0.3f)); var amber = Pt("#C2702A", 0.85f); string[] c = Look.Stock ?? Goods;
                for (int r = 0; r <= rows; r++) { float y = h * r / rows; p.Box(wood, 0, y, -d / 2, w, 0.02f, d, true); if (r == rows) break; for (float x = -w / 2 + 0.07f; x < w / 2 - 0.05f; x += 0.085f) { int i = Mathf.RoundToInt(x * 23) + r * 5 + seed; i = Mathf.Abs(i); if (i % 11 == 0) continue; float bh = 0.1f + (i % 3) * 0.025f; if (i % 5 == 4) { p.Box(Pt(c[i % c.Length], 0.4f), x, y + 0.01f + bh * 0.6f, -d / 2, 0.066f, bh * 1.2f, d * 0.6f); p.Box(White, x, y + 0.01f + bh * 0.7f, -d * 0.8f - 0.002f, 0.05f, bh * 0.4f, 0.002f); } else { p.Cyl(i % 5 == 3 ? White : amber, x, y + 0.01f, -d * 0.6f, 0.032f, bh, 12); p.Cyl(i % 5 == 3 ? Pt("#2FA36B", 0.4f) : White, x, y + 0.01f + bh, -d * 0.6f, 0.033f, 0.024f, 12); p.Box(White, x, y + 0.01f + bh * 0.5f, -d * 0.6f - 0.031f, 0.044f, bh * 0.5f, 0.004f, true); } } }
            }

            static void PillTray(Pen p, float w, float h, float d, int seed) { Soft(p, Pt("#3F7FC0", 0.6f), 0, 0.01f, 0, w, 0.02f, d, 0.008f); foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#3F7FC0", 0.6f), e * w * 0.49f, 0.024f, 0, 0.01f, 0.03f, d); p.Box(Pt("#3F7FC0", 0.6f), 0, 0.024f, e * d * 0.49f, w, 0.03f, 0.01f); } for (int i = 0; i < 26; i++) { float x = -w * 0.38f + (i * 7 % 13) * w * 0.05f, z = -d * 0.36f + (i * 5 % 9) * d * 0.085f; p.K.Dome(Pt(i % 5 == 0 ? "#E8574A" : "#F8F8F4", 0.5f), p.P(x, 0.02f, z), 0.009f, 0.007f, 8, 2); } var s = At(p, w * 0.3f, 0.03f, 0, 30); s.Box(Steel, 0, 0, 0, 0.022f, 0.004f, 0.18f, true); foreach (int i in new[] { 0, 1, 2 }) { p.Cyl(Pt("#C2702A", 0.85f), w * 0.68f + i * 0.08f, 0, 0.05f - i * 0.02f, 0.03f, 0.09f, 12); p.Cyl(White, w * 0.68f + i * 0.08f, 0.09f, 0.05f - i * 0.02f, 0.032f, 0.022f, 12); } }

            static void PaperBags(Pen p, float w, float h, float d, int seed) { for (int i = 0; i < 3; i++) { var q = At(p, (i - 1) * w * 0.33f, 0, (i % 2) * 0.03f, i * 8 - 8); float bh = h * (0.8f + (i % 2) * 0.2f); q.Box(Pt("#F2EDE0", 0.15f), 0, bh / 2, 0, w * 0.27f, bh, d * 0.7f); q.Box(Pt("#E4DCCB", 0.15f), 0, bh - 0.012f, -d * 0.02f, w * 0.275f, 0.024f, d * 0.72f); q.Box(Pt("#2FA36B", 0.3f), 0, bh * 0.5f, -d * 0.352f, 0.06f, 0.02f, 0.002f); q.Box(Pt("#2FA36B", 0.3f), 0, bh * 0.5f, -d * 0.353f, 0.02f, 0.06f, 0.002f); q.Box(White, 0, bh * 0.8f, -d * 0.353f, 0.08f, 0.05f, 0.003f, true); } }
        }
    }
}
