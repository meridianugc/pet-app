using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Bigger house, part 2: buy the lots on either side of you on Maple Lane.
    /// Estate 1 = the east lot: a pool deck with a pool, loungers, a hot tub and a fire pit.
    /// Estate 2 = the west lot too: a garage with a workshop, a pool house with a bar, and estate lights.
    public partial class Home
    {
        public int Estate { get; private set; }
        GameObject eastHouse, westHouse, eastTree, westTree;
        readonly List<GameObject> eastFence = new List<GameObject>(), westFence = new List<GameObject>();
        Transform estateRoot;

        public static readonly Vector3 PoolCenter = new Vector3(18.5f, 0, 13.5f);
        public static readonly Vector3 PoolHouseCenter = new Vector3(-7.6f, 0, 14.4f);
        public static readonly Vector3 GarageCenter = new Vector3(-7.5f, 0, 2.6f);

        /// Builds each estate step up to level (0 = the starter lot).
        public void SetEstate(int level)
        {
            if (level <= Estate) return;
            if (estateRoot == null) estateRoot = Child("Estate");
            var keep = stuff;
            stuff = estateRoot;
            while (Estate < level)
            {
                Estate++;
                if (Estate == 1) BuildEastLot();
                else if (Estate == 2) BuildWestLot();
            }
            stuff = keep;
            RebuildWalls();
        }

        void Gone(GameObject go)
        {
            if (go == null) return;
            Grid.Block(HouseGrid.ToCell(go.transform.position), false);
            // The neighbor houses put their window glows and lamps on our lists; take them off
            // before the house goes, or the evening lights reach for a renderer that's gone.
            var t = go.transform;
            LampGlows.RemoveAll(r => r == null || r.transform.IsChildOf(t));
            Lamps.RemoveAll(l => l == null || l.transform.IsChildOf(t));
            Destroy(go);
        }

        static Material water;
        static Material Water()
        {
            if (water != null) return water;
            water = Surf.Water("#2FA8C4", 0.9f);
            return water;
        }

        void BlockCells(int x0, int z0, int x1, int z1)
        {
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++) Grid.Block(new Vector2Int(x, z));
        }

        void Glow(Vector3 at, float size, string hex = "#FFE2A8")
        {
            var g = Shapes.Ball(estateRoot, at, size, Shapes.Glow(Shapes.Hex(hex)), "Bulb");
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            LampGlows.Add(g.GetComponent<Renderer>());
        }

        void LampPost(Vector3 at)
        {
            var iron = Shapes.Mat(Shapes.Hex("#2E3236"), 0.5f);
            Shapes.Cylinder(estateRoot, at + V(0, 0.9f, 0), V(0.09f, 0.9f, 0.09f), iron, "Lamp post");
            Shapes.RoundedBox(estateRoot, at + V(0, 1.95f, 0), V(0.3f, 0.36f, 0.3f), iron, "Lantern", false, 0.03f);
            Glow(at + V(0, 1.95f, 0), 0.22f);
            Shapes.RoundedBox(estateRoot, at + V(0, 2.18f, 0), V(0.38f, 0.06f, 0.38f), iron, "Cap", false, 0.02f);
            Lamp(at + V(0, 2.1f, 0), 4.5f, 0.8f);
            Grid.Block(HouseGrid.ToCell(at));
        }

        // ---------- The east lot: pool, hot tub, fire pit ----------

        void BuildEastLot()
        {
            Gone(eastHouse); eastHouse = null;
            Gone(eastTree); eastTree = null;
            foreach (var f in eastFence) Destroy(f);
            eastFence.Clear();
            var root = estateRoot;

            // Fence the new yard: along the side yard, out to the east and across the back.
            for (float x = 13.6f; x < 24.6f; x += 2f) Fence(V(x + 1, 0, 10.0f), 0).transform.SetParent(root, true);
            for (float x = 15f; x < 25f; x += 2f) Fence(V(x + 1, 0, 17.5f), 0).transform.SetParent(root, true);
            for (float z = 10f; z < 17.5f; z += 2f) Fence(V(25.0f, 0, z + 1), 90).transform.SetParent(root, true);

            // A warm wood deck over the whole yard.
            Look.Ground(root, new Rect(14.0f, 10.0f, 11.0f, 7.6f), 0.02f, Look.Wood("#B88A5E", 1.5f), "Pool deck");

            // The pool: stone walls, a blue tiled basin and see-through water.
            var stone = Shapes.Mat(Shapes.Hex("#E9E3D8"), 0.25f);
            float x0 = 15.3f, x1 = 21.7f, z0 = 12.0f, z1 = 15.0f, top = 0.56f, rim = 0.32f;
            var cx = (x0 + x1) / 2; var cz = (z0 + z1) / 2;
            Shapes.RoundedBox(root, V(cx, 0.18f, cz), V(x1 - x0 - 0.1f, 0.36f, z1 - z0 - 0.1f), Look.Tile("#5BC0DE", "#3E9BBE", 3), "Basin", false, 0.02f);
            Shapes.RoundedBox(root, V(cx, top / 2, z0 + rim / 2), V(x1 - x0, top, rim), stone, "Coping", false, 0.04f);
            Shapes.RoundedBox(root, V(cx, top / 2, z1 - rim / 2), V(x1 - x0, top, rim), stone, "Coping", false, 0.04f);
            Shapes.RoundedBox(root, V(x0 + rim / 2, top / 2, cz), V(rim, top, z1 - z0), stone, "Coping", false, 0.04f);
            Shapes.RoundedBox(root, V(x1 - rim / 2, top / 2, cz), V(rim, top, z1 - z0), stone, "Coping", false, 0.04f);
            var surface = Shapes.RoundedBox(root, V(cx, 0.47f, cz), V(x1 - x0 - rim * 2 + 0.02f, 0.03f, z1 - z0 - rim * 2 + 0.02f), Water(), "Water", false, 0.01f);
            surface.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Steps, a ladder and a little float.
            for (int i = 0; i < 2; i++)
                Shapes.RoundedBox(root, V(x0 - 0.25f - i * 0.25f, 0.4f - i * 0.2f, cz), V(0.3f, 0.12f, 1.2f), stone, "Step", false, 0.03f);
            var steel = Shapes.Mat(Shapes.Hex("#D5DCE2"), 0.85f);
            foreach (var dz in new[] { -0.25f, 0.25f })
                Shapes.Pill(root, V(x1 - 0.42f, 0.7f, z1 - 0.9f + dz), V(0.05f, 0.35f, 0.05f), steel, "Ladder");
            Rooftops.Add(new Rooftops.Climb { A = V(x1 + 0.35f, 0, z1 - 0.9f), B = V(x1 + 0.35f, 0.5f, z1 - 0.9f), Foot = V(x1 + 0.35f, 0, z1 - 0.9f), Yaw = 270, Into = "pool", Owner = surface });
            var ring = Shapes.Cylinder(root, V(cx + 1.4f, 0.5f, cz + 0.3f), V(0.75f, 0.06f, 0.75f), Shapes.Mat(Shapes.Hex("#FF8A9A"), 0.6f), "Float");
            Shapes.Cylinder(root, V(cx + 1.4f, 0.52f, cz + 0.3f), V(0.38f, 0.07f, 0.38f), Water(), "Float hole");
            Shapes.Ball(root, V(cx - 1.8f, 0.52f, cz - 0.4f), 0.32f, Shapes.Mat(Shapes.Hex("#FFD34D"), 0.7f), "Beach ball");
            // Underwater lights so the pool glows at night.
            foreach (var x in new[] { cx - 1.6f, cx + 1.6f }) { Glow(V(x, 0.38f, z0 + rim + 0.02f), 0.14f, "#9EE8FF"); }
            Lamp(V(cx, 0.8f, cz), 4.5f, 0.6f, "#9EE8FF");
            BlockCells(15, 12, 21, 14);
            BlockCells(14, 13, 14, 13);   // the steps

            var tPool = MakeThing(surface, "pool", "Pool", V(cx, 0, z0 + 0.2f), 180, 0.3f);
            tPool.Stand = V(18.5f, 0, 11.4f); tPool.Face = 0;
            tPool.Seat = V(18.5f, 0.3f, 13.5f); tPool.SeatYaw = 90;
            tPool.Add(new Act { Name = "Swim laps", Minutes = 45, Main = Need.Fun, Gain = 10, Also = new[] { (Need.Energy, -9f), (Need.Hygiene, 12f) }, Trains = Skill.Fitness, Xp = 80, Pose = Pose.Lie, Anim = "run", Line = "Ten more laps!", Done = "What a workout." });
            tPool.Add(new Act { Name = "Float around", Minutes = 40, Main = Need.Fun, Gain = 28, Also = new[] { (Need.Energy, 5f) }, Pose = Pose.Lie, Line = "This is the life.", Done = "So relaxing." });
            tPool.Add(new Act { Name = "Cannonball!", Minutes = 5, Main = Need.Fun, Gain = 160, Pose = Pose.Lie, Anim = "victory", Loop = false, Line = "CANNONBALL!" });
            tPool.Add(new Act { Name = "Throw a pool party", Minutes = 120, Cost = 80, Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 24f), (Need.Energy, -4f) }, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Everybody in the pool!", Done = "Best party on Maple Lane." });
            tPool.Add(new Act { Name = "Clean the pool", Minutes = 30, Also = new[] { (Need.Fun, -4f) }, Trains = Skill.Fitness, Xp = 15, Anim = "pickup", Done = "Sparkling clear." });

            // Two loungers and an umbrella along the back fence.
            var white = Shapes.Mat(Shapes.Hex("#F7F4EE"), 0.4f);
            var cushion = Shapes.Mat(Shapes.Hex("#2E8C9A"), 0.2f);
            int n = 0;
            foreach (var x in new[] { 16.4f, 18.4f })
            {
                var l = new GameObject("Lounger").transform;
                l.SetParent(root, false);
                l.position = V(x, 0, 16.5f);
                Shapes.RoundedBox(l, V(0, 0.28f, 0), V(1.0f, 0.1f, 0.68f), white, "Frame", false, 0.04f);
                foreach (var (dx, dz) in new[] { (-0.42f, -0.28f), (-0.42f, 0.28f), (0.42f, -0.28f), (0.42f, 0.28f) })
                    Shapes.Cylinder(l, V(dx, 0.13f, dz), V(0.05f, 0.13f, 0.05f), white, "Leg");
                Shapes.RoundedBox(l, V(-0.1f, 0.38f, 0), V(1.25f, 0.1f, 0.6f), cushion, "Cushion", false, 0.05f);
                var back = Shapes.RoundedBox(l, V(0.72f, 0.58f, 0), V(0.55f, 0.1f, 0.6f), cushion, "Back", false, 0.05f);
                back.transform.localRotation = Quaternion.Euler(0, 0, 40);
                Shapes.RoundedBox(l, V(-0.25f, 0.46f, 0), V(0.5f, 0.06f, 0.4f), Shapes.Mat(Shapes.Hex(n == 0 ? "#FFD166" : "#EF7A85"), 0.2f), "Towel", false, 0.02f);
                BlockArea(l.position, 90, V(0.7f, 1, 1.9f));
                var t = MakeThing(l.gameObject, "lounger" + n, "Lounger", l.position, 180, 0.7f);
                t.Stand = V(x, 0, 15.5f); t.Face = 0;
                t.Seat = V(x - 0.05f, 0.42f, 16.5f); t.SeatYaw = 270;
                t.Add(new Act { Name = "Sunbathe", Minutes = 60, Main = Need.Energy, Gain = 10, Also = new[] { (Need.Fun, 12f) }, Pose = Pose.Lie, Line = "Soaking up the sun.", Done = "Nice and toasty." });
                t.Add(new Act { Name = "Nap by the pool", Minutes = 90, Main = Need.Energy, Gain = 16, Pose = Pose.Lie, Asleep = true });
                t.Add(new Act { Name = "Read a magazine", Minutes = 30, Main = Need.Fun, Gain = 16, Trains = Skill.Creativity, Xp = 10, Pose = Pose.Lie, Prop = "book" });
                n++;
            }
            var umb = new GameObject("Umbrella").transform;
            umb.SetParent(root, false);
            umb.position = V(20.2f, 0, 16.6f);
            Shapes.Cylinder(umb, V(0, 1.15f, 0), V(0.05f, 1.15f, 0.05f), white, "Pole");
            Shapes.Cylinder(umb, V(0, 0.05f, 0), V(0.4f, 0.05f, 0.4f), Shapes.Mat(Shapes.Hex("#555A60"), 0.3f), "Base");
            var canopy = Shapes.Cylinder(umb, V(0, 2.25f, 0), V(2.3f, 0.06f, 2.3f), Shapes.Mat(Shapes.Hex("#F3EADB"), 0.2f), "Canopy");
            Shapes.Cylinder(umb, V(0, 2.32f, 0), V(1.4f, 0.08f, 1.4f), Shapes.Mat(Shapes.Hex("#2E8C9A"), 0.2f), "Canopy top");
            Grid.Block(HouseGrid.ToCell(umb.position));

            // Hot tub in the back corner.
            var tub = new GameObject("Hot tub").transform;
            tub.SetParent(root, false);
            tub.position = V(23.4f, 0, 15.9f);
            Shapes.Cylinder(tub, V(0, 0.36f, 0), V(1.9f, 0.36f, 1.9f), Look.Wood("#7A5236"), "Tub");
            var tubWater = Shapes.Cylinder(tub, V(0, 0.74f, 0), V(1.6f, 0.03f, 1.6f), Water(), "Water");
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12;
                Shapes.RoundedBox(tub, V(Mathf.Cos(a) * 0.88f, 0.78f, Mathf.Sin(a) * 0.88f), V(0.2f, 0.1f, 0.5f), Shapes.Mat(Shapes.Hex("#5B3D28"), 0.4f), "Rim", false, 0.02f).transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            Glow(tub.position + V(0, 0.72f, -0.7f), 0.1f, "#9EE8FF");
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f;
                Shapes.Ball(tub, V(Mathf.Cos(a) * 0.45f, 0.79f, Mathf.Sin(a) * 0.45f), 0.08f + (i % 3) * 0.02f, Shapes.Mat(new Color(1, 1, 1, 1), 0.9f), "Bubble");
            }
            Shapes.RoundedBox(root, V(23.4f, 0.12f, 14.65f), V(0.9f, 0.24f, 0.4f), Look.Wood("#7A5236"), "Tub step", false, 0.03f);
            BlockCells(22, 15, 24, 16);
            var tTub = MakeThing(tub.gameObject, "hottub", "Hot tub", tub.position, 180, 1.9f);
            tTub.Stand = V(23.4f, 0, 14.2f); tTub.Face = 0;
            tTub.Seat = V(23.4f, 0, 15.85f); tTub.SeatYaw = 180; tTub.SeatHeight = 0.42f;
            tTub.Add(new Act { Name = "Soak in the hot tub", Minutes = 40, Main = Need.Energy, Gain = 14, Also = new[] { (Need.Fun, 16f), (Need.Hygiene, 10f) }, Pose = Pose.Sit, Line = "Ahhh, bubbles.", Done = "Every muscle is relaxed." });
            tTub.Add(new Act { Name = "Stargaze from the tub", Minutes = 60, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, 8f) }, Trains = Skill.Creativity, Xp = 20, Pose = Pose.Sit, Line = "Look at all those stars..." });

            // Fire pit with log seats near the gate side.
            var pit = new GameObject("Fire pit").transform;
            pit.SetParent(root, false);
            pit.position = V(23.3f, 0, 11.7f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2 / 10;
                Shapes.RoundedBox(pit, V(Mathf.Cos(a) * 0.55f, 0.14f, Mathf.Sin(a) * 0.55f), V(0.3f, 0.28f, 0.3f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#9C968C" : "#86817A"), 0.2f), "Stone", false, 0.08f).transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
            }
            var logMat = Shapes.Mat(Shapes.Hex("#6B4A32"), 0.2f);
            Shapes.Pill(pit, V(0, 0.2f, 0), V(0.12f, 0.35f, 0.12f), logMat, "Log").transform.localRotation = Quaternion.Euler(0, 30, 90);
            Shapes.Pill(pit, V(0, 0.22f, 0), V(0.12f, 0.35f, 0.12f), logMat, "Log").transform.localRotation = Quaternion.Euler(0, -40, 90);
            var flame = Shapes.Ball(pit, V(0, 0.38f, 0), 0.34f, Shapes.Glow(Shapes.Hex("#FF9A3C")), "Flame");
            flame.transform.localScale = V(0.32f, 0.5f, 0.32f);
            LampGlows.Add(flame.GetComponent<Renderer>());
            Shapes.Ball(pit, V(0, 0.3f, 0), 0.22f, Shapes.Glow(Shapes.Hex("#FFD27A")), "Ember");
            Lamp(pit.position + V(0, 0.8f, 0), 5f, 1.0f, "#FFB066");
            foreach (var (dx, yaw) in new[] { (-1.3f, 90f), (1.3f, 90f) })
            {
                var log = Shapes.Pill(root, pit.position + V(dx, 0.22f, 0), V(0.34f, 0.6f, 0.34f), logMat, "Log seat");
                log.transform.localRotation = Quaternion.Euler(90, yaw, 0);
            }
            BlockCells(22, 11, 24, 11);
            var tPit = MakeThing(pit.gameObject, "firepit", "Fire pit", pit.position, 0, 1.2f);
            tPit.Stand = V(23.3f, 0, 13.0f); tPit.Face = 180;
            tPit.Add(new Act { Name = "Roast marshmallows", Minutes = 30, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 20f) }, Prop = "pan", Line = "Golden brown, not burnt.", Done = "Gooey perfection." });
            tPit.Add(new Act { Name = "Warm up by the fire", Minutes = 30, Main = Need.Energy, Gain = 8, Also = new[] { (Need.Fun, 10f) }, Line = "So cozy." });
            tPit.Add(new Act { Name = "Play guitar by the fire", Minutes = 45, Main = Need.Fun, Gain = 18, Trains = Skill.Creativity, Xp = 35, Anim = "victory", Line = "*strums*" });

            // String lights across the back of the yard.
            var wire = Shapes.Mat(Shapes.Hex("#2E3236"), 0.4f);
            foreach (var x in new[] { 14.4f, 24.6f })
            {
                Shapes.Cylinder(root, V(x, 1.3f, 17.2f), V(0.07f, 1.3f, 0.07f), wire, "Light post");
                Grid.Block(HouseGrid.ToCell(V(x, 0, 17.2f)));
            }
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                float sag = Mathf.Sin(t * Mathf.PI) * 0.45f;
                Glow(V(Mathf.Lerp(14.4f, 24.6f, t), 2.55f - sag, 17.2f), 0.09f, i % 2 == 0 ? "#FFE2A8" : "#FFF3D6");
            }
            Lamp(V(19.5f, 2.3f, 16.6f), 6f, 0.7f);

            // Planters on the side.
            foreach (var z in new[] { 11.0f, 13.6f })
            {
                Catalog.Spawn(root, new[] { "planter", "Bush_Common_Flowers" }, V(24.5f, 0, z), 90, V(0.8f, 0.7f, 1.4f), true, "Planter");
                Grid.Block(HouseGrid.ToCell(V(24.5f, 0, z)));
            }
        }

        // ---------- The west lot: garage with workshop, pool house, estate lights ----------

        void BuildWestLot()
        {
            Gone(westHouse); westHouse = null;
            Gone(westTree); westTree = null;
            foreach (var f in westFence) Destroy(f);
            westFence.Clear();
            var root = estateRoot;

            for (float x = -10f; x < -1f; x += 2f) Fence(V(x + 1, 0, 10.0f), 0).transform.SetParent(root, true);
            for (float x = -10f; x < -0.5f; x += 2f) Fence(V(x + 1, 0, 17.5f), 0).transform.SetParent(root, true);
            for (float z = 10f; z < 17.5f; z += 2f) Fence(V(-9.6f, 0, z + 1), 90).transform.SetParent(root, true);

            // Stone pavers between the house and the pool house.
            Look.Ground(root, new Rect(-9.4f, 10.2f, 9.4f, 7.1f), 0.018f, Look.Tile("#D9D2C5", "#B8AF9F", 1.2f), "Patio");

            // ----- Pool house: open on the east side, with a bar and a day bed -----
            var siding = Shapes.Mat(Shapes.Hex("#F3E7D3"), 0.15f);
            var roofMat = Shapes.Mat(Shapes.Hex("#4A3A33"), 0.3f);
            var oak = Shapes.Hex("#C49A6C");
            Shapes.RoundedBox(root, V(-9.25f, 1.3f, 14.4f), V(0.2f, 2.6f, 4.8f), siding, "Back wall", false, 0.02f);
            Shapes.RoundedBox(root, V(-7.8f, 1.3f, 12.05f), V(3.1f, 2.6f, 0.2f), siding, "Side wall", false, 0.02f);
            Shapes.RoundedBox(root, V(-7.8f, 1.3f, 16.75f), V(3.1f, 2.6f, 0.2f), siding, "Side wall", false, 0.02f);
            Roofs.Add(Shapes.RoundedBox(root, V(-7.6f, 2.72f, 14.4f), V(3.9f, 0.18f, 5.4f), roofMat, "Roof", false, 0.03f).GetComponent<Renderer>());
            foreach (var z in new[] { 12.05f, 16.75f }) Shapes.RoundedBox(root, V(-6.2f, 1.3f, z), V(0.2f, 2.6f, 0.2f), Trim, "Post", false, 0.02f);
            Look.Ground(root, new Rect(-9.2f, 12.1f, 3.0f, 4.6f), 0.03f, Look.Wood("#D7B98E"), "Pool house floor");
            // Bar along the back wall with stools.
            var bar = Put(new[] { "kitchenBar", "kitchenCabinet" }, V(-8.7f, 0, 15.1f), 90, V(0.6f, 1.0f, 2.2f), true, null, oak);
            Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(-8.75f, 0, 16.3f), 90, V(0.55f, 0.85f, 0.6f), true);
            Put(new[] { "lampWall", "lampSquareTable" }, V(-9.1f, 1.8f, 14.4f), 90, V(0.3f, 0.3f, 0.2f), false);
            for (int i = 0; i < 2; i++) Put(new[] { "stoolBar", "stoolBarSquare" }, V(-7.9f, 0, 14.6f + i * 0.9f), 270, V(0.4f, 0.75f, 0.4f), false, null, oak);
            var tBar = MakeThing(bar, "bar", "Pool house bar", V(-8.7f, 0, 15.1f), 90, 0.6f);
            tBar.Stand = V(-7.7f, 0, 15.1f); tBar.Face = 270;
            tBar.Add(new Act { Name = "Blend a smoothie", Minutes = 15, Main = Need.Hunger, Gain = 140, Also = new[] { (Need.Fun, 10f) }, Trains = Skill.Cooking, Xp = 20, Prop = "mug", Anim = "pickup", Line = "Mango or berry?" });
            tBar.Add(new Act { Name = "Make lemonade", Minutes = 10, Main = Need.Hunger, Gain = 70, Also = new[] { (Need.Bladder, -30f) }, Prop = "mug", Line = "Fresh squeezed." });
            tBar.Add(new Act { Name = "Host a backyard barbecue", Minutes = 90, Cost = 45, Main = Need.Social, Gain = 60, Also = new[] { (Need.Hunger, 40f), (Need.Fun, 14f) }, Trains = Skill.Cooking, Xp = 40, Prop = "pan", Line = "Who wants a burger?", Done = "Everybody went home full." });
            // Day bed in the south corner.
            var linen = Shapes.Mat(Shapes.Hex("#F2EBDD"), 0.2f);
            var bed = new GameObject("Day bed").transform;
            bed.SetParent(root, false);
            bed.position = V(-8.2f, 0, 12.85f);
            Shapes.RoundedBox(bed, V(0, 0.22f, 0), V(1.9f, 0.44f, 1.0f), Look.Wood("#8E6646"), "Base", false, 0.04f);
            Shapes.RoundedBox(bed, V(0, 0.5f, 0), V(1.8f, 0.14f, 0.92f), linen, "Mattress", false, 0.06f);
            Shapes.RoundedBox(bed, V(-0.7f, 0.66f, 0), V(0.3f, 0.2f, 0.7f), Shapes.Mat(Shapes.Hex("#2E8C9A"), 0.2f), "Pillow", false, 0.08f);
            Shapes.RoundedBox(bed, V(0.4f, 0.58f, 0.05f), V(0.7f, 0.04f, 0.8f), Shapes.Mat(Shapes.Hex("#E3B23C"), 0.2f), "Throw", false, 0.02f);
            BlockArea(bed.position, 90, V(1.0f, 1, 1.9f));
            var tBed = MakeThing(bed.gameObject, "daybed", "Day bed", bed.position, 0, 1.0f);
            tBed.Stand = V(-6.8f, 0, 13.3f); tBed.Face = 270;
            tBed.Seat = V(-8.1f, 0.5f, 12.85f); tBed.SeatYaw = 90;
            tBed.Add(new Act { Name = "Nap in the shade", Minutes = 90, Main = Need.Energy, Gain = 16, Pose = Pose.Lie, Asleep = true, Line = "Just a quick one..." });
            tBed.Add(new Act { Name = "Listen to the birds", Minutes = 30, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Energy, 4f) }, Pose = Pose.Lie });
            Lamp(V(-7.6f, 2.4f, 14.4f), 4.5f, 0.8f);
            foreach (var z in new[] { 13.4f, 15.4f }) Glow(V(-6.4f, 2.5f, z), 0.12f);
            Catalog.Spawn(root, new[] { "pottedPlant", "plantSmall2" }, V(-6.6f, 0, 16.3f), 0, V(0.55f, 1.2f, 0.55f), true, "Plant");
            BlockCells(-10, 11, -10, 17);

            // A hammock between two posts, plus garden beds and trees.
            var post = Shapes.Mat(Shapes.Hex("#6B4A32"), 0.3f);
            foreach (var x in new[] { -4.9f, -2.1f }) { Shapes.Cylinder(root, V(x, 0.9f, 15.9f), V(0.12f, 0.9f, 0.12f), post, "Hammock post"); Grid.Block(HouseGrid.ToCell(V(x, 0, 15.9f))); }
            var ham = new GameObject("Hammock").transform;
            ham.SetParent(root, false);
            ham.position = V(-3.5f, 0, 15.9f);
            Shapes.RoundedBox(ham, V(0, 0.62f, 0), V(2.2f, 0.06f, 0.85f), Shapes.Mat(Shapes.Hex("#E8574A"), 0.2f), "Cloth", false, 0.03f);
            Shapes.RoundedBox(ham, V(0, 0.64f, 0), V(2.0f, 0.06f, 0.06f), Shapes.Mat(Shapes.Hex("#FFF3D6"), 0.2f), "Stripe", false, 0.02f);
            foreach (var dx in new[] { -1.25f, 1.25f })
            {
                var rope = Shapes.Cylinder(ham, V(dx, 0.78f, 0), V(0.03f, 0.2f, 0.03f), Shapes.Mat(Shapes.Hex("#D8C3A5"), 0.2f), "Rope");
                rope.transform.localRotation = Quaternion.Euler(0, 0, dx > 0 ? 50 : -50);
            }
            BlockCells(-5, 15, -3, 15);
            var tHam = MakeThing(ham.gameObject, "hammock", "Hammock", ham.position, 180, 0.85f);
            tHam.Stand = V(-3.5f, 0, 14.6f); tHam.Face = 0;
            tHam.Seat = V(-3.5f, 0.55f, 15.9f); tHam.SeatYaw = 90;
            tHam.Add(new Act { Name = "Swing in the hammock", Minutes = 45, Main = Need.Energy, Gain = 10, Also = new[] { (Need.Fun, 14f) }, Pose = Pose.Lie, Line = "Wake me up for dinner." });
            tHam.Add(new Act { Name = "Read in the hammock", Minutes = 45, Main = Need.Fun, Gain = 14, Trains = Skill.Creativity, Xp = 25, Pose = Pose.Lie, Prop = "book" });
            foreach (var (x, z) in new[] { (-5.2f, 11.0f), (-2.8f, 11.0f) })
            {
                Catalog.Spawn(root, new[] { "planter", "Bush_Common_Flowers" }, V(x, 0, z), 0, V(1.4f, 0.7f, 0.8f), true, "Planter");
                Grid.Block(HouseGrid.ToCell(V(x, 0, z)));
            }
            Catalog.Spawn(root, new[] { "CommonTree_4", "tree-large" }, V(-1.2f, 0, 16.7f), 30, V(2.4f, 5f, 2.4f), true, "Tree");
            Grid.Block(HouseGrid.ToCell(V(-1.2f, 0, 16.7f)));

            // ----- Garage with a workshop, on the old neighbor's side yard -----
            Look.Ground(root, new Rect(-9.6f, -7.0f, 4.2f, 7.0f), 0.016f, Look.Concrete(0.25f), "Second driveway");
            Look.Ground(root, new Rect(-9.8f, 0.0f, 4.6f, 5.2f), 0.025f, Look.Concrete(0.6f), "Garage floor");
            Shapes.RoundedBox(root, V(-9.7f, 1.4f, 2.6f), V(0.2f, 2.8f, 5.2f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(-5.3f, 1.4f, 2.6f), V(0.2f, 2.8f, 5.2f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(-7.5f, 1.4f, 5.1f), V(4.6f, 2.8f, 0.2f), siding, "Garage wall", false, 0.02f);
            Shapes.RoundedBox(root, V(-7.5f, 2.55f, 0.08f), V(4.6f, 0.5f, 0.2f), siding, "Header", false, 0.02f);
            Roofs.Add(Shapes.RoundedBox(root, V(-7.5f, 2.95f, 2.6f), V(5.0f, 0.2f, 5.6f), roofMat, "Garage roof", false, 0.03f).GetComponent<Renderer>());
            Shapes.RoundedBox(root, V(-7.5f, 2.22f, 0.3f), V(4.1f, 0.16f, 0.4f), Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.5f), "Rolled-up door", false, 0.05f);
            foreach (var x in new[] { -9.6f, -5.4f }) Shapes.RoundedBox(root, V(x, 1.15f, 0.05f), V(0.1f, 2.3f, 0.22f), Trim, "Door trim", false, 0.01f);
            // Workbench, pegboard and shelves.
            var bench = new GameObject("Workbench").transform;
            bench.SetParent(root, false);
            bench.position = V(-7.5f, 0, 4.6f);
            var wood = Shapes.Mat(Shapes.Hex("#B98252"), 0.3f);
            Shapes.RoundedBox(bench, V(0, 0.88f, 0), V(2.2f, 0.08f, 0.7f), wood, "Top", false, 0.02f);
            foreach (var dx in new[] { -1.0f, 1.0f }) foreach (var dz in new[] { -0.28f, 0.28f })
                    Shapes.RoundedBox(bench, V(dx, 0.44f, dz), V(0.08f, 0.88f, 0.08f), wood, "Leg", false, 0.01f);
            Shapes.RoundedBox(bench, V(0, 0.25f, 0), V(2.0f, 0.05f, 0.6f), wood, "Shelf", false, 0.01f);
            Shapes.RoundedBox(bench, V(0, 1.75f, 0.36f), V(2.2f, 1.1f, 0.04f), Shapes.Mat(Shapes.Hex("#D9C29E"), 0.2f), "Pegboard", false, 0.01f);
            var toolMat = Shapes.Mat(Shapes.Hex("#E8574A"), 0.5f);
            var metal = Shapes.Mat(Shapes.Hex("#9AA3AD"), 0.8f);
            for (int i = 0; i < 6; i++)
                Shapes.RoundedBox(bench, V(-0.85f + i * 0.34f, 1.6f + (i % 2) * 0.3f, 0.3f), V(0.06f, 0.4f - (i % 3) * 0.08f, 0.04f), i % 2 == 0 ? toolMat : metal, "Tool", false, 0.01f);
            Shapes.RoundedBox(bench, V(0.6f, 0.98f, -0.05f), V(0.45f, 0.12f, 0.25f), Shapes.Mat(Shapes.Hex("#2E8C9A"), 0.4f), "Toolbox", false, 0.02f);
            Shapes.RoundedBox(bench, V(-0.5f, 0.95f, 0), V(0.5f, 0.06f, 0.3f), Shapes.Mat(Shapes.Hex("#E0C896"), 0.2f), "Birdhouse plank", false, 0.01f);
            BlockArea(bench.position, 0, V(2.2f, 1, 0.7f));
            var tBench = MakeThing(bench.gameObject, "workbench", "Workbench", bench.position, 180, 0.7f);
            tBench.Stand = V(-7.5f, 0, 3.7f); tBench.Face = 0;
            tBench.Add(new Act { Name = "Tinker in the workshop", Minutes = 60, Main = Need.Fun, Gain = 12, Trains = Skill.Mechanic, Xp = 70, Anim = "punch", Line = "Righty tighty...", Sound = "impactPlate_light_000" });
            tBench.Add(new Act { Name = "Build a birdhouse", Minutes = 90, Pay = 60, PayBySkill = true, Trains = Skill.Creativity, Xp = 50, Also = new[] { (Need.Fun, 8f) }, Anim = "pickup", Line = "Measure twice, cut once.", Done = "Sold a birdhouse to a neighbor." });
            tBench.Add(new Act { Name = "Fix up a bike", Minutes = 60, Pay = 35, PayBySkill = true, Trains = Skill.Mechanic, Xp = 50, Anim = "pickup", Done = "Good as new. Sold it online." });
            foreach (var z in new[] { 1.4f, 3.0f })
            {
                Put(new[] { "bookcaseOpen", "bookcaseOpenLow" }, V(-9.35f, 0, z), 90, V(0.45f, 1.8f, 1.2f), true, null, Shapes.Hex("#8E8A84"));
                Catalog.Spawn(root, new[] { "cardboardBoxClosed" }, V(-9.35f, 1.82f, z), 20, V(0.4f, 0.3f, 0.4f), true, "Box");
            }
            Lamp(V(-7.5f, 2.6f, 2.6f), 5f, 0.9f, "#FFF2DE");
            Glow(V(-7.5f, 2.78f, 2.6f), 0.16f, "#FFF6E6");
            for (int z = 0; z <= 4; z++) Grid.Block(new Vector2Int(-10, z));

            // Estate lights along the front.
            foreach (var p in new[] { V(-9.9f, 0, -6.6f), V(-5.1f, 0, -6.6f), V(4.4f, 0, -4.8f), V(6.6f, 0, -2.6f) }) LampPost(p);
            foreach (var x in new[] { -10.4f, -4.6f })
                Catalog.Spawn(root, new[] { "Bush_Common", "Bush_Common_Flowers" }, V(x, 0, -1.0f), x * 30, V(1.1f, 0.8f, 0.9f), true, "Bush");
        }

        /// Roofs hide when the camera looks down from above, so you can see inside.
        readonly List<Renderer> Roofs = new List<Renderer>();
        void RoofTick()
        {
            if (cam == null || Roofs.Count == 0) return;
            bool show = cam.transform.forward.y > -0.62f && !AllWallsDown;
            foreach (var r in Roofs) if (r != null) r.enabled = show;
        }

        /// Walls of the garage and pool house on the walking grid.
        void EstateWalls()
        {
            if (Estate < 2) return;
            for (int z = 0; z <= 4; z++) Grid.SetWall(new Vector2Int(-6, z), new Vector2Int(-5, z), true);
            for (int x = -10; x <= -6; x++) Grid.SetWall(new Vector2Int(x, 4), new Vector2Int(x, 5), true);
            for (int x = -9; x <= -7; x++)
            {
                Grid.SetWall(new Vector2Int(x, 11), new Vector2Int(x, 12), true);
                Grid.SetWall(new Vector2Int(x, 16), new Vector2Int(x, 17), true);
            }
        }
    }
}
