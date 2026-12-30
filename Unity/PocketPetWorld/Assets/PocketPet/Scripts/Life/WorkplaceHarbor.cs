using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Harbor part 2 rooms: Bayside Yachts (a brokerage with scale models in glass, a sea view and
    /// the sales desk), Harbor Fish Co. (an iced fish case, a lobster tank, fryers and picnic tables),
    /// Reel Deal Charters (trophy fish, rods, the booking desk) and the saloon of your own yacht
    /// (the helm, a galley, a settee, a bar and the stateroom bed).
    public partial class Workplace
    {
        static Town.RoomLook YachtsLook(string accent) => new Town.RoomLook
        {
            Floor = "planks", FloorHex = "#8E6440", Wall = "plaster", WallHex = "#F3F0E9", Back = "boards", BackHex = "#3A2A20",
            Dado = "panel", DadoHex = "#1F3A5F", DadoH = 0.9f, Trim = "#F6F3EC", Frame = "#1F3A5F", Ceil = "plaster", CeilHex = "#F7F5EF", Lamp = "globe", LampHex = "#B8924A", Light = "#FFF0DA", View = "sea",
            Decor = Furnish("#6B4A33", "#1F3A5F", accent, "#F2EFE8", "#E9E2D2", "#B8924A", false, 1),
        };

        static Town.RoomLook SeafoodLook(string accent) => new Town.RoomLook
        {
            Floor = "tile", FloorHex = "#C9C4B8", Wall = "boards", WallHex = "#E9E4D8", Back = "boards", BackHex = "#B8564A",
            Dado = "boards", DadoHex = "#2F5F8A", DadoH = 1.0f, Trim = "#F2EEE2", Frame = "#1F3A5F", Ceil = "beams", CeilHex = "#EFE9DC", H = 4.0f, Lamp = "dome", LampHex = "#1F3A5F", Light = "#FFE8C8", View = "sea",
            Decor = Furnish("#8A6242", "#2F5F8A", accent, "#EDEAE2", "#B8564A", "#2B3034", true, 2, "#E9E4D8", "#B8564A", "#2F5F8A", "#F2C14E"),
        };

        static Town.RoomLook CharterLook(string accent) => new Town.RoomLook
        {
            Floor = "planks", FloorHex = "#7A5C42", Wall = "boards", WallHex = "#DDE4E2", Back = "boards", BackHex = "#2F4A5F",
            Dado = "boards", DadoHex = "#6E563E", DadoH = 1.05f, Trim = "#F2EEE2", Frame = "#2F4A5F", Ceil = "beams", CeilHex = "#E9E4D8", Lamp = "lantern", LampHex = "#2B3034", Light = "#FFE2B8", View = "sea",
            Decor = Furnish("#6E563E", "#2F4A5F", accent, "#E9E4D8", "#3F7A6C", "#2B3034", false, 0, "#3F7A6C", "#E8642E", "#F2C14E", "#2F5F8A"),
        };

        static Town.RoomLook CabinLook(string accent) => new Town.RoomLook
        {
            Floor = "planks", FloorHex = "#A0703F", FloorZoom = 0.7f, Wall = "plaster", WallHex = "#F4F1EA", Back = "boards", BackHex = "#6B4A33",
            Dado = "panel", DadoHex = "#7A5232", DadoH = 0.85f, Trim = "#F6F3EC", Frame = "#E9E4D8", Ceil = "plaster", CeilHex = "#FAF8F2", H = 2.6f, Lamp = "panel", Glow = "#FFF2DC", Light = "#FFE9CC", View = "sea",
            Decor = Furnish("#7A5232", "#F4F1EA", accent, "#E9E4D8", "#D9CBB0", "#B8924A", false, 1),
        };

        IEnumerator YachtsRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#8E6440", null, "#F3F0E9", color, name, color, 0.5f, false);
            yield return null;
            // Scale models in glass on three plinths down the middle, a big one by the window.
            float[] xs = { 4.6f, 9.0f, 13.4f };
            (int kind, float len, string hull, float scale)[] models = { (1, 12, "#F4F1EA", 0.085f), (0, 13, "#1F3A5F", 0.08f), (1, 14, "#E9E2D2", 0.1f) };
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Put(new[] { "glassCounter" }, V(xs[i], 0, 6.8f), 0, V(1.6f, 1.15f, 0.7f));
                var m = models[i];
                var y = Town.YachtModel(root, m.kind, m.len, m.hull, seed + i, m.scale);
                y.transform.position = P(xs[i], 0.62f, 6.8f); y.transform.rotation = Quaternion.Euler(0, 70 + i * 15, 0);
            }
            yield return null;
            var models3 = Group("Yacht models", V(9.0f, 0, 6.8f));
            Station(models3, "models", "Scale models", V(9.0f, 0, 5.7f), 0);
            yield return null;
            // The superyacht model on its own stand.
            Put(new[] { "column" }, V(15.8f, 0, 3.4f), 0, V(0.7f, 0.9f, 0.7f), false);
            yield return null;
            var big = Town.YachtModel(root, 1, 14, "#1E2A3A", seed + 7, 0.12f);
            yield return null;
            big.transform.position = P(15.8f, 0.92f, 3.4f); big.transform.rotation = Quaternion.Euler(0, 210, 0);
            // The sales desk, the broker and two leather chairs for buyers.
            Put(new[] { "desk" }, V(5.4f, 0, 10.2f), 180, V(1.8f, 0.78f, 0.85f));
            yield return null;
            Put(new[] { "laptop" }, V(5.0f, 0.78f, 10.35f), 0, V(0.4f, 0.25f, 0.3f), false);
            yield return null;
            Put(new[] { "chairDesk" }, V(5.4f, 0, 11.0f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            foreach (int e in new[] { -1, 1 }) Put(new[] { "loungeDesignChair" }, V(5.4f + e * 0.55f, 0, 9.0f), 0, V(0.78f, 0.88f, 0.78f), false);
            yield return null;
            var desk = Group("Sales desk", V(5.4f, 0, 10.2f));
            Station(desk, "yachts", "Sales desk", V(5.4f, 0, 8.3f), 0);
            yield return null;
            Sitter("broker", "Suit_Male", seed + 2, V(5.4f, 0, 11.0f), 180, PocketPet.Gesture.Kind.Type, P(5.2f, 0.82f, 10.3f));
            yield return null;
            // A lounge by the window with brochures and a bar cart.
            Rug(V(12.2f, 0.012f, 10.0f), V(4.4f, 0.01f, 2.6f), "#1F3A5F");
            yield return null;
            Put(new[] { "loungeSofa" }, V(12.2f, 0, 11.1f), 180, V(2.4f, 0.82f, 0.92f));
            yield return null;
            Put(new[] { "tableCoffeeGlass" }, V(12.2f, 0, 9.9f), 180, V(1.2f, 0.4f, 0.65f));
            yield return null;
            Put(new[] { "trophy" }, V(12.2f, 0.4f, 9.9f), 0, V(0.25f, 0.35f, 0.25f), false);
            yield return null;
            Put(new[] { "backBar" }, V(17.95f, 0, 9.6f), 270, V(2.2f, 2.0f, 0.4f), false);
            yield return null;
            Stander("buyer", "OldClassy_Male", seed + 3, V(9.0f, 0, 5.9f), 0, PocketPet.Gesture.Kind.Point, P(9.0f, 1.2f, 6.8f));
            yield return null;
            Stander("buyer2", "OldClassy_Female", seed + 4, V(13.9f, 0, 5.9f), 340, PocketPet.Gesture.Kind.Talk);
            yield return null;
            BizBoss("Suit_Female", V(2.0f, 0, 6.2f), 70, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            foreach (var at in new[] { V(0.8f, 0, 11.3f), V(17.2f, 0, 1.0f) }) Put(new[] { "pottedPlant" }, at, 0, V(0.6f, 1.6f, 0.6f), false);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator SeafoodRoomSteps(string name, string color, int seed)
        {
            Shell("tile", "#C9C4B8", null, "#E9E4D8", color, name, color, 0.6f, true);
            yield return null;
            // The fish case and the counter.
            Put(new[] { "fishCase" }, V(9.0f, 0, 7.4f), 0, V(4.2f, 1.25f, 0.95f));
            yield return null;
            var fish = Group("Fish case", V(9.0f, 0, 7.4f));
            Station(fish, "sell", "Fish case", V(9.0f, 0, 6.3f), 0);
            yield return null;
            for (float x = 12.2f; x <= 15.2f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.4f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(14.6f, 1.0f, 7.4f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            var counter = Group("Order counter", V(13.7f, 0, 7.4f));
            Station(counter, "buy", "Order counter", V(13.7f, 0, 6.3f), 0);
            yield return null;
            Station(Group("Kitchen", V(12.9f, 0, 11.4f)), "work", "The kitchen", V(13.8f, 0, 10.4f), 0);
            yield return null;
            // The kitchen line behind: fryers, a menu board, the lobster tank.
            foreach (var x in new[] { 12.4f, 13.4f }) Put(new[] { "fryer" }, V(x, 0, 11.4f), 180, V(0.9f, 1.0f, 0.75f));
            yield return null;
            Put(new[] { "kitchenCabinet" }, V(11.2f, 0, 11.4f), 180, V(1.2f, 0.9f, 0.65f));
            yield return null;
            Put(new[] { "menuBoard" }, V(9.0f, 2.2f, 11.95f), 180, V(3.0f, 1.1f, 0.06f), false);
            yield return null;
            Put(new[] { "lobsterTank" }, V(16.9f, 0, 7.4f), 270, V(1.6f, 1.5f, 0.75f));
            yield return null;
            Stander("cook", "Casual3_Male", seed, V(12.9f, 0, 10.6f), 180, PocketPet.Gesture.Kind.Pour, P(12.9f, 1.0f, 11.3f));
            yield return null;
            Stander("clerk", "Casual2_Female", seed + 1, V(13.9f, 0, 8.2f), 180, PocketPet.Gesture.Kind.Type, P(14.6f, 1.1f, 7.4f));
            yield return null;
            Stander("monger", "Casual_Male", seed + 2, V(9.0f, 0, 8.4f), 180, PocketPet.Gesture.Kind.Wipe, P(9.0f, 0.8f, 7.6f));
            yield return null;
            // Picnic tables for eating in.
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                float x = 3.2f + i * 3.0f;
                Put(new[] { "table" }, V(x, 0, 3.4f), 0, V(1.8f, 0.76f, 0.85f));
                foreach (int e in new[] { -1, 1 }) Put(new[] { "bench" }, V(x, 0, 3.4f + e * 0.75f), e < 0 ? 0 : 180, V(1.7f, 0.45f, 0.38f), false);
                Put(new[] { "plateStack" }, V(x - 0.3f, 0.77f, 3.4f), 0, V(0.28f, 0.1f, 0.28f), false);
            }
            yield return null;
            Sitter("diner1", "Casual2_Male", seed + 3, V(3.2f, 0, 2.65f), 0, PocketPet.Gesture.Kind.Sip, P(3.2f, 0.8f, 3.4f));
            yield return null;
            Sitter("diner2", "Casual3_Female", seed + 4, V(6.2f, 0, 4.15f), 180, PocketPet.Gesture.Kind.Talk);
            yield return null;
            Sitter("diner3", "OldClassy_Male", seed + 5, V(9.2f, 0, 2.65f), 0, PocketPet.Gesture.Kind.Sip, P(9.2f, 0.8f, 3.4f));
            yield return null;
            Put(new[] { "trophyFish" }, V(0.02f, 1.8f, 6.0f), 90, V(1.4f, 0.6f, 0.1f), false);
            yield return null;
            Put(new[] { "trophyFish" }, V(0.02f, 1.8f, 9.4f), 90, V(1.1f, 0.5f, 0.1f), false);
            yield return null;
            BizBoss("Casual_Male", V(16.6f, 0, 4.0f), 250, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator CharterRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#7A5C42", null, "#DDE4E2", color, name, color, 0.55f, false);
            yield return null;
            // Trophy fish all along the back wall, rods in a rack, a chart table.
            for (int i = 0; i < 4; i++) Put(new[] { "trophyFish" }, V(3.4f + i * 3.2f, 2.0f, 11.97f), 180, V(1.6f - (i % 2) * 0.3f, 0.6f, 0.1f), false);
            yield return null;
            var rod = Shapes.Mat(Shapes.Hex("#2A2D35"), 0.7f); var reel = Shapes.Mat(Shapes.Hex("#C9CED2"), 0.8f);
            for (int i = 0; i < 9; i++)
            {
                yield return null;
                var foot = P(0.25f, 0.05f, 6.1f + i * 0.42f);
                var r = Shapes.Cylinder(root, foot + V(0.12f, 1.2f, 0), V(0.025f, 1.2f, 0.025f), rod, "Rod");
                r.transform.localRotation = Quaternion.Euler(0, 0, -6);
                Shapes.Ball(root, foot + V(0.08f, 0.55f, 0), 0.07f, reel, "Reel");
            }
            yield return null;
            Put(new[] { "bench" }, V(0.4f, 0, 7.75f), 90, V(3.8f, 0.12f, 0.32f), false);
            yield return null;
            Put(new[] { "table" }, V(9.0f, 0, 6.6f), 0, V(2.0f, 0.82f, 1.1f));
            yield return null;
            Shapes.Box(root, P(9.0f, 0.83f, 6.6f), V(1.8f, 0.01f, 0.9f), Shapes.Mat(Shapes.Hex("#E8DCC0"), 0.2f), "Chart");
            Shapes.Box(root, P(8.7f, 0.835f, 6.5f), V(0.7f, 0.005f, 0.5f), Shapes.Mat(Shapes.Hex("#7FA8C4"), 0.2f), "Chart sea");
            // The booking desk and the captain.
            Put(new[] { "kitchenBar" }, V(14.0f, 0, 6.2f), 0, V(2.6f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "laptop" }, V(14.3f, 1.0f, 6.3f), 0, V(0.4f, 0.25f, 0.3f), false);
            yield return null;
            var desk = Group("Booking desk", V(14.0f, 0, 6.2f));
            Station(desk, "charter", "Booking desk", V(14.0f, 0, 5.1f), 0);
            yield return null;
            Stander("captain", "Casual3_Male", seed + 1, V(14.0f, 0, 7.0f), 180, PocketPet.Gesture.Kind.Point, P(13.6f, 1.1f, 6.2f));
            yield return null;
            // Coolers, life jackets and nets by the door.
            for (int i = 0; i < 4; i++) Shapes.RoundedBox(root, P(3.0f + i * 0.85f, 0.25f, 10.9f), V(0.75f, 0.5f, 0.45f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#F4F1EA" : "#2F6FB2"), 0.4f), "Cooler", false, 0.06f);
            yield return null;
            for (int i = 0; i < 5; i++) Shapes.RoundedBox(root, P(17.85f, 1.4f, 3.4f + i * 0.55f), V(0.12f, 0.6f, 0.45f), Shapes.Mat(Shapes.Hex("#E8642E"), 0.3f), "Life jacket", false, 0.05f);
            yield return null;
            Stander("client", "Casual_Male", seed + 2, V(9.6f, 0, 5.6f), 20, PocketPet.Gesture.Kind.Point, P(9.0f, 0.9f, 6.6f));
            yield return null;
            Stander("client2", "Casual2_Male", seed + 3, V(8.2f, 0, 5.7f), 350, PocketPet.Gesture.Kind.Arms);
            yield return null;
            BizBoss("Casual3_Male", V(16.8f, 0, 7.4f), 250, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        /// The saloon and stateroom of your yacht. Size scales with the yacht.
        IEnumerator YachtCabinSteps(string name, string color, int seed)
        {
            Shell("wood", "#A0703F", null, "#F4F1EA", color, null, color, 0.5f, false);
            yield return null;
            if (Exit != null) Exit.Title = "Step out onto the dock";
            // The helm at the front, port side.
            Put(new[] { "desk" }, V(4.0f, 0, 1.0f), 0, V(2.2f, 0.85f, 0.7f));
            yield return null;
            foreach (int e in new[] { -1, 1 }) Put(new[] { "computerScreen" }, V(4.0f + e * 0.55f, 0.85f, 0.9f), 180, V(0.5f, 0.4f, 0.12f), false);
            yield return null;
            var wheel = Shapes.Mat(Shapes.Hex("#5C3A22"), 0.6f);
            var hub = Shapes.Cylinder(root, P(4.0f, 1.05f, 1.15f), V(0.12f, 0.04f, 0.12f), Shapes.Mat(Shapes.Hex("#C9CED2"), 0.8f), "Wheel hub"); hub.transform.localRotation = Quaternion.Euler(70, 0, 0);
            for (int i = 0; i < 8; i++)
            {
                yield return null;
                float a = i * 45 * Mathf.Deg2Rad;
                var spoke = Shapes.Box(root, P(4.0f + Mathf.Cos(a) * 0.17f, 1.05f + Mathf.Sin(a) * 0.17f * 0.94f, 1.15f - Mathf.Sin(a) * 0.06f), V(0.03f, 0.03f, 0.34f), wheel, "Spoke");
                spoke.transform.localRotation = Quaternion.Euler(70, 0, 0) * Quaternion.Euler(0, 0, i * 45) * Quaternion.Euler(90, 0, 0);
            }
            yield return null;
            Put(new[] { "chairDesk" }, V(4.0f, 0, 1.9f), 0, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            var helm = Group("Helm", V(4.0f, 0, 1.0f));
            Station(helm, "helm", "The helm", V(4.0f, 0, 2.1f), 180);
            yield return null;
            // The saloon: an L-shaped settee, a table, the TV.
            Rug(V(8.4f, 0.012f, 6.2f), V(3.8f, 0.01f, 2.6f), "#E9E2D2");
            yield return null;
            Put(new[] { "loungeSofaCorner" }, V(8.4f, 0, 7.4f), 180, V(3.0f, 0.8f, 1.6f));
            yield return null;
            Put(new[] { "tableCoffee" }, V(8.4f, 0, 5.9f), 180, V(1.2f, 0.42f, 0.7f));
            yield return null;
            Put(new[] { "televisionModern" }, V(8.4f, 0, 3.9f), 0, V(1.4f, 0.9f, 0.2f), false);
            yield return null;
            Put(new[] { "cabinetTelevision" }, V(8.4f, 0, 3.6f), 0, V(1.8f, 0.5f, 0.45f), false);
            yield return null;
            var sofa = Group("Settee", V(8.4f, 0, 7.4f));
            Station(sofa, "sofa", "Settee", V(8.4f, 0, 6.8f), 180);
            yield return null;
            // The galley along the left wall, the dining table.
            Put(new[] { "kitchenFridgeSmall" }, V(0.4f, 0, 5.0f), 90, V(0.6f, 0.9f, 0.6f));
            yield return null;
            Put(new[] { "kitchenSink" }, V(0.4f, 0, 5.8f), 90, V(0.8f, 0.9f, 0.62f));
            yield return null;
            Put(new[] { "kitchenStove" }, V(0.4f, 0, 6.6f), 90, V(0.8f, 0.9f, 0.62f));
            yield return null;
            Put(new[] { "kitchenCabinet" }, V(0.4f, 0, 7.4f), 90, V(0.8f, 0.9f, 0.62f));
            yield return null;
            var galley = Group("Galley", V(0.4f, 0, 6.2f));
            Station(galley, "galley", "Galley", V(1.4f, 0, 6.2f), 270);
            yield return null;
            Put(new[] { "tableRound" }, V(3.4f, 0, 9.4f), 0, V(1.1f, 0.74f, 1.1f));
            yield return null;
            for (int i = 0; i < 3; i++) { float a = i * 120 + 30; var at = V(3.4f, 0, 9.4f) + Quaternion.Euler(0, a, 0) * V(0, 0, 0.8f); Put(new[] { "chairCushion" }, at, a + 180, V(0.48f, 0.88f, 0.5f), false); }
            yield return null;
            // A bar on the right.
            Put(new[] { "backBar" }, V(17.95f, 0, 4.2f), 270, V(2.4f, 2.0f, 0.4f), false);
            yield return null;
            for (float z = 3.4f; z <= 5.0f; z += 0.8f) Put(new[] { "kitchenBar" }, V(16.6f, 0, z), 90, V(0.8f, 1.0f, 0.6f));
            yield return null;
            foreach (var z in new[] { 3.4f, 4.2f, 5.0f }) Put(new[] { "stoolBar" }, V(15.8f, 0, z), 90, V(0.4f, 0.75f, 0.4f), false);
            yield return null;
            var bar = Group("Bar", V(16.6f, 0, 4.2f));
            Station(bar, "bar", "Bar", V(15.6f, 0, 4.2f), 90);
            yield return null;
            // The stateroom at the back right, behind a curtain.
            Rug(V(14.4f, 0.012f, 9.6f), V(3.0f, 0.01f, 2.4f), "#D9CBB0");
            yield return null;
            Put(new[] { "bedDouble" }, V(14.4f, 0, 10.75f), 180, V(1.9f, 1.0f, 2.1f));
            yield return null;
            foreach (int e in new[] { -1, 1 }) { Put(new[] { "sideTableDrawers" }, V(14.4f + e * 1.3f, 0, 11.5f), 180, V(0.48f, 0.5f, 0.42f)); Put(new[] { "lampRoundTable" }, V(14.4f + e * 1.3f, 0.5f, 11.5f), 180, V(0.26f, 0.4f, 0.26f), false); }
            yield return null;
            foreach (var x in new[] { 11.6f, 12.4f }) Put(new[] { "wardCurtain" }, V(x, 0, 8.6f), 0, V(0.8f, 2.2f, 0.08f), false);
            yield return null;
            var bed = Group("Stateroom bed", V(14.4f, 0, 10.75f));
            Station(bed, "bed", "Stateroom", V(13.2f, 0, 9.4f), 90);
            yield return null;
            Put(new[] { "bathroomSink" }, V(17.6f, 0, 7.4f), 270, V(0.6f, 0.9f, 0.5f), false);
            yield return null;
            Put(new[] { "bathroomMirror" }, V(17.98f, 1.4f, 7.4f), 270, V(0.6f, 0.7f, 0.04f), false);
            yield return null;
            Station(Group("Shower", V(17.4f, 0, 7.4f)), "shower", "Head and shower", V(16.6f, 0, 7.4f), 90);
            yield return null;
            Put(new[] { "pottedPlant" }, V(6.0f, 0, 11.3f), 0, V(0.5f, 1.1f, 0.5f), false);
        }
    }
}
