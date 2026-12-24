using UnityEngine;

namespace PocketPet
{
    /// Creator gear for Spark Lab and your home studio: ring lights, softboxes, LED panels,
    /// cameras on tripods, a cinema rig, paper backdrops, a green screen, a streaming desk and
    /// the shop's gear wall. Same rules as every fitting: front toward local -z, fills its size.
    public partial class Town
    {
        public static partial class Fit
        {
            static Material Rubber => Pt("#1A1B1E", 0.15f);
            static Material Matte => Pt("#2A2D33", 0.3f);

            /// Three splayed legs and a center column up to height top.
            static void Legs(Pen p, float spread, float top, Material m)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2 / 3 + Mathf.PI / 2;
                    var foot = V(Mathf.Cos(a) * spread, 0.01f, Mathf.Sin(a) * spread);
                    p.Tube(m, V(0, Mathf.Min(top, 0.55f), 0), foot, 0.011f, 6);
                    p.Tube(Rubber, foot, foot + V(0, 0.03f, 0), 0.016f, 8);
                    p.Tube(m, V(0, Mathf.Min(top, 0.55f) * 0.45f, 0), V(Mathf.Cos(a) * spread * 0.45f, Mathf.Min(top, 0.55f) * 0.25f, Mathf.Sin(a) * spread * 0.45f), 0.006f, 5);
                }
                p.Tube(m, V(0, 0.4f, 0), V(0, top, 0), 0.014f, 8);
                p.Cyl(Rubber, 0, Mathf.Min(top, 0.55f) - 0.03f, 0, 0.026f, 0.06f, 10);
            }

            /// A ring light on a stand, a phone clamped in the middle. Lights toward -z.
            static void RingLight(Pen p, float w, float h, float d, int seed)
            {
                float r = w * 0.42f, y = h - r - 0.02f;
                Legs(p, w * 0.45f, y - r * 0.4f, Steel);
                p.Tube(Steel, V(0, y - r * 0.4f, 0), V(0, y - r, 0), 0.01f, 7);
                const int n = 30;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2 / n, a1 = (i + 1) * Mathf.PI * 2 / n;
                    var A = V(Mathf.Cos(a0) * r, y + Mathf.Sin(a0) * r, 0); var B = V(Mathf.Cos(a1) * r, y + Mathf.Sin(a1) * r, 0);
                    p.Tube(Matte, A, B, 0.035f, 8);
                    p.Tube(Glow("#FFF6E8"), A + V(0, 0, -0.03f), B + V(0, 0, -0.03f), 0.024f, 6);
                }
                p.Tube(Steel, V(0, y - r, 0), V(0, y - 0.07f, 0), 0.006f, 5);
                p.Box(Dark, 0, y, -0.01f, 0.075f, 0.15f, 0.01f, true);
                p.Box(Glow("#9CC7F5"), 0, y, -0.016f, 0.066f, 0.135f, 0.002f, true);
                p.Box(Matte, 0, y - 0.085f, -0.005f, 0.09f, 0.02f, 0.03f, true);
                p.Box(Matte, 0, y - r - 0.04f, 0.02f, 0.06f, 0.08f, 0.04f, true);
            }

            /// A softbox: a square diffuser on a light stand, tipped down a little.
            static void Softbox(Pen p, float w, float h, float d, int seed)
            {
                float s = w * 0.9f, y = h - s * 0.55f;
                Legs(p, w * 0.42f, y, Steel);
                var b = Lean(p, 0, y, 0, 0, 12);
                b.Box(Glow("#FFF8EE"), 0, 0, -0.005f, s, s, 0.01f, true);
                b.Box(Cloth("#16171A"), 0, s / 2 + 0.01f, 0.12f, s + 0.02f, 0.02f, 0.26f, true);
                b.Box(Cloth("#16171A"), 0, -s / 2 - 0.01f, 0.12f, s + 0.02f, 0.02f, 0.26f, true);
                foreach (int e in new[] { -1, 1 }) b.Box(Cloth("#16171A"), e * (s / 2 + 0.01f), 0, 0.12f, 0.02f, s + 0.02f, 0.26f, true);
                b.Box(Cloth("#16171A"), 0, 0, 0.3f, s * 0.35f, s * 0.35f, 0.18f, true);
                b.Box(Matte, 0, 0, 0.42f, 0.14f, 0.14f, 0.1f, true);
                p.Box(Rubber, 0, y - 0.05f, 0.25f, 0.08f, 0.08f, 0.08f, true);
            }

            /// A flat LED panel on a stand: a grid of little lights, barn doors on the sides.
            static void LedPanel(Pen p, float w, float h, float d, int seed)
            {
                float pw = w * 0.8f, ph = pw * 0.7f, y = h - ph / 2 - 0.02f;
                Legs(p, w * 0.4f, y - ph / 2, Steel);
                var b = Lean(p, 0, y, 0, 0, 8);
                b.Box(Matte, 0, 0, 0.02f, pw, ph, 0.04f, true);
                var warm = Glow(seed % 2 == 0 ? "#FFF1D6" : "#E6F0FF");
                int nx = 8, ny = 6;
                for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) b.Box(warm, -pw * 0.42f + i * pw * 0.84f / (nx - 1), -ph * 0.4f + j * ph * 0.8f / (ny - 1), -0.002f, 0.028f, 0.028f, 0.004f, true);
                foreach (int e in new[] { -1, 1 }) { var door = At(b, e * pw / 2, 0, 0, e * -28); door.Box(Matte, e * pw * 0.14f, 0, -0.04f, pw * 0.28f, ph, 0.008f, true); }
                b.Box(Dark, 0, -ph / 2 + 0.03f, 0.045f, 0.12f, 0.04f, 0.01f, true);
                b.Box(Glow("#58D68D"), 0.04f, -ph / 2 + 0.03f, 0.051f, 0.012f, 0.012f, 0.002f, true);
            }

            /// Just the tripod: three legs, a center column and a pan head with its handle.
            static void Tripod(Pen p, float w, float h, float d, int seed)
            {
                Legs(p, w * 0.45f, h - 0.06f, Pt("#2E3136", 0.5f));
                p.Box(Matte, 0, h - 0.04f, 0, 0.09f, 0.05f, 0.09f, true);
                p.Box(Matte, 0, h - 0.005f, 0, 0.07f, 0.01f, 0.11f, true);
                p.Tube(Rubber, V(0.03f, h - 0.04f, 0.03f), V(0.06f, h - 0.12f, 0.3f), 0.012f, 7);
            }

            /// A mirrorless camera on a tripod, lens toward -z, flip screen out.
            static void PhotoCam(Pen p, float w, float h, float d, int seed)
            {
                float y = h - 0.07f;
                Tripod(p, w, y - 0.02f, d, seed);
                var body = Pt("#202227", 0.4f);
                Soft(p, body, 0, y + 0.02f, 0, 0.13f, 0.08f, 0.06f, 0.012f);
                Soft(p, Rubber, 0.055f, y + 0.02f, -0.025f, 0.03f, 0.075f, 0.04f, 0.01f);
                p.Box(body, 0, y + 0.07f, 0.005f, 0.05f, 0.025f, 0.05f, true);
                p.Cyl(Steel, 0.04f, y + 0.06f, 0, 0.012f, 0.01f, 12);
                p.Tube(Dark, V(-0.01f, y + 0.02f, -0.03f), V(-0.01f, y + 0.02f, -0.12f), 0.032f, 18);
                p.Tube(Pt("#3A3D42", 0.5f), V(-0.01f, y + 0.02f, -0.07f), V(-0.01f, y + 0.02f, -0.09f), 0.035f, 18);
                p.Tube(Pt("#2B4A6A", 0.9f), V(-0.01f, y + 0.02f, -0.119f), V(-0.01f, y + 0.02f, -0.122f), 0.026f, 18);
                var flip = Lean(p, -0.085f, y + 0.02f, 0.03f, 0, 0);
                flip.Box(Dark, 0, 0, 0, 0.005f, 0.06f, 0.08f, true);
                flip.Box(Glow("#7DB8E8"), 0.003f, 0, 0, 0.001f, 0.05f, 0.07f, true);
                p.Box(Glow("#FF3B2F"), 0.05f, y + 0.055f, -0.031f, 0.006f, 0.006f, 0.002f, true);
            }

            /// A cinema camera rig: big body, matte box, follow focus, top handle and a monitor.
            static void CinemaCam(Pen p, float w, float h, float d, int seed)
            {
                float y = h - 0.18f;
                Legs(p, w * 0.5f, y - 0.06f, Pt("#25282D", 0.45f));
                p.Box(Matte, 0, y - 0.04f, 0, 0.14f, 0.08f, 0.14f, true);
                var body = Pt("#1C1E22", 0.35f);
                Soft(p, body, 0, y + 0.07f, 0.05f, 0.14f, 0.14f, 0.26f, 0.015f);
                p.Box(Pt("#C23B2B", 0.5f), 0.071f, y + 0.07f, 0.05f, 0.002f, 0.03f, 0.12f, true);
                p.Tube(Dark, V(0, y + 0.07f, -0.08f), V(0, y + 0.07f, -0.26f), 0.05f, 20);
                p.Tube(Pt("#2D3034", 0.5f), V(0, y + 0.07f, -0.14f), V(0, y + 0.07f, -0.18f), 0.056f, 20);
                p.Box(Dark, 0, y + 0.07f, -0.34f, 0.2f, 0.15f, 0.12f, true);
                p.Box(Pt("#2B4A6A", 0.9f), 0, y + 0.07f, -0.27f, 0.08f, 0.08f, 0.004f, true);
                foreach (int e in new[] { -1, 1 }) p.Tube(Steel, V(e * 0.04f, y - 0.02f, 0.15f), V(e * 0.04f, y - 0.02f, -0.38f), 0.008f, 7);
                p.Cyl(Matte, 0.07f, y + 0.01f, -0.17f, 0.03f, 0.04f, 14);
                p.Tube(Matte, V(-0.05f, y + 0.15f, 0.12f), V(-0.05f, y + 0.19f, 0.12f), 0.01f, 6);
                p.Tube(Matte, V(-0.05f, y + 0.19f, 0.15f), V(-0.05f, y + 0.19f, -0.06f), 0.014f, 8);
                var mon = Lean(p, 0.12f, y + 0.2f, 0.05f, 0, 0);
                mon.Box(Dark, 0, 0, 0, 0.16f, 0.1f, 0.025f, true);
                mon.Box(Glow("#86B9E6"), 0, 0, 0.014f, 0.14f, 0.085f, 0.002f, true);
                p.Box(Rubber, -0.1f, y + 0.02f, 0.2f, 0.06f, 0.05f, 0.08f, true);
                p.Box(Glow("#FF3B2F"), 0.072f, y + 0.12f, -0.04f, 0.003f, 0.01f, 0.01f, true);
            }

            /// A paper backdrop: two stands, a crossbar, the roll, and the sheet swept onto the floor.
            static void Backdrop(Pen p, float w, float h, float d, int seed)
            {
                string[] paper = { Look.Accent, "#E9E4DA", "#8FA7C2", "#E7B8B0" };
                var sheet = Pt(paper[seed % paper.Length], 0.08f);
                float bar = h - 0.05f;
                foreach (int e in new[] { -1, 1 })
                {
                    var leg = At(p, e * (w / 2 - 0.05f), 0, d * 0.7f);
                    Legs(leg, 0.3f, bar, Steel);
                }
                p.Tube(Steel, V(-w / 2, bar, d * 0.7f), V(w / 2, bar, d * 0.7f), 0.014f, 8);
                p.Tube(sheet, V(-w / 2 + 0.15f, bar - 0.08f, d * 0.7f), V(w / 2 - 0.15f, bar - 0.08f, d * 0.7f), 0.07f, 16);
                p.Box(sheet, 0, (bar - 0.1f) / 2 + 0.25f, d * 0.7f - 0.06f, w - 0.32f, bar - 0.6f, 0.006f, true);
                // The sweep: a curve from the hang to the floor, so there's no corner in the shot.
                for (int i = 0; i < 6; i++)
                {
                    float a0 = i * Mathf.PI / 12, a1 = (i + 1) * Mathf.PI / 12, R = 0.42f, cz = d * 0.7f - 0.06f - R;
                    var lean = Lean(p, 0, R - Mathf.Cos((a0 + a1) / 2) * R + 0.003f, cz + Mathf.Sin((a0 + a1) / 2) * R, 0, -(90 - (a0 + a1) / 2 * Mathf.Rad2Deg));
                    lean.Box(sheet, 0, 0, 0, w - 0.32f, 0.006f, R * (a1 - a0) + 0.01f, true);
                }
                p.Box(sheet, 0, 0.004f, (d * 0.7f - 0.48f - d * 0.3f) / 2 - d * 0.15f, w - 0.32f, 0.006f, d * 0.7f - 0.48f + d * 0.3f, true);
            }

            /// A green screen on a folding frame with the floor covered too.
            static void GreenScreen(Pen p, float w, float h, float d, int seed)
            {
                var green = Cloth("#27B34A");
                var frame = Pt("#3A3D42", 0.4f);
                foreach (int e in new[] { -1, 1 }) { p.Tube(frame, V(e * w / 2, 0, d * 0.4f), V(e * w / 2, h, d * 0.4f), 0.018f, 8); p.Tube(frame, V(e * w / 2, 0.01f, d * 0.4f - 0.3f), V(e * w / 2, 0.01f, d * 0.4f + 0.3f), 0.018f, 8); }
                p.Tube(frame, V(-w / 2, h, d * 0.4f), V(w / 2, h, d * 0.4f), 0.018f, 8);
                p.Box(green, 0, h / 2 + 0.15f, d * 0.4f - 0.02f, w - 0.04f, h - 0.3f, 0.01f, true);
                for (int i = 0; i < 5; i++) p.Box(Pt("#1F9E3E", 0.05f), -w / 2 + 0.2f + i * (w - 0.4f) / 4, h * 0.6f, d * 0.4f - 0.027f, 0.01f, h * 0.7f, 0.002f, true);
                p.Box(green, 0, 0.006f, d * 0.4f - 0.02f - (d * 0.9f) / 2, w - 0.04f, 0.008f, d * 0.9f, true);
                p.Box(green, 0, 0.12f, d * 0.4f - 0.1f, w - 0.04f, 0.22f, 0.008f, true);
            }

            /// A streaming desk: two monitors, a lit keyboard, a mic on an arm, a webcam and a glass PC.
            static void StreamDesk(Pen p, float w, float h, float d, int seed)
            {
                float top = Mathf.Min(0.76f, h);
                var deskTop = Pt("#17181B", 0.45f);
                p.Box(deskTop, 0, top - 0.02f, 0, w, 0.04f, d, true);
                p.Box(Glow(seed % 2 == 0 ? "#B05CFF" : "#3FA7FF"), 0, top - 0.045f, -d / 2 + 0.005f, w - 0.02f, 0.008f, 0.008f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(Matte, e * (w / 2 - 0.1f), (top - 0.04f) / 2, 0, 0.06f, top - 0.04f, d * 0.85f, true);
                // Monitors, curved in a little toward the chair.
                foreach (int e in new[] { -1, 1 })
                {
                    var m = At(p, e * 0.32f, top, d * 0.2f, e * 14);
                    m.Box(Matte, 0, 0.005f, 0.02f, 0.2f, 0.01f, 0.16f, true);
                    m.Box(Matte, 0, 0.14f, 0.06f, 0.04f, 0.26f, 0.02f, true);
                    m.Box(Dark, 0, 0.3f, 0.03f, 0.6f, 0.36f, 0.03f, true);
                    m.Box(Glow(e < 0 ? "#2E3D5C" : "#5C2E52"), 0, 0.3f, 0.014f, 0.57f, 0.33f, 0.002f, true);
                    for (int i = 0; i < 4; i++) m.Box(Glow(i % 2 == 0 ? "#F2C94C" : "#BFE3FF"), -0.18f + i * 0.08f, 0.2f + (i % 3) * 0.05f, 0.012f, 0.06f, 0.02f, 0.001f, true);
                }
                p.Box(Dark, 0, top + 0.012f, -d * 0.18f, 0.44f, 0.022f, 0.14f, true);
                for (int i = 0; i < 6; i++) p.Box(Glow(new[] { "#FF5E5E", "#FFB35E", "#F2F25E", "#5EFF8B", "#5EC8FF", "#B05CFF" }[i]), -0.19f + i * 0.076f, top + 0.024f, -d * 0.18f, 0.07f, 0.002f, 0.12f, true);
                Soft(p, Dark, 0.32f, top + 0.012f, -d * 0.18f, 0.07f, 0.024f, 0.11f, 0.01f);
                p.Box(Cloth("#24262B"), 0.1f, top + 0.002f, -d * 0.18f, 0.9f, 0.003f, 0.36f, true);
                // The mic arm from the back corner, mic in front of the face.
                var foot = V(-w / 2 + 0.14f, top, d / 2 - 0.08f);
                p.Cyl(Matte, foot.x, top, foot.z, 0.03f, 0.05f, 10);
                var elbow = foot + V(0.12f, 0.36f, -0.12f); var head = V(-0.3f, top + 0.34f, -d * 0.3f);
                p.Tube(Matte, foot + V(0, 0.05f, 0), elbow, 0.012f, 7); p.Tube(Matte, elbow, head + V(0, 0.08f, 0), 0.012f, 7);
                p.Tube(Pt("#2A2C30", 0.45f), head + V(0, 0.08f, 0), head - V(0, 0.08f, 0), 0.03f, 14);
                Globe(p.K, Pt("#3A3D42", 0.6f), p.P(head.x, head.y + 0.09f, head.z), 0.03f);
                // Webcam on the left monitor.
                p.Box(Dark, -0.3f, top + 0.5f, d * 0.2f + 0.01f, 0.1f, 0.03f, 0.04f, true);
                p.Box(Pt("#2B4A6A", 0.9f), -0.3f, top + 0.5f, d * 0.2f - 0.011f, 0.025f, 0.025f, 0.002f, true);
                // The PC on the right end: glass side, fans that glow.
                float px = w / 2 - 0.2f;
                p.Box(Dark, px, top + 0.24f, d * 0.1f, 0.22f, 0.48f, 0.46f, true);
                p.Box(Pane, px - 0.111f, top + 0.24f, d * 0.1f, 0.002f, 0.44f, 0.42f, true);
                var side = At(p, px - 0.105f, 0, d * 0.1f, 90); for (int i = 0; i < 3; i++) Disc(side, Glow(i == 1 ? "#FF5EC8" : "#5EC8FF"), -0.13f + i * 0.13f, top + 0.36f - (i % 2) * 0.2f, 0, 0.05f, 0.004f, 18);
                p.Box(Glow("#B05CFF"), px - 0.105f, top + 0.47f, d * 0.1f, 0.004f, 0.01f, 0.42f, true);
                // A light bar behind it all.
                p.Box(Glow(seed % 2 == 0 ? "#B05CFF" : "#3FA7FF"), 0, top + 0.02f, d / 2 - 0.02f, w * 0.85f, 0.012f, 0.012f, true);
            }

            /// The shop's gear wall: pegboard with cameras, lenses, mics, lights in boxes. Back at z = 0.
            static void GearWall(Pen p, float w, float h, float d, int seed)
            {
                p.Box(Pt("#2A2D33", 0.25f), 0, h / 2, -0.015f, w, h, 0.03f, true);
                for (int i = 0; i < Mathf.RoundToInt(w / 0.08f); i++) for (int j = 0; j < Mathf.RoundToInt(h * 0.55f / 0.08f); j++) if ((i + j) % 3 == 0) p.Box(Pt("#15171A", 0.1f), -w / 2 + 0.04f + i * 0.08f, h * 0.4f + j * 0.08f, -0.031f, 0.012f, 0.012f, 0.002f, true);
                var shelf = Sf("timber", "#B8885A");
                foreach (float y in new[] { 0.45f, 0.95f, 1.45f })
                {
                    p.Box(shelf, 0, y, -d / 2, w - 0.06f, 0.03f, d, true);
                    int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.28f));
                    for (int i = 0; i < n; i++)
                    {
                        float x = -w / 2 + 0.16f + i * (w - 0.32f) / (n - 1);
                        int kind = (i * 7 + seed + Mathf.RoundToInt(y * 10)) % 5;
                        switch (kind)
                        {
                            case 0: Soft(p, Pt("#202227", 0.4f), x, y + 0.055f, -d / 2, 0.13f, 0.08f, 0.06f, 0.012f); p.Tube(Dark, V(x - 0.01f, y + 0.055f, -d / 2 - 0.03f), V(x - 0.01f, y + 0.055f, -d / 2 - 0.1f), 0.03f, 14); break;
                            case 1: p.Cyl(Dark, x, y + 0.015f, -d / 2, 0.035f, 0.12f, 14); p.Cyl(Pt("#C23B2B", 0.5f), x, y + 0.1f, -d / 2, 0.036f, 0.006f, 14); break;
                            case 2: p.Box(Pt("#F2F2EE", 0.2f), x, y + 0.1f, -d / 2, 0.18f, 0.17f, 0.14f, true); p.Box(Pt(Look.Accent, 0.3f), x, y + 0.1f, -d / 2 - 0.071f, 0.12f, 0.06f, 0.001f, true); break;
                            case 3: p.Box(Pt("#15171A", 0.3f), x, y + 0.13f, -d / 2, 0.16f, 0.23f, 0.1f, true); p.Box(Glow("#BFE3FF"), x, y + 0.14f, -d / 2 - 0.051f, 0.12f, 0.12f, 0.001f, true); break;
                            default: p.Cyl(Pt("#2A2C30", 0.45f), x, y + 0.015f, -d / 2, 0.028f, 0.16f, 12); Globe(p.K, Pt("#3A3D42", 0.6f), p.P(x, y + 0.19f, -d / 2), 0.03f); break;
                        }
                    }
                }
                // Price rails under each shelf and a lit sign band on top.
                foreach (float y in new[] { 0.45f, 0.95f, 1.45f }) p.Box(Pt("#F4F1EA", 0.2f), 0, y - 0.025f, -d - 0.002f, w - 0.06f, 0.035f, 0.004f, true);
                p.Box(Glow("#FFF1D6"), 0, h - 0.06f, -0.04f, w - 0.1f, 0.05f, 0.02f, true);
            }
        }
    }
}
