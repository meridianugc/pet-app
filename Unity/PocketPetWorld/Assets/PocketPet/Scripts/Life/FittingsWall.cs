using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What hangs on the walls and lies on the floors of the rooms you can walk into.
    public partial class Town
    {
        public static partial class Fit
        {
            static GameObject Piece(Transform parent, string name, Vector3 at, float yaw, System.Action<Pen> draw, bool shadow = false)
            {
                var k = new Kit { Chart = true }; draw(new Pen(k, 0, 0));
                var go = k.Build(parent, name, shadow, true); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0); return go;
            }

            /// A woven rug with a border, stripes and a fringe, or a plain door mat with a rubber edge.
            public static void Rug(Transform parent, Vector3 at, float w, float d, string hex, bool fine) => Piece(parent, "Rug", new Vector3(at.x, parent.position.y, at.z), 0, p =>
            {
                Color.RGBToHSV(Shapes.Hex(hex), out float h, out float s, out float v);
                string Tone(float ds, float dv) => "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(h, Mathf.Clamp01(s + ds), Mathf.Clamp01(v + dv)));
                var main = Sf("carpet", hex); var edge = Sf("carpet", Tone(0.12f, -0.22f)); var light = Sf("carpet", Tone(-0.15f, 0.14f)); const float y = 0.012f;
                void Flat(Material m, float x0, float x1, float z0, float z1, float up) => Face4(p.K, m, V(x0, up, z0), V(x0, up, z1), V(x1, up, z1), V(x1, up, z0), Vector3.up);
                p.Box(edge, 0, y / 2 + 0.002f, 0, w, y, d);
                if (!fine) { Flat(main, -w / 2 + 0.06f, w / 2 - 0.06f, -d / 2 + 0.06f, d / 2 - 0.06f, y + 0.004f); for (float x = -w / 2 + 0.12f; x < w / 2 - 0.08f; x += 0.09f) Flat(edge, x, x + 0.02f, -d / 2 + 0.08f, d / 2 - 0.08f, y + 0.006f); return; }
                Flat(light, -w / 2 + 0.1f, w / 2 - 0.1f, -d / 2 + 0.1f, d / 2 - 0.1f, y + 0.004f); Flat(edge, -w / 2 + 0.15f, w / 2 - 0.15f, -d / 2 + 0.15f, d / 2 - 0.15f, y + 0.006f); Flat(main, -w / 2 + 0.24f, w / 2 - 0.24f, -d / 2 + 0.24f, d / 2 - 0.24f, y + 0.008f);
                // A row of diamonds down the middle, with small ones between.
                int n = Mathf.Max(2, Mathf.RoundToInt((w - 0.6f) / 0.62f)); float step = (w - 0.6f) / n, half = Mathf.Min(step * 0.44f, d * 0.24f);
                void Diamond(Material m, float x, float z, float r, float up) => p.K.Quad(m, p.P(x - r, up, z), p.P(x, up, z + r), p.P(x + r, up, z), p.P(x, up, z - r), Vector2.zero, Vector2.up * r, Vector2.one * r, Vector2.right * r);
                for (int i = 0; i < n; i++) { float x = -w / 2 + 0.3f + step * (i + 0.5f); Diamond(light, x, 0, half, y + 0.01f); Diamond(edge, x, 0, half * 0.7f, y + 0.012f); Diamond(main, x, 0, half * 0.36f, y + 0.014f); foreach (int e in new[] { -1, 1 }) if (d > 1.5f) Diamond(light, x + step / 2 * (i == n - 1 ? 0 : 1), e * (d / 2 - 0.42f), 0.09f, y + 0.01f); }
                var fringe = Pt("#E9E1CF", 0.1f); foreach (int e in new[] { -1, 1 }) for (float z = -d / 2 + 0.03f; z < d / 2; z += 0.05f) p.Box(fringe, e * (w / 2 + 0.035f), 0.005f, z, 0.07f, 0.006f, 0.014f);
            });

            /// A see-through screen: glass in a slim metal frame, posts and shoes at the floor.
            public static void Glazing(Transform parent, Vector3 mid, Vector3 size) => Piece(parent, "Glass screen", mid, 0, p =>
            {
                bool alongX = size.x >= size.z; float len = alongX ? size.x : size.z, h = size.y; var q = new Pen(p.K, 0, 0, alongX ? 0 : 90); var f = Pt("#2A2E33", 0.55f);
                Sheet(q, Pane, -len / 2, len / 2, -h / 2, h / 2, -0.004f); Face4(p.K, Pane, q.P(-len / 2, -h / 2, 0.004f), q.P(-len / 2, h / 2, 0.004f), q.P(len / 2, h / 2, 0.004f), q.P(len / 2, -h / 2, 0.004f), q.Turn * Vector3.forward);
                foreach (int e in new[] { -1, 1 }) q.Box(f, 0, e * (h / 2 - 0.02f), 0, len + 0.04f, 0.04f, 0.045f, true);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.3f)); for (int i = 0; i <= n; i++) q.Box(f, -len / 2 + len * i / n, 0, 0, 0.035f, h, 0.05f, true);
                if (h > 0.9f) { var band = Pt("#E9EEEE", 0.3f); for (float x = -len / 2 + 0.14f; x < len / 2 - 0.08f; x += 0.12f) q.Box(band, x, h * 0.18f, -0.006f, 0.05f, 0.012f, 0.002f, true); }
            });

            /// A framed print. Each seed is a different picture: hills at dusk, a skyline, leaves, a coast, a still life or stripes.
            static void Print(Pen p, float x, float y, float w, float h, int kind, string frame)
            {
                var fr = Paintish(frame); const float z = -0.012f; foreach (int e in new[] { -1, 1 }) { p.Box(fr, x + e * (w / 2 + 0.018f), y, z - 0.008f, 0.036f, h + 0.072f, 0.04f, true); p.Box(fr, x, y + e * (h / 2 + 0.018f), z - 0.008f, w, 0.036f, 0.04f, true); }
                p.Box(Pt("#F5F2EA", 0.2f), x, y, z + 0.002f, w, h, 0.012f, true); float iw = w * 0.8f, ih = h * 0.8f; int layer = 0;
                void Q(string hex, float cx, float cy, float sw, float sh) => p.Box(Pt(hex, 0.15f), x + cx * iw, y + cy * ih, z - 0.005f - 0.0012f * layer++, sw * iw, sh * ih, 0.001f, true);
                void D(string hex, float cx, float cy, float r) { float zz = z - 0.006f - 0.0012f * layer++; const int n = 18; var c = p.P(x + cx * iw, y + cy * ih, zz); var m = Pt(hex, 0.15f); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; p.K.Tri(m, c, p.P(x + cx * iw + Mathf.Cos(b) * r * ih, y + cy * ih + Mathf.Sin(b) * r * ih, zz), p.P(x + cx * iw + Mathf.Cos(a) * r * ih, y + cy * ih + Mathf.Sin(a) * r * ih, zz), Vector2.zero, Vector2.up * 0.1f, Vector2.right * 0.1f); } }
                void Hill(string hex, float baseY, float amp, float freq, float shift) { float zz = z - 0.006f - 0.0012f * layer++; var m = Pt(hex, 0.15f); const int n = 16; for (int i = 0; i < n; i++) { float a = -0.5f + i / (float)n, b = -0.5f + (i + 1) / (float)n; float Y(float t) => baseY + amp * Mathf.Sin(t * freq + shift) + amp * 0.4f * Mathf.Sin(t * freq * 2.7f + shift * 2); p.K.Quad(m, p.P(x + a * iw, y - 0.5f * ih, zz), p.P(x + a * iw, y + Y(a) * ih, zz), p.P(x + b * iw, y + Y(b) * ih, zz), p.P(x + b * iw, y - 0.5f * ih, zz), Vector2.zero, Vector2.up * 0.1f, Vector2.one * 0.1f, Vector2.right * 0.1f); } }
                switch (((kind % 6) + 6) % 6)
                {
                    case 0: Q("#F0C79A", 0, 0, 1, 1); Q("#E9A27A", 0, 0.02f, 1, 0.24f); D("#FBEBC6", 0.18f, 0.18f, 0.13f); Hill("#B9767A", 0.02f, 0.07f, 7, 1); Hill("#7C5A78", -0.12f, 0.08f, 9, 3); Hill("#43405F", -0.27f, 0.06f, 6, 5); break;
                    case 1: Q("#1F3350", 0, 0, 1, 1); Q("#33507A", 0, -0.14f, 1, 0.4f); D("#F4E7BE", -0.24f, 0.27f, 0.09f); for (int i = 0; i < 9; i++) { float bh = 0.22f + ((i * 5 + kind) % 6) * 0.09f; Q(i % 2 == 0 ? "#141F33" : "#1A2840", -0.45f + i * 0.112f, -0.5f + bh / 2, 0.105f, bh); for (int q = 0; q < 3; q++) Q("#F2C765", -0.47f + i * 0.112f + (q % 2) * 0.035f, -0.44f + q * bh * 0.27f, 0.015f, 0.025f); } break;
                    case 2: Q("#F2EBDD", 0, 0, 1, 1); D("#D98E6A", 0.12f, 0.1f, 0.26f); for (int i = 0; i < 9; i++) { float a = (i - 4) * 0.28f, zz = z - 0.007f - 0.0012f * layer++; var m = Pt(i % 2 == 0 ? "#3F6B52" : "#6E9468", 0.15f); Vector3 A(float u, float v) => p.P(x + (Mathf.Sin(a) * u + Mathf.Cos(a) * v) * ih - 0.05f * iw, y + (Mathf.Cos(a) * u - Mathf.Sin(a) * v - 0.45f) * ih, zz); p.K.Quad(m, A(0.1f, 0), A(0.45f, -0.055f), A(0.82f, 0), A(0.45f, 0.055f), Vector2.zero, Vector2.up * 0.1f, Vector2.one * 0.1f, Vector2.right * 0.1f); } break;
                    case 3: Q("#BFDCE4", 0, 0.2f, 1, 0.6f); D("#FFF6DC", -0.2f, 0.26f, 0.09f); Q("#4F97A8", 0, -0.12f, 1, 0.26f); Q("#7FBCC4", 0.1f, -0.1f, 0.6f, 0.02f); Q("#A8D3D4", -0.15f, -0.17f, 0.5f, 0.018f); Hill("#E7D0A2", -0.26f, 0.03f, 5, 1); Hill("#8FA06A", -0.38f, 0.05f, 8, 4); break;
                    case 4: Q("#D8CDBB", 0, 0, 1, 1); Q("#A98C6A", 0, -0.32f, 1, 0.36f); D("#C9573A", -0.2f, -0.16f, 0.13f); D("#E0A03C", 0.02f, -0.18f, 0.115f); D("#7A9B4E", 0.2f, -0.17f, 0.12f); Q("#5A7F96", 0.33f, 0, 0.12f, 0.42f); Q("#5A7F96", 0.33f, 0.25f, 0.05f, 0.12f); break;
                    default: string[] c = { "#2F4858", "#E2A24B", "#C9583F", "#EFE6D2", "#6A8F88" }; Q("#EFE6D2", 0, 0, 1, 1); for (int i = 0; i < 7; i++) Q(c[(i * 3 + kind) % 5], -0.43f + i * 0.143f, ((i * 7 + kind) % 5) * 0.05f - 0.1f, 0.12f, 0.5f + ((i * 3) % 4) * 0.12f); D("#E2A24B", 0.12f, 0.2f, 0.12f); break;
                }
                // A thin glint across the glass.
                p.K.Quad(Pane, p.P(x - w / 2, y - h / 2, z - 0.026f), p.P(x - w / 2, y + h / 2, z - 0.026f), p.P(x + w / 2, y + h / 2, z - 0.026f), p.P(x + w / 2, y - h / 2, z - 0.026f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }

            /// One framed picture, for walls inside a home.
            public static GameObject Picture(Transform parent, Vector3 at, float yaw, float w, float h, int kind, string frame)
            {
                var go = Piece(parent, "Picture", Vector3.zero, yaw, p => Print(p, 0, 0, w, h, kind, frame)); go.transform.position = at; return go;
            }

            static void Clock(Pen p, float x, float y, float r, string rim)
            {
                Disc(p, Pt(rim, 0.5f), x, y, -0.03f, r + 0.022f, 0.03f); Disc(p, Pt("#F7F5EE", 0.3f), x, y, -0.034f, r, 0.004f); var ink = Pt("#1E2024", 0.3f);
                for (int i = 0; i < 12; i++) { var q = new Pen(p.K, 0, 0) { At = p.P(x, y, -0.0365f), Turn = p.Turn * Quaternion.Euler(0, 0, i * 30) }; q.Box(ink, 0, r * 0.85f, 0, i % 3 == 0 ? 0.012f : 0.006f, r * 0.14f, 0.002f, true); }
                foreach (var (a, len, wide) in new[] { (-58f, 0.5f, 0.014f), (70f, 0.74f, 0.009f) }) { var q = new Pen(p.K, 0, 0) { At = p.P(x, y, -0.0385f), Turn = p.Turn * Quaternion.Euler(0, 0, a) }; q.Box(ink, 0, r * len / 2, 0, wide, r * len, 0.002f, true); }
                Disc(p, Pt("#B3322A", 0.4f), x, y, -0.041f, 0.01f, 0.003f);
            }

            /// A round plate facing -z: its face at z, its body going back by deep.
            static void Disc(Pen p, Material m, float x, float y, float z, float r, float deep, int sides = 28) => p.Tube(m, V(x, y, z + deep), V(x, y, z), r, sides);

            static void Extinguisher(Pen p, float x)
            {
                var red = Pt("#C4261D", 0.65f); p.Cyl(red, x, 0.62f, -0.1f, 0.068f, 0.36f, 18); p.K.Dome(red, p.P(x, 0.98f, -0.1f), 0.068f, 0.05f, 18, 4); p.Cyl(Dark, x, 1.02f, -0.1f, 0.02f, 0.05f, 10); p.Box(Dark, x, 1.085f, -0.115f, 0.024f, 0.014f, 0.13f, true); p.Tube(Dark, V(x + 0.02f, 1.05f, -0.1f), V(x + 0.085f, 0.9f, -0.12f), 0.01f, 7); p.Tube(Dark, V(x + 0.085f, 0.9f, -0.12f), V(x + 0.08f, 0.7f, -0.12f), 0.011f, 7);
                p.Box(Pt("#F4F0E6", 0.3f), x, 0.8f, -0.168f, 0.075f, 0.13f, 0.003f, true); p.Box(red, x, 0.835f, -0.17f, 0.06f, 0.025f, 0.002f, true); p.Box(Nickel, x, 0.72f, -0.02f, 0.05f, 0.4f, 0.02f, true);
                p.Box(red, x, 1.5f, -0.008f, 0.2f, 0.26f, 0.006f, true); p.Box(White, x, 1.55f, -0.0125f, 0.035f, 0.1f, 0.002f, true); p.Box(White, x, 1.43f, -0.0125f, 0.14f, 0.025f, 0.002f, true);
            }

            static void SwitchPlate(Pen p, float x) { p.Box(White, x, 1.18f, -0.024f, 0.12f, 0.12f, 0.008f, true); foreach (int e in new[] { -1, 1 }) p.Box(Pt("#FBFBF8", 0.6f), x + e * 0.026f, 1.185f, -0.031f, 0.034f, 0.07f, 0.008f, true); }

            /// Everything the plain stretches of wall collect.
            /// Framed prints along one wall: where along the room, how high, width, height and which picture.
            public static void Hang(RoomSkin skin, int side, string frame, params (float at, float y, float w, float h, int pic)[] prints)
            {
                var k = new Kit { Chart = true }; var p = WallPen(k, side, skin.W, skin.D);
                foreach (var q in prints) Print(p, Along(side, q.at, skin.W, skin.D), q.y, q.w, q.h, q.pic, frame);
                k.Build(skin.Walls[side].transform, "Prints", false, true);
            }

            public static void Wares(Transform parent, Vector3 o, float w, float d, RoomLook s, bool staff, int seed)
            {
                var skin = parent.GetComponentInChildren<RoomSkin>();
                GameObject On(int side, System.Action<Pen> draw)
                {
                    var k = new Kit { Chart = true }; draw(WallPen(k, side, w, d)); return k.Build(skin != null && skin.Walls[side] != null ? skin.Walls[side].transform : parent, "On the wall", false, true);
                }
                string frame = s.Decor.Wood; float eye = Mathf.Max(1.72f, s.DadoH + 0.55f);
                On(2, p =>
                {
                    SwitchPlate(p, 2.95f);
                    if (!s.Shop) { Print(p, 3.3f, 1.65f, 0.5f, 0.64f, seed, frame); return; }
                    Extinguisher(p, 1.35f); Clock(p, 3.4f, 2.45f, 0.17f, s.Frame);
                    if (!s.LiftLeft) Print(p, 4.35f, eye, 0.72f, 0.52f, seed, frame); if (!staff && !s.BareLeft) { if (!s.LiftLeft) Print(p, 5.6f, eye, 0.5f, 0.66f, seed + 1, frame); Print(p, 6.35f, eye, 0.5f, 0.66f, seed + 2, frame); }
                    p.Box(White, 3.4f, 1.45f, -0.03f, 0.11f, 0.085f, 0.025f, true); p.Box(Glow("#9FE0C8"), 3.4f, 1.457f, -0.0435f, 0.055f, 0.03f, 0.002f);
                });
                On(3, p =>
                {
                    float X(float z) => d - z; if (s.BareRight) return;
                    if (!s.Shop) { Print(p, X(6.2f), 1.65f, 0.6f, 0.46f, seed + 3, frame); return; }
                    Print(p, X(2.5f), eye, 0.95f, 0.66f, seed + 3, frame); Print(p, X(4.3f), eye, 0.62f, 0.8f, seed + 4, frame); if (Mathf.Abs(d - 12) < 0.1f) Print(p, X(6.6f), eye, 0.95f, 0.66f, seed + 5, frame); SwitchPlate(p, X(1.1f));
                });
            }
        }
    }
}
