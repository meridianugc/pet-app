using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside High Lonesome: a hall as high as a barn, a fire you could park a car in, a table laid for twenty with one plate on it,
    /// and a map of everywhere he has ever owned.
    public partial class Workplace
    {
        public const float LodgeW = 36, LodgeD = 26;
        /// His chair by the fire, and the map table.
        public Vector3 LodgeChair => P(15.9f, 0, 20.2f);
        public Thing LodgeMap { get; private set; }

        static Town.RoomLook LodgeLook => new Town.RoomLook { Floor = "planks", FloorHex = "#5A3E2B", Wall = "timber", WallHex = "#8A6242", Dado = "boards", DadoHex = "#3A271B", DadoH = 1.2f, Trim = "#2E2018", Frame = "#1B1512", Ceil = "beams", CeilHex = "#7A5A40", H = 8.4f, Lamp = "globe", LampHex = "#2B2622", Glow = "#FFE2B4", Light = "#FFD6A0", Power = 3.6f, View = "snow", Shop = true, Decor = Furnish("#4A3020", "#2A1D16", "#8E1F2A", "#C9B79C", "#3A2A22", "#1B1512", false, 1) };

        IEnumerator LodgeSteps()
        {
            Shell("planks", "#5A3E2B", "#503624", "#6E4A30", "#2E2018", null, "#8E1F2A", 0.9f, false); yield return null;
            var wood = Surf.Get("timber", "#6B4A30", 0.7f); var dark = Surf.Get("timber", "#3A271B", 0.7f); var stone = Surf.Get("cobble", "#857E74", 0.5f) ?? Shapes.Mat(Shapes.Hex("#857E74"), 0.1f); var black = Shapes.Mat(Shapes.Hex("#15171B"), 0.4f); var brass = Shapes.Mat(Shapes.Hex("#C9A24E"), 0.7f); var white = Shapes.Mat(Shapes.Hex("#EFE9DC"), 0.4f); var antler = Shapes.Mat(Shapes.Hex("#D8C9AC"), 0.2f); float H = Skin.H;

            // Whole trunks hold the roof up. They'll hold a bullet up too.
            var k = new Kit { Chart = true }; foreach (float x in new[] { 8.5f, 27.5f }) foreach (float z in new[] { 6.5f, 13f, 19.5f }) { k.Tube(wood, P(x, 0, z), P(x, H, z), 0.42f, 16); k.Tube(stone, P(x, 0, z), P(x, 0.7f, z), 0.6f, 14); foreach (int e in new[] { -1, 1 }) k.Tube(dark, P(x, H - 2.4f, z), P(x + e * 2.1f, H - 0.3f, z), 0.16f, 8); Block(V(x, 0, z), 0, V(1.1f, 3, 1.1f)); }
            foreach (float z in new[] { 6.5f, 13f, 19.5f }) k.Tube(dark, P(0.2f, H - 0.35f, z), P(LodgeW - 0.2f, H - 0.35f, z), 0.26f, 10); k.Build(root, "Trunks", true, true); yield return null;

            // The fireplace: river stone to the roof, a beam for a mantel, a fire that has been burning for years.
            k = new Kit { Chart = true }; const float fx = 18, fz = LodgeD; k.Box(stone, P(fx, H / 2, fz - 0.45f), V(5.6f, H, 0.9f)); foreach (int e in new[] { -1, 1 }) k.Box(stone, P(fx + e * 2.1f, 1.3f, fz - 1.3f), V(1.4f, 2.6f, 1.0f)); k.Box(stone, P(fx, 3.0f, fz - 1.2f), V(5.6f, 0.9f, 1.0f)); k.Box(black, P(fx, 1.25f, fz - 0.88f), V(2.8f, 2.5f, 0.04f)); k.Box(dark, P(fx, 3.6f, fz - 1.35f), V(6.4f, 0.34f, 1.1f)); k.Box(stone, P(fx, 0.12f, fz - 1.4f), V(5.8f, 0.24f, 1.2f));
            for (int i = 0; i < 5; i++) k.Tube(dark, P(fx - 1.0f + i * 0.12f, 0.3f + i % 2 * 0.2f, fz - 1.1f - i * 0.1f), P(fx + 1.0f - i * 0.1f, 0.34f + i % 3 * 0.12f, fz - 1.2f), 0.11f, 9); for (int i = 0; i < 13; i++) { float a = -1.0f + i * 0.167f; k.Cyl(Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#FF7A22" : i % 3 == 1 ? "#FFB23C" : "#FFD97A")), P(fx + a, 0.4f, fz - 1.15f - i % 2 * 0.12f), 0.15f, 1.25f - Mathf.Abs(a) * 0.6f - i % 4 * 0.14f, 7, false, 0.5f, 0.01f); }
            for (int i = 0; i < 7; i++) { float x = fx - 2.7f + i * 0.9f; if (i == 3) continue; k.Cyl(white, P(x, 3.77f, fz - 1.4f), 0.05f, 0.2f + i % 3 * 0.08f, 10); k.Cyl(Shapes.Glow(Shapes.Hex("#FFD27A")), P(x, 3.98f + i % 3 * 0.08f, fz - 1.4f), 0.02f, 0.06f, 6, false, 0.5f, 0.002f); }
            // An elk over it that has seen everything.
            { var c = P(fx, 5.4f, fz - 1.3f); var fur = Surf.Get("weave", "#6B4A32") ?? wood; k.Tube(fur, P(fx, 5.2f, fz - 0.9f), c + V(0, 0.1f, -0.3f), 0.42f, 12, true, 0.3f); k.Tube(fur, c + V(0, 0.2f, -0.2f), c + V(0, 0, -0.95f), 0.24f, 10, true, 0.13f); foreach (int e in new[] { -1, 1 }) { k.Dome(black, c + V(e * 0.2f, 0.26f, -0.42f), 0.04f, 0.04f, 8, 3); var a = c + V(e * 0.12f, 0.45f, -0.2f); Vector3 b = a; for (int i = 0; i < 5; i++) { var n = b + V(e * (0.34f - i * 0.05f), 0.24f + i * 0.05f, 0.04f); k.Tube(antler, b, n, 0.045f - i * 0.006f, 7); k.Tube(antler, n, n + V(e * 0.05f, 0.3f, -0.22f), 0.03f, 6, true, 0.006f); b = n; } } }
            BlockArea(16.05f, 24.05f, 19.95f, 26); k.Build(root, "Fireplace", true, true); var glow = new GameObject("Firelight").AddComponent<Light>(); glow.transform.SetParent(root, false); glow.transform.position = P(fx, 1.4f, fz - 3.2f); glow.type = LightType.Point; glow.range = 13; glow.intensity = 5; glow.color = Shapes.Hex("#FF9A4A"); glow.shadows = LightShadows.None; yield return null;

            // Two chairs in front of the fire. One of them is worn.
            Rug(V(fx, 0.012f, 20.2f), V(7.4f, 0.01f, 4.6f), "#6E1A22"); foreach (var (x, yaw) in new[] { (15.9f, 60f), (20.1f, 300f) }) Put(new[] { "loungeDesignChair", "loungeChair" }, V(x, 0, 20.9f), yaw, V(1.0f, 1.05f, 1.0f)); Put(new[] { "tableCoffee" }, V(fx, 0, 20.4f), 0, V(1.1f, 0.42f, 0.7f)); yield return null;

            // The long table.
            k = new Kit { Chart = true }; const float tz = 10.2f; k.Box(wood, P(18, 0.76f, tz), V(13, 0.1f, 1.5f)); foreach (int e in new[] { -1, 0, 1 }) { k.Box(dark, P(18 + e * 5.6f, 0.36f, tz), V(0.3f, 0.7f, 1.0f)); k.Box(dark, P(18 + e * 5.6f, 0.05f, tz), V(0.4f, 0.1f, 1.4f)); } for (float x = 13.5f; x < 23; x += 3) { k.Tube(brass, P(x, 0.81f, tz), P(x, 1.15f, tz), 0.02f, 8); foreach (int e in new[] { -1, 0, 1 }) { k.Tube(brass, P(x, 1.05f, tz), P(x + e * 0.16f, 1.14f, tz), 0.01f, 6); k.Cyl(white, P(x + e * 0.16f, 1.14f, tz), 0.018f, 0.16f, 8); k.Cyl(Shapes.Glow(Shapes.Hex("#FFD27A")), P(x + e * 0.16f, 1.31f, tz), 0.012f, 0.05f, 6, false, 0.5f, 0.002f); } }
            k.Disc(white, P(24.0f, 0.815f, tz), 0.15f, 20); k.Tube(brass, P(23.78f, 0.82f, tz - 0.1f), P(23.78f, 0.82f, tz + 0.1f), 0.008f, 5); k.Cyl(Shapes.Mat(new Color(0.9f, 0.95f, 1, 0.35f), 0.95f), P(24.1f, 0.81f, tz + 0.3f), 0.035f, 0.14f, 12); BlockArea(11.5f, 9.4f, 24.5f, 11); k.Build(root, "Long table", true, true);
            for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) Put(new[] { "chair", "chairCushion" }, V(12.8f + i * 2.05f, 0, tz + e * 1.25f), e > 0 ? 0 : 180, V(0.55f, 1.05f, 0.55f)); yield return null;

            // Antlers hung with lights over the table.
            k = new Kit { Chart = true }; foreach (float x in new[] { 14.5f, 21.5f }) { k.Tube(black, P(x, 5.2f, tz), P(x, H - 0.2f, tz), 0.025f, 6); for (int i = 0; i < 10; i++) { var o = Quaternion.Euler(0, i * 36, 0) * Vector3.forward; var a = P(x, 4.6f, tz) + o * 0.3f; var b = P(x, 4.4f, tz) + o * 1.15f; var c = b + o * 0.25f + Vector3.up * 0.42f; k.Tube(antler, a, b, 0.05f, 7); k.Tube(antler, b, c, 0.04f, 7, true, 0.012f); k.Tube(antler, P(x, 5.1f, tz), a, 0.04f, 6); k.Cyl(white, b + Vector3.up * 0.04f, 0.035f, 0.14f, 8); k.Dome(Shapes.Glow(Shapes.Hex("#FFDC9A")), b + Vector3.up * 0.18f, 0.035f, 0.08f, 8, 4); } } k.Build(root, "Antlers", false, true); yield return null;

            // Books and bottles down the right, a stair up to the gallery where he sleeps.
            for (int i = 0; i < 4; i++) Put(new[] { "bookcaseClosedDoors", "bookcaseOpen" }, V(35.6f, 0, 2.6f + i * 1.35f), 270, V(1.3f, 2.4f, 0.45f)); Put(new[] { "kitchenBar" }, V(4.4f, 0, 23.6f), 180, V(3.4f, 1.05f, 0.7f)); for (int i = 0; i < 4; i++) Put(new[] { "stoolBar" }, V(3.2f + i * 0.85f, 0, 22.5f), 0, V(0.42f, 0.8f, 0.42f)); yield return null;
            k = new Kit { Chart = true }; for (int i = 0; i < 18; i++) { float z = 11.2f + i * 0.34f, y = (i + 1) * 0.2f; k.Box(wood, P(34.6f, y - 0.04f, z), V(2.2f, 0.08f, 0.36f)); k.Box(dark, P(34.6f, y - 0.14f, z + 0.16f), V(2.2f, 0.18f, 0.03f)); if (i % 2 == 0) k.Tube(dark, P(33.5f, y, z), P(33.5f, y + 0.95f, z), 0.03f, 6); } k.Tube(wood, P(33.5f, 1.15f, 11.2f), P(33.5f, 4.55f, 17.0f), 0.06f, 8); k.Tube(dark, P(33.6f, 0, 11.1f), P(33.6f, 3.5f, 17.1f), 0.1f, 8); k.Box(wood, P(34.6f, 1.15f, 16.6f), V(2.2f, 2.3f, 2.6f)); BlockArea(33, 11, 36, 18);
            k.Box(wood, P(34.2f, 3.56f, 21.6f), V(3.4f, 0.16f, 8.8f)); k.Box(wood, P(26.7f, 3.56f, 24.6f), V(11.6f, 0.16f, 2.6f)); foreach (float x in new[] { 22f, 27.5f, 32.5f }) k.Tube(dark, P(x, 0, 23.4f), P(x, 3.5f, 23.4f), 0.14f, 10); k.Tube(dark, P(32.6f, 0, 18.4f), P(32.6f, 3.5f, 18.4f), 0.14f, 10); foreach (float x in new[] { 22f, 27.5f, 32.5f }) Block(V(x, 0, 23.4f), 0, V(0.4f, 3, 0.4f)); Block(V(32.6f, 0, 18.4f), 0, V(0.4f, 3, 0.4f));
            for (float x = 21.1f; x < 32.6f; x += 0.7f) k.Tube(dark, P(x, 3.64f, 23.36f), P(x, 4.6f, 23.36f), 0.03f, 6); k.Tube(wood, P(21, 4.62f, 23.36f), P(32.6f, 4.62f, 23.36f), 0.06f, 8); for (float z = 17.6f; z < 23.3f; z += 0.7f) k.Tube(dark, P(32.56f, 3.64f, z), P(32.56f, 4.6f, z), 0.03f, 6); k.Tube(wood, P(32.56f, 4.62f, 17.4f), P(32.56f, 4.62f, 23.36f), 0.06f, 8); k.Build(root, "Stair and gallery", true, true); yield return null;

            // The map: the coast, the city, the dry lake, the ranches, the mountains, each with his pins in it. Most have been pulled.
            k = new Kit { Chart = true }; const float mx = 29.6f, mz = 5; k.Box(wood, P(mx, 0.82f, mz), V(3.4f, 0.12f, 2.2f)); k.Box(brass, P(mx, 0.885f, mz), V(3.2f, 0.012f, 2.0f)); foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -0.9f, 0.9f }) k.Box(dark, P(mx + x, 0.38f, mz + z), V(0.14f, 0.76f, 0.14f)); BlockArea(27.9f, 3.9f, 31.3f, 6.1f);
            foreach (var (x, z, w, d, hex) in new[] { (-1.3f, 0f, 0.5f, 1.9f, "#4F8FA8"), (-0.75f, 0f, 0.6f, 1.9f, "#8FA06A"), (-0.1f, 0.5f, 0.7f, 0.9f, "#D2B06E"), (-0.1f, -0.5f, 0.7f, 0.9f, "#B8936A"), (0.65f, -0.4f, 0.8f, 1.1f, "#A6A05E"), (0.65f, 0.55f, 0.8f, 0.8f, "#E8EDF2"), (1.3f, 0f, 0.5f, 1.9f, "#7F9A68") }) k.Box(Shapes.Mat(Shapes.Hex(hex), 0.15f), P(mx + x, 0.9f, mz + z), V(w, 0.03f, d)); for (int i = 0; i < 6; i++) k.Dome(white, P(mx + 0.4f + i * 0.11f, 0.915f, mz + 0.4f + i % 3 * 0.15f), 0.09f, 0.1f + i % 3 * 0.05f, 7, 3);
            for (int i = 0; i < 26; i++) { var q = P(mx - 1.1f + i * 0.61f % 2.4f, 0.92f, mz - 0.85f + i * 0.37f % 1.7f); bool left = i % 7 == 0; if (left) { k.Tube(brass, q, q + V(0, 0.13f, 0), 0.006f, 5); k.Dome(Shapes.Mat(Shapes.Hex("#B3202A"), 0.6f), q + V(0, 0.13f, 0), 0.025f, 0.03f, 8, 4); } else k.Disc(black, q, 0.008f, 6); } k.Build(root, "Map table", true, true); var spot = Group("Map", V(mx, 0.95f, mz)); LodgeMap = MakeThing(spot, "story-map", "His map", V(mx, 0, mz + 1.6f), 180); yield return null;

            // Skins, skis, and wood for a long winter.
            k = new Kit { Chart = true }; for (int i = 0; i < 34; i++) { int row = i / 9; float z = 14.6f + i % 9 * 0.36f + row % 2 * 0.18f; var a = P(0.25f, 0.17f + row * 0.31f, z); k.Tube(wood, a, a + V(0.95f, 0, 0), 0.165f, 9); k.Tube(antler, a + V(0.95f, 0, 0), a + V(0.96f, 0, 0), 0.14f, 9); } BlockArea(0, 14, 1.4f, 18.2f); for (int i = 0; i < 4; i++) { float x = 5.4f + i * 0.5f; foreach (int e in new[] { -1, 1 }) k.Box(i % 2 == 0 ? Shapes.Mat(Shapes.Hex("#B3202A"), 0.6f) : black, P(x + e * 0.06f, 1.05f, 0.35f), V(0.09f, 2.0f, 0.03f), new Quaternion(0, 0, 0, 1), Vector2.one, true, true); } k.Box(dark, P(6.15f, 1.5f, 0.22f), V(2.4f, 0.1f, 0.12f)); BlockArea(5, 0, 7.4f, 0.6f); k.Build(root, "Wood and skis", true, true); Rug(V(5, 0.012f, 12), V(3.4f, 0.01f, 5), "#4A3A30"); foreach (var (x, z) in new[] { (12f, 0.9f), (24f, 0.9f) }) Put(new[] { "palmPot", "pottedPlant" }, V(x, 0, z), 0, V(0.7f, 1.6f, 0.7f));
            Exit.Id = "story-down"; Exit.Title = "The snow"; yield return null;
        }
    }
}
