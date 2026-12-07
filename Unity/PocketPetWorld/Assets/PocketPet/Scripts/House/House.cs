using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The starter home: five rooms with walls, doors, windows, floors and furniture,
    /// set on a grassy lot. Walls between the camera and a room drop down so you can
    /// always see inside.
    public class House : MonoBehaviour
    {
        public HouseGrid Grid { get; private set; }
        public readonly List<Interactable> Objects = new List<Interactable>();
        public Vector3 Center => new Vector3(6, 0, 4.5f);
        public Vector3 FrontDoor => new Vector3(3.5f, 0, -0.5f);

        class Room
        {
            public string Name;
            public RectInt Area;
            public Material Floor;
        }

        class Wall
        {
            public Transform Holder;
            public Vector3 Center;
            public Vector2Int A, B;
            public float Shown = 1;
        }

        readonly List<Room> rooms = new List<Room>();
        readonly List<Wall> walls = new List<Wall>();
        readonly HashSet<long> doors = new HashSet<long>();
        readonly HashSet<long> windows = new HashSet<long>();
        int[,] roomAt;
        Transform wallRoot, furnitureRoot;
        Camera cam;

        const float WallHeight = 2.6f;
        const float WallThickness = 0.14f;
        const float CutHeight = 0.32f;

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
            Grid = new HouseGrid(12, 9);
            roomAt = new int[12, 9];
            wallRoot = new GameObject("Walls").transform;
            wallRoot.SetParent(transform, false);
            furnitureRoot = new GameObject("Furniture").transform;
            furnitureRoot.SetParent(transform, false);

            AddRoom("Living room", new RectInt(0, 0, 7, 5), Palette.WoodWarm);
            AddRoom("Kitchen", new RectInt(7, 0, 5, 5), Palette.TileCream);
            AddRoom("Bedroom", new RectInt(0, 5, 5, 4), Palette.CarpetLilac);
            AddRoom("Bathroom", new RectInt(5, 5, 3, 4), Palette.TileMint);
            AddRoom("Playroom", new RectInt(8, 5, 4, 4), Palette.WoodLight);

            // Doors: the front door and one between each pair of connected rooms.
            Door(new Vector2Int(3, 0), new Vector2Int(3, -1));
            Door(new Vector2Int(6, 2), new Vector2Int(7, 2));
            Door(new Vector2Int(2, 4), new Vector2Int(2, 5));
            Door(new Vector2Int(6, 4), new Vector2Int(6, 5));
            Door(new Vector2Int(10, 4), new Vector2Int(10, 5));
            // Windows on the outside walls.
            foreach (var x in new[] { 1, 5, 8, 10 }) Window(new Vector2Int(x, 0), new Vector2Int(x, -1));
            foreach (var x in new[] { 1, 3, 9, 10 }) Window(new Vector2Int(x, 8), new Vector2Int(x, 9));
            foreach (var z in new[] { 2, 6, 7 }) Window(new Vector2Int(0, z), new Vector2Int(-1, z));
            foreach (var z in new[] { 1, 3, 6, 7 }) Window(new Vector2Int(11, z), new Vector2Int(12, z));

            BuildFloors();
            BuildWalls();
            Furnish();
        }

        void AddRoom(string name, RectInt area, Material floor)
        {
            rooms.Add(new Room { Name = name, Area = area, Floor = floor });
            for (int x = area.xMin; x < area.xMax; x++)
                for (int z = area.yMin; z < area.yMax; z++)
                {
                    Grid.SetFloor(new Vector2Int(x, z), true);
                    roomAt[x, z] = rooms.Count;
                }
        }

        static long Key(Vector2Int a, Vector2Int b)
        {
            if (a.x > b.x || (a.x == b.x && a.y > b.y)) { var t = a; a = b; b = t; }
            return ((long)(a.x + 512) << 48) | ((long)(a.y + 512) << 32) | ((long)(b.x + 512) << 16) | (long)(b.y + 512);
        }

        void Door(Vector2Int a, Vector2Int b) => doors.Add(Key(a, b));
        void Window(Vector2Int a, Vector2Int b) => windows.Add(Key(a, b));

        int RoomOf(Vector2Int c) => Grid.IsFloor(c) ? roomAt[c.x, c.y] : 0;

        public string RoomName(Vector3 world)
        {
            int index = RoomOf(HouseGrid.ToCell(world));
            return index > 0 ? rooms[index - 1].Name : "Outside";
        }

        void BuildFloors()
        {
            foreach (var room in rooms)
            {
                var a = room.Area;
                var floor = Shapes.RoundedBox(transform, new Vector3(a.center.x, -0.05f, a.center.y), new Vector3(a.width, 0.1f, a.height), room.Floor, room.Name + " floor", true, 0.01f);
                floor.layer = Layers.Floor;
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
        }

        void BuildWalls()
        {
            for (int x = -1; x <= Grid.Width; x++)
            {
                for (int z = -1; z <= Grid.Depth; z++)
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
            bool window = windows.Contains(key);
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
                bool cut = RoomOf(far) != 0;
                float target = cut ? CutHeight / WallHeight : 1;
                wall.Shown = Mathf.MoveTowards(wall.Shown, target, Time.deltaTime * 3f);
                wall.Holder.localScale = new Vector3(1, wall.Shown, 1);
            }
        }

        // ---------- Furniture ----------

        Interactable Place(string label, string[] models, Vector2 cell, float yaw, Vector3 size, Vector2Int[] footprint, Vector2 use, float useFacing)
        {
            var go = Catalog.Spawn(furnitureRoot, models, new Vector3(cell.x, 0, cell.y), yaw, size, true, label);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            if (footprint != null) foreach (var c in footprint) Grid.Block(c);
            var collider = go.AddComponent<BoxCollider>();
            var bounds = Catalog.LocalBounds(go.transform, go.transform);
            collider.center = bounds.center;
            collider.size = bounds.size + Vector3.one * 0.05f;
            go.layer = Layers.Furniture;
            var item = go.AddComponent<Interactable>();
            item.Title = label;
            item.UsePoint = new Vector3(use.x, 0, use.y);
            item.FacePoint = new Vector3(cell.x, 0, cell.y);
            Objects.Add(item);
            return item;
        }

        GameObject Decor(string[] models, Vector2 cell, float yaw, Vector3 size, params Vector2Int[] footprint)
        {
            var go = Catalog.Spawn(furnitureRoot, models, new Vector3(cell.x, 0, cell.y), yaw, size, true, models[0]);
            foreach (var c in footprint) Grid.Block(c);
            return go;
        }

        static Vector2Int C(int x, int z) => new Vector2Int(x, z);

        void Furnish()
        {
            // Living room
            Place("Sofa", new[] { "loungeSofa", "loungeDesignSofa", "sofa" }, new Vector2(3.0f, 3.95f), 180, new Vector3(2.2f, 0.95f, 0.95f), new[] { C(2, 3), C(3, 3) }, new Vector2(3.0f, 2.6f), 0)
                .Add("Watch TV", NeedKind.Fun, 0.45f, 9, PetPose.Sit, "Ooh, my show!")
                .Add("Nap", NeedKind.Comfort, 0.6f, 10, PetPose.Sleep, "Just resting my eyes...")
                .OnPoint = new Vector3(3.0f, 0.42f, 3.9f);
            var tv = Place("TV", new[] { "televisionModern", "televisionVintage", "television" }, new Vector2(3.0f, 0.55f), 0, new Vector3(1.4f, 1.2f, 0.5f), new[] { C(3, 0) }, new Vector2(3.0f, 1.6f), 180);
            tv.Add("Watch cartoons", NeedKind.Fun, 0.4f, 8, PetPose.Sit, "Cartoons!");
            Decor(new[] { "cabinetTelevision", "cabinetTelevisionDoors" }, new Vector2(3.0f, 0.4f), 0, new Vector3(1.8f, 0.55f, 0.5f), C(2, 0), C(4, 0));
            Decor(new[] { "tableCoffee", "tableCoffeeGlass", "tableCoffeeSquare" }, new Vector2(3.0f, 2.1f), 0, new Vector3(1.2f, 0.45f, 0.6f), C(3, 2));
            Decor(new[] { "rugRectangle", "rugRounded", "rugRound" }, new Vector2(3.0f, 2.3f), 0, new Vector3(3.0f, 0.03f, 2.2f));
            Decor(new[] { "lampRoundFloor", "lampSquareFloor" }, new Vector2(0.5f, 4.5f), 0, new Vector3(0.5f, 1.7f, 0.5f), C(0, 4));
            Decor(new[] { "pottedPlant", "plantSmall1", "plantSmall2" }, new Vector2(6.45f, 4.45f), 0, new Vector3(0.6f, 1.2f, 0.6f), C(6, 4));
            var books = Place("Bookcase", new[] { "bookcaseOpen", "bookcaseClosedWide", "bookcaseOpenLow" }, new Vector2(0.35f, 1.0f), 90, new Vector3(1.6f, 2.0f, 0.5f), new[] { C(0, 0), C(0, 1) }, new Vector2(1.3f, 1.0f), 270);
            books.Add("Read a book", NeedKind.Fun, 0.3f, 8, PetPose.Read, "Once upon a time...");
            Decor(new[] { "loungeChair", "loungeDesignChair", "chairCushion" }, new Vector2(5.4f, 2.2f), 270, new Vector3(0.9f, 0.9f, 0.9f), C(5, 2));

            // Kitchen
            Decor(new[] { "kitchenCabinet", "kitchenCabinetDrawer" }, new Vector2(8.5f, 4.6f), 180, new Vector3(1.0f, 0.95f, 0.65f), C(8, 4));
            Decor(new[] { "kitchenStove", "kitchenStoveElectric" }, new Vector2(9.5f, 4.6f), 180, new Vector3(1.0f, 0.95f, 0.65f), C(9, 4));
            Decor(new[] { "kitchenSink", "kitchenCabinetUpper" }, new Vector2(10.5f, 4.6f), 180, new Vector3(1.0f, 0.95f, 0.65f), C(10, 4));
            var fridge = Place("Fridge", new[] { "kitchenFridge", "kitchenFridgeLarge", "kitchenFridgeTall" }, new Vector2(11.5f, 4.55f), 180, new Vector3(0.9f, 2.0f, 0.75f), new[] { C(11, 4) }, new Vector2(11.5f, 3.4f), 0);
            fridge.Add("Grab a snack", NeedKind.Hunger, 0.35f, 5, PetPose.Eat, "Snack time!");
            Decor(new[] { "tableRound", "table", "tableCloth" }, new Vector2(9.0f, 1.6f), 0, new Vector3(1.3f, 0.8f, 1.3f), C(9, 1), C(8, 1));
            Decor(new[] { "chair", "chairModernCushion", "chairCushion" }, new Vector2(8.0f, 1.6f), 90, new Vector3(0.55f, 1.0f, 0.55f));
            Decor(new[] { "chair", "chairModernCushion", "chairCushion" }, new Vector2(10.0f, 1.6f), 270, new Vector3(0.55f, 1.0f, 0.55f));
            var bowl = Place("Food bowl", new[] { "petBowl", "bowl" }, new Vector2(11.4f, 0.6f), 0, new Vector3(0.55f, 0.25f, 0.55f), new[] { C(11, 0) }, new Vector2(11.4f, 1.5f), 180);
            bowl.Add("Eat dinner", NeedKind.Hunger, 0.75f, 8, PetPose.Eat, "Yum yum yum!");
            if (Catalog.Find("petBowl", "bowl") == null) FoodBowl(bowl.transform);

            // Bedroom
            var bed = Place("Bed", new[] { "bedDouble", "bedSingle", "bed" }, new Vector2(2.0f, 7.75f), 180, new Vector3(2.0f, 1.1f, 2.3f), new[] { C(1, 7), C(2, 7), C(1, 8), C(2, 8) }, new Vector2(3.4f, 7.5f), 270);
            bed.Add("Sleep", NeedKind.Energy, 0.95f, 16, PetPose.Sleep, "Good night...")
               .Add("Snuggle in", NeedKind.Comfort, 0.5f, 8, PetPose.Sleep, "So cozy.");
            bed.OnPoint = new Vector3(2.0f, 0.62f, 7.4f);
            Decor(new[] { "sideTable", "sideTableDrawers" }, new Vector2(0.45f, 8.5f), 90, new Vector3(0.5f, 0.6f, 0.5f), C(0, 8));
            Decor(new[] { "lampSquareTable", "lampRoundTable" }, new Vector2(0.45f, 8.5f), 0, new Vector3(0.28f, 0.5f, 0.28f)).transform.position += Vector3.up * 0.6f;
            Decor(new[] { "rugRound", "rugRounded" }, new Vector2(2.2f, 6.0f), 0, new Vector3(2.0f, 0.03f, 1.4f));
            Decor(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer", "cabinetBed" }, new Vector2(4.55f, 6.0f), 270, new Vector3(1.2f, 1.9f, 0.6f), C(4, 6));

            // Bathroom
            var tub = Place("Bathtub", new[] { "bathtub" }, new Vector2(6.0f, 8.4f), 0, new Vector3(1.9f, 0.7f, 0.85f), new[] { C(5, 8), C(6, 8) }, new Vector2(6.0f, 7.3f), 0);
            tub.Add("Bubble bath", NeedKind.Hygiene, 0.9f, 10, PetPose.Bathe, "Bubbles!");
            tub.OnPoint = new Vector3(6.0f, 0.3f, 8.4f);
            Decor(new[] { "toilet", "toiletSquare" }, new Vector2(7.55f, 6.0f), 270, new Vector3(0.5f, 0.9f, 0.75f), C(7, 6));
            var sink = Place("Sink", new[] { "bathroomSink", "bathroomSinkSquare" }, new Vector2(5.45f, 6.1f), 90, new Vector3(0.7f, 1.0f, 0.55f), new[] { C(5, 6) }, new Vector2(6.3f, 6.1f), 270);
            sink.Add("Wash up", NeedKind.Hygiene, 0.35f, 5, PetPose.Bathe, "Squeaky clean!");
            Decor(new[] { "rugRectangle", "rugDoormat" }, new Vector2(6.3f, 7.0f), 90, new Vector3(1.0f, 0.03f, 0.6f));

            // Playroom
            var bear = Place("Teddy bear", new[] { "bear", "teddyBear" }, new Vector2(10.9f, 8.3f), 200, new Vector3(0.6f, 0.7f, 0.5f), new[] { C(10, 8) }, new Vector2(10.4f, 7.4f), 20);
            bear.Add("Play with teddy", NeedKind.Fun, 0.6f, 8, PetPose.Play, "Best friends!")
                .Add("Hug teddy", NeedKind.Social, 0.35f, 6, PetPose.Sit, "Hug!");
            var radio = Place("Radio", new[] { "radio" }, new Vector2(8.45f, 8.5f), 135, new Vector3(0.5f, 0.45f, 0.35f), new[] { C(8, 8) }, new Vector2(9.2f, 7.7f), 315);
            radio.Add("Dance", NeedKind.Fun, 0.55f, 9, PetPose.Dance, "This is my jam!");
            var cushion = Place("Pet cushion", new[] { "petBed", "cushion" }, new Vector2(11.2f, 6.0f), 0, new Vector3(1.0f, 0.3f, 1.0f), new[] { C(11, 5), C(11, 6) }, new Vector2(10.2f, 6.0f), 90);
            cushion.Add("Curl up", NeedKind.Comfort, 0.7f, 9, PetPose.Sleep, "Mmm, my spot.")
                   .Add("Nap", NeedKind.Energy, 0.5f, 10, PetPose.Sleep, "Zzz...");
            cushion.OnPoint = new Vector3(11.2f, 0.18f, 6.0f);
            if (Catalog.Find("petBed", "cushion") == null) PetBed(cushion.transform);
            Decor(new[] { "rugRound", "rugRounded" }, new Vector2(10.0f, 7.0f), 0, new Vector3(2.4f, 0.03f, 2.4f));
            Decor(new[] { "books", "bookcaseOpenLow" }, new Vector2(9.5f, 8.6f), 0, new Vector3(0.9f, 0.9f, 0.4f), C(9, 8));

            BuildLot();
        }

        void FoodBowl(Transform holder)
        {
            foreach (Transform child in holder) Destroy(child.gameObject);
            Shapes.Cylinder(holder, new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.06f, 0.5f), Shapes.Mat(Shapes.Hex("#FF7FA6"), 0.6f), "Bowl");
            Shapes.Cylinder(holder, new Vector3(0, 0.11f, 0), new Vector3(0.4f, 0.02f, 0.4f), Shapes.Mat(Shapes.Hex("#C98A4B"), 0.2f), "Kibble");
        }

        void PetBed(Transform holder)
        {
            foreach (Transform child in holder) Destroy(child.gameObject);
            var ring = Shapes.Cylinder(holder, new Vector3(0, 0.1f, 0), new Vector3(1.0f, 0.1f, 1.0f), Shapes.Mat(Shapes.Hex("#B9A4FF"), 0.15f), "Ring");
            Shapes.Cylinder(holder, new Vector3(0, 0.16f, 0), new Vector3(0.8f, 0.05f, 0.8f), Shapes.Mat(Shapes.Hex("#FFF3E6"), 0.1f), "Pillow");
        }

        void BuildLot()
        {
            var grass = Shapes.RoundedBox(transform, new Vector3(6, -0.16f, 4.5f), new Vector3(30, 0.2f, 26), Palette.Grass, "Lawn", true, 0.05f);
            grass.layer = Layers.Floor;
            // A stone path to the front door.
            for (int i = 0; i < 5; i++)
                Shapes.RoundedBox(transform, new Vector3(3.5f + Mathf.Sin(i * 1.3f) * 0.12f, -0.04f, -1.0f - i * 0.9f), new Vector3(0.8f, 0.06f, 0.6f), Palette.Stone, "Stepping stone", false, 0.08f);
            // Hedges and round trees around the lot.
            var leaf = Palette.Leaf;
            var trunk = Shapes.Mat(Shapes.Hex("#8A6142"), 0.2f);
            Vector2[] trees = { new Vector2(-2.5f, -2f), new Vector2(14.5f, -1.5f), new Vector2(-3f, 9f), new Vector2(15f, 10f), new Vector2(9f, -4f) };
            foreach (var t in trees)
            {
                Shapes.Cylinder(transform, new Vector3(t.x, 0.8f, t.y), new Vector3(0.3f, 0.8f, 0.3f), trunk, "Trunk");
                Shapes.Ball(transform, new Vector3(t.x, 2.3f, t.y), 2.2f, leaf, "Crown");
                Shapes.Ball(transform, new Vector3(t.x + 0.6f, 1.9f, t.y + 0.3f), 1.5f, leaf, "Crown");
            }
            for (int i = 0; i < 6; i++)
            {
                Shapes.RoundedBox(transform, new Vector3(-0.9f, 0.4f, 0.5f + i * 1.4f), new Vector3(0.7f, 0.8f, 1.2f), leaf, "Hedge", false, 0.3f);
                Shapes.RoundedBox(transform, new Vector3(12.9f, 0.4f, 0.5f + i * 1.4f), new Vector3(0.7f, 0.8f, 1.2f), leaf, "Hedge", false, 0.3f);
            }
            Vector3[] flowers = { new Vector3(1, 0, -0.8f), new Vector3(2, 0, -0.9f), new Vector3(5, 0, -0.8f), new Vector3(6, 0, -0.9f), new Vector3(9, 0, -0.8f) };
            var petals = new[] { "#FF8FB1", "#FFD36E", "#B9A4FF", "#FF9F5A", "#7FD1FF" };
            for (int i = 0; i < flowers.Length; i++)
            {
                Shapes.Ball(transform, flowers[i] + Vector3.up * 0.22f, 0.32f, Shapes.Mat(Shapes.Hex(petals[i]), 0.4f), "Flower");
                Shapes.Ball(transform, flowers[i] + new Vector3(0.25f, 0.15f, 0.1f), 0.28f, leaf, "Bush");
            }
        }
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
        public static readonly Material WallInner = Shapes.Mat(Shapes.Hex("#FBF4EC"), 0.15f);
        public static readonly Material WallOuter = Shapes.Mat(Shapes.Hex("#F6E3D3"), 0.1f);
        public static readonly Material Trim = Shapes.Mat(Shapes.Hex("#FFFFFF"), 0.5f);
        public static readonly Material Glass = Shapes.Mat(new Color(0.75f, 0.9f, 1f), 0.95f);
        public static readonly Material Grass = Shapes.Mat(Shapes.Hex("#8CCB6A"), 0.15f);
        public static readonly Material Leaf = Shapes.Mat(Shapes.Hex("#5FAE5A"), 0.25f);
        public static readonly Material Stone = Shapes.Mat(Shapes.Hex("#D8D3CC"), 0.3f);
    }
}
