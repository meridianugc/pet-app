using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The old subway entrance at the west end of Lost Avenue. The city never had a subway. Somebody built the way in anyway.
    public partial class Workplace
    {
        const float MetroX = 2.5f;

        IEnumerator MetroStairs()
        {
            var tile = Look.Tile("#E4DFD0", "#B4AC98", 2.5f); var band = Look.Tile("#6A4FA0", "#2A2140", 2.5f); var iron = Shapes.Mat(Shapes.Hex("#2F5A4A"), 0.6f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var black = Shapes.Glow(Shapes.Hex("#040506")); var glow = Shapes.Glow(Shapes.Hex("#CFF2DC")); var warm = Shapes.Glow(Shapes.Hex("#FFE0B0")); var yellow = Shapes.Mat(Shapes.Hex("#D9AE35"), 0.3f); var k = new Kit(); const float z0 = 38.62f, z1 = 40, h = 2.95f, half = 0.9f;
            foreach (var s in new[] { -1, 1 })
            {
                float x = MetroX + s * (half + 0.3f); k.Box(tile, P(x, h / 2, (z0 + z1) / 2), V(0.6f, h, z1 - z0), 0, 0.5f); k.Box(band, P(x, 0.55f, (z0 + z1) / 2), V(0.62f, 0.4f, z1 - z0 + 0.02f), 0, 0.5f); k.Box(bronze, P(MetroX + s * half, 1.25f, z0 - 0.02f), V(0.09f, 2.5f, 0.1f), 0, 0.5f, true, true); k.Box(iron, P(x, 0.09f, (z0 + z1) / 2), V(0.68f, 0.18f, z1 - z0 + 0.08f), 0, 0.5f);
                // A green globe each side, on a curl of iron.
                k.Tube(iron, P(x, h, z0 + 0.1f), P(x, h + 0.42f, z0 + 0.1f), 0.035f, 8); k.Dome(iron, P(x, h, z0 + 0.1f), 0.12f, 0.1f, 12, 3); Ball(k, glow, P(x, h + 0.6f, z0 + 0.1f), 0.2f, 14); k.Tube(bronze, P(MetroX + s * (half - 0.1f), 1.0f, z0 + 0.15f), P(MetroX + s * (half - 0.14f), 0.2f, z1 - 0.1f), 0.024f, 8);
            }
            k.Box(tile, P(MetroX, 2.72f, (z0 + z1) / 2), V(half * 2, 0.46f, z1 - z0), 0, 0.5f, true, true); k.Box(iron, P(MetroX, h + 0.05f, (z0 + z1) / 2 - 0.05f), V(half * 2 + 1.4f, 0.12f, z1 - z0 + 0.24f), 0, 0.5f, true, true); k.Box(warm, P(MetroX, 2.47f, (z0 + z1) / 2), V(0.9f, 0.03f, 0.16f), 0, 0.5f, true, true);
            // Going down: treads, each a little darker and a little smaller than the last.
            k.Box(black, P(MetroX, 1.22f, z1 - 0.42f), V(half * 2, 2.44f, 0.05f), 0, 0.5f); string[] shade = { "#8E857A", "#6F685F", "#544F49", "#3B3834", "#282624", "#191817", "#0F0F0E" };
            for (int i = 0; i < 7; i++) { float w = half * 2 - 0.05f - i * 0.1f, y = 0.98f - i * 0.12f; k.Box(Shapes.Mat(Shapes.Hex(shade[i]), 0.2f), P(MetroX, y, z1 - 0.455f - i * 0.002f), V(w, 0.075f, 0.02f), 0, 0.5f, true, true); if (i < 4) k.Box(yellow, P(MetroX, y + 0.044f, z1 - 0.46f - i * 0.002f), V(w, 0.013f, 0.02f), 0, 0.5f, true, true); }
            for (int i = 0; i < 2; i++) { k.Box(Surf.Get("slabs", "#8E857A", 1), P(MetroX, 0.02f, z0 + 0.22f + i * 0.4f), V(half * 2, 0.02f, 0.36f), 0, 0.5f); k.Box(yellow, P(MetroX, 0.034f, z0 + 0.08f + i * 0.4f), V(half * 2, 0.008f, 0.05f), 0, 0.5f); }
            // The turnstile's arm folds for a pass, and only for a pass.
            var post = P(MetroX + half + 0.95f, 0, z0 - 0.12f); k.Box(Surf.Get("brushed", "#8C949B", 1), post + V(0, 0.55f, 0), V(0.26f, 1.1f, 0.34f), 0, 0.5f); k.Box(bronze, post + V(0, 1.12f, 0), V(0.3f, 0.05f, 0.38f), 0, 0.5f, true, true); k.Box(glow, post + V(0, 0.92f, -0.175f), V(0.13f, 0.09f, 0.01f), 0, 0.5f, true, true);
            var bs = k.BuildSteps(root, "Subway entrance", true, true); while (bs.MoveNext()) yield return null;
            Sign(P(MetroX, 2.72f, z0 - 0.02f), 180, "DEEP LINE", "#4A3780", 1.72f, 0.36f); Sign(post + V(0, 0.68f, -0.18f), 180, "PASS", "#20262B", 0.22f, 0.1f);
            for (int x = 1; x < 5; x++) for (int z = 39; z < 40; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); Grid.Block(HouseGrid.ToCell(post)); UnderLamp(MetroX, 2.3f, z0 - 0.5f, "#D8F5E4", 7, 4);
            Station(BoxAt("Subway entrance", V(MetroX, 1.3f, 39.4f), V(1.8f, 2.6f, 1.0f)), "metro", "An old subway entrance", V(MetroX, 0, 38.1f), 0);
        }
    }
}
