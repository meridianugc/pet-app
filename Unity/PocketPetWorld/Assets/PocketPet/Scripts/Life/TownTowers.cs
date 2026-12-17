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

        void TowerBlock(Rect inner, bool office)
        {
            var c = inner.center;
            float front = inner.yMin;
            Look.Ground(root, inner, 0.03f, Look.Concrete(0.3f), office ? "Halden plaza" : "Vantage plaza");
            Map.Add((inner, MapLot, 2));
            float w = office ? 30 : 26, d = office ? 22 : 20;
            float tz = front + 9 + d / 2;
            var t = new GameObject(office ? "Halden Tower" : "The Vantage").transform;
            t.SetParent(root, false);
            t.position = V(c.x, 0, tz);

            // The tower: a two-storey glass lobby, then the shaft, a mechanical crown on top.
            var boxes = new List<(Vector3, Vector3)> { (V(0, 4 + (TowerHeight - 8) / 2, 0), V(w, TowerHeight - 8, d)) };
            if (!office) boxes.Add((V(0, TowerHeight - 6, 0), V(w - 4, 12, d - 4)));   // the penthouse set back
            Facade.Build(t, "Facade", boxes);
            var stone = Shapes.Mat(Shapes.Hex(office ? "#2E3442" : "#E6DED0"), 0.45f);
            var metal = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.7f);
            var lobby = Shapes.Mat(Shapes.Hex("#8FB6D6"), 0.95f);
            Shapes.Box(t, V(0, 4, 0), V(w, 8, d), stone, "Lobby block");
            Shapes.Box(t, V(0, 3.6f, -d / 2 - 0.05f), V(w - 6, 6.4f, 0.12f), lobby, "Lobby glass");
            for (float x = -w / 2 + 3; x <= w / 2 - 3 + 0.01f; x += 3) Shapes.Box(t, V(x, 3.6f, -d / 2 - 0.1f), V(0.18f, 6.4f, 0.12f), metal, "Mullion");
            Shapes.Box(t, V(0, 7.3f, -d / 2 - 1.6f), V(w - 4, 0.35f, 3.2f), stone, "Canopy");
            var glow = Shapes.Box(t, V(0, 7.1f, -d / 2 - 1.6f), V(w - 5, 0.03f, 2.8f), Shapes.Glow(Shapes.Hex("#FFE9C4")), "Canopy lights");
            LampGlows.Add(glow.GetComponent<Renderer>());
            // Crown: a slim lit band and a mast.
            Shapes.Box(t, V(0, TowerHeight + 0.6f, 0), V(w + 0.6f, 1.2f, d + 0.6f), stone, "Crown");
            var band = Shapes.Box(t, V(0, TowerHeight - 0.6f, 0), V(w + 0.4f, 0.5f, d + 0.4f), Shapes.Glow(Shapes.Hex(office ? "#9FD4FF" : "#FFD27A")), "Crown light");
            LampGlows.Add(band.GetComponent<Renderer>());
            if (office)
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
            Sign(t.position + V(0, 6.2f, -d / 2 - 3.25f), 180, office ? "HALDEN TOWER" : "THE VANTAGE", office ? "#1B2133" : "#7A5C2E", 9, 1.2f);
            Sign(V(c.x - w / 2 + 2, 1.1f, front + 2.5f), 180, office ? "Halden Tower · Offices" : "The Vantage · Residences", office ? "#2E3442" : "#A07C45", 4.2f, 0.8f);
            foreach (var x in new[] { -w / 2 + 1.5f, w / 2 - 1.5f }) Tree(V(c.x + x, 0, front + 5.5f), 2.6f, 5.5f);
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, V(c.x - 6 + i * 4, 0.45f, front + 3.2f), V(0.4f, 0.45f, 0.4f), metal, "Bollard");

            var foot = new Rect(c.x - w / 2, tz - d / 2, w, d);
            Solids.Add(foot);
            Map.Add((foot, Shapes.Hex(office ? "#3A4A6B" : "#A07C45"), 3));
            var door = V(c.x, 0, tz - d / 2 - 0.2f);
            var stand = V(c.x, 0, tz - d / 2 - 1.6f);
            if (office) { HaldenDoor = door; HaldenStand = stand; } else { VantageDoor = door; VantageStand = stand; }
            Roofs.Add((foot, TowerHeight + 1.2f));
            // The sniper nest on Halden's roof: the south parapet, west of the helipad, over Summit Street.
            if (office) HaldenNest = (V(c.x - w / 2 + 4.5f, TowerHeight + 1.25f, tz - d / 2 + 1.3f), V(c.x - w / 2 - 0.06f, 0, tz + 3), V(c.x - w / 2 - 1.4f, 0, tz + 3));
            Pins.Add((new Vector2(c.x, tz), Shapes.Hex(office ? "#3A4A6B" : "#A07C45"), office ? "Halden Tower" : "The Vantage"));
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
