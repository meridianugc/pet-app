using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Brightside Co. office: reception, an open floor of desks with coworkers at
    /// work, Morgan's corner office, a meeting room, a break area, the printer, and big
    /// windows over Downtown. Built away from town and entered through the tower door.
    public class Office : MonoBehaviour
    {
        public static readonly Vector3 O = new Vector3(400, 0, Workplace.Lift);
        public const float W = 24, D = 16;
        public HouseGrid Grid { get; private set; }
        public readonly List<Thing> Things = new List<Thing>();
        public readonly Dictionary<string, Avatar> People = new Dictionary<string, Avatar>();
        public Vector3 Entry => O + new Vector3(1.4f, 0, 2.2f);
        public Vector3 Center => O + new Vector3(12, 0, 7.6f);
        public Rect Bounds => new Rect(O.x + 2, O.z + 1, W - 4, D - 3);
        public Material Windows { get; private set; }
        Transform root;

        public static Office Build(Transform parent)
        {
            var go = new GameObject("Brightside office");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<Office>();
            o.root = go.transform;
            o.Grid = new HouseGrid((int)O.x, (int)O.z, (int)W, (int)D);
            for (int x = 0; x < W; x++) for (int z = 0; z < D; z++) o.Grid.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), true);
            o.Lay();
            return o;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 P(float x, float y, float z) => O + new Vector3(x, y, z);

        GameObject Put(string[] names, Vector3 local, float facing, Vector3 size, bool block = true)
        {
            var go = Catalog.Spawn(root, names, O + local, facing + 180, size, true, names[0]);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (block) Block(local, facing, size);
            return go;
        }

        void Block(Vector3 local, float facing, Vector3 size)
        {
            var at = O + local;
            var rot = Quaternion.Euler(0, facing, 0);
            for (int x = Mathf.FloorToInt(at.x - 2); x <= at.x + 2; x++)
                for (int z = Mathf.FloorToInt(at.z - 2); z <= at.z + 2; z++)
                {
                    var c = new Vector2Int(x, z);
                    var l = Quaternion.Inverse(rot) * (HouseGrid.ToWorld(c) - new Vector3(at.x, 0, at.z));
                    if (Mathf.Abs(l.x) < size.x / 2 + 0.1f && Mathf.Abs(l.z) < size.z / 2 + 0.1f) Grid.Block(c);
                }
        }

        Thing MakeThing(GameObject go, string id, string title, Vector3 stand, float face)
        {
            var t = go.GetComponent<Thing>() ?? go.AddComponent<Thing>();
            t.Id = id; t.Title = title;
            t.Stand = stand; t.Face = face;
            t.Seat = stand;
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

        // ---------- Layout ----------

        void Lay()
        {
            var wall = Look.Paint("#EDEAE4");
            var trim = Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f);
            // Slab, floors and the cut-away walls.
            Shapes.Box(root, P(W / 2, -0.26f, D / 2), V(W + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0.0f, Look.Carpet("#5D6B83"), "Carpet");
            Look.Ground(root, new Rect(O.x, O.z, 9, 4), 0.005f, Look.Tile("#ECE7DE", "#CFC8BC", 0.5f), "Lobby tile");
            Look.Ground(root, new Rect(O.x, O.z + 12, 7, 4), 0.005f, Look.Wood("#B98A5E", 1), "Break floor");
            Look.Ground(root, new Rect(O.x + 17, O.z + 9, 7, 7), 0.005f, Look.Wood("#8C6646", 1), "Corner office floor");
            Shapes.Box(root, P(-0.1f, 1.6f, D / 2), V(0.2f, 3.2f, D + 0.2f), wall, "Left wall");
            Shapes.Box(root, P(W + 0.1f, 1.6f, D / 2), V(0.2f, 3.2f, D + 0.2f), wall, "Right wall");
            Shapes.Box(root, P(W / 2, 0.12f, -0.08f), V(W + 0.4f, 0.24f, 0.16f), trim, "Front sill");
            // Back wall with a long window band over Downtown.
            Shapes.Box(root, P(W / 2, 0.45f, D + 0.1f), V(W + 0.4f, 0.9f, 0.2f), wall, "Back wall low");
            Shapes.Box(root, P(W / 2, 3.0f, D + 0.1f), V(W + 0.4f, 0.4f, 0.2f), wall, "Back wall top");
            Windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            Shapes.Box(root, P(W / 2, 1.85f, D + 0.14f), V(W, 1.9f, 0.06f), Windows, "Windows");
            for (float x = 0; x <= W + 0.01f; x += 3) Shapes.Box(root, P(x, 1.85f, D + 0.06f), V(0.12f, 1.9f, 0.1f), trim, "Mullion");
            Shapes.Box(root, P(W / 2, 0.92f, D + 0.02f), V(W, 0.06f, 0.18f), trim, "Window sill");
            // City silhouettes beyond the glass are suggested by the bright sky; a logo on the wall.
            Town.Sign(P(4.5f, 2.55f, D - 0.02f), 180, "Brightside Co.", "#1B2133", 3.8f, 0.6f, root);
            foreach (var (x, c) in new[] { (15.5f, "#F2C14E"), (12.6f, "#3FA8A0") })
                Shapes.RoundedBox(root, P(x, 1.7f, D - 0.05f), V(1.0f, 0.7f, 0.05f), Shapes.Mat(Shapes.Hex(c), 0.3f), "Art", false, 0.03f);

            Lobby();
            Desks();
            CornerOffice();
            MeetingRoom();
            BreakArea();
            foreach (var p in new[] { V(6, 3.1f, 6), V(13, 3.1f, 10.5f), V(20.5f, 3.1f, 4), V(20.5f, 3.1f, 12.5f), V(3, 3.1f, 13) })
            {
                var l = new GameObject("Office light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 11; l.intensity = 0.9f; l.color = Shapes.Hex("#FFF1DC"); l.shadows = LightShadows.None;
            }
        }

        void Lobby()
        {
            // Elevator on the left wall: the way out.
            var lift = new GameObject("Elevator");
            lift.transform.SetParent(root, false);
            lift.transform.position = P(0.05f, 0, 2.2f);
            var steel = Shapes.Mat(Shapes.Hex("#B9C0CC"), 0.85f);
            Shapes.Box(lift.transform, V(0, 1.15f, -0.42f), V(0.08f, 2.3f, 0.8f), steel, "Door");
            Shapes.Box(lift.transform, V(0, 1.15f, 0.42f), V(0.08f, 2.3f, 0.8f), steel, "Door");
            Shapes.Box(lift.transform, V(0.02f, 2.45f, 0), V(0.1f, 0.2f, 1.9f), Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f), "Frame");
            Shapes.Box(lift.transform, V(0.08f, 1.2f, 1.1f), V(0.05f, 0.25f, 0.12f), Shapes.Glow(Shapes.Hex("#9FE8FF")), "Button");
            MakeThing(lift, "elevator", "Elevator", P(1.1f, 0, 2.2f), 270);
            // Reception desk with Jo behind it.
            Put(new[] { "kitchenBar", "desk" }, V(5.5f, 0, 2.2f), 180, V(2.6f, 1.05f, 0.7f));
            Put(new[] { "pottedPlant", "plantSmall1" }, V(8.4f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            Put(new[] { "loungeDesignSofa", "loungeSofa" }, V(2.2f, 0, 0.55f), 0, V(2.2f, 0.8f, 0.9f));
            Person("jo", "Suit_Female", 2, 3, 3, 1, P(5.5f, 0, 2.9f), 180, false);
        }

        public Thing MyDesk;
        public readonly Dictionary<string, Thing> Coworkers = new Dictionary<string, Thing>();

        void Desks()
        {
            var spots = new[] { (5f, 7f, "priya"), (9f, 7f, "you"), (13f, 7f, "leo"), (5f, 11f, "sam"), (9f, 11f, ""), (13f, 11f, "ava") };
            var looks = new Dictionary<string, (string, int, int, int, int)>
            {
                ["priya"] = ("Casual3_Female", 3, 0, 9, 0),
                ["leo"] = ("Casual2_Male", 1, 2, 2, 2),
                ["sam"] = ("Casual_Male", 4, 0, 6, 3),
                ["ava"] = ("Casual2_Female", 0, 3, 7, 4),
            };
            foreach (var (x, z, who) in spots)
            {
                var desk = Put(new[] { "desk", "table" }, V(x, 0, z), 0, V(1.7f, 0.78f, 0.85f));
                Put(new[] { "computerScreen" }, V(x - 0.15f, 0.78f, z - 0.12f), 0, V(0.6f, 0.45f, 0.2f), false);
                Put(new[] { "computerKeyboard" }, V(x - 0.15f, 0.78f, z + 0.2f), 0, V(0.45f, 0.05f, 0.15f), false);
                Put(new[] { "chairDesk", "chair" }, V(x, 0, z + 0.85f), 180, V(0.6f, 1.0f, 0.6f), false);
                if (who == "") { Put(new[] { "plantSmall2", "plantSmall1" }, V(x + 0.55f, 0.78f, z), 0, V(0.3f, 0.4f, 0.3f), false); continue; }
                Put(new[] { who == "you" ? "lampSquareTable" : "plantSmall3", "plantSmall1" }, V(x + 0.6f, 0.78f, z - 0.15f), 0, V(0.3f, 0.45f, 0.3f), false);
                if (who == "you")
                {
                    MyDesk = MakeThing(desk, "desk", "Your desk", P(x + 0.95f, 0, z + 0.85f), 180);
                    MyDesk.Seat = P(x, 0, z + 0.78f); MyDesk.SeatYaw = 180; MyDesk.SeatHeight = 0.48f;
                    Town.Sign(P(x - 0.5f, 0.86f, z - 0.4f), 180, "Your desk", "#3DDC97", 0.5f, 0.12f, root);
                    continue;
                }
                var (model, skin, hair, top, bottom) = looks[who];
                var a = Person(who, model, skin, hair, top, bottom, P(x, 0, z + 0.78f), 180, true);
                var t = MakeThing(a.gameObject, who, Name(who), P(x + 0.95f, 0, z + 0.9f), 270);
                Coworkers[who] = t;
            }
        }

        public Thing Boss, Printer, Coffee, Snacks, Sofa, Meeting, Restroom;
        public Thing Elevator => Things.Find(t => t.Id == "elevator");

        void CornerOffice()
        {
            // Low glass walls so you can see in from above.
            var glass = Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f);
            var frame = Shapes.Mat(Shapes.Hex("#2E3340"), 0.5f);
            Shapes.Box(root, P(17, 0.6f, 9.6f), V(0.06f, 1.2f, 1.2f), glass, "Glass");
            Shapes.Box(root, P(17, 0.6f, 14.0f), V(0.06f, 1.2f, 4.0f), glass, "Glass");
            Shapes.Box(root, P(20.5f, 0.6f, 9.0f), V(7.0f, 1.2f, 0.06f), glass, "Glass");
            Shapes.Box(root, P(17, 1.22f, 12.5f), V(0.1f, 0.05f, 7f), frame, "Frame");
            Shapes.Box(root, P(20.5f, 1.22f, 9.0f), V(7.0f, 0.05f, 0.1f), frame, "Frame");
            for (int z = 9; z < 16; z++) if (z != 10 && z != 11) Grid.SetWall(new Vector2Int((int)O.x + 16, z), new Vector2Int((int)O.x + 17, z), true);
            for (int x = 17; x < 24; x++) Grid.SetWall(new Vector2Int((int)O.x + x, 8), new Vector2Int((int)O.x + x, 9), true);
            Put(new[] { "desk", "table" }, V(20.5f, 0, 12.6f), 0, V(2.0f, 0.8f, 0.95f));
            Put(new[] { "laptop", "computerScreen" }, V(20.3f, 0.8f, 12.6f), 0, V(0.5f, 0.3f, 0.4f), false);
            Put(new[] { "chairDesk", "chair" }, V(20.5f, 0, 13.5f), 180, V(0.65f, 1.05f, 0.65f), false);
            Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, V(22.4f, 0, 15.55f), 180, V(2.2f, 2.0f, 0.5f));
            Put(new[] { "pottedPlant" }, V(23.4f, 0, 9.6f), 0, V(0.7f, 1.4f, 0.7f));
            Put(new[] { "rugRectangle", "rugRounded" }, V(20.5f, 0.01f, 11.4f), 0, V(3.0f, 0.02f, 2.0f), false);
            var a = Person("morgan", "Suit_Male", 2, 0, 1, 1, P(20.5f, 0, 13.42f), 180, true);
            Boss = MakeThing(a.gameObject, "morgan", "Morgan Hale", P(20.5f, 0, 11.3f), 0);
            Town.Sign(P(17.0f, 1.55f, 11.0f), 270, "Morgan Hale", "#1B2133", 1.4f, 0.28f, root);
        }

        void MeetingRoom()
        {
            var glass = Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f);
            Shapes.Box(root, P(17, 0.6f, 2.0f), V(0.06f, 1.2f, 4.0f), glass, "Glass");
            Shapes.Box(root, P(17, 0.6f, 7.0f), V(0.06f, 1.2f, 1.0f), glass, "Glass");
            Shapes.Box(root, P(20.5f, 0.6f, 7.5f), V(7.0f, 1.2f, 0.06f), glass, "Glass");
            for (int z = 0; z < 8; z++) if (z != 4 && z != 5) Grid.SetWall(new Vector2Int((int)O.x + 16, z), new Vector2Int((int)O.x + 17, z), true);
            for (int x = 17; x < 24; x++) Grid.SetWall(new Vector2Int((int)O.x + x, 7), new Vector2Int((int)O.x + x, 8), true);
            var table = Put(new[] { "tableGlass", "table" }, V(20.5f, 0, 3.8f), 0, V(3.2f, 0.75f, 1.4f));
            foreach (var x in new[] { 19.6f, 21.4f })
            {
                Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 2.75f), 0, V(0.55f, 0.95f, 0.55f), false);
                Put(new[] { "chairModernCushion", "chair" }, V(x, 0, 4.85f), 180, V(0.55f, 0.95f, 0.55f), false);
            }
            Put(new[] { "televisionModern" }, V(23.85f, 0.9f, 3.8f), 270, V(0.2f, 1.0f, 1.8f), false);
            Meeting = MakeThing(table, "meeting", "Meeting room", P(19.6f, 0, 1.9f), 0);
            Meeting.Seat = P(19.6f, 0, 2.8f); Meeting.SeatYaw = 0; Meeting.SeatHeight = 0.45f;
            var client = Person("client", "OldClassy_Female", 1, 5, 10, 6, P(20.5f, 0, 4.82f), 180, true);
            client.gameObject.SetActive(false);
        }

        void BreakArea()
        {
            Put(new[] { "kitchenCabinet" }, V(0.6f, 0, 15.5f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "kitchenCabinet" }, V(1.6f, 0, 15.5f), 180, V(1.0f, 0.9f, 0.8f));
            var machine = Put(new[] { "kitchenCoffeeMachine" }, V(0.7f, 0.9f, 15.55f), 180, V(0.4f, 0.45f, 0.35f), false);
            Coffee = MakeThing(machine, "coffee", "Coffee machine", P(0.8f, 0, 14.4f), 0);
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(2.8f, 0, 15.45f), 180, V(0.8f, 1.1f, 0.75f));
            Snacks = MakeThing(fridge, "snacks", "Snack fridge", P(2.8f, 0, 14.4f), 0);
            var sofa = Put(new[] { "loungeSofa", "loungeDesignSofa" }, V(0.6f, 0, 10.0f), 90, V(2.2f, 0.85f, 0.95f));
            Sofa = MakeThing(sofa, "sofa", "Break sofa", P(1.6f, 0, 10.0f), 270);
            Sofa.Seat = P(0.75f, 0, 10.0f); Sofa.SeatYaw = 90; Sofa.SeatHeight = 0.45f;
            Put(new[] { "tableCoffee", "tableCoffeeSquare" }, V(2.1f, 0, 11.6f), 0, V(0.9f, 0.4f, 0.6f));
            Put(new[] { "pottedPlant" }, V(6.3f, 0, 15.4f), 0, V(0.7f, 1.4f, 0.7f));
            // Printer by the back wall.
            var printer = new GameObject("Printer");
            printer.transform.SetParent(root, false);
            printer.transform.position = P(9.5f, 0, 15.3f);
            Shapes.RoundedBox(printer.transform, V(0, 0.5f, 0), V(1.0f, 1.0f, 0.7f), Shapes.Mat(Shapes.Hex("#E4E6EA"), 0.5f), "Body", false, 0.06f);
            Shapes.RoundedBox(printer.transform, V(0, 1.03f, 0.05f), V(0.85f, 0.08f, 0.5f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.4f), "Lid", false, 0.03f);
            Shapes.Box(printer.transform, V(0.3f, 0.85f, -0.36f), V(0.2f, 0.08f, 0.02f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Light");
            Shapes.Box(printer.transform, V(0, 0.62f, -0.38f), V(0.6f, 0.03f, 0.2f), Shapes.Mat(Color.white, 0.2f), "Paper");
            Block(V(9.5f, 0, 15.3f), 0, V(1.0f, 1, 0.7f));
            Printer = MakeThing(printer, "printer", "Printer", P(9.5f, 0, 14.3f), 0);
            // Restroom door on the left wall.
            var door = new GameObject("Restroom");
            door.transform.SetParent(root, false);
            door.transform.position = P(0.06f, 0, 6.0f);
            Shapes.Box(door.transform, V(0, 1.05f, 0), V(0.08f, 2.1f, 0.95f), Look.Wood("#B98A5E", 1), "Door");
            Shapes.Box(door.transform, V(0.06f, 1.7f, 0), V(0.03f, 0.22f, 0.22f), Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f), "Sign");
            Restroom = MakeThing(door, "restroom", "Restroom", P(1.0f, 0, 6.0f), 270);
        }

        public static string Name(string id) => id switch { "priya" => "Priya", "leo" => "Leo", "sam" => "Sam", "ava" => "Ava", "morgan" => "Morgan", "jo" => "Jo", _ => id };

        Avatar Person(string id, string model, int skin, int hair, int top, int bottom, Vector3 at, float yaw, bool sitting)
        {
            var a = Avatar.Spawn(root, model, skin, hair, top, bottom, Name(id));
            a.transform.position = sitting ? at + Vector3.up * (0.48f + Sim.SitLift) : at;
            a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sitting) a.Freeze("sitdown"); else a.Play("idle", false, true);
            var col = a.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.35f;
            People[id] = a;
            return a;
        }

        /// Windows show the sky outside: bright by day, deep blue at night.
        public void Daylight(float dark)
        {
            Shapes.SetColor(Windows, Color.Lerp(Shapes.Hex("#CBE8F7"), Shapes.Hex("#1E2A50"), dark));
        }
    }
}
