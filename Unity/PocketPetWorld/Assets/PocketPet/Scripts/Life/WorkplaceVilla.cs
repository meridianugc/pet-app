using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside the Willow Heights villa: an open living room, kitchen with an island and a
    /// dining table up front; the main bedroom, a spa bathroom, Mochi's own room and a home
    /// office with a gym corner along the back, behind low walls so the camera sees in.
    public partial class Workplace
    {
        IEnumerator VillaInsideSteps()
        {
            Shell("wood", "#C9A27A", "#B48C64", "#F4F1EA", "#2B2F36", null, "#6A5ACD", 0.9f, false);
            yield return null;
            Exit.Title = "Front door";
            var plaster = Look.Paint("#F4F1EA");
            yield return null;
            Color sofa = Shapes.Hex("#D9D2C5"), teal = Shapes.Hex("#2E8C9A"), oak = Shapes.Hex("#C49A6C"), walnut = Shapes.Hex("#6B4A33");

            // Floors for the back rooms.
            Look.Ground(root, new Rect(O.x, O.z + 7, 7, 5), 0.004f, Look.Carpet("#CDBFAE"), "Bedroom carpet");
            yield return null;
            Look.Ground(root, new Rect(O.x + 7, O.z + 7, 4, 5), 0.004f, Look.Tile("#EEF2F4", "#C3CDD3", 1.5f), "Bath tile");
            yield return null;
            Look.Ground(root, new Rect(O.x + 11, O.z + 7, 3, 5), 0.004f, Look.Carpet("#E3C9A0"), "Mochi carpet");
            yield return null;
            Look.Ground(root, new Rect(O.x + 8, O.z + 4.6f, 6, 2.4f), 0.004f, Look.Tile("#F2EEE6", "#CFC6B8", 1), "Kitchen tile");

            yield return null;
            // Walls: a low wall in front of the back rooms (with doorways) and full partitions between them.
            WallX(7, 0, 18, 5, 7, 13, 15);
            yield return null;
            WallZ(7, 7, 12); WallZ(11, 7, 12); WallZ(14, 7, 12);
            yield return null;
            HouseWalls(7, plaster, Look.Paint("#F6F2E8"), new[] { (0f, 5f), (6f, 7f), (8f, 13f), (14f, 15f), (16f, 18f) }, new[] { 7f, 11f, 14f });

            yield return null;
            // ----- Living room -----
            Rug(V(4.5f, 0.012f, 3.3f), V(3.8f, 0.01f, 2.8f), "#CFC2AE");
            yield return null;
            var couch = Put(new[] { "loungeSofaLong", "loungeSofa" }, V(4.5f, 0, 1.3f), 0, V(2.8f, 1.0f, 0.95f));
            yield return null;
            Tint(couch, sofa);
            yield return null;
            var tSofa = MakeThing(couch, "sofa", "Sofa", V(4.5f, 0, 2.3f), 180);
            tSofa.Seat = P(4.5f, 0, 1.38f); tSofa.SeatYaw = 0; tSofa.SeatHeight = 0.45f;
            tSofa.Add(new Act { Name = "Watch TV", Minutes = 60, Main = Need.Fun, Gain = 26, Pose = Pose.Sit, Line = "Big screen, big show.", Also = new[] { (Need.Energy, 2f) } });
            tSofa.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 18, Pose = Pose.Sit, Asleep = true, Line = "This couch is so soft..." });
            Put(new[] { "tableCoffeeGlass", "tableCoffee" }, V(4.5f, 0, 3.1f), 0, V(1.4f, 0.45f, 0.7f));
            yield return null;
            var tv = Put(new[] { "cabinetTelevisionDoors", "cabinetTelevision" }, V(4.5f, 0, 6.5f), 180, V(2.2f, 0.55f, 0.5f));
            yield return null;
            var screen = Catalog.Spawn(tv.transform, new[] { "televisionModern" }, V(0, 0.55f, 0), 0, V(1.9f, 1.15f, 0.3f), true, "TV");
            yield return null;
            screen.transform.localRotation = Quaternion.identity;
            var tTv = MakeThing(tv, "tv", "TV", V(4.5f, 0, 2.3f), 0);
            tTv.Seat = tSofa.Seat; tTv.SeatYaw = 0; tTv.SeatHeight = 0.45f;
            tTv.Add(new Act { Name = "Watch a movie", Minutes = 120, Main = Need.Fun, Gain = 24, Pose = Pose.Sit, Line = "Movie night!", Also = new[] { (Need.Energy, 1f) } });
            tTv.Add(new Act { Name = "Play video games", Minutes = 60, Main = Need.Fun, Gain = 32, Also = new[] { (Need.Energy, -3f) }, Trains = Skill.Creativity, Xp = 12, Pose = Pose.Sit, Line = "One more level." });
            var chair = Put(new[] { "loungeDesignChair", "loungeChair" }, V(7.2f, 0, 3.4f), 270, V(0.95f, 0.9f, 0.95f));
            yield return null;
            Tint(chair, teal);
            yield return null;
            var tChair = MakeThing(chair, "armchair", "Armchair", V(6.3f, 0, 3.4f), 90);
            tChair.Seat = P(7.2f, 0, 3.4f); tChair.SeatYaw = 270; tChair.SeatHeight = 0.42f;
            tChair.Add(new Act { Name = "Read a novel", Minutes = 60, Main = Need.Fun, Gain = 16, Trains = Skill.Creativity, Xp = 30, Prop = "book", Pose = Pose.Sit, Line = "Just one more chapter." });
            tChair.Add(new Act { Name = "Read a business book", Minutes = 60, Trains = Skill.Business, Xp = 45, Prop = "book", Pose = Pose.Sit, Line = "Think like an owner." });
            var spk = Put(new[] { "speaker" }, V(6.6f, 0, 6.5f), 180, V(0.45f, 1.1f, 0.4f));
            yield return null;
            var tSpk = MakeThing(spk, "radio", "Sound system", V(6.6f, 0, 5.6f), 0);
            tSpk.Add(new Act { Name = "Dance", Minutes = 30, Main = Need.Fun, Gain = 34, Also = new[] { (Need.Energy, -5f), (Need.Hygiene, -3f) }, Trains = Skill.Fitness, Xp = 15, Anim = "victory", Line = "Turn it up!" });
            tSpk.Add(new Act { Name = "Throw a house party", Minutes = 120, Cost = 120, Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 26f), (Need.Energy, -4f) }, Trains = Skill.Charisma, Xp = 45, Anim = "victory", Line = "Welcome to Willow Heights!", Done = "Best party in the neighborhood." });
            Put(new[] { "speakerSmall" }, V(2.4f, 0, 6.5f), 180, V(0.3f, 0.6f, 0.3f));
            yield return null;
            Put(new[] { "lampSquareFloor", "lampRoundFloor" }, V(1.0f, 0, 6.4f), 0, V(0.4f, 1.6f, 0.4f));
            yield return null;
            Put(new[] { "pottedPlant" }, V(0.6f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));
            yield return null;
            Put(new[] { "pottedPlant" }, V(7.6f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));

            yield return null;
            // ----- Kitchen -----
            var fridge = Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(9.4f, 0, 6.5f), 180, V(0.9f, 2.0f, 0.75f));
            yield return null;
            var tFridge = MakeThing(fridge, "fridge", "Fridge", V(9.4f, 0, 5.4f), 0);
            tFridge.Add(new Act { Name = "Grab a snack", Minutes = 15, Main = Need.Hunger, Gain = 90, Prop = "apple", Anim = "pickup", Loop = false, Line = "Just a little something." });
            tFridge.Add(new Act { Name = "Cook dinner", Minutes = 45, Cost = 12, Trains = Skill.Cooking, Xp = 50, Anim = "pickup", ThenThing = "stove", ThenAct = "Cook at the stove" });
            tFridge.Add(new Act { Name = "Make breakfast", Minutes = 20, Cost = 6, Trains = Skill.Cooking, Xp = 20, Anim = "pickup", ThenThing = "stove", ThenAct = "Fry some eggs" });
            var stove = Put(new[] { "kitchenStoveElectric", "kitchenStove" }, V(10.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            yield return null;
            var tStove = MakeThing(stove, "stove", "Stove", V(10.4f, 0, 5.5f), 0);
            tStove.Add(new Act { Name = "Cook at the stove", Hidden = true, Minutes = 40, Trains = Skill.Cooking, Xp = 60, Prop = "pan", Line = "Smells amazing.", Sound = "impactPlate_light_000", ThenThing = "table", ThenAct = "Eat dinner" });
            tStove.Add(new Act { Name = "Fry some eggs", Hidden = true, Minutes = 20, Trains = Skill.Cooking, Xp = 40, Prop = "pan", Line = "Sunny side up.", ThenThing = "table", ThenAct = "Eat breakfast" });
            tStove.Add(new Act { Name = "Practice a new recipe", Minutes = 60, Cost = 15, Trains = Skill.Cooking, Xp = 110, Prop = "pan", Also = new[] { (Need.Fun, 6f) }, Line = "Let's try something fancy.", ThenThing = "table", ThenAct = "Eat dinner" });
            var sink = Put(new[] { "kitchenSink" }, V(11.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            yield return null;
            var tSink = MakeThing(sink, "sink", "Sink", V(11.4f, 0, 5.5f), 0);
            tSink.Add(new Act { Name = "Drink water", Minutes = 5, Main = Need.Hunger, Gain = 20, Also = new[] { (Need.Bladder, -40f) }, Prop = "mug" });
            tSink.Add(new Act { Name = "Do the dishes", Minutes = 20, Trains = Skill.Cooking, Xp = 10, Anim = "pickup", Done = "Spotless." });
            Put(new[] { "kitchenCabinetDrawer", "kitchenCabinet" }, V(12.4f, 0, 6.55f), 180, V(1.0f, 0.95f, 0.7f));
            yield return null;
            var machine = Put(new[] { "kitchenCoffeeMachine" }, V(12.3f, 0.95f, 6.6f), 180, V(0.4f, 0.45f, 0.35f), false);
            yield return null;
            var tCoffee = MakeThing(machine, "coffee", "Coffee machine", V(12.4f, 0, 5.5f), 0);
            tCoffee.Add(new Act { Name = "Make coffee", Minutes = 15, Main = Need.Energy, Gain = 45, Also = new[] { (Need.Bladder, -20f) }, Prop = "mug", Line = "Coffee first." });
            foreach (var x in new[] { 10.4f, 11.4f })
            {
                yield return null;
                Put(new[] { "kitchenBar", "kitchenCabinet" }, V(x, 0, 3.8f), 180, V(1.0f, 1.0f, 0.7f));
                Put(new[] { "stoolBarSquare", "stoolBar" }, V(x, 0, 2.9f), 0, V(0.45f, 0.8f, 0.45f));
            }
            yield return null;
            Put(new[] { "kitchenBlender", "toaster" }, V(10.6f, 1.0f, 3.85f), 180, V(0.25f, 0.35f, 0.25f), false);

            yield return null;
            // ----- Dining -----
            Rug(V(16f, 0.012f, 3.6f), V(3.0f, 0.01f, 2.4f), "#B9A58A");
            yield return null;
            var table = Put(new[] { "tableGlass", "table" }, V(16f, 0, 3.6f), 0, V(1.7f, 0.75f, 0.95f));
            yield return null;
            foreach (var (x, z, y) in new[] { (15.5f, 2.75f, 0f), (16.5f, 2.75f, 0f), (15.5f, 4.45f, 180f), (16.5f, 4.45f, 180f) })
                Put(new[] { "chairModernCushion", "chairCushion" }, V(x, 0, z), y, V(0.5f, 0.9f, 0.5f));
            yield return null;
            var tTable = MakeThing(table, "table", "Dining table", V(15.5f, 0, 1.9f), 0);
            tTable.Seat = P(15.5f, 0, 2.75f); tTable.SeatYaw = 0; tTable.SeatHeight = 0.45f;
            tTable.Add(new Act { Name = "Eat dinner", Hidden = true, Minutes = 30, Main = Need.Hunger, Gain = 170, Also = new[] { (Need.Fun, 6f) }, Pose = Pose.Sit, Prop = "plate", Line = "Dinner with a view.", Sound = "impactPlate_light_000" });
            tTable.Add(new Act { Name = "Eat breakfast", Hidden = true, Minutes = 20, Main = Need.Hunger, Gain = 170, Pose = Pose.Sit, Prop = "plate" });
            tTable.Add(new Act { Name = "Plan my empire", Minutes = 45, Trains = Skill.Business, Xp = 40, Pose = Pose.Sit, Line = "Big plans..." });
            Put(new[] { "lampSquareCeiling", "lampRoundTable" }, V(16f, 2.6f, 3.6f), 0, V(0.6f, 0.3f, 0.6f), false);
            yield return null;
            Put(new[] { "pottedPlant" }, V(17.5f, 0, 0.6f), 0, V(0.6f, 1.2f, 0.6f));

            yield return null;
            // ----- Main bedroom -----
            Rug(V(3.5f, 0.012f, 8.4f), V(3.0f, 0.01f, 1.6f), "#E3D1C1");
            yield return null;
            var bed = Put(new[] { "bedDouble" }, V(3.5f, 0, 10.8f), 180, V(2.0f, 1.1f, 2.3f));
            yield return null;
            Tint(bed, Shapes.Hex("#E8E2D8"), walnut);
            yield return null;
            var tBed = MakeThing(bed, "bed", "King bed", V(4.85f, 0, 10.1f), 270);
            tBed.Seat = P(3.5f, 0.6f, 10.1f); tBed.SeatYaw = 180;
            tBed.Add(new Act { Name = "Sleep", Minutes = 480, Main = Need.Energy, Gain = 16, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night, Willow Heights...", Done = "Rise and shine!" });
            tBed.Add(new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 14, Pose = Pose.Lie, Asleep = true });
            tBed.Add(new Act { Name = "Daydream", Minutes = 30, Main = Need.Fun, Gain = 12, Trains = Skill.Creativity, Xp = 15, Pose = Pose.Lie });
            foreach (var x in new[] { 1.9f, 5.1f })
            {
                yield return null;
                Put(new[] { "sideTableDrawers", "sideTable" }, V(x, 0, 11.55f), 180, V(0.5f, 0.55f, 0.45f));
                Put(new[] { "lampRoundTable", "lampSquareTable" }, V(x, 0.55f, 11.55f), 0, V(0.3f, 0.45f, 0.3f), false);
            }
            yield return null;
            var dresser = Put(new[] { "cabinetBedDrawerTable", "cabinetBedDrawer" }, V(0.45f, 0, 8.6f), 90, V(1.0f, 1.2f, 0.5f));
            yield return null;
            var tDresser = MakeThing(dresser, "dresser", "Dresser", V(1.4f, 0, 8.6f), 270);
            tDresser.Add(new Act { Name = "Change outfit", Minutes = 0, Anim = "pickup", Loop = false, OnDone = l => l.OpenWardrobe(), Line = "What to wear..." });
            tDresser.Add(new Act { Name = "Change my look", Minutes = 5, Anim = "pickup", Loop = false, OnDone = l => l.EditCharacter(), Line = "Time for a new me." });
            Put(new[] { "bookcaseClosedDoors", "bookcaseClosedWide" }, V(6.45f, 0, 10.2f), 270, V(1.6f, 2.0f, 0.5f));
            yield return null;
            Town.Sign(P(3.5f, 2.15f, 11.9f), 180, "Sweet dreams", "#8BA3C7", 1.8f, 0.34f, root);

            yield return null;
            // ----- Spa bathroom -----
            var tub = Put(new[] { "bathtub" }, V(9.3f, 0, 11.4f), 180, V(1.8f, 0.6f, 0.85f));
            yield return null;
            var tTub = MakeThing(tub, "tub", "Bathtub", V(9.3f, 0, 10.3f), 0);
            tTub.Seat = P(9.3f, 0, 11.35f); tTub.SeatYaw = 180; tTub.SeatHeight = 0.2f;
            tTub.Add(new Act { Name = "Take a bubble bath", Minutes = 40, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 14f), (Need.Energy, 6f) }, Pose = Pose.Sit, Line = "So. Many. Bubbles.", Done = "Fresh and relaxed." });
            tTub.Add(new Act { Name = "Quick rinse", Minutes = 10, Main = Need.Hygiene, Gain = 250, Pose = Pose.Sit });
            var toilet = Put(new[] { "toiletSquare", "toilet" }, V(10.55f, 0, 8.0f), 270, V(0.5f, 0.85f, 0.7f));
            yield return null;
            var tToilet = MakeThing(toilet, "toilet", "Toilet", V(9.8f, 0, 8.0f), 90);
            tToilet.Seat = P(10.5f, 0, 8.0f); tToilet.SeatYaw = 270; tToilet.SeatHeight = 0.42f;
            tToilet.Add(new Act { Name = "Use the toilet", Minutes = 10, Main = Need.Bladder, Gain = 600, Pose = Pose.Sit, Sound = "impactSoft_medium_000" });
            var bsink = Put(new[] { "bathroomSinkSquare", "bathroomSink" }, V(7.4f, 0, 9.3f), 90, V(0.7f, 0.95f, 0.5f));
            yield return null;
            Put(new[] { "bathroomMirror" }, V(7.1f, 1.3f, 9.3f), 90, V(0.6f, 0.75f, 0.06f), false);
            yield return null;
            var tBsink = MakeThing(bsink, "bsink", "Sink and mirror", V(8.15f, 0, 9.3f), 270);
            tBsink.Add(new Act { Name = "Brush teeth", Minutes = 8, Main = Need.Hygiene, Gain = 120, Prop = "brush" });
            tBsink.Add(new Act { Name = "Practice smiling", Minutes = 30, Trains = Skill.Charisma, Xp = 40, Anim = "victory", Line = "Hi! So happy to meet you." });
            Put(new[] { "plantSmall2", "plantSmall1" }, V(10.6f, 0, 11.6f), 0, V(0.35f, 0.5f, 0.35f));

            yield return null;
            // ----- Mochi's room -----
            var cushion = Group("Dog bed", V(12.5f, 0, 10.9f));
            Town.Fit.Look.Accent = "#B5523B"; Put(new[] { "petBed" }, V(12.5f, 0, 10.9f), 180, V(1.5f, 0.3f, 1.1f), false);
            yield return null;
            Block(V(12.5f, 0, 10.9f), 0, V(1.5f, 0.3f, 1.1f));
            yield return null;
            var tDogBed = MakeThing(cushion, "dogbed", "Mochi's bed", V(12.5f, 0, 9.7f), 0);
            tDogBed.Add(new Act { Name = "Cuddle with Mochi", Minutes = 30, Main = Need.Social, Gain = 80, Also = new[] { (Need.Fun, 20f) }, Anim = "pickup", Line = "Who's the best girl?", Blocked = s => Life.MochiAway ? "Mochi is at the Maple Lane house" : null, OnDone = l => l.PetMochiHere() });
            var basket = Group("Toy basket", V(13.5f, 0, 8.0f));
            Put(new[] { "toyBasket" }, V(13.5f, 0, 8.0f), 180, V(0.6f, 0.5f, 0.6f), false);
            yield return null;
            Block(V(13.5f, 0, 8.0f), 0, V(0.6f, 0.4f, 0.6f));
            yield return null;
            var tToys = MakeThing(basket, "toys", "Toy basket", V(12.6f, 0, 8.0f), 90);
            tToys.Add(new Act { Name = "Play tug with Mochi", Minutes = 30, Main = Need.Fun, Gain = 50, Also = new[] { (Need.Social, 20f) }, Anim = "punch", Line = "Tug of war!", Blocked = s => Life.MochiAway ? "Mochi is at the Maple Lane house" : null, OnDone = l => l.PetMochiHere() });
            Put(new[] { "bowls" }, V(11.6f, 0, 11.5f), 180, V(0.72f, 0.16f, 0.36f), false);
            yield return null;
            Rug(V(12.5f, 0.012f, 8.8f), V(2.2f, 0.01f, 1.4f), "#E8A24A");
            yield return null;
            Town.Sign(P(12.5f, 2.15f, 11.9f), 180, "Mochi's room", "#E8A24A", 2.0f, 0.38f, root);

            yield return null;
            // ----- Home office and gym -----
            var desk = Put(new[] { "desk", "deskCorner" }, V(16.6f, 0, 11.5f), 180, V(1.5f, 0.75f, 0.7f));
            yield return null;
            Put(new[] { "computerScreen" }, V(16.6f, 0.75f, 11.65f), 180, V(0.6f, 0.45f, 0.15f), false);
            yield return null;
            Put(new[] { "laptop", "computerKeyboard" }, V(16.2f, 0.75f, 11.35f), 180, V(0.35f, 0.05f, 0.25f), false);
            yield return null;
            Put(new[] { "chairDesk" }, V(16.6f, 0, 10.75f), 0, V(0.55f, 1.0f, 0.55f), false);
            yield return null;
            var tDesk = MakeThing(desk, "desk", "Home office", V(16.6f, 0, 10.0f), 0);
            tDesk.Seat = P(16.6f, 0, 10.75f); tDesk.SeatYaw = 0; tDesk.SeatHeight = 0.48f;
            tDesk.Add(new Act { Name = "Do a freelance gig", Minutes = 120, Pay = 60, PayBySkill = true, Trains = Skill.Business, Xp = 25, Also = new[] { (Need.Fun, -4f) }, Pose = Pose.Sit, Line = "Client wants it by tonight." });
            tDesk.Add(new Act { Name = "Chat online", Minutes = 30, Main = Need.Social, Gain = 40, Trains = Skill.Charisma, Xp = 12, Pose = Pose.Sit, Line = "lol" });
            tDesk.Add(new Act { Name = "Play computer games", Minutes = 60, Main = Need.Fun, Gain = 32, Pose = Pose.Sit });
            var bag = Group("Punching bag", V(17.3f, 0, 8.3f));
            Put(new[] { "punchBag" }, V(17.3f, 0, 8.3f), 180, V(0.42f, 3.5f, 0.42f), false);
            yield return null;
            Put(new[] { "yogaMat" }, V(15.6f, 0, 8.4f), 0, V(0.8f, 0, 1.8f), false);
            yield return null;
            Put(new[] { "dumbbells" }, V(15.4f, 0, 7.35f), 0, V(1.1f, 0.8f, 0.45f), false);
            yield return null;
            Put(new[] { "mirrorWall" }, V(17.98f, 0.4f, 9.4f), 270, V(1.6f, 1.9f, 0.03f), false);
            yield return null;
            Block(V(17.3f, 0, 8.3f), 0, V(0.5f, 1, 0.5f));
            yield return null;
            var tGym = MakeThing(bag, "gym", "Home gym", V(15.6f, 0, 8.4f), 90);
            tGym.Add(new Act { Name = "Work out", Minutes = 45, Main = Need.Fun, Gain = 8, Also = new[] { (Need.Energy, -8f), (Need.Hygiene, -12f) }, Trains = Skill.Fitness, Xp = 70, Anim = "punch", Line = "Feel the burn!" });
            tGym.Add(new Act { Name = "Stretch", Minutes = 20, Main = Need.Energy, Gain = 6, Trains = Skill.Fitness, Xp = 15 });
        }

        static void Tint(GameObject go, Color? fabric, Color? wood = null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.ToLowerInvariant();
                    // Our own pieces: the same cloth, leather or wood in the new color.
                    string kind = n.StartsWith("surf ") ? n.Split(' ')[1] : null;
                    if (kind != null)
                    {
                        if (fabric.HasValue && (kind == "weave" || kind == "carpet" || kind == "leather")) mats[i] = Surf.Get(kind, "#" + ColorUtility.ToHtmlStringRGB(fabric.Value));
                        else if (wood.HasValue && (kind == "timber" || kind == "planks")) mats[i] = Surf.Get(kind, "#" + ColorUtility.ToHtmlStringRGB(wood.Value));
                        continue;
                    }
                    Color? to = null;
                    if (fabric.HasValue && (n.StartsWith("carpet") || n.Contains("fabric") || n.Contains("cushion")) && !n.Contains("white")) to = fabric.Value;
                    else if (wood.HasValue && n.StartsWith("wood")) to = n.Contains("dark") ? wood.Value * 0.78f : wood.Value;
                    if (!to.HasValue) continue;
                    var copy = new Material(mats[i]);
                    var c = to.Value; c.a = 1;
                    Shapes.SetColor(copy, c);
                    mats[i] = copy;
                }
                r.sharedMaterials = mats;
            }
        }
    }
}
