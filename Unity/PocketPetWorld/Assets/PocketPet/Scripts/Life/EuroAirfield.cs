using System;
using UnityEngine;

namespace PocketPet
{
    /// The airfield both countries share: runway, taxiway, apron, markings and lights, laid tile by
    /// tile so every stretch is there when the plane is over it, and lifted clear of the grass.
    public partial class Town
    {
        /// The two ends of the paving, west and east.
        public const float EuroRun0 = -2940, EuroRun1 = -1440;

        public static void EuroAirfield(Abroad.Land l, Func<float, float, Kit> K, Material tarmac, Material concrete, Material grass, Material white, float run0 = EuroRun0, float run1 = EuroRun1)
        {
            var yellow = Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f); var rubber = Shapes.Mat(Shapes.Hex("#26272A"), 0.12f); var edge = Surf.Get("gravel", "#8E8A80", 1, true) ?? concrete;
            var lampW = Shapes.Glow(Shapes.Hex("#FFF1CC")); var lampB = Shapes.Glow(Shapes.Hex("#4A7CFF")); var lampG = Shapes.Glow(Shapes.Hex("#5CE08A")); var lampR = Shapes.Glow(Shapes.Hex("#FF5A4A")); var dark = Shapes.Mat(Shapes.Hex("#24272C"), 0.3f);
            const float y = 0.05f, line = 0.064f; float x0r = run0, x1r = run1, mid = (run0 + run1) / 2, t0 = run0 + 80, t1 = run1 - 80;
            // Cuts a rect at the tile lines, so each piece hangs on the ground it lies on.
            void Lay(Material m, float x0, float z0, float x1, float z1, float up, float uv)
            {
                for (float x = Mathf.Floor(x0 / 200) * 200; x < x1; x += 200)
                    for (float z = Mathf.Floor((z0 + 100) / 200) * 200 - 100; z < z1; z += 200)
                    {
                        float a = Mathf.Max(x, x0), b = Mathf.Min(x + 200, x1), c = Mathf.Max(z, z0), d = Mathf.Min(z + 200, z1);
                        if (b - a > 0.01f && d - c > 0.01f) K((a + b) / 2, (c + d) / 2).Ground(m, l.R(a, c, b, d), up, uv);
                    }
            }
            void Mark(Material m, float x, float z, float w, float d, float up = line) => K(x, z).Box(m, l.W(x, up, z), new Vector3(w, 0.008f, d), 0, 0.5f);
            void Light(Material m, float x, float z) { var k = K(x, z); k.Cyl(dark, l.W(x, 0, z), 0.09f, 0.28f, 6); k.Dome(m, l.W(x, 0.28f, z), 0.12f, 0.13f, 7, 2); }

            // The runway, 1,500 m of asphalt, 45 m wide, between gravel shoulders: long enough for the airliners.
            Lay(edge, x0r - 10, -1279, x1r + 10, -1221, 0.03f, 0.25f); Lay(tarmac, x0r, -1272.5f, x1r, -1227.5f, y, 0.25f);
            foreach (float z in new[] { -1270.6f, -1229.4f }) for (float x = x0r + 20; x < x1r - 20; x += 40) Mark(white, x + 20, z, 40, 0.9f);
            for (float x = x0r + 140; x < x1r - 140; x += 50) Mark(white, x + 15, -1250, 30, 0.9f);
            foreach (int e in new[] { -1, 1 })
            {
                float end = mid + e * (mid - x0r - 18);   // the start of the paving you touch down on
                for (int b = 0; b < 12; b++) Mark(white, end - e * 16, -1250 + (b < 6 ? -3.6f - b * 3.1f : 3.6f + (b - 6) * 3.1f), 30, 1.7f);
                // The big touchdown blocks, the pairs after them, and the number: 09 from the west, 27 from the east.
                foreach (int s in new[] { -1, 1 }) { Mark(white, end - e * 200, -1250 + s * 9.5f, 45, 6); foreach (float d in new[] { 110f, 290f }) for (int q = 0; q < 2; q++) Mark(white, end - e * d, -1250 + s * (8 + q * 3.4f), 22, 1.8f); }
                void Digit(int n, float across)
                {
                    // Seven strokes, 9 m tall, read by the pilot rolling away from this end.
                    int bits = new[] { 0x77, 0, 0x5D, 0, 0, 0, 0, 0x25, 0, 0x2F }[n];   // 0, 2, 7 and 9 are the ones needed
                    void S(int bit, float a, float h, float w, float t) { if ((bits >> bit & 1) != 0) Mark(white, end - e * (42 + h), -1250 + e * (across + a) * 1f, t, w); }
                    S(0, 0, 9, 4, 1); S(1, -1.6f * 1, 6.75f, 0.9f, 4.6f); S(2, 1.6f, 6.75f, 0.9f, 4.6f); S(3, 0, 4.5f, 4, 1); S(4, -1.6f, 2.25f, 0.9f, 4.6f); S(5, 1.6f, 2.25f, 0.9f, 4.6f); S(6, 0, 0, 4, 1);
                }
                Digit(e < 0 ? 0 : 2, 3); Digit(e < 0 ? 9 : 7, -3);
                // Black tyre streaks where everybody lands.
                for (int s = 0; s < 14; s++) { float x = end - e * (150 + s * 29 % 170), z = -1250 + (s % 2 == 0 ? -1 : 1) * (2.3f + s % 5 * 0.55f); Mark(rubber, x, z, 46 + s * 13 % 30, 0.34f, 0.0575f); }
                for (float z = -1270; z <= -1230; z += 4) { Light(lampG, end + e * 1.4f, z); if (((int)z / 4) % 2 == 0) Light(lampR, end + e * 16, z); }
                // Approach lights out to the fence.
                for (int s = 1; s < 9; s++) for (int q = -2; q <= 2; q++) if (end + e * (24 + s * 24) > run0 - 40 && end + e * (24 + s * 24) < run1 + 90) Light(lampW, end + e * (24 + s * 24), -1250 + q * 1.6f);
            }
            for (float x = x0r + 20; x <= x1r - 20; x += 40) { Light(lampW, x, -1274.2f); Light(lampW, x, -1225.8f); }

            // The taxiway behind it, the turn-offs and the apron at the gates.
            Lay(edge, t0 - 6, -1217, t1 + 6, -1189, 0.03f, 0.25f); Lay(tarmac, t0, -1212, t1, -1194, y + 0.002f, 0.25f);
            for (float x = t0 + 10; x < t1 - 40; x += 40) Mark(yellow, x + 20, -1203, 40, 0.3f);
            foreach (float x in new[] { t0 + 10, -2620f, -2440f, -2200f, -1960f, -1740f, t1 - 10 }) { Lay(tarmac, x - 11, -1229, x + 11, -1210, y + 0.004f, 0.25f); Mark(yellow, x, -1216, 0.3f, 26); for (int q = 0; q < 2; q++) { Mark(yellow, x, -1221 + q * 0.8f, 21, 0.28f); } for (float s = -10; s < 10; s += 2) Mark(yellow, x + s + 0.5f, -1219.2f, 1, 0.28f); }
            for (float x = t0 + 10; x <= t1 - 10; x += 28) { Light(lampB, x, -1213.4f); Light(lampB, x, -1192.6f); }
            Lay(concrete, -2380, -1194, -1920, -1086, y - 0.002f, 0.1f);
            var joint = Shapes.Mat(Shapes.Hex("#8E9196"), 0.1f);
            for (float x = -2370; x < -1920; x += 15) Mark(joint, x, -1140, 0.09f, 106, 0.054f);
            for (float z = -1185; z < -1088; z += 15) for (float x = -2380; x < -1920; x += 115) Mark(joint, x + 57.5f, z, 115, 0.09f, 0.054f);
            for (int g = 0; g < 5; g++)
            {
                // Each gate's lead-in line, stop bar and safety box.
                float x = -2270 + g * 60; Mark(yellow, x, -1157, 0.3f, 74); Mark(yellow, x, -1121, 4, 0.3f); foreach (int e in new[] { -1, 1 }) { Mark(white, x + e * 26, -1138, 0.16f, 62); for (float z = -1165; z < -1110; z += 5) Mark(Shapes.Mat(Shapes.Hex("#C4262E"), 0.3f), x + e * 27, z, 0.2f, 2.5f); }
                foreach (int e in new[] { -1, 1 }) Light(lampB, x + e * 30, -1192);
            }
        }

        /// A long name over a building: letters on a dark band, one set for the street and, if asked, one that
        /// reads the right way round from the airfield behind.
        public static void EuroRoofSign(Abroad.Land l, Kit k, Vector3 at, string text, string ink, string band, float width, float high, bool bothSides)
        {
            var board = Shapes.Mat(Shapes.Hex(band), 0.35f); var frame = Shapes.Mat(Shapes.Hex("#5A6068"), 0.55f); float wide = Mathf.Min(width, text.Length * high * 0.66f + 2);
            k.Box(board, at - Vector3.forward * 0.28f, new Vector3(wide, high * 1.24f, 0.34f), 0, 0.5f, true, true);
            for (float x = -wide / 2 + 1; x < wide / 2; x += 4) foreach (int e in new[] { -1, 1 }) k.Box(frame, at + new Vector3(x, e * high * 0.64f, -0.28f), new Vector3(3.9f, 0.1f, 0.44f), 0, 0.5f, true, true);
            Jet.Letters(l.Root, at, 0, text, ink, width, high);
            if (bothSides) Jet.Letters(l.Root, at - Vector3.forward * 0.56f, 180, text, ink, width, high);
        }
    }
}
