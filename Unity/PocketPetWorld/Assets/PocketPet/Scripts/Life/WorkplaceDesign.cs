using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Nest & Nook Interiors (a design showroom with a living room, a bedroom and a dining set,
    /// a paint-chip wall, hanging rugs and the design desk where clients sit with you) and
    /// Thread & Hem (a clothing boutique with rails, mannequins, a shoe wall and fitting rooms).
    public partial class Workplace
    {
        static Town.RoomLook DesignLook(string accent) => new Town.RoomLook
        {
            Floor = "planks", FloorHex = "#B89470", Wall = "plaster", WallHex = "#F1ECE3", Back = "boards", BackHex = "#8FA88C",
            Dado = null, Trim = "#F6F1E6", Frame = "#2F3B2E", Ceil = "beams", CeilHex = "#F4EEE2", Lamp = "globe", LampHex = "#B8924A", Light = "#FFE6C4",
            Decor = Furnish("#9C7148", "#5E7A5A", accent, "#EFE6D6", "#9DB59A", "#3A332B", false, 1, "#E8C5C1", "#9DB59A", "#F2E8D8", "#C98F5E", "#5E7A5A"),
        };

        static Town.RoomLook BoutiqueLook(string accent) => new Town.RoomLook
        {
            Floor = "planks", FloorHex = "#C9A57A", Wall = "plaster", WallHex = "#F4EEE6", Back = "brick", BackHex = "#B08468",
            Dado = "panel", DadoHex = "#EDE6DA", DadoH = 1.0f, Trim = "#F6F1E6", Frame = "#23404F", Ceil = "plaster", CeilHex = "#F7F2EA", Lamp = "globe", LampHex = "#B8924A", Light = "#FFE9CC",
            Decor = Furnish("#8A6A48", "#365A6E", accent, "#EFE8DA", "#5F8CA3", "#2A2D31", false, 5, "#2F3B4A", "#C9B8A6", "#8C3B2E", "#E8E2D4", "#5F8CA3", "#1E1E1F", "#E8C5C1"),
        };

        IEnumerator DesignShopSteps(string name, string color, int seed)
        {
            Shell("wood", "#B89470", null, "#F1ECE3", color, name, color, 0.6f, false);
            yield return null;
            // The living room set on the back left.
            Rug(V(4.0f, 0.012f, 9.8f), V(3.8f, 0.01f, 2.6f), "#C9B8A6");
            yield return null;
            Put(new[] { "loungeSofa" }, V(4.0f, 0, 11.35f), 180, V(2.3f, 0.85f, 0.95f));
            yield return null;
            Put(new[] { "tableCoffee" }, V(4.0f, 0, 9.6f), 180, V(1.1f, 0.42f, 0.65f));
            yield return null;
            Put(new[] { "loungeDesignChair" }, V(2.2f, 0, 9.2f), 120, V(0.8f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "loungeDesignChair" }, V(5.8f, 0, 9.2f), 240, V(0.8f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "lampRoundFloor" }, V(6.3f, 0, 11.3f), 180, V(0.4f, 1.6f, 0.4f), false);
            yield return null;
            Put(new[] { "bathroomMirror" }, V(4.0f, 1.55f, 11.97f), 180, V(1.3f, 0.8f, 0.04f), false);
            yield return null;
            Put(new[] { "plantSmall2" }, V(4.1f, 0.42f, 9.6f), 0, V(0.24f, 0.3f, 0.24f), false);
            yield return null;
            // The bedroom set in the middle of the back wall.
            Put(new[] { "bedDouble" }, V(9.4f, 0, 10.75f), 180, V(1.8f, 1.0f, 2.1f));
            yield return null;
            foreach (int e in new[] { -1, 1 }) { Put(new[] { "sideTableDrawers" }, V(9.4f + e * 1.25f, 0, 11.5f), 180, V(0.5f, 0.55f, 0.45f)); Put(new[] { "lampRoundTable" }, V(9.4f + e * 1.25f, 0.55f, 11.5f), 180, V(0.28f, 0.45f, 0.28f), false); }
            yield return null;
            // A dining set to the right.
            Put(new[] { "tableRound" }, V(12.4f, 0, 7.6f), 0, V(1.2f, 0.76f, 1.2f));
            yield return null;
            for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var at = V(12.4f, 0, 7.6f) + Quaternion.Euler(0, a, 0) * V(0, 0, 0.85f); Put(new[] { "chairCushion" }, at, a + 180, V(0.5f, 0.9f, 0.5f), false); }
            yield return null;
            Put(new[] { "lampSquareCeiling" }, V(12.4f, 2.6f, 7.6f), 0, V(0.5f, 0.4f, 0.5f), false);
            yield return null;
            // The walls: paint chips on the left, rugs on the right.
            Put(new[] { "swatchWall" }, V(0.02f, 0, 7.35f), 90, V(3.6f, 2.4f, 0.1f), false);
            yield return null;
            var chips = Group("Paint chips", V(0.4f, 0, 7.35f));
            Station(chips, "swatches", "Paint chips", V(1.3f, 0, 7.35f), 270);
            yield return null;
            Put(new[] { "rugRack" }, V(17.98f, 0, 6.4f), 270, V(3.2f, 2.3f, 0.2f), false);
            yield return null;
            // The design desk at the front: you and the client, a mood board beside it.
            Put(new[] { "desk" }, V(7.6f, 0, 4.6f), 180, V(1.6f, 0.78f, 0.8f));
            yield return null;
            Put(new[] { "laptop" }, V(7.6f, 0.78f, 4.75f), 0, V(0.4f, 0.25f, 0.3f), false);
            yield return null;
            Put(new[] { "chairDesk" }, V(7.6f, 0, 5.4f), 180, V(0.6f, 1.0f, 0.6f), false);
            yield return null;
            foreach (int e in new[] { -1, 1 }) Put(new[] { "chairCushion" }, V(7.6f + e * 0.45f, 0, 3.7f), 0, V(0.5f, 0.9f, 0.5f), false);
            yield return null;
            Put(new[] { "moodBoard" }, V(9.3f, 0, 5.1f), 200, V(0.9f, 1.7f, 0.6f));
            yield return null;
            var desk = Group("Design desk", V(7.6f, 0, 4.6f));
            Station(desk, "design", "Design desk", V(7.6f, 0, 5.8f), 180);
            yield return null;
            Sitter("designer", "Casual3_Female", seed + 2, V(6.4f, 0, 5.4f), 160, PocketPet.Gesture.Kind.Write, P(6.8f, 0.8f, 4.7f));
            yield return null;
            // The counter, shoppers and the manager.
            for (float x = 13.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 4.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(14.0f, 1.0f, 4.2f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            // The till end is yours to work, the far end is where shoppers pick things out.
            var counter = Group("Counter", V(14.0f, 0, 4.2f)); Tap(counter, 2.0f);
            Station(counter, "work", "The counter", V(14.0f, 0, 5.3f), 180);
            yield return null;
            var decor = Group("Decor", V(15.5f, 0, 4.2f)); Tap(decor, 1.0f);
            Put(new[] { "candles" }, V(15.75f, 1.02f, 4.2f), 0, V(0.4f, 0.2f, 0.18f), false); Put(new[] { "lampSquareTable" }, V(15.25f, 1.02f, 4.25f), 0, V(0.28f, 0.45f, 0.28f), false);
            Station(decor, "buy", "Decor counter", V(15.5f, 0, 3.1f), 0);
            void Tap(GameObject g, float wide) { var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.65f, 0); c.size = V(wide, 1.3f, 0.8f); }
            yield return null;
            Stander("clerk", "Casual2_Female", seed + 3, V(14.5f, 0, 5.0f), 180, PocketPet.Gesture.Kind.Type, P(14.0f, 1.1f, 4.2f));
            yield return null;
            Stander("shopper1", "Casual_Male", seed + 4, V(4.2f, 0, 8.3f), 10, PocketPet.Gesture.Kind.Point, P(4.0f, 0.6f, 10.6f));
            yield return null;
            Stander("shopper2", "OldClassy_Female", seed + 5, V(9.4f, 0, 8.9f), 0, PocketPet.Gesture.Kind.Talk);
            yield return null;
            BizBoss("Suit_Female", V(2.4f, 0, 6.8f), 60, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            Put(new[] { "pottedPlant" }, V(0.7f, 0, 11.3f), 0, V(0.6f, 1.4f, 0.6f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(11.0f, 0, 1.0f), 0, V(0.6f, 1.2f, 0.6f), false);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator BoutiqueSteps(string name, string color, int seed)
        {
            Shell("wood", "#C9A57A", null, "#F4EEE6", color, name, color, 0.6f, false);
            yield return null;
            // Rails down the middle and along the left, folded stock on the back wall.
            for (int i = 0; i < 3; i++) Put(new[] { "clothesRail" }, V(5.0f + i * 3.0f, 0, 7.4f), 0, V(1.8f, 1.5f, 0.5f));
            yield return null;
            Put(new[] { "clothesRail" }, V(0.6f, 0, 7.0f), 90, V(2.6f, 1.6f, 0.5f));
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "bookcaseOpen" }, V(4.4f + i * 2.2f, 0, 11.6f), 180, V(2.0f, 2.1f, 0.45f));
            yield return null;
            var rails = Group("Rails", V(8.0f, 0, 7.4f));
            Station(rails, "buy", "Clothes rails", V(8.0f, 0, 6.5f), 0);
            yield return null;
            // Mannequins at the window, shoes on the right wall, a mirror and fitting rooms in the back corner.
            for (int i = 0; i < 3; i++) Put(new[] { "mannequin" }, V(3.0f + i * 2.4f, 0, 1.4f), 180, V(0.5f, 1.8f, 0.4f));
            yield return null;
            Put(new[] { "shoeWall" }, V(17.98f, 0, 6.6f), 270, V(3.0f, 2.2f, 0.35f), false);
            yield return null;
            Put(new[] { "mirrorWall" }, V(10.8f, 0, 11.97f), 180, V(1.4f, 2.0f, 0.06f), false);
            yield return null;
            for (int i = 0; i < 2; i++) Put(new[] { "wardCurtain" }, V(12.6f + i * 1.3f, 0, 11.2f), 180, V(1.2f, 2.2f, 0.1f), false);
            yield return null;
            Put(new[] { "bench" }, V(10.8f, 0, 10.4f), 180, V(1.4f, 0.45f, 0.45f));
            yield return null;
            // The counter and register.
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 4.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "paperBags" }, V(15.0f, 1.02f, 4.3f), 0, V(0.7f, 0.26f, 0.22f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(13.2f, 1.0f, 4.2f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            var counter = Group("Counter", V(14, 0, 4.2f));
            Station(counter, "work", "The counter", V(14, 0, 5.3f), 180);
            yield return null;
            Stander("clerk", "Casual3_Female", seed, V(13.2f, 0, 5.0f), 180, PocketPet.Gesture.Kind.Type, P(13.2f, 1.1f, 4.2f));
            yield return null;
            Stander("shopper1", "Casual2_Female", seed + 2, V(5.0f, 0, 6.6f), 0, PocketPet.Gesture.Kind.Point, P(5.0f, 1.2f, 7.4f));
            yield return null;
            Stander("shopper2", "Casual_Male", seed + 3, V(10.8f, 0, 9.4f), 0, PocketPet.Gesture.Kind.Arms);
            yield return null;
            Sitter("waiting", "Casual3_Male", seed + 4, V(10.4f, 0, 10.4f), 180, PocketPet.Gesture.Kind.Text);
            yield return null;
            BizBoss("Casual2_Female", V(16.4f, 0, 6.4f), 250, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            Rug(V(8.0f, 0.012f, 4.0f), V(3.0f, 0.01f, 1.8f), "#5F8CA3");
            yield return null;
            CeoDesk(color);
        }
    }
}
