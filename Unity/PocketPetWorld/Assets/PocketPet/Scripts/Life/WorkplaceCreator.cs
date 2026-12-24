using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Spark Lab on Main Street, inside: a camera and creator-gear shop. Gear walls on the back,
    /// a working photo set on the left (someone's posing on the stool), a cinema rig and LED
    /// panels in the middle, a green screen and a streaming desk with a streamer on the right,
    /// and the counter by the window.
    public partial class Workplace
    {
        static Town.RoomLook SparkLook(string accent) => new Town.RoomLook
        {
            Floor = "concrete", FloorHex = "#9FA2A5", Wall = "plaster", WallHex = "#ECEEF0", Back = "slabs", BackHex = "#3B3F46",
            Dado = null, Trim = "#2A2D33", Frame = "#1E2024", Ceil = "truss", CeilHex = "#2E3238", H = 4.3f, Lamp = "track", LampHex = "#1A1C20",
            Glow = "#F6FAFF", Light = "#FFF3E2", Power = 2.9f,
            Decor = Furnish("#B8885A", "#2A2D33", accent, "#E9ECEE", "#3A3F46", "#1E2024", false, 0, "#F2F2EE", "#2A2D33", accent, "#BFE3FF"),
        };

        IEnumerator SparkLabSteps(string name, string color, int seed)
        {
            Shell("concrete", "#9FA2A5", null, "#ECEEF0", color, name, color, 0.35f, false);
            yield return null;
            // The gear walls along the back.
            for (int i = 0; i < 3; i++) Put(new[] { "gearWall", "bookcaseOpen" }, V(4.4f + i * 3.7f, 0, 11.95f), 180, V(3.4f, 2.4f, 0.42f));
            yield return null;
            var wall = Group("Gear wall", V(8.1f, 0, 11.6f));
            Station(wall, "gearwall", "Gear wall", V(8.1f, 0, 10.6f), 0);

            yield return null;
            // The photo set on the left: paper backdrop, a stool, a ring light, two softboxes and a camera.
            Put(new[] { "backdrop" }, V(0.95f, 0, 7.6f), 90, V(3.0f, 2.7f, 1.2f));
            yield return null;
            Put(new[] { "stoolBar", "stoolBarSquare" }, V(2.3f, 0, 7.6f), 90, V(0.42f, 0.75f, 0.42f), false);
            yield return null;
            Put(new[] { "ringLight" }, V(4.3f, 0, 7.6f), 270, V(0.62f, 1.7f, 0.5f));
            yield return null;
            Put(new[] { "softbox" }, V(3.7f, 0, 5.9f), 305, V(0.7f, 1.9f, 0.7f));
            yield return null;
            Put(new[] { "softbox" }, V(3.7f, 0, 9.3f), 235, V(0.7f, 1.9f, 0.7f));
            yield return null;
            Put(new[] { "photoCam" }, V(4.9f, 0, 8.35f), 265, V(0.6f, 1.45f, 0.6f));
            yield return null;
            var set = Group("Photo set", V(2.3f, 0, 7.6f));
            Station(set, "set", "Photo set", V(3.0f, 0, 6.7f), 300);
            yield return null;
            Sitter("model", "Casual3_Female", seed + 1, V(2.3f, 0, 7.6f), 90, Gesture.Kind.Rest, null, 0.72f);
            yield return null;
            Stander("shooter", "Casual_Male", seed + 2, V(5.45f, 0, 8.4f), 270, Gesture.Kind.Point, P(4.9f, 1.4f, 8.35f));

            yield return null;
            // The middle: a cinema rig, LED panels and a table of cameras.
            Put(new[] { "cinemaCam" }, V(9.2f, 0, 8.4f), 200, V(0.9f, 1.6f, 0.9f));
            yield return null;
            Put(new[] { "ledPanel" }, V(10.9f, 0, 9.4f), 215, V(0.7f, 1.8f, 0.6f));
            yield return null;
            Put(new[] { "ledPanel" }, V(7.4f, 0, 9.6f), 150, V(0.7f, 1.8f, 0.6f));
            yield return null;
            Put(new[] { "glassCounter" }, V(8.6f, 0, 5.6f), 0, V(2.6f, 1.0f, 0.8f));
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "tripod" }, V(7.8f + i * 0.8f, 1.0f, 5.6f), 180, V(0.24f, 0.32f, 0.24f), false);
            yield return null;
            Stander("shopper1", "Casual2_Male", seed + 3, V(8.4f, 0, 4.6f), 10, Gesture.Kind.Point, P(8.4f, 1.1f, 5.6f));
            yield return null;
            Stander("shopper2", "Casual3_Male", seed + 4, V(10.2f, 0, 7.4f), 250, Gesture.Kind.Text);

            yield return null;
            // The right: green screen and a streaming desk with someone live.
            Put(new[] { "greenScreen" }, V(15.4f, 0, 11.0f), 180, V(3.4f, 2.5f, 1.8f));
            yield return null;
            Put(new[] { "streamDesk", "desk" }, V(17.2f, 0, 7.0f), 270, V(1.7f, 0.76f, 0.8f));
            yield return null;
            Put(new[] { "chairDesk" }, V(16.4f, 0, 7.0f), 90, V(0.6f, 1.05f, 0.6f), false);
            yield return null;
            Sitter("streamer", "Casual2_Female", seed + 5, V(16.4f, 0, 7.0f), 90, Gesture.Kind.Type, P(17.0f, 0.82f, 7.0f));
            yield return null;
            Put(new[] { "ringLight" }, V(15.2f, 0, 8.6f), 120, V(0.55f, 1.6f, 0.45f));
            yield return null;
            var desk = Group("Streaming desk", V(17.2f, 0, 7.0f));
            Station(desk, "stream", "Streaming desk", V(15.8f, 0, 6.2f), 70);

            yield return null;
            // The counter by the front window.
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 4.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(13.2f, 1.0f, 4.2f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            Put(new[] { "paperBags" }, V(15.0f, 1.02f, 4.3f), 0, V(0.7f, 0.26f, 0.22f), false);
            yield return null;
            var counter = Group("Counter", V(14, 0, 4.2f));
            Station(counter, "counter", "The counter", V(14, 0, 3.1f), 0);
            yield return null;
            Stander("clerk", "Casual_Male", seed + 6, V(13.6f, 0, 5.0f), 180, Gesture.Kind.Type, P(13.2f, 1.1f, 4.2f));

            yield return null;
            Rug(V(2.9f, 0.012f, 7.6f), V(2.6f, 0.01f, 3.4f), "#3A3F46");
            yield return null;
            Rug(V(15.4f, 0.012f, 9.2f), V(3.2f, 0.01f, 2.8f), "#2A2D33");
            yield return null;
            Plant(V(17.3f, 0, 1.0f)); Plant(V(11.6f, 0, 11.3f), 1.5f);
            yield return null;
            Town.Sign(P(8.1f, 3.25f, 11.9f), 180, "SPARK LAB  ·  CAMERAS · LIGHTS · STREAMING", color, 5.6f, 0.42f, root);
        }
    }
}
