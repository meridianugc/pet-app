using UnityEngine;

namespace PocketPet
{
    /// The two city train stations on the street, and the airport's lights after dark: blue along the
    /// taxiways, the approach lights, tall floodlights over the aprons and the beacon on the tower.
    public partial class Town
    {
        public static readonly Vector3 TowerAt = new Vector3(560, 0, 1160);
        public static readonly Vector3 AirStationDoor = new Vector3(320.6f, 0, 595), AirStationStand = new Vector3(319.2f, 0, 595);
        public static readonly Vector3 DownStationDoor = new Vector3(-55.0f, 0, -83), DownStationStand = new Vector3(-53.4f, 0, -83);
        /// The lawn the downtown station stands on, kept clear of trees.
        static readonly Rect DownStation = Rect.MinMaxRect(-64, -90, -52, -76);

        /// The way down to the trains in the hotel's east leg.
        void AirStation(Kit k)
        {
            var at = AirStationDoor; var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var glow = Shapes.Glow(Shapes.Hex("#FFE3B0"));
            k.Box(Shapes.Mat(Shapes.Hex("#1E2A34"), 0.95f), at + V(0.1f, 1.5f, 0), V(0.1f, 3, 4.2f), 0, 0.5f); k.Box(glow, at + V(0.03f, 2.85f, 0), V(0.06f, 0.12f, 4), 0, 0.5f);
            foreach (var dz in new[] { -2.1f, 0, 2.1f }) k.Box(brass, at + V(0.02f, 1.5f, dz), V(0.12f, 3, 0.1f), 0, 0.5f);
            k.Box(brass, at + V(-1.2f, 3.2f, 0), V(2.8f, 0.14f, 5.4f), 0, 0.5f, true, true);
            Sign(at + V(-0.35f, 4.2f, 0), 270, "TRAIN TO DOWNTOWN", "#7A3E9D", 6, 0.9f, AirRoot);
        }

        /// Downtown Station: a little glass and brass pavilion at the edge of Maple Park.
        void DowntownStation()
        {
            var k = new Kit(); var c = V(-58.6f, 0, -83); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var green = Shapes.Mat(Shapes.Hex("#274B3C"), 0.6f); var glass = Shapes.Mat(Shapes.Hex("#8FB7C9"), 0.95f); var stone = EuroTex.Stone("#CFC6B6"); var dark = Shapes.Mat(Shapes.Hex("#1E2A34"), 0.9f); var warm = Shapes.Glow(Shapes.Hex("#FFE3B0"));
            const float hx = 3.6f, hz = 4.4f, h = 3.4f; var lit = new Kit();
            k.Ground(stone, Rect.MinMaxRect(c.x - 5, c.z - 6, -52.2f, c.z + 6), 0.034f, 0.5f);
            k.Block(stone, c, V(hx * 2 + 0.3f, 0.7f, hz * 2 + 0.3f), 0, 0.5f); k.Box(glass, c + V(0, 0.7f + (h - 0.7f) / 2, 0), V(hx * 2, h - 0.7f, hz * 2), 0, 0.2f, false);
            for (float z = -hz; z <= hz + 0.01f; z += hz / 3) foreach (var x in new[] { -hx, hx }) k.Box(green, c + V(x, h / 2, z), V(0.16f, h, 0.16f), 0, 0.5f);
            for (float x = -hx; x <= hx + 0.01f; x += hx / 2) foreach (var z in new[] { -hz, hz }) k.Box(green, c + V(x, h / 2, z), V(0.16f, h, 0.16f), 0, 0.5f);
            foreach (var y in new[] { 2.5f, h }) { foreach (var x in new[] { -hx, hx }) k.Box(green, c + V(x, y, 0), V(0.2f, 0.18f, hz * 2 + 0.2f), 0, 0.5f); foreach (var z in new[] { -hz, hz }) k.Box(green, c + V(0, y, z), V(hx * 2 + 0.2f, 0.18f, 0.2f), 0, 0.5f); }
            // A curved copper roof with a glass lantern along the top.
            var copper = Shapes.Mat(Shapes.Hex("#6FA08C"), 0.4f); const int seg = 8; Vector3 R(float z, float a) => c + V(-Mathf.Cos(a) * (hx + 0.7f), h + 0.05f + Mathf.Sin(a) * 1.7f, z);
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI / seg, b = (i + 1) * Mathf.PI / seg; var m = i == 3 || i == 4 ? glass : copper; k.Face(m, R(-hz - 0.7f, a), R(hz + 0.7f, a), R(hz + 0.7f, b), R(-hz - 0.7f, b), Vector2.one * 0.4f); k.Face(m, R(hz + 0.7f, a), R(-hz - 0.7f, a), R(-hz - 0.7f, b), R(hz + 0.7f, b), Vector2.one * 0.4f); foreach (var z in new[] { -hz - 0.7f, 0, hz + 0.7f }) k.Tube(brass, R(z, a), R(z, b), 0.07f, 6, false); foreach (var (z, f) in new[] { (-hz, -1), (hz, 1) }) { var o = c + V(0, h + 0.05f, z); if (f < 0) k.Tri(glass, o, R(z, a), R(z, b), Vector2.zero, Vector2.up, Vector2.one); else k.Tri(glass, o, R(z, b), R(z, a), Vector2.zero, Vector2.up, Vector2.one); } }
            // Doors on the street side, with a clock over them.
            k.Box(dark, c + V(hx + 0.06f, 1.3f, 0), V(0.12f, 2.6f, 3.6f), 0, 0.5f); foreach (var dz in new[] { -1.8f, 0, 1.8f }) k.Box(brass, c + V(hx + 0.14f, 1.3f, dz), V(0.1f, 2.6f, 0.1f), 0, 0.5f); foreach (var dz in new[] { -0.25f, 0.25f }) k.Box(brass, c + V(hx + 0.18f, 1.1f, dz), V(0.05f, 0.6f, 0.05f), 0, 0.5f);
            Sign(c + V(hx + 0.2f, 2.95f, 0), 90, "DOWNTOWN STATION", "#7A3E9D", 5.4f, 0.62f); k.Tube(brass, c + V(hx + 0.55f, 4.25f, 0), c + V(hx + 0.75f, 4.25f, 0), 0.55f, 20); k.Tube(Shapes.Mat(Shapes.Hex("#F8F6EE"), 0.3f), c + V(hx + 0.74f, 4.25f, 0), c + V(hx + 0.78f, 4.25f, 0), 0.47f, 20); k.Box(dark, c + V(hx + 0.8f, 4.4f, 0), V(0.02f, 0.32f, 0.05f), 0, 0.5f); k.Box(dark, c + V(hx + 0.8f, 4.25f, 0.12f), V(0.02f, 0.05f, 0.26f), 0, 0.5f); k.Tube(brass, c + V(hx, 4.25f, 0), c + V(hx + 0.6f, 4.25f, 0), 0.06f, 6);
            // Through the glass: the ticket hall's back wall, and the tops of the stairs.
            foreach (var dz in new[] { -3.1f, 3.1f }) lit.Box(warm, c + V(hx + 0.03f, 1.6f, dz), V(0.04f, 1.6f, 1.6f), 0, 0.5f); foreach (var z in new[] { -hz - 0.03f, hz + 0.03f }) foreach (var dx in new[] { -1.8f, 0, 1.8f }) lit.Box(warm, c + V(dx, 1.6f, z), V(1.5f, 1.6f, 0.04f), 0, 0.5f);
            // Planters, bike racks, a globe lamp either side of the path.
            foreach (var dz in new[] { -3.4f, 3.4f }) { var p = c + V(hx + 1.5f, 0, dz); k.Cyl(stone, p, 0.5f, 0.6f, 12, true, 0.5f, 0.6f); k.Dome(Shapes.Mat(Shapes.Hex("#4F7F45"), 0.1f), p + V(0, 0.6f, 0), 0.6f, 0.8f, 10, 4); Solids.Add(new Rect(p.x - 0.5f, p.z - 0.5f, 1, 1)); }
            foreach (var dz in new[] { -5.2f, 5.2f }) { var p = c + V(hx + 1.6f, 0, dz); k.Cyl(green, p, 0.07f, 3, 8); k.Dome(Shapes.Mat(Shapes.Hex("#F6F1E4"), 0.4f), p + V(0, 3, 0), 0.24f, 0.4f, 10, 5); lit.Dome(warm, p + V(0, 2.98f, 0), 0.27f, 0.45f, 10, 5); }
            for (int i = 0; i < 4; i++) { var p = c + V(-1.6f + i * 0.9f, 0, -hz - 1.1f); foreach (var dz in new[] { -0.35f, 0.35f }) k.Tube(Steel, p + V(0, 0, dz), p + V(0, 0.8f, dz), 0.03f, 6, false); k.Tube(Steel, p + V(0, 0.8f, -0.35f), p + V(0, 0.8f, 0.35f), 0.03f, 6, false); }
            k.Build(root, "Downtown Station", true, true);
            foreach (var r in lit.Build(root, "Station lights", false).GetComponentsInChildren<Renderer>()) { r.enabled = false; LampGlows.Add(r); }
            Solids.Add(Rect.MinMaxRect(c.x - hx - 0.2f, c.z - hz - 0.2f, c.x + hx + 0.2f, c.z + hz + 0.2f)); Roofs.Add((Rect.MinMaxRect(c.x - hx, c.z - hz, c.x + hx, c.z + hz), 5.5f)); Map.Add((Rect.MinMaxRect(c.x - hx, c.z - hz, c.x + hx, c.z + hz), Shapes.Hex("#7A3E9D"), 3)); Pins.Add((new Vector2(c.x, c.z), Shapes.Hex("#7A3E9D"), "Downtown Station"));
        }

        /// The airfield after dark.
        void AirfieldLights(Kit k)
        {
            var lit = new Kit(); var blue = Shapes.Glow(Shapes.Hex("#3F7BFF")); var green = Shapes.Glow(Shapes.Hex("#3DDC97")); var red = Shapes.Glow(Shapes.Hex("#FF4A3D")); var white = Shapes.Glow(Shapes.Hex("#FFF6DC"));
            // Soft pools of light on the ground, under the floodlights and around every taxiway lamp.
            var soft = new Kit(); Material Shine(string hex, float strength) { var m = new Material(Resources.Load<Material>("PocketPet/Particle")); var c = Shapes.Hex(hex); c.a = strength; Shapes.SetColor(m, c); return m; }
            var flood = Shine("#FFE2B0", 0.42f); var blueShine = Shine("#3F7BFF", 0.75f); var greenShine = Shine("#3DDC97", 0.5f);
            void Pool(Material m, Vector3 p, float r) => soft.Quad(m, p + V(-r, 0, -r), p + V(-r, 0, r), p + V(r, 0, r), p + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            foreach (var z in new[] { 826f, 937, 1083, 1192 }) for (float x = -40; x <= 640; x += 20) { foreach (var e in new[] { -11.6f, 11.6f }) Pool(blueShine, V(x, 0.13f, z + e), 1.7f); Pool(greenShine, V(x + 10, 0.13f, z), 1.2f); }
            foreach (var x in new[] { -48f, 648 }) for (float z = 846; z <= 1176; z += 20) foreach (var e in new[] { -11.6f, 11.6f }) Pool(blueShine, V(x + e, 0.13f, z), 1.7f);
            // Blue down both edges of every taxiway, green down the middle.
            foreach (var z in new[] { 826f, 937, 1083, 1192 }) for (float x = -40; x <= 640; x += 20) { foreach (var e in new[] { -11.6f, 11.6f }) lit.Box(blue, V(x, 0.28f, z + e), V(0.28f, 0.3f, 0.28f), 0, 0.5f); lit.Box(green, V(x + 10, 0.15f, z), V(0.3f, 0.04f, 0.3f), 0, 0.5f); }
            foreach (var x in new[] { -48f, 648 }) for (float z = 846; z <= 1176; z += 20) foreach (var e in new[] { -11.6f, 11.6f }) lit.Box(blue, V(x + e, 0.28f, z), V(0.28f, 0.3f, 0.28f), 0, 0.5f);
            // Green across the start of a runway, red across the end.
            foreach (var x in new[] { SideW, SideE }) for (float dx = -18; dx <= 18; dx += 3) { lit.Box(green, V(x + dx, 0.25f, SideS - 1), V(0.35f, 0.3f, 0.2f), 0, 0.5f); lit.Box(red, V(x + dx, 0.25f, SideN + 1), V(0.35f, 0.3f, 0.2f), 0, 0.5f); }
            for (float dz = -18; dz <= 18; dz += 3) { lit.Box(green, V(RunwayW0 - 1, 0.25f, RunwayZ + dz), V(0.2f, 0.3f, 0.35f), 0, 0.5f); lit.Box(red, V(RunwayW1 + 1, 0.25f, RunwayZ + dz), V(0.2f, 0.3f, 0.35f), 0, 0.5f); }
            // Floodlight masts on the aprons.
            var mast = Shapes.Mat(Shapes.Hex("#9AA1AB"), 0.6f);
            foreach (var z in new[] { 908f, 966, 1054, 1112 }) for (float x = 116; x <= 484; x += 92)
            {
                float f = z == 908 || z == 1054 ? -1 : 1; k.Cyl(mast, V(x, 0, z), 0.28f, 20, 8, true, 0.5f, 0.14f); k.Box(DarkSteel, V(x, 20, z), V(4.4f, 0.5f, 0.5f), 0, 0.5f); for (int i = -2; i <= 2; i++) { k.Box(DarkSteel, V(x + i, 19.7f, z + f * 0.35f), V(0.7f, 0.6f, 0.3f), Quaternion.Euler(f * 35, 0, 0), Vector2.one); lit.Box(white, V(x + i, 19.6f, z + f * 0.55f), V(0.6f, 0.45f, 0.06f), Quaternion.Euler(f * 35, 0, 0), Vector2.one); }
                Solids.Add(new Rect(x - 0.4f, z - 0.4f, 0.8f, 0.8f));
                Pool(flood, V(x, 0.12f, z + f * 9), 27);
            }
            // The concourses glow from inside.
            var warm = Shapes.Glow(Shapes.Hex("#F6D9A4")); var amber = Shapes.Glow(Shapes.Hex("#E9C48A"));
            foreach (var (z, x0, x1, _) in Concourses) foreach (int s in new[] { -1, 1 }) for (float x = x0 + 2.5f; x < x1; x += 5) lit.Box((int)(x / 5) % 3 == 0 ? amber : warm, V(x, 7.4f, z + s * (ConHalf + 0.04f)), V(4.5f, 4.6f, 0.05f), 0, 0.5f);
            foreach (var r in soft.Build(AirRoot, "Airfield light pools", false).GetComponentsInChildren<Renderer>()) { r.enabled = false; LampGlows.Add(r); }
            foreach (var r in lit.Build(AirRoot, "Airfield lights", false).GetComponentsInChildren<Renderer>()) { r.enabled = false; LampGlows.Add(r); }
        }
    }
}
