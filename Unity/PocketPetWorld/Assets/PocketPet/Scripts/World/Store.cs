using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What a store sells.
    public class StoreItem
    {
        public string Id, Name, About, Section;
        public string Use;            // "carry" (cafe order, enjoyed at a seat), "pantry" (groceries), "toy"
        public int Price;
        public float Hunger, Fun, Comfort;
        public LifeStage Min = LifeStage.Baby;
        public Color Color;
        public bool Seasonal, Drink;
        public bool InSeason => !Seasonal || DateTime.Now.Month >= 11 || DateTime.Now.Month == 1;
    }

    /// A walk-in shop: the cafe, the toy shop and the grocery store. The pet walks in,
    /// browses shelves (or the cafe counter), puts things in its cart, pays at the
    /// register, and carries a bag (or a cup) back out.
    public class Store : MonoBehaviour
    {
        public string Title, Brand;
        public RectInt Area;
        public Color BrandColor;
        public bool IsWork;                   // the office and the lab: walk-in workplaces, not shops
        public bool UsesCart;                 // the grocery store and toy shop have carts; the cafe has a counter
        public Interactable Register { get; private set; }
        public readonly List<Interactable> Sections = new List<Interactable>();
        public readonly Dictionary<Interactable, string> SectionOf = new Dictionary<Interactable, string>();
        public readonly List<Interactable> Seats = new List<Interactable>();
        public List<StoreItem> Items = new List<StoreItem>();
        public Vector3 Entrance;

        readonly List<Renderer> hideWhenInside = new List<Renderer>();
        Transform watch;
        House house;
        public House Owner => house;
        Outdoors world;

        public static readonly List<Store> All = new List<Store>();

        static Material M(string hex, float s = 0.3f) => Shapes.Mat(Shapes.Hex(hex), s);
        static Color C(string hex) => Shapes.Hex(hex);

        public bool Inside(Vector3 p) => p.x > Area.xMin + 0.8f && p.x < Area.xMax - 0.8f && p.z > Area.yMin + 0.8f && p.z < Area.yMax - 0.7f;
        public static Store At(Vector3 p) => All.Find(s => s.Inside(p));
        public void Watch(Transform pet) => watch = pet;
        public StoreItem Find(string id) => Items.Find(i => i.Id == id);
        public static StoreItem FindAny(string id)
        {
            foreach (var s in All) { var i = s.Find(id); if (i != null) return i; }
            return null;
        }
        public static Store Of(string itemId) => All.Find(s => s.Find(itemId) != null);

        void Update()
        {
            if (watch == null) return;
            bool show = !Inside(watch.position);
            foreach (var r in hideWhenInside) if (r != null && r.enabled != show) r.enabled = show;
        }

        // ---------- Building ----------

        internal static Store Shell(Transform parent, House house, Outdoors world, string title, string brand, RectInt area, string wallHex, string brandHex, string floorHex)
        {
            var go = new GameObject(title);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Store>();
            s.Title = title; s.Brand = brand; s.Area = area; s.BrandColor = C(brandHex);
            s.house = house; s.world = world;
            All.Add(s);
            // Store floors are inside: no grass.
            for (int x = area.xMin - 1; x <= area.xMax; x++)
                for (int z = area.yMin - 1; z <= area.yMax; z++)
                    world.NoGrass.Add(new Vector2Int(x, z));

            var t = go.transform;
            float h = 3.0f;
            float x0 = area.xMin, x1 = area.xMax, z0 = area.yMin, z1 = area.yMax;
            float cx = Mathf.Floor((x0 + x1) * 0.5f);
            var wall = M(wallHex, 0.15f);
            var brandMat = M(brandHex, 0.35f);
            Shapes.RoundedBox(t, new Vector3((x0 + x1) / 2, 0f, (z0 + z1) / 2), new Vector3(x1 - x0 - 0.2f, 0.06f, z1 - z0 - 0.2f), M(floorHex, 0.4f), "Floor", false, 0.02f);
            Shapes.RoundedBox(t, new Vector3((x0 + x1) / 2, h / 2, z0 + 0.15f), new Vector3(x1 - x0, h, 0.3f), wall, "Back wall", false, 0.04f);
            Shapes.RoundedBox(t, new Vector3(x0 + 0.15f, h / 2, (z0 + z1) / 2), new Vector3(0.3f, h, z1 - z0), wall, "Side wall", false, 0.04f);
            Shapes.RoundedBox(t, new Vector3(x1 - 0.15f, h / 2, (z0 + z1) / 2), new Vector3(0.3f, h, z1 - z0), wall, "Side wall", false, 0.04f);
            Shapes.RoundedBox(t, new Vector3((x0 + x1) / 2, 0.4f, z0 + 0.32f), new Vector3(x1 - x0 - 0.6f, 0.8f, 0.04f), brandMat, "Wainscot", false, 0.02f);

            // Front: big windows either side of a doorway.
            float left = cx - 1f - x0, right = x1 - (cx + 1f);
            s.Hide(Shapes.RoundedBox(t, new Vector3(x0 + left / 2, h / 2, z1 - 0.1f), new Vector3(left, h, 0.12f), M("#BFE3F0", 0.9f), "Window", false, 0.02f));
            s.Hide(Shapes.RoundedBox(t, new Vector3(x1 - right / 2, h / 2, z1 - 0.1f), new Vector3(right, h, 0.12f), M("#BFE3F0", 0.9f), "Window", false, 0.02f));
            s.Hide(Shapes.RoundedBox(t, new Vector3(cx, h - 0.3f, z1 - 0.1f), new Vector3(2f, 0.6f, 0.14f), brandMat, "Door top", false, 0.02f));
            // Striped awning.
            int stripes = Mathf.RoundToInt(x1 - x0) * 2;
            for (int i = 0; i < stripes; i++)
                s.Hide(Shapes.RoundedBox(t, new Vector3(x0 + 0.25f + i * (x1 - x0 - 0.5f) / (stripes - 1), h + 0.05f, z1 + 0.4f), new Vector3((x1 - x0) / stripes + 0.02f, 0.1f, 0.9f), i % 2 == 0 ? brandMat : M("#FFFFFF", 0.3f), "Awning", false, 0.02f));
            // Roof and sign, hidden when the pet is inside so you can see in.
            s.Hide(Shapes.RoundedBox(t, new Vector3((x0 + x1) / 2, h + 0.2f, (z0 + z1) / 2), new Vector3(x1 - x0 + 0.3f, 0.4f, z1 - z0 + 0.3f), M("#4A4658", 0.3f), "Roof", false, 0.08f));
            s.Hide(Shapes.RoundedBox(t, new Vector3(cx, h + 0.8f, z1 - 0.25f), new Vector3(Mathf.Min(4.4f, x1 - x0 - 0.5f), 0.8f, 0.15f), brandMat, "Sign", false, 0.08f));
            var text = Sign(t, brand, new Vector3(cx, h + 0.8f, z1 - 0.15f), Color.white);
            if (text != null) s.hideWhenInside.Add(text);
            // Pendant lights.
            for (float x = x0 + 1.5f; x < x1 - 1f; x += 2.5f)
            {
                Shapes.Cylinder(t, new Vector3(x, 2.8f, (z0 + z1) / 2), new Vector3(0.015f, 0.2f, 0.015f), M("#3E3A48"), "Cord");
                Shapes.Ball(t, new Vector3(x, 2.55f, (z0 + z1) / 2), 0.28f, Shapes.Glow(C("#FFE2A8")), "Light");
            }

            // Walls block walking; the doorway stays open.
            for (int x = area.xMin; x < area.xMax; x++)
                for (int z = area.yMin; z < area.yMax; z++)
                {
                    bool edge = x == area.xMin || x == area.xMax - 1 || z == area.yMin || z == area.yMax - 1;
                    bool door = z == area.yMax - 1 && (x == (int)cx || x == (int)cx - 1);
                    if (edge && !door) house.Grid.Block(new Vector2Int(x, z));
                }
            s.Entrance = new Vector3(cx, 0, z1 - 1.5f);
            return s;
        }

        void Hide(GameObject go) { var r = go.GetComponent<Renderer>(); if (r != null) hideWhenInside.Add(r); }

        public static Renderer Sign(Transform parent, string text, Vector3 position, Color color)
        {
            var font = Ui.Bold;
            if (font == null) return null;
            var go = new GameObject("Sign text");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.045f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = font.material;
            return r;
        }

        Interactable Spot(string title, Vector3 at, Vector3 use, Vector3 size, string action, string line)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, size.y / 2, 0);
            col.size = size;
            var spot = go.AddComponent<Interactable>();
            spot.Title = title;
            spot.UsePoint = use;
            spot.FacePoint = at;
            spot.Autonomous = false;
            spot.Add(action, NeedKind.Fun, 0.03f, 1.2f, PetPose.Stand, line).With(xp: 1);
            house.Objects.Add(spot);
            return spot;
        }

        Interactable AddSection(string section, Vector3 at, Vector3 use, Vector3 size)
        {
            var spot = Spot(section, at, use, size, "Browse " + section.ToLowerInvariant(), "Ooh, let's see...");
            // Taps go to the products on the shelf; walking up and pressing Use still opens the list.
            var col = spot.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Sections.Add(spot);
            SectionOf[spot] = section;
            return spot;
        }

        void AddRegister(Vector3 at, Vector3 use, string title, string action, string line)
        {
            Register = Spot(title, at, use, new Vector3(1.6f, 1.3f, 0.9f), action, line);
            Register.OnMap = true;
            world.Places.Add(new Outdoors.Place { Name = Title, Point = Entrance, Spot = Register });
        }

        void Block(int x, int z) => house.Grid.Block(new Vector2Int(x, z));

        /// A shelf unit packed with goods: several tiers, each lined with little products.
        static readonly System.Collections.Generic.Dictionary<string, string> FoodModels = new System.Collections.Generic.Dictionary<string, string>
        {
            { "apples", "apple" }, { "bananas", "banana" }, { "berries", "strawberry" }, { "carrots", "carrot" },
            { "bread", "loaf" }, { "bagels", "bread" }, { "cupcakes", "cupcake" }, { "pasta", "bag" },
            { "soup", "can" }, { "honey", "honey" }, { "gummies", "candy-bar" }, { "popcorn", "bowl-cereal" },
            { "kibble", "bag" }, { "biscuits", "cookie-chocolate" }, { "juice", "soda-bottle" }, { "lemonade", "soda-bottle" },
            { "milk", "carton" }, { "cheese", "cheese" }, { "yogurt", "ice-cream-cup" }, { "eggs", "egg" },
            { "icecream", "ice-cream-cup" }, { "pizza", "pizza-box" }, { "candycane", "lollypop" }, { "crackers", "chocolate" },
        };

        void StockedShelf(Vector3 center, float length, float depth, int tiers, bool alongZ, bool twoSided, string[] palette, System.Random rng, string kind, string section = null)
        {
            var t = transform;
            // Real products from this section, each in a row of a few, so you can tap one to grab it.
            var goods = section == null ? null : Items.FindAll(i => i.Section == section && i.InSeason);
            if (goods != null && goods.Count == 0) goods = null;
            int goodsIndex = 0, facing = 0;
            float h = 0.42f * tiers + 0.2f;
            var size = alongZ ? new Vector3(depth, h, length) : new Vector3(length, h, depth);
            Shapes.RoundedBox(t, center + Vector3.up * h / 2, size * 0.98f, M("#F2F0EC", 0.3f), "Shelf", false, 0.03f);
            var sideMat = Shapes.Mat(BrandColor, 0.3f);
            if (alongZ)
            {
                Shapes.RoundedBox(t, center + new Vector3(0, h / 2, -length / 2), new Vector3(depth + 0.04f, h + 0.05f, 0.05f), sideMat, "End", false, 0.02f);
                Shapes.RoundedBox(t, center + new Vector3(0, h / 2, length / 2), new Vector3(depth + 0.04f, h + 0.05f, 0.05f), sideMat, "End", false, 0.02f);
            }
            else
            {
                Shapes.RoundedBox(t, center + new Vector3(-length / 2, h / 2, 0), new Vector3(0.05f, h + 0.05f, depth + 0.04f), sideMat, "End", false, 0.02f);
                Shapes.RoundedBox(t, center + new Vector3(length / 2, h / 2, 0), new Vector3(0.05f, h + 0.05f, depth + 0.04f), sideMat, "End", false, 0.02f);
            }
            int faces = twoSided ? 2 : 1;
            for (int f = 0; f < faces; f++)
            {
                float side = (f == 0 ? 1 : -1) * (depth / 2 + 0.02f);
                for (int tier = 0; tier < tiers; tier++)
                {
                    float y = 0.18f + tier * 0.42f;
                    Shapes.RoundedBox(t, center + (alongZ ? new Vector3(side * 0.5f, y - 0.02f, 0) : new Vector3(0, y - 0.02f, side * 0.5f)),
                        alongZ ? new Vector3(depth / 2 + 0.06f, 0.03f, length - 0.1f) : new Vector3(length - 0.1f, 0.03f, depth / 2 + 0.06f), M("#D8D4CC", 0.4f), "Tier", false, 0.01f);
                    float pos = -length / 2 + 0.12f;
                    while (pos < length / 2 - 0.12f)
                    {
                        StoreItem good = null;
                        if (goods != null)
                        {
                            good = goods[goodsIndex % goods.Count];
                            if (++facing >= 3) { facing = 0; goodsIndex++; }
                        }
                        var hex = good != null ? "#" + ColorUtility.ToHtmlStringRGB(good.Color) : palette[rng.Next(palette.Length)];
                        float w = good != null ? 0.15f : 0.1f + (float)rng.NextDouble() * 0.1f, hh = good != null ? 0.22f : 0.14f + (float)rng.NextDouble() * 0.16f;
                        var inward = side * 0.55f;
                        var p = center + (alongZ ? new Vector3(inward, y, pos + w / 2) : new Vector3(pos + w / 2, y, inward));
                        int shape = kind == "mixed" ? (good != null ? goodsIndex % 3 : rng.Next(3)) : kind == "round" ? 2 : kind == "bottle" ? 1 : 0;
                        GameObject unit;
                        switch (shape)
                        {
                            case 0:
                                unit = Shapes.RoundedBox(t, p + Vector3.up * hh / 2, new Vector3(w, hh, 0.14f), M(hex, 0.25f), "Box", false, 0.015f);
                                break;
                            case 1:
                                unit = Shapes.Cylinder(t, p + Vector3.up * hh / 2, new Vector3(w * 0.8f, hh / 2, w * 0.8f), M(hex, 0.5f), "Can");
                                break;
                            default:
                                unit = Shapes.Ball(t, p + Vector3.up * w * 0.5f, w, M(hex, 0.35f), "Round");
                                break;
                        }
                        if (good != null && FoodModels.TryGetValue(good.Id, out var modelName) && Catalog.Find(modelName) != null)
                        {
                            // A real food model in place of the plain shape.
                            Destroy(unit);
                            float yaw = alongZ ? (side > 0 ? 90 : 270) : (side > 0 ? 0 : 180);
                            unit = Catalog.Spawn(t, new[] { modelName }, p, yaw + rng.Next(-12, 12), new Vector3(w + 0.02f, hh + 0.04f, w + 0.02f), true, good.Name);
                        }
                        if (good != null) ShelfProduct.Tag(unit, this, good);
                        pos += w + 0.03f;
                    }
                }
            }
        }

        // ---------- The three stores ----------

        public static Store BuildCafe(Transform parent, House house, Outdoors world)
        {
            var s = Shell(parent, house, world, "Cafe", "Bean & Bloom", new RectInt(-10, -19, 8, 6), "#F6E7D4", "#2F5D50", "#B98A63");
            s.UsesCart = false;
            s.Items = CafeMenu();
            var t = s.transform;
            float x0 = s.Area.xMin, z0 = s.Area.yMin, z1 = s.Area.yMax, x1 = s.Area.xMax;
            float counterZ = z0 + 1.5f;
            // Counter with espresso machines, a pastry case and the register.
            for (int i = 0; i < 4; i++)
                Catalog.Spawn(t, new[] { "kitchenBar", "kitchenCabinet" }, new Vector3(x0 + 2.5f + i, 0, counterZ), 180, new Vector3(1.0f, 1.0f, 0.8f), true, "Counter");
            for (int i = 0; i < 4; i++) s.Block((int)x0 + 2 + i, (int)z0 + 1);
            Catalog.Spawn(t, new[] { "kitchenCoffeeMachine" }, new Vector3(x0 + 2.4f, 1.0f, counterZ - 0.1f), 180, new Vector3(0.45f, 0.5f, 0.4f), true, "Espresso machine");
            Catalog.Spawn(t, new[] { "kitchenCoffeeMachine" }, new Vector3(x0 + 3.0f, 1.0f, counterZ - 0.1f), 180, new Vector3(0.45f, 0.5f, 0.4f), true, "Espresso machine");
            Shapes.RoundedBox(t, new Vector3(x0 + 4.4f, 1.22f, counterZ + 0.05f), new Vector3(1.1f, 0.45f, 0.55f), M("#D6F0F7", 0.95f), "Pastry case", false, 0.03f);
            string[] treats = { "#E8B872", "#FF9EC0", "#7A6FB5", "#B07A4F", "#F2C14E" };
            for (int i = 0; i < 5; i++)
                Shapes.Ball(t, new Vector3(x0 + 4.0f + i * 0.2f, 1.1f, counterZ + 0.05f), 0.15f, M(treats[i], 0.3f), "Treat");
            Shapes.RoundedBox(t, new Vector3(x0 + 5.3f, 1.15f, counterZ), new Vector3(0.35f, 0.3f, 0.3f), M("#3E3A48", 0.5f), "Register", false, 0.03f);
            Shapes.RoundedBox(t, new Vector3(x0 + 5.3f, 1.35f, counterZ + 0.05f), new Vector3(0.3f, 0.2f, 0.04f), Shapes.Glow(C("#9FE3C8")), "Screen", false, 0.01f);
            for (int i = 0; i < 3; i++)
            {
                Shapes.RoundedBox(t, new Vector3(x0 + 2.6f + i * 1.4f, 2.2f, z0 + 0.33f), new Vector3(1.25f, 0.8f, 0.05f), M("#2A2A2E", 0.2f), "Menu board", false, 0.03f);
                for (int l = 0; l < 4; l++)
                    Shapes.RoundedBox(t, new Vector3(x0 + 2.6f + i * 1.4f, 2.45f - l * 0.17f, z0 + 0.37f), new Vector3(0.9f, 0.04f, 0.01f), M("#F6E7D4", 0.2f), "Menu line", false, 0.005f);
            }
            Catalog.Spawn(t, new[] { "pottedPlant" }, new Vector3(x0 + 0.8f, 0, z0 + 0.8f), 0, new Vector3(0.6f, 1.3f, 0.6f), true, "Plant");
            s.AddRegister(new Vector3(x0 + 4.5f, 0, counterZ), new Vector3(x0 + 4.5f, 0, counterZ + 1.3f), "Cafe", "Order at the counter", "Hi! Can I see the menu?");
            // Tables by the windows.
            var tables = new[] { new Vector3(x0 + 1.5f, 0, z1 - 1.5f), new Vector3(x1 - 1.5f, 0, z1 - 1.5f) };
            float cx = (x0 + x1) / 2;
            foreach (var p in tables)
            {
                Catalog.Spawn(t, new[] { "tableRound" }, p, 0, new Vector3(0.8f, 0.75f, 0.8f), true, "Cafe table");
                var seat = p + new Vector3(p.x < cx ? 0.8f : -0.8f, 0, 0);
                Catalog.Spawn(t, new[] { "chairCushion", "chair" }, seat, p.x < cx ? 90 : 270, new Vector3(0.5f, 0.9f, 0.5f), true, "Cafe chair");
                house.Grid.Block(HouseGrid.ToCell(p));
                var table = s.Spot("Cafe table", p, seat, new Vector3(1f, 0.9f, 1f), "Sit and people-watch", "Cozy in here!");
                table.Actions[0].Need = NeedKind.Social; table.Actions[0].Gain = 0.3f; table.Actions[0].Seconds = 8; table.Actions[0].Pose = PetPose.Sit;
                s.Seats.Add(table);
            }
            return s;
        }

        public static Store BuildToyShop(Transform parent, House house, Outdoors world)
        {
            var s = Shell(parent, house, world, "Toy shop", "Tumble Toys", new RectInt(-1, -19, 8, 6), "#E6F3FB", "#7C5CFF", "#F3E9FF");
            s.UsesCart = true;
            s.Items = ToyStock();
            var t = s.transform;
            var rng = new System.Random(5);
            float x0 = s.Area.xMin, z0 = s.Area.yMin;
            string[] bright = { "#FF6B8A", "#FFD45C", "#6FD3FF", "#8BE07A", "#B9A4FF", "#FF9F5A", "#FFFFFF" };
            // Back wall shelves: plush and cuddly.
            s.StockedShelf(new Vector3(x0 + 2.5f, 0, z0 + 1.35f), 3.0f, 0.5f, 4, false, false, new[] { "#C98F5E", "#FFC2D6", "#FFFFFF", "#B9A4FF", "#FFD45C" }, rng, "round", "Plush & cuddly");
            for (int x = 1; x <= 3; x++) s.Block((int)x0 + x, (int)z0 + 1);
            var bear = Catalog.Spawn(t, new[] { "bear" }, new Vector3(x0 + 1.3f, 2.0f, z0 + 1.35f), 180, new Vector3(0.5f, 0.55f, 0.45f), true, "Big bear");
            s.AddSection("Plush & cuddly", new Vector3(x0 + 2.5f, 0, z0 + 1.35f), new Vector3(x0 + 2.5f, 0, z0 + 2.6f), new Vector3(3f, 2f, 0.7f));
            // Left wall shelves: balls and games.
            s.StockedShelf(new Vector3(x0 + 1.35f, 0, z0 + 3.5f), 2.0f, 0.5f, 4, true, false, bright, rng, "mixed", "Balls & games");
            for (int z = 3; z <= 4; z++) s.Block((int)x0 + 1, (int)z0 + z);
            s.AddSection("Balls & games", new Vector3(x0 + 1.35f, 0, z0 + 3.5f), new Vector3(x0 + 2.6f, 0, z0 + 3.5f), new Vector3(0.7f, 2f, 2f));
            // Center table: outdoor fun.
            Shapes.RoundedBox(t, new Vector3(x0 + 5.0f, 0.4f, z0 + 3.5f), new Vector3(1.4f, 0.8f, 1.4f), M("#FFFFFF", 0.3f), "Display table", false, 0.06f);
            var outdoor = s.Items.FindAll(i => i.Section == "Outdoor fun");
            for (int i = 0; i < 9; i++)
            {
                var good = outdoor[i % outdoor.Count];
                var ball = Shapes.Ball(t, new Vector3(x0 + 4.6f + (i % 3) * 0.4f, 0.95f, z0 + 3.1f + (i / 3) * 0.4f), 0.3f, Shapes.Mat(good.Color, 0.5f), "Ball");
                ShelfProduct.Tag(ball, s, good);
            }
            s.Block((int)x0 + 5, (int)z0 + 3);
            s.AddSection("Outdoor fun", new Vector3(x0 + 5.0f, 0, z0 + 3.5f), new Vector3(x0 + 5.0f, 0, z0 + 2.4f), new Vector3(1.6f, 1.2f, 1.6f));
            // Register on the right.
            Shapes.RoundedBox(t, new Vector3(x0 + 6.0f, 0.5f, z0 + 1.5f), new Vector3(1.0f, 1.0f, 0.7f), Shapes.Mat(s.BrandColor, 0.35f), "Counter", false, 0.04f);
            Shapes.RoundedBox(t, new Vector3(x0 + 6.0f, 1.15f, z0 + 1.5f), new Vector3(0.35f, 0.3f, 0.3f), M("#3E3A48", 0.5f), "Register", false, 0.03f);
            s.Block((int)x0 + 6, (int)z0 + 1);
            s.AddRegister(new Vector3(x0 + 6.0f, 0, z0 + 1.5f), new Vector3(x0 + 5.6f, 0, z0 + 2.6f), "Toy checkout", "Check out", "Ready to pay!");
            return s;
        }

        public static Store BuildMarket(Transform parent, House house, Outdoors world)
        {
            var s = Shell(parent, house, world, "Market", "Sunny Market", new RectInt(16, -21, 14, 8), "#F4F7EC", "#5FAE5A", "#E9ECE4");
            s.UsesCart = true;
            s.Items = Groceries();
            var t = s.transform;
            var rng = new System.Random(9);
            float z0 = s.Area.yMin;
            // Three double-sided aisles running back to front.
            var aisles = new[]
            {
                (x: 19, west: "Produce", east: "Bakery", wp: new[] { "#E74C3C", "#F1C40F", "#2ECC71", "#E67E22", "#9B59B6" }, wk: "round", ep: new[] { "#E8B872", "#C98F5E", "#F2D49B", "#D9A066" }, ek: "box"),
                (x: 22, west: "Pantry", east: "Snacks", wp: new[] { "#C0392B", "#2980B9", "#F39C12", "#27AE60", "#8E44AD", "#ECF0F1" }, wk: "box", ep: new[] { "#FF6B8A", "#FFD45C", "#6FD3FF", "#FF9F5A", "#B9A4FF" }, ek: "mixed"),
                (x: 25, west: "Pet aisle", east: "Drinks", wp: new[] { "#7C5CFF", "#FF9F5A", "#5FAE5A", "#E46F5B" }, wk: "box", ep: new[] { "#E74C3C", "#3498DB", "#F1C40F", "#2ECC71", "#ECF0F1" }, ek: "bottle"),
            };
            foreach (var a in aisles)
            {
                var c = new Vector3(a.x + 0.5f, 0, z0 + 4f);
                // Both faces: build the west half and east half with their own goods.
                s.StockedShelf(c + new Vector3(-0.2f, 0, -0.1f), 2.8f, 0.4f, 4, true, false, a.wp, rng, a.wk, a.west);
                s.StockedShelf(c + new Vector3(0.2f, 0, -0.1f), 2.8f, 0.4f, 4, true, false, a.ep, rng, a.ek, a.east);
                for (int z = 3; z <= 5; z++) s.Block(a.x, (int)z0 + z);
                // Aisle signs hanging above.
                Shapes.RoundedBox(t, c + new Vector3(0, 2.45f, 0), new Vector3(0.06f, 0.35f, 1.4f), Shapes.Mat(s.BrandColor, 0.3f), "Aisle sign", false, 0.03f);
                s.AddSection(a.west, c + new Vector3(-0.3f, 0, 0), new Vector3(a.x - 0.5f, 0, z0 + 4f), new Vector3(0.6f, 1.9f, 3f));
                s.AddSection(a.east, c + new Vector3(0.3f, 0, 0), new Vector3(a.x + 1.5f, 0, z0 + 4f), new Vector3(0.6f, 1.9f, 3f));
            }
            // Fridges along the back wall: dairy and frozen.
            for (int i = 0; i < 6; i++)
            {
                var fx = 17.5f + i * 2f;
                Catalog.Spawn(t, new[] { "kitchenFridgeLarge", "kitchenFridge" }, new Vector3(fx, 0, z0 + 1.4f), 180, new Vector3(1.8f, 2.0f, 0.7f), true, "Fridge");
                var dairy = s.Items.FindAll(it => it.Section == "Dairy & frozen");
                for (int k = 0; k < 6; k++)
                {
                    var good = dairy[(i * 2 + k / 3) % dairy.Count];
                    var carton = Shapes.RoundedBox(t, new Vector3(fx - 0.6f + k * 0.24f, 0.4f + (k % 3) * 0.5f, z0 + 1.86f), new Vector3(0.18f, 0.24f, 0.12f), Shapes.Mat(good.Color, 0.5f), "Carton", false, 0.01f);
                    ShelfProduct.Tag(carton, s, good);
                }
            }
            for (int x = 17; x <= 28; x++) s.Block(x, (int)z0 + 1);
            s.AddSection("Dairy & frozen", new Vector3(21.5f, 0, z0 + 1.4f), new Vector3(21.5f, 0, z0 + 2.5f), new Vector3(8f, 2f, 0.8f));
            // Fruit stand by the door.
            Shapes.RoundedBox(t, new Vector3(17.5f, 0.4f, z0 + 6.4f), new Vector3(1.0f, 0.8f, 0.8f), M("#B98A63", 0.2f), "Crate", false, 0.04f);
            var produce = s.Items.FindAll(it => it.Section == "Produce");
            for (int i = 0; i < 12; i++)
            {
                var good = produce[(i / 4) % produce.Count];
                var fruit = Shapes.Ball(t, new Vector3(17.15f + (i % 4) * 0.23f, 0.9f, z0 + 6.15f + (i / 4) * 0.23f), 0.22f, Shapes.Mat(good.Color, 0.4f), "Fruit");
                ShelfProduct.Tag(fruit, s, good);
            }
            s.Block(17, (int)z0 + 6);
            // Checkout lanes on the right.
            for (int i = 0; i < 2; i++)
            {
                var lx = 27.0f + i * 1.6f;
                Shapes.RoundedBox(t, new Vector3(lx, 0.45f, z0 + 6.0f), new Vector3(0.7f, 0.9f, 1.4f), M("#E3DDD3", 0.3f), "Checkout", false, 0.04f);
                Shapes.RoundedBox(t, new Vector3(lx, 0.92f, z0 + 6.0f), new Vector3(0.5f, 0.03f, 1.2f), M("#3E3A48", 0.5f), "Belt", false, 0.01f);
                Shapes.RoundedBox(t, new Vector3(lx, 1.15f, z0 + 5.5f), new Vector3(0.3f, 0.3f, 0.3f), M("#3E3A48", 0.5f), "Register", false, 0.03f);
            }
            s.Block(27, (int)z0 + 6); s.Block(28, (int)z0 + 6);
            // A row of carts by the door.
            for (int i = 0; i < 3; i++) MakeCart(t, new Vector3(18.6f + i * 0.25f, 0, z0 + 7.1f) - new Vector3(0, 0, 0.6f), 90).transform.localScale = Vector3.one * 0.9f;
            s.AddRegister(new Vector3(27.8f, 0, z0 + 6.0f), new Vector3(26.4f, 0, z0 + 6.3f), "Market checkout", "Check out", "Ready to pay!");
            return s;
        }

        // ---------- What's for sale ----------

        static List<StoreItem> CafeMenu() => new List<StoreItem>
        {
            new StoreItem { Id = "latte", Name = "Vanilla latte", Section = "Drinks", Use = "carry", Drink = true, Price = 6, Hunger = 0.15f, Fun = 0.15f, Comfort = 0.3f, Min = LifeStage.Teen, Color = C("#E8D3B5"), About = "Espresso, steamed milk, vanilla" },
            new StoreItem { Id = "caramel", Name = "Caramel frappe", Section = "Drinks", Use = "carry", Drink = true, Price = 8, Hunger = 0.2f, Fun = 0.35f, Comfort = 0.15f, Min = LifeStage.Teen, Color = C("#D9A066"), About = "Blended, whipped cream, caramel" },
            new StoreItem { Id = "matcha", Name = "Matcha latte", Section = "Drinks", Use = "carry", Drink = true, Price = 7, Hunger = 0.15f, Fun = 0.2f, Comfort = 0.3f, Min = LifeStage.Kid, Color = C("#A8D08D"), About = "Green tea and oat milk" },
            new StoreItem { Id = "cocoa", Name = "Hot cocoa", Section = "Drinks", Use = "carry", Drink = true, Price = 5, Hunger = 0.15f, Fun = 0.25f, Comfort = 0.4f, Color = C("#8A5A44"), About = "With tiny marshmallows" },
            new StoreItem { Id = "smoothie", Name = "Berry smoothie", Section = "Drinks", Use = "carry", Drink = true, Price = 6, Hunger = 0.25f, Fun = 0.25f, Comfort = 0.1f, Color = C("#E86A92"), About = "Strawberry, blueberry, banana" },
            new StoreItem { Id = "babyccino", Name = "Babyccino", Section = "Drinks", Use = "carry", Drink = true, Price = 2, Hunger = 0.1f, Fun = 0.3f, Comfort = 0.2f, Color = C("#FFF4E6"), About = "Warm milk foam with sprinkles" },
            new StoreItem { Id = "peppermint", Name = "Peppermint mocha", Section = "Drinks", Use = "carry", Drink = true, Price = 8, Hunger = 0.15f, Fun = 0.35f, Comfort = 0.35f, Min = LifeStage.Teen, Color = C("#C0392B"), About = "Holiday special", Seasonal = true },
            new StoreItem { Id = "croissant", Name = "Butter croissant", Section = "Food", Use = "carry", Price = 4, Hunger = 0.35f, Fun = 0.1f, Comfort = 0.1f, Color = C("#E8B872"), About = "Warm and flaky" },
            new StoreItem { Id = "muffin", Name = "Blueberry muffin", Section = "Food", Use = "carry", Price = 4, Hunger = 0.35f, Fun = 0.15f, Comfort = 0.1f, Color = C("#7A6FB5"), About = "Sugar crumble top" },
            new StoreItem { Id = "cookie", Name = "Choc chip cookie", Section = "Food", Use = "carry", Price = 3, Hunger = 0.2f, Fun = 0.25f, Comfort = 0.1f, Color = C("#B07A4F"), About = "Big and gooey" },
            new StoreItem { Id = "bsandwich", Name = "Breakfast sandwich", Section = "Food", Use = "carry", Price = 7, Hunger = 0.6f, Fun = 0.1f, Comfort = 0.1f, Min = LifeStage.Kid, Color = C("#F2C14E"), About = "Egg, cheese, toasted bun" },
            new StoreItem { Id = "cakepop", Name = "Cake pop", Section = "Food", Use = "carry", Price = 3, Hunger = 0.15f, Fun = 0.3f, Comfort = 0.05f, Color = C("#FF9EC0"), About = "Pink frosting on a stick" },
            new StoreItem { Id = "bananabread", Name = "Banana bread", Section = "Food", Use = "carry", Price = 4, Hunger = 0.35f, Fun = 0.1f, Comfort = 0.2f, Color = C("#C98F5E"), About = "A thick slice" },
            new StoreItem { Id = "gingerbread", Name = "Gingerbread pup", Section = "Food", Use = "carry", Price = 3, Hunger = 0.2f, Fun = 0.35f, Comfort = 0.1f, Color = C("#B5703C"), About = "Holiday special", Seasonal = true },
        };

        static StoreItem T(string id, string name, string section, int price, float fun, string hex, string about, LifeStage min = LifeStage.Baby, bool seasonal = false)
            => new StoreItem { Id = id, Name = name, Section = section, Use = "toy", Price = price, Fun = fun, Comfort = fun * 0.3f, Color = C(hex), About = about, Min = min, Seasonal = seasonal };

        static List<StoreItem> ToyStock() => new List<StoreItem>
        {
            T("bunny", "Plush bunny", "Plush & cuddly", 12, 0.45f, "#FFC2D6", "Floppy ears, extra soft"),
            T("dino", "Plush dino", "Plush & cuddly", 14, 0.5f, "#8BE07A", "Rawr, but gentle"),
            T("blanket", "Blankie", "Plush & cuddly", 8, 0.35f, "#B9A4FF", "For naps and cuddles"),
            T("unicorn", "Plush unicorn", "Plush & cuddly", 16, 0.55f, "#FFFFFF", "Sparkly horn"),
            T("ball", "Bouncy ball", "Balls & games", 6, 0.45f, "#FF6B8A", "Boing boing"),
            T("bone", "Squeaky bone", "Balls & games", 5, 0.4f, "#FFF4E6", "Squeak squeak!"),
            T("puzzle", "Jigsaw puzzle", "Balls & games", 9, 0.4f, "#6FD3FF", "100 pieces", LifeStage.Kid),
            T("bricks", "Building bricks", "Balls & games", 15, 0.55f, "#FFD45C", "Build anything", LifeStage.Kid),
            T("console", "Game console", "Balls & games", 30, 0.7f, "#3E3A48", "Pocket-sized fun", LifeStage.Teen),
            T("kite", "Rainbow kite", "Outdoor fun", 14, 0.6f, "#FF9F5A", "Flies high on windy days", LifeStage.Kid),
            T("bubbles", "Bubble wand", "Outdoor fun", 4, 0.4f, "#9FE3FF", "Big shiny bubbles"),
            T("frisbee", "Flying disc", "Outdoor fun", 7, 0.5f, "#E74C3C", "Catch!"),
            T("duck", "Rubber duck", "Outdoor fun", 3, 0.3f, "#FFD45C", "Bath buddy"),
            T("snowglobe", "Snow globe", "Plush & cuddly", 10, 0.35f, "#BFE3F0", "Shake it!", seasonal: true),
        };

        static StoreItem G(string id, string name, string section, int price, float hunger, string hex, string about, float fun = 0.05f, LifeStage min = LifeStage.Baby, bool seasonal = false)
            => new StoreItem { Id = id, Name = name, Section = section, Use = "pantry", Price = price, Hunger = hunger, Fun = fun, Comfort = 0.05f, Color = C(hex), About = about, Min = min, Seasonal = seasonal };

        static List<StoreItem> Groceries() => new List<StoreItem>
        {
            G("apples", "Apples", "Produce", 3, 0.3f, "#E74C3C", "Crisp and sweet"),
            G("bananas", "Bananas", "Produce", 3, 0.3f, "#F1C40F", "A bunch of five"),
            G("berries", "Strawberries", "Produce", 4, 0.25f, "#E84A6F", "Juicy and red", 0.1f),
            G("carrots", "Carrots", "Produce", 2, 0.25f, "#E67E22", "Crunchy!"),
            G("bread", "Fresh bread", "Bakery", 3, 0.35f, "#E8B872", "Still warm"),
            G("bagels", "Bagels", "Bakery", 4, 0.35f, "#D9A066", "Everything bagels"),
            G("cupcakes", "Cupcakes", "Bakery", 6, 0.3f, "#FF9EC0", "Sprinkles on top", 0.3f),
            G("pasta", "Pasta", "Pantry", 4, 0.55f, "#F2D49B", "Makes a big dinner", 0f, LifeStage.Kid),
            G("cereal", "Cereal", "Pantry", 4, 0.4f, "#2980B9", "Crunchy rings"),
            G("soup", "Soup cans", "Pantry", 3, 0.45f, "#C0392B", "Warm and cozy"),
            G("honey", "Honey", "Pantry", 5, 0.2f, "#F39C12", "Sticky sweet", 0.1f),
            G("crackers", "Crackers", "Snacks", 3, 0.25f, "#F5C16C", "Cheesy"),
            G("popcorn", "Popcorn", "Snacks", 3, 0.2f, "#FFF4E6", "Movie night!", 0.25f),
            G("gummies", "Gummy bears", "Snacks", 2, 0.15f, "#FF6B8A", "Rainbow colors", 0.3f),
            G("kibble", "Puppy kibble", "Pet aisle", 5, 0.6f, "#B07A4F", "Healthy and crunchy"),
            G("chews", "Chew sticks", "Pet aisle", 4, 0.2f, "#C98F5E", "Good for teeth", 0.3f),
            G("biscuits", "Dog biscuits", "Pet aisle", 3, 0.2f, "#E8B872", "Bone-shaped", 0.25f),
            G("juice", "Apple juice", "Drinks", 3, 0.2f, "#F1C40F", "100% juice", 0.1f),
            G("lemonade", "Lemonade", "Drinks", 3, 0.15f, "#FFF59D", "Fresh squeezed", 0.15f),
            G("milk", "Milk", "Dairy & frozen", 3, 0.3f, "#FFFFFF", "Whole milk"),
            G("cheese", "Cheese", "Dairy & frozen", 4, 0.3f, "#F7DC6F", "Cheddar"),
            G("yogurt", "Yogurt cups", "Dairy & frozen", 3, 0.25f, "#FFC2D6", "Strawberry"),
            G("eggs", "Eggs", "Dairy & frozen", 3, 0.4f, "#FDF2E9", "A dozen"),
            G("icecream", "Ice cream", "Dairy & frozen", 6, 0.2f, "#FCE4EC", "Vanilla bean", 0.4f),
            G("pizza", "Frozen pizza", "Dairy & frozen", 7, 0.7f, "#E74C3C", "Pepperoni", 0.2f, LifeStage.Kid),
            G("candycane", "Candy canes", "Snacks", 2, 0.1f, "#E74C3C", "Holiday treat", 0.3f, seasonal: true),
        };

        // ---------- Props the pet carries ----------

        public static GameObject MakeCup(Transform parent, Color drink, Color brand)
        {
            var cup = new GameObject("Cup").transform;
            cup.SetParent(parent, false);
            Shapes.Cylinder(cup, new Vector3(0, 0.09f, 0), new Vector3(0.11f, 0.09f, 0.11f), M("#FFFFFF", 0.4f), "Cup");
            Shapes.Cylinder(cup, new Vector3(0, 0.09f, 0), new Vector3(0.117f, 0.035f, 0.117f), Shapes.Mat(brand, 0.3f), "Sleeve");
            Shapes.Cylinder(cup, new Vector3(0, 0.19f, 0), new Vector3(0.12f, 0.015f, 0.12f), Shapes.Mat(drink, 0.5f), "Lid");
            Shapes.Cylinder(cup, new Vector3(0.02f, 0.25f, 0), new Vector3(0.012f, 0.06f, 0.012f), Shapes.Mat(brand, 0.3f), "Straw");
            return cup.gameObject;
        }

        public static GameObject MakeBag(Transform parent, Color brand, float size = 1f)
        {
            var bag = new GameObject("Bag").transform;
            bag.SetParent(parent, false);
            bag.localScale = Vector3.one * size;
            Shapes.RoundedBox(bag, new Vector3(0, 0.1f, 0), new Vector3(0.16f, 0.2f, 0.1f), M("#D9B98A", 0.1f), "Bag", false, 0.01f);
            Shapes.RoundedBox(bag, new Vector3(0, 0.215f, 0), new Vector3(0.16f, 0.03f, 0.1f), M("#C9A777", 0.1f), "Fold", false, 0.005f);
            Shapes.RoundedBox(bag, new Vector3(0, 0.11f, 0.051f), new Vector3(0.07f, 0.07f, 0.01f), Shapes.Mat(brand, 0.3f), "Logo", false, 0.01f);
            return bag.gameObject;
        }

        /// A shopping cart: wire basket, handle and four wheels.
        public static GameObject MakeCart(Transform parent, Vector3 position, float yaw)
        {
            var cart = new GameObject("Cart").transform;
            cart.SetParent(parent, false);
            cart.position = position;
            cart.rotation = Quaternion.Euler(0, yaw, 0);
            var metal = M("#C9CDD4", 0.8f);
            var red = M("#E74C3C", 0.4f);
            Shapes.RoundedBox(cart, new Vector3(0, 0.55f, 0), new Vector3(0.5f, 0.35f, 0.7f), Shapes.Mat(new Color(0.8f, 0.82f, 0.86f), 0.8f), "Basket", false, 0.03f);
            Shapes.RoundedBox(cart, new Vector3(0, 0.72f, 0), new Vector3(0.46f, 0.02f, 0.66f), M("#9AA0A8", 0.6f), "Rim", false, 0.01f);
            Shapes.RoundedBox(cart, new Vector3(0, 0.85f, -0.4f), new Vector3(0.5f, 0.05f, 0.05f), red, "Handle", false, 0.02f);
            Shapes.RoundedBox(cart, new Vector3(-0.22f, 0.6f, -0.38f), new Vector3(0.03f, 0.5f, 0.03f), metal, "Post", false, 0.01f);
            Shapes.RoundedBox(cart, new Vector3(0.22f, 0.6f, -0.38f), new Vector3(0.03f, 0.5f, 0.03f), metal, "Post", false, 0.01f);
            Shapes.RoundedBox(cart, new Vector3(0, 0.2f, 0), new Vector3(0.45f, 0.03f, 0.65f), metal, "Rack", false, 0.01f);
            foreach (var x in new[] { -0.2f, 0.2f })
                foreach (var z in new[] { -0.28f, 0.28f })
                    Shapes.Ball(cart, new Vector3(x, 0.06f, z), 0.12f, M("#3E3A48", 0.4f), "Wheel");
            return cart.gameObject;
        }
    }

    /// One product on a shelf. Tap it (while standing close) to put it in the cart.
    public class ShelfProduct : MonoBehaviour
    {
        public Store Store;
        public StoreItem Item;

        public static void Tag(GameObject unit, Store store, StoreItem item)
        {
            var p = unit.AddComponent<ShelfProduct>();
            p.Store = store;
            p.Item = item;
            var box = unit.AddComponent<BoxCollider>();
            if (unit.GetComponent<MeshFilter>() != null) box.size = Vector3.one * 1.3f;   // a little bigger than the product, easier to tap
            else
            {
                var b = Catalog.LocalBounds(unit.transform, unit.transform);
                box.center = b.center;
                box.size = b.size * 1.3f + Vector3.one * 0.02f;
            }
        }
    }
}
