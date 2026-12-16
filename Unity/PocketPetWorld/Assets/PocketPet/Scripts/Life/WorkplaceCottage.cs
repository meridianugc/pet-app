using UnityEngine;

namespace PocketPet
{
    /// Inside Cedar Cottage: warm wood floors, a stone fireplace with a reading nook, a farmhouse
    /// kitchen with a proper espresso machine and a baking oven, a farm table for two; along the
    /// back a quilted bedroom with a vanity, a bath with a clawfoot tub, and a sunny craft corner
    /// (easel, yoga mat, journal desk) full of plants.
    public partial class Workplace
    {
        public static readonly Vector3 CottageSofa = new Vector3(3.5f, 0, 1.35f), CottageTable = new Vector3(16f, 0, 3.6f), CottageBed = new Vector3(3.5f, 0, 10.8f);

        void CottageInside()
        {
            Shell("wood", "#B98A5E", "#A57A50", "#F3EDE2", "#6B8E6B", null, "#E98BB0", 1f, false);
            Exit.Title = "Front door";
            var plaster = Look.Paint("#F3EDE2");
            var beam = Look.Wood("#7A5A3C", 1);
            var stone = Shapes.Mat(Shapes.Hex("#9A948C"), 0.1f);
            Color sage = Shapes.Hex("#9DB59A"), cream = Shapes.Hex("#EFE6D6"), rose = Shapes.Hex("#E7A9B9"), oak = Shapes.Hex("#B58A5E");

            Look.Ground(root, new Rect(O.x, O.z + 7, 7, 5), 0.004f, Look.Carpet("#E6D3C3"), "Bedroom rug floor");
            Look.Ground(root, new Rect(O.x + 7, O.z + 7, 4, 5), 0.004f, Look.Tile("#F4F1EC", "#D7CFC4", 2.5f), "Bath tile");
            Look.Ground(root, new Rect(O.x + 8.4f, O.z + 4.6f, 5.6f, 2.4f), 0.004f, Look.Tile("#E9E2D6", "#BFB4A4", 1.2f), "Kitchen tile");

            // Low walls in front of the back rooms, partitions between them.
            WallX(7, 0, 18, 5, 8, 13, 15);
            WallZ(7, 7, 12); WallZ(11, 7, 12);
            foreach (var (x0, x1) in new[] { (0f, 5f), (6f, 8f), (9f, 13f), (14f, 15f), (16f, 18f) })
                Shapes.Box(root, P((x0 + x1) / 2, 0.55f, 7f), V(x1 - x0, 1.1f, 0.12f), plaster, "Low wall");
            foreach (var x in new[] { 7f, 11f })
                Shapes.Box(root, P(x, 1.3f, 9.5f), V(0.12f, 2.6f, 5f), plaster, "Partition");
            // Exposed ceiling beams.
            for (float x = 1.5f; x < 18; x += 3) Shapes.Box(root, P(x, 2.85f, 6), V(0.2f, 0.22f, 12), beam, "Beam");

            // ----- Living room: fireplace, sofa, reading nook -----
            Rug(V(3.5f, 0.012f, 3.4f), V(4.0f, 0.01f, 3.0f), "#D9C2A8");
            var fire = Group("Fireplace", V(3.5f, 0, 6.6f));
            Shapes.Box(fire.transform, P(3.5f, 1.3f, 6.7f), V(2.4f, 2.6f, 0.6f), stone, "Hearth stones");
            Shapes.Box(fire.transform, P(3.5f, 0.55f, 6.38f), V(1.2f, 0.9f, 0.1f), Shapes.Mat(Shapes.Hex("#1C1512"), 0.2f), "Firebox");
            Shapes.Box(fire.transform, P(3.5f, 1.4f, 6.32f), V(2.6f, 0.12f, 0.32f), beam, "Mantel");
            var flame = Shapes.Ball(fire.transform, P(3.5f, 0.35f, 6.34f), 0.45f, Shapes.Glow(Shapes.Hex("#FF9A3C")), "Fire glow");
            flame.transform.localScale = new Vector3(0.7f, 0.4f, 0.2f);
            var fl = new GameObject("Fire light").AddComponent<Light>();
            fl.transform.SetParent(fire.transform, false); fl.transform.position = P(3.5f, 0.7f, 5.6f);
            fl.type = LightType.Point; fl.range = 6; fl.intensity = 1.6f; fl.color = Shapes.Hex("#FFA552");
            Put(new[] { "pottedPlant" }, V(2.5f, 1.46f, 6.65f), 0, V(0.25f, 0.35f, 0.25f), false);
            Put(new[] { "lampRoundTable", "lampSquareTable" }, V(4.6f, 1.46f, 6.65f), 0, V(0.25f, 0.4f, 0.25f), false);
            var tFire = MakeThing(fire, "fireplace", "Fireplace", V(3.5f, 0, 5.4f), 0);
            tFire.Add(new Act { Name = "Light a cozy fire", Minutes = 20, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, 4f) }, Anim = "pickup", Line = "Hygge time.", Done = "Crackling and warm." });
            tFire.Add(new Act { Name = "Roast marshmallows", Minutes = 20, Main = Need.Hunger, Gain = 40, Also = new[] { (Need.Fun, 25f) }, Anim = "pickup", Line = "Golden, not burnt." });

            var couch = Put(new[] { "loungeSofaLong", "loungeSofa" }, CottageSofa, 0, V(2.6f, 0.95f, 0.95f));
            Tint(couch, sage);
            var tSofa = MakeThing(couch, "sofa", "Sofa", V(3.5f, 0, 2.4f), 180);
            tSofa.Seat = P(3.5f, 0, 1.42f); tSofa.SeatYaw = 0; tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Watch a cozy show", Minutes = 60, Main = Need.Fun, Gain = 26, Pose = Pose.Sit, Line = "One more episode." });
            tSofa.Add(new Act { Name = "Knit a scarf", Minutes = 60, Main = Need.Fun, Gain = 18, Trains = Skill.Creativity, Xp = 40, Pose = Pose.Sit, Line = "Knit one, purl two.", Done = "It's coming along nicely." });
            tSofa.Add(new Act { Name = "Nap under a blanket", Minutes = 90, Main = Need.Energy, Gain = 18, Pose = Pose.Sit, Asleep = true });
            Shapes.Box(root, P(2.6f, 0.75f, 1.2f), V(0.5f, 0.15f, 0.45f), Shapes.Mat(rose, 0.1f), "Throw pillow");
            Shapes.Box(root, P(4.4f, 0.75f, 1.2f), V(0.5f, 0.15f, 0.45f), Shapes.Mat(cream, 0.1f), "Throw pillow");
            Put(new[] { "tableCoffee" }, V(3.5f, 0, 3.0f), 0, V(1.2f, 0.42f, 0.6f));
            var tv = Put(new[] { "cabinetTelevision" }, V(6.3f, 0, 3.4f), 270, V(1.4f, 0.5f, 0.45f));
            Catalog.Spawn(tv.transform, new[] { "televisionModern" }, V(0, 0.5f, 0), 0, V(1.2f, 0.75f, 0.2f), true, "TV").transform.localRotation = Quaternion.identity;
            var tTv = MakeThing(tv, "tv", "TV", V(3.5f, 0, 2.4f), 0);
            tTv.Seat = tSofa.Seat; tTv.SeatYaw = 0; tTv.SeatHeight = 0.45f;
            tTv.Add(new Act { Name = "Watch a romcom", Minutes = 120, Main = Need.Fun, Gain = 26, Pose = Pose.Sit, Line = "I love this part." });
            // Reading nook: armchair by the window with a stack of books and a floor lamp.
            var chair = Put(new[] { "loungeDesignChair", "loungeChair" }, V(0.9f, 0, 4.6f), 90, V(0.95f, 0.9f, 0.95f));
            Tint(chair, rose);
            var tChair = MakeThing(chair, "nook", "Reading nook", V(1.9f, 0, 4.6f), 270);
            tChair.Seat = P(0.9f, 0, 4.6f); tChair.SeatYaw = 90; tChair.SeatHeight = 0.42f;
            tChair.Add(new Act { Name = "Curl up with a novel", Minutes = 60, Main = Need.Fun, Gain = 20, Trains = Skill.Creativity, Xp = 30, Prop = "book", Pose = Pose.Sit, Line = "Just one more chapter." });
            tChair.Add(new Act { Name = "Sip tea and read", Minutes = 45, Main = Need.Fun, Gain = 18, Also = new[] { (Need.Energy, 6f) }, Prop = "mug", Pose = Pose.Sit, Line = "Chamomile and a good book." });
            Put(new[] { "lampRoundFloor", "lampSquareFloor" }, V(0.5f, 0, 5.6f), 0, V(0.4f, 1.6f, 0.4f));
            Put(new[] { "bookcaseOpenLow", "bookcaseOpen" }, V(0.35f, 0, 2.6f), 90, V(1.4f, 1.1f, 0.4f));
            // Record player.
            var rec = Put(new[] { "sideTableDrawers", "sideTable" }, V(6.4f, 0, 0.6f), 0, V(0.6f, 0.6f, 0.5f));
            Shapes.Box(root, P(6.4f, 0.66f, 0.6f), V(0.45f, 0.08f, 0.38f), Shapes.Mat(Shapes.Hex("#7A5A3C"), 0.6f), "Record player");
            Shapes.Cylinder(root, P(6.4f, 0.71f, 0.6f), V(0.3f, 0.01f, 0.3f), Shapes.Mat(Shapes.Hex("#111111"), 0.9f), "Record");
            var tRec = MakeThing(rec, "records", "Record player", V(6.4f, 0, 1.5f), 180);
            tRec.Add(new Act { Name = "Dance in the kitchen", Minutes = 30, Main = Need.Fun, Gain = 36, Also = new[] { (Need.Energy, -4f) }, Trains = Skill.Fitness, Xp = 15, Anim = "victory", Line = "This song!" });
            tRec.Add(new Act { Name = "Play some vinyl", Minutes = 45, Main = Need.Fun, Gain = 24, Line = "Crackly and perfect." });

            // ----- Kitchen: farmhouse sink, stove and oven, espresso machine -----
            var fridge = Put(new[] { "kitchenFridge", "kitchenFridgeLarge" }, V(9.0f, 0, 6.5f), 180, V(0.85f, 1.9f, 0.72f));
            Tint(fridge, Shapes.Hex("#CFE0D0"));
            var tFridge = MakeThing(fridge, "fridge", "Fridge", V(9.0f, 0, 5.4f), 0);
            tFridge.Add(new Act { Name = "Grab a snack", Minutes = 15, Main = Need.Hunger, Gain = 90, Prop = "apple", Anim = "pickup", Loop = false, Line = "Just a little something." });
            tFridge.Add(new Act { Name = "Cook dinner", Minutes = 45, Cost = 12, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", ThenThing = "stove", ThenAct = "Cook at the stove" });
            tFridge.Add(new Act { Name = "Make a garden salad", Minutes = 20, Cost = 4, Main = Need.Hunger, Gain = 140, Trains = Skill.Cooking, Xp = 25, Prop = "plate", Anim = "pickup", Line = "Fresh from the beds." });
            var stove = Put(new[] { "kitchenStove" }, V(10.0f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            var tStove = MakeThing(stove, "stove", "Stove and oven", V(10.0f, 0, 5.5f), 0);
            tStove.Add(new Act { Name = "Cook at the stove", Hidden = true, Minutes = 40, Trains = Skill.Cooking, Xp = 60, Prop = "pan", Line = "Smells amazing.", Sound = "impactPlate_light_000", ThenThing = "table", ThenAct = "Eat dinner" });
            tStove.Add(new Act { Name = "Bake cookies", Minutes = 45, Cost = 6, Main = Need.Fun, Gain = 20, Also = new[] { (Need.Hunger, 40f) }, Trains = Skill.Cooking, Xp = 70, Prop = "pan", Line = "Chocolate chip, obviously.", Done = "The whole cottage smells like cookies." });
            tStove.Add(new Act { Name = "Bake sourdough", Minutes = 90, Cost = 4, Trains = Skill.Cooking, Xp = 140, Prop = "pan", Line = "Feeding the starter...", Done = "A perfect crusty loaf." });
            tStove.Add(new Act { Name = "Bake a berry pie", Minutes = 70, Cost = 10, Main = Need.Fun, Gain = 18, Trains = Skill.Cooking, Xp = 110, Prop = "pan", Line = "Lattice top, of course." });
            var sink = Put(new[] { "kitchenSink" }, V(11.0f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            var tSink = MakeThing(sink, "sink", "Farmhouse sink", V(11.0f, 0, 5.5f), 0);
            tSink.Add(new Act { Name = "Drink water", Minutes = 5, Main = Need.Hunger, Gain = 20, Also = new[] { (Need.Bladder, -40f) }, Prop = "mug" });
            tSink.Add(new Act { Name = "Do the dishes", Minutes = 20, Trains = Skill.Cooking, Xp = 10, Anim = "pickup", Done = "Spotless." });
            var cab = Put(new[] { "kitchenCabinetDrawer", "kitchenCabinet" }, V(12.0f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            Put(new[] { "kitchenCabinet" }, V(13.0f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            // Open shelves with jars and mugs.
            for (int i = 0; i < 2; i++)
            {
                Shapes.Box(root, P(12.5f, 1.55f + i * 0.45f, 6.85f), V(1.9f, 0.05f, 0.28f), beam, "Shelf");
                for (int j = 0; j < 6; j++) Shapes.Cylinder(root, P(11.75f + j * 0.3f, 1.66f + i * 0.45f, 6.85f), V(0.12f, 0.09f, 0.12f), Shapes.Mat(Shapes.Hex(j % 3 == 0 ? "#E7A9B9" : j % 3 == 1 ? "#F3EDE2" : "#9DB59A"), 0.5f), "Jar");
            }
            var machine = Put(new[] { "kitchenCoffeeMachine" }, V(12.2f, 0.95f, 6.6f), 180, V(0.42f, 0.48f, 0.38f), false);
            var tCoffee = MakeThing(machine, "coffee", "Espresso machine", V(12.2f, 0, 5.5f), 0);
            tCoffee.Add(new Act { Name = "Pull a latte", Minutes = 12, Main = Need.Energy, Gain = 45, Also = new[] { (Need.Fun, 10f), (Need.Bladder, -20f) }, Prop = "mug", Line = "Oat milk, extra foam.", Sound = "impactTin_medium_001" });
            tCoffee.Add(new Act { Name = "Practice latte art", Minutes = 30, Main = Need.Fun, Gain = 20, Trains = Skill.Creativity, Xp = 45, Prop = "mug", Line = "A heart... almost.", Done = "Nailed a rosetta!" });
            tCoffee.Add(new Act { Name = "Iced brown sugar shaken espresso", Minutes = 12, Main = Need.Energy, Gain = 40, Also = new[] { (Need.Fun, 14f) }, Prop = "mug", Line = "Cafe quality, at home." });
            tCoffee.Add(new Act { Name = "Make a pumpkin spice latte", Minutes = 15, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Energy, 30f) }, Prop = "mug", Line = "It's always fall in here." });
            Put(new[] { "toaster", "kitchenBlender" }, V(13.1f, 0.95f, 6.6f), 180, V(0.3f, 0.25f, 0.25f), false);

            // ----- Farm table for two -----
            Rug(V(16f, 0.012f, 3.6f), V(2.8f, 0.01f, 2.4f), "#C9B79C");
            var table = Put(new[] { "table" }, CottageTable, 0, V(1.6f, 0.75f, 0.9f));
            Tint(table, Shapes.Hex("#E9E1D2"), oak);
            Put(new[] { "chairCushion", "chair" }, V(16f, 0, 2.75f), 0, V(0.5f, 0.9f, 0.5f));
            Put(new[] { "chairCushion", "chair" }, V(16f, 0, 4.45f), 180, V(0.5f, 0.9f, 0.5f));
            Shapes.Cylinder(root, P(16f, 0.84f, 3.6f), V(0.18f, 0.1f, 0.18f), Shapes.Mat(Shapes.Hex("#CFE3EE"), 0.9f), "Vase");
            for (int i = 0; i < 5; i++) Shapes.Ball(root, P(16f + Mathf.Cos(i * 1.3f) * 0.08f, 1.0f + (i % 2) * 0.05f, 3.6f + Mathf.Sin(i * 1.3f) * 0.08f), 0.09f, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#F3B4C8" : "#FFFFFF"), 0.2f), "Peony");
            Shapes.Cylinder(root, P(15.6f, 0.86f, 3.4f), V(0.05f, 0.12f, 0.05f), Shapes.Mat(cream, 0.3f), "Candle");
            Shapes.Ball(root, P(15.6f, 0.99f, 3.4f), 0.04f, Shapes.Glow(Shapes.Hex("#FFC46B")), "Flame");
            var tTable = MakeThing(table, "table", "Farm table", V(16f, 0, 1.9f), 0);
            tTable.Seat = P(16f, 0, 2.75f); tTable.SeatYaw = 0; tTable.SeatHeight = 0.45f;
            tTable.Add(new Act { Name = "Eat dinner", Hidden = true, Minutes = 30, Main = Need.Hunger, Gain = 170, Also = new[] { (Need.Fun, 6f) }, Pose = Pose.Sit, Prop = "plate", Line = "Candlelight dinner.", Sound = "impactPlate_light_000" });
            tTable.Add(new Act { Name = "Journal", Minutes = 30, Main = Need.Fun, Gain = 18, Trains = Skill.Creativity, Xp = 30, Pose = Pose.Sit, Prop = "book", Line = "Dear diary..." });
            Put(new[] { "pottedPlant" }, V(17.5f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            Put(new[] { "pottedPlant" }, V(8.4f, 0, 0.6f), 0, V(0.5f, 1.0f, 0.5f));

            // ----- Bedroom: quilted bed, vanity -----
            Rug(V(3.5f, 0.012f, 8.5f), V(3.0f, 0.01f, 1.5f), "#E9CCD3");
            var bed = Put(new[] { "bedDouble" }, CottageBed, 180, V(2.0f, 1.1f, 2.3f));
            Tint(bed, Shapes.Hex("#F4E9EC"), Shapes.Hex("#D9CBB8"));
            // Quilt squares on top.
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++)
                    Shapes.Box(root, P(2.85f + i * 0.44f, 0.63f, 9.75f + j * 0.44f), V(0.42f, 0.02f, 0.42f), Shapes.Mat(Shapes.Hex((i + j) % 3 == 0 ? "#E7A9B9" : (i + j) % 3 == 1 ? "#F3EDE2" : "#9DB59A"), 0.1f), "Quilt square");
            var tBed = MakeThing(bed, "bed", "Quilted bed", V(4.85f, 0, 10.1f), 270);
            tBed.Seat = P(3.5f, 0.6f, 10.1f); tBed.SeatYaw = 180;
            tBed.Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 16, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night, little cottage...", Done = "Morning birds and soft light." });
            tBed.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 14, Pose = Pose.Lie, Asleep = true });
            tBed.Add(new Act { Name = "Read in bed", Minutes = 45, Main = Need.Fun, Gain = 16, Prop = "book", Pose = Pose.Lie, Line = "Cozy." });
            foreach (var x in new[] { 1.9f, 5.1f })
            {
                Put(new[] { "sideTable" }, V(x, 0, 11.55f), 180, V(0.5f, 0.55f, 0.45f));
                Put(new[] { "lampRoundTable" }, V(x, 0.55f, 11.55f), 0, V(0.3f, 0.45f, 0.3f), false);
            }
            var vanity = Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, V(0.45f, 0, 8.6f), 90, V(1.0f, 0.9f, 0.5f));
            Put(new[] { "bathroomMirror" }, V(0.15f, 1.5f, 8.6f), 90, V(0.7f, 0.8f, 0.06f), false);
            var tVanity = MakeThing(vanity, "vanity", "Vanity", V(1.4f, 0, 8.6f), 270);
            tVanity.Add(new Act { Name = "Paint my nails", Minutes = 30, Main = Need.Fun, Gain = 22, Trains = Skill.Creativity, Xp = 20, Anim = "pickup", Line = "Pink or lilac?", Done = "So cute." });
            tVanity.Add(new Act { Name = "Face mask and skincare", Minutes = 30, Main = Need.Hygiene, Gain = 90, Also = new[] { (Need.Fun, 18f) }, Anim = "pickup", Line = "Self care night.", Done = "Glowing." });
            tVanity.Add(new Act { Name = "Change outfit", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenWardrobe(), Line = "What to wear..." });
            tVanity.Add(new Act { Name = "Change my look", Minutes = 5, Anim = "pickup", Loop = false, OnDone = l => l.EditCharacter(), Line = "Time for a new me." });
            Town.Sign(P(3.5f, 2.15f, 11.9f), 180, "Home sweet home", "#C9707A", 1.9f, 0.34f, root);

            // ----- Bath: clawfoot tub with candles -----
            var tub = Put(new[] { "bathtub" }, V(9.0f, 0, 11.4f), 180, V(1.7f, 0.6f, 0.8f));
            Tint(tub, Shapes.Hex("#F7F4EF"));
            foreach (var x in new[] { 8.3f, 9.7f }) foreach (var z in new[] { 11.1f, 11.7f }) Shapes.Ball(root, P(x, 0.06f, z), 0.12f, Shapes.Mat(Shapes.Hex("#C9A34A"), 0.85f), "Claw foot");
            for (int i = 0; i < 3; i++)
            {
                Shapes.Cylinder(root, P(10.1f, 0.65f + i * 0.0f, 11.0f + i * 0.25f), V(0.07f, 0.06f, 0.07f), Shapes.Mat(cream, 0.3f), "Candle");
                Shapes.Ball(root, P(10.1f, 0.74f, 11.0f + i * 0.25f), 0.03f, Shapes.Glow(Shapes.Hex("#FFC46B")), "Flame");
            }
            var tTub = MakeThing(tub, "tub", "Clawfoot tub", V(9.0f, 0, 10.3f), 0);
            tTub.Seat = P(9.0f, 0, 11.35f); tTub.SeatYaw = 180; tTub.SeatHeight = 0.2f;
            tTub.Add(new Act { Name = "Candlelit bubble bath", Minutes = 45, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 18f), (Need.Energy, 6f) }, Pose = Pose.Sit, Line = "Bath bomb: lavender.", Done = "Fresh and relaxed." });
            tTub.Add(new Act { Name = "Quick rinse", Minutes = 10, Main = Need.Hygiene, Gain = 250, Pose = Pose.Sit });
            var toilet = Put(new[] { "toilet" }, V(10.55f, 0, 8.0f), 270, V(0.5f, 0.85f, 0.7f));
            var tToilet = MakeThing(toilet, "toilet", "Toilet", V(9.8f, 0, 8.0f), 90);
            tToilet.Seat = P(10.5f, 0, 8.0f); tToilet.SeatYaw = 270; tToilet.SeatHeight = 0.42f;
            tToilet.Add(new Act { Name = "Use the toilet", Minutes = 10, Main = Need.Bladder, Gain = 600, Pose = Pose.Sit, Sound = "impactSoft_medium_000" });
            var bsink = Put(new[] { "bathroomSink" }, V(7.4f, 0, 9.3f), 90, V(0.6f, 0.95f, 0.45f));
            Put(new[] { "bathroomMirror" }, V(7.1f, 1.3f, 9.3f), 90, V(0.55f, 0.7f, 0.06f), false);
            var tBsink = MakeThing(bsink, "bsink", "Sink and mirror", V(8.15f, 0, 9.3f), 270);
            tBsink.Add(new Act { Name = "Brush teeth", Minutes = 8, Main = Need.Hygiene, Gain = 120, Prop = "brush" });

            // ----- Craft and sun corner: easel, yoga mat, plants -----
            var easel = Group("Easel", V(12.5f, 0, 10.6f));
            Shapes.Box(easel.transform, P(12.5f, 0.9f, 10.7f), V(0.06f, 1.8f, 0.06f), beam, "Leg");
            foreach (var sx in new[] { -0.35f, 0.35f }) { var lg = Shapes.Box(easel.transform, P(12.5f + sx, 0.85f, 10.55f), V(0.05f, 1.75f, 0.05f), beam, "Leg"); lg.transform.rotation = Quaternion.Euler(-8, 0, sx * 25); }
            Shapes.Box(easel.transform, P(12.5f, 1.25f, 10.5f), V(0.9f, 0.7f, 0.04f), Shapes.Mat(Shapes.Hex("#FBF7EF"), 0.1f), "Canvas");
            Shapes.Ball(easel.transform, P(12.35f, 1.35f, 10.47f), 0.18f, Shapes.Mat(Shapes.Hex("#8FB4E8"), 0.2f), "Paint");
            Shapes.Ball(easel.transform, P(12.65f, 1.15f, 10.47f), 0.14f, Shapes.Mat(Shapes.Hex("#E7A9B9"), 0.2f), "Paint");
            var tEasel = MakeThing(easel, "easel", "Easel", V(12.5f, 0, 9.6f), 0);
            tEasel.Add(new Act { Name = "Paint watercolors", Minutes = 60, Main = Need.Fun, Gain = 24, Trains = Skill.Creativity, Xp = 60, Anim = "pickup", Line = "Happy little firs.", Done = "Frame-worthy." });
            var mat = Group("Yoga mat", V(15.5f, 0, 10.2f));
            Shapes.Box(mat.transform, P(15.5f, 0.02f, 10.2f), V(0.7f, 0.02f, 1.8f), Shapes.Mat(Shapes.Hex("#B9A0E0"), 0.2f), "Mat");
            var tMat = MakeThing(mat, "yoga", "Yoga mat", V(15.5f, 0, 9.0f), 0);
            tMat.Add(new Act { Name = "Morning yoga", Minutes = 30, Main = Need.Energy, Gain = 20, Also = new[] { (Need.Fun, 14f) }, Trains = Skill.Fitness, Xp = 40, Anim = "victory", Line = "Breathe in... and out." });
            tMat.Add(new Act { Name = "Pilates", Minutes = 40, Trains = Skill.Fitness, Xp = 70, Also = new[] { (Need.Energy, -6f), (Need.Hygiene, -6f) }, Anim = "victory", Line = "Feel the burn." });
            var desk = Put(new[] { "desk" }, V(17.3f, 0, 8.6f), 270, V(1.2f, 0.75f, 0.6f));
            var tDesk = MakeThing(desk, "journal", "Writing desk", V(16.4f, 0, 8.6f), 90);
            tDesk.Add(new Act { Name = "Write in my journal", Minutes = 30, Main = Need.Fun, Gain = 16, Trains = Skill.Creativity, Xp = 30, Prop = "book", Line = "Grateful for..." });
            tDesk.Add(new Act { Name = "Plan a scrapbook page", Minutes = 45, Main = Need.Fun, Gain = 22, Trains = Skill.Creativity, Xp = 40, Anim = "pickup", Line = "Washi tape everywhere." });
            tDesk.Add(new Act { Name = "Call the garden club", Minutes = 30, Main = Need.Social, Gain = 60, Prop = "phone", Line = "My dahlias are blooming!" });
            foreach (var (x, z, s) in new[] { (11.6f, 11.5f, 1.2f), (17.5f, 11.5f, 1.3f), (14f, 11.6f, 0.9f), (17.5f, 7.6f, 0.8f) })
                Put(new[] { "pottedPlant", "plantSmall1" }, V(x, 0, z), x * 10, V(0.6f * s, 1.2f * s, 0.6f * s));
            for (int i = 0; i < 5; i++) Shapes.Cylinder(root, P(12.2f + i * 1.2f, 2.45f, 11.6f), V(0.25f, 0.12f, 0.25f), Shapes.Mat(Shapes.Hex("#B5654A"), 0.2f), "Hanging pot");
            for (int i = 0; i < 5; i++) Shapes.Ball(root, P(12.2f + i * 1.2f, 2.3f, 11.6f), 0.3f, Shapes.Mat(Shapes.Hex("#4E8A4A"), 0.2f), "Trailing pothos");
        }
    }
}
