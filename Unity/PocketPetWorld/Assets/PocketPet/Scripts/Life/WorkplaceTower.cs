using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Inside Halden Tower and The Vantage. Only the floor you're on exists: a 28 by 18 meter
    /// floor plate at ground height, with a glass scenic elevator cab bolted to the back.
    /// Everything outside (the city, the streets far below, the tower under you) is a backdrop
    /// that sits 4 meters lower for every floor up. Riding the elevator hides the floor and moves
    /// the city and the whole tower (GlassLift.cs) past the glass cab as one piece, so you watch the
    /// city drop away (or rise up) while you stand inside.
    public partial class Workplace
    {
        public const float TowerW = 28, TowerD = 21, PlateD = 18;
        public int TowerKind { get; private set; } = -1;   // 0 Halden (offices), 1 The Vantage (apartments)
        public int OnFloor { get; private set; }
        public Transform FloorRoot { get; private set; }
        public Transform CabDoorL { get; private set; }
        public Transform CabDoorR { get; private set; }
        public Transform CabTransform { get; private set; }
        public Thing CallPanel { get; private set; }
        public readonly List<Thing> Units = new List<Thing>();   // apartment doors, A-D
        public readonly List<Avatar> Folk = new List<Avatar>();   // people on this floor
        Transform backdrop;
        Vector4 townShade;
        readonly List<Renderer> cityGlow = new List<Renderer>();

        public Vector3 CabStand => P(14, 0, 19.45f);
        public Vector3 CabOutside => P(14, 0, 16.6f);
        public Vector3 CabButton => P(15.22f, 1.2f, 18.4f);
        public Vector3 CallButton => P(15.5f, 1.15f, 17.62f);
        public Vector3 CabCenter => P(14, 1.3f, 19.4f);

        // ---------- The parts that never change ----------

        void TowerBase()
        {
            entryAt = CabOutside;
            centerAt = P(14, 0, 9.4f);
            Backdrop();
            BuildCab();
            TowerAway();
            Grid = TowerGrid();
        }

        HouseGrid TowerGrid()
        {
            var g = new HouseGrid((int)O.x, (int)O.z, (int)W, (int)D);
            for (int x = 0; x < W; x++)
                for (int z = 0; z < D; z++)
                    g.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), z < PlateD || x == 13 || x == 14);
            return g;
        }

        static Material towerGlass;
        static Material TowerGlass()
        {
            if (towerGlass != null) return towerGlass;
            var template = Resources.Load<Material>("PocketPet/Water");
            towerGlass = template != null ? new Material(template) : new Material(Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f));
            Shapes.SetColor(towerGlass, new Color(0.78f, 0.9f, 0.97f, template != null ? 0.11f : 1f));
            if (towerGlass.HasProperty("_Smoothness")) towerGlass.SetFloat("_Smoothness", 0.88f);
            return towerGlass;
        }

        /// Clearer than the windows, because you look through several panes of it at once.
        static Material doorGlass;
        static Material DoorGlass()
        {
            if (doorGlass == null) { doorGlass = new Material(TowerGlass()); Shapes.SetColor(doorGlass, new Color(0.78f, 0.9f, 0.97f, 0.035f)); if (doorGlass.HasProperty("_Smoothness")) doorGlass.SetFloat("_Smoothness", 0.6f); }
            return doorGlass;
        }

        static Material towerWater;
        static Material TowerWater()
        {
            if (towerWater != null) return towerWater;
            towerWater = Surf.Water("#2FA8C4", 0.9f);
            return towerWater;
        }

        /// The city around the tower: streets, blocks and a few hundred towers, all in one mesh.
        void Backdrop()
        {
            backdrop = new GameObject("City backdrop").transform;
            backdrop.SetParent(root, false);
            var c = P(14, 0, 9);
            const float R = 640, Step = 72;
            var ground = Surf.Get("paving", "#8E8C86");
            var street = Surf.Get("asphalt", "#4A4B4E");
            Look.Ground(backdrop, new Rect(c.x - R, c.z - R, R * 2, R * 2), -0.05f, ground, "City ground");
            var lines = new List<Rect>();
            for (float a = -R; a <= R; a += Step)
            {
                Look.Ground(backdrop, new Rect(c.x + a - 6, c.z - R, 12, R * 2), 0.0f, street, "Avenue");
                Look.Ground(backdrop, new Rect(c.x - R, c.z + a - 6 + Step / 2, R * 2, 12), 0.01f, street, "Street");
            }
            // Your own block: a plaza around the tower, trees in planters.
            Plaza(c);
            var rng = new System.Random(4021);
            var boxes = new List<(Vector3, Vector3)>();
            for (float bx = -R + Step / 2; bx < R; bx += Step)
                for (float bz = -R + Step; bz < R; bz += Step)
                {
                    float dist = Mathf.Sqrt(bx * bx + bz * bz);
                    if (dist < 62) continue;   // keep your own block clear
                    int n = 1 + rng.Next(3);
                    for (int k = 0; k < n; k++)
                    {
                        float fw = 14 + (float)rng.NextDouble() * 22, fd = 14 + (float)rng.NextDouble() * 22;
                        float ox = (n == 1 ? 0 : (k % 2 == 0 ? -1 : 1) * 15) + (float)rng.NextDouble() * 6 - 3;
                        float oz = (n < 3 ? 0 : (k < 2 ? -1 : 1) * 14) + (float)rng.NextDouble() * 6 - 3;
                        fw = Mathf.Min(fw, n == 1 ? 50 : 26); fd = Mathf.Min(fd, n == 3 ? 24 : 50);
                        // Taller toward the middle of downtown, with a few true giants.
                        float h = Mathf.Lerp(150, 24, Mathf.Clamp01(dist / R)) * (0.45f + (float)rng.NextDouble() * 0.8f);
                        if (rng.NextDouble() < 0.06) h *= 1.7f;
                        h = Mathf.Round(Mathf.Max(12, h) / Facade.Storey) * Facade.Storey;
                        var at = c + V(bx + ox, h / 2, bz + oz);
                        boxes.Add((at, V(fw, h, fd)));
                        if (h > 70 && rng.NextDouble() < 0.5) boxes.Add((at + V(0, h / 2 + 6, 0), V(fw * 0.6f, 12, fd * 0.6f)));   // a crown
                        if (h > 100 && rng.NextDouble() < 0.6)
                        {
                            var beacon = Shapes.Ball(backdrop, at + V(0, h / 2 + 13, 0), 1.6f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Beacon");
                            cityGlow.Add(beacon.GetComponent<Renderer>());
                        }
                    }
                }
            Town.TowerView(backdrop, "City towers", boxes);
            // Street lights along the avenues near the tower: posts in one piece, lamps (lit at night) in another.
            var posts = new Kit(); var lamps = new Kit(); var pole = Shapes.Mat(Shapes.Hex("#34383E"), 0.5f); var bulb = Shapes.Glow(Shapes.Hex("#FFD79A"));
            for (float a = -R / 2; a <= R / 2; a += Step)
                for (float s = -R / 2; s <= R / 2; s += 24)
                {
                    if (Mathf.Abs(a) < 26 && s > -26 && s < 40) continue;
                    var at = c + V(a + 7, 0, s); posts.Box(pole, at + V(0, 2.2f, 0), V(0.12f, 4.4f, 0.12f)); posts.Box(pole, at + V(-0.7f, 4.4f, 0), V(1.5f, 0.09f, 0.09f), 0, 0.5f, true, true); posts.Box(pole, at + V(-1.3f, 4.36f, 0), V(0.62f, 0.1f, 0.26f)); lamps.Box(bulb, at + V(-1.3f, 4.29f, 0), V(0.54f, 0.05f, 0.2f), 0, 0.5f, false, true);
                }
            posts.Build(backdrop, "Street light posts", false, true); foreach (var r in lamps.Build(backdrop, "Street lights", false, true).GetComponentsInChildren<Renderer>()) cityGlow.Add(r);
            // Lane lines and crossings where you look down on them.
            var paint = new Kit(); var white = Shapes.Mat(Shapes.Hex("#D9D7CF"), 0.1f); var amber = Shapes.Mat(Shapes.Hex("#D9A63A"), 0.1f);
            void Dab(Material m, float x0, float z0, float x1, float z1) => paint.Ground(m, Rect.MinMaxRect(c.x + x0, c.z + z0, c.x + x1, c.z + z1), 0.03f);
            foreach (float z in new[] { -28f, 44f, 116f }) for (float x = -200; x < 200; x += 6) { float to = Mathf.Repeat(x + 1.5f + 64, 72); if (to > 9 && to < 63) { Dab(amber, x, z - 0.08f, x + 3, z + 0.08f); } }
            foreach (float x in new[] { -64f, 8f, 80f }) for (float z = -200; z < 200; z += 6) { float to = Mathf.Repeat(z + 1.5f + 28, 72); if (to > 9 && to < 63 && !(x == 8 && z > -26 && z < 38)) Dab(amber, x - 0.08f, z, x + 0.08f, z + 3); }
            foreach (float x in new[] { -64f, 8f, 80f }) foreach (float z in new[] { -28f, 44f }) for (int i = 0; i < 9; i++) { float o = -4.8f + i * 1.2f; foreach (int e in new[] { -1, 1 }) { Dab(white, x + e * 8.4f - 1, z + o - 0.28f, x + e * 8.4f + 1, z + o + 0.28f); if (!(x == 8 && (z < 0 ? e > 0 : e < 0))) Dab(white, x + o - 0.28f, z + e * 8.4f - 1, x + o + 0.28f, z + e * 8.4f + 1); } }
            paint.Build(backdrop, "Street paint", false, true);
        }

        /// The tower's own square, which you look straight down on from the elevator: paving in bands, trees in round
        /// planters, hedges, benches and lamps.
        void Plaza(Vector3 c)
        {
            Look.Ground(backdrop, new Rect(c.x - 27, c.z - 21.5f, 54, 59), 0.02f, Surf.Get("slabs", "#B9B2A4"), "Plaza");
            var k = new Kit { Chart = true }; var band = Surf.Get("marble", "#77716A"); var curb = Surf.Get("ashlar", "#CFC8BA"); var soil = Surf.Get("dirt", "#4D3A29", 1); var hedge = Surf.Get("grass", "#4F6B38"); var wood = Look.Wood("#8A5F3C", 1); var iron = Shapes.Mat(Shapes.Hex("#2E3238"), 0.5f); var water = Shapes.Mat(Shapes.Hex("#2F7F95"), 0.95f);
            void Band(float x0, float z0, float x1, float z1) => k.Ground(band, Rect.MinMaxRect(c.x + x0, c.z + z0, c.x + x1, c.z + z1), 0.035f);
            foreach (float x in new[] { -21f, -9f, 9f, 21f }) Band(x - 0.3f, -21, x + 0.3f, 37); foreach (float z in new[] { 14f, 23f, 32f }) Band(-26.5f, z - 0.3f, 26.5f, z + 0.3f);
            foreach (float x in new[] { -15f, 15f }) foreach (float z in new[] { 18.5f, 27.5f })
            {
                var at = c + V(x, 0.02f, z); k.Cyl(curb, at, 2.1f, 0.5f, 32); k.Cyl(soil, at + V(0, 0.5f, 0), 1.8f, 0.02f, 28);
                for (int i = 0; i < 10; i++) { float a = i * 0.628f; k.Dome(hedge, at + V(Mathf.Cos(a) * 1.3f, 0.48f, Mathf.Sin(a) * 1.3f), 0.42f, 0.45f + i % 3 * 0.07f, 9, 4); }
                Catalog.Spawn(backdrop, new[] { x * z > 0 ? "CommonTree_2" : "CommonTree_4", "tree-large" }, at + V(0, 0.45f, 0), x * 3 + z * 11, V(4.6f, 7.4f, 4.6f), true, "Plaza tree");
                foreach (int e in new[] { -1, 1 }) { k.Box(wood, at + V(e * 3.1f, 0.44f, 0), V(0.5f, 0.07f, 1.9f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) k.Box(iron, at + V(e * 3.1f, 0.2f, f * 0.7f), V(0.42f, 0.42f, 0.07f)); }
            }
            // A round pool in the middle with a jet in it.
            var mid = c + V(0, 0.02f, 23); k.Ring(curb, mid, 4.2f, 0.45f, 48); k.Ring(curb, mid, 3.8f, 0.45f, 48, 0, 360, true); for (int i = 0; i < 48; i++) { float a = i * 7.5f * Mathf.Deg2Rad; k.Box(curb, mid + V(Mathf.Cos(a) * 4, 0.47f, Mathf.Sin(a) * 4), V(0.46f, 0.06f, 0.56f), -i * 7.5f); }
            k.Cyl(water, mid, 3.82f, 0.34f, 40); k.Cyl(curb, mid, 0.9f, 0.62f, 24); k.Cyl(water, mid, 0.72f, 0.66f, 24);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var at = c + V(e * 25.4f, 0.02f, 13 + i * 9); k.Block(curb, at, V(1.3f, 0.5f, 6.4f)); for (int j = 0; j < 8; j++) k.Dome(hedge, at + V(0, 0.46f, -2.8f + j * 0.8f), 0.56f, 0.6f + (i + j) % 3 * 0.05f, 9, 4); }
            var lit = new Kit(); var bulb = Shapes.Glow(Shapes.Hex("#FFE2B0")); foreach (float x in new[] { -9f, 9f }) foreach (float z in new[] { 14f, 23f, 32f }) { var at = c + V(x, 0, z); k.Cyl(iron, at, 0.14f, 0.3f, 12); k.Tube(iron, at, at + V(0, 3.6f, 0), 0.055f, 8); k.Cyl(iron, at + V(0, 3.98f, 0), 0.24f, 0.06f, 14); lit.Cyl(bulb, at + V(0, 3.6f, 0), 0.15f, 0.38f, 12); }
            k.Build(backdrop, "Plaza dressing", false, true); foreach (var r in lit.Build(backdrop, "Plaza lamps", false, true).GetComponentsInChildren<Renderer>()) cityGlow.Add(r);
        }

        /// Where the outside sits for a (possibly fractional, mid-ride) floor.
        public void TowerLevel(float level)
        {
            if (backdrop == null) return;
            backdrop.gameObject.SetActive(true);
            // The town's shadow map ends long before this city, so leave it out while you're up here.
            var shade = Shader.GetGlobalVector("_CityShadeAt"); if (shade.w > 0) { townShade = shade; shade.w = 0; Shader.SetGlobalVector("_CityShadeAt", shade); }
            float drop = (level - 1) * Facade.Storey;
            backdrop.localPosition = V(0, -drop - 0.12f, 0);   // a hair under the floor so the plaza never shows through it
            // The tower goes with it. On a floor it is let down whole floors at a time, so that it ends under your feet and its
            // windows stay in line; riding, it stands where it stands, with the roof on.
            WakeTower(TowerKind); CableLength(level); CabShows(level);
            if (TowerKind < 0) return;
            bool pool = pit.width > 0;
            tallBody[TowerKind].localPosition = V(0, riding ? 0 : -(25 - Mathf.Round(level)) * Facade.Storey - (pool ? PitDeep + 0.3f : 0), 0);   // a pool hangs below its floor
            tallBody[TowerKind].gameObject.SetActive(riding || level > 1.02f); tallCrown[TowerKind].gameObject.SetActive(riding);
        }

        /// The city outside is only there while you're in a tower; other rooms would see it through their windows.
        public void TowerAway()
        {
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            if (townShade.w > 0) { Shader.SetGlobalVector("_CityShadeAt", townShade); townShade = Vector4.zero; }
            riding = false; if (cabLamp != null) cabLamp.enabled = false;
        }

        /// The ride: the floor is hidden behind the shut doors, and the tower and the city move.
        public void TowerRide(bool on, float level)
        {
            if (on) DressStreet();
            riding = on;
            if (FloorRoot != null) FloorRoot.gameObject.SetActive(!on);
            TowerLevel(level);
        }

        public void CabDoors(float open)
        {
            if (CabDoorL == null) return;
            CabDoorL.position = P(14 - CabGap / 2 - 0.015f - open * 0.93f, 0.005f, 18.24f);
            CabDoorR.position = P(14 + CabGap / 2 + 0.015f + open * 0.93f, 0.005f, 18.24f);
        }

        public void TowerDaylight(float dark)
        {
            Facade.SetDark(dark); cabDark = dark > 0.3f;
            bool on = dark > 0.3f;
            foreach (var r in cityGlow) if (r != null && r.enabled != on) r.enabled = on;
        }

        // ---------- One floor ----------

        Kit lowWalls, tallWalls;   // this floor's walls while it is being built: up to waist height, and the rest
        Material coreMat;          // what the elevators and the stairs are clad in

        /// Clears the last floor and builds this one. Life adds the acts afterwards.
        public void BuildTowerFloor(int kind, int floor, RealtySave r)
        {
            if (FloorRoot != null) { FloorRoot.gameObject.SetActive(false); Destroy(FloorRoot.gameObject); }
            TowerKind = kind; OnFloor = floor;
            Things.Clear(); People.Clear(); St.Clear(); Crew.Clear(); Units.Clear(); Folk.Clear(); Targets.Clear();
            Boss = Exit = Coffee = Snacks = Restroom = null;
            Grid = TowerGrid();
            var keep = root;
            FloorRoot = new GameObject("Floor " + floor).transform;
            FloorRoot.SetParent(keep, false);
            root = FloorRoot;
            rooms.Clear();
            Town.Fit.Look = TowerDecor(kind, floor);
            lowWalls = new Kit { Chart = true }; tallWalls = new Kit { Chart = true };
            try
            {
                Plate(kind, floor);
                if (kind == 0) HaldenFloor(floor, r); else if (kind == 1) VantageFloor(floor, r); else HighriseFloor(kind, floor);
                ElevatorLobby(kind, floor);
                StairsAndWindows(kind, floor);
                DressTower(kind, floor);
                // Squares the furniture claims but hardly reaches (see OpenSquares).
                if (kind == 0 && floor == 9) foreach (var (x, z) in new[] { (8.5f, 12.5f), (9.5f, 11.5f) }) Grid.Free(HouseGrid.ToCell(P(x, 0, z)));
                if (kind == 1 && floor == 2) Grid.Free(HouseGrid.ToCell(P(16.5f, 0, 2.5f)));
                // The walls of a floor are one shape, not a hundred.
                if (lowWalls.Verts > 0) lowWalls.Build(root, "Walls", true, true);
                if (tallWalls.Verts > 0) Skin.Tall.Add(tallWalls.Build(root, "Upper walls", true, true));
            }
            finally { root = keep; lowWalls = tallWalls = null; }
            TowerLevel(floor);
        }

        /// The floor slab, outer glass walls, the core around the elevator and the lights.
        void Plate(int kind, int floor)
        {
            bool roof = floor == 25;
            var frame = Shapes.Mat(Shapes.Hex(kind == 1 ? "#C8B89A" : kind == 0 ? "#3A3F4C" : Town.TowerStyles[kind].stone), 0.5f);
            var core = coreMat = kind == 0 ? Surf.Get("timber", "#5A3F2C") : Surf.Get("marble", kind == 1 ? "#CFC0A4" : kind == 3 ? "#CBB99E" : "#8E9298");
            pit = PitOf(kind, floor);
            foreach (var r in Around(new Rect(-0.3f, -0.2f, TowerW + 0.6f, PlateD + 0.4f))) Shapes.Box(root, P(r.center.x, -0.28f, r.center.y), V(r.width, 0.55f, r.height), Shapes.Mat(Shapes.Hex("#565C68"), 0.3f), "Slab");
            if (pit.width > 0) PitBelt();
            if (!roof)
            {
                // Side and back curtain walls: low sills, mullions and a top beam, open glass between.
                foreach (var x in new[] { -0.1f, TowerW + 0.1f })
                {
                    Shapes.Box(root, P(x, 0.45f, 9), V(0.2f, 0.9f, PlateD), frame, "Sill");
                    Shapes.Box(root, P(x, 3.05f, 9), V(0.22f, 0.3f, PlateD), frame, "Head");
                    for (float z = 0; z <= PlateD + 0.01f; z += 3) Shapes.Box(root, P(x, 1.6f, z), V(0.14f, 3.2f, 0.14f), frame, "Mullion");
                    Shapes.Box(root, P(x, 1.95f, 9), V(0.03f, 2.0f, PlateD), TowerGlass(), "Glass");
                }
                // Back wall: glass band, but solid around the elevator core.
                Shapes.Box(root, P(6.2f, 0.45f, PlateD + 0.1f), V(12.4f, 0.9f, 0.2f), frame, "Back sill");
                Shapes.Box(root, P(21.8f, 0.45f, PlateD + 0.1f), V(12.4f, 0.9f, 0.2f), frame, "Back sill");
                Shapes.Box(root, P(6.2f, 1.95f, PlateD + 0.1f), V(12.4f, 2.0f, 0.03f), TowerGlass(), "Back glass");
                Shapes.Box(root, P(21.8f, 1.95f, PlateD + 0.1f), V(12.4f, 2.0f, 0.03f), TowerGlass(), "Back glass");
                Shapes.Box(root, P(14, 3.05f, PlateD + 0.1f), V(TowerW + 0.4f, 0.3f, 0.22f), frame, "Back head");
                for (float x = 0; x <= TowerW + 0.01f; x += 3) if (x < 12 || x > 16) Shapes.Box(root, P(x, 1.6f, PlateD + 0.1f), V(0.14f, 3.2f, 0.14f), frame, "Mullion");
                Shapes.Box(root, P(14, 0.12f, -0.08f), V(TowerW + 0.4f, 0.24f, 0.16f), frame, "Front sill");

                // The ceiling, and the glass along the front, both out of the way when you look down from above.
                const float H = 3.7f;
                Skin = Town.Fit.Overhead(root, O, TowerW, PlateD, new Town.RoomLook
                {
                    Ceil = kind == 1 ? "plaster" : "grid", CeilHex = kind == 1 ? "#F3ECDF" : "#EEF0EF", H = H, Lamp = kind != 1 ? "panel" : floor == 1 ? "globe" : "spot", LampHex = "#B8924A", Glow = kind == 1 ? "#FFE6BE" : "#F4F8FF", Power = 0
                });
                inside = new Rect(O.x, O.z, TowerW, PlateD); if (!eyeLevel.Contains(this)) eyeLevel.Add(this);
                var front = new GameObject("Front glass").transform; front.SetParent(Skin.transform, false); front.position = Vector3.zero; Skin.Walls[1] = front.gameObject;
                if (floor > 1) Shapes.Box(front, P(14, 0.45f, -0.08f), V(TowerW + 0.4f, 0.9f, 0.16f), frame, "Sill");
                Shapes.Box(front, P(14, 1.95f, -0.08f), V(TowerW, floor > 1 ? 2.0f : 3.0f, 0.03f), TowerGlass(), "Glass");
                Shapes.Box(front, P(14, 3.33f, -0.08f), V(TowerW + 0.4f, 0.85f, 0.2f), frame, "Head");
                for (float x = 0; x <= TowerW + 0.01f; x += 2.8f) if (floor > 1 || Mathf.Abs(x - 14) > 1.5f) Shapes.Box(front, P(x, 1.6f, -0.08f), V(0.12f, 3.2f, 0.16f), frame, "Mullion");
                // Close the walls up to the ceiling.
                foreach (var x in new[] { -0.1f, TowerW + 0.1f }) UpperWall(P(x, 3.45f, 9), V(0.22f, 0.5f, PlateD), frame);
                UpperWall(P(14, 3.45f, PlateD + 0.1f), V(TowerW + 0.4f, 0.5f, 0.22f), frame);
            }
            else
            {
                Skin = null;
                // A glass parapet all the way round.
                foreach (var (p, s) in new[] { (P(14, 0.55f, -0.05f), V(TowerW, 1.1f, 0.05f)), (P(-0.05f, 0.55f, 9), V(0.05f, 1.1f, PlateD)), (P(TowerW + 0.05f, 0.55f, 9), V(0.05f, 1.1f, PlateD)), (P(6.2f, 0.55f, PlateD + 0.05f), V(12.4f, 1.1f, 0.05f)), (P(21.8f, 0.55f, PlateD + 0.05f), V(12.4f, 1.1f, 0.05f)) })
                {
                    Shapes.Box(root, p, s, TowerGlass(), "Parapet");
                    Shapes.Box(root, p + Vector3.up * 0.57f, s + V(0.06f, -s.y + 0.08f, 0.06f), frame, "Rail");
                }
            }
            // The elevator core: walls either side of the cab door, a metal portal round it and lines of trim.
            var portal = Shapes.Mat(Shapes.Hex(kind == 1 ? "#B8924A" : "#8F969C"), 0.8f); var joint = Shapes.Mat(Shapes.Hex("#4A443B"), 0.3f); var ck = new Kit { Chart = true }; const float face = PlateD - 0.3f;
            foreach (int e in new[] { -1, 1 })
            {
                ck.Box(core, P(14 + e * 1.55f, 1.6f, PlateD - 0.1f), V(1.1f, 3.2f, 0.4f)); foreach (var y in new[] { 0.85f, 1.7f, 2.55f }) ck.Box(joint, P(14 + e * 1.55f, y, face), V(1.102f, 0.008f, 0.006f));
                ck.Box(portal, P(14 + e * 1.0f, 1.25f, PlateD - 0.11f), V(0.08f, 2.5f, 0.44f)); ck.Box(portal, P(14 + e * 1.58f, 0.07f, face - 0.005f), V(1.06f, 0.14f, 0.02f));
            }
            ck.Box(core, P(14, 2.85f, PlateD - 0.1f), V(2.0f, 0.7f, 0.4f), 0, 0.5f, true, true); ck.Box(portal, P(14, 2.5f, PlateD - 0.11f), V(2.08f, 0.08f, 0.44f), 0, 0.5f, true, true); ck.Box(portal, P(14, 0.006f, PlateD + 0.05f), V(1.92f, 0.012f, 0.3f));
            ck.Build(root, "Elevator core", true, true);
            BlockRect(11.9f, PlateD - 0.4f, 13, PlateD);
            BlockRect(15, PlateD - 0.4f, 16.1f, PlateD);
            if (!roof) TowerLights(kind == 1 ? 0.7f : 0.25f);
        }

        /// The top of a wall, shown only from inside; from above it would hide the room.
        void UpperWall(Vector3 at, Vector3 size, Material m)
        {
            if (Skin == null) return;
            // Rooms outside the towers use this too, and they have no shared wall shape.
            if (tallWalls != null) tallWalls.Box(m, at, size, 0, 0.5f, true, true);
            else Skin.Tall.Add(Shapes.Box(root, at, size, m, "Upper wall"));
        }

        void TowerLights(float warmth)
        {
            var tint = Color.Lerp(Shapes.Hex("#F4F8FF"), Shapes.Hex("#FFE8C8"), warmth);
            foreach (var p in new[] { V(5, 3.1f, 4), V(14, 3.1f, 4), V(23, 3.1f, 4), V(5, 3.1f, 12.5f), V(23, 3.1f, 12.5f), V(14, 3.1f, 11) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 11; l.intensity = 0.9f; l.color = tint; l.shadows = LightShadows.None;
            }
        }

        /// The landing in front of the cab: the call button, the floor number and a bench.
        void ElevatorLobby(int kind, int floor)
        {
            foreach (var x in new[] { 12.2f, 15.8f }) UpperWall(P(x, 3.45f, PlateD - 0.1f), V(0.6f, 0.5f, 0.4f), coreMat);
            UpperWall(P(14, 3.45f, PlateD - 0.1f), V(3.0f, 0.5f, 0.4f), coreMat);
            var panel = Group("Call panel", V(15.5f, 1.15f, PlateD - 0.33f));
            Shapes.Box(panel.transform, V(0, 0, 0), V(0.22f, 0.36f, 0.04f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.6f), "Plate");
            Shapes.Cylinder(panel.transform, V(0, 0.07f, -0.03f), V(0.07f, 0.01f, 0.07f), Shapes.Glow(Shapes.Hex("#DDE6F2")), "Up").transform.rotation = Quaternion.Euler(90, 0, 0);
            Shapes.Cylinder(panel.transform, V(0, -0.07f, -0.03f), V(0.07f, 0.01f, 0.07f), Shapes.Glow(Shapes.Hex("#DDE6F2")), "Down").transform.rotation = Quaternion.Euler(90, 0, 0);
            var t = MakeThing(panel, "elevator", "Elevator", V(15.5f, 0, 16.7f), 0);
            var box = panel.GetComponent<BoxCollider>(); box.size = V(4.4f, 2.8f, 0.8f); box.center = V(-1.5f, 0.2f, 0);
            t.Touch = CallButton;
            CallPanel = t;
            Town.Sign(P(14, 2.95f, PlateD - 0.32f), 180, floor == 1 ? "LOBBY" : floor.ToString(), kind == 1 ? "#7A5C2E" : kind == 0 ? "#1B2133" : Town.TowerStyles[kind].stone, 1.1f, 0.42f, root);
        }

        // ---------- Furniture helpers ----------

        /// A desk with a screen and keyboard, and maybe someone typing at it.
        Avatar Desk(Vector3 at, float yaw, int seed, bool sitter, string screens = "computerScreen", bool two = false)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            Put(new[] { "desk", "table" }, at, yaw + 180, V(1.4f, 0.76f, 0.75f));
            var back = rot * V(0, 0, 0.2f);
            Put(new[] { screens, "computerScreen" }, at + back + V(0, 0.76f, 0) + (two ? rot * V(-0.3f, 0, 0) : Vector3.zero), yaw + 180, V(0.6f, 0.4f, 0.16f), false);
            if (two) Put(new[] { screens, "computerScreen" }, at + back + V(0, 0.76f, 0) + rot * V(0.32f, 0, 0), yaw + 192, V(0.6f, 0.4f, 0.16f), false);
            var kb = at + rot * V(0, 0, -0.12f) + V(0, 0.77f, 0);
            Put(new[] { "computerKeyboard" }, kb, yaw, V(0.45f, 0.03f, 0.15f), false);
            Put(new[] { "computerMouse" }, at + rot * V(0.35f, 0, -0.12f) + V(0, 0.77f, 0), yaw, V(0.06f, 0.03f, 0.1f), false);
            var chair = at + rot * V(0, 0, -0.75f);
            Put(new[] { "chairDesk", "chair" }, chair, yaw, V(0.6f, 1.0f, 0.6f), false);
            Grid.Block(HouseGrid.ToCell(O + chair));
            if (!sitter) return null;
            string[] models = { "Suit_Male", "Suit_Female", "Casual2_Female", "Casual3_Male", "Casual_Male", "Casual2_Male", "Casual3_Female", "Worker_Female", "Casual_Bald" };
            var a = Person("worker" + seed + "_" + Mathf.RoundToInt(at.x * 10 + at.z), "Worker", models[Mathf.Abs(seed) % models.Length], seed % 6, (seed * 3) % 8, (seed * 5) % 11, seed % 7, chair, yaw, true);
            var g = a.gameObject.AddComponent<Gesture>();
            g.Set(seed % 5 == 0 ? Gesture.Kind.Call : Gesture.Kind.Type, O + kb, true);
            Folk.Add(a);
            return a;
        }

        /// Someone standing about, doing something with their hands.
        Avatar Stander(string id, string model, int seed, Vector3 at, float yaw, Gesture.Kind kind = Gesture.Kind.None, Vector3? touch = null, Groove.Mode groove = Groove.Mode.Off)
        {
            var a = Person(id, id, model, seed % 6, (seed * 3) % 8, (seed * 5) % 11, seed % 7, at, yaw, false);
            if (kind != Gesture.Kind.None) a.gameObject.AddComponent<Gesture>().Set(kind, touch, true);
            if (groove != Groove.Mode.Off) a.gameObject.AddComponent<Groove>().Now = groove;
            Folk.Add(a);
            return a;
        }

        /// Someone sitting (on a sofa, at a table).
        Avatar Sitter(string id, string model, int seed, Vector3 at, float yaw, Gesture.Kind kind = Gesture.Kind.None, Vector3? touch = null, float seat = 0.45f)
        {
            var a = Person(id, id, model, seed % 6, (seed * 3) % 8, (seed * 5) % 11, seed % 7, at, yaw, true, seat);
            if (kind != Gesture.Kind.None) a.gameObject.AddComponent<Gesture>().Set(kind, touch, true);
            Folk.Add(a);
            return a;
        }

        void Plant(Vector3 at, float h = 1.3f) => Put(new[] { "pottedPlant", "plantSmall1" }, at, at.x * 40, V(0.6f, h, 0.6f));

        void Lounge(Vector3 at, float yaw, string sofa = "loungeSofa")
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            Put(new[] { sofa, "loungeSofa" }, at, yaw + 180, V(2.0f, 0.85f, 0.9f));
            Put(new[] { "tableCoffeeGlass", "tableCoffee" }, at + rot * V(0, 0, -1.1f), yaw, V(1.1f, 0.4f, 0.6f));
            Rug(at + rot * V(0, 0.01f, -0.9f), V(2.6f, 0.01f, 2.2f), "#6E6A7A");
        }

        Thing Spot(string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face, Vector3? touch = null)
        {
            var g = Group(title, at);
            var box = g.AddComponent<BoxCollider>(); box.size = size; box.center = V(0, size.y / 2, 0);
            var t = MakeThing(g, id, title, stand, face);
            if (touch.HasValue) t.Touch = O + touch.Value;
            return t;
        }

        void Wall(float x0, float z0, float x1, float z1, Material m, float h = 2.6f)
        {
            var c = V((x0 + x1) / 2, h / 2, (z0 + z1) / 2);
            if (m == towerGlass) Glass(c, V(x1 - x0, h, z1 - z0));
            else if (lowWalls != null && h < 1.6f) CubePanel(x0, z0, x1, z1, h);
            else if (lowWalls != null) lowWalls.Box(m, O + c, V(Mathf.Max(0.12f, x1 - x0), h, Mathf.Max(0.12f, z1 - z0)));
            else Shapes.Box(root, O + c, V(Mathf.Max(0.12f, x1 - x0), h, Mathf.Max(0.12f, z1 - z0)), m, "Partition");
            if (Id == "tower" && h >= 2.2f && Skin != null && m != towerGlass) UpperWall(O + V(c.x, (h + Skin.H) / 2, c.z), V(Mathf.Max(0.12f, x1 - x0), Skin.H - h, Mathf.Max(0.12f, z1 - z0)), m);
            if (lowWalls != null && h >= 2.2f && m != towerGlass) Baseboard(x0, z0, x1, z1);
            WallOff(x0, z0, x1, z1);
        }

        /// Keeps you from walking through a wall, and leaves every doorway in it open. The floor is walked
        /// in one-meter squares, so a square only counts as wall where the wall covers its middle: blocking
        /// every square a wall touches shut all the doorways that don't start on a whole meter.
        void WallOff(float x0, float z0, float x1, float z1)
        {
            bool alongX = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
            float at = alongX ? (z0 + z1) / 2 : (x0 + x1) / 2, a = alongX ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1), b = alongX ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1);
            int line = Mathf.RoundToInt(at); bool between = Mathf.Abs(at - line) < 0.12f;   // it runs between two rows of squares
            for (int i = Mathf.CeilToInt(a - 0.5f); i + 0.5f <= b; i++)
            {
                Vector2Int Cell(int across) => new Vector2Int((int)O.x + (alongX ? i : across), (int)O.z + (alongX ? across : i));
                if (between) Grid.SetWall(Cell(line - 1), Cell(line), true); else Grid.Block(Cell(Mathf.FloorToInt(at)));
            }
        }

        void Label(Vector3 at, float yaw, string text, string color, float w = 3.2f, float h = 0.5f) => Town.Sign(O + at, yaw, text, color, w, h, root);
    }
}
