using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The street level of the city: shops and lobbies you can see into, and the small parts of a
    /// building (sills, fire escapes, air conditioners, doors, lamps). Each shop is made once and
    /// then repeated wherever it stands, so forty blocks of them cost the memory of two dozen.
    /// They are put out as you come near and taken away behind you; from farther off the same
    /// openings show painted-on shop windows (ShopWall).
    public partial class Town
    {
        /// The shops of one block, and everything about them that is only there when you're near.
        class CityFronts
        {
            public Rect Area;
            public bool Plaza;      // its towers stand on a square: the sides that face it get a lobby and windows too
            public GameObject Far, Near;
            public readonly Kit FarKit = new Kit { Chart = true }, Glow = new Kit();
            public readonly List<(int unit, Vector3 at, Quaternion turn)> Shops = new List<(int, Vector3, Quaternion)>();
            public readonly List<System.Action<Kit>> Details = new List<System.Action<Kit>>();
            public readonly List<GameObject> Insides = new List<GameObject>();
            public readonly List<Light> Lamps = new List<Light>();
            public readonly List<Renderer> Shades = new List<Renderer>(); public readonly List<Renderer> PartShades = new List<Renderer>(), Parts8 = new List<Renderer>(), Tiny = new List<Renderer>();
            public readonly List<Mesh> Own = new List<Mesh>();
            public int Made;
            public IEnumerator Putting; public Transform Parts;     // the one being put out right now
            public int[] Pick;      // the shops this block draws from; left out, it's the common two dozen
            public Vector3 Shift;     // how far its things were moved inside that piece
            internal readonly List<Seat> Seats = new List<Seat>();
            public Parcel Frame;      // the piece of a big land it belongs to (TownPieces.cs)
            public bool Ready => Putting == null && Made >= Shops.Count + Details.Count;
        }
        readonly List<CityFronts> cityFronts = new List<CityFronts>();

        static readonly MainShop[] CityUnits =
        {
            new MainShop { Name = "Copper Kettle", Color = "#7A4322", Kind = "bakery", Frame = "#3A2417", Awning = "#A8622F" },
            new MainShop { Name = "Neon Noodle", Color = "#B02A5C", Kind = "diner", Frame = "#1E1A22" },
            new MainShop { Name = "Metro Mart", Color = "#2E7D4A", Kind = "deli", Frame = "#24382B", Awning = "#3E9E5C" },
            new MainShop { Name = "Harbor News", Color = "#2B3040", Kind = "books", Frame = "#22262E", Awning = "#3A4256" },
            new MainShop { Name = "Ruby Diner", Color = "#9E2F3C", Kind = "diner", Frame = "#B9BEC3", Awning = "#B23A48" },
            new MainShop { Name = "Northline Bank", Color = "#1E3A5F", Kind = "desk", Frame = "#1A2636" },
            new MainShop { Name = "Fern & Fable", Color = "#4C6B45", Kind = "flowers", Frame = "#EFE8DA", Awning = "#7FA574" },
            new MainShop { Name = "Iron & Ink", Color = "#1D2026", Kind = "tattoo", Frame = "#101114" },
            new MainShop { Name = "Volt Electronics", Color = "#1F4FB0", Kind = "tech", Frame = "#15181D" },
            new MainShop { Name = "Atlas Insurance", Color = "#355C7D", Kind = "desk", Frame = "#2B3944" },
            new MainShop { Name = "Pearl Street Optical", Color = "#1F6E73", Kind = "clinic", Frame = "#1D3B3E" },
            new MainShop { Name = "Dockside Outfitters", Color = "#23425A", Kind = "clothes", Frame = "#1B2B38", Awning = "#36607F" },
            new MainShop { Name = "Little Lantern Toys", Color = "#C4761A", Kind = "toys", Frame = "#F1EADC", Awning = "#E3A13C" },
            new MainShop { Name = "Union Pharmacy", Color = "#2A8C6A", Kind = "pharmacy", Frame = "#DDE5E1" },
            new MainShop { Name = "Suds & Spin", Color = "#2F6FA8", Kind = "laundry", Frame = "#D5DDE4" },
            new MainShop { Name = "Vera's Trattoria", Color = "#5B2A24", Kind = "diner", Frame = "#2B1512", Awning = "#2F5A45" },
            new MainShop { Name = "Page One Books", Color = "#5A3A5E", Kind = "books", Frame = "#2D1E30" },
            new MainShop { Name = "Clip Joint", Color = "#B8452F", Kind = "salon", Frame = "#EDE6D8", Awning = "#D9553C" },
            new MainShop { Name = "The Daily Loaf", Color = "#8E6B33", Kind = "bakery", Frame = "#4B3417", Awning = "#EADBB8" },
            new MainShop { Name = "Threadwell", Color = "#2E2B29", Kind = "clothes", Frame = "#141312" },
            new MainShop { Name = "Gear & Spoke", Color = "#C9502A", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "City Dental", Color = "#3C87A8", Kind = "clinic", Frame = "#E3EAEC" },
            new MainShop { Name = "Kobo Ramen", Color = "#20242B", Kind = "diner", Frame = "#5A3B22", Awning = "#1F2C45" },
            new MainShop { Name = "Corner Pantry", Color = "#A8322A", Kind = "deli", Frame = "#2A2D2A", Awning = "#C8452F" },
            // Service Row's own shops, never picked for an ordinary block.
            new MainShop { Name = "Spin City Laundromat", Color = "#6A4DB8", Kind = "laundry", Frame = "#E8E4F2", Awning = "#8E6CDE" },
            new MainShop { Name = "Pressed Dry Cleaners", Color = "#2C857E", Kind = "laundry", Frame = "#E4EFED", Awning = "#3FA8A0" },
            new MainShop { Name = "Ruby Diner", Color = "#B23A48", Kind = "diner", Frame = "#B9BEC3" },
            new MainShop { Name = "Sharp Edge Barbers", Color = "#2F3542", Kind = "salon", Frame = "#EDE9E0", Awning = "#A33232" },
            new MainShop { Name = "Iron & Ink Tattoo", Color = "#1B1B22", Kind = "tattoo", Frame = "#101114" },
        };
        const int CityPick = 24, RowUnit = 24;
        /// Shops that belong to one city. A city files its own table under a hundred of its own
        /// (2 = Palm Shores, 3 = Silver Bay, 4 = neighborhoods, 5 = Pinecrest) before it builds, and
        /// calls them by number: 200 is the first shop of table 2.
        static readonly Dictionary<int, MainShop[]> MoreUnits = new Dictionary<int, MainShop[]>();
        static MainShop ShopOf(int id) => id < LobbyUnit ? CityUnits[id] : MoreUnits[id / 100][id % 100];
        /// Where a shop's door is, measured from the middle of its front.
        static float UnitDoor(int id) => id % 3 == 0 ? 0 : id % 3 == 1 ? 2.2f : -2.2f;
        /// Lobbies come in three looks: marble and brass, dark stone and steel, pale wood.
        static readonly (string stone, string wood, string metal, string rug)[] LobbyLooks =
        {
            ("#DAD3C6", "#6B4A2E", "#B8925A", "#5B2A2A"), ("#3B3E42", "#2B2F34", "#B9BEC3", "#22303F"), ("#E4E1DA", "#C6A27A", "#2B2D30", "#4C5A4A"),
        };
        const int LobbyUnit = 100;
        static readonly string[] TowerNames = { "Vista Tower", "Atlas Building", "The Grand", "Harbor House", "One Liberty", "Union Trust", "The Marlowe", "Bay Center", "Pine Court", "The Alder", "Market Plaza", "Exchange House", "The Whitmore", "Civic Center", "Meridian House", "The Colony" };

        Transform unitHolder;
        readonly Dictionary<int, GameObject> unitMade = new Dictionary<int, GameObject>();
        static Material poolSoft, footShade;

        readonly Dictionary<int, IEnumerator> unitMaking = new Dictionary<int, IEnumerator>();

        /// A little more of a shop. True once there's one to copy. Rows that need the same one share the work.
        bool UnitStep(int id)
        {
            if (unitMade.ContainsKey(id)) return true;
            if (!unitMaking.TryGetValue(id, out var steps)) unitMaking[id] = steps = UnitSteps(id);
            if (!steps.MoveNext()) unitMaking.Remove(id);
            return unitMade.ContainsKey(id);
        }

        GameObject Unit(int id) { while (!UnitStep(id)) { } return unitMade[id]; }

        /// One shop, made the first time it's needed. It stays hidden; copies of it go on the street.
        IEnumerator UnitSteps(int id)
        {
            if (unitHolder == null) { unitHolder = new GameObject("City shop patterns").transform; unitHolder.SetParent(parcel == null ? root : transform, false); unitHolder.gameObject.SetActive(false); }
            var g = new GameObject("City shop " + id).transform; g.SetParent(unitHolder, false);
            var inside = new GameObject("Inside").transform; inside.SetParent(g, false);
            var k = new Kit { Chart = true }; var glass = new Kit(); var ik = new Kit { Chart = true }; var cases = new Kit();
            const float half = ShopWide / 2;
            if (id >= LobbyUnit && id < LobbyUnit + 100) Lobby(g, inside, k, glass, ik, cases, id - LobbyUnit);
            else
            {
                var s = ShopOf(id);
                float door = UnitDoor(id);
                var frame = Pt(s.Frame, 0.55f);
                StoreFront(s, k, glass, frame, Surf.Get("brushed", "#B8925A"), -half, half, door, id, g);
                Letters(g, V(0, 3.61f, -0.1f), s.Name, Shapes.Hex("#FBF3E0"), 7.4f, 0.56f);
                var iron = Pt("#25272B", 0.5f);
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 2.6f;
                    k.Tube(iron, V(x, 4.02f, -0.1f), V(x, 4.34f, -0.42f), 0.016f, 5, false); k.Tube(iron, V(x, 4.34f, -0.42f), V(x, 4.16f, -0.58f), 0.016f, 5, false);
                    k.Tube(iron, V(x, 4.17f, -0.57f), V(x, 4.05f, -0.62f), 0.05f, 8, false, 0.13f); k.Disc(Shapes.Glow(Shapes.Hex("#FFE3B0")), V(x, 4.07f, -0.61f), 0.05f, 8);
                }
                yield return null;
                var room = new MainRoom();
                FitOut(s, ik, cases, inside, room, half - 0.12f, 4.4f, door, id);
                if (s.Ajar) shopFloors[id] = new ShopFloor(door, ik, cases);
            }
            yield return null;
            foreach (var steps in new[] { k.BuildSteps(g, "Front", true, true), glass.BuildSteps(g, "Glass", false, true), ik.BuildSteps(inside, "Room", false, true), cases.BuildSteps(inside, "Cases", false, true) })
                while (steps.MoveNext()) yield return null;
            Reach.Sort(g);
            unitMade[id] = g.gameObject;
        }

        /// The way into a tower: tall glass, a revolving door, a stone floor, a desk and the elevators.
        static void Lobby(Transform g, Transform inside, Kit k, Kit glass, Kit ik, Kit cases, int look)
        {
            var (stoneHex, woodHex, metalHex, rug) = LobbyLooks[look % LobbyLooks.Length];
            const float half = ShopWide / 2, high = 3.2f, deep = 4.6f;
            var metal = Surf.Get("brushed", metalHex); var stone = Sf("marble", stoneHex); var wood = Sf("timber", woodHex); var dark = Pt("#17181A", 0.4f);
            // Glass from the floor up, thin uprights, and the drum of the revolving door.
            foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? -half : 1.25f, b = e < 0 ? -1.25f : half;
                Slab(glass, Pane, a, b, 0.12f, high, 0.07f, 0.082f);
                Slab(k, metal, a, b, 0, 0.12f, 0.02f, 0.14f); Slab(k, metal, a, b, high - 0.08f, high, 0.02f, 0.14f, true); Slab(k, metal, a, b, 2.42f, 2.47f, 0.03f, 0.13f, true);
                for (int i = 0; i <= 2; i++) { float x = Mathf.Lerp(a, b, i / 2f); x = Mathf.Clamp(x, a + 0.03f, b - 0.03f); Slab(k, metal, x - 0.03f, x + 0.03f, 0, high, 0, 0.14f); }
                // A plain door beside the drum.
                float dx = e * 2.05f;
                k.Tube(metal, V(dx + e * 0.36f, 0.75f, -0.02f), V(dx + e * 0.36f, 1.55f, -0.02f), 0.016f, 6); Slab(k, metal, dx - 0.5f, dx + 0.5f, 0.12f, 0.3f, 0.05f, 0.1f);
                // Clipped trees in pots either side.
                var pot = V(e * 1.75f, 0.03f, -0.5f);
                k.Cyl(Sf("concrete", look % 3 == 1 ? "#4A4D50" : "#B9B1A2", 2), pot, 0.24f, 0.55f, 14, true, 0.5f, 0.32f);
                k.Cyl(Pt("#5E4A3A"), pot + V(0, 0.5f, 0), 0.03f, 0.7f, 6); foreach (var (y, r) in new[] { (1.05f, 0.34f), (1.55f, 0.24f) }) { k.Dome(Pt("#3E6A34", 0.12f), pot + V(0, y, 0), r, r, 12, 4); k.Dome(Pt("#355C2D", 0.12f), pot + V(0, y + 0.02f, 0), r, -r * 0.7f, 12, 3); }
            }
            const int Sides = 20;
            for (int i = 0; i < Sides; i++)
            {
                float a0 = i * 360f / Sides, mid = a0 + 9; bool open = Mathf.Abs(Mathf.DeltaAngle(mid, 270)) < 40 || Mathf.Abs(Mathf.DeltaAngle(mid, 90)) < 40;
                if (!open) glass.Ring(Pane, V(0, 0.05f, 0.3f), 1.16f, 2.35f, 1, a0, a0 + 18);
            }
            k.Ring(metal, V(0, 2.4f, 0.3f), 1.2f, 0.32f, Sides); k.Disc(dark, V(0, 0.05f, 0.3f), 1.15f, Sides); k.Ring(metal, V(0, 0, 0.3f), 1.2f, 0.06f, Sides);
            for (int i = 0; i < 4; i++)
            {
                var turn = Quaternion.Euler(0, 28 + i * 90, 0);
                glass.Box(Pane, V(0, 1.22f, 0.3f) + turn * V(0.56f, 0, 0), V(1.06f, 2.2f, 0.012f), turn, Vector2.one * 0.5f);
                k.Box(metal, V(0, 1.22f, 0.3f) + turn * V(1.1f, 0, 0), V(0.04f, 2.3f, 0.04f), turn, Vector2.one * 0.5f); k.Box(metal, V(0, 1.02f, 0.3f) + turn * V(0.6f, 0, 0), V(0.9f, 0.04f, 0.05f), turn, Vector2.one * 0.5f);
            }
            k.Tube(metal, V(0, 0.05f, 0.3f), V(0, 2.4f, 0.3f), 0.035f, 8, false);
            Slab(k, metal, -1.25f, 1.25f, 2.72f, high, 0.02f, 0.14f, true);
            k.Box(Sf("weave", rug), V(0, 0.045f, -1.0f), V(2.2f, 0.02f, 1.5f));
            // Inside.
            Slab(ik, Sf("marble", look % 3 == 1 ? "#8D9094" : "#E2DCD0"), -half, half, 0, 0.03f, 0.14f, deep);
            Slab(ik, wood, -half, half, 0, MainCeil, deep, deep + 0.1f);
            foreach (int e in new[] { -1, 1 }) Slab(ik, stone, e < 0 ? -half : half - 0.02f, e < 0 ? -half + 0.02f : half, 0, MainCeil, 0.2f, deep);
            Slab(ik, Sf("plaster", "#EFEBE2"), -half, half, MainCeil, MainCeil + 0.05f, 0.2f, deep, true);
            var warm = Shapes.Glow(Shapes.Hex(look % 3 == 1 ? "#EAF2FF" : "#FFE2B4"));
            for (int i = 0; i < 5; i++) ik.Box(warm, V(-3.6f + i * 1.8f, MainCeil - 0.02f, 2.3f), V(0.16f, 0.03f, 3.2f), 0, 0.5f, true, true);
            // Two elevators in a stone wall, their floor numbers lit.
            Slab(ik, stone, -half, -0.4f, 0, MainCeil, deep - 0.12f, deep);
            for (int i = 0; i < 2; i++)
            {
                float x = -3.3f + i * 1.8f;
                Slab(ik, dark, x - 0.62f, x + 0.62f, 0, 2.3f, deep - 0.16f, deep - 0.12f); foreach (int e in new[] { -1, 1 }) Slab(ik, metal, e < 0 ? x - 0.55f : x + 0.01f, e < 0 ? x - 0.01f : x + 0.55f, 0.03f, 2.2f, deep - 0.18f, deep - 0.15f);
                Slab(ik, Shapes.Glow(Shapes.Hex("#FF8A3C")), x - 0.12f, x + 0.12f, 2.42f, 2.54f, deep - 0.15f, deep - 0.12f);
            }
            Slab(ik, warm, -0.75f, -0.66f, 1.05f, 1.12f, deep - 0.15f, deep - 0.12f);
            // The desk, a lamp, a screen, and somewhere to wait.
            var p = new Pen(ik, 2.3f, 3.3f);
            p.Box(stone, 0, 0.55f, 0, 2.6f, 1.05f, 0.5f); p.Box(wood, 0, 1.1f, 0.05f, 2.75f, 0.06f, 0.7f, true); p.Box(metal, 0, 0.12f, -0.26f, 2.6f, 0.08f, 0.02f);
            p.Box(dark, -0.5f, 1.33f, 0.1f, 0.5f, 0.32f, 0.03f); p.Cyl(metal, 0.8f, 1.13f, 0.05f, 0.07f, 0.03f); p.Tube(metal, V(0.8f, 1.15f, 0.05f), V(0.8f, 1.5f, 0.05f), 0.012f); p.Cyl(warm, 0.8f, 1.48f, 0.05f, 0.15f, 0.18f, 14, 0.09f);
            foreach (int e in new[] { 0, 1 })
            {
                var c = new Pen(ik, -3.4f + e * 1.7f, 1.7f, e == 0 ? 90 : 270); var hide = Sf("leather", look % 3 == 0 ? "#6B3A24" : "#2C2F33");
                c.Box(hide, 0, 0.3f, 0, 0.8f, 0.28f, 0.75f, true); c.Box(hide, 0, 0.62f, 0.32f, 0.8f, 0.5f, 0.16f); foreach (int f in new[] { -1, 1 }) c.Box(hide, f * 0.38f, 0.48f, 0, 0.12f, 0.3f, 0.75f);
            }
            var tb = new Pen(ik, -2.55f, 1.7f); tb.Cyl(metal, 0, 0.03f, 0, 0.05f, 0.4f); tb.Cyl(stone, 0, 0.42f, 0, 0.32f, 0.035f, 18);
            ik.Box(Sf("weave", rug), V(-2.55f, 0.036f, 1.7f), V(2.9f, 0.012f, 2.0f));
            var l = new GameObject("Shop light").AddComponent<Light>();
            l.transform.SetParent(inside, false); l.transform.localPosition = V(0, 2.9f, 2.0f);
            l.type = LightType.Point; l.range = 7.5f; l.intensity = 2.6f; l.shadows = LightShadows.None; l.color = Shapes.Hex("#FFDDAE"); l.enabled = false;
        }

        /// The ground floor of a building: shops along the streets, a lobby in the bigger ones, plain
        /// wall with a service door on the alleys.
        void StreetLevel(Kit k, CityFronts fronts, TowerStyle s, Rect foot, int streets, int seed, int floors, string lobby, bool shops = true, int[] named = null, bool roofed = false, bool ladders = true)
        {
            bool south = (streets & 1) != 0, north = (streets & 2) != 0;
            int main = south ? 0 : north ? 1 : (streets & 4) != 0 ? 2 : 3;
            var roof = roofed ? RoofDeck(s, foot, ShopTall + floors * s.Cell.y + 0.08f, 0.95f, seed, true) : null;
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(foot, i);
                bool plaza = (streets & (1 << i)) == 0 && fronts.Plaza && e.Wide > 14;
                if ((streets & (1 << i)) == 0 && !plaza)
                {
                    e.Wall(k, s.Plain, 0, e.Wide, 0, ShopTall);
                    if (e.Wide > 6) { float dx = e.Wide * 0.3f; e.Box(k, Pt("#4B4F55", 0.4f), dx, dx + 1.0f, 0, 2.1f, 0.05f); e.Box(k, s.Stone, dx - 0.1f, dx + 1.1f, 2.1f, 2.25f, 0.08f); fronts.Details.Add(d => AlleyParts(d, e, seed)); }
                    continue;
                }
                var spots = new List<float>();
                int n;
                if (plaza) spots.Add((e.Wide - ShopWide) / 2);
                else if (i == main || i < 2)
                {
                    n = Mathf.FloorToInt((e.Wide - 0.8f) / ShopWide);
                    float gap = (e.Wide - n * ShopWide) / (n + 1);
                    for (int j = 0; j < n; j++) spots.Add(gap + (ShopWide + gap) * j);
                }
                else
                {
                    // Round the corner, leave room for the corner shop's own depth.
                    bool frontAtStart = (i == 2 && north) || (i == 3 && south), frontAtEnd = (i == 2 && south) || (i == 3 && north);
                    float a = frontAtStart ? 5.0f : 0.4f, b = e.Wide - (frontAtEnd ? 5.0f : 0.4f);
                    n = Mathf.Max(0, Mathf.FloorToInt((b - a) / ShopWide));
                    for (int j = 0; j < n; j++) spots.Add(frontAtStart ? b - ShopWide * (n - j) : a + ShopWide * j);
                }
                if (!shops) { spots.Clear(); if (i == main) spots.Add((e.Wide - ShopWide) / 2); }
                // Stone between and over the openings; wide stretches without a shop get display windows.
                float at = 0;
                for (int j = 0; j <= spots.Count; j++)
                {
                    float to = j < spots.Count ? spots[j] : e.Wide;
                    if (to - at > 3.0f)
                    {
                        float w = to - at - 1.0f; int panes = Mathf.Max(1, Mathf.RoundToInt(w / 3));
                        e.Box(k, s.Stone, at, at + 0.5f, 0, 4.2f, 0.08f); e.Box(k, s.Stone, to - 0.5f, to, 0, 4.2f, 0.08f);
                        bool west = fronts.Frame != null; float gap0 = at + 0.5f, gap1 = to - 0.5f; var far = west ? fronts.FarKit : k; if (west) SlimFronts(fronts, e, gap0, gap1, s.Stone, seed + i * 5 + j);
                        far.Quad(ShopWall, e.P(at + 0.5f, 0, -0.05f), e.P(at + 0.5f, 3.2f, -0.05f), e.P(to - 0.5f, 3.2f, -0.05f), e.P(to - 0.5f, 0, -0.05f), new Vector2(seed % 9 * 9, 0) / 2, new Vector2(seed % 9 * 9, 3.2f) / 2, new Vector2(seed % 9 * 9 + panes * 3, 3.2f) / 2, new Vector2(seed % 9 * 9 + panes * 3, 0) / 2);
                        e.Box(k, s.Stone, at, to, 3.2f, 4.2f, 0.05f);
                    }
                    else if (to - at > 0.02f)
                    {
                        e.Box(k, s.Stone, at, to, 0, 4.2f, 0.07f);
                        if (to - at > 0.5f) { e.Box(k, s.Stone, at - 0.03f, to + 0.03f, 0, 0.5f, 0.13f); e.Box(k, s.Stone, at - 0.03f, to + 0.03f, 3.0f, 3.2f, 0.12f); }
                    }
                    if (j < spots.Count) at = to + ShopWide;
                }
                e.Box(k, s.Stone, -0.1f, e.Wide + 0.1f, 4.2f, 4.32f, 0.22f); e.Box(k, s.Stone, 0, e.Wide, 4.32f, ShopTall, 0.06f);
                for (int j = 0; j < spots.Count; j++)
                {
                    float x = spots[j];
                    int unit = named != null && i == main && j < named.Length ? named[j] : fronts.Pick != null ? fronts.Pick[(seed * 5 + i * 7 + j * 11) % fronts.Pick.Length] : (seed * 5 + i * 7 + j * 11) % CityPick;
                    if (fronts.Frame != null) unit = WestEstate.UnitAt(fronts.Frame.At + Quaternion.Euler(0, fronts.Frame.Yaw, 0) * (e.P(x + ShopWide / 2, 0, 0) + fronts.Shift), unit);
                    bool hall = plaza || i == main && (floors >= 6 || !shops) && j == (spots.Count - 1) / 2;
                    string color = hall ? (s.Top == Crown.Glass ? "#23272C" : s.Trim) : ShopOf(unit).Color;
                    e.Box(k, Pt(color, 0.45f), x, x + ShopWide, 3.2f, 4.02f, 0.06f, 0.25f); e.Box(k, s.Stone, x, x + ShopWide, 4.02f, 4.2f, 0.12f);
                    e.Wall(fronts.FarKit, ShopWall, x, x + ShopWide, 0, 3.2f, -0.12f, unit * 9);
                    if (hall)
                    {
                        // The canopy over the door shows from down the block.
                        var metal = Pt("#8E9296", 0.6f);
                        e.Box(k, Pt(s.Top == Crown.Glass ? "#2B2F34" : "#3A2E24", 0.5f), x + 2.3f, x + ShopWide - 2.3f, 3.0f, 3.62f, 1.9f, 0);
                        k.Box(Shapes.Glow(Shapes.Hex("#FFE6BE")), e.P(x + ShopWide / 2, 2.99f, 0.95f), V(3.6f, 0.02f, 1.3f), e.Turn, Vector2.one * 0.5f, true, true);
                        foreach (float t in new[] { 2.5f, ShopWide - 2.5f }) k.Tube(metal, e.P(x + t, 3.6f, 1.7f), e.P(x + t, 4.7f, 0.05f), 0.025f, 5, false);
                        string name = lobby ?? TowerNames[(seed * 3 + (plaza ? main : i)) % TowerNames.Length]; bool light = s.Top != Crown.Glass;
                        var signAt = e.P(x + ShopWide / 2, 3.31f, 1.915f); var turn = e.Turn;
                        fronts.Details.Add(d => { var t = new GameObject("Tower name").transform; t.SetParent(fronts.Near.transform, false); t.SetPositionAndRotation(signAt, turn); Letters(t, Vector3.zero, name.ToUpperInvariant(), Shapes.Hex(light ? "#F6E3B4" : "#E9EDF0"), 6.8f, 0.5f); });
                        unit = LobbyUnit + seed % LobbyLooks.Length;
                    }
                    fronts.Shops.Add((unit, e.P(x + ShopWide / 2, 0), e.Turn));
                    // Light from the window on the sidewalk after dark.
                    float low = plaza ? 0.075f : 0.145f; var c0 = e.P(x + 0.2f, low, 0.05f); var c1 = e.P(x + ShopWide - 0.2f, low, 0.05f); var o = e.Out * 4.2f;
                    fronts.Glow.Quad(PoolSoft, c0 + o, c0 - e.Out * 1.2f, c1 - e.Out * 1.2f, c1 + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
                if (s.Masonry && !plaza) { int f = floors; var kept = e; int sd = seed + kept.Wide.GetHashCode() % 7; bool up = roofed && f <= 7; float roofAt = up ? roof.Y + roof.Wall : 0; if (ladders) FileEscape(s, kept, Mathf.Min(f, 7), sd, up ? roof : null); fronts.Details.Add(d => WallParts(d, s, kept, Mathf.Min(f, 7), sd, kept.Out, roofAt)); if (fronts.Frame != null) fronts.Details.Add(d => CoastWall(d, s, kept, f, sd)); }
            }
        }

        static Material PoolSoft
        {
            get
            {
                if (poolSoft != null) return poolSoft;
                var t = Resources.Load<Material>("PocketPet/Pool");
                if (t == null) return poolSoft = Shapes.Glow(Shapes.Hex("#6E6250"));
                poolSoft = new Material(t) { name = "Window light on the ground" }; Shapes.SetColor(poolSoft, new Color(1f, 0.82f, 0.56f, 1)); poolSoft.SetFloat("_Strength", 7);
                return poolSoft;
            }
        }

        /// The soft dark where a wall meets the ground, worked out ahead instead of live.
        static Material FootShade
        {
            get
            {
                if (footShade != null) return footShade;
                var t = Resources.Load<Material>("PocketPet/Blood");
                if (t == null) return null;
                var tex = new Texture2D(1, 32, TextureFormat.RGBA32, false) { name = "Foot shade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 32; y++) { float a = 1 - y / 31f; tex.SetPixel(0, y, new Color(1, 1, 1, a * a * 0.55f)); }
                tex.Apply(false, true);
                footShade = new Material(t) { name = "Foot shade" }; footShade.SetTexture("_BaseMap", tex); Shapes.SetColor(footShade, new Color(0.03f, 0.035f, 0.05f, 1));
                return footShade;
            }
        }

        static void ShadeFoot(Kit k, Rect r)
        {
            if (FootShade == null) return;
            const float w = 1.5f, y = 0.05f;
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(r, i);
                k.Quad(FootShade, e.P(-w, y, w), e.P(0, y), e.P(e.Wide, y), e.P(e.Wide + w, y, w), Vector2.up, Vector2.zero, Vector2.zero, Vector2.up);
            }
        }

        /// Sills, lintels, air conditioners, flower boxes and a fire escape on the floors you can see well.
        static void WallParts(Kit k, TowerStyle s, Side e, int floors, int seed, Vector3 _, float roofWall = 0)
        {
            Bays(s, e.Wide, out int n, out float pier);
            float bay = s.Cell.x, fh = s.Cell.y, l = s.Win.x, sill = s.Win.y, head = s.Win.z; int h = Mathf.Abs(seed);
            var ac = Pt("#C9CBC8", 0.35f); var fin = Pt("#70757A", 0.4f); var iron = Pt("#1E2022", 0.45f); var box = Sf("timber", "#5E4028");
            bool escape = EscapeAt(s, e, seed, out float a0, out float a1); const int eb = EscapeBay;
            for (int f = 0; f < floors; f++)
                for (int b = 0; b < n; b++)
                {
                    float x0 = pier + b * bay + l, x1 = pier + (b + 1) * bay - l, y = ShopTall + f * fh;
                    e.Box(k, s.Stone, x0 - 0.1f, x1 + 0.1f, y + sill - 0.12f, y + sill, 0.12f); e.Box(k, s.Stone, x0 - 0.12f, x1 + 0.12f, y + head, y + head + 0.24f, 0.05f);
                    e.Box(k, s.Stone, (x0 + x1) / 2 - 0.11f, (x0 + x1) / 2 + 0.11f, y + head - 0.02f, y + head + 0.32f, 0.09f);
                    if (escape && b >= eb && b < eb + 2) continue;
                    int r = (h * 13 + f * 7 + b * 5) % 17; float mid = (x0 + x1) / 2;
                    if (r == 3 || r == 9)
                    {
                        k.Box(ac, e.P(mid, y + sill + 0.24f, 0.14f), V(0.62f, 0.44f, 0.5f), e.Turn, Vector2.one * 0.5f, true, true);
                        for (int g = 0; g < 5; g++) k.Box(fin, e.P(mid, y + sill + 0.1f + g * 0.07f, 0.395f), V(0.52f, 0.02f, 0.012f), e.Turn, Vector2.one * 0.5f);
                    }
                    else if (r == 6)
                    {
                        k.Box(box, e.P(mid, y + sill + 0.09f, 0.2f), V(x1 - x0, 0.2f, 0.2f), e.Turn, Vector2.one * 0.5f, true, true);
                        for (int g = 0; g < 7; g++) { float gx = Mathf.Lerp(x0 + 0.1f, x1 - 0.1f, g / 6f); k.Dome(Pt("#4E7A3A", 0.1f), e.P(gx, y + sill + 0.17f, 0.2f), 0.1f, 0.14f, 6, 2); k.Dome(Pt(g % 2 == 0 ? "#D9455F" : "#F2C14E", 0.15f), e.P(gx, y + sill + 0.28f, 0.22f), 0.05f, 0.05f, 5, 2); }
                    }
                }
            if (!escape) return;
            // The fire escape: a landing on every floor, a slanted stair to the next, a ladder at the bottom.
            const float reach = EscapeReach;
            for (int f = 0; f < floors; f++)
            {
                float y = LandingY(s, f);
                foreach (var o in new[] { 0.06f, reach }) k.Box(iron, e.P((a0 + a1) / 2, y, o), V(a1 - a0, 0.08f, 0.06f), e.Turn, Vector2.one * 0.5f, true, true);
                for (float o = 0.14f; o < reach; o += 0.13f) k.Box(iron, e.P((a0 + a1) / 2, y + 0.02f, o), V(a1 - a0, 0.02f, 0.05f), e.Turn, Vector2.one * 0.5f, true, true);
                foreach (var r in new[] { 0.5f, 0.95f })
                {
                    k.Box(iron, e.P((a0 + a1) / 2, y + r, reach), V(a1 - a0, 0.03f, 0.03f), e.Turn, Vector2.one * 0.5f, true, true);
                    foreach (var x in new[] { a0, a1 }) k.Box(iron, e.P(x, y + r, reach / 2), V(0.03f, 0.03f, reach), e.Turn, Vector2.one * 0.5f, true, true);
                }
                for (float x = a0; x <= a1 + 0.01f; x += (a1 - a0) / 12) k.Box(iron, e.P(x, y + 0.48f, reach), V(0.018f, 0.94f, 0.018f), e.Turn, Vector2.one * 0.5f);
                foreach (var x in new[] { a0 + 0.1f, a1 - 0.1f }) k.Tube(iron, e.P(x, y, reach - 0.1f), e.P(x, y - 0.8f, 0), 0.025f, 4, false);
                if (f + 1 >= floors) continue;
                bool up = f % 2 == 0; float s0 = up ? a0 + 0.7f : a1 - 0.7f, s1 = up ? a1 - 0.9f : a0 + 0.9f;
                foreach (var o in new[] { 0.45f, 0.98f }) k.Tube(iron, e.P(s0, y + 0.03f, o), e.P(s1, y + fh, o), 0.035f, 4, false);
                k.Tube(iron, e.P(s0, y + 0.85f, 0.98f), e.P(s1, y + fh + 0.8f, 0.98f), 0.016f, 4, false);
                for (int t = 1; t < 13; t++) { float u = t / 13f; k.Box(iron, e.P(Mathf.Lerp(s0, s1, u), y + fh * u, 0.71f), V(0.2f, 0.025f, 0.52f), e.Turn, Vector2.one * 0.5f, true, true); }
            }
            float y0 = ShopTall + sill - 0.35f;
            foreach (var x in new[] { a0 + 0.3f, a0 + 0.72f }) k.Tube(iron, e.P(x, y0 + 0.9f, reach + 0.05f), e.P(x, 0.3f, reach + 0.05f), 0.02f, 5);
            for (float y = 0.45f; y < y0 + 0.8f; y += 0.3f) k.Tube(iron, e.P(a0 + 0.3f, y, reach + 0.05f), e.P(a0 + 0.72f, y, reach + 0.05f), 0.012f, 4, false);
            if (roofWall <= 0) return;
            // From the top landing to the roof: up the wall past the cornice, its rails bent in over the edge.
            float yt = LandingY(s, floors - 1), xm = a1 - 0.4f; const float off = 0.82f;
            foreach (var x in new[] { xm - 0.2f, xm + 0.2f })
            {
                k.Tube(iron, e.P(x, yt, off), e.P(x, roofWall + 0.9f, off), 0.02f, 5); k.Tube(iron, e.P(x, roofWall + 0.9f, off), e.P(x, roofWall + 0.9f, -0.5f), 0.02f, 5); k.Tube(iron, e.P(x, roofWall + 0.9f, -0.5f), e.P(x, roofWall - 0.9f, -0.5f), 0.02f, 5);
                for (float y = yt + 1.6f; y < roofWall - 1; y += 2.4f) k.Tube(iron, e.P(x, y, off), e.P(x, y, 0), 0.014f, 4, false);
            }
            for (float y = yt + 0.35f; y < roofWall; y += 0.3f) k.Tube(iron, e.P(xm - 0.2f, y, off), e.P(xm + 0.2f, y, off), 0.012f, 4, false);
        }

        /// The back of a building: pipes, meters, a caged lamp, bins, boxes.
        static void AlleyParts(Kit k, Side e, int seed)
        {
            var pipe = Pt("#6F757C", 0.6f); var grey = Pt("#8D9298", 0.6f); var bin = Pt(seed % 2 == 0 ? "#2C5A44" : "#2B4663", 0.4f); var dark = Pt("#1D2224", 0.35f);
            float w = e.Wide;
            foreach (float x in new[] { 0.5f, w - 0.6f }) { k.Tube(pipe, e.P(x, 0.1f, 0.09f), e.P(x, 14, 0.09f), 0.06f, 7, false); for (float y = 1.5f; y < 14; y += 3) k.Box(pipe, e.P(x, y, 0.05f), V(0.2f, 0.06f, 0.1f), e.Turn, Vector2.one * 0.5f); }
            for (int i = 0; i < 4; i++) k.Box(grey, e.P(w * 0.3f + 1.7f + i * 0.34f, 1.5f, 0.07f), V(0.26f, 0.4f, 0.14f), e.Turn, Vector2.one * 0.5f, true, true);
            float lx = w * 0.3f + 0.5f; k.Box(dark, e.P(lx, 2.55f, 0.08f), V(0.3f, 0.12f, 0.16f), e.Turn, Vector2.one * 0.5f); k.Dome(Shapes.Glow(Shapes.Hex("#FFD9A0")), e.P(lx, 2.48f, 0.12f), 0.08f, -0.1f, 8, 3);
            float bx = w * 0.72f; var at = e.P(bx, 0.03f, 0.62f);
            k.Box(bin, at + V(0, 0.66f, 0), V(1.8f, 1.1f, 0.95f), e.Turn, Vector2.one * 0.5f, true, true); k.Box(dark, at + V(0, 1.25f, 0), V(1.86f, 0.07f, 1.0f), e.Turn * Quaternion.Euler(6, 0, 0), Vector2.one * 0.5f, true, true);
            for (int i = 0; i < 4; i++) k.Box(dark, e.P(bx - 0.7f + i * 0.46f, 0.7f, 1.11f), V(0.06f, 1.0f, 0.04f), e.Turn, Vector2.one * 0.5f);
            for (int i = 0; i < 3; i++) k.Box(Sf("concrete", "#B08A5C", 2), e.P(bx - 1.6f - (i % 2) * 0.1f, 0.22f + i / 2 * 0.36f, 0.35f + i % 2 * 0.5f), V(0.5f, 0.36f, 0.42f), e.Turn * Quaternion.Euler(0, i * 13, 0), Vector2.one * 0.5f);
            for (int i = 0; i < 2; i++) k.Dome(dark, e.P(bx + 1.35f + i * 0.4f, 0.03f, 0.4f + i * 0.25f), 0.3f, 0.45f, 9, 3);
        }

        /// Starts a block; finish it with CloseFronts.
        CityFronts OpenFronts(Rect area) { trunks.Clear(); var f = new CityFronts { Area = area, Frame = parcel }; if (parcel != null) parcel.Fronts.Add(f); else cityFronts.Add(f); return f; }

        GameObject CloseFronts(CityFronts f, Kit shell, string name)
        {
            var go = shell.Build(root, name, true, true);
            f.Far = f.FarKit.Build(go.transform, "Shop windows from afar", false, true);
            var glow = f.Glow.Build(go.transform, "Window light", false, true);
            foreach (var r in glow.GetComponentsInChildren<Renderer>()) { r.receiveShadows = false; r.gameObject.layer = 22; LampGlows.Add(r); }
            if (parcel == null) Sightline.Add(go);
            return go;
        }

        readonly System.Diagnostics.Stopwatch frontClock = new System.Diagnostics.Stopwatch();

        /// Puts shops out ahead of you, a few milliseconds at a time, and takes them in behind you.
        void FrontsLod(Vector3 cam)
        {
            CityFronts next = null; float best = 1e9f;
            foreach (var f in cityFronts)
            {
                float dx = PocketPet.Num.Max(f.Area.xMin - cam.x, cam.x - f.Area.xMax, 0), dz = PocketPet.Num.Max(f.Area.yMin - cam.z, cam.z - f.Area.yMax, 0);
                // How far over it you are: out of the city's own height at home, over its own street abroad, where a helicopter looks down on whole neighborhoods.
                float over = f.Frame == null ? Mathf.Max(0, cam.y - 30) : Mathf.Max(0, cam.y - f.Frame.At.y - 14) * 2, d = Mathf.Sqrt(dx * dx + dz * dz + over * over);
                if (!f.Ready && d < 130 && d < best) { best = d; next = f; }
                if (f.Near == null) continue;
                bool show = f.Ready && d < (f.Frame != null && Facade.Night ? 78 : 95);
                SwapNear(f.Near, f.Far, show);
                if (d > 210) { TakeIn(f); continue; }
                if (!show) continue;
                foreach (var i in f.Insides) { bool on = (i.transform.position - cam).sqrMagnitude < 46 * 46; if (i.activeSelf != on) i.SetActive(on); }
                foreach (var r in f.Shades) { bool on = (r.transform.position - cam).sqrMagnitude < 40 * 40; if (r.enabled != on) r.enabled = on; }
                foreach (var r in f.PartShades) { bool on = r.bounds.SqrDistance(cam) < 45 * 45; if (r.enabled != on) r.enabled = on; }
                // Out west a lot can be a hundred metres deep: its far side waits like the next block would. Petals, fruit and the like are smaller than a dot from 36 m.
                float deep = Facade.Night ? 78 : 95; foreach (var r in f.Parts8) { bool on = r.bounds.SqrDistance(cam) < deep * deep; if (r.enabled != on) r.enabled = on; }
                foreach (var r in f.Tiny) { bool on = r.bounds.SqrDistance(cam) < 36 * 36; if (r.enabled != on) r.enabled = on; }
                foreach (var l in f.Lamps) { bool on = (l.transform.position - cam).sqrMagnitude < 26 * 26; if (l.enabled != on) l.enabled = on; }
            }
            frontNext = next; frontNear = best < 60;
            if (jumped) while (frontNext != null && frontNear && !frontNext.Ready) PutOut(frontNext);
        }

        CityFronts frontNext; bool frontNear;       // the row being put up, and whether you're almost at it

        /// Every frame: a little more of the row of shops you're coming up to.
        public void FrontsTick()
        {
            if (frontNext == null) return;
            frontClock.Restart();
            while (!frontNext.Ready && frontClock.Elapsed.TotalMilliseconds < (frontNear ? 3 : 1.5)) PutOut(frontNext);
            if (frontNext.Ready) frontNext = null;
        }

        /// Every shop within reach of a spot at once, for tests that only stop for a picture.
        public void FrontsNow(Vector3 at)
        {
            foreach (var f in cityFronts.ToArray()) { float dx = PocketPet.Num.Max(f.Area.xMin - at.x, at.x - f.Area.xMax, 0), dz = PocketPet.Num.Max(f.Area.yMin - at.z, at.z - f.Area.yMax, 0); if (dx * dx + dz * dz < 95 * 95) while (!f.Ready) PutOut(f); }
        }

        /// One step more of a row: part of a shop's pattern, a shop, or part of the wall details.
        void PutOut(CityFronts f)
        {
            if (f.Putting == null) f.Putting = PutOutSteps(f, f.Made++);
            if (f.Frame == null) { if (!f.Putting.MoveNext()) f.Putting = null; return; }
            var was = Into(f.Frame);
            try { if (!f.Putting.MoveNext()) f.Putting = null; } finally { Back(was); }
            if (f.Ready) Attach(f);
        }

        IEnumerator PutOutSteps(CityFronts f, int i)
        {
            if (f.Near == null) { f.Near = new GameObject("City shops"); if (f.Frame == null) f.Near.transform.SetParent(root, false); f.Near.SetActive(false); }
            if (i < f.Shops.Count)
            {
                var (unit, at, turn) = f.Shops[i];
                while (!UnitStep(unit)) yield return null;
                var go = Object.Instantiate(unitMade[unit], f.Near.transform);
                go.transform.SetPositionAndRotation(at, turn);
                var shade = go.transform.Find("Front/Shade"); if (shade != null) f.Shades.Add(shade.GetComponent<Renderer>());
                var inside = go.transform.Find("Inside");
                if (inside != null) { f.Insides.Add(inside.gameObject); f.Lamps.AddRange(inside.GetComponentsInChildren<Light>(true)); inside.gameObject.SetActive(false); }
                yield break;
            }
            // Out on the big map eight walls' worth go into one piece: as many things to see, a third of the pieces to draw.
            int first = i - f.Shops.Count, batch = f.Frame != null ? 8 : 1; if (first % batch != 0) yield break;
            var k = new Kit { Chart = true }; var bits = f.Frame != null ? new Kit { Chart = true } : null;
            for (int n = first; n < first + batch && n < f.Details.Count; n++)
            {
                seating = f.Frame != null ? f.Seats : null; tiny = bits; try { f.Details[n](k); } finally { seating = null; tiny = null; }
                yield return null;
            }
            for (var steps = k.BuildSteps(f.Near.transform, "Wall parts", true, true); steps.MoveNext();) { f.Parts = k.Built.transform; yield return null; }
            f.Parts = null;
            OwnMeshes(f, k.Built.transform); if (f.Frame != null) { foreach (Transform t in k.Built.transform) if (t.name == "Shade") f.PartShades.Add(t.GetComponent<Renderer>()); else if (t.TryGetComponent<Renderer>(out var part)) f.Parts8.Add(part); }
            Reach.Sort(k.Built.transform);
            if (bits == null) yield break; yield return null;
            var small = bits.Build(f.Near.transform, "Tiny", false, true); OwnMeshes(f, small.transform); f.Tiny.AddRange(small.GetComponentsInChildren<Renderer>(true)); Reach.Sort(small.transform);
        }

        /// Where petals, fruit and the like go while a wall part of the big map is put up: a shape of its own that only shows close by. Anywhere else there's none.
        static Kit tiny;

        static void OwnMeshes(CityFronts f, Transform made) { foreach (var m in made.GetComponentsInChildren<MeshFilter>(true)) f.Own.Add(m.sharedMesh); }

        void TakeIn(CityFronts f)
        {
            if (f.Parts != null) OwnMeshes(f, f.Parts);     // half put out
            f.Parts = null; f.Putting = null;
            foreach (var m in f.Own) Object.Destroy(m);     // the shops' meshes are shared, these aren't
            // It's only gone at the end of the frame. Let go of it now: a piece of land freed in the same frame would take the shared shapes too.
            if (f.Frame != null) f.Near.transform.SetParent(null, false);
            Object.Destroy(f.Near);
            f.Near = null; f.Seats.Clear(); f.Own.Clear(); f.Insides.Clear(); f.Lamps.Clear(); f.Shades.Clear(); f.PartShades.Clear(); f.Parts8.Clear(); f.Tiny.Clear(); f.Made = 0;
            if (f.Far != null && !f.Far.activeSelf) f.Far.SetActive(true);
        }

        /// What's hidden behind buildings, and how far away towers shade each other.
        public readonly Horizon Sightline = new Horizon();
        readonly FarShade farShade = new FarShade();

        void HideBehind()
        {
            foreach (var b in CityBlocks) Sightline.Add(b.Near);
            foreach (var (go, _) in streetPatches) Sightline.Add(go);
            Sightline.Walls(Roofs);
        }

        /// Every frame, from where the camera is.
        public void SeeFrom(Vector3 eye)
        {
            if (eye.z < -5000) return;      // abroad
            Sightline.Look(eye);
            farShade.Tick(eye, Roofs);
        }

        // ---------- A block ----------

        /// Four buildings to a block, with alleys between them.
        void TowersOn(Rect inner, int k, int kind, float tall)
        {
            var land = Inset(inner, 1.5f); const float alley = 3.2f;
            var kit = new Kit { Chart = true }; var fronts = OpenFronts(inner);
            float hw = (land.width - alley) / 2, hh = (land.height - alley) / 2;
            var lots = new List<(Rect r, int streets)>();
            var nw = new Rect(land.xMin, land.yMax - hh, hw, hh); var ne = new Rect(land.xMax - hw, land.yMax - hh, hw, hh);
            var sw = new Rect(land.xMin, land.yMin, hw, hh); var se = new Rect(land.xMax - hw, land.yMin, hw, hh);
            if (kind == 2) { lots.Add((nw, 2 | 4)); lots.Add((se, 1 | 8)); lots.Add((sw, 1 | 4)); }
            else if (kind == 5) { lots.Add((nw, 2 | 4)); lots.Add((ne, 2 | 8)); }
            else { lots.Add((nw, 2 | 4)); lots.Add((ne, 2 | 8)); lots.Add((sw, 1 | 4)); lots.Add((se, 1 | 8)); }
            for (int n = 0; n < lots.Count; n++)
            {
                var (r, streets) = lots[n]; int seed = k * 5 + n * 3 + 1;
                int look = TallLooks[(k * 3 + n * (k % 2 == 0 ? 1 : 3)) % TallLooks.Length]; var s = LookOf(look);
                int floors = Mathf.RoundToInt((s.Low + seed * 7 % (s.High - s.Low + 1)) * tall);
                // The one on Market and 1st has the sniper's nest: a clear flat roof.
                bool nest = r.Overlaps(new Rect(452, -82, 18, 22)) || r.Overlaps(new Rect(470, -82, 18, 22));
                if (nest) { look = 1; floors = 9; }
                CityBuilding(kit, fronts, r, look, floors, streets, 0, seed, nest);
                ShadeFoot(kit, r);
            }
            CloseFronts(fronts, kit, "City towers " + k);
        }

        /// A row of older, lower buildings wall to wall along the street at the top or bottom of a block.
        void RowOn(Kit kit, CityFronts fronts, Rect inner, bool north, int k)
        {
            var land = Inset(inner, 1.5f); float deep = Mathf.Min(13, (land.height - 4) / 2);
            int count = Mathf.Max(1, Mathf.FloorToInt(land.width / 10.2f)); float wide = land.width / count;
            for (int i = 0; i < count; i++)
            {
                var r = new Rect(land.xMin + i * wide, north ? land.yMax - deep : land.yMin, wide, deep);
                int streets = north ? 2 : 1, joined = 0; if (i == 0) streets |= 4; else joined |= 4; if (i == count - 1) streets |= 8; else joined |= 8;
                int seed = k * 7 + i * 5 + (north ? 2 : 0), look = RowLooks[(k + i * 2 + (north ? 1 : 0)) % RowLooks.Length]; var s = LookOf(look);
                CityBuilding(kit, fronts, r, look, Mathf.Clamp(2 + seed * 3 % 4, 2, 5), streets, joined, seed);
                ShadeFoot(kit, r);
            }
        }
    }
}
