using UnityEngine;

namespace PocketPet
{
    /// Palm Shores part 3, the world side: the six beach businesses' buildings and doors,
    /// the cliffside homes you can buy in Realty, bonfires and weekend fireworks.
    public partial class Town
    {
        /// The bluff-top mansions sold in the Realty app (x along Shore Boulevard; they sit at z -668).
        public static readonly float[] BeachHomeX = { -450, -382, -314, -246, -178, -144 };
        public const float BeachHomeZ = -668;
        public static Vector3 BeachHomeStand(int i) => new Vector3(BeachHomeX[i], 0, -660.1f);
        public static readonly Vector3 TikiAt = new Vector3(255, 0, -664);
        public static readonly Vector3 HeliPad = new Vector3(712, 0, -667);
        public static readonly Vector3 RideRollAt = new Vector3(140, 0, -659);
        public static readonly float[] FirePitX = { 260, 390, 520 };
        public const float FirePitZ = -682;
        public static readonly float[] LifeguardX = { 40, 210, 470 };
        public static Vector3 LifeguardStand(int i) => new Vector3(LifeguardX[i] + 2.2f, 0, -666.5f);

        Transform heliRotor;
        readonly System.Collections.Generic.List<GameObject> bonfires = new System.Collections.Generic.List<GameObject>();
        /// Bonfires burn from 7 PM to 1 AM.
        public bool BonfiresLit { set { foreach (var b in bonfires) if (b.activeSelf != value) b.SetActive(value); } }

        static void SetSite(string id, Vector3 door, float inward)
        {
            var s = Site(id);
            if (s == null) return;
            s.Door = door;
            s.Face = inward;
            s.Stand = door + Quaternion.Euler(0, inward, 0) * new Vector3(0, 0, -1.4f);
        }

        void PalmBizSites()
        {
            var wood = Shapes.Mat(Shapes.Hex("#8A6A48"), 0.15f);
            // Sunset Pier: the pier office in the third booth.
            var pierSite = Site("pier");
            if (pierSite != null) FrontDoor(pierSite, V(PierX - 3.48f, 0, -708), 270, Shapes.Mat(Shapes.Hex("#1F6FB2"), 0.4f));
            // Swell Surf: the side door of the shack.
            SetSite("surf", SurfShack + V(3.6f, 0, -1.6f), 270);

            // Tiki Tide: a thatched bar on the sand.
            {
                var g = new GameObject("Tiki Tide").transform; g.SetParent(root, false);
                var a = TikiAt;
                var straw = Shapes.Mat(Shapes.Hex("#C9A66B"), 0.05f);
                var bamboo = Shapes.Mat(Shapes.Hex("#B58A4C"), 0.2f);
                Shapes.Box(g, a + V(0, 0.15f, 0), V(9, 0.3f, 6), Plank, "Bar deck");
                foreach (var dx in new[] { -4.2f, 4.2f }) foreach (var dz in new[] { -2.7f, 2.7f }) Shapes.Cylinder(g, a + V(dx, 1.75f, dz), V(0.22f, 1.6f, 0.22f), bamboo, "Bamboo post");
                foreach (var side in new[] { -1, 1 })
                {
                    var r = Shapes.Box(g, a + V(0, 3.8f, side * 1.7f), V(10.4f, 0.35f, 4.2f), straw, "Thatch");
                    r.transform.localRotation = Quaternion.Euler(side * -24, 0, 0);
                }
                Shapes.Box(g, a + V(0, 4.7f, 0), V(10.4f, 0.3f, 0.6f), straw, "Ridge");
                Shapes.Box(g, a + V(0, 0.85f, 2.6f), V(7.4f, 1.1f, 0.6f), bamboo, "Bar counter");
                Shapes.Box(g, a + V(0, 1.43f, 2.65f), V(7.8f, 0.08f, 0.9f), wood, "Bar top");
                for (int i = 0; i < 5; i++)
                {
                    float x = a.x - 3 + i * 1.5f;
                    Shapes.Cylinder(g, V(x, 0.4f, a.z + 3.6f), V(0.08f, 0.4f, 0.08f), Pole, "Stool leg");
                    Shapes.Cylinder(g, V(x, 0.82f, a.z + 3.6f), V(0.45f, 0.05f, 0.45f), straw, "Stool seat");
                }
                for (int i = 0; i < 6; i++) Shapes.Cylinder(g, a + V(-2.6f + i * 1.0f, 1.65f, 2.45f), V(0.12f, 0.15f, 0.12f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFB347" : "#7FE0D0")), "Drink");
                foreach (var dx in new[] { -5.4f, 5.4f })
                    foreach (var dz in new[] { -3.2f, 3.2f })
                    {
                        Shapes.Cylinder(g, a + V(dx, 1.0f, dz), V(0.1f, 1.0f, 0.1f), bamboo, "Tiki torch");
                        Shapes.Ball(g, a + V(dx, 2.15f, dz), 0.3f, Shapes.Glow(Shapes.Hex("#FF9A3C")), "Torch flame");
                    }
                Sign(a + V(0, 3.1f, 3.0f), 0, "TIKI TIDE", "#E07A2E", 4.4f, 0.8f, g);
                Solids.Add(new Rect(a.x - 4.5f, a.z - 3, 9, 5.9f));
                SetSite("tiki", a + V(0, 0, 3.2f), 180);
                Pins.Add((new Vector2(a.x, a.z), Shapes.Hex("#E07A2E"), "Tiki Tide"));
            }

            // Coastal Air Tours: an office and a helipad on the harbor quay.
            {
                var g = new GameObject("Coastal Air Tours").transform; g.SetParent(root, false);
                var foot = Rect.MinMaxRect(728, -662, 752, -650);
                Shapes.Box(g, V(foot.center.x, 2.2f, foot.center.y), V(foot.width, 4.4f, foot.height), Stucco, "Air tours office");
                Shapes.Box(g, V(foot.center.x, 3.6f, foot.center.y), V(foot.width + 0.1f, 0.5f, foot.height + 0.1f), Shapes.Mat(Shapes.Hex("#E2463F"), 0.4f), "Stripe");
                Shapes.Box(g, V(foot.xMin - 0.04f, 2.0f, foot.center.y + 3.5f), V(0.08f, 2.2f, 4), SeaGlass, "Window");
                Solid(foot, 4.6f, MapBlock);
                var site = Site("air");
                if (site != null) FrontDoor(site, V(foot.xMin, 0, foot.center.y - 2), 90, Shapes.Mat(Shapes.Hex("#E2463F"), 0.4f));
                Sign(V(foot.xMin - 0.1f, 5.2f, foot.center.y), 270, "COASTAL AIR TOURS", "#E2463F", 8, 0.9f, g);
                var h = HeliPad;
                Shapes.Cylinder(g, h + V(0, 0.05f, 0), V(13, 0.05f, 13), Shapes.Mat(Shapes.Hex("#3A3F4A"), 0.3f), "Helipad");
                Shapes.Cylinder(g, h + V(0, 0.07f, 0), V(11, 0.04f, 11), Shapes.Mat(Shapes.Hex("#FFD166"), 0.3f), "Pad ring");
                Shapes.Cylinder(g, h + V(0, 0.09f, 0), V(10.2f, 0.04f, 10.2f), Shapes.Mat(Shapes.Hex("#3A3F4A"), 0.3f), "Pad inner");
                var white = Shapes.Mat(Color.white, 0.3f);
                Shapes.Box(g, h + V(-1.2f, 0.12f, 0), V(0.5f, 0.02f, 3.4f), white, "H");
                Shapes.Box(g, h + V(1.2f, 0.12f, 0), V(0.5f, 0.02f, 3.4f), white, "H");
                Shapes.Box(g, h + V(0, 0.12f, 0), V(2.4f, 0.02f, 0.5f), white, "H");
                // The helicopter, parked a little off the H.
                var heli = new GameObject("Tour helicopter").transform; heli.SetParent(g, false);
                heli.position = h + V(0, 0, 0.5f); heli.rotation = Quaternion.Euler(0, 200, 0);
                var red = Shapes.Mat(Shapes.Hex("#E2463F"), 0.65f);
                var body = Shapes.Ball(heli, V(0, 1.5f, 0), 1, red, "Cabin");
                body.transform.localPosition = V(0, 1.5f, 0); body.transform.localScale = V(2.2f, 2.0f, 3.8f);
                var glass = Shapes.Ball(heli, V(0, 1.75f, 1.1f), 1, Shapes.Mat(new Color(0.45f, 0.65f, 0.8f, 0.8f), 0.95f), "Canopy");
                glass.transform.localPosition = V(0, 1.75f, 1.1f); glass.transform.localScale = V(1.9f, 1.4f, 1.9f);
                var boom = Shapes.Box(heli, V(0, 1.8f, -3.6f), V(0.35f, 0.35f, 4.4f), red, "Tail boom");
                boom.transform.localPosition = V(0, 1.8f, -3.6f);
                var fin = Shapes.Box(heli, V(0, 2.4f, -5.7f), V(0.1f, 1.2f, 0.7f), red, "Tail fin");
                fin.transform.localPosition = V(0, 2.4f, -5.7f);
                foreach (var x in new[] { -0.9f, 0.9f })
                {
                    var skid = Shapes.Box(heli, V(x, 0.12f, 0), V(0.12f, 0.12f, 3.6f), Pole, "Skid");
                    skid.transform.localPosition = V(x, 0.12f, 0);
                }
                heliRotor = new GameObject("Rotor").transform; heliRotor.SetParent(heli, false); heliRotor.localPosition = V(0, 2.75f, 0);
                foreach (var yaw in new[] { 0f, 90f })
                {
                    var blade = Shapes.Box(heliRotor, Vector3.zero, V(0.3f, 0.05f, 9.5f), Pole, "Blade");
                    blade.transform.localPosition = Vector3.zero; blade.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                }
                Solids.Add(new Rect(h.x - 2.4f, h.z - 3.2f, 4.8f, 6.4f));
                Pins.Add((new Vector2(h.x, h.z), Shapes.Hex("#E2463F"), "Coastal Air Tours"));
            }

            // Ride and Roll: a rental kiosk below the boardwalk, with a rack of cruisers and scooters.
            {
                var g = new GameObject("Ride and Roll").transform; g.SetParent(root, false);
                var a = RideRollAt;
                Shapes.Box(g, a + V(0, 1.3f, -0.5f), V(4, 2.6f, 2.6f), Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.3f), "Kiosk");
                Shapes.Box(g, a + V(0, 2.75f, 0.2f), V(4.6f, 0.2f, 3.8f), Shapes.Mat(Shapes.Hex("#F2B705"), 0.4f), "Awning");
                Sign(a + V(0, 3.3f, 0.9f), 0, "RIDE AND ROLL", "#F2B705", 3.8f, 0.6f, g);
                string[] paint = { "#4F9BD9", "#E86A9A", "#3DDC97", "#F2803A", "#9B6BD9" };
                for (int i = 0; i < 6; i++)
                {
                    var b = new GameObject("Bike").transform; b.SetParent(g, false);
                    b.position = a + V(3.4f + i * 0.75f, 0, -0.5f);
                    var m = Shapes.Mat(Shapes.Hex(paint[i % paint.Length]), 0.5f);
                    foreach (var dz in new[] { -0.55f, 0.55f })
                    {
                        var w = Shapes.Cylinder(b, V(0, 0.35f, dz), V(0.7f, 0.03f, 0.7f), Shapes.Mat(Shapes.Hex("#1C1D22"), 0.3f), "Wheel");
                        w.transform.localPosition = V(0, 0.35f, dz); w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    }
                    var fr = Shapes.Box(b, V(0, 0.62f, 0), V(0.06f, 0.08f, 1.1f), m, "Frame"); fr.transform.localPosition = V(0, 0.62f, 0);
                    var bar = Shapes.Box(b, V(0, 1.0f, 0.5f), V(0.55f, 0.05f, 0.05f), Pole, "Bars"); bar.transform.localPosition = V(0, 1.0f, 0.5f);
                    var seat = Shapes.Box(b, V(0, 0.92f, -0.3f), V(0.18f, 0.06f, 0.26f), Shapes.Mat(Shapes.Hex("#3A2A20"), 0.3f), "Seat"); seat.transform.localPosition = V(0, 0.92f, -0.3f);
                }
                Solids.Add(new Rect(a.x - 2.1f, a.z - 1.9f, 8.6f, 2.8f));
                SetSite("rideroll", a + V(0, 0, 0.9f), 180);
            }

            // Doors on the cliffside homes for sale in Realty.
            var glassDoor = Shapes.Mat(Shapes.Hex("#24303E"), 0.92f);
            foreach (var x in BeachHomeX)
            {
                Shapes.Box(root, V(x, 1.2f, -661.95f), V(1.9f, 2.4f, 0.08f), glassDoor, "Front door");
                Shapes.Box(root, V(x, 0.05f, -661.0f), V(2.6f, 0.1f, 1.2f), Shapes.Mat(Shapes.Hex("#CFC9BF"), 0.2f), "Step");
            }

            // Bonfires in the fire pits after dark.
            foreach (var x in FirePitX)
            {
                var f = new GameObject("Bonfire").transform; f.SetParent(root, false);
                f.position = V(x, 0, FirePitZ);
                Shapes.Ball(f, V(0, 0.55f, 0), 0.9f, Shapes.Glow(Shapes.Hex("#FF8A2A")), "Flame").transform.localScale = V(0.9f, 1.3f, 0.9f);
                Shapes.Ball(f, V(0, 0.9f, 0), 0.5f, Shapes.Glow(Shapes.Hex("#FFD36A")), "Flame core").transform.localScale = V(0.5f, 0.9f, 0.5f);
                foreach (var b in f.GetComponentsInChildren<Transform>()) if (b != f) b.localPosition = b.name == "Flame" ? V(0, 0.55f, 0) : V(0, 0.9f, 0);
                bonfires.Add(f.gameObject);
                Solids.Add(new Rect(x - 1.5f, FirePitZ - 1.5f, 3, 3));
            }
            Pins.Add((new Vector2(SurfShack.x, SurfShack.z), Shapes.Hex("#2EC4B6"), "Swell Surf"));
            Pins.Add((new Vector2(PierX - 30, PierEnd - 20), Shapes.Hex("#E2463F"), "Pacific Plunge"));
        }

        void TickPalmBiz(float dt)
        {
            if (heliRotor != null) heliRotor.Rotate(0, 30 * dt, 0, Space.Self);
            foreach (var b in bonfires)
                if (b.activeSelf)
                {
                    float k = 1 + Mathf.PerlinNoise(Time.time * 3, b.transform.position.x) * 0.25f;
                    b.transform.localScale = V(1, k, 1);
                }
        }
    }
}
