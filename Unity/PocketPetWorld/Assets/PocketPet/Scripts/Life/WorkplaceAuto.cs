using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Ironside Auto &amp; Body inside: a car up on the lift, one on the floor with a wheel off, a
    /// glass paint booth with a car under the lights, the service counter, and a steel door in
    /// the back marked EMPLOYEES ONLY. Behind it, the chop room: a shell on stands, an engine on a
    /// hoist, shelves of parts and a crate of catalytic converters.
    /// The Starlite: the motel office and room 101, worn, renovated (the Inn) or rebuilt (the Hotel).
    public partial class Workplace
    {
        /// The look the Starlite is built in: 0 motel, 1 Inn, 2 Hotel.
        public static int MotelTier;
        /// Where the boosted car sits in the chop room, and its parts as you strip them.
        public Vector3 ChopSpot => P(9.4f, 0, 6.2f);

        static Town.RoomLook AutoLook(string accent) => new Town.RoomLook
        {
            Floor = "concrete", FloorHex = "#9FA09D", Wall = "brick", WallHex = "#A9634E", Dado = "paint", DadoHex = "#2A3C52", DadoH = 1.2f, Trim = "#2A3C52", Frame = "#23282E", Ceil = "truss", CeilHex = "#C9CCCB", H = 4.7f,
            Lamp = "bay", LampHex = "#3B4046", Glow = "#F4F8FF", Light = "#EAF1FF", Power = 3.0f,
            Decor = Furnish("#8A6B4A", "#B3322A", accent, "#C9CBCB", "#2E3338", "#1E2024", true, 0, "#C8322B", "#2D4F7C", "#E0A32E", "#E9E7E0", "#3C6B49"),
        };

        static Town.RoomLook ChopLook() => new Town.RoomLook
        {
            Floor = "concrete", FloorHex = "#6E6E6A", Wall = "brick", WallHex = "#5A3A30", Dado = "paint", DadoHex = "#1E2124", DadoH = 1.4f, Trim = "#1E2124", Frame = "#15171A", Ceil = "truss", CeilHex = "#5E6164", H = 4.4f,
            Lamp = "bay", LampHex = "#2B2E31", Glow = "#FFE7B8", Light = "#FFD9A0", Power = 2.0f,
            Decor = Furnish("#5A4632", "#3A3D40", "#B3261E", "#8E9093", "#2E3338", "#1E2024", true, 0),
        };

        static Town.RoomLook MotelLook(string accent) => MotelTier switch
        {
            0 => new Town.RoomLook { Floor = "carpet", FloorHex = "#5C5344", Wall = "plaster", WallHex = "#C9B996", Dado = "panel", DadoHex = "#6E5A40", DadoH = 0.9f, Trim = "#6E8C8C", Frame = "#4A3E2E", Ceil = "plaster", CeilHex = "#D8CCB0", Lamp = "dome", LampHex = "#8A7A5A", Light = "#FFE1B0", Power = 1.1f, Decor = Furnish("#6E5232", "#8E2F4A", accent, "#D8CCB0", "#8E6A44", "#4A4038", false, 1) },
            1 => new Town.RoomLook { Floor = "planks", FloorHex = "#A98360", Wall = "plaster", WallHex = "#EAE3D4", Dado = "panel", DadoHex = "#2F6A72", DadoH = 0.9f, Trim = "#F4F0E6", Frame = "#2F6A72", Ceil = "plaster", CeilHex = "#F4F0E6", Lamp = "globe", LampHex = "#B8924A", Light = "#FFF0DA", Power = 1.4f, Decor = Furnish("#8A6440", "#2F6A72", accent, "#F2EEE4", "#E8829B", "#B8924A", false, 1) },
            _ => new Town.RoomLook { Floor = "marble", FloorHex = "#E8E2D6", Wall = "plaster", WallHex = "#F6F2EA", Back = "panel", BackHex = "#1E2A3A", Dado = "panel", DadoHex = "#1E2A3A", DadoH = 1.0f, Trim = "#C9A24A", Frame = "#1E2A3A", Ceil = "plaster", CeilHex = "#FAF8F2", Lamp = "globe", LampHex = "#C9A24A", Light = "#FFF3E0", Power = 1.7f, Decor = Furnish("#3E2A1E", "#1E2A3A", accent, "#F6F2EA", "#8E2F4A", "#C9A24A", false, 1) },
        };

        IEnumerator AutoBodyRoomSteps(string name, string color, int seed)
        {
            Shell("concrete", "#9FA09D", "#8F918E", "#A9634E", "#2A3C52", null, color, 0.2f, false);
            yield return null;
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            foreach (var x in new[] { 2.6f, 7.2f, 7.8f, 12.0f }) Shapes.Box(root, P(x, 0.012f, 6.6f), V(0.1f, 0.01f, 6.2f), yellow, "Bay line");
            yield return null;
            // The lift, with a car up on it.
            var lift = Group("Lift", V(4.9f, 0, 6.6f));
            Put(new[] { "carLift" }, V(4.9f, 0, 6.6f), 0, V(3.5f, 3.9f, 2.2f), false);
            yield return null;
            RoadCar("bl-wagon", V(4.9f, 1.1f, 6.6f), 0, "#3E5E7A", 1.95f);
            yield return null;
            Block(V(4.9f, 0, 6.6f), 0, V(3.4f, 1, 4.4f));
            yield return null;
            Put(new[] { "drainPan" }, V(4.9f, 0, 5.3f), 0, V(0.6f, 0.13f, 0.6f), false);
            yield return null;
            Station(lift, "lift", "The lift", V(2.4f, 0, 5.6f), 90);
            yield return null;
            // The floor bay: a hatch with its front wheel off.
            var bay = Group("Bay 2", V(9.9f, 0, 6.6f));
            RoadCar("bl-hatch", V(9.9f, 0, 6.6f), 0, "#B23A2E", 1.95f);
            yield return null;
            Block(V(9.9f, 0, 6.6f), 0, V(2.2f, 1, 4.3f));
            yield return null;
            Model(new[] { "wheel-default", "debris-tire" }, V(11.5f, 0.33f, 8.0f), 90, V(0.25f, 0.66f, 0.66f), false);
            yield return null;
            Put(new[] { "floorJack" }, V(10.1f, 0, 4.0f), 180, V(0.42f, 0.24f, 0.95f), false);
            yield return null;
            Station(bay, "work", "Bay 2", V(8.3f, 0, 5.4f), 90);
            yield return null;
            // The paint booth: glass walls, a car in primer, bright tubes overhead.
            var glass = Shapes.Mat(new Color(0.8f, 0.88f, 0.92f, 0.3f), 0.95f);
            var steel = Shapes.Mat(Shapes.Hex("#C4CACF"), 0.7f);
            Shapes.Box(root, P(15.2f, 1.4f, 5.0f), V(4.6f, 2.8f, 0.05f), glass, "Booth glass");
            Shapes.Box(root, P(12.9f, 1.4f, 8.2f), V(0.05f, 2.8f, 6.4f), glass, "Booth glass");
            foreach (var (x, z) in new[] { (12.9f, 5.0f), (17.5f, 5.0f), (12.9f, 11.4f) }) Shapes.Box(root, P(x, 1.45f, z), V(0.08f, 2.9f, 0.08f), steel, "Booth post");
            yield return null;
            Shapes.Box(root, P(15.2f, 2.9f, 8.2f), V(4.7f, 0.1f, 6.5f), Shapes.Mat(Shapes.Hex("#E6E9EC"), 0.4f), "Booth roof");
            for (int i = 0; i < 3; i++) Shapes.Box(root, P(14.0f + i * 1.2f, 2.83f, 8.2f), V(0.14f, 0.04f, 5.6f), Shapes.Glow(Shapes.Hex("#F4F8FF")), "Booth light");
            yield return null;
            RoadCar("bl-sedan", V(15.2f, 0, 8.4f), 0, "#8E9497", 1.95f);
            yield return null;
            BlockRect(12.8f, 4.9f, 18f, 12f);
            yield return null;
            var booth = Group("Paint booth", V(15.2f, 0, 5.0f));
            Station(booth, "paint", "Paint booth", V(15.2f, 0, 4.2f), 0);
            yield return null;
            Stander("painter", "Casual3_Male", seed + 2, V(13.6f, 0, 7.2f), 90, PocketPet.Gesture.Kind.Point, P(14.2f, 1.0f, 7.4f));
            yield return null;
            // Tools along the back wall, the door to the back room.
            Put(new[] { "toolChest" }, V(3.0f, 0, 11.55f), 180, V(1.4f, 1.45f, 0.6f), false);
            yield return null;
            Put(new[] { "pegTools" }, V(3.0f, 1.6f, 11.98f), 180, V(2.4f, 1.15f, 0.06f), false);
            yield return null;
            Put(new[] { "workbench" }, V(5.3f, 0, 11.55f), 180, V(1.9f, 0.92f, 0.7f));
            yield return null;
            Put(new[] { "compressor" }, V(7.2f, 0, 11.6f), 180, V(1.1f, 0.95f, 0.5f));
            yield return null;
            for (int i = 0; i < 4; i++) Model(new[] { "debris-tire", "wheel-dark" }, V(0.7f, 0.0f + i * 0.24f, 11.2f), 0, V(0.7f, 0.25f, 0.7f), false);
            yield return null;
            Block(V(3.0f, 0, 11.5f), 0, V(5.6f, 1, 0.8f));
            yield return null;
            var back = Group("Back room door", V(10.2f, 0, 11.9f));
            Shapes.Box(root, P(10.2f, 1.05f, 11.92f), V(1.1f, 2.1f, 0.08f), Shapes.Mat(Shapes.Hex("#4A4E52"), 0.5f), "Steel door");
            Shapes.Box(root, P(9.85f, 1.05f, 11.86f), V(0.05f, 0.05f, 0.08f), steel, "Handle");
            Town.Sign(P(10.2f, 2.45f, 11.9f), 180, "EMPLOYEES ONLY", "#B3261E", 1.4f, 0.3f, root);
            yield return null;
            Station(back, "chop", "Back room", V(10.2f, 0, 10.9f), 0);
            yield return null;
            // The service counter by the door, with a waiting bench.
            var counter = Group("Counter", V(14.4f, 0, 2.6f));
            Put(new[] { "kitchenBar", "desk" }, V(14.4f, 0, 2.6f), 180, V(2.4f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(14.0f, 1.05f, 2.75f), 180, V(0.5f, 0.4f, 0.15f), false);
            yield return null;
            BlockRect(13.1f, 2.2f, 15.7f, 3.0f);
            yield return null;
            Station(counter, "buy", "Service counter", V(14.4f, 0, 1.6f), 0);
            yield return null;
            Stander("writer", "Casual2_Female", seed + 3, V(14.8f, 0, 3.4f), 180, PocketPet.Gesture.Kind.Type, P(14.2f, 1.08f, 2.7f));
            yield return null;
            Put(new[] { "bench" }, V(10.2f, 0, 0.5f), 0, V(1.8f, 0.5f, 0.45f));
            yield return null;
            Put(new[] { "oilDrum" }, V(17.3f, 0, 1.0f), 0, V(0.58f, 0.88f, 0.58f));
            yield return null;
            BizBoss("Casual_Male", V(6.6f, 0, 3.0f), 210, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            // The owner's corner: a battered desk in the front left.
            var g = Group("CEO desk", V(3.4f, 0, 0.9f));
            Put(new[] { "desk" }, V(4.4f, 0, 0.85f), 180, V(1.5f, 0.8f, 0.8f));
            yield return null;
            Put(new[] { "laptop" }, V(4.4f, 0.78f, 0.9f), 180, V(0.4f, 0.25f, 0.3f), false);
            yield return null;
            Station(g, "ceo", "Your desk", V(4.4f, 0, 1.75f), 180);
        }

        /// The chop room: the boosted car on the floor, everything else already in pieces.
        IEnumerator ChopRoomSteps(string name, string color, int seed)
        {
            Shell("concrete", "#6E6E6A", "#62625F", "#5A3A30", "#1E2124", null, color, 0.6f, false);
            yield return null;
            if (Exit != null) Exit.Title = "Back into the shop";
            var oil = Shapes.Mat(Shapes.Hex("#2A2925"), 0.2f);
            for (int i = 0; i < 6; i++) Shapes.Cylinder(root, P(6 + i * 1.6f, 0.006f, 5 + (i * 7 % 5) * 0.6f), V(0.9f + i % 2 * 0.5f, 0.002f, 0.7f), oil, "Oil stain");
            yield return null;
            // A shell up on stands, an engine hanging on a hoist.
            Shapes.Box(root, P(14.6f, 0.95f, 9.4f), V(1.8f, 0.7f, 4.2f), Shapes.Mat(Shapes.Hex("#3A3F45"), 0.35f), "Shell");
            Shapes.Box(root, P(14.6f, 1.5f, 9.1f), V(1.6f, 0.5f, 2.0f), Shapes.Mat(Shapes.Hex("#3A3F45"), 0.35f), "Shell cabin");
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Shapes.Box(root, P(14.6f + e * 0.65f, 0.3f, 9.4f + f * 1.5f), V(0.2f, 0.6f, 0.2f), Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f), "Jack stand");
            yield return null;
            BlockRect(13.5f, 7.1f, 15.7f, 11.6f);
            yield return null;
            var hoist = Shapes.Mat(Shapes.Hex("#E2B33A"), 0.5f);
            Shapes.Box(root, P(3.2f, 1.4f, 9.8f), V(0.12f, 2.8f, 0.12f), hoist, "Hoist post");
            Shapes.Box(root, P(3.9f, 2.75f, 9.8f), V(1.5f, 0.12f, 0.12f), hoist, "Hoist arm");
            Shapes.Box(root, P(3.2f, 0.05f, 9.8f), V(1.2f, 0.1f, 0.9f), hoist, "Hoist foot");
            Shapes.Box(root, P(4.5f, 1.55f, 9.8f), V(0.7f, 0.6f, 0.55f), Shapes.Mat(Shapes.Hex("#5A5E62"), 0.7f), "Engine block");
            Shapes.Box(root, P(4.5f, 1.95f, 9.8f), V(0.5f, 0.2f, 0.4f), Shapes.Mat(Shapes.Hex("#B3261E"), 0.5f), "Valve cover");
            Grid.Block(HouseGrid.ToCell(P(3.2f, 0, 9.8f))); Grid.Block(HouseGrid.ToCell(P(4.5f, 0, 9.8f)));
            yield return null;
            // Shelves of parts on the back wall, a crate of catalytic converters, stacked wheels.
            for (int i = 0; i < 3; i++) Put(new[] { "bookcaseOpen", "bookcaseOpenLow" }, V(7.2f + i * 1.6f, 0, 11.6f), 180, V(1.5f, 2.0f, 0.5f));
            yield return null;
            Block(V(8.8f, 0, 11.6f), 0, V(4.8f, 1, 0.6f));
            yield return null;
            var crate = Shapes.Mat(Shapes.Hex("#8A6A44"), 0.3f);
            Shapes.Box(root, P(16.6f, 0.4f, 2.0f), V(1.4f, 0.8f, 1.0f), crate, "Crate");
            for (int i = 0; i < 6; i++) Shapes.Cylinder(root, P(16.1f + i % 3 * 0.45f, 0.86f, 1.75f + i / 3 * 0.5f), V(0.13f, 0.12f, 0.2f), Shapes.Mat(Shapes.Hex("#B8BEC4"), 0.85f), "Catalytic converter");
            yield return null;
            BlockRect(15.8f, 1.4f, 17.4f, 2.6f);
            yield return null;
            for (int i = 0; i < 8; i++) Model(new[] { "wheel-dark", "debris-tire" }, V(1.0f + i / 4 * 0.8f, 0.0f + i % 4 * 0.24f, 6.4f), 0, V(0.7f, 0.25f, 0.7f), false);
            yield return null;
            BlockRect(0.5f, 5.9f, 2.2f, 6.9f);
            yield return null;
            // A guy with a grinder, sparks flying.
            Stander("grinder", "Casual3_Male", seed + 5, V(13.4f, 0, 9.4f), 90, PocketPet.Gesture.Kind.Repair, P(13.8f, 1.0f, 9.4f));
            yield return null;
            var spark = Shapes.Glow(Shapes.Hex("#FFB347"));
            for (int i = 0; i < 9; i++) Shapes.Ball(root, P(13.85f - i * 0.06f, 1.0f + Mathf.Sin(i) * 0.12f, 9.4f - 0.15f + i * 0.04f), 0.025f, spark, "Spark");
            yield return null;
            var floor = Group("Chop floor", V(9.4f, 0, 6.2f));
            Station(floor, "chop", "The car", V(9.4f, 0, 3.6f), 0);
        }

        IEnumerator MotelRoomSteps(string name, string color, int seed)
        {
            int t = MotelTier;
            Shell(t == 2 ? "marble" : t == 1 ? "planks" : "carpet", t == 2 ? "#E8E2D6" : t == 1 ? "#A98360" : "#5C5344", null, t == 2 ? "#F6F2EA" : t == 1 ? "#EAE3D4" : "#C9B996", t == 2 ? "#C9A24A" : "#6E8C8C", null, color, 0.8f, false);
            yield return null;
            // The office on the left: the desk with its bell, the key board, a rack of brochures.
            var front = Group("Front desk", V(4.6f, 0, 5.4f));
            Put(new[] { "kitchenBar", "desk" }, V(4.6f, 0, 5.4f), 180, V(2.6f, 1.05f, 0.7f));
            yield return null;
            BlockRect(3.2f, 5.0f, 6.0f, 5.8f);
            yield return null;
            Shapes.Ball(root, P(4.0f, 1.1f, 5.3f), 0.06f, Shapes.Mat(Shapes.Hex("#C9A24A"), 0.9f), "Bell");
            Station(front, "buy", "Front desk", V(4.6f, 0, 4.3f), 0);
            yield return null;
            Stander("clerk", t == 0 ? "OldClassy_Male" : "Suit_Female", seed + 1, V(4.6f, 0, 6.2f), 180, t == 0 ? PocketPet.Gesture.Kind.Rest : PocketPet.Gesture.Kind.Type, P(4.6f, 1.08f, 5.4f));
            yield return null;
            var board = Shapes.Mat(Shapes.Hex(t == 2 ? "#1E2A3A" : "#6E5232"), 0.4f);
            Shapes.Box(root, P(4.6f, 1.9f, 6.95f), V(1.6f, 1.0f, 0.05f), board, "Key board");
            for (int i = 0; i < 12; i++) Shapes.Box(root, P(4.0f + i % 6 * 0.24f, 2.2f - i / 6 * 0.4f, 6.91f), V(0.06f, 0.18f, 0.02f), Shapes.Mat(Shapes.Hex("#C9A24A"), 0.8f), "Key");
            yield return null;
            Shapes.Box(root, P(2.0f, 1.0f, 11.3f), V(1.2f, 2.0f, 0.7f), Shapes.Mat(Shapes.Hex(t == 0 ? "#A8322C" : "#2F6A72"), 0.45f), "Vending machine");
            Shapes.Box(root, P(2.0f, 1.4f, 10.94f), V(0.9f, 1.0f, 0.02f), Shapes.Glow(Shapes.Hex("#F2EDE2")), "Vending glass");
            BlockRect(1.4f, 10.9f, 2.6f, 11.7f);
            yield return null;
            if (t == 2)
            {
                // The hotel lobby: a chandelier, plants, a lounge sofa and art.
                Put(new[] { "loungeSofa" }, V(2.4f, 0, 8.4f), 90, V(2.0f, 0.8f, 0.9f));
                Put(new[] { "pottedPlant" }, V(6.6f, 0, 11.4f), 0, V(0.6f, 1.4f, 0.6f), false);
                Put(new[] { "pottedPlant" }, V(0.6f, 0, 0.6f), 0, V(0.6f, 1.4f, 0.6f), false);
                for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; Shapes.Ball(root, P(4.0f + Mathf.Cos(a) * 0.5f, 3.4f, 8.8f + Mathf.Sin(a) * 0.5f), 0.06f, Shapes.Glow(Shapes.Hex("#FFF1D0")), "Chandelier"); }
                Shapes.Box(root, P(0.05f, 1.8f, 8.4f), V(0.05f, 1.2f, 1.8f), Shapes.Glow(Shapes.Hex("#2D6CDF") * 0.7f), "Painting");
            }
            else Put(new[] { "chair", "chairCushion" }, V(1.2f, 0, 8.4f), 90, V(0.6f, 0.9f, 0.6f));
            yield return null;
            // A wall between the office and room 101, with a door.
            var wall = Shapes.Mat(Shapes.Hex(t == 2 ? "#F6F2EA" : t == 1 ? "#EAE3D4" : "#BFAF8C"), 0.2f);
            Shapes.Box(root, P(8.2f, 1.5f, 3.6f), V(0.14f, 3.0f, 7.2f), wall, "Room wall");
            Shapes.Box(root, P(8.2f, 1.5f, 10.9f), V(0.14f, 3.0f, 2.2f), wall, "Room wall");
            BlockRect(8.1f, 0, 8.3f, 7.2f); BlockRect(8.1f, 9.8f, 8.3f, 12);
            yield return null;
            // Room 101: two beds (or one big one), the TV on a dresser, the AC under the window.
            if (t == 2)
            {
                Put(new[] { "bedDouble" }, V(13.2f, 0, 9.6f), 180, V(2.2f, 0.9f, 2.4f));
                Rug(V(13.2f, 0.012f, 7.4f), V(3.6f, 0.01f, 2.6f), "#C9A24A");
            }
            else
            {
                foreach (float x in new[] { 11.2f, 14.6f }) Put(new[] { "bedSingle", "bedDouble" }, V(x, 0, 9.8f), 180, V(1.6f, 0.75f, 2.2f));
                if (t == 0) Shapes.Box(root, P(14.6f, 0.62f, 9.4f), V(1.0f, 0.02f, 0.6f), Shapes.Mat(Shapes.Hex("#8E7A5A"), 0.1f), "Stain");
            }
            yield return null;
            Put(new[] { "sideTable", "nightstand" }, V(12.9f, 0, 11.4f), 180, V(0.5f, 0.55f, 0.45f), false);
            yield return null;
            Put(new[] { "lampSquareTable" }, V(12.9f, 0.55f, 11.4f), 0, V(0.3f, 0.5f, 0.3f), false);
            yield return null;
            Put(new[] { "dresser", "cabinetTelevision" }, V(13.0f, 0, 3.2f), 0, V(1.8f, 0.8f, 0.5f));
            yield return null;
            Put(new[] { "televisionModern", "televisionVintage" }, V(13.0f, 0.8f, 3.2f), 0, V(1.0f, 0.6f, 0.15f), false);
            yield return null;
            BlockRect(12.0f, 2.8f, 14.0f, 3.6f);
            yield return null;
            Shapes.Box(root, P(17.85f, 0.5f, 6.4f), V(0.3f, 0.6f, 1.0f), Shapes.Mat(Shapes.Hex("#CFC8B8"), 0.3f), "AC unit");
            float bx = t == 2 ? 13.2f : 11.2f;   // the big bed, or the clean one of the two
            var bed = Group("Bed", V(bx, 0, 9.8f));
            var bt = Station(bed, "bed", "The bed", V(bx, 0, 7.6f), 0);
            bt.Seat = P(bx, 0, 9.6f); bt.SeatYaw = 180; bt.SeatHeight = 0.6f;
            Station(Group("TV", V(13.0f, 0, 3.2f)), "tv", "The TV", V(13.0f, 0, 5.0f), 180);
            yield return null;
            var ice = Group("Ice machine", V(7.2f, 0, 11.4f));
            Shapes.Box(root, P(7.2f, 0.75f, 11.4f), V(0.9f, 1.5f, 0.7f), Shapes.Mat(Shapes.Hex("#D8DEDF"), 0.45f), "Ice machine");
            BlockRect(6.7f, 11.0f, 7.7f, 11.8f);
            yield return null;
            Station(ice, "ice", "Ice machine", V(7.2f, 0, 10.5f), 0);
            yield return null;
            Station(Group("Cleaning cart", V(9.6f, 0, 1.4f)), "work", "Housekeeping cart", V(9.6f, 0, 2.4f), 180);
            yield return null;
            Shapes.Box(root, P(9.6f, 0.55f, 1.0f), V(0.6f, 1.1f, 1.0f), Shapes.Mat(Shapes.Hex("#E9E6DE"), 0.4f), "Cart");
            BizBoss("OldClassy_Male", V(6.6f, 0, 3.4f), 230, PocketPet.Gesture.Kind.Talk);
            yield return null;
            // The owner's own desk, against the left wall beside the front desk.
            var g = Group("CEO desk", V(1.5f, 0, 6.3f));
            Put(new[] { "desk" }, V(1.5f, 0, 6.3f), 0, V(1.6f, 0.8f, 0.75f));
            Put(new[] { "chairDesk" }, V(1.4f, 0, 6.95f), 180, V(0.55f, 1.0f, 0.55f), false);
            yield return null;
            Put(new[] { "laptop" }, V(1.5f, 0.78f, 6.25f), 0, V(0.4f, 0.25f, 0.3f), false);
            Put(new[] { "lampSquareTable" }, V(2.1f, 0.78f, 6.3f), 0, V(0.28f, 0.45f, 0.28f), false);
            yield return null;
            Station(g, "ceo", "The office", V(1.5f, 0, 5.2f), 0);
        }
    }
}
