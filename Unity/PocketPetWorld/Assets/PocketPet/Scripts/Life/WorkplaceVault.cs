using UnityEngine;

namespace PocketPet
{
    /// The underground vault under the home garage: dark polished floor, concrete walls with
    /// glowing strips, the car elevator on the left, a detailing station and a tool wall, show
    /// bays for future cars, and a lounge corner with a sofa and a drinks fridge.
    public partial class Workplace
    {
        public Transform VaultLift { get; private set; }
        /// Where your car sits on the elevator plate down here.
        public Vector3 VaultSpot => O + new Vector3(4.2f, 0, 6.2f);

        // ---------- The way into the inner vault (LifeStrongroom.cs), in the front wall ----------

        public const float StrongDoorAt = 5.5f, StrongDoorW = 1.6f, StrongDoorH = 2.45f;
        Transform strongLeaf; public Thing StrongDoor { get; private set; } public float StrongDoorOpen { get; private set; }
        void StrongDoors()
        {
            var steel = Surf.Get("brushed", "#6A7079", 1); var dark = Shapes.Mat(Shapes.Hex("#1B1E24"), 0.5f); var gold = Shapes.Mat(Shapes.Hex("#D9A441"), 0.85f); float hw = StrongDoorW / 2;
            var g = Group("Inner vault door", V(StrongDoorAt, 0, 0)); var k = new Kit(); foreach (int e in new[] { -1, 1 }) { k.Box(dark, V(e * (hw + 0.08f), StrongDoorH / 2, 0.0f), V(0.16f, StrongDoorH, 0.36f)); k.Box(gold, V(e * (hw + 0.08f), StrongDoorH / 2, 0.185f), V(0.04f, StrongDoorH - 0.2f, 0.02f)); }
            k.Box(dark, V(0, StrongDoorH + 0.08f, 0.0f), V(StrongDoorW + 0.32f, 0.16f, 0.36f), 0, 0.5f, true, true); k.Box(dark, V(0, -0.05f, -0.1f), V(StrongDoorW, 0.1f, 0.24f)); k.Build(g.transform, "Frame", true, true);
            strongLeaf = new GameObject("Leaf").transform; strongLeaf.SetParent(g.transform, false); var d = new Kit(); d.Box(steel, V(0, StrongDoorH / 2, 0), V(StrongDoorW, StrongDoorH, 0.08f)); for (int r = 0; r < 4; r++) d.Box(dark, V(0, 0.35f + r * 0.55f, 0.045f), V(StrongDoorW - 0.2f, 0.04f, 0.02f));
            d.Tube(gold, V(0, 1.24f, 0.04f), V(0, 1.24f, 0.07f), 0.2f, 24); d.Tube(dark, V(0, 1.24f, 0.07f), V(0, 1.24f, 0.08f), 0.14f, 24); d.Build(strongLeaf, "Leaf", true, true);
            Town.Sign(P(StrongDoorAt, StrongDoorH + 0.4f, 0.1f), 0, "INNER VAULT", "#8A6A3C", 1.9f, 0.32f, root); var box = g.AddComponent<BoxCollider>(); box.center = V(0, 1.2f, 0.05f); box.size = V(StrongDoorW, 2.4f, 0.5f);
            StrongDoor = MakeThing(g, "strongdoor", "Inner vault", V(StrongDoorAt, 0, 1.4f), 180);
        }
        public void SetStrongDoor(float open) { StrongDoorOpen = open; strongLeaf.localPosition = V(Mathf.SmoothStep(0, 1, open) * (StrongDoorW + 0.02f), 0, -0.12f); }

        void Vault()
        {
            var concrete = Look.Concrete(0.8f);
            var dark = Shapes.Mat(Shapes.Hex("#0B0C10"), 0.1f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f);
            var cyan = Shapes.Glow(Shapes.Hex("#5CE1E6"));
            var white = Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.3f);

            // The right wall opens onto the tunnel to the hideout.
            Enclose(new Town.RoomLook
            {
                Floor = "terrazzo", FloorHex = "#4A4E56", Wall = "concrete", WallHex = "#8E9196", Back = "slabs", BackHex = "#6A6F78", Dado = "paint", DadoHex = "#2B3038", DadoH = 0.5f, Trim = "#3A3F48", Frame = "#1A1C20",
                Ceil = "truss", CeilHex = "#5A5F68", H = 3.7f, Lamp = "panel", Glow = "#F2F8FF", Light = "#EAF4FF", View = null, Power = 2.2f, Decor = Furnish("#5A4232", "#2B3038", "#C8322B", "#C9CED2", "#2F3542", "#25272B", true, 1)
            }, 0, W, Doorway(2, 2.2f), Doorway(3, TunnelZ, 2.7f, 2.7f), Doorway(0, WareDoorAt, WareDoorW, WareDoorH), Doorway(2, StationDoorAt, StationDoorW, StationDoorH), Doorway(1, StrongDoorAt, StrongDoorW, StrongDoorH));
            WareDoors(); SetWareDoor(0); StationDoors(); SetStationDoor(0); StrongDoors(); SetStrongDoor(0);
            // Glowing strips along the top of the walls and the floor edge.
            Shapes.Box(root, P(W / 2, 2.9f, D - 0.02f), V(W, 0.06f, 0.06f), cyan, "Strip");
            Shapes.Box(root, P(W / 2, 0.05f, D - 0.04f), V(W, 0.04f, 0.04f), cyan, "Strip");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 2.9f, D / 2), V(0.06f, 0.06f, D), cyan, "Strip");
            Town.Sign(P(5.4f, 2.3f, D - 0.03f), 180, "THE VAULT", "#5CE1E6", 3.2f, 0.62f, root);
            VaultTunnelDoor(concrete, steel);
            Dugout(-0.3f, W + 0.3f, true, false, true);

            // ----- The car elevator -----
            Shapes.Box(root, P(4.2f, 0.006f, 6.2f), V(3.1f, 0.01f, 5.5f), dark, "Shaft");
            foreach (var x in new[] { 2.55f, 5.85f }) Shapes.Box(root, P(x, 0.012f, 6.2f), V(0.16f, 0.012f, 5.7f), yellow, "Stripe");
            foreach (var z in new[] { 3.4f, 9.0f }) Shapes.Box(root, P(4.2f, 0.012f, z), V(3.4f, 0.012f, 0.16f), yellow, "Stripe");
            VaultLift = Group("Vault elevator", V(4.2f, 0, 6.2f)).transform;
            Shapes.Box(VaultLift, V(0, -0.02f, 0), V(2.9f, 0.08f, 5.3f), steel, "Plate");
            for (int i = -6; i <= 6; i++) Shapes.Box(VaultLift, V(0, 0.022f, i * 0.4f), V(2.7f, 0.006f, 0.05f), Shapes.Mat(Shapes.Hex("#767C86"), 0.8f), "Tread");
            foreach (var x in new[] { 2.6f, 5.8f }) Shapes.Box(root, P(x, 1.6f, 9.3f), V(0.14f, 3.2f, 0.14f), steel, "Rail");
            Shapes.Box(root, P(4.2f, 3.05f, 9.3f), V(3.4f, 0.14f, 0.14f), steel, "Rail top");

            // ----- Stairs up, on the left wall by the entrance -----
            var door = Group("Stairs door", V(0.05f, 0, 2.2f));
            Town.Fit.Door(door.transform, V(-0.05f, 0, 0), 270, "#3A3F4C", false, "EXIT", "#1F9D5C");
            Exit = MakeThing(door, "exit", "Stairs up to the garage", V(1.1f, 0, 2.2f), 270);

            // ----- Detailing station and tool wall along the back -----
            var cart = Group("Detail cart", V(7.4f, 0, 10.9f));
            Put(new[] { "detailCart" }, V(7.4f, 0, 10.9f), 180, V(1.0f, 0.95f, 0.5f), false);
            Put(new[] { "hoseReel" }, V(8.5f, 0.95f, 11.98f), 180, V(0.5f, 0.5f, 0.25f), false);
            var cartBox = cart.AddComponent<BoxCollider>(); cartBox.center = V(0, 0.6f, 0); cartBox.size = V(1.1f, 1.2f, 0.7f);
            Block(V(7.4f, 0, 10.9f), 0, V(1.0f, 0.9f, 0.55f));
            var detail = MakeThing(cart, "detail", "Detailing station", V(7.4f, 0, 9.9f), 0);
            detail.Add(new Act { Name = "Detail the car", Minutes = 45, Main = Need.Fun, Gain = 22, Trains = Skill.Mechanic, Xp = 30, Anim = "pickup", Line = "Wax on, buff off.", Done = "Showroom shine!" });
            detail.Add(new Act { Name = "Ceramic coat the paint", Minutes = 90, Cost = 60, Main = Need.Fun, Gain = 30, Trains = Skill.Mechanic, Xp = 55, Anim = "pickup", Line = "Mirror finish, coming up.", Done = "You can see your face in it." });

            Put(new[] { "pegTools" }, V(13.0f, 1.3f, 11.98f), 180, V(2.6f, 1.15f, 0.06f), false);
            var chest = Group("Tool chest", V(13.0f, 0, 11.45f));
            Put(new[] { "toolChest" }, V(13.0f, 0, 11.5f), 180, V(1.6f, 1.15f, 0.65f), false);
            Put(new[] { "workbench" }, V(15.4f, 0, 11.5f), 180, V(2.2f, 0.92f, 0.7f));
            var chestBox = chest.AddComponent<BoxCollider>(); chestBox.center = V(0, 0.6f, 0); chestBox.size = V(1.7f, 1.2f, 0.75f);
            Block(V(13.0f, 0, 11.45f), 0, V(1.6f, 1.1f, 0.65f));
            var tools = MakeThing(chest, "toolchest", "Tool chest", V(13.0f, 0, 10.4f), 0);
            tools.Add(new Act { Name = "Tune the engine", Minutes = 60, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Hygiene, -8f) }, Trains = Skill.Mechanic, Xp = 55, Anim = "punch", Line = "Let's find a little more power." });
            tools.Add(new Act { Name = "Organize the tools", Minutes = 30, Main = Need.Fun, Gain = 10, Trains = Skill.Mechanic, Xp = 20, Anim = "pickup", Line = "Everything in its place." });

            // ----- Show bays on the right -----
            for (int i = 0; i < 4; i++)
                Shapes.Box(root, P(9.4f + i * 2.8f, 0.006f, 6.6f), V(0.1f, 0.01f, 5.0f), white, "Bay line");
            for (int i = 0; i < 3; i++)
            {
                // All in one row over the light strip: lower down the tool board and the warehouse doors are in the way.
                Town.Sign(P(10.8f + i * 2.8f, 3.2f, D - 0.1f), 180, "BAY " + (i + 2), "#3A3F4C", 1.3f, 0.32f, root);
                Put(new[] { "carDisc" }, V(10.8f + i * 2.8f, 0, 6.6f), 0, V(2.5f, 0.05f, 2.5f), false);
            }
            // Tire stacks between the bays.
            foreach (var x in new[] { 9.0f, 17.3f })
                for (int k = 0; k < 4; k++) Put(new[] { "debris-tire" }, V(x, k * 0.23f, 10.6f), k * 25, V(0.66f, 0.23f, 0.66f), false);

            // ----- Lounge in the front right -----
            // Close to the wall, so it takes one row of squares and the gap before the coffee table stays open to walk through.
            var couch = Put(new[] { "loungeSofaLong", "loungeSofa" }, V(14.2f, 0, 0.62f), 0, V(2.6f, 1.0f, 0.95f));
            Tint(couch, Shapes.Hex("#2F3542"));
            var tSofa = MakeThing(couch, "sofa", "Sofa", V(14.2f, 0, 1.5f), 180);
            tSofa.Seat = P(14.2f, 0, 0.7f); tSofa.SeatYaw = 0; tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Admire the ride", Minutes = 30, Main = Need.Fun, Gain = 26, Pose = Pose.Sit, Line = "Look at her shine." });
            tSofa.Add(new Act { Name = "Chill in the vault", Minutes = 60, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, 4f) }, Pose = Pose.Sit, Line = "Best room in the house." });
            Put(new[] { "tableCoffeeGlass", "tableCoffee" }, V(14.2f, 0, 2.6f), 0, V(1.3f, 0.45f, 0.6f)); Rug(V(14.2f, 0.012f, 2.0f), V(4.0f, 0.01f, 2.6f), "#3E4654");
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(17.3f, 0, 1.0f), 0, V(0.8f, 1.1f, 0.75f));
            var tFridge = MakeThing(fridge, "vaultfridge", "Drinks fridge", V(17.3f, 0, 2.0f), 180);
            tFridge.Add(new Act { Name = "Grab a soda", Minutes = 5, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 8f) }, Anim = "pickup", Loop = false, Line = "Ice cold." });
            Put(new[] { "pottedPlant" }, V(11.8f, 0, 0.7f), 0, V(0.6f, 1.2f, 0.6f));
        }
    }
}
