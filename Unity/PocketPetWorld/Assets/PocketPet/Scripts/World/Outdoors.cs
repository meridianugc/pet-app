using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The neighborhood around the house: the front yard, a street, a little town with
    /// a cafe, a toy shop and an office, and a park with a pond, a playground and a
    /// hiking trail up to a lookout. The pet can walk to all of it.
    public class Outdoors : MonoBehaviour
    {
        public class Place
        {
            public string Name;
            public Vector3 Point;
            public Interactable Spot;   // null for plain destinations like "Home"
        }

        public readonly List<Place> Places = new List<Place>();
        public readonly List<Store> Stores = new List<Store>();
        public Interactable Adoption;
        /// Ground the grass should leave bare: the trail, the pond's edge, flower beds.
        public readonly HashSet<Vector2Int> NoGrass = new HashSet<Vector2Int>();
        House house;
        System.Random rng = new System.Random(7);

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);

        public static Outdoors Build(Transform parent, House house)
        {
            var go = new GameObject("Outdoors");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<Outdoors>();
            o.house = house;
            o.Construct();
            return o;
        }

        void Block(int x0, int z0, int x1, int z1)
        {
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    house.Grid.Block(new Vector2Int(x, z));
        }

        void Construct()
        {
            Places.Add(new Place { Name = "Home", Point = new Vector3(4.5f, 0, 3.5f) });

            var lawn = Shapes.RoundedBox(transform, new Vector3(19, -0.16f, -1), new Vector3(64, 0.2f, 44), Palette.Grass, "Lawn", true, 0.05f);
            lawn.layer = Layers.Floor;

            Yard();
            Street();
            Town();
            Park();
            if (RealTrees) Greenery();
        }

        /// Bushes, flowers, ferns, mushrooms and rocks from the nature pack, scattered
        /// where nothing else stands so the world feels lived in.
        void Greenery()
        {
            var spots = new List<(string[] names, Vector3 size, bool block)>
            {
                (new[] { "Bush_Common_Flowers", "Bush_Common" }, new Vector3(1.4f, 1.1f, 1.4f), true),
                (new[] { "Bush_Common" }, new Vector3(1.3f, 1.0f, 1.3f), true),
                (new[] { "Flower_3_Group" }, new Vector3(0.8f, 0.5f, 0.8f), false),
                (new[] { "Flower_4_Group" }, new Vector3(0.8f, 0.5f, 0.8f), false),
                (new[] { "Fern_1" }, new Vector3(0.9f, 0.7f, 0.9f), false),
                (new[] { "Plant_1", "Fern_1" }, new Vector3(0.7f, 0.6f, 0.7f), false),
                (new[] { "Rock_Medium_1" }, new Vector3(0.9f, 0.6f, 0.9f), true),
                (new[] { "Rock_Medium_2" }, new Vector3(0.7f, 0.5f, 0.7f), true),
                (new[] { "Mushroom_Common" }, new Vector3(0.3f, 0.3f, 0.3f), false),
                (new[] { "Clover_1" }, new Vector3(0.6f, 0.2f, 0.6f), false),
            };
            int placed = 0;
            for (int tries = 0; tries < 900 && placed < 170; tries++)
            {
                var c = new Vector2Int(rng.Next(-11, 49), rng.Next(-4, 20));
                if (c.y >= -11 && c.y <= -5) continue;                    // the street
                if (!house.Grid.InBounds(c) || house.Grid.IsBlocked(c) || house.RoomOf(c) != 0) continue;
                if (NoGrass.Contains(c)) continue;                         // trail, pond edge
                if (c.x >= -1 && c.x <= 13 && c.y >= -4 && c.y <= 15) continue; // the lot: yard, garden, house
                if (c.x >= 19 && c.x <= 33 && c.y >= -4 && c.y <= 1) continue;  // playground and event lawn
                var kind = spots[rng.Next(spots.Count)];
                var at = new Vector3(c.x + 0.5f + (float)(rng.NextDouble() - 0.5) * 0.5f, 0, c.y + 0.5f + (float)(rng.NextDouble() - 0.5) * 0.5f);
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                Model(kind.names, at, kind.size * s);
                if (kind.block) house.Grid.Block(c);
                NoGrass.Add(c);
                placed++;
            }
            // Flower clumps along the front of the house.
            foreach (var x in new[] { 0.6f, 2.4f, 4.6f, 6.6f, 9.0f, 11.2f })
                Model(new[] { x % 2 < 1 ? "Flower_3_Group" : "Flower_4_Group" }, new Vector3(x, 0, -0.55f), new Vector3(0.8f, 0.45f, 0.5f));
        }

        // ---------- Front yard ----------

        void Yard()
        {
            for (int i = 0; i < 6; i++)
                Shapes.RoundedBox(transform, new Vector3(3.5f + Mathf.Sin(i * 1.3f) * 0.12f, -0.04f, -1.0f - i * 0.9f), new Vector3(0.8f, 0.06f, 0.6f), Palette.Stone, "Stepping stone", false, 0.08f);
            var leaf = Palette.Leaf;
            // Hedges along the side of the lot.
            for (int i = 0; i < 7; i++)
                Shapes.RoundedBox(transform, new Vector3(-1.6f, 0.4f, -5 + i * 2f), new Vector3(0.7f, 0.8f, 1.7f), leaf, "Hedge", false, 0.3f);
            Block(-2, -5, -2, 8);
            // Flower beds under the front windows.
            var petals = new[] { "#FF8FB1", "#FFD36E", "#B9A4FF", "#FF9F5A", "#7FD1FF" };
            float[] beds = { 1, 2, 5, 6, 8.5f, 10 };
            for (int i = 0; i < beds.Length; i++)
            {
                Shapes.RoundedBox(transform, new Vector3(beds[i], 0.05f, -0.55f), new Vector3(0.9f, 0.14f, 0.5f), M("#7A5538", 0.1f), "Bed", false, 0.05f);
                Shapes.Ball(transform, new Vector3(beds[i] - 0.18f, 0.25f, -0.55f), 0.28f, M(petals[i % petals.Length], 0.4f), "Flower");
                Shapes.Ball(transform, new Vector3(beds[i] + 0.18f, 0.22f, -0.5f), 0.26f, leaf, "Bush");
            }
            Tree(new Vector2(-4.5f, -3f), 1.1f);
            Tree(new Vector2(-5f, 6f), 1.2f);
            Tree(new Vector2(14.5f, -3.5f), 0.9f);
            Tree(new Vector2(-4f, 12f), 1f);
            Tree(new Vector2(15.5f, 13f), 1.15f);
            Tree(new Vector2(-2.5f, 16f), 0.95f);
            // Mailbox by the sidewalk.
            Shapes.Cylinder(transform, new Vector3(5.2f, 0.5f, -5.6f), new Vector3(0.08f, 0.5f, 0.08f), M("#8A6142"), "Post");
            Shapes.RoundedBox(transform, new Vector3(5.2f, 1.05f, -5.6f), new Vector3(0.3f, 0.28f, 0.5f), M("#7FA8FF", 0.5f), "Mailbox", false, 0.1f);
            Shapes.RoundedBox(transform, new Vector3(5.38f, 1.2f, -5.5f), new Vector3(0.03f, 0.22f, 0.12f), M("#FF6B6B"), "Flag", false, 0.01f);
            house.Grid.Block(new Vector2Int(5, -6));
        }

        // ---------- Street ----------

        void Street()
        {
            Shapes.RoundedBox(transform, new Vector3(19, -0.03f, -6.5f), new Vector3(64, 0.08f, 1.1f), M("#E3DDD3", 0.2f), "Sidewalk", false, 0.02f);
            Shapes.RoundedBox(transform, new Vector3(19, -0.05f, -8.5f), new Vector3(64, 0.06f, 3f), M("#5B5866", 0.35f), "Road", false, 0.01f);
            for (float x = -12; x < 50; x += 2.4f)
                Shapes.RoundedBox(transform, new Vector3(x, -0.015f, -8.5f), new Vector3(1.2f, 0.01f, 0.14f), M("#FFE9A8", 0.2f), "Lane", false, 0.005f);
            Shapes.RoundedBox(transform, new Vector3(19, -0.03f, -10.5f), new Vector3(64, 0.08f, 1.1f), M("#E3DDD3", 0.2f), "Sidewalk", false, 0.02f);
            // A crosswalk from the house to town.
            for (int i = 0; i < 6; i++)
                Shapes.RoundedBox(transform, new Vector3(2.0f + i * 0.5f, -0.012f, -8.5f), new Vector3(0.28f, 0.01f, 2.6f), M("#FFFFFF", 0.2f), "Crosswalk", false, 0.005f);
            // Street lamps.
            for (float x = -8; x < 50; x += 8)
            {
                Shapes.Cylinder(transform, new Vector3(x, 1.4f, -6.1f), new Vector3(0.09f, 1.4f, 0.09f), M("#4A4658", 0.5f), "Lamp post");
                Shapes.Ball(transform, new Vector3(x, 2.9f, -6.1f), 0.32f, Shapes.Glow(Shapes.Hex("#FFE7A8")), "Lamp");
                house.Grid.Block(new Vector2Int(Mathf.FloorToInt(x), -7));
            }
        }

        // ---------- Town ----------

        void Town()
        {
            // The cafe, toy shop and grocery store are walk-in stores (see Store.cs).
            Stores.Add(Store.BuildCafe(transform, house, this));
            Stores.Add(Store.BuildToyShop(transform, house, this));
            Stores.Add(Store.BuildMarket(transform, house, this));

            var office = Shop("Office", new RectInt(8, -19, 7, 6), "#E9E4F2", "#4A4658", "#CFE6FF", 2);
            office.Add("Visit the office", NeedKind.Social, 0.15f, 6, PetPose.Stand, "Grown-ups work here!").With(xp: 4, max: LifeStage.Kid);

            // Workplaces for the music and science careers.
            var lab = Shop("Lab", new RectInt(31, -19, 5, 5), "#E6F6F5", "#3FA8A0", "#FFFFFF");
            lab.Add("Peek at the lab", NeedKind.Fun, 0.25f, 6, PetPose.Stand, "Bubbles and beakers!").With(xp: 4);

            var hall = Shop("Music hall", new RectInt(37, -19, 6, 5), "#2C2350", "#FF7FA6", "#FFD45C");
            hall.Add("Listen to music", NeedKind.Fun, 0.5f, 9, PetPose.Dance, "La la la!").With(xp: 6);

            // Little Paws: where a grown-up Mochi can adopt a little one.
            Adoption = Shop("Little Paws", new RectInt(44, -19, 5, 5), "#FFF1F5", "#FF9DB5", "#FFFFFF");
            Adoption.Add("Visit the little ones", NeedKind.Social, 0.3f, 6, PetPose.Sit, "So tiny and cute!").With(xp: 4);

            for (float x = -10; x < 48; x += 6.5f) if (x + 2.5f < 15f || x + 2.5f > 30.5f) Tree(new Vector2(x + 2.5f, -21f), 0.85f);
        }

        /// A little shop with a colored body, a roof, an awning and glowing windows.
        Interactable Shop(string name, RectInt area, string wall, string roof, string trim, int floors = 1)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            float h = 2.8f * floors;
            var c = new Vector3(area.center.x, 0, area.center.y);
            Shapes.RoundedBox(root, c + Vector3.up * h / 2, new Vector3(area.width - 0.2f, h, area.height - 0.2f), M(wall, 0.15f), "Body", false, 0.08f);
            Shapes.RoundedBox(root, c + Vector3.up * (h + 0.18f), new Vector3(area.width + 0.2f, 0.36f, area.height + 0.2f), M(roof, 0.3f), "Roof", false, 0.1f);
            Shapes.RoundedBox(root, c + Vector3.up * (h + 0.55f), new Vector3(area.width - 1.2f, 0.5f, area.height - 1.2f), M(roof, 0.3f), "Roof top", false, 0.12f);
            float front = area.yMax - 0.1f;
            // Door and windows on the street side.
            Shapes.RoundedBox(root, new Vector3(c.x, 1.0f, front), new Vector3(1.0f, 2.0f, 0.08f), M("#8A6142", 0.3f), "Door", false, 0.04f);
            Shapes.RoundedBox(root, new Vector3(c.x, 2.2f, front + 0.35f), new Vector3(area.width - 0.6f, 0.12f, 0.8f), M(roof, 0.3f), "Awning", false, 0.05f);
            for (int f = 0; f < floors; f++)
            {
                float y = f == 0 ? 1.35f : 1.4f + f * 2.8f;
                Shapes.RoundedBox(root, new Vector3(c.x - area.width * 0.3f, y, front + 0.02f), new Vector3(1.1f, 0.9f, 0.05f), Shapes.Glow(Shapes.Hex("#FFE9B8")), "Window", false, 0.03f);
                Shapes.RoundedBox(root, new Vector3(c.x + area.width * 0.3f, y, front + 0.02f), new Vector3(1.1f, 0.9f, 0.05f), Shapes.Glow(Shapes.Hex("#FFE9B8")), "Window", false, 0.03f);
                if (f > 0) Shapes.RoundedBox(root, new Vector3(c.x, y, front + 0.02f), new Vector3(1.1f, 0.9f, 0.05f), Shapes.Glow(Shapes.Hex("#FFE9B8")), "Window", false, 0.03f);
            }
            // Sign over the door.
            Shapes.RoundedBox(root, new Vector3(c.x, h - 0.35f, front + 0.06f), new Vector3(Mathf.Min(area.width - 0.8f, 3f), 0.45f, 0.08f), M(trim, 0.4f), "Sign", false, 0.05f);
            Shapes.RoundedBox(transform, new Vector3(c.x - area.width * 0.5f - 0.1f, 0.35f, front + 0.6f), new Vector3(0.6f, 0.7f, 0.6f), Palette.Leaf, "Shrub", false, 0.25f);

            Block(area.xMin, area.yMin, area.xMax - 1, area.yMax - 1);
            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = c + Vector3.up * h / 2;
            collider.size = new Vector3(area.width, h + 0.6f, area.height);
            var spot = root.gameObject.AddComponent<Interactable>();
            spot.Title = name;
            spot.UsePoint = new Vector3(c.x, 0, area.yMax + 0.6f);
            spot.FacePoint = c;
            spot.Autonomous = false;
            spot.OnMap = true;
            house.Objects.Add(spot);
            Places.Add(new Place { Name = name, Point = spot.UsePoint, Spot = spot });
            return spot;
        }

        // ---------- Park and hiking trail ----------

        void Park()
        {
            // A softer grass patch for the park.
            Shapes.RoundedBox(transform, new Vector3(27, -0.055f, 6), new Vector3(20, 0.03f, 23), M("#7DC066", 0.15f), "Park grass", false, 0.5f);
            // Park gate.
            Shapes.RoundedBox(transform, new Vector3(17.5f, 1.2f, -4.2f), new Vector3(0.25f, 2.4f, 0.25f), M("#8A6142"), "Gate post", false, 0.04f);
            Shapes.RoundedBox(transform, new Vector3(20.5f, 1.2f, -4.2f), new Vector3(0.25f, 2.4f, 0.25f), M("#8A6142"), "Gate post", false, 0.04f);
            Shapes.RoundedBox(transform, new Vector3(19f, 2.35f, -4.2f), new Vector3(3.4f, 0.4f, 0.2f), M("#5FAE5A", 0.3f), "Gate sign", false, 0.05f);
            house.Grid.Block(new Vector2Int(17, -5));
            house.Grid.Block(new Vector2Int(20, -5));

            // The trail: a winding gravel path from the gate up to the lookout.
            var trail = new List<Vector3>();
            for (float t = 0; t <= 1.0001f; t += 0.025f)
            {
                float x = Mathf.Lerp(19f, 32f, t) + Mathf.Sin(t * 9f) * 2.2f;
                float z = Mathf.Lerp(-4.5f, 14f, t);
                trail.Add(new Vector3(x, 0, z));
            }
            var gravel = M("#D9C7A6", 0.15f);
            foreach (var p in trail)
                Shapes.Cylinder(transform, p + Vector3.up * -0.035f, new Vector3(1.4f, 0.02f, 1.4f), gravel, "Trail");
            var trailCells = new HashSet<Vector2Int>();
            foreach (var p in trail)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                        trailCells.Add(HouseGrid.ToCell(p) + new Vector2Int(dx, dz));
            NoGrass.UnionWith(trailCells);
            for (int x = 21; x <= 28; x++) for (int z = 2; z <= 7; z++) NoGrass.Add(new Vector2Int(x, z));
            for (int x = 0; x <= 12; x++) NoGrass.Add(new Vector2Int(x, -1));

            // Pond.
            var pondCenter = new Vector3(24.5f, 0, 5f);
            Shapes.Cylinder(transform, pondCenter + Vector3.up * -0.02f, new Vector3(6.4f, 0.03f, 4.6f), M("#CDBFA4", 0.2f), "Pond edge");
            Shapes.Cylinder(transform, pondCenter + Vector3.up * 0.0f, new Vector3(5.8f, 0.03f, 4.0f), M("#6EC6E6", 0.95f), "Pond");
            for (int i = 0; i < 4; i++)
                Shapes.Cylinder(transform, pondCenter + new Vector3(-1.5f + i * 1.1f, 0.03f, Mathf.Sin(i) * 1.1f), new Vector3(0.5f, 0.01f, 0.5f), M("#5FAE5A", 0.3f), "Lily pad");
            for (int x = 22; x <= 26; x++)
                for (int z = 4; z <= 6; z++)
                    house.Grid.Block(new Vector2Int(x, z));
            var pond = Spot("Pond", pondCenter + new Vector3(-3.4f, 0, -1.2f), pondCenter, 1.5f);
            pond.Add("Splash around", NeedKind.Fun, 0.6f, 8, PetPose.Play, "Splish splash!").With(xp: 7);
            pond.Add("Feed the ducks", NeedKind.Social, 0.4f, 7, PetPose.Stand, "Quack quack!").With(xp: 6, min: LifeStage.Kid);
            Duck(pondCenter + new Vector3(1.2f, 0.08f, 0.6f));
            Duck(pondCenter + new Vector3(-0.6f, 0.08f, -0.9f));

            // Bench.
            var bench = new GameObject("Bench").transform;
            bench.SetParent(transform, false);
            bench.position = new Vector3(21.5f, 0, -1.5f);
            var wood = M("#B57E52", 0.3f);
            Shapes.RoundedBox(bench, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.08f, 0.5f), wood, "Seat", false, 0.03f);
            Shapes.RoundedBox(bench, new Vector3(0, 0.75f, -0.22f), new Vector3(1.8f, 0.4f, 0.06f), wood, "Back", false, 0.03f);
            Shapes.RoundedBox(bench, new Vector3(-0.8f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.45f), M("#4A4658", 0.5f), "Leg", false, 0.02f);
            Shapes.RoundedBox(bench, new Vector3(0.8f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.45f), M("#4A4658", 0.5f), "Leg", false, 0.02f);
            house.Grid.Block(new Vector2Int(21, -2));
            house.Grid.Block(new Vector2Int(22, -2));
            var benchSpot = Spot("Park bench", new Vector3(21.5f, 0, -0.7f), bench.position, 1f, bench.gameObject);
            benchSpot.OnPoint = new Vector3(21.5f, 0.45f, -1.5f);
            benchSpot.Add("Rest a while", NeedKind.Comfort, 0.6f, 9, PetPose.Sit, "Nice breeze.").With(xp: 4);
            benchSpot.Autonomous = true;

            // Playground slide.
            var slide = new GameObject("Slide").transform;
            slide.SetParent(transform, false);
            slide.position = new Vector3(28.5f, 0, -2f);
            Shapes.RoundedBox(slide, new Vector3(-0.8f, 0.75f, 0), new Vector3(0.8f, 1.5f, 0.8f), M("#7FA8FF", 0.4f), "Tower", false, 0.08f);
            Shapes.RoundedBox(slide, new Vector3(-0.8f, 1.6f, 0), new Vector3(0.95f, 0.15f, 0.95f), M("#FFD36E", 0.4f), "Top", false, 0.05f);
            var ramp = Shapes.RoundedBox(slide, new Vector3(0.45f, 0.75f, 0), new Vector3(2.0f, 0.08f, 0.6f), M("#FF8FB1", 0.6f), "Slide", false, 0.04f);
            ramp.transform.localRotation = Quaternion.Euler(0, 0, -36);
            for (int x = 27; x <= 29; x++) house.Grid.Block(new Vector2Int(x, -2));
            var slideSpot = Spot("Slide", new Vector3(30f, 0, -1f), slide.position, 1.5f, slide.gameObject);
            slideSpot.Add("Go down the slide", NeedKind.Fun, 0.7f, 7, PetPose.Play, "Wheee!").With(xp: 8, min: LifeStage.Kid);
            slideSpot.Add("Play in the sand", NeedKind.Fun, 0.5f, 7, PetPose.Play, "Sand!").With(xp: 6, max: LifeStage.Baby);
            Shapes.Cylinder(transform, new Vector3(31.5f, -0.03f, -1.5f), new Vector3(2.2f, 0.04f, 2.2f), M("#F3E2B8", 0.1f), "Sandbox");

            // The hill and the lookout at the end of the trail.
            var top = trail[trail.Count - 1];
            var hill = Shapes.Ball(transform, top + new Vector3(1.8f, -1.6f, 2.2f), 1f, M("#76B95F", 0.15f), "Hill");
            hill.transform.localScale = new Vector3(9f, 4f, 7f);
            Shapes.Cylinder(transform, top + new Vector3(1.6f, 1.2f, 2.0f), new Vector3(0.06f, 1.0f, 0.06f), M("#8A6142"), "Flag pole");
            Shapes.RoundedBox(transform, top + new Vector3(1.95f, 2.0f, 2.0f), new Vector3(0.6f, 0.35f, 0.03f), M("#FF7FA6", 0.3f), "Flag", false, 0.02f);
            for (int x = 31; x <= 37; x++)
                for (int z = 15; z <= 19; z++)
                    house.Grid.Block(new Vector2Int(x, z));
            var lookout = Spot("Trail lookout", top, top + new Vector3(1.8f, 0, 2.2f), 1.5f);
            lookout.Add("Hike to the top", NeedKind.Fun, 0.7f, 10, PetPose.Stand, "What a view!").With(xp: 12, energy: 0.2f, min: LifeStage.Kid);
            lookout.Add("Look at the hill", NeedKind.Fun, 0.3f, 6, PetPose.Sit, "Big hill!").With(xp: 5, max: LifeStage.Baby);
            Places.Add(new Place { Name = "Hiking trail", Point = top, Spot = lookout });

            // Trees around the park, kept off the trail and the pond.
            for (int i = 0; i < 46; i++)
            {
                var p = new Vector2(17f + (float)rng.NextDouble() * 20f, -4f + (float)rng.NextDouble() * 22f);
                var cell = HouseGrid.ToCell(new Vector3(p.x, 0, p.y));
                if (trailCells.Contains(cell) || house.Grid.IsBlocked(cell)) continue;
                if (Vector2.Distance(p, new Vector2(pondCenter.x, pondCenter.z)) < 4.5f) continue;
                if (p.y < 1 && p.x > 19 && p.x < 33) continue; // keep the playground area open
                Tree(p, 0.75f + (float)rng.NextDouble() * 0.5f, rng.NextDouble() > 0.6);
            }
        }

        Interactable Spot(string name, Vector3 use, Vector3 face, float size, GameObject on = null)
        {
            if (on == null)
            {
                on = new GameObject(name);
                on.transform.SetParent(transform, false);
                on.transform.position = face;
            }
            var collider = on.AddComponent<BoxCollider>();
            collider.center = on.transform.InverseTransformPoint(face) + Vector3.up * 0.5f;
            collider.size = new Vector3(size * 2, 1.5f, size * 2);
            var spot = on.AddComponent<Interactable>();
            spot.Title = name;
            spot.UsePoint = use;
            spot.FacePoint = face;
            spot.OnMap = true;
            house.Objects.Add(spot);
            if (name != "Trail lookout") Places.Add(new Place { Name = name, Point = use, Spot = spot });
            return spot;
        }

        void Duck(Vector3 at)
        {
            var root = new GameObject("Duck").transform;
            root.SetParent(transform, false);
            root.position = at;
            Shapes.Ball(root, new Vector3(0, 0.1f, 0), 0.32f, M("#FFFFFF", 0.3f), "Body");
            Shapes.Ball(root, new Vector3(0.12f, 0.26f, 0), 0.18f, M("#FFFFFF", 0.3f), "Head");
            Shapes.Ball(root, new Vector3(0.22f, 0.25f, 0), 0.08f, M("#FF9F5A", 0.3f), "Beak");
            root.gameObject.AddComponent<Bob>();
        }

        /// Leaf materials from the real tree models, so seasons and themes can tint them.
        public static readonly List<Material> LeafMats = new List<Material>();
        public static bool RealTrees => Catalog.Find("CommonTree_1") != null;

        static readonly Dictionary<Material, Material> cutouts = new Dictionary<Material, Material>();

        /// Leaf and flower cards need alpha cutout; swap in a copy of the shipped Leaf material
        /// (so the cutout shader variant is always in the build) carrying the original texture.
        public static Material Cutout(Material m)
        {
            if (m == null) return m;
            string n = m.name.ToLowerInvariant();
            bool card = n.Contains("lea") || n.Contains("flower") || n.Contains("petal") || n.Contains("fern") || n.Contains("clover") || n.Contains("plant") || n.Contains("bush") || n.Contains("grass");
            if (!card) return m;
            if (cutouts.TryGetValue(m, out var done)) return done;
            var leaf = Resources.Load<Material>("PocketPet/Leaf");
            Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
            if (leaf == null || tex == null) { cutouts[m] = m; return m; }
            var copy = new Material(leaf) { name = m.name + " (cutout)" };
            copy.SetTexture("_BaseMap", tex);
            copy.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
            cutouts[m] = copy;
            return copy;
        }

        GameObject Model(string[] names, Vector3 at, Vector3 size, float yaw = -1)
        {
            if (yaw < 0) yaw = (float)rng.NextDouble() * 360;
            var go = Catalog.Spawn(transform, names, at, yaw, size, true, names[0]);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Cutout(mats[i]);
                r.sharedMaterials = mats;
                foreach (var m in mats)
                    if (m != null && m.name.ToLowerInvariant().Contains("lea") && !LeafMats.Contains(m)) LeafMats.Add(m);
            }
            return go;
        }

        void Tree(Vector2 at, float scale, bool pine = false)
        {
            if (RealTrees)
            {
                int pick = 1 + rng.Next(5);
                var names = pine ? new[] { "Pine_" + pick, "Pine_1" } : new[] { "CommonTree_" + pick, "CommonTree_1" };
                var tree = Model(names, new Vector3(at.x, 0, at.y), pine ? new Vector3(2.6f, 5.5f, 2.6f) * scale : new Vector3(3.4f, 5f, 3.4f) * scale);
                tree.AddComponent<Sway>();
                house.Grid.Block(HouseGrid.ToCell(new Vector3(at.x, 0, at.y)));
                return;
            }
            var root = new GameObject(pine ? "Pine" : "Tree").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(at.x, 0, at.y);
            root.localScale = Vector3.one * scale;
            root.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0);
            var trunk = M("#8A6142", 0.2f);
            if (pine)
            {
                Shapes.Cylinder(root, new Vector3(0, 0.5f, 0), new Vector3(0.25f, 0.5f, 0.25f), trunk, "Trunk");
                var needles = M("#3F8F55", 0.2f);
                for (int i = 0; i < 3; i++)
                {
                    var cone = Shapes.Ball(root, new Vector3(0, 1.3f + i * 0.75f, 0), 1f, needles, "Needles");
                    cone.transform.localScale = new Vector3(1.9f - i * 0.5f, 1.0f, 1.9f - i * 0.5f);
                }
            }
            else
            {
                Shapes.Cylinder(root, new Vector3(0, 0.8f, 0), new Vector3(0.22f, 0.8f, 0.22f), trunk, "Trunk");
                var branch = Shapes.Cylinder(root, new Vector3(0.25f, 1.55f, 0), new Vector3(0.08f, 0.4f, 0.08f), trunk, "Branch");
                branch.transform.localRotation = Quaternion.Euler(0, 0, -35);
                // A lumpy crown of overlapping leaf clusters, so it reads as a real tree.
                var crown = new GameObject("Crown").transform;
                crown.SetParent(root, false);
                crown.localPosition = new Vector3(0, 1.5f, 0);
                var clusters = new[]
                {
                    new Vector4(0, 0.85f, 0, 1.9f), new Vector4(0.7f, 0.5f, 0.3f, 1.3f), new Vector4(-0.65f, 0.55f, -0.25f, 1.25f),
                    new Vector4(0.2f, 0.45f, -0.75f, 1.2f), new Vector4(-0.25f, 0.4f, 0.75f, 1.15f), new Vector4(0.35f, 1.45f, 0.2f, 1.1f),
                    new Vector4(-0.4f, 1.3f, -0.2f, 1.0f),
                };
                foreach (var c in clusters)
                {
                    float jitter = 0.85f + (float)rng.NextDouble() * 0.3f;
                    var ball = Shapes.Ball(crown, new Vector3(c.x, c.y, c.z) * jitter, c.w * jitter, Palette.Leaf, "Leaves");
                    ball.transform.localScale = new Vector3(c.w, c.w * 0.85f, c.w) * jitter;
                }
                crown.gameObject.AddComponent<Sway>();
            }
            house.Grid.Block(HouseGrid.ToCell(root.position));
        }

        /// Treetops rock gently in the breeze.
        class Sway : MonoBehaviour
        {
            float phase;
            Quaternion rest;
            void Start() { phase = Random.value * 10; rest = transform.localRotation; }
            void Update()
            {
                phase += Time.deltaTime;
                transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(phase * 1.1f) * 1.2f, 0, Mathf.Sin(phase * 0.8f + 1f) * 1.8f);
            }
        }

        class Bob : MonoBehaviour
        {
            Vector3 home;
            float phase;
            void Start() { home = transform.position; phase = Random.value * 10; }
            void Update()
            {
                phase += Time.deltaTime;
                transform.position = home + new Vector3(Mathf.Sin(phase * 0.4f) * 0.8f, Mathf.Sin(phase * 2f) * 0.02f, Mathf.Cos(phase * 0.3f) * 0.5f);
                transform.rotation = Quaternion.Euler(0, Mathf.Sin(phase * 0.4f) * 60, 0);
            }
        }
    }
}
