using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The three public office towers downtown (Aurora Financial Center, Kestrel Building,
    /// Northgate Tower): a lobby, 23 working floors and a roof. Every working floor has the same
    /// bones (a janitor's closet, restrooms, a break room, the elevators, the fire stairs, a copy
    /// room and a glass meeting room along the back) and a front half that changes floor to floor:
    /// open-plan desks, private offices, a call center or a floor being fitted out.
    /// Every tower (Halden and The Vantage too) also gets the fire stairs and windows you can
    /// scope out of.
    public partial class Workplace
    {
        public static readonly string[][] HighriseTenants =
        {
            null, null,
            new[] { "Aurora Bank", "Crestline Capital", "Bluewater Trading", "Sterling & Holt", "Aurora Wealth", "Meridian Insurance", "Harbor Credit", "Pinecrest Funds" },
            new[] { "Kestrel & Lowe Law", "Signal Media", "Brightwire Tech", "Halvorsen Architects", "Kestrel Studios", "Copperline PR", "Fable Games", "Northstar Legal" },
            new[] { "Northgate Labs", "Vireo Biotech", "Ironleaf Robotics", "Cobalt Data", "Northgate Health", "Lumen Optics", "Atlas Engineering", "Quarry AI" },
        };

        /// 0 open office, 1 private offices, 2 call center, 3 being fitted out.
        public static int HighriseType(int kind, int f) => f % 7 == 5 ? 3 : (f * 2 + kind + f / 5) % 3;

        public static string HighriseTenant(int kind, int f)
        {
            if (kind < 2) return "";
            if (f == 1) return "Lobby";
            if (f >= 25) return "Roof";
            if (HighriseType(kind, f) == 3) return "Vacant · fit-out";
            var list = HighriseTenants[kind];
            return list[(f / 3 + f) % list.Length];
        }

        void HighriseFloor(int kind, int f)
        {
            var style = Town.TowerStyles[kind];
            if (f == 1) { HighriseLobby(kind, style.name, style.stone); return; }
            if (f >= 25) { HighriseRoof(); return; }
            int type = HighriseType(kind, f);
            FloorMat(type == 3 ? Look.Concrete(0.5f) : type == 2 ? Surf.Get("carpet", "#4C5463") : Surf.Get("carpet", "#78808C"));
            BackOfHouse(kind, f, type == 3);
            switch (type)
            {
                case 0: OpenPlan(kind, f); break;
                case 1: PrivateOffices(kind, f); break;
                case 2: CallCenter(kind, f); break;
                default: FitOut(f); break;
            }
            if (type != 3) Label(V(14, 2.6f, 11.95f), 0, HighriseTenant(kind, f).ToUpperInvariant(), style.stone, 4.2f, 0.5f);
        }

        // ---------- The lobby ----------

        void HighriseLobby(int kind, string name, string stone)
        {
            FloorMat(Surf.Get("marble", "#9A9387"));
            var stoneMat = Shapes.Mat(Shapes.Hex(stone), 0.6f);
            var steel = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.8f);
            // Glass front doors (two pairs) in the middle of the front.
            var doors = Group("Front doors", V(14, 0, 0.1f));
            foreach (var x in new[] { -1.3f, -0.45f, 0.45f, 1.3f }) Shapes.Box(doors.transform, V(x, 1.2f, 0), V(0.82f, 2.4f, 0.05f), TowerGlass(), "Door");
            foreach (var x in new[] { -1.75f, 0f, 1.75f }) Shapes.Box(doors.transform, V(x, 1.3f, 0), V(0.1f, 2.6f, 0.1f), steel, "Frame");
            Exit = MakeThing(doors, "exit", "Front doors", V(14, 0, 1.5f), 180);
            Rug(V(14, 0.01f, 2.2f), V(4.0f, 0.01f, 2.0f), "#2E3442");

            // Reception with a receptionist and a guard.
            Put(new[] { "spaDesk" }, V(14, 0, 6.4f), 180, V(3.5f, 1.08f, 0.85f));
            Put(new[] { "computerScreen" }, V(13.4f, 1.1f, 6.5f), 0, V(0.5f, 0.35f, 0.12f), false);
            Put(new[] { "computerScreen" }, V(14.6f, 1.1f, 6.5f), 0, V(0.5f, 0.35f, 0.12f), false);
            LobbyWall(14, 8.75f, 7, 2.9f, Surf.Get("marble", stone), kind);
            Label(V(14, 2.2f, 8.6f), 180, name.ToUpperInvariant(), stone, 5.0f, 0.6f);
            var rec = Stander("receptionist", kind == 3 ? "Suit_Male" : "Suit_Female", kind + 2, V(13.4f, 0, 7.3f), 180, Gesture.Kind.Type, P(13.4f, 1.1f, 6.4f));
            MakeThing(rec.gameObject, "receptionist", "Front desk", V(13.4f, 0, 5.4f), 0);
            var guard = Stander("guard", "Casual_Bald", kind + 4, V(15.2f, 0, 7.3f), 180, Gesture.Kind.Arms);
            MakeThing(guard.gameObject, "guard", "Building security", V(15.2f, 0, 5.4f), 0);
            foreach (var x in new[] { 9.0f, 10.4f, 17.6f, 19.0f })
            {
                Put(new[] { "turnstile" }, V(x, 0, 10.2f), 180, V(0.26f, 1.0f, 1.2f), false);
            }

            // The directory: every floor and who's on it.
            var dir = Spot("directory", "Building directory", V(21.5f, 0, 13.5f), V(1.6f, 2.2f, 0.3f), V(21.5f, 0, 12.4f), 0, V(21.5f, 1.4f, 13.4f));
            Shapes.Box(dir.transform, V(0, 1.2f, 0), V(1.6f, 2.0f, 0.12f), stoneMat, "Board");
            for (int i = 0; i < 10; i++) Shapes.Box(dir.transform, V(0, 0.4f + i * 0.17f, -0.07f), V(1.3f, 0.06f, 0.01f), Shapes.Glow(Shapes.Hex(i % 4 == 0 ? "#F2C14E" : "#DDE6F2")), "Line");
            BlockRect(20.6f, 13.3f, 22.4f, 13.7f);

            // Seating, a news stand and plants.
            Lounge(V(4.5f, 0, 6.5f), 90, "loungeDesignSofa");
            Lounge(V(23.5f, 0, 6.5f), 270, "loungeSofa");
            Sitter("waiting1", "Suit_Male", kind * 3 + 1, V(4.3f, 0, 6.0f), 90, Gesture.Kind.Text);
            Sitter("waiting2", "Casual2_Female", kind * 3 + 2, V(23.7f, 0, 7.0f), 270, Gesture.Kind.Clipboard);
            Put(new[] { "kitchenBar" }, V(4.0f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenBar" }, V(5.05f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenCoffeeMachine" }, V(4.2f, 1.05f, 14.75f), 0, V(0.4f, 0.45f, 0.35f), false);
            Stander("barista", "Casual2_Female", kind + 6, V(4.5f, 0, 15.6f), 180, Gesture.Kind.Pour, P(4.3f, 1.15f, 14.7f));
            Coffee = Spot("coffee", "Lobby coffee", V(4.5f, 0, 14.6f), V(2.2f, 1.2f, 0.8f), V(4.5f, 0, 13.4f), 0, V(4.5f, 1.1f, 14.4f));
            Stander("visitor", "Worker_Female", kind + 9, V(9.8f, 0, 4.0f), 40, Gesture.Kind.Box);
            foreach (var at in new[] { V(1.2f, 0, 1.2f), V(26.8f, 0, 1.2f), V(1.2f, 0, 16.6f), V(26.8f, 0, 16.6f) }) Plant(at, 1.6f);
        }

        // ---------- The roof ----------

        void HighriseRoof()
        {
            FloorMat(Look.Concrete(0.6f));
            var plant = Shapes.Mat(Shapes.Hex("#8A8F99"), 0.3f);
            var duct = Shapes.Mat(Shapes.Hex("#B5B9C2"), 0.6f);
            // Plant room with louvres, AC units, ducts, the stair house.
            Shapes.Box(root, P(4, 1.3f, 14.5f), V(6, 2.6f, 5), plant, "Plant room");
            for (int i = 0; i < 6; i++) Shapes.Box(root, P(4, 0.6f + i * 0.32f, 11.95f), V(4.6f, 0.06f, 0.08f), duct, "Louvre");
            BlockRect(0.9f, 11.9f, 7.1f, 17.2f);
            foreach (var x in new[] { 21f, 24.5f })
            {
                Put(new[] { "acUnit" }, V(x, 0, 14), 180, V(2.6f, 1.6f, 2.2f), false);
                BlockRect(x - 1.4f, 12.8f, x + 1.4f, 15.2f);
            }
            Shapes.Box(root, P(14, 0.5f, 6), V(10, 0.4f, 0.6f), duct, "Duct");
            BlockRect(9, 5.6f, 19, 6.4f);
            Shapes.Box(root, P(9.5f, 0.02f, 3), V(0.08f, 0.02f, 4), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.3f), "Safety line");
            Stander("roofer", "Worker_Female", 13, V(22.5f, 0, 10.8f), 180, Gesture.Kind.Clipboard);
        }

        // ---------- The back of every working floor ----------

        void BackOfHouse(int kind, int f, bool bare)
        {
            var wallMat = Look.Paint(kind == 3 ? "#E4DACB" : "#DADDE3");
            const float Z = 12;   // the corridor wall
            // Janitor's closet, x 0-2.6.
            Wall(2.6f, Z, 2.6f, 17.8f, wallMat);
            Wall(0, Z, 0.8f, Z, wallMat); Wall(1.9f, Z, 2.6f, Z, wallMat);
            var shelf = Put(new[] { "bookcaseOpen", "bookcaseClosedWide" }, V(1.3f, 0, 17.2f), 180, V(2.0f, 1.9f, 0.45f));
            for (int b = 0; b < 5; b++) Shapes.Cylinder(root, P(0.6f + b * 0.32f, 1.05f, 17.2f), V(0.1f, 0.12f, 0.1f), Shapes.Mat(Shapes.Hex(b % 2 == 0 ? "#2D6CDF" : "#F2C14E"), 0.4f), "Cleaner bottle");
            Shapes.Cylinder(root, P(0.7f, 0.22f, 15.4f), V(0.45f, 0.22f, 0.45f), Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f), "Mop bucket");
            Shapes.Cylinder(root, P(0.75f, 0.85f, 15.5f), V(0.04f, 0.75f, 0.04f), Look.Wood("#B98A5E", 1), "Mop handle").transform.rotation = Quaternion.Euler(8, 0, 6);
            Put(new[] { "detailCart" }, V(2.1f, 0, 14.2f), 270, V(0.95f, 1.0f, 0.55f), false); Put(new[] { "bathroomSink" }, V(0.36f, 0, 13.5f), 90, V(0.8f, 0.9f, 0.5f), false); Look.Ground(root, new Rect(O.x + 0.06f, O.z + Z + 0.06f, 2.48f, 5.7f), 0.01f, Surf.Get("tile", "#9FA5A5", 0.8f), "Closet floor");
            BlockRect(0.1f, 16.8f, 2.5f, 17.8f); BlockRect(0.2f, 15, 1.2f, 16); BlockRect(1.7f, 13.6f, 2.5f, 14.8f);
            var closet = Spot("closet", "Janitor's closet", V(1.3f, 0, 14.6f), V(2.2f, 2.4f, 1.2f), V(1.35f, 0, 12.9f), 0, V(1.4f, 1.0f, 15.2f));
            Label(V(1.35f, 2.35f, 11.92f), 180, "JANITOR", "#4A4F5C", 1.6f, 0.3f);

            // Restrooms, x 2.6-7.4: men's and women's.
            Wall(5.0f, Z, 5.0f, 17.8f, wallMat);
            Wall(7.4f, Z, 7.4f, 17.8f, wallMat);
            Wall(2.6f, Z, 3.3f, Z, wallMat); Wall(4.3f, Z, 5.7f, Z, wallMat); Wall(6.7f, Z, 7.4f, Z, wallMat);
            RestroomFittings(2.6f, 5.0f, true, "#C9D9DE"); RestroomFittings(5.0f, 7.4f, false, "#E3D3CC");
            Restroom = Spot("restroom", "Restrooms", V(5.0f, 0, 14.5f), V(4.6f, 2.4f, 1.0f), V(3.8f, 0, 12.9f), 0, V(3.8f, 1.0f, 13.4f));
            Label(V(3.8f, 2.35f, 11.92f), 180, "MEN", "#2D6CDF", 1.0f, 0.3f);
            Label(V(6.2f, 2.35f, 11.92f), 180, "WOMEN", "#B23A48", 1.2f, 0.3f);

            // Break room, x 7.4-11.6.
            Wall(11.6f, Z, 11.6f, 17.6f, wallMat);
            Wall(7.4f, Z, 8.4f, Z, wallMat); Wall(9.8f, Z, 11.6f, Z, wallMat);
            if (!bare)
            {
                Look.Ground(root, new Rect(O.x + 7.46f, O.z + Z + 0.06f, 4.08f, 5.7f), 0.01f, Surf.Get("tile", "#A9A294", 1.0f), "Break room floor"); tallWalls.Box(Surf.Get("tile", "#D9E2DD", 1.6f), P(9.5f, 1.35f, 17.78f), V(4.1f, 0.75f, 0.02f));
                Put(new[] { "kitchenCabinet" }, V(8.5f, 0, 17.35f), 180, V(1.05f, 1.0f, 0.65f)); Put(new[] { "kitchenSink" }, V(9.55f, 0, 17.35f), 180, V(1.05f, 1.0f, 0.65f)); Skin.Tall.Add(Put(new[] { "wallCabinet" }, V(9.0f, 1.72f, 17.58f), 180, V(2.1f, 0.72f, 0.36f), false)); Put(new[] { "vending" }, V(7.95f, 0, 13.0f), 90, V(0.95f, 1.9f, 0.8f), false); BlockRect(7.6f, 12.6f, 8.2f, 13.4f);
                Put(new[] { "kitchenFridge", "kitchenFridgeLarge" }, V(11.0f, 0, 17.2f), 180, V(0.8f, 1.9f, 0.7f));
                Put(new[] { "kitchenCoffeeMachine" }, V(8.4f, 1.0f, 17.3f), 180, V(0.4f, 0.45f, 0.35f), false);
                Put(new[] { "table", "tableRound" }, V(9.4f, 0, 14.6f), 0, V(1.4f, 0.76f, 1.0f));
                foreach (var (dx, yaw) in new[] { (-0.9f, 90f), (0.9f, 270f) }) Put(new[] { "chair" }, V(9.4f + dx, 0, 14.6f), yaw, V(0.5f, 0.9f, 0.5f), false);
                if ((f + kind) % 2 == 0) Sitter("break" + f, Bodies[(f + kind) % Bodies.Length], f + 3, V(8.5f, 0, 14.6f), 90, Gesture.Kind.Text);
                Coffee = Spot("coffee", "Break room", V(9.0f, 0, 17.2f), V(2.2f, 1.2f, 0.7f), V(9.1f, 0, 16.0f), 0, V(8.5f, 1.1f, 17.2f));
            }
            Label(V(9.1f, 2.35f, 11.92f), 180, "BREAK ROOM", "#3A3F4C", 1.8f, 0.3f);

            // Frames round the openings, and something to look at on the walls by the elevators.
            foreach (var (a, b) in new[] { (0.8f, 1.9f), (3.3f, 4.3f), (5.7f, 6.7f), (8.4f, 9.8f), (20.2f, 21.4f) }) DoorFrame(a, b, Z, wallMat);
            if (!bare) { Skin.Tall.Add(Town.Fit.Picture(root, P(11.67f, 1.7f, 14.4f), 270, 1.5f, 1.0f, f + kind, "#3A3F48")); Skin.Tall.Add(Town.Fit.Picture(root, P(19.33f, 1.7f, 13.8f), 90, 1.3f, 0.95f, f + kind + 2, "#3A3F48")); Put(new[] { "bench" }, V(11.95f, 0, 14.4f), 90, V(1.5f, 0.46f, 0.42f), false); }

            // Copy room / server closet, x 19.4-22.4, and the meeting room, x 22.4-28.
            Wall(19.4f, Z, 19.4f, 17.8f, wallMat);
            Wall(22.4f, Z, 22.4f, 17.8f, wallMat);
            Wall(19.4f, Z, 20.2f, Z, wallMat); Wall(21.4f, Z, 22.4f, Z, wallMat);
            if (!bare)
            {
                Put(new[] { "copier" }, V(20.9f, 0, 17.1f), 180, V(1.2f, 1.12f, 0.7f), false);
                for (int r = 0; r < 2; r++) Put(new[] { "serverRack" }, V(19.9f, 0, 14.4f + r * 1.2f), 90, V(1.0f, 1.9f, 0.7f), false);
                BlockRect(19.5f, 13.8f, 20.3f, 16.3f); BlockRect(20.2f, 16.7f, 21.6f, 17.6f);
            }
            Label(V(20.8f, 2.35f, 11.92f), 180, "COPY", "#3A3F4C", 1.1f, 0.3f);
            // The meeting room: glass on the corridor side.
            Glass(V(23.4f, 1.3f, Z), V(2.0f, 2.6f, 0.05f));
            Glass(V(26.6f, 1.3f, Z), V(2.8f, 2.6f, 0.05f));
            WallOff(22.4f, Z, 24.4f, Z); WallOff(25.2f, Z, 28, Z);
            if (!bare)
            {
                Put(new[] { "tableGlass", "table" }, V(25.4f, 0, 15.2f), 90, V(3.0f, 0.76f, 1.2f));
                for (int i = 0; i < 3; i++)
                    foreach (var dz in new[] { -0.95f, 0.95f })
                        Put(new[] { "chairDesk", "chair" }, V(24.4f + i * 1.0f, 0, 15.2f + dz), dz > 0 ? 180 : 0, V(0.55f, 0.95f, 0.55f), false);
                Put(new[] { "televisionModern" }, V(27.82f, 1.05f, 15.2f), 270, V(1.9f, 1.08f, 0.08f), false); Rug(V(25.3f, 0.012f, 15.2f), V(4.4f, 0.01f, 3.4f), "#6A7382"); Put(new[] { "cabinetTelevision" }, V(25.4f, 0, 17.5f), 180, V(2.2f, 0.75f, 0.42f)); Put(new[] { "whiteboard" }, V(22.5f, 0.9f, 15.2f), 90, V(2.2f, 1.2f, 0.08f), false);
                if (f % 3 != 1)
                {
                    Sitter("meet1_" + f, Bodies[(f * 2) % Bodies.Length], f + 5, V(24.4f, 0, 14.25f), 0, Gesture.Kind.Clipboard);
                    Sitter("meet2_" + f, Bodies[(f * 2 + 3) % Bodies.Length], f + 8, V(25.4f, 0, 16.15f), 180, Gesture.Kind.Text);
                    Stander("presenter" + f, Bodies[(f + 6) % Bodies.Length], f + 2, V(27.2f, 0, 14.0f), 300, Gesture.Kind.Call);
                }
            }
            Label(V(25.2f, 2.35f, 11.92f), 180, "MEETING ROOM", "#3A3F4C", 2.0f, 0.3f);

            // The stair core, x 16.6-19.4, with its door in the back wall (built by StairsAndWindows).
            Wall(16.6f, Z + 3.6f, 16.6f, 17.8f, wallMat);
            Wall(19.4f, Z + 3.6f, 19.4f, 17.8f, wallMat);
        }

        // ---------- The front half ----------

        void OpenPlan(int kind, int f)
        {
            // Rows of desks facing the windows, the aisle by the glass kept clear.
            int seed = kind * 50 + f;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6; i++)
                {
                    float x = 3.2f + i * 4.3f, z = 3.4f + row * 2.6f;
                    bool sit = ((seed + row * 7 + i * 3) % 4) != 0;
                    Desk(V(x, 0, z), 180, seed + row * 6 + i, sit, two: (i + row) % 3 == 0);
                }
            Plant(V(0.9f, 0, 9.8f)); Plant(V(27.1f, 0, 9.8f));
            Stander("walker" + f, Bodies[(f + 4) % Bodies.Length], f + 11, V(14.5f, 0, 10.8f), 90, Gesture.Kind.Text);
        }

        void PrivateOffices(int kind, int f)
        {
            var wallMat = Look.Paint("#E0E2E6");
            // Five offices along the front glass, each with a door onto the hallway.
            for (int i = 0; i < 5; i++)
            {
                float x0 = i * 5.6f, x1 = x0 + 5.6f, cx = (x0 + x1) / 2;
                if (i > 0) Wall(x0, 0.3f, x0, 6.2f, wallMat);
                // The hallway side is glass with a door gap.
                Glass(V(x0 + 1.6f, 1.3f, 6.2f), V(3.2f, 2.6f, 0.05f));
                WallOff(x0, 6.2f, x0 + 3.2f, 6.2f);
                WallOff(x0 + 4.4f, 6.2f, x1, 6.2f);
                Shapes.Box(root, P(x0 + 4.4f, 1.3f, 6.2f), V(0.08f, 2.6f, 0.1f), Shapes.Mat(Shapes.Hex("#3B3F48"), 0.6f), "Door frame");
                bool corner = i == 0 || i == 4;
                Desk(V(cx, 0, 3.6f), 0, kind * 40 + f * 5 + i, (f + i) % 4 != 0, two: corner);
                Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, V(cx - 0.9f, 0, 5.75f), 180, V(1.6f, 1.8f, 0.4f));   // clear of the door
                if (corner) Put(new[] { "loungeChair" }, V(cx + 1.8f, 0, 1.6f), 200, V(0.8f, 0.8f, 0.8f));
                Plant(V(x0 + 0.6f, 0, 5.6f), 1.1f);
                Label(V(x0 + 4.4f, 2.4f, 6.15f), 180, "SUITE " + f + (char)('A' + i), "#3A3F4C", 1.3f, 0.26f);
            }
            // The hallway: an assistant's desk and a bench.
            Desk(V(14, 0, 8.6f), 180, kind * 7 + f, true);
            Put(new[] { "bench", "loungeSofa" }, V(5, 0, 10.6f), 0, V(1.8f, 0.5f, 0.5f));
            Stander("visitor" + f, Bodies[(f + 1) % Bodies.Length], f + 17, V(22, 0, 8.4f), 250, Gesture.Kind.Text);
        }

        void CallCenter(int kind, int f)
        {
            // Long benches of headsets and double screens, a supervisor pacing.
            int seed = kind * 31 + f;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 7; i++)
                {
                    float x = 2.6f + i * 3.8f, z = 3.0f + row * 2.7f;
                    Desk(V(x, 0, z), row % 2 == 0 ? 180 : 0, seed + row * 7 + i, ((seed + i + row) % 5) != 0, two: true);
                }
            Stander("supervisor" + f, "Suit_Female", f + 1, V(14, 0, 10.9f), 180, Gesture.Kind.Clipboard);
            Put(new[] { "videoWall" }, V(14, 1.8f, 11.9f), 180, V(5.0f, 1.3f, 0.08f), false);
        }

        void FitOut(int f)
        {
            // Bare concrete, a few walls framed in studs, tools, paint and a crew.
            var stud = Shapes.Mat(Shapes.Hex("#C9B79C"), 0.2f);
            for (float x = 6; x <= 22; x += 0.6f) Shapes.Box(root, P(x, 1.3f, 6.2f), V(0.09f, 2.6f, 0.14f), stud, "Stud");
            Shapes.Box(root, P(14, 2.62f, 6.2f), V(16.2f, 0.09f, 0.14f), stud, "Top plate");
            BlockRect(5.9f, 6.1f, 22.1f, 6.3f);
            foreach (var (x, z) in new[] { (4f, 3f), (24f, 3.5f), (10f, 9f) })
            {
                Shapes.Box(root, P(x, 0.4f, z), V(1.2f, 0.06f, 0.25f), Look.Wood("#B98A5E", 1), "Sawhorse top");
                foreach (var dx in new[] { -0.5f, 0.5f }) Shapes.Box(root, P(x + dx, 0.2f, z), V(0.06f, 0.4f, 0.3f), Look.Wood("#8A6A4A", 1), "Sawhorse leg");
                BlockRect(x - 0.7f, z - 0.3f, x + 0.7f, z + 0.3f);
            }
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, P(18 + i * 0.4f, 0.18f, 9.6f), V(0.3f, 0.18f, 0.3f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E8E4DC" : "#4F7CC7"), 0.4f), "Paint can");
            Look.Ground(root, new Rect(O.x + 15, O.z + 8.4f, 5, 3), 0.01f, Shapes.Mat(Shapes.Hex("#D8D4CC"), 0.1f), "Drop cloth");
            var alu = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.7f);
            foreach (var dx in new[] { -0.25f, 0.25f })
            {
                Shapes.Box(root, P(12 + dx, 0.9f, 2.8f), V(0.05f, 1.85f, 0.06f), alu, "Ladder rail").transform.rotation = Quaternion.Euler(-12, 0, 0);
                Shapes.Box(root, P(12 + dx, 0.9f, 3.4f), V(0.05f, 1.85f, 0.06f), alu, "Ladder rail").transform.rotation = Quaternion.Euler(12, 0, 0);
            }
            GameObject step = null; for (int k = 0; k < 4; k++) step = Shapes.Box(root, P(12, 0.35f + k * 0.42f, 2.86f + k * 0.04f), V(0.5f, 0.04f, 0.12f), alu, "Ladder step");
            Rooftops.Add(new Rooftops.Climb { A = P(12, 0, 2.5f), B = P(12, 1.05f, 2.72f), Foot = P(12, 0, 1.8f), Yaw = 0, End = true, Owner = step });
            BlockRect(11.6f, 2.5f, 12.4f, 3.7f);
            Stander("builder" + f, "Worker_Female", f + 5, V(11, 0, 7.2f), 200, Gesture.Kind.Box);
            Stander("builder2_" + f, "Casual_Bald", f + 9, V(20, 0, 4.2f), 90, Gesture.Kind.Clipboard);
            Label(V(14, 2.4f, 11.95f), 0, "FLOOR " + f + " · AVAILABLE", "#3A3F4C", 3.6f, 0.45f);
        }

        // ---------- Every tower: the fire stairs and the windows ----------

        void StairsAndWindows(int kind, int f)
        {
            // The stair door in the back wall, to the right of the elevators.
            var door = Group("Stair door", V(17.9f, 0, PlateD - 0.1f));
            var dk = new Kit { Chart = true }; var red = Shapes.Mat(Shapes.Hex("#7E2A22"), 0.45f); var metal = Shapes.Mat(Shapes.Hex("#B9BEC3"), 0.8f); var jamb = Shapes.Mat(Shapes.Hex("#3A3E44"), 0.5f); var wired = Shapes.Mat(Shapes.Hex("#B9CBD2"), 0.9f);
            dk.Box(coreMat, V(0, 1.4f, 0.02f), V(2.4f, 2.8f, 0.22f)); dk.Box(red, V(0, 1.08f, -0.11f), V(1.0f, 2.16f, 0.05f)); foreach (int e in new[] { -1, 1 }) dk.Box(jamb, V(e * 0.54f, 1.1f, -0.11f), V(0.08f, 2.24f, 0.1f)); dk.Box(jamb, V(0, 2.2f, -0.11f), V(1.16f, 0.08f, 0.1f), 0, 0.5f, true, true);
            dk.Box(jamb, V(-0.24f, 1.62f, -0.137f), V(0.24f, 0.7f, 0.008f)); dk.Box(wired, V(-0.24f, 1.62f, -0.143f), V(0.18f, 0.64f, 0.006f)); dk.Box(metal, V(0, 0.14f, -0.138f), V(0.92f, 0.24f, 0.006f)); dk.Tube(metal, V(-0.36f, 1.02f, -0.19f), V(0.4f, 1.02f, -0.19f), 0.017f, 10); foreach (int e in new[] { -1, 1 }) dk.Box(metal, V(e * 0.38f, 1.02f, -0.16f), V(0.07f, 0.09f, 0.06f), 0, 0.5f, true, true);
            dk.Box(jamb, V(0, 2.45f, -0.12f), V(0.56f, 0.24f, 0.06f), 0, 0.5f, true, true); dk.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), V(0, 2.45f, -0.152f), V(0.5f, 0.18f, 0.004f)); foreach (var y in new[] { 0.85f, 1.7f, 2.55f }) foreach (int e in new[] { -1, 1 }) dk.Box(jamb, V(e * 0.9f, y, -0.092f), V(0.6f, 0.008f, 0.004f));
            if (Skin != null) UpperWall(P(17.9f, (2.8f + Skin.H) / 2, PlateD - 0.08f), V(2.4f, Skin.H - 2.8f, 0.22f), coreMat);
            dk.Build(door.transform, "Stair door", true, true);
            BlockRect(16.7f, PlateD - 0.25f, 19.1f, PlateD);
            var t = MakeThing(door, "stairs", "Fire stairs", V(17.9f, 0, PlateD - 1.3f), 0);
            var box = door.GetComponent<BoxCollider>(); box.size = V(1.2f, 2.4f, 0.4f); box.center = V(0, 1.2f, -0.1f);
            t.Touch = P(18.3f, 1.05f, PlateD - 0.3f);
            Label(V(17.9f, 2.95f, PlateD - 0.2f), 180, "STAIRS · " + (f == 1 ? "L" : f.ToString()), "#3A3F4C", 1.6f, 0.3f);

            if (f == 1) return;
            // Windows you can set up at (or, on the roof, the edge), each marked with an orange ring on the floor.
            bool roof = f >= 25;
            var spots = new List<(string id, float x, float z, float face)>();
            float[] fx = { 2.8f, 8.4f, kind == 1 && f > 3 && f < 23 ? 12.6f : 14f, 19.6f, 25.2f };   // a wall between two apartments meets the glass in the middle
            for (int i = 0; i < fx.Length; i++) spots.Add(("window_f" + i, fx[i], 1.1f, 180f));
            float[] sz = { 3f, 6.5f, 10f };
            for (int i = 0; i < sz.Length; i++) { spots.Add(("window_w" + i, 1.1f, sz[i], 270f)); spots.Add(("window_e" + i, 26.9f, sz[i], 90f)); }
            var ring = Shapes.Mat(Shapes.Hex("#C08A3E"), 0.75f);
            foreach (var (id, x, z, face) in spots)
            {
                var g = Group(id, V(x, 0, z));
                var b = g.AddComponent<BoxCollider>();
                b.size = V(face == 180 ? 1.6f : 0.6f, 2.2f, face == 180 ? 0.6f : 1.6f);
                var outward = Quaternion.Euler(0, face, 0) * Vector3.forward;
                b.center = V(0, 1.1f, 0) + outward * 0.7f;
                // A slim brass ring set into the floor, with a point toward the glass.
                var rk = new Kit(); Vector3 Rim(float a, float r) => V(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r); const int parts = 32;
                for (int i = 0; i < parts; i++) { float a = i * Mathf.PI * 2 / parts, b2 = (i + 1) * Mathf.PI * 2 / parts; rk.Quad(ring, Rim(a, 0.37f), Rim(b2, 0.37f), Rim(b2, 0.4f), Rim(a, 0.4f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                var side = Vector3.Cross(Vector3.up, outward); var lift = V(0, 0.02f, 0); rk.Tri(ring, outward * 0.33f + lift, side * 0.06f + outward * 0.22f + lift, -side * 0.06f + outward * 0.22f + lift, Vector2.zero, Vector2.up, Vector2.right);
                rk.Build(g.transform, "Window spot", false, true);
                var w = MakeThing(g, id, roof ? "Roof edge" : "Window", V(x, 0, z), face);
                w.Touch = P(x, 1.3f, z) + outward * 0.9f;
            }
        }

        // ---------- The fire stairs, as a set you walk up ----------

        /// A switchback stairwell far below the floor (out of sight), used for the climb.
        /// One storey: a flight up the left side to a half landing, a flight back up the right.
        public Transform StairSet { get; private set; }
        public Vector3 StairBase => O + V(60, -300, 0);
        Transform stairSign;

        public void EnsureStairs()
        {
            if (StairSet != null) return;
            StairSet = new GameObject("Stairwell").transform;
            StairSet.SetParent(root, false);
            var b = StairBase;
            var concrete = Look.Paint("#BFC3C9");
            var steps = Shapes.Mat(Shapes.Hex("#8E949E"), 0.3f);
            var nose = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var rail = Shapes.Mat(Shapes.Hex("#B23A30"), 0.5f);
            var floorMat = Shapes.Mat(Shapes.Hex("#9AA0A8"), 0.2f);
            for (int s = -1; s <= 2; s++)
            {
                float y0 = s * Facade.Storey;
                // Floor landing (z 0-1.2) and half landing (z 5.2-6.4).
                Shapes.Box(StairSet, b + V(1.6f, y0 - 0.1f, 0.6f), V(3.2f, 0.2f, 1.2f), floorMat, "Landing");
                Shapes.Box(StairSet, b + V(1.6f, y0 + 1.9f, 5.8f), V(3.2f, 0.2f, 1.2f), floorMat, "Half landing");
                for (int k = 0; k < 12; k++)
                {
                    float rise = 2f / 12, run = 4f / 12;
                    // Left flight going up toward +z.
                    Shapes.Box(StairSet, b + V(0.8f, y0 + rise * (k + 0.5f) - 0.06f, 1.2f + run * (k + 0.5f)), V(1.45f, rise + 0.12f, run), steps, "Step");
                    Shapes.Box(StairSet, b + V(0.8f, y0 + rise * (k + 1) + 0.005f, 1.2f + run * k + 0.03f), V(1.45f, 0.01f, 0.05f), nose, "Nosing");
                    // Right flight going up toward -z.
                    Shapes.Box(StairSet, b + V(2.4f, y0 + 2 + rise * (k + 0.5f) - 0.06f, 5.2f - run * (k + 0.5f)), V(1.45f, rise + 0.12f, run), steps, "Step");
                    Shapes.Box(StairSet, b + V(2.4f, y0 + 2 + rise * (k + 1) + 0.005f, 5.2f - run * k - 0.03f), V(1.45f, 0.01f, 0.05f), nose, "Nosing");
                }
                // The handrail down the middle, sloped with each flight.
                var r1 = Shapes.Box(StairSet, b + V(1.6f, y0 + 1.0f + 0.95f, 3.2f), V(0.06f, 0.06f, 4.5f), rail, "Rail");
                r1.transform.rotation = Quaternion.Euler(-26.6f, 0, 0);
                var r2 = Shapes.Box(StairSet, b + V(1.6f, y0 + 3.0f + 0.95f, 3.2f), V(0.06f, 0.06f, 4.5f), rail, "Rail");
                r2.transform.rotation = Quaternion.Euler(26.6f, 0, 0);
                foreach (var dz in new[] { 1.4f, 3.2f, 5.0f }) Shapes.Box(StairSet, b + V(1.6f, y0 + 1.0f + (dz - 1.2f) / 2, dz), V(0.05f, 2.0f, 0.05f), rail, "Baluster");
                // The door to the floor on the landing wall, with an EXIT light.
                Shapes.Box(StairSet, b + V(2.4f, y0 + 1.1f, 0.03f), V(1.0f, 2.2f, 0.06f), Shapes.Mat(Shapes.Hex("#8A2B22"), 0.45f), "Floor door");
                Shapes.Box(StairSet, b + V(2.4f, y0 + 2.45f, 0.06f), V(0.5f, 0.18f, 0.04f), Shapes.Glow(Shapes.Hex("#3DDC97")), "EXIT");
                var lamp = new GameObject("Stair light").AddComponent<Light>();
                lamp.transform.SetParent(StairSet, false);
                lamp.transform.position = b + V(1.6f, y0 + 3.4f, 3.2f);
                lamp.type = LightType.Point; lamp.range = 7; lamp.intensity = 1.3f; lamp.color = Shapes.Hex("#F4F8FF"); lamp.shadows = LightShadows.None;
            }
            // The shaft walls (left, right, back, front), tall enough for the camera.
            Shapes.Box(StairSet, b + V(3.3f, 2, 3.2f), V(0.2f, 16, 6.6f), concrete, "Wall");
            Shapes.Box(StairSet, b + V(1.6f, 2, -0.1f), V(3.4f, 16, 0.2f), concrete, "Wall");
            Shapes.Box(StairSet, b + V(1.6f, 2, 6.5f), V(3.4f, 16, 0.2f), concrete, "Wall");
            for (int s = -1; s <= 2; s++) Shapes.Box(StairSet, b + V(3.18f, s * Facade.Storey + 1.6f, 3.2f), V(0.04f, 0.04f, 0.9f), Shapes.Glow(Shapes.Hex("#F4F8FF")), "Strip light");
        }

        /// The painted floor number on the landing wall.
        public void StairNumber(int floor)
        {
            if (stairSign != null) Destroy(stairSign.gameObject);
            stairSign = new GameObject("Floor number").transform;
            stairSign.SetParent(StairSet, false);
            Town.Sign(StairBase + V(0.9f, 1.6f, 0.05f), 0, floor <= 1 ? "L" : floor.ToString(), "#2E3442", 0.9f, 0.7f, stairSign);
        }

        /// Where you are on one storey of the stairs, t from 0 (floor landing) to 1 (next floor's landing).
        public Vector3 StairPoint(float t, out Vector3 facing)
        {
            var b = StairBase;
            // Path: landing -> left flight -> half landing -> right flight -> landing.
            var pts = new[] { V(2.2f, 0, 0.6f), V(0.8f, 0, 1.0f), V(0.8f, 2, 5.2f), V(1.6f, 2, 5.9f), V(2.4f, 2, 5.2f), V(2.4f, 4, 1.2f), V(2.4f, 4, 0.6f) };
            float total = 0;
            for (int i = 1; i < pts.Length; i++) total += (pts[i] - pts[i - 1]).magnitude;
            float want = Mathf.Clamp01(t) * total;
            for (int i = 1; i < pts.Length; i++)
            {
                float len = (pts[i] - pts[i - 1]).magnitude;
                if (want <= len || i == pts.Length - 1)
                {
                    var d = pts[i] - pts[i - 1];
                    facing = new Vector3(d.x, 0, d.z).normalized;
                    if (facing.sqrMagnitude < 0.01f) facing = Vector3.forward;
                    return b + pts[i - 1] + d * Mathf.Clamp01(want / Mathf.Max(0.001f, len));
                }
                want -= len;
            }
            facing = Vector3.back;
            return b + pts[pts.Length - 1];
        }
    }
}
