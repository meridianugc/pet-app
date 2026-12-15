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
            string[] types = { "building-type-d", "building-type-h", "building-type-k", "building-type-o", "building-type-b", "building-type-f" };
            int k = 0;
            Gateway();

            // Hillcrest Road: five houses on each side.
            foreach (var x in new[] { 52f, 64f, 76f, 88f, 100f })
            {
                Building(new[] { types[k++ % types.Length], "building-type-a" }, V(x, 0, -149.5f), Vector3.back, V(8, 9, 8), "House");
                Look.Ground(root, new Rect(x - 0.6f, -154.9f, 1.2f, 1.2f), 0.016f, Look.Concrete(0.5f), "Walk");
                Hedge(V(x + 5.2f, 0, -150f), 0, 6f);
                if (k % 2 == 0) Tree(V(x - 4.7f, 0, -154.2f), 2.6f, 5.4f);
                Building(new[] { types[k++ % types.Length], "building-type-a" }, V(x, 0, -170.5f), Vector3.forward, V(8, 9, 8), "House");
                Look.Ground(root, new Rect(x - 0.6f, -166.5f, 1.2f, 1.4f), 0.016f, Look.Concrete(0.5f), "Walk");
                if (k % 3 != 0) Tree(V(x + 4.7f, 0, -165.9f), 2.4f, 5f);
            }
            // Willow Circle, north side, with Willow Green in the middle.
            foreach (var x in new[] { 52f, 62f, 96f })
            {
                Building(new[] { types[k++ % types.Length], "building-type-a" }, V(x, 0, -196f), Vector3.back, V(8, 9, 8), "House");
                Look.Ground(root, new Rect(x - 0.6f, -200.9f, 1.2f, 1.0f), 0.016f, Look.Concrete(0.5f), "Walk");
                Tree(V(x + 4.6f, 0, -200.2f), 2.4f, 5f);
            }
            WillowGreen();
            // Willow Circle, south side: two big houses and the villa between them.
            Building(new[] { "building-type-o", "building-type-k" }, V(52, 0, -219f), Vector3.forward, V(11, 11, 11), "Big house");
            Building(new[] { "building-type-k", "building-type-o" }, V(98, 0, -219f), Vector3.forward, V(11, 11, 11), "Big house");
            foreach (var x in new[] { 45.6f, 58.4f, 91.6f, 104.4f }) Tree(V(x, 0, -212.6f), 2.6f, 5.6f);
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
            var g = new GameObject("Hedge").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            Shapes.RoundedBox(g, V(0, 0.5f, 0), V(0.9f, 1.0f, length), Shapes.Mat(Shapes.Hex("#3F7A3E"), 0.15f), "Hedge", false, 0.3f);
        }

        /// Stone pillars and a beam over Oak Street where it leaves downtown.
        void Gateway()
        {
            var stone = Shapes.Mat(Shapes.Hex("#B8AE9C"), 0.2f);
            var cap = Shapes.Mat(Shapes.Hex("#6E665A"), 0.3f);
            foreach (var x in new[] { 33f, 47f })
            {
                Shapes.RoundedBox(root, V(x, 3.0f, -121f), V(1.3f, 6.0f, 1.3f), stone, "Gate pillar", false, 0.08f);
                Shapes.RoundedBox(root, V(x, 6.15f, -121f), V(1.6f, 0.3f, 1.6f), cap, "Pillar cap", false, 0.06f);
                var lamp = Shapes.Ball(root, V(x, 6.55f, -121f), 0.45f, Shapes.Glow(Shapes.Hex("#FFE3A8")), "Gate lamp");
                LampGlows.Add(lamp.GetComponent<Renderer>());
                Solids.Add(new Rect(x - 0.7f, -121.7f, 1.4f, 1.4f));
            }
            Shapes.RoundedBox(root, V(40, 5.6f, -121f), V(14.6f, 0.5f, 0.7f), cap, "Gate beam", false, 0.06f);
            Sign(V(40, 4.8f, -120.6f), 0, "Willow Heights", "#4F6B4A", 7.5f, 1.1f);
            Sign(V(40, 4.8f, -121.4f), 180, "Downtown", "#4F6B4A", 5.5f, 0.9f);
            // Low stone walls running off each side.
            Shapes.RoundedBox(root, V(30.5f, 0.45f, -121f), V(4.2f, 0.9f, 0.6f), stone, "Gate wall", false, 0.05f);
            Shapes.RoundedBox(root, V(49.5f, 0.45f, -121f), V(4.2f, 0.9f, 0.6f), stone, "Gate wall", false, 0.05f);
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
            var stone = Shapes.Mat(Shapes.Hex("#C8C0B2"), 0.3f);
            var water = Shapes.Mat(Shapes.Hex("#5BB0D8"), 0.85f);
            Shapes.Cylinder(root, V(c.x, 0.3f, c.y), V(5.4f, 0.3f, 5.4f), stone, "Fountain rim");
            Shapes.Cylinder(root, V(c.x, 0.56f, c.y), V(4.9f, 0.04f, 4.9f), water, "Fountain water");
            Shapes.Cylinder(root, V(c.x, 1.1f, c.y), V(0.5f, 1.1f, 0.5f), stone, "Column");
            Shapes.Cylinder(root, V(c.x, 2.2f, c.y), V(2.0f, 0.12f, 2.0f), stone, "Bowl");
            Shapes.Cylinder(root, V(c.x, 2.3f, c.y), V(1.8f, 0.03f, 1.8f), water, "Bowl water");
            Shapes.Ball(root, V(c.x, 2.75f, c.y), 0.55f, Shapes.Mat(Shapes.Hex("#BFE6F7"), 0.9f), "Spout");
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

        /// A modern two-story villa: white plaster, dark flat roofs, glass all along the front,
        /// cedar slats by the door, a garage, and an infinity pool on a deck out back.
        void Villa()
        {
            var g = new GameObject("Willow villa").transform;
            g.SetParent(root, false);
            VillaRoot = g;
            var plaster = Shapes.Mat(Shapes.Hex("#F3F1EC"), 0.2f);
            var roof = Shapes.Mat(Shapes.Hex("#2B2F36"), 0.4f);
            var cedar = Look.Wood("#B07A4E", 1);
            var frame = Shapes.Mat(Shapes.Hex("#24272D"), 0.6f);
            var f = VillaFoot;
            float cx = f.center.x, cz = f.center.y;
            // Plinth and ground floor.
            Shapes.RoundedBox(g, V(cx, 0.1f, cz), V(f.width + 0.6f, 0.2f, f.height + 0.6f), Shapes.Mat(Shapes.Hex("#9C968C"), 0.2f), "Plinth", false, 0.04f);
            Shapes.Box(g, V(cx, 1.8f, cz), V(f.width, 3.4f, f.height), plaster, "Ground floor");
            Shapes.RoundedBox(g, V(cx, 3.6f, cz), V(f.width + 1.0f, 0.24f, f.height + 1.0f), roof, "Ground roof", false, 0.05f);
            // Upper floor set back, with its own overhanging roof.
            Shapes.Box(g, V(cx + 1.2f, 5.2f, cz - 0.8f), V(10.5f, 3.0f, 7.4f), plaster, "Upper floor");
            Shapes.RoundedBox(g, V(cx + 1.2f, 6.8f, cz - 0.6f), V(11.6f, 0.26f, 8.6f), roof, "Upper roof", false, 0.05f);
            // Glass: a long band on the ground floor and a full-height wall upstairs.
            float front = f.yMax + 0.02f;
            var glass = new Material(Shapes.Glow(Shapes.Hex("#BFDDEE")));
            var lowGlass = Shapes.Box(g, V(cx + 2.4f, 1.75f, front), V(8.2f, 2.6f, 0.06f), glass, "Glass");
            var upGlass = Shapes.Box(g, V(cx + 1.6f, 5.2f, cz - 0.8f + 3.72f), V(8.4f, 2.4f, 0.06f), glass, "Upper glass");
            VillaWindows.Add(lowGlass.GetComponent<Renderer>());
            VillaWindows.Add(upGlass.GetComponent<Renderer>());
            for (float x = cx - 1.7f; x <= cx + 6.6f; x += 2.05f) Shapes.Box(g, V(x, 1.75f, front + 0.03f), V(0.1f, 2.6f, 0.08f), frame, "Mullion");
            for (float x = cx - 2.6f; x <= cx + 5.9f; x += 2.1f) Shapes.Box(g, V(x, 5.2f, cz - 0.8f + 3.75f), V(0.1f, 2.4f, 0.08f), frame, "Mullion");
            // Glass balcony rail on the ground floor roof.
            Shapes.Box(g, V(cx + 0.6f, 4.25f, f.yMax + 0.3f), V(f.width - 1.6f, 1.0f, 0.05f), Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f), "Balcony rail");
            // Garage on the left with a dark door, and the driveway out to Willow Circle.
            Shapes.Box(g, V(f.xMin + 2.0f, 1.3f, front), V(3.4f, 2.5f, 0.08f), Shapes.Mat(Shapes.Hex("#3A3F48"), 0.5f), "Garage door");
            for (float y = 0.4f; y < 2.5f; y += 0.42f) Shapes.Box(g, V(f.xMin + 2.0f, y, front + 0.05f), V(3.4f, 0.04f, 0.03f), frame, "Groove");
            Look.Ground(g, new Rect(f.xMin + 0.2f, f.yMax, 3.6f, -f.yMax - 209.5f), 0.02f, Look.Concrete(0.6f), "Driveway");
            // Front door with cedar slats beside it, and a path to the sidewalk.
            float dx = VillaDoor.x;
            Shapes.Box(g, V(dx, 1.25f, front + 0.01f), V(1.3f, 2.5f, 0.08f), Look.Wood("#4A3426", 1), "Front door");
            Shapes.Box(g, V(dx + 0.45f, 1.2f, front + 0.08f), V(0.05f, 0.9f, 0.05f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Handle");
            for (int i = 0; i < 9; i++) Shapes.Box(g, V(dx - 2.4f + i * 0.2f, 1.7f, front + 0.04f), V(0.11f, 3.3f, 0.08f), cedar, "Slat");
            Look.Ground(g, new Rect(dx - 0.8f, f.yMax, 1.6f, -f.yMax - 211.1f), 0.022f, Look.Concrete(0.5f), "Front path");
            Shapes.Box(g, V(dx, 3.0f, front + 0.4f), V(2.2f, 0.12f, 0.9f), roof, "Door canopy");
            var porch = new GameObject("Porch light").AddComponent<Light>();
            porch.transform.SetParent(g, false);
            porch.transform.position = V(dx, 2.8f, front + 0.6f);
            porch.type = LightType.Point; porch.range = 6; porch.intensity = 0.9f; porch.color = Shapes.Hex("#FFD39A"); porch.shadows = LightShadows.None;
            StreetLights.Add(porch);
            // Planters along the front.
            foreach (var x in new[] { f.xMin + 4.6f, f.xMax - 0.8f })
                Catalog.Spawn(g, new[] { "Bush_Common", "planter" }, V(x, 0, f.yMax + 0.9f), x * 13, V(1.4f, 1.0f, 1.4f), true, "Shrub");
            Solids.Add(f);
            Map.Add((f, MapBlock, 3));

            // Deck and infinity pool out back, with hedges around the yard.
            var deck = Look.Wood("#9B6B45", 2);
            Look.Ground(g, new Rect(f.xMin - 2f, -233.6f, f.width + 4f, 10.6f), 0.03f, deck, "Deck");
            Shapes.RoundedBox(g, V(VillaPool.x, 0.12f, VillaPool.z), V(10.4f, 0.25f, 4.4f), Shapes.Mat(Shapes.Hex("#E8E4DC"), 0.3f), "Pool edge", false, 0.05f);
            Shapes.Box(g, V(VillaPool.x, 0.2f, VillaPool.z), V(10f, 0.12f, 4f), Shapes.Mat(Shapes.Hex("#3FB0D9"), 0.9f), "Pool water");
            Solids.Add(new Rect(VillaPool.x - 5.2f, VillaPool.z - 2.2f, 10.4f, 4.4f));
            Map.Add((new Rect(VillaPool.x - 5f, VillaPool.z - 2f, 10f, 4f), MapWater, 3));
            foreach (var (x, z) in new[] { (71.2f, -224.6f), (73.4f, -224.6f) })
            {
                var l = new GameObject("Lounger").transform;
                l.SetParent(g, false);
                l.position = V(x, 0, z);
                Shapes.RoundedBox(l, V(0, 0.28f, 0), V(0.75f, 0.12f, 1.9f), Shapes.Mat(Shapes.Hex("#F2EEE6"), 0.2f), "Pad", false, 0.04f);
                var back = Shapes.RoundedBox(l, V(0, 0.5f, 0.75f), V(0.75f, 0.1f, 0.6f), Shapes.Mat(Shapes.Hex("#F2EEE6"), 0.2f), "Back", false, 0.04f);
                back.transform.localRotation = Quaternion.Euler(-35, 0, 0);
            }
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
