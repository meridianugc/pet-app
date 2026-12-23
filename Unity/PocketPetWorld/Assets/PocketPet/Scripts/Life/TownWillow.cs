using UnityEngine;

namespace PocketPet
{
    /// Willow Heights: the leafy neighborhood south of downtown. Oak Street and Auto Row run
    /// down to it through a stone gateway; Hillcrest Road and Willow Circle are lined with big
    /// family houses, Willow Green has a fountain, and the modern villa on Willow Circle is for sale.
    /// Pine woods fill the open land on both sides.
    public partial class Town
    {
        /// The villa on the south side of Willow Circle (ground floor footprint).
        public static readonly Rect VillaFoot = new Rect(68, -223, 14, 10);
        public static readonly Vector3 VillaDoor = new Vector3(77, 0, -212.95f);
        public static readonly Vector3 VillaPool = new Vector3(75, 0, -228);
        public Transform VillaRoot { get; private set; }
        public readonly System.Collections.Generic.List<Renderer> VillaWindows = new System.Collections.Generic.List<Renderer>();

        void Willow()
        {
            Gateway();
            WillowHouses();     // TownHoods.cs
            WillowGreen();
            foreach (var x in new[] { 45.2f, 58.9f, 91.1f, 104.8f }) Tree(V(x, 0, -212.6f), 2.6f, 5.6f);
            Villa();

            // Pine woods on the open land west of Oak Street and east of Auto Row.
            int n = 0;
            for (float x = -108; x <= 26; x += 10.5f)
                for (float z = -146; z >= -242; z -= 10.5f)
                {
                    float jx = Mathf.Sin(x * 12.9898f + z * 78.233f) * 3.4f, jz = Mathf.Cos(x * 39.3468f + z * 11.135f) * 3.4f;
                    if ((n++ * 7) % 5 == 0) continue;
                    Pine(V(x + jx, 0, z + jz));
                }
            for (float x = 124; x <= 148; x += 10.5f)
                for (float z = -104; z >= -242; z -= 10.5f)
                {
                    float jx = Mathf.Sin(x * 3.1f + z * 7.7f) * 3f, jz = Mathf.Cos(x * 5.3f + z * 2.9f) * 3f;
                    if ((n++ * 3) % 4 == 0) continue;
                    Pine(V(x + jx, 0, z + jz));
                }
            Map.Add((new Rect(-114, -246, 142, 104), Shapes.Hex("#4F8F5C"), 1));
            Map.Add((new Rect(118, -246, 34, 144), Shapes.Hex("#4F8F5C"), 1));
            Pins.Add((new Vector2(76, -183), Shapes.Hex("#6A5ACD"), "Willow Heights"));
        }

        void Pine(Vector3 at)
        {
            // No trees on the roads that run out to the highway.
            foreach (var r in Roads) { var a = r.Area; a.xMin -= 4; a.yMin -= 4; a.xMax += 4; a.yMax += 4; if (a.Contains(new Vector2(at.x, at.z))) return; }
            string[] names = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
            float h = 6.5f + Mathf.Abs(Mathf.Sin(at.x * 1.7f + at.z)) * 4f;
            Catalog.Spawn(root, new[] { names[Mathf.Abs((int)(at.x * 3 + at.z * 7)) % 5], "tree-large" }, at, at.x * 53 + at.z * 17, V(h * 0.55f, h, h * 0.55f), true, "Pine");
            Solids.Add(new Rect(at.x - 0.4f, at.z - 0.4f, 0.8f, 0.8f));
        }

        void Hedge(Vector3 at, float yaw, float length)
        {
            // Clipped, but never quite flat: a block of leaves with tufts along it.
            var kit = new Kit(); var leaf = Surf.Get("grass", "#3E6B35", 2); var turn = Quaternion.Euler(0, yaw, 0);
            kit.Box(leaf, at + Vector3.up * 0.5f, V(0.8f, 1.0f, length), turn, Vector2.one * 0.9f);
            for (float s = -length / 2 + 0.2f; s < length / 2; s += 0.34f)
                foreach (var (x, y) in new[] { (-0.2f, 0.86f), (0.2f, 0.88f), (-0.34f, 0.5f), (0.34f, 0.46f) })
                {
                    float r = 0.24f + Mathf.Abs(Mathf.Sin(s * 7.3f + x * 11 + at.x)) * 0.09f;
                    kit.Dome(leaf, at + turn * V(x, y, s + x * 0.4f), r, r * 0.8f, 7, 2);
                }
            kit.Build(root, "Hedge", true, true);
        }

        /// Stone pillars and a beam over Oak Street where it leaves downtown.
        void Gateway()
        {
            var kit = new Kit { Chart = true }; var stone = Surf.Get("ashlar", "#B8A98E"); var cap = Surf.Get("concrete", "#CFC6B4"); var iron = Pt("#23262A", 0.5f);
            void Block(Material m, float x, float y, float sx, float sy, float sz) => kit.Box(m, V(x, y, -121f), V(sx, sy, sz), Quaternion.identity, Vector2.one * 0.5f, true, true);
            foreach (var x in new[] { 33f, 47f })
            {
                Block(stone, x, 0.45f, 1.7f, 0.9f, 1.7f); Block(cap, x, 0.95f, 1.8f, 0.1f, 1.8f); Block(stone, x, 3.4f, 1.3f, 4.9f, 1.3f);
                Block(cap, x, 5.9f, 1.6f, 0.14f, 1.6f); Block(cap, x, 6.05f, 1.85f, 0.16f, 1.85f);
                Block(iron, x, 6.2f, 0.4f, 0.12f, 0.4f); foreach (var dx in new[] { -0.17f, 0.17f }) foreach (var dz in new[] { -0.17f, 0.17f }) kit.Box(iron, V(x + dx, 6.55f, -121 + dz), V(0.03f, 0.6f, 0.03f), Quaternion.identity, Vector2.one, true, true);
                kit.Cyl(iron, V(x, 6.85f, -121), 0.34f, 0.24f, 4, true, 0.5f, 0.05f);
                var lamp = Shapes.Ball(root, V(x, 6.52f, -121f), 0.3f, Shapes.Glow(Shapes.Hex("#FFE3A8")), "Gate lamp");
                LampGlows.Add(lamp.GetComponent<Renderer>());
                Solids.Add(new Rect(x - 0.85f, -121.85f, 1.7f, 1.7f));
                // The wall that runs off to the side, with a coping and ivy at its foot.
                float wx = x < 40 ? x - 2.95f : x + 2.95f; Block(stone, wx, 0.5f, 4.2f, 1.0f, 0.5f); Block(cap, wx, 1.05f, 4.3f, 0.1f, 0.66f);
                for (int i = 0; i < 4; i++) Catalog.Spawn(root, new[] { i % 2 == 0 ? "Bush_Common_Flowers" : "Fern_1", "Bush_Common" }, V(wx - 1.6f + i * 1.05f, 0, -120.35f), i * 70, V(1.0f, 0.75f, 0.9f), true, "Flowers");
            }
            // Iron arch between the pillars with scrolls under it.
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f, u = (i + 1) / 24f; Vector3 At(float s, float rise) => V(Mathf.Lerp(33.6f, 46.4f, s), 5.45f + rise * Mathf.Sin(s * Mathf.PI), -121f);
                kit.Tube(iron, At(t, 1.1f), At(u, 1.1f), 0.06f, 7, true); kit.Tube(iron, At(t, 0.55f), At(u, 0.55f), 0.04f, 6, true); if (i > 0) kit.Tube(iron, At(t, 0.55f), At(i % 2 == 0 ? u : t - 1 / 24f, 1.1f), 0.022f, 5, true);
            }
            Block(iron, 40, 5.45f, 13.4f, 0.09f, 0.09f); foreach (var x in new[] { 37.2f, 42.8f }) kit.Box(iron, V(x, 5.4f, -121), V(0.04f, 0.3f, 0.04f), Quaternion.identity, Vector2.one);
            kit.Build(root, "Willow gate", true, true);
            Sign(V(40, 4.8f, -120.6f), 0, "Willow Heights", "#4F6B4A", 7.5f, 1.1f);
            Sign(V(40, 4.8f, -121.4f), 180, "Downtown", "#4F6B4A", 5.5f, 0.9f);
            Solids.Add(new Rect(28.4f, -121.3f, 4.2f, 0.6f));
            Solids.Add(new Rect(47.4f, -121.3f, 4.2f, 0.6f));
        }

        /// The little park on Willow Circle: lawn paths around a fountain, benches and flowers.
        void WillowGreen()
        {
            var green = new Rect(69, -199.5f, 18, 21.5f);
            Look.Ground(root, green, 0.008f, Look.Lawn(0.5f), "Willow Green");
            Map.Add((green, Shapes.Hex("#5FAE6A"), 1));
            var c = new Vector2(78, -189);
            Ring(c, new Vector2(6.2f, 6.2f), 1.8f, 0.014f, Look.Concrete(0.5f), "Path");
            Look.Ground(root, new Rect(77.1f, -199.5f, 1.8f, 4.5f), 0.014f, Look.Concrete(0.5f), "Path");
            var kit = new Kit { Chart = true }; var stone = Surf.Get("concrete", "#CFC6B6"); var block = Surf.Get("ashlar", "#BDB19C"); var water = Surf.Water("#3FA0BC", 0.85f); var at = V(c.x, 0, c.y);
            // Three tiers of stone, water standing in each and falling between them.
            kit.Ring(block, at, 2.6f, 0.55f, 32); kit.Ring(block, at, 2.3f, 0.6f, 32, 0, 360, true); kit.Cyl(stone, at + Vector3.up * 0.55f, 2.7f, 0.1f, 32); kit.Cyl(water, at + Vector3.up * 0.6f, 2.28f, 0.07f, 32);
            kit.Cyl(stone, at, 0.5f, 0.8f, 16, true, 0.5f, 0.3f); kit.Cyl(stone, at + Vector3.up * 0.8f, 0.24f, 0.75f, 16, true, 0.5f, 0.2f); kit.Cyl(stone, at + Vector3.up * 1.5f, 0.25f, 0.28f, 28, true, 0.5f, 1.15f); kit.Cyl(stone, at + Vector3.up * 1.78f, 1.2f, 0.07f, 28); kit.Cyl(water, at + Vector3.up * 1.8f, 1.06f, 0.06f, 28);
            kit.Cyl(stone, at + Vector3.up * 1.8f, 0.15f, 0.65f, 14); kit.Cyl(stone, at + Vector3.up * 2.4f, 0.15f, 0.18f, 22, true, 0.5f, 0.6f); kit.Cyl(stone, at + Vector3.up * 2.58f, 0.64f, 0.05f, 22); kit.Cyl(water, at + Vector3.up * 2.6f, 0.54f, 0.04f, 22); kit.Cyl(stone, at + Vector3.up * 2.6f, 0.08f, 0.3f, 10); kit.Dome(stone, at + Vector3.up * 2.9f, 0.13f, 0.2f, 10, 4);
            var spray = SeeThrough(new Color(0.86f, 0.95f, 0.98f, 0.45f));
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                foreach (var (r, top, drop, reach) in new[] { (1.2f, 1.82f, 1.15f, 0.35f), (0.64f, 2.62f, 0.8f, 0.22f) })
                    for (int j = 0; j < 4; j++) { float t = j / 4f, u = (j + 1) / 4f; kit.Tube(spray, at + o * (r + reach * t) + Vector3.up * (top - drop * t * t), at + o * (r + reach * u) + Vector3.up * (top - drop * u * u), 0.022f, 5, false); }
            }
            // A low clipped ring of box round it, open at the paths.
            for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; if (Mathf.Abs(Mathf.Sin(a)) > 0.93f || Mathf.Abs(Mathf.Cos(a)) > 0.93f) continue; kit.Dome(Surf.Get("grass", "#3E6B35", 2), at + V(Mathf.Cos(a) * 4.35f, 0, Mathf.Sin(a) * 4.35f), 0.42f, 0.55f, 8, 3); }
            kit.Build(root, "Willow fountain", true, true);
            Solids.Add(new Rect(c.x - 2.7f, c.y - 2.7f, 5.4f, 5.4f));
            var wood = Look.Wood("#8C6646", 1);
            var iron = Shapes.Mat(Shapes.Hex("#2F333B"), 0.5f);
            foreach (var (dx, dz, yaw) in new[] { (-6.2f, -2f, 90f), (6.2f, -2f, 270f), (-6.2f, 2.5f, 90f), (6.2f, 2.5f, 270f) })
            {
                var b = new GameObject("Bench").transform;
                b.SetParent(root, false);
                b.position = V(c.x + dx * 1.32f, 0, c.y + dz);
                b.rotation = Quaternion.Euler(0, yaw, 0);
                Shapes.RoundedBox(b, V(0, 0.45f, 0), V(1.7f, 0.08f, 0.5f), wood, "Seat", false, 0.02f);
                Shapes.RoundedBox(b, V(0, 0.8f, -0.24f), V(1.7f, 0.42f, 0.06f), wood, "Back", false, 0.02f);
                foreach (var sx in new[] { -0.7f, 0.7f }) Shapes.Box(b, V(sx, 0.22f, 0), V(0.06f, 0.44f, 0.46f), iron, "Leg");
            }
            foreach (var (dx, dz) in new[] { (-7f, 8f), (7f, 8f), (-7f, -8f), (7f, -8f) })
                Catalog.Spawn(root, new[] { "Bush_Common_Flowers", "Bush_Common" }, V(c.x + dx, 0, c.y + dz), dx * 30 + dz, V(1.8f, 1.2f, 1.8f), true, "Flowers");
            foreach (var (dx, dz) in new[] { (-6.5f, 9.6f), (6.5f, 9.6f) }) Tree(V(c.x + dx, 0, c.y + dz - 0.4f), 3f, 6.4f);
        }

        /// What stands round the villa; the house itself is VillaHouse in TownHoods.cs.
        void Villa()
        {
            var g = new GameObject("Willow villa").transform;
            g.SetParent(root, false);
            VillaRoot = g;
            var f = VillaFoot; float cx = f.center.x;
            var porch = new GameObject("Porch light").AddComponent<Light>();
            porch.transform.SetParent(g, false);
            porch.transform.position = V(VillaDoor.x, 2.9f, f.yMax + 0.8f);
            porch.type = LightType.Point; porch.range = 6; porch.intensity = 0.9f; porch.color = Shapes.Hex("#FFD39A"); porch.shadows = LightShadows.None;
            StreetLights.Add(porch);
            // Hedges around the back yard, leaving a walk down each side of the house.
            Hedge(V(f.xMin - 2.6f, 0, -229.5f), 0, 9f);
            Hedge(V(f.xMax + 2.6f, 0, -229.5f), 0, 9f);
            Hedge(V(cx, 0, -234.2f), 90, f.width + 6.2f);
            Solids.Add(new Rect(f.xMin - 3.1f, -234.6f, f.width + 6.2f, 1f));
            Solids.Add(new Rect(f.xMin - 3.05f, -234f, 0.9f, 9f));
            Solids.Add(new Rect(f.xMax + 2.15f, -234f, 0.9f, 9f));
        }

        /// Lights the villa windows at night.
        public void VillaLights(float dark, bool lived)
        {
            var c = Color.Lerp(Shapes.Hex("#BFDDEE"), lived ? Shapes.Hex("#FFC978") : Shapes.Hex("#26324F"), dark);
            foreach (var r in VillaWindows) Shapes.SetColor(r.sharedMaterial, c);
        }
    }
}
