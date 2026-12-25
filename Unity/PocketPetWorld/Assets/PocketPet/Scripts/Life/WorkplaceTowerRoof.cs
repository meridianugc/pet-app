using UnityEngine;

namespace PocketPet
{
    /// The rooftop of The Vantage: the pool, the bar under its pergola, two cabanas and the fire pit.
    public partial class Workplace
    {
        static readonly Town.Decor RoofDecor = Furnish("#A9764A", "#EFE8DA", "#D0704A", "#E2DAC9", "#E8C9A8", "#7A5536", false, 3);

        void RoofPool()
        {
            Town.Fit.Look = RoofDecor;
            FloorMat(Surf.Get("planks", "#A47C58"));
            // Stone round the water, timber everywhere else.
            var stone = Surf.Get("slabs", "#CBBFA8"); foreach (var r in Around(new Rect(1.6f, 4.6f, 14.8f, 8.8f))) Look.Ground(root, new Rect(O.x + r.x, O.z + r.y, r.width, r.height), 0.008f, stone, "Pool stone");
            SunkPool(0, "#7FD0D2", "#E2D8C4");
            var pool = Spot("rpool", "Infinity pool", V(9, 0, 9), V(12, 0.6f, 6), V(9, 0, 4.8f), 0);
            pool.Seat = P(9, -0.36f, 8.4f); pool.SeatYaw = 90; pool.SeatHeight = 0;

            // Loungers under parasols along the back, with lights strung over them.
            for (int i = 0; i < 4; i++) Put(new[] { "sunLounger" }, V(2.6f + i * 2.4f + (i % 2) * -0.5f, 0, 15.0f), 180, V(0.72f, 0.95f, 1.95f));
            foreach (float x in new[] { 3.55f, 8.35f }) { Put(new[] { "parasol" }, V(x, 0, 16.1f), 0, V(2.7f, 2.6f, 2.7f), false); BlockRect(x - 0.1f, 16.05f, x + 0.1f, 16.15f); Put(new[] { "sideTable" }, V(x, 0, 14.7f), 180, V(0.42f, 0.44f, 0.42f)); Put(new[] { "mug" }, V(x, 0.44f, 14.7f), 180, V(0.1f, 0.14f, 0.1f), false); }
            Put(new[] { "towelShelf" }, V(10.9f, 0, 17.5f), 180, V(1.3f, 1.6f, 0.42f));
            foreach (float z in new[] { 13.7f, 17.2f }) Put(new[] { "stringLights" }, V(6.2f, 0, z), 180, V(9.4f, 3.0f, 0.1f), false);
            Sitter("sunbather", "OldClassy_Female", 8, V(2.6f, 0, 15.1f), 180, Gesture.Kind.Text, null, 0.42f);

            // The bar.
            Put(new[] { "pergola" }, V(18.0f, 0, 11.0f), 0, V(4.0f, 2.8f, 3.9f), false);
            Put(new[] { "longBar" }, V(17.3f, 0, 11.0f), 270, V(3.0f, 1.08f, 0.8f)); Put(new[] { "backBar" }, V(19.5f, 0, 11.0f), 270, V(2.6f, 2.1f, 0.5f));
            for (int i = 0; i < 3; i++) Put(new[] { "stoolBar" }, V(16.5f, 0, 10.0f + i), 90, V(0.42f, 0.76f, 0.42f), false);
            Stander("roofbar", "Suit_Male", 6, V(18.4f, 0, 11.2f), 270, Gesture.Kind.Pour, P(17.4f, 1.1f, 11.0f));

            // Two cabanas.
            foreach (float x in new[] { 21.2f, 25.2f })
            {
                Put(new[] { "pergola" }, V(x, 0, 14.6f), 0, V(3.3f, 2.6f, 3.2f), false); Rug(V(x, 0.012f, 14.3f), V(2.6f, 0.01f, 2.2f), "#D9CDB8");
                foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { 13.3f, 15.9f }) { Put(new[] { "drape" }, V(x + e * 1.42f, 0, z), 90, V(0.7f, 2.4f, 0.16f), false); BlockRect(x + e * 1.45f - 0.08f, z - 0.1f, x + e * 1.45f + 0.08f, z + 0.1f); }
                Put(new[] { "loungeSofa" }, V(x, 0, 15.4f), 180, V(2.3f, 0.8f, 0.95f)); Put(new[] { "tableCoffee" }, V(x, 0, 14.1f), 180, V(1.0f, 0.36f, 0.6f)); Put(new[] { "candles" }, V(x - 0.2f, 0.36f, 14.1f), 180, V(0.36f, 0.14f, 0.22f), false); Put(new[] { "bowls" }, V(x + 0.28f, 0.36f, 14.1f), 180, V(0.24f, 0.1f, 0.24f), false);
            }
            var cabana = Spot("cabana", "Cabana", V(21.2f, 0, 15.4f), V(2.3f, 0.9f, 0.95f), V(21.5f, 0, 12.5f), 180);
            cabana.Seat = P(21.2f, 0, 15.4f); cabana.SeatYaw = 180; cabana.SeatHeight = 0.45f;
            Sitter("sunset1", "Casual2_Female", 31, V(24.75f, 0, 15.4f), 180, Gesture.Kind.Sip);
            Sitter("sunset2", "Casual3_Male", 32, V(25.7f, 0, 15.4f), 180, Gesture.Kind.Talk);

            // The fire pit, with a bench that looks over the fire at the city.
            Look.Ground(root, new Rect(O.x + 19.2f, O.z + 3.2f, 5.6f, 5.6f), 0.008f, stone, "Fire stone");
            Put(new[] { "firePit" }, V(22, 0, 6), 0, V(1.7f, 0.46f, 1.7f), false); BlockRect(21, 5, 23, 7);
            Put(new[] { "fireBench" }, V(22, 0, 6), 180, V(5.0f, 0.86f, 0.78f), false);
            for (int x = 19; x < 25; x++) for (int z = 6; z < 9; z++) { float dx = x + 0.5f - 22, dz = z + 0.5f - 6, far = Mathf.Sqrt(dx * dx + dz * dz); if (far > 1.6f && far < 2.65f && dz > 0.6f) BlockRect(x + 0.4f, z + 0.4f, x + 0.6f, z + 0.6f); }
            var warm = new GameObject("Fire light").AddComponent<Light>(); warm.transform.SetParent(root, false); warm.transform.position = P(22, 1.0f, 6);
            warm.type = LightType.Point; warm.range = 6; warm.intensity = 1.3f; warm.color = Shapes.Hex("#FF8A3D"); warm.shadows = LightShadows.None;
            var fire = Spot("firepit", "Fire pit", V(22, 0, 6), V(1.8f, 0.6f, 1.8f), V(20.5f, 0, 5.5f), 90);
            fire.Seat = P(20.75f, 0, 7.6f); fire.SeatYaw = 142; fire.SeatHeight = 0.46f;

            Put(new[] { "viewScope" }, V(23.0f, 0, 0.75f), 0, V(0.46f, 1.5f, 0.5f), false); BlockRect(22.8f, 0.4f, 23.2f, 0.9f);
            Spot("view", "Roof edge", V(21, 0, 0.4f), V(6, 1.2f, 0.5f), V(21, 0, 1.3f), 180);
            foreach (var (x, z) in new[] { (0.7f, 0.7f), (27.3f, 0.7f), (0.7f, 17.3f), (27.3f, 17.3f), (16.5f, 7.5f) }) { Put(new[] { "palmPot" }, V(x, 0, z), 0, V(1.8f, 3.1f, 1.8f), false); BlockRect(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f); }
        }
    }
}
