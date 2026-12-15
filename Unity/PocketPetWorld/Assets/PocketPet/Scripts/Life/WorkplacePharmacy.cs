using UnityEngine;

namespace PocketPet
{
    /// Willow Pharmacy on Main Street: store aisles up front, the pickup counter, the
    /// dispensing bench at the back, a consult booth, and a back door marked Staff Only.
    public partial class Workplace
    {
        void Pharmacy()
        {
            Shell("tile", "#F4F7F6", "#DDE6E3", "#F1F6F3", "#1F6E4A", "Willow Pharmacy", "#2FA36B", 0.25f);
            var green = Shapes.Mat(Shapes.Hex("#2FA36B"), 0.5f);
            string[] boxes = { "#E8574A", "#4FA3FF", "#FFD166", "#3DDC97", "#B98CFF", "#F28AB2", "#FFFFFF" };

            // Store aisles up front, stocked with little boxes and bottles.
            Look.Ground(root, new Rect(O.x + 3.5f, O.z + 0.3f, 8.2f, 5.2f), 0.004f, Look.Tile("#FFFFFF", "#E8EEEC", 0.5f), "Aisle floor");
            int n = 0;
            foreach (var z in new[] { 2.4f, 4.6f })
                foreach (var x in new[] { 5.2f, 7.4f, 9.6f })
                {
                    // A store gondola: white uprights, a green back panel and three shelves.
                    var white = Shapes.Mat(Shapes.Hex("#F4F6F5"), 0.5f);
                    Shapes.RoundedBox(root, P(x, 0.85f, z + 0.18f), V(2.0f, 1.7f, 0.06f), green, "Back panel", false, 0.01f);
                    foreach (var dx in new[] { -0.98f, 0.98f }) Shapes.RoundedBox(root, P(x + dx, 0.85f, z), V(0.05f, 1.7f, 0.45f), white, "Upright", false, 0.01f);
                    for (int shelf = 0; shelf < 3; shelf++) Shapes.RoundedBox(root, P(x, 0.27f + shelf * 0.5f, z), V(2.0f, 0.04f, 0.45f), white, "Shelf", false, 0.01f);
                    Shapes.RoundedBox(root, P(x, 0.08f, z), V(2.0f, 0.16f, 0.45f), green, "Kick plate", false, 0.01f);
                    Block(V(x, 0, z), 0, V(2.0f, 1, 0.5f));
                    for (int shelf = 0; shelf < 3; shelf++)
                        for (int i = 0; i < 6; i++)
                        {
                            var c = boxes[(n + i + shelf * 2) % boxes.Length];
                            float h = 0.16f + ((i + shelf) % 3) * 0.04f;
                            Shapes.RoundedBox(root, P(x - 0.8f + i * 0.32f, 0.29f + shelf * 0.5f + h / 2, z - 0.02f), V(0.24f, h, 0.2f), Shapes.Mat(Shapes.Hex(c), 0.4f), "Product", false, 0.02f);
                        }
                    n++;
                }
            var aisle = Group("Aisle", V(7.4f, 0, 2.4f));
            var stock = Station(aisle, "stock", "Store shelves", V(7.4f, 0, 3.5f), 180);
            Person("shopper", "Shopper", "Casual2_Female", 3, 2, 3, 6, V(9.0f, 0, 3.5f), 160, false);

            // The pickup counter on the right with a customer waiting.
            foreach (var x in new[] { 13.6f, 14.6f, 15.6f, 16.6f }) Put(new[] { "kitchenBar", "kitchenCabinet" }, V(x, 0, 6.2f), 0, V(1.0f, 1.05f, 0.7f));
            Shapes.Box(root, P(15.1f, 0.55f, 5.83f), V(4.0f, 0.5f, 0.02f), green, "Counter panel");
            Put(new[] { "computerScreen" }, V(14.2f, 1.05f, 6.25f), 180, V(0.5f, 0.4f, 0.15f), false);
            for (int i = 0; i < 3; i++) Shapes.RoundedBox(root, P(15.6f + i * 0.3f, 1.12f, 6.3f), V(0.22f, 0.14f, 0.3f), Shapes.Mat(Shapes.Hex("#F2E9D8"), 0.2f), "Bag", false, 0.03f);
            Town.Sign(P(15.1f, 2.5f, 6.6f), 180, "PICKUP", "#2FA36B", 1.6f, 0.36f, root);
            var counter = Group("Counter", V(15.1f, 0, 6.2f));
            var tCounter = Station(counter, "counter", "Pickup counter", V(15.1f, 0, 7.3f), 180);
            Person("customer", "Customer", "Casual_Male", 1, 4, 7, 2, V(15.1f, 0, 5.0f), 0, false);

            // The dispensing bench along the back, with shelves of bottles.
            foreach (var x in new[] { 12.6f, 13.6f, 14.6f, 15.6f, 16.6f }) Put(new[] { "kitchenCabinet" }, V(x, 0, 11.5f), 180, V(1.0f, 0.9f, 0.8f));
            for (int row = 0; row < 3; row++)
            {
                Shapes.Box(root, P(14.6f, 1.45f + row * 0.4f, 11.8f), V(5.0f, 0.04f, 0.3f), Shapes.Mat(Shapes.Hex("#E9EEF0"), 0.4f), "Shelf");
                for (int i = 0; i < 14; i++)
                {
                    var c = i % 4 == 0 ? "#F2A23A" : i % 4 == 1 ? "#FFFFFF" : i % 4 == 2 ? "#C9773A" : "#4FA3FF";
                    Shapes.Cylinder(root, P(12.4f + i * 0.33f, 1.56f + row * 0.4f, 11.78f), V(0.12f, 0.09f, 0.12f), Shapes.Mat(Shapes.Hex(c), 0.6f), "Bottle");
                }
            }
            var tray = Group("Counting tray", V(14.0f, 0, 11.5f));
            Shapes.RoundedBox(tray.transform, V(0, 0.93f, -0.1f), V(0.5f, 0.04f, 0.3f), Shapes.Mat(Shapes.Hex("#4FA3FF"), 0.6f), "Tray", false, 0.02f);
            for (int i = 0; i < 8; i++) Shapes.Ball(tray.transform, V(-0.15f + (i % 4) * 0.1f, 0.97f, -0.15f + (i / 4) * 0.1f), 0.04f, Shapes.Mat(Color.white, 0.5f), "Pill");
            Station(tray, "fill", "Dispensing bench", V(14.0f, 0, 10.4f), 0);
            Glass(V(12.0f, 0.6f, 8.6f), V(0.06f, 1.2f, 2.0f));
            Town.Sign(P(14.6f, 2.95f, 11.9f), 180, "PHARMACY", "#2FA36B", 2.4f, 0.42f, root);

            // A small consult booth.
            Put(new[] { "tableRound", "table" }, V(4.4f, 0, 8.8f), 0, V(0.9f, 0.75f, 0.9f));
            Put(new[] { "chairModernCushion", "chair" }, V(4.4f, 0, 9.7f), 180, V(0.55f, 0.9f, 0.55f), false);
            Put(new[] { "chairModernCushion", "chair" }, V(4.4f, 0, 7.9f), 0, V(0.55f, 0.9f, 0.55f), false);
            Person("consult", "Customer", "Casual3_Female", 2, 5, 9, 3, V(4.4f, 0, 9.7f), 180, true, 0.45f);
            var booth = Group("Consult booth", V(4.4f, 0, 8.8f));
            var tBooth = Station(booth, "consult", "Consult booth", V(4.4f, 0, 7.6f), 0);
            Town.Sign(P(4.4f, 2.4f, 11.9f), 180, "Ask your pharmacist", "#2FA36B", 2.4f, 0.32f, root);

            // The back door on the right wall: Staff Only.
            var back = Group("Back door", V(17.95f, 0, 9.4f));
            Shapes.Box(back.transform, V(0, 1.1f, 0), V(0.08f, 2.2f, 1.1f), Shapes.Mat(Shapes.Hex("#5A6270"), 0.5f), "Door");
            Shapes.Box(back.transform, V(-0.05f, 1.05f, -0.4f), V(0.05f, 0.05f, 0.16f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Bar");
            Shapes.RoundedBox(back.transform, V(-0.06f, 1.75f, 0), V(0.02f, 0.2f, 0.6f), Shapes.Mat(Shapes.Hex("#E2463A"), 0.4f), "Staff only", false, 0.02f);
            Shapes.RoundedBox(back.transform, V(-0.3f, 0.25f, 0.45f), V(0.5f, 0.5f, 0.4f), Shapes.Mat(Shapes.Hex("#C9A878"), 0.2f), "Box", false, 0.02f);
            Station(back, "backdoor", "Back door", V(16.9f, 0, 9.4f), 90);

            Boss = MakeThing(Person("boss", "Mr. Okafor", "Suit_Male", 5, 0, 1, 0, V(12.8f, 0, 9.3f), 200, false).gameObject, "boss", "Mr. Okafor", V(12.8f, 0, 8.2f), 0);
            Mate("bea", "Bea", "Casual2_Female", 2, 6, 5, 2, V(16.2f, 0, 10.6f), 180, V(16.2f, 0, 9.6f), 0);
        }
    }
}
