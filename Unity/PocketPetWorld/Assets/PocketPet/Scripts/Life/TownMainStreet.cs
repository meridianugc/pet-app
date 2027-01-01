using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Main Street, built by hand instead of from the building pack: every shop is its own
    /// building with a real storefront you can see into, upstairs windows with rooms behind them,
    /// cornices and roof clutter. Bean & Bloom and Fresh Basket are open all the way through: you
    /// walk in off the sidewalk with no door screen. Interiors live in TownMainShops.cs, the
    /// street itself (gutters, drains, wires, people) in TownMainLife.cs.
    public partial class Town
    {
        /// Rooms you can walk into straight from the street: footprint and ceiling height.
        public static readonly List<(Rect area, float ceiling)> Rooms = new List<(Rect, float)>();

        public static bool RoomAt(Vector3 p, out Rect area, out float ceiling)
        {
            if (Rooftops.On != null && p.y > 3) { area = default; ceiling = 0; return false; }      // on the roof over it
            foreach (var (a, c) in Rooms) if (a.Contains(new Vector2(p.x, p.z))) { area = a; ceiling = c; return true; }
            area = default; ceiling = 0;
            return false;
        }

        const float MainN = -55.5f, MainS = -68.5f, MainDeep = 10f, MainCeil = 3.5f;

        class MainShop
        {
            public float X, X0, X1; public bool North;
            public string Name, Color, Kind;      // Kind picks the room behind the glass
            public string Wall = "brick", WallHex = "#8C4A38", Trim = "#E6DFD0", Frame = "#26312C", Awning;
            public int Floors = 2, Windows = 4;
            public bool Ajar;                     // the doors stand open and you can walk into the window room (ShopFloor.cs)
            public bool Open, OwnDoor;            // Open: walk in. OwnDoor: the door is made elsewhere (workplaces)
            public float Front => North ? MainN : MainS;
        }

        static readonly MainShop[] MainShops =
        {
            // North side, west to east.
            new MainShop { North = true, X = -35, X0 = -40.3f, X1 = -29.5f, Name = "Bean & Bloom", Color = "#2F4A3C", Kind = "cafe", WallHex = "#8F4B39", Frame = "#22352C", Awning = "#2F5A45", Open = true },
            new MainShop { North = true, X = -24, X0 = -29.5f, X1 = -18.5f, Name = "Fresh Basket", Color = "#2E6B41", Kind = "grocery", Wall = "stucco", WallHex = "#DCCFB4", Trim = "#F3EDDF", Frame = "#2B4A36", Awning = "#3E8A55", Floors = 1, Windows = 5, Open = true },
            new MainShop { North = true, X = -13, X0 = -18.5f, X1 = -7.6f, Name = "Nest & Nook", Color = "#5E7A5A", Kind = "decor", WallHex = "#B0826A", Trim = "#F0E8DA", Frame = "#2F3B2E", Awning = "#7FA574", Floors = 3 },
            new MainShop { North = true, X = -2, X0 = -7.6f, X1 = 3.6f, Name = "Main St Books", Color = "#1B4252", Kind = "books", WallHex = "#6E3A2E", Trim = "#CDBFA5", Frame = "#1B3E4C" },
            new MainShop { North = true, X = 20, X0 = 14.5f, X1 = 25.5f, Name = "Glow Salon", Color = "#C9557F", Kind = "salon", Wall = "ashlar", WallHex = "#CFC6B4", Trim = "#EFE9DC", Frame = "#33292D", Awning = "#E0A0B6", Windows = 3 },
            new MainShop { North = true, X = 31, X0 = 25.5f, X1 = 34.2f, Name = "Army Recruiting", Color = "#4A5636", Kind = "desk", WallHex = "#A4553F", Frame = "#2D3226", Windows = 3, OwnDoor = true },
            new MainShop { North = true, X = 78, X0 = 72.6f, X1 = 83.5f, Name = "Hearth Kitchen", Color = "#A83A26", Kind = "diner", WallHex = "#7C4436", Frame = "#3A2620", Awning = "#A83A26", OwnDoor = true },
            new MainShop { North = true, X = 89, X0 = 83.5f, X1 = 94.5f, Name = "Wrench & Co.", Color = "#2F3C52", Kind = "parts", Wall = "corrugated", WallHex = "#93A0AB", Trim = "#3B4A63", Frame = "#2F3C52", Floors = 1, OwnDoor = true },
            new MainShop { North = true, X = 100, X0 = 94.5f, X1 = 105.4f, Name = "Bloom Florist", Color = "#3E7F52", Kind = "flowers", WallHex = "#C2A183", Trim = "#F4EEE2", Frame = "#EFE8DA", Awning = "#5BAA6E" },
            // South side.
            new MainShop { X = -35, X0 = -40.3f, X1 = -29.5f, Name = "Maple Police", Color = "#1F4FA8", Kind = "desk", Wall = "ashlar", WallHex = "#B9B4A8", Trim = "#E3DED2", Frame = "#1D2B45", OwnDoor = true },
            new MainShop { X = -24, X0 = -29.5f, X1 = -18.5f, Name = "Maple Clinic", Color = "#2B8A83", Kind = "clinic", Wall = "stucco", WallHex = "#E4E0D6", Trim = "#FFFFFF", Frame = "#3A4A4E", OwnDoor = true, Windows = 5 },
            new MainShop { X = -13, X0 = -18.5f, X1 = -7.5f, Name = "Corner Deli", Color = "#8F3524", Kind = "deli", WallHex = "#93503C", Frame = "#3B1D17", Awning = "#B5432E", Floors = 3 },
            new MainShop { X = -2, X0 = -7.5f, X1 = 3.4f, Name = "Slice Pizza", Color = "#B3261E", Kind = "diner", WallHex = "#5E3227", Trim = "#D9CBB0", Frame = "#28160F", Awning = "#C6362B" },
            new MainShop { X = 9, X0 = 3.4f, X1 = 13.2f, Name = "Hearth Bakery", Color = "#8A5A2E", Kind = "bakery", Wall = "siding", WallHex = "#E8D9BC", Trim = "#FBF6EA", Frame = "#7A4E2A", Awning = "#C98F5E", Windows = 3 },
            new MainShop { X = 20, X0 = 15.6f, X1 = 25.5f, Name = "Tidy Laundry", Color = "#2F5BA3", Kind = "laundry", WallHex = "#9B6A55", Frame = "#26395C", Windows = 3 },
            new MainShop { X = 31, X0 = 25.5f, X1 = 34.2f, Name = "Spark Lab", Color = "#C4761A", Kind = "tech", Wall = "concrete", WallHex = "#8E8C88", Trim = "#3A3D42", Frame = "#1E2024", Windows = 3 },
            new MainShop { X = 51, X0 = 45.8f, X1 = 56.5f, Name = "Maple Community College", Color = "#6A2F4E", Kind = "books", WallHex = "#8A3F33", Trim = "#EDE4D2", Frame = "#3A1C2B", Floors = 3, Windows = 5, OwnDoor = true },
            new MainShop { X = 62, X0 = 56.5f, X1 = 67.5f, Name = "Willow Pharmacy", Color = "#237F53", Kind = "pharmacy", Wall = "stucco", WallHex = "#D8DCCF", Trim = "#FFFFFF", Frame = "#23513B", OwnDoor = true },
            new MainShop { X = 73, X0 = 67.5f, X1 = 78.5f, Name = "Second Spin Records", Color = "#33244F", Kind = "books", WallHex = "#7A4A3C", Trim = "#CFC2A8", Frame = "#20182F", Awning = "#4C3A73" },
            new MainShop { X = 84, X0 = 78.5f, X1 = 89.5f, Name = "Maple Outfitters", Color = "#9A4A20", Kind = "clothes", Wall = "boards", WallHex = "#6F5038", Trim = "#C9B18C", Frame = "#2E2118", Floors = 1, OwnDoor = true },
            new MainShop { X = 95, X0 = 89.5f, X1 = 100.5f, Name = "Thread & Hem", Color = "#365A6E", Kind = "clothes", WallHex = "#B08468", Trim = "#F0E8DA", Frame = "#23404F", Awning = "#5F8CA3" },
        };

        class MainRoom { public GameObject Go; public Vector3 At; public readonly List<Light> Lamps = new List<Light>(); public float Far = 48; public System.Func<IEnumerator> Make; public IEnumerator Making; }
        readonly List<MainRoom> mainRooms = new List<MainRoom>();

        static Material pane, lateRoom;
        /// See-through window glass that still mirrors the sky.
        static Material Pane
        {
            get
            {
                if (pane != null) return pane;
                var t = Resources.Load<Material>("PocketPet/Pane") ?? Resources.Load<Material>("PocketPet/Water");
                if (t == null) return pane = Shapes.Mat(Shapes.Hex("#9FC3D6"), 0.95f);
                pane = new Material(t) { name = "Shop glass" };
                Shapes.SetColor(pane, new Color(0.62f, 0.70f, 0.72f, 0.13f));
                pane.SetFloat("_Smoothness", 0.97f);
                return pane;
            }
        }

        /// Upstairs rooms with someone home: dark by day, warm at night.
        static Material LateRoom
        {
            get
            {
                if (lateRoom == null) { lateRoom = new Material(Shapes.Glow(Color.white)) { name = "Late room" }; Shapes.SetColor(lateRoom, Shapes.Hex("#26282C")); }
                return lateRoom;
            }
        }

        /// 0 day, 1 night.
public void MainNight(float dark)
        {
            Shapes.SetColor(LateRoom, Color.Lerp(Shapes.Hex("#2A2C30"), Shapes.Hex("#E2A65C"), Mathf.Clamp01(dark)));
            Shader.SetGlobalFloat("_CityNight", Mathf.Clamp01(dark));
        }

        static Material Sf(string set, string hex, float zoom = 1) => Surf.Get(set, hex, zoom);
        static Material Pt(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine);

        /// A box between two corners whose pattern follows its place on the wall, so bricks line up
        /// from piece to piece.
        static void Slab(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = false)
        {
            if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
            Vector2 U(float a, float b) => new Vector2(a, b) * 0.5f;
            k.Quad(m, V(x0, y0, z0), V(x0, y1, z0), V(x1, y1, z0), V(x1, y0, z0), U(x0, y0), U(x0, y1), U(x1, y1), U(x1, y0));
            k.Quad(m, V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), V(x0, y0, z1), U(-x1, y0), U(-x1, y1), U(-x0, y1), U(-x0, y0));
            k.Quad(m, V(x0, y0, z1), V(x0, y1, z1), V(x0, y1, z0), V(x0, y0, z0), U(-z1, y0), U(-z1, y1), U(-z0, y1), U(-z0, y0));
            k.Quad(m, V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), V(x1, y0, z1), U(z0, y0), U(z0, y1), U(z1, y1), U(z1, y0));
            k.Quad(m, V(x0, y1, z0), V(x0, y1, z1), V(x1, y1, z1), V(x1, y1, z0), U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0));
            if (under) k.Quad(m, V(x0, y0, z1), V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), U(x0, z1), U(x0, z0), U(x1, z0), U(x1, z1));
        }

        /// Painted letters on the front of a shop (local -z faces the street).
        static UnityEngine.UI.Text Letters(Transform g, Vector3 at, string text, Color color, float w, float h, float yaw = 0)
        {
            var go = new GameObject("Letters", typeof(RectTransform));
            go.transform.SetParent(g, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(w * 200, h * 200);
            rt.localScale = Vector3.one * 0.005f;
            rt.localPosition = at; rt.localRotation = Quaternion.Euler(0, yaw, 0);
            // Kilometers from the middle of the world places are a few millimeters rough, and letters sink into the board behind them.
            if (I != null && I.parcel != null || g.position.z < -5000) rt.localPosition += rt.localRotation * Vector3.back * 0.03f;
            var l = Ui.Label("Text", rt, text, Mathf.RoundToInt(h * 160), color, true);
            Ui.Stretch(l.rectTransform, 0, 0, 0, 0);
            l.alignment = TextAnchor.MiddleCenter;
            Ui.Paint(l, text, w * 200, h * 200, h * 160);
            return l;
        }

        void MainStreet()
        {
            Rooms.Clear();
            int seed = 0;
            foreach (var s in MainShops) BuildMainShop(s, seed++);
            MainStreetThings();
            Pins.Add((new Vector2(-24, -50.5f), Shapes.Hex("#C98F5E"), "Fresh Basket"));
        }

        void BuildMainShop(MainShop s, int seed)
        {
            var g = new GameObject(s.Name).transform;
            g.SetParent(root, false);
            float mid = (s.X0 + s.X1) / 2, half = (s.X1 - s.X0) / 2;
            g.position = V(mid, 0, s.Front);
            g.rotation = Quaternion.Euler(0, s.North ? 0 : 180, 0);
            float door = (s.X - mid) * (s.North ? 1 : -1);
            float top = 4.35f + (s.Floors - 1) * 3.4f + (s.Floors == 1 ? 1.1f : 0.3f);
            var foot = s.North ? new Rect(s.X0, s.Front, s.X1 - s.X0, MainDeep) : new Rect(s.X0, s.Front - MainDeep, s.X1 - s.X0, MainDeep);
            Map.Add((foot, MapBlock, 3));
            Roofs.Add((foot, top));

            var wall = Sf(s.Wall, s.WallHex, s.Wall == "brick" ? 1.6f : 1);
            var trim = Sf("concrete", s.Trim);
            var frame = Pt(s.Frame, 0.55f);
            var brass = Surf.Get("brushed", "#B8925A") ?? Pt("#B8925A", 0.8f);
            var iron = Pt("#25272B", 0.5f);
            var k = new Kit { Chart = true }; var glass = new Kit();
            const float t = 0.25f;

            // Side and back walls, one piece from sidewalk to roof.
            Slab(k, wall, -half, -half + t, 0, top, 0, MainDeep);
            Slab(k, wall, half - t, half, 0, top, 0, MainDeep);
            Slab(k, wall, -half + t, half - t, 0, top, MainDeep - t, MainDeep);
            // Back door, meter and downpipe on the alley side.
            k.Box(Pt("#4B4F55", 0.4f), V(half - 2, 1.05f, MainDeep + 0.03f), V(1.0f, 2.1f, 0.08f));
            k.Box(Pt("#8D9298", 0.6f), V(half - 3.2f, 1.5f, MainDeep + 0.08f), V(0.35f, 0.5f, 0.16f));
            k.Tube(Pt("#6F757C", 0.6f), V(-half + 0.5f, 0.1f, MainDeep + 0.09f), V(-half + 0.5f, top - 0.2f, MainDeep + 0.09f), 0.055f, 8, false);

            // Ground floor: stone feet and brick piers at the ends, the storefront between them.
            const float pier = 0.42f;
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? -half : half - pier;
                Slab(k, wall, a, a + pier, 0.45f, 3.2f, 0, t);
                Slab(k, trim, a - 0.02f, a + pier + 0.02f, 0, 0.45f, -0.05f, t);
                Slab(k, trim, a - 0.02f, a + pier + 0.02f, 3.0f, 3.2f, -0.05f, t);
            }
            StoreFront(s, k, glass, frame, brass, -half + pier, half - pier, door, seed, g);

            // Sign band with its own little cornice, painted like the storefront.
            var band = Pt(s.Color, 0.45f);
            Slab(k, band, -half + 0.02f, half - 0.02f, 3.2f, 4.0f, -0.06f, t, true);
            Slab(k, frame, -half, half, 3.2f, 3.27f, -0.1f, t, true);
            Slab(k, trim, -half - 0.02f, half + 0.02f, 4.0f, 4.1f, -0.12f, t, true);
            Slab(k, trim, -half - 0.03f, half + 0.03f, 4.1f, 4.2f, -0.24f, t, true);
            Letters(g, V(0, 3.61f, -0.075f), s.Name, Shapes.Hex("#FBF3E0"), Mathf.Min(half * 1.7f, 7.6f), 0.56f);
            // Gooseneck lamps over the sign.
            for (int i = -1; i <= 1; i++)
            {
                float x = i * half * 0.55f;
                k.Tube(iron, V(x, 4.02f, -0.1f), V(x, 4.34f, -0.42f), 0.016f, 6, false);
                k.Tube(iron, V(x, 4.34f, -0.42f), V(x, 4.16f, -0.58f), 0.016f, 6, false);
                k.Tube(iron, V(x, 4.17f, -0.57f), V(x, 4.05f, -0.62f), 0.05f, 10, false, 0.13f);
                k.Disc(Shapes.Glow(Shapes.Hex("#FFE3B0")), V(x, 4.07f, -0.61f), 0.05f, 8);
            }
            // The hanging sign you read from down the sidewalk.
            float bx = -half + 0.7f;
            k.Tube(iron, V(bx, 3.05f, 0), V(bx, 3.05f, -0.95f), 0.018f, 6);
            k.Tube(iron, V(bx, 2.75f, 0), V(bx, 3.05f, -0.6f), 0.012f, 6, false);
            k.Box(band, V(bx, 2.68f, -0.55f), V(0.06f, 0.58f, 0.72f));
            k.Box(brass, V(bx, 2.98f, -0.55f), V(0.08f, 0.03f, 0.76f));
            k.Box(brass, V(bx, 2.38f, -0.55f), V(0.08f, 0.03f, 0.76f));
            foreach (int e in new[] { -1, 1 }) Letters(g, V(bx + e * 0.035f, 2.68f, -0.55f), s.Name, Shapes.Hex("#FBF3E0"), 0.66f, 0.5f, e > 0 ? -90 : 90);

            // Upstairs.
            for (int f = 0; f < s.Floors - 1; f++) Upstairs(s, k, glass, wall, trim, half, 4.2f + f * 3.4f, 4.2f + (f + 1) * 3.4f, seed * 7 + f * 3);
            float y0 = 4.2f + (s.Floors - 1) * 3.4f;
            Slab(k, wall, -half, half, y0, top, 0, t);
            // The big cornice: a run of small blocks under stepped stone.
            Slab(k, trim, -half - 0.02f, half + 0.02f, top - 0.5f, top - 0.42f, -0.06f, 0);
            if (s.Wall != "corrugated")
                for (float x = -half + 0.2f; x < half - 0.1f; x += 0.42f) Slab(k, trim, x, x + 0.18f, top - 0.42f, top - 0.24f, -0.16f, 0, true);
            Slab(k, trim, -half - 0.04f, half + 0.04f, top - 0.24f, top - 0.12f, -0.26f, 0.02f, true);
            Slab(k, trim, -half - 0.05f, half + 0.05f, top - 0.12f, top, -0.34f, 0.04f, true);
            // Roof, parapet and what sits on a roof. (The nest on the last shop needs it clear.)
            Slab(k, Sf("gravel", "#8B867C"), -half + t, half - t, top - 0.2f, top, t, MainDeep - t);
            bool nest = s.North && s.X == 100;
            float para = nest ? 0.12f : 0.5f;
            Slab(k, wall, -half, half, top, top + para, 0.02f, t);
            foreach (int e in new[] { -1, 1 }) Slab(k, wall, e < 0 ? -half : half - t, e < 0 ? -half + t : half, top, top + para * 0.8f, t, MainDeep);
            Slab(k, trim, -half - 0.03f, half + 0.03f, top + para, top + para + 0.08f, -0.03f, t + 0.05f, true);
            if (!nest) RoofThings(k, half, top, seed);
            BackLadder(k, g, half, top, nest, para, seed);

            k.Build(g, "Building", true, true);
            // The room behind the glass.
            var room = new MainRoom { At = g.position + (s.North ? Vector3.forward : Vector3.back) * 3, Far = s.Open ? 70 : 48 };
            var inside = new GameObject("Inside").transform;
            inside.SetParent(g, false);
            float deep = s.Open ? MainDeep - t : 4.4f;
            room.Go = inside.gameObject;
            // Fitted out the first time you come near, so starting the game stays quick.
            IEnumerator Fit()
            {
                var ik = new Kit { Chart = true }; var cases = new Kit();
                FitOut(s, ik, cases, inside, room, half - t, deep, door, seed);
                yield return null;
                foreach (var steps in new[] { ik.BuildSteps(inside, "Room", s.Open, true), cases.BuildSteps(inside, "Cases", false, true) })
                    while (steps.MoveNext()) yield return null;
            }
            room.Make = Fit;
            if (s.Open) { var steps = Fit(); while (steps.MoveNext()) { } room.Make = null; }
            mainRooms.Add(room);
            glass.Build(g, "Glass", false, true);

            if (!s.Open) { Solids.Add(new Rect(foot.x + 0.02f, foot.y + 0.05f, foot.width - 0.04f, foot.height - 0.1f)); return; }
            // Open shops: only the walls are solid, with a way in.
            Rooms.Add((s.North ? Rect.MinMaxRect(s.X0 + t, s.Front, s.X1 - t, s.Front + MainDeep - t) : Rect.MinMaxRect(s.X0 + t, s.Front - MainDeep + t, s.X1 - t, s.Front), MainCeil));
            CarOnly.Add(foot);   // cars stay out, and so does the camera while you're on the sidewalk
            MainSolid(g, -half, half, MainDeep - t, MainDeep);
            MainSolid(g, -half, -half + t, 0, MainDeep);
            MainSolid(g, half - t, half, 0, MainDeep);
            MainSolid(g, -half, door - 0.95f, 0, 0.2f);
            MainSolid(g, door + 0.95f, half, 0, 0.2f);
            // The window ledges.
            MainSolid(g, -half, door - 1.12f, 0, 0.8f);
            MainSolid(g, door + 1.12f, half, 0, 0.8f);
        }

        /// Something solid inside a shop, given in the shop's own meters.
        void MainSolid(Transform g, float x0, float x1, float z0, float z1)
        {
            var a = g.TransformPoint(V(x0, 0, z0)); var b = g.TransformPoint(V(x1, 0, z1));
            Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
        }

        /// Paneled base, big panes, a row of small panes above, the door, and the awning.
        /// A pane of shop window, in the shop's own meters. Kept as numbers only, so bullets know where glass is.
        public struct Window { public Transform Shop; public float X0, X1, Y0, Y1, Z; }
        public readonly List<Window> Windows = new List<Window>();

        void StoreFront(MainShop s, Kit k, Kit glass, Material frame, Material brass, float x0, float x1, float door, int seed, Transform signs)
        {
            const float sill = 0.55f, head = 2.5f, high = 3.2f, dw = 1.12f;
            var inner = Pt(s.Frame, 0.3f);
            foreach (int side in new[] { -1, 1 })
            {
                float a = side < 0 ? x0 : door + dw, b = side < 0 ? door - dw : x1;
                if (b - a < 0.3f) continue;
                // Base with raised panels.
                Slab(k, frame, a, b, 0, sill, 0.02f, 0.16f);
                Slab(k, Sf("slabs", "#6B6660"), a, b, 0, 0.12f, -0.02f, 0.16f);
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.5f));
                float step = (b - a) / n;
                for (int i = 0; i < n; i++)
                {
                    float pa = a + i * step + 0.12f, pb = a + (i + 1) * step - 0.12f;
                    Slab(k, inner, pa, pb, 0.18f, sill - 0.07f, -0.005f, 0.02f, true);
                }
                Slab(k, frame, a, b, sill, sill + 0.06f, -0.06f, 0.18f, true);
                // Uprights and bars.
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Clamp(a + i * step, a + 0.03f, b - 0.03f);
                    Slab(k, frame, x - 0.03f, x + 0.03f, sill, high, 0.02f, 0.12f);
                }
                Slab(k, frame, a, b, head, head + 0.08f, 0.0f, 0.14f, true);
                for (float x = a + 0.42f; x < b - 0.2f; x += 0.42f) Slab(k, frame, x - 0.012f, x + 0.012f, head + 0.08f, high, 0.04f, 0.1f);
                Slab(glass, Pane, a, b, sill + 0.06f, high, 0.07f, 0.078f);
                Windows.Add(new Window { Shop = signs, X0 = a, X1 = b, Y0 = sill + 0.06f, Y1 = high, Z = 0.07f });
                // The window ledge things stand on.
                Slab(k, Sf("timber", "#9A7650"), a, b, sill - 0.05f, sill, 0.16f, 0.85f, true);
                Slab(k, inner, a, b, 0, sill - 0.05f, 0.8f, 0.85f);
            }
            // Over the door.
            Slab(k, frame, door - dw, door + dw, head, head + 0.08f, 0, 0.14f, true);
            Slab(glass, Pane, door - dw, door + dw, head + 0.08f, high, 0.07f, 0.078f);
            Windows.Add(new Window { Shop = signs, X0 = door - dw, X1 = door + dw, Y0 = s.Open || s.Ajar ? head + 0.08f : 0.35f, Y1 = high, Z = 0.09f });
            Slab(k, Sf("slabs", "#8B857B"), door - dw, door + dw, 0, 0.045f, -0.12f, 0.3f);
            if (!s.OwnDoor)
            {
                Slab(k, frame, door - dw, door - dw + 0.14f, 0, head, 0, 0.14f);
                Slab(k, frame, door + dw - 0.14f, door + dw, 0, head, 0, 0.14f);
                foreach (int e in new[] { -1, 1 })
                {
                    // Each leaf hangs from its jamb: shut, or folded back into the shop when it's open.
                    float w = dw - 0.15f;
                    var hinge = V(door + e * (dw - 0.14f), 0, 0.1f);
                    var turn = Quaternion.Euler(0, s.Open || s.Ajar ? e * 84 : 0, 0);
                    void Leaf(Material m, float cx, float cy, float sx, float sy, float sz, float dz = 0)
                        => k.Box(m, hinge + turn * V(-e * cx, cy, dz), V(sx, sy, sz), turn, Vector2.one * 0.5f, true, true);
                    Leaf(frame, 0.05f, head / 2, 0.1f, head - 0.02f, 0.05f);
                    Leaf(frame, w - 0.05f, head / 2, 0.1f, head - 0.02f, 0.05f);
                    Leaf(frame, w / 2, 0.16f, w - 0.2f, 0.3f, 0.05f);
                    Leaf(frame, w / 2, head - 0.07f, w - 0.2f, 0.12f, 0.05f);
                    Leaf(brass, w / 2, 0.16f, w - 0.24f, 0.2f, 0.056f);
                    Leaf(brass, w - 0.12f, 1.1f, 0.03f, 0.5f, 0.03f, -0.07f);
                    glass.Box(Pane, hinge + turn * V(-e * w / 2, 1.35f, 0), V(w - 0.2f, 2.1f, 0.008f), turn, Vector2.one * 0.5f);
                }
                k.Box(Sf("weave", "#4A443D"), V(door, 0.045f, -0.62f), V(1.7f, 0.02f, 0.8f));
            }
            // Open sign and a couple of posters stuck to the glass.
            float ox = door + dw + 0.55f;
            k.Box(Shapes.Glow(Shapes.Hex("#FF4B3E")), V(ox, 2.2f, 0.12f), V(0.62f, 0.02f, 0.02f));
            k.Box(Shapes.Glow(Shapes.Hex("#FF4B3E")), V(ox, 1.92f, 0.12f), V(0.62f, 0.02f, 0.02f));
            Letters(signs, V(ox, 2.06f, 0.115f), "OPEN", Shapes.Hex("#FF8A6B"), 0.6f, 0.24f);
            string[] paper = { "#F0E3C0", "#D8553C", "#2F6F8F", "#F2C14E", "#E9E4DA", "#4F8A5B" };
            for (int i = 0; i < 2; i++)
            {
                float px = door - dw - 0.45f - i * 0.5f, py = 1.0f + ((seed + i) % 3) * 0.12f;
                k.Box(Pt(paper[(seed + i * 2) % 6], 0.1f), V(px, py, 0.062f), V(0.34f, 0.46f, 0.004f));
                k.Box(Pt(paper[(seed + i * 2 + 3) % 6], 0.1f), V(px, py + 0.09f, 0.058f), V(0.26f, 0.18f, 0.004f));
                for (int l = 0; l < 3; l++) k.Box(Pt("#3A3632", 0.1f), V(px, py - 0.06f - l * 0.05f, 0.058f), V(0.24f - l * 0.04f, 0.018f, 0.004f));
            }
            if (s.Awning != null) StripedAwning(k, x0 - 0.1f, x1 + 0.1f, 3.16f, 2.62f, 1.15f, Sf("weave", s.Awning), Sf("weave", "#F1EADB"));
        }

        /// A canvas awning in stripes, with a scalloped edge and its iron arms.
        static void StripedAwning(Kit k, float x0, float x1, float yTop, float yLow, float reach, Material a, Material b)
        {
            int n = Mathf.RoundToInt((x1 - x0) / 0.36f);
            float w = (x1 - x0) / n;
            for (int i = 0; i < n; i++)
            {
                var m = i % 2 == 0 ? a : b;
                float l = x0 + i * w, r = l + w;
                k.Face(m, V(l, yLow, -reach), V(l, yTop, -0.08f), V(r, yTop, -0.08f), V(r, yLow, -reach), Vector2.one * 0.5f);
                k.Face(m, V(r, yLow - 0.01f, -reach), V(r, yTop - 0.01f, -0.08f), V(l, yTop - 0.01f, -0.08f), V(l, yLow - 0.01f, -reach), Vector2.one * 0.5f);
                // The hanging edge, cut round.
                float mid = (l + r) / 2, y1 = yLow - 0.16f, y2 = yLow - 0.23f;
                foreach (var (p, q, py, qy) in new[] { (l, l + w * 0.25f, y1, y2 + 0.015f), (l + w * 0.25f, mid, y2 + 0.015f, y2), (mid, r - w * 0.25f, y2, y2 + 0.015f), (r - w * 0.25f, r, y2 + 0.015f, y1) })
                {
                    k.Quad(m, V(p, py, -reach), V(p, yLow, -reach), V(q, yLow, -reach), V(q, qy, -reach), new Vector2(p, py) / 2, new Vector2(p, yLow) / 2, new Vector2(q, yLow) / 2, new Vector2(q, qy) / 2);
                    k.Quad(m, V(q, qy, -reach + 0.004f), V(q, yLow, -reach + 0.004f), V(p, yLow, -reach + 0.004f), V(p, py, -reach + 0.004f), new Vector2(q, qy) / 2, new Vector2(q, yLow) / 2, new Vector2(p, yLow) / 2, new Vector2(p, py) / 2);
                }
            }
            var iron = Pt("#2B2D31", 0.5f);
            foreach (var x in new[] { x0 + 0.05f, (x0 + x1) / 2, x1 - 0.05f })
            {
                k.Tube(iron, V(x, yLow - 0.02f, -reach + 0.02f), V(x, yLow - 0.02f, -0.05f), 0.014f, 6, false);
                k.Tube(iron, V(x, yLow - 0.02f, -reach + 0.02f), V(x, yTop - 0.05f, -0.06f), 0.014f, 6, false);
            }
            k.Tube(iron, V(x0, yLow - 0.01f, -reach + 0.02f), V(x1, yLow - 0.01f, -reach + 0.02f), 0.016f, 6, false);
        }

        /// One floor of windows: set into the wall, with stone sills, sashes, curtains and a room behind.
        void Upstairs(MainShop s, Kit k, Kit glass, Material wall, Material trim, float half, float y0, float y1, int seed)
        {
            const float t = 0.25f, ww = 1.12f;
            float sill = y0 + 0.75f, head = y0 + 2.65f;
            int n = s.Windows;
            float pitch = half * 2 / n;
            var sash = Pt(s.Trim, 0.45f);
            var dark = Shapes.Glow(Shapes.Hex("#26282C"));
            string[] cloth = { "#E9E2D2", "#C9B79C", "#A9B8BE", "#D8C0B0" };
            Slab(k, wall, -half, half, y0, sill, 0, t);
            Slab(k, wall, -half, half, head, y1, 0, t);
            for (int i = 0; i <= n; i++)
            {
                float a = i == 0 ? -half : -half + (i - 0.5f) * pitch + ww / 2;
                float b = i == n ? half : -half + (i + 0.5f) * pitch - ww / 2;
                Slab(k, wall, a, b, sill, head, 0, t);
            }
            for (int i = 0; i < n; i++)
            {
                float x = -half + (i + 0.5f) * pitch, l = x - ww / 2, r = x + ww / 2;
                int h = (seed * 13 + i * 7) % 11;
                // Stone: a sill that sheds water, a lintel with a keystone.
                Slab(k, trim, l - 0.1f, r + 0.1f, sill - 0.12f, sill, -0.11f, 0.2f, true);
                Slab(k, trim, l - 0.12f, r + 0.12f, head, head + 0.24f, -0.045f, 0.1f, true);
                Slab(k, trim, x - 0.11f, x + 0.11f, head - 0.03f, head + 0.32f, -0.08f, 0.1f, true);
                // The room: its back wall, side by side curtains or a blind.
                k.Quad(h % 5 < 2 ? LateRoom : dark, V(l - 0.2f, sill - 0.1f, 1.0f), V(l - 0.2f, head + 0.1f, 1.0f), V(r + 0.2f, head + 0.1f, 1.0f), V(r + 0.2f, sill - 0.1f, 1.0f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                var cm = Sf("weave", cloth[h % 4]);
                if (h % 3 != 0)
                    foreach (int e in new[] { -1, 1 })
                        for (int p = 0; p < 4; p++)
                        {
                            float cx = x + e * (ww / 2 - 0.04f - p * 0.07f);
                            k.Box(cm, V(cx, (sill + head) / 2, 0.3f + (p % 2) * 0.03f), V(0.075f, head - sill, 0.02f));
                        }
                else
                {
                    float low = Mathf.Lerp(sill, head, 0.25f + (h % 4) * 0.18f);
                    for (float y = low; y < head; y += 0.055f) k.Box(cm, V(x, y, 0.28f), V(ww - 0.06f, 0.045f, 0.012f), Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f);
                }
                // Sashes: outer frame, the bar in the middle, a thin upright.
                Slab(k, sash, l, l + 0.06f, sill, head, 0.1f, 0.19f);
                Slab(k, sash, r - 0.06f, r, sill, head, 0.1f, 0.19f);
                Slab(k, sash, l, r, head - 0.07f, head, 0.1f, 0.19f, true);
                Slab(k, sash, l, r, sill, sill + 0.08f, 0.1f, 0.19f);
                float my = (sill + head) / 2;
                Slab(k, sash, l, r, my - 0.03f, my + 0.03f, 0.09f, 0.18f, true);
                Slab(k, sash, x - 0.014f, x + 0.014f, sill, head, 0.12f, 0.16f);
                glass.Quad(Pane, V(l, sill, 0.145f), V(l, head, 0.145f), V(r, head, 0.145f), V(r, sill, 0.145f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                if (h == 4 || h == 9)
                {
                    // An air conditioner in the window, on its brackets.
                    var ac = Pt("#C9CBC8", 0.35f);
                    k.Box(ac, V(x, sill + 0.24f, -0.12f), V(0.62f, 0.44f, 0.5f), 0, 0.5f, true, true);
                    for (int f = 0; f < 6; f++) k.Box(Pt("#70757A", 0.4f), V(x, sill + 0.09f + f * 0.06f, -0.375f), V(0.52f, 0.018f, 0.012f));
                }
                else if (h == 2 || h == 7)
                {
                    // A flower box.
                    k.Box(Sf("timber", "#5E4028"), V(x, sill + 0.09f, -0.2f), V(ww, 0.2f, 0.2f), 0, 0.5f, true, true);
                    string[] petals = { "#D9455F", "#F2C14E", "#E8E4DC", "#B07CD8" };
                    for (int f = 0; f < 9; f++)
                    {
                        k.Dome(Pt("#4E7A3A", 0.1f), V(l + 0.08f + f * 0.12f, sill + 0.17f, -0.2f + (f % 2) * 0.05f), 0.09f, 0.13f, 6, 2);
                        k.Dome(Pt(petals[(h + f) % 4], 0.15f), V(l + 0.08f + f * 0.12f, sill + 0.27f, -0.22f + (f % 3) * 0.04f), 0.045f, 0.05f, 6, 2);
                    }
                }
            }
            // A stone line between floors.
            Slab(k, trim, -half - 0.02f, half + 0.02f, y1 - 0.12f, y1, -0.07f, 0.02f, true);
        }

        static void RoofThings(Kit k, float half, float y, int seed)
        {
            var steel = Sf("corrugated", "#A9AEB2", 4); var dark = Pt("#3D4147", 0.4f);
            float x = (seed % 2 == 0 ? -1 : 1) * half * 0.4f;
            // Air handler with its fan, a vent row, a chimney or a hatch.
            k.Box(steel, V(x, y + 0.65f, 5.5f), V(1.9f, 1.1f, 1.3f));
            k.Cyl(dark, V(x, y + 1.2f, 5.5f), 0.45f, 0.12f, 14);
            foreach (int e in new[] { -1, 1 }) k.Box(dark, V(x + e * 0.8f, y + 0.06f, 5.5f), V(0.1f, 0.12f, 1.3f));
            k.Box(steel, V(x * 0.1f, y + 0.35f, 5.5f), V(Mathf.Abs(x) * 1.1f, 0.3f, 0.35f));
            for (int i = 0; i < 3; i++)
            {
                k.Cyl(steel, V(-x + i * 0.6f, y, 7.4f), 0.08f, 0.6f + (i % 2) * 0.3f, 8);
                k.Cyl(dark, V(-x + i * 0.6f, y + 0.6f + (i % 2) * 0.3f, 7.4f), 0.14f, 0.08f, 8);
            }
            if (seed % 3 == 0)
            {
                Slab(k, Sf("brick", "#7A4436", 1.6f), -x - 0.45f, -x + 0.45f, y, y + 1.5f, 3.2f, 3.9f);
                Slab(k, Sf("concrete", "#B8B0A2"), -x - 0.52f, -x + 0.52f, y + 1.5f, y + 1.6f, 3.13f, 3.97f, true);
            }
            if (seed % 4 == 1)
            {
                // A wooden water tank on legs.
                var c = V(-x, y, 4.2f);
                foreach (var d in new[] { V(-0.7f, 0, -0.7f), V(0.7f, 0, -0.7f), V(-0.7f, 0, 0.7f), V(0.7f, 0, 0.7f) }) k.Tube(dark, c + d, c + d * 0.9f + Vector3.up * 1.6f, 0.06f, 6, false);
                k.Cyl(dark, c + Vector3.up * 1.6f, 1.15f, 0.1f, 16);
                k.Cyl(Sf("timber", "#7A5A3E", 0.5f), c + Vector3.up * 1.7f, 1.05f, 1.9f, 18);
                k.Cyl(Sf("shingle", "#4A4642"), c + Vector3.up * 3.6f, 1.2f, 0.75f, 18, false, 0.5f, 0.02f);
                foreach (var h in new[] { 1.95f, 2.6f, 3.3f }) k.Ring(dark, c + Vector3.up * h, 1.065f, 0.05f, 18);
            }
        }

        /// Rooms behind the glass only when you're near enough to look in.
        void MainLod(Vector3 cam)
        {
            MainRoom next = null; float best = 1e9f;
            foreach (var r in mainRooms)
            {
                float d = Mathf.Max(Mathf.Abs(r.At.x - cam.x), Mathf.Abs(r.At.z - cam.z));
                // Fitted out a little per frame as you come up to it (RoomsStep). Close by with nothing there yet, all at once.
                if (r.Make != null && d < (jumped ? r.Far : 20) && !PocketPet.Place.Gentle) while (!MakeRoom(r)) { }
                if (r.Make != null && d < r.Far + 45 && d < best) { best = d; next = r; }
                bool on = d < r.Far && r.Make == null;
                if (r.Go.activeSelf != on) r.Go.SetActive(on);
                foreach (var l in r.Lamps) if (l.enabled != d < 34) l.enabled = d < 34;
            }
            roomNext = next; roomNear = next != null && best < next.Far;
        }

        MainRoom roomNext; bool roomNear;      // the nearest shop still to be fitted out, and whether it should show already

        /// One step of fitting out a shop. True once it's done.
        static bool MakeRoom(MainRoom r)
        {
            r.Making ??= r.Make();
            if (r.Making.MoveNext()) return false;
            r.Make = null; r.Making = null; Reach.Sort(r.Go.transform);   // or grass grows up through the floor
            return true;
        }

        readonly System.Diagnostics.Stopwatch roomClock = new System.Diagnostics.Stopwatch();

        /// Every frame: a little more of the shop you're coming up to.
        public void RoomsStep()
        {
            if (roomNext == null) return;
            roomClock.Restart();
            while (roomNext.Make != null && roomClock.Elapsed.TotalMilliseconds < (roomNear ? 3 : 1.5)) MakeRoom(roomNext);
            if (roomNext.Make == null) roomNext = null;
        }
    }
}
