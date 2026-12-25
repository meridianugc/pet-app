using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The rooms behind the six Summit Street doors: Sudsy Car Wash (cars roll through behind glass), Spin City
    /// Laundromat, Pressed Dry Cleaners, Ruby Diner, Sharp Edge Barbers and Iron & Ink Tattoo. LifeRow.cs gives
    /// them their doors and what you can do there; FittingsRow.cs has their furniture.
    public partial class Workplace
    {
        public RowMoves Turning { get; private set; }

        static Town.RoomLook RowLook(string room, string accent)
        {
            switch (room)
            {
                case "rowcarwash": return new Town.RoomLook { Floor = "terrazzo", FloorHex = "#C9D2D6", Wall = "plaster", WallHex = "#E4EEF2", Back = "tile", BackHex = "#2F7FA8", Dado = "tile", DadoHex = "#2C8FC2", DadoH = 1.1f, Trim = "#F2F6F7", Frame = "#1E2E3A", Ceil = "truss", CeilHex = "#C3D0D6", H = 4.0f, Lamp = "bay", LampHex = "#2B3A44", Glow = "#F4FAFF", Light = "#E6F4FF", Decor = Furnish("#8C6A48", "#23465C", accent, "#E4E8E8", "#2F6F94", "#22282E", false, 2, "#2EC5FF", "#F2C230", "#E5484D", "#3DDC97", "#F2F0EA") };
                case "rowlaundromat": return new Town.RoomLook { Floor = "tile", FloorHex = "#D8D3E0", Wall = "plaster", WallHex = "#EFEAF6", Back = "tile", BackHex = "#B9A8E0", Dado = "tile", DadoHex = "#7F62CC", DadoH = 1.05f, Trim = "#F6F3FA", Frame = "#352A55", Ceil = "grid", CeilHex = "#F4F2F8", Lamp = "panel", Glow = "#FAF8FF", Light = "#F2EEFF", Decor = Furnish("#B08A62", "#5B468F", accent, "#EEEAF2", "#F2B544", "#2A2733", false, 2, "#8E6CDE", "#F2B544", "#4FB8C9", "#F2F0EA") };
                case "rowdrycleaners": return new Town.RoomLook { Floor = "planks", FloorHex = "#B58E66", Wall = "plaster", WallHex = "#E8F0EC", Back = "tile", BackHex = "#DDE9E4", Dado = "panel", DadoHex = "#2F6F6A", DadoH = 1.05f, Trim = "#F3F6F2", Frame = "#1F3E3C", Ceil = "plaster", CeilHex = "#F4F6F2", H = 3.7f, Lamp = "dome", LampHex = "#2F6F6A", Decor = Furnish("#8F6440", "#2B5552", accent, "#EFEBE0", "#3F8F88", "#25302F", false, 5, "#26324A", "#E9E4DA", "#7A2E3A", "#8FA88C") };
                case "rowdiner": return new Town.RoomLook { Floor = "tile", FloorHex = "#F0EBDF", Wall = "plaster", WallHex = "#F6E6C8", Back = "tile", BackHex = "#F4F1E8", Dado = "tile", DadoHex = "#A82A34", DadoH = 1.05f, Trim = "#C9CDD0", Frame = "#8E1F2A", Ceil = "grid", CeilHex = "#F6F1E4", Lamp = "dome", LampHex = "#B3222E", Decor = Furnish("#8A4A30", "#A3222E", accent, "#EDE9DE", "#C22A30", "#1C1D20", false, 2, "#C8202A", "#E9B52A", "#F2F0EA", "#6B3A24") };
                case "rowbarber": return new Town.RoomLook { Floor = "planks", FloorHex = "#6A4830", Wall = "plaster", WallHex = "#D8CDB6", Back = "boards", BackHex = "#2C3B4A", Dado = "boards", DadoHex = "#2C3B4A", DadoH = 1.15f, Trim = "#C9A35A", Frame = "#1B222B", Ceil = "beams", CeilHex = "#EDE3CF", Lamp = "globe", LampHex = "#B8924A", Light = "#FFE2B8", Decor = Furnish("#6B4229", "#25303D", "#A3322E", "#E6DFD0", "#7A2A22", "#1E1D1C", false, 2, "#7A3B1E", "#2F5A45", "#C9A35A", "#E8E1D0") };
                case "rowtattoo": return new Town.RoomLook { Floor = "planks", FloorHex = "#4A3A30", Wall = "brick", WallHex = "#6E4236", Back = "brick", BackHex = "#3A3436", Dado = null, Trim = "#1E1C1E", Frame = "#141416", Ceil = "truss", CeilHex = "#3E3B3E", H = 4.0f, Lamp = "track", LampHex = "#17181A", Glow = "#FFF2DC", Light = "#FFE4C4", Power = 2.8f, Decor = Furnish("#5A3626", "#1E1E22", "#C22A3C", "#3A3638", "#26262A", "#141416", false, 1, "#C22A3C", "#1E1E22", "#C9A35A", "#E8E1D0") };
            }
            return null;
        }



        /// A place to sit that you can tap, on furniture that's already there.
        Thing RowSeat(string id, string title, Vector3 seat, float yaw, float high, Vector3 stand, Vector3? tap = null)
        {
            var g = Group(title, tap ?? V(seat.x, 0, seat.z)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.6f, 0); c.size = V(0.9f, 1.2f, 0.9f);
            var t = Station(g, id, title, stand, yaw + 180); t.Seat = P(seat.x, 0, seat.z); t.SeatYaw = yaw; t.SeatHeight = high; return t;
        }

        /// A run of counter with its two sides: where you'd ring people up, and where they order.
        void RowCounter(float x0, float x1, float z, string custom, string customTitle)
        {
            for (float x = x0 + 0.5f; x < x1; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, z), 0, V(1.0f, 1.0f, 0.7f));
            void Half(string id, string title, float a, float b, float stand, float face) { var g = Group(title, V((a + b) / 2, 0, z)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.65f, 0); c.size = V(b - a, 1.3f, 0.8f); Station(g, id, title, V((a + b) / 2, 0, stand), face); }
            float mid = (x0 + x1) / 2; Half("work", "Behind the counter", mid + 0.05f, x1, z + 1.1f, 180); Half(custom, customTitle, x0, mid - 0.05f, z - 1.1f, 0);
        }

        // ---------- Sudsy Car Wash ----------

        /// A lobby in front, and behind a wall of glass the tunnel itself: cars ride left to right through soap, brushes and rinse.
        IEnumerator RowCarWashSteps(string name, string color, int seed)
        {
            Shell("terrazzo", "#C9D2D6", null, "#E4EEF2", color, name, color, 0.5f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            yield return null;
            const float glass = 6.4f, lane = 9.2f;
            Shapes.Box(root, P(9, 0.2f, glass), V(18, 0.4f, 0.16f), Shapes.Mat(Shapes.Hex("#23465C"), 0.4f), "Curb");
            Glass(V(9, 1.75f, glass), V(17.9f, 2.7f, 0.06f));
            Shapes.Box(root, P(9, 3.55f, glass), V(18, 0.9f, 0.16f), Shapes.Mat(Shapes.Hex("#23465C"), 0.4f), "Beam over the glass");
            for (int x = 0; x < 18; x++) for (int z = 6; z < 12; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            yield return null;
            // The track: a wet dark floor, a drain down the middle, yellow rails for the wheels.
            Shapes.Box(root, P(9, 0.008f, lane), V(18, 0.016f, 5.1f), Shapes.Mat(Shapes.Hex("#3A444B"), 0.86f), "Wet floor");
            Shapes.Box(root, P(9, 0.02f, lane), V(18, 0.012f, 0.34f), Shapes.Mat(Shapes.Hex("#1B2024"), 0.5f), "Drain");
            foreach (int e in new[] { -1, 1 }) Shapes.Box(root, P(9, 0.05f, lane + e * 1.12f), V(18, 0.1f, 0.1f), Shapes.Mat(Shapes.Hex("#E8B021"), 0.45f), "Wheel rail");
            Put(new[] { "stripCurtain" }, V(0.02f, 0, lane), 90, V(3.3f, 2.6f, 0.1f), false); Put(new[] { "stripCurtain" }, V(17.98f, 0, lane), 270, V(3.3f, 2.6f, 0.1f), false);
            yield return null;
            foreach (var x in new[] { 3.2f, 7.4f, 12.2f, 15.2f }) { Put(new[] { "washArch" }, V(x, 0, lane), 90, V(3.8f, 2.7f, 0.24f), false); yield return null; }
            foreach (var x in new[] { 5.2f, 9.8f }) { foreach (int e in new[] { -1, 1 }) Turning.Spin(Put(new[] { "washBrush" }, V(x, 0, lane + e * 1.42f), 0, V(1.0f, 2.1f, 1.0f), false).transform, Vector3.up, e * 210); yield return null; }
            Turning.Spin(Put(new[] { "washRoller" }, V(8.6f, 1.86f, lane), 90, V(2.7f, 0.8f, 0.8f), false).transform, Vector3.right, 240);
            foreach (int e in new[] { -1, 1 }) Shapes.Box(root, P(8.6f, 1.2f, lane + e * 1.72f), V(0.16f, 2.4f, 0.16f), Shapes.Mat(Shapes.Hex("#8C979E"), 0.7f), "Roller post");
            yield return null;
            string[] kits = { "bl-wagon", "bl-hatch", "bl-sedan" }, paint = { "#B3322A", "#E9E6DC", "#2A4F8A" };
            for (int i = 0; i < 3; i++)
            {
                var prefab = Catalog.Find(kits[i]); if (prefab == null) continue;
                var h = new GameObject("Car being washed").transform; h.SetParent(root, false); h.localPosition = P(-3, 0.06f, lane); h.localRotation = Quaternion.Euler(0, 90, 0);
                var m = Object.Instantiate(prefab, h, false); BlenderCar.Dress(m, Shapes.Hex(paint[i])); Catalog.Fit(h, m.transform, V(1.95f, 0, 20f), true); Turning.AddCar(h);
                yield return null;
            }
            Turning.Lane(P(0, 0, lane), Resources.Load<Material>("PocketPet/Particle"), root);
            yield return null;
            // The lobby.
            RowCounter(8.6f, 12.6f, 3.3f, "buy", "Order a wash");
            Put(new[] { "computerScreen" }, V(11.6f, 1.0f, 3.3f), 0, V(0.45f, 0.4f, 0.2f), false);
            Put(new[] { "plantSmall2" }, V(8.95f, 1.0f, 3.3f), 0, V(0.24f, 0.3f, 0.24f), false);
            yield return null;
            Stander("clerk", "Casual3_Male", seed + 1, V(12.1f, 0, 4.2f), 180, PocketPet.Gesture.Kind.Type, P(11.6f, 1.1f, 3.5f));
            yield return null;
            Put(new[] { "loungeSofa" }, V(3.4f, 0, 4.0f), 0, V(2.2f, 0.8f, 0.9f)); RowSeat("seat", "Watch the wash", V(3.0f, 0, 4.1f), 0, 0.46f, V(3.0f, 0, 5.2f));
            yield return null;
            Sitter("waiting", "Casual2_Female", seed + 4, V(4.0f, 0, 4.1f), 0, PocketPet.Gesture.Kind.Text);
            Put(new[] { "chairCushion" }, V(6.2f, 0, 4.3f), 340, V(0.5f, 0.9f, 0.5f)); Put(new[] { "tableCoffee" }, V(5.3f, 0, 5.4f), 0, V(0.8f, 0.42f, 0.5f));
            yield return null;
            Put(new[] { "gondola" }, V(6.0f, 0, 1.7f), 270, V(1.9f, 1.4f, 0.6f)); Put(new[] { "gondola" }, V(6.6f, 0, 1.7f), 90, V(1.9f, 1.4f, 0.6f)); Put(new[] { "detailCart" }, V(1.0f, 0, 5.5f), 90, V(0.7f, 0.95f, 0.45f));
            yield return null;
            Put(new[] { "vending" }, V(17.5f, 0, 1.0f), 270, V(0.95f, 1.85f, 0.8f)); Put(new[] { "waterCooler" }, V(17.6f, 0, 2.0f), 270, V(0.36f, 1.2f, 0.36f)); Put(new[] { "pottedPlant" }, V(8.6f, 0, 0.8f), 0, V(0.6f, 1.2f, 0.6f));
            yield return null;
            var panel = Group("Wash controls", V(13.9f, 0, 6.05f)); Put(new[] { "washPanel" }, V(13.9f, 0, 6.05f), 180, V(0.75f, 1.35f, 0.32f), false); Station(panel, "panel", "Wash controls", V(13.9f, 0, 5.2f), 0);
            Town.Sign(P(5.0f, 3.55f, glass - 0.1f), 180, "SOAP   SCRUB   RINSE   SHINE", "#1F8FC2", 5.2f, 0.42f, root);
            yield return null;
            Stander("customer", "Suit_Male", seed + 6, V(7.4f, 0, 5.4f), 20, PocketPet.Gesture.Kind.Arms);
            BizBoss("Casual_Bald", V(14.0f, 0, 2.2f), 260, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            RowDesk(V(15.9f, 0, 4.5f), color);
        }

        /// The owner's desk where the usual corner is taken: you sit with your back to the glass.
        void RowDesk(Vector3 at, string color)
        {
            Put(new[] { "desk" }, at, 0, V(1.8f, 0.8f, 0.9f)); Put(new[] { "chairDesk" }, at + V(0, 0, 0.9f), 180, V(0.6f, 1.0f, 0.6f), false);
            Put(new[] { "laptop" }, at + V(0, 0.78f, -0.05f), 0, V(0.4f, 0.25f, 0.3f), false); Put(new[] { "lampSquareTable" }, at + V(0.7f, 0.78f, -0.1f), 0, V(0.3f, 0.5f, 0.3f), false);
            Put(new[] { "filing" }, at + V(1.75f, 0, 1.2f), 270, V(0.5f, 1.05f, 0.55f)); Rug(at + V(0, 0.012f, 0.1f), V(3.0f, 0.01f, 2.4f), "#3E5566");
            Station(Group("CEO desk", at), "ceo", "Your desk", at + V(0, 0, -0.95f), 0);
        }

        // ---------- Spin City Laundromat ----------

        IEnumerator RowLaundrySteps(string name, string color, int seed)
        {
            Shell("tile", "#D8D3E0", null, "#EFEAF6", color, name, color, 0.5f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            yield return null;
            // Ten big washers along the back, most of them turning.
            for (int i = 0; i < 10; i++)
            {
                float x = 3.1f + i * 0.92f; Put(new[] { "coinWasher" }, V(x, 0, 11.58f), 180, V(0.88f, 1.2f, 0.8f));
                if (i == 4) { yield return null; continue; }   // this one's free
                var load = Put(new[] { "washLoad" }, V(x, 0.564f, 11.135f), 180, V(0.46f, 0.46f, 0.03f), false); if (i != 7) Turning.Spin(load.transform, Vector3.forward, (i % 2 == 0 ? 150 : -110) - i * 9, true);
                yield return null;
            }
            Put(new[] { "bookcaseOpenLow" }, V(1.3f, 0, 11.65f), 180, V(1.5f, 1.0f, 0.45f)); Put(new[] { "laundryPile" }, V(1.0f, 1.0f, 11.65f), 180, V(0.36f, 0.3f, 0.3f), false); Put(new[] { "laundryPile" }, V(1.6f, 1.0f, 11.65f), 180, V(0.36f, 0.4f, 0.3f), false);
            var wash = Group("Washers", V(6.78f, 0, 11.4f)); Station(wash, "wash", "A free washer", V(6.78f, 0, 10.2f), 0);
            yield return null;
            for (int i = 0; i < 6; i++) { Put(new[] { "dryerStack" }, V(0.45f, 0, 4.7f + i * 0.98f), 90, V(0.94f, 2.0f, 0.84f)); yield return null; }
            Station(Group("Dryers", V(0.5f, 0, 6.66f)), "dry", "The dryers", V(1.8f, 0, 6.66f), 270);
            // Folding tables in the middle, carts around them.
            foreach (var x in new[] { 5.2f, 7.6f }) { Put(new[] { "table" }, V(x, 0, 6.9f), 0, V(2.3f, 0.9f, 1.0f)); for (int i = 0; i < 3; i++) Put(new[] { "laundryPile" }, V(x - 0.75f + i * 0.7f, 0.9f, 6.75f + i % 2 * 0.25f), i * 20, V(0.36f, 0.2f + (i + seed) % 3 * 0.09f, 0.3f), false); yield return null; }
            Put(new[] { "laundryCart" }, V(3.2f, 0, 8.6f), 20, V(0.9f, 1.75f, 0.6f)); Put(new[] { "laundryCart" }, V(9.9f, 0, 8.6f), 80, V(0.9f, 1.75f, 0.6f)); Put(new[] { "laundryCart" }, V(12.1f, 0, 10.9f), 0, V(0.9f, 1.75f, 0.6f));
            yield return null;
            Stander("folder", "Casual3_Female", seed + 2, V(5.2f, 0, 7.9f), 180, PocketPet.Gesture.Kind.Wipe, P(5.2f, 1.0f, 7.0f));
            Stander("washing", "Casual_Male", seed + 5, V(4.9f, 0, 10.2f), 0, PocketPet.Gesture.Kind.Repair, P(4.94f, 0.8f, 11.1f));
            yield return null;
            // Seats by the window, the attendant's counter, machines along the right wall.
            foreach (var x in new[] { 4.6f, 7.0f }) Put(new[] { "bench" }, V(x, 0, 1.3f), 0, V(2.0f, 0.46f, 0.5f));
            RowSeat("seat", "Window bench", V(7.4f, 0, 1.4f), 0, 0.46f, V(7.4f, 0, 2.4f)); Sitter("reader", "OldClassy_Female", seed + 3, V(4.4f, 0, 1.4f), 0, PocketPet.Gesture.Kind.Text, null, 0.46f);
            yield return null;
            RowCounter(10.6f, 14.6f, 4.2f, "buy", "Drop off your laundry"); Put(new[] { "computerScreen" }, V(13.4f, 1.0f, 4.2f), 0, V(0.45f, 0.4f, 0.2f), false); Put(new[] { "laundryPile" }, V(11.0f, 1.0f, 4.2f), 10, V(0.36f, 0.3f, 0.3f), false); Put(new[] { "paperBags" }, V(12.0f, 1.0f, 4.3f), 0, V(0.6f, 0.26f, 0.22f), false);
            yield return null;
            Stander("clerk", "Casual2_Female", seed + 7, V(14.1f, 0, 5.1f), 180, PocketPet.Gesture.Kind.Type, P(13.4f, 1.1f, 4.4f));
            Put(new[] { "vending" }, V(17.5f, 0, 1.4f), 270, V(0.95f, 1.85f, 0.8f)); Put(new[] { "vending" }, V(17.5f, 0, 2.45f), 270, V(0.95f, 1.85f, 0.8f));
            var arcade = Group("Arcade", V(17.35f, 0, 5.6f)); Put(new[] { "arcade" }, V(17.35f, 0, 5.6f), 270, V(0.8f, 1.95f, 0.95f)); Put(new[] { "arcade" }, V(17.35f, 0, 6.6f), 270, V(0.8f, 1.95f, 0.95f)); Station(arcade, "arcade", "Arcade games", V(16.1f, 0, 5.6f), 90);
            Put(new[] { "televisionModern" }, V(9.4f, 2.05f, 11.9f), 180, V(1.3f, 0.75f, 0.1f), false);
            Put(new[] { "pottedPlant" }, V(9.6f, 0, 1.0f), 0, V(0.6f, 1.2f, 0.6f));
            yield return null;
            BizBoss("OldClassy_Female", V(12.2f, 0, 7.8f), 220, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        // ---------- Pressed Dry Cleaners ----------

        IEnumerator RowCleanersSteps(string name, string color, int seed)
        {
            Shell("planks", "#B58E66", null, "#E8F0EC", color, name, color, 0.6f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            yield return null;
            // Everything that's done rides round on the overhead rail.
            const float rw = 8.6f, rd = 1.5f, rh = 2.3f; var mid = V(7.2f, 0, 7.7f);
            Put(new[] { "garmentRail" }, mid, 0, V(rw, rh, rd), false); Block(mid, 0, V(rw - 0.2f, 2, rd + 0.2f));
            yield return null;
            var bags = new List<Transform>(); float round = 2 * (rw - rd) + Mathf.PI * rd; int n = Mathf.FloorToInt(round / 0.42f);
            for (int i = 0; i < n; i++) { var b = Town.Fit.Make(root, "baggedClothes", O + mid, 0, V(i % 3 == 0 ? 0.48f : 0.44f, i % 4 == 1 ? 1.25f : 1.0f, 0.12f), i * 3 + i / 4); foreach (var r in b.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bags.Add(b.transform); if (i % 6 == 5) yield return null; }
            Turning.Rail(bags, O + mid + V(0, rh - 0.05f, 0), rw / 2 - rd / 2, rd / 2);
            yield return null;
            RowCounter(5.0f, 11.0f, 4.4f, "buy", "Pick-up counter"); Put(new[] { "computerScreen" }, V(9.6f, 1.0f, 4.4f), 0, V(0.45f, 0.4f, 0.2f), false); Put(new[] { "laundryPile" }, V(8.4f, 1.0f, 4.4f), 0, V(0.36f, 0.24f, 0.3f), false); Put(new[] { "plantSmall1" }, V(5.3f, 1.0f, 4.4f), 0, V(0.22f, 0.3f, 0.22f), false);
            yield return null;
            Stander("clerk", "Casual3_Female", seed + 1, V(10.3f, 0, 5.4f), 200, PocketPet.Gesture.Kind.Type, P(9.6f, 1.1f, 4.6f)); Stander("customer", "Suit_Male", seed + 3, V(9.2f, 0, 3.4f), 0, PocketPet.Gesture.Kind.Talk);
            yield return null;
            foreach (var x in new[] { 3.6f, 6.0f }) Put(new[] { "steamPress" }, V(x, 0, 11.1f), 180, V(1.5f, 1.5f, 1.1f));
            Station(Group("Steam press", V(6.0f, 0, 11.0f)), "press", "Steam press", V(6.0f, 0, 9.9f), 0); Stander("presser", "Casual_Male", seed + 5, V(3.6f, 0, 9.9f), 0, PocketPet.Gesture.Kind.Wipe, P(3.5f, 0.95f, 10.8f)); Turning.Steam(P(3.5f, 1.05f, 11.1f));
            yield return null;
            // The tailor.
            Put(new[] { "desk" }, V(9.2f, 0, 11.3f), 180, V(1.7f, 0.78f, 0.8f)); Put(new[] { "sewingMachine" }, V(9.0f, 0.78f, 11.35f), 180, V(0.42f, 0.34f, 0.22f), false); Put(new[] { "chairDesk" }, V(9.1f, 0, 10.4f), 0, V(0.55f, 0.9f, 0.55f), false); Sitter("tailor", "OldClassy_Female", seed + 6, V(9.1f, 0, 10.4f), 0, PocketPet.Gesture.Kind.Repair, P(9.0f, 0.9f, 11.1f), 0.48f);
            Put(new[] { "clothesRail" }, V(11.9f, 0, 11.4f), 180, V(2.0f, 1.7f, 0.5f)); Put(new[] { "bookcaseOpen" }, V(1.2f, 0, 11.65f), 180, V(1.6f, 2.1f, 0.45f));
            yield return null;
            // Fittings: a tall mirror on the right wall, two forms by the window.
            Put(new[] { "mirrorWall" }, V(17.97f, 0, 5.0f), 270, V(2.0f, 2.3f, 0.06f), false); Rug(V(16.8f, 0.012f, 5.0f), V(1.6f, 0.01f, 1.6f), "#2F6F6A"); var mirror = Group("Fitting mirror", V(17.7f, 0, 5.0f)); var mc = mirror.AddComponent<BoxCollider>(); mc.center = V(0, 1.1f, 0); mc.size = V(0.5f, 2.2f, 2.0f); Station(mirror, "mirror", "Fitting mirror", V(16.5f, 0, 5.0f), 90);
            foreach (var x in new[] { 6.4f, 7.6f }) Put(new[] { "mannequin" }, V(x, 0, 1.2f), 180, V(0.5f, 1.8f, 0.4f));
            Put(new[] { "loungeDesignChair" }, V(11.2f, 0, 1.4f), 0, V(0.8f, 0.85f, 0.8f)); RowSeat("seat", "Armchair", V(11.2f, 0, 1.5f), 0, 0.42f, V(11.2f, 0, 2.6f)); Put(new[] { "sideTable" }, V(12.2f, 0, 1.2f), 0, V(0.5f, 0.5f, 0.45f)); Put(new[] { "pottedPlant" }, V(3.6f, 0, 0.9f), 0, V(0.6f, 1.3f, 0.6f));
            // Unclaimed for ninety days, so it's for sale.
            foreach (var x in new[] { 14.2f, 16.4f }) Put(new[] { "clothesRail" }, V(x, 0, 1.6f), 0, V(1.8f, 1.6f, 0.5f)); Town.Sign(P(17.95f, 2.6f, 2.2f), 270, "NEVER PICKED UP · $10", "#2F6F6A", 2.4f, 0.42f, root);
            yield return null;
            BizBoss("Suit_Female", V(13.4f, 0, 6.4f), 220, PocketPet.Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        // ---------- Ruby Diner ----------

        IEnumerator RowDinerSteps(string name, string color, int seed)
        {
            Shell("tile", "#F0EBDF", null, "#F6E6C8", color, name, color, 0.75f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            Put(new[] { "checker" }, V(9, 0.014f, 6), 0, V(18, 0.01f, 12), false);
            yield return null;
            // Three red booths under the front windows.
            for (int i = 0; i < 3; i++)
            {
                float x = 5.0f + i * 3.9f; foreach (int e in new[] { -1, 1 }) Put(new[] { "dinerBench" }, V(x + e * 1.12f, 0, 1.25f), e < 0 ? 90 : 270, V(1.4f, 1.15f, 0.72f));
                Put(new[] { "dinerTable" }, V(x, 0, 1.25f), 0, V(1.05f, 0.76f, 1.3f)); yield return null;
                if (i < 2) { Sitter("booth" + i, i == 0 ? "Casual2_Female" : "Suit_Male", seed + i, V(x - 1.0f, 0, 1.25f), 90, i == 0 ? PocketPet.Gesture.Kind.Talk : PocketPet.Gesture.Kind.Sip, null, 0.47f); if (i == 0) Sitter("date", "Casual3_Male", seed + 8, V(x + 1.0f, 0, 1.25f), 270, PocketPet.Gesture.Kind.Talk, null, 0.47f); foreach (int e in new[] { -1, 1 }) { if (i == 1 && e > 0) continue; Put(new[] { "dinerPlate" }, V(x + e * 0.3f, 0.765f, 1.1f), 0, V(0.27f, 0.1f, 0.27f), false); Put(new[] { "milkshake" }, V(x + e * 0.36f, 0.76f, 1.38f), 0, V(0.09f, 0.24f, 0.09f), false); } }
                yield return null;
            }
            RowSeat("booth", "Booth", V(11.8f, 0, 1.25f), 90, 0.47f, V(12.8f, 0, 2.6f), V(12.8f, 0, 1.25f));
            // The counter with its stools.
            for (float x = 4.5f; x <= 11.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 6.8f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            for (int i = 0; i < 6; i++) Put(new[] { "dinerStool" }, V(4.8f + i * 1.2f, 0, 5.95f), 0, V(0.42f, 0.7f, 0.42f), false);
            Sitter("regular", "Casual_Bald", seed + 3, V(4.8f, 0, 5.95f), 0, PocketPet.Gesture.Kind.Sip, null, 0.7f); Sitter("trucker", "Casual_Male", seed + 11, V(6.0f, 0, 5.95f), 0, PocketPet.Gesture.Kind.Talk, null, 0.7f); Put(new[] { "dinerPlate" }, V(6.0f, 1.0f, 6.6f), 0, V(0.27f, 0.1f, 0.27f), false); Put(new[] { "mug" }, V(4.8f, 1.0f, 6.6f), 0, V(0.09f, 0.1f, 0.09f), false);
            RowSeat("stool", "Counter stool", V(8.4f, 0, 5.95f), 0, 0.7f, V(8.4f, 0, 4.9f));
            yield return null;
            Put(new[] { "pieCase" }, V(7.2f, 1.0f, 6.9f), 0, V(0.95f, 0.5f, 0.42f), false); Put(new[] { "computerScreen" }, V(11.2f, 1.0f, 6.8f), 0, V(0.45f, 0.4f, 0.2f), false); Put(new[] { "kitchenCoffeeMachine" }, V(10.0f, 1.0f, 6.95f), 0, V(0.4f, 0.45f, 0.35f), false); Put(new[] { "milkshake" }, V(9.3f, 1.0f, 6.75f), 0, V(0.09f, 0.24f, 0.09f), false);
            var till = Group("Till", V(11.3f, 0, 6.8f)); var tc = till.AddComponent<BoxCollider>(); tc.center = V(0, 0.7f, 0); tc.size = V(1.2f, 1.4f, 0.8f); Station(till, "work", "The till", V(11.3f, 0, 7.9f), 180);
            yield return null;
            // The kitchen along the back.
            Put(new[] { "kitchenFridgeLarge" }, V(1.0f, 0, 11.45f), 180, V(1.0f, 2.0f, 0.8f)); Put(new[] { "kitchenSink" }, V(2.4f, 0, 11.45f), 180, V(1.0f, 0.9f, 0.8f)); Put(new[] { "kitchenCabinet" }, V(3.4f, 0, 11.45f), 180, V(1.0f, 0.9f, 0.8f)); Put(new[] { "plateStack" }, V(3.4f, 0.9f, 11.45f), 0, V(0.3f, 0.25f, 0.3f), false);
            yield return null;
            for (int i = 0; i < 2; i++) Put(new[] { "kitchenStove" }, V(5.2f + i * 1.1f, 0, 11.45f), 180, V(1.05f, 0.9f, 0.8f)); Put(new[] { "hoodLarge" }, V(5.75f, 2.2f, 11.6f), 180, V(2.6f, 0.6f, 0.7f), false); Put(new[] { "fryer" }, V(7.3f, 0, 11.45f), 180, V(0.8f, 1.05f, 0.75f)); Put(new[] { "chopBoard" }, V(8.5f, 0.9f, 11.4f), 180, V(0.45f, 0.1f, 0.3f), false); foreach (var x in new[] { 8.5f, 9.5f }) Put(new[] { "kitchenCabinetDrawer" }, V(x, 0, 11.45f), 180, V(1.0f, 0.9f, 0.8f)); Put(new[] { "kitchenBlender" }, V(9.6f, 0.9f, 11.5f), 180, V(0.2f, 0.4f, 0.2f), false);
            Put(new[] { "menuBoard" }, V(10.6f, 1.7f, 11.98f), 180, V(2.4f, 1.1f, 0.05f), false);
            Turning.Steam(P(5.2f, 1.0f, 11.4f));
            yield return null;
            Stander("cook", "Chef_Female", seed + 2, V(5.6f, 0, 10.4f), 0, PocketPet.Gesture.Kind.Pour, P(5.5f, 1.0f, 11.3f)); Stander("server", "Casual3_Female", seed + 4, V(4.9f, 0, 7.9f), 180, PocketPet.Gesture.Kind.Pour, P(4.9f, 1.15f, 6.9f)); Stander("waiter", "Casual2_Male", seed + 6, V(6.9f, 0, 2.7f), 210, PocketPet.Gesture.Kind.Write);
            yield return null;
            var juke = Group("Jukebox", V(17.55f, 0, 5.4f)); Put(new[] { "jukebox" }, V(17.55f, 0, 5.4f), 270, V(1.0f, 1.65f, 0.62f)); Station(juke, "jukebox", "Jukebox", V(16.3f, 0, 5.4f), 90); Put(new[] { "pottedPlant" }, V(17.3f, 0, 0.9f), 0, V(0.6f, 1.2f, 0.6f));
            Town.Sign(P(17.95f, 2.65f, 5.4f), 270, "HITS ALL NIGHT", "#C22A30", 2.2f, 0.4f, root); Town.Sign(P(0.05f, 2.2f, 7.4f), 90, "PIE  COFFEE  PIE", "#2F8F8A", 2.6f, 0.46f, root);
            yield return null;
            // A table on its own by the jukebox.
            { const float x = 15.2f, z = 3.2f; Put(new[] { "dinerTable" }, V(x, 0, z), 0, V(1.05f, 0.76f, 1.0f)); foreach (int e in new[] { -1, 1 }) Put(new[] { "chairModernCushion" }, V(x + e * 0.85f, 0, z), e < 0 ? 90 : 270, V(0.5f, 0.9f, 0.5f), false); Sitter("couple", "OldClassy_Female", seed + 9, V(x - 0.85f, 0, z), 90, PocketPet.Gesture.Kind.Sip); Put(new[] { "dinerPlate" }, V(x - 0.3f, 0.765f, z - 0.1f), 0, V(0.27f, 0.1f, 0.27f), false); }
            BizBoss("Worker_Female", V(13.6f, 0, 6.2f), 230, PocketPet.Gesture.Kind.Arms);
            yield return null;
            CeoDesk(color);
        }

        // ---------- Sharp Edge Barbers ----------

        IEnumerator RowBarberSteps(string name, string color, int seed)
        {
            Shell("planks", "#6A4830", null, "#D8CDB6", color, name, color, 0.75f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                float x = 3.4f + i * 3.2f; Put(new[] { "barberStation" }, V(x, 0, 11.98f), 180, V(2.4f, 2.55f, 0.5f)); yield return null;
                Put(new[] { "barberChair" }, V(x, 0, 10.0f), 0, V(0.75f, 1.35f, 0.9f)); Rug(V(x, 0.012f, 10.0f), V(1.7f, 0.01f, 1.9f), i % 2 == 0 ? "#2A2B30" : "#33251E");
                if (i < 2) { Sitter("client" + i, i == 0 ? "Suit_Male" : "Casual3_Male", seed + i, V(x, 0, 10.0f), 0, PocketPet.Gesture.Kind.None, null, 0.56f); Stander("barber" + i, i == 0 ? "Casual_Bald" : "Casual2_Female", seed + 4 + i, V(x + 0.75f, 0, 9.55f), 300, PocketPet.Gesture.Kind.Repair, P(x + 0.12f, 1.42f, 9.95f)); }
                yield return null;
            }
            var chair = RowSeat("hair", "Barber's chair", V(9.8f, 0, 10.0f), 0, 0.56f, V(10.8f, 0, 10.2f), V(9.8f, 0, 10.0f)); chair.Face = 270; Stander("barber2", "Casual_Male", seed + 9, V(8.6f, 0, 9.4f), 120, PocketPet.Gesture.Kind.Arms);
            Station(Group("Clippers", V(6.6f, 0, 11.7f)), "cut", "Clippers", V(5.7f, 0, 10.6f), 30);
            yield return null;
            // A barber's pole on the wall by the last mirror, and one by the door.
            foreach (var (at, yaw) in new[] { (V(11.95f, 1.15f, 11.97f), 180f), (V(0.03f, 1.15f, 3.35f), 90f) }) { Put(new[] { "barberPole" }, at, yaw, V(0.3f, 1.25f, 0.3f), false); Turning.Spin(Put(new[] { "poleStripe" }, at + Quaternion.Euler(0, yaw, 0) * V(0, 0.13f, 0.2f), yaw, V(0.19f, 1.0f, 0.19f), false).transform, Vector3.up, 95); }
            yield return null;
            // Waiting: a long sofa on the left wall, magazines, a window seat.
            Put(new[] { "loungeSofaLong" }, V(0.6f, 0, 6.8f), 90, V(2.8f, 0.82f, 0.95f)); Put(new[] { "tableCoffee" }, V(2.2f, 0, 6.8f), 90, V(1.1f, 0.42f, 0.6f)); Sitter("waiting", "Casual_Male", seed + 6, V(0.7f, 0, 7.5f), 90, PocketPet.Gesture.Kind.Text); RowSeat("seat", "Waiting sofa", V(0.7f, 0, 6.2f), 90, 0.45f, V(1.6f, 0, 5.4f));
            yield return null;
            foreach (var x in new[] { 5.0f, 6.6f }) Put(new[] { "loungeChair" }, V(x, 0, 1.4f), 0, V(0.85f, 0.85f, 0.85f)); Put(new[] { "sideTable" }, V(5.8f, 0, 1.2f), 0, V(0.5f, 0.5f, 0.45f)); Sitter("early", "OldClassy_Female", seed + 7, V(5.0f, 0, 1.5f), 0, PocketPet.Gesture.Kind.Text);
            Put(new[] { "arcade" }, V(17.35f, 0, 6.2f), 270, V(0.8f, 1.95f, 0.95f)); Station(Group("Arcade", V(17.35f, 0, 6.2f)), "arcade", "Arcade cabinet", V(16.1f, 0, 6.2f), 90);
            yield return null;
            RowCounter(10.6f, 14.6f, 4.0f, "buy", "Shaving goods"); Put(new[] { "computerScreen" }, V(13.6f, 1.0f, 4.0f), 0, V(0.45f, 0.4f, 0.2f), false); Put(new[] { "barberBottles" }, V(11.6f, 1.0f, 4.0f), 0, V(1.2f, 0.25f, 0.4f), false); Put(new[] { "bookcaseOpen" }, V(17.7f, 0, 2.6f), 270, V(1.8f, 2.1f, 0.45f));
            Put(new[] { "pottedPlant" }, V(8.6f, 0, 0.9f), 0, V(0.6f, 1.3f, 0.6f));
            yield return null;
            BizBoss("Casual2_Male", V(13.0f, 0, 6.8f), 220, PocketPet.Gesture.Kind.Arms);
            yield return null;
            CeoDesk(color);
        }

        // ---------- Iron & Ink Tattoo ----------

        IEnumerator RowTattooSteps(string name, string color, int seed)
        {
            Shell("planks", "#4A3A30", null, "#6E4236", color, name, "#7A1F2C", 0.7f, false); Turning = root.gameObject.AddComponent<RowMoves>();
            yield return null;
            Put(new[] { "flashWall" }, V(0.02f, 0.95f, 7.3f), 90, V(5.6f, 2.05f, 0.05f), false); var wall = Group("Flash wall", V(0.2f, 0, 7.3f)); var wc = wall.AddComponent<BoxCollider>(); wc.center = V(0, 1.7f, 0); wc.size = V(0.4f, 2.6f, 5.6f); Station(wall, "flash", "Flash wall", V(1.5f, 0, 6.6f), 270);
            yield return null;
            Put(new[] { "neonHeart" }, V(6.5f, 1.35f, 11.97f), 180, V(1.5f, 1.35f, 0.1f), false); Put(new[] { "flashWall" }, V(3.2f, 1.2f, 11.97f), 180, V(2.5f, 1.4f, 0.05f), false); Put(new[] { "flashWall" }, V(10.0f, 1.2f, 11.97f), 180, V(2.5f, 1.4f, 0.05f), false); Put(new[] { "flashWall" }, V(17.97f, 1.0f, 4.6f), 270, V(3.1f, 2.0f, 0.05f), false);
            yield return null;
            // Two beds. The client sits on the edge; the artist works from a stool with the cart at hand.
            for (int i = 0; i < 2; i++)
            {
                float x = 4.9f + i * 4.6f; Put(new[] { "inkBed" }, V(x, 0, 9.0f), 180, V(0.72f, 0.64f, 1.95f)); Rug(V(x - 0.5f, 0.012f, 9.0f), V(3.0f, 0.01f, 2.8f), i == 0 ? "#4A1C22" : "#26282E");
                yield return null;
                Put(new[] { "inkCart" }, V(x - 1.35f, 0, 10.2f), 180, V(0.75f, 0.9f, 0.5f)); Put(new[] { "dinerStool" }, V(x - 1.25f, 0, 8.9f), 0, V(0.42f, 0.5f, 0.42f), false);
                yield return null;
                if (i == 0) { Sitter("client", "Casual2_Female", seed + 1, V(x - 0.25f, 0, 8.95f), 270, PocketPet.Gesture.Kind.None, null, 0.64f); Sitter("artist0", "Casual2_Male", seed + 3, V(x - 1.25f, 0, 8.9f), 90, PocketPet.Gesture.Kind.Repair, P(x - 0.6f, 0.9f, 8.8f), 0.5f); }
                else Sitter("artist1", "Casual3_Female", seed + 5, V(x - 1.25f, 0, 8.9f), 90, PocketPet.Gesture.Kind.Repair, P(x - 0.6f, 0.9f, 8.8f), 0.5f);
                Put(new[] { "ringLight" }, V(x + 0.9f, 0, 10.5f), 200, V(0.5f, 1.7f, 0.5f), false);
                yield return null;
            }
            var bed = RowSeat("tattoo", "Tattoo chair", V(9.25f, 0, 8.95f), 270, 0.64f, V(9.3f, 0, 7.4f), V(9.5f, 0, 9.0f)); bed.Face = 0;
            yield return null;
            Put(new[] { "loungeSofa" }, V(5.0f, 0, 1.4f), 0, V(2.2f, 0.82f, 0.95f)); RowSeat("seat", "Leather sofa", V(5.5f, 0, 1.5f), 0, 0.46f, V(5.5f, 0, 2.7f)); Sitter("waiting", "Casual_Male", seed + 8, V(4.5f, 0, 1.5f), 0, PocketPet.Gesture.Kind.Text, null, 0.46f); Put(new[] { "tableCoffeeGlass" }, V(5.0f, 0, 3.0f), 0, V(1.1f, 0.4f, 0.6f));
            Put(new[] { "guitar" }, V(7.6f, 0, 1.0f), 0, V(0.42f, 1.05f, 0.14f), false); Put(new[] { "pottedPlant" }, V(8.6f, 0, 0.9f), 0, V(0.6f, 1.3f, 0.6f));
            yield return null;
            RowCounter(10.6f, 14.6f, 4.0f, "buy", "Jewelry and aftercare"); Put(new[] { "computerScreen" }, V(13.6f, 1.0f, 4.0f), 0, V(0.45f, 0.4f, 0.2f), false); Put(new[] { "barberBottles" }, V(11.5f, 1.0f, 4.0f), 0, V(1.1f, 0.22f, 0.4f), false);
            Stander("clerk", "Casual3_Female", seed + 2, V(14.2f, 0, 4.9f), 200, PocketPet.Gesture.Kind.Type, P(13.6f, 1.1f, 4.2f)); Stander("browsing", "Casual3_Male", seed + 7, V(1.4f, 0, 8.6f), 270, PocketPet.Gesture.Kind.Point, P(0.2f, 1.7f, 8.4f));
            Put(new[] { "speakerStack" }, V(12.6f, 0, 11.3f), 180, V(0.6f, 1.3f, 0.5f)); Put(new[] { "bookcaseOpen" }, V(17.7f, 0, 7.4f), 270, V(1.8f, 2.0f, 0.45f));
            yield return null;
            BizBoss("Casual_Bald", V(12.6f, 0, 6.6f), 220, PocketPet.Gesture.Kind.Arms);
            yield return null;
            CeoDesk("#7A1F2C");
        }
    }

    /// Everything that keeps moving in these rooms: drums and brushes turn, clean clothes ride the rail, cars roll through the wash.
    public class RowMoves : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 axis, float speed, bool tumble)> spins = new List<(Transform, Vector3, float, bool)>();
        List<Transform> bags; Vector3 railAt; float railHalf, railR, railGo;
        readonly List<Transform> cars = new List<Transform>(); readonly List<GameObject> foam = new List<GameObject>();
        Vector3 lane; bool wash; Transform room; ParticleSystem soap, rinse, mist; Material drops;
        int now = -1, last; float x, wait = 1.5f;
        Transform yours; bool yoursNext; System.Action yoursDone;

        const float In = -2.7f, Out = 20.7f;

        public void Spin(Transform t, Vector3 axis, float speed, bool tumble = false) => spins.Add((t, axis, speed, tumble));
        public void Rail(List<Transform> hung, Vector3 at, float half, float r) { bags = hung; railAt = at; railHalf = half; railR = r; Ride(0); }
        public void AddCar(Transform t) { cars.Add(t); foam.Add(Foam(t)); t.gameObject.SetActive(false); }
        public int Loads => spins.Count;
        /// How far your own car is through the tunnel, 0 to 1, or -1 when it isn't in there.
        public float YourWay => yours != null && !yoursNext ? Mathf.InverseLerp(In, Out, x) : -1;

        public void Lane(Vector3 at, Material dropMat, Transform parent)
        {
            lane = at; wash = true; room = parent; drops = dropMat;
            soap = Spray(3.2f, 0.10f, new Color(1, 1, 1, 0.8f), 90); rinse = Spray(12.2f, 0.05f, new Color(0.75f, 0.9f, 1, 0.7f), 160); mist = Spray(15.2f, 0.22f, new Color(1, 1, 1, 0.25f), 40);
        }

        /// Sends your car in next. done runs when it has come out shining.
        public void WashYours(GameObject car, System.Action done)
        {
            if (yours != null) { Destroy(car); return; }
            var h = new GameObject("Your car").transform; h.SetParent(room, false); h.position = new Vector3(lane.x + In, lane.y + 0.06f, lane.z); h.rotation = Quaternion.Euler(0, 90, 0);
            car.transform.SetParent(h, false); car.transform.localPosition = Vector3.zero; car.transform.localRotation = Quaternion.identity;
            yours = h; yoursNext = true; yoursDone = done; Foam(h); h.gameObject.SetActive(false);
        }

        GameObject Foam(Transform car)
        {
            var s = Town.Fit.Make(car, "suds", Vector3.zero, 0, new Vector3(1.9f, 1.45f, 4.2f), cars.Count); s.name = "Suds"; s.SetActive(false); return s;
        }

        /// A little steam over a press or a stove.
        public void Steam(Vector3 at) { drops = Resources.Load<Material>("PocketPet/Particle"); var p = Puff(at, Quaternion.Euler(-90, 0, 0), new Vector3(0.6f, 0.3f, 0.1f), 0.3f, 0.35f, new Color(1, 1, 1, 0.22f), 6, 1.8f, -0.03f); p.Play(); }

        ParticleSystem Spray(float along, float size, Color c, float rate) => Puff(lane + new Vector3(along, 2.55f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.2f, 3.0f, 0.1f), size, 3.2f, c, rate, 0.7f, 0.5f);

        ParticleSystem Puff(Vector3 at, Quaternion turn, Vector3 box, float size, float speed, Color c, float rate, float life, float fall)
        {
            var go = new GameObject("Spray"); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(at, turn);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = life; m.startSpeed = speed; m.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f); m.startColor = c; m.maxParticles = 160; m.gravityModifier = fall;
            var e = ps.emission; e.rateOverTime = rate; var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = box;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = drops; return ps;
        }

        static void Run(ParticleSystem p, bool on) { if (p == null) return; if (on && !p.isEmitting) p.Play(); else if (!on && p.isEmitting) p.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            foreach (var s in spins)
            {
                if (s.t == null) continue;
                // Washers rock one way and then the other, like the real ones.
                float v = s.tumble ? s.speed * Mathf.Clamp(Mathf.Sin(Time.time * 0.55f + s.speed) * 3, -1, 1) : s.speed;
                s.t.Rotate(s.axis, v * dt, Space.Self);
            }
            if (bags != null) Ride(railGo + dt * 0.32f);
            if (wash) Roll(dt);
        }

        void Ride(float go)
        {
            float side = railHalf * 2, bend = Mathf.PI * railR, all = 2 * (side + bend); railGo = go % all;
            for (int i = 0; i < bags.Count; i++)
            {
                float u = (railGo + all * i / bags.Count) % all; Vector3 at; float yaw;
                if (u < side) { at = new Vector3(-railHalf + u, 0, -railR); yaw = 90; }
                else if (u < side + bend) { float a = (u - side) / railR; at = new Vector3(railHalf + Mathf.Sin(a) * railR, 0, -Mathf.Cos(a) * railR); yaw = 90 - a * Mathf.Rad2Deg; }
                else if (u < 2 * side + bend) { at = new Vector3(railHalf - (u - side - bend), 0, railR); yaw = 270; }
                else { float a = (u - 2 * side - bend) / railR; at = new Vector3(-railHalf - Mathf.Sin(a) * railR, 0, Mathf.Cos(a) * railR); yaw = 270 - a * Mathf.Rad2Deg; }
                bags[i].SetPositionAndRotation(railAt + at, Quaternion.Euler(Mathf.Sin(Time.time * 1.7f + i) * 2, yaw, 0));
            }
        }

        void Roll(float dt)
        {
            if (now < 0)
            {
                Run(soap, false); Run(rinse, false); Run(mist, false);
                if (yoursNext) wait = Mathf.Min(wait, 0.2f);
                if ((wait -= dt) > 0) return;
                if (yoursNext) { yoursNext = false; now = 99; }
                else if (cars.Count > 0) { now = last = (last + 1) % cars.Count; }
                else return;
                x = In; Riding.gameObject.SetActive(true);
            }
            var c = Riding; if (c == null) { now = -1; return; }
            x += dt * 1.35f; c.position = new Vector3(lane.x + x, lane.y + 0.06f, lane.z);
            bool Over(float at) => Mathf.Abs(x - at) < 2.4f; Run(soap, Over(3.2f)); Run(rinse, Over(12.2f)); Run(mist, Over(15.2f));
            var s = c.Find("Suds"); if (s != null) { bool on = x > 3.4f && x < 13.4f; if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on); if (on) s.localScale = new Vector3(1, Mathf.Lerp(0.6f, 1, Mathf.InverseLerp(3.4f, 5, x)), Mathf.Clamp01(Mathf.InverseLerp(13.4f, 11.2f, x) + 0.05f)); }
            if (x < Out) return;
            if (now == 99) { Destroy(yours.gameObject); yours = null; var d = yoursDone; yoursDone = null; d?.Invoke(); } else c.gameObject.SetActive(false);
            now = -1; wait = 2.5f;
        }
        Transform Riding => now == 99 ? yours : now >= 0 && now < cars.Count ? cars[now] : null;
    }
}
