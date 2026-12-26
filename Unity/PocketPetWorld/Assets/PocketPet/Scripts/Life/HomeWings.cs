using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Add-on rooms: four lots beside the house where Oakline Builders can put a new room.
    /// Each lot opens into the house through a doorway; the room type picks its furniture.
    public partial class Home
    {
        public class WingLot { public string Name; public RectInt Area; public Vector2Int In, Out; }

        /// The four lots. In is the house tile by the new doorway, Out is the lot tile behind it.
        public static readonly WingLot[] Lots =
        {
            new WingLot { Name = "Off the kitchen", Area = new RectInt(14, 0, 5, 5), In = new Vector2Int(13, 1), Out = new Vector2Int(14, 1) },
            new WingLot { Name = "Off the den", Area = new RectInt(14, 5, 5, 5), In = new Vector2Int(13, 6), Out = new Vector2Int(14, 6) },
            new WingLot { Name = "Off the living room", Area = new RectInt(-5, 0, 5, 5), In = new Vector2Int(0, 0), Out = new Vector2Int(-1, 0) },
            new WingLot { Name = "Off the bedroom", Area = new RectInt(-5, 5, 5, 5), In = new Vector2Int(0, 7), Out = new Vector2Int(-1, 7) },
        };

        public class RoomKind { public string Name, Blurb, Icon, Color, Paint; public Material Floor; }

        public static readonly RoomKind[] Kinds =
        {
            new RoomKind { Name = "Home gym", Icon = "run", Color = "#E8574A", Paint = "#E9EEF2", Floor = Look.Carpet("#3D434C"),
                Blurb = "Treadmill, weights and a punching bag. Trains Fitness twice as fast as the den mat." },
            new RoomKind { Name = "Game room", Icon = "play1", Color = "#6A5ACD", Paint = "#DCD6F2", Floor = Look.Carpet("#4B4E7A"),
                Blurb = "A big couch and TV, a card table and a jukebox. The best Fun in the house." },
            new RoomKind { Name = "Art studio", Icon = "heart", Color = "#E59A3A", Paint = "#FBF3E4", Floor = Look.Wood("#D7B98E"),
                Blurb = "An easel and a clay table. Paint pictures and sell them. Trains Creativity." },
            new RoomKind { Name = "Guest room", Icon = "home", Color = "#5E9C8F", Paint = "#E3EEE6", Floor = Look.Carpet("#C9B8A6"),
                Blurb = "A second bed, a reading chair and a vanity. Cozy naps and quiet reading." },
            new RoomKind { Name = "Library", Icon = "mail", Color = "#7B5238", Paint = "#EFE2CF", Floor = Look.Wood("#6E4A30"),
                Blurb = "Tall shelves and a study desk. Trains Business and Charisma, and you can write a novel." },
            new RoomKind { Name = "Creator studio", Icon = "up", Color = "#E05A8A", Paint = "#ECEEF0", Floor = Look.Wood("#8C6A4E"),
                Blurb = "A photo set and a streaming desk for Glimmer. Gear you buy at Spark Lab is set up here and makes your posts better." },
        };

        class Wing { public int Kind; public int Room; public Transform Root; public List<Thing> Things = new List<Thing>(); public List<Light> Lights = new List<Light>(); public List<Renderer> Glows = new List<Renderer>(); public List<Vector2Int> Blocked = new List<Vector2Int>(); }
        readonly Wing[] wings = new Wing[4];

        public bool HasWing(int lot) => wings[lot] != null;
        public Vector3 WingCenter(int lot) { var a = Lots[lot].Area; return new Vector3(a.center.x, 0, a.center.y); }

        /// Builds (or rebuilds as another kind) the room on a lot. Call RebuildWalls afterwards.
        public void SetWing(int lot, int kind)
        {
            var lotInfo = Lots[lot];
            var k = Kinds[kind];
            var w = wings[lot];
            if (w == null)
            {
                AddRoom(k.Name, lotInfo.Area, k.Floor, k.Paint);
                w = wings[lot] = new Wing { Room = rooms.Count - 1 };
                Door(lotInfo.In, lotInfo.Out);
                var a = lotInfo.Area;
                bool east = a.xMin >= 14;
                int outer = east ? a.xMax - 1 : a.xMin;
                foreach (var dz in new[] { 1, 3 }) Window(new Vector2Int(outer, a.yMin + dz), new Vector2Int(outer + (east ? 1 : -1), a.yMin + dz));
                int edgeZ = a.yMin == 0 ? 0 : a.yMax - 1;
                foreach (var dx in new[] { 1, 3 })
                {
                    int x = east ? a.xMin + dx : a.xMax - 1 - dx;
                    Window(new Vector2Int(x, edgeZ), new Vector2Int(x, edgeZ + (a.yMin == 0 ? -1 : 1)));
                }
            }
            else TearDown(w);
            w.Kind = kind;
            rooms[w.Room].Name = k.Name;
            rooms[w.Room].Floor = k.Floor;
            rooms[w.Room].Paint = k.Paint;
            w.Root = Child("Add-on " + lot);

            var area = lotInfo.Area;
            Shapes.RoundedBox(w.Root, new Vector3(area.center.x, -0.1f, area.center.y), new Vector3(area.width + 0.5f, 0.24f, area.height + 0.5f), Shapes.Mat(Shapes.Hex("#B9B2A8"), 0.2f), "Foundation", false, 0.03f);
            var floor = Look.Ground(w.Root, new Rect(area.xMin, area.yMin, area.width, area.height), 0.025f, k.Floor, k.Name + " floor");
            var col = floor.AddComponent<BoxCollider>();
            col.center = new Vector3(area.center.x, 0, area.center.y);
            col.size = new Vector3(area.width, 0.05f, area.height);

            int things = Things.Count, lamps = Lamps.Count, glows = LampGlows.Count;
            var keep = stuff;
            stuff = w.Root;
            blockLog = w.Blocked;
            curLot = lot;
            switch (kind)
            {
                case 0: Gym(); break;
                case 1: GameRoom(); break;
                case 2: Studio(); break;
                case 3: GuestRoom(); break;
                case CreatorKind: CreatorRoom(); break;
                default: Library(); break;
            }
            stuff = keep;
            blockLog = null;
            w.Things.AddRange(Things.GetRange(things, Things.Count - things));
            w.Lights.AddRange(Lamps.GetRange(lamps, Lamps.Count - lamps));
            w.Glows.AddRange(LampGlows.GetRange(glows, LampGlows.Count - glows));
        }

        void TearDown(Wing w)
        {
            foreach (var t in w.Things) Things.Remove(t);
            foreach (var l in w.Lights) Lamps.Remove(l);
            foreach (var g in w.Glows) LampGlows.Remove(g);
            foreach (var c in w.Blocked) Grid.Block(c, false);
            w.Things.Clear(); w.Lights.Clear(); w.Glows.Clear(); w.Blocked.Clear();
            if (w.Root != null) Destroy(w.Root.gameObject);
        }

        /// Puts every wall back up so new rooms and doorways show.
        public void RebuildWalls()
        {
            foreach (Transform c in wallRoot) Destroy(c.gameObject);
            walls.Clear();
            Grid.ClearWalls();
            BuildWalls();
            FenceWalls();
            Meadow.Learn(transform);
        }

        // ---------- Room layouts ----------
        // Layouts use lot space: u runs from the house wall outwards (0..5), v from the front of the lot to the back (0..5).
        // The doorway is at u 0, v 0..2, so that corner stays clear.

        int curLot;
        bool East => Lots[curLot].Area.xMin >= 14;
        Vector3 L(float u, float y, float v) { var a = Lots[curLot].Area; return East ? V(a.xMin + u, y, a.yMin + v) : V(a.xMax - u, y, a.yMin + v); }
        /// A yaw in lot space (0 = toward the back, 90 = away from the house) turned into world space.
        float Y(float yaw) => East ? yaw : (360 - yaw) % 360;
        string Id(string name) => "lot" + curLot + "-" + name;

        Transform Rig(string name, Vector3 at, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(stuff, false);
            t.position = at;
            t.rotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        Light CeilingLight(float u, float v, string hex = "#FFE6C4")
        {
            var at = L(u, 2.45f, v);
            Shapes.Cylinder(stuff, at + V(0, 0.12f, 0), V(0.04f, 0.12f, 0.04f), Shapes.Mat(Shapes.Hex("#2E2E2E"), 0.5f), "Cord");
            var shade = Shapes.Ball(stuff, at, 0.42f, Shapes.Glow(Shapes.Hex(hex)), "Pendant");
            LampGlows.Add(shade.GetComponent<Renderer>());
            return Lamp(at - V(0, 0.3f, 0), 5.5f, 0.9f, hex);
        }

        void Gym()
        {
            Color steel = Shapes.Hex("#2F343B"), red = Shapes.Hex("#D8443A");
            var dark = Shapes.Mat(steel, 0.55f);
            var black = Shapes.Mat(Shapes.Hex("#16181C"), 0.2f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CED6"), 0.85f);
            var accent = Shapes.Mat(red, 0.5f);

            // Treadmill along the outer wall, console at the back.
            var tm = Rig("Treadmill", L(3.6f, 0, 2.9f), Y(0));
            Shapes.RoundedBox(tm, V(0, 0.12f, 0), V(0.86f, 0.2f, 1.9f), dark, "Deck", false, 0.04f);
            Shapes.RoundedBox(tm, V(0, 0.23f, -0.05f), V(0.6f, 0.03f, 1.6f), black, "Belt", false, 0.01f);
            foreach (var x in new[] { -0.4f, 0.4f })
            {
                Shapes.RoundedBox(tm, V(x, 0.7f, 0.85f), V(0.06f, 1.1f, 0.06f), chrome, "Post", false, 0.02f);
                Shapes.RoundedBox(tm, V(x, 1.0f, 0.45f), V(0.05f, 0.05f, 0.8f), chrome, "Rail", false, 0.02f);
            }
            Shapes.RoundedBox(tm, V(0, 1.28f, 0.88f), V(0.86f, 0.32f, 0.12f), dark, "Console", false, 0.04f);
            Shapes.RoundedBox(tm, V(0, 1.3f, 0.82f), V(0.5f, 0.18f, 0.02f), Shapes.Glow(Shapes.Hex("#58E0A8")), "Screen", false, 0.01f);
            var tTm = MakeThing(tm.gameObject, Id("treadmill"), "Treadmill", L(3.6f, 0, 2.9f), Y(0), 1.9f);
            tTm.Stand = L(3.6f, 0, 2.7f); tTm.Face = Y(0);
            tTm.Add(new Act { Name = "Run on the treadmill", Minutes = 45, Also = new[] { (Need.Energy, -12f), (Need.Hygiene, -16f), (Need.Fun, 4f) }, Trains = Skill.Fitness, Xp = 120, Anim = "run", Line = "Let's go!", Done = "Personal best!" });
            tTm.Add(new Act { Name = "Brisk walk", Minutes = 30, Also = new[] { (Need.Energy, -5f), (Need.Hygiene, -6f), (Need.Fun, 6f) }, Trains = Skill.Fitness, Xp = 60, Anim = "run" });
            BlockArea(L(3.6f, 0, 3.6f), Y(0), V(0.9f, 1, 0.6f));

            // Dumbbell rack and a bench by the back wall.
            var rack = Rig("Dumbbell rack", L(1.6f, 0, 4.6f), Y(180));
            Shapes.RoundedBox(rack, V(0, 0.35f, 0), V(1.3f, 0.06f, 0.35f), dark, "Shelf", false, 0.02f);
            Shapes.RoundedBox(rack, V(0, 0.7f, 0), V(1.3f, 0.06f, 0.35f), dark, "Shelf", false, 0.02f);
            foreach (var x in new[] { -0.6f, 0.6f }) Shapes.RoundedBox(rack, V(x, 0.4f, 0), V(0.06f, 0.8f, 0.3f), dark, "Leg", false, 0.02f);
            for (int i = 0; i < 5; i++)
                foreach (var y in new[] { 0.45f, 0.8f })
                {
                    float x = -0.5f + i * 0.25f;
                    var bell = Rig("Dumbbell", rack.TransformPoint(V(x, y, 0)), rack.eulerAngles.y);
                    bell.SetParent(rack, true);
                    Shapes.Cylinder(bell, V(0, 0, 0), V(0.03f, 0.1f, 0.03f), chrome, "Bar").transform.localRotation = Quaternion.Euler(90, 0, 0);
                    foreach (var z in new[] { -0.09f, 0.09f }) { var p = Shapes.Cylinder(bell, V(0, 0, z), V(0.09f, 0.025f, 0.09f), y > 0.6f ? accent : black, "Plate"); p.transform.localRotation = Quaternion.Euler(90, 0, 0); }
                }
            var tRack = MakeThing(rack.gameObject, Id("weights"), "Weights", L(1.6f, 0, 4.6f), Y(180), 0.35f);
            tRack.Add(new Act { Name = "Lift weights", Minutes = 45, Also = new[] { (Need.Energy, -10f), (Need.Hygiene, -12f), (Need.Fun, 4f) }, Trains = Skill.Fitness, Xp = 110, Anim = "pickup", Line = "Three more reps!" });
            tRack.Add(new Act { Name = "Quick arm day", Minutes = 20, Also = new[] { (Need.Energy, -6f), (Need.Hygiene, -6f) }, Trains = Skill.Fitness, Xp = 60, Anim = "pickup" });
            BlockArea(L(1.6f, 0, 4.6f), Y(180), V(1.3f, 1, 0.35f));

            // Punching bag hanging from a ceiling bracket.
            var bag = Rig("Punching bag", L(1.4f, 0, 3.0f), Y(270));
            Shapes.Cylinder(bag, V(0, 2.55f, 0), V(0.05f, 0.15f, 0.05f), chrome, "Chain");
            Shapes.Cylinder(bag, V(0, 1.6f, 0), V(0.42f, 0.55f, 0.42f), accent, "Bag");
            Shapes.Cylinder(bag, V(0, 2.12f, 0), V(0.44f, 0.04f, 0.44f), black, "Band");
            Shapes.Cylinder(bag, V(0, 1.08f, 0), V(0.44f, 0.04f, 0.44f), black, "Band");
            bag.gameObject.AddComponent<BagSway>();
            var tBag = MakeThing(bag.gameObject, Id("bag"), "Punching bag", L(1.4f, 0, 3.0f), Y(90), 0.4f);
            tBag.Add(new Act { Name = "Hit the bag", Minutes = 30, Also = new[] { (Need.Energy, -10f), (Need.Hygiene, -12f), (Need.Fun, 12f) }, Trains = Skill.Fitness, Xp = 90, Anim = "punch", Line = "Hyah!" });
            tBag.Add(new Act { Name = "Blow off steam", Minutes = 15, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Energy, -6f) }, Anim = "punch", Line = "That's better." });
            Grid.Block(HouseGrid.ToCell(L(1.4f, 0, 3.0f))); WingAt(curLot).Blocked.Add(HouseGrid.ToCell(L(1.4f, 0, 3.0f)));

            // Wall mirror, mats, water cooler and a plant.
            var mirror = Rig("Mirror", L(4.97f, 0, 1.2f), Y(270));
            Shapes.RoundedBox(mirror, V(0, 1.35f, 0), V(1.6f, 1.7f, 0.04f), Shapes.Mat(Shapes.Hex("#D9E6EE"), 0.98f), "Glass", false, 0.01f);
            Put(new[] { "rugRectangle", "rugSquare" }, L(3.4f, 0.03f, 1.0f), Y(90), V(1.6f, 0, 0.9f), false, Shapes.Hex("#2E8C7A"));
            var cooler = Rig("Water cooler", L(4.55f, 0, 4.55f), Y(225));
            Shapes.RoundedBox(cooler, V(0, 0.5f, 0), V(0.4f, 1.0f, 0.4f), Shapes.Mat(Shapes.Hex("#F2F2F2"), 0.4f), "Body", false, 0.04f);
            Shapes.Cylinder(cooler, V(0, 1.25f, 0), V(0.3f, 0.25f, 0.3f), Shapes.Mat(new Color(0.55f, 0.78f, 0.95f), 0.95f), "Jug");
            var tCool = MakeThing(cooler.gameObject, Id("cooler"), "Water cooler", L(4.55f, 0, 4.55f), Y(225), 0.4f);
            tCool.Add(new Act { Name = "Drink some water", Minutes = 5, Main = Need.Hunger, Gain = 30, Also = new[] { (Need.Energy, 20f) }, Anim = "pickup", Loop = false, Line = "Hydrate!" });
            BlockArea(L(4.55f, 0, 4.55f), 0, V(0.5f, 1, 0.5f));
            Put(new[] { "pottedPlant" }, L(0.45f, 0, 4.55f), 0, V(0.55f, 1.2f, 0.55f));
            CeilingLight(2.5f, 2.5f, "#F4F7FF");
        }

        void GameRoom()
        {
            Color plum = Shapes.Hex("#6A4C93"), teal = Shapes.Hex("#3FA7A3"), walnut = Shapes.Hex("#6B4630");
            Put(new[] { "rugRounded", "rugRectangle" }, L(2.9f, 0.03f, 2.2f), Y(90), V(2.6f, 0, 2.0f), false, Shapes.Hex("#E3B23C"));
            var sofa = Put(new[] { "loungeSofaLong", "loungeSofa" }, L(2.9f, 0, 0.6f), Y(0), V(2.4f, 1.0f, 0.95f), true, plum);
            var tSofa = MakeThing(sofa, Id("couch"), "Big couch", L(2.9f, 0, 0.6f), Y(0), 0.95f);
            tSofa.Seat = L(2.9f, 0, 0.67f); tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Play video games", Minutes = 60, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Energy, -3f) }, Trains = Skill.Creativity, Xp = 18, Pose = Pose.Sit, Line = "Boss fight!", Prop = "phone" });
            tSofa.Add(new Act { Name = "Watch a movie", Minutes = 120, Main = Need.Fun, Gain = 26, Also = new[] { (Need.Energy, 2f) }, Pose = Pose.Sit, Line = "Popcorn time." });
            tSofa.Add(new Act { Name = "Stream a game online", Minutes = 90, Pay = 20, PayBySkill = true, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Social, 20f) }, Trains = Skill.Charisma, Xp = 30, Pose = Pose.Sit, Line = "Hey chat!" });
            tSofa.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 18, Pose = Pose.Sit, Asleep = true });
            var tv = Put(new[] { "cabinetTelevisionDoors", "cabinetTelevision" }, L(2.9f, 0, 4.65f), Y(180), V(2.0f, 0.55f, 0.5f), true, null, walnut);
            Piece(tv.transform, new[] { "televisionModern" }, V(0, 0.55f, 0), 0, V(1.8f, 1.1f, 0.3f), true, "TV").transform.localRotation = Quaternion.identity;
            Piece(tv.transform, new[] { "speakerSmall", "speaker" }, V(-1.2f, 0, 0), 0, V(0.35f, 0.9f, 0.35f), true, "Speaker").transform.localRotation = Quaternion.identity;
            Piece(tv.transform, new[] { "speakerSmall", "speaker" }, V(1.2f, 0, 0), 0, V(0.35f, 0.9f, 0.35f), true, "Speaker").transform.localRotation = Quaternion.identity;

            // Card table in the back corner.
            var table = Put(new[] { "tableRound", "table" }, L(1.0f, 0, 3.9f), 0, V(1.0f, 0.75f, 1.0f), true, null, Shapes.Hex("#2F6B4F"));
            var tTable = MakeThing(table, Id("cards"), "Card table", L(1.0f, 0, 3.9f), 0, 1.0f);
            tTable.Stand = L(1.9f, 0, 3.6f); tTable.Face = Y(270);
            tTable.Add(new Act { Name = "Practice card tricks", Minutes = 30, Main = Need.Fun, Gain = 18, Trains = Skill.Charisma, Xp = 40, Anim = "pickup", Line = "Is this your card?" });
            tTable.Add(new Act { Name = "Play solitaire", Minutes = 30, Main = Need.Fun, Gain = 20, Trains = Skill.Business, Xp = 15, Anim = "pickup" });
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90 + 45;
                var off = Quaternion.Euler(0, ang, 0) * Vector3.forward * 0.75f;
                Put(new[] { "chairRounded", "chair" }, L(1.0f, 0, 3.9f) + off, ang + 180, V(0.5f, 0.9f, 0.5f), false, teal, walnut);
            }

            // Jukebox.
            var jb = Rig("Jukebox", L(4.55f, 0, 4.5f), Y(225));
            Shapes.RoundedBox(jb, V(0, 0.65f, 0), V(0.8f, 1.3f, 0.55f), Shapes.Mat(Shapes.Hex("#B8323A"), 0.6f), "Body", false, 0.08f);
            Shapes.Cylinder(jb, V(0, 1.3f, 0), V(0.8f, 0.275f, 0.55f), Shapes.Mat(Shapes.Hex("#B8323A"), 0.6f), "Top").transform.localRotation = Quaternion.Euler(0, 0, 0);
            Shapes.RoundedBox(jb, V(0, 1.05f, 0.28f), V(0.6f, 0.36f, 0.02f), Shapes.Glow(Shapes.Hex("#FFC857")), "Window", false, 0.02f);
            for (int i = 0; i < 4; i++) Shapes.RoundedBox(jb, V(-0.24f + i * 0.16f, 0.55f, 0.28f), V(0.1f, 0.5f, 0.02f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#5BE0F0" : "#F05BC1")), "Tube", false, 0.02f);
            var tJb = MakeThing(jb.gameObject, Id("jukebox"), "Jukebox", L(4.55f, 0, 4.5f), Y(225), 0.55f);
            tJb.Add(new Act { Name = "Dance", Minutes = 30, Main = Need.Fun, Gain = 34, Also = new[] { (Need.Energy, -6f) }, Trains = Skill.Fitness, Xp = 20, Anim = "victory", Line = "This is my song!" });
            tJb.Add(new Act { Name = "Sing along", Minutes = 20, Main = Need.Fun, Gain = 28, Trains = Skill.Charisma, Xp = 30, Anim = "victory", Line = "♪ La la la ♪" });
            BlockArea(L(4.55f, 0, 4.5f), Y(225), V(0.8f, 1, 0.6f));
            var neon = Rig("Neon", L(4.97f, 0, 2.4f), Y(270));
            Shapes.RoundedBox(neon, V(0, 1.85f, 0), V(1.3f, 0.12f, 0.04f), Shapes.Glow(Shapes.Hex("#F05BC1")), "Neon", false, 0.05f);
            Shapes.RoundedBox(neon, V(0, 1.6f, 0), V(0.9f, 0.12f, 0.04f), Shapes.Glow(Shapes.Hex("#5BE0F0")), "Neon", false, 0.05f);
            CeilingLight(2.5f, 2.6f, "#FFD7A8");
        }

        void Studio()
        {
            Color birch = Shapes.Hex("#D9B98A");
            var wood = Shapes.Mat(Shapes.Hex("#B58B5A"), 0.3f);
            Put(new[] { "rugRound", "rugRounded" }, L(2.8f, 0.03f, 2.6f), 0, V(2.0f, 0, 2.0f), false, Shapes.Hex("#F2D0A4"));

            // Easel with a painting in progress.
            var easel = Rig("Easel", L(3.0f, 0, 3.4f), Y(180));
            var l1 = Shapes.RoundedBox(easel, V(-0.32f, 0.85f, 0), V(0.05f, 1.75f, 0.05f), wood, "Leg", false, 0.01f); l1.transform.localRotation = Quaternion.Euler(-8, 0, -8);
            var l2 = Shapes.RoundedBox(easel, V(0.32f, 0.85f, 0), V(0.05f, 1.75f, 0.05f), wood, "Leg", false, 0.01f); l2.transform.localRotation = Quaternion.Euler(-8, 0, 8);
            var l3 = Shapes.RoundedBox(easel, V(0, 0.8f, 0.3f), V(0.05f, 1.65f, 0.05f), wood, "Leg", false, 0.01f); l3.transform.localRotation = Quaternion.Euler(18, 0, 0);
            Shapes.RoundedBox(easel, V(0, 0.82f, -0.12f), V(0.8f, 0.05f, 0.08f), wood, "Ledge", false, 0.01f);
            var canvas = Rig("Canvas", easel.TransformPoint(V(0, 1.27f, -0.12f)), easel.eulerAngles.y);
            canvas.SetParent(easel, true);
            canvas.localRotation = Quaternion.Euler(-8, 0, 0);
            Shapes.RoundedBox(canvas, V(0, 0, 0), V(0.86f, 0.8f, 0.04f), Shapes.Mat(Shapes.Hex("#FBFAF5"), 0.1f), "Board", false, 0.005f);
            Shapes.Box(canvas, V(0, 0.12f, -0.025f), V(0.78f, 0.42f, 0.01f), Shapes.Mat(Shapes.Hex("#8EC6E8"), 0.1f), "Sky");
            Shapes.Box(canvas, V(0, -0.22f, -0.025f), V(0.78f, 0.28f, 0.01f), Shapes.Mat(Shapes.Hex("#7DB36A"), 0.1f), "Hill");
            Shapes.Ball(canvas, V(0.22f, 0.2f, -0.03f), 0.16f, Shapes.Mat(Shapes.Hex("#F6C34A"), 0.1f), "Sun").transform.localScale = new Vector3(0.16f, 0.16f, 0.02f);
            var tEasel = MakeThing(easel.gameObject, Id("easel"), "Easel", L(3.0f, 0, 3.4f), Y(180), 0.4f);
            tEasel.Add(new Act { Name = "Paint a picture", Minutes = 120, Pay = 25, PayBySkill = true, Main = Need.Fun, Gain = 14, Trains = Skill.Creativity, Xp = 70, Prop = "brush", Anim = "idle", Line = "A happy little tree...", Done = "Painting sold online!" });
            tEasel.Add(new Act { Name = "Sketch", Minutes = 30, Main = Need.Fun, Gain = 16, Trains = Skill.Creativity, Xp = 30, Prop = "brush", Anim = "idle" });
            BlockArea(L(3.0f, 0, 3.4f), Y(180), V(0.8f, 1, 0.4f));

            // Clay table with pots.
            var table = Put(new[] { "table", "tableCross" }, L(3.6f, 0, 0.9f), Y(90), V(1.5f, 0.78f, 0.85f), true, null, birch);
            var clay = Shapes.Mat(Shapes.Hex("#C0704A"), 0.2f);
            for (int i = 0; i < 3; i++) Shapes.Cylinder(stuff, L(3.6f + (i - 1) * 0.15f, 0.88f, 0.55f + i * 0.35f), V(0.18f - i * 0.03f, 0.1f + i * 0.03f, 0.18f - i * 0.03f), clay, "Pot");
            var tTable = MakeThing(table, Id("clay"), "Clay table", L(3.6f, 0, 0.9f), Y(270), 0.85f);
            tTable.Stand = L(2.6f, 0, 0.9f); tTable.Face = Y(90);
            tTable.Add(new Act { Name = "Sculpt with clay", Minutes = 60, Main = Need.Fun, Gain = 18, Trains = Skill.Creativity, Xp = 50, Anim = "pickup", Line = "It's a vase. Or a bowl." });
            tTable.Add(new Act { Name = "Make pottery to sell", Minutes = 90, Pay = 18, PayBySkill = true, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Done = "Pottery sold!" });

            // Finished paintings lean on the walls, shelves of supplies.
            string[] paint = { "#E86B5A", "#4F86C6", "#F2C14E", "#6BBF8A", "#A074C4" };
            for (int i = 0; i < 4; i++)
            {
                var p = Rig("Painting", L(4.85f, 0, 2.2f + i * 0.55f), Y(270));
                p.localRotation *= Quaternion.Euler(-10, 0, 0);
                Shapes.RoundedBox(p, V(0, 0.4f, 0), V(0.55f, 0.75f, 0.04f), Shapes.Mat(Shapes.Hex("#F8F4EA"), 0.1f), "Frame", false, 0.01f);
                Shapes.Box(p, V(0, 0.42f, -0.025f), V(0.45f, 0.62f, 0.01f), Shapes.Mat(Shapes.Hex(paint[i]), 0.15f), "Art");
            }
            Put(new[] { "bookcaseOpenLow", "bookcaseOpen" }, L(1.4f, 0, 4.7f), Y(180), V(1.2f, 0.9f, 0.45f), true, null, birch);
            for (int i = 0; i < 5; i++) Shapes.Cylinder(stuff, L(0.95f + i * 0.22f, 0.98f, 4.7f), V(0.08f, 0.08f, 0.08f), Shapes.Mat(Shapes.Hex(paint[i]), 0.6f), "Paint jar");
            Put(new[] { "plantSmall2", "pottedPlant" }, L(4.6f, 0, 0.35f), 0, V(0.45f, 0.7f, 0.45f));
            Put(new[] { "stoolBar", "stoolBarSquare" }, L(3.0f, 0, 2.7f), 0, V(0.4f, 0.7f, 0.4f), false, null, birch);
            CeilingLight(2.5f, 2.5f, "#FFF4DE");
        }

        void GuestRoom()
        {
            Color linen = Shapes.Hex("#E8DCC8"), sage = Shapes.Hex("#8DAA8B"), oak = Shapes.Hex("#B8885A");
            Put(new[] { "rugRectangle", "rugRounded" }, L(3.0f, 0.03f, 2.6f), Y(90), V(2.4f, 0, 1.6f), false, Shapes.Hex("#B9CDB6"));
            var bed = Put(new[] { "bedSingle", "bedDouble" }, L(3.4f, 0, 3.85f), Y(180), V(1.1f, 1.0f, 2.1f), true, linen, oak);
            var tBed = MakeThing(bed, Id("bed"), "Guest bed", L(3.4f, 0, 3.85f), Y(180), 2.1f);
            tBed.Stand = L(2.45f, 0, 3.4f); tBed.Face = Y(90);
            tBed.Seat = L(3.4f, 0.55f, 3.2f); tBed.SeatYaw = Y(180);
            tBed.Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night...", Done = "Rise and shine!" });
            tBed.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 13, Pose = Pose.Lie, Asleep = true });
            tBed.Add(new Act { Name = "Daydream", Minutes = 30, Main = Need.Fun, Gain = 12, Trains = Skill.Creativity, Xp = 15, Pose = Pose.Lie });
            Put(new[] { "sideTableDrawers", "sideTable" }, L(4.6f, 0, 4.6f), Y(180), V(0.5f, 0.55f, 0.45f), true, null, oak);
            Put(new[] { "lampRoundTable", "lampSquareTable" }, L(4.6f, 0.55f, 4.6f), 0, V(0.3f, 0.45f, 0.3f), false);

            var chair = Put(new[] { "loungeChairRelax", "loungeChair" }, L(1.0f, 0, 4.1f), Y(135), V(0.95f, 0.9f, 0.95f), true, sage);
            var tChair = MakeThing(chair, Id("chair"), "Reading chair", L(1.0f, 0, 4.1f), Y(135), 0.95f);
            tChair.Seat = L(1.05f, 0, 4.05f); tChair.SeatHeight = 0.42f;
            tChair.Add(new Act { Name = "Read a novel", Minutes = 60, Main = Need.Fun, Gain = 16, Also = new[] { (Need.Energy, 3f) }, Trains = Skill.Creativity, Xp = 30, Pose = Pose.Sit, Prop = "book", Line = "Where was I..." });
            tChair.Add(new Act { Name = "Sit and relax", Minutes = 30, Main = Need.Energy, Gain = 8, Also = new[] { (Need.Fun, 5f) }, Pose = Pose.Sit, Line = "So quiet in here." });
            Put(new[] { "lampRoundFloor", "lampSquareFloor" }, L(0.4f, 0, 4.6f), 0, V(0.4f, 1.6f, 0.4f));

            var vanity = Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, L(4.7f, 0, 1.4f), Y(270), V(1.0f, 1.0f, 0.5f), true, null, oak);
            var mirror = Rig("Vanity mirror", L(4.95f, 0, 1.4f), Y(270));
            Shapes.RoundedBox(mirror, V(0, 1.55f, 0), V(0.7f, 0.8f, 0.04f), Shapes.Mat(Shapes.Hex("#D9E6EE"), 0.98f), "Glass", false, 0.2f);
            var tVanity = MakeThing(vanity, Id("vanity"), "Vanity", L(4.7f, 0, 1.4f), Y(270), 0.5f);
            tVanity.Add(new Act { Name = "Do your hair", Minutes = 15, Main = Need.Hygiene, Gain = 80, Anim = "pickup", Line = "Looking good." });
            tVanity.Add(new Act { Name = "Change outfit", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenWardrobe(), Line = "What to wear..." });
            tVanity.Add(new Act { Name = "Practice a speech", Minutes = 45, Trains = Skill.Charisma, Xp = 45, Also = new[] { (Need.Fun, 4f) }, Anim = "victory", Line = "Thank you all for coming..." });
            Put(new[] { "plantSmall1", "pottedPlant" }, L(2.2f, 0, 4.65f), 0, V(0.45f, 0.7f, 0.45f));
            CeilingLight(2.6f, 2.4f, "#FFE2B8");
        }

        void Library()
        {
            Color walnut = Shapes.Hex("#5E3B25"), oxblood = Shapes.Hex("#7A2E2E");
            Put(new[] { "rugRectangle", "rugRounded" }, L(2.8f, 0.03f, 2.3f), Y(90), V(2.6f, 0, 1.8f), false, Shapes.Hex("#8C3B3B"));
            Thing first = null;
            foreach (var u in new[] { 1.2f, 2.6f, 4.0f })
            {
                var bc = Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, L(u, 0, 4.72f), Y(180), V(1.35f, 2.2f, 0.5f), true, null, walnut);
                if (first == null) first = MakeThing(bc, Id("shelves"), "Bookshelves", L(2.6f, 0, 4.72f), Y(180), 0.5f);
            }
            first.Stand = L(2.6f, 0, 3.9f); first.Face = Y(180);
            first.Add(new Act { Name = "Read a classic", Minutes = 60, Main = Need.Fun, Gain = 14, Trains = Skill.Charisma, Xp = 40, Prop = "book", Line = "So that's how it ends." });
            first.Add(new Act { Name = "Study business books", Minutes = 90, Trains = Skill.Business, Xp = 100, Also = new[] { (Need.Fun, -4f) }, Prop = "book", Line = "Chapter 9: Growth." });
            first.Add(new Act { Name = "Brush up on cooking", Minutes = 60, Trains = Skill.Cooking, Xp = 60, Prop = "book", Line = "So THAT's how you fold dough." });

            var desk = Put(new[] { "desk", "deskCorner" }, L(3.8f, 0, 1.2f), Y(270), V(1.5f, 0.78f, 0.7f), true, null, walnut);
            Piece(desk.transform, new[] { "laptop", "computerScreen" }, V(0, 0.78f, 0.05f), 0, V(0.4f, 0.25f, 0.3f), true, "Laptop").transform.localRotation = Quaternion.identity;
            Piece(desk.transform, new[] { "lampSquareTable", "lampRoundTable" }, V(0.55f, 0.78f, 0.1f), 0, V(0.25f, 0.4f, 0.25f), true, "Desk lamp").transform.localRotation = Quaternion.identity;
            Put(new[] { "chairDesk", "chair" }, L(3.05f, 0, 1.2f), Y(90), V(0.6f, 1.0f, 0.6f), false, oxblood);
            var tDesk = MakeThing(desk, Id("desk"), "Study desk", L(3.8f, 0, 1.2f), Y(270), 0.7f);
            tDesk.Stand = L(2.6f, 0, 1.2f); tDesk.Seat = L(3.08f, 0, 1.2f); tDesk.SeatYaw = Y(90); tDesk.Face = Y(90); tDesk.SeatHeight = 0.48f; tDesk.Touch = L(3.6f, 0.82f, 1.2f);
            tDesk.Add(new Act { Name = "Write a novel", Minutes = 120, Pay = 20, PayBySkill = true, Trains = Skill.Creativity, Xp = 60, Also = new[] { (Need.Fun, 6f) }, Pose = Pose.Sit, Line = "It was a dark and stormy night...", Done = "Chapter done. Readers loved it." });
            tDesk.Add(new Act { Name = "Plan a business", Minutes = 90, Trains = Skill.Business, Xp = 90, Also = new[] { (Need.Fun, -3f) }, Pose = Pose.Sit, Line = "Step one: profit." });
            tDesk.Add(new Act { Name = "Write a speech", Minutes = 60, Trains = Skill.Charisma, Xp = 60, Pose = Pose.Sit, Line = "Friends, neighbors..." });

            var chair = Put(new[] { "loungeDesignChair", "loungeChair" }, L(1.0f, 0, 3.1f), Y(135), V(0.95f, 0.9f, 0.95f), true, oxblood);
            var tChair = MakeThing(chair, Id("chair"), "Leather chair", L(1.0f, 0, 3.1f), Y(135), 0.95f);
            tChair.Seat = L(1.05f, 0, 3.05f); tChair.SeatHeight = 0.42f;
            tChair.Add(new Act { Name = "Read the paper", Minutes = 30, Main = Need.Fun, Gain = 10, Trains = Skill.Business, Xp = 25, Pose = Pose.Sit, Prop = "book" });
            tChair.Add(new Act { Name = "Sit and think", Minutes = 30, Main = Need.Energy, Gain = 8, Also = new[] { (Need.Fun, 4f) }, Pose = Pose.Sit, Line = "Hmm." });
            Put(new[] { "lampRoundFloor", "lampSquareFloor" }, L(0.4f, 0, 3.9f), 0, V(0.4f, 1.6f, 0.4f));
            Put(new[] { "pottedPlant" }, L(4.55f, 0, 3.6f), 0, V(0.55f, 1.2f, 0.55f));
            var globe = Rig("Globe", L(4.5f, 0, 2.6f), 0);
            Shapes.Cylinder(globe, V(0, 0.4f, 0), V(0.05f, 0.4f, 0.05f), Shapes.Mat(Shapes.Hex("#B08D57"), 0.7f), "Stand");
            Shapes.Ball(globe, V(0, 0.95f, 0), 0.42f, Shapes.Mat(Shapes.Hex("#4F86C6"), 0.5f), "Globe");
            Shapes.Ball(globe, V(0.08f, 1.02f, 0.06f), 0.22f, Shapes.Mat(Shapes.Hex("#6BBF8A"), 0.4f), "Land");
            CeilingLight(2.6f, 2.4f, "#FFD9A0");
        }

        Wing WingAt(int lot) => wings[lot];
    }
}
