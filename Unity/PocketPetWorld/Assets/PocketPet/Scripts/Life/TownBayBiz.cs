using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay's businesses: eight shops with their own rooms and roof signs, the burger drive-in,
    /// the gym and the brewery. The towers and the big sites are in TownBayBig.cs.
    public partial class Town
    {
        class BayStoreLook
        {
            public int Look, Floors; public string Wall, Trim, Glass, Board; public float Tall = 3.5f;
            public (string name, string kind, string awning)[] Rooms;   // left, middle (the door), right
            public bool Tables;
        }

        /// Puts up a business on its block. Says no if the place is drawn elsewhere.
        bool BayPlace(BizSite s, Rect inner, bool north, int k)
        {
            switch (s.Id)
            {
                case "bank": BayBank(s, inner, north, k); return true;
                case "lumen": BayLumen(s, inner, north, k); return true;
                case "news": BayNews(s, inner, north, k); return true;
                case "hawks": BayArena(s, inner, north, k); return true;
                case "karts": BayKarts(s, inner, north, k); return true;
                case "logistics": BayFreight(s, inner, north, k); return true;
                case "keystone": BaySite(s, inner, north, k); return true;
                case "storage": BayStorage(s, inner, north, k); return true;
                case "bolt": BayBurger(s, inner, north, k); return true;
                case "gym": BayGym(s, inner, north, k); return true;
                case "brewery": BayBrewery(s, inner, north, k); return true;
                case "autobody": BayAutoBody(s, inner, north, k); return true;
                case "casino": BayCasino(s, inner, north, k); return true;
                default: if (s.Style != "store") return false; BayStore(s, inner, north, k); return true;
            }
        }

        static BayStoreLook StoreLook(string id) => id switch
        {
            "records" => new BayStoreLook { Look = 3, Floors = 2, Wall = "#51405C", Trim = "#A294B4", Glass = "#CDBFE6", Board = "#1E1626", Rooms = new[] { ("The Vinyl Vault", "vinyl", null), ("Neon Records", "vinyl", (string)null), ("Listening Room", "listen", null) } },
            "greenleaf" => new BayStoreLook { Look = 8, Floors = 1, Wall = "#DDE5D8", Trim = "#F4F7F0", Glass = "#C4DCC8", Board = "#1F5B38", Rooms = new[] { ("Grow & Garden", "flowers", (string)null), ("Greenleaf", "herb", null), ("Wellness Bar", "pharmacy", null) } },
            "pawn" => new BayStoreLook { Look = 10, Floors = 2, Wall = "#6B4632", Trim = "#C8AE78", Glass = "#D8CDB0", Board = "#2A1F14", Rooms = new[] { ("Loans & Gold", "gold", (string)null), ("Gold Coast Pawn", "gold", null), ("Guitars & Gear", "guitar", null) } },
            "pizza" => new BayStoreLook { Look = 0, Floors = 2, Wall = "#A9523B", Trim = "#EADFC8", Glass = "#CFDADA", Board = "#8E241C", Tables = true, Rooms = new[] { ("Slice Bar", "diner", "#C8382C"), ("Slice Society", "oven", "#C8382C"), ("The Back Room", "diner", "#C8382C") } },
            "flowers" => new BayStoreLook { Look = 9, Floors = 2, Wall = "#E9C9C8", Trim = "#FFF8F0", Glass = "#D3E0DC", Board = "#8C3A5C", Tables = true, Rooms = new[] { ("Garden Room", "flowers", "#E08FA8"), ("Bloom & Co.", "flowers", "#E08FA8"), ("Gift Shop", "toys", "#E08FA8") } },
            "spa" => new BayStoreLook { Look = 8, Floors = 2, Wall = "#D5E2DB", Trim = "#FFFFFF", Glass = "#C6DFD8", Board = "#3F6F64", Rooms = new[] { ("Hair & Nails", "salon", (string)null), ("Serenity Spa", "spa", null), ("The Quiet Room", "spa", null) } },
            "pets" => new BayStoreLook { Look = 9, Floors = 1, Wall = "#C4D9E8", Trim = "#FFFFFF", Glass = "#C6DBE4", Board = "#23588A", Rooms = new[] { ("Capybara Rescue", "capy", "#4F9BD9"), ("Paws & Claws", "pets", "#4F9BD9"), ("Bath & Brush", "salon", "#4F9BD9") } },
            _ => new BayStoreLook { Look = 10, Floors = 2, Wall = "#7A5440", Trim = "#D8C7A8", Glass = "#D0D4CC", Board = "#3A2417", Tables = true, Rooms = new[] { ("The Roastery", "roast", "#6B4226"), ("Daily Grind", "bakery", "#6B4226"), ("Reading Room", "books", "#6B4226") } },
        };

        /// A shop with the block to itself: a two or three storey house with three rooms on the street,
        /// a terrace on one side, the way to the parking lot on the other, old shops on the street behind.
        void BayStore(BizSite s, Rect inner, bool north, int seed)
        {
            var look = StoreLook(s.Id); var st = Tailored(look.Look, look.Wall, look.Trim, look.Glass, look.Tall);
            var b = new BayLot(inner, north, 3.4f) { F = OpenBay(inner) }; var k = b.K;
            const float half = 15, deep = 16; var foot = b.R(-half, half, 0, deep);
            var gaps = new (float, float)[3]; for (int i = 0; i < 3; i++) gaps[i] = ((i - 1) * 9.6f, 4.4f);
            BayGround(b, st, foot, half * 2, gaps, look.Board); BayBack(b, st, foot, seed);
            for (int i = 0; i < 3; i++)
            {
                var (name, kind, awning) = look.Rooms[i]; var shop = new MainShop { Name = name, Color = s.Color, Kind = kind, Frame = look.Board, Awning = awning }; string fitKind = kind; int sd = seed + i;
                BayShop(b, shop, (i - 1) * 9.6f, 4.4f, 0, sd, 0, (p, glass, inside, w) => BayFit(fitKind, p, glass, inside, w, sd, s.Color));
                BayName(b, (i - 1) * 9.6f, 3.62f, -0.09f, i == 1 ? s.Name.ToUpperInvariant() : name, i == 1 ? "#FFF3D8" : "#D9D2C4", i == 1 ? 8.2f : 6.4f, i == 1 ? 0.66f : 0.46f);
            }
            float tall = look.Floors * look.Tall; Shaft(k, st, foot, ShopTall, look.Floors, seed); float top = ShopTall + tall;
            BayCornice(b, st, foot, top, seed); ShadeFoot(k, foot); BayFile(foot, top + 1.2f);
            if (st.Masonry) { var e = b.Side(foot, 0); int fl = look.Floors; FileEscape(st, e, fl, seed, null); b.F.Details.Add(d => WallParts(d, st, e, fl, seed, e.Out)); }
            // The big sign on the roof, on its own steel legs.
            var roof = b.Pen(k, 0, 1.6f, 0, top + 0.7f); var steel = Pt("#33373C", 0.5f);
            foreach (float x in new[] { -1.6f, 1.6f }) { roof.Tube(steel, V(x, 0, 0.25f), V(x, 3.4f, 0.25f), 0.07f, 6); roof.Tube(steel, V(x, 0.1f, 1.9f), V(x, 2.6f, 0.3f), 0.05f, 5); }
            roof.Tube(steel, V(-1.6f, 1.2f, 0.25f), V(1.6f, 1.2f, 0.25f), 0.05f, 5); roof.Tube(steel, V(-1.6f, 0.2f, 0.25f), V(1.6f, 1.2f, 0.25f), 0.035f, 5);
            BayIcon(b.Pen(k, 0, 1.6f, 0, top + 3.0f), s.Id);
            BayDoor(s, b, 0, 0, foot);
            // The terrace on the left, the drive on the right.
            float side = b.X1 - half; var pave = Sf("slabs", "#BDB5A6");
            BayTerrace(b, -half - 1.2f, -half - side + 1.2f, 0, deep, s.Id, look.Tables, seed);
            float lot0 = deep + 3, lot1 = b.Deep - 1.5f - 13 - 2.5f; bool row = b.Deep > 60; if (!row) lot1 = b.Deep - 1.5f;
            var g = new Kit(); g.Ground(Look.Asphalt(), b.R(half + 3.4f, half + Mathf.Min(side - 1, 10.5f), -3.2f, lot0 + 0.2f), 0.028f); g.Ground(pave, b.R(-half, half, -3.2f, 0), 0.032f); g.Build(root, "Bay drive", false, true);
            BayParking(b.F, b.R(b.X0 + 2, b.X1 - 2, lot0, lot1), seed);
            if (row) RowOn(k, b.F, inner, !north, seed + 17);
            CloseFronts(b.F, k, s.Name);
        }

        /// The garden beside a shop: paving, clipped hedges, trees in beds, and tables if food is sold.
        void BayTerrace(BayLot b, float x1, float x0, float z0, float z1, string id, bool tables, int seed)
        {
            if (x1 - x0 < 5) return;
            var g = new Kit(); g.Ground(Sf(tables ? "brick" : "slabs", tables ? "#A6765C" : "#C4BCAD"), b.R(x0, x1, z0 - 2, z1), 0.034f); g.Build(root, "Terrace", false, true);
            float cx = (x0 + x1) / 2; string cloth = Site(id).Color;
            for (int i = 0; i < 3; i++) { float z = z0 + 1 + i * (z1 - z0 - 2) / 2; var at = b.W(x0 + 1.6f, 0, z); Plant(at, 3.2f, 6.5f + i % 2, seed + i); Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f)); }
            b.F.Details.Add(k =>
            {
                var p = b.Pen(k); var stone = Sf("ashlar", "#C9C1B1"); var wood = Sf("timber", "#8A6142"); var iron = Pt("#2B2E33", 0.5f);
                BayHedge(k, b.W(x0 + 0.4f, 0, z0 - 1.6f), b.W(x0 + 0.4f, 0, z1), 1.0f, 0.7f, seed); BayHedge(k, b.W(x0 + 0.8f, 0, z1 - 0.4f), b.W(x1 - 0.5f, 0, z1 - 0.4f), 1.0f, 0.7f, seed + 3);
                for (int i = 0; i < 3; i++) { float z = z0 + 1 + i * (z1 - z0 - 2) / 2; p.Box(stone, x0 + 1.6f, 0.2f, z, 1.6f, 0.4f, 1.6f); p.Box(Pt("#4A3A2C"), x0 + 1.6f, 0.41f, z, 1.3f, 0.03f, 1.3f); BayShrub(k, b.W(x0 + 2.0f, 0.4f, z + 0.4f), 0.34f, seed + i * 3); }
                // A pergola with string lights over the middle.
                float px0 = x0 + 3.2f, px1 = x1 - 0.5f;
                foreach (float z in new[] { z0 + 2, z1 - 3 }) foreach (float x in new[] { px0, px1 }) { p.Box(wood, x, 1.35f, z, 0.16f, 2.7f, 0.16f); p.Box(stone, x, 0.15f, z, 0.34f, 0.3f, 0.34f); }
                foreach (float x in new[] { px0, px1 }) p.Box(wood, x, 2.78f, (z0 + z1 - 1) / 2, 0.14f, 0.22f, z1 - z0 - 4, true);
                for (float z = z0 + 1.8f; z < z1 - 2.6f; z += 0.7f) p.Box(wood, (px0 + px1) / 2, 2.96f, z, px1 - px0 + 0.8f, 0.14f, 0.06f, true);
                var bulb = Shapes.Glow(Shapes.Hex("#FFE2A6")); for (float z = z0 + 2.4f; z < z1 - 3; z += 1.6f) for (float x = px0 + 0.4f; x < px1; x += 0.7f) { float sag = 0.22f * Mathf.Sin((x - px0) / (px1 - px0) * Mathf.PI); k.Dome(bulb, b.W(x, 2.66f - sag, z), 0.045f, 0.05f, 5, 2); }
                if (tables) for (int i = 0; i < 4; i++) BayTable(k, b.W(i % 2 == 0 ? px0 + 1.3f : px1 - 1.5f, 0.034f, z0 + 3.6f + i / 2 * 4.6f), i * 25, i % 2 == 0 ? cloth : null);
                else for (int i = 0; i < 2; i++)
                {
                    var q = b.Pen(k, cx + 0.6f, z0 + 4.2f + i * 5, i * 180); foreach (int e in new[] { -1, 1 }) { q.Box(iron, e * 0.8f, 0.22f, 0, 0.06f, 0.44f, 0.5f); q.Box(iron, e * 0.8f, 0.66f, 0.26f, 0.06f, 0.5f, 0.05f); }
                    for (int n = 0; n < 4; n++) q.Box(wood, 0, 0.46f, -0.18f + n * 0.13f, 1.9f, 0.04f, 0.1f, true); for (int n = 0; n < 3; n++) q.Box(wood, 0, 0.62f + n * 0.14f, 0.27f, 1.9f, 0.1f, 0.035f, true);
                }
                p.Box(iron, x1 - 0.6f, 0.6f, z0 - 1.4f, 0.05f, 1.2f, 0.05f); p.Box(Pt("#1F2A24"), x1 - 0.6f, 0.75f, z0 - 1.45f, 0.62f, 0.9f, 0.05f); p.Box(wood, x1 - 0.6f, 0.75f, z0 - 1.42f, 0.7f, 0.98f, 0.04f);
            });
        }

        /// The picture that says what a shop sells, standing on its roof: drawn round (0, 0) facing the street.
        static void BayIcon(Pen p, string id)
        {
            var k = p.K; Vector3 P(float x, float y, float z) => p.P(x, y, z); void Disc(Material m, float x, float y, float z, float r, float thick, int n = 32) => k.Tube(m, P(x, y, z), P(x, y, z - thick), r, n);
            Material neon(string h) => Shapes.Glow(Shapes.Hex(h));
            void Hoop(Material m, float x, float y, float z, float r, float t, int n = 28) { for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, c = (i + 1) * Mathf.PI * 2 / n; k.Tube(m, P(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, z), P(x + Mathf.Cos(c) * r, y + Mathf.Sin(c) * r, z), t, 6, false); } }
            switch (id)
            {
                case "records":
                    Disc(Pt("#121214", 0.8f), 0, 0, 0.1f, 2.2f, 0.14f, 40); for (int i = 0; i < 4; i++) Hoop(Pt("#3A3A40", 0.9f), 0, 0, -0.045f, 1.05f + i * 0.28f, 0.012f, 36);
                    Disc(neon("#D63AF9"), 0, 0, -0.02f, 0.78f, 0.05f); Disc(Pt("#F2E8D8"), 0, 0, -0.05f, 0.5f, 0.05f); Disc(Pt("#121214"), 0, 0, -0.08f, 0.09f, 0.05f, 12); Hoop(neon("#FF5AE0"), 0, 0, 0, 2.34f, 0.05f, 40);
                    k.Tube(Nickel, P(2.5f, 1.9f, -0.2f), P(1.75f, 0.2f, -0.2f), 0.06f, 8); k.Tube(Nickel, P(1.75f, 0.2f, -0.2f), P(1.0f, -0.55f, -0.18f), 0.06f, 8); Disc(Nickel, 2.5f, 1.9f, 0, 0.3f, 0.24f, 16); p.Box(Pt("#2A2A30"), 0.98f, -0.6f, -0.17f, 0.28f, 0.34f, 0.12f, true);
                    break;
                case "greenleaf":
                    foreach (var (m, w, d) in new[] { (Pt("#F2F6EF", 0.4f), 0.98f, 0.16f), (neon("#35C46B"), 0.78f, 0.22f) }) { p.Box(m, 0, 0, 0, w * 1.6f, 3.6f * (w + 0.1f), d, true); p.Box(m, 0, 0, 0, 3.6f * (w + 0.1f), w * 1.6f, d, true); }
                    for (int i = 0; i < 7; i++) { float a = (i - 3) * 0.52f + Mathf.PI / 2, l = 1.0f - Mathf.Abs(i - 3) * 0.14f; var tip = P(Mathf.Cos(a) * l, -0.25f + Mathf.Sin(a) * l, -0.13f); var mid = P(Mathf.Cos(a) * l * 0.5f, -0.25f + Mathf.Sin(a) * l * 0.5f, -0.13f); k.Tube(Pt("#F6FAF2", 0.4f), P(0, -0.25f, -0.13f), mid, 0.03f, 6, false, 0.13f); k.Tube(Pt("#F6FAF2", 0.4f), mid, tip, 0.13f, 6, false, 0.01f); }
                    k.Tube(Pt("#F6FAF2", 0.4f), P(0, -0.25f, -0.13f), P(0.1f, -0.85f, -0.13f), 0.035f, 5);
                    break;
                case "pawn":
                    var gold = Pt("#E0B53A", 0.9f); var bar = Pt("#8C6A1E", 0.7f); foreach (var (x, y) in new[] { (-1.25f, 0.5f), (1.25f, 0.5f), (0f, -0.75f) }) { k.Dome(gold, P(x, y, 0), 0.82f, 0.82f, 20, 7); k.Dome(gold, P(x, y, 0), 0.82f, -0.82f, 20, 7); k.Tube(bar, P(x, y + 0.75f, 0), P(x, 1.9f, 0), 0.06f, 6); }
                    k.Tube(bar, P(-1.7f, 1.9f, 0), P(1.7f, 1.9f, 0), 0.1f, 8); foreach (int e in new[] { -1, 1 }) k.Dome(gold, P(e * 1.75f, 1.8f, 0), 0.2f, 0.3f, 10, 3);
                    break;
                case "pizza":
                {
                    Vector3 A(float x, float y, float z) => P(x, y + 0.2f, z); var crust = Pt("#C98A45", 0.3f); var cheese = Pt("#F2C24B", 0.45f); var under = Pt("#B87A3A");
                    k.Tri(cheese, A(0, -2.2f, -0.16f), A(-1.55f, 1.35f, -0.16f), A(1.55f, 1.35f, -0.16f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(under, A(0, -2.2f, 0.16f), A(1.55f, 1.35f, 0.16f), A(-1.55f, 1.35f, 0.16f), Vector2.zero, Vector2.up, Vector2.right);
                    foreach (int e in new[] { -1, 1 }) { var a = A(0, -2.2f, -0.16f * e); var c = A(-e * 1.55f, 1.35f, -0.16f * e); var o = A(0, -2.2f, 0.16f * e); var d = A(-e * 1.55f, 1.35f, 0.16f * e); k.Quad(under, o, d, c, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    for (int i = 0; i < 9; i++) { float t = -1.65f + i * 0.41f; k.Dome(crust, A(t, 1.25f + 0.22f * (1 - t * t / 2.7f), 0), 0.32f, 0.42f, 9, 4); k.Dome(crust, A(t, 1.25f + 0.22f * (1 - t * t / 2.7f), 0), 0.32f, -0.2f, 9, 2); }
                    foreach (var (x, y, r) in new[] { (-0.62f, 0.72f, 0.32f), (0.55f, 0.85f, 0.32f), (0.12f, -0.1f, 0.3f), (-0.1f, -1.05f, 0.2f) }) { Disc(Pt("#B3271E", 0.5f), x, y + 0.2f, -0.15f, r, 0.06f, 18); Disc(Pt("#C9402F", 0.5f), x, y + 0.2f, -0.2f, r * 0.8f, 0.03f, 16); }
                    foreach (var (x, y, a) in new[] { (0f, 1.0f, 20f), (0.7f, 0.3f, 70f), (-0.45f, 0.1f, -30f) }) { var q = Quaternion.Euler(0, 0, a); k.Tube(Pt("#3F8F3E"), P(x, y + 0.2f, -0.2f), P(x + 0.3f * Mathf.Cos(a), y + 0.2f + 0.2f * Mathf.Sin(a), -0.2f), 0.06f, 5); }
                    foreach (var (x, l) in new[] { (-0.7f, 0.5f), (-0.25f, 0.9f), (0.45f, 0.7f) }) k.Tube(cheese, P(x, -0.55f - (0.7f - Mathf.Abs(x)) * 1.2f, 0), P(x, -0.55f - (0.7f - Mathf.Abs(x)) * 1.2f - l, 0), 0.09f, 6, true, 0.05f);
                    break;
                }
                case "flowers":
                    for (int f = 0; f < 3; f++)
                    {
                        float x = (f - 1) * 1.55f, y = f == 1 ? 0.7f : -0.1f, r = f == 1 ? 1.0f : 0.74f; var petal = Pt(new[] { "#F2C14E", "#E86A9A", "#B07CD8" }[f], 0.5f); var core = Pt(f == 1 ? "#F2C14E" : "#7A4A22", 0.4f);
                        for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; k.Tube(petal, P(x + Mathf.Cos(a) * r * 0.25f, y + Mathf.Sin(a) * r * 0.25f, -0.02f), P(x + Mathf.Cos(a) * r * 0.72f, y + Mathf.Sin(a) * r * 0.72f, -0.1f), r * 0.1f, 7, true, r * 0.24f); k.Dome(petal, P(x + Mathf.Cos(a) * r * 0.72f, y - r * 0.2f + Mathf.Sin(a) * r * 0.72f, -0.1f), r * 0.24f, r * 0.42f, 8, 3); }
                        Disc(core, x, y, 0.02f, r * 0.34f, 0.24f, 18); k.Tube(Pt("#3F7A3A"), P(x, y - r * 0.4f, 0.1f), P(x * 0.25f, -2.5f, 0.1f), 0.07f, 6); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#4E8F45"), P(x * 0.6f, -1.5f, 0.05f), P(x * 0.6f + e * 0.55f, -1.1f, -0.05f), 0.16f, 6, false, 0.01f);
                    }
                    p.Cyl(Sf("rooftile", "#B5623F", 3), 0, -2.6f, 0.1f, 0.42f, 0.8f, 16, 0.62f);
                    break;
                case "spa":
                    foreach (var (y, r, h) in new[] { (-1.9f, 1.35f, "#5E665F"), (-1.15f, 1.0f, "#7C857E"), (-0.55f, 0.7f, "#A3ABA3") }) { k.Dome(Pt(h, 0.5f), P(0, y + 0.3f, 0), r, 0.34f, 20, 4); k.Dome(Pt(h, 0.5f), P(0, y + 0.3f, 0), r, -0.34f, 20, 4); }
                    for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 7; i++) { float a = (i - 3) * (ring == 0 ? 0.42f : 0.36f) + Mathf.PI / 2, l = ring == 0 ? 1.75f : 1.35f; var m = Pt(ring == 0 ? "#E6A7BE" : "#F6D8E2", 0.5f); var b0 = P(0, 0.05f, ring * -0.12f); var md = P(Mathf.Cos(a) * l * 0.55f, 0.05f + Mathf.Sin(a) * l * 0.55f, ring * -0.16f - 0.05f); var tp = P(Mathf.Cos(a) * l, 0.05f + Mathf.Sin(a) * l, ring * -0.12f); k.Tube(m, b0, md, 0.06f, 7, false, 0.24f); k.Tube(m, md, tp, 0.24f, 7, false, 0.01f); }
                    k.Dome(neon("#FFE7A8"), P(0, 0.05f, -0.3f), 0.2f, 0.26f, 10, 3);
                    break;
                case "pets":
                    var paw = Pt("#F7F3EA", 0.4f); Disc(Pt("#2F7FC2", 0.5f), 0, 0, 0.1f, 2.15f, 0.12f, 40); Hoop(neon("#8FD0FF"), 0, 0, 0, 2.25f, 0.05f, 40);
                    Disc(paw, 0, -0.65f, -0.02f, 0.72f, 0.12f); Disc(paw, -0.45f, -0.85f, -0.02f, 0.5f, 0.12f, 20); Disc(paw, 0.45f, -0.85f, -0.02f, 0.5f, 0.12f, 20); foreach (var (x, y, r) in new[] { (-1.12f, 0.2f, 0.34f), (-0.42f, 0.8f, 0.38f), (0.42f, 0.8f, 0.38f), (1.12f, 0.2f, 0.34f) }) { Disc(paw, x, y, -0.02f, r, 0.12f, 20); Disc(paw, x * 1.03f, y + 0.16f, -0.02f, r * 0.85f, 0.12f, 20); }
                    break;
                default:
                    var cup = Pt("#F2EDE2", 0.6f); k.Cyl(cup, P(0, -1.6f, 0), 0.85f, 1.9f, 24, true, 0.5f, 1.25f); k.Cyl(Pt("#4A2A18", 0.7f), P(0, 0.2f, 0), 1.18f, 0.12f, 24); k.Cyl(cup, P(0, -1.78f, 0), 1.8f, 0.14f, 28, true, 0.5f, 1.95f);
                    for (int i = 0; i < 8; i++) { float a = -1.3f + i * 0.37f, c = a + 0.37f; k.Tube(cup, P(1.15f + Mathf.Cos(a) * 0.62f, -0.6f + Mathf.Sin(a) * 0.62f, 0), P(1.15f + Mathf.Cos(c) * 0.62f, -0.6f + Mathf.Sin(c) * 0.62f, 0), 0.13f, 7, false); }
                    k.Cyl(Pt("#6B4226"), P(0, -1.0f, 0), 1.03f, 0.7f, 24, false, 0.5f, 1.17f);
                    for (int s = 0; s < 3; s++) for (int i = 0; i < 7; i++) { float t = i * 0.24f, u = t + 0.24f, x = (s - 1) * 0.5f; k.Tube(neon("#FFF4E0"), P(x + Mathf.Sin(t * 4.2f + s) * 0.14f, 0.6f + t, 0), P(x + Mathf.Sin(u * 4.2f + s) * 0.14f, 0.6f + u, 0), 0.05f, 6, false); }
                    break;
            }
        }

        /// What stands in the shops of Silver Bay that Main Street has none of. The room runs from
        /// the glass at z 0.2 to its back wall at 4.4, w to each side.
        static void BayFit(string kind, Pen p, Kit glass, Transform inside, float w, int seed, string color)
        {
            var k = p.K; const float back = 4.4f; Pen At(float x, float z, float yaw = 0, float y = 0.035f) => new Pen(k, x, z, yaw, y); Material neon(string h) => Shapes.Glow(Shapes.Hex(h));
            switch (kind)
            {
                case "vinyl":
                    for (int i = 0; i < 3; i++) BayBin(At(-w + 1.7f + i * (w * 2 - 3.4f) / 2, 2.0f), seed + i);
                    for (int r = 0; r < 2; r++) for (int i = 0; i < 9; i++) { float x = -w + 0.8f + i * (w * 2 - 1.6f) / 8, y = 1.55f + r * 0.62f; k.Box(Pt(Goods[(i * 3 + r + seed) % 8], 0.4f), V(x, y, back - 0.03f), V(0.5f, 0.5f, 0.03f), 0, 0.5f, true, true); k.Tube(Pt(Spines[(i + r * 2) % 8], 0.4f), V(x, y, back - 0.045f), V(x, y, back - 0.055f), 0.15f, 14); }
                    k.Box(neon(color), V(0, 3.0f, back - 0.05f), V(w * 1.6f, 0.05f, 0.04f), 0, 0.5f, true, true); k.Box(neon("#35D0FF"), V(0, 1.2f, back - 0.05f), V(w * 1.6f, 0.04f, 0.04f), 0, 0.5f, true, true);
                    Till(At(w - 1.2f, 3.4f), 1.5f, "#2A2030", color);
                    break;
                case "listen":
                    for (int i = 0; i < 3; i++)
                    {
                        var q = At(-w + 1.7f + i * (w * 2 - 3.4f) / 2, 3.6f); q.Box(Wood("#5A3E2C"), 0, 0.42f, 0, 1.5f, 0.8f, 0.5f); q.Box(Pt("#C9C4BA", 0.6f), 0, 0.88f, 0, 0.6f, 0.1f, 0.4f); q.Cyl(Pt("#141416", 0.8f), -0.05f, 0.93f, 0, 0.17f, 0.012f, 20); q.Tube(Nickel, V(0.2f, 0.96f, 0.12f), V(0.05f, 0.96f, -0.06f), 0.008f);
                        foreach (int e in new[] { -1, 1 }) { q.Box(Pt("#1C1A1C", 0.4f), e * 0.55f, 1.12f, 0, 0.3f, 0.6f, 0.3f); k.Tube(Pt("#8C8C92", 0.5f), q.P(e * 0.55f, 1.02f, -0.15f), q.P(e * 0.55f, 1.02f, -0.17f), 0.1f, 14); k.Tube(Pt("#C9A24B", 0.6f), q.P(e * 0.55f, 1.26f, -0.15f), q.P(e * 0.55f, 1.26f, -0.17f), 0.05f, 12); }
                        BayArmchair(At(-w + 1.7f + i * (w * 2 - 3.4f) / 2, 2.0f, 180), new[] { "#8E3B5A", "#2F5D73", "#B8792E" }[i]);
                    }
                    k.Box(Sf("carpet", "#6B2F4F"), V(0, 0.045f, 2.2f), V(w * 1.5f, 0.02f, 2.2f)); k.Box(neon("#D63AF9"), V(0, 2.7f, back - 0.05f), V(w * 1.5f, 0.06f, 0.04f), 0, 0.5f, true, true);
                    break;
                case "herb":
                    foreach (int e in new[] { -1, 1 }) { var q = At(e * 2.3f, 2.7f); q.Box(Wood("#C9A878"), 0, 0.42f, 0, 3.0f, 0.8f, 0.6f); glass.Box(Pane, q.P(0, 0.98f, 0), V(2.9f, 0.3f, 0.55f), 0, 0.5f); for (int i = 0; i < 9; i++) { q.Cyl(Pt("#DCE7DA", 0.8f), -1.3f + i * 0.32f, 0.83f, 0, 0.08f, 0.16f, 10); q.Cyl(Pt(new[] { "#4E7F3E", "#6A8F45", "#7A5A8C" }[i % 3], 0.2f), -1.3f + i * 0.32f, 0.84f, 0, 0.07f, 0.1f, 10); q.Cyl(Pt("#2A2C2A"), -1.3f + i * 0.32f, 0.99f, 0, 0.082f, 0.03f, 10); } }
                    for (int i = 0; i < 4; i++) Shelf(new Pen(k, -w + 1.4f + i * (2 * w - 2.8f) / 3, back - 0.25f), 2.0f, 2.2f, new[] { "#E9EFE4", "#5FA06A", "#C9A878", "#2E6B45" }, seed + i, 2, "#C9A878");
                    k.Box(neon("#58E08A"), V(0, 2.72f, back - 0.06f), V(0.9f, 0.24f, 0.05f), 0, 0.5f, true, true); k.Box(neon("#58E08A"), V(0, 2.72f, back - 0.06f), V(0.24f, 0.9f, 0.05f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Fern(new Pen(k, e * (w - 0.5f), 1.3f, 30, 0.5f), 1.2f);
                    break;
                case "gold":
                    for (int i = 0; i < 3; i++) { var q = At(-w + 1.7f + i * (w * 2 - 3.4f) / 2, 2.4f); q.Box(Wood("#4A2F1E"), 0, 0.4f, 0, 2.2f, 0.76f, 0.6f); q.Box(Sf("carpet", "#22304A"), 0, 0.79f, 0, 2.1f, 0.02f, 0.54f); glass.Box(Pane, q.P(0, 0.95f, 0), V(2.15f, 0.28f, 0.58f), 0, 0.5f); for (int n = 0; n < 12; n++) k.Tube(Pt(n % 3 == 0 ? "#DDE4EA" : "#E0B53A", 0.9f), q.P(-0.95f + n % 6 * 0.38f, 0.8f, n / 6 * 0.24f - 0.12f), q.P(-0.95f + n % 6 * 0.38f, 0.84f, n / 6 * 0.24f - 0.12f), n % 2 == 0 ? 0.05f : 0.07f, 12); }
                    for (int i = 0; i < 12; i++) k.Tube(Pt("#C9A24B", 0.7f), V(-1.5f + i * 0.27f, 0.9f, 3.4f), V(-1.5f + i * 0.27f, 2.4f, 3.4f), 0.015f, 5, false); Till(At(0, 3.5f), 3.2f, "#4A2F1E", color);
                    for (int i = 0; i < 5; i++) { float x = -w + 1 + i * 1.8f; k.Box(Pt("#B8862E", 0.7f), V(x, 2.3f, back - 0.04f), V(0.9f, 0.7f, 0.05f), 0, 0.5f, true, true); k.Box(Pt(Goods[(i + seed) % 8], 0.3f), V(x, 2.3f, back - 0.075f), V(0.75f, 0.55f, 0.02f), 0, 0.5f, true, true); }
                    { var q = At(w - 0.9f, 3.7f, 90); q.Box(Pt("#3D4349", 0.6f), 0, 0.75f, 0, 1.0f, 1.5f, 0.9f); k.Tube(Nickel, q.P(0.1f, 0.9f, -0.45f), q.P(0.1f, 0.9f, -0.53f), 0.16f, 16); for (int i = 0; i < 3; i++) k.Tube(Nickel, q.P(0.1f, 0.9f, -0.52f), q.P(0.1f + Mathf.Cos(i * 2.1f) * 0.24f, 0.9f + Mathf.Sin(i * 2.1f) * 0.24f, -0.52f), 0.015f, 5); }
                    break;
                case "guitar":
                    for (int i = 0; i < 8; i++)
                    {
                        float x = -w + 0.8f + i * (w * 2 - 1.6f) / 7, y = 1.75f; var body = Pt(new[] { "#B5381F", "#E0A33A", "#1C1E22", "#3A6F9A", "#8A4B22" }[i % 5], 0.8f); var neck = Wood("#5A3A22");
                        k.Tube(body, V(x, y, back - 0.03f), V(x, y, back - 0.1f), 0.19f, 16); k.Tube(body, V(x, y + 0.24f, back - 0.03f), V(x, y + 0.24f, back - 0.1f), 0.145f, 14); k.Tube(Pt("#141414"), V(x, y + 0.1f, back - 0.1f), V(x, y + 0.1f, back - 0.105f), 0.05f, 12); k.Box(neck, V(x, y + 0.68f, back - 0.1f), V(0.055f, 0.8f, 0.03f)); k.Box(neck, V(x, y + 1.13f, back - 0.1f), V(0.1f, 0.18f, 0.03f));
                    }
                    for (int i = 0; i < 4; i++) { var q = At(-w + 1.3f + i * 1.5f, 3.6f, i * 4 - 6); q.Box(Pt("#1A1B1E", 0.3f), 0, 0.35f, 0, 0.8f, 0.68f, 0.4f); q.Box(Sf("weave", "#5A5148"), 0, 0.28f, -0.205f, 0.7f, 0.46f, 0.01f); q.Box(Nickel, 0, 0.6f, -0.205f, 0.7f, 0.1f, 0.01f); }
                    { var red = Pt("#A8231E", 0.8f); var q = At(w - 1.7f, 2.6f, 25); k.Tube(red, q.P(0, 0.3f, -0.18f), q.P(0, 0.3f, 0.2f), 0.28f, 18); foreach (int e in new[] { -1, 1 }) { q.Cyl(red, e * 0.24f, 0.62f, -0.05f, 0.15f, 0.2f, 14); q.Cyl(Pt("#EDE8DC"), e * 0.24f, 0.82f, -0.05f, 0.15f, 0.01f, 14); q.Tube(Nickel, V(e * 0.6f, 0, 0.1f), V(e * 0.6f, 1.0f, 0.1f), 0.012f); q.Cyl(Pt("#D9B24A", 0.9f), e * 0.6f, 1.0f, 0.1f, 0.22f, 0.02f, 16, 0.05f); } q.Cyl(red, -0.55f, 0.35f, -0.3f, 0.18f, 0.24f, 14); }
                    break;
                case "oven":
                    {
                        var q = At(-1.2f, 3.5f); var brick = Sf("brick", "#A85A3E", 2); q.Box(brick, 0, 0.55f, 0, 2.6f, 1.1f, 1.6f); k.Dome(Sf("mosaic", "#C8382C", 2), q.P(0, 1.1f, 0.05f), 1.15f, 1.0f, 22, 6); q.Box(brick, 0, 1.35f, -0.85f, 1.2f, 0.62f, 0.5f); q.Box(Pt("#120C0A"), 0, 1.33f, -1.105f, 0.8f, 0.42f, 0.01f); q.Box(neon("#FF8A2E"), 0, 1.22f, -1.112f, 0.62f, 0.16f, 0.005f, true); q.Cyl(Pt("#2B2B2E"), 0, 1.95f, 0.2f, 0.14f, 1.5f, 10);
                        for (int i = 0; i < 9; i++) k.Tube(Wood("#8A6142"), q.P(-0.9f + i % 5 * 0.13f, 0.14f + i / 5 * 0.12f, -0.82f), q.P(-0.9f + i % 5 * 0.13f, 0.14f + i / 5 * 0.12f, -0.4f), 0.055f, 7);
                        Till(At(2.6f, 3.2f), 2.6f, "#4A2A1C", color); Case(At(w - 1.8f, 2.3f), glass, 2.2f, false, seed); for (int i = 0; i < 6; i++) k.Box(Pt("#EADFC8"), V(-w + 0.8f, 0.9f + i * 0.06f, 3.6f), V(0.42f, 0.05f, 0.42f), i * 5); k.Box(Wood("#6B4630"), V(-w + 0.8f, 0.45f, 3.6f), V(0.8f, 0.86f, 0.8f));
                        for (int i = 0; i < 2; i++) { var t = At(-w + 1.3f + i * 2.2f, 1.7f); RoundTable(t, "#C8382C"); foreach (int e in new[] { -1, 1 }) Chair(At(-w + 1.3f + i * 2.2f + e * 0.62f, 1.7f, -e * 90), "#3A2A20", Pt("#2B2B2E")); }
                    }
                    break;
                case "spa":
                    for (int i = 0; i < 3; i++) { var q = At(-w + 1.5f + i * 2.5f, 2.9f, 0); q.Box(Wood("#9C7A56"), 0, 0.3f, 0, 0.8f, 0.5f, 2.0f); q.Box(Sf("weave", "#F2EFE6"), 0, 0.62f, 0, 0.84f, 0.14f, 2.05f); q.Box(Sf("weave", "#7FB8A8"), 0, 0.7f, -0.55f, 0.86f, 0.04f, 0.6f); q.Tube(Sf("weave", "#FFFFFF"), V(-0.3f, 0.76f, 0.75f), V(0.3f, 0.76f, 0.75f), 0.09f, 10); for (int n = 0; n < 4; n++) q.Cyl(Pt("#4A4F4C", 0.6f), 0.12f, 0.72f, -0.3f + n * 0.2f, 0.05f, 0.025f, 8); }
                    for (int i = 0; i < 9; i++) k.Tube(Sf("timber", "#8FA05A"), V(-w + 0.4f + i * 0.16f, 0.4f, back - 0.2f), V(-w + 0.4f + i * 0.16f, 2.4f + i % 3 * 0.2f, back - 0.2f), 0.035f, 6); foreach (int e in new[] { -1, 1 }) Fern(new Pen(k, e * (w - 0.5f), 1.4f, 20, 0.5f), 1.3f);
                    { var q = At(w - 1.3f, 3.3f); k.Cyl(Sf("ashlar", "#A9ADA6", 2), q.P(0, 0, 0), 0.7f, 0.5f, 22); k.Disc(Pt("#5FA8B0", 0.95f), q.P(0, 0.5f, 0), 0.6f, 22); for (int i = 0; i < 5; i++) k.Dome(neon("#FFD79A"), q.P(Mathf.Cos(i * 1.26f) * 0.62f, 0.52f, Mathf.Sin(i * 1.26f) * 0.62f), 0.04f, 0.07f, 6, 2); }
                    break;
                case "pets":
                    for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++)
                    {
                        var q = At(-w + 0.9f + i * 1.12f, back - 0.4f, 0, 0.35f + r * 1.05f); q.Box(Pt("#E9EEF2", 0.4f), 0, -0.03f, 0, 1.06f, 0.06f, 0.76f, true); q.Box(Pt("#E9EEF2", 0.4f), 0, 0.47f, 0.37f, 1.06f, 0.94f, 0.03f); q.Box(Pt("#E9EEF2", 0.4f), 0.52f, 0.47f, 0, 0.03f, 0.94f, 0.76f);
                        for (int n = 0; n < 9; n++) q.Tube(Nickel, V(-0.46f + n * 0.115f, 0, -0.37f), V(-0.46f + n * 0.115f, 0.92f, -0.37f), 0.008f, 4); BayPup(new Pen(k, q.At.x, q.At.z, 180 + i * 25 - 60, q.At.y), new[] { "#C99A62", "#4A3A2E", "#E6DDCB", "#8C8C90" }[(i + r) % 4], 0.62f + i % 3 * 0.1f); q.Box(Sf("weave", Goods[(i + r) % 8]), 0, 0.03f, 0.05f, 0.8f, 0.05f, 0.5f);
                    }
                    Till(At(w - 1.4f, 3.0f), 1.9f, "#C9A878", color); for (int i = 0; i < 4; i++) k.Box(Pt(Goods[(i + 1) % 8], 0.3f), V(w - 0.5f, 0.25f + i % 2 * 0.42f, 1.2f + i / 2 * 0.5f), V(0.6f, 0.4f, 0.4f), i * 6);
                    for (int i = 0; i < 3; i++) { glass.Box(Pane, V(-w + 0.9f + i * 1.3f, 1.15f, 1.5f), V(1.1f, 0.6f, 0.45f)); k.Box(Pt("#2F8FB0", 0.9f), V(-w + 0.9f + i * 1.3f, 1.1f, 1.5f), V(1.06f, 0.46f, 0.4f)); k.Box(Wood("#5A4636"), V(-w + 0.9f + i * 1.3f, 0.43f, 1.5f), V(1.15f, 0.82f, 0.5f)); for (int n = 0; n < 4; n++) k.Box(Pt("#FF8A2E", 0.6f), V(-w + 0.55f + i * 1.3f + n * 0.22f, 1.0f + n % 3 * 0.1f, 1.295f), V(0.09f, 0.05f, 0.01f)); }
                    break;
                case "capy":
                    k.Box(Sf("grass", "#6E9A4A"), V(-0.6f, 0.06f, 2.8f), V(w * 1.6f, 0.05f, 2.9f)); k.Disc(Pt("#4C93A8", 0.95f), V(1.3f, 0.1f, 2.9f), 1.15f, 24); k.Ring(Sf("ashlar", "#A9A294", 2), V(1.3f, 0.03f, 2.9f), 1.25f, 0.14f, 24);
                    for (int i = 0; i < 4; i++) BayCapy(At(-w + 1.4f + i * 1.35f, 2.2f + i % 2 * 1.2f, i * 80 + 20, i == 2 ? 0.0f : 0.08f), 0.9f + i % 2 * 0.2f); BayCapy(At(1.3f, 2.9f, 160, -0.12f), 1);
                    for (float x = -w + 0.3f; x < w * 0.72f; x += 0.35f) k.Box(Wood("#C9A878"), V(x, 0.4f, 1.25f), V(0.09f, 0.75f, 0.03f)); foreach (float y in new[] { 0.25f, 0.6f }) k.Box(Wood("#B08D5E"), V(-0.6f, y, 1.28f), V(w * 1.66f, 0.08f, 0.04f), 0, 0.5f, true, true); foreach (float x in new[] { -w + 0.6f, 0.1f, w - 0.7f }) Fern(new Pen(k, x, back - 0.5f, x * 40, 0.1f), 1.7f);
                    k.Box(Wood("#A9824F"), V(-w + 1.6f, 0.5f, back - 0.5f), V(1.7f, 0.9f, 0.7f)); k.Box(Pt("#1C1410"), V(-w + 1.6f, 0.35f, back - 0.86f), V(0.8f, 0.6f, 0.02f));
                    break;
                case "roast":
                    {
                        var q = At(-1.6f, 3.2f, 15); var red = Pt("#8E2A20", 0.7f); k.Tube(red, q.P(-0.7f, 1.15f, 0), q.P(0.6f, 1.15f, 0), 0.62f, 24); k.Tube(Pt("#C9A24B", 0.8f), q.P(-0.74f, 1.15f, 0), q.P(-0.7f, 1.15f, 0), 0.64f, 24); q.Box(Pt("#26282B", 0.5f), 0, 0.3f, 0, 1.3f, 0.6f, 0.9f); q.Cyl(red, 0.1f, 1.75f, 0, 0.12f, 0.35f, 14, 0.38f); q.Cyl(Nickel, 0.5f, 1.7f, 0.2f, 0.12f, 1.6f, 10);
                        q.Cyl(Pt("#26282B", 0.5f), -1.35f, 0.45f, 0, 0.6f, 0.2f, 24); q.Cyl(Pt("#4A2A18", 0.3f), -1.35f, 0.62f, 0, 0.55f, 0.04f, 24); q.Tube(Nickel, V(-1.85f, 0.7f, 0), V(-0.85f, 0.7f, 0), 0.02f); q.Cyl(Pt("#26282B"), -1.35f, 0, 0, 0.1f, 0.45f, 8);
                        for (int i = 0; i < 8; i++) { var z = At(w - 0.8f - i % 4 * 0.8f, 3.6f, i * 13, 0.035f + i / 4 * 0.36f); k.Dome(Sf("weave", "#B79A6B"), z.P(0, 0, 0), 0.38f, 0.42f, 10, 3); z.Box(Pt("#5A3A22"), 0, 0.2f, -0.35f, 0.3f, 0.16f, 0.02f); }
                        for (int i = 0; i < 3; i++) Shelf(new Pen(k, w - 1.3f - i * 2.1f, back - 0.25f, 0, 0.9f), 1.9f, 1.5f, new[] { "#6B4226", "#C9A878", "#2E4A3C", "#E9E0CE" }, seed + i, 0, "#7A5A3E");
                    }
                    break;
                case "gym-iron":
                    k.Box(Pt("#26282B", 0.2f), V(0, 0.05f, 2.4f), V(w * 1.95f, 0.03f, 4)); for (int i = 0; i < 2; i++)
                    {
                        var q = At(-2.2f + i * 4.4f, 2.6f); var iron = Pt("#1F2226", 0.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) q.Box(iron, e * 0.65f, 1.15f, f * 0.6f, 0.08f, 2.3f, 0.08f); foreach (int f in new[] { -1, 1 }) q.Box(iron, 0, 2.28f, f * 0.6f, 1.38f, 0.08f, 0.08f, true); foreach (int e in new[] { -1, 1 }) q.Box(iron, e * 0.65f, 2.28f, 0, 0.08f, 0.08f, 1.2f, true);
                        k.Tube(Nickel, q.P(-1.1f, 1.35f, -0.66f), q.P(1.1f, 1.35f, -0.66f), 0.018f, 8); foreach (int e in new[] { -1, 1 }) for (int n = 0; n < 3; n++) k.Tube(Pt(n == 1 ? "#C8322E" : "#17181A", 0.3f), q.P(e * (0.82f + n * 0.07f), 1.35f, -0.66f), q.P(e * (0.87f + n * 0.07f), 1.35f, -0.66f), 0.225f - n * 0.03f, 18);
                        q.Box(Pt("#8E1F24", 0.4f), 0, 0.46f, -0.3f, 0.32f, 0.1f, 1.2f, true); q.Box(iron, 0, 0.2f, -0.3f, 0.08f, 0.4f, 1.0f);
                    }
                    for (int r = 0; r < 2; r++) { k.Box(Pt("#2A2D31", 0.5f), V(0, 0.5f + r * 0.4f, back - 0.3f), V(w * 1.5f, 0.05f, 0.35f), 0, 0.5f, true, true); for (int i = 0; i < 14; i++) { float x = -w * 0.7f + i * w * 0.108f; foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#17181A", 0.4f), V(x + e * 0.07f, 0.6f + r * 0.4f, back - 0.3f), V(x + e * 0.14f, 0.6f + r * 0.4f, back - 0.3f), 0.055f + i * 0.002f, 8); k.Tube(Nickel, V(x - 0.07f, 0.6f + r * 0.4f, back - 0.3f), V(x + 0.07f, 0.6f + r * 0.4f, back - 0.3f), 0.014f, 5, false); } } k.Box(Pt("#C5D3DA", 0.98f), V(0, 2.0f, back - 0.03f), V(w * 1.8f, 1.5f, 0.02f));
                    break;
                case "gym-run":
                    for (int i = 0; i < 5; i++) { var q = At(-w + 1.1f + i * 1.6f, 2.0f, 180); q.Box(Pt("#26282B", 0.4f), 0, 0.12f, 0, 0.75f, 0.16f, 1.7f); q.Box(Pt("#101113", 0.2f), 0, 0.21f, -0.05f, 0.5f, 0.015f, 1.5f); foreach (int e in new[] { -1, 1 }) { q.Tube(Nickel, V(e * 0.34f, 0.2f, 0.6f), V(e * 0.34f, 1.25f, 0.75f), 0.03f); q.Tube(Nickel, V(e * 0.34f, 1.1f, 0.72f), V(e * 0.34f, 1.05f, 0.1f), 0.022f); } q.Box(Pt("#1A1C1F", 0.5f), 0, 1.32f, 0.76f, 0.74f, 0.34f, 0.06f, true); q.Box(neon("#4FC3FF"), 0, 1.34f, 0.725f, 0.42f, 0.2f, 0.005f, true); }
                    for (int i = 0; i < 4; i++) { var q = At(-w + 1.3f + i * 1.8f, 3.7f, 180); k.Tube(Pt("#C8322E", 0.5f), q.P(-0.05f, 0.42f, 0.42f), q.P(0.05f, 0.42f, 0.42f), 0.3f, 18); q.Tube(Pt("#26282B"), V(0, 0.4f, 0.4f), V(0, 0.95f, -0.25f), 0.035f); q.Box(Pt("#17181A"), 0, 0.98f, -0.27f, 0.22f, 0.07f, 0.28f); q.Tube(Pt("#26282B"), V(0, 0.5f, 0.35f), V(0, 1.1f, 0.5f), 0.035f); q.Tube(Pt("#17181A"), V(-0.24f, 1.1f, 0.42f), V(0.24f, 1.1f, 0.42f), 0.025f); }
                    break;
                case "gym-ring":
                    {
                        var q = At(0, 2.5f); q.Box(Pt("#1D2430", 0.3f), 0, 0.28f, 0, 4.4f, 0.5f, 3.2f); q.Box(Sf("weave", "#C9CDD2"), 0, 0.55f, 0, 4.3f, 0.04f, 3.1f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { q.Cyl(Pt("#8D9399", 0.6f), e * 2.05f, 0.55f, f * 1.45f, 0.05f, 1.25f, 8); q.Box(Pt(e * f > 0 ? "#C8322E" : "#2D5FB0", 0.4f), e * 1.97f, 1.2f, f * 1.38f, 0.2f, 1.0f, 0.2f); }
                        for (int r = 0; r < 3; r++) { float y = 0.95f + r * 0.35f; var m = Pt(new[] { "#C8322E", "#EDEDED", "#2D5FB0" }[r], 0.4f); foreach (int f in new[] { -1, 1 }) { q.Tube(m, V(-2, y, f * 1.42f), V(2, y, f * 1.42f), 0.02f, 5); q.Tube(m, V(f * 2, y, -1.42f), V(f * 2, y, 1.42f), 0.02f, 5); } }
                        foreach (int e in new[] { -1, 1 }) { k.Tube(Pt("#8D9399"), V(e * 3.4f, 2.5f, 2.8f), V(e * 3.4f, 3.4f, 2.8f), 0.012f, 4, false); k.Tube(Pt(e < 0 ? "#8E1F24" : "#1A1B1E", 0.5f), V(e * 3.4f, 1.1f, 2.8f), V(e * 3.4f, 2.5f, 2.8f), 0.2f, 16); }
                    }
                    break;
                case "tap":
                    {
                        Till(At(0.4f, 3.0f), 5.4f, "#5A3A22", color); for (int i = 0; i < 6; i++) Stool(At(-2.0f + i * 0.95f, 2.2f), "#2B2320"); k.Box(Pt("#B87333", 0.8f), V(0.4f, 1.55f, 3.9f), V(4.6f, 0.16f, 0.16f), 0, 0.5f, true, true); for (int i = 0; i < 12; i++) { k.Tube(Nickel, V(-1.7f + i * 0.38f, 1.5f, 3.82f), V(-1.7f + i * 0.38f, 1.4f, 3.7f), 0.016f, 5); k.Tube(Pt(Goods[i % 8], 0.5f), V(-1.7f + i * 0.38f, 1.6f, 3.8f), V(-1.7f + i * 0.38f, 1.85f, 3.76f), 0.022f, 6); }
                        for (int i = 0; i < 3; i++) Chalkboard(k, inside, V(-1.4f + i * 1.8f, 2.5f, back - 0.05f), 1.6f, 0.8f, i, new[] { "On tap", "Seasonal", "Bites" }[i]); for (int i = 0; i < 4; i++) BayBarrel(At(-w + 0.6f + i % 2 * 0.75f, 3.6f - i / 2 * 0.75f), 0.34f, 0.95f);
                    }
                    break;
            }
        }

        static void BayBin(Pen p, int seed)
        {
            var wood = Wood("#6B4630"); p.Box(wood, 0, 0.45f, 0, 2.2f, 0.08f, 0.8f, true); foreach (int e in new[] { -1, 1 }) { p.Box(wood, e * 1.1f, 0.5f, 0, 0.05f, 1.0f, 0.84f); p.Box(wood, 0, 0.75f, e * 0.41f, 2.2f, 0.5f, 0.04f); }
            for (int c = 0; c < 5; c++) for (int i = 0; i < 9; i++) p.K.Box(Pt(Goods[(c * 5 + i * 3 + seed) % 8], 0.35f), p.P(-0.86f + c * 0.43f, 0.82f + i % 3 * 0.015f, -0.3f + i * 0.075f), V(0.38f, 0.38f, 0.02f), p.Turn * Quaternion.Euler(12, 0, 0), Vector2.one, true);
            for (int c = 0; c < 4; c++) p.Box(wood, -0.645f + c * 0.43f, 0.8f, 0, 0.02f, 0.36f, 0.78f);
        }

        static void BayArmchair(Pen p, string hex)
        {
            var m = Sf("weave", hex); p.Box(m, 0, 0.3f, 0, 0.8f, 0.28f, 0.75f); p.Box(m, 0, 0.62f, 0.32f, 0.8f, 0.7f, 0.18f); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * 0.42f, 0.42f, 0, 0.16f, 0.46f, 0.78f); foreach (int f in new[] { -1, 1 }) p.Cyl(Pt("#3A2A1E"), e * 0.38f, 0, f * 0.32f, 0.03f, 0.16f, 6); }
        }

        static void BayBarrel(Pen p, float r, float h)
        {
            var wood = Sf("timber", "#8A5E3A", 0.8f); var hoop = Pt("#3B3F44", 0.6f); p.Cyl(wood, 0, 0, 0, r * 0.84f, h / 2, 14, r); p.Cyl(wood, 0, h / 2, 0, r, h / 2, 14, r * 0.84f); foreach (float y in new[] { 0.08f, 0.32f, 0.64f, 0.88f }) p.K.Ring(hoop, p.P(0, h * y, 0), r * (0.86f + 0.16f * (1 - Mathf.Abs(y - 0.5f) * 2)) + 0.012f, 0.05f, 14);
        }

        /// A small dog or cat sitting up. A capybara.
        static void BayPup(Pen p, string hex, float s)
        {
            var m = Pt(hex, 0.15f); var k = p.K; var dark = Pt("#1A1614", 0.7f); k.Tube(m, p.P(0, 0.12f * s, -0.14f * s), p.P(0, 0.4f * s, 0.06f * s), 0.15f * s, 9, true, 0.1f * s); k.Dome(m, p.P(0, 0.42f * s, 0.1f * s), 0.13f * s, 0.15f * s, 9, 3); k.Dome(m, p.P(0, 0.42f * s, 0.1f * s), 0.13f * s, -0.08f * s, 9, 2);
            k.Tube(m, p.P(0, 0.45f * s, 0.16f * s), p.P(0, 0.43f * s, 0.28f * s), 0.065f * s, 7, true, 0.045f * s); k.Dome(dark, p.P(0, 0.44f * s, 0.28f * s), 0.02f * s, 0.025f * s, 5, 2);
            foreach (int e in new[] { -1, 1 }) { k.Tube(m, p.P(e * 0.07f * s, 0, 0.12f * s), p.P(e * 0.07f * s, 0.28f * s, 0.06f * s), 0.035f * s, 6); k.Tube(m, p.P(e * 0.09f * s, 0.52f * s, 0.08f * s), p.P(e * 0.14f * s, 0.42f * s, 0.1f * s), 0.045f * s, 5); k.Dome(dark, p.P(e * 0.055f * s, 0.49f * s, 0.2f * s), 0.016f * s, 0.018f * s, 5, 2); k.Dome(m, p.P(e * 0.1f * s, 0, -0.1f * s), 0.08f * s, 0.15f * s, 7, 2); }
            k.Tube(m, p.P(0, 0.06f * s, -0.24f * s), p.P(0.08f * s, 0.18f * s, -0.4f * s), 0.03f * s, 5);
        }

        static void BayCapy(Pen p, float s)
        {
            var m = Pt("#8A6238", 0.1f); var dk = Pt("#5A3E24", 0.1f); var k = p.K; k.Tube(m, p.P(0, 0.33f * s, -0.42f * s), p.P(0, 0.35f * s, 0.26f * s), 0.21f * s, 12, false, 0.2f * s); k.Dome(m, p.P(0, 0.17f * s, -0.42f * s), 0.2f * s, 0.33f * s, 10, 4); k.Dome(m, p.P(0, 0.2f * s, 0.24f * s), 0.19f * s, 0.32f * s, 10, 4);
            p.Box(m, 0, 0.5f * s, 0.5f * s, 0.2f * s, 0.2f * s, 0.4f * s, true); p.Box(dk, 0, 0.48f * s, 0.7f * s, 0.18f * s, 0.16f * s, 0.05f * s, true); foreach (int e in new[] { -1, 1 }) { p.Box(dk, e * 0.08f * s, 0.62f * s, 0.34f * s, 0.05f * s, 0.07f * s, 0.03f * s); k.Dome(Pt("#17120E", 0.8f), p.P(e * 0.1f * s, 0.55f * s, 0.5f * s), 0.018f * s, 0.02f * s, 5, 2); foreach (float z in new[] { -0.38f, 0.2f }) p.Cyl(dk, e * 0.12f * s, 0, z * s, 0.05f * s, 0.2f * s, 7); }
        }

        /// A delivery van. band: the color along its side.
        static void BayVan(Kit k, Vector3 at, float yaw, string hex, string band)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y); var m = Pt(hex, 0.6f); var dark = Pt("#1C1E21", 0.4f); var glass = Pt("#1E272D", 0.85f);
            p.Box(m, 0, 1.35f, -0.7f, 1.95f, 1.9f, 3.9f, true); p.Box(m, 0, 0.95f, 1.75f, 1.9f, 1.1f, 1.1f, true); var a = p.P(-0.94f, 1.5f, 2.0f); var b = p.P(-0.88f, 2.3f, 1.25f); var c = p.P(0.88f, 2.3f, 1.25f); var d = p.P(0.94f, 1.5f, 2.0f);
            k.Quad(glass, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * 0.9f, 1.85f, 1.25f, 0.08f, 0.9f, 0.1f); p.Box(glass, e * 0.93f, 1.85f, 1.55f, 0.03f, 0.62f, 0.55f); p.Box(Pt(band, 0.5f), e * 0.985f, 1.3f, -0.7f, 0.012f, 0.5f, 3.88f); p.Box(Pt("#EDF2F5", 0.8f), e * 0.7f, 0.95f, 2.31f, 0.32f, 0.22f, 0.03f); p.Box(Pt("#A81D1D", 0.7f), e * 0.88f, 1.2f, -2.66f, 0.12f, 0.4f, 0.03f); p.Box(dark, e * 1.08f, 1.65f, 1.85f, 0.2f, 0.3f, 0.1f, true); foreach (float z in new[] { 1.6f, -1.7f }) { BayWheel(k, p.P(e * 0.86f, 0.36f, z), p.Turn * Vector3.right, 0.36f, 0.24f); } }
            p.Box(dark, 0, 0.5f, 2.3f, 1.9f, 0.24f, 0.14f, true); p.Box(dark, 0, 0.78f, 2.31f, 0.9f, 0.18f, 0.03f); p.Box(dark, 0, 1.35f, -2.655f, 0.02f, 1.8f, 0.01f); p.Box(dark, 0, 0.42f, -0.3f, 1.8f, 0.1f, 4.4f);
        }

        // ---------- Bolt Burger ----------

        /// A roadside burger stand from the fifties: glass all round, a roof that sweeps up like wings,
        /// a drive-thru lane, and a burger as big as a car on a pylon.
        void BayBurger(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 9, -8) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); const float half = 13, deep = 13;
            var foot = b.R(-half, half, 0, deep); var red = Pt("#C8281E", 0.6f); var yellow = Pt("#F2B705", 0.6f); var white = Pt("#F6F1E4", 0.5f); var tile = Sf("tile", "#F0EBDD"); var steel = Nickel; Material neon(string h) => Shapes.Glow(Shapes.Hex(h));
            for (int i = 0; i < 4; i++)
            {
                var e = b.Side(foot, i);
                if (i == 0) { foreach (var (x0, x1) in new[] { (0f, 0.6f), (12.6f, 13.4f), (25.4f, 26f) }) e.Box(k, tile, x0, x1, 0, 3.3f, 0.05f, 0.2f); }
                else { e.Wall(k, tile, 0, e.Wide, 0, 4); e.Box(k, red, 0, e.Wide, 0.9f, 1.15f, 0.03f); e.Box(k, red, 0, e.Wide, 0, 0.2f, 0.05f); if (i == 1) b.F.Details.Add(d => AlleyParts(d, e, seed)); }
                if (i > 1) for (int q = 0; q < 3; q++) { float x = 1.6f + q * 3.6f; e.Box(k, steel, x - 0.08f, x + 3.08f, 1.25f, 1.33f, 0.08f); k.Quad(ShopWall, e.P(x, 1.33f, 0.02f), e.P(x, 3.0f, 0.02f), e.P(x + 3, 3.0f, 0.02f), e.P(x + 3, 1.33f, 0.02f), new Vector2(81.2f, 0.6f), new Vector2(81.2f, 1.45f), new Vector2(82.7f, 1.45f), new Vector2(82.7f, 0.6f)); }
                e.Box(k, red, 0, e.Wide, 3.2f, 4.0f, 0.12f); e.Box(k, neon("#FFD23E"), 0, e.Wide, 3.55f, 3.63f, 0.16f);
            }
            for (int i = 0; i < 2; i++) { int sd = seed + i; BayShop(b, new MainShop { Name = "Bolt Burger", Color = "#C8281E", Kind = "diner", Frame = "#C9CED2" }, i == 0 ? -6.4f : 6.4f, 6.0f, i == 0 ? 3.5f : -3.0f, sd); }
            // The roof: two wings that rise away from the middle, thick at the root and thin at the tip.
            void Wing(int e)
            {
                float x0 = 0, x1 = e * (half + 4.5f), z0 = -3.2f, z1 = deep + 1.2f, y0 = 4.0f, y1 = 7.2f, t0 = 0.7f, t1 = 0.22f; Vector3 A(float x, float y, float z) => b.W(x, y, z);
                void Q(Material m, Vector3 a, Vector3 c, Vector3 d, Vector3 f) { if (e > 0) k.Face(m, a, c, d, f, Vector2.one * 0.5f); else k.Face(m, f, d, c, a, Vector2.one * 0.5f); }
                Q(white, A(x0, y0 + t0, z0), A(x0, y0 + t0, z1), A(x1, y1 + t1, z1), A(x1, y1 + t1, z0)); Q(Sf("timber", "#C99A62"), A(x0, y0, z1), A(x0, y0, z0), A(x1, y1, z0), A(x1, y1, z1));
                Q(red, A(x0, y0, z0), A(x0, y0 + t0, z0), A(x1, y1 + t1, z0), A(x1, y1, z0)); Q(red, A(x1, y1, z1), A(x1, y1 + t1, z1), A(x0, y0 + t0, z1), A(x0, y0, z1)); Q(yellow, A(x1, y1, z0), A(x1, y1 + t1, z0), A(x1, y1 + t1, z1), A(x1, y1, z1));
                k.Tube(neon("#FFD23E"), A(x0, y0 + 0.32f, z0 - 0.05f), A(x1, y1 + 0.1f, z0 - 0.05f), 0.05f, 6); foreach (float z in new[] { z0 + 0.6f, z1 - 0.8f }) k.Tube(steel, A(e * (half + 2.6f), 0, z), A(e * (half + 3.4f), 6.6f, z), 0.09f, 8);
                // Glass between the wall and the rising roof.
                k.Tri(Pt("#5E7C88", 0.9f), A(e > 0 ? 0 : -half, 4, 0.02f), e > 0 ? A(half, 6.35f, 0.02f) : A(-half, 6.35f, 0.02f), A(e > 0 ? half : 0, 4, 0.02f), Vector2.zero, Vector2.up, Vector2.right); for (int i = 1; i < 6; i++) { float x = e * i * half / 6; k.Box(steel, b.W(x, 4 + i * 0.196f, 0), V(0.07f, i * 0.392f, 0.08f), b.Yaw); }
            }
            Wing(-1); Wing(1); k.Ground(Sf("gravel", "#8B867C"), Inset(foot, 0.2f), 4.02f);
            ShadeFoot(k, foot); BayFile(foot, 6); BayDoor(s, b, -2.9f, 0, foot); BayName(b, -6.4f, 3.37f, -0.18f, "BOLT BURGER", "#FFF3D8", 9, 0.5f); BayName(b, 6.4f, 3.37f, -0.18f, "SHAKES  FRIES  FLOATS", "#FFF3D8", 9, 0.4f);
            // The drive-thru round the right side.
            float lx0 = half + 1.2f, lx1 = lx0 + 4.4f; var g = new Kit(); g.Ground(Look.Asphalt(), b.R(lx0, lx1, -8.6f, deep + 6), 0.03f); g.Ground(Look.Asphalt(), b.R(-half - 7, -half - 1.5f, -8.6f, deep + 6), 0.03f); g.Ground(Sf("tile", "#D9CDB8"), b.R(-half - 1.2f, lx0 - 0.2f, -8.4f, 0), 0.032f); g.Build(root, "Bolt lanes", false, true);
            var w0 = b.W(half + 0.02f, 0, 4); p.Box(steel, half + 0.35f, 1.0f, 4.6f, 0.7f, 0.08f, 1.8f, true); p.Box(red, half + 0.5f, 2.75f, 4.6f, 1.1f, 0.14f, 2.6f, true); p.Box(Pt("#2A3B44", 0.9f), half + 0.03f, 1.85f, 4.6f, 0.06f, 1.5f, 1.7f, true); p.Box(neon("#FFE7B0"), half + 0.07f, 2.6f, 4.6f, 0.03f, 0.08f, 1.6f, true);
            var menu = b.Pen(k, lx1 + 0.9f, 10.5f, -90); menu.Box(Pt("#26282B", 0.4f), 0, 1.35f, 0, 3.4f, 2.2f, 0.3f, true); foreach (int e in new[] { -1, 1 }) menu.Box(steel, e * 1.3f, 0.2f, 0, 0.12f, 0.5f, 0.12f); for (int i = 0; i < 3; i++) menu.Box(neon(new[] { "#FFE9B8", "#FFD27A", "#FFE9B8" }[i]), -1.08f + i * 1.08f, 1.45f, -0.16f, 0.98f, 1.7f, 0.02f, true); menu.Box(red, 0, 2.6f, 0, 3.6f, 0.4f, 0.36f, true);
            var mAt = menu.P(0, 0, 0); Solids.Add(new Rect(mAt.x - 0.4f, mAt.z - 1.7f, 0.8f, 3.4f));
            // The burger on its pylon.
            float bx = -half - 9.5f, bz = -5; var y = b.Pen(k, bx, bz); foreach (int e in new[] { -1, 1 }) { y.Box(yellow, e * 0.9f, 6.5f, 0, 0.5f, 13, 0.6f); } y.Box(Sf("ashlar", "#A9A294"), 0, 0.45f, 0, 3.4f, 0.9f, 1.8f); y.Box(red, 0, 8.6f, -0.1f, 6.4f, 1.9f, 0.8f, true); y.Box(neon("#FFD23E"), 0, 9.6f, -0.1f, 6.5f, 0.1f, 0.86f, true); y.Box(neon("#FFD23E"), 0, 7.62f, -0.1f, 6.5f, 0.1f, 0.86f, true); y.Box(white, 0, 6.6f, -0.05f, 4.2f, 1.0f, 0.5f, true);
            BayBurgerShape(k, b.W(bx, 13, bz), 2.5f); for (int i = 0; i < 9; i++) { float t = i / 8f; k.Dome(neon("#FFF0B8"), b.W(bx - 3.1f + t * 6.2f, 10.0f + Mathf.Sin(t * Mathf.PI) * 0.4f, bz - 0.5f), 0.11f, 0.13f, 6, 2); }
            // The bolt of lightning down the pylon's face.
            var zig = neon("#FFE25A"); Vector3 Z(float x, float yy) => b.W(bx + x, yy, bz - 0.55f); foreach (var (x0, y0, x1, y1) in new[] { (0.5f, 6.0f, -0.5f, 4.2f), (-0.5f, 4.2f, 0.4f, 4.3f), (0.4f, 4.3f, -0.4f, 2.0f) }) k.Tube(zig, Z(x0, y0), Z(x1, y1), 0.12f, 6);
            var pAt = b.W(bx, 0, bz); Solids.Add(new Rect(pAt.x - 1.7f, pAt.z - 1, 3.4f, 2)); BayName(b, bx, 8.6f, bz - 0.52f, "BOLT", "#FFF3D8", 5.8f, 1.6f); BayName(b, bx, 6.6f, bz - 0.32f, "Billions zapped", "#8E1F18", 4.0f, 0.6f);
            b.F.Details.Add(d =>
            {
                for (int i = 0; i < 6; i++) BayTable(d, b.W(-10 + i * 4.1f, 0.035f, -5.0f - i % 2 * 1.3f), i * 20, i % 2 == 0 ? "#C8281E" : "#F2B705", "#C8281E"); var q = b.Pen(d);
                for (float z = -6; z < deep + 5; z += 5) { q.Box(White, (lx0 + lx1) / 2, 0.04f, z, 0.14f, 0.01f, 1.8f); foreach (int e in new[] { -1, 1 }) d.Box(White, b.W((lx0 + lx1) / 2 + e * 0.3f, 0.04f, z + 0.8f), V(0.13f, 0.01f, 0.9f), b.Yaw + e * -35); } q.Box(Sf("concrete", "#CFC9BF", 2), lx1 + 0.15f, 0.08f, 2.5f, 0.2f, 0.16f, 18); q.Box(Pt("#26282B"), lx1 + 0.7f, 0.65f, 7.6f, 0.3f, 1.3f, 0.3f); q.Box(neon("#8CFF9A"), lx1 + 0.54f, 1.05f, 7.6f, 0.02f, 0.12f, 0.2f, true);
                foreach (float z in new[] { 3.4f, 4.4f, 5.4f }) q.Cyl(yellow, half + 0.9f, 0, z - 4.0f, 0.08f, 1.0f, 8); for (int i = 0; i < 2; i++) BayCar(d, b.W((lx0 + lx1) / 2, 0.03f, 4.6f + i * 6.0f), b.Yaw + 180, seed + i); foreach (float x in new[] { -13.2f, 12.6f }) { q.Box(Pt("#3E6A4A", 0.4f), x, 0.5f, -3.2f, 0.6f, 1.0f, 0.6f); q.Box(Pt("#26282B"), x, 1.03f, -3.2f, 0.64f, 0.08f, 0.64f); }
                BayHedge(d, b.W(-half - 1.2f, 0, -8.4f), b.W(-2, 0, -8.4f), 0.7f, 0.6f, seed); BayHedge(d, b.W(3, 0, -8.4f), b.W(lx0 - 0.6f, 0, -8.4f), 0.7f, 0.6f, seed + 1);
            });
            BayParking(b.F, b.R(b.X0 + 2, b.X1 - 2, deep + 6, b.Deep - 17), seed); RowOn(k, b.F, inner, !north, seed + 17); CloseFronts(b.F, k, s.Name);
        }

        static void BayBurgerShape(Kit k, Vector3 at, float r)
        {
            var bun = Pt("#D08A3E", 0.45f); k.Dome(bun, at + V(0, 0.55f * r * 0.36f, 0), r, -r * 0.2f, 28, 3); k.Cyl(bun, at + V(0, r * 0.198f, 0), r, r * 0.1f, 28); k.Cyl(Pt("#4A2616", 0.3f), at + V(0, r * 0.3f, 0), r * 1.05f, r * 0.2f, 28); k.Cyl(Pt("#C8322E", 0.6f), at + V(0, r * 0.5f, 0), r * 0.98f, r * 0.07f, 28);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.4f; k.Tri(Pt("#F2B92E", 0.5f), at + V(Mathf.Cos(a) * r * 1.35f, r * 0.33f, Mathf.Sin(a) * r * 1.35f), at + V(Mathf.Cos(a - 0.75f) * r * 0.98f, r * 0.505f, Mathf.Sin(a - 0.75f) * r * 0.98f), at + V(Mathf.Cos(a + 0.75f) * r * 0.98f, r * 0.505f, Mathf.Sin(a + 0.75f) * r * 0.98f), Vector2.zero, Vector2.up, Vector2.right); }
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9; k.Dome(Pt(i % 2 == 0 ? "#6FAE3E" : "#5C9A34", 0.3f), at + V(Mathf.Cos(a) * r * 0.98f, r * 0.54f, Mathf.Sin(a) * r * 0.98f), r * 0.2f, r * 0.1f, 7, 2); }
            k.Dome(bun, at + V(0, r * 0.62f, 0), r * 1.02f, r * 0.62f, 28, 7); for (int i = 0; i < 40; i++) { float a = i * 2.4f, d = Mathf.Sqrt((i + 0.5f) / 40) * 0.82f; k.Dome(Pt("#F6E7C4", 0.4f), at + V(Mathf.Cos(a) * r * d, r * 0.62f + r * 0.61f * Mathf.Sqrt(1 - d * d) - 0.01f, Mathf.Sin(a) * r * d), r * 0.035f, r * 0.03f, 5, 2); }
        }

        // ---------- Ironworks Gym ----------

        void BayGym(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 4) { F = OpenBay(inner) }; var k = b.K; const float half = 22, deep = 22; var st = Tailored(3, "#5B3A30", "#A79C8C", "#C2CDCB", 5.4f); var foot = b.R(-half, half, 0, deep);
            var gaps = new[] { (-14.4f, 6.4f), (0f, 6.4f), (14.4f, 6.4f) }; BayGround(b, st, foot, half * 2, gaps, "#1D2024"); BayBack(b, st, foot, seed); string[] kinds = { "gym-iron", "gym-ring", "gym-run" }; string[] names = { "Free weights", "Ironworks Gym", "Cardio deck" };
            for (int i = 0; i < 3; i++) { string kind = kinds[i]; int sd = seed + i; BayShop(b, new MainShop { Name = names[i], Color = "#26282B", Kind = kind, Frame = "#1D2024" }, gaps[i].Item1, 6.4f, i == 1 ? 0 : i == 0 ? 4.6f : -4.6f, sd, 0, (p, glass, inside, w) => BayFit(kind, p, glass, inside, w, sd, s.Color)); BayName(b, gaps[i].Item1, 3.62f, -0.09f, i == 1 ? "IRONWORKS GYM" : names[i], i == 1 ? "#FF8A3C" : "#C9CDD2", i == 1 ? 10 : 7, i == 1 ? 0.66f : 0.44f); }
            Shaft(k, st, foot, ShopTall, 1, seed); float top = ShopTall + 5.4f; BayCornice(b, st, foot, top, seed); ShadeFoot(k, foot); BayFile(foot, top + 1.2f); BayDoor(s, b, 0, 0, foot);
            // A saw-tooth roof with north lights, and a dumbbell the length of a truck.
            var e0 = b.Side(foot, 0); for (int i = 0; i < 4; i++) { float x0 = -half + 3 + i * 9.6f; Vector3 A(float x, float y, float z) => b.W(x, top + 0.1f + y, z); var tin = Sf("corrugated", "#7A8086"); k.Face(tin, A(x0 + 7.6f, 0, 8), A(x0, 3.4f, 8), A(x0, 3.4f, 20), A(x0 + 7.6f, 0, 20), Vector2.one * 0.5f); k.Face(Pt("#7F9AA6", 0.92f), A(x0, 0, 20), A(x0, 3.4f, 20), A(x0, 3.4f, 8), A(x0, 0, 8), Vector2.one * 0.5f); k.Tri(st.Plain, A(x0, 0, 8), A(x0, 3.4f, 8), A(x0 + 7.6f, 0, 8), Vector2.zero, Vector2.up * 1.7f, Vector2.right * 3.8f); k.Tri(st.Plain, A(x0 + 7.6f, 0, 20), A(x0, 3.4f, 20), A(x0, 0, 20), Vector2.zero, Vector2.up * 1.7f, Vector2.right * 3.8f); for (float z = 9.5f; z < 20; z += 1.5f) k.Box(Pt("#26282B", 0.4f), A(x0 - 0.03f, 1.7f, z), V(0.08f, 3.4f, 0.07f), b.Yaw); }
            var d0 = b.Pen(k, 0, 2.4f, 0, top + 2.8f); d0.Tube(Nickel, V(-4.2f, 0, 0), V(4.2f, 0, 0), 0.22f, 12); foreach (int e in new[] { -1, 1 }) { for (int n = 0; n < 3; n++) d0.Tube(Pt(n == 1 ? "#FF6A1E" : "#1B1D20", 0.5f), V(e * (2.1f + n * 0.62f), 0, 0), V(e * (2.62f + n * 0.62f), 0, 0), 1.65f - n * 0.28f, 28); foreach (float z in new[] { -0.7f, 0.7f }) d0.Tube(Pt("#33373C"), V(e * 1.6f, -2.1f, z), V(e * 1.6f, 0, 0), 0.08f, 6); }
            // The yard with bars and tires on the left, the drive on the right.
            float side = b.X1 - half; if (side > 5) { var g = new Kit(); g.Ground(Look.Asphalt(), b.R(half + 2.5f, b.X1 - 1, -3.8f, deep + 3.2f), 0.028f); g.Ground(Pt("#3A3F45", 0.1f), b.R(b.X0 + 1.5f, -half - 1, 0, deep), 0.034f); g.Build(root, "Gym yard", false, true); b.F.Details.Add(d => { var q = b.Pen(d, b.X0 + side / 2 + 0.4f, 0); var iron = Pt("#D8611C", 0.5f); for (int i = 0; i < 3; i++) { float z = 3 + i * 5, h = 2.2f + i * 0.3f; foreach (int e in new[] { -1, 1 }) q.Box(iron, e * 1.9f, h / 2, z, 0.12f, h, 0.12f); q.Tube(Nickel, V(-1.9f, h - 0.05f, z), V(1.9f, h - 0.05f, z), 0.025f, 7); for (int n = 0; n < 3; n++) BayWheel(d, q.P(-1 + n, 0.14f, z + 2.2f), Vector3.up, 0.42f, 0.26f, "#17181A"); } BayFence(d, b.W(b.X0 + 1.2f, 0, -0.5f), b.W(b.X0 + 1.2f, 0, deep), 2.2f); }); }
            BayParking(b.F, b.R(b.X0 + 2, b.X1 - 2, deep + 3, b.Deep - 17), seed, 0.7f); RowOn(k, b.F, inner, !north, seed + 17); CloseFronts(b.F, k, s.Name);
        }

        // ---------- Two Barrels Brewery ----------

        void BayBrewery(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 13) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); const float half = 24, deep = 20, high = 8.4f; var st = Tailored(0, "#8E4B34", "#C9B79C", "#C8D6DA", 3.8f); var foot = b.R(-half, half, 0, deep); var steel = Nickel; var copper = Sf("brushed", "#A8683C");
            var gaps = new[] { (-17.4f, 5.4f), (-5.6f, 5.4f) }; BayGround(b, st, foot, half * 2, gaps, "#2C1D12"); BayBack(b, st, foot, seed); Shaft(k, st, foot, ShopTall, 1, seed);
            for (int i = 0; i < 2; i++) { int sd = seed + i; bool tap = i == 0; BayShop(b, new MainShop { Name = tap ? "Taproom" : "Bottle Shop", Color = "#8A5A2B", Kind = tap ? "tap" : "deli", Frame = "#2C1D12" }, gaps[i].Item1, 5.4f, 0, sd, 0, (q, glass, inside, w) => BayFit(tap ? "tap" : "none", q, glass, inside, w, sd, s.Color)); BayName(b, gaps[i].Item1, 3.62f, -0.09f, tap ? "THE TAPROOM" : "BOTTLE SHOP", "#F2DDB0", 8, 0.6f); }
            // Two gables with a monitor between, the name painted on the brick.
            Belt(k, st.Stone, foot, high, high + 0.25f, 0.14f); var slate = Sf("corrugated", "#59626A"); for (int i = 0; i < 2; i++) k.Gable(slate, st.Plain, b.W((i - 0.5f) * half, high + 0.25f, deep / 2), deep, half, 4.2f, b.Yaw + 90, 0.35f);
            foreach (int e in new[] { -1, 1 }) { p.Cyl(st.Plain, e * 12, high + 3.4f, 14, 0.9f, 7, 16, 0.65f); p.Cyl(st.Stone, e * 12, high + 10.3f, 14, 0.8f, 0.4f, 16); }
            // The brew hall behind glass on the right: copper kettles you can see from the street.
            var hall = b.Side(foot, 0); hall.Wall(k, HallGlass, half + 5, half * 2 - 1, 0.4f, 7.2f, 0.1f); hall.Box(k, st.Stone, half + 4.7f, half + 5, 0, 7.5f, 0.2f); hall.Box(k, st.Stone, half * 2 - 1, half * 2 - 0.6f, 0, 7.5f, 0.2f); hall.Box(k, st.Stone, half + 4.7f, half * 2 - 0.6f, 7.2f, 7.5f, 0.22f);
            for (int i = 0; i < 4; i++) { float x = 8 + i * 4.3f; var t = b.Pen(k, x, -3.0f); var m = i % 2 == 0 ? copper : Sf("brushed", "#C5CACE"); t.Cyl(m, 0, 1.5f, 0, 1.55f, 4.6f, 24); k.Dome(m, t.P(0, 6.1f, 0), 1.55f, 0.95f, 24, 5); t.Cyl(m, 0, 0.55f, 0, 0.25f, 0.95f, 24, 1.55f); t.Cyl(steel, 0, 7.0f, 0, 0.16f, 0.7f, 10); foreach (float y in new[] { 2.4f, 4.2f, 5.6f }) k.Ring(steel, t.P(0, y, 0), 1.575f, 0.08f, 24); for (int l = 0; l < 4; l++) { float a = l * Mathf.PI / 2 + 0.78f; t.Tube(steel, V(Mathf.Cos(a) * 1.3f, 0, Mathf.Sin(a) * 1.3f), V(Mathf.Cos(a) * 1.4f, 2, Mathf.Sin(a) * 1.4f), 0.08f, 6); } t.Tube(steel, V(0, 7.6f, 0), V(0, 7.6f, 3), 0.1f, 8); t.Tube(Pt("#26282B"), V(-0.6f, 3.0f, -1.35f), V(-0.6f, 3.0f, -1.6f), 0.18f, 12); var at = t.P(0, 0, 0); Solids.Add(new Rect(at.x - 1.5f, at.z - 1.5f, 3, 3)); }
            p.Tube(steel, V(8, 7.6f, -1), V(20.9f, 7.6f, -1), 0.12f, 8);
            ShadeFoot(k, foot); BayFile(foot, high + 4.5f); BayDoor(s, b, -17.4f, 0, foot); BayName(b, 0, 6.6f, -0.12f, "TWO BARRELS BREWERY", "#F2DDB0", 10, 1.1f);
            // Two barrels over the door.
            foreach (int e in new[] { -1, 1 }) { var at = b.Pen(k, -17.4f + e * 1.3f, -0.9f, 0, 5.3f); at.Tube(Sf("timber", "#A06A3C", 0.7f), V(0, 0.8f, -0.8f), V(0, 0.8f, 0), 0.72f, 18); at.Tube(Sf("timber", "#A06A3C", 0.7f), V(0, 0.8f, 0), V(0, 0.8f, 0.8f), 0.72f, 18); foreach (float z in new[] { -0.7f, -0.3f, 0.3f, 0.7f }) at.Tube(Pt("#3B3F44", 0.6f), V(0, 0.8f, z), V(0, 0.8f, z + 0.08f), 0.75f, 18); } p.Box(Pt("#33373C"), -17.4f, 5.25f, -0.9f, 3.2f, 0.12f, 1.8f, true);
            var g = new Kit(); g.Ground(Sf("brick", "#9C6B52"), b.R(b.X0 + 2, 5, -11.5f, 0), 0.034f); g.Ground(Sf("concrete", "#A9A59B"), b.R(5, b.X1 - 1, -12, 0), 0.032f); g.Ground(Look.Asphalt(), b.R(half + 2, b.X1 - 1, -12.5f, deep + 3), 0.036f); g.Build(root, "Beer garden", false, true);
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d); var wood = Sf("timber", "#9A6E44"); var bulb = Shapes.Glow(Shapes.Hex("#FFE2A6")); var iron = Pt("#2B2E33");
                for (int i = 0; i < 6; i++) { var t = b.Pen(d, -28 + i % 3 * 8.5f, -8.6f + i / 3 * 4.4f); t.Box(wood, 0, 0.76f, 0, 3.4f, 0.07f, 0.9f, true); foreach (int e in new[] { -1, 1 }) { t.Box(wood, 0, 0.46f, e * 0.85f, 3.4f, 0.05f, 0.32f, true); foreach (int f in new[] { -1, 1 }) { t.Tube(iron, V(f * 1.3f, 0, e * 0.85f), V(f * 1.3f, 0.75f, e * 0.2f), 0.03f, 5); t.Tube(iron, V(f * 1.3f, 0.44f, e * 0.95f), V(f * 1.3f, 0.44f, -e * 0.1f), 0.025f, 5); } } for (int n = 0; n < 3; n++) { t.Cyl(Pt("#E0A33A", 0.8f), -1 + n * 0.9f, 0.8f, n % 2 * 0.3f - 0.15f, 0.045f, 0.13f, 8); t.Cyl(Pt("#F7F0DE"), -1 + n * 0.9f, 0.93f, n % 2 * 0.3f - 0.15f, 0.047f, 0.03f, 8); } }
                foreach (float z in new[] { -11, -1.6f }) foreach (float x in new[] { -32.5f, -14, 4 }) { q.Cyl(iron, x, 0, z, 0.05f, 4.0f, 6); BayBarrel(b.Pen(d, x, z), 0.42f, 0.9f); }
                for (int r = 0; r < 5; r++) { float z = -10.6f + r * 2.2f; for (int i = 0; i < 48; i++) { float t = i / 47f, x = Mathf.Lerp(-32.5f, 4, t); d.Dome(bulb, b.W(x, 3.9f - 0.55f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2)), z), 0.05f, 0.06f, 5, 2); } }
                for (int i = 0; i < 9; i++) { int row = i < 5 ? 0 : i < 8 ? 1 : 2; int n = i < 5 ? i : i < 8 ? i - 5 : i - 8; var c = b.W(half + 0.9f, 0.42f + row * 0.72f, 3 + n * 0.86f + row * 0.43f); d.Tube(Sf("timber", "#8A5E3A"), c - b.Turn * V(0.5f, 0, 0), c + b.Turn * V(0.5f, 0, 0), 0.42f, 14); foreach (int e in new[] { -1, 1 }) d.Tube(iron, c + b.Turn * V(e * 0.3f, 0, 0), c + b.Turn * V(e * 0.36f, 0, 0), 0.435f, 14); }
                BayForklift(d, b.W(half + 5, 0.036f, 6), b.Yaw + 200, "#8A5A2B"); BayVan(d, b.W(half + 5, 0.036f, 14), b.Yaw + 180, "#EFE6D2", "#8A5A2B"); BayHedge(d, b.W(b.X0 + 2, 0, -12), b.W(-19, 0, -12), 0.9f, 0.6f, seed); BayHedge(d, b.W(-15, 0, -12), b.W(4, 0, -12), 0.9f, 0.6f, seed + 2);
            });
            // The grain silo at the back corner.
            { var t = b.Pen(k, b.X0 + 5.5f, 12); var tin = Sf("corrugated", "#C5CACE", 1.5f); t.Cyl(tin, 0, 2.6f, 0, 2.3f, 9.5f, 24); t.Cyl(tin, 0, 12.1f, 0, 2.35f, 1.5f, 24, 0.3f); t.Cyl(tin, 0, 0.9f, 0, 0.35f, 1.7f, 24, 2.3f); for (int l = 0; l < 6; l++) { float a = l * Mathf.PI / 3; t.Tube(steel, V(Mathf.Cos(a) * 2.2f, 0, Mathf.Sin(a) * 2.2f), V(Mathf.Cos(a) * 2.25f, 3, Mathf.Sin(a) * 2.25f), 0.09f, 6); } foreach (int e in new[] { -1, 1 }) t.Tube(steel, V(e * 0.25f, 0.4f, -2.45f), V(e * 0.25f, 12.2f, -2.45f), 0.03f, 5); for (float y = 0.7f; y < 12; y += 0.4f) t.Tube(steel, V(-0.25f, y, -2.45f), V(0.25f, y, -2.45f), 0.018f, 4); var at = t.P(0, 0, 0); Solid(new Rect(at.x - 2.3f, at.z - 2.3f, 4.6f, 4.6f), 13.5f, MapBlock); }
            BayParking(b.F, b.R(b.X0 + 2, b.X1 - 2, deep + 3, b.Deep - 17), seed); RowOn(k, b.F, inner, !north, seed + 17); CloseFronts(b.F, k, s.Name);
        }
    }
}
