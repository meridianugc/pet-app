using UnityEngine;

namespace PocketPet
{
    /// The insides of the Silver Bay businesses. Each one is the usual 18 by 12 room with
    /// staff doing the real work (cooks at the grill, tellers counting, engineers typing,
    /// anchors on air), customers, the counter where you work a shift, and your own desk:
    /// the CEO Desk. Rooms are built the first time you walk in.
    public partial class Workplace
    {
        /// Set just before Build("biz", ...): which business this room is.
        public static string NextBizId, NextBizRoom, NextBizName, NextBizColor;
        public string BizId { get; private set; }

        void BizRoom()
        {
            BizId = NextBizId;
            string room = NextBizRoom, name = NextBizName, color = NextBizColor;
            int seed = Mathf.Abs(BizId.GetHashCode()) % 97;
            switch (room)
            {
                case "food": FoodRoom(name, color, seed); break;
                case "bank": BankRoom(name, color, seed); break;
                case "studio": StudioRoom(name, color, seed); break;
                case "newsroom": NewsRoom(name, color, seed); break;
                case "taproom": TapRoom(name, color, seed); break;
                case "gym": GymRoom(name, color, seed); break;
                case "spa": SpaRoom(name, color, seed); break;
                case "storage": StorageRoom(name, color, seed); break;
                case "arena": ArenaSuite(name, color, seed); break;
                case "club": ClubhouseRoom(name, color, seed); break;
                case "track": TrackHut(name, color, seed); break;
                case "office": OfficeRoom(name, color, seed); break;
                default: ShopRoom(name, color, seed); break;
            }
            if (Exit != null) Exit.Title = "Door outside";
        }

        // ---------- Shared pieces ----------

        /// The owner's desk in the back right corner: desk, chair, laptop, a lamp and a plant.
        void CeoDesk(string color)
        {
            var g = Group("CEO desk", V(15.6f, 0, 9.8f));
            Put(new[] { "desk" }, V(15.6f, 0, 9.8f), 180, V(1.8f, 0.8f, 0.9f));
            Put(new[] { "chairDesk" }, V(15.6f, 0, 10.7f), 180, V(0.6f, 1.0f, 0.6f), false);
            Put(new[] { "laptop" }, V(15.6f, 0.78f, 9.75f), 180, V(0.4f, 0.25f, 0.3f), false);
            Put(new[] { "lampSquareTable" }, V(16.3f, 0.78f, 9.7f), 0, V(0.3f, 0.5f, 0.3f), false);
            Put(new[] { "pottedPlant" }, V(17.3f, 0, 11.3f), 0, V(0.6f, 1.2f, 0.6f), false);
            Shapes.Box(g.transform, V(0, 2.3f, 2.05f), V(2.4f, 0.5f, 0.04f), Shapes.Mat(Shapes.Hex(color), 0.4f), "Name plate");
            Town.Sign(P(15.6f, 2.3f, 11.86f), 180, "CEO", color, 1.4f, 0.4f, root);
            Station(g, "ceo", "Your desk", V(15.6f, 0, 8.9f), 0);
        }

        /// The person who runs the place day to day.
        void BizBoss(string model, Vector3 at, float yaw, Gesture.Kind kind, Vector3? touch = null)
        {
            var a = Stander("boss", model, 7, at, yaw, kind, touch);
            Boss = MakeThing(a.gameObject, "boss", "The manager", at + Quaternion.Euler(0, yaw, 0) * V(0, 0, 1.1f), yaw + 180);
        }

        static readonly Material Pole = Shapes.Mat(Shapes.Hex("#3A3F4A"), 0.55f);

        GameObject Block(string name, Vector3 local, Vector3 size, Material m)
        {
            var g = Group(name, local);
            Shapes.Box(g.transform, V(0, size.y / 2, 0), size, m, name);
            Block(local, 0, size);
            return g;
        }

        void WallScreen(Vector3 local, Vector3 size, string glow, float yaw = 180)
        {
            var s = Shapes.Box(root, O + local, size, Shapes.Glow(Shapes.Hex(glow)), "Screen");
            s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------- Rooms ----------

        void FoodRoom(string name, string color, int seed)
        {
            bool cafe = BizId == "coffee", pizza = BizId == "pizza";
            Shell("tile", cafe ? "#C9B59A" : "#E9E4DA", cafe ? "#8C6646" : "#C9372C", cafe ? "#F1E4D0" : "#FFF4D6", color, name, color, 0.7f, false);
            var accent = Shapes.Mat(Shapes.Hex(color), 0.35f);
            // The counter across the room, the kitchen behind it.
            for (float x = 6.5f; x <= 14.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.2f), 0, V(1.0f, 1.0f, 0.7f));
            Shapes.Box(root, P(10.5f, 1.02f, 6.85f), V(9.2f, 0.05f, 0.08f), accent, "Counter trim");
            var reg = Put(new[] { "computerScreen" }, V(8, 1.0f, 7.2f), 0, V(0.45f, 0.4f, 0.2f), false);
            for (int i = 0; i < 3; i++) Put(new[] { pizza ? "kitchenStove" : "kitchenStoveElectric", "kitchenStove" }, V(8 + i * 2.2f, 0, 11.4f), 180, V(1.0f, 0.9f, 0.8f));
            Put(new[] { "hoodLarge", "hoodModern" }, V(10.2f, 1.9f, 11.6f), 180, V(5.5f, 0.6f, 0.6f), false);
            Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(14.6f, 0, 11.4f), 180, V(1.0f, 2.0f, 0.8f));
            Put(new[] { "kitchenSink" }, V(5.8f, 0, 11.4f), 180, V(1.0f, 0.9f, 0.8f));
            if (cafe) { Put(new[] { "kitchenCoffeeMachine" }, V(12, 1.0f, 7.25f), 0, V(0.5f, 0.5f, 0.4f), false); Put(new[] { "croissant" }, V(13.5f, 1.02f, 7.2f), 0, V(0.25f, 0.12f, 0.2f), false); Put(new[] { "muffin" }, V(14, 1.02f, 7.2f), 0, V(0.15f, 0.15f, 0.15f), false); }
            if (pizza) { Shapes.Box(root, P(10.2f, 1.3f, 11.6f), V(3, 2.6f, 0.9f), Shapes.Mat(Shapes.Hex("#9C5A43"), 0.1f), "Brick oven"); Shapes.Box(root, P(10.2f, 1.2f, 11.14f), V(1.2f, 0.6f, 0.04f), Shapes.Glow(Shapes.Hex("#FF8A3D")), "Oven fire"); Put(new[] { "pizza-box" }, V(13.2f, 1.02f, 7.2f), 0, V(0.5f, 0.1f, 0.5f), false); }
            // Menu boards over the kitchen.
            WallScreen(V(10.5f, 2.55f, 11.84f), V(6.4f, 0.9f, 0.05f), cafe ? "#F2E2C4" : "#FFE08A");
            Town.Sign(P(10.5f, 2.95f, 11.8f), 180, cafe ? "ESPRESSO · LATTES · PASTRIES" : pizza ? "PIES · SLICES · WINGS" : "BURGERS · FRIES · SHAKES", color, 6.2f, 0.32f, root);
            // Your shift spot at the grill and the order counter.
            var grill = Group("Grill", V(10.2f, 0, 11.4f));
            Station(grill, "work", cafe ? "Espresso bar" : "Kitchen", V(10.2f, 0, 10.3f), 0);
            var counter = Group("Order counter", V(9, 0, 7.2f));
            Station(counter, "buy", "Order counter", V(9, 0, 6.1f), 0);
            // Staff at work and customers eating.
            Stander("cook1", "Chef_Female", seed, V(8, 0, 10.4f), 0, Gesture.Kind.Wipe, P(8, 1.0f, 11.1f));
            Stander("cook2", "Worker_Female", seed + 3, V(12.4f, 0, 10.4f), 0, Gesture.Kind.Repair, P(12.4f, 1.0f, 11.1f));
            Stander("cashier", "Casual2_Male", seed + 5, V(8, 0, 8.0f), 180, Gesture.Kind.Type, P(8, 1.1f, 7.2f));
            BizBoss("Casual3_Female", V(13.6f, 0, 8.3f), 200, Gesture.Kind.Clipboard);
            Stander("guest1", "Casual_Male", seed + 7, V(10.6f, 0, 6.0f), 0, Gesture.Kind.Text);
            Stander("guest2", "Casual2_Female", seed + 8, V(11.6f, 0, 5.4f), 0);
            for (int t = 0; t < 3; t++)
            {
                float x = 5.5f + t * 4.2f;
                Put(new[] { "tableRound", "table" }, V(x, 0, 3.2f), 0, V(1.2f, 0.75f, 1.2f));
                Put(new[] { "chairModernCushion", "chair" }, V(x - 0.95f, 0, 3.2f), 90, V(0.5f, 0.9f, 0.5f), false);
                Put(new[] { "chairModernCushion", "chair" }, V(x + 0.95f, 0, 3.2f), 270, V(0.5f, 0.9f, 0.5f), false);
                if ((t + seed) % 3 != 2) Sitter("diner" + t, t % 2 == 0 ? "Casual3_Male" : "Casual3_Female", seed + t * 2, V(x - 0.95f, 0, 3.2f), 90, Gesture.Kind.Sip, P(x - 0.4f, 0.8f, 3.2f));
                Put(new[] { cafe ? "cup-coffee" : pizza ? "pizza-box" : "sandwich", "mug" }, V(x - 0.2f, 0.76f, 3.2f), 0, V(0.3f, 0.12f, 0.3f), false);
            }
            CeoDesk(color);
        }

        void ShopRoom(string name, string color, int seed)
        {
            string wall = BizId == "pawn" ? "#3A2E1E" : BizId == "greenleaf" ? "#E8F1E4" : BizId == "flowers" ? "#FBEFF3" : "#EAF3FB";
            Shell("wood", BizId == "pawn" ? "#6E4B3A" : "#C9A57A", null, wall, color, name, color, 0.6f, false);
            var accent = Shapes.Mat(Shapes.Hex(color), 0.35f);
            // Shelves along the back and the left wall, stocked.
            for (int i = 0; i < 5; i++)
            {
                Put(new[] { "bookcaseOpen" }, V(3.2f + i * 2.1f, 0, 11.5f), 180, V(1.9f, 2.0f, 0.5f));
                for (int s = 0; s < 3; s++)
                    Shapes.Box(root, P(3.2f + i * 2.1f + (s - 1) * 0.55f, 0.55f + s * 0.6f, 11.4f), V(0.4f, 0.3f, 0.3f), Shapes.Mat(Shapes.Hex(new[] { "#E5484D", "#3E9E5C", "#2D6CDF", "#E0A32E", "#8E6CDE" }[(i + s + seed) % 5]), 0.3f), "Goods");
            }
            // Glass display cases in the middle.
            for (int i = 0; i < 2; i++)
            {
                Put(new[] { "kitchenBar" }, V(6 + i * 3.6f, 0, 6.5f), 0, V(2.4f, 0.95f, 0.8f));
                Glass(V(6 + i * 3.6f, 1.2f, 6.5f), V(2.3f, 0.45f, 0.75f));
                if (BizId == "flowers") Put(new[] { "Flower_3_Group", "plantSmall1" }, V(6 + i * 3.6f, 0.96f, 6.5f), 0, V(0.8f, 0.5f, 0.6f), false);
                if (BizId == "pawn") Shapes.Box(root, P(6 + i * 3.6f, 1.0f, 6.5f), V(1.6f, 0.06f, 0.4f), Shapes.Mat(Shapes.Hex("#E3B341"), 0.9f), "Gold");
            }
            if (BizId == "flowers") for (int i = 0; i < 6; i++) Put(new[] { i % 2 == 0 ? "Flower_4_Group" : "pottedPlant", "pottedPlant" }, V(1.4f + i * 0.8f, 0, 9.2f), i * 40, V(0.7f, 0.9f, 0.7f), false);
            if (BizId == "pets") { var tank = Shapes.Box(root, P(2.2f, 1.2f, 9), V(0.6f, 0.8f, 2.4f), Shapes.Mat(Shapes.Hex("#7FD4F0"), 0.95f), "Fish tank"); Put(new[] { "bench" }, V(3.4f, 0, 4.8f), 90, V(1.6f, 0.5f, 0.5f)); }
            if (BizId == "pawn") { Put(new[] { "televisionVintage", "televisionModern" }, V(13.5f, 1.0f, 11.4f), 180, V(0.8f, 0.6f, 0.4f), false); Shapes.Box(root, P(2.2f, 1.8f, 11.8f), V(0.2f, 1.2f, 0.06f), Shapes.Mat(Shapes.Hex("#8C6646"), 0.3f), "Guitar"); }
            // The counter and register at the front right.
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 4.6f), 0, V(1.0f, 1.0f, 0.7f));
            Shapes.Box(root, P(14, 1.02f, 4.26f), V(3.6f, 0.05f, 0.08f), accent, "Counter trim");
            Put(new[] { "computerScreen" }, V(13.2f, 1.0f, 4.6f), 0, V(0.45f, 0.4f, 0.2f), false);
            var counter = Group("Counter", V(14, 0, 4.6f));
            Station(counter, "work", "The counter", V(14, 0, 5.6f), 180);
            var browse = Group("Shelves", V(7.4f, 0, 11.5f));
            Station(browse, "buy", "Shelves", V(7.4f, 0, 10.3f), 0);
            Stander("clerk", "Casual2_Female", seed, V(13.2f, 0, 5.5f), 180, Gesture.Kind.Type, P(13.2f, 1.1f, 4.6f));
            Stander("shopper1", "Casual_Male", seed + 2, V(4.2f, 0, 10.4f), 0, Gesture.Kind.Point, P(4.2f, 1.2f, 11.3f));
            Stander("shopper2", "Casual3_Female", seed + 4, V(9.6f, 0, 5.6f), 180, Gesture.Kind.Point, P(9.6f, 1.1f, 6.4f));
            BizBoss("Suit_Male", V(16.4f, 0, 6.4f), 250, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void OfficeRoom(string name, string color, int seed)
        {
            Shell("carpet", BizId == "lumen" ? "#3B3F58" : "#5B6478", null, "#E9ECF2", color, name, color, 0.25f, false);
            // Desks in two rows with people working.
            int k = 0;
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                {
                    float x = 3.5f + c * 2.8f, z = 4.2f + r * 3.2f;
                    Put(new[] { "desk" }, V(x, 0, z), 0, V(1.6f, 0.78f, 0.8f));
                    Put(new[] { "computerScreen" }, V(x, 0.78f, z + 0.15f), 180, V(0.55f, 0.45f, 0.2f), false);
                    Put(new[] { "chairDesk" }, V(x, 0, z - 0.75f), 0, V(0.6f, 1.0f, 0.6f), false);
                    if ((k++ + seed) % 4 != 3)
                        Sitter("worker" + k, k % 2 == 0 ? "Suit_Female" : "Casual2_Male", seed + k, V(x, 0, z - 0.75f), 0, k % 3 == 0 ? Gesture.Kind.Call : Gesture.Kind.Type, P(x, 0.85f, z - 0.1f));
                }
            // A big wall screen: the dispatch map, the app's numbers or the job board.
            WallScreen(V(7.6f, 2.0f, 11.84f), V(7, 1.8f, 0.05f), BizId == "logistics" ? "#1E5F8F" : BizId == "lumen" ? "#5B5BD6" : "#F2A900");
            Town.Sign(P(7.6f, 2.0f, 11.8f), 180, BizId == "logistics" ? "FLEET · ROUTES · ETA" : BizId == "lumen" ? "USERS ↑  BUGS ↓  SHIP IT" : "JOBS · CREWS · BIDS", color, 6.2f, 0.5f, root);
            var board = Group("Planning table", V(10.5f, 0, 9.8f));
            Put(new[] { "table" }, V(10.5f, 0, 9.8f), 0, V(2.2f, 0.78f, 1.1f));
            Station(board, "work", BizId == "logistics" ? "Dispatch table" : BizId == "lumen" ? "Hack table" : "Plans table", V(10.5f, 0, 8.8f), 0);
            Stander("planner", "Casual_Bald", seed + 9, V(11.6f, 0, 8.9f), 330, Gesture.Kind.Point, P(10.9f, 0.9f, 9.8f));
            var water = Group("Lobby", V(2.6f, 0, 9.6f));
            Put(new[] { "loungeSofa" }, V(2.6f, 0, 10.4f), 180, V(2.0f, 0.8f, 0.9f));
            Station(water, "buy", "Visitor sofa", V(2.6f, 0, 9.4f), 180);
            BizBoss(BizId == "lumen" ? "Casual3_Female" : "Suit_Male", V(13.8f, 0, 7.2f), 200, Gesture.Kind.Talk);
            CeoDesk(color);
        }

        void BankRoom(string name, string color, int seed)
        {
            Shell("tile", "#E9E4DA", "#B9B4AA", "#F1EADB", "#1E4D3A", name, color, 0.5f, false);
            var brass = Shapes.Mat(Shapes.Hex("#C9A227"), 0.85f);
            // Teller line with glass.
            for (float x = 5.5f; x <= 13.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.4f), 0, V(1.0f, 1.05f, 0.7f));
            Glass(V(9.5f, 1.65f, 7.15f), V(8.8f, 1.1f, 0.05f));
            for (int i = 0; i < 4; i++)
            {
                float x = 6 + i * 2.3f;
                Stander("teller" + i, i % 2 == 0 ? "Suit_Female" : "Suit_Male", seed + i, V(x, 0, 8.2f), 180, i % 2 == 0 ? Gesture.Kind.Count : Gesture.Kind.Type, P(x, 1.1f, 7.4f));
                if (i < 3) Stander("customer" + i, i == 1 ? "OldClassy_Female" : "Casual_Male", seed + 10 + i, V(x, 0, 6.4f), 0, Gesture.Kind.Talk);
            }
            // The vault: a big round door on the back wall.
            var vault = Group("Vault", V(9.5f, 0, 11.7f));
            var door = Shapes.Cylinder(vault.transform, V(0, 1.6f, 0), V(2.6f, 0.15f, 2.6f), Shapes.Mat(Shapes.Hex("#8C9199"), 0.8f), "Vault door");
            door.transform.rotation = Quaternion.Euler(90, 0, 0);
            Shapes.Cylinder(vault.transform, V(0, 1.6f, -0.18f), V(0.5f, 0.1f, 0.5f), brass, "Wheel").transform.rotation = Quaternion.Euler(90, 0, 0);
            Station(vault, "work", "Teller window", V(9.5f, 0, 8.2f), 180);
            // Loan desk and the waiting chairs.
            Put(new[] { "desk" }, V(3, 0, 9.6f), 90, V(1.6f, 0.78f, 0.8f));
            Sitter("loanofficer", "Suit_Male", seed + 6, V(2.3f, 0, 9.6f), 90, Gesture.Kind.Write, P(3, 0.8f, 9.6f));
            var lobby = Group("Lobby chairs", V(3.5f, 0, 4));
            for (int i = 0; i < 3; i++) Put(new[] { "chairCushion", "chair" }, V(2.4f + i * 0.9f, 0, 4), 180, V(0.6f, 0.9f, 0.6f), false);
            Station(lobby, "buy", "Lobby", V(3.5f, 0, 3), 0);
            BizBoss("Suit_Female", V(14.6f, 0, 6.6f), 230, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void StudioRoom(string name, string color, int seed)
        {
            Shell("wood", "#5A4A3C", null, "#2A1F3D", color, name, color, 0.2f, false);
            // The mixing desk, speakers and a glass vocal booth.
            Put(new[] { "deskCorner", "desk" }, V(8, 0, 6.5f), 0, V(3.2f, 0.85f, 1.2f));
            Shapes.Box(root, P(8, 0.9f, 6.5f), V(2.8f, 0.06f, 0.9f), Shapes.Mat(Shapes.Hex("#1B1B22"), 0.6f), "Mixing board");
            for (int i = 0; i < 12; i++) Shapes.Box(root, P(6.8f + i * 0.22f, 0.95f, 6.6f), V(0.06f, 0.05f, 0.3f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#D63AF9" : "#3DDC97")), "Fader");
            foreach (var x in new[] { 5.6f, 10.4f }) Put(new[] { "speaker" }, V(x, 0, 7.2f), 180, V(0.6f, 1.4f, 0.6f));
            var booth = Rect.MinMaxRect(O.x + 5.5f, O.z + 9, O.x + 11, O.z + 11.8f);
            Glass(V(8.25f, 1.3f, 9), V(5.5f, 2.4f, 0.05f));
            Rug(V(8.25f, 0.012f, 10.4f), V(5, 0.01f, 2.6f), "#3A2E4F");
            Stander("singer", "Casual2_Female", seed, V(8.2f, 0, 10.5f), 180, Gesture.Kind.Talk);
            Shapes.Cylinder(root, P(8.2f, 0.8f, 10), V(0.04f, 0.8f, 0.04f), Pole, "Mic stand");
            var mix = Group("Mixing desk", V(8, 0, 6.5f));
            Station(mix, "work", "Mixing desk", V(8, 0, 5.4f), 0);
            Sitter("producer", "Casual_Male", seed + 3, V(9.4f, 0, 5.6f), 0, Gesture.Kind.Type, P(9.4f, 0.9f, 6.3f));
            Put(new[] { "loungeDesignSofa", "loungeSofa" }, V(3, 0, 3.2f), 0, V(2.2f, 0.8f, 0.9f));
            var couch = Group("Couch", V(3, 0, 3.2f));
            Station(couch, "buy", "Couch", V(3, 0, 4.4f), 180);
            for (int i = 0; i < 4; i++) Shapes.Box(root, P(13 + (i % 2) * 1.6f, 1.6f + (i / 2) * 1.0f, 11.85f), V(1.2f, 0.8f, 0.04f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E3B341" : "#C9CED8"), 0.9f), "Gold record");
            BizBoss("Suit_Male", V(13.8f, 0, 7), 220, Gesture.Kind.Call);
            CeoDesk(color);
        }

        void NewsRoom(string name, string color, int seed)
        {
            Shell("carpet", "#1E2A50", null, "#2B2F38", color, name, color, 0.1f, false);
            // The anchor desk under lights, cameras pointed at it.
            Put(new[] { "desk" }, V(9, 0, 9.6f), 180, V(4, 0.85f, 1.0f));
            Shapes.Box(root, P(9, 0.45f, 9.05f), V(4.1f, 0.9f, 0.06f), Shapes.Mat(Shapes.Hex(color), 0.5f), "Desk front");
            Town.Sign(P(9, 0.55f, 9.0f), 180, "CHANNEL 9 NEWS", color, 3.4f, 0.4f, root);
            WallScreen(V(9, 2.0f, 11.84f), V(7, 2.2f, 0.05f), "#1F5FBF");
            Town.Sign(P(9, 2.3f, 11.8f), 180, "9 · LIVE", "#C2362F", 3.4f, 0.6f, root);
            Sitter("anchor1", "Suit_Female", seed, V(8.1f, 0, 10.2f), 180, Gesture.Kind.Talk);
            Sitter("anchor2", "Suit_Male", seed + 1, V(9.9f, 0, 10.2f), 180, Gesture.Kind.Write, P(9.9f, 0.9f, 9.6f));
            foreach (var x in new[] { 6.5f, 11.5f })
            {
                Shapes.Cylinder(root, P(x, 0.7f, 5.6f), V(0.08f, 0.7f, 0.08f), Pole, "Tripod");
                Shapes.Box(root, P(x, 1.55f, 5.6f), V(0.5f, 0.45f, 0.8f), Shapes.Mat(Shapes.Hex("#1B1B22"), 0.5f), "Camera");
            }
            Stander("cameraop", "Casual_Bald", seed + 3, V(6.5f, 0, 4.7f), 0, Gesture.Kind.Point, P(6.5f, 1.5f, 5.4f));
            var cam = Group("Camera 2", V(11.5f, 0, 5.6f));
            Station(cam, "work", "Studio floor", V(11.5f, 0, 4.6f), 0);
            for (int i = 0; i < 3; i++) { Put(new[] { "desk" }, V(2.6f, 0, 3.5f + i * 2.2f), 90, V(1.4f, 0.78f, 0.8f)); Sitter("reporter" + i, i % 2 == 0 ? "Casual2_Male" : "Casual3_Female", seed + 5 + i, V(1.8f, 0, 3.5f + i * 2.2f), 90, Gesture.Kind.Type, P(2.6f, 0.85f, 3.5f + i * 2.2f)); }
            var sofa = Group("Green room", V(14.5f, 0, 3));
            Put(new[] { "loungeSofa" }, V(14.5f, 0, 2.6f), 0, V(2, 0.8f, 0.9f));
            Station(sofa, "buy", "Green room", V(14.5f, 0, 3.8f), 180);
            BizBoss("OldClassy_Female", V(13.4f, 0, 7.4f), 210, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void TapRoom(string name, string color, int seed)
        {
            Shell("wood", "#7A5236", null, "#5A3E2B", color, name, color, 0.8f, false);
            var copper = Shapes.Mat(Shapes.Hex("#B87333"), 0.85f);
            for (int i = 0; i < 4; i++) { Shapes.Cylinder(root, P(4 + i * 2.6f, 1.5f, 11), V(1.8f, 1.5f, 1.8f), copper, "Brew tank"); Shapes.Ball(root, P(4 + i * 2.6f, 3.0f, 11), 1.8f, copper, "Tank top"); }
            for (int i = 0; i < 3; i++) { var b = Shapes.Cylinder(root, P(15.4f, 0.45f + i * 0.0f, 9 + i * 1.1f), V(0.9f, 0.5f, 0.9f), Look.Wood("#8C5A2E", 1), "Barrel"); b.transform.rotation = Quaternion.Euler(90, 90, 0); }
            for (float x = 6; x <= 12; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.6f), 0, V(1.0f, 1.05f, 0.7f));
            for (int i = 0; i < 6; i++) Shapes.Box(root, P(6.5f + i * 1.0f, 1.35f, 7.75f), V(0.06f, 0.5f, 0.06f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Tap");
            for (int i = 0; i < 4; i++) Put(new[] { "stoolBar" }, V(6.5f + i * 1.6f, 0, 6.6f), 0, V(0.5f, 0.8f, 0.5f), false);
            Sitter("drinker1", "Casual_Male", seed, V(6.5f, 0, 6.6f), 0, Gesture.Kind.Sip, P(6.5f, 1.2f, 7.3f), 0.75f);
            Sitter("drinker2", "Casual3_Female", seed + 2, V(9.7f, 0, 6.6f), 0, Gesture.Kind.Sip, P(9.7f, 1.2f, 7.3f), 0.75f);
            Stander("bartender", "Casual2_Male", seed + 4, V(8.6f, 0, 8.4f), 180, Gesture.Kind.Pour, P(8.6f, 1.2f, 7.6f));
            var taps = Group("Taps", V(9, 0, 7.6f));
            Station(taps, "work", "The taps", V(10.6f, 0, 8.4f), 180);
            for (int t = 0; t < 2; t++) { Put(new[] { "tableRound" }, V(4 + t * 8, 0, 3.4f), 0, V(1.2f, 0.75f, 1.2f)); Sitter("table" + t, t == 0 ? "Casual2_Female" : "Casual3_Male", seed + 6 + t, V(3.1f + t * 8, 0, 3.4f), 90, Gesture.Kind.Sip, P(3.6f + t * 8, 0.8f, 3.4f)); }
            var bar = Group("Bar stools", V(11.3f, 0, 6.6f));
            Station(bar, "buy", "The bar", V(11.3f, 0, 5.6f), 0);
            BizBoss("Casual_Bald", V(13.6f, 0, 9.2f), 200, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void GymRoom(string name, string color, int seed)
        {
            Shell("tile", "#2B2F38", "#1B1B22", "#3A3F4C", color, name, color, 0.2f, false);
            var black = Shapes.Mat(Shapes.Hex("#1B1B22"), 0.5f);
            var steel = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.8f);
            for (int i = 0; i < 4; i++)
            {
                float x = 3 + i * 2.2f;
                Block("Treadmill", V(x, 0, 10.8f), V(0.9f, 0.3f, 1.9f), black);
                Shapes.Box(root, P(x, 1.1f, 11.6f), V(0.8f, 0.6f, 0.08f), black, "Console");
                if (i % 2 == 0) Stander("runner" + i, i == 0 ? "Casual2_Female" : "Casual_Male", seed + i, V(x, 0.3f, 10.6f), 0, Gesture.Kind.Jacks);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = 3.5f + i * 4;
                Shapes.Box(root, P(x, 0.45f, 5.5f), V(0.5f, 0.45f, 1.4f), black, "Bench");
                Shapes.Box(root, P(x, 1.2f, 5.0f), V(1.8f, 0.06f, 0.06f), steel, "Bar");
                foreach (var dx in new[] { -0.85f, 0.85f }) Shapes.Cylinder(root, P(x + dx, 1.2f, 5.0f), V(0.45f, 0.05f, 0.45f), black, "Plate").transform.rotation = Quaternion.Euler(0, 0, 90);
            }
            Stander("lifter", "Casual_Bald", seed + 4, V(7.5f, 0, 4.4f), 0, Gesture.Kind.Pushup);
            // Mats for the class.
            Rug(V(12, 0.012f, 5.2f), V(5, 0.01f, 3.6f), "#3A6B8C");
            Stander("member1", "Casual3_Female", seed + 6, V(11, 0, 5), 180, Gesture.Kind.Jacks);
            Stander("member2", "Casual2_Male", seed + 7, V(13, 0, 5), 180, Gesture.Kind.Jacks);
            var mats = Group("Class mats", V(12, 0, 5.2f));
            Station(mats, "work", "Class mats", V(12, 0, 7.2f), 180);
            var rack = Group("Free weights", V(3.5f, 0, 5.5f));
            Station(rack, "buy", "Free weights", V(3.5f, 0, 6.6f), 180);
            BizBoss("Casual_Male", V(14.6f, 0, 8.2f), 220, Gesture.Kind.Arms);
            CeoDesk(color);
        }

        void SpaRoom(string name, string color, int seed)
        {
            Shell("wood", "#D8CFC0", null, "#EEF5F2", color, name, color, 0.75f, false);
            var white = Shapes.Mat(Shapes.Hex("#F7F4EE"), 0.2f);
            for (int i = 0; i < 2; i++)
            {
                float x = 4 + i * 4;
                Block("Massage table", V(x, 0, 10.2f), V(0.8f, 0.75f, 2.0f), white);
                Rug(V(x, 0.012f, 10.2f), V(2.2f, 0.01f, 3), "#BFD8CF");
                Stander("therapist" + i, "Casual2_Female", seed + i, V(x + 0.8f, 0, 10.2f), 270, Gesture.Kind.Wipe, P(x, 0.85f, 10.2f));
            }
            var tables = Group("Massage room", V(4, 0, 10.2f));
            Station(tables, "buy", "Massage room", V(5.8f, 0, 9), 270);
            // Salon chairs and mirrors.
            for (int i = 0; i < 3; i++)
            {
                float x = 11 + i * 2.2f;
                Put(new[] { "chairModernFrameCushion", "chair" }, V(x, 0, 10.4f), 180, V(0.7f, 1.0f, 0.7f), false);
                Put(new[] { "bathroomMirror" }, V(x, 1.4f, 11.85f), 180, V(0.8f, 1.0f, 0.06f), false);
                if (i < 2) { Sitter("client" + i, i == 0 ? "OldClassy_Female" : "Casual_Male", seed + 3 + i, V(x, 0, 10.4f), 180); Stander("stylist" + i, "Casual3_Female", seed + 5 + i, V(x + 0.7f, 0, 9.6f), 300, Gesture.Kind.Repair, P(x, 1.4f, 10.4f)); }
            }
            var chair = Group("Salon chair", V(15.4f, 0, 10.4f));
            Station(chair, "work", "Salon chair", V(15.4f, 0, 9.4f), 0);
            Put(new[] { "pottedPlant" }, V(1.2f, 0, 4), 0, V(0.7f, 1.4f, 0.7f), false);
            BizBoss("Casual3_Female", V(13.8f, 0, 5.4f), 200, Gesture.Kind.Type, P(13.8f, 1.0f, 4.6f));
            Put(new[] { "kitchenBar" }, V(13.8f, 0, 4.6f), 0, V(1.6f, 1.0f, 0.7f));
            CeoDesk(color);
        }

        void StorageRoom(string name, string color, int seed)
        {
            Shell("tile", "#C9CED8", "#9AA3B2", "#E4E1DA", color, name, color, 0.3f, false);
            var door = Shapes.Mat(Shapes.Hex(color), 0.4f);
            for (int i = 0; i < 5; i++) { Shapes.Box(root, P(2.5f + i * 2.4f, 1.3f, 11.85f), V(2.0f, 2.6f, 0.06f), door, "Unit door"); Town.Sign(P(2.5f + i * 2.4f, 2.8f, 11.8f), 180, "UNIT " + (101 + i), "#3A3F4C", 1.4f, 0.3f, root); }
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 5), 0, V(1.0f, 1.0f, 0.7f));
            Stander("clerk", "Worker_Female", seed, V(14, 0, 5.9f), 180, Gesture.Kind.Type, P(14, 1.1f, 5));
            for (int i = 0; i < 6; i++) Put(new[] { "cardboardBoxClosed" }, V(3 + (i % 3) * 0.7f, (i / 3) * 0.5f, 7), i * 15, V(0.6f, 0.5f, 0.6f), false);
            var units = Group("Units", V(7.3f, 0, 11.8f));
            Station(units, "work", "Auction row", V(7.3f, 0, 10.4f), 0);
            Stander("bidder1", "Casual_Bald", seed + 2, V(5.5f, 0, 9.8f), 0, Gesture.Kind.Point, P(5.5f, 1.4f, 11.6f));
            Stander("bidder2", "Casual2_Male", seed + 3, V(9, 0, 9.6f), 20, Gesture.Kind.Arms);
            var desk = Group("Rent a unit", V(14, 0, 5));
            Station(desk, "buy", "Front desk", V(14, 0, 3.9f), 0);
            BizBoss("Casual3_Female", V(16.2f, 0, 7.6f), 230, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void ArenaSuite(string name, string color, int seed)
        {
            Shell("carpet", "#2B2F38", null, "#1B1B22", color, name, color, 0.4f, false);
            // The court below the suite windows, with players warming up.
            var court = Look.Wood("#C8975A", 2);
            Look.Ground(root, new Rect(O.x - 4, O.z + 14, W + 8, 15), -6f, court, "Court");
            Shapes.Box(root, P(W / 2, -5.98f, 21.5f), V(0.12f, 0.01f, 15), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.2f), "Half line");
            foreach (var x in new[] { -3f, W + 3 })
            {
                Shapes.Cylinder(root, P(x, -4, 21.5f), V(0.12f, 2, 0.12f), Pole, "Hoop pole");
                Shapes.Box(root, P(x + (x < 0 ? 0.6f : -0.6f), -2.6f, 21.5f), V(0.06f, 1.0f, 1.8f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.5f), "Backboard");
            }
            for (int i = 0; i < 4; i++) Stander("player" + i, i % 2 == 0 ? "Casual_Male" : "Casual2_Male", seed + i, V(4 + i * 3, -6, 20 + (i % 2) * 3), i * 70, Gesture.Kind.Jacks);
            // Sofas, a bar and the big screen.
            Put(new[] { "loungeSofaLong", "loungeSofa" }, V(9, 0, 9.4f), 180, V(4, 0.8f, 1.0f));
            var seats = Group("Owner's seats", V(9, 0, 9.4f));
            Station(seats, "buy", "Owner's seats", V(9, 0, 8.2f), 0);
            WallScreen(V(1.2f, 2.0f, 7), V(0.05f, 1.6f, 2.8f), "#FF4D5E", 90);
            for (float x = 3; x <= 6; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 4.2f), 0, V(1.0f, 1.0f, 0.7f));
            Stander("waiter", "Suit_Female", seed + 6, V(4.5f, 0, 5.1f), 180, Gesture.Kind.Pour, P(4.5f, 1.1f, 4.2f));
            var bar = Group("Suite bar", V(4.5f, 0, 4.2f));
            Station(bar, "work", "Suite bar", V(4.5f, 0, 3.1f), 0);
            Sitter("guest1", "Suit_Male", seed + 7, V(7.6f, 0, 9.6f), 180, Gesture.Kind.Sip);
            // The practice court inside the suite level: hardwood, a hoop and two players shooting around.
            Look.Ground(root, new Rect(O.x + 9.5f, O.z + 0.6f, 9.6f, 5.4f), 0.01f, court, "Practice court");
            Shapes.Box(root, P(14.3f, 0.02f, 3.3f), V(0.08f, 0.01f, 5.4f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.2f), "Court line");
            Shapes.Cylinder(root, P(18.8f, 1.6f, 3.3f), V(0.1f, 1.6f, 0.1f), Pole, "Practice hoop pole");
            Shapes.Box(root, P(18.5f, 3.05f, 3.3f), V(0.06f, 0.9f, 1.6f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.5f), "Practice backboard");
            Shapes.Cylinder(root, P(18.15f, 2.75f, 3.3f), V(0.45f, 0.02f, 0.45f), Shapes.Mat(Shapes.Hex("#FF6A13"), 0.4f), "Rim");
            Stander("shooter1", "Casual_Male", seed + 20, V(15.2f, 0, 2.4f), 90, Gesture.Kind.Aim);
            Stander("shooter2", "Casual2_Male", seed + 21, V(12.4f, 0, 4.2f), 90, Gesture.Kind.Jacks);
            Shapes.Ball(root, P(16.4f, 1.1f, 2.6f), 0.24f, Shapes.Mat(Shapes.Hex("#E0702A"), 0.3f), "Ball");
            // Team banners on the walls.
            for (int i = 0; i < 4; i++) Shapes.Box(root, P(4 + i * 4, 3.2f, D - 0.15f), V(1.4f, 1.8f, 0.04f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? color : "#F4F4F0"), 0.3f), "Banner");
            BizBoss("Suit_Male", V(13.8f, 0, 6.6f), 210, Gesture.Kind.Clipboard);
            CeoDesk(color);
        }

        void ClubhouseRoom(string name, string color, int seed)
        {
            Shell("wood", "#6E4B3A", null, "#F1EADB", color, name, color, 0.85f, false);
            Shapes.Box(root, P(1.2f, 1.2f, 9.5f), V(1.0f, 2.4f, 2.4f), Shapes.Mat(Shapes.Hex("#9C8A72"), 0.1f), "Fireplace");
            Shapes.Box(root, P(1.75f, 0.7f, 9.5f), V(0.05f, 0.8f, 1.2f), Shapes.Glow(Shapes.Hex("#FF8A3D")), "Fire");
            Put(new[] { "loungeChair" }, V(3.4f, 0, 8.6f), 270, V(0.9f, 0.9f, 0.9f));
            Put(new[] { "loungeChair" }, V(3.4f, 0, 10.4f), 270, V(0.9f, 0.9f, 0.9f));
            Sitter("member1", "OldClassy_Female", seed, V(3.4f, 0, 10.4f), 270, Gesture.Kind.Sip);
            for (int t = 0; t < 3; t++)
            {
                float x = 7 + t * 3;
                Put(new[] { "tableCloth", "table" }, V(x, 0, 4), 0, V(1.4f, 0.78f, 1.0f));
                if (t != 1) { Sitter("diner" + t, t == 0 ? "Suit_Male" : "OldClassy_Female", seed + 2 + t, V(x - 0.9f, 0, 4), 90, Gesture.Kind.Talk); Put(new[] { "chairCushion" }, V(x + 0.9f, 0, 4), 270, V(0.5f, 0.9f, 0.5f), false); }
            }
            var dining = Group("Dining room", V(10, 0, 4));
            Station(dining, "buy", "Dining room", V(10, 0, 5.4f), 180);
            for (float x = 9; x <= 13; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 9.4f), 0, V(1.0f, 1.05f, 0.7f));
            Stander("bartender", "Suit_Male", seed + 6, V(11, 0, 10.3f), 180, Gesture.Kind.Pour, P(11, 1.2f, 9.4f));
            var bar = Group("Members' bar", V(12.5f, 0, 9.4f));
            Station(bar, "work", "Members' bar", V(12.5f, 0, 10.3f), 180);
            for (int i = 0; i < 3; i++) Shapes.Box(root, P(6 + i * 1.0f, 1.8f, 11.85f), V(0.6f, 0.8f, 0.05f), Shapes.Mat(Shapes.Hex("#E3B341"), 0.9f), "Trophy");
            BizBoss("Suit_Male", V(15.0f, 0, 6.2f), 220, Gesture.Kind.Talk);
            CeoDesk(color);
        }

        void TrackHut(string name, string color, int seed)
        {
            Shell("tile", "#1B1B22", "#F4F4F0", "#2B2F38", color, name, color, 0.3f, false);
            for (int i = 0; i < 10; i++) Shapes.Ball(root, P(2.2f + i * 0.6f, 1.7f, 11.7f), 0.24f, Shapes.Mat(Shapes.Hex(new[] { "#E5484D", "#F2C14E", "#2D6CDF" }[i % 3]), 0.5f), "Helmet");
            Shapes.Box(root, P(5, 1.4f, 11.85f), V(6.4f, 0.08f, 0.06f), Pole, "Helmet rack");
            for (float x = 11; x <= 15; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 6), 0, V(1.0f, 1.0f, 0.7f));
            Stander("marshal", "Casual_Male", seed, V(13, 0, 6.9f), 180, Gesture.Kind.Type, P(13, 1.1f, 6));
            Put(new[] { "bench" }, V(4, 0, 4.4f), 0, V(2.4f, 0.5f, 0.5f));
            Sitter("kid1", "Casual2_Female", seed + 2, V(3.4f, 0, 4.4f), 0, Gesture.Kind.Text);
            Sitter("kid2", "Casual3_Male", seed + 3, V(4.6f, 0, 4.4f), 0);
            Catalog.Spawn(root, new[] { "kart-oozi" }, O + V(8, 0, 9.6f), 90, V(1.3f, 0, 2.2f), true, "Kart");
            var kart = Group("Kart", V(8, 0, 9.6f));
            Station(kart, "work", "Pit kart", V(8, 0, 8.3f), 0);
            var desk = Group("Ticket counter", V(13, 0, 6));
            Station(desk, "buy", "Ticket counter", V(12, 0, 4.9f), 0);
            BizBoss("Casual_Bald", V(15.6f, 0, 8), 230, Gesture.Kind.Arms);
            CeoDesk(color);
        }
    }
}
