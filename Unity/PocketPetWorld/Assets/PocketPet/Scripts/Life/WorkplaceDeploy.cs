using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Saltwell, the desert deployment: Forward Operating Base Anvil at the south edge (HESCO
    /// walls, tents, a helipad, a sandbagged gun nest, trucks), a dirt road north to a mud-brick
    /// market town with a main street of stalls, alleys, flat-roofed houses with water tanks,
    /// dishes and laundry, a walled compound the Red Talon militia hold in the north-east, a
    /// radio mast in the north-west and rocky ridges and dunes all round. 124 by 104 meters.
    /// Walls are solid cells on the grid, so they're cover for everyone: you, your squad and them.
    public partial class Workplace
    {
        public const float DeployW = 124, DeployD = 104;

        // Where things are, for the missions (all world positions).
        public Vector3 FobSpawn, FobGate, Market, CompoundGate, CacheSpot, HostageRoom, RadioMast, RidgeTop, TruckSpot;
        public readonly List<Vector3> PatrolPath = new List<Vector3>();
        public readonly List<Vector3> TalonSpots = new List<Vector3>();      // ambush spots around the market
        public readonly List<Vector3> CompoundSpots = new List<Vector3>();   // inside the compound walls
        public readonly List<Vector3> HostageSpots = new List<Vector3>();    // guards round the hostage house
        public readonly List<Vector3> WaveSpots = new List<Vector3>();       // where attackers come from in Hold the line
        public readonly List<Vector3> CivSpots = new List<Vector3>();        // townspeople out shopping
        public readonly List<Vector3> RoofSpots = new List<Vector3>();       // shooters up on the roofs
        public Transform Cache;
        readonly List<Light> deployLights = new List<Light>();

        Material sandM, dirtM, roadM;
        /// 0 the desert (Saltwell), 1 snow (Kessel, a mountain village), 2 jungle (Tamaru, a river village).
        /// Same streets and spots in all three, so every mission plays in each.
        public int Theme;
        public string BaseName = "FOB Anvil", TownName = "Saltwell";
        Material[] mudM;
        Material woodM, darkWoodM, steelM, canvasM, tanCanvasM, hescoM, sackM, dGlassM, rugM1, rugM2, rugM3;

        void Deploy()
        {
            Theme = Id == "deploysnow" ? 1 : Id == "deployjungle" ? 2 : 0;
            if (Theme == 1) { BaseName = "FOB Glacier"; TownName = "Kessel"; }
            if (Theme == 2) { BaseName = "FOB Viper"; TownName = "Tamaru"; }
            sandM = Theme == 1 ? Surf.Get("snow", "#EEF2F5", 0.4f) : Theme == 2 ? Surf.Get("grass", "#557A35", 0.5f) : Surf.Get("sand", "#D8C095", 0.5f);
            dirtM = Theme == 1 ? Surf.Get("dirt", "#6E6458", 0.6f) : Theme == 2 ? Surf.Get("dirt", "#6B5236", 0.6f) : Surf.Get("dirt", "#B39A72", 0.6f);
            roadM = Theme == 1 ? Surf.Get("gravel", "#7E7A72", 0.6f) : Theme == 2 ? Surf.Get("dirt", "#7A5E3E", 0.6f) : Surf.Get("gravel", "#A98F6A", 0.6f);
            mudM = Theme == 1 ? new[] { Surf.Get("timber", "#6E5236"), Surf.Get("plaster", "#DCD6C8"), Surf.Get("siding", "#7A3A2E"), Surf.Get("plaster", "#CFC8B6"), Surf.Get("timber", "#5A4430") }
                : Theme == 2 ? new[] { Surf.Get("planks", "#7A5A3A"), Surf.Get("boards", "#8E6E48"), Surf.Get("weave", "#A08A5A"), Surf.Get("planks", "#6A4E32"), Surf.Get("boards", "#9A7A52") }
                : new[] { Surf.Get("stucco", "#C9A97A"), Surf.Get("stucco", "#BFA27C"), Surf.Get("plaster", "#D6BE96"), Surf.Get("stucco", "#B8946A"), Surf.Get("plaster", "#CDB38A") };
            woodM = Look.Wood("#7A5636", 0.6f);
            darkWoodM = Look.Wood("#4E3522", 0.6f);
            steelM = Shapes.Mat(Shapes.Hex("#5A5D60"), 0.55f);
            canvasM = Surf.Get("weave", "#5E6447", 0.8f);
            tanCanvasM = Surf.Get("weave", Theme == 1 ? "#C9CCC4" : Theme == 2 ? "#4E5638" : "#A8936A", 0.8f);
            hescoM = Surf.Get("weave", Theme == 1 ? "#A9AAA2" : Theme == 2 ? "#6E6A4A" : "#B7A27A", 1.2f);
            sackM = Surf.Get("weave", Theme == 1 ? "#B5B2A6" : Theme == 2 ? "#7E7250" : "#B49C72", 1.6f);
            dGlassM = Shapes.Mat(Shapes.Hex("#2A2E33"), 0.85f);
            rugM1 = Surf.Get("weave", "#8E2F2A", 1.5f); rugM2 = Surf.Get("weave", "#2F4E7A", 1.5f); rugM3 = Surf.Get("weave", "#6E5A2A", 1.5f);

            // The ground: a big sand plain past the edges so the horizon is desert, the road and the town floor.
            Look.Ground(root, new Rect(O.x - 240, O.z - 240, W + 480, D + 480), -0.02f, sandM, "Desert");
            Look.Ground(root, new Rect(O.x + 57, O.z + 22, 6, 24), 0.01f, roadM, "Road to town");
            Look.Ground(root, new Rect(O.x + 12, O.z + 65, 98, 8), 0.012f, dirtM, "Main street");
            Look.Ground(root, new Rect(O.x + 56, O.z + 44, 8, 52), 0.011f, dirtM, "Market lane");
            Look.Ground(root, new Rect(O.x + 40, O.z + 4, 40, 18), 0.008f, Surf.Get("gravel", Theme == 1 ? "#8E8C86" : Theme == 2 ? "#7A6A50" : "#9E8D70", 0.8f), "FOB yard");

            // The walls of the map: rocky ridges and dunes. Nothing gets past them.
            for (int x = 0; x < W; x++) { Grid.Block(Cell(x, 0)); Grid.Block(Cell(x, (int)D - 1)); }
            for (int z = 0; z < D; z++) { Grid.Block(Cell(0, z)); Grid.Block(Cell((int)W - 1, z)); }
            RimFence(0.9f, 0.9f, W - 0.9f, D - 0.9f, true);
            Ridges();

            Fob();
            SaltwellTown();
            CompoundNE();
            RadioHill();
            Wrecks();
            centerAt = P(60, 0, 40);
            entryAt = FobSpawn;
        }

        Vector2Int Cell(int x, int z) => new Vector2Int((int)O.x + x, (int)O.z + z);

        void Solid(float x0, float z0, float x1, float z1)
        {
            BlockRect(x0, z0, x1, z1);
        }

        // ---------- The ring of ridges and dunes ----------

        void Ridges()
        {
            var rng = new System.Random(77);
            string r1 = Theme == 1 ? "#8E9095" : Theme == 2 ? "#4A6A30" : "#A68A64", r2 = Theme == 1 ? "#7A7C80" : Theme == 2 ? "#3E5E2A" : "#9A7D58";
            var rock = Theme == 2 ? Surf.Get("grass", r1, 0.25f) : Surf.Get("ashlar", r1, 0.25f) ?? Shapes.Mat(Shapes.Hex(r1), 0.1f);
            var rock2 = Theme == 1 ? Surf.Get("snow", "#E8ECEF", 0.25f) : Theme == 2 ? Surf.Get("grass", r2, 0.25f) : Surf.Get("slabs", r2, 0.25f) ?? Shapes.Mat(Shapes.Hex(r2), 0.1f);
            // Big ridges just outside the edges, low dunes further out, mountains on the horizon.
            for (int i = 0; i < 46; i++)
            {
                float t = i / 46f * Mathf.PI * 2;
                float rx = W / 2 + Mathf.Cos(t) * (W / 2 + 6 + (float)rng.NextDouble() * 5);
                float rz = D / 2 + Mathf.Sin(t) * (D / 2 + 6 + (float)rng.NextDouble() * 5);
                if (rz < 4 && rx > 34 && rx < 86) rz -= 6;   // leave the FOB's back open to the sand
                var r = Shapes.Ball(root, P(rx, -1.2f, rz), 1, i % 2 == 0 ? rock : rock2, "Ridge");
                r.transform.localScale = V(14 + (float)rng.NextDouble() * 10, 6 + (float)rng.NextDouble() * 7, 10 + (float)rng.NextDouble() * 8);
                r.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360, 0);
            }
            for (int i = 0; i < 14; i++)
            {
                var dune = Shapes.Ball(root, P(-60 + i * 18, -3, (i % 2 == 0 ? -40 : D + 40) + (float)rng.NextDouble() * 10), 1, sandM, "Dune");
                dune.transform.localScale = V(46, 9, 26);
            }
            for (int i = 0; i < 8; i++)
            {
                var m = Shapes.Ball(root, P(-150 + i * 60, -20, D + 170 + (i % 3) * 20), 1, Shapes.Mat(Shapes.Hex(Theme == 1 ? (i % 2 == 0 ? "#E4E8EC" : "#B9BEC4") : Theme == 2 ? (i % 2 == 0 ? "#3E5A2E" : "#4A6636") : (i % 2 == 0 ? "#B89A72" : "#A98C66")), 0.05f), "Mountain");
                m.transform.localScale = V(120, 70 + (i % 3) * 18, 60);
            }
            // Boulders and scrub inside the map: cover on the way in.
            string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
            var spots = new[] { V(50, 0, 30), V(68, 0, 34), V(46, 0, 40), V(74, 0, 27), V(30, 0, 30), V(92, 0, 32), V(16, 0, 44), V(106, 0, 46), V(8, 0, 20), V(112, 0, 18), V(24, 0, 14), V(98, 0, 10) };
            for (int i = 0; i < spots.Length; i++)
            {
                float s = 1.4f + (i % 3) * 0.5f;
                var boulder = Catalog.Spawn(root, new[] { rocks[i % 3] }, O + spots[i], i * 47, V(s * 1.6f, s, s * 1.4f), true, "Boulder");
                // The kit's rocks are mossy green: sun-bleached sandstone here, grey granite in the snow.
                if (boulder != null && Theme != 2) ArmyKit.Tint(boulder, Theme == 1 ? "#8E9095" : "#B39468", 0.75f);
                Solid(spots[i].x - s * 0.5f, spots[i].z - s * 0.4f, spots[i].x + s * 0.5f, spots[i].z + s * 0.4f);
            }
            for (int i = 0; i < 26; i++)
            {
                var at = V(4 + (float)rng.NextDouble() * (W - 8), 0, 24 + (float)rng.NextDouble() * 20);
                if (Mathf.Abs(at.x - 60) < 5) continue;
                if (Theme == 1) Catalog.Spawn(root, new[] { "Pine_" + (1 + i % 5) }, O + at, i * 33, Vector3.one * (0.5f + (i % 3) * 0.15f), true, "Young spruce");
                else if (Theme == 2) Catalog.Spawn(root, new[] { i % 3 == 0 ? "Fern_1" : i % 3 == 1 ? "Plant_1" : "Bush_Common" }, O + at, i * 33, Vector3.one * (1.1f + (i % 3) * 0.3f), true, "Undergrowth");
                else Catalog.Spawn(root, new[] { i % 2 == 0 ? "Bush_Common" : "Plant_7" }, O + at, i * 33, V(0.9f, 0.5f, 0.9f), true, "Scrub");
            }
            // Snow and jungle: a forest all round outside the edges, so the ridges read as hills.
            if (Theme != 0)
                for (int i = 0; i < 90; i++)
                {
                    float t = i / 90f * Mathf.PI * 2, ring = 12 + (float)rng.NextDouble() * 40;
                    var at = V(W / 2 + Mathf.Cos(t) * (W / 2 + ring), 0, D / 2 + Mathf.Sin(t) * (D / 2 + ring));
                    string name = Theme == 1 ? "Pine_" + (1 + i % 5) : i % 3 == 0 ? "CommonTree_" + (1 + i % 5) : i % 3 == 1 ? "TwistedTree_" + (i % 2 == 0 ? 1 : 3) : "CommonTree_" + (1 + (i + 2) % 5);
                    Catalog.Spawn(root, new[] { name }, O + at, i * 61, Vector3.one * (Theme == 1 ? 2.2f : 2.6f) * (0.8f + (float)rng.NextDouble() * 0.5f), true, Theme == 1 ? "Spruce" : "Jungle tree");
                }
        }

        // ---------- FOB Anvil ----------

        void Fob()
        {
            // HESCO barrier walls round x 40..80, z 3..22, the gate in the north wall at x 58..62.
            for (float x = 40; x < 80; x += 1.1f)
            {
                Hesco(V(x + 0.55f, 0, 3.0f));
                if (x > 57.4f && x < 62.2f) continue;
                Hesco(V(x + 0.55f, 0, 22.2f));
            }
            for (float z = 3; z < 22.5f; z += 1.1f) { Hesco(V(40.0f, 0, z + 0.55f)); Hesco(V(80.2f, 0, z + 0.55f)); }
            Solid(40, 2.4f, 80.8f, 3.6f); Solid(39.4f, 3, 40.6f, 22.8f); Solid(79.6f, 2.4f, 80.8f, 22.8f);
            Solid(39.4f, 21.6f, 57.4f, 22.8f); Solid(62.6f, 21.8f, 80.8f, 22.8f);
            FobGate = P(60, 0, 23.5f);
            // The gate: a pole barrier and a sandbag guard post.
            Shapes.Box(root, P(57.2f, 1.6f, 22.2f), V(0.3f, 3.2f, 0.3f), steelM, "Gate post");
            Shapes.Box(root, P(62.8f, 1.6f, 22.2f), V(0.3f, 3.2f, 0.3f), steelM, "Gate post");
            var bar = Shapes.Box(root, P(60, 1.1f, 22.2f), V(5.4f, 0.12f, 0.12f), Shapes.Mat(Shapes.Hex("#C9362B"), 0.4f), "Gate bar");
            bar.transform.localRotation = Quaternion.Euler(0, 0, 62);
            bar.transform.position = P(57.6f, 3.2f, 22.2f);
            Town.Sign(P(60, 3.6f, 22.0f), 180, BaseName.ToUpper(), "#3E4A2E", 4.4f, 0.7f, root);
            Sandbags(V(54.6f, 0, 24.6f), 4, 0);
            Sandbags(V(65.4f, 0, 24.6f), 4, 0);

            // The helipad (bird lands here in later parts), concrete with a big H.
            var pad = Shapes.Cylinder(root, P(48, 0.03f, 12), V(9, 0.03f, 9), Look.Concrete(0.4f), "Helipad");
            Shapes.Box(root, P(46.4f, 0.07f, 12), V(0.6f, 0.02f, 4.2f), Shapes.Mat(Color.white, 0.2f), "H");
            Shapes.Box(root, P(49.6f, 0.07f, 12), V(0.6f, 0.02f, 4.2f), Shapes.Mat(Color.white, 0.2f), "H");
            Shapes.Box(root, P(48, 0.07f, 12), V(3.2f, 0.02f, 0.6f), Shapes.Mat(Color.white, 0.2f), "H");
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 * Mathf.Deg2Rad;
                Shapes.Box(root, P(48 + Mathf.Cos(a) * 4.7f, 0.12f, 12 + Mathf.Sin(a) * 4.7f), V(0.3f, 0.18f, 0.3f), Shapes.Glow(Shapes.Hex("#FFC65A")), "Pad light");
            }

            // Tents: the command tent (briefings), two sleeping tents, the aid station.
            Tent(V(70, 0, 16), 9, 5.5f, canvasM, "Command tent");
            Tent(V(70, 0, 8), 9, 5.5f, canvasM, "Squad tent");
            Tent(V(56, 0, 7), 7, 5, tanCanvasM, "Aid station");
            Shapes.Box(root, P(56, 2.2f, 4.48f), V(1.2f, 1.2f, 0.04f), Shapes.Mat(Color.white, 0.2f), "Aid sign");
            Shapes.Box(root, P(56, 2.2f, 4.45f), V(0.9f, 0.25f, 0.04f), Shapes.Mat(Shapes.Hex("#C9362B"), 0.3f), "Cross");
            Shapes.Box(root, P(56, 2.2f, 4.45f), V(0.25f, 0.9f, 0.04f), Shapes.Mat(Shapes.Hex("#C9362B"), 0.3f), "Cross");
            // Map table, radios and folding chairs outside the command tent.
            var table = Group("Map table", V(64.4f, 0, 15.2f));
            Shapes.Box(table.transform, V(0, 0.82f, 0), V(2.2f, 0.06f, 1.2f), woodM, "Top");
            foreach (var dx in new[] { -1f, 1f }) foreach (var dz in new[] { -0.5f, 0.5f }) Shapes.Box(table.transform, V(dx, 0.4f, dz), V(0.06f, 0.8f, 0.06f), steelM, "Leg");
            Shapes.Box(table.transform, V(0, 0.86f, 0), V(1.9f, 0.01f, 1.0f), Shapes.Mat(Shapes.Hex("#E3D7B5"), 0.1f), "Map");
            Shapes.Box(table.transform, V(-0.4f, 0.87f, 0.1f), V(0.6f, 0.01f, 0.04f), Shapes.Mat(Shapes.Hex("#C9362B"), 0.2f), "Route");
            Shapes.Box(table.transform, V(0.7f, 0.95f, -0.3f), V(0.3f, 0.2f, 0.18f), Shapes.Mat(Shapes.Hex("#3E4A2E"), 0.3f), "Radio");
            Solid(63.2f, 14.5f, 65.6f, 15.9f);
            Briefing = P(64.4f, 0, 13.9f);

            // A sandbagged machine-gun nest in the north-east corner, watching the road.
            Sandbags(V(76, 0, 19.6f), 5, 0); Sandbags(V(73.6f, 0, 18.2f), 3, 90);
            var mg = Arms.Make(root, Mathf.Max(0, System.Array.FindIndex(Arms.Guns, g => g.Key == "m60")));
            mg.transform.position = P(76, 1.25f, 19.9f); mg.transform.rotation = Quaternion.Euler(0, 0, 0);
            Shapes.Box(root, P(76, 0.95f, 19.6f), V(0.08f, 0.6f, 0.08f), steelM, "Tripod");

            // Flag, comms mast with blinking light, generator, water and ammo.
            Shapes.Cylinder(root, P(44, 4, 19), V(0.1f, 4, 0.1f), steelM, "Flagpole");
            var flag = Shapes.Box(root, P(44.8f, 7.4f, 19), V(1.5f, 0.9f, 0.03f), Shapes.Mat(Shapes.Hex("#3E4A2E"), 0.2f), "Flag");
            Shapes.Box(flag.transform, V(-0.2f, 0.15f, 0), V(0.2f, 0.2f, 1.4f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.6f), "Star");
            Shapes.Cylinder(root, P(78, 7, 5.5f), V(0.12f, 7, 0.12f), steelM, "Comms mast");
            MastLadder(78, 5.5f - 0.14f, 12, 0.42f);
            var blink = Shapes.Ball(root, P(78, 14.2f, 5.5f), 0.3f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Mast light");
            deployBlink = blink.GetComponent<Renderer>();
            var gen = Group("Generator", V(76.5f, 0, 11.5f));
            Shapes.RoundedBox(gen.transform, V(0, 0.65f, 0), V(1.4f, 1.3f, 2.4f), Shapes.Mat(Shapes.Hex("#5E6447"), 0.35f), "Generator", false, 0.06f);
            Shapes.Cylinder(gen.transform, V(0.4f, 1.55f, 0.8f), V(0.12f, 0.3f, 0.12f), steelM, "Exhaust");
            Solid(75.6f, 10.2f, 77.4f, 12.8f);
            for (int i = 0; i < 6; i++) Crate(V(44 + (i % 3) * 1.25f, 0, 6 + (i / 3) * 0.9f), i % 2 == 0, i);
            Solid(43.2f, 5.4f, 47.6f, 7.4f);
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, P(44.5f + i * 0.7f, 0.5f, 16.2f), V(0.55f, 0.5f, 0.55f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#3E4A2E" : "#5B6A3E"), 0.4f), "Water drum");
            Solid(44, 15.8f, 47, 16.6f);
            // Two trucks in desert tan.
            TruckSpot = P(66, 0, 21);
            ArmyTruck(V(52.5f, 0, 18.6f), 90);
            ArmyTruck(V(67.6f, 0, 2.0f + 2.6f), 270);
            // Floodlights for night ops.
            foreach (var p in new[] { V(42, 0, 21), V(78, 0, 21), V(42, 0, 4.4f), V(60, 0, 12) })
            {
                Shapes.Cylinder(root, O + p + Vector3.up * 3.5f, V(0.1f, 3.5f, 0.1f), steelM, "Light pole");
                Shapes.Box(root, O + p + V(0, 7.1f, 0), V(0.6f, 0.25f, 0.3f), Shapes.Glow(Shapes.Hex("#FFF1C9")), "Flood");
                var l = new GameObject("Flood light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p + V(0, 6.6f, 0);
                l.type = LightType.Point; l.range = 18; l.intensity = 1.5f; l.color = Shapes.Hex("#FFE7B8"); l.shadows = LightShadows.None;
                deployLights.Add(l);
            }
            FobSpawn = P(60, 0, 16.5f);
            AidStation = P(56, 0, 10.2f);
        }

        public Vector3 Briefing, AidStation;
        Renderer deployBlink;

        void Hesco(Vector3 at)
        {
            Shapes.Box(root, O + at + V(0, 0.68f, 0), V(1.08f, 1.36f, 1.08f), hescoM, "HESCO");
            Shapes.Box(root, O + at + V(0, 1.38f, 0), V(1.0f, 0.06f, 1.0f), sandM, "HESCO fill");
        }

        void Sandbags(Vector3 at, int n, float yaw)
        {
            var g = Group("Sandbags", at);
            g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < n; i++)
                {
                    var b = Shapes.RoundedBox(g.transform, V((i - (n - 1) / 2f) * 0.62f + (row % 2) * 0.3f, 0.14f + row * 0.26f, 0), V(0.6f, 0.26f, 0.38f), sackM, "Sandbag", false, 0.1f);
                    b.transform.localRotation = Quaternion.Euler(0, (i * 7 + row * 3) % 9 - 4, 0);
                }
            var c = O + at; float half = n * 0.31f - 0.05f;
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            for (float s = -half; s <= half; s += 0.5f) Grid.Block(HouseGrid.ToCell(c + dir * s));
        }

        void Crate(Vector3 at, bool ammo, int i)
        {
            var m = ammo ? Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.35f) : woodM;
            var c = Shapes.Box(root, O + at + V(0, 0.4f, 0), V(1.1f, 0.8f, 0.75f), m, ammo ? "Ammo crate" : "Crate");
            c.transform.rotation = Quaternion.Euler(0, (i * 13) % 11 - 5, 0);
            if (ammo) Shapes.Box(c.transform, V(0, 0.2f, -0.51f), V(0.6f, 0.2f, 0.02f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.3f), "Stencil");
            foreach (var dx in new[] { -0.45f, 0.45f }) Shapes.Box(c.transform, V(dx, 0, -0.5f), V(0.06f, 1, 0.04f), darkWoodM, "Batten");
        }

        void Tent(Vector3 at, float w, float d, Material m, string name)
        {
            var g = Group(name, at);
            float h = 2.2f, ridge = 3.3f;
            // Walls, a sloped roof from two panels, guy ropes and the door flap facing -z.
            Shapes.Box(g.transform, V(0, h / 2, d / 2), V(w, h, 0.06f), m, "Back");
            Shapes.Box(g.transform, V(-w / 2, h / 2, 0), V(0.06f, h, d), m, "Side");
            Shapes.Box(g.transform, V(w / 2, h / 2, 0), V(0.06f, h, d), m, "Side");
            Shapes.Box(g.transform, V(-w / 4 - 0.9f, h / 2, -d / 2), V(w / 2 - 1.8f, h, 0.06f), m, "Front");
            Shapes.Box(g.transform, V(w / 4 + 0.9f, h / 2, -d / 2), V(w / 2 - 1.8f, h, 0.06f), m, "Front");
            float slope = Mathf.Atan2(ridge - h, d / 2) * Mathf.Rad2Deg;
            float len = Mathf.Sqrt((ridge - h) * (ridge - h) + d * d / 4) + 0.3f;
            var r1 = Shapes.Box(g.transform, V(0, (ridge + h) / 2, -d / 4), V(w + 0.3f, 0.05f, len), m, "Roof");
            r1.transform.localRotation = Quaternion.Euler(-slope, 0, 0);
            var r2 = Shapes.Box(g.transform, V(0, (ridge + h) / 2, d / 4), V(w + 0.3f, 0.05f, len), m, "Roof");
            r2.transform.localRotation = Quaternion.Euler(slope, 0, 0);
            Shapes.Box(g.transform, V(0, ridge, 0), V(w + 0.4f, 0.08f, 0.08f), steelM, "Ridge pole");
            var flap = Shapes.Box(g.transform, V(1.0f, h / 2 + 0.4f, -d / 2 - 0.25f), V(1.6f, h - 0.6f, 0.04f), m, "Door flap");
            flap.transform.localRotation = Quaternion.Euler(0, -35, 0);
            foreach (var sx in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                {
                    var rope = Shapes.Box(g.transform, V(sx * (w / 2 + 0.6f), 1.1f, -d / 3 + i * d / 3), V(0.02f, 2.6f, 0.02f), Shapes.Mat(Shapes.Hex("#CFC3A2"), 0.1f), "Guy rope");
                    rope.transform.localRotation = Quaternion.Euler(0, 0, sx * 28);
                }
            // Inside: cots or a table, so it doesn't read as an empty box when you walk past the flap.
            for (int i = 0; i < 3; i++) Shapes.Box(g.transform, V(-w / 2 + 1.4f + i * 1.6f, 0.4f, d / 2 - 1.2f), V(0.8f, 0.12f, 1.9f), Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.25f), "Cot");
            var c = O + at;
            Solid(c.x - O.x - w / 2 - 0.2f, c.z - O.z - d / 2, c.x - O.x + w / 2 + 0.2f, c.z - O.z + d / 2 + 0.2f);
        }

        void ArmyTruck(Vector3 at, float yaw)
        {
            var h = new GameObject("Army truck").transform; h.SetParent(root, false);
            h.position = O + at; h.rotation = Quaternion.Euler(0, yaw, 0);
            var prefab = Catalog.Find("bl-hauler") ?? Catalog.Find("rgs-pickup");
            if (prefab != null)
            {
                var m = Object.Instantiate(prefab, h, false);
                BlenderCar.Dress(m, Shapes.Hex("#B49A6C"));
                Catalog.Fit(h, m.transform, V(2.4f, 0, 20f), true);
                ArmyKit.Tint(m, "#B49A6C", 0.75f);
            }
            // A canvas cover over the bed and a jerry can on the back.
            Shapes.RoundedBox(h, V(0, 1.62f, -1.75f), V(1.9f, 0.95f, 2.1f), tanCanvasM, "Bed cover");
            Shapes.Box(h, V(0.9f, 0.9f, -2.75f), V(0.2f, 0.45f, 0.3f), Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.3f), "Jerry can");
            Block(at, yaw, V(2.4f, 2, 5.4f));
        }

        // ---------- Saltwell town ----------

        void SaltwellTown()
        {
            // South side of the main street (z 48..64), north side (z 74..92), houses round the lane.
            // x, z, w, d, floors, tint, door side (0 street-facing south wall, 1 north wall), enterable
            var south = new (float x, float z, float w, float d, int f, int tint, bool enter)[]
            {
                (14, 50, 12, 11, 2, 0, true),     // the hostage house (west end)
                (28, 53, 9, 9, 1, 1, false),
                (39, 52, 8, 10, 2, 2, false),
                (66, 53, 9, 9, 1, 3, true),
                (77, 51, 10, 11, 2, 4, false),
                (89, 54, 8, 8, 1, 0, false),
                (99, 52, 10, 10, 2, 2, false),
            };
            foreach (var b in south) MudHouse(b.x, b.z, b.w, b.d, b.f, b.tint, 1, b.enter);
            var north = new (float x, float z, float w, float d, int f, int tint, bool enter)[]
            {
                (30, 75, 10, 9, 2, 3, false),
                (42, 75, 9, 10, 1, 4, true),
                (66, 75, 10, 9, 2, 1, false),
            };
            foreach (var b in north) MudHouse(b.x, b.z, b.w, b.d, b.f, b.tint, 0, b.enter);
            HostageRoom = P(20, 0, 56);
            HostageSpots.AddRange(new[] { P(12, 0, 64.2f), P(27, 0, 64.4f), P(21, 0, 46.6f), P(17, 0, 57), P(23, 0, 53) });

            // Market stalls along the street between x 36 and 64, both sides.
            int k = 0;
            for (float x = 36; x < 64; x += 4.2f)
            {
                if (Mathf.Abs(x - 60) < 3) continue;
                Stall(V(x, 0, 64.0f), 0, k++);
                Stall(V(x + 2.1f, 0, 74.2f), 180, k++);
            }
            Market = P(50, 0, 69);

            // Wires between the houses across the street, a water tower and palms.
            var wire = Shapes.Mat(Shapes.Hex("#222222"), 0.3f);
            foreach (var x in new[] { 22f, 44f, 71f, 94f })
            {
                Shapes.Cylinder(root, P(x, 3.6f, 64.4f), V(0.12f, 3.6f, 0.12f), darkWoodM, "Pole");
                Shapes.Cylinder(root, P(x, 3.6f, 73.6f), V(0.12f, 3.6f, 0.12f), darkWoodM, "Pole");
                var w = Shapes.Box(root, P(x, 6.8f, 69), V(0.03f, 0.03f, 9.2f), wire, "Wire");
                Grid.Block(HouseGrid.ToCell(P(x, 0, 64.4f))); Grid.Block(HouseGrid.ToCell(P(x, 0, 73.6f)));
            }
            for (int i = 0; i < 3; i++) Shapes.Box(root, P(33 + i * 22, 6.9f, 64.4f), V(22, 0.03f, 0.03f), wire, "Wire");
            WaterTower(V(54, 0, 88));
            foreach (var p in new[] { V(10, 0, 70), V(110, 0, 70), V(53, 0, 46), V(26, 0, 95), V(64, 0, 46), V(85, 0, 70) }) Palm(p);

            // People out shopping (missions add them; these are the spots).
            for (int i = 0; i < 10; i++) CivSpots.Add(P(37 + i * 2.6f, 0, i % 2 == 0 ? 66.2f : 71.6f));

            // Red Talon ambush spots round the market, and roofs they shoot from.
            TalonSpots.AddRange(new[] { P(48, 0, 72.6f), P(56, 0, 66), P(38, 0, 72), P(63, 0, 71), P(46, 0, 47), P(70, 0, 66.2f), P(31, 0, 66) });
            // Pitched roofs in the snow and the jungle: the shooters stay in the alleys instead.
            if (Theme == 0) RoofSpots.AddRange(new[] { P(43, 6.4f, 57), P(81, 6.4f, 56), P(35, 6.4f, 79), P(71, 6.4f, 79) });
            else RoofSpots.AddRange(new[] { P(46, 0, 47), P(70, 0, 66.2f), P(31, 0, 66), P(63, 0, 71) });

            // The patrol: out of the gate, up the road, along the market and back.
            PatrolPath.AddRange(new[] { P(60, 0, 30), P(60, 0, 44), P(60, 0, 62), P(46, 0, 69), P(30, 0, 69), P(60, 0, 69), P(84, 0, 69) });
            // Hold the line: they come in from the dunes to the west and east, and down the road.
            WaveSpots.AddRange(new[] { P(10, 0, 30), P(12, 0, 40), P(112, 0, 30), P(108, 0, 40), P(55, 0, 46), P(66, 0, 46), P(24, 0, 24), P(98, 0, 24) });
            RidgeTop = P(60, 0, 26);
        }

        /// A flat-roofed mud-brick house: thick plastered walls with a plinth and a band at the
        /// top, deep windows with wooden shutters and iron bars, a wooden door with a lintel, a
        /// parapet round the roof, and roof clutter (tank, dish, laundry). Walls are solid on
        /// the grid; an enterable house has a real doorway and an open floor inside.
        void MudHouse(float x, float z, float w, float d, int floors, int tint, int doorSide, bool enter)
        {
            var g = Group("House", V(x, 0, z)).transform;
            var wall = mudM[tint % mudM.Length];
            var trim = mudM[(tint + 2) % mudM.Length];
            float h = floors * 3.1f;
            const float t = 0.4f;
            float doorX = w / 2 + (tint % 3 - 1) * 1.6f;
            float doorZ = doorSide == 0 ? 0 : d;
            // Side walls and the back wall whole.
            Shapes.Box(g, V(t / 2, h / 2, d / 2), V(t, h, d), wall, "Wall");
            Shapes.Box(g, V(w - t / 2, h / 2, d / 2), V(t, h, d), wall, "Wall");
            float backZ = doorSide == 0 ? d - t / 2 : t / 2;
            Shapes.Box(g, V(w / 2, h / 2, backZ), V(w, h, t), wall, "Wall");
            // The door wall: two pieces and a lintel over the doorway.
            float fz = doorSide == 0 ? t / 2 : d - t / 2;
            float dw = 1.3f, dh = 2.25f;
            Shapes.Box(g, V((doorX - dw / 2) / 2, h / 2, fz), V(doorX - dw / 2, h, t), wall, "Wall");
            Shapes.Box(g, V((doorX + dw / 2 + w) / 2, h / 2, fz), V(w - doorX - dw / 2, h, t), wall, "Wall");
            Shapes.Box(g, V(doorX, (h + dh) / 2, fz), V(dw, h - dh, t), wall, "Wall");
            float outZ = doorSide == 0 ? -0.04f : d + 0.04f;
            float outDir = doorSide == 0 ? -1 : 1;
            Shapes.Box(g, V(doorX, dh + 0.12f, fz + outDir * 0.24f), V(dw + 0.5f, 0.22f, 0.12f), darkWoodM, "Lintel");
            if (!enter)
            {
                var door = Shapes.Box(g, V(doorX, dh / 2, fz + outDir * 0.05f), V(dw - 0.1f, dh, 0.08f), (tint % 2 == 0) ? woodM : Shapes.Mat(Shapes.Hex(tint % 3 == 0 ? "#2F5E7A" : "#6E3A2A"), 0.3f), "Door");
                for (int i = 0; i < 3; i++) Shapes.Box(door.transform, V(0, -0.3f + i * 0.3f, -0.6f), V(0.9f, 0.06f, 0.4f), darkWoodM, "Plank band");
            }
            else
            {
                // A curtain half drawn in the open doorway.
                var cur = Shapes.Box(g, V(doorX - 0.4f, dh / 2 + 0.1f, fz + outDir * 0.1f), V(0.5f, dh - 0.2f, 0.02f), tint % 2 == 0 ? rugM1 : rugM2, "Curtain");
                cur.transform.localRotation = Quaternion.Euler(0, 0, 3);
            }
            // Plinth and top band, all round.
            foreach (var side in new[] { 0, 1, 2, 3 })
            {
                bool alongX = side < 2;
                float len = alongX ? w + 0.1f : d + 0.1f;
                var c = side == 0 ? V(w / 2, 0, -0.03f) : side == 1 ? V(w / 2, 0, d + 0.03f) : side == 2 ? V(-0.03f, 0, d / 2) : V(w + 0.03f, 0, d / 2);
                var sz = alongX ? V(len, 0.5f, 0.06f) : V(0.06f, 0.5f, len);
                Shapes.Box(g, c + V(0, 0.25f, 0), sz, trim, "Plinth");
                Shapes.Box(g, c + V(0, h - 0.18f, 0), alongX ? V(len, 0.16f, 0.1f) : V(0.1f, 0.16f, len), trim, "Band");
                if (floors > 1) Shapes.Box(g, c + V(0, 3.1f, 0), alongX ? V(len, 0.1f, 0.08f) : V(0.08f, 0.1f, len), trim, "Floor band");
            }
            // Windows on the street wall and the sides: deep dark openings with shutters and bars.
            for (int f = 0; f < floors; f++)
            {
                float wy = 1.55f + f * 3.1f;
                for (float wx = 1.4f; wx < w - 1; wx += 2.8f)
                {
                    if (f == 0 && Mathf.Abs(wx - doorX) < 1.5f) continue;
                    MudWindow(g, V(wx, wy, doorSide == 0 ? -0.02f : d + 0.02f), doorSide == 0 ? 0 : 180, tint + (int)wx + f);
                }
                if (d > 7) { MudWindow(g, V(-0.02f, wy, d / 2), 90, tint + f); MudWindow(g, V(w + 0.02f, wy, d / 2), 270, tint + f + 1); }
            }
            if (Theme != 0) { PitchedRoof(g, w, d, h, wall, x, z); goto Street; }
            // The roof: slab, parapet, drain spouts and clutter.
            Shapes.Box(g, V(w / 2, h + 0.06f, d / 2), V(w, 0.12f, d), trim, "Roof");
            foreach (var p in new[] { (V(w / 2, h + 0.4f, 0.12f), V(w, 0.7f, 0.24f)), (V(w / 2, h + 0.4f, d - 0.12f), V(w, 0.7f, 0.24f)), (V(0.12f, h + 0.4f, d / 2), V(0.24f, 0.7f, d)), (V(w - 0.12f, h + 0.4f, d / 2), V(0.24f, 0.7f, d)) })
                Shapes.Box(g, p.Item1, p.Item2, wall, "Parapet");
            for (float sx = 2; sx < w; sx += 4)
                Shapes.Box(g, V(sx, h - 0.15f, doorSide == 0 ? -0.35f : d + 0.35f), V(0.14f, 0.14f, 0.7f), darkWoodM, "Spout");
            int clutter = (int)(x * 3 + z) % 4;
            if (clutter != 1)
            {
                Shapes.Cylinder(g, V(w * 0.7f, h + 1.0f, d * 0.6f), V(1.1f, 0.6f, 1.1f), Shapes.Mat(Shapes.Hex(clutter == 0 ? "#2E2E30" : "#C9C9C4"), 0.5f), "Water tank");
                for (int i = 0; i < 3; i++) Shapes.Box(g, V(w * 0.7f - 0.4f + i * 0.4f, h + 0.25f, d * 0.6f), V(0.08f, 0.4f, 1.1f), steelM, "Tank stand");
            }
            if (clutter != 2)
            {
                var dish = Shapes.Cylinder(g, V(w * 0.25f, h + 0.9f, d * 0.35f), V(0.8f, 0.04f, 0.8f), Shapes.Mat(Shapes.Hex("#E6E4DE"), 0.4f), "Dish");
                dish.transform.localRotation = Quaternion.Euler(55, (x * 31) % 360, 0);
                Shapes.Box(g, V(w * 0.25f, h + 0.4f, d * 0.35f), V(0.06f, 0.6f, 0.06f), steelM, "Dish post");
            }
            if (clutter == 1 || clutter == 3)
            {
                var line = Shapes.Box(g, V(w / 2, h + 1.4f, d * 0.75f), V(w - 2, 0.02f, 0.02f), Shapes.Mat(Shapes.Hex("#DDDDDD"), 0.1f), "Laundry line");
                string[] cloth = { "#C9362B", "#F2F0E8", "#2F5E7A", "#E6A43A", "#5B8C5A" };
                for (int i = 0; i < 5; i++) Shapes.Box(g, V(1.6f + i * (w - 3) / 5, h + 1.05f, d * 0.75f), V(0.6f, 0.7f, 0.02f), Shapes.Mat(Shapes.Hex(cloth[(i + clutter) % 5]), 0.1f), "Laundry");
                foreach (var lx in new[] { 1f, w - 1 }) Shapes.Box(g, V(lx, h + 0.75f, d * 0.75f), V(0.05f, 1.3f, 0.05f), steelM, "Line post");
            }
            Street:
            // An awning and a bench by the door on the street side, an AC box, a hanging lamp.
            var awn = Shapes.Box(g, V(doorX, dh + 0.55f, doorSide == 0 ? -0.6f : d + 0.6f), V(2.6f, 0.05f, 1.2f), tint % 2 == 0 ? rugM2 : rugM3, "Awning");
            awn.transform.localRotation = Quaternion.Euler(doorSide == 0 ? -14 : 14, 0, 0);
            if (Theme == 0) Shapes.RoundedBox(g, V(w - 1.4f, 2.2f, doorSide == 0 ? -0.3f : d + 0.3f), V(0.8f, 0.5f, 0.5f), Shapes.Mat(Shapes.Hex("#D8D6CF"), 0.3f), "AC unit", false, 0.04f);
            else if (Theme == 1) { Shapes.Box(g, V(w - 1.2f, 0.5f, doorSide == 0 ? -0.5f : d + 0.5f), V(1.6f, 1.0f, 0.5f), woodM, "Woodpile"); for (int i = 0; i < 4; i++) Shapes.Cylinder(g, V(w - 1.8f + i * 0.4f, 1.1f, doorSide == 0 ? -0.5f : d + 0.5f), V(0.18f, 0.25f, 0.18f), darkWoodM, "Log"); }
            else { Shapes.Cylinder(g, V(w - 1.2f, 0.5f, doorSide == 0 ? -0.6f : d + 0.6f), V(0.9f, 0.5f, 0.9f), Shapes.Mat(Shapes.Hex("#3E5A6E"), 0.4f), "Rain barrel"); }
            var lamp = Shapes.Ball(g, V(doorX + 1.0f, dh + 0.1f, doorSide == 0 ? -0.3f : d + 0.3f), 0.22f, Shapes.Glow(Shapes.Hex("#FFD58A")), "Door lamp");
            deployLamps.Add(lamp.GetComponent<Renderer>());

            // On the grid: walls solid. A closed house is solid all through.
            if (!enter) Solid(x - 0.2f, z - 0.2f, x + w + 0.2f, z + d + 0.2f);
            else
            {
                Solid(x - 0.2f, z - 0.2f, x + 0.6f, z + d + 0.2f);
                Solid(x + w - 0.6f, z - 0.2f, x + w + 0.2f, z + d + 0.2f);
                float bz = doorSide == 0 ? z + d - 0.6f : z - 0.2f;
                Solid(x, bz, x + w, bz + 0.8f);
                float wz = doorSide == 0 ? z - 0.2f : z + d - 0.6f;
                Solid(x, wz, x + doorX - dw / 2, wz + 0.8f);
                Solid(x + doorX + dw / 2, wz, x + w, wz + 0.8f);
                // Inside: an upper floor slab, rugs, cushions, a table, a cupboard and a lamp.
                if (floors > 1) Shapes.Box(g, V(w / 2, 3.05f, d / 2), V(w - 0.8f, 0.14f, d - 0.8f), trim, "Upper floor");
                Shapes.Box(g, V(w / 2, 0.02f, d / 2), V(w * 0.55f, 0.02f, d * 0.5f), rugM1, "Rug");
                Shapes.Box(g, V(w / 2 - 0.6f, 0.03f, d / 2 + 0.4f), V(w * 0.3f, 0.02f, d * 0.25f), rugM3, "Rug");
                for (int i = 0; i < 4; i++) Shapes.RoundedBox(g, V(0.9f, 0.2f, 1.2f + i * 1.3f), V(0.7f, 0.35f, 1.1f), i % 2 == 0 ? rugM2 : rugM1, "Cushion", false, 0.12f);
                Shapes.Box(g, V(w / 2, 0.3f, d / 2), V(1.4f, 0.06f, 0.9f), darkWoodM, "Low table");
                Shapes.Cylinder(g, V(w / 2 + 0.3f, 0.42f, d / 2), V(0.12f, 0.1f, 0.12f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.7f), "Teapot");
                Shapes.Box(g, V(w - 1.0f, 1.0f, doorSide == 0 ? d - 0.9f : 0.9f), V(1.2f, 2.0f, 0.5f), darkWoodM, "Cupboard");
                Solid(x + w - 1.7f, doorSide == 0 ? z + d - 1.3f : z + 0.5f, x + w - 0.4f, doorSide == 0 ? z + d - 0.5f : z + 1.3f);
                var hang = Shapes.Ball(g, V(w / 2, 2.6f, d / 2), 0.25f, Shapes.Glow(Shapes.Hex("#FFD58A")), "Hanging lamp");
                deployLamps.Add(hang.GetComponent<Renderer>());
                var l = new GameObject("Room light").AddComponent<Light>();
                l.transform.SetParent(g, false); l.transform.localPosition = V(w / 2, 2.4f, d / 2);
                l.type = LightType.Point; l.range = 7; l.intensity = 0.8f; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
                deployLights.Add(l);
            }
        }

        readonly List<Renderer> deployLamps = new List<Renderer>();

        /// Snow and jungle houses: a steep gable roof with deep eaves, gable ends in the wall
        /// material, and a chimney with snow on it, or a thick thatch with a ridge cap.
        void PitchedRoof(Transform g, float w, float d, float h, Material wall, float x, float z)
        {
            bool snow = Theme == 1;
            float a = snow ? 32 : 40, over = snow ? 0.6f : 1.0f;
            float hd = d / 2 + over, len = hd / Mathf.Cos(a * Mathf.Deg2Rad), rise = Mathf.Tan(a * Mathf.Deg2Rad) * (d / 2);
            var roofM = snow ? Surf.Get("shingle", (int)(x + z) % 2 == 0 ? "#4A3A30" : "#3A3E44", 0.8f) : Surf.Get("weave", (int)(x + z) % 2 == 0 ? "#9C8350" : "#8A7444", 0.6f);
            var snowM = Surf.Get("snow", "#F2F5F7", 0.5f);
            Shapes.Box(g, V(w / 2, h + 0.06f, d / 2), V(w, 0.12f, d), wall, "Ceiling");
            foreach (int s in new[] { -1, 1 })
            {
                var panel = Shapes.Box(g, V(w / 2, h + rise / 2 - over * Mathf.Tan(a * Mathf.Deg2Rad) / 2 + 0.1f, d / 2 + s * (hd - over) / 2 + s * over / 2), V(w + over * 1.4f, snow ? 0.18f : 0.45f, len), roofM, "Roof");
                panel.transform.localRotation = Quaternion.Euler(s * a, 0, 0);
                if (snow)
                {
                    var cap = Shapes.Box(panel.transform, V(0, 0.75f, 0), V(0.98f, 0.9f, 0.96f), snowM, "Snow on the roof");
                    cap.transform.localScale = new Vector3(0.98f, 0.9f, 0.96f);
                }
            }
            if (!snow) Shapes.Box(g, V(w / 2, h + rise + 0.15f, d / 2), V(w + over * 1.4f, 0.35f, 0.7f), roofM, "Ridge cap");
            // Gable ends: steps of wall up to the ridge.
            for (int i = 0; i < 4; i++)
            {
                float t = (i + 0.5f) / 4, yy = h + rise * t, wd = d * (1 - t) + 0.05f;
                foreach (var gx in new[] { 0.2f, w - 0.2f }) Shapes.Box(g, V(gx, yy, d / 2), V(0.4f, rise / 4 + 0.02f, wd), wall, "Gable");
            }
            if (snow)
            {
                Shapes.Box(g, V(w * 0.72f, h + rise * 0.8f, d * 0.62f), V(0.8f, rise * 0.9f + 1, 0.8f), Surf.Get("brick", "#7A5A4A", 0.8f), "Chimney");
                Shapes.Box(g, V(w * 0.72f, h + rise * 1.27f + 0.5f, d * 0.62f), V(0.9f, 0.14f, 0.9f), snowM, "Chimney snow");
                // Icicles along the eaves on the street side.
                for (float ix = 0.6f; ix < w; ix += 0.7f) Shapes.Box(g, V(ix, h - 0.25f - (ix * 7 % 3) * 0.08f, -over + 0.1f), V(0.05f, 0.35f + (ix * 7 % 3) * 0.1f, 0.05f), Shapes.Mat(Shapes.Hex("#DDEFFA"), 0.9f), "Icicle");
            }
        }

        void MudWindow(Transform g, Vector3 at, float yaw, int seed)
        {
            var w = new GameObject("Window").transform; w.SetParent(g, false);
            w.localPosition = at; w.localRotation = Quaternion.Euler(0, yaw, 0);
            Shapes.Box(w, V(0, 0, 0.05f), V(0.9f, 1.15f, 0.12f), dGlassM, "Opening");
            Shapes.Box(w, V(0, -0.64f, -0.06f), V(1.15f, 0.1f, 0.18f), darkWoodM, "Sill");
            Shapes.Box(w, V(0, 0.64f, -0.04f), V(1.1f, 0.12f, 0.14f), darkWoodM, "Lintel");
            for (int i = 0; i < 4; i++) Shapes.Box(w, V(-0.33f + i * 0.22f, 0, -0.02f), V(0.03f, 1.1f, 0.03f), steelM, "Bar");
            bool open = seed % 3 != 0;
            var shutterM = seed % 4 == 0 ? Shapes.Mat(Shapes.Hex("#2F5E7A"), 0.3f) : seed % 4 == 1 ? Shapes.Mat(Shapes.Hex("#5B6A3E"), 0.3f) : woodM;
            foreach (var s in new[] { -1, 1 })
            {
                var sh = Shapes.Box(w, V(s * (open ? 0.78f : 0.24f), 0, open ? -0.12f : -0.05f), V(0.46f, 1.12f, 0.04f), shutterM, "Shutter");
                if (open) sh.transform.localRotation = Quaternion.Euler(0, s * 18, 0);
            }
        }

        void Stall(Vector3 at, float yaw, int k)
        {
            var g = Group("Stall", at);
            g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var t = g.transform;
            string[] tops = { "#8E2F2A", "#2F4E7A", "#C9A227", "#4E6B3A", "#E3D7B5", "#7A3E6E" };
            var cover = Surf.Get("weave", tops[k % tops.Length], 1.2f);
            foreach (var px in new[] { -1.4f, 1.4f }) foreach (var pz in new[] { -0.9f, 0.9f })
                    Shapes.Box(t, V(px, 1.15f, pz), V(0.07f, 2.3f + (pz < 0 ? 0.3f : 0), 0.07f), darkWoodM, "Pole");
            var roof = Shapes.Box(t, V(0, 2.4f, 0), V(3.2f, 0.04f, 2.3f), cover, "Cover");
            roof.transform.localRotation = Quaternion.Euler(-8, 0, 0);
            Shapes.Box(t, V(0, 0.8f, -0.4f), V(2.8f, 0.08f, 1.0f), woodM, "Counter");
            Shapes.Box(t, V(0, 0.4f, -0.4f), V(2.8f, 0.8f, 0.04f), cover, "Skirt");
            // Goods: fruit in crates, sacks of grain, hanging rugs or pots, depending on the stall.
            string[] fruit = { "#E35A2B", "#F2C14E", "#6FAF3E", "#B3262A", "#E8A13A" };
            int kind = k % 4;
            if (kind == 0 || kind == 2)
                for (int i = 0; i < 4; i++)
                {
                    var crate = Shapes.Box(t, V(-1.05f + i * 0.7f, 0.92f, -0.4f), V(0.6f, 0.16f, 0.45f), woodM, "Crate");
                    var fm = Shapes.Mat(Shapes.Hex(fruit[(i + k) % fruit.Length]), 0.35f);
                    for (int j = 0; j < 6; j++) Shapes.Ball(t, V(-1.25f + i * 0.7f + (j % 3) * 0.17f, 1.06f, -0.52f + (j / 3) * 0.2f), 0.15f, fm, "Fruit");
                }
            if (kind == 1)
                for (int i = 0; i < 4; i++) Shapes.RoundedBox(t, V(-1.0f + i * 0.66f, 1.08f, -0.4f), V(0.5f, 0.5f, 0.42f), sackM, "Sack", false, 0.14f);
            if (kind == 3)
            {
                foreach (var (dx, m) in new[] { (-0.9f, rugM1), (0f, rugM2), (0.9f, rugM3) })
                    Shapes.Box(t, V(dx, 1.7f, 0.9f), V(0.8f, 1.2f, 0.03f), m, "Hanging rug");
                for (int i = 0; i < 5; i++) Shapes.Cylinder(t, V(-1.1f + i * 0.55f, 1.0f, -0.4f), V(0.3f, 0.14f, 0.3f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#B0643A" : "#C9A227"), 0.5f), "Pot");
            }
            // Only the counter is in the way: you can stand under the awning in front of it.
            Block(at + g.transform.rotation * V(0, 0, -0.4f), yaw, V(2.8f, 1, 1.0f));
        }

        void WaterTower(Vector3 at)
        {
            var g = Group("Water tower", at).transform;
            foreach (var dx in new[] { -1.4f, 1.4f }) foreach (var dz in new[] { -1.4f, 1.4f })
                    Shapes.Box(g, V(dx, 4, dz), V(0.16f, 8, 0.16f), steelM, "Leg");
            for (int i = 1; i < 4; i++) { Shapes.Box(g, V(0, i * 2, 1.4f), V(2.9f, 0.06f, 0.06f), steelM, "Brace"); Shapes.Box(g, V(0, i * 2, -1.4f), V(2.9f, 0.06f, 0.06f), steelM, "Brace"); }
            Shapes.Cylinder(g, V(0, 9.4f, 0), V(3.6f, 1.4f, 3.6f), Shapes.Mat(Shapes.Hex("#8C9AA0"), 0.5f), "Tank");
            Shapes.Cylinder(g, V(0, 10.9f, 0), V(3.8f, 0.12f, 3.8f), steelM, "Lid");
            foreach (var dx in new[] { -1.4f, 1.4f }) foreach (var dz in new[] { -1.4f, 1.4f }) Grid.Block(HouseGrid.ToCell(O + at + V(dx, 0, dz)));      // you can walk under the tank
        }

        void Palm(Vector3 at)
        {
            if (Theme == 1 || (Theme == 2 && (int)(at.x + at.z) % 2 == 0))
            {
                Catalog.Spawn(root, new[] { Theme == 1 ? "Pine_" + (1 + (int)(at.x + at.z) % 5) : "CommonTree_" + (1 + (int)at.x % 5) }, O + at, at.x * 41 % 360, Vector3.one * (Theme == 1 ? 1.6f : 1.8f), true, Theme == 1 ? "Spruce" : "Tree");
                Grid.Block(HouseGrid.ToCell(O + at));
                return;
            }
            var prefab = Resources.Load<GameObject>("Packs/Malibu/palm" + ((int)(at.x + at.z) % 3));
            if (prefab != null)
            {
                var holder = new GameObject("Palm").transform; holder.SetParent(root, false);
                holder.position = O + at; holder.rotation = Quaternion.Euler(0, at.x * 41 % 360, 0);
                Object.Instantiate(prefab, holder, false);
                HouseMat.Dress(holder.gameObject, null);
                holder.localScale = Vector3.one * 0.85f;
            }
            Grid.Block(HouseGrid.ToCell(O + at));
        }

        // ---------- The Red Talon compound ----------

        void CompoundNE()
        {
            // Walls x 80..106, z 76..96, a steel gate on the south wall at x 92..95.
            var wall = mudM[3];
            float x0 = 80, x1 = 106, z0 = 76, z1 = 96, wh = 3.0f;
            Shapes.Box(root, P((x0 + x1) / 2, wh / 2, z1), V(x1 - x0, wh, 0.6f), wall, "Compound wall");
            Shapes.Box(root, P(x0, wh / 2, (z0 + z1) / 2), V(0.6f, wh, z1 - z0), wall, "Compound wall");
            Shapes.Box(root, P(x1, wh / 2, (z0 + z1) / 2), V(0.6f, wh, z1 - z0), wall, "Compound wall");
            Shapes.Box(root, P((x0 + 92) / 2, wh / 2, z0), V(92 - x0, wh, 0.6f), wall, "Compound wall");
            Shapes.Box(root, P((95 + x1) / 2, wh / 2, z0), V(x1 - 95, wh, 0.6f), wall, "Compound wall");
            for (float x = x0; x <= x1; x += 2.2f) Shapes.Box(root, P(x, wh + 0.2f, z0), V(0.08f, 0.4f, 0.7f), steelM, "Spike");
            var gate = Shapes.Box(root, P(92.2f, 1.4f, z0 - 0.8f), V(0.1f, 2.8f, 3.0f), Shapes.Mat(Shapes.Hex("#3A3F44"), 0.5f), "Gate leaf");
            gate.transform.localRotation = Quaternion.Euler(0, 60, 0);
            Solid(x0 - 0.3f, z1 - 0.3f, x1 + 0.3f, z1 + 0.3f);
            Solid(x0 - 0.3f, z0, x0 + 0.3f, z1);
            Solid(x1 - 0.3f, z0, x1 + 0.3f, z1);
            Solid(x0, z0 - 0.3f, 92, z0 + 0.3f);
            Solid(95, z0 - 0.3f, x1, z0 + 0.3f);
            CompoundGate = P(93.5f, 0, 74);
            // Red Talon graffiti, a red banner and their burned-out pickup.
            Shapes.Box(root, P(86, 1.8f, z0 - 0.32f), V(3.2f, 0.9f, 0.02f), Shapes.Mat(Shapes.Hex("#8C1F1A"), 0.2f), "Talon mark");
            Shapes.Box(root, P(100, 2.0f, z0 - 0.32f), V(2.0f, 1.2f, 0.02f), Shapes.Mat(Shapes.Hex("#8C1F1A"), 0.2f), "Talon banner");
            // Inside: two houses, a sandbag nest, the weapons cache in a shed.
            MudHouse(83, 86, 9, 8, 2, 1, 0, false);
            MudHouse(96, 85, 8, 9, 1, 4, 0, true);
            Sandbags(V(88, 0, 80.6f), 4, 0);
            Sandbags(V(101, 0, 80.2f), 3, 0);
            var shed = Group("Weapons cache", V(90, 0, 92)).transform;
            Shapes.Box(shed, V(0, 1.2f, 0.8f), V(4.2f, 2.4f, 0.12f), Surf.Get("corrugated", "#7A6A55"), "Shed back");
            var roofS = Shapes.Box(shed, V(0, 2.5f, 0), V(4.4f, 0.06f, 2.2f), Surf.Get("corrugated", "#8A7A62"), "Shed roof");
            roofS.transform.localRotation = Quaternion.Euler(6, 0, 0);
            foreach (var dx in new[] { -2f, 2f }) Shapes.Box(shed, V(dx, 1.2f, 0), V(0.1f, 2.4f, 1.8f), Surf.Get("corrugated", "#7A6A55"), "Shed side");
            for (int i = 0; i < 5; i++)
            {
                var c = Shapes.Box(shed, V(-1.2f + (i % 3) * 1.1f, 0.3f + (i / 3) * 0.6f, 0.1f), V(0.95f, 0.55f, 0.6f), Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.35f), "Rifle crate");
                Shapes.Box(c.transform, V(0, 0, -0.52f), V(0.5f, 0.3f, 0.02f), Shapes.Mat(Shapes.Hex("#E3D7B5"), 0.3f), "Stencil");
            }
            for (int i = 0; i < 3; i++) Shapes.Cylinder(shed, V(1.6f, 0.45f, -0.4f + i * 0.0f), V(0.5f, 0.45f, 0.5f), Shapes.Mat(Shapes.Hex("#8C1F1A"), 0.4f), "Fuel drum");
            Cache = shed;
            CacheSpot = P(90, 0, 90.0f);
            Solid(87.8f, 91.2f, 92.2f, 93.0f);
            CompoundSpots.AddRange(new[] { P(88, 0, 82), P(101, 0, 82), P(86, 0, 92.5f), P(99, 0, 93.5f), P(103, 0, 88), P(94, 0, 84), P(100, 0, 89), P(84, 0, 80), P(92, 6.6f, 90) });
        }

        /// Rungs up the front of a mast, all the way to just under the light.
        void MastLadder(float x, float z, float h, float w)
        {
            var k = new Kit();
            foreach (int s in new[] { -1, 1 }) k.Box(steelM, P(x + s * w / 2, h / 2, z), V(0.045f, h, 0.045f), 0, 0.5f, true, true);
            for (float y = 0.35f; y < h; y += 0.32f) k.Box(steelM, P(x, y, z), V(w, 0.035f, 0.035f), 0, 0.5f, true, true);
            var g = k.Build(root, "Mast ladder");
            Rooftops.Add(new Rooftops.Climb { A = P(x, 0, z - 0.3f), B = P(x, h - 1.7f, z - 0.3f), Foot = P(x, 0, z - 0.75f), Yaw = 0, End = true, Owner = g });
        }

        void RadioHill()
        {
            var g = Group("Radio station", V(14, 0, 82)).transform;
            Shapes.Box(g, V(3, 1.6f, 3), V(6, 3.2f, 6), mudM[2], "Radio hut");
            Shapes.Box(g, V(3, 3.25f, 3), V(6.2f, 0.12f, 6.2f), steelM, "Roof");
            Shapes.Box(g, V(3, 1.1f, -0.03f), V(1.1f, 2.2f, 0.06f), Shapes.Mat(Shapes.Hex("#3A3F44"), 0.5f), "Door");
            Solid(14, 82, 20, 88);
            for (int i = 0; i < 3; i++)
            {
                var leg = Shapes.Box(root, P(10 + i * 0.9f, 9, 90), V(0.14f, 18, 0.14f), steelM, "Mast leg");
                leg.transform.localRotation = Quaternion.Euler(0, 0, (i - 1) * 2.6f);
            }
            for (int i = 1; i < 9; i++) Shapes.Box(root, P(10.9f, i * 2, 90), V(1.9f - i * 0.12f, 0.06f, 0.06f), steelM, "Mast rung");
            MastLadder(10.9f, 89.8f, 16, 0.46f);
            Shapes.Ball(root, P(10.9f, 18.3f, 90), 0.35f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Mast light");
            Solid(9.4f, 89.4f, 12.4f, 90.6f);
            RadioMast = P(16, 0, 80);
        }

        void Wrecks()
        {
            var spots = new[] { (V(24, 0, 69), 80f, "#6E5A44"), (V(80, 0, 68.2f), 260f, "#5A6F7A"), (V(98, 0, 40), 130f, "#7A4A34"), (V(36, 0, 36), 20f, "#6E6A5A") };
            foreach (var (at, yaw, paint) in spots)
            {
                var h = new GameObject("Wreck").transform; h.SetParent(root, false);
                h.position = O + at; h.rotation = Quaternion.Euler(4, yaw, 3);
                var prefab = Catalog.Find("bl-wagon") ?? Catalog.Find("rgs-pickup");
                if (prefab == null) continue;
                var m = Object.Instantiate(prefab, h, false);
                BlenderCar.Dress(m, Shapes.Hex(paint));
                Catalog.Fit(h, m.transform, V(1.9f, 0, 20f), true);
                ArmyKit.Tint(m, "#3A3028", 0.55f);   // burned and sun-bleached
                Block(at, yaw, V(2.0f, 1.5f, 4.6f));
            }
        }

        void DeployDaylight(float dark)
        {
            bool on = dark > 0.35f;
            foreach (var l in deployLights) if (l != null) l.enabled = on;
            foreach (var r in deployLamps) if (r != null) r.enabled = on;
            if (deployBlink != null) deployBlink.enabled = Mathf.Repeat(Time.time, 1.4f) < 0.5f;
        }
    }
}
