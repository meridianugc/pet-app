using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What makes the middle of Santa Monica a place to stay in: bands and painters on the Promenade with people round them,
    /// neon over the sidewalks of the side streets, paintings on the backs of the shops where the parking is.
    public partial class Town
    {
        void DowntownLife(Kit k, List<(Rect foot, int look, int floors, int streets, int joined, int seed)> list, int i, int row)
        {
            int n = 0, art = 0; foreach (var (foot, _, floors, streets, joined, seed) in list)
            {
                n++; if (foot.height > 18 || row == 0 && (streets & 1) != 0) continue; int front = (streets & 1) != 0 ? 0 : 1, back = 1 - front; if (floors > 1 && (n + i + row) % 3 == 0) { var e = new Side(foot, front); NeonBlade(k, e, 0.9f + seed % 2 * (e.Wide - 1.8f), seed + i, false); }
                if (art > 1 || (streets & (1 << back)) != 0 || foot.width < 9.5f || (n + i) % 2 == 0) continue; float cut = Mathf.Max(0.6f, (foot.width - 13) / 2); WallArt(k, new Side(Rect.MinMaxRect(foot.xMin + cut, foot.yMin - 0.04f, foot.xMax - cut, foot.yMax + 0.04f), back), 4.25f, (i * 2 + row + art * 3 + 6) % 6); art++;
            }
        }

        void PromenadeLife(Kit k, CityFronts fronts, int i, float x0, float x1)
        {
            const float Z = West.ThirdZ; float mid = (x0 + x1) / 2;
            // The upper end has a band, the lower one somebody who draws you, and somebody who dances.
            if (i == 2) StreetBand(k, fronts, V(x1 - 9, 0.03f, Z), 90); else Painter(k, fronts, V(x1 - 9.5f, 0.03f, Z), 90, i);
            if (i == 2) Painter(k, fronts, V(x0 + 9.5f, 0.03f, Z), 270, i + 3); else Dancers(fronts, V(x0 + 11, 0.03f, Z), i);
            for (int j = 0; j < 7; j++) { float side = (j - 3) * 0.95f; if (i == 2) SeatAt(V(x1 - 15.6f - j * 5 % 3 * 0.6f, 0.03f, Z + side), 90 - side * 5, Rest.Stand); }
            // Friends who talk, and families on their way.
            foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 2; j++) { float x = mid + (j * 2 - 1) * 9.5f + e * 2; SeatAt(V(x, 0.03f, Z + e * 3.4f), 80 + i * 20, Rest.Stand); SeatAt(V(x + 1, 0.03f, Z + e * 3.4f + 0.3f), 262, Rest.Stand); if ((i + j) % 2 == 0) SeatAt(V(x + 0.5f, 0.03f, Z + e * 3.4f + 1), 180, Rest.Stand); }
        }

        /// An easel, two folding chairs and a rack of finished faces.
        void Painter(Kit k, CityFronts fronts, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var wood = Sf("timber", "#9A7448"); SeatAt(P(-0.9f, 0, 0.7f), yaw + 180, Rest.Stand); SeatAt(P(0, 0, -1.7f), yaw, Rest.Chair); foreach (float x in new[] { 1.3f, 2.3f }) SeatAt(P(x, 0, -1.2f), yaw - 40, Rest.Stand); Spot(P(0, 0, 1.9f), 0.5f); string[] pot = { "#C8452F", "#2F7F86", "#E3A13C", "#5B5FC7", "#F4EFE2" };
            fronts.Details.Add(d =>
            {
                foreach (int e in new[] { -1, 1 }) d.Tube(wood, P(e * 0.42f, 0, 0.1f), P(e * 0.08f, 1.9f, 0.3f), 0.025f, 5); d.Tube(wood, P(0, 0, 0.75f), P(0, 1.8f, 0.3f), 0.025f, 5); d.Box(wood, P(0, 0.85f, 0.17f), V(0.8f, 0.05f, 0.1f), yaw, 0.5f, true, true); Face(P(0, 1.24f, 0.2f), 0.62f, 0.74f, 180, seed);
                d.Box(Pt("#2F7F86", 0.3f), P(0, 0.44f, -1.7f), V(0.5f, 0.05f, 0.46f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) d.Tube(Pt("#C9CFD4", 0.7f), P(e * 0.23f, 0, -1.7f + f * 0.21f), P(e * 0.23f, 0.44f, -1.7f - f * 0.21f), 0.015f, 4);
                // The rack stands behind the one who draws, its pictures toward you.
                foreach (int e in new[] { -1, 1 }) d.Box(wood, P(e * 1.5f, 1, 1.9f), V(0.07f, 2, 0.07f), yaw, 0.5f, true, true); foreach (float y in new[] { 0.35f, 1.15f, 1.95f }) d.Box(wood, P(0, y, 1.9f), V(3, 0.05f, 0.07f), yaw, 0.5f, true, true); for (int r = 0; r < 2; r++) for (int c = 0; c < 4; c++) Face(P(-1.08f + c * 0.72f, 0.75f + r * 0.8f, 1.84f), 0.56f, 0.68f, 180, seed * 5 + c + r * 4);
                for (int c = 0; c < 5; c++) d.Cyl(Pt(pot[c], 0.5f), P(0.7f + c % 3 * 0.12f, 0, 0.6f + c / 3 * 0.13f), 0.05f, 0.12f, 8);
                void Face(Vector3 c, float w, float h, float turn, int s)
                {
                    s = Mathf.Abs(s); var f = q * Quaternion.Euler(0, turn, 0); Vector3 F(float x, float y, float o) => c + f * V(x * w, y * h, o); string[] back = { "#F4EFE2", "#CFE3E6", "#F3D9B8", "#E6D3E6" }, skin = { "#E3B08E", "#8E5B3C", "#C98A62", "#F0C9A8" }, hair = { "#2A1D16", "#8A4A22", "#D9B24A", "#3A3A44", "#A8302A" }; float t = yaw + turn; d.Box(Pt(back[s % 4], 0.3f), c, V(w, h, 0.03f), t, 0.5f, true, true);
                    void Round(string hex, float x, float y, float rx, float ry, float o) { var m = Pt(hex, 0.2f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; Vector3 u = F(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry, o), v = F(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry, o); d.Tri(m, F(x, y, o), u, v, Vector2.zero, Vector2.up, Vector2.right); d.Tri(m, F(x, y, o), v, u, Vector2.zero, Vector2.up, Vector2.right); } }
                    Round(hair[s % 5], 0, 0.1f, 0.3f, 0.3f, 0.018f); if (s % 2 == 0) Round(hair[s % 5], 0, -0.08f, 0.31f, 0.26f, 0.018f); Round(pot[s % 5], 0, -0.44f, 0.36f, 0.16f, 0.019f); Round(skin[s % 4], 0, -0.25f, 0.08f, 0.14f, 0.02f); Round(skin[s % 4], 0, 0.02f, 0.21f, 0.25f, 0.021f); Round(hair[s % 5], 0.03f, 0.23f, 0.21f, 0.1f, 0.023f); foreach (int e in new[] { -1, 1 }) Round("#23201E", e * 0.085f, 0.05f, 0.025f, 0.022f, 0.024f); Round("#A8453C", 0, -0.11f, 0.07f, 0.02f, 0.024f);
                }
            });
        }

        /// A square of taped-down floor, a box with music, a hat for coins, and the people who stopped.
        void Dancers(CityFronts fronts, Vector3 at, int seed)
        {
            for (int j = 0; j < 9; j++) { float a = -150 + j * 37.5f; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 3.7f + j % 2 * 0.5f); SeatAt(at + o, a + 180, Rest.Stand); } SeatAt(at + V(0.3f, 0, -0.4f), 200, Rest.Stand);
            fronts.Details.Add(d =>
            {
                var c = at; for (int x = 0; x < 4; x++) for (int z = 0; z < 4; z++) d.Box(Pt((x + z) % 2 == 0 ? "#F1EFE8" : "#1F2124", 0.7f), c + V(-1.35f + x * 0.9f, 0.012f, -1.35f + z * 0.9f), V(0.89f, 0.02f, 0.89f), 0, 0.5f, true, true);
                var b = c + V(-2.2f, 0, 1.6f); d.Box(Pt("#C8452F", 0.5f), b + V(0, 0.24f, 0), V(0.9f, 0.46f, 0.3f), 150, 0.5f, true, true); var q = Quaternion.Euler(0, 150, 0); foreach (int e in new[] { -1, 1 }) { d.Tube(Pt("#1F2124", 0.4f), b + V(0, 0.24f, 0) + q * V(e * 0.25f, 0, 0.14f), b + V(0, 0.24f, 0) + q * V(e * 0.25f, 0, 0.17f), 0.17f, 14); d.Tube(Pt("#C4CACF", 0.8f), b + V(0, 0.24f, 0) + q * V(e * 0.25f, 0, 0.165f), b + V(0, 0.24f, 0) + q * V(e * 0.25f, 0, 0.18f), 0.07f, 10); }
                var h = c + V(1.9f, 0, 1.9f); d.Cyl(Pt("#2A2D31", 0.3f), h, 0.24f, 0.02f, 14); d.Ring(Pt("#2A2D31", 0.3f), h, 0.14f, 0.16f, 12); for (int i = 0; i < 8; i++) d.Cyl(Pt(i % 3 == 0 ? "#D9B24A" : "#C4CACF", 0.8f), h + V(Mathf.Cos(i * 2.4f) * i * 0.012f, 0.03f + i * 0.004f, Mathf.Sin(i * 2.4f) * i * 0.012f), 0.025f, 0.006f, 7);
            });
        }
    }
}
