using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Side hustles: the Lemon Drop stand in Maple Park, Happy Paws dog walking for the
    /// neighbors across the street, and fixing up and flipping used cars. Each one starts
    /// small, then grows (bigger stand, food truck, two dogs at once, a grooming salon,
    /// a used-car lot) and can hire staff that keep earning while you're at work.
    public partial class Life
    {
        // ---------- Places ----------

        static readonly Vector3 StandAt = new Vector3(-56.5f, 0, -59.4f);
        const float StandYaw = 180;                                   // the counter faces the park path
        static readonly Vector3 FlipAt = new Vector3(23.2f, 0, -3.6f);
        static readonly Vector3 SalonAt = new Vector3(-62f, 0, -49.5f);
        static readonly float[] UsedX = { 138.4f, 141.9f, 145.4f };   // beside the showroom, facing the cross street
        const float UsedZ = -56.2f;

        static readonly int[] StandCost = { 60, 450, 3200 };
        static readonly int[] StandFair = { 0, 3, 4, 6 };
        static readonly string[] StandNames = { "", "Lemon Drop Stand", "Lemon Drop Deluxe", "Lemon Drop Truck" };

        static readonly (string family, string house, string dog, string breed, string tint)[] Clients =
        {
            ("Parks", "the blue house", "Biscuit", "ShibaInu", "#FFFFFF"),
            ("Okafors", "the green house", "Pepper", "Husky", "#9A9AA6"),
            ("Riveras", "the corner house", "Maple", "ShibaInu", "#D98A5A"),
            ("Lindqvists", "the white house", "Juno", "Husky", "#FFFFFF"),
            ("Mehtas", "the yellow house", "Waffles", "ShibaInu", "#F2E2C4"),
            ("Novaks", "the brick house", "Bear", "Husky", "#8A6A52"),
        };

        // A fixer-upper: our own makes, worth this much in perfect shape.
        static readonly (string name, string kit, int value)[] UsedCars =
        {
            ("Brook Wagon", "bl-wagon", 1800),
            ("Vela Hatch GT", "bl-hatch", 9800),
            ("Kestrel Ridge SUV", "bl-suv", 15000),
            ("Torro Hauler", "bl-hauler", 12500),
            ("Brook Cargo Van", "van", 8200),
            ("Vela Sprint", "bl-sprint", 11500),
        };

        static readonly (int bit, string name, int minutes, int cost, Skill skill, int gain, string done)[] FlipJobs =
        {
            (1, "Fix the engine", 90, 140, Skill.Mechanic, 18, "The engine purrs now."),
            (2, "Swap the tires", 45, 90, Skill.Mechanic, 10, "Four fresh tires."),
            (4, "Pound out the dents", 60, 40, Skill.Mechanic, 10, "The dents are gone."),
            (8, "Paint it", 90, 220, Skill.Creativity, 12, "A fresh coat of paint. Looks new!"),
            (16, "Wash and wax", 30, 12, Skill.Fitness, 5, "Shiny!"),
        };

        // ---------- State ----------

        Transform hustleRoot, standRoot, flipRoot, salonRoot;
        Thing standThing, flipThing;
        Avatar standHelperLook, lotSeller;
        readonly List<Shopper> shoppers = new List<Shopper>();
        readonly List<(int house, Pup pup)> walking = new List<(int, Pup)>();
        float walkMeters;
        Vector3 lastWalkPos;
        float shopperClock;
        RectTransform hustleCard;
        Text hustleTitle, hustleLines;
        readonly List<GameObject> usedCars = new List<GameObject>();

        class Shopper
        {
            public Avatar Look;
            public int State;          // 0 coming, 1 queued, 2 leaving
            public float Wait;
            public Vector3 Exit;
            public List<Vector3> Route = new List<Vector3>();
        }

        // ---------- Set up ----------

        void SetUpHustles()
        {
            hustleRoot = new GameObject("Side hustles").transform;
            hustleRoot.SetParent(transform, false);
            ClearTrees(StandAt, 6.5f);
            ClearTrees(SalonAt, 6f);
            foreach (var x in UsedX) Car.Solids.Add(new Rect(x - 1.1f, UsedZ - 2.2f, 2.2f, 4.4f));
            BuildStand();
            BuildSalon();
            BuildFlipCar();
            BuildUsedRow();
            SetUpDogClients();
            BuildHustleCard();

            phone.Add(new Act { App = true, Name = "Side hustles", Minutes = 2, Prop = "phone", OnDone = l => l.OpenHustles() });
        }

        /// Park trees were scattered at random; make room where a business goes.
        void ClearTrees(Vector3 at, float radius)
        {
            foreach (Transform t in Town.transform.GetComponentsInChildren<Transform>(true))
            {
                if (t.parent == null || (t.name != "Tree" && t.name != "Pine" && t.name != "Bush")) continue;
                var d = t.position - at; d.y = 0;
                if (d.magnitude < radius) t.gameObject.SetActive(false);
            }
            Town.Solids.RemoveAll(r => (r.center - new Vector2(at.x, at.z)).magnitude < radius && r.width < 1);
            Car.Solids.RemoveAll(r => (r.center - new Vector2(at.x, at.z)).magnitude < radius && r.width < 1);
        }

        // ---------- Lemon Drop stand ----------

        Vector3 StandLocal(float x, float z) => StandAt + Quaternion.Euler(0, StandYaw, 0) * new Vector3(x, 0, z);
        Vector3 SellerSpot => StandLocal(0, -1.0f);
        Vector3 QueueSpot(int i) => StandLocal(0.2f + i * 0.35f, 1.35f + i * 0.95f);

        void BuildStand()
        {
            if (standRoot != null) Destroy(standRoot.gameObject);
            standRoot = new GameObject("Lemon Drop").transform;
            standRoot.SetParent(hustleRoot, false);
            standRoot.position = StandAt;
            standRoot.rotation = Quaternion.Euler(0, StandYaw, 0);
            int level = Save.standLevel;
            var wood = Look.Wood("#C9945E", 1);
            var white = Shapes.Mat(Shapes.Hex("#FBF7EE"), 0.3f);
            var yellow = Shapes.Mat(Shapes.Hex("#F7D84A"), 0.4f);
            if (level == 0)
            {
                // An empty spot with a little sign, waiting for you.
                Look.Ground(standRoot, new Rect(-1.6f, -1.4f, 3.2f, 2.6f), 0.012f, Look.Dirt(0.4f), "Pad");
                Shapes.Cylinder(standRoot, new Vector3(0, 0.6f, 0.6f), new Vector3(0.06f, 0.6f, 0.06f), wood, "Post");
                Town.Sign(standRoot.position + standRoot.rotation * new Vector3(0, 1.15f, 0.64f), StandYaw, "Stand spot: start your business!", "#3E7B4F", 2.2f, 0.42f, standRoot);
            }
            else if (level < 3)
            {
                float w = level == 1 ? 2.2f : 3.2f;
                Look.Ground(standRoot, new Rect(-w / 2 - 0.6f, -1.6f, w + 1.2f, 3.0f), 0.012f, Look.Concrete(0.5f), "Pad");
                Shapes.RoundedBox(standRoot, new Vector3(0, 0.5f, 0), new Vector3(w, 1.0f, 0.8f), wood, "Counter", true, 0.03f);
                Shapes.RoundedBox(standRoot, new Vector3(0, 1.02f, 0.02f), new Vector3(w + 0.1f, 0.05f, 0.9f), white, "Top", false, 0.02f);
                // Front panel with yellow and white stripes.
                for (int i = 0; i < 5; i++)
                    Shapes.Box(standRoot, new Vector3(-w / 2 + (i + 0.5f) * w / 5, 0.55f, 0.41f), new Vector3(w / 5 - 0.02f, 0.8f, 0.02f), i % 2 == 0 ? yellow : white, "Stripe");
                foreach (var x in new[] { -w / 2 + 0.06f, w / 2 - 0.06f })
                    Shapes.Box(standRoot, new Vector3(x, 1.5f, -0.3f), new Vector3(0.07f, 1.9f, 0.07f), wood, "Post");
                // Striped awning, tipped toward the customers.
                var awning = new GameObject("Awning").transform;
                awning.SetParent(standRoot, false);
                awning.localPosition = new Vector3(0, 2.4f, 0.05f);
                awning.localRotation = Quaternion.Euler(18, 0, 0);
                int stripes = level == 1 ? 6 : 8;
                for (int i = 0; i < stripes; i++)
                    Shapes.Box(awning, new Vector3(-w / 2 - 0.1f + (i + 0.5f) * (w + 0.2f) / stripes, 0, 0), new Vector3((w + 0.2f) / stripes, 0.05f, 1.3f), i % 2 == 0 ? yellow : white, "Awning stripe");
                Town.Sign(standRoot.position + standRoot.rotation * new Vector3(0, 2.62f, 0.72f), StandYaw, StandNames[level], "#E0A21A", w * 0.8f, 0.42f, standRoot);
                // Lemonade jug, lemons and cups.
                Shapes.Cylinder(standRoot, new Vector3(-w / 2 + 0.4f, 1.24f, 0), new Vector3(0.22f, 0.2f, 0.22f), Shapes.Mat(new Color(1f, 0.92f, 0.45f, 1), 0.9f), "Jug");
                Shapes.Cylinder(standRoot, new Vector3(-w / 2 + 0.4f, 1.47f, 0), new Vector3(0.23f, 0.03f, 0.23f), white, "Lid");
                Catalog.Spawn(standRoot, new[] { "bowl-cereal" }, new Vector3(0.1f, 1.05f, 0.05f), 0, new Vector3(0.36f, 0.14f, 0.36f), true, "Bowl");
                for (int i = 0; i < 5; i++)
                    Catalog.Spawn(standRoot, new[] { "lemon" }, new Vector3(0.02f + (i % 3) * 0.09f, 1.13f + (i / 3) * 0.05f, 0.02f + (i % 2) * 0.06f), i * 70, new Vector3(0.09f, 0.08f, 0.09f), true, "Lemon");
                for (int i = 0; i < 4; i++)
                    Shapes.Cylinder(standRoot, new Vector3(w / 2 - 0.35f, 1.1f + i * 0.05f, 0.0f), new Vector3(0.08f, 0.03f, 0.08f), Shapes.Mat(Shapes.Hex("#FFF4C2"), 0.5f), "Cups");
                if (level == 2)
                {
                    // Snacks on display.
                    string[] snacks = { "cookie-chocolate", "donut-sprinkles", "cupcake", "muffin" };
                    for (int i = 0; i < 4; i++)
                        Catalog.Spawn(standRoot, new[] { snacks[i] }, new Vector3(0.65f + i * 0.2f - 0.3f, 1.06f, 0.18f), i * 40, new Vector3(0.12f, 0.08f, 0.12f), true, "Snack");
                    // A big sun umbrella and stools.
                    Shapes.Cylinder(standRoot, new Vector3(w / 2 + 0.9f, 1.2f, 0.9f), new Vector3(0.05f, 1.2f, 0.05f), white, "Pole");
                    Shapes.Cylinder(standRoot, new Vector3(w / 2 + 0.9f, 2.4f, 0.9f), new Vector3(1.8f, 0.04f, 1.8f), yellow, "Umbrella");
                    Shapes.Cylinder(standRoot, new Vector3(w / 2 + 0.9f, 0.4f, 0.9f), new Vector3(0.8f, 0.04f, 0.8f), white, "Table");
                }
                // A little price board.
                Town.Sign(standRoot.position + standRoot.rotation * new Vector3(w / 2 - 0.2f, 0.62f, 0.44f), StandYaw, "$" + Save.drinkPrice + (level >= 2 ? "  ·  snacks $" + Save.snackPrice : ""), "#1B2133", level >= 2 ? 1.0f : 0.5f, 0.3f, standRoot);
            }
            else
            {
                // The food truck, side window open to the path.
                Look.Ground(standRoot, new Rect(-3.4f, -2.2f, 6.8f, 4.4f), 0.012f, Look.Concrete(0.5f), "Pad");
                var truck = Catalog.Spawn(standRoot, new[] { "delivery", "van" }, new Vector3(0, 0, -0.6f), 90, new Vector3(2.2f, 2.6f, 5.4f), true, "Food truck");
                truck.AddComponent<BoxCollider>().size = new Vector3(2.2f, 2.6f, 5.4f);
                Shapes.Box(standRoot, new Vector3(0, 1.15f, 0.55f), new Vector3(2.6f, 0.06f, 0.5f), white, "Window shelf");
                var awning = new GameObject("Awning").transform;
                awning.SetParent(standRoot, false);
                awning.localPosition = new Vector3(0, 2.45f, 0.75f);
                awning.localRotation = Quaternion.Euler(22, 0, 0);
                for (int i = 0; i < 8; i++)
                    Shapes.Box(awning, new Vector3(-1.6f + (i + 0.5f) * 0.4f, 0, 0), new Vector3(0.4f, 0.05f, 1.1f), i % 2 == 0 ? yellow : white, "Awning stripe");
                Town.Sign(standRoot.position + standRoot.rotation * new Vector3(0, 2.95f, 0.62f), StandYaw, StandNames[3], "#E0A21A", 3.2f, 0.5f, standRoot);
                Town.Sign(standRoot.position + standRoot.rotation * new Vector3(1.9f, 0.9f, 1.3f), StandYaw, "$" + Save.drinkPrice + " drinks  ·  $" + Save.snackPrice + " snacks", "#1B2133", 1.5f, 0.32f, standRoot);
                Catalog.Spawn(standRoot, new[] { "cone" }, new Vector3(-2.9f, 0, 1.2f), 0, new Vector3(0.4f, 0.6f, 0.4f), true, "Cone");
                Catalog.Spawn(standRoot, new[] { "cone" }, new Vector3(2.9f, 0, 1.2f), 0, new Vector3(0.4f, 0.6f, 0.4f), true, "Cone");
            }

            var box = standRoot.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 1.1f, 0); box.size = new Vector3(level >= 3 ? 5.4f : level == 2 ? 3.4f : 2.4f, 2.2f, 1.4f);
            standThing = standRoot.gameObject.AddComponent<Thing>();
            standThing.Id = "stand";
            standThing.Title = level == 0 ? "Stand spot" : StandNames[level];
            standThing.Stand = level == 0 ? StandLocal(0, 1.4f) : SellerSpot;
            standThing.Face = level == 0 ? StandYaw + 180 : StandYaw;
            if (level == 0)
            {
                standThing.Add(new Act { Name = "Set up a lemonade stand", Minutes = 30, Cost = StandCost[0], Anim = "pickup", Trains = Skill.Business, Xp = 20, Line = "Lemonade, coming right up!", OnDone = l => l.UpgradeStand() });
                return;
            }
            standThing.Add(new Act { Name = "Run the stand", Minutes = 120, Trains = Skill.Charisma, Xp = 18, Also = new[] { (Need.Social, 10f), (Need.Fun, 4f) }, Line = "Fresh lemonade here!",
                Blocked = s => !s.standOpen ? "Open the stand first" : s.standCups <= 0 ? "Make a batch first" : null });
            standThing.Add(new Act { Name = "Make a batch", Minutes = 20, Anim = "pickup", Trains = Skill.Cooking, Xp = 30, Line = "Squeeze, stir, ice.",
                Blocked = s => s.standSupplies <= 0 ? "Buy supplies first" : null, OnDone = l => l.MakeBatch() });
            standThing.Add(new Act { Name = "Buy supplies", Minutes = 5, Cost = Save.standLevel >= 3 ? 40 : 18, Anim = "pickup", Loop = false, OnDone = l => { l.Save.standSupplies += 24; l.Toast("Lemons, sugar, cups" + (l.Save.standLevel >= 2 ? " and snacks" : "") + ": enough for 24."); } });
            standThing.Add(new Act { Name = "Open the stand", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.standOpen ? "It's open" : null, OnDone = l => { l.Save.standOpen = true; l.Toast(StandNames[l.Save.standLevel] + " is open!"); } });
            standThing.Add(new Act { Name = "Close the stand", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => !s.standOpen ? "It's closed" : null, OnDone = l => { l.Save.standOpen = false; l.Toast("Closed for now."); } });
            standThing.Add(new Act { Name = "Set prices", Minutes = 0, OnDone = l => l.OpenPrices() });
        }

        void MakeBatch()
        {
            int n = Mathf.Min(Save.standSupplies, Save.standLevel >= 3 ? 24 : 12);
            Save.standSupplies -= n;
            Save.standCups += n;
            if (Save.standLevel >= 2) Save.standSnacks += n / 2;
            Toast(n + " cups of lemonade ready" + (Save.standLevel >= 2 ? " and " + n / 2 + " snacks" : "") + ".");
        }

        public void UpgradeStand()
        {
            Save.standLevel = Mathf.Min(3, Save.standLevel + 1);
            if (Save.standLevel == 1) { Save.standSupplies += 12; Save.standOpen = false; }
            Save.drinkPrice = Mathf.Max(Save.drinkPrice, StandFair[Save.standLevel]);
            if (Save.standLevel >= 2 && Save.snackPrice < 2) Save.snackPrice = 2;
            BuildStand();
            Sfx("jingle_skill", 0.7f);
            Burst(StandAt + Vector3.up * 2.5f, Hud.Gold);
            Toast(Save.standLevel == 1 ? "Your Lemon Drop Stand is ready. Make a batch, open it and run it!" : StandNames[Save.standLevel] + " is open for business!");
        }

        void OpenPrices()
        {
            Hud.OpenModal("Set prices", new Vector2(860, Save.standLevel >= 2 ? 470 : 360), out var body);
            int fair = StandFair[Save.standLevel];
            var hint = Ui.Label("Hint", body, "Fair here is about $" + fair + ". Pricier means fewer people stop.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(hint.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(790, 70));
            PriceRow(body, "Lemonade", -96, () => Save.drinkPrice, v => Save.drinkPrice = v);
            if (Save.standLevel >= 2) PriceRow(body, "Snacks", -196, () => Save.snackPrice, v => Save.snackPrice = v);
        }

        void PriceRow(RectTransform body, string label, float y, Func<int> get, Action<int> set)
        {
            var row = Hud.Card(label, body, new Color(1, 1, 1, 0.08f));
            Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(790, 84));
            var l = Ui.Label("Label", row.transform, label, 28, Color.white, true, TextAnchor.MiddleLeft);
            Ui.Place(l.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(100, 0), new Vector2(280, 50));
            Hud.Art(row.transform, ActIcons.Art(label == "Snacks" ? "cookie" : "cup-with-straw"), new Vector2(-344, 0), 70);
            var v = Ui.Label("Value", row.transform, "$" + get(), 34, Hud.Gold, true, TextAnchor.MiddleCenter);
            Ui.Place(v.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(120, 50));
            void Change(int d) { set(Mathf.Clamp(get() + d, 1, 20)); v.text = "$" + get(); Sfx("ui_click_002", 0.5f); BuildStand(); }
            var minus = Hud.Pill(row.transform, "–", new Color(1, 1, 1, 0.14f), Color.white, 34, () => Change(-1));
            Ui.Place((RectTransform)minus.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-300, 0), new Vector2(84, 62));
            var plus = Hud.Pill(row.transform, "+", Hud.Mint, Hud.Ink, 34, () => Change(1));
            Ui.Place((RectTransform)plus.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(84, 62));
        }

        bool YouRunStand => You.Current != null && You.Current.Thing == standThing && You.Current.Act.Name == "Run the stand" && You.Current.Step == Sim.Job.Phase.Do;
        bool HelperOnShift => Save.standHelper && Save.standLevel > 0 && Save.minute >= 9 * 60 && Save.minute < 18 * 60;
        bool StandStaffed => Save.standLevel > 0 && Save.standOpen && (YouRunStand || HelperOnShift);

        void StandTick(float minutes)
        {
            // The helper stands behind the counter on shift.
            bool helperShows = HelperOnShift && Save.standOpen && !YouRunStand;
            if (helperShows && standHelperLook == null)
            {
                standHelperLook = Avatar.Spawn(hustleRoot, "Casual_Male", 2, 3, 5, 1, "Stand helper");
                standHelperLook.transform.SetPositionAndRotation(SellerSpot, Quaternion.Euler(0, StandYaw, 0));
                standHelperLook.Play("idle");
            }
            if (!helperShows && standHelperLook != null) { Destroy(standHelperLook.gameObject); standHelperLook = null; }

            float hour = Save.minute / 60f;
            if (StandStaffed && hour >= 8 && hour < 20)
            {
                int level = Save.standLevel;
                float baseRate = level == 1 ? 0.09f : level == 2 ? 0.15f : 0.24f;       // customers per game minute
                float fair = StandFair[level];
                float price = Mathf.Clamp(1.8f - Save.drinkPrice / fair * 0.8f, 0.15f, 1.3f);
                float rating = 0.6f + Save.standRating / 250f;
                float busy = hour >= 11 && hour < 15 ? 1.4f : hour >= 15 && hour < 18 ? 1.2f : 0.8f;
                shopperClock += minutes * baseRate * price * rating * busy * (YouRunStand ? 1 : 0.8f);
                while (shopperClock >= 1)
                {
                    shopperClock -= 1;
                    bool near = (You.transform.position - StandAt).magnitude < 90 && !Inside;
                    if (near && shoppers.Count < 5) SpawnShopper();
                    else if (!near) Sell(null);
                }
            }
            StepShoppers();
        }

        void SpawnShopper()
        {
            var rng = new System.Random(Environment.TickCount + shoppers.Count);
            var body = Avatar.Bodies[rng.Next(Avatar.Bodies.Length)].model;
            var a = Avatar.Spawn(hustleRoot, body, rng.Next(6), rng.Next(8), rng.Next(12), rng.Next(8), "Customer");
            Vector3[] starts = { new Vector3(-50.8f, 0, -76f), new Vector3(-50.8f, 0, -44f), new Vector3(-68f, 0, -70f), new Vector3(-66f, 0, -56f) };
            var from = starts[rng.Next(starts.Length)];
            a.transform.position = from;
            var s = new Shopper { Look = a, Exit = starts[rng.Next(starts.Length)] };
            if (from.x > -52) s.Route.Add(new Vector3(-52.5f, 0, -64f));
            s.Route.Add(QueueSpot(Mathf.Min(QueuedCount(), 3)));
            shoppers.Add(s);
        }

        int QueuedCount() { int n = 0; foreach (var s in shoppers) if (s.State < 2) n++; return n; }

        void StepShoppers()
        {
            float dt = Time.deltaTime;
            int queueIndex = 0;
            for (int i = shoppers.Count - 1; i >= 0; i--) if (shoppers[i].Look == null) shoppers.RemoveAt(i);
            foreach (var s in shoppers)
            {
                var t = s.Look.transform;
                if (s.State < 2)
                {
                    var spot = QueueSpot(queueIndex);
                    if (s.Route.Count > 0) s.Route[s.Route.Count - 1] = spot;
                    queueIndex++;
                }
                if (s.Route.Count > 0)
                {
                    var d = s.Route[0] - t.position; d.y = 0;
                    float step = 1.3f * dt;
                    if (d.magnitude <= step) { t.position = s.Route[0]; s.Route.RemoveAt(0); }
                    else { t.position += d.normalized * step; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), dt * 8); }
                    if (s.Route.Count > 0 || s.State == 2) s.Look.Play("walk", false, true);
                    continue;
                }
                if (s.State == 2) { Destroy(s.Look.gameObject); continue; }
                // Waiting in line, facing the counter.
                s.State = 1;
                s.Look.Play("idle");
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, StandYaw + 180, 0), dt * 6);
                bool front = (t.position - QueueSpot(0)).magnitude < 0.2f;
                if (!front) { var q = QueueSpot(queueIndex - 1); if ((t.position - q).magnitude > 0.05f) s.Route.Add(q); continue; }
                s.Wait += dt;
                if (s.Wait < 1.6f) continue;
                if (!StandStaffed) { s.Wait = 0; if (UnityEngine.Random.value < dt * 0.3f) Leave(s, false); continue; }
                bool bought = Sell(s);
                Leave(s, bought);
            }
        }

        void Leave(Shopper s, bool happy)
        {
            s.State = 2;
            s.Route.Clear();
            s.Route.Add(StandLocal(2.2f, 3.2f));
            s.Route.Add(s.Exit);
            if (happy) Sim.MakeProp(s.Look.Hand, "cup");
            else s.Look.Play("defeat", true);
        }

        /// One customer buys a drink, and maybe a snack. Returns false when sold out.
        bool Sell(Shopper s)
        {
            int fair = StandFair[Save.standLevel];
            if (Save.standCups <= 0)
            {
                Save.standRating = Mathf.Max(0, Save.standRating - 3);
                if (s != null && UnityEngine.Random.value < 0.4f) Toast("Out of lemonade! Make a batch.", true);
                return false;
            }
            Save.standCups--;
            int take = Save.drinkPrice;
            if (Save.standLevel >= 2 && Save.standSnacks > 0 && UnityEngine.Random.value < 0.5f) { Save.standSnacks--; take += Save.snackPrice; }
            Save.standSales++;
            Save.standRating = Mathf.Clamp(Save.standRating + (Save.drinkPrice <= fair ? 0.8f : -(Save.drinkPrice - fair) * 1.2f), 0, 100);
            HustleEarn(take);
            if (s != null)
            {
                Sfx("ui_confirmation_002", 0.3f);
                Burst(StandAt + Vector3.up * 1.6f, Hud.Gold);
            }
            return true;
        }

        void HustleEarn(int amount)
        {
            if (Save.hustleDay != Save.day) { Save.hustleDay = Save.day; Save.hustleToday = 0; }
            Save.money += amount;
            Save.hustleToday += amount;
            Save.hustleTotal += amount;
        }

        // ---------- Happy Paws dog walking ----------

        static Vector3 ClientDoor(int i) => new Vector3(-14 + i * 8.5f - 1.2f, 0, -18.6f);
        int WalkCapacity => Save.walkLevel >= 2 ? 2 : 1;
        const float WalkGoal = 150;

        void SetUpDogClients()
        {
            for (int i = 0; i < Clients.Length; i++)
            {
                int house = i;
                var c = Clients[i];
                var go = new GameObject("Door " + c.family);
                go.transform.SetParent(hustleRoot, false);
                go.transform.position = ClientDoor(i) + new Vector3(0, 0, -0.7f);
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 1.2f, 0); col.size = new Vector3(1.6f, 2.4f, 1.6f);
                // A doormat and a mailbox name plate so you can tell the houses apart.
                Shapes.RoundedBox(go.transform, new Vector3(0, 0.02f, 0.3f), new Vector3(1.0f, 0.03f, 0.6f), Shapes.Mat(Shapes.Hex("#A0603A"), 0.2f), "Mat", false, 0.01f);
                Town.Sign(go.transform.position + new Vector3(0.95f, 1.0f, 0.4f), 0, "The " + c.family, "#3C6E9E", 0.9f, 0.26f, go.transform);
                var t = go.AddComponent<Thing>();
                t.Id = "client" + i;
                t.Title = "The " + c.family + "' house";
                t.Stand = ClientDoor(i);
                t.Face = 180;
                t.Add(new Act { Name = "Pick up " + c.dog, Minutes = 5, Anim = "pickup", Loop = false, Line = "Hi! I'm here for " + c.dog + ".",
                    Blocked = s => s.walkLevel == 0 ? "Start dog walking in the Side hustles app" : !s.walkAsks.Contains(house.ToString()) ? "No walk booked today" : walking.Exists(w => w.house == house) ? "Already walking " + c.dog : walking.Count >= WalkCapacity ? "Your hands are full" : null,
                    OnDone = l => l.StartWalk(house) });
                t.Add(new Act { Name = "Bring " + c.dog + " home", Minutes = 4, Anim = "pickup", Loop = false, Line = c.dog + " had the best time!",
                    Blocked = s => !walking.Exists(w => w.house == house) ? "Not walking " + c.dog : walkMeters < WalkGoal ? "Walk " + Mathf.RoundToInt(WalkGoal) + " m first (" + Mathf.RoundToInt(walkMeters) + " so far)" : null,
                    OnDone = l => l.FinishWalk(house) });
            }
        }

        void NewWalkAsks()
        {
            if (Save.walkLevel == 0) return;
            Save.walkAskDay = Save.day;
            Save.walkAsks.Clear();
            var rng = new System.Random(Save.day * 31 + 7);
            int n = 2 + rng.Next(Save.walkLevel >= 2 ? 3 : 2);
            while (Save.walkAsks.Count < n)
            {
                var h = rng.Next(Clients.Length).ToString();
                if (!Save.walkAsks.Contains(h)) Save.walkAsks.Add(h);
            }
            var names = new List<string>();
            foreach (var h in Save.walkAsks) names.Add(Clients[int.Parse(h)].dog);
            Toast("Dog walks booked today: " + string.Join(", ", names) + ". The houses are across the street.");
        }

        void StartWalk(int house)
        {
            var c = Clients[house];
            var pup = Pup.Spawn(hustleRoot, c.breed, c.dog, Shapes.Hex(c.tint), ClientDoor(house) + new Vector3(0.8f, 0, -0.4f), c.breed == "Husky" ? 1.1f : 0.95f);
            pup.Owner = You.transform;
            pup.Side = walking.Count == 0 ? 1 : -1;
            walking.Add((house, pup));
            if (walking.Count == 1) { walkMeters = 0; lastWalkPos = You.transform.position; }
            Toast("Walk " + c.dog + " " + Mathf.RoundToInt(WalkGoal) + " m around town, then bring them home.");
        }

        void FinishWalk(int house)
        {
            int i = walking.FindIndex(w => w.house == house);
            if (i < 0) return;
            Destroy(walking[i].pup.gameObject);
            walking.RemoveAt(i);
            Save.walkAsks.Remove(house.ToString());
            Save.walksDone++;
            int fit = Skills.Level(Save.skills[(int)Skill.Fitness]);
            int pay = 22 + Save.walkLevel * 4;
            int tip = UnityEngine.Random.Range(0, 5 + fit * 2);
            HustleEarn(pay + tip);
            Sfx("jingle_money", 0.55f);
            Burst(You.Head, Hud.Gold);
            Toast("The " + Clients[house].family + " paid $" + pay + (tip > 0 ? " + $" + tip + " tip" : "") + ". Walks done: " + Save.walksDone + ".");
            if (walking.Count == 0) walkMeters = 0;
        }

        void WalkTick()
        {
            if (walking.Count == 0) return;
            foreach (var w in walking) if (w.pup != null) w.pup.gameObject.SetActive(!InCar && !Inside);
            var p = You.transform.position;
            float d = (p - lastWalkPos).magnitude;
            lastWalkPos = p;
            if (InCar || Inside || d > 2) return;
            if (walkMeters < WalkGoal && walkMeters + d >= WalkGoal) { Toast("That's a good walk! Take " + (walking.Count > 1 ? "them" : Clients[walking[0].house].dog) + " home."); Sfx("ui_confirmation_002", 0.5f); }
            walkMeters += d;
            GainXp(Skill.Fitness, d * 0.25f);
        }

        // ---------- Car flipping ----------

        int UsedPick(int slot, out int condition)
        {
            var rng = new System.Random(Save.usedSeed * 97 + slot * 13);
            condition = 22 + rng.Next(34);
            return rng.Next(UsedCars.Length);
        }

        static int BuyPrice(int model, int condition) => Mathf.RoundToInt(UsedCars[model].value * (0.12f + 0.5f * condition / 100f) / 10f) * 10;
        static int Worth(int model, int condition) => Mathf.RoundToInt(UsedCars[model].value * (0.2f + 0.8f * condition / 100f) / 10f) * 10;

        /// Older paint and grime: darken the model by how worn it is.
        static void Wear(GameObject car, int condition)
        {
            float k = Mathf.Lerp(0.55f, 1f, condition / 100f);
            foreach (var r in car.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                foreach (var m in mats)
                {
                    var c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                    var worn = Color.Lerp(new Color(0.55f, 0.48f, 0.38f), c, k) * k;
                    worn.a = 1;
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", worn);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Lerp(0.05f, 0.5f, condition / 100f));
                }
                r.materials = mats;
            }
        }

        void BuildUsedRow()
        {
            foreach (var g in usedCars) if (g != null) Destroy(g);
            usedCars.Clear();
            var sign = new GameObject("Used sign");
            sign.transform.SetParent(hustleRoot, false);
            usedCars.Add(sign);
            Town.Sign(new Vector3(UsedX[1], 2.75f, -53.2f), 180, Save.lotOwned ? Save.name + "'s Used Cars" : "Fixer-uppers: sold as is", Save.lotOwned ? "#E0A21A" : "#8A5A2E", 3.6f, 0.6f, sign.transform);
            Shapes.Cylinder(sign.transform, new Vector3(UsedX[1] - 1.5f, 1.25f, -53.15f), new Vector3(0.07f, 1.25f, 0.07f), Shapes.Mat(Shapes.Hex("#3A3F4B"), 0.4f), "Post");
            Shapes.Cylinder(sign.transform, new Vector3(UsedX[1] + 1.5f, 1.25f, -53.15f), new Vector3(0.07f, 1.25f, 0.07f), Shapes.Mat(Shapes.Hex("#3A3F4B"), 0.4f), "Post");
            if (Save.lotOwned && lotSeller == null)
            {
                lotSeller = Avatar.Spawn(hustleRoot, "Suit_Male", 3, 0, 1, 0, "Salesperson");
                lotSeller.transform.SetPositionAndRotation(new Vector3(136.4f, 0, -57.6f), Quaternion.Euler(0, 180, 0));
            }
            for (int slot = 0; slot < UsedX.Length; slot++)
            {
                int s = slot;
                int model = UsedPick(slot, out int cond);
                var u = UsedCars[model];
                var holder = Catalog.Spawn(hustleRoot, new[] { u.kit + "-lo", u.kit, "sedan" }, new Vector3(UsedX[slot], 0, UsedZ), 180, new Vector3(2.0f, 1.9f, 4.3f), true, "Used " + u.name);
                Wear(holder, cond);
                var col = holder.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.9f, 0); col.size = new Vector3(2.1f, 1.8f, 4.4f);
                int price = BuyPrice(model, cond);
                Town.Sign(new Vector3(UsedX[slot], 0.55f, UsedZ - 3.0f), 180, "$" + price.ToString("N0"), "#1B2133", 1.3f, 0.42f, holder.transform);
                var t = holder.AddComponent<Thing>();
                t.Id = "used" + slot;
                t.Title = u.name + "  ·  " + cond + "% shape";
                t.Stand = new Vector3(UsedX[slot] - 1.5f, 0, UsedZ - 1.6f);
                t.Face = 60;
                t.Add(new Act { Name = "Look it over", Minutes = 8, Anim = "idle", Line = "Hmm, let's see...",
                    OnDone = l => l.Toast(u.name + " in " + cond + "% shape. Fixed up, it could sell for about $" + Worth(model, Mathf.Min(100, cond + 55)).ToString("N0") + ".") });
                t.Add(new Act { Name = "Buy it as a project", Minutes = 10, Cost = price, Anim = "pickup", Loop = false, Trains = Skill.Business, Xp = 20,
                    Blocked = s2 => s2.flipModel >= 0 ? "Finish your current project first" : null,
                    OnDone = l => l.BuyProject(s, model, cond, price) });
                usedCars.Add(holder);
            }
        }

        void BuyProject(int slot, int model, int condition, int paid)
        {
            Save.flipModel = model;
            Save.flipCondition = condition;
            Save.flipPaid = paid;
            Save.flipWork = 0;
            Save.usedSeed++;
            BuildUsedRow();
            BuildFlipCar();
            Sfx("jingle_money", 0.6f);
            Toast("A tow truck is dropping the " + UsedCars[model].name + " at your place. Fix it up, then sell it!");
        }

        void BuildFlipCar()
        {
            if (flipRoot != null) Destroy(flipRoot.gameObject);
            foreach (var c in flipCells) Home.Grid.Block(c, false);
            flipCells.Clear();
            if (Save.flipModel < 0) return;
            var u = UsedCars[Save.flipModel];
            flipRoot = new GameObject("Project car").transform;
            flipRoot.SetParent(hustleRoot, false);
            flipRoot.position = FlipAt;
            Look.Ground(flipRoot, new Rect(FlipAt.x - 1.8f, FlipAt.z - 3.0f, 3.6f, 6.0f), 0.014f, Look.Concrete(0.3f), "Gravel pad");
            var car = Catalog.Spawn(flipRoot, new[] { u.kit, "sedan" }, Vector3.zero, 180, new Vector3(2.0f, 1.9f, 4.3f), true, u.name);
            Wear(car, Save.flipCondition);
            // Tools and parts around the project.
            if ((Save.flipWork & 2) == 0) Catalog.Spawn(flipRoot, new[] { "debris-tire", "wheel-default" }, new Vector3(1.6f, 0, 1.2f), 30, new Vector3(0.7f, 0.7f, 0.3f), true, "Old tire");
            if ((Save.flipWork & 4) == 0) Catalog.Spawn(flipRoot, new[] { "debris-door", "debris-bumper" }, new Vector3(-1.6f, 0, 1.4f), 80, new Vector3(0.9f, 0.8f, 0.2f), true, "Dented panel");
            Catalog.Spawn(flipRoot, new[] { "cone" }, new Vector3(1.4f, 0, -2.6f), 0, new Vector3(0.35f, 0.5f, 0.35f), true, "Cone");
            Shapes.RoundedBox(flipRoot, new Vector3(-1.5f, 0.2f, -1.6f), new Vector3(0.6f, 0.4f, 0.35f), Shapes.Mat(Shapes.Hex("#D9443A"), 0.5f), "Toolbox", false, 0.04f);
            var col = flipRoot.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.9f, 0); col.size = new Vector3(2.2f, 1.8f, 4.4f);
            for (float a = -2.2f; a <= 2.2f; a += 0.5f)
                for (float b = -1.1f; b <= 1.1f; b += 0.5f)
                {
                    var c = HouseGrid.ToCell(FlipAt + new Vector3(b, 0, a));
                    if (!flipCells.Contains(c) && Home.Grid.InBounds(c)) { flipCells.Add(c); Home.Grid.Block(c); }
                }
            flipThing = flipRoot.gameObject.AddComponent<Thing>();
            flipThing.Id = "flip";
            flipThing.Title = u.name + "  ·  " + Save.flipCondition + "% shape";
            flipThing.Stand = FlipAt + new Vector3(-1.6f, 0, 0.2f);
            flipThing.Face = 90;
            flipThing.Add(new Act { Name = "Look under the hood", Minutes = 10, Anim = "pickup", Trains = Skill.Mechanic, Xp = 20, OnDone = l => l.InspectProject() });
            foreach (var j in FlipJobs)
            {
                var job = j;
                flipThing.Add(new Act { Name = job.name, Minutes = job.minutes, Cost = job.cost, Anim = "pickup", Prop = job.skill == Skill.Mechanic ? "wrench" : null, Trains = job.skill, Xp = 40,
                    Blocked = s => (s.flipWork & job.bit) != 0 ? "Already done" : null, OnDone = l => l.FlipJobDone(job.bit, job.gain, job.done) });
            }
            flipThing.Add(new Act { Name = "Sell it", Minutes = 15, Trains = Skill.Charisma, Xp = 25, Line = "Who wants a great deal?", OnDone = l => l.SellProject() });
        }

        readonly List<Vector2Int> flipCells = new List<Vector2Int>();

        void InspectProject()
        {
            var left = new List<string>();
            foreach (var j in FlipJobs) if ((Save.flipWork & j.bit) == 0) left.Add(j.name.ToLowerInvariant());
            Toast(Save.flipCondition + "% shape, worth about $" + Worth(Save.flipModel, Save.flipCondition).ToString("N0") + " now. " + (left.Count > 0 ? "Still to do: " + string.Join(", ", left) + "." : "Ready to sell!"));
        }

        void FlipJobDone(int bit, int gain, string done)
        {
            int mech = Skills.Level(Save.skills[(int)Skill.Mechanic]);
            Save.flipWork |= bit;
            Save.flipCondition = Mathf.Min(100, Save.flipCondition + gain + mech);
            BuildFlipCar();
            Burst(FlipAt + Vector3.up * 1.8f, Hud.Mint);
            Toast(done + " Now " + Save.flipCondition + "% shape, worth about $" + Worth(Save.flipModel, Save.flipCondition).ToString("N0") + ".");
        }

        static readonly string[] BuyerPics = { "house-with-garden", "graduation-cap", "fuel-pump", "smiling-face-with-sunglasses", "red-heart", "teacup-without-handle" };

        void SellProject()
        {
            int worth = Worth(Save.flipModel, Save.flipCondition);
            int charisma = Skills.Level(Save.skills[(int)Skill.Charisma]);
            var rng = new System.Random(Save.day * 7 + Save.flipCondition);
            string[] buyers = { "Dana from Oak Street", "a college student", "the Pump & Go owner", "a guy named Rocco", "a young couple", "Ms. Albright" };
            Hud.OpenModal("Offers for your " + UsedCars[Save.flipModel].name, new Vector2(960, 560), out var body);
            var info = Ui.Label("Info", body, "You paid $" + Save.flipPaid.ToString("N0") + ". It's in " + Save.flipCondition + "% shape. Fix it up more for better offers.", 23, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(890, 64));
            for (int i = 0; i < 3; i++)
            {
                int offer = Mathf.RoundToInt(worth * (0.84f + (float)rng.NextDouble() * 0.2f + charisma * 0.012f) / 10f) * 10;
                string who = buyers[rng.Next(buyers.Length)];
                int profit = offer - Save.flipPaid;
                PicCard(body, i * 300, 70, 288, 300, ActIcons.Art(BuyerPics[Array.IndexOf(buyers, who)]), who, profit >= 0 ? "$" + profit.ToString("N0") + " profit" : "$" + (-profit).ToString("N0") + " loss", "$" + offer.ToString("N0"), true, false, () => { Hud.CloseModal(); CompleteSale(offer, who); });
            }
            var keep = Hud.Pill(body, "Keep it for now", new Color(1, 1, 1, 0.06f), Hud.Muted, 22, Hud.CloseModal);
            Ui.Place((RectTransform)keep.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(300, 64));
        }

        void CompleteSale(int offer, string who)
        {
            int profit = offer - Save.flipPaid;
            HustleEarn(offer);
            Save.flipsDone++;
            Save.flipModel = -1;
            BuildFlipCar();
            Sfx("jingle_money", 0.8f);
            Burst(You.Head, Hud.Gold);
            Toast("Sold to " + who + " for $" + offer.ToString("N0") + (profit > 0 ? ". You made $" + profit.ToString("N0") + "!" : "."));
        }

        // ---------- Grooming salon ----------

        void BuildSalon()
        {
            if (salonRoot != null) Destroy(salonRoot.gameObject);
            if (!Save.salonOwned) return;
            salonRoot = new GameObject("Happy Paws Grooming").transform;
            salonRoot.SetParent(hustleRoot, false);
            salonRoot.position = SalonAt;
            salonRoot.rotation = Quaternion.Euler(0, 90, 0);         // faces Park Road
            Look.Ground(salonRoot, new Rect(-3.2f, -2.6f, 6.4f, 5.6f), 0.012f, Look.Concrete(0.5f), "Pad");
            Shapes.RoundedBox(salonRoot, new Vector3(0, 1.5f, -0.4f), new Vector3(5.4f, 3.0f, 3.6f), Shapes.Mat(Shapes.Hex("#F7C6D9"), 0.25f), "Walls", false, 0.06f);
            Shapes.RoundedBox(salonRoot, new Vector3(0, 3.1f, -0.4f), new Vector3(5.8f, 0.25f, 4.0f), Shapes.Mat(Shapes.Hex("#FBF7EE"), 0.3f), "Roof", false, 0.05f);
            Shapes.Box(salonRoot, new Vector3(-1.2f, 1.3f, 1.41f), new Vector3(2.0f, 1.4f, 0.05f), Shapes.Mat(Shapes.Hex("#BFDDF0"), 0.85f), "Window");
            Shapes.Box(salonRoot, new Vector3(1.4f, 1.1f, 1.41f), new Vector3(1.0f, 2.2f, 0.05f), Shapes.Mat(Shapes.Hex("#7A4E8A"), 0.4f), "Door");
            var awning = new GameObject("Awning").transform;
            awning.SetParent(salonRoot, false);
            awning.localPosition = new Vector3(0, 2.55f, 1.85f);
            awning.localRotation = Quaternion.Euler(20, 0, 0);
            for (int i = 0; i < 8; i++)
                Shapes.Box(awning, new Vector3(-2.6f + (i + 0.5f) * 0.65f, 0, 0), new Vector3(0.65f, 0.05f, 0.9f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E86BA0" : "#FBF7EE"), 0.4f), "Awning stripe");
            Town.Sign(salonRoot.position + salonRoot.rotation * new Vector3(0, 3.6f, 1.2f), 90, "Happy Paws Grooming", "#C2457A", 4.4f, 0.6f, salonRoot);
            Town.Solids.Add(new Rect(SalonAt.x - 2.2f, SalonAt.z - 3.2f, 4.0f, 5.8f));
        }

        // ---------- Every frame ----------

        void HustleTick(float minutes)
        {
            StandTick(minutes);
            WalkTick();
            GigsTick(minutes);
            if (Save.walkLevel > 0 && Save.walkAskDay != Save.day && Save.minute >= 7 * 60) NewWalkAsks();
            RefreshHustleCard();
        }

        /// Overnight: staff wages and the businesses that run themselves.
        void HustleNewDay()
        {
            int net = 0;
            var parts = new List<string>();
            if (Save.standHelper && Save.standLevel > 0) { Save.money -= 45; net -= 45; parts.Add("stand helper wage -$45"); }
            if (Save.salonOwned) { int s = 190 + UnityEngine.Random.Range(0, 60); Save.money += s; net += s; parts.Add("grooming salon +$" + s); }
            if (Save.lotOwned) { int s = 260 + UnityEngine.Random.Range(0, 120); Save.money += s; net += s; parts.Add("used-car lot +$" + s); }
            if (parts.Count > 0) Toast("Overnight: " + string.Join(", ", parts) + ".");
            Save.hustleTotal += Mathf.Max(0, net);
            // Unfinished walks go home on their own.
            foreach (var w in walking) if (w.pup != null) Destroy(w.pup.gameObject);
            walking.Clear();
            GigsNewDay();
        }

        // ---------- Status card ----------

        void BuildHustleCard()
        {
            var card = Hud.Card("Hustle", Hud.Safe, Hud.Glass);
            hustleCard = card.rectTransform;
            Ui.Place(hustleCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -150), new Vector2(430, 130));
            hustleTitle = Ui.Label("Title", card.transform, "", 24, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(hustleTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -14), new Vector2(390, 32));
            hustleLines = Ui.Label("Lines", card.transform, "", 20, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(hustleLines.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -50), new Vector2(390, 80));
            hustleCard.gameObject.SetActive(false);
        }

        void RefreshHustleCard()
        {
            if (hustleCard == null) return;
            string title = null, lines = null;
            if (!Inside && !InCar)
            {
                if (walking.Count > 0)
                {
                    var names = new List<string>();
                    foreach (var w in walking) names.Add(Clients[w.house].dog);
                    title = "Walking " + string.Join(" & ", names);
                    lines = Mathf.RoundToInt(Mathf.Min(walkMeters, WalkGoal)) + " of " + Mathf.RoundToInt(WalkGoal) + " m" + (walkMeters >= WalkGoal ? "  ·  take them home!" : "");
                }
                else if (Save.standLevel > 0 && (You.transform.position - StandAt).magnitude < 22)
                {
                    title = StandNames[Save.standLevel] + (Save.standOpen ? "  ·  Open" : "  ·  Closed");
                    lines = Save.standCups + " drinks" + (Save.standLevel >= 2 ? ", " + Save.standSnacks + " snacks" : "") + "  ·  " + Save.standSupplies + " in supplies"
                        + "\n$" + (Save.hustleDay == Save.day ? Save.hustleToday : 0) + " today  ·  rated " + Mathf.RoundToInt(Save.standRating) + "%";
                }
                else if (Save.flipModel >= 0 && (You.transform.position - FlipAt).magnitude < 9)
                {
                    title = UsedCars[Save.flipModel].name + "  ·  " + Save.flipCondition + "%";
                    lines = "Paid $" + Save.flipPaid.ToString("N0") + "  ·  worth $" + Worth(Save.flipModel, Save.flipCondition).ToString("N0") + " now";
                }
            }
            bool show = title != null;
            if (hustleCard.gameObject.activeSelf != show) hustleCard.gameObject.SetActive(show);
            if (!show) return;
            hustleTitle.text = title;
            hustleLines.text = lines;
            hustleCard.sizeDelta = new Vector2(430, lines.Contains("\n") ? 124 : 96);
        }

        // ---------- The Side hustles app ----------

        public void OpenHustles()
        {
            Hud.OpenModal("Side hustles", new Vector2(1500, 720), out var body);
            var sum = Ui.Label("Sum", body, "Today $" + (Save.hustleDay == Save.day ? Save.hustleToday : 0).ToString("N0") + "  ·  all time $" + Save.hustleTotal.ToString("N0"), 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(800, 30));
            HustlePager(body);
            if (hustlePage == 1) { OpenGigs(body); return; }
            if (hustlePage == 2) { NightCard(body); CrewCard(body); TurfCard(body); return; }
            if (hustlePage == 3) { KingpinCard(body); SchoolCard(body); PharmacyCard(body); return; }
            if (hustlePage == 4) { NightlifeCard(body); return; }
            if (hustlePage == 5) { NetworkPage(body); return; }
            if (hustlePage == 6) { HitJobsPage(body); return; }
            if (hustlePage == 7) { CrewWarPage(body); return; }
            if (hustlePage == 8) { SmugglePage(body); return; }
            if (hustlePage == QuickPage) { QuickCashPage(body); return; }
            if (hustlePage == FlipsPage) { FlipsCards(body); return; }
            if (hustlePage == DesignPage) { DesignCards(body); return; }
            if (hustlePage == HarborPage) { HarborCards(body); return; }
            if (hustlePage == FunPage) { FunCards(body); return; }
            if (hustlePage == AutoPage) { AutoCards(body); return; }
            if (hustlePage == CasinoPage) { CasinoCards(body); return; }
            if (hustlePage == AirPage) { FieldCards(body); return; }

            // Lemon Drop.
            var standLines = Save.standLevel == 0
                ? "Set up a lemonade stand by the path into Maple Park. Make drinks, open up and sell to people strolling by."
                : StandNames[Save.standLevel] + ", " + Save.standSales + " sold.\nCustomers like it " + Mathf.RoundToInt(Save.standRating) + "%." + (Save.standHelper ? "\nHelper on shift 9 to 6 ($45/day)." : "");
            var standButtons = new List<(string, bool, Action)>();
            if (Save.standLevel == 0) standButtons.Add(("Go set it up · $" + StandCost[0], true, () => { Hud.CloseModal(); GoTo(standThing, "Set up a lemonade stand"); }));
            else if (Save.standLevel < 3)
            {
                int need = Save.standLevel == 1 ? 40 : 150;
                bool ok = Save.standSales >= need && CanBuy(Save, StandCost[Save.standLevel]);
                standButtons.Add((Save.standSales < need ? "Upgrade at " + need + " sales" : (Save.standLevel == 1 ? "Bigger stand · $" : "Food truck · $") + StandCost[Save.standLevel].ToString("N0"), ok, () => { Spend(StandCost[Save.standLevel], "Upgrade"); Hud.CloseModal(); UpgradeStand(); }));
            }
            if (Save.standLevel > 0)
                standButtons.Add((Save.standHelper ? "Let the helper go" : "Hire a helper · $45/day", true, () => { Save.standHelper = !Save.standHelper; Toast(Save.standHelper ? "Sam will run the stand 9 to 6 when it's open." : "You're on your own at the stand again."); Hud.CloseModal(); OpenHustles(); }));
            HustleCard(body, 0, "Lemon Drop", "cup", "#E0A21A", standLines, standButtons);

            // Happy Paws.
            var walkLines = Save.walkLevel == 0
                ? "Walk the neighbors' dogs across the street. Each walk pays $22 plus tips, and builds Fitness."
                : (Save.walkLevel >= 2 ? "Two dogs at a time. " : "") + Save.walksDone + " walks done.\nBooked today: " + (Save.walkAsks.Count == 0 ? "none" : string.Join(", ", Save.walkAsks.ConvertAll(h => Clients[int.Parse(h)].dog))) + "." + (Save.salonOwned ? "\nSalon earns about $200 a night." : "");
            var walkButtons = new List<(string, bool, Action)>();
            if (Save.walkLevel == 0) walkButtons.Add(("Post flyers · $10", CanBuy(Save, 10), () => { Spend(10, "Flyers"); Save.walkLevel = 1; Hud.CloseModal(); NewWalkAsks(); Sfx("jingle_skill", 0.6f); }));
            else if (Save.walkLevel == 1) walkButtons.Add((Save.walksDone < 6 ? "Two dogs at once at 6 walks" : "Double leash · $120", Save.walksDone >= 6 && CanBuy(Save, 120), () => { Spend(120, "Double leash"); Save.walkLevel = 2; Hud.CloseModal(); Toast("Now you can walk two dogs at once."); }));
            else if (!Save.salonOwned) walkButtons.Add((Save.walksDone < 15 ? "Grooming salon at 15 walks" : "Open a grooming salon · $4,500", Save.walksDone >= 15 && CanBuy(Save, 4500), () => { PayBusiness(4500, "Grooming salon"); Save.salonOwned = true; Save.walkLevel = 3; Hud.CloseModal(); BuildSalon(); Burst(SalonAt + Vector3.up * 3, Hud.Gold); Toast("Happy Paws Grooming is open in Maple Park, with a groomer on staff!"); }));
            HustleCard(body, 1, "Happy Paws", "heart", "#E86BA0", walkLines, walkButtons);

            // Car flips.
            var flipLines = Save.flipModel >= 0
                ? "Project: " + UsedCars[Save.flipModel].name + ", " + Save.flipCondition + "% shape.\nWorth about $" + Worth(Save.flipModel, Save.flipCondition).ToString("N0") + "." + "\n" + Save.flipsDone + " flipped so far."
                : "Buy a beat-up car on the fixer-upper row at Row Motors, fix it in your yard, then sell it for more.\n" + Save.flipsDone + " flipped so far." + (Save.lotOwned ? "\nYour lot earns about $300 a night." : "");
            var flipButtons = new List<(string, bool, Action)>();
            if (!Save.lotOwned) flipButtons.Add((Save.flipsDone < 3 ? "Used-car lot at 3 flips" : "Open a used-car lot · $7,500", Save.flipsDone >= 3 && CanBuy(Save, 7500), () => { PayBusiness(7500, "Used-car lot"); Save.lotOwned = true; Hud.CloseModal(); BuildUsedRow(); Toast(Save.name + "'s Used Cars is open on Auto Row, with a salesperson on staff!"); }));
            HustleCard(body, 2, "Car flips", "car", "#3B4A63", flipLines, flipButtons);
        }

        void HustleCard(RectTransform body, int col, string name, string icon, string color, string text, List<(string label, bool enabled, Action click)> buttons)
        {
            float w = 378, h = 500;
            var card = Hud.Card(name, body, new Color(1, 1, 1, 0.07f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(266 + col * (w + 16), -44), new Vector2(w, h));
            Hud.ArtBand(card.transform, new Vector2(14, -14), new Vector2(w - 28, 176), Shapes.Hex(color), ActIcons.Card(name, icon), 144);
            var title = Ui.Label("Name", card.transform, name, 30, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -200), new Vector2(w - 36, 40));
            var t = Ui.Label("Text", card.transform, text, 19, Hud.Muted, false, TextAnchor.UpperLeft);
            Hud.Fit(t, 12);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -242), new Vector2(w - 40, h - 242 - 24 - buttons.Count * 72));
            for (int i = 0; i < buttons.Count; i++)
            {
                var (label, enabled, click) = buttons[i];
                bool primary = i == 0 && enabled;
                var b = Hud.Pill(card.transform, label, primary ? Hud.Mint : enabled ? new Color(1, 1, 1, 0.14f) : new Color(1, 1, 1, 0.06f), primary ? Hud.Ink : enabled ? Color.white : Hud.Muted, 20, () => { if (enabled) click(); else Sfx("ui_error_004", 0.4f); });
                Ui.Place((RectTransform)b.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16 + (buttons.Count - 1 - i) * 72), new Vector2(w - 32, 62));
            }
        }

        /// Walks you over to a thing and starts an action there.
        void GoTo(Thing t, string act)
        {
            var a = t.Get(act);
            if (a == null) return;
            if (InCar) { Toast("Drive over and tap it when you get there."); return; }
            You.Enqueue(t, a);
            Rig.FollowTarget = You.transform;
        }

        // ---------- Screenshot tour ----------

        IEnumerator HustleShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            Save.day = 2; Save.minute = 12 * 60;
            Save.money = 9000;
            OpenHustles();
            yield return snap("35-hustles", 1.4f);
            Hud.CloseModal();
            // The stand, open and busy.
            Save.standLevel = 0;
            UpgradeStand();
            Save.standCups = 30; Save.standOpen = true;
            You.ResetAll();
            You.Place(SellerSpot, StandYaw);
            You.Enqueue(standThing, standThing.Get("Run the stand"));
            for (int i = 0; i < 3; i++) { SpawnShopper(); var sh = shoppers[shoppers.Count - 1]; sh.Look.transform.position = QueueSpot(i) + new Vector3(0.6f, 0, -0.8f); sh.Route.Clear(); sh.Route.Add(QueueSpot(i)); }
            Cam(StandAt + new Vector3(0, 0, -1.8f), 340, 32, 10f);
            yield return snap("36-lemonade-stand", 7f);
            // Bigger stand, then the food truck.
            Save.standLevel = 1; UpgradeStand();
            You.Place(SellerSpot, StandYaw);
            Cam(StandAt + new Vector3(0, 0, -1.8f), 20, 30, 10f);
            yield return snap("37-bigger-stand", 2.5f);
            Save.standLevel = 2; UpgradeStand();
            You.ResetAll();
            You.Place(SellerSpot, StandYaw);
            Cam(StandAt + new Vector3(0, 0, -1.8f), 335, 28, 13f);
            yield return snap("38-food-truck", 3f);
            // Dog walking with a client's dog.
            Save.walkLevel = 2; NewWalkAsks();
            You.ResetAll();
            You.Place(ClientDoor(int.Parse(Save.walkAsks[0])), 90);
            StartWalk(int.Parse(Save.walkAsks[0]));
            StartWalk(int.Parse(Save.walkAsks[1]));
            You.WalkTo(You.transform.position + new Vector3(9, 0, 0));
            Rig.FollowTarget = You.transform; Rig.Yaw = 160; Rig.Pitch = 44; Rig.Distance = 9;
            yield return snap("39-dog-walk", 4f);
            HustleNewDay();
            // A fixer-upper at Row Motors and the project at home.
            Cam(new Vector3(UsedX[1], 0, UsedZ), 20, 30, 12f);
            yield return snap("40-fixer-uppers", 2f);
            int model = UsedPick(1, out int cond);
            BuyProject(1, model, cond, BuyPrice(model, cond));
            You.ResetAll();
            You.Place(flipThing.Stand, 90);
            You.Enqueue(flipThing, flipThing.Get("Fix the engine"));
            Cam(FlipAt, 230, 36, 9f);
            yield return snap("41-project-car", 4f);
            You.ResetAll();
            SellProject();
            yield return snap("42-offers", 1.2f);
            Hud.CloseModal();
            Save.salonOwned = true; BuildSalon();
            Cam(SalonAt, 250, 32, 14f);
            yield return snap("43-salon", 2f);
        }
    }
}
