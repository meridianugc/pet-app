using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Club Nova on Hillcrest Road in Maple City: a black building with neon fins, a big
    /// sign, a marquee with bulbs, red carpet and a velvet rope, and a lot out back.
    /// The neon, the lights and the line outside come on at night (Life switches them).
    public partial class Town
    {
        public Vector3 ClubDoor { get; private set; }
        public Vector3 ClubStand { get; private set; }
        public Vector3 ClubLinePos { get; private set; }
        public readonly List<Renderer> ClubNeon = new List<Renderer>();
        public readonly List<Light> ClubLights = new List<Light>();
        public Material ClubNeonOff;
        public Transform ClubFront;

        void NightlifeBlock(Transform parent, Transform far, Rect inner)
        {
            var black = Shapes.Mat(Shapes.Hex("#141219"), 0.35f);
            var trim = Shapes.Mat(Shapes.Hex("#2A2433"), 0.6f);
            var gold = Shapes.Mat(Shapes.Hex("#D4AF37"), 0.85f);
            ClubNeonOff = Shapes.Mat(Shapes.Hex("#2B2533"), 0.5f);
            float cx = inner.center.x, front = inner.yMax - 2.2f, depth = 16, width = 30;
            float cz = front - depth / 2;
            Look.Ground(parent, Rect.MinMaxRect(inner.xMin, front - 0.2f, inner.xMax, inner.yMax), 0.03f, Look.Concrete(0.5f), "Club apron");

            // The building, with a slightly taller center bay.
            Shapes.Box(parent, V(cx, 4.5f, cz), V(width, 9, depth), black, "Club Nova");
            Shapes.Box(parent, V(cx, 5.5f, cz + 0.4f), V(12, 11, depth - 0.6f), black, "Club tower");
            Shapes.Box(parent, V(cx, 9.1f, cz), V(width + 0.4f, 0.3f, depth + 0.4f), trim, "Roof line");
            Shapes.Box(parent, V(cx, 11.1f, cz + 0.4f), V(12.4f, 0.3f, depth - 0.2f), trim, "Tower roof");
            // Neon fins down the front.
            for (int i = 0; i < 8; i++)
            {
                float x = i < 4 ? cx - 13.5f + i * 2.2f : cx + 6.9f + (i - 4) * 2.2f;
                var fin = Shapes.Box(parent, V(x, 4.6f, front + 0.06f), V(0.16f, 7.6f, 0.12f), i % 2 == 0 ? Shapes.Glow(Shapes.Hex("#FF2E88")) : Shapes.Glow(Shapes.Hex("#2EC5FF")), "Neon fin");
                ClubNeon.Add(fin.GetComponent<Renderer>());
            }
            // The sign, with a glowing frame.
            Sign(V(cx, 8.0f, front + 0.12f), 0, "CLUB NOVA", "#1A0F2E", 9.5f, 2.0f, parent);
            foreach (var (p, s) in new[] { (V(cx, 9.08f, front + 0.2f), V(9.9f, 0.1f, 0.1f)), (V(cx, 6.92f, front + 0.2f), V(9.9f, 0.1f, 0.1f)), (V(cx - 4.9f, 8.0f, front + 0.2f), V(0.1f, 2.26f, 0.1f)), (V(cx + 4.9f, 8.0f, front + 0.2f), V(0.1f, 2.26f, 0.1f)) })
                ClubNeon.Add(Shapes.Box(parent, p, s, Shapes.Glow(Shapes.Hex("#C13BFF")), "Sign neon").GetComponent<Renderer>());
            // Marquee over the doors with a row of bulbs.
            Shapes.Box(parent, V(cx, 3.5f, front + 1.4f), V(8.5f, 0.35f, 2.8f), trim, "Marquee");
            ClubNeon.Add(Shapes.Box(parent, V(cx, 3.3f, front + 1.4f), V(8.2f, 0.04f, 2.5f), Shapes.Glow(Shapes.Hex("#FFD27A")), "Marquee glow").GetComponent<Renderer>());
            for (int i = 0; i < 16; i++)
                ClubNeon.Add(Shapes.Ball(parent, V(cx - 4.0f + i * 0.533f, 3.72f, front + 2.82f), 0.14f, Shapes.Glow(Shapes.Hex("#FFE7A8")), "Bulb").GetComponent<Renderer>());
            Sign(V(cx, 4.05f, front + 2.8f), 0, "TONIGHT  ·  DJ KAIA", "#120E1A", 6.0f, 0.62f, parent);
            // Doors.
            var glass = Shapes.Mat(Shapes.Hex("#0B0A0E"), 0.9f);
            Shapes.Box(parent, V(cx - 0.55f, 1.25f, front + 0.05f), V(1.05f, 2.5f, 0.1f), glass, "Door");
            Shapes.Box(parent, V(cx + 0.55f, 1.25f, front + 0.05f), V(1.05f, 2.5f, 0.1f), glass, "Door");
            ClubNeon.Add(Shapes.Box(parent, V(cx, 2.6f, front + 0.12f), V(2.5f, 0.08f, 0.08f), Shapes.Glow(Shapes.Hex("#2EC5FF")), "Door neon").GetComponent<Renderer>());
            foreach (var x in new[] { -1.2f, 1.2f })
                ClubNeon.Add(Shapes.Box(parent, V(cx + x, 1.3f, front + 0.12f), V(0.08f, 2.6f, 0.08f), Shapes.Glow(Shapes.Hex("#2EC5FF")), "Door neon").GetComponent<Renderer>());
            foreach (var x in new[] { -0.12f, 0.12f }) Shapes.Box(parent, V(cx + x, 1.2f, front + 0.13f), V(0.04f, 0.5f, 0.04f), gold, "Handle");
            // Red carpet and the velvet rope for the line.
            Shapes.Box(parent, V(cx, 0.045f, front + 1.6f), V(2.2f, 0.02f, 3.0f), Shapes.Mat(Shapes.Hex("#8E1B2E"), 0.15f), "Red carpet");
            var rope = Shapes.Mat(Shapes.Hex("#8E1B2E"), 0.4f);
            for (int i = 0; i < 5; i++)
            {
                float x = cx + 2.2f + i * 2.0f;
                Shapes.Cylinder(parent, V(x, 0.5f, front + 1.6f), V(0.08f, 0.5f, 0.08f), gold, "Post");
                Shapes.Ball(parent, V(x, 1.04f, front + 1.6f), 0.1f, gold, "Post top");
                if (i < 4)
                {
                    var r = Shapes.Cylinder(parent, V(x + 1.0f, 0.86f, front + 1.6f), V(0.04f, 1.0f, 0.04f), rope, "Rope");
                    r.transform.rotation = Quaternion.Euler(0, 0, 90);
                }
            }
            Solids.Add(new Rect(cx + 2.0f, front + 1.4f, 8.4f, 0.4f));
            ClubLinePos = V(cx + 3.2f, 0, front + 0.9f);
            // Washes of colored light on the sidewalk at night.
            foreach (var (x, c) in new[] { (-7f, "#FF2E88"), (7f, "#2EC5FF"), (0f, "#C13BFF") })
            {
                var l = new GameObject("Club light").AddComponent<Light>();
                l.transform.SetParent(parent, false);
                l.transform.position = V(cx + x, 3.0f, front + 2.5f);
                l.type = LightType.Point; l.range = 9; l.intensity = 2.0f; l.color = Shapes.Hex(c); l.shadows = LightShadows.None;
                l.enabled = false;
                ClubLights.Add(l);
            }
            ClubFront = new GameObject("Club front").transform;
            ClubFront.SetParent(parent, false);
            ClubFront.position = V(cx, 0, front);
            ClubDoor = V(cx, 0, front + 0.2f);
            ClubStand = V(cx, 0, front + 1.3f);
            var foot = new Rect(cx - width / 2, front - depth, width, depth);
            Solids.Add(foot);
            Map.Add((foot, Shapes.Hex("#5E2A84"), 3));
            Pins.Add((new Vector2(cx, cz), Shapes.Hex("#C13BFF"), "Club Nova"));

            // The lot out back, with a few nice cars.
            var lot = Rect.MinMaxRect(inner.xMin + 1, inner.yMin + 1, inner.xMax - 1, front - depth - 1.5f);
            if (lot.height > 6)
            {
                Look.Ground(parent, lot, 0.035f, Look.Asphalt(), "Club lot");
                Map.Add((lot, MapLot, 2));
                for (float x = lot.xMin + 2.6f; x < lot.xMax - 1; x += 2.8f)
                    Shapes.Box(parent, V(x, 0.045f, lot.center.y), V(0.12f, 0.01f, lot.height - 3), White, "Bay");
                string[] cars = { "sedan-sports", "suv-luxury", "hatchback-sports", "race" };
                for (int i = 0; i < 4; i++)
                    Catalog.Spawn(parent, new[] { cars[i], "sedan" }, V(lot.xMin + 4.0f + i * 8.4f, 0, lot.center.y), i % 2 == 0 ? 0 : 180, V(2.0f, 0, 4.3f), true, "Parked car");
            }
            // From far away: a dark box with the sign glow.
            Shapes.Box(far, V(cx, 4.5f, cz), V(width, 9, depth), black, "Club far");
        }
            public Vector3 LoungeDoor { get; private set; }
        public Vector3 LoungeStand { get; private set; }
        public Transform LoungeFront;

        /// The Gilded Lounge next door: burgundy and gold, a black awning, warm windows,
        /// a valet stand and a doorman. Classy from the outside.
        void LoungeBlock(Transform parent, Transform far, Rect inner)
        {
            var wine = Shapes.Mat(Shapes.Hex("#4A1020"), 0.3f);
            var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f);
            var black = Shapes.Mat(Shapes.Hex("#141016"), 0.5f);
            float cx = inner.center.x, front = inner.yMax - 2.2f, depth = 14, width = 24;
            float cz = front - depth / 2;
            Look.Ground(parent, Rect.MinMaxRect(inner.xMin, front - 0.2f, inner.xMax, inner.yMax), 0.03f, Look.Concrete(0.5f), "Lounge apron");
            Shapes.Box(parent, V(cx, 4.0f, cz), V(width, 8, depth), wine, "Gilded Lounge");
            Shapes.Box(parent, V(cx, 8.1f, cz), V(width + 0.4f, 0.3f, depth + 0.4f), gold, "Cornice");
            Shapes.Box(parent, V(cx, 0.4f, front + 0.05f), V(width, 0.8f, 0.1f), black, "Base");
            // Warm frosted windows either side of the door.
            foreach (var x in new[] { -8f, -4.5f, 4.5f, 8f })
            {
                ClubNeon.Add(Shapes.Box(parent, V(cx + x, 2.4f, front + 0.06f), V(2.2f, 2.4f, 0.06f), Shapes.Glow(Shapes.Hex("#B5475E")), "Window").GetComponent<Renderer>());
                Shapes.Box(parent, V(cx + x, 2.4f, front + 0.1f), V(2.4f, 2.6f, 0.04f), gold, "Window frame").transform.localScale = V(1, 1, 1);
            }
            Sign(V(cx, 6.2f, front + 0.12f), 0, "THE GILDED LOUNGE", "#1A0A10", 10f, 1.6f, parent);
            foreach (var (p, s) in new[] { (V(cx, 7.05f, front + 0.2f), V(10.3f, 0.08f, 0.08f)), (V(cx, 5.35f, front + 0.2f), V(10.3f, 0.08f, 0.08f)) })
                ClubNeon.Add(Shapes.Box(parent, p, s, Shapes.Glow(Shapes.Hex("#FFC27A")), "Sign light").GetComponent<Renderer>());
            Sign(V(cx, 4.35f, front + 2.3f), 0, "GENTLEMEN'S CLUB  ·  21+", "#141016", 4.2f, 0.45f, parent);
            // Black awning out to the curb, gold posts, red carpet.
            Shapes.Box(parent, V(cx, 3.8f, front + 1.3f), V(3.6f, 0.2f, 2.6f), black, "Awning");
            foreach (var x in new[] { -1.7f, 1.7f }) Shapes.Cylinder(parent, V(cx + x, 1.9f, front + 2.5f), V(0.08f, 1.9f, 0.08f), gold, "Awning post");
            ClubNeon.Add(Shapes.Box(parent, V(cx, 3.68f, front + 1.3f), V(3.3f, 0.03f, 2.3f), Shapes.Glow(Shapes.Hex("#FFD9A0")), "Awning glow").GetComponent<Renderer>());
            Shapes.Box(parent, V(cx, 0.045f, front + 1.4f), V(2.0f, 0.02f, 2.6f), Shapes.Mat(Shapes.Hex("#6E1426"), 0.15f), "Carpet");
            Shapes.Box(parent, V(cx - 0.5f, 1.2f, front + 0.05f), V(0.95f, 2.4f, 0.1f), black, "Door");
            Shapes.Box(parent, V(cx + 0.5f, 1.2f, front + 0.05f), V(0.95f, 2.4f, 0.1f), black, "Door");
            foreach (var x in new[] { -0.1f, 0.1f }) Shapes.Box(parent, V(cx + x, 1.2f, front + 0.13f), V(0.04f, 0.45f, 0.04f), gold, "Handle");
            // Topiaries and the valet stand.
            foreach (var x in new[] { -2.6f, 2.6f })
            {
                Shapes.Box(parent, V(cx + x, 0.35f, front + 0.7f), V(0.6f, 0.7f, 0.6f), black, "Planter");
                Shapes.Ball(parent, V(cx + x, 1.15f, front + 0.7f), 0.8f, Shapes.Mat(Shapes.Hex("#2E5A32"), 0.1f), "Topiary");
                Solids.Add(new Rect(cx + x - 0.35f, front + 0.35f, 0.7f, 0.7f));
            }
            Shapes.Box(parent, V(cx + 5.5f, 0.6f, front + 1.6f), V(0.7f, 1.2f, 0.5f), black, "Valet stand");
            Sign(V(cx + 5.5f, 1.35f, front + 1.86f), 0, "VALET", "#C9A227", 0.7f, 0.22f, parent);
            Solids.Add(new Rect(cx + 5.1f, front + 1.3f, 0.8f, 0.6f));
            var l = new GameObject("Lounge light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = V(cx, 3.2f, front + 2.2f);
            l.type = LightType.Point; l.range = 8; l.intensity = 1.6f; l.color = Shapes.Hex("#FFC98A"); l.shadows = LightShadows.None;
            l.enabled = false;
            ClubLights.Add(l);
            LoungeFront = new GameObject("Lounge front").transform;
            LoungeFront.SetParent(parent, false);
            LoungeFront.position = V(cx, 0, front);
            LoungeDoor = V(cx, 0, front + 0.2f);
            LoungeStand = V(cx, 0, front + 1.3f);
            var foot = new Rect(cx - width / 2, front - depth, width, depth);
            Solids.Add(foot);
            Map.Add((foot, Shapes.Hex("#6E1426"), 3));
            Pins.Add((new Vector2(cx, cz), Shapes.Hex("#C9A227"), "Gilded Lounge"));
            var lot = Rect.MinMaxRect(inner.xMin + 1, inner.yMin + 1, inner.xMax - 1, front - depth - 1.5f);
            if (lot.height > 6)
            {
                Look.Ground(parent, lot, 0.035f, Look.Asphalt(), "Lounge lot");
                Map.Add((lot, MapLot, 2));
                string[] cars = { "suv-luxury", "sedan-sports", "suv-luxury" };
                for (int i = 0; i < 3; i++)
                    Catalog.Spawn(parent, new[] { cars[i], "sedan" }, V(lot.xMin + 5.0f + i * 9f, 0, lot.center.y), i % 2 == 0 ? 0 : 180, V(2.0f, 0, 4.3f), true, "Parked car");
            }
            Shapes.Box(far, V(cx, 4.0f, cz), V(width, 8, depth), wine, "Lounge far");
        }
    }
}
