using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The home: rooms with walls, doors, windows and floors, furniture you can buy,
    /// move and sell, and extra rooms you can add on. Walls between the camera and a
    /// room drop down so you can always see inside. The walking grid covers the whole
    /// neighborhood, so the pet can head out the front door.
    public class House : MonoBehaviour
    {
        public HouseGrid Grid { get; private set; }
        public readonly List<Interactable> Objects = new List<Interactable>();
        public readonly List<PlacedItem> Placed = new List<PlacedItem>();
        public Vector3 Center => new Vector3(6, 0, 4.5f);
        public Vector3 FrontDoor => new Vector3(3.5f, 0, -0.5f);
        public event System.Action<Interactable> Removed;
        public event System.Action Changed;

        public class Room
        {
            public string Name;
            public RectInt Area;
            public Material Floor;
            public GameObject FloorObject;
        }

        /// A room you can add on to the house with bricks.
        public class Expansion
        {
            public string Id, Name;
            public int Cost;
            public RectInt Area;
            public Material Floor;
            public Vector2Int DoorA, DoorB;
            public bool Owned;
        }

        class Wall
        {
            public Transform Holder;
            public Vector3 Center;
            public Vector2Int A, B;
            public float Shown = 1;
        }

        readonly List<Room> rooms = new List<Room>();
        public readonly List<Expansion> Expansions = new List<Expansion>();
        readonly List<Wall> walls = new List<Wall>();
        readonly HashSet<long> doors = new HashSet<long>();
        readonly HashSet<Vector2Int> doorCells = new HashSet<Vector2Int>();
        readonly HashSet<long> windows = new HashSet<long>();
        readonly Dictionary<Vector2Int, int> roomAt = new Dictionary<Vector2Int, int>();
        Transform wallRoot, furnitureRoot;
        Camera cam;
        public bool ShowAllCut;   // build mode drops every wall so you can see the whole floor
        /// In the close walking views: only drop walls between the camera and the pet (or none in first person).
        public Transform WalkTarget;
        public bool WalkEyes;

        const float WallHeight = 2.6f;
        const float WallThickness = 0.14f;
        const float CutHeight = 0.32f;
        const string SaveKey = "pocketpet.house.v1";

        public static House Build(Transform parent)
        {
            var go = new GameObject("House");
            go.transform.SetParent(parent, false);
            var house = go.AddComponent<House>();
            house.Construct();
            return house;
        }

        public void SetCamera(Camera camera) => cam = camera;

        void Construct()
        {
            // The grid spans the yard, the street, the town and the park.
            Grid = new HouseGrid(-12, -22, 62, 42);
            for (int x = Grid.MinX; x < Grid.MinX + Grid.Width; x++)
                for (int z = Grid.MinZ; z < Grid.MinZ + Grid.Depth; z++)
                    Grid.SetFloor(new Vector2Int(x, z), true);
            wallRoot = new GameObject("Walls").transform;
            wallRoot.SetParent(transform, false);
            furnitureRoot = new GameObject("Furniture").transform;
            furnitureRoot.SetParent(transform, false);

            AddRoom("Living room", new RectInt(0, 0, 7, 5), Palette.WoodWarm);
            AddRoom("Kitchen", new RectInt(7, 0, 5, 5), Palette.TileCream);
            AddRoom("Bedroom", new RectInt(0, 5, 5, 4), Palette.CarpetLilac);
            AddRoom("Bathroom", new RectInt(5, 5, 3, 4), Palette.TileMint);
            AddRoom("Playroom", new RectInt(8, 5, 4, 4), Palette.WoodLight);

            Expansions.Add(new Expansion { Id = "study", Name = "Study", Cost = 150, Area = new RectInt(12, 0, 4, 5), Floor = Palette.WoodLight, DoorA = new Vector2Int(11, 2), DoorB = new Vector2Int(12, 2) });
            Expansions.Add(new Expansion { Id = "nursery", Name = "Nursery", Cost = 200, Area = new RectInt(12, 5, 4, 4), Floor = Palette.CarpetPink, DoorA = new Vector2Int(11, 7), DoorB = new Vector2Int(12, 7) });

            // Doors: the front door and one between each pair of connected rooms.
            Door(new Vector2Int(3, 0), new Vector2Int(3, -1));
            Door(new Vector2Int(6, 2), new Vector2Int(7, 2));
            Door(new Vector2Int(2, 4), new Vector2Int(2, 5));
            Door(new Vector2Int(6, 4), new Vector2Int(6, 5));
            Door(new Vector2Int(10, 4), new Vector2Int(10, 5));
            // Windows on the outside walls.
            foreach (var x in new[] { 1, 5, 8, 10, 13, 14 }) Window(new Vector2Int(x, 0), new Vector2Int(x, -1));
            foreach (var x in new[] { 1, 3, 9, 10, 13, 14 }) Window(new Vector2Int(x, 8), new Vector2Int(x, 9));
            foreach (var z in new[] { 2, 6, 7 }) Window(new Vector2Int(0, z), new Vector2Int(-1, z));
            foreach (var z in new[] { 1, 3, 6, 7 }) { Window(new Vector2Int(11, z), new Vector2Int(12, z)); Window(new Vector2Int(15, z), new Vector2Int(16, z)); }

            var save = LoadSave();
            if (save != null && save.rooms != null)
                foreach (var id in save.rooms)
                {
                    var exp = Expansions.Find(e => e.Id == id);
                    if (exp != null) OpenExpansion(exp, false);
                }

            BuildFloors();
            BuildWalls();
            if (save != null && save.items != null && save.items.Count > 0)
            {
                foreach (var entry in save.items)
                {
                    var item = BuildItems.Get(entry.id);
                    if (item != null) PlaceItem(item, new Vector2Int(entry.x, entry.z), entry.r, false);
                }
            }
            else
            {
                Furnish();
            }
        }

        void AddRoom(string name, RectInt area, Material floor)
        {
            rooms.Add(new Room { Name = name, Area = area, Floor = floor });
            for (int x = area.xMin; x < area.xMax; x++)
                for (int z = area.yMin; z < area.yMax; z++)
                    roomAt[new Vector2Int(x, z)] = rooms.Count;
        }

        static long Key(Vector2Int a, Vector2Int b)
        {
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) { var t = a; a = b; b = t; }
            return ((long)(a.x + 512) << 48) | ((long)(a.y + 512) << 32) | ((long)(b.x + 512) << 16) | (long)(b.y + 512);
        }

        void Door(Vector2Int a, Vector2Int b)
        {
            doors.Add(Key(a, b));
            windows.Remove(Key(a, b));
            doorCells.Add(a);
            doorCells.Add(b);
        }

        void Window(Vector2Int a, Vector2Int b) => windows.Add(Key(a, b));

        public int RoomOf(Vector2Int c) => roomAt.TryGetValue(c, out var r) ? r : 0;
        public bool IsInside(Vector3 world) => RoomOf(HouseGrid.ToCell(world)) != 0;

        public string RoomName(Vector3 world)
        {
            int index = RoomOf(HouseGrid.ToCell(world));
            return index > 0 ? rooms[index - 1].Name : "Outside";
        }

        public Vector2Int RandomRoomCell()
        {
            var room = rooms[Random.Range(0, rooms.Count)].Area;
            return new Vector2Int(Random.Range(room.xMin, room.xMax), Random.Range(room.yMin, room.yMax));
        }

        // ---------- Floors and walls ----------

        void BuildFloors()
        {
            foreach (var room in rooms) if (room.FloorObject == null) BuildFloor(room);
        }

        void BuildFloor(Room room)
        {
            var a = room.Area;
            var floor = Shapes.RoundedBox(transform, new Vector3(a.center.x, -0.05f, a.center.y), new Vector3(a.width, 0.1f, a.height), room.Floor, room.Name + " floor", true, 0.01f);
            floor.layer = Layers.Floor;
            room.FloorObject = floor;
            // Planks or tiles: thin grooves give the floor texture and catch the light.
            bool planks = room.Floor == Palette.WoodWarm || room.Floor == Palette.WoodLight;
            bool tiles = room.Floor == Palette.TileCream || room.Floor == Palette.TileMint;
            var groove = Shapes.Mat(room.Floor.HasProperty("_BaseColor") ? room.Floor.GetColor("_BaseColor") * 0.86f : Color.gray, 0.2f);
            if (planks)
                for (float z = a.yMin + 0.25f; z < a.yMax; z += 0.25f)
                    Shapes.RoundedBox(floor.transform, new Vector3(0, 0.051f, z - a.center.y), new Vector3(a.width, 0.004f, 0.012f), groove, "Groove", false, 0.001f);
            if (tiles)
            {
                for (float z = a.yMin + 0.5f; z < a.yMax; z += 0.5f)
                    Shapes.RoundedBox(floor.transform, new Vector3(0, 0.051f, z - a.center.y), new Vector3(a.width, 0.004f, 0.02f), groove, "Grout", false, 0.001f);
                for (float x = a.xMin + 0.5f; x < a.xMax; x += 0.5f)
                    Shapes.RoundedBox(floor.transform, new Vector3(x - a.center.x, 0.051f, 0), new Vector3(0.02f, 0.004f, a.height), groove, "Grout", false, 0.001f);
            }
        }

        void BuildWalls()
        {
            foreach (var wall in walls) Destroy(wall.Holder.gameObject);
            walls.Clear();
            Grid.ClearWalls();
            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            foreach (var room in rooms)
            {
                minX = Mathf.Min(minX, room.Area.xMin); minZ = Mathf.Min(minZ, room.Area.yMin);
                maxX = Mathf.Max(maxX, room.Area.xMax); maxZ = Mathf.Max(maxZ, room.Area.yMax);
            }
            for (int x = minX - 1; x <= maxX; x++)
            {
                for (int z = minZ - 1; z <= maxZ; z++)
                {
                    var c = new Vector2Int(x, z);
                    TryWall(c, c + Vector2Int.right);
                    TryWall(c, c + Vector2Int.up);
                }
            }
        }

        void TryWall(Vector2Int a, Vector2Int b)
        {
            int ra = RoomOf(a), rb = RoomOf(b);
            if (ra == rb) return;
            long key = Key(a, b);
            bool door = doors.Contains(key);
            bool window = windows.Contains(key) && (ra == 0 || rb == 0);
            if (!door) Grid.SetWall(a, b, true);

            var center = (HouseGrid.ToWorld(a) + HouseGrid.ToWorld(b)) * 0.5f;
            bool alongX = a.y != b.y; // wall runs along X when the cells differ in Z
            float yaw = alongX ? 0 : 90;
            var holder = new GameObject(door ? "Doorway" : window ? "Window" : "Wall").transform;
            holder.SetParent(wallRoot, false);
            holder.localPosition = center;
            holder.localRotation = Quaternion.Euler(0, yaw, 0);

            // The wall itself: painted plaster inside, with a baseboard and a top cap.
            bool exterior = ra == 0 || rb == 0;
            var paint = exterior ? Palette.WallOuter : Palette.WallInner;
            if (door)
            {
                Shapes.RoundedBox(holder, new Vector3(-0.44f, WallHeight / 2, 0), new Vector3(0.12f, WallHeight, WallThickness), paint, "Jamb", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0.44f, WallHeight / 2, 0), new Vector3(0.12f, WallHeight, WallThickness), paint, "Jamb", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight - 0.25f, 0), new Vector3(1.0f, 0.5f, WallThickness), paint, "Header", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight - 0.52f, 0), new Vector3(0.82f, 0.06f, WallThickness + 0.04f), Palette.Trim, "Frame", false, 0.01f);
            }
            else if (window)
            {
                Shapes.RoundedBox(holder, new Vector3(0, 0.45f, 0), new Vector3(1.0f, 0.9f, WallThickness), paint, "Below", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight - 0.3f, 0), new Vector3(1.0f, 0.6f, WallThickness), paint, "Above", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(-0.44f, 1.35f, 0), new Vector3(0.12f, 0.9f, WallThickness), paint, "Side", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0.44f, 1.35f, 0), new Vector3(0.12f, 0.9f, WallThickness), paint, "Side", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, 0.92f, 0), new Vector3(0.86f, 0.05f, WallThickness + 0.1f), Palette.Trim, "Sill", false, 0.01f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.35f, 0), new Vector3(0.78f, 0.82f, 0.02f), Palette.Glass, "Glass", false, 0.005f);
                Shapes.RoundedBox(holder, new Vector3(0, 1.35f, 0), new Vector3(0.03f, 0.84f, 0.04f), Palette.Trim, "Mullion", false, 0.005f);
            }
            else
            {
                Shapes.RoundedBox(holder, new Vector3(0, WallHeight / 2, 0), new Vector3(1.0f + WallThickness * 0.5f, WallHeight, WallThickness), paint, "Plaster", false, 0.01f);
            }
            if (!door)
                Shapes.RoundedBox(holder, new Vector3(0, 0.06f, 0), new Vector3(1.0f + WallThickness * 0.5f, 0.12f, WallThickness + 0.03f), Palette.Trim, "Baseboard", false, 0.01f);
            walls.Add(new Wall { Holder = holder, Center = center, A = a, B = b });
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Vector3 forward = cam.transform.forward;
            forward.y = 0;
            forward.Normalize();
            foreach (var wall in walls)
            {
                // Drop a wall when the room behind it (away from the camera) would be hidden.
                var far = Vector3.Dot(HouseGrid.ToWorld(wall.A) - wall.Center, forward) > 0 ? wall.A : wall.B;
                bool cut = ShowAllCut || RoomOf(far) != 0;
                if (WalkTarget != null && !ShowAllCut)
                {
                    cut = false;
                    if (!WalkEyes)
                    {
                        // Is this wall in the way, between the camera and the pet?
                        var a = cam.transform.position; a.y = 0;
                        var b = WalkTarget.position; b.y = 0;
                        var ab = b - a;
                        float t = Mathf.Clamp01(Vector3.Dot(wall.Center - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.001f));
                        cut = t > 0.02f && t < 0.98f && (a + ab * t - wall.Center).magnitude < 0.9f;
                    }
                }
                float target = cut ? CutHeight / WallHeight : 1;
                wall.Shown = Mathf.MoveTowards(wall.Shown, target, Time.deltaTime * 3f);
                wall.Holder.localScale = new Vector3(1, wall.Shown, 1);
            }
        }

        // ---------- Adding rooms ----------

        void OpenExpansion(Expansion exp, bool rebuild)
        {
            exp.Owned = true;
            AddRoom(exp.Name, exp.Area, exp.Floor);
            Door(exp.DoorA, exp.DoorB);
            if (rebuild)
            {
                BuildFloors();
                BuildWalls();
            }
        }

        public void BuyExpansion(Expansion exp)
        {
            if (exp.Owned) return;
            OpenExpansion(exp, true);
            Save();
            Changed?.Invoke();
        }

        // ---------- Furniture ----------

        public static Vector2Int Dims(BuildItem item, int rot) => rot % 2 == 0 ? new Vector2Int(item.W, item.D) : new Vector2Int(item.D, item.W);

        public static IEnumerable<Vector2Int> Footprint(BuildItem item, Vector2Int anchor, int rot)
        {
            var d = Dims(item, rot);
            for (int x = 0; x < d.x; x++)
                for (int z = 0; z < d.y; z++)
                    yield return new Vector2Int(anchor.x + x, anchor.y + z);
        }

        public static Vector3 FootprintCenter(BuildItem item, Vector2Int anchor, int rot)
        {
            var d = Dims(item, rot);
            return new Vector3(anchor.x + d.x * 0.5f, 0, anchor.y + d.y * 0.5f);
        }

        /// Whether the item fits here: every tile inside one room, nothing in the way, doorways kept clear.
        /// The backyard behind the house, where yard pieces go.
        public static readonly RectInt Yard = new RectInt(0, 10, 12, 5);

        public bool CanPlace(BuildItem item, Vector2Int anchor, int rot, PlacedItem ignore = null)
        {
            int room = -1;
            bool yardItem = item.Category == "Yard";
            foreach (var c in Footprint(item, anchor, rot))
            {
                int r = RoomOf(c);
                if (yardItem) r = Yard.Contains(c) ? 99 : 0;
                if (r == 0) return false;
                if (room >= 0 && r != room) return false;
                room = r;
                if (!item.Blocks) continue;
                if (doorCells.Contains(c)) return false;
                foreach (var other in Placed)
                {
                    if (other == ignore || !other.Item.Blocks) continue;
                    foreach (var oc in other.Cells) if (oc == c) return false;
                }
            }
            return true;
        }

        /// Builds how a piece looks (the art-pack model, or a stand-in) without placing it.
        public static GameObject CreateVisual(Transform parent, BuildItem item, Vector3 position, float yaw)
        {
            GameObject go;
            if (Catalog.Find(item.Models) == null && item.StandIn != null)
            {
                go = new GameObject(item.Name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                item.StandIn(go.transform);
            }
            else
            {
                // The art pack's models face -Z; ours face +Z, so turn them around.
                go = Catalog.Spawn(parent, item.Models, position, yaw + 180, item.Size, true, item.Name);
                BuildItems.Paint(go, item);
                if (Catalog.Find(item.Models) == null)
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Shapes.Mat(item.Tint, 0.3f);
                else if (item.Topper != null && Catalog.Find(item.Topper) != null)
                {
                    var top = Catalog.Spawn(go.transform, item.Topper, new Vector3(0, item.TopperHeight, 0), 0, item.TopperSize, true, "Top");
                    top.transform.localRotation = Quaternion.identity;
                }
            }
            return go;
        }

        public static Vector3 ModelPosition(BuildItem item, Vector2Int anchor, int rot)
        {
            var front = Quaternion.Euler(0, rot * 90, 0) * Vector3.forward;
            return FootprintCenter(item, anchor, rot) - front * item.Push;
        }

        public PlacedItem PlaceItem(BuildItem item, Vector2Int anchor, int rot, bool save = true)
        {
            rot = ((rot % 4) + 4) % 4;
            float yaw = rot * 90;
            var front = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var center = FootprintCenter(item, anchor, rot);
            var position = center - front * item.Push;
            var go = CreateVisual(furnitureRoot, item, position, yaw);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = item.Blocks ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            var collider = go.AddComponent<BoxCollider>();
            var bounds = Catalog.LocalBounds(go.transform, go.transform);
            collider.center = bounds.center;
            collider.size = bounds.size + new Vector3(0.05f, item.Blocks ? 0.05f : 0.08f, 0.05f);
            go.layer = Layers.Furniture;

            var placed = go.AddComponent<PlacedItem>();
            placed.Item = item;
            placed.Anchor = anchor;
            placed.Rot = rot;
            placed.Cells = new List<Vector2Int>(Footprint(item, anchor, rot));
            if (item.Blocks) foreach (var c in placed.Cells) Grid.Block(c);
            Placed.Add(placed);

            if (item.Actions != null)
            {
                var use = go.AddComponent<Interactable>();
                use.Title = item.Name;
                var depth = Dims(item, rot);
                float half = (rot % 2 == 0 ? depth.y : depth.x) * 0.5f;
                use.UsePoint = center + front * (half + 0.45f);
                use.FacePoint = center;
                if (item.SitHeight >= 0) use.OnPoint = center + Vector3.up * item.SitHeight;
                item.Actions(use);
                Objects.Add(use);
                placed.Use = use;
            }
            if (save) { Save(); Changed?.Invoke(); }
            return placed;
        }

        public void RemoveItem(PlacedItem placed, bool save = true)
        {
            if (placed.Item.Blocks) foreach (var c in placed.Cells) Grid.Block(c, false);
            Placed.Remove(placed);
            if (placed.Use != null)
            {
                Objects.Remove(placed.Use);
                Removed?.Invoke(placed.Use);
            }
            Destroy(placed.gameObject);
            if (save) { Save(); Changed?.Invoke(); }
        }

        void Furnish()
        {
            void P(string id, int x, int z, int rot = 0) { var item = BuildItems.Get(id); if (item != null) PlaceItem(item, new Vector2Int(x, z), rot, false); }
            // Living room
            P("rug", 1, 1);
            P("sofa", 2, 4, 2);
            P("tv", 2, 0, 0);
            P("coffeeTable", 2, 2);
            P("floorLamp", 0, 4);
            P("plant", 6, 4);
            P("bookcase", 0, 0, 1);
            P("armchair", 5, 2, 3);
            // Kitchen
            P("counter", 8, 4, 2);
            P("stove", 9, 4, 2);
            P("kitchenSink", 10, 4, 2);
            P("fridge", 11, 4, 2);
            P("diningTable", 8, 1);
            P("chair", 7, 1, 1);
            P("chair", 10, 1, 3);
            P("highChair", 10, 2, 3);
            P("bowl", 11, 0);
            // Bedroom
            P("roundRug", 1, 5);
            P("bed", 1, 7, 2);
            P("crib", 3, 8, 2);
            P("sideTable", 0, 8);
            P("dresser", 4, 6, 3);
            // Bathroom
            P("bathMat", 6, 7);
            P("tub", 5, 8, 2);
            P("toilet", 7, 6, 3);
            P("bathSink", 5, 6, 1);
            P("changingTable", 7, 8, 2);
            // Playroom
            P("playRug", 9, 6);
            P("teddy", 10, 8, 2);
            P("radio", 8, 8, 2);
            P("cushion", 11, 5, 3);
            P("bookshelfLow", 9, 8, 2);
            P("toyBlocks", 9, 6);
        }

        // ---------- Saving ----------

        [System.Serializable]
        class SavedItem { public string id; public int x, z, r; }

        [System.Serializable]
        class SaveData { public List<SavedItem> items = new List<SavedItem>(); public List<string> rooms = new List<string>(); }

        SaveData LoadSave()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<SaveData>(json); }
            catch (System.Exception) { return null; }
        }

        public void Save()
        {
            var data = new SaveData();
            foreach (var p in Placed) data.items.Add(new SavedItem { id = p.Item.Id, x = p.Anchor.x, z = p.Anchor.y, r = p.Rot });
            foreach (var e in Expansions) if (e.Owned) data.rooms.Add(e.Id);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }

    /// Marks a piece of furniture that was placed on the grid, so build mode can move or sell it.
    public class PlacedItem : MonoBehaviour
    {
        public BuildItem Item;
        public Vector2Int Anchor;
        public int Rot;
        public List<Vector2Int> Cells;
        public Interactable Use;
    }

    public static class Layers
    {
        public const int Floor = 8;
        public const int Furniture = 9;
        public const int Pet = 10;
    }

    /// The house's colors and materials in one place.
    public static class Palette
    {
        public static readonly Material WoodWarm = Shapes.Mat(Shapes.Hex("#C98F5E"), 0.45f);
        public static readonly Material WoodLight = Shapes.Mat(Shapes.Hex("#E2BC8E"), 0.45f);
        public static readonly Material TileCream = Shapes.Mat(Shapes.Hex("#F3E9DA"), 0.7f);
        public static readonly Material TileMint = Shapes.Mat(Shapes.Hex("#CFEFE3"), 0.75f);
        public static readonly Material CarpetLilac = Shapes.Mat(Shapes.Hex("#D9CCF2"), 0.05f);
        public static readonly Material CarpetPink = Shapes.Mat(Shapes.Hex("#F6D3DF"), 0.05f);
        public static readonly Material WallInner = Shapes.Mat(Shapes.Hex("#FBF4EC"), 0.15f);
        public static readonly Material WallOuter = Shapes.Mat(Shapes.Hex("#F6E3D3"), 0.1f);
        public static readonly Material Trim = Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.5f);
        public static readonly Material Glass = Shapes.Mat(new Color(0.75f, 0.9f, 1f), 0.95f);
        public static readonly Material Grass = Shapes.Mat(Shapes.Hex("#8CCB6A"), 0.15f);
        public static readonly Material Leaf = Shapes.Mat(Shapes.Hex("#5FAE5A"), 0.25f);
        public static readonly Material Stone = Shapes.Mat(Shapes.Hex("#D8D3CC"), 0.3f);
    }
}
