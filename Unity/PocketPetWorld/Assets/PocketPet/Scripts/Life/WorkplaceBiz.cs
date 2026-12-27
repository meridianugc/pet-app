using System.Collections;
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

        IEnumerator BizRoomSteps()
        {
            BizId = NextBizId;
            string room = NextBizRoom, name = NextBizName, color = NextBizColor;
            int seed = Mathf.Abs(BizId.GetHashCode()) % 97;
            var parts = room switch
            {
                "sparklab" => SparkLabSteps(name, color, seed),
                "designshop" => DesignShopSteps(name, color, seed),
                "boutique" => BoutiqueSteps(name, color, seed),
                "yachts" => YachtsRoomSteps(name, color, seed),
                "seafood" => SeafoodRoomSteps(name, color, seed),
                "charter" => CharterRoomSteps(name, color, seed),
                "yachtcabin" => YachtCabinSteps(name, color, seed),
                "cinema" => CinemaRoomSteps(name, color, seed),
                "autobody" => AutoBodyRoomSteps(name, color, seed),
                "motel" => MotelRoomSteps(name, color, seed),
                "chop" => ChopRoomSteps(name, color, seed),
                "casino" => CasinoFloorSteps(name, color, seed),
                "field" => FieldRoomSteps(name, color, seed),
                "food" => FoodRoomSteps(name, color, seed),
                "bank" => BankRoomSteps(name, color, seed),
                "studio" => StudioRoomSteps(name, color, seed),
                "newsroom" => NewsRoomSteps(name, color, seed),
                "taproom" => TapRoomSteps(name, color, seed),
                "gym" => GymRoomSteps(name, color, seed),
                "spa" => SpaRoomSteps(name, color, seed),
                "storage" => StorageRoomSteps(name, color, seed),
                "arena" => ArenaSuiteSteps(name, color, seed),
                "club" => ClubhouseRoomSteps(name, color, seed),
                "track" => TrackHutSteps(name, color, seed),
                "rowcarwash" => RowCarWashSteps(name, color, seed),
                "rowlaundromat" => RowLaundrySteps(name, color, seed),
                "rowdrycleaners" => RowCleanersSteps(name, color, seed),
                "rowdiner" => RowDinerSteps(name, color, seed),
                "rowbarber" => RowBarberSteps(name, color, seed),
                "rowtattoo" => RowTattooSteps(name, color, seed),
                "office" => OfficeRoomSteps(name, color, seed),
                _ => ShopRoomSteps(name, color, seed),
            };
            while (parts.MoveNext()) yield return null;
            if (Exit != null) Exit.Title = "Door outside";
        }

        // ---------- Shared pieces ----------

        /// The owner's desk in the back right corner: desk, chair, laptop, a lamp and a plant.
        void CeoDesk(string color)
        {
            var g = Group("CEO desk", V(15.6f, 0, 9.8f));
            Put(new[] { "desk" }, V(15.6f, 0, 9.8f), 0, V(1.8f, 0.8f, 0.9f));
            Put(new[] { "chairDesk" }, V(15.6f, 0, 10.7f), 180, V(0.6f, 1.0f, 0.6f), false);
            Put(new[] { "laptop" }, V(15.6f, 0.78f, 9.75f), 0, V(0.4f, 0.25f, 0.3f), false);
            Put(new[] { "lampSquareTable" }, V(16.3f, 0.78f, 9.7f), 0, V(0.3f, 0.5f, 0.3f), false);
            Put(new[] { "pottedPlant" }, V(17.3f, 0, 11.3f), 0, V(0.6f, 1.2f, 0.6f), false);
            Town.Sign(P(15.6f, 2.3f, NextBizRoom == "bank" ? 11.72f : 11.86f), 180, "CEO", color, 1.4f, 0.4f, root);
            Put(new[] { "filing" }, V(14.2f, 0, 11.65f), 180, V(0.5f, 1.05f, 0.55f));
            Rug(V(15.6f, 0.012f, 9.9f), V(3.0f, 0.01f, 2.4f), "#4A5568");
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

        /// A thin round bar between two world points.
        void Limb(Vector3 a, Vector3 b, float thick, Material m)
        {
            var c = Shapes.Cylinder(root, (a + b) / 2, V(thick, (b - a).magnitude / 2, thick), m, "Bar");
            c.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        void WallScreen(Vector3 local, Vector3 size, string glow, float yaw = 180)
        {
            var s = Shapes.Box(root, O + local, size, Shapes.Glow(Shapes.Hex(glow)), "Screen");
            s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------- Rooms ----------

        IEnumerator FoodRoomSteps(string name, string color, int seed)
        {
            bool cafe = BizId == "coffee", pizza = BizId == "pizza";
            Shell("tile", cafe ? "#C9B59A" : "#E9E4DA", cafe ? "#8C6646" : "#C9372C", cafe ? "#F1E4D0" : "#FFF4D6", color, name, color, 0.7f, false);
            yield return null;
            // The counter across the room, the kitchen behind it.
            for (float x = 6.5f; x <= 14.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            var reg = Put(new[] { "computerScreen" }, V(8, 1.0f, 7.2f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { pizza ? "kitchenStove" : "kitchenStoveElectric", "kitchenStove" }, V(8 + i * 2.2f, 0, 11.4f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            Put(new[] { "hoodLarge", "hoodModern" }, V(10.2f, 2.3f, 11.6f), 180, V(pizza ? 0.01f : 3.4f, 0.6f, 0.6f), false);
            yield return null;
            Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(14.6f, 0, 11.4f), 180, V(1.0f, 2.0f, 0.8f));
            yield return null;
            Put(new[] { "kitchenSink" }, V(5.8f, 0, 11.4f), 180, V(1.0f, 0.9f, 0.8f));
            yield return null;
            if (cafe) { Put(new[] { "kitchenCoffeeMachine" }, V(12, 1.0f, 7.25f), 0, V(0.5f, 0.5f, 0.4f), false); Put(new[] { "croissant" }, V(13.5f, 1.02f, 7.2f), 0, V(0.25f, 0.12f, 0.2f), false); Put(new[] { "muffin" }, V(14, 1.02f, 7.2f), 0, V(0.15f, 0.15f, 0.15f), false); }
            yield return null;
            if (pizza)
            {
                Put(new[] { "brickOven" }, V(10.2f, 0, 11.35f), 180, V(2.6f, 2.5f, 1.2f), false);
                for (int i = 0; i < 4; i++) Put(new[] { "pizza-box" }, V(13.2f, 1.02f + i * 0.05f, 7.2f), i * 4, V(0.42f, 0.05f, 0.42f), false);
            }
            yield return null;
            // Menu boards hang over the counter, and the line behind it is stocked.
            Put(new[] { "menuBoard" }, V(6.9f, 1.75f, 11.98f), 180, V(2.1f, 0.95f, 0.05f), false);
            yield return null;
            Put(new[] { "menuBoard" }, V(13.9f, 2.05f, 11.98f), 180, V(1.5f, 0.75f, 0.05f), false);
            yield return null;
            if (!cafe && !pizza) Put(new[] { "fryer" }, V(11.3f, 0, 11.45f), 180, V(0.8f, 1.05f, 0.75f));
            yield return null;
            if (cafe) for (int i = 0; i < 2; i++) Put(new[] { "pillShelf" }, V(8.8f + i * 2.6f, 1.2f, 11.98f), 180, V(1.2f, 0.6f, 0.22f), false);
            yield return null;
            Put(new[] { "chopBoard" }, V(9.1f, 0.9f, 11.4f), 180, V(0.5f, 0.1f, 0.36f), false);
            yield return null;
            Put(new[] { "plateStack" }, V(13.4f, 0.0f + 1.02f, 7.35f), 0, V(0.25f, 0.18f, 0.25f), false);
            yield return null;
            Put(new[] { "paperBags" }, V(10.0f, 1.02f, 7.3f), 0, V(0.7f, 0.26f, 0.22f), false);
            yield return null;
            Put(new[] { "waterCooler" }, V(17.6f, 0, 6.6f), 270, V(0.34f, 1.25f, 0.34f));
            yield return null;
            // Your shift spot at the grill and the order counter.
            var grill = Group("Grill", V(10.2f, 0, 11.4f));
            Station(grill, "work", cafe ? "Espresso bar" : "Kitchen", V(10.2f, 0, 10.3f), 0);
            yield return null;
            var counter = Group("Order counter", V(9, 0, 7.2f));
            Station(counter, "buy", "Order counter", V(9, 0, 6.1f), 0);
            yield return null;
            // Staff at work and customers eating.
            Stander("cook1", "Chef_Female", seed, V(8, 0, 10.4f), 0, Gesture.Kind.Wipe, P(8, 1.0f, 11.1f));
            yield return null;
            Stander("cook2", "Worker_Female", seed + 3, V(12.4f, 0, 10.4f), 0, Gesture.Kind.Repair, P(12.4f, 1.0f, 11.1f));
            yield return null;
            Stander("cashier", "Casual2_Male", seed + 5, V(8, 0, 8.0f), 180, Gesture.Kind.Type, P(8, 1.1f, 7.2f));
            yield return null;
            BizBoss("Casual3_Female", V(13.6f, 0, 8.3f), 200, Gesture.Kind.Clipboard);
            yield return null;
            Stander("guest1", "Casual_Male", seed + 7, V(10.6f, 0, 6.0f), 0, Gesture.Kind.Text);
            yield return null;
            Stander("guest2", "Casual2_Female", seed + 8, V(11.6f, 0, 5.4f), 0);
            yield return null;
            for (int t = 0; t < 3; t++)
            {
                yield return null;
                float x = 5.5f + t * 4.2f;
                Put(new[] { "tableRound", "table" }, V(x, 0, 3.2f), 0, V(1.2f, 0.75f, 1.2f));
                Put(new[] { "chairModernCushion", "chair" }, V(x - 0.95f, 0, 3.2f), 90, V(0.5f, 0.9f, 0.5f), false);
                Put(new[] { "chairModernCushion", "chair" }, V(x + 0.95f, 0, 3.2f), 270, V(0.5f, 0.9f, 0.5f), false);
                if ((t + seed) % 3 != 2) Sitter("diner" + t, t % 2 == 0 ? "Casual3_Male" : "Casual3_Female", seed + t * 2, V(x - 0.95f, 0, 3.2f), 90, Gesture.Kind.Sip, P(x - 0.4f, 0.8f, 3.2f));
                Put(new[] { cafe ? "cup-coffee" : pizza ? "pizza-box" : "sandwich", "mug" }, V(x - 0.2f, 0.76f, 3.2f), 0, V(0.3f, 0.12f, 0.3f), false);
            }
            yield return null;
            CeoDesk(color);
        }

        IEnumerator ShopRoomSteps(string name, string color, int seed)
        {
            string wall = BizId == "pawn" ? "#3A2E1E" : BizId == "greenleaf" ? "#E8F1E4" : BizId == "flowers" ? "#FBEFF3" : "#EAF3FB";
            Shell("wood", BizId == "pawn" ? "#6E4B3A" : "#C9A57A", null, wall, color, name, color, 0.6f, false);
            yield return null;
            // Shelves along the back and the left wall, stocked.
            for (int i = 0; i < 5; i++)
            {
                yield return null;
                Put(new[] { "bookcaseOpen" }, V(3.2f + i * 2.1f, 0, 11.5f), 180, V(1.9f, 2.0f, 0.5f));
            }
            yield return null;
            // Glass display cases in the middle.
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                Put(new[] { "glassCounter" }, V(6 + i * 3.6f, 0, 6.5f), 0, V(2.4f, 1.0f, 0.8f));
                if (BizId == "flowers") Put(new[] { "Flower_3_Group", "plantSmall1" }, V(6 + i * 3.6f, 1.01f, 6.5f), 0, V(0.8f, 0.5f, 0.6f), false);
                if (BizId == "pawn") for (int j = 0; j < 7; j++) Put(new[] { j % 3 == 0 ? "trophy" : "goldRecord", "trophy" }, V(5.1f + i * 3.6f + j * 0.3f, 0.53f, 6.5f), j * 20, V(0.2f, 0.26f, j % 3 == 0 ? 0.2f : 0.04f), false);
            }
            yield return null;
            if (BizId == "flowers") for (int i = 0; i < 6; i++) Put(new[] { i % 2 == 0 ? "Flower_4_Group" : "pottedPlant", "pottedPlant" }, V(1.4f + i * 0.8f, 0, 9.2f), i * 40, V(0.7f, 0.9f, 0.7f), false);
            yield return null;
            if (BizId == "pets") { Glass(V(2.2f, 1.2f, 9), V(0.6f, 0.8f, 2.4f)); Put(new[] { "bench" }, V(3.4f, 0, 4.8f), 90, V(1.6f, 0.5f, 0.5f)); }
            yield return null;
            if (BizId == "pets") { Put(new[] { "petBed" }, V(5.4f, 0, 4.2f), 0, V(0.9f, 0.22f, 0.7f), false); Put(new[] { "petBed" }, V(6.6f, 0, 4.1f), 20, V(0.7f, 0.2f, 0.6f), false); Put(new[] { "toyBasket" }, V(7.6f, 0, 4.2f), 0, V(0.5f, 0.45f, 0.5f), false); Put(new[] { "bowls" }, V(8.5f, 0, 4.2f), 0, V(0.6f, 0.14f, 0.3f), false); }
            yield return null;
            if (BizId == "pawn") { Put(new[] { "televisionVintage", "televisionModern" }, V(13.5f, 1.0f, 11.4f), 180, V(0.8f, 0.6f, 0.4f), false); for (int i = 0; i < 5; i++) Put(new[] { "guitar" }, V(3.0f + i * 0.75f, 2.12f, 11.98f), 180, V(0.36f, 1.05f, 0.1f), false);
                for (int i = 0; i < 3; i++) Put(new[] { "goldRecord" }, V(11.6f + i * 0.85f, 2.2f, 11.98f), 180, V(0.7f, 0.85f, 0.05f), false); }
            yield return null;
            // The counter and register at the front right.
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 4.6f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Put(new[] { "paperBags" }, V(15.0f, 1.02f, 4.7f), 0, V(0.7f, 0.26f, 0.22f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(13.2f, 1.0f, 4.6f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            var counter = Group("Counter", V(14, 0, 4.6f));
            Station(counter, "work", "The counter", V(14, 0, 5.6f), 180);
            yield return null;
            var browse = Group("Shelves", V(7.4f, 0, 11.5f));
            Station(browse, "buy", "Shelves", V(7.4f, 0, 10.3f), 0);
            yield return null;
            Stander("clerk", "Casual2_Female", seed, V(13.2f, 0, 5.5f), 180, Gesture.Kind.Type, P(13.2f, 1.1f, 4.6f));
            yield return null;
            Stander("shopper1", "Casual_Male", seed + 2, V(4.2f, 0, 10.4f), 0, Gesture.Kind.Point, P(4.2f, 1.2f, 11.3f));
            yield return null;
            Stander("shopper2", "Casual3_Female", seed + 4, V(9.6f, 0, 5.6f), 180, Gesture.Kind.Point, P(9.6f, 1.1f, 6.4f));
            yield return null;
            BizBoss("Suit_Male", V(16.4f, 0, 6.4f), 250, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator OfficeRoomSteps(string name, string color, int seed)
        {
            Shell("carpet", BizId == "lumen" ? "#3B3F58" : "#5B6478", null, "#E9ECF2", color, name, color, 0.25f, false);
            yield return null;
            // Desks in two rows with people working.
            int k = 0;
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                {
                yield return null;
                    float x = 3.5f + c * 2.8f, z = 4.2f + r * 3.2f;
                    Put(new[] { "desk" }, V(x, 0, z), 180, V(1.6f, 0.78f, 0.8f));
                    Put(new[] { "computerScreen" }, V(x, 0.78f, z + 0.15f), 180, V(0.55f, 0.45f, 0.2f), false);
                    Put(new[] { "chairDesk" }, V(x, 0, z - 0.75f), 0, V(0.6f, 1.0f, 0.6f), false);
                    if ((k++ + seed) % 4 != 3)
                        Sitter("worker" + k, k % 2 == 0 ? "Suit_Female" : "Casual2_Male", seed + k, V(x, 0, z - 0.75f), 0, k % 3 == 0 ? Gesture.Kind.Call : Gesture.Kind.Type, P(x, 0.85f, z - 0.1f));
                }
            yield return null;
            // A big wall screen: the dispatch map, the app's numbers or the job board.
            Put(new[] { "videoWall" }, V(7.6f, 0.9f, 11.98f), 180, V(6.0f, 1.8f, 0.08f), false);
            yield return null;
            var board = Group("Planning table", V(10.5f, 0, 9.8f));
            Put(new[] { "table" }, V(10.5f, 0, 9.8f), 0, V(2.2f, 0.78f, 1.1f));
            yield return null;
            Put(new[] { "copier" }, V(17.4f, 0, 6.6f), 270, V(1.0f, 1.1f, 0.65f));
            yield return null;
            Put(new[] { "waterCooler" }, V(17.6f, 0, 5.4f), 270, V(0.34f, 1.25f, 0.34f));
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "filing" }, V(0.35f, 0, 6.2f + i * 0.56f), 90, V(0.5f, 1.35f, 0.55f));
            yield return null;
            Put(new[] { "whiteboard" }, V(17.98f, 1.1f, 3.4f), 270, V(2.2f, 1.2f, 0.05f), false);
            yield return null;
            Put(new[] { "laptop" }, V(10.1f, 0.78f, 9.7f), 0, V(0.36f, 0.24f, 0.26f), false);
            yield return null;
            Put(new[] { "books" }, V(11.2f, 0.78f, 10.0f), 20, V(0.3f, 0.16f, 0.24f), false);
            yield return null;
            Station(board, "work", BizId == "logistics" ? "Dispatch table" : BizId == "lumen" ? "Hack table" : "Plans table", V(10.5f, 0, 8.8f), 0);
            yield return null;
            Stander("planner", "Casual_Bald", seed + 9, V(11.6f, 0, 8.9f), 330, Gesture.Kind.Point, P(10.9f, 0.9f, 9.8f));
            yield return null;
            var water = Group("Lobby", V(2.6f, 0, 10.4f));
            Put(new[] { "loungeSofa" }, V(2.6f, 0, 10.4f), 180, V(2.0f, 0.8f, 0.9f));
            yield return null;
            Station(water, "buy", "Visitor sofa", V(2.6f, 0, 9.4f), 180);
            yield return null;
            BizBoss(BizId == "lumen" ? "Casual3_Female" : "Suit_Male", V(13.8f, 0, 7.2f), 200, Gesture.Kind.Talk);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator BankRoomSteps(string name, string color, int seed)
        {
            Shell("tile", "#E9E4DA", "#B9B4AA", "#F1EADB", "#1E4D3A", name, color, 0.5f, false);
            yield return null;
            // Teller line with glass.
            for (float x = 5.5f; x <= 13.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.4f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Glass(V(9.5f, 1.65f, 7.15f), V(8.8f, 1.1f, 0.05f));
            yield return null;
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                float x = 6 + i * 2.3f;
                Stander("teller" + i, i % 2 == 0 ? "Suit_Female" : "Suit_Male", seed + i, V(x, 0, 8.2f), 180, i % 2 == 0 ? Gesture.Kind.Count : Gesture.Kind.Type, P(x, 1.1f, 7.4f));
                if (i < 3) Stander("customer" + i, i == 1 ? "OldClassy_Female" : "Casual_Male", seed + 10 + i, V(x, 0, 6.4f), 0, Gesture.Kind.Talk);
            }
            yield return null;
            // The vault: a big round door on the back wall.
            var vault = Group("Vault", V(9.5f, 0, 11.7f));
            var behind = BankVaultSteps(); while (behind.MoveNext()) yield return null;
            yield return null;
            Put(new[] { "ropeLine" }, V(6.0f, 0, 5.2f), 0, V(3.0f, 0.95f, 0.3f), false);
            yield return null;
            Put(new[] { "ropeLine" }, V(11.4f, 0, 5.2f), 0, V(3.0f, 0.95f, 0.3f), false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "computerScreen" }, V(6.55f + i * 2.3f, 1.05f, 7.5f), 0, V(0.42f, 0.36f, 0.16f), false);
            yield return null;
            for (int i = 0; i < 2; i++) Put(new[] { "filing" }, V(6.2f + i * 0.55f, 0, 11.65f), 180, V(0.5f, 1.35f, 0.55f));
            yield return null;
            Put(new[] { "flagStand" }, V(13.2f, 0, 11.4f), 180, V(0.5f, 2.4f, 0.3f), false);
            yield return null;
            Put(new[] { "laptop" }, V(3.0f, 0.78f, 9.4f), 270, V(0.36f, 0.24f, 0.26f), false);
            yield return null;
            Rug(V(9.5f, 0.012f, 3.4f), V(5.0f, 0.01f, 2.6f), "#1E4D3A");
            yield return null;
            Station(vault, "work", "Teller window", V(9.5f, 0, 8.2f), 180);
            yield return null;
            // Loan desk and the waiting chairs.
            Put(new[] { "desk" }, V(3, 0, 9.6f), 270, V(1.6f, 0.78f, 0.8f));
            yield return null;
            Sitter("loanofficer", "Suit_Male", seed + 6, V(2.3f, 0, 9.6f), 90, Gesture.Kind.Write, P(3, 0.8f, 9.6f));
            yield return null;
            var lobby = Group("Lobby chairs", V(5.6f, 0, 4));
            for (int i = 0; i < 3; i++) Put(new[] { "chairCushion", "chair" }, V(4.7f + i * 0.9f, 0, 4), 180, V(0.6f, 0.9f, 0.6f), false);
            yield return null;
            Station(lobby, "buy", "Lobby", V(5.6f, 0, 3), 0);
            yield return null;
            BizBoss("Suit_Female", V(14.6f, 0, 6.6f), 230, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator StudioRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#5A4A3C", null, "#2A1F3D", color, name, color, 0.2f, false);
            yield return null;
            // The mixing desk, speakers and a glass vocal booth.
            Put(new[] { "mixer" }, V(8, 0, 6.5f), 180, V(3.2f, 0.95f, 1.1f));
            yield return null;
            foreach (var x in new[] { 5.6f, 10.4f }) Put(new[] { "speaker" }, V(x, 0, 7.2f), 180, V(0.6f, 1.4f, 0.6f));
            yield return null;
            var booth = Rect.MinMaxRect(O.x + 5.5f, O.z + 9, O.x + 11, O.z + 11.8f);
            Glass(V(8.25f, 1.3f, 9), V(5.5f, 2.4f, 0.05f));
            yield return null;
            Rug(V(8.25f, 0.012f, 10.4f), V(5, 0.01f, 2.6f), "#3A2E4F");
            yield return null;
            Stander("singer", "Casual2_Female", seed, V(8.2f, 0, 10.5f), 180, Gesture.Kind.Talk);
            yield return null;
            Put(new[] { "micStand" }, V(8.2f, 0, 10.0f), 0, V(0.3f, 1.6f, 0.3f), false);
            yield return null;
            Put(new[] { "acoustic" }, V(8.25f, 0.3f, 11.98f), 180, V(5.4f, 2.7f, 0.08f), false);
            yield return null;
            Put(new[] { "acoustic" }, V(0.02f, 1.0f, 8.6f), 90, V(2.4f, 1.8f, 0.08f), false);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "guitar" }, V(12.2f + i * 0.55f, 0, 9.2f), 200, V(0.36f, 1.05f, 0.3f), false);
            yield return null;
            Rug(V(8, 0.012f, 5.6f), V(4.4f, 0.01f, 2.4f), "#5A3B4E"); Rug(V(3, 0.012f, 3.9f), V(3.2f, 0.01f, 2.2f), "#3E4C6B");
            yield return null;
            Put(new[] { "tableCoffee" }, V(3.0f, 0, 5.1f), 0, V(1.1f, 0.42f, 0.6f));
            yield return null;
            Put(new[] { "speaker" }, V(6.2f, 0, 11.4f), 180, V(0.6f, 1.1f, 0.5f), false);
            yield return null;
            var mix = Group("Mixing desk", V(8, 0, 6.5f));
            Station(mix, "work", "Mixing desk", V(8, 0, 5.4f), 0);
            yield return null;
            Sitter("producer", "Casual_Male", seed + 3, V(9.4f, 0, 5.6f), 0, Gesture.Kind.Type, P(9.4f, 0.9f, 6.3f));
            yield return null;
            Put(new[] { "loungeDesignSofa", "loungeSofa" }, V(3, 0, 3.2f), 0, V(2.2f, 0.8f, 0.9f));
            yield return null;
            var couch = Group("Couch", V(3, 0, 3.2f));
            Station(couch, "buy", "Couch", V(3, 0, 4.4f), 180);
            yield return null;
            for (int i = 0; i < 6; i++) Put(new[] { "goldRecord" }, V(17.98f, 1.35f + i / 3 * 0.95f, 3.2f + i % 3 * 0.9f), 270, V(0.72f, 0.85f, 0.05f), false);
            yield return null;
            BizBoss("Suit_Male", V(13.8f, 0, 7), 220, Gesture.Kind.Call);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator NewsRoomSteps(string name, string color, int seed)
        {
            Shell("carpet", "#1E2A50", null, "#2B2F38", color, name, color, 0.1f, false);
            yield return null;
            // The anchor desk under lights, cameras pointed at it.
            Put(new[] { "anchorDesk" }, V(9, 0, 9.6f), 180, V(4.2f, 0.85f, 1.1f));
            yield return null;
            Shapes.Box(root, P(9, 0.02f, 10.2f), V(6.4f, 0.04f, 3.2f), Look.Wood("#3A4A66", 2), "Riser");
            yield return null;
            Put(new[] { "videoWall" }, V(9, 1.0f, 11.98f), 180, V(7.0f, 2.3f, 0.08f), false);
            yield return null;
            Sitter("anchor1", "Suit_Female", seed, V(8.1f, 0, 10.2f), 180, Gesture.Kind.Talk);
            yield return null;
            Sitter("anchor2", "Suit_Male", seed + 1, V(9.9f, 0, 10.2f), 180, Gesture.Kind.Write, P(9.9f, 0.9f, 9.6f));
            yield return null;
            foreach (var x in new[] { 6.5f, 11.5f }) Put(new[] { "tvCamera" }, V(x, 0, 5.6f), 0, V(0.7f, 1.75f, 0.9f), false);
            yield return null;
            Stander("cameraop", "Casual_Bald", seed + 3, V(6.5f, 0, 4.7f), 0, Gesture.Kind.Point, P(6.5f, 1.5f, 5.4f));
            yield return null;
            var cam = Group("Camera 2", V(11.5f, 0, 5.6f));
            Station(cam, "work", "Studio floor", V(11.5f, 0, 4.6f), 0);
            yield return null;
            for (int i = 0; i < 3; i++) { Put(new[] { "desk" }, V(2.6f, 0, 3.5f + i * 2.2f), 270, V(1.4f, 0.78f, 0.8f)); Sitter("reporter" + i, i % 2 == 0 ? "Casual2_Male" : "Casual3_Female", seed + 5 + i, V(1.8f, 0, 3.5f + i * 2.2f), 90, Gesture.Kind.Type, P(2.3f, 0.82f, 3.5f + i * 2.2f)); Put(new[] { "chairDesk" }, V(1.8f, 0, 3.5f + i * 2.2f), 90, V(0.6f, 1.0f, 0.6f), false); }
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "computerScreen" }, V(2.75f, 0.78f, 3.5f + i * 2.2f), 270, V(0.5f, 0.42f, 0.18f), false);
            yield return null;
            Rug(V(14.5f, 0.012f, 3.4f), V(3.2f, 0.01f, 2.4f), "#3F5E54");
            yield return null;
            Put(new[] { "tableCoffee" }, V(16.6f, 0, 2.7f), 90, V(0.9f, 0.42f, 0.5f));
            yield return null;
            var sofa = Group("Green room", V(14.5f, 0, 3));
            Put(new[] { "loungeSofa" }, V(14.5f, 0, 2.6f), 0, V(2, 0.8f, 0.9f));
            yield return null;
            Station(sofa, "buy", "Green room", V(14.5f, 0, 3.8f), 180);
            yield return null;
            BizBoss("OldClassy_Female", V(13.4f, 0, 7.4f), 210, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator TapRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#7A5236", null, "#5A3E2B", color, name, color, 0.8f, false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "brewTank" }, V(4 + i * 2.6f, 0, 10.9f), 180, V(1.7f, 3.1f, 1.7f), false);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "barrel" }, V(17.3f, 0, 5.6f + i * 0.95f), 270, V(0.8f, 0.9f, 1.05f), false);
            yield return null;
            for (int i = 0; i < 2; i++) Put(new[] { "barrel" }, V(17.3f, 0.86f, 6.08f + i * 0.95f), 270, V(0.8f, 0.9f, 1.05f), false);
            yield return null;
            for (float x = 6; x <= 12; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 7.6f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Put(new[] { "tapRow" }, V(9.0f, 1.05f, 7.75f), 0, V(2.2f, 0.6f, 0.3f), false);
            yield return null;
            Put(new[] { "menuBoard" }, V(0.02f, 1.5f, 8.2f), 90, V(2.4f, 1.2f, 0.05f), false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "barrel" }, V(14.6f + i % 2 * 0.7f, 0, 1.3f + i / 2 * 0.8f), 90, V(0.62f, 0.7f, 0.65f), false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "stoolBar" }, V(6.5f + i * 1.6f, 0, 6.6f), 0, V(0.5f, 0.8f, 0.5f), false);
            yield return null;
            Sitter("drinker1", "Casual_Male", seed, V(6.5f, 0, 6.6f), 0, Gesture.Kind.Sip, P(6.5f, 1.2f, 7.3f), 0.75f);
            yield return null;
            Sitter("drinker2", "Casual3_Female", seed + 2, V(9.7f, 0, 6.6f), 0, Gesture.Kind.Sip, P(9.7f, 1.2f, 7.3f), 0.75f);
            yield return null;
            Stander("bartender", "Casual2_Male", seed + 4, V(8.6f, 0, 8.4f), 180, Gesture.Kind.Pour, P(8.6f, 1.2f, 7.6f));
            yield return null;
            var taps = Group("Taps", V(9, 0, 7.6f));
            Station(taps, "work", "The taps", V(10.6f, 0, 8.4f), 180);
            yield return null;
            for (int t = 0; t < 2; t++) { Put(new[] { "tableRound" }, V(4 + t * 8, 0, 3.4f), 0, V(1.2f, 0.75f, 1.2f)); Sitter("table" + t, t == 0 ? "Casual2_Female" : "Casual3_Male", seed + 6 + t, V(3.1f + t * 8, 0, 3.4f), 90, Gesture.Kind.Sip, P(3.6f + t * 8, 0.8f, 3.4f)); }
            yield return null;
            var bar = Group("Bar stools", V(11.3f, 0, 6.6f));
            Station(bar, "buy", "The bar", V(11.3f, 0, 5.6f), 0);
            yield return null;
            BizBoss("Casual_Bald", V(13.6f, 0, 9.2f), 200, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator GymRoomSteps(string name, string color, int seed)
        {
            Shell("tile", "#2B2F38", "#1B1B22", "#3A3F4C", color, name, color, 0.2f, false);
            yield return null;
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                float x = 3 + i * 2.2f;
                Put(new[] { "treadmill" }, V(x, 0, 10.8f), 180, V(0.9f, 1.5f, 1.9f));
                if (i % 2 == 0) Stander("runner" + i, i == 0 ? "Casual2_Female" : "Casual_Male", seed + i, V(x, 0.18f, 10.6f), 0, Gesture.Kind.Jacks);
            }
            yield return null;
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                float x = 3.5f + i * 4;
                Put(new[] { "benchPress" }, V(x, 0, 5.4f), 0, V(1.9f, 1.3f, 1.6f), false);
            }
            yield return null;
            Stander("lifter", "Casual_Bald", seed + 4, V(7.5f, 0, 4.4f), 0, Gesture.Kind.Pushup);
            yield return null;
            // Mats for the class.
            for (int i = 0; i < 6; i++) Put(new[] { "yogaMat" }, V(10.3f + i % 3 * 1.7f, 0.0f, 4.2f + i / 3 * 2.1f), 0, V(0.75f, 0, 1.8f), false);
            yield return null;
            Put(new[] { "dumbbells" }, V(0.4f, 0, 7.0f), 90, V(2.6f, 1.05f, 0.6f));
            yield return null;
            Put(new[] { "mirrorWall" }, V(17.98f, 0.35f, 4.4f), 270, V(5.2f, 2.3f, 0.03f), false);
            yield return null;
            Put(new[] { "punchBag" }, V(6.0f, 0, 8.0f), 180, V(0.42f, 4.2f, 0.42f), false);
            yield return null;
            Put(new[] { "waterCooler" }, V(11.9f, 0, 11.6f), 180, V(0.34f, 1.25f, 0.34f));
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "locker" }, V(12.5f + i * 0.45f, 0, 11.75f), 180, V(0.44f, 1.95f, 0.45f));
            yield return null;
            Stander("member1", "Casual3_Female", seed + 6, V(11, 0, 5), 180, Gesture.Kind.Jacks);
            yield return null;
            Stander("member2", "Casual2_Male", seed + 7, V(13, 0, 5), 180, Gesture.Kind.Jacks);
            yield return null;
            var mats = Group("Class mats", V(12, 0, 5.2f));
            var flat = mats.AddComponent<BoxCollider>(); flat.center = V(0, 0.05f, 0.05f); flat.size = V(4.4f, 0.1f, 4.1f);   // mats on the floor: tap anywhere on them
            Station(mats, "work", "Class mats", V(12, 0, 7.2f), 180);
            yield return null;
            var rack = Group("Free weights", V(3.5f, 0, 5.5f));
            Station(rack, "buy", "Free weights", V(3.5f, 0, 6.6f), 180);
            yield return null;
            BizBoss("Casual_Male", V(14.6f, 0, 8.2f), 220, Gesture.Kind.Arms);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator SpaRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#D8CFC0", null, "#EEF5F2", color, name, color, 0.75f, false);
            yield return null;
            for (int i = 0; i < 2; i++)
            {
                yield return null;
                float x = 4 + i * 4;
                Put(new[] { "massageTable" }, V(x, 0, 10.2f), 180, V(0.8f, 0.75f, 1.9f));
                Put(new[] { "wardCurtain" }, V(x + 1.9f, 0, 10.2f), 90, V(2.8f, 2.4f, 0.1f), false);
                Put(new[] { "candles" }, V(x - 0.2f, 0.9f, 11.7f), 0, V(0.4f, 0.2f, 0.18f), false); Put(new[] { "sideTableDrawers" }, V(x, 0, 11.65f), 180, V(1.0f, 0.9f, 0.45f));
                Rug(V(x, 0.012f, 10.2f), V(2.2f, 0.01f, 3), "#BFD8CF");
                Stander("therapist" + i, "Casual2_Female", seed + i, V(x + 0.8f, 0, 10.2f), 270, Gesture.Kind.Wipe, P(x, 0.85f, 10.2f));
            }
            yield return null;
            var tables = Group("Massage room", V(4, 0, 10.2f));
            Station(tables, "buy", "Massage room", V(5.8f, 0, 9), 270);
            yield return null;
            // Salon chairs and mirrors.
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                float x = 10.6f + i * 1.5f;   // clear of the owner's desk
                Put(new[] { "chairModernFrameCushion", "chair" }, V(x, 0, 10.4f), 180, V(0.7f, 1.0f, 0.7f), false);
                Put(new[] { "bathroomMirror" }, V(x, 1.4f, 11.85f), 180, V(0.8f, 1.0f, 0.06f), false);
                if (i < 2) { Sitter("client" + i, i == 0 ? "OldClassy_Female" : "Casual_Male", seed + 3 + i, V(x, 0, 10.4f), 180); Stander("stylist" + i, "Casual3_Female", seed + 5 + i, V(x + 0.7f, 0, 9.6f), 300, Gesture.Kind.Repair, P(x, 1.4f, 10.4f)); }
            }
            yield return null;
            var chair = Group("Salon chair", V(13.6f, 0, 10.4f));
            Station(chair, "work", "Salon chair", V(13.6f, 0, 9.4f), 0);
            yield return null;
            Put(new[] { "bookcaseOpen" }, V(17.65f, 0, 6.2f), 270, V(1.8f, 1.9f, 0.45f));
            yield return null;
            Put(new[] { "loungeSofa" }, V(4.6f, 0, 2.6f), 0, V(2.0f, 0.8f, 0.9f));
            yield return null;
            Put(new[] { "candles" }, V(13.2f, 1.02f, 4.6f), 0, V(0.4f, 0.2f, 0.18f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(6.4f, 0, 2.4f), 0, V(0.6f, 1.3f, 0.6f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(0.6f, 0, 6.0f), 0, V(0.7f, 1.4f, 0.7f), false);
            yield return null;
            BizBoss("Casual3_Female", V(13.8f, 0, 5.4f), 200, Gesture.Kind.Type, P(13.8f, 1.0f, 4.6f));
            yield return null;
            Put(new[] { "kitchenBar" }, V(13.8f, 0, 4.6f), 0, V(1.6f, 1.0f, 0.7f));
            yield return null;
            CeoDesk(color);
        }

        IEnumerator StorageRoomSteps(string name, string color, int seed)
        {
            Shell("tile", "#C9CED8", "#9AA3B2", "#E4E1DA", color, name, color, 0.3f, false);
            yield return null;
            for (int i = 0; i < 5; i++) { Put(new[] { "rollDoor" }, V(2.5f + i * 2.4f, 0, 11.98f), 180, V(2.1f, 2.6f, 0.1f), false); Town.Sign(P(2.5f + i * 2.4f, 2.8f, 11.8f), 180, "UNIT " + (101 + i), "#3A3F4C", 1.4f, 0.3f, root); }
            yield return null;
            for (float x = 12.5f; x <= 15.5f; x += 1.0f) Put(new[] { "kitchenBar" }, V(x, 0, 5), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Stander("clerk", "Worker_Female", seed, V(14, 0, 5.9f), 180, Gesture.Kind.Type, P(14, 1.1f, 5));
            yield return null;
            for (int i = 0; i < 6; i++) Put(new[] { "cardboardBoxClosed" }, V(3 + (i % 3) * 0.7f, (i / 3) * 0.5f, 7), i * 15, V(0.6f, 0.5f, 0.6f), false);
            yield return null;
            Put(new[] { "handTruck" }, V(6.2f, 0, 7.4f), 150, V(0.6f, 1.25f, 0.5f), false);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "rollDoor" }, V(17.98f, 0, 1.6f + i * 0.0f + i * 1.25f), 270, V(1.15f, 2.4f, 0.1f), false);
            yield return null;
            Put(new[] { "computerScreen" }, V(13.4f, 1.0f, 5.0f), 0, V(0.45f, 0.4f, 0.2f), false);
            yield return null;
            for (int i = 0; i < 5; i++) Put(new[] { "cardboardBoxClosed" }, V(8.4f + i % 3 * 0.62f, i / 3 * 0.45f, 6.6f), i * 11, V(0.55f, 0.45f, 0.5f), false);
            yield return null;
            var units = Group("Units", V(7.3f, 0, 11.8f));
            Station(units, "work", "Auction row", V(7.3f, 0, 10.4f), 0);
            yield return null;
            Stander("bidder1", "Casual_Bald", seed + 2, V(5.5f, 0, 9.8f), 0, Gesture.Kind.Point, P(5.5f, 1.4f, 11.6f));
            yield return null;
            Stander("bidder2", "Casual2_Male", seed + 3, V(9, 0, 9.6f), 20, Gesture.Kind.Arms);
            yield return null;
            var desk = Group("Rent a unit", V(14, 0, 5));
            Station(desk, "buy", "Front desk", V(14, 0, 3.9f), 0);
            yield return null;
            BizBoss("Casual3_Female", V(16.2f, 0, 7.6f), 230, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator ArenaSuiteSteps(string name, string color, int seed)
        {
            Shell("carpet", "#2B2F38", null, "#1B1B22", color, name, color, 0.4f, false);
            yield return null;
            // The court below the suite windows, with players warming up.
            var court = Look.Wood("#C8975A", 2);
            yield return null;
            Look.Ground(root, new Rect(O.x - 4, O.z + 14, W + 8, 15), -6f, court, "Court");
            yield return null;
            Shapes.Box(root, P(W / 2, -5.98f, 21.5f), V(0.12f, 0.01f, 15), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.2f), "Half line");
            foreach (var x in new[] { -3f, W + 3 })
            {
                yield return null;
                Shapes.Cylinder(root, P(x, -4, 21.5f), V(0.12f, 2, 0.12f), Pole, "Hoop pole");
                Shapes.Box(root, P(x + (x < 0 ? 0.6f : -0.6f), -2.6f, 21.5f), V(0.06f, 1.0f, 1.8f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.5f), "Backboard");
            }
            yield return null;
            for (int i = 0; i < 4; i++) Stander("player" + i, i % 2 == 0 ? "Casual_Male" : "Casual2_Male", seed + i, V(4 + i * 3, -6, 20 + (i % 2) * 3), i * 70, Gesture.Kind.Jacks);
            yield return null;
            // Sofas, a bar and the big screen.
            Put(new[] { "loungeSofaLong", "loungeSofa" }, V(9, 0, 9.4f), 180, V(4, 0.8f, 1.0f));
            yield return null;
            var seats = Group("Owner's seats", V(9, 0, 9.4f));
            Station(seats, "buy", "Owner's seats", V(9, 0, 8.2f), 0);
            yield return null;
            Put(new[] { "videoWall" }, V(0.02f, 1.2f, 8.4f), 90, V(3.0f, 1.7f, 0.08f), false);
            yield return null;
            Put(new[] { "trophyShelf" }, V(4.6f, 1.35f, 11.98f), 180, V(2.6f, 1.2f, 0.32f), false);
            yield return null;
            Put(new[] { "tapRow" }, V(5.7f, 1.0f, 4.35f), 0, V(1.4f, 0.55f, 0.3f), false);
            yield return null;
            Rug(V(9, 0.012f, 8.8f), V(5.4f, 0.01f, 2.8f), "#2A3044");
            yield return null;
            Put(new[] { "tableCoffeeGlass" }, V(9, 0, 7.6f), 0, V(1.6f, 0.4f, 0.7f), false);
            yield return null;
            for (float x = 4.7f; x < 8; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 4.2f), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Stander("waiter", "Suit_Female", seed + 6, V(6.2f, 0, 5.1f), 180, Gesture.Kind.Pour, P(6.2f, 1.1f, 4.2f));
            yield return null;
            var bar = Group("Suite bar", V(6.2f, 0, 4.2f));
            Station(bar, "work", "Suite bar", V(6.2f, 0, 3.1f), 0);
            yield return null;
            Sitter("guest1", "Suit_Male", seed + 7, V(7.6f, 0, 9.6f), 180, Gesture.Kind.Sip);
            yield return null;
            // The practice court inside the suite level: hardwood, a hoop and two players shooting around.
            Look.Ground(root, new Rect(O.x + 9.5f, O.z + 0.6f, 8.4f, 5.4f), 0.01f, court, "Practice court");
            yield return null;
            Shapes.Box(root, P(14.3f, 0.02f, 3.3f), V(0.08f, 0.01f, 5.4f), Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.2f), "Court line");
            Shapes.Cylinder(root, P(17.75f, 1.6f, 3.3f), V(0.1f, 1.6f, 0.1f), Pole, "Practice hoop pole");
            Shapes.Box(root, P(17.6f, 2.95f, 3.3f), V(0.4f, 0.06f, 0.06f), Pole, "Hoop arm");
            Shapes.Box(root, P(17.4f, 2.95f, 3.3f), V(0.04f, 0.8f, 1.3f), Shapes.Mat(Shapes.Hex("#EEF2F2"), 0.8f), "Practice backboard");
            Shapes.Box(root, P(17.375f, 2.85f, 3.3f), V(0.01f, 0.36f, 0.46f), Shapes.Mat(Shapes.Hex("#D9552B"), 0.3f), "Shooter's square");
            var rim = Shapes.Mat(Shapes.Hex("#E2611C"), 0.5f); var net = Shapes.Mat(Shapes.Hex("#F2F0E8"), 0.1f);
            for (int i = 0; i < 16; i++)
            {
                yield return null;
                float a = i * Mathf.PI / 8, b = (i + 1) * Mathf.PI / 8;
                Vector3 R(float t, float r, float y) => P(17.12f + Mathf.Cos(t) * r, y, 3.3f + Mathf.Sin(t) * r);
                Limb(R(a, 0.23f, 2.7f), R(b, 0.23f, 2.7f), 0.018f, rim); Limb(R(a, 0.23f, 2.69f), R(b, 0.15f, 2.42f), 0.006f, net); Limb(R(b, 0.23f, 2.69f), R(a, 0.15f, 2.42f), 0.006f, net);
            }
            yield return null;
            Stander("shooter1", "Casual_Male", seed + 20, V(15.2f, 0, 2.4f), 90, Gesture.Kind.Aim);
            yield return null;
            Stander("shooter2", "Casual2_Male", seed + 21, V(12.4f, 0, 4.2f), 90, Gesture.Kind.Jacks);
            yield return null;
            Shapes.Ball(root, P(16.4f, 1.1f, 2.6f), 0.24f, Shapes.Mat(Shapes.Hex("#E0702A"), 0.3f), "Ball");
            // Team banners on the walls.
            for (int i = 0; i < 3; i++) { float bz = 1.4f + i * 1.9f; Shapes.Box(root, P(W - 0.06f, 3.25f, bz), V(0.05f, 0.03f, 1.0f), Pole, "Banner rod"); Shapes.Box(root, P(W - 0.05f, 2.75f, bz), V(0.02f, 0.96f, 0.9f), Surf.Get("weave", i % 2 == 0 ? color : "#EDE8DC"), "Banner"); }
            yield return null;
            BizBoss("Suit_Male", V(13.8f, 0, 6.6f), 210, Gesture.Kind.Clipboard);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator ClubhouseRoomSteps(string name, string color, int seed)
        {
            Shell("wood", "#6E4B3A", null, "#F1EADB", color, name, color, 0.85f, false);
            yield return null;
            Put(new[] { "fireplace" }, V(0.5f, 0, 9.5f), 90, V(2.6f, 3.4f, 0.9f));
            yield return null;
            Rug(V(2.9f, 0.012f, 9.5f), V(2.6f, 0.01f, 3.4f), "#6B2F2A");
            yield return null;
            Put(new[] { "loungeChair" }, V(3.4f, 0, 8.6f), 270, V(0.9f, 0.9f, 0.9f));
            yield return null;
            Put(new[] { "loungeChair" }, V(3.4f, 0, 10.4f), 270, V(0.9f, 0.9f, 0.9f));
            yield return null;
            Sitter("member1", "OldClassy_Female", seed, V(3.4f, 0, 10.4f), 270, Gesture.Kind.Sip);
            yield return null;
            for (int t = 0; t < 3; t++)
            {
                yield return null;
                float x = 7 + t * 3;
                Put(new[] { "tableCloth", "table" }, V(x, 0, 4), 0, V(1.4f, 0.78f, 1.0f));
                if (t != 1) { Sitter("diner" + t, t == 0 ? "Suit_Male" : "OldClassy_Female", seed + 2 + t, V(x - 0.9f, 0, 4), 90, Gesture.Kind.Talk); Put(new[] { "chairCushion" }, V(x + 0.9f, 0, 4), 270, V(0.5f, 0.9f, 0.5f), false); }
            }
            yield return null;
            var dining = Group("Dining room", V(10, 0, 4));
            Station(dining, "buy", "Dining room", V(10, 0, 5.4f), 180);
            yield return null;
            for (float x = 9; x <= 13; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 9.4f), 0, V(1.0f, 1.05f, 0.7f));
            yield return null;
            Stander("bartender", "Suit_Male", seed + 6, V(11, 0, 10.3f), 180, Gesture.Kind.Pour, P(11, 1.2f, 9.4f));
            yield return null;
            var bar = Group("Members' bar", V(12.5f, 0, 9.4f));
            Station(bar, "work", "Members' bar", V(12.5f, 0, 10.3f), 180);
            yield return null;
            Put(new[] { "trophyShelf" }, V(7.0f, 1.3f, 11.98f), 180, V(3.0f, 1.2f, 0.32f), false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "golfBag" }, V(5.6f + i * 0.55f, 0, 11.5f), 180 + i * 12, V(0.4f, 1.25f, 0.4f), false);
            yield return null;
            Put(new[] { "tapRow" }, V(10.4f, 1.05f, 9.55f), 0, V(1.2f, 0.55f, 0.3f), false);
            yield return null;
            Put(new[] { "bookcaseOpen" }, V(11.4f, 0, 11.65f), 180, V(2.8f, 2.1f, 0.42f), false);
            yield return null;
            Rug(V(10, 0.012f, 4), V(9.0f, 0.01f, 3.0f), "#2F4A3A");
            yield return null;
            BizBoss("Suit_Male", V(15.0f, 0, 6.2f), 220, Gesture.Kind.Talk);
            yield return null;
            CeoDesk(color);
        }

        IEnumerator TrackHutSteps(string name, string color, int seed)
        {
            Shell("tile", "#1B1B22", "#F4F4F0", "#2B2F38", color, name, color, 0.3f, false);
            yield return null;
            Put(new[] { "helmetRack" }, V(5.0f, 1.55f, 11.98f), 180, V(6.2f, 0.6f, 0.36f), false);
            yield return null;
            for (int i = 0; i < 6; i++) Put(new[] { "debris-tire" }, V(12.0f + i % 2 * 0.62f, i / 2 * 0.24f, 11.4f), i * 30, V(0.58f, 0.24f, 0.58f), false);
            yield return null;
            Put(new[] { "toolChest" }, V(10.4f, 0, 11.55f), 180, V(1.2f, 1.2f, 0.55f));
            yield return null;
            Put(new[] { "floorJack" }, V(9.9f, 0, 9.3f), 250, V(0.4f, 0.24f, 0.9f), false);
            yield return null;
            for (int i = 0; i < 4; i++) Put(new[] { "locker" }, V(17.75f, 0, 2.2f + i * 0.5f), 270, V(0.48f, 1.9f, 0.42f));
            yield return null;
            Put(new[] { "trophyShelf" }, V(17.98f, 1.4f, 6.6f), 270, V(1.9f, 1.1f, 0.28f), false);
            yield return null;
            for (float x = 11; x <= 15; x += 1) Put(new[] { "kitchenBar" }, V(x, 0, 6), 0, V(1.0f, 1.0f, 0.7f));
            yield return null;
            Stander("marshal", "Casual_Male", seed, V(13, 0, 6.9f), 180, Gesture.Kind.Type, P(13, 1.1f, 6));
            yield return null;
            Put(new[] { "bench" }, V(4, 0, 4.4f), 0, V(2.4f, 0.5f, 0.5f));
            yield return null;
            Sitter("kid1", "Casual2_Female", seed + 2, V(3.4f, 0, 4.4f), 0, Gesture.Kind.Text);
            yield return null;
            Sitter("kid2", "Casual3_Male", seed + 3, V(4.6f, 0, 4.4f), 0);
            yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "goKart" }, V(8 - i * 2.35f, 0, 9.6f + i % 2 * 0.25f), 90, V(1.3f, 0.6f, 1.9f));
            yield return null;
            var kart = Group("Kart", V(8, 0, 9.6f));
            Station(kart, "work", "Pit kart", V(8, 0, 8.3f), 0);
            yield return null;
            var desk = Group("Ticket counter", V(13, 0, 6));
            Station(desk, "buy", "Ticket counter", V(12, 0, 4.9f), 0);
            yield return null;
            BizBoss("Casual_Bald", V(15.6f, 0, 8), 230, Gesture.Kind.Arms);
            yield return null;
            CeoDesk(color);
        }
    }
}
