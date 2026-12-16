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

        void Vault()
        {
            var concrete = Look.Concrete(0.8f);
            var dark = Shapes.Mat(Shapes.Hex("#0B0C10"), 0.1f);
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            var steel = Shapes.Mat(Shapes.Hex("#8D949F"), 0.85f);
            var cyan = Shapes.Glow(Shapes.Hex("#5CE1E6"));
            var white = Shapes.Mat(Shapes.Hex("#EDEFF3"), 0.3f);

            Shapes.Box(root, P(W / 2, -0.26f, D / 2), V(W + 1.2f, 0.5f, D + 1.2f), Shapes.Mat(Shapes.Hex("#1C1F26"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, W, D), 0.0f, Look.Tile("#2A2E37", "#23262E", 0.5f), "Floor");
            Shapes.Box(root, P(-0.15f, 1.6f, D / 2), V(0.3f, 3.2f, D + 0.3f), concrete, "Left wall");
            // The right wall opens onto the tunnel to the hideout.
            float g0 = TunnelZ - 1.35f, g1 = TunnelZ + 1.35f;
            Shapes.Box(root, P(W + 0.15f, 1.6f, g0 / 2 - 0.075f), V(0.3f, 3.2f, g0 + 0.15f), concrete, "Right wall");
            Shapes.Box(root, P(W + 0.15f, 1.6f, (g1 + D) / 2 + 0.075f), V(0.3f, 3.2f, D - g1 + 0.15f), concrete, "Right wall");
            Shapes.Box(root, P(W + 0.15f, 2.95f, TunnelZ), V(0.3f, 0.5f, 2.8f), concrete, "Door lintel");
            Shapes.Box(root, P(W / 2, 1.6f, D + 0.15f), V(W + 0.6f, 3.2f, 0.3f), concrete, "Back wall");
            Shapes.Box(root, P(W / 2, 0.15f, -0.1f), V(W + 0.6f, 0.3f, 0.2f), concrete, "Front curb");
            // Glowing strips along the top of the walls and the floor edge.
            Shapes.Box(root, P(W / 2, 2.9f, D - 0.02f), V(W, 0.06f, 0.06f), cyan, "Strip");
            Shapes.Box(root, P(W / 2, 0.05f, D - 0.04f), V(W, 0.04f, 0.04f), cyan, "Strip");
            foreach (var x in new[] { 0.02f, W - 0.02f }) Shapes.Box(root, P(x, 2.9f, D / 2), V(0.06f, 0.06f, D), cyan, "Strip");
            foreach (var p in new[] { V(4.5f, 3.0f, 4), V(13.5f, 3.0f, 4), V(4.5f, 3.0f, 9.5f), V(13.5f, 3.0f, 9.5f), V(9, 3.0f, 7) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 10; l.intensity = 1.05f; l.color = Shapes.Hex("#EAF4FF"); l.shadows = LightShadows.None;
            }
            Town.Sign(P(5.4f, 2.3f, D - 0.03f), 180, "THE VAULT", "#5CE1E6", 3.2f, 0.62f, root);
            VaultTunnelDoor(concrete, steel);
            Dugout(-0.3f, W + 0.3f, true, false);

            // ----- The car elevator -----
            Shapes.Box(root, P(4.2f, 0.006f, 6.2f), V(3.1f, 0.01f, 5.5f), dark, "Shaft");
            foreach (var x in new[] { 2.55f, 5.85f }) Shapes.Box(root, P(x, 0.012f, 6.2f), V(0.16f, 0.012f, 5.7f), yellow, "Stripe");
            foreach (var z in new[] { 3.4f, 9.0f }) Shapes.Box(root, P(4.2f, 0.012f, z), V(3.4f, 0.012f, 0.16f), yellow, "Stripe");
            VaultLift = Group("Vault elevator", V(4.2f, 0, 6.2f)).transform;
            Shapes.Box(VaultLift, V(0, -0.02f, 0), V(2.9f, 0.08f, 5.3f), steel, "Plate");
            for (int i = -6; i <= 6; i++) Shapes.Box(VaultLift, V(0, 0.022f, i * 0.4f), V(2.7f, 0.006f, 0.05f), Shapes.Mat(Shapes.Hex("#767C86"), 0.8f), "Tread");
            foreach (var x in new[] { 2.6f, 5.8f }) Shapes.Box(root, P(x, 1.6f, 9.3f), V(0.14f, 3.2f, 0.14f), steel, "Rail");
            Shapes.Box(root, P(4.2f, 3.05f, 9.3f), V(3.4f, 0.14f, 0.14f), steel, "Rail top");
            // Keep people off the plate.
            for (int x = 3; x <= 4; x++) for (int z = 4; z <= 7; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));

            // ----- Stairs up, on the left wall by the entrance -----
            var door = Group("Stairs door", V(0.05f, 0, 2.2f));
            Shapes.Box(door.transform, V(0, 1.1f, 0), V(0.08f, 2.2f, 1.1f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.6f), "Door");
            Shapes.Box(door.transform, V(0.02f, 2.3f, 0), V(0.1f, 0.18f, 1.4f), steel, "Frame");
            Shapes.RoundedBox(door.transform, V(0.08f, 2.62f, 0), V(0.04f, 0.2f, 0.6f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Exit sign", false, 0.02f);
            Exit = MakeThing(door, "exit", "Stairs up to the garage", V(1.1f, 0, 2.2f), 270);

            // ----- Detailing station and tool wall along the back -----
            var cart = Group("Detail cart", V(7.4f, 0, 10.9f));
            Shapes.RoundedBox(cart.transform, V(0, 0.45f, 0), V(1.0f, 0.9f, 0.55f), Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.5f), "Cart", false, 0.04f);
            string[] bottles = { "#F2C14E", "#3DDC97", "#E5484D", "#F4F2EC" };
            for (int i = 0; i < 4; i++) Shapes.Cylinder(cart.transform, V(-0.33f + i * 0.22f, 1.03f, 0), V(0.09f, 0.13f, 0.09f), Shapes.Mat(Shapes.Hex(bottles[i]), 0.6f), "Bottle");
            Shapes.Cylinder(root, P(8.4f, 1.2f, 11.88f), V(0.5f, 0.06f, 0.5f), Shapes.Mat(Shapes.Hex("#1F1F24"), 0.5f), "Hose reel").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Block(V(7.4f, 0, 10.9f), 0, V(1.0f, 0.9f, 0.55f));
            var detail = MakeThing(cart, "detail", "Detailing station", V(7.4f, 0, 9.9f), 0);
            detail.Add(new Act { Name = "Detail the car", Minutes = 45, Main = Need.Fun, Gain = 22, Trains = Skill.Mechanic, Xp = 30, Anim = "pickup", Line = "Wax on, buff off.", Done = "Showroom shine!" });
            detail.Add(new Act { Name = "Ceramic coat the paint", Minutes = 90, Cost = 60, Main = Need.Fun, Gain = 30, Trains = Skill.Mechanic, Xp = 55, Anim = "pickup", Line = "Mirror finish, coming up.", Done = "You can see your face in it." });

            Shapes.Box(root, P(13.0f, 1.5f, D - 0.02f), V(2.6f, 1.3f, 0.04f), Shapes.Mat(Shapes.Hex("#C4A27A"), 0.2f), "Pegboard");
            foreach (var (x, y, c) in new[] { (12.1f, 1.7f, "#D9534F"), (12.5f, 1.4f, "#2F3542"), (12.9f, 1.75f, "#F2C14E"), (13.4f, 1.45f, "#4F7CC7"), (13.8f, 1.7f, "#2F3542") })
                Shapes.Box(root, P(x, y, D - 0.06f), V(0.08f, 0.42f, 0.04f), Shapes.Mat(Shapes.Hex(c), 0.5f), "Tool");
            var chest = Group("Tool chest", V(13.0f, 0, 11.45f));
            Shapes.RoundedBox(chest.transform, V(0, 0.55f, 0), V(1.6f, 1.1f, 0.65f), Shapes.Mat(Shapes.Hex("#C8322B"), 0.6f), "Chest", false, 0.04f);
            for (int i = 0; i < 4; i++) Shapes.Box(chest.transform, V(0, 0.3f + i * 0.22f, -0.34f), V(1.3f, 0.025f, 0.02f), steel, "Drawer");
            Block(V(13.0f, 0, 11.45f), 0, V(1.6f, 1.1f, 0.65f));
            var tools = MakeThing(chest, "toolchest", "Tool chest", V(13.0f, 0, 10.4f), 0);
            tools.Add(new Act { Name = "Tune the engine", Minutes = 60, Main = Need.Fun, Gain = 14, Also = new[] { (Need.Hygiene, -8f) }, Trains = Skill.Mechanic, Xp = 55, Anim = "punch", Line = "Let's find a little more power." });
            tools.Add(new Act { Name = "Organize the tools", Minutes = 30, Main = Need.Fun, Gain = 10, Trains = Skill.Mechanic, Xp = 20, Anim = "pickup", Line = "Everything in its place." });

            // ----- Show bays on the right -----
            for (int i = 0; i < 4; i++)
                Shapes.Box(root, P(9.4f + i * 2.8f, 0.006f, 6.6f), V(0.1f, 0.01f, 5.0f), white, "Bay line");
            for (int i = 0; i < 3; i++)
            {
                Town.Sign(P(10.8f + i * 2.8f, 2.5f, D - 0.03f), 180, "BAY " + (i + 2), "#3A3F4C", 1.3f, 0.4f, root);
                Shapes.Cylinder(root, P(10.8f + i * 2.8f, 0.04f, 8.6f), V(0.9f, 0.04f, 0.9f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.7f), "Turntable");
            }
            // Tire stacks between the bays.
            foreach (var x in new[] { 9.0f, 17.3f })
                for (int k = 0; k < 3; k++) Shapes.Cylinder(root, P(x, 0.13f + k * 0.26f, 10.6f), V(0.62f, 0.12f, 0.62f), Shapes.Mat(Shapes.Hex("#1C1C20"), 0.3f), "Tire");

            // ----- Lounge in the front right -----
            var couch = Put(new[] { "loungeSofaLong", "loungeSofa" }, V(14.2f, 0, 1.0f), 0, V(2.6f, 1.0f, 0.95f));
            Tint(couch, Shapes.Hex("#2F3542"));
            var tSofa = MakeThing(couch, "sofa", "Sofa", V(14.2f, 0, 2.0f), 180);
            tSofa.Seat = P(14.2f, 0, 1.08f); tSofa.SeatYaw = 0; tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Admire the ride", Minutes = 30, Main = Need.Fun, Gain = 26, Pose = Pose.Sit, Line = "Look at her shine." });
            tSofa.Add(new Act { Name = "Chill in the vault", Minutes = 60, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Energy, 4f) }, Pose = Pose.Sit, Line = "Best room in the house." });
            Put(new[] { "tableCoffeeGlass", "tableCoffee" }, V(14.2f, 0, 2.6f), 0, V(1.3f, 0.45f, 0.6f));
            var fridge = Put(new[] { "kitchenFridgeSmall", "kitchenFridge" }, V(17.3f, 0, 1.0f), 0, V(0.8f, 1.1f, 0.75f));
            var tFridge = MakeThing(fridge, "vaultfridge", "Drinks fridge", V(17.3f, 0, 2.0f), 180);
            tFridge.Add(new Act { Name = "Grab a soda", Minutes = 5, Main = Need.Hunger, Gain = 60, Also = new[] { (Need.Fun, 8f) }, Anim = "pickup", Loop = false, Line = "Ice cold." });
            Put(new[] { "pottedPlant" }, V(11.8f, 0, 0.7f), 0, V(0.6f, 1.2f, 0.6f));
        }
    }
}
