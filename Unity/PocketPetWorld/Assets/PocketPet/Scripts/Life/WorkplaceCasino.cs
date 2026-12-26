using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The Golden Ace casino floor (28 x 20): rows of slot machines with glowing toppers down the
    /// middle, a blackjack table and a roulette table on the right with dealers, a poker table
    /// with players, the cashier's cage on the left wall, a bar at the back, the rope-off
    /// high-limit room, patterned carpet and chandeliers.
    public partial class Workplace
    {
        public const float CasinoW = 28, CasinoD = 20;
        public Transform RouletteWheel { get; private set; }
        public Transform RouletteBall { get; private set; }

        static Town.RoomLook CasinoLook(string accent) => new Town.RoomLook
        {
            Floor = "carpet", FloorHex = "#4A1420", Wall = "plaster", WallHex = "#2A1E1A", Back = "panel", BackHex = "#1A1412",
            Dado = "panel", DadoHex = "#3A2418", DadoH = 1.2f, Trim = "#C9A24A", Frame = "#14100E", Ceil = "plaster", CeilHex = "#1E1614", H = 5.0f,
            Lamp = "globe", LampHex = "#C9A24A", Light = "#FFE6C0", Power = 1.8f,
            Decor = Furnish("#3A2418", "#9E1E2A", accent, "#F2E6C8", "#1E5A3A", "#C9A24A", false, 1),
        };

        IEnumerator CasinoFloorSteps(string name, string color, int seed)
        {
            Shell("carpet", "#4A1420", "#3A1018", "#2A1E1A", "#C9A24A", null, color, 0.85f, false);
            yield return null;
            var gold = Shapes.Mat(Shapes.Hex("#C9A24A"), 0.85f);
            var felt = Shapes.Mat(Shapes.Hex("#1E6A42"), 0.15f);
            var wood = Shapes.Mat(Shapes.Hex("#4A2A18"), 0.5f);
            var dark = Shapes.Mat(Shapes.Hex("#14100E"), 0.4f);
            // Carpet pattern: gold rosettes on the red.
            for (int x = 0; x < 9; x++) for (int z = 0; z < 6; z++) Shapes.Cylinder(root, P(2.4f + x * 3.0f, 0.006f, 1.8f + z * 3.0f), V(0.6f, 0.002f, 0.6f), Shapes.Mat(Shapes.Hex((x + z) % 2 == 0 ? "#8E6A2A" : "#2A3A6A"), 0.2f), "Carpet rose");
            yield return null;
            // Chandeliers.
            foreach (var c in new[] { V(8, 4.4f, 6), V(8, 4.4f, 14), V(19, 4.4f, 6), V(19, 4.4f, 14) })
            {
                yield return null;
                Shapes.Box(root, P(c.x, 4.75f, c.z), V(0.04f, 0.5f, 0.04f), gold, "Chain");
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Shapes.Ball(root, P(c.x + Mathf.Cos(a) * 0.7f, c.y, c.z + Mathf.Sin(a) * 0.7f), 0.08f, Shapes.Glow(Shapes.Hex("#FFF1D0")), "Crystal"); }
                Shapes.Cylinder(root, P(c.x, c.y + 0.1f, c.z), V(1.5f, 0.04f, 1.5f), gold, "Chandelier ring");
                var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = P(c.x, c.y - 0.4f, c.z);
                l.type = LightType.Point; l.range = 11; l.intensity = 1.1f; l.color = Shapes.Hex("#FFE2B8"); l.shadows = LightShadows.None;
            }
            yield return null;
            // Slot machines: two banks facing each other, toppers lit in different colors.
            string[] tops = { "#E040FB", "#FFD23F", "#3FD0C9", "#FF6F61", "#7C5CFF", "#3DDC97" };
            for (int bank = 0; bank < 2; bank++)
                for (int i = 0; i < 6; i++)
                {
                yield return null;
                    float x = 6.0f + i * 1.15f, z = bank == 0 ? 5.6f : 8.6f; float face = bank == 0 ? 180 : 0;
                    var cab = Group("Slot " + bank + i, V(x, 0, z));
                    float dz = bank == 0 ? -1 : 1;
                    Shapes.Box(cab.transform, In(cab, x, 0.55f, z), V(0.95f, 1.1f, 0.8f), dark, "Slot base");
                    Shapes.Box(cab.transform, In(cab, x, 1.45f, z + dz * 0.05f), V(0.92f, 0.8f, 0.6f), Shapes.Mat(Shapes.Hex("#2A2430"), 0.6f), "Slot head");
                    Shapes.Box(cab.transform, In(cab, x, 1.45f, z + dz * 0.37f), V(0.7f, 0.5f, 0.02f), Shapes.Glow(Shapes.Hex("#F6F1E4")), "Slot screen");
                    Shapes.Box(cab.transform, In(cab, x, 2.1f, z), V(0.95f, 0.36f, 0.5f), Shapes.Glow(Shapes.Hex(tops[(i + bank * 3) % tops.Length])), "Slot topper");
                    Shapes.Box(cab.transform, In(cab, x + 0.52f, 1.2f, z), V(0.05f, 0.5f, 0.05f), Shapes.Mat(Shapes.Hex("#C4CACF"), 0.9f), "Lever");
                    Shapes.Ball(cab.transform, In(cab, x + 0.52f, 1.48f, z), 0.07f, Shapes.Mat(Shapes.Hex("#B3261E"), 0.6f), "Lever knob");
                    Put(new[] { "stoolBar", "stoolBarSquare" }, V(x, 0, z + dz * 0.9f), face == 180 ? 0 : 180, V(0.45f, 0.75f, 0.45f), false);
                    if (bank == 0 && i == 2) Station(cab, "slots", "Slot machines", V(x, 0, z - 1.3f), 0);
                }
            yield return null;
            BlockRect(5.4f, 5.1f, 13.4f, 9.1f);
            yield return null;
            Sitter("slot1", "OldClassy_Female", seed + 1, V(7.15f, 0, 4.7f), 0, PocketPet.Gesture.Kind.Point, P(7.15f, 1.2f, 5.2f), 0.72f);
            yield return null;
            Sitter("slot2", "Casual_Male", seed + 2, V(10.6f, 0, 9.5f), 180, PocketPet.Gesture.Kind.Point, P(10.6f, 1.2f, 9.0f), 0.72f);
            yield return null;
            // Blackjack: a half-moon table, felt, a chip rack, the dealer behind it.
            var bj = Group("Blackjack", V(20.0f, 0, 5.4f));
            Shapes.Cylinder(bj.transform, In(bj, 20.0f, 0.42f, 5.6f), V(2.6f, 0.42f, 1.8f), wood, "Table");
            Shapes.Cylinder(bj.transform, In(bj, 20.0f, 0.86f, 5.6f), V(2.4f, 0.02f, 1.6f), felt, "Felt");
            Shapes.Box(bj.transform, In(bj, 20.0f, 0.9f, 6.3f), V(0.9f, 0.06f, 0.2f), gold, "Chip rack");
            for (int i = 0; i < 6; i++) Shapes.Cylinder(bj.transform, In(bj, 19.6f + i * 0.16f, 0.95f, 6.3f), V(0.1f, 0.03f, 0.1f), Shapes.Mat(Shapes.Hex(new[] { "#B3261E", "#2D6CDF", "#1E1E1E", "#3DDC97", "#F2B705", "#E040FB" }[i]), 0.4f), "Chips");
            yield return null;
            BlockRect(18.6f, 4.8f, 21.4f, 6.5f);
            yield return null;
            Stander("dealer1", "Suit_Female", seed + 3, V(20.0f, 0, 6.9f), 180, PocketPet.Gesture.Kind.Swipe, P(20.0f, 0.9f, 5.8f));
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "stoolBar", "stoolBarSquare" }, V(18.9f + i * 1.1f, 0, 4.3f), 0, V(0.45f, 0.75f, 0.45f), false);
            yield return null;
            Sitter("bj1", "Casual3_Male", seed + 4, V(18.9f, 0, 4.3f), 0, PocketPet.Gesture.Kind.Point, P(18.9f, 0.9f, 5.0f), 0.72f);
            yield return null;
            Station(bj, "blackjack", "Blackjack", V(20.0f, 0, 4.0f), 0);
            yield return null;
            // Roulette: the long table, the wheel at one end.
            var rt = Group("Roulette", V(20.0f, 0, 12.6f));
            Shapes.Box(rt.transform, In(rt, 20.0f, 0.42f, 12.6f), V(3.8f, 0.84f, 1.5f), wood, "Table");
            Shapes.Box(rt.transform, In(rt, 19.4f, 0.86f, 12.6f), V(2.4f, 0.02f, 1.3f), felt, "Felt");
            for (int i = 0; i < 12; i++) Shapes.Box(rt.transform, In(rt, 18.5f + i % 6 * 0.36f, 0.875f, 12.35f + i / 6 * 0.5f), V(0.3f, 0.005f, 0.4f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#B3261E" : "#14100E"), 0.3f), "Number");
            yield return null;
            var wheel = new GameObject("Roulette wheel").transform; wheel.SetParent(rt.transform, false); wheel.position = P(21.3f, 0.9f, 12.6f);
            Shapes.Cylinder(rt.transform, In(rt, 21.3f, 0.86f, 12.6f), V(1.1f, 0.06f, 1.1f), wood, "Wheel bowl");
            for (int i = 0; i < 12; i++)
            {
                yield return null;
                float a = i * 30;
                var w = Shapes.Box(wheel, Vector3.zero, V(0.16f, 0.02f, 0.4f), Shapes.Mat(Shapes.Hex(i == 0 ? "#1E6A42" : i % 2 == 0 ? "#B3261E" : "#14100E"), 0.4f), "Pocket");
                w.transform.localPosition = Quaternion.Euler(0, a, 0) * new Vector3(0, 0.02f, 0.3f); w.transform.localRotation = Quaternion.Euler(0, a, 0);
            }
            yield return null;
            Shapes.Cylinder(wheel, new Vector3(0, 0.06f, 0), V(0.18f, 0.08f, 0.18f), gold, "Spindle");
            RouletteWheel = wheel;
            RouletteBall = Shapes.Ball(rt.transform, In(rt, 21.3f, 0.95f, 12.15f), 0.035f, Shapes.Mat(Color.white, 0.9f), "Ball").transform;
            BlockRect(18.0f, 11.8f, 22.0f, 13.4f);
            yield return null;
            Stander("croupier", "Suit_Male", seed + 5, V(20.6f, 0, 13.8f), 180, PocketPet.Gesture.Kind.Point, P(20.6f, 0.9f, 12.8f));
            yield return null;
            Stander("rou1", "Casual2_Female", seed + 6, V(19.0f, 0, 11.4f), 0, PocketPet.Gesture.Kind.Point, P(19.0f, 0.9f, 12.1f));
            yield return null;
            Station(rt, "roulette", "Roulette", V(20.0f, 0, 11.2f), 0);
            yield return null;
            // Poker: a round table with players.
            Shapes.Cylinder(root, P(9.5f, 0.4f, 15.0f), V(2.4f, 0.4f, 2.4f), wood, "Poker table");
            Shapes.Cylinder(root, P(9.5f, 0.82f, 15.0f), V(2.2f, 0.02f, 2.2f), felt, "Poker felt");
            BlockRect(8.2f, 13.7f, 10.8f, 16.3f);
            yield return null;
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.4f; var at = V(9.5f + Mathf.Cos(a) * 1.6f, 0, 15.0f + Mathf.Sin(a) * 1.6f); Put(new[] { "chairDesk", "chair" }, at, Mathf.Atan2(9.5f - at.x, 15.0f - at.z) * Mathf.Rad2Deg, V(0.55f, 0.9f, 0.55f), false); if (i < 3) Sitter("poker" + i, new[] { "Suit_Male", "OldClassy_Male", "Casual3_Female" }[i], seed + 7 + i, at, Mathf.Atan2(9.5f - at.x, 15.0f - at.z) * Mathf.Rad2Deg, PocketPet.Gesture.Kind.Count, P(9.5f, 0.85f, 15.0f)); }
            yield return null;
            Station(Group("Poker", V(9.5f, 0, 15.0f)), "poker", "High-stakes poker", V(9.5f, 0, 12.9f), 0);
            yield return null;
            // The cashier's cage on the left wall, brass bars.
            Put(new[] { "kitchenBar", "desk" }, V(1.0f, 0, 10.5f), 270, V(2.4f, 1.1f, 0.7f));
            yield return null;
            for (int i = 0; i < 9; i++) Shapes.Box(root, P(1.38f, 1.75f, 9.4f + i * 0.28f), V(0.03f, 1.3f, 0.03f), gold, "Cage bar");
            yield return null;
            Shapes.Box(root, P(1.38f, 2.45f, 10.5f), V(0.06f, 0.1f, 2.5f), gold, "Cage top");
            Town.Sign(P(0.1f, 3.0f, 10.5f), 90, "CASHIER", "#1E1A14", 2.0f, 0.42f, root);
            yield return null;
            BlockRect(0, 9.2f, 1.5f, 11.8f);
            yield return null;
            Stander("cashier", "Suit_Female", seed + 10, V(0.5f, 0, 10.5f), 90, PocketPet.Gesture.Kind.Count, P(1.0f, 1.12f, 10.5f));
            yield return null;
            Station(Group("Cage", V(1.0f, 0, 10.5f)), "cashier", "Cashier", V(2.2f, 0, 10.5f), 270);
            yield return null;
            // The bar along the back wall.
            for (float x = 14.5f; x <= 19.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 18.4f), 180, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "tapRow" }, V(17.0f, 1.05f, 18.5f), 180, V(1.0f, 0.5f, 0.3f), false);
            yield return null;
            Shapes.Box(root, P(17.0f, 2.2f, 19.9f), V(6.0f, 1.2f, 0.1f), Shapes.Mat(Shapes.Hex("#14100E"), 0.95f), "Back bar");
            for (int i = 0; i < 14; i++) Shapes.Box(root, P(14.4f + i * 0.4f, 2.0f + i % 2 * 0.4f, 19.8f), V(0.09f, 0.3f, 0.09f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#E0A33A" : i % 3 == 1 ? "#5FAF6A" : "#C9D6E0") * 0.8f), "Bottle");
            yield return null;
            BlockRect(14.0f, 18.0f, 20.0f, 20.0f);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "stoolBar", "stoolBarSquare" }, V(15.0f + i * 1.3f, 0, 17.4f), 180, V(0.45f, 0.75f, 0.45f));
            yield return null;
            Stander("bartender", "Suit_Male", seed + 11, V(16.4f, 0, 19.2f), 180, PocketPet.Gesture.Kind.Pour, P(16.4f, 1.08f, 18.4f));
            yield return null;
            Station(Group("Bar", V(17.0f, 0, 18.4f)), "bar", "The bar", V(17.0f, 0, 16.9f), 0);
            yield return null;
            // The high-limit room in the back right: velvet rope, a gold-lit baccarat table.
            Shapes.Box(root, P(24.5f, 0.005f, 16.0f), V(6.6f, 0.01f, 7.6f), Shapes.Mat(Shapes.Hex("#1A1A2E"), 0.3f), "High-limit carpet");
            Put(new[] { "ropeLine" }, V(23.0f, 0, 12.0f), 0, V(3.0f, 1.0f, 0.3f), false);
            yield return null;
            Shapes.Cylinder(root, P(24.8f, 0.42f, 16.4f), V(2.2f, 0.42f, 1.4f), wood, "Baccarat table");
            Shapes.Cylinder(root, P(24.8f, 0.86f, 16.4f), V(2.0f, 0.02f, 1.2f), Shapes.Mat(Shapes.Hex("#1E3A6A"), 0.15f), "Baccarat felt");
            BlockRect(23.6f, 15.6f, 26.0f, 17.2f);
            yield return null;
            Town.Sign(P(24.5f, 3.2f, 19.9f), 180, "HIGH LIMIT", "#1E1A14", 3.0f, 0.5f, root);
            yield return null;
            Sitter("whale", "Suit_Male", seed + 12, V(24.8f, 0, 15.1f), 0, PocketPet.Gesture.Kind.Count, P(24.8f, 0.85f, 16.0f));
            yield return null;
            Station(Group("High limit", V(24.8f, 0, 16.4f)), "vip", "High-limit room", V(24.8f, 0, 14.2f), 0);
            yield return null;
            var behind = CountRoomSteps(seed); while (behind.MoveNext()) yield return null;
            BizBoss("Suit_Female", V(4.0f, 0, 4.0f), 60, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            // The owner's office door in the front right corner.
            Shapes.Box(root, P(26.6f, 1.1f, 0.06f), V(1.1f, 2.2f, 0.06f), wood, "Office door");
            Town.Sign(P(26.6f, 2.5f, 0.1f), 0, "PRIVATE", "#1E1A14", 1.2f, 0.3f, root);
            yield return null;
            Station(Group("Office", V(26.6f, 0, 0.3f)), "ceo", "The office", V(26.6f, 0, 1.3f), 180);
        }
    }
}
