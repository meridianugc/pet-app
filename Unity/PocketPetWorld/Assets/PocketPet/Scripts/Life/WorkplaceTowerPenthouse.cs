using UnityEngine;

namespace PocketPet
{
    /// The penthouse on top of The Vantage: one open room for living, cooking and eating, and a wing along the
    /// right side with the study, the bath, the dressing room and the bedroom.
    public partial class Workplace
    {
        static readonly Town.Decor PentDecor = Furnish("#6E4C32", "#3B3F42", "#B8924A", "#E4DDD0", "#CFC4B2", "#B8924A", false, 1);

        void Penthouse()
        {
            Town.Fit.Look = PentDecor; float H = Skin.H;
            var oak = Surf.Get("planks", "#A9835C"); var walnut = Surf.Get("timber", "#6E4C32"); var marble = Surf.Get("marble", "#E6E0D4"); var slate = Surf.Get("marble", "#34373B"); var cream = Look.Paint("#EAE3D6"); var sage = Look.Paint("#8C9A8C"); var trim = Look.Paint("#F6F1E6"); var brass = Shapes.Mat(Shapes.Hex("#B8924A"), 0.85f); var gap = Shapes.Mat(Shapes.Hex("#2A1D14"), 0.1f);
            FloorMat(oak);
            void Floor(float x, float z, float w, float d, Material m, string name) => Look.Ground(root, new Rect(O.x + x + 0.06f, O.z + z + 0.06f, w - 0.12f, d - 0.12f), 0.01f, m, name);
            GameObject Set(string name, float x, float y, float z, int facing, float w, float h, float d, bool block = false) => Put(new[] { name }, V(x, y, z), facing, V(w, h, d), block);
            void High(string name, float x, float y, float z, int facing, float w, float h, float d) => Skin.Tall.Add(Set(name, x, y, z, facing, w, h, d));
            void Art(float x, float y, float z, int facing, float w, float h, int seed) => Skin.Tall.Add(Town.Fit.Picture(root, P(x, y, z), facing, w, h, seed, "#3A2A1E"));

            // ---- The walls of the wing ----
            Partition(19.94f, 5, 20.06f, 18, cream, trim, 6.5f, 13.5f); Partition(20, 4.94f, 28, 5.06f, cream, trim); Partition(20, 7.94f, 28, 8.06f, cream, trim, 22.5f); Partition(20, 10.94f, 28, 11.06f, sage, trim, 21.5f);
            foreach (var r in new[] { new Rect(20, 0, 8, 5), new Rect(20, 5, 8, 3), new Rect(20, 8, 8, 3), new Rect(20, 11, 8, 7), new Rect(0, 0, 20, 18) }) rooms.Add(new Rect(O.x + r.x, O.z + r.y, r.width, r.height));
            foreach (var (a, b) in new[] { (0.05f, 2f), (3f, 4.94f) }) { Glass(V(20, 1.3f, (a + b) / 2), V(0.05f, 2.6f, b - a)); WallOff(19.95f, a, 20.05f, b); }
            UpperWall(P(20, (2.6f + H) / 2, 2.5f), V(0.12f, H - 2.6f, 5), walnut);

            // ---- Foyer. The corner left of the elevator (x 8 to 11.9, z 14 to 18) stays clear for the home's own stairs, bookcase and mail ----
            Rug(V(14, 0.012f, 13.9f), V(2.8f, 0.01f, 4.6f), "#8A7B66"); Set("cabinetTelevision", 19.68f, 0, 11.95f, 270, 1.0f, 0.78f, 0.38f, true); Set("bouquet", 19.68f, 0.78f, 11.95f, 270, 0.36f, 0.5f, 0.36f);
            Art(19.93f, 1.75f, 15.7f, 90, 1.5f, 1.05f, 3); Set("bench", 19.6f, 0, 15.4f, 270, 1.4f, 0.46f, 0.42f, true); Set("sculpture", 14.2f, 0, 8.7f, 0, 1.0f, 1.8f, 1.0f, true);

            // ---- Living room: the sofa faces a slate wall with the fire and the TV; the city is on the left ----
            lowWalls.Box(slate, P(12.75f, 0.55f, 4), V(0.42f, 1.1f, 4.6f)); UpperWall(P(12.75f, (1.09f + H) / 2, 4), V(0.42f, H - 1.09f, 4.6f), slate); BlockRect(12.1f, 1.75f, 12.95f, 6.3f);
            Set("fireplace", 12.32f, 0, 4, 270, 1.9f, 1.02f, 0.46f); High("televisionModern", 12.49f, 1.3f, 4, 270, 1.95f, 1.1f, 0.09f);
            foreach (float z in new[] { 2.45f, 5.55f }) Set("bookcaseOpenLow", 12.36f, 0, z, 270, 1.1f, 0.88f, 0.36f); Set("trophy", 12.36f, 0.88f, 2.6f, 270, 0.2f, 0.34f, 0.2f); Set("pottedPlant", 12.36f, 0.88f, 5.4f, 270, 0.3f, 0.5f, 0.3f);
            foreach (float z in new[] { 1.35f, 6.65f }) Set("speaker", 12.3f, 0, z, 270, 0.4f, 1.15f, 0.38f, true);
            Spot("radio", "Sound system", V(12.3f, 0, 6.65f), V(0.6f, 1.2f, 0.6f), V(11.4f, 0, 7.4f), 135);
            Rug(V(9.2f, 0.012f, 4), V(4.6f, 0.01f, 4.2f), "#DDD3C2"); Set("loungeSofaLong", 7.2f, 0, 4, 90, 3.3f, 0.85f, 1.05f, true); Set("tableCoffee", 9.3f, 0, 4, 90, 1.5f, 0.38f, 0.8f, true); Set("candles", 9.3f, 0.38f, 4.4f, 90, 0.36f, 0.14f, 0.24f); Set("bowls", 9.3f, 0.38f, 3.6f, 90, 0.26f, 0.1f, 0.26f);
            foreach (float z in new[] { 1.95f, 6.05f }) Set("sideTable", 7.1f, 0, z, 90, 0.45f, 0.5f, 0.45f, true); Set("lampSquareTable", 7.1f, 0.5f, 1.95f, 90, 0.3f, 0.5f, 0.3f); Set("lampSquareTable", 7.1f, 0.5f, 6.05f, 90, 0.3f, 0.5f, 0.3f);
            var tv = Spot("ptv", "Living room", V(7.2f, 0, 4), V(1.05f, 0.9f, 3.3f), V(8.4f, 0, 6.5f), 225); tv.Seat = P(7.25f, 0, 4); tv.SeatYaw = 90; tv.SeatHeight = 0.45f;
            Set("loungeDesignChair", 9.6f, 0, 6.6f, 190, 0.88f, 0.9f, 0.88f, true); var arm = Spot("armchair", "Armchair", V(9.6f, 0, 6.6f), V(0.9f, 0.9f, 0.9f), V(10.6f, 0, 6.6f), 270); arm.Seat = P(9.6f, 0, 6.6f); arm.SeatYaw = 190; arm.SeatHeight = 0.42f;
            Set("loungeDesignChair", 10.3f, 0, 1.6f, 340, 0.88f, 0.9f, 0.88f, true); Set("lampRoundFloor", 5.9f, 0, 6.7f, 0, 0.45f, 1.7f, 0.45f, true);
            // The back of the slate wall faces the piano.
            Art(12.98f, 1.75f, 4, 270, 1.9f, 1.25f, 1); Set("grandPiano", 16.5f, 0, 4.6f, 215, 1.6f, 1.05f, 2.0f, true); Rug(V(16.6f, 0.012f, 4.6f), V(3.6f, 0.01f, 3.4f), "#6B6257");
            Set("yogaMat", 3.4f, 0, 8.6f, 90, 0.8f, 0, 1.8f); Spot("mat", "Workout mat", V(3.4f, 0, 8.6f), V(1.8f, 0.2f, 0.8f), V(3.4f, 0, 8.6f), 270); Set("kettlebells", 0.45f, 0, 8.4f, 90, 1.2f, 0.8f, 0.45f, true); Set("loungeChairRelax", 2.6f, 0, 4.6f, 250, 0.8f, 0.85f, 1.6f, true);

            // ---- Dining, under a canopy of timber slats ----
            Rug(V(8.4f, 0.012f, 10.2f), V(4.6f, 0.01f, 3.2f), "#A59478"); Set("table", 8.4f, 0, 10.2f, 0, 2.9f, 0.75f, 1.1f, true); Set("bouquet", 8.4f, 0.75f, 10.2f, 0, 0.42f, 0.52f, 0.42f);
            for (int i = 0; i < 3; i++) foreach (int e in new[] { -1, 1 }) { Set("chairCushion", 7.45f + i * 0.95f, 0, 10.2f + e * 0.86f, e < 0 ? 0 : 180, 0.5f, 0.92f, 0.52f); Set("plateStack", 7.45f + i * 0.95f, 0.752f, 10.2f + e * 0.34f, 0, 0.26f, 0.05f, 0.26f); }
            Skin.Tall.Add(Put(new[] { "chandelier" }, V(8.4f, 2.15f, 10.2f), 0, V(1.4f, H - 2.15f, 1.4f), false));
            var c = new Kit { Chart = true }; for (float x = 6.5f; x < 10.4f; x += 0.22f) c.Box(walnut, P(x, H - 0.1f, 10.2f), V(0.05f, 0.14f, 3.0f), 0, 0.5f, true, true); Skin.Tall.Add(c.Build(root, "Timber canopy", false, true));

            // ---- Kitchen: a walnut wall with the range, and an island with a waterfall top ----
            tallWalls.Box(walnut, P(3.95f, H / 2, 17.94f), V(7.8f, H, 0.08f)); tallWalls.Box(marble, P(3.3f, 1.27f, 17.89f), V(4.0f, 0.7f, 0.02f)); const float back = 17.56f;
            float at = 0.1f; void Unit(string name, float w, float h, float d) { Set(name, at + w / 2, 0, 17.88f - d / 2, 180, w, h, d); at += w; }
            Unit("kitchenFridgeLarge", 1.15f, 2.1f, 0.74f); Unit("kitchenCabinet", 1.0f, 0.92f, 0.64f); Unit("kitchenStove", 1.0f, 0.92f, 0.66f); Unit("kitchenCabinetDrawer", 1.0f, 0.92f, 0.64f); Unit("kitchenCabinet", 1.0f, 0.92f, 0.64f); Unit("bookcaseClosedDoors", 1.25f, 2.1f, 0.62f); Unit("bookcaseClosedDoors", 1.25f, 2.1f, 0.62f); BlockRect(0.1f, 17.05f, 7.7f, 17.95f);
            High("wallCabinet", 1.75f, 1.62f, 17.72f, 180, 0.98f, 0.8f, 0.34f); High("wallCabinet", 4.25f, 1.62f, 17.72f, 180, 1.98f, 0.8f, 0.34f); High("hoodLarge", 2.75f, 1.62f, 17.6f, 180, 1.0f, 0.9f, 0.56f);
            Set("kitchenCoffeeMachine", 1.75f, 0.92f, back, 180, 0.34f, 0.38f, 0.28f); Set("knifeStrip", 3.7f, 1.2f, 17.86f, 180, 0.5f, 0.3f, 0.04f); Set("toaster", 3.7f, 0.92f, back, 180, 0.3f, 0.2f, 0.2f); Set("plateStack", 4.7f, 0.92f, back, 180, 0.28f, 0.2f, 0.28f);
            foreach (var (name, x, w) in new[] { ("kitchenCabinetDrawer", 2.6f, 1.0f), ("kitchenSink", 3.6f, 1.0f), ("kitchenCabinet", 4.6f, 1.0f), ("kitchenCabinet", 5.45f, 0.7f) }) Set(name, x, 0, 13.66f, 0, w, 0.92f, 0.62f);
            var isl = new Kit { Chart = true }; isl.Box(marble, P(3.95f, 0.895f, 13.12f), V(3.86f, 0.06f, 0.52f)); foreach (int e in new[] { -1, 1 }) isl.Box(marble, P(3.95f + e * 1.9f, 0.462f, 13.42f), V(0.06f, 0.924f, 1.12f)); isl.Box(gap, P(3.95f, 0.45f, 13.335f), V(3.7f, 0.83f, 0.02f)); for (float x = 2.12f; x < 5.8f; x += 0.075f) isl.Box(walnut, P(x, 0.45f, 13.315f), V(0.045f, 0.83f, 0.035f)); isl.Build(root, "Island", true, true); BlockRect(2.05f, 13.05f, 5.85f, 13.95f);
            for (int i = 0; i < 4; i++) Set("stoolBar", 2.65f + i * 0.87f, 0, 12.66f, 0, 0.42f, 0.68f, 0.42f); Set("bowls", 5.2f, 0.925f, 13.15f, 0, 0.3f, 0.12f, 0.3f); Set("chopBoard", 2.6f, 0.92f, 13.65f, 0, 0.42f, 0.08f, 0.28f);
            var pend = new Kit { Chart = true }; var bulb = Shapes.Glow(Shapes.Hex("#FFE4B8")); for (int i = 0; i < 3; i++) { float x = 2.75f + i * 1.2f; pend.Tube(gap, P(x, 2.2f, 13.3f), P(x, H, 13.3f), 0.006f, 6); pend.Cyl(brass, P(x, 1.96f, 13.3f), 0.15f, 0.2f, 26, false, 0.5f, 0.045f); pend.Cyl(brass, P(x, 2.16f, 13.3f), 0.045f, 0.06f, 16, true); pend.Cyl(bulb, P(x, 1.975f, 13.3f), 0.055f, 0.08f, 16, true); pend.Cyl(brass, P(x, H - 0.03f, 13.3f), 0.06f, 0.03f, 18, true); } Skin.Tall.Add(pend.Build(root, "Pendants", false, true));
            Spot("pkitchen", "Kitchen", V(4, 0, 13.5f), V(3.8f, 1.2f, 1.0f), V(3.6f, 0, 14.7f), 180, V(3.6f, 1.0f, 13.9f));
            // A drinks cabinet between the two doors of the wing.
            Set("backBar", 19.68f, 0, 10.0f, 270, 2.6f, 2.1f, 0.5f, true); Set("bottleService", 19.6f, 1.0f, 9.2f, 270, 0.3f, 0.34f, 0.3f);

            // ---- Study, in the corner of the glass ----
            Floor(20, 0, 8, 5, Surf.Get("planks", "#6B4A33"), "Study floor"); Rug(V(23.7f, 0.014f, 2.5f), V(3.6f, 0.01f, 2.8f), "#6E3B34"); var desk = V(23.5f, 0, 2.5f);
            Set("desk", desk.x, 0, desk.z, 90, 1.7f, 0.76f, 0.85f, true); Set("chairDesk", desk.x + 0.85f, 0, desk.z, 270, 0.62f, 1.05f, 0.62f); Set("laptop", desk.x - 0.05f, 0.76f, desk.z, 90, 0.36f, 0.25f, 0.28f); Set("lampSquareTable", desk.x - 0.1f, 0.76f, desk.z - 0.62f, 90, 0.24f, 0.42f, 0.24f);
            var pd = Spot("pdesk", "Your desk", desk, V(0.85f, 1.0f, 1.7f), desk + V(1.0f, 0, 0), 270, desk + V(0.1f, 0.85f, 0)); pd.Seat = P(desk.x + 0.85f, 0, desk.z); pd.SeatYaw = 270; pd.SeatHeight = 0.48f;
            for (int i = 0; i < 4; i++) Set("bookcaseOpen", 20.9f + i * 1.45f, 0, 4.75f, 180, 1.43f, 2.25f, 0.36f, true); Set("easel", 27.2f, 0, 4.4f, 200, 0.8f, 1.7f, 0.7f, true); Set("loungeChair", 21.0f, 0, 1.0f, 30, 0.82f, 0.85f, 0.82f, true);

            // ---- Bath: marble all round, the tub against the window ----
            Floor(20, 5, 8, 3, Surf.Get("tile", "#D9D5CC", 1.2f), "Bath floor"); foreach (var (x, z, w, d) in new[] { (24f, 5.07f, 7.9f, 0.016f), (25.6f, 7.93f, 4.9f, 0.016f), (20.07f, 5.5f, 0.016f, 0.9f), (20.07f, 7.5f, 0.016f, 0.9f), (21f, 7.93f, 1.8f, 0.016f) }) tallWalls.Box(marble, P(x, H / 2, z), V(w, H, d));
            Set("bathtub", 27.42f, 0, 6.05f, 270, 1.85f, 0.62f, 0.88f); BlockRect(27.05f, 5.1f, 27.9f, 6.95f); var tub = Spot("tub", "Bathtub", V(27.42f, 0, 6.05f), V(0.88f, 0.7f, 1.85f), V(26.4f, 0, 5.6f), 90); tub.Seat = P(27.4f, 0, 5.75f); tub.SeatYaw = 0; tub.SeatHeight = 0.2f;
            Set("shower", 25.4f, 0, 7.27f, 180, 1.6f, 2.4f, 1.25f); BlockRect(24.65f, 7.05f, 26.15f, 7.95f); Spot("shower", "Glass shower", V(25.4f, 0, 7.3f), V(1.6f, 2.1f, 1.2f), V(25.4f, 0, 6.2f), 0);
            Set("toilet", 21.0f, 0, 5.45f, 0, 0.42f, 0.78f, 0.68f, true); var loo = Spot("toilet", "Toilet", V(21.0f, 0, 5.45f), V(0.6f, 0.9f, 0.8f), V(21.4f, 0, 6.4f), 200); loo.Seat = P(21.0f, 0, 5.5f); loo.SeatYaw = 0; loo.SeatHeight = 0.42f;
            foreach (float x in new[] { 23.1f, 24.3f }) { Set("bathroomSink", x, 0, 5.36f, 0, 1.15f, 0.9f, 0.52f, true); High("bathroomMirror", x, 1.2f, 5.1f, 0, 0.9f, 1.0f, 0.05f); } Spot("bsink", "Sink and mirror", V(23.7f, 0, 5.36f), V(2.3f, 1.2f, 0.6f), V(23.6f, 0, 6.4f), 180);
            High("towelRail", 23.8f, 0.75f, 7.9f, 180, 0.6f, 1.0f, 0.12f); Rug(V(23.7f, 0.018f, 6.3f), V(1.6f, 0.01f, 0.7f), "#EDE7DA"); Set("palmPot", 21.0f, 0, 7.5f, 0, 0.8f, 1.7f, 0.8f, true);

            // ---- Dressing room, with the safe ----
            Floor(20, 8, 8, 3, Look.Carpet("#B5A892"), "Dressing floor"); for (int i = 0; i < 2; i++) Set("bookcaseClosedDoors", 24.0f + i * 1.25f, 0, 8.38f, 0, 1.24f, 2.3f, 0.6f, true); Set("clothesRail", 23.6f, 0, 10.6f, 180, 1.8f, 1.75f, 0.5f, true); Set("shoeWall", 25.4f, 0, 10.75f, 180, 1.6f, 2.0f, 0.36f, true); High("mirrorWall", 20.1f, 0.05f, 9.5f, 90, 1.3f, 2.1f, 0.05f); Set("bench", 25.0f, 0, 9.5f, 0, 1.2f, 0.46f, 0.45f, false);
            SafeBox(V(27.5f, 0, 8.5f), 270); Spot("psafe", "Closet safe", V(27.5f, 0, 8.5f), V(0.7f, 1.1f, 0.8f), V(26.5f, 0, 8.6f), 90, V(27.2f, 0.7f, 8.5f));

            // ---- Bedroom ----
            Floor(20, 11, 8, 7, Look.Carpet("#CFC4B0"), "Bedroom floor"); Rug(V(24.2f, 0.014f, 15.2f), V(3.8f, 0.01f, 2.8f), "#E6DDCB");
            var bed = Set("bedDouble", 24.2f, 0, 16.6f, 180, 2.0f, 1.15f, 2.3f, true); var bt = MakeThing(bed, "pbed", "Your bed", V(22.6f, 0, 15.8f), 90); bt.Seat = P(24.2f, 0, 16.6f); bt.SeatYaw = 180; bt.SeatHeight = 0.55f;
            foreach (int e in new[] { -1, 1 }) { Set("sideTableDrawers", 24.2f + e * 1.35f, 0, 17.45f, 180, 0.5f, 0.52f, 0.44f, true); Set("lampRoundTable", 24.2f + e * 1.35f, 0.52f, 17.45f, 180, 0.3f, 0.48f, 0.3f); High("drape", 24.2f + e * 3.4f, 0, 17.72f, 180, 0.95f, H - 0.3f, 0.18f); High("drape", 24.2f + e * 2.0f, 0, 17.72f, 180, 0.6f, H - 0.3f, 0.18f); }
            Set("bench", 24.2f, 0, 15.0f, 180, 1.5f, 0.46f, 0.45f); Set("cabinetTelevision", 24.6f, 0, 11.36f, 0, 2.0f, 0.5f, 0.42f, true); High("televisionModern", 24.6f, 1.0f, 11.12f, 0, 1.6f, 0.92f, 0.08f); Set("loungeDesignChair", 27.0f, 0, 12.4f, 300, 0.85f, 0.9f, 0.85f, true); Set("lampSquareFloor", 27.4f, 0, 11.5f, 0, 0.42f, 1.65f, 0.42f, true); Set("bookcaseOpenLow", 27.7f, 0, 14.4f, 270, 1.6f, 0.88f, 0.36f, true); Set("bouquet", 27.7f, 0.88f, 14.4f, 270, 0.34f, 0.46f, 0.34f);
            Art(20.07f, 1.75f, 15.6f, 270, 1.5f, 1.0f, 2); Art(22.95f, 1.75f, 11.07f, 180, 0.7f, 0.9f, 5);

            // ---- Curtains, and light along the slate wall ----
            foreach (float x in new[] { 0.55f, 7.0f, 9.8f, 15.4f, 18.2f, 20.6f, 27.4f }) High("drape", x, 0, 0.28f, 0, 0.8f, H - 0.35f, 0.18f); foreach (float z in new[] { 1.6f, 11.4f }) High("drape", 0.28f, 0, z, 90, 0.8f, H - 0.35f, 0.18f);
        }

        /// What fills the corners of the penthouse; everything else has its own place.
        void DressPenthouse()
        {
            foreach (var x in new[] { 5.6f, 11.2f, 16.8f }) Fill("planterBox", x, 0.45f, 0, V(1.7f, 0.95f, 0.42f)); foreach (var (x, z) in new[] { (0.8f, 0.8f), (18.9f, 7.8f), (0.8f, 12.2f), (20.8f, 17.2f) }) Fill("palmPot", x, z, 0, V(1.1f, 2.3f, 1.1f));
        }
    }
}
