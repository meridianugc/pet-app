using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Summit Street's three buyable blocks in Skyline Downtown: Halden Tower (25 floors of
    /// offices), The Vantage (25 floors of apartments) and Service Row (car wash, laundromat,
    /// dry cleaners, diner, barber and tattoo shop). Each tower has a glass scenic elevator
    /// running up its face, so you can see it move from the street.
    public partial class Town
    {
        public Vector3 HaldenDoor { get; private set; }
        public Vector3 HaldenStand { get; private set; }
        public Vector3 VantageDoor { get; private set; }
        public Vector3 VantageStand { get; private set; }
        public Vector3 RowCenter { get; private set; }
        readonly Dictionary<string, (Vector3 door, Vector3 stand)> shopDoors = new Dictionary<string, (Vector3, Vector3)>();
        public Vector3 ShopStand(string id) => shopDoors.TryGetValue(id, out var d) ? d.stand : RowCenter;
        public Vector3 ShopDoor(string id) => shopDoors.TryGetValue(id, out var d) ? d.door : RowCenter;
        /// The outside elevator cabs: transform, bottom y, top y.
        public readonly List<(Transform cab, float y0, float y1)> TowerCabs = new List<(Transform, float, float)>();
        public readonly List<Renderer> TowerSigns = new List<Renderer>();
        public const float TowerHeight = 25 * Facade.Storey;
        /// Halden Tower's roof nest: where you lie on the roof, the service door on the west wall, where you stand to use it.
        public (Vector3 roof, Vector3 door, Vector3 stand) HaldenNest { get; private set; }

        /// Every walk-in skyscraper downtown: where its front face is, so a spot on a floor inside
        /// maps onto the real building (for the scope out of its windows).
        public class HighRise
        {
            public int Kind;
            public string Name, Color;
            public Rect Foot;
            public Vector3 Door, Stand;
            public float Left => Foot.xMin;
            public float Front => Foot.yMin;
        }
        public readonly HighRise[] HighRises = new HighRise[5];
        public static readonly (string name, string stone, string light, string sub)[] TowerStyles =
        {
            ("Halden Tower", "#2E3442", "#9FD4FF", "Offices"),
            ("The Vantage", "#E6DED0", "#FFD27A", "Residences"),
            ("Aurora Financial Center", "#23413A", "#7CF0C8", "Banking and trading"),
            ("Kestrel Building", "#5A4636", "#FFB566", "Law, media and tech"),
            ("Northgate Tower", "#3B3F5C", "#B9A6FF", "Offices and labs"),
        };

        /// A world point on floor f of tower k, from a spot on the floor plate inside (28 x 18 m).
        public Vector3 OnTower(int k, int f, float px, float pz)
        {
            var h = HighRises[k];
            if (h == null) return Vector3.zero;
            float y = f >= 25 ? TowerHeight + 1.25f : (f - 1) * Facade.Storey;
            return V(h.Foot.xMin + px / 28f * h.Foot.width, y, h.Foot.yMin + pz / 18f * h.Foot.height);
        }

        void TowerBlock(Rect inner, bool office) => TowerBlock(inner, office ? 0 : 1);

        void TowerBlock(Rect inner, int kind)
        {
            bool office = kind != 1;
            var style = TowerStyles[kind];
            var c = inner.center;
            float front = inner.yMin;
            Look.Ground(root, inner, 0.03f, Look.Concrete(0.3f), style.name + " plaza");
            Map.Add((inner, MapLot, 2));
            float w = kind == 1 ? 26 : kind == 3 ? 28 : 30, d = kind == 1 ? 20 : 22;
            float tz = front + 9 + d / 2;
            var t = new GameObject(style.name).transform;
            t.SetParent(root, false);
            t.position = V(c.x, 0, tz);

            // The tower: a two-storey glass lobby, then the shaft, a mechanical crown on top.
            var looks = kind == 0 ? Tailored(4, "#2E3B4E", "#93A3B5", "#9CC4E6", 4) : kind == 1 ? Tailored(8, "#E6DED0", "#F4EFE4", "#C2D8DE", 4) : kind == 2 ? Tailored(5, "#23413A", "#7FA396", "#9AD8C2", 4) : kind == 3 ? Tailored(3, "#6A4A38", "#A88A6C", "#D8C4A4", 4) : Tailored(6, "#3B3F5C", "#7E84A8", "#B4B8E8", 4);
            var shell = new Kit { Chart = true }; var plan = Around(0, 0, w, d);
            int shaft = office ? 23 : 21;
            Shaft(shell, looks, plan, 8, shaft, 11 + kind * 7);
            if (!office) { Belt(shell, looks.Stone, plan, 8 + shaft * 4, 8.3f + shaft * 4, 0.3f); Shaft(shell, looks, Around(0, 0, w - 4, d - 4), 8 + shaft * 4, 2, 5); }   // the penthouse set back
            var hall = Around(0, 0, w, d); var stoneWall = Surf.Get(kind == 1 ? "ashlar" : "marble", style.stone);
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(hall, i);
                e.Box(shell, stoneWall, 0, e.Wide, 7.1f, 8, 0.12f); e.Box(shell, stoneWall, 0, 1.6f, 0, 7.1f, 0.12f); e.Box(shell, stoneWall, e.Wide - 1.6f, e.Wide, 0, 7.1f, 0.12f);
                float glassWide = e.Wide - 3.2f; int panes = Mathf.Max(1, Mathf.RoundToInt(glassWide / 3));
                shell.Quad(HallGlass, e.P(1.6f, 0), e.P(1.6f, 7.1f), e.P(e.Wide - 1.6f, 7.1f), e.P(e.Wide - 1.6f, 0), Vector2.zero, new Vector2(0, 7.1f) / 2, new Vector2(panes * 3, 7.1f) / 2, new Vector2(panes * 3, 0) / 2);
            }
            ShadeFoot(shell, hall);
            Sightline.Add(shell.Build(t, "Tower body", true, true));
            var stone = Shapes.Mat(Shapes.Hex(style.stone), 0.45f);
            var metal = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.7f);
            // Doors in the middle of the glass.
            foreach (int e in new[] { -1, 1 })
            {
                Shapes.Box(t, V(e * 0.62f, 1.3f, -d / 2 - 0.08f), V(1.18f, 2.6f, 0.06f), Shapes.Mat(Shapes.Hex("#22303C"), 0.95f), "Door");
                Shapes.Box(t, V(e * 0.12f, 1.3f, -d / 2 - 0.16f), V(0.04f, 1.2f, 0.05f), metal, "Handle");
                Shapes.Box(t, V(e * 1.27f, 1.35f, -d / 2 - 0.09f), V(0.1f, 2.7f, 0.12f), metal, "Door post");
            }
            Shapes.Box(t, V(0, 2.68f, -d / 2 - 0.09f), V(2.64f, 0.12f, 0.12f), metal, "Door head");
            Shapes.Box(t, V(0, 7.3f, -d / 2 - 1.6f), V(w - 4, 0.35f, 3.2f), stone, "Canopy");
            var glow = Shapes.Box(t, V(0, 7.1f, -d / 2 - 1.6f), V(w - 5, 0.03f, 2.8f), Shapes.Glow(Shapes.Hex("#FFE9C4")), "Canopy lights");
            LampGlows.Add(glow.GetComponent<Renderer>());
            // Crown: a slim lit band and a mast.
            Shapes.Box(t, V(0, TowerHeight + 0.6f, 0), V(w + 0.6f, 1.2f, d + 0.6f), stone, "Crown");
            var band = Shapes.Box(t, V(0, TowerHeight - 0.6f, 0), V(w + 0.4f, 0.5f, d + 0.4f), Shapes.Glow(Shapes.Hex(style.light)), "Crown light");
            LampGlows.Add(band.GetComponent<Renderer>());
            if (kind >= 2)
            {
                // A working roof: plant rooms, a water tank, a parapet all round.
                var plant = Shapes.Mat(Shapes.Hex("#8A8F99"), 0.3f);
                Shapes.Box(t, V(-w / 2 + 4, TowerHeight + 2.4f, d / 2 - 4), V(6, 2.4f, 5), plant, "Plant room");
                Shapes.Box(t, V(w / 2 - 6, TowerHeight + 1.9f, d / 2 - 3), V(4, 1.4f, 3), plant, "HVAC");
                Shapes.Cylinder(t, V(w / 2 - 4, TowerHeight + 4.2f, -d / 2 + 6), V(3.2f, 1.6f, 3.2f), Look.Wood("#7A5A3E", 1), "Water tank");
                foreach (var (dx, dz) in new[] { (-1.2f, -1.2f), (1.2f, -1.2f), (-1.2f, 1.2f), (1.2f, 1.2f) })
                    Shapes.Box(t, V(w / 2 - 4 + dx, TowerHeight + 2.0f, -d / 2 + 6 + dz), V(0.16f, 1.6f, 0.16f), metal, "Tank leg");
                foreach (var (p, sz) in new[] { (V(0, TowerHeight + 1.7f, -d / 2 + 0.15f), V(w, 1.0f, 0.3f)), (V(0, TowerHeight + 1.7f, d / 2 - 0.15f), V(w, 1.0f, 0.3f)), (V(-w / 2 + 0.15f, TowerHeight + 1.7f, 0), V(0.3f, 1.0f, d)), (V(w / 2 - 0.15f, TowerHeight + 1.7f, 0), V(0.3f, 1.0f, d)) })
                    Shapes.Box(t, p, sz, stone, "Parapet");
            }
            else if (office)
            {
                Shapes.Cylinder(t, V(0, TowerHeight + 1.25f, 0), V(14, 0.05f, 14), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.3f), "Helipad");
                var h = Shapes.Box(t, V(0, TowerHeight + 1.32f, 0), V(5, 0.02f, 0.8f), Shapes.Glow(Shapes.Hex("#F2C14E")), "H");
                Shapes.Box(t, V(-2.1f, TowerHeight + 1.32f, 0), V(0.8f, 0.02f, 5), Shapes.Glow(Shapes.Hex("#F2C14E")), "H left");
                Shapes.Box(t, V(2.1f, TowerHeight + 1.32f, 0), V(0.8f, 0.02f, 5), Shapes.Glow(Shapes.Hex("#F2C14E")), "H right");
                LampGlows.Add(h.GetComponent<Renderer>());
            }
            else
            {
                // Rooftop pool glowing turquoise and a pergola.
                Shapes.Box(t, V(-3, TowerHeight + 1.25f, 0), V(9, 0.06f, 4), Shapes.Glow(Shapes.Hex("#36C9D8")), "Roof pool");
                foreach (var x in new[] { 4f, 8f }) Shapes.Box(t, V(x, TowerHeight + 2.6f, -2), V(0.2f, 2.8f, 0.2f), metal, "Pergola post");
                Shapes.Box(t, V(6, TowerHeight + 4.0f, 0), V(5, 0.15f, 5), Look.Wood("#B98A5E", 1), "Pergola");
            }
            var beacon = Shapes.Ball(t, V(w / 2 - 1, TowerHeight + 6, d / 2 - 1), 0.8f, Shapes.Glow(Shapes.Hex("#FF3B30")), "Beacon");
            Shapes.Cylinder(t, V(w / 2 - 1, TowerHeight + 3, d / 2 - 1), V(0.25f, 3, 0.25f), metal, "Mast");
            LampGlows.Add(beacon.GetComponent<Renderer>());

            // The scenic elevator: a glass cab riding up rails on the street face.
            float ex = w / 2 - 4.5f;
            foreach (var dx in new[] { -1.6f, 1.6f }) Shapes.Box(t, V(ex + dx, TowerHeight / 2, -d / 2 - 0.35f), V(0.25f, TowerHeight, 0.25f), metal, "Elevator rail");
            var cab = new GameObject("Scenic elevator").transform;
            cab.SetParent(t, false);
            cab.localPosition = V(ex, 0.2f, -d / 2 - 1.3f);
            Shapes.Box(cab, V(0, 1.3f, 0), V(2.8f, 2.6f, 2.0f), Shapes.Mat(Shapes.Hex("#BFE3F5"), 0.95f), "Cab glass");
            Shapes.Box(cab, V(0, 0.05f, 0), V(3.0f, 0.12f, 2.2f), metal, "Cab floor");
            Shapes.Box(cab, V(0, 2.65f, 0), V(3.0f, 0.12f, 2.2f), metal, "Cab roof");
            var cabLight = Shapes.Box(cab, V(0, 2.56f, 0), V(2.4f, 0.04f, 1.6f), Shapes.Glow(Shapes.Hex("#FFF4DA")), "Cab light");
            TowerCabs.Add((cab, 0.2f, TowerHeight - 3.6f));

            // Name over the door, plus a monument sign on the plaza.
            Sign(t.position + V(0, 6.2f, -d / 2 - 3.25f), 180, style.name.ToUpperInvariant(), kind == 1 ? "#7A5C2E" : style.stone, 9, 1.2f);
            Sign(V(c.x - w / 2 + 2, 1.1f, front + 2.5f), 180, style.name + " · " + style.sub, kind == 1 ? "#A07C45" : style.stone, 4.2f, 0.8f);
            foreach (var x in new[] { -w / 2 + 1.5f, w / 2 - 1.5f }) Tree(V(c.x + x, 0, front + 5.5f), 2.6f, 5.5f);
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, V(c.x - 6 + i * 4, 0.45f, front + 3.2f), V(0.4f, 0.45f, 0.4f), metal, "Bollard");

            var foot = new Rect(c.x - w / 2, tz - d / 2, w, d);
            Solids.Add(foot);
            Map.Add((foot, Shapes.Hex(kind == 0 ? "#3A4A6B" : kind == 1 ? "#A07C45" : style.stone), 3));
            var door = V(c.x, 0, tz - d / 2 - 0.2f);
            var stand = V(c.x, 0, tz - d / 2 - 1.6f);
            if (kind == 0) { HaldenDoor = door; HaldenStand = stand; } else if (kind == 1) { VantageDoor = door; VantageStand = stand; }
            HighRises[kind] = new HighRise { Kind = kind, Name = style.name, Color = style.stone, Foot = foot, Door = door, Stand = stand };
            Roofs.Add((foot, TowerHeight + 1.2f));
            // The sniper nest on Halden's roof: the south parapet, west of the helipad, over Summit Street.
            if (kind == 0) HaldenNest = (V(c.x - w / 2 + 4.5f, TowerHeight + 1.25f, tz - d / 2 + 1.3f), V(c.x - w / 2 - 0.06f, 0, tz + 3), V(c.x - w / 2 - 1.4f, 0, tz + 3));
            Pins.Add((new Vector2(c.x, tz), Shapes.Hex(kind == 0 ? "#3A4A6B" : kind == 1 ? "#A07C45" : style.light), style.name));
        }

        static readonly (string id, string name, string color, string accent)[] RowShops =
        {
            ("carwash", "Sudsy Car Wash", "#2EC5FF", "#FFFFFF"),
            ("laundromat", "Spin City Laundromat", "#8E6CDE", "#F4F0FF"),
            ("drycleaners", "Pressed Dry Cleaners", "#3FA8A0", "#EFFAF8"),
            ("diner", "Ruby Diner", "#B23A48", "#F7F1E6"),
            ("barber", "Sharp Edge Barbers", "#2F3542", "#E8E8EC"),
            ("tattoo", "Iron & Ink Tattoo", "#1B1B22", "#C9A227"),
        };

        /// Six storefronts in a row on Summit Street; the car wash gets a drive-through bay.
        void ServiceRow(Rect inner)
        {
            float front = inner.yMin;
            Look.Ground(root, inner, 0.03f, Look.Concrete(0.35f), "Service Row");
            Map.Add((inner, MapLot, 2));
            RowCenter = V(inner.center.x, 0, front - 1.2f);
            float width = inner.width / 6, depth = 14;
            var roofMat = Shapes.Mat(Shapes.Hex("#4A4F5C"), 0.3f);
            for (int i = 0; i < RowShops.Length; i++)
            {
                var (id, name, color, accent) = RowShops[i];
                float x0 = inner.xMin + i * width, cx = x0 + width / 2;
                var body = Shapes.Mat(Shapes.Hex(accent), 0.35f);
                var trim = Shapes.Mat(Shapes.Hex(color), 0.4f);
                bool wash = id == "carwash";
                float h = wash ? 6 : 5 + (i % 2) * 1.2f;
                float bz = front + 1.0f + depth / 2;
                Shapes.Box(root, V(cx, h / 2, bz), V(width - 0.4f, h, depth), body, name);
                Shapes.Box(root, V(cx, h + 0.15f, bz), V(width - 0.2f, 0.3f, depth + 0.2f), roofMat, "Roof");
                Shapes.Box(root, V(cx, h - 0.6f, front + 0.95f), V(width - 0.4f, 1.2f, 0.12f), trim, "Fascia");
                Sign(V(cx, h - 0.6f, front + 0.85f), 180, name, color, Mathf.Min(width - 1, 8.5f), 0.9f);
                if (wash)
                {
                    // An open bay with brushes inside and an arch of blue lights.
                    Shapes.Box(root, V(cx, 2.1f, front + 0.98f), V(4.6f, 4.2f, 0.1f), Shapes.Mat(Shapes.Hex("#1A1F2B"), 0.2f), "Bay mouth");
                    foreach (var dx in new[] { -1.4f, 1.4f })
                    {
                        var brush = Shapes.Cylinder(root, V(cx + dx, 1.6f, front + 2.6f), V(0.9f, 1.4f, 0.9f), Shapes.Mat(Shapes.Hex("#3A7BD5"), 0.2f), "Brush");
                    }
                    var arch = Shapes.Box(root, V(cx, 4.35f, front + 1.0f), V(4.8f, 0.12f, 0.12f), Shapes.Glow(Shapes.Hex("#2EC5FF")), "Bay lights");
                    LampGlows.Add(arch.GetComponent<Renderer>());
                    Shapes.Box(root, V(cx + width / 2 - 1.4f, 1.2f, front + 0.9f), V(1.2f, 2.4f, 0.1f), Shapes.Mat(Shapes.Hex("#2E4A5C"), 0.9f), "Office door");
                }
                else
                {
                    var glass = Shapes.Mat(Shapes.Hex("#9CC3E6"), 0.92f);
                    Shapes.Box(root, V(cx - 1.1f, 1.5f, front + 0.96f), V(width - 3.6f, 2.4f, 0.08f), glass, "Shop window");
                    Shapes.Box(root, V(cx + width / 2 - 1.5f, 1.2f, front + 0.95f), V(1.2f, 2.4f, 0.1f), Shapes.Mat(Shapes.Hex("#2E4A5C"), 0.9f), "Door");
                    var inside = Shapes.Box(root, V(cx - 1.1f, 2.6f, front + 0.98f), V(width - 3.8f, 0.08f, 0.06f), Shapes.Glow(Shapes.Hex("#FFE9C4")), "Window light");
                    LampGlows.Add(inside.GetComponent<Renderer>());
                    // Awning in the shop's color.
                    var aw = Shapes.Box(root, V(cx, 3.2f, front + 0.35f), V(width - 0.8f, 0.12f, 1.3f), trim, "Awning");
                    aw.transform.rotation = Quaternion.Euler(-14, 0, 0);
                    if (id == "barber")
                        for (int s = 0; s < 3; s++)
                            Shapes.Box(root, V(cx + width / 2 - 0.4f, 1.3f + s * 0.35f, front + 0.85f), V(0.16f, 0.16f, 0.16f), Shapes.Mat(Shapes.Hex(s % 2 == 0 ? "#D9443A" : "#2D6CDF"), 0.4f), "Pole stripe");
                    if (id == "diner")
                        LampGlows.Add(Shapes.Box(root, V(cx, h + 0.75f, front + 1.2f), V(width - 3, 0.9f, 0.1f), Shapes.Glow(Shapes.Hex("#FF4D5E")), "Neon").GetComponent<Renderer>());
                    if (id == "tattoo")
                        LampGlows.Add(Shapes.Box(root, V(cx - 1.1f, 2.0f, front + 0.9f), V(1.6f, 0.3f, 0.04f), Shapes.Glow(Shapes.Hex("#C9A227")), "OPEN").GetComponent<Renderer>());
                }
                var foot = new Rect(x0 + 0.2f, front + 1.0f, width - 0.4f, depth);
                Solids.Add(foot);
                Map.Add((foot, Shapes.Hex(color), 3));
                float doorX = wash ? cx + width / 2 - 1.4f : cx + width / 2 - 1.5f;
                shopDoors[id] = (V(doorX, 0, front + 0.9f), V(doorX, 0, front - 0.4f));
            }
            Pins.Add((new Vector2(inner.center.x, front + 7), Shapes.Hex("#2EC5FF"), "Service Row"));
        }
    }
}
