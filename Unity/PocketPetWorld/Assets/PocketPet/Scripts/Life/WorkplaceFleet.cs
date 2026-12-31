using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Naval Station Port Ironwood (Army part 5, the Navy routes). A working navy base on a
    /// cove: the station headquarters with the operations room, warehouses, a crane gantry, fuel
    /// tanks, a signal tower and the gate on the land side; on the water a long quay, Pier 1 with
    /// the destroyer Stalwart alongside, Pier 2 with two patrol boats, and the covered submarine
    /// pen with Ironwood Deep in her slip. Past the breakwater is open sea with three rocky
    /// islands, and far to the north the Red Talon coast with its anchorage.
    /// The land is 160 by 150 meters on the grid (water cells are blocked); the sea runs out
    /// about a kilometer and ships move over it freely.
    public partial class Workplace
    {
        public const float FleetW = 160, FleetD = 150;
        /// Sea level, under the quay. Ships float with their waterline here.
        public const float SeaY = -1.6f;

        public Vector3 FleetSpawn, OpsDesk, HarborMouth;
        public Vector3 DestroyerBerth, PatrolBerth1, PatrolBerth2, SubBerth;
        public float DestroyerYaw = 0, SubYaw = 0;
        /// Rocky islands out at sea (center, radius), the Red Talon coast line and their anchorage.
        public readonly List<(Vector3 at, float r)> Islands = new List<(Vector3, float)>();
        public float TalonCoastZ;
        public Vector3 Anchorage;
        /// Places no ship can go: the land, the piers, the breakwater (local rects).
        readonly List<Rect> noSea = new List<Rect>();
        readonly List<Light> fleetLights = new List<Light>();
        readonly List<Renderer> fleetLamps = new List<Renderer>();
        Renderer fleetBlink;

        Material quayM, pierM, steelGrey, navyM, whiteM, redM, yellowM, glassBlue, rubberM, rockM;

        void Fleet()
        {
            quayM = Surf.Get("concrete", "#A7A49C", 0.5f);
            pierM = Surf.Get("concrete", "#9C998F", 0.5f);
            steelGrey = Shapes.Mat(Shapes.Hex("#6F7880"), 0.45f);
            navyM = Shapes.Mat(Shapes.Hex("#22304A"), 0.35f);
            whiteM = Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.25f);
            redM = Shapes.Mat(Shapes.Hex("#B5302A"), 0.35f);
            yellowM = Shapes.Mat(Shapes.Hex("#E2B53A"), 0.35f);
            glassBlue = Shapes.Mat(Shapes.Hex("#33485A"), 0.9f);
            rubberM = Shapes.Mat(Shapes.Hex("#17181A"), 0.15f);
            rockM = Surf.Get("ashlar", "#7E7A72", 0.25f);
            // The desert map's shared props (trucks, crates) use these.
            woodM = Look.Wood("#7A5636", 0.6f); darkWoodM = Look.Wood("#4E3522", 0.6f);
            steelM = Shapes.Mat(Shapes.Hex("#5A5D60"), 0.55f);
            canvasM = Surf.Get("weave", "#5E6447", 0.8f); tanCanvasM = Surf.Get("weave", "#56663F", 0.8f);

            // Every water cell is blocked so nobody walks off the quay. Land is z < 46, plus the piers.
            for (int x = 0; x < W; x++) for (int z = 46; z < D; z++) Grid.Block(Cell(x, z));
            for (int x = 0; x < W; x++) { Grid.Block(Cell(x, 0)); }
            for (int z = 0; z < 46; z++) { Grid.Block(Cell(0, z)); Grid.Block(Cell((int)W - 1, z)); }

            RimFence(0.9f, 0.9f, W - 0.9f, 46, false);
            Sea();
            Quay();
            Piers();
            SubPen();
            NavalHQ();
            Yard();
            OutToSea();
            centerAt = P(80, 0, 60);
            entryAt = FleetSpawn;
        }

        /// Is this spot (world) open water a ship can be in?
        public bool SeaOpen(Vector3 world, float pad)
        {
            var l = world - O;
            if (l.z < 46 + pad || l.z > TalonCoastZ - 30 - pad || l.x < -520 || l.x > 680) return false;
            foreach (var r in noSea) if (l.x > r.xMin - pad && l.x < r.xMax + pad && l.z > r.yMin - pad && l.z < r.yMax + pad) return false;
            foreach (var (at, rad) in Islands) if (FlatXZ(world - at).magnitude < rad + pad) return false;
            return true;
        }

        static Vector3 FlatXZ(Vector3 v) { v.y = 0; return v; }

        // ---------- Water ----------

        void Sea()
        {
            // The sea: open water to the horizon, a sandy bed sloping from the quay, deep out past the breakwater.
            var water = Surf.Water("#1E4E66", 0.15f, 2.5f);
            Look.Ground(root, new Rect(O.x - 1400, O.z + 46, 2960, 1900), SeaY, water, "Sea");
            Look.Ground(root, new Rect(O.x - 1400, O.z + 46, 2960, 140), -14f, Surf.Get("sand", "#8C8470", 0.3f), "Harbor bed");
            Look.Ground(root, new Rect(O.x - 1400, O.z + 186, 2960, 1760), -46f, Surf.Get("sand", "#5E5C52", 0.2f), "Sea bed");
            // The land round the base: low green hills behind, the coast running away both sides.
            Look.Ground(root, new Rect(O.x - 1400, O.z - 600, 2960, 646), -0.02f, Surf.Get("grass", "#6E8A52", 0.4f), "Land");
            var rng = new System.Random(77);
            for (int i = 0; i < 16; i++)
            {
                var h = Shapes.Ball(root, P(-700 + i * 100 + (float)rng.NextDouble() * 40, -14, -120 - (float)rng.NextDouble() * 140), 1, Surf.Get("grass", i % 2 == 0 ? "#5E7A46" : "#6B8650", 0.2f), "Hill");
                h.transform.localScale = V(160 + (float)rng.NextDouble() * 80, 50 + (float)rng.NextDouble() * 40, 120);
            }
            // The coast either side of the base is rock, so the cove reads as a cove.
            for (int i = 0; i < 18; i++)
            {
                float x = i < 9 ? -20 - i * 55 : W + 20 + (i - 9) * 55;
                var r = Shapes.Ball(root, P(x, -2, 40 + (float)rng.NextDouble() * 6), 1, rockM, "Shore rock");
                r.transform.localScale = V(40, 8 + (float)rng.NextDouble() * 6, 18);
                r.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 60 - 30, 0);
            }
        }

        // ---------- The quay ----------

        void Quay()
        {
            // The quay apron, its concrete edge with a yellow safety line, fenders, bollards and ladders.
            Look.Ground(root, new Rect(O.x, O.z, W, 46), 0, Surf.Get("concrete", "#8F8D86", 0.5f), "Station ground");
            Look.Ground(root, new Rect(O.x, O.z + 32, W, 14), 0.01f, quayM, "Quay apron");
            Shapes.Box(root, P(W / 2, -0.9f, 45.6f), V(W, 1.9f, 0.8f), quayM, "Quay face");
            Shapes.Box(root, P(W / 2, 0.02f, 45.0f), V(W, 0.02f, 0.18f), yellowM, "Edge line");
            for (float x = 4; x < W; x += 8)
            {
                Bollard(V(x, 0, 45.2f));
                Shapes.Box(root, P(x + 4, -0.8f, 46.1f), V(1.6f, 1.2f, 0.3f), rubberM, "Fender");
            }
            for (float x = 12; x < W; x += 36)
            {
                for (int k = 0; k < 5; k++) Shapes.Box(root, P(x, -0.2f - k * 0.32f, 46.05f), V(0.6f, 0.05f, 0.05f), steelGrey, "Ladder rung");
                Shapes.Box(root, P(x - 0.3f, -0.8f, 46.05f), V(0.05f, 1.8f, 0.05f), steelGrey, "Ladder rail");
                Rooftops.Add(new Rooftops.Climb { A = P(x, SeaY - 0.1f, 46.32f), B = P(x, 0, 46.32f), Foot = P(x, 0, 45.3f), Land = P(x, 0, 45.3f), Yaw = 180, Dip = true, Owner = root.gameObject });
                Shapes.Box(root, P(x + 0.3f, -0.8f, 46.05f), V(0.05f, 1.8f, 0.05f), steelGrey, "Ladder rail");
            }
            // Life rings on posts along the edge.
            for (float x = 20; x < W; x += 30)
            {
                Shapes.Box(root, P(x, 0.7f, 44.2f), V(0.1f, 1.4f, 0.1f), steelGrey, "Ring post");
                var ring = Shapes.Cylinder(root, P(x, 1.1f, 44.12f), V(0.7f, 0.06f, 0.7f), Shapes.Mat(Shapes.Hex("#E25A2A"), 0.3f), "Life ring");
                ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            // Rail tracks for the crane and painted lanes.
            for (int s = -1; s <= 1; s += 2) Shapes.Box(root, P(W / 2, 0.03f, 38 + s * 4), V(W - 4, 0.05f, 0.12f), steelGrey, "Crane rail");
            for (float x = 2; x < W; x += 6) Shapes.Box(root, P(x, 0.012f, 31.6f), V(3, 0.01f, 0.14f), whiteM, "Lane line");
        }

        void Bollard(Vector3 at)
        {
            Shapes.Cylinder(root, O + at + V(0, 0.3f, 0), V(0.36f, 0.3f, 0.36f), Shapes.Mat(Shapes.Hex("#2A2C2E"), 0.3f), "Bollard");
            Shapes.Cylinder(root, O + at + V(0, 0.63f, 0), V(0.46f, 0.04f, 0.46f), Shapes.Mat(Shapes.Hex("#2A2C2E"), 0.3f), "Bollard cap");
        }

        // ---------- Piers ----------

        void Piers()
        {
            // Pier 1: x 20..30, out to z 140. The destroyer lies along its east side, bow out.
            Pier(20, 30, 46, 140, "Pier 1");
            DestroyerBerth = P(36.4f, SeaY, 92); DestroyerYaw = 0;
            Town.Sign(P(25, 2.6f, 45.2f), 180, "PIER 1", "#22304A", 3.2f, 0.7f, root);
            // Pier 2: x 70..78, out to z 104. A patrol boat each side.
            Pier(70, 78, 46, 104, "Pier 2");
            PatrolBerth1 = P(81.6f, SeaY, 78); PatrolBerth2 = P(66.4f, SeaY, 84);
            Town.Sign(P(74, 2.6f, 45.2f), 180, "PIER 2", "#22304A", 3.2f, 0.7f, root);
            // The breakwater: a long rubble arm from the east headland, with a light at its tip.
            for (float x = 140; x > -10; x -= 9)
            {
                var b = Shapes.Ball(root, P(x + 220 - 140, -2.5f, 208), 1, rockM, "Breakwater");
                b.transform.localScale = V(12, 6, 10);
            }
            Shapes.Box(root, P(150, 0.4f, 208), V(160, 1.2f, 6), Surf.Get("concrete", "#8E8B84", 0.4f), "Breakwater top");
            noSea.Add(new Rect(66, 202, 170, 12));
            var light = Group("Harbor light", V(66, 0, 208));
            Shapes.Cylinder(light.transform, V(0, 4, 0), V(1.6f, 4, 1.6f), whiteM, "Light tower");
            for (int i = 0; i < 3; i++) Shapes.Cylinder(light.transform, V(0, 1.4f + i * 2.6f, 0), V(1.62f, 0.4f, 1.62f), redM, "Band");
            Shapes.Cylinder(light.transform, V(0, 8.6f, 0), V(1.0f, 0.6f, 1.0f), glassBlue, "Lantern");
            fleetBlink = Shapes.Ball(light.transform, V(0, 8.7f, 0), 0.7f, Shapes.Glow(Shapes.Hex("#FF4A3A")), "Lamp").GetComponent<Renderer>();
            HarborMouth = P(20, SeaY, 216);
            for (int i = 0; i < 6; i++)
            {
                // Channel buoys, red to the right coming in, green to the left.
                bool red = i % 2 == 0;
                var by = Group("Buoy", V(red ? 52 : -6, 0, 160 + (i / 2) * 26));
                Shapes.Cylinder(by.transform, V(0, SeaY + 0.6f, 0), V(1.2f, 0.7f, 1.2f), red ? redM : Shapes.Mat(Shapes.Hex("#2E7A44"), 0.35f), "Buoy");
                Shapes.Cylinder(by.transform, V(0, SeaY + 2.0f, 0), V(0.3f, 0.8f, 0.3f), red ? redM : Shapes.Mat(Shapes.Hex("#2E7A44"), 0.35f), "Buoy mast");
                var bl = Shapes.Ball(by.transform, V(0, SeaY + 2.9f, 0), 0.35f, Shapes.Glow(red ? Shapes.Hex("#FF4A3A") : Shapes.Hex("#4AFF7A")), "Buoy light");
                fleetLamps.Add(bl.GetComponent<Renderer>());
            }
        }

        void Pier(float x0, float x1, float z0, float z1, string name)
        {
            float w = x1 - x0, d = z1 - z0, cx = (x0 + x1) / 2;
            Look.Ground(root, new Rect(O.x + x0, O.z + z0, w, d), 0.01f, pierM, name);
            Shapes.Box(root, P(cx, -0.6f, (z0 + z1) / 2), V(w, 1.2f, d), pierM, name + " deck");
            for (float z = z0 + 4; z < z1; z += 8)
                foreach (float x in new[] { x0 + 0.6f, x1 - 0.6f, cx })
                    Shapes.Cylinder(root, P(x, -6, z), V(0.9f, 5, 0.9f), Surf.Get("concrete", "#7C7A72", 0.5f), "Pile");
            for (float z = z0 + 3; z < z1; z += 9)
            {
                Bollard(V(x0 + 0.5f, 0, z)); Bollard(V(x1 - 0.5f, 0, z));
                Shapes.Box(root, P(x0 - 0.15f, -0.7f, z + 4), V(0.3f, 1.2f, 1.8f), rubberM, "Fender");
                Shapes.Box(root, P(x1 + 0.15f, -0.7f, z + 4), V(0.3f, 1.2f, 1.8f), rubberM, "Fender");
            }
            Shapes.Box(root, P(x0 + 0.1f, 0.02f, (z0 + z1) / 2), V(0.15f, 0.02f, d), yellowM, "Edge line");
            Shapes.Box(root, P(x1 - 0.1f, 0.02f, (z0 + z1) / 2), V(0.15f, 0.02f, d), yellowM, "Edge line");
            // Lamp posts down the middle and service bollards (water and shore power).
            for (float z = z0 + 10; z < z1; z += 20)
            {
                Lamp(V(cx, 0, z));
                var box = Shapes.Box(root, P(cx + 1.6f, 0.55f, z + 5), V(0.7f, 1.1f, 0.5f), yellowM, "Shore power");
                Shapes.Box(box.transform, V(0, 0.2f, 0.26f), V(0.5f, 0.2f, 0.02f), rubberM, "Panel");
            }
            for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x1); x++) for (int z = Mathf.FloorToInt(z0); z < Mathf.CeilToInt(z1); z++) Grid.Block(Cell(x, z), false);
            noSea.Add(new Rect(x0, z0, w, d));
        }

        void Lamp(Vector3 at)
        {
            Shapes.Cylinder(root, O + at + V(0, 3.5f, 0), V(0.14f, 3.5f, 0.14f), steelGrey, "Lamp post");
            Shapes.Box(root, O + at + V(0.5f, 7, 0), V(1.1f, 0.12f, 0.12f), steelGrey, "Lamp arm");
            var head = Shapes.Box(root, O + at + V(1.0f, 6.9f, 0), V(0.6f, 0.2f, 0.35f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Lamp");
            fleetLamps.Add(head.GetComponent<Renderer>());
            if (fleetLights.Count < 10)
            {
                var l = head.AddComponent<Light>(); l.type = LightType.Point; l.range = 22; l.intensity = 1.6f; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
                fleetLights.Add(l);
            }
        }

        // ---------- The submarine pen ----------

        void SubPen()
        {
            // A long shed over a slip at x 112..136, open to the sea at the north end.
            float x0 = 112, x1 = 136, z0 = 30, z1 = 112;
            // Side walkways either side of the slip.
            Pier(x0, x0 + 4, 46, z1, "Pen walkway west");
            Pier(x1 - 4, x1, 46, z1, "Pen walkway east");
            SubBerth = P(124, SeaY, 82); SubYaw = 0;
            var corr = Surf.Get("corrugated", "#6C7378", 0.5f);
            // Walls and the arched roof, built of plates so the slip stays open below.
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? x0 - 0.2f : x1 + 0.2f;
                Shapes.Box(root, P(x, 6, (z0 + z1) / 2), V(0.4f, 12, z1 - z0), corr, "Pen wall");
                for (float z = z0 + 6; z < z1; z += 12)
                {
                    var win = Shapes.Box(root, P(x + (s == 0 ? -0.22f : 0.22f), 9.5f, z), V(0.05f, 1.4f, 5), glassBlue, "Pen window");
                    Shapes.Box(win.transform, V(0, 0, 0), V(1.2f, 0.06f, 1.02f), steelGrey, "Mullion");
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float a0 = i / 8f * Mathf.PI, a1 = (i + 1) / 8f * Mathf.PI;
                float cx = (x0 + x1) / 2, r = (x1 - x0) / 2;
                var p0 = V(cx - Mathf.Cos(a0) * r, 12 + Mathf.Sin(a0) * 6, 0);
                var p1 = V(cx - Mathf.Cos(a1) * r, 12 + Mathf.Sin(a1) * 6, 0);
                var mid = (p0 + p1) / 2;
                var plate = Shapes.Box(root, P(mid.x, mid.y, (z0 + z1) / 2), V((p1 - p0).magnitude + 0.1f, 0.25f, z1 - z0), corr, "Pen roof");
                plate.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg);
            }
            // The back wall on land, with big doors, and the gantry crane over the slip.
            Shapes.Box(root, P((x0 + x1) / 2, 6, z0), V(x1 - x0, 12, 0.4f), corr, "Pen back wall");
            Shapes.Box(root, P((x0 + x1) / 2, 4, z0 - 0.25f), V(8, 8, 0.1f), Surf.Get("corrugated", "#3E4A52", 0.6f), "Pen door");
            Town.Sign(P((x0 + x1) / 2, 10.4f, z0 - 0.3f), 180, "SUBMARINE PEN", "#22304A", 7, 1, root);
            for (float z = 50; z < z1; z += 30)
            {
                Shapes.Box(root, P((x0 + x1) / 2, 11.2f, z), V(x1 - x0 - 1, 0.7f, 0.7f), yellowM, "Gantry beam");
                Shapes.Box(root, P((x0 + x1) / 2 + 2, 10.4f, z), V(1.2f, 1, 1.2f), yellowM, "Hoist");
                Shapes.Box(root, P((x0 + x1) / 2 + 2, 8.4f, z), V(0.04f, 3, 0.04f), rubberM, "Hoist cable");
            }
            Solid(x0 - 0.4f, z0 - 0.2f, x1 + 0.4f, z0 + 0.5f);
            Solid(x0 - 0.5f, z0, x0 + 0.2f, 46); Solid(x1 - 0.2f, z0, x1 + 0.5f, 46);
            noSea.Add(new Rect(x0 - 1, 46, 5, z1 - 46)); noSea.Add(new Rect(x1 - 4, 46, 5, z1 - 46));
            // Torpedoes on cradles on the walkway.
            for (int i = 0; i < 3; i++)
            {
                var t = Shapes.Cylinder(root, P(x0 + 2, 0.7f, 52 + i * 4), V(0.53f, 3, 0.53f), Shapes.Mat(Shapes.Hex("#3A4048"), 0.5f), "Torpedo");
                t.transform.rotation = Quaternion.Euler(90, 0, 0);
                Shapes.Box(root, P(x0 + 2, 0.25f, 50.4f + i * 4), V(1, 0.5f, 0.3f), yellowM, "Cradle");
                Shapes.Box(root, P(x0 + 2, 0.25f, 53.6f + i * 4), V(1, 0.5f, 0.3f), yellowM, "Cradle");
            }
        }

        // ---------- The station on land ----------

        void NavalHQ()
        {
            // Headquarters: a two-story block with a portico, flag and the operations room inside the front door.
            var hq = Group("Station HQ", V(48, 0, 6));
            var wall = Surf.Get("stucco", "#D9D3C4", 0.5f);
            var trim = Surf.Get("plaster", "#B8B2A4", 0.5f);
            Shapes.Box(hq.transform, V(0, 4, 4), V(30, 8, 8), wall, "HQ block");
            Shapes.Box(hq.transform, V(0, 8.2f, 4), V(30.6f, 0.4f, 8.6f), trim, "Cornice");
            Shapes.Box(hq.transform, V(0, 0.3f, 4), V(30.4f, 0.6f, 8.4f), trim, "Plinth");
            for (int floor = 0; floor < 2; floor++)
                for (int i = 0; i < 9; i++)
                {
                    float x = -13 + i * 3.25f;
                    if (floor == 0 && Mathf.Abs(x) < 3) continue;
                    var win = Shapes.Box(hq.transform, V(x, 2.2f + floor * 3.6f, 8.03f), V(1.5f, 1.8f, 0.05f), glassBlue, "Window");
                    Shapes.Box(hq.transform, V(x, 1.25f + floor * 3.6f, 8.08f), V(1.8f, 0.12f, 0.16f), trim, "Sill");
                    Shapes.Box(win.transform, V(0, 0, 0.02f), V(0.04f, 1, 1), whiteM, "Mullion");
                    fleetLit.Add(win.GetComponent<Renderer>());
                }
            // Portico: four columns and a pediment band over the door.
            for (int i = 0; i < 4; i++) Shapes.Cylinder(hq.transform, V(-4.5f + i * 3, 2.2f, 9.6f), V(0.5f, 2.2f, 0.5f), whiteM, "Column");
            Shapes.Box(hq.transform, V(0, 4.6f, 9.6f), V(10.5f, 0.6f, 3.4f), trim, "Portico roof");
            Shapes.Box(hq.transform, V(0, 1.3f, 8.06f), V(2.4f, 2.6f, 0.08f), Look.Wood("#3E2A1C", 0.6f), "Front door");
            Town.Sign(P(48, 5.4f, 17.3f), 0, "NAVAL STATION PORT IRONWOOD", "#22304A", 10, 0.9f, root);
            Solid(48 - 15, 6, 48 + 15, 14);
            // The operations room: a lean-to glass bay on the quay side where the watch officer briefs.
            var ops = Group("Operations room", V(48, 0, 20));
            Shapes.Box(ops.transform, V(0, 0.05f, 0), V(10, 0.1f, 6), Surf.Get("tile", "#6E7478", 0.6f), "Ops floor");
            Shapes.Box(ops.transform, V(0, 3.6f, 0), V(10.4f, 0.3f, 6.4f), trim, "Ops roof");
            foreach (var dx in new[] { -5f, 5f }) foreach (var dz in new[] { -3f, 3f }) Shapes.Box(ops.transform, V(dx, 1.8f, dz), V(0.2f, 3.6f, 0.2f), steelGrey, "Ops post");
            Shapes.Box(ops.transform, V(-5, 1.8f, 0), V(0.05f, 3.2f, 5.6f), Shapes.Mat(Shapes.Hex("#7FA2B8"), 0.9f), "Ops glass");
            Shapes.Box(ops.transform, V(5, 1.8f, 0), V(0.05f, 3.2f, 5.6f), Shapes.Mat(Shapes.Hex("#7FA2B8"), 0.9f), "Ops glass");
            // The chart table with the harbor chart, radios, a radar screen glowing green.
            Shapes.Box(ops.transform, V(0, 0.85f, 0.6f), V(3, 0.08f, 1.6f), Look.Wood("#5A3E28", 0.6f), "Chart table");
            Shapes.Box(ops.transform, V(0, 0.9f, 0.6f), V(2.7f, 0.01f, 1.3f), Shapes.Mat(Shapes.Hex("#CFE1E6"), 0.1f), "Chart");
            Shapes.Box(ops.transform, V(-0.6f, 0.91f, 0.5f), V(0.8f, 0.005f, 0.6f), Shapes.Mat(Shapes.Hex("#E7D9AE"), 0.1f), "Land on chart");
            foreach (var dx in new[] { -1.4f, 1.4f }) foreach (var dz in new[] { -0.7f, 0.7f }) Shapes.Box(ops.transform, V(dx, 0.42f, 0.6f + dz), V(0.08f, 0.84f, 0.08f), steelGrey, "Leg");
            Shapes.Box(ops.transform, V(3.2f, 0.7f, -2.2f), V(1.4f, 1.4f, 0.8f), steelGrey, "Radar console");
            var scope = Shapes.Cylinder(ops.transform, V(3.2f, 1.42f, -2.2f), V(0.8f, 0.02f, 0.8f), Shapes.Glow(Shapes.Hex("#3AE07A")), "Radar screen");
            fleetLamps.Add(scope.GetComponent<Renderer>());
            Shapes.Box(ops.transform, V(-3.2f, 0.9f, -2.4f), V(1.6f, 1.8f, 0.6f), Shapes.Mat(Shapes.Hex("#3E4A33"), 0.3f), "Radio rack");
            for (int i = 0; i < 4; i++) Shapes.Box(ops.transform, V(-3.2f, 0.4f + i * 0.4f, -2.08f), V(1.3f, 0.06f, 0.02f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFB347" : "#7AE0FF")), "Dial");
            OpsDesk = P(48, 0, 18.8f);
            Solid(46.5f, 19.8f, 49.5f, 21.4f);
            FleetSpawn = P(48, 0, 26);
            // Flagpole on the lawn.
            Shapes.Cylinder(root, P(36, 6, 18), V(0.12f, 6, 0.12f), whiteM, "Flagpole");
            var flag = Shapes.Box(root, P(37, 11, 18), V(1.8f, 1.1f, 0.03f), navyM, "Flag");
            Shapes.Box(flag.transform, V(-0.2f, 0.15f, 0), V(0.2f, 0.2f, 1.4f), Shapes.Mat(Shapes.Hex("#E2B53A"), 0.6f), "Anchor badge");
            Look.Ground(root, new Rect(O.x + 30, O.z + 16, 12, 6), 0.015f, Surf.Get("grass", "#6E9A4E", 0.6f), "HQ lawn");
        }

        readonly List<Renderer> fleetLit = new List<Renderer>();

        void Yard()
        {
            var corr = Surf.Get("corrugated", "#8A8E88", 0.5f);
            var corr2 = Surf.Get("corrugated", "#5E6E7A", 0.5f);
            // Two warehouses west of the HQ, roll-up doors facing the quay, numbers painted big.
            for (int i = 0; i < 2; i++)
            {
                float cx = 6 + i * 13 + 5;
                var wh = Group("Warehouse " + (i + 1), V(cx, 0, 14));
                Shapes.Box(wh.transform, V(0, 4, 0), V(11, 8, 18), i == 0 ? corr : corr2, "Shed");
                var roof = Shapes.Box(wh.transform, V(0, 8.4f, 0), V(11.6f, 0.4f, 18.6f), Surf.Get("corrugated", "#4E5256", 0.5f), "Roof");
                for (int d = 0; d < 2; d++)
                {
                    float dx = -2.6f + d * 5.2f;
                    Shapes.Box(wh.transform, V(dx, 2.3f, 9.03f), V(4, 4.6f, 0.06f), Surf.Get("corrugated", "#C9C6BC", 0.8f), "Roll-up door");
                    Shapes.Box(wh.transform, V(dx, 4.75f, 9.1f), V(4.4f, 0.35f, 0.2f), steelGrey, "Door box");
                    Shapes.Box(wh.transform, V(dx - 2.15f, 2.3f, 9.08f), V(0.12f, 4.6f, 0.12f), yellowM, "Door guard");
                    Shapes.Box(wh.transform, V(dx + 2.15f, 2.3f, 9.08f), V(0.12f, 4.6f, 0.12f), yellowM, "Door guard");
                }
                Town.Sign(P(cx, 6.4f, 23.1f), 0, (i + 1).ToString(), "#22304A", 1.6f, 1.6f, root);
                for (int k = 0; k < 3; k++) Shapes.Box(wh.transform, V(5.53f, 5.8f, -6 + k * 6), V(0.05f, 1, 3), glassBlue, "High window");
                Solid(cx - 5.5f, 5, cx + 5.5f, 23);
            }
            // Containers stacked by the warehouses, in faded navy colors.
            string[] cc = { "#2F5E7A", "#7A3A2E", "#4E6B3A", "#8A8E88", "#C9A227" };
            for (int i = 0; i < 8; i++)
            {
                float x = 4 + (i % 4) * 6.4f, z = 26 + (i / 4) * 2.6f;
                var c = Shapes.Box(root, P(x, 1.3f, z), V(6, 2.6f, 2.44f), Surf.Get("corrugated", cc[i % cc.Length], 0.8f), "Container");
                if (i % 3 == 0) Shapes.Box(root, P(x, 3.9f, z), V(6, 2.6f, 2.44f), Surf.Get("corrugated", cc[(i + 2) % cc.Length], 0.8f), "Container");
                Shapes.Box(c.transform, V(3.01f, 0, 0), V(0.02f, 0.96f, 0.96f), steelGrey, "Doors");
            }
            Solid(0.8f, 24.6f, 26.3f, 29.4f);
            // The quay crane: a tall gantry on the rails, boom over the water.
            var crane = Group("Quay crane", V(56, 0, 38));
            foreach (var dx in new[] { -5f, 5f }) foreach (var dz in new[] { -4f, 4f })
                Shapes.Box(crane.transform, V(dx, 9, dz), V(0.9f, 18, 0.9f), redM, "Crane leg");
            Shapes.Box(crane.transform, V(0, 18.4f, 0), V(11.4f, 1.2f, 9), redM, "Crane top");
            Shapes.Box(crane.transform, V(0, 19.6f, 9), V(2, 1.2f, 34), redM, "Boom");
            Shapes.Box(crane.transform, V(0, 17.6f, -2), V(4, 3, 4), Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.3f), "Cab");
            Shapes.Box(crane.transform, V(0, 17.8f, 0.02f), V(3.4f, 1.4f, 0.05f), glassBlue, "Cab glass");
            Shapes.Box(crane.transform, V(0, 12, 20), V(0.05f, 15, 0.05f), rubberM, "Cable");
            Shapes.Box(crane.transform, V(0, 4.4f, 20), V(2.4f, 0.6f, 1.2f), yellowM, "Spreader");
            foreach (var dx in new[] { -5f, 5f }) foreach (var dz in new[] { -4f, 4f }) Solid(56 + dx - 0.6f, 38 + dz - 0.6f, 56 + dx + 0.6f, 38 + dz + 0.6f);
            // Fuel farm: three white tanks with ladders, a pipe rack to the quay.
            for (int i = 0; i < 3; i++)
            {
                float x = 90 + i * 9;
                Shapes.Cylinder(root, P(x, 4, 14), V(7, 4, 7), whiteM, "Fuel tank");
                Shapes.Cylinder(root, P(x, 8.1f, 14), V(7.2f, 0.15f, 7.2f), Shapes.Mat(Shapes.Hex("#B8B6B0"), 0.3f), "Tank roof");
                foreach (var s in new[] { -0.25f, 0.25f }) Shapes.Box(root, P(x + 3.68f, 4.5f, 14 + s), V(0.05f, 9, 0.05f), steelGrey, "Tank ladder");
                for (float y = 0.35f; y < 8.2f; y += 0.32f) Shapes.Box(root, P(x + 3.68f, y, 14), V(0.035f, 0.035f, 0.5f), steelGrey, "Tank rung");
                var deck = Rooftops.Add(new Rect(P(x, 0, 14).x - 2.3f, P(x, 0, 14).z - 2.3f, 4.6f, 4.6f), 8.18f, 0);
                Rooftops.Add(new Rooftops.Climb { A = P(x + 4.0f, 0, 14), B = P(x + 4.0f, 8.1f, 14), Foot = P(x + 4.3f, 0, 14), Land = P(x + 2.0f, 8.18f, 14), Yaw = 270, High = deck, Owner = root.gameObject });
                for (int cx = -4; cx < 4; cx++) for (int cz = -4; cz < 4; cz++) if (new Vector2(cx + 0.5f, cz + 0.5f).magnitude < 3.7f) Grid.Block(Cell((int)x + cx, 14 + cz));
            }
            Shapes.Box(root, P(99, 1.2f, 22), V(26, 0.4f, 0.4f), yellowM, "Pipe");
            Shapes.Box(root, P(99, 1.7f, 22), V(26, 0.3f, 0.3f), Shapes.Mat(Shapes.Hex("#4E6B3A"), 0.3f), "Pipe");
            for (float x = 87; x < 112; x += 4) Shapes.Box(root, P(x, 0.7f, 22), V(0.2f, 1.4f, 1.2f), steelGrey, "Pipe rack");
            Solid(86, 21.4f, 112, 22.6f);
            // The signal tower: a steel lattice with radar and a blinking light, by the pen.
            var tower = Group("Signal tower", V(146, 0, 30));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90 * Mathf.Deg2Rad;
                var leg = Shapes.Box(tower.transform, V(Mathf.Cos(a) * 2, 10, Mathf.Sin(a) * 2), V(0.3f, 20, 0.3f), steelGrey, "Tower leg");
            }
            for (int k = 1; k < 10; k++) Shapes.Box(tower.transform, V(0, k * 2, 0), V(4.3f, 0.12f, 4.3f), steelGrey, "Tower ring");
            Shapes.Box(tower.transform, V(0, 20.6f, 0), V(3, 1.4f, 3), whiteM, "Tower hut");
            Shapes.Box(tower.transform, V(0, 22, 0), V(0.4f, 0.4f, 4.4f), Shapes.Mat(Shapes.Hex("#2A2C2E"), 0.4f), "Radar bar");
            fleetBlink = fleetBlink ?? Shapes.Ball(tower.transform, V(0, 22.8f, 0), 0.4f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Tower light").GetComponent<Renderer>();
            Solid(143.5f, 27.5f, 148.5f, 32.5f);
            // A perimeter fence on the land side, the gate with a guard booth, parked trucks and lamps.
            for (float x = 1; x < W - 1; x += 3)
            {
                if (x > 66 && x < 74) continue;
                Shapes.Box(root, P(x, 1.2f, 1.2f), V(0.08f, 2.4f, 0.08f), steelGrey, "Fence post");
                Shapes.Box(root, P(x + 1.5f, 1.2f, 1.2f), V(3, 2.2f, 0.02f), Shapes.Mat(new Color(0.5f, 0.52f, 0.5f, 1), 0.2f), "Fence mesh");
            }
            Solid(0, 0.6f, 66, 1.8f); Solid(74, 0.6f, W, 1.8f);
            var booth = Group("Gate booth", V(76, 0, 4));
            Shapes.Box(booth.transform, V(0, 1.3f, 0), V(2.4f, 2.6f, 2.4f), whiteM, "Booth");
            Shapes.Box(booth.transform, V(0, 1.6f, 1.22f), V(1.8f, 1, 0.04f), glassBlue, "Booth window");
            Shapes.Box(booth.transform, V(0, 2.75f, 0), V(2.8f, 0.2f, 2.8f), navyM, "Booth roof");
            Solid(74.6f, 2.6f, 77.4f, 5.4f);
            var bar = Shapes.Box(root, P(70, 1.1f, 1.2f), V(7.4f, 0.14f, 0.14f), redM, "Gate bar");
            ArmyTruck(V(8, 0, 36), 90);
            ArmyTruck(V(100, 0, 34), 270);
            foreach (var x in new[] { 10f, 40f, 70f, 100f, 130f }) Lamp(V(x, 0, 30));
            for (int i = 0; i < 10; i++) Crate(V(84 + (i % 5) * 1.3f, 0, 38 + (i / 5) * 0.9f), i % 2 == 0, i);
            Solid(83.2f, 37.4f, 90, 39.8f);
        }

        // ---------- Out at sea ----------

        void OutToSea()
        {
            var rng = new System.Random(19);
            // Three rocky islands with scrub and a lighthouse on the biggest.
            foreach (var (x, z, r) in new[] { (-180f, 430f, 46f), (330f, 520f, 38f), (70f, 660f, 30f) })
            {
                var at = P(x, 0, z);
                Islands.Add((at, r));
                for (int i = 0; i < 7; i++)
                {
                    float a = i / 7f * Mathf.PI * 2 + (float)rng.NextDouble();
                    var b = Shapes.Ball(root, at + V(Mathf.Cos(a) * r * 0.45f, -4, Mathf.Sin(a) * r * 0.45f), 1, rockM, "Island rock");
                    b.transform.localScale = V(r * 1.1f, 14 + (float)rng.NextDouble() * 12, r * 0.9f);
                }
                var top = Shapes.Ball(root, at + V(0, 2, 0), 1, Surf.Get("grass", "#6E7A4A", 0.3f), "Island top");
                top.transform.localScale = V(r * 1.5f, 10, r * 1.4f);
            }
            var lh = Group("Lighthouse", V(-180, 0, 430));
            Shapes.Cylinder(lh.transform, V(0, 12, 0), V(3.4f, 9, 3.4f), whiteM, "Lighthouse");
            Shapes.Cylinder(lh.transform, V(0, 14, 0), V(3.45f, 1.4f, 3.45f), redM, "Band");
            Shapes.Cylinder(lh.transform, V(0, 22, 0), V(2.4f, 1.2f, 2.4f), glassBlue, "Lantern");
            var beam = Shapes.Ball(lh.transform, V(0, 22, 0), 1.4f, Shapes.Glow(Shapes.Hex("#FFF2C4")), "Beam");
            fleetLamps.Add(beam.GetComponent<Renderer>());
            // The Red Talon coast far to the north: brown cliffs, a ruined fort and their anchorage.
            TalonCoastZ = 940;
            Look.Ground(root, new Rect(O.x - 1400, O.z + TalonCoastZ, 2960, 900), 1.5f, Surf.Get("dirt", "#9A8466", 0.3f), "Talon coast");
            for (int i = 0; i < 26; i++)
            {
                var c = Shapes.Ball(root, P(-700 + i * 60, -6, TalonCoastZ + 8 + (float)rng.NextDouble() * 10), 1, Surf.Get("stucco", i % 2 == 0 ? "#8C7458" : "#7A6650", 0.2f), "Cliff");
                c.transform.localScale = V(70, 30 + (float)rng.NextDouble() * 18, 30);
            }
            Anchorage = P(220, SeaY, 880);
            var fort = Group("Old fort", V(160, 0, TalonCoastZ + 26));
            var ston = Surf.Get("ashlar", "#A08E70", 0.4f);
            Shapes.Box(fort.transform, V(0, 8, 0), V(40, 16, 18), ston, "Fort wall");
            for (int i = 0; i < 6; i++) Shapes.Box(fort.transform, V(-17.5f + i * 7, 16.8f, -9), V(3, 1.6f, 1), ston, "Merlon");
            Shapes.Box(fort.transform, V(0, 19, 0), V(0.2f, 6, 0.2f), steelGrey, "Talon flagpole");
            Shapes.Box(fort.transform, V(1, 21, 0), V(2, 1.2f, 0.04f), Shapes.Mat(Shapes.Hex("#9E1F1A"), 0.2f), "Talon flag");
            // A jetty at their anchorage.
            Shapes.Box(root, P(220, 0.3f, TalonCoastZ - 22), V(6, 1, 44), Look.Wood("#5E4A36", 0.5f), "Talon jetty");
            noSea.Add(new Rect(216, TalonCoastZ - 44, 8, 44));
        }

        void FleetDaylight(float dark)
        {
            bool on = dark > 0.35f;
            foreach (var l in fleetLights) if (l != null) l.enabled = on;
            foreach (var r in fleetLamps) if (r != null) r.enabled = on || r.name == "Radar screen";
            if (fleetBlink != null) fleetBlink.enabled = Mathf.Repeat(Time.time, 2f) < 0.6f;
            foreach (var r in fleetLit) if (r != null) r.sharedMaterial = on ? litWin : glassBlue;
        }

        Material litWin => _litWin ?? (_litWin = Shapes.Glow(Shapes.Hex("#E9C98A")));
        Material _litWin;
    }
}
