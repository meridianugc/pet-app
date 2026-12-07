using System;
using UnityEngine;

namespace PocketPet
{
    /// The bigger catalog: color choices, themed sets, decor, the backyard, and
    /// special pieces that unlock as the pet grows up or gets promoted.
    public static partial class BuildItems
    {
        static BuildItem K(string id, string name, string category, int cost, int w, int d, Vector3 size, string tint, params string[] models)
        {
            return Add(new BuildItem { Id = id, Name = name, Category = category, Cost = cost, W = w, D = d, Size = size, Tint = C(tint), Models = models });
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Fridge(Interactable i) => i.Add("Grab a snack", NeedKind.Hunger, 0.35f, 5, PetPose.Eat, "Snack time!");
        static void Bed(Interactable i) => i.Add("Sleep", NeedKind.Energy, 0.95f, 16, PetPose.Sleep, "Good night...").Add("Snuggle in", NeedKind.Comfort, 0.5f, 8, PetPose.Sleep, "So cozy.");
        static void Couch(Interactable i) => i.Add("Watch TV", NeedKind.Fun, 0.45f, 9, PetPose.Sit, "Ooh, my show!").Add("Nap", NeedKind.Comfort, 0.6f, 10, PetPose.Sleep, "Just resting my eyes...");
        static void Seat(Interactable i) => i.Add("Sit and relax", NeedKind.Comfort, 0.4f, 7, PetPose.Sit, "Ahh, comfy.");
        static void Books(Interactable i) { i.Add("Read a book", NeedKind.Fun, 0.3f, 8, PetPose.Read, "Once upon a time..."); i.With(min: LifeStage.Kid); i.Add("Look at pictures", NeedKind.Fun, 0.25f, 6, PetPose.Sit, "Pretty colors!"); i.With(max: LifeStage.Baby); }
        static void Water(Interactable i) { i.Add("Water the plant", NeedKind.Comfort, 0.2f, 5, PetPose.Stand, "Grow, little plant!"); i.With(xp: 5, min: LifeStage.Kid); }
        static Action<Interactable> One(string label, NeedKind need, float gain, float seconds, PetPose pose, string line, int xp = -1, LifeStage min = LifeStage.Baby, LifeStage max = LifeStage.Adult)
            => i => { i.Add(label, need, gain, seconds, pose, line); i.With(xp: xp, min: min, max: max); };

        static void AddMore()
        {
            // ----- Living: colors, sofas and tables -----
            K("sofaBlush", "Blush sofa", "Living", 45, 2, 1, V(2.0f, 0.95f, 0.95f), "#F2A7B5", "loungeSofa").Fab("#F2A7B5").Sit(0.42f).Back(0.02f).Act(Couch).Std(Sofa);
            K("sofaSage", "Sage sofa", "Living", 45, 2, 1, V(2.0f, 0.95f, 0.95f), "#A8C8A0", "loungeSofa").Fab("#A8C8A0").Sit(0.42f).Back(0.02f).Act(Couch).Std(Sofa);
            K("sofaNavy", "Navy sofa", "Living", 45, 2, 1, V(2.0f, 0.95f, 0.95f), "#4A5A8C", "loungeSofa").Fab("#4A5A8C").Sit(0.42f).Back(0.02f).Act(Couch).Std(Sofa);
            K("sofaCorner", "Corner sofa", "Living", 70, 2, 2, V(1.9f, 0.95f, 1.9f), "#9DB7E8", "loungeSofaCorner").Sit(0.42f).Act(Couch).Std(Sofa);
            K("designSofa", "Modern sofa", "Living", 60, 2, 1, V(2.0f, 0.9f, 0.95f), "#E8D9C4", "loungeDesignSofa").Sit(0.42f).Back(0.02f).Act(Couch).Lv(4).Std(Sofa);
            K("designCorner", "Modern corner sofa", "Living", 85, 2, 2, V(1.9f, 0.9f, 1.9f), "#E8D9C4", "loungeDesignSofaCorner").Sit(0.42f).Act(Couch).Lv(6).Std(Sofa);
            K("ottoman", "Ottoman", "Living", 12, 1, 1, V(0.8f, 0.45f, 0.8f), "#9DB7E8", "loungeSofaOttoman").Sit(0.4f).Act(Seat);
            K("recliner", "Recliner", "Living", 35, 1, 1, V(0.9f, 0.95f, 0.95f), "#C9A27E", "loungeChairRelax").Sit(0.4f).Act(Seat).Std(Armchair);
            K("designChair", "Modern armchair", "Living", 30, 1, 1, V(0.9f, 0.9f, 0.9f), "#E8D9C4", "loungeDesignChair").Sit(0.4f).Act(Seat).Std(Armchair);
            K("armchairMint", "Mint armchair", "Living", 22, 1, 1, V(0.9f, 0.9f, 0.9f), "#9FE0CF", "loungeChair").Fab("#9FE0CF").Sit(0.4f).Act(Seat).Std(Armchair);
            K("armchairSun", "Sunny armchair", "Living", 22, 1, 1, V(0.9f, 0.9f, 0.9f), "#FFD36E", "loungeChair").Fab("#FFD36E").Sit(0.4f).Act(Seat).Std(Armchair);
            K("tvRetro", "Retro TV", "Living", 40, 2, 1, V(1.8f, 1.3f, 0.5f), "#A9754F", "cabinetTelevisionDoors").Top("televisionVintage", V(0.9f, 0.75f, 0.5f), 0.5f).Back(0.2f)
                .Act(One("Watch cartoons", NeedKind.Fun, 0.4f, 8, PetPose.Sit, "Cartoons!")).Std(Tv);
            K("tvLittle", "Little TV", "Living", 25, 1, 1, V(0.5f, 0.6f, 0.5f), "#3A3550", "sideTable").Top("televisionAntenna", V(0.5f, 0.6f, 0.4f), 0.6f)
                .Act(One("Watch a show", NeedKind.Fun, 0.3f, 7, PetPose.Sit, "Hee hee!"));
            K("coffeeGlass", "Glass coffee table", "Living", 20, 2, 1, V(1.2f, 0.42f, 0.6f), "#CFE6FF", "tableCoffeeGlass");
            K("coffeeSquare", "Square coffee table", "Living", 18, 1, 1, V(0.9f, 0.42f, 0.9f), "#B98A63", "tableCoffeeSquare");
            K("coffeeGlassSq", "Square glass table", "Living", 22, 1, 1, V(0.9f, 0.42f, 0.9f), "#CFE6FF", "tableCoffeeGlassSquare");
            K("sideLamp", "Side table lamp", "Living", 16, 1, 1, V(0.5f, 0.6f, 0.5f), "#FFE7A8", "sideTable").Top("lampRoundTable", V(0.35f, 0.5f, 0.35f), 0.6f);
            K("sideLampSq", "Drawer table lamp", "Living", 18, 1, 1, V(0.5f, 0.6f, 0.5f), "#FFE7A8", "sideTableDrawers").Top("lampSquareTable", V(0.35f, 0.5f, 0.35f), 0.6f);
            K("lampSquare", "Square floor lamp", "Living", 12, 1, 1, V(0.45f, 1.7f, 0.45f), "#FFE7A8", "lampSquareFloor").Std(Lamp);
            K("cabinet", "Cabinet", "Living", 28, 2, 1, V(1.6f, 2.0f, 0.45f), "#A9754F", "bookcaseClosedDoors").Back(0.25f);
            K("rugRose", "Rose rug", "Living", 10, 4, 2, V(3.4f, 0f, 1.9f), "#F4B6C2", "rugRectangle").Fab("#F4B6C2").Flat();
            K("rugSky", "Sky rug", "Living", 10, 4, 2, V(3.4f, 0f, 1.9f), "#A9CFF0", "rugRectangle").Fab("#A9CFF0").Flat();
            K("rugSquare", "Square rug", "Living", 8, 2, 2, V(1.9f, 0f, 1.9f), "#E8C6A0", "rugSquare").Flat();

            // ----- Kitchen -----
            K("island", "Kitchen island", "Kitchen", 30, 1, 1, V(1.0f, 1.0f, 1.0f), "#F4EFE6", "kitchenBar").Std(Counter);
            K("islandEnd", "Island end", "Kitchen", 20, 1, 1, V(1.0f, 1.0f, 1.0f), "#F4EFE6", "kitchenBarEnd").Std(Counter);
            K("barStool", "Bar stool", "Kitchen", 10, 1, 1, V(0.45f, 0.8f, 0.45f), "#4A4658", "stoolBar");
            K("barStoolSq", "Square stool", "Kitchen", 10, 1, 1, V(0.45f, 0.8f, 0.45f), "#4A4658", "stoolBarSquare");
            K("fridgeBig", "Big fridge", "Kitchen", 70, 2, 1, V(1.6f, 2.0f, 0.75f), "#F0F4F8", "kitchenFridgeLarge").Back(0.1f).Act(Fridge).Lv(3);
            K("fridgeMini", "Mini fridge", "Kitchen", 25, 1, 1, V(0.6f, 0.9f, 0.6f), "#F0F4F8", "kitchenFridgeSmall").Back(0.1f).Act(Fridge);
            K("microwave", "Microwave counter", "Kitchen", 28, 1, 1, V(1.0f, 0.95f, 0.65f), "#DADDE3", "kitchenCabinet").Top("kitchenMicrowave", V(0.55f, 0.32f, 0.4f), 0.95f).Back(0.17f)
                .Act(One("Heat a snack", NeedKind.Hunger, 0.45f, 6, PetPose.Eat, "Ding!", min: LifeStage.Kid)).Std(Counter);
            K("coffeeBar", "Cocoa bar", "Kitchen", 30, 1, 1, V(1.0f, 0.95f, 0.65f), "#8A6142", "kitchenCabinetDrawer").Top("kitchenCoffeeMachine", V(0.35f, 0.4f, 0.35f), 0.95f).Back(0.17f)
                .Act(One("Make hot cocoa", NeedKind.Comfort, 0.5f, 7, PetPose.Eat, "Warm and cozy!", min: LifeStage.Kid)).Std(Counter);
            K("blender", "Smoothie counter", "Kitchen", 26, 1, 1, V(1.0f, 0.95f, 0.65f), "#FF9EC0", "kitchenCabinet").Top("kitchenBlender", V(0.25f, 0.45f, 0.25f), 0.95f).Back(0.17f)
                .Act(One("Make a smoothie", NeedKind.Hunger, 0.5f, 7, PetPose.Eat, "Berry smoothie!", min: LifeStage.Kid)).Std(Counter);
            K("toaster", "Toast counter", "Kitchen", 22, 1, 1, V(1.0f, 0.95f, 0.65f), "#FFD36E", "kitchenCabinetDrawer").Top("toaster", V(0.3f, 0.25f, 0.2f), 0.95f).Back(0.17f)
                .Act(One("Make toast", NeedKind.Hunger, 0.35f, 5, PetPose.Eat, "Crunchy!")).Std(Counter);
            K("stoveElectric", "Electric stove", "Kitchen", 30, 1, 1, V(1.0f, 0.95f, 0.65f), "#3A3550", "kitchenStoveElectric").Back(0.17f)
                .Act(One("Cook a meal", NeedKind.Hunger, 0.8f, 10, PetPose.Stand, "Chef mode!", 8, LifeStage.Teen)).Std(Counter);
            K("tableRound", "Round table", "Kitchen", 22, 2, 2, V(1.3f, 0.8f, 1.3f), "#C08A5A", "tableRound");
            K("tableCloth", "Tablecloth table", "Kitchen", 24, 2, 1, V(1.6f, 0.8f, 0.9f), "#FFFFFF", "tableCloth");
            K("tableGlass", "Glass table", "Kitchen", 26, 2, 1, V(1.6f, 0.8f, 0.9f), "#CFE6FF", "tableGlass").Lv(4);
            K("tableFarm", "Farmhouse table", "Kitchen", 24, 2, 1, V(1.6f, 0.8f, 0.9f), "#C08A5A", "tableCrossCloth", "tableCross");
            K("chairCushion", "Cushion chair", "Kitchen", 10, 1, 1, V(0.55f, 1.0f, 0.55f), "#F2A1A8", "chairCushion");
            K("chairModern", "Modern chair", "Kitchen", 14, 1, 1, V(0.55f, 1.0f, 0.55f), "#E8D9C4", "chairModernCushion");
            K("chairFrame", "Frame chair", "Kitchen", 14, 1, 1, V(0.55f, 1.0f, 0.55f), "#4A4658", "chairModernFrameCushion");
            K("chairRound", "Round chair", "Kitchen", 12, 1, 1, V(0.55f, 1.0f, 0.55f), "#C08A5A", "chairRounded");

            // ----- Bedroom -----
            K("bedBunk", "Bunk bed", "Bedroom", 75, 1, 2, V(1.0f, 1.9f, 2.0f), "#A9754F", "bedBunk").Sit(0.45f).Act(Bed).Lv(4);
            K("bedSingle", "Single bed", "Bedroom", 40, 1, 2, V(1.0f, 1.0f, 2.0f), "#B9A4FF", "bedSingle").Sit(0.5f).Act(Bed);
            K("bedRose", "Rose bed", "Bedroom", 65, 2, 2, V(1.9f, 1.1f, 2.1f), "#F4B6C2", "bedDouble").Fab("#F4B6C2").Sit(0.62f).Back(0.05f).Act(Bed);
            K("bedMint", "Mint bed", "Bedroom", 65, 2, 2, V(1.9f, 1.1f, 2.1f), "#A8DCC8", "bedDouble").Fab("#A8DCC8").Sit(0.62f).Back(0.05f).Act(Bed);
            K("bedNavy", "Navy bed", "Bedroom", 65, 2, 2, V(1.9f, 1.1f, 2.1f), "#5464A0", "bedDouble").Fab("#5464A0").Sit(0.62f).Back(0.05f).Act(Bed);
            K("chest", "Chest of drawers", "Bedroom", 18, 1, 1, V(0.8f, 0.8f, 0.5f), "#B98A63", "cabinetBedDrawer").Back(0.2f);
            K("bedsideDrawers", "Bedside drawers", "Bedroom", 14, 1, 1, V(0.5f, 0.6f, 0.5f), "#B98A63", "cabinetBedDrawerTable");
            K("wardrobe", "Wardrobe", "Bedroom", 35, 1, 1, V(0.95f, 2.0f, 0.55f), "#A9754F", "bookcaseClosed").Back(0.2f)
                .Act(One("Try on clothes", NeedKind.Fun, 0.3f, 6, PetPose.Stand, "How do I look?"));
            K("pillowPink", "Floor pillow", "Bedroom", 6, 1, 1, V(0.6f, 0.25f, 0.6f), "#FF9EC0", "pillow").Fab("#FF9EC0")
                .Act(One("Flop down", NeedKind.Comfort, 0.35f, 6, PetPose.Sleep, "Fluffy!"));
            K("pillowBlue", "Blue pillow", "Bedroom", 6, 1, 1, V(0.6f, 0.25f, 0.6f), "#7FA8FF", "pillowBlue")
                .Act(One("Flop down", NeedKind.Comfort, 0.35f, 6, PetPose.Sleep, "Fluffy!"));
            K("pillowLong", "Long pillow", "Bedroom", 8, 2, 1, V(1.2f, 0.25f, 0.5f), "#7FA8FF", "pillowBlueLong", "pillowLong")
                .Act(One("Stretch out", NeedKind.Comfort, 0.4f, 7, PetPose.Sleep, "Ahhh."));
            K("rugMint", "Mint round rug", "Bedroom", 10, 2, 2, V(1.9f, 0f, 1.9f), "#A8DCC8", "rugRound").Fab("#A8DCC8").Flat();

            // ----- Bath -----
            K("shower", "Shower", "Bath", 45, 1, 1, V(0.95f, 2.2f, 0.95f), "#CFE6FF", "shower")
                .Act(One("Take a shower", NeedKind.Hygiene, 0.8f, 8, PetPose.Bathe, "La la la!", min: LifeStage.Kid));
            K("showerRound", "Round shower", "Bath", 50, 1, 1, V(0.95f, 2.2f, 0.95f), "#CFE6FF", "showerRound").Lv(3)
                .Act(One("Take a shower", NeedKind.Hygiene, 0.8f, 8, PetPose.Bathe, "La la la!", min: LifeStage.Kid));
            K("toiletSquare", "Modern toilet", "Bath", 24, 1, 1, V(0.5f, 0.9f, 0.75f), "#FFFFFF", "toiletSquare").Back(0.1f)
                .Act(One("Potty", NeedKind.Comfort, 0.4f, 5, PetPose.Sit, "Big kid potty!", min: LifeStage.Kid));
            K("sinkSquare", "Square sink", "Bath", 22, 1, 1, V(0.7f, 1.0f, 0.55f), "#FFFFFF", "bathroomSinkSquare").Back(0.18f)
                .Act(One("Wash up", NeedKind.Hygiene, 0.35f, 5, PetPose.Bathe, "Squeaky clean!"));
            K("bathCabinet", "Bath cabinet", "Bath", 14, 1, 1, V(0.7f, 0.9f, 0.45f), "#FFFFFF", "bathroomCabinetDrawer").Back(0.2f);
            K("vanity", "Vanity mirror", "Bath", 30, 1, 1, V(0.7f, 0.9f, 0.45f), "#CFE6FF", "bathroomCabinet").Top("bathroomMirror", V(0.6f, 0.7f, 0.1f), 0.9f).Back(0.2f)
                .Act(One("Brush fur", NeedKind.Hygiene, 0.3f, 6, PetPose.Stand, "Looking good!"));
            K("washerTower", "Washer tower", "Bath", 45, 1, 1, V(0.75f, 1.9f, 0.7f), "#F0F4F8", "washerDryerStacked").Back(0.12f);

            // ----- Play -----
            K("bigTeddy", "Giant teddy", "Play", 30, 1, 1, V(1.0f, 1.2f, 0.9f), "#C98F5E", "bear").Lv(2)
                .Act(One("Big bear hug", NeedKind.Social, 0.5f, 6, PetPose.Play, "Squeeze!"));
            K("toyBox", "Toy box", "Play", 8, 1, 1, V(0.6f, 0.5f, 0.6f), "#E2BC8E", "cardboardBoxOpen")
                .Act(One("Dig for toys", NeedKind.Fun, 0.35f, 6, PetPose.Play, "Where's my ball?"));
            K("speakerSmall", "Mini speaker", "Play", 12, 1, 1, V(0.35f, 0.5f, 0.35f), "#3A3550", "speakerSmall")
                .Act(One("Dance", NeedKind.Fun, 0.45f, 8, PetPose.Dance, "Dance party!"));
            K("fort", "Box fort", "Play", 16, 2, 2, V(1.8f, 1.2f, 1.8f), "#E2BC8E").Std(Fort)
                .Act(One("Play in the fort", NeedKind.Fun, 0.6f, 9, PetPose.Play, "My secret base!"));
            K("beanBag", "Bean bag", "Play", 18, 1, 1, V(0.9f, 0.6f, 0.9f), "#FF9F5A").Std(BeanBag).Sit(0.3f)
                .Act(One("Sink in", NeedKind.Comfort, 0.5f, 8, PetPose.Sit, "Squishy!"));
            K("ballPit", "Ball pit", "Play", 35, 2, 2, V(1.8f, 0.6f, 1.8f), "#7FD1FF").Std(BallPit).Lv(2)
                .Act(One("Jump in the ball pit", NeedKind.Fun, 0.7f, 9, PetPose.Play, "Wheee!"));
            K("rockingHorse", "Rocking horse", "Play", 22, 1, 1, V(0.9f, 0.9f, 0.4f), "#FFD36E").Std(RockingHorse)
                .Act(One("Ride the horse", NeedKind.Fun, 0.5f, 8, PetPose.Play, "Giddy up!", max: LifeStage.Kid));
            K("drums", "Drum kit", "Play", 40, 2, 1, V(1.4f, 1.0f, 0.9f), "#FF7FA6").Std(Drums).Job("musician")
                .Act(One("Play the drums", NeedKind.Fun, 0.6f, 9, PetPose.Play, "Ba-dum-tss!", 10));
            K("piano", "Keyboard piano", "Study", 45, 2, 1, V(1.4f, 0.9f, 0.5f), "#2C2350").Std(Piano).Job("musician")
                .Act(One("Play piano", NeedKind.Fun, 0.5f, 9, PetPose.Sit, "Plink plonk!", 10));

            // ----- Study -----
            K("bossDesk", "Boss desk", "Study", 55, 2, 2, V(1.7f, 0.8f, 1.7f), "#7A5538", "deskCorner").Job("boss")
                .Act(One("Make big plans", NeedKind.Fun, 0.4f, 8, PetPose.Read, "Let's grow the company!", 10));
            K("laptopDesk", "Laptop desk", "Study", 40, 2, 1, V(1.6f, 0.8f, 0.75f), "#C9A27E", "desk").Top("laptop", V(0.45f, 0.3f, 0.35f), 0.76f).Back(0.1f)
                .Act(One("Play video games", NeedKind.Fun, 0.5f, 9, PetPose.Sit, "Level up!", min: LifeStage.Kid));
            K("bookcaseLow", "Low bookcase", "Study", 18, 2, 1, V(1.6f, 0.9f, 0.45f), "#A9754F", "bookcaseOpenLow").Back(0.25f).Act(Books);
            K("bookCabinet", "Book cabinet", "Study", 30, 2, 1, V(1.8f, 2.0f, 0.45f), "#A9754F", "bookcaseClosedWide").Back(0.25f);
            K("coatStand", "Standing coat rack", "Study", 8, 1, 1, V(0.5f, 1.8f, 0.5f), "#8A6142", "coatRackStanding");
            K("scienceBench", "Science bench", "Study", 50, 2, 1, V(1.6f, 1.1f, 0.7f), "#3FA8A0").Std(ScienceBench).Job("scientist")
                .Act(One("Do an experiment", NeedKind.Fun, 0.5f, 9, PetPose.Read, "Eureka!", 10));
            K("proStove", "Chef's stove", "Kitchen", 60, 1, 1, V(1.0f, 0.95f, 0.65f), "#DADDE3", "kitchenStove").Top("hoodModern", V(0.9f, 0.6f, 0.5f), 1.6f).Back(0.17f).Job("chef")
                .Act(One("Cook a feast", NeedKind.Hunger, 1.0f, 11, PetPose.Stand, "A five-star meal!", 12, LifeStage.Teen)).Std(Counter);

            // ----- Decor -----
            K("plantLittle", "Little plant", "Decor", 5, 1, 1, V(0.4f, 0.5f, 0.4f), "#69B567", "plantSmall1").Act(Water).Std(Plant);
            K("succulent", "Succulent", "Decor", 5, 1, 1, V(0.4f, 0.5f, 0.4f), "#69B567", "plantSmall2").Act(Water).Std(Plant);
            K("fern", "Fern", "Decor", 6, 1, 1, V(0.45f, 0.6f, 0.45f), "#69B567", "plantSmall3").Act(Water).Std(Plant);
            K("bigPlant", "Big potted plant", "Decor", 10, 1, 1, V(0.7f, 1.5f, 0.7f), "#5FAE5A", "pottedPlant").Act(Water).Std(Plant);
            K("bookStack", "Book stack", "Decor", 5, 1, 1, V(0.45f, 0.3f, 0.35f), "#E46F5B", "books");
            K("boxes", "Moving boxes", "Decor", 4, 1, 1, V(0.6f, 0.5f, 0.6f), "#E2BC8E", "cardboardBoxClosed");
            K("trashcan", "Trash can", "Decor", 5, 1, 1, V(0.4f, 0.6f, 0.4f), "#8F8A85", "trashcan");
            K("doormat", "Doormat", "Decor", 3, 1, 1, V(0.9f, 0f, 0.6f), "#C08A5A", "rugDoormat").Flat();
            K("rugOval", "Oval rug", "Decor", 9, 2, 1, V(1.8f, 0f, 1.0f), "#D9CCF2", "rugRounded").Fab("#D9CCF2").Flat();
            K("rugSun", "Sunshine rug", "Decor", 9, 2, 2, V(1.9f, 0f, 1.9f), "#FFE3A3", "rugRound").Fab("#FFE3A3").Flat();
            K("starLamp", "Star lamp", "Decor", 15, 1, 1, V(0.4f, 1.2f, 0.4f), "#FFE7A8").Std(StarLamp);
            K("fishTank", "Fish tank", "Decor", 35, 2, 1, V(1.3f, 1.2f, 0.5f), "#6FD3FF").Std(FishTank).Lv(2)
                .Act(One("Watch the fish", NeedKind.Comfort, 0.4f, 7, PetPose.Sit, "Blub blub!"));
            K("holidayTree", "Holiday tree", "Decor", 25, 1, 1, V(1.0f, 2.0f, 1.0f), "#3F9B5A").Std(HolidayTree)
                .Act(One("Admire the tree", NeedKind.Fun, 0.35f, 6, PetPose.Sit, "So sparkly!")).Seasonal = true;
            K("giftPile", "Gift pile", "Decor", 10, 1, 1, V(0.8f, 0.5f, 0.8f), "#FF6B8A").Std(GiftPile).Seasonal = true;
            K("snowman", "Snowman", "Yard", 12, 1, 1, V(0.8f, 1.4f, 0.8f), "#FFFFFF").Std(Snowman)
                .Act(One("Hug the snowman", NeedKind.Fun, 0.3f, 5, PetPose.Play, "Brrr! Hi, friend!")).Seasonal = true;

            // ----- Yard -----
            K("gardenBench", "Garden bench", "Yard", 18, 2, 1, V(1.4f, 0.8f, 0.5f), "#A9754F", "bench").Sit(0.4f).Act(Seat);
            K("cushionBench", "Cushion bench", "Yard", 22, 2, 1, V(1.4f, 0.8f, 0.5f), "#F2A1A8", "benchCushion").Sit(0.4f).Act(Seat);
            K("patioTable", "Patio table", "Yard", 20, 2, 2, V(1.3f, 0.8f, 1.3f), "#FFFFFF", "tableRound")
                .Act(One("Have a picnic lunch", NeedKind.Hunger, 0.4f, 8, PetPose.Eat, "Yum, outside!"));
            K("patioChair", "Patio chair", "Yard", 8, 1, 1, V(0.55f, 1.0f, 0.55f), "#FFFFFF", "chairRounded");
            K("yardLamp", "Yard lamp", "Yard", 10, 1, 1, V(0.45f, 1.7f, 0.45f), "#FFE7A8", "lampSquareFloor").Std(Lamp);
            K("blanket", "Picnic blanket", "Yard", 10, 2, 2, V(1.9f, 0f, 1.9f), "#FF6B6B", "rugSquare").Fab("#FF6B6B").Flat()
                .Act(One("Lie in the sun", NeedKind.Comfort, 0.4f, 8, PetPose.Sleep, "Warm sun..."));
            K("swing", "Swing set", "Yard", 45, 3, 2, V(2.6f, 2.0f, 1.4f), "#FF9F5A").Std(SwingSet)
                .Act(i => { i.Add("Swing high", NeedKind.Fun, 0.7f, 9, PetPose.Play, "Higher!"); i.With(min: LifeStage.Kid); i.Add("Gentle swing", NeedKind.Comfort, 0.5f, 8, PetPose.Sit, "Wheee..."); i.With(max: LifeStage.Baby); });
            K("sandbox", "Sandbox", "Yard", 25, 2, 2, V(1.8f, 0.4f, 1.8f), "#F2D49B").Std(Sandbox)
                .Act(One("Build a sandcastle", NeedKind.Fun, 0.55f, 9, PetPose.Play, "A castle!"));
            K("pool", "Splash pool", "Yard", 35, 2, 2, V(1.8f, 0.45f, 1.8f), "#6FD3FF").Std(Pool)
                .Act(One("Splash around", NeedKind.Fun, 0.6f, 9, PetPose.Bathe, "Splash!"));
            K("petHouse", "Pet house", "Yard", 40, 2, 2, V(1.4f, 1.4f, 1.4f), "#E46F5B").Std(PetHouse)
                .Act(One("Nap in the pet house", NeedKind.Energy, 0.6f, 12, PetPose.Sleep, "My own house!"));
            K("trampoline", "Trampoline", "Yard", 40, 2, 2, V(1.8f, 0.6f, 1.8f), "#7C5CFF").Std(Trampoline).Lv(4)
                .Act(One("Bounce", NeedKind.Fun, 0.8f, 9, PetPose.Play, "Boing boing!", min: LifeStage.Kid));
            K("hammock", "Hammock", "Yard", 35, 3, 1, V(2.6f, 1.2f, 0.9f), "#FFD36E").Std(Hammock).Lv(5)
                .Act(One("Nap in the hammock", NeedKind.Energy, 0.6f, 12, PetPose.Sleep, "Sway, sway..."));
            K("grill", "BBQ grill", "Yard", 30, 1, 1, V(0.8f, 1.1f, 0.6f), "#3A3550").Std(Grill).Lv(7)
                .Act(One("Grill burgers", NeedKind.Hunger, 0.8f, 10, PetPose.Stand, "Sizzle!", 8, LifeStage.Teen));
            K("birdbath", "Bird bath", "Yard", 12, 1, 1, V(0.7f, 0.9f, 0.7f), "#D8D2C8").Std(BirdBath)
                .Act(One("Watch the birds", NeedKind.Fun, 0.3f, 6, PetPose.Sit, "Tweet tweet!"));
            K("flowerPots", "Flower pots", "Yard", 6, 1, 1, V(0.8f, 0.6f, 0.8f), "#FF9EC0").Std(FlowerPots).Act(Water);
            K("lantern", "Garden lantern", "Yard", 8, 1, 1, V(0.4f, 0.9f, 0.4f), "#FFE7A8").Std(Lantern);
            K("gnome", "Garden gnome", "Yard", 6, 1, 1, V(0.4f, 0.6f, 0.4f), "#E46F5B").Std(Gnome);
            K("fountain", "Fountain", "Yard", 60, 2, 2, V(1.8f, 1.4f, 1.8f), "#D8D2C8").Std(Fountain).Lv(5)
                .Act(One("Make a wish", NeedKind.Fun, 0.35f, 6, PetPose.Stand, "I wish..."));
            K("campfire", "Campfire", "Yard", 30, 2, 2, V(1.4f, 0.7f, 1.4f), "#FF9F5A").Std(Campfire).Job("ranger")
                .Act(One("Roast marshmallows", NeedKind.Fun, 0.6f, 9, PetPose.Sit, "Gooey!", 10));
            K("tent", "Tent", "Yard", 45, 2, 2, V(1.8f, 1.4f, 1.8f), "#5FAE5A").Std(Tent).Job("ranger")
                .Act(One("Camp out", NeedKind.Energy, 0.7f, 12, PetPose.Sleep, "Under the stars..."));
            K("telescope", "Telescope", "Yard", 40, 1, 1, V(0.8f, 1.4f, 0.8f), "#4A4658").Std(Telescope).Job("scientist")
                .Act(One("Look at the stars", NeedKind.Fun, 0.55f, 8, PetPose.Stand, "A shooting star!", 10));
            K("stage", "Little stage", "Yard", 50, 3, 2, V(2.6f, 1.6f, 1.6f), "#2C2350").Std(Stage).Job("musician")
                .Act(One("Put on a show", NeedKind.Social, 0.6f, 10, PetPose.Dance, "Thank you, thank you!", 10));
            K("herbGarden", "Herb planter", "Yard", 20, 2, 1, V(1.6f, 0.6f, 0.7f), "#7A5538").Std(Planter).Job("chef")
                .Act(One("Pick fresh herbs", NeedKind.Hunger, 0.3f, 6, PetPose.Stand, "Smells good!", 8));
            K("fancyFountain", "Golden statue", "Yard", 80, 1, 1, V(0.9f, 1.8f, 0.9f), "#FFD45C").Std(Statue).Job("boss")
                .Act(One("Admire the statue", NeedKind.Fun, 0.3f, 6, PetPose.Stand, "That's me!"));
        }

        /// Why a piece is still locked, or null when it can be bought.
        public static string LockReason(BuildItem item, Progress p)
        {
            if (item.MinLevel > 0 && p.level < item.MinLevel) return "Level " + item.MinLevel;
            if (!string.IsNullOrEmpty(item.Career))
            {
                var job = Careers.Get(item.Career);
                bool promoted = (p.career == item.Career && p.careerLevel >= 2) || p.HasFirst("promo-" + item.Career + "-2");
                if (!promoted) return job != null ? job.Name + " promo" : "Job";
            }
            return null;
        }

        /// Tints a model's fabric and wood, keeping its other parts as they are.
        public static void Paint(GameObject go, BuildItem item)
        {
            if (!item.Fabric.HasValue && !item.Wood.HasValue) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.ToLowerInvariant();
                    Color? to = null;
                    if (item.Fabric.HasValue && n.StartsWith("carpet") && !n.Contains("white"))
                        to = n.Contains("dark") ? item.Fabric.Value * 0.82f : item.Fabric.Value;
                    else if (item.Wood.HasValue && n.StartsWith("wood"))
                        to = n.Contains("dark") ? item.Wood.Value * 0.8f : item.Wood.Value;
                    if (!to.HasValue) continue;
                    var copy = new Material(mats[i]) { name = mats[i].name + " painted" };
                    var c = to.Value; c.a = 1;
                    copy.color = c;
                    mats[i] = copy;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        // ---------- Stand-ins for pieces the furniture pack doesn't have ----------

        static void Fort(Transform h)
        {
            var box = M("#E2BC8E", 0.1f);
            Shapes.RoundedBox(h, V(-0.45f, 0.35f, -0.3f), V(0.8f, 0.7f, 0.8f), box, "Box", false, 0.03f);
            Shapes.RoundedBox(h, V(0.45f, 0.35f, -0.3f), V(0.8f, 0.7f, 0.8f), box, "Box", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.95f, -0.3f), V(1.0f, 0.5f, 0.8f), M("#D4A877", 0.1f), "Top box", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.32f, 0.1f), V(0.5f, 0.55f, 0.02f), M("#5B4636", 0.1f), "Door", false, 0.02f);
            Shapes.Cylinder(h, V(0.3f, 1.4f, -0.3f), V(0.03f, 0.25f, 0.03f), M("#8A6142"), "Pole");
            Shapes.RoundedBox(h, V(0.45f, 1.55f, -0.3f), V(0.3f, 0.2f, 0.02f), M("#FF6B8A"), "Flag", false, 0.01f);
        }

        static void BeanBag(Transform h)
        {
            var b = Shapes.Ball(h, V(0, 0.3f, 0), 0.85f, M("#FF9F5A", 0.15f), "Bag");
            b.transform.localScale = V(0.9f, 0.6f, 0.9f);
            var back = Shapes.Ball(h, V(0, 0.5f, -0.25f), 0.6f, M("#FF9F5A", 0.15f), "Back");
            back.transform.localScale = V(0.75f, 0.55f, 0.4f);
        }

        static void BallPit(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.25f, 0), V(1.8f, 0.5f, 1.8f), M("#FFFFFF", 0.2f), "Wall", false, 0.2f);
            string[] colors = { "#FF6B8A", "#FFD45C", "#6FD3FF", "#8BE07A", "#B9A4FF" };
            for (int x = 0; x < 6; x++)
                for (int z = 0; z < 6; z++)
                    Shapes.Ball(h, V(-0.65f + x * 0.26f + (z % 2) * 0.08f, 0.52f, -0.65f + z * 0.26f), 0.24f, M(colors[(x * 3 + z) % colors.Length], 0.5f), "Ball");
        }

        static void RockingHorse(Transform h)
        {
            var wood = M("#FFD36E", 0.3f);
            Shapes.RoundedBox(h, V(-0.15f, 0.06f, 0), V(0.9f, 0.08f, 0.08f), M("#C98F5E"), "Rocker", false, 0.04f);
            Shapes.RoundedBox(h, V(0.15f, 0.06f, 0), V(0.9f, 0.08f, 0.08f), M("#C98F5E"), "Rocker", false, 0.04f).transform.localRotation = Quaternion.Euler(0, 90, 0);
            Shapes.RoundedBox(h, V(0, 0.45f, 0), V(0.3f, 0.3f, 0.7f), wood, "Body", false, 0.12f);
            Shapes.RoundedBox(h, V(0, 0.75f, 0.32f), V(0.22f, 0.35f, 0.25f), wood, "Head", false, 0.1f);
            Shapes.RoundedBox(h, V(0, 0.8f, 0.2f), V(0.08f, 0.35f, 0.12f), M("#E46F5B"), "Mane", false, 0.03f);
            Shapes.Cylinder(h, V(0, 0.25f, 0), V(0.06f, 0.18f, 0.06f), M("#C98F5E"), "Post");
        }

        static void Drums(Transform h)
        {
            var shell = M("#FF7FA6", 0.5f);
            var skin = M("#FFFFFF", 0.2f);
            Shapes.Cylinder(h, V(0, 0.32f, -0.1f), V(0.55f, 0.28f, 0.55f), shell, "Bass").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.Cylinder(h, V(-0.45f, 0.6f, 0.15f), V(0.32f, 0.08f, 0.32f), skin, "Snare");
            Shapes.Cylinder(h, V(0.45f, 0.65f, 0.1f), V(0.3f, 0.1f, 0.3f), shell, "Tom");
            Shapes.Cylinder(h, V(-0.6f, 0.5f, -0.25f), V(0.02f, 0.5f, 0.02f), M("#8F8A85", 0.8f), "Stand");
            Shapes.Cylinder(h, V(-0.6f, 1.0f, -0.25f), V(0.4f, 0.01f, 0.4f), M("#FFD45C", 0.8f), "Cymbal");
        }

        static void Piano(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.75f, 0), V(1.4f, 0.12f, 0.4f), M("#2C2350", 0.6f), "Body", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.82f, 0.08f), V(1.3f, 0.03f, 0.18f), M("#FFFFFF", 0.4f), "Keys", false, 0.01f);
            for (int i = 0; i < 9; i++) Shapes.RoundedBox(h, V(-0.56f + i * 0.14f, 0.85f, 0.04f), V(0.05f, 0.03f, 0.1f), M("#1E1A2A", 0.4f), "Black key", false, 0.005f);
            Shapes.Cylinder(h, V(-0.6f, 0.35f, 0), V(0.03f, 0.35f, 0.03f), M("#8F8A85", 0.7f), "Leg");
            Shapes.Cylinder(h, V(0.6f, 0.35f, 0), V(0.03f, 0.35f, 0.03f), M("#8F8A85", 0.7f), "Leg");
        }

        static void ScienceBench(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.45f, 0), V(1.6f, 0.9f, 0.65f), M("#FFFFFF", 0.3f), "Bench", false, 0.04f);
            Shapes.RoundedBox(h, V(0, 0.92f, 0), V(1.65f, 0.05f, 0.7f), M("#3FA8A0", 0.5f), "Top", false, 0.02f);
            string[] colors = { "#FF6B8A", "#6FD3FF", "#8BE07A" };
            for (int i = 0; i < 3; i++)
            {
                Shapes.Ball(h, V(-0.5f + i * 0.45f, 1.06f, 0), 0.2f, Shapes.Glow(Shapes.Hex(colors[i])), "Flask");
                Shapes.Cylinder(h, V(-0.5f + i * 0.45f, 1.2f, 0), V(0.05f, 0.07f, 0.05f), M("#FFFFFF", 0.8f), "Neck");
            }
        }

        static void StarLamp(Transform h)
        {
            Shapes.Cylinder(h, V(0, 0.03f, 0), V(0.3f, 0.03f, 0.3f), M("#B9A4FF", 0.4f), "Foot");
            Shapes.Cylinder(h, V(0, 0.5f, 0), V(0.03f, 0.48f, 0.03f), M("#B9A4FF", 0.4f), "Pole");
            Shapes.Ball(h, V(0, 1.05f, 0), 0.3f, Shapes.Glow(Shapes.Hex("#FFE7A8")), "Glow");
        }

        static void FishTank(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.35f, 0), V(1.25f, 0.7f, 0.45f), M("#8A6142"), "Stand", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.95f, 0), V(1.2f, 0.5f, 0.42f), Shapes.Glow(Shapes.Hex("#9FE3FF")), "Water", false, 0.02f);
            Shapes.Ball(h, V(-0.25f, 0.98f, 0.12f), 0.12f, M("#FF9F5A", 0.6f), "Fish");
            Shapes.Ball(h, V(0.2f, 0.9f, 0.12f), 0.1f, M("#FFD45C", 0.6f), "Fish");
            Shapes.RoundedBox(h, V(0, 0.75f, 0), V(1.15f, 0.08f, 0.38f), M("#F2D49B"), "Sand", false, 0.02f);
        }

        static void HolidayTree(Transform h)
        {
            Shapes.Cylinder(h, V(0, 0.15f, 0), V(0.3f, 0.15f, 0.3f), M("#C0392B"), "Pot");
            var green = M("#3F9B5A", 0.2f);
            for (int i = 0; i < 3; i++)
            {
                var tier = Shapes.Ball(h, V(0, 0.65f + i * 0.4f, 0), 0.95f - i * 0.25f, green, "Tier");
                tier.transform.localScale = V(0.95f - i * 0.25f, 0.55f, 0.95f - i * 0.25f);
            }
            string[] colors = { "#FF6B8A", "#FFD45C", "#6FD3FF", "#FFFFFF" };
            for (int i = 0; i < 10; i++)
            {
                float a = i * 2.1f, y = 0.6f + (i % 5) * 0.2f, rad = 0.42f - (i % 5) * 0.06f;
                Shapes.Ball(h, V(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad), 0.09f, Shapes.Glow(Shapes.Hex(colors[i % colors.Length])), "Light");
            }
            Shapes.Ball(h, V(0, 1.82f, 0), 0.18f, Shapes.Glow(Shapes.Hex("#FFE08A")), "Star");
        }

        static void GiftPile(Transform h)
        {
            Shapes.RoundedBox(h, V(-0.15f, 0.18f, 0), V(0.4f, 0.36f, 0.4f), M("#FF6B8A"), "Gift", false, 0.03f);
            Shapes.RoundedBox(h, V(0.22f, 0.13f, 0.1f), V(0.3f, 0.26f, 0.3f), M("#6FD3FF"), "Gift", false, 0.03f);
            Shapes.RoundedBox(h, V(0.05f, 0.45f, 0.02f), V(0.25f, 0.2f, 0.25f), M("#8BE07A"), "Gift", false, 0.03f);
            Shapes.RoundedBox(h, V(-0.15f, 0.18f, 0), V(0.06f, 0.37f, 0.41f), M("#FFD45C"), "Ribbon", false, 0.01f);
        }

        static void Snowman(Transform h)
        {
            var snow = M("#FFFFFF", 0.3f);
            Shapes.Ball(h, V(0, 0.35f, 0), 0.7f, snow, "Base");
            Shapes.Ball(h, V(0, 0.85f, 0), 0.5f, snow, "Middle");
            Shapes.Ball(h, V(0, 1.2f, 0), 0.36f, snow, "Head");
            Shapes.Cylinder(h, V(0, 1.2f, 0.2f), V(0.04f, 0.08f, 0.04f), M("#FF9F5A"), "Nose").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.RoundedBox(h, V(0, 1.02f, 0), V(0.42f, 0.08f, 0.42f), M("#E46F5B"), "Scarf", false, 0.03f);
        }

        static void SwingSet(Transform h)
        {
            var frame = M("#FF9F5A", 0.4f);
            foreach (float x in new[] { -1.2f, 1.2f })
            {
                Shapes.Cylinder(h, V(x, 1.0f, -0.4f), V(0.06f, 1.0f, 0.06f), frame, "Leg").transform.localRotation = Quaternion.Euler(-20, 0, 0);
                Shapes.Cylinder(h, V(x, 1.0f, 0.4f), V(0.06f, 1.0f, 0.06f), frame, "Leg").transform.localRotation = Quaternion.Euler(20, 0, 0);
            }
            Shapes.Cylinder(h, V(0, 1.92f, 0), V(0.06f, 1.25f, 0.06f), frame, "Bar").transform.localRotation = Quaternion.Euler(0, 0, 90);
            foreach (float x in new[] { -0.5f, 0.5f })
            {
                Shapes.Cylinder(h, V(x - 0.18f, 1.25f, 0), V(0.012f, 0.65f, 0.012f), M("#8F8A85", 0.7f), "Rope");
                Shapes.Cylinder(h, V(x + 0.18f, 1.25f, 0), V(0.012f, 0.65f, 0.012f), M("#8F8A85", 0.7f), "Rope");
                Shapes.RoundedBox(h, V(x, 0.58f, 0), V(0.45f, 0.05f, 0.22f), M("#7C5CFF"), "Seat", false, 0.02f);
            }
        }

        static void Sandbox(Transform h)
        {
            var wood = M("#C98F5E", 0.2f);
            Shapes.RoundedBox(h, V(0, 0.15f, -0.85f), V(1.8f, 0.3f, 0.12f), wood, "Side", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.15f, 0.85f), V(1.8f, 0.3f, 0.12f), wood, "Side", false, 0.03f);
            Shapes.RoundedBox(h, V(-0.85f, 0.15f, 0), V(0.12f, 0.3f, 1.8f), wood, "Side", false, 0.03f);
            Shapes.RoundedBox(h, V(0.85f, 0.15f, 0), V(0.12f, 0.3f, 1.8f), wood, "Side", false, 0.03f);
            Shapes.RoundedBox(h, V(0, 0.18f, 0), V(1.6f, 0.1f, 1.6f), M("#F2D49B", 0.05f), "Sand", false, 0.03f);
            Shapes.Cylinder(h, V(0.3f, 0.32f, 0.2f), V(0.18f, 0.12f, 0.18f), M("#FF6B8A"), "Bucket");
            var castle = Shapes.Ball(h, V(-0.35f, 0.3f, -0.2f), 0.35f, M("#E8C98A", 0.05f), "Castle");
            castle.transform.localScale = V(0.4f, 0.3f, 0.4f);
        }

        static void Pool(Transform h)
        {
            Shapes.Cylinder(h, V(0, 0.2f, 0), V(1.75f, 0.2f, 1.75f), M("#FF9EC0", 0.5f), "Ring");
            Shapes.Cylinder(h, V(0, 0.36f, 0), V(1.5f, 0.05f, 1.5f), Shapes.Glow(Shapes.Hex("#8FDcFF")), "Water");
            Shapes.Ball(h, V(0.35f, 0.45f, 0.2f), 0.3f, M("#FFD45C", 0.6f), "Duck");
        }

        static void PetHouse(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.45f, 0), V(1.2f, 0.9f, 1.2f), M("#FFF1E0", 0.2f), "Walls", false, 0.05f);
            var roofL = Shapes.RoundedBox(h, V(-0.33f, 1.1f, 0), V(0.8f, 0.08f, 1.35f), M("#E46F5B", 0.3f), "Roof", false, 0.03f);
            roofL.transform.localRotation = Quaternion.Euler(0, 0, 40);
            var roofR = Shapes.RoundedBox(h, V(0.33f, 1.1f, 0), V(0.8f, 0.08f, 1.35f), M("#E46F5B", 0.3f), "Roof", false, 0.03f);
            roofR.transform.localRotation = Quaternion.Euler(0, 0, -40);
            Shapes.RoundedBox(h, V(0, 0.32f, 0.6f), V(0.5f, 0.6f, 0.03f), M("#4A3A30", 0.1f), "Door", false, 0.2f);
            Shapes.RoundedBox(h, V(0, 0.8f, 0.61f), V(0.4f, 0.12f, 0.02f), M("#7C5CFF"), "Name", false, 0.02f);
        }

        static void Trampoline(Transform h)
        {
            Shapes.Cylinder(h, V(0, 0.5f, 0), V(1.75f, 0.04f, 1.75f), M("#7C5CFF", 0.4f), "Frame");
            Shapes.Cylinder(h, V(0, 0.52f, 0), V(1.5f, 0.03f, 1.5f), M("#2C2350", 0.1f), "Mat");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + 0.78f;
                Shapes.Cylinder(h, V(Mathf.Cos(a) * 0.78f, 0.25f, Mathf.Sin(a) * 0.78f), V(0.05f, 0.25f, 0.05f), M("#8F8A85", 0.7f), "Leg");
            }
        }

        static void Hammock(Transform h)
        {
            var wood = M("#8A6142");
            Shapes.Cylinder(h, V(-1.2f, 0.6f, 0), V(0.06f, 0.6f, 0.06f), wood, "Post");
            Shapes.Cylinder(h, V(1.2f, 0.6f, 0), V(0.06f, 0.6f, 0.06f), wood, "Post");
            var bed = Shapes.Ball(h, V(0, 0.6f, 0), 1.0f, M("#FFD36E", 0.1f), "Hammock");
            bed.transform.localScale = V(2.2f, 0.25f, 0.75f);
        }

        static void Grill(Transform h)
        {
            Shapes.Ball(h, V(0, 0.8f, 0), 0.6f, M("#3A3550", 0.6f), "Kettle").transform.localScale = V(0.6f, 0.45f, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.09f;
                Shapes.Cylinder(h, V(Mathf.Cos(a) * 0.18f, 0.35f, Mathf.Sin(a) * 0.18f), V(0.03f, 0.35f, 0.03f), M("#8F8A85", 0.7f), "Leg");
            }
            Shapes.Cylinder(h, V(0, 1.05f, 0), V(0.05f, 0.03f, 0.05f), M("#8F8A85", 0.7f), "Handle");
        }

        static void BirdBath(Transform h)
        {
            var stone = M("#D8D2C8", 0.2f);
            Shapes.Cylinder(h, V(0, 0.05f, 0), V(0.4f, 0.05f, 0.4f), stone, "Foot");
            Shapes.Cylinder(h, V(0, 0.4f, 0), V(0.12f, 0.35f, 0.12f), stone, "Pillar");
            Shapes.Cylinder(h, V(0, 0.8f, 0), V(0.65f, 0.06f, 0.65f), stone, "Bowl");
            Shapes.Cylinder(h, V(0, 0.84f, 0), V(0.55f, 0.02f, 0.55f), Shapes.Glow(Shapes.Hex("#9FE3FF")), "Water");
            Shapes.Ball(h, V(0.2f, 0.92f, 0), 0.12f, M("#6FB7FF"), "Bird");
        }

        static void FlowerPots(Transform h)
        {
            string[] petals = { "#FF9EC0", "#FFD45C", "#B9A4FF" };
            for (int i = 0; i < 3; i++)
            {
                var p = V(-0.22f + i * 0.22f, 0, (i % 2) * 0.15f - 0.05f);
                Shapes.Cylinder(h, p + V(0, 0.12f, 0), V(0.18f, 0.12f, 0.18f), M("#D98B5F"), "Pot");
                Shapes.Ball(h, p + V(0, 0.32f, 0), 0.22f, M(petals[i], 0.3f), "Flowers");
            }
        }

        static void Lantern(Transform h)
        {
            Shapes.Cylinder(h, V(0, 0.35f, 0), V(0.04f, 0.35f, 0.04f), M("#4A4658", 0.6f), "Post");
            Shapes.RoundedBox(h, V(0, 0.8f, 0), V(0.22f, 0.25f, 0.22f), Shapes.Glow(Shapes.Hex("#FFE7A8")), "Light", false, 0.04f);
            Shapes.RoundedBox(h, V(0, 0.96f, 0), V(0.28f, 0.06f, 0.28f), M("#4A4658", 0.6f), "Cap", false, 0.02f);
        }

        static void Gnome(Transform h)
        {
            Shapes.Ball(h, V(0, 0.15f, 0), 0.3f, M("#6FB7FF"), "Body");
            Shapes.Ball(h, V(0, 0.33f, 0), 0.2f, M("#F7C6A3"), "Face");
            Shapes.Ball(h, V(0, 0.27f, 0.06f), 0.18f, M("#FFFFFF"), "Beard");
            var hat = Shapes.Cylinder(h, V(0, 0.47f, 0), V(0.16f, 0.12f, 0.16f), M("#E46F5B"), "Hat");
        }

        static void Fountain(Transform h)
        {
            var stone = M("#D8D2C8", 0.2f);
            Shapes.Cylinder(h, V(0, 0.2f, 0), V(1.7f, 0.2f, 1.7f), stone, "Basin");
            Shapes.Cylinder(h, V(0, 0.38f, 0), V(1.5f, 0.03f, 1.5f), Shapes.Glow(Shapes.Hex("#9FE3FF")), "Water");
            Shapes.Cylinder(h, V(0, 0.7f, 0), V(0.15f, 0.35f, 0.15f), stone, "Pillar");
            Shapes.Cylinder(h, V(0, 1.05f, 0), V(0.6f, 0.05f, 0.6f), stone, "Top bowl");
            Shapes.Ball(h, V(0, 1.25f, 0), 0.25f, Shapes.Glow(Shapes.Hex("#CFF1FF")), "Spout");
        }

        static void Campfire(Transform h)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Shapes.Ball(h, V(Mathf.Cos(a) * 0.55f, 0.1f, Mathf.Sin(a) * 0.55f), 0.25f, M("#9C948A", 0.2f), "Stone");
            }
            Shapes.Cylinder(h, V(0, 0.1f, 0), V(0.06f, 0.35f, 0.06f), M("#7A5538"), "Log").transform.localRotation = Quaternion.Euler(90, 30, 0);
            Shapes.Cylinder(h, V(0, 0.1f, 0), V(0.06f, 0.35f, 0.06f), M("#7A5538"), "Log").transform.localRotation = Quaternion.Euler(90, -50, 0);
            Shapes.Ball(h, V(0, 0.3f, 0), 0.35f, Shapes.Glow(Shapes.Hex("#FF9F3A")), "Fire");
            Shapes.Ball(h, V(0, 0.48f, 0), 0.2f, Shapes.Glow(Shapes.Hex("#FFE08A")), "Flame");
        }

        static void Tent(Transform h)
        {
            var cloth = M("#5FAE5A", 0.2f);
            var left = Shapes.RoundedBox(h, V(-0.4f, 0.6f, 0), V(1.1f, 0.06f, 1.6f), cloth, "Side", false, 0.02f);
            left.transform.localRotation = Quaternion.Euler(0, 0, 55);
            var right = Shapes.RoundedBox(h, V(0.4f, 0.6f, 0), V(1.1f, 0.06f, 1.6f), cloth, "Side", false, 0.02f);
            right.transform.localRotation = Quaternion.Euler(0, 0, -55);
            Shapes.RoundedBox(h, V(0, 0.4f, 0.8f), V(0.5f, 0.75f, 0.02f), M("#FFD36E", 0.1f), "Door", false, 0.1f);
        }

        static void Telescope(Transform h)
        {
            var metal = M("#8F8A85", 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.09f;
                Shapes.Cylinder(h, V(Mathf.Cos(a) * 0.2f, 0.45f, Mathf.Sin(a) * 0.2f), V(0.025f, 0.45f, 0.025f), metal, "Leg");
            }
            var tube = Shapes.Cylinder(h, V(0, 1.05f, 0.1f), V(0.12f, 0.4f, 0.12f), M("#4A4658", 0.6f), "Tube");
            tube.transform.localRotation = Quaternion.Euler(55, 0, 0);
        }

        static void Stage(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.2f, 0), V(2.6f, 0.4f, 1.5f), M("#2C2350", 0.4f), "Platform", false, 0.05f);
            Shapes.RoundedBox(h, V(0, 0.42f, 0.4f), V(2.4f, 0.04f, 0.5f), M("#FF7FA6", 0.3f), "Edge", false, 0.02f);
            Shapes.Cylinder(h, V(0, 0.9f, 0.1f), V(0.02f, 0.5f, 0.02f), M("#8F8A85", 0.8f), "Mic stand");
            Shapes.Ball(h, V(0, 1.42f, 0.1f), 0.1f, M("#3A3550", 0.6f), "Mic");
            Shapes.Ball(h, V(-1.1f, 1.4f, -0.6f), 0.25f, Shapes.Glow(Shapes.Hex("#FFD45C")), "Spotlight");
            Shapes.Ball(h, V(1.1f, 1.4f, -0.6f), 0.25f, Shapes.Glow(Shapes.Hex("#6FD3FF")), "Spotlight");
        }

        static void Planter(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.25f, 0), V(1.5f, 0.5f, 0.6f), M("#7A5538", 0.1f), "Box", false, 0.04f);
            for (int i = 0; i < 5; i++) Shapes.Ball(h, V(-0.6f + i * 0.3f, 0.6f, 0), 0.3f, M(i % 2 == 0 ? "#5FAE5A" : "#7ACB5A", 0.3f), "Herb");
        }

        static void Statue(Transform h)
        {
            Shapes.RoundedBox(h, V(0, 0.3f, 0), V(0.8f, 0.6f, 0.8f), M("#D8D2C8", 0.3f), "Base", false, 0.04f);
            var gold = M("#FFD45C", 0.85f);
            Shapes.Ball(h, V(0, 0.95f, 0), 0.6f, gold, "Body");
            Shapes.Ball(h, V(0, 1.45f, 0.05f), 0.45f, gold, "Head");
            Shapes.Ball(h, V(-0.15f, 1.68f, 0), 0.15f, gold, "Ear");
            Shapes.Ball(h, V(0.15f, 1.68f, 0), 0.15f, gold, "Ear");
        }
    }
}
