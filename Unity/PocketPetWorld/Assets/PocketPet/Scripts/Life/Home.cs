using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Your home on Maple Lane: five furnished rooms with painted walls that drop down
    /// when the camera looks in, a front yard with a mailbox and driveway, a fenced
    /// backyard for Mochi, and the street with the neighbors' houses across it.
    public partial class Home : MonoBehaviour
    {
        public HouseGrid Grid { get; private set; }
        public readonly List<Thing> Things = new List<Thing>();
        public readonly List<Light> Lamps = new List<Light>();
        public readonly List<Renderer> LampGlows = new List<Renderer>();
        public Vector3 Center => new Vector3(7, 0, 5);
        public Vector3 FrontDoor => new Vector3(5.5f, 0, -0.6f);
        public Vector3 BackDoor => new Vector3(12.5f, 0, 10.6f);
        public Transform Pizza;           // shows on the dining table when a delivery arrives
        Camera cam;
        public bool AllWallsDown;
        public Transform Watch;           // in the close view, drop walls between the camera and this

        const float WallHeight = 2.7f, CutHeight = 0.32f, WallThickness = 0.14f;

        class Room { public string Name; public RectInt Area; public Material Floor; public string Paint; }
        class Wall { public Transform Holder; public Vector3 Center; public Vector2Int A, B; public float Shown = 1; }

        readonly List<Room> rooms = new List<Room>();
        readonly List<Wall> walls = new List<Wall>();
        readonly HashSet<long> doors = new HashSet<long>();
        readonly HashSet<long> windows = new HashSet<long>();
        readonly Dictionary<Vector2Int, int> roomAt = new Dictionary<Vector2Int, int>();
        Transform wallRoot, stuff, outside;
        List<Vector2Int> blockLog;   // while building an add-on room, the tiles its furniture blocks

        public static Home Build(Transform parent)
        {
            var go = new GameObject("Home");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<Home>();
            h.Construct();
            return h;
        }

        public void SetCamera(Camera c) => cam = c;

        // ---------- Layout ----------

        void Construct()
        {
            Grid = new HouseGrid(-10, -16, 36, 36);
            for (int x = Grid.MinX; x < Grid.MinX + Grid.Width; x++)
                for (int z = Grid.MinZ; z < Grid.MinZ + Grid.Depth; z++)
                    Grid.SetFloor(new Vector2Int(x, z), true);
            wallRoot = Child("Walls");
            stuff = Child("Furniture");
            outside = Child("Outside");

            AddRoom("Living room", new RectInt(0, 0, 7, 5), Look.Wood("#B98252"), "#EFE6D8");
            AddRoom("Kitchen", new RectInt(7, 0, 7, 5), Look.Tile("#F2EEE6", "#CFC6B8", 1), "#DDEBDF");
            AddRoom("Bedroom", new RectInt(0, 5, 6, 5), Look.Carpet("#CDBFAE"), "#D9E2EF");
            AddRoom("Bathroom", new RectInt(6, 5, 3, 5), Look.Tile("#E4EEF2", "#B9C9D0", 2), "#F4F1EA");
            AddRoom("Den", new RectInt(9, 5, 5, 5), Look.Wood("#8E6646"), "#EADCCB");

            Door(new Vector2Int(5, 0), new Vector2Int(5, -1));      // front door
            Door(new Vector2Int(6, 1), new Vector2Int(7, 1));       // living - kitchen (wide)
            Door(new Vector2Int(6, 2), new Vector2Int(7, 2));
            Door(new Vector2Int(6, 3), new Vector2Int(7, 3));
            Door(new Vector2Int(1, 4), new Vector2Int(1, 5));       // living - bedroom
            Door(new Vector2Int(6, 4), new Vector2Int(6, 5));       // living - bathroom
            Door(new Vector2Int(12, 4), new Vector2Int(12, 5));     // kitchen - den
            Door(new Vector2Int(12, 9), new Vector2Int(12, 10));    // den - backyard
            foreach (var x in new[] { 1, 3, 9, 10, 12 }) Window(new Vector2Int(x, 0), new Vector2Int(x, -1));
            foreach (var x in new[] { 2, 3, 7, 10 }) Window(new Vector2Int(x, 9), new Vector2Int(x, 10));
            foreach (var z in new[] { 2, 6, 8 }) Window(new Vector2Int(0, z), new Vector2Int(-1, z));
            foreach (var z in new[] { 1, 3, 7 }) Window(new Vector2Int(13, z), new Vector2Int(14, z));

            BuildFloors();
            BuildWalls();
            Furnish();
            BuildOutside();
        }

        Transform Child(string name) { var t = new GameObject(name).transform; t.SetParent(transform, false); return t; }

        void AddRoom(string name, RectInt area, Material floor, string paint)
        {
            rooms.Add(new Room { Name = name, Area = area, Floor = floor, Paint = paint });
            for (int x = area.xMin; x < area.xMax; x++)
                for (int z = area.yMin; z < area.yMax; z++)
                    roomAt[new Vector2Int(x, z)] = rooms.Count;
        }

        static long Key(Vector2Int a, Vector2Int b)
        {
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) { var t = a; a = b; b = t; }
            return ((long)(a.x + 512) << 48) | ((long)(a.y + 512) << 32) | ((long)(b.x + 512) << 16) | (long)(b.y + 512);
        }

        void Door(Vector2Int a, Vector2Int b) { doors.Add(Key(a, b)); windows.Remove(Key(a, b)); }
        void Window(Vector2Int a, Vector2Int b) => windows.Add(Key(a, b));

        public int RoomOf(Vector2Int c) => roomAt.TryGetValue(c, out var r) ? r : 0;
        public bool IsInside(Vector3 p) => RoomOf(HouseGrid.ToCell(p)) != 0;
        public string RoomName(Vector3 p) { int i = RoomOf(HouseGrid.ToCell(p)); return i > 0 ? rooms[i - 1].Name : "Outside"; }

        // ---------- Floors and walls ----------

        void BuildFloors()
        {
            // A stone plinth under the whole house.
            Shapes.RoundedBox(transform, new Vector3(7, -0.1f, 5), new Vector3(14.5f, 0.24f, 10.5f), Shapes.Mat(Shapes.Hex("#B9B2A8"), 0.2f), "Foundation", false, 0.03f);
            foreach (var room in rooms)
            {
                var a = room.Area;
                var floor = Look.Ground(transform, new Rect(a.xMin, a.yMin, a.width, a.height), 0.025f, room.Floor, room.Name + " floor");
                floor.AddComponent<BoxCollider>().size = new Vector3(0, 0, 0);
                var col = floor.GetComponent<BoxCollider>();
                col.center = new Vector3(a.center.x, 0, a.center.y);
                col.size = new Vector3(a.width, 0.05f, a.height);
                floor.layer = 0;
            }
        }

        void BuildWalls()
        {
            for (int x = -6; x <= 20; x++)
                for (int z = -1; z <= 10; z++)
                {
                    var c = new Vector2Int(x, z);
                    TryWall(c, c + Vector2Int.right);
                    TryWall(c, c + Vector2Int.up);
                }
            BuildRoof();
        }

        static readonly Material Trim = Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.5f);
        static readonly Material Siding = Surf.Get("siding", "#F3E7D3");
        static readonly Material Glass = Town.Fit.HouseGlass;
        static readonly Material DoorWood = Shapes.Mat(Shapes.Hex("#7A5236"), 0.45f);

        void TryWall(Vector2Int a, Vector2Int b)
        {
            int ra = RoomOf(a), rb = RoomOf(b);
            if (ra == rb) return;
            long key = Key(a, b);
            bool door = doors.Contains(key);
            bool exterior = ra == 0 || rb == 0;
            bool window = windows.Contains(key) && exterior;
            if (!door) Grid.SetWall(a, b, true);

            var center = (HouseGrid.ToWorld(a) + HouseGrid.ToWorld(b)) * 0.5f;
            bool alongX = a.y != b.y;
            var holder = new GameObject(door ? "Doorway" : window ? "Window" : "Wall").transform;
            holder.SetParent(wallRoot, false);
            holder.localPosition = center;
            holder.localRotation = Quaternion.Euler(0, alongX ? 0 : 90, 0);
            // Local +Z points from the a side to the b side (for X walls b is +Z, for Z walls b is +X -> local -Z after 90).
            var toB = holder.InverseTransformDirection(HouseGrid.ToWorld(b) - HouseGrid.ToWorld(a)).normalized;
            Material sideA = ra == 0 ? Siding : Look.Paint(rooms[ra - 1].Paint);
            Material sideB = rb == 0 ? Siding : Look.Paint(rooms[rb - 1].Paint);
            float half = WallThickness / 2;
            float len = 1.0f + WallThickness * 0.5f;

            void Slab(float x, float y, float w, float h, string n)
            {
                // Two skins so each room gets its own paint.
                Shapes.RoundedBox(holder, new Vector3(x, y, -toB.z * half / 2), new Vector3(w, h, half), sideA, n + " A", false, 0.005f);
                Shapes.RoundedBox(holder, new Vector3(x, y, toB.z * half / 2), new Vector3(w, h, half), sideB, n + " B", false, 0.005f);
            }

            if (door)
            {
                Slab(-0.45f, WallHeight / 2, 0.12f, WallHeight, "Jamb");
                Slab(0.45f, WallHeight / 2, 0.12f, WallHeight, "Jamb");
                Slab(0, WallHeight - 0.3f, 1.0f, 0.6f, "Header");
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight - 0.62f, 0), new Vector3(0.84f, 0.06f, WallThickness + 0.04f), Trim, "Frame", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(-0.41f, 1.04f, 0), new Vector3(0.05f, 2.08f, WallThickness + 0.04f), Trim, "Frame", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0.41f, 1.04f, 0), new Vector3(0.05f, 2.08f, WallThickness + 0.04f), Trim, "Frame", false, 0.01f);
                if (exterior)
                {
                    // An open door leaf swung inside.
                    var leaf = new GameObject("Door").transform;
                    leaf.SetParent(holder, false);
                    float inside = ra == 0 ? toB.z : -toB.z;
                    leaf.localPosition = new Vector3(-0.38f, 0, 0);
                    leaf.localRotation = Quaternion.Euler(0, inside > 0 ? -95 : 95, 0);
                    Shapes.RoundedBox(leaf, new Vector3(0.39f, 1.03f, 0), new Vector3(0.78f, 2.04f, 0.05f), DoorWood, "Leaf", false, 0.01f);
                    Shapes.Ball(leaf, new Vector3(0.68f, 1.0f, 0.05f), 0.06f, Shapes.Mat(Shapes.Hex("#E0C060"), 0.8f), "Knob");
                }
            }
            else if (window)
            {
                Slab(0, 0.45f, len, 0.9f, "Below");
                Slab(0, WallHeight - 0.41f, len, 0.82f, "Above");
                Slab(-0.44f, 1.375f, 0.12f, 0.95f, "Side");
                Slab(0.44f, 1.375f, 0.12f, 0.95f, "Side");
                Shapes.RoundedBox(holder, new Vector3(0, 0.92f, 0), new Vector3(0.9f, 0.05f, WallThickness + 0.12f), Trim, "Sill", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.87f, 0), new Vector3(0.9f, 0.05f, WallThickness + 0.04f), Trim, "Head", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.38f, 0), new Vector3(0.78f, 0.96f, 0.012f), Glass, "Glass", false, 0.004f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.38f, 0), new Vector3(0.03f, 0.9f, 0.05f), Trim, "Mullion", false, 0.004f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.38f, 0), new Vector3(0.8f, 0.03f, 0.05f), Trim, "Mullion", false, 0.004f);
            }
            else
            {
                Slab(0, WallHeight / 2, len, WallHeight, "Plaster");
            }
            if (!door)
            {
                Shapes.RoundedBox(holder, new Vector3(0, 0.07f, 0), new Vector3(len, 0.14f, WallThickness + 0.03f), Trim, "Baseboard", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight - 0.03f, 0), new Vector3(len, 0.06f, WallThickness + 0.03f), Trim, "Cap", false, 0.01f);
            }
            walls.Add(new Wall { Holder = holder, Center = center, A = a, B = b });
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Vector3 forward = cam.transform.forward; forward.y = 0; forward.Normalize();
            RoofOverTick();
            foreach (var wall in walls)
            {
                var far = Vector3.Dot(HouseGrid.ToWorld(wall.A) - wall.Center, forward) > 0 ? wall.A : wall.B;
                bool cut = AllWallsDown || RoomOf(far) != 0;
                if (Watch != null && !AllWallsDown)
                {
                    var a = cam.transform.position; a.y = 0;
                    var b = Watch.position; b.y = 0;
                    var ab = b - a;
                    float t = Mathf.Clamp01(Vector3.Dot(wall.Center - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.001f));
                    cut = t > 0.02f && t < 0.98f && (a + ab * t - wall.Center).magnitude < 1.0f;
                }
                if (roofed) cut = false;
                float target = cut ? CutHeight / WallHeight : 1;
                wall.Shown = Mathf.MoveTowards(wall.Shown, target, Time.unscaledDeltaTime * (roofed ? 100 : 3f));
                wall.Holder.localScale = new Vector3(1, wall.Shown, 1);
            }
            RoofTick();
        }

        // ---------- Furniture ----------

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Dictionary<string, string> HomeMade = new Dictionary<string, string>
        {
            ["rugRectangle"] = "homeRug", ["rugSquare"] = "homeRug", ["rugRounded"] = "homeRug", ["rugRound"] = "homeRug", ["kitchenCabinetUpper"] = "homeUpper", ["kitchenCabinetUpperDouble"] = "homeUpper",
            ["showerRound"] = "homeShower", ["shower"] = "homeShower", ["coatRackStanding"] = "homeCoats", ["washerDryerStacked"] = "homeLaundry", ["bathroomCabinetDrawer"] = "cabinetBedDrawer", ["bathroomCabinet"] = "cabinetBedDrawer",
        };

        /// The detailed pieces the shops and offices are furnished with (Fittings.cs), in this home's colors.
        /// You stand right next to them now, looking through your own eyes.
        static GameObject Fitted(Transform parent, string[] models, Vector3 at, float yaw, Vector3 size, Color? fabric = null, Color? wood = null)
        {
            foreach (var m in models)
            {
                string n = HomeMade.TryGetValue(m, out var own) ? own : m;
                if (!Town.Fit.Knows(n)) continue;
                string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
                var was = Town.Fit.Look;
                Town.Fit.Look = new Town.Decor
                {
                    Wood = m.StartsWith("bathroom") ? "#EDEBE4" : wood.HasValue ? Hex(wood.Value) : "#A97B4F", Front = "#7F9486", Accent = "#C0683F", Top = "#E6E1D6", Seat = fabric.HasValue ? Hex(fabric.Value) : "#6E8296",
                    Leg = "#2B2D33", Fill = 1,
                };
                try { return Town.Fit.Make(parent, n, at, yaw, size, Mathf.RoundToInt(at.x * 3 + at.z * 7)); }
                finally { Town.Fit.Look = was; }
            }
            return null;
        }

        /// A piece standing on another one, facing the same way.
        static GameObject Piece(Transform parent, string[] models, Vector3 at, float yaw, Vector3 size, bool keep, string label)
            => Fitted(parent, models, at, yaw, size) ?? Catalog.Spawn(parent, models, at, yaw, size, keep, label);

        /// Places a furniture model. yaw is the way its front faces (0 = +Z).
        GameObject Put(string[] models, Vector3 at, float yaw, Vector3 size, bool block = true, Color? fabric = null, Color? wood = null)
        {
            var go = Fitted(stuff, models, at, yaw + 180, size, fabric, wood);
            if (go != null) { if (block) BlockArea(at, yaw, size); return go; }
            go = Catalog.Spawn(stuff, models, at, yaw + 180, size, true, models[0]);
            Tint(go, fabric, wood);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (block) BlockArea(at, yaw, size);
            return go;
        }

        public void BlockArea(Vector3 at, float yaw, Vector3 size)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            for (int x = Mathf.FloorToInt(at.x - 2); x <= at.x + 2; x++)
                for (int z = Mathf.FloorToInt(at.z - 2); z <= at.z + 2; z++)
                {
                    var c = new Vector2Int(x, z);
                    var local = Quaternion.Inverse(rot) * (HouseGrid.ToWorld(c) - new Vector3(at.x, 0, at.z));
                    if (Mathf.Abs(local.x) < size.x / 2 + 0.15f && Mathf.Abs(local.z) < size.z / 2 + 0.15f) { Grid.Block(c); blockLog?.Add(c); }
                }
        }

        static void Tint(GameObject go, Color? fabric, Color? wood)
        {
            if (!fabric.HasValue && !wood.HasValue) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.ToLowerInvariant();
                    Color? to = null;
                    if (fabric.HasValue && (n.StartsWith("carpet") || n.Contains("fabric") || n.Contains("cushion")) && !n.Contains("white")) to = n.Contains("dark") ? fabric.Value * 0.8f : fabric.Value;
                    else if (wood.HasValue && n.StartsWith("wood")) to = n.Contains("dark") ? wood.Value * 0.78f : wood.Value;
                    if (!to.HasValue) continue;
                    var copy = new Material(mats[i]);
                    var c = to.Value; c.a = 1;
                    Shapes.SetColor(copy, c);
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }

        Thing MakeThing(GameObject go, string id, string title, Vector3 at, float yaw, float depth)
        {
            var t = go.AddComponent<Thing>();
            t.Id = id;
            t.Title = title;
            var front = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            t.Stand = at + front * (depth / 2 + 0.45f);
            t.Stand.y = 0;
            t.Face = yaw + 180;
            t.Seat = at;
            t.SeatYaw = yaw;
            var box = go.AddComponent<BoxCollider>();
            var b = Catalog.LocalBounds(go.transform, go.transform);
            box.center = b.center;
            box.size = b.size + Vector3.one * 0.1f;
            Things.Add(t);
            return t;
        }

        Light Lamp(Vector3 at, float range, float intensity, string hex = "#FFD39A")
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(stuff, false);
            l.transform.position = at;
            l.type = LightType.Point;
            l.color = Shapes.Hex(hex);
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            Lamps.Add(l);
            return l;
        }

        void Furnish()
        {
            Color sofaBlue = Shapes.Hex("#5E7FA8"), mustard = Shapes.Hex("#D9A441"), sage = Shapes.Hex("#8DAA8B"), oak = Shapes.Hex("#C49A6C"), walnut = Shapes.Hex("#7B5238");

            // ----- Living room (0..7, 0..5) -----
            Put(new[] { "rugRectangle", "rugRounded" }, V(3.0f, 0.03f, 2.1f), 0, V(3.2f, 0, 2.2f), false, Shapes.Hex("#D8C3A5"));
            var sofa = Put(new[] { "loungeSofa", "loungeDesignSofa" }, V(3.0f, 0, 0.55f), 0, V(2.2f, 1.0f, 0.95f), true, sofaBlue);
            var tSofa = MakeThing(sofa, "sofa", "Sofa", V(3.0f, 0, 0.55f), 0, 0.95f);
            tSofa.Seat = V(3.0f, 0, 0.62f); tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Watch TV", Minutes = 60, Main = Need.Fun, Gain = 22, Pose = Pose.Sit, Line = "Ooh, my show's on.", Also = new[] { (Need.Energy, 2f) } });
            tSofa.Add(new Act { Name = "Watch a cooking show", Minutes = 60, Main = Need.Fun, Gain = 12, Trains = Skill.Cooking, Xp = 30, Pose = Pose.Sit, Line = "Taking notes, chef." });
            tSofa.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 18, Pose = Pose.Sit, Asleep = true, Line = "Just resting my eyes..." });
            Put(new[] { "tableCoffee", "tableCoffeeSquare" }, V(3.0f, 0, 2.6f), 0, V(1.3f, 0.45f, 0.65f), true, null, oak);
            var tv = Put(new[] { "cabinetTelevision" }, V(3.0f, 0, 4.62f), 180, V(1.9f, 0.55f, 0.5f), true, null, walnut);
            var screen = Piece(tv.transform, new[] { "televisionModern" }, V(0, 0.55f, 0), 0, V(1.4f, 0.9f, 0.3f), true, "TV");
            screen.transform.localRotation = Quaternion.identity;
            var tTv = MakeThing(tv, "tv", "TV", V(3.0f, 0, 4.62f), 180, 0.5f);
            tTv.Stand = tSofa.Stand; tTv.Seat = tSofa.Seat; tTv.SeatYaw = 0; tTv.SeatHeight = 0.45f; tTv.Face = 0;
            tTv.Add(new Act { Name = "Watch TV", Minutes = 60, Main = Need.Fun, Gain = 22, Pose = Pose.Sit, Line = "What's on tonight?" });
            tTv.Add(new Act { Name = "Play video games", Minutes = 60, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, -3f) }, Trains = Skill.Creativity, Xp = 12, Pose = Pose.Sit, Line = "One more level." });
            var arm = Put(new[] { "loungeChair", "loungeDesignChair" }, V(0.55f, 0, 2.0f), 90, V(0.95f, 0.9f, 0.95f), true, mustard);
            var tArm = MakeThing(arm, "armchair", "Armchair", V(0.55f, 0, 2.0f), 90, 0.95f);
            tArm.Seat = V(0.6f, 0, 2.0f); tArm.SeatHeight = 0.42f;
            tArm.Add(new Act { Name = "Sit and relax", Minutes = 30, Main = Need.Energy, Gain = 6, Also = new[] { (Need.Fun, 4f) }, Pose = Pose.Sit, Line = "Ahh." });
            var books = Put(new[] { "bookcaseOpen", "bookcaseClosedWide" }, V(0.3f, 0, 3.6f), 90, V(0.5f, 2.0f, 1.0f), true, null, walnut);
            var tBooks = MakeThing(books, "bookcase", "Bookcase", V(0.3f, 0, 3.6f), 90, 0.5f);
            tBooks.Stand = V(1.2f, 0, 3.4f); tBooks.Face = 270;
            Bookcase = tBooks; BookcaseModel = books.transform;
            tBooks.Add(new Act { Name = "Read a novel", Minutes = 60, Main = Need.Fun, Gain = 14, Trains = Skill.Creativity, Xp = 30, Prop = "book", Anim = "idle", Line = "Just one more chapter." });
            tBooks.Add(new Act { Name = "Study cookbooks", Minutes = 60, Trains = Skill.Cooking, Xp = 40, Prop = "book", Also = new[] { (Need.Fun, -2f) } });
            tBooks.Add(new Act { Name = "Read a business book", Minutes = 60, Trains = Skill.Business, Xp = 40, Prop = "book", Also = new[] { (Need.Fun, -3f) }, Line = "Buy low, sell high..." });
            Put(new[] { "lampSquareFloor", "lampRoundFloor" }, V(0.45f, 0, 4.55f), 0, V(0.4f, 1.6f, 0.4f));
            Lamp(V(0.6f, 1.5f, 4.4f), 4.5f, 0.8f);
            Put(new[] { "pottedPlant" }, V(4.55f, 0, 4.55f), 0, V(0.55f, 1.2f, 0.55f));
            Put(new[] { "sideTable" }, V(6.55f, 0, 0.45f), 0, V(0.55f, 0.55f, 0.55f), true, null, oak);
            var radio = Put(new[] { "radio", "speakerSmall" }, V(6.55f, 0.55f, 0.45f), 0, V(0.45f, 0.3f, 0.25f), false);
            var tRadio = MakeThing(radio, "radio", "Stereo", V(6.55f, 0, 0.45f), 0, 0.55f);
            tRadio.Stand = V(5.8f, 0, 1.3f); tRadio.Face = 0;
            tRadio.Add(new Act { Name = "Dance", Minutes = 30, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, -6f), (Need.Hygiene, -3f) }, Trains = Skill.Fitness, Xp = 15, Anim = "victory", Line = "This is my song!" });
            tRadio.Add(new Act { Name = "Listen to music", Minutes = 30, Main = Need.Fun, Gain = 14, Trains = Skill.Creativity, Xp = 10 });
            Lamp(V(3, 2.4f, 2.4f), 6f, 0.9f);

            // ----- Kitchen (7..14, 0..5) -----
            var fridge = Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(7.55f, 0, 4.6f), 180, V(0.95f, 2.0f, 0.75f));
            var tFridge = MakeThing(fridge, "fridge", "Fridge", V(7.55f, 0, 4.6f), 180, 0.75f);
            tFridge.Add(new Act { Name = "Grab a snack", Minutes = 15, Main = Need.Hunger, Gain = 80, Prop = "apple", Anim = "pickup", Loop = false, Line = "Just a little something." });
            tFridge.Add(new Act { Name = "Cook dinner", Minutes = 45, Cost = 12, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", ThenThing = "stove", ThenAct = "Cook at the stove", Hidden = false });
            tFridge.Add(new Act { Name = "Make breakfast", Minutes = 20, Cost = 6, Trains = Skill.Cooking, Xp = 20, Anim = "pickup", ThenThing = "stove", ThenAct = "Fry some eggs" });
            Put(new[] { "kitchenCabinet" }, V(8.5f, 0, 4.67f), 180, V(1.0f, 0.95f, 0.65f), true, null, oak);
            Put(new[] { "kitchenCabinetUpper" }, V(8.5f, 1.55f, 4.78f), 180, V(1.0f, 0.7f, 0.4f), false, null, oak);
            var stove = Put(new[] { "kitchenStove", "kitchenStoveElectric" }, V(9.5f, 0, 4.67f), 180, V(1.0f, 0.95f, 0.65f));
            Put(new[] { "hoodModern", "hoodLarge" }, V(9.5f, 1.65f, 4.75f), 180, V(0.95f, 0.75f, 0.5f), false);
            var tStove = MakeThing(stove, "stove", "Stove", V(9.5f, 0, 4.67f), 180, 0.65f);
            tStove.Add(new Act { Name = "Cook at the stove", Hidden = true, Minutes = 40, Trains = Skill.Cooking, Xp = 60, Prop = "pan", Anim = "idle", Line = "Smells amazing.", Sound = "impactPlate_light_000", ThenThing = "table", ThenAct = "Eat dinner" });
            tStove.Add(new Act { Name = "Fry some eggs", Hidden = true, Minutes = 20, Trains = Skill.Cooking, Xp = 40, Prop = "pan", Line = "Sunny side up.", ThenThing = "table", ThenAct = "Eat breakfast" });
            tStove.Add(new Act { Name = "Practice a new recipe", Minutes = 60, Cost = 15, Trains = Skill.Cooking, Xp = 110, Prop = "pan", Also = new[] { (Need.Fun, 6f) }, Line = "Let's try something fancy.", ThenThing = "table", ThenAct = "Eat dinner" });
            var sink = Put(new[] { "kitchenSink" }, V(10.5f, 0, 4.67f), 180, V(1.0f, 0.95f, 0.65f));
            var tSink = MakeThing(sink, "ksink", "Kitchen sink", V(10.5f, 0, 4.67f), 180, 0.65f);
            tSink.Add(new Act { Name = "Do the dishes", Minutes = 20, Also = new[] { (Need.Hygiene, -4f) }, Trains = Skill.Cooking, Xp = 10, Anim = "pickup", Done = "Spotless." });
            tSink.Add(new Act { Name = "Drink water", Minutes = 5, Main = Need.Hunger, Gain = 20, Also = new[] { (Need.Bladder, -40f) }, Prop = "mug" });
            Put(new[] { "kitchenCabinetDrawer", "kitchenCabinet" }, V(11.5f, 0, 4.67f), 180, V(1.0f, 0.95f, 0.65f), true, null, oak);
            var coffee = Put(new[] { "kitchenCoffeeMachine" }, V(11.5f, 0.95f, 4.7f), 180, V(0.35f, 0.4f, 0.3f), false);
            var tCoffee = MakeThing(coffee, "coffee", "Coffee maker", V(11.5f, 0, 4.67f), 180, 0.65f);
            tCoffee.Add(new Act { Name = "Make coffee", Minutes = 15, Main = Need.Energy, Gain = 45, Also = new[] { (Need.Bladder, -20f) }, Prop = "mug", Line = "Coffee first." });
            Put(new[] { "kitchenCabinetUpperDouble", "kitchenCabinetUpper" }, V(11.0f, 1.55f, 4.78f), 180, V(2.0f, 0.7f, 0.4f), false, null, oak);
            Put(new[] { "kitchenCabinet" }, V(13.5f, 0, 4.67f), 180, V(1.0f, 0.95f, 0.65f), true, null, oak);
            Put(new[] { "toaster" }, V(13.5f, 0.95f, 4.7f), 180, V(0.3f, 0.2f, 0.2f), false);
            Put(new[] { "kitchenMicrowave" }, V(13.6f, 0, 3.0f), 270, V(0.6f, 0.4f, 0.45f), false);
            Put(new[] { "kitchenCabinet" }, V(13.67f, 0, 3.0f), 270, V(1.0f, 0.95f, 0.65f), true, null, oak);

            var table = Put(new[] { "table", "tableCloth" }, V(10.0f, 0, 1.6f), 0, V(1.7f, 0.78f, 0.95f), true, null, oak);
            var tTable = MakeThing(table, "table", "Dining table", V(10.0f, 0, 1.6f), 0, 0.95f);
            tTable.Stand = V(9.55f, 0, 0.45f); tTable.Face = 0; tTable.Seat = V(9.55f, 0, 0.82f); tTable.SeatYaw = 0; tTable.SeatHeight = 0.45f;
            tTable.Add(new Act { Name = "Eat dinner", Hidden = true, Minutes = 30, Main = Need.Hunger, Gain = 150, Also = new[] { (Need.Fun, 6f) }, Pose = Pose.Sit, Prop = "plate", Line = "Mmm, not bad at all.", Sound = "impactPlate_light_000" });
            tTable.Add(new Act { Name = "Eat breakfast", Hidden = true, Minutes = 20, Main = Need.Hunger, Gain = 150, Pose = Pose.Sit, Prop = "plate" });
            tTable.Add(new Act { Name = "Eat pizza", Hidden = true, Minutes = 25, Main = Need.Hunger, Gain = 170, Also = new[] { (Need.Fun, 10f) }, Pose = Pose.Sit, Prop = "pizza", Line = "Pizza night!" });
            tTable.Add(new Act { Name = "Sit and think", Minutes = 30, Main = Need.Energy, Gain = 4, Trains = Skill.Business, Xp = 10, Pose = Pose.Sit, Line = "Big plans..." });
            foreach (var (x, z, y) in new[] { (9.55f, 0.82f, 0f), (10.45f, 0.82f, 0f), (9.55f, 2.4f, 180f), (10.45f, 2.4f, 180f) })
                Put(new[] { "chairCushion", "chair" }, V(x, 0, z), y, V(0.5f, 0.95f, 0.5f), false, sage, oak);
            var pizza = new GameObject("Pizza").transform;
            pizza.SetParent(stuff, false);
            pizza.position = V(10.2f, 0.8f, 1.6f);
            Shapes.RoundedBox(pizza, Vector3.zero, V(0.45f, 0.05f, 0.45f), Shapes.Mat(Shapes.Hex("#E8D3A8"), 0.1f), "Box", false, 0.01f);
            Shapes.Cylinder(pizza, V(0, 0.035f, 0), V(0.36f, 0.01f, 0.36f), Shapes.Mat(Shapes.Hex("#E8A24A"), 0.3f), "Pie");
            for (int i = 0; i < 6; i++) Shapes.Cylinder(pizza, V(Mathf.Cos(i) * 0.1f, 0.045f, Mathf.Sin(i * 1.7f) * 0.1f), V(0.05f, 0.005f, 0.05f), Shapes.Mat(Shapes.Hex("#B8342A"), 0.4f), "Pepperoni");
            pizza.gameObject.SetActive(false);
            Pizza = pizza;
            Put(new[] { "lampSquareCeiling", "lampRoundTable" }, V(10f, 2.25f, 1.6f), 0, V(0.5f, 0.3f, 0.5f), false);
            Lamp(V(10f, 2.1f, 1.6f), 6f, 1.0f);
            Lamp(V(11f, 2.2f, 4.0f), 4f, 0.6f, "#FFE8C8");
            Put(new[] { "trashcan" }, V(13.6f, 0, 0.4f), 0, V(0.4f, 0.6f, 0.4f));

            // ----- Bedroom (0..6, 5..10) -----
            Put(new[] { "rugRound", "rugRounded" }, V(2.5f, 0.03f, 6.6f), 0, V(2.4f, 0, 1.8f), false, Shapes.Hex("#E3D1C1"));
            var bed = Put(new[] { "bedDouble" }, V(2.5f, 0, 8.85f), 180, V(1.9f, 1.1f, 2.2f), true, Shapes.Hex("#8BA3C7"), walnut);
            var tBed = MakeThing(bed, "bed", "Bed", V(2.5f, 0, 8.85f), 180, 2.2f);
            tBed.Stand = V(3.75f, 0, 8.2f); tBed.Face = 270;
            tBed.Seat = V(2.5f, 0.6f, 8.85f - 0.7f); tBed.SeatYaw = 180;
            tBed.Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night...", Done = "Rise and shine!" });
            tBed.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 12, Pose = Pose.Lie, Asleep = true });
            tBed.Add(new Act { Name = "Daydream", Minutes = 30, Main = Need.Fun, Gain = 10, Trains = Skill.Creativity, Xp = 15, Pose = Pose.Lie });
            Put(new[] { "sideTable", "sideTableDrawers" }, V(1.05f, 0, 9.55f), 180, V(0.5f, 0.55f, 0.45f), true, null, walnut);
            Put(new[] { "sideTable", "sideTableDrawers" }, V(3.95f, 0, 9.55f), 180, V(0.5f, 0.55f, 0.45f), true, null, walnut);
            Put(new[] { "lampRoundTable", "lampSquareTable" }, V(1.05f, 0.55f, 9.55f), 0, V(0.3f, 0.45f, 0.3f), false);
            Put(new[] { "lampRoundTable", "lampSquareTable" }, V(3.95f, 0.55f, 9.55f), 0, V(0.3f, 0.45f, 0.3f), false);
            Lamp(V(2.5f, 1.6f, 9.0f), 4.5f, 0.7f);
            var dresser = Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, V(5.6f, 0, 7.0f), 270, V(1.0f, 1.2f, 0.5f), true, null, walnut);
            var tDresser = MakeThing(dresser, "dresser", "Dresser", V(5.6f, 0, 7.0f), 270, 0.5f);
            tDresser.Add(new Act { Name = "Change outfit", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenWardrobe(), Line = "What to wear..." });
            tDresser.Add(new Act { Name = "Change my look", Minutes = 5, Anim = "pickup", Loop = false, OnDone = l => l.EditCharacter(), Line = "Time for a new me." });
            tDresser.Add(new Act { Name = "Practice a speech", Minutes = 45, Trains = Skill.Charisma, Xp = 45, Also = new[] { (Need.Fun, 4f) }, Anim = "victory", Line = "Ladies and gentlemen..." });
            Put(new[] { "coatRackStanding" }, V(0.4f, 0, 5.4f), 0, V(0.5f, 1.8f, 0.5f));

            // ----- Bathroom (6..9, 5..10) -----
            var toilet = Put(new[] { "toilet", "toiletSquare" }, V(8.6f, 0, 5.55f), 270, V(0.5f, 0.85f, 0.7f));
            var tToilet = MakeThing(toilet, "toilet", "Toilet", V(8.6f, 0, 5.55f), 270, 0.7f);
            tToilet.Seat = V(8.55f, 0, 5.55f); tToilet.SeatHeight = 0.42f;
            tToilet.Add(new Act { Name = "Use the toilet", Minutes = 10, Main = Need.Bladder, Gain = 600, Pose = Pose.Sit, Sound = "impactSoft_medium_000" });
            var shower = Put(new[] { "showerRound", "shower" }, V(8.45f, 0, 9.45f), 180, V(1.05f, 2.2f, 1.05f));
            var tShower = MakeThing(shower, "shower", "Shower", V(8.45f, 0, 9.45f), 180, 1.05f);
            tShower.Stand = V(7.6f, 0, 8.4f);
            tShower.Seat = V(8.45f, 0, 9.4f);
            tShower.Add(new Act { Name = "Take a shower", Minutes = 25, Main = Need.Hygiene, Gain = 260, Also = new[] { (Need.Energy, 4f) }, Pose = Pose.Stand, Line = "*singing in the shower*", Done = "Squeaky clean." });
            tShower.Add(new Act { Name = "Quick rinse", Minutes = 10, Main = Need.Hygiene, Gain = 250, Pose = Pose.Stand });
            var bsink = Put(new[] { "bathroomSink", "bathroomSinkSquare" }, V(6.55f, 0, 9.6f), 180, V(0.7f, 0.95f, 0.5f));
            Put(new[] { "bathroomMirror" }, V(6.55f, 1.25f, 9.9f), 180, V(0.6f, 0.75f, 0.06f), false);
            var tBsink = MakeThing(bsink, "bsink", "Sink and mirror", V(6.55f, 0, 9.6f), 180, 0.5f);
            tBsink.Add(new Act { Name = "Brush teeth", Minutes = 8, Main = Need.Hygiene, Gain = 120, Prop = "brush" });
            tBsink.Add(new Act { Name = "Wash hands", Minutes = 5, Main = Need.Hygiene, Gain = 90 });
            tBsink.Add(new Act { Name = "Practice smiling", Minutes = 30, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Hi! I'm so happy to meet you." });
            Put(new[] { "bathroomCabinetDrawer", "bathroomCabinet" }, V(6.45f, 0, 7.2f), 90, V(0.5f, 0.9f, 0.5f), true);
            Put(new[] { "washerDryerStacked", "washer" }, V(8.6f, 0, 7.3f), 270, V(0.7f, 1.8f, 0.7f));
            Lamp(V(7.5f, 2.3f, 7.5f), 4f, 0.7f, "#FFF2DE");

            // ----- Den (9..14, 5..10) -----
            var desk = Put(new[] { "desk", "deskCorner" }, V(10.6f, 0, 9.55f), 180, V(1.5f, 0.78f, 0.7f), true, null, oak);
            Piece(desk.transform, new[] { "computerScreen" }, V(0, 0.78f, 0.15f), 0, V(0.6f, 0.45f, 0.25f), true, "Screen").transform.localRotation = Quaternion.identity;
            Piece(desk.transform, new[] { "computerKeyboard" }, V(0, 0.78f, -0.1f), 0, V(0.45f, 0.03f, 0.15f), true, "Keys").transform.localRotation = Quaternion.identity;
            Put(new[] { "chairDesk" }, V(10.6f, 0, 8.75f), 0, V(0.6f, 1.0f, 0.6f), false);
            var tDesk = MakeThing(desk, "computer", "Computer", V(10.6f, 0, 9.55f), 180, 0.7f);
            tDesk.Stand = V(10.6f, 0, 8.3f); tDesk.Seat = V(10.6f, 0, 8.72f); tDesk.SeatYaw = 0; tDesk.Face = 0; tDesk.SeatHeight = 0.48f; tDesk.Touch = V(10.6f, 0.82f, 9.42f - 0.12f);
            tDesk.Add(new Act { Name = "Do a freelance gig", Minutes = 120, Pay = 45, PayBySkill = true, Trains = Skill.Business, Xp = 25, Also = new[] { (Need.Fun, -5f), (Need.Energy, -3f) }, Pose = Pose.Sit, Line = "Client wants it by tonight.", Done = "Gig done." });
            tDesk.Add(new Act { Name = "Write a blog post", Minutes = 60, Pay = 15, PayBySkill = true, Trains = Skill.Creativity, Xp = 40, Pose = Pose.Sit, Line = "Ten tips for..." });
            tDesk.Add(new Act { Name = "Chat online", Minutes = 30, Main = Need.Social, Gain = 40, Trains = Skill.Charisma, Xp = 12, Pose = Pose.Sit, Line = "lol" });
            tDesk.Add(new Act { Name = "Play computer games", Minutes = 60, Main = Need.Fun, Gain = 32, Pose = Pose.Sit });
            tDesk.Add(new Act { Name = "Take a business course", Minutes = 90, Cost = 10, Trains = Skill.Business, Xp = 90, Also = new[] { (Need.Fun, -6f) }, Pose = Pose.Sit, Line = "Lesson 4: cash flow." });
            var bc2 = Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, V(13.6f, 0, 7.5f), 270, V(0.5f, 2.0f, 1.4f), true, null, walnut);
            var mat = Put(new[] { "rugSquare", "rugRectangle" }, V(11.0f, 0.03f, 6.6f), 0, V(1.6f, 0, 1.0f), false, Shapes.Hex("#5E8F8B"));
            var tMat = MakeThing(mat, "mat", "Workout mat", V(11.0f, 0, 6.6f), 0, 1.0f);
            tMat.Stand = V(11.0f, 0, 6.6f); tMat.Face = 180;
            tMat.Add(new Act { Name = "Work out", Minutes = 45, Main = Need.Fun, Gain = 6, Also = new[] { (Need.Energy, -10f), (Need.Hygiene, -14f) }, Trains = Skill.Fitness, Xp = 60, Anim = "punch", Line = "Feel the burn!" });
            tMat.Add(new Act { Name = "Jog in place", Minutes = 30, Also = new[] { (Need.Energy, -8f), (Need.Hygiene, -10f) }, Trains = Skill.Fitness, Xp = 40, Anim = "run" });
            tMat.Add(new Act { Name = "Stretch", Minutes = 20, Main = Need.Energy, Gain = 6, Trains = Skill.Fitness, Xp = 15, Anim = "idle" });
            Put(new[] { "pottedPlant" }, V(9.5f, 0, 9.5f), 0, V(0.55f, 1.2f, 0.55f));
            Put(new[] { "lampSquareFloor" }, V(13.55f, 0, 9.5f), 0, V(0.4f, 1.6f, 0.4f));
            Lamp(V(11.5f, 2.2f, 7.5f), 5f, 0.8f);
        }

        // ---------- Outside ----------

        public Thing Mailbox, DogBowl, YardGate;
        /// The car lift hatch in the front lawn, beside the garage: the vault elevator comes up here.
        public static readonly Vector3 LiftAt = new Vector3(12.0f, 0, -4.05f);
        public static readonly Rect LiftHole = new Rect(LiftAt.x - 1.55f, LiftAt.z - 2.75f, 3.1f, 5.5f);

        void BuildOutside()
        {
            // Lawn everywhere, then paving on top. The home is laid before the town, so the ramps are looked up here.
            if (Basement.All.Count == 0) Basement.Plan();
            Look.GroundHole(outside, new Rect(-30, -40, 80, 80), LiftHole, 0f, Look.Lawn(0.35f), "Lawn");
            // Front walk, porch and driveway.
            Shapes.RoundedBox(outside, V(5.5f, 0.02f, -0.6f), V(1.6f, 0.08f, 1.2f), Look.Concrete(1), "Porch", false, 0.02f);
            Look.Ground(outside, new Rect(5.0f, -7.0f, 1.0f, 6.0f), 0.015f, Look.Concrete(0.5f), "Front walk");
            Look.Ground(outside, new Rect(15.0f, -7.0f, 3.2f, 7.0f), 0.015f, Look.Concrete(0.25f), "Driveway");
            // The street, sidewalks and the rest of town are built by Town.

            // A neighbor on each side of us (the ones across the street are Town's), and street trees.
            westHouse = Town.LoneHouse(outside, V(-9.7f, 0, -4.0f), Vector3.back, false, LampGlows);
            eastHouse = Town.LoneHouse(outside, V(24.6f, 0, -4.0f), Vector3.back, true, LampGlows);
            foreach (var x in new[] { 1.5f, 8.8f, 20.5f })
            {
                Catalog.Spawn(outside, new[] { "CommonTree_2", "tree-large" }, V(x, 0, -7.6f), x * 20, V(2.4f, 5f, 2.4f), true, "Tree");
                Grid.Block(HouseGrid.ToCell(V(x, 0, -7.6f)));
            }
            // Flower beds along the front of the house.
            foreach (var x in new[] { 0.6f, 2.0f, 3.4f, 8.0f, 9.6f, 11.2f, 12.8f })
            {
                Catalog.Spawn(outside, new[] { "Bush_Common_Flowers", "Bush_Common" }, V(x, 0, -0.75f), x * 37, V(1.1f, 0.8f, 0.8f), true, "Bush");
                Grid.Block(HouseGrid.ToCell(V(x, 0, -0.75f)));
            }
            Catalog.Spawn(outside, new[] { "Flower_3_Group" }, V(3.8f, 0, -3.6f), 0, V(1.2f, 0.5f, 1.2f), true, "Flowers");
            Catalog.Spawn(outside, new[] { "Flower_4_Group" }, V(8.3f, 0, -4.4f), 0, V(1.2f, 0.5f, 1.2f), true, "Flowers");

            // Mailbox by the sidewalk.
            var mb = new GameObject("Mailbox");
            mb.transform.SetParent(outside, false);
            mb.transform.position = V(6.6f, 0, -6.4f);
            Shapes.Cylinder(mb.transform, V(0, 0.55f, 0), V(0.08f, 0.55f, 0.08f), Shapes.Mat(Shapes.Hex("#6B4C35"), 0.3f), "Post");
            Shapes.RoundedBox(mb.transform, V(0, 1.15f, 0), V(0.28f, 0.3f, 0.5f), Shapes.Mat(Shapes.Hex("#3C6E9E"), 0.55f), "Box", false, 0.1f);
            Shapes.RoundedBox(mb.transform, V(0.16f, 1.25f, 0.1f), V(0.02f, 0.18f, 0.05f), Shapes.Mat(Shapes.Hex("#E0453A"), 0.4f), "Flag", false, 0.005f);
            Grid.Block(HouseGrid.ToCell(mb.transform.position));
            Mailbox = MakeThing(mb, "mailbox", "Mailbox", mb.transform.position, 90, 0.4f);
            Mailbox.Stand = V(5.5f, 0, -6.4f); Mailbox.Face = 90;

            // Backyard: fence, patio, doghouse, trees.
            Shapes.RoundedBox(outside, V(12.5f, 0.02f, 11.3f), V(3.2f, 0.06f, 2.4f), Look.Concrete(1), "Patio", false, 0.02f);
            for (float x = -0.5f; x < 15f; x += 2f) Fence(V(x + 1, 0, 17.5f), 0);
            for (float z = 10.5f; z < 17.5f; z += 2f) { westFence.Add(Fence(V(-0.5f, 0, z + 1), 90)); eastFence.Add(Fence(V(14.5f, 0, z + 1), 90)); }
            var dh = new GameObject("Doghouse");
            dh.transform.SetParent(outside, false);
            dh.transform.position = V(2.2f, 0, 15.6f);
            dh.transform.rotation = Quaternion.Euler(0, 160, 0);
            var red = Shapes.Mat(Shapes.Hex("#B5523B"), 0.3f);
            Shapes.RoundedBox(dh.transform, V(0, 0.45f, 0), V(1.1f, 0.9f, 1.3f), red, "Walls", false, 0.03f);
            var roofL = Shapes.RoundedBox(dh.transform, V(-0.32f, 1.08f, 0), V(0.8f, 0.08f, 1.45f), Shapes.Mat(Shapes.Hex("#4A3A33"), 0.3f), "Roof", false, 0.02f);
            roofL.transform.localRotation = Quaternion.Euler(0, 0, 38);
            var roofR = Shapes.RoundedBox(dh.transform, V(0.32f, 1.08f, 0), V(0.8f, 0.08f, 1.45f), Shapes.Mat(Shapes.Hex("#4A3A33"), 0.3f), "Roof", false, 0.02f);
            roofR.transform.localRotation = Quaternion.Euler(0, 0, -38);
            Shapes.RoundedBox(dh.transform, V(0, 0.35f, -0.62f), V(0.5f, 0.6f, 0.04f), Shapes.Mat(Shapes.Hex("#2A2020"), 0.1f), "Hole", false, 0.2f);
            BlockArea(dh.transform.position, 160, V(1.2f, 1, 1.4f));

            var bowl = new GameObject("Dog bowl");
            bowl.transform.SetParent(outside, false);
            bowl.transform.position = V(10.6f, 0.04f, 11.0f);
            Shapes.Cylinder(bowl.transform, V(0, 0.05f, 0), V(0.42f, 0.05f, 0.42f), Shapes.Mat(Shapes.Hex("#E46A86"), 0.6f), "Bowl");
            var kibble = Shapes.Cylinder(bowl.transform, V(0, 0.09f, 0), V(0.3f, 0.02f, 0.3f), Shapes.Mat(Shapes.Hex("#9A6A3C"), 0.2f), "Food");
            DogFood = kibble;
            DogBowl = MakeThing(bowl, "bowl", "Mochi's bowl", bowl.transform.position, 0, 0.4f);
            DogBowl.Stand = V(10.6f, 0, 11.8f); DogBowl.Face = 180;

            foreach (var (x, z, n) in new[] { (5.5f, 15.8f, "CommonTree_3"), (13.0f, 16.2f, "CommonTree_4"), (-4f, 12f, "CommonTree_5"), (18.5f, 13f, "CommonTree_1"), (-5f, -3f, "Pine_2"), (20f, -3f, "CommonTree_3") })
            {
                var tree = Catalog.Spawn(outside, new[] { n, "tree-large" }, V(x, 0, z), x * 13, V(2.6f, 5.5f, 2.6f), true, "Tree");
                Grid.Block(HouseGrid.ToCell(V(x, 0, z)));
                if (x > 15 && z > 10) eastTree = tree;
                if (x < 0 && z > 10) westTree = tree;
            }
            foreach (var (x, z) in new[] { (8f, 16.4f), (0.5f, 11.2f), (14f, 12.0f) })
                Catalog.Spawn(outside, new[] { "Bush_Common", "Bush_Common_Flowers" }, V(x, 0, z), x * 50, V(1.2f, 0.9f, 1.2f), true, "Bush");

            // Garden lights so the yard glows at night.
            foreach (var p in new[] { V(4.2f, 0, -1.2f), V(7.0f, 0, -1.2f), V(11.4f, 0, 10.4f), V(13.6f, 0, 10.4f) })
            {
                Shapes.Cylinder(outside, p + V(0, 0.25f, 0), V(0.06f, 0.25f, 0.06f), Shapes.Mat(Shapes.Hex("#333333"), 0.5f), "Post");
                var glow = Shapes.Ball(outside, p + V(0, 0.55f, 0), 0.16f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
                LampGlows.Add(glow.GetComponent<Renderer>());
                Lamp(p + V(0, 0.8f, 0), 3.2f, 0.7f);
            }
            // Keep everyone on our side of the street and inside the yard fence.
            for (int x = Grid.MinX; x < Grid.MinX + Grid.Width; x++)
            {
                for (int z = 18; z < Grid.MinZ + Grid.Depth; z++) Grid.Block(new Vector2Int(x, z));
                for (int z = Grid.MinZ; z < -9; z++) Grid.Block(new Vector2Int(x, z));
            }
            FenceWalls();
        }

        /// The garden fence: a wall for your feet, but low enough to climb.
        readonly HashSet<(Vector2Int, Vector2Int)> fences = new HashSet<(Vector2Int, Vector2Int)>();
        public bool IsFence(Vector2Int a, Vector2Int b) => fences.Contains((a, b)) || fences.Contains((b, a));

        void FenceWalls()
        {
            fences.Clear();
            void Line(int ax, int az, int bx, int bz) { var a = new Vector2Int(ax, az); var b = new Vector2Int(bx, bz); Grid.SetWall(a, b, true); fences.Add((a, b)); }
            // The backyard grows when you buy the lots next door (see HomeEstate).
            int west = Estate >= 2 ? -10 : -1, east = Estate >= 1 ? 24 : 14;   // last cell outside / inside the fence
            for (int z = 10; z < 18; z++) { Line(west, z, west + 1, z); Line(east, z, east + 1, z); }
            for (int x = west + 1; x <= east; x++) Line(x, 17, x, 18);
            if (Estate >= 1) for (int x = 14; x < 25; x++) Line(x, 9, x, 10);
            if (Estate >= 2) for (int x = -9; x < 0; x++) Line(x, 9, x, 10);
            EstateWalls();
            GarageWalls();
        }

        public GameObject DogFood;
        static readonly Material FencePaint = Shapes.Mat(Shapes.Hex("#F4EFE6"), 0.3f);

        GameObject Fence(Vector3 at, float yaw)
        {
            var f = Catalog.Spawn(outside, new[] { "fence", "fence-low" }, at, yaw, V(2.0f, 1.1f, 0.3f), false, "Fence");
            foreach (var r in f.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = FencePaint; r.sharedMaterials = ms; }
            return f;
        }
    }

}
