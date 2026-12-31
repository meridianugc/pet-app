using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// City buildings, made to fit their lot: a street level of shops and lobbies, floors of windows
    /// with rooms behind them (Tower.shader), ledges, setbacks, balconies and a working roof.
    /// The body of a building is a few flat walls, so it can stay up as far as you can see. What
    /// needs real parts (shop windows, sills, fire escapes) is in TownCityFronts.cs and is only
    /// there while you're near.
    public partial class Town
    {
        enum Crown { Cornice, Glass, Steps, Homes, Front, Gable }

        class TowerStyle
        {
            public string Set, Hex, Trim, Frame, Glass;
            public float Zoom = 1;
            public Vector4 Cell, Win, Bars, Life;
            public Crown Top;
            public int Low, High;           // floors above the shops
            public float Fin;               // uprights between the bays: how far they stand out
            public string FinHex;
            public bool Masonry => Set == "brick" || Set == "ashlar" || Set == "stucco";
            public Material Wall, Plain, Stone;
        }

        // Cell: bay, floor, bays to a room, room depth. Win: side margin, sill, head, set back.
        // Bars: panes across, up, bar, band. Life: lit at night, curtains, mirroring, office.
        static readonly TowerStyle[] TowerLooks =
        {
            new TowerStyle { Set = "brick", Hex = "#8C4A38", Zoom = 1.6f, Trim = "#C9BFAC", Frame = "#D8D0BE", Glass = "#C8D6DA", Cell = new Vector4(2.4f, 3.4f, 1, 4), Win = new Vector4(0.62f, 0.75f, 2.65f, 0.22f), Bars = new Vector4(1, 2, 0.05f, 0.14f), Life = new Vector4(0.45f, 0.75f, 0.06f, 0), Low = 6, High = 12 },
            new TowerStyle { Set = "brick", Hex = "#B79A78", Zoom = 1.6f, Trim = "#E2D9C6", Frame = "#2E3A34", Glass = "#C4D2D0", Cell = new Vector4(2.6f, 3.4f, 1, 4.5f), Win = new Vector4(0.6f, 0.7f, 2.7f, 0.24f), Bars = new Vector4(2, 2, 0.045f, 0.16f), Life = new Vector4(0.5f, 0.7f, 0.06f, 0), Low = 8, High = 15 },
            new TowerStyle { Set = "ashlar", Hex = "#CFC4AE", Trim = "#8F8672", Frame = "#23261F", Glass = "#B9C8C8", Cell = new Vector4(1.9f, 3.6f, 2, 6), Win = new Vector4(0.42f, 0.9f, 3.1f, 0.3f), Bars = new Vector4(1, 2, 0.05f, 0), Life = new Vector4(0.4f, 0.55f, 0.1f, 1), Top = Crown.Steps, Low = 14, High = 19, Fin = 0.2f, FinHex = "#D8CEB9" },
            new TowerStyle { Set = "brick", Hex = "#4F3A34", Zoom = 1.6f, Trim = "#8E8475", Frame = "#1C1E1F", Glass = "#C2CDCB", Cell = new Vector4(3.6f, 4.0f, 2, 7), Win = new Vector4(0.42f, 0.7f, 3.4f, 0.26f), Bars = new Vector4(4, 4, 0.045f, 0.2f), Life = new Vector4(0.5f, 0.3f, 0.07f, 0), Low = 4, High = 8, Fin = 0.14f, FinHex = "#4F3A34" },
            new TowerStyle { Set = "brushed", Hex = "#4E6B7C", Trim = "#8FA3AE", Frame = "#9FAAB2", Glass = "#A9CDE4", Cell = new Vector4(1.5f, 3.9f, 4, 7), Win = new Vector4(0.03f, 0.62f, 3.86f, 0.05f), Bars = new Vector4(1, 1, 0.06f, 0.05f), Life = new Vector4(0.5f, 0.22f, 0.3f, 1), Top = Crown.Glass, Low = 12, High = 18, Fin = 0.13f, FinHex = "#A9B4BC" },
            new TowerStyle { Set = "brushed", Hex = "#3E554E", Trim = "#6F837B", Frame = "#26312D", Glass = "#A5D2C0", Cell = new Vector4(1.8f, 3.9f, 3, 7), Win = new Vector4(0.04f, 0.9f, 3.8f, 0.07f), Bars = new Vector4(1, 1, 0.07f, 0.06f), Life = new Vector4(0.45f, 0.3f, 0.24f, 1), Top = Crown.Glass, Low = 11, High = 17 },
            new TowerStyle { Set = "brushed", Hex = "#4A3A2C", Trim = "#6A5644", Frame = "#1E1814", Glass = "#D9B48A", Cell = new Vector4(1.6f, 3.8f, 4, 7), Win = new Vector4(0.1f, 1.0f, 3.6f, 0.16f), Bars = new Vector4(1, 1, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.25f, 0.26f, 1), Top = Crown.Glass, Low = 12, High = 18, Fin = 0.24f, FinHex = "#3A2D22" },
            new TowerStyle { Set = "concrete", Hex = "#B8B2A6", Trim = "#C8C2B6", Frame = "#24262A", Glass = "#B4C4CC", Cell = new Vector4(3.0f, 3.8f, 3, 8), Win = new Vector4(0, 1.15f, 3.1f, 0.3f), Bars = new Vector4(2, 1, 0.06f, 0), Life = new Vector4(0.5f, 0.5f, 0.16f, 1), Top = Crown.Glass, Low = 8, High = 14 },
            new TowerStyle { Set = "stucco", Hex = "#E6E2DA", Trim = "#FFFFFF", Frame = "#3A3F44", Glass = "#BFD6DE", Cell = new Vector4(3.4f, 3.3f, 1, 6), Win = new Vector4(0.36f, 0.08f, 2.75f, 0.12f), Bars = new Vector4(3, 1, 0.05f, 0.22f), Life = new Vector4(0.55f, 0.6f, 0.12f, 0), Top = Crown.Homes, Low = 10, High = 17 },
            new TowerStyle { Set = "stucco", Hex = "#D9B99A", Trim = "#F3E8D6", Frame = "#F3ECDD", Glass = "#C6D4D4", Cell = new Vector4(2.8f, 3.3f, 1, 5), Win = new Vector4(0.6f, 0.55f, 2.6f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.1f), Life = new Vector4(0.5f, 0.8f, 0.06f, 0), Low = 8, High = 13 },
            new TowerStyle { Set = "brick", Hex = "#6E3E33", Zoom = 1.6f, Trim = "#A8917A", Frame = "#1F2A2E", Glass = "#C6D2D2", Cell = new Vector4(2.1f, 3.4f, 1, 4), Win = new Vector4(0.5f, 0.65f, 2.75f, 0.24f), Bars = new Vector4(2, 3, 0.04f, 0.14f), Life = new Vector4(0.5f, 0.7f, 0.06f, 0), Low = 2, High = 4 },
            new TowerStyle { Set = "brick", Hex = "#D5CDBD", Zoom = 1.6f, Trim = "#8C8676", Frame = "#33383A", Glass = "#C6D2D2", Cell = new Vector4(2.5f, 3.5f, 1, 4), Win = new Vector4(0.55f, 0.7f, 2.8f, 0.22f), Bars = new Vector4(1, 2, 0.05f, 0.16f), Life = new Vector4(0.5f, 0.65f, 0.06f, 0), Low = 2, High = 5 },
            // City Hall and the police: pale stone, tall windows.
            new TowerStyle { Set = "ashlar", Hex = "#DDD5C4", Trim = "#EEE8DA", Frame = "#2B3036", Glass = "#BCD0D8", Cell = new Vector4(3.1f, 3.9f, 2, 7), Win = new Vector4(0.75f, 0.7f, 3.2f, 0.32f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.5f, 0.5f, 0.08f, 1), Low = 3, High = 3 },
            // The mountain towns (West.VicLook on, WestMountainsBuild.cs): painted boards with white trim, false fronts and steep gables, some brick and timber.
            Clap("#6F8F86", "#F4F0E4", Crown.Front), Clap("#B5503C", "#F1E6CF", Crown.Gable), Clap("#D9B65A", "#FBF6E8", Crown.Front), Clap("#5C7FA3", "#F6F4EC", Crown.Gable),
            new TowerStyle { Set = "brick", Hex = "#94503D", Zoom = 1.6f, Trim = "#E3D8C2", Frame = "#33403A", Glass = "#C6D2D2", Cell = new Vector4(2.3f, 3.5f, 1, 4), Win = new Vector4(0.6f, 0.65f, 2.75f, 0.22f), Bars = new Vector4(1, 2, 0.05f, 0.16f), Life = new Vector4(0.55f, 0.65f, 0.06f, 0), Top = Crown.Front, Low = 1, High = 2 },
            Clap("#8C5B7A", "#F3ECE4", Crown.Gable), Clap("#E9DFC8", "#5E7F6B", Crown.Front), Clap("#7A5236", "#D9C29A", Crown.Gable, "timber"), Clap("#A9BFA0", "#FFFFFF", Crown.Gable), Clap("#C97F4E", "#F6EBD6", Crown.Front),
            new TowerStyle { Set = "ashlar", Hex = "#B9A58A", Trim = "#8A5F3E", Frame = "#3A2A20", Glass = "#C6D2D2", Cell = new Vector4(2.6f, 3.5f, 1, 5), Win = new Vector4(0.55f, 0.6f, 2.8f, 0.24f), Bars = new Vector4(2, 1, 0.06f, 0.18f), Life = new Vector4(0.6f, 0.6f, 0.06f, 0), Top = Crown.Gable, Low = 1, High = 2 },
            Clap("#4F6472", "#E7DCC2", Crown.Front),
        };
        /// Clapboard walls and tall sash windows.
        static TowerStyle Clap(string hex, string trim, Crown top, string set = "siding") => new TowerStyle { Set = set, Hex = hex, Trim = trim, Frame = trim, Glass = "#C6D4D8", Cell = new Vector4(2.2f, 3.4f, 1, 4), Win = new Vector4(0.62f, 0.7f, 2.6f, 0.14f), Bars = new Vector4(1, 2, 0.05f, 0.14f), Life = new Vector4(0.55f, 0.75f, 0.05f, 0), Top = top, Low = 1, High = 2 };
        const int CivicLook = 12;

        static Material towerBase, shopWall;

        /// The window-wall material for a look; plain wall when the shader isn't in the build.
        static Material TowerWall(string name, string set, string hex, float zoom, string trim, string frame, string glass, Vector4 cell, Vector4 win, Vector4 bars, Vector4 life)
        {
            var flat = Surf.Get(set, hex, zoom);
            if (towerBase == null) towerBase = Resources.Load<Material>("PocketPet/Tower");
            if (towerBase == null || !flat.HasProperty("_BumpMap")) return flat;
            var m = new Material(towerBase) { name = "Tower " + name };
            m.SetTexture("_BaseMap", flat.GetTexture("_BaseMap")); m.SetTextureScale("_BaseMap", flat.GetTextureScale("_BaseMap"));
            m.SetTexture("_BumpMap", flat.GetTexture("_BumpMap")); m.SetTexture("_MetallicGlossMap", flat.GetTexture("_MetallicGlossMap"));
            m.SetColor("_BaseColor", flat.GetColor("_BaseColor"));
            m.SetColor("_Trim", Shapes.Hex(trim)); m.SetColor("_Frame", Shapes.Hex(frame)); m.SetColor("_Glass", Shapes.Hex(glass));
            m.SetVector("_Cell", cell); m.SetVector("_Win", win); m.SetVector("_Bars", bars); m.SetVector("_Life", life);
            return m;
        }

        static TowerStyle LookOf(int i)
        {
            var s = TowerLooks[((i % TowerLooks.Length) + TowerLooks.Length) % TowerLooks.Length];
            if (s.Wall == null)
            {
                s.Wall = TowerWall(s.Set + s.Hex, s.Set, s.Hex, s.Zoom, s.Trim, s.Frame, s.Glass, s.Cell, s.Win, s.Bars, s.Life);
                s.Plain = Surf.Get(s.Set, s.Hex, s.Zoom);
                s.Stone = s.Top >= Crown.Front ? Pt(s.Trim, 0.3f) : Surf.Get(s.Top == Crown.Glass ? "concrete" : "ashlar", s.Top == Crown.Glass ? "#8C8E90" : s.Trim);
            }
            return s;
        }

        /// What a row of shop windows looks like from down the street.
        static Material ShopWall => shopWall != null ? shopWall : shopWall = TowerWall("shops", "concrete", "#3A3834", 1, "#3A3834", "#23262A", "#D0DADC",
            new Vector4(3, 4, 3, 4.6f), new Vector4(0.04f, 0.55f, 3.12f, 0.05f), new Vector4(2, 1, 0.07f, 0), new Vector4(0.92f, 0, 0.08f, 0));

        /// One side of a footprint as you see it from outside: where its lower left corner is, which way
        /// is right, which way is out. 0 south, 1 north, 2 west, 3 east.
        struct Side
        {
            public Vector3 At, Right, Out; public float Wide;
            public Side(Rect r, int i)
            {
                At = i == 0 ? V(r.xMin, 0, r.yMin) : i == 1 ? V(r.xMax, 0, r.yMax) : i == 2 ? V(r.xMin, 0, r.yMax) : V(r.xMax, 0, r.yMin);
                Right = i == 0 ? Vector3.right : i == 1 ? Vector3.left : i == 2 ? Vector3.back : Vector3.forward;
                Out = i == 0 ? Vector3.back : i == 1 ? Vector3.forward : i == 2 ? Vector3.left : Vector3.right;
                Wide = i < 2 ? r.width : r.height;
            }
            public Vector3 P(float x, float y, float outBy = 0) => At + Right * x + Vector3.up * y + Out * outBy;
            public Quaternion Turn => Quaternion.LookRotation(-Out);
            /// A flat piece of wall, its pattern counted from (u, v) in meters.
            public void Wall(Kit k, Material m, float x0, float x1, float y0, float y1, float outBy = 0, float u = 0, float v = 0)
            {
                if (x1 - x0 < 0.002f || y1 - y0 < 0.002f) return;
                k.Quad(m, P(x0, y0, outBy), P(x0, y1, outBy), P(x1, y1, outBy), P(x1, y0, outBy), new Vector2(u, v) / 2, new Vector2(u, v + y1 - y0) / 2, new Vector2(u + x1 - x0, v + y1 - y0) / 2, new Vector2(u + x1 - x0, v) / 2);
            }
            /// A block standing out from the wall by `reach` (and `into` it).
            public void Box(Kit k, Material m, float x0, float x1, float y0, float y1, float reach, float into = 0.05f, bool under = true)
                => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (reach - into) / 2), V(x1 - x0, y1 - y0, reach + into), Turn, Vector2.one * 0.5f, true, under);
        }

        static Rect Inset(Rect r, float by) => new Rect(r.x + by, r.y + by, r.width - by * 2, r.height - by * 2);
        static void Belt(Kit k, Material m, Rect r, float y0, float y1, float reach) => k.Box(m, V(r.center.x, (y0 + y1) / 2, r.center.y), V(r.width + reach * 2, y1 - y0, r.height + reach * 2), 0, 0.5f, true, true);

        const float ShopTall = 4.6f, ShopWide = 9f;

        /// The windows of one side: whole bays in the middle, plain piers at the corners.
        static void Bays(TowerStyle s, float wide, out int n, out float pier)
        {
            float least = s.Top == Crown.Glass ? 0.12f : 0.55f;
            n = Mathf.Max(1, Mathf.FloorToInt((wide - least * 2) / s.Cell.x));
            pier = (wide - n * s.Cell.x) / 2;
        }

        /// A stack of floors on a footprint. `blank` sides (against a neighbor) get no windows.
        static void Shaft(Kit k, TowerStyle s, Rect r, float y0, int floors, int seed, int blank = 0, bool fins = true)
        {
            float tall = floors * s.Cell.y;
            for (int i = 0; i < 4; i++)
            {
                var side = new Side(r, i);
                if ((blank & (1 << i)) != 0) { side.Wall(k, s.Plain, 0, side.Wide, y0, y0 + tall); continue; }
                Bays(s, side.Wide, out int n, out float pier);
                // Every side starts somewhere else in the endless row of rooms, so no two look alike.
                float u = ((seed * 31 + i * 17) % 60 + 60) * s.Cell.x * Mathf.Max(1, s.Cell.z), v = ((seed * 7 + i * 5) % 40) * s.Cell.y;
                side.Wall(k, s.Wall, pier, side.Wide - pier, y0, y0 + tall, 0, u, v);
                side.Wall(k, s.Plain, 0, pier, y0, y0 + tall); side.Wall(k, s.Plain, side.Wide - pier, side.Wide, y0, y0 + tall);
                if (s.Fin > 0 && fins)
                {
                    var fm = s.Masonry ? Surf.Get(s.Set, s.FinHex, s.Zoom) : Pt(s.FinHex, 0.6f);
                    float w = s.Masonry ? 0.24f : 0.035f;
                    int every = s.Masonry ? 2 : 1;
                    for (int b = 0; b <= n; b += every) side.Box(k, fm, pier + b * s.Cell.x - w, pier + b * s.Cell.x + w, y0, y0 + tall, s.Fin, 0.02f, false);
                }
            }
        }

        /// A flat roof with its wall round the edge, and what stands on it.
        static void RoofTop(Kit k, TowerStyle s, Rect r, float y, float wall, int seed, bool things)
        {
            k.Ground(Sf("gravel", "#8B867C"), Inset(r, 0.2f), y + 0.02f);
            for (int i = 0; i < 4; i++)
            {
                var side = new Side(r, i);
                side.Box(k, s.Plain, 0, side.Wide, y, y + wall, 0, 0.28f);
                side.Box(k, s.Stone, -0.05f, side.Wide + 0.05f, y + wall, y + wall + 0.1f, 0.06f, 0.36f);
            }
            if (!things || r.width < 7 || r.height < 7) return;
            var steel = Sf("corrugated", "#A9AEB2", 4); var dark = Pt("#3D4147", 0.4f); var c = r.center;
            float sx = seed % 2 == 0 ? 1 : -1;
            // Stairs and elevator machines, air handlers with fans, pipes.
            var hut = V(c.x - sx * r.width * 0.2f, y, c.y + r.height * 0.12f);
            k.Block(s.Plain, hut, V(4.2f, 3.0f, 3.4f)); k.Box(s.Stone, hut + V(0, 3.06f, 0), V(4.5f, 0.12f, 3.7f), 0, 0.5f, true, true);
            k.Box(dark, hut + V(0.6f, 1.05f, -1.72f), V(1.0f, 2.1f, 0.06f));
            for (int i = 0; i < 2; i++)
            {
                var a = V(c.x + sx * r.width * 0.2f, y, c.y - r.height * 0.2f + i * 2.9f);
                k.Box(steel, a + V(0, 0.85f, 0), V(2.6f, 1.3f, 1.7f)); foreach (int e in new[] { -1, 1 }) { k.Box(dark, a + V(e * 1.1f, 0.1f, 0), V(0.12f, 0.2f, 1.7f)); k.Cyl(dark, a + V(e * 0.62f, 1.5f, 0), 0.5f, 0.14f, 12); }
            }
            k.Box(steel, V(c.x, y + 0.45f, c.y - r.height * 0.2f), V(r.width * 0.34f, 0.35f, 0.4f));
            for (int i = 0; i < 4; i++) { var a = V(c.x + (i - 1.5f) * 1.1f, y, c.y + r.height * 0.34f); k.Cyl(steel, a, 0.09f, 0.7f + (i % 2) * 0.35f, 7); k.Cyl(dark, a + Vector3.up * (0.7f + (i % 2) * 0.35f), 0.16f, 0.1f, 7); }
            if (s.Masonry && seed % 3 != 0)
            {
                // The wooden water tank on its legs.
                var at = V(c.x + sx * r.width * 0.22f, y, c.y + r.height * 0.3f);
                foreach (var d in new[] { V(-0.95f, 0, -0.95f), V(0.95f, 0, -0.95f), V(-0.95f, 0, 0.95f), V(0.95f, 0, 0.95f) }) k.Tube(dark, at + d, at + d * 0.9f + Vector3.up * 2.6f, 0.08f, 5, false);
                k.Tube(dark, at + V(-0.9f, 0.2f, -0.9f), at + V(0.88f, 2.4f, -0.88f), 0.04f, 4, false); k.Tube(dark, at + V(-0.9f, 0.2f, 0.9f), at + V(-0.88f, 2.4f, -0.88f), 0.04f, 4, false);
                k.Cyl(dark, at + Vector3.up * 2.6f, 1.55f, 0.12f, 16); k.Cyl(Sf("timber", "#7A5A3E", 0.5f), at + Vector3.up * 2.72f, 1.45f, 2.7f, 16);
                k.Cyl(Sf("shingle", "#4A4642"), at + Vector3.up * 5.42f, 1.62f, 1.05f, 16, false, 0.5f, 0.03f);
                foreach (var h in new[] { 3.0f, 3.9f, 4.9f }) k.Ring(dark, at + Vector3.up * h, 1.465f, 0.06f, 16);
            }
            else if (!s.Masonry)
            {
                // A dish and a whip antenna.
                var at = V(c.x - sx * r.width * 0.32f, y, c.y - r.height * 0.3f);
                k.Cyl(steel, at, 0.1f, 1.6f, 7); k.Dome(Pt("#D9DCDF", 0.4f), at + V(0, 1.5f, 0), 0.85f, 0.35f, 14, 3);
                k.Tube(dark, at + V(1.6f, 0, 0), at + V(1.6f, 6, 0), 0.05f, 5, false, 0.02f);
            }
        }

        static readonly int[] TallLooks = { 0, 4, 2, 8, 1, 6, 9, 7, 5, 3 };
        static readonly int[] RowLooks = { 10, 0, 11, 9, 3, 1 };

        /// Puts up one building. `streets` has a bit for every side that faces a street, `joined` one
        /// for every side built against a neighbor. Everything the rest of the game asks about a
        /// building (solid, map, roof height) is filed here too.
        void CityBuilding(Kit k, CityFronts fronts, Rect foot, int look, int floors, int streets, int joined, int seed, bool flat = false, string lobby = null, bool shops = true, int[] named = null)
        {
            var s = LookOf(look);
            float fh = s.Cell.y;
            StreetLevel(k, fronts, s, foot, streets, seed, floors, lobby, shops, named, !flat && s.Top != Crown.Steps && s.Top != Crown.Glass && s.Top < Crown.Homes);
            float y = ShopTall;
            Solids.Add(new Rect(foot.x + 0.05f, foot.y + 0.05f, foot.width - 0.1f, foot.height - 0.1f));
            Map.Add((foot, MapBlock, 3));
            float wall = flat ? 0.14f : s.Top == Crown.Glass ? 1.1f : 0.8f;
            var crown = flat ? Crown.Cornice : s.Top;
            float top;
            switch (crown)
            {
                case Crown.Steps:
                {
                    // Stepped back twice on the way up, with a lit lantern on top.
                    int a = Mathf.RoundToInt(floors * 0.5f), b = Mathf.RoundToInt(floors * 0.32f), c = Mathf.Max(1, floors - a - b);
                    var r1 = Inset(foot, 1.9f); var r2 = Inset(foot, 3.8f);
                    Shaft(k, s, foot, y, a, seed); float y1 = y + a * fh;
                    Belt(k, s.Stone, foot, y1, y1 + 0.35f, 0.24f); RoofTop(k, s, foot, y1 + 0.3f, 0.7f, seed, false);
                    Shaft(k, s, r1, y1, b, seed + 3); float y2 = y1 + b * fh;
                    Belt(k, s.Stone, r1, y2, y2 + 0.35f, 0.24f); RoofTop(k, s, r1, y2 + 0.3f, 0.7f, seed, false);
                    Shaft(k, s, r2, y2, c, seed + 5); top = y2 + c * fh;
                    Belt(k, s.Stone, r2, top, top + 0.5f, 0.3f); RoofTop(k, s, r2, top + 0.45f, 0.5f, seed, false);
                    var mid = V(r2.center.x, top + 0.5f, r2.center.y); float w = Mathf.Min(r2.width, r2.height) * 0.5f;
                    k.Block(s.Plain, mid, V(w, 2.6f, w)); k.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), mid + Vector3.up * 1.6f, V(w + 0.04f, 1.1f, w * 0.7f)); k.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), mid + Vector3.up * 1.6f, V(w * 0.7f, 1.1f, w + 0.04f));
                    Belt(k, s.Stone, new Rect(mid.x - w / 2, mid.z - w / 2, w, w), mid.y + 2.6f, mid.y + 2.9f, 0.25f);
                    k.Cyl(Sf("brushed", "#7FA08F"), mid + Vector3.up * 2.9f, w * 0.5f, 3.2f, 4, false, 0.5f, 0.12f);
                    k.Tube(Pt("#C9A45C", 0.6f), mid + Vector3.up * 6, mid + Vector3.up * 12, 0.1f, 6, false, 0.02f);
                    Roofs.Add((r2, top + 0.5f)); Roofs.Add((r1, y2)); Roofs.Add((foot, y1));
                    return;
                }
                case Crown.Glass:
                {
                    Shaft(k, s, foot, y, floors, seed, joined); top = y + floors * fh;
                    Belt(k, Pt(s.Trim, 0.5f), foot, top - 0.02f, top + 0.2f, 0.12f);
                    RoofTop(k, s, foot, top + 0.18f, wall, seed, true);
                    // A screen round the machines.
                    var scr = Inset(foot, Mathf.Min(foot.width, foot.height) * 0.26f); var slat = Sf("corrugated", "#8D959B", 2);
                    for (int i = 0; i < 4; i++) { var e = new Side(scr, i); e.Box(k, slat, 0, e.Wide, top + 0.2f, top + 3.4f, 0.05f, 0.05f); }
                    break;
                }
                case Crown.Homes:
                {
                    Shaft(k, s, foot, y, floors - 1, seed, joined); top = y + (floors - 1) * fh;
                    // Balconies up both street sides: a slab, a glass rail, a screen between neighbors.
                    var slab = Pt("#ECE9E2", 0.25f); var rail = Pt("#9FB6BE", 0.75f); var bar = Pt("#4A5056", 0.5f);
                    for (int i = 0; i < 4; i++)
                    {
                        if ((streets & (1 << i)) == 0) continue;
                        var e = new Side(foot, i); Bays(s, e.Wide, out int n, out float pier);
                        for (int b = 0; b < n; b += 2)
                        {
                            float x0 = pier + b * s.Cell.x + 0.1f, x1 = pier + Mathf.Min(b + 2, n) * s.Cell.x - 0.1f;
                            if (b + 1 >= n && n > 1) continue;
                            for (int f = 1; f < floors - 1; f++)
                            {
                                float fy = y + f * fh;
                                e.Box(k, slab, x0, x1, fy - 0.1f, fy + 0.06f, 1.35f, 0);
                                k.Box(rail, e.P((x0 + x1) / 2, fy + 0.56f, 1.31f), V(x1 - x0 - 0.06f, 0.86f, 0.03f), e.Turn, Vector2.one * 0.5f, true, true);
                                k.Box(bar, e.P((x0 + x1) / 2, fy + 1.03f, 1.31f), V(x1 - x0, 0.05f, 0.07f), e.Turn, Vector2.one * 0.5f, true, true);
                                foreach (var x in new[] { x0 + 0.02f, x1 - 0.02f }) k.Box(rail, e.P(x, fy + 0.56f, 0.66f), V(0.03f, 0.86f, 1.3f), e.Turn, Vector2.one * 0.5f);
                            }
                        }
                    }
                    Belt(k, s.Stone, foot, top, top + 0.25f, 0.2f); RoofTop(k, s, foot, top + 0.2f, 0.9f, seed, false);
                    var pent = Inset(foot, 2.2f); Shaft(k, s, pent, top, 1, seed + 9); Roofs.Add((pent, top + fh)); top += fh;
                    Belt(k, s.Stone, pent, top, top + 0.3f, 0.6f); RoofTop(k, s, pent, top + 0.3f, 0.3f, seed, true);
                    Roofs.Add((foot, top - fh));
                    return;
                }
                case Crown.Front: case Crown.Gable:
                    Shaft(k, s, foot, y, floors, seed, joined); top = y + floors * fh; SnowCrown(k, fronts, s, foot, top, streets, seed, crown == Crown.Gable); break;
                default:
                {
                    // A stone belt above the second floor and under the top one, then the big cornice.
                    Shaft(k, s, foot, y, floors, seed, joined); top = y + floors * fh;
                    if (floors > 5) { Belt(k, s.Stone, foot, y + 2 * fh - 0.16f, y + 2 * fh + 0.12f, 0.16f); Belt(k, s.Stone, foot, top - fh - 0.14f, top - fh + 0.1f, 0.16f); }
                    Belt(k, s.Stone, foot, top - 0.1f, top + 0.1f, 0.12f);
                    for (int i = 0; i < 4; i++)
                    {
                        if (flat || (streets & (1 << i)) == 0) continue;
                        var e = new Side(foot, i);
                        for (float x = 0.3f; x < e.Wide - 0.2f; x += 0.62f) e.Box(k, s.Stone, x, x + 0.26f, top + 0.1f, top + 0.42f, 0.42f);
                        e.Box(k, s.Stone, -0.3f, e.Wide + 0.3f, top + 0.42f, top + 0.6f, 0.62f); e.Box(k, s.Stone, -0.36f, e.Wide + 0.36f, top + 0.6f, top + 0.76f, 0.78f);
                    }
                    RoofTop(k, s, foot, top + 0.08f, flat ? wall : 0.95f, seed, true);
                    top += 0.1f;
                    break;
                }
            }
            Roofs.Add((foot, top));
        }
    
        /// A low hall with no windows of its own (clubs, bowling): textured walls between uprights, a
        /// stone foot, a cornice and a working roof. The front (north) is left flat for its signs.
        void HallBody(Transform parent, Rect foot, float high, string set, string hex, string trim, int seed, string name)
        {
            var k = new Kit { Chart = true };
            var s = new TowerStyle { Set = set, Hex = hex, Zoom = set == "brick" ? 1.6f : 1, Trim = trim }; s.Plain = Surf.Get(set, hex, s.Zoom); s.Stone = Surf.Get("concrete", trim);
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(foot, i);
                e.Wall(k, s.Plain, 0, e.Wide, 0, high);
                e.Box(k, s.Stone, -0.05f, e.Wide + 0.05f, 0, 0.5f, 0.05f);
                if (i == 1) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt(e.Wide / 4)); float step = e.Wide / n;
                for (int b = 0; b <= n; b++) { float x = Mathf.Clamp(b * step, 0.3f, e.Wide - 0.3f); e.Box(k, s.Plain, x - 0.3f, x + 0.3f, 0.5f, high - 0.6f, 0.16f); }
                e.Box(k, s.Stone, 0, e.Wide, high - 0.6f, high - 0.35f, 0.2f);
                AlleyParts(k, e, seed + i);
            }
            Belt(k, s.Stone, foot, high - 0.02f, high + 0.2f, 0.22f);
            RoofTop(k, s, foot, high + 0.18f, 0.55f, seed, true); ShadeFoot(k, foot);
            k.Build(parent, name, true, true);
        }

        /// One of the looks with its own colors and floor height, for buildings with a name.
        static TowerStyle Tailored(int look, string hex, string trim, string glass, float floor)
        {
            var o = TowerLooks[look];
            var s = new TowerStyle { Set = o.Set, Hex = hex, Zoom = o.Zoom, Trim = trim, Frame = o.Frame, Glass = glass, Cell = o.Cell, Win = o.Win, Bars = o.Bars, Life = o.Life, Top = o.Top, Low = o.Low, High = o.High, Fin = o.Fin, FinHex = o.FinHex == null ? null : trim };
            float grow = floor / o.Cell.y; s.Cell.y = floor; s.Win.z *= grow;
            s.Wall = TowerWall(hex + trim, s.Set, s.Hex, s.Zoom, s.Trim, s.Frame, s.Glass, s.Cell, s.Win, s.Bars, s.Life);
            s.Plain = Surf.Get(s.Set, s.Hex, s.Zoom); s.Stone = Surf.Get(s.Top == Crown.Glass ? "concrete" : "ashlar", trim);
            return s;
        }

        static Rect Around(float x, float z, float w, float d) => new Rect(x - w / 2, z - d / 2, w, d);

        static Material hallGlass;
        /// Two-storey lobby glass with the hall behind it.
        static Material HallGlass => hallGlass != null ? hallGlass : hallGlass = TowerWall("hall", "concrete", "#C9C4BA", 1, "#C9C4BA", "#8F959B", "#D5E2E8",
            new Vector4(3, 7, 9, 10), new Vector4(0.03f, 0.05f, 6.5f, 0.06f), new Vector4(2, 2, 0.06f, 0), new Vector4(1, 0, 0.1f, 1));
    }
}
