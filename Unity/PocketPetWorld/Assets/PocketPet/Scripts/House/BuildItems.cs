using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One thing you can buy in build mode: what it's called, what it costs in bricks,
    /// how many floor tiles it takes, which models to try, and what the pet can do with it.
    public class BuildItem
    {
        public string Id, Name, Category;
        public int Cost;
        public int W = 1, D = 1;             // tiles across and deep, before turning
        public Vector3 Size;                 // the model's size in meters
        public string[] Models;
        public float Push;                   // how far to slide it toward its back edge
        public bool Blocks = true;           // rugs don't block walking
        public float SitHeight = -1;         // if set, the pet climbs on to use it
        public Action<Interactable> Actions; // what the pet can do with it
        public Action<Transform> StandIn;    // a nicer stand-in when no model is found
        public Color Tint = new Color(0.86f, 0.82f, 0.92f);
        public string[] Topper;              // a second model set on top (a TV on its stand)
        public Vector3 TopperSize;
        public float TopperHeight;
        public Color? Fabric;                // repaints the model's fabric
        public Color? Wood;                  // repaints the model's wood
        public int MinLevel;                 // unlocks when the pet reaches this level
        public string Career;                // unlocks with a promotion in this career
        public bool Seasonal;                // a holiday piece

        // Small helpers so the long catalog stays readable.
        public BuildItem Sit(float h) { SitHeight = h; return this; }
        public BuildItem Act(Action<Interactable> a) { Actions = a; return this; }
        public BuildItem Fab(string hex) { Fabric = Shapes.Hex(hex); Tint = Fabric.Value; return this; }
        public BuildItem Lv(int level) { MinLevel = level; return this; }
        public BuildItem Job(string career) { Career = career; return this; }
        public BuildItem Top(string model, Vector3 size, float height) { Topper = new[] { model }; TopperSize = size; TopperHeight = height; return this; }
        public BuildItem Flat() { Blocks = false; return this; }
        public BuildItem Back(float push) { Push = push; return this; }
        public BuildItem Std(Action<Transform> standIn) { StandIn = standIn; return this; }
    }

    public static partial class BuildItems
    {
        public static readonly string[] Categories = { "Living", "Kitchen", "Bedroom", "Bath", "Play", "Study", "Decor", "Yard" };
        public static readonly List<BuildItem> All = new List<BuildItem>();
        static readonly Dictionary<string, BuildItem> byId = new Dictionary<string, BuildItem>();

        public static BuildItem Get(string id) => byId.TryGetValue(id, out var item) ? item : null;

        static BuildItem Add(BuildItem item)
        {
            All.Add(item);
            byId[item.Id] = item;
            return item;
        }

        static Color C(string hex) => Shapes.Hex(hex);

        static BuildItems()
        {
            // ----- Living -----
            Add(new BuildItem { Id = "sofa", Name = "Sofa", Category = "Living", Cost = 40, W = 2, D = 1, Size = new Vector3(2.0f, 0.95f, 0.95f), Push = 0.02f, SitHeight = 0.42f, Tint = C("#9DB7E8"),
                Models = new[] { "loungeSofa", "loungeDesignSofa", "sofa" },
                Actions = i => i.Add("Watch TV", NeedKind.Fun, 0.45f, 9, PetPose.Sit, "Ooh, my show!").Add("Nap", NeedKind.Comfort, 0.6f, 10, PetPose.Sleep, "Just resting my eyes..."),
                StandIn = Sofa });
            Add(new BuildItem { Id = "tv", Name = "TV", Category = "Living", Cost = 50, W = 2, D = 1, Size = new Vector3(1.8f, 1.35f, 0.5f), Push = 0.2f, Tint = C("#3A3550"),
                Models = new[] { "cabinetTelevision", "cabinetTelevisionDoors" },
                Topper = new[] { "televisionModern", "televisionVintage" }, TopperSize = new Vector3(1.3f, 0.85f, 0.3f), TopperHeight = 0.5f,
                Actions = i => i.Add("Watch cartoons", NeedKind.Fun, 0.4f, 8, PetPose.Sit, "Cartoons!"),
                StandIn = Tv });
            Add(new BuildItem { Id = "coffeeTable", Name = "Coffee table", Category = "Living", Cost = 15, W = 2, Size = new Vector3(1.2f, 0.42f, 0.6f), Tint = C("#B98A63"),
                Models = new[] { "tableCoffee", "tableCoffeeGlass", "tableCoffeeSquare" } });
            Add(new BuildItem { Id = "armchair", Name = "Armchair", Category = "Living", Cost = 20, Size = new Vector3(0.9f, 0.9f, 0.9f), SitHeight = 0.4f, Tint = C("#F2A1A8"),
                Models = new[] { "loungeChair", "loungeDesignChair", "chairCushion" },
                Actions = i => i.Add("Sit and relax", NeedKind.Comfort, 0.4f, 7, PetPose.Sit, "Ahh, comfy."),
                StandIn = Armchair });
            Add(new BuildItem { Id = "bookcase", Name = "Bookcase", Category = "Living", Cost = 30, W = 2, D = 1, Size = new Vector3(1.6f, 2.0f, 0.45f), Push = 0.25f, Tint = C("#A9754F"),
                Models = new[] { "bookcaseOpen", "bookcaseClosedWide", "bookcaseOpenLow" },
                Actions = i => { i.Add("Read a book", NeedKind.Fun, 0.3f, 8, PetPose.Read, "Once upon a time..."); i.With(min: LifeStage.Kid); i.Add("Look at pictures", NeedKind.Fun, 0.25f, 6, PetPose.Sit, "Pretty colors!"); i.With(max: LifeStage.Baby); },
                StandIn = Bookcase });
            Add(new BuildItem { Id = "floorLamp", Name = "Floor lamp", Category = "Living", Cost = 12, Size = new Vector3(0.45f, 1.7f, 0.45f), Tint = C("#FFE7A8"),
                Models = new[] { "lampRoundFloor", "lampSquareFloor" }, StandIn = Lamp });
            Add(new BuildItem { Id = "plant", Name = "Plant", Category = "Living", Cost = 8, Size = new Vector3(0.6f, 1.2f, 0.6f), Tint = C("#69B567"),
                Models = new[] { "pottedPlant", "plantSmall1", "plantSmall2" }, StandIn = Plant,
                Actions = i => { i.Add("Water the plant", NeedKind.Comfort, 0.2f, 5, PetPose.Stand, "Grow, little plant!"); i.With(xp: 5, min: LifeStage.Kid); } });
            Add(new BuildItem { Id = "rug", Name = "Big rug", Category = "Living", Cost = 10, W = 4, D = 2, Size = new Vector3(3.4f, 0f, 1.9f), Blocks = false, Tint = C("#E8C6A0"),
                Models = new[] { "rugRectangle", "rugRounded" } });

            // ----- Kitchen -----
            Add(new BuildItem { Id = "counter", Name = "Counter", Category = "Kitchen", Cost = 15, Size = new Vector3(1.0f, 0.95f, 0.65f), Push = 0.17f, Tint = C("#F4EFE6"),
                Models = new[] { "kitchenCabinet", "kitchenCabinetDrawer" }, StandIn = Counter });
            Add(new BuildItem { Id = "stove", Name = "Stove", Category = "Kitchen", Cost = 25, Size = new Vector3(1.0f, 0.95f, 0.65f), Push = 0.17f, Tint = C("#DADDE3"),
                Models = new[] { "kitchenStove", "kitchenStoveElectric" },
                Actions = i => { i.Add("Cook a meal", NeedKind.Hunger, 0.8f, 10, PetPose.Stand, "Chef mode!"); i.With(xp: 8, min: LifeStage.Teen); },
                StandIn = Counter });
            Add(new BuildItem { Id = "kitchenSink", Name = "Kitchen sink", Category = "Kitchen", Cost = 20, Size = new Vector3(1.0f, 0.95f, 0.65f), Push = 0.17f, Tint = C("#E6EEF2"),
                Models = new[] { "kitchenSink" }, StandIn = Counter });
            Add(new BuildItem { Id = "fridge", Name = "Fridge", Category = "Kitchen", Cost = 45, Size = new Vector3(0.9f, 2.0f, 0.75f), Push = 0.1f, Tint = C("#F0F4F8"),
                Models = new[] { "kitchenFridge", "kitchenFridgeLarge", "kitchenFridgeTall" },
                Actions = i => i.Add("Grab a snack", NeedKind.Hunger, 0.35f, 5, PetPose.Eat, "Snack time!"),
                StandIn = Fridge });
            Add(new BuildItem { Id = "diningTable", Name = "Dining table", Category = "Kitchen", Cost = 20, W = 2, D = 1, Size = new Vector3(1.6f, 0.8f, 0.9f), Tint = C("#C08A5A"),
                Models = new[] { "table", "tableCloth", "tableRound" } });
            Add(new BuildItem { Id = "chair", Name = "Chair", Category = "Kitchen", Cost = 8, Size = new Vector3(0.55f, 1.0f, 0.55f), Tint = C("#C08A5A"),
                Models = new[] { "chair", "chairModernCushion", "chairCushion" } });
            Add(new BuildItem { Id = "bowl", Name = "Food bowl", Category = "Kitchen", Cost = 5, Size = new Vector3(0.55f, 0.25f, 0.55f), Tint = C("#FF7FA6"),
                Models = new[] { "petBowl", "bowl" },
                Actions = i => i.Add("Eat dinner", NeedKind.Hunger, 0.75f, 8, PetPose.Eat, "Yum yum yum!"),
                StandIn = Bowl });
            Add(new BuildItem { Id = "highChair", Name = "High chair", Category = "Kitchen", Cost = 18, Size = new Vector3(0.6f, 1.1f, 0.6f), Tint = C("#FFD36E"),
                Models = new[] { "highChair" },
                Actions = i => { i.Add("Baby food", NeedKind.Hunger, 0.7f, 7, PetPose.Eat, "Nom!"); i.With(max: LifeStage.Baby); },
                StandIn = HighChair });

            // ----- Bedroom -----
            Add(new BuildItem { Id = "bed", Name = "Bed", Category = "Bedroom", Cost = 60, W = 2, D = 2, Size = new Vector3(1.9f, 1.1f, 2.1f), Push = 0.05f, SitHeight = 0.62f, Tint = C("#B9A4FF"),
                Models = new[] { "bedDouble", "bedSingle", "bed" },
                Actions = i => i.Add("Sleep", NeedKind.Energy, 0.95f, 16, PetPose.Sleep, "Good night...").Add("Snuggle in", NeedKind.Comfort, 0.5f, 8, PetPose.Sleep, "So cozy."),
                StandIn = Bed });
            Add(new BuildItem { Id = "crib", Name = "Crib", Category = "Bedroom", Cost = 30, W = 2, D = 1, Size = new Vector3(1.5f, 1.0f, 0.85f), Push = 0.05f, SitHeight = 0.35f, Tint = C("#FFE1EC"),
                Models = new[] { "crib", "babyCrib" },
                Actions = i => { i.Add("Nap time", NeedKind.Energy, 0.95f, 12, PetPose.Sleep, "Zzz..."); i.With(max: LifeStage.Kid); },
                StandIn = Crib });
            Add(new BuildItem { Id = "sideTable", Name = "Nightstand", Category = "Bedroom", Cost = 10, Size = new Vector3(0.5f, 0.6f, 0.5f), Tint = C("#B98A63"),
                Models = new[] { "sideTable", "sideTableDrawers" } });
            Add(new BuildItem { Id = "dresser", Name = "Dresser", Category = "Bedroom", Cost = 25, Size = new Vector3(0.95f, 1.6f, 0.55f), Push = 0.2f, Tint = C("#A9754F"),
                Models = new[] { "cabinetBedDrawerTable", "cabinetBedDrawer", "cabinetBed" },
                Actions = i => { i.Add("Dress up", NeedKind.Fun, 0.3f, 6, PetPose.Dance, "How do I look?"); i.With(min: LifeStage.Kid); } });
            Add(new BuildItem { Id = "roundRug", Name = "Round rug", Category = "Bedroom", Cost = 10, W = 2, D = 2, Size = new Vector3(1.9f, 0f, 1.9f), Blocks = false, Tint = C("#D9CCF2"),
                Models = new[] { "rugRound", "rugRounded" } });

            // ----- Bath -----
            Add(new BuildItem { Id = "tub", Name = "Bathtub", Category = "Bath", Cost = 50, W = 2, D = 1, Size = new Vector3(1.8f, 0.7f, 0.85f), Push = 0.05f, SitHeight = 0.3f, Tint = C("#FFFFFF"),
                Models = new[] { "bathtub" },
                Actions = i => i.Add("Bubble bath", NeedKind.Hygiene, 0.9f, 10, PetPose.Bathe, "Bubbles!"),
                StandIn = Tub });
            Add(new BuildItem { Id = "toilet", Name = "Toilet", Category = "Bath", Cost = 20, Size = new Vector3(0.5f, 0.9f, 0.75f), Push = 0.1f, Tint = C("#FFFFFF"),
                Models = new[] { "toilet", "toiletSquare" },
                Actions = i => { i.Add("Potty", NeedKind.Comfort, 0.4f, 5, PetPose.Sit, "Big kid potty!"); i.With(min: LifeStage.Kid); } });
            Add(new BuildItem { Id = "bathSink", Name = "Bathroom sink", Category = "Bath", Cost = 18, Size = new Vector3(0.7f, 1.0f, 0.55f), Push = 0.18f, Tint = C("#FFFFFF"),
                Models = new[] { "bathroomSink", "bathroomSinkSquare" },
                Actions = i => i.Add("Wash up", NeedKind.Hygiene, 0.35f, 5, PetPose.Bathe, "Squeaky clean!") });
            Add(new BuildItem { Id = "changingTable", Name = "Changing table", Category = "Bath", Cost = 22, Size = new Vector3(0.9f, 0.95f, 0.6f), Push = 0.15f, Tint = C("#BFE6FF"),
                Models = new[] { "changingTable" },
                Actions = i => { i.Add("Fresh diaper", NeedKind.Hygiene, 0.8f, 5, PetPose.Sit, "*happy kicks*"); i.With(max: LifeStage.Baby); },
                StandIn = Counter });
            Add(new BuildItem { Id = "bathMat", Name = "Bath mat", Category = "Bath", Cost = 6, Size = new Vector3(0.95f, 0f, 0.6f), Blocks = false, Tint = C("#CFEFE3"),
                Models = new[] { "rugDoormat", "rugRectangle" } });

            // ----- Play -----
            Add(new BuildItem { Id = "teddy", Name = "Teddy bear", Category = "Play", Cost = 15, Size = new Vector3(0.6f, 0.7f, 0.5f), Tint = C("#C98F5E"),
                Models = new[] { "bear", "teddyBear" },
                Actions = i => i.Add("Play with teddy", NeedKind.Fun, 0.6f, 8, PetPose.Play, "Best friends!").Add("Hug teddy", NeedKind.Social, 0.35f, 6, PetPose.Sit, "Hug!"),
                StandIn = Teddy });
            Add(new BuildItem { Id = "radio", Name = "Radio", Category = "Play", Cost = 20, Size = new Vector3(0.5f, 0.45f, 0.35f), Tint = C("#FF9F5A"),
                Models = new[] { "radio" },
                Actions = i => i.Add("Dance", NeedKind.Fun, 0.55f, 9, PetPose.Dance, "This is my jam!") });
            Add(new BuildItem { Id = "cushion", Name = "Pet cushion", Category = "Play", Cost = 25, W = 2, D = 1, Size = new Vector3(1.0f, 0.3f, 1.0f), SitHeight = 0.18f, Tint = C("#B9A4FF"),
                Models = new[] { "petBed", "cushion" },
                Actions = i => i.Add("Curl up", NeedKind.Comfort, 0.7f, 9, PetPose.Sleep, "Mmm, my spot.").Add("Nap", NeedKind.Energy, 0.5f, 10, PetPose.Sleep, "Zzz..."),
                StandIn = Cushion });
            Add(new BuildItem { Id = "toyBlocks", Name = "Toy blocks", Category = "Play", Cost = 12, Size = new Vector3(0.7f, 0.5f, 0.7f), Tint = C("#7FD1FF"),
                Models = new[] { "toyBlocks", "blocks" },
                Actions = i => { i.Add("Stack blocks", NeedKind.Fun, 0.5f, 7, PetPose.Play, "Tower!"); i.With(xp: 7, max: LifeStage.Kid); },
                StandIn = Blocks });
            Add(new BuildItem { Id = "easel", Name = "Art easel", Category = "Play", Cost = 25, Size = new Vector3(0.7f, 1.5f, 0.6f), Tint = C("#FFD36E"),
                Models = new[] { "easel" },
                Actions = i => { i.Add("Paint", NeedKind.Fun, 0.5f, 9, PetPose.Stand, "A masterpiece!"); i.With(xp: 9, min: LifeStage.Kid); },
                StandIn = Easel });
            Add(new BuildItem { Id = "bookshelfLow", Name = "Toy shelf", Category = "Play", Cost = 15, Size = new Vector3(0.9f, 0.9f, 0.4f), Push = 0.25f, Tint = C("#E2BC8E"),
                Models = new[] { "books", "bookcaseOpenLow" } });
            // ----- Study -----
            Add(new BuildItem { Id = "desk", Name = "Desk", Category = "Study", Cost = 35, W = 2, D = 1, Size = new Vector3(1.6f, 0.8f, 0.75f), Push = 0.1f, Tint = C("#C9A27E"),
                Models = new[] { "desk", "deskCorner" },
                Topper = new[] { "computerScreen", "laptop" }, TopperSize = new Vector3(0.6f, 0.45f, 0.25f), TopperHeight = 0.78f,
                Actions = i => { i.Add("Do homework", NeedKind.Fun, 0.2f, 9, PetPose.Read, "Two plus two is... four!"); i.With(xp: 10, min: LifeStage.Kid, max: LifeStage.Teen); i.Add("Work from home", NeedKind.Social, 0.1f, 12, PetPose.Read, "Emails, emails."); i.With(reward: 15, xp: 8, energy: 0.2f, min: LifeStage.Teen); },
                StandIn = Counter });
            Add(new BuildItem { Id = "deskChair", Name = "Desk chair", Category = "Study", Cost = 12, Size = new Vector3(0.6f, 1.0f, 0.6f), Tint = C("#4A4658"),
                Models = new[] { "chairDesk", "chair" } });
            Add(new BuildItem { Id = "bigBookcase", Name = "Big bookcase", Category = "Study", Cost = 35, W = 2, D = 1, Size = new Vector3(1.8f, 2.1f, 0.5f), Push = 0.22f, Tint = C("#A9754F"),
                Models = new[] { "bookcaseClosedWide", "bookcaseClosedDoors" },
                Actions = i => { i.Add("Study", NeedKind.Fun, 0.25f, 9, PetPose.Read, "Did you know..."); i.With(xp: 9, min: LifeStage.Kid); },
                StandIn = Bookcase });
            Add(new BuildItem { Id = "speaker", Name = "Speaker", Category = "Study", Cost = 22, Size = new Vector3(0.45f, 1.1f, 0.4f), Push = 0.2f, Tint = C("#3A3550"),
                Models = new[] { "speaker", "speakerSmall" },
                Actions = i => i.Add("Dance party", NeedKind.Fun, 0.6f, 9, PetPose.Dance, "Turn it up!") });
            Add(new BuildItem { Id = "coatRack", Name = "Coat rack", Category = "Study", Cost = 8, Size = new Vector3(0.5f, 1.8f, 0.5f), Tint = C("#8A6142"),
                Models = new[] { "coatRackStanding", "coatRack" } });
            Add(new BuildItem { Id = "washer", Name = "Washer", Category = "Study", Cost = 30, Size = new Vector3(0.75f, 0.95f, 0.7f), Push = 0.12f, Tint = C("#F0F4F8"),
                Models = new[] { "washer" },
                Actions = i => { i.Add("Do laundry", NeedKind.Hygiene, 0.3f, 8, PetPose.Stand, "Fresh clothes!"); i.With(xp: 6, min: LifeStage.Teen); },
                StandIn = Fridge });
            Add(new BuildItem { Id = "dryer", Name = "Dryer", Category = "Study", Cost = 25, Size = new Vector3(0.75f, 0.95f, 0.7f), Push = 0.12f, Tint = C("#F0F4F8"),
                Models = new[] { "dryer" }, StandIn = Fridge });
            Add(new BuildItem { Id = "longSofa", Name = "Long sofa", Category = "Study", Cost = 55, W = 3, D = 1, Size = new Vector3(2.8f, 0.95f, 0.95f), Push = 0.02f, SitHeight = 0.42f, Tint = C("#9DB7E8"),
                Models = new[] { "loungeSofaLong", "loungeSofa" },
                Actions = i => i.Add("Lounge", NeedKind.Comfort, 0.6f, 9, PetPose.Sit, "Ahh."),
                StandIn = Sofa });

            Add(new BuildItem { Id = "playRug", Name = "Play mat", Category = "Play", Cost = 10, W = 2, D = 2, Size = new Vector3(2.0f, 0f, 2.0f), Blocks = false, Tint = C("#FFE3A3"),
                Models = new[] { "rugRound", "rugRounded" } });
            AddMore();
        }

        // ---------- Stand-ins: simple but tidy shapes until the art pack is in ----------

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);

        static void Sofa(Transform h)
        {
            var fabric = M("#9DB7E8", 0.1f);
            Shapes.RoundedBox(h, new Vector3(0, 0.25f, 0), new Vector3(2.0f, 0.4f, 0.9f), fabric, "Base", false, 0.12f);
            Shapes.RoundedBox(h, new Vector3(0, 0.62f, -0.34f), new Vector3(2.0f, 0.65f, 0.24f), fabric, "Back", false, 0.1f);
            Shapes.RoundedBox(h, new Vector3(-0.9f, 0.5f, 0), new Vector3(0.22f, 0.45f, 0.9f), fabric, "Arm", false, 0.1f);
            Shapes.RoundedBox(h, new Vector3(0.9f, 0.5f, 0), new Vector3(0.22f, 0.45f, 0.9f), fabric, "Arm", false, 0.1f);
            Shapes.RoundedBox(h, new Vector3(-0.42f, 0.5f, 0.05f), new Vector3(0.78f, 0.14f, 0.7f), M("#B7CBF0", 0.1f), "Cushion", false, 0.07f);
            Shapes.RoundedBox(h, new Vector3(0.42f, 0.5f, 0.05f), new Vector3(0.78f, 0.14f, 0.7f), M("#B7CBF0", 0.1f), "Cushion", false, 0.07f);
        }

        static void Armchair(Transform h)
        {
            var fabric = M("#F2A1A8", 0.1f);
            Shapes.RoundedBox(h, new Vector3(0, 0.25f, 0), new Vector3(0.85f, 0.4f, 0.85f), fabric, "Base", false, 0.12f);
            Shapes.RoundedBox(h, new Vector3(0, 0.62f, -0.32f), new Vector3(0.85f, 0.6f, 0.22f), fabric, "Back", false, 0.1f);
            Shapes.RoundedBox(h, new Vector3(-0.36f, 0.5f, 0), new Vector3(0.16f, 0.4f, 0.85f), fabric, "Arm", false, 0.07f);
            Shapes.RoundedBox(h, new Vector3(0.36f, 0.5f, 0), new Vector3(0.16f, 0.4f, 0.85f), fabric, "Arm", false, 0.07f);
        }

        static void Tv(Transform h)
        {
            Shapes.RoundedBox(h, new Vector3(0, 0.27f, 0), new Vector3(1.8f, 0.5f, 0.45f), M("#C9A27E"), "Stand", false, 0.05f);
            Shapes.RoundedBox(h, new Vector3(0, 0.95f, -0.05f), new Vector3(1.3f, 0.75f, 0.07f), M("#2B2838", 0.8f), "Screen", false, 0.03f);
            Shapes.RoundedBox(h, new Vector3(0, 0.95f, -0.01f), new Vector3(1.2f, 0.66f, 0.01f), Shapes.Glow(Shapes.Hex("#5E7BD6")), "Picture", false, 0.01f);
        }

        static void Bookcase(Transform h)
        {
            var wood = M("#A9754F");
            Shapes.RoundedBox(h, new Vector3(0, 1.0f, 0), new Vector3(1.6f, 2.0f, 0.42f), wood, "Case", false, 0.03f);
            string[] spines = { "#FF8FB1", "#7FA8FF", "#FFD36E", "#9BD67A", "#B9A4FF" };
            for (int shelf = 0; shelf < 4; shelf++)
                for (int b = 0; b < 7; b++)
                    Shapes.RoundedBox(h, new Vector3(-0.6f + b * 0.19f, 0.3f + shelf * 0.45f, 0.18f), new Vector3(0.14f, 0.3f, 0.12f), M(spines[(b + shelf) % spines.Length]), "Book", false, 0.02f);
        }

        static void Lamp(Transform h)
        {
            Shapes.Cylinder(h, new Vector3(0, 0.03f, 0), new Vector3(0.35f, 0.03f, 0.35f), M("#8F8A85", 0.6f), "Foot");
            Shapes.Cylinder(h, new Vector3(0, 0.75f, 0), new Vector3(0.04f, 0.72f, 0.04f), M("#8F8A85", 0.6f), "Pole");
            Shapes.Cylinder(h, new Vector3(0, 1.5f, 0), new Vector3(0.42f, 0.2f, 0.42f), Shapes.Glow(Shapes.Hex("#FFE7A8")), "Shade");
        }

        static void Plant(Transform h)
        {
            Shapes.Cylinder(h, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.2f, 0.4f), M("#D98B5F"), "Pot");
            Shapes.Ball(h, new Vector3(0, 0.65f, 0), 0.55f, M("#5FAE5A", 0.25f), "Leaves");
            Shapes.Ball(h, new Vector3(0.12f, 0.95f, 0.05f), 0.4f, M("#6CBF63", 0.25f), "Leaves");
        }

        static void Counter(Transform h)
        {
            Shapes.RoundedBox(h, new Vector3(0, 0.44f, 0), new Vector3(0.98f, 0.88f, 0.62f), M("#F4EFE6"), "Cabinet", false, 0.03f);
            Shapes.RoundedBox(h, new Vector3(0, 0.91f, 0), new Vector3(1.0f, 0.06f, 0.65f), M("#B5A99A", 0.6f), "Top", false, 0.02f);
            Shapes.RoundedBox(h, new Vector3(0, 0.6f, 0.315f), new Vector3(0.3f, 0.03f, 0.02f), M("#8F8A85", 0.7f), "Handle", false, 0.01f);
        }

        static void Fridge(Transform h)
        {
            Shapes.RoundedBox(h, new Vector3(0, 1.0f, 0), new Vector3(0.88f, 2.0f, 0.72f), M("#F0F4F8", 0.6f), "Body", false, 0.08f);
            Shapes.RoundedBox(h, new Vector3(0, 1.32f, 0.365f), new Vector3(0.84f, 0.02f, 0.01f), M("#C9D1DA"), "Seam", false, 0.005f);
            Shapes.RoundedBox(h, new Vector3(-0.32f, 1.0f, 0.38f), new Vector3(0.04f, 0.5f, 0.04f), M("#8F8A85", 0.7f), "Handle", false, 0.015f);
        }

        static void Bowl(Transform h)
        {
            Shapes.Cylinder(h, new Vector3(0, 0.06f, 0), new Vector3(0.5f, 0.06f, 0.5f), M("#FF7FA6", 0.6f), "Bowl");
            Shapes.Cylinder(h, new Vector3(0, 0.11f, 0), new Vector3(0.4f, 0.02f, 0.4f), M("#C98A4B", 0.2f), "Kibble");
        }

        static void HighChair(Transform h)
        {
            var c = M("#FFD36E");
            for (int i = 0; i < 4; i++) Shapes.Cylinder(h, new Vector3(i % 2 == 0 ? -0.22f : 0.22f, 0.35f, i < 2 ? -0.22f : 0.22f), new Vector3(0.05f, 0.35f, 0.05f), c, "Leg");
            Shapes.RoundedBox(h, new Vector3(0, 0.75f, 0), new Vector3(0.5f, 0.1f, 0.5f), c, "Seat", false, 0.04f);
            Shapes.RoundedBox(h, new Vector3(0, 0.98f, -0.22f), new Vector3(0.5f, 0.45f, 0.06f), c, "Back", false, 0.04f);
            Shapes.RoundedBox(h, new Vector3(0, 0.88f, 0.24f), new Vector3(0.56f, 0.04f, 0.2f), M("#FFFFFF"), "Tray", false, 0.02f);
        }

        static void Bed(Transform h)
        {
            Shapes.RoundedBox(h, new Vector3(0, 0.22f, 0), new Vector3(1.9f, 0.4f, 2.1f), M("#C9A27E"), "Frame", false, 0.06f);
            Shapes.RoundedBox(h, new Vector3(0, 0.5f, 0.05f), new Vector3(1.8f, 0.22f, 1.95f), M("#FFFFFF", 0.1f), "Mattress", false, 0.08f);
            Shapes.RoundedBox(h, new Vector3(0, 0.62f, 0.25f), new Vector3(1.84f, 0.08f, 1.5f), M("#B9A4FF", 0.1f), "Blanket", false, 0.04f);
            Shapes.RoundedBox(h, new Vector3(-0.45f, 0.68f, -0.72f), new Vector3(0.7f, 0.16f, 0.4f), M("#FFF3E6", 0.1f), "Pillow", false, 0.07f);
            Shapes.RoundedBox(h, new Vector3(0.45f, 0.68f, -0.72f), new Vector3(0.7f, 0.16f, 0.4f), M("#FFF3E6", 0.1f), "Pillow", false, 0.07f);
            Shapes.RoundedBox(h, new Vector3(0, 0.6f, -1.02f), new Vector3(1.9f, 1.0f, 0.08f), M("#A9754F"), "Headboard", false, 0.04f);
        }

        static void Crib(Transform h)
        {
            var w = M("#FFFFFF");
            Shapes.RoundedBox(h, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.12f, 0.8f), w, "Base", false, 0.03f);
            Shapes.RoundedBox(h, new Vector3(0, 0.39f, 0), new Vector3(1.3f, 0.08f, 0.72f), M("#FFE1EC", 0.1f), "Mattress", false, 0.03f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.64f + i * 0.16f;
                Shapes.Cylinder(h, new Vector3(x, 0.6f, 0.38f), new Vector3(0.03f, 0.3f, 0.03f), w, "Bar");
                Shapes.Cylinder(h, new Vector3(x, 0.6f, -0.38f), new Vector3(0.03f, 0.3f, 0.03f), w, "Bar");
            }
            Shapes.RoundedBox(h, new Vector3(0, 0.92f, 0.38f), new Vector3(1.4f, 0.05f, 0.06f), w, "Rail", false, 0.02f);
            Shapes.RoundedBox(h, new Vector3(0, 0.92f, -0.38f), new Vector3(1.4f, 0.05f, 0.06f), w, "Rail", false, 0.02f);
            Shapes.RoundedBox(h, new Vector3(-0.7f, 0.5f, 0), new Vector3(0.06f, 1.0f, 0.82f), w, "End", false, 0.02f);
            Shapes.RoundedBox(h, new Vector3(0.7f, 0.5f, 0), new Vector3(0.06f, 1.0f, 0.82f), w, "End", false, 0.02f);
        }

        static void Tub(Transform h)
        {
            Shapes.RoundedBox(h, new Vector3(0, 0.33f, 0), new Vector3(1.8f, 0.66f, 0.85f), M("#FFFFFF", 0.7f), "Tub", false, 0.2f);
            Shapes.RoundedBox(h, new Vector3(0, 0.6f, 0), new Vector3(1.55f, 0.04f, 0.62f), M("#9FDDF0", 0.9f), "Water", false, 0.15f);
            Shapes.Ball(h, new Vector3(-0.4f, 0.66f, 0.1f), 0.22f, M("#FFFFFF", 0.1f), "Bubble");
            Shapes.Ball(h, new Vector3(-0.2f, 0.66f, -0.1f), 0.16f, M("#FFFFFF", 0.1f), "Bubble");
        }

        static void Cushion(Transform h)
        {
            Shapes.Cylinder(h, new Vector3(0, 0.1f, 0), new Vector3(1.0f, 0.1f, 1.0f), M("#B9A4FF", 0.15f), "Ring");
            Shapes.Cylinder(h, new Vector3(0, 0.16f, 0), new Vector3(0.8f, 0.05f, 0.8f), M("#FFF3E6", 0.1f), "Pillow");
        }

        static void Teddy(Transform h)
        {
            var fur = M("#C98F5E", 0.1f);
            Shapes.Ball(h, new Vector3(0, 0.22f, 0), 0.4f, fur, "Body");
            Shapes.Ball(h, new Vector3(0, 0.5f, 0.02f), 0.3f, fur, "Head");
            Shapes.Ball(h, new Vector3(-0.11f, 0.63f, 0), 0.11f, fur, "Ear");
            Shapes.Ball(h, new Vector3(0.11f, 0.63f, 0), 0.11f, fur, "Ear");
            Shapes.Ball(h, new Vector3(0, 0.47f, 0.14f), 0.1f, M("#F3D9BF", 0.1f), "Snout");
        }

        static void Blocks(Transform h)
        {
            string[] colors = { "#FF8FB1", "#7FA8FF", "#FFD36E", "#9BD67A" };
            for (int i = 0; i < 6; i++)
                Shapes.RoundedBox(h, new Vector3((i % 3 - 1) * 0.2f, 0.09f + (i / 3) * 0.18f, (i % 2) * 0.1f), Vector3.one * 0.17f, M(colors[i % 4]), "Block", false, 0.02f);
        }

        static void Easel(Transform h)
        {
            var wood = M("#C98F5E");
            Shapes.RoundedBox(h, new Vector3(-0.25f, 0.7f, 0), new Vector3(0.05f, 1.4f, 0.05f), wood, "Leg", false, 0.01f);
            Shapes.RoundedBox(h, new Vector3(0.25f, 0.7f, 0), new Vector3(0.05f, 1.4f, 0.05f), wood, "Leg", false, 0.01f);
            Shapes.RoundedBox(h, new Vector3(0, 1.0f, 0.04f), new Vector3(0.65f, 0.5f, 0.03f), M("#FFFFFF"), "Canvas", false, 0.01f);
            Shapes.Ball(h, new Vector3(-0.1f, 1.05f, 0.07f), 0.15f, M("#FF8FB1"), "Paint");
            Shapes.Ball(h, new Vector3(0.12f, 0.95f, 0.07f), 0.12f, M("#7FA8FF"), "Paint");
        }
    }
}
