using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest's buildings, put together from the parts in TownPineKit.cs: the Main Street shops
    /// (timber chalets, western false fronts, brick blocks and log halls, each with its own trade
    /// showing), the homes, the A-frames, the fire house and the two big lodges.
    public partial class Town
    {
        class PineShop
        {
            public string Name, Color, Kind;
            public string Arch = "false";                       // false (western front), chalet, block (brick), log
            public string Wall = "board", WallHex = "#8C5E3C";  // street level and sides
            public string Up, UpHex;                            // upstairs, when it's different
            public string Trim = "#EFE6D2", Frame = "#2B3A34", Roof = "#3C434E", Shutter, Awning;
            public int Floors = 2;
            public bool Porch = true;
        }

        static readonly PineShop[] PineShops =
        {
            // North side.
            new PineShop { Name = "Pinecrest General Store", Color = "#7A2E22", Kind = "deli", Arch = "false", Wall = "siding", WallHex = "#A63A2C", Trim = "#F1E8D4", Frame = "#3A2418", Roof = "#4A4E54" },
            new PineShop { Name = "Summit Books", Color = "#234C57", Kind = "books", Arch = "chalet", Wall = "stone", WallHex = "#857E74", Up = "board", UpHex = "#6E4A30", Frame = "#234C57", Shutter = "#2F5D6B", Porch = false, Awning = "#2F5D6B" },
            new PineShop { Name = "Alpine Bakery", Color = "#9A5426", Kind = "bakery", Arch = "chalet", Wall = "stucco", WallHex = "#EADFC6", Up = "board", UpHex = "#8A5A36", Frame = "#7A4322", Shutter = "#A33B2B", Porch = false, Awning = "#C98F4E" },
            new PineShop { Name = "Elk Horn Saloon", Color = "#5E1F1A", Kind = "diner", Arch = "false", Wall = "board", WallHex = "#7C5A40", Trim = "#C9A66B", Frame = "#2A1A12", Roof = "#5A3A2A" },
            new PineShop { Name = "Bear Paw Pharmacy", Color = "#2E5A40", Kind = "pharmacy", Arch = "block", Wall = "brick", WallHex = "#93503C", Trim = "#DDD3BE", Frame = "#23402F", Porch = false, Awning = "#3E7A55" },
            new PineShop { Name = "Glacier Gallery", Color = "#3B5876", Kind = "gallery", Arch = "log", Wall = "log", WallHex = "#A8764A", Frame = "#2C4058", Roof = "#4C6A5A" },
            new PineShop { Name = "Powder House Skis", Color = "#1F5FA8", Kind = "ski", Arch = "chalet", Wall = "stone", WallHex = "#7E7A74", Up = "log", UpHex = "#8A5F3E", Frame = "#1D3556", Shutter = "#C8372D", Roof = "#8B2E2A" },
            new PineShop { Name = "Juniper & Wool", Color = "#5B4A72", Kind = "clothes", Arch = "block", Wall = "ashlar", WallHex = "#BDB4A2", Trim = "#EFE8DA", Frame = "#3B3050", Porch = false, Awning = "#8573A8", Floors = 2 },
            new PineShop { Name = "Mountain Mercantile", Color = "#3F5B3A", Kind = "clothes", Arch = "false", Wall = "siding", WallHex = "#4F6E58", Trim = "#EDE3CC", Frame = "#2B3B2C", Roof = "#8B2E2A" },
            new PineShop { Name = "Pinecrest Outfitters", Color = "#245B43", Kind = "ski", Arch = "log", Wall = "log", WallHex = "#8C5E3C", Frame = "#1F4635", Roof = "#2F4F3E", Floors = 2 },
            new PineShop { Name = "Trailhead Coffee", Color = "#4A2E1E", Kind = "bakery", Arch = "chalet", Wall = "board", WallHex = "#5B6F76", Up = "shake", UpHex = "#7A5A40", Frame = "#3A2418", Shutter = "#D9A441", Porch = false, Awning = "#D9A441" },
            new PineShop { Name = "Antler Antiques", Color = "#7A4F2C", Kind = "books", Arch = "false", Wall = "board", WallHex = "#C9A24F", Trim = "#4A3324", Frame = "#4A2F1C", Roof = "#4A4E54", Floors = 1 },
            // South side.
            new PineShop { Name = "Black Bear Brewing Co.", Color = "#2A1E16", Kind = "brew", Arch = "log", Wall = "log", WallHex = "#6E4A30", Frame = "#1E1611", Roof = "#3C434E", Floors = 2 },
            new PineShop { Name = "Copper Kettle Fondue", Color = "#8A4520", Kind = "diner", Arch = "chalet", Wall = "stucco", WallHex = "#F0E6D0", Up = "board", UpHex = "#5E3E28", Frame = "#5A2E18", Shutter = "#7A2E22", Porch = false, Awning = "#B5532A" },
            new PineShop { Name = "Snowcap Sweets", Color = "#B8416C", Kind = "deli", Arch = "false", Wall = "siding", WallHex = "#E9C3CC", Trim = "#FFFFFF", Frame = "#8C2F52", Roof = "#6E7780", Porch = false, Awning = "#D9577F" },
            new PineShop { Name = "Pinecrest Post Office", Color = "#24457A", Kind = "desk", Arch = "block", Wall = "brick", WallHex = "#8A4636", Trim = "#E8E0CE", Frame = "#1D2F52", Porch = false, Floors = 2 },
            new PineShop { Name = "Ridge Realty", Color = "#3E5B4A", Kind = "desk", Arch = "chalet", Wall = "board", WallHex = "#D8CBB0", Up = "shake", UpHex = "#6B5A48", Frame = "#33503F", Shutter = "#3E5B4A" },
            new PineShop { Name = "Lantern Toys", Color = "#B5472C", Kind = "toys", Arch = "false", Wall = "siding", WallHex = "#3F6F8C", Trim = "#F6E7B8", Frame = "#B5472C", Roof = "#4A3A2E" },
            new PineShop { Name = "Old Hearth Ironworks", Color = "#33363B", Kind = "parts", Arch = "log", Wall = "log", WallHex = "#94683F", Frame = "#26282C", Roof = "#5A3A2A" },
            new PineShop { Name = "Frost & Fern Florist", Color = "#5E7F4F", Kind = "flowers", Arch = "block", Wall = "brick", WallHex = "#B07A5C", Trim = "#EFE6D2", Frame = "#33503F", Porch = false, Awning = "#7FA86B" },
            new PineShop { Name = "Pine Cone Diner", Color = "#B23A2E", Kind = "diner", Arch = "false", Wall = "siding", WallHex = "#E7DCC2", Trim = "#A63A2C", Frame = "#8E2A20", Roof = "#8B2E2A" },
            new PineShop { Name = "Woodsmoke BBQ", Color = "#4A2A1A", Kind = "deli", Arch = "log", Wall = "log", WallHex = "#7A5236", Frame = "#2E1C12", Roof = "#8B2E2A" },
            new PineShop { Name = "Basecamp Barbers", Color = "#234C57", Kind = "salon", Arch = "block", Wall = "brick", WallHex = "#A5674C", Trim = "#E3D8C2", Frame = "#1F3F48", Porch = false, Awning = "#2F6F80" },
            new PineShop { Name = "Mountain Mutual Bank", Color = "#30363F", Kind = "desk", Arch = "block", Wall = "ashlar", WallHex = "#A39C90", Trim = "#D6CFC0", Frame = "#23272E", Porch = false, Floors = 3 },
            new PineShop { Name = "Pinecrest Town Hall", Color = "#5A3E2B", Kind = "desk", Arch = "hall", Wall = "brick", WallHex = "#9A4A38", Trim = "#F1EAD9", Frame = "#3A2A20", Roof = "#2F4F3E", Porch = false },
            new PineShop { Name = "Silver Screen Cinema", Color = "#7A1F2B", Kind = "cinema", Arch = "block", Wall = "stucco", WallHex = "#D9C39A", Trim = "#7A1F2B", Frame = "#3A1418", Porch = false, Floors = 2 },
            new PineShop { Name = "Hearthside Inn", Color = "#6B2F22", Kind = "hotel", Arch = "chalet", Wall = "stone", WallHex = "#857E74", Up = "board", UpHex = "#7A5236", Frame = "#4A2A1C", Shutter = "#7A2E22", Roof = "#2F4F3E", Floors = 3 },
        };
        static PineShop PineShopOf(string name) => name == null ? null : Array.Find(PineShops, s => s.Name == name);

        // ---------- What every building does ----------

        /// The working set for one building.
        class PineJob
        {
            public Transform G; public Kit K = new Kit { Chart = true }, Glass = new Kit(); public SnowPile Snow = new SnowPile(); public PineBlock B; public PineFace[] F; public float W, D, Hall; public int Seed;
            public List<Action<Kit>> Near => B.Parts;
        }

        PineJob OpenPine(Vector3 front, float yaw, float w, float d, string name)
        {
            var g = new GameObject(name ?? "Cabin").transform; g.SetParent(pineRoot, false);
            g.SetPositionAndRotation(front + Vector3.up * PorchTall, Quaternion.Euler(0, yaw + 180, 0));
            var foot = g.TransformPoint(V(0, 0, d / 2));
            var b = new PineBlock { G = g, At = foot, Reach = Mathf.Max(w, d) * 0.6f };
            pineBlocks.Add(b);
            return new PineJob { G = g, B = b, F = PineFaces(w, d), W = w, D = d, Seed = Mathf.Abs(Mathf.RoundToInt(front.x * 3 + front.z * 7)) % 997 };
        }

        /// solid: how high the building blocks the view all the way across its footprint.
        void ClosePine(PineJob j, float solid)
        {
            if (parcel != null) { HoldPine(j, solid); return; }
            j.K.Build(j.G, "Building", true, true); j.Glass.Build(j.G, "Glass", false, true); j.Snow.Build(j.G, PineSnow, "Snow");
            if (j.B.Fit != null)
            {
                // What you see through the glass until you're close enough for the room itself.
                var k = new Kit(); float h = j.W / 2 - 0.3f;
                k.Quad(LateRoom, V(-h, 0, 1.2f), V(-h, 3.4f, 1.2f), V(h, 3.4f, 1.2f), V(h, 0, 1.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                j.B.Far = k.Build(j.G, "Room from afar", false, true);
            }
            var c0 = j.G.TransformPoint(V(-j.W / 2 - 0.2f, 0, -0.1f)); var c1 = j.G.TransformPoint(V(j.W / 2 + 0.2f, 0, j.D + 0.2f));
            var r = Rect.MinMaxRect(Mathf.Min(c0.x, c1.x), Mathf.Min(c0.z, c1.z), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.z, c1.z));
            j.B.Foot = r; Solids.Add(r); Map.Add((r, MapBlock, 3));
            if (j.G.position.y < 1) Roofs.Add((new Rect(r.x + 0.3f, r.y + 0.3f, r.width - 0.6f, r.height - 0.6f), solid));
            Sightline.Add(j.G.gameObject);
        }

        /// A log, timber or brick building. 'front' is the middle of the front wall at the ground; it faces
        /// along yaw. Styles: 0 cabin or home, 1 a Main Street shop, 2 the fire house, 3 a big lodge.
        /// Returns the spot to stand at its door.
        Vector3 LogBuilding(Vector3 front, float yaw, float w, float d, float h, string wallHex, string roofHex, int style, string name, string signHex)
        {
            var shop = PineShopOf(name);
            if (shop != null) ShopHouse(front, yaw, w, d, shop);
            else if (style == 2) FireHouse(front, yaw, w, d, name);
            else if (style == 3) BigLodge(front, yaw, w, d, h, wallHex, roofHex, name, signHex);
            else Cabin(front, yaw, w, d, h, wallHex, roofHex, name, signHex);
            PineDoorIn(front, yaw, name, shop?.Kind, style == 3 ? 3.4f : 2.4f);
            return front + Quaternion.Euler(0, yaw, 0) * V(0, 0, (style == 3 ? 3.4f : 2.4f) + 1.0f);
        }

        /// Somewhere for people to go in and out: over the porch to the door.
        void PineDoorIn(Vector3 front, float yaw, string name, string kind, float porch)
        {
            var way = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var up = Vector3.up * (PorchTall + 0.02f);
            var k = name == null || kind == "hotel" || name == "TIMBER LODGE" ? WalkNet.Kind.Home : kind == "brew" || kind == "cafe" || kind == "diner" || kind == "bakery" || name.Contains("Saloon") || name.Contains("BBQ") || name.Contains("Fondue") || name.Contains("Sweets") ? WalkNet.Kind.Food
                : name.Contains("Bank") || name.Contains("Town Hall") || name.Contains("Realty") || name.Contains("Post Office") || name.Contains("Fire") ? WalkNet.Kind.Office : WalkNet.Kind.Shop;
            loneDoors.Add(new WalkNet.Place { K = k, Name = name ?? "home", Trade = name == null ? null : k == WalkNet.Kind.Home ? "lobby" : kind ?? "shop", Door = front + way * 0.12f + up, Step = front + way * (porch + 0.45f) + Vector3.up * 0.03f, Top = front + way * (porch - 0.15f) + up, Into = -way });
        }

        static PineRoof RoofOf(string hex, bool truss = false, float deep = 0.3f, float bare = 0.5f)
            => new PineRoof { Skin = Surf.Get("corrugated", hex, 1), Truss = truss, Deep = deep, Bare = bare };

        /// A row of windows on a face, skipping where something else goes.
        static void WindowRow(PineJob j, PineFace f, PineWall w, PineTrimSet t, List<PineGap> gaps, float x0, float x1, int n, float y0, float y1, float wide, params float[] skip)
        {
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (i + 0.5f) / n);
                if (Array.Exists(skip, s => Mathf.Abs(s - x) < wide / 2 + 0.95f)) continue;
                var g = new PineGap(x - wide / 2, x + wide / 2, y0, y1); gaps.Add(g);
                PineWindow(j.K, j.Glass, j.Snow, j.Near, f, w, g, t, j.Seed + i * 5 + (int)(y0 * 3));
            }
        }

        /// Snow blown up against the foot of a wall.
        static void Drift(SnowPile s, PineFace f, float x0, float x1, float tall, float reach, int seed)
        {
            int n = Mathf.CeilToInt((x1 - x0) / 0.8f) + 2;
            s.Sheet(n, 5, (i, j) =>
            {
                float t = i / (n - 1f), x = Mathf.Lerp(x0, x1, t), e = Mathf.Clamp01(Mathf.Min(t, 1 - t) * 6), v = j / 4f;
                float p = Mathf.PerlinNoise(x * 0.3f + seed, seed * 0.7f), h = tall * (0.45f + p) * e, r = reach * (0.6f + p * 0.7f);
                return f.P(x, -PorchTall - 0.01f + h * (1 - v) * (1 - v), -v * r - 0.02f);
            }, Vector3.up);
        }

        // ---------- Shops ----------

        void ShopHouse(Vector3 front, float yaw, float w, float d, PineShop s)
        {
            var j = OpenPine(front, yaw, w, d, s.Name); var k = j.K; var snow = j.Snow; var near = j.Near; int seed = j.Seed; float half = w / 2; var g = j.G;
            var wall = new PineWall(s.Wall, s.WallHex); var up = s.Up != null ? new PineWall(s.Up, s.UpHex) : wall;
            var trim = s.Arch == "chalet" || s.Arch == "log" ? Surf.Get("timber", "#6B4830", 0.8f) : s.Arch == "block" || s.Arch == "hall" ? Surf.Get("concrete", s.Trim) : Surf.Get("timber", s.Trim, 0.6f);
            var frame = Pt(s.Frame, 0.5f); var brass = Surf.Get("brushed", "#B8925A") ?? Pt("#B8925A", 0.8f);
            var set = new PineTrimSet { Frame = trim, Sash = Pt(s.Arch == "chalet" ? "#F2EBDB" : s.Trim, 0.45f), Shutter = s.Shutter != null ? Surf.Get("boards", s.Shutter) : null, Boxes = s.Arch == "chalet", Candle = true, Wreath = s.Arch != "block" };
            const float low = 4.2f, tall = 3.1f, pier = 0.55f; float eave = low + (s.Floors - 1) * tall + (s.Arch == "log" && s.Floors == 1 ? 0.2f : 0);
            var F = j.F[0];
            var ms = new MainShop { Name = s.Name, Color = s.Color, Kind = s.Kind == "brew" || s.Kind == "ski" || s.Kind == "gallery" || s.Kind == "cinema" || s.Kind == "hotel" ? "pine-" + s.Kind : s.Kind, Frame = s.Frame, Trim = s.Trim, Awning = s.Porch ? null : s.Awning, North = yaw > 90 };

            // Street level: heavy piers and the storefront between.
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? -half : half - pier; var foot = s.Arch == "false" ? wall : new PineWall("stone", s.Wall == "stone" ? s.WallHex : "#857E74");
                if (s.Arch == "block" || s.Arch == "hall") foot = wall;
                F.Slab(k, foot.Main, a, a + pier, -0.2f, 3.2f, -0.1f, 0.25f); F.Slab(k, PineCap, a - 0.04f, a + pier + 0.04f, -0.2f, 0.32f, -0.16f, 0.25f); F.Slab(k, trim, a - 0.04f, a + pier + 0.04f, 3.02f, 3.2f, -0.15f, 0.25f);
            }
            StoreFront(ms, k, j.Glass, frame, brass, -half + pier, half - pier, 0, seed, g);
            j.B.Fit = (inside, room) =>
            {
                var ik = new Kit { Chart = true }; var cases = new Kit();
                FitOut(ms, ik, cases, inside, room, half - 0.25f, 4.4f, 0, seed); PineFit(s.Kind, ik, inside, half - 0.25f, 4.4f);
                ik.Build(inside, "Room", false, true); cases.Build(inside, "Cases", false, true);
            };
            // The boardwalk all along the front.
            PineDeck(k, g, F, -half, half, 2.4f, 0, Surf.Get("planks", "#8A6A4C"));

            // Sides and back.
            bool ridgeOut = s.Arch == "chalet" || s.Arch == "log"; float rise = ridgeOut ? half * (s.Arch == "log" ? 0.62f : 0.74f) : 0, side = ridgeOut ? eave : eave + (s.Arch == "false" ? 0.4f : 0.9f);
            for (int i = 1; i < 4; i++)
            {
                var gaps = new List<PineGap>(); var f = j.F[i]; var m = ridgeOut || s.Arch != "chalet" ? wall : up;
                if (s.Floors > 1) WindowRow(j, f, up, set, gaps, -f.Half + 1, f.Half - 1, i == 1 ? 4 : 2, low + 0.7f, low + 2.2f, 1.0f);
                if (i > 1)
                {
                    // Side walls: a pair of windows, or the shop's name painted on the brick long ago; a rain pipe.
                    if (s.Arch == "block" || s.Arch == "hall")
                    {
                        var face = f; float turn = f.Q.eulerAngles.y; string old = s.Name.ToUpper(); var faded = Color.Lerp(Shapes.Hex(s.WallHex), Shapes.Hex("#F2EAD6"), 0.62f);
                        j.B.Signs.Add(t => { Letters(t, face.P(0, low - 0.95f, -wall.Proud - 0.02f), old, faded, face.Half * 1.5f, 0.85f, turn); Letters(t, face.P(0, low - 1.75f, -wall.Proud - 0.02f), "PINECREST  ·  SINCE " + (1889 + seed % 23), faded, face.Half * 1.0f, 0.4f, turn); });
                        foreach (var (a, b) in new[] { (low - 0.42f, low - 0.34f), (low - 2.12f, low - 2.04f) }) f.Slab(k, Shapes.Mat(faded, 0.1f), -f.Half * 0.8f, f.Half * 0.8f, a, b, -wall.Proud - 0.012f, 0);
                    }
                    else WindowRow(j, f, wall, set, gaps, -f.Half + 1, f.Half - 1, 2, 0.9f, 2.3f, 1.05f);
                    float px = (i == 2 ? 1 : -1) * (f.Half - 0.55f); k.Tube(PineIron, f.P(px, 0.25f, -wall.Proud - 0.13f), f.P(px, side - 0.2f, -wall.Proud - 0.13f), 0.05f, 8); k.Tube(PineIron, f.P(px, 0.25f, -wall.Proud - 0.13f), f.P(px, 0.12f, -wall.Proud - 0.45f), 0.05f, 8); for (float y = 1; y < side - 0.5f; y += 1.7f) f.Slab(k, PineIron, px - 0.09f, px + 0.09f, y, y + 0.05f, -wall.Proud - 0.19f, 0);
                }
                if (i == 1)
                {
                    var door = new PineGap(-0.55f, 0.55f, -0.1f, 2.1f); gaps.Add(door); PineDoor(k, j.Glass, near, f, wall, door, set, "#5A4030", false);
                    WindowRow(j, f, wall, set, gaps, -f.Half + 1, f.Half - 1, 4, 0.9f, 2.3f, 1.1f, 0);
                }
                if (up == wall) PineWallOn(k, f, wall, -0.2f, side, i == 1 ? rise : 0, gaps);
                else { PineWallOn(k, f, wall, -0.2f, low, 0, gaps); PineWallOn(k, f, up, low, side, i == 1 ? rise : 0, gaps); f.Slab(k, trim, -f.Half, f.Half, low - 0.12f, low + 0.12f, -up.Proud - 0.07f, 0); }
                Drift(snow, f, -f.Half, f.Half, 0.55f, 1.0f, seed + i);
            }
            if (wall.Kind == "log" || up.Kind == "log") foreach (int e in new[] { -1, 1 }) foreach (var z in new[] { 0f, d }) { int ee = e; float zz = z; near.Add(n => LogCorner(n, up.Kind == "log" ? up : wall, V(ee * half, 0, zz), ee, zz > 1 ? 1 : -1, wall.Kind == "log" ? 3.2f : low, eave)); }

            // Upstairs and the top.
            var fg = new List<PineGap>();
            if (s.Arch == "chalet" || s.Arch == "log") ChaletTop(j, s, up, trim, set, fg, low, tall, eave, rise);
            else BlockTop(j, s, up, trim, set, fg, low, tall, eave, side);
            PineSignOf(j, s, trim, brass);
            PineTrade(j, s, eave, rise);
            if (s.Porch)
            {
                var pr = RoofOf(s.Roof, false, 0.26f, 0.45f);
                PineLean(k, snow, near, F, -half - 0.1f, half + 0.1f, 4.28f, 3.5f, 2.62f, pr, seed);
                bool round = s.Arch == "log"; PinePosts(k, F, -half + 0.25f, half - 0.25f, 0, 3.1f, -2.25f, Mathf.RoundToInt(w / 3.4f) + 1, round ? Surf.Get("timber", "#8A5F3E", 0.6f) : trim, round);
                near.Add(n => { for (float x = -half + 1.5f; x < half - 1; x += 3.1f) { n.Tube(PineIron, V(x, 3.55f, -1.3f), V(x, 3.0f, -1.3f), 0.012f, 5, false); Lantern(n, V(x, 3.12f, -1.1f), Quaternion.identity, 1.1f); } });
            }
            near.Add(n => Garland(n, V(-half + 0.3f, s.Porch ? 3.32f : 3.15f, s.Porch ? -2.42f : -0.2f), V(half - 0.3f, s.Porch ? 3.32f : 3.15f, s.Porch ? -2.42f : -0.2f), Mathf.RoundToInt(w / 3.4f), 0.28f, seed));
            ClosePine(j, eave);
        }

        /// Fir rope in swags with warm lights in it and a red bow at each hook.
        static void Garland(Kit n, Vector3 a, Vector3 b, int swags, float sag, int seed)
        {
            var d = (b - a).normalized; var turn = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up)); int per = 16;
            for (int s = 0; s < swags; s++)
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)per; var p = Vector3.Lerp(a, b, (s + t) / swags) + Vector3.down * (sag * 4 * t * (1 - t));
                    n.Box(Pt(i % 2 == 0 ? "#2A5236" : "#386341", 0.1f), p + V(0, i % 3 * 0.02f - 0.02f, 0), V(0.19f, 0.085f, 0.1f), turn * Quaternion.Euler((i * 37 + seed) % 70, i * 53 % 50 - 25, (0.5f - t) * -50 + i * 29 % 60 - 30), Vector2.one, true, true); n.Box(Pt(i % 3 == 0 ? "#386341" : "#234A2F", 0.1f), p, V(0.1f, 0.15f, 0.1f), turn * Quaternion.Euler(i * 41 % 60, 20, i * 47 % 70), Vector2.one, true, true);
                    if (i % 3 == 1) n.Dome(PineWarm, p + turn * V(0, -0.06f, -0.08f), 0.025f, 0.03f, 5, 2);
                    if (i == 0) { var red = Pt("#B3202A", 0.35f); foreach (int e in new[] { -1, 1 }) { n.Box(red, p + turn * V(e * 0.09f, 0, -0.1f), V(0.17f, 0.1f, 0.04f), turn * Quaternion.Euler(0, 0, e * 20), Vector2.one, true, true); n.Box(red, p + turn * V(e * 0.05f, -0.16f, -0.09f), V(0.05f, 0.22f, 0.015f), turn * Quaternion.Euler(0, 0, e * 12), Vector2.one, true, true); } }
                }
        }

        /// A gable turned to the street: balcony, big windows, an attic light and deep eaves on trusses.
        void ChaletTop(PineJob j, PineShop s, PineWall up, Material trim, PineTrimSet set, List<PineGap> gaps, float low, float tall, float eave, float rise)
        {
            var k = j.K; var F = j.F[0]; float half = j.W / 2; int seed = j.Seed; bool log = s.Arch == "log";
            var wood = Surf.Get("timber", log ? "#7A5236" : "#6B4830", 0.8f); var boards = Surf.Get("timber", s.Shutter ?? "#9A6A40", 0.8f);
            for (int f = 1; f < s.Floors; f++)
            {
                float y = low + (f - 1) * tall; bool balcony = !log || f == 1;
                if (balcony && !s.Porch || f > 1)
                {
                    // Glass doors out to the balcony, windows either side.
                    var door = new PineGap(-0.95f, 0.95f, y + 0.05f, y + 2.3f); gaps.Add(door); PineWindow(k, j.Glass, j.Snow, j.Near, F, up, door, set, seed + f);
                    WindowRow(j, F, up, set, gaps, -half + 0.6f, half - 0.6f, 4, y + 0.75f, y + 2.3f, 1.15f, 0);
                    PineBalcony(k, j.Snow, j.Near, F, -half + 0.5f, half - 0.5f, y, 1.25f, wood, boards, seed + f);
                }
                else WindowRow(j, F, up, set, gaps, -half + 0.5f, half - 0.5f, 4, y + 0.85f, y + 2.4f, 1.3f);
            }
            float ay = eave + 0.45f, aw = Mathf.Min(1.5f, half * 0.2f);
            if (rise > 3.2f) foreach (int e in rise > 4.6f && !log ? new[] { -1, 0, 1 } : new[] { 0 })
            {
                var a = new PineGap(e * 1.75f - aw / 2, e * 1.75f + aw / 2, ay, ay + (e == 0 ? 1.7f : 1.25f)); gaps.Add(a); PineWindow(k, j.Glass, j.Snow, j.Near, F, up, a, set, seed + 40 + e);
            }
            PineWallOn(k, F, up, 3.2f, eave, rise, gaps);
            foreach (float y in s.Floors > 1 ? new[] { low, eave } : new[] { eave }) if (!log) F.Slab(k, wood, -half, half, y - 0.13f, y + 0.09f, -up.Proud - 0.09f, 0);
            PineGable(k, j.Snow, j.Near, V(0, eave, j.D / 2), 90, j.D, j.W, rise, 0.85f, 1.15f, new PineRoof { Skin = Surf.Get(log ? "corrugated" : "shingle", s.Roof), Truss = true, Trim = wood, Deep = 0.36f, Bare = 0.55f }, seed);
            PineChimney(k, j.Snow, V((seed % 2 == 0 ? 1 : -1) * half * 0.45f, eave, j.D * 0.62f), 1.1f, 0.9f, eave + rise + 0.9f, false);
            PineSmokes.Add(j.G.TransformPoint(V((seed % 2 == 0 ? 1 : -1) * half * 0.45f, eave + rise + 1.5f, j.D * 0.62f)));
        }

        /// A tall flat front: windows in rows, a bracketed cornice and a stepped or curved top.
        void BlockTop(PineJob j, PineShop s, PineWall up, Material trim, PineTrimSet set, List<PineGap> gaps, float low, float tall, float eave, float side)
        {
            var k = j.K; var F = j.F[0]; float half = j.W / 2; int seed = j.Seed; bool brick = s.Arch != "false";
            int n = Mathf.RoundToInt(j.W / (brick ? 2.7f : 3.3f));
            for (int f = 1; f < s.Floors; f++)
            {
                float y = low + (f - 1) * tall, y0 = y + 0.8f, y1 = y + 2.45f; int at = gaps.Count;
                WindowRow(j, F, up, set, gaps, -half + 0.5f, half - 0.5f, n, y0, y1, 1.15f);
                if (brick)
                    for (int i = at; i < gaps.Count; i++)
                    {
                        // A segmental stone arch with a keystone.
                        var w = gaps[i]; for (int a = 0; a < 7; a++) { float t = (a - 3) / 3f, x = w.X + t * 0.68f; F.Lean(k, trim, x, y1 + 0.32f - t * t * 0.13f, -0.06f, 0.21f, a == 3 ? 0.38f : 0.28f, 0.14f, -t * 22); }
                        F.Slab(k, up.Main, w.X0, w.X1, y1 + 0.1f, y1 + 0.24f, -0.02f, 0.02f);
                    }
                F.Slab(k, trim, -half, half, y + tall - 0.1f, y + tall + 0.04f, -0.09f, 0);
            }
            // The front stands taller than the roof behind it.
            float top = eave + (s.Floors == 1 ? 2.3f : s.Arch == "hall" ? 1.2f : 1.7f);
            PineWallOn(k, F, up, 3.2f, top, 0, gaps);
            var back = new PineFace { O = V(0, 0, 0.35f), Q = Quaternion.Euler(0, 180, 0), Half = half }; back.Slab(k, up.Main, -half, half, side - 0.6f, top, 0, 0.1f);
            foreach (int e in new[] { -1, 1 }) F.Slab(k, up.Main, e < 0 ? -half : half - 0.3f, e < 0 ? -half + 0.3f : half, side, top, 0, 0.35f);
            float cy = top - (brick ? 0.55f : 0.4f);
            if (up.Kind == "board" || up.Kind == "siding") foreach (int e in new[] { -1, 1 }) F.Slab(k, trim, e < 0 ? -half - 0.03f : half - 0.2f, e < 0 ? -half + 0.2f : half + 0.03f, 3.2f, top, -0.05f, 0.1f, true);
            F.Slab(k, trim, -half - 0.02f, half + 0.02f, cy - 0.1f, cy, -0.08f, 0);
            for (float x = -half + 0.2f; x < half; x += brick ? 0.45f : 0.8f)
            {
                F.Slab(k, trim, x - 0.06f, x + 0.06f, cy, cy + 0.26f, brick ? -0.2f : -0.3f, 0);
                if (!brick) F.Slab(k, trim, x - 0.05f, x + 0.05f, cy - 0.2f, cy, -0.16f, 0);
            }
            F.Slab(k, trim, -half - 0.08f, half + 0.08f, cy + 0.26f, cy + 0.36f, -0.36f, 0.35f); F.Slab(k, trim, -half - 0.12f, half + 0.12f, cy + 0.36f, cy + 0.44f, -0.44f, 0.38f);
            float crown = cy + 0.44f; SnowLine(j.Snow, F, -half - 0.1f, half + 0.1f, crown, -0.42f, 0.36f, 0.26f, seed);
            j.Near.Add(q => Icicles(q, V(-half, cy + 0.36f, -0.42f), V(half, cy + 0.36f, -0.42f), seed + 77, 0.4f));
            if (s.Arch == "false")
            {
                // The raised middle: a stepped board with the year on it.
                float mw = half * 0.55f, mh = 1.0f; bool arch = seed % 2 == 0;
                if (arch) for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-1, 1, (i + 0.5f) / 9), hh = mh * Mathf.Sqrt(1 - a * a * 0.9f); F.Slab(k, up.Main, a * mw - mw / 9, a * mw + mw / 9, crown, crown + hh, -0.12f, 0.2f); F.Slab(k, trim, a * mw - mw / 9, a * mw + mw / 9, crown + hh, crown + hh + 0.1f, -0.2f, 0.26f); j.Snow.Heap(V(a * mw, crown + hh + 0.09f, 0.03f), mw / 8, 0.12f, 0.9f); }
                else { F.Slab(k, up.Main, -mw, mw, crown, crown + mh, -0.12f, 0.2f); F.Slab(k, trim, -mw - 0.08f, mw + 0.08f, crown + mh, crown + mh + 0.12f, -0.24f, 0.28f); SnowLine(j.Snow, F, -mw, mw, crown + mh + 0.12f, -0.22f, 0.26f, 0.2f, seed + 1); }
                string year = "EST. " + (1889 + seed % 23); j.B.Signs.Add(t => Letters(t, V(0, crown + mh * 0.48f, -0.14f), year, Shapes.Hex(s.Trim == "#4A3324" ? "#4A3324" : "#F6EEDA"), mw * 1.3f, 0.5f));
            }
            // The roof behind: a low flat one, deep in snow, with a chimney and a stove pipe.
            foreach (int e in new[] { -1, 1 }) SnowLine(j.Snow, j.F[e < 0 ? 2 : 3], -j.D / 2, j.D / 2 - 0.3f, side, 0, 0.25f, 0.18f, seed + e);
            SnowLine(j.Snow, j.F[1], -half, half, side, 0, 0.25f, 0.18f, seed + 5);
            for (int i = 1; i < 4; i++) j.F[i].Slab(k, up.Main, -j.F[i].Half, j.F[i].Half, side - 0.5f, side, 0.01f, 0.25f);
            k.Ground(Sf("gravel", "#6E6A64"), Rect.MinMaxRect(-half + 0.2f, 0.3f, half - 0.2f, j.D - 0.2f), side - 0.45f); PineFlat(j.Snow, -half + 0.2f, half - 0.2f, side - 0.44f, 0.3f, j.D - 0.2f, 0.32f, seed);
            float cx = (seed % 2 == 0 ? 1 : -1) * half * 0.5f; PineChimney(k, j.Snow, V(cx, side - 0.5f, j.D * 0.6f), 1.1f, 0.8f, side + 1.6f, false, brick ? up.Main : null); PineSmokes.Add(j.G.TransformPoint(V(cx, side + 2.2f, j.D * 0.6f)));
            k.Cyl(Nickel, V(-cx, side - 0.4f, j.D * 0.75f), 0.12f, 1.5f, 10); k.Cyl(Nickel, V(-cx, side + 1.15f, j.D * 0.75f), 0.22f, 0.16f, 10, true, 0.5f, 0.04f);
        }

        /// The chimneys that smoke.
        public readonly List<Vector3> PineSmokes = new List<Vector3>();

        /// The name: carved over the porch or on a band under goosenecks, and on a blade you read from down the walk.
        void PineSignOf(PineJob j, PineShop s, Material trim, Material brass)
        {
            var k = j.K; float half = j.W / 2, w = Mathf.Min(half * 1.5f, 8.2f); var board = Surf.Get("timber", s.Color, 0.7f); var ink = Shapes.Hex("#FBF0D8");
            if (s.Porch)
            {
                float y = 4.0f, z = -2.72f; var F = j.F[0];
                F.Slab(k, trim, -w / 2 - 0.12f, w / 2 + 0.12f, y - 0.5f, y + 0.5f, z, z + 0.1f); F.Slab(k, board, -w / 2, w / 2, y - 0.4f, y + 0.4f, z - 0.04f, z + 0.02f);
                foreach (int e in new[] { -1, 1 }) F.Tip(k, trim, e * w * 0.4f, y - 0.05f, z + 0.45f, 0.08f, 0.9f, 0.08f, 50);
                SnowLine(j.Snow, F, -w / 2 - 0.1f, w / 2 + 0.1f, y + 0.5f, z - 0.02f, z + 0.12f, 0.12f, j.Seed);
                j.B.Signs.Add(t => Letters(t, V(0, y, z - 0.055f), s.Name, ink, w * 0.95f, 0.62f));
            }
            else if (s.Kind != "cinema")
            {
                var F = j.F[0]; F.Slab(k, board, -half + 0.3f, half - 0.3f, 3.24f, 4.0f, -0.1f, 0.2f); F.Slab(k, trim, -half + 0.2f, half - 0.2f, 4.0f, 4.12f, -0.26f, 0.1f); F.Slab(k, trim, -half + 0.25f, half - 0.25f, 3.18f, 3.26f, -0.15f, 0.2f);
                SnowLine(j.Snow, F, -half + 0.2f, half - 0.2f, 4.12f, -0.25f, -0.02f, 0.1f, j.Seed);
                j.B.Signs.Add(t => Letters(t, V(0, 3.62f, -0.115f), s.Name, ink, w, 0.58f));
                j.Near.Add(n =>
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float x = i * half * 0.5f;
                        n.Tube(PineIron, V(x, 4.05f, -0.2f), V(x, 4.4f, -0.5f), 0.016f, 6, false); n.Tube(PineIron, V(x, 4.4f, -0.5f), V(x, 4.24f, -0.68f), 0.016f, 6, false); n.Tube(PineIron, V(x, 4.25f, -0.67f), V(x, 4.12f, -0.72f), 0.05f, 10, false, 0.13f); n.Disc(PineWarm, V(x, 4.14f, -0.71f), 0.05f, 8);
                    }
                });
            }
            // The blade.
            float bx = -half + 1.6f, by = s.Porch ? 2.72f : 2.75f, bz = s.Porch ? -1.7f : -1.35f;
            j.Near.Add(n =>
            {
                if (s.Porch) foreach (int e in new[] { -1, 1 }) n.Tube(PineIron, V(bx, by + 0.3f, bz + e * 0.3f), V(bx, 3.4f, bz + e * 0.3f), 0.01f, 4, false);
                else { n.Tube(PineIron, V(bx, by + 0.36f, 0), V(bx, by + 0.36f, bz - 0.5f), 0.02f, 6); n.Tube(PineIron, V(bx, by - 0.1f, 0), V(bx, by + 0.34f, bz * 0.5f), 0.012f, 5, false); }
                n.Box(trim, V(bx, by, bz), V(0.05f, 0.62f, 0.94f), 0, 0.5f, true, true); n.Box(board, V(bx, by, bz), V(0.075f, 0.52f, 0.84f), 0, 0.5f, true, true);
            });
            j.B.Signs.Add(t => { foreach (int e in new[] { -1, 1 }) Letters(t, V(bx + e * 0.042f, by, bz), s.Name, ink, 0.76f, 0.46f, e > 0 ? -90 : 90); });
        }

        // ---------- Rooms only Pinecrest has ----------

        void PineFit(string kind, Kit k, Transform g, float w, float deep)
        {
            switch (kind)
            {
                case "brew":
                    // Copper kettles behind the bar, stools along it, taps on a pipe.
                    var copper = Surf.Get("brushed", "#C27A48") ?? Pt("#C27A48", 0.8f);
                    for (int i = 0; i < 4; i++) { float x = -w + 1.6f + i * (2 * w - 3.2f) / 3; k.Cyl(copper, V(x, 0.3f, deep - 0.9f), 0.75f, 1.5f, 20); k.Dome(copper, V(x, 1.8f, deep - 0.9f), 0.75f, 0.45f, 20, 5); k.Cyl(copper, V(x, 2.2f, deep - 0.9f), 0.14f, 1.2f, 12); k.Ring(PineIron, V(x, 1.0f, deep - 0.9f), 0.765f, 0.06f, 20); foreach (int e in new[] { -1, 1 }) k.Cyl(PineIron, V(x + e * 0.5f, 0.03f, deep - 1.3f), 0.04f, 0.4f, 6); }
                    k.Box(Wood("#5A3A24"), V(0, 0.55f, 2.35f), V(w * 1.4f, 1.0f, 0.5f)); k.Box(Wood("#8A5A34"), V(0, 1.08f, 2.3f), V(w * 1.45f, 0.07f, 0.7f), 0, 0.5f, true, true);
                    for (float x = -w * 0.6f; x < w * 0.62f; x += 0.95f) Stool(new Pen(k, x, 1.65f), "#8A5A34");
                    k.Tube(Nickel, V(-1.2f, 1.62f, 2.45f), V(1.2f, 1.62f, 2.45f), 0.05f, 10); foreach (int e in new[] { -1, 1 }) k.Tube(Nickel, V(e * 0.9f, 1.1f, 2.45f), V(e * 0.9f, 1.62f, 2.45f), 0.04f, 8);
                    for (int i = 0; i < 7; i++) { float x = -1.05f + i * 0.35f; k.Tube(Nickel, V(x, 1.62f, 2.42f), V(x, 1.5f, 2.3f), 0.015f, 6); k.Box(Pt(Goods[i % 8], 0.5f), V(x, 1.82f, 2.4f), V(0.06f, 0.3f, 0.04f)); }
                    for (int i = 0; i < 5; i++) { float x = -w + 0.7f; k.Cyl(Wood("#7A5236"), V(x, 0.03f + i / 3 * 0.85f, 1.2f + i % 3 * 0.75f + i / 3 * 0.35f), 0.3f, 0.8f, 14); k.Ring(PineIron, V(x, 0.25f + i / 3 * 0.85f, 1.2f + i % 3 * 0.75f + i / 3 * 0.35f), 0.306f, 0.05f, 14); }
                    break;
                case "ski":
                    // Skis and boards stood along the walls, jackets on a rail, boots in rows.
                    string[] paint = { "#E2463F", "#2D6CDF", "#F2C230", "#2E9E5B", "#F28C28", "#26282C", "#8E6CDE" };
                    for (int i = 0; i < Mathf.FloorToInt((2 * w - 1) / 0.32f); i++)
                    {
                        float x = -w + 0.6f + i * 0.32f; var c = Pt(paint[i % 7], 0.7f); bool board = i % 5 == 4;
                        k.Box(c, V(x, 1.05f, deep - 0.18f), V(board ? 0.27f : 0.09f, board ? 1.55f : 1.8f, 0.02f), Quaternion.Euler(-6, 0, 0), Vector2.one, true, true); if (!board) k.Box(c, V(x + 0.11f, 1.05f, deep - 0.18f), V(0.09f, 1.8f, 0.02f), Quaternion.Euler(-6, 0, 0), Vector2.one, true, true);
                        k.Box(Pt("#1D1E20", 0.4f), V(x + 0.05f, 0.95f, deep - 0.23f), V(0.17f, 0.2f, 0.06f)); k.Tube(c, V(x, 1.95f, deep - 0.27f), V(x, 2.06f, deep - 0.36f), 0.045f, 6);
                    }
                    k.Box(Wood("#8A5F3E"), V(0, 2.25f, deep - 0.08f), V(2 * w - 0.4f, 0.1f, 0.12f));
                    foreach (int e in new[] { -1, 1 }) Rack(new Pen(k, e * w * 0.45f, 2.3f), e + 3);
                    for (int i = 0; i < 12; i++) { var at = V(w - 0.45f, 0.35f + i / 4 * 0.5f, 1.2f + i % 4 * 0.55f); k.Box(Pt(paint[i % 7], 0.6f), at + V(0, 0.16f, 0.03f), V(0.13f, 0.3f, 0.14f)); k.Box(Pt("#1D1E20", 0.5f), at + V(-0.05f, 0.05f, 0), V(0.3f, 0.1f, 0.13f)); if (i % 4 == 0) k.Box(Wood("#8A5F3E"), at + V(0, -0.03f, 0.83f), V(0.5f, 0.04f, 2.3f)); }
                    Till(new Pen(k, -1.6f, 3.0f), 1.8f, "#6B4830", "#C8372D");
                    break;
                case "gallery":
                    // Landscapes under picture lights and carved pieces on plinths.
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -w + 1.5f + i * (2 * w - 3) / 4, h = i % 2 == 0 ? 1.0f : 1.35f; k.Box(Wood("#3A2418"), V(x, 1.75f, deep - 0.05f), V(1.9f, h + 0.18f, 0.06f), 0, 0.5f, true, true);
                        string[] sky = { "#E8B48A", "#8FB8D8", "#5A6F9A", "#D9D3E4", "#F0CFA0" }; k.Box(Pt(sky[i], 0.2f), V(x, 1.75f, deep - 0.085f), V(1.72f, h, 0.02f));
                        for (int m = 0; m < 3; m++) { float mx = x - 0.55f + m * 0.55f, my = 1.75f - h / 2; var a = V(mx - 0.42f, my, deep - 0.097f - m * 0.001f); k.Tri(Pt(new[] { "#6E7F92", "#4F6274", "#8798A8" }[m], 0.15f), a, V(mx, my + h * (0.55f + (m * 2 + i) % 3 * 0.13f), a.z), V(mx + 0.3f, my, a.z), Vector2.zero, Vector2.up, Vector2.right); }
                        k.Tube(Pt("#C9A24B", 0.8f), V(x - 0.3f, 1.85f + h / 2 + 0.12f, deep - 0.25f), V(x + 0.3f, 1.85f + h / 2 + 0.12f, deep - 0.25f), 0.025f, 6);
                    }
                    for (int i = 0; i < 3; i++) { float x = (i - 1) * w * 0.55f; k.Box(Pt("#EDE9E0", 0.3f), V(x, 0.5f, 2.2f), V(0.55f, 0.95f, 0.55f)); Bear(new Pen(k, x, 2.2f, i * 50 + 160, 0.95f), i == 1 ? "#4A2E1E" : "#8A5A32", 2.2f); }
                    break;
                case "cinema":
                    k.Box(Pt("#7A1F2B", 0.3f), V(0, 0.55f, 3.2f), V(4.2f, 1.05f, 0.8f)); k.Box(Pt("#D9B24A", 0.6f), V(0, 1.1f, 3.15f), V(4.4f, 0.07f, 0.95f), 0, 0.5f, true, true);
                    k.Box(Pt("#C8322E", 0.4f), V(-1.4f, 1.5f, 3.3f), V(0.8f, 0.75f, 0.6f)); k.Box(PineWarm, V(-1.4f, 1.6f, 2.99f), V(0.65f, 0.4f, 0.01f)); for (int i = 0; i < 18; i++) k.Dome(Pt("#F6E7A8", 0.2f), V(-1.68f + i % 6 * 0.11f, 1.42f + i / 6 * 0.05f, 2.95f), 0.05f, 0.05f, 5, 2);
                    for (int i = 0; i < 4; i++) { float x = -w + 1.2f + i * (2 * w - 2.4f) / 3; k.Box(Pt("#C9A24B", 0.7f), V(x, 1.9f, deep - 0.05f), V(1.1f, 1.6f, 0.05f)); k.Box(Pt(Goods[i * 2], 0.4f), V(x, 1.9f, deep - 0.08f), V(0.98f, 1.48f, 0.02f)); k.Dome(Pt(Goods[i * 2 + 1], 0.4f), V(x, 1.65f, deep - 0.09f), 0.32f, 0.5f, 12, 4); }
                    break;
                case "hotel":
                    k.Box(PineRubble, V(-w * 0.45f, 1.5f, deep - 0.35f), V(3.0f, 3.0f, 0.7f)); k.Box(Pt("#141210"), V(-w * 0.45f, 0.65f, deep - 0.71f), V(1.4f, 1.0f, 0.02f)); k.Box(Wood("#5A3A24"), V(-w * 0.45f, 1.45f, deep - 0.75f), V(2.6f, 0.16f, 0.3f), 0, 0.5f, true, true);
                    for (int i = 0; i < 5; i++) k.Cyl(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF8A2E" : "#FFC45A")), V(-w * 0.45f - 0.4f + i * 0.2f, 0.18f, deep - 0.8f), 0.1f, 0.5f - Mathf.Abs(i - 2) * 0.1f, 6, false, 0.5f, 0.01f);
                    k.Box(Wood("#5A3A24"), V(w * 0.45f, 0.58f, deep - 1.3f), V(3.4f, 1.1f, 0.7f)); k.Box(Sf("marble", "#CFC7B8"), V(w * 0.45f, 1.16f, deep - 1.3f), V(3.6f, 0.06f, 0.85f), 0, 0.5f, true, true);
                    for (int i = 0; i < 15; i++) { var at = V(w * 0.45f - 1 + i % 5 * 0.5f, 1.7f + i / 5 * 0.4f, deep - 0.08f); k.Box(Wood("#8A5F3E"), at, V(0.44f, 0.34f, 0.1f)); k.Box(Pt("#C9A24B", 0.8f), at + V(0, -0.05f, -0.06f), V(0.04f, 0.12f, 0.02f)); }
                    foreach (int e in new[] { -1, 1 }) { var p = new Pen(k, -w * 0.45f + e * 1.3f, 2.3f, e * -35); p.Box(Pt("#7A2E22", 0.3f), 0, 0.35f, 0, 0.9f, 0.35f, 0.85f, true); p.Box(Pt("#7A2E22", 0.3f), 0, 0.8f, -0.38f, 0.9f, 0.75f, 0.18f, true); foreach (int s in new[] { -1, 1 }) p.Box(Pt("#6A261C", 0.3f), s * 0.42f, 0.5f, 0, 0.16f, 0.5f, 0.85f, true); }
                    break;
            }
        }

        // ---------- What shows a shop's trade from the street ----------

        void PineTrade(PineJob j, PineShop s, float eave, float rise)
        {
            float half = j.W / 2; var g = j.G; var near = j.Near; var k = j.K; int seed = j.Seed; var wood = Surf.Get("timber", "#7A5236", 0.8f);
            void Bench(Kit n, float x)
            {
                foreach (int e in new[] { -1, 1 }) { n.Tube(wood, V(x + e * 0.75f, 0, -0.55f), V(x + e * 0.75f, 0.42f, -0.55f), 0.07f, 8); n.Tube(wood, V(x + e * 0.75f, 0, -0.95f), V(x + e * 0.75f, 0.42f, -0.95f), 0.07f, 8); }
                foreach (var z in new[] { -0.62f, -0.88f }) n.Tube(Surf.Get("timber", "#A87C50", 0.6f), V(x - 1, 0.48f, z), V(x + 1, 0.48f, z), 0.12f, 9); n.Tube(wood, V(x - 1, 0.92f, -0.42f), V(x + 1, 0.92f, -0.42f), 0.09f, 8); foreach (int e in new[] { -1, 1 }) n.Tube(wood, V(x + e * 0.75f, 0.42f, -0.5f), V(x + e * 0.75f, 0.95f, -0.42f), 0.05f, 6);
            }
            void Barrel(Kit n, Vector3 at, string fill)
            {
                n.Cyl(Surf.Get("timber", "#8A5F3E", 1), at, 0.25f, 0.36f, 14, false, 0.5f, 0.31f); n.Cyl(Surf.Get("timber", "#8A5F3E", 1), at + V(0, 0.36f, 0), 0.31f, 0.36f, 14, true, 0.5f, 0.25f);
                foreach (var y in new[] { 0.08f, 0.6f }) n.Ring(PineIron, at + V(0, y, 0), 0.292f, 0.05f, 14); if (fill == null) return;
                for (int i = 0; i < 9; i++) n.Dome(Pt(fill, 0.4f), at + V(Mathf.Cos(i * 0.9f) * 0.15f * (i > 0 ? 1 : 0), 0.7f, Mathf.Sin(i * 0.9f) * 0.15f), 0.08f, 0.1f, 7, 3);
            }
            float bx = half * 0.62f;
            if (s.Kind != "cinema") near.Add(n => Bench(n, seed % 2 == 0 ? bx : -bx + 0.4f));
            j.B.Signs.Add(t => PineBoardOf(t, s, seed % 2 == 0 ? -1.75f : 1.75f));
            switch (s.Name)
            {
                case "Pinecrest General Store":
                    near.Add(n =>
                    {
                        for (int i = 0; i < 4; i++) Barrel(n, V(-half + 1.1f + i * 0.72f, 0, -0.55f), new[] { "#B8322A", "#D9A441", "#8FA94A", "#A8743E" }[i]);
                        // Sleds leaned on the wall, snow shovels, a stack of firewood bundles.
                        for (int i = 0; i < 3; i++) { float x = 1.75f + i * 0.5f; for (int b = -1; b <= 1; b++) n.Box(Surf.Get("timber", "#B98A54"), V(x + b * 0.12f, 0.6f, -0.32f), V(0.1f, 1.15f, 0.03f), Quaternion.Euler(-12, 0, 0), Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) n.Tube(Pt("#B3202A", 0.6f), V(x + e * 0.2f, 0.05f, -0.48f), V(x + e * 0.2f, 1.25f, -0.22f), 0.02f, 6); }
                    });
                    break;
                case "Alpine Bakery":
                    near.Add(n =>
                    {
                        // A golden pretzel over the walk.
                        var gold = Pt("#D9963A", 0.75f); var c = V(half - 1.8f, 3.0f, -1.5f); n.Tube(PineIron, V(c.x, 3.75f, 0), V(c.x, 3.75f, -1.9f), 0.02f, 6); n.Tube(PineIron, V(c.x, 3.75f, -1.5f), V(c.x, 3.38f, -1.5f), 0.01f, 5);
                        float[] pz = { -0.2f, 0, 0.2f, 0.38f, 0.42f, 0.22f, 0, -0.22f, -0.42f, -0.38f, -0.2f, 0, 0.2f }, py = { -0.33f, -0.02f, 0.25f, 0.24f, -0.06f, -0.33f, -0.4f, -0.33f, -0.06f, 0.24f, 0.25f, -0.02f, -0.33f };
                        var last = Vector3.zero;
                        for (int i = 0; i <= 48; i++)
                        {
                            float t = i / 4f; int q = Mathf.Min((int)t, 11); float u = t - q; float C(float[] v) { float A = v[Mathf.Max(q - 1, 0)], B = v[q], D = v[q + 1], E = v[Mathf.Min(q + 2, 12)]; return 0.5f * (2 * B + (D - A) * u + (2 * A - 5 * B + 4 * D - E) * u * u + (3 * B - A - 3 * D + E) * u * u * u); }
                            var p = c + V((t - 6) * 0.008f, C(py), C(pz)); if (i > 0) n.Tube(gold, last, p, 0.055f, 8, false); last = p;
                        }
                    });
                    break;
                case "Elk Horn Saloon":
                    near.Add(n => { Antlers(n, V(0, 5.15f, -0.25f), 1.5f); for (int i = 0; i < 2; i++) Barrel(n, V((i * 2 - 1) * 1.75f, 0, -0.5f), null); });
                    near.Add(n => { foreach (int e in new[] { -1, 1 }) { n.Tube(wood, V(e * 2.6f + 2, 0, -2.75f), V(e * 2.6f + 2, 1.0f, -2.75f), 0.08f, 8); } n.Tube(wood, V(-0.8f, 0.92f, -2.75f), V(4.8f, 0.92f, -2.75f), 0.07f, 8); });
                    break;
                case "Glacier Gallery": case "Hearthside Inn": case "Pinecrest Outfitters":
                    near.Add(n => { Antlers(n, V(0, eave + (s.Floors > 1 ? rise * 0.72f : rise * 0.62f), -0.4f), 1.1f); });
                    if (s.Name == "Pinecrest Outfitters") near.Add(n => SkiRack(n, half * 0.35f, half - 0.6f, seed));
                    break;
                case "Powder House Skis":
                    near.Add(n =>
                    {
                        SkiRack(n, -half + 0.8f, -1.9f, seed);
                        foreach (int e in new[] { -1, 1 }) { n.Box(Pt("#C8372D", 0.7f), V(e * 0.1f, eave - 0.55f, -0.42f - (e + 1) * 0.02f), V(0.16f, 2.6f, 0.03f), Quaternion.Euler(0, 0, e * 38), Vector2.one, true, true); }
                    });
                    break;
                case "Bear Paw Pharmacy":
                    near.Add(n => { var c = V(half - 1.7f, 2.9f, -1.4f); n.Tube(PineIron, V(c.x, 3.6f, 0), V(c.x, 3.6f, -1.5f), 0.02f, 6); n.Tube(Pt("#EFE8D8", 0.4f), c + V(-0.05f, 0, 0), c + V(0.05f, 0, 0), 0.5f, 24); foreach (int e in new[] { -1, 1 }) { n.Tube(Pt("#2E5A40", 0.4f), c + V(e * 0.05f, -0.1f, 0), c + V(e * 0.07f, -0.1f, 0), 0.2f, 16); for (int i = 0; i < 4; i++) { float a = (40 + i * 33) * Mathf.Deg2Rad; var p = c + V(0, Mathf.Sin(a) * 0.3f - 0.02f, Mathf.Cos(a) * 0.3f); n.Tube(Pt("#2E5A40", 0.4f), p + V(e * 0.05f, 0, 0), p + V(e * 0.07f, 0, 0), 0.075f, 10); } } });
                    break;
                case "Trailhead Coffee":
                    near.Add(n =>
                    {
                        var c = V(half - 1.8f, 2.75f, -1.45f); var mug = Pt("#C8372D", 0.6f); n.Tube(PineIron, V(c.x, 3.75f, 0), V(c.x, 3.75f, -1.8f), 0.02f, 6); n.Tube(PineIron, V(c.x, 3.75f, c.z), V(c.x, 3.35f, c.z), 0.01f, 5);
                        n.Cyl(mug, c, 0.3f, 0.58f, 20); n.Disc(Pt("#4A2C18", 0.7f), c + V(0, 0.585f, 0), 0.27f, 18); for (int i = 0; i < 8; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 8, b = a + Mathf.PI / 8; n.Tube(mug, c + V(0, 0.3f + Mathf.Sin(a) * 0.17f, -0.3f - Mathf.Cos(a) * 0.17f), c + V(0, 0.3f + Mathf.Sin(b) * 0.17f, -0.3f - Mathf.Cos(b) * 0.17f), 0.04f, 7, false); } n.Dome(PineSnow, c + V(0, 0.58f, 0), 0.2f, 0.12f, 12, 3);
                    });
                    near.Add(n => { foreach (var x in new[] { -3.4f, 3.2f }) { RoundTable(new Pen(n, x, -1.35f, 0, -0.04f), "#8A5E3A", 0.32f); Chair(new Pen(n, x - 0.62f, -1.35f, 90, -0.04f), "#8A5E3A", PineIron); Chair(new Pen(n, x + 0.62f, -1.35f, 270, -0.04f), "#8A5E3A", PineIron); Cup(new Pen(n, x, -1.35f), 0.05f, 0.715f, 0.02f); } });
                    break;
                case "Antler Antiques": near.Add(n => { Antlers(n, V(0, 4.95f, -0.2f), 1.3f); for (int i = 0; i < 3; i++) { Chair(new Pen(n, half - 1.2f - i * 0.7f, -0.6f, 180 + i * 14, -0.04f), i == 1 ? "#5E7F6A" : "#8A5A34", wood); } }); break;
                case "Black Bear Brewing Co.":
                    near.Add(n =>
                    {
                        for (int i = 0; i < 3; i++) Barrel(n, V(half - 0.9f - i * 0.66f, 0, -0.5f), null); Barrel(n, V(half - 1.2f, 0.72f, -0.5f), null);
                        CarvedBear(n, V(-half + 1.0f, 0, -1.2f), 150, "#3A2A1E", 1.0f);
                    });
                    break;
                case "Copper Kettle Fondue":
                    near.Add(n => { var cu = Surf.Get("brushed", "#C8743C") ?? Pt("#C8743C", 0.8f); var c = V(half - 1.8f, 2.75f, -1.4f); n.Tube(PineIron, V(c.x, 3.75f, 0), V(c.x, 3.75f, -1.7f), 0.02f, 6); n.Cyl(cu, c, 0.26f, 0.2f, 18, false, 0.5f, 0.4f); n.Cyl(cu, c + V(0, 0.2f, 0), 0.4f, 0.22f, 18, true, 0.5f, 0.36f); foreach (int e in new[] { -1, 1 }) n.Tube(PineIron, c + V(0, 0.4f, e * 0.36f), V(c.x, 3.75f, c.z), 0.012f, 5, false); });
                    break;
                case "Snowcap Sweets":
                    near.Add(n =>
                    {
                        // Candy canes by the door and lollipops in the drift.
                        foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 14; i++) { Vector3 C(int q) => q < 10 ? V(e * 1.55f, q * 0.17f, -0.5f) : V(e * (1.55f + 0.2f - 0.2f * Mathf.Cos((q - 10) * 0.8f)), 1.7f + 0.2f * Mathf.Sin((q - 10) * 0.8f), -0.5f); n.Tube(Pt(i % 2 == 0 ? "#D32F3C" : "#FBF7F0", 0.7f), C(i), C(i + 1), 0.06f, 9); }
                        for (int i = 0; i < 5; i++) { var p = V(half - 0.8f - i * 0.5f, 0, -0.5f); n.Tube(Pt("#FFFFFF", 0.5f), p, p + V(0, 1.0f + i % 2 * 0.3f, 0), 0.02f, 6); var c = p + V(0, 1.2f + i % 2 * 0.3f, 0); for (int r = 3; r > 0; r--) n.Tube(Pt(r % 2 == 0 ? "#FFFFFF" : new[] { "#E8486F", "#3FA7D6", "#F2C230", "#7CC36A", "#B07CD8" }[i], 0.7f), c + V(0, 0, -0.03f - (3 - r) * 0.004f), c + V(0, 0, 0.03f + (3 - r) * 0.004f), r * 0.085f, 16); }
                    });
                    break;
                case "Pinecrest Post Office":
                    near.Add(n =>
                    {
                        var blue = Pt("#1F4FA0", 0.5f); foreach (int b in new[] { 0, 1 }) { var m = V(half - 1.0f - b * 0.8f, 0, -1.9f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) n.Box(blue, m + V(e * 0.2f, 0.08f, f * 0.18f), V(0.05f, 0.16f, 0.05f)); n.Box(blue, m + V(0, 0.6f, 0), V(0.5f, 0.9f, 0.46f)); n.Tube(blue, m + V(-0.25f, 1.05f, 0), m + V(0.25f, 1.05f, 0), 0.23f, 18); n.Box(Pt("#EDEFF2", 0.4f), m + V(0, 0.75f, 0.232f), V(0.34f, 0.12f, 0.006f)); n.Dome(PineSnow, m + V(0, 1.26f, 0), 0.24f, 0.09f, 10, 3); }
                        FlagOn(n, V(-half + 0.6f, 5.0f, 0), true);
                    });
                    break;
                case "Ridge Realty": near.Add(n => { for (int i = 0; i < 6; i++) { n.Box(Pt("#F4F1EA", 0.3f), V(2.0f + i % 3 * 0.62f, 1.2f + i / 3 * 0.55f, 0.06f), V(0.5f, 0.42f, 0.01f)); n.Box(Pt(new[] { "#7FA3C4", "#8FB98A", "#D9B08A" }[i % 3], 0.3f), V(2.0f + i % 3 * 0.62f, 1.27f + i / 3 * 0.55f, 0.052f), V(0.42f, 0.22f, 0.01f)); } }); break;
                case "Lantern Toys": near.Add(n => { foreach (int e in new[] { -1, 1 }) Nutcracker(n, V(e * 1.65f, 0, -0.75f), e); }); break;
                case "Old Hearth Ironworks": near.Add(n => { var a = V(half - 1.4f, 0, -1.2f); n.Cyl(wood, a, 0.32f, 0.5f, 12); n.Box(PineIron, a + V(0, 0.58f, 0), V(0.3f, 0.16f, 0.22f)); n.Box(PineIron, a + V(0, 0.72f, 0), V(0.7f, 0.14f, 0.24f)); n.Tube(PineIron, a + V(0.35f, 0.74f, 0), a + V(0.62f, 0.76f, 0), 0.09f, 8, true, 0.01f); for (int i = 0; i < 5; i++) { n.Ring(PineIron, V(-half + 1 + i * 0.45f, 1.2f, -0.3f), 0.12f, 0.03f, 12); n.Tube(PineIron, V(-half + 1 + i * 0.45f, 0.4f, -0.3f), V(-half + 1 + i * 0.45f, 1.9f, -0.3f), 0.015f, 5); } }); break;
                case "Pine Cone Diner":
                    // A lit arrow and a pine cone on the roof line, and a row of news boxes.
                    k.Box(Pt("#B23A2E", 0.5f), V(half - 0.5f, 6.1f, -0.85f), V(0.24f, 3.0f, 1.3f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(Pt("#F1E8D4", 0.5f), V(half - 0.5f + e * 0.13f, 6.1f, -0.85f), V(0.02f, 2.8f, 1.1f), 0, 0.5f, true, true);
                    k.Box(PineIron, V(half - 0.5f, 7.2f, -0.15f), V(0.08f, 0.08f, 0.5f), 0, 0.5f, true, true); k.Box(PineIron, V(half - 0.5f, 5.1f, -0.15f), V(0.08f, 0.08f, 0.5f), 0, 0.5f, true, true);
                    j.Snow.Heap(V(half - 0.5f, 7.6f, -0.85f), 0.62f, 0.16f, 0.3f, 90);
                    j.B.Signs.Add(t => { foreach (int e in new[] { -1, 1 }) Letters(t, V(half - 0.5f + e * 0.145f, 6.1f, -0.85f), "D\nI\nN\nE\nR", Shapes.Hex("#B23A2E"), 0.9f, 2.7f, e > 0 ? -90 : 90); });
                    near.Add(n => { for (int i = 0; i < 26; i++) foreach (int e in new[] { -1, 1 }) { float t = i / 26f * 7.8f; var p = t < 2.8f ? V(0, t - 1.4f, -0.6f) : t < 3.9f ? V(0, 1.4f, t - 2.8f - 0.55f) : t < 6.7f ? V(0, 1.4f - (t - 3.9f), 0.6f) : V(0, -1.4f, 0.55f - (t - 6.7f)); n.Dome(PineWarm, V(half - 0.5f + e * 0.145f, 6.1f, -0.85f) + p, 0.035f, 0.035f, 6, 2); } for (int i = 0; i < 3; i++) PaperBox(n, V(-half + 0.8f + i * 0.5f, 0, -2.0f), 180, Pt(new[] { "#C8322E", "#E0B330", "#2D5DA8" }[i], 0.5f)); });
                    break;
                case "Woodsmoke BBQ":
                    near.Add(n => { var a = V(half - 1.6f, 0, -1.3f); n.Tube(PineIron, a + V(-0.8f, 0.85f, 0), a + V(0.8f, 0.85f, 0), 0.36f, 16); n.Cyl(PineIron, a + V(0.55f, 1.15f, 0), 0.07f, 1.0f, 8); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) n.Tube(PineIron, a + V(e * 0.6f, 0.6f, f * 0.2f), a + V(e * 0.65f, 0, f * 0.3f), 0.025f, 5); n.Tube(Nickel, a + V(-0.4f, 1.0f, -0.38f), a + V(0.4f, 1.0f, -0.38f), 0.02f, 6); WoodPile(n, null, V(-half + 1.4f, 0, -0.45f), 2.0f, 1.0f, 0.4f, seed); });
                    break;
                case "Basecamp Barbers":
                    near.Add(n => { var c = V(1.55f, 1.35f, -0.28f); n.Cyl(Nickel, c + V(0, -0.1f, 0), 0.13f, 0.1f, 14); n.Cyl(Nickel, c + V(0, 0.8f, 0), 0.13f, 0.1f, 14); n.Dome(PineWarm, c + V(0, 0.9f, 0), 0.12f, 0.12f, 12, 4); for (int y = 0; y < 16; y++) for (int a = 0; a < 12; a++) { float p = a * Mathf.PI / 6, q = p + Mathf.PI / 6; int col = (a + y) % 6; var m = Pt(col < 2 ? "#C8322E" : col < 4 ? "#F6F3EC" : "#2D5DA8", 0.7f); Vector3 At(float an, float yy) => c + V(Mathf.Cos(an) * 0.1f, yy * 0.05f, Mathf.Sin(an) * 0.1f); n.Quad(m, At(p, y), At(p, y + 1), At(q, y + 1), At(q, y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } });
                    break;
                case "Mountain Mutual Bank":
                    // Four stone columns and a clock on the corner.
                    foreach (var x in new[] { -1.6f, 1.6f, -half + 0.3f, half - 0.3f }) { k.Cyl(PineCap, V(x, 0, -0.42f), 0.3f, 0.25f, 14); k.Cyl(Sf("ashlar", "#C2BBAE"), V(x, 0.25f, -0.42f), 0.24f, 2.7f, 14, true, 0.5f, 0.2f); k.Cyl(PineCap, V(x, 2.95f, -0.42f), 0.2f, 0.25f, 14, true, 0.5f, 0.32f); }
                    near.Add(n => Clock(n, V(half - 0.6f, 5.3f, -1.0f), 0.5f)); near.Add(n => { n.Tube(PineIron, V(half - 0.6f, 5.95f, 0), V(half - 0.6f, 5.95f, -1.0f), 0.03f, 6); n.Tube(PineIron, V(half - 0.6f, 5.95f, -1), V(half - 0.6f, 5.8f, -1), 0.03f, 6); });
                    break;
                case "Pinecrest Town Hall": TownHallTop(j, s, eave); break;
                case "Silver Screen Cinema": Marquee(j, s); break;
            }
        }

        /// The chalkboard on the walk outside a shop.
        void PineBoardOf(Transform t, PineShop s, float x)
        {
            string say = s.Name switch
            {
                "Alpine Bakery" => "Warm\nstrudel $5", "Trailhead Coffee" => "Maple\nlatte $6", "Pine Cone Diner" => "Cherry pie\n& coffee $9", "Black Bear Brewing Co." => "Tonight\ntrivia 8 PM", "Snowcap Sweets" => "Fresh\nfudge", "Copper Kettle Fondue" => "Fondue\nfor two", "Woodsmoke BBQ" => "Brisket\ntoday",
                "Elk Horn Saloon" => "Live music\nFriday", "Pinecrest General Store" => "Firewood\n$8", "Powder House Skis" => "Fresh\npowder 9 in", "Pinecrest Outfitters" => "Snowshoes\nto rent", "Summit Books" => "Story hour\n4 PM", "Lantern Toys" => "Trains\nare in", _ => null,
            };
            if (say == null) return;
            var k = new Kit { Chart = true }; SandwichBoard(k, t, V(x, 0, -2.0f), say); k.Build(t, "Board", false, true);
        }

        static void SkiRack(Kit n, float x0, float x1, int seed)
        {
            var wood = Surf.Get("timber", "#8A5F3E", 0.8f); string[] c = { "#E2463F", "#2D6CDF", "#F2C230", "#2E9E5B", "#F28C28", "#26282C" };
            foreach (var y in new[] { 0.35f, 1.15f }) n.Tube(wood, V(x0, y, -0.5f), V(x1, y, -0.5f), 0.05f, 8); foreach (var x in new[] { x0 + 0.1f, x1 - 0.1f }) n.Tube(wood, V(x, 0, -0.5f), V(x, 1.3f, -0.5f), 0.06f, 8);
            int i = seed; for (float x = x0 + 0.35f; x < x1 - 0.25f; x += 0.3f, i++) { var m = Pt(c[i % 6], 0.7f); foreach (int e in new[] { 0, 1 }) { n.Box(m, V(x + e * 0.1f, 0.92f, -0.62f), V(0.085f, 1.75f, 0.018f), Quaternion.Euler(-7, 0, 0), Vector2.one, true, true); n.Box(m, V(x + e * 0.1f, 1.84f, -0.56f), V(0.08f, 0.16f, 0.016f), Quaternion.Euler(32, 0, 0), Vector2.one, true, true); } n.Box(Pt("#1D1E20", 0.4f), V(x + 0.05f, 0.85f, -0.66f), V(0.17f, 0.22f, 0.06f), Quaternion.Euler(-7, 0, 0), Vector2.one, true, true); }
        }

        static void Antlers(Kit n, Vector3 at, float s)
        {
            var bone = Pt("#E3D3B0", 0.35f); n.Box(Surf.Get("timber", "#5A3A24"), at + V(0, 0, 0.03f), V(0.4f, 0.5f, 0.06f) * s, 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                Vector3 A(float t) => at + V(e * (0.08f + 0.75f * Mathf.Sin(t * 1.7f)), 0.05f + 0.95f * t * t + 0.12f * t, -0.12f - 0.25f * Mathf.Sin(t * 2.4f)) * s;
                for (int i = 0; i < 8; i++) n.Tube(bone, A(i / 8f), A((i + 1) / 8f), 0.04f * s * (1.15f - i / 9f), 7, false, 0.04f * s * (1.02f - i / 9f));
                foreach (var t in new[] { 0.2f, 0.42f, 0.62f, 0.8f }) { var p = A(t); n.Tube(bone, p, p + V(e * 0.06f, 0.3f, -0.16f) * s, 0.028f * s, 6, false, 0.004f); }
            }
        }

        static void CarvedBear(Kit n, Vector3 at, float yaw, string hex, float s)
        {
            var p = new Pen(n, at.x, at.z, yaw, at.y); var m = Surf.Get("timber", hex, 2); var pale = Surf.Get("timber", "#B08A5C", 2);
            void Egg(Material q, float x, float y, float z, float r, float h) { n.Cyl(q, p.P(x, y, z) , r * 0.75f, h * 0.35f, 12, false, 0.5f, r); n.Dome(q, p.P(x, y + h * 0.35f, z), r, h * 0.65f, 12, 5); }
            n.Cyl(pale, p.P(0, 0, 0), 0.45f * s, 0.16f * s, 14); Egg(m, 0, 0.16f * s, 0, 0.38f * s, 1.05f * s); Egg(m, 0, 1.02f * s, 0.03f * s, 0.24f * s, 0.44f * s);
            foreach (int e in new[] { -1, 1 }) { Egg(m, e * 0.17f * s, 1.38f * s, 0, 0.08f * s, 0.12f * s); Egg(m, e * 0.2f * s, 0.16f * s, 0.22f * s, 0.16f * s, 0.28f * s); p.Tube(m, V(e * 0.32f, 0.88f, 0.05f) * s, V(e * 0.2f, 0.62f, 0.42f) * s, 0.09f * s, 8); n.Dome(Pt("#0E0E10", 0.8f), p.P(e * 0.09f * s, 1.26f * s, 0.23f * s), 0.025f * s, 0.03f * s, 6, 2); }
            p.Tube(pale, V(0, 1.16f, 0.18f) * s, V(0, 1.14f, 0.36f) * s, 0.09f * s, 10); n.Dome(Pt("#0E0E10", 0.7f), p.P(0, 1.17f * s, 0.36f * s), 0.035f * s, 0.04f * s, 8, 2);
        }

        static void Nutcracker(Kit n, Vector3 at, int e)
        {
            var coat = Pt(e < 0 ? "#B3202A" : "#24457A", 0.5f); var black = Pt("#17181A", 0.5f); var gold = Pt("#D9B24A", 0.7f); var skin = Pt("#E9C9A4", 0.4f);
            n.Box(black, at + V(0, 0.06f, 0), V(0.5f, 0.12f, 0.45f)); foreach (int s in new[] { -1, 1 }) { n.Cyl(black, at + V(s * 0.1f, 0.12f, 0), 0.08f, 0.3f, 10); n.Cyl(Pt("#F4F1EA", 0.5f), at + V(s * 0.1f, 0.42f, 0), 0.075f, 0.28f, 10); n.Cyl(coat, at + V(s * 0.25f, 0.72f, 0), 0.055f, 0.4f, 8); n.Dome(skin, at + V(s * 0.25f, 0.66f, 0), 0.05f, 0.06f, 8, 2); n.Dome(gold, at + V(s * 0.23f, 1.1f, 0), 0.1f, 0.05f, 10, 2); }
            n.Cyl(coat, at + V(0, 0.7f, 0), 0.19f, 0.42f, 14, true, 0.5f, 0.2f); n.Ring(black, at + V(0, 0.78f, 0), 0.205f, 0.06f, 14); for (int i = 0; i < 3; i++) n.Dome(gold, at + V(0, 0.86f + i * 0.08f, -0.2f), 0.02f, 0.02f, 6, 2);
            n.Cyl(skin, at + V(0, 1.12f, 0), 0.13f, 0.26f, 12); n.Box(Pt("#F4F1EA", 0.3f), at + V(0, 1.17f, -0.12f), V(0.14f, 0.12f, 0.05f)); foreach (int s in new[] { -1, 1 }) n.Box(black, at + V(s * 0.05f, 1.31f, -0.13f), V(0.03f, 0.03f, 0.02f)); n.Cyl(black, at + V(0, 1.38f, 0), 0.15f, 0.26f, 14, true, 0.5f, 0.17f); n.Ring(gold, at + V(0, 1.4f, 0), 0.158f, 0.05f, 14); n.Tube(Pt("#F4F1EA", 0.2f), at + V(0, 1.6f, -0.14f), at + V(0, 1.8f, -0.12f), 0.035f, 6);
        }

        static void FlagOn(Kit n, Vector3 at, bool stars)
        {
            var tip = at + V(0, 1.1f, -1.7f); n.Tube(Pt("#D9D4C6", 0.6f), at, tip, 0.025f, 7); n.Dome(Pt("#C9A24B", 0.8f), tip, 0.05f, 0.06f, 8, 3);
            for (int i = 0; i < 9; i++) for (int r = 0; r < 7; r++)
            {
                float t = 0.35f + i * 0.07f; Vector3 P(float a, float d) => Vector3.Lerp(at, tip, a) + V(0.05f * Mathf.Sin(a * 14 + d * 2), -d, 0); bool blue = i > 4 && r < 4; var m = Sf("weave", blue ? "#24386B" : r % 2 == 0 ? "#B22234" : "#F2EEE4");
                var a0 = P(t, r * 0.13f); var a1 = P(t, r * 0.13f + 0.13f); var b0 = P(t + 0.07f, r * 0.13f); var b1 = P(t + 0.07f, r * 0.13f + 0.13f); n.Face(m, a1, a0, b0, b1, Vector2.one); n.Face(m, b1, b0, a0, a1, Vector2.one);
            }
        }

        static void Clock(Kit n, Vector3 c, float r)
        {
            n.Tube(PineIron, c + V(-0.14f, 0, 0), c + V(0.14f, 0, 0), r, 24); n.Tube(PineIron, c + V(0, 0, 0.0f), c + V(0, 0.0f, 0.0f), r, 24);
            foreach (int e in new[] { -1, 1 })
            {
                n.Tube(Shapes.Glow(Shapes.Hex("#FFF3D6")), c + V(e * 0.14f, 0, 0), c + V(e * 0.15f, 0, 0), r * 0.88f, 24);
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; n.Box(Pt("#17181A"), c + V(e * 0.156f, Mathf.Cos(a) * r * 0.74f, Mathf.Sin(a) * r * 0.74f), V(0.01f, r * 0.14f, r * 0.05f), Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0), Vector2.one, true, true); }
                n.Box(Pt("#17181A"), c + V(e * 0.16f, r * 0.2f, r * 0.12f), V(0.01f, r * 0.5f, r * 0.06f), Quaternion.Euler(30, 0, 0), Vector2.one, true, true); n.Box(Pt("#17181A"), c + V(e * 0.16f, r * 0.12f, -r * 0.28f), V(0.01f, r * 0.66f, r * 0.045f), Quaternion.Euler(-66, 0, 0), Vector2.one, true, true);
            }
        }

        /// The clock tower with its bell, a pediment over the door.
        void TownHallTop(PineJob j, PineShop s, float eave)
        {
            var k = j.K; var white = Surf.Get("siding", "#F1EAD9"); var trim = Surf.Get("concrete", s.Trim); float y = eave + 1.0f, z = 2.6f, w = 3.2f; int seed = j.Seed;
            var tower = new PineWall("siding", "#F1EAD9"); var F = j.F[0];
            for (int i = 0; i < 4; i++)
            {
                var f = new PineFace { O = V(0, 0, z) + Quaternion.Euler(0, i * 90, 0) * V(0, 0, -w / 2), Q = Quaternion.Euler(0, i * 90, 0), Half = w / 2 };
                PineWallOn(k, f, tower, y - 1.2f, y + 3.4f, 0, new List<PineGap>()); foreach (int e in new[] { -1, 1 }) f.Slab(k, trim, e < 0 ? -w / 2 - 0.05f : w / 2 - 0.25f, e < 0 ? -w / 2 + 0.25f : w / 2 + 0.05f, y - 1.2f, y + 3.4f, -0.06f, 0.05f, true);
                f.Slab(k, trim, -w / 2 - 0.2f, w / 2 + 0.2f, y + 3.4f, y + 3.62f, -0.25f, 0.1f); SnowLine(j.Snow, f, -w / 2 - 0.2f, w / 2 + 0.2f, y + 3.62f, -0.24f, 0.1f, 0.14f, seed + i);
                // The clock on each side.
                var c = f.P(0, y + 1.9f, -0.02f); var o = f.Q * V(0, 0, -1); k.Tube(PineIron, c, c + o * 0.1f, 1.02f, 28); k.Tube(Shapes.Glow(Shapes.Hex("#FFF3D6")), c + o * 0.1f, c + o * 0.11f, 0.92f, 28);
                for (int h = 0; h < 12; h++) { float a = h * 30; f.Lean(k, Pt("#17181A"), Mathf.Sin(a * Mathf.Deg2Rad) * 0.78f, y + 1.9f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.78f, -0.14f, 0.05f, 0.16f, 0.015f, -a); }
                f.Lean(k, Pt("#17181A"), 0.2f, y + 2.0f, -0.145f, 0.07f, 0.5f, 0.015f, -62); f.Lean(k, Pt("#17181A"), -0.05f, y + 2.25f, -0.15f, 0.05f, 0.74f, 0.015f, 8);
                // The open belfry above.
                foreach (int e in new[] { -1, 1 }) f.Slab(k, trim, e < 0 ? -1.3f : 1.05f, e < 0 ? -1.05f : 1.3f, y + 3.62f, y + 5.5f, 0.25f, 0.5f, true);
                f.Slab(k, trim, -1.35f, 1.35f, y + 5.3f, y + 5.6f, 0.2f, 0.5f); f.Slab(k, trim, -1.3f, 1.3f, y + 4.3f, y + 4.38f, 0.3f, 0.38f);
            }
            var brass = Surf.Get("brushed", "#B8864A") ?? Pt("#B8864A", 0.8f); k.Cyl(brass, V(0, y + 4.2f, z), 0.5f, 0.25f, 18, false, 0.5f, 0.4f); k.Cyl(brass, V(0, y + 4.45f, z), 0.4f, 0.45f, 18, true, 0.5f, 0.24f); k.Tube(PineIron, V(-1.1f, y + 5.05f, z), V(1.1f, y + 5.05f, z), 0.05f, 8);
            var cap = Surf.Get("shingle", s.Roof); k.Hip(cap, V(0, y + 5.6f, z), 2.7f, 2.7f, 2.6f, 0, 0.3f); k.Tube(brass, V(0, y + 8.1f, z), V(0, y + 9.1f, z), 0.035f, 6); k.Box(brass, V(0, y + 8.8f, z), V(0.9f, 0.05f, 0.03f), 0, 0.5f, true, true);
            for (int e = 0; e < 4; e++) { var q = Quaternion.Euler(0, e * 90, 0); j.Snow.Sheet(7, 5, (i, v) => { float t = 0.12f + v * 0.17f, half = 1.65f * (1 - t) * 0.94f; return V(0, y + 5.6f, z) + q * V(Mathf.Lerp(-half, half, i / 6f), 2.6f * t + 0.13f * Mathf.Sin(v / 4f * Mathf.PI) * Mathf.Sin(i / 6f * Mathf.PI) + 0.03f, -1.65f * (1 - t) - 0.05f); }, Vector3.up); }
            // The pediment and flags.
            j.Near.Add(n => { foreach (int e in new[] { -1, 1 }) FlagOn(n, V(e * 3.2f, 5.4f, 0), true); });
        }

        /// The cinema's lit canopy and tall blade.
        void Marquee(PineJob j, PineShop s)
        {
            var k = j.K; float half = j.W / 2, w = Mathf.Min(half * 1.5f, 10); var red = Pt("#7A1F2B", 0.5f); var cream = Shapes.Glow(Shapes.Hex("#F7EBCB")); var gold = Pt("#D9B24A", 0.75f);
            k.Box(red, V(0, 3.9f, -1.15f), V(w, 1.0f, 2.3f), 0, 0.5f, true, true); k.Box(cream, V(0, 3.9f, -2.32f), V(w - 0.6f, 0.75f, 0.04f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(cream, V(e * (w / 2 + 0.01f), 3.9f, -1.15f), V(0.04f, 0.75f, 1.8f), 0, 0.5f, true, true);
            foreach (var y in new[] { 3.38f, 4.42f }) k.Box(gold, V(0, y, -1.15f), V(w + 0.12f, 0.07f, 2.42f), 0, 0.5f, true, true);
            j.Snow.Sheet(12, 5, (a, b) => V(Mathf.Lerp(-w / 2, w / 2, a / 11f), 4.46f + 0.2f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(a / 11f * Mathf.PI))) * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(b / 4f * Mathf.PI))), Mathf.Lerp(-2.3f, 0, b / 4f)), Vector3.up);
            k.Box(red, V(0, 7.0f, -0.75f), V(0.5f, 5.0f, 1.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(gold, V(e * 0.26f, 7.0f, -0.75f), V(0.03f, 5.1f, 1.3f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(red, V(e * 0.28f, 7.0f, -0.75f), V(0.03f, 4.8f, 1.0f), 0, 0.5f, true, true);
            j.Snow.Heap(V(0, 9.5f, -0.75f), 0.62f, 0.2f, 0.45f, 90);
            j.B.Signs.Add(t => { Letters(t, V(0, 3.9f, -2.36f), "SNOWED IN  ·  7:00\nTHE LONG THAW  ·  9:15", Shapes.Hex("#7A1F2B"), w - 1, 0.66f); foreach (int e in new[] { -1, 1 }) Letters(t, V(e * 0.3f, 7.0f, -0.75f), "S\nI\nL\nV\nE\nR", Shapes.Hex("#FFE9B8"), 0.85f, 4.5f, e > 0 ? -90 : 90); });
            j.Near.Add(n => { for (float x = -w / 2 + 0.1f; x < w / 2; x += 0.25f) foreach (var y in new[] { 3.38f, 4.42f }) n.Dome(PineWarm, V(x, y - 0.02f, -2.39f), 0.035f, 0.04f, 6, 2); for (float x = -w / 2 + 0.5f; x < w / 2; x += 0.7f) for (int z = 0; z < 3; z++) n.Dome(PineWarm, V(x, 3.32f, -0.5f - z * 0.7f), 0.06f, 0.02f, 8, 2); });
        }

        // ---------- Homes and cabins ----------

        static readonly string[] PineDoors = { "#A63A2C", "#2F5D6B", "#D9A441", "#3E6B4F", "#5A3E2B", "#24457A" };

        void Cabin(Vector3 front, float yaw, float w, float d, float h, string wallHex, string roofHex, string name, string signHex)
        {
            var j = OpenPine(front, yaw, w, d, name); var k = j.K; var snow = j.Snow; int seed = j.Seed; float half = w / 2; var F = j.F[0]; bool home = name == null && w > 11.5f;
            // Four kinds of house: log cabin, front-gabled chalet, board farmhouse, shingled cottage.
            int kind = name != null ? (seed % 2) : home ? (seed / 3) % 4 : 0;
            var wall = new PineWall(kind == 0 ? "log" : kind == 1 ? "log" : kind == 2 ? "board" : "shake", kind < 2 ? (seed % 3 == 0 ? "#A8764A" : seed % 3 == 1 ? "#8C5E3C" : "#6E4A30") : wallHex);
            var upper = kind == 1 ? new PineWall("board", seed % 2 == 0 ? "#7A5236" : wallHex) : wall;
            var trim = Surf.Get("timber", kind == 2 ? "#F1E8D4" : kind == 3 ? "#EDE3CC" : "#5E4029", 0.8f); var wood = Surf.Get("timber", "#6B4830", 0.8f);
            var set = new PineTrimSet { Frame = trim, Sash = Pt("#F2EBDB", 0.4f), Shutter = kind == 0 && seed % 2 == 0 ? null : Surf.Get("boards", PineDoors[(seed + 2) % 6]), Boxes = kind == 1 || kind == 3, Wreath = true, Candle = true };
            float eave = kind == 1 ? Mathf.Max(h, 3.6f) : Mathf.Min(h, 3.7f), rise; bool out_ = kind == 1; rise = out_ ? half * 0.78f : d / 2 * (kind == 3 ? 1.0f : 0.8f);
            PineDeck(k, j.G, F, -half, half, 2.4f, 0, Surf.Get("planks", "#8A6A4C"));
            // Walls.
            for (int i = 0; i < 4; i++)
            {
                var f = j.F[i]; var gaps = new List<PineGap>(); bool gable = out_ ? i < 2 : i >= 2; float r = gable ? rise : 0;
                if (i == 0)
                {
                    var door = new PineGap(-0.55f, 0.55f, 0.02f, 2.15f); gaps.Add(door); PineDoor(k, j.Glass, j.Near, f, wall, door, set, PineDoors[seed % 6], false);
                    int per = w > 14 ? 3 : w < 9.5f ? 1 : 2; if (per == 1) foreach (int e in new[] { -1, 1 }) WindowRow(j, f, wall, set, gaps, e < 0 ? -half + 0.4f : 0.9f, e < 0 ? -0.9f : half - 0.4f, 1, 0.8f, 2.15f, 1.3f);
                    else foreach (int e in new[] { -1, 1 }) WindowRow(j, f, wall, set, gaps, e < 0 ? -half + 0.3f : 1.0f, e < 0 ? -1.0f : half - 0.3f, home && seed % 3 == 0 && e > 0 ? 1 : per, 0.75f, 2.2f, home && seed % 3 == 0 && e > 0 ? 2.6f : 1.05f);
                    if (out_) { var g = new PineGap(-0.8f, 0.8f, eave + 0.35f, eave + 2.0f); gaps.Add(g); PineWindow(k, j.Glass, snow, j.Near, f, upper, g, set, seed); }
                }
                else
                {
                    WindowRow(j, f, wall, set, gaps, -f.Half + 1, f.Half - 1, i == 1 ? 3 : 2, 0.85f, 2.2f, 1.05f, i == 2 + seed % 2 ? 0 : 99);
                    if (gable && rise > 2.4f) { var g = new PineGap(-0.5f, 0.5f, eave + 0.3f, eave + 1.5f); if (!(i == 2 + seed % 2)) { gaps.Add(g); PineWindow(k, j.Glass, snow, j.Near, f, upper, g, set, seed + i); } }
                    Drift(snow, f, -f.Half, f.Half, 0.5f, 1.1f, seed + i);
                }
                PineWallOn(k, f, wall, 0.3f, eave, upper == wall ? r : 0, gaps); if (upper != wall && r > 0) { PineWallOn(k, f, upper, eave, eave, r, gaps); f.Slab(k, wood, -f.Half, f.Half, eave - 0.1f, eave + 0.12f, -0.2f, 0); }
                // A stone foot all round.
                var stone = new List<PineGap>(); if (i == 0) stone.Add(new PineGap(-0.71f, 0.71f, 0, 2)); PineWallOn(k, new PineFace { O = f.P(0, 0, -wall.Proud - 0.06f), Q = f.Q, Half = f.Half + 0.1f }, new PineWall("stone", "#857E74"), -0.4f, 0.34f, 0, stone);
                foreach (var (a, b) in i == 0 ? new[] { (-f.Half - 0.1f, -0.71f), (0.71f, f.Half + 0.1f) } : new[] { (-f.Half - 0.1f, f.Half + 0.1f) }) f.Slab(k, PineCap, a, b, 0.32f, 0.38f, -wall.Proud - 0.11f, 0);
                if (wall.Kind != "log") foreach (int e in new[] { -1, 1 }) f.Slab(k, trim, e < 0 ? -f.Half - 0.04f : f.Half - 0.16f, e < 0 ? -f.Half + 0.16f : f.Half + 0.04f, 0.38f, eave, -0.05f, 0.05f, true);
            }
            if (wall.Kind == "log") foreach (int e in new[] { -1, 1 }) foreach (var z in new[] { 0f, d }) { int ee = e; float zz = z; j.Near.Add(n => LogCorner(n, wall, V(ee * half, 0, zz), ee, zz > 1 ? 1 : -1, 0.3f, eave)); }
            // Roof.
            var roof = new PineRoof { Skin = Surf.Get(kind == 0 || kind == 2 ? "corrugated" : "shingle", roofHex), Truss = out_, Trim = kind >= 2 ? trim : wood, Deep = 0.36f, Bare = 0.5f };
            if (out_) PineGable(k, snow, j.Near, V(0, eave, d / 2), 90, d, w, rise, 0.7f, 0.9f, roof, seed);
            else
            {
                PineGable(k, snow, j.Near, V(0, eave, d / 2), 0, w, d, rise, 0.55f, 0.6f, roof, seed);
                if (w > 9.5f && name == null || kind >= 2) foreach (int e in kind == 2 ? new[] { 0 } : new[] { -1, 1 }) Dormer(j, wall, set, roof, e * half * 0.5f, eave, rise, d, kind == 2 ? 2.6f : 1.7f, seed + e);
            }
            // The porch.
            var pr = new PineRoof { Skin = roof.Skin, Trim = roof.Trim, Deep = 0.26f, Bare = 0.4f };
            float ph = Mathf.Min(3.25f, eave - 0.1f); PineLean(k, snow, j.Near, F, -half, half, ph, ph - 0.5f, 2.55f, pr, seed);
            PinePosts(k, F, -half + 0.2f, half - 0.2f, 0, ph - 0.84f, -2.25f, Mathf.Max(2, Mathf.RoundToInt(w / 3f)) / 2 * 2, kind >= 2 ? trim : Surf.Get("timber", "#8A5F3E", 0.6f), kind < 2);
            foreach (int e in new[] { -1, 1 }) PineRailing(k, snow, j.Near, F, e < 0 ? -half + 0.25f : 1.2f, e < 0 ? -1.2f : half - 0.25f, 0, -2.25f, kind >= 2 ? trim : wood, kind >= 2 ? trim : wood, false, seed + e);
            j.Near.Add(n => { for (int s = 1; s <= 1; s++) n.Box(Surf.Get("planks", "#7A5A40"), V(0, -0.12f, -2.65f), V(2.0f, 0.1f, 0.5f)); });
            // Chimney up one end, with firewood stacked beside the porch.
            int side = seed % 2 == 0 ? -1 : 1;
            if (out_) { PineChimney(k, snow, V(side * half * 0.5f, eave, d * 0.6f), 1.0f, 0.8f, eave + rise + 0.7f, false); PineSmokes.Add(j.G.TransformPoint(V(side * half * 0.5f, eave + rise + 1.3f, d * 0.6f))); }
            else { PineChimney(k, snow, V(side * (half + 0.42f), -0.3f, d / 2), 0.9f, 1.5f, eave + rise + 1.0f, false); PineSmokes.Add(j.G.TransformPoint(V(side * (half + 0.42f), eave + rise + 1.6f, d / 2))); }
            j.Near.Add(n =>
            {
                WoodPile(n, null, V(-side * (half * 0.72f), 0, -0.5f), w > 9.5f ? 2.0f : 1.2f, 0.9f, 0.4f, seed);
                // Two porch chairs and strings of lights along the eave.
                if (home) foreach (int e in new[] { 0, 1 }) Rocker(n, V(side * (half * 0.45f + e * 1.0f), 0, -1.3f), 180 + (e * 2 - 1) * 14, PineDoors[(seed + 3) % 6]);
                string[] bulbs = { "#FFD27A", "#FF5A4A", "#5AC46A", "#5AA8FF" }; bool plain = seed % 2 == 0;
                for (float x = -half; x <= half; x += 0.28f) n.Dome(Shapes.Glow(Shapes.Hex(plain ? "#FFE2A8" : bulbs[Mathf.Abs((int)(x * 3.6f)) % 4])), V(x, ph - 0.68f + 0.04f * Mathf.Sin(x * 5), -2.66f), 0.035f, 0.05f, 6, 2);
            });
            if (name != null)
            {
                float sw = Mathf.Min(w - 1.5f, 7), sy = ph + 0.12f, sz = -2.62f; var board = Surf.Get("timber", signHex ?? "#5A3E2B", 0.7f); F.Slab(k, wood, -sw / 2 - 0.1f, sw / 2 + 0.1f, sy - 0.42f, sy + 0.42f, sz, sz + 0.09f); F.Slab(k, board, -sw / 2, sw / 2, sy - 0.33f, sy + 0.33f, sz - 0.04f, sz); SnowLine(snow, F, -sw / 2 - 0.1f, sw / 2 + 0.1f, sy + 0.42f, sz - 0.02f, sz + 0.1f, 0.12f, seed);
                j.B.Signs.Add(t => Letters(t, V(0, sy, sz - 0.05f), name, Shapes.Hex("#FBF0D8"), sw * 0.95f, 0.52f));
            }
            if (home) { var w0 = j.G.TransformPoint(V(0, 0, -5.4f)); pinePaths.Add(new Vector2(w0.x, w0.z)); Yard(j, side); }
            ClosePine(j, eave);
        }

        /// A little window house standing on the slope of the roof.
        static void Dormer(PineJob j, PineWall wall, PineTrimSet set, PineRoof roof, float x, float eave, float rise, float d, float wide, int seed)
        {
            float slope = rise / (d / 2), z0 = 0.75f, y0 = eave + z0 * slope - 0.1f, h = 1.55f, hw = wide / 2, r = hw * 0.85f, back = (y0 + h + r - eave) / slope;
            var w = wall.Kind == "log" ? new PineWall("board", wall.Hex) : wall; var f = new PineFace { O = V(x, 0, z0), Half = hw }; var g = new PineGap(-hw * 0.6f, hw * 0.6f, y0 + 0.45f, y0 + h - 0.05f);
            PineWallOn(j.K, f, w, y0 - 0.1f, y0 + h, r, new List<PineGap> { g }); PineWindow(j.K, j.Glass, j.Snow, j.Near, f, w, g, new PineTrimSet { Frame = set.Frame, Sash = set.Sash, Candle = true }, seed);
            foreach (int e in new[] { -1, 1 }) { var s = new PineFace { O = V(x + e * hw, 0, (z0 + back) / 2), Q = Quaternion.Euler(0, e < 0 ? 90 : 270, 0), Half = (back - z0) / 2 }; PineWallOn(j.K, s, w, y0 - 0.1f, y0 + h, 0, new List<PineGap>()); }
            PineGable(j.K, j.Snow, j.Near, V(x, y0 + h, (z0 + back) / 2), 90, back - z0, wide, r, 0.25f, 0.3f, new PineRoof { Skin = roof.Skin, Trim = roof.Trim, Deep = 0.24f, Bare = 0.2f, Tails = false }, seed);
        }

        static void WoodPile(Kit n, SnowPile s, Vector3 at, float wide, float tall, float deep, int seed)
        {
            var bark = Surf.Get("timber", "#6B4C34", 1); var cut = Surf.Get("timber", "#D9B588", 2); int row = 0;
            for (float y = 0.09f; y < tall; y += 0.15f, row++)
                for (float x = -wide / 2 + (row % 2) * 0.08f; x < wide / 2; x += 0.17f)
                {
                    int i = (int)((x + 9) * 11) + row * 5 + seed; float r = 0.07f + i % 3 * 0.01f, push = i % 4 * 0.02f; var c = at + V(x, y, 0);
                    n.Tube(bark, c + V(0, 0, deep / 2), c + V(0, 0, -deep / 2 - push), r, 7, false); n.Tube(cut, c + V(0, 0, -deep / 2 - push), c + V(0, 0, -deep / 2 - push - 0.004f), r * 0.94f, 7);
                }
            foreach (int e in new[] { -1, 1 }) n.Box(bark, at + V(e * (wide / 2 + 0.06f), tall / 2, 0), V(0.08f, tall + 0.15f, deep), 0, 0.5f, true, true);
        }

        static void Rocker(Kit n, Vector3 at, float yaw, string hex)
        {
            var p = new Pen(n, at.x, at.z, yaw, at.y); var m = Pt(hex, 0.35f);
            for (int i = 0; i < 5; i++) { p.Box(m, 0, 0.4f - i * 0.018f, 0.25f - i * 0.12f, 0.62f, 0.025f, 0.1f, true); n.Box(m, p.P((i - 2) * 0.125f, 0.78f, -0.4f), V(0.11f, 0.85f - Mathf.Abs(i - 2) * 0.05f, 0.025f), p.Turn * Quaternion.Euler(-18, 0, 0), Vector2.one, true, true); }
            foreach (int e in new[] { -1, 1 }) { p.Box(m, e * 0.37f, 0.62f, -0.02f, 0.13f, 0.03f, 0.75f, true); p.Box(m, e * 0.34f, 0.3f, 0.26f, 0.05f, 0.62f, 0.09f, true); p.Box(m, e * 0.34f, 0.26f, -0.3f, 0.05f, 0.5f, 0.09f, true); }
        }

        /// The front yard: a dug-out path, the fence, a mailbox, and what kids and dads leave in the snow.
        void Yard(PineJob j, int side)
        {
            float half = j.W / 2; int seed = j.Seed; var g = j.G; const float low = -PorchTall, z1 = -5.4f; float bed = low + 0.02f; var k = j.K; var snow = j.Snow;
            // The path: stone underfoot, thrown snow heaped each side.
            k.Ground(Sf("slabs", "#9A948A"), Rect.MinMaxRect(-0.8f, z1, 0.8f, -2.4f), bed);
            foreach (int e in new[] { -1, 1 })
            {
                float ee = e; snow.Sheet(8, 5, (a, b) => { float t = a / 7f, u = b / 4f, end = Mathf.Sin(Mathf.Clamp01(t * 5) * Mathf.PI / 2) * Mathf.Sin(Mathf.Clamp01((1 - t) * 5) * Mathf.PI / 2); return V(ee * (0.72f + u * 0.85f), low + end * (0.26f + 0.12f * Mathf.PerlinNoise(t * 5 + seed, ee)) * Mathf.Sin(Mathf.Pow(u, 0.6f) * Mathf.PI), Mathf.Lerp(z1 + 0.1f, -2.75f, t)); }, Vector3.up);
                // Split-rail fence with snow on the rails, down both sides of the lot.
            }
            var rail = Surf.Get("timber", "#7A6450", 0.8f); float fz0 = z1 + 0.1f;
            foreach (int e in new[] { -1, 1 })
            {
                float x0 = e < 0 ? -half - 3 : 2.2f, x1 = e < 0 ? -2.2f : half + 3; int n = Mathf.RoundToInt((x1 - x0) / 2.1f);
                for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(x0, x1, i / (float)n); k.Tube(rail, V(x, low, fz0), V(x, low + 1.0f, fz0), 0.07f, 7); snow.Heap(V(x, low + 0.99f, fz0), 0.1f, 0.1f, 1, 0, 8, 3); }
                foreach (var y in new[] { 0.42f, 0.78f }) k.Tube(rail, V(x0, low + y, fz0), V(x1, low + y + 0.02f, fz0), 0.045f, 6);
                SnowLine(snow, j.F[0], x0, x1, low + 0.82f, fz0 - 0.05f, fz0 + 0.05f, 0.07f, seed + e);
                var a = g.TransformPoint(V(x0, 0, fz0 - 0.08f)); var b = g.TransformPoint(V(x1, 0, fz0 + 0.08f)); Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
            }
            j.Near.Add(n =>
            {
                // Mailbox under a cap of snow.
                var m = V(2.6f, low, z1 - 0.3f); n.Box(rail, m + V(0, 0.55f, 0), V(0.09f, 1.1f, 0.09f)); n.Box(Pt(PineDoors[(seed + 1) % 6], 0.5f), m + V(0, 1.18f, 0), V(0.2f, 0.17f, 0.46f)); n.Tube(Pt(PineDoors[(seed + 1) % 6], 0.5f), m + V(0, 1.26f, -0.23f), m + V(0, 1.26f, 0.23f), 0.1f, 12); n.Dome(PineSnow, m + V(0, 1.34f, 0), 0.13f, 0.1f, 10, 3); n.Box(Pt("#C8322E", 0.5f), m + V(0.12f, 1.36f, 0.1f), V(0.015f, 0.18f, 0.06f));
                float x = side * half * 0.62f; var at = V(x, low, -4.2f);
                switch (seed % 4)
                {
                    case 0: case 1: SnowMan(n, at, 180 - side * 20, seed); break;
                    case 2:
                        // A half-built snow fort and the shovel that built it.
                        for (int i = 0; i < 26; i++) { int r = i / 10; float a = (i % 10 + r * 0.5f) * 0.3f + 0.2f; n.Box(PineSnow, at + V(Mathf.Cos(a) * 1.2f, 0.16f + r * 0.3f, Mathf.Sin(a) * -1.0f), V(0.4f, 0.28f, 0.26f), Quaternion.Euler(0, a * Mathf.Rad2Deg + 90, i % 3 - 1), Vector2.one, true, true); }
                        n.Tube(rail, at + V(1.6f, 0, 0.2f), at + V(1.5f, 1.2f, 0.3f), 0.018f, 6); n.Box(Pt("#C8322E", 0.5f), at + V(1.62f, 0.15f, 0.2f), V(0.34f, 0.38f, 0.04f), 10, 0.5f, true, true); break;
                    default:
                        // A sled left out.
                        for (int b = -1; b <= 1; b++) n.Box(Surf.Get("timber", "#B98A54"), at + V(b * 0.13f, 0.22f, 0), V(0.11f, 0.025f, 1.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { n.Tube(Pt("#B3202A", 0.6f), at + V(e * 0.2f, 0.05f, 0.6f), at + V(e * 0.2f, 0.05f, -0.6f), 0.018f, 6); n.Tube(Pt("#B3202A", 0.6f), at + V(e * 0.2f, 0.05f, -0.6f), at + V(e * 0.2f, 0.3f, -0.8f), 0.018f, 6); foreach (var z in new[] { -0.35f, 0.35f }) n.Tube(Pt("#B3202A", 0.6f), at + V(e * 0.2f, 0.05f, z), at + V(e * 0.18f, 0.22f, z), 0.015f, 5); } break;
                }
            });
        }

        static void SnowMan(Kit n, Vector3 at, float yaw, int seed)
        {
            var p = new Pen(n, at.x, at.z, yaw, at.y); float y = 0; var coal = Pt("#141416", 0.4f);
            void Ball(float r) { for (int half = 0; half < 2; half++) { if (half == 0) n.Dome(PineSnow, p.P(0, y + r * 0.85f, 0), r, r, 16, 6); else n.Cyl(PineSnow, p.P(0, y + r * 0.1f, 0), r * 0.68f, r * 0.75f, 16, false, 0.5f, r); } y += r * 1.62f; }
            Ball(0.52f); float mid = y; Ball(0.38f); float head = y; Ball(0.27f);
            foreach (int e in new[] { -1, 1 }) { n.Dome(coal, p.P(e * 0.09f, head + 0.3f, 0.23f), 0.028f, 0.03f, 6, 2); p.Tube(Surf.Get("timber", "#4A3426"), V(e * 0.33f, mid + 0.35f, 0), V(e * 0.85f, mid + 0.65f, 0.1f), 0.018f, 5); p.Tube(Surf.Get("timber", "#4A3426"), V(e * 0.72f, mid + 0.57f, 0.08f), V(e * 0.8f, mid + 0.8f, 0.05f), 0.01f, 4); }
            p.Tube(Pt("#E8772E", 0.4f), V(0, head + 0.23f, 0.25f), V(0, head + 0.21f, 0.5f), 0.03f, 8); for (int i = 0; i < 5; i++) n.Dome(coal, p.P((i - 2) * 0.05f, head + 0.13f + Mathf.Abs(i - 2) * 0.015f, 0.24f), 0.015f, 0.015f, 5, 2); for (int i = 0; i < 3; i++) n.Dome(coal, p.P(0, mid + 0.18f + i * 0.14f, 0.37f), 0.024f, 0.02f, 6, 2);
            var scarf = Sf("weave", PineDoors[seed % 6]); n.Cyl(scarf, p.P(0, head - 0.02f, 0), 0.25f, 0.1f, 16); p.Box(scarf, 0.14f, head - 0.2f, 0.3f, 0.12f, 0.42f, 0.03f, true); n.Cyl(coal, p.P(0, head + 0.43f, 0), 0.27f, 0.025f, 18); n.Cyl(coal, p.P(0, head + 0.45f, 0), 0.17f, 0.28f, 16); n.Ring(Pt("#B3202A", 0.4f), p.P(0, head + 0.46f, 0), 0.176f, 0.06f, 16);
        }

        /// An A-frame: all roof down to its deck, a wall of glass at the front.
        void AFrame(Vector3 front, float yaw, string wallHex)
        {
            const float W = 8, D = 9, H = 7.2f; var j = OpenPine(front, yaw, W, D, "A-frame"); var k = j.K; int seed = j.Seed; var wood = Surf.Get("timber", "#6B4830", 0.8f);
            var wall = new PineWall("board", seed % 2 == 0 ? "#8A5A36" : wallHex); var set = new PineTrimSet { Frame = wood, Sash = Pt("#2B2A28", 0.4f), Candle = false, Wreath = true };
            for (int i = 0; i < 2; i++)
            {
                var f = j.F[i]; var gaps = new List<PineGap>(); void Win(float a, float b, float y0, float y1) { var g = new PineGap(a, b, y0, y1); gaps.Add(g); PineWindow(k, j.Glass, j.Snow, j.Near, f, wall, g, set, seed + gaps.Count); }
                if (i == 0)
                {
                    var door = new PineGap(-0.55f, 0.55f, 0.02f, 2.15f); gaps.Add(door); PineDoor(k, j.Glass, j.Near, f, wall, door, set, PineDoors[seed % 6], false);
                    Win(-2.35f, -0.85f, 0.35f, 2.15f); Win(0.85f, 2.35f, 0.35f, 2.15f); Win(-1.45f, -0.08f, 2.75f, 4.1f); Win(0.08f, 1.45f, 2.75f, 4.1f); Win(-0.55f, 0.55f, 4.35f, 5.4f);
                }
                else { Win(-1.6f, -0.4f, 0.8f, 2.0f); Win(0.4f, 1.6f, 0.8f, 2.0f); Win(-0.6f, 0.6f, 3.0f, 4.4f); }
                PineWallOn(k, f, wall, -0.2f, 0.1f, H - 0.15f, gaps); f.Slab(k, wood, -1.7f, 1.7f, 2.4f, 2.6f, -0.08f, 0);
            }
            PineGable(k, j.Snow, j.Near, V(0, 0.1f, D / 2), 90, D, W, H, 0.12f, 0.75f, new PineRoof { Skin = Surf.Get("shingle", "#4A4E54"), Trim = wood, Deep = 0.34f, Bare = 1.6f, Tails = false }, seed);
            PineDeck(k, j.G, j.F[0], -W / 2 + 0.5f, W / 2 - 0.5f, 2.2f, 0, Surf.Get("planks", "#8A6A4C"));
            foreach (int e in new[] { -1, 1 }) PineRailing(k, j.Snow, j.Near, j.F[0], e < 0 ? -W / 2 + 0.5f : 1.1f, e < 0 ? -1.1f : W / 2 - 0.5f, 0, -2.1f, wood, wood, false, seed + e);
            float cx = seed % 2 == 0 ? 1.3f : -1.3f; k.Cyl(PineIron, V(cx, H * 0.55f, D * 0.6f), 0.14f, H * 0.62f, 12); k.Cyl(PineIron, V(cx, H * 1.17f, D * 0.6f), 0.24f, 0.16f, 12, true, 0.5f, 0.05f); PineSmokes.Add(j.G.TransformPoint(V(cx, H * 1.2f, D * 0.6f)));
            { var w0 = j.G.TransformPoint(V(0, 0, -5.4f)); pinePaths.Add(new Vector2(w0.x, w0.z)); k.Ground(Sf("slabs", "#9A948A"), Rect.MinMaxRect(-0.8f, -5.4f, 0.8f, -2.2f), -PorchTall + 0.02f); }
            j.Near.Add(n => { WoodPile(n, null, V(W / 2 - 1.3f, 0, -0.42f), 1.3f, 0.8f, 0.4f, seed); Rocker(n, V(-2.4f, 0, -1.2f), 170, PineDoors[(seed + 2) % 6]); for (int i = 0; i < 24; i++) foreach (int e in new[] { -1, 1 }) { float t = i / 24f; n.Dome(Shapes.Glow(Shapes.Hex("#FFE2A8")), V(e * W / 2 * (1 - t), 0.1f + H * t - 0.12f, -0.8f), 0.035f, 0.05f, 6, 2); } });
            foreach (int e in new[] { 1 }) Drift(j.Snow, j.F[e], -W / 2, W / 2, 0.6f, 1.2f, seed);
            ClosePine(j, 1);
        }

        // ---------- The fire house ----------

        void FireHouse(Vector3 front, float yaw, float w, float d, string name)
        {
            var j = OpenPine(front, yaw, w, d, name); var k = j.K; float half = w / 2; int seed = j.Seed; var F = j.F[0]; var brick = new PineWall("brick", "#9E3F30"); var trim = Surf.Get("concrete", "#E3DACA"); var red = Pt("#B3261E", 0.55f);
            var set = new PineTrimSet { Frame = trim, Sash = Pt("#F2EBDB", 0.4f), Candle = true, Wreath = true }; const float eave = 8.2f;
            var gaps = new List<PineGap>(); float bay = 4.2f; var doors = new List<PineGap>();
            foreach (var x in new[] { -half * 0.62f, 0f, half * 0.62f }) { var g = new PineGap(x - bay / 2, x + bay / 2, -0.1f, 4.1f); gaps.Add(g); doors.Add(g); }
            WindowRow(j, F, brick, set, gaps, -half + 0.8f, half - 0.8f, 7, 5.3f, 6.95f, 1.25f); PineWallOn(k, F, brick, -0.2f, eave + 1.1f, 0, gaps);
            for (int b = 0; b < 3; b++)
            {
                var g = doors[b]; bool open = b == 1;
                foreach (int e in new[] { -1, 1 }) F.Slab(k, trim, e < 0 ? g.X0 - 0.2f : g.X1, e < 0 ? g.X0 : g.X1 + 0.2f, -0.2f, 4.1f, -0.08f, 0.1f); for (int a = 0; a < 11; a++) { float t = (a - 5) / 5f; F.Lean(k, trim, g.X + t * 2.15f, 4.36f + (1 - t * t) * 0.32f, -0.08f, 0.46f, a == 5 ? 0.62f : 0.42f, 0.2f, -t * 17); }
                if (open)
                {
                    // The middle bay stands open on Engine 1.
                    var lit = Pt("#CFC8BA", 0.3f); k.Quad(lit, V(g.X0, -0.1f, 9), V(g.X0, 4.1f, 9), V(g.X1, 4.1f, 9), V(g.X1, -0.1f, 9), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(lit, V(g.X0, -0.1f, 0.2f), V(g.X0, 4.1f, 0.2f), V(g.X0, 4.1f, 9), V(g.X0, -0.1f, 9), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(lit, V(g.X1, -0.1f, 9), V(g.X1, 4.1f, 9), V(g.X1, 4.1f, 0.2f), V(g.X1, -0.1f, 0.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(lit, V(g.X0, 4.1f, 9), V(g.X0, 4.1f, 0.2f), V(g.X1, 4.1f, 0.2f), V(g.X1, 4.1f, 9), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    k.Ground(Sf("concrete", "#8E8A84"), Rect.MinMaxRect(g.X0, -0.1f, g.X1, 9), -0.14f); for (int i = 0; i < 2; i++) k.Box(Shapes.Glow(Shapes.Hex("#FFF0D0")), V(g.X, 4.05f, 2 + i * 3.4f), V(1.6f, 0.05f, 0.2f), 0, 0.5f, true, true); Engine(k, j.Glass, V(g.X, -0.13f, 1.0f), red);
                    continue;
                }
                for (int r = 0; r < 5; r++) { float y0 = -0.15f + r * 0.85f; if (r == 3) { for (int c = 0; c < 4; c++) { float x0 = g.X0 + c * bay / 4; F.Slab(k, red, x0, x0 + 0.1f, y0, y0 + 0.83f, 0.1f, 0.16f); F.Slab(k, red, x0 + bay / 4 - 0.1f, x0 + bay / 4, y0, y0 + 0.83f, 0.1f, 0.16f); } F.Slab(k, red, g.X0, g.X1, y0, y0 + 0.12f, 0.1f, 0.16f); F.Slab(k, red, g.X0, g.X1, y0 + 0.71f, y0 + 0.83f, 0.1f, 0.16f); k.Quad(LateRoom, V(g.X0, y0, 0.3f), V(g.X0, y0 + 0.85f, 0.3f), V(g.X1, y0 + 0.85f, 0.3f), V(g.X1, y0, 0.3f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); j.Glass.Quad(Pane, V(g.X0, y0, 0.13f), V(g.X0, y0 + 0.85f, 0.13f), V(g.X1, y0 + 0.85f, 0.13f), V(g.X1, y0, 0.13f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); continue; } F.Slab(k, red, g.X0, g.X1, y0, y0 + 0.82f, 0.1f, 0.16f); for (int c = 0; c < 4; c++) F.Slab(k, Pt("#9A1F18", 0.55f), g.X0 + c * bay / 4 + 0.14f, g.X0 + (c + 1) * bay / 4 - 0.14f, y0 + 0.14f, y0 + 0.68f, 0.08f, 0.11f); }
            }
            for (int i = 1; i < 4; i++) { var gs = new List<PineGap>(); var f = j.F[i]; WindowRow(j, f, brick, set, gs, -f.Half + 1, f.Half - 1, i == 1 ? 6 : 3, 5.3f, 6.95f, 1.15f); if (i != 1) WindowRow(j, f, brick, set, gs, -f.Half + 1, f.Half - 1, 3, 1.2f, 2.8f, 1.15f); PineWallOn(k, f, brick, -0.2f, eave + 0.6f, 0, gs); Drift(j.Snow, f, -f.Half, f.Half, 0.6f, 1.2f, seed + i); f.Slab(k, trim, -f.Half, f.Half, 4.7f, 4.9f, -0.08f, 0); SnowLine(j.Snow, f, -f.Half, f.Half, eave + 0.6f, 0, 0.25f, 0.2f, seed + i); f.Slab(k, brick.Main, -f.Half, f.Half, eave - 0.2f, eave + 0.6f, 0.01f, 0.25f); }
            F.Slab(k, trim, -half, half, 4.95f, 5.1f, -0.1f, 0); F.Slab(k, trim, -half - 0.1f, half + 0.1f, eave + 0.65f, eave + 0.85f, -0.25f, 0.3f); F.Slab(k, trim, -half - 0.15f, half + 0.15f, eave + 1.1f, eave + 1.25f, -0.35f, 0.35f); for (float x = -half + 0.2f; x < half; x += 0.5f) F.Slab(k, trim, x, x + 0.2f, eave + 0.85f, eave + 1.1f, -0.22f, 0); SnowLine(j.Snow, F, -half, half, eave + 1.25f, -0.34f, 0.34f, 0.25f, seed);
            k.Ground(Sf("gravel", "#6E6A64"), Rect.MinMaxRect(-half + 0.2f, 0.3f, half - 0.2f, d - 0.2f), eave); PineFlat(j.Snow, -half + 0.2f, half - 0.2f, eave, 0.3f, d - 0.2f, 0.34f, seed);
            // The hose tower with its bell.
            float tx = -half + 2.0f, tz = 3.0f, ty = eave + 5.4f; for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0); var f = new PineFace { O = V(tx, 0, tz) + q * V(0, 0, -1.6f), Q = q, Half = 1.6f }; var gp = new PineGap(-0.7f, 0.7f, ty - 2.1f, ty - 0.5f); PineWallOn(k, f, brick, eave - 0.2f, ty, 0, new List<PineGap> { gp }); f.Slab(k, trim, -0.85f, 0.85f, gp.Y1, gp.Y1 + 0.2f, -0.1f, 0.1f); f.Slab(k, trim, -0.85f, 0.85f, gp.Y0 - 0.12f, gp.Y0, -0.12f, 0.2f); f.Slab(k, trim, -1.75f, 1.75f, ty, ty + 0.2f, -0.2f, 0.2f); for (int l = 0; l < 7; l++) f.Tip(k, Surf.Get("timber", "#5A4030"), 0, gp.Y0 + 0.15f + l * 0.22f, 0.12f, 1.4f, 0.04f, 0.22f, -30); }
            PineGable(k, j.Snow, j.Near, V(tx, ty + 0.2f, tz), 0, 3.2f, 3.2f, 1.9f, 0.3f, 0.3f, new PineRoof { Skin = Surf.Get("shingle", "#4A4E54"), Trim = PineTrim, Bare = 0.2f, Tails = false }, seed); foreach (int e in new[] { -1, 1 }) { var f = new PineFace { O = V(tx + e * 1.6f, 0, tz), Q = Quaternion.Euler(0, e < 0 ? 90 : 270, 0), Half = 1.6f }; PineWallOn(k, f, brick, ty + 0.2f, ty + 0.2f, 1.9f, new List<PineGap>()); }
            j.Near.Add(n => { FlagOn(n, V(half - 1.2f, 6.0f, 0), true); foreach (int e in new[] { -1, 1 }) Lantern(n, V(e * (half * 0.31f), 3.0f, -0.1f), Quaternion.identity, 1.5f); Hydrant(n, V(half - 0.6f, -0.1f, -1.9f), 1); });
            j.B.Signs.Add(t => Letters(t, V(0, eave - 0.6f, -0.03f), "PINECREST FIRE DEPT.", Shapes.Hex("#FBF0D8"), 9.5f, 0.75f)); F.Slab(k, Surf.Get("concrete", "#7E2A20"), -5.0f, 5.0f, eave - 1.05f, eave - 0.15f, -0.02f, 0.1f); F.Slab(k, trim, -5.1f, 5.1f, eave - 0.15f, eave - 0.05f, -0.06f, 0.1f); F.Slab(k, trim, -5.1f, 5.1f, eave - 1.15f, eave - 1.05f, -0.06f, 0.1f);
            // The apron, cleared to the street.
            k.Ground(Sf("concrete", "#A5A098"), Rect.MinMaxRect(-half, -2.45f, half, 0.1f), -0.145f);
            ClosePine(j, eave);
        }

        /// Engine 1, nose to the street.
        static void Engine(Kit k, Kit glass, Vector3 at, Material red)
        {
            var steel = Nickel; var black = Pt("#17181A", 0.4f); var white = Pt("#F1EEE6", 0.5f);
            void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, at + V(x, y, z), V(sx, sy, sz), 0, 0.5f, true, true);
            B(red, 0, 1.25f, 1.1f, 2.4f, 1.3f, 2.2f); B(white, 0, 2.45f, 1.2f, 2.3f, 0.3f, 1.9f); B(red, 0, 1.45f, 4.6f, 2.4f, 1.7f, 4.6f); B(steel, 0, 0.55f, -0.15f, 2.5f, 0.35f, 0.4f); B(steel, 0, 1.15f, -0.02f, 1.3f, 0.6f, 0.06f); for (int i = 0; i < 5; i++) B(black, 0, 0.95f + i * 0.1f, -0.06f, 1.2f, 0.03f, 0.03f);
            foreach (int e in new[] { -1, 1 }) { B(white, e * 0.92f, 1.15f, -0.03f, 0.3f, 0.42f, 0.06f); k.Tube(Shapes.Glow(Shapes.Hex("#FFF6DC")), at + V(e * 0.92f, 1.24f, -0.07f), at + V(e * 0.92f, 1.24f, -0.08f), 0.11f, 14); B(red, e * 1.12f, 2.1f, 0.12f, 0.12f, 0.5f, 0.12f); foreach (var z in new[] { 1.0f, 5.4f }) { k.Tube(black, at + V(e * 0.85f, 0.5f, z), at + V(e * 1.2f, 0.5f, z), 0.5f, 20); k.Tube(steel, at + V(e * 1.2f, 0.5f, z), at + V(e * 1.22f, 0.5f, z), 0.28f, 16); } B(steel, e * 1.21f, 1.5f, 4.6f, 0.03f, 1.1f, 3.6f); B(white, e * 1.215f, 0.95f, 3.6f, 0.02f, 0.18f, 6.4f); }
            k.Quad(Pt("#23303A", 0.9f), at + V(-1.05f, 1.92f, 0.1f), at + V(-1.05f, 2.32f, 0.25f), at + V(1.05f, 2.32f, 0.25f), at + V(1.05f, 1.92f, 0.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); B(steel, 0, 2.68f, 0.9f, 1.8f, 0.12f, 0.35f); foreach (int e in new[] { -1, 1 }) k.Box(Shapes.Glow(Shapes.Hex(e < 0 ? "#FF3B30" : "#4A7BFF")), at + V(e * 0.55f, 2.8f, 0.9f), V(0.6f, 0.14f, 0.3f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) k.Tube(steel, at + V(e * 0.35f, 2.75f, 1.4f), at + V(e * 0.35f, 2.75f, 7), 0.045f, 6); for (float z = 1.7f; z < 6.9f; z += 0.38f) k.Tube(steel, at + V(-0.35f, 2.75f, z), at + V(0.35f, 2.75f, z), 0.028f, 5);
        }

        // ---------- The Timber Lodge and the ski lodge ----------

        /// A great hall under a tall gable full of glass, with long wings of rooms, balconies, dormers and
        /// stone chimneys, and a log canopy over the way in.
        void BigLodge(Vector3 front, float yaw, float w, float d, float h, string wallHex, string roofHex, string name, string signHex)
        {
            var j = OpenPine(front, yaw, w, d, name); var k = j.K; var snow = j.Snow; int seed = j.Seed; float half = w / 2, hall = Mathf.Min(w * 0.34f, 17), hh = hall / 2; j.Hall = hall; var F = j.F[0]; bool ski = d < 20;
            var stone = new PineWall("stone", "#857E74"); var log = new PineWall("log", "#8C5E3C"); var board = new PineWall("board", wallHex); var wood = Surf.Get("timber", "#6B4830", 0.7f); var peeled = Surf.Get("timber", "#9A6B42", 0.6f);
            var set = new PineTrimSet { Frame = wood, Sash = Pt("#2F4F3E", 0.4f), Boxes = true, Candle = true, Wreath = true, Shutter = null }; const float baseTop = 3.5f; int floors = ski ? 2 : 3; float eave = baseTop + (floors - 1) * 3.2f + 0.3f;
            PineDeck(k, j.G, F, -half, half, 3.4f, 0, Surf.Get("slabs", "#A39C90"));
            var roof = new PineRoof { Skin = Surf.Get("shingle", roofHex), Truss = true, Trim = wood, Deep = 0.42f, Bare = 0.7f }; float rise = d / 2 * 0.62f, hallEave = eave + 1.2f, hallRise = hh * 0.95f;
            // Wings: stone below, logs, boards at the top.
            for (int i = 0; i < 4; i++)
            {
                var f = j.F[i]; bool end = i >= 2; float r = end ? rise : 0;
                foreach (var (a, b) in i == 0 ? new[] { (-half, -hh), (hh, half) } : new[] { (-f.Half, f.Half) })
                {
                    float avoid = ski && i == 0 ? -9 : 999; int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 3.1f)); var g0 = new List<PineGap>(); WindowRow(j, f, stone, set, g0, a + 0.5f, b - 0.5f, n, 0.8f, 2.7f, 1.7f, avoid); PineWallOn(k, f, stone, -0.2f, baseTop, 0, g0, a, b);
                    f.Slab(k, wood, a, b, baseTop - 0.12f, baseTop + 0.16f, -0.26f, 0);
                    for (int fl = 1; fl < floors; fl++)
                    {
                        float y = baseTop + (fl - 1) * 3.2f; var wl = fl == 1 ? log : board; var g1 = new List<PineGap>(); WindowRow(j, f, wl, set, g1, a + 0.5f, b - 0.5f, n, y + (i == 0 && fl == 1 ? 0.25f : 0.85f), y + 2.4f, 1.35f);
                        bool last = fl == floors - 1; if (end && last) { var g = new PineGap(-1.0f, 1.0f, eave + 0.8f, eave + 2.6f); g1.Add(g); PineWindow(k, j.Glass, snow, j.Near, f, wl, g, set, seed + i); }
                        PineWallOn(k, f, wl, y, last ? eave : y + 3.2f, last ? r : 0, g1, a, b); f.Slab(k, wood, a, b, y + 3.1f, y + 3.32f, -0.24f, 0);
                    }
                    if (i == 0) PineBalcony(k, snow, j.Near, f, a + 0.5f, b - 0.5f, baseTop + 0.1f, 1.5f, wood, Surf.Get("timber", "#8A5F3E", 0.8f), seed);
                    if (i > 0) Drift(snow, f, a, b, 0.8f, 1.6f, seed + i);
                }
            }
            PineGable(k, snow, j.Near, V(0, eave, d / 2), 0, w, d, rise, 1.1f, 1.3f, roof, seed);
            for (float x = hh + 2.6f; x < half - 1.5f; x += 4.4f) foreach (int e in new[] { -1, 1 }) Dormer(j, board, set, roof, e * x, eave, rise, d, 2.2f, seed + (int)x * e);
            // The great hall, stepped out toward the drive.
            float o = 1.0f; var H = new PineFace { O = V(0, 0, -o), Half = hh }; var hg = new List<PineGap>(); var doors = new PineGap(-1.3f, 1.3f, 0.02f, 2.6f); hg.Add(doors); PineDoor(k, j.Glass, j.Near, H, stone, doors, set, "#7A2E22", true);
            foreach (int e in new[] { -1, 1 }) { var g = new PineGap(e < 0 ? -hh + 1.2f : 2.4f, e < 0 ? -2.4f : hh - 1.2f, 0.7f, 2.9f); hg.Add(g); PineWindow(k, j.Glass, snow, j.Near, H, stone, g, set, seed + e); }
            PineWallOn(k, H, stone, -0.2f, 4.0f, 0, hg); H.Slab(k, wood, -hh, hh, 3.9f, 4.2f, -0.2f, 0.1f);
            // Glass all the way up between log columns.
            var up = new List<PineGap>(); int cols = ski ? 3 : 5; float cw = (hall - 2.4f) / cols;
            for (int c = 0; c < cols; c++)
            {
                float a = -hh + 1.2f + c * cw + 0.2f, b = a + cw - 0.4f, m = (a + b) / 2, roofAt = hallEave + hallRise * (1 - (Mathf.Abs(m) + cw / 2) / hh) - 0.55f, y = 4.6f; int k0 = 0;
                while (y < roofAt - 0.8f && k0 < 4) { float y1 = Mathf.Min(y + 2.3f, roofAt); if (y1 - y < 0.8f) break; var g = new PineGap(a, b, y, y1); up.Add(g); PineWindow(k, j.Glass, snow, j.Near, H, board, g, new PineTrimSet { Frame = wood, Sash = set.Sash }, seed + c * 3 + k0 * 5); y = y1 + 0.45f; k0++; }
            }
            PineWallOn(k, H, board, 4.0f, hallEave, hallRise, up);
            for (int c = 0; c <= cols; c++) { float x = -hh + 1.2f + c * cw; k.Tube(peeled, H.P(x, 4.2f, -0.22f), H.P(x, hallEave + hallRise * (1 - Mathf.Abs(x) / hh) - 0.2f, -0.22f), 0.2f, 10); }
            foreach (int e in new[] { -1, 1 }) { var s = new PineFace { O = V(e * hh, 0, (d * 0.5f - o) / 2), Q = Quaternion.Euler(0, e < 0 ? 90 : 270, 0), Half = (d * 0.5f + o) / 2 }; PineWallOn(k, s, board, 4, hallEave, 0, new List<PineGap>()); PineWallOn(k, s, stone, -0.2f, 4, 0, new List<PineGap>()); k.Block(PineRubble, V(e * (hh - 0.5f), -0.2f, -o - 0.25f), V(1.3f, 5.2f, 0.9f)); snow.Heap(V(e * (hh - 0.5f), 5.0f, -o - 0.25f), 0.7f, 0.2f, 0.7f); }
            PineGable(k, snow, j.Near, V(0, hallEave, (d * 0.62f - o) / 2), 90, d * 0.62f + o, hall, hallRise, 0.9f, 1.4f, new PineRoof { Skin = roof.Skin, Truss = true, Trim = wood, Deep = 0.42f, Bare = 0.6f }, seed + 4);
            // The canopy: four log posts on stone feet carrying a gable, the name across it.
            float cz = -2.5f, cpw = Mathf.Min(hall * 0.62f, 8.5f), cy = 3.75f; foreach (int e in new[] { -1, 1 }) foreach (var z in new[] { cz - 0.6f, cz + 1.2f }) { k.Block(PineRubble, V(e * (cpw / 2 - 0.4f), 0, z), V(0.75f, 1.1f, 0.75f)); k.Tube(peeled, V(e * (cpw / 2 - 0.4f), 1.1f, z), V(e * (cpw / 2 - 0.4f), cy, z), 0.2f, 12); }
            foreach (var z in new[] { cz - 0.6f, cz + 1.2f }) k.Tube(peeled, V(-cpw / 2 - 0.3f, cy, z), V(cpw / 2 + 0.3f, cy, z), 0.22f, 12); PineGable(k, snow, j.Near, V(0, cy + 0.2f, cz + 0.5f), 90, 2.6f, cpw, cpw * 0.28f, 0.6f, 0.5f, new PineRoof { Skin = roof.Skin, Truss = false, Trim = wood, Deep = 0.32f, Bare = 0.4f }, seed + 9);
            var sb = Surf.Get("timber", signHex ?? "#2F4F3E", 0.7f); F.Slab(k, wood, -cpw / 2 + 0.2f, cpw / 2 - 0.2f, cy - 0.45f, cy + 0.45f, cz - 1.0f, cz - 0.88f); F.Slab(k, sb, -cpw / 2 + 0.3f, cpw / 2 - 0.3f, cy - 0.36f, cy + 0.36f, cz - 1.05f, cz - 0.95f); j.B.Signs.Add(t => Letters(t, V(0, cy, cz - 1.06f), name, Shapes.Hex("#FBF0D8"), cpw - 0.9f, 0.6f));
            j.Near.Add(n => { Antlers(n, V(0, cy + 0.95f, cz - 0.85f), 0.9f); Garland(n, V(-cpw / 2, cy - 0.5f, cz - 0.9f), V(cpw / 2, cy - 0.5f, cz - 0.9f), 3, 0.25f, seed); foreach (int e in new[] { -1, 1 }) { CarvedBear(n, V(e * (cpw / 2 + 1.0f), 0, -2.3f), 180, "#5A3E2B", 1.25f); foreach (var x in new[] { hh + 2.5f, half - 3 }) if (x < half - 1) Lantern(n, V(e * x, 2.9f, -0.25f), Quaternion.identity, 1.4f); } });
            // Chimneys big enough for the fires inside.
            foreach (int e in new[] { -1, 1 }) { float x = e * (hh + 0.9f), top = Mathf.Max(eave + rise, hallEave + hallRise) + 1.6f; PineChimney(k, snow, V(x, eave - 1, d * 0.42f), 2.0f, 1.5f, top, false); PineSmokes.Add(j.G.TransformPoint(V(x, top + 0.6f, d * 0.42f))); if (!ski) PineChimney(k, snow, V(e * (half + 0.6f), -0.3f, d * 0.5f), 1.4f, 2.2f, eave + rise + 1.4f, true); }
            ClosePine(j, eave);
        }
    }
}
