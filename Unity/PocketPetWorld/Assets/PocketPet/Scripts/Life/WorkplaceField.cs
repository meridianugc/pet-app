using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside Eastgate Field, at each stage: the pilots' office in the hangar (a counter, the
    /// radio desk, a wall chart, a couch and the coffee pot), Eastgate Regional's small terminal
    /// (one check-in counter, a security arch, rows of seats, a departures board, big windows on
    /// the apron) and Eastgate International's hall (airline check-in islands, a two-storey
    /// departures wall, a café, a shop, the security lanes and the way to the gates).
    public partial class Workplace
    {
        /// The stage the field's room is built for: 0/1 airstrip office, 2 regional, 3 international.
        public static int FieldTier;
        public static Vector2 FieldRoomSize => FieldTier >= 3 ? new Vector2(28, 20) : FieldTier == 2 ? new Vector2(22, 14) : new Vector2(16, 11);

        static Town.RoomLook FieldLook(string accent) => FieldTier switch
        {
            >= 3 => new Town.RoomLook { Floor = "terrazzo", FloorHex = "#E4E1DA", Wall = "plaster", WallHex = "#F4F5F6", Back = "glass", BackHex = "#9FC3D9", Dado = "panel", DadoHex = "#C9CED3", DadoH = 1.0f, Trim = "#12315E", Frame = "#2E3640", Ceil = "slats", CeilHex = "#E9DCC6", H = 7.0f, Lamp = "pendant", LampHex = "#2E3640", Light = "#F4F8FF", Power = 2.1f, Decor = Furnish("#B8A58A", "#12315E", accent, "#F4F5F6", "#2D6CDF", "#C9CED3", false, 1) },
            2 => new Town.RoomLook { Floor = "tile", FloorHex = "#CFCBC2", Wall = "plaster", WallHex = "#EEF0F2", Back = "glass", BackHex = "#9FC3D9", Dado = "panel", DadoHex = "#1F4E8C", DadoH = 0.9f, Trim = "#1F4E8C", Frame = "#2E3640", Ceil = "plaster", CeilHex = "#F4F5F6", H = 4.6f, Lamp = "panel", LampHex = "#DADDE0", Light = "#F2F6FF", Power = 1.7f, Decor = Furnish("#8A6B4A", "#1F4E8C", accent, "#EEF0F2", "#2D6CDF", "#B8BEC4", false, 1) },
            _ => new Town.RoomLook { Floor = "planks", FloorHex = "#8E6E4E", Wall = "boards", WallHex = "#C9B48E", Dado = "panel", DadoHex = "#5A4632", DadoH = 1.0f, Trim = "#2D6CDF", Frame = "#3A3D40", Ceil = "truss", CeilHex = "#BFC3C6", H = 4.0f, Lamp = "bay", LampHex = "#3B4046", Light = "#FFF0D8", Power = 1.4f, Decor = Furnish("#6E5232", "#2D6CDF", accent, "#E8DCC4", "#B3322A", "#3C6B49", false, 1) },
        };

        IEnumerator FieldRoomSteps(string name, string color, int seed)
        {
            int t = FieldTier;
            if (t >= 3) { for (var part = FieldHallSteps(color, seed); part.MoveNext();) yield return null; yield break; }
            if (t == 2) { for (var part = FieldTerminalSteps(color, seed); part.MoveNext();) yield return null; yield break; }
            Shell("planks", "#8E6E4E", "#7A5E42", "#C9B48E", "#2D6CDF", null, color, 0.7f, false);
            yield return null;
            // The counter, with the sign-in book and a bell, and Hank behind it.
            var counter = Group("Counter", V(5.0f, 0, 5.0f));
            Put(new[] { "kitchenBar", "desk" }, V(5.0f, 0, 5.0f), 180, V(3.0f, 1.05f, 0.7f));
            yield return null;
            BlockRect(3.4f, 4.6f, 6.6f, 5.4f);
            yield return null;
            Shapes.Box(root, P(4.4f, 1.08f, 4.95f), V(0.5f, 0.04f, 0.36f), Shapes.Mat(Shapes.Hex("#8E2F2A"), 0.3f), "Sign-in book");
            Station(counter, "buy", "The counter", V(5.0f, 0, 3.9f), 0);
            yield return null;
            Stander("desk", "Worker_Male", seed + 1, V(5.0f, 0, 5.9f), 180, Gesture.Kind.Type, P(5.0f, 1.08f, 5.0f));
            yield return null;
            // A wall chart of the area, a radio desk and a window on the strip.
            Shapes.Box(root, P(10.5f, 1.9f, 10.9f), V(3.2f, 1.8f, 0.04f), Shapes.Mat(Shapes.Hex("#D8E4C8"), 0.2f), "Sectional chart");
            for (int i = 0; i < 6; i++) Shapes.Box(root, P(9.3f + i * 0.5f, 1.4f + (i % 3) * 0.5f, 10.86f), V(0.24f, 0.24f, 0.01f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#2D6CDF" : "#B3322A"), 0.3f), "Chart mark");
            yield return null;
            var radio = Group("Radio desk", V(12.6f, 0, 9.6f));
            Put(new[] { "desk" }, V(12.6f, 0, 9.6f), 180, V(1.8f, 0.76f, 0.8f));
            yield return null;
            Put(new[] { "computerScreen" }, V(12.4f, 0.76f, 9.8f), 180, V(0.6f, 0.4f, 0.2f), false);
            yield return null;
            Shapes.Box(root, P(13.1f, 0.9f, 9.8f), V(0.5f, 0.24f, 0.3f), Shapes.Mat(Shapes.Hex("#2E3338"), 0.5f), "Radio");
            Shapes.Ball(root, P(13.3f, 1.05f, 9.66f), 0.025f, Shapes.Glow(Shapes.Hex("#3DDC97")), "Radio light");
            Put(new[] { "chairDesk" }, V(12.6f, 0, 8.8f), 0, V(0.55f, 0.9f, 0.55f));
            yield return null;
            Station(radio, "ops", "Flight ops", V(12.6f, 0, 8.4f), 0);
            yield return null;
            Shapes.Box(root, P(15.9f, 1.8f, 6.0f), V(0.04f, 1.4f, 4.6f), Shapes.Glow(Shapes.Hex("#CFE6F5") * 0.8f), "Window on the strip");
            // The pilots' corner: a couch, a coffee pot, a propeller on the wall.
            Put(new[] { "loungeSofa" }, V(2.2f, 0, 9.0f), 90, V(2.0f, 0.8f, 0.9f));
            yield return null;
            Put(new[] { "tableCoffee" }, V(3.6f, 0, 9.0f), 90, V(1.0f, 0.4f, 0.6f), false);
            yield return null;
            Put(new[] { "kitchenCoffeeMachine" }, V(7.6f, 0.95f, 10.6f), 180, V(0.4f, 0.4f, 0.3f), false);
            yield return null;
            Put(new[] { "kitchenCabinet" }, V(7.6f, 0, 10.6f), 180, V(1.2f, 0.95f, 0.6f));
            yield return null;
            var prop = Shapes.Box(root, P(4.0f, 2.6f, 10.92f), V(2.4f, 0.22f, 0.04f), Shapes.Mat(Shapes.Hex("#8A6440"), 0.5f), "Old propeller");
            prop.transform.localRotation = Quaternion.Euler(0, 0, 18);
            Station(Group("Couch", V(2.2f, 0, 9.0f)), "seat", "The couch", V(3.0f, 0, 9.0f), 270);
            yield return null;
            Station(Group("Work", V(9.6f, 0, 4.0f)), "work", "The hangar floor", V(9.6f, 0, 3.6f), 0);
            yield return null;
            Shapes.Box(root, P(14.4f, 0.8f, 3.0f), V(0.9f, 1.6f, 0.9f), Shapes.Mat(Shapes.Hex("#B3322A"), 0.45f), "Fuel cart");
            BlockRect(13.9f, 2.5f, 14.9f, 3.5f);
            yield return null;
            BizBoss("Worker_Male", V(8.6f, 0, 7.6f), 200, Gesture.Kind.Clipboard);
            yield return null;
            Put(new[] { "desk" }, V(14.4f, 0, 6.6f), 270, V(1.6f, 0.76f, 0.8f));
            yield return null;
            Station(Group("Office", V(14.4f, 0, 6.6f)), "ceo", "Your desk", V(13.5f, 0, 6.6f), 90);
        }

        IEnumerator FieldTerminalSteps(string color, int seed)
        {
            Shell("tile", "#CFCBC2", "#BDB8AE", "#EEF0F2", "#1F4E8C", null, color, 0.9f, false);
            yield return null;
            var navy = Shapes.Mat(Shapes.Hex("#1F4E8C"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#B8BEC4"), 0.8f);
            // Check-in: one long counter with two agents and the bag belt behind.
            var desk = Group("Check-in", V(6.0f, 0, 5.2f));
            for (int i = 0; i < 3; i++) Put(new[] { "kitchenBar", "desk" }, V(4.6f + i * 1.4f, 0, 5.2f), 180, V(1.4f, 1.05f, 0.7f));
            yield return null;
            BlockRect(3.8f, 4.8f, 8.4f, 5.6f);
            yield return null;
            Shapes.Box(root, P(6.0f, 0.4f, 6.4f), V(5.2f, 0.12f, 0.8f), Shapes.Mat(Shapes.Hex("#2E3338"), 0.6f), "Bag belt");
            Town.Sign(P(6.0f, 2.7f, 6.9f), 180, "EASTGATE REGIONAL  ·  CHECK-IN", "#1F4E8C", 5.4f, 0.5f, root);
            yield return null;
            Station(desk, "buy", "Check-in", V(6.0f, 0, 4.1f), 0);
            yield return null;
            Stander("agent1", "Suit_Female", seed + 1, V(5.0f, 0, 5.9f), 180, Gesture.Kind.Type, P(5.0f, 1.08f, 5.2f));
            yield return null;
            Stander("agent2", "Suit_Male", seed + 2, V(7.2f, 0, 5.9f), 180, Gesture.Kind.Type, P(7.2f, 1.08f, 5.2f));
            yield return null;
            // Security: an arch and a belt.
            foreach (int e in new[] { -1, 1 }) Shapes.Box(root, P(11.8f + e * 0.55f, 1.1f, 6.6f), V(0.14f, 2.2f, 0.5f), steel, "Arch side");
            yield return null;
            Shapes.Box(root, P(11.8f, 2.25f, 6.6f), V(1.24f, 0.14f, 0.5f), steel, "Arch top");
            Shapes.Box(root, P(13.6f, 0.45f, 6.6f), V(2.4f, 0.9f, 0.7f), Shapes.Mat(Shapes.Hex("#DADDE0"), 0.5f), "X-ray belt");
            BlockRect(12.4f, 6.2f, 14.8f, 7.0f);
            yield return null;
            Stander("tsa", "Worker_Female", seed + 3, V(12.9f, 0, 7.6f), 200, Gesture.Kind.Clipboard);
            yield return null;
            // Seats facing the windows on the apron, and the departures board.
            for (int r = 0; r < 2; r++) for (int i = 0; i < 5; i++) Put(new[] { "chairModernCushion", "chair" }, V(9.4f + i * 0.9f, 0, 10.0f + r * 1.5f), 0, V(0.6f, 0.85f, 0.6f), false);
            yield return null;
            BlockRect(9.0f, 9.7f, 13.6f, 11.8f);
            yield return null;
            Sitter("wait1", "Casual2_Female", seed + 4, V(10.3f, 0, 10.0f), 0, Gesture.Kind.Text);
            yield return null;
            Sitter("wait2", "OldClassy_Male", seed + 5, V(12.1f, 0, 11.5f), 0);
            yield return null;
            Station(Group("Seats", V(11.2f, 0, 10.0f)), "seat", "The gate seats", V(11.2f, 0, 9.4f), 0);
            yield return null;
            Shapes.Box(root, P(17.5f, 2.6f, 13.9f), V(3.6f, 1.6f, 0.08f), Shapes.Mat(Shapes.Hex("#14181E"), 0.6f), "Departures board");
            for (int i = 0; i < 5; i++) Shapes.Box(root, P(17.5f, 3.1f - i * 0.26f, 13.84f), V(3.2f, 0.16f, 0.01f), Shapes.Glow(Shapes.Hex(i == 0 ? "#FFD23F" : "#E8F0FF") * 0.8f), "Flight line");
            yield return null;
            Station(Group("Board", V(17.5f, 0, 13.0f)), "board", "Departures", V(17.5f, 0, 12.4f), 0);
            yield return null;
            // Flight ops behind a glass door, and your office.
            var ops = Group("Ops", V(19.4f, 0, 5.0f));
            Put(new[] { "desk" }, V(19.4f, 0, 5.0f), 180, V(1.8f, 0.76f, 0.8f));
            yield return null;
            Put(new[] { "computerScreen" }, V(19.0f, 0.76f, 5.2f), 180, V(0.6f, 0.4f, 0.2f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(19.8f, 0.76f, 5.2f), 180, V(0.6f, 0.4f, 0.2f), false);
            yield return null;
            Put(new[] { "chairDesk" }, V(19.4f, 0, 4.2f), 0, V(0.55f, 0.9f, 0.55f));
            yield return null;
            Station(ops, "ops", "Flight ops", V(19.4f, 0, 3.8f), 0);
            yield return null;
            Stander("dispatch", "Worker_Male", seed + 6, V(20.6f, 0, 4.4f), 270, Gesture.Kind.Call);
            yield return null;
            Put(new[] { "desk" }, V(20.6f, 0, 9.0f), 270, V(1.6f, 0.76f, 0.8f));
            yield return null;
            Station(Group("Office", V(20.6f, 0, 9.0f)), "ceo", "Your desk", V(19.7f, 0, 9.0f), 90);
            yield return null;
            Station(Group("Work", V(15.0f, 0, 3.0f)), "work", "The ramp", V(15.0f, 0, 2.6f), 0);
            yield return null;
            Put(new[] { "pottedPlant" }, V(1.0f, 0, 12.8f), 0, V(0.6f, 1.4f, 0.6f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(8.6f, 0, 12.8f), 0, V(0.6f, 1.4f, 0.6f), false);
            yield return null;
            BizBoss("Suit_Male", V(3.2f, 0, 8.4f), 120, Gesture.Kind.Clipboard);
        }

        IEnumerator FieldHallSteps(string color, int seed)
        {
            Shell("terrazzo", "#E4E1DA", "#D6D2C8", "#F4F5F6", "#12315E", null, color, 0.95f, false);
            yield return null;
            var navy = Shapes.Mat(Shapes.Hex("#12315E"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#C9CED3"), 0.85f); var wood = Shapes.Mat(Shapes.Hex("#B8A58A"), 0.4f);
            string[] airlines = { "EASTGATE AIR", "MAPLE AIR", "NORDVIND", "SKYLINE", "AURELIA" };
            string[] colors = { "#12315E", "#C8372D", "#1D3F8A", "#5E3FA8", "#0F6E66" };
            // Check-in islands, each with an airline's lit fascia, agents and a bag belt.
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                float x = 5.0f + i * 6.4f;
                var isl = Group("Island " + i, V(x, 0, 7.0f));
                Shapes.Box(isl.transform, P(x, 0.52f, 7.0f), V(4.6f, 1.05f, 0.9f), wood, "Island desk");
                Shapes.Box(isl.transform, P(x, 0.35f, 7.9f), V(4.6f, 0.1f, 0.9f), Shapes.Mat(Shapes.Hex("#2E3338"), 0.6f), "Bag belt");
                Shapes.Box(isl.transform, P(x, 3.0f, 8.4f), V(4.8f, 0.9f, 0.2f), Shapes.Mat(Shapes.Hex(colors[i]), 0.4f), "Fascia");
                Town.Sign(P(x, 3.0f, 8.28f), 180, airlines[i], colors[i], 4.4f, 0.6f, root);
                Town.Sign(P(x, 3.0f, 8.52f), 0, airlines[i], colors[i], 4.4f, 0.6f, root);
                BlockRect(x - 2.4f, 6.5f, x + 2.4f, 8.4f);
                Stander("agent" + i, i % 2 == 0 ? "Suit_Female" : "Suit_Male", seed + 1 + i, V(x - 0.8f, 0, 7.6f), 180, Gesture.Kind.Type, P(x - 0.8f, 1.08f, 7.0f));
                if (i == 0) Station(isl, "buy", "Check-in", V(x, 0, 5.9f), 0);
                Stander("pax" + i, new[] { "Casual_Male", "Casual2_Female", "OldClassy_Female" }[i], seed + 4 + i, V(x + 0.9f, 0, 5.8f), 0, Gesture.Kind.Rest);
            }
            yield return null;
            // The departures wall: two storeys of glowing flight lines.
            Shapes.Box(root, P(14.0f, 4.6f, 19.9f), V(9.0f, 3.2f, 0.1f), Shapes.Mat(Shapes.Hex("#0E1218"), 0.6f), "Departures wall");
            string[] dest = { "PINECREST", "PALM SHORES", "SILVER BAY", "AURELIA", "NORRHAMN", "MAPLE CITY", "CLIFFSIDE", "SKYLINE" };
            for (int i = 0; i < 8; i++)
            {
                yield return null;
                Shapes.Box(root, P(12.0f, 5.8f - i * 0.36f, 19.84f), V(4.6f, 0.22f, 0.01f), Shapes.Glow(Shapes.Hex("#E8F0FF") * 0.75f), "Flight line");
                Shapes.Box(root, P(16.9f, 5.8f - i * 0.36f, 19.84f), V(1.8f, 0.22f, 0.01f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#3DDC97" : i % 3 == 1 ? "#FFD23F" : "#E8F0FF") * 0.8f), "Status");
            }
            yield return null;
            Town.Sign(P(14.0f, 6.6f, 19.8f), 180, "DEPARTURES", "#12315E", 4.0f, 0.5f, root);
            yield return null;
            Station(Group("Board", V(14.0f, 0, 18.0f)), "board", "Departures", V(14.0f, 0, 17.2f), 0);
            yield return null;
            // Security lanes on the right, toward the gates.
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                float z = 12.4f + i * 2.4f;
                foreach (int e in new[] { -1, 1 }) Shapes.Box(root, P(21.0f, 1.1f, z + e * 0.55f), V(0.5f, 2.2f, 0.14f), steel, "Arch side");
                Shapes.Box(root, P(21.0f, 2.25f, z), V(0.5f, 0.14f, 1.24f), steel, "Arch top");
                Shapes.Box(root, P(19.0f, 0.45f, z), V(2.6f, 0.9f, 0.7f), Shapes.Mat(Shapes.Hex("#DADDE0"), 0.5f), "X-ray belt");
            }
            yield return null;
            BlockRect(17.6f, 12.0f, 20.4f, 15.2f);
            yield return null;
            Stander("tsa", "Worker_Female", seed + 8, V(21.8f, 0, 13.6f), 270, Gesture.Kind.Clipboard);
            yield return null;
            Town.Sign(P(25.0f, 3.4f, 19.85f), 180, "GATES 1-7  ·  CARGO", "#12315E", 4.6f, 0.5f, root);
            yield return null;
            // A café with tall tables, and a shop.
            for (int i = 0; i < 3; i++) Put(new[] { "kitchenBar" }, V(3.0f + i * 1.0f, 0, 17.6f), 180, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "kitchenCoffeeMachine" }, V(3.6f, 1.05f, 17.7f), 180, V(0.4f, 0.4f, 0.3f), false);
            yield return null;
            Stander("barista", "Worker_Female", seed + 9, V(4.0f, 0, 18.6f), 180, Gesture.Kind.Pour, P(4.0f, 1.08f, 17.6f));
            yield return null;
            BlockRect(2.4f, 17.2f, 5.6f, 18.0f);
            yield return null;
            for (int i = 0; i < 3; i++) { Put(new[] { "tableRound" }, V(2.6f + i * 1.8f, 0, 14.6f), 0, V(0.8f, 1.05f, 0.8f)); }
            yield return null;
            Sitter("cafe1", "Suit_Male", seed + 10, V(2.6f, 0, 13.9f), 0, Gesture.Kind.Text);
            yield return null;
            Station(Group("Cafe", V(4.0f, 0, 17.6f)), "seat", "Sky Café", V(4.0f, 0, 16.4f), 0);
            yield return null;
            Shapes.Box(root, P(9.4f, 1.6f, 19.6f), V(3.6f, 3.2f, 0.6f), Shapes.Mat(Shapes.Hex("#F4F5F6"), 0.3f), "Shop front");
            Town.Sign(P(9.4f, 3.4f, 19.25f), 180, "TRAVEL GOODS", "#2D6CDF", 3.0f, 0.42f, root);
            yield return null;
            // Flight ops and your office along the front right.
            var ops = Group("Ops", V(24.6f, 0, 3.4f));
            Put(new[] { "desk" }, V(24.6f, 0, 3.4f), 180, V(1.8f, 0.76f, 0.8f));
            yield return null;
            Put(new[] { "computerScreen" }, V(24.2f, 0.76f, 3.6f), 180, V(0.6f, 0.4f, 0.2f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(25.0f, 0.76f, 3.6f), 180, V(0.6f, 0.4f, 0.2f), false);
            yield return null;
            Station(ops, "ops", "Flight ops", V(24.6f, 0, 2.4f), 0);
            yield return null;
            Put(new[] { "desk" }, V(26.8f, 0, 8.0f), 270, V(1.6f, 0.76f, 0.8f));
            yield return null;
            Station(Group("Office", V(26.8f, 0, 8.0f)), "ceo", "Your desk", V(25.9f, 0, 8.0f), 90);
            yield return null;
            Station(Group("Work", V(14.0f, 0, 3.0f)), "work", "The terminal floor", V(14.0f, 0, 2.6f), 0);
            yield return null;
            foreach (var x in new[] { 1.0f, 11.6f, 16.4f, 27.0f }) Put(new[] { "pottedPlant" }, V(x, 0, x < 20 ? 11.0f : 18.6f), 0, V(0.7f, 1.6f, 0.7f), false);
            yield return null;
            BizBoss("Suit_Female", V(8.0f, 0, 3.4f), 90, Gesture.Kind.Clipboard);
            yield return null;
            Stander("walk1", "Casual3_Male", seed + 11, V(16.0f, 0, 10.0f), 90, Gesture.Kind.Call);
        }
    }
}
