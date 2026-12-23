using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The inside of Hearth Kitchen, Wrench & Co., Maple Clinic or Maple Police: an 18 by 12
    /// meter room with the stations you work at, your boss and coworkers, a staff corner
    /// and the door back out to Main Street. Built away from town like the office.
    public partial class Workplace : MonoBehaviour
    {
        public float W { get; private set; } = 18;
        public float D { get; private set; } = 12;
        public string Id { get; private set; }
        public Vector3 O { get; private set; }
        public HouseGrid Grid { get; private set; }
        public readonly List<Thing> Things = new List<Thing>();
        public readonly Dictionary<string, Avatar> People = new Dictionary<string, Avatar>();
        public readonly Dictionary<string, Thing> St = new Dictionary<string, Thing>();   // stations by id
        public readonly List<Thing> Crew = new List<Thing>();
        public Thing Boss, Exit, Coffee, Snacks, Restroom;
        public Vector3 Entry => entryAt ?? O + new Vector3(1.4f, 0, 2.2f);
        public Vector3 Center => centerAt ?? O + new Vector3(W / 2, 0, D / 2 + 0.4f);
        Vector3? entryAt, centerAt;   // rooms that aren't one plain box (the hideout and its tunnel)
        public Rect Bounds => Id == "tower" ? new Rect(O.x - 2, O.z - 2, W + 4, PlateD + 4) : new Rect(O.x + 2, O.z + 1, W - 4, D - 3);
        Material windows;
        Transform root;

        /// Interiors are built far away from the drivable world. The town, Maple City and
        /// Skyline Downtown (whose I-5 ring reaches z 485) all sit south of z 500, so every
        /// interior is lifted to z 1400+, out of sight of any street. (At 200 they used to
        /// sit open-roofed in the middle of downtown.)
        public const float Lift = 1400;

        public static Workplace Build(Transform parent, string id, Vector3 origin)
        {
            var go = new GameObject("Workplace " + id);
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Workplace>();
            origin.z += Lift;   // interiors sit far north of downtown, clear of every street
            w.root = go.transform; w.Id = id; w.O = origin;
            if (id == "club") { w.W = ClubW; w.D = ClubD; }
            if (id == "lounge") { w.W = LoungeW; w.D = LoungeD; }
            if (id == "bowl") { w.W = BowlW; w.D = BowlD; }
            if (id == "gunroom") { w.W = HideTunnel + HideW; w.D = HideD; }
            if (id == "tower") { w.W = TowerW; w.D = TowerD; }
            if (id == "army") { w.W = CampW; w.D = CampD; }
            if (id == "airport") { w.W = AirHallW; w.D = AirHallD; }
            if (id == "greathall") { w.W = HallW; w.D = HallD; }
            if (id == "airhotel") { w.W = HotelW; w.D = HotelD; }
            if (id.StartsWith("concourse")) { w.W = ConW; w.D = ConD; }
            if (id == "airbridge") { w.W = BridgeW; w.D = BridgeD; }
            if (id == "airtrain") { w.W = TrainW; w.D = TrainD; }
            if (id == "citytrain") { w.W = CityW; w.D = CityD; }
            if (id == "towercab") { w.W = CabW; w.D = CabW; }
            if (id == "cabin") { w.W = CabinW; w.D = CabinD; }
            w.Grid = new HouseGrid((int)origin.x, (int)origin.z, (int)w.W, (int)w.D);
            for (int x = 0; x < w.W; x++) for (int z = 0; z < w.D; z++) w.Grid.SetFloor(new Vector2Int((int)origin.x + x, (int)origin.z + z), true);
            switch (id)
            {
                case "chef": w.Kitchen(); break;
                case "mechanic": w.Garage(); break;
                case "medical": w.Clinic(); break;
                case "police": w.Station(); break;
                case "pharmacy": w.Pharmacy(); break;
                case "guns": w.Outfitters(); break;
                case "villa": w.VillaInside(); break;
                case "vault": w.Vault(); break;
                case "gunroom": w.GunRoom(); break;
                case "club": w.Club(); break;
                case "lounge": w.Lounge(); break;
                case "cottage": w.CottageInside(); break;
                case "bowl": w.Bowling(); break;
                case "tower": w.TowerBase(); break;
                case "army": w.Camp(); break;
                case "biz": w.BizRoom(); break;
                case "airport": w.Terminal(); break;
                case "greathall": w.GreatHall(); break;
                case "airhotel": w.HotelInside(); break;
                case "concourse0": case "concourse1": case "concourse2": w.steps = w.ConcourseSteps(); break;
                case "airbridge": w.steps = w.BridgeSteps(); break;
                case "airtrain": w.steps = w.TrainSteps(); break;
                case "citytrain": w.steps = w.CitySteps(); break;
                case "towercab": w.TowerCab(); break;
                case "cabin": w.Cabin(); break;
            }
            return w;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);

        // ---------- Helpers ----------

        GameObject Put(string[] names, Vector3 local, float facing, Vector3 size, bool block = true)
        {
            var go = Catalog.Spawn(root, names, O + local, facing + 180, size, true, names[0]);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (block) Block(local, facing, size);
            return go;
        }

        /// Models from the car and food packs face +Z, so no flip.
        GameObject Model(string[] names, Vector3 local, float facing, Vector3 size, bool block = true)
        {
            var go = Catalog.Spawn(root, names, O + local, facing, size, true, names[0]);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (block) Block(local, facing, size);
            return go;
        }

        void Block(Vector3 local, float facing, Vector3 size)
        {
            var at = O + local;
            var rot = Quaternion.Euler(0, facing, 0);
            for (int x = Mathf.FloorToInt(at.x - 3); x <= at.x + 3; x++)
                for (int z = Mathf.FloorToInt(at.z - 3); z <= at.z + 3; z++)
                {
                    var c = new Vector2Int(x, z);
                    var l = Quaternion.Inverse(rot) * (HouseGrid.ToWorld(c) - new Vector3(at.x, 0, at.z));
                    if (Mathf.Abs(l.x) < size.x / 2 + 0.1f && Mathf.Abs(l.z) < size.z / 2 + 0.1f) Grid.Block(c);
                }
        }

        Thing MakeThing(GameObject go, string id, string title, Vector3 standLocal, float face)
        {
            var t = go.GetComponent<Thing>() ?? go.AddComponent<Thing>();
            t.Id = id; t.Title = title;
            t.Stand = O + standLocal; t.Face = face;
            t.Seat = t.Stand;
            if (go.GetComponent<Collider>() == null)
            {
                var box = go.AddComponent<BoxCollider>();
                var b = Catalog.LocalBounds(go.transform, go.transform);
                box.center = b.center;
                box.size = b.size + Vector3.one * 0.1f;
            }
            Things.Add(t);
            return t;
        }

        Thing Station(GameObject go, string id, string title, Vector3 standLocal, float face)
        {
            var t = MakeThing(go, id, title, standLocal, face);
            St[id] = t;
            return t;
        }

        GameObject Group(string name, Vector3 local)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            g.transform.position = O + local;
            return g;
        }

        Avatar Person(string id, string name, string model, int skin, int hair, int top, int bottom, Vector3 local, float yaw, bool sitting, float seat = 0.48f)
        {
            var a = Avatar.Spawn(root, model, skin, hair, top, bottom, name);
            var at = O + local;
            a.transform.position = sitting ? at + Vector3.up * (seat + Sim.SitLift) : at;
            a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sitting) a.Freeze("sitdown"); else a.Play("idle", false, true);
            var col = a.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.35f;
            People[id] = a;
            if (!sitting) Grid.Block(HouseGrid.ToCell(at));
            return a;
        }

        Thing Mate(string id, string name, string model, int skin, int hair, int top, int bottom, Vector3 local, float yaw, Vector3 standLocal, float face)
        {
            var a = Person(id, name, model, skin, hair, top, bottom, local, yaw, false);
            var t = MakeThing(a.gameObject, id, name, standLocal, face);
            Crew.Add(t);
            return t;
        }

        /// Slab, floor, the cut-away walls with a window band at the back, the exit door,
        /// the staff corner and the lights.
        void Shell(string floorKind, string floorA, string floorB, string wallColor, string trimColor, string name, string signColor, float lightWarmth, bool staff = true)
        {
            var wall = Look.Paint(wallColor);
            var trim = Shapes.Mat(Shapes.Hex(trimColor), 0.5f);
            Shapes.Box(root, P(W / 2, -0.26f, D / 2), V(W + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.3f), "Slab");
            var floor = floorKind == "tile" ? Look.Tile(floorA, floorB, 0.6f) : floorKind == "wood" ? Look.Wood(floorA, 1) : Look.Carpet(floorA);
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0.0f, floor, "Floor");
            Shapes.Box(root, P(-0.1f, 1.6f, D / 2), V(0.2f, 3.2f, D + 0.2f), wall, "Left wall");
            Shapes.Box(root, P(W + 0.1f, 1.6f, D / 2), V(0.2f, 3.2f, D + 0.2f), wall, "Right wall");
            Shapes.Box(root, P(W / 2, 0.12f, -0.08f), V(W + 0.4f, 0.24f, 0.16f), trim, "Front sill");
            Shapes.Box(root, P(W / 2, 0.45f, D + 0.1f), V(W + 0.4f, 0.9f, 0.2f), wall, "Back wall low");
            Shapes.Box(root, P(W / 2, 3.0f, D + 0.1f), V(W + 0.4f, 0.4f, 0.2f), wall, "Back wall top");
            windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            Shapes.Box(root, P(W / 2, 1.85f, D + 0.14f), V(W, 1.9f, 0.06f), windows, "Windows");
            for (float x = 0; x <= W + 0.01f; x += 3) Shapes.Box(root, P(x, 1.85f, D + 0.06f), V(0.12f, 1.9f, 0.1f), trim, "Mullion");
            Shapes.Box(root, P(W / 2, 0.92f, D + 0.02f), V(W, 0.06f, 0.18f), trim, "Window sill");
            if (name != null) Town.Sign(P(W / 2, 2.6f, D - 0.03f), 180, name, signColor, 3.6f, 0.6f, root);

            // The door out, on the left wall by the entrance.
            var door = Group("Exit door", V(0.05f, 0, 2.2f));
            Shapes.Box(door.transform, V(0, 1.1f, 0), V(0.08f, 2.2f, 1.1f), Look.Wood("#8C6646", 1), "Door");
            Shapes.Box(door.transform, V(0.02f, 2.3f, 0), V(0.1f, 0.18f, 1.4f), trim, "Frame");
            Shapes.Box(door.transform, V(0.07f, 1.05f, 0.4f), V(0.05f, 0.05f, 0.16f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Handle");
            Shapes.RoundedBox(door.transform, V(0.08f, 2.62f, 0), V(0.04f, 0.2f, 0.6f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Exit sign", false, 0.02f);
            Exit = MakeThing(door, "exit", "Door to Main Street", V(1.1f, 0, 2.2f), 270);
            Rug(V(1.5f, 0.012f, 2.2f), V(1.4f, 0.01f, 1.8f), "#5A4A3C");

            // Staff corner at the back left: coffee, a snack fridge and the restroom door.
            if (staff) StaffCorner();
            ShellLights(lightWarmth);
        }

        void StaffCorner()
        {
            Put(new[] { "kitchenCabinet" }, V(0.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "kitchenCabinet" }, V(1.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            var machine = Put(new[] { "kitchenCoffeeMachine" }, V(0.7f, 0.9f, 11.55f), 180, V(0.4f, 0.45f, 0.35f), false);
            Coffee = MakeThing(machine, "coffee", "Coffee machine", V(0.8f, 0, 10.4f), 0);
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(2.8f, 0, 11.45f), 180, V(0.8f, 1.1f, 0.75f));
            Snacks = MakeThing(fridge, "snacks", "Staff fridge", V(2.8f, 0, 10.4f), 0);
            var rr = Group("Restroom", V(0.06f, 0, 6.6f));
            Shapes.Box(rr.transform, V(0, 1.05f, 0), V(0.08f, 2.1f, 0.95f), Look.Wood("#B98A5E", 1), "Door");
            Shapes.Box(rr.transform, V(0.06f, 1.7f, 0), V(0.03f, 0.22f, 0.22f), Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f), "Sign");
            Restroom = MakeThing(rr, "restroom", "Restroom", V(1.0f, 0, 6.6f), 270);
        }

        void ShellLights(float lightWarmth)
        {
            var tint = Color.Lerp(Shapes.Hex("#F4F8FF"), Shapes.Hex("#FFE8C8"), lightWarmth);
            foreach (var p in new[] { V(4.5f, 3.1f, 4), V(13.5f, 3.1f, 4), V(4.5f, 3.1f, 9.5f), V(13.5f, 3.1f, 9.5f), V(9, 3.1f, 7) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 10; l.intensity = 0.95f; l.color = tint; l.shadows = LightShadows.None;
            }
        }

        void Rug(Vector3 local, Vector3 size, string color) =>
            Shapes.RoundedBox(root, O + local, size, Shapes.Mat(Shapes.Hex(color), 0.1f), "Mat", false, 0.02f);

        void Glass(Vector3 local, Vector3 size)
        {
            Shapes.Box(root, O + local, size, Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f), "Glass");
            Shapes.Box(root, O + local + Vector3.up * (size.y / 2 + 0.02f), new Vector3(size.x + 0.04f, 0.05f, size.z + 0.04f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Frame");
        }

        /// A low wall along x (at row z) from x0 to x1, leaving the cells in gaps open.
        void WallX(int z, int x0, int x1, params int[] gaps)
        {
            for (int x = x0; x < x1; x++) if (System.Array.IndexOf(gaps, x) < 0) Grid.SetWall(new Vector2Int((int)O.x + x, (int)O.z + z - 1), new Vector2Int((int)O.x + x, (int)O.z + z), true);
        }

        void WallZ(int x, int z0, int z1, params int[] gaps)
        {
            for (int z = z0; z < z1; z++) if (System.Array.IndexOf(gaps, z) < 0) Grid.SetWall(new Vector2Int((int)O.x + x - 1, (int)O.z + z), new Vector2Int((int)O.x + x, (int)O.z + z), true);
        }

        public void Daylight(float dark) { if (Id == "army") CampDaylight(dark); if (TowerKind >= 0 || Id == "tower") TowerDaylight(dark); if (windows != null) Shapes.SetColor(windows, Color.Lerp(Shapes.Hex("#CBE8F7"), Shapes.Hex("#1E2A50"), dark)); }

        // ---------- Hearth Kitchen ----------

        void Kitchen()
        {
            Shell("tile", "#F1ECE4", "#D9CFC2", "#F3E6D3", "#5B3A29", "Hearth Kitchen", "#C9452F", 0.8f);
            // Warm wood dining room up front, kitchen tile behind the pass.
            Look.Ground(root, new Rect(O.x + 7, O.z, 11, 5.6f), 0.005f, Look.Wood("#A8774E", 1), "Dining floor");
            // The pass: a long counter with a heat lamp between the kitchen and the dining room.
            var pass = Group("Pass", V(9.5f, 0, 6.2f));
            foreach (var x in new[] { -1.5f, -0.5f, 0.5f, 1.5f }) Put(new[] { "kitchenBar", "kitchenCabinet" }, V(9.5f + x, 0, 6.2f), 0, V(1.0f, 1.0f, 0.7f));
            Shapes.Box(pass.transform, V(0, 1.75f, 0), V(4.0f, 0.08f, 0.5f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.6f), "Heat lamp");
            Shapes.Box(pass.transform, V(0, 1.7f, 0), V(3.8f, 0.03f, 0.35f), Shapes.Glow(Shapes.Hex("#FFB25A")), "Lamp glow");
            foreach (var x in new[] { -1.9f, 1.9f }) Shapes.Box(pass.transform, V(x, 1.38f, 0), V(0.05f, 0.7f, 0.05f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.9f), "Post");
            Model(new[] { "pie" }, V(8.6f, 1.02f, 6.2f), 0, V(0.34f, 0.12f, 0.34f), false);
            Model(new[] { "sandwich" }, V(10.1f, 1.02f, 6.2f), 0, V(0.3f, 0.14f, 0.3f), false);
            var tl = new GameObject("Lamp light").AddComponent<Light>();
            tl.transform.SetParent(root, false); tl.transform.position = P(9.5f, 1.5f, 6.2f);
            tl.type = LightType.Point; tl.range = 3.5f; tl.intensity = 1.2f; tl.color = Shapes.Hex("#FFB25A"); tl.shadows = LightShadows.None;
            Station(pass, "pass", "The pass", V(9.5f, 0, 7.2f), 180);

            // The line along the back wall: two stoves under a hood, the fridge and the prep counter.
            var stove = Put(new[] { "kitchenStove", "kitchenStoveElectric" }, V(7.6f, 0, 11.5f), 180, V(1.0f, 0.95f, 0.8f));
            Put(new[] { "kitchenStoveElectric", "kitchenStove" }, V(8.6f, 0, 11.5f), 180, V(1.0f, 0.95f, 0.8f));
            Put(new[] { "hoodLarge", "hoodModern" }, V(8.1f, 1.75f, 11.6f), 180, V(2.0f, 0.7f, 0.7f), false);
            Model(new[] { "pie" }, V(7.6f, 0.96f, 11.4f), 0, V(0.3f, 0.08f, 0.3f), false);
            Station(stove, "stove", "Stove", V(8.1f, 0, 10.4f), 0);
            Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(5.4f, 0, 11.45f), 180, V(1.1f, 2.0f, 0.8f));
            var prep = Put(new[] { "kitchenCabinetDrawer", "kitchenCabinet" }, V(11.2f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "kitchenCabinet" }, V(12.2f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Shapes.RoundedBox(root, P(11.6f, 0.93f, 11.4f), V(0.9f, 0.04f, 0.45f), Look.Wood("#D8B07A", 1), "Cutting board", false, 0.01f);
            Model(new[] { "carrot" }, V(11.3f, 0.95f, 11.4f), 30, V(0.25f, 0.05f, 0.05f), false);
            Model(new[] { "cheese" }, V(12.1f, 0.92f, 11.45f), 0, V(0.22f, 0.12f, 0.22f), false);
            Model(new[] { "bread", "loaf" }, V(12.5f, 0.92f, 11.45f), 0, V(0.3f, 0.12f, 0.15f), false);
            Station(prep, "prep", "Prep counter", V(11.7f, 0, 10.4f), 0);
            var sink = Put(new[] { "kitchenSink" }, V(14.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "kitchenCabinet" }, V(15.6f, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, P(15.6f, 0.93f + i * 0.025f, 11.45f), V(0.26f, 0.012f, 0.26f), Shapes.Mat(Color.white, 0.7f), "Plate");
            Station(sink, "sink", "Dish pit", V(14.6f, 0, 10.4f), 0);
            // Chef's little desk with the menu book.
            var desk = Put(new[] { "desk", "table" }, V(4.4f, 0, 7.6f), 90, V(1.4f, 0.78f, 0.8f));
            Put(new[] { "chairDesk", "chair" }, V(5.3f, 0, 7.6f), 270, V(0.6f, 1.0f, 0.6f), false);
            Model(new[] { "cup-coffee", "mug" }, V(4.2f, 0.78f, 7.3f), 0, V(0.1f, 0.14f, 0.1f), false);
            Shapes.RoundedBox(root, P(4.4f, 0.8f, 7.8f), V(0.35f, 0.03f, 0.45f), Shapes.Mat(Shapes.Hex("#A33A3A"), 0.3f), "Menu book", false, 0.01f);
            var d = Station(desk, "desk", "Chef's desk", V(5.4f, 0, 7.6f), 270);
            d.Seat = P(5.3f, 0, 7.6f); d.SeatYaw = 270; d.SeatHeight = 0.48f;

            // The dining room: three tables with diners.
            int n = 0;
            foreach (var (x, z) in new[] { (9.0f, 2.4f), (12.4f, 2.4f), (15.6f, 2.4f) })
            {
                Put(new[] { "tableCloth", "table" }, V(x, 0, z), 0, V(1.3f, 0.78f, 1.0f));
                Put(new[] { "chairCushion", "chair" }, V(x - 0.95f, 0, z), 90, V(0.55f, 0.95f, 0.55f), false);
                Put(new[] { "chairCushion", "chair" }, V(x + 0.95f, 0, z), 270, V(0.55f, 0.95f, 0.55f), false);
                Model(new[] { n == 0 ? "pizza-box" : n == 1 ? "cake-birthday" : "croissant" }, V(x, 0.78f, z), 0, V(0.3f, 0.15f, 0.3f), false);
                Shapes.Cylinder(root, P(x + 0.35f, 0.86f, z + 0.25f), V(0.06f, 0.08f, 0.06f), Shapes.Glow(Shapes.Hex("#FFD27A")), "Candle");
                if (n != 1) Person("diner" + n, "Guest", n == 0 ? "Casual2_Female" : "OldClassy_Female", n + 1, n + 2, n + 5, n, V(x - 0.95f, 0, z), 90, true, 0.45f);
                if (n == 1) Person("diner" + n, "Guest", "Casual3_Male", 3, 1, 2, 3, V(x + 0.95f, 0, z), 270, true, 0.45f);
                n++;
            }
            Put(new[] { "pottedPlant" }, V(17.3f, 0, 5.0f), 0, V(0.7f, 1.4f, 0.7f));
            Put(new[] { "pottedPlant" }, V(7.4f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));

            Boss = MakeThing(Person("boss", "Chef Lucia", "Chef_Female", 2, 0, 0, 1, V(12.4f, 0, 7.6f), 200, false).gameObject, "boss", "Chef Lucia Ruiz", V(12.0f, 0, 8.8f), 160);
            Mate("kai", "Kai", "Casual_Male", 1, 2, 0, 1, V(9.8f, 0, 10.6f), 20, V(10.6f, 0, 9.6f), 300);
            Mate("tess", "Tess", "Casual2_Female", 3, 3, 1, 1, V(13.9f, 0, 4.6f), 200, V(13.9f, 0, 3.6f), 0);
        }

        // ---------- Wrench & Co. ----------

        void Garage()
        {
            Shell("tile", "#9EA3AA", "#8D9299", "#D9DCE1", "#2E3340", "Wrench & Co.", "#3B4A63", 0.2f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var steel = Shapes.Mat(Shapes.Hex("#6B7280"), 0.8f);
            var red = Shapes.Mat(Shapes.Hex("#C8322B"), 0.5f);
            // Bay lines painted on the floor.
            foreach (var x in new[] { 3.6f, 8.4f, 9.6f, 14.4f })
                Shapes.Box(root, P(x, 0.012f, 6.2f), V(0.1f, 0.01f, 6.4f), yellow, "Bay line");

            // Lift 1: a car up on a two-post lift.
            var lift = Group("Lift", V(6, 0, 6.2f));
            foreach (var x in new[] { -1.55f, 1.55f })
            {
                Shapes.Box(lift.transform, V(x, 1.4f, 0), V(0.3f, 2.8f, 0.3f), Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.5f), "Post");
                Shapes.Box(lift.transform, V(x * 0.7f, 1.05f, -0.8f), V(1.0f, 0.08f, 0.12f), steel, "Arm");
                Shapes.Box(lift.transform, V(x * 0.7f, 1.05f, 0.8f), V(1.0f, 0.08f, 0.12f), steel, "Arm");
            }
            Model(new[] { "sedan", "suv" }, V(6, 1.1f, 6.2f), 0, V(2.0f, 1.5f, 4.3f), false);
            Block(V(6, 0, 6.2f), 0, V(3.4f, 1, 4.4f));
            Model(new[] { "debris-tire" }, V(4.2f, 0, 8.6f), 0, V(0.7f, 0.25f, 0.7f), false);
            Station(lift, "lift", "Lift 1", V(3.6f, 0, 5.2f), 90);

            // Bay 2: a car on the floor with a jack and a tire off.
            var bay = Group("Bay 2", V(12, 0, 6.2f));
            Model(new[] { "hatchback-sports", "sedan" }, V(12, 0, 6.2f), 0, V(2.0f, 1.4f, 4.1f), false);
            Block(V(12, 0, 6.2f), 0, V(2.2f, 1, 4.3f));
            Model(new[] { "wheel-default", "debris-tire" }, V(13.7f, 0.33f, 7.6f), 90, V(0.25f, 0.66f, 0.66f), false);
            Shapes.RoundedBox(bay.transform, V(-1.5f, 0.12f, -2.6f), V(0.5f, 0.24f, 0.9f), red, "Jack", false, 0.04f);
            Shapes.Cylinder(bay.transform, V(-1.2f, 0.25f, 2.6f), V(0.5f, 0.25f, 0.5f), Shapes.Mat(Shapes.Hex("#1F1F24"), 0.6f), "Oil pan");
            Station(bay, "bay", "Bay 2", V(14.6f, 0, 5.2f), 270);

            // Parts wall along the back: shelves of boxes, tires and a red tool chest.
            var parts = Group("Parts wall", V(8.2f, 0, 11.6f));
            foreach (var x in new[] { 6.6f, 8.2f, 9.8f })
            {
                Put(new[] { "bookcaseOpen", "bookcaseOpenLow" }, V(x, 0, 11.6f), 180, V(1.5f, 2.0f, 0.5f));
                for (int i = 0; i < 3; i++) Model(new[] { "cardboardBoxClosed", "box" }, V(x - 0.45f + i * 0.45f, 0.42f + (i % 2) * 0.7f, 11.6f), 0, V(0.36f, 0.3f, 0.36f), false);
            }
            Station(parts, "parts", "Parts wall", V(8.2f, 0, 10.5f), 0);
            for (int i = 0; i < 4; i++) Model(new[] { "debris-tire", "wheel-dark" }, V(12.6f, 0.0f + i * 0.24f, 11.4f), 0, V(0.7f, 0.25f, 0.7f), false);
            Block(V(12.6f, 0, 11.4f), 0, V(0.8f, 1, 0.8f));
            var chest = Group("Tool chest", V(14.6f, 0, 11.5f));
            Shapes.RoundedBox(chest.transform, V(0, 0.6f, 0), V(1.4f, 1.2f, 0.6f), red, "Chest", false, 0.04f);
            for (int i = 0; i < 4; i++) Shapes.Box(chest.transform, V(0, 0.3f + i * 0.25f, -0.31f), V(1.2f, 0.02f, 0.02f), steel, "Drawer");
            Block(V(14.6f, 0, 11.5f), 0, V(1.4f, 1, 0.6f));

            // Front counter where customers wait.
            var counter = Group("Counter", V(15.4f, 0, 2.6f));
            Put(new[] { "kitchenBar", "desk" }, V(15.4f, 0, 2.6f), 0, V(2.2f, 1.05f, 0.7f));
            Put(new[] { "computerScreen" }, V(15.0f, 1.05f, 2.7f), 180, V(0.5f, 0.4f, 0.15f), false);
            Model(new[] { "cup-coffee", "mug" }, V(16.0f, 1.05f, 2.6f), 0, V(0.1f, 0.14f, 0.1f), false);
            Station(counter, "counter", "Front counter", V(15.4f, 0, 3.6f), 180);
            Person("customer", "Customer", "OldClassy_Female", 1, 5, 4, 0, V(15.4f, 0, 1.4f), 0, false);
            Put(new[] { "chair" }, V(12.6f, 0, 0.7f), 0, V(0.55f, 0.9f, 0.55f), false);
            Put(new[] { "chair" }, V(13.3f, 0, 0.7f), 0, V(0.55f, 0.9f, 0.55f), false);
            Put(new[] { "trashcan" }, V(17.4f, 0, 5.2f), 0, V(0.5f, 0.8f, 0.5f));

            Boss = MakeThing(Person("boss", "Gus", "Casual_Bald", 3, 0, 10, 0, V(16.6f, 0, 8.6f), 230, false).gameObject, "boss", "Gus Moreno", V(15.8f, 0, 7.8f), 50);
            Mate("rae", "Rae", "Worker_Female", 1, 4, 3, 0, V(10.2f, 0, 3.4f), 60, V(10.2f, 0, 2.4f), 0);
        }

        // ---------- Maple Clinic ----------

        void Clinic()
        {
            Shell("tile", "#EEF3F2", "#D5E2E0", "#F4F7F7", "#2E6F6A", "Maple Clinic", "#3FA8A0", 0.1f);
            // Waiting room up front with a reception desk.
            Look.Ground(root, new Rect(O.x, O.z, 11, 4.6f), 0.005f, Look.Carpet("#6FA8A3"), "Waiting carpet");
            Put(new[] { "kitchenBar", "desk" }, V(5.2f, 0, 2.6f), 0, V(2.4f, 1.05f, 0.7f));
            Put(new[] { "computerScreen" }, V(5.6f, 1.05f, 2.7f), 180, V(0.5f, 0.4f, 0.15f), false);
            Person("leah", "Leah", "Casual3_Female", 2, 1, 8, 7, V(5.2f, 0, 3.3f), 180, false);
            Crew.Add(MakeThing(People["leah"].gameObject, "leah", "Leah", V(6.8f, 0, 3.6f), 250));
            foreach (var x in new[] { 7.8f, 8.6f, 9.4f })
                Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 0.6f), 0, V(0.55f, 0.9f, 0.55f), false);
            Person("waiting", "Patient", "Casual2_Male", 4, 0, 5, 3, V(8.6f, 0, 0.6f), 0, true, 0.45f);
            Put(new[] { "pottedPlant" }, V(10.3f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            Put(new[] { "tableCoffee" }, V(2.6f, 0, 0.7f), 0, V(0.9f, 0.4f, 0.6f));

            // Exam room at the back right behind glass, with a patient on the bed.
            Look.Ground(root, new Rect(O.x + 12, O.z + 6.5f, 6, 5.5f), 0.005f, Look.Tile("#FFFFFF", "#E3ECEB", 0.5f), "Exam floor");
            Glass(V(12, 0.6f, 7.75f), V(0.06f, 1.2f, 2.5f));
            Glass(V(12, 0.6f, 11.5f), V(0.06f, 1.2f, 1.0f));
            Glass(V(15, 0.6f, 6.5f), V(6.0f, 1.2f, 0.06f));
            WallZ(12, 6, 12, 9, 10);
            WallX(6, 12, 18);
            var bed = Put(new[] { "bedSingle", "bench" }, V(15.6f, 0, 9.6f), 270, V(2.0f, 0.6f, 0.95f));
            Shapes.RoundedBox(root, P(15.6f, 0.62f, 9.6f), V(1.8f, 0.04f, 0.6f), Shapes.Mat(Color.white, 0.3f), "Paper sheet", false, 0.01f);
            Person("patient", "Patient", "Casual2_Female", 1, 3, 6, 4, V(15.2f, 0, 8.9f), 180, true, 0.6f);
            var cart = Group("Cart", V(17.2f, 0, 11.3f));
            Shapes.RoundedBox(cart.transform, V(0, 0.45f, 0), V(0.8f, 0.9f, 0.5f), Shapes.Mat(Shapes.Hex("#E4E6EA"), 0.5f), "Cart", false, 0.04f);
            Shapes.Box(cart.transform, V(0, 0.92f, 0), V(0.3f, 0.06f, 0.2f), Shapes.Mat(Shapes.Hex("#3FA8A0"), 0.4f), "Kit");
            Block(V(17.2f, 0, 11.3f), 0, V(0.8f, 1, 0.5f));
            Station(bed, "exam", "Exam room", V(13.6f, 0, 9.0f), 90);

            // Lab bench along the back with a microscope and sample rack.
            var lab = Group("Lab", V(5.2f, 0, 11.5f));
            foreach (var x in new[] { 4.7f, 5.7f }) Put(new[] { "kitchenCabinet" }, V(x, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            Shapes.Cylinder(lab.transform, V(-0.3f, 0.95f, -0.05f), V(0.18f, 0.04f, 0.18f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Scope base");
            Shapes.Box(lab.transform, V(-0.3f, 1.15f, 0.0f), V(0.05f, 0.4f, 0.05f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Scope arm");
            Shapes.Cylinder(lab.transform, V(-0.3f, 1.3f, -0.08f), V(0.07f, 0.12f, 0.07f), Shapes.Mat(Color.white, 0.6f), "Scope head");
            for (int i = 0; i < 5; i++) Shapes.Cylinder(lab.transform, V(0.2f + i * 0.08f, 1.0f, 0), V(0.03f, 0.1f, 0.03f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#F28AB2" : "#9FE8FF")), "Tube");
            Station(lab, "lab", "Lab bench", V(5.2f, 0, 10.4f), 0);

            // Supply closet and the nurse station.
            var closet = Put(new[] { "bookcaseClosedDoors", "bookcaseClosed" }, V(8.4f, 0, 11.6f), 180, V(1.4f, 2.0f, 0.5f));
            Shapes.Box(root, P(8.4f, 1.6f, 11.33f), V(0.3f, 0.3f, 0.02f), Shapes.Mat(Shapes.Hex("#E2463A"), 0.4f), "Red cross");
            Station(closet, "supply", "Supply closet", V(8.4f, 0, 10.4f), 0);
            var ns = Put(new[] { "deskCorner", "desk" }, V(7.4f, 0, 7.2f), 0, V(1.8f, 0.78f, 0.9f));
            Put(new[] { "computerScreen" }, V(7.2f, 0.78f, 7.0f), 0, V(0.55f, 0.42f, 0.18f), false);
            Put(new[] { "chairDesk", "chair" }, V(7.4f, 0, 8.1f), 180, V(0.6f, 1.0f, 0.6f), false);
            var nsT = Station(ns, "station", "Nurse station", V(8.4f, 0, 8.2f), 180);
            nsT.Seat = P(7.4f, 0, 8.05f); nsT.SeatYaw = 180; nsT.SeatHeight = 0.48f;

            // A recovery bed by the left wall for rounds.
            var rec = Put(new[] { "bedSingle", "bench" }, V(3.0f, 0, 8.4f), 90, V(2.0f, 0.6f, 0.95f));
            Person("resting", "Patient", "Casual_Male", 0, 5, 4, 1, V(3.4f, 0, 9.0f), 180, true, 0.6f);
            Shapes.Box(root, P(4.4f, 0.9f, 9.3f), V(0.05f, 1.8f, 0.05f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.9f), "Drip pole");
            Shapes.RoundedBox(root, P(4.4f, 1.6f, 9.3f), V(0.18f, 0.25f, 0.06f), Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.9f), "Drip bag", false, 0.02f);
            Station(rec, "ward", "Recovery bed", V(3.0f, 0, 6.4f), 0);

            Boss = MakeThing(Person("boss", "Dr. Shah", "Doctor_Female_Young", 4, 0, 0, 0, V(10.4f, 0, 9.4f), 200, false).gameObject, "boss", "Dr. Imani Shah", V(10.4f, 0, 8.2f), 0);
        }

        // ---------- Maple Police ----------

        void Station()
        {
            Shell("tile", "#C9CFD8", "#B6BDC8", "#E8ECF2", "#1B2A4A", "Maple Police", "#2D6CDF", 0.3f);
            var navy = Shapes.Mat(Shapes.Hex("#1B2A4A"), 0.5f);
            // Front desk with a visitor waiting.
            var desk = Group("Front desk", V(5.2f, 0, 2.6f));
            Put(new[] { "kitchenBar", "desk" }, V(4.7f, 0, 2.6f), 0, V(1.0f, 1.05f, 0.7f));
            Put(new[] { "kitchenBar", "desk" }, V(5.7f, 0, 2.6f), 0, V(1.0f, 1.05f, 0.7f));
            Shapes.Box(desk.transform, V(0, 0.55f, -0.37f), V(2.0f, 0.5f, 0.02f), navy, "Panel");
            Shapes.Box(desk.transform, V(0, 0.55f, -0.39f), V(0.4f, 0.4f, 0.01f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.6f), "Badge");
            Station(desk, "front", "Front desk", V(5.2f, 0, 3.6f), 180);
            Person("visitor", "Visitor", "Casual3_Male", 2, 3, 6, 4, V(5.2f, 0, 1.4f), 0, false);
            foreach (var x in new[] { 8.6f, 9.4f }) Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 0.6f), 0, V(0.55f, 0.9f, 0.55f), false);
            Put(new[] { "pottedPlant" }, V(10.4f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            Glass(V(7.5f, 0.6f, 3.8f), V(0.06f, 1.2f, 1.6f));

            // Desks: yours and the dispatch radio.
            var mine = Put(new[] { "desk", "table" }, V(5.0f, 0, 7.0f), 0, V(1.7f, 0.78f, 0.85f));
            Put(new[] { "computerScreen" }, V(4.85f, 0.78f, 6.9f), 0, V(0.6f, 0.45f, 0.2f), false);
            Put(new[] { "chairDesk", "chair" }, V(5.0f, 0, 7.85f), 180, V(0.6f, 1.0f, 0.6f), false);
            Shapes.RoundedBox(root, P(5.55f, 0.8f, 7.0f), V(0.3f, 0.03f, 0.4f), Shapes.Mat(Shapes.Hex("#F2E9D8"), 0.2f), "Forms", false, 0.005f);
            var my = Station(mine, "mydesk", "Your desk", V(5.95f, 0, 7.85f), 180);
            my.Seat = P(5.0f, 0, 7.78f); my.SeatYaw = 180; my.SeatHeight = 0.48f;
            Town.Sign(P(4.5f, 0.86f, 6.6f), 180, "Your desk", "#3DDC97", 0.5f, 0.12f, root);
            var disp = Put(new[] { "desk", "table" }, V(9.0f, 0, 7.0f), 0, V(1.7f, 0.78f, 0.85f));
            Put(new[] { "radio", "speakerSmall" }, V(8.7f, 0.78f, 6.9f), 0, V(0.4f, 0.25f, 0.2f), false);
            Put(new[] { "computerScreen" }, V(9.3f, 0.78f, 6.9f), 0, V(0.6f, 0.45f, 0.2f), false);
            Shapes.Box(root, P(9.6f, 1.05f, 6.8f), V(0.03f, 0.5f, 0.03f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Antenna");
            Shapes.Ball(root, P(9.6f, 1.32f, 6.8f), 0.05f, Shapes.Glow(Shapes.Hex("#E2463A")), "Radio light");
            Put(new[] { "chairDesk", "chair" }, V(9.0f, 0, 7.85f), 180, V(0.6f, 1.0f, 0.6f), false);
            var dt = Station(disp, "radio", "Dispatch radio", V(9.95f, 0, 7.85f), 180);
            dt.Seat = P(9.0f, 0, 7.78f); dt.SeatYaw = 180; dt.SeatHeight = 0.48f;

            // The case board on the back wall: photos, notes and red string.
            var board = Group("Case board", V(8.0f, 0, 11.85f));
            Shapes.RoundedBox(board.transform, V(0, 1.5f, 0), V(2.6f, 1.4f, 0.06f), Look.Wood("#C49A6C", 1), "Cork", false, 0.03f);
            var rng = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float x = -1.0f + (i % 3) * 1.0f + (float)rng.NextDouble() * 0.2f, y = 1.05f + (i / 3) * 0.42f + (float)rng.NextDouble() * 0.08f;
                Shapes.Box(board.transform, V(x, y, -0.04f), V(0.34f, 0.26f, 0.01f), Shapes.Mat(Shapes.Hex(i % 3 == 0 ? "#FFF4C2" : i % 3 == 1 ? "#FFFFFF" : "#CFE6F2"), 0.2f), "Note");
                Shapes.Ball(board.transform, V(x, y + 0.1f, -0.06f), 0.025f, Shapes.Glow(Shapes.Hex("#E2463A")), "Pin");
            }
            Shapes.Box(board.transform, V(-0.2f, 1.55f, -0.05f), V(2.0f, 0.015f, 0.01f), Shapes.Mat(Shapes.Hex("#D8352A"), 0.3f), "String").transform.localRotation = Quaternion.Euler(0, 0, 14);
            Shapes.Box(board.transform, V(0.2f, 1.45f, -0.05f), V(1.8f, 0.015f, 0.01f), Shapes.Mat(Shapes.Hex("#D8352A"), 0.3f), "String").transform.localRotation = Quaternion.Euler(0, 0, -18);
            Block(V(8.0f, 0, 11.7f), 0, V(2.6f, 1, 0.3f));
            Station(board, "board", "Case board", V(8.0f, 0, 10.6f), 0);

            // The garage at the right with the cruiser.
            Look.Ground(root, new Rect(O.x + 12.5f, O.z + 3.2f, 5.5f, 6.4f), 0.005f, Look.Tile("#8D9299", "#7E848C", 1f), "Garage floor");
            foreach (var z in new[] { 3.3f, 9.5f }) Shapes.Box(root, P(15.25f, 0.012f, z), V(5.4f, 0.01f, 0.1f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f), "Line");
            var car = Model(new[] { "police", "sedan" }, V(15.3f, 0, 6.4f), 0, V(2.0f, 1.5f, 4.3f), false);
            Block(V(15.3f, 0, 6.4f), 0, V(2.2f, 1, 4.4f));
            Station(car, "cruiser", "Cruiser", V(13.4f, 0, 6.4f), 90);

            // A small gym corner: a punching bag and a bench.
            var bag = Group("Punching bag", V(4.6f, 0, 10.2f));
            Shapes.Box(bag.transform, V(0, 2.6f, 0), V(0.05f, 0.6f, 0.05f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.6f), "Chain");
            Shapes.Cylinder(bag.transform, V(0, 1.6f, 0), V(0.45f, 0.5f, 0.45f), Shapes.Mat(Shapes.Hex("#C8322B"), 0.4f), "Bag");
            Grid.Block(HouseGrid.ToCell(P(4.6f, 0, 10.2f)));
            Put(new[] { "bench" }, V(6.0f, 0, 11.5f), 0, V(1.4f, 0.45f, 0.45f));
            Station(bag, "gym", "Punching bag", V(4.6f, 0, 9.2f), 0);
            // Lockers on the left of the back wall.
            for (int i = 0; i < 4; i++)
            {
                var lk = Shapes.RoundedBox(root, P(10.6f + i * 0.5f, 0.95f, 11.7f), V(0.46f, 1.9f, 0.45f), Shapes.Mat(Shapes.Hex("#4F6A8F"), 0.6f), "Locker", false, 0.02f);
                Shapes.Box(lk.transform, V(0.15f, 0.1f, -0.52f), V(0.06f, 0.06f, 0.02f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Latch");
            }
            Block(V(11.35f, 0, 11.7f), 0, V(2.0f, 1, 0.45f));

            Boss = MakeThing(Person("boss", "Sgt. Diaz", "Suit_Female", 3, 0, 2, 0, V(11.6f, 0, 8.8f), 220, false).gameObject, "boss", "Sergeant Ana Diaz", V(10.9f, 0, 9.8f), 140);
            Mate("cole", "Officer Cole", "Suit_Male", 1, 1, 10, 0, V(2.8f, 0, 4.6f), 120, V(3.6f, 0, 5.2f), 230);
        }
    }
}
