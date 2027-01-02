using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// City Terrace: the hills behind Boyle Heights, little houses in rows to the crest, so that LA goes on where its streets end.
    public static partial class SouthSights
    {
        /// A small house on a slope, its front to the city: walls to the ground below, a tiled roof, porch, door and windows, lit after dark.
        static void HillCottage(Kit k, Kit lit, float x, float z, int n, System.Func<float, float, float> ground)
        {
            string[] wall = { "#E8D9B8", "#D98E73", "#9FC2C4", "#F0EBDD", "#E3B75E", "#B9CDA0", "#CFA7A0", "#8FA9C4" }, roof = { "#A8553A", "#7E6A5C", "#8C4A3A", "#5E6268" }; float w = 9.5f + n * 7 % 5 * 0.8f, d = 8, tall = n % 4 == 0 ? 5.8f : 3.1f; float lo = Mathf.Min(ground(x - w / 2, z - d / 2), ground(x + w / 2, z - d / 2)), hi = Mathf.Max(ground(x - w / 2, z + d / 2), ground(x + w / 2, z + d / 2)), y = Mathf.Max(lo, hi - 1.6f) + 0.4f; lo = Mathf.Min(lo, hi);
            var body = P(wall[n * 5 % 8], 0.15f); var trim = P("#F4F1E8", 0.25f); var glass = P("#36454E", 0.8f); k.Block(P("#A59A88", 0.15f), V(x, lo - 2.5f, z), V(w + 0.3f, y - lo + 2.5f, d + 0.3f)); k.Block(body, V(x, y, z), V(w, tall, d)); k.Hip(P(roof[n * 3 % 4], 0.15f), V(x, y + tall, z), w, d, 1.9f, 0, 0.5f); float f = z - d / 2;
            void Win(float u, float v) { k.Box(trim, V(x + u, v, f - 0.03f), V(1.7f, 1.35f, 0.08f), 0, 0.5f, true, true); k.Box(glass, V(x + u, v, f - 0.09f), V(1.45f, 1.1f, 0.08f), 0, 0.5f, true, true); if (HillHouses.Tone != null && (n + (int)(u + v)) % 3 != 0) HillHouses.After(lit).Box(HillHouses.Lamp(), V(x + u, v, f - 0.24f), V(1.35f, 1, 0.02f), 0, 0.5f, true, true); }
            for (float v = y + 1.7f; v < y + tall; v += 2.8f) { Win(-w * 0.3f, v); Win(w * 0.3f, v); } k.Box(P(n % 3 == 0 ? "#8A3A2E" : "#4A6A78", 0.3f), V(x, y + 1.05f, f - 0.05f), V(1, 2.1f, 0.1f), 0, 0.5f, true, true); k.Box(trim, V(x, y + 2.5f, f - 0.9f), V(3.2f, 0.16f, 1.9f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(trim, V(x + e * 1.45f, y + 1.2f, f - 1.7f), V(0.14f, 2.5f, 0.14f), 0, 0.5f, true, true); k.Block(P("#B9B0A0", 0.15f), V(x, lo - 2.5f, f - 0.95f), V(3.2f, y - lo + 2.4f, 1.8f)); Solid(x - w / 2, z - d / 2 - 1.9f, x + w / 2, z + d / 2);
            // A palm or a round tree beside it.
            float q = x + w / 2 + 2.4f, g = ground(q, z); if (n % 3 == 0) { float h = 9 + n % 5; var top = V(q, g + h, z); k.Cyl(P("#8A7458", 0.1f), V(q, g - 1, z), 0.2f, h + 1, 6); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(P("#4F7A3A", 0.15f), top, top + o * 1.3f + Vector3.up * 0.45f, 0.2f, 4, false, 0.16f); k.Tube(P("#4F7A3A", 0.15f), top + o * 1.3f + Vector3.up * 0.45f, top + o * 2.3f - Vector3.up * 0.5f, 0.16f, 4, true, 0.03f); } } else if (n % 3 == 1) { k.Cyl(P("#6B543E", 0.1f), V(q, g - 1, z), 0.16f, 2.6f, 6); k.Dome(P("#55803F", 0.1f), V(q, g + 1.5f, z), 1.7f, 2.6f, 9, 4); k.Dome(P("#55803F", 0.1f), V(q, g + 1.7f, z), 1.7f, -1, 9, 3); }
        }

        public static IEnumerable<int> Terrace(Kit k, Kit lit, float x0, float x1, int seed, System.Func<float, float, float> ground)
        {
            var road = P("#6B6A68", 0.15f); int made = 0; for (int row = 0; row < 9; row++)
            {
                float z = 4176 + row * 27; for (float x = x0 + 9 + row % 2 * 5; x < x1 - 10; x += 17.5f) { int n = Mathf.RoundToInt(x + 900) / 7 + row * 11 + seed; if (n % 11 == 5 || Mathf.Abs(x) < 42) continue; HillCottage(k, lit, x, z + n % 3 * 0.8f, n, ground); if (++made % 3 == 0) yield return 1; }
                // The street in front of the row, laid along the slope.
                float s = z - 12; for (float x = x0; x < x1 - 1; x += 9) { float b = Mathf.Min(x + 9, x1); if (b > -38 && x < 38) continue; Vector3 G(float u, float v) => V(u, Mathf.Max(ground(u, v), ground(u, s)) + 0.3f, v); Lay(k, road, G(x, s - 2.8f), G(b, s - 2.8f), G(b, s + 2.8f), G(x, s + 2.8f)); Facing(k, road, G(x, s - 2.8f), G(b, s - 2.8f), G(b, s - 2.8f) - Vector3.up * 2, G(x, s - 2.8f) - Vector3.up * 2, V(0, 0, -1)); } yield return 1;
            }
        }
    }

    public partial class Town
    {
        void PlanTerrace()
        {
            float[] at = { -672, -512, -352, -192, -36 }; for (int i = 0; i + 1 < at.Length; i++) { float a = at[i], b = at[i + 1]; int n = i; Put("City Terrace", a, 4156, b, 4410, 900, West.TownY, t => t.TerraceSteps(a, b, n)); } Put("City Terrace", 36, 4156, 300, 4410, 900, West.TownY, t => t.TerraceSteps(36, 300, 5));
        }
        IEnumerator TerraceSteps(float a, float b, int n) { SouthPaints(this); var k = new Kit { Chart = true }; var lit = new Kit(); foreach (int _ in SouthSights.Terrace(k, lit, a, b, n * 3, (x, z) => West.Ground(x, z) - West.TownY)) yield return null; LitAfterDark(HillHouses.After(lit), root, "Hill windows after dark"); var up = Steps(k, root, "City Terrace"); while (up.MoveNext()) yield return null; }
    }
}
