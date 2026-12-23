using System;
using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        // ---------- The stands along Sunset Pier ----------

        /// Name, main color, second color. The first is the ring toss you can play (LifePalm).
        static readonly (string name, string a, string b)[] PierBooths =
        {
            ("RING TOSS", "#D8433B", "#FBF3E2"), ("LEMONADE", "#F2B91D", "#FFFBEA"), ("CHURROS", "#2FA56F", "#FBF3E2"), ("POPCORN", "#3A6FC4", "#FBF3E2"),
            ("ICE CREAM", "#E27299", "#FFF6EE"), ("TAFFY", "#D8433B", "#FFF1D6"), ("BEACH HATS", "#F2B91D", "#FBF3E2"), ("SHAVED ICE", "#1FA3A8", "#F4FBFA"),
        };

        /// Clapboard stands with an open counter, striped awning, bulbs and stock you can make out from the deck.
        void PierBoothRow(Transform g)
        {
            var k = new Kit { Chart = true };
            for (int i = 0; i < PierBooths.Length; i++)
            {
                float z = -672 - i * 18; bool west = i % 2 == 0;
                float x = PierX + (west ? -PierHalf + 1.4f : PierHalf - 1.4f), yaw = west ? 90 : 270;
                var p = new Pen(k, x, z, yaw);
                PierBooth(p, i);
                var (name, a, _) = PierBooths[i];
                Sign(p.P(0, 3.42f, 0.98f), yaw, name, a, 2.9f, 0.56f, g);
                Sign(p.P(0.42f, 1.75f, -1.17f), yaw + 180, name, a, 1.9f, 0.45f, g);
                Solids.Add(new Rect(x - 1.1f, z - 1.7f, 2.2f, 3.4f));
            }
            k.Build(g, "Pier stands");
        }

        /// Local space: the counter faces +z, 3.4 long in x, 2.2 deep in z.
        static void PierBooth(Pen p, int kind)
        {
            var (_, hexA, hexB) = PierBooths[kind];
            Material a = Pt(hexA, 0.35f), b = Pt(hexB, 0.3f), board = Pt("#F3EEE2", 0.25f), gap = Pt("#CFC8B8", 0.2f), trim = Pt("#FFFFFF", 0.35f), wood = Pt("#9A6B42", 0.35f), dark = Pt("#3B2C22", 0.2f), steel = Pt("#C9CDD2", 0.75f);
            const float W = 1.7f, D = 1.1f, Sill = 1.0f, Top = 2.6f;
            // Lapped boards on the back and both ends, painted color up to the sill.
            void Boards(float cx, float cz, float len, bool along, float y0, float y1, int outward)
            {
                for (float y = y0; y < y1 - 0.01f; y += 0.2f)
                {
                    float h = Mathf.Min(0.185f, y1 - y); var m = y < Sill - 0.05f ? a : board;
                    if (along) p.Box(m, cx, y + h / 2, cz + outward * 0.012f, len, h, 0.05f); else p.Box(m, cx + outward * 0.012f, y + h / 2, cz, 0.05f, h, len);
                }
                if (along) p.Box(gap, cx, (y0 + y1) / 2, cz, len, y1 - y0, 0.04f); else p.Box(gap, cx, (y0 + y1) / 2, cz, 0.04f, y1 - y0, len);
            }
            Boards(0, -D + 0.04f, W * 2 - 0.1f, true, 0.1f, Top, -1);
            Boards(-W + 0.04f, 0, D * 2 - 0.1f, false, 0.1f, Top, -1);
            Boards(W - 0.04f, 0, D * 2 - 0.1f, false, 0.1f, Top, 1);
            Boards(0, D - 0.12f, W * 2 - 0.1f, true, 0.1f, Sill, 1);
            p.Box(b, 0, 2.42f, D - 0.1f, W * 2 - 0.1f, 0.36f, 0.06f, true);
            p.Box(dark, 0, 0.05f, 0, W * 2 + 0.04f, 0.1f, D * 2 + 0.04f);
            p.Box(wood, 0, 0.12f, 0, W * 2 - 0.12f, 0.04f, D * 2 - 0.12f);
            foreach (int ex in new[] { -1, 1 })
                foreach (int ez in new[] { -1, 1 }) p.Box(trim, ex * (W - 0.03f), Top / 2 + 0.05f, ez * (D - 0.03f), 0.12f, Top - 0.05f, 0.12f);
            // Back door and an end window with a flower box.
            p.Box(trim, -1.15f, 0.99f, -D - 0.02f, 0.86f, 1.86f, 0.05f); p.Box(a, -1.15f, 0.98f, -D - 0.045f, 0.72f, 1.74f, 0.04f);
            foreach (var y in new[] { 0.55f, 1.4f }) p.Box(b, -1.15f, y, -D - 0.066f, 0.5f, 0.6f, 0.015f);
            p.Ball(steel, -0.87f, 0.95f, -D - 0.09f, 0.035f);
            foreach (int e in new[] { -1, 1 })
            {
                p.Box(trim, e * (W + 0.02f), 1.7f, 0, 0.05f, 0.9f, 1.0f); p.Box(Pt("#5D8AA3", 0.85f), e * (W + 0.042f), 1.7f, 0, 0.02f, 0.76f, 0.86f);
                p.Box(trim, e * (W + 0.055f), 1.7f, 0, 0.02f, 0.76f, 0.04f); p.Box(trim, e * (W + 0.055f), 1.7f, 0, 0.02f, 0.04f, 0.86f);
                p.Box(wood, e * (W + 0.13f), 1.17f, 0, 0.2f, 0.16f, 1.0f);
                for (int i = 0; i < 9; i++)
                {
                    float z = -0.42f + i * 0.105f;
                    p.Ball(Pt("#3F8A45", 0.2f), e * (W + 0.13f), 1.23f, z, 0.075f, 6); p.Ball(i % 2 == 0 ? a : b, e * (W + 0.15f), 1.29f + i % 3 * 0.015f, z, 0.042f, 6);
                }
            }
            // The counter, with brackets under it.
            p.Box(wood, 0, Sill + 0.03f, D + 0.02f, W * 2 + 0.06f, 0.06f, 0.52f, true);
            foreach (var x in new[] { -1.3f, 0, 1.3f }) p.Tube(trim, V(x, 0.72f, D - 0.08f), V(x, Sill, D + 0.22f), 0.022f);
            // Roof: a pitched cap, and a striped awning with a scalloped edge over the counter.
            p.Box(a, 0, Top + 0.06f, 0, W * 2 + 0.36f, 0.12f, D * 2 + 0.3f, true); p.Box(trim, 0, Top + 0.14f, 0, W * 2 + 0.24f, 0.05f, D * 2 + 0.18f);
            p.Box(gap, 0, Top + 0.2f, 0, W * 2, 0.08f, D * 2 - 0.1f);
            const int Stripes = 14; float sw = (W * 2 + 0.3f) / Stripes;
            for (int i = 0; i < Stripes; i++)
            {
                var m = i % 2 == 0 ? a : b; float x0 = -W - 0.15f + i * sw, x1 = x0 + sw, zi = D, zo = D + 0.85f, yi = Top - 0.02f, yo = Top - 0.4f;
                p.K.Face(m, p.P(x0, yi, zi), p.P(x1, yi, zi), p.P(x1, yo, zo), p.P(x0, yo, zo), Vector2.one); p.K.Face(m, p.P(x1, yi, zi), p.P(x0, yi, zi), p.P(x0, yo, zo), p.P(x1, yo, zo), Vector2.one);
                p.Box(m, (x0 + x1) / 2, yo - 0.05f, zo, sw, 0.11f, 0.02f, true); for (int q = 0; q < 6; q++) { float u = Mathf.PI * (1 + q / 6f), v = Mathf.PI * (1 + (q + 1) / 6f), mx = (x0 + x1) / 2, my = yo - 0.1f, r = sw / 2; Vector3 c0 = p.P(mx, my, zo), c1 = p.P(mx + Mathf.Cos(u) * r, my + Mathf.Sin(u) * r * 0.8f, zo), c2 = p.P(mx + Mathf.Cos(v) * r, my + Mathf.Sin(v) * r * 0.8f, zo); p.K.Tri(m, c0, c1, c2, Vector2.zero, Vector2.zero, Vector2.zero); p.K.Tri(m, c0, c2, c1, Vector2.zero, Vector2.zero, Vector2.zero); }
            }
            foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(e * (W + 0.1f), 1.75f, D - 0.05f), V(e * (W + 0.1f), Top - 0.41f, D + 0.83f), 0.016f);
            // The name board on the roof, with bulbs round it.
            p.Box(trim, 0, 3.42f, 0.9f, 3.16f, 0.78f, 0.08f, true); foreach (var x in new[] { -1.2f, 1.2f }) { p.Box(wood, x, 2.95f, 0.88f, 0.08f, 0.55f, 0.06f); p.Tube(wood, V(x, 3.3f, 0.86f), V(x, 2.8f, 0.2f), 0.025f); }
            var bulb = Shapes.Glow(Shapes.Hex("#FFE6A8"));
            for (int i = 0; i <= 14; i++) foreach (var y in new[] { 3.075f, 3.765f }) p.Ball(bulb, -1.5f + i * 3f / 14, y, 0.95f, 0.028f, 6);
            foreach (var x in new[] { -1f, 0, 1f }) { p.Tube(dark, V(x, Top, 0.4f), V(x, 2.38f, 0.4f), 0.008f); p.Cyl(a, x, 2.3f, 0.4f, 0.13f, 0.1f, 12, 0.03f); p.Ball(bulb, x, 2.25f, 0.4f, 0.05f); }
            // Inside: a colored back wall with two shelves.
            p.Box(b, 0, 1.4f, -D + 0.09f, W * 2 - 0.2f, 2.3f, 0.02f);
            foreach (var y in new[] { 1.3f, 1.8f }) p.Box(wood, 0, y, -D + 0.25f, W * 2 - 0.3f, 0.035f, 0.32f, true);
            // Till, menu board on an easel, bin.
            p.Box(dark, 1.36f, Sill + 0.13f, D - 0.05f, 0.26f, 0.14f, 0.24f); p.Box(Pt("#8FD3E8", 0.8f), 1.36f, Sill + 0.26f, D - 0.12f, 0.22f, 0.13f, 0.02f);
            p.Tube(wood, V(-1.95f, 0, D + 0.45f), V(-1.95f, 1.1f, D + 0.3f), 0.02f); p.Tube(wood, V(-1.5f, 0, D + 0.45f), V(-1.5f, 1.1f, D + 0.3f), 0.02f); p.Tube(wood, V(-1.72f, 0, D + 0.05f), V(-1.72f, 1.05f, D + 0.3f), 0.02f);
            p.Box(dark, -1.725f, 0.72f, D + 0.375f, 0.5f, 0.62f, 0.02f);
            for (int i = 0; i < 5; i++) { p.Box(i == 0 ? a : b, -1.78f + (i == 0 ? 0.05f : 0), 0.95f - i * 0.1f, D + 0.39f, i == 0 ? 0.36f : 0.26f, i == 0 ? 0.045f : 0.022f, 0.006f); if (i > 0) p.Box(b, -1.55f, 0.95f - i * 0.1f, D + 0.39f, 0.07f, 0.022f, 0.006f); }
            p.Cyl(Pt("#2F5E4E", 0.4f), 2.02f, 0, D - 0.3f, 0.23f, 0.8f, 14, 0.26f); p.Cyl(steel, 2.02f, 0.8f, D - 0.3f, 0.27f, 0.05f, 14); p.Cyl(dark, 2.02f, 0.851f, D - 0.3f, 0.15f, 0.004f, 14);
            Stock(p, kind, Sill + 0.06f, D, a, b, steel, dark, wood);
        }

        static void Stock(Pen p, int kind, float y, float d, Material a, Material b, Material steel, Material dark, Material wood)
        {
            string[] candy = { "#E2463F", "#FFD166", "#3DBE7B", "#4F8FE0", "#E86AAE", "#F28C3A" };
            Material C(int i) => Pt(candy[((i % 6) + 6) % 6], 0.5f);
            float back = -d + 0.25f, low = 1.32f, high = 1.82f;
            void Shelf(Action<float, float, int> put, int n) { for (int s = 0; s < 2; s++) for (int i = 0; i < n; i++) put(-1.4f + i * 2.8f / (n - 1), s == 0 ? low : high, i + s * 2); }
            switch (kind)
            {
                case 0:      // bottles to ring, plush prizes on the shelves
                    for (int r = 0; r < 3; r++) for (int i = 0; i < 9; i++) { float x = -1.1f + i * 0.26f, z = -0.1f + r * 0.24f; p.Cyl(C(i + r), x, 0.75f, z, 0.045f, 0.2f, 8); p.Cyl(C(i + r), x, 0.95f, z, 0.045f, 0.1f, 8, 0.016f); }
                    p.Box(wood, 0, 0.72f, 0.14f, 2.5f, 0.05f, 0.8f);
                    for (int i = 0; i < 3; i++) for (int e = 0; e < 10; e++) { float t = e * Mathf.PI / 5, u = (e + 1) * Mathf.PI / 5; p.Tube(C(i), V(-0.6f + i * 0.3f + Mathf.Cos(t) * 0.08f, y + 0.012f, d + Mathf.Sin(t) * 0.08f), V(-0.6f + i * 0.3f + Mathf.Cos(u) * 0.08f, y + 0.012f, d + Mathf.Sin(u) * 0.08f), 0.01f, 5); }
                    Shelf((x, h, i) => Plush(p, x, h, back, C(i)), 8);
                    break;
                case 1:      // lemonade: two glass jars, cups, a bowl of lemons
                    foreach (var x in new[] { -0.7f, -0.2f }) { p.Cyl(steel, x, y, d, 0.13f, 0.12f); p.Cyl(Pt(x < -0.5f ? "#F7E27A" : "#F2A0AE", 0.85f), x, y + 0.12f, d, 0.13f, 0.32f, 16); p.Cyl(steel, x, y + 0.44f, d, 0.135f, 0.04f, 16); p.Tube(dark, V(x, y + 0.17f, d + 0.12f), V(x, y + 0.17f, d + 0.2f), 0.014f); for (int i = 0; i < 4; i++) p.Ball(Pt("#F5C518", 0.4f), x - 0.06f + i * 0.04f, y + 0.4f, d + 0.1f, 0.03f, 6); }
                    for (int i = 0; i < 4; i++) p.Cyl(b, 0.25f + i * 0.13f, y, d + 0.05f, 0.035f, 0.12f + i % 2 * 0.08f, 10, 0.05f);
                    p.Cyl(wood, 0.95f, y, d, 0.12f, 0.08f, 14, 0.17f); for (int i = 0; i < 9; i++) p.Ball(Pt("#F5C518", 0.4f), 0.95f + Mathf.Cos(i * 0.8f) * 0.09f * (i < 8 ? 1 : 0), y + (i < 8 ? 0.07f : 0.12f), d + Mathf.Sin(i * 0.8f) * 0.09f, 0.045f, 6);
                    Shelf((x, h, i) => { if (i % 2 == 0) p.Cyl(b, x, h, back, 0.05f, 0.3f, 10, 0.06f); else for (int q = 0; q < 3; q++) p.Ball(Pt("#F5C518", 0.4f), x + (q - 1) * 0.08f, h, back, 0.05f, 6); }, 9);
                    break;
                case 2:      // churros standing in a warmer, dips
                    p.Box(steel, -0.4f, y + 0.03f, d, 0.9f, 0.06f, 0.34f); p.Box(steel, -0.4f, y + 0.55f, d, 0.92f, 0.05f, 0.36f, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Tube(steel, V(-0.4f + e * 0.43f, y, d + f * 0.15f), V(-0.4f + e * 0.43f, y + 0.55f, d + f * 0.15f), 0.012f);
                    for (int i = 0; i < 12; i++) p.Tube(Pt("#C5813B", 0.2f), V(-0.76f + i * 0.066f, y + 0.06f, d - 0.05f + i % 3 * 0.05f), V(-0.74f + i * 0.064f, y + 0.42f, d - 0.09f + i % 3 * 0.05f), 0.019f, 6);
                    for (int i = 0; i < 3; i++) { p.Cyl(b, 0.35f + i * 0.2f, y, d + 0.05f, 0.06f, 0.08f, 12, 0.07f); p.Cyl(Pt(new[] { "#4A2A18", "#C98A3C", "#F4E7CC" }[i], 0.7f), 0.35f + i * 0.2f, y + 0.081f, d + 0.05f, 0.06f, 0.004f, 12); }
                    Shelf((x, h, i) => p.Cyl(i % 2 == 0 ? a : b, x, h, back, 0.055f, 0.24f + i % 3 * 0.04f, 10, 0.075f), 10);
                    break;
                case 3:      // the popcorn cart glass box and striped boxes
                    var corn = Pt("#FBE9A8", 0.2f);
                    p.Box(a, -0.45f, y + 0.05f, d, 0.7f, 0.1f, 0.4f); p.Box(a, -0.45f, y + 0.62f, d, 0.74f, 0.08f, 0.44f, true); p.Cyl(Pt("#D9A441", 0.8f), -0.45f, y + 0.66f, d, 0.2f, 0.1f, 14, 0.05f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Box(Pt("#D9A441", 0.8f), -0.45f + e * 0.33f, y + 0.34f, d + f * 0.18f, 0.03f, 0.5f, 0.03f);
                    for (int i = 0; i < 40; i++) p.Ball(corn, -0.73f + i % 8 * 0.08f, y + 0.1f + (i / 8 == 2 ? 0.09f : 0.05f) + i * 7 % 5 * 0.012f, d - 0.13f + i / 8 * 0.065f, 0.045f, 5);
                    p.Ball(steel, -0.45f, y + 0.42f, d, 0.1f, 10); p.Tube(steel, V(-0.45f, y + 0.45f, d), V(-0.45f, y + 0.6f, d), 0.012f);
                    void Bucket(float x, float h, float z, float s) { for (int q = 0; q < 6; q++) p.Box(q % 2 == 0 ? a : b, x + (q - 2.5f) * 0.024f * s, h + 0.1f * s, z, 0.024f * s, 0.2f * s, 0.12f * s); for (int q = 0; q < 6; q++) p.Ball(corn, x + (q % 3 - 1) * 0.045f * s, h + 0.195f * s, z + (q / 3 - 0.5f) * 0.06f * s, 0.035f * s, 5); }
                    for (int i = 0; i < 4; i++) Bucket(0.2f + i * 0.22f, y, d + 0.05f, 1);
                    Shelf((x, h, i) => Bucket(x, h, back, 1.2f), 9);
                    break;
                case 4:      // cones in a rack, tubs, sprinkles
                    for (int i = 0; i < 6; i++) { float x = -1.1f + i * 0.2f; p.K.Cyl(Pt("#D39A57", 0.2f), p.P(x, y + 0.05f, d + 0.05f), 0.012f, 0.16f, 10, true, 0.5f, 0.05f); p.Ball(C(i), x, y + 0.2f, d + 0.05f, 0.06f); if (i % 2 == 1) p.Ball(Pt("#FFF6E4"), x, y + 0.255f, d + 0.05f, 0.05f); p.Ball(Pt("#C1272D", 0.7f), x, y + (i % 2 == 1 ? 0.3f : 0.255f), d + 0.05f, 0.014f, 6); }
                    p.Box(wood, -0.6f, y + 0.1f, d + 0.05f, 1.3f, 0.015f, 0.12f);
                    for (int i = 0; i < 5; i++) { p.Cyl(steel, 0.2f + i * 0.18f, y, d, 0.08f, 0.1f, 12); p.Ball(C(i + 2), 0.2f + i * 0.18f, y + 0.07f, d, 0.07f); }
                    Shelf((x, h, i) => { p.Cyl(Pt("#E9F2F4", 0.85f), x, h, back, 0.06f, 0.2f, 12); p.Cyl(C(i), x, h + 0.02f, back, 0.062f, 0.13f, 12); p.Cyl(steel, x, h + 0.2f, back, 0.062f, 0.03f, 12); }, 11);
                    break;
                case 5:      // jars and trays of wrapped taffy
                    for (int i = 0; i < 6; i++) { float x = -1.2f + i * 0.36f; p.Box(wood, x, y + 0.04f, d + 0.04f, 0.32f, 0.08f, 0.34f); for (int q = 0; q < 12; q++) { float cx = x - 0.1f + q % 4 * 0.066f, cz = d - 0.06f + q / 4 * 0.1f; p.Box(C(i), cx, y + 0.095f, cz, 0.032f, 0.03f, 0.05f); p.Box(b, cx, y + 0.095f, cz, 0.016f, 0.012f, 0.085f); } }
                    Shelf((x, h, i) => { p.Cyl(C(i), x, h, back, 0.085f, 0.22f, 12); p.Cyl(b, x, h + 0.07f, back, 0.087f, 0.08f, 12); p.Cyl(steel, x, h + 0.22f, back, 0.075f, 0.04f, 12); }, 11);
                    break;
                case 6:      // straw hats, sunglasses, folded towels
                    for (int i = 0; i < 4; i++) { float x = -1.1f + i * 0.42f; p.Cyl(Pt("#E3C48A", 0.15f), x, y, d + 0.03f, 0.18f, 0.015f, 18); p.Cyl(Pt("#E3C48A", 0.15f), x, y + 0.015f, d + 0.03f, 0.1f, 0.1f, 16, 0.085f); p.Cyl(C(i), x, y + 0.02f, d + 0.03f, 0.102f, 0.03f, 16); }
                    for (int i = 0; i < 4; i++) { float x = 0.62f + i % 2 * 0.24f, z = d - 0.04f + i / 2 * 0.17f; foreach (int e in new[] { -1, 1 }) { p.Box(dark, x + e * 0.036f, y + 0.03f, z, 0.056f, 0.04f, 0.012f); p.Box(C(i), x + e * 0.068f, y + 0.035f, z - 0.05f, 0.006f, 0.012f, 0.11f); } p.Box(C(i), x, y + 0.045f, z, 0.15f, 0.01f, 0.014f); }
                    Shelf((x, h, i) => { if (h < 1.5f) for (int q = 0; q < 4; q++) p.Box(C(i + q), x, h + 0.03f + q * 0.06f, back, 0.26f, 0.055f, 0.22f); else { p.Cyl(Pt(i % 2 == 0 ? "#E3C48A" : "#F4EFE4", 0.15f), x, h, back, 0.16f, 0.014f, 16); p.Cyl(Pt(i % 2 == 0 ? "#E3C48A" : "#F4EFE4", 0.15f), x, h + 0.014f, back, 0.09f, 0.1f, 14, 0.075f); p.Cyl(C(i), x, h + 0.018f, back, 0.092f, 0.03f, 14); } }, 8);
                    break;
                default:     // shaved ice in cones, pump bottles of syrup
                    for (int i = 0; i < 6; i++) { float x = -1.15f + i * 0.2f; p.K.Cyl(b, p.P(x, y + 0.03f, d + 0.05f), 0.015f, 0.15f, 10, true, 0.5f, 0.06f); p.Ball(C(i), x, y + 0.17f, d + 0.05f, 0.075f, 10); }
                    p.Box(steel, -0.65f, y + 0.09f, d + 0.05f, 1.25f, 0.015f, 0.12f);
                    for (int i = 0; i < 6; i++) { float x = 0.2f + i * 0.15f; p.Cyl(C(i), x, y, d, 0.05f, 0.24f, 10); p.Cyl(dark, x, y + 0.24f, d, 0.02f, 0.07f, 8); p.Tube(dark, V(x, y + 0.31f, d), V(x, y + 0.29f, d + 0.08f), 0.01f); }
                    Shelf((x, h, i) => { p.Cyl(C(i), x, h, back, 0.055f, 0.24f, 10); p.Cyl(b, x, h + 0.24f, back, 0.03f, 0.06f, 8); }, 13);
                    break;
            }
        }

        /// A sitting teddy: belly, head, ears, snout, arms and legs.
        static void Plush(Pen p, float x, float y, float z, Material m)
        {
            var pale = Pt("#FBEBD3", 0.1f); var eye = Pt("#1B1C1F", 0.7f);
            void O(Material c, float dx, float dy, float dz, float r) { var at = p.P(x + dx, y + dy, z + dz); p.K.Dome(c, at, r, r, 8, 3); p.K.Cyl(c, at - Vector3.up * r * 0.7f, r * 0.7f, r * 0.7f, 8, false, 0.5f, r); }
            O(m, 0, 0.09f, 0, 0.09f); O(m, 0, 0.24f, 0.01f, 0.075f); O(pale, 0, 0.09f, 0.035f, 0.065f); O(pale, 0, 0.225f, 0.065f, 0.03f);
            foreach (int e in new[] { -1, 1 }) { O(m, e * 0.055f, 0.3f, 0, 0.028f); O(m, e * 0.09f, 0.13f, 0.05f, 0.032f); O(m, e * 0.06f, 0.035f, 0.1f, 0.038f); O(eye, e * 0.027f, 0.265f, 0.072f, 0.009f); }
        }
    }
}
