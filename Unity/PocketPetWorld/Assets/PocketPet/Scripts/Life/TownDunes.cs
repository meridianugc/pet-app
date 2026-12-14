using UnityEngine;

namespace PocketPet
{
    /// Dune Road (exit off Loop 1 west) out to Sandline Dunes and the Sandline Rentals
    /// shack, with its lot of rides.
    public partial class Town
    {
        public Vector3 RentalLot => V(-216, 0, -217);
        public Vector3 RentalDoor => V(-214, 0, -195.2f);

        void DuneRoads()
        {
            Roads.Add(new Road { Name = "Dune Road", Horizontal = true, At = Dunes.RoadZ, From = Dunes.Area.xMax, To = LoopW, Width = 8 });
        }

        void DuneLand()
        {
            var land = new GameObject("Sandline Dunes").transform;
            land.SetParent(root, false);
            Dunes.BuildGround(land);
            Map.Add((Dunes.Area, Shapes.Hex("#E3C48A"), 1));
            Pins.Add((new Vector2(Dunes.Area.center.x, Dunes.Area.center.y), Shapes.Hex("#E8913A"), "Sandline Dunes"));
            var rng = new System.Random(808);

            // Whip flags on the ridges, so you can spot the big drops from a distance.
            var flagMats = new[] { Shapes.Glow(Shapes.Hex("#FF7A1A")), Shapes.Glow(Shapes.Hex("#FF3B3B")), Shapes.Glow(Shapes.Hex("#FFD23B")) };
            for (int k = 0; k < 46; k++)
            {
                float x = Dunes.Area.xMin + 30 + (float)rng.NextDouble() * (Dunes.Area.width - 60);
                float z = Dunes.Area.yMin + 30 + (float)rng.NextDouble() * (Dunes.Area.height - 60);
                // Walk uphill a little so the flag sits near a crest.
                for (int s = 0; s < 6; s++)
                {
                    float h = Dunes.H(x, z), hx = Dunes.H(x + 1, z), hz = Dunes.H(x, z + 1);
                    x += (hx - h) * 6; z += (hz - h) * 6;
                }
                float y = Dunes.H(x, z);
                if (y < 2.2f || Mathf.Abs(z - Dunes.RoadZ) < 14) continue;
                Shapes.Cylinder(land, V(x, y + 2.1f, z), V(0.04f, 2.1f, 0.04f), Pole, "Whip");
                var f = Shapes.Box(land, V(x + 0.28f, y + 3.9f, z), V(0.55f, 0.36f, 0.02f), flagMats[k % 3], "Flag");
                f.transform.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 60 - 30, 0);
            }
            // Rocks and dry scrub scattered between the dunes.
            for (int k = 0; k < 70; k++)
            {
                float x = Dunes.Area.xMin + 6 + (float)rng.NextDouble() * (Dunes.Area.width - 12);
                float z = Dunes.Area.yMin + 6 + (float)rng.NextDouble() * (Dunes.Area.height - 12);
                if (Mathf.Abs(z - Dunes.RoadZ) < 12) continue;
                float y = Dunes.H(x, z);
                bool rock = k % 3 == 0;
                var size = rock ? 0.8f + (float)rng.NextDouble() * 1.6f : 0.7f + (float)rng.NextDouble() * 0.6f;
                var g = Catalog.Spawn(land, rock ? new[] { "Rock_Medium_" + (1 + k % 3), "Rock_Medium_1" } : new[] { "Bush_Common" }, V(x, y - (rock ? 0.15f : 0.05f), z), (float)rng.NextDouble() * 360, V(size, size * (rock ? 0.7f : 0.6f), size), true, rock ? "Rock" : "Scrub");
                if (!rock) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = DryScrub;
                if (rock && size > 1.4f) Solids.Add(new Rect(x - size * 0.35f, z - size * 0.35f, size * 0.7f, size * 0.7f));
            }
            // Split-rail fence along the town side, broken where Dune Road comes in.
            var rail = Look.Wood("#8A6A45", 1);
            for (float z = Dunes.Area.yMin + 4; z < Dunes.Area.yMax - 4; z += 4)
            {
                if (Mathf.Abs(z - Dunes.RoadZ) < 10) continue;
                float x = Dunes.Area.xMax + 1.2f;
                Shapes.Box(land, V(x, 0.5f, z), V(0.14f, 1.0f, 0.14f), rail, "Post");
                Shapes.Box(land, V(x, 0.75f, z + 2), V(0.08f, 0.1f, 4f), rail, "Rail");
                Shapes.Box(land, V(x, 0.4f, z + 2), V(0.08f, 0.1f, 4f), rail, "Rail");
            }
            Sign(V(Dunes.Area.xMax + 1.5f, 3.4f, Dunes.RoadZ - 6.5f), 90, "SANDLINE DUNES", "#C4581E", 4.8f, 1.1f, land);
            Shapes.Box(land, V(Dunes.Area.xMax + 1.5f, 1.4f, Dunes.RoadZ - 8.6f), V(0.18f, 2.8f, 0.18f), Pole, "Sign post");
            Shapes.Box(land, V(Dunes.Area.xMax + 1.5f, 1.4f, Dunes.RoadZ - 4.4f), V(0.18f, 2.8f, 0.18f), Pole, "Sign post");

            RentalShack(land);
        }

        static readonly Material DryScrub = Shapes.Mat(Shapes.Hex("#9C8F5A"), 0.05f);

        void RentalShack(Transform parent)
        {
            var g = new GameObject("Sandline Rentals").transform;
            g.SetParent(parent, false);
            var c = V(-214, 0, -184);
            var wall = Shapes.Mat(Shapes.Hex("#E8D7B8"), 0.1f);
            var trim = Shapes.Mat(Shapes.Hex("#C4581E"), 0.3f);
            Shapes.Box(g, c + V(0, 1.6f, 0), V(10f, 3.2f, 6f), wall, "Shack");
            Shapes.Box(g, c + V(0, 3.3f, 0), V(10.6f, 0.25f, 6.6f), trim, "Roof");
            // Open front with a counter and a striped awning.
            Shapes.Box(g, c + V(0, 1.3f, -3.05f), V(4.2f, 1.0f, 0.12f), Shapes.Mat(Shapes.Hex("#2A2A30"), 0.3f), "Window");
            Shapes.Box(g, c + V(0, 0.55f, -3.3f), V(4.6f, 1.1f, 0.5f), Look.Wood("#8A6A45", 1), "Counter");
            for (int i = 0; i < 6; i++)
                Shapes.Box(g, c + V(-4.2f + i * 1.68f, 2.85f, -4.0f), V(1.68f, 0.08f, 2.0f), i % 2 == 0 ? trim : Shapes.Mat(Shapes.Hex("#F4EBDD"), 0.2f), "Awning").transform.rotation = Quaternion.Euler(-12, 0, 0);
            Sign(c + V(0, 4.1f, -3.4f), 180, "SANDLINE RENTALS", "#C4581E", 6.4f, 1.0f, g);
            // Helmets on the wall, a fuel drum, a picnic table.
            foreach (var (x, col) in new[] { (-2.8f, "#E5484D"), (-2.1f, "#2D6CDF"), (2.1f, "#F2C14E"), (2.8f, "#3E9E5C") })
                Shapes.Ball(g, c + V(x, 1.9f, -3.12f), 0.34f, Shapes.Mat(Shapes.Hex(col), 0.8f), "Helmet");
            Shapes.Cylinder(g, c + V(4.4f, 0.45f, -3.6f), V(0.6f, 0.45f, 0.6f), Shapes.Mat(Shapes.Hex("#B23A2E"), 0.4f), "Fuel drum");
            Shapes.Box(g, c + V(-6.6f, 0.75f, -1.0f), V(1.8f, 0.08f, 0.9f), Look.Wood("#8A6A45", 1), "Table");
            Shapes.Box(g, c + V(-6.6f, 0.45f, -1.65f), V(1.8f, 0.06f, 0.3f), Look.Wood("#8A6A45", 1), "Bench");
            Shapes.Box(g, c + V(-6.6f, 0.45f, -0.35f), V(1.8f, 0.06f, 0.3f), Look.Wood("#8A6A45", 1), "Bench");
            Solids.Add(new Rect(c.x - 5.2f, c.z - 3.2f, 10.4f, 6.4f));
            // The rental lot across the road.
            Look.Ground(parent, new Rect(-234, -224, 32, 14), 0.02f, Look.Dirt(0.4f), "Rental lot");
            Map.Add((new Rect(-219, -187, 10, 6), Shapes.Hex("#C4581E"), 3));
        }
    }
}
