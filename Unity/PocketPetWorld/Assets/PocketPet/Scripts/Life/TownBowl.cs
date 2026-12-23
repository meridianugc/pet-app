using UnityEngine;

namespace PocketPet
{
    /// Pinline Lanes, a retro bowling alley on the Maple City block next to Club Nova: a
    /// cream and teal building with a giant pin on the roof, a starburst neon sign and
    /// round porthole windows.
    public partial class Town
    {
        public Vector3 BowlDoor { get; private set; }
        public Vector3 BowlStand { get; private set; }

        void BowlBlock(Transform parent, Transform far, Rect inner)
        {
            var cream = Shapes.Mat(Shapes.Hex("#F3E9D2"), 0.25f);
            var teal = Shapes.Mat(Shapes.Hex("#1F8A8A"), 0.35f);
            var red = Shapes.Mat(Shapes.Hex("#D9473B"), 0.35f);
            var white = Shapes.Mat(Shapes.Hex("#FAFAF7"), 0.5f);
            var chrome = Shapes.Mat(Shapes.Hex("#C9CED8"), 0.95f);
            float cx = inner.center.x, front = inner.yMax - 2.2f, depth = 18, width = 28;
            float cz = front - depth / 2;
            Look.Ground(parent, Rect.MinMaxRect(inner.xMin, front - 0.2f, inner.xMax, inner.yMax), 0.03f, Look.Concrete(0.5f), "Bowl apron");

            Shapes.Box(parent, V(cx, 3.5f, cz), V(width, 7, depth), cream, "Pinline Lanes");
            Shapes.Box(parent, V(cx, 0.6f, front + 0.06f), V(width, 1.2f, 0.12f), teal, "Base stripe");
            Shapes.Box(parent, V(cx, 6.6f, front + 0.06f), V(width, 0.8f, 0.12f), teal, "Top stripe");
            Shapes.Box(parent, V(cx, 7.1f, cz), V(width + 0.4f, 0.25f, depth + 0.4f), red, "Roof edge");
            // A swooping canopy over the doors.
            var canopy = Shapes.Box(parent, V(cx, 3.6f, front + 1.6f), V(8, 0.25f, 3.2f), teal, "Canopy");
            canopy.transform.rotation = Quaternion.Euler(-6, 0, 0);
            foreach (var x in new[] { -3.6f, 3.6f }) Shapes.Cylinder(parent, V(cx + x, 1.75f, front + 2.9f), V(0.1f, 1.75f, 0.1f), chrome, "Canopy post");
            ClubNeon.Add(Shapes.Box(parent, V(cx, 3.46f, front + 1.6f), V(7.6f, 0.03f, 2.8f), Shapes.Glow(Shapes.Hex("#FFE7B0")), "Canopy glow").GetComponent<Renderer>());
            // Glass doors.
            var glass = Shapes.Mat(Shapes.Hex("#2E4A5C"), 0.9f);
            Shapes.Box(parent, V(cx - 0.55f, 1.25f, front + 0.05f), V(1.05f, 2.5f, 0.08f), glass, "Door");
            Shapes.Box(parent, V(cx + 0.55f, 1.25f, front + 0.05f), V(1.05f, 2.5f, 0.08f), glass, "Door");
            foreach (var x in new[] { -0.12f, 0.12f }) Shapes.Box(parent, V(cx + x, 1.2f, front + 0.13f), V(0.04f, 0.5f, 0.04f), chrome, "Handle");
            // Porthole windows glowing warm.
            foreach (var x in new[] { -11f, -8f, -5f, 5f, 8f, 11f })
            {
                var w = Shapes.Cylinder(parent, V(cx + x, 3.0f, front + 0.08f), V(1.6f, 0.04f, 1.6f), Shapes.Glow(Shapes.Hex("#FFD27A")), "Porthole");
                w.transform.rotation = Quaternion.Euler(90, 0, 0);
                ClubNeon.Add(w.GetComponent<Renderer>());
                var rim = Shapes.Cylinder(parent, V(cx + x, 3.0f, front + 0.05f), V(1.85f, 0.03f, 1.85f), chrome, "Porthole rim");
                rim.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            // The sign: a starburst behind the name.
            for (int i = 0; i < 8; i++)
            {
                var ray = Shapes.Box(parent, V(cx, 5.2f, front + 0.1f), V(0.18f, 3.4f, 0.04f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF6F61" : "#FFD23F")), "Starburst");
                ray.transform.rotation = Quaternion.Euler(0, 0, i * 22.5f);
                ClubNeon.Add(ray.GetComponent<Renderer>());
            }
            Sign(V(cx, 5.2f, front + 0.16f), 0, "PINLINE LANES", "#1F8A8A", 7.5f, 1.3f, parent);
            Sign(V(cx, 4.25f, front + 3.0f), 0, "BOWLING · ARCADE · PIZZA", "#D9473B", 4.6f, 0.45f, parent);
            // A giant pin on the roof.
            var pin = new GameObject("Roof pin").transform;
            pin.SetParent(parent, false);
            pin.position = V(cx - 9, 7.2f, cz + 2);
            Shapes.Cylinder(pin, V(0, 1.2f, 0), V(1.5f, 1.2f, 1.5f), white, "Pin body");
            Shapes.Ball(pin, V(0, 2.5f, 0), 1.9f, white, "Pin belly");
            Shapes.Cylinder(pin, V(0, 3.9f, 0), V(0.75f, 0.7f, 0.75f), white, "Pin neck");
            Shapes.Cylinder(pin, V(0, 3.75f, 0), V(0.82f, 0.08f, 0.82f), red, "Pin stripe");
            Shapes.Cylinder(pin, V(0, 4.05f, 0), V(0.82f, 0.08f, 0.82f), red, "Pin stripe");
            Shapes.Ball(pin, V(0, 4.75f, 0), 1.1f, white, "Pin head");
            pin.localRotation = Quaternion.Euler(0, 0, -8);
            // Planters with palms of fake grass, a bench, a bike rack.
            foreach (var x in new[] { -5.5f, 5.5f })
            {
                Shapes.Box(parent, V(cx + x, 0.35f, front + 0.8f), V(1.6f, 0.7f, 0.8f), teal, "Planter");
                for (int i = 0; i < 3; i++) Shapes.Ball(parent, V(cx + x - 0.5f + i * 0.5f, 0.95f, front + 0.8f), 0.7f, Shapes.Mat(Shapes.Hex("#3F8E4A"), 0.15f), "Shrub");
                Solids.Add(new Rect(cx + x - 0.8f, front + 0.4f, 1.6f, 0.8f));
            }
            var l = new GameObject("Bowl light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = V(cx, 3.0f, front + 2.4f);
            l.type = LightType.Point; l.range = 9; l.intensity = 1.5f; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
            l.enabled = false;
            ClubLights.Add(l);
            BowlDoor = V(cx, 0, front + 0.2f);
            BowlStand = V(cx, 0, front + 1.3f);
            var foot = new Rect(cx - width / 2, front - depth, width, depth);
            Solids.Add(foot);
            Map.Add((foot, Shapes.Hex("#1F8A8A"), 3));
            Pins.Add((new Vector2(cx, cz), Shapes.Hex("#FF6F61"), "Pinline Lanes"));
            var lot = Rect.MinMaxRect(inner.xMin + 1, inner.yMin + 1, inner.xMax - 1, front - depth - 1.5f);
            if (lot.height > 6)
            {
                Look.Ground(parent, lot, 0.035f, Look.Asphalt(), "Bowl lot");
                Map.Add((lot, MapLot, 2));
                string[] cars = { "bl-wagon", "bl-suv", "bl-hatch", "bl-v8" };
                for (int i = 0; i < 4; i++)
                    Catalog.Spawn(parent, new[] { cars[i] + "-lo", cars[i], "sedan" }, V(lot.xMin + 4.0f + i * 7f, 0, lot.center.y), i % 2 == 0 ? 0 : 180, V(2.0f, 0, 4.3f), true, "Parked car");
            }
            Shapes.Box(far, V(cx, 3.5f, cz), V(width, 7, depth), cream, "Bowl far");
        }
    }
}
