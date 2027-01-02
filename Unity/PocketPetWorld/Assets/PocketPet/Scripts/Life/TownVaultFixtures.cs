using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The inner vault's looks: what its walls, floor and ceiling can be made of, the big door, and every upgrade in its three steps.
    public partial class Town
    {
        public static readonly Finish[] VaultWalls =
        {
            new Finish("Black panels", "paint", "#15171B"), new Finish("Brushed steel", "brushed", "#8B929B"), new Finish("Carbon", "weave", "#24272C", 0.5f), new Finish("Poured concrete", "concrete", "#7C7F83"),
            new Finish("White panels", "paint", "#E6E8EB"), new Finish("Gold panels", "brushed", "#B98A3A"), new Finish("Oxblood leather", "leather", "#5A1F22"), new Finish("Dark walnut", "planks", "#3E2A1E"),
        };
        public static readonly Finish[] VaultFloors =
        {
            new Finish("Black mirror", "paint", "#0B0D11"), new Finish("Black marble", "marble", "#2A2C31"), new Finish("White marble", "marble", "#E9E7E2"), new Finish("Polished concrete", "concrete", "#85888C"),
            new Finish("Steel plate", "brushed", "#6E757E"), new Finish("Terrazzo", "terrazzo", "#6C6F75"), new Finish("Dark walnut", "planks", "#4A3222"), new Finish("Red carpet", "carpet", "#6E1F24"),
        };
        public static readonly string[] VaultLamps = { "Hexagons", "Light strips", "Ring lights" };
        public static readonly (string name, string hex)[] VaultGlows = { ("Ice white", "#E4F4FF"), ("Warm gold", "#FFC978"), ("Electric blue", "#4C8DFF"), ("Race red", "#FF3B4E"), ("Violet", "#B06CFF"), ("Mint", "#38E8D0") };
        static Material Sheen(Finish f) => f.Set == "paint" ? Pt(f.Hex, 0.7f) : Of(f);
        public static Color VaultGlow(int i) => Shapes.Hex(VaultGlows[Mathf.Clamp(i, 0, VaultGlows.Length - 1)].hex);

        static Material smoked;
        /// Smoked glass over a second ceiling hung upside down: a black mirror.
        static Material Smoked
        {
            get
            {
                if (smoked != null) return smoked; var c = new Color(0.03f, 0.034f, 0.042f, 0.86f); smoked = new Material(Shapes.Mat(c, 0.93f)) { name = "Smoked floor", color = c };
                if (smoked.HasProperty("_Surface")) { smoked.SetFloat("_Surface", 1); smoked.SetOverrideTag("RenderType", "Transparent"); smoked.renderQueue = 3000; smoked.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); smoked.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); smoked.SetInt("_ZWrite", 0); smoked.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
                return smoked;
            }
        }

        /// One upgrade, standing on the floor with its back at z = deep and its front at z = 0, its middle at x = 0. full: how filled the shelves are.
        public static Transform VaultFix(Transform on, int kind, int level, float full, Color glow)
        {
            var g = new GameObject(VaultUp.All[kind].Name + " " + level).transform; g.SetParent(on, false); new FixMaker(g, VaultUp.All[kind], level, full, glow).Make(kind); return g;
        }

        class FixMaker
        {
            readonly Kit K = new Kit { Chart = true }, Glass = new Kit(); readonly Transform on; readonly int lv; readonly float W, D, full; readonly Material steel, dark, black, glowM, warm, gold, white, wood, screen, red; System.Random rng = new System.Random(5);
            const float H = 2.7f;
            public FixMaker(Transform t, VaultUp u, int level, float fill, Color glow)
            {
                on = t; lv = level; full = Mathf.Clamp01(fill); W = u.W * 0.5f - 0.1f; D = u.D * 0.5f - 0.04f; steel = Sf("brushed", "#9299A2"); dark = Pt("#1C1F24", 0.5f); black = Pt("#0E1013", 0.6f); glowM = Shapes.Glow(glow); warm = Shapes.Glow(Shapes.Hex("#FFC777")); gold = Pt("#E3A72B", 0.85f); white = Pt("#E9EBEE", 0.55f); wood = Sf("planks", "#4A3222"); screen = Shapes.Glow(Shapes.Hex("#1E6FA8")); red = Shapes.Glow(Shapes.Hex("#FF2E3C"));
            }
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => Slab(K, m, x0, x1, y0, y1, z0, z1, under);
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();

            public void Make(int kind)
            {
                switch (kind) { case VaultUp.Cash: Cash(); break; case VaultUp.Wash: Wash(); break; case VaultUp.Gold: Gold(); break; case VaultUp.Fence: Fence(); break; case VaultUp.Stock: Stock(); break; case VaultUp.Security: Security(); break; case VaultUp.Records: Records(); break; case VaultUp.Radio: Radio(); break; }
                if (K.Verts > 0) K.Build(on, "Parts", true, true); if (Glass.Verts > 0) Glass.Build(on, "Glass", false, true);
            }

            /// Bundles of notes with a paper band, in rows along a shelf.
            void Notes(float x0, float x1, float y, float z0, float z1, int high, float part = 1)
            {
                var green = new[] { Pt("#8FAE83", 0.2f), Pt("#7E9F73", 0.2f), Pt("#9DB88F", 0.2f) }; var band = Pt("#F0E6C8", 0.25f); const float w = 0.19f, h = 0.085f; int n = Mathf.Max(1, Mathf.FloorToInt((x1 - x0) / w)); float gap = (x1 - x0 - n * w) / n;
                for (int i = 0; i < n; i++) { int up = Mathf.RoundToInt(high * part + R(-0.49f, 0.49f) * (part < 0.99f ? 1 : 0)); if (up <= 0) continue; float x = x0 + i * (w + gap) + gap / 2, shift = R(0, 0.02f); for (int j = 0; j < up; j++) { float a = y + j * h; B(green[rng.Next(3)], x + 0.006f, x + w - 0.006f, a, a + h - 0.006f, z0 + shift, z1, false); B(band, x + w * 0.36f, x + w * 0.64f, a - 0.001f, a + h - 0.004f, z0 + shift - 0.004f, z1, false); } }
            }
            /// A bar: narrower on top, its short end to the front.
            void Bar(float x, float y, float z, bool across = false, float s = 1)
            {
                float w = 0.036f * s, l = 0.11f * s, h = 0.036f * s, t = 0.75f; Vector3 P(float a, float b, float c) => across ? V(x + c, y + b, z + a) : V(x + a, y + b, z + c); Vector3 a0 = P(-w, 0, -l), a1 = P(w, 0, -l), a2 = P(w, 0, l), a3 = P(-w, 0, l), b0 = P(-w * t, h, -l * 0.92f), b1 = P(w * t, h, -l * 0.92f), b2 = P(w * t, h, l * 0.92f), b3 = P(-w * t, h, l * 0.92f);
                void F(Vector3 p, Vector3 q, Vector3 r, Vector3 o) { if (across) K.Quad(gold, o, r, q, p, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else K.Quad(gold, p, q, r, o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                F(a0, b0, b1, a1); F(a1, b1, b2, a2); F(a3, b3, b0, a0); F(b0, b3, b2, b1); F(a2, b2, b3, a3);
            }
            /// A frame of uprights with shelves between them.
            void Rack(float x0, float x1, float z0, float z1, float top, int shelves, Material m, Material shelf, bool lit, Material light)
            {
                foreach (float x in new[] { x0, x1 - 0.05f }) foreach (float z in new[] { z0, z1 - 0.05f }) B(m, x, x + 0.05f, 0, top, z, z + 0.05f);
                for (int i = 0; i <= shelves; i++) { float y = 0.08f + (top - 0.14f) * i / shelves; B(shelf, x0, x1, y, y + 0.035f, z0, z1); if (lit && i > 0) B(light, x0 + 0.06f, x1 - 0.06f, y - 0.014f, y, z0 + 0.03f, z0 + 0.055f); }
            }
            float ShelfY(float top, int shelves, int i) => 0.08f + (top - 0.14f) * i / shelves + 0.035f;
            void Table(float x0, float x1, float z0, float z1, float h, Material top, Material leg) { B(top, x0, x1, h - 0.045f, h, z0, z1); foreach (float x in new[] { x0 + 0.05f, x1 - 0.11f }) foreach (float z in new[] { z0 + 0.05f, z1 - 0.11f }) B(leg, x, x + 0.06f, 0, h - 0.045f, z, z + 0.06f); }
            void Monitor(float x, float y, float z, float w, float h, int pic, float lean = 0)
            {
                B(black, x - w / 2, x + w / 2, y, y + h, z, z + 0.035f); B(screen, x - w / 2 + 0.018f, x + w / 2 - 0.018f, y + 0.018f, y + h - 0.018f, z - 0.004f, z, false); var line = Shapes.Glow(Shapes.Hex(pic % 3 == 0 ? "#9CF0C0" : pic % 3 == 1 ? "#BFE3FF" : "#FFD27A")); var block = Shapes.Glow(Shapes.Hex("#0F3F63"));
                float ix = x - w / 2 + 0.03f, iw = w - 0.06f, iy = y + 0.03f, ih = h - 0.06f, f = z - 0.007f;
                if (pic % 3 == 2) { for (int i = 0; i < 4; i++) B(block, ix + iw * (0.02f + i * 0.25f), ix + iw * (0.22f + i * 0.25f), iy + ih * 0.08f, iy + ih * (0.3f + 0.14f * ((i * 7 + pic) % 4)), f, z - 0.004f, false); B(line, ix, ix + iw, iy + ih * 0.9f, iy + ih * 0.94f, f, z - 0.004f, false); }
                else { for (int i = 1; i < 4; i++) { B(block, ix, ix + iw, iy + ih * i / 4 - 0.004f, iy + ih * i / 4 + 0.004f, f, z - 0.004f, false); B(block, ix + iw * i / 4 - 0.004f, ix + iw * i / 4 + 0.004f, iy, iy + ih, f, z - 0.004f, false); } for (int i = 0; i < 5; i++) { float a = ix + iw * (((i * 37 + pic * 23) % 90) / 100f + 0.03f), b = iy + ih * (((i * 53 + pic * 31) % 85) / 100f + 0.05f); B(i == 0 ? red : line, a, a + 0.016f, b, b + 0.016f, f - 0.002f, f, false); } }
            }
            void Cab(float x0, float x1, float z0, float z1, float top, int drawers, Material m) { B(m, x0, x1, 0, top, z0, z1); for (int i = 0; i < drawers; i++) { float a = 0.04f + (top - 0.06f) * i / drawers, b = 0.02f + (top - 0.06f) * (i + 1) / drawers; B(steel, x0 + 0.02f, x1 - 0.02f, a, b, z0 - 0.014f, z0, false); B(black, (x0 + x1) / 2 - 0.07f, (x0 + x1) / 2 + 0.07f, b - 0.06f, b - 0.035f, z0 - 0.034f, z0 - 0.014f); } }
            void Chair(float x, float z, Material seat, int face)
            {
                K.Cyl(steel, V(x, 0.04f, z), 0.035f, 0.4f, 10); for (int i = 0; i < 5; i++) { float a = i * 72 * Mathf.Deg2Rad; K.Tube(black, V(x, 0.07f, z), V(x + Mathf.Cos(a) * 0.27f, 0.04f, z + Mathf.Sin(a) * 0.27f), 0.02f, 6); }
                B(seat, x - 0.25f, x + 0.25f, 0.44f, 0.53f, z - 0.25f, z + 0.25f); float back = z + face * 0.24f; B(seat, x - 0.24f, x + 0.24f, 0.58f, 1.12f, back - 0.04f, back + 0.04f); foreach (int s in new[] { -1, 1 }) { B(black, x + s * 0.27f - 0.025f, x + s * 0.27f + 0.025f, 0.68f, 0.71f, z - 0.16f, z + 0.18f); B(black, x + s * 0.27f - 0.015f, x + s * 0.27f + 0.015f, 0.48f, 0.68f, z - 0.02f, z + 0.02f); }
            }

            // ---------- Cash ----------

            void Cash()
            {
                float back = D, front = D - 0.5f; const int S = 5; var gr = Pt("#2A2E35", 0.5f);
                if (lv < 3)
                {
                    float w = lv == 1 ? W * 0.5f : W; int n = lv == 1 ? 1 : 2; for (int k = 0; k < n; k++) { float x0 = lv == 1 ? -w / 2 : -W / 2 + k * (W / 2 + 0.02f), x1 = lv == 1 ? w / 2 : x0 + W / 2 - 0.02f; Rack(x0, x1, front, back, 2.15f, S, steel, gr, lv == 2, glowM); for (int i = 0; i < S; i++) Notes(x0 + 0.08f, x1 - 0.08f, ShelfY(2.15f, S, i), front + 0.06f, back - 0.07f, 3, Mathf.Max(0.3f, full)); }
                    if (lv == 1) { foreach (float x in new[] { -W / 2 + 0.3f, W / 2 - 0.32f }) { B(Sf("leather", "#3A2A20"), x - 0.26f, x + 0.26f, 0, 0.28f, D - 0.42f, D - 0.1f); Notes(x - 0.2f, x + 0.2f, 0.27f, D - 0.38f, D - 0.14f, 1); } return; }
                    Table(-1.15f, 1.15f, 0.02f, 0.52f, 0.92f, steel, dark); foreach (float x in new[] { -0.78f, 0, 0.78f }) Counter(x, 0.92f, 0.27f);
                    return;
                }
                // Floor to ceiling behind glass, in three bays with light running round each.
                B(black, -W / 2, W / 2, 0, 0.1f, front - 0.06f, back); B(black, -W / 2, W / 2, H - 0.1f, H, front - 0.06f, back); B(black, -W / 2, W / 2, 0.1f, H - 0.1f, back - 0.03f, back); float bay = W / 3;
                for (int i = 0; i <= 3; i++) { float x = -W / 2 + bay * i, a = Mathf.Clamp(x - 0.04f, -W / 2, W / 2 - 0.08f); B(black, a, a + 0.08f, 0.1f, H - 0.1f, front - 0.06f, back - 0.03f); B(glowM, a + 0.03f, a + 0.05f, 0.12f, H - 0.12f, front - 0.068f, front - 0.06f, false); }
                for (int i = 0; i < 3; i++) { float x0 = -W / 2 + bay * i + 0.06f, x1 = x0 + bay - 0.12f; for (int s = 0; s < 4; s++) { float y = 0.12f + s * 0.63f; B(gr, x0, x1, y - 0.02f, y, front, back - 0.03f); Notes(x0 + 0.01f, x1 - 0.01f, y, front + 0.03f, back - 0.05f, 7, Mathf.Max(0.35f, full)); B(glowM, x0, x1, y + 0.6f, y + 0.608f, front + 0.005f, front + 0.02f); } Slab(Glass, Pane, x0, x1, 0.1f, H - 0.1f, front - 0.045f, front - 0.035f); }
                B(black, -0.95f, 0.95f, 0, 0.9f, 0.04f, 0.5f); B(steel, -1, 1, 0.9f, 0.94f, 0, 0.54f); B(glowM, -0.9f, 0.9f, 0.05f, 0.065f, 0.03f, 0.04f, false); foreach (float x in new[] { -0.55f, 0.55f }) Counter(x, 0.94f, 0.28f); Notes(-0.2f, 0.2f, 0.94f, 0.14f, 0.4f, 2);
            }
            /// A note counter with a pile going in on top and a counted one below.
            void Counter(float x, float y, float z)
            {
                B(white, x - 0.16f, x + 0.16f, y, y + 0.17f, z - 0.11f, z + 0.16f); B(dark, x - 0.13f, x + 0.13f, y + 0.02f, y + 0.1f, z - 0.16f, z - 0.11f); B(white, x - 0.16f, x + 0.16f, y + 0.17f, y + 0.27f, z + 0.02f, z + 0.16f); B(Shapes.Glow(Shapes.Hex("#48F59A")), x - 0.07f, x + 0.07f, y + 0.19f, y + 0.24f, z + 0.014f, z + 0.02f, false);
                Notes(x - 0.1f, x + 0.1f, y + 0.27f, z + 0.03f, z + 0.14f, 1); B(Pt("#8FAE83", 0.2f), x - 0.09f, x + 0.09f, y + 0.02f, y + 0.07f, z - 0.2f, z - 0.15f); foreach (int s in new[] { -1, 1 }) K.Cyl(dark, V(x + s * 0.12f, y + 0.175f, z - 0.05f), 0.014f, 0.01f, 8);
            }

            // ---------- Wash ----------

            void Wash()
            {
                int n = lv == 1 ? 1 : lv == 2 ? 3 : 4; float w = 0.86f, x0 = lv == 3 ? -W / 2 : -(n * w + (n - 1) * 0.06f) / 2;
                for (int i = 0; i < n; i++) Washer(x0 + w / 2 + i * (w + 0.06f), lv == 3);
                if (lv == 1) { Hamper(-0.95f, 0.95f); Hamper(0.95f, 0.95f); return; }
                if (lv == 2) { Hamper(W / 2 - 0.4f, 0.95f); Table(-0.9f - 1.3f, -0.9f - 0.52f, D - 0.72f, D - 0.1f, 0.9f, steel, dark); Notes(-2.1f, -1.5f, 0.9f, D - 0.55f, D - 0.25f, 2); return; }
                // The line: a pipe along the top with notes drying, a dryer, and a belt that ends in a press.
                float y = 2.35f; K.Tube(steel, V(-W / 2, y, D - 0.5f), V(W / 2, y, D - 0.5f), 0.022f, 10); foreach (float x in new[] { -W / 2 + 0.03f, 0, W / 2 - 0.03f }) K.Tube(steel, V(x, y, D - 0.5f), V(x, H, D - 0.5f), 0.016f, 8); var note = Pt("#9DB88F", 0.2f);
                for (float x = -W / 2 + 0.12f; x < W / 2 - 0.1f; x += 0.17f) { B(note, x, x + 0.13f, y - 0.33f + R(-0.01f, 0.01f), y - 0.03f, D - 0.502f, D - 0.498f); B(white, x + 0.055f, x + 0.075f, y - 0.05f, y + 0.03f, D - 0.512f, D - 0.488f); }
                float a = x0 + 4 * (w + 0.06f) + 0.06f, b = W / 2; B(steel, a, b, 0, 0.72f, D - 0.9f, D - 0.1f); B(black, a + 0.02f, b - 0.02f, 0.72f, 0.75f, D - 0.86f, D - 0.14f); B(dark, a + 0.15f, b - 0.15f, 0.75f, 1.55f, D - 0.34f, D - 0.1f); B(steel, a + 0.1f, b - 0.1f, 1.3f, 1.5f, D - 0.84f, D - 0.1f); K.Cyl(steel, V((a + b) / 2, 0.98f, D - 0.55f), 0.045f, 0.34f, 12); B(steel, a + 0.17f, b - 0.17f, 0.92f, 0.98f, D - 0.78f, D - 0.32f); Notes(a + 0.2f, b - 0.2f, 0.75f, D - 0.72f, D - 0.38f, 2); B(Shapes.Glow(Shapes.Hex("#48F59A")), a + 0.2f, a + 0.3f, 1.37f, 1.43f, D - 0.848f, D - 0.84f, false);
            }
            void Washer(float x, bool tall)
            {
                float f = D - 0.85f, r = 0.27f, cy = 0.62f; B(white, x - 0.42f, x + 0.42f, 0.06f, 1.22f, f, D - 0.04f); B(black, x - 0.4f, x + 0.4f, 0, 0.06f, f + 0.04f, D - 0.06f); B(steel, x - 0.42f, x + 0.42f, 1.02f, 1.2f, f - 0.012f, f, false); B(Shapes.Glow(Shapes.Hex("#48F59A")), x - 0.06f, x + 0.12f, 1.08f, 1.14f, f - 0.016f, f - 0.012f, false); K.Tube(dark, V(x - 0.28f, 1.11f, f - 0.012f), V(x - 0.28f, 1.11f, f - 0.045f), 0.045f, 14);
                // The round door: a chrome ring, the drum behind glass with notes going round in it.
                Hoop(x, cy, f - 0.03f, r, 0.045f, steel, 20); K.Tube(dark, V(x, cy, f - 0.006f), V(x, cy, f - 0.001f), r, 20); var green = Pt("#8FAE83", 0.2f); for (int i = 0; i < 9; i++) { float q = i * 0.7f, d = r * (0.25f + 0.55f * ((i * 5) % 7) / 7f); Vector3 c = V(x + Mathf.Cos(q) * d, cy - 0.04f + Mathf.Sin(q) * d * 0.9f, f - 0.012f); K.Box(green, c, V(0.13f, 0.06f, 0.008f), Quaternion.Euler(0, 0, q * 80), Vector2.one); } Glass.Tube(Pane, V(x, cy, f - 0.045f), V(x, cy, f - 0.04f), r - 0.01f, 20); B(steel, x + r + 0.02f, x + r + 0.06f, cy - 0.07f, cy + 0.07f, f - 0.06f, f);
                if (!tall) return; B(steel, x - 0.42f, x + 0.42f, 1.22f, 1.28f, f, D - 0.04f); Notes(x - 0.36f, x + 0.36f, 1.28f, f + 0.15f, f + 0.45f, 1);
            }
            void Hoop(float x, float y, float z, float r, float thick, Material m, int n) { for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n, b = (i + 1) * 2 * Mathf.PI / n; K.Tube(m, V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), V(x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, z), thick / 2, 8, false); } }
            void Hamper(float x, float z) { var cloth = Sf("weave", "#B9B2A3"); B(cloth, x - 0.3f, x + 0.3f, 0.16f, 0.72f, z - 0.05f, z + 0.4f); foreach (int s in new[] { -1, 1 }) foreach (float q in new[] { z, z + 0.35f }) { K.Tube(steel, V(x + s * 0.29f, 0.08f, q), V(x + s * 0.29f, 0.78f, q), 0.013f, 6); K.Cyl(dark, V(x + s * 0.29f, 0, q), 0.035f, 0.07f, 8); } Notes(x - 0.27f, x + 0.27f, 0.7f, z, z + 0.33f, 2, 0.8f); }

            // ---------- Gold ----------

            void Gold()
            {
                int cap = VaultUp.GoldRoom[lv], have = Mathf.RoundToInt(cap * full);
                if (lv == 1)
                {
                    var pine = Sf("planks", "#B48B5A"); for (int i = 0; i < 5; i++) B(pine, -0.5f, 0.5f, 0.1f, 0.125f, D - 1.02f + i * 0.22f, D - 1.02f + i * 0.22f + 0.15f); foreach (float x in new[] { -0.5f, -0.05f, 0.4f }) B(pine, x, x + 0.1f, 0, 0.1f, D - 1.02f, D + 0.01f - 0.02f);
                    for (int i = 0; i < have; i++) { int l = i / 9, c = i % 9; if (l % 2 == 0) Bar(-0.32f + c % 3 * 0.32f, 0.125f + l * 0.085f, D - 0.84f + c / 3 * 0.28f, true, 2.2f); else Bar(-0.32f + c % 3 * 0.32f, 0.125f + l * 0.085f, D - 0.84f + c / 3 * 0.28f, false, 2.2f); }
                    foreach (float x in new[] { -1.1f, 1.1f }) { K.Cyl(steel, V(x, 0, D - 0.95f), 0.13f, 0.03f, 16); K.Cyl(gold, V(x, 0.03f, D - 0.95f), 0.025f, 0.9f, 10); K.Dome(gold, V(x, 0.93f, D - 0.95f), 0.045f, 0.045f, 12, 4); } K.Tube(Sf("carpet", "#7A1F26"), V(-1.1f, 0.86f, D - 0.95f), V(-0.55f, 0.66f, D - 1.02f), 0.02f, 8); K.Tube(Sf("carpet", "#7A1F26"), V(-0.55f, 0.66f, D - 1.02f), V(0.55f, 0.66f, D - 1.02f), 0.02f, 8); K.Tube(Sf("carpet", "#7A1F26"), V(0.55f, 0.66f, D - 1.02f), V(1.1f, 0.86f, D - 0.95f), 0.02f, 8);
                    B(warm, -0.55f, 0.55f, 0.02f, 0.035f, D - 0.01f, D, false); return;
                }
                int shelves = lv == 2 ? 5 : 8, row = lv == 2 ? 20 : 50, on_ = 0; float front = D - 0.42f, top = lv == 2 ? 2.2f : H; B(black, -W / 2, W / 2, 0, top, D - 0.04f, D); foreach (float x in new[] { -W / 2, W / 2 - 0.07f }) { B(black, x, x + 0.07f, 0, top, front - 0.03f, D - 0.04f); B(warm, x + 0.03f, x + 0.04f, 0.1f, top - 0.1f, front - 0.036f, front - 0.03f, false); } B(black, -W / 2, W / 2, top - 0.05f, top, front - 0.03f, D);
                float step = (top - 0.16f) / shelves, wide = W - 0.2f;
                for (int i = 0; i < shelves; i++)
                {
                    float y = 0.1f + i * step; B(dark, -W / 2 + 0.07f, W / 2 - 0.07f, y - 0.03f, y, front, D - 0.04f); B(warm, -W / 2 + 0.07f, W / 2 - 0.07f, y + step - 0.045f, y + step - 0.032f, front + 0.01f, front + 0.03f); B(warm, -W / 2 + 0.07f, W / 2 - 0.07f, y + step - 0.045f, y + step - 0.035f, D - 0.06f, D - 0.045f);
                    // Two deep and, on the big wall, two high.
                    int cols = row / (lv == 2 ? 1 : 2); for (int c = 0; c < row; c++) { if (on_++ >= have) break; int col = c % cols, high = c / cols; Bar(-wide / 2 + (col + 0.5f) * wide / cols, y + high * 0.055f, front + 0.2f, false, lv == 2 ? 1.9f : 1.5f); }
                }
                if (lv == 3) { B(black, -0.5f, 0.5f, 0, 0.95f, 0.05f, 0.5f); B(gold, -0.52f, 0.52f, 0.95f, 0.975f, 0.03f, 0.52f); B(warm, -0.45f, 0.45f, 0.06f, 0.075f, 0.042f, 0.05f, false); for (int i = 0; i < 6; i++) Bar(-0.16f + (i < 3 ? i * 0.16f : i < 5 ? 0.08f + (i - 3) * 0.16f : 0.16f), 0.975f + (i < 3 ? 0 : i < 5 ? 0.075f : 0.15f), 0.27f, false, 2); }
            }

            // ---------- Fence desk ----------

            void Fence()
            {
                var top = lv == 1 ? Sf("planks", "#7A5535") : wood; var felt = Sf("carpet", "#1F4A35"); float z0 = 0.35f, z1 = 1.0f; B(top, -0.95f, 0.95f, 0.72f, 0.77f, z0, z1); foreach (int s in new[] { -1, 1 }) { B(top, s < 0 ? -0.93f : 0.5f, s < 0 ? -0.5f : 0.93f, 0, 0.72f, z0 + 0.04f, z1 - 0.03f); for (int i = 0; i < 3; i++) { float a = 0.05f + i * 0.22f; B(Sf("planks", "#5A3D28"), s < 0 ? -0.9f : 0.53f, s < 0 ? -0.53f : 0.9f, a, a + 0.2f, z1 - 0.03f, z1 - 0.015f); } } B(top, -0.5f, 0.5f, 0.25f, 0.72f, z0 + 0.04f, z0 + 0.07f);
                B(felt, -0.35f, 0.35f, 0.77f, 0.776f, z0 + 0.08f, z1 - 0.12f); Chair(0, 1.38f, Sf("leather", lv == 3 ? "#5A1F22" : "#2A2624"), 1);
                // A lamp on an arm, a scale with a ring on it, a loupe and a few watches.
                K.Cyl(dark, V(-0.75f, 0.77f, 0.78f), 0.09f, 0.02f, 16); K.Tube(steel, V(-0.75f, 0.79f, 0.78f), V(-0.82f, 1.15f, 0.8f), 0.012f, 8); K.Tube(steel, V(-0.82f, 1.15f, 0.8f), V(-0.5f, 1.3f, 0.68f), 0.012f, 8); K.Tube(dark, V(-0.5f, 1.32f, 0.68f), V(-0.45f, 1.22f, 0.66f), 0.04f, 14, true, 0.085f); K.Tube(warm, V(-0.451f, 1.221f, 0.66f), V(-0.45f, 1.217f, 0.66f), 0.075f, 14);
                B(white, 0.5f, 0.76f, 0.77f, 0.81f, 0.5f, 0.72f); B(steel, 0.53f, 0.73f, 0.815f, 0.822f, 0.56f, 0.71f); B(Shapes.Glow(Shapes.Hex("#48F59A")), 0.58f, 0.68f, 0.785f, 0.8f, 0.496f, 0.5f, false); Hoop(0.63f, 0.845f, 0.63f, 0.02f, 0.006f, gold, 12); K.Dome(Shapes.Glow(Shapes.Hex("#D8F2FF")), V(0.63f, 0.865f, 0.63f), 0.01f, 0.012f, 6, 3);
                for (int i = 0; i < 4; i++) { float x = -0.25f + i * 0.14f; B(black, x - 0.014f, x + 0.014f, 0.776f, 0.782f, 0.5f, 0.74f); K.Cyl(i % 2 == 0 ? gold : steel, V(x, 0.778f, 0.62f), 0.026f, 0.014f, 14); K.Cyl(white, V(x, 0.792f, 0.62f), 0.021f, 0.002f, 14); }
                if (lv == 1) return;
                Rack(-W / 2, -0.5f, D - 0.36f, D, 2.0f, 4, steel, dark, true, glowM); Rack(0.5f, W / 2, D - 0.36f, D, 2.0f, 4, steel, dark, true, glowM);
                var hues = new[] { "#8C6A45", "#3B4A5E", "#6E3A34", "#4E5B46", "#B59A6A" }; foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float x = s < 0 ? -W / 2 + 0.1f : 0.58f, end = s < 0 ? -0.58f : W / 2 - 0.1f; while (x < end - 0.12f) { float w = Mathf.Min(R(0.12f, 0.3f), end - x), h = R(0.1f, 0.34f); float y = ShelfY(2.0f, 4, i); if (rng.Next(4) == 0) { K.Cyl(gold, V(x + w / 2, y, D - 0.19f), 0.05f, 0.04f, 12); K.Cyl(gold, V(x + w / 2, y + 0.04f, D - 0.19f), 0.02f, h * 0.6f, 10, true, 0.5f, 0.06f); } else B(Pt(hues[rng.Next(5)], 0.3f), x, x + w - 0.02f, y, y + h, D - 0.33f, D - 0.06f); x += w; } }
                if (lv == 2) return;
                // The private buyer: panelling, a painting under its own light, a glass case with the best of it, and two leather chairs.
                B(wood, -0.5f, 0.5f, 0, H, D - 0.05f, D); foreach (float x in new[] { -0.5f, 0.46f }) B(gold, x, x + 0.04f, 0.1f, H - 0.1f, D - 0.07f, D - 0.05f); B(gold, -0.4f, 0.4f, 1.25f, 1.95f, D - 0.09f, D - 0.05f); B(Pt("#274058", 0.2f), -0.35f, 0.35f, 1.3f, 1.9f, D - 0.096f, D - 0.09f); K.Box(Pt("#D9A441", 0.2f), V(0.1f, 1.7f, D - 0.098f), V(0.16f, 0.16f, 0.004f), Quaternion.Euler(0, 0, 45), Vector2.one); for (int i = 0; i < 5; i++) K.Box(Pt(i % 2 == 0 ? "#3F6B5A" : "#1C2E3F", 0.2f), V(-0.24f + i * 0.12f, 1.38f + (i % 2) * 0.03f, D - 0.0985f), V(0.16f, 0.17f, 0.004f), Quaternion.Euler(0, 0, 30 * (i % 3 - 1)), Vector2.one); K.Tube(gold, V(-0.16f, 2.04f, D - 0.17f), V(0.16f, 2.04f, D - 0.17f), 0.02f, 10); B(warm, -0.15f, 0.15f, 2.016f, 2.022f, D - 0.18f, D - 0.16f);
                B(black, -W / 2, -1.02f, 0, 0.85f, 0.32f, 0.9f); Slab(Glass, Pane, -W / 2, -1.02f, 0.85f, 1.15f, 0.32f, 0.9f); B(glowM, -W / 2 + 0.01f, -1.03f, 0.85f, 0.856f, 0.33f, 0.89f); for (int i = 0; i < 6; i++) K.Dome(Shapes.Glow(Shapes.Hex(new[] { "#FF5C7A", "#6CC7FF", "#8CF0B4" }[i % 3])), V(-W / 2 + 0.1f + i % 3 * 0.11f, 0.86f, 0.47f + i / 3 * 0.24f), 0.028f, 0.03f, 6, 2);
            }

            // ---------- Stock room ----------

            void Brick(float x, float y, float z, int good) { var wrap = Pt(new[] { "#C9B48A", "#D9DDE0", "#5E8BB0", "#3E4247", "#8A5A3C" }[good % 5], 0.45f); B(wrap, x - 0.1f, x + 0.1f, y, y + 0.085f, z, z + 0.28f); B(Pt("#2A2C30", 0.3f), x - 0.022f, x + 0.022f, y + 0.0005f, y + 0.087f, z - 0.002f, z + 0.28f, false); }
            void Stock()
            {
                float front = D - 0.55f;
                if (lv != 2) { float x0 = -W / 2, x1 = lv == 1 ? W / 2 : W / 2; int n = 3; float w = (x1 - x0) / n; for (int k = 0; k < n; k++) { float a = x0 + k * w + 0.02f, b = x0 + (k + 1) * w - 0.02f; Rack(a, b, front, D, lv == 1 ? 2.05f : 2.3f, 4, Pt("#3F4B5A", 0.4f), steel, lv == 3, glowM); for (int i = 0; i < 4; i++) { float y = ShelfY(lv == 1 ? 2.05f : 2.3f, 4, i); int good = k * 2 + i; for (float x = a + 0.17f; x < b - 0.12f; x += 0.215f) { int high = 1 + rng.Next(3); for (int j = 0; j < high; j++) Brick(x, y + j * 0.088f, front + 0.08f, good); } } } }
                if (lv == 1) { foreach (float x in new[] { -1.4f, 0.4f, 1.9f }) { K.Box(Sf("weave", "#2F3A2F"), V(x, 0.17f, 0.42f), V(0.75f, 0.32f, 0.34f), 8 * x); K.Tube(black, V(x - 0.15f, 0.33f, 0.3f), V(x + 0.15f, 0.33f, 0.3f), 0.015f, 6); } return; }
                if (lv == 2)
                {
                    // Steel fridges with glass doors, cold light in them.
                    int n = 5; float w = W / n; var cold = Shapes.Glow(Shapes.Hex("#CFEFFF")); for (int k = 0; k < n; k++)
                    {
                        float a = -W / 2 + k * w + 0.01f, b = a + w - 0.02f; B(steel, a, a + 0.05f, 0, 2.1f, front - 0.1f, D); B(steel, b - 0.05f, b, 0, 2.1f, front - 0.1f, D); B(steel, a, b, 0, 0.14f, front - 0.1f, D); B(steel, a, b, 1.98f, 2.1f, front - 0.1f, D); B(white, a + 0.05f, b - 0.05f, 0.14f, 1.98f, D - 0.03f, D); foreach (float x in new[] { a + 0.055f, b - 0.07f }) B(cold, x, x + 0.015f, 0.18f, 1.94f, front - 0.05f, front - 0.035f);
                        for (int i = 0; i < 4; i++) { float y = 0.2f + i * 0.44f; B(steel, a + 0.05f, b - 0.05f, y - 0.02f, y, front - 0.02f, D - 0.03f); for (float x = a + 0.19f; x < b - 0.14f; x += 0.215f) for (int j = 0; j < 1 + rng.Next(3); j++) Brick(x, y + j * 0.088f, front + 0.05f, k + i); } Slab(Glass, Pane, a + 0.05f, b - 0.05f, 0.14f, 1.98f, front - 0.098f, front - 0.088f); K.Tube(black, V(b - 0.1f, 0.8f, front - 0.14f), V(b - 0.1f, 1.35f, front - 0.14f), 0.012f, 8); B(Shapes.Glow(Shapes.Hex("#48B8F5")), a + w / 2 - 0.07f, a + w / 2 + 0.05f, 2.02f, 2.06f, front - 0.104f, front - 0.1f, false);
                    }
                    return;
                }
                // The hidden wall: shelves of books on rails, slid half aside from what stands behind.
                float f = front - 0.34f; foreach (var (a, b) in new[] { (-W / 2, -W / 2 + 1.5f), (W / 2 - 1.75f, W / 2) })
                {
                    B(wood, a, b, 0, H - 0.06f, f + 0.26f, f + 0.3f); foreach (float x in new[] { a, b - 0.05f }) B(wood, x, x + 0.05f, 0, H - 0.06f, f, f + 0.26f); var covers = new[] { "#5B2A26", "#26394A", "#3C4A30", "#70552F", "#463049", "#22262B" };
                    for (int i = 0; i <= 6; i++) { float y = 0.06f + i * 0.41f; B(wood, a, b, y - 0.03f, y, f, f + 0.26f); if (i == 6) break; for (float x = a + 0.07f; x < b - 0.1f;) { float w = R(0.03f, 0.055f), h = R(0.24f, 0.33f); B(Pt(covers[rng.Next(6)], 0.3f), x, x + w - 0.003f, y, y + h, f + 0.06f, f + 0.25f, false); B(gold, x + 0.004f, x + w - 0.007f, y + h * 0.75f, y + h * 0.78f, f + 0.058f, f + 0.06f, false); x += w; if (rng.Next(14) == 0) x += 0.14f; } }
                }
                B(steel, -W / 2, W / 2, H - 0.06f, H - 0.02f, f - 0.02f, f + 0.32f); B(steel, -W / 2, W / 2, 0, 0.012f, f + 0.08f, f + 0.12f); B(glowM, -W / 2 + 1.52f, W / 2 - 1.77f, H - 0.075f, H - 0.06f, f + 0.1f, f + 0.16f);
            }

            // ---------- Security, records, radio ----------

            void Security()
            {
                B(black, -W / 2, W / 2, 0, 0.7f, D - 0.62f, D - 0.05f); B(steel, -W / 2, W / 2, 0.7f, 0.74f, D - 0.75f, D); B(glowM, -W / 2 + 0.05f, W / 2 - 0.05f, 0.05f, 0.062f, D - 0.628f, D - 0.62f, false); int n = lv == 1 ? 2 : lv == 2 ? 4 : 6;
                int cols = lv == 1 ? 2 : lv == 2 ? 2 : 3; float w = lv == 3 ? 0.72f : 0.8f, h = w * 0.58f; for (int i = 0; i < n; i++) Monitor((i % cols - (cols - 1) / 2f) * (w + 0.03f), 0.98f + i / cols * (h + 0.03f), D - 0.2f, w, h, i); K.Tube(dark, V(0, 0.74f, D - 0.1f), V(0, lv == 1 ? 1.3f : 1.9f, D - 0.1f), 0.035f, 10);
                B(dark, -0.3f, 0.25f, 0.74f, 0.765f, D - 0.68f, D - 0.5f); for (int i = 0; i < 24; i++) B(i == 7 ? red : steel, -0.285f + i % 8 * 0.065f, -0.285f + i % 8 * 0.065f + 0.05f, 0.765f, 0.772f, D - 0.665f + i / 8 * 0.052f, D - 0.665f + i / 8 * 0.052f + 0.04f, false); Chair(0, 0.42f, Sf("leather", "#24262A"), -1);
                if (lv >= 2) { B(dark, 0.6f, 1.0f, 0.74f, 0.9f, D - 0.62f, D - 0.42f); for (int i = 0; i < 4; i++) { K.Cyl(red, V(0.66f + i * 0.09f, 0.9f, D - 0.52f), 0.018f, 0.018f, 10); } B(red, 0.64f, 0.96f, 0.8f, 0.806f, D - 0.624f, D - 0.62f, false); }
                if (lv >= 3) { B(steel, -W / 2, -W / 2 + 0.26f, 0.74f, 1.0f, D - 0.6f, D - 0.3f); foreach (float y in new[] { 0.8f, 0.86f, 0.92f }) B(black, -W / 2 + 0.03f, -W / 2 + 0.23f, y, y + 0.02f, D - 0.604f, D - 0.6f, false); K.Cyl(red, V(-W / 2 + 0.13f, 1.0f, D - 0.45f), 0.05f, 0.08f, 14); }
            }

            void Records()
            {
                float x = -W / 2; Cab(x, x + 0.48f, D - 0.62f, D, 1.32f, 4, Pt("#4B535C", 0.4f)); Cab(x + 0.5f, x + 0.98f, D - 0.62f, D, 1.32f, 4, Pt("#4B535C", 0.4f)); for (int i = 0; i < 5; i++) B(Pt(i % 2 == 0 ? "#D9C79A" : "#CDB986", 0.15f), x + 0.1f + R(0, 0.02f), x + 0.42f, 1.32f + i * 0.02f, 1.338f + i * 0.02f, D - 0.5f, D - 0.15f);
                // The shredder, with a strip of paper halfway in and a clear bin full of it.
                float s = 0.35f; B(dark, s - 0.24f, s + 0.24f, 0.62f, 0.82f, D - 0.6f, D - 0.2f); B(black, s - 0.17f, s + 0.17f, 0.82f, 0.824f, D - 0.42f, D - 0.38f); B(white, s - 0.11f, s + 0.11f, 0.82f, 1.0f, D - 0.402f, D - 0.398f); B(Shapes.Glow(Shapes.Hex("#48F59A")), s + 0.12f, s + 0.15f, 0.72f, 0.74f, D - 0.604f, D - 0.6f, false); B(dark, s - 0.24f, s + 0.24f, 0, 0.05f, D - 0.6f, D - 0.2f); Slab(Glass, Pane, s - 0.23f, s + 0.23f, 0.05f, 0.62f, D - 0.59f, D - 0.21f);
                for (int i = 0; i < 46; i++) { Vector3 a = V(s + R(-0.19f, 0.19f), R(0.07f, 0.5f), D + R(-0.55f, -0.25f)); K.Box(white, a, V(0.007f, 0.13f, 0.002f), Quaternion.Euler(R(0, 180), R(0, 180), R(0, 180)), Vector2.one); } if (lv < 2) return;
                // The furnace: cast iron, a round window with the fire behind it, a pipe up through the ceiling.
                float fx = W / 2 - 0.32f; var iron = Pt("#24211F", 0.35f); B(iron, fx - 0.3f, fx + 0.3f, 0.14f, 1.25f, D - 0.72f, D - 0.06f); B(iron, fx - 0.34f, fx + 0.34f, 1.25f, 1.31f, D - 0.76f, D - 0.03f); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { D - 0.66f, D - 0.14f }) K.Cyl(iron, V(fx + e * 0.24f, 0, z), 0.03f, 0.14f, 8); K.Tube(iron, V(fx, 1.31f, D - 0.4f), V(fx, H + 0.1f, D - 0.4f), 0.09f, 16); Hoop(fx, 1.7f, D - 0.4f, 0.0f, 0.2f, iron, 3);
                float fy = 0.78f, fz = D - 0.72f; K.Tube(Shapes.Glow(Shapes.Hex("#FF7A1E")), V(fx, fy, fz - 0.006f), V(fx, fy, fz), 0.17f, 20); for (int i = 0; i < 6; i++) { float q = fx - 0.11f + i * 0.045f, h = 0.1f + 0.06f * ((i * 3) % 4); K.Tri(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFD24A" : "#FFB02E")), V(q - 0.035f, fy - 0.12f, fz - 0.009f), V(q, fy - 0.12f + h, fz - 0.009f), V(q + 0.035f, fy - 0.12f, fz - 0.009f), Vector2.zero, Vector2.up, Vector2.right); } Hoop(fx, fy, fz - 0.015f, 0.185f, 0.04f, Pt("#A87B44", 0.7f), 20); K.Tube(steel, V(fx + 0.23f, fy - 0.1f, fz - 0.05f), V(fx + 0.23f, fy + 0.1f, fz - 0.05f), 0.014f, 8); B(iron, fx - 0.2f, fx + 0.2f, 0.28f, 0.44f, fz - 0.02f, fz); foreach (float q in new[] { -0.12f, -0.04f, 0.04f, 0.12f }) B(Shapes.Glow(Shapes.Hex("#FF7A1E")), fx + q - 0.02f, fx + q + 0.02f, 0.31f, 0.41f, fz - 0.024f, fz - 0.02f, false); if (lv < 3) return;
                // The inside man: a board of photos and string over the cabinets, and the red phone he calls on.
                B(Sf("weave", "#B08A5A"), x, x + 1.45f, 1.55f, 2.45f, D - 0.05f, D); foreach (float y in new[] { 1.55f, 2.42f }) B(wood, x, x + 1.45f, y, y + 0.03f, D - 0.06f, D); var pins = new List<Vector3>(); for (int i = 0; i < 7; i++) { float px = x + 0.16f + i * 0.19f, py = 1.75f + ((i * 3) % 4) * 0.14f; B(white, px - 0.06f, px + 0.06f, py - 0.08f, py + 0.08f, D - 0.056f, D - 0.05f, false); B(Pt(new[] { "#3E5670", "#6E4A3A", "#4B5B48" }[i % 3], 0.3f), px - 0.05f, px + 0.05f, py - 0.05f, py + 0.07f, D - 0.058f, D - 0.056f, false); pins.Add(V(px, py + 0.08f, D - 0.065f)); } for (int i = 0; i + 1 < pins.Count; i++) K.Tube(Pt("#C8322B", 0.4f), pins[i], pins[i + 1], 0.0035f, 4, false); foreach (var p in pins) K.Dome(red, p, 0.01f, 0.01f, 6, 2);
                B(Pt("#B3202A", 0.7f), x + 0.62f, x + 0.86f, 1.32f, 1.39f, D - 0.46f, D - 0.24f); K.Tube(Pt("#B3202A", 0.7f), V(x + 0.6f, 1.43f, D - 0.35f), V(x + 0.88f, 1.43f, D - 0.35f), 0.022f, 10); foreach (float q in new[] { x + 0.62f, x + 0.86f }) K.Dome(Pt("#B3202A", 0.7f), V(q, 1.4f, D - 0.35f), 0.038f, 0.04f, 10, 4);
            }

            void Radio()
            {
                B(wood, -W / 2, W / 2, 0.7f, 0.74f, D - 0.7f, D); foreach (float x in new[] { -W / 2 + 0.02f, W / 2 - 0.1f }) B(dark, x, x + 0.08f, 0, 0.7f, D - 0.66f, D - 0.04f); B(dark, -W / 2 + 0.1f, W / 2 - 0.1f, 0.3f, 0.7f, D - 0.06f, D - 0.03f);
                void Set(float x, float w) { B(Pt("#2F3430", 0.35f), x, x + w, 0.74f, 1.0f, D - 0.48f, D - 0.12f); B(Shapes.Glow(Shapes.Hex("#FFB347")), x + 0.05f, x + w * 0.55f, 0.89f, 0.95f, D - 0.486f, D - 0.48f, false); for (int i = 0; i < 4; i++) K.Tube(black, V(x + 0.07f + i * 0.09f, 0.815f, D - 0.48f), V(x + 0.07f + i * 0.09f, 0.815f, D - 0.505f), i == 0 ? 0.034f : 0.022f, 12); for (int i = 0; i < 6; i++) B(black, x + w * 0.62f, x + w - 0.04f, 0.8f + i * 0.025f, 0.81f + i * 0.025f, D - 0.484f, D - 0.48f, false); K.Tube(steel, V(x + w - 0.05f, 1.0f, D - 0.16f), V(x + w + 0.04f, 1.75f, D - 0.12f), 0.005f, 5); }
                Set(-1.25f, 0.5f); if (lv < 3) Set(-0.66f, 0.42f); K.Cyl(dark, V(0.1f, 0.74f, D - 0.45f), 0.06f, 0.015f, 14); K.Tube(steel, V(0.1f, 0.75f, D - 0.45f), V(0.12f, 1.0f, D - 0.52f), 0.008f, 6); K.Tube(dark, V(0.12f, 0.98f, D - 0.5f), V(0.12f, 1.05f, D - 0.58f), 0.024f, 12); K.Box(Pt("#2A2C30", 0.4f), V(0.6f, 0.755f, D - 0.45f), V(0.32f, 0.02f, 0.22f), 12); B(white, 0.5f, 0.72f, 0.766f, 0.768f, D - 0.54f, D - 0.38f, false); foreach (float s in new[] { -0.09f, 0.09f }) K.Cyl(black, V(-0.18f + s, 0.74f, D - 0.5f), 0.045f, 0.03f, 14); K.Tube(black, V(-0.27f, 0.77f, D - 0.5f), V(-0.09f, 0.77f, D - 0.38f), 0.01f, 6); Chair(0.1f, 0.38f, Sf("leather", "#3A2A20"), -1);
                if (lv == 2)
                {
                    // The town on a lit board: streets as lines, cars as dots.
                    float a = -1.3f, b = 1.3f, y0 = 1.2f, y1 = 2.5f; B(black, a - 0.05f, b + 0.05f, y0 - 0.05f, y1 + 0.05f, D - 0.07f, D); B(Shapes.Glow(Shapes.Hex("#0C2A3D")), a, b, y0, y1, D - 0.075f, D - 0.07f, false); var street = Shapes.Glow(Shapes.Hex("#4FA3C7")); foreach (float q in new[] { 0.12f, 0.31f, 0.5f, 0.74f, 0.9f }) B(street, a, b, y0 + (y1 - y0) * q - 0.005f, y0 + (y1 - y0) * q + 0.005f, D - 0.079f, D - 0.075f, false); foreach (float q in new[] { 0.06f, 0.2f, 0.33f, 0.47f, 0.6f, 0.78f, 0.93f }) B(street, a + (b - a) * q - 0.005f, a + (b - a) * q + 0.005f, y0, y1, D - 0.079f, D - 0.075f, false); for (int i = 0; i < 9; i++) { float px = a + (b - a) * (0.06f + 0.11f * ((i * 5) % 9)), py = y0 + (y1 - y0) * new[] { 0.12f, 0.31f, 0.5f, 0.74f, 0.9f }[i % 5]; K.Tube(i % 3 == 0 ? red : Shapes.Glow(Shapes.Hex("#6CC7FF")), V(px, py, D - 0.086f), V(px, py, D - 0.079f), 0.022f, 12); }
                }
                if (lv == 3) { B(black, -W / 2, W / 2, 1.1f, H - 0.02f, D - 0.06f, D); for (int i = 0; i < 9; i++) Monitor((i % 3 - 1) * 0.94f, 1.14f + i / 3 * 0.51f, D - 0.1f, 0.9f, 0.48f, i); B(glowM, -W / 2, W / 2, 1.085f, 1.1f, D - 0.07f, D - 0.05f); }
            }
        }

        /// A piece of ceiling with its lights on, tipped toward you.
        public static GameObject LampSample(Transform on, int lamp)
        {
            var g = new GameObject("Sample"); g.transform.SetParent(on, false); var k = new Kit(); var lit = Shapes.Glow(VaultGlow(0)); Slab(k, Pt("#0E1013", 0.6f), -1.2f, 1.2f, 0, 2.4f, 0, 0.1f, true); const float f = -0.02f;
            void S(float x0, float y0, float x1, float y1) => k.Tube(lit, V(x0, y0, f), V(x1, y1, f), 0.035f, 6);
            if (lamp == 0) { const float s = 0.4f; float w = s * 1.7320508f; for (int r = -2; r <= 2; r++) for (int c = -2; c <= 2; c++) { float cx = (c + (r & 1) * 0.5f) * w, cy = 1.2f + r * s * 1.5f; for (int n = 0; n < 6; n++) { float a = (60 * n + 30) * Mathf.Deg2Rad, b = a + 60 * Mathf.Deg2Rad; Vector2 u = new Vector2(cx + Mathf.Cos(a) * s, cy + Mathf.Sin(a) * s), v = new Vector2(cx + Mathf.Cos(b) * s, cy + Mathf.Sin(b) * s); if (Mathf.Abs(u.x) < 1.15f && Mathf.Abs(v.x) < 1.15f && u.y > 0.05f && v.y > 0.05f && u.y < 2.35f && v.y < 2.35f) S(u.x, u.y, v.x, v.y); } } }
            else if (lamp == 1) for (int i = 0; i < 4; i++) S(-0.9f + i * 0.6f, 0.2f, -0.9f + i * 0.6f, 2.2f); else foreach (float r in new[] { 0.5f, 0.95f }) for (int n = 0; n < 24; n++) { float a = n * Mathf.PI / 12, b = a + Mathf.PI / 12; S(Mathf.Cos(a) * r, 1.2f + Mathf.Sin(a) * r, Mathf.Cos(b) * r, 1.2f + Mathf.Sin(b) * r); }
            k.Build(g.transform, "Sample", false, true); g.transform.localRotation = Quaternion.Euler(0, 180, 0); return g;
        }

        /// The ready-made inner vault on its own, every upgrade at this step, for the preview tool and its walk test: the way in at z 0.
        public static BuiltLook VaultPreview(Transform root, int level, int lamp = 0, int glow = 0)
        {
            var p = HomePlan.Strong(); for (int i = 0; i < p.Ups.Length; i++) p.Ups[i] = level; p.StrongStarter(); p.Lamp = lamp; p.Glow = glow; for (int i = 0; i < p.Ups.Length; i++) if (VaultUp.All[i].Stands && !p.PlaceFix(i)) Debug.Log("[vault] no room for " + VaultUp.All[i].Name); p.Clean(); foreach (var q in p.Fixes) if (q.off) Debug.Log("[vault] put away: " + VaultUp.All[q.k].Name + ": " + p.FixNo(q)); var look = BuildHome(root, p, "vault", Vector3.zero, 0); look.V.Gates.Add(Rect.MinMaxRect(-0.8f, -0.9f, 0.8f, 0.2f)); return look;
        }

        /// The big door for a photo: its wall, the frame and the leaf half open.
        public static GameObject VaultDoorModel(Transform on, int level)
        {
            var g = new GameObject("Vault door"); g.transform.SetParent(on, false); g.transform.localRotation = Quaternion.Euler(0, 180, 0); var k = new Kit { Chart = true }; var wall = Sheen(VaultWalls[0]); Slab(k, wall, -1.9f, -1.15f, 0, 2.9f, 0, 0.16f, true); Slab(k, wall, 1.15f, 1.9f, 0, 2.9f, 0, 0.16f, true); Slab(k, wall, -1.15f, 1.15f, 2.5f, 2.9f, 0, 0.16f, true); VaultFrame(k, level, Shapes.Glow(VaultGlow(0))); k.Build(g.transform, "Frame", false, true);
            var leaf = new GameObject("Leaf").transform; leaf.SetParent(g.transform, false); leaf.localPosition = V(-1.06f, 0, 0.08f); leaf.localRotation = Quaternion.Euler(0, 62, 0); var d = new Kit { Chart = true }; VaultLeaf(d, level); d.Build(leaf, "Door", false, true); return g;
        }
        /// Round the opening, 2.3 wide and 2.5 high, with the middle of the wall at z = 0.08.
        static void VaultFrame(Kit k, int level, Material glow)
        {
            var steel = Sf("brushed", level == 3 ? "#A98545" : "#7F868F"); var dark = Pt("#15171B", 0.55f); float a = -0.14f, b = 0.3f; if (level < 3)
            {
                foreach (int s in new[] { -1, 1 }) { Slab(k, dark, s < 0 ? -1.15f : 1.07f, s < 0 ? -1.07f : 1.15f, 0, 2.5f, a, b, true); foreach (float z in new[] { a - 0.008f, b }) Slab(k, glow, s * 1.11f - 0.012f, s * 1.11f + 0.012f, 0.1f, 2.42f, z, z + 0.008f, true); } Slab(k, dark, -1.15f, 1.15f, 2.42f, 2.5f, a, b, true);
                if (level == 2) for (int i = 0; i < 9; i++) foreach (float z in new[] { a - 0.01f, b }) foreach (int s in new[] { -1, 1 }) k.Box(Pt(i % 2 == 0 ? "#E9B530" : "#1A1B1E", 0.3f), V(s * 1.2f, 0.16f + i * 0.28f, z + 0.005f), V(0.09f, 0.28f, 0.012f)); return;
            }
            // A round hole: the corners filled in, a thick gold ring, light in the gap.
            const float r = 1.14f, cy = 1.16f; const int n = 40; Vector3 P(float q, float R, float z) => V(Mathf.Cos(q) * R, cy + Mathf.Sin(q) * R, z); Vector3 Out(float q, float z) { float c = Mathf.Cos(q), s = Mathf.Sin(q), m = Mathf.Min(1.15f / Mathf.Max(1e-4f, Mathf.Abs(c)), (s > 0 ? 2.5f - cy : cy) / Mathf.Max(1e-4f, Mathf.Abs(s))); return V(c * Mathf.Max(m, r), cy + s * Mathf.Max(m, r), z); }
            for (int i = 0; i < n; i++)
            {
                float q = i * 2 * Mathf.PI / n, w = (i + 1) * 2 * Mathf.PI / n; bool low = cy + Mathf.Sin((q + w) / 2) * r < 0.25f; if (low) continue; Vector2 u = Vector2.zero; k.Quad(dark, P(w, r, a), P(q, r, a), Out(q, a), Out(w, a), u, u, u, u); k.Quad(dark, P(q, r, b), P(w, r, b), Out(w, b), Out(q, b), u, u, u, u); k.Quad(steel, P(q, r, a), P(w, r, a), P(w, r, b), P(q, r, b), u, Vector2.up, Vector2.one, Vector2.right);
                foreach (float z in new[] { a - 0.02f, b + 0.02f }) k.Tube(Pt("#D9A63A", 0.85f), P(q, r + 0.03f, z), P(w, r + 0.03f, z), 0.05f, 8, false); k.Tube(glow, P(q, r - 0.005f, 0.08f), P(w, r - 0.005f, 0.08f), 0.012f, 5, false);
            }
            // The eye scanner beside it.
            foreach (var (z, f) in new[] { (a - 0.05f, -1), (b + 0.05f, 1) }) { Slab(k, dark, 1.28f, 1.46f, 1.35f, 1.7f, Mathf.Min(z, z - f * 0.05f), Mathf.Max(z, z - f * 0.05f), true); k.Tube(Shapes.Glow(Shapes.Hex("#45C8FF")), V(1.37f, 1.56f, z), V(1.37f, 1.56f, z + f * 0.006f), 0.05f, 18); k.Tube(dark, V(1.37f, 1.56f, z + f * 0.006f), V(1.37f, 1.56f, z + f * 0.01f), 0.022f, 12); }
        }
        /// The leaf, hinged at x = 0, shut across the opening toward x = 2.12, its middle at z = 0.
        static void VaultLeaf(Kit k, int level)
        {
            var steel = Sf("brushed", "#9AA1A9"); var dark = Pt("#1B1E23", 0.55f); var gold = Pt("#D9A63A", 0.85f); float w = 2.12f, h = 2.4f, t = level == 0 ? 0.035f : level == 1 ? 0.07f : 0.13f;
            if (level < 3)
            {
                Slab(k, level == 0 ? Pt("#3A3F47", 0.5f) : steel, 0, w, 0.014f, h, -t, t, true); foreach (int s in new[] { -1, 1 })
                {
                    void F(Material m, float x0, float x1, float y0, float y1, float d) => Slab(k, m, x0, x1, y0, y1, s < 0 ? -t - d : t, s < 0 ? -t : t + d, true); if (level == 0) { for (int i = 0; i < 5; i++) F(dark, 0.12f, w - 0.12f, 0.35f + i * 0.44f, 0.38f + i * 0.44f, 0.006f); F(steel, w - 0.2f, w - 0.14f, 0.95f, 1.35f, 0.05f); continue; }
                    F(dark, 0.1f, w - 0.1f, 0.12f, 0.2f, 0.02f); F(dark, 0.1f, w - 0.1f, h - 0.2f, h - 0.12f, 0.02f); F(dark, 0.1f, 0.18f, 0.2f, h - 0.2f, 0.02f); F(dark, w - 0.18f, w - 0.1f, 0.2f, h - 0.2f, 0.02f); for (int i = 0; i < 7; i++) foreach (float x in new[] { 0.14f, w - 0.14f }) k.Tube(steel, V(x, 0.32f + i * 0.29f, s * (t + 0.02f)), V(x, 0.32f + i * 0.29f, s * (t + 0.035f)), 0.022f, 8);
                    BoltWheel(k, w / 2, 1.25f, s * (t + 0.1f), 0.24f, level == 2 ? 6 : 4, steel, dark, s * t); if (level == 2) { foreach (float y in new[] { 0.55f, 1.85f }) F(steel, 0.25f, w - 0.25f, y, y + 0.16f, 0.07f); for (int i = 0; i < 10; i++) F(Pt(i % 2 == 0 ? "#E9B530" : "#1A1B1E", 0.3f), 0.22f + i * 0.168f, 0.22f + (i + 1) * 0.168f, 0.26f, 0.36f, 0.012f); }
                }
                return;
            }
            const float cy = 1.16f, r = 1.06f; float cx = w / 2; var inner = Sf("brushed", "#C2C6CB"); k.Tube(steel, V(cx, cy, -t), V(cx, cy, t), r, 40); k.Tube(gold, V(cx, cy, -t - 0.012f), V(cx, cy, t + 0.012f), r * 0.82f, 40); k.Tube(inner, V(cx, cy, -t - 0.024f), V(cx, cy, t + 0.024f), r * 0.76f, 40);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 16; i++) { float q = i * Mathf.PI / 8; Vector3 c = V(cx + Mathf.Cos(q) * r * 0.91f, cy + Mathf.Sin(q) * r * 0.91f, s * t); k.Tube(gold, c, c + V(0, 0, s * 0.05f), 0.045f, 12); } for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4; Vector3 a = V(cx + Mathf.Cos(q) * 0.16f, cy + Mathf.Sin(q) * 0.16f, s * (t + 0.05f)), b = V(cx + Mathf.Cos(q) * r * 0.72f, cy + Mathf.Sin(q) * r * 0.72f, s * (t + 0.05f)); k.Tube(steel, a, b, 0.032f, 10); k.Tube(gold, b - (b - a) * 0.14f, b, 0.045f, 10); } BoltWheel(k, cx, cy, s * (t + 0.2f), 0.34f, 5, gold, dark, s * (t + 0.02f)); }
            for (int i = 0; i < 12; i++) { float q = i * Mathf.PI / 6; if (Mathf.Abs(Mathf.Cos(q) + 1) < 0.1f) continue; k.Tube(steel, V(cx + Mathf.Cos(q) * r, cy + Mathf.Sin(q) * r, 0), V(cx + Mathf.Cos(q) * (r + 0.045f), cy + Mathf.Sin(q) * (r + 0.045f), 0), 0.05f, 10); } foreach (float y in new[] { 0.75f, 1.55f }) k.Tube(dark, V(0, y - 0.12f, 0), V(0, y + 0.12f, 0), 0.07f, 12);
        }
        static void BoltWheel(Kit k, float x, float y, float z, float r, int spokes, Material m, Material hub, float from)
        {
            const int n = 28; for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n, b = (i + 1) * 2 * Mathf.PI / n; k.Tube(m, V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), V(x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r, z), 0.022f, 8, false); } for (int i = 0; i < spokes; i++) { float a = i * 2 * Mathf.PI / spokes + 0.3f; k.Tube(m, V(x, y, z), V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), 0.015f, 8, false); } k.Tube(hub, V(x, y, from), V(x, y, z), 0.05f, 14); k.Tube(m, V(x, y, z - 0.03f), V(x, y, z + 0.03f), 0.065f, 14);
        }
    }
}
