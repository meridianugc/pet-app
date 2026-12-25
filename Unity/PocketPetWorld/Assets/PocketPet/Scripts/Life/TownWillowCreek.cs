using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Willow Creek, the suburb in the east valley off US 287: Creek Lane's two rows of houses either side of
    /// Willow Creek Drive (some with FOR SALE signs out front), the little park at the end of the drive and
    /// the creek itself. Houses are the same house maker as Maple Lane. A Place: Far is the houses, park,
    /// trees and creek; Near is the snowmen, sleds, bins and hoops in the yards.
    public partial class Town
    {
        public const float CreekLaneZ = 1050, WillowCreekZ = 1120;
        static readonly float[] WillowWestX = { -980, -967, -954, -941, -928 };
        static readonly float[] WillowEastX = { -878, -865, -852, -839, -826, -813, -800 };
        const float WillowLotW = 8, WillowLotD = 9.5f, WillowFront = 9.2f;
        /// Lots with a FOR SALE sign: (north side?, x).
        static readonly (bool north, float x)[] WillowForSale = { (true, -954), (true, -839), (false, -967), (false, -813) };

        static float WillowCreekLine(float x) => WillowCreekZ + 3.5f * Mathf.Sin(x / 23f) + 1.6f * Mathf.Sin(x / 9f + 1.3f);

        void WillowCreekRoads()
        {
            Roads.Add(new Road { Name = "Creek Lane", Horizontal = true, At = CreekLaneZ, From = -992, To = -786, Width = 8 });
            ValleyClear.Add(Rect.MinMaxRect(-998, CreekLaneZ - 36, -780, WillowCreekZ + 9));
            Places.Add(new PocketPet.Place { Id = "Willow Creek", Area = Rect.MinMaxRect(-998, CreekLaneZ - 36, -780, WillowCreekZ + 9), Far = WillowCreekFar, Near = WillowCreekNear });
        }

        static readonly HouseKind[] WillowKinds = { HouseKind.Craftsman, HouseKind.Cape, HouseKind.Colonial, HouseKind.Foursquare, HouseKind.Tudor, HouseKind.Craftsman, HouseKind.Victorian, HouseKind.Cape, HouseKind.Colonial, HouseKind.Foursquare, HouseKind.Craftsman, HouseKind.Tudor };

        IEnumerator WillowCreekFar(Transform holder)
        {
            var keep = root; root = holder;
            int n = 60;
            foreach (bool north in new[] { true, false })
                foreach (var xs in new[] { WillowWestX, WillowEastX })
                {
                    float z = north ? CreekLaneZ + WillowFront : CreekLaneZ - WillowFront;
                    var kit = new Kit { Chart = true };
                    var fronts = OpenFronts(Rect.MinMaxRect(xs[0] - 6, north ? z - 3 : z - WillowLotD - 15, xs[xs.Length - 1] + 6, north ? z + WillowLotD + 20 : z + 3));
                    for (int i = 0; i < xs.Length; i++, n++)
                    {
                        var kind = WillowKinds[(n * 5 + (north ? 0 : 3)) % WillowKinds.Length];
                        MapleLot(kit, fronts, V(xs[i], 0, z), north ? Vector3.back : Vector3.forward, kind, n, WillowLotW, WillowLotD, north ? 18 : 12.5f, north);
                    }
                    CloseFronts(fronts, kit, "Willow Creek " + (north ? "north" : "south") + (xs == WillowWestX ? " west" : " east"));
                    // A tree by the walk between every other pair.
                    for (int i = 0; i + 1 < xs.Length; i += 2) Tree(V((xs[i] + xs[i + 1]) / 2, 0, north ? z - 2.0f : z + 2.0f), 2.4f, 5.2f);
                    yield return null;
                }
            // FOR SALE signs on the lots that are up for grabs.
            foreach (var (north, x) in WillowForSale)
            {
                float z = north ? CreekLaneZ + WillowFront - 3.2f : CreekLaneZ - WillowFront + 3.2f; var post = PineTrim;
                Shapes.Box(holder, V(x + 2.6f, 0.7f, z), V(0.1f, 1.4f, 0.1f), post, "Sale post");
                Shapes.Box(holder, V(x + 3.3f, 1.4f, z), V(1.5f, 0.08f, 0.08f), post, "Sale arm");
                Sign(V(x + 3.4f, 1.0f, z), north ? 180 : 0, "FOR SALE", "#C9452F", 1.3f, 0.5f, holder);
            }
            yield return null;
            // Willow Creek Park at the end of the drive: benches, a gazebo, trees, and the creek with a footbridge.
            var park = Rect.MinMaxRect(WillowJctX - 26, 1096, WillowJctX + 26, WillowCreekZ - 5);
            var water = new Kit(); var ice = Shapes.Mat(Shapes.Hex("#DDEBF3"), 0.7f); var wm = Surf.Water("#2A5D6E", 0.5f);
            for (float x = -996; x < -782; x += 4)
            {
                float z0 = WillowCreekLine(x), z1 = WillowCreekLine(x + 4);
                water.Face(wm, V(x, 0.04f, z0 - 2.4f), V(x, 0.04f, z0 + 2.4f), V(x + 4, 0.04f, z1 + 2.4f), V(x + 4, 0.04f, z1 - 2.4f), Vector2.one * 0.25f);
                foreach (int e in new[] { -1, 1 }) water.Face(ice, V(x, 0.06f, z0 + e * 2.4f), V(x, 0.06f, z0 + e * 3.3f), V(x + 4, 0.06f, z1 + e * 3.3f), V(x + 4, 0.06f, z1 + e * 2.4f), Vector2.one * 0.5f);
                if (Mathf.Abs(x + 2 - WillowJctX) > 2.2f) Solids.Add(Rect.MinMaxRect(x, Mathf.Min(z0, z1) - 2.3f, x + 4, Mathf.Max(z0, z1) + 2.3f));
                Map.Add((Rect.MinMaxRect(x, Mathf.Min(z0, z1) - 2.4f, x + 4, Mathf.Max(z0, z1) + 2.4f), Shapes.Hex("#4F93C0"), 2));
            }
            water.Build(holder, "Willow Creek", false, true);
            float bz = WillowCreekLine(WillowJctX);
            Place(V(WillowJctX, 0, bz), 8, "Willow Creek footbridge", (k, snow, lit) =>
            {
                var plank = Surf.Get("timber", "#94744F", 0.8f);
                for (float z = -4.6f; z < 4.6f; z += 0.26f) { float y = 0.35f + 0.5f * Mathf.Cos(z / 4.6f * Mathf.PI / 2); k.Box(plank, V(0, y, z), V(2.2f, 0.07f, 0.24f), 0, 0.5f); }
                foreach (int e in new[] { -1, 1 })
                    for (float z = -4.6f; z < 4.5f; z += 1.15f)
                    {
                        float y0 = 0.35f + 0.5f * Mathf.Cos(z / 4.6f * Mathf.PI / 2), y1 = 0.35f + 0.5f * Mathf.Cos((z + 1.15f) / 4.6f * Mathf.PI / 2);
                        k.Tube(Hewn, V(e * 1.05f, y0, z), V(e * 1.05f, y0 + 1.0f, z), 0.05f, 6); k.Tube(Hewn, V(e * 1.05f, y0 + 1.0f, z), V(e * 1.05f, y1 + 1.0f, z + 1.15f), 0.045f, 6);
                        snow.Heap(V(e * 1.05f, y0 + 1.02f, z + 0.6f), 0.08f, 0.04f, 3, 0, 6, 3);
                    }
            });
            Look.Ground(holder, Rect.MinMaxRect(WillowJctX - 1.1f, 1110, WillowJctX + 1.1f, bz - 4.6f), 0.01f, Surf.Get("gravel", "#B9B2A6"), "Park path");
            Place(V(WillowJctX + 14, 0, 1104), 6, "Willow Creek gazebo", (k, snow, lit) =>
            {
                var white = Surf.Get("timber", "#F2EEE4", 0.8f); var roofM = Surf.Get("shingle", "#3F5E4C");
                k.Cyl(Surf.Get("planks", "#8A6A4C"), V(0, 0, 0), 3.2f, 0.45f, 8);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Tube(white, V(Mathf.Cos(a) * 2.9f, 0.45f, Mathf.Sin(a) * 2.9f), V(Mathf.Cos(a) * 2.9f, 3.0f, Mathf.Sin(a) * 2.9f), 0.09f, 8); if (i != 6) k.Tube(white, V(Mathf.Cos(a) * 2.9f, 1.25f, Mathf.Sin(a) * 2.9f), V(Mathf.Cos(a + Mathf.PI / 4) * 2.9f, 1.25f, Mathf.Sin(a + Mathf.PI / 4) * 2.9f), 0.05f, 6); }
                k.Cyl(roofM, V(0, 3.0f, 0), 3.6f, 1.8f, 8, true, 0.5f, 0.15f); snow.Heap(V(0, 3.05f, 0), 3.4f, 1.55f, 1, 22.5f, 8, 4);
                k.Tube(PineIron, V(0, 4.7f, 0), V(0, 5.4f, 0), 0.04f, 6);
                Bulbs(k, V(-2.9f, 2.9f, 0), V(2.9f, 2.9f, 0), 0.25f, 3);
            });
            Solids.Add(new Rect(WillowJctX + 11, 1101, 6, 6));
            for (int i = 0; i < 4; i++) Bench(holder, V(WillowJctX - 20 + i * 8 + (i > 1 ? 16 : 0), 0, 1108), 180);
            for (float x = park.xMin; x < park.xMax; x += 9) if (Mathf.Abs(x - WillowJctX) > 4 && Mathf.Abs(x - WillowJctX - 14) > 6) Tree(V(x, 0, WillowCreekLine(x) - 5.5f), 3.0f, 6.5f);
            for (float x = -990; x < -786; x += 17) if (x < park.xMin - 4 || x > park.xMax + 4) Tree(V(x, 0, WillowCreekLine(x) - 5), 3.2f, 7f);
            Sign(V(WillowJctX - 8, 1.8f, 1094.5f), 0, "WILLOW CREEK PARK", "#3E6B4F", 3.6f, 0.8f, holder);
            Sign(V(WillowJctX + 7.5f, 2.2f, US287ValleyZ + 16), 0, "WILLOW CREEK", "#3E6B4F", 4.0f, 1.0f, holder);
            Pins.Add((new Vector2(-880, CreekLaneZ), Shapes.Hex("#5AA06A"), "Willow Creek"));
            root = keep;
        }

        IEnumerator WillowCreekNear(Transform holder)
        {
            var n = new Kit { Chart = true }; var rng = new System.Random(121);
            string[] bins = { "#2F5D3A", "#2A4A6E", "#3A3A3A" };
            int lot = 0;
            foreach (bool north in new[] { true, false })
                foreach (var xs in new[] { WillowWestX, WillowEastX })
                {
                    float z = north ? CreekLaneZ + WillowFront : CreekLaneZ - WillowFront, s = north ? 1 : -1;
                    foreach (var x in xs)
                    {
                        lot++;
                        // A bin at the curb.
                        var b = V(x + 3.0f, 0, CreekLaneZ + s * 6.3f);
                        n.Box(Pt(bins[lot % 3], 0.4f), b + V(0, 0.5f, 0), V(0.6f, 1.0f, 0.7f)); n.Box(Pt(bins[lot % 3], 0.4f), b + V(0, 1.03f, -s * 0.03f), V(0.64f, 0.06f, 0.76f)); n.Box(PineSnow, b + V(0, 1.07f, 0), V(0.5f, 0.04f, 0.6f));
                        // Snowmen in some yards, a sled leaning by the step in others, a hoop over a few drives.
                        int what = rng.Next(4);
                        var yard = V(x + (rng.Next(2) == 0 ? -2.2f : 2.2f), 0, z - s * 2.4f);
                        if (what == 0)
                        {
                            n.Dome(PineSnow, yard, 0.5f, 0.85f, 12, 4); n.Dome(PineSnow, yard + V(0, 0.75f, 0), 0.36f, 0.62f, 12, 4); n.Dome(PineSnow, yard + V(0, 1.3f, 0), 0.25f, 0.45f, 10, 4);
                            n.Tube(Pt("#E8742A", 0.4f), yard + V(0, 1.5f, -s * 0.22f), yard + V(0, 1.5f, -s * 0.42f), 0.04f, 6, true, 0.005f);
                            n.Tube(Pt(rng.Next(2) == 0 ? "#B3342B" : "#2D6CDF", 0.3f), yard + V(-0.3f, 1.27f, 0), yard + V(0.3f, 1.27f, 0), 0.07f, 6);
                            foreach (int e in new[] { -1, 1 }) n.Tube(Hewn, yard + V(e * 0.3f, 1.0f, 0), yard + V(e * 0.75f, 1.35f, 0), 0.02f, 4, false);
                            n.Cyl(Pt("#1B1B1B", 0.4f), yard + V(0, 1.72f, 0), 0.18f, 0.25f, 10);
                        }
                        else if (what == 1)
                        {
                            var sl = yard + V(0, 0.05f, 0); n.Box(Pt("#C8322E", 0.5f), sl + V(0, 0.1f, 0), V(0.5f, 0.05f, 1.2f), rng.Next(360)); n.Tube(PineIron, sl + V(-0.22f, 0.04f, -0.6f), sl + V(-0.22f, 0.04f, 0.6f), 0.015f, 4);
                        }
                        else if (what == 2)
                        {
                            var h = V(x - s * 2.2f, 0, z - s * 0.3f); n.Tube(Pt("#2B2D30", 0.5f), h, h + V(0, 3.05f, 0), 0.05f, 6); n.Box(Pt("#F4F1EA", 0.4f), h + V(0, 3.2f, -s * 0.1f), V(1.1f, 0.75f, 0.04f));
                            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; n.Tube(Pt("#E8742A", 0.5f), h + V(Mathf.Cos(a) * 0.23f, 3.0f, -s * (0.35f + Mathf.Sin(a) * 0.23f)), h + V(Mathf.Cos(a + 0.63f) * 0.23f, 3.0f, -s * (0.35f + Mathf.Sin(a + 0.63f) * 0.23f)), 0.012f, 4, false); }
                        }
                    }
                    yield return null;
                }
            n.Build(holder, "Willow Creek yards", true, true);
        }
    }
}
